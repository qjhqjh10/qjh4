// B524_AtomRowComposerLineC_PaidFrames_Assert.cs — 会话506 · 线 C「付费触发帧」Editor 断言（TAG [B524AROWC]）
//
// 被测（Core/StructuredAbility_AtomComposer_LineC_PaidRows.cs / _LineC_PaidFrames.cs / V24_LineC.cs 槽 / 内核最小帧过滤 / EffectResolver+GatedTrait 接线）：
//   · trigger605 UseFaith（信仰=门槛、够则生效、一分不扣）与 trigger600 UseSpiritStone（先判余额≥1且≥triggerValue → 唯一原语 ResolveOne(payOnly:true) 扣 triggerValue → 再逐行结算）——单位卡通用帧，不认卡号。
//   · 首波整卡 6 卡 9 行（全部 visible）：SOR7 Crusader / SOR19 Seraphim / SOR9 Preacher（旧 Talent 不动）/ ASH12 Swooping Hawk / ASH24 Vengeful Wraithblade / ASH34 Avatar of Khaine（旧 Talent 不动）。
//   · 同形付费切片 4 卡 7 行（整卡另有未开工 ability ⇒ 只作行为正例、不计整卡落账）：SOR23 Canoness（ab0 tv2/ab1 tv4 双 605 分层）/ SOR67 Sacred Rose Sister（ab1 tv2/ab2 tv4）/ SOR71 Adelaide the Serene（flank+shield，bt3 内 healthChange 残键不施加）/ SOR38 Paragon Warsuit（vanguard，休眠 damage4 不施加）。
//   · truth 实读（cards_truth.json，2027-01-01 本 worktree）：SOR7 triggerValue=3（不是 6）· SOR19=3（不是 4）· SOR9=5（不是 2）· ASH12=1 · ASH24=2 · ASH34=2（不是 1）；cards_engine 卡面 3☀/3☀/5☀、1/2/2 [Spirit Stone] 同值。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard → 部署链 ResolveSpiritAbility/ResolveFaithAbility → 队列 → Deferred → 线 C 新帧（非 ForTest 直调）；
//       强制免付 = RuleCore.ResolveSpiritAbilityForced（真实入口）；负例 = 直调与真实入口同一执行体 RuleCore.LineCPaidTryExecuteForTest + 纯 truth 叶子突变（finally 还原）；
//       EDGE/投影响 = 运行期 CardDef.TriggerAbilityIndices 字段突变（finally 还原）。仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;
using LineCPaidSnapshot = RuleEngine.RuleCore.LineCPaidSnapshot;
using LineCPaidAbilitySnapshot = RuleEngine.RuleCore.LineCPaidAbilitySnapshot;

public static class B524_AtomRowComposerLineC_PaidFrames_Assert
{
    const string Tag = "B524AROWC";
    const string KStats = "LineC.BuffSelfStats";
    const string KTrait = "LineC.BuffSelfTrait";
    const string F605 = "trigger605_faith";
    const string F600 = "trigger600_spiritstone";

    static readonly string[] WholeIds = { "SOR7", "SOR19", "SOR9", "ASH12", "ASH24", "ASH34" };
    static readonly string[] SliceIds = { "SOR23", "SOR67", "SOR71", "SOR38" };
    static readonly string[] OldSpirit600Ids = { "ASH33", "ASH35", "ASH65", "ASH67", "ASH77", "ASH83", "ASH8", "ASH14", "ASH20", "ASH32" };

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

