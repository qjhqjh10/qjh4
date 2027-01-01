// B565_HandBuffUsesFix_Assert.cs — 会话515 · 线 handbufffix（R1 + R1b）· 手牌减费 `limitedUses` 次数耗尽残留 CostMod 修复
//
// ============================ 它盯的是什么 ============================
//  R1（次数核销残留）：`RuleCorePartial_B115W20.ApplyAbilityBuffToHandCard` 给限次 `handBuff`（buffType=2 changeCost）
//     钉的 `ctx.CostMods` 旧时 `Tag=null`；`ApplyHandBuffs → RemoveHandEffectFromHand` 次数用尽只摘了
//     `HandEffectRecords` 与牌身 `HandEffects`，没人撤 CostMod ⇒ 第二只合格手牌仍折价、仍按折后价扣费、打出后还残留。
//     原版：`PlayerHand__CardPlayedWithEffects.c:28-45`（限次--，<1 → `RemoveHandEffectAt`）→
//     `PlayerHand__RemoveHandEffectAt.c:30-40`（遍历整手牌逐张 `CardScript__RemoveEffect`）→
//     `CardScript__RemoveEffect.c:43-48,183-186`（摘掉那条 + buffType2 重算现价）→ `EntityScript__get_CurrentCost.c:49-51,85-90`
//     （现价只累加 activeEffects 里还在的 buffType2）⇒ 其余手牌**立刻回原价**，记录已摘 ⇒ 新进手牌不再享受。
//  R1b（侧别泄漏）：`playersAffected=0 (Both)` 的 GOF53/SOR61 记录被原语贴到敌方手牌 —— 旧 `HandCardMatchesAbilityBuff`
//     只跑卡面级 `CardCriteria.MatchesRawCard`（不读 friendlyUnits/enemyUnits）。原版 `FilterMethods__CheckIfMeetsCriteria.c:217-228`
//     比较被评牌与 `enchantingCard` 的 `isPlayer(+0x40)`：同侧须 `friendlyUnits(+0x14)!=0`、异侧须 `enemyUnits(+0x15)!=0`。
//
// ============================ 断言结构（OwnerAssertReporter，ownerprobe / Unity 同格式）============================
//   DATA                  live 卡/载荷事实（GOF53/SOR61/cbc/GSC45 的 limitedUses 等）
//   POS_LIVE_LIMITED      真卡 GOF53 / SOR61 经生产入口 `RuleCore.PlayCard`：初 4/3→2/1 → 打第一只（真扣 2）→ 第二只回原价 3(或3)、
//                         新进手牌不折 → 再打第二只真扣原价 3；非目标/敌方手牌不动；CostMod 带记录 Tag 且核销后清零
//   POS_COPY_ALIVE        记录未耗尽：己方新抽到的合格牌照样折价；敌方新抽到的合格牌不折（侧别闸也作用于进手牌补挂）
//   POS_CBC_SAME_SHAPE    cbc9d98e… Brood Progenitor 同形（−1 / EOT / pa10 / 1/1）经唯一原语复现 R1；含当刻新入手牌、EOT 盒
//   EDGE_EXPIRE_REMOVEAT  同一 EOT 载荷：回合结束到期 / 按下标 `RemoveHandEffectAt` 摘除两条消费者也同步清 CostMod
//   UNLIMITED_UNCHANGED   GSC45（+1 / 不限次 / pa20）真打出：敌方破坏牌 +1、新进仍 +1、敌方打出一张后记录仍在且余牌仍 +1；Tag 仍全 null
//   NEG_EXTERNAL_MODS     同实例上另挂两条非本原语 CostMod（untagged 与 `B03结构化费用`）：核销只撤本原语 Tag 的那条，其它两条原样在
//
// ⚠️ 仅 L1（ownerprobe net8 离屏）；不是 Unity 权威、不是 Player L2。⛔ 不改 truth/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B565_HandBuffUsesFix_Assert
{
    const string Tag = "B565HB";
    const string CbcId = "cbc9d98e39cc7fb4fa6f94c7e69bda18";

    // ── 夹具 ───────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B565_HERO0") }, new List<CardDef> { Hero("B565_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0;
        return ctx;
    }
    static int FreeSlot(BattleContext ctx, int p)
    {
        for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot && ctx.Players[p].Board[s] == null) return s;
        return -1;
    }
    static void Pump(BattleContext ctx) { RuleCore.PumpActionQueues(ctx); }
    static int Cost(BattleContext ctx, int owner, CardInstance inst) { return RuleCore.CostOf(ctx, owner, inst); }

    // ── 读数工具 ───────────────────────────────────────────────────────────────────────────
    static string Mods(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i]; if (i > 0) sb.Append(" | ");
            sb.Append("pin=").Append(m.HandInstanceId).Append(" d=").Append(m.Delta).Append(" exp=").Append(m.ExpireTurn).Append(" once=").Append(m.Once).Append(" tag=").Append(m.Tag ?? "null");
        }
        return "mods=" + ctx.CostMods.Count + " [" + sb + "]";
    }
    static string Recs(BattleContext ctx, int p)
    {
        var sb = new StringBuilder(); var recs = ctx.Players[p].HandEffectRecords;
        for (int i = 0; i < recs.Count; i++)
        {
            var r = recs[i]; if (i > 0) sb.Append(" | ");
            sb.Append("rid=").Append(r.RecordId).Append(" src=").Append(r.Source).Append(" spec=").Append(r.Spec != null ? ("bt" + r.Spec.BuffType + "/d" + r.Spec.CostChange + "/pa" + r.Spec.PlayersAffected + "/lim" + r.Spec.LimitedUses + "/n" + r.Spec.NumberOfUses) : "null")
              .Append(" uses=").Append(r.Uses == null ? "null" : ("L" + r.Uses.Limited + ":" + r.Uses.Left + "/" + r.Uses.Max)).Append(" exp=").Append(r.Expire).Append("/").Append(r.ExpireTurn);
        }
        return "recs" + p + "=" + recs.Count + " {" + sb + "}";
    }
    static string HandCosts(BattleContext ctx, int p)
    {
        var sb = new StringBuilder(); var h = ctx.Players[p].Hand;
        for (int i = 0; i < h.Count; i++) { var x = h[i]; if (i > 0) sb.Append(", "); sb.Append("#").Append(x.Id).Append(" ").Append(x.Card.Id).Append("(").Append(x.Card.Cost).Append("→").Append(Cost(ctx, p, x)).Append(") he=").Append(x.HandEffects.Count); }
        return "hand" + p + "[" + sb + "]";
    }
    static string CtxBrief(BattleContext ctx)
    {
        return HandCosts(ctx, 0) + " " + HandCosts(ctx, 1) + " " + Mods(ctx) + " " + Recs(ctx, 0) + " " + Recs(ctx, 1);
    }
    static bool Ours(CostMod m, int rid)
    {
        return m != null && rid > 0 && string.Equals(m.Tag, RuleCore.HandBuffCostTagPrefix + rid, StringComparison.Ordinal);
    }
    static int CountOursTagged(BattleContext ctx) { int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && !string.IsNullOrEmpty(m.Tag) && m.Tag.StartsWith(RuleCore.HandBuffCostTagPrefix, StringComparison.Ordinal)) n++; } return n; }
    static bool AllTagsNull(BattleContext ctx) { for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && ctx.CostMods[i].Tag != null) return false; return true; }
    /// <summary>ctx.CostMods 里由记录 rid 钉出、钉在 instId 上、Delta/Expire 符合的条数（且 Player==HandOf==owner、Key=="*"）。</summary>
    static int CountOwned(BattleContext ctx, int rid, int instId, int delta, int expire, int owner)
    {
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i]; if (!Ours(m, rid)) continue;
            if (m.HandInstanceId != instId || m.Delta != delta || m.ExpireTurn != expire || m.Player != owner || m.HandOf != owner || m.Key != "*" || m.Once) continue;
            n++;
        }
        return n;
    }
    static int CountPinned(BattleContext ctx, int instId)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && m.HandInstanceId == instId) n++; } return n;
    }
    static CardDatabase.AbilityBuffSpec FirstHandBuff(IReadOnlyList<CardDatabase.AbilityBuffSpec> rows, int ab, int lg)
    {
        if (rows == null) return null;
        for (int i = 0; i < rows.Count; i++) { var b = rows[i]; if (b != null && b.IsHandBuff && b.Ab == ab && b.Lg == lg) return b; }
        return null;
    }
    static string SpecBrief(CardDatabase.AbilityBuffSpec b)
    {
        if (b == null) return "null";
        var c = b.Criteria;
        return "ab" + b.Ab + "/lg" + b.Lg + " hand=" + b.IsHandBuff + " bt=" + b.BuffType + " d=" + b.CostChange + " pa=" + b.PlayersAffected + " lim=" + b.LimitedUses + "/" + b.NumberOfUses + " eot=" + b.UntilEndOfTurn
            + " crit=" + (c == null ? "null" : ("ta" + c.TargetsAffected + " kw" + c.KeywordFilter + " friendly" + c.FriendlyUnits + " enemy" + c.EnemyUnits + " minions" + c.IncludeMinions + " spells" + c.IncludeSpells));
    }

    // ==================================================================================================
    //  入口
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_LIVE_LIMITED", delegate { SectionPosLive(R, pool); });
            R.Section("POS_COPY_ALIVE", delegate { SectionPosCopyAlive(R, pool); });
            R.Section("POS_CBC_SAME_SHAPE", delegate { SectionPosCbc(R, pool); });
            R.Section("EDGE_EXPIRE_REMOVEAT", delegate { SectionEdgeExpireRemoveAt(R, pool); });
            R.Section("UNLIMITED_UNCHANGED", delegate { SectionUnlimited(R, pool); });
            R.Section("NEG_EXTERNAL_MODS", delegate { SectionNegExternal(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { RuleCore.ResetStructuredAtomRowComposerForTest(); }
        R.Finish();
    }

    // ==================================================================================================
    //  DATA：live 真卡与载荷（数字来自 cards_engine.json 现读，不在产品里硬编码卡号）
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gof = Get(pool, "GOF53"); var sor = Get(pool, "SOR61"); var cbc = Get(pool, CbcId); var gsc = Get(pool, "GSC45");
        var v4 = Get(pool, "ASH81"); var v3 = Get(pool, "ASH65"); var i4 = Get(pool, "ASH62"); var i3 = Get(pool, "AM12"); var tac = Get(pool, "AM47");
        R.Ok(gof != null && sor != null && cbc != null && gsc != null && v4 != null && v3 != null && i4 != null && i3 != null && tac != null,
            "DATA.pool.liveCardsPresent", "GOF53=" + (gof != null) + " SOR61=" + (sor != null) + " cbc=" + (cbc != null) + " GSC45=" + (gsc != null));
        if (gof == null || sor == null || cbc == null || gsc == null || v4 == null || v3 == null || i4 == null || i3 == null || tac == null) return;
        R.Ok(gof.Cost == 0 && sor.Cost == 0 && gsc.Cost == 5 && v4.Cost == 4 && v3.Cost == 3 && i4.Cost == 4 && i3.Cost == 3 && tac.Cost == 3,
            "DATA.printedCosts.fixtures", "GOF53=" + gof.Cost + " SOR61=" + sor.Cost + " GSC45=" + gsc.Cost + " ASH81=" + v4.Cost + " ASH65=" + v3.Cost + " ASH62=" + i4.Cost + " AM12=" + i3.Cost + " AM47=" + tac.Cost);

        var gb = FirstHandBuff(CardDatabase.AbilityBuffsOf(gof), 0, 0);
        bool gOk = gb != null && gb.BuffType == 2 && gb.CostChange == -2 && gb.PlayersAffected == 0 && gb.LimitedUses == 1 && gb.NumberOfUses == 1 && gb.UntilEndOfTurn == 0
            && gb.Criteria != null && gb.Criteria.TargetsAffected == 50 && gb.Criteria.KeywordFilter == 10 && gb.Criteria.FriendlyUnits == 1 && gb.Criteria.EnemyUnits == 0 && gb.Criteria.IncludeMinions == 1;
        R.Ok(gOk, "DATA.GOF53.handBuff.costMinus2.permanent.pa0.limitedUses1_numberOfUses1.vehicle.friendlyOnly", SpecBrief(gb));

        var sb = FirstHandBuff(CardDatabase.AbilityBuffsOf(sor), 0, 0);
        bool sOk = sb != null && sb.BuffType == 2 && sb.CostChange == -2 && sb.PlayersAffected == 0 && sb.LimitedUses == 1 && sb.NumberOfUses == 1 && sb.UntilEndOfTurn == 0
            && sb.Criteria != null && sb.Criteria.TargetsAffected == 50 && sb.Criteria.KeywordFilter == 5 && sb.Criteria.FriendlyUnits == 1 && sb.Criteria.EnemyUnits == 0 && sb.Criteria.IncludeMinions == 1;
        R.Ok(sOk, "DATA.SOR61.handBuff.costMinus2.permanent.pa0.limitedUses1_numberOfUses1.infantry.friendlyOnly", SpecBrief(sb));

        var cb = FirstHandBuff(CardDatabase.AbilityBuffsOf(cbc), 0, 1);
        bool cOk = cb != null && cb.BuffType == 2 && cb.CostChange == -1 && cb.UntilEndOfTurn == 1 && cb.PlayersAffected == 10 && cb.LimitedUses == 1 && cb.NumberOfUses == 1
            && cb.Criteria != null && cb.Criteria.TargetsAffected == 50 && cb.Criteria.KeywordFilter == 0 && cb.Criteria.FriendlyUnits == 1 && cb.Criteria.EnemyUnits == 0 && cb.Criteria.IncludeMinions == 1;
        R.Ok(cOk, "DATA.cbc.BroodProgenitor.handBuff.costMinus1.eot.pa10.limitedUses1_numberOfUses1.ownHandMinions", SpecBrief(cb));

        var ub = FirstHandBuff(CardDatabase.AbilityBuffsOf(gsc), 0, 1);
        bool uOk = ub != null && ub.BuffType == 2 && ub.CostChange == 1 && ub.UntilEndOfTurn == 0 && ub.PlayersAffected == 20 && ub.LimitedUses == 0 && ub.NumberOfUses == 0
            && ub.Criteria != null && ub.Criteria.TargetsAffected == 10 && ub.Criteria.EnemyUnits == 1 && ub.Criteria.FriendlyUnits == 0 && ub.Criteria.IncludeSpells == 1;
        R.Ok(uOk, "DATA.GSC45.UndergroundNetwork.handBuff.costPlus1.permanent.pa20.unlimited0_0.enemyHandSabotage", SpecBrief(ub));
    }

    // ==================================================================================================
    //  POS_LIVE_LIMITED：GOF53 / SOR61 真手牌自然 PlayCard
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // castId, 第一只(4 费), 第二只(3 费), 己方非目标(4 费), 敌方手牌里同条件合格牌, seed
        RunRealCarry(R, pool, "POS.GOF53", "GOF53", "ASH81", "ASH65", "ASH62", "ASH81", 515101);
        RunRealCarry(R, pool, "POS.SOR61", "SOR61", "ASH62", "AM12", "ASH81", "ASH62", 515102);
    }

    static void RunRealCarry(OwnerAssertReporter R, List<CardDef> pool, string tag, string castId, string firstId, string secondId, string offId, string enemyId, int seed)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var defA = Get(pool, firstId); var defB = Get(pool, secondId); var defOff = Get(pool, offId); var defTac = Get(pool, "AM47"); var defCast = Get(pool, castId); var defEnemy = Get(pool, enemyId);
        var a = ctx.NewInstance(defA); var b = ctx.NewInstance(defB); var off = ctx.NewInstance(defOff); var tac = ctx.NewInstance(defTac); var cast = ctx.NewInstance(defCast); var enemy = ctx.NewInstance(defEnemy);
        p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(off); p0.Hand.Add(tac); p0.Hand.Add(cast); p1.Hand.Add(enemy);
        var c = ctx.NewInstance(defA); p0.Deck.Clear(); p0.Deck.Add(c);
        int rng0 = ctx.RandomNumbersIndex;
        int uR0 = RuleCore.StructuredTacticUtilityRunsForTest, uS0 = RuleCore.StructuredTacticUtilityStepsForTest, uH0 = RuleCore.StructuredTacticUtilityHitsForTest, uHh0 = RuleCore.StructuredTacticUtilityHandBuffHitsForTest, uD0 = RuleCore.StructuredTacticUtilityDeclinedForTest, uDr0 = RuleCore.StructuredTacticUtilityDriftRejectsForTest;
        int e0 = p0.Energy; int land0; int idxCast = p0.Hand.IndexOf(cast);
        int code = RuleCore.PlayCard(ctx, 0, idxCast, -1, out land0, null); Pump(ctx);
        R.Ok(code == RuleCodes.OK && land0 == -1 && p0.Energy == e0 && !p0.Hand.Contains(cast) && p0.Board[0] == null && p0.Board[BoardSpec.WarlordSlot] != null,
            tag + ".cast.realPlayCard.ok.paid0.noUnitCreated", "code=" + code + " landed=" + land0 + " energy=" + p0.Energy + " " + CtxBrief(ctx));

        R.Ok(Cost(ctx, 0, a) == 2 && Cost(ctx, 0, b) == 1, tag + ".afterCast.ownEligible." + firstId + "4to2_" + secondId + "3to1", "a=" + Cost(ctx, 0, a) + " b=" + Cost(ctx, 0, b) + " e=" + p0.Energy);
        R.Ok(Cost(ctx, 0, off) == 4 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 0, a) == 2, tag + ".afterCast.nonTargetOwnUntouched.offAndTactic", "off(" + offId + ")=" + Cost(ctx, 0, off) + " tac(AM47)=" + Cost(ctx, 0, tac));
        R.Ok(Cost(ctx, 1, enemy) == 4 && enemy.HandEffects.Count == 0 && CountPinned(ctx, enemy.Id) == 0,
            tag + ".afterCast.enemyHandEligibleCarrierUntouched.R1bSideGate", "enemy(" + enemyId + ")#" + enemy.Id + " cost=" + Cost(ctx, 1, enemy) + " he=" + enemy.HandEffects.Count + " pinned=" + CountPinned(ctx, enemy.Id) + " " + CtxBrief(ctx));

        var recs = p0.HandEffectRecords; CardInstance.HandEffect rec = recs.Count == 1 ? recs[0] : null; int rid = rec != null ? rec.RecordId : -1;
        bool recOk = rec != null && rid > 0 && rec.Op == null && rec.Spec != null && rec.Spec.BuffType == 2 && rec.Spec.CostChange == -2 && rec.Spec.LimitedUses == 1 && rec.Spec.NumberOfUses == 1
            && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1 && rec.Expire == CardInstance.HandBuffExpiry.Never && rec.ExpireTurn == 0 && rec.CasterSide == 0;
        R.Ok(recOk, tag + ".afterCast.oneRecord.spec.pa0.uses1of1.left1.casterSide0", Recs(ctx, 0));
        R.Ok(rid > 0 && ctx.CostMods.Count == 2 && CountOwned(ctx, rid, a.Id, -2, -1, 0) == 1 && CountOwned(ctx, rid, b.Id, -2, -1, 0) == 1 && CountOursTagged(ctx) == 2 && CountPinned(ctx, a.Id) == 1 && CountPinned(ctx, b.Id) == 1,
            tag + ".afterCast.twoCostMods.deltaMinus2.expireMinus1.taggedWithRecordId.pinnedPerCopy", Mods(ctx) + " rid=" + rid);
        R.Ok(a.HandEffects.Count == 1 && b.HandEffects.Count == 1 && off.HandEffects.Count == 0 && tac.HandEffects.Count == 0 && ReferenceEquals(a.HandEffects.Count > 0 ? a.HandEffects[0] : null, rec) && ReferenceEquals(b.HandEffects.Count > 0 ? b.HandEffects[0] : null, rec),
            tag + ".afterCast.sharedRecordEntryOnBothEligibleCardsOnly", "a.he=" + a.HandEffects.Count + " b.he=" + b.HandEffects.Count + " off.he=" + off.HandEffects.Count + " tac.he=" + tac.HandEffects.Count);
        R.Ok(RuleCore.StructuredTacticUtilityRunsForTest - uR0 == 1 && RuleCore.StructuredTacticUtilityStepsForTest - uS0 == 1 && RuleCore.StructuredTacticUtilityHitsForTest - uH0 == 2 && RuleCore.StructuredTacticUtilityHandBuffHitsForTest - uHh0 == 2
            && RuleCore.StructuredTacticUtilityDeclinedForTest - uD0 == 0 && RuleCore.StructuredTacticUtilityDriftRejectsForTest - uDr0 == 0 && rng0 == ctx.RandomNumbersIndex,
            tag + ".afterCast.counters.runsPlus1_steps1_hits2_handBuffHits2_zeroRng", "runs+" + (RuleCore.StructuredTacticUtilityRunsForTest - uR0) + " steps+" + (RuleCore.StructuredTacticUtilityStepsForTest - uS0) + " hits+" + (RuleCore.StructuredTacticUtilityHitsForTest - uH0) + " hbHits+" + (RuleCore.StructuredTacticUtilityHandBuffHitsForTest - uHh0) + " rngΔ=" + (ctx.RandomNumbersIndex - rng0));

        // ---- 打出第一只合格部队：按折后 2 费真扣；次数 1→0，记录/条目/它钉出的 CostMod 同步消失 ----
        int idxA = p0.Hand.IndexOf(a); int slotA = FreeSlot(ctx, 0); int e1 = p0.Energy; int landA = -1;
        int codeA = RuleCore.PlayCard(ctx, 0, idxA, slotA, out landA, null); Pump(ctx);
        R.Ok(codeA == RuleCodes.OK && landA >= 0 && slotA >= 0 && p0.Board[landA] != null && p0.Board[landA].Instance == a && e1 - p0.Energy == 2,
            tag + ".playFirst.eligibleUnitPaidDiscounted2", "code=" + codeA + " slot=" + slotA + " landed=" + landA + " paid=" + (e1 - p0.Energy));
        R.Ok(Cost(ctx, 0, b) == 3 && Cost(ctx, 0, off) == 4 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4 && Cost(ctx, 0, a) == 4,
            tag + ".afterExhaustion.secondEligibleRestored3to3_printed.othersAndEnemyAtPrinted", "b=" + Cost(ctx, 0, b) + " off=" + Cost(ctx, 0, off) + " tac=" + Cost(ctx, 0, tac) + " enemy=" + Cost(ctx, 1, enemy) + " a(inst on board)=" + Cost(ctx, 0, a) + " e=" + p0.Energy);
        R.Ok(p0.HandEffectRecords.Count == 0 && a.HandEffects.Count == 0 && b.HandEffects.Count == 0 && ctx.CostMods.Count == 0 && CountOursTagged(ctx) == 0,
            tag + ".afterExhaustion.recordAndBoxRemoved.entriesGone.taggedCostModsSweptToZero", CtxBrief(ctx));

        // ---- 之后新入手牌：记录已摘 ⇒ 同条件新牌原价、身上无条目、不再被钉 ----
        int hb = p0.Hand.Count; RuleCore.Draw(ctx, 0); Pump(ctx);
        R.Ok(p0.Hand.Contains(c) && p0.Hand.Count == hb + 1 && c.HandEffects.Count == 0 && Cost(ctx, 0, c) == 4 && CountPinned(ctx, c.Id) == 0 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0,
            tag + ".afterExhaustion.newEligibleCardEnteringHand.notDiscounted.original4.noMod", "new#" + c.Id + " cost=" + Cost(ctx, 0, c) + " he=" + c.HandEffects.Count + " pinned=" + CountPinned(ctx, c.Id) + " b=" + Cost(ctx, 0, b) + " " + CtxBrief(ctx));

        // ---- 再打第二只：真按原价 3 费扣 ----
        int idxB = p0.Hand.IndexOf(b); int slotB = FreeSlot(ctx, 0); int e2 = p0.Energy; int landB = -1;
        int codeB = RuleCore.PlayCard(ctx, 0, idxB, slotB, out landB, null); Pump(ctx);
        R.Ok(codeB == RuleCodes.OK && landB >= 0 && p0.Board[landB] != null && p0.Board[landB].Instance == b && e2 - p0.Energy == 3 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0 && Cost(ctx, 0, c) == 4 && Cost(ctx, 0, off) == 4,
            tag + ".secondEligiblePlayed.paidOriginal3.notDiscounted.recordEmpty.modsEmpty", "code=" + codeB + " paid=" + (e2 - p0.Energy) + " energy=" + p0.Energy + " c=" + Cost(ctx, 0, c) + " off=" + Cost(ctx, 0, off) + " " + Mods(ctx));
    }

    // ==================================================================================================
    //  POS_COPY_ALIVE：记录未耗尽时，新进手牌的补挂（同侧吃、敌方不吃）
    // ==================================================================================================
    static void SectionPosCopyAlive(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var v = Get(pool, "ASH81"); var castDef = Get(pool, "GOF53");
        if (v == null || castDef == null) { R.Ok(false, "POS.COPY.setup", "missing"); return; }
        var ctx = Ctx(pool, 515103); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var a = ctx.NewInstance(v); var b = ctx.NewInstance(Get(pool, "ASH65")); var off = ctx.NewInstance(Get(pool, "ASH62")); var tac = ctx.NewInstance(Get(pool, "AM47")); var cast = ctx.NewInstance(castDef);
        p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(off); p0.Hand.Add(tac); p0.Hand.Add(cast);
        var ownNew = ctx.NewInstance(v); p0.Deck.Clear(); p0.Deck.Add(ownNew);
        var foeNew = ctx.NewInstance(v); p1.Deck.Clear(); p1.Deck.Add(foeNew);
        int land0; int code = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(cast), -1, out land0, null); Pump(ctx);
        var recs = p0.HandEffectRecords; int rid = recs.Count == 1 ? recs[0].RecordId : -1;
        R.Ok(code == RuleCodes.OK && Cost(ctx, 0, a) == 2 && Cost(ctx, 0, b) == 1 && rid > 0 && ctx.CostMods.Count == 2 && CountOursTagged(ctx) == 2, "POS.COPY.cast.baselineTwoDiscountedTwoTaggedMods", "code=" + code + " a=" + Cost(ctx, 0, a) + " b=" + Cost(ctx, 0, b) + " rid=" + rid + " " + Mods(ctx));

        RuleCore.Draw(ctx, 0); Pump(ctx);
        R.Ok(p0.Hand.Contains(ownNew) && ownNew.HandEffects.Count == 1 && ReferenceEquals(ownNew.HandEffects.Count > 0 ? ownNew.HandEffects[0] : null, recs.Count == 1 ? recs[0] : null) && Cost(ctx, 0, ownNew) == 2
            && CountOwned(ctx, rid, ownNew.Id, -2, -1, 0) == 1 && ctx.CostMods.Count == 3 && CountPinned(ctx, a.Id) == 1 && CountPinned(ctx, b.Id) == 1,
            "POS.COPY.ownDrawWhileAlive.newVehicleGetsRecordAndDiscount4to2.taggedModAdded", "ownNew#" + ownNew.Id + " cost=" + Cost(ctx, 0, ownNew) + " he=" + ownNew.HandEffects.Count + " " + Mods(ctx));

        int rngBeforeFoe = ctx.RandomNumbersIndex; ctx.Active = 1; RuleCore.Draw(ctx, 1); Pump(ctx); ctx.Active = 0;
        R.Ok(p1.Hand.Contains(foeNew) && foeNew.HandEffects.Count == 0 && Cost(ctx, 1, foeNew) == 4 && CountPinned(ctx, foeNew.Id) == 0 && ctx.CostMods.Count == 3 && CountOursTagged(ctx) == 3,
            "POS.COPY.enemyDrawWhileAlive.sameEligibleVehicle.notAttached.notDiscounted.CasterSideGateOnCopyPath", "foeNew#" + foeNew.Id + " cost=" + Cost(ctx, 1, foeNew) + " he=" + foeNew.HandEffects.Count + " pinned=" + CountPinned(ctx, foeNew.Id) + " rngΔ=" + (ctx.RandomNumbersIndex - rngBeforeFoe) + " " + CtxBrief(ctx));

        int e1 = p0.Energy; int slotA = FreeSlot(ctx, 0); int landA = -1;
        int codeA = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(a), slotA, out landA, null); Pump(ctx);
        R.Ok(codeA == RuleCodes.OK && e1 - p0.Energy == 2 && Cost(ctx, 0, b) == 3 && Cost(ctx, 0, ownNew) == 4 && Cost(ctx, 0, foeNew) == 4 && Cost(ctx, 0, off) == 4 && Cost(ctx, 0, tac) == 3
            && b.HandEffects.Count == 0 && ownNew.HandEffects.Count == 0 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0,
            "POS.COPY.afterFirstPlay.exhaustionSweepsPlayedPlusRemainingTwoMods.b_and_ownNew_restored4.recordGone", "paid=" + (e1 - p0.Energy) + " b=" + Cost(ctx, 0, b) + " ownNew=" + Cost(ctx, 0, ownNew) + " foeNew=" + Cost(ctx, 1, foeNew) + " off=" + Cost(ctx, 0, off) + " tac=" + Cost(ctx, 0, tac) + " " + CtxBrief(ctx));
    }

    // ==================================================================================================
    //  POS_CBC_SAME_SHAPE：cbc9d98e… Brood Progenitor 同形（唯一原语直入；R1 原样复现）
    // ==================================================================================================
    static void SectionPosCbc(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var cbc = Get(pool, CbcId); var defA = Get(pool, "ASH62"); var defB = Get(pool, "AM12"); var tacDef = Get(pool, "AM47"); var enemyDef = Get(pool, "ASH62");
        if (cbc == null || defA == null || defB == null || tacDef == null || enemyDef == null) { R.Ok(false, "POS.CBC.setup", "missing"); return; }
        var ctx = Ctx(pool, 515104); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var a = ctx.NewInstance(defA); var b = ctx.NewInstance(defB); var tac = ctx.NewInstance(tacDef); var enemy = ctx.NewInstance(enemyDef);
        p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(tac); p1.Hand.Add(enemy);
        R.Ok(Cost(ctx, 0, a) == 4 && Cost(ctx, 0, b) == 3 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4 && ctx.CostMods.Count == 0, "POS.CBC.before.printed4_3_3.enemyInfantry4", CtxBrief(ctx));

        int applied = RuleCore.RunHandBuffRowOfEnchantmentForTest(ctx, 0, cbc, 0, 1, "B565_CBC"); Pump(ctx);
        R.Ok(applied == 2 && Cost(ctx, 0, a) == 3 && Cost(ctx, 0, b) == 2 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4 && enemy.HandEffects.Count == 0 && CountPinned(ctx, enemy.Id) == 0,
            "POS.CBC.afterCast.ownMinions4to3_3to2.tacticUntouched.enemyOwnHandOfPa10Untouched", "applied=" + applied + " a=" + Cost(ctx, 0, a) + " b=" + Cost(ctx, 0, b) + " tac=" + Cost(ctx, 0, tac) + " enemy=" + Cost(ctx, 1, enemy) + " " + CtxBrief(ctx));
        var recs = p0.HandEffectRecords; CardInstance.HandEffect rec = recs.Count == 1 ? recs[0] : null; int rid = rec != null ? rec.RecordId : -1;
        bool recOk = rec != null && rid > 0 && rec.Op == null && rec.Spec != null && rec.Spec.BuffType == 2 && rec.Spec.CostChange == -1 && rec.Spec.LimitedUses == 1 && rec.Spec.NumberOfUses == 1 && rec.Spec.PlayersAffected == 10
            && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1 && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && rec.CasterSide == 0;
        R.Ok(recOk, "POS.CBC.afterCast.record.spec.costMinus1.eot.limited1of1.left1.expireEndOfTurn.casterSide0", Recs(ctx, 0));
        R.Ok(rid > 0 && ctx.CostMods.Count == 2 && CountOwned(ctx, rid, a.Id, -1, ctx.Turn, 0) == 1 && CountOwned(ctx, rid, b.Id, -1, ctx.Turn, 0) == 1 && CountOursTagged(ctx) == 2,
            "POS.CBC.afterCast.twoTaggedCostMods.deltaMinus1.expireThisTurn.pinnedPerCopy", Mods(ctx) + " rid=" + rid + " turn=" + ctx.Turn);

        // 记录未耗尽：当刻新进手牌的同条件牌照样折价并带同一个共享记录
        var c = ctx.NewInstance(defA); p0.Deck.Clear(); p0.Deck.Add(c); RuleCore.Draw(ctx, 0); Pump(ctx);
        R.Ok(p0.Hand.Contains(c) && c.HandEffects.Count == 1 && ReferenceEquals(c.HandEffects.Count > 0 ? c.HandEffects[0] : null, rec) && Cost(ctx, 0, c) == 3 && CountOwned(ctx, rid, c.Id, -1, ctx.Turn, 0) == 1 && ctx.CostMods.Count == 3,
            "POS.CBC.ownDrawWhileAlive.newInfantrySharesRecord.cost4to3.thirdTaggedMod", "new#" + c.Id + " cost=" + Cost(ctx, 0, c) + " he=" + c.HandEffects.Count + " " + Mods(ctx));

        // R1 复现点：打出第一只（按折后 3 扣）→ 次数盒 1→0、记录摘除 ⇒ 第二只 b 必须立刻回原价 3、新进的 c 回 4，三条按份 CostMod 清零
        int e1 = p0.Energy; int slotA = FreeSlot(ctx, 0); int landA = -1;
        int codeA = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(a), slotA, out landA, null); Pump(ctx);
        R.Ok(codeA == RuleCodes.OK && landA >= 0 && p0.Board[landA] != null && p0.Board[landA].Instance == a && e1 - p0.Energy == 3 && Cost(ctx, 0, a) == 4,
            "POS.CBC.playFirst.paidDiscounted3.first64.boardCostRestoredToPrinted4", "code=" + codeA + " paid=" + (e1 - p0.Energy) + " energy=" + p0.Energy + " aInstCost=" + Cost(ctx, 0, a));
        R.Ok(Cost(ctx, 0, b) == 3 && Cost(ctx, 0, c) == 4 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4,
            "POS.CBC.afterExhaustion.R1.secondCardRestoredToOriginal3.newCardRestored4", "b=" + Cost(ctx, 0, b) + " c=" + Cost(ctx, 0, c) + " tac=" + Cost(ctx, 0, tac) + " enemy=" + Cost(ctx, 1, enemy));
        R.Ok(p0.HandEffectRecords.Count == 0 && a.HandEffects.Count == 0 && b.HandEffects.Count == 0 && c.HandEffects.Count == 0 && ctx.CostMods.Count == 0 && CountOursTagged(ctx) == 0,
            "POS.CBC.afterExhaustion.boxExhausted1to0.recordGone.allEntriesGone.threeTaggedModsSwept", CtxBrief(ctx));

        // 第二只真按原价 3 扣（旧行为此处实扣 2）
        int e2 = p0.Energy; int slotB = FreeSlot(ctx, 0); int landB = -1;
        int codeB = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(b), slotB, out landB, null); Pump(ctx);
        R.Ok(codeB == RuleCodes.OK && landB >= 0 && p0.Board[landB] != null && p0.Board[landB].Instance == b && e2 - p0.Energy == 3 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0 && Cost(ctx, 0, c) == 4,
            "POS.CBC.secondPlayed.paidOriginal3.not2.recordEmpty.modsEmpty", "code=" + codeB + " paid=" + (e2 - p0.Energy) + " energy=" + p0.Energy + " c=" + Cost(ctx, 0, c) + " " + Mods(ctx));
    }

    // ==================================================================================================
    //  EDGE：同一 EOT 限次载荷的另两条消费者 —— 到期 ExpireHandBuffs / 按下标 RemoveHandEffectAt
    // ==================================================================================================
    static void SectionEdgeExpireRemoveAt(OwnerAssertReporter R, List<CardDef> pool)
    {
        var cbc = Get(pool, CbcId);
        if (cbc == null) { R.Ok(false, "EDGE.setup.cbc", "missing"); return; }

        // ① 到期：不打出任何手牌，EndTurn 那一趟到期清扫 ⇒ 记录/条目/Tagged CostMod 全撤，原价恢复
        RuleCore.ResetStructuredAtomRowComposerForTest();
        {
            var ctx = Ctx(pool, 515105); var p0 = ctx.Players[0];
            var a = ctx.NewInstance(Get(pool, "ASH62")); var b = ctx.NewInstance(Get(pool, "AM12")); var tac = ctx.NewInstance(Get(pool, "AM47")); var enemy = ctx.NewInstance(Get(pool, "ASH62"));
            p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(tac); ctx.Players[1].Hand.Add(enemy);
            int applied = RuleCore.RunHandBuffRowOfEnchantmentForTest(ctx, 0, cbc, 0, 1, "B565_EXP"); Pump(ctx);
            int rid = p0.HandEffectRecords.Count == 1 ? p0.HandEffectRecords[0].RecordId : -1;
            bool before = applied == 2 && Cost(ctx, 0, a) == 3 && Cost(ctx, 0, b) == 2 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4 && ctx.CostMods.Count == 2 && CountOwned(ctx, rid, a.Id, -1, ctx.Turn, 0) == 1 && CountOwned(ctx, rid, b.Id, -1, ctx.Turn, 0) == 1;
            R.Ok(before, "EDGE.expire.beforeEndTurn.costs3_2_3.enemy4.twoTaggedMods", "applied=" + applied + " rid=" + rid + " " + CtxBrief(ctx));
            RuleCore.EndTurn(ctx); Pump(ctx);
            R.Ok(Cost(ctx, 0, a) == 4 && Cost(ctx, 0, b) == 3 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 1, enemy) == 4 && a.HandEffects.Count == 0 && b.HandEffects.Count == 0 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0 && CountOursTagged(ctx) == 0,
                "EDGE.expire.endTurnSweep.recordGone.entriesGone.taggedCostModsGone.costsRestored4_3_3", "afterEndTurn turn=" + ctx.Turn + " active=" + ctx.Active + " " + CtxBrief(ctx));
            try { RuleCore.BeginTurn(ctx); Pump(ctx); } catch (Exception e) { R.Ok(false, "EDGE.expire.beginTurn.exception", e.GetType().Name + ": " + e.Message); }
            R.Ok(Cost(ctx, 0, a) == 4 && Cost(ctx, 0, b) == 3 && Cost(ctx, 0, tac) == 3 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0,
                "EDGE.expire.nextTurn.stillOriginal4_3.noModsResurrect", "turn=" + ctx.Turn + " active=" + ctx.Active + " " + CtxBrief(ctx));
        }

        // ② 按下标摘（限次档 → RemoveHandEffectFromHand）：同样按记录号撤 Tagged CostMod
        RuleCore.ResetStructuredAtomRowComposerForTest();
        {
            var ctx = Ctx(pool, 515106); var p0 = ctx.Players[0];
            var a = ctx.NewInstance(Get(pool, "ASH62")); var b = ctx.NewInstance(Get(pool, "AM12")); var tac = ctx.NewInstance(Get(pool, "AM47"));
            p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(tac);
            int applied = RuleCore.RunHandBuffRowOfEnchantmentForTest(ctx, 0, cbc, 0, 1, "B565_RMAT"); Pump(ctx);
            int rid = p0.HandEffectRecords.Count == 1 ? p0.HandEffectRecords[0].RecordId : -1;
            bool before = applied == 2 && Cost(ctx, 0, a) == 3 && Cost(ctx, 0, b) == 2 && ctx.CostMods.Count == 2 && CountOwned(ctx, rid, a.Id, -1, ctx.Turn, 0) == 1 && CountOwned(ctx, rid, b.Id, -1, ctx.Turn, 0) == 1;
            int n = RuleCore.RemoveHandEffectAt(ctx, 0, 0); Pump(ctx);
            R.Ok(before && n == 2 && Cost(ctx, 0, a) == 4 && Cost(ctx, 0, b) == 3 && Cost(ctx, 0, tac) == 3 && a.HandEffects.Count == 0 && b.HandEffects.Count == 0 && p0.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0,
                "EDGE.removeAtIndex.limitedRecord.removedBothCarriers.entriesGone.taggedCostModsGone.costsRestored", "before=" + before + " ret=" + n + " " + CtxBrief(ctx));
        }
    }

    // ==================================================================================================
    //  UNLIMITED_UNCHANGED：GSC45 Underground Network（+1 / 不限次 / pa20 敌方手牌破坏牌）真打出
    // ==================================================================================================
    static void SectionUnlimited(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var gscDef = Get(pool, "GSC45"); var sabDef1 = Get(pool, "68909cf02f472734ea391665e0d28e15"); var sabDef2 = Get(pool, "a7bb23355a30d344e9d2decf976d91e1");
        var sabDef3 = Get(pool, "334a32d196d46ed4387bf3740cce069b"); var eUnitDef = Get(pool, "ASH81"); var ownDef = Get(pool, "ASH62");
        if (gscDef == null || sabDef1 == null || sabDef2 == null || sabDef3 == null || eUnitDef == null || ownDef == null) { R.Ok(false, "UNLIM.setup.pool", "missing"); return; }
        var ctx = Ctx(pool, 515107); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var gsc = ctx.NewInstance(gscDef); var ownUnit = ctx.NewInstance(ownDef); var sab1 = ctx.NewInstance(sabDef1); var sab2 = ctx.NewInstance(sabDef2); var eUnit = ctx.NewInstance(eUnitDef);
        p0.Hand.Add(gsc); p0.Hand.Add(ownUnit); p1.Hand.Add(sab1); p1.Hand.Add(sab2); p1.Hand.Add(eUnit);
        R.Ok(Cost(ctx, 1, sab1) == sabDef1.Cost && Cost(ctx, 1, sab2) == sabDef2.Cost && Cost(ctx, 1, eUnit) == 4 && Cost(ctx, 0, ownUnit) == 4 && ctx.CostMods.Count == 0,
            "UNLIM.before.enemySabotageCardsAtPrintedNoMods", "sab1 printed=" + sabDef1.Cost + " sab2 printed=" + sabDef2.Cost + " eUnit=" + Cost(ctx, 1, eUnit) + " own=" + Cost(ctx, 0, ownUnit) + " " + CtxBrief(ctx));

        int e0 = p0.Energy; int land0; int code = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(gsc), -1, out land0, null); Pump(ctx);
        R.Ok(code == RuleCodes.OK && land0 == -1 && e0 - p0.Energy == 5 && !p0.Hand.Contains(gsc), "UNLIM.cast.realPlay.ok.paid5", "code=" + code + " paid=" + (e0 - p0.Energy) + " energy=" + p0.Energy + " " + CtxBrief(ctx));
        R.Ok(Cost(ctx, 1, sab1) == sabDef1.Cost + 1 && Cost(ctx, 1, sab2) == sabDef2.Cost + 1 && sab1.HandEffects.Count == 1 && sab2.HandEffects.Count == 1 && Cost(ctx, 1, eUnit) == 4 && eUnit.HandEffects.Count == 0 && Cost(ctx, 0, ownUnit) == 4 && ownUnit.HandEffects.Count == 0,
            "UNLIM.afterCast.enemySabotagePlus1.ownHandUntouched.enemyNonTargetUnitUntouched", "sab1 " + sabDef1.Cost + "→" + Cost(ctx, 1, sab1) + " sab2 " + sabDef2.Cost + "→" + Cost(ctx, 1, sab2) + " eUnit=" + Cost(ctx, 1, eUnit) + " own=" + Cost(ctx, 0, ownUnit));
        var recs = p1.HandEffectRecords; CardInstance.HandEffect rec = recs.Count == 1 ? recs[0] : null; int rid = rec != null ? rec.RecordId : -1;
        bool recOk = rec != null && rec.Op == null && rec.Spec != null && rec.Spec.BuffType == 2 && rec.Spec.CostChange == 1 && rec.Spec.PlayersAffected == 20 && rec.Spec.LimitedUses == 0 && rec.Spec.NumberOfUses == 0 && rec.Uses == null && rec.CasterSide == 0 && rec.Expire == CardInstance.HandBuffExpiry.Never;
        R.Ok(recOk, "UNLIM.afterCast.enemyRecord.unlimited.usesNull.casterSide0.specCostPlus1.pa20", Recs(ctx, 1));
        R.Ok(rid > 0 && ctx.CostMods.Count >= 2 && AllTagsNull(ctx) && CountOursTagged(ctx) == 0 && CountPinnedTaggedNull(ctx, sab1.Id, 1, -1, 1) == 1 && CountPinnedTaggedNull(ctx, sab2.Id, 1, -1, 1) == 1,
            "UNLIM.afterCast.costModsUntaggedAsBefore.noB115TagOnUnlimitedRecord", Mods(ctx) + " rid=" + rid);

        // 后进敌方手牌的同条件牌仍 +1
        var sab3 = ctx.NewInstance(sabDef3); p1.Deck.Clear(); p1.Deck.Add(sab3); ctx.Active = 1; RuleCore.Draw(ctx, 1); Pump(ctx);
        R.Ok(p1.Hand.Contains(sab3) && sab3.HandEffects.Count == 1 && ReferenceEquals(sab3.HandEffects.Count > 0 ? sab3.HandEffects[0] : null, rec) && Cost(ctx, 1, sab3) == sabDef3.Cost + 1 && p1.HandEffectRecords.Count == 1 && AllTagsNull(ctx),
            "UNLIM.enemyDraw.newSabotageStillPlus1.sharesUnlimitedRecord.untagged", "sab3 printed=" + sabDef3.Cost + " cost=" + Cost(ctx, 1, sab3) + " he=" + sab3.HandEffects.Count + " " + Recs(ctx, 1) + " " + Mods(ctx));

        // 敌方打出一张被加价的破坏牌：不限次 ⇒ 不核销、其余仍 +1；本原语不产生任何 Tagged CostMod
        int e1 = p1.Energy; int land1 = -1;
        int pc = RuleCore.PlayCard(ctx, 1, p1.Hand.IndexOf(sab1), -1, out land1, null); Pump(ctx);
        R.Ok(pc == RuleCodes.OK && e1 - p1.Energy == sabDef1.Cost + 1 && p1.HandEffectRecords.Count == 1 && ReferenceEquals(p1.HandEffectRecords.Count == 1 ? p1.HandEffectRecords[0] : null, rec) && rec.Uses == null
            && Cost(ctx, 1, sab2) == sabDef2.Cost + 1 && sab2.HandEffects.Count == 1 && Cost(ctx, 1, sab3) == sabDef3.Cost + 1 && sab3.HandEffects.Count == 1 && Cost(ctx, 1, eUnit) == 4 && AllTagsNull(ctx) && CountOursTagged(ctx) == 0,
            "UNLIM.enemyPlaysOneSabotage.paidIncreased.recordSurvivesOthersStillPlus1.noOursTag", "code=" + pc + " paid=" + (e1 - p1.Energy) + " sab2=" + Cost(ctx, 1, sab2) + " sab3=" + Cost(ctx, 1, sab3) + " eUnit=" + Cost(ctx, 1, eUnit) + " " + Recs(ctx, 1) + " " + Mods(ctx));
    }
    static int CountPinnedTaggedNull(BattleContext ctx, int instId, int delta, int expire, int owner)
    {
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i]; if (m == null || m.Tag != null) continue;
            if (m.HandInstanceId != instId || m.Delta != delta || m.ExpireTurn != expire || m.Player != owner || m.HandOf != owner || m.Key != "*" || m.Once) continue;
            n++;
        }
        return n;
    }

    // ==================================================================================================
    //  NEG_EXTERNAL_MODS：同实例上的其它来源 CostMod 不能被核销误删
    // ==================================================================================================
    static void SectionNegExternal(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var castDef = Get(pool, "GOF53"); var v4 = Get(pool, "ASH81"); var v3 = Get(pool, "ASH65"); var i4 = Get(pool, "ASH62"); var tacDef = Get(pool, "AM47");
        if (castDef == null || v4 == null || v3 == null || i4 == null || tacDef == null) { R.Ok(false, "NEG.EXT.setup", "missing"); return; }
        var ctx = Ctx(pool, 515108); var p0 = ctx.Players[0];
        var a = ctx.NewInstance(v4); var b = ctx.NewInstance(v3); var off = ctx.NewInstance(i4); var tac = ctx.NewInstance(tacDef); var cast = ctx.NewInstance(castDef);
        p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(off); p0.Hand.Add(tac); p0.Hand.Add(cast);
        int land0; int code = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(cast), -1, out land0, null); Pump(ctx);
        var recs = p0.HandEffectRecords; int rid = recs.Count == 1 ? recs[0].RecordId : -1;
        R.Ok(code == RuleCodes.OK && rid > 0 && Cost(ctx, 0, a) == 2 && Cost(ctx, 0, b) == 1 && ctx.CostMods.Count == 2 && CountOursTagged(ctx) == 2, "NEG.EXT.cast.baselineRidAndTwoOurs", "rid=" + rid + " a=" + Cost(ctx, 0, a) + " b=" + Cost(ctx, 0, b) + " " + Mods(ctx));

        // 在同一份 b 上另挂两条非本原语修正：一条 untagged（旧 lowercost 那种形状）、一条 B03 结构化费用。
        var extUntagged = new CostMod { Player = 0, HandOf = 0, Key = "*", HandInstanceId = b.Id, Delta = 1, ExpireTurn = -1 };
        var extB03 = new CostMod { Player = 0, HandOf = 0, Key = "*", HandInstanceId = b.Id, Delta = 1, ExpireTurn = -1, Tag = RuleCore.StructuredCostBuffTag };
        ctx.CostMods.Add(extUntagged); ctx.CostMods.Add(extB03);
        R.Ok(Cost(ctx, 0, b) == 3 && ctx.CostMods.Count == 4, "NEG.EXT.beforePlay.bPriced3minus2plus1plus1equals3.threeSourcesOnSameInstance", "b=" + Cost(ctx, 0, b) + " " + Mods(ctx));

        int e1 = p0.Energy; int slotA = FreeSlot(ctx, 0); int landA = -1;
        int codeA = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(a), slotA, out landA, null); Pump(ctx);
        bool keepU = ctx.CostMods.Contains(extUntagged), keepB = ctx.CostMods.Contains(extB03);
        R.Ok(codeA == RuleCodes.OK && e1 - p0.Energy == 2 && p0.HandEffectRecords.Count == 0 && b.HandEffects.Count == 0 && CountOursTagged(ctx) == 0 && ctx.CostMods.Count == 2 && keepU && keepB
            && Cost(ctx, 0, b) == 5 && Cost(ctx, 0, off) == 4 && Cost(ctx, 0, tac) == 3 && Cost(ctx, 0, a) == 4,
            "NEG.EXT.afterExhaustion.onlyOurRecordTaggedModsRemoved.externalUntaggedAndB03SurviveOnSameInstance", "paid=" + (e1 - p0.Energy) + " extUntaggedStill=" + keepU + " extB03Still=" + keepB + " b=" + Cost(ctx, 0, b) + " off=" + Cost(ctx, 0, off) + " tac=" + Cost(ctx, 0, tac) + " " + CtxBrief(ctx));
    }
}
