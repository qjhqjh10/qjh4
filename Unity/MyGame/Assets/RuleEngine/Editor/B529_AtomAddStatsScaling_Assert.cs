// B529_AtomAddStatsScaling_Assert.cs — 会话508 · v23–v24 通用原子组合器 ca30 bt1 AddStats「原版倍率」数值语义（只做基础框架正确性，不落新卡）
//
// 被测 = StructuredAbility_AtomComposer_BuiltinAtoms.cs（AtomBuiltinRowPreambleCore / AtomAddStatsHandler.TryDecodeRow / ExecuteRow）
//        + StructuredAbility_AtomComposer_AddStatsScaling.cs（AtomAddStatsEffectiveMultiplier / AtomAddStatsScaleValue / AtomAddStatsScaledTimedRow + ForTest 诊断口）。
// 原版依据（Ghidra d:/2/tools/decomp_full/；clean 旁证 d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs）：
//   · AbilityLogic__PlayAbility.c:185-237 / clean AbilityLogic.cs:211-320：local_178(num23) 基准 = multiplier(+0x30) 条件 GetTargets 的命中数（targetsAffected==any ⇒ 1；ta210/220+traitsFilter ⇒ trait 值求和；
//     否则 list12.Count），然后 `if (0 < furtherMultiplier(+0x38)) local_178 = local_178 * furtherMultiplier`。⛔ 不是实际收件人 possibleTargets(+0x78) 的个数。
//   · AbilityLogic__PlayAbility.c:1182-1236 / clean AbilityLogic.cs:800-835：ca30/31 逐 actual target：GetNewInstanceOfThisEffect → AdjustCardEffect(…, local_178, …) → AddEffect。
//     倍率在循环前已定、每个目标同一倍率；永久/限时同口径；死/残骸/实际命中数不反向影响倍率。
//   · AbilityLogic__AdjustCardEffect.c:10-50：bt1 属可调集合；melee/range/health/armour/cost 五处同一 NewBuffStat 调用并写回。
//   · AbilityLogic__NewBuffStat.c:60-68：param_6=multiplier；vo==0 固定值 ⇒ `param_4 = param_4 * param_6`（32 位整数乘法，unchecked 低 32 位回绕，无取整）。
// 本 composer 封闭形：multiplier 仍必须严格中性/any ⇒ 基准恒 1 ⇒ 有效倍率 = furtherMultiplier>0 ? furtherMultiplier : 1；每目标每属性实加 = truth rawChange × 有效倍率。
// 夹具：A) 纯函数读数（fm/整数回绕）；B) 合成显式目标表直调同一 AtomAddStatsHandler.ExecuteRow（经产品 ForTest 诊断口，覆盖任意四属性组合/永久·EOT·PTS/多目标/死·残骸·null）；
//       C) live truth 内存原位突变（只改 furtherMultiplier 等修饰，运行期投影不变）走自然 DirectTactic 同一原子战术入口，验证认领闸 + 解码 + Dispatch + 唯一原语真实施加/到期；
//       D) 真实卡自然认领集合（只读）核对行为变化面：会话509 四线合并实测 16 卡（旧11 + ASH39/DA41/DA59 + 仅在 Destroy 与 ta110/ca60 同合入后闭合的隐藏 24fcaf45… 与 DA58），含 AddStats 的仍 4 行全 fm=0 ⇒ 实加值逐项不变；truth 仅 5 行 fm=1 整卡均不闭合。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B529_AtomAddStatsScaling_Assert
{
    const string Tag = "B529ATOMSCALE";
    const int SeedBase = 529000;
    const string IdTl43 = "TL43";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdUm54 = "UM54";
    const int ExpPerm = 0, ExpEot = 1, ExpPts = 2;   // = RuleCore.TbPerm / TbUntilEndOfTurn / TbUntilPlayerTurnStart

    // ── 计数访问器（只读 ForTest；口径同 B520/B526）────────────────────────────────────────────────────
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
    static string KD(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b); }
    /// <summary>自然 Dispatch 一次/多次执行的完整计数增量：v23 九计数逐项 == 期望，旧 _atomKit / v21 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    /// <summary>直接 handler 执行（不经 Dispatch）：只允许真实 _atomRowComposerStatHits 增 stat，其余 v23 计数与旧计数一律不动。</summary>
    static bool StatOnly(Kit b, Kit a, int stat)
    {
        return a.StatHits - b.StatHits == stat && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B520/B526 口径：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B529_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B529_HERO0") }, new List<CardDef> { Hero("B529_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append("/t").Append(b.TargetOwner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.Permanent ? "/perm" : "").Append(b.TraitRec != null ? "/rec" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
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
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 8) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }

    /// <summary>合成直调：同一 AtomAddStatsHandler.ExecuteRow，给 truth raw 四属性 + 时限 + fm + 显式目标表。返回本步 statHits。</summary>
    static int Synth(BattleContext ctx, UnitState[] targets, int m, int r, int a, int h, int expiry, int fm, out int eff)
    {
        return RuleCore.StructuredAtomRowComposerAddStatsSyntheticForTest(ctx, 0, targets, m, r, a, h, expiry, fm, out eff);
    }

    // ==================================================================================================
    //  DATA：真实卡自然认领集合（行为变化面）/ truth fm 分布 / 旧 owner 不抢
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 全池只读门：会话509 四线合并实测 16 卡 = 旧11（含 SOR46）+ ASH39[AddTrait/LineA.Stun]、DA41[Heal/LineA.BuffMana]、DA59[LineA.BuffMana×2]
        //    + 隐藏 24fcaf45…(Must Know)[LineA.Destroy/LineA.Stun]、DA58(Fury of the Unforgiven)[LineA.Destroy/LineA.BuffMana×2]；后两张只在 Destroy 与 ta110/ca60 同合入后才整卡闭合（单合入 Destroy 时未新增）。
        //    本 lane 的 fm 放行只作用于本就闭合的 bt1 行，不新增任何整卡；含 AddStats 的仍只有 TL43/TL45/UM42/UM54 四行（见 ②）。
        var laneIds = new List<string>(); var kindInfo = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            laneIds.Add(c.Id);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            kindInfo.Add(c.Id + "[" + ks + "]");
        }
        laneIds.Sort(StringComparer.Ordinal); kindInfo.Sort(StringComparer.Ordinal);
        // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；含 AddStats 的行 4→6（+SOR60#0/#1，见 ②）。仍精确硬钉。
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…[LineA.SummonFixed]、+SAU46[SummonFixed×2/VfxOnly]、+e59ac9e4…[SummonFixed×2]）；新 3 卡无 AddStats 步骤 ⇒ ② 的 6 行逐格不变。仍精确硬钉。
        // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡（见 B520 注释）；V23 内置 AddStats 行仍 6 条（新线 kinds 为 BuffOthers2.AddStats/TacticDamageBulk.Damage 等，不计入内置 AddStats）⇒ ②逐格不变。仍精确硬钉。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，kinds 详见下方 kinds 实测串；8901e35c… 多 ability 让路旧路不在集内）；原 50 卡逐字不变 ⇒ ② 内置 AddStats 行仍 6 条（新线 kinds 为 TacticDamageBulk.Damage/TacticCostChange.BuffEffectCost/LineA.Recall/Destroy/RemoveTrait/DrawExpanded，不含内置 AddStats）逐格不变。仍精确硬钉。
        // 会话517 Wave2 最小原位适配（三试点合并实测）：认领仍 76 卡；kinds 仅 6 卡换主——ASH53/SOR58/dcbd2852…/c4ff2790… [LineA.DrawExpanded]→[Draw]（P-DRAW）；GSC59 [TacticDamageNext.HandScaledDamage]→[Damage]、GOF30 [TacticDamageBulk.Damage/TacticDamageNext.StunDormant]→[Damage/Stun]（P-DMG）；② 内置 AddStats 行仍 6 条不受影响。
        string[] claim = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
        string[] kinds = { "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]", "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]", "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]", "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]", "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[Draw]", "BL44[AddTrait/AddTrait]", "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]", "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[Damage/Stun]", "GOF32[TacticDamageBulk.Damage]", "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]", "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[Damage]", "SAU41[LineA.Reanimate]", "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]", "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[Draw]", "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]", "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]", "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]", "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]", "c4ff279078605aa42942c8dd16b77147[Draw]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]", "dcbd28525888ce54aaa93a47ba4de1e6[Draw]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]", "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]" };
        R.Ok(laneIds.Count == claim.Length && string.Join(",", laneIds.ToArray()) == string.Join(",", claim), "data.naturalClaimSet.exact58InS515MergeWorld", "n=" + laneIds.Count + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(kindInfo.Count == kinds.Length && string.Join(" ", kindInfo.ToArray()) == string.Join(" ", kinds), "data.naturalClaimKinds.exact58OrderAndAtomsInS515MergeWorld", string.Join(" ", kindInfo.ToArray()));

        // ② 行为变化面：全池被认领卡里含 AddStats 步骤的行逐行读数（快照载荷列 = truth 原始增量，不是缩放后的值；fm 单列在 truth logic）
        var addRows = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null || !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c); var tc = CardAbilitiesTruth.Find(c.Id);
            if (sn == null || sn.Length != 1 || sn[0].StepKinds == null || tc == null || tc.abilities == null || tc.abilities.Length == 0) continue;
            var x = sn[0];
            for (int k = 0; k < x.StepKinds.Length; k++)
            {
                if (x.StepKinds[k] != "AddStats") continue;
                int fm = tc.abilities[0].logic[k].furtherMultiplier;
                addRows.Add(c.Id + "#" + k + ":raw" + x.StepMelee[k] + "/" + x.StepRanged[k] + "/" + x.StepArmour[k] + "/" + x.StepHealth[k] + " exp" + x.StepExpiry[k] + " fm" + fm);
            }
        }
        addRows.Sort(StringComparer.Ordinal);
        // 会话511 最小原位适配（Wave4 合并世界实测）：SOR60（圣火）整卡自然认领后新增两条 ca30 bt1 AddStats 行（row0 melee raw2 限时 EOT、row1 melee raw1 限时 EOT，均 fm=0）⇒ 含 AddStats 行 4→6；
        // 原四行逐格不变、六行全 fm=0 ⇒ 有效倍率仍恒 1、实加=raw，行为值不变。仍精确硬钉，条数不变。
        string[] expAdd = { "SOR60#0:raw2/0/0/0 exp1 fm0", "SOR60#1:raw1/0/0/0 exp1 fm0", "TL43#1:raw2/0/0/0 exp1 fm0", "TL45#1:raw0/3/0/0 exp1 fm0", "UM42#1:raw1/1/0/0 exp0 fm0", "UM54#0:raw0/0/1/0 exp0 fm0" };
        R.Ok(addRows.Count == expAdd.Length && string.Join(" | ", addRows.ToArray()) == string.Join(" | ", expAdd),
            "data.naturalAddStatsRows.exact6.allFm0.effectiveMultiplier1.rawEqualsAppliedSoNoExistingGreenRowValueChanges", string.Join(" | ", addRows.ToArray()));
        bool everyFm0RawIdentical = true;
        for (int k = 0; k < expAdd.Length; k++)
        {
            string[] rawPart = expAdd[k].Split(new[] { "raw" }, StringSplitOptions.None)[1].Split(' ')[0].Split('/');
            for (int j = 0; j < rawPart.Length; j++) { int raw = int.Parse(rawPart[j]); if (RuleCore.StructuredAtomAddStatsScaledValueForTest(raw, 0) != raw || RuleCore.StructuredAtomAddStatsScaledValueForTest(raw, 1) != raw) everyFm0RawIdentical = false; }
        }
        R.Ok(everyFm0RawIdentical, "data.naturalAddStatsRows.fm0AndFm1Identity.rawAppliedWithoutChange", "checked raw of SOR60/TL43/TL45/UM42/UM54");
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScanReadOnly.noCountersNoDrift", KD(Now(), Now()));

        // ③ truth 真实 fm=1 的 bt1 行：会话513 起 GOF35 Ork Encampment 已由 buffothers2 扩面帧正当整卡认领（kinds=BuffOthers2.AddTrait/BuffOthers2.AddStats，fm=1 活性语义由 B558 正例钉住），从本负向名单移出；
        //    其余 4 张（Alpha Warrior pa=10；GOF45 单行；GOF74 row1 multiplier 非中性；SOR66 是部队）仍不整卡闭合。
        string[] fm1Ids = { "8f2da557fe484ee4bbf427c13eccd4cb", "GOF45", "GOF74", "SOR66" };
        var fm1Bad = new List<string>();
        for (int i = 0; i < fm1Ids.Length; i++)
        {
            var c = Get(pool, fm1Ids[i]); var tc = CardAbilitiesTruth.Find(fm1Ids[i]);
            bool hasFm1Bt1 = false;
            if (tc != null && tc.abilities != null) foreach (var ab in tc.abilities) { if (ab == null || ab.logic == null) continue; foreach (var lg in ab.logic) { if (lg != null && lg.furtherMultiplier == 1 && lg.buff != null && lg.buff.buffType == 1) hasFm1Bt1 = true; } }
            bool owns = c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            bool empty = Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (!(c != null && hasFm1Bt1 && !owns && empty)) fm1Bad.Add(fm1Ids[i] + "(present=" + (c != null) + " fm1bt1=" + hasFm1Bt1 + " owns=" + owns + " empty=" + empty + ")");
        }
        R.Ok(fm1Bad.Count == 0, "data.truthFm1Bt1.remainingFourCards.allStillNotWholeCardClaimed.GOF35NowClaimedByBuffOthers2", "bad=" + string.Join(",", fm1Bad.ToArray()));
        // 会话513：GOF35 已被 buffothers2 整卡认领（原「被 row0 bt3 fm1 挡住」不再成立，移至 ② 实测 50 集）；GOF74 row1 仍被非中性 multiplier 挡住，下面只读 truth 边界事实仍成立。
        var g35 = CardAbilitiesTruth.Find("GOF35"); var g74 = CardAbilitiesTruth.Find("GOF74");
        R.Ok(g35 != null && g35.abilities[0].logic[0].buff.buffType == 3 && g35.abilities[0].logic[0].furtherMultiplier == 1 && g35.abilities[0].logic[1].buff.buffType == 1 && g35.abilities[0].logic[1].furtherMultiplier == 1
            && g74 != null && g74.abilities[0].logic[1].buff.buffType == 1 && g74.abilities[0].logic[1].furtherMultiplier == 1 && g74.abilities[0].logic[1].multiplier != null && g74.abilities[0].logic[1].multiplier.targetsAffected != 0,
            "data.truthFm1Boundary.GOF35.truthFieldsRetainedNowClaimedByBuffOthers2; GOF74.row1NonNeutralMultiplierStillBlocks", "G35 r0bt=" + (g35 != null ? g35.abilities[0].logic[0].buff.buffType : -1) + " G74 multTa=" + (g74 != null && g74.abilities[0].logic[1].multiplier != null ? g74.abilities[0].logic[1].multiplier.targetsAffected : -1));

        // ④ 旧 owner 不抢：v6 BuffOnly 仍拥有 AM45；v4 BuffOthers 仍拥有 TL44；v21 HealBuff 仍拥有 SOR41
        var am45 = Get(pool, "AM45"); var tl44 = Get(pool, "TL44"); var sor41 = Get(pool, "SOR41");
        R.Ok(am45 != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am45) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(am45) && tl44 != null && RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl44) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl44) && sor41 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sor41) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor41),
            "data.oldOwners.v6AM45_v4TL44_v21SOR41.stillOwn.notComposer", "AM45=" + (am45 != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am45)) + " TL44=" + (tl44 != null && RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl44)) + " SOR41=" + (sor41 != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sor41)));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.oldOwnerProbes.noCountersNoDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  PURE：原版倍率公式读数（fm 边界 / 32 位整数乘法回绕）
    // ==================================================================================================
    static void SectionPure(OwnerAssertReporter R)
    {
        ResetMine();
        int mx = int.MaxValue;
        bool effOk = RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(0) == 1 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(1) == 1 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(2) == 2
            && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(3) == 3 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(7) == 7 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(mx) == mx
            && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(-1) == 1 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(-7) == 1 && RuleCore.StructuredAtomAddStatsEffectiveMultiplierForTest(int.MinValue) == 1;
        R.Ok(effOk, "pure.effectiveMultiplier.fm0OrNegativeTo1.fmPositiveIdentity", "0→1 1→1 2→2 3→3 7→7 max→max -1/-7/min→1");
        bool scOk = RuleCore.StructuredAtomAddStatsScaledValueForTest(1, 0) == 1 && RuleCore.StructuredAtomAddStatsScaledValueForTest(3, 0) == 3 && RuleCore.StructuredAtomAddStatsScaledValueForTest(0, 5) == 0
            && RuleCore.StructuredAtomAddStatsScaledValueForTest(1, 1) == 1 && RuleCore.StructuredAtomAddStatsScaledValueForTest(5, 1) == 5
            && RuleCore.StructuredAtomAddStatsScaledValueForTest(2, 2) == 4 && RuleCore.StructuredAtomAddStatsScaledValueForTest(3, 2) == 6 && RuleCore.StructuredAtomAddStatsScaledValueForTest(7, 2) == 14
            && RuleCore.StructuredAtomAddStatsScaledValueForTest(5, 3) == 15 && RuleCore.StructuredAtomAddStatsScaledValueForTest(7, 3) == 21 && RuleCore.StructuredAtomAddStatsScaledValueForTest(12345, 6) == 74070
            && RuleCore.StructuredAtomAddStatsScaledValueForTest(1000000, 2) == 2000000 && RuleCore.StructuredAtomAddStatsScaledValueForTest(3, -2) == 3;
        R.Ok(scOk, "pure.scale.vo0FixedRawTimesEffective.exactIntegerNoRounding.fm1Identity.fmNegIdentity", "1,0→1 3,2→6 7,3→21 12345,6→74070 1000000,2→2000000 3,-2→3");
        // 32 位 unchecked：原始码 `param_4 = param_4 * param_6`（uint）写回 int ⇒ 低 32 位回绕
        int o1 = RuleCore.StructuredAtomAddStatsScaledValueForTest(mx, 2), o2 = RuleCore.StructuredAtomAddStatsScaledValueForTest(2, mx), o3 = RuleCore.StructuredAtomAddStatsScaledValueForTest(65536, 65536), o4 = RuleCore.StructuredAtomAddStatsScaledValueForTest(mx, 3), o5 = RuleCore.StructuredAtomAddStatsScaledValueForTest(mx, 0);
        R.Ok(o1 == -2 && o2 == -2 && o3 == 0 && o4 == 2147483645 && o5 == mx, "pure.scale.int32UncheckedWrap.low32Bits.noSaturation", "max*2=" + o1 + " 2*max=" + o2 + " 65536*65536=" + o3 + " max*3=" + o4 + " max,fm0=" + o5);
        R.Ok(AllZero(Now()), "pure.noCountersNoDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  DIRECT：合成显式目标表 → 同一 AtomAddStatsHandler.ExecuteRow + 唯一原语（永久 Scb / 限时 Tsb 同口径）
    // ==================================================================================================
    static void DirectSingleFm0Baseline(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 1); var u = Place(ctx, 0, 0, Troop("B529_D1_T", 2, 5, 1));
        if (u == null) { R.Ok(false, "direct.singleFm0Perm.setup", "missing unit"); return; }
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { u }, 1, 2, 3, 4, ExpPerm, 0, out eff);
        var k = Now();
        R.Ok(eff == 1 && hits == 1 && u.Attack == 3 && u.RangedAttack == 3 && u.Armor == 3 && u.Health == 9 && u.MaxHealth == 9 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 1),
            "direct.single.fm0.perm.baseline.allFourFields.rawTimes1.onlyStatHitsPlus1", "eff=" + eff + " hits=" + hits + " " + CoreStats(u) + " tmp=" + TempDump(u) + " " + KD(k0, k));
        R.Ok(LogIdx(ctx, ev0, "addStats melee+1 ranged+2 armour+3 health+4 ⇒ 已施加") >= 0 && LogIdx(ctx, ev0, "固定值 fold=1 · 休眠残键只入闸") >= 0 && CountLog(ctx, ev0, "原版倍率 fold=") == 0,
            "direct.single.fm0.logs.legacyWordingUnchanged.noScaleNote", Tail(ctx, ev0, 3));
        ResetMine();
    }

    static void DirectMultiFm0Permanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 2);
        var a = Place(ctx, 0, 0, Troop("B529_D2_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B529_D2_B", 3, 6, 2)); var c = Place(ctx, 0, 2, Troop("B529_D2_C", 4, 7, 3));
        if (a == null || b == null || c == null) { R.Ok(false, "direct.multi3Fm0Perm.setup", "missing units"); return; }
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { a, b, c }, 1, 2, 3, 1, ExpPerm, 0, out eff);
        var k = Now();
        bool ok = eff == 1 && hits == 3 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 3)
            && a.Attack == 3 && a.RangedAttack == 3 && a.Armor == 3 && a.Health == 6 && a.MaxHealth == 6 && TempCount(a) == 0
            && b.Attack == 4 && b.RangedAttack == 4 && b.Armor == 3 && b.Health == 7 && b.MaxHealth == 7 && TempCount(b) == 0
            && c.Attack == 5 && c.RangedAttack == 5 && c.Armor == 3 && c.Health == 8 && c.MaxHealth == 8 && TempCount(c) == 0;
        R.Ok(ok, "direct.multi3.fm0.perm.eachGetsRawTimes1.NOTtimesTargetCount3", "eff=" + eff + " hits=" + hits + " A[" + CoreStats(a) + "] B[" + CoreStats(b) + "] C[" + CoreStats(c) + "] " + KD(k0, k));
        R.Ok(CountLog(ctx, ev0, "⇒ 目标 3 个 · 成功 3") == 1 && CountLog(ctx, ev0, "已施加") == 3 && CountLog(ctx, ev0, "原版倍率 fold=") == 0, "direct.multi3.fm0.logs.threeApplied.fold1NoScaleNote", Tail(ctx, ev0, 5));
        ResetMine();
    }

    static void DirectMultiFm0TimedEot(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 3);
        var a = Place(ctx, 0, 0, Troop("B529_D3_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B529_D3_B", 3, 6, 2)); var c = Place(ctx, 0, 2, Troop("B529_D3_C", 4, 7, 3));
        if (a == null || b == null || c == null) { R.Ok(false, "direct.multi3Fm0Eot.setup", "missing units"); return; }
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { a, b, c }, 1, 2, 3, 4, ExpEot, 0, out eff);
        var k = Now();
        bool tempOk = TempCount(a) == 4 && TempCount(b) == 4 && TempCount(c) == 4
            && HasTemp(a, false, "attack", 1, 0, false, false, "b529:synth") && HasTemp(a, false, "ranged", 2, 0, false, false, "b529:synth") && HasTemp(a, false, "armour", 3, 0, false, false, "b529:synth") && HasTemp(a, false, "health", 4, 0, false, false, "b529:synth")
            && HasTemp(b, false, "attack", 1, 0, false, false, "b529:synth") && HasTemp(b, false, "health", 4, 0, false, false, "b529:synth")
            && HasTemp(c, false, "armour", 3, 0, false, false, "b529:synth") && HasTemp(c, false, "ranged", 2, 0, false, false, "b529:synth");
        bool ok = eff == 1 && hits == 3 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 3) && tempOk
            && a.Attack == 3 && a.RangedAttack == 3 && a.Armor == 3 && a.Health == 9 && a.MaxHealth == 9
            && b.Attack == 4 && b.RangedAttack == 4 && b.Armor == 3 && b.Health == 10 && b.MaxHealth == 10
            && c.Attack == 5 && c.RangedAttack == 5 && c.Armor == 3 && c.Health == 11 && c.MaxHealth == 11;
        R.Ok(ok, "direct.multi3.fm0.EOT.tsb.eachGetsRawTimes1.NOTtimes3.fourTempEach.owner0.myNextFalse", "eff=" + eff + " hits=" + hits + " A[" + CoreStats(a) + " " + TempDump(a) + "] B[" + CoreStats(b) + "] C[" + CoreStats(c) + "] " + KD(k0, k));
        Kit kAfter = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && a.Attack == 2 && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && a.MaxHealth == 5 && TempCount(a) == 0
            && b.Attack == 3 && b.RangedAttack == 2 && b.Armor == 0 && b.Health == 6 && b.MaxHealth == 6 && TempCount(b) == 0
            && c.Attack == 4 && c.RangedAttack == 3 && c.Armor == 0 && c.Health == 7 && c.MaxHealth == 7 && TempCount(c) == 0 && SameKit(kAfter, Now()),
            "direct.multi3.fm0.EOT.afterOwnEndTurn.allThreeRevertToBase.temp0.countersFrozen", "active=" + ctx.Active + " A[" + CoreStats(a) + " " + TempDump(a) + "] B[" + CoreStats(b) + "] C[" + CoreStats(c) + "]");
        ResetMine();
    }

    static void DirectSingleFmPositivePermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 4); var u = Place(ctx, 0, 0, Troop("B529_D4_T", 2, 5, 1));
        if (u == null) { R.Ok(false, "direct.singleFm2Perm.setup", "missing unit"); return; }
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { u }, 1, 2, 3, 4, ExpPerm, 2, out eff);
        var k = Now();
        R.Ok(eff == 2 && hits == 1 && u.Attack == 4 && u.RangedAttack == 5 && u.Armor == 6 && u.Health == 13 && u.MaxHealth == 13 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 1),
            "direct.single.fm2.perm.allFourDistinctRaw.scaleEachBy2.onlyOneHit", "eff=" + eff + " hits=" + hits + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k));
        string L = LogAt(ctx, LogIdx(ctx, ev0, "addStats melee+")); string S = LogAt(ctx, LogIdx(ctx, ev0, "固定值 fold=2"));
        R.Ok(L.Contains("addStats melee+2 ranged+4 armour+6 health+8 ×2（原版倍率 fold=2：furtherMultiplier=2>0") && L.Contains("arm 0→6") && L.Contains("hp 5/5→13/13") && S.Contains("固定值 fold=2 ×2（原版倍率 fold=2"),
            "direct.single.fm2.logs.appliedEffectiveValuesAndScaleNote", L + " || " + S);
        Kit kAfter = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && u.Attack == 4 && u.RangedAttack == 5 && u.Armor == 6 && u.Health == 13 && u.MaxHealth == 13 && TempCount(u) == 0 && SameKit(kAfter, Now()),
            "direct.single.fm2.perm.afterOwnEndTurn.scaledValuesPermanent.noTemp.countersFrozen", CoreStats(u) + " " + TempDump(u));
        ResetMine();
    }

    static void DirectMultiFmPositivePermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 5);
        var a = Place(ctx, 0, 0, Troop("B529_D5_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B529_D5_B", 3, 6, 2)); var c = Place(ctx, 0, 2, Troop("B529_D5_C", 4, 7, 3));
        if (a == null || b == null || c == null) { R.Ok(false, "direct.multi3Fm3Perm.setup", "missing units"); return; }
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { a, b, c }, 1, 2, 3, 4, ExpPerm, 3, out eff);
        var k = Now();
        // fm=3：每目标 ×3（不是 ×目标数3 得9，也不是 3×3=9）；四属性同倍率
        bool ok = eff == 3 && hits == 3 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 3)
            && a.Attack == 5 && a.RangedAttack == 7 && a.Armor == 9 && a.Health == 17 && a.MaxHealth == 17 && TempCount(a) == 0
            && b.Attack == 6 && b.RangedAttack == 8 && b.Armor == 9 && b.Health == 18 && b.MaxHealth == 18 && TempCount(b) == 0
            && c.Attack == 7 && c.RangedAttack == 9 && c.Armor == 9 && c.Health == 19 && c.MaxHealth == 19 && TempCount(c) == 0;
        R.Ok(ok, "direct.multi3.fm3.perm.eachGetsRawTimes3.NOTtimes9.NOTcountDependent", "eff=" + eff + " hits=" + hits + " A[" + CoreStats(a) + "] B[" + CoreStats(b) + "] C[" + CoreStats(c) + "] " + KD(k0, k));
        // fm=1：与 fm=0 同样恒等（×1），多目标仍不按个数放大
        ResetMine(); var ctx2 = Ctx(pool, SeedBase + 51); var x = Place(ctx2, 0, 0, Troop("B529_D51_X", 2, 5, 1)); var y = Place(ctx2, 0, 1, Troop("B529_D51_Y", 3, 6, 2));
        if (x == null || y == null) { R.Ok(false, "direct.multi2Fm1Perm.setup", "missing units"); return; }
        Kit k20 = Now(); int eff2; int hits2 = Synth(ctx2, new[] { x, y }, 1, 2, 3, 4, ExpPerm, 1, out eff2); var k21 = Now();
        R.Ok(eff2 == 1 && hits2 == 2 && x.Attack == 3 && x.RangedAttack == 3 && x.Armor == 3 && x.Health == 9 && x.MaxHealth == 9 && TempCount(x) == 0
            && y.Attack == 4 && y.RangedAttack == 4 && y.Armor == 3 && y.Health == 10 && y.MaxHealth == 10 && TempCount(y) == 0 && StatOnly(k20, k21, 2),
            "direct.multi2.fm1.perm.identitySameAsFm0.effective1", "eff=" + eff2 + " hits=" + hits2 + " X[" + CoreStats(x) + "] Y[" + CoreStats(y) + "] " + KD(k20, k21));
        ResetMine();
    }

    static void DirectTimedPositive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 单目标 EOT fm=3：四项各 ×3；到期全撤
        ResetMine(); var ctx = Ctx(pool, SeedBase + 6); var u = Place(ctx, 0, 0, Troop("B529_D6_T", 2, 5, 1));
        if (u == null) { R.Ok(false, "direct.singleFm3Eot.setup", "missing unit"); return; }
        Kit k0 = Now(); int eff; int hits = Synth(ctx, new[] { u }, 1, 2, 3, 4, ExpEot, 3, out eff); var k = Now();
        bool tempOk = TempCount(u) == 4 && HasTemp(u, false, "attack", 3, 0, false, false, "b529:synth") && HasTemp(u, false, "ranged", 6, 0, false, false, "b529:synth") && HasTemp(u, false, "armour", 9, 0, false, false, "b529:synth") && HasTemp(u, false, "health", 12, 0, false, false, "b529:synth");
        R.Ok(eff == 3 && hits == 1 && u.Attack == 5 && u.RangedAttack == 7 && u.Armor == 9 && u.Health == 17 && u.MaxHealth == 17 && tempOk && StatOnly(k0, k, 1),
            "direct.single.fm3.EOT.tsb.allFourScaledBy3.tempValues3_6_9_12.owner0.myNextFalse", "eff=" + eff + " hits=" + hits + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k));
        Kit kAfter = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && SameKit(kAfter, Now()),
            "direct.single.fm3.EOT.afterOwnEndTurn.revertsBase.temp0", CoreStats(u) + " " + TempDump(u));

        // ② 多目标 PTS fm=2：每目标 ×2；持续到施放者下回合开始才撤
        ResetMine(); var ctx2 = Ctx(pool, SeedBase + 7);
        var a = Place(ctx2, 0, 0, Troop("B529_D7_A", 2, 5, 1)); var b = Place(ctx2, 0, 1, Troop("B529_D7_B", 3, 6, 2));
        if (a == null || b == null) { R.Ok(false, "direct.multi2Fm2Pts.setup", "missing units"); return; }
        Kit k20 = Now(); int eff2; int hits2 = Synth(ctx2, new[] { a, b }, 1, 1, 2, 1, ExpPts, 2, out eff2); var k21 = Now();
        bool t2 = TempCount(a) == 4 && TempCount(b) == 4
            && HasTemp(a, false, "attack", 2, 0, true, false, "b529:synth") && HasTemp(a, false, "ranged", 2, 0, true, false, "b529:synth") && HasTemp(a, false, "armour", 4, 0, true, false, "b529:synth") && HasTemp(a, false, "health", 2, 0, true, false, "b529:synth")
            && HasTemp(b, false, "attack", 2, 0, true, false, "b529:synth") && HasTemp(b, false, "armour", 4, 0, true, false, "b529:synth");
        R.Ok(eff2 == 2 && hits2 == 2 && a.Attack == 4 && a.RangedAttack == 3 && a.Armor == 4 && a.Health == 7 && a.MaxHealth == 7 && b.Attack == 5 && b.RangedAttack == 4 && b.Armor == 4 && b.Health == 8 && b.MaxHealth == 8 && t2 && StatOnly(k20, k21, 2),
            "direct.multi2.fm2.PTS.tsb.eachGetsRawTimes2.NOTtimes4.fourTempEach.myNextTrue", "eff=" + eff2 + " hits=" + hits2 + " A[" + CoreStats(a) + " " + TempDump(a) + "] B[" + CoreStats(b) + "] " + KD(k20, k21));
        Kit kStay = Now();
        EndAndPump(ctx2);
        R.Ok(ctx2.Active == 1 && a.Attack == 4 && a.RangedAttack == 3 && a.Armor == 4 && a.Health == 7 && a.MaxHealth == 7 && TempCount(a) == 4 && b.Attack == 5 && b.RangedAttack == 4 && b.Armor == 4 && b.Health == 8 && TempCount(b) == 4 && SameKit(kStay, Now()),
            "direct.multi2.fm2.PTS.afterOwnEndTurn.stillScaledTemp4", "active=" + ctx2.Active + " A[" + CoreStats(a) + " " + TempDump(a) + "] B[" + CoreStats(b) + "]");
        BeginAndPump(ctx2);
        R.Ok(ctx2.Active == 1 && a.Attack == 4 && a.Armor == 4 && TempCount(a) == 4 && b.Attack == 5 && b.Armor == 4 && TempCount(b) == 4 && SameKit(kStay, Now()),
            "direct.multi2.fm2.PTS.opponentTurnStart.stillScaled", "active=" + ctx2.Active + " A[" + CoreStats(a) + "] B[" + CoreStats(b) + "]");
        EndAndPump(ctx2);
        R.Ok(ctx2.Active == 0 && a.Attack == 4 && a.RangedAttack == 3 && a.Armor == 4 && a.Health == 7 && a.MaxHealth == 7 && TempCount(a) == 4 && b.Attack == 5 && b.Armor == 4 && TempCount(b) == 4 && SameKit(kStay, Now()),
            "direct.multi2.fm2.PTS.opponentEndTurn.ownNextTurnNotYetStarted.stillScaled", "active=" + ctx2.Active + " A[" + CoreStats(a) + "] B[" + CoreStats(b) + "]");
        BeginAndPump(ctx2);
        R.Ok(ctx2.Active == 0 && a.Attack == 2 && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && a.MaxHealth == 5 && TempCount(a) == 0 && b.Attack == 3 && b.RangedAttack == 2 && b.Armor == 0 && b.Health == 6 && b.MaxHealth == 6 && TempCount(b) == 0 && SameKit(kStay, Now()),
            "direct.multi2.fm2.PTS.casterNextTurnStart.bothRevertBase.temp0", "active=" + ctx2.Active + " A[" + CoreStats(a) + " " + TempDump(a) + "] B[" + CoreStats(b) + " " + TempDump(b) + "]");
        ResetMine();
    }

    static void DirectDeadRemnantNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① health raw=0：残骸按既有原语拒收；死亡/残骸/null 都不影响有效倍率，也不按目标表长度放大
        ResetMine(); var ctx = Ctx(pool, SeedBase + 8);
        var alive = Place(ctx, 0, 0, Troop("B529_D8_ALIVE", 2, 5, 1)); var dead = Place(ctx, 0, 1, Troop("B529_D8_DEAD", 3, 6, 2)); var rem = Place(ctx, 0, 2, Troop("B529_D8_REM", 4, 7, 3));
        if (alive == null || dead == null || rem == null) { R.Ok(false, "direct.deadRemnantNull.h0.setup", "missing units"); return; }
        dead.Health = 0; rem.IsRemnant = true;
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int eff;
        int hits = Synth(ctx, new[] { alive, dead, rem, null }, 1, 2, 3, 0, ExpPerm, 2, out eff); var k = Now();
        bool ok = eff == 2 && hits == 1 && ctx.RandomNumbersIndex == ri0 && StatOnly(k0, k, 1)
            && alive.Attack == 4 && alive.RangedAttack == 5 && alive.Armor == 6 && alive.Health == 5 && alive.MaxHealth == 5 && TempCount(alive) == 0
            && dead.Attack == 3 && dead.RangedAttack == 2 && dead.Armor == 0 && dead.Health == 0 && dead.MaxHealth == 6 && TempCount(dead) == 0
            && rem.Attack == 4 && rem.RangedAttack == 3 && rem.Armor == 0 && rem.Health == 7 && rem.MaxHealth == 7 && TempCount(rem) == 0;
        R.Ok(ok, "direct.deadRemnantNull.fm2.h0.aliveGetsTimes2Only.deadAndRemnantDeclinedByPrimitive.nullSkipped.hits1.eff2", "eff=" + eff + " hits=" + hits + " alive[" + CoreStats(alive) + "] dead[" + CoreStats(dead) + "] rem[" + CoreStats(rem) + "] " + KD(k0, k));
        R.Ok(LogIdx(ctx, ev0, alive.Name + "」 ca30 buffOthers 永久 addStats melee+2 ranged+4 armour+6 health+0 ×2") >= 0 && CountLog(ctx, ev0, "未施加（已死/残骸/无可变属性等）") == 2 && LogAt(ctx, LogIdx(ctx, ev0, rem.Name + "」")) != null,
            "direct.deadRemnantNull.fm2.h0.logs.aliveAppliedWithScaleNote.deadAndRemnantNotApplied", Tail(ctx, ev0, 5));

        // ② health raw>0：既有原语口径「残骸只收带 healthChange 的 addStats」⇒ 残骸命中；死亡仍拒；实际命中2 但每目标仍是 raw×fm(3)=×3，不是 ×命中数2
        ResetMine(); var ctx2 = Ctx(pool, SeedBase + 9);
        var alive2 = Place(ctx2, 0, 0, Troop("B529_D9_ALIVE", 2, 5, 1)); var dead2 = Place(ctx2, 0, 1, Troop("B529_D9_DEAD", 3, 6, 2)); var rem2 = Place(ctx2, 0, 2, Troop("B529_D9_REM", 4, 7, 3));
        if (alive2 == null || dead2 == null || rem2 == null) { R.Ok(false, "direct.deadRemnant.fm3.h4.setup", "missing units"); return; }
        dead2.Health = 0; rem2.IsRemnant = true;
        Kit k20 = Now(); int eff2; int hits2 = Synth(ctx2, new[] { alive2, dead2, rem2 }, 1, 2, 3, 4, ExpPerm, 3, out eff2); var k21 = Now();
        bool ok2 = eff2 == 3 && hits2 == 2 && StatOnly(k20, k21, 2)
            && alive2.Attack == 5 && alive2.RangedAttack == 7 && alive2.Armor == 9 && alive2.Health == 17 && alive2.MaxHealth == 17 && TempCount(alive2) == 0
            && dead2.Attack == 3 && dead2.RangedAttack == 2 && dead2.Armor == 0 && dead2.Health == 0 && dead2.MaxHealth == 6 && TempCount(dead2) == 0
            && rem2.Attack == 7 && rem2.RangedAttack == 9 && rem2.Armor == 9 && rem2.Health == 19 && rem2.MaxHealth == 19 && TempCount(rem2) == 0;
        R.Ok(ok2, "direct.deadRemnant.fm3.h4.deadDeclined.remnantAcceptedWithHealthChange.aliveAndRemnantGetTimes3.eff3NOTtimesHits2", "eff=" + eff2 + " hits=" + hits2 + " alive2[" + CoreStats(alive2) + "] dead2[" + CoreStats(dead2) + "] rem2[" + CoreStats(rem2) + "] " + KD(k20, k21));
        ResetMine();
    }

    // ==================================================================================================
    //  NATURAL：live truth 内存原位突变（只改 fm 等修饰）→ 真实 DirectTactic 公共原子入口
    // ==================================================================================================
    static void NaturalUm54Row0Fm1(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 101); var card = Get(pool, IdUm54); var tc = CardAbilitiesTruth.Find(IdUm54);
        var target = Place(ctx, 0, 2, Troop("B529_N1_T", 2, 5, 1));
        if (card == null || tc == null || target == null) { R.Ok(false, "natural.UM54.fm1.setup", "missing"); return; }
        var lg = tc.abilities[0].logic[0]; int oldFm = lg.furtherMultiplier;
        bool ownsMut = false, claimed = false, restored = false; int fired = -1, snapLen = -1, snapArmour = -1, snapTrait = -1, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        Kit k0 = new Kit();
        try
        {
            lg.furtherMultiplier = 1;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            snapLen = sn == null ? -1 : sn.Length;
            if (sn != null && sn.Length == 1) { snapArmour = sn[0].StepArmour[0]; snapTrait = sn[0].StepTraits[1]; }
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        finally { lg.furtherMultiplier = oldFm; }
        var k = Now(); var afterSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
        restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(ownsMut && snapLen == 1 && restored && afterSnap != null && afterSnap.Length == 1, "natural.UM54.r0.fm0to1.bt1Allowed.claimedAgain.restoredAfterUndo", "ownsMut=" + ownsMut + " snap=" + snapLen + " restored=" + restored);
        R.Ok(snapArmour == 1 && snapTrait == 985, "natural.UM54.r0.fm1.snapshotPayloadStillTruthRaw.armour1.trait985.notScaledStored", "arm=" + snapArmour + " trait=" + snapTrait);
        R.Ok(claimed && fired == 2 && target.Armor == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("camouflage") == 1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 2, 0, 0, 0, 1, 1),
            "natural.UM54.r0.fm1.effective1.armourPlus1Only.unchangedStatValue.runs1_steps2_hits2_stat1_trait1.oldZero", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(target) + " " + KD(k0, k));
        R.Ok(CountLog(ctx, ev0, "armour+1") >= 1 && CountLog(ctx, ev0, "固定值 fold=1") == 1 && CountLog(ctx, ev0, "原版倍率 fold=") == 0, "natural.UM54.r0.fm1.log.fold1IdentityNoScaleNote", Tail(ctx, ev0, 5));
        ResetMine();
    }

    static void NaturalTl43Row1Fm2Eot(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 102); var card = Get(pool, IdTl43); var tc = CardAbilitiesTruth.Find(IdTl43);
        var target = Place(ctx, 0, 2, Troop("B529_N2_T", 2, 4, 1));
        if (card == null || tc == null || target == null) { R.Ok(false, "natural.TL43.fm2.setup", "missing"); return; }
        target.Health = 1;   // 先吃 row0 Heal 3（1/4→4/4, actual3），再吃 row1 EOT melee+2×2=+4
        var lg = tc.abilities[0].logic[1]; int oldFm = lg.furtherMultiplier;
        bool ownsMut = false, claimed = false, restored = false; int fired = -1, snapLen = -1, snapMelee = -1, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        Kit k0 = new Kit();
        try
        {
            lg.furtherMultiplier = 2;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            snapLen = sn == null ? -1 : sn.Length;
            if (sn != null && sn.Length == 1) snapMelee = sn[0].StepMelee[1];
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        finally { lg.furtherMultiplier = oldFm; }
        var k = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(ownsMut && snapLen == 1 && snapMelee == 2 && restored, "natural.TL43.r1.fm0to2.bt1TimedAllowed.snapshotKeepsTruthRawMelee2.restored", "ownsMut=" + ownsMut + " snap=" + snapLen + " rawMelee=" + snapMelee + " restored=" + restored);
        R.Ok(claimed && fired == 2 && target.Attack == 6 && target.RangedAttack == 1 && target.Armor == 0 && target.Health == 4 && target.MaxHealth == 4 && TempCount(target) == 1 && HasTemp(target, false, "attack", 4, 0, false, false, "atomv23:TL43#") && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 2, 0, 1, 3, 1, 0),
            "natural.TL43.r1.fm2.EOT.melee2x2plus4.attack2to6.heal3actual3.tempAttack4owner0myNextFalse.runs1_steps2_hits2_heals1_actual3_stat1", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(target) + " " + TempDump(target) + " " + KD(k0, k));
        string L = LogAt(ctx, LogIdx(ctx, ev0, "atomv23:TL43#") >= 0 ? ev0 : LogIdx(ctx, ev0, "atomv23:TL43#")); string step1 = LogAt(ctx, LogIdx(ctx, ev0, "·step1：「" + target.Name + "」")); string sum1 = LogAt(ctx, LogIdx(ctx, ev0, "·step1：ca30 buffOthers"));
        R.Ok(step1.Contains("addStats melee+4 ranged+0 armour+0 health+0 ×2（原版倍率 fold=2：furtherMultiplier=2>0") && step1.Contains("atk 2→6") && step1.Contains("TempBuffs 0→1 src=atomv23:TL43#") && sum1.Contains("固定值 fold=2 ×2（原版倍率 fold=2"),
            "natural.TL43.r1.fm2.logs.effectiveMeleePlus4.scaleNote.srcTokenAtomv23", step1 + " || " + sum1);
        Kit kAfter = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Armor == 0 && target.Health == 4 && target.MaxHealth == 4 && TempCount(target) == 0 && SameKit(kAfter, Now()),
            "natural.TL43.r1.fm2.EOT.afterOwnEndTurn.attackBack2.temp0.healStays4.countersFrozen", "active=" + ctx.Active + " " + CoreStats(target) + " " + TempDump(target));
        ResetMine();
    }

    static void NaturalUm42Row1Fm2Permanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 103); var card = Get(pool, IdUm42); var tc = CardAbilitiesTruth.Find(IdUm42);
        var target = Place(ctx, 0, 2, Troop("B529_N3_T", 2, 5, 1));
        if (card == null || tc == null || target == null) { R.Ok(false, "natural.UM42.fm2.setup", "missing"); return; }
        var lg = tc.abilities[0].logic[1]; int oldFm = lg.furtherMultiplier;
        bool ownsMut = false, claimed = false, restored = false; int fired = -1, snapLen = -1, snapMelee = -1, snapRanged = -1, ri0 = ctx.RandomNumbersIndex;
        Kit k0 = new Kit();
        try
        {
            lg.furtherMultiplier = 2;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            snapLen = sn == null ? -1 : sn.Length;
            if (sn != null && sn.Length == 1) { snapMelee = sn[0].StepMelee[1]; snapRanged = sn[0].StepRanged[1]; }
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        finally { lg.furtherMultiplier = oldFm; }
        var k = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(ownsMut && snapLen == 1 && snapMelee == 1 && snapRanged == 1 && restored, "natural.UM42.r1.fm0to2.permAllowed.snapshotKeepsTruthRawMelee1Ranged1.restored", "ownsMut=" + ownsMut + " raw=" + snapMelee + "/" + snapRanged + " restored=" + restored);
        R.Ok(claimed && fired == 2 && target.Attack == 4 && target.RangedAttack == 3 && target.Armor == 0 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("flank") == 1 && TraitCount(target) == 1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 2, 0, 0, 0, 1, 1),
            "natural.UM42.r1.fm2.perm.melee1ranged1x2plus2each.attack2to4.ranged1to3.flankPerm.noTemp.runs1_steps2_hits2_stat1_trait1", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(target) + " " + TempDump(target) + " " + KD(k0, k));
        Kit kAfter = Now();
        EndAndPump(ctx);
        bool p1 = ctx.Active == 1 && target.Attack == 4 && target.RangedAttack == 3 && target.Armor == 0 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("flank") == 1 && SameKit(kAfter, Now());
        BeginAndPump(ctx);
        bool p2 = ctx.Active == 1 && target.Attack == 4 && target.RangedAttack == 3 && TempCount(target) == 0 && SameKit(kAfter, Now());
        EndAndPump(ctx);
        bool p3 = ctx.Active == 0 && target.Attack == 4 && target.RangedAttack == 3 && TempCount(target) == 0 && SameKit(kAfter, Now());
        BeginAndPump(ctx);
        bool p4 = ctx.Active == 0 && target.Attack == 4 && target.RangedAttack == 3 && target.Armor == 0 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("flank") == 1 && TraitCount(target) == 1 && SameKit(kAfter, Now());
        R.Ok(p1 && p2 && p3 && p4, "natural.UM42.r1.fm2.perm.fullTurnCycle.scaledStatsAndFlankPersist.noTemp.countersFrozen", "p=" + p1 + "/" + p2 + "/" + p3 + "/" + p4 + " active=" + ctx.Active + " " + CoreStats(target) + " " + TempDump(target));
        ResetMine();
    }

    static void NaturalUm54Row0Fm3Permanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); var ctx = Ctx(pool, SeedBase + 104); var card = Get(pool, IdUm54); var tc = CardAbilitiesTruth.Find(IdUm54);
        var target = Place(ctx, 0, 2, Troop("B529_N4_T", 2, 5, 1));
        if (card == null || tc == null || target == null) { R.Ok(false, "natural.UM54.fm3.setup", "missing"); return; }
        var lg = tc.abilities[0].logic[0]; int oldFm = lg.furtherMultiplier;
        bool ownsMut = false, claimed = false, restored = false; int fired = -1, snapArmour = -1, ri0 = ctx.RandomNumbersIndex;
        Kit k0 = new Kit();
        try
        {
            lg.furtherMultiplier = 3;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            if (sn != null && sn.Length == 1) snapArmour = sn[0].StepArmour[0];
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        finally { lg.furtherMultiplier = oldFm; }
        var k = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(ownsMut && snapArmour == 1 && restored, "natural.UM54.r0.fm3.bt1PermAllowed.snapshotKeepsTruthRawArmour1.restored", "ownsMut=" + ownsMut + " rawArmour=" + snapArmour + " restored=" + restored);
        R.Ok(claimed && fired == 2 && target.Armor == 3 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("camouflage") == 1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 2, 0, 0, 0, 1, 1),
            "natural.UM54.r0.fm3.perm.armour1x3plus3.arm0to3.camouflagePermTemp0.runs1_steps2_hits2_stat1_trait1", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(target) + " " + TempDump(target) + " " + KD(k0, k));
        Kit kAfter = Now();
        EndAndPump(ctx);
        bool p1 = ctx.Active == 1 && target.Armor == 3 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && SameKit(kAfter, Now());
        BeginAndPump(ctx);
        bool p2 = ctx.Active == 1 && target.Armor == 3 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && SameKit(kAfter, Now());
        EndAndPump(ctx);
        bool p3 = ctx.Active == 0 && target.Armor == 3 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && SameKit(kAfter, Now());
        BeginAndPump(ctx);
        bool p4 = ctx.Active == 0 && target.Armor == 3 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && SameKit(kAfter, Now());
        R.Ok(p1 && p2 && p3 && p4,
            "natural.UM54.r0.fm3.perm.fullTurnCycle.stillArmour3Camouflage.noTemp.countersFrozen", "p=" + p1 + "/" + p2 + "/" + p3 + "/" + p4 + " active=" + ctx.Active + " " + CoreStats(target));
        ResetMine();
    }

    static void NaturalNoChosenFm3(OwnerAssertReporter R, List<CardDef> pool)
    {
        // fm>0 不凭空造目标：UM54 row0 fm=3 但 chosen=null ⇒ ta30 Empty；两行仍按序执行 0 目标；runs1 steps2 hits0 declined1 statHits0；零状态
        ResetMine(); var ctx = Ctx(pool, SeedBase + 105); var card = Get(pool, IdUm54); var tc = CardAbilitiesTruth.Find(IdUm54);
        var bystander = Place(ctx, 0, 2, Troop("B529_N5_BYSTANDER", 2, 5, 1));
        if (card == null || tc == null || bystander == null) { R.Ok(false, "natural.UM54.fm3.noChosen.setup", "missing"); return; }
        var lg = tc.abilities[0].logic[0]; int oldFm = lg.furtherMultiplier; bool ownsMut = false, claimed = false; int fired = -1; Kit k0 = new Kit(); int ri0 = ctx.RandomNumbersIndex; string st0 = CoreStats(bystander);
        try
        {
            lg.furtherMultiplier = 3;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, null, out fired);
        }
        finally { lg.furtherMultiplier = oldFm; }
        var k = Now();
        R.Ok(ownsMut && claimed && fired == 0 && bystander.Armor == 0 && CoreStats(bystander) == st0 && TempCount(bystander) == 0 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 0, 1, 0, 0, 0, 0),
            "natural.UM54.r0.fm3.noChosen.claimed.fired0.declined1.bystanderUntouched.noTargetConjured", "ownsMut=" + ownsMut + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k));
        ResetMine();
    }

    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void GateRejectCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        string err = null; bool rejected = false, restored = false; int snapLen = -1; Action undo = null;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            rejected = !owns && snapLen == 0;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now();
        R.Ok(err == null && before && rejected && restored && AllZero(k), "gate.reject." + name + ".silentRejectZeroDriftZeroCounters.restored", "err=" + (err ?? "-") + " before=" + before + " rejected=" + rejected + " snap=" + snapLen + " restored=" + restored + " " + KD(k, k));
        ResetMine();
    }

    static void SectionNaturalGateNegatives(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 只放宽 ca30 bt1 的 furtherMultiplier；Heal、bt3、playersAffected、chance、checkIfCasterInPlay、非中性 multiplier 仍全部拒认
        GateRejectCase(R, pool, "TL43.r0.ca20Heal.fm1_stillRejected", IdTl43, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; int o = lg.furtherMultiplier; lg.furtherMultiplier = 1; return delegate { lg.furtherMultiplier = o; }; });
        GateRejectCase(R, pool, "UM54.r1.ca30bt3AddTrait.fm2_stillRejected", IdUm54, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; int o = lg.furtherMultiplier; lg.furtherMultiplier = 2; return delegate { lg.furtherMultiplier = o; }; });
        GateRejectCase(R, pool, "TL43.r1.bt1.fm2plusPlayersAffected10_rejected", IdTl43, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; int o = lg.furtherMultiplier, op = lg.playersAffected; lg.furtherMultiplier = 2; lg.playersAffected = 10; return delegate { lg.furtherMultiplier = o; lg.playersAffected = op; }; });
        GateRejectCase(R, pool, "TL43.r1.bt1.fm2plusChance50_rejected", IdTl43, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; int o = lg.furtherMultiplier, oc = lg.chanceOfHappening; lg.furtherMultiplier = 2; lg.chanceOfHappening = 50; return delegate { lg.furtherMultiplier = o; lg.chanceOfHappening = oc; }; });
        GateRejectCase(R, pool, "TL43.r1.bt1.fm2plusCheckIfCasterInPlay1_rejected", IdTl43, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; int o = lg.furtherMultiplier, oc = lg.checkIfCasterInPlay; lg.furtherMultiplier = 2; lg.checkIfCasterInPlay = 1; return delegate { lg.furtherMultiplier = o; lg.checkIfCasterInPlay = oc; }; });
        GateRejectCase(R, pool, "TL43.r1.bt1.fm2plusNonNeutralMultiplier_rejected", IdTl43, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; int o = lg.furtherMultiplier; var om = lg.multiplier; lg.furtherMultiplier = 2; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; return delegate { lg.furtherMultiplier = o; lg.multiplier = om; }; });
        GateRejectCase(R, pool, "UM54.r0.bt1.fm2plusDormantHealRange1to3_rejected", IdUm54, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; int o = lg.furtherMultiplier; var oh = lg.heal; lg.furtherMultiplier = 2; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; return delegate { lg.furtherMultiplier = o; lg.heal = oh; }; });
    }

    // ==================================================================================================
    //  Run
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("PURE", delegate { SectionPure(R); });
            R.Section("DIRECT", delegate
            {
                DirectSingleFm0Baseline(R, pool);
                DirectMultiFm0Permanent(R, pool);
                DirectMultiFm0TimedEot(R, pool);
                DirectSingleFmPositivePermanent(R, pool);
                DirectMultiFmPositivePermanent(R, pool);
                DirectTimedPositive(R, pool);
                DirectDeadRemnantNull(R, pool);
            });
            R.Section("NATURAL", delegate
            {
                NaturalUm54Row0Fm1(R, pool);
                NaturalTl43Row1Fm2Eot(R, pool);
                NaturalUm42Row1Fm2Permanent(R, pool);
                NaturalUm54Row0Fm3Permanent(R, pool);
                NaturalNoChosenFm3(R, pool);
            });
            R.Section("GATE_NEG", delegate { SectionNaturalGateNegatives(R, pool); });
            ResetMine();
            R.Ok(AllZero(Now()), "final.afterReset.noResidualCountersNoDrift", KD(Now(), Now()));
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        R.Finish();
    }
}
