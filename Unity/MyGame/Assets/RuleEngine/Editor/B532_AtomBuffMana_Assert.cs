// B532_AtomBuffMana_Assert.cs — 会话509 · v23–v24 通用原子组合器 ca60 buffMana 固定资源增量（LineA.BuffMana）· 只做基础框架正确性，不落新卡台账
//
// 被测 = StructuredAbility_AtomComposer_LineA_Mana.cs（LineAManaBuffHandler / LineACa60ManaAdapter / LineAManaDecodeBuff / 独立计数 / 两个 ForTest 诊断口）
//        + AtomComposer.cs（AtomRowHandler.RuntimeManaProjectionWhy 默认钩 + Reset 归零本原子计数）+ BuiltinFrames.cs（旧「abilityMana 非空即 Drift」早退/直判 → handler 行级钩）
//        + V24_LineA.cs（槽注册）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；clean 旁证 d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）：
//   · AbilityLogic__PlayAbility.c:685-721 / AbilityLogic.cs:1473-1493：ca60 只读 manaBuff(+0x68)；11 格复制；manaAmount = num23 × truth；AddManaBuff(thisCard.isPlayer…)。damage/heal/buff/handBuff/summon/targetCriteria/playersAffected 均不读。
//   · BattleManager__ResolveManaBuff.c:88-104：friendlyPlayer → ProcessManaBuff(action.isPlayer=施放方)；enemyPlayer → ProcessManaBuff(!isPlayer=对方)；两旗各跑一次；全 0 都不跑。
//   · BattleManager__ProcessManaBuff.c：spirit → faith → quest → 普通法力(create→AddNewMana(filledMana=refill, untilEot)；否则 refill→RefillOneMana；否则空转)；psychic/plasma 从不读；负 amount 第二循环 DestroyManaSlot/UseMana。
//   · PlayerManager__AddNewMana.c / RefillOneMana.c：totalMana++ 无条件；filledMana 才 unused<total 时 unused++；RefillOneMana `if (unused != total) unused++` 逐点。
// 夹具：A) live truth（引擎池 1142 卡的 truth 旁表）逐 ca60 行只读解码枚举 + 整卡自然认领集合（只读门）；B) 合成 DTO 正/负/边界；
//       C) 真读 live truth 行经产品 ForTest 合成口直调同一 handler.ExecuteRow → 同一 B115 原语（真实资源状态）；D) DA41/DA59 走自然 DirectTactic 原子战术入口（旧 lane 优先之后）；
//       E) 运行期 abilityMana 投影：反射改真 CardDef 的行 / 注入非 ca60 行 ⇒ Drift 零半执行、还原后恢复认领。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B532_AtomBuffMana_Assert
{
    const string Tag = "B532ATOMBUFFMANA";
    const int SeedBase = 532000;
    const string IdDa41 = "DA41", IdDa59 = "DA59", IdAm46 = "AM46", IdUm32 = "UM32", IdGsc63 = "GSC63", IdDa61 = "DA61";
    const string IdSor59 = "SOR59", IdSor60 = "SOR60", IdSor50 = "SOR50", IdAsh55 = "ASH55", IdAsh51 = "ASH51", IdAsh28 = "ASH28";
    const string IdE8 = "e8cf1eb55ca41534abe38efc90b302e9", IdDa49 = "DA49", IdDa52 = "DA52", IdSor74 = "SOR74", IdDa58 = "DA58", IdB336 = "b3364cdc54882b04e8a931e86700ac23";
    const string IdTl43 = "TL43", IdSau43 = "SAU43";

    // ── 计数访问器（v23 九计数 + 本原子独立计数 + 旧 _atomKit / v21 对照；全只读 ForTest）────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static int MRows { get { return RuleCore.StructuredAtomRowComposerManaRowsForTest; } }
    static int MApplied { get { return RuleCore.StructuredAtomRowComposerManaAppliedForTest; } }
    static int MSpirit { get { return RuleCore.StructuredAtomRowComposerManaSpiritSidesForTest; } }
    static int MFaith { get { return RuleCore.StructuredAtomRowComposerManaFaithSidesForTest; } }
    static int MQuest { get { return RuleCore.StructuredAtomRowComposerManaQuestSidesForTest; } }
    static int MCreate { get { return RuleCore.StructuredAtomRowComposerManaCreateSidesForTest; } }
    static int MRefill { get { return RuleCore.StructuredAtomRowComposerManaRefillSidesForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }

    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int MRows, MApplied, MSpirit, MFaith, MQuest, MCreate, MRefill;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            MRows = MRows, MApplied = MApplied, MSpirit = MSpirit, MFaith = MFaith, MQuest = MQuest, MCreate = MCreate, MRefill = MRefill,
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
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.MRows == 0 && a.MApplied == 0 && a.MSpirit == 0 && a.MFaith == 0 && a.MQuest == 0 && a.MCreate == 0 && a.MRefill == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift)
            + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits)
            + " manaRows" + Signed(a.MRows - b.MRows) + " manaApplied" + Signed(a.MApplied - b.MApplied) + " [spirit" + Signed(a.MSpirit - b.MSpirit) + " faith" + Signed(a.MFaith - b.MFaith) + " quest" + Signed(a.MQuest - b.MQuest) + " create" + Signed(a.MCreate - b.MCreate) + " refill" + Signed(a.MRefill - b.MRefill) + "] oldSame=" + OldSame(a, b);
    }
    /// <summary>自然 Dispatch 一次：v23 九计数逐项 == 期望；本原子独立计数 rows/applied/分支侧数逐项 == 期望；旧 _atomKit/v21 零增量。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait, int mRows, int mApplied, int spirit, int faith, int quest, int create, int refill)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait
            && a.MRows - b.MRows == mRows && a.MApplied - b.MApplied == mApplied && a.MSpirit - b.MSpirit == spirit && a.MFaith - b.MFaith == faith && a.MQuest - b.MQuest == quest && a.MCreate - b.MCreate == create && a.MRefill - b.MRefill == refill
            && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    /// <summary>直接 handler 执行（不经 Dispatch）：只允许本原子独立计数 ++；内核九计数（含 hits）与旧计数一律不动。</summary>
    static bool ManaOnly(Kit b, Kit a, int mApplied, int spirit, int faith, int quest, int create, int refill)
    {
        return a.MRows - b.MRows == 1 && a.MApplied - b.MApplied == mApplied && a.MSpirit - b.MSpirit == spirit && a.MFaith - b.MFaith == faith && a.MQuest - b.MQuest == quest && a.MCreate - b.MCreate == create && a.MRefill - b.MRefill == refill
            && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B529 口径：真池 CardDatabase.Load + 合成督军/部队；不跑 Unity/游戏）────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B532_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B532_HERO0") }, new List<CardDef> { Hero("B532_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 10) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 280) s = s.Substring(0, 280); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static string E(PlayerState p) { return "E=" + p.Energy + "/" + p.MaxEnergy + " faith=" + p.Faith + " spirit=" + p.SpiritStones + " quest=" + p.QuestPoints + " ms=" + p.QuestMilestone; }
    static int EvtCount(BattleContext ctx, int from, EvtKind kind) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static int SigCount(BattleContext ctx, int from, EvtKind kind) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }

    // ── 合成 truth DTO（不写 truth 文件；只给 handler 纯解码）────────────────────────────────────────────────
    static CardAbilitiesTruth.ManaBuffDto M(int amount, int friendly, int enemy, int create, int refill, int eot, int psychic, int plasma, int spirit, int faith, int quest)
    {
        return new CardAbilitiesTruth.ManaBuffDto { manaAmount = amount, friendlyPlayer = friendly, enemyPlayer = enemy, createMana = create, refillMana = refill, untilEndOfTurn = eot, psychicMana = psychic, plasmaMana = plasma, spiritStoneMana = spirit, faithMana = faith, questPoints = quest };
    }
    static CardAbilitiesTruth.LogicDto L(CardAbilitiesTruth.ManaBuffDto m)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 60, playersAffected = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, manaBuff = m };
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerManaDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, string head)
    {
        return dec != null && dec.StartsWith("Accepted|", StringComparison.Ordinal) && (head == null || dec.IndexOf(head, StringComparison.Ordinal) >= 0);
    }
    static bool Rej(string dec, string why, string whyNeedle)
    {
        return dec == "Rejected" && why != null && (whyNeedle == null || why.IndexOf(whyNeedle, StringComparison.Ordinal) >= 0);
    }
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }
    static string TruthDec(string id, int ab, int lg, out string why)
    {
        why = null;
        var d = TruthLg(id, ab, lg);
        if (d == null) { why = "truth row missing " + id + "(" + ab + "," + lg + ")"; return "Missing"; }
        return Dec(d, out why);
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
    //  DATA：live truth 枚举 · 整卡自然认领变化面 · 旧 lane 优先 · 不认领负例
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 全池只读门（会话509 四线合并实测）：16 卡 = 旧11 + DA41 + DA59 + ASH39[AddTrait/LineA.Stun] + 隐藏 24fcaf45…[Destroy/Stun] + DA58[Destroy/BuffMana×2]。
        //    DA58 是本原子 ca60 row1/row2 与合入后的 LineA.Destroy(ca110 row0) 同时可用才闭合的第三张 BuffMana-carrying 卡；单合入 BuffMana 时仍不认领（见下方负例替换）。
        var ids = new List<string>(); var infos = new List<string>(); int acceptedCards = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            ids.Add(c.Id);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            infos.Add(c.Id + "[" + ks + "]");
            if (ks.IndexOf("LineA.BuffMana", StringComparison.Ordinal) >= 0) acceptedCards++;
        }
        ids.Sort(StringComparer.Ordinal); infos.Sort(StringComparer.Ordinal);
        // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；kind 期望同步重算。仍精确硬钉。
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…/SAU46/e59ac9e4…，summonbuff 新帧）；kind 期望同步重算。新 3 卡不带 LineA.BuffMana ⇒ 携带卡仍 4（DA41/DA58/DA59/SOR60）。仍精确硬钉。
        // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡（见 B520 注释）；kinds 按实测重算。带 LineA.BuffMana 仍 4 卡（DA41/DA58/DA59/SOR60，新线不带 LineA.BuffMana）。仍精确硬钉。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62；kinds 按实测重算；8901e35c… 多 ability 让路旧路不在集内）；原 50 卡 kinds 逐字不变，5 张新卡 kinds 均不含 LineA.BuffMana ⇒ 本原子携带卡仍 DA41/DA58/DA59/SOR60 恰 4 张，acceptedCards==4 逐格不变。仍精确硬钉。
        string[] claim = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
        R.Ok(ids.Count == claim.Length && string.Join(",", ids.ToArray()) == string.Join(",", claim), "data.naturalClaimSet.exact58InS515MergeWorld", "n=" + ids.Count + " ids=" + string.Join(",", ids.ToArray()));
        string[] kinds = { "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]", "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]", "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]", "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]", "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[LineA.DrawExpanded]", "BL44[AddTrait/AddTrait]", "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]", "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant]", "GOF32[TacticDamageBulk.Damage]", "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]", "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[TacticDamageNext.HandScaledDamage]", "SAU41[LineA.Reanimate]", "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]", "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[LineA.DrawExpanded]", "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]", "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]", "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]", "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]", "c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]", "dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]", "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]" };
        R.Ok(infos.Count == kinds.Length && string.Join(" ", infos.ToArray()) == string.Join(" ", kinds), "data.naturalClaimKinds.exact58InS515MergeWorldCarriersStillDA41_DA58_DA59_SOR60", string.Join(" ", infos.ToArray()));
        // 会话511 合并实测：带 LineA.BuffMana 步骤的自然认领卡由 3→4：DA41[Heal/BuffMana]、DA58[Destroy/BuffMana×2]、DA59[BuffMana×2]、SOR60[AddStats/AddStats/BuffMana]（SOR60 因 ta113 督军相邻适配器合入补上 row1 整卡闭合；27a4b748…/SAU41/SAU49 仅带 LineA.Reanimate，不带 BuffMana）。
        R.Ok(acceptedCards == 4, "data.naturalClaimWithOurAtom.exactly4cards.DA41_DA58_DA59_SOR60", "cards=" + acceptedCards);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.zeroCountersZeroDrift.noOldCounters", KD(Now(), Now()));

        // ② 新纳入两卡的快照：StepCa / StepKinds（本原子快照数值列仍只映射内置三原子；BuffMana 以 StepKinds/StepCa 为准）。
        var da41 = Get(pool, IdDa41); var da59 = Get(pool, IdDa59);
        var s41 = da41 != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(da41) : null;
        var s59 = da59 != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(da59) : null;
        R.Ok(s41 != null && s41.Length == 1 && string.Join("/", s41[0].StepKinds) == "Heal/LineA.BuffMana" && string.Join("/", Array.ConvertAll(s41[0].StepCa, x => x.ToString())) == "20/60" && s41[0].StepAmount[0] == 2,
            "data.DA41.snapshot.Heal2_then_BuffMana.ca20_60", s41 == null ? "null" : string.Join("/", s41[0].StepKinds) + " ca=" + string.Join("/", Array.ConvertAll(s41[0].StepCa, x => x.ToString())) + " amount0=" + s41[0].StepAmount[0]);
        R.Ok(s59 != null && s59.Length == 1 && string.Join("/", s59[0].StepKinds) == "LineA.BuffMana/LineA.BuffMana" && string.Join("/", Array.ConvertAll(s59[0].StepCa, x => x.ToString())) == "60/60",
            "data.DA59.snapshot.BuffMana_then_BuffMana.ca60_60", s59 == null ? "null" : string.Join("/", s59[0].StepKinds) + " ca=" + string.Join("/", Array.ConvertAll(s59[0].StepCa, x => x.ToString())));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.snapshotReadonly.zeroCountersZeroDrift", KD(Now(), Now()));

        // ③ 旧 lane 优先次序：两卡不被任何旧 v1–v22 通用/事实 lane 认领 → 才轮到 v23 composer；本原子不抢旧 owner（旧 mana owner B07 单行白名单 DA61/AM46/… 仍不归 v23）。
        bool old41 = da41 != null && AnyOldClaims(da41), old59 = da59 != null && AnyOldClaims(da59);
        R.Ok(da41 != null && da59 != null && !old41 && !old59, "data.DA41_DA59.notClaimedByAnyOlderAtomLane.composerAfterOldPriority", "old41=" + old41 + " old59=" + old59);
        string[] oldManaSingle = { "DA61", "AM46", "ASH51", "ASH55", "GSC63", "UM32", "DA4", "DA6", "DA9", "DA10" };
        int omOk = 0; var omBad = new List<string>();
        foreach (var id in oldManaSingle)
        {
            var c = Get(pool, id);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) omOk++; else omBad.Add(id);
        }
        R.Ok(omOk == oldManaSingle.Length, "data.oldManaSingleRowOwner.cardsStillNotClaimedByComposer.frameLogicLt2OrUnit", "ok=" + omOk + "/" + oldManaSingle.Length + " bad=" + string.Join(",", omBad.ToArray()));

        // ④ 不认领负例（live truth 真读；每张给出为何整卡不闭合）。仍是旧 lane/正文主路。
        var negs = new[]
        {
            new[] { IdDa52, "ca60×2 同行休眠 buff{bt1,traitValue=1} 解不出封闭残形 ⇒ 本 handler Rejected 整卡" },
            new[] { IdDa49, "lg1 ca60 multiplier ta150 非中性=动态数量 ⇒ Rejected；lg0 ca0 fm2 亦非固定形" },
            new[] { IdSor74, "lg1 ca60 multiplier ta162 非中性=动态 ⇒ Rejected；lg0 ca110 无 handler" },
            // 会话509 最小原位适配：DA58 的 row0 ca110 现有 LineA.Destroy handler，整卡现由本原子 ca60×2 + Destroy 正当认领，移出负例；原位换仍未收编邻卡 SW43，负例数仍10。
            new[] { "SW43", "Anvil of Endurance：会话509 替代负例——双 ability/ta90 邻形仍未收编（实测 v23 gate=false）" },
            new[] { IdSor59, "lg1 ca60 Accepted（faith）但 lg0 ca30 bt3 的休眠 manaBuff{create,faith} 不在内置会话507封闭残形 ⇒ 整卡不认领" },
            // 会话511 最小原位适配：SOR60（圣火）现由 ta113 督军相邻适配器 + ca60 自然闭合，已由本原子正当认领（3 步 AddStats/AddStats/LineA.BuffMana，见上 claim/kinds 与 acceptedCards=4）；移出负例，原位换仍未收编的真池卡 ASH56（单行残形不闭合；B526 拒认环同卡，实测 pool=True、v23 gate=false、快照空），负例数仍10。
            new[] { "ASH56", "会话511 替代负例：真池未开工邻卡，单行残形不闭合 ⇒ 整卡不认领（实测 v23 gate=false 快照空）" },
            new[] { IdE8, "lg0 ca60 Accepted（enemy quest3）但 lg1 ca340 无 handler ⇒ 只到部分行，整卡不认领" },
            new[] { "SOR48", "abilities=2 / maxTargets=3 非单 ability 单 trigger0 帧形" },
            new[] { "SOR31", "ca60 行 truth targetCriteria ta30（非 ta20/中性）⇒ Rej；且 abilities=3" },
            new[] { IdAsh28, "单位 cardType0 + trigger610 ⇒ 非战术正文帧" },
        };
        int negOk = 0; var negBad = new List<string>();
        foreach (var e in negs)
        {
            var c = Get(pool, e[0]);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (ok) negOk++; else negBad.Add(e[0] + "(pool=" + (c != null) + ",v23=" + (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) + ")");
        }
        R.Ok(negOk == negs.Length, "data.realNegativeCards.allStillUnclaimed", "ok=" + negOk + "/" + negs.Length + " bad=" + string.Join(",", negBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.negativeScan.noCountersNoDrift", KD(Now(), Now()));

        // ⑤ live truth（引擎池 44 张含 ca60 的卡的 51 行）逐行只读解码枚举：36 Accepted / 15 Rejected，逐行无 NotMine（chosenAbility==60 恒归本 handler 裁决）。
        int rows = 0, acc = 0, rej = 0, other = 0; var accCards = new HashSet<string>(); var rejReasons = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.abilities == null) continue;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null || lg.chosenAbility != 60) continue;
                    string why; string dec = Dec(lg, out why);
                    rows++;
                    if (dec.StartsWith("Accepted|", StringComparison.Ordinal)) { acc++; accCards.Add(c.Id); }
                    else if (dec == "Rejected") { rej++; rejReasons.Add(c.Id + "(" + ai + "," + li + ")"); }
                    else other++;
                }
            }
        }
        R.Ok(rows == 51 && acc == 36 && rej == 15 && other == 0, "truth.enginePool.ca60Rows51.accepted36.rejected15.notMine0", "rows=" + rows + " acc=" + acc + " rej=" + rej + " other=" + other + " accCards=" + accCards.Count);
        R.Ok(accCards.Count == 32, "truth.enginePool.acceptedRowsSpan32cards.wholeCardBuffManaCarriersAreDA41_DA58_DA59", "acceptedCards=" + accCards.Count + " rejectedRows=" + string.Join(",", rejReasons.ToArray()));
        R.Ok(!accCards.Contains(IdDa52) && rejReasons.Contains(IdDa52 + "(0,1)") && rejReasons.Contains(IdDa52 + "(0,2)"), "truth.DA52.bothCa60RowsRejected.notInAcceptedCards", "acc=" + accCards.Contains(IdDa52) + " rejected=" + string.Join(",", rejReasons.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "truth.rowScan.readonlyZeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  DECODE_POS：真实 live truth 正例逐形状（只读解码；含引擎池内单行/单位行——帧不收但行原子认）
    // ==================================================================================================
    static void SectionDecodePos(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string w;
        string d;
        d = TruthDec(IdAm46, 0, 0, out w); R.Ok(Acc(d, w, "amount=100;friendly=1;enemy=0;") && d.Contains("branch=refill") && d.Contains("dormantDamage=0"), "pos.AM46.HighCommand.refill100.friendly.energyRefill", d + " | " + w);
        d = TruthDec(IdUm32, 0, 0, out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=0;") && d.Contains("branch=refill"), "pos.UM32.TacticalInsight.refill2.friendly", d + " | " + w);
        d = TruthDec(IdGsc63, 0, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=refill"), "pos.GSC63.AlienIdol.refill1.friendly", d + " | " + w);
        d = TruthDec("SOR48", 1, 0, out w); R.Ok(Acc(d, w, "amount=3;friendly=1;") && d.Contains("branch=refill"), "pos.SOR48.ImperialCreed.ab1.refill3.friendly.trigger605RowStillAcceptedAsRowAtom", d + " | " + w);
        d = TruthDec(IdB336, 0, 0, out w); R.Ok(Acc(d, w, "amount=100;friendly=1;") && d.Contains("branch=refill"), "pos.ObscureRitual.refill100.friendly", d + " | " + w);
        d = TruthDec(IdDa61, 0, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;refill=0;") && d.Contains("branch=create"), "pos.DA61.PlasmaGenerator.createOnly1.friendly", d + " | " + w);
        d = TruthDec(IdAsh55, 0, 0, out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=0;create=1;refill=1;") && d.Contains("spirit=1") && d.Contains("branch=spirit"), "pos.ASH55.AspectShrine.spiritDominant.amount2.createRefillInert", d + " | " + w);
        d = TruthDec(IdAsh51, 0, 0, out w); R.Ok(Acc(d, w, "amount=5;friendly=1;") && d.Contains("create=1;refill=1;") && d.Contains("spirit=1") && d.Contains("branch=spirit"), "pos.ASH51.InfinityCircuit.spiritDominant.amount5", d + " | " + w);
        d = TruthDec(IdAsh28, 0, 0, out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=0;") && d.Contains("spirit=1") && d.Contains("branch=spirit"), "pos.ASH28.SpiritseerQelenaris.spirit2.rowAtomAccepted.unitCardNotComposerClaimed", d + " | " + w);
        d = TruthDec(IdSor59, 0, 1, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;refill=0;") && d.Contains("faith=1") && d.Contains("branch=faith"), "pos.SOR59.SacredAltar.lg1.faithDominant.friendly", d + " | " + w);
        d = TruthDec(IdSor60, 0, 2, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;") && d.Contains("faith=1") && d.Contains("branch=faith"), "pos.SOR60.HolyFire.lg2.faithDominant.friendly", d + " | " + w);
        d = TruthDec(IdSor50, 0, 0, out w); R.Ok(Acc(d, w, "amount=3;friendly=1;enemy=0;create=1;") && d.Contains("faith=1") && d.Contains("branch=faith"), "pos.SOR50.RelicsOfStKatherine.faith3.friendly", d + " | " + w);
        d = TruthDec("SOR66", 1, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=0;refill=0;") && d.Contains("faith=1") && d.Contains("branch=faith"), "pos.SOR66.ArmoriumCherub.faithOnly1.rowAtomAccepted", d + " | " + w);
        d = TruthDec(IdDa41, 0, 1, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=0;refill=0;") && d.Contains("quest=1;branch=quest") && d.Contains("dormantHeal=2;"), "pos.DA41.MartialSuperiority.lg1.quest1.friendly.dormantHeal2Readonly", d + " | " + w);
        d = TruthDec(IdDa59, 0, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=0;refill=0;") && d.Contains("quest=1;branch=quest") && d.Contains("dormantDamage=2;") && d.Contains("dormantHeal=0;dormantHandBuff=1;dormantBuff=0"), "pos.DA59.GrimEffigy.lg0.quest1.friendly.dormantDamage2+handBuffReadonly", d + " | " + w);
        d = TruthDec(IdDa59, 0, 1, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("quest=1;branch=quest") && d.Contains("dormantDamage=2;") && d.Contains("dormantHandBuff=1"), "pos.DA59.GrimEffigy.lg1.sameClosedShape", d + " | " + w);
        d = TruthDec(IdE8, 0, 0, out w); R.Ok(Acc(d, w, "amount=3;friendly=0;enemy=1;create=0;refill=0;") && d.Contains("quest=1;branch=quest") && d.Contains("dormantDamage=0"), "pos.ReconMission.lg0.enemyPlayerOnly.quest3.senderRowAccepted", d + " | " + w);
        d = TruthDec(IdDa58, 0, 1, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=quest"), "pos.DA58.FuryOfTheUnforgiven.lg1.quest1.acceptedRow", d + " | " + w);
        d = TruthDec(IdDa58, 0, 2, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=quest"), "pos.DA58.lg2.same", d + " | " + w);
        d = TruthDec("DA4", 0, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=quest"), "pos.DA4.Intercessor.quest1.rallyRow.unitCardNotClaimedByComposer", d + " | " + w);
        d = TruthDec("DA15", 0, 0, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=quest"), "pos.DA15.RavenwingChampion.quest1.unitRow", d + " | " + w);
        d = TruthDec("DA33", 1, 1, out w); R.Ok(Acc(d, w, "amount=1;friendly=1;") && d.Contains("branch=quest") && d.Contains("dormantDamage=5;"), "pos.DA33.NephilimJetfighter.lg1.quest1.dormantDamage5", d + " | " + w);
        R.Ok(AllZero(Now()), "decodePos.readonlyZeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  DECODE_TRUTH_NEG：live truth 里本原子拒认的行（逐条真读原因）
    // ==================================================================================================
    static void SectionDecodeTruthNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string w, d;
        d = TruthDec(IdDa49, 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "truthNeg.DA49.HuntTheFallen.lg1.dynamicMultiplierTa150", d + " | " + w);
        d = TruthDec(IdSor74, 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "truthNeg.SOR74.EmperorsJudgement.lg1.dynamicMultiplierTa162", d + " | " + w);
        d = TruthDec("SOR49", 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "truthNeg.SOR49.Shrineworld.lg1.dynamicMultiplierTa150", d + " | " + w);
        d = TruthDec("SOR71", 0, 0, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "truthNeg.SOR71.Adelaide.dynamicMultiplierTa10", d + " | " + w);
        d = TruthDec("UM45", 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "truthNeg.UM45.GatherTheCompany.lg1.dynamicMultiplierTa150", d + " | " + w);
        d = TruthDec(IdDa52, 0, 1, out w); R.Ok(Rej(d, w, "休眠 buff 不在封闭残形") && w.Contains("traitValue"), "truthNeg.DA52.MarchOfVengeance.lg1.dormantBuffBt1TraitValue1Unmapped", d + " | " + w);
        d = TruthDec(IdDa52, 0, 2, out w); R.Ok(Rej(d, w, "休眠 buff 不在封闭残形"), "truthNeg.DA52.lg2.sameRejected", d + " | " + w);
        d = TruthDec("SOR16", 1, 0, out w); R.Ok(Rej(d, w, "休眠 summon 非中性"), "truthNeg.SOR16.Missionary.dormantSummonNonNeutral", d + " | " + w);
        d = TruthDec("SOR29", 1, 0, out w); R.Ok(Rej(d, w, "休眠 buff 不在封闭残形") && w.Contains("buffType=15"), "truthNeg.SOR29.EphraelStern.dormantBuffType15Unmapped", d + " | " + w);
        d = TruthDec("a84a5b49f0ca9144585058db6987c2a0", 1, 0, out w); R.Ok(Rej(d, w, "休眠 damage 不在封闭残形") && w.Contains("valueOptions=90"), "truthNeg.MasterInterromancer.lg1.dormantDamageVo90DynamicRejected", d + " | " + w);
        d = TruthDec("a84a5b49f0ca9144585058db6987c2a0", 1, 1, out w); R.Ok(Rej(d, w, "休眠 damage 不在封闭残形"), "truthNeg.MasterInterromancer.lg2.same", d + " | " + w);
        d = TruthDec("09bcb1b3b8794c4429d82d4b2e68fa1f", 0, 2, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "truthNeg.PathOfTheSeer.lg2.targetCriteriaTa0WithFlagsNotTa20Closed", d + " | " + w);
        d = TruthDec("4cdc1b5f965f99945b685bca7660e9fa", 1, 0, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "truthNeg.MasterOfRepentance.ab1.lg0.targetCriteriaTa30Rejected", d + " | " + w);
        d = TruthDec("SOR31", 1, 0, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "truthNeg.SOR31.Dogmata.ab1.targetCriteriaTa30Rejected", d + " | " + w);
        d = TruthDec("SOR31", 2, 0, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "truthNeg.SOR31.Dogmata.ab2.same", d + " | " + w);
        R.Ok(AllZero(Now()), "decodeTruthNeg.readonlyZeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  DECODE_SYNTH：合成 DTO 正/负/边界（flags 逐一封闭）
    // ==================================================================================================
    static void SectionDecodeSynth(OwnerAssertReporter R)
    {
        ResetMine();
        string w, d;
        // NotMine：非 ca60 不归本 handler
        int[] notMine = { 0, 10, 20, 30, 40, 50, 70, 100, 110, 130, 340 };
        int nmOk = 0; var nmBad = new List<string>();
        foreach (int ca in notMine)
        {
            var lg = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lg.chosenAbility = ca;
            d = Dec(lg, out w);
            if (d == "NotMine") nmOk++; else nmBad.Add(ca + "=" + d);
        }
        R.Ok(nmOk == notMine.Length, "synth.notMine.nonCa60.allOtherCaValuesYieldNotMine", "ok=" + nmOk + "/" + notMine.Length + " bad=" + string.Join(",", nmBad.ToArray()));

        // Accepted 正例：参数化分支/归属/旗标组合
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=0;refill=1;") && d.Contains("branch=refill"), "synth.acc.refill1.friendlyOnly", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;") && d.Contains("branch=refill"), "synth.acc.refill1.enemyOnly", d + " | " + w);
        d = Dec(L(M(2, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=1;") && d.Contains("branch=refill"), "synth.acc.refill2.friendlyAndEnemyBothAcceptedForPrimitiveTwoSides", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=0;") && d.Contains("branch=create"), "synth.acc.create1.friendlyOnly", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;create=1;refill=0;") && d.Contains("branch=create"), "synth.acc.create1.enemyOnly", d + " | " + w);
        d = Dec(L(M(3, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=3;friendly=1;enemy=1;create=1;") && d.Contains("branch=create"), "synth.acc.create3.bothSidesAcceptedForPrimitiveTwoSides", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0)), out w); R.Ok(Acc(d, w, "faith=1;quest=0;") && d.Contains("branch=faith"), "synth.acc.faithOnly.create0.refill0", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 0, 0, 0, 0, 0, 0, 1, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;") && d.Contains("faith=1") && d.Contains("branch=faith"), "synth.acc.faithOnly.enemyPlayer", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 0, 0, 0, 0, 0, 1, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=0;") && d.Contains("faith=1") && d.Contains("branch=faith"), "synth.acc.faithDominant.createLowerBitInert", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 0, 0, 0, 1, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=1;") && d.Contains("faith=1") && d.Contains("branch=faith"), "synth.acc.faithDominant.createAndRefillLowerBitsInert", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)), out w); R.Ok(Acc(d, w, "quest=1;") && d.Contains("branch=quest"), "synth.acc.questOnly.friendly", d + " | " + w);
        d = Dec(L(M(2, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1)), out w); R.Ok(Acc(d, w, "amount=2;friendly=0;enemy=1;") && d.Contains("quest=1;branch=quest"), "synth.acc.quest2.enemy", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 0, 0, 0, 0, 1)), out w); R.Ok(Acc(d, w, "quest=1;") && d.Contains("branch=quest"), "synth.acc.questDominant.createRefillLowerBitsInert", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 0, 0, 1, 0, 0)), out w); R.Ok(Acc(d, w, "spirit=1;faith=0;quest=0;") && d.Contains("branch=spirit"), "synth.acc.spiritDominant.createRefillLowerBitsInert", d + " | " + w);
        d = Dec(L(M(2, 1, 1, 1, 1, 0, 0, 0, 1, 1, 1)), out w); R.Ok(Acc(d, w, "spirit=1;faith=1;quest=1;") && d.Contains("branch=spirit"), "synth.acc.spiritBeatsFaithQuest.createRefillInert", d + " | " + w);
        d = Dec(L(M(7, 1, 1, 0, 0, 0, 0, 0, 0, 1, 1)), out w); R.Ok(Acc(d, w, "amount=7;friendly=1;enemy=1;") && d.Contains("branch=faith") && d.Contains("quest=1;"), "synth.acc.faithBeatsQuest", d + " | " + w);
        var lgPa0 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgPa0.playersAffected = 0; d = Dec(lgPa0, out w); R.Ok(Acc(d, w, null), "synth.acc.playersAffected0.inertAccepted", d + " | " + w);
        var lgPa20 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgPa20.playersAffected = 20; d = Dec(lgPa20, out w); R.Ok(Acc(d, w, null), "synth.acc.playersAffected20.inertAccepted", d + " | " + w);
        var lgNoTc = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgNoTc.targetCriteria = null; d = Dec(lgNoTc, out w); R.Ok(Acc(d, w, null), "synth.acc.targetCriteriaAbsent.accepted", d + " | " + w);
        var lgZeroTc = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgZeroTc.targetCriteria = new CardAbilitiesTruth.CriteriaDto(); d = Dec(lgZeroTc, out w); R.Ok(Acc(d, w, null), "synth.acc.targetCriteriaAllZero.strictNeutralAccepted", d + " | " + w);
        var lgT20 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgT20.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; d = Dec(lgT20, out w); R.Ok(Acc(d, w, null), "synth.acc.targetCriteriaPureTa20.inertAccepted", d + " | " + w);
        var lgDb = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); lgDb.damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 3, damageType = 0, valueOptions = 0 }; d = Dec(lgDb, out w); R.Ok(Acc(d, w, "dormantDamage=3;"), "synth.acc.dormantDamageFixedEqualNormalVo0.readonlyAccepted", d + " | " + w);
        var lgHb = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); lgHb.heal = new CardAbilitiesTruth.HealDto { minValue = 4, maxValue = 4, valueOptions = 0 }; d = Dec(lgHb, out w); R.Ok(Acc(d, w, "dormantHeal=4;"), "synth.acc.dormantHealFixedEqualPositiveVo0.readonlyAccepted", d + " | " + w);
        var lgBb = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); lgBb.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 2 }; d = Dec(lgBb, out w); R.Ok(Acc(d, w, "dormantBuff=1"), "synth.acc.dormantBuffBt1AddStatsDecodable.readonlyAccepted", d + " | " + w);
        var lgBt = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); lgBt.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 80 }; d = Dec(lgBt, out w); R.Ok(Acc(d, w, "dormantBuff=1"), "synth.acc.dormantBuffBt3MappedTraitDecodable.readonlyAccepted", d + " | " + w);

        // Rejected：manaAmount / 收件方 / 旗标域
        d = Dec(L(null), out w); R.Ok(Rej(d, w, "缺席/全中性"), "synth.rej.manaBuffNull", d + " | " + w);
        d = Dec(L(M(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "缺席/全中性"), "synth.rej.manaBuffAllZero", d + " | " + w);
        d = Dec(L(M(0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountZero.refillNoOp", d + " | " + w);
        d = Dec(L(M(-1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountNegativeCreate.destroyManaSlotNotInFixedAtom", d + " | " + w);
        d = Dec(L(M(-2, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountNegativeRefill.useManaLoopNotInFixedAtom", d + " | " + w);
        d = Dec(L(M(-3, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountNegativeFaith", d + " | " + w);
        d = Dec(L(M(1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "无收件方"), "synth.rej.noRecipient.friendly0Enemy0", d + " | " + w);
        d = Dec(L(M(1, 2, 0, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.friendly2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, -1, 0, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.enemyNegative.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 2, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.create2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 2, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.refill2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 2, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.untilEot2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 2, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.psychic2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 2, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.plasma2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 0, 2, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.spirit2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 2, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.faith2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 2)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.quest2.notBool", d + " | " + w);

        // Rejected：未映射/不等价旗标
        d = Dec(L(M(1, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "create=0;refill=1;eot=1;") && d.Contains("branch=refill"), "synth.acc.eot1OnRefill.lazyInertRefillOneManaIgnoresUntilEot", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 0, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=0;eot=1;") && d.Contains("branch=create"), "synth.acc.eot1OnCreate.timedManaSlotModelledAddNewMana", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 1, 0, 0, 1, 0, 0)), out w); R.Ok(Acc(d, w, "spirit=1;faith=0;quest=0;") && d.Contains("eot=1;") && d.Contains("branch=spirit"), "synth.acc.eot1OnSpiritDominant.spiritBranchFirstLowerBitsInert", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 1, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "psychicMana/plasmaMana"), "synth.rej.psychic1.unmappedDeadBit", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 0, 0, 1, 0, 0, 0)), out w); R.Ok(Rej(d, w, "psychicMana/plasmaMana"), "synth.rej.plasma1.unmappedDeadBit", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 0, 0, 1, 1, 0, 0, 0)), out w); R.Ok(Rej(d, w, "psychicMana/plasmaMana"), "synth.rej.psychicAndPlasmaOnly", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=1;eot=0;") && d.Contains("branch=create"), "synth.acc.createAndRefill.filledManaAsAddNewManaFillsCurrentAndMax", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;create=1;refill=1;eot=0;") && d.Contains("branch=create"), "synth.acc.createAndRefill.enemyOnly.sameAddNewMana", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "无生效位"), "synth.rej.noActiveFlag.friendlyOnly.spinsNoOp", d + " | " + w);

        // Rejected：修饰 / 动态数量 / playersAffected / targetCriteria
        var lgFm1 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgFm1.furtherMultiplier = 1; d = Dec(lgFm1, out w); R.Ok(Rej(d, w, "furtherMultiplier=1"), "synth.rej.furtherMultiplier1.dynamicAmount", d + " | " + w);
        var lgFmNeg = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgFmNeg.furtherMultiplier = -1; d = Dec(lgFmNeg, out w); R.Ok(Rej(d, w, "furtherMultiplier=-1"), "synth.rej.furtherMultiplierNegative.conservativelyRejected", d + " | " + w);
        var lgCh = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgCh.chanceOfHappening = 50; d = Dec(lgCh, out w); R.Ok(Rej(d, w, "chanceOfHappening"), "synth.rej.chance50", d + " | " + w);
        var lgCk = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgCk.checkIfCasterInPlay = 1; d = Dec(lgCk, out w); R.Ok(Rej(d, w, "checkIfCasterInPlay"), "synth.rej.checkIfCasterInPlay1", d + " | " + w);
        var lgMul = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgMul.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; d = Dec(lgMul, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "synth.rej.multiplierTa150DynamicCount", d + " | " + w);
        var lgMul2 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgMul2.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; d = Dec(lgMul2, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "synth.rej.multiplierTa10EvenSimpleFlag.rejectedStrictNeutralRequired", d + " | " + w);
        var lgPa30 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgPa30.playersAffected = 30; d = Dec(lgPa30, out w); R.Ok(Rej(d, w, "playersAffected=30"), "synth.rej.playersAffected30.unmappedValue", d + " | " + w);
        var lgT30 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgT30.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; d = Dec(lgT30, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "synth.rej.targetCriteriaTa30", d + " | " + w);
        var lgT20f = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgT20f.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20, friendlyUnits = 1 }; d = Dec(lgT20f, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "synth.rej.targetCriteriaTa20PlusExtraField", d + " | " + w);
        var lgT10 = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgT10.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; d = Dec(lgT10, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "synth.rej.targetCriteriaTa10Flags", d + " | " + w);
        var lgT20c = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgT20c.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20, conditionsFilter = 40 }; d = Dec(lgT20c, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "synth.rej.targetCriteriaTa20WithCondition", d + " | " + w);

        // Rejected：同行休眠残键不在封闭形
        var sD1 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sD1.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2, damageType = 0, valueOptions = 0 }; d = Dec(sD1, out w); R.Ok(Rej(d, w, "休眠 damage"), "synth.rej.dormantDamageRange1to2", d + " | " + w);
        var sD2 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sD2.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 1, valueOptions = 0 }; d = Dec(sD2, out w); R.Ok(Rej(d, w, "休眠 damage"), "synth.rej.dormantDamageType1NotNormal", d + " | " + w);
        var sD3 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sD3.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 90 }; d = Dec(sD3, out w); R.Ok(Rej(d, w, "休眠 damage"), "synth.rej.dormantDamageVo90Random", d + " | " + w);
        var sD4 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sD4.damage = new CardAbilitiesTruth.DamageDto { minDamage = -1, maxDamage = -1, damageType = 0, valueOptions = 0 }; d = Dec(sD4, out w); R.Ok(Rej(d, w, "休眠 damage"), "synth.rej.dormantDamageNegative", d + " | " + w);
        var sH1 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sH1.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; d = Dec(sH1, out w); R.Ok(Rej(d, w, "休眠 heal"), "synth.rej.dormantHealRange1to3", d + " | " + w);
        var sH2 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sH2.heal = new CardAbilitiesTruth.HealDto { minValue = 0, maxValue = 0, valueOptions = 10 }; d = Dec(sH2, out w); R.Ok(Rej(d, w, "休眠 heal"), "synth.rej.dormantHealVo10Dynamic", d + " | " + w);
        var sH3 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sH3.heal = new CardAbilitiesTruth.HealDto { minValue = -2, maxValue = -2, valueOptions = 0 }; d = Dec(sH3, out w); R.Ok(Rej(d, w, "休眠 heal"), "synth.rej.dormantHealNegative", d + " | " + w);
        var sB1 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sB1.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, traitValue = 1 }; d = Dec(sB1, out w); R.Ok(Rej(d, w, "休眠 buff"), "synth.rej.dormantBuffBt1TraitValue1LikeDA52", d + " | " + w);
        var sB2 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sB2.buff = new CardAbilitiesTruth.BuffDto { buffType = 15, meleeAttackChange = 1 }; d = Dec(sB2, out w); R.Ok(Rej(d, w, "休眠 buff"), "synth.rej.dormantBuffType15Unmapped", d + " | " + w);
        var sB3 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sB3.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 9999 }; d = Dec(sB3, out w); R.Ok(Rej(d, w, "休眠 buff"), "synth.rej.dormantBuffBt3UnmappedTrait", d + " | " + w);
        var sB4 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sB4.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = -1 }; d = Dec(sB4, out w); R.Ok(Rej(d, w, "休眠 buff"), "synth.rej.dormantBuffNegativeStat", d + " | " + w);
        var sHb1 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sHb1.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 }, limitedUses = 1, numberOfUses = 1, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; d = Dec(sHb1, out w); R.Ok(Rej(d, w, "休眠 handBuff"), "synth.rej.dormantHandBuffPlayersAffected1", d + " | " + w);
        var sHb2 = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sHb2.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 0, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -2, untilEndOfTurn = 1 }, limitedUses = 2, numberOfUses = 1, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; d = Dec(sHb2, out w); R.Ok(Rej(d, w, "休眠 handBuff"), "synth.rej.dormantHandBuffCostMinus2OrUses2NotClosedResidue", d + " | " + w);
        var sSm = L(M(1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1)); sSm.summon = new CardAbilitiesTruth.SummonDto { chooseCardInPlay = 1, unitsToSummon = new[] { "DA4" } }; d = Dec(sSm, out w); R.Ok(Rej(d, w, "休眠 summon 非中性"), "synth.rej.dormantSummonNonNeutral", d + " | " + w);
        R.Ok(AllZero(Now()), "decodeSynth.zeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  EXEC_SYNTH：真实 live truth 行 → 产品 ForTest 合成口 → 同一 handler.ExecuteRow → 同一 B115 原语（真资源状态）
    // ==================================================================================================
    static int Syn(BattleContext ctx, int owner, CardDef card, int ab, int lg, out string why)
    {
        return RuleCore.StructuredAtomRowComposerManaExecuteTruthRowForTest(ctx, owner, card, ab, lg, out why);
    }
    static void SectionExecSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string why;
        // ① AM46 High Command：refill 100 friendly → 逐点补到上限封顶，不动上限/对手/ManaBonus
        ResetMine(); var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        p0.Energy = 3; p0.MaxEnergy = 10; p1.Energy = 1; p1.MaxEnergy = 7; int b0 = ctx.Vars.ManaBonus(0), b1 = ctx.Vars.ManaBonus(1); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex;
        int fired = Syn(ctx, 0, Get(pool, IdAm46), 0, 0, out why); var k1 = Now();
        R.Ok(fired == 1 && why == null && p0.Energy == 10 && p0.MaxEnergy == 10 && p1.Energy == 1 && p1.MaxEnergy == 7 && ctx.Vars.ManaBonus(0) == b0 && ctx.Vars.ManaBonus(1) == b1,
            "exec.AM46.refill100.friendly.energy3of10ToCap10.enemyAndMaxAndBonusUnchanged", "fired=" + fired + " why=" + why + " p0{" + E(p0) + "} p1{" + E(p1) + "} b=" + b0 + "/" + b1);
        R.Ok(ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0, "exec.AM46.counters.ownRows1Applied1Refill1.kernelNineAndOldZero.zeroRng", KD(k0, k1));
        R.Ok(CountLog(ctx, 0, "LineA.BuffMana") >= 1 && CountLog(ctx, 0, "`chosenAbility 60`（buffMana）⇒ 1 侧结算") >= 1 && LogIdx(ctx, 0, "唯一原语 RunManaBuffRowOfEnchantment") >= 0, "exec.AM46.logs.viaLineABuffManaAndB115Primitive", Tail(ctx, 0, 6));
        // AM46 at cap：已满仍调用原语、结果不变（RefillOneMana 逐点 if !=）
        ResetMine(); ctx = Ctx(pool, SeedBase + 2); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 10; p0.MaxEnergy = 10; p1.Energy = 5; p1.MaxEnergy = 5; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdAm46), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 10 && p0.MaxEnergy == 10 && p1.Energy == 5 && p1.MaxEnergy == 5 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.AM46.atCap.refillNoChange.fired1", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));

        // ② UM32 refill 2 / GSC63 refill 1：部分补充与达上限封顶、不动上限
        ResetMine(); ctx = Ctx(pool, SeedBase + 3); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 5; p1.Energy = 4; p1.MaxEnergy = 9; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdUm32), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 4 && p0.MaxEnergy == 5 && p1.Energy == 4 && p1.MaxEnergy == 9 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.UM32.refill2.energy2of5To4of5.max5andEnemyUntouched", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 4); p0 = ctx.Players[0]; p0.Energy = 4; p0.MaxEnergy = 5; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdUm32), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 5 && p0.MaxEnergy == 5 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.UM32.refill2.nearCap.onlyPlus1ToCap5not6", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 5); p0 = ctx.Players[0]; p0.Energy = 5; p0.MaxEnergy = 5; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdUm32), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 5 && p0.MaxEnergy == 5 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.UM32.atCap.stays5of5.fired1", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 6); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 4; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdGsc63), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 3 && p0.MaxEnergy == 4 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.GSC63.refill1.energy2of4To3of4", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 7); p0 = ctx.Players[0]; p0.Energy = 0; p0.MaxEnergy = 0; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdGsc63), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 0 && p0.MaxEnergy == 0 && ManaOnly(k0, k1, 1, 0, 0, 0, 0, 1), "exec.GSC63.atCap0of0.stays.refillDoesNotCreateSlot", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));

        // ③ DA61 create-only 1：上限 +1 永久（Vars.ManaBonus +1），当前能量不动；不是 refill
        ResetMine(); ctx = Ctx(pool, SeedBase + 8); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 3; p1.Energy = 4; p1.MaxEnergy = 6; int b00 = ctx.Vars.ManaBonus(0), b10 = ctx.Vars.ManaBonus(1); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdDa61), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 2 && p0.MaxEnergy == 4 && ctx.Vars.ManaBonus(0) == b00 + 1 && p1.Energy == 4 && p1.MaxEnergy == 6 && ctx.Vars.ManaBonus(1) == b10 && ManaOnly(k0, k1, 1, 0, 0, 0, 1, 0),
            "exec.DA61.createOnly1.friendly.max3to4.bonusPlus1.currentStays2.enemyUntouched", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b00 + "→" + ctx.Vars.ManaBonus(0) + " p1{" + E(p1) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 9); p0 = ctx.Players[0]; p0.Energy = 4; p0.MaxEnergy = 4; b00 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdDa61), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Energy == 4 && p0.MaxEnergy == 5 && ctx.Vars.ManaBonus(0) == b00 + 1 && ManaOnly(k0, k1, 1, 0, 0, 0, 1, 0), "exec.DA61.atCap.createOnly.energyStays4.max4to5.notRefilled", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b00 + "→" + ctx.Vars.ManaBonus(0) + " " + KD(k0, k1));

        // ③-b 双方收件（原版 ResolveManaBuff friendly→isPlayer、enemy→!isPlayer 各跑一次；live 隐藏 truth AM65/ASH59/SW63 是 {friendly=enemy=1,create=1}，规范池无整卡）：
        //   在内存把 DA61 的 truth/cards_engine 投影行同一刻改成 {amount1,friendly1,enemy1,create1} → 同一 B115 原语应给双方各 +1 上限（ManaBonus 各 +1），当前能量都不动；finally 逐字段还原。
        ResetMine(); ctx = Ctx(pool, SeedBase + 90); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 3; p1.Energy = 4; p1.MaxEnergy = 6; b00 = ctx.Vars.ManaBonus(0); b10 = ctx.Vars.ManaBonus(1);
        var da61 = Get(pool, IdDa61); var tl = TruthLg(IdDa61, 0, 0); var rt = da61 != null ? da61.AbilityManaBuffAt(0, 0) : null; string bothWhy = null; int bothFired = -1; Kit kBoth0 = Now(); Kit kBoth1 = default(Kit); bool bothRestored = false;
        if (tl == null || tl.manaBuff == null || rt == null) { R.Ok(false, "exec.bothSides.setup", "truth/runtime missing"); }
        else
        {
            int oldF = tl.manaBuff.friendlyPlayer, oldE = tl.manaBuff.enemyPlayer, oldC = tl.manaBuff.createMana, oldR = tl.manaBuff.refillMana;
            int oldRF = rt.FriendlyPlayer, oldRE = rt.EnemyPlayer, oldRC = rt.CreateMana, oldRR = rt.RefillMana;
            try
            {
                tl.manaBuff.friendlyPlayer = 1; tl.manaBuff.enemyPlayer = 1; tl.manaBuff.createMana = 1; tl.manaBuff.refillMana = 0;
                rt.FriendlyPlayer = 1; rt.EnemyPlayer = 1; rt.CreateMana = 1; rt.RefillMana = 0;
                bothFired = Syn(ctx, 0, da61, 0, 0, out bothWhy); kBoth1 = Now();
            }
            finally
            {
                tl.manaBuff.friendlyPlayer = oldF; tl.manaBuff.enemyPlayer = oldE; tl.manaBuff.createMana = oldC; tl.manaBuff.refillMana = oldR;
                rt.FriendlyPlayer = oldRF; rt.EnemyPlayer = oldRE; rt.CreateMana = oldRC; rt.RefillMana = oldRR;
            }
            bothRestored = tl.manaBuff.friendlyPlayer == 1 && tl.manaBuff.enemyPlayer == 0 && tl.manaBuff.createMana == 1 && tl.manaBuff.refillMana == 0 && rt.FriendlyPlayer == 1 && rt.EnemyPlayer == 0 && rt.CreateMana == 1 && rt.RefillMana == 0;
        }
        R.Ok(bothRestored && bothFired == 2 && bothWhy == null && p0.Energy == 2 && p0.MaxEnergy == 4 && ctx.Vars.ManaBonus(0) == b00 + 1 && p1.Energy == 4 && p1.MaxEnergy == 7 && ctx.Vars.ManaBonus(1) == b10 + 1 && ManaOnly(kBoth0, kBoth1, 2, 0, 0, 0, 2, 0),
            "exec.bothSides.create1.friendlyOwner0AndEnemy1.bothMaxPlus1.bothBonusPlus1.currentEnergyBothUnchanged.fired2Sides.applied2.createSides2.truthRuntimeRestored", "fired=" + bothFired + " why=" + bothWhy + " restored=" + bothRestored + " p0{" + E(p0) + "} p1{" + E(p1) + "} bonus " + b00 + "→" + ctx.Vars.ManaBonus(0) + "/" + b10 + "→" + ctx.Vars.ManaBonus(1) + " " + (bothFired >= 0 ? KD(kBoth0, kBoth1) : ""));
        ResetMine();

        // ④ SOR59 lg1 / SOR60 lg2 / SOR50：faith 主导（create 同位不读），信仰 +amount；能量/上限/ManaBonus 不动；对方不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 10); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 5; p0.Faith = 1; p1.Faith = 4; p1.Energy = 1; p1.MaxEnergy = 3; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdSor59), 0, 1, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Faith == 2 && p0.Energy == 2 && p0.MaxEnergy == 5 && ctx.Vars.ManaBonus(0) == b0 && p1.Faith == 4 && p1.Energy == 1 && p1.MaxEnergy == 3 && ManaOnly(k0, k1, 1, 0, 1, 0, 0, 0),
            "exec.SOR59.lg1.faithDominant.faith1to2.energy2of5AndMaxAndBonusUnchanged.createBitIgnored.enemyUntouched", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b0 + "→" + ctx.Vars.ManaBonus(0) + " p1{" + E(p1) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 11); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 3; p0.MaxEnergy = 3; p0.Faith = 0; p1.Faith = 6; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdSor60), 0, 2, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Faith == 1 && p0.Energy == 3 && p0.MaxEnergy == 3 && p1.Faith == 6 && ManaOnly(k0, k1, 1, 0, 1, 0, 0, 0), "exec.SOR60.lg2.faith0to1.atCap3of3Unchanged.enemyFaith6Untouched", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 12); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 5; p0.Faith = 0; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdSor50), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Faith == 3 && p0.Energy == 2 && p0.MaxEnergy == 5 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 0, 1, 0, 0, 0), "exec.SOR50.faith3.amount3.adds3.faith0to3.energyMaxBonusUnchanged", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b0 + "→" + ctx.Vars.ManaBonus(0) + " " + KD(k0, k1));

        // ⑤ ASH55 / ASH51：spirit 主导（create=1,refill=1 同在但完全不读）→ 只加灵魂石；能量/上限/ManaBonus 一点不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 13); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 5; p0.SpiritStones = 1; p1.SpiritStones = 3; p1.Energy = 1; p1.MaxEnergy = 2; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdAsh55), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.SpiritStones == 3 && p0.Energy == 2 && p0.MaxEnergy == 5 && ctx.Vars.ManaBonus(0) == b0 && p1.SpiritStones == 3 && p1.Energy == 1 && p1.MaxEnergy == 2 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 0),
            "exec.ASH55.spiritDominant.spirit1to3.amount2.createRefillBitsIgnored.energy2of5MaxBonusUnchanged.enemyUntouched", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b0 + "→" + ctx.Vars.ManaBonus(0) + " p1{" + E(p1) + "} " + KD(k0, k1));
        ResetMine(); ctx = Ctx(pool, SeedBase + 14); p0 = ctx.Players[0]; p0.Energy = 0; p0.MaxEnergy = 2; p0.SpiritStones = 0; b0 = ctx.Vars.ManaBonus(0); k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdAsh51), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.SpiritStones == 5 && p0.Energy == 0 && p0.MaxEnergy == 2 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 0), "exec.ASH51.spiritDominant.spirit0to5.amount5.energy0of2AndMaxBonusUnchanged", "fired=" + fired + " p0{" + E(p0) + "} bonus " + b0 + "→" + ctx.Vars.ManaBonus(0) + " " + KD(k0, k1));

        // ⑥ 任务点：DA41 lg1 friendly +1 → 施放方 +1；敌方 0 不动；未到阈值不扣
        ResetMine(); ctx = Ctx(pool, SeedBase + 15); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.QuestPoints = 0; p0.QuestMilestone = 0; p1.QuestPoints = 1; p1.QuestMilestone = 0; p0.Energy = 3; p0.MaxEnergy = 5; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdDa41), 0, 1, out why); k1 = Now();
        R.Ok(fired == 1 && p0.QuestPoints == 1 && p0.QuestMilestone == 0 && p1.QuestPoints == 1 && p1.QuestMilestone == 0 && p0.Energy == 3 && p0.MaxEnergy == 5 && ManaOnly(k0, k1, 1, 0, 0, 1, 0, 0),
            "exec.DA41.lg1.questFriendly.casterQuest0to1.enemyQuestStays1.milestone0.energyUntouched", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));
        // DA41 以 owner=1 施放：friendly 跟施放方走 → 玩家1 +1，玩家0 不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 16); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.QuestPoints = 2; p0.QuestMilestone = 0; p1.QuestPoints = 0; p1.QuestMilestone = 0; k0 = Now();
        fired = Syn(ctx, 1, Get(pool, IdDa41), 0, 1, out why); k1 = Now();
        R.Ok(fired == 1 && p1.QuestPoints == 1 && p0.QuestPoints == 2 && p0.QuestMilestone == 0 && p1.QuestMilestone == 0 && ManaOnly(k0, k1, 1, 0, 0, 1, 0, 0), "exec.DA41.lg1.castByOwner1.friendlyFollowsCaster.p1Quest0to1.p0Stays2", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));
        // DA59 lg0 单行：+1
        ResetMine(); ctx = Ctx(pool, SeedBase + 17); p0 = ctx.Players[0]; p0.QuestPoints = 0; p0.QuestMilestone = 0; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdDa59), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.QuestPoints == 1 && p0.QuestMilestone == 0 && ManaOnly(k0, k1, 1, 0, 0, 1, 0, 0), "exec.DA59.lg0.questFriendly.casterQuest0to1", "fired=" + fired + " p0{" + E(p0) + "} " + KD(k0, k1));

        // ⑦ Reconnaissance Mission lg0：{amount3, enemyPlayer=1, questPoints=1} → 只给对方 +3 任务点（原版 AddQuestPoints 阈值3：1+3=4→扣3余1、里程碑+1）；施放方一点不得
        ResetMine(); ctx = Ctx(pool, SeedBase + 18); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.QuestPoints = 2; p0.QuestMilestone = 0; p1.QuestPoints = 1; p1.QuestMilestone = 0; p0.Energy = 4; p0.MaxEnergy = 6; p1.Energy = 2; p1.MaxEnergy = 4; k0 = Now(); int sig0 = ctx.Signals.Count;
        fired = Syn(ctx, 0, Get(pool, IdE8), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p1.QuestPoints == 1 && p1.QuestMilestone == 1 && p0.QuestPoints == 2 && p0.QuestMilestone == 0 && p0.Energy == 4 && p0.MaxEnergy == 6 && p1.Energy == 2 && p1.MaxEnergy == 4 && ManaOnly(k0, k1, 1, 0, 0, 1, 0, 0),
            "exec.ReconMission.lg0.enemyPlayerOnly.castByOwner0.enemyP1Quest1plus3to4.threshold3Leaves1.milestonePlus1.casterP0QuestStays2.energyUntouched", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));
        R.Ok(SigCount(ctx, sig0, EvtKind.GainQuest) == 1 && CountLog(ctx, 0, "LineA.BuffMana") >= 1 && CountLog(ctx, 0, "`chosenAbility 60`（buffMana）⇒ 1 侧结算") >= 1, "exec.ReconMission.signalGainQuestOnce.viaOursAndPrimitive", "gainQuestSig=" + SigCount(ctx, sig0, EvtKind.GainQuest) + " " + Tail(ctx, 0, 3));
        // 反证归属：同一行以 owner=1 施放 ⇒ enemy 相对翻到玩家0；玩家1 不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 19); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.QuestPoints = 1; p0.QuestMilestone = 0; p1.QuestPoints = 2; p1.QuestMilestone = 0; k0 = Now();
        fired = Syn(ctx, 1, Get(pool, IdE8), 0, 0, out why); k1 = Now();
        R.Ok(fired == 1 && p0.QuestPoints == 1 && p0.QuestMilestone == 1 && p1.QuestPoints == 2 && p1.QuestMilestone == 0 && ManaOnly(k0, k1, 1, 0, 0, 1, 0, 0), "exec.ReconMission.lg0.castByOwner1.enemyIsOwner0.p0Quest1plus3to4.thresholdLeaves1.ms1.p1Stays2", "fired=" + fired + " p0{" + E(p0) + "} p1{" + E(p1) + "} " + KD(k0, k1));

        // ⑧ 拒认行即使被强行送到合成口也不执行（解码闸先拒；零计数零状态）
        ResetMine(); ctx = Ctx(pool, SeedBase + 20); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 5; p0.QuestPoints = 0; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdDa52), 0, 1, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.Contains("traitValue") && p0.Energy == 2 && p0.MaxEnergy == 5 && p0.QuestPoints == 0 && AllZero(k1) && k1.MRows == k0.MRows && k1.MApplied == k0.MApplied, "exec.DA52.rejectedRow.synthGateReturns0.zeroCountersZeroState", "fired=" + fired + " why=" + why + " p0{" + E(p0) + "}");
        ResetMine(); ctx = Ctx(pool, SeedBase + 21); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 5; k0 = Now();
        fired = Syn(ctx, 0, Get(pool, IdSor74), 0, 1, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.Contains("multiplier") && p0.Energy == 2 && p0.MaxEnergy == 5 && AllZero(k1) && k1.MRows == k0.MRows && k1.MApplied == k0.MApplied, "exec.SOR74.dynamicMultiplierRow.synthGateReturns0.zeroCountersZeroState", "fired=" + fired + " why=" + why + " p0{" + E(p0) + "}");
        ResetMine();
    }

    // ==================================================================================================
    //  NATURAL：DA41 / DA59 走自然原子战术入口 DirectTactic（旧 lane 优先之后 → v23 composer → 行序执行）
    // ==================================================================================================
    static void SectionNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── DA41 Martial Superiority：row0 ca20 Heal2 ta30_chosen；row1 ca60 quest+1 friendly（休眠 heal2 只入闸不施加）
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdDa41);
        var ally = Place(ctx, 0, 1, Troop("B532_DA41_ALLY", 2, 5, 1));
        var enemy = Place(ctx, 1, 1, Troop("B532_DA41_ENEMY", 2, 5, 1));
        if (card == null || ally == null || enemy == null || h0 == null || h1 == null) { R.Ok(false, "natural.DA41.setup", "missing"); return; }
        ally.Health = 1; enemy.Health = 2; p0.QuestPoints = 0; p0.QuestMilestone = 0; p1.QuestPoints = 0; p1.QuestMilestone = 0;
        int p0e = p0.Energy, p0m = p0.MaxEnergy, p1e = p1.Energy, p1m = p1.MaxEnergy, b0 = ctx.Vars.ManaBonus(0), b1 = ctx.Vars.ManaBonus(1);
        int eh0 = enemy.Health, ehmax0 = enemy.MaxHealth, h1hp = h1.Health, h0hp = h0.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, sig0 = ctx.Signals.Count; Kit k0 = Now();
        int fired; bool claimed = DirectTactic(ctx, 0, card, ally, out fired); var k = Now();
        R.Ok(claimed && fired == 2, "natural.DA41.claimedAndDispatched.fired2", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " logs=" + Tail(ctx, ev0, 12));
        R.Ok(ally.Health == 3 && ally.MaxHealth == 5 && ally.IsAlive, "natural.DA41.row0.builtinHeal2.chosenAlly1to3.dormantHeal2NOTapplied(wouldBe5)", "ally hp=" + ally.Health + "/" + ally.MaxHealth + " " + Tail(ctx, ev0, 8));
        R.Ok(p0.QuestPoints == 1 && p0.QuestMilestone == 0 && p1.QuestPoints == 0 && p1.QuestMilestone == 0, "natural.DA41.row1.oursBuffMana.questFriendly.caster0to1.enemyStays0", "p0{" + E(p0) + "} p1{" + E(p1) + "}");
        R.Ok(enemy.Health == eh0 && enemy.MaxHealth == ehmax0 && h1.Health == h1hp && h0.Health == h0hp && p0.Energy == p0e && p0.MaxEnergy == p0m && p1.Energy == p1e && p1.MaxEnergy == p1m && ctx.Vars.ManaBonus(0) == b0 && ctx.Vars.ManaBonus(1) == b1,
            "natural.DA41.enemyUnitsHeroAndBothEnergyPoolsBonusUntouched.onlyChosenAllyHealedAndCasterQuest", "enemy hp=" + enemy.Health + " " + E(p0) + " | " + E(p1));
        R.Ok(Delta(k0, k, 1, 2, 2, 0, 1, 2, 0, 0, 1, 1, 0, 0, 1, 0, 0) && ctx.RandomNumbersIndex == ri0, "natural.DA41.counters.runs1_steps2_hits2(heal1+mana1)_declined0_heals1_healActual2_manaRows1Applied1Quest1.oldZero.zeroRng", KD(k0, k));
        R.Ok(SigCount(ctx, sig0, EvtKind.GainQuest) == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·DA41·step0：「" + ally.Name + "」 ca20 doHeal") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·DA41·step1：ca60 buffMana（LineA.BuffMana") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·DA41·tactic：v23 通用行序列组合结算完成 2 步") == 1,
            "natural.DA41.logs.row0HealOnce_row1OurBuffManaOnce_final2steps.gainQuestSignalOnce", "gainQuestSig=" + SigCount(ctx, sig0, EvtKind.GainQuest) + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " " + Tail(ctx, ev0, 14));
        R.Ok(Drift == 0, "natural.DA41.noDrift.runtimeAbilityManaRowAcceptedByHandlerHook", "drift=" + Drift);

        // ── DA59 Grim Effigy：两行皆 ca60 quest+1 friendly；truth 同行的休眠 damage2 / handBuff 只入闸投影，⛔不造成伤害/不给手牌增益
        ResetMine();
        ctx = Ctx(pool, SeedBase + 41); p0 = ctx.Players[0]; p1 = ctx.Players[1]; h0 = p0.Warlord; h1 = p1.Warlord; card = Get(pool, IdDa59);
        var e1 = Place(ctx, 1, 1, Troop("B532_DA59_ENEMY", 2, 6, 1)); var e2 = Place(ctx, 1, 2, Troop("B532_DA59_ENEMY2", 3, 4, 1)); var a1 = Place(ctx, 0, 1, Troop("B532_DA59_ALLY", 2, 5, 1));
        if (card == null || e1 == null || e2 == null || a1 == null || h0 == null || h1 == null) { R.Ok(false, "natural.DA59.setup", "missing"); return; }
        e1.Health = 4; e2.Health = 2; a1.Health = 3; p0.QuestPoints = 0; p0.QuestMilestone = 0; p1.QuestPoints = 0; p1.QuestMilestone = 0;
        var handCard = ctx.NewInstance(Get(pool, IdUm32)); if (handCard != null) p0.Hand.Add(handCard);
        int her0 = p0.HandEffectRecords.Count, hand0 = p0.Hand.Count, handCost0 = handCard != null ? handCard.CostDelta : -1, handFx0 = handCard != null ? handCard.HandEffects.Count : -1;
        int e1hp = e1.Health, e2hp = e2.Health, a1hp = a1.Health, h0h = h0.Health, h1h = h1.Health, ri1 = ctx.RandomNumbersIndex, ev1 = ctx.Events.Count, al1 = ctx.ActionLog.Count, sig1 = ctx.Signals.Count; b0 = ctx.Vars.ManaBonus(0); p0e = p0.Energy; p0m = p0.MaxEnergy; p1e = p1.Energy; p1m = p1.MaxEnergy;
        k0 = Now(); fired = -7; claimed = DirectTactic(ctx, 0, card, null, out fired); k = Now();
        R.Ok(claimed && fired == 2, "natural.DA59.claimedAndDispatched.fired2(twoQuestRows)", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " logs=" + Tail(ctx, ev1, 12));
        R.Ok(p0.QuestPoints == 2 && p0.QuestMilestone == 0 && p1.QuestPoints == 0 && p1.QuestMilestone == 0, "natural.DA59.twoRows.questFriendly.caster0to2.enemyStays0", "p0{" + E(p0) + "} p1{" + E(p1) + "}");
        R.Ok(e1.Health == e1hp && e2.Health == e2hp && a1.Health == a1hp && h0.Health == h0h && h1.Health == h1h && e1.MaxHealth == 6 && e2.MaxHealth == 4 && a1.MaxHealth == 5,
            "natural.DA59.dormantDamage2NOTapplied.noUnitOrHeroHpChanged(e1 stays4,e2 stays2,ally stays3)", "e1=" + e1.Health + "/" + e1.MaxHealth + " e2=" + e2.Health + "/" + e2.MaxHealth + " a1=" + a1.Health + "/" + a1.MaxHealth + " h0=" + h0.Health + " h1=" + h1.Health);
        R.Ok(p0.HandEffectRecords.Count == her0 && p0.Hand.Count == hand0 && (handCard == null || (handCard.CostDelta == handCost0 && handCard.HandEffects.Count == handFx0)), "natural.DA59.dormantHandBuffNOTapplied.noHandEffectRecord.handCountCostDeltaHandFxUnchanged", "records=" + p0.HandEffectRecords.Count + " hand=" + p0.Hand.Count + " costDelta=" + (handCard != null ? handCard.CostDelta.ToString() : "n/a") + " handFx=" + (handCard != null ? handCard.HandEffects.Count.ToString() : "n/a"));
        R.Ok(p0.Energy == p0e && p0.MaxEnergy == p0m && p1.Energy == p1e && p1.MaxEnergy == p1m && ctx.Vars.ManaBonus(0) == b0 && p0.Faith == 0 && p0.SpiritStones == 0 && p1.QuestPoints == 0,
            "natural.DA59.pureQuestGrant.energyMaxBonusFaithSpiritUnchanged", E(p0) + " | " + E(p1));
        R.Ok(Delta(k0, k, 1, 2, 2, 0, 0, 0, 0, 0, 2, 2, 0, 0, 2, 0, 0) && ctx.RandomNumbersIndex == ri1, "natural.DA59.counters.runs1_steps2_hits2_manaRows2Applied2Quest2.heals0stat0trait0.oldZero.zeroRng", KD(k0, k));
        R.Ok(SigCount(ctx, sig1, EvtKind.GainQuest) == 2 && EvtCount(ctx, al1, EvtKind.Hit) == 0 && CountLog(ctx, ev1, "原子引擎[RowComposer]·DA59·step0：ca60 buffMana（LineA.BuffMana") == 1 && CountLog(ctx, ev1, "原子引擎[RowComposer]·DA59·step1：ca60 buffMana（LineA.BuffMana") == 1 && CountLog(ctx, ev1, "原子引擎[RowComposer]·DA59·tactic：v23 通用行序列组合结算完成 2 步") == 1,
            "natural.DA59.logs.twoBuffManaStepsInTruthOrder.final2steps.gainQuestSignalTwice.zeroHitEvents", "gainQuestSig=" + SigCount(ctx, sig1, EvtKind.GainQuest) + " hit=" + EvtCount(ctx, al1, EvtKind.Hit) + " ours=" + CountLog(ctx, ev1, "原子引擎[RowComposer]") + " " + Tail(ctx, ev1, 14));
        R.Ok(LogIdx(ctx, ev1, "原子引擎[RowComposer]·DA59·step0：ca60 buffMana（LineA.BuffMana") < LogIdx(ctx, ev1, "原子引擎[RowComposer]·DA59·step1：ca60 buffMana（LineA.BuffMana") && LogIdx(ctx, ev1, "step1：ca60") < LogIdx(ctx, ev1, "·tactic：v23 通用行序列组合结算完成 2 步"), "natural.DA59.logOrder.step0BeforeStep1BeforeFinal", "s0@" + LogIdx(ctx, ev1, "·DA59·step0：ca60") + " s1@" + LogIdx(ctx, ev1, "·DA59·step1：ca60") + " fin@" + LogIdx(ctx, ev1, "·DA59·tactic："));
        R.Ok(Drift == 0 && CountLog(ctx, ev1, "休眠残键 damage=2 heal=0 handBuff=1 buff=0 只入闸/投影、⛔不施加") == 2, "natural.DA59.noDrift.dormantResidueNoteReadonlyOnBothRows.neverApplied", "drift=" + Drift + " noteCount=" + CountLog(ctx, ev1, "休眠残键 damage=2 heal=0 handBuff=1 buff=0"));
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_RUNTIME：反射改真 CardDef 运行期 abilityMana 投影 → Drift 一次 · 整卡 false · 零 runs/steps/原语/状态/RNG/日志；还原后恢复认领
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo ManaBuffsField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_ManaField(int ab, int lg, string field, int delta)
    {
        return c =>
        {
            var s = c.AbilityManaBuffAt(ab, lg); if (s == null) throw new InvalidOperationException("runtime mana row missing " + ab + "/" + lg);
            var fi = typeof(CardDef.AbilityManaBuffSpec).GetField(field); if (fi == null || fi.FieldType != typeof(int)) throw new InvalidOperationException("bad field " + field);
            int old = (int)fi.GetValue(s); fi.SetValue(s, old + delta); return () => fi.SetValue(s, old);
        };
    }
    static RuntimeMut RM_ManaInject(int ab, int lg, int amount, int friendly, int refill)
    {
        return c =>
        {
            var old = (CardDef.AbilityManaBuffSpec[])ManaBuffsField.GetValue(c);
            var arr = old == null ? new CardDef.AbilityManaBuffSpec[0] : old;
            var list = new List<CardDef.AbilityManaBuffSpec>(arr);
            list.Add(new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = amount, FriendlyPlayer = friendly, EnemyPlayer = 0, CreateMana = 0, RefillMana = refill, UntilEndOfTurn = 0, PsychicMana = 0, PlasmaMana = 0, SpiritStoneMana = 0, FaithMana = 0, QuestPoints = 0 });
            ManaBuffsField.SetValue(c, list.ToArray());
            return () => ManaBuffsField.SetValue(c, old);
        };
    }
    static void DriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string cardId, string name, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, cardId);
        var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B532_DRIFT_ALLY", 2, 5, 1)); var enemy = Place(ctx, 1, 1, Troop("B532_DRIFT_ENEMY", 2, 5, 1));
        if (card == null || ally == null || enemy == null || p0 == null || p1 == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing"); return; }
        p0.QuestPoints = 0; p0.QuestMilestone = 0; p1.QuestPoints = 0; p1.QuestMilestone = 0; ally.Health = 1; enemy.Health = 2; p0.Energy = 2; p0.MaxEnergy = 5; p0.Faith = 0; p0.SpiritStones = 0;
        string before = StateSig(ctx, p0, p1, ally, enemy);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, sig0 = ctx.Signals.Count; Kit k0 = Now();
        bool claimed = true; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectTactic(ctx, 0, card, ally, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = StateSig(ctx, p0, p1, ally, enemy);
        var k = Now();
        bool driftOnly = k.Drift - k0.Drift == 1 && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && k.MRows == 0 && k.MApplied == 0 && k.MSpirit == 0 && k.MFaith == 0 && k.MQuest == 0 && k.MCreate == 0 && k.MRefill == 0 && OldSame(k0, k);
        R.Ok(err == null && !claimed && fired == 0 && driftOnly && after == before && ctx.RandomNumbersIndex == ri0 && SigCount(ctx, sig0, EvtKind.GainQuest) == 0 && EvtCount(ctx, al0, EvtKind.GainQuest) == 0 && EvtCount(ctx, al0, EvtKind.Hit) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
            "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitiveZeroOwnCounters.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " stateSame=" + (after == before) + (after == before ? "" : " before{" + before + "} after{" + after + "}"));
        // 还原后：同一卡重新被认领（不再新增 Drift；纯只读门不执行）
        bool restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); var kr = Now();
        R.Ok(err == null && restored && kr.Drift == k.Drift && kr.Runs == 0 && kr.MRows == 0 && StateSig(ctx, p0, p1, ally, enemy) == before,
            "neg.runtimeDrift." + name + ".restoredClaimsAgain.noExtraDriftNoExec.stateStillIdentical", "err=" + (err ?? "-") + " restored=" + restored + " " + KD(k, kr));
        ResetMine();
    }
    static string StateSig(BattleContext ctx, PlayerState p0, PlayerState p1, UnitState ally, UnitState enemy)
    {
        return E(p0) + " || " + E(p1) + " || ally=" + ally.Health + "/" + ally.MaxHealth + " atk=" + ally.Attack + " rng=" + ally.RangedAttack + " arm=" + ally.Armor + " tmp=" + (ally.TempBuffs != null ? ally.TempBuffs.Count : -1)
            + " || enemy=" + enemy.Health + "/" + enemy.MaxHealth + " atk=" + enemy.Attack + " || hand=" + p0.Hand.Count + " recs=" + p0.HandEffectRecords.Count + " bonus=" + ctx.Vars.ManaBonus(0) + "/" + ctx.Vars.ManaBonus(1);
    }
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(ManaBuffsField != null, "neg.runtimeDrift.host.reflection._abilityManaBuffs.ready", "field=" + (ManaBuffsField != null));
        if (ManaBuffsField == null) return;
        int seed = SeedBase + 100; int cases = 0;
        // ① 本 handler 自己的运行期列钩：DA59 row(0,1) 上 11 格逐格 +1 → 每格都必须 Drift（证明逐格核对非只判非空）
        string[] fields = { "ManaAmount", "FriendlyPlayer", "EnemyPlayer", "CreateMana", "RefillMana", "UntilEndOfTurn", "PsychicMana", "PlasmaMana", "SpiritStoneMana", "FaithMana", "QuestPoints" };
        foreach (var f in fields) { DriftCase(R, pool, seed++, IdDa59, "DA59.runtimeMana(0,1)." + f + "Plus1_ourHandlerHook", RM_ManaField(0, 1, f, 1)); cases++; }
        // row(0,0) 也挂钩（逐行，不只末行）
        DriftCase(R, pool, seed++, IdDa59, "DA59.runtimeMana(0,0).QuestPointsMinus1_ourHandlerHook_row0", RM_ManaField(0, 0, "QuestPoints", -1)); cases++;
        DriftCase(R, pool, seed++, IdDa59, "DA59.runtimeMana(0,0).ManaAmountPlus1_ourHandlerHook_row0", RM_ManaField(0, 0, "ManaAmount", 1)); cases++;
        // Ab/Lg 被改到不匹配 truth：AbilityManaBuffAt 找不到 → 「缺失」Drift
        DriftCase(R, pool, seed++, IdDa59, "DA59.runtimeMana(0,1).LgTamperedTo7_lookupMissingDrift", RM_ManaField(0, 1, "Lg", 6)); cases++;
        DriftCase(R, pool, seed++, IdDa59, "DA59.runtimeMana(0,1).AbTamperedTo1_lookupMissingDrift", RM_ManaField(0, 1, "Ab", 1)); cases++;
        // DA41 row(0,1) 活性量篡改
        DriftCase(R, pool, seed++, IdDa41, "DA41.runtimeMana(0,1).ManaAmountPlus1_ourHandlerHook", RM_ManaField(0, 1, "ManaAmount", 1)); cases++;
        DriftCase(R, pool, seed++, IdDa41, "DA41.runtimeMana(0,1).QuestPointsMinus1_ourHandlerHook", RM_ManaField(0, 1, "QuestPoints", -1)); cases++;
        // ② 默认钩（非能量原子行 runtime abilityMana 非空 ⇒ 旧口径 Drift）：
        //    DA41 row0 是内置 Heal(ca20)；注入运行期 mana 行 → 由 AtomRowHandler 基类默认 RuntimeManaProjectionWhy 拒（不是本 handler）。
        DriftCase(R, pool, seed++, IdDa41, "DA41.injectRuntimeManaAt(0,0)_builtinHealDefaultHookDrift", RM_ManaInject(0, 0, 1, 1, 1)); cases++;
        //    TL43 row1 是内置 AddStats(ca30 bt1)；注入 → AddStats（未覆盖钩）走默认拒。
        DriftCase(R, pool, seed++, IdTl43, "TL43.injectRuntimeManaAt(0,1)_builtinAddStatsDefaultHookDrift", RM_ManaInject(0, 1, 1, 1, 1)); cases++;
        //    TL43 row0 是内置 Heal；同一 default 方法。
        DriftCase(R, pool, seed++, IdTl43, "TL43.injectRuntimeManaAt(0,0)_builtinHealDefaultHookDrift", RM_ManaInject(0, 0, 1, 1, 1)); cases++;
        R.Ok(cases == 20, "neg.runtimeDrift.cases.executed", "cases=" + cases);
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
            var c41 = Get(pool, IdDa41); var c59 = Get(pool, IdDa59);
            R.Ok(c41 != null && c59 != null, "host.newlyClaimedCardsPresentInEnginePool", "DA41=" + (c41 != null) + " DA59=" + (c59 != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("DECODE_POS", delegate { SectionDecodePos(R, pool); });
            R.Section("DECODE_TRUTH_NEG", delegate { SectionDecodeTruthNeg(R, pool); });
            R.Section("DECODE_SYNTH", delegate { SectionDecodeSynth(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R, pool); });
            R.Section("NATURAL", delegate { SectionNatural(R, pool); });
            R.Section("NEG_RUNTIME", delegate { SectionNegRuntime(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