    /// <summary>真实 NewBattle 夹具（同 B479 GSB）：测试督军 + 清空起手/牌库/弃牌 + 能量 30 + 各 24 张白板防疲劳 + Faith/SpiritStones 归零。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B524_HERO0") }, new List<CardDef> { Hero("B524_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Hand.Clear(); ps.Deck.Clear(); ps.Discard.Clear(); ps.Energy = 30; ps.MaxEnergy = 30; ps.Faith = 0; ps.SpiritStones = 0;
        }
        var blank = new CardDef("B524_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        return ctx;
    }

    /// <summary>已在场单位（不触发部署/605）：仅用于强制免付档与负例直接调同一执行体。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u;
        return u;
    }

    /// <summary>真手牌自然打出：手牌 → PlayCard（扣能量/落场/部署链入队）→ PumpActionQueues（Deferred 真触发入口）。</summary>
    static int PlayFromHand(BattleContext ctx, int p, CardDef card, int slot, out int landed, out UnitState unit)
    {
        landed = -1; unit = null;
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[p];
        ps.Hand.Add(ctx.NewInstance(card)); int hi = ps.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, p, hi, slot, out landed);
        RuleCore.PumpActionQueues(ctx);
        unit = landed >= 0 && landed < BoardSpec.Size ? ps.Board[landed] : null;
        return code;
    }

    static void RoundTrip(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static void ResetAll()
    {
        RuleCore.ResetLineCPaidForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredGatedTraitR2ForTest();
        RuleCore.ResetStructuredGatedStatBuffForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
    }

    // ── 线 C 独立计数读数 ────────────────────────────────────────────────────────────────────────────────
    sealed class Lc
    {
        public int Attempts, Runs, Passed, Rejected, Unsupported, Rows, Steps, Hits, Drift, PaidSpirit, Waived, FaithChecked, FaithRejected;
        public static Lc Now()
        {
            return new Lc
            {
                Attempts = RuleCore.LineCPaidAttemptsForTest, Runs = RuleCore.LineCPaidRunsForTest, Passed = RuleCore.LineCPaidAbilitiesPassedForTest, Rejected = RuleCore.LineCPaidAbilitiesRejectedForTest,
                Unsupported = RuleCore.LineCPaidAbilitiesUnsupportedForTest, Rows = RuleCore.LineCPaidRowsForTest, Steps = RuleCore.LineCPaidStepsForTest, Hits = RuleCore.LineCPaidHitsForTest,
                Drift = RuleCore.LineCPaidDriftForTest, PaidSpirit = RuleCore.LineCPaidPaidSpiritForTest, Waived = RuleCore.LineCPaidWaivedForTest,
                FaithChecked = RuleCore.LineCPaidFaithCheckedForTest, FaithRejected = RuleCore.LineCPaidFaithRejectedForTest,
            };
        }
        public string Text()
        {
            return "attempts=" + Attempts + " runs=" + Runs + " passed=" + Passed + " rejected=" + Rejected + " unsupported=" + Unsupported + " rows=" + Rows + " steps=" + Steps + " hits=" + Hits
                + " drift=" + Drift + " paidSpirit=" + PaidSpirit + " waived=" + Waived + " faithChecked=" + FaithChecked + " faithRejected=" + FaithRejected;
        }
    }
    /// <summary>一次认领执行后线 C 13 计数的精确期望（Attempts=1，Unsupported/Drift=0）。</summary>
    static bool LcEq(Lc c, int runs, int passed, int rejected, int rows, int steps, int hits, int paidSpirit, int waived, int faithChecked, int faithRejected)
    {
        return c.Attempts == 1 && c.Runs == runs && c.Passed == passed && c.Rejected == rejected && c.Unsupported == 0 && c.Rows == rows && c.Steps == steps && c.Hits == hits
            && c.Drift == 0 && c.PaidSpirit == paidSpirit && c.Waived == waived && c.FaithChecked == faithChecked && c.FaithRejected == faithRejected;
    }
    static bool LcAllZero(Lc c)
    {
        return c.Attempts == 0 && c.Runs == 0 && c.Passed == 0 && c.Rejected == 0 && c.Unsupported == 0 && c.Rows == 0 && c.Steps == 0 && c.Hits == 0 && c.Drift == 0
            && c.PaidSpirit == 0 && c.Waived == 0 && c.FaithChecked == 0 && c.FaithRejected == 0;
    }

    // ── 旧计数（内置 v23 九计数 + 旧结构化 owner；线 C 一律不得污染）───────────────────────────────────────
    sealed class OldKit
    {
        public int V23Runs, V23Steps, V23Hits, V23Declined, V23Drift, V23Heals, V23HealActual, V23StatHits, V23TraitHits;
        public int R2Exec, R2Rej, R2Unsup, R2Applied, GsbExec, GsbRej, GsbUnsup, GsbApplied, W2Trait, Scb, Timed, Cost;
        public static OldKit Now()
        {
            return new OldKit
            {
                V23Runs = RuleCore.StructuredAtomRowComposerRunsForTest, V23Steps = RuleCore.StructuredAtomRowComposerStepsForTest, V23Hits = RuleCore.StructuredAtomRowComposerHitsForTest,
                V23Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, V23Drift = RuleCore.StructuredAtomRowComposerDriftForTest, V23Heals = RuleCore.StructuredAtomRowComposerHealsForTest,
                V23HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, V23StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, V23TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
                R2Exec = RuleCore.StructuredGatedTraitR2ExecutionsForTest, R2Rej = RuleCore.StructuredGatedTraitR2RejectedForTest, R2Unsup = RuleCore.StructuredGatedTraitR2UnsupportedForTest,
                R2Applied = RuleCore.StructuredGatedTraitR2AppliedTargetsForTest, GsbExec = RuleCore.StructuredGatedStatBuffExecutionsForTest, GsbRej = RuleCore.StructuredGatedStatBuffRejectedForTest,
                GsbUnsup = RuleCore.StructuredGatedStatBuffUnsupportedForTest, GsbApplied = RuleCore.StructuredGatedStatBuffAppliedTargetsForTest, W2Trait = RuleCore.StructuredTraitBuffExecutionsForTest,
                Scb = RuleCore.StructuredStatCostBuffExecutionsForTest, Timed = RuleCore.StructuredTimedStatBuffExecutionsForTest, Cost = RuleCore.StructuredCostBuffExecutionsForTest,
            };
        }
        public bool Same(OldKit o)
        {
            return V23Runs == o.V23Runs && V23Steps == o.V23Steps && V23Hits == o.V23Hits && V23Declined == o.V23Declined && V23Drift == o.V23Drift && V23Heals == o.V23Heals && V23HealActual == o.V23HealActual
                && V23StatHits == o.V23StatHits && V23TraitHits == o.V23TraitHits && R2Exec == o.R2Exec && R2Rej == o.R2Rej && R2Unsup == o.R2Unsup && R2Applied == o.R2Applied
                && GsbExec == o.GsbExec && GsbRej == o.GsbRej && GsbUnsup == o.GsbUnsup && GsbApplied == o.GsbApplied && W2Trait == o.W2Trait && Scb == o.Scb && Timed == o.Timed && Cost == o.Cost;
        }
        public string Diff(OldKit o)
        {
            return "v23[runs" + (V23Runs - o.V23Runs) + " steps" + (V23Steps - o.V23Steps) + " hits" + (V23Hits - o.V23Hits) + " declined" + (V23Declined - o.V23Declined) + " drift" + (V23Drift - o.V23Drift)
                + " heals" + (V23Heals - o.V23Heals) + " healActual" + (V23HealActual - o.V23HealActual) + " stat" + (V23StatHits - o.V23StatHits) + " trait" + (V23TraitHits - o.V23TraitHits) + "]"
                + " r2[" + R2Exec + "/" + R2Rej + "/" + R2Unsup + "/" + R2Applied + "] gsb[" + GsbExec + "/" + GsbRej + "/" + GsbUnsup + "/" + GsbApplied + "] w2trait=" + W2Trait + " scb=" + Scb + " timed=" + Timed + " cost=" + Cost;
        }
    }

    // ── 单位状态读数 ────────────────────────────────────────────────────────────────────────────────────
    sealed class USnap
    {
        public int Atk, Rng, Arm, Hp, Max, Temp, Traits, KwCount;
        public static USnap Of(UnitState u)
        {
            if (u == null) return new USnap { Atk = -999, Rng = -999, Arm = -999, Hp = -999, Max = -999, Temp = -999, Traits = -999, KwCount = -999 };
            return new USnap { Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Temp = u.TempBuffs == null ? -1 : u.TempBuffs.Count, Traits = u.TraitEffects == null ? -1 : u.TraitEffects.Count, KwCount = u.Keywords == null ? -1 : u.Keywords.Count };
        }
        public bool Same(USnap o) { return Atk == o.Atk && Rng == o.Rng && Arm == o.Arm && Hp == o.Hp && Max == o.Max && Temp == o.Temp && Traits == o.Traits && KwCount == o.KwCount; }
        public string Text() { return "atk=" + Atk + " rng=" + Rng + " arm=" + Arm + " hp=" + Hp + "/" + Max + " temp=" + Temp + " traitRecs=" + Traits + " kwCount=" + KwCount; }
    }
    static int TempN(UnitState u) { return u == null || u.TempBuffs == null ? -1 : u.TempBuffs.Count; }
    static int TraitRecN(UnitState u) { return u == null || u.TraitEffects == null ? -1 : u.TraitEffects.Count; }
    /// <summary>动态特性记录：永久（TimingBits=0）· addTrait(3) · 非 extrinsic · TbApplyTrait 写的 StructuredW2 标记 · 非 Permanent 旗标。</summary>
    static bool HasPermRec(UnitState u, string key)
    {
        if (u == null || u.TraitEffects == null) return false;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.TimingBits == 0 && r.BuffType == UnitState.BuffTypeAddTrait && !r.Extrinsic && r.StructuredW2 && !r.Permanent) return true;
        }
        return false;
    }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append("@").Append(r.TimingBits).Append(r.StructuredW2 ? "W" : "").Append(r.Extrinsic ? "X" : "").Append(r.Permanent ? "P" : "").Append(';'); }
        return "temp=" + TempN(u) + " recs[" + sb + "]";
    }
    static int BoardNonEmpty(BattleContext ctx, int p) { int n = 0; for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[p].Board[s] != null) n++; return n; }

    // ── 日志 / 表现事件 ─────────────────────────────────────────────────────────────────────────────────
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0; if (ctx == null || ctx.Events == null) return 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static List<BattleEvent> TriggerSignals(BattleContext ctx, string kw)
    {
        var list = new List<BattleEvent>();
        if (ctx == null || ctx.Signals == null) return list;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && e.Keyword != null && (e.Keyword == kw || e.Keyword.StartsWith(kw + "#", StringComparison.Ordinal))) list.Add(e);
        }
        return list;
    }
    static string EvText(List<BattleEvent> evs)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < evs.Count; i++) { var e = evs[i]; sb.Append("[").Append(e.Keyword).Append(" idx=").Append(e.AbilityIndex).Append(" tp=").Append(e.TargetPlayer).Append(" ts=").Append(e.TargetSlot).Append(" tc=").Append(e.TargetCardId).Append("]"); }
        return sb.ToString();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 1 · DATA：全池认领面 / 快照 / 旧 owner 让路 / 战术全 NotMine
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SnapEq(OwnerAssertReporter R, LineCPaidSnapshot s, string name, string frame, string resource, int kind, bool pay, int abilityCount, int rowCount)
    {
        bool ok = s != null && s.FrameKey == frame && s.Resource == resource && s.TriggerKind == kind && s.RequiresPayment == pay && s.AbilityCount == abilityCount && s.RowCount == rowCount
            && s.Abilities != null && s.Abilities.Length == abilityCount && s.RowAbilityIndex != null && s.RowAbilityIndex.Length == rowCount;
        R.Ok(ok, name + ".snapshot.header", s == null ? "null" : "frame=" + s.FrameKey + " res=" + s.Resource + " kind=" + s.TriggerKind + " pay=" + s.RequiresPayment + " abilities=" + s.AbilityCount + " rows=" + s.RowCount);
    }
    static void SnapAbility(OwnerAssertReporter R, LineCPaidSnapshot s, int k, string name, int ai, int tv, int logicCount)
    {
        var a = s != null && s.Abilities != null && k >= 0 && k < s.Abilities.Length ? s.Abilities[k] : null;
        R.Ok(a != null && a.AbilityIndex == ai && a.TriggerValue == tv && a.LogicCount == logicCount, name + ".ability[" + k + "]", a == null ? "null" : "ab=" + a.AbilityIndex + " tv=" + a.TriggerValue + " logic=" + a.LogicCount);
    }
    static void SnapRow(OwnerReportRow rr, LineCPaidAbilitySnapshot a, int r, string name, int ai, int li, int ca, int ta, int bt, string kind, int expiry, int traitNum, int traitVal, string traitKey)
    {
        bool ok = a != null && a.RowAbilityIndex != null && r < a.RowAbilityIndex.Length && a.RowAbilityIndex[r] == ai && a.RowLogicIndex[r] == li && a.RowCa[r] == ca && a.RowTa[r] == ta
            && a.RowBuffType[r] == bt && a.RowKind[r] == kind && a.RowExpiry[r] == expiry && a.RowTargetShape[r] == "ta20_ca40_self"
            && a.RowTraitNumber[r] == traitNum && a.RowTraitValue[r] == traitVal && a.RowTraitKey[r] == traitKey;
        rr.R.Ok(ok, name + ".row[" + r + "]", a == null ? "null" : "(" + a.RowAbilityIndex[r] + "," + a.RowLogicIndex[r] + ") ca" + a.RowCa[r] + " " + a.RowKind[r] + " ta" + a.RowTa[r] + " bt" + a.RowBuffType[r] + " exp" + a.RowExpiry[r] + " trait" + a.RowTraitNumber[r] + "=" + a.RowTraitValue[r] + " key=" + (a.RowTraitKey[r] ?? "null") + " shape=" + a.RowTargetShape[r]);
    }
    sealed class OwnerReportRow { public OwnerAssertReporter R; }

    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        // ① 全池扫描：线 C 付费帧自然认领集合 = 整卡 6 + 同形切片 4 + 🆕 会话507 第二档付费固定伤害 2（SOR12/SOR36；按 truth 封闭形状通用解码得出；无卡号白名单）
        var claimed = new List<string>();
        var detail = new StringBuilder();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.LineCPaidFrameOwnsForTest(c)) continue;
            claimed.Add(c.Id);
            var s = RuleCore.LineCPaidFrameSnapshotForTest(c);
            detail.Append(c.Id).Append('[').Append(s == null ? "null" : s.FrameKey + "/" + s.Resource + "/ab" + s.AbilityCount + "/rows" + s.RowCount).Append("] ");
        }
        claimed.Sort(StringComparer.Ordinal);
        // 🆕 会话507 最小期望适配：线 C 付费帧第二档新增认领 SOR12 + SOR36（PaidDamage 固定 2 卡 2 ability 2 行）⇒ 精确集合 10→12 卡；本断言条数/强度不变，新增行为正例见 B527。
        var expect = new List<string>(); expect.AddRange(WholeIds); expect.AddRange(SliceIds); expect.Add("SOR12"); expect.Add("SOR36"); expect.Sort(StringComparer.Ordinal);
        R.Ok(claimed.Count == 12 && string.Join(",", claimed.ToArray()) == string.Join(",", expect.ToArray()), "data.pool.lineCClaimSet.exact.whole6+slices4+paidDamage2", "n=" + claimed.Count + " ids=" + string.Join(",", claimed.ToArray()) + " detail=" + detail);
        R.Ok(LcAllZero(Lc.Now()) && OldKit.Now().Same(OldKit.Now()), "data.poolScan.pureGate.noCounters", "lc=" + Lc.Now().Text());
        foreach (var id in WholeIds) { var c = Get(pool, id); var s = RuleCore.LineCPaidFrameSnapshotForTest(c); R.Ok(c != null && RuleCore.LineCPaidFrameOwnsForTest(c) && s != null, "data.wholeOwned." + id, c == null ? "missing" : "snap=" + (s == null ? "null" : s.CardId + "/" + s.FrameKey)); }
        foreach (var id in SliceIds) { var c = Get(pool, id); var s = RuleCore.LineCPaidFrameSnapshotForTest(c); R.Ok(c != null && RuleCore.LineCPaidFrameOwnsForTest(c) && s != null, "data.sliceClaimedAsPaidSliceOnly." + id, c == null ? "missing" : "snap=" + (s == null ? "null" : s.CardId + "/" + s.FrameKey)); }

        // ② 旧 R2/GSB 已实现 10 张 600：仍归旧 owner（线 C gate=false、快照空）
        var oldFromTables = new List<string>();
        var r2snaps = RuleCore.StructuredGatedTraitR2SnapshotsForTest();
        for (int i = 0; i < r2snaps.Length; i++) if (r2snaps[i] != null && r2snaps[i].Channel == "spirit") oldFromTables.Add(r2snaps[i].CardId);
        oldFromTables.AddRange(RuleCore.StructuredGatedStatBuffIdsForTest());
        oldFromTables.Sort(StringComparer.Ordinal);
        var oldExpect = new List<string>(OldSpirit600Ids); oldExpect.Sort(StringComparer.Ordinal);
        R.Ok(oldFromTables.Count == 10 && string.Join(",", oldFromTables.ToArray()) == string.Join(",", oldExpect.ToArray()), "data.oldOwners.tables.tenSpirit600", "r2spirit+gsb=" + string.Join(",", oldFromTables.ToArray()));
        foreach (var id in OldSpirit600Ids)
        {
            var c = Get(pool, id);
            R.Ok(c != null && !RuleCore.LineCPaidFrameOwnsForTest(c) && RuleCore.LineCPaidFrameSnapshotForTest(c) == null, "data.oldOwnerPreempts." + id + ".lineCNotOwns.snapshotNull", c == null ? "missing" : "owns=" + RuleCore.LineCPaidFrameOwnsForTest(c));
        }

        // ③ 战术（cardType20，含 defence）里所有带 trigger600/605 的卡：全 NotMine（C1-b 不做战术付费行）
        int tacPaid = 0; var tacOwned = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.cardType != 20 || tc.abilities == null) continue;
            bool paid = false; for (int a = 0; a < tc.abilities.Length; a++) { var ab = tc.abilities[a]; if (ab != null && (ab.trigger == 600 || ab.trigger == 605)) { paid = true; break; } }
            if (!paid) continue;
            tacPaid++;
            if (RuleCore.LineCPaidFrameOwnsForTest(c)) tacOwned.Add(c.Id);
        }
        R.Ok(tacPaid == 27 && tacOwned.Count == 0, "data.tactics.allPaidTacticsNotMine", "paidTacticsWith600or605=" + tacPaid + " owned=" + tacOwned.Count + " [" + string.Join(",", tacOwned.ToArray()) + "]");

        // ④ 快照逐格（整卡 6）
        var s7 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR7"));
        SnapEq(R, s7, "data.snap.SOR7", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s7, 0, "data.snap.SOR7", 0, 3, 1);
        var rr = new OwnerReportRow { R = R };
        SnapRow(rr, s7 != null && s7.Abilities.Length > 0 ? s7.Abilities[0] : null, 0, "data.snap.SOR7", 0, 0, 40, 20, 1, KStats, 0, 0, 0, null);

        var s19 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR19"));
        SnapEq(R, s19, "data.snap.SOR19", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s19, 0, "data.snap.SOR19", 0, 3, 1);
        SnapRow(rr, s19 != null && s19.Abilities.Length > 0 ? s19.Abilities[0] : null, 0, "data.snap.SOR19", 0, 0, 40, 20, 1, KStats, 0, 0, 0, null);

        var s9 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR9"));
        SnapEq(R, s9, "data.snap.SOR9", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s9, 0, "data.snap.SOR9", 1, 5, 1);
        SnapRow(rr, s9 != null && s9.Abilities.Length > 0 ? s9.Abilities[0] : null, 0, "data.snap.SOR9", 1, 0, 40, 20, 3, KTrait, 0, 80, 0, "shield");

        var s12 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "ASH12"));
        SnapEq(R, s12, "data.snap.ASH12", F600, "spirit", 600, true, 1, 2);
        SnapAbility(R, s12, 0, "data.snap.ASH12", 0, 1, 2);
        SnapRow(rr, s12 != null && s12.Abilities.Length > 0 ? s12.Abilities[0] : null, 0, "data.snap.ASH12", 0, 0, 40, 20, 1, KStats, 0, 0, 0, null);
        SnapRow(rr, s12 != null && s12.Abilities.Length > 0 ? s12.Abilities[0] : null, 1, "data.snap.ASH12", 0, 1, 40, 20, 3, KTrait, 0, 460, 0, "flank");

        var s24 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "ASH24"));
        SnapEq(R, s24, "data.snap.ASH24", F600, "spirit", 600, true, 1, 2);
        SnapAbility(R, s24, 0, "data.snap.ASH24", 0, 2, 2);
        SnapRow(rr, s24 != null && s24.Abilities.Length > 0 ? s24.Abilities[0] : null, 0, "data.snap.ASH24", 0, 0, 40, 20, 1, KStats, 0, 0, 0, null);
        SnapRow(rr, s24 != null && s24.Abilities.Length > 0 ? s24.Abilities[0] : null, 1, "data.snap.ASH24", 0, 1, 40, 20, 3, KTrait, 0, 460, 0, "flank");

        var s34 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "ASH34"));
        SnapEq(R, s34, "data.snap.ASH34", F600, "spirit", 600, true, 1, 2);
        SnapAbility(R, s34, 0, "data.snap.ASH34", 1, 2, 2);
        SnapRow(rr, s34 != null && s34.Abilities.Length > 0 ? s34.Abilities[0] : null, 0, "data.snap.ASH34", 1, 0, 40, 20, 3, KTrait, 0, 350, 6, "blast");
        SnapRow(rr, s34 != null && s34.Abilities.Length > 0 ? s34.Abilities[0] : null, 1, "data.snap.ASH34", 1, 1, 40, 20, 3, KTrait, 0, 985, 0, "camouflage");

        // ⑤ 快照逐格（同形切片 4；多 ability / 多行 / 休眠残键让路）
        var s23 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR23"));
        SnapEq(R, s23, "data.sliceSnap.SOR23", F605, "faith", 605, false, 2, 2);
        SnapAbility(R, s23, 0, "data.sliceSnap.SOR23", 0, 2, 1);
        SnapAbility(R, s23, 1, "data.sliceSnap.SOR23", 1, 4, 1);
        SnapRow(rr, s23 != null && s23.Abilities.Length > 0 ? s23.Abilities[0] : null, 0, "data.sliceSnap.SOR23", 0, 0, 40, 20, 1, KStats, 0, 0, 0, null);
        SnapRow(rr, s23 != null && s23.Abilities.Length > 1 ? s23.Abilities[1] : null, 0, "data.sliceSnap.SOR23", 1, 0, 40, 20, 1, KStats, 0, 0, 0, null);

        var s67 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR67"));
        SnapEq(R, s67, "data.sliceSnap.SOR67", F605, "faith", 605, false, 2, 2);
        SnapAbility(R, s67, 0, "data.sliceSnap.SOR67", 1, 2, 1);
        SnapAbility(R, s67, 1, "data.sliceSnap.SOR67", 2, 4, 1);
        SnapRow(rr, s67 != null && s67.Abilities.Length > 0 ? s67.Abilities[0] : null, 0, "data.sliceSnap.SOR67", 1, 0, 40, 20, 1, KStats, 0, 0, 0, null);
        SnapRow(rr, s67 != null && s67.Abilities.Length > 1 ? s67.Abilities[1] : null, 0, "data.sliceSnap.SOR67", 2, 0, 40, 20, 1, KStats, 0, 0, 0, null);

        var s71 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR71"));
        SnapEq(R, s71, "data.sliceSnap.SOR71", F605, "faith", 605, false, 1, 2);
        SnapAbility(R, s71, 0, "data.sliceSnap.SOR71", 1, 6, 2);
        SnapRow(rr, s71 != null && s71.Abilities.Length > 0 ? s71.Abilities[0] : null, 0, "data.sliceSnap.SOR71", 1, 0, 40, 20, 3, KTrait, 0, 460, 0, "flank");
        SnapRow(rr, s71 != null && s71.Abilities.Length > 0 ? s71.Abilities[0] : null, 1, "data.sliceSnap.SOR71", 1, 1, 40, 20, 3, KTrait, 0, 80, 0, "shield");

        var s38 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR38"));
        SnapEq(R, s38, "data.sliceSnap.SOR38", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s38, 0, "data.sliceSnap.SOR38", 1, 6, 1);
        SnapRow(rr, s38 != null && s38.Abilities.Length > 0 ? s38.Abilities[0] : null, 0, "data.sliceSnap.SOR38", 1, 0, 40, 20, 3, KTrait, 0, 980, 0, "vanguard");

        R.Ok(LcAllZero(Lc.Now()), "data.snapshots.pureRead.noCounters", "lc=" + Lc.Now().Text());
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 2 · POS：真手牌自然出牌六卡（新帧 Runs=1 / 旧计数零增量 / 资源精确 / 永久到期正确）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionPositive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── SOR7 Crusader · 605 · tv=3 · ca40 bt1 melee+1 armour+2 永久 ────────────────────────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR7");
            var ctx = NewCtx(pool, 524101); var ps = ctx.Players[0]; ps.Faith = 3; ps.SpiritStones = 7;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR7", "pos.SOR7.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 4 && u.RangedAttack == 0 && u.Armor == 2 && u.Health == 3 && u.MaxHealth == 3 && TempN(u) == 0 && TraitRecN(u) == 0, "pos.SOR7.stats.melee3to4.armour0to2.permanent.noTemp.noTraitRec", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(ps.Faith == 3 && ps.SpiritStones == 7 && ps.Energy == 28, "pos.SOR7.resources.faithThresholdNotDeducted3to3.stonesUntouched7.energy30to28(cost2)", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), "pos.SOR7.counters.runs1.passed1.rows1.steps1.hits1.faithChecked1.paidSpirit0", c.Text());
            R.Ok(o0.Same(o1), "pos.SOR7.oldCounters.v23Nine/R2/GSB/W2/Scb/Timed/Cost.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "原子引擎[PaidFrame605]·SOR7·ab0·lg0") >= 2 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].Keyword == "UseFaith" && evs[0].TargetPlayer == -1, "pos.SOR7.logPrefixAndUseFaithEvent.once.singleGroupOldShape", "logs=" + CountLog(ctx, 0, "付费触发帧结算完成") + " evs=" + EvText(evs));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.Attack == 4 && u.Armor == 2 && TempN(u) == 0, "pos.SOR7.permanent.persistsAfterFullRoundTrip", b0.Text() + " -> " + b1.Text());
        }

        // ── SOR19 Seraphim · 605 · tv=3 · ca40 bt1 ranged+1 health+1 永久（正生命同加当前生命）──────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR19");
            var ctx = NewCtx(pool, 524102); var ps = ctx.Players[0]; ps.Faith = 3; ps.SpiritStones = 7;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR19", "pos.SOR19.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 2 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempN(u) == 0 && TraitRecN(u) == 0, "pos.SOR19.stats.ranged4to5.health4to5.max4to5.permanent.noTemp.noTraitRec", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(ps.Faith == 3 && ps.SpiritStones == 7 && ps.Energy == 26, "pos.SOR19.resources.faithThresholdNotDeducted3to3.stonesUntouched7.energy30to26(cost4)", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), "pos.SOR19.counters.runs1.passed1.rows1.steps1.hits1.faithChecked1.paidSpirit0", c.Text());
            R.Ok(o0.Same(o1), "pos.SOR19.oldCounters.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].Keyword == "UseFaith" && evs[0].TargetPlayer == -1, "pos.SOR19.logAndUseFaithEvent.once.singleGroupOldShape", "evs=" + EvText(evs));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.RangedAttack == 5 && u.Health == 5 && u.MaxHealth == 5 && TempN(u) == 0, "pos.SOR19.permanent.persistsAfterFullRoundTrip", b0.Text() + " -> " + b1.Text());
        }

        // ── SOR9 Preacher · 605 · tv=5 · ab1 ca40 bt3 trait80 shield 永久；同行休眠 summon 不召唤；ab0 Talent 归旧 owner ──
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR9");
            var ctx = NewCtx(pool, 524103); var ps = ctx.Players[0]; ps.Faith = 5; ps.SpiritStones = 7;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR9", "pos.SOR9.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 3 && u.MaxHealth == 3 && TempN(u) == 0 && TraitRecN(u) == 1 && u.KwValue("shield") == 1 && HasPermRec(u, "shield"), "pos.SOR9.stats.shield80.permanent.singleRec.noTemp.otherStatsUntouched", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(BoardNonEmpty(ctx, 0) == 2 && ps.Board[5] == u, "pos.SOR9.dormantSummon.notExecuted.noExtraUnitsOnBoard(board=hero+preacherOnly)", "boardNonEmpty=" + BoardNonEmpty(ctx, 0));
            R.Ok(ps.Faith == 5 && ps.SpiritStones == 7 && ps.Energy == 28, "pos.SOR9.resources.faithThresholdNotDeducted5to5.stonesUntouched7.energy30to28(cost2)", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), "pos.SOR9.counters.runs1.passed1.rows1.steps1.hits1.faithChecked1.paidSpirit0", c.Text());
            R.Ok(o0.Same(o1), "pos.SOR9.oldCounters.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "原子引擎[PaidFrame605]·SOR9·ab1·lg0") >= 2 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].Keyword == "UseFaith" && evs[0].TargetPlayer == -1, "pos.SOR9.logAndUseFaithEvent.once.abilityIndex1StillSingleGroupEmitterShape", "evs=" + EvText(evs));
            R.Ok(CountLog(ctx, 0, "原子引擎[PaidFrame605]·SOR9·ab0") == 0, "pos.SOR9.talentAbilityAb0.notTouchedByPaidFrame", "ab0Logs=" + CountLog(ctx, 0, "原子引擎[PaidFrame605]·SOR9·ab0"));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.KwValue("shield") == 1 && TraitRecN(u) == 1 && BoardNonEmpty(ctx, 0) == 2, "pos.SOR9.permanentShield.persistsAfterFullRoundTrip.noSummonLater", b0.Text() + " -> " + b1.Text());
        }

        // ── ASH12 Swooping Hawk · 600 · tv=1 · 同 ability 两 logic：bt1 ranged+1 永久 → bt3 flank460 永久 ─────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "ASH12");
            var ctx = NewCtx(pool, 524104); var ps = ctx.Players[0]; ps.Faith = 7; ps.SpiritStones = 3;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "ASH12", "pos.ASH12.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && TempN(u) == 0 && TraitRecN(u) == 1 && u.KwValue("flank") == 1 && HasPermRec(u, "flank") && u.KwValue("flying") == 1, "pos.ASH12.stats.ranged3to4.flank460.permanent.singleRec.noTemp.flyingStaticKept", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(ps.SpiritStones == 2 && ps.Faith == 7 && ps.Energy == 27, "pos.ASH12.resources.spirit3to2(exact-1).faithUntouched7.energy30to27(cost3)", "stones=" + ps.SpiritStones + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 2, 2, 2, 1, 0, 0, 0), "pos.ASH12.counters.runs1.passed1.rows2.steps2.hits2.paidSpirit1", c.Text());
            R.Ok(o0.Same(o1), "pos.ASH12.oldCounters.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseSpiritStone");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH12·ab0·lg0") >= 2 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH12·ab0·lg1") >= 2 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].TargetPlayer == -1, "pos.ASH12.logBothLogicOrderedAndUseSpiritStoneEvent.once", "evs=" + EvText(evs));
            // 顺序：logic0 AddStats 先、logic1 AddTrait 后（日志行序；两效果都在）
            int iAtk = -1, iFlank = -1;
            for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i] ?? ""; if (s.IndexOf("原子引擎[PaidFrame600]·ASH12·ab0·lg0：「Swooping Hawk」 ca40 buffSelf 永久 addStats", StringComparison.Ordinal) >= 0 && iAtk < 0) iAtk = i; if (s.IndexOf("原子引擎[PaidFrame600]·ASH12·ab0·lg1：「Swooping Hawk」 ca40 buffSelf addTrait(3) flank", StringComparison.Ordinal) >= 0 && iFlank < 0) iFlank = i; }
            R.Ok(iAtk >= 0 && iFlank > iAtk, "pos.ASH12.logicOrder.addStatsBeforeAddTrait", "iAtk=" + iAtk + " iFlank=" + iFlank);
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.RangedAttack == 4 && u.KwValue("flank") == 1 && TraitRecN(u) == 1 && TempN(u) == 0, "pos.ASH12.permanent.bothEffectsPersistAfterFullRoundTrip", b0.Text() + " -> " + b1.Text());
        }

        // ── ASH24 Vengeful Wraithblade · 600 · tv=2 · 两 logic：bt1 armour+2 永久 → bt3 flank 永久 ─────────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "ASH24");
            var ctx = NewCtx(pool, 524105); var ps = ctx.Players[0]; ps.Faith = 7; ps.SpiritStones = 5;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "ASH24", "pos.ASH24.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 5 && u.RangedAttack == 0 && u.Armor == 2 && u.Health == 6 && u.MaxHealth == 6 && TempN(u) == 0 && TraitRecN(u) == 1 && u.KwValue("flank") == 1 && HasPermRec(u, "flank") && u.KwValue("vanguard") == 1, "pos.ASH24.stats.armour0to2.flank460.permanent.singleRec.noTemp.vanguardStaticKept", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(ps.SpiritStones == 3 && ps.Faith == 7 && ps.Energy == 25, "pos.ASH24.resources.spirit5to3(exact-2).faithUntouched7.energy30to25(cost5)", "stones=" + ps.SpiritStones + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 2, 2, 2, 2, 0, 0, 0), "pos.ASH24.counters.runs1.passed1.rows2.steps2.hits2.paidSpirit2", c.Text());
            R.Ok(o0.Same(o1), "pos.ASH24.oldCounters.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseSpiritStone");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH24·ab0·lg0") >= 2 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH24·ab0·lg1") >= 2 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].TargetPlayer == -1, "pos.ASH24.logBothLogicAndUseSpiritStoneEvent.once", "evs=" + EvText(evs));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.Armor == 2 && u.KwValue("flank") == 1 && TraitRecN(u) == 1 && TempN(u) == 0, "pos.ASH24.permanent.bothEffectsPersistAfterFullRoundTrip", b0.Text() + " -> " + b1.Text());
        }

        // ── ASH34 Avatar of Khaine · 600 · tv=2 · ab1 两 logic：bt3 blast350 tv6 永久 → bt3 camouflage985 永久；ab0 Talent 不动 ──
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "ASH34");
            var ctx = NewCtx(pool, 524106); var ps = ctx.Players[0]; ps.Faith = 7; ps.SpiritStones = 5;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var o1 = OldKit.Now();
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "ASH34", "pos.ASH34.naturalPlay.OK.landedSlot5", "code=" + code + " landed=" + landed);
            R.Ok(u != null && u.Attack == 12 && u.RangedAttack == 6 && u.Armor == 2 && u.Health == 9 && u.MaxHealth == 9 && TempN(u) == 0 && TraitRecN(u) == 2 && u.KwValue("blast") == 6 && u.TraitEffectValue("blast") == 6 && u.KwValue("camouflage") == 1 && HasPermRec(u, "blast") && HasPermRec(u, "camouflage"), "pos.ASH34.stats.blast6.camouflage.permanent.twoRecs.noTemp.staticArmourKept", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(ps.SpiritStones == 3 && ps.Faith == 7 && ps.Energy == 21, "pos.ASH34.resources.spirit5to3(exact-2).faithUntouched7.energy30to21(cost9)", "stones=" + ps.SpiritStones + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 2, 2, 2, 2, 0, 0, 0), "pos.ASH34.counters.runs1.passed1.rows2.steps2.hits2.paidSpirit2", c.Text());
            R.Ok(o0.Same(o1), "pos.ASH34.oldCounters.zeroDelta", o0.Diff(o1));
            var evs = TriggerSignals(ctx, "UseSpiritStone"); var faithEvs = TriggerSignals(ctx, "UseFaith");
            R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH34·ab1·lg0") >= 2 && CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH34·ab1·lg1") >= 2 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].TargetPlayer == -1 && faithEvs.Count == 0, "pos.ASH34.logBothLogicAndUseSpiritStoneEvent.once.noFaithEvent", "evs=" + EvText(evs));
            R.Ok(CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH34·ab0") == 0, "pos.ASH34.talentAbilityAb0.notTouchedByPaidFrame", "ab0Logs=" + CountLog(ctx, 0, "原子引擎[PaidFrame600]·ASH34·ab0"));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.KwValue("blast") == 6 && u.KwValue("camouflage") == 1 && TraitRecN(u) == 2 && TempN(u) == 0, "pos.ASH34.permanent.bothTraitsPersistAfterFullRoundTrip", b0.Text() + " -> " + b1.Text());
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 3 · NEG_RESOURCE：真手牌自然出牌门槛不足 ⇒ 认领 Rejected：不扣不施、旧路不补跑、无事件
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static int _seed = 524200;
    static void RejectNatural(OwnerAssertReporter R, List<CardDef> pool, string name, string id, int faith, int stones, int expAtk, int expRng, int expArm, int expHp, int expFaithChecked, int expFaithRejected)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, id);
        var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = faith; ps.SpiritStones = stones;
        int energy0 = ps.Energy;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now();
        // 静态特性（cards_engine 自带、非付费帧施加）：SOR7/ASH24 自带 vanguard；SOR19 自带 flank。付费帧不得再多加/改动它们。
        int staticVanguard = (id == "SOR7" || id == "ASH24") ? 1 : 0;
        int staticFlank = (id == "SOR19") ? 1 : 0;
        bool baseStats = u != null && u.Card.Id == id && u.Attack == expAtk && u.RangedAttack == expRng && u.Armor == expArm && u.Health == expHp && u.MaxHealth == expHp
            && TempN(u) == 0 && TraitRecN(u) == 0 && u.KwValue("shield") == 0 && u.KwValue("flank") == staticFlank && u.KwValue("blast") == 0 && u.KwValue("camouflage") == 0 && u.KwValue("vanguard") == staticVanguard;
        R.Ok(card != null && code == RuleCodes.OK && landed == 5 && baseStats, "neg.resource." + name + ".playedWithBaseStats.noEffect", "code=" + code + " landed=" + landed + " " + (u == null ? "null" : USnap.Of(u).Text() + " shield=" + u.KwValue("shield") + " flank=" + u.KwValue("flank") + " blast=" + u.KwValue("blast") + " camo=" + u.KwValue("camouflage") + " vanguard=" + u.KwValue("vanguard")));
        R.Ok(ps.Faith == faith && ps.SpiritStones == stones && ps.Energy == energy0 - card.Cost, "neg.resource." + name + ".noDeduction.faith" + faith + ".stones" + stones + ".normalEnergyCost", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy + " (was " + energy0 + ", cost " + card.Cost + ")");
        R.Ok(LcEq(c, 0, 0, 1, 0, 0, 0, 0, 0, expFaithChecked, expFaithRejected), "neg.resource." + name + ".counters.attempts1.runs0.rejected1.rows0.steps0.hits0.paidSpirit0", c.Text());
        R.Ok(o0.Same(o1), "neg.resource." + name + ".oldCounters.zeroDelta", o0.Diff(o1));
        var evF = TriggerSignals(ctx, "UseFaith"); var evS = TriggerSignals(ctx, "UseSpiritStone");
        R.Ok(evF.Count == 0 && evS.Count == 0 && CountLog(ctx, 0, "付费触发帧结算完成") == 0 && CountLog(ctx, 0, "旧路不跑") >= 1, "neg.resource." + name + ".claimedReject.noActivationEvent.noDispatch.oldTextNotRun", "evF=" + EvText(evF) + " evS=" + EvText(evS) + " finishLogs=" + CountLog(ctx, 0, "付费触发帧结算完成") + " rejectLogs=" + CountLog(ctx, 0, "旧路不跑"));
        var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
        R.Ok(b0.Same(b1) && u.KwValue("shield") == 0 && TraitRecN(u) == 0, "neg.resource." + name + ".noLaterEffectAfterRoundTrip", b0.Text() + " -> " + b1.Text());
    }

    static void SectionRejectNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 605：低于 truth 门槛（SOR7 tv3 / SOR19 tv3 / SOR9 tv5）；SOR7 另测 faith=0（≥1 那道闸）
        RejectNatural(R, pool, "SOR7.faith2t<tv3", "SOR7", 2, 7, 3, 0, 0, 3, 1, 1);
        RejectNatural(R, pool, "SOR7.faith0", "SOR7", 0, 7, 3, 0, 0, 3, 1, 1);
        RejectNatural(R, pool, "SOR19.faith2t<tv3", "SOR19", 2, 7, 2, 4, 0, 4, 1, 1);
        RejectNatural(R, pool, "SOR9.faith4t<tv5", "SOR9", 4, 7, 2, 1, 0, 3, 1, 1);
        // 600：石不足或 0（ASH12 tv1；ASH24 tv2；ASH34 tv2）—— 不扣石、不施放、无 UseSpiritStone 事件
        RejectNatural(R, pool, "ASH12.stones0<tv1", "ASH12", 7, 0, 2, 3, 0, 4, 0, 0);
        RejectNatural(R, pool, "ASH24.stones1<tv2", "ASH24", 7, 1, 5, 0, 0, 6, 0, 0);
        RejectNatural(R, pool, "ASH24.stones0", "ASH24", 7, 0, 5, 0, 0, 6, 0, 0);
        RejectNatural(R, pool, "ASH34.stones1<tv2", "ASH34", 7, 1, 12, 6, 2, 9, 0, 0);
        RejectNatural(R, pool, "ASH34.stones0", "ASH34", 7, 0, 12, 6, 2, 9, 0, 0);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 4 · FORCED：600 强制免付档（ResolveSpiritAbilityForced / SuppressCostDepth>0）：0 石仍施加全部行、不扣、activated 真
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void ForcedCase(OwnerAssertReporter R, List<CardDef> pool, string id, int expRng, int expArm, int expFlank, int expBlast, int expCamo, int expTraitRecs)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, id);
        var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 0; ps.SpiritStones = 0;
        var u = PlaceReady(ctx, 0, 5, card);
        RuleCore.ResolveSpiritAbilityForced(ctx, 0, u);
        RuleCore.PumpActionQueues(ctx);
        var c = Lc.Now(); var o1 = OldKit.Now();
        R.Ok(card != null && u != null && u.Card.Id == id && u.RangedAttack == expRng && u.Armor == expArm && u.KwValue("flank") == expFlank && u.KwValue("blast") == expBlast && u.KwValue("camouflage") == expCamo && TraitRecN(u) == expTraitRecs && TempN(u) == 0, "pos.forced." + id + ".zeroStones.allRowsApplied", u == null ? "null" : USnap.Of(u).Text() + " flank=" + u.KwValue("flank") + " blast=" + u.KwValue("blast") + " camo=" + u.KwValue("camouflage") + " " + TraitDump(u));
        R.Ok(ps.SpiritStones == 0 && ps.Faith == 0, "pos.forced." + id + ".stones0to0.notDeducted", "stones=" + ps.SpiritStones + " faith=" + ps.Faith);
        R.Ok(LcEq(c, 1, 1, 0, 2, 2, 2, 0, 1, 0, 0), "pos.forced." + id + ".counters.runs1.passed1.rows2.steps2.hits2.paidSpirit0.waived1", c.Text());
        R.Ok(o0.Same(o1), "pos.forced." + id + ".oldCounters.zeroDelta", o0.Diff(o1));
        var evs = TriggerSignals(ctx, "UseSpiritStone");
        R.Ok(CountLog(ctx, 0, "强制免付档") == 1 && CountLog(ctx, 0, "免付") >= 1 && CountLog(ctx, 0, "付费触发帧结算完成") == 1 && evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].TargetPlayer == -1, "pos.forced." + id + ".activatedUseSpiritStoneEvent.once.waivedLog", "waivedLogs=" + CountLog(ctx, 0, "强制免付档") + " evs=" + EvText(evs));
    }
    static void SectionForced(OwnerAssertReporter R, List<CardDef> pool)
    {
        ForcedCase(R, pool, "ASH12", 4, 0, 1, 0, 0, 1);
        ForcedCase(R, pool, "ASH24", 0, 2, 1, 0, 0, 1);
        ForcedCase(R, pool, "ASH34", 6, 2, 0, 6, 1, 2);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 5 · SLICES：同形付费切片 4 卡行为正例（不进整卡落账；分层门槛 / 休眠残键不施加）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionSlices(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── SOR23 Canoness · 两条 605：ab0 tv2 armour+1；ab1 tv4 melee+2 ranged+2 ─────────────────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR23");
            var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 3;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 5 && u.RangedAttack == 4 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && TempN(u) == 0 && TraitRecN(u) == 0 && ps.Faith == 3 && ps.Energy == 25, "pos.slice.SOR23.faith3.onlyAb0Tv2.armour+1.notMeleeRanged", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 1, 1, 1, 1, 0, 0, 2, 1), "pos.slice.SOR23.faith3.counters.passed1.rejected1.rows1.faithChecked2.faithRejected1", c.Text());
            R.Ok(evs.Count == 1 && evs[0].AbilityIndex == 0 && evs[0].Keyword == "UseFaith#0" && evs[0].TargetPlayer == -1, "pos.slice.SOR23.faith3.onlyAb0Event.perAbilityIndexAligned", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR23.faith3.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));

            ResetAll(); o0 = OldKit.Now(); ctx = NewCtx(pool, _seed++); ps = ctx.Players[0]; ps.Faith = 10;
            code = PlayFromHand(ctx, 0, card, 5, out landed, out u); c = Lc.Now(); evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 7 && u.RangedAttack == 6 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && TempN(u) == 0 && TraitRecN(u) == 0 && ps.Faith == 10 && ps.Energy == 25, "pos.slice.SOR23.faith10.bothAbilities.melee+2.ranged+2.armour+1", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 2, 0, 2, 2, 2, 0, 0, 2, 0), "pos.slice.SOR23.faith10.counters.passed2.rows2.faithChecked2.faithRejected0", c.Text());
            R.Ok(evs.Count == 2 && evs[0].AbilityIndex == 0 && evs[1].AbilityIndex == 1 && evs[0].Keyword == "UseFaith#0" && evs[1].Keyword == "UseFaith#1", "pos.slice.SOR23.faith10.twoEvents.idx0idx1", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR23.faith10.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));
            var b0 = USnap.Of(u); RoundTrip(ctx); R.Ok(b0.Same(USnap.Of(u)) && u.Attack == 7 && u.RangedAttack == 6 && u.Armor == 1 && TempN(u) == 0, "pos.slice.SOR23.faith10.bothPermanentAfterRoundTrip", b0.Text() + " -> " + USnap.Of(u).Text());
        }
        // ── SOR67 Sacred Rose Sister · ab1 tv2 melee+1 ranged+1；ab2 tv4 health+1 ───────────────────────────
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR67");
            var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 3;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now(); var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 2 && u.RangedAttack == 3 && u.Armor == 0 && u.Health == 3 && u.MaxHealth == 3 && TempN(u) == 0 && TraitRecN(u) == 0 && ps.Faith == 3 && ps.Energy == 28, "pos.slice.SOR67.faith3.onlyAb1Tv2.melee+1.ranged+1.noHealth", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 1, 1, 1, 1, 0, 0, 2, 1), "pos.slice.SOR67.faith3.counters.passed1.rejected1.faithChecked2.faithRejected1", c.Text());
            R.Ok(evs.Count == 1 && evs[0].AbilityIndex == 1 && evs[0].Keyword == "UseFaith#1" && evs[0].TargetPlayer == -1, "pos.slice.SOR67.faith3.onlyAb1Event.idx1", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR67.faith3.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));

            ResetAll(); o0 = OldKit.Now(); ctx = NewCtx(pool, _seed++); ps = ctx.Players[0]; ps.Faith = 10;
            code = PlayFromHand(ctx, 0, card, 5, out landed, out u); c = Lc.Now(); evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 2 && u.RangedAttack == 3 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && TempN(u) == 0 && TraitRecN(u) == 0 && ps.Faith == 10 && ps.Energy == 28, "pos.slice.SOR67.faith10.bothAbilities.melee+1.ranged+1.health+1max+1", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 2, 0, 2, 2, 2, 0, 0, 2, 0), "pos.slice.SOR67.faith10.counters.passed2.rows2.faithChecked2.faithRejected0", c.Text());
            R.Ok(evs.Count == 2 && evs[0].AbilityIndex == 1 && evs[1].AbilityIndex == 2 && evs[0].Keyword == "UseFaith#1" && evs[1].Keyword == "UseFaith#2", "pos.slice.SOR67.faith10.twoEvents.idx1idx2", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR67.faith10.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));
            var b0 = USnap.Of(u); RoundTrip(ctx); R.Ok(b0.Same(USnap.Of(u)) && u.Attack == 2 && u.RangedAttack == 3 && u.Health == 4 && u.MaxHealth == 4 && TempN(u) == 0, "pos.slice.SOR67.faith10.bothPermanentAfterRoundTrip", b0.Text() + " -> " + USnap.Of(u).Text());
        }
        // ── SOR71 Adelaide the Serene · 605 tv6 · 同 ability 两 logic：bt3 flank + bt3 shield（各带 healthChange:1 休眠残键，不施加）──
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR71");
            // 注意：SOR71 自身 ab0（trigger0 ca60 gain faith +1，旧正文路，不属本帧）在入场时先加 1 点信仰 ⇒ 起手 4 → 605 门槛判定时当前 5 < 6（Reject）；起手 5 → 判定时 6 ≥ 6（Pass）。
            var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 4;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now();
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 7 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 6 && u.MaxHealth == 6 && TempN(u) == 0 && TraitRecN(u) == 0 && u.KwValue("flank") == 0 && u.KwValue("shield") == 0 && ps.Faith == 5 && ps.Energy == 24, "neg.resource.slice.SOR71.startFaith4.oldAb0Gain1to5<tv6.zeroEffect.baseStats", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 0, 0, 1, 0, 0, 0, 0, 0, 1, 1), "neg.resource.slice.SOR71.startFaith4.counters.rejected1.faithChecked1", c.Text());
            R.Ok(TriggerSignals(ctx, "UseFaith").Count == 0 && o0.Same(OldKit.Now()), "neg.resource.slice.SOR71.startFaith4.noEvent.oldCountersZero", o0.Diff(OldKit.Now()));

            ResetAll(); o0 = OldKit.Now(); ctx = NewCtx(pool, _seed++); ps = ctx.Players[0]; ps.Faith = 5;
            code = PlayFromHand(ctx, 0, card, 5, out landed, out u); c = Lc.Now(); var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 7 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 6 && u.MaxHealth == 6 && TempN(u) == 0 && TraitRecN(u) == 2 && u.KwValue("flank") == 1 && u.KwValue("shield") == 1 && HasPermRec(u, "flank") && HasPermRec(u, "shield") && ps.Faith == 6 && ps.Energy == 24, "pos.slice.SOR71.startFaith5.oldAb0Gain1to6>=tv6.twoLogic.flank+shield.permanent.dormantHealth+1NOTApplied(hp6/6)", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u) + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 1, 1, 0, 2, 2, 2, 0, 0, 1, 0), "pos.slice.SOR71.startFaith5.counters.runs1.passed1.rows2.steps2.hits2", c.Text());
            R.Ok(evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].Keyword == "UseFaith" && evs[0].TargetPlayer == -1, "pos.slice.SOR71.startFaith5.singleEvent", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR71.startFaith5.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.Health == 6 && u.MaxHealth == 6 && u.KwValue("flank") == 1 && u.KwValue("shield") == 1 && TraitRecN(u) == 2 && TempN(u) == 0, "pos.slice.SOR71.startFaith5.permanentAfterRoundTrip.dormantHealthNeverApplied", b0.Text() + " -> " + b1.Text());
        }
        // ── SOR38 Paragon Warsuit · 605 tv6 · ca40 bt3 trait980 vanguard 永久；同行休眠 damage{4..4 type0 vo0} 不施加 ──
        {
            ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR38");
            var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 5;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now();
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 8 && u.RangedAttack == 6 && u.Armor == 1 && u.Health == 8 && u.MaxHealth == 8 && TempN(u) == 0 && TraitRecN(u) == 0 && u.KwValue("vanguard") == 0 && ps.Faith == 5 && ps.Energy == 22, "neg.resource.slice.SOR38.faith5<tv6.zeroEffect.baseStats", u == null ? "null" : USnap.Of(u).Text() + " faith=" + ps.Faith + " energy=" + ps.Energy);
            R.Ok(LcEq(c, 0, 0, 1, 0, 0, 0, 0, 0, 1, 1), "neg.resource.slice.SOR38.faith5.counters.rejected1.faithChecked1", c.Text());
            R.Ok(TriggerSignals(ctx, "UseFaith").Count == 0 && o0.Same(OldKit.Now()), "neg.resource.slice.SOR38.faith5.noEvent.oldCountersZero", o0.Diff(OldKit.Now()));

            ResetAll(); o0 = OldKit.Now(); ctx = NewCtx(pool, _seed++); ps = ctx.Players[0]; ps.Faith = 6;
            code = PlayFromHand(ctx, 0, card, 5, out landed, out u); c = Lc.Now(); var evs = TriggerSignals(ctx, "UseFaith");
            R.Ok(code == RuleCodes.OK && u != null && u.Attack == 8 && u.RangedAttack == 6 && u.Armor == 1 && u.Health == 8 && u.MaxHealth == 8 && TempN(u) == 0 && TraitRecN(u) == 1 && u.KwValue("vanguard") == 1 && HasPermRec(u, "vanguard") && ps.Faith == 6 && ps.Energy == 22, "pos.slice.SOR38.faith6.vanguard980.permanent.dormantDamage4NOTApplied(hp8/8)", u == null ? "null" : USnap.Of(u).Text() + " " + TraitDump(u));
            R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), "pos.slice.SOR38.faith6.counters.runs1.passed1.rows1.steps1.hits1", c.Text());
            R.Ok(evs.Count == 1 && evs[0].AbilityIndex == -1 && evs[0].Keyword == "UseFaith" && evs[0].TargetPlayer == -1, "pos.slice.SOR38.faith6.singleEvent", EvText(evs));
            R.Ok(o0.Same(OldKit.Now()), "pos.slice.SOR38.faith6.oldCounters.zeroDelta", o0.Diff(OldKit.Now()));
            var b0 = USnap.Of(u); RoundTrip(ctx); var b1 = USnap.Of(u);
            R.Ok(b0.Same(b1) && u.Health == 8 && u.KwValue("vanguard") == 1 && TraitRecN(u) == 1 && TempN(u) == 0, "pos.slice.SOR38.faith6.permanentAfterRoundTrip.dormantDamageNeverApplied", b0.Text() + " -> " + b1.Text());
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 6 · OLD OWNERS：旧 R2/GSB 十张 600 自然出牌仍归旧 owner；线 C 全 13 计数零增量
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    sealed class OldSpec { public string Id, Family; public int Tv; }
    static void SectionOldOwners(OwnerAssertReporter R, List<CardDef> pool)
    {
        var specs = new[]
        {
            new OldSpec { Id = "ASH33", Family = "R2", Tv = 3 }, new OldSpec { Id = "ASH35", Family = "R2", Tv = 3 }, new OldSpec { Id = "ASH65", Family = "R2", Tv = 1 },
            new OldSpec { Id = "ASH67", Family = "R2", Tv = 3 }, new OldSpec { Id = "ASH77", Family = "R2", Tv = 1 },
            new OldSpec { Id = "ASH83", Family = "GSB", Tv = 1 }, new OldSpec { Id = "ASH8", Family = "GSB", Tv = 1 }, new OldSpec { Id = "ASH14", Family = "GSB", Tv = 1 },
            new OldSpec { Id = "ASH20", Family = "GSB", Tv = 1 }, new OldSpec { Id = "ASH32", Family = "GSB", Tv = 3 },
        };
        foreach (var sp in specs)
        {
            ResetAll(); var card = Get(pool, sp.Id);
            var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Energy = 99; ps.MaxEnergy = 99; ps.SpiritStones = 20;
            int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
            var c = Lc.Now();
            bool oldRan = sp.Family == "R2"
                ? (RuleCore.StructuredGatedTraitR2ExecutionsForTest == 1 && RuleCore.StructuredGatedTraitR2AppliedTargetsForTest == 1 && RuleCore.StructuredGatedStatBuffExecutionsForTest == 0)
                : (RuleCore.StructuredGatedStatBuffExecutionsForTest == 1 && RuleCore.StructuredGatedStatBuffAppliedTargetsForTest == 1 && RuleCore.StructuredGatedTraitR2ExecutionsForTest == 0);
            R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == sp.Id && ps.SpiritStones == 20 - sp.Tv, "old600." + sp.Id + ".naturalPlay.oldOwnerStillPaysTv" + sp.Tv + "(20to" + (20 - sp.Tv) + ")", "code=" + code + " landed=" + landed + " stones=" + ps.SpiritStones + " u=" + (u == null ? "null" : u.Name));
            R.Ok(oldRan, "old600." + sp.Id + ".oldOwner" + sp.Family + "ExecutesOnceAndApplies1", "r2[" + RuleCore.StructuredGatedTraitR2ExecutionsForTest + "/" + RuleCore.StructuredGatedTraitR2AppliedTargetsForTest + "] gsb[" + RuleCore.StructuredGatedStatBuffExecutionsForTest + "/" + RuleCore.StructuredGatedStatBuffAppliedTargetsForTest + "]");
            R.Ok(LcAllZero(c), "old600." + sp.Id + ".lineCAll13CountersZero.finalLineCOwnsFalse", c.Text());
            R.Ok(!RuleCore.LineCPaidFrameOwnsForTest(card) && RuleCore.LineCPaidFrameSnapshotForTest(card) == null, "old600." + sp.Id + ".lineCGateFalse.snapshotNull", "owns=" + RuleCore.LineCPaidFrameOwnsForTest(card));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 7 · EDGE：战术正文入口/只读门/快照不误碰单位付费卡（内核 ParticipatesInTacticBodyCompile 过滤）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTacticIsolation(OwnerAssertReporter R, List<CardDef> pool)
    {
        foreach (var id in WholeIds) TacticEntryCase(R, pool, id);
        foreach (var id in SliceIds) TacticEntryCase(R, pool, id);
    }
    static void TacticEntryCase(OwnerAssertReporter R, List<CardDef> pool, string id)
    {
        ResetAll(); var card = Get(pool, id);
        var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        bool ownsTactic = card != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        var snap = card != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(card) : null;
        int fired = -1; bool ex = false; string err = null;
        try { ex = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired); } catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        var c = Lc.Now(); var o = OldKit.Now();
        R.Ok(err == null && card != null && !ownsTactic && snap != null && snap.Length == 0 && !ex && fired == 0, "edge.tacticEntry." + id + ".notOwnedByTacticGate.notExecutedByTacticBodyEntry", "err=" + (err ?? "-") + " owns=" + ownsTactic + " snap=" + (snap == null ? -1 : snap.Length) + " exec=" + ex + " fired=" + fired);
        // 新局自带督军 1 个在棋盘（WarlordSlot）；未出任何牌 ⇒ 棋盘仍只有督军，手牌/弃牌空，资源不动。
        R.Ok(LcAllZero(c) && ps.Faith == 20 && ps.SpiritStones == 20 && ps.Hand.Count == 0 && ps.Discard.Count == 0 && BoardNonEmpty(ctx, 0) == 1 && o.V23Runs == 0 && o.V23Steps == 0 && o.V23Hits == 0 && o.V23Drift == 0, "edge.tacticEntry." + id + ".noStateChange.noCounters.noRngNoPay", "lc=" + c.Text() + " faith=" + ps.Faith + " stones=" + ps.SpiritStones + " board=" + BoardNonEmpty(ctx, 0) + " v23runs=" + o.V23Runs);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 8 · NEG_TRUTH：truth 逐叶突变（finally 还原）⇒ 整帧 NotMine、零状态、零扣费、旧计数不变
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegTruthCase(OwnerAssertReporter R, List<CardDef> pool, string id, int kind, string name, Func<CardAbilitiesTruth.CardDto, Action> mutate)
    {
        ResetAll();
        var card = Get(pool, id);
        bool before = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        Action undo = null; bool ownsAfter = true; bool snapNull = false; int oc = -1; bool activated = true; int fired = -1; bool stateSame = false; bool oldSame = false; bool countersOk = false; string err = null;
        var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        var u = PlaceReady(ctx, 0, 5, card);
        var s0 = USnap.Of(u); int f0 = ps.Faith, st0 = ps.SpiritStones, log0 = ctx.ActionLog.Count, sig0 = ctx.Signals.Count;
        var o0 = OldKit.Now(); Lc c = null;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null) throw new InvalidOperationException("truth missing " + id);
            undo = mutate(tc);
            if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            ownsAfter = RuleCore.LineCPaidFrameOwnsForTest(card);
            snapNull = RuleCore.LineCPaidFrameSnapshotForTest(card) == null;
            oc = RuleCore.LineCPaidTryExecuteForTest(ctx, 0, u, kind, out activated, out fired);
            c = Lc.Now();
            stateSame = USnap.Of(u).Same(s0) && ps.Faith == f0 && ps.SpiritStones == st0 && ctx.ActionLog.Count == log0 && ctx.Signals.Count == sig0;
            oldSame = o0.Same(OldKit.Now());
            countersOk = c.Runs == 0 && c.Passed == 0 && c.Rejected == 0 && c.Rows == 0 && c.Steps == 0 && c.Hits == 0 && c.PaidSpirit == 0 && c.Waived == 0 && c.FaithChecked == 0 && c.FaithRejected == 0 && c.Unsupported == 0 && (c.Drift == 0 || c.Drift == 1);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " undo:" + e2.Message; } }
        bool restored = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        bool ok = err == null && before && !ownsAfter && snapNull && oc == 0 && !activated && fired == 0 && stateSame && oldSame && countersOk && restored;
        R.Ok(ok, "neg.truth." + id + "." + name + ".frameNotMine.zeroState.zeroDeduct.oldCountersSame.restored",
            "err=" + (err ?? "-") + " before=" + before + " ownsAfter=" + ownsAfter + " snapNull=" + snapNull + " outcome=" + oc + " activated=" + activated + " fired=" + fired + " stateSame=" + stateSame + " oldSame=" + oldSame + " restored=" + restored + " lc=[" + (c == null ? "null" : c.Text()) + "] unit[" + USnap.Of(u).Text() + "]");
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── SOR7（605 · tv3 · ca40 bt1 Stats）─────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "SOR7", 605, "triggerValue3to0", tc => { var a = tc.abilities[0]; int o = a.triggerValue; a.triggerValue = 0; return () => { a.triggerValue = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "triggerValue3to99.runtimeProjectionDrift", tc => { var a = tc.abilities[0]; int o = a.triggerValue; a.triggerValue = 99; return () => { a.triggerValue = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "priority0to1", tc => { var a = tc.abilities[0]; int o = a.priority; a.priority = 1; return () => { a.priority = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "randomAbilityChoice0to1", tc => { var a = tc.abilities[0]; int o = a.randomAbilityChoice; a.randomAbilityChoice = 1; return () => { a.randomAbilityChoice = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "actingCardCriteriaNonNeutral", tc => { var a = tc.abilities[0]; var o = a.actingCardCriteria; a.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => { a.actingCardCriteria = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "abilityTargetCriteriaNonNeutral", tc => { var a = tc.abilities[0]; var o = a.targetCriteria; a.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => { a.targetCriteria = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "boardCriteriaPlayerTurn10", tc => { var a = tc.abilities[0]; var o = a.boardCriteria; a.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; return () => { a.boardCriteria = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "multiCountCriteriaNonNeutral", tc => { var a = tc.abilities[0]; var o = a.multiCountCriteria; a.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => { a.multiCountCriteria = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logicArrayEmpty", tc => { var a = tc.abilities[0]; var o = a.logic; a.logic = new CardAbilitiesTruth.LogicDto[0]; return () => { a.logic = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "cardType0to20Tactic", tc => { int o = tc.cardType; tc.cardType = 20; return () => { tc.cardType = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.playersAffected0to10", tc => { var lg = tc.abilities[0].logic[0]; int o = lg.playersAffected; lg.playersAffected = 10; return () => { lg.playersAffected = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.furtherMultiplier0to2", tc => { var lg = tc.abilities[0].logic[0]; int o = lg.furtherMultiplier; lg.furtherMultiplier = 2; return () => { lg.furtherMultiplier = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.chanceOfHappening0to50", tc => { var lg = tc.abilities[0].logic[0]; int o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return () => { lg.chanceOfHappening = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.checkIfCasterInPlay0to1", tc => { var lg = tc.abilities[0].logic[0]; int o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return () => { lg.checkIfCasterInPlay = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.multiplierNonNeutral", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => { lg.multiplier = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.targetCriteria.ta20to30", tc => { var c = tc.abilities[0].logic[0].targetCriteria; int o = c.targetsAffected; c.targetsAffected = 30; return () => { c.targetsAffected = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.targetCriteria.maxTargets0to1", tc => { var c = tc.abilities[0].logic[0].targetCriteria; int o = c.maxTargets; c.maxTargets = 1; return () => { c.maxTargets = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "chosenAbility40to41.unknownCa", tc => { var lg = tc.abilities[0].logic[0]; int o = lg.chosenAbility; lg.chosenAbility = 41; return () => { lg.chosenAbility = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buffType1to9.unknownBuffType", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.buffType; b.buffType = 9; return () => { b.buffType = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.meleeAttackChange1to-1.negativeDirection", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.meleeAttackChange; b.meleeAttackChange = -1; return () => { b.meleeAttackChange = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.meleeAttackValueOptions0to1", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.meleeAttackValueOptions; b.meleeAttackValueOptions = 1; return () => { b.meleeAttackValueOptions = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.trait0to460.bt1TraitContamination", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.trait; b.trait = 460; return () => { b.trait = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.untilNextAttack0to1.timeLimitFlag", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.untilNextAttack; b.untilNextAttack = 1; return () => { b.untilNextAttack = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.untilEnemyTurnStart0to1.timeLimitFlag", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.untilEnemyTurnStart; b.untilEnemyTurnStart = 1; return () => { b.untilEnemyTurnStart = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.doNotStack0to1.flag", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.doNotStack; b.doNotStack = 1; return () => { b.doNotStack = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "buff.effectTextNullToX.flag", tc => { var b = tc.abilities[0].logic[0].buff; var o = b.effectText; b.effectText = "x"; return () => { b.effectText = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.damageRange1to3.malformedDormantDamage", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 0, valueOptions = 0 }; return () => { lg.damage = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.healNonNeutral", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; return () => { lg.heal = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.handBuffNonNeutral", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1 }; return () => { lg.handBuff = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.manaBuffNonNeutral", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return () => { lg.manaBuff = o; }; });
        NegTruthCase(R, pool, "SOR7", 605, "logic.summonNonDefaultPosition", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 14, moveToPos = 14, unitsToSummon = new[] { "X" } }; return () => { lg.summon = o; }; });

        // ── SOR19 ───────────────────────────────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "SOR19", 605, "buff.allIncrementsZero", tc => { var b = tc.abilities[0].logic[0].buff; int r = b.rangeAttackChange, h = b.healthChange; b.rangeAttackChange = 0; b.healthChange = 0; return () => { b.rangeAttackChange = r; b.healthChange = h; }; });
        NegTruthCase(R, pool, "SOR19", 605, "buff.eotAndPtsBothSet.conflictingExpiry", tc => { var b = tc.abilities[0].logic[0].buff; int e = b.untilEndOfTurn, p = b.untilPlayerTurnStart; b.untilEndOfTurn = 1; b.untilPlayerTurnStart = 1; return () => { b.untilEndOfTurn = e; b.untilPlayerTurnStart = p; }; });

        // ── SOR9 ────────────────────────────────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "SOR9", 605, "abilityContext0to50", tc => { var a = tc.abilities[1]; int o = a.abilityContext; a.abilityContext = 50; return () => { a.abilityContext = o; }; });
        NegTruthCase(R, pool, "SOR9", 605, "targetCriteria.partialSelfFlags", tc => { var c = tc.abilities[1].logic[0].targetCriteria; int o = c.friendlyUnits; c.friendlyUnits = 1; return () => { c.friendlyUnits = o; }; });
        NegTruthCase(R, pool, "SOR9", 605, "dormantSummon.emptyId", tc => { var arr = tc.abilities[1].logic[0].summon.unitsToSummon; string o = arr[0]; arr[0] = ""; return () => { arr[0] = o; }; });
        NegTruthCase(R, pool, "SOR9", 605, "chosenAbility40to30.unknownCaForSelfHandler", tc => { var lg = tc.abilities[1].logic[0]; int o = lg.chosenAbility; lg.chosenAbility = 30; return () => { lg.chosenAbility = o; }; });

        // ── ASH12（600 · tv1 · Stats→Trait 两行）──────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "ASH12", 600, "triggerValue1to0", tc => { var a = tc.abilities[0]; int o = a.triggerValue; a.triggerValue = 0; return () => { a.triggerValue = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "actingCardCriteriaNonNeutral", tc => { var a = tc.abilities[0]; var o = a.actingCardCriteria; a.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => { a.actingCardCriteria = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "boardCriteriaNonNeutral", tc => { var a = tc.abilities[0]; var o = a.boardCriteria; a.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; return () => { a.boardCriteria = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row0.targetCriteria.includeSelf1to0.partialFlags", tc => { var c = tc.abilities[0].logic[0].targetCriteria; int o = c.includeSelf; c.includeSelf = 0; return () => { c.includeSelf = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row0.targetCriteria.includeHero0to1", tc => { var c = tc.abilities[0].logic[0].targetCriteria; int o = c.includeHero; c.includeHero = 1; return () => { c.includeHero = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row0.buff.rangeAttackChange1to-2.negativeDirection", tc => { var b = tc.abilities[0].logic[0].buff; int o = b.rangeAttackChange; b.rangeAttackChange = -2; return () => { b.rangeAttackChange = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row1.buff.trait460to9999.unmappedTrait", tc => { var b = tc.abilities[0].logic[1].buff; int o = b.trait; b.trait = 9999; return () => { b.trait = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row1.buff.traitValue0to1.nonValuedTraitMustBeZero", tc => { var b = tc.abilities[0].logic[1].buff; int o = b.traitValue; b.traitValue = 1; return () => { b.traitValue = o; }; });
        NegTruthCase(R, pool, "ASH12", 600, "row1.buff.healthChange0to-1.negativeDormantAttr", tc => { var b = tc.abilities[0].logic[1].buff; int o = b.healthChange; b.healthChange = -1; return () => { b.healthChange = o; }; });

        // ── ASH24 ───────────────────────────────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "ASH24", 600, "triggerValue2to0", tc => { var a = tc.abilities[0]; int o = a.triggerValue; a.triggerValue = 0; return () => { a.triggerValue = o; }; });
        NegTruthCase(R, pool, "ASH24", 600, "row1.buff.untilEndOfTurn0to2.invalidExpiryValue", tc => { var b = tc.abilities[0].logic[1].buff; int o = b.untilEndOfTurn; b.untilEndOfTurn = 2; return () => { b.untilEndOfTurn = o; }; });
        NegTruthCase(R, pool, "ASH24", 600, "row1.buff.doNotStack0to1.flag", tc => { var b = tc.abilities[0].logic[1].buff; int o = b.doNotStack; b.doNotStack = 1; return () => { b.doNotStack = o; }; });
        NegTruthCase(R, pool, "ASH24", 600, "row0.buff.armourChange2to0.allIncrementsZero", tc => { var lg = tc.abilities[0].logic[0]; var b = lg.buff; int o = b.armourChange; b.armourChange = 0; return () => { b.armourChange = o; }; });

        // ── ASH34 ───────────────────────────────────────────────────────────────────────────────────
        NegTruthCase(R, pool, "ASH34", 600, "row0.buff.traitValue6to0.valuedTraitMustBePositive", tc => { var b = tc.abilities[1].logic[0].buff; int o = b.traitValue; b.traitValue = 0; return () => { b.traitValue = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row0.buff.enchantmentNonZero", tc => { var b = tc.abilities[1].logic[0].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 12345 }; return () => { b.enchantment = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row0.buff.trait350to349.unmappedTrait", tc => { var b = tc.abilities[1].logic[0].buff; int o = b.trait; b.trait = 349; return () => { b.trait = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row1.buff.trait985to986.unmappedTrait", tc => { var b = tc.abilities[1].logic[1].buff; int o = b.trait; b.trait = 986; return () => { b.trait = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row1.buff.traitValue0to3.nonValuedTraitMustBeZero", tc => { var b = tc.abilities[1].logic[1].buff; int o = b.traitValue; b.traitValue = 3; return () => { b.traitValue = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row0.buff.untilPlayerTurnStart0to2.invalidExpiryValue", tc => { var b = tc.abilities[1].logic[0].buff; int o = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 2; return () => { b.untilPlayerTurnStart = o; }; });
        NegTruthCase(R, pool, "ASH34", 600, "row0.buff.untilNextAttack0to1.timeLimitFlag", tc => { var b = tc.abilities[1].logic[0].buff; int o = b.untilNextAttack; b.untilNextAttack = 1; return () => { b.untilNextAttack = o; }; });

        // ── 同形切片：多 ability 组原子性（任一不认 ⇒ 整组 NotMine，不半执行前面的 ability）＋ 休眠残键封闭形 ─────────────
        NegTruthCase(R, pool, "SOR23", 605, "ab1.chosenAbility40to41.wholeGroupNotMine.noHalfApplyAb0", tc => { var lg = tc.abilities[1].logic[0]; int o = lg.chosenAbility; lg.chosenAbility = 41; return () => { lg.chosenAbility = o; }; });
        NegTruthCase(R, pool, "SOR67", 605, "ab2.buff.healthChange1to-1.wholeGroupNotMine.noHalfApplyAb1", tc => { var b = tc.abilities[2].logic[0].buff; int o = b.healthChange; b.healthChange = -1; return () => { b.healthChange = o; }; });
        NegTruthCase(R, pool, "SOR71", 605, "row0.buff.healthChange1to-1.negativeDormantAttr", tc => { var b = tc.abilities[1].logic[0].buff; int o = b.healthChange; b.healthChange = -1; return () => { b.healthChange = o; }; });
        NegTruthCase(R, pool, "SOR38", 605, "row0.damage.maxDamage4to5.malformedDormantDamage", tc => { var d = tc.abilities[1].logic[0].damage; int o = d.maxDamage; d.maxDamage = 5; return () => { d.maxDamage = o; }; });
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 9 · NEG_RUNTIME：运行期 CardDef.TriggerAbilityIndices 与 truth 不符 ⇒ 投影漂移 Drift+1、整帧 NotMine、零状态；还原恢复
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var card = Get(pool, "SOR7");
        bool before = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        var idx = card != null ? card.TriggerAbilityIndices[0] : null;
        int oldCa = idx != null ? idx.Ca : -1;
        bool ownsAfter = true, snapNull = false, stateSame = false, restored = false; int oc = -1, fired = -1; bool activated = true; Lc c = null;
        var ctx = NewCtx(pool, _seed++); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        var u = PlaceReady(ctx, 0, 5, card); var s0 = USnap.Of(u);
        try
        {
            idx.Ca = 41; // 运行期投影列 Ca 40→41（truth 仍 40）
            ownsAfter = RuleCore.LineCPaidFrameOwnsForTest(card);
            snapNull = RuleCore.LineCPaidFrameSnapshotForTest(card) == null;
            oc = RuleCore.LineCPaidTryExecuteForTest(ctx, 0, u, 605, out activated, out fired);
            c = Lc.Now();
            stateSame = USnap.Of(u).Same(s0) && ps.Faith == 20 && ps.SpiritStones == 20;
        }
        finally { if (idx != null) idx.Ca = oldCa; }
        restored = RuleCore.LineCPaidFrameOwnsForTest(card);
        R.Ok(before && !ownsAfter && snapNull && oc == 0 && !activated && fired == 0 && stateSame && restored && c != null && c.Attempts == 1 && c.Drift == 1 && c.Runs == 0 && c.Passed == 0 && c.Rejected == 0 && c.Rows == 0 && c.Steps == 0 && c.Hits == 0 && c.PaidSpirit == 0,
            "neg.runtimeProjection.SOR7.index[0].Ca40to41.drift1.notMine.zeroState.zeroPay.restored",
            "before=" + before + " ownsAfter=" + ownsAfter + " snapNull=" + snapNull + " outcome=" + oc + " activated=" + activated + " fired=" + fired + " stateSame=" + stateSame + " restored=" + restored + " lc=[" + (c == null ? "null" : c.Text()) + "]");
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
            R.Section("DATA.claimSurface.snapshots.oldOwners.tactics", () => SectionData(R, pool));
            R.Section("POS.naturalPlay.sixCards", () => SectionPositive(R, pool));
            R.Section("NEG.resource.naturalPlay.rejectZeroEffect", () => SectionRejectNatural(R, pool));
            R.Section("POS.forcedWaived.600", () => SectionForced(R, pool));
            R.Section("POS.slices4", () => SectionSlices(R, pool));
            R.Section("REG.oldSpirit600Owners10", () => SectionOldOwners(R, pool));
            R.Section("EDGE.tacticBodyIsolation", () => SectionTacticIsolation(R, pool));
            R.Section("NEG.truthLeaf", () => SectionNegTruth(R, pool));
            R.Section("NEG.runtimeProjection", () => SectionNegRuntime(R, pool));
        }
        ResetAll();
        R.Finish();
    }
}
