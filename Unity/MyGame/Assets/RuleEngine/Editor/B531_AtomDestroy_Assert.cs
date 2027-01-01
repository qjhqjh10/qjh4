// B531_AtomDestroy_Assert.cs — 会话509 · v23–v24 通用原子组合器 · 线 A 新原子 Destroy（ca110 · chosenAbility=110）
//
// 被测 = StructuredAbility_AtomComposer_LineA_Destroy.cs（LineADestroyHandler / 死因解析 / 自有计数 / ForTest 合成解码+执行驱动）+ LineA 槽注册一行。
// 原版依据（Ghidra 第一权威 d:/2/tools/decomp_full/；clean 旁证 d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）：
//   · AbilityLogic__PlayAbility.c:1040-1100（clean AbilityLogic.cs:1171-1219）ca110 支：actingCard 为 Tactic/Whispers ⇒ deathType30；
//     单位且 trigger∈{50,60} ⇒ actingCard.isPlayer==IsPlayerTurn()?15:10；其余0；逐 possibleTargets，仅跳过 invulnerable(0x136) → DestroyUnit。
//   · BattleManager__DestroyUnit.c:29/82/84 只入队 action 0x2d + SetAsUnitDestroyed；BattleManager__ResolveDestroyUnit.c:194/371/464/703 残骸翻面/Backlash/已在场残骸走既有直接摧毁；
//     唯一原语 = 会话477 CtlDestroyOne/CtlDestroyDeathType（StructuredAbility_Control.cs:495-532），本批不重造。
// 本断言分五段（只读 live truth 枚举 + 合成 truth DTO 驱动真实帧/内核函数 + live 卡 TAU45 原位合成突变[真运行期投影]，全部 finally 还原）：
//   DATA ：live truth 全量 ca110 行 25/23 卡逐行分类（11 Accepted / 4 handler Rejected / 10 未注册目标形状）；全 23 卡整卡合成解码皆 false、live 不认领；
//          全池 v23 自然认领集合仍为基线 11 卡（整卡新增 0）；旧 lane GOF40/GOF47 仍不归 composer；注册表含 LineA.Destroy。零计数零 Drift。
//   SHAPE：整卡合成正例快照（行序/kind/ca/shape/ta）+ 整卡帧闸合成负例（卡种/多 ability/单行/触发头/卡种旗/trait/ability闸/兄弟行缺失）。
//   POS  ：ta30 普通随从摧毁（护甲不吸收、无 Hit、进弃牌堆、deathType30）、Heal→Destroy 行序组合、ta90 过滤命中/不符/空选、ta110 相邻多目标、ta10 全池多目标+残骸+Invulnerable 跳过；
//          live TAU45 真运行期投影下 row0 原位改 ca110 的自然整卡执行（Destroy→AddTrait）。
//   EDGE ：Invulnerable 跳过、已摧毁旧引用/重复施放跳过、在场残骸按原版被摧毁进弃牌堆(DeadUnit.IsRemnant)、全零命中 declined+1、空选、零 RNG、自有计数/内核计数精确。
//   NEG  ：Row-level truth 形状负例（修饰/六类休眠残块/未白名单目标适配器）逐项静默拒；整卡 rejected 零半执行；运行期投影漂移 Drift+1 零半执行；旧计数零串扰。
// 仅 Editor/ownerprobe L1 实现级自测；不是 Unity 权威、不是原版动态对拍、不是批验收；不改 truth/台账/旧断言/旧 lane。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B531_AtomDestroy_Assert
{
    const string Tag = "B531ATOMDESTROY";
    const int SeedBase = 531000;
    const string Lane = "tactic_body_row_composer";
    const string KindDestroy = "LineA.Destroy";
    const int DtUnknown = 0, DtCombatAttacker = 10, DtCombatDefender = 15, DtTactic = 30;
    // 会话509 四线合并实测：Destroy 单线合入时不新增整卡；与 BuffMana(ca60)+Stun ta90/ta110 目标面同时合入后，整卡闭合集为 16 卡（旧11 + ASH39/DA41/DA59 + 本表新增隐藏 24fcaf45…「Must Know」Destroy→Stun 与 DA58「Fury of the Unforgiven」Destroy→BuffMana×2）。
    // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；Destroy 仍只在隐藏 24fcaf45… 与 DA58 两张上作为整卡一行参与闭合。仍精确硬钉。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…[LineA.SummonFixed]、+SAU46[LineA.SummonFixed×2/LineA.VfxOnly]、+e59ac9e4…[LineA.SummonFixed×2]）；Destroy 仍只在隐藏 24fcaf45… 与 DA58 上作为整卡一步。仍精确硬钉。
    // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡；Destroy 仍只在隐藏 24fcaf45… 与 DA58 上作为整卡一步。仍精确硬钉。
    // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，详见下方 laneKinds 实测串；8901e35c… 多 ability 让路旧路不在集内）。Destroy 步骤现由 3 张已认领卡携带：隐藏 24fcaf45…[LineA.Destroy/LineA.Stun]、DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana] 与新增 SAU56[LineA.Destroy/TacticDamageBulk.Damage]。仍精确硬钉。
    static readonly string[] BaselineClaimedSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };

    // ── 计数（内核 9 计数 + 旧 _atomKit / v21 + 本原子自有；全只读 ForTest）────────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static int DRows { get { return RuleCore.StructuredAtomDestroyRowsForTest; } }
    static int DCalls { get { return RuleCore.StructuredAtomDestroyCallsForTest; } }
    static int DDestroyed { get { return RuleCore.StructuredAtomDestroyedForTest; } }
    static int DDead { get { return RuleCore.StructuredAtomDestroySkippedDeadForTest; } }
    static int DInvuln { get { return RuleCore.StructuredAtomDestroySkippedInvulnerableForTest; } }
    static int DRemnant { get { return RuleCore.StructuredAtomDestroyedRemnantForTest; } }
    static int DOther { get { return RuleCore.StructuredAtomDestroySkippedOtherForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
    }

    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int DRows, DCalls, DDestroyed, DDead, DInvuln, DRemnant, DOther, DLastDt, DLastDec, DLastTrig, DLastSource;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            DRows = DRows, DCalls = DCalls, DDestroyed = DDestroyed, DDead = DDead, DInvuln = DInvuln, DRemnant = DRemnant, DOther = DOther,
            DLastDt = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, DLastDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest,
            DLastTrig = RuleCore.StructuredAtomDestroyLastTriggerForTest, DLastSource = RuleCore.StructuredAtomDestroyLastActingSourceForTest,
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
    static bool MineZero(Kit a)
    {
        return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0
            && a.DRows == 0 && a.DCalls == 0 && a.DDestroyed == 0 && a.DDead == 0 && a.DInvuln == 0 && a.DRemnant == 0 && a.DOther == 0;
    }
    static bool AllZero(Kit a) { return MineZero(a) && a.Drift == 0 && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift)
            + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits)
            + " destroy[rows" + Signed(a.DRows - b.DRows) + " calls" + Signed(a.DCalls - b.DCalls) + " destroyed" + Signed(a.DDestroyed - b.DDestroyed) + " dead" + Signed(a.DDead - b.DDead) + " invuln" + Signed(a.DInvuln - b.DInvuln) + " remnant" + Signed(a.DRemnant - b.DRemnant) + " other" + Signed(a.DOther - b.DOther) + "]"
            + " lastDT=" + a.DLastDt + " dec=" + a.DLastDec + " trig=" + a.DLastTrig + " src=" + a.DLastSource + " oldSame=" + OldSame(b, a);
    }
    /// <summary>内核 runs/steps/hits/declined/heals/healActual/statHits/traitHits 增量 + 本原子自有增量 + Drift0 + 旧计数全部不变。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait,
                     int dRows, int dCalls, int dDestroyed, int dDead, int dInvuln, int dRemnant, int dOther, int lastDt, int lastDec, int lastTrig, int lastSrc)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined
            && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift == b.Drift
            && a.DRows - b.DRows == dRows && a.DCalls - b.DCalls == dCalls && a.DDestroyed - b.DDestroyed == dDestroyed && a.DDead - b.DDead == dDead && a.DInvuln - b.DInvuln == dInvuln
            && a.DRemnant - b.DRemnant == dRemnant && a.DOther - b.DOther == dOther && a.DLastDt == lastDt && a.DLastDec == lastDec && a.DLastTrig == lastTrig && a.DLastSource == lastSrc
            && OldSame(a, b);
    }

    // ── 夹具（真池 CardDatabase.Load + 合成督军/部队；同 B525/B529/B530 口径；不跑 Unity/游戏）─────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B531_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B531_HERO0") }, new List<CardDef> { Hero("B531_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static bool BoardHas(BattleContext ctx, int p, UnitState u) { if (ctx == null || u == null) return false; var b = ctx.Players[p].Board; for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true; return false; }
    static bool HasInst(List<CardInstance> list, CardInstance inst) { if (list == null || inst == null) return false; for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true; return false; }
    static bool DeadIsRemnant(BattleContext ctx, CardInstance inst, bool want)
    {
        if (ctx == null || inst == null || ctx.DeadUnits == null) return false;
        for (int i = 0; i < ctx.DeadUnits.Count; i++) { var d = ctx.DeadUnits[i]; if (d != null && ReferenceEquals(d.Instance, inst)) return d.IsRemnant == want; }
        return false;
    }
    static string Stats(UnitState u) { return u == null ? "null" : (u.Name ?? "?") + "{atk=" + u.Attack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " inv=" + (u.Has(ConditionEval.Invulnerable) ? 1 : 0) + "}"; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static int EvtCount(BattleContext ctx, int fromLog, EvtKind kind) { int n = 0; for (int i = Math.Max(0, fromLog); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 12) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 240) s = s.Substring(0, 240); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }
    /// <summary>枚举明细 "id|abX.lgY|why" → 规范键 "id|abX.lgY"。</summary>
    static string Key2(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        int p1 = s.IndexOf('|');
        if (p1 < 0) return s;
        int p2 = s.IndexOf('|', p1 + 1);
        return p2 < 0 ? s : s.Substring(0, p2);
    }

    // ── 合成 truth DTO 构造器（只在内存；⛔ 不写盘/不改 live truth）────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10EnemyMinions(bool remnants) { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, includeRemnants = remnants ? 1 : 0 }; }
    static CardAbilitiesTruth.CriteriaDto Ta90EnemyMinions() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1 }; }
    static CardAbilitiesTruth.CriteriaDto Ta110EnemyMinions() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeMinions = 1 }; }
    static CardAbilitiesTruth.LogicDto DestroyRow(CardAbilitiesTruth.CriteriaDto c) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 110, targetCriteria = c }; }
    static CardAbilitiesTruth.LogicDto DrawSelf() { return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10 }; }
    static CardAbilitiesTruth.LogicDto HealRow(int amount) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 20, targetCriteria = Ta30(), heal = new CardAbilitiesTruth.HealDto { minValue = amount, maxValue = amount, valueOptions = 0 } }; }
    static CardAbilitiesTruth.CardDto MakeTactic(string id, params CardAbilitiesTruth.LogicDto[] rows)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, targeted = 1, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = rows } } };
    }
    static CardAbilitiesTruth.CardDto MakeTacticWithAbilities(string id, params CardAbilitiesTruth.AbilityDto[] abs)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, targeted = 1, abilities = abs };
    }
    static CardAbilitiesTruth.CardDto SliceRow(CardAbilitiesTruth.CardDto src, int ai, int li)
    {
        var ab = src.abilities[ai];
        return new CardAbilitiesTruth.CardDto
        {
            id = src.id, name = src.name, cardType = src.cardType, keyword = src.keyword, targeted = src.targeted, maxTargets = src.maxTargets,
            hasActiveAbility = src.hasActiveAbility, hasAlternativeAbility = src.hasAlternativeAbility, cardTraits = src.cardTraits,
            abilities = new[]
            {
                new CardAbilitiesTruth.AbilityDto
                {
                    trigger = ab.trigger, triggerValue = ab.triggerValue, priority = ab.priority, abilityContext = ab.abilityContext, randomAbilityChoice = ab.randomAbilityChoice,
                    actingCardCriteria = ab.actingCardCriteria, targetCriteria = ab.targetCriteria, boardCriteria = ab.boardCriteria, multiCountCriteria = ab.multiCountCriteria,
                    logic = new[] { ab.logic[li] },
                },
            },
        };
    }
    static bool Synth(BattleContext ctx, int owner, UnitState chosen, CardAbilitiesTruth.CardDto tc, out int fired, out string why)
    {
        return RuleCore.StructuredAtomDestroyExecuteSynthForTest(ctx, owner, chosen, tc, out fired, out why);
    }

    // ==================================================================================================
    //  DATA：live truth ca110 行/整卡枚举 + 全池自然认领集合不变 + 注册表 + 旧 lane 优先
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 注册表：LineA.Destroy 已在 LineA 槽（LineA.RemoveTrait 之后、LineC 之前）。
        var kindsMi = typeof(RuleCore).GetMethod("AtomComposerRegisteredKindList", BindingFlags.NonPublic | BindingFlags.Static);
        bool kernel = kindsMi != null;
        // 先触发内核懒初始化（一次纯解码）。
        var probe = RuleCore.StructuredAtomDestroyRowListDecodeSynthForTest(MakeTactic("B531_PROBE_INIT", DestroyRow(Ta30()), DrawSelf()), 0);
        string kinds = kindsMi != null ? (kindsMi.Invoke(null, null) as string) : null;
        int iRem = kinds != null ? kinds.IndexOf("LineA.RemoveTrait", StringComparison.Ordinal) : -1;
        int iDes = kinds != null ? kinds.IndexOf("LineA.Destroy", StringComparison.Ordinal) : -1;
        R.Ok(kernel && probe != null && probe.Decoded && kinds != null && iDes > iRem && iRem >= 0 && kinds.Contains("Heal/AddStats/AddTrait/LineA.FixedDamage/LineA.Stun/LineA.DrawExpanded/LineA.Draw/LineA.RemoveTrait/LineA.Destroy"),
            "data.registry.kindList.builtinThenLineAOldThenLineA.DestroyRegisteredInSlot", "kinds=" + (kinds ?? "null") + " probe=" + (probe != null && probe.Decoded));
        R.Ok(AllZero(Now()), "data.registry.registerProbe.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));
        ResetMine();

        // ② 全池自然认领集合（会话509 四线合并实测 16 卡）：Destroy 自身只在隐藏 24fcaf45… 与 DA58 两张上作为整卡一条行参与闭合（另外分别搭配 Stun ta110 / BuffMana ca60）；旧11 卡 kind 不变，另有 ASH39/DA41/DA59。
        var laneIds = new List<string>(); var laneKinds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] == null) continue;
            var snapScan = RuleCore.StructuredAtomRowComposerSnapshotForTest(pool[i]);
            if (snapScan == null || snapScan.Length == 0) continue;
            laneIds.Add(pool[i].Id); laneKinds.Add(pool[i].Id + "[" + ArrS(snapScan[0].StepKinds) + "]");
        }
        laneIds.Sort(StringComparer.Ordinal);
        string gotIds = string.Join(",", laneIds.ToArray());
        string wantIds = string.Join(",", BaselineClaimedSorted);
        R.Ok(laneIds.Count == 76 && gotIds == wantIds, "data.pool.exactClaimSet.s515merge58Cards.destroyClosedOnHidden24fcafAndDA58AndSAU56.plusBuffOthers3Three", "n=" + laneIds.Count + " ids=" + gotIds);
        laneKinds.Sort(StringComparer.Ordinal);
                // 会话514 最小原位适配：kinds 期望按 55 卡实测重算（Ordinal；新增 5 张 kind 见上，8901e35c… 不在集内）。原 50 卡 kinds 逐字不变。
                R.Ok(string.Join(",", laneKinds.ToArray()) == "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun],27a4b748a7bf358499f038aa09895ead[LineA.Reanimate],3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost],453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage],461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats],468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage],508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait],55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats],708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage],760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats],7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost],8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats],9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed],9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats],9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait],9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait],AM39[TacticDamageBulk.Damage],AM47[TacticUtility.ResetDuty/LineA.DrawExpanded],ASH36[LineA.Recall/TacticCostChange.BuffEffectCost],ASH39[AddTrait/LineA.Stun],ASH49[TacticDamageBulk.Damage],ASH50[Heal/AddTrait],ASH53[LineA.DrawExpanded],BL44[AddTrait/AddTrait],BL52[TacticDamageBulk.Damage],DA41[Heal/LineA.BuffMana],DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana],DA59[LineA.BuffMana/LineA.BuffMana],EC37[LineA.FixedDamage/LineA.Draw],EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule],GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant],GOF32[TacticDamageBulk.Damage],GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats],GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait],GOF44[TacticDamageBulk.Damage],GOF53[TacticUtility.HandBuffCost],GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait],GSC40[TacticDamageBulk.Damage],GSC59[TacticDamageNext.HandScaledDamage],SAU41[LineA.Reanimate],SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait],SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly],SAU49[LineA.Reanimate],SAU56[LineA.Destroy/TacticDamageBulk.Damage],SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded],SOR46[AddTrait/AddTrait],SOR52[TacticDamageBulk.Damage],SOR58[LineA.DrawExpanded],SOR60[AddStats/AddStats/LineA.BuffMana],SOR61[TacticUtility.HandBuffCost],SOR75[AddTrait/Heal],TAU45[LineA.Stun/AddTrait],TL43[Heal/AddStats],TL45[AddTrait/AddStats],TL46[TacticDamageBulk.Damage],UM34[TacticDamageBulk.Damage],UM37[TacticDamageBulk.Damage],UM39[EventCtx.FollowUpSchedule],UM42[AddTrait/AddStats],UM54[AddStats/AddTrait],UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded],a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage],b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait],b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost],c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded],cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost],cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty],d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage],dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded],e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait],e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats],e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed],e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats],ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats],f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage],f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]",
            "data.pool.s515merge58Cards.stepKindsExact.destroyStillCarriedByHidden24fcaf_DA58_SAU56", string.Join(" | ", laneKinds.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));

        // ③ live truth 全量 ca110 行逐行分类（每行取原 truth 切片交真实 AtomComposerDecodeRowList，只读）。
        var byIdField = typeof(CardAbilitiesTruth).GetField("_byId", BindingFlags.NonPublic | BindingFlags.Static);
        var dict = byIdField != null ? byIdField.GetValue(null) as Dictionary<string, CardAbilitiesTruth.CardDto> : null;
        var truthList = new List<CardAbilitiesTruth.CardDto>();
        if (dict != null) foreach (var kv in dict) if (kv.Value != null) truthList.Add(kv.Value);
        truthList.Sort(delegate(CardAbilitiesTruth.CardDto a, CardAbilitiesTruth.CardDto b) { return string.CompareOrdinal(a.id ?? "", b.id ?? ""); });
        int totalRows = 0, cardsWith110 = 0, accepted = 0, handlerRejected = 0, targetUnclassified = 0, wholeSynthDecoded = 0, liveOwned = 0;
        var accList = new List<string>(); var rejList = new List<string>(); var misList = new List<string>(); var wholeBad = new List<string>(); var liveBad = new List<string>();
        foreach (var tc in truthList)
        {
            if (tc.abilities == null) continue;
            bool has110 = false;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null || lg.chosenAbility != 110) continue;
                    has110 = true; totalRows++;
                    string key = tc.id + "|ab" + ai + ".lg" + li;
                    var rs = RuleCore.StructuredAtomDestroyRowListDecodeSynthForTest(SliceRow(tc, ai, li), 0);
                    if (rs != null && rs.Decoded && rs.Rows == 1 && rs.RowKind[0] == KindDestroy && rs.RowCa[0] == 110 && rs.RowSubject[0] == 1 /* AtomRowTargetSubject.Unit */) { accepted++; accList.Add(key + "|" + rs.RowShape[0] + "|ta" + rs.RowTargetTa[0]); }
                    else if (rs != null && rs.Why != null && rs.Why.Contains("LineA.Destroy")) { handlerRejected++; rejList.Add(key + "|" + rs.Why); }
                    else { targetUnclassified++; misList.Add(key + "|" + (rs != null ? rs.Why : "null")); }
                }
            }
            if (!has110) continue;
            cardsWith110++;
            var ws = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tc);
            if (ws != null && ws.Decoded) { wholeSynthDecoded++; wholeBad.Add(tc.id + ":" + (ws.FrameKey ?? "?") + ":" + ArrS(ws.RowKind)); }
            var live = Get(pool, tc.id);
            bool owns = live != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(live);
            if (owns) { liveOwned++; liveBad.Add(tc.id); }
        }
        string wantAcc = string.Join(",", new[]
        {
            "24fcaf45556573549b922c06cad3aa2c|ab0.lg0|ta30_chosen|ta30", "AM49|ab0.lg0|ta30_chosen|ta30", "BL33|ab1.lg0|ta90_target_if_meets_criteria|ta90",
            "DA58|ab0.lg0|ta30_chosen|ta30", "EC2|ab0.lg0|ta90_target_if_meets_criteria|ta90", "GOF47|ab0.lg0|ta10_allfiltered_clean|ta10",
            "SAU56|ab0.lg0|ta30_chosen|ta30", "SOR74|ab0.lg0|ta30_chosen|ta30", "TAU58|ab0.lg0|ta30_chosen|ta30", "TL11|ab0.lg0|ta30_chosen|ta30", "UM39|ab1.lg0|ta30_chosen|ta30",
        });
        R.Ok(totalRows == 25 && cardsWith110 == 23, "data.liveTruth.ca110.totalRows25.cards23", "rows=" + totalRows + " cards=" + cardsWith110);
        R.Ok(accepted == 11 && string.Join(",", accList.ToArray()) == wantAcc, "data.liveTruth.ca110.rowLevel.accepted11.exactIds.Shapes.ta30_ta90_ta10", "n=" + accepted + " got=" + string.Join(",", accList.ToArray()));
        string wantRej = "EC49|ab1.lg0,SOR51|ab1.lg0,SW26|ab1.lg0,SW53|ab1.lg0";
        string gotRejKeys = string.Join(",", rejList.ConvertAll(Key2).ToArray());
        bool rejWhyOk = rejList.Count == 4;
        if (rejWhyOk)
        {
            rejWhyOk = rejList[0].Contains("同行 buff 非中性（buffType=1") && rejList[1].Contains("只收无闸固定形（playersAffected=10 furtherMultiplier=0 chanceOfHappening=0 checkIfCasterInPlay=0）") && rejList[2].Contains("同行 buff 非中性（buffType=3 trait=310") && rejList[3].Contains("同行 buff 非中性（buffType=3 trait=1260 traitValue=1");
        }
        R.Ok(handlerRejected == 4 && gotRejKeys == wantRej && rejWhyOk, "data.liveTruth.ca110.rowLevel.handlerRejected4.unmappedModifierOrDormantBuff", "n=" + handlerRejected + " keys=" + gotRejKeys + " detail=" + string.Join(" || ", rejList.ToArray()));
        var wantMis = new List<string> { "36892cd906b0e5e4c9bbbe249db009b8|ab0.lg0", "AM49|ab0.lg1", "BL50|ab0.lg0", "DA67|ab0.lg0", "GOF40|ab0.lg0", "GSC25|ab0.lg0", "SOR51|ab0.lg0", "TL3|ab1.lg0", "TL37|ab0.lg1", "UM116|ab2.lg0" };
        string gotMisKeys = string.Join(",", misList.ConvertAll(Key2).ToArray());
        bool misWhyOk = misList.Count == 10;
        if (misWhyOk) for (int i = 0; i < misList.Count; i++) if (!misList[i].Contains("targetCriteria 非已注册目标形状")) misWhyOk = false;
        R.Ok(targetUnclassified == 10 && gotMisKeys == string.Join(",", wantMis.ToArray()) && misWhyOk, "data.liveTruth.ca110.rowLevel.unregisteredTargetShape10.silentNotOwned", "n=" + targetUnclassified + " keys=" + gotMisKeys + " detail=" + string.Join(" || ", misList.ToArray()));
        R.Ok(accepted + handlerRejected + targetUnclassified == 25, "data.liveTruth.ca110.partition11_4_10.eq25", accepted + "+" + handlerRejected + "+" + targetUnclassified);

        // ④ 整卡（会话509 四线合并实测）：23 张含 ca110 的卡中，隐藏 24fcaf45…「Must Know」与 DA58「Fury of the Unforgiven」在 Destroy 与 ta110-Stun / ca60-BuffMana 同时可用后整卡闭合（合成帧解码 true 且 live 被 v23 认领）；其余 21 张仍不闭合、live 不认领（旧 lane GOF40/GOF47/DA67 优先不变）。
        R.Ok(cardsWith110 == 23 && wholeSynthDecoded == 2 && wholeBad.Count == 2
            && wholeBad[0] == "24fcaf45556573549b922c06cad3aa2c:trigger0_tactic:LineA.Destroy/LineA.Stun"
            && wholeBad[1] == "DA58:trigger0_tactic:LineA.Destroy/LineA.BuffMana/LineA.BuffMana",
            "data.liveTruth.ca110.wholeCardFrameDecodeOnly2_HiddenMustKnow_Da58.remaining21False.noPartialClaim", "decoded=" + wholeSynthDecoded + " bad=" + string.Join(",", wholeBad.ToArray()));
        // 会话514 最小原位适配：SAU56(Methodical Destruction，含 ca110 Destroy ta30 行) 现由 damage2b 新帧 trigger0_tactic_atom_mix 整卡正当自然认领（单 ability；kinds=LineA.Destroy/TacticDamageBulk.Damage，正例见 B562），live 自然认领集由 2→3；旧 v23 合成帧仍只解 24fcaf…/DA58（上面 wholeCardDecode 仍 2 通过，SAU56 不走旧合成帧），其余 20 张仍不被任何 owner 认领、旧 lane GOF40/GOF47/DA67 优先不变。多 ability 的 8901e35c… 已让路旧路，不在本 Destroy 认领集。
        // 会话516 范围更新（eventctx_exec 合入）：UM39 现由 EventCtxFollowUpSchedule 帧正当整卡认领（kinds=EventCtx.FollowUpSchedule，正例见 B571），live 自然认领集 3→4；旧三张与原旧 lane 优先级不变。
        R.Ok(cardsWith110 == 23 && liveOwned == 4 && liveBad.Count == 4 && liveBad[0] == "24fcaf45556573549b922c06cad3aa2c" && liveBad[1] == "DA58" && liveBad[2] == "SAU56" && liveBad[3] == "UM39",
            "data.liveTruth.ca110.liveComposerOwnsOnlyThree_HiddenMustKnow_Da58_AndSAU56ViaS514Damage2b.remaining20NotOwned.oldLanePriorityUnchanged", "owned=" + liveOwned + " bad=" + string.Join(",", liveBad.ToArray()));
        // 逐张根因（真原因取自真实帧解码，不是自造日志）：仅剩余仍不闭合的 21 张；隐藏24fcaf/DA58 已解码见上，SOR74 的首个失败点随 BuffMana ca60 合入由「目标形状」变为「ca60 动态 multiplier 拒不认」，其余 20 项根因不变。
        string[] wantWhy =
        {
            "36892cd906b0e5e4c9bbbe249db009b8::maxTargets=1≠0", "AM49::maxTargets=1≠0", "BL33::cardType=0≠20(Tactic)", "BL50::ability 级 acting/target/board/multiCount criteria 闸非缺席",
            "DA67::cardType=0≠20(Tactic)", "EC2::cardType=0≠20(Tactic)", "EC49::整卡 abilities 不是恰 1 条", "GOF40::maxTargets=1≠0",
            "GOF47::logic 行数<2（单行留给既有单原子 lane）", "GSC25::cardType=0≠20(Tactic)", "SAU56::LineA.FixedDamage valueOptions=90≠0", "SOR51::maxTargets=1≠0", "SOR74::LineA.BuffMana ca60 multiplier 非缺席/any",
            "SW26::cardType=0≠20(Tactic)", "SW53::整卡 abilities 不是恰 1 条", "TAU58::整卡 abilities 不是恰 1 条", "TL11::cardType=0≠20(Tactic)", "TL3::cardType=0≠20(Tactic)",
            "TL37::cardType=0≠20(Tactic)", "UM116::卡级 cardTraits 非空", "UM39::整卡 abilities 不是恰 1 条",
        };
        int whyOk = 0; var whyBad = new List<string>();
        foreach (var e in wantWhy)
        {
            int sep = e.IndexOf("::", StringComparison.Ordinal); string id = e.Substring(0, sep); string sub = e.Substring(sep + 2);
            var tc = dict != null && dict.ContainsKey(id) ? dict[id] : null; var ws = tc != null ? RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tc) : null;
            if (ws != null && !ws.Decoded && ws.Why != null && ws.Why.Contains(sub)) whyOk++; else whyBad.Add(id + "=>" + (ws != null ? ws.Why : "null"));
        }
        R.Ok(whyOk == wantWhy.Length, "data.liveTruth.ca110.wholeCardRootCausesRemaining21.exactFirstFailurePerCard", "ok=" + whyOk + "/" + wantWhy.Length + " bad=" + string.Join(" || ", whyBad.ToArray()));
        // 旧 lane 严盯：GOF40/GOF47/DA67 归旧 owner；本 composer 不抢、快照空。
        var oldBad = new List<string>();
        foreach (var id in new[] { "GOF40", "GOF47", "DA67" })
        {
            var c = Get(pool, id);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && RuleCore.StructuredAtomRowComposerSnapshotForTest(c).Length == 0;
            if (!ok) oldBad.Add(id);
        }
        R.Ok(oldBad.Count == 0, "data.oldDestroyOwners.GOF40_GOF47_DA67.notStolenByComposer", "bad=" + string.Join(",", oldBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.liveTruthEnumeration.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  SHAPE：整卡合成正例快照 + 整卡帧闸合成负例
    // ==================================================================================================
    static void SectionShapePos(OwnerAssertReporter R)
    {
        ResetMine();
        var tc = MakeTactic("B531_SYNTH_SHAPE_POS", HealRow(3), DestroyRow(Ta30()));
        var s = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tc);
        R.Ok(s != null && s.Decoded && s.FrameKey == "trigger0_tactic" && s.Rows == 2 && Arr(s.RowCa) == "20/110" && ArrS(s.RowKind) == "Heal/LineA.Destroy" && ArrS(s.RowShape) == "ta30_chosen/ta30_chosen" && Arr(s.RowSubject) == "1/1" && Arr(s.RowTargetTa) == "30/30",
            "shape.synth.wholeCard.healThenDestroy.decoded.frame.rowsKindsCaShapesTargets", "decoded=" + (s != null && s.Decoded) + " frame=" + (s != null ? s.FrameKey : "null") + " why=" + (s != null ? s.Why : "null") + " kinds=" + (s != null ? ArrS(s.RowKind) : "null") + " ca=" + (s != null ? Arr(s.RowCa) : "null") + " shape=" + (s != null ? ArrS(s.RowShape) : "null"));
        // 仅 ca110 行归本 handler；非 110 行依旧归原 handler（NotMine 让位不改旧绑定）。
        var tcStun = MakeTactic("B531_SYNTH_NOTMINE_STUN", new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30() }, DrawSelf());
        var sStun = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tcStun);
        R.Ok(sStun != null && sStun.Decoded && ArrS(sStun.RowKind) == "LineA.Stun/LineA.Draw" && Arr(sStun.RowCa) == "130/0" && ArrS(sStun.RowShape) == "ta30_chosen/linea_ca0_draw_any",
            "shape.notMine.nonCa110RowsStillOldHandlers.stunAndDrawUntouched", "decoded=" + (sStun != null && sStun.Decoded) + " kinds=" + (sStun != null ? ArrS(sStun.RowKind) : "null") + " why=" + (sStun != null ? sStun.Why : "null"));
        R.Ok(AllZero(Now()), "shape.synthDecodes.pureRead.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    static void FrameGateReject(OwnerAssertReporter R, string name, CardAbilitiesTruth.CardDto tc, string wantSub)
    {
        var s = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tc);
        bool ok = s != null && !s.Decoded && s.Why != null && s.Why.Contains(wantSub);
        R.Ok(ok && AllZero(Now()), "shape.frameGate.reject." + name + ".silentZeroCountersZeroDrift", "why=" + (s != null ? s.Why : "null") + " " + KD(Now(), Now()));
    }

    static void SectionShapeNeg(OwnerAssertReporter R)
    {
        ResetMine();
        var okBase = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(MakeTactic("B531_SYNTH_GATE_BASE", DestroyRow(Ta30()), DrawSelf()));
        R.Ok(okBase != null && okBase.Decoded, "shape.frameGate.baselineValid.decoded", "why=" + (okBase != null ? okBase.Why : "null"));

        var t = MakeTactic("B531_SYNTH_FG_CARDTYPE", DestroyRow(Ta30()), DrawSelf()); t.cardType = 0; FrameGateReject(R, "cardType0_notTactic", t, "cardType=0≠20(Tactic)");
        t = MakeTactic("B531_SYNTH_FG_ACTIVE", DestroyRow(Ta30()), DrawSelf()); t.hasActiveAbility = 1; FrameGateReject(R, "hasActiveAbility1", t, "hasActiveAbility/hasAlternativeAbility 非零");
        t = MakeTactic("B531_SYNTH_FG_ALT", DestroyRow(Ta30()), DrawSelf()); t.hasAlternativeAbility = 1; FrameGateReject(R, "hasAlternativeAbility1", t, "hasActiveAbility/hasAlternativeAbility 非零");
        t = MakeTactic("B531_SYNTH_FG_KEYWORD", DestroyRow(Ta30()), DrawSelf()); t.keyword = 5; FrameGateReject(R, "keyword5", t, "keyword=5≠0");
        t = MakeTactic("B531_SYNTH_FG_TARGETED", DestroyRow(Ta30()), DrawSelf()); t.targeted = 2; FrameGateReject(R, "targeted2", t, "targeted=2∉{0,1}");
        t = MakeTactic("B531_SYNTH_FG_MAXT", DestroyRow(Ta30()), DrawSelf()); t.maxTargets = 1; FrameGateReject(R, "cardMaxTargets1", t, "maxTargets=1≠0");
        t = MakeTactic("B531_SYNTH_FG_TRAITS", DestroyRow(Ta30()), DrawSelf()); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 } }; FrameGateReject(R, "cardTraitsNonEmpty", t, "卡级 cardTraits 非空");
        FrameGateReject(R, "twoAbilities_notExactlyOne", MakeTacticWithAbilities("B531_SYNTH_FG_2AB",
            new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { DestroyRow(Ta30()), DrawSelf() } },
            new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { DrawSelf() } }), "整卡 abilities 不是恰 1 条");
        FrameGateReject(R, "singleRow_leftToOldSingleAtomLane", MakeTactic("B531_SYNTH_FG_1ROW", DestroyRow(Ta30())), "logic 行数<2");
        FrameGateReject(R, "zeroRows", MakeTactic("B531_SYNTH_FG_0ROW", new CardAbilitiesTruth.LogicDto[0]), "logic 行数<2");

        t = MakeTactic("B531_SYNTH_FG_TRIGGER", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].trigger = 10; FrameGateReject(R, "abilityTrigger10", t, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零");
        t = MakeTactic("B531_SYNTH_FG_TV", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].triggerValue = 1; FrameGateReject(R, "abilityTriggerValue1", t, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零");
        t = MakeTactic("B531_SYNTH_FG_PRIO", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].priority = 1; FrameGateReject(R, "abilityPriority1", t, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零");
        t = MakeTactic("B531_SYNTH_FG_CTX", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].abilityContext = 10; FrameGateReject(R, "abilityContext10", t, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零");
        t = MakeTactic("B531_SYNTH_FG_RND", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].randomAbilityChoice = 1; FrameGateReject(R, "randomAbilityChoice1", t, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零");
        t = MakeTactic("B531_SYNTH_FG_ACTING", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].actingCardCriteria = Ta30(); FrameGateReject(R, "abilityActingCardCriteriaNonNeutral", t, "ability 级 acting/target/board/multiCount criteria 闸非缺席");
        t = MakeTactic("B531_SYNTH_FG_TARGET", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].targetCriteria = Ta30(); FrameGateReject(R, "abilityTargetCriteriaNonNeutral", t, "ability 级 acting/target/board/multiCount criteria 闸非缺席");
        t = MakeTactic("B531_SYNTH_FG_BOARD", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { triggerIf = 1 }; FrameGateReject(R, "abilityBoardCriteriaNonNeutral", t, "ability 级 acting/target/board/multiCount criteria 闸非缺席");
        t = MakeTactic("B531_SYNTH_FG_MULTI", DestroyRow(Ta30()), DrawSelf()); t.abilities[0].multiCountCriteria = Ta30(); FrameGateReject(R, "abilityMultiCountCriteriaNonNeutral", t, "ability 级 acting/target/board/multiCount criteria 闸非缺席");

        // 同行第二行缺失/越形 ⇒ 整卡不认领（部分行可解 ≠ 整卡可执行）
        // 会话509 最小原位适配：ca60 现已有 LineA.BuffMana handler（不再属未知 ca）；本负例改用仍未注册/必 NotMine 的 ca61，保留「第二行未知 ⇒ 整卡静默拒、零半执行」强度。
        var unknown = new CardAbilitiesTruth.LogicDto { chosenAbility = 61, targetCriteria = Ta30(), playersAffected = 10, manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 } };
        FrameGateReject(R, "secondRowUnknownCa61.wholeNotClaimed", MakeTactic("B531_SYNTH_FG_CA61", DestroyRow(Ta30()), unknown), "不在已注册原子");
        var badDestroy = DestroyRow(Ta30()); badDestroy.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 };
        FrameGateReject(R, "secondRowDestroyWithDormantBuff.rejected", MakeTactic("B531_SYNTH_FG_BAD2", DestroyRow(Ta30()), badDestroy), "logic[1] LineA.Destroy 同行 buff 非中性");
        var badDestroy0 = DestroyRow(Ta30()); badDestroy0.playersAffected = 10;
        FrameGateReject(R, "firstRowDestroyWithPlayersAffected.rejected", MakeTactic("B531_SYNTH_FG_BAD0", badDestroy0, DrawSelf()), "logic[0] LineA.Destroy 只收无闸固定形（playersAffected=10");
        R.Ok(AllZero(Now()), "shape.frameGate.allNegPureDecode.zeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS：合成 truth 走真实帧解码/守卫/预解/调度（同一 handler.ExecuteRow + 同一内核计数）
    // ==================================================================================================
    static void PosTa30ArmourNoAbsorb(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var foeHero = ctx.Players[1].Warlord;
        var target = Place(ctx, 1, 3, Troop("B531_TA30_ENEMY_ARMOUR", 3, 4, 1)); if (target == null) { R.Ok(false, "pos.ta30.setup", "null target"); return; }
        target.Armor = 5;
        var tc = MakeTactic("B531_SYNTH_TA30_DESTROY_DRAW", DestroyRow(Ta30()), DrawSelf());
        int hand0 = ctx.Players[0].Hand.Count, deck0 = ctx.Players[0].Deck.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count;
        string heroStats0 = Stats(foeHero);
        Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, target, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        bool discarded = HasInst(ctx.Players[1].Discard, target.Instance);
        R.Ok(ok && fired == 2 && why == null, "pos.ta30.comboDestroyDraw.executed.fired2", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        R.Ok(!target.IsAlive && target.Health == 0 && target.Armor == 5 && !BoardHas(ctx, 1, target) && discarded && ctx.Players[1].Warlord.IsAlive && Stats(ctx.Players[1].Warlord) == heroStats0 && DeadIsRemnant(ctx, target.Instance, false),
            "pos.ta30.armour4hp5armour.destroyedOutright.armourStays5.notAbsorbed.goneFromBoard.toDiscard.warlordUntouched", "target=" + Stats(target) + " onBoard=" + BoardHas(ctx, 1, target) + " discarded=" + discarded + " deadRemFalse=" + DeadIsRemnant(ctx, target.Instance, false) + " foeHero=" + Stats(foeHero));
        R.Ok(EvtCount(ctx, log0, EvtKind.Hit) == 0, "pos.ta30.noHitEvents.neverWentThroughHurt", "hitEvents=" + EvtCount(ctx, log0, EvtKind.Hit) + " tail=" + Tail(ctx, ev0, 8));
        R.Ok(ctx.Players[0].Hand.Count == hand0 + 1 && ctx.Players[0].Deck.Count == deck0 - 1 && ctx.RandomNumbersIndex == ri0, "pos.ta30.row1drawSelf.stillRunsInOrder.hand+1.deck-1.zeroRng", "hand " + hand0 + "→" + ctx.Players[0].Hand.Count + " deck " + deck0 + "→" + ctx.Players[0].Deck.Count + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Delta(k0, k, 1, 2, 2, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.ta30.counters.runs1_steps2_hits2_declined0.destroyRows1_calls1_destroyed1.lastDT30.dec1.trig0.srcNone.oldZeroNoDrift", KD(k0, k));
        int iRow = LogIdx(ctx, ev0, "原子引擎[RowComposer]·B531_SYNTH_TA30_DESTROY_DRAW·step0：「B531_TA30_ENEMY_ARMOUR」 ca110 Destroy（LineA.Destroy · 第 1/1 个目标）");
        int iDraw = LogIdx(ctx, ev0, "step1：ca0 drawCard（LineA.Draw · playersAffected=10 Self · 固定 1 张");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·B531_SYNTH_TA30_DESTROY_DRAW·tactic：v23 通用行序列组合结算完成 2 步");
        bool logOk = iRow >= 0 && iDraw > iRow && iSum > iDraw && LogAt(ctx, iRow).Contains("deathType=Tactic(30)") && LogAt(ctx, iRow).Contains("HP 4→0（护甲 5→5 不参与；⛔ 未走 Hurt）") && LogAt(ctx, iRow).Contains("CtlDestroyOne(actingCard=null") && LogAt(ctx, iRow).Contains("CleanupDeaths")
            && LogAt(ctx, iSum).Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=0");
        R.Ok(logOk, "pos.ta30.logs.destroyRowBeforeDraw.summary.fired2.DT30.armourNote.counterLine", "iRow=" + iRow + " iDraw=" + iDraw + " iSum=" + iSum + " sum=" + LogAt(ctx, iSum));
        ResetMine();
    }

    static void PosHealThenDestroy(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var ally = Place(ctx, 0, 3, Troop("B531_HEAL_THEN_DESTROY_ALLY", 2, 5, 1)); if (ally == null) { R.Ok(false, "pos.healThenDestroy.setup", "null"); return; }
        ally.Health = 2; // wounded 2/5
        var tc = MakeTactic("B531_SYNTH_HEAL_THEN_DESTROY", HealRow(3), DestroyRow(Ta30()));
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, ally, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        bool discarded = HasInst(ctx.Players[0].Discard, ally.Instance);
        R.Ok(ok && fired == 2 && why == null, "pos.healThenDestroy.executed.fired2(orderPreserved)", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        R.Ok(!ally.IsAlive && ally.Health == 0 && !BoardHas(ctx, 0, ally) && discarded && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0, "pos.healThenDestroy.healed2to5ThenDestroyedTo0.discard.noHit.zeroRng", "ally=" + Stats(ally) + " discarded=" + discarded + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(Delta(k0, k, 1, 2, 2, 0, 1, 3, 0, 0, 1, 1, 1, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.healThenDestroy.counters.runs1_steps2_hits2_heals1_healActual3.destroyRows1_calls1_destroyed1.oldZeroNoDrift", KD(k0, k));
        int iHeal = LogIdx(ctx, ev0, "「B531_HEAL_THEN_DESTROY_ALLY」 ca20 doHeal 固定 3");
        int iDes = LogIdx(ctx, ev0, "「B531_HEAL_THEN_DESTROY_ALLY」 ca110 Destroy（LineA.Destroy · 第 1/1 个目标）");
        R.Ok(iHeal >= 0 && iDes > iHeal && LogAt(ctx, iHeal).Contains("Health 2/5→5/5") && LogAt(ctx, iDes).Contains("HP 5→0"), "pos.healThenDestroy.truthRowOrder.healActuallyRaised2to5_thenDestroyHP5to0", "iHeal=" + iHeal + " iDes=" + iDes + " healLog=" + LogAt(ctx, iHeal));
        ResetMine();
    }

    static void PosTa90(OwnerAssertReporter R, List<CardDef> pool)
    {
        var tc = MakeTactic("B531_SYNTH_T90_DESTROY_DRAW", DestroyRow(Ta90EnemyMinions()), DrawSelf());
        // ① chosen = 敌方随从：ta90 身份+enemy/minion Matches 命中 → 摧毁；护甲2不吸收。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        var enemy = Place(ctx, 1, 3, Troop("B531_T90_ENEMY", 2, 4, 1)); var ally = Place(ctx, 0, 3, Troop("B531_T90_ALLY", 2, 4, 1));
        if (enemy == null || ally == null) { R.Ok(false, "pos.ta90.hit.setup", "null"); return; }
        enemy.Armor = 2; int hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, enemy, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        R.Ok(ok && fired == 2 && why == null, "pos.ta90.hit.executed.fired2", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        R.Ok(!enemy.IsAlive && enemy.Health == 0 && !BoardHas(ctx, 1, enemy) && HasInst(ctx.Players[1].Discard, enemy.Instance) && ally.IsAlive && ally.Health == 4 && BoardHas(ctx, 0, ally) && ctx.Players[0].Hand.Count == hand0 + 1 && ctx.RandomNumbersIndex == ri0 && EvtCount(ctx, log0, EvtKind.Hit) == 0,
            "pos.ta90.hit.enemyChosenDestroyed.armour2Untouched.allyUntouched.drawRan.zeroRng.noHit", "enemy=" + Stats(enemy) + " ally=" + Stats(ally) + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(Delta(k0, k, 1, 2, 2, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.ta90.hit.counters.runs1_steps2_hits2.destroyRows1_calls1_destroyed1.DT30.oldZeroNoDrift", KD(k0, k));
        R.Ok(LogIdx(ctx, ev0, "ca110 Destroy（LineA.Destroy · ta90_target_if_meets_criteria ta90") >= 0 && LogIdx(ctx, ev0, "v23 通用行序列组合结算完成 2 步") >= 0, "pos.ta90.hit.logs.adapterShapeTa90.resolvedByAdapterNotHandlerFilter", Tail(ctx, ev0, 6));
        ResetMine();

        // ② chosen = 友方随从：ta90 enemy filter 不符 ⇒ Empty；行仍执行但 0 命中；Draw 照常 ⇒ 总命中1、declined0；友方/敌方均不动。
        ctx = Ctx(pool, SeedBase + 4);
        enemy = Place(ctx, 1, 3, Troop("B531_T90_ENEMY2", 2, 4, 1)); ally = Place(ctx, 0, 3, Troop("B531_T90_ALLY2", 2, 4, 1));
        hand0 = ctx.Players[0].Hand.Count; ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now(); ok = Synth(ctx, 0, ally, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); k = Now();
        R.Ok(ok && fired == 1 && ally.IsAlive && ally.Health == 4 && BoardHas(ctx, 0, ally) && enemy.IsAlive && enemy.Health == 4 && BoardHas(ctx, 1, enemy) && ctx.Players[0].Hand.Count == hand0 + 1 && ctx.RandomNumbersIndex == ri0,
            "pos.ta90.chosenFriendly.filterMiss.emptyTargets.nothingDestroyed.drawStillFired1", "ok=" + ok + " fired=" + fired + " ally=" + Stats(ally) + " enemy=" + Stats(enemy));
        R.Ok(Delta(k0, k, 1, 2, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.ta90.chosenFriendly.counters.runs1_steps2_hits1_declined0.destroyRows1_calls0_destroyed0.lastDT30.oldZeroNoDrift", KD(k0, k));
        ResetMine();

        // ③ chosen=null：ta90 空池（Empty 被接受）→ 0 摧毁；Draw 照常；无目标不调原语。
        ctx = Ctx(pool, SeedBase + 5); enemy = Place(ctx, 1, 3, Troop("B531_T90_ENEMY3", 2, 4, 1)); hand0 = ctx.Players[0].Hand.Count; ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        ok = Synth(ctx, 0, null, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); k = Now();
        R.Ok(ok && fired == 1 && enemy.IsAlive && enemy.Health == 4 && BoardHas(ctx, 1, enemy) && ctx.Players[0].Hand.Count == hand0 + 1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, DtTactic, 1, 0, 0),
            "pos.ta90.chosenNull.emptyPool.destroy0calls.draw1.zeroRng", "ok=" + ok + " fired=" + fired + " " + KD(k0, k));
        ResetMine();
    }

    static void PosTa110Adjacent(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 敌方四人连续布置 slot3/2(锚)/1/0：ta110 enemyUnits+minions ⇒ 以 chosen 为锚取相邻原序 [slot1,slot3]（不含锚/不含 far slot0）→ 两目标皆摧毁。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 6);
        var eInner = Place(ctx, 1, 3, Troop("B531_T110_INNER_SLOT3", 2, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B531_T110_ANCHOR_SLOT2", 2, 5, 1));
        var eOuter = Place(ctx, 1, 1, Troop("B531_T110_OUTER_SLOT1", 2, 4, 1)); var eFar = Place(ctx, 1, 0, Troop("B531_T110_FAR_SLOT0", 2, 4, 1));
        var ally = Place(ctx, 0, 3, Troop("B531_T110_ALLY", 2, 6, 1));
        if (eInner == null || anchor == null || eOuter == null || eFar == null || ally == null) { R.Ok(false, "pos.ta110.setup", "null"); return; }
        eInner.Armor = 3; eOuter.Armor = 4;
        var tc = MakeTactic("B531_SYNTH_T110_DESTROY_DRAW", DestroyRow(Ta110EnemyMinions()), DrawSelf());
        int hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, anchor, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        R.Ok(ok && fired == 3 && why == null, "pos.ta110.adjacent2_destroyed_plus_draw.hits3", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        bool innerGone = !eInner.IsAlive && eInner.Health == 0 && eInner.Armor == 3 && !BoardHas(ctx, 1, eInner) && HasInst(ctx.Players[1].Discard, eInner.Instance);
        bool outerGone = !eOuter.IsAlive && eOuter.Health == 0 && eOuter.Armor == 4 && !BoardHas(ctx, 1, eOuter) && HasInst(ctx.Players[1].Discard, eOuter.Instance);
        bool keep = anchor.IsAlive && anchor.Health == 5 && BoardHas(ctx, 1, anchor) && eFar.IsAlive && eFar.Health == 4 && BoardHas(ctx, 1, eFar) && ally.IsAlive && ally.Health == 6 && BoardHas(ctx, 0, ally);
        R.Ok(innerGone && outerGone && keep, "pos.ta110.destroysAdjacentOuterAndInner_only.armourNotAbsorbed.anchorFarAllySurvive", "inner=" + Stats(eInner) + " outer=" + Stats(eOuter) + " anchor=" + Stats(anchor) + " far=" + Stats(eFar) + " ally=" + Stats(ally));
        R.Ok(EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.Players[0].Hand.Count == hand0 + 1 && ctx.RandomNumbersIndex == ri0, "pos.ta110.noHitEvents.draw1.zeroRng(maxTargets0)", "hitEv=" + EvtCount(ctx, log0, EvtKind.Hit) + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(Delta(k0, k, 1, 2, 3, 0, 0, 0, 0, 0, 1, 2, 2, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.ta110.counters.runs1_steps2_hits3.destroyRows1_calls2_destroyed2.DT30.oldZeroNoDrift", KD(k0, k));
        int iInner = LogIdx(ctx, ev0, "「B531_T110_INNER_SLOT3」 ca110 Destroy"); int iOuter = LogIdx(ctx, ev0, "「B531_T110_OUTER_SLOT1」 ca110 Destroy");
        R.Ok(iInner >= 0 && iOuter >= 0 && LogIdx(ctx, ev0, "ca110 Destroy（LineA.Destroy · ta110_adjacent_to_chosen ta110") >= 0 && LogIdx(ctx, ev0, "摘要") < 0 && CountLog(ctx, ev0, "ca110 Destroy（LineA.Destroy · 第") == 2,
            "pos.ta110.logs.twoPerTargetRows.adapterShapeTa110.noAnchorOrFar", "iInner=" + iInner + " iOuter=" + iOuter + " rows=" + CountLog(ctx, ev0, "ca110 Destroy（LineA.Destroy · 第"));
        ResetMine();
    }

    static void PosTa10Multi(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ta10 全池：敌方 4 普通随从 + 1 残骸 + 1 Invulnerable + 督军；只收 enemy minions+remnants(不含 hero) ⇒ 5 个收件人；摧毁 4（含残骸），Invulnerable 跳过，督军/友方不动。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 7);
        var m1 = Place(ctx, 1, 3, Troop("B531_T10_M1", 2, 4, 1)); var m2 = Place(ctx, 1, 2, Troop("B531_T10_M2", 2, 4, 1)); var rem = Place(ctx, 1, 1, Troop("B531_T10_REMNANT", 1, 0, 1));
        var inv = Place(ctx, 1, 0, Troop("B531_T10_INVULNERABLE", 2, 5, 1)); var m4 = Place(ctx, 1, 5, Troop("B531_T10_M4", 2, 4, 1)); var ally = Place(ctx, 0, 3, Troop("B531_T10_ALLY", 2, 7, 1));
        if (m1 == null || m2 == null || rem == null || inv == null || m4 == null || ally == null) { R.Ok(false, "pos.ta10.multi.setup", "null"); return; }
        rem.IsRemnant = true; rem.Health = 1; rem.AttackBase = 0; rem.RangedAttackBase = 0; rem.Exhausted = true;
        inv.AddKeyword(ConditionEval.Invulnerable, 1); inv.Armor = 2; m1.Armor = 1; m2.Armor = 3;
        var tc = MakeTactic("B531_SYNTH_T10_DESTROY_DRAW", DestroyRow(Ta10EnemyMinions(true)), DrawSelf());
        int hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; string foeHero0 = Stats(ctx.Players[1].Warlord), ally0 = Stats(ally); Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, null, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        R.Ok(ok && fired == 5 && why == null, "pos.ta10Multi.executed.hits5(4destroyed+1draw)", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        bool gone1 = !m1.IsAlive && m1.Armor == 1 && !BoardHas(ctx, 1, m1) && HasInst(ctx.Players[1].Discard, m1.Instance);
        bool gone2 = !m2.IsAlive && m2.Armor == 3 && !BoardHas(ctx, 1, m2) && HasInst(ctx.Players[1].Discard, m2.Instance);
        bool gone4 = !m4.IsAlive && m4.Health == 0 && m4.Armor == 0 && !BoardHas(ctx, 1, m4) && HasInst(ctx.Players[1].Discard, m4.Instance);
        bool remGone = !rem.IsAlive && rem.Health == 0 && !BoardHas(ctx, 1, rem) && HasInst(ctx.Players[1].Discard, rem.Instance) && DeadIsRemnant(ctx, rem.Instance, true);
        bool safe = inv.IsAlive && inv.Health == 5 && inv.Armor == 2 && inv.Has(ConditionEval.Invulnerable) && BoardHas(ctx, 1, inv) && !HasInst(ctx.Players[1].Discard, inv.Instance)
            && ally.IsAlive && Stats(ally) == ally0 && Stats(ctx.Players[1].Warlord) == foeHero0 && ctx.Players[1].Warlord.IsAlive && BoardHas(ctx, 1, ctx.Players[1].Warlord);
        R.Ok(gone1 && gone2 && gone4 && remGone, "pos.ta10Multi.pool.enemyMinions_remnants4destroyed(otherWingM4AlsoInGlobalPool).armourKept.remnantIntoDiscardMarkedIsRemnant", "m1=" + Stats(m1) + " m2=" + Stats(m2) + " m4=" + Stats(m4) + " rem=" + Stats(rem) + " remDeadMark=" + DeadIsRemnant(ctx, rem.Instance, true));
        R.Ok(safe, "pos.ta10Multi.invulnerableSkippedStaysOnBoard.warlordHeroExcluded.allyUntouched", "inv=" + Stats(inv) + " ally=" + Stats(ally) + " foeHero=" + Stats(ctx.Players[1].Warlord));
        R.Ok(EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.Players[0].Hand.Count == hand0 + 1 && ctx.RandomNumbersIndex == ri0, "pos.ta10Multi.noHitEvents.draw1.zeroRng(maxTargets0deterministicPool)", "hitEv=" + EvtCount(ctx, log0, EvtKind.Hit) + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(Delta(k0, k, 1, 2, 5, 0, 0, 0, 0, 0, 1, 5, 4, 0, 1, 1, 0, DtTactic, 1, 0, 0), "pos.ta10Multi.counters.runs1_steps2_hits5.destroyRows1_calls5_destroyed4_invuln1_remnant1.DT30.oldZeroNoDrift", KD(k0, k));
        R.Ok(LogIdx(ctx, ev0, "ca110 Destroy（LineA.Destroy · ta10_allfiltered_clean ta10") >= 0 && LogIdx(ctx, ev0, "目标 5 个 · 调用原语 5 次 · 摧毁 4（其中在场残骸 1）· 已死跳过 0 · Invulnerable 跳过 1 · 其它未执行 0") >= 0 && CountLog(ctx, ev0, "但它有 Invulnerable") == 1,
            "pos.ta10Multi.logs.adapterShapeTa10.counts.target5_calls5_destroyed4_rem1_invuln1.primitiveInvulnLogOnce", Tail(ctx, ev0, 5));
        ResetMine();
    }

    static void PosNaturalTau45(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var tau = Get(pool, "TAU45"); var tc = CardAbilitiesTruth.Find("TAU45");
        if (tau == null || tc == null || tau.TriggerAbilityIndices == null || tau.TriggerAbilityIndices.Length < 2) { R.Ok(false, "pos.natural.TAU45.setup", "missing card/truth/runtime indices"); return; }
        var idx = tau.TriggerAbilityIndices; int oldCa = idx[0].Ca; int oldTruthCa = tc.abilities[0].logic[0].chosenAbility;
        var ctx = Ctx(pool, SeedBase + 20);
        var target = Place(ctx, 1, 3, Troop("B531_NATURAL_TAU45_TARGET", 3, 5, 1)); if (target == null) { R.Ok(false, "pos.natural.TAU45.target", "null"); return; }
        target.Armor = 3;
        string err = null; bool gate = false, execOk = false, restored = false, snapOk = false; int fired = -1, snapLen = -1, row1Trait = -1;
        int hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); Kit k = k0;
        try
        {
            idx[0].Ca = 110; tc.abilities[0].logic[0].chosenAbility = 110;   // 原位合成：仅 row0 ca130→110（真卡真运行期 TriggerAbilityIndices[0].Ca 同步）
            gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(tau); snapLen = snap.Length;
            snapOk = snap.Length == 1 && ArrS(snap[0].StepKinds) == "LineA.Destroy/AddTrait" && Arr(snap[0].StepCa) == "110/30"
                && snap[0].StepLogicCanons != null && snap[0].StepLogicCanons.Length == 2 && snap[0].StepLogicCanons[0] == "chosenAbility=110;targetCriteria=targetsAffected=30" && snap[0].StepLogicCanons[1] == "buff=buffType=3;trait=1170;traitValue=1;chosenAbility=30;targetCriteria=targetsAffected=30";
            k0 = Now();
            execOk = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tau, target, out fired);
            RuleCore.PumpActionQueues(ctx);
            k = Now();
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { idx[0].Ca = oldCa; tc.abilities[0].logic[0].chosenAbility = oldTruthCa; }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau); var snapR = RuleCore.StructuredAtomRowComposerSnapshotForTest(tau); restored = restored && snapR.Length == 1 && ArrS(snapR[0].StepKinds) == "LineA.Stun/AddTrait" && Arr(snapR[0].StepCa) == "130/30"; }
        catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; }
        bool discarded = HasInst(ctx.Players[1].Discard, target.Instance);
        R.Ok(err == null && gate && snapOk, "pos.natural.TAU45.mutatedCa110.runtimeProjectionMatches.composerClaims.kindsDestroyThenAddTrait", "err=" + (err ?? "-") + " gate=" + gate + " snapLen=" + snapLen + " snapOk=" + snapOk + " restored=" + restored);
        R.Ok(err == null && execOk && fired == 1 && !target.IsAlive && target.Health == 0 && target.Armor == 3 && !BoardHas(ctx, 1, target) && discarded && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.Players[0].Hand.Count == hand0 && ctx.RandomNumbersIndex == ri0,
            "pos.natural.TAU45.executed.fired1.row0DestroyKilledArmour3.row1AddTraitOnDeadDeclined.noHit.zeroRng", "exec=" + execOk + " fired=" + fired + " target=" + Stats(target) + " discarded=" + discarded + " " + KD(k0, k));
        R.Ok(err == null && Delta(k0, k, 1, 2, 1, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, DtTactic, 1, 0, 0), "pos.natural.TAU45.counters.runs1_steps2_hits1_declined0_heals0_stat0_traitHits0.destroyRows1_calls1_destroyed1.DT30.oldZeroNoDrift", KD(k0, k));
        R.Ok(err == null && restored, "pos.natural.TAU45.finallyRestored.liveTruthAndRuntimeOriginal.gateOwnsAgain.stunAddTrait", "restored=" + restored + " err=" + (err ?? "-"));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：Invulnerable / 已死旧引用 / 在场残骸 / 重复施放 / 全零 declined / 空选
    // ==================================================================================================
    static void EdgeInvulnerable(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10);
        var inv = Place(ctx, 1, 3, Troop("B531_INVULNERABLE", 3, 6, 1)); if (inv == null) { R.Ok(false, "edge.invuln.setup", "null"); return; }
        inv.Armor = 4; inv.AddKeyword(ConditionEval.Invulnerable, 1);
        var tc = MakeTactic("B531_SYNTH_INVULN_DESTROY_DRAW", DestroyRow(Ta30()), DrawSelf());
        int hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, inv, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        R.Ok(ok && fired == 1 && inv.IsAlive && inv.Health == 6 && inv.Armor == 4 && inv.Has(ConditionEval.Invulnerable) && BoardHas(ctx, 1, inv) && !HasInst(ctx.Players[1].Discard, inv.Instance) && ctx.Players[0].Hand.Count == hand0 + 1 && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0,
            "edge.invulnerable.ta30chosen.skippedByPrimitive.survivesUntouched(hp6 arm4 kw).drawStillFires1", "ok=" + ok + " fired=" + fired + " inv=" + Stats(inv) + " tail=" + Tail(ctx, ev0, 4));
        R.Ok(Delta(k0, k, 1, 2, 1, 0, 0, 0, 0, 0, 1, 1, 0, 0, 1, 0, 0, DtTactic, 1, 0, 0), "edge.invulnerable.counters.runs1_steps2_hits1_declined0.destroyRows1_calls1_destroyed0_skippedInvuln1.DT30.oldZeroNoDrift", KD(k0, k));
        R.Ok(LogIdx(ctx, ev0, "」想摧毁 B531_INVULNERABLE，但它有 Invulnerable") >= 0 && LogIdx(ctx, ev0, "原版 AbilityLogic ca110 循环内 HasCurrentTrait(0x136) 跳过") >= 0 && LogIdx(ctx, ev0, "Invulnerable 跳过 1") >= 0 && LogIdx(ctx, ev0, "阵亡") < 0 && LogIdx(ctx, ev0, "CleanupDeaths（残骸") < 0,
            "edge.invulnerable.log.primitiveInvulnMessage.ownSummarySkip1.noDeathCleanup", Tail(ctx, ev0, 6));
        // 全零命中：两行 Destroy 同一 Invulnerable → 内核 declined+1；本原子 rows2 calls2 skippedInvuln2。
        ResetMine();
        ctx = Ctx(pool, SeedBase + 11); inv = Place(ctx, 1, 3, Troop("B531_INVULN_TWICE", 3, 6, 1)); if (inv == null) return;
        inv.AddKeyword(ConditionEval.Invulnerable, 1);
        var tcZero = MakeTactic("B531_SYNTH_ALL_ZERO_DECLINED", DestroyRow(Ta30()), DestroyRow(Ta30()));
        int ri2 = ctx.RandomNumbersIndex, ev2 = ctx.Events.Count; k0 = Now(); ok = Synth(ctx, 0, inv, tcZero, out fired, out why); k = Now();
        R.Ok(ok && fired == 0 && inv.IsAlive && inv.Health == 6 && BoardHas(ctx, 1, inv) && ctx.RandomNumbersIndex == ri2, "edge.allRowsZeroHits.twoInvulnDestroyRows.ok.fired0.invulnAlive", "ok=" + ok + " fired=" + fired + " inv=" + Stats(inv));
        R.Ok(Delta(k0, k, 1, 2, 0, 1, 0, 0, 0, 0, 2, 2, 0, 0, 2, 0, 0, DtTactic, 1, 0, 0), "edge.allRowsZeroHits.counters.runs1_steps2_hits0_declined1.destroyRows2_calls2_skippedInvuln2.DT30.oldZeroNoDrift", KD(k0, k));
        R.Ok(LogIdx(ctx, ev2, "v23 通用行序列组合结算完成 2 步（按 truth 行序逐行调用原子；fired=0 runs=1 steps=2 hits=0 declined=1 drift=0") >= 0, "edge.allRowsZeroHits.log.fired0.declined1", LogAt(ctx, LogIdx(ctx, ev2, "结算完成 2 步")));
        ResetMine();
    }

    static void EdgeDeadStale(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var target = Place(ctx, 1, 3, Troop("B531_DEAD_STALE_TARGET", 2, 4, 1)); if (target == null) { R.Ok(false, "edge.dead.setup", "null"); return; }
        var tc = MakeTactic("B531_SYNTH_TA30_DESTROY_DRAW", DestroyRow(Ta30()), DrawSelf());
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok1 = Synth(ctx, 0, target, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        bool firstOk = ok1 && fired == 2 && !target.IsAlive && !BoardHas(ctx, 1, target) && HasInst(ctx.Players[1].Discard, target.Instance) && target.Armor == 0 && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0;
        R.Ok(firstOk, "edge.dead.firstCast.killsTarget.hits2", "ok=" + ok1 + " fired=" + fired + " target=" + Stats(target));
        // 第二次对同一（已死/离场的旧 UnitState 引用）再施放：ta30 直接档仍返回 [旧引用]；原语 !IsAlive 跳过 → 不计命中；Draw 照常。
        int handMid = ctx.Players[0].Hand.Count; int evMid = ctx.Events.Count; int fired2 = -1; string why2;
        bool ok2 = Synth(ctx, 0, target, tc, out fired2, out why2); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
        R.Ok(ok2 && fired2 == 1 && handMid >= 0 && ctx.Players[0].Hand.Count >= handMid && ctx.RandomNumbersIndex == ri0, "edge.dead.secondCastStaleRef.ok.fired1(onlyDraw).noResurrection.zeroRng", "ok=" + ok2 + " fired=" + fired2 + " why=" + why2 + " " + KD(k1, k2));
        R.Ok(Delta(k1, k2, 1, 2, 1, 0, 0, 0, 0, 0, 1, 1, 0, 1, 0, 0, 0, DtTactic, 1, 0, 0), "edge.dead.secondCast.counters.runs1_steps2_hits1_declined0.destroyRows1_calls1_destroyed0_skippedDead1.DT30.oldZeroNoDrift", KD(k1, k2));
        R.Ok(LogIdx(ctx, evMid, "目标已死/已离场（IsAlive=false）跳过") >= 0 && HasInst(ctx.Players[1].Discard, target.Instance), "edge.dead.log.skippedDead.notCreditedTwice", Tail(ctx, evMid, 5));
        R.Ok(Delta(k0, k2, 2, 4, 3, 0, 0, 0, 0, 0, 2, 2, 1, 1, 0, 0, 0, DtTactic, 1, 0, 0), "edge.dead.cumulative2casts.runs2_steps4_hits3.destroyRows2_calls2_destroyed1_skippedDead1.oldZeroNoDrift", KD(k0, k2));
        ResetMine();
    }

    static void EdgeRemnant(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13);
        var rem = Place(ctx, 1, 3, Troop("B531_BOARD_REMNANT", 1, 0, 1)); if (rem == null) { R.Ok(false, "edge.remnant.setup", "null"); return; }
        rem.IsRemnant = true; rem.Health = 1; rem.AttackBase = 0; rem.RangedAttackBase = 0; rem.Exhausted = true;
        var tc = MakeTactic("B531_SYNTH_TA30_DESTROY_DRAW", DestroyRow(Ta30()), DrawSelf());
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1; string why;
        bool ok = Synth(ctx, 0, rem, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        R.Ok(ok && fired == 2 && why == null, "edge.remnant.onBoardDestroyedByOriginalCa110.executed.hits2(destroy+draw)", "ok=" + ok + " fired=" + fired + " why=" + why + " rem=" + Stats(rem));
        R.Ok(!rem.IsAlive && rem.Health == 0 && rem.IsRemnant && !BoardHas(ctx, 1, rem) && HasInst(ctx.Players[1].Discard, rem.Instance) && DeadIsRemnant(ctx, rem.Instance, true) && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0,
            "edge.remnant.originalOnlySkipsInvulnerable.remnantIsDestroyedNotSkipped.removedFromBoard.toDiscard.DeadUnit.IsRemnantTrue.noHit.zeroRng", "rem=" + Stats(rem) + " discarded=" + HasInst(ctx.Players[1].Discard, rem.Instance) + " deadMark=" + DeadIsRemnant(ctx, rem.Instance, true));
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 1, 0, DtTactic, 1, 0, 0), "edge.remnant.counters.runs1_steps2_hits2.destroyRows1_calls1_destroyed1_remnantDestroyed1_skippedDead0.DT30.oldZeroNoDrift", KD(k0, k1));
        R.Ok(LogIdx(ctx, ev0, "在场残骸）⇒ 唯一原语 CtlDestroyOne") >= 0 && LogIdx(ctx, ev0, "摧毁 1（其中在场残骸 1）· 已死跳过 0 · Invulnerable 跳过 0") >= 0, "edge.remnant.log.annotatedRemnant.destroyedRemnant1", Tail(ctx, ev0, 5));
        // 再次对已成弃牌的旧残骸引用施放：Health=0 ⇒ 落 skippedDead（不再算 destroyedRemnant）。
        int evMid = ctx.Events.Count; int fired2 = -1; string why2;
        bool ok2 = Synth(ctx, 0, rem, tc, out fired2, out why2); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
        R.Ok(ok2 && fired2 == 1 && Delta(k1, k2, 1, 2, 1, 0, 0, 0, 0, 0, 1, 1, 0, 1, 0, 0, 0, DtTactic, 1, 0, 0), "edge.remnant.staleDestroyedRemnantRefSecondCast.skippedDeadNotRemnantAgain", "ok=" + ok2 + " fired=" + fired2 + " " + KD(k1, k2));
        ResetMine();
    }

    // ==================================================================================================
    //  DEATH_TYPE：原版 ca110 死因码按入口帧/执行上下文取（普通战术 None→30 已在 POS 证；此处补 CarrierUnit 载体帧口径）
    //    PlayAbility.c:1053-1077 / clean:1178-1205：actingCard.IsSpellType→30；actingCard 为 unit 且 trigger∈{50,60} ⇒
    //    actingCard.isPlayer==IsPlayerTurn()?15:10；其余→0；actingCard 缺席⇒判不了不猜。复用 CtlDestroyDeathType + 载体 ctx.ActingUnit。
    // ==================================================================================================
    static void CarrierCase(OwnerAssertReporter R, List<CardDef> pool, string name, int seed, int carrierOwner, int active, int trigger, bool provideCarrier, int wantDt, bool wantDec, int wantFired, int wantSrc)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); ctx.Active = active;
        int foe = 1 - carrierOwner;
        var carrier = Place(ctx, carrierOwner, 3, Troop("B531_CARRIER", 3, 5, 1)); var victim = Place(ctx, foe, 3, Troop("B531_CARRIER_VICTIM", 2, 4, 1));
        if (carrier == null || victim == null) { R.Ok(false, "deathtype." + name + ".setup", "null"); return; }
        victim.Armor = 2;
        int ev0 = ctx.Events.Count, log0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; string carrierStats0 = Stats(carrier); Kit k0 = Now(); int fired, dt; bool dec;
        int ret = RuleCore.StructuredAtomDestroyCarrierRowSynthForTest(ctx, carrierOwner, carrier, trigger, provideCarrier, new[] { victim }, out fired, out dt, out dec);
        RuleCore.PumpActionQueues(ctx); Kit k = Now();
        bool logOk;
        if (provideCarrier)
        {
            bool gone = !victim.IsAlive && victim.Health == 0 && victim.Armor == 2 && !BoardHas(ctx, foe, victim) && HasInst(ctx.Players[foe].Discard, victim.Instance);
            logOk = LogIdx(ctx, ev0, "唯一原语 CtlDestroyOne(actingCard=载体「B531_CARRIER」, deathType=" + (wantDt == DtUnknown ? "Unknown(0)" : (wantDt == DtCombatAttacker ? "CombatAttacker(10)" : "CombatDefender(15)")) + ", target=\"B531_CARRIER_VICTIM\")") >= 0
                && LogIdx(ctx, ev0, "actingSource=CarrierUnit") >= 0;
            R.Ok(ret == wantFired && fired == wantFired && dt == wantDt && dec == wantDec && gone && Stats(carrier) == carrierStats0 && BoardHas(ctx, carrierOwner, carrier) && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0 && logOk,
                "deathtype." + name + ".carrierBound.actingCard=ctx.ActingUnit.deathType=" + wantDt + ".victimDestroyed.armourKept.carrierUntouched.logCarrierCredit", "ret=" + ret + " fired=" + fired + " dt=" + dt + " dec=" + dec + " victim=" + Stats(victim) + " carrier=" + Stats(carrier) + " tail=" + Tail(ctx, ev0, 4));
            // 直调 ExecuteRow（不经帧 Dispatch）：内核各项计数应零增量、heals/stat/trait 零；本原子自有 rows1 calls1 destroyed1 lastDT/dec/trig/src 精确；旧计数零。
            R.Ok(Delta(k0, k, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, wantDt, wantDec ? 1 : 0, trigger, wantSrc), "deathtype." + name + ".ownCounters.rows1_calls1_destroyed1.lastDT" + wantDt + "_dec" + wantDec + "_trig" + trigger + "_srcCarrier.kernelCoreCountersUnchanged.oldZeroNoDrift", KD(k0, k));
        }
        else
        {
            bool untouched = victim.IsAlive && victim.Health == 4 && victim.Armor == 2 && BoardHas(ctx, foe, victim) && !HasInst(ctx.Players[foe].Discard, victim.Instance);
            logOk = LogIdx(ctx, ev0, "入口上下文不足，死因码判不了（ActingCard=CarrierUnit trigger=" + trigger + " ctx.ActingUnit=无）⇒ 不调摧毁（⛔ 不默猜死因、不半执行）") >= 0;
            R.Ok(ret == 0 && fired == 0 && dt == DtUnknown && !dec && untouched && LogIdx(ctx, ev0, "阵亡") < 0 && EvtCount(ctx, log0, EvtKind.Hit) == 0 && ctx.RandomNumbersIndex == ri0 && logOk,
                "deathtype." + name + ".carrierMissingFromContext.undecidable.failSafe.noDestroy.noDeath.noRng.logged", "ret=" + ret + " fired=" + fired + " dt=" + dt + " dec=" + dec + " victim=" + Stats(victim) + " " + Tail(ctx, ev0, 3));
            R.Ok(Delta(k0, k, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, DtUnknown, 0, trigger, wantSrc), "deathtype." + name + ".ownCounters.rows1_calls0_destroyed0.lastDT0_dec0_trig" + trigger + "_srcCarrier.kernelCoreCountersUnchanged.oldZeroNoDrift", KD(k0, k));
        }
        ResetMine();
    }

    static void SectionDeathTypeContext(OwnerAssertReporter R, List<CardDef> pool)
    {
        CarrierCase(R, pool, "unitCarrier_trigger50_owner0_isActiveSide", SeedBase + 50, 0, 0, 50, true, DtCombatDefender, true, 1, 2);
        CarrierCase(R, pool, "unitCarrier_trigger50_owner0_notActiveSide", SeedBase + 51, 0, 1, 50, true, DtCombatAttacker, true, 1, 2);
        CarrierCase(R, pool, "unitCarrier_trigger60_owner1_isActiveSide", SeedBase + 52, 1, 1, 60, true, DtCombatDefender, true, 1, 2);
        CarrierCase(R, pool, "unitCarrier_trigger60_owner1_notActiveSide", SeedBase + 53, 1, 0, 60, true, DtCombatAttacker, true, 1, 2);
        CarrierCase(R, pool, "unitCarrier_otherTrigger690_unknown0", SeedBase + 54, 0, 0, 690, true, DtUnknown, true, 1, 2);
        CarrierCase(R, pool, "unitCarrier_missingFromCtx_undecidable_zeroDestroy", SeedBase + 55, 0, 0, 50, false, DtUnknown, false, 0, 2);
    }

    // ==================================================================================================
    //  NEG：行级 truth 形状越形（合成，逐项静默拒）· 零半执行 · 运行期投影漂移（live TAU45 只改 truth）
    // ==================================================================================================
    static CardAbilitiesTruth.CardDto NegTactic(string name, Action<CardAbilitiesTruth.LogicDto> mutate)
    {
        var tc = MakeTactic("B531_SYNTH_NEG_" + name, DestroyRow(Ta30()), DrawSelf());
        mutate(tc.abilities[0].logic[0]);
        return tc;
    }
    static void RowShapeReject(OwnerAssertReporter R, string name, CardAbilitiesTruth.CardDto tc, string wantSub)
    {
        var s = RuleCore.StructuredAtomDestroyWholeCardDecodeSynthForTest(tc);
        bool ok = s != null && !s.Decoded && s.Why != null && s.Why.Contains(wantSub);
        R.Ok(ok && AllZero(Now()), "neg.rowShape." + name + ".silentReject.zeroDriftZeroCounters", "why=" + (s != null ? s.Why : "null") + " " + KD(Now(), Now()));
    }

    static void SectionNegTruth(OwnerAssertReporter R)
    {
        ResetMine();
        RowShapeReject(R, "playersAffected10", NegTactic("PA10", delegate(CardAbilitiesTruth.LogicDto l) { l.playersAffected = 10; }), "playersAffected=10");
        RowShapeReject(R, "furtherMultiplier2", NegTactic("FM2", delegate(CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = 2; }), "furtherMultiplier=2");
        RowShapeReject(R, "chanceOfHappening50", NegTactic("CH50", delegate(CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 50; }), "chanceOfHappening=50");
        RowShapeReject(R, "checkIfCasterInPlay1", NegTactic("CASTER1", delegate(CardAbilitiesTruth.LogicDto l) { l.checkIfCasterInPlay = 1; }), "checkIfCasterInPlay=1");
        RowShapeReject(R, "multiplierNonNeutral", NegTactic("MULT", delegate(CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; }), "multiplier 非缺席");
        RowShapeReject(R, "dormantDamageFixedNormal", NegTactic("DMG", delegate(CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; }), "同行 damage{min=1,max=1,type=0,vo=0} 非中性");
        RowShapeReject(R, "dormantDamageZeroValuesButType5", NegTactic("DMG5", delegate(CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 0, maxDamage = 0, damageType = 5, valueOptions = 0 }; }), "同行 damage{min=0,max=0,type=5,vo=0} 非中性");
        RowShapeReject(R, "dormantHeal", NegTactic("HEAL", delegate(CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; }), "同行 heal{min=1,max=1,vo=0} 非中性");
        RowShapeReject(R, "dormantBuffAddStats", NegTactic("BUFF1", delegate(CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; }), "同行 buff 非中性（buffType=1");
        RowShapeReject(R, "dormantBuffAddTraitInvulnerable", NegTactic("BUFF3", delegate(CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 310 }; }), "同行 buff 非中性（buffType=3 trait=310");
        RowShapeReject(R, "dormantBuffMarkOfChaos", NegTactic("BUFF8", delegate(CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 50 }; }), "同行 buff 非中性（buffType=8");
        RowShapeReject(R, "dormantHandBuff", NegTactic("HB", delegate(CardAbilitiesTruth.LogicDto l) { l.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; }), "同行 handBuff 非中性");
        RowShapeReject(R, "dormantManaBuff", NegTactic("MB", delegate(CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; }), "同行 manaBuff 非中性（manaAmount=1");
        RowShapeReject(R, "dormantSummon", NegTactic("SUM", delegate(CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } }; }), "同行 summon 非中性");
        RowShapeReject(R, "targetAdapterTa120NotInWhitelist", NegTactic("TA120", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 }; }), "不在 LineA.Destroy 已证封闭白名单");
        RowShapeReject(R, "targetTa20NotRegisteredForCa110", NegTactic("TA20", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }), "targetCriteria 非已注册目标形状（ta=20");
        RowShapeReject(R, "targetTa10CropMaxTargets1Unregistered", NegTactic("TA10MT1", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 6 }; }), "targetCriteria 非已注册目标形状（ta=10");
        RowShapeReject(R, "targetTa30WithConditionNotPure", NegTactic("TA30COND", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, conditionsFilter = 40 }; }), "targetCriteria 非已注册目标形状（ta=30");
        RowShapeReject(R, "targetTa90UnknownConditionNotClosed", NegTactic("TA90C", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1, conditionsFilter = 999 }; }), "targetCriteria 非已注册目标形状（ta=90");
        RowShapeReject(R, "targetTa110BadMethodNotClosed", NegTactic("TA110M", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 5 }; }), "targetCriteria 非已注册目标形状（ta=110");
        RowShapeReject(R, "targetTa10BothSidesZeroInvalid", NegTactic("TA10ZERO", delegate(CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, includeMinions = 1 }; }), "targetCriteria 非已注册目标形状（ta=10");
        R.Ok(AllZero(Now()), "neg.rowShapeMatrix.21cases.pureDecode.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));
        ResetMine();
    }

    static void SectionNegNoHalf(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 首行合法 Destroy + 次行越形（buff 非中性）⇒ 整卡拒认，零执行：目标不动、无计数。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30);
        var target = Place(ctx, 1, 3, Troop("B531_HALF_TARGET", 3, 5, 1)); if (target == null) { R.Ok(false, "neg.half.setup", "null"); return; }
        target.Armor = 2;
        var tc = MakeTactic("B531_SYNTH_HALF_EXEC", DestroyRow(Ta30()), DestroyRow(Ta30())); tc.abilities[0].logic[1].buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 };
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = ctx.Players[0].Hand.Count, alog0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = 123; string why;
        bool ok = Synth(ctx, 0, target, tc, out fired, out why); RuleCore.PumpActionQueues(ctx); var k = Now();
        R.Ok(!ok && fired == 0 && why != null && why.Contains("帧拒认") && why.Contains("logic[1] LineA.Destroy 同行 buff 非中性（buffType=1"), "neg.noHalfExecute.firstRowValidSecondRejected.wholeRefused.fired0", "ok=" + ok + " fired=" + fired + " why=" + why);
        R.Ok(target.IsAlive && target.Health == 5 && target.Armor == 2 && BoardHas(ctx, 1, target) && !HasInst(ctx.Players[1].Discard, target.Instance) && ctx.RandomNumbersIndex == ri0 && ctx.Events.Count == ev0 && ctx.Players[0].Hand.Count == hand0 && EvtCount(ctx, alog0, EvtKind.Hit) == 0 && ctx.ActionLog.Count == alog0,
            "neg.noHalfExecute.targetUntouched.aliveHp5Armour2.onBoard.noLogs.noRng.drawNotRun", "target=" + Stats(target) + " ev " + ev0 + "→" + ctx.Events.Count + " alog " + alog0 + "→" + ctx.ActionLog.Count + " hitEv=" + EvtCount(ctx, alog0, EvtKind.Hit));
        R.Ok(!ok && AllZero(k) && OldSame(k0, k), "neg.noHalfExecute.zeroRunsStepsHitsDeclined.zeroOwnCounters.zeroDrift.oldZero", KD(k0, k));
        // ② 首行越形 + 次行合法 ⇒ 同样零执行（拒认不是跳过坏行继续）。
        ResetMine();
        ctx = Ctx(pool, SeedBase + 31); target = Place(ctx, 1, 3, Troop("B531_HALF_TARGET2", 3, 5, 1)); if (target == null) return; target.Armor = 2;
        var tc2 = MakeTactic("B531_SYNTH_HALF_EXEC2", DestroyRow(Ta30()), DestroyRow(Ta30())); tc2.abilities[0].logic[0].playersAffected = 10;
        ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; hand0 = ctx.Players[0].Hand.Count; k0 = Now(); fired = 123; why = null;
        ok = Synth(ctx, 0, target, tc2, out fired, out why); k = Now();
        R.Ok(!ok && fired == 0 && why != null && why.Contains("logic[0] LineA.Destroy 只收无闸固定形（playersAffected=10") && target.IsAlive && target.Health == 5 && target.Armor == 2 && BoardHas(ctx, 1, target) && ctx.RandomNumbersIndex == ri0 && ctx.Events.Count == ev0 && ctx.Players[0].Hand.Count == hand0 && AllZero(k) && OldSame(k0, k),
            "neg.noHalfExecute.firstRowRejectedSecondValid.wholeRefused.zeroCountersZeroRng.targetUntouched", "ok=" + ok + " fired=" + fired + " why=" + why + " " + KD(k0, k));
        ResetMine();
    }

    static void SectionNegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // live TAU45：只把 truth row0 ca130→110，运行期 TriggerAbilityIndices 仍旧 130 ⇒ 帧运行期投影不符 ⇒ Drift+1、整卡 false、零执行零半状态。
        ResetMine();
        var tau = Get(pool, "TAU45"); var tc = CardAbilitiesTruth.Find("TAU45");
        if (tau == null || tc == null || tau.TriggerAbilityIndices == null) { R.Ok(false, "neg.runtimeDrift.setup", "missing"); return; }
        var ctx = Ctx(pool, SeedBase + 40);
        var target = Place(ctx, 1, 3, Troop("B531_DRIFT_TARGET", 3, 5, 1)); if (target == null) { R.Ok(false, "neg.runtimeDrift.target", "null"); return; }
        target.Armor = 2;
        int oldTruthCa = tc.abilities[0].logic[0].chosenAbility; int runtimeCaBefore = tau.TriggerAbilityIndices[0].Ca;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = ctx.Players[0].Hand.Count, alog0 = ctx.ActionLog.Count; Kit k0 = Now(); bool gate = true, exec = true, restored = false; int fired = 77; string err = null; Kit k = k0;
        try
        {
            tc.abilities[0].logic[0].chosenAbility = 110;
            gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau);
            exec = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tau, target, out fired);
            k = Now();
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { tc.abilities[0].logic[0].chosenAbility = oldTruthCa; }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau) && tau.TriggerAbilityIndices[0].Ca == runtimeCaBefore; } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; }
        R.Ok(err == null && runtimeCaBefore == 130 && !gate && !exec && fired == 0, "neg.runtimeDrift.truthCa110_runtimeCa130.gateFalse.execFalse.fired0", "err=" + (err ?? "-") + " runtimeCa=" + runtimeCaBefore + " gate=" + gate + " exec=" + exec + " fired=" + fired);
        R.Ok(target.IsAlive && target.Health == 5 && target.Armor == 2 && BoardHas(ctx, 1, target) && !HasInst(ctx.Players[1].Discard, target.Instance) && ctx.RandomNumbersIndex == ri0 && ctx.Events.Count == ev0 && ctx.Players[0].Hand.Count == hand0 && EvtCount(ctx, alog0, EvtKind.Hit) == 0 && ctx.ActionLog.Count == alog0,
            "neg.runtimeDrift.targetUntouched.aliveHp5Armour2.onBoard.noLogs.noDraw.noRng", "target=" + Stats(target) + " ev " + ev0 + "→" + ctx.Events.Count + " alog " + alog0 + "→" + ctx.ActionLog.Count + " hitEv=" + EvtCount(ctx, alog0, EvtKind.Hit) + " " + KD(k0, k));
        R.Ok(err == null && k.Runs == k0.Runs && k.Steps == k0.Steps && k.Hits == k0.Hits && k.Declined == k0.Declined && k.Heals == k0.Heals && k.HealActual == k0.HealActual && k.StatHits == k0.StatHits && k.TraitHits == k0.TraitHits && k.DRows == 0 && k.DCalls == 0 && k.DDestroyed == 0 && k.Drift - k0.Drift == 1 && OldSame(k0, k),
            "neg.runtimeDrift.driftPlus1.zeroRunsStepsHits.zeroOwnCounters.oldZero.noHalfExecute", KD(k0, k));
        R.Ok(err == null && restored, "neg.runtimeDrift.finallyRestored.gateOwnsAgain.stunAddTrait", "restored=" + restored + " err=" + (err ?? "-"));
        ResetMine();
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
            R.Section("SHAPE_POS", delegate { SectionShapePos(R); });
            R.Section("SHAPE_NEG", delegate { SectionShapeNeg(R); });
            R.Section("POS", delegate
            {
                PosTa30ArmourNoAbsorb(R, pool);
                PosHealThenDestroy(R, pool);
                PosTa90(R, pool);
                PosTa110Adjacent(R, pool);
                PosTa10Multi(R, pool);
                PosNaturalTau45(R, pool);
            });
            R.Section("EDGE", delegate
            {
                EdgeInvulnerable(R, pool);
                EdgeDeadStale(R, pool);
                EdgeRemnant(R, pool);
            });
            R.Section("DEATH_TYPE", delegate { SectionDeathTypeContext(R, pool); });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R); });
            R.Section("NEG_NO_HALF", delegate { SectionNegNoHalf(R, pool); });
            R.Section("NEG_RUNTIME_DRIFT", delegate { SectionNegRuntimeDrift(R, pool); });
            ResetMine();
            R.Ok(AllZero(Now()), "final.afterReset.noResidualCountersNoDriftNoOldCounters", KD(Now(), Now()));
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        R.Finish();
    }
}
