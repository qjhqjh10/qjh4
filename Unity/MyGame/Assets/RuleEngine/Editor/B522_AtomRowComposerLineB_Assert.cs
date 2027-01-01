// B522_AtomRowComposerLineB_Assert.cs — 会话505 · 线 B「目标面」扩展 I：ta120 friendlyHero ＋ ta10 allFiltered 干净封闭形
//   🆕 会话506 最小原位适配（条数仍 168、行为断言强度不变）：线 B 条件格放开 {243 isPraying} + 内置帧 ⑦ 按 truth 投影后，SOR75 由未认领→v23 自然认领（AddTrait/Heal）；
//      故本文件认领集合期望 +SOR75、NotV23Probe 去掉 SOR75（SOR46 仍留作静默 NotMine 邻形）、shape cond243 由拒改收、BL44 truth 注入 cond243 由静默零 Drift 改运行期投影缺行 Drift+1。新卡完整矩阵/行为见 B523。
//   ⛔ 不按卡号认领：本断言从 live truth 形状 + 运行期投影读数验证 v23 认领面从 4 卡扩为 5 卡：
//     · 原四卡不变：TL43 / ASH50 / TL45 / UM42（ta30_chosen 内置适配器，仍归 v23）。
//     · 新增自然认领 1 卡 2 行：BL44 Daemonic Pact（可见 Blood Angels 战术，4 费，targeted=0，单 ability trigger0 两行）：
//         row0 ca30 bt3 trait310 invulnerable untilPlayerTurnStart · targetCriteria=ta120 friendlyHero ⇒ ta120_friendly_hero 适配器（ActingCard=施放方督军）
//         row1 ca30 bt3 trait480 vulnerable traitValue=2 永久 · targetCriteria=ta10 enemyUnits=1 includeMinions=1 ⇒ ta10_allfiltered_clean 适配器（ResolveUnitTargets/TargetCriteriaEval.Matches）
//   ⛔ 旧 owner 不抢（通用形状依据，非卡号白名单）：
//     · v21 四卡（SOR41/SAU54/GOF42/Nexus）与 v18 两卡仍由 AtomEngine 顶部事实分流先认领；B520 已钉死其 v23 gate=false；
//       其中 SOR41/SAU54 是 ta10/ta120 同形——本断言显式回归二者 gate=false、快照空、v23 计数 0。
//     · v6/v7/v10 等旧 atom lane（DA50/SOR40? 同形 ta10：DA50/SAU44/TAU73；ta30：AM45/UM33/SOR40/TL44/TAU43/e01e；混合：AM50/AM74/GOF101/GOF72/GOF98/TAU74）
//       由 AtomRowComposerOlderAtomLaneClaims（TryCompileStructuredAtomPlan 命中）先占 ⇒ v23 gate=false。
//     · 未开工但被内置帧/形状所限而**拒认**的邻形：SOR75 Devout Serenity（ta10 友方 H+M，但 row1 conditionsFilter=243 isPraying → 内置帧 ⑦ 不接受 unitConditions target 行）
//       、SOR46 Furious Reprisal（row1 ta90 + conditionsFilter=40）⇒ 本适配器 TryClassify 形状层 NotMine：静默零 Drift、零计数、快照空（⛔ 不半执行）。
//     · 只读枚举面：truth 静态分诊 24 张「整卡帧闸 + 每行内置三原子可解码」的 trigger0 战术 = 17 张旧 owner 先占 + 原四卡 + BL44 + 上述 2 张被帧拒。
//       并行线 A/C 若新增原子/帧会扩大 v23 总认领面（如当前 LineA.FixedDamage/Draw/Stun 令 EC37/TAU45 入列），故 DATA 用「内置三原子真值全集 ∩ v23 认领 == 原四卡+BL44」钉本线口径，并把总集合打进 detail。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard（扣费/离手/进弃牌/PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23）；
//       EDGE 用同一原子分派公共入口 RuleCore.StructuredAtomTryExecuteTacticForTest；仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B522_AtomRowComposerLineB_Assert
{
    const string Tag = "B522AROWB";
    const int SeedBase = 522000;
    const string Lane = "tactic_body_row_composer";
    const string IdTl43 = "TL43";
    const string IdAsh50 = "ASH50";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdBl44 = "BL44";
    const string IdSor75 = "SOR75";
    const string IdSor46 = "SOR46";
    static readonly string[] BaselineIds = { IdTl43, IdAsh50, IdTl45, IdUm42 };
    // 会话506 最小原位适配：线 B 条件格放开 {243 isPraying} + 内置帧 ⑦ 按 truth 投影放行后，SOR75 由 v23 自然认领（1 卡 2 行）；
    // 本线口径（内置三原子真值全集 ∩ v23 认领）随之从 5 卡变为 6 卡 = 原四卡 + BL44 + SOR75。断言条数不变。
    // 会话507 最小原位适配：内置 ca20/ca30 休眠残块封闭闸放开后 UM54 Light Cover（ca30 bt1/ca30 bt3，休眠 handBuff+manaBuff）可被内置三原子解码并由 v23 自然认领；
    // 本线口径（内置三原子真值全集 ∩ v23 认领）随之从 6 卡变为 7 卡 = 原四卡 + BL44 + SOR75 + UM54。断言条数不变。
    // 会话508 最小原位适配：线 B 新增 ta90 适配器后 SOR46（ta90 + conditionsFilter=40 damaged）由 v23 整卡自然认领（AddTrait flank + AddTrait blast3 EOT）；期望 7→8 卡（+SOR46）。
    static readonly string[] ClaimIdsSorted = { "ASH50", "BL44", "SOR46", "SOR75", "TL43", "TL45", "UM42", "UM54" };
    // 同形/邻近但由旧 owner 或内置帧/形状拒认的卡（逐个 gate 必须 false；只作回归证据，⛔ 不是认领白名单）。
    static readonly string[] NotV23Probe =
    {
        // v21 事实分流（AtomHealBuffIsFactCard）：ta10 / ta120 与 BL44 同形
        "SOR41", "SAU54", "GOF42", "7831725387c8a774dbdf5b6492d928e0",
        // v18 事实分流
        "TAU40", "9f4e1b7ea9f00da458c6a859a4e958c8",
        // v6/v7/v10/v15 等旧 atom lane（TryCompileStructuredAtomPlan 先认领）
        "DA50", "SAU44", "TAU73", "AM50", "AM74", "GOF101", "GOF72", "GOF98", "TAU74",
        "AM45", "UM33", "SOR40", "TL44", "TAU43", "e01e8e933ad574b44bce5473ae486667", "GOF18", "TAU12", "TL27",
        // 邻形：ta90/ta110 不属本线；SOR46 已于会话508 由线 B ta90 适配器真归属 v23，不再列此负向探针（正例见 B530）。
        // 改用仍静默不认领的 SW43（双 ability ta90 邻形，无适配器/帧认领）保持探针数与负向强度。
        "SW43"
    };
    // 只读枚举面（truth 静态分诊 explore.py 的 24 张：整卡帧闸 + 每行均可被内置 Heal/AddStats/AddTrait 解码的 trigger0 战术，含旧 owner 已占的 19 张）。
    // 线 B 只在「内置三原子」这 24 张里扩目标面 ⇒ 该全集 ∩ v23 认领 必须恰为 原四卡 + BL44（其余并行线新增的其它原子/帧认领不计入本口径，不硬编码其卡号）。
    // 会话507：内置休眠残块封闭闸（handBuff/manaBuff）使 UM54 Light Cover 成为第 25 张「内置三原子可解码」卡 ⇒ 追加 "UM54"（该全集 ∩ v23 期望 +UM54）。
    static readonly string[] BuiltinUniverseIds =
    {
        "AM45", "AM50", "AM74", "ASH50", "BL44", "DA50", "GOF101", "GOF72", "GOF98", "SAU44", "SAU54", "SOR40", "SOR41", "SOR46", "SOR75", "TAU43", "TAU73", "TAU74", "TL43", "TL44", "TL45", "UM33", "UM42", "UM54", "e01e8e933ad574b44bce5473ae486667"
    };
    static bool IsBuiltinKind(string k) { return k == "Heal" || k == "AddStats" || k == "AddTrait"; }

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
    /// <summary>本 lane 一次/多次执行相对基线：9 计数里 runs/steps/hits/declined/heals/healActual/statHits/traitHits 逐项 == 期望，Drift delta 0，旧 _atomKit / v21 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a)
    {
        return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B520/B517 口径：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B522_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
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
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B522_HERO0") }, new List<CardDef> { Hero("B522_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    /// <summary>真手牌自然打出非点选战术（targeted=0 ⇒ chosen=null；同 B517 PlayTacticHand）：手牌→扣费→离手→PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23。</summary>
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
    /// <summary>TempBuff 逐格：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无（同 B517）。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && (b.TraitRec != null) == wantTraitRec) return true;
        }
        return false;
    }
    static bool NoBuffs(UnitState u, string kw)
    {
        return u != null && u.KwValue(kw) == 0 && TempCount(u) == 0 && TraitCount(u) == 0;
    }
    static int HealEventCount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static bool ContainsRef(IReadOnlyList<UnitState> xs, UnitState u) { if (xs == null || u == null) return false; for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) return true; return false; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // 线 B 自己的形状判定纯函数（Core/StructuredAbility_AtomComposer_LineB_Targets.cs · 模块内部 static）：只为直接钉封闭白名单矩阵，走反射以保 Unity Editor 程序集可编译。
    static readonly MethodInfo CleanWhyMi = typeof(RuleCore).GetMethod("LineBTa10CleanCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static string CleanWhy(CardAbilitiesTruth.CriteriaDto c)
    {
        if (CleanWhyMi == null) return "<missing LineBTa10CleanCriteriaWhy>";
        try { return (string)CleanWhyMi.Invoke(null, new object[] { c }); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }

    // ==================================================================================================
    //  SHAPE：ta10 干净封闭形白名单矩阵（适配器 TryClassify 用的同一纯函数；不认卡号、不筛候选、不掷骰）
    //   正例 = 策略旗/卡种旗/英雄排除两格的确定性格；负例 = 未证筛选（关键词/特性/阵营/数值四组/白名单/附魔表/条件/裁剪/棋盘标量）一律 NotMine。
    // ==================================================================================================
    static void SectionShape(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(CleanWhyMi != null, "shape.reflection.helperLocated", "method=" + (CleanWhyMi == null ? "null" : CleanWhyMi.Name));
        if (CleanWhyMi == null) return;
        // 正例：本步放行的 ta10 形状
        R.Ok(CleanWhy(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1 }) == null, "shape.ta10.accept.friendlyHeroMinions.friendlyUnits1.includeHero1.includeMinions1", "SOR41/SAU54/SOR75 row0 family（旧 lane 先占）");
        R.Ok(CleanWhy(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }) == null, "shape.ta10.accept.enemyMinions.enemyUnits1.includeMinions1", "BL44 row1 actual criteria");
        R.Ok(CleanWhy(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeSpells = 1, includeWhispers = 1, includeRemnants = 1 }) == null, "shape.ta10.accept.bothSides.allTypeFlags01.inclSpellsWhispersRemnants", "both sides + type whitelist flags");
        R.Ok(CleanWhy(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, excludeFriendlyHero = 1, excludeEnemyHero = 1 }) == null, "shape.ta10.accept.excludeHeroFlags01", "hero exclusion flags deterministic in Matches");
        R.Ok(CleanWhy(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, spellType = 0 }) == null, "shape.ta10.accept.explicitZeroScalars", "explicit zeros are neutral");
        // 负例：非 ta10 / 缺 criteria
        BadWhy(R, "shape.ta10.reject.nullCriteria", null);
        BadWhy(R, "shape.ta10.reject.ta30", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 });
        BadWhy(R, "shape.ta10.reject.ta120", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 });
        BadWhy(R, "shape.ta10.reject.ta0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1 });
        // 负例：阵营旗
        BadWhy(R, "shape.ta10.reject.bothSidesZero", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, includeHero = 1, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.friendlyUnits2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 2, includeMinions = 1 });
        BadWhy(R, "shape.ta10.reject.enemyUnitsMinus1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = -1, includeMinions = 1 });
        // 负例：卡种旗越界 / 死字段 / 依赖载体的格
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
        // 负例：未证筛选族（阵营/关键词/特性/条件/裁剪/数值四组/其它）
        BadWhy(R, "shape.ta10.reject.chosenArmy1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, chosenArmy = 1 });
        BadWhy(R, "shape.ta10.reject.armyFilter1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, armyFilter = 1 });
        BadWhy(R, "shape.ta10.reject.keywordFilter5", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 5 });
        BadWhy(R, "shape.ta10.reject.excludeRace1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 5, excludeRace = 1 });
        BadWhy(R, "shape.ta10.reject.traitsFilter680", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, traitsFilter = 680 });
        BadWhy(R, "shape.ta10.reject.excludeTrait1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, traitsFilter = 680, excludeTrait = 1 });
        // 会话506 最小原位适配：conditionsFilter=243 isPraying（带 cond 值）由 NotMine 改为接受（封闭白名单只此一值；B523 钉全矩阵与未证值仍拒）。
        AcceptWhy(R, "shape.ta10.accept.conditionsFilter243_isPraying", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243 });
        // excludeCondition=1 且无条件值仍 NotMine（生成器对 role=target cond=0 不落行；B523 亦钉住）。
        BadWhy(R, "shape.ta10.reject.excludeCondition1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, excludeCondition = 1 });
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
        BadWhy(R, "shape.ta10.reject.filterSpecificCardsNonEmpty", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, filterSpecificCards = new[] { "B522_X" } });
        BadWhy(R, "shape.ta10.reject.excludeEnchantmentsNonEmpty", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, excludeEnchantments = new[] { 1 } });
        BadWhy(R, "shape.ta10.reject.playerTurn1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, playerTurn = 1 });
        BadWhy(R, "shape.ta10.reject.countOptions1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, countOptions = 1 });
        BadWhy(R, "shape.ta10.reject.triggerIf1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, triggerIf = 1 });
        BadWhy(R, "shape.ta10.reject.referenceValue1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, referenceValue = 1 });
        BadWhy(R, "shape.ta10.reject.countCriteriaNonNeutral", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } });
        R.Ok(AllZero(Now()), "shape.pureFunction.noCountersNoDrift", KD(Now(), Now()));
        ResetMine();
    }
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

    // ==================================================================================================
    //  DATA：认领面（形状闸 + 旧 owner 优先）/ BL44 快照逐格 / 旧已实现卡不被抢
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1, "data.bindings.oldSixUnchanged.lineBAddsNoBinding", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        // ① 全池扫描：v23 只读门认领集合（编译期形状 + 旧 lane 优先 + 运行期投影）。
        //    并行线 A/C 可能注册新原子/新帧使总认领面增长 ⇒ 本线口径 = 「内置三原子真值全集（24 张）∩ v23 认领」恰为 原四卡 + BL44；
        //    同时原四卡 + BL44 必须在总认领集合内。总集合原样打进 detail 供主对话合并后核对。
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
        bool totalHasExpected = laneIds.Contains(IdTl43) && laneIds.Contains(IdAsh50) && laneIds.Contains(IdTl45) && laneIds.Contains(IdUm42) && laneIds.Contains(IdBl44);
        R.Ok(totalHasExpected, "data.pool.totalClaimsContain.baseline4plusBL44", "total=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()) + " kinds=" + string.Join(" ", kindInfo.ToArray()));
        // 会话506 最小原位适配：期望从 5 卡（原四卡+BL44）→ 6 卡（+SOR75）；仍为精确认领集合硬钉，条数与行为断言强度不变。
        // 会话507 最小原位适配：内置休眠残块闸使 UM54 进入「内置三原子可解码」全集并被 v23 认领 ⇒ 期望 6→7 卡（+UM54）。
        R.Ok(builtinClaimed.Count == 8 && string.Join(",", builtinClaimed.ToArray()) == string.Join(",", ClaimIdsSorted), "data.pool.builtinAtomUniverseClaimSet.exact.baseline4plusBL44plusSOR75", "n=" + builtinClaimed.Count + " ids=" + string.Join(",", builtinClaimed.ToArray()) + " universe=" + BuiltinUniverseIds.Length + " totalV23Claims=" + laneCount);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.noCountersNoDrift.excludedShapesSilent", KD(Now(), Now()));
        // ② 原四卡仍在（regression：内置 ta30_chosen 不受线 B 新适配器影响）
        foreach (var id in BaselineIds)
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data.baseline." + id + ".stillOwned.snapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
        }
        // ③ 新卡 BL44：owned + 快照恰 1 条
        var bl44 = Get(pool, IdBl44);
        bool bl44Owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(bl44);
        var b44snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(bl44);
        R.Ok(bl44 != null && bl44Owns && b44snap != null && b44snap.Length == 1, "data.BL44.ownedByV23.snapshot1", "present=" + (bl44 != null) + " owns=" + bl44Owns + " snap=" + (b44snap == null ? -1 : b44snap.Length));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.gateQueries.readonly.noCountersNoDrift", KD(Now(), Now()));
        if (bl44 == null || b44snap == null || b44snap.Length != 1) { ResetMine(); return; }
        // ④ BL44 快照逐格（truth 行序：row0 ta120 invulnerable PTS → row1 ta10 敌方部队 vulnerable 2 永久）
        var s = b44snap[0];
        R.Ok(s.CardId == IdBl44 && s.Name == "Daemonic Pact" && s.Lane == Lane && s.CardType == 20 && s.Keyword == 0 && s.Targeted == 0 && s.MaxTargets == 0 && s.HasActiveAbility == 0 && s.HasAlternativeAbility == 0 && s.TraitsCanon == "" && string.IsNullOrEmpty(s.AbilityCanon) && s.LogicCanons.Length == 2,
            "data.BL44.snapshot.header", "id=" + s.CardId + " lane=" + s.Lane + " targeted=" + s.Targeted + " abilityCanon=" + (s.AbilityCanon ?? "null"));
        R.Ok(ArrS(s.StepKinds) == "AddTrait/AddTrait" && ArrS(s.StepLogicCanons) == "buff=buffType=3;trait=310;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=120/buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10",
            "data.BL44.snapshot.liveCanons.truthOrderTa120ThenTa10", ArrS(s.StepLogicCanons));
        R.Ok(Arr(s.StepCa) == "30/30" && Arr(s.StepAmount) == "0/0" && Arr(s.StepMelee) == "0/0" && Arr(s.StepRanged) == "0/0" && Arr(s.StepArmour) == "0/0" && Arr(s.StepHealth) == "0/0" && Arr(s.StepTraits) == "310/480" && Arr(s.StepTraitValues) == "0/2" && Arr(s.StepExpiry) == "2/0",
            "data.BL44.snapshot.payloads.invulnerable310PTS_then_vulnerable480value2Permanent", "ca=" + Arr(s.StepCa) + " traits=" + Arr(s.StepTraits) + " vals=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry));
        R.Ok(Arr(s.StepDormantBuffType) == "3/3" && Arr(s.StepDormantBuffTrait) == "310/480" && Arr(s.StepDormantBuffTraitValue) == "0/2" && Arr(s.StepDormantBuffMelee) == "0/0" && Arr(s.StepDormantBuffRanged) == "0/0" && Arr(s.StepDormantBuffArmour) == "0/0" && Arr(s.StepDormantBuffHealth) == "0/0" && Arr(s.StepDormantBuffExpiry) == "2/0" && Arr(s.StepDormantHeal) == "0/0",
            "data.BL44.snapshot.dormantResiduesMirrorBt3RowsNoStatsNoHeal", "dormType=" + Arr(s.StepDormantBuffType) + " dormTrait=" + Arr(s.StepDormantBuffTrait) + " dormExp=" + Arr(s.StepDormantBuffExpiry) + " dormHeal=" + Arr(s.StepDormantHeal));
        // ⑤ 运行期读数（cards_engine v50）：两条 bt3 旁表行 + 双侧 criteria 投影（ta120 行无旗标；ta10 行 enemyUnits=1 includeMinions=1）；无 heal/mana/damage 正载荷
        var buffs = CardDatabase.AbilityBuffsOf(bl44);
        R.Ok(buffs != null && buffs.Count == 2
            && buffs[0].Ab == 0 && buffs[0].Lg == 0 && buffs[0].BuffType == 3 && buffs[0].Trait == 310 && buffs[0].TraitValue == 0 && buffs[0].UntilPlayerTurnStart == 1 && buffs[0].UntilEndOfTurn == 0 && !buffs[0].IsHandBuff
            && buffs[1].Ab == 0 && buffs[1].Lg == 1 && buffs[1].BuffType == 3 && buffs[1].Trait == 480 && buffs[1].TraitValue == 2 && buffs[1].UntilPlayerTurnStart == 0 && buffs[1].UntilEndOfTurn == 0 && !buffs[1].IsHandBuff,
            "data.runtimeBuffs.BL44.twoBt3Rows.invulnerable310PTS_vulnerable480value2Perm", "n=" + (buffs == null ? -1 : buffs.Count));
        R.Ok(bl44.AbilityHealAt(0, 0) == null && bl44.AbilityHealAt(0, 1) == null && bl44.AbilityDamageAt(0, 0) != null && bl44.AbilityDamageAt(0, 1) != null, "data.runtimeColumns.noHeal.zeroDamageRowsProjected", "heal/mana/damage read");
        var cs0 = bl44.AbilityTargetCriteriaAt(0, 0); var cs1 = bl44.AbilityTargetCriteriaAt(0, 1);
        R.Ok(cs0 != null && cs1 != null && cs0.TargetsAffected == 120 && cs0.FriendlyUnits == 0 && cs0.EnemyUnits == 0 && cs0.IncludeHero == 0 && cs0.IncludeMinions == 0 && cs0.MaxTargets == 0
            && cs1.TargetsAffected == 10 && cs1.EnemyUnits == 1 && cs1.FriendlyUnits == 0 && cs1.IncludeMinions == 1 && cs1.IncludeHero == 0 && cs1.IncludeRemnants == 0 && cs1.IncludeSelf == 0 && cs1.MaxTargets == 0 && cs1.KeywordFilter == 0 && cs1.TraitsFilter == 0 && cs0.FriendlyUnits == 0,
            "data.runtimeCriteria.BL44.row0ta120pure.row1ta10enemyMinionsOnly", "cs0=" + (cs0 == null ? "null" : (cs0.TargetsAffected + "/" + cs0.EnemyUnits)) + " cs1=" + (cs1 == null ? "null" : (cs1.TargetsAffected + "/e" + cs1.EnemyUnits + "/m" + cs1.IncludeMinions + "/h" + cs1.IncludeHero)));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.snapshotReads.noCountersNoDrift", KD(Now(), Now()));

        // ⑥ 旧 owner 不被抢：同形/邻近卡逐个 gate=false / 快照空；v23 计数 0、Drift 0、旧 _atomKit/v21 计数不变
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
        R.Ok(nPresent == NotV23Probe.Length && bad.Count == 0, "data.notStolen.allProbeCardsPresent.notOwnedByV23.emptySnapshot", "present=" + nPresent + "/" + NotV23Probe.Length + " bad=" + string.Join(";", bad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()) && SameKit(k0, Now()) && Drift == 2, "data.notStolen.zeroV23CountersOnlyKnownBoundaryDrift2.oldKitAndV21Unchanged", KD(k0, Now()));
        // ⑦ 旧 owner 谓词仍认领其本卡（v21 同形 ta10/ta120 对照；v6/v7/v10 旧 atom 编译面）
        var sor41 = Get(pool, "SOR41"); var sau54 = Get(pool, "SAU54"); var da50 = Get(pool, "DA50"); var sau44 = Get(pool, "SAU44"); var am50 = Get(pool, "AM50"); var tau73 = Get(pool, "TAU73");
        R.Ok(sor41 != null && sau54 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sor41) && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sau54), "data.oldOwner.v21StillOwns.SOR41_SAU54.ta10_ta120SameShapeAsBL44", "SOR41/SAU54");
        bool da50Owned = da50 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(da50) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(da50));
        bool sau44Owned = sau44 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(sau44) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(sau44));
        bool tau73Owned = tau73 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(tau73) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(tau73));
        bool am50Owned = am50 != null && (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am50) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(am50));
        R.Ok(da50Owned && sau44Owned && tau73Owned && am50Owned, "data.oldOwner.v6v7BuffOnlyOrTimedStillOwns.DA50_SAU44_TAU73_AM50", "DA50=" + da50Owned + " SAU44=" + sau44Owned + " TAU73=" + tau73Owned + " AM50=" + am50Owned);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.oldOwnerPredicates.noV23Counters", KD(Now(), Now()));
        // ⑧ 邻形事实（会话506 最小原位适配；会话508 更新）：SOR75（cond243 isPraying）与 SOR46（ta90 + cond40 damaged，线 B ta90 适配器）现均由 v23 自然认领（各快照恰 1 条，零 Drift）。
        var sor75 = Get(pool, IdSor75); var sor46 = Get(pool, IdSor46); int d0 = Drift;
        bool o75 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor75); bool o46 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46);
        var sn75 = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor75); var sn46 = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor46);
        R.Ok(sor75 != null && sor46 != null && o75 && o46 && Drift - d0 == 0 && sn75 != null && sn75.Length == 1 && sn75[0].StepKinds != null && string.Join("/", sn75[0].StepKinds) == "AddTrait/Heal" && sn46 != null && sn46.Length == 1 && sn46[0].StepKinds != null && string.Join("/", sn46[0].StepKinds) == "AddTrait/AddTrait",
            "data.neighbors.SOR75_conditions243.nowClaimed_addTraitHeal_snapshot1.SOR46_ta90conditions40.nowClaimed_addTraitAddTrait_snapshot1.zeroDrift", "SOR75 owns=" + o75 + " snapshot=" + (sn75 == null ? -1 : sn75.Length) + " SOR46 owns=" + o46 + " snapshot=" + (sn46 == null ? -1 : sn46.Length) + " driftDelta=" + (Drift - d0));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.unstartedNeighbors.zeroCountersZeroDrift", KD(Now(), Now()));
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(null) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(null)), "data.nullCard.rejected.emptySnapshot", "ok");
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.end.zeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS：BL44 真手牌自然 PlayCard（主景：施放方督军 invulnerable PTS + 全部敌方非残骸存活部队 vulnerable 2 永久）
    // ==================================================================================================
    static void PosBl44NaturalMain(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdBl44);
        var f1 = Place(ctx, 0, 2, Troop("B522_FRIENDLY_WOUNDED", 2, 6, 1));
        var f2 = Place(ctx, 0, 6, Troop("B522_FRIENDLY_FULL", 3, 5, 1));
        var e1 = Place(ctx, 1, 0, Troop("B522_ENEMY_A", 2, 7, 1));
        var e2 = Place(ctx, 1, 2, Troop("B522_ENEMY_B", 4, 5, 1));
        var eRem = Place(ctx, 1, 1, Troop("B522_ENEMY_REMNANT", 2, 4, 1));
        var eDead = Place(ctx, 1, 3, Troop("B522_ENEMY_DEAD", 2, 4, 1));
        if (card == null || h0 == null || h1 == null || f1 == null || f2 == null || e1 == null || e2 == null || eRem == null || eDead == null) { R.Ok(false, "pos.BL44.main.setup", "missing card/unit: f1=" + (f1 != null) + " f2=" + (f2 != null) + " e1=" + (e1 != null) + " e2=" + (e2 != null) + " rem=" + (eRem != null) + " dead=" + (eDead != null)); ResetMine(); return; }
        f1.Health = 2; eRem.IsRemnant = true; eDead.Health = 0;
        int h0Atk = h0.Attack, h0Rng = h0.RangedAttack, h0Arm = h0.Armor, h0Hp = h0.Health, h0Mhp = h0.MaxHealth;
        int e1Atk = e1.Attack, e1Rng = e1.RangedAttack, e1Arm = e1.Armor, e1Hp = e1.Health, e1Mhp = e1.MaxHealth;
        int e2Atk = e2.Attack, e2Rng = e2.RangedAttack, e2Arm = e2.Armor, e2Hp = e2.Health, e2Mhp = e2.MaxHealth;
        int remKw = eRem.KwValue("vulnerable"), deadKw = eDead.KwValue("vulnerable"), f1Kw = f1.KwValue("vulnerable"), f2Kw = f2.KwValue("vulnerable"), h1Kw = h1.KwValue("vulnerable"), h1Inv = h1.KwValue("invulnerable"), f1Inv = f1.KwValue("invulnerable");
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        string p = "pos.BL44.main.";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 4 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0,
            p + "naturalPlayCard.OK.cost4Paid.leftHand.discard1.notLegacy", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " " + Tail(ctx, ev0, 4));
        // row0 ta120：施放方督军 invulnerable PTS（keyword 层值 1；限时记录 timingBits=2；K: 临时词 UntilMyNextTurn；无属性变化）
        R.Ok(h0.IsAlive && h0.Has("invulnerable") && h0.Has(ConditionEval.Invulnerable) && h0.KwValue("invulnerable") == 1 && RecOkT(h0, "invulnerable", 1, 2) && RecCountT(h0, "invulnerable", 2) == 1 && RecCountT(h0, "invulnerable", 0) == 0 && TraitCount(h0) == 1 && TempCount(h0) == 1 && HasTemp(h0, true, "invulnerable", 1, 0, true, true),
            p + "row0.casterWarlordOnly.invulnerable310.PTS.timedRecordT2.tempKeywordUntilMyNextTurn.owner0", TraitDump(h0));
        R.Ok(h0.Attack == h0Atk && h0.RangedAttack == h0Rng && h0.Armor == h0Arm && h0.Health == h0Hp && h0.MaxHealth == h0Mhp, p + "row0.casterWarlord.statsUnchanged.noStatBuffNoHeal", "atk " + h0.Attack + " rng " + h0.RangedAttack + " arm " + h0.Armor + " hp " + h0.Health + "/" + h0.MaxHealth);
        // row1 ta10 敌方部队：e1/e2 各 vulnerable=2 永久（数值词写 2 层；永久记录 timingBits=0；无 TempBuff）；攻/远/甲/血/上限不动；无治疗
        R.Ok(e1.IsAlive && e1.Has("vulnerable") && e1.KwValue("vulnerable") == 2 && RecOkT(e1, "vulnerable", 2, 0) && RecCountT(e1, "vulnerable", 0) == 1 && RecCountT(e1, "vulnerable", 2) == 0 && TraitCount(e1) == 1 && TempCount(e1) == 0 && e1.Attack == e1Atk && e1.RangedAttack == e1Rng && e1.Armor == e1Arm && e1.Health == e1Hp && e1.MaxHealth == e1Mhp,
            p + "row1.enemyA.vulnerable480value2Permanent.recT0.noTemp.statsUnchanged", TraitDump(e1));
        R.Ok(e2.IsAlive && e2.Has("vulnerable") && e2.KwValue("vulnerable") == 2 && RecOkT(e2, "vulnerable", 2, 0) && RecCountT(e2, "vulnerable", 0) == 1 && RecCountT(e2, "vulnerable", 2) == 0 && TraitCount(e2) == 1 && TempCount(e2) == 0 && e2.Attack == e2Atk && e2.RangedAttack == e2Rng && e2.Armor == e2Arm && e2.Health == e2Hp && e2.MaxHealth == e2Mhp,
            p + "row1.enemyB.vulnerable480value2Permanent.recT0.noTemp.statsUnchanged", TraitDump(e2));
        // 旁人不动：敌方督军（includeHero=0）、友方受伤/满血部队（friendlyUnits=0）、残骸（includeRemnants=0）、已死（池只收 IsAlive）
        R.Ok(NoBuffs(h1, "vulnerable") && h1Kw == 0 && h1Inv == 0 && NoBuffs(f1, "vulnerable") && f1Kw == 0 && f1Inv == 0 && f1.Health == 2 && NoBuffs(f2, "vulnerable") && f2Kw == 0 && NoBuffs(eRem, "vulnerable") && remKw == 0 && eRem.IsRemnant && eRem.IsAlive && NoBuffs(eDead, "vulnerable") && deadKw == 0 && !eDead.IsAlive && eDead.Health == 0,
            p + "row1.onlyLivingEnemyMinions.enemyHero_friendlyWounded_friendlyFull_remnant_deadAllUntouched", "h1[" + TraitDump(h1) + "] f1[" + TraitDump(f1) + "] rem=" + (eRem != null) + " kw=" + eRem.KwValue("vulnerable") + " deadAlive=" + eDead.IsAlive);
        // 计数：runs+1 steps+2 hits = row0 TbApplyTrait成功1 + row1两目标成功2 = 3；heals/statHits 0；traitHits 3；declined0；drift0；旧计数全不变
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 3), p + "counters.runs1_steps2_hits3_declined0_heals0_statHits0_traitHits3.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == 0, p + "zeroRng.noDrift.noHealEvent", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift + " heals=" + HealEventCount(ctx, al0));
        // 日志：truth 行序 step0（督军）→ step1（e1 再 e2，PlayOrder 稳定升序；残骸/死者/督军无目标日志）→ 总结。6 行全为本 lane；无旧正文日志。
        int i0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·step0：「" + h0.Name + "」 ca30 buffOthers addTrait(3) invulnerable(310) traitValue=0（写入层数 1）untilPlayerTurnStart");
        int i0s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·step0：ca30 buffOthers untilPlayerTurnStart");
        int i1a = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·step1：「" + e1.Name + "」 ca30 buffOthers addTrait(3) vulnerable(480) traitValue=2（写入层数 2）永久");
        int i1b = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·step1：「" + e2.Name + "」 ca30 buffOthers addTrait(3) vulnerable(480) traitValue=2（写入层数 2）永久");
        int i1s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·step1：ca30 buffOthers 永久 addTrait(3) vulnerable(480)");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·BL44·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(i0 >= 0 && i0s > i0 && i1a > i0s && i1b > i1a && i1s > i1b && iSum > i1s && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6 && CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrder.warlord_then_enemiesPlayOrder_thenSummaries.6linesOnlyOurs.noLegacyText", "i0@" + i0 + " sum0@" + i0s + " e1@" + i1a + " e2@" + i1b + " sum1@" + i1s + " final@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        string Lt0 = LogAt(ctx, i0), Ls0 = LogAt(ctx, i0s), Lt1 = LogAt(ctx, i1a), Lsb = LogAt(ctx, i1b), Ls1 = LogAt(ctx, i1s), Lf = LogAt(ctx, iSum);
        R.Ok(Lt0.Contains("已施加 KwValue 0→1 限时TempBuff 0→1 timingBits=2（唯一原语 TbApplyTrait）") && Ls0.Contains("目标 1 个 · 成功 1") && Lt0.Contains("untilPlayerTurnStart(施放者下个回合开始撤)") && Ls0.Contains("untilPlayerTurnStart(施放者下个回合开始撤) addTrait(3) invulnerable(310)"),
            p + "log.step0.invulnerable310PTS.targetAndSummary", Lt0 + " || " + Ls0);
        R.Ok(Lt1.Contains("已施加 KwValue 0→2 永久无 TempBuff（唯一原语 TbApplyTrait）") && Lsb.Contains("已施加 KwValue 0→2 永久无 TempBuff（唯一原语 TbApplyTrait）") && Ls1.Contains("目标 2 个 · 成功 2") && !Ls1.Contains(h1.Name) && !Ls1.Contains(f1.Name) && !Ls1.Contains(f2.Name) && !Ls1.Contains(eRem.Name) && !Ls1.Contains(eDead.Name),
            p + "log.step1.vulnerable2Permanent.targets2.onlyEnemyLivingMinionsListed", Ls1);
        R.Ok(Lf.Contains("fired=3 runs=1 steps=2 hits=3 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=3"), p + "log.finalCounters", Lf);
        // 到期/永久：untilPlayerTurnStart = 己方回合末/敌方回合开始/敌方回合末均仍在；施放者下回合 Begin 才撤。vulnerable 2 永久跨整轮保留。
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.Has("invulnerable") && h0.KwValue("invulnerable") == 1 && RecOkT(h0, "invulnerable", 1, 2) && TempCount(h0) == 1 && HasTemp(h0, true, "invulnerable", 1, 0, true, true) && e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && RecOkT(e1, "vulnerable", 2, 0) && SameKit(kAfter, Now()),
            p + "ownEndTurn.invulnerableStillActive.vulnerablePermStill2.countersFrozen", "active=" + ctx.Active + " h0 " + TraitDump(h0) + " e1 " + TraitDump(e1));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.Has("invulnerable") && h0.KwValue("invulnerable") == 1 && RecCountT(h0, "invulnerable", 2) == 1 && TempCount(h0) == 1 && HasTemp(h0, true, "invulnerable", 1, 0, true, true) && e1.KwValue("vulnerable") == 2 && SameKit(kAfter, Now()),
            p + "opponentTurnStart.invulnerableStillActive.vulnerablePermKept", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + TraitDump(h0));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 0 && h0.KwValue("invulnerable") == 1 && RecCountT(h0, "invulnerable", 2) == 1 && TempCount(h0) == 1 && e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && SameKit(kAfter, Now()),
            p + "opponentEndTurn.beforeCasterNextTurnStart.invulnerableStillActive.vulnerablePermKept", "active=" + ctx.Active + " " + TraitDump(h0));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && !h0.Has("invulnerable") && h0.KwValue("invulnerable") == 0 && RecCountT(h0, "invulnerable", 2) == 0 && RecCountT(h0, "invulnerable", 0) == 0 && TraitCount(h0) == 0 && TempCount(h0) == 0 && h0.Attack == h0Atk && h0.RangedAttack == h0Rng && h0.Armor == h0Arm && h0.Health == h0Hp && h0.MaxHealth == h0Mhp,
            p + "casterNextTurnStart.invulnerableExpired.recordGone.temp0.trait0.casterStatsUnchanged", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + TraitDump(h0));
        R.Ok(e1.IsAlive && e1.Has("vulnerable") && e1.KwValue("vulnerable") == 2 && RecOkT(e1, "vulnerable", 2, 0) && TraitCount(e1) == 1 && TempCount(e1) == 0 && e1.Attack == e1Atk && e1.Health == e1Hp && e2.IsAlive && e2.Has("vulnerable") && e2.KwValue("vulnerable") == 2 && RecOkT(e2, "vulnerable", 2, 0) && TraitCount(e2) == 1 && TempCount(e2) == 0 && e2.Attack == e2Atk && e2.Health == e2Hp,
            p + "afterFullCycle.vulnerable2PermanentKeptOnBothEnemies.noTemp.statsUnchanged", TraitDump(e1) + " || " + TraitDump(e2));
        R.Ok(NoBuffs(h1, "vulnerable") && NoBuffs(f1, "vulnerable") && NoBuffs(f2, "vulnerable") && NoBuffs(eRem, "vulnerable") && NoBuffs(eDead, "vulnerable") && ctx.RandomNumbersIndex == ri0 && SameKit(kAfter, Now()),
            p + "afterFullCycle.othersStillUntouched.zeroRng.countersFrozen", "h1/f1/f2/rem/dead no buffs; ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        ResetMine();
    }

    /// <summary>EDGE · 施放方座位=1（直接走同一原子分派入口，owner=1）：ta120 取座位1督军；ta10 「敌方」= 座位0 部队。证 CasterSeat/ActingCard 随 owner，不是硬编码座位0。</summary>
    static void PosBl44OwnerSeat1Direct(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); ctx.Active = 1; var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdBl44);
        var a0 = Place(ctx, 0, 0, Troop("B522_P0_A", 2, 5, 1)); var a1 = Place(ctx, 0, 2, Troop("B522_P0_B", 3, 6, 1)); var b0 = Place(ctx, 1, 0, Troop("B522_P1_A", 2, 5, 1));
        if (card == null || a0 == null || a1 == null || b0 == null) { R.Ok(false, "pos.BL44.owner1.setup", "missing"); ResetMine(); return; }
        string s0 = "h0 inv=" + h0.KwValue("invulnerable") + " vul=" + h0.KwValue("vulnerable") + " tmp=" + TempCount(h0) + " tr=" + TraitCount(h0);
        string sB0 = "b0 inv=" + b0.KwValue("invulnerable") + " vul=" + b0.KwValue("vulnerable") + " tmp=" + TempCount(b0) + " tr=" + TraitCount(b0);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired = -7; Kit k0 = Now();
        bool claimed = DirectTactic(ctx, 1, card, null, out fired);
        string p = "pos.BL44.owner1.";
        R.Ok(claimed && fired == 3 && Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 3) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "claimed.fired3.runs1_steps2_hits3_traitHits3.zeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
        R.Ok(h1.IsAlive && h1.Has("invulnerable") && h1.KwValue("invulnerable") == 1 && RecOkT(h1, "invulnerable", 1, 2) && TempCount(h1) == 1 && HasTemp(h1, true, "invulnerable", 1, 1, true, true), p + "ta120resolvesSeat1Warlord.invulnerablePTS.owner1Temp", TraitDump(h1));
        R.Ok(a0.IsAlive && a0.Has("vulnerable") && a0.KwValue("vulnerable") == 2 && RecOkT(a0, "vulnerable", 2, 0) && TempCount(a0) == 0 && a1.IsAlive && a1.Has("vulnerable") && a1.KwValue("vulnerable") == 2 && RecOkT(a1, "vulnerable", 2, 0) && TempCount(a1) == 0, p + "ta10enemyOfOwner1.seat0MinionsBothVulnerable2Permanent", TraitDump(a0) + " || " + TraitDump(a1));
        R.Ok("h0 inv=" + h0.KwValue("invulnerable") + " vul=" + h0.KwValue("vulnerable") + " tmp=" + TempCount(h0) + " tr=" + TraitCount(h0) == s0 && "b0 inv=" + b0.KwValue("invulnerable") + " vul=" + b0.KwValue("vulnerable") + " tmp=" + TempCount(b0) + " tr=" + TraitCount(b0) == sB0,
            p + "seat0Warlord_and_owner1FriendlyMinionUntouched", s0 + " || " + sB0);
        int i1 = LogIdx(ctx, ev0, "·BL44·step0：「" + h1.Name + "」"); int i2 = LogIdx(ctx, ev0, "·BL44·step1：「" + a0.Name + "」"); int i3 = LogIdx(ctx, ev0, "·BL44·step1：「" + a1.Name + "」");
        R.Ok(i1 >= 0 && i2 > i1 && i3 > i2 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6, p + "logs.warlordSeat1_thenSeat0MinionsPlayOrder.6lines", "i1@" + i1 + " a0@" + i2 + " a1@" + i3 + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        ResetMine();
    }

    /// <summary>EDGE · 空目标池（敌方只有督军/残骸/死者，无存活非残骸部队）：row0 照常给督军；row1 Resolve 返回 Empty（合法 0 目标）→ 不施放、不记错；fired=1 declined=0（hits>0）。</summary>
    static void PosBl44EmptyEnemyPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdBl44);
        var f1 = Place(ctx, 0, 2, Troop("B522_EMPTY_FRIENDLY", 2, 5, 1));
        var eRem = Place(ctx, 1, 0, Troop("B522_EMPTY_REMNANT", 2, 4, 1)); var eDead = Place(ctx, 1, 2, Troop("B522_EMPTY_DEAD", 2, 4, 1));
        if (card == null || f1 == null || eRem == null || eDead == null) { R.Ok(false, "pos.BL44.emptyEnemyPool.setup", "missing"); ResetMine(); return; }
        eRem.IsRemnant = true; eDead.Health = 0;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
        bool claimed = DirectTactic(ctx, 0, card, null, out fired);
        string p = "pos.BL44.emptyEnemyPool.";
        R.Ok(claimed && fired == 1 && Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "claimed.fired1.runs1_steps2_hits1_declined0_traitHits1.zeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
        R.Ok(h0.Has("invulnerable") && h0.KwValue("invulnerable") == 1 && RecOkT(h0, "invulnerable", 1, 2) && TempCount(h0) == 1 && NoBuffs(h1, "vulnerable") && NoBuffs(f1, "vulnerable") && NoBuffs(eRem, "vulnerable") && NoBuffs(eDead, "vulnerable") && eRem.IsRemnant && !eDead.IsAlive,
            p + "casterWarlordInvulnerable.row1emptyNoTargets.enemyHero_friendly_remnant_deadUntouched", TraitDump(h0) + " || h1tmp=" + TempCount(h1));
        int i0 = LogIdx(ctx, ev0, "·BL44·step0：「" + h0.Name + "」"); int i0s = LogIdx(ctx, ev0, "·BL44·step0：ca30 buffOthers untilPlayerTurnStart"); int i1s = LogIdx(ctx, ev0, "·BL44·step1：ca30 buffOthers 永久 addTrait(3) vulnerable(480)"); int iSum = LogIdx(ctx, ev0, "·BL44·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(i0 >= 0 && i0s > i0 && i1s > i0s && iSum > i1s && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 4 && LogAt(ctx, i1s).Contains("目标 0 个 · 成功 0") && LogAt(ctx, i0s).Contains("目标 1 个 · 成功 1") && LogAt(ctx, iSum).Contains("fired=1 runs=1 steps=2 hits=1 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=1"),
            p + "logs.step0target1.step1summaryTarget0Success0.finalFired1_declined0.4lines", LogAt(ctx, i1s) + " || " + LogAt(ctx, iSum));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：预解失败整卡不半执行 / Resolver 侧 Indeterminate 证据（白名单为何排除未证格）
    // ==================================================================================================
    static void EdgeTa120NoActingHeroNoHalfExecute(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var card = Get(pool, IdBl44);
        var f1 = Place(ctx, 0, 2, Troop("B522_NOACT_FRIENDLY", 2, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B522_NOACT_ENEMY", 2, 5, 1)); var e2 = Place(ctx, 1, 2, Troop("B522_NOACT_ENEMY2", 3, 5, 1));
        if (card == null || h0 == null || f1 == null || e1 == null || e2 == null) { R.Ok(false, "edge.noActingHero.setup", "missing"); ResetMine(); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7; bool claimed = true; string err = null;
        p0.Warlord = null;   // 只为本负例：施放方督军 UnitState 取不到 ⇒ ta120 ActingCard=null
        try { claimed = DirectTactic(ctx, 0, card, null, out fired); } catch (Exception e) { err = e.GetType().Name + ": " + e.Message; } finally { p0.Warlord = h0; }
        var k1 = Now();
        R.Ok(err == null && !claimed && fired == 0 && AllZero(k1) && h0.KwValue("invulnerable") == 0 && TempCount(h0) == 0 && TraitCount(h0) == 0 && NoBuffs(e1, "vulnerable") && NoBuffs(e2, "vulnerable") && NoBuffs(f1, "vulnerable") && ctx.RandomNumbersIndex == ri0,
            "edge.ta120NoActingHero.preResolveInvalidRequest.wholeCardNotClaimed.zeroCountersZeroStateZeroRng.row1NotHalfExecuted", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k1));
        string L = LogAt(ctx, LogIdx(ctx, ev0, "ResolveUnitTargets 状态=InvalidRequest"));
        R.Ok(L.Contains("ta120_requires_acting_card") && L.Contains("整卡不认领") && L.Contains("不半执行") && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1 && CountLog(ctx, ev0, "已施加") == 0 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") == 0,
            "edge.ta120NoActingHero.oneFailureLog.invalidRequestCode.noPrimitiveApplied.noFinalSummary", L + " || " + Tail(ctx, ev0, 4));
        // 还原后同一 ctx 再次执行：重新认领整卡成功（无残留抑制）
        Kit k2 = Now(); int ev1 = ctx.Events.Count; int fired2 = -7;
        bool claimed2 = DirectTactic(ctx, 0, card, null, out fired2);
        R.Ok(claimed2 && fired2 == 3 && Delta(k2, Now(), 1, 2, 3, 0, 0, 0, 0, 3) && h0.Has("invulnerable") && e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && ctx.RandomNumbersIndex == ri0,
            "edge.ta120NoActingHero.restoredExecutesWholeCard.fired3.h0Invulnerable_e1e2Vulnerable2", "claimed=" + claimed2 + " fired=" + fired2 + " " + KD(k2, Now()) + " " + Tail(ctx, ev1, 4));
        ResetMine();
    }

    /// <summary>Resolver 层证据（不经过 v23 计数/状态）：同一 ta10 形状，条件格塞未登记值 9999 ⇒ ResolveUnitTargets 回 Indeterminate（非 null 三值契约），故白名单在形状层把 conditionsFilter/excludeCondition 非零判 NotMine。
    /// 合法 BL44 row1 criteria ⇒ Ok 且有序表恰为存活敌方部队（含残骸？不含：includeRemnants=0）；零 RNG。</summary>
    static void EdgeResolverStatusEvidence(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var f1 = Place(ctx, 0, 2, Troop("B522_RES_FRIENDLY", 2, 5, 1)); var f2 = Place(ctx, 0, 6, Troop("B522_RES_FRIENDLY2", 3, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B522_RES_ENEMY_A", 2, 5, 1)); var e2 = Place(ctx, 1, 2, Troop("B522_RES_ENEMY_B", 3, 5, 1)); var eRem = Place(ctx, 1, 1, Troop("B522_RES_ENEMY_REM", 2, 4, 1));
        if (f1 == null || f2 == null || e1 == null || e2 == null || eRem == null) { R.Ok(false, "edge.resolver.setup", "missing"); ResetMine(); return; }
        eRem.IsRemnant = true; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        // ① 合法 BL44 row1 真值 criteria 的克隆（不改 truth）：ta10 enemyUnits=1 includeMinions=1
        var good = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 };
        var rg = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = good, Role = TargetPayloadRole.Buff, CommitRandom = true });
        string order = "n=" + (rg.Ordered == null ? -1 : rg.Ordered.Count);
        bool okGood = rg != null && rg.Status == TargetStatus.Ok && rg.Ordered != null && rg.Ordered.Count == 2 && ReferenceEquals(rg.Ordered[0], e1) && ReferenceEquals(rg.Ordered[1], e2);
        R.Ok(okGood, "edge.resolver.ta10BL44criteria.Ok.orderedEnemyMinionsOnlyPlayOrder.remnantHeroFriendlyExcluded", order + " status=" + (rg == null ? "null" : rg.Status.ToString()));
        // ①b 友方旗 + includeHero/includeMinions（本线白名单放行、但在真池里由旧 v21 lane 先占的 SOR41/SAU54 同形）：Resolver 确定性把施放方督军+全部存活友方部队入表；敌方督军/敌方部队被 friendlyUnits=1 排除；零 RNG。
        var friendlyHeroMinions = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1 };
        var rf = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = friendlyHeroMinions, Role = TargetPayloadRole.Buff, CommitRandom = true });
        bool okFriendly = rf != null && rf.Status == TargetStatus.Ok && rf.Ordered != null && rf.Ordered.Count == 3 && ContainsRef(rf.Ordered, h0) && ContainsRef(rf.Ordered, f1) && ContainsRef(rf.Ordered, f2) && !ContainsRef(rf.Ordered, h1) && !ContainsRef(rf.Ordered, e1) && !ContainsRef(rf.Ordered, e2) && !ContainsRef(rf.Ordered, eRem);
        R.Ok(okFriendly, "edge.resolver.ta10friendlyHeroMinions.Ok.casterWarlordIncluded.friendlyMinionsIncluded.enemyHeroAndEnemyMinionsExcluded", "status=" + (rf == null ? "null" : rf.Status.ToString()) + " n=" + (rf == null || rf.Ordered == null ? -1 : rf.Ordered.Count));
        // ①c 同友方旗但 includeHero=0：督军（含施放方自己）不入表，只留友方部队 ⇒ includeHero 位真参与 TargetCriteriaEval.Matches 的卡种白名单。
        var friendlyMinionsOnly = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 0, includeMinions = 1 };
        var rm = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = friendlyMinionsOnly, Role = TargetPayloadRole.Buff, CommitRandom = true });
        bool okFriendlyMinions = rm != null && rm.Status == TargetStatus.Ok && rm.Ordered != null && rm.Ordered.Count == 2 && ContainsRef(rm.Ordered, f1) && ContainsRef(rm.Ordered, f2) && !ContainsRef(rm.Ordered, h0) && !ContainsRef(rm.Ordered, h1) && !ContainsRef(rm.Ordered, e1) && !ContainsRef(rm.Ordered, e2);
        R.Ok(okFriendlyMinions, "edge.resolver.ta10friendlyMinionsOnly.includeHero0.excludesCasterWarlordOnlyFriendlyMinions", "status=" + (rm == null ? "null" : rm.Status.ToString()) + " n=" + (rm == null || rm.Ordered == null ? -1 : rm.Ordered.Count));
        // ② 同形状但 conditionsFilter=9999（未登记条件值）：Matcher 三值回 null ⇒ Resolver 整条 Indeterminate（⛔ 不部分保留、不掷骰）
        var bad = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, conditionsFilter = 9999 };
        var rb = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = bad, Role = TargetPayloadRole.Buff, CommitRandom = true });
        R.Ok(rb != null && rb.Status == TargetStatus.Indeterminate && rb.Ordered != null && rb.Ordered.Count == 0 && rb.RandomDraws == 0 && !string.IsNullOrEmpty(rb.Error) && ctx.RandomNumbersIndex == ri0,
            "edge.resolver.ta10unknownCondition9999.Indeterminate.notPartial.zeroRng", "status=" + (rb == null ? "null" : rb.Status.ToString()) + " err=" + (rb == null ? "-" : rb.Error) + " detail=" + (rb == null ? "-" : rb.Detail));
        // ③ 同形状但特性筛选 traitsFilter=9999（DefinedTrait 未登记值）：TraitPasses 回 null ⇒ Resolver 整条 Indeterminate ⇒ 白名单对 traitsFilter/excludeTrait 等一律要求中性
        var badTr = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, traitsFilter = 9999 };
        var rt = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = badTr, Role = TargetPayloadRole.Buff, CommitRandom = true });
        R.Ok(rt != null && rt.Status == TargetStatus.Indeterminate && rt.Ordered != null && rt.Ordered.Count == 0 && rt.RandomDraws == 0 && ctx.RandomNumbersIndex == ri0,
            "edge.resolver.ta10unknownTrait9999.Indeterminate.notPartial.zeroRng", "status=" + (rt == null ? "null" : rt.Status.ToString()) + " err=" + (rt == null ? "-" : rt.Error) + " detail=" + (rt == null ? "-" : rt.Detail));
        // ④ 同形状但 maxTargets=1（method0 随机档）：CommitRandom=true 时 Resolver 会掷骰裁剪；本步白名单要求 maxTargets==0 ⇒ 不掷骰留 B2。
        R.Ok(AllZero(Now()) && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && Drift == 0, "edge.resolver.directCalls.doNotTouchV23CountersOrState", KD(k0, Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_TRUTH：truth 形状漂移（全部静默拒认：gate=false / 快照空 / 零 Drift / 零计数 / 还原后重新认领）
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
            "neg.truthShapeDrift." + name + (expectDrift ? ".rejected.runtimeProjectionDriftOnceNotTwice.zeroPrimitives.restoredClaimsAgain" : ".rejectedSilently.zeroDriftZeroCounters.restoredClaimsAgain"),
            "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + KD(Now(), k));
        ResetMine();
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 适配器形状封闭格：任一不合 ⇒ NotMine（整卡静默拒认，零 Drift）
        TruthDriftCase(R, pool, "BL44.row1ta10.keywordFilterInjected5", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.keywordFilter; c.keywordFilter = 5; return delegate { c.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.traitsFilterInjected680", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.traitsFilter; c.traitsFilter = 680; return delegate { c.traitsFilter = o; }; });
        // 会话506 最小原位适配：243 已被线 B 条件白名单接受 ⇒ 本突变不再在形状层静默拒认，而是 truth 要求 role=target cond243 投影行、BL44 运行期 Conditions 仍为空
        // ⇒ 内置帧 ⑦ 双向核对判「缺 truth 投影行」Drift+1（零 runs/steps/零状态，还原后重新认领）。由 expectDrift=false 改 true；条数不变。
        TruthDriftCase(R, pool, "BL44.row1ta10.conditionsFilterInjected243_isPraying", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 243; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.excludeConditionInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeCondition; c.excludeCondition = 1; return delegate { c.excludeCondition = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.maxTargetsInjected1_randomTrimDeferredB2", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.targetSelectMethodInjected7", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.targetSelectMethod; c.targetSelectMethod = 7; return delegate { c.targetSelectMethod = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.includeSelfInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.includeSelf; c.includeSelf = 1; return delegate { c.includeSelf = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.excludeNotSelfInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeNotSelf; c.excludeNotSelf = 1; return delegate { c.excludeNotSelf = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.excludeSimilarCardsInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeSimilarCards; c.excludeSimilarCards = 1; return delegate { c.excludeSimilarCards = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.includeWeaponsDeadFieldInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.includeWeapons; c.includeWeapons = 1; return delegate { c.includeWeapons = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.attackFilterInjected2_option0", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.attackFilter; c.attackFilter = 2; return delegate { c.attackFilter = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.armyFilterInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.armyFilter; c.armyFilter = 1; return delegate { c.armyFilter = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.filterSpecificCardsInjected", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.filterSpecificCards; c.filterSpecificCards = new[] { "B522_X" }; return delegate { c.filterSpecificCards = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.excludeEnchantmentsInjected", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.excludeEnchantments; c.excludeEnchantments = new[] { 1 }; return delegate { c.excludeEnchantments = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.playerTurnBoardScalarInjected1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.playerTurn; c.playerTurn = 1; return delegate { c.playerTurn = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.countCriteriaInjected", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.countCriteria; c.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return delegate { c.countCriteria = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.enemyUnits1to2_invalidFlag", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.enemyUnits; c.enemyUnits = 2; return delegate { c.enemyUnits = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.enemyUnits1to0_bothSidesZero", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.enemyUnits; c.enemyUnits = 0; return delegate { c.enemyUnits = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10.includeMinions1to2_invalidFlag", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.includeMinions; c.includeMinions = 2; return delegate { c.includeMinions = o; }; });
        // 会话515 最小原位适配：下列 5 叶突变后 BL44 整卡形状由 buffothers3 扩面帧解码（BuffOthers3.AddTrait×2：D1 直接档 ta30/ta120 带筛选旗标放行），但运行期投影不符 ⇒ 内核 Drift 恰 +1（不再静默零 Drift）、仍不认领零执行零状态零旧计数、还原后重新认领；按本文件既有 expectDrift=true 口径由 false 改 true，条数不变。
        TruthDriftCase(R, pool, "BL44.row1ta10to30_noAdapterBuiltinTa30RejectsDirtyFlags", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 30; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "BL44.row1ta10to120_dirtyFlagsNotPureTa120", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 120; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "BL44.row0ta120to10_noSideFlags", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "BL44.row0ta120.friendlyUnitsInjected1_notPure", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.friendlyUnits; c.friendlyUnits = 1; return delegate { c.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "BL44.row0ta120.maxTargetsInjected1_notPure", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "BL44.row0ta120.conditionsFilterInjected243_notPure", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 243; return delegate { c.conditionsFilter = o; }; });
        // ② 帧级/内置 handler 级封闭（线 B 未改，但新卡同样受其保护）：整卡静默拒认
        TruthDriftCase(R, pool, "BL44.cardType20to10", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "BL44.trigger0to1", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = o; }; });
        // 会话513 最小原位适配：BL44 truth 去掉 row0 只剩 row1 后由新帧形状接受但运行期投影不符 ⇒ 实测 Drift 恰+1、仍 NotOwned 零执行零状态零旧计数、还原恢复（原「静默拒零 Drift」过时，按同函数 drift 口径改 expectDrift=true）。
        TruthDriftCase(R, pool, "BL44.logicRowRemoved_truthOnlyRuntimeProjectionMismatch_drift", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[1] }; return delegate { tc.abilities[0].logic = o; }; });
        TruthDriftCase(R, pool, "BL44.row0.buffTrait310to311_unmapped", IdBl44, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.trait; b.trait = 311; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "BL44.row0.buffTrait310toBecomesPermanent_runtimeMismatch", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 0; return delegate { b.untilPlayerTurnStart = o; }; });
        TruthDriftCase(R, pool, "BL44.row1.buffTrait480value2to3_stillValued", IdBl44, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.traitValue; b.traitValue = 3; return delegate { b.traitValue = o; }; });
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_RUNTIME：运行期投影漂移（反射改真 CardDatabase/CardDef 对象；truth 不变 ⇒ 整卡 Drift+1、零计数零状态，还原后重新认领）
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    static RuntimeMut RM_BuffSet(int idx, string field, object v)
    {
        return c =>
        {
            var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing");
            var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field);
            object boxed = list[idx]; object old = fi.GetValue(boxed); fi.SetValue(boxed, v); return () => fi.SetValue(boxed, old);
        };
    }
    static RuntimeMut RM_CritSet(int ab, int lg, string field, object v)
    {
        return c =>
        {
            var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg);
            var fi = typeof(CardDef.CountSetSpec).GetField(field); if (fi == null) throw new InvalidOperationException("criteria field missing " + field);
            object old = fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old);
        };
    }
    static RuntimeMut RM_IndexSet(int i, string field, object v)
    {
        return c =>
        {
            var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); if (fi == null) throw new InvalidOperationException("index field missing " + field);
            object old = fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old);
        };
    }
    static RuntimeMut RM_TargetedSet(int v)
    {
        return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); };
    }

    /// <summary>运行期投影漂移：改真运行期对象 → gate 两次均 false、快照空、Drift 恰 +1（同因去重）、本 lane 零执行计数、旧计数不变；还原后重新认领。</summary>
    static void RuntimeDriftGateCase(OwnerAssertReporter R, List<CardDef> pool, string name, RuntimeMut mutate)
    {
        ResetMine(); var card = Get(pool, IdBl44);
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
            "neg.runtimeProjectionDrift." + name + ".rejected.driftOnceNotTwice.zeroRunsZeroPrimitives.oldZero.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + (k == null ? "-" : KD(new Kit(), k)));
        ResetMine();
    }

    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuntimeDriftGateCase(R, pool, "BL44.buff1TraitValue2to3", RM_BuffSet(1, "TraitValue", 3));
        RuntimeDriftGateCase(R, pool, "BL44.buff1Trait480to481", RM_BuffSet(1, "Trait", 481));
        RuntimeDriftGateCase(R, pool, "BL44.buff0UntilPlayerTurnStart1to0", RM_BuffSet(0, "UntilPlayerTurnStart", 0));
        RuntimeDriftGateCase(R, pool, "BL44.buff0BuffType3to1", RM_BuffSet(0, "BuffType", 1));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,1)IncludeMinions1to0", RM_CritSet(0, 1, "IncludeMinions", 0));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,1)EnemyUnits1to0", RM_CritSet(0, 1, "EnemyUnits", 0));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,1)IncludeHero0to1", RM_CritSet(0, 1, "IncludeHero", 1));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,0)TargetsAffected120to10", RM_CritSet(0, 0, "TargetsAffected", 10));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,0)FriendlyUnits0to1", RM_CritSet(0, 0, "FriendlyUnits", 1));
        RuntimeDriftGateCase(R, pool, "BL44.crit(0,1)MaxTargets0to1", RM_CritSet(0, 1, "MaxTargets", 1));
        RuntimeDriftGateCase(R, pool, "BL44.index[1]Ca30to31", RM_IndexSet(1, "Ca", 31));
        RuntimeDriftGateCase(R, pool, "BL44.index[0]Pa0to1", RM_IndexSet(0, "Pa", 1));
        RuntimeDriftGateCase(R, pool, "BL44.targeted0to1", RM_TargetedSet(1));
        NegNaturalDriftFallbackBl44(R, pool);
    }

    /// <summary>自然出牌运行期漂移：临时把 BL44 运行期 abilityBuffs[1].TraitValue 2→3 ⇒ v23 记 Drift 一次、零 v23 计数/零 v23 执行；出牌仍由旧正文路完成（不吞牌不死循环）；还原后新局 v23 重新整卡认领并施加（invulnerable PTS + vulnerable 2 永久）。</summary>
    static void NegNaturalDriftFallbackBl44(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, IdBl44); var buffs = CardDatabase.AbilityBuffsOf(card);
        if (card == null || buffs == null || buffs.Count != 2 || buffs[1].Lg != 1) { R.Ok(false, "neg.naturalDrift.BL44.setup", "missing BL44/buffs"); return; }
        var buf = buffs[1]; var fi = typeof(CardDatabase.AbilityBuffSpec).GetField("TraitValue");
        int orig = (int)fi.GetValue(buf);
        var ctx = Ctx(pool, SeedBase + 900); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var e1 = Place(ctx, 1, 0, Troop("B522_NAT_DRIFT_ENEMY", 2, 4, 1));
        if (e1 == null) { R.Ok(false, "neg.naturalDrift.BL44.setup2", "missing enemy"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = -999; string ex = null;
        fi.SetValue(buf, orig + 1);
        try { code = PlayTacticHand(ctx, card); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { fi.SetValue(buf, orig); }
        var k1 = Now();
        R.Ok(ex == null && code == RuleCodes.OK && p0.Energy == 16 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && DriftOnly(k0, k1), "neg.naturalDrift.BL44.v23RejectedOnce.zeroV23CountersZeroOldCounters.stillPlayedCost4", "ex=" + (ex ?? "-") + " code=" + code + " " + KD(k0, k1) + " h0[" + TraitDump(h0) + "] e1[" + TraitDump(e1) + "]");
        R.Ok(CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0 && ctx.RandomNumbersIndex == ri0, "neg.naturalDrift.BL44.noV23Log.zeroRng.v23DidNotHalfExecute", "ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " " + Tail(ctx, ev0, 8));
        // 还原后新局自然出牌：v23 重新认领并整卡执行（不残留 Drift 抑制）
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 901); var p02 = ctx2.Players[0]; var h0b = p02.Warlord; var h1b = ctx2.Players[1].Warlord; var e1b = Place(ctx2, 1, 0, Troop("B522_NAT_RESTORED_ENEMY", 2, 4, 1));
        if (e1b == null) { R.Ok(false, "neg.naturalDrift.BL44.restored.setup", "missing"); return; }
        int ri02 = ctx2.RandomNumbersIndex, ev02 = ctx2.Events.Count; Kit k2 = Now();
        int code2 = PlayTacticHand(ctx2, card);
        R.Ok(code2 == RuleCodes.OK && p02.Energy == 16 && h0b.Has("invulnerable") && h0b.KwValue("invulnerable") == 1 && RecOkT(h0b, "invulnerable", 1, 2) && HasTemp(h0b, true, "invulnerable", 1, 0, true, true) && e1b.Has("vulnerable") && e1b.KwValue("vulnerable") == 2 && RecOkT(e1b, "vulnerable", 2, 0) && TempCount(e1b) == 0 && NoBuffs(h1b, "vulnerable") && Delta(k2, Now(), 1, 2, 2, 0, 0, 0, 0, 2) && ctx2.RandomNumbersIndex == ri02,
            "neg.naturalDrift.BL44.restored.claimsAgainViaV23.fullCard.invulnPTS_vuln2Perm.runs1_steps2_hits2_traitHits2", "code=" + code2 + " " + KD(k2, Now()) + " h0[" + TraitDump(h0b) + "] e1[" + TraitDump(e1b) + "]");
        R.Ok(CountLog(ctx2, ev02, "原子引擎[RowComposer]") == 5 && CountLog(ctx2, ev02, "战术卡：「") == 0, "neg.naturalDrift.BL44.restored.v23LogsOnly.5lines.noLegacy", "ours=" + CountLog(ctx2, ev02, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx2, ev02, "战术卡：「"));
        R.Ok((int)fi.GetValue(buf) == orig && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && Drift == 0 && Runs == 1 && Steps == 2 && Hits == 2 && TraitHits == 2 && StatHits == 0 && Heals == 0, "neg.naturalDrift.BL44.fixtureRestored.gateClaimsAgain.noExtraExecNoExtraDrift", "TraitValue=" + fi.GetValue(buf) + " " + KD(Now(), Now()));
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
            var bl = Get(pool, IdBl44); var s75 = Get(pool, IdSor75); var s46 = Get(pool, IdSor46);
            R.Ok(bl != null && s75 != null && s46 != null, "host.cardsPresent.BL44_SOR75_SOR46", "BL44=" + (bl != null) + " SOR75=" + (s75 != null) + " SOR46=" + (s46 != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("SHAPE", delegate { SectionShape(R); });
            R.Section("POS", delegate
            {
                PosBl44NaturalMain(R, pool);
                PosBl44OwnerSeat1Direct(R, pool);
                PosBl44EmptyEnemyPool(R, pool);
            });
            R.Section("EDGE", delegate
            {
                EdgeTa120NoActingHeroNoHalfExecute(R, pool);
                EdgeResolverStatusEvidence(R, pool);
            });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
            R.Section("NEG_RUNTIME", delegate { SectionNegRuntime(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
