// B499_AtomUnitAddTrait_Assert.cs — 会话496 · 原子引擎 v8：部队关键词路 lane `keyword_unit_addtrait`（ca40 buffSelf ta20 self 的 AddTrait 组合 · SOR27 永久 2 行 / GSC69 untilEndOfTurn 3 行）
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard 真手牌自然部署 → 真触发（SOR27：HurtWithSourceForTest 真伤害→Rage/Penitence；GSC69：面朝下伏击单位在自己回合 DeclareAttack 真攻击先翻开→Ambush→续攻）；
//   直接 ForTest 关键词入口只作边界/负例辅助。落状态全部复用既有唯一原语：TbApplyTrait（永久=Expiry TbPerm/timingBits0/无 TempBuff；untilEndOfTurn=Expiry TbUntilEndOfTurn/timingBits1/既有 IsKeyword TempBuff 回合末撤）。
//   · DATA：全池扫描 v8 lane 恰两卡 GSC69/SOR27；快照 Lane/Atom/Keyword/Trigger/Steps/形状/trait 号与原值/到期编码/四项增量全0；truth 机读 canon 逐字；运行期 trigger rows（含 SOR27 Pa0 / GSC69 Pa10 镜像）/ta20 self 投影/buffs/damage/conditions；
//           v1–v5 通用面仍恰旧 18 卡；v6 旧六卡；v7 旧六卡；新卡在通用/v6/v7 快照面为空；旧卡在 v8 面为空；TraitBuff W2 不认领这两张。
//   · POS ：SOR27 真手牌部署（6 费，4/5/0，7/7）→ 真受 2 伤存活 → Rage 触发：flank(460)=1、blast(350)=2（写入层数2），两条永久记录 timingBits0 StructuredW2、无 TempBuff、属性不变；EndTurn/Begin/End/Begin 四拍后永久仍在；旧正文 ResolveOps 不再二次施加。
//           GSC69 真手牌部署（3 费，面朝下伏击）→ 过一回合到己方下回合真 DeclareAttack：先翻开移除 ambush → Ambush 触发：flank=1、blast=2、concussive=1（只写规范键；遗留键 concussion 不出现、不再镜像），三条限时记录 timingBits1、三条规范关键词 TempBuff（无遗留镜像 TempBuff）；续攻真伤害 2 并凭规范键经统一消费口 RuleCore.HasConcussiveTrait 把敌方督军打晕（RuleCore.cs:7459 真消费）；EndTurn 三条「本回合」增益全撤、属性/记录/Temp 全回基线。
//   · EDGE：SOR27 再次受伤 Rage 再触发叠加（flank1→2/blast2→4 记录合并）、doubleRage 同拍两次同结果；致死伤害不回血不触发、Shield 全挡 dealt0 不触发；敌方 SOR27 自然受伤只增益它自己；chosen=督军被忽略；载体带 Synapse 仍正常自增益；已死/残骸直接入口 claimed 但原语拒 buffed0 declined1 零状态零 RNG。
//           GSC69 直接入口连施两次只叠规范层（concussive 1→2；无遗留 concussion 键/TempBuff）且 EndTurn 全回滚；预存遗留 concussion=1、flank=1：施放后 concussive=1、concussion 仍为 1（不被改/不叠层/不误摘）、TempBuff 只 +3，到期回到施放前原样；预存规范 concussive=1：施放后 2、到期回 1 且遗留键恒 0；自己回合面朝下挨伤害翻开并触发（随后回合末全撤）；对手回合挨伤害只露脸不触发零计数；敌方载体限时层 Owner=TargetOwner=1 仅增益自己且回合末撤；chosen=督军被忽略；Synapse 不自让路（同 v1–v5/W2 关键词部队路）；已死/残骸三行全拒 buffed0 declined1。
//   · NEG ：错入口（两卡走其它绑定关键字/空关键字/战术入口）；孤立无主载体；30 个邻形/旧 lane 卡 v8 不认领；旧 v1–v3/v6/v7 代表行为不变；运行期投影漂移 93 例（trigger 行 Ca/Lg/Pa/TV、criteria 各格、buff Trait/TraitValue/各 until*/各增量/旗标/BuffType/Lg/IsHandBuff、damage 各格、heal/mana 注入）全部 Drift+1 整卡 false 零计数零状态零日志零 RNG，恢复后再认领；
//           truth 漂移 111 例（chosenAbility/playersAffected/fm/chance/checkCaster/multiplier/damage/heal/handBuff/manaBuff/summon/criteria 各格/buff 各字段/until*/ability trigger·ctx·tv·priority·rac/targeted/hasActive/hasAlt）全部 false 零计数零 Drift 零状态零日志零 RNG，恢复后再认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B499_AtomUnitAddTrait_Assert
{
    const string Tag = "B499ATOMUT";
    const int SeedBase = 499000;
    const string LaneV8 = "keyword_unit_addtrait";
    const string Shape = "ta20_self_ca40_buffSelf";
    const string S27 = "SOR27", G69 = "GSC69";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }
    static bool ZeroCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0; }

    // 规则卡机读 canon（wf_rulecard.py show；truth 未漂移对照）
    const string AbCanonS27 = "abilityContext=40;trigger=130";
    static readonly string[] LogicCanonS27 =
    {
        "buff=buffType=3;trait=460;chosenAbility=40;targetCriteria=targetsAffected=20",
        "buff=buffType=3;trait=350;traitValue=2;chosenAbility=40;targetCriteria=targetsAffected=20",
    };
    const string AbCanonG69 = "trigger=670";
    static readonly string[] LogicCanonG69 =
    {
        "buff=buffType=3;trait=460;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
        "buff=buffType=3;trait=350;traitValue=2;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
        "buff=buffType=3;trait=930;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
    };
    static readonly string[] ExpectedGeneric18 = { "AM25", "AM29", "AM32", "AM42", "AM6", "AM74", "ASH45", "BL73", "EC25", "EC5", "EC7", "GOF98", "GSC11", "GSC28", "GSC9", "SOR21", "SOR32", "TL44" };
    static readonly string[] ExpectedV6 = { "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33" };
    static readonly string[] ExpectedV7 = { "DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667" };
    static readonly string[] ExpectedV8 = { "GSC69", "SOR27" };

    // ==================================================================================================
    //  夹具（同 B498 口径；全部 id 带 B499_ 前缀）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B499_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B499_HERO0") }, new List<CardDef> { Hero("B499_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static void AdvanceFullRound(BattleContext ctx)
    {
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
    }

    // ==================================================================================================
    //  状态签名 / 记录 / TempBuff / 日志
    // ==================================================================================================
    static string KwDump(UnitState u)
    {
        var list = new List<string>();
        foreach (var kv in u.Keywords) list.Add(kv.Key + "=" + kv.Value);
        list.Sort(StringComparer.Ordinal);
        return string.Join(",", list);
    }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append("recs[");
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i]; if (r == null) continue;
            sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append("@t").Append(r.TimingBits).Append(r.StructuredW2 ? "W" : "").Append(r.Extrinsic ? "X" : "").Append(r.Permanent ? "P" : "").Append(';');
        }
        sb.Append("] temp[");
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            sb.Append(b.IsKeyword ? "K:" : "S:").Append(b.Name).Append('=').Append(b.Value).Append(" ow").Append(b.Owner).Append(" tow").Append(b.TargetOwner)
              .Append(b.UntilMyNextTurn ? " MYN" : "").Append(b.UntilOpponentNextTurn ? " OPN" : "").Append(" rec=").Append(b.TraitRec != null ? "Y" : "N").Append(';');
        }
        sb.Append(']');
        return sb.ToString();
    }
    /// <summary>全观察指纹：四属性 + 存活/残骸/面朝下 + 全部当前关键词（排序） + 全部记录/TempBuff 逐条。</summary>
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth
            + " alive=" + u.IsAlive + " rem=" + u.IsRemnant + " fd=" + u.FaceDown + " kw{" + KwDump(u) + "} " + TraitDump(u);
    }
    static int RecCountT(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++;
        }
        return n;
    }
    static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) return r;
        }
        return null;
    }
    /// <summary>记录逐格：trait 原键 / buffType3 addTrait / TraitValue / timingBits / StructuredW2 / 非 extrinsic / 非 Permanent / 无 markOfChaos·daemonHost。</summary>
    static bool RecOk(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TempOccurrences(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        int n = 0;
        if (u == null || u.TempBuffs == null) return 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && !b.Extrinsic && (b.TraitRec != null) == wantTraitRec) n++;
        }
        return n;
    }
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return -1;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { var s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { var s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static string EvAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }

    // ==================================================================================================
    //  DATA：认领面 / 快照 / truth canon / 运行期投影
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var v8 = new List<string>(); var gen = new List<string>(); var v6 = new List<string>(); var v7 = new List<string>();
        foreach (var c in pool)
        {
            if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c); if (s8 != null && s8.Length == 1) v8.Add(c.Id);
            var sg = RuleCore.StructuredAtomSnapshotForTest(c); if (sg != null && sg.Length == 1) gen.Add(c.Id);
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); if (s6 != null && s6.Length == 1) v6.Add(c.Id);
            var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); if (s7 != null && s7.Length == 1) v7.Add(c.Id);
        }
        v8.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal);
        R.Ok(string.Join(",", v8) == string.Join(",", ExpectedV8), "data.scanV8.exactTwo", "v8=[" + string.Join(",", v8) + "]");
        R.Ok(string.Join(",", gen) == string.Join(",", ExpectedGeneric18), "data.scanGeneric.stillOld18", "generic=" + gen.Count + " [" + string.Join(",", gen) + "]");
        R.Ok(string.Join(",", v6) == string.Join(",", ExpectedV6), "data.scanV6.stillOld6", "v6=" + v6.Count + " [" + string.Join(",", v6) + "]");
        R.Ok(string.Join(",", v7) == string.Join(",", ExpectedV7), "data.scanV7.stillOld6", "v7=" + v7.Count + " [" + string.Join(",", v7) + "]");
        bool oldNotV8 = true; string badOld = "";
        for (int k = 0; k < ExpectedGeneric18.Length; k++) { var c = Get(pool, ExpectedGeneric18[k]); if (c == null || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c).Length != 0) { oldNotV8 = false; badOld += "generic:" + ExpectedGeneric18[k] + " "; } }
        for (int k = 0; k < ExpectedV6.Length; k++) { var c = Get(pool, ExpectedV6[k]); if (c == null || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c).Length != 0) { oldNotV8 = false; badOld += "v6:" + ExpectedV6[k] + " "; } }
        for (int k = 0; k < ExpectedV7.Length; k++) { var c = Get(pool, ExpectedV7[k]); if (c == null || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c).Length != 0) { oldNotV8 = false; badOld += "v7:" + ExpectedV7[k] + " "; } }
        R.Ok(oldNotV8 && ZeroCounts(), "data.oldLanes.notClaimedByV8.noDrift", "bad=[" + badOld + "] " + Counters());
        DataCard(R, pool, G69);
        DataCard(R, pool, S27);
        ResetMine();
    }

    static void DataCard(OwnerAssertReporter R, List<CardDef> pool, string id)
    {
        bool g = id == G69;
        int n = g ? 3 : 2, trig = g ? 670 : 130, ctxAb = g ? 0 : 40;
        string kw = g ? "ambush" : "penitence", name = g ? "Jackal Outrider" : "Penitent Engine";
        string atom = g ? "AddTrait+AddTrait+AddTrait" : "AddTrait+AddTrait";
        string[] canon = g ? LogicCanonG69 : LogicCanonS27; string abCanon = g ? AbCanonG69 : AbCanonS27;
        int[] traits = g ? new[] { 460, 350, 930 } : new[] { 460, 350 };
        int[] tvs = g ? new[] { 0, 2, 0 } : new[] { 0, 2 };
        int[] exps = g ? new[] { 1, 1, 1 } : new[] { 0, 0 };
        int[] pas = g ? new[] { 10, 10, 10 } : new[] { 0, 0 };
        var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        R.Ok(c != null && tc != null && tc.cardType == 0 && tc.targeted == 0 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && c.IsUnit && c.CardType == 0 && c.Targeted == 0,
            "data." + id + ".truthAndRuntime.cardShape", c == null || tc == null ? "missing" : "ct=" + tc.cardType + " targeted=" + tc.targeted + "/" + c.Targeted + " hasAct=" + tc.hasActiveAbility + " hasAlt=" + tc.hasAlternativeAbility + " isUnit=" + c.IsUnit);
        if (c == null || tc == null) return;
        var abils = tc.abilities;
        var ab = abils != null && abils.Length == 1 ? abils[0] : null;
        var lgs = ab != null ? ab.logic : null;
        R.Ok(ab != null && lgs != null && lgs.Length == n && ab.trigger == trig && ab.triggerValue == 0 && ab.priority == 0 && ab.randomAbilityChoice == 0 && ab.abilityContext == ctxAb
            && TruthAbs(ab.actingCardCriteria) && TruthAbs(ab.targetCriteria) && TruthAbs(ab.boardCriteria) && TruthAbs(ab.multiCountCriteria),
            "data." + id + ".truth.abilityHead", ab == null ? "no ability" : "trigger=" + ab.trigger + " ctx=" + ab.abilityContext + " tv=" + ab.triggerValue + " pr=" + ab.priority + " rac=" + ab.randomAbilityChoice + " logic=" + (lgs == null ? -1 : lgs.Length));
        R.Ok(RuleCore.StructuredGatedTraitGateCanonForTest(ab) == abCanon, "data." + id + ".canon.ability", "got=[" + (RuleCore.StructuredGatedTraitGateCanonForTest(ab) ?? "null") + "] want=[" + abCanon + "]");
        for (int i = 0; i < n; i++)
        {
            var lg = lgs[i]; string got = lg == null ? "null" : RuleCore.StructuredGatedTraitLogicCanonForTest(lg);
            R.Ok(got == canon[i], "data." + id + ".canon.row" + i, "got=[" + got + "]");
            bool occOk = lg != null && lg.chosenAbility == 40 && lg.playersAffected == pas[i] && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0 && TruthAbs(lg.multiplier)
                && lg.targetCriteria != null && lg.targetCriteria.targetsAffected == 20 && lg.targetCriteria.friendlyUnits == 0 && lg.targetCriteria.enemyUnits == 0 && lg.targetCriteria.includeHero == 0 && lg.targetCriteria.includeMinions == 0
                && lg.targetCriteria.includeSelf == 0 && lg.targetCriteria.includeRemnants == 0 && lg.targetCriteria.keywordFilter == 0 && lg.targetCriteria.traitsFilter == 0 && lg.targetCriteria.excludeTrait == 0
                && lg.targetCriteria.maxTargets == 0 && lg.targetCriteria.targetSelectMethod == 0 && lg.targetCriteria.conditionsFilter == 0
                && lg.buff != null && lg.buff.buffType == 3 && lg.buff.trait == traits[i] && lg.buff.traitValue == tvs[i]
                && lg.buff.untilEndOfTurn == exps[i] && lg.buff.untilPlayerTurnStart == 0 && lg.buff.untilEnemyTurnStart == 0 && lg.buff.untilFollowingPlayerTurnStart == 0 && lg.buff.untilNextAttack == 0
                && lg.buff.meleeAttackChange == 0 && lg.buff.rangeAttackChange == 0 && lg.buff.armourChange == 0 && lg.buff.healthChange == 0
                && lg.buff.meleeAttackValueOptions == 0 && lg.buff.rangeAttackValueOptions == 0 && lg.buff.armourValueOptions == 0 && lg.buff.healthValueOptions == 0
                && lg.buff.costChange == 0 && lg.buff.costValueOptions == 0 && lg.buff.randomValueChange == 0 && lg.buff.permanentBuff == 0 && lg.buff.doNotStack == 0
                && lg.buff.markOfChaosType == 0 && lg.buff.daemonHostType == 0 && lg.buff.mutationType == 0 && lg.buff.newRace == 0 && lg.buff.triggerEnchantAnim == 0
                && lg.buff.extrinsic == 0 && lg.buff.extrinsicVariable == 0 && string.IsNullOrEmpty(lg.buff.effectName) && string.IsNullOrEmpty(lg.buff.effectText)
                && (lg.buff.enchantment == null || (lg.buff.enchantment.m_FileID == 0 && lg.buff.enchantment.m_PathID == 0));
            R.Ok(occOk, "data." + id + ".truth.row" + i + ".fields", "ca=40 pa=" + pas[i] + " ta=20 trait=" + traits[i] + " tv=" + tvs[i] + " exp=" + exps[i]);
        }
        var snaps = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        R.Ok(s != null, "data." + id + ".snapshot.count1", "len=" + (snaps == null ? -1 : snaps.Length));
        if (s == null) return;
        R.Ok(s.CardId == id && s.Name == name && s.Lane == LaneV8 && s.Atom == atom && s.Keyword == kw && s.TriggerNumber == trig && s.Amount == 0, "data." + id + ".snapshot.head", s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/" + s.Keyword + "/trig" + s.TriggerNumber + "/amt" + s.Amount);
        R.Ok(s.StepKinds != null && s.StepKinds.Length == n && s.StepAmounts != null && s.StepAmounts.Length == n && s.StepTargetShapes != null && s.StepTargetShapes.Length == n
            && s.StepTraits != null && s.StepTraits.Length == n && s.StepTraitValues != null && s.StepExpiry != null && s.StepExpiry.Length == n, "data." + id + ".snapshot.arrayLengths", "kinds=" + (s.StepKinds == null ? -1 : s.StepKinds.Length));
        bool kindsOk = true; for (int i = 0; i < n; i++) kindsOk &= s.StepKinds[i] == "AddTrait" && s.StepAmounts[i] == 0 && s.StepTargetShapes[i] == Shape;
        R.Ok(kindsOk, "data." + id + ".snapshot.kindsAmountsShapes", string.Join("+", s.StepKinds) + " / " + string.Join("/", s.StepTargetShapes));
        R.Ok(string.Join("/", s.StepTraits) == string.Join("/", traits) && string.Join("/", s.StepTraitValues) == string.Join("/", tvs), "data." + id + ".snapshot.traitsAndValues", "traits=" + string.Join("/", s.StepTraits) + " tvs=" + string.Join("/", s.StepTraitValues));
        R.Ok(string.Join("/", s.StepExpiry) == string.Join("/", exps), "data." + id + ".snapshot.expiry", "exp=" + string.Join("/", s.StepExpiry));
        bool zeros = true; for (int i = 0; i < n; i++) zeros &= s.StepMelee[i] == 0 && s.StepRanged[i] == 0 && s.StepArmour[i] == 0 && s.StepHealth[i] == 0 && s.StepDormantMelee[i] == 0 && s.StepDormantRanged[i] == 0;
        R.Ok(zeros, "data." + id + ".snapshot.allStatArraysZero", "m=" + string.Join("/", s.StepMelee) + " r=" + string.Join("/", s.StepRanged) + " a=" + string.Join("/", s.StepArmour) + " h=" + string.Join("/", s.StepHealth) + " dm=" + string.Join("/", s.StepDormantMelee) + " dr=" + string.Join("/", s.StepDormantRanged));
        R.Ok(RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && RuleCore.StructuredAtomKeywordForCardForTest(c) == kw && RuleCore.StructuredAtomOwnsKeywordForTest(c, kw) && !RuleCore.StructuredAtomOwnsKeywordForTest(c, g ? "penitence" : "ambush"),
            "data." + id + ".predicates.v8OwnsOnlyBoundKeyword", "kwForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        R.Ok(RuleCore.StructuredAtomSnapshotForTest(c).Length == 0 && RuleCore.StructuredAtomBuffOnlySnapshotForTest(c).Length == 0 && RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c).Length == 0
            && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
            && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c),
            "data." + id + ".predicates.oldSurfacesEmptyOrFalse", "generic=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " v6=" + RuleCore.StructuredAtomBuffOnlySnapshotForTest(c).Length + " v7=" + RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c).Length);
        R.Ok(!RuleCore.StructuredTraitBuffOwnsKeywordForTest(c, kw), "data." + id + ".w2TraitBuffTableUntouched", "W2 must not own " + kw);

        // 运行期投影（真 CardDef）逐格
        var rows = c.TriggerAbilityRowsOf(trig);
        R.Ok(rows != null && rows.Length == n, "data." + id + ".rt.triggerRowsCount", "rows=" + (rows == null ? -1 : rows.Length));
        if (rows != null) for (int i = 0; i < rows.Length && i < n; i++)
        {
            var rr = rows[i];
            R.Ok(rr != null && rr.Ab == 0 && rr.Lg == i && rr.Trigger == trig && rr.TriggerValue == 0 && rr.Ca == 40 && rr.Pa == pas[i], "data." + id + ".rt.row" + i, rr == null ? "null" : "ab=" + rr.Ab + " lg=" + rr.Lg + " trig=" + rr.Trigger + " tv=" + rr.TriggerValue + " ca=" + rr.Ca + " pa=" + rr.Pa);
        }
        R.Ok(c.AbilityTargetCriteriaVersioned, "data." + id + ".rt.targetCriteriaVersioned", "old table");
        for (int i = 0; i < n; i++) { var cs = c.AbilityTargetCriteriaAt(0, i); R.Ok(CritSelfOnly(cs), "data." + id + ".rt.criteria.row" + i, CritText(cs)); }
        var buffs = CardDatabase.AbilityBuffsOf(c);
        R.Ok(buffs != null && buffs.Count == n, "data." + id + ".rt.buffsCount", "count=" + (buffs == null ? -1 : buffs.Count));
        if (buffs != null) for (int i = 0; i < buffs.Count && i < n; i++) { var b = buffs[i]; R.Ok(BuffExact(b, i, traits[i], tvs[i], exps[i]), "data." + id + ".rt.buff.lg" + i, BuffText(b)); }
        bool payloadOk = true;
        for (int i = 0; i < n; i++)
        {
            var d = c.AbilityDamageAt(0, i);
            payloadOk &= d != null && d.Ab == 0 && d.Lg == i && d.Min == 0 && d.Max == 0 && d.ValueOptions == 0 && d.Type == 0 && c.AbilityHealAt(0, i) == null && c.AbilityManaBuffAt(0, i) == null && SummonNeutral(c.AbilitySummonAt(0, i), i);
        }
        R.Ok(payloadOk && c.HasAbilityDamage && c.HasAbilityHeal && c.HasAbilityManaBuff && c.HasAbilitySummon && c.AbilityHealSole() == null && c.AbilityManaBuffSole() == null
            && c.AbilityActingCriteriaVersioned && c.AbilityActingCriteriaRowCount == 0 && c.AbilityActingCriteriaAt(0) == null
            && c.AbilityLevelCriteriaVersioned && c.AbilityLevelCriteriaRowCount == 0 && c.AbilityLevelCriteriaAt(0) == null
            && c.ConditionsVersioned && c.Conditions != null && c.Conditions.Count == 0, "data." + id + ".rt.payloadsNeutral", "damage/heal/mana/summon placeholders + acting/level/conditions empty");
        R.Ok(ZeroCounts(), "data." + id + ".snapshotOnly.noCountNoDrift", Counters());
    }
    static bool TruthAbs(CardAbilitiesTruth.CriteriaDto c)
    {
        if (c == null) return true;
        return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0 && c.includeSpells == 0 && c.includeWhispers == 0
            && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0
            && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0
            && c.traitsFilter == 0 && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.currentHealthFilter == 0 && c.manaCostFilter == 0
            && c.rarityFilter == 0 && c.spellType == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeRace == 0 && c.excludeCondition == 0
            && c.playerTurn == 0 && c.countOptions == 0 && c.selectFromChooseResolution == 0 && c.triggerIf == 0 && c.referenceValue == 0
            && (c.filterSpecificCards == null || c.filterSpecificCards.Length == 0) && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0)
            && (c.countCriteria == null || TruthAbs(c.countCriteria.ToCriteriaDto()));
    }
    static bool CritSelfOnly(CardDef.CountSetSpec s)
    {
        if (s == null) return false;
        if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
        if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
        return s.TargetsAffected == 20 && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeRemnants == 0 && s.IncludeSelf == 0
            && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0
            && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0 && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0
            && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0 && s.MaxTargets == 0 && s.TargetSelectMethod == 0 && s.AttackFilter == 0 && s.AttackFilterOption == 0
            && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0 && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
            && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
    }
    static string CritText(CardDef.CountSetSpec s)
    {
        if (s == null) return "null";
        return "pt=" + s.PlayerTurn + " ta=" + s.TargetsAffected + " fr=" + s.FriendlyUnits + " en=" + s.EnemyUnits + " hero=" + s.IncludeHero + " min=" + s.IncludeMinions + " rem=" + s.IncludeRemnants + " self=" + s.IncludeSelf
            + " kw=" + s.KeywordFilter + " traits=" + s.TraitsFilter + " exTrait=" + s.ExcludeTrait + " exRace=" + s.ExcludeRace + " max=" + s.MaxTargets + " tsm=" + s.TargetSelectMethod;
    }
    static bool BuffExact(CardDatabase.AbilityBuffSpec b, int lg, int trait, int tv, int exp)
    {
        if (b == null) return false;
        return b.Ab == 0 && b.Lg == lg && !b.IsHandBuff && b.BuffType == 3 && b.Trait == trait && b.TraitValue == tv && b.NewRace == 0
            && b.MeleeAttackChange == 0 && b.RangeAttackChange == 0 && b.ArmourChange == 0 && b.HealthChange == 0
            && b.MeleeAttackValueOptions == 0 && b.RangeAttackValueOptions == 0 && b.ArmourValueOptions == 0 && b.HealthValueOptions == 0
            && b.CostChange == 0 && b.CostValueOptions == 0 && b.RandomValueChange == 0 && b.PermanentBuff == 0 && b.DoNotStack == 0 && b.MarkOfChaosType == 0 && b.DaemonHostType == 0 && b.MutationType == 0
            && b.Extrinsic == 0 && b.ExtrinsicVariable == 0 && b.UntilEndOfTurn == (exp == 1 ? 1 : 0) && b.UntilPlayerTurnStart == 0 && b.UntilEnemyTurnStart == 0 && b.UntilFollowingPlayerTurnStart == 0 && b.UntilNextAttack == 0
            && string.IsNullOrEmpty(b.EnchantmentId) && b.EnchantmentPathId == 0;
    }
    static string BuffText(CardDatabase.AbilityBuffSpec b)
    {
        if (b == null) return "null";
        return "ab=" + b.Ab + " lg=" + b.Lg + " hand=" + b.IsHandBuff + " type=" + b.BuffType + " trait=" + b.Trait + " tv=" + b.TraitValue + " m=" + b.MeleeAttackChange + " r=" + b.RangeAttackChange + " a=" + b.ArmourChange + " h=" + b.HealthChange
            + " until=" + b.UntilEndOfTurn + "/" + b.UntilPlayerTurnStart + "/" + b.UntilEnemyTurnStart + "/" + b.UntilFollowingPlayerTurnStart + "/" + b.UntilNextAttack + " ext=" + b.Extrinsic + "/" + b.ExtrinsicVariable + " perm=" + b.PermanentBuff + " dns=" + b.DoNotStack;
    }
    static bool SummonNeutral(CardDef.AbilitySummonSpec s, int lg)
    {
        if (s == null) return false;
        if (s.UnitsToSummon != null && s.UnitsToSummon.Length > 0) return false;
        return s.Ab == 0 && s.Lg == lg && s.CreateAtPos == 0 && s.MoveToPos == 0 && s.SummonAllTargets == 0 && s.ChooseCardInPlay == 0 && s.KeepEffects == 0 && s.ShouldRemoveFromCemetery == 0 && s.IsForEnemy == 0;
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard + 真触发
    // ==================================================================================================
    static void PosSor27(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord;
        var ally = PlaceReady(ctx, 0, 1, Get(pool, "AM12"));
        var foe = PlaceReady(ctx, 1, 0, Get(pool, "GSC9"));
        if (ally == null || foe == null) { R.Ok(false, "pos.SOR27.setup", "ally/foe null"); return; }
        string allyB = Rich(ally), foeB = Rich(foe), hero0B = Rich(hero0), hero1B = Rich(hero1);
        int evPlay = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int energy0 = p0.Energy; int hand0 = p0.Hand.Count;
        int placed;
        int code = PlayFromHand(ctx, Get(pool, "SOR27"), 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == S27 && placed != BoardSpec.WarlordSlot, "pos.SOR27.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " hand " + hand0 + "→" + p0.Hand.Count + " energy " + energy0 + "→" + p0.Energy);
        if (u == null) return;
        R.Ok(p0.Energy == energy0 - 6 && p0.Hand.Count == 0, "pos.SOR27.playCostAndHand", "energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        R.Ok(u.Attack == 4 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 7 && u.MaxHealth == 7 && !u.FaceDown && u.Has("penitence") && u.KwValue("penitence") == 1 && u.Keywords.Count == 1 && u.TraitEffects.Count == 0 && TempCount(u) == 0,
            "pos.SOR27.afterPlay.baseStatsStaticPenitenceOnlyNoGainedTraits", Rich(u));
        R.Ok(ZeroCounts() && CountLog(ctx, evPlay, "原子引擎[") == 0, "pos.SOR27.playDoesNotTriggerRage.zeroCountsNoAtomLog", Counters());

        int evH = ctx.Events.Count; int riH = ctx.RandomNumbersIndex;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 2, "B499_SOR27_RAGE");
        RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt == 2 && u.IsAlive && u.Health == 5 && u.MaxHealth == 7, "pos.SOR27.realDamage2.survives", "dealt=" + dealt + " hp=" + u.Health + "/" + u.MaxHealth);
        R.Ok(u.Attack == 4 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 7, "pos.SOR27.statsUnchangedByTraits", "atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth);
        R.Ok(u.Has("flank") && u.KwValue("flank") == 1 && u.Has("blast") && u.KwValue("blast") == 2, "pos.SOR27.gainsFlank1AndBlast2", "flank=" + u.KwValue("flank") + "/" + u.Has("flank") + " blast=" + u.KwValue("blast") + "/" + u.Has("blast"));
        R.Ok(RecOk(u, "flank", 1, 0) && RecCountT(u, "flank", 0) == 1 && RecOk(u, "blast", 2, 0) && RecCountT(u, "blast", 0) == 1 && u.TraitEffects.Count == 2,
            "pos.SOR27.records.permanentTiming0StructuredW2.oneEach", TraitDump(u));
        R.Ok(TempCount(u) == 0, "pos.SOR27.permanentNoTempBuff", TraitDump(u));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.SOR27.counters.exec1Steps2Buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == riH, "pos.SOR27.noRngConsumed", "rng " + riH + "→" + ctx.RandomNumbersIndex);
        int a0 = LogIdx(ctx, evH, "原子引擎[AddTrait]·SOR27·penitence·step0"), a1 = LogIdx(ctx, evH, "原子引擎[AddTrait]·SOR27·penitence·step1"), a2 = LogIdx(ctx, evH, "原子引擎[AddTrait+AddTrait]·SOR27·penitence：");
        R.Ok(a0 >= 0 && a1 > a0 && a2 > a1 && CountLog(ctx, evH, "原子引擎[") == 3, "pos.SOR27.atomLogs.step0Step1SummaryOnly", "i0=" + a0 + " i1=" + a1 + " i2=" + a2 + " n=" + CountLog(ctx, evH, "原子引擎["));
        string L0 = EvAt(ctx, a0), L1 = EvAt(ctx, a1), L2 = EvAt(ctx, a2);
        R.Ok(L0.Contains("组合步骤 0/2 ca40 buffSelf") && L0.Contains("permanent(永久无到期)") && L0.Contains("addTrait(3) flank(460) traitValue=0（写入层数 1）") && L0.Contains("生效 1/1 个目标") && L0.Contains("载体自己") && L0.Contains("KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓"), "pos.SOR27.log.step0FlankPermanent", L0);
        R.Ok(L1.Contains("组合步骤 1/2 ca40 buffSelf") && L1.Contains("addTrait(3) blast(350) traitValue=2（写入层数 2）") && L1.Contains("生效 1/1 个目标") && L1.Contains("KwValue 0→2，记录 0→1 · 新挂 · 永久无TempBuff ✓"), "pos.SOR27.log.step1Blast2Permanent", L1);
        R.Ok(L2.Contains("组合结算完成 2 步（buffHits=2）"), "pos.SOR27.log.summaryBuffHits2", L2);
        R.Ok(CountLog(ctx, evH, "给了 1 个目标") == 0 && CountLog(ctx, evH, "触发 PENITENCE：「Gain Flank and Blast 2」") >= 0 && CountLog(ctx, evH, "原子引擎[AddTrait]·SOR27·penitence·step2") == 0, "pos.SOR27.oldGenericOpsNotDoubleApplied", "genericTargetsLog=" + CountLog(ctx, evH, "给了 1 个目标") + " triggerLog=" + CountLog(ctx, evH, "触发 PENITENCE"));
        R.Ok(Rich(ally) == allyB && Rich(foe) == foeB && Rich(hero0) == hero0B && Rich(hero1) == hero1B, "pos.SOR27.otherUnitsUntouched", "ally/foe/warlords unchanged");

        // 永久：过敌方回合、己方下回合、再一整圈仍在
        string richAfter = Rich(u);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(Rich(u) == richAfter && Exec == 1 && Steps == 2 && Buffed == 2, "pos.SOR27.permanent.afterOwnEndTurnStillThere", "onEnd active=" + ctx.Active + " " + Rich(u));
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(Rich(u) == richAfter && Exec == 1 && Steps == 2 && Buffed == 2, "pos.SOR27.permanent.afterEnemyBeginTurnStillThere", "onEnemyTurn active=" + ctx.Active + " " + Rich(u));
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(Rich(u) == richAfter && u.Has("flank") && u.KwValue("flank") == 1 && u.Has("blast") && u.KwValue("blast") == 2 && TempCount(u) == 0 && Exec == 1 && Steps == 2 && Buffed == 2, "pos.SOR27.permanent.afterFullRoundStillThere", "turn=" + ctx.Turn + " active=" + ctx.Active + " " + Rich(u));
    }

    static void PosGsc69(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord;
        var ally = PlaceReady(ctx, 0, 1, Get(pool, "AM12"));
        if (ally == null) { R.Ok(false, "pos.GSC69.setup", "ally null"); return; }
        string allyB = Rich(ally), hero0B = Rich(hero0);
        int evPlay = ctx.Events.Count; int energy0 = p0.Energy; int hand0 = p0.Hand.Count;
        int placed;
        int code = PlayFromHand(ctx, Get(pool, "GSC69"), 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == G69 && placed != BoardSpec.WarlordSlot, "pos.GSC69.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " hand " + hand0 + "→" + p0.Hand.Count + " energy " + energy0 + "→" + p0.Energy);
        if (u == null) return;
        R.Ok(p0.Energy == energy0 - 3 && p0.Hand.Count == 0, "pos.GSC69.playCost3AndHand", "energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        R.Ok(u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && u.FaceDown && u.Has("ambush") && !u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion")
            && u.TraitEffects.Count == 0 && TempCount(u) == 0, "pos.GSC69.afterPlay.faceDownAmbushNoTraitsNoTrigger", Rich(u));
        R.Ok(ZeroCounts() && CountLog(ctx, evPlay, "原子引擎[") == 0, "pos.GSC69.playOnlyDeploysFaceDown.zeroCountsNoAtomLog", Counters());
        int ri0 = ctx.RandomNumbersIndex;
        AdvanceFullRound(ctx);
        u = p0.Board[placed] ?? u;
        R.Ok(ctx.Active == 0 && Rich(u).Contains("fd=True") && u.Has("ambush") && !u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && u.TraitEffects.Count == 0 && TempCount(u) == 0 && ZeroCounts(), "pos.GSC69.nextOwnTurn.stillFaceDownNothingYet", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());

        int evAtk = ctx.Events.Count; int riAtk = ctx.RandomNumbersIndex; int hp1 = hero1.Health; int placedAtk = placed;
        int ac = RuleCore.DeclareAttack(ctx, 0, placedAtk, 1, BoardSpec.WarlordSlot, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(ac == RuleCodes.OK, "pos.GSC69.declareAttack.ok", "code=" + ac + " active=" + ctx.Active + " slot=" + placedAtk);
        R.Ok(!u.FaceDown && !u.Has("ambush") && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4, "pos.GSC69.afterAttack.revealedAmbushConsumedStatsSame", Rich(u));
        R.Ok(u.Has("flank") && u.KwValue("flank") == 1 && u.Has("blast") && u.KwValue("blast") == 2 && u.Has("concussive") && u.KwValue("concussive") == 1 && !u.Has("concussion") && u.KwValue("concussion") == 0,
            "pos.GSC69.gainsFlank1Blast2Concussive1.canonicalOnlyNoLegacyMirror", "flank=" + u.KwValue("flank") + " blast=" + u.KwValue("blast") + " concussive=" + u.KwValue("concussive") + "/" + u.Has("concussive") + " concussion=" + u.KwValue("concussion") + "/" + u.Has("concussion"));
        R.Ok(RecOk(u, "flank", 1, 1) && RecCountT(u, "flank", 1) == 1 && RecOk(u, "blast", 2, 1) && RecCountT(u, "blast", 1) == 1 && RecOk(u, "concussive", 1, 1) && RecCountT(u, "concussive", 1) == 1
            && RecCountT(u, "concussion", 1) == 0 && u.TraitEffects.Count == 3, "pos.GSC69.records.timedTiming1StructuredW2.canonicalOnlyThree", TraitDump(u));
        R.Ok(TempCount(u) == 3 && TempOccurrences(u, true, "flank", 1, 0, false, true) == 1 && TempOccurrences(u, true, "blast", 2, 0, false, true) == 1 && TempOccurrences(u, true, "concussive", 1, 0, false, true) == 1
            && TempOccurrences(u, true, "concussion", 1, 0, false, false) == 0, "pos.GSC69.tempBuffs.only3CanonicalNoLegacyAlias.untilEndOfTurn", TraitDump(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.GSC69.counters.exec1Steps3Buffed3", Counters());
        R.Ok(ctx.RandomNumbersIndex == riAtk, "pos.GSC69.noRngConsumed", "rng " + riAtk + "→" + ctx.RandomNumbersIndex);
        R.Ok(hero1.Health == hp1 - 2 && hero1.Has(KeywordTable.Stun), "pos.GSC69.continuationAttack.deals2AndStunsViaConcussive", "hero1 hp " + hp1 + "→" + hero1.Health + " stunned=" + hero1.Has(KeywordTable.Stun));
        R.Ok(Rich(ally) == allyB && Rich(hero0) == hero0B, "pos.GSC69.ownAllyAndWarlordUntouched", "ally/hero0 unchanged");
        int g0 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step0"), g1 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step1"), g2 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step2"), g3 = LogIdx(ctx, evAtk, "原子引擎[AddTrait+AddTrait+AddTrait]·GSC69·ambush：");
        R.Ok(g0 >= 0 && g1 > g0 && g2 > g1 && g3 > g2 && CountLog(ctx, evAtk, "原子引擎[") == 4, "pos.GSC69.atomLogs.step0Step1Step2SummaryOnly", "i=" + g0 + "/" + g1 + "/" + g2 + "/" + g3 + " n=" + CountLog(ctx, evAtk, "原子引擎["));
        string L0 = EvAt(ctx, g0), L1 = EvAt(ctx, g1), L2 = EvAt(ctx, g2), L3 = EvAt(ctx, g3);
        R.Ok(L0.Contains("组合步骤 0/3 ca40 buffSelf") && L0.Contains("untilEndOfTurn(本回合结束撤)") && L0.Contains("addTrait(3) flank(460) traitValue=0（写入层数 1）") && L0.Contains("生效 1/1 个目标") && L0.Contains("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 0→1 ✓"), "pos.GSC69.log.step0FlankTimed", L0);
        R.Ok(L1.Contains("组合步骤 1/3 ca40 buffSelf") && L1.Contains("addTrait(3) blast(350) traitValue=2（写入层数 2）") && L1.Contains("KwValue 0→2，记录 0→1 · 新挂 · 限时TempBuff 1→2 ✓"), "pos.GSC69.log.step1Blast2Timed", L1);
        R.Ok(L2.Contains("组合步骤 2/3 ca40 buffSelf") && L2.Contains("addTrait(3) concussive(930) traitValue=0（写入层数 1）") && L2.Contains("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 2→3 ✓") && L2.IndexOf("另镜像遗留键", StringComparison.Ordinal) < 0 && L2.IndexOf("concussion", StringComparison.Ordinal) < 0, "pos.GSC69.log.step2ConcussiveTimedCanonicalOnlyNoMirror", L2);
        R.Ok(L3.Contains("组合结算完成 3 步（buffHits=3）") && CountLog(ctx, evAtk, "给了 1 个目标") == 0 && CountLog(ctx, evAtk, "触发 AMBUSH：「Gain Flank, Blast 2 and Concussive this turn」") >= 0, "pos.GSC69.log.summaryAndOldGenericOpsNotDoubleApplied", L3);

        // untilEndOfTurn：己方回合末全撤（只撤三条规范关键词层；无遗留镜像键）
        int evEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.KwValue("flank") == 0 && u.KwValue("blast") == 0 && u.KwValue("concussive") == 0 && u.KwValue("concussion") == 0 && u.Keywords.Count == 0,
            "pos.GSC69.expiry.endOfTurn.allKeywordsGoneOnlyCanonicalLayers", "kw{" + KwDump(u) + "}");
        R.Ok(u.TraitEffects.Count == 0 && TempCount(u) == 0 && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4, "pos.GSC69.expiry.recordsTempZeroStatsRestored", Rich(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.GSC69.expiry.countersNotDoubleCountedAcrossRemoval", Counters());
        R.Ok(LogIdx(ctx, evEnd, "3 条「本回合」增益到期") >= 0, "pos.GSC69.expiry.eotLogCounts3KeywordLayers", "ev=" + CountLog(ctx, evEnd, "条「本回合」增益到期"));
        string richBase = Rich(u);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(Rich(u) == richBase && Exec == 1 && Steps == 3 && Buffed == 3, "pos.GSC69.expiry.afterFullRoundStaysBaseline", "turn=" + ctx.Turn + " active=" + ctx.Active + " " + Rich(u));
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeSor27Repeat(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 同一自然部署再次受伤：Rage 再触发，永久层按 ApplyTraitEffect add 合并累加
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        int placed; int code = PlayFromHand(ctx, Get(pool, "SOR27"), 0, out placed); var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        if (code != RuleCodes.OK || u == null) { R.Ok(false, "edge.SOR27.repeat.setup", "code=" + code); return; }
        int ri0 = ctx.RandomNumbersIndex;
        RuleCore.HurtWithSourceForTest(ctx, u, 2, "B499_R1"); RuleCore.PumpActionQueues(ctx);
        R.Ok(u.Health == 5 && u.KwValue("flank") == 1 && u.KwValue("blast") == 2 && Exec == 1 && Steps == 2 && Buffed == 2, "edge.SOR27.repeat.firstRage", Rich(u) + " " + Counters());
        int ev2 = ctx.Events.Count;
        int dealt2 = RuleCore.HurtWithSourceForTest(ctx, u, 2, "B499_R2"); RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt2 == 2 && u.IsAlive && u.Health == 3 && u.Attack == 4 && u.RangedAttack == 5 && u.Armor == 0, "edge.SOR27.repeat.secondDamageStacksNoStatBuff", Rich(u));
        R.Ok(u.KwValue("flank") == 2 && u.KwValue("blast") == 4 && RecOk(u, "flank", 2, 0) && RecCountT(u, "flank", 0) == 1 && RecOk(u, "blast", 4, 0) && RecCountT(u, "blast", 0) == 1 && u.TraitEffects.Count == 2 && TempCount(u) == 0,
            "edge.SOR27.repeat.secondRageAddsLayersMergedRecordsPermanent", TraitDump(u));
        R.Ok(Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SOR27.repeat.countersExec2Steps4Buffed4.noRng", Counters());
        int e0 = LogIdx(ctx, ev2, "原子引擎[AddTrait]·SOR27·penitence·step0"), e1 = LogIdx(ctx, ev2, "原子引擎[AddTrait]·SOR27·penitence·step1"), e2 = LogIdx(ctx, ev2, "原子引擎[AddTrait+AddTrait]·SOR27·penitence：");
        string L0 = EvAt(ctx, e0), L1 = EvAt(ctx, e1), L2 = EvAt(ctx, e2);
        R.Ok(e0 >= 0 && e1 > e0 && e2 > e1 && L0.Contains("KwValue 1→2，记录 1→1 · 已有→并入已有记录合并 · 永久无TempBuff ✓") && L1.Contains("KwValue 2→4，记录 1→1 · 已有→并入已有记录合并 · 永久无TempBuff ✓") && L2.Contains("（buffHits=2）"), "edge.SOR27.repeat.secondRageLogsMerge", L0 + " || " + L1 + " || " + L2);

        // ② doubleRage：同一次 Hurt 内 FireTriggerOnBoard(penitence) 连发两次 → 同拍两层
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 12);
        var dr = PlaceReady(ctx2, 0, 1, Get(pool, "SOR27")); if (dr == null) { R.Ok(false, "edge.SOR27.doubleRage.setup", "null"); return; }
        dr.AddKeyword(KeywordTable.DoubleRage, 1); int ri2 = ctx2.RandomNumbersIndex;
        int ddr = RuleCore.HurtWithSourceForTest(ctx2, dr, 2, "B499_DR"); RuleCore.PumpActionQueues(ctx2);
        R.Ok(ddr == 2 && dr.Health == 5 && dr.Has(KeywordTable.DoubleRage) && dr.KwValue("flank") == 2 && dr.KwValue("blast") == 4 && RecOk(dr, "flank", 2, 0) && RecOk(dr, "blast", 4, 0) && dr.TraitEffects.Count == 2 && TempCount(dr) == 0,
            "edge.SOR27.doubleRage.singleHurtFiresTwiceStacksPermanent", Rich(dr));
        R.Ok(Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0 && ctx2.RandomNumbersIndex == ri2, "edge.SOR27.doubleRage.countersExec2Steps4Buffed4", Counters());
    }

    static void EdgeSor27NoTriggerAndRejects(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 致死伤害：Hurt 不发 Rage（dealt>0 && IsAlive 才发）→ 原子零计数、无记录、已离场
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21); int placed; int code = PlayFromHand(ctx, Get(pool, "SOR27"), 0, out placed); var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        if (code != RuleCodes.OK || u == null) { R.Ok(false, "edge.SOR27.lethal.setup", "code=" + code); return; }
        int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int dk = RuleCore.HurtWithSourceForTest(ctx, u, 99, "B499_LETHAL"); RuleCore.PumpActionQueues(ctx);
        R.Ok(dk == 99 && !u.IsAlive && ctx.Players[0].Board[placed] == null, "edge.SOR27.lethal.dies", "dealt=" + dk + " hp=" + u.Health + " board=" + (ctx.Players[0].Board[placed] == null ? "null" : "occupied"));
        R.Ok(ZeroCounts() && u.TraitEffects.Count == 0 && !u.Has("flank") && !u.Has("blast") && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "edge.SOR27.lethal.noRageZeroCountsZeroTraits", Counters() + " " + Rich(u));

        // Shield 全挡：dealt=0 ⇒ 没受伤，不触发
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 22); int placed2; int code2 = PlayFromHand(ctx2, Get(pool, "SOR27"), 0, out placed2); var u2 = placed2 >= 0 ? ctx2.Players[0].Board[placed2] : null;
        if (code2 != RuleCodes.OK || u2 == null) { R.Ok(false, "edge.SOR27.shield.setup", "code=" + code2); return; }
        u2.AddKeyword(KeywordTable.Shield, 1); int ri2 = ctx2.RandomNumbersIndex; int ev2 = ctx2.Events.Count;
        int ds = RuleCore.HurtWithSourceForTest(ctx2, u2, 1, "B499_SHIELD"); RuleCore.PumpActionQueues(ctx2);
        R.Ok(ds == 0 && u2.Health == 7 && ZeroCounts() && u2.TraitEffects.Count == 0 && !u2.Has("flank") && !u2.Has("blast") && TempCount(u2) == 0 && ctx2.RandomNumbersIndex == ri2 && CountLog(ctx2, ev2, "原子引擎[") == 0, "edge.SOR27.shieldAbsorbed.dealt0NoRage", "dealt=" + ds + " " + Counters() + " " + Rich(u2));

        // 已死直接入口：claimed、原语拒、buffed0 declined1、零状态零 RNG
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 23); var dead = PlaceReady(ctx3, 0, 1, Get(pool, "SOR27")); if (dead == null) { R.Ok(false, "edge.SOR27.dead.setup", "null"); return; }
        dead.Health = 0; string before = Rich(dead); int ri3 = ctx3.RandomNumbersIndex; int ev3 = ctx3.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, dead, "penitence", null, out fired);
        R.Ok(claimed && fired == 0 && Rich(dead) == before && ctx3.RandomNumbersIndex == ri3, "edge.SOR27.dead.claimedFired0ZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + Rich(dead));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.SOR27.dead.countersExec1Steps2Buffed0Declined1", Counters());
        int ds0 = LogIdx(ctx3, ev3, "原子引擎[AddTrait]·SOR27·penitence·step0"), ds1 = LogIdx(ctx3, ev3, "原子引擎[AddTrait]·SOR27·penitence·step1"), dsum = LogIdx(ctx3, ev3, "原子引擎[AddTrait+AddTrait]·SOR27·penitence：");
        R.Ok(ds0 >= 0 && ds1 > ds0 && dsum > ds1 && CountLog(ctx3, ev3, "原子引擎[") == 3 && EvAt(ctx3, ds0).Contains("已死") && EvAt(ctx3, ds0).Contains("生效 0/1 个目标") && EvAt(ctx3, ds0).Contains("✗未生效") && EvAt(ctx3, dsum).Contains("（buffHits=0）") && EvAt(ctx3, dsum).Contains("declined=1"), "edge.SOR27.dead.logsBothRowsRefusedSummary", EvAt(ctx3, ds0) + " || " + EvAt(ctx3, dsum));

        // 残骸直接入口：TbApplyTrait 残骸闸拒 bt3；两行各写拒绝日志；零状态零 RNG
        ResetMine();
        var ctx4 = Ctx(pool, SeedBase + 24); var rem = PlaceReady(ctx4, 0, 1, Get(pool, "SOR27")); if (rem == null) { R.Ok(false, "edge.SOR27.remnant.setup", "null"); return; }
        rem.IsRemnant = true; string before4 = Rich(rem); int ri4 = ctx4.RandomNumbersIndex; int ev4 = ctx4.Events.Count;
        bool claimed4 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, rem, "penitence", null, out fired);
        R.Ok(claimed4 && fired == 0 && Rich(rem) == before4 && ctx4.RandomNumbersIndex == ri4 && !rem.Has("flank") && !rem.Has("blast") && TempCount(rem) == 0, "edge.SOR27.remnant.claimedFired0ZeroStateZeroRng", "claimed=" + claimed4 + " fired=" + fired + " " + Rich(rem));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.SOR27.remnant.countersExec1Steps2Buffed0Declined1", Counters());
        int rj0 = LogIdx(ctx4, ev4, "原子引擎[AddTrait]·SOR27·penitence·step0：'Penitent Engine' 是残骸"), rs0 = LogIdx(ctx4, ev4, "原子引擎[AddTrait]·SOR27·penitence·step0：组合步骤"), rs1 = LogIdx(ctx4, ev4, "原子引擎[AddTrait]·SOR27·penitence·step1：组合步骤"), rsum = LogIdx(ctx4, ev4, "原子引擎[AddTrait+AddTrait]·SOR27·penitence：");
        R.Ok(rj0 >= 0 && rs0 > rj0 && rs1 > rs0 && rsum > rs1 && CountLog(ctx4, ev4, "只放行 buffType90 addTraitRemnant") == 2 && CountLog(ctx4, ev4, "组合步骤") == 2 && EvAt(ctx4, rs0).Contains("残骸") && EvAt(ctx4, rs0).Contains("✗未生效") && EvAt(ctx4, rsum).Contains("（buffHits=0）") && EvAt(ctx4, rsum).Contains("declined=1"), "edge.SOR27.remnant.logsPrimitiveRefusesBt3Twice", EvAt(ctx4, rj0).Substring(0, Math.Min(140, EvAt(ctx4, rj0).Length)));
    }

    static void EdgeSor27TargetsAndSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 敌方 SOR27 自然受伤：只增益敌方载体自己，我方/双方督军不变
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        var ally = PlaceReady(ctx, 0, 0, Get(pool, "AM12")); var e27 = PlaceReady(ctx, 1, 1, Get(pool, "SOR27"));
        if (ally == null || e27 == null) { R.Ok(false, "edge.SOR27.enemySide.setup", "null"); return; }
        string aB = Rich(ally), h0B = Rich(ctx.Players[0].Warlord), h1B = Rich(ctx.Players[1].Warlord); int ri0 = ctx.RandomNumbersIndex;
        int d = RuleCore.HurtWithSourceForTest(ctx, e27, 2, "B499_ENEMY27"); RuleCore.PumpActionQueues(ctx);
        R.Ok(d == 2 && e27.Health == 5 && e27.KwValue("flank") == 1 && e27.KwValue("blast") == 2 && RecOk(e27, "flank", 1, 0) && RecOk(e27, "blast", 2, 0) && TempCount(e27) == 0, "edge.SOR27.enemySide.enemyCarrierGainsOwnPermanentTraits", Rich(e27));
        R.Ok(Rich(ally) == aB && Rich(ctx.Players[0].Warlord) == h0B && Rich(ctx.Players[1].Warlord) == h1B && Exec == 1 && Steps == 2 && Buffed == 2 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SOR27.enemySide.othersUntouchedCounters", Counters());

        // chosen 指向己方督军/敌方督军均被 ca40 buffSelf 忽略
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 32); var c27 = PlaceReady(ctx2, 0, 1, Get(pool, "SOR27")); if (c27 == null) { R.Ok(false, "edge.SOR27.chosen.setup", "null"); return; }
        var h0 = ctx2.Players[0].Warlord; var h1 = ctx2.Players[1].Warlord; string h0B2 = Rich(h0), h1B2 = Rich(h1); int ri2 = ctx2.RandomNumbersIndex; int fired;
        int ev2 = ctx2.Events.Count;
        bool c = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, c27, "penitence", h0, out fired);
        R.Ok(c && fired == 2 && c27.KwValue("flank") == 1 && c27.KwValue("blast") == 2 && c27.TraitEffects.Count == 2 && Rich(h0) == h0B2 && Rich(h1) == h1B2, "edge.SOR27.chosenOwnWarlordIgnored.buffsCarrierOnly", "claimed=" + c + " fired=" + fired + " " + Rich(c27));
        ResetMine();
        c = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, c27, "penitence", h1, out fired);
        R.Ok(c && fired == 2 && c27.KwValue("flank") == 2 && c27.KwValue("blast") == 4 && Rich(h0) == h0B2 && Rich(h1) == h1B2 && Exec == 1 && Steps == 2 && Buffed == 2 && Drift == 0 && ctx2.RandomNumbersIndex == ri2, "edge.SOR27.chosenEnemyWarlordIgnored.stacksCarrierOnly", "claimed=" + c + " fired=" + fired + " " + Rich(c27));
        R.Ok(EvAt(ctx2, LogIdx(ctx2, ev2, "组合步骤 0/2")) != "" , "edge.SOR27.chosen.logPresent", "len=" + (ctx2.Events.Count - ev2));

        // Synapse：同 v1–v5 关键词部队路/W2 关键词路，不做战术复读让路；载体带 Synapse 仍正常获得自身 Trait
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 33); var syn27 = PlaceReady(ctx3, 0, 1, Get(pool, "SOR27")); if (syn27 == null) { R.Ok(false, "edge.SOR27.synapse.setup", "null"); return; }
        syn27.AddKeyword(KeywordTable.Synapse, 1); int ri3 = ctx3.RandomNumbersIndex;
        bool cs = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, syn27, "penitence", null, out fired);
        R.Ok(cs && fired == 2 && syn27.Has(KeywordTable.Synapse) && syn27.KwValue("synapse") == 1 && syn27.KwValue("flank") == 1 && syn27.KwValue("blast") == 2 && RecOk(syn27, "flank", 1, 0) && RecOk(syn27, "blast", 2, 0) && TempCount(syn27) == 0,
            "edge.SOR27.synapseCarrier.sameFamilyNoYield.normalSelfTraits", "claimed=" + cs + " fired=" + fired + " " + Rich(syn27));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx3.RandomNumbersIndex == ri3, "edge.SOR27.synapseCarrier.countersNormal", Counters());
    }

    static void EdgeGsc69DeadRemnant(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 已死直接入口
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 41); var dead = PlaceReady(ctx, 0, 1, Get(pool, "GSC69")); if (dead == null) { R.Ok(false, "edge.GSC69.dead.setup", "null"); return; }
        dead.Health = 0; string before = Rich(dead); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, dead, "ambush", null, out fired);
        R.Ok(claimed && fired == 0 && Rich(dead) == before && ctx.RandomNumbersIndex == ri0 && !dead.Has("flank") && !dead.Has("concussive") && !dead.Has("concussion") && TempCount(dead) == 0, "edge.GSC69.dead.claimedFired0ZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + Rich(dead));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.GSC69.dead.countersExec1Steps3Buffed0Declined1", Counters());
        int d0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GSC69·ambush·step0"), d2 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GSC69·ambush·step2"), dsum = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddTrait+AddTrait]·GSC69·ambush：");
        R.Ok(d0 >= 0 && d2 > d0 && dsum > d2 && CountLog(ctx, ev0, "组合步骤") == 3 && CountLog(ctx, ev0, "原子引擎[") == 4 && EvAt(ctx, d0).Contains("已死") && EvAt(ctx, d0).Contains("生效 0/1 个目标") && EvAt(ctx, d2).Contains("concussive(930)") && EvAt(ctx, d2).Contains("✗未生效") && EvAt(ctx, d2).IndexOf("另镜像遗留键", StringComparison.Ordinal) < 0 && EvAt(ctx, dsum).Contains("（buffHits=0）") && EvAt(ctx, dsum).Contains("declined=1"), "edge.GSC69.dead.logsThreeRowsRefusedNoAliasMirror", EvAt(ctx, d0) + " || " + EvAt(ctx, dsum));

        // 残骸直接入口：TbApplyTrait 残骸闸拒 bt3 ×3
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 42); var rem = PlaceReady(ctx2, 0, 1, Get(pool, "GSC69")); if (rem == null) { R.Ok(false, "edge.GSC69.remnant.setup", "null"); return; }
        rem.IsRemnant = true; string before2 = Rich(rem); int ri2 = ctx2.RandomNumbersIndex; int ev2 = ctx2.Events.Count;
        bool claimed2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, rem, "ambush", null, out fired);
        R.Ok(claimed2 && fired == 0 && Rich(rem) == before2 && ctx2.RandomNumbersIndex == ri2 && !rem.Has("flank") && !rem.Has("blast") && !rem.Has("concussive") && !rem.Has("concussion") && TempCount(rem) == 0, "edge.GSC69.remnant.claimedFired0ZeroStateZeroRngNoLegacyAlias", "claimed=" + claimed2 + " fired=" + fired + " " + Rich(rem));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.GSC69.remnant.countersExec1Steps3Buffed0Declined1", Counters());
        int rj = LogIdx(ctx2, ev2, "原子引擎[AddTrait]·GSC69·ambush·step0：'Jackal Outrider' 是残骸"), rs0 = LogIdx(ctx2, ev2, "原子引擎[AddTrait]·GSC69·ambush·step0：组合步骤"), rs2 = LogIdx(ctx2, ev2, "原子引擎[AddTrait]·GSC69·ambush·step2：组合步骤"), rsum = LogIdx(ctx2, ev2, "原子引擎[AddTrait+AddTrait+AddTrait]·GSC69·ambush：");
        R.Ok(rj >= 0 && rs0 > rj && rs2 > rs0 && rsum > rs2 && CountLog(ctx2, ev2, "只放行 buffType90 addTraitRemnant") == 3 && CountLog(ctx2, ev2, "组合步骤") == 3 && CountLog(ctx2, ev2, "原子引擎[") == 7 && EvAt(ctx2, rs0).Contains("残骸") && EvAt(ctx2, rs0).Contains("✗未生效") && EvAt(ctx2, rs2).IndexOf("另镜像遗留键", StringComparison.Ordinal) < 0 && EvAt(ctx2, rsum).Contains("（buffHits=0）") && EvAt(ctx2, rsum).Contains("declined=1"), "edge.GSC69.remnant.logsPrimitiveRefusesBt3Thrice", EvAt(ctx2, rj).Substring(0, Math.Min(140, EvAt(ctx2, rj).Length)) + " || " + EvAt(ctx2, rsum));
    }

    static void EdgeGsc69StackAndPreexisting(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 直接入口连施两次：限时层各自独立 TempBuff，数值/记录 add 合并累加，回合末全部回滚
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 51); var u = PlaceReady(ctx, 0, 1, Get(pool, "GSC69")); if (u == null) { R.Ok(false, "edge.GSC69.twice.setup", "null"); return; }
        int ri0 = ctx.RandomNumbersIndex; int fired;
        int ev1 = ctx.Events.Count;
        bool c1 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, "ambush", null, out fired);
        R.Ok(c1 && fired == 3 && u.KwValue("flank") == 1 && u.KwValue("blast") == 2 && u.KwValue("concussive") == 1 && !u.Has("concussion") && u.KwValue("concussion") == 0 && RecOk(u, "flank", 1, 1) && RecOk(u, "blast", 2, 1) && RecOk(u, "concussive", 1, 1) && u.TraitEffects.Count == 3 && TempCount(u) == 3,
            "edge.GSC69.twice.firstCast", "claimed=" + c1 + " fired=" + fired + " " + Rich(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GSC69.twice.firstCounters", Counters());
        int ev2 = ctx.Events.Count; int ri2 = ctx.RandomNumbersIndex;
        bool c2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, "ambush", null, out fired);
        R.Ok(c2 && fired == 3 && u.KwValue("flank") == 2 && u.KwValue("blast") == 4 && u.KwValue("concussive") == 2 && !u.Has("concussion") && u.KwValue("concussion") == 0 && ctx.RandomNumbersIndex == ri2, "edge.GSC69.twice.secondCastStacksCanonicalOnlyNoLegacy", "claimed=" + c2 + " fired=" + fired + " " + Rich(u));
        R.Ok(RecOk(u, "flank", 2, 1) && RecCountT(u, "flank", 1) == 1 && RecOk(u, "blast", 4, 1) && RecCountT(u, "blast", 1) == 1 && RecOk(u, "concussive", 2, 1) && RecCountT(u, "concussive", 1) == 1 && u.TraitEffects.Count == 3, "edge.GSC69.twice.recordsMergedOneEachValues2_4_2", TraitDump(u));
        R.Ok(TempCount(u) == 6 && TempOccurrences(u, true, "flank", 1, 0, false, true) == 2 && TempOccurrences(u, true, "blast", 2, 0, false, true) == 2 && TempOccurrences(u, true, "concussive", 1, 0, false, true) == 2 && TempOccurrences(u, true, "concussion", 1, 0, false, false) == 0,
            "edge.GSC69.twice.tempBuffTwoLayersPerCanonicalKeywordNoAlias", TraitDump(u));
        R.Ok(Exec == 2 && Steps == 6 && Buffed == 6 && Declined == 0 && Drift == 0, "edge.GSC69.twice.countersExec2Steps6Buffed6", Counters());
        int e20 = LogIdx(ctx, ev2, "原子引擎[AddTrait]·GSC69·ambush·step0"), e21 = LogIdx(ctx, ev2, "原子引擎[AddTrait]·GSC69·ambush·step1"), e22 = LogIdx(ctx, ev2, "原子引擎[AddTrait]·GSC69·ambush·step2");
        string L0 = EvAt(ctx, e20), L1 = EvAt(ctx, e21), L2 = EvAt(ctx, e22);
        R.Ok(e20 >= 0 && e21 > e20 && e22 > e21 && L0.Contains("KwValue 1→2，记录 1→1 · 已有→并入已有记录合并") && L0.Contains("限时TempBuff 3→4") && L1.Contains("KwValue 2→4，记录 1→1 · 已有→并入已有记录合并") && L1.Contains("限时TempBuff 4→5") && L2.Contains("KwValue 1→2，记录 1→1 · 已有→并入已有记录合并") && L2.Contains("限时TempBuff 5→6") && L2.IndexOf("另镜像遗留键", StringComparison.Ordinal) < 0 && L2.IndexOf("concussion", StringComparison.Ordinal) < 0,
            "edge.GSC69.twice.secondCastLogsMergeAndIndependentTemps", L0 + " || " + L2);
        int evEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.Has("ambush") && u.KwValue("ambush") == 1 && u.Keywords.Count == 1 && u.TraitEffects.Count == 0 && TempCount(u) == 0 && Exec == 2 && Steps == 6 && Buffed == 6 && Drift == 0, "edge.GSC69.twice.endTurnAllSixLayersRolledBackStaticAmbushKeptCountersFrozen", Rich(u) + " " + Counters());
        R.Ok(LogIdx(ctx, evEnd, "6 条「本回合」增益到期") >= 0, "edge.GSC69.twice.eotLogCounts6Layers", "ev=" + CountLog(ctx, evEnd, "条「本回合」增益到期"));
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.TraitEffects.Count == 0 && TempCount(u) == 0 && Exec == 2 && Steps == 6 && Buffed == 6, "edge.GSC69.twice.afterRoundStaysBaseline", Rich(u));

        // ② 预存 runtime 词（legacy concussion=1、flank=1）：施放只加规范层、到期只撤授予的规范层；预存遗留 concussion 与 flank 原样保留不被误摘
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 52); var u2 = PlaceReady(ctx2, 0, 1, Get(pool, "GSC69")); if (u2 == null) { R.Ok(false, "edge.GSC69.preexisting.setup", "null"); return; }
        u2.AddKeyword("concussion", 1); u2.AddKeyword("flank", 1);
        string before2 = Rich(u2);
        R.Ok(u2.KwValue("flank") == 1 && u2.KwValue("concussion") == 1 && !u2.Has("concussive") && !u2.Has("blast") && u2.TraitEffects.Count == 0 && TempCount(u2) == 0, "edge.GSC69.preexisting.fixture", before2);
        bool cx = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, u2, "ambush", null, out fired);
        R.Ok(cx && fired == 3 && u2.KwValue("flank") == 2 && u2.KwValue("blast") == 2 && u2.KwValue("concussive") == 1 && u2.Has("concussion") && u2.KwValue("concussion") == 1 && u2.KwValue("synapse") == 0, "edge.GSC69.preexisting.addsOnTopFlank1to2LegacyKeptAt1NotStackedCanonical0to1", "claimed=" + cx + " fired=" + fired + " " + Rich(u2));
        R.Ok(RecOk(u2, "flank", 1, 1) && RecOk(u2, "blast", 2, 1) && RecOk(u2, "concussive", 1, 1) && u2.TraitEffects.Count == 3 && TempCount(u2) == 3 && TempOccurrences(u2, true, "concussive", 1, 0, false, true) == 1 && TempOccurrences(u2, true, "concussion", 1, 0, false, false) == 0, "edge.GSC69.preexisting.onlyNewLayersRecordedAndTemped", TraitDump(u2));
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        R.Ok(Rich(u2) == before2 && u2.KwValue("flank") == 1 && u2.KwValue("concussion") == 1 && !u2.Has("blast") && !u2.Has("concussive") && u2.TraitEffects.Count == 0 && TempCount(u2) == 0 && Exec == 1 && Steps == 3 && Buffed == 3, "edge.GSC69.preexisting.endTurnRemovesOnlyGrantedLayerRestoresExactPreexisting", Rich(u2) + " " + Counters());

        // ③ 预存规范词 concussive=1（无 legacy 键）：施放后规范层 1→2、不产生遗留键；到期后规范层回 1、遗留键仍 0（规范-only 口径：无镜像层）
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 53); var u3 = PlaceReady(ctx3, 0, 1, Get(pool, "GSC69")); if (u3 == null) { R.Ok(false, "edge.GSC69.preexistingCanonical.setup", "null"); return; }
        u3.AddKeyword("concussive", 1); string before3 = Rich(u3);
        bool cy = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, u3, "ambush", null, out fired);
        R.Ok(cy && fired == 3 && u3.KwValue("concussive") == 2 && !u3.Has("concussion") && u3.KwValue("concussion") == 0 && u3.KwValue("flank") == 1 && u3.KwValue("blast") == 2 && u3.TraitEffects.Count == 3 && TempCount(u3) == 3 && TempOccurrences(u3, true, "concussive", 1, 0, false, true) == 1, "edge.GSC69.preexistingCanonical.canonical1to2NoLegacyKeyNoMirror", "claimed=" + cy + " fired=" + fired + " " + Rich(u3));
        RuleCore.EndTurn(ctx3); RuleCore.PumpActionQueues(ctx3);
        R.Ok(Rich(u3) == before3 && u3.KwValue("concussive") == 1 && u3.KwValue("concussion") == 0 && !u3.Has("flank") && !u3.Has("blast") && u3.TraitEffects.Count == 0 && TempCount(u3) == 0, "edge.GSC69.preexistingCanonical.endTurnRestoresPreexistingCanonicalOnly", Rich(u3) + " " + Counters());
    }

    static void EdgeGsc69TriggersAndSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 自己回合面朝下挨伤害：真翻开 + 伏击触发 → 本 lane 三行；回合末全撤
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 61); int placed; int code = PlayFromHand(ctx, Get(pool, "GSC69"), 0, out placed); var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        if (code != RuleCodes.OK || u == null) { R.Ok(false, "edge.GSC69.ownTurnHurt.setup", "code=" + code); return; }
        int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int d = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B499_OWNHURT"); RuleCore.PumpActionQueues(ctx);
        R.Ok(d == 1 && u.Health == 3 && !u.FaceDown && !u.Has("ambush") && u.KwValue("flank") == 1 && u.KwValue("blast") == 2 && u.KwValue("concussive") == 1 && !u.Has("concussion") && u.KwValue("concussion") == 0 && RecOk(u, "flank", 1, 1) && RecOk(u, "blast", 2, 1) && RecOk(u, "concussive", 1, 1) && u.TraitEffects.Count == 3 && TempCount(u) == 3,
            "edge.GSC69.ownTurnHurt.ownTurnFaceDownDamageRevealsAndTriggersAllThree", Rich(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GSC69.ownTurnHurt.counters", Counters());
        R.Ok(LogIdx(ctx, ev0, "面朝下时挨了 1 点伤害 → **翻开**，伏击效果触发") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·GSC69·ambush·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·GSC69·ambush·step2") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait+AddTrait+AddTrait]·GSC69·ambush：") >= 0 && CountLog(ctx, ev0, "原子引擎[") == 4, "edge.GSC69.ownTurnHurt.logsRevealThenAtom", "ev=" + CountLog(ctx, ev0, "原子引擎["));
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.Keywords.Count == 0 && u.TraitEffects.Count == 0 && TempCount(u) == 0 && Exec == 1 && Steps == 3 && Buffed == 3, "edge.GSC69.ownTurnHurt.endTurnRollsBack", Rich(u) + " " + Counters());

        // ② 对手回合面朝下挨伤害：只露脸、不触发伏击（fireNow=false）→ 原子零计数零状态
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 62); int placed2; int code2 = PlayFromHand(ctx2, Get(pool, "GSC69"), 0, out placed2); var u2 = placed2 >= 0 ? ctx2.Players[0].Board[placed2] : null;
        if (code2 != RuleCodes.OK || u2 == null) { R.Ok(false, "edge.GSC69.enemyTurnHurt.setup", "code=" + code2); return; }
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        int ev2 = ctx2.Events.Count; int ri2 = ctx2.RandomNumbersIndex;
        int d2 = RuleCore.HurtWithSourceForTest(ctx2, u2, 1, "B499_OPPHURT"); RuleCore.PumpActionQueues(ctx2);
        R.Ok(ctx2.Active == 1 && d2 == 1 && u2.Health == 3 && !u2.FaceDown && !u2.Has("ambush") && !u2.Has("flank") && !u2.Has("blast") && !u2.Has("concussive") && !u2.Has("concussion") && u2.TraitEffects.Count == 0 && TempCount(u2) == 0,
            "edge.GSC69.enemyTurnHurt.onlyRevealsNoTraits", "active=" + ctx2.Active + " " + Rich(u2));
        R.Ok(ZeroCounts() && ctx2.RandomNumbersIndex == ri2 && CountLog(ctx2, ev2, "原子引擎[") == 0 && LogIdx(ctx2, ev2, "不是它主人的回合 ⇒ 这次伏击效果不触发") >= 0, "edge.GSC69.enemyTurnHurt.zeroCountsZeroAtomLog", Counters());

        // ③ Synapse 携带者：同关键词部队路口径不 yield，正常得三条且回合末撤，Synapse 预存词保留
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 63); var syn = PlaceReady(ctx3, 0, 1, Get(pool, "GSC69")); if (syn == null) { R.Ok(false, "edge.GSC69.synapse.setup", "null"); return; }
        syn.AddKeyword(KeywordTable.Synapse, 1); int ri3 = ctx3.RandomNumbersIndex; int fired;
        bool cs = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, syn, "ambush", null, out fired);
        R.Ok(cs && fired == 3 && syn.Has(KeywordTable.Synapse) && syn.KwValue("synapse") == 1 && syn.KwValue("flank") == 1 && syn.KwValue("blast") == 2 && syn.KwValue("concussive") == 1 && !syn.Has("concussion") && syn.KwValue("concussion") == 0 && syn.TraitEffects.Count == 3 && TempCount(syn) == 3,
            "edge.GSC69.synapseCarrier.sameFamilyNoYield.normalSelfTraits", "claimed=" + cs + " fired=" + fired + " " + Rich(syn));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Drift == 0 && ctx3.RandomNumbersIndex == ri3, "edge.GSC69.synapseCarrier.countersNormal", Counters());
        RuleCore.EndTurn(ctx3); RuleCore.PumpActionQueues(ctx3);
        R.Ok(syn.Has(KeywordTable.Synapse) && syn.KwValue("synapse") == 1 && !syn.Has("flank") && !syn.Has("blast") && !syn.Has("concussive") && !syn.Has("concussion") && syn.KwValue("concussive") == 0 && syn.TraitEffects.Count == 0 && TempCount(syn) == 0 && Exec == 1 && Steps == 3 && Buffed == 3,
            "edge.GSC69.synapseCarrier.endTurnOnlyGrantedTraitsRemovedSynapseKept", Rich(syn) + " " + Counters());

        // ④ 敌方载体直接入口：owner=1，限时层 Owner=TargetOwner=1，只增益该敌方自己；我方/双方督军不变；回合末撤
        ResetMine();
        var ctx4 = Ctx(pool, SeedBase + 64); var ally = PlaceReady(ctx4, 0, 0, Get(pool, "AM12")); var eg = PlaceReady(ctx4, 1, 1, Get(pool, "GSC69")); if (ally == null || eg == null) { R.Ok(false, "edge.GSC69.enemyCarrier.setup", "null"); return; }
        string aB = Rich(ally), h0B = Rich(ctx4.Players[0].Warlord), h1B = Rich(ctx4.Players[1].Warlord); int ri4 = ctx4.RandomNumbersIndex;
        bool ce = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, eg, "ambush", ctx4.Players[0].Warlord, out fired);
        R.Ok(ce && fired == 3 && eg.KwValue("flank") == 1 && eg.KwValue("blast") == 2 && eg.KwValue("concussive") == 1 && !eg.Has("concussion") && eg.KwValue("concussion") == 0 && eg.TraitEffects.Count == 3 && TempCount(eg) == 3
            && TempOccurrences(eg, true, "flank", 1, 1, false, true) == 1 && TempOccurrences(eg, true, "blast", 2, 1, false, true) == 1 && TempOccurrences(eg, true, "concussive", 1, 1, false, true) == 1 && TempOccurrences(eg, true, "concussion", 1, 1, false, false) == 0
            && Rich(ally) == aB && Rich(ctx4.Players[0].Warlord) == h0B && Rich(ctx4.Players[1].Warlord) == h1B,
            "edge.GSC69.enemyCarrier.onlyEnemyCarrierBuffedOwner1.chosenWarlordIgnored", "claimed=" + ce + " fired=" + fired + " " + Rich(eg));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Drift == 0 && ctx4.RandomNumbersIndex == ri4, "edge.GSC69.enemyCarrier.countersNormal.noRng", Counters());
        RuleCore.EndTurn(ctx4); RuleCore.PumpActionQueues(ctx4);
        R.Ok(!eg.Has("flank") && !eg.Has("blast") && !eg.Has("concussive") && !eg.Has("concussion") && eg.TraitEffects.Count == 0 && TempCount(eg) == 0 && Rich(ally) == aB && Exec == 1 && Steps == 3 && Buffed == 3, "edge.GSC69.enemyCarrier.endTurnRolledBack", Rich(eg) + " " + Counters());
    }

    // ==================================================================================================
    //  NEG：错入口 / 邻形 / 运行期投影漂移 / truth 漂移
    // ==================================================================================================
    static void NegEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 两卡各走其它绑定关键字 / 空关键字：不认领、零计数零状态零 RNG 零原子日志
        string[] wrongS27 = { "ambush", "regiment", "ecstasy", "", null };
        for (int i = 0; i < wrongS27.Length; i++)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 71 + i); var u = PlaceReady(ctx, 0, 1, Get(pool, "SOR27")); if (u == null) { R.Ok(false, "neg.SOR27.wrongKw" + i + ".setup", "null"); continue; }
            string before = Rich(u); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired = -1;
            bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, wrongS27[i], null, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(u) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.SOR27.wrongKeyword[" + (wrongS27[i] ?? "null") + "].falseZeroCountsZeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        string[] wrongG69 = { "penitence", "regiment", "ecstasy", "", null };
        for (int i = 0; i < wrongG69.Length; i++)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 81 + i); var u = PlaceReady(ctx, 0, 1, Get(pool, "GSC69")); if (u == null) { R.Ok(false, "neg.GSC69.wrongKw" + i + ".setup", "null"); continue; }
            string before = Rich(u); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired = -1;
            bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, wrongG69[i], null, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(u) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.GSC69.wrongKeyword[" + (wrongG69[i] ?? "null") + "].falseZeroCountsZeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        // 战术入口：部队卡一律 false 零计数零状态（同旧 B497/B498 units 反向）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 91); var hero0 = ctx.Players[0].Warlord; var inf = PlaceReady(ctx, 0, 0, Get(pool, "AM12")); var veh = PlaceReady(ctx, 0, 1, Get(pool, "GSC9")); var foe = PlaceReady(ctx, 1, 0, Get(pool, "GSC11"));
            if (inf == null || veh == null || foe == null) { R.Ok(false, "neg.tacticEntry.setup", "null"); return; }
            string sig = Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
            string[] units = { S27, G69 };
            for (int i = 0; i < units.Length; i++)
            {
                int fired = -1; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, units[i]), inf, out fired);
                int fired2 = -1; bool claimed2 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, units[i]), veh, out fired2);
                R.Ok(!claimed && !claimed2 && fired == 0 && fired2 == 0 && ZeroCounts() && (Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(foe)) == sig && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                    "neg.tacticEntry.rejectsUnit." + units[i], "claimed=" + claimed + "/" + claimed2 + " fired=" + fired + "/" + fired2 + " " + Counters());
            }
            // 孤立无主载体：关键词入口不认领
            var orphan27 = new UnitState(ctx.NewInstance(Get(pool, "SOR27")), false); var orphan69 = new UnitState(ctx.NewInstance(Get(pool, "GSC69")), false);
            int fo; bool co27 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, orphan27, "penitence", null, out fo);
            int fo2; bool co69 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, orphan69, "ambush", null, out fo2);
            R.Ok(!co27 && !co69 && fo == 0 && fo2 == 0 && ZeroCounts() && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.orphanCarrier.noOwner.falseZeroCounts", "SOR27=" + co27 + " GSC69=" + co69 + " " + Counters());
        }
        // 旧 lane 代表经同入口仍由旧 lane 认领（v8 没抢）
        ResetMine();
        var am25 = Get(pool, "AM25"); var am45 = Get(pool, "AM45"); var da50 = Get(pool, "DA50");
        R.Ok(am25 != null && RuleCore.StructuredAtomSnapshotForTest(am25).Length == 1 && RuleCore.StructuredAtomSnapshotForTest(am25)[0].Lane == "keyword_unit" && RuleCore.StructuredAtomKeywordForCardForTest(am25) == "regiment" && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(am25), "neg.oldLane.AM25.genericUnchanged", "AM25 still v3 keyword_unit/regiment");
        R.Ok(am45 != null && RuleCore.StructuredAtomBuffOnlySnapshotForTest(am45).Length == 1 && RuleCore.StructuredAtomBuffOnlySnapshotForTest(am45)[0].Lane == "tactic_body_buffonly" && RuleCore.StructuredAtomSnapshotForTest(am45).Length == 0 && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(am45), "neg.oldLane.AM45.v6Unchanged", "AM45 still v6");
        R.Ok(da50 != null && RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(da50).Length == 1 && RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(da50)[0].Lane == "tactic_body_buffonly_timed" && RuleCore.StructuredAtomSnapshotForTest(da50).Length == 0 && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(da50), "neg.oldLane.DA50.v7Unchanged", "DA50 still v7");
        R.Ok(ZeroCounts(), "neg.oldLane.noCountsDuringPredicates", Counters());

        // 邻形 / 其它 owner 的卡：v8 一律不认领、v8 快照为空
        string[] neighbors = { "GSC20", "GSC32", "GSC25", "GSC16", "GSC28", "GSC11", "GSC9", "AM25", "EC25", "EC7", "AM14", "AM31", "AM37", "EC19", "EC24", "EC27", "AM7", "SOR8", "SOR10", "SOR15", "SOR21", "SOR32", "AM45", "GOF101", "GSC57", "GOF81", "SOR33", "ASH16", "TL63", "UM33" };
        ResetMine();
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]);
            var s8 = c == null ? null : RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c);
            bool owns = c != null && RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c);
            R.Ok(c != null && !owns && (s8 == null || s8.Length == 0), "neg.v8NotOursNeighbor." + neighbors[i], c == null ? "missing" : "ownsV8=" + owns + " snap=" + (s8 == null ? -1 : s8.Length));
        }
        R.Ok(ZeroCounts(), "neg.neighborScan.noDriftNoCounts", Counters());
    }

    // --------------------------------------------------------------------------------------------------
    //  运行期投影漂移：改真 CardDef 投影 → Drift+1 整卡 false 零计数零状态零日志零 RNG → 恢复后再认领
    // --------------------------------------------------------------------------------------------------
    delegate void RuntimeMutation(CardDef card);
    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDatabase.AbilityBuffSpec BuffByTrait(CardDef c, int trait) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Trait == trait) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string kw, RuntimeMutation mutate, RuntimeMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var carrier = PlaceReady(ctx, 0, 1, card); var sentinel = PlaceReady(ctx, 0, 0, Get(pool, "AM12")); var foe = PlaceReady(ctx, 1, 0, Get(pool, "GSC9"));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        if (card == null || carrier == null || sentinel == null || foe == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null"); return; }
        string before = Rich(carrier) + " || " + Rich(sentinel) + " || " + Rich(foe) + " || " + Rich(hero0) + " || " + Rich(hero1); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed = true; int fired = -7; string why = "";
        try
        {
            mutate(card);
            claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, kw, null, out fired);
            why = Counters();
        }
        finally { restore(card); }
        string after = Rich(carrier) + " || " + Rich(sentinel) + " || " + Rich(foe) + " || " + Rich(hero0) + " || " + Rich(hero1);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " stateSame=" + (after == before) + " rng=" + (ctx.RandomNumbersIndex == ri0) + " logs=" + CountLog(ctx, ev0, "原子引擎["));
        R.Ok(RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(card) && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && after == before,
            "neg.runtimeDrift." + name + ".restoredOwnsAgainNoCounts", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 1000;
        // ── SOR27（trigger130 两行）──
        RuntimeDriftCase(R, pool, s++, "SOR27_rtRow0Ca40to10", S27, "penitence", c => { c.TriggerAbilityRowsOf(130)[0].Ca = 10; }, c => { c.TriggerAbilityRowsOf(130)[0].Ca = 40; });
        RuntimeDriftCase(R, pool, s++, "SOR27_rtRow1Ca40to30", S27, "penitence", c => { c.TriggerAbilityRowsOf(130)[1].Ca = 30; }, c => { c.TriggerAbilityRowsOf(130)[1].Ca = 40; });
        RuntimeDriftCase(R, pool, s++, "SOR27_rtRow1Lg1to0", S27, "penitence", c => { c.TriggerAbilityRowsOf(130)[1].Lg = 0; }, c => { c.TriggerAbilityRowsOf(130)[1].Lg = 1; });
        RuntimeDriftCase(R, pool, s++, "SOR27_rtRow0Pa0to10", S27, "penitence", c => { c.TriggerAbilityRowsOf(130)[0].Pa = 10; }, c => { c.TriggerAbilityRowsOf(130)[0].Pa = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_rtRow1TriggerValue0to1", S27, "penitence", c => { c.TriggerAbilityRowsOf(130)[1].TriggerValue = 1; }, c => { c.TriggerAbilityRowsOf(130)[1].TriggerValue = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow0TargetsAffected20to30", S27, "penitence", c => { CritOf(c, 0).TargetsAffected = 30; }, c => { CritOf(c, 0).TargetsAffected = 20; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow1TargetsAffected20to10", S27, "penitence", c => { CritOf(c, 1).TargetsAffected = 10; }, c => { CritOf(c, 1).TargetsAffected = 20; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow0IncludeMinions0to1", S27, "penitence", c => { CritOf(c, 0).IncludeMinions = 1; }, c => { CritOf(c, 0).IncludeMinions = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow1FriendlyUnits0to1", S27, "penitence", c => { CritOf(c, 1).FriendlyUnits = 1; }, c => { CritOf(c, 1).FriendlyUnits = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow0TraitsFilter0to390", S27, "penitence", c => { CritOf(c, 0).TraitsFilter = 390; }, c => { CritOf(c, 0).TraitsFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow1KeywordFilter0to10", S27, "penitence", c => { CritOf(c, 1).KeywordFilter = 10; }, c => { CritOf(c, 1).KeywordFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow0MaxTargets0to1", S27, "penitence", c => { CritOf(c, 0).MaxTargets = 1; }, c => { CritOf(c, 0).MaxTargets = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow1IncludeSelf0to1", S27, "penitence", c => { CritOf(c, 1).IncludeSelf = 1; }, c => { CritOf(c, 1).IncludeSelf = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_critRow0PlayerTurnMinus1to1", S27, "penitence", c => { CritOf(c, 0).PlayerTurn = 1; }, c => { CritOf(c, 0).PlayerTurn = -1; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0Trait460to350", S27, "penitence", c => { BuffOf(c, 0).Trait = 350; }, c => { BuffOf(c, 0).Trait = 460; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1Trait350to460", S27, "penitence", c => { BuffOf(c, 1).Trait = 460; }, c => { BuffOf(c, 1).Trait = 350; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0TraitValue0to1", S27, "penitence", c => { BuffOf(c, 0).TraitValue = 1; }, c => { BuffOf(c, 0).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1TraitValue2to1", S27, "penitence", c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 2; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0UntilEndOfTurn0to1", S27, "penitence", c => { BuffOf(c, 0).UntilEndOfTurn = 1; }, c => { BuffOf(c, 0).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1UntilEndOfTurn0to1", S27, "penitence", c => { BuffOf(c, 1).UntilEndOfTurn = 1; }, c => { BuffOf(c, 1).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0UntilPlayerTurnStart0to1", S27, "penitence", c => { BuffOf(c, 0).UntilPlayerTurnStart = 1; }, c => { BuffOf(c, 0).UntilPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1UntilEnemyTurnStart0to1", S27, "penitence", c => { BuffOf(c, 1).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 1).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0UntilFollowingPlayerTurnStart0to1", S27, "penitence", c => { BuffOf(c, 0).UntilFollowingPlayerTurnStart = 1; }, c => { BuffOf(c, 0).UntilFollowingPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1UntilNextAttack0to1", S27, "penitence", c => { BuffOf(c, 1).UntilNextAttack = 1; }, c => { BuffOf(c, 1).UntilNextAttack = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0MeleeChange0to1", S27, "penitence", c => { BuffOf(c, 0).MeleeAttackChange = 1; }, c => { BuffOf(c, 0).MeleeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1RangeChange0to1", S27, "penitence", c => { BuffOf(c, 1).RangeAttackChange = 1; }, c => { BuffOf(c, 1).RangeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0ArmourChange0to1", S27, "penitence", c => { BuffOf(c, 0).ArmourChange = 1; }, c => { BuffOf(c, 0).ArmourChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1HealthChange0to1", S27, "penitence", c => { BuffOf(c, 1).HealthChange = 1; }, c => { BuffOf(c, 1).HealthChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0Extrinsic0to1", S27, "penitence", c => { BuffOf(c, 0).Extrinsic = 1; }, c => { BuffOf(c, 0).Extrinsic = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1ExtrinsicVariable0to1", S27, "penitence", c => { BuffOf(c, 1).ExtrinsicVariable = 1; }, c => { BuffOf(c, 1).ExtrinsicVariable = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0PermanentBuff0to1", S27, "penitence", c => { BuffOf(c, 0).PermanentBuff = 1; }, c => { BuffOf(c, 0).PermanentBuff = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1DoNotStack0to1", S27, "penitence", c => { BuffOf(c, 1).DoNotStack = 1; }, c => { BuffOf(c, 1).DoNotStack = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0NewRace0to1", S27, "penitence", c => { BuffOf(c, 0).NewRace = 1; }, c => { BuffOf(c, 0).NewRace = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow1CostChange0to1", S27, "penitence", c => { BuffOf(c, 1).CostChange = 1; }, c => { BuffOf(c, 1).CostChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0RandomValueChange0to1", S27, "penitence", c => { BuffOf(c, 0).RandomValueChange = 1; }, c => { BuffOf(c, 0).RandomValueChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0BuffType3to1", S27, "penitence", c => { BuffOf(c, 0).BuffType = 1; }, c => { BuffOf(c, 0).BuffType = 3; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0Lg0to1", S27, "penitence", c => { BuffOf(c, 0).Lg = 1; }, c => { BuffByTrait(c, 460).Lg = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_buffRow0IsHandBuffTrue", S27, "penitence", c => { BuffOf(c, 0).IsHandBuff = true; }, c => { BuffOf(c, 0).IsHandBuff = false; });
        RuntimeDriftCase(R, pool, s++, "SOR27_damageRow0Min0to1", S27, "penitence", c => { c.AbilityDamageAt(0, 0).Min = 1; }, c => { c.AbilityDamageAt(0, 0).Min = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_damageRow1Max0to1", S27, "penitence", c => { c.AbilityDamageAt(0, 1).Max = 1; }, c => { c.AbilityDamageAt(0, 1).Max = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_damageRow0Type0to3", S27, "penitence", c => { c.AbilityDamageAt(0, 0).Type = 3; }, c => { c.AbilityDamageAt(0, 0).Type = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_damageRow1ValueOptions0to1", S27, "penitence", c => { c.AbilityDamageAt(0, 1).ValueOptions = 1; }, c => { c.AbilityDamageAt(0, 1).ValueOptions = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR27_healInjection", S27, "penitence", c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, c => { c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        RuntimeDriftCase(R, pool, s++, "SOR27_manaInjection", S27, "penitence", c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); }, c => { c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); });

        // ── GSC69（trigger670 三行；Pa10）──
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow0Ca40to10", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[0].Ca = 10; }, c => { c.TriggerAbilityRowsOf(670)[0].Ca = 40; });
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow2Ca40to30", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[2].Ca = 30; }, c => { c.TriggerAbilityRowsOf(670)[2].Ca = 40; });
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow2Lg2to1", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[2].Lg = 1; }, c => { c.TriggerAbilityRowsOf(670)[2].Lg = 2; });
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow0Pa10to0", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[0].Pa = 0; }, c => { c.TriggerAbilityRowsOf(670)[0].Pa = 10; });
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow2Pa10to20", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[2].Pa = 20; }, c => { c.TriggerAbilityRowsOf(670)[2].Pa = 10; });
        RuntimeDriftCase(R, pool, s++, "GSC69_rtRow1TriggerValue0to1", G69, "ambush", c => { c.TriggerAbilityRowsOf(670)[1].TriggerValue = 1; }, c => { c.TriggerAbilityRowsOf(670)[1].TriggerValue = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow0TargetsAffected20to30", G69, "ambush", c => { CritOf(c, 0).TargetsAffected = 30; }, c => { CritOf(c, 0).TargetsAffected = 20; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow2TargetsAffected20to10", G69, "ambush", c => { CritOf(c, 2).TargetsAffected = 10; }, c => { CritOf(c, 2).TargetsAffected = 20; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow1IncludeMinions0to1", G69, "ambush", c => { CritOf(c, 1).IncludeMinions = 1; }, c => { CritOf(c, 1).IncludeMinions = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow0FriendlyUnits0to1", G69, "ambush", c => { CritOf(c, 0).FriendlyUnits = 1; }, c => { CritOf(c, 0).FriendlyUnits = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow2TraitsFilter0to390", G69, "ambush", c => { CritOf(c, 2).TraitsFilter = 390; }, c => { CritOf(c, 2).TraitsFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow1KeywordFilter0to10", G69, "ambush", c => { CritOf(c, 1).KeywordFilter = 10; }, c => { CritOf(c, 1).KeywordFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow0MaxTargets0to1", G69, "ambush", c => { CritOf(c, 0).MaxTargets = 1; }, c => { CritOf(c, 0).MaxTargets = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow2IncludeHero0to1", G69, "ambush", c => { CritOf(c, 2).IncludeHero = 1; }, c => { CritOf(c, 2).IncludeHero = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_critRow1PlayerTurnMinus1to2", G69, "ambush", c => { CritOf(c, 1).PlayerTurn = 2; }, c => { CritOf(c, 1).PlayerTurn = -1; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0Trait460to350", G69, "ambush", c => { BuffOf(c, 0).Trait = 350; }, c => { BuffOf(c, 0).Trait = 460; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1Trait350to460", G69, "ambush", c => { BuffOf(c, 1).Trait = 460; }, c => { BuffOf(c, 1).Trait = 350; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2Trait930to460", G69, "ambush", c => { BuffOf(c, 2).Trait = 460; }, c => { BuffOf(c, 2).Trait = 930; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0TraitValue0to1", G69, "ambush", c => { BuffOf(c, 0).TraitValue = 1; }, c => { BuffOf(c, 0).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1TraitValue2to1", G69, "ambush", c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 2; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2TraitValue0to1", G69, "ambush", c => { BuffOf(c, 2).TraitValue = 1; }, c => { BuffOf(c, 2).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0UntilEndOfTurn1to0", G69, "ambush", c => { BuffOf(c, 0).UntilEndOfTurn = 0; }, c => { BuffOf(c, 0).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1UntilEndOfTurn1to0", G69, "ambush", c => { BuffOf(c, 1).UntilEndOfTurn = 0; }, c => { BuffOf(c, 1).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2UntilEndOfTurn1to0", G69, "ambush", c => { BuffOf(c, 2).UntilEndOfTurn = 0; }, c => { BuffOf(c, 2).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0UntilPlayerTurnStart0to1", G69, "ambush", c => { BuffOf(c, 0).UntilPlayerTurnStart = 1; }, c => { BuffOf(c, 0).UntilPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1UntilEnemyTurnStart0to1", G69, "ambush", c => { BuffOf(c, 1).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 1).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2UntilFollowingPlayerTurnStart0to1", G69, "ambush", c => { BuffOf(c, 2).UntilFollowingPlayerTurnStart = 1; }, c => { BuffOf(c, 2).UntilFollowingPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0UntilNextAttack0to1", G69, "ambush", c => { BuffOf(c, 0).UntilNextAttack = 1; }, c => { BuffOf(c, 0).UntilNextAttack = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1MeleeChange0to1", G69, "ambush", c => { BuffOf(c, 1).MeleeAttackChange = 1; }, c => { BuffOf(c, 1).MeleeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2RangeChange0to1", G69, "ambush", c => { BuffOf(c, 2).RangeAttackChange = 1; }, c => { BuffOf(c, 2).RangeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0ArmourChange0to1", G69, "ambush", c => { BuffOf(c, 0).ArmourChange = 1; }, c => { BuffOf(c, 0).ArmourChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1HealthChange0to1", G69, "ambush", c => { BuffOf(c, 1).HealthChange = 1; }, c => { BuffOf(c, 1).HealthChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2Extrinsic0to1", G69, "ambush", c => { BuffOf(c, 2).Extrinsic = 1; }, c => { BuffOf(c, 2).Extrinsic = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0ExtrinsicVariable0to1", G69, "ambush", c => { BuffOf(c, 0).ExtrinsicVariable = 1; }, c => { BuffOf(c, 0).ExtrinsicVariable = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1PermanentBuff0to1", G69, "ambush", c => { BuffOf(c, 1).PermanentBuff = 1; }, c => { BuffOf(c, 1).PermanentBuff = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2DoNotStack0to1", G69, "ambush", c => { BuffOf(c, 2).DoNotStack = 1; }, c => { BuffOf(c, 2).DoNotStack = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0NewRace0to1", G69, "ambush", c => { BuffOf(c, 0).NewRace = 1; }, c => { BuffOf(c, 0).NewRace = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1CostChange0to1", G69, "ambush", c => { BuffOf(c, 1).CostChange = 1; }, c => { BuffOf(c, 1).CostChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2RandomValueChange0to1", G69, "ambush", c => { BuffOf(c, 2).RandomValueChange = 1; }, c => { BuffOf(c, 2).RandomValueChange = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2BuffType3to1", G69, "ambush", c => { BuffOf(c, 2).BuffType = 1; }, c => { BuffOf(c, 2).BuffType = 3; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow0Lg0to1", G69, "ambush", c => { BuffOf(c, 0).Lg = 1; }, c => { BuffByTrait(c, 460).Lg = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow2Lg2to0", G69, "ambush", c => { BuffOf(c, 2).Lg = 0; }, c => { BuffByTrait(c, 930).Lg = 2; });
        RuntimeDriftCase(R, pool, s++, "GSC69_buffRow1IsHandBuffTrue", G69, "ambush", c => { BuffOf(c, 1).IsHandBuff = true; }, c => { BuffOf(c, 1).IsHandBuff = false; });
        RuntimeDriftCase(R, pool, s++, "GSC69_damageRow0Min0to1", G69, "ambush", c => { c.AbilityDamageAt(0, 0).Min = 1; }, c => { c.AbilityDamageAt(0, 0).Min = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_damageRow2Max0to1", G69, "ambush", c => { c.AbilityDamageAt(0, 2).Max = 1; }, c => { c.AbilityDamageAt(0, 2).Max = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_damageRow1Type0to3", G69, "ambush", c => { c.AbilityDamageAt(0, 1).Type = 3; }, c => { c.AbilityDamageAt(0, 1).Type = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_damageRow2ValueOptions0to1", G69, "ambush", c => { c.AbilityDamageAt(0, 2).ValueOptions = 1; }, c => { c.AbilityDamageAt(0, 2).ValueOptions = 0; });
        RuntimeDriftCase(R, pool, s++, "GSC69_healInjection", G69, "ambush", c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, c => { c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        RuntimeDriftCase(R, pool, s++, "GSC69_manaInjection", G69, "ambush", c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); }, c => { c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); });
        ResetMine();
    }

    // --------------------------------------------------------------------------------------------------
    //  truth 漂移：改 live CardAbilitiesTruth DTO → 整卡 false 零计数零状态零 Drift → 恢复后再认领
    // --------------------------------------------------------------------------------------------------
    delegate void TruthMutation(CardAbilitiesTruth.CardDto tc);
    static CardAbilitiesTruth.LogicDto TL(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i]; }
    static CardAbilitiesTruth.BuffDto TB(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i].buff; }
    static CardAbilitiesTruth.CriteriaDto TC(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i].targetCriteria; }
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string kw, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        var carrier = PlaceReady(ctx, 0, 1, card); var sentinel = PlaceReady(ctx, 0, 0, Get(pool, "AM12")); var foe = PlaceReady(ctx, 1, 0, Get(pool, "GSC9"));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        if (card == null || tc == null || carrier == null || sentinel == null || foe == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null"); return; }
        string before = Rich(carrier) + " || " + Rich(sentinel) + " || " + Rich(foe) + " || " + Rich(hero0) + " || " + Rich(hero1); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed = true; int fired = -7; string why = "";
        try
        {
            mutate(tc);
            claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, kw, null, out fired);
            why = Counters();
        }
        finally { restore(tc); }
        string after = Rich(carrier) + " || " + Rich(sentinel) + " || " + Rich(foe) + " || " + Rich(hero0) + " || " + Rich(hero1);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.truthDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " stateSame=" + (after == before) + " rng=" + (ctx.RandomNumbersIndex == ri0) + " logs=" + CountLog(ctx, ev0, "原子引擎["));
        R.Ok(RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(card) && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredOwnsAgainZeroCounts", Counters());
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 1500;
        // ── SOR27 ──
        TruthDriftCase(R, pool, s++, "SOR27_row0ChosenAbility40to30", S27, "penitence", tc => { TL(tc, 0).chosenAbility = 30; }, tc => { TL(tc, 0).chosenAbility = 40; });
        TruthDriftCase(R, pool, s++, "SOR27_row0PlayersAffected0to20", S27, "penitence", tc => { TL(tc, 0).playersAffected = 20; }, tc => { TL(tc, 0).playersAffected = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0FurtherMultiplier0to1", S27, "penitence", tc => { TL(tc, 0).furtherMultiplier = 1; }, tc => { TL(tc, 0).furtherMultiplier = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0ChanceOfHappening0to50", S27, "penitence", tc => { TL(tc, 0).chanceOfHappening = 50; }, tc => { TL(tc, 0).chanceOfHappening = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CheckIfCasterInPlay0to1", S27, "penitence", tc => { TL(tc, 0).checkIfCasterInPlay = 1; }, tc => { TL(tc, 0).checkIfCasterInPlay = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0MultiplierTa0to20", S27, "penitence", tc => { TL(tc, 0).multiplier.targetsAffected = 20; }, tc => { TL(tc, 0).multiplier.targetsAffected = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0DamageMin0to1", S27, "penitence", tc => { TL(tc, 0).damage.minDamage = 1; }, tc => { TL(tc, 0).damage.minDamage = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0DamageType0to3", S27, "penitence", tc => { TL(tc, 0).damage.damageType = 3; }, tc => { TL(tc, 0).damage.damageType = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0HealMin0to1", S27, "penitence", tc => { TL(tc, 0).heal.minValue = 1; }, tc => { TL(tc, 0).heal.minValue = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0HandBuffPlayersAffected0to10", S27, "penitence", tc => { TL(tc, 0).handBuff.playersAffected = 10; }, tc => { TL(tc, 0).handBuff.playersAffected = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0ManaBuffManaAmount0to1", S27, "penitence", tc => { TL(tc, 0).manaBuff.manaAmount = 1; }, tc => { TL(tc, 0).manaBuff.manaAmount = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0SummonIsForEnemy0to1", S27, "penitence", tc => { TL(tc, 0).summon.isForEnemy = 1; }, tc => { TL(tc, 0).summon.isForEnemy = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritTargetsAffected20to30", S27, "penitence", tc => { TC(tc, 0).targetsAffected = 30; }, tc => { TC(tc, 0).targetsAffected = 20; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritFriendlyUnits0to1", S27, "penitence", tc => { TC(tc, 0).friendlyUnits = 1; }, tc => { TC(tc, 0).friendlyUnits = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritIncludeHero0to1", S27, "penitence", tc => { TC(tc, 0).includeHero = 1; }, tc => { TC(tc, 0).includeHero = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritIncludeSelf0to1", S27, "penitence", tc => { TC(tc, 0).includeSelf = 1; }, tc => { TC(tc, 0).includeSelf = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritTraitsFilter0to390", S27, "penitence", tc => { TC(tc, 0).traitsFilter = 390; }, tc => { TC(tc, 0).traitsFilter = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritExcludeTrait0to1", S27, "penitence", tc => { TC(tc, 0).excludeTrait = 1; }, tc => { TC(tc, 0).excludeTrait = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritExcludeRace0to1", S27, "penitence", tc => { TC(tc, 0).excludeRace = 1; }, tc => { TC(tc, 0).excludeRace = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritMaxTargets0to1", S27, "penitence", tc => { TC(tc, 0).maxTargets = 1; }, tc => { TC(tc, 0).maxTargets = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritConditionsFilter0to220", S27, "penitence", tc => { TC(tc, 0).conditionsFilter = 220; }, tc => { TC(tc, 0).conditionsFilter = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0CritPlayerTurn0to1", S27, "penitence", tc => { TC(tc, 0).playerTurn = 1; }, tc => { TC(tc, 0).playerTurn = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffBuffType3to1", S27, "penitence", tc => { TB(tc, 0).buffType = 1; }, tc => { TB(tc, 0).buffType = 3; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffTrait460to980", S27, "penitence", tc => { TB(tc, 0).trait = 980; }, tc => { TB(tc, 0).trait = 460; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffTraitValue0to1", S27, "penitence", tc => { TB(tc, 0).traitValue = 1; }, tc => { TB(tc, 0).traitValue = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffUntilEndOfTurn0to1", S27, "penitence", tc => { TB(tc, 0).untilEndOfTurn = 1; }, tc => { TB(tc, 0).untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffUntilPlayerTurnStart0to1", S27, "penitence", tc => { TB(tc, 0).untilPlayerTurnStart = 1; }, tc => { TB(tc, 0).untilPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffUntilEnemyTurnStart0to1", S27, "penitence", tc => { TB(tc, 0).untilEnemyTurnStart = 1; }, tc => { TB(tc, 0).untilEnemyTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffUntilFollowing0to1", S27, "penitence", tc => { TB(tc, 0).untilFollowingPlayerTurnStart = 1; }, tc => { TB(tc, 0).untilFollowingPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffUntilNextAttack0to1", S27, "penitence", tc => { TB(tc, 0).untilNextAttack = 1; }, tc => { TB(tc, 0).untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffMeleeChange0to2", S27, "penitence", tc => { TB(tc, 0).meleeAttackChange = 2; }, tc => { TB(tc, 0).meleeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffRangeChange0to2", S27, "penitence", tc => { TB(tc, 0).rangeAttackChange = 2; }, tc => { TB(tc, 0).rangeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffArmourChange0to1", S27, "penitence", tc => { TB(tc, 0).armourChange = 1; }, tc => { TB(tc, 0).armourChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffHealthChange0to1", S27, "penitence", tc => { TB(tc, 0).healthChange = 1; }, tc => { TB(tc, 0).healthChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffMeleeValueOptions0to1", S27, "penitence", tc => { TB(tc, 0).meleeAttackValueOptions = 1; }, tc => { TB(tc, 0).meleeAttackValueOptions = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffCostChange0to1", S27, "penitence", tc => { TB(tc, 0).costChange = 1; }, tc => { TB(tc, 0).costChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffRandomValueChange0to1", S27, "penitence", tc => { TB(tc, 0).randomValueChange = 1; }, tc => { TB(tc, 0).randomValueChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffExtrinsic0to1", S27, "penitence", tc => { TB(tc, 0).extrinsic = 1; }, tc => { TB(tc, 0).extrinsic = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffExtrinsicVariable0to1", S27, "penitence", tc => { TB(tc, 0).extrinsicVariable = 1; }, tc => { TB(tc, 0).extrinsicVariable = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffPermanentBuff0to1", S27, "penitence", tc => { TB(tc, 0).permanentBuff = 1; }, tc => { TB(tc, 0).permanentBuff = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffDoNotStack0to1", S27, "penitence", tc => { TB(tc, 0).doNotStack = 1; }, tc => { TB(tc, 0).doNotStack = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffNewRace0to1", S27, "penitence", tc => { TB(tc, 0).newRace = 1; }, tc => { TB(tc, 0).newRace = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row0BuffMarkOfChaos0to1", S27, "penitence", tc => { TB(tc, 0).markOfChaosType = 1; }, tc => { TB(tc, 0).markOfChaosType = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row1Trait350to460", S27, "penitence", tc => { TB(tc, 1).trait = 460; }, tc => { TB(tc, 1).trait = 350; });
        TruthDriftCase(R, pool, s++, "SOR27_row1TraitValue2to1", S27, "penitence", tc => { TB(tc, 1).traitValue = 1; }, tc => { TB(tc, 1).traitValue = 2; });
        TruthDriftCase(R, pool, s++, "SOR27_row1BuffUntilEndOfTurn0to1", S27, "penitence", tc => { TB(tc, 1).untilEndOfTurn = 1; }, tc => { TB(tc, 1).untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row1BuffMeleeChange0to1", S27, "penitence", tc => { TB(tc, 1).meleeAttackChange = 1; }, tc => { TB(tc, 1).meleeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_row1BuffRangeChange0to1", S27, "penitence", tc => { TB(tc, 1).rangeAttackChange = 1; }, tc => { TB(tc, 1).rangeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_abilityTrigger130to670", S27, "penitence", tc => { tc.abilities[0].trigger = 670; }, tc => { tc.abilities[0].trigger = 130; });
        TruthDriftCase(R, pool, s++, "SOR27_abilityContext40to0", S27, "penitence", tc => { tc.abilities[0].abilityContext = 0; }, tc => { tc.abilities[0].abilityContext = 40; });
        TruthDriftCase(R, pool, s++, "SOR27_abilityTriggerValue0to1", S27, "penitence", tc => { tc.abilities[0].triggerValue = 1; }, tc => { tc.abilities[0].triggerValue = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_abilityPriority0to1", S27, "penitence", tc => { tc.abilities[0].priority = 1; }, tc => { tc.abilities[0].priority = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_abilityRandomChoice0to1", S27, "penitence", tc => { tc.abilities[0].randomAbilityChoice = 1; }, tc => { tc.abilities[0].randomAbilityChoice = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_targeted0to1", S27, "penitence", tc => { tc.targeted = 1; }, tc => { tc.targeted = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_hasActiveAbility0to1", S27, "penitence", tc => { tc.hasActiveAbility = 1; }, tc => { tc.hasActiveAbility = 0; });
        TruthDriftCase(R, pool, s++, "SOR27_hasAlternativeAbility0to1", S27, "penitence", tc => { tc.hasAlternativeAbility = 1; }, tc => { tc.hasAlternativeAbility = 0; });

        // ── GSC69 ──
        TruthDriftCase(R, pool, s++, "GSC69_row0ChosenAbility40to30", G69, "ambush", tc => { TL(tc, 0).chosenAbility = 30; }, tc => { TL(tc, 0).chosenAbility = 40; });
        TruthDriftCase(R, pool, s++, "GSC69_row1PlayersAffected10to0", G69, "ambush", tc => { TL(tc, 1).playersAffected = 0; }, tc => { TL(tc, 1).playersAffected = 10; });
        TruthDriftCase(R, pool, s++, "GSC69_row2PlayersAffected10to20", G69, "ambush", tc => { TL(tc, 2).playersAffected = 20; }, tc => { TL(tc, 2).playersAffected = 10; });
        TruthDriftCase(R, pool, s++, "GSC69_row0FurtherMultiplier0to1", G69, "ambush", tc => { TL(tc, 0).furtherMultiplier = 1; }, tc => { TL(tc, 0).furtherMultiplier = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1ChanceOfHappening0to50", G69, "ambush", tc => { TL(tc, 1).chanceOfHappening = 50; }, tc => { TL(tc, 1).chanceOfHappening = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2CheckIfCasterInPlay0to1", G69, "ambush", tc => { TL(tc, 2).checkIfCasterInPlay = 1; }, tc => { TL(tc, 2).checkIfCasterInPlay = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0MultiplierTa0to20", G69, "ambush", tc => { TL(tc, 0).multiplier.targetsAffected = 20; }, tc => { TL(tc, 0).multiplier.targetsAffected = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1DamageMin0to1", G69, "ambush", tc => { TL(tc, 1).damage.minDamage = 1; }, tc => { TL(tc, 1).damage.minDamage = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2DamageValueOptions0to1", G69, "ambush", tc => { TL(tc, 2).damage.valueOptions = 1; }, tc => { TL(tc, 2).damage.valueOptions = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0HealMin0to1", G69, "ambush", tc => { TL(tc, 0).heal.minValue = 1; }, tc => { TL(tc, 0).heal.minValue = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1HandBuffPlayersAffected0to10", G69, "ambush", tc => { TL(tc, 1).handBuff.playersAffected = 10; }, tc => { TL(tc, 1).handBuff.playersAffected = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2ManaBuffManaAmount0to1", G69, "ambush", tc => { TL(tc, 2).manaBuff.manaAmount = 1; }, tc => { TL(tc, 2).manaBuff.manaAmount = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0SummonIsForEnemy0to1", G69, "ambush", tc => { TL(tc, 0).summon.isForEnemy = 1; }, tc => { TL(tc, 0).summon.isForEnemy = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0CritTargetsAffected20to30", G69, "ambush", tc => { TC(tc, 0).targetsAffected = 30; }, tc => { TC(tc, 0).targetsAffected = 20; });
        TruthDriftCase(R, pool, s++, "GSC69_row1CritFriendlyUnits0to1", G69, "ambush", tc => { TC(tc, 1).friendlyUnits = 1; }, tc => { TC(tc, 1).friendlyUnits = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2CritIncludeMinions0to1", G69, "ambush", tc => { TC(tc, 2).includeMinions = 1; }, tc => { TC(tc, 2).includeMinions = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0CritKeywordFilter0to10", G69, "ambush", tc => { TC(tc, 0).keywordFilter = 10; }, tc => { TC(tc, 0).keywordFilter = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1CritTraitsFilter0to390", G69, "ambush", tc => { TC(tc, 1).traitsFilter = 390; }, tc => { TC(tc, 1).traitsFilter = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2CritExcludeTrait0to1", G69, "ambush", tc => { TC(tc, 2).excludeTrait = 1; }, tc => { TC(tc, 2).excludeTrait = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1CritMaxTargets0to1", G69, "ambush", tc => { TC(tc, 1).maxTargets = 1; }, tc => { TC(tc, 1).maxTargets = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0CritPlayerTurn0to1", G69, "ambush", tc => { TC(tc, 0).playerTurn = 1; }, tc => { TC(tc, 0).playerTurn = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffBuffType3to1", G69, "ambush", tc => { TB(tc, 0).buffType = 1; }, tc => { TB(tc, 0).buffType = 3; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffBuffType3to1", G69, "ambush", tc => { TB(tc, 1).buffType = 1; }, tc => { TB(tc, 1).buffType = 3; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffTrait930to460", G69, "ambush", tc => { TB(tc, 2).trait = 460; }, tc => { TB(tc, 2).trait = 930; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffTrait460to350", G69, "ambush", tc => { TB(tc, 0).trait = 350; }, tc => { TB(tc, 0).trait = 460; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffTraitValue2to0", G69, "ambush", tc => { TB(tc, 1).traitValue = 0; }, tc => { TB(tc, 1).traitValue = 2; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffTraitValue0to1", G69, "ambush", tc => { TB(tc, 2).traitValue = 1; }, tc => { TB(tc, 2).traitValue = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffUntilEndOfTurn1to0", G69, "ambush", tc => { TB(tc, 0).untilEndOfTurn = 0; }, tc => { TB(tc, 0).untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffUntilEndOfTurn1to0", G69, "ambush", tc => { TB(tc, 1).untilEndOfTurn = 0; }, tc => { TB(tc, 1).untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffUntilEndOfTurn1to0", G69, "ambush", tc => { TB(tc, 2).untilEndOfTurn = 0; }, tc => { TB(tc, 2).untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffUntilPlayerTurnStart0to1", G69, "ambush", tc => { TB(tc, 0).untilPlayerTurnStart = 1; }, tc => { TB(tc, 0).untilPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffUntilEnemyTurnStart0to1", G69, "ambush", tc => { TB(tc, 1).untilEnemyTurnStart = 1; }, tc => { TB(tc, 1).untilEnemyTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffUntilFollowing0to1", G69, "ambush", tc => { TB(tc, 2).untilFollowingPlayerTurnStart = 1; }, tc => { TB(tc, 2).untilFollowingPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffUntilNextAttack0to1", G69, "ambush", tc => { TB(tc, 0).untilNextAttack = 1; }, tc => { TB(tc, 0).untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffMeleeChange0to1", G69, "ambush", tc => { TB(tc, 0).meleeAttackChange = 1; }, tc => { TB(tc, 0).meleeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffRangeChange0to1", G69, "ambush", tc => { TB(tc, 1).rangeAttackChange = 1; }, tc => { TB(tc, 1).rangeAttackChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffArmourChange0to1", G69, "ambush", tc => { TB(tc, 2).armourChange = 1; }, tc => { TB(tc, 2).armourChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffHealthChange0to1", G69, "ambush", tc => { TB(tc, 0).healthChange = 1; }, tc => { TB(tc, 0).healthChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffExtrinsic0to1", G69, "ambush", tc => { TB(tc, 1).extrinsic = 1; }, tc => { TB(tc, 1).extrinsic = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffExtrinsicVariable0to1", G69, "ambush", tc => { TB(tc, 2).extrinsicVariable = 1; }, tc => { TB(tc, 2).extrinsicVariable = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffPermanentBuff0to1", G69, "ambush", tc => { TB(tc, 0).permanentBuff = 1; }, tc => { TB(tc, 0).permanentBuff = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffDoNotStack0to1", G69, "ambush", tc => { TB(tc, 1).doNotStack = 1; }, tc => { TB(tc, 1).doNotStack = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row2BuffNewRace0to1", G69, "ambush", tc => { TB(tc, 2).newRace = 1; }, tc => { TB(tc, 2).newRace = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffTriggerEnchantAnim0to1", G69, "ambush", tc => { TB(tc, 0).triggerEnchantAnim = 1; }, tc => { TB(tc, 0).triggerEnchantAnim = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffCostChange0to1", G69, "ambush", tc => { TB(tc, 0).costChange = 1; }, tc => { TB(tc, 0).costChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row0BuffCostValueOptions0to1", G69, "ambush", tc => { TB(tc, 0).costValueOptions = 1; }, tc => { TB(tc, 0).costValueOptions = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_row1BuffRandomValueChange0to1", G69, "ambush", tc => { TB(tc, 1).randomValueChange = 1; }, tc => { TB(tc, 1).randomValueChange = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_abilityTrigger670to130", G69, "ambush", tc => { tc.abilities[0].trigger = 130; }, tc => { tc.abilities[0].trigger = 670; });
        TruthDriftCase(R, pool, s++, "GSC69_abilityContext0to40", G69, "ambush", tc => { tc.abilities[0].abilityContext = 40; }, tc => { tc.abilities[0].abilityContext = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_abilityTriggerValue0to1", G69, "ambush", tc => { tc.abilities[0].triggerValue = 1; }, tc => { tc.abilities[0].triggerValue = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_abilityPriority0to1", G69, "ambush", tc => { tc.abilities[0].priority = 1; }, tc => { tc.abilities[0].priority = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_abilityRandomChoice0to1", G69, "ambush", tc => { tc.abilities[0].randomAbilityChoice = 1; }, tc => { tc.abilities[0].randomAbilityChoice = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_targeted0to1", G69, "ambush", tc => { tc.targeted = 1; }, tc => { tc.targeted = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_hasActiveAbility0to1", G69, "ambush", tc => { tc.hasActiveAbility = 1; }, tc => { tc.hasActiveAbility = 0; });
        TruthDriftCase(R, pool, s++, "GSC69_hasAlternativeAbility0to1", G69, "ambush", tc => { tc.hasAlternativeAbility = 1; }, tc => { tc.hasAlternativeAbility = 0; });
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_SOR27", delegate { PosSor27(R, pool); });
            R.Section("POS_GSC69", delegate { PosGsc69(R, pool); });
            R.Section("EDGE", delegate
            {
                EdgeSor27Repeat(R, pool);
                EdgeSor27NoTriggerAndRejects(R, pool);
                EdgeSor27TargetsAndSynapse(R, pool);
                EdgeGsc69DeadRemnant(R, pool);
                EdgeGsc69StackAndPreexisting(R, pool);
                EdgeGsc69TriggersAndSynapse(R, pool);
            });
            R.Section("NEG_DIRECT", delegate { NegEntrances(R, pool); });
            R.Section("NEG_RUNTIME_DRIFT", delegate { NegRuntimeDrift(R, pool); });
            R.Section("NEG_TRUTH_DRIFT", delegate { NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
