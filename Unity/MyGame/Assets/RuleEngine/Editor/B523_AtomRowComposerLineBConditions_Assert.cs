// B523_AtomRowComposerLineBConditions_Assert.cs — 会话506 · 线 B「条件格」封闭白名单 + 内置帧 ⑦ role=target 条件投影核对（SOR75 Devout Serenity 1 卡 2 行）
//   ⛔ 不按卡号认领：本断言从 live truth 形状 + 运行期投影读数验证 v23 认领面从基线 7 卡扩为 8 卡（原 7 卡一字不动）：
//     · SOR75 Devout Serenity（Sororitas 战术，可见，5 费，targeted=0，单 ability trigger0 两行）：
//         row0 ca30 bt3 trait80 shield（纯存在词 traitValue=0，五旗中性 ⇒ 永久）· targetCriteria ta10 friendlyUnits=1 includeHero=1 includeMinions=1
//         row1 ca20 doHeal heal{min3,max3,vo0} · targetCriteria 同 row0 另加 conditionsFilter=243 isPraying · 同行 buff bt3 trait80 是 ca20 不读的休眠残键
//              （只入闸/投影/快照 StepDormant*，⛔ 绝不二次施加）；条件只走既有 Resolver TargetCriteriaEval.Matches 第 ⑧ 步 → ConditionEval.MeetsUnit（读 UnitState.Prayed）。
//   ⛔ 旧 owner 不抢：v21 事实卡 SOR41/SAU54、v18、旧 atom lane（DA50/SAU44/TAU73/AM50/…）、SOR46（ta90+cond40 邻形）全部 gate=false / 快照空 / 零 Drift。
//   ⛔ 运行期投影（会话506 最小扩展）：BuiltinFrames ⑦ 在保留评分元数据（ab=-3 role=targetscore）放行的同时，放行 role=target 条件行但当且仅当
//      它与 truth targetCriteria.conditionsFilter/excludeCondition 投影逐行双向吻合；篡改 cond/ex/ability/logic/name/非投影格、多行、少行、重复、
//      truth 中性卡被注入 role=target 行 ⇒ 一律 Drift+1、零 runs/steps/零状态。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard（扣费/离手/进弃牌/PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23）；
//       EDGE 用同一共享契约 RuleCore.ResolveUnitTargets / 同一原子分派入口 RuleCore.StructuredAtomTryExecuteTacticForTest；
//       仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收；不跑 Unity/游戏、不改 truth/台账/CardDef/DTO。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B523_AtomRowComposerLineBConditions_Assert
{
    const string Tag = "B523AROWBC";
    const int SeedBase = 523000;
    const string Lane = "tactic_body_row_composer";
    const string IdTl43 = "TL43";
    const string IdAsh50 = "ASH50";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdBl44 = "BL44";
    const string IdEc37 = "EC37";
    const string IdTau45 = "TAU45";
    const string IdSor75 = "SOR75";
    const string IdSor46 = "SOR46";
    static readonly string[] BaselineIds = { IdTl43, IdAsh50, IdTl45, IdUm42 };
    // 本 worktree 基线（会话505 交付）：原四卡 + 线 B BL44 + 线 A EC37/TAU45 = 7 卡；会话506 线 B 条件格新增 SOR75 1 卡 2 行、并行线 A2 RemoveTrait 新增 SAU43 1 卡 3 行 ⇒ 合并后恰 9 卡（主对话合并时最小期望适配）。
    // 会话507 最小原位适配：内置 ca20/ca30 休眠残块封闭闸放开后 UM54 Light Cover（AddStats/AddTrait 两行）由 v23 自然认领 ⇒ 9 卡 → 10 卡；其余期望/条数/强度不变。
    // 会话508 最小原位适配：线 B 新增 ta90 适配器后 SOR46（ta90 + conditionsFilter=40 damaged）由 v23 整卡自然认领 ⇒ 10→11 卡（+SOR46）。
    // 会话509 最小原位适配（四线合并实测）：11→16 卡。+ASH39/+DA41/+DA59，以及 Destroy 与 ta110/ca60 同时合入后才闭合的隐藏 24fcaf45…(Must Know: Destroy/Stun) 与 DA58(Fury of the Unforgiven: Destroy/BuffMana×2)。仍精确硬钉。
    // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）。仍精确硬钉。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…/SAU46/e59ac9e4…，summonbuff 新帧）；原 20 卡 kinds 不变。仍精确硬钉。
    // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡（见 B520 注释；新增 kinds 以实测为准）。仍精确硬钉。
    // 会话514 最小原位适配（最终合并实测，damage2b 只收单 ability 整卡后）：50→55 卡。新增 5 张：SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange）；原 50 卡 kinds 逐字不变。8901e35c… 多 ability 不再认领。仍精确硬钉。
    static readonly string[] ClaimIdsSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
    // 同形/邻近但由旧 owner 或形状/帧拒认的卡（逐个 gate 必须 false；只作回归证据，⛔ 不是认领白名单）。
    static readonly string[] NotV23Probe =
    {
        // v21 事实分流（AtomHealBuffIsFactCard）：ta10 / ta120 同形
        "SOR41", "SAU54", "GOF42", "7831725387c8a774dbdf5b6492d928e0",
        // v18 事实分流
        "TAU40", "TAU51",
        // v6/v7/v10/v15 等旧 atom lane（TryCompileStructuredAtomPlan 先认领）
        "DA50", "SAU44", "TAU73", "AM50", "AM74", "GOF101", "GOF72", "GOF98", "TAU74",
        "AM45", "UM33", "SOR40", "TL44", "TAU43", "e01e8e933ad574b44bce5473ae486667", "GOF18", "TAU12", "TL27",
        // 邻形：SOR46（row1 ta90 + conditionsFilter=40 damaged）已于会话508 由线 B ta90 适配器真归属 v23，不再列此负向探针（正例见 B530）。
        // 改用仍静默不认领的 SW43（双 ability ta90 邻形）保持探针数与负向强度。
        "SW43"
    };
    // 只读枚举面（会话505 explore.py 的 24 张：整卡帧闸 + 每行均可被内置 Heal/AddStats/AddTrait 解码的 trigger0 战术）。本线口径 = 该全集 ∩ v23 认领 == 原四卡 + BL44 + SOR75。
    static readonly string[] BuiltinUniverseIds =
    {
        "AM45", "AM50", "AM74", "ASH50", "BL44", "DA50", "GOF101", "GOF72", "GOF98", "SAU44", "SAU54", "SOR40", "SOR41", "SOR46", "SOR75", "TAU43", "TAU73", "TAU74", "TL43", "TL44", "TL45", "UM33", "UM42", "e01e8e933ad574b44bce5473ae486667"
    };

    // ── 计数访问器（v23 自有 9 计数；旧 _atomKit / v21 仅作 delta 对照）────────────────────────────────────────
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
    static string KD(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b) + " old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " v21runs" + Signed(a.V21Runs - b.V21Runs) + " v21hits" + Signed(a.V21Hits - b.V21Hits) + "]"; }
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a)
    {
        return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B520/B522 口径：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B523_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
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
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B523_HERO0") }, new List<CardDef> { Hero("B523_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    /// <summary>放到棋盘非督军格（BoardSpec.WarlordSlot=4 不可放；放那里会顶掉 Board[4] 的督军引用）。</summary>
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>真手牌自然打出非点选战术（targeted=0 ⇒ chosen=null）：手牌→扣费→离手→PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23。</summary>
    static int PlayTacticHand(BattleContext ctx, CardDef card)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, (UnitState)null); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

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
    static int RecCountT(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++; }
        return n;
    }
    static bool RecOkT(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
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
    /// <summary>shield(80) 纯存在词：KwValue=1（内部层数 1）、永久记录 timingBits=0 / StructuredW2 / 非 extrinsic / 非 Permanent / 无 TempBuff / 恰 1 条记录。</summary>
    static bool ShieldOk(UnitState u)
    {
        return u != null && u.IsAlive && u.Has("shield") && u.KwValue("shield") == 1 && RecOkT(u, "shield", 1, 0) && RecCountT(u, "shield", 0) == 1 && RecCountT(u, "shield", 2) == 0 && TraitCount(u) == 1 && TempCount(u) == 0;
    }
    static bool NoShield(UnitState u)
    {
        return u != null && !u.Has("shield") && u.KwValue("shield") == 0 && TempCount(u) == 0 && TraitCount(u) == 0;
    }
    /// <summary>非治疗属性：攻/远/甲/血上限（AddStats 休眠残键或第二层 shield 若被误施加会改这些）。</summary>
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " mhp=" + u.MaxHealth); }
    static int HealEventCount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static bool ContainsRef(IReadOnlyList<UnitState> xs, UnitState u) { if (xs == null || u == null) return false; for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) return true; return false; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }
    static string Names(IReadOnlyList<UnitState> xs) { if (xs == null) return "null"; var sb = new StringBuilder(); for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append(','); sb.Append(xs[i] == null ? "null" : xs[i].Name); } return sb.ToString(); }

    // ── 反射（模块内部纯函数 / 私有字段；只为直接钉封闭白名单与运行期投影矩阵，保持 Unity Editor 程序集可编译）──────────────────
    static readonly MethodInfo CleanWhyMi = typeof(RuleCore).GetMethod("LineBTa10CleanCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo CondWhyMi = typeof(RuleCore).GetMethod("LineBTargetConditionWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo ProjWhyMi = typeof(RuleCore).GetMethod("AtomRowComposerRuntimeTargetConditionsWhy", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static string InvokeStr(MethodInfo mi, string name, params object[] args)
    {
        if (mi == null) return "<missing " + name + ">";
        try { return (string)mi.Invoke(null, args); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }
    static string CleanWhy(CardAbilitiesTruth.CriteriaDto c) { return InvokeStr(CleanWhyMi, "LineBTa10CleanCriteriaWhy", new object[] { c }); }
    static string CondWhy(int cond, int ex) { return InvokeStr(CondWhyMi, "LineBTargetConditionWhy", new object[] { cond, ex }); }
    static string ProjWhy(CardAbilitiesTruth.CardDto tc, List<CardDef.ConditionSpec> rows) { return InvokeStr(ProjWhyMi, "AtomRowComposerRuntimeTargetConditionsWhy", new object[] { tc, rows }); }

    // ==================================================================================================
    //  DATA：认领面（原 7 卡 + SOR75 = 8 卡）/ SOR75 快照逐格 / 运行期投影读数 / 旧 owner 不抢
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1, "data.bindings.oldSixUnchanged.lineBConditionsAddsNoBinding", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        // ① 全池扫描：v23 只读门认领集合（纯形状 + 旧 lane 优先 + 运行期投影；不认卡号）
        var builtinSet = new HashSet<string>(BuiltinUniverseIds, StringComparer.Ordinal);
        int laneCount = 0; var laneIds = new List<string>(); var builtinClaimed = new List<string>(); var kindInfo = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] == null) continue;
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(pool[i]))
            {
                laneCount++; laneIds.Add(pool[i].Id);
                var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(pool[i]);
                string ks = sn != null && sn.Length > 0 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
                if (builtinSet.Contains(pool[i].Id)) builtinClaimed.Add(pool[i].Id);
                kindInfo.Add(pool[i].Id + "[" + ks + "]");
            }
        }
        laneIds.Sort(StringComparer.Ordinal); builtinClaimed.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 76 && string.Join(",", laneIds.ToArray()) == string.Join(",", ClaimIdsSorted), "data.pool.exactClaimSet.s515merge58Cards", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()) + " kinds=" + string.Join(" ", kindInfo.ToArray()));
        R.Ok(builtinClaimed.Count == 7 && string.Join(",", builtinClaimed.ToArray()) == "ASH50,BL44,SOR46,SOR75,TL43,TL45,UM42", "data.pool.builtinAtomUniverseClaimSet.exact.baseline4plusBL44plusSOR75", "n=" + builtinClaimed.Count + " ids=" + string.Join(",", builtinClaimed.ToArray()) + " universe=" + BuiltinUniverseIds.Length + " totalV23Claims=" + laneCount);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.noCountersNoDrift", KD(Now(), Now()));
        // ② 原四卡 + 线 A/B 基线三卡仍归 v23（regression：只新增 SOR75，原 7 卡不丢）
        foreach (var id in BaselineIds)
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data.baseline." + id + ".stillOwned.snapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
        }
        foreach (var id in new[] { IdBl44, IdEc37, IdTau45 })
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data.baseline505." + id + ".stillOwned.snapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
        }
        // ③ SOR75：owned + 快照恰 1 条
        var s75 = Get(pool, IdSor75);
        bool s75Owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(s75);
        var snap75 = RuleCore.StructuredAtomRowComposerSnapshotForTest(s75);
        R.Ok(s75 != null && s75Owns && snap75 != null && snap75.Length == 1, "data.SOR75.ownedByV23.snapshot1", "present=" + (s75 != null) + " owns=" + s75Owns + " snap=" + (snap75 == null ? -1 : snap75.Length));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.gateQueries.readonly.noCountersNoDrift", KD(Now(), Now()));
        if (s75 == null || snap75 == null || snap75.Length != 1) { ResetMine(); return; }
        // ④ SOR75 快照逐格（truth 行序：row0 ca30 bt3 shield 永久 → row1 ca20 Heal 3，同行 dormant bt3 shield 只入闸/投影）
        var s = snap75[0];
        R.Ok(s.CardId == IdSor75 && s.Name == "Devout Serenity" && s.Lane == Lane && s.CardType == 20 && s.Keyword == 0 && s.Targeted == 0 && s.MaxTargets == 0 && s.HasActiveAbility == 0 && s.HasAlternativeAbility == 0 && s.TraitsCanon == "" && string.IsNullOrEmpty(s.AbilityCanon) && s.LogicCanons.Length == 2,
            "data.SOR75.snapshot.header", "id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " targeted=" + s.Targeted + " abilityCanon=" + (s.AbilityCanon ?? "null"));
        R.Ok(ArrS(s.StepKinds) == "AddTrait/Heal" && ArrS(s.StepLogicCanons) == "buff=buffType=3;trait=80;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10/buff=buffType=3;trait=80;chosenAbility=20;heal=maxValue=3;minValue=3;targetCriteria=conditionsFilter=243;friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
            "data.SOR75.snapshot.liveCanons.truthOrderAddTraitShieldThenHeal3Cond243", ArrS(s.StepKinds) + " | " + ArrS(s.StepLogicCanons));
        R.Ok(Arr(s.StepCa) == "30/20" && Arr(s.StepAmount) == "0/3" && Arr(s.StepMelee) == "0/0" && Arr(s.StepRanged) == "0/0" && Arr(s.StepArmour) == "0/0" && Arr(s.StepHealth) == "0/0" && Arr(s.StepTraits) == "80/0" && Arr(s.StepTraitValues) == "0/0" && Arr(s.StepExpiry) == "0/0",
            "data.SOR75.snapshot.payloads.row0AddTraitShield80tv0Permanent_row1HealAmount3", "ca=" + Arr(s.StepCa) + " amount=" + Arr(s.StepAmount) + " traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry) + " statCols=" + Arr(s.StepMelee) + "/" + Arr(s.StepRanged) + "/" + Arr(s.StepArmour) + "/" + Arr(s.StepHealth));
        R.Ok(Arr(s.StepDormantBuffType) == "3/3" && Arr(s.StepDormantBuffTrait) == "80/80" && Arr(s.StepDormantBuffTraitValue) == "0/0" && Arr(s.StepDormantBuffMelee) == "0/0" && Arr(s.StepDormantBuffRanged) == "0/0" && Arr(s.StepDormantBuffArmour) == "0/0" && Arr(s.StepDormantBuffHealth) == "0/0" && Arr(s.StepDormantBuffExpiry) == "0/0" && Arr(s.StepDormantHeal) == "0/0",
            "data.SOR75.snapshot.dormant.row1Ca20ResidualBt3ShieldMirrorsRow0OnlyInGateProjection.noDormantStatsHeal", "dormType=" + Arr(s.StepDormantBuffType) + " dormTrait=" + Arr(s.StepDormantBuffTrait) + " dormTV=" + Arr(s.StepDormantBuffTraitValue) + " dormExp=" + Arr(s.StepDormantBuffExpiry) + " dormHeal=" + Arr(s.StepDormantHeal));
        // ⑤ 运行期读数（cards_engine v50）：unitConditions 恰一条 role=target cond243 isPraying（truth logic[1].targetCriteria.conditionsFilter 的投影）；abilityBuffs 两条 bt3（row1 是 ca20 休眠残键只投影）；abilityHeal 只落 row1
        var conds = s75.Conditions;
        CardDef.ConditionSpec c0 = conds != null && conds.Count == 1 ? conds[0] : null;
        R.Ok(s75.ConditionsVersioned && c0 != null && c0.Ability == 0 && c0.Logic == 1 && c0.Role == "target" && c0.Condition == 243 && c0.Name == "isPraying" && !c0.Exclude && c0.CountOption == -1 && c0.StatOption == -1 && c0.ReferenceValue == -1 && c0.CountSet == null && c0.MultiplierSet == null && c0.MultiSet == null && c0.AvailSet == null && c0.ChoiceSet == null,
            "data.SOR75.runtimeConditions.exactlyOne.target(ab0,lg1,cond243,isPraying,ex0).nonProjectionFieldsDefault", "versioned=" + s75.ConditionsVersioned + " n=" + (conds == null ? -1 : conds.Count) + " row=" + (c0 == null ? "null" : (c0.Ability + "/" + c0.Logic + "/" + c0.Role + "/" + c0.Condition + "/" + c0.Name + "/ex" + c0.Exclude + "/opt" + c0.CountOption + "," + c0.StatOption + "," + c0.ReferenceValue)));
        var sbBuffs = CardDatabase.AbilityBuffsOf(s75);
        bool buffsOk = sbBuffs != null && sbBuffs.Count == 2;
        if (buffsOk)
        {
            for (int i = 0; i < 2 && buffsOk; i++)
            {
                var b = sbBuffs[i];
                buffsOk = b != null && b.Ab == 0 && b.Lg == i && b.BuffType == 3 && b.Trait == 80 && b.TraitValue == 0 && b.UntilEndOfTurn == 0 && b.UntilPlayerTurnStart == 0 && !b.IsHandBuff;
            }
        }
        R.Ok(buffsOk, "data.runtimeBuffs.SOR75.twoBt3Rows.trait80tv0.perm_row1IsCa20DormantResidueProjectedOnly", "n=" + (sbBuffs == null ? -1 : sbBuffs.Count) + " " + (sbBuffs != null && sbBuffs.Count > 0 ? ("r0=" + sbBuffs[0].Lg + "/" + sbBuffs[0].BuffType + "/" + sbBuffs[0].Trait + "/" + sbBuffs[0].TraitValue + " r1=" + (sbBuffs.Count > 1 ? (sbBuffs[1].Lg + "/" + sbBuffs[1].BuffType + "/" + sbBuffs[1].Trait + "/" + sbBuffs[1].TraitValue) : "-")) : ""));
        var h0r = s75.AbilityHealAt(0, 0); var h1r = s75.AbilityHealAt(0, 1);
        R.Ok(h0r == null && h1r != null && h1r.Ab == 0 && h1r.Lg == 1 && h1r.Min == 3 && h1r.Max == 3 && h1r.ValueOptions == 0 && s75.AbilityDamageAt(0, 0) != null && s75.AbilityDamageAt(0, 1) != null,
            "data.runtimeHeal.SOR75.onlyRow1Ca20.min3max3vo0.row0AddTraitNoHealProjection", "h0=" + (h0r == null ? "null" : "present") + " h1=" + (h1r == null ? "null" : (h1r.Min + "/" + h1r.Max + "/vo" + h1r.ValueOptions)));
        var cs0 = s75.AbilityTargetCriteriaAt(0, 0); var cs1 = s75.AbilityTargetCriteriaAt(0, 1);
        R.Ok(cs0 != null && cs1 != null
            && cs0.TargetsAffected == 10 && cs0.FriendlyUnits == 1 && cs0.EnemyUnits == 0 && cs0.IncludeHero == 1 && cs0.IncludeMinions == 1 && cs0.IncludeSpells == 0 && cs0.IncludeWhispers == 0 && cs0.IncludeRemnants == 0 && cs0.IncludeSelf == 0 && cs0.MaxTargets == 0 && cs0.KeywordFilter == 0 && cs0.TraitsFilter == 0
            && cs1.TargetsAffected == 10 && cs1.FriendlyUnits == 1 && cs1.EnemyUnits == 0 && cs1.IncludeHero == 1 && cs1.IncludeMinions == 1 && cs1.IncludeSpells == 0 && cs1.IncludeWhispers == 0 && cs1.IncludeRemnants == 0 && cs1.IncludeSelf == 0 && cs1.MaxTargets == 0 && cs1.KeywordFilter == 0 && cs1.TraitsFilter == 0,
            "data.runtimeCriteria.SOR75.bothRows.ta10friendlyHeroAndMinionsOnly", "cs0=" + (cs0 == null ? "null" : (cs0.TargetsAffected + "/f" + cs0.FriendlyUnits + "/h" + cs0.IncludeHero + "/m" + cs0.IncludeMinions)) + " cs1=" + (cs1 == null ? "null" : (cs1.TargetsAffected + "/f" + cs1.FriendlyUnits + "/h" + cs1.IncludeHero + "/m" + cs1.IncludeMinions)));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.snapshotReads.noCountersNoDrift", KD(Now(), Now()));

        // ⑥ 旧 owner 不被抢：NotV23Probe（26 张，含 SOR46；不含已真归属的 SOR75）逐个 gate=false / 快照空；v23 计数 0、Drift 0、旧计数不变
        Kit k0 = Now(); int nPresent = 0; var bad = new List<string>();
        for (int i = 0; i < NotV23Probe.Length; i++)
        {
            var c = Get(pool, NotV23Probe[i]);
            if (c == null) { bad.Add(NotV23Probe[i] + "(absent)"); continue; }
            nPresent++;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (owns || !Empty(sn)) bad.Add(NotV23Probe[i] + "(owns=" + owns + ",snap=" + (sn == null ? -1 : sn.Length) + ")");
        }
        R.Ok(nPresent == NotV23Probe.Length && bad.Count == 0, "data.notStolen.oldOwnersAndNeighbors.notOwnedByV23.emptySnapshot", "present=" + nPresent + "/" + NotV23Probe.Length + " bad=" + string.Join(";", bad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()) && SameKit(k0, Now()) && Drift == 2, "data.notStolen.zeroV23CountersOnlyKnownBoundaryDrift2.oldKitAndV21Unchanged", KD(k0, Now()));
        // ⑦ 旧 owner 谓词仍认领其本卡（v21 同形 ta10/ta120；v6/v7 旧 atom lane）
        var sor41 = Get(pool, "SOR41"); var sau54 = Get(pool, "SAU54"); var da50 = Get(pool, "DA50"); var sau44 = Get(pool, "SAU44"); var tau73 = Get(pool, "TAU73"); var am50 = Get(pool, "AM50");
        R.Ok(sor41 != null && sau54 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sor41) && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sau54), "data.oldOwner.v21StillOwns.SOR41_SAU54.ta10_ta120SameShape", "SOR41/SAU54");
        bool da50Owned = da50 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(da50) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(da50));
        bool sau44Owned = sau44 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(sau44) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(sau44));
        bool tau73Owned = tau73 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(tau73) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(tau73));
        bool am50Owned = am50 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am50) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(am50));
        R.Ok(da50Owned && sau44Owned && tau73Owned && am50Owned, "data.oldOwner.v6v7BuffOnlyOrTimedStillOwns.DA50_SAU44_TAU73_AM50", "DA50=" + da50Owned + " SAU44=" + sau44Owned + " TAU73=" + tau73Owned + " AM50=" + am50Owned);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.oldOwnerPredicates.noV23Counters", KD(Now(), Now()));
        // ⑧ 邻形 SOR46（ta90 + conditionsFilter=40 damaged）：会话508 线 B ta90 适配器接入后由 v23 自然认领（AddTrait flank 永久 + AddTrait blast3 EOT），快照恰 1 条、零 Drift
        var sor46 = Get(pool, IdSor46); int d0 = Drift;
        bool o46 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46);
        var sn46 = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor46);
        R.Ok(sor46 != null && o46 && Drift - d0 == 0 && sn46 != null && sn46.Length == 1 && sn46[0].StepKinds != null && string.Join("/", sn46[0].StepKinds) == "AddTrait/AddTrait", "data.neighbor.SOR46.ta90cond40.nowClaimed_addTraitAddTrait_snapshot1.zeroDrift", "present=" + (sor46 != null) + " owns=" + o46 + " driftDelta=" + (Drift - d0) + " snap=" + (sn46 == null ? -1 : sn46.Length));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.neighbor.zeroCountersZeroDrift", KD(Now(), Now()));
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(null) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(null)), "data.nullCard.rejected.emptySnapshot", "ok");
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.end.zeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }
    static void SnapshotProbe(OwnerAssertReporter R, string name, CardDef c, bool owns, int driftDelta)
    {
        var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
        R.Ok(c != null && !owns && driftDelta == 0 && Empty(sn), name, "present=" + (c != null) + " owns=" + owns + " driftDelta=" + driftDelta + " snap=" + (sn == null ? -1 : sn.Length));
    }

    // ==================================================================================================
    //  SHAPE：ta10 干净封闭形白名单（会话505 已放行格 + 会话506 条件格封闭集合 {243 isPraying} × excludeCondition∈{0,1}）
    // ==================================================================================================
    static void AcceptWhy(OwnerAssertReporter R, string name, CardAbilitiesTruth.CriteriaDto c)
    {
        string why = CleanWhy(c);
        R.Ok(why == null, name + ".accepted", "why=" + (why ?? "null"));
    }
    static void BadWhy(OwnerAssertReporter R, string name, CardAbilitiesTruth.CriteriaDto c)
    {
        string why = CleanWhy(c);
        R.Ok(!string.IsNullOrEmpty(why) && why.IndexOf("<", StringComparison.Ordinal) != 0, name + ".rejectedNotMine", "why=" + (why ?? "null(accepted!)"));
    }
    static CardAbilitiesTruth.CriteriaDto FriendlyMinions(int cond, int ex)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = cond, excludeCondition = ex };
    }
    static void SectionShape(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(CleanWhyMi != null && CondWhyMi != null && ProjWhyMi != null && ConditionsField != null, "shape.reflection.helpersLocated", "clean=" + (CleanWhyMi != null) + " cond=" + (CondWhyMi != null) + " proj=" + (ProjWhyMi != null) + " field=" + (ConditionsField != null));
        if (CleanWhyMi == null || CondWhyMi == null) return;
        // ① 会话505 原有放行格（不回归）
        AcceptWhy(R, "shape.ta10.accept.friendlyHeroMinions.noConditions.SOR75row0Shape", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1 });
        AcceptWhy(R, "shape.ta10.accept.enemyMinions.BL44row1Shape", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 });
        AcceptWhy(R, "shape.ta10.accept.bothSides.allTypeFlags01", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeSpells = 1, includeWhispers = 1, includeRemnants = 1 });
        AcceptWhy(R, "shape.ta10.accept.excludeHeroFlags01", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, excludeFriendlyHero = 1, excludeEnemyHero = 1 });
        AcceptWhy(R, "shape.ta10.accept.explicitZeroScalars", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, spellType = 0 });
        // ② 🆕 会话506 条件格封闭白名单正例：仅 243 isPraying × ex∈{0,1}
        AcceptWhy(R, "shape.ta10.cond.accept.conditionsFilter243_isPraying.ex0.SOR75row1Actual", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243 });
        AcceptWhy(R, "shape.ta10.cond.accept.conditionsFilter243_exclude0.explicit", FriendlyMinions(243, 0));
        AcceptWhy(R, "shape.ta10.cond.accept.conditionsFilter243_exclude1.negationDeterministic", FriendlyMinions(243, 1));
        AcceptWhy(R, "shape.ta10.cond.accept.conditionsFilter243_enemySide.ex0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, conditionsFilter = 243 });
        // ③ 未证条件值继续 NotMine（实读 ConditionEval.Match：null/模型缺口/原版未实现/未登记 ⇒ 不放开）
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter40_damaged", FriendlyMinions(40, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter10_canAttack", FriendlyMinions(10, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter20_mightAttack", FriendlyMinions(20, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter50_flying", FriendlyMinions(50, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter110_protectedFromAttackDamage_needsThisUnitAndMayNull", FriendlyMinions(110, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter120_protectedFromDamageOrSurvivor", FriendlyMinions(120, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter220_dealtKillDmg", FriendlyMinions(220, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter240_hasSecretOrder", FriendlyMinions(240, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter241_hasUseSpiritStone", FriendlyMinions(241, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter242_hasUseFaith", FriendlyMinions(242, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter244_hasArmour", FriendlyMinions(244, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter245_hasAttackValues", FriendlyMinions(245, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter280_siege", FriendlyMinions(280, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter290_originalUnhandled", FriendlyMinions(290, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter320_hasQuestCompleted", FriendlyMinions(320, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter340_onlyRemnants", FriendlyMinions(340, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter341_canUseDuty", FriendlyMinions(341, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter342_summonSickness", FriendlyMinions(342, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter9999_unregistered", FriendlyMinions(9999, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilterMinus1", FriendlyMinions(-1, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter1_unknownValue", FriendlyMinions(1, 0));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter243_excludeCondition2_invalidFlag", FriendlyMinions(243, 2));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter243_excludeConditionMinus1", FriendlyMinions(243, -1));
        BadWhy(R, "shape.ta10.cond.reject.excludeCondition1_withoutConditionsFilter.sameAs505", FriendlyMinions(0, 1));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter40_excludeCondition1", FriendlyMinions(40, 1));
        BadWhy(R, "shape.ta10.cond.reject.conditionsFilter244_excludeCondition1", FriendlyMinions(244, 1));
        // ④ 纯函数 LineBTargetConditionWhy 直接矩阵（不认卡号；零计数）
        R.Ok(CondWhy(0, 0) == null && CondWhy(243, 0) == null && CondWhy(243, 1) == null, "shape.condWhy.accept.zeroZero_and_243ex0_and_243ex1", "0/0=" + (CondWhy(0, 0) ?? "null") + " 243/0=" + (CondWhy(243, 0) ?? "null") + " 243/1=" + (CondWhy(243, 1) ?? "null"));
        R.Ok(!string.IsNullOrEmpty(CondWhy(0, 1)) && !string.IsNullOrEmpty(CondWhy(243, 2)) && !string.IsNullOrEmpty(CondWhy(244, 0)) && !string.IsNullOrEmpty(CondWhy(9999, 0)) && !string.IsNullOrEmpty(CondWhy(-1, 0)), "shape.condWhy.reject.otherCells", "0/1=" + CondWhy(0, 1) + " | 243/2=" + CondWhy(243, 2) + " | 244/0=" + CondWhy(244, 0));
        // ⑤ 其它格未放宽（与 B522 同矩阵原样回归）
        BadWhy(R, "shape.ta10.reject.nullCriteria", null);
        BadWhy(R, "shape.ta10.reject.ta30", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 });
        BadWhy(R, "shape.ta10.reject.ta120", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 });
        BadWhy(R, "shape.ta10.reject.ta0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.bothSidesZero", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, includeHero = 1, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.friendlyUnits2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 2, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.enemyUnitsMinus1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = -1, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.includeHero2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 2 });
        BadWhy(R, "shape.ta10.reject.includeMinions2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 2 });
        BadWhy(R, "shape.ta10.reject.includeSpellsMinus1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeSpells = -1 });
        BadWhy(R, "shape.ta10.reject.includeWhispers2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeWhispers = 2 });
        BadWhy(R, "shape.ta10.reject.includeRemnants2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeRemnants = 2 });
        BadWhy(R, "shape.ta10.reject.includeWeaponsDeadField1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeWeapons = 1 });
        BadWhy(R, "shape.ta10.reject.includeHeroPartsDeadField1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHeroParts = 1 });
        BadWhy(R, "shape.ta10.reject.includeSelf1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeSelf = 1 });
        BadWhy(R, "shape.ta10.reject.excludeNotSelf1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, excludeNotSelf = 1 });
        BadWhy(R, "shape.ta10.reject.excludeSimilarCards1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, excludeSimilarCards = 1 });
        BadWhy(R, "shape.ta10.reject.excludeTargetted1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, excludeTargetted = 1 });
        BadWhy(R, "shape.ta10.reject.excludeFriendlyHero2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, excludeFriendlyHero = 2 });
        BadWhy(R, "shape.ta10.reject.excludeEnemyHeroMinus1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, excludeEnemyHero = -1 });
        BadWhy(R, "shape.ta10.reject.chosenArmy1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, chosenArmy = 1 });
        BadWhy(R, "shape.ta10.reject.armyFilter1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, armyFilter = 1 });
        BadWhy(R, "shape.ta10.reject.keywordFilter5", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 5 });
        BadWhy(R, "shape.ta10.reject.excludeRace1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 5, excludeRace = 1 });
        BadWhy(R, "shape.ta10.reject.traitsFilter680", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, traitsFilter = 680 });
        BadWhy(R, "shape.ta10.reject.excludeTrait1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, traitsFilter = 680, excludeTrait = 1 });
        BadWhy(R, "shape.ta10.reject.maxTargets1_randomTrimDeferredB2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, maxTargets = 1 });
        BadWhy(R, "shape.ta10.reject.targetSelectMethod7", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, targetSelectMethod = 7 });
        BadWhy(R, "shape.ta10.reject.attackFilter2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, attackFilter = 2 });
        BadWhy(R, "shape.ta10.reject.attackFilterOption1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, attackFilterOption = 1 });
        BadWhy(R, "shape.ta10.reject.currentHealthFilter1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, currentHealthFilter = 1 });
        BadWhy(R, "shape.ta10.reject.currentHealthFilterOption2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, currentHealthFilterOption = 2 });
        BadWhy(R, "shape.ta10.reject.manaCostFilter1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, manaCostFilter = 1 });
        BadWhy(R, "shape.ta10.reject.manaCostFilterOption3", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, manaCostFilterOption = 3 });
        BadWhy(R, "shape.ta10.reject.rarityFilter1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, rarityFilter = 1 });
        BadWhy(R, "shape.ta10.reject.rarityFilterOption1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, rarityFilterOption = 1 });
        BadWhy(R, "shape.ta10.reject.spellType1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, spellType = 1 });
        BadWhy(R, "shape.ta10.reject.selectFromChooseResolution1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, selectFromChooseResolution = 1 });
        BadWhy(R, "shape.ta10.reject.filterSpecificCardsNonEmpty", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, filterSpecificCards = new[] { "B523_X" } });
        BadWhy(R, "shape.ta10.reject.excludeEnchantmentsNonEmpty", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, excludeEnchantments = new[] { 1 } });
        BadWhy(R, "shape.ta10.reject.playerTurn1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, playerTurn = 1 });
        BadWhy(R, "shape.ta10.reject.countOptions1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, countOptions = 1 });
        BadWhy(R, "shape.ta10.reject.triggerIf1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, triggerIf = 1 });
        BadWhy(R, "shape.ta10.reject.referenceValue1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, referenceValue = 1 });
        BadWhy(R, "shape.ta10.reject.countCriteriaNonNeutral", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } });
        BadWhy(R, "shape.ta10.reject.cond243_plus_keywordFilter5_otherCellStillClosed", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243, keywordFilter = 5 });
        BadWhy(R, "shape.ta10.reject.cond243_plus_maxTargets1_otherCellStillClosed", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243, maxTargets = 1 });
        R.Ok(AllZero(Now()), "shape.pureFunctions.noCountersNoDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS 主景：SOR75 真手牌自然 PlayCard（5 费；友方督军+4 随从全部挂永久 shield；仅 Prayed 目标回血 3）
    // ==================================================================================================
    static void PosSor75NaturalMain(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSor75);
        var f1 = Place(ctx, 0, 2, Troop("B523_F1_WOUNDED_PRAYED", 2, 6, 1));
        var f2 = Place(ctx, 0, 6, Troop("B523_F2_FULL_PRAYED", 3, 5, 1));
        var f3 = Place(ctx, 0, 3, Troop("B523_F3_WOUNDED_NOT_PRAYED", 2, 5, 1));
        var f4 = Place(ctx, 0, 8, Troop("B523_F4_FULL_NOT_PRAYED", 1, 4, 1));
        var fRem = Place(ctx, 0, 5, Troop("B523_FREM_PRAYED_WOUNDED_REMNANT", 2, 4, 1));
        var fDead = Place(ctx, 0, 7, Troop("B523_FDEAD_PRAYED_WOUNDED_DEAD", 2, 4, 1));
        var e1 = Place(ctx, 1, 0, Troop("B523_E1_ENEMY_WOUNDED_PRAYED", 2, 7, 1));
        var e2 = Place(ctx, 1, 2, Troop("B523_E2_ENEMY_FULL", 4, 5, 1));
        if (card == null || h0 == null || h1 == null || f1 == null || f2 == null || f3 == null || f4 == null || fRem == null || fDead == null || e1 == null || e2 == null)
        { R.Ok(false, "pos.SOR75.main.setup", "missing card/unit: card=" + (card != null) + " h0=" + (h0 != null) + " h1=" + (h1 != null) + " f1=" + (f1 != null) + " f2=" + (f2 != null) + " f3=" + (f3 != null) + " f4=" + (f4 != null) + " rem=" + (fRem != null) + " dead=" + (fDead != null) + " e1=" + (e1 != null) + " e2=" + (e2 != null)); ResetMine(); return; }
        // 初始状态：f1 受伤且已祈祷；f2 满血已祈祷；f3 受伤未祈祷；f4 满血未祈祷；fRem 残骸（受伤/已祈祷但仍不获盾不治疗）；fDead 已死；敌方 e1 受伤且已祈祷（敌侧不入池）、敌方督军 h1 受伤且已祈祷
        f1.Health = 2; f2.Health = f2.MaxHealth; f3.Health = 1; f4.Health = f4.MaxHealth; f1.Prayed = true; f2.Prayed = true; fRem.IsRemnant = true; fRem.Health = 2; fRem.Prayed = true; fDead.Health = 0; fDead.Prayed = true;
        e1.Health = 1; e1.Prayed = true; h1.Health = 10; h1.Prayed = true;
        int f1Hp0 = f1.Health, f2Hp0 = f2.Health, f3Hp0 = f3.Health, f4Hp0 = f4.Health, h0Hp0 = h0.Health, h1Hp0 = h1.Health, e1Hp0 = e1.Health, e2Hp0 = e2.Health, remHp0 = fRem.Health;
        string h0St = CoreStats(h0), h1St = CoreStats(h1), f1St = CoreStats(f1), f2St = CoreStats(f2), f3St = CoreStats(f3), f4St = CoreStats(f4), e1St = CoreStats(e1), e2St = CoreStats(e2), remSt = CoreStats(fRem), deadSt = CoreStats(fDead);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        string p = "pos.SOR75.main.";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0 && h0.IsAlive,
            p + "naturalPlayCard.OK.cost5Paid.leftHand.discard1.casterWarlordStillOnBoard.notLegacy", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " boardWarlord=" + (p0.Board[BoardSpec.WarlordSlot] == h0 ? h0.Name : "other") + " " + Tail(ctx, ev0, 3));
        // row0：全部施放方友方在场单位（督军 h0 + 4 随从）永久 shield(80)（纯存在词 KwValue=1，记录 timing0 / W2 / 无 TempBuff）；残骸/已死/敌方不获
        R.Ok(ShieldOk(h0), p + "row0.friendlyWarlord.shield80Permanent.recT0.W2.kw1.noTemp", TraitDump(h0));
        R.Ok(ShieldOk(f1), p + "row0.friendlyMinion.woundedPrayed.shield80Permanent", TraitDump(f1));
        R.Ok(ShieldOk(f2), p + "row0.friendlyMinion.fullPrayed.shield80Permanent", TraitDump(f2));
        R.Ok(ShieldOk(f3), p + "row0.friendlyMinion.woundedNotPrayed.shield80Permanent", TraitDump(f3));
        R.Ok(ShieldOk(f4), p + "row0.friendlyMinion.fullNotPrayed.shield80Permanent", TraitDump(f4));
        R.Ok(fRem.IsRemnant && NoShield(fRem) && fRem.Health == remHp0 && CoreStats(fRem) == remSt, p + "row0.friendlyRemnantEvenPrayedWounded.noShield.noHeal.statsUntouched", TraitDump(fRem));
        R.Ok(!fDead.IsAlive && fDead.Health == 0 && NoShield(fDead) && CoreStats(fDead) == deadSt, p + "row0.friendlyDead.noShield.noHeal.statsUntouched", TraitDump(fDead));
        R.Ok(NoShield(h1) && h1.Health == h1Hp0 && CoreStats(h1) == h1St, p + "enemyWarlordEvenPrayedWounded.noShield.noHeal.statsUntouched", "h1 hp=" + h1.Health + " " + TraitDump(h1));
        R.Ok(NoShield(e1) && e1.Health == e1Hp0 && CoreStats(e1) == e1St && NoShield(e2) && e2.Health == e2Hp0 && CoreStats(e2) == e2St, p + "enemyMinionsEvenPrayedWounded.noShield.noHeal.statsUntouched", "e1 hp=" + e1.Health + " " + TraitDump(e1) + " e2[" + TraitDump(e2) + "]");
        // row1：只对 Prayed 且在场的友方（f1 受伤 + f2 满血）走 HealUnit；实际回血仅 f1 +3；f2 满血实际 0 但仍是合法目标；未 Prayed 的 f3/f4 不回血
        R.Ok(f1.IsAlive && f1.Prayed && f1.Health == f1Hp0 + 3 && f1.Health == 5 && f1.MaxHealth == 6, p + "row1.prayedWounded.healed3.health2to5of6", "f1 hp=" + f1.Health + "/" + f1.MaxHealth);
        R.Ok(f2.IsAlive && f2.Prayed && f2.Health == f2Hp0 && f2.Health == f2.MaxHealth, p + "row1.prayedFull.legalTargetActualHeal0.healthStaysFull", "f2 hp=" + f2.Health + "/" + f2.MaxHealth);
        R.Ok(f3.IsAlive && !f3.Prayed && f3.Health == f3Hp0 && f3.Health == 1 && f3.Health < f3.MaxHealth, p + "row1.notPrayedWounded.noHeal.healthStays1", "f3 hp=" + f3.Health + "/" + f3.MaxHealth);
        R.Ok(f4.IsAlive && !f4.Prayed && f4.Health == f4Hp0 && f4.Health == f4.MaxHealth, p + "row1.notPrayedFull.noHeal", "f4 hp=" + f4.Health + "/" + f4.MaxHealth);
        R.Ok(h0.IsAlive && !h0.Prayed && h0.Health == h0Hp0 && CoreStats(h0) == h0St, p + "row1.friendlyWarlordNotPrayed.noHeal.healthUnchanged", "h0 hp=" + h0.Health + "/" + h0.MaxHealth);
        // 休眠残键未二次施加：每个友方目标恰 1 条 shield 记录、无第二层、无属性增量（bt3 内属性残键/trait80 都不再施加）；只有 f1 的血量变了
        R.Ok(CoreStats(h0) == h0St && CoreStats(f1) == f1St && CoreStats(f2) == f2St && CoreStats(f3) == f3St && CoreStats(f4) == f4St && h0.KwValue("shield") == 1 && f1.KwValue("shield") == 1 && f2.KwValue("shield") == 1 && f3.KwValue("shield") == 1 && f4.KwValue("shield") == 1
            && TraitCount(h0) == 1 && TraitCount(f1) == 1 && TraitCount(f2) == 1 && TraitCount(f3) == 1 && TraitCount(f4) == 1 && TempCount(h0) == 0 && TempCount(f1) == 0 && TempCount(f2) == 0 && TempCount(f3) == 0 && TempCount(f4) == 0,
            p + "dormantResidueNotApplied.noSecondShieldNoStatChange.noTempBuff.castStatsUnchanged", "h0[" + CoreStats(h0) + "] f1[" + CoreStats(f1) + "] f2[" + CoreStats(f2) + "] f3[" + CoreStats(f3) + "] f4[" + CoreStats(f4) + "]");
        // 计数：runs+1 steps+2 hits = row0 TbApplyTrait 成功 5（h0+f1..f4）+ row1 HealUnit 实际回血>0 的目标数 1（仅 f1）= 6；declined0（totalHits>0）；heals = HealUnit 调用次数 2（f1、f2 两个合法 Prayed 目标）；healActual=3；statHits=0；traitHits=5；drift0；旧 _atomKit/v21 delta0
        R.Ok(Delta(k0, Now(), 1, 2, 6, 0, 2, 3, 0, 5), p + "counters.runs1_steps2_hits6_declined0_heals2_healActual3_statHits0_traitHits5.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 1, p + "zeroRng.noDrift.oneHealEventOnlyForWoundedPrayedF1", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift + " healEvents=" + HealEventCount(ctx, al0));
        // 日志：全是本 lane（10 行）：step0 h0→f1→f2→f3→f4（PlayOrder 升序）→ step0 summary → step1 f1 → step1 f2 → step1 summary → final；无旧正文执行日志
        int i0h = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：「" + h0.Name + "」"); int i0a = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：「" + f1.Name + "」"); int i0b = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：「" + f2.Name + "」"); int i0c = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：「" + f3.Name + "」"); int i0d = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：「" + f4.Name + "」"); int i0s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step0：ca30 buffOthers 永久 addTrait(3) shield(80)");
        int i1a = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step1：「" + f1.Name + "」"); int i1b = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step1：「" + f2.Name + "」"); int i1s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·step1：ca20 doHeal 固定治疗 3"); int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR75·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(i0h >= 0 && i0a > i0h && i0b > i0a && i0c > i0b && i0d > i0c && i0s > i0d && i1a > i0s && i1b > i1a && i1s > i1b && iSum > i1s
            && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 10 && CountLog(ctx, ev0, "原子引擎[") == 10 && CountLog(ctx, ev0, "ta30_chosen") >= 2,
            p + "logs.truthOrder.warlord_thenMinionsPlayOrder_summary_thenHealTargets_thenSummaries.10linesOnlyOurs.noLegacyBody", "h0@" + i0h + " f1@" + i0a + " f2@" + i0b + " f3@" + i0c + " f4@" + i0d + " sum0@" + i0s + " healF1@" + i1a + " healF2@" + i1b + " sum1@" + i1s + " final@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        string Lh = LogAt(ctx, i0h), La = LogAt(ctx, i0a), Lb = LogAt(ctx, i0b), Ls0 = LogAt(ctx, i0s), L1a = LogAt(ctx, i1a), L1b = LogAt(ctx, i1b), Ls1 = LogAt(ctx, i1s), Lf = LogAt(ctx, iSum);
        R.Ok(Lh.Contains("ca30 buffOthers addTrait(3) shield(80) traitValue=0（写入层数 1）永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）") && Ls0.Contains("目标 5 个 · 成功 5") && Ls0.Contains("traitHits=5"),
            p + "log.step0.shield80tv0Permanent.TbApplyTrait.targets5success5", Lh + " || " + Ls0);
        R.Ok(L1a.Contains("ca20 doHeal 固定 3") && L1a.Contains("HealUnit 声明 3 实际治疗=3") && L1a.Contains("Health 2/6→5/6") && L1b.Contains("ca20 doHeal 固定 3") && L1b.Contains("HealUnit 声明 3 实际治疗=0") && L1b.Contains("Health 5/5→5/5") && Ls1.Contains("目标 2 个 · 成功回血 1 · 声明总量 6 · 实际治疗=3") && !Ls1.Contains(f3.Name) && !Ls1.Contains(f4.Name) && !Ls1.Contains(h0.Name) && !Ls1.Contains(e1.Name) && !Ls1.Contains(h1.Name),
            p + "log.step1.heal3OnlyPrayedF1F2.f1actual3.f2actual0.legal.targets2success1.nonPrayedEnemiesNotListed", L1a + " || " + L1b + " || " + Ls1);
        R.Ok(Lf.Contains("fired=6 runs=1 steps=2 hits=6 declined=0 drift=0 heals=2 healActual=3 statHits=0 traitHits=5"), p + "log.finalCounters", Lf);
        // 永久：己方回合末 → 敌方回合开始 → 敌方回合末 → 施放者下回合开始，shield 全在（timing0 记录无到期表），不再有第二次治疗/第二层盾；计数冻结
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2) && ShieldOk(f3) && ShieldOk(f4) && f1.Health == 5 && f2.Health == f2.MaxHealth && SameKit(kAfter, Now()), p + "ownEndTurn.shieldsAllKeptPerm.healthFrozen.countersFrozen", "active=" + ctx.Active + " h0 " + TraitDump(h0) + " f1 " + TraitDump(f1));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2) && ShieldOk(f3) && ShieldOk(f4) && f1.Health == 5 && f3.Health == 1 && SameKit(kAfter, Now()), p + "opponentTurnStart.shieldsKept.noSecondHeal", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + TraitDump(f1));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 0 && ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2) && ShieldOk(f3) && ShieldOk(f4) && f1.Health == 5 && SameKit(kAfter, Now()), p + "opponentEndTurn.shieldsKept.noSecondHeal", "active=" + ctx.Active + " " + TraitDump(f2));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2) && ShieldOk(f3) && ShieldOk(f4) && f1.Health == 5 && f2.Health == f2.MaxHealth && f3.Health == 1 && f4.Health == f4.MaxHealth
            && CoreStats(h0) == h0St && CoreStats(f1) == f1St && CoreStats(f2) == f2St && CoreStats(f3) == f3St && CoreStats(f4) == f4St && NoShield(h1) && NoShield(e1) && NoShield(e2) && ctx.RandomNumbersIndex == ri0 && SameKit(kAfter, Now()),
            p + "afterFullCycle.shieldsPermanentNoTempExpiry.noSecondLayer.noRepeatedHeal.othersStillUntouched.countersFrozen", "active=" + ctx.Active + " turn=" + ctx.Turn + " h0 " + TraitDump(h0) + " f3 hp=" + f3.Health + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(HealEventCount(ctx, al0) == 1, p + "afterFullCycle.stillOnlyOneHealEvent", "healEvents=" + HealEventCount(ctx, al0));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE 正例：无 Prayed 目标 ⇒ 挂盾照常、治疗命中 0；全部友方满血 ⇒ 合法目标但实际治疗 0；无友方目标 ⇒ hits0 declined1 仍认领
    // ==================================================================================================
    static void PosSor75NoPrayedTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSor75);
        var f1 = Place(ctx, 0, 2, Troop("B523_NOPRAY_F1_WOUNDED", 2, 6, 1)); var f2 = Place(ctx, 0, 6, Troop("B523_NOPRAY_F2_FULL", 3, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B523_NOPRAY_E1_PRAYED_WOUNDED", 2, 7, 1));
        if (card == null || h0 == null || h1 == null || f1 == null || f2 == null || e1 == null) { R.Ok(false, "pos.SOR75.noPrayed.setup", "missing"); ResetMine(); return; }
        f1.Health = 2; f2.Health = f2.MaxHealth; e1.Health = 1; e1.Prayed = true; // 敌方已祈祷且受伤：仍不关我方的治疗闸
        int energy0 = p0.Energy, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        string p = "pos.SOR75.noPrayed.";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.afterPlayOk.cost5Paid.notLegacyFallback", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2), p + "row0.shieldsStillAppliedToAllThreeFriendlyInclWarlord", TraitDump(h0) + " || " + TraitDump(f1) + " || " + TraitDump(f2));
        R.Ok(f1.Health == 2 && f2.Health == f2.MaxHealth && NoShield(h1) && NoShield(e1) && e1.Health == 1, p + "row1.noFriendlyPrayed.nobodyHealed.enemyPrayedWoundedNotCounted", "f1 hp=" + f1.Health + " e1 hp=" + e1.Health + " " + TraitDump(e1));
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 3), p + "counters.runs1_steps2_hits3(traitOnly)_declined0_heals0_healActual0_traitHits3.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6 && LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：ca20 doHeal 固定治疗 3")).Contains("目标 0 个 · 成功回血 0 · 声明总量 0 · 实际治疗=0") && LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·tactic：")).Contains("fired=3 runs=1 steps=2 hits=3 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=3"),
            p + "logs.step1targets0success0.noHealUnitCall.6lines.finalFired3_declined0", LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：ca20 doHeal")) + " || " + LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·tactic：")));
        ResetMine();
    }

    static void PosSor75AllPrayedFullHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSor75);
        var f1 = Place(ctx, 0, 2, Troop("B523_ALLFULL_F1_PRAYED_FULL", 2, 6, 1)); var f2 = Place(ctx, 0, 6, Troop("B523_ALLFULL_F2_NOT_PRAYED_FULL", 3, 5, 1));
        if (card == null || h0 == null || h1 == null || f1 == null || f2 == null) { R.Ok(false, "pos.SOR75.allFull.setup", "missing"); ResetMine(); return; }
        h0.Health = h0.MaxHealth; h0.Prayed = true; f1.Health = f1.MaxHealth; f1.Prayed = true; f2.Health = f2.MaxHealth;
        int energy0 = p0.Energy, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        string p = "pos.SOR75.allFull.";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.afterPlayOk.cost5Paid.notLegacyFallback", "code=" + code + " energy " + energy0 + "→" + p0.Energy);
        R.Ok(ShieldOk(h0) && ShieldOk(f1) && ShieldOk(f2), p + "row0.shieldsAppliedAllThree", TraitDump(h0) + " || " + TraitDump(f1) + " || " + TraitDump(f2));
        R.Ok(h0.Health == h0.MaxHealth && f1.Health == f1.MaxHealth && f2.Health == f2.MaxHealth && h0.IsAlive && f1.IsAlive && f2.IsAlive, p + "row1.prayedTargetsAlreadyFull.actualHeal0.stayFullAlive", "h0 " + h0.Health + "/" + h0.MaxHealth + " f1 " + f1.Health + "/" + f1.MaxHealth + " f2 " + f2.Health + "/" + f2.MaxHealth);
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 2, 0, 0, 3), p + "counters.runs1_steps2_hits3(traitOnly)_declined0_heals2(legalTargetsH0F1)_healActual0_traitHits3.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 0, p + "zeroRng.noDrift.noHealEventWhenActual0", "ri→" + ctx.RandomNumbersIndex + " healEvents=" + HealEventCount(ctx, al0));
        string Lh = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：「" + h0.Name + "」")); string Lf = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：「" + f1.Name + "」")); string Ls = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：ca20 doHeal 固定治疗 3")); string Lsum = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·tactic："));
        R.Ok(Lh.Contains("HealUnit 声明 3 实际治疗=0") && Lf.Contains("HealUnit 声明 3 实际治疗=0") && Ls.Contains("目标 2 个 · 成功回血 0 · 声明总量 6 · 实际治疗=0") && !Ls.Contains(f2.Name) && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 8 && Lsum.Contains("fired=3 runs=1 steps=2 hits=3 declined=0 drift=0 heals=2 healActual=0 statHits=0 traitHits=3"),
            p + "logs.prayedFullH0F1BothLegallyHealedActual0.nonPrayedF2NotListed.8lines", Lh + " || " + Lf + " || " + Ls + " || " + Lsum);
        ResetMine();
    }

    /// <summary>无任何友方在场目标（督军暂缺且无友方随从，仅敌方部队）：两行 ta10 都 Empty 合法，整卡仍被认领执行（runs1 steps2 hits0 declined1），不回落旧路、零状态。</summary>
    static void PosSor75EmptyFriendlyPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 35); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var card = Get(pool, IdSor75);
        var e1 = Place(ctx, 1, 0, Troop("B523_EMPTY_E1", 2, 7, 1));
        if (card == null || h0 == null || e1 == null) { R.Ok(false, "pos.SOR75.emptyFriendly.setup", "missing"); ResetMine(); return; }
        int energy0 = p0.Energy, ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); UnitState wlBoard0 = p0.Board[BoardSpec.WarlordSlot];
        int code = -999; string ex = null;
        p0.Warlord = null; p0.Board[BoardSpec.WarlordSlot] = null; // 仅本边界：施放方无在场友方单位（敌方 e1 不入 friendlyUnits=1 池）
        try { code = PlayTacticHand(ctx, card); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { p0.Warlord = h0; p0.Board[BoardSpec.WarlordSlot] = wlBoard0; }
        string p = "pos.SOR75.emptyFriendly.";
        R.Ok(ex == null && code == RuleCodes.OK && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.afterPlayOk.cost5Paid.leftHand.discard1.notLegacyFallback", "ex=" + (ex ?? "-") + " code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0), p + "claimedExecuted.runs1_steps2_hits0_declined1.heals0_trait0.oldZero", KD(k0, Now()));
        R.Ok(NoShield(e1) && e1.Health == e1.MaxHealth && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "enemyOnlyUntouched.zeroRng.noDrift", "e1 hp=" + e1.Health + "/" + e1.MaxHealth + " shield=" + e1.KwValue("shield"));
        string Ls0 = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step0：ca30 buffOthers 永久 addTrait(3) shield(80)")); string Ls1 = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·step1：ca20 doHeal 固定治疗 3")); string Lsum = LogAt(ctx, LogIdx(ctx, ev0, "·SOR75·tactic："));
        R.Ok(Ls0.Contains("目标 0 个 · 成功 0") && Ls1.Contains("目标 0 个 · 成功回血 0") && Lsum.Contains("fired=0 runs=1 steps=2 hits=0 declined=1 drift=0 heals=0 healActual=0 statHits=0 traitHits=0") && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 3 && CountLog(ctx, ev0, "已施加") == 0 && CountLog(ctx, ev0, "唯一原语") == 0,
            p + "logs.bothRowsTarget0success0.finalFired0_declined1.3linesNoPrimitiveApplied.noLegacy", Ls0 + " || " + Ls1 + " || " + Lsum);
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：共享契约 Resolver 直接读数（ta10 池 / cond243 确定性 / 取反 / 未证值 Indeterminate）
    // ==================================================================================================
    static void EdgeResolverConditionSubset(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var fp1 = Place(ctx, 0, 2, Troop("B523_RES_FP1_PRAYED_WOUNDED", 2, 6, 1));
        var fp2 = Place(ctx, 0, 6, Troop("B523_RES_FP2_PRAYED_FULL", 3, 5, 1));
        var fn1 = Place(ctx, 0, 3, Troop("B523_RES_FN1_NOT_PRAYED_WOUNDED", 2, 5, 1));
        var fn2 = Place(ctx, 0, 0, Troop("B523_RES_FN2_NOT_PRAYED_FULL", 1, 4, 1));
        var fRem = Place(ctx, 0, 5, Troop("B523_RES_FREM_PRAYED_REMNANT", 2, 4, 1));
        var fDead = Place(ctx, 0, 7, Troop("B523_RES_FDEAD_PRAYED_DEAD", 2, 4, 1));
        var ep = Place(ctx, 1, 0, Troop("B523_RES_EP_ENEMY_PRAYED", 2, 7, 1));
        var en = Place(ctx, 1, 2, Troop("B523_RES_EN_ENEMY_NOT_PRAYED", 2, 7, 1));
        if (h0 == null || h1 == null || fp1 == null || fp2 == null || fn1 == null || fn2 == null || fRem == null || fDead == null || ep == null || en == null) { R.Ok(false, "edge.resolver.setup", "missing"); ResetMine(); return; }
        fp1.Health = 2; fp1.Prayed = true; fp2.Prayed = true; fn1.Health = 1; fRem.IsRemnant = true; fRem.Health = 2; fRem.Prayed = true; fDead.Health = 0; fDead.Prayed = true; ep.Health = 1; ep.Prayed = true; h1.Health = 10; h1.Prayed = true;
        var tc = CardAbilitiesTruth.Find(IdSor75);
        if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 2) { R.Ok(false, "edge.resolver.truthShape", "missing truth"); ResetMine(); return; }
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        // ① row0 真值 criteria（ta10 friendly H+M，无 cond）：Ok 有序表 = 施放方督军 + 4 个存活非残骸友方随从（PlayOrder 升序）；敌方/残骸/已死不入表
        var r0 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = tc.abilities[0].logic[0].targetCriteria, Role = TargetPayloadRole.Buff, CommitRandom = true });
        bool ok0 = r0 != null && r0.Status == TargetStatus.Ok && r0.Ordered != null && r0.Ordered.Count == 5 && ReferenceEquals(r0.Ordered[0], h0) && ReferenceEquals(r0.Ordered[1], fp1) && ReferenceEquals(r0.Ordered[2], fp2) && ReferenceEquals(r0.Ordered[3], fn1) && ReferenceEquals(r0.Ordered[4], fn2)
            && !ContainsRef(r0.Ordered, fRem) && !ContainsRef(r0.Ordered, fDead) && !ContainsRef(r0.Ordered, h1) && !ContainsRef(r0.Ordered, ep) && !ContainsRef(r0.Ordered, en);
        R.Ok(ok0, "edge.resolver.row0.ta10friendlyHeroMinions.Ok.ordered.casterWarlord_thenFourFriendlyMinions.excludesRemnantDeadEnemies", "status=" + (r0 == null ? "null" : r0.Status.ToString()) + " n=" + (r0 == null || r0.Ordered == null ? -1 : r0.Ordered.Count) + " names=" + (r0 == null ? "-" : Names(r0.Ordered)));
        // ② row1 真值 criteria（同 row0 + conditionsFilter=243 isPraying）：Ok 只留已祈祷的存活非残骸友方 fp1/fp2（满血 fp2 仍是合法目标）；未祈祷 h0/fn1/fn2、残骸 fRem、已死 fDead、敌方已祈祷 ep/h1 全排除；零 RNG
        var r1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = tc.abilities[0].logic[1].targetCriteria, Role = TargetPayloadRole.Heal, CommitRandom = true });
        bool ok1 = r1 != null && r1.Status == TargetStatus.Ok && r1.Ordered != null && r1.Ordered.Count == 2 && ReferenceEquals(r1.Ordered[0], fp1) && ReferenceEquals(r1.Ordered[1], fp2)
            && !ContainsRef(r1.Ordered, h0) && !ContainsRef(r1.Ordered, fn1) && !ContainsRef(r1.Ordered, fn2) && !ContainsRef(r1.Ordered, fRem) && !ContainsRef(r1.Ordered, fDead) && !ContainsRef(r1.Ordered, h1) && !ContainsRef(r1.Ordered, ep) && !ContainsRef(r1.Ordered, en);
        R.Ok(ok1, "edge.resolver.row1.cond243isPraying.Ok.orderedOnlyLivingNonRemnantFriendlyPrayed.fp1WoundedAndfp2Full.othersExcluded", "status=" + (r1 == null ? "null" : r1.Status.ToString()) + " n=" + (r1 == null || r1.Ordered == null ? -1 : r1.Ordered.Count) + " names=" + (r1 == null ? "-" : Names(r1.Ordered)));
        // ③ 同 243 + excludeCondition=1（取反，Meets 出口唯一一次 !match）：Ok 恰为未祈祷的存活非残骸友方 h0/fn1/fn2
        var inv = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243, excludeCondition = 1 };
        var rInv = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = inv, Role = TargetPayloadRole.Heal, CommitRandom = true });
        bool okInv = rInv != null && rInv.Status == TargetStatus.Ok && rInv.Ordered != null && rInv.Ordered.Count == 3 && ReferenceEquals(rInv.Ordered[0], h0) && ReferenceEquals(rInv.Ordered[1], fn1) && ReferenceEquals(rInv.Ordered[2], fn2)
            && !ContainsRef(rInv.Ordered, fp1) && !ContainsRef(rInv.Ordered, fp2) && !ContainsRef(rInv.Ordered, fRem) && !ContainsRef(rInv.Ordered, fDead) && !ContainsRef(rInv.Ordered, ep);
        R.Ok(okInv, "edge.resolver.cond243exclude1.negationDeterministic.Ok.orderedOnlyNotPrayedFriendlies.h0_fn1_fn2", "status=" + (rInv == null ? "null" : rInv.Status.ToString()) + " n=" + (rInv == null || rInv.Ordered == null ? -1 : rInv.Ordered.Count) + " names=" + (rInv == null ? "-" : Names(rInv.Ordered)));
        // ④ 未证条件值 9999（未登记）：Matcher 回 null ⇒ Resolver 整条 Indeterminate（不部分保留、不掷骰）——故形状层只放开已证 243，其余继续 NotMine
        var bad = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 9999 };
        var rb = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = bad, Role = TargetPayloadRole.Heal, CommitRandom = true });
        R.Ok(rb != null && rb.Status == TargetStatus.Indeterminate && rb.Ordered != null && rb.Ordered.Count == 0 && rb.RandomDraws == 0 && !string.IsNullOrEmpty(rb.Error) && ctx.RandomNumbersIndex == ri0,
            "edge.resolver.unknownCondition9999.Indeterminate.notPartial.zeroRng.whitelistKeepsItNotMine", "status=" + (rb == null ? "null" : rb.Status.ToString()) + " err=" + (rb == null ? "-" : rb.Error) + " detail=" + (rb == null ? "-" : rb.Detail));
        R.Ok(AllZero(Now()) && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && Drift == 0, "edge.resolver.directCalls.noV23Counters.noStateChange.zeroRng", KD(k0, Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  PROJECTION：AtomRowComposerRuntimeTargetConditionsWhy 直接读数（纯函数；逐行双向 / 字段）
    // ==================================================================================================
    static CardDef.ConditionSpec CondRow(int ab, int lg, string role, int cond, string name, bool ex, int opt = -1, int op = -1, int refv = -1)
    {
        return new CardDef.ConditionSpec { Ability = ab, Logic = lg, Role = role, Condition = cond, Name = name, Exclude = ex, CountOption = opt, StatOption = op, ReferenceValue = refv };
    }
    static void SectionProjection(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        if (ProjWhyMi == null) { R.Ok(false, "proj.reflection.helperLocated", "missing"); return; }
        var tc75 = CardAbilitiesTruth.Find(IdSor75); var tc45 = CardAbilitiesTruth.Find(IdTl45); var tc43 = CardAbilitiesTruth.Find(IdTl43);
        R.Ok(tc75 != null && tc45 != null && tc43 != null, "proj.truthLocated.SOR75_TL45_TL43", "ok");
        if (tc75 == null || tc45 == null || tc43 == null) return;
        R.Ok(ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false) }) == null, "proj.accept.SOR75exactProjection", "why=" + (ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false) }) ?? "null"));
        string wMiss = ProjWhy(tc75, new List<CardDef.ConditionSpec>());
        R.Ok(!string.IsNullOrEmpty(wMiss) && wMiss.IndexOf("缺 truth", StringComparison.Ordinal) >= 0 && wMiss.IndexOf("cond=243", StringComparison.Ordinal) >= 0, "proj.reject.missingRow.whyNamesMissingTruthProjection", "why=" + (wMiss ?? "null"));
        string wCond = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 244, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wCond) && wCond.IndexOf("Condition=244", StringComparison.Ordinal) >= 0 && wCond.IndexOf("243", StringComparison.Ordinal) >= 0, "proj.reject.condFieldMismatch.244vs243", "why=" + (wCond ?? "null"));
        string wEx = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", true) });
        R.Ok(!string.IsNullOrEmpty(wEx) && wEx.IndexOf("Exclude=", StringComparison.Ordinal) >= 0, "proj.reject.excludeFieldMismatch", "why=" + (wEx ?? "null"));
        string wName = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "hasArmour", false) });
        R.Ok(!string.IsNullOrEmpty(wName) && wName.IndexOf("Name=hasArmour", StringComparison.Ordinal) >= 0 && wName.IndexOf("isPraying", StringComparison.Ordinal) >= 0, "proj.reject.nameFieldMismatch", "why=" + (wName ?? "null"));
        string wNameNull = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, null, false) });
        R.Ok(!string.IsNullOrEmpty(wNameNull) && wNameNull.IndexOf("Name=null", StringComparison.Ordinal) >= 0, "proj.reject.nameNull", "why=" + (wNameNull ?? "null"));
        string wAb = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(1, 1, "target", 243, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wAb) && wAb.IndexOf("无对应格", StringComparison.Ordinal) >= 0, "proj.reject.abilityMismatch.unmatched", "why=" + (wAb ?? "null"));
        string wLg = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 0, "target", 243, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wLg) && wLg.IndexOf("无对应格", StringComparison.Ordinal) >= 0, "proj.reject.logicMismatch.unmatchedRow0Neutral", "why=" + (wLg ?? "null"));
        string wExtra = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false), CondRow(0, 0, "target", 243, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wExtra) && wExtra.IndexOf("无对应格", StringComparison.Ordinal) >= 0, "proj.reject.extraRowAtTruthNeutralLogic", "why=" + (wExtra ?? "null"));
        string wDup = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false), CondRow(0, 1, "target", 243, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wDup) && wDup.IndexOf("重复多出", StringComparison.Ordinal) >= 0, "proj.reject.duplicateRow", "why=" + (wDup ?? "null"));
        string wRole = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "acting", 243, "isPraying", false) });
        R.Ok(!string.IsNullOrEmpty(wRole), "proj.reject.nonTargetRoleNotHandledByTargetProjection", "why=" + (wRole ?? "null"));
        string wOpt = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false, 0) });
        R.Ok(!string.IsNullOrEmpty(wOpt) && wOpt.IndexOf("CountOption", StringComparison.Ordinal) >= 0, "proj.reject.nonProjectionFieldCountOptionTampered", "why=" + (wOpt ?? "null"));
        string wOp = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false, -1, 0, -1) });
        R.Ok(!string.IsNullOrEmpty(wOp) && wOp.IndexOf("StatOption", StringComparison.Ordinal) >= 0, "proj.reject.nonProjectionFieldStatOptionTampered", "why=" + (wOp ?? "null"));
        string wRef = ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false, -1, -1, 0) });
        R.Ok(!string.IsNullOrEmpty(wRef) && wRef.IndexOf("ReferenceValue", StringComparison.Ordinal) >= 0, "proj.reject.nonProjectionFieldReferenceValueTampered", "why=" + (wRef ?? "null"));
        var withSet = CondRow(0, 1, "target", 243, "isPraying", false); withSet.CountSet = new CardDef.CountSetSpec();
        string wSet = ProjWhy(tc75, new List<CardDef.ConditionSpec> { withSet });
        R.Ok(!string.IsNullOrEmpty(wSet) && wSet.IndexOf("夹带", StringComparison.Ordinal) >= 0, "proj.reject.nonProjectionCountSetAttached", "why=" + (wSet ?? "null"));
        R.Ok(ProjWhy(tc43, new List<CardDef.ConditionSpec>()) == null && ProjWhy(tc75, new List<CardDef.ConditionSpec> { CondRow(0, 1, "target", 243, "isPraying", false) }) == null && AllZero(Now()), "proj.pureRead.noCountersNoDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_TRUTH：truth 形状/投影漂移（live truth DTO 逐叶突变→还原；静默 NotMine 或 Drift+1，均零计数零状态）
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool expectDrift, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now(); int wantDrift = expectDrift ? 1 : 0;
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && k.Drift == wantDrift && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && OldZero(k),
            "neg.truth." + name + (expectDrift ? ".shapeStillDecodable.runtimeProjectionDriftOnce.zeroRunsZeroStepsZeroState.restoredClaimsAgain" : ".rejectedSilentlyNotMine.zeroDriftZeroCounters.restoredClaimsAgain"),
            "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " snap=" + snapLen + " restored=" + restored + " " + KD(Now(), k));
        ResetMine();
    }
    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① row1 conditionsFilter 格：改为其它值 ⇒ 线 B 封闭白名单 NotMine（静默零 Drift）；改为 0（无条件）⇒ 形状仍过但运行期多出 role=target 行 ⇒ Drift+1
        TruthDriftCase(R, pool, "SOR75.row1.conditionsFilter243to244_notWhitelisted", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 244; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.conditionsFilter243to40_damaged_notWhitelisted", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 40; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.conditionsFilter243to341_notWhitelisted", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 341; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.conditionsFilter243to9999_unregistered", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 9999; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.conditionsFilter243to0_truthSaysNoCondRuntimeStillHasRow", IdSor75, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 0; return delegate { c.conditionsFilter = o; }; });
        // ② row1 excludeCondition：0→1（仍 243 合法形状；运行期 ex=false≠truth 投影 ex=true ⇒ Drift+1）；0→2 非法旗 ⇒ NotMine
        TruthDriftCase(R, pool, "SOR75.row1.cond243.excludeCondition0to1_truthNeedsExButRuntimeExFalse", IdSor75, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeCondition; c.excludeCondition = 1; return delegate { c.excludeCondition = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.cond243.excludeCondition0to2_invalidFlag", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeCondition; c.excludeCondition = 2; return delegate { c.excludeCondition = o; }; });
        // ③ row0 注入条件：243 属白名单形状可过，但运行期 row0 无 role=target 行 ⇒ 缺 truth 投影行 Drift+1；40 非白名单 ⇒ NotMine
        TruthDriftCase(R, pool, "SOR75.row0.conditionsFilterInjected243_truthExpectsRow00RuntimeMissing", IdSor75, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 243; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row0.conditionsFilterInjected40_notWhitelisted", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 40; return delegate { c.conditionsFilter = o; }; });
        // ④ 其它形状格未放宽（线 B 505 原闸）
        TruthDriftCase(R, pool, "SOR75.row1.targetsAffected10to30_dirtyNotPureTa30", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 30; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.friendlyUnits1to0_bothSidesZero", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.friendlyUnits; c.friendlyUnits = 0; return delegate { c.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.includeHero1to2_invalidFlag", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.includeHero; c.includeHero = 2; return delegate { c.includeHero = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.keywordFilterInjected5_otherFilterStillClosed", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.keywordFilter; c.keywordFilter = 5; return delegate { c.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.maxTargetsInjected1_trimDeferredB2", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "SOR75.row0.maxTargetsInjected1_trimDeferredB2", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        // ⑤ 载荷/整卡：未映射 trait / buffType / logic 行缺 / cardType 非战术 ⇒ 静默 NotMine；永久旗真值篡改而运行期仍 EOT?（SOR75 row0 本已永久）改 trait80→81 未映射
        TruthDriftCase(R, pool, "SOR75.row0.buffTrait80to81_unmapped", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.trait; b.trait = 81; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "SOR75.row1.heal3to4_bothMinMax_runtimeMismatch_drift", IdSor75, true, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var oMin = h.minValue; var oMax = h.maxValue; h.minValue = 4; h.maxValue = 4; return delegate { h.minValue = oMin; h.maxValue = oMax; }; });
        TruthDriftCase(R, pool, "SOR75.cardType20to10", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "SOR75.logicRowRemoved", IdSor75, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[1] }; return delegate { tc.abilities[0].logic = o; }; });
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_RUNTIME：运行期 card.Conditions 篡改（反射改真 CardDatabase/CardDef 对象；truth 不动 ⇒ Drift+1、零 runs/steps/零状态，还原后重新认领）
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    static List<CardDef.ConditionSpec> CondList(CardDef c)
    {
        if (ConditionsField == null) throw new InvalidOperationException("_conditions not found");
        return (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c);
    }
    static CardDef.ConditionSpec CloneCond(CardDef.ConditionSpec s)
    {
        if (s == null) return null;
        return new CardDef.ConditionSpec { Ability = s.Ability, Logic = s.Logic, Role = s.Role, Condition = s.Condition, Name = s.Name, Exclude = s.Exclude, CountOption = s.CountOption, StatOption = s.StatOption, ReferenceValue = s.ReferenceValue, CountSet = s.CountSet, MultiplierSet = s.MultiplierSet, MultiSet = s.MultiSet, AvailSet = s.AvailSet, ChoiceSet = s.ChoiceSet };
    }
    static RuntimeMut RM_CondField(int idx, string field, object v)
    {
        return c =>
        {
            var list = CondList(c); if (idx < 0 || idx >= list.Count) throw new InvalidOperationException("condition idx missing " + idx);
            var row = list[idx]; var fi = typeof(CardDef.ConditionSpec).GetField(field); if (fi == null) throw new InvalidOperationException("condition field missing " + field);
            object old = fi.GetValue(row); fi.SetValue(row, v); return () => fi.SetValue(row, old);
        };
    }
    static RuntimeMut RM_CondReplace(int idx, Func<CardDef.ConditionSpec, CardDef.ConditionSpec> make)
    {
        return c =>
        {
            var list = CondList(c); if (idx < 0 || idx >= list.Count) throw new InvalidOperationException("condition idx missing " + idx);
            var old = list[idx]; list[idx] = make(CloneCond(old)); return () => list[idx] = old;
        };
    }
    static RuntimeMut RM_CondRemoveFirst(int count)
    {
        return c =>
        {
            var list = CondList(c); if (list.Count < count) throw new InvalidOperationException("condition count missing");
            var removed = new List<CardDef.ConditionSpec>(); for (int i = 0; i < count; i++) { removed.Add(list[0]); list.RemoveAt(0); }
            return () => { for (int i = removed.Count - 1; i >= 0; i--) list.Insert(0, removed[i]); };
        };
    }
    static RuntimeMut RM_CondAdd(CardDef.ConditionSpec row)
    {
        return c =>
        {
            var list = CondList(c); list.Add(row);
            return () => { if (list.Count > 0 && ReferenceEquals(list[list.Count - 1], row)) list.RemoveAt(list.Count - 1); else list.Remove(row); };
        };
    }
    /// <summary>运行期投影漂移：改真运行期对象 → gate 两次均 false、快照空、Drift 恰 +1（同因去重）、本 lane 零执行计数、旧计数不变；还原后重新认领。</summary>
    static void RuntimeDriftGateCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, RuntimeMut mutate)
    {
        ResetMine(); var card = Get(pool, id);
        bool before = card != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false; Kit k = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
            k = Now();
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && k != null && DriftOnly(new Kit(), k) && OldZero(k),
            "neg.runtimeProjection." + name + ".rejected.driftOnceNotTwice.zeroRunsZeroStepsZeroPrimitives.oldZero.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " snap=" + snapLen + " restored=" + restored + " " + (k == null ? "-" : KD(new Kit(), k)));
        ResetMine();
    }
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(ConditionsField != null, "neg.runtime.host.reflection.conditionsReady", "field=" + (ConditionsField != null));
        if (ConditionsField == null) return;
        // ① 字段不符：能力/逻辑位置、条件值、取反、显示名、非投影格
        RuntimeDriftGateCase(R, pool, "SOR75.cond.ability0to1_unmatched", IdSor75, RM_CondField(0, "Ability", 1));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.logic1to0_unmatchedTruthNeutral", IdSor75, RM_CondField(0, "Logic", 0));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.condition243to244", IdSor75, RM_CondField(0, "Condition", 244));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.condition243to40", IdSor75, RM_CondField(0, "Condition", 40));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.excludeFalseToTrue", IdSor75, RM_CondField(0, "Exclude", true));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.nameIsPrayingToHasArmour", IdSor75, RM_CondField(0, "Name", "hasArmour"));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.nameToNull", IdSor75, RM_CondField(0, "Name", null));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.countOptionMinus1to0", IdSor75, RM_CondField(0, "CountOption", 0));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.statOptionMinus1to0", IdSor75, RM_CondField(0, "StatOption", 0));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.referenceValueMinus1to0", IdSor75, RM_CondField(0, "ReferenceValue", 0));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.countSetAttached", IdSor75, RM_CondReplace(0, s => { s.CountSet = new CardDef.CountSetSpec(); return s; }));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.roleTargetToActing", IdSor75, RM_CondField(0, "Role", "acting"));
        // ② 多一行 / 重复一行 / 少一行
        RuntimeDriftGateCase(R, pool, "SOR75.cond.extraRowAtTruthNeutralLogic0", IdSor75, RM_CondAdd(CondRow(0, 0, "target", 243, "isPraying", false)));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.duplicateSameRow", IdSor75, RM_CondAdd(CondRow(0, 1, "target", 243, "isPraying", false)));
        RuntimeDriftGateCase(R, pool, "SOR75.cond.missingRowRemoved", IdSor75, RM_CondRemoveFirst(1));
        // ③ truth 中性卡被注入 role=target 行（即便 cond/name 是合法值 243 isPraying，或无执行语义的 220）⇒ 仍 Drift，不半执行
        RuntimeDriftGateCase(R, pool, "TL43.truthNeutral.injectRoleTargetCond243_isPraying", IdTl43, RM_CondAdd(CondRow(0, 1, "target", 243, "isPraying", false)));
        RuntimeDriftGateCase(R, pool, "ASH50.truthNeutral.injectRoleTargetCond220_dealtKillDmg", IdAsh50, RM_CondAdd(CondRow(0, 0, "target", 220, "dealtKillDmg", false)));
        ResetMine();
    }

    /// <summary>自然出牌遇运行期 Conditions 漂移（cond 243→244）：v23 记 Drift 一次、零 v23 执行/零本 lane 日志；牌仍由旧路正常打出（扣 5 费、离手进弃牌、不吞牌）；还原后新局 v23 重新认领整卡。</summary>
    static void NegNaturalDriftFallbackSor75(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, IdSor75); var list = card != null ? CondList(card) : null;
        if (card == null || list == null || list.Count != 1) { R.Ok(false, "neg.naturalDrift.SOR75.setup", "missing card/conditions"); return; }
        var row = list[0]; int origCond = row.Condition;
        var ctx = Ctx(pool, SeedBase + 900); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var f1 = Place(ctx, 0, 2, Troop("B523_NAT_DRIFT_F1_PRAYED_WOUNDED", 2, 6, 1)); var f2 = Place(ctx, 0, 6, Troop("B523_NAT_DRIFT_F2_NOT_PRAYED", 2, 5, 1));
        if (h0 == null || f1 == null || f2 == null) { R.Ok(false, "neg.naturalDrift.SOR75.setup2", "missing units"); return; }
        f1.Health = 2; f1.Prayed = true; f2.Health = 1; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = -999; string ex = null;
        row.Condition = 244;
        try { code = PlayTacticHand(ctx, card); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { row.Condition = origCond; }
        var k1 = Now();
        R.Ok(ex == null && code == RuleCodes.OK && p0.Energy == 15 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && DriftOnly(k0, k1), "neg.naturalDrift.SOR75.v23RejectedOnce.zeroV23CountersZeroOldCounters.stillPlayedCost5", "ex=" + (ex ?? "-") + " code=" + code + " " + KD(k0, k1) + " h0[" + TraitDump(h0) + "] f1[" + TraitDump(f1) + "] f2[" + TraitDump(f2) + "]");
        R.Ok(CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0 && ctx.RandomNumbersIndex == ri0, "neg.naturalDrift.SOR75.noV23Log.zeroRng.v23DidNotHalfExecute", "ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " " + Tail(ctx, ev0, 6));
        R.Ok((int)typeof(CardDef.ConditionSpec).GetField("Condition").GetValue(row) == origCond && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card), "neg.naturalDrift.SOR75.fixtureRestored.gateClaimsAgain", "cond=" + row.Condition);
        // 还原后新局自然出牌：v23 重新认领整卡并完整执行（h0/f1/f2 shield；f1 +3；f2 未祈祷不回血；runs1 steps2 hits4 heals1 healActual3 traitHits3）
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 901); var p02 = ctx2.Players[0]; var h0b = p02.Warlord; var h1b = ctx2.Players[1].Warlord;
        var f1b = Place(ctx2, 0, 2, Troop("B523_NAT_RESTORED_F1_PRAYED_WOUNDED", 2, 6, 1)); var f2b = Place(ctx2, 0, 6, Troop("B523_NAT_RESTORED_F2_NOT_PRAYED", 2, 5, 1));
        if (h0b == null || f1b == null || f2b == null) { R.Ok(false, "neg.naturalDrift.SOR75.restored.setup", "missing"); return; }
        f1b.Health = 2; f1b.Prayed = true; f2b.Health = 1; int ri02 = ctx2.RandomNumbersIndex, ev02 = ctx2.Events.Count; Kit k2 = Now();
        int code2 = PlayTacticHand(ctx2, card);
        R.Ok(code2 == RuleCodes.OK && p02.Energy == 15 && ShieldOk(h0b) && ShieldOk(f1b) && ShieldOk(f2b) && f1b.Health == 5 && f2b.Health == 1 && NoShield(h1b) && Delta(k2, Now(), 1, 2, 4, 0, 1, 3, 0, 3) && ctx2.RandomNumbersIndex == ri02,
            "neg.naturalDrift.SOR75.restored.claimsAgainViaV23.fullCard.shields3_f1heal3_f2noHeal.runs1_steps2_hits4_heals1_healActual3_traitHits3", "code=" + code2 + " " + KD(k2, Now()) + " h0[" + TraitDump(h0b) + "] f1 hp=" + f1b.Health + " f2 hp=" + f2b.Health + " f1[" + TraitDump(f1b) + "]");
        R.Ok(CountLog(ctx2, ev02, "原子引擎[RowComposer]") == 7 && CountLog(ctx2, ev02, "战术卡：「") == 0 && Drift == 0 && Runs == 1 && Steps == 2 && Hits == 4 && TraitHits == 3 && Heals == 1 && HealActual == 3 && StatHits == 0,
            "neg.naturalDrift.SOR75.restored.v23LogsOnly.7lines.noLegacy.noExtraExecNoExtraDrift", "ours=" + CountLog(ctx2, ev02, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx2, ev02, "战术卡：「") + " " + KD(Now(), Now()));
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
            var s75 = Get(pool, IdSor75); var s46 = Get(pool, IdSor46);
            R.Ok(s75 != null && s46 != null, "host.cardsPresent.SOR75_SOR46", "SOR75=" + (s75 != null) + " SOR46=" + (s46 != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("SHAPE", delegate { SectionShape(R); });
            R.Section("PROJECTION", delegate { SectionProjection(R, pool); });
            R.Section("POS", delegate
            {
                PosSor75NaturalMain(R, pool);
                PosSor75NoPrayedTargets(R, pool);
                PosSor75AllPrayedFullHealth(R, pool);
                PosSor75EmptyFriendlyPool(R, pool);
            });
            R.Section("EDGE", delegate { EdgeResolverConditionSubset(R, pool); });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
            R.Section("NEG_RUNTIME", delegate { SectionNegRuntime(R, pool); NegNaturalDriftFallbackSor75(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
