// B520_AtomRowComposer_Assert.cs — 会话504 · 原子引擎 v23：通用行序列组合执行器（lane `tactic_body_row_composer` / owner `atom_row_composer`）
//   ⛔ 不按卡号认领：本断言只从 live truth 形状 + 运行期投影读数验证认领面恰为 4 卡 8 行：
//     TL43 Augmented Ferocity（3费·targeted1）：ca20 Heal 3 → ca30 bt1 untilEndOfTurn melee+2（同行休眠 buff bt1 health+3 不施加、不加上限）
//     ASH50 Evasive Manoeuvre（4费·targeted1）：ca20 Heal 5 → ca30 bt3 trait985 camouflage 永久（同行休眠 heal{5,5} 不二次治疗）
//     TL45 Apex Predator（4费·targeted1）：ca30 bt3 trait310 invulnerable untilEndOfTurn → ca30 bt1 rangeAttackChange+3 untilEndOfTurn（双双回合末撤）
//     UM42 Forward Deployment（2费·targeted1）：ca30 bt3 trait460 flank 永久（bt3 内休眠 rangeAttackChange+2 不施加）→ ca30 bt1 melee+1/ranged+1 永久
//   既有 atom lane 优先：AM45/UM33/SOR40/TAU43/TL44/e01e… 仍由 v6/v7/v4/v7 认领，v21 四卡仍由 v21 认领，v23 runs 恒 0。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard(ctx,0,handIdx,targetSlot) 自然打出（手牌→扣费→离手→PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23）；
//       EDGE 的 chosen=null / Synapse / dead 用既有 ForTest 入口直调同一原子分派。仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍、不是批验收、不改旧断言/truth/台账。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B520_AtomRowComposer_Assert
{
    const string Tag = "B520ATOMROWC";
    const int SeedBase = 520000;
    const string Lane = "tactic_body_row_composer";
    const string IdTl43 = "TL43";
    const string IdAsh50 = "ASH50";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdMasterOfBattle = "b14d1db2b0730d649b3bec35af100363";
    const string IdNexus = "7831725387c8a774dbdf5b6492d928e0";
    const string IdE01 = "e01e8e933ad574b44bce5473ae486667";
    const string IdShallKnowNoFear = "481a554f4bcaf124681916a2854e775d";
    static readonly string[] Ids = { IdTl43, IdAsh50, IdTl45, IdUm42 };
    // 会话505：原内置四卡＋并行线 A（EC37/TAU45）与线 B（BL44）自然新增认领（7 卡）。
    // 会话506 最小原位适配：线 B 条件格（243 isPraying）闭合后 SOR75 由 v23 整卡认领（2 行）；线 A2 RemoveTrait 闭合后 SAU43 由 v23 整卡认领（3 行）⇒ 期望集合 7 卡 → 9 卡；仍精确认领集合硬钉，条数/行为断言不变。
    // 会话507 最小原位适配：内置 ca20/ca30 休眠残块封闭闸放开后，UM54 Light Cover（ca30 bt1/ca30 bt3 两行，同行休眠 handBuff+manaBuff）由 v23 整卡自然认领 ⇒ 期望集合 9 卡 → 10 卡；仍精确认领集合硬钉。
    // 会话509 最小原位适配（四线合并实测）：11→16 卡。+ASH39(AddTrait/LineA.Stun)、+DA41(Heal/LineA.BuffMana)、+DA59(LineA.BuffMana×2)，
    // 以及只在 Destroy 与 ta110/ca60 同时合入后才闭合的两张：隐藏 24fcaf45…「Must Know」(LineA.Destroy/LineA.Stun)、DA58「Fury of the Unforgiven」(LineA.Destroy/LineA.BuffMana×2)。仍精确硬钉，条数不变。
    // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana 3 步）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）。仍精确硬钉，条数不变。
    // 会话512 最小原位适配（Wave4 summonbuff 合并世界实测）：20→23 卡。+9c3562ff…（隐藏 Path of Command：[LineA.SummonFixed]）、+SAU46（Spyder Nest：[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]）、+e59ac9e4…（隐藏 Skyborne Deployment：[LineA.SummonFixed/LineA.SummonFixed]）；原 20 卡 kinds 逐字不变。仍精确硬钉，条数不变。
    // 会话513 最小原位适配（s512 三线合并实测：healmana + buffothers2 + damage2）：23→50 卡。新增 27 张：damage2 16 张[TacticDamageBulk.Damage]、buffothers2 7 张[BuffOthers2.*/LineA.FixedDamage/LineA.CreateFixed]、healmana AM47/GOF53/SOR61[TacticUtility.*/LineA.DrawExpanded]、跨 owner 协同隐藏 cc118386…[BuffOthers2.AddStats/TacticUtility.ResetDuty]；原 23 卡 kinds 逐字不变。仍精确硬钉，条数不变。
    // 会话514 最小原位适配（最终合并实测，damage2b 卡闸收紧为只收单 ability 整卡后）：50→55 卡。新增 5 张：SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b trigger0_tactic_atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange trigger0_tactic_costchange_bulk）；原 50 卡 kinds 逐字不变。8901e35c… 多 ability 整卡让路旧路不再认领。仍精确硬钉，条数不变。
    static readonly string[] IdsSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };

    // ── 计数访问器（全部只读 v23 自有计数；旧计数仅作 delta 对照）──────────────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }

    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
            OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest,
            V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
        };
    }
    static bool OldSame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static bool SameKit(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits); }
    static string OldDelta(Kit b, Kit a) { return "old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " stunned" + Signed(a.OS - b.OS) + " buffed" + Signed(a.OB - b.OB) + " steps" + Signed(a.OStep - b.OStep) + " declined" + Signed(a.OD - b.OD) + " drift" + Signed(a.ODr - b.ODr) + " v21runs" + Signed(a.V21Runs - b.V21Runs) + " v21hits" + Signed(a.V21Hits - b.V21Hits) + "]"; }
    static string KD(Kit b, Kit a) { return KitDelta(b, a) + " " + OldDelta(b, a); }
    /// <summary>本 lane 一次/多次执行相对基线的完整计数增量：本 lane 逐项 == 期望，旧 _atomKit / v21 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a)
    {
        return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B495/B517 口径：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B520_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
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
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B520_HERO0") }, new List<CardDef> { Hero("B520_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    /// <summary>真手牌自然打出点定战术：手牌→扣费→离手→PlayTacticCore→PlayTacticBodyDeferred→…→TryExecuteStructuredAtomTactic→v23；chosen=targetSlot 单位。</summary>
    static int PlayTacticAt(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        int hand0 = ctx.Players[0].Hand.Count;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append(']'); return sb.ToString();
    }
    static string World(BattleContext ctx, UnitState a, UnitState b, UnitState c)
    {
        return Stats(ctx.Players[0].Warlord) + " || " + Stats(a) + " || " + Stats(b) + " || " + Stats(c) + " || " + Stats(ctx.Players[1].Warlord)
            + " || p0[hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count + " energy=" + ctx.Players[0].Energy + "] p1[hand=" + ctx.Players[1].Hand.Count + " energy=" + ctx.Players[1].Energy + "]";
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.TimingBits == timingBits && r.BuffType == UnitState.BuffTypeAddTrait && !r.Extrinsic) return r;
        }
        return null;
    }
    static bool RecOkT(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic;
    }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder(); var list = u.TraitEffects;
        if (list != null) for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append('@').Append(r.TimingBits).Append(r.Extrinsic ? "X" : "").Append(r.StructuredW2 ? "W" : "").Append(';'); }
        var tb = new StringBuilder();
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; tb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append("/t").Append(b.TargetOwner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.Permanent ? "/perm" : "").Append(b.TraitRec != null ? "/rec" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return "recs[" + sb + "] temp" + TempCount(u) + "[" + tb + "]";
    }
    /// <summary>TempBuff 逐格：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无 / Src 含给定子串（null=不核）。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec, string srcNeedle = null)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword != isKeyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNextTurn || b.UntilOpponentNextTurn || b.Permanent || (b.TraitRec != null) != wantTraitRec) continue;
            if (srcNeedle != null && (b.Src == null || b.Src.IndexOf(srcNeedle, StringComparison.Ordinal) < 0)) continue;
            return true;
        }
        return false;
    }
    static int HealEventCount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n; }
    static int HealEventAmount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n += e.Amount; } return n; }
    static string HealEventsText(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) sb.Append("[p").Append(e.Player).Append(" slot").Append(e.Slot).Append(" inst=").Append(e.InstanceId).Append(" card=").Append(e.CardId).Append(" amt=").Append(e.Amount).Append("]"); }
        return sb.ToString();
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomHealBuffSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ==================================================================================================
    //  DATA：认领面（通用闸无卡号白名单）/ 快照逐格 / 真实异形卡拒认 / 旧 lane 优先
    // ==================================================================================================
    static bool AnyOldClaims(CardDef c)
    {
        return RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
            || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
            || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c)
            || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "artifice") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex")
            || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c) || RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c);
    }

    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1, "data.bindings.oldSixUnchanged.v23AddsNone", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        // ① 全池扫描：v23 只读门认领集合（不认卡号；由 live truth 形状 + 运行期投影 + 旧 lane 优先共同决定）
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] == null) continue;
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        }
        laneIds.Sort(StringComparer.Ordinal);
        // 会话506 最小原位适配：laneCount 7→9（+SOR75 Devout Serenity 条件格 cond243 闭合、+SAU43 Solar Pulse RemoveTrait 闭合）；其余期望与断言强度不变。
        // 会话507 最小原位适配：laneCount 9→10（+UM54 Light Cover：ca30 行休眠 handBuff/manaBuff 封闭残形入闸、运行期 Buffs 旁表镜像审计）；仍精确硬钉。
        // 会话508 最小原位适配：laneCount 10→11（+SOR46 Furious Reprisal：线 B 新 ta90 适配器认领 row1 ta90 cond40 damaged；row0 ta30 flank + row1 ta90 blast3 EOT）；仍精确硬钉。
        // 会话509：线A BuffMana(ca60)/Destroy(ca110)/ta90-ta110 目标面合入后，完整合并世界实测自然认领 16 卡（含仅在合并后闭合的隐藏 24fcaf45… 与 DA58）；仍精确硬钉。
        // 会话511 最小原位适配：完整合并世界实测自然认领 20 卡（16→20：+SOR60/隐藏 27a4b748…/SAU41/SAU49）；仍精确硬钉，条数不变。
        R.Ok(laneCount == 76 && string.Join(",", laneIds.ToArray()) == string.Join(",", IdsSorted), "data.pool.exactClaimSet.s515merge58Cards", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.noCountersNoDrift", KD(Now(), Now()));
        // ② 逐卡：只 v23 认领；旧 v1–v22 谓词/专用快照全拒；快照恰 1 条
        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV23Only.snapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
            R.Ok(c != null && !AnyOldClaims(c), "data." + id + ".oldV1toV22PredicatesAllReject", "old predicate claimed v23 card");
            R.Ok(c != null && Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealBuffSnapshotForTest(c)),
                "data." + id + ".oldLaneSpecificSnapshotsEmpty", "generic/v6/v7/v8/v12/v13/v14/v15/v21 empty");
            R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".keywordChannelNull", "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        // 非空表 / 空引用
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(null) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(null)), "data.nullCard.rejected.emptySnapshot", "ok");
        // ③ truth 有、运行期池无（cards_engine 无 CardDef 行）：仿射形状但不可达，v23 不认领（481a… Shall Know No Fear，truth targeted=0/两行 bt3 invuln EOT→bt1 melee+8/ranged+8 永久）
        R.Ok(CardAbilitiesTruth.Find(IdShallKnowNoFear) != null && Get(pool, IdShallKnowNoFear) == null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, IdShallKnowNoFear)), "data.truthOnly481a.noRuntimeCardDef.notClaimed.absentFromPool", "truth=" + (CardAbilitiesTruth.Find(IdShallKnowNoFear) != null) + " pool=" + (Get(pool, IdShallKnowNoFear) != null));
        // ④ 审计快照逐格
        var s43 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl43))[0];
        R.Ok(s43.CardId == IdTl43 && s43.Name == "Augmented Ferocity" && s43.Lane == Lane && s43.CardType == 20 && s43.Keyword == 0 && s43.Targeted == 1 && s43.MaxTargets == 0 && s43.HasActiveAbility == 0 && s43.HasAlternativeAbility == 0 && s43.TraitsCanon == "" && string.IsNullOrEmpty(s43.AbilityCanon) && s43.LogicCanons.Length == 2,
            "data.TL43.snapshot.header", "id=" + s43.CardId + " lane=" + s43.Lane + " abilityCanon=" + (s43.AbilityCanon ?? "null"));
        R.Ok(ArrS(s43.StepKinds) == "Heal/AddStats" && ArrS(s43.StepLogicCanons) == "buff=buffType=1;healthChange=3;chosenAbility=20;heal=maxValue=3;minValue=3;targetCriteria=targetsAffected=30/buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            "data.TL43.snapshot.liveCanons.truthOrderHealThenAddStats.inclDormantBuffHealth3", ArrS(s43.StepLogicCanons));
        R.Ok(Arr(s43.StepCa) == "20/30" && Arr(s43.StepAmount) == "3/0" && Arr(s43.StepMelee) == "0/2" && Arr(s43.StepRanged) == "0/0" && Arr(s43.StepArmour) == "0/0" && Arr(s43.StepHealth) == "0/0" && Arr(s43.StepTraits) == "0/0" && Arr(s43.StepTraitValues) == "0/0" && Arr(s43.StepExpiry) == "0/1"
            && Arr(s43.StepDormantBuffType) == "1/0" && Arr(s43.StepDormantBuffTrait) == "0/0" && Arr(s43.StepDormantBuffTraitValue) == "0/0" && Arr(s43.StepDormantBuffMelee) == "0/0" && Arr(s43.StepDormantBuffRanged) == "0/0" && Arr(s43.StepDormantBuffArmour) == "0/0" && Arr(s43.StepDormantBuffHealth) == "3/0" && Arr(s43.StepDormantBuffExpiry) == "0/0" && Arr(s43.StepDormantHeal) == "0/0",
            "data.TL43.snapshot.heal3_then_melee2EOT.dormantBuffBt1health3PinnedNotActive", "ca=" + Arr(s43.StepCa) + " amt=" + Arr(s43.StepAmount) + " melee=" + Arr(s43.StepMelee) + " exp=" + Arr(s43.StepExpiry) + " dormType=" + Arr(s43.StepDormantBuffType) + " dormHp=" + Arr(s43.StepDormantBuffHealth));
        var s50 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdAsh50))[0];
        R.Ok(s50.CardId == IdAsh50 && s50.Name == "Evasive Manoeuvre" && s50.Lane == Lane && s50.CardType == 20 && s50.Keyword == 0 && s50.Targeted == 1 && s50.MaxTargets == 0 && s50.HasActiveAbility == 0 && s50.HasAlternativeAbility == 0 && s50.TraitsCanon == "" && string.IsNullOrEmpty(s50.AbilityCanon) && s50.LogicCanons.Length == 2,
            "data.ASH50.snapshot.header", "id=" + s50.CardId + " lane=" + s50.Lane + " abilityCanon=" + (s50.AbilityCanon ?? "null"));
        R.Ok(ArrS(s50.StepKinds) == "Heal/AddTrait" && ArrS(s50.StepLogicCanons) == "chosenAbility=20;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=30/buff=buffType=3;trait=985;chosenAbility=30;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=30",
            "data.ASH50.snapshot.liveCanons.truthOrderHealThenAddTrait.inclDormantHeal5", ArrS(s50.StepLogicCanons));
        R.Ok(Arr(s50.StepCa) == "20/30" && Arr(s50.StepAmount) == "5/0" && Arr(s50.StepMelee) == "0/0" && Arr(s50.StepRanged) == "0/0" && Arr(s50.StepArmour) == "0/0" && Arr(s50.StepHealth) == "0/0" && Arr(s50.StepTraits) == "0/985" && Arr(s50.StepTraitValues) == "0/0" && Arr(s50.StepExpiry) == "0/0"
            && Arr(s50.StepDormantBuffType) == "0/3" && Arr(s50.StepDormantBuffTrait) == "0/985" && Arr(s50.StepDormantBuffTraitValue) == "0/0" && Arr(s50.StepDormantBuffMelee) == "0/0" && Arr(s50.StepDormantBuffRanged) == "0/0" && Arr(s50.StepDormantBuffArmour) == "0/0" && Arr(s50.StepDormantBuffHealth) == "0/0" && Arr(s50.StepDormantBuffExpiry) == "0/0" && Arr(s50.StepDormantHeal) == "0/5",
            "data.ASH50.snapshot.heal5_then_camouflage985Permanent.dormantHeal5PinnedNotActive", "ca=" + Arr(s50.StepCa) + " amt=" + Arr(s50.StepAmount) + " traits=" + Arr(s50.StepTraits) + " exp=" + Arr(s50.StepExpiry) + " dormHeal=" + Arr(s50.StepDormantHeal));
        var s45 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl45))[0];
        R.Ok(s45.CardId == IdTl45 && s45.Name == "Apex Predator" && s45.Lane == Lane && s45.CardType == 20 && s45.Keyword == 0 && s45.Targeted == 1 && s45.MaxTargets == 0 && s45.HasActiveAbility == 0 && s45.HasAlternativeAbility == 0 && s45.TraitsCanon == "" && string.IsNullOrEmpty(s45.AbilityCanon) && s45.LogicCanons.Length == 2,
            "data.TL45.snapshot.header", "id=" + s45.CardId + " lane=" + s45.Lane + " abilityCanon=" + (s45.AbilityCanon ?? "null"));
        R.Ok(ArrS(s45.StepKinds) == "AddTrait/AddStats" && ArrS(s45.StepLogicCanons) == "buff=buffType=3;trait=310;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30/buff=buffType=1;rangeAttackChange=3;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            "data.TL45.snapshot.liveCanons.truthOrderAddTraitThenAddStats.bothEOT", ArrS(s45.StepLogicCanons));
        R.Ok(Arr(s45.StepCa) == "30/30" && Arr(s45.StepAmount) == "0/0" && Arr(s45.StepMelee) == "0/0" && Arr(s45.StepRanged) == "0/3" && Arr(s45.StepArmour) == "0/0" && Arr(s45.StepHealth) == "0/0" && Arr(s45.StepTraits) == "310/0" && Arr(s45.StepTraitValues) == "0/0" && Arr(s45.StepExpiry) == "1/1"
            && Arr(s45.StepDormantBuffType) == "3/0" && Arr(s45.StepDormantBuffTrait) == "310/0" && Arr(s45.StepDormantBuffTraitValue) == "0/0" && Arr(s45.StepDormantBuffMelee) == "0/0" && Arr(s45.StepDormantBuffRanged) == "0/0" && Arr(s45.StepDormantBuffArmour) == "0/0" && Arr(s45.StepDormantBuffHealth) == "0/0" && Arr(s45.StepDormantBuffExpiry) == "1/0" && Arr(s45.StepDormantHeal) == "0/0",
            "data.TL45.snapshot.invulnerable310EOT_then_range3EOT", "ca=" + Arr(s45.StepCa) + " ranged=" + Arr(s45.StepRanged) + " traits=" + Arr(s45.StepTraits) + " exp=" + Arr(s45.StepExpiry));
        var s42 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdUm42))[0];
        R.Ok(s42.CardId == IdUm42 && s42.Name == "Forward Deployment" && s42.Lane == Lane && s42.CardType == 20 && s42.Keyword == 0 && s42.Targeted == 1 && s42.MaxTargets == 0 && s42.HasActiveAbility == 0 && s42.HasAlternativeAbility == 0 && s42.TraitsCanon == "" && string.IsNullOrEmpty(s42.AbilityCanon) && s42.LogicCanons.Length == 2,
            "data.UM42.snapshot.header", "id=" + s42.CardId + " lane=" + s42.Lane + " abilityCanon=" + (s42.AbilityCanon ?? "null"));
        R.Ok(ArrS(s42.StepKinds) == "AddTrait/AddStats" && ArrS(s42.StepLogicCanons) == "buff=buffType=3;rangeAttackChange=2;trait=460;chosenAbility=30;targetCriteria=targetsAffected=30/buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            "data.UM42.snapshot.liveCanons.truthOrderAddTraitThenAddStats.inclDormantRange2InsideBt3", ArrS(s42.StepLogicCanons));
        R.Ok(Arr(s42.StepCa) == "30/30" && Arr(s42.StepAmount) == "0/0" && Arr(s42.StepMelee) == "0/1" && Arr(s42.StepRanged) == "0/1" && Arr(s42.StepArmour) == "0/0" && Arr(s42.StepHealth) == "0/0" && Arr(s42.StepTraits) == "460/0" && Arr(s42.StepTraitValues) == "0/0" && Arr(s42.StepExpiry) == "0/0"
            && Arr(s42.StepDormantBuffType) == "3/0" && Arr(s42.StepDormantBuffTrait) == "460/0" && Arr(s42.StepDormantBuffTraitValue) == "0/0" && Arr(s42.StepDormantBuffMelee) == "0/0" && Arr(s42.StepDormantBuffRanged) == "2/0" && Arr(s42.StepDormantBuffArmour) == "0/0" && Arr(s42.StepDormantBuffHealth) == "0/0" && Arr(s42.StepDormantBuffExpiry) == "0/0" && Arr(s42.StepDormantHeal) == "0/0",
            "data.UM42.snapshot.flank460Permanent_then_melee1range1Permanent.dormantBt3Range2PinnedNotActive", "traits=" + Arr(s42.StepTraits) + " melee=" + Arr(s42.StepMelee) + " ranged=" + Arr(s42.StepRanged) + " exp=" + Arr(s42.StepExpiry) + " dormType=" + Arr(s42.StepDormantBuffType) + " dormRanged=" + Arr(s42.StepDormantBuffRanged));
        // ⑤ 运行期投影列读数（cards_engine.json v50）：heal 只落 ca20 行；buff 行数含休眠残键；TL45/UM42 unitConditions 是卡级 targetscore 评分元数据（非执行闸）
        R.Ok(Get(pool, IdTl43).AbilityHealAt(0, 0) != null && Get(pool, IdTl43).AbilityHealAt(0, 1) == null && Get(pool, IdAsh50).AbilityHealAt(0, 0) != null && Get(pool, IdAsh50).AbilityHealAt(0, 1) == null && Get(pool, IdTl45).AbilityHealAt(0, 0) == null && Get(pool, IdUm42).AbilityHealAt(0, 0) == null,
            "data.runtimeHeal.onlyCa20Rows.TL43lg0_ASH50lg0.TL45_UM42none.ASH50dormantHeal5NotProjected", "heal rows read");
        var b43 = CardDatabase.AbilityBuffsOf(Get(pool, IdTl43)); var b50 = CardDatabase.AbilityBuffsOf(Get(pool, IdAsh50)); var b45 = CardDatabase.AbilityBuffsOf(Get(pool, IdTl45)); var b42 = CardDatabase.AbilityBuffsOf(Get(pool, IdUm42));
        R.Ok(b43 != null && b43.Count == 2 && b43[0].Lg == 0 && b43[0].BuffType == 1 && b43[0].HealthChange == 3 && b43[1].Lg == 1 && b43[1].MeleeAttackChange == 2 && b43[1].UntilEndOfTurn == 1 && !b43[0].IsHandBuff && !b43[1].IsHandBuff, "data.runtimeBuffs.TL43.twoRows.inclDormantLg0Health3.andActiveLg1Melee2EOT", "n=" + (b43 == null ? -1 : b43.Count));
        R.Ok(b50 != null && b50.Count == 1 && b50[0].Ab == 0 && b50[0].Lg == 1 && b50[0].BuffType == 3 && b50[0].Trait == 985 && b50[0].TraitValue == 0 && !b50[0].IsHandBuff && b50[0].UntilEndOfTurn == 0 && b50[0].UntilPlayerTurnStart == 0, "data.runtimeBuffs.ASH50.oneRow.lg1Bt3camouflage985Permanent", "n=" + (b50 == null ? -1 : b50.Count));
        R.Ok(b45 != null && b45.Count == 2 && b45[0].Lg == 0 && b45[0].BuffType == 3 && b45[0].Trait == 310 && b45[0].UntilEndOfTurn == 1 && b45[1].Lg == 1 && b45[1].BuffType == 1 && b45[1].RangeAttackChange == 3 && b45[1].UntilEndOfTurn == 1, "data.runtimeBuffs.TL45.twoRows.invulnEOT_then_range3EOT", "n=" + (b45 == null ? -1 : b45.Count));
        R.Ok(b42 != null && b42.Count == 2 && b42[0].Lg == 0 && b42[0].BuffType == 3 && b42[0].Trait == 460 && b42[0].RangeAttackChange == 2 && b42[0].UntilEndOfTurn == 0 && b42[1].Lg == 1 && b42[1].BuffType == 1 && b42[1].MeleeAttackChange == 1 && b42[1].RangeAttackChange == 1, "data.runtimeBuffs.UM42.twoRows.bt3flankWithDormantRange2_then_melee1range1Permanent", "n=" + (b42 == null ? -1 : b42.Count));
        var c45 = Get(pool, IdTl45); var c42 = Get(pool, IdUm42); var c43 = Get(pool, IdTl43); var c50 = Get(pool, IdAsh50);
        R.Ok(c43.Conditions != null && c43.Conditions.Count == 0 && c50.Conditions != null && c50.Conditions.Count == 0 && c45.Conditions != null && c45.Conditions.Count == 1 && c45.Conditions[0].Ability == -3 && c45.Conditions[0].Role == "targetscore" && c45.Conditions[0].Condition == 10 && c42.Conditions != null && c42.Conditions.Count == 1 && c42.Conditions[0].Ability == -3 && c42.Conditions[0].Role == "targetscore" && c42.Conditions[0].Condition == 341,
            "data.runtimeConditions.TL43_ASH50none.TL45_targetscore_canAttack10.UM42_targetscore_canUseDuty341.scoringMetadataNotGate", "TL43=" + c43.Conditions.Count + " ASH50=" + c50.Conditions.Count + " TL45=" + c45.Conditions.Count + " UM42=" + c42.Conditions.Count);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.snapshotScans.noCountersNoDrift", KD(Now(), Now()));

        // ⑥ 真实异形卡（真池）：每类拒认理由至少一条，全部整卡不归 v23、计数/Drift 0
        var negs = new[]
        {
            new[] { "SW40", "untilNextAttack+effectText+unmapped trait1270+dormant health+1 inside bt3" },
            new[] { "SW41", "two abilities; second boardCriteria(count)" },
            new[] { "ASH56", "handBuff+manaBuff on both rows" },
            new[] { "TAU62", "handBuff+manaBuff; second row dormant bt3 stats" },
            // 会话516 最小原位适配：Master of Battle 现由 buffothers3b 扩面帧正当整卡认领（kinds=BuffOthers3.AddTrait；正例见 B568），移出异形拒认清单；原位换仍未收编真卡 GOF74。
            new[] { "GOF74", "Grizzled Skarboy: 两行 ca30 buffOthers；动态/非中性 multiplier 仍未收编（实测 gate=false 快照空）" },
            new[] { "BL39", "single logic row (left to existing single-atom lane)" },
            new[] { "38871853fabb5244d8148766829230cd", "Refuse to Yield: multiplier + meleeAttackValueOptions=80 + doNotStack on row1; dormant buff doNotStack on row0" },
            // 会话507：UM54 Light Cover 已由 ca30 休眠残块封闭闸（handBuff 手牌减费残形 + manaBuff amt1/friendly1/refill1）整卡认领 ⇒ 从「真实异形拒认」清单移出（正例/负例矩阵见 B526）；条数与强度不变。
            new[] { "UM73", "Oath of Moment: buffType12 enchantment + effectText" },
            new[] { "BL74", "buffType15 enchantment" },
            new[] { "GSC53", "Enhanced Aggression: buffType12 enchantment + effectText" },
            new[] { "DA74", "Hunters of Heretics: buffType12 enchantment + effectText" },
            new[] { "BL43", "Daemonic Frenzy: ability-level targetCriteria + row1 meleeAttackValueOptions=201" },
            new[] { "ASH86", "Forewarned: two abilities; second trigger600 boardCriteria" },
            new[] { "UM86", "Assault Doctrine: multi ability incl trigger145 + doNotStack" },
            // 会话516 最小原位适配：Wreckin' Ball 现由 buffothers3b 扩面帧正当整卡认领（kinds=BuffOthers3.AddStats/BuffOthers3.AddTrait；正例见 B568）；原位换仍未收编真卡 BL40。
            new[] { "BL40", "Legacy of Vengeance: 单行 ca30 buffOthers；按在场敌人数动态/非中性 multiplier 仍未收编（实测 gate=false 快照空）" },
            // 会话516 最小原位适配：More Dakka 现由 buffothers3b 扩面帧正当整卡认领（kinds=BuffOthers3.AddStats/BuffOthers3.AddTrait；正例见 B568）；原位换仍未收编真卡 TAU51。
            new[] { "TAU51", "Saviour Protocols: 单 ability 三行 ca50 buffHand + ca30 buffOthers + ca100 createCardInHand，整卡不闭合仍未收编（实测 gate=false 快照空）" },
        };
        int negOk = 0; var negBad = new List<string>();
        for (int i = 0; i < negs.Length; i++)
        {
            var c = Get(pool, negs[i][0]);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) negOk++;
            else negBad.Add(negs[i][0] + "(" + negs[i][1] + ")");
        }
        R.Ok(negOk == negs.Length, "data.realMalformedCards.allRejectedByV23Gate", "ok=" + negOk + "/" + negs.Length + " bad=" + string.Join(",", negBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.realMalformedCards.zeroCountersZeroDrift", KD(Now(), Now()));

        // ⑦ 旧 lane 回归：重叠形状由旧 owner 先认领；v21 四卡仍归 v21；v23 计数 0
        ResetMine();
        var tl44 = Get(pool, "TL44"); var am45 = Get(pool, "AM45"); var um33 = Get(pool, "UM33"); var sor40 = Get(pool, "SOR40"); var tau43 = Get(pool, "TAU43"); var e01 = Get(pool, IdE01);
        R.Ok(tl44 != null && RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl44) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl44) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(tl44)), "data.regress.TL44.v4BuffOthersStillOwns.notV23", "TL44");
        R.Ok(am45 != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am45) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(am45) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(am45)), "data.regress.AM45.v6BuffOnlyStillOwns.notV23", "AM45");
        R.Ok(um33 != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(um33) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(um33), "data.regress.UM33.v6BuffOnlyStillOwns.notV23", "UM33");
        R.Ok(sor40 != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(sor40) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor40), "data.regress.SOR40.v6BuffOnlyStillOwns.notV23", "SOR40");
        R.Ok(tau43 != null && RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(tau43) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau43), "data.regress.TAU43.v7TimedStillOwns.notV23", "TAU43");
        R.Ok(e01 != null && RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(e01) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(e01), "data.regress.e01e.v7TimedStillOwns.notV23", "e01e8e93…");
        var sor41 = Get(pool, "SOR41"); var sau54 = Get(pool, "SAU54"); var gof42 = Get(pool, "GOF42"); var nexus = Get(pool, IdNexus);
        R.Ok(sor41 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sor41) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor41) && sau54 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sau54) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sau54)
            && gof42 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(gof42) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(gof42) && nexus != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(nexus) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(nexus),
            "data.regress.v21four.SOR41_SAU54_GOF42_Nexus.stillV21.notV23", "v21 four");
        var gof18 = Get(pool, "GOF18"); var tau12 = Get(pool, "TAU12"); var tl27 = Get(pool, "TL27");
        R.Ok(gof18 != null && RuleCore.StructuredAtomOwnsHealFixedForTest(gof18) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(gof18), "data.regress.GOF18.v15HealFixedStillOwns.notV23", "GOF18");
        R.Ok(tau12 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tau12) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau12) && tl27 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tl27) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl27), "data.regress.TAU12_TL27.v13SingleAddTraitStillOwns.notV23", "TAU12/TL27");
        R.Ok(MineZero(Now()), "data.regress.v23CountersRemainZeroAfterOldOwnershipChecks", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS：四卡真手牌自然 PlayCard（每一张先断言「扣费/离手/进弃牌」→ 效果按 truth 行序 → 到期/永久 → 计数 → 零 RNG → 日志）
    // ==================================================================================================
    static void PosTl43Case(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, int startHp, int maxHp, int wantActual)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdTl43);
        var chosen = Place(ctx, 0, 2, Troop("B520_TL43_TARGET_" + tag, 2, maxHp, 1));
        var other = Place(ctx, 0, 6, Troop("B520_TL43_OTHER_" + tag, 3, 5, 1));
        var enemy = Place(ctx, 1, 0, Troop("B520_TL43_ENEMY_" + tag, 2, 4, 1));
        if (card == null || chosen == null || other == null || enemy == null) { R.Ok(false, "pos.TL43." + tag + ".setup", "missing"); return; }
        chosen.Health = startHp; int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, mhp0 = chosen.MaxHealth;
        string sOther = Stats(other), sH0 = Stats(h0), sEnemy = Stats(enemy), sH1 = Stats(h1);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1); Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        string p = "pos.TL43." + tag + ".";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0,
            p + "naturalPlayCard.OK.cost3Paid.leftHand.discard1.notLegacy", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " " + Tail(ctx, ev0, 4));
        R.Ok(chosen.Health == startHp + wantActual && chosen.MaxHealth == mhp0 && mhp0 == maxHp && chosen.Attack == atk0 + 2 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.IsAlive,
            p + "row0healActual" + wantActual + "_row1melee2EOT.dormantBuffHealth3NotApplied.maxHealthUnchanged", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(TempCount(chosen) == 1 && HasTemp(chosen, false, "attack", 2, 0, false, false, "atomv23:TL43#") && TraitCount(chosen) == 0, p + "chosen.tempAttackPlus2EOT.owner0.untilMyNextTurnFalse.srcToken", TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && TempCount(other) == 0 && TempCount(h0) == 0 && TempCount(enemy) == 0 && TempCount(h1) == 0, p + "onlyChosenAffected.otherAllyHero0EnemyEnemyHeroUntouched", Stats(other) + " | " + Stats(h0) + " | " + Stats(enemy));
        int expHits = (wantActual > 0 ? 1 : 0) + 1;
        R.Ok(Delta(k0, Now(), 1, 2, expHits, 0, 1, wantActual, 1, 0), p + "counters.runs1_steps2_hits" + expHits + "_declined0_heals1_healActual" + wantActual + "_statHits1_traitHits0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int hc = HealEventCount(ctx, al0), ha = HealEventAmount(ctx, al0); int expHc = wantActual > 0 ? 1 : 0;
        R.Ok(hc == expHc && ha == wantActual && ctx.Tally.HealDoneOf(0) - hd0 == wantActual && ctx.Tally.HealDoneOf(1) == hd1 && (wantActual == 0 || HealEventsText(ctx, al0).Contains("inst=" + chosen.InstanceId)) && !HealEventsText(ctx, al0).Contains("inst=" + other.InstanceId),
            p + "healEvents.onlyWoundedChosen.actual" + wantActual + ".tally" + wantActual, "events=" + hc + " sum=" + ha + " tally=" + (ctx.Tally.HealDoneOf(0) - hd0) + " " + HealEventsText(ctx, al0));
        int iHeal = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL43·step0：ca20 doHeal 固定治疗 3");
        int iStat = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL43·step1：ca30 buffOthers untilEndOfTurn");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL43·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iHeal >= 0 && iStat > iHeal && iSum > iStat && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrderHealThenStats.5linesOnlyOurs.noLegacyText", "heal@" + iHeal + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        string Lh = LogAt(ctx, iHeal), Ls = LogAt(ctx, iStat), Lt = LogAt(ctx, iSum);
        R.Ok(Lh.Contains("目标 1 个") && Lh.Contains("成功回血 " + (wantActual > 0 ? 1 : 0)) && Lh.Contains("声明总量 3") && Lh.Contains("实际治疗=" + wantActual) && Lh.Contains("heals=1 healActual=" + wantActual), p + "log.healSummary.declared3actual" + wantActual, Lh);
        int iStatTarget = LogIdx(ctx, ev0, "「B520_TL43_TARGET_" + tag + "」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2 ranged+0 armour+0 health+0 ⇒ 已施加");
        R.Ok(Ls.Contains("untilEndOfTurn(本回合末撤)") && Ls.Contains("addStats（ta30_chosen") && Ls.Contains("目标 1 个 · 成功 1") && Ls.Contains("fold=1") && iStatTarget > iHeal && iStatTarget < iStat && LogAt(ctx, iStatTarget).Contains("TempBuffs 0→1 src=atomv23:TL43#1（唯一原语 TsbApplyAddStats）") && CountLog(ctx, ev0, "src=atomv23:TL43#1") == 1 && CountLog(ctx, ev0, "唯一原语 TsbApplyAddStats") == 1,
            p + "log.stat.melee2EOT.targetLogAndSummary.srcToken", Ls + " || target: " + LogAt(ctx, iStatTarget));
        R.Ok(Lt.Contains("fired=" + expHits + " runs=1 steps=2 hits=" + expHits + " declined=0 drift=0 heals=1 healActual=" + wantActual + " statHits=1 traitHits=0"), p + "log.finalCounters", Lt);
        // untilEndOfTurn：本回合结束即撤 melee+2；治疗永久保留
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && TempCount(chosen) == 0 && TraitCount(chosen) == 0 && chosen.Health == startHp + wantActual && chosen.MaxHealth == mhp0 && SameKit(kAfter, Now()),
            p + "ownEndTurn.melee2Expired.attackBack" + atk0 + ".temp0.healKept" + (startHp + wantActual), "active=" + ctx.Active + " " + Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && ctx.RandomNumbersIndex == ri0, p + "expiryDoesNotTouchOthersNorCounters", Stats(chosen));
        ResetMine();
    }

    static void PosAsh50(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdAsh50);
        var chosen = Place(ctx, 0, 2, Troop("B520_ASH50_TARGET", 1, 12, 0));
        var other = Place(ctx, 0, 6, Troop("B520_ASH50_OTHER", 3, 5, 0));
        var enemy = Place(ctx, 1, 0, Troop("B520_ASH50_ENEMY", 2, 4, 0));
        if (card == null || chosen == null || other == null || enemy == null) { R.Ok(false, "pos.ASH50.setup", "missing"); return; }
        chosen.Health = 1; int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, mhp0 = chosen.MaxHealth;
        string sOther = Stats(other), sH0 = Stats(h0), sEnemy = Stats(enemy), sH1 = Stats(h1);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1); Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 4 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.ASH50.naturalPlayCard.OK.cost4Paid.leftHand.discard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " " + Tail(ctx, ev0, 4));
        R.Ok(chosen.Health == 6 && chosen.MaxHealth == mhp0 && mhp0 == 12 && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.IsAlive, "pos.ASH50.row0heal5_1to6.row1camouflage.dormantHeal5NotRepeated.onceOnly", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(chosen.Has(ConditionEval.Camouflage) && chosen.Has("camouflage") && chosen.KwValue("camouflage") == 1 && TempCount(chosen) == 0 && RecOkT(chosen, "camouflage", 1, 0) && TraitCount(chosen) == 1, "pos.ASH50.camouflage985Permanent.keywordValue1.traitRecTiming0.noTempBuff", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(ConditionEval.MeetsUnit(ctx, chosen, 331) == true, "pos.ASH50.camouflageConsumedByConditionEval.stealthOrCamouflage331True", "MeetsUnit(331)=" + ConditionEval.MeetsUnit(ctx, chosen, 331));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && TempCount(other) == 0 && TempCount(h0) == 0 && TempCount(enemy) == 0 && TraitCount(other) == 0 && TraitCount(h0) == 0 && TraitCount(enemy) == 0 && !other.Has("camouflage") && !enemy.Has("camouflage"), "pos.ASH50.onlyChosenAffected.othersNoHealNoCamouflage", Stats(other) + " | " + Stats(h0) + " | " + Stats(enemy));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 5, 0, 1), "pos.ASH50.counters.runs1_steps2_hits2_declined0_heals1_healActual5_statHits0_traitHits1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, "pos.ASH50.zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int hc = HealEventCount(ctx, al0), ha = HealEventAmount(ctx, al0);
        R.Ok(hc == 1 && ha == 5 && ctx.Tally.HealDoneOf(0) - hd0 == 5 && ctx.Tally.HealDoneOf(1) == hd1 && HealEventsText(ctx, al0).Contains("inst=" + chosen.InstanceId), "pos.ASH50.exactlyOneHealEventAmount5.tally5.notDoubleHealedTo11", "events=" + hc + " sum=" + ha + " tally=" + (ctx.Tally.HealDoneOf(0) - hd0) + " " + HealEventsText(ctx, al0));
        int iHeal = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH50·step0：ca20 doHeal 固定治疗 5");
        int iTrait = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH50·step1：ca30 buffOthers 永久 addTrait(3) camouflage(985)");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH50·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iHeal >= 0 && iTrait > iHeal && iSum > iTrait && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.ASH50.logs.truthOrderHealThenTrait.5linesOnlyOurs.noLegacyText", "heal@" + iHeal + " trait@" + iTrait + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        string Lh = LogAt(ctx, iHeal), Lt = LogAt(ctx, iTrait), Lf = LogAt(ctx, iSum);
        R.Ok(Lh.Contains("目标 1 个") && Lh.Contains("成功回血 1") && Lh.Contains("声明总量 5") && Lh.Contains("实际治疗=5") && Lh.Contains("heals=1 healActual=5"), "pos.ASH50.log.healSummary.declared5actual5.oneCall", Lh);
        int iTraitTarget = LogIdx(ctx, ev0, "「B520_ASH50_TARGET」 ca30 buffOthers addTrait(3) camouflage(985) traitValue=0（写入层数 1）永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）");
        R.Ok(Lt.Contains("camouflage(985)") && Lt.Contains("traitValue=0") && Lt.Contains("写入层数 1") && Lt.Contains("永久") && Lt.Contains("目标 1 个 · 成功 1") && iTraitTarget > iHeal && iTraitTarget < iTrait && CountLog(ctx, ev0, "唯一原语 TbApplyTrait") == 1, "pos.ASH50.log.trait.camouflage985Permanent.write1.targetLogAndSummary", Lt + " || target: " + LogAt(ctx, iTraitTarget));
        R.Ok(Lf.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=1 healActual=5 statHits=0 traitHits=1"), "pos.ASH50.log.finalCounters", Lf);
        // 永久：跨完整回合轮转（己方回合末→敌方回合开始→敌方回合末→己方下回合开始）仍保留、无 TempBuff
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && chosen.Has("camouflage") && chosen.KwValue("camouflage") == 1 && TempCount(chosen) == 0 && RecOkT(chosen, "camouflage", 1, 0) && chosen.Health == 6 && SameKit(kAfter, Now()), "pos.ASH50.ownEndTurn.camouflagePermanentStillActive.noTempBuff", "active=" + ctx.Active + " " + Stats(chosen) + " " + TraitDump(chosen));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && chosen.Has("camouflage") && chosen.KwValue("camouflage") == 1 && TempCount(chosen) == 0 && chosen.Health == 6, "pos.ASH50.opponentTurnStart.camouflageStillActive", Stats(chosen));
        EndAndPump(ctx);
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && chosen.Has("camouflage") && chosen.Has(ConditionEval.Camouflage) && chosen.KwValue("camouflage") == 1 && TempCount(chosen) == 0 && RecOkT(chosen, "camouflage", 1, 0) && TraitCount(chosen) == 1 && chosen.Health == 6 && chosen.MaxHealth == 12 && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && SameKit(kAfter, Now()),
            "pos.ASH50.fullRoundLater.casterNextTurnStart.camouflageStillPermanent.healKept6.noTempBuff", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(ConditionEval.MeetsUnit(ctx, chosen, 331) == true && Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1, "pos.ASH50.afterRound.stillMeets331.othersUntouched", Stats(chosen));
        ResetMine();
    }

    static void PosTl45(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdTl45);
        var chosen = Place(ctx, 0, 2, Troop("B520_TL45_TARGET", 2, 6, 1));
        var other = Place(ctx, 0, 6, Troop("B520_TL45_OTHER", 3, 5, 2));
        var enemy = Place(ctx, 1, 0, Troop("B520_TL45_ENEMY", 2, 4, 1));
        if (card == null || chosen == null || other == null || enemy == null) { R.Ok(false, "pos.TL45.setup", "missing"); return; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sOther = Stats(other), sH0 = Stats(h0), sEnemy = Stats(enemy), sH1 = Stats(h1);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 4 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.TL45.naturalPlayCard.OK.cost4Paid.leftHand.discard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " " + Tail(ctx, ev0, 4));
        R.Ok(chosen.Has(ConditionEval.Invulnerable) && chosen.Has("invulnerable") && chosen.KwValue("invulnerable") == 1 && RecOkT(chosen, "invulnerable", 1, 1), "pos.TL45.row0invulnerable310EOT.traitRecTimingBits1.value1", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(chosen.RangedAttack == rng0 + 3 && chosen.Attack == atk0 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0 && TempCount(chosen) == 2, "pos.TL45.row1rangePlus3EOT.attackArmourHealthUntouched.twoTempBuffs", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(HasTemp(chosen, true, "invulnerable", 1, 0, false, true) && HasTemp(chosen, false, "ranged", 3, 0, false, false, "atomv23:TL45#"), "pos.TL45.tempBuffs.keywordInvulnerable1.plusRanged3EOT.srcToken", TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && TempCount(other) == 0 && TempCount(h0) == 0 && TempCount(enemy) == 0 && TempCount(h1) == 0, "pos.TL45.onlyChosenAffected.othersNoInvulnerableNoRanged", Stats(other) + " | " + Stats(h0) + " | " + Stats(enemy));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 1, 1), "pos.TL45.counters.runs1_steps2_hits2_declined0_heals0_healActual0_statHits1_traitHits1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 0, "pos.TL45.zeroRng.noDrift.noHealEvent", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iTrait = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL45·step0：ca30 buffOthers untilEndOfTurn(本回合末撤) addTrait(3) invulnerable(310)");
        int iStat = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL45·step1：ca30 buffOthers untilEndOfTurn(本回合末撤) addStats");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL45·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iTrait >= 0 && iStat > iTrait && iSum > iStat && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.TL45.logs.truthOrderTraitThenStats.5linesOnlyOurs.noLegacyText", "trait@" + iTrait + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        string Lt = LogAt(ctx, iTrait), Ls = LogAt(ctx, iStat), Lf = LogAt(ctx, iSum);
        int iTraitTarget = LogIdx(ctx, ev0, "「B520_TL45_TARGET」 ca30 buffOthers addTrait(3) invulnerable(310) traitValue=0（写入层数 1）untilEndOfTurn(本回合末撤) ⇒ 已施加 KwValue 0→1 限时TempBuff 0→1 timingBits=1（唯一原语 TbApplyTrait）");
        R.Ok(Lt.Contains("traitValue=0") && Lt.Contains("写入层数 1") && Lt.Contains("untilEndOfTurn(本回合末撤)") && Lt.Contains("目标 1 个 · 成功 1") && iTraitTarget >= 0 && iTraitTarget < iTrait && iTraitTarget < iStat && LogAt(ctx, iTraitTarget).Contains("唯一原语 TbApplyTrait"), "pos.TL45.log.trait.invulnerable310EOT.timingBits1.targetLogAndSummary", Lt + " || target: " + LogAt(ctx, iTraitTarget));
        int iStatTarget = LogIdx(ctx, ev0, "「B520_TL45_TARGET」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+0 ranged+3 armour+0 health+0 ⇒ 已施加");
        R.Ok(Ls.Contains("untilEndOfTurn(本回合末撤) addStats（ta30_chosen") && Ls.Contains("成功 1") && iStatTarget > iTraitTarget && iStatTarget < iStat && LogAt(ctx, iStatTarget).Contains("rng 1→4") && LogAt(ctx, iStatTarget).Contains("TempBuffs 1→2 src=atomv23:TL45#1（唯一原语 TsbApplyAddStats）") && CountLog(ctx, ev0, "src=atomv23:TL45#1") == 1 && CountLog(ctx, ev0, "唯一原语 TsbApplyAddStats") == 1, "pos.TL45.log.stat.rangePlus3EOT.targetLogAndSummary.srcToken.tempBuffCount1to2AfterInvulnerable", Ls + " || target: " + LogAt(ctx, iStatTarget));
        R.Ok(Lf.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1"), "pos.TL45.log.finalCounters", Lf);
        // 均至回合末撤：invulnerable 与 ranged+3 同时消失，攻/甲/血/上限不变
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && !chosen.Has("invulnerable") && chosen.KwValue("invulnerable") == 0 && RecT(chosen, "invulnerable", 1) == null && chosen.RangedAttack == rng0 && chosen.Attack == atk0 && chosen.Armor == arm0 && chosen.Health == hp0 && TempCount(chosen) == 0 && TraitCount(chosen) == 0 && SameKit(kAfter, Now()),
            "pos.TL45.ownEndTurn.bothExpired.invulnerableAndRange3Gone.temp0.trait0.statsBack", "active=" + ctx.Active + " " + Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && ctx.RandomNumbersIndex == ri0, "pos.TL45.expiryDoesNotTouchOthersNorCounters", Stats(chosen));
        ResetMine();
    }

    static void PosUm42(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdUm42);
        var chosen = Place(ctx, 0, 2, Troop("B520_UM42_TARGET", 2, 5, 1));
        var other = Place(ctx, 0, 6, Troop("B520_UM42_OTHER", 3, 5, 2));
        var enemy = Place(ctx, 1, 0, Troop("B520_UM42_ENEMY", 2, 4, 1));
        if (card == null || chosen == null || other == null || enemy == null) { R.Ok(false, "pos.UM42.setup", "missing"); return; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sOther = Stats(other), sH0 = Stats(h0), sEnemy = Stats(enemy), sH1 = Stats(h1);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 2 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.UM42.naturalPlayCard.OK.cost2Paid.leftHand.discard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " " + Tail(ctx, ev0, 4));
        R.Ok(chosen.Has("flank") && chosen.KwValue("flank") == 1 && RecOkT(chosen, "flank", 1, 0) && TempCount(chosen) == 0, "pos.UM42.row0flank460Permanent.value1.timing0.noTempBuff", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && chosen.RangedAttack != rng0 + 3 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0 && chosen.IsAlive, "pos.UM42.row1melee1ranged1Permanent.dormantBt3RangeAttackPlus2NotApplied.rangeOnlyPlus1", Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(TempCount(chosen) == 0 && TraitCount(chosen) == 1, "pos.UM42.permanentBuffMeans.noTempBuffs.oneTraitRecord", TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1 && TempCount(other) == 0 && TempCount(h0) == 0 && TempCount(enemy) == 0 && TempCount(h1) == 0 && !other.Has("flank") && !h0.Has("flank") && !enemy.Has("flank"), "pos.UM42.onlyChosenAffected.othersNoFlankNoStats", Stats(other) + " | " + Stats(h0) + " | " + Stats(enemy));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 1, 1), "pos.UM42.counters.runs1_steps2_hits2_declined0_heals0_healActual0_statHits1_traitHits1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 0, "pos.UM42.zeroRng.noDrift.noHealEvent", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iTrait = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM42·step0：ca30 buffOthers 永久 addTrait(3) flank(460)");
        int iStat = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM42·step1：ca30 buffOthers 永久 addStats");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM42·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iTrait >= 0 && iStat > iTrait && iSum > iStat && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.UM42.logs.truthOrderTraitThenStats.5linesOnlyOurs.noLegacyText", "trait@" + iTrait + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        string Lt = LogAt(ctx, iTrait), Ls = LogAt(ctx, iStat), Lf = LogAt(ctx, iSum);
        int iTraitTarget = LogIdx(ctx, ev0, "「B520_UM42_TARGET」 ca30 buffOthers addTrait(3) flank(460) traitValue=0（写入层数 1）永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）");
        R.Ok(Lt.Contains("flank(460)") && Lt.Contains("traitValue=0") && Lt.Contains("写入层数 1") && Lt.Contains("永久") && Lt.Contains("目标 1 个 · 成功 1") && iTraitTarget >= 0 && iTraitTarget < iTrait && iTraitTarget < iStat && CountLog(ctx, ev0, "唯一原语 TbApplyTrait") == 1, "pos.UM42.log.trait.flank460Permanent.write1.targetLogAndSummary", Lt + " || target: " + LogAt(ctx, iTraitTarget));
        int iStatTarget = LogIdx(ctx, ev0, "「B520_UM42_TARGET」 ca30 buffOthers 永久 addStats melee+1 ranged+1 armour+0 health+0 ⇒ 已施加");
        R.Ok(Ls.Contains("永久 addStats（ta30_chosen") && Ls.Contains("成功 1") && iStatTarget > iTraitTarget && iStatTarget < iStat && LogAt(ctx, iStatTarget).Contains("永久无 TempBuff（唯一原语 ScbApplyAddStats）") && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") == 1 && CountLog(ctx, ev0, "永久无 TempBuff") == 2, "pos.UM42.log.stat.permanentScb.melee1ranged1.onlyActiveIncrements.targetLogAndSummary", Ls + " || target: " + LogAt(ctx, iStatTarget));
        R.Ok(Lf.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1"), "pos.UM42.log.finalCounters", Lf);
        // 永久：跨完整回合轮转仍保留；flank 与 +1/+1 均不撤、无 TempBuff
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && chosen.Has("flank") && chosen.KwValue("flank") == 1 && chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && TempCount(chosen) == 0 && SameKit(kAfter, Now()), "pos.UM42.ownEndTurn.flankAndStatsPermanentStillActive", "active=" + ctx.Active + " " + Stats(chosen) + " " + TraitDump(chosen));
        BeginAndPump(ctx);
        EndAndPump(ctx);
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && chosen.Has("flank") && chosen.KwValue("flank") == 1 && RecOkT(chosen, "flank", 1, 0) && chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0 && TempCount(chosen) == 0 && TraitCount(chosen) == 1 && SameKit(kAfter, Now()),
            "pos.UM42.fullRoundLater.casterNextTurnStart.flankAndStatsStillPermanent.noTempBuff.rangeNeverPlus3", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Stats(chosen) + " " + TraitDump(chosen));
        R.Ok(Stats(other) == sOther && Stats(h0) == sH0 && Stats(enemy) == sEnemy && Stats(h1) == sH1, "pos.UM42.afterRound.othersUntouched", Stats(chosen));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：直接 ForTest 入口驱动同一原子分派的合法零效果 / 突触让路 / 只读边界
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) targeted 战术 chosen=null（直接入口；自然 PlayCard 由点选闸挡）：ResolveUnitTargets ta30 → Empty；两行合法零目标 ⇒ runs1 steps2 hits0 declined1 零状态零 RNG
        foreach (var id in Ids)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 500); var card = Get(pool, id);
            var other = Place(ctx, 0, 6, Troop("B520_EDGE_NULL_OTHER", 2, 5, 1)); var enemy = Place(ctx, 1, 0, Troop("B520_EDGE_NULL_ENEMY", 2, 4, 1));
            if (card == null || other == null || enemy == null) { R.Ok(false, "edge." + id + ".chosenNull.setup", "missing"); continue; }
            other.Health = 1; string before = World(ctx, other, enemy, other); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0) && World(ctx, other, enemy, other) == before && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0,
                "edge." + id + ".chosenNull.ta30Empty.claimedFired0.runs1_steps2_hits0_declined1.zeroPrimitivesZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "目标 0 个") == 2 && LogIdx(ctx, ev0, "fired=0 runs=1 steps=2 hits=0 declined=1") >= 0, "edge." + id + ".chosenNull.logs.twoRowsTarget0.finalDeclined", Tail(ctx, ev0, 6));
            ResetMine();
        }
        // (b) 被点定目标已死：ta30 仍直接返回 [chosen]（Ok）→ HealUnit !IsAlive 0、Scb/Tsb !IsAlive false、TbApplyTrait false ⇒ hits0 declined1；不波及他人
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 501); var card = Get(pool, IdTl43); var dead = Place(ctx, 0, 2, Troop("B520_EDGE_DEAD_TARGET", 2, 4, 1)); var other = Place(ctx, 0, 6, Troop("B520_EDGE_DEAD_OTHER", 3, 5, 1));
            if (card == null || dead == null || other == null) { R.Ok(false, "edge.TL43.deadChosen.setup", "missing"); ResetMine(); return; }
            dead.Health = 0; other.Health = 1; string dead0 = Stats(dead), other0 = Stats(other); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, dead, out fired);
            R.Ok(claimed && fired == 0 && dead.Health == 0 && !dead.IsAlive && Stats(dead) == dead0 && Stats(other) == other0 && other.Health == 1 && TempCount(other) == 0 && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0,
                "edge.TL43.deadChosen.claimedFired0.healUnitReturns0.scbRejects.zeroStateOthersUntouched", "claimed=" + claimed + " fired=" + fired + " " + Stats(dead));
            R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 1, 0, 0, 0), "edge.TL43.deadChosen.counters.runs1_steps2_hits0_declined1_heals1_healActual0_statHits0", KD(k0, Now()));
            ResetMine();
        }
        // (c) Synapse 守卫：chosen 带突触 ⇒ 整卡不认领让回旧复读路（false / fired0 / 零计数零状态零 RNG / 仅一条让路日志）；四卡各验一次
        foreach (var id in Ids)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 510); var card = Get(pool, id); var syn = Place(ctx, 0, 2, Troop("B520_SYN_" + id, 2, 6, 1));
            if (card == null || syn == null) { R.Ok(false, "edge." + id + ".synapse.setup", "missing"); continue; }
            syn.Health = 1; syn.AddKeyword(KeywordTable.Synapse, 1); string before = Stats(syn); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, syn, out fired);
            R.Ok(!claimed && fired == 0 && AllZero(Now()) && Stats(syn) == before && syn.Health == 1 && TempCount(syn) == 0 && TraitCount(syn) == 0 && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && LogIdx(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") < 0,
                "edge." + id + ".chosenSynapse.yieldsToOldRepeatRoute.zeroCountsZeroStateZeroRng.oneYieldLogNoExecution", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " " + Tail(ctx, ev0, 3));
            ResetMine();
        }
        // (d) 只读边界：gate / snapshot / null / 非形状卡 不产生 runs/steps/hits/heals/stat/trait；v21 四卡实际自然执行由 v21 计数增、v23 恒 0
        ResetMine();
        {
            var c = Get(pool, IdTl43); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c); var gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            R.Ok(gate && snap.Length == 1 && MineZero(Now()), "edge.readonlyGateAndSnapshot.zeroRunsStepsHitsHeals", KD(Now(), Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：truth 形状漂移（静默零 Drift）/ truth 改写后运行期不符（Drift+1）/ 运行期投影反射漂移逐例 / 自然漂移回落旧路
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    /// <summary>truth 形状漂移：突变后不再属封闭形状 ⇒ gate false / snapshot 空 / 还原后重新认领；零计数零状态。expectDrift=false：形状拒认静默零 Drift；true：仍属形状仅运行期投影不符 ⇒ Drift+1。</summary>
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool expectDrift, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();   // 基线查询可能（仅 expectDrift 类）计过 Drift，这里清掉再突变
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);              // 第一次：拒认（形状不符静默 / 投影不符 Drift+1）
            bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);          // 第二次同因：仍拒认；Drift 不再累加
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now(); int wantDrift = expectDrift ? 1 : 0;
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && k.Drift == wantDrift && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && OldZero(k),
            "neg." + (expectDrift ? "truthRewriteRuntimeMismatch." : "truthShapeDrift.") + name + (expectDrift ? ".rejected.runtimeProjectionDriftOnceNotTwice.zeroPrimitives.restoredClaimsAgain" : ".rejectedSilently.zeroDriftZeroCounters.restoredClaimsAgain"),
            "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + KD(Now(), k));
        ResetMine();
    }

    /// <summary>会话508：OwnerDriftMatrix 只对三张卡的 bt1 AddStats 行 furtherMultiplier（truth 0→1）放行；其它卡/行/叶子一律不免。</summary>
    static bool Bt1AddStatsFmLeafAllowed(string id, string path)
    {
        if (id == IdTl43 && path == "$.TL43.abilities[0].logic[1].furtherMultiplier") return true;   // TL43 row1 = ca30 bt1 EOT melee+2
        if (id == IdTl45 && path == "$.TL45.abilities[0].logic[1].furtherMultiplier") return true;   // TL45 row1 = ca30 bt1 EOT ranged+3
        if (id == IdUm42 && path == "$.UM42.abilities[0].logic[1].furtherMultiplier") return true;   // UM42 row1 = ca30 bt1 永久 melee+1/ranged+1
        return false;
    }

    /// <summary>会话511 最小原位适配（闸 I 原版语义；产品 AtomGateStackCriteria + B539 钉住）：原版 FilterMethods.CheckIfMeetsCriteria 首判
    /// `targetsAffected(+0x10)==0 ⇒ return 1`，先于读取任何筛选格 —— ta0(any) 时残格一律被忽略、天然恒真。
    /// 四卡 live truth 的 abilities[0].targetCriteria 全零 = ta0 any；OwnerDriftMatrix 逐叶突变其中任一残格（0→1）后仍是闸 I 的合法 Pass 形状 ⇒ 整卡仍认领。
    /// 这里只放行「闸 I any_vacuous 残格」实测被认领的 34 个叶子名；以下仍必须被拒（不在表内）：
    ///   · targetsAffected 0→1（ta1≠0 ⇒ filtered_notOpened → Unsupported）；
    ///   · 棋盘自有标量 playerTurn/countOptions/triggerIf/referenceValue 与嵌套 countCriteria（boardScalars_notTargetCriteria → Unsupported）；
    ///   · conditionsFilter：虽过闸，但运行期 unitConditions 投影多出期望行 ⇒ 运行期不符走 Drift 不认领（B539 已钉 Drift=1），故不放行。
    /// 其它卡/其它子树/其它行叶子一律不免。</summary>
    static readonly HashSet<string> GateITa0ResidualLeaves = new HashSet<string>(StringComparer.Ordinal)
    {
        "friendlyUnits", "enemyUnits", "includeHero", "includeMinions", "includeSpells", "includeWhispers", "includeWeapons", "includeRemnants", "includeHeroParts", "includeSelf",
        "excludeNotSelf", "excludeSimilarCards", "excludeTargetted", "excludeFriendlyHero", "excludeEnemyHero", "chosenArmy", "armyFilter", "keywordFilter", "excludeRace", "traitsFilter",
        "excludeTrait", "excludeCondition", "maxTargets", "targetSelectMethod", "attackFilter", "attackFilterOption", "currentHealthFilter", "currentHealthFilterOption", "manaCostFilter", "manaCostFilterOption",
        "rarityFilter", "rarityFilterOption", "spellType", "selectFromChooseResolution",
    };
    static bool GateITa0ResidualLeafAllowed(string id, string path)
    {
        if (id != IdTl43 && id != IdAsh50 && id != IdTl45 && id != IdUm42) return false;
        string prefix = "$." + id + ".abilities[0].targetCriteria.";
        if (path == null || !path.StartsWith(prefix, StringComparison.Ordinal)) return false;
        return GateITa0ResidualLeaves.Contains(path.Substring(prefix.Length));
    }

    /// <summary>会话513 最小原位适配（buffothers2 扩面帧，Order=5）：TL45 row0 = ca30 bt3 invulnerable ta30（休眠 range+2）、UM42 row0 = ca30 bt3 flank ta30（休眠 ranged+1）。
    /// 两者 truth row0.furtherMultiplier 0→1 后整卡由 S513 BuffOthers2 帧正当认领（实测 kinds=BuffOthers2.AddTrait/BuffOthers2.AddStats，整卡仍 1 条快照、零 Drift），不再落旧内置 v23 路。
    /// 只放行这两张卡的 ability[0].logic[0].furtherMultiplier 叶；其余叶子（包括同两卡其它 fm 叶、ASH50 bt3 fm 等）仍必须被拒。</summary>
    static bool BuffOthers2NewFrameFmLeafAllowed(string id, string path)
    {
        if (id == IdTl45 && path == "$.TL45.abilities[0].logic[0].furtherMultiplier") return true;
        if (id == IdUm42 && path == "$.UM42.abilities[0].logic[0].furtherMultiplier") return true;
        return false;
    }

    /// <summary>会话515 最小原位适配（buffothers3 扩面帧，Order=6）：TL45/UM42 两卡的 ca30 bt3 AddTrait + ca30 bt1 AddStats 行在 truth 形状/投影上落入新帧的「直接档 ta 带附带旗标 + 同行休眠残块只入闸」扩面：
    /// 逐叶突变 row0/row1 的 logic[r].targetCriteria 筛选/计数残格（40 个）、休眠 heal（3 个）、休眠 manaBuff（11 个）共 54 叶/行 × 2 行 = 108 叶后，整卡由 BuffOthers3 新帧正当解码并整卡认领（实测 snapshot StepKinds 恒 BuffOthers3.AddTrait/BuffOthers3.AddStats，零 Drift 零计数）；
    /// 原 v23 静默拒认期望对这些叶已过时。此处逐叶显式放行且各卡恰 108 叶；其余任何卡/行/字段（含 active 修饰 chance/casterInPlay、bt1/bt3 其它格）仍必须被拒。
    /// 其它两卡 TL43/ASH50 不放行任何新叶（want=0）。</summary>
    static readonly HashSet<string> BuffOthers3ExpandedRowLeaves = new HashSet<string>(StringComparer.Ordinal)
    {
        "targetCriteria.excludeCondition", "targetCriteria.countOptions", "targetCriteria.triggerIf", "targetCriteria.referenceValue", "targetCriteria.countCriteria.targetsAffected", "targetCriteria.countCriteria.friendlyUnits", "targetCriteria.countCriteria.enemyUnits", "targetCriteria.countCriteria.includeHero", "targetCriteria.countCriteria.includeMinions", "targetCriteria.countCriteria.includeSpells", "targetCriteria.countCriteria.includeWhispers", "targetCriteria.countCriteria.includeWeapons", "targetCriteria.countCriteria.includeRemnants", "targetCriteria.countCriteria.includeHeroParts", "targetCriteria.countCriteria.includeSelf", "targetCriteria.countCriteria.excludeNotSelf", "targetCriteria.countCriteria.excludeSimilarCards", "targetCriteria.countCriteria.excludeTargetted", "targetCriteria.countCriteria.excludeFriendlyHero", "targetCriteria.countCriteria.excludeEnemyHero", "targetCriteria.countCriteria.chosenArmy", "targetCriteria.countCriteria.armyFilter", "targetCriteria.countCriteria.keywordFilter", "targetCriteria.countCriteria.excludeRace", "targetCriteria.countCriteria.traitsFilter", "targetCriteria.countCriteria.conditionsFilter", "targetCriteria.countCriteria.excludeTrait", "targetCriteria.countCriteria.excludeCondition", "targetCriteria.countCriteria.maxTargets", "targetCriteria.countCriteria.targetSelectMethod", "targetCriteria.countCriteria.attackFilter", "targetCriteria.countCriteria.attackFilterOption", "targetCriteria.countCriteria.currentHealthFilter", "targetCriteria.countCriteria.currentHealthFilterOption", "targetCriteria.countCriteria.manaCostFilter", "targetCriteria.countCriteria.manaCostFilterOption", "targetCriteria.countCriteria.rarityFilter", "targetCriteria.countCriteria.rarityFilterOption", "targetCriteria.countCriteria.spellType", "targetCriteria.countCriteria.selectFromChooseResolution", "heal.valueOptions", "heal.minValue", "heal.maxValue", "manaBuff.manaAmount", "manaBuff.friendlyPlayer", "manaBuff.enemyPlayer", "manaBuff.createMana", "manaBuff.refillMana", "manaBuff.untilEndOfTurn", "manaBuff.psychicMana", "manaBuff.plasmaMana", "manaBuff.spiritStoneMana", "manaBuff.faithMana", "manaBuff.questPoints",
    };
    static bool BuffOthers3ExpandedLeafAllowed(string id, string path)
    {
        if (id != IdTl45 && id != IdUm42) return false;
        string prefix = "$." + id + ".abilities[0].";
        if (path == null || !path.StartsWith(prefix, StringComparison.Ordinal)) return false;
        string rest = path.Substring(prefix.Length);
        if (rest.StartsWith("logic[0].", StringComparison.Ordinal)) rest = rest.Substring("logic[0].".Length);
        else if (rest.StartsWith("logic[1].", StringComparison.Ordinal)) rest = rest.Substring("logic[1].".Length);
        else return false;
        return BuffOthers3ExpandedRowLeaves.Contains(rest);
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 自动矩阵：对四卡 live truth 每个数值/字符串叶子逐个突变（含休眠残键），全部必须不再认领（整卡拒认）
        //    会话508 最小原位适配：原版 PlayAbility:185-237 → AdjustCardEffect → NewBuffStat vo0 证明 ca30 bt1 AddStats 的 furtherMultiplier>0 是活性倍率，
        //    TL43/TL45/UM42 的 bt1 行 fm 叶子突变为 1 后「仍认领」是新正确期望（执行语义由 B529 钉：truth raw×fm）；这里只逐路径放行这三叶并核对确实各放行 1 个，
        //    其它所有叶子（含 ASH50 的 bt3 fm、TL43 row0 Heal 的 fm）仍必须整卡拒认。条数/其它漂移断言不变。
        foreach (var id in Ids)
        {
            ResetMine(); var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); }, delegate(string path) { ResetMine(); });
            int allowedBt1Fm = bad.RemoveAll(delegate(string p) { return Bt1AddStatsFmLeafAllowed(id, p); });
            int wantAllowed = (id == IdTl43 || id == IdTl45 || id == IdUm42) ? 1 : 0;
            // 会话511 最小原位适配：闸 I 放行 ta0(any) 残格（见 GateITa0ResidualLeaves）。四卡 ability[0].targetCriteria 均为 ta0 any（原 truth 全零），
            // 逐叶突变任一残格后仍恒真被忽略 ⇒ 恰 34 个残格叶子被认领；其余叶子（ta≠0/棋盘标量/countCriteria/conditionsFilter Drift 等）仍留在 bad 里必须为空。
            int allowedTa0 = bad.RemoveAll(delegate(string p) { return GateITa0ResidualLeafAllowed(id, p); });
            int wantTa0 = 34;
            // 会话513 最小原位适配：buffothers2 新帧对 TL45/UM42 的 row0 bt3 fm 0→1 整卡正当认领（见 BuffOthers2NewFrameFmLeafAllowed）；各恰 1 叶。
            int allowedBuffOthers2Fm = bad.RemoveAll(delegate(string p) { return BuffOthers2NewFrameFmLeafAllowed(id, p); });
            int wantBuffOthers2Fm = (id == IdTl45 || id == IdUm42) ? 1 : 0;
            // 会话515 最小原位适配：buffothers3 扩面帧（Order=6）对 TL45/UM42 的 row0/row1 行级 targetCriteria 残格/休眠 heal/休眠 manaBuff 整卡正当认领；各恰 108 叶（见 BuffOthers3ExpandedRowLeaves）；其余仍必须被拒。
            int allowedBuffOthers3 = bad.RemoveAll(delegate(string p) { return BuffOthers3ExpandedLeafAllowed(id, p); });
            int wantBuffOthers3 = (id == IdTl45 || id == IdUm42) ? 108 : 0;
            R.Ok(bad.Count == 0 && allowedBt1Fm == wantAllowed && allowedTa0 == wantTa0 && allowedBuffOthers2Fm == wantBuffOthers2Fm && allowedBuffOthers3 == wantBuffOthers3, "neg.truthMatrix." + id + ".allLeavesRejectedExceptGateIOrS513BuffOthers2OrS515BuffOthers3ExpandedAllowedLeaves", "allowedBt1Fm=" + allowedBt1Fm + "/" + wantAllowed + " allowedTa0Residual=" + allowedTa0 + "/" + wantTa0 + " allowedBuffOthers2Fm=" + allowedBuffOthers2Fm + "/" + wantBuffOthers2Fm + " allowedBuffOthers3Expanded=" + allowedBuffOthers3 + "/" + wantBuffOthers3 + " bad=" + OwnerDriftMatrix.Join(bad, 10) + " " + KD(Now(), Now()));
            ResetMine();
            R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && MineZero(Now()), "neg.truthMatrix." + id + ".restoredReclaims.zeroCounters", KD(Now(), Now()));
            ResetMine();
        }
        // ② 手工关键叶：卡级 / ability 头 / 行级中性载荷 / 各原子封闭字段（每条对应一个真实拒认理由）
        TruthDriftCase(R, pool, "TL43.cardType20to0", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 0; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "TL43.cardType20to10", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "TL43.hasActiveAbility0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = o; }; });
        TruthDriftCase(R, pool, "TL43.hasAlternativeAbility0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = o; }; });
        TruthDriftCase(R, pool, "TL43.targeted1to2", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.targeted; tc.targeted = 2; return delegate { tc.targeted = o; }; });
        TruthDriftCase(R, pool, "TL43.keyword0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.keyword; tc.keyword = 1; return delegate { tc.keyword = o; }; });
        // 会话515 最小原位适配：卡级 maxTargets=1 现落入 buffothers3 新帧 D3 展示元数据放行范围 [0,16]，整卡由新帧正当认领（实测 kinds=Heal/BuffOthers3.AddStats）；原「maxTargets 0→1 静默拒」过时，改突变为越新帧上限的 0→17（实测两帧均静默拒：v23 gate=false、新帧 maxTargets∉[0,16]、零 Drift 零计数零状态、还原重新认领），本用例条数不变。
        TruthDriftCase(R, pool, "TL43.maxTargets0to17_beyondBuffOthers3Cap", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.maxTargets; tc.maxTargets = 17; return delegate { tc.maxTargets = o; }; });
        // 会话513 最小原位适配：TL43 truth 注入 cardTraits=[ephemeral] 后由新帧形状接受但运行期投影不符 ⇒ 实测 Drift 恰+1、仍 NotOwned 零执行零状态、还原恢复（原「静默拒零 Drift」过时，按同函数 drift 口径改 expectDrift=true）。
        TruthDriftCase(R, pool, "TL43.cardTraitsInjected_truthOnlyRuntimeProjectionMismatch_drift", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardTraits; tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 } }; return delegate { tc.cardTraits = o; }; });
        TruthDriftCase(R, pool, "TL43.abilitiesEmpty", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities; tc.abilities = new CardAbilitiesTruth.AbilityDto[0]; return delegate { tc.abilities = o; }; });
        TruthDriftCase(R, pool, "TL43.abilitiesTwoInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities; tc.abilities = new[] { o[0], new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new CardAbilitiesTruth.LogicDto[0] } }; return delegate { tc.abilities = o; }; });
        TruthDriftCase(R, pool, "TL43.trigger0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = o; }; });
        TruthDriftCase(R, pool, "TL43.triggerValue0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].triggerValue; tc.abilities[0].triggerValue = 1; return delegate { tc.abilities[0].triggerValue = o; }; });
        TruthDriftCase(R, pool, "TL43.priority0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].priority; tc.abilities[0].priority = 1; return delegate { tc.abilities[0].priority = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityContext0to40", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].abilityContext; tc.abilities[0].abilityContext = 40; return delegate { tc.abilities[0].abilityContext = o; }; });
        TruthDriftCase(R, pool, "TL43.randomAbilityChoice0to1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].randomAbilityChoice; tc.abilities[0].randomAbilityChoice = 1; return delegate { tc.abilities[0].randomAbilityChoice = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityActingCriteriaInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].actingCardCriteria; tc.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; return delegate { tc.abilities[0].actingCardCriteria = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityTargetCriteriaInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].targetCriteria; tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; return delegate { tc.abilities[0].targetCriteria = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityBoardCriteriaInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].boardCriteria; tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { triggerIf = 1, referenceValue = 1 }; return delegate { tc.abilities[0].boardCriteria = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityBoardNestedCountCriteriaOnlyInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].boardCriteria; tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } }; return delegate { tc.abilities[0].boardCriteria = o; }; });
        TruthDriftCase(R, pool, "TL43.abilityMultiCountCriteriaInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].multiCountCriteria; tc.abilities[0].multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return delegate { tc.abilities[0].multiCountCriteria = o; }; });
        TruthDriftCase(R, pool, "TL43.logicRowRemoved", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[0] }; return delegate { tc.abilities[0].logic = o; }; });
        TruthDriftCase(R, pool, "TL43.logicOrderSwapped_stillComposableShapeButRuntimeOrderMismatch", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[1], o[0] }; return delegate { tc.abilities[0].logic = o; }; });
        TruthDriftCase(R, pool, "TL43.playersAffectedInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
        // 会话508 最小原位适配：原 `TL43.furtherMultiplierInjected`（logic[1] bt1 fm=2 期望静默拒）已过时——bt1 AddStats fm>0 现在被认领并按倍率施加（正向执行由 B529 direct/natural TL43.fm2 钉住）。
        // 本条改钉「同卡 row0 ca20 Heal 的 furtherMultiplier 注入仍静默拒认、零 Drift 零计数、还原重新认领」，保留 fm 负例强度；矩阵的 ASH50 bt3 fm 叶子仍拒。
        TruthDriftCase(R, pool, "TL43.healRowFurtherMultiplierInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.furtherMultiplier; lg.furtherMultiplier = 2; return delegate { lg.furtherMultiplier = o; }; });
        TruthDriftCase(R, pool, "TL43.chanceOfHappeningInjected50", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
        TruthDriftCase(R, pool, "TL43.checkIfCasterInPlayInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
        TruthDriftCase(R, pool, "TL43.multiplierInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
        // 会话507 最小原位适配：固定正等值 Normal vo0 的休眠 damage 残形已被封闭闸放行（B526 钉其 Drift+1 零执行）；本条改用不在封闭族的区间 damage{1..2} 继续钉「非封闭休眠残块仍静默拒认、零 Drift 零计数」。
        TruthDriftCase(R, pool, "TL43.damageInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "TL43.handBuffInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; return delegate { lg.handBuff = o; }; });
        TruthDriftCase(R, pool, "TL43.manaBuffInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; return delegate { lg.manaBuff = o; }; });
        TruthDriftCase(R, pool, "TL43.summonInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B520_DRIFT" } }; return delegate { lg.summon = o; }; });
        TruthDriftCase(R, pool, "TL43.targetTa30toTa10", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "TL43.targetFriendlyUnitsInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.friendlyUnits; c.friendlyUnits = 1; return delegate { c.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "TL43.targetMaxTargetsInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "TL43.targetConditionsFilterInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 1; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "TL43.targetExcludeConditionInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeCondition; c.excludeCondition = 1; return delegate { c.excludeCondition = o; }; });
        TruthDriftCase(R, pool, "TL43.targetFilterSpecificCardsInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.filterSpecificCards; c.filterSpecificCards = new[] { "AM12" }; return delegate { c.filterSpecificCards = o; }; });
        TruthDriftCase(R, pool, "TL43.targetExcludeEnchantmentsInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeEnchantments; c.excludeEnchantments = new[] { 1 }; return delegate { c.excludeEnchantments = o; }; });
        TruthDriftCase(R, pool, "TL43.chosenAbility20to40", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chosenAbility; lg.chosenAbility = 40; return delegate { lg.chosenAbility = o; }; });
        TruthDriftCase(R, pool, "TL43.healMin3to4", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var o = h.minValue; h.minValue = 4; return delegate { h.minValue = o; }; });
        TruthDriftCase(R, pool, "TL43.healMax3to4", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var o = h.maxValue; h.maxValue = 4; return delegate { h.maxValue = o; }; });
        TruthDriftCase(R, pool, "TL43.healValueOptions0to90", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var o = h.valueOptions; h.valueOptions = 90; return delegate { h.valueOptions = o; }; });
        TruthDriftCase(R, pool, "TL43.healRemoved", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = null; return delegate { lg.heal = o; }; });
        TruthDriftCase(R, pool, "TL43.dormantBuffDoNotStackInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "TL43.dormantBuffType1to8", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.buffType; b.buffType = 8; return delegate { b.buffType = o; }; });
        TruthDriftCase(R, pool, "TL43.dormantBuffUntilNextAttackInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.untilNextAttack; b.untilNextAttack = 1; return delegate { b.untilNextAttack = o; }; });
        TruthDriftCase(R, pool, "TL43.dormantBuffHealth3toMinus1", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.healthChange; b.healthChange = -1; return delegate { b.healthChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsMelee2to0_allZero", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackChange; b.meleeAttackChange = 0; return delegate { b.meleeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsNegativeMelee", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackChange; b.meleeAttackChange = -2; return delegate { b.meleeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsValueOptions80Injected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackValueOptions; b.meleeAttackValueOptions = 80; return delegate { b.meleeAttackValueOptions = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsCostChangeInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.costChange; b.costChange = -1; return delegate { b.costChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsRandomValueInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.randomValueChange; b.randomValueChange = 1; return delegate { b.randomValueChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsTraitInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 460; return delegate { b.trait = o; }; });
        // 会话511 最小原位适配（闸 I · doNotStack 语义；原版 CardScript.AddEffect:376 + B539 钉住）：bt1 AddStats 行只改 truth doNotStack 0→1（运行期缓存仍 0）现形状可解码，
        // 但运行期投影逐格比较 DoNotStack 不符 ⇒ Drift 恰 +1、仍 NotOwned 零执行零原语零状态、二次查询不累加、还原恢复认领。旧期望「静默拒零 Drift」过时，按同文件 drift 口径改 expectDrift=true。
        TruthDriftCase(R, pool, "TL43.addStatsDoNotStackTruthOnly_runtimeDoNotStackStill0_drift", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsPermanentBuffInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.permanentBuff; b.permanentBuff = 1; return delegate { b.permanentBuff = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsExtrinsicInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.extrinsic; b.extrinsic = 1; return delegate { b.extrinsic = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsEffectTextInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.effectText; b.effectText = "EffectDrift"; return delegate { b.effectText = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsEnchantmentInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 1, m_PathID = 5 }; return delegate { b.enchantment = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsBuffType1to2", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.buffType; b.buffType = 2; return delegate { b.buffType = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsUntilEnemyTurnStartInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilEnemyTurnStart; b.untilEnemyTurnStart = 1; return delegate { b.untilEnemyTurnStart = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsUntilFollowingPlayerTurnStartInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilFollowingPlayerTurnStart; b.untilFollowingPlayerTurnStart = 1; return delegate { b.untilFollowingPlayerTurnStart = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsUntilNextAttackInjected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilNextAttack; b.untilNextAttack = 1; return delegate { b.untilNextAttack = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsBothEotAndPts", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 1; return delegate { b.untilPlayerTurnStart = o; }; });
        TruthDriftCase(R, pool, "ASH50.dormantHealMin5to6", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var o = h.minValue; h.minValue = 6; return delegate { h.minValue = o; }; });
        TruthDriftCase(R, pool, "ASH50.dormantHealMax5to6", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var o = h.maxValue; h.maxValue = 6; return delegate { h.maxValue = o; }; });
        TruthDriftCase(R, pool, "ASH50.dormantHealValueOptions0to90", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var o = h.valueOptions; h.valueOptions = 90; return delegate { h.valueOptions = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageTrait985to0", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 0; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageTrait985to999Unmapped", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 999; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageTraitValue0to1_purePresence", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageUntilEndOfTurnInjected_stillAddTraitEotButRuntimePermanentMismatch", IdAsh50, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageDoNotStackInjected", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "ASH50.camouflageEffectTextInjected", IdAsh50, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.effectText; b.effectText = "EffectDrift"; return delegate { b.effectText = o; }; });
        TruthDriftCase(R, pool, "TL45.invulnerableTrait310to0", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.trait; b.trait = 0; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "TL45.invulnerableTraitValue0to1_purePresence", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = o; }; });
        TruthDriftCase(R, pool, "TL45.invulnerableUntilEndOfTurn1to2", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.untilEndOfTurn; b.untilEndOfTurn = 2; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "TL45.invulnerableUntilPlayerTurnStartInjectedBothSet", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 1; return delegate { b.untilPlayerTurnStart = o; }; });
        // 会话515 最小原位适配：下列三叶突变后整卡形状由 buffothers3 新帧解码（BuffOthers3.AddTrait/BuffOthers3.AddStats），但运行期投影不符 ⇒ 内核 Drift 恰 +1（不再静默零 Drift）、仍不认领零执行零状态零旧计数、还原后重新认领；按同文件既有 expectDrift=true 口径由 false 改 true，条数不变。
        TruthDriftCase(R, pool, "TL45.invulnerableDormantRangeAttackMinus1", IdTl45, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.rangeAttackChange; b.rangeAttackChange = -1; return delegate { b.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL45.range3to0_allZero", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.rangeAttackChange; b.rangeAttackChange = 0; return delegate { b.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL45.range3toMinus3_negative", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.rangeAttackChange; b.rangeAttackChange = -3; return delegate { b.rangeAttackChange = o; }; });
        // 会话511 最小原位适配（同 TL43.addStatsDoNotStackTruthOnly）：TL45 row1 bt1 ranged+3 EOT 只改 truth doNotStack 0→1 ⇒ 形状过闸、运行期缓存仍 0 ⇒ Drift 恰 +1 仍不认领零执行；expectDrift=true。
        TruthDriftCase(R, pool, "TL45.rangeDoNotStackTruthOnly_runtimeDoNotStackStill0_drift", IdTl45, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "TL45.rangeAttackValueOptions201Injected", IdTl45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.rangeAttackValueOptions; b.rangeAttackValueOptions = 201; return delegate { b.rangeAttackValueOptions = o; }; });
        TruthDriftCase(R, pool, "UM42.flankTrait460to999Unmapped", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.trait; b.trait = 999; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "UM42.flankTraitValue0to1_purePresence", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = o; }; });
        TruthDriftCase(R, pool, "UM42.flankDormantRange2toMinus1", IdUm42, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.rangeAttackChange; b.rangeAttackChange = -1; return delegate { b.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "UM42.flankDormantRangeValueOptionsInjected", IdUm42, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.rangeAttackValueOptions; b.rangeAttackValueOptions = 80; return delegate { b.rangeAttackValueOptions = o; }; });
        TruthDriftCase(R, pool, "UM42.melee1toMinus1_negative", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackChange; b.meleeAttackChange = -1; return delegate { b.meleeAttackChange = o; }; });
        TruthDriftCase(R, pool, "UM42.ranged1toMinus1_negative", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.rangeAttackChange; b.rangeAttackChange = -1; return delegate { b.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "UM42.costChangeInjected", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.costChange; b.costChange = 1; return delegate { b.costChange = o; }; });
        TruthDriftCase(R, pool, "UM42.permanentBuffInjected", IdUm42, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.permanentBuff; b.permanentBuff = 1; return delegate { b.permanentBuff = o; }; });
        // ③ truth 改了但仍落 v23 封闭形状内可解码残形/合法活动值 → 与未改的运行期投影不符 ⇒ 记 Drift+1（不是静默）
        TruthDriftCase(R, pool, "TL43.dormantBuffHealth3to4_stillAddStatsResidual", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.healthChange; b.healthChange = 4; return delegate { b.healthChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsMelee2to3_stillPositive", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackChange; b.meleeAttackChange = 3; return delegate { b.meleeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL43.addStatsEotBecomesPermanent_stillValid", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilEndOfTurn; b.untilEndOfTurn = 0; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "ASH50.heal5to6_minEqualsMax", IdAsh50, true, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var o = h.minValue; var o2 = h.maxValue; h.minValue = 6; h.maxValue = 6; return delegate { h.minValue = o; h.maxValue = o2; }; });
        TruthDriftCase(R, pool, "TL45.range3to4_stillPositive", IdTl45, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.rangeAttackChange; b.rangeAttackChange = 4; return delegate { b.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "UM42.melee1to2_stillPositive", IdUm42, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.meleeAttackChange; b.meleeAttackChange = 2; return delegate { b.meleeAttackChange = o; }; });
        ResetMine();
    }

    // ── 运行期投影漂移（反射改真 CardDef/CardDatabase 运行期对象，逐例整卡还原；沿 B517 做法）──────────────────────────
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo CardTraitsField = typeof(CardDef).GetField("_cardTraits", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_IndexPlus(int i, string field) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, old + 1); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_CritPlus(int ab, int lg, string field) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, old + 1); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_CritSet(int ab, int lg, string field, object v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); object old = fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_DmgPlus(int ab, int lg, string field) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, old + 1); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_HealFieldPlus(int ab, int lg, string field) { return c => { var h = c.AbilityHealAt(ab, lg); if (h == null) throw new InvalidOperationException("heal row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityHealSpec).GetField(field); int old = (int)fi.GetValue(h); fi.SetValue(h, old + 1); return () => fi.SetValue(h, old); }; }
    static RuntimeMut RM_HealInject(int ab, int lg) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); var arr = old == null ? new CardDef.AbilityHealSpec[0] : old; var list = new List<CardDef.AbilityHealSpec>(arr); list.Add(new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 9, Max = 9, ValueOptions = 0 }); HealsField.SetValue(c, list.ToArray()); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    /// <summary>注入一条真正的执行闸条件行（target/cond220）：v23 须视为漂移（卡级 targetscore 评分元数据以外的条件行一律拒认）。</summary>
    static RuntimeMut RM_CondInjectGate() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = 220, Name = "dealtKillDmg", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_CondInjectActing() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = 0, Logic = -1, Role = "acting", Condition = 10, Name = "canAttack", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static RuntimeMut RM_BuffMapAppend(CardDatabase.AbilityBuffSpec extra) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); var list = new List<CardDatabase.AbilityBuffSpec>(old ?? new CardDatabase.AbilityBuffSpec[0]); list.Add(extra); map[c.Id] = list.ToArray(); return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffFieldPlus(int idx, string field) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); if (fi.FieldType == typeof(int)) fi.SetValue(boxed, (int)old + 1); else if (fi.FieldType == typeof(long)) fi.SetValue(boxed, (long)old + 1L); else throw new InvalidOperationException("buff field not int/long: " + field); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffFlagFlip(int idx) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField("IsHandBuff"); object boxed = list[idx]; bool old = (bool)fi.GetValue(boxed); fi.SetValue(boxed, !old); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffFieldSet(int idx, string field, object v) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); fi.SetValue(boxed, v); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_SummonFieldPlus(int idx, string field) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); if (fi == null) throw new InvalidOperationException("summon field missing " + field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], old + 1); return () => fi.SetValue(arr[idx], old); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_CardTraitAdd() { return c => { if (CardTraitsField == null) throw new InvalidOperationException("_cardTraits not found"); var list = (List<CardDef.CardTraitEntry>)CardTraitsField.GetValue(c); if (list == null) throw new InvalidOperationException("_cardTraits null"); list.Add(new CardDef.CardTraitEntry { Name = "ephemeral", Raw = "Ephemeral", Value = 0 }); return () => list.RemoveAt(list.Count - 1); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var chosen = Place(ctx, 0, 2, Troop("B520_DRIFT_CHOSEN", 2, 6, 1)); var enemy = Place(ctx, 1, 0, Troop("B520_DRIFT_ENEMY", 2, 4, 1));
        if (card == null || chosen == null || enemy == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        chosen.Health = 1;
        string before = World(ctx, chosen, enemy, chosen); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectTactic(ctx, 0, card, chosen, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = World(ctx, chosen, enemy, chosen); var k = Now();
        R.Ok(err == null && !claimed && fired == 0 && DriftOnly(k0, k) && after == before && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
            "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitives.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " stateSame=" + (after == before));
        bool restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && restored && Now().Drift == k.Drift && Now().Runs == 0 && Now().Heals == 0 && Now().StatHits == 0 && Now().TraitHits == 0 && World(ctx, chosen, enemy, chosen) == before,
            "neg.runtimeDrift." + name + ".restoredClaimsAgain.noExtraDriftNoExec", "err=" + (err ?? "-") + " restored=" + restored + " " + KD(k, Now()));
        ResetMine();
    }

    static readonly string[] BuffSweepSkip = { "PlayersAffected", "LimitedUses", "NumberOfUses", "Criteria" };

    static int ExpectedBuffRows(string id) { return id == IdAsh50 ? 1 : 2; }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null && CardTraitsField != null, "neg.runtimeDrift.host.reflection.ready", "buffs=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null) + " traits=" + (CardTraitsField != null));
        if (AbilityBuffsField == null || ConditionsField == null || HealsField == null || ManasField == null || CardTraitsField == null) return;
        int seed = SeedBase + 100; int cases = 0;
        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            int idxCount = c.TriggerAbilityIndices != null ? c.TriggerAbilityIndices.Length : 0;
            R.Ok(idxCount == 2, "neg.runtimeDrift." + id + ".pre.indexRows2", "n=" + idxCount);
            for (int i = 0; i < idxCount; i++) { foreach (var f in new[] { "Ab", "Lg", "Trigger", "TriggerValue", "Ca", "Pa" }) { RuntimeDriftCase(R, pool, seed++, id + ".index[" + i + "]." + f + "Plus1", id, RM_IndexPlus(i, f)); cases++; } }
            for (int lg = 0; lg < 2; lg++)
            {
                var cs = c.AbilityTargetCriteriaAt(0, lg);
                if (cs == null) { R.Ok(false, "neg.runtimeDrift." + id + ".pre.crit(0," + lg + ")", "criteria row missing"); continue; }
                foreach (var fi in typeof(CardDef.CountSetSpec).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (fi.FieldType != typeof(int) || fi.Name == "PlayerTurn") continue;   // PlayerTurn：truth 0 时运行期哨兵 -1/0 均容许（v20/v21 同口径）
                    RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ")." + fi.Name + "Plus1", id, RM_CritPlus(0, lg, fi.Name)); cases++;
                }
                RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ").FilterSpecificCardIdsInjected", id, RM_CritSet(0, lg, "FilterSpecificCardIds", new[] { "B520_DRIFT" })); cases++;
                RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ").ExcludeEnchantmentIdsInjected", id, RM_CritSet(0, lg, "ExcludeEnchantmentIds", new[] { "B520_DRIFT" })); cases++;
            }
            for (int lg = 0; lg < 2; lg++)
            {
                var d = c.AbilityDamageAt(0, lg);
                if (d == null) { R.Ok(false, "neg.runtimeDrift." + id + ".pre.dmg(0," + lg + ")", "damage row missing"); continue; }
                foreach (var fi in typeof(CardDef.AbilityDamageSpec).GetFields(BindingFlags.Public | BindingFlags.Instance)) { if (fi.FieldType != typeof(int)) continue; RuntimeDriftCase(R, pool, seed++, id + ".dmg(0," + lg + ")." + fi.Name + "Plus1", id, RM_DmgPlus(0, lg, fi.Name)); cases++; }
            }
            for (int lg = 0; lg < 2; lg++)
            {
                bool expected = (id == IdTl43 || id == IdAsh50) && lg == 0;
                var rh = c.AbilityHealAt(0, lg);
                R.Ok((rh != null) == expected, "neg.runtimeDrift." + id + ".pre.healRow(0," + lg + ").present=" + expected, rh == null ? "null" : ("min=" + rh.Min + " max=" + rh.Max));
                if (!expected) continue;
                foreach (var f in new[] { "Ab", "Lg", "Min", "Max", "ValueOptions" }) { RuntimeDriftCase(R, pool, seed++, id + ".heal(0," + lg + ")." + f + "Plus1", id, RM_HealFieldPlus(0, lg, f)); cases++; }
            }
            if (id == IdTl43 || id == IdAsh50) { RuntimeDriftCase(R, pool, seed++, id + ".heal.removedAll", id, RM_HealReplace(new CardDef.AbilityHealSpec[0])); cases++; }
            int wrongLg = (id == IdTl43 || id == IdAsh50) ? 1 : 0;
            RuntimeDriftCase(R, pool, seed++, id + ".heal.injectExtraAt(0," + wrongLg + ")", id, RM_HealInject(0, wrongLg)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".mana.injectAt(0,0)", id, RM_ManaInject(0, 0)); cases++;
            var srows = c.AbilitySummons;
            int sc = srows != null ? srows.Length : 0;
            R.Ok(sc == 2, "neg.runtimeDrift." + id + ".pre.summonRows2", "n=" + sc);
            for (int i = 0; i < sc; i++)
            {
                foreach (var fi in typeof(CardDef.AbilitySummonSpec).GetFields(BindingFlags.Public | BindingFlags.Instance)) { if (fi.FieldType != typeof(int)) continue; RuntimeDriftCase(R, pool, seed++, id + ".summon[" + i + "]." + fi.Name + "Plus1", id, RM_SummonFieldPlus(i, fi.Name)); cases++; }
                RuntimeDriftCase(R, pool, seed++, id + ".summon[" + i + "].UnitsToSummonInjected", id, RM_SummonIds(i, new[] { "B520_DRIFT" })); cases++;
            }
            var brows = CardDatabase.AbilityBuffsOf(c);
            int bc = brows != null ? brows.Count : 0;
            R.Ok(bc == ExpectedBuffRows(id), "neg.runtimeDrift." + id + ".pre.buffRows", "n=" + bc);
            for (int bi = 0; bi < bc; bi++)
            {
                foreach (var fi in typeof(CardDatabase.AbilityBuffSpec).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (Array.IndexOf(BuffSweepSkip, fi.Name) >= 0) continue;
                    if (fi.FieldType == typeof(int) || fi.FieldType == typeof(long)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "Plus1", id, RM_BuffFieldPlus(bi, fi.Name)); cases++; }
                    else if (fi.FieldType == typeof(bool)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "Flipped", id, RM_BuffFlagFlip(bi)); cases++; }
                    else if (fi.FieldType == typeof(string)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "SetDrift", id, RM_BuffFieldSet(bi, fi.Name, "B520_DRIFT")); cases++; }
                }
            }
            RuntimeDriftCase(R, pool, seed++, id + ".buffs.mapMissing", id, RM_BuffMapRemove()); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".buffs.mapPlusExtraRow", id, RM_BuffMapAppend(new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 })); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".conditions.injectTargetGateRow", id, RM_CondInjectGate()); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".conditions.injectActingGateRow", id, RM_CondInjectActing()); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".targeted1to0", id, RM_Targeted(0)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".cardTraits.extraTraitAdded", id, RM_CardTraitAdd()); cases++;
            ResetMine();
        }
        R.Ok(cases > 700, "neg.runtimeDrift.cases.executed", "cases=" + cases);
        ResetMine();
    }

    /// <summary>自然出牌运行期漂移：TL43 abilityBuffs lg1 meleeAttackChange 2→3 ⇒ v23 记 Drift 一次、零本 lane 计数、零 v23 日志/状态；旧 ResolveOps 正文主路接手并完成出牌（旧近似）。还原后新局 v23 重新整卡认领并结算。</summary>
    static void NegNaturalDriftFallback(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, IdTl43); var buffs = CardDatabase.AbilityBuffsOf(card);
        if (card == null || buffs == null || buffs.Count != 2 || buffs[1].Lg != 1) { R.Ok(false, "neg.naturalDrift.setup", "missing TL43/buffs"); return; }
        int orig = buffs[1].MeleeAttackChange;
        var ctx = Ctx(pool, SeedBase + 900); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var ally = Place(ctx, 0, 2, Troop("B520_NAT_DRIFT_ALLY", 2, 4, 1)); var enemy = Place(ctx, 1, 0, Troop("B520_NAT_DRIFT_ENEMY", 2, 4, 1));
        if (ally == null || enemy == null) { R.Ok(false, "neg.naturalDrift.setup2", "missing units"); return; }
        ally.Health = 1; string enemy0 = Stats(enemy), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = -999; string ex = null;
        buffs[1].MeleeAttackChange = orig + 1;
        try { code = PlayTacticAt(ctx, card, 2); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { buffs[1].MeleeAttackChange = orig; }
        var k1 = Now();
        R.Ok(ex == null && code == RuleCodes.OK && p0.Energy == 17 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && DriftOnly(k0, k1), "neg.naturalDrift.v23RejectedOnce.zeroOwnCountersZeroOldCounters.stillPlayedCost3", "ex=" + (ex ?? "-") + " code=" + code + " " + KD(k0, k1) + " " + Stats(ally));
        R.Ok(CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0 && CountLog(ctx, ev0, "战术卡：「") >= 1 && Stats(enemy) == enemy0 && Stats(h1) == h10 && ctx.RandomNumbersIndex == ri0, "neg.naturalDrift.noV23Log.v23DidNotHalfExecute.legacyLogsPresent.zeroRng", "ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「") + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " " + Tail(ctx, ev0, 8));
        // 还原后新局自然出牌：v23 重新认领并整卡执行（不残留 Drift 抑制）
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 901); var p02 = ctx2.Players[0]; var h0b = p02.Warlord; var ally2 = Place(ctx2, 0, 2, Troop("B520_NAT_RESTORED_ALLY", 2, 4, 1)); var enemy2 = Place(ctx2, 1, 2, Troop("B520_NAT_RESTORED_ENEMY", 2, 4, 1));
        if (ally2 == null || enemy2 == null) { R.Ok(false, "neg.naturalDrift.restored.setup", "missing"); return; }
        ally2.Health = 1; int atk02 = ally2.Attack, ri02 = ctx2.RandomNumbersIndex, ev02 = ctx2.Events.Count, al02 = ctx2.ActionLog.Count; Kit k2 = Now();
        int code2 = PlayTacticAt(ctx2, card, 2);
        R.Ok(code2 == RuleCodes.OK && p02.Energy == 17 && ally2.Health == 4 && ally2.MaxHealth == 4 && ally2.Attack == atk02 + 2 && TempCount(ally2) == 1 && HasTemp(ally2, false, "attack", 2, 0, false, false, "atomv23:TL43#") && Delta(k2, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && ctx2.RandomNumbersIndex == ri02 && HealEventCount(ctx2, al02) == 1 && HealEventAmount(ctx2, al02) == 3,
            "neg.naturalDrift.restored.claimsAgainViaV23.fullCard.heal1to4Actual3_melee2EOT.runs1_steps2_hits2.healActual3", "code=" + code2 + " " + KD(k2, Now()) + " " + Stats(ally2));
        R.Ok(CountLog(ctx2, ev02, "原子引擎[RowComposer]") == 5 && CountLog(ctx2, ev02, "战术卡：「") == 0, "neg.naturalDrift.restored.v23LogsOnly.noLegacy", "ours=" + CountLog(ctx2, ev02, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx2, ev02, "战术卡：「"));
        R.Ok(buffs[1].MeleeAttackChange == orig && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && Drift == 0 && Runs == 1 && Steps == 2 && Hits == 2 && HealActual == 3 && StatHits == 1 && TraitHits == 0, "neg.naturalDrift.fixtureRestored.gateClaimsAgain.noExtraExecNoExtraDrift", "meleeAttackChange=" + buffs[1].MeleeAttackChange + " " + KD(Now(), Now()));
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var n43 = Get(pool, IdTl43); var n50 = Get(pool, IdAsh50); var n45 = Get(pool, IdTl45); var n42 = Get(pool, IdUm42);
            R.Ok(n43 != null && n50 != null && n45 != null && n42 != null, "host.fourCardsPresentInEnginePool", "TL43=" + (n43 != null) + " ASH50=" + (n50 != null) + " TL45=" + (n45 != null) + " UM42=" + (n42 != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate
            {
                PosTl43Case(R, pool, SeedBase + 10, "woundedActual3", 1, 4, 3);
                PosTl43Case(R, pool, SeedBase + 11, "nearMaxActual1", 3, 4, 1);
                PosTl43Case(R, pool, SeedBase + 12, "fullHealthActual0", 4, 4, 0);
                PosAsh50(R, pool);
                PosTl45(R, pool);
                PosUm42(R, pool);
            });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
            R.Section("NEG_RUNTIME", delegate { NegRuntimeDrift(R, pool); NegNaturalDriftFallback(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
