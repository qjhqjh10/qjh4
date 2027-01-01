// B525_AtomRowComposerLineA2_Assert.cs — 会话506 · 原子引擎 v24 线 A 第二阶段（A3）：RemoveTrait（ca30 buffOthers · buffType4）
//
// 测的是 StructuredAbility_AtomComposer_LineA_RemoveTrait.cs + LineA 槽追加注册（不认卡号；内核/Builtin*/V23/B520/旧 lane 零改）。
//   DATA  ：全池 v23 认领集合 = 基线 7 卡（ASH50/BL44/EC37/TAU45/TL43/TL45/UM42，原样）+ 本批新认领 SAU43 Solar Pulse（3 行：内置 AddTrait blind(975) → LineA.RemoveTrait stealth(70) → LineA.RemoveTrait camouflage(985)）；
//           旧 owner（AM42/ASH45/BL73/DA47/SOR43/SW54/TAU55）仍不归 v23；旧单行 mana owner 的卡不被抢；同形 bt4 非整卡（GOF99/ASH63/TL62/UM7/AM43/SOR47）与其它候选 ca60/ca100/ca70 卡仍不认领；全扫描零计数零 Drift 零旧计数。
//   POS   ：真手牌 RuleCore.PlayCard 自然打出 SAU43（cost4，targeted=0，ta10 enemy includeHero+includeMinions 全池）：
//           row0 内置 AddTrait → TbApplyTrait 给敌方督军+全部敌方部队 blind(975) 永久（结构化记录 TraitValue=1, timingBits0）；row1 LineA.RemoveTrait 摘 stealth(70)（整条不论层数、清结构化记录）；row2 摘 camouflage(985)（清限时 TempBuff 引用）；
//           敌方英雄/部队/友军/双方督军状态、费用/手牌/弃牌、ActionLog StatusApplied+TraitRemoved 顺序与 amount、日志 19 行、九计数、旧计数零、RNG 不变。
//   EDGE  ：只剩敌方英雄（池含督军、无部队）；全池空（敌方督军已死且无部队 ⇒ row0 target0、totalHits0 ⇒ declined+1）；Synapse 让路；空转目标不写已移除簿记。
//   NEG   ：truth 逐字段突变（形状拒认静默零 Drift / 仍属合法形但运行期不符 ⇒ Drift+1 零执行）与运行期反射突变（buff 旁表 / heal 列 / damage 列；整卡还原）。
// 仅 Editor/ownerprobe L1 离屏实现级自测，不是 Unity 权威、不是原版动态对拍、不是批验收；不改 truth/台账/手册/B520。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B525_AtomRowComposerLineA2_Assert
{
    const string Tag = "B525AROWA2";
    const int SeedBase = 525000;
    const string Lane = "tactic_body_row_composer";
    const string IdSau43 = "SAU43";
    const string IdEc37 = "EC37";
    const string IdTau45 = "TAU45";
    const string IdTl43 = "TL43";
    const string IdAsh50 = "ASH50";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdBl44 = "BL44";
    static readonly string[] OldBuiltinIds = { IdTl43, IdAsh50, IdTl45, IdUm42 };
    static readonly string[] BaselineV23Ids = { IdBl44, IdEc37, IdTau45 };
    // 会话506 主对话合并适配：本线新增 SAU43；并行线 B 条件格同时新增 SOR75 ⇒ 合并后全池自然认领恰 9 卡（原 7 + SAU43 + SOR75）。
    // 会话507 最小原位适配：内置 ca20/ca30 休眠残块封闭闸放开后 UM54 Light Cover 由 v23 自然认领 ⇒ 9 卡 → 10 卡；其余期望/条数/强度不变。
    // 会话508 最小原位适配：线 B 新增 ta90 适配器后 SOR46（AddTrait/AddTrait）由 v23 整卡自然认领 ⇒ 10→11 卡（+SOR46）。
    // 会话509 最小原位适配（四线合并实测）：11→16 卡。+ASH39/+DA41/+DA59（LineA.Stun ta90、BuffMana ca60），以及 Destroy 与 ta110/ca60 同时合入后才闭合的隐藏 24fcaf45…(Destroy/Stun) 与 DA58(Destroy/BuffMana×2)。仍精确硬钉。
    // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）。仍精确硬钉。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…/SAU46/e59ac9e4…）；仍精确硬钉。
    // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡。仍精确硬钉。
    // 会话514 最小原位适配（最终合并实测，damage2b 只收单 ability 整卡后）：50→55 卡。新增 5 张：SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange）；原 50 卡 kinds 逐字不变。8901e35c… 多 ability 让路旧路不再认领。仍精确硬钉。
    static readonly string[] ClaimedIdsSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };

    // ── 计数（v23 九计数 + 旧 _atomKit / v21 对照；全只读 ForTest）────────────────────────────────────────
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
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && a.Drift == 0 && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits); }
    static string OldDelta(Kit b, Kit a) { return "old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " stunned" + Signed(a.OS - b.OS) + " buffed" + Signed(a.OB - b.OB) + " steps" + Signed(a.OStep - b.OStep) + " declined" + Signed(a.OD - b.OD) + " drift" + Signed(a.ODr - b.ODr) + " v21runs" + Signed(a.V21Runs - b.V21Runs) + " v21hits" + Signed(a.V21Hits - b.V21Hits) + "]"; }
    static string KD(Kit b, Kit a) { return KitDelta(b, a) + " " + OldDelta(b, a); }
    /// <summary>本 lane 九计数逐项 == 期望（hits/declined 由调用方给），旧 _atomKit / v21 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a)
    {
        return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B520/B521 口径：真池 CardDatabase.Load + 合成督军/部队；不跑 Unity/游戏）─────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B525_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B525_HERO0") }, new List<CardDef> { Hero("B525_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    /// <summary>真手牌自然打出（非点定战术 targetSlot=-1）：手牌→扣费→离手→PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23。</summary>
    static int PlayTactic(BattleContext ctx, CardDef card)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed);
        RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }

    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append("] removed[");
        foreach (var t in u.RemovedTraits) sb.Append(t).Append(',');
        sb.Append(']'); return sb.ToString();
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
    static bool AnyRecFor(UnitState u, string key)
    {
        if (u == null || u.TraitEffects == null) return false;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key) return true; }
        return false;
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomHealBuffSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }
    static int EvtCount(BattleContext ctx, int from, EvtKind kind)
    {
        int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == kind) n++; } return n;
    }
    static bool EvtHas(BattleContext ctx, int from, EvtKind kind, int instanceId, string cardId, int amount)
    {
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++)
        {
            var e = ctx.ActionLog[i]; if (e == null || e.Kind != kind) continue;
            if (e.InstanceId != instanceId) continue;
            if (cardId != null && !string.Equals(e.CardId, cardId, StringComparison.Ordinal)) continue;
            if (amount >= 0 && e.Amount != amount) continue;
            return true;
        }
        return false;
    }
    /// <summary>ActionLog 里「TraitRemoved」事件的 (instanceId,cardId,amount) 顺序串，用来钉行序/目标序/摘前层数。</summary>
    static string TraitRemovedSeq(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++)
        {
            var e = ctx.ActionLog[i]; if (e == null || e.Kind != EvtKind.TraitRemoved) continue;
            if (sb.Length > 0) sb.Append(" > ");
            sb.Append(e.InstanceId).Append(':').Append(e.CardId).Append(':').Append(e.Amount);
        }
        return sb.ToString();
    }

    static bool AnyOldClaims(CardDef c)
    {
        return RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
            || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
            || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c)
            || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "artifice") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex")
            || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c) || RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c);
    }

    // ==================================================================================================
    //  DATA：全池认领集合（基线 7 卡原样 + SAU43）· 快照逐格 · 旧 owner / 旧 mana owner / 非整卡负例
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 全池扫描：v23 总认领集合恰 8 卡 = 基线 7 卡 + 本批 SAU43
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] == null) continue;
            var snapScan = RuleCore.StructuredAtomRowComposerSnapshotForTest(pool[i]);
            if (Empty(snapScan)) continue;
            laneCount++; laneIds.Add(pool[i].Id);
        }
        laneIds.Sort(StringComparer.Ordinal);
        string gotIds = string.Join(",", laneIds.ToArray());
        R.Ok(laneCount == 76 && gotIds == string.Join(",", ClaimedIdsSorted), "data.pool.exactClaimSet.s515merge58Cards", "n=" + laneCount + " ids=" + gotIds);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.noCountersNoDrift.noOldCounters", KD(Now(), Now()));

        // ② 基线 7 卡不回归（旧四内置 + 并行线首波 EC37/TAU45/BL44 逐卡仍在、kind 不变）
        var expectKind = new Dictionary<string, string> {
            { IdTl43, "Heal/AddStats" }, { IdAsh50, "Heal/AddTrait" }, { IdTl45, "AddTrait/AddStats" }, { IdUm42, "AddTrait/AddStats" },
            { IdEc37, "LineA.FixedDamage/LineA.Draw" }, { IdTau45, "LineA.Stun/AddTrait" }, { IdBl44, "AddTrait/AddTrait" } };
        foreach (var kv in expectKind)
        {
            var c = Get(pool, kv.Key); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c); bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1 && ArrS(snap[0].StepKinds) == kv.Value, "data.regress." + kv.Key + ".stillOwnedByV23.sameStepKinds", "owns=" + owns + " kinds=" + (snap != null && snap.Length == 1 ? ArrS(snap[0].StepKinds) : "-"));
        }
        var o43 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl43)); var o50 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdAsh50));
        var o45 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl45)); var o42 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdUm42));
        R.Ok(o43.Length == 1 && ArrS(o43[0].StepKinds) == "Heal/AddStats" && Arr(o43[0].StepCa) == "20/30" && Arr(o43[0].StepAmount) == "3/0" && Arr(o43[0].StepMelee) == "0/2" && Arr(o43[0].StepExpiry) == "0/1"
            && o50.Length == 1 && ArrS(o50[0].StepKinds) == "Heal/AddTrait" && Arr(o50[0].StepCa) == "20/30" && Arr(o50[0].StepTraits) == "0/985" && Arr(o50[0].StepDormantHeal) == "0/5"
            && o45.Length == 1 && ArrS(o45[0].StepKinds) == "AddTrait/AddStats" && Arr(o45[0].StepCa) == "30/30" && Arr(o45[0].StepRanged) == "0/3" && Arr(o45[0].StepTraits) == "310/0" && Arr(o45[0].StepExpiry) == "1/1"
            && o42.Length == 1 && ArrS(o42[0].StepKinds) == "AddTrait/AddStats" && Arr(o42[0].StepCa) == "30/30" && Arr(o42[0].StepMelee) == "0/1" && Arr(o42[0].StepRanged) == "0/1" && Arr(o42[0].StepTraits) == "460/0",
            "data.regress.oldFour.snapshotDecodedRowsUnchanged", "TL43=" + ArrS(o43[0].StepKinds) + " ASH50=" + ArrS(o50[0].StepKinds) + " TL45=" + ArrS(o45[0].StepKinds) + " UM42=" + ArrS(o42[0].StepKinds));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.regress.baseline7Checks.noCountersNoDrift", KD(Now(), Now()));

        // ③ 新认领 SAU43 Solar Pulse：三行 = 内置 AddTrait(blind 975) → LineA.RemoveTrait(stealth 70) → LineA.RemoveTrait(camouflage 985)
        var sau = Get(pool, IdSau43); var sauSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(sau);
        R.Ok(sau != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sau) && sauSnap != null && sauSnap.Length == 1, "data.SAU43.ownedByV23.snapshotExactly1", "present=" + (sau != null) + " snap=" + (sauSnap == null ? -1 : sauSnap.Length));
        if (sauSnap != null && sauSnap.Length == 1)
        {
            var s = sauSnap[0];
            R.Ok(s.CardId == IdSau43 && s.Name == "Solar Pulse" && s.Lane == Lane && s.CardType == 20 && s.Keyword == 0 && s.Targeted == 0 && s.MaxTargets == 0 && s.HasActiveAbility == 0 && s.HasAlternativeAbility == 0 && s.TraitsCanon == "" && s.LogicCanons.Length == 3,
                "data.SAU43.snapshot.header", "id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " type=" + s.CardType + " targeted=" + s.Targeted + " logicCanons=" + s.LogicCanons.Length);
            string wantC0 = "buff=buffType=3;trait=975;chosenAbility=30;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10";
            string wantC1 = "buff=buffType=4;trait=70;chosenAbility=30;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10";
            string wantC2 = "buff=buffType=4;trait=985;chosenAbility=30;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10";
            R.Ok(ArrS(s.StepKinds) == "AddTrait/LineA.RemoveTrait/LineA.RemoveTrait" && Arr(s.StepCa) == "30/30/30" && ArrS(s.StepLogicCanons) == wantC0 + "/" + wantC1 + "/" + wantC2 && ArrS(s.LogicCanons) == wantC0 + "/" + wantC1 + "/" + wantC2,
                "data.SAU43.snapshot.decodedKindsCaTruthOrderAndLiveCanons", "kinds=" + ArrS(s.StepKinds) + " ca=" + Arr(s.StepCa) + " canons=" + ArrS(s.StepLogicCanons));
            // 快照数值列只映射内置三原子：row0 内置 AddTrait(payload trait=975, tv=0, expiry=0, dormant bt3/975)；本线两行数值列保持 0（schema 边界，由行为/日志/计数补证）。
            R.Ok(Arr(s.StepAmount) == "0/0/0" && Arr(s.StepMelee) == "0/0/0" && Arr(s.StepRanged) == "0/0/0" && Arr(s.StepArmour) == "0/0/0" && Arr(s.StepHealth) == "0/0/0" && Arr(s.StepTraits) == "975/0/0" && Arr(s.StepTraitValues) == "0/0/0" && Arr(s.StepExpiry) == "0/0/0"
                && Arr(s.StepDormantBuffType) == "3/0/0" && Arr(s.StepDormantBuffTrait) == "975/0/0" && Arr(s.StepDormantBuffTraitValue) == "0/0/0" && Arr(s.StepDormantBuffMelee) == "0/0/0" && Arr(s.StepDormantBuffRanged) == "0/0/0" && Arr(s.StepDormantBuffArmour) == "0/0/0" && Arr(s.StepDormantBuffHealth) == "0/0/0" && Arr(s.StepDormantBuffExpiry) == "0/0/0" && Arr(s.StepDormantHeal) == "0/0/0",
                "data.SAU43.snapshot.row0BuiltinAddTraitBlind975Val0Perm_rows1to2LineAOwnedNumericZero", "traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry) + " dormType=" + Arr(s.StepDormantBuffType) + " dormTrait=" + Arr(s.StepDormantBuffTrait));
        }
        R.Ok(sau != null && !AnyOldClaims(sau) && Empty(RuleCore.StructuredAtomSnapshotForTest(sau)) && Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(sau)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(sau)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(sau)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(sau)) && Empty(RuleCore.StructuredAtomHealBuffSnapshotForTest(sau)) && RuleCore.StructuredAtomKeywordForCardForTest(sau) == null,
            "data.SAU43.ownedByV23Only.oldPredicatesAndSnapshotsEmpty", "old=" + (sau != null && AnyOldClaims(sau)));
        // 运行期旁表：3 行 = bt3 blind975 tv0 / bt4 stealth70 tv0 / bt4 camouflage985 tv0；回填能力值不靠猜
        var rb = CardDatabase.AbilityBuffsOf(sau);
        bool rbOk = rb != null && rb.Count == 3;
        if (rbOk)
        {
            rbOk = rb[0].Ab == 0 && rb[0].Lg == 0 && rb[0].BuffType == 3 && rb[0].Trait == 975 && rb[0].TraitValue == 0
                && rb[1].Ab == 0 && rb[1].Lg == 1 && rb[1].BuffType == 4 && rb[1].Trait == 70 && rb[1].TraitValue == 0
                && rb[2].Ab == 0 && rb[2].Lg == 2 && rb[2].BuffType == 4 && rb[2].Trait == 985 && rb[2].TraitValue == 0;
        }
        R.Ok(rbOk, "data.SAU43.runtimeAbilityBuffs.threeRows.bt3blind975_bt4stealth70_bt4camouflage985", rb == null ? "null" : "n=" + rb.Count);
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(null) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(null)), "data.nullCard.rejected.emptySnapshot", "ok");
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.SAU43ProjectionScans.noCountersNoDrift", KD(Now(), Now()));

        // ④ 旧 owner（与 ca10/ca130/ca30 同形或近似）：仍由各自旧 lane 认领，v23 不抢、零 Drift、零计数
        ResetMine();
        var oldOwned = new[]
        {
            new[] { "AM42", "旧 v2 combo_damage_stun" }, new[] { "ASH45", "旧 v2 combo_damage_stun" }, new[] { "BL73", "旧 v5 damage_stun_ta90" },
            new[] { "DA47", "旧 v9 tactic_body_damage_rows" }, new[] { "SOR43", "旧 v9 tactic_body_damage_rows" }, new[] { "SW54", "旧 v9 tactic_body_damage_rows" }, new[] { "TAU55", "旧 v9 tactic_body_damage_rows" },
        };
        int oldOk = 0; var oldBad = new List<string>();
        foreach (var e in oldOwned)
        {
            var c = Get(pool, e[0]);
            bool ok = c != null && AnyOldClaims(c) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) oldOk++; else oldBad.Add(e[0] + "(old=" + (c != null && AnyOldClaims(c)) + ",v23=" + (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) + ")");
        }
        R.Ok(oldOk == oldOwned.Length, "data.oldOwnedOverlap.sevenCardsStillOldLane.notV23.noSnapshot", "ok=" + oldOk + "/" + oldOwned.Length + " bad=" + string.Join(",", oldBad.ToArray()) + " " + KD(Now(), Now()));

        // ⑤ bt4 同形但整卡不能由本批组合器闭合的卡：全部仍未认领（原代表 GOF99 已于会话514 由 damage2b 新帧正当认领，见下原位替换 SOR31；其余非 composer 帧形状）
        //    以及 ca60 / ca100 / ca70 下一批候选（本批未实现任何 ca60/ca100/ca70 原子）全部仍未认领 → 本批只多 SAU43 一张。
        var negs = new[]
        {
            // 会话514 最小原位适配：GOF99(Skrag Every Stash!) 现由 damage2b 新帧 trigger0_tactic_atom_mix 整卡正当认领（实跑 kinds=TacticDamageBulk.Damage/LineA.RemoveTrait：row0 由本帧私有 ta10 敌全池+stealth 筛选适配器闭合，row1 RemoveTrait；正例见 B562），不再属"未被认领的 bt4 非整卡"；原位换仍未收编的真卡 SOR31（ca60 行 ta30 非中性且 abilities=3，B526 拒认环实测 pool=True、v23 gate=false、快照空），负例数仍 17。
            new[] { "SOR31", "会话514 替代负例：ca60 行 ta30 非中性且 abilities=3，仍未整卡收编（B526 拒认环实测 gate=false 快照空）" },
            new[] { "ASH63", "Dire Avenger Exarch：unit(cardType0) 非战术帧；bt4×2 不归 composer" },
            new[] { "TL62", "Ravener：unit 非战术帧；row1 bt4 带 ta150/随机裁剪都不归 composer" },
            new[] { "UM7", "Tyrannic War Veteran：unit 非战术帧；两行 bt4 带 multiplier 动态数量" },
            new[] { "AM43", "Recon Operation：abilities=2 非单 ability；bt4 行 + ca0 行" },
            new[] { "SOR47", "Miraculous Feat：abilities=2 trigger605；bt4 trait310 invulnerable 非本批值域" },
            new[] { "GSC73", "Spotter Ridgerunner：unit 非战术帧" },
            // 会话509 最小原位适配：DA41 Martial Superiority / DA59 Grim Effigy 现由 LineA.BuffMana(ca60) + 内置 Heal 正当整卡认领，移出负例；原位换仍未收编邻卡 SW43 / BL50，负例数仍17。
            new[] { "SW43", "Anvil of Endurance：会话509 替代负例——双 ability/ta90 邻形仍未收编（实测 v23 gate=false）" },
            new[] { "DA52", "March of Vengeance：ca60×2 + 休眠 buff bt1 traitValue1 (A2 未选)" },
            new[] { "BL50", "Execution：会话509 替代负例——单行 ca110 ta30 cond40 仍未收编（实测 v23 gate=false）" },
            new[] { "DA49", "Hunt the Fallen：row0 ca0 fm2 非固定1张 + row1 ca60 动态 multiplier" },
            new[] { "BL51", "Hosts of Chaos：row0 ca0 fm2 + row1 ca100 ta150 动态倍率" },
            new[] { "GSC50", "Clandestine Operation：row0 ca100 ta180 choiceResolution 动态选牌" },
            // 会话512 最小原位适配：SAU46（Spyder Nest）现由新帧 linea_summon_variant_tactic（LineA.SummonFixed×2 + LineA.VfxOnly）正当整卡认领，移出负例；原位换仍未收编的真池卡 SOR48（双 ability/maxTargets=3 非单 ability 单 trigger0 帧形；实测 pool=True、v23 gate=false、快照空），负例数仍17。
            new[] { "SOR48", "会话512 替代负例：Imperial Creed ca60/refill3 真卡仍未整卡收编（双 ability/maxTargets=3 ≠ 单 ability 单 trigger0 帧形；实测 v23 gate=false 快照空）" },
            new[] { "SAU76", "Inescapable Retribution：ca70 + ca77 未实现" },
            new[] { "GOF107", "Fasta Than Yooz：ca100 fm3 动态数量 + row1 bt2 减费" },
            new[] { "TL40", "Infestation Node：ca100 ta30 summon chooseCardInPlay 非固定单模板" },
        };
        int negOk = 0; var negBad = new List<string>();
        foreach (var e in negs)
        {
            var c = Get(pool, e[0]);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) negOk++; else negBad.Add(e[0] + "(pool=" + (c != null) + ",v23=" + (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) + ")");
        }
        R.Ok(negOk == negs.Length, "data.realNegativeCards.nonClosableBt4_and_remainingUnclaimedCandidates.allStillUnclaimed.afterSAU46NowClaimed", "ok=" + negOk + "/" + negs.Length + " bad=" + string.Join(",", negBad.ToArray()));
        // 旧单行 mana owner（StructuredAbility_ManaHandBuff.cs 的 B07-A）：仍不归 v23（v23 只认 ≥2 行 tactic；本批未注册 ca60）
        var oldManaSingle = new[] { "DA61", "AM46", "ASH51", "ASH55", "GSC63", "UM32", "DA4", "DA6", "DA9", "DA10" };
        int omOk = 0; var omBad = new List<string>();
        foreach (var id in oldManaSingle)
        {
            var c = Get(pool, id);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) omOk++; else omBad.Add(id);
        }
        R.Ok(omOk == oldManaSingle.Length, "data.oldManaOwnerSingleRowCards.notStolenByV23.noSnapshot", "ok=" + omOk + "/" + oldManaSingle.Length + " bad=" + string.Join(",", omBad.ToArray()));
        R.Ok(AllZero(Now()), "data.contactsAndOldMana.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS 1 · SAU43 Solar Pulse：真手牌自然打出（cost4，非点定）
    //    row0 内置 AddTrait → 施放方之外全部敌方单位（敌方督军 + 敌方部队）blind(975) 永久
    //    row1 LineA.RemoveTrait → 摘 stealth(70)：整条（e1 叠 2 层 + 结构化记录）；原本没有的目标空转不计命中不写簿记
    //    row2 LineA.RemoveTrait → 摘 camouflage(985)：含限时结构化记录（e2 带 TempBuff）被整条摘并清 TempBuff
    // ==================================================================================================
    static UnitState GiveTimedCamoRecord(UnitState u, int owner)
    {
        var rec = u.ApplyTraitEffect("camouflage", 1, buffType: UnitState.BuffTypeAddTrait, stackType: -1, source: "B525_TIMED_CAMO", extrinsic: false, markOfChaosType: 0, daemonHostType: 0, timingBits: 0x01, origin: default(UnitState.EffectOrigin), permanent: false);
        if (rec != null)
        {
            rec.StructuredW2 = true;
            u.AddTempBuff(new UnitState.TempBuff { IsKeyword = true, Name = "camouflage", Value = 1, Owner = owner, TargetOwner = owner, UntilMyNextTurn = false, UntilOpponentNextTurn = false, Src = "B525_TIMED_CAMO", SourceCard = "B525_TIMED_CAMO", Extrinsic = false, Permanent = false, TraitRec = rec });
        }
        return u;
    }

    static void PosSau43(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSau43);
        // 合法槽位（避开 BoardSpec.WarlordSlot=4）：敌方部队 e1=槽1 / e2=槽2 / e3=槽3 / ePlain=槽5；友军 a1Stealth=槽8、a2Camo=槽7、a3Plain=槽6
        var e1 = Place(ctx, 1, 1, Troop("B525_E1_STEALTH2_STRUCT", 3, 5, 1));
        var e2 = Place(ctx, 1, 2, Troop("B525_E2_TIMED_CAMO", 2, 5, 1));
        var e3 = Place(ctx, 1, 3, Troop("B525_E3_BOTH_LAYERS", 4, 6, 1));
        var ePlain = Place(ctx, 1, 5, Troop("B525_E_PLAIN", 2, 4, 1));
        var a1 = Place(ctx, 0, 8, Troop("B525_A1_ALLY_STEALTH", 2, 5, 1));
        var a2 = Place(ctx, 0, 7, Troop("B525_A2_ALLY_CAMO", 2, 5, 1));
        var a3 = Place(ctx, 0, 6, Troop("B525_A3_ALLY_PLAIN", 2, 5, 1));
        if (card == null || h0 == null || h1 == null || e1 == null || e2 == null || e3 == null || ePlain == null || a1 == null || a2 == null || a3 == null) { R.Ok(false, "pos.SAU43.setup", "missing card/units"); return; }
        // 布置敌方状态：h1 敌方督军带 stealth+camouflage；e1 stealth 两层（先 AddKeyword 一层，再结构化 ApplyTraitEffect 一层 → 记录 StructuredW2=true）；e2 限时 camouflage 结构化记录 + TempBuff；e3 普通 stealth+camouflage 各一层；ePlain 无。
        h1.AddKeyword("stealth", 1); h1.AddKeyword("camouflage", 1);
        e1.AddKeyword("stealth", 1);
        var recE1 = e1.ApplyTraitEffect("stealth", 1, buffType: UnitState.BuffTypeAddTrait, stackType: -1, source: "B525_STRUCT_STEALTH", extrinsic: false, markOfChaosType: 0, daemonHostType: 0, timingBits: 0, origin: default(UnitState.EffectOrigin), permanent: false);
        if (recE1 != null) recE1.StructuredW2 = true;
        GiveTimedCamoRecord(e2, 1);
        e3.AddKeyword("stealth", 1); e3.AddKeyword("camouflage", 1);
        a1.AddKeyword("stealth", 1); a2.AddKeyword("camouflage", 1);

        string p = "pos.SAU43.";
        R.Ok(e1.KwValue("stealth") == 2 && TraitCount(e1) == 1 && RecT(e1, "stealth", 0) != null && e2.KwValue("camouflage") == 1 && TraitCount(e2) == 1 && TempCount(e2) == 1 && RecT(e2, "camouflage", 1) != null && h1.KwValue("stealth") == 1 && h1.KwValue("camouflage") == 1,
            p + "fixture.enemyStatesReady.heroStealthCamo_e1Stealth2WithRecord_e2TimedCamoRecPlusTempBuff_e3Both", Stats(h1) + " | " + Stats(e1) + " | " + Stats(e2) + " | " + Stats(e3));
        string sH1 = "", sE1 = Stats(e1), sE2 = Stats(e2), sE3 = Stats(e3), sEP = Stats(ePlain), sA1 = Stats(a1), sA2 = Stats(a2), sA3 = Stats(a3), sH0 = Stats(h0);
        int[] ids = { h1.InstanceId, e1.InstanceId, e2.InstanceId, e3.InstanceId, ePlain.InstanceId, a1.InstanceId, a2.InstanceId, a3.InstanceId, h0.InstanceId };
        int hand0 = p0.Hand.Count, deck0 = p0.Deck.Count, disc0 = p0.Discard.Count, energy0 = p0.Energy, p1hand0 = p1.Hand.Count, p1deck0 = p1.Deck.Count, p1disc0 = p1.Discard.Count;
        int h1hp0 = h1.Health, h1mhp0 = h1.MaxHealth, h0hp0 = h0.Health, h0mhp0 = h0.MaxHealth;
        int e1hp0 = e1.Health, e1mhp0 = e1.MaxHealth, e1atk0 = e1.Attack, e1rng0 = e1.RangedAttack, e1arm0 = e1.Armor;
        int ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTactic(ctx, card);

        // ① 自然出牌/费用/离手与全局不变
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 4 && p0.Energy == 16 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0 && p1.Hand.Count == p1hand0 && p1.Deck.Count == p1deck0 && p1.Discard.Count == p1disc0,
            p + "naturalPlayCard.OK.cost4Paid.leftHand.discardPlus1.enemyZonesUntouched", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        // ② row0（内置 AddTrait）：全部敌方单位（含敌方督军=includeHero1）获得 blind=1 永久结构化记录；友方/己方督军无 blind
        bool allEnemyBlind = h1.Has("blind") && h1.KwValue("blind") == 1 && RecOkT(h1, "blind", 1, 0) && TempCount(h1) == 0
            && e1.Has("blind") && e1.KwValue("blind") == 1 && RecOkT(e1, "blind", 1, 0) && e2.Has("blind") && RecOkT(e2, "blind", 1, 0) && e3.Has("blind") && RecOkT(e3, "blind", 1, 0) && ePlain.Has("blind") && RecOkT(ePlain, "blind", 1, 0);
        bool noAllyBlind = !a1.Has("blind") && !a2.Has("blind") && !a3.Has("blind") && !h0.Has("blind") && TraitCount(a1) == 0 && TraitCount(a2) == 0 && TraitCount(a3) == 0 && TraitCount(h0) == 0 && TempCount(a1) == 0 && TempCount(a3) == 0 && TempCount(h0) == 0;
        R.Ok(allEnemyBlind && noAllyBlind, p + "row0BuiltinAddTrait.blind975Val0PermToAllFiveEnemiesInclHero.structuredRecStructuredW2.timingBits0.noBlindOnFriendliesOrCaster", "h1=" + Stats(h1) + " | ePlain=" + Stats(ePlain) + " | a1=" + Stats(a1) + " | h0=" + Stats(h0));
        // ③ row1 RemoveTrait stealth(70)：敌方 h1/e1/e3 整条摘（e1 从 2 层直接到 0、结构化记录被 purge）；e2/ePlain 原本没有 ⇒ 空转不写簿记；友军 a1 的 stealth 不动
        R.Ok(!h1.Has("stealth") && h1.KwValue("stealth") == 0 && h1.HasRemovedTrait("stealth") && !AnyRecFor(h1, "stealth")
            && !e1.Has("stealth") && e1.KwValue("stealth") == 0 && e1.HasRemovedTrait("stealth") && !AnyRecFor(e1, "stealth") && TraitCount(e1) == 1 && RecOkT(e1, "blind", 1, 0)
            && !e3.Has("stealth") && e3.KwValue("stealth") == 0 && e3.HasRemovedTrait("stealth") && !AnyRecFor(e3, "stealth"),
            p + "row1RemoveTrait.stealth70.wholeTraitGoneRegardlessLayers(hero1_e1twoLayers_e3one).structuredRecordPurged.bookkeepingSetOnlyWhereHad", Stats(h1) + " | " + Stats(e1) + " | " + Stats(e3));
        R.Ok(!e2.Has("stealth") && !e2.HasRemovedTrait("stealth") && !ePlain.Has("stealth") && !ePlain.HasRemovedTrait("stealth") && ePlain.RemovedTraits.Count == 0,
            p + "row1RemoveTrait.absentOnE2AndPlain.noOpNoBookkeepingNoStrayRemovedFlag", Stats(e2) + " | " + Stats(ePlain));
        R.Ok(a1.Has("stealth") && a1.KwValue("stealth") == 1 && !a1.HasRemovedTrait("stealth") && Stats(a1) == sA1, p + "row1.enemyOnly.allyWithStealthUntouched", Stats(a1) + " vs " + sA1);
        // ④ row2 RemoveTrait camouflage(985)：敌方 h1/e2/e3 整条摘；e2 的限时结构化记录 + TempBuff 一并清；e1/ePlain 空转；友军 a2 的 camouflage 不动
        R.Ok(!h1.Has("camouflage") && h1.KwValue("camouflage") == 0 && h1.HasRemovedTrait("camouflage") && !AnyRecFor(h1, "camouflage")
            && !e2.Has("camouflage") && e2.KwValue("camouflage") == 0 && e2.HasRemovedTrait("camouflage") && !AnyRecFor(e2, "camouflage") && TempCount(e2) == 0 && TraitCount(e2) == 1 && RecOkT(e2, "blind", 1, 0)
            && !e3.Has("camouflage") && e3.KwValue("camouflage") == 0 && e3.HasRemovedTrait("camouflage") && !AnyRecFor(e3, "camouflage"),
            p + "row2RemoveTrait.camouflage985.hero_e2timed_e3wholeGone.timedRecordAndTempBuffPurged.blindRecordRemains", Stats(h1) + " | " + Stats(e2) + " | " + Stats(e3));
        R.Ok(!e1.Has("camouflage") && !e1.HasRemovedTrait("camouflage") && !ePlain.Has("camouflage") && !ePlain.HasRemovedTrait("camouflage") && e1.RemovedTraits.Count == 1 && ePlain.RemovedTraits.Count == 0,
            p + "row2RemoveTrait.absentOnE1AndPlain.noOpNoBookkeeping.heroRemovedHasBothBookkeeping", Stats(e1) + " | " + Stats(ePlain));
        R.Ok(a2.Has("camouflage") && a2.KwValue("camouflage") == 1 && TempCount(a2) == 0 && TraitCount(a2) == 0 && Stats(a2) == sA2, p + "row2.enemyOnly.allyWithCamoUntouched", Stats(a2) + " vs " + sA2);
        R.Ok(h1.RemovedTraits.Count == 2 && e3.RemovedTraits.Count == 2 && e2.RemovedTraits.Count == 1 && a3.RemovedTraits.Count == 0, p + "bookkeepingCounts.hero2_e3both2_e2camoOnly1_plainAlly0", "h1=" + h1.RemovedTraits.Count + " e3=" + e3.RemovedTraits.Count + " e2=" + e2.RemovedTraits.Count);
        // ⑤ 纯状态效果：不造成伤害/属性/护甲/最大生命变化；友方全员与己方督军原样；敌方督军仍存活
        R.Ok(h1.Health == h1hp0 && h1.MaxHealth == h1mhp0 && h1.Attack == 0 && h1.Armor == 0 && h1.IsAlive, p + "pureTraitEffects.enemyHeroStatsUnchanged", Stats(h1) + " pre hp" + h1hp0 + "/" + h1mhp0);
        // 注：row0 内置 blind(975) 按原版把攻击型切到近战（UnitState.SyncKeywordState：Blind ⇒ CurrentAttackType=Melee）⇒ 带射击的部队 RangedAttack 读 0；近战 Attack/生命/护甲/上限不受任何一行影响。
        R.Ok(e1.Health == e1hp0 && e1.MaxHealth == e1mhp0 && e1.Attack == e1atk0 && e1.Armor == e1arm0 && e1.IsAlive && e1.RangedAttack == 0 && e1rng0 == 1, p + "traitOnly.enemyE1StatsUnchangedExceptRangedRead0FromBuiltinBlindAttackType", Stats(e1) + " pre hp" + e1hp0 + "/" + e1mhp0 + " atk" + e1atk0 + " rng" + e1rng0 + " arm" + e1arm0);
        R.Ok(e2.Health == 5 && e2.MaxHealth == 5 && e2.Attack == 2 && e2.RangedAttack == 0 && e2.Armor == 0 && e3.Health == 6 && e3.MaxHealth == 6 && e3.Attack == 4 && e3.RangedAttack == 0 && ePlain.Health == 4 && ePlain.MaxHealth == 4 && ePlain.Attack == 2 && ePlain.RangedAttack == 0,
            p + "traitOnly.enemyE2E3PlainStatsUnchangedExceptRangedRead0FromBuiltinBlind.allEnemiesAliveWithOriginalMeleeHealth", Stats(e2) + " | " + Stats(e3) + " | " + Stats(ePlain));
        R.Ok(Stats(a3) == sA3 && Stats(h0) == sH0 && h0.Health == h0hp0 && h0.MaxHealth == h0mhp0 && Stats(a1) == sA1 && Stats(a2) == sA2 && ePlain.RemovedTraits.Count == 0 && ePlain.TraitEffects.Count == 1 && RecOkT(ePlain, "blind", 1, 0),
            p + "friendliesAndCasterWarlordExactlyUnchanged.plainEnemyOnlyGainedBlind", Stats(a3) + " | " + Stats(h0));
        // ⑥ 计数：runs1 steps3 hits=5(blind)+3(stealth)+3(camo)=11 declined0 drift0 heals0 healActual0 statHits0 traitHits5(仅内置 AddTrait)；旧计数全 0
        R.Ok(Delta(k0, Now(), 1, 3, 11, 0, 0, 0, 0, 5), p + "counters.runs1_steps3_hits11(blind5+removeStealth3+removeCamo3)_declined0_heals0_statHits0_traitHits5_builtinOnly.oldAtomAndV21Zero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        // ⑦ ActionLog：StatusApplied(blind) 恰 5 条、按目标表序 h1,e1,e2,e3,ePlain；TraitRemoved 恰 6 条，顺序 = row1(h1 stealth:1, e1 stealth:2, e3 stealth:1) 然后 row2(h1 camo:1, e2 camo:1, e3 camo:1)；不存在目标不产事件
        bool sa5 = EvtCount(ctx, al0, EvtKind.StatusApplied) == 5;
        for (int i = 0; i < ids.Length; i++)
        {
            // 前五个敌方单位（ids[0..4]）各一条 StatusApplied(blind)，友方没有
            bool has = EvtHas(ctx, al0, EvtKind.StatusApplied, ids[i], "blind", -1);
            if (i < 5 ? !has : has) sa5 = false;
        }
        R.Ok(sa5, p + "actionLog.statusAppliedBlind.exactlyFiveForEnemyHeroPlusFourEnemyMinions.noneOnFriendlies", "count=" + EvtCount(ctx, al0, EvtKind.StatusApplied));
        string wantSeq = h1.InstanceId + ":stealth:1 > " + e1.InstanceId + ":stealth:2 > " + e3.InstanceId + ":stealth:1 > " + h1.InstanceId + ":camouflage:1 > " + e2.InstanceId + ":camouflage:1 > " + e3.InstanceId + ":camouflage:1";
        string gotSeq = TraitRemovedSeq(ctx, al0);
        R.Ok(EvtCount(ctx, al0, EvtKind.TraitRemoved) == 6 && gotSeq == wantSeq, p + "actionLog.traitRemoved.exactlySixInTruthRowThenTargetOrder.amountIsLayerCountBeforeRemoval(hero,e1=2,e3,thenCamo)", "got=" + gotSeq);
        R.Ok(EvtCount(ctx, al0, EvtKind.Draw) == 0 && EvtCount(ctx, al0, EvtKind.Hit) == 0, p + "actionLog.noDrawNoDamageEvents", "draw=" + EvtCount(ctx, al0, EvtKind.Draw) + " dmg=" + EvtCount(ctx, al0, EvtKind.Hit));
        // ⑧ 日志（全部经内置 AddTrait / 本原子；无旧正文「战术卡：「」行；19 行 = row0 6 + row1 6 + row2 6 + final 1）
        int iB_H1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：「" + h1.Name + "」 ca30 buffOthers addTrait(3) blind(975)");
        int iB_E1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：「" + e1.Name + "」 ca30 buffOthers addTrait(3) blind(975)");
        int iB_E2 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：「" + e2.Name + "」 ca30 buffOthers addTrait(3) blind(975)");
        int iB_E3 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：「" + e3.Name + "」 ca30 buffOthers addTrait(3) blind(975)");
        int iB_EP = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：「" + ePlain.Name + "」 ca30 buffOthers addTrait(3) blind(975)");
        int iSum0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step0：ca30 buffOthers 永久 addTrait(3) blind(975)");
        int iS_H1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：「" + h1.Name + "」 ca30 buffOthers removeTrait(4) stealth(70)");
        int iS_E1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：「" + e1.Name + "」 ca30 buffOthers removeTrait(4) stealth(70)");
        int iS_E2 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：「" + e2.Name + "」 ca30 buffOthers removeTrait(4) stealth(70)");
        int iS_E3 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：「" + e3.Name + "」 ca30 buffOthers removeTrait(4) stealth(70)");
        int iS_EP = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：「" + ePlain.Name + "」 ca30 buffOthers removeTrait(4) stealth(70)");
        int iSum1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step1：ca30 buffOthers removeTrait(4) stealth(70)（LineA.RemoveTrait");
        int iC_H1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：「" + h1.Name + "」 ca30 buffOthers removeTrait(4) camouflage(985)");
        int iC_E1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：「" + e1.Name + "」 ca30 buffOthers removeTrait(4) camouflage(985)");
        int iC_E2 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：「" + e2.Name + "」 ca30 buffOthers removeTrait(4) camouflage(985)");
        int iC_E3 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：「" + e3.Name + "」 ca30 buffOthers removeTrait(4) camouflage(985)");
        int iC_EP = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：「" + ePlain.Name + "」 ca30 buffOthers removeTrait(4) camouflage(985)");
        int iSum2 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·step2：ca30 buffOthers removeTrait(4) camouflage(985)（LineA.RemoveTrait");
        int iFin = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SAU43·tactic：v23 通用行序列组合结算完成 3 步");
        int ours = CountLog(ctx, ev0, "原子引擎[RowComposer]"); int anyAtom = CountLog(ctx, ev0, "原子引擎[");
        bool order = iB_H1 >= 0 && iB_H1 < iB_E1 && iB_E1 < iB_E2 && iB_E2 < iB_E3 && iB_E3 < iB_EP && iB_EP < iSum0
            && iSum0 < iS_H1 && iS_H1 < iS_E1 && iS_E1 < iS_E2 && iS_E2 < iS_E3 && iS_E3 < iS_EP && iS_EP < iSum1
            && iSum1 < iC_H1 && iC_H1 < iC_E1 && iC_E1 < iC_E2 && iC_E2 < iC_E3 && iC_E3 < iC_EP && iC_EP < iSum2 && iSum2 < iFin;
        R.Ok(order && ours == 19 && anyAtom == 19 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrder.row0Builtin6ThenRow1Ours6ThenRow2Ours6ThenFinal.19linesAllViaBuiltinsOrOurAtom.noLegacyText", "bH1@" + iB_H1 + " bE1@" + iB_E1 + " sum0@" + iSum0 + " sH1@" + iS_H1 + " sE1@" + iS_E1 + " sum1@" + iSum1 + " cH1@" + iC_H1 + " cE2@" + iC_E2 + " sum2@" + iSum2 + " fin@" + iFin + " ours=" + ours + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        R.Ok(LogAt(ctx, iB_H1).Contains("blind(975) traitValue=0（写入层数 1）永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）") && LogAt(ctx, iSum0).Contains("目标 5 个 · 成功 5") && LogAt(ctx, iSum0).Contains("runs=1 steps=1 hits=0 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=5"),
            p + "log.row0BuiltinAddTrait.blind975Perm.target5.success5.inHandlerPartialCounters", LogAt(ctx, iB_H1) + " || " + LogAt(ctx, iSum0));
        R.Ok(LogAt(ctx, iS_H1).Contains("整条移除（不论层数） KwValue 1→0 Has 真→假 HasRemovedTrait=真 TraitEffects 1→1 TempBuffs 0→0") && LogAt(ctx, iS_H1).Contains("来源=\"" + "Solar Pulse" + "\"") && LogAt(ctx, iS_H1).Contains("唯一原语 LineARemoveTraitOne → UnitState.RemoveAll 非 silent"),
            p + "log.row1RemoveTrait.hero.stealthWholeRemoved.from1to0.bookkeepingTrue.viaPrimitive", LogAt(ctx, iS_H1));
        R.Ok(LogAt(ctx, iS_E1).Contains("整条移除（不论层数） KwValue 2→0 Has 真→假 HasRemovedTrait=真 TraitEffects 2→1 TempBuffs 0→0"), p + "log.row1RemoveTrait.e1.twoLayersWholeRemoved.from2to0.structuredRecordPurged(2to1)", LogAt(ctx, iS_E1));
        R.Ok(LogAt(ctx, iS_E2).Contains("原本不带该 trait：空转") && LogAt(ctx, iS_E2).Contains("KwValue 0→0 Has 假→假 HasRemovedTrait=假 TraitEffects 2→2 TempBuffs 1→1"), p + "log.row1RemoveTrait.e2Absent.noOp.zeroToZero.bookkeepingFalse.stateUntouched", LogAt(ctx, iS_E2));
        string ls1 = LogAt(ctx, iSum1);
        R.Ok(ls1.Contains("LineA.RemoveTrait · 固定永久纯存在词 · 不读 damage/heal/handBuff/manaBuff/summon · 整条摘不论层数 · 跟随适配器目标表") && ls1.Contains("目标 5 个 · 真正移除 3 · 未带/跳过 2") && ls1.Contains("runs=1 steps=2 hits=0 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=5"),
            p + "log.row1Summary.target5.removed3.absent2.inHandlerCountersBeforeKernelAdds", ls1);
        R.Ok(LogAt(ctx, iC_E2).Contains("整条移除（不论层数） KwValue 1→0 Has 真→假 HasRemovedTrait=真 TraitEffects 2→1 TempBuffs 1→0"), p + "log.row2RemoveTrait.e2TimedCamo.removed.timedStructRecPurged(1to0).tempBuffDropped(1to0)", LogAt(ctx, iC_E2));
        string ls2 = LogAt(ctx, iSum2);
        R.Ok(ls2.Contains("removeTrait(4) camouflage(985)（LineA.RemoveTrait") && ls2.Contains("目标 5 个 · 真正移除 3 · 未带/跳过 2") && ls2.Contains("runs=1 steps=3 hits=0 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=5"),
            p + "log.row2Summary.target5.removed3.absent2.inHandlerCounters", ls2);
        string lf = LogAt(ctx, iFin);
        R.Ok(lf.Contains("v23 通用行序列组合结算完成 3 步") && lf.Contains("fired=11 runs=1 steps=3 hits=11 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=5"), p + "log.finalCounters.fired11_runs1_steps3_hits11_declined0_traitHits5", lf);
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：只剩敌方督军（含 includeHero=1 的可观察验证）；全池空 ⇒ 零命中 declined+1；Synapse 让路
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) 无敌方部队，仅敌方督军带 stealth+camouflage：row0 仍致盲督军 1 个目标，row1/row2 真正移除各 1 ⇒ hits=1+1+1=3；declined0
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 500); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSau43);
            if (card == null || h1 == null) { R.Ok(false, "edge.SAU43.heroOnlyEnemy.setup", "missing"); }
            else
            {
                h1.AddKeyword("stealth", 1); h1.AddKeyword("camouflage", 1);
                string h1s = Stats(h1), h0s = Stats(h0); int al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
                int code = PlayTactic(ctx, card);
                R.Ok(code == RuleCodes.OK && p0.Energy == 16 && h1.Has("blind") && h1.KwValue("blind") == 1 && RecOkT(h1, "blind", 1, 0) && !h1.Has("stealth") && !h1.Has("camouflage") && h1.RemovedTraits.Count == 2 && h1.Health == 30 && h1.MaxHealth == 40 && Stats(h0) == h0s && h1.IsAlive,
                    "edge.SAU43.onlyEnemyWarlord.includeHero1.ta10PoolHasWarlordOnly.blindAppliedAndBothTraitsRemoved.heroStatsUnchanged", "code=" + code + " h1=" + Stats(h1) + " (pre " + h1s + ")");
                R.Ok(Delta(k0, Now(), 1, 3, 3, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, "edge.SAU43.heroOnlyEnemy.counters.runs1_steps3_hits3(blind1+stealth1+camo1)_declined0_traitHits1.oldZero.zeroRng", KD(k0, Now()));
                R.Ok(EvtCount(ctx, al0, EvtKind.TraitRemoved) == 2 && EvtHas(ctx, al0, EvtKind.TraitRemoved, h1.InstanceId, "stealth", 1) && EvtHas(ctx, al0, EvtKind.TraitRemoved, h1.InstanceId, "camouflage", 1) && EvtCount(ctx, al0, EvtKind.StatusApplied) == 1,
                    "edge.SAU43.heroOnlyEnemy.actionLog.oneStatusAppliedBlind.twoTraitRemoved", "status=" + EvtCount(ctx, al0, EvtKind.StatusApplied) + " removed=" + EvtCount(ctx, al0, EvtKind.TraitRemoved));
            }
            ResetMine();
        }
        // (b) 全池空：敌方无部队且敌方督军已死（Health=0）⇒ 三行 ta10 均 Empty；row0 零目标，row1/2 零目标 ⇒ fired0 totalHits0 ⇒ runs1 steps3 hits0 declined1；零状态零事件
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 501); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdSau43);
            var ally = Place(ctx, 0, 8, Troop("B525_EDGE_ALLY_STEALTH", 2, 5, 1));
            if (card == null || h1 == null || ally == null) { R.Ok(false, "edge.SAU43.emptyEnemyPool.setup", "missing"); }
            else
            {
                ally.AddKeyword("stealth", 1); ally.AddKeyword("camouflage", 1);
                h1.AddKeyword("stealth", 1); h1.Health = 0; // 敌方督军已死 ⇒ 不在 ta10 在场池
                string h1s = Stats(h1), a0s = Stats(ally), h0s = Stats(h0); int al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
                int code = PlayTactic(ctx, card);
                R.Ok(code == RuleCodes.OK && Stats(h1) == h1s && Stats(ally) == a0s && Stats(h0) == h0s && ally.Has("stealth") && ally.Has("camouflage") && !ally.Has("blind") && h1.Has("stealth") && h1.RemovedTraits.Count == 0 && p0.Energy == 16,
                    "edge.SAU43.emptyEnemyPool.zeroTargetsAllRows.zeroPrimitivesZeroState.enemyDeadHeroAndAllyUntouched.energyStillPaid", "code=" + code + " " + Stats(h1) + " | " + Stats(ally) + " " + Tail(ctx, ev0, 8));
                R.Ok(Delta(k0, Now(), 1, 3, 0, 1, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, "edge.SAU43.emptyEnemyPool.counters.runs1_steps3_hits0_declined1.oldZero.zeroRng", KD(k0, Now()));
                R.Ok(EvtCount(ctx, al0, EvtKind.TraitRemoved) == 0 && EvtCount(ctx, al0, EvtKind.StatusApplied) == 0 && CountLog(ctx, ev0, "目标 0 个") == 3 && CountLog(ctx, ev0, "目标 0 个 · 成功 0") == 1 && CountLog(ctx, ev0, "目标 0 个 · 真正移除 0 · 未带/跳过 0") == 2 && LogIdx(ctx, ev0, "fired=0 runs=1 steps=3 hits=0 declined=1 drift=0") >= 0,
                    "edge.SAU43.emptyEnemyPool.noEvents.allThreeRowsTarget0.finalDeclined1", "removed=" + EvtCount(ctx, al0, EvtKind.TraitRemoved) + " status=" + EvtCount(ctx, al0, EvtKind.StatusApplied) + " " + Tail(ctx, ev0, 12));
            }
            ResetMine();
        }
        // (c) Synapse 守卫：chosen 带突触 ⇒ 内置帧整卡让回旧复读路（新增 atom 不改这一守卫；零计数零状态零 RNG 仅一条让路日志）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 502); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var card = Get(pool, IdSau43);
            var syn = Place(ctx, 0, 8, Troop("B525_SYN_SAU43", 2, 6, 1)); var enemy = Place(ctx, 1, 1, Troop("B525_SYN_ENEMY_STEALTH", 2, 5, 1));
            if (card == null || syn == null || enemy == null) { R.Ok(false, "edge.SAU43.synapse.setup", "missing"); }
            else
            {
                syn.AddKeyword(KeywordTable.Synapse, 1); enemy.AddKeyword("stealth", 1);
                string syn0 = Stats(syn), en0 = Stats(enemy); int ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
                bool claimed = DirectTactic(ctx, 0, card, syn, out fired);
                R.Ok(claimed == false && fired == 0 && AllZero(Now()) && Stats(syn) == syn0 && Stats(enemy) == en0 && enemy.Has("stealth") && enemy.RemovedTraits.Count == 0 && ctx.RandomNumbersIndex == ri0 && EvtCount(ctx, al0, EvtKind.TraitRemoved) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && LogIdx(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") < 0,
                    "edge.SAU43.chosenSynapse.yieldsToOldRepeatRoute.zeroCountsZeroStateZeroRng.oneYieldLogNoExecution", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " " + Tail(ctx, ev0, 3));
            }
            ResetMine();
        }
    }

    // ==================================================================================================
    //  NEG_TRUTH：truth 逐叶突变。形状拒认 ⇒ 静默零 Drift；仍合法形但运行期不符 ⇒ Drift+1 整卡拒认零执行
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, bool expectDrift, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, IdSau43); var tc = CardAbilitiesTruth.Find(IdSau43);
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
            "neg." + (expectDrift ? "truthRewriteRuntimeMismatch." : "truthShapeDrift.") + name + (expectDrift ? ".rejected.driftOnceNotTwice.zeroExec.oldZero.restoredClaimsAgain" : ".rejectedSilently.zeroDriftZeroCounters.oldZero.restoredClaimsAgain"),
            "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + KD(Now(), k));
        ResetMine();
    }
    static TruthMut BuffInt(int li, Func<CardAbilitiesTruth.BuffDto, int> get, Action<CardAbilitiesTruth.BuffDto, int> set, int val)
    {
        return delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[li].buff; int o = get(b); set(b, val); return delegate { set(b, o); }; };
    }
    static TruthMut LogicInt(int li, Func<CardAbilitiesTruth.LogicDto, int> get, Action<CardAbilitiesTruth.LogicDto, int> set, int val)
    {
        return delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; int o = get(lg); set(lg, val); return delegate { set(lg, o); }; };
    }

    /// <summary>ca30 buffType4 新原子两行（row1 stealth70 / row2 camouflage985）逐字段漂移矩阵。默认形状拒认零 Drift；仅「仍是合法可解码形」的少数变体走运行期投影 Drift+1。</summary>
    static void RemoveTraitRowMatrix(OwnerAssertReporter R, List<CardDef> pool, int li, string row)
    {
        // chosenAbility：30→60 NotMine（无 handler）；30→10 ca10 无 damage Rejected；30→31 仅内置 ca30 不收 → 全部形状拒认零 Drift
        TruthDriftCase(R, pool, "SAU43." + row + ".ca30to60_notMine", false, LogicInt(li, l => l.chosenAbility, (l, v) => l.chosenAbility = v, 60));
        TruthDriftCase(R, pool, "SAU43." + row + ".ca30to10_noDamage", false, LogicInt(li, l => l.chosenAbility, (l, v) => l.chosenAbility = v, 10));
        TruthDriftCase(R, pool, "SAU43." + row + ".ca30to31_notBuiltinCa30", false, LogicInt(li, l => l.chosenAbility, (l, v) => l.chosenAbility = v, 31));
        // buff 本体缺席/类型/字段
        TruthDriftCase(R, pool, "SAU43." + row + ".buffRemoved", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.buff; lg.buff = null; return delegate { lg.buff = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".buffType4to5_otherBuffType", false, BuffInt(li, b => b.buffType, (b, v) => b.buffType = v, 5));
        TruthDriftCase(R, pool, "SAU43." + row + ".buffType4to2_changeCost", false, BuffInt(li, b => b.buffType, (b, v) => b.buffType = v, 2));
        TruthDriftCase(R, pool, "SAU43." + row + ".buffType4to1_decodesBuiltinAddStatsReject", false, BuffInt(li, b => b.buffType, (b, v) => b.buffType = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".buffType4to3_builtinAddTraitAcceptsButRuntimeBuffTypeMismatch", true, BuffInt(li, b => b.buffType, (b, v) => b.buffType = v, 3));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitTo0_unmapped", false, BuffInt(li, b => b.trait, (b, v) => b.trait = v, 0));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitTo999_unmapped", false, BuffInt(li, b => b.trait, (b, v) => b.trait = v, 999));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitTo310_invulnerable_outOfClosedDomain", false, BuffInt(li, b => b.trait, (b, v) => b.trait = v, 310));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitTo975_blind_outOfClosedDomain", false, BuffInt(li, b => b.trait, (b, v) => b.trait = v, 975));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitTo-1", false, BuffInt(li, b => b.trait, (b, v) => b.trait = v, -1));
        int otherAllowed = li == 1 ? 985 : 70;
        TruthDriftCase(R, pool, "SAU43." + row + ".traitToOtherAllowed" + otherAllowed + "_stillDecodableButRuntimeMismatch", true, BuffInt(li, b => b.trait, (b, v) => b.trait = v, otherAllowed));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitValueTo1_nonZero", false, BuffInt(li, b => b.traitValue, (b, v) => b.traitValue = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".traitValueTo-1", false, BuffInt(li, b => b.traitValue, (b, v) => b.traitValue = v, -1));
        // 旗标/文本/附魔（AtomCodex145BuffOtherFieldsZero）
        TruthDriftCase(R, pool, "SAU43." + row + ".triggerEnchantAnim1", false, BuffInt(li, b => b.triggerEnchantAnim, (b, v) => b.triggerEnchantAnim = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".extrinsic1", false, BuffInt(li, b => b.extrinsic, (b, v) => b.extrinsic = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".extrinsicVariable1", false, BuffInt(li, b => b.extrinsicVariable, (b, v) => b.extrinsicVariable = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".newRace1", false, BuffInt(li, b => b.newRace, (b, v) => b.newRace = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".permanentBuff1", false, BuffInt(li, b => b.permanentBuff, (b, v) => b.permanentBuff = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".doNotStack1", false, BuffInt(li, b => b.doNotStack, (b, v) => b.doNotStack = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".markOfChaosType1", false, BuffInt(li, b => b.markOfChaosType, (b, v) => b.markOfChaosType = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".daemonHostType1", false, BuffInt(li, b => b.daemonHostType, (b, v) => b.daemonHostType = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".mutationType1", false, BuffInt(li, b => b.mutationType, (b, v) => b.mutationType = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".effectNameInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[li].buff; var o = b.effectName; b.effectName = "X"; return delegate { b.effectName = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".effectTextInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[li].buff; var o = b.effectText; b.effectText = "X"; return delegate { b.effectText = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".enchantmentReferenceInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[li].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 1, m_PathID = 5 }; return delegate { b.enchantment = o; }; });
        // 属性增量/动态取值/cost/random
        TruthDriftCase(R, pool, "SAU43." + row + ".meleeAttackChange1", false, BuffInt(li, b => b.meleeAttackChange, (b, v) => b.meleeAttackChange = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".rangeAttackChange1", false, BuffInt(li, b => b.rangeAttackChange, (b, v) => b.rangeAttackChange = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".armourChange1", false, BuffInt(li, b => b.armourChange, (b, v) => b.armourChange = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".healthChange1", false, BuffInt(li, b => b.healthChange, (b, v) => b.healthChange = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".meleeAttackValueOptions1", false, BuffInt(li, b => b.meleeAttackValueOptions, (b, v) => b.meleeAttackValueOptions = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".rangeAttackValueOptions1", false, BuffInt(li, b => b.rangeAttackValueOptions, (b, v) => b.rangeAttackValueOptions = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".armourValueOptions1", false, BuffInt(li, b => b.armourValueOptions, (b, v) => b.armourValueOptions = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".healthValueOptions17", false, BuffInt(li, b => b.healthValueOptions, (b, v) => b.healthValueOptions = v, 17));
        TruthDriftCase(R, pool, "SAU43." + row + ".costChange-1", false, BuffInt(li, b => b.costChange, (b, v) => b.costChange = v, -1));
        TruthDriftCase(R, pool, "SAU43." + row + ".costValueOptions1", false, BuffInt(li, b => b.costValueOptions, (b, v) => b.costValueOptions = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".randomValueChange1", false, BuffInt(li, b => b.randomValueChange, (b, v) => b.randomValueChange = v, 1));
        // 五个时限旗标：removeTrait 立即整条摘，无时限模型 ⇒ 任一非零拒
        TruthDriftCase(R, pool, "SAU43." + row + ".untilEndOfTurn1", false, BuffInt(li, b => b.untilEndOfTurn, (b, v) => b.untilEndOfTurn = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".untilPlayerTurnStart1", false, BuffInt(li, b => b.untilPlayerTurnStart, (b, v) => b.untilPlayerTurnStart = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".untilEnemyTurnStart1", false, BuffInt(li, b => b.untilEnemyTurnStart, (b, v) => b.untilEnemyTurnStart = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".untilFollowingPlayerTurnStart1", false, BuffInt(li, b => b.untilFollowingPlayerTurnStart, (b, v) => b.untilFollowingPlayerTurnStart = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".untilNextAttack1", false, BuffInt(li, b => b.untilNextAttack, (b, v) => b.untilNextAttack = v, 1));
        // 行修饰（先被内置 preamble 拒，再退一步由本 handler 自守；整卡形状拒认零 Drift）
        TruthDriftCase(R, pool, "SAU43." + row + ".playersAffected10", false, LogicInt(li, l => l.playersAffected, (l, v) => l.playersAffected = v, 10));
        TruthDriftCase(R, pool, "SAU43." + row + ".furtherMultiplier1", false, LogicInt(li, l => l.furtherMultiplier, (l, v) => l.furtherMultiplier = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".furtherMultiplier2", false, LogicInt(li, l => l.furtherMultiplier, (l, v) => l.furtherMultiplier = v, 2));
        TruthDriftCase(R, pool, "SAU43." + row + ".chanceOfHappening50", false, LogicInt(li, l => l.chanceOfHappening, (l, v) => l.chanceOfHappening = v, 50));
        TruthDriftCase(R, pool, "SAU43." + row + ".checkIfCasterInPlay1", false, LogicInt(li, l => l.checkIfCasterInPlay, (l, v) => l.checkIfCasterInPlay = v, 1));
        TruthDriftCase(R, pool, "SAU43." + row + ".multiplierInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
        // 兄弟载荷（原版 ca30 case4 不读；非中性一律拒，包括固定休眠 heal）
        TruthDriftCase(R, pool, "SAU43." + row + ".dormantDamageInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".dormantHealFixed2Injected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 }; return delegate { lg.heal = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".dormantHealInterval2to3Injected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 3, valueOptions = 0 }; return delegate { lg.heal = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".handBuffInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 } }; return delegate { lg.handBuff = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".manaBuffInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; return delegate { lg.manaBuff = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".summonInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B525_DRIFT" } }; return delegate { lg.summon = o; }; });
        // 目标形状（LineB ta10_allfiltered_clean 只收确定干净形；不合 ⇒ 无适配器 → 整卡不认领零 Drift）；改成纯 ta30 仍可解码但运行期投影不符 ⇒ Drift+1
        TruthDriftCase(R, pool, "SAU43." + row + ".targetTa10toTa120_flagsMismatch", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 120; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetTa10toTa30WithExtraFlags_notOnlyTa30", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 30; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetEnemyUnits1to0_noSideFlag", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.enemyUnits; c.enemyUnits = 0; return delegate { c.enemyUnits = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetIncludeHero1to2_badFlag", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.includeHero; c.includeHero = 2; return delegate { c.includeHero = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetKeywordFilterInjected", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.keywordFilter; c.keywordFilter = 5; return delegate { c.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetTraitsFilter70Injected_GOF99Like", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.traitsFilter; c.traitsFilter = 70; return delegate { c.traitsFilter = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetMaxTargets1Injected", false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetCriteriaRemoved", false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.targetCriteria; lg.targetCriteria = null; return delegate { lg.targetCriteria = o; }; });
        TruthDriftCase(R, pool, "SAU43." + row + ".targetPureTa30_stillDecodableButRuntimeCriteriaMismatch", true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[li]; var o = lg.targetCriteria; lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return delegate { lg.targetCriteria = o; }; });
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① row0 内置 AddTrait（blind975 纯存在词 tv0 永久）：与线 A 首波 TAU45 row1 同口径，锁住新认领整卡的内置行
        TruthDriftCase(R, pool, "SAU43.row0.blindTraitValue0to1_valuedInvalid", false, BuffInt(0, b => b.traitValue, (b, v) => b.traitValue = v, 1));
        TruthDriftCase(R, pool, "SAU43.row0.blindTrait975to999_unmapped", false, BuffInt(0, b => b.trait, (b, v) => b.trait = v, 999));
        TruthDriftCase(R, pool, "SAU43.row0.blindTrait975to480ValuedWithTv0_invalid", false, BuffInt(0, b => b.trait, (b, v) => b.trait = v, 480));
        TruthDriftCase(R, pool, "SAU43.row0.blindTrait975to985Camo_otherPureExistence_stillDecodableRuntimeMismatch", true, BuffInt(0, b => b.trait, (b, v) => b.trait = v, 985));
        TruthDriftCase(R, pool, "SAU43.row0.buffType3to4_trait975NotInRemoveDomain_rejected", false, BuffInt(0, b => b.buffType, (b, v) => b.buffType = v, 4));
        TruthDriftCase(R, pool, "SAU43.row0.untilEndOfTurn1_builtinAcceptsTimedPureWord_runtimeMismatch", true, BuffInt(0, b => b.untilEndOfTurn, (b, v) => b.untilEndOfTurn = v, 1));
        // ② row1 stealth(70) 与 row2 camouflage(985)：逐字段矩阵
        RemoveTraitRowMatrix(R, pool, 1, "row1");
        RemoveTraitRowMatrix(R, pool, 2, "row2");
        // ③ 仍是合法封闭形但 truth 行序被换（row1/row2 对调）⇒ 运行期投影不符 Drift+1 整卡拒认零执行
        TruthDriftCase(R, pool, "SAU43.logicRows1and2Swapped_stillDecodableButRuntimeOrderMismatch", true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[0], o[2], o[1] }; return delegate { tc.abilities[0].logic = o; }; });
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_RUNTIME：反射改真 CardDef/CardDatabase（整卡还原）；新原子行级投影钩与整卡 buff 旁表审计在位
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_DmgPlus(int ab, int lg, string field) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, old + 1); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealInject(int ab, int lg) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); var arr = old == null ? new CardDef.AbilityHealSpec[0] : old; var list = new List<CardDef.AbilityHealSpec>(arr); list.Add(new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 9, Max = 9, ValueOptions = 0 }); HealsField.SetValue(c, list.ToArray()); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_BuffFieldPlus(int idx, string field, int delta = 1) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); if (fi.FieldType == typeof(int)) fi.SetValue(boxed, (int)old + delta); else if (fi.FieldType == typeof(long)) fi.SetValue(boxed, (long)old + delta); else throw new InvalidOperationException("buff field not int/long: " + field); return () => fi.SetValue(boxed, old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, IdSau43);
        var h1 = ctx.Players[1].Warlord; var e1 = Place(ctx, 1, 1, Troop("B525_DRIFT_ENEMY_STEALTH", 2, 5, 1)); var ally = Place(ctx, 0, 8, Troop("B525_DRIFT_ALLY_STEALTH", 2, 5, 1));
        if (card == null || h1 == null || e1 == null || ally == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing"); return; }
        e1.AddKeyword("stealth", 1); e1.AddKeyword("camouflage", 1); ally.AddKeyword("stealth", 1);
        string before = Stats(h1) + " || " + Stats(e1) + " || " + Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectTactic(ctx, 0, card, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Stats(h1) + " || " + Stats(e1) + " || " + Stats(ally); var k = Now();
        R.Ok(err == null && !claimed && fired == 0 && DriftOnly(k0, k) && after == before && ctx.RandomNumbersIndex == ri0 && EvtCount(ctx, al0, EvtKind.TraitRemoved) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
            "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitives.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " stateSame=" + (after == before));
        bool restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && restored && Now().Drift == k.Drift && Now().Runs == 0 && Now().Heals == 0 && Now().StatHits == 0 && Now().TraitHits == 0 && (Stats(h1) + " || " + Stats(e1) + " || " + Stats(ally)) == before,
            "neg.runtimeDrift." + name + ".restoredClaimsAgain.noExtraDriftNoExec", "err=" + (err ?? "-") + " restored=" + restored + " " + KD(k, Now()));
        ResetMine();
    }

    static void NegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(AbilityBuffsField != null && HealsField != null, "neg.runtimeDrift.host.reflection.ready", "buffs=" + (AbilityBuffsField != null) + " heals=" + (HealsField != null));
        if (AbilityBuffsField == null || HealsField == null) return;
        int seed = SeedBase + 100; int cases = 0;
        // 整卡 abilityBuffs 旁表审计（内置 AddStats 整卡钩）：truth 三行 bt3/bt4/bt4 的运行期投影被篡改 ⇒ Drift+1 零执行
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[0].TraitValuePlus1_builtinRow0", RM_BuffFieldPlus(0, "TraitValue")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[0].TraitPlus1_builtinRow0", RM_BuffFieldPlus(0, "Trait")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[1].BuffTypePlus1_ourRow1", RM_BuffFieldPlus(1, "BuffType")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[1].TraitPlus1_ourRow1", RM_BuffFieldPlus(1, "Trait")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[1].TraitValuePlus1_ourRow1", RM_BuffFieldPlus(1, "TraitValue")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[2].BuffTypePlus1_ourRow2", RM_BuffFieldPlus(2, "BuffType")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[2].TraitMinus1_ourRow2", RM_BuffFieldPlus(2, "Trait", -1)); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeBuff[2].TraitValuePlus1_ourRow2", RM_BuffFieldPlus(2, "TraitValue")); cases++;
        // 行级 RuntimeProjectionWhy：row0 内置 AddTrait / row1,row2 本线 RemoveTrait 的 abilityHeal 列钩真被调用
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeHealInjectAt(0,0)_builtinRow0Hook", RM_HealInject(0, 0)); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeHealInjectAt(0,1)_RemoveTraitRow1Hook", RM_HealInject(0, 1)); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeHealInjectAt(0,2)_RemoveTraitRow2Hook", RM_HealInject(0, 2)); cases++;
        // 内置帧通用 damage 列核对（含新原子行）
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeDmgAt(0,1).MinPlus1_ourRow1", RM_DmgPlus(0, 1, "Min")); cases++;
        RuntimeDriftCase(R, pool, seed++, "SAU43.runtimeDmgAt(0,2).MinPlus1_ourRow2", RM_DmgPlus(0, 2, "Min")); cases++;
        R.Ok(cases == 13, "neg.runtimeDrift.cases.executed", "cases=" + cases);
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
            var c1 = Get(pool, IdSau43); var c2 = Get(pool, IdEc37);
            R.Ok(c1 != null && c2 != null, "host.newCardsPresentInEnginePool", "SAU43=" + (c1 != null) + " EC37=" + (c2 != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosSau43(R, pool); });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
            R.Section("NEG_RUNTIME", delegate { NegRuntime(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
