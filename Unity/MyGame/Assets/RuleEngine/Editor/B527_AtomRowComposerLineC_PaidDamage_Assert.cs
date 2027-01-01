// B527_AtomRowComposerLineC_PaidDamage_Assert.cs — 会话507 · 线 C「付费触发帧第二档」Editor 断言（TAG [B527AROWCD]）
//
// 被测（Core/StructuredAbility_AtomComposer_LineC_Targets.cs 新建 / LineA_RowAtoms.cs 仅 LineAFixedDamageHandler / LineC_PaidFrames.cs 行白名单 / V24_LineC.cs 槽追加注册）：
//   · SOR12 Retributor：truth ab0 trigger605 tv=1；单行 ca10 ta10{enemyUnits=1,includeMinions=1,maxTargets=1}，damage 固定 3 Normal vo0。
//       信仰≥1（门槛不扣）→ 共享 ResolveUnitTargets（ta10 敌方存活非残骸随从池 · maxTargets 随机裁剪 CommitRandom=true → ctx.GetRandomInt(0,pool.Count) 无放回抽 1）→ 唯一原语 Hurt 固定 3 Normal。
//   · SOR36 Exorcist：truth ab0 trigger605 tv=8；单行 ca10 ta10{enemyUnits=1,includeHero=1,includeMinions=1,includeRemnants=1}，damage 固定 5 Normal vo0。
//       信仰≥8（门槛不扣）→ 共享 ResolveUnitTargets（ta10 敌方全池：存活督军+随从+残骸，按 PlayOrder 稳定序，不裁剪零 RNG）→ 逐目标唯一原语 Hurt 固定 5 Normal。
//   · 两张均 paid-only 单位卡、无正文兄弟；整卡 8 卡 11 行中的第 7/8 卡（会话506 首波 6 卡 9 行 + 本波 2 卡 2 行）。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard → 部署链 ResolveFaithAbility → FaithAbilityDeferred → LineCPaidTryExecuteFaith（非 ForTest 直调）；
//       负例 = 直调同一执行体 RuleCore.LineCPaidTryExecuteForTest + truth 逐叶突变（finally 还原）；运行期漂移 = CardDef.TriggerAbilityIndices 字段突变（finally 还原）。
//       仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。Unity/Player 由主对话合并后实跑裁定。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;
using LineCPaidSnapshot = RuleEngine.RuleCore.LineCPaidSnapshot;
using LineCPaidAbilitySnapshot = RuleEngine.RuleCore.LineCPaidAbilitySnapshot;

public static class B527_AtomRowComposerLineC_PaidDamage_Assert
{
    const string Tag = "B527AROWCD";
    const string KFixed = "LineA.FixedDamage";
    const string F605 = "trigger605_faith";
    const string Shape12 = "ta10_enemy_random_crop";
    const string Shape36 = "ta10_allfiltered_clean";

    static readonly string[] Whole6 = { "SOR7", "SOR19", "SOR9", "ASH12", "ASH24", "ASH34" };
    static readonly string[] Whole8 = { "SOR7", "SOR19", "SOR9", "ASH12", "ASH24", "ASH34", "SOR12", "SOR36" };
    static readonly string[] Slice4 = { "SOR23", "SOR67", "SOR71", "SOR38" };
    static readonly string[] Old10 = { "ASH33", "ASH35", "ASH65", "ASH67", "ASH77", "ASH83", "ASH8", "ASH14", "ASH20", "ASH32" };
    // 会话507 主对话合并适配：并行线 W1 休眠残块策略闭合 UM54 ⇒ v23 战术正文只读门全集为 s506 的 9 卡 + UM54 = 10 卡；线 C 两新付费卡仍不在其中。
    // 会话508 最小原位适配：线 B 新增 ta90 适配器后 SOR46（AddTrait/AddTrait）由 v23 整卡自然认领 ⇒ 期望 10→11 卡（+SOR46）。
    // 会话509 最小原位适配（四线合并实测）：11→16 卡。+ASH39/+DA41/+DA59，以及 Destroy 与 ta110/ca60 同时合入后才闭合的隐藏 24fcaf45…(Destroy/Stun) 与 DA58(Destroy/BuffMana×2)。仍精确硬钉。
    // 会话511 最小原位适配（Wave4 合并世界实测）：v23 正文自然认领 16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）。
    // 线 C 付费帧两张新付费卡（SOR12/SOR36）仍不在其中；数组更名 V23Baseline9→V23Baseline20（旧名是 s506 时点残留，内容早已随各会话更新）。仍精确硬钉。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…/SAU46/e59ac9e4…）。线 C 付费帧两张新付费卡仍不在其中；数组更名 V23Baseline20→V23Baseline23。仍精确硬钉。
    // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡；数组更名 V23Baseline23→V23Baseline50。仍精确硬钉。
    // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：50→55 卡；数组更名 V23Baseline50→V23Baseline55。新增 5 张：SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange）；原 50 卡 kinds/归属逐字不变；8901e35c… 多 ability 让路旧路不再认领，线 C 付费卡仍不在其中。仍精确硬钉。
    // 会话515 最小原位适配（buffothers3 合入实测）：自然认领 55→58 卡（+461354d9…/55b8e3d2…/GOF36，均 BuffOthers3.*）；数组更名 V23Baseline55→V23Baseline58。
    static readonly string[] V23Baseline76 = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
    /// <summary>相邻普通战术（truth 含 ca10 ta10 似形）：新适配器/放宽后的 FixedDamage 均不得让 v23 正文只读门新认领它们。</summary>
    // 会话514 最小原位适配：原首项 GOF99 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当整卡认领（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait，正例见 B562），不再属"未被认领的相邻战术"；原位换仍未收编的真卡 SOR31（B526 拒认环实测 gate=false 快照空），其余 BL58/AM57/UM38 不变，逐卡断言数仍 4。
    static readonly string[] AdjacentTacticsStayUnclaimed = { "SOR31", "BL58", "AM57", "UM38" };

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  夹具 / 读数（同 B524 口径）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0, null, subtype: "Warlord"); }
    static CardDef Unit(string id, string name, int cost, int attack, int health, int ranged = 0, int armour = 0)
    {
        return new CardDef(id, name, "unit", "", "common", "Test", cost, attack, health, ranged, armour: armour);
    }

    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B527_HERO0") }, new List<CardDef> { Hero("B527_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Hand.Clear(); ps.Deck.Clear(); ps.Discard.Clear(); ps.Energy = 30; ps.MaxEnergy = 30; ps.Faith = 0; ps.SpiritStones = 0;
        }
        var blank = new CardDef("B527_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        return ctx;
    }

    /// <summary>已在场单位（不触发部署/605）。WarlordSlot 留给督军，不覆盖。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u;
        return u;
    }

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

    /// <summary>旧计数（内置 v23 九计数 + 旧结构化 owner + 线 C 自有计数不在此）：正负例一律零增量。</summary>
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

    sealed class USnap
    {
        public int Atk, Rng, Arm, Hp, Max, Temp, Traits, KwCount; public bool Alive, Rem;
        public static USnap Of(UnitState u)
        {
            if (u == null) return new USnap { Atk = -999, Rng = -999, Arm = -999, Hp = -999, Max = -999, Temp = -999, Traits = -999, KwCount = -999 };
            return new USnap { Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Temp = u.TempBuffs == null ? -1 : u.TempBuffs.Count, Traits = u.TraitEffects == null ? -1 : u.TraitEffects.Count, KwCount = u.Keywords == null ? -1 : u.Keywords.Count, Alive = u.IsAlive, Rem = u.IsRemnant };
        }
        public bool Same(USnap o) { return Atk == o.Atk && Rng == o.Rng && Arm == o.Arm && Hp == o.Hp && Max == o.Max && Temp == o.Temp && Traits == o.Traits && KwCount == o.KwCount && Alive == o.Alive && Rem == o.Rem; }
        public string Text() { return "atk=" + Atk + " rng=" + Rng + " arm=" + Arm + " hp=" + Hp + "/" + Max + " alive=" + Alive + " rem=" + Rem + " temp=" + Temp + " traitRecs=" + Traits + " kwCount=" + KwCount; }
    }
    static int TempN(UnitState u) { return u == null || u.TempBuffs == null ? -1 : u.TempBuffs.Count; }
    static bool BoardHas(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null) return false;
        var b = ctx.Players[p].Board;
        for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
        return false;
    }
    static int BoardNonEmpty(BattleContext ctx, int p) { int n = 0; for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[p].Board[s] != null) n++; return n; }
    static int DeadRemnantN(BattleContext ctx)
    {
        int n = 0; if (ctx == null || ctx.DeadUnits == null) return n;
        for (int i = 0; i < ctx.DeadUnits.Count; i++) { var d = ctx.DeadUnits[i]; if (d != null && d.IsRemnant) n++; }
        return n;
    }

    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0; if (ctx == null || ctx.Events == null) return n;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static int IndexOfLog(BattleContext ctx, string needle)
    {
        if (ctx == null || ctx.Events == null) return -1;
        for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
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
    //  世界夹具：SOR36（敌方督军+4普通随从含1残骸? 主景：督军+3普通随从(含1带甲)+1残骸+1额外普通随从+友方1）
    //            SOR12（敌方督军+3不同血随从+1残骸+友方1；敌督军/残骸/友方均不得被选中）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    sealed class World { public BattleContext Ctx; public UnitState Hero0, Hero1, EA, EB, EC, ER, EOther, Friend; public int Cursor0; }

    /// <summary>SOR36 主景（同 B527_obs）：敌 0:PlainGuy hp8、1:SmallGuy hp5、2:ArmGuy hp8 armour2、3:RemGuy hp1 残骸、5:OtherGuy hp8；友 0:FriendGuy hp6。</summary>
    static World BuildSor36World(List<CardDef> pool, int seed, int faith)
    {
        var w = new World(); var ctx = NewCtx(pool, seed); w.Ctx = ctx; var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = faith; ps.SpiritStones = 7; es.Faith = 3; es.SpiritStones = 4; es.Energy = 17; es.MaxEnergy = 17;
        w.Hero0 = ps.Board[BoardSpec.WarlordSlot]; w.Hero1 = es.Board[BoardSpec.WarlordSlot];
        w.EA = PlaceReady(ctx, 1, 0, Unit("B527_PLAIN8", "PlainGuy", 1, 1, 8));
        w.EB = PlaceReady(ctx, 1, 1, Unit("B527_SMALL5", "SmallGuy", 1, 1, 5));
        w.EC = PlaceReady(ctx, 1, 2, Unit("B527_ARM8", "ArmGuy", 1, 1, 8, 0, 2));
        w.ER = PlaceReady(ctx, 1, 3, Unit("B527_REM1", "RemGuy", 1, 1, 1)); if (w.ER != null) w.ER.IsRemnant = true;
        w.EOther = PlaceReady(ctx, 1, 5, Unit("B527_OTHER8", "OtherGuy", 1, 1, 8));
        w.Friend = PlaceReady(ctx, 0, 0, Unit("B527_FR6", "FriendGuy", 1, 1, 6));
        w.Cursor0 = ctx.RandomNumbersIndex;
        return w;
    }

    /// <summary>SOR12 主景：敌 0:AlphaGuy hp9、1:BetaGuy hp7、2:GammaGuy hp5、3:RemGuy hp1 残骸；友 0:FriendGuy hp6。</summary>
    static World BuildSor12World(List<CardDef> pool, int seed, int faith)
    {
        var w = new World(); var ctx = NewCtx(pool, seed); w.Ctx = ctx; var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = faith; ps.SpiritStones = 7; es.Faith = 2; es.SpiritStones = 3; es.Energy = 17; es.MaxEnergy = 17;
        w.Hero0 = ps.Board[BoardSpec.WarlordSlot]; w.Hero1 = es.Board[BoardSpec.WarlordSlot];
        w.EA = PlaceReady(ctx, 1, 0, Unit("B527_A9", "AlphaGuy", 1, 1, 9));
        w.EB = PlaceReady(ctx, 1, 1, Unit("B527_B7", "BetaGuy", 1, 1, 7));
        w.EC = PlaceReady(ctx, 1, 2, Unit("B527_C5", "GammaGuy", 1, 1, 5));
        w.ER = PlaceReady(ctx, 1, 3, Unit("B527_R1", "RemGuy", 1, 1, 1)); if (w.ER != null) w.ER.IsRemnant = true;
        w.EOther = null;
        w.Friend = PlaceReady(ctx, 0, 0, Unit("B527_FR6", "FriendGuy", 1, 1, 6));
        w.Cursor0 = ctx.RandomNumbersIndex;
        return w;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 1 · DATA：全池认领面 / 快照 / 旧 owner / 旧 v23 只读门零漂移
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SnapEq(OwnerAssertReporter R, LineCPaidSnapshot s, string name, string frame, string resource, int kind, bool pay, int abilityCount, int rowCount)
    {
        bool ok = s != null && s.FrameKey == frame && s.Resource == resource && s.TriggerKind == kind && s.RequiresPayment == pay && s.AbilityCount == abilityCount && s.RowCount == rowCount
            && s.Abilities != null && s.Abilities.Length == abilityCount && s.RowKind != null && s.RowKind.Length == rowCount;
        R.Ok(ok, name + ".snapshot.header", s == null ? "null" : "frame=" + s.FrameKey + " res=" + s.Resource + " kind=" + s.TriggerKind + " pay=" + s.RequiresPayment + " abilities=" + s.AbilityCount + " rows=" + s.RowCount);
    }
    static void SnapAbility(OwnerAssertReporter R, LineCPaidSnapshot s, int k, string name, int ai, int tv, int logicCount)
    {
        var a = s != null && s.Abilities != null && k >= 0 && k < s.Abilities.Length ? s.Abilities[k] : null;
        R.Ok(a != null && a.AbilityIndex == ai && a.TriggerValue == tv && a.LogicCount == logicCount, name + ".ability[" + k + "]", a == null ? "null" : "ab=" + a.AbilityIndex + " tv=" + a.TriggerValue + " logic=" + a.LogicCount);
    }
    static void SnapFixedRow(OwnerAssertReporter R, LineCPaidSnapshot s, int k, string name, int ai, int li, int ta, string shape)
    {
        var a = s != null && s.Abilities != null && k >= 0 && k < s.Abilities.Length ? s.Abilities[k] : null;
        bool ok = a != null && a.RowAbilityIndex != null && a.RowAbilityIndex.Length == 1 && a.RowAbilityIndex[0] == ai && a.RowLogicIndex[0] == li && a.RowCa[0] == 10 && a.RowTa[0] == ta
            && a.RowBuffType[0] == 0 && a.RowKind[0] == KFixed && a.RowExpiry[0] == 0 && a.RowTraitNumber[0] == 0 && a.RowTraitValue[0] == 0 && a.RowTraitKey[0] == null && a.RowTargetShape[0] == shape;
        R.Ok(ok, name + ".row[" + k + "]", a == null ? "null" : "(" + a.RowAbilityIndex[0] + "," + a.RowLogicIndex[0] + ") ca" + a.RowCa[0] + " " + a.RowKind[0] + " ta" + a.RowTa[0] + " bt" + a.RowBuffType[0] + " exp" + a.RowExpiry[0] + " trait" + a.RowTraitNumber[0] + "=" + a.RowTraitValue[0] + " key=" + (a.RowTraitKey[0] ?? "null") + " shape=" + a.RowTargetShape[0]);
    }

    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var claimed = new List<string>(); var detail = new StringBuilder();
        int totAb = 0, totRows = 0, wholeCards = 0, wholeAb = 0, wholeRows = 0, sliceCards = 0, sliceAb = 0, sliceRows = 0;
        var wholeBad = new List<string>(); var sliceBad = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.LineCPaidFrameOwnsForTest(c)) continue;
            claimed.Add(c.Id);
            var s = RuleCore.LineCPaidFrameSnapshotForTest(c);
            int ab = s != null ? s.AbilityCount : -1, rows = s != null ? s.RowCount : -1;
            if (s != null) { totAb += ab; totRows += rows; }
            detail.Append(c.Id).Append('[').Append(s == null ? "null" : s.FrameKey + "/ab" + ab + "/rows" + rows).Append("] ");
            bool isWhole = Array.IndexOf(Whole8, c.Id) >= 0, isSlice = Array.IndexOf(Slice4, c.Id) >= 0;
            if (isWhole) { wholeCards++; wholeAb += ab; wholeRows += rows; if (s == null) wholeBad.Add(c.Id); }
            else if (isSlice) { sliceCards++; sliceAb += ab; sliceRows += rows; if (s == null) sliceBad.Add(c.Id); }
            else wholeBad.Add(c.Id + "(unexpected)");
        }
        claimed.Sort(StringComparer.Ordinal);
        var expect = new List<string>(); expect.AddRange(Whole8); expect.AddRange(Slice4); expect.Sort(StringComparer.Ordinal);
        R.Ok(claimed.Count == 12 && string.Join(",", claimed.ToArray()) == string.Join(",", expect.ToArray()), "data.claimSet.exact12.whole8+slices4", "n=" + claimed.Count + " ids=" + string.Join(",", claimed.ToArray()) + " detail=" + detail);
        R.Ok(totAb == 14 && totRows == 18, "data.claimSurface.totals.abilities14.rows18", "abilities=" + totAb + " rows=" + totRows);
        R.Ok(wholeCards == 8 && wholeAb == 8 && wholeRows == 11 && wholeBad.Count == 0, "data.whole8.closedCandidates.cards8.abilities8.rows11", "cards=" + wholeCards + " abilities=" + wholeAb + " rows=" + wholeRows + " bad=[" + string.Join(",", wholeBad.ToArray()) + "]");
        R.Ok(sliceCards == 4 && sliceAb == 6 && sliceRows == 7 && sliceBad.Count == 0, "data.slices4.stillClaimedOnlyAsRunTimeProgress.cards4.abilities6.rows7", "cards=" + sliceCards + " abilities=" + sliceAb + " rows=" + sliceRows + " bad=[" + string.Join(",", sliceBad.ToArray()) + "]");

        // 旧 R2/GSB 十张 600：线 C 不认领（旧 owner 表仍在；自然出牌回归见 B524，本文件不重复）
        var oldOwned = new List<string>(); foreach (var id in Old10) { var c = Get(pool, id); if (c == null || RuleCore.LineCPaidFrameOwnsForTest(c) || RuleCore.LineCPaidFrameSnapshotForTest(c) != null) oldOwned.Add(id); }
        R.Ok(oldOwned.Count == 0, "reg.oldR2Gsb10.notOwnedByLineC", "bad=[" + string.Join(",", oldOwned.ToArray()) + "]");

        // 带 trigger600/605 的战术（cardType20）：全池 27 张全部仍非线 C 成员（C1-b 不做战术付费行；第二档仅单位）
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
        R.Ok(tacPaid == 27 && tacOwned.Count == 0, "reg.paidTactics27.allNotMine.zeroNew", "paidTacticsWith600or605=" + tacPaid + " owned=" + tacOwned.Count + " [" + string.Join(",", tacOwned.ToArray()) + "]");

        // v23 战术正文只读门：全池自然认领集合逐字等于会话515 合并世界的 58 卡（V23Baseline58，含 buffothers3 新帧三张）；付费帧/新适配器不增加也不减少该集合，线 C 付费卡不在其中。
        var v23 = new List<string>();
        for (int i = 0; i < pool.Count; i++) { var c = pool[i]; if (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) v23.Add(c.Id); }
        v23.Sort(StringComparer.Ordinal);
        var exp23 = new List<string>(V23Baseline76); exp23.Sort(StringComparer.Ordinal);
        R.Ok(v23.Count == 76 && string.Join(",", v23.ToArray()) == string.Join(",", exp23.ToArray()), "reg.v23TacticBodyReadOnlyGate.s515merge58Cards.exactFiftyEight", "n=" + v23.Count + " ids=" + string.Join(",", v23.ToArray()));
        foreach (var id in AdjacentTacticsStayUnclaimed)
        {
            var c = Get(pool, id); var ts = c != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(c) : null;
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && ts != null && ts.Length == 0, "reg.adjacentTactic." + id + ".notNewlyClaimedByV23", c == null ? "missing" : "owns=" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) + " snaps=" + (ts == null ? -1 : ts.Length));
        }

        // 快照逐格：SOR12（tv1 · ca10 ta10 · LineA.FixedDamage · ta10_enemy_random_crop）
        var s12 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR12"));
        SnapEq(R, s12, "data.snap.SOR12", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s12, 0, "data.snap.SOR12", 0, 1, 1);
        SnapFixedRow(R, s12, 0, "data.snap.SOR12", 0, 0, 10, Shape12);
        // 快照逐格：SOR36（tv8 · ca10 ta10 · LineA.FixedDamage · ta10_allfiltered_clean）
        var s36 = RuleCore.LineCPaidFrameSnapshotForTest(Get(pool, "SOR36"));
        SnapEq(R, s36, "data.snap.SOR36", F605, "faith", 605, false, 1, 1);
        SnapAbility(R, s36, 0, "data.snap.SOR36", 0, 8, 1);
        SnapFixedRow(R, s36, 0, "data.snap.SOR36", 0, 0, 10, Shape36);
        R.Ok(LcAllZero(Lc.Now()), "data.pureGate.noCounters", "lc=" + Lc.Now().Text());
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 2 · POS SOR36：真手牌自然出牌（Faith 8 / 10 两档）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void Sor36Case(OwnerAssertReporter R, List<CardDef> pool, string tag, int seed, int faith)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR36");
        var w = BuildSor36World(pool, seed, faith); var ctx = w.Ctx; var ps = ctx.Players[0]; var es = ctx.Players[1];
        int hero0Hp = w.Hero0.Health, hero1Hp = w.Hero1.Health;
        int hand0 = ps.Hand.Count, deck0 = ps.Deck.Count, ehand0 = es.Hand.Count, edeck0 = es.Deck.Count;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now();
        string pfx = "pos.SOR36." + tag;

        R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR36" && u.IsAlive && u.Attack == 7 && u.RangedAttack == 10 && u.Armor == 1 && u.Health == 10 && u.MaxHealth == 10 && TempN(u) == 0,
            pfx + ".naturalPlay.OK.landedSlot5.exorcistBaseStats7/10/1/10to10", "code=" + code + " landed=" + landed + " " + (u == null ? "null" : USnap.Of(u).Text()));
        R.Ok(w.Hero1.Health == hero1Hp - 5 && w.Hero1.IsAlive && ReferenceEquals(es.Board[BoardSpec.WarlordSlot], w.Hero1),
            pfx + ".enemyWarlord.takes5Normal.(hp" + hero1Hp + "to" + (hero1Hp - 5) + ").alive", "hero=" + USnap.Of(w.Hero1).Text());
        R.Ok(w.EA.Health == 3 && w.EA.IsAlive && w.EA.MaxHealth == 8 && BoardHas(ctx, 1, w.EA),
            pfx + ".enemyMinion.PlainGuy.hp8to3.-5Normal.aliveOnBoard", USnap.Of(w.EA).Text());
        R.Ok(w.EB.Health == 0 && !w.EB.IsAlive && !BoardHas(ctx, 1, w.EB),
            pfx + ".enemyMinion.SmallGuy.hp5to0.deadRemovedFromBoard", USnap.Of(w.EB).Text());
        R.Ok(w.EC.Health == 5 && w.EC.IsAlive && w.EC.Armor == 2 && w.EC.MaxHealth == 8 && BoardHas(ctx, 1, w.EC),
            pfx + ".enemyMinion.ArmGuy.armour2Absorbs2.actual3.hp8to5.armourKept2.alive", USnap.Of(w.EC).Text());
        R.Ok(w.ER.IsRemnant && w.ER.Health == -4 && !w.ER.IsAlive && !BoardHas(ctx, 1, w.ER),
            pfx + ".enemyRemnant.RemGuy.takesFull5NoArmour.hp1toMinus4.destroyedRemovedFromBoard.remFlagKept", USnap.Of(w.ER).Text());
        R.Ok(w.EOther.Health == 3 && w.EOther.IsAlive && BoardHas(ctx, 1, w.EOther),
            pfx + ".enemyMinion.OtherGuy.hp8to3.-5Normal.aliveOnBoard", USnap.Of(w.EOther).Text());
        R.Ok(w.Hero0.Health == hero0Hp && w.Friend.Health == 6 && w.Friend.IsAlive && BoardHas(ctx, 0, w.Friend) && BoardHas(ctx, 0, w.Hero0) && BoardHas(ctx, 0, u),
            pfx + ".friendlyUnitsAndOwnWarlord.untouched.friendlyFireNone", "hero0=" + USnap.Of(w.Hero0).Text() + " friend=" + USnap.Of(w.Friend).Text());
        R.Ok(BoardNonEmpty(ctx, 1) == 4 && BoardNonEmpty(ctx, 0) == 3, pfx + ".boardCounts.enemy4alive(hero+3minions).own3(hero+friend+exorcist)", "enemy=" + BoardNonEmpty(ctx, 1) + " own=" + BoardNonEmpty(ctx, 0));
        R.Ok(ctx.DeadUnits != null && ctx.DeadUnits.Count == 2 && DeadRemnantN(ctx) == 1, pfx + ".deadUnits.count2(onePlain+oneRemnant)", "dead=" + (ctx.DeadUnits == null ? -1 : ctx.DeadUnits.Count) + " deadRemnants=" + DeadRemnantN(ctx));

        R.Ok(ps.Faith == faith && ps.SpiritStones == 7 && ps.Energy == 30 - card.Cost && ps.Energy == 20 && ps.MaxEnergy == 30,
            pfx + ".resources.faith" + faith + "to" + faith + "(thresholdNotDeducted).stones7.energy30to20(cost10)", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy);
        R.Ok(es.Faith == 3 && es.SpiritStones == 4 && es.Energy == 17 && es.MaxEnergy == 17, pfx + ".enemyResources.untouched", "faith=" + es.Faith + " stones=" + es.SpiritStones + " energy=" + es.Energy);
        R.Ok(ps.Hand.Count == hand0 && ps.Deck.Count == deck0 && es.Hand.Count == ehand0 && es.Deck.Count == edeck0,
            pfx + ".handsAndDecks.unchanged(cardsNotDrawnOrDiscardedByThisFrame)", "ownHand " + hand0 + "->" + ps.Hand.Count + " ownDeck " + deck0 + "->" + ps.Deck.Count + " enemyHand " + ehand0 + "->" + es.Hand.Count + " enemyDeck " + edeck0 + "->" + es.Deck.Count);
        R.Ok(ctx.RandomNumbersIndex == w.Cursor0, pfx + ".rng.cursorUnchanged.zeroDraws(maxTargets0全池不裁剪)", "cursor " + w.Cursor0 + "->" + ctx.RandomNumbersIndex);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 6, 0, 0, 1, 0), pfx + ".lineC.counters.runs1.passed1.rows1.steps1.hits6.paidSpirit0.waived0.faithChecked1.faithRejected0", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.v23Nine/R2/GSB/W2/Scb/Timed/Cost.zeroDelta", o0.Diff(o1));
        var evF = TriggerSignals(ctx, "UseFaith"); var evS = TriggerSignals(ctx, "UseSpiritStone");
        R.Ok(evF.Count == 1 && evF[0].Keyword == "UseFaith" && evF[0].AbilityIndex == -1 && evF[0].TargetPlayer == -1 && evS.Count == 0, pfx + ".useFaithEvent.once.idxMinus1.noSpiritEvent", EvText(evF) + " " + EvText(evS));
        R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "旧文本路未跑") >= 1 && CountLog(ctx, 0, "唯一原语 Hurt(amount=5") == 6
            && CountLog(ctx, 0, "适配器 ta10_allfiltered_clean") == 6 && CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_allfiltered_clean") == 1
            && CountLog(ctx, 0, "目标 6 个 · 命中(调用 Hurt) 6 · 已死跳过 0") == 1 && CountLog(ctx, 0, "残骸 RemGuy 被摧毁，那张卡进弃牌堆") == 1 && CountLog(ctx, 0, "PaidFrame605]·SOR36·ab0·lg0") == 7,
            pfx + ".logs.paidFrameOnce.hurtExactly6(oldTextNotRun).adapterClean6.remnantDestroyedLog1",
            "finish=" + CountLog(ctx, 0, "付费触发帧结算完成") + " notRun=" + CountLog(ctx, 0, "旧文本路未跑") + " hurt5=" + CountLog(ctx, 0, "唯一原语 Hurt(amount=5") + " adp=" + CountLog(ctx, 0, "适配器 ta10_allfiltered_clean") + " sum=" + CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_allfiltered_clean") + " remDestroyed=" + CountLog(ctx, 0, "残骸 RemGuy 被摧毁"));
        int iHero = IndexOfLog(ctx, "「B527_HERO1」 ca10 doDamage 固定 5 点 Normal"), iA = IndexOfLog(ctx, "「PlainGuy」 ca10 doDamage 固定 5 点 Normal"), iB = IndexOfLog(ctx, "「SmallGuy」 ca10 doDamage 固定 5 点 Normal"), iC = IndexOfLog(ctx, "「ArmGuy」 ca10 doDamage 固定 5 点 Normal"), iR = IndexOfLog(ctx, "「RemGuy」 ca10 doDamage 固定 5 点 Normal"), iO = IndexOfLog(ctx, "「OtherGuy」 ca10 doDamage 固定 5 点 Normal");
        R.Ok(iHero >= 0 && iHero < iA && iA < iB && iB < iC && iC < iR && iR < iO, pfx + ".executionOrder.ta10PoolPlayOrderStable(hero,Plain,Small,Arm,Remnant,Other)", "idx hero=" + iHero + " A=" + iA + " B=" + iB + " C=" + iC + " R=" + iR + " Other=" + iO);
    }

    static void SectionPosSor36(OwnerAssertReporter R, List<CardDef> pool)
    {
        Sor36Case(R, pool, "faith8", 527101, 8);
        Sor36Case(R, pool, "faith10", 527102, 10);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 3 · POS SOR12：真手牌自然出牌（随机裁剪由 Resolver ctx.GetRandomInt 完成；多 seed）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static int Sor12SeedCase(OwnerAssertReporter R, List<CardDef> pool, string tag, int seed)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR12");
        var w = BuildSor12World(pool, seed, 1); var ctx = w.Ctx; var ps = ctx.Players[0]; var es = ctx.Players[1];
        int hA = w.EA.Health, hB = w.EB.Health, hC = w.EC.Health, hero0Hp = w.Hero0.Health, hero1Hp = w.Hero1.Health, remHp = w.ER.Health;
        int hand0 = ps.Hand.Count, deck0 = ps.Deck.Count, ehand0 = es.Hand.Count, edeck0 = es.Deck.Count;
        int len = ctx.RandomNumbers != null ? ctx.RandomNumbers.Length : 0;
        int expPick = len > 0 ? ctx.RandomNumbers[w.Cursor0 % len] % 3 : -1;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now();
        int dA = hA - w.EA.Health, dB = hB - w.EB.Health, dC = hC - w.EC.Health;
        int chosen = dA > 0 ? 0 : (dB > 0 ? 1 : (dC > 0 ? 2 : -1));
        string pfx = "pos.SOR12." + tag;
        R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR12" && u.IsAlive && u.Attack == 2 && u.RangedAttack == 5 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && TempN(u) == 0,
            pfx + ".naturalPlay.OK.landedSlot5.retributorBaseStats2/5/0/4to4", "code=" + code + " landed=" + landed + " " + (u == null ? "null" : USnap.Of(u).Text()));
        R.Ok(ctx.RandomNumbersIndex == w.Cursor0 + 1 && expPick == chosen && chosen >= 0 && dA == (chosen == 0 ? 3 : 0) && dB == (chosen == 1 ? 3 : 0) && dC == (chosen == 2 ? 3 : 0),
            pfx + ".rng.cursorPlus1.exactlyOneDraw.expectedIdxFromPreburnTable.selectedExpectedEnemyMinion.onlyItLoses3",
            "cursor " + w.Cursor0 + "->" + ctx.RandomNumbersIndex + " preburn=" + (len > 0 ? ctx.RandomNumbers[w.Cursor0 % len] : -1) + " expIdx=" + expPick + " dA=" + dA + " dB=" + dB + " dC=" + dC);
        int totalDelta = dA + dB + dC + (hero1Hp - w.Hero1.Health) + (remHp - w.ER.Health) + (hero0Hp - w.Hero0.Health) + (6 - w.Friend.Health);
        R.Ok(totalDelta == 3 && w.EA.IsAlive && w.EB.IsAlive && w.EC.IsAlive && w.ER.IsRemnant && w.ER.Health == remHp && w.Hero1.Health == hero1Hp && w.Hero0.Health == hero0Hp && w.Friend.Health == 6,
            pfx + ".totalHealthDelta3.othersUntouched(enemyHero,remnant,friendly,ownHero)", "total=" + totalDelta + " hero1=" + USnap.Of(w.Hero1).Text() + " rem=" + USnap.Of(w.ER).Text() + " friend=" + USnap.Of(w.Friend).Text());
        R.Ok(ps.Faith == 1 && ps.SpiritStones == 7 && ps.Energy == 30 - card.Cost && ps.Energy == 26 && ps.MaxEnergy == 30 && es.Faith == 2 && es.SpiritStones == 3 && es.Energy == 17 && ps.Hand.Count == hand0 && ps.Deck.Count == deck0 && es.Hand.Count == ehand0 && es.Deck.Count == edeck0,
            pfx + ".resourcesAndZones.faith1to1(thresholdNotDeducted).stones7.energy30to26(cost4).enemyUntouched.handsDecksUnchanged",
            "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy + " eFaith=" + es.Faith + " eStones=" + es.SpiritStones + " eEnergy=" + es.Energy + " hands=" + ps.Hand.Count + "/" + es.Hand.Count + " decks=" + ps.Deck.Count + "/" + es.Deck.Count);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), pfx + ".lineC.counters.runs1.passed1.rows1.steps1.hits1.paidSpirit0.waived0.faithChecked1.faithRejected0", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.v23Nine/R2/GSB/W2/Scb/Timed/Cost.zeroDelta", o0.Diff(o1));
        string chosenName = chosen == 0 ? "AlphaGuy" : (chosen == 1 ? "BetaGuy" : (chosen == 2 ? "GammaGuy" : "?"));
        var evF = TriggerSignals(ctx, "UseFaith"); var evS = TriggerSignals(ctx, "UseSpiritStone");
        R.Ok(evF.Count == 1 && evF[0].Keyword == "UseFaith" && evF[0].AbilityIndex == -1 && evF[0].TargetPlayer == -1 && evS.Count == 0, pfx + ".useFaithEvent.once.idxMinus1.noSpiritEvent", EvText(evF) + " " + EvText(evS));
        R.Ok(CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "旧文本路未跑") >= 1
            && CountLog(ctx, 0, "唯一原语 Hurt(amount=3") == 1 && CountLog(ctx, 0, "适配器 ta10_enemy_random_crop") == 1 && CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_enemy_random_crop") == 1
            && CountLog(ctx, 0, "目标 1 个 · 命中(调用 Hurt) 1 · 已死跳过 0") == 1 && CountLog(ctx, 0, "「" + chosenName + "」 ca10 doDamage 固定 3 点 Normal（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰") == 1
            && CountLog(ctx, 0, "PaidFrame605]·SOR12·ab0·lg0") == 2,
            pfx + ".logs.paidFrameOnce.hurtAmount3ExactlyOnce(oldTextNotRun).adapterRandomCrop1.loggedTarget=" + chosenName,
            "finish=" + CountLog(ctx, 0, "付费触发帧结算完成") + " notRun=" + CountLog(ctx, 0, "旧文本路未跑") + " hurt3=" + CountLog(ctx, 0, "唯一原语 Hurt(amount=3") + " adp=" + CountLog(ctx, 0, "适配器 ta10_enemy_random_crop") + " sum=" + CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_enemy_random_crop") + " logged=" + CountLog(ctx, 0, "「" + chosenName + "」 ca10 doDamage 固定 3 点 Normal（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰"));
        return chosen;
    }

    static void Sor12DirectCompare(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var w1 = BuildSor12World(pool, 527201, 1); int landed; UnitState u;
        PlayFromHand(w1.Ctx, 0, Get(pool, "SOR12"), 5, out landed, out u);
        int dA = 9 - w1.EA.Health, dB = 7 - w1.EB.Health, dC = 5 - w1.EC.Health;
        string naturalName = dA == 3 ? "AlphaGuy" : (dB == 3 ? "BetaGuy" : (dC == 3 ? "GammaGuy" : "?"));
        ResetAll();
        var w2 = BuildSor12World(pool, 527201, 1);
        var tc = CardAbilitiesTruth.Find("SOR12");
        var crit = tc.abilities[0].logic[0].targetCriteria;
        var res = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = w2.Ctx, CasterSeat = 0, ThisCard = null, ActingCard = null, Chosen = null, CriteriaRow = crit, Role = TargetPayloadRole.Damage, CommitRandom = true });
        int expPick = w2.Ctx.RandomNumbers[0] % 3;
        UnitState expU = expPick == 0 ? w2.EA : (expPick == 1 ? w2.EB : w2.EC);
        R.Ok(res != null && res.Status == TargetStatus.Ok && res.Ordered != null && res.Ordered.Count == 1 && res.RandomDraws == 1 && w2.Ctx.RandomNumbersIndex == 1 && ReferenceEquals(res.Ordered[0], expU) && expU.Name == naturalName && naturalName != "?",
            "pos.SOR12.directResolveUnitTargets.sameAsNaturalPlay.preBurnedTableOneDraw.expectedEnemyMinion",
            "status=" + (res == null ? "null" : res.Status.ToString()) + " n=" + (res == null || res.Ordered == null ? -1 : res.Ordered.Count) + " draws=" + (res == null ? -1 : res.RandomDraws) + " cursor=" + w2.Ctx.RandomNumbersIndex + " direct=" + (res != null && res.Ordered != null && res.Ordered.Count > 0 ? res.Ordered[0].Name : "null") + " natural=" + naturalName + " expIdx=" + expPick);
    }

    static void SectionPosSor12(OwnerAssertReporter R, List<CardDef> pool)
    {
        var seeds = new[] { 527201, 527202, 527203, 527204, 527205, 527206 };
        var picks = new List<int>(); var tags = new List<string>();
        for (int i = 0; i < seeds.Length; i++) { tags.Add("seed" + seeds[i]); picks.Add(Sor12SeedCase(R, pool, tags[i], seeds[i])); }
        int replay = Sor12SeedCase(R, pool, "seed" + seeds[0] + "_replay", seeds[0]);
        bool anyDistinct = false; for (int i = 0; i < picks.Count; i++) if (picks[i] != picks[0]) anyDistinct = true;
        R.Ok(replay == picks[0] && picks[0] >= 0 && picks[0] <= 2, "pos.SOR12.sameSeedReplay.sameTargetDeterministic", "seed" + seeds[0] + " first=" + picks[0] + " replay=" + replay);
        R.Ok(anyDistinct && picks.TrueForAll(delegate(int x) { return x >= 0 && x <= 2; }), "pos.SOR12.differentSeeds.yieldDifferentTargetsWithinEnemyMinionPool", "picks=[" + string.Join(",", picks.ConvertAll(delegate(int x) { return x.ToString(); }).ToArray()) + "]");
        Sor12DirectCompare(R, pool);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 4 · NEG_RESOURCE：真手牌自然出牌信仰不足 ⇒ 认领 Rejected 零效果零扣门槛零 RNG、旧路不补跑
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void RejectCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, int faith, int seed)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, id);
        var w = id == "SOR36" ? BuildSor36World(pool, seed, faith) : BuildSor12World(pool, seed, faith);
        var ctx = w.Ctx; var ps = ctx.Players[0]; var es = ctx.Players[1];
        var sH0 = USnap.Of(w.Hero0); var sH1 = USnap.Of(w.Hero1); var sA = USnap.Of(w.EA); var sB = USnap.Of(w.EB); var sC = USnap.Of(w.EC); var sR = USnap.Of(w.ER); var sF = USnap.Of(w.Friend); var sO = w.EOther != null ? USnap.Of(w.EOther) : null;
        int bn0 = BoardNonEmpty(ctx, 0), bn1 = BoardNonEmpty(ctx, 1);
        int hand0 = ps.Hand.Count, deck0 = ps.Deck.Count, ehand0 = es.Hand.Count, edeck0 = es.Deck.Count;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now();
        string pfx = "neg.resource." + name;
        bool is36 = id == "SOR36";
        int eAtk = is36 ? 7 : 2, eRng = is36 ? 10 : 5, eArm = is36 ? 1 : 0, eHp = is36 ? 10 : 4;
        R.Ok(card != null && code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == id && u.IsAlive && u.Attack == eAtk && u.RangedAttack == eRng && u.Armor == eArm && u.Health == eHp && u.MaxHealth == eHp && TempN(u) == 0,
            pfx + ".playedNormally.withBaseStats.noEffectApplied", "code=" + code + " landed=" + landed + " " + (u == null ? "null" : USnap.Of(u).Text()));
        R.Ok(ps.Faith == faith && ps.SpiritStones == 7 && ps.Energy == 30 - card.Cost && es.Faith == 3 - (is36 ? 0 : 1) && es.Energy == 17 && ps.Hand.Count == hand0 && ps.Deck.Count == deck0 && es.Hand.Count == ehand0 && es.Deck.Count == edeck0 && ctx.RandomNumbersIndex == w.Cursor0,
            pfx + ".noThresholdDeduction.noSpend.noRng.normalEnergyCost" + card.Cost,
            "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy + " cursor=" + w.Cursor0 + "->" + ctx.RandomNumbersIndex);
        bool enemiesSame = USnap.Of(w.Hero1).Same(sH1) && USnap.Of(w.EA).Same(sA) && USnap.Of(w.EB).Same(sB) && USnap.Of(w.EC).Same(sC) && USnap.Of(w.ER).Same(sR) && (sO == null || USnap.Of(w.EOther).Same(sO));
        R.Ok(enemiesSame && USnap.Of(w.Hero0).Same(sH0) && USnap.Of(w.Friend).Same(sF) && BoardNonEmpty(ctx, 0) == bn0 + 1 && BoardNonEmpty(ctx, 1) == bn1,
            pfx + ".allEnemiesAndFriend.bitIdentical.zeroDamage.zeroRemnantTrigger", "hero1=" + USnap.Of(w.Hero1).Text() + " A=" + USnap.Of(w.EA).Text() + " B=" + USnap.Of(w.EB).Text() + " C=" + USnap.Of(w.EC).Text() + " R=" + USnap.Of(w.ER).Text() + " friend=" + USnap.Of(w.Friend).Text() + " boards=" + BoardNonEmpty(ctx, 0) + "/" + BoardNonEmpty(ctx, 1));
        R.Ok(LcEq(c, 0, 0, 1, 0, 0, 0, 0, 0, 1, 1), pfx + ".lineC.counters.runs0.passed0.rejected1.rows0.steps0.hits0.faithChecked1.faithRejected1", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.zeroDelta", o0.Diff(o1));
        var evF = TriggerSignals(ctx, "UseFaith"); var evS = TriggerSignals(ctx, "UseSpiritStone");
        R.Ok(evF.Count == 0 && evS.Count == 0 && CountLog(ctx, 0, "付费触发帧结算完成") == 0 && CountLog(ctx, 0, "唯一原语 Hurt(") == 0 && CountLog(ctx, 0, "旧路不跑") >= 1,
            pfx + ".claimedReject.noEvent.noDispatch.noHurt.oldTextNotRun", "evF=" + EvText(evF) + " evS=" + EvText(evS) + " finish=" + CountLog(ctx, 0, "付费触发帧结算完成") + " hurt=" + CountLog(ctx, 0, "唯一原语 Hurt(") + " rejectLogs=" + CountLog(ctx, 0, "旧路不跑"));
    }

    static void SectionRejectNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        RejectCase(R, pool, "SOR36.faith7<tv8", "SOR36", 7, 527401);
        RejectCase(R, pool, "SOR36.faith0", "SOR36", 0, 527402);
        RejectCase(R, pool, "SOR12.faith0<tv1", "SOR12", 0, 527403);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 5 · EDGE：空池零命中已认领 / 边界池 / 单候选不掷骰 / 护甲吸收
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void Sor12NoEligible(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR12");
        var ctx = NewCtx(pool, 527501); var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = 1; ps.SpiritStones = 7; es.Faith = 2; es.SpiritStones = 3; es.Energy = 17; es.MaxEnergy = 17;
        var hero0 = ps.Board[BoardSpec.WarlordSlot]; var hero1 = es.Board[BoardSpec.WarlordSlot];
        int h0 = hero0.Health, h1 = hero1.Health;
        // 敌方只有督军 + 残骸（均不得被 ta10 enemy includeMinions only 选中）；另有友方单位干扰。
        var eR = PlaceReady(ctx, 1, 0, Unit("B527_ONLYREM", "RemGuy", 1, 1, 1)); if (eR != null) eR.IsRemnant = true;
        var f1 = PlaceReady(ctx, 0, 0, Unit("B527_FR5", "FriendGuy", 1, 1, 6));
        int cursor0 = ctx.RandomNumbersIndex;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now(); string pfx = "edge.SOR12.enemyOnlyHeroAndRemnant";
        R.Ok(code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR12" && u.IsAlive && u.Health == 4 && TempN(u) == 0, pfx + ".naturalPlay.OK.deployed", "code=" + code + " landed=" + landed);
        R.Ok(eR != null && eR.IsRemnant && eR.IsAlive && eR.Health == 1 && BoardHas(ctx, 1, eR) && hero1.Health == h1 && hero1.IsAlive && hero0.Health == h0 && f1.Health == 6 && BoardNonEmpty(ctx, 1) == 2,
            pfx + ".noEligibleEnemyMinion.heroRemnantFriendlyAllUntouched.NoFallbackOldText", "rem=" + USnap.Of(eR).Text() + " hero1=" + USnap.Of(hero1).Text() + " friend=" + USnap.Of(f1).Text() + " enemyBoard=" + BoardNonEmpty(ctx, 1));
        R.Ok(ps.Faith == 1 && ps.SpiritStones == 7 && ps.Energy == 26 && es.Faith == 2 && es.SpiritStones == 3 && ctx.RandomNumbersIndex == cursor0,
            pfx + ".resources.faithKept1.energy30to26.zeroRng(emptyPoolNoDraw)", "faith=" + ps.Faith + " energy=" + ps.Energy + " cursor=" + cursor0 + "->" + ctx.RandomNumbersIndex);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 0, 0, 0, 1, 0), pfx + ".claimedAndExecuted.zeroTargets.runs1.passed1.rows1.steps1.hits0", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.zeroDelta", o0.Diff(o1));
        var evF = TriggerSignals(ctx, "UseFaith");
        R.Ok(evF.Count == 1 && evF[0].Keyword == "UseFaith" && evF[0].AbilityIndex == -1 && CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "旧文本路未跑") >= 1
            && CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_enemy_random_crop") == 1 && CountLog(ctx, 0, "目标 0 个 · 命中(调用 Hurt) 0 · 已死跳过 0") == 1 && CountLog(ctx, 0, "唯一原语 Hurt(") == 0,
            pfx + ".logs.paidFrameOnce.handlerZeroTargets.zeroHurt.oldTextNotRun", "ev=" + EvText(evF) + " finish=" + CountLog(ctx, 0, "付费触发帧结算完成") + " sum=" + CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_enemy_random_crop") + " zero=" + CountLog(ctx, 0, "目标 0 个 · 命中(调用 Hurt) 0 · 已死跳过 0") + " hurt=" + CountLog(ctx, 0, "唯一原语 Hurt("));
    }

    static void Sor12SingleArmoured(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR12");
        var ctx = NewCtx(pool, 527502); var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = 1; ps.SpiritStones = 7; es.Faith = 2; es.SpiritStones = 3;
        var hero0 = ps.Board[BoardSpec.WarlordSlot]; var hero1 = es.Board[BoardSpec.WarlordSlot]; int h0 = hero0.Health, h1 = hero1.Health;
        // 敌方只有 1 个合格随从（带护甲2，hp8）+ 督军 + 残骸 + 友方。pool.Count==1<=maxTargets=1 ⇒ Resolver 不掷骰直接取唯一候选；Hurt 按护甲口径 actual=max(1,3-2)=1。
        var eArm = PlaceReady(ctx, 1, 0, Unit("B527_ONEARM", "ArmGuy", 1, 1, 8, 0, 2));
        var eR = PlaceReady(ctx, 1, 1, Unit("B527_ONEREM", "RemGuy", 1, 1, 1)); if (eR != null) eR.IsRemnant = true;
        var f1 = PlaceReady(ctx, 0, 0, Unit("B527_ONEFR", "FriendGuy", 1, 1, 6));
        int cursor0 = ctx.RandomNumbersIndex;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now(); string pfx = "edge.SOR12.singleEligibleArmouredMinion";
        R.Ok(code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR12" && u.IsAlive, pfx + ".naturalPlay.OK", "code=" + code + " landed=" + landed);
        R.Ok(eArm != null && eArm.Health == 7 && eArm.Armor == 2 && eArm.IsAlive && BoardHas(ctx, 1, eArm) && hero1.Health == h1 && eR.IsAlive && eR.Health == 1 && eR.IsRemnant && f1.Health == 6 && hero0.Health == h0,
            pfx + ".onlyEligibleTargetChosen.armour2absorbs2.actual1.hp8to7.armourKept.othersUntouched", "arm=" + USnap.Of(eArm).Text() + " hero1=" + USnap.Of(hero1).Text() + " rem=" + USnap.Of(eR).Text());
        R.Ok(ctx.RandomNumbersIndex == cursor0 && ps.Faith == 1 && ps.SpiritStones == 7 && ps.Energy == 26, pfx + ".singleCandidateNoDraw.zeroRng.faithKept.energy30to26", "cursor=" + cursor0 + "->" + ctx.RandomNumbersIndex + " faith=" + ps.Faith + " energy=" + ps.Energy);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), pfx + ".lineC.counters.runs1.passed1.rows1.steps1.hits1", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.zeroDelta", o0.Diff(o1));
        R.Ok(CountLog(ctx, 0, "唯一原语 Hurt(amount=3") == 1 && CountLog(ctx, 0, "「ArmGuy」 ca10 doDamage 固定 3 点 Normal（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰）") == 1 && CountLog(ctx, 0, "HP 8/8→7/8（存活 1）") == 1 && CountLog(ctx, 0, "付费触发帧结算完成") == 1,
            pfx + ".log.singleHurt3.actualHp8to7readFromPrimitive", "hurt3=" + CountLog(ctx, 0, "唯一原语 Hurt(amount=3") + " perTarget=" + CountLog(ctx, 0, "「ArmGuy」 ca10 doDamage 固定 3 点 Normal（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰）") + " hpLog=" + CountLog(ctx, 0, "HP 8/8→7/8（存活 1）"));
    }

    static void Sor36OnlyHero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR36");
        var ctx = NewCtx(pool, 527503); var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = 8; ps.SpiritStones = 7; es.Faith = 3; es.SpiritStones = 4;
        var hero0 = ps.Board[BoardSpec.WarlordSlot]; var hero1 = es.Board[BoardSpec.WarlordSlot]; int h0 = hero0.Health, h1 = hero1.Health;
        int cursor0 = ctx.RandomNumbersIndex;
        int landed; UnitState u; int code = PlayFromHand(ctx, 0, card, 5, out landed, out u);
        var c = Lc.Now(); var o1 = OldKit.Now(); string pfx = "edge.SOR36.enemyOnlyWarlord";
        R.Ok(code == RuleCodes.OK && landed == 5 && u != null && u.Card.Id == "SOR36" && u.IsAlive && hero1.Health == h1 - 5 && hero1.IsAlive && hero0.Health == h0 && BoardNonEmpty(ctx, 1) == 1,
            pfx + ".onlyWarlordAlive.heroTakes5.(hp" + h1 + "to" + (h1 - 5) + ").ownHeroUntouched", "hero1=" + USnap.Of(hero1).Text() + " hero0=" + USnap.Of(hero0).Text() + " enemyBoard=" + BoardNonEmpty(ctx, 1));
        R.Ok(ps.Faith == 8 && ps.SpiritStones == 7 && ps.Energy == 20 && ctx.RandomNumbersIndex == cursor0, pfx + ".faithKept8.energy30to20.zeroRng", "faith=" + ps.Faith + " energy=" + ps.Energy + " cursor=" + cursor0 + "->" + ctx.RandomNumbersIndex);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 1, 0, 0, 1, 0), pfx + ".lineC.counters.runs1.passed1.rows1.steps1.hits1", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.zeroDelta", o0.Diff(o1));
        R.Ok(CountLog(ctx, 0, "唯一原语 Hurt(amount=5") == 1 && CountLog(ctx, 0, "「B527_HERO1」 ca10 doDamage 固定 5 点 Normal（ta10 敌方池 · 适配器 ta10_allfiltered_clean · vo0 不掷骰）") == 1 && CountLog(ctx, 0, "付费触发帧结算完成") == 1 && TriggerSignals(ctx, "UseFaith").Count == 1,
            pfx + ".log.singleHurt5.onWarlord.advisorClean.paidFrameOnce", "hurt5=" + CountLog(ctx, 0, "唯一原语 Hurt(amount=5") + " heroLog=" + CountLog(ctx, 0, "「B527_HERO1」 ca10 doDamage 固定 5 点 Normal（ta10 敌方池 · 适配器 ta10_allfiltered_clean · vo0 不掷骰）") + " finish=" + CountLog(ctx, 0, "付费触发帧结算完成"));
    }

    static void Sor36EmptyPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var o0 = OldKit.Now(); var card = Get(pool, "SOR36");
        var ctx = NewCtx(pool, 527504); var ps = ctx.Players[0]; var es = ctx.Players[1];
        ps.Faith = 8; ps.SpiritStones = 7; es.Faith = 3; es.SpiritStones = 4;
        var hero0 = ps.Board[BoardSpec.WarlordSlot]; var hero1 = es.Board[BoardSpec.WarlordSlot]; int h0 = hero0.Health;
        // 敌方池为空：敌方督军不在存活状态（Health=0 ⇒ Resolver 建池跳过），无敌方随从/残骸。
        // 该夹具下 PlayCard 的胜负检查会先把对局标成结束、队列泵不再跑 Deferred ⇒ 改用真实同一条触发入口 RuleCore.ResolveFaithAbility（入场后 605 的队列体 = FaithAbilityDeferred → 线 C），不伪造执行。
        hero1.Health = 0;
        int boardEnemy0 = BoardNonEmpty(ctx, 1);
        int cursor0 = ctx.RandomNumbersIndex;
        var u = PlaceReady(ctx, 0, 5, card);
        RuleCore.ResolveFaithAbility(ctx, 0, u);
        RuleCore.PumpActionQueues(ctx);
        var c = Lc.Now(); var o1 = OldKit.Now(); string pfx = "edge.SOR36.emptyEnemyPool";
        R.Ok(card != null && u != null && u.Card.Id == "SOR36" && u.IsAlive && ctx.Winner == 0 && !ctx.IsOver && hero1.Health == 0 && hero0.Health == h0 && BoardNonEmpty(ctx, 1) == boardEnemy0,
            pfx + ".realEntryResolveFaithAbility.onBoardUnit.zeroAliveEnemyTargets.warlordNotHealedOrChanged", "unit=" + (u == null ? "null" : USnap.Of(u).Text()) + " winner=" + ctx.Winner + " hero1=" + USnap.Of(hero1).Text() + " enemyBoard=" + BoardNonEmpty(ctx, 1));
        R.Ok(ps.Faith == 8 && ps.SpiritStones == 7 && ps.Energy == 30 && ctx.RandomNumbersIndex == cursor0, pfx + ".faithKept8.stones7.energyUntouched30.zeroRng.emptyPoolAcceptedAsEmpty", "faith=" + ps.Faith + " stones=" + ps.SpiritStones + " energy=" + ps.Energy + " cursor=" + cursor0 + "->" + ctx.RandomNumbersIndex);
        R.Ok(LcEq(c, 1, 1, 0, 1, 1, 0, 0, 0, 1, 0), pfx + ".claimedAndExecuted.zeroTargets.runs1.passed1.rows1.steps1.hits0", c.Text());
        R.Ok(o0.Same(o1), pfx + ".oldCounters.zeroDelta", o0.Diff(o1));
        var evF = TriggerSignals(ctx, "UseFaith");
        R.Ok(evF.Count == 1 && evF[0].Keyword == "UseFaith" && evF[0].AbilityIndex == -1 && CountLog(ctx, 0, "付费触发帧结算完成") == 1 && CountLog(ctx, 0, "旧文本路未跑") >= 1
            && CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_allfiltered_clean") == 1 && CountLog(ctx, 0, "目标 0 个 · 命中(调用 Hurt) 0 · 已死跳过 0") == 1 && CountLog(ctx, 0, "唯一原语 Hurt(") == 0,
            pfx + ".logs.paidFrameOnce.handlerZeroTargets.zeroHurt.oldTextNotRun", "ev=" + EvText(evF) + " finish=" + CountLog(ctx, 0, "付费触发帧结算完成") + " sum=" + CountLog(ctx, 0, "LineA.FixedDamage · ta10 敌方池·ta10_allfiltered_clean") + " zero=" + CountLog(ctx, 0, "目标 0 个 · 命中(调用 Hurt) 0 · 已死跳过 0") + " hurt=" + CountLog(ctx, 0, "唯一原语 Hurt("));
    }

    static void SectionEdges(OwnerAssertReporter R, List<CardDef> pool)
    {
        Sor12NoEligible(R, pool);
        Sor12SingleArmoured(R, pool);
        Sor36OnlyHero(R, pool);
        Sor36EmptyPool(R, pool);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 6 · NEG_TRUTH：truth 逐叶突变（finally 还原）⇒ 整帧 NotMine、零状态、零扣费、零 RNG、旧计数不变
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegTruthCase(OwnerAssertReporter R, List<CardDef> pool, string id, string name, Func<CardAbilitiesTruth.CardDto, Action> mutate)
    {
        ResetAll();
        var card = Get(pool, id);
        bool before = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        Action undo = null; bool ownsAfter = true; bool snapNull = false; int oc = -1; bool activated = true; int fired = -1; bool stateSame = false; bool oldSame = false; bool countersOk = false; string err = null;
        var ctx = NewCtx(pool, 527600 + _negSeq++); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        var u = PlaceReady(ctx, 0, 5, card);
        var s0 = USnap.Of(u); int f0 = ps.Faith, st0 = ps.SpiritStones, log0 = ctx.ActionLog.Count, sig0 = ctx.Signals.Count, rng0 = ctx.RandomNumbersIndex;
        var o0 = OldKit.Now(); Lc c = null;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null) throw new InvalidOperationException("truth missing " + id);
            undo = mutate(tc);
            if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            ownsAfter = RuleCore.LineCPaidFrameOwnsForTest(card);
            snapNull = RuleCore.LineCPaidFrameSnapshotForTest(card) == null;
            oc = RuleCore.LineCPaidTryExecuteForTest(ctx, 0, u, 605, out activated, out fired);
            c = Lc.Now();
            stateSame = USnap.Of(u).Same(s0) && ps.Faith == f0 && ps.SpiritStones == st0 && ctx.ActionLog.Count == log0 && ctx.Signals.Count == sig0 && ctx.RandomNumbersIndex == rng0;
            oldSame = o0.Same(OldKit.Now());
            countersOk = c.Runs == 0 && c.Passed == 0 && c.Rejected == 0 && c.Rows == 0 && c.Steps == 0 && c.Hits == 0 && c.PaidSpirit == 0 && c.Waived == 0 && c.FaithChecked == 0 && c.FaithRejected == 0 && c.Unsupported == 0 && (c.Drift == 0 || c.Drift == 1);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " undo:" + e2.Message; } }
        bool restored = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        bool ok = err == null && before && !ownsAfter && snapNull && oc == 0 && !activated && fired == 0 && stateSame && oldSame && countersOk && restored;
        R.Ok(ok, "neg.truth." + id + "." + name + ".frameNotMine.zeroState.zeroDeduct.zeroRng.oldCountersSame.restored",
            "err=" + (err ?? "-") + " before=" + before + " ownsAfter=" + ownsAfter + " snapNull=" + snapNull + " outcome=" + oc + " activated=" + activated + " fired=" + fired + " stateSame=" + stateSame + " oldSame=" + oldSame + " restored=" + restored + " lc=[" + (c == null ? "null" : c.Text()) + "] unit[" + USnap.Of(u).Text() + "]");
    }
    static int _negSeq = 0;

    sealed class MutCase { public string Name; public Func<CardAbilitiesTruth.CardDto, Action> Mutate; }
    static void AddAbInt(List<MutCase> l, string name, Func<CardAbilitiesTruth.AbilityDto, int> get, Action<CardAbilitiesTruth.AbilityDto, int> set, int val)
    {
        l.Add(new MutCase { Name = name, Mutate = tc => { var a = tc.abilities[0]; int o = get(a); set(a, val); return () => set(a, o); } });
    }
    static void AddLogicInt(List<MutCase> l, string name, Func<CardAbilitiesTruth.LogicDto, int> get, Action<CardAbilitiesTruth.LogicDto, int> set, int val)
    {
        l.Add(new MutCase { Name = name, Mutate = tc => { var lg = tc.abilities[0].logic[0]; int o = get(lg); set(lg, val); return () => set(lg, o); } });
    }
    static void AddDmgInt(List<MutCase> l, string name, Func<CardAbilitiesTruth.DamageDto, int> get, Action<CardAbilitiesTruth.DamageDto, int> set, int val)
    {
        l.Add(new MutCase { Name = name, Mutate = tc => { var d = tc.abilities[0].logic[0].damage; int o = get(d); set(d, val); return () => set(d, o); } });
    }
    static void AddCritInt(List<MutCase> l, string name, Func<CardAbilitiesTruth.CriteriaDto, int> get, Action<CardAbilitiesTruth.CriteriaDto, int> set, int val)
    {
        l.Add(new MutCase { Name = name, Mutate = tc => { var c = tc.abilities[0].logic[0].targetCriteria; int o = get(c); set(c, val); return () => set(c, o); } });
    }
    static void AddObjReplace<T>(List<MutCase> l, string name, Func<CardAbilitiesTruth.LogicDto, T> get, Action<CardAbilitiesTruth.LogicDto, T> set, Func<T> make) where T : class
    {
        l.Add(new MutCase { Name = name, Mutate = tc => { var lg = tc.abilities[0].logic[0]; var o = get(lg); set(lg, make()); return () => set(lg, o); } });
    }

    /// <summary>两张卡共用的修饰/兄弟载荷/非中性残键突变（FixedDamage 严格闸：修饰全中性、兄弟载荷全中性）。</summary>
    static void AddCommonModifierAndResidueMutations(List<MutCase> l)
    {
        AddLogicInt(l, "logic.playersAffected.0to10", lg => lg.playersAffected, (lg, v) => lg.playersAffected = v, 10);
        AddLogicInt(l, "logic.furtherMultiplier.0to2", lg => lg.furtherMultiplier, (lg, v) => lg.furtherMultiplier = v, 2);
        AddLogicInt(l, "logic.chanceOfHappening.0to50", lg => lg.chanceOfHappening, (lg, v) => lg.chanceOfHappening = v, 50);
        AddLogicInt(l, "logic.checkIfCasterInPlay.0to1", lg => lg.checkIfCasterInPlay, (lg, v) => lg.checkIfCasterInPlay = v, 1);
        AddObjReplace(l, "logic.multiplier.nullToNonNeutral", lg => lg.multiplier, (lg, v) => lg.multiplier = v, () => new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 });
        AddObjReplace(l, "logic.heal.nullToNonNeutral", lg => lg.heal, (lg, v) => lg.heal = v, () => new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 });
        AddObjReplace(l, "logic.buff.nullToNonNeutral", lg => lg.buff, (lg, v) => lg.buff = v, () => new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 });
        AddObjReplace(l, "logic.handBuff.nullToNonNeutral", lg => lg.handBuff, (lg, v) => lg.handBuff = v, () => new CardAbilitiesTruth.HandBuffDto { limitedUses = 1 });
        AddObjReplace(l, "logic.manaBuff.nullToNonNeutral", lg => lg.manaBuff, (lg, v) => lg.manaBuff = v, () => new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 });
        AddObjReplace(l, "logic.summon.nullToNonDefault", lg => lg.summon, (lg, v) => lg.summon = v, () => new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } });
        l.Add(new MutCase { Name = "logic.damage.null", Mutate = tc => { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = null; return () => lg.damage = o; } });
        AddLogicInt(l, "logic.chosenAbility.10to30", lg => lg.chosenAbility, (lg, v) => lg.chosenAbility = v, 30);
        AddLogicInt(l, "logic.chosenAbility.10to0", lg => lg.chosenAbility, (lg, v) => lg.chosenAbility = v, 0);
        AddLogicInt(l, "logic.chosenAbility.10to41", lg => lg.chosenAbility, (lg, v) => lg.chosenAbility = v, 41);
    }

    /// <summary>两张卡共用的 targetCriteria 零值旗标/筛选叶突变（基值 0 → 1 或非空）。</summary>
    static void AddCommonCriteriaZeroMutations(List<MutCase> l)
    {
        // 池旗/排除旗
        AddCritInt(l, "tc.includeSpells.0to1", c => c.includeSpells, (c, v) => c.includeSpells = v, 1);
        AddCritInt(l, "tc.includeWhispers.0to1", c => c.includeWhispers, (c, v) => c.includeWhispers = v, 1);
        AddCritInt(l, "tc.includeWeapons.0to1", c => c.includeWeapons, (c, v) => c.includeWeapons = v, 1);
        AddCritInt(l, "tc.includeHeroParts.0to1", c => c.includeHeroParts, (c, v) => c.includeHeroParts = v, 1);
        AddCritInt(l, "tc.includeSelf.0to1", c => c.includeSelf, (c, v) => c.includeSelf = v, 1);
        AddCritInt(l, "tc.excludeNotSelf.0to1", c => c.excludeNotSelf, (c, v) => c.excludeNotSelf = v, 1);
        AddCritInt(l, "tc.excludeSimilarCards.0to1", c => c.excludeSimilarCards, (c, v) => c.excludeSimilarCards = v, 1);
        AddCritInt(l, "tc.excludeTargetted.0to1", c => c.excludeTargetted, (c, v) => c.excludeTargetted = v, 1);
        AddCritInt(l, "tc.excludeFriendlyHero.0to1", c => c.excludeFriendlyHero, (c, v) => c.excludeFriendlyHero = v, 1);
        AddCritInt(l, "tc.excludeEnemyHero.0to1", c => c.excludeEnemyHero, (c, v) => c.excludeEnemyHero = v, 1);
        // 阵营/关键词/特性筛选
        AddCritInt(l, "tc.chosenArmy.0to1", c => c.chosenArmy, (c, v) => c.chosenArmy = v, 1);
        AddCritInt(l, "tc.armyFilter.0to1", c => c.armyFilter, (c, v) => c.armyFilter = v, 1);
        AddCritInt(l, "tc.keywordFilter.0to1", c => c.keywordFilter, (c, v) => c.keywordFilter = v, 1);
        AddCritInt(l, "tc.excludeRace.0to1", c => c.excludeRace, (c, v) => c.excludeRace = v, 1);
        AddCritInt(l, "tc.traitsFilter.0to1", c => c.traitsFilter, (c, v) => c.traitsFilter = v, 1);
        AddCritInt(l, "tc.excludeTrait.0to1", c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1);
        AddCritInt(l, "tc.conditionsFilter.0to243", c => c.conditionsFilter, (c, v) => c.conditionsFilter = v, 243);
        AddCritInt(l, "tc.excludeCondition.0to1", c => c.excludeCondition, (c, v) => c.excludeCondition = v, 1);
        // 四组数值筛选 + 法术类型 + 选择集来源
        AddCritInt(l, "tc.attackFilter.0to1", c => c.attackFilter, (c, v) => c.attackFilter = v, 1);
        AddCritInt(l, "tc.attackFilterOption.0to1", c => c.attackFilterOption, (c, v) => c.attackFilterOption = v, 1);
        AddCritInt(l, "tc.currentHealthFilter.0to1", c => c.currentHealthFilter, (c, v) => c.currentHealthFilter = v, 1);
        AddCritInt(l, "tc.currentHealthFilterOption.0to1", c => c.currentHealthFilterOption, (c, v) => c.currentHealthFilterOption = v, 1);
        AddCritInt(l, "tc.manaCostFilter.0to1", c => c.manaCostFilter, (c, v) => c.manaCostFilter = v, 1);
        AddCritInt(l, "tc.manaCostFilterOption.0to1", c => c.manaCostFilterOption, (c, v) => c.manaCostFilterOption = v, 1);
        AddCritInt(l, "tc.rarityFilter.0to1", c => c.rarityFilter, (c, v) => c.rarityFilter = v, 1);
        AddCritInt(l, "tc.rarityFilterOption.0to1", c => c.rarityFilterOption, (c, v) => c.rarityFilterOption = v, 1);
        AddCritInt(l, "tc.spellType.0to1", c => c.spellType, (c, v) => c.spellType = v, 1);
        AddCritInt(l, "tc.selectFromChooseResolution.0to1", c => c.selectFromChooseResolution, (c, v) => c.selectFromChooseResolution = v, 1);
        // 引用表/棋盘标量/嵌套 countCriteria
        AddObjReplace(l, "tc.filterSpecificCards.nullToNonEmpty", lg => lg.targetCriteria.filterSpecificCards, (lg, v) => lg.targetCriteria.filterSpecificCards = v, () => new[] { "X" });
        AddObjReplace(l, "tc.excludeEnchantments.nullToNonEmpty", lg => lg.targetCriteria.excludeEnchantments, (lg, v) => lg.targetCriteria.excludeEnchantments = v, () => new[] { 12345 });
        AddCritInt(l, "tc.playerTurn.0to1", c => c.playerTurn, (c, v) => c.playerTurn = v, 1);
        AddCritInt(l, "tc.countOptions.0to1", c => c.countOptions, (c, v) => c.countOptions = v, 1);
        AddCritInt(l, "tc.triggerIf.0to1", c => c.triggerIf, (c, v) => c.triggerIf = v, 1);
        AddCritInt(l, "tc.referenceValue.0to1", c => c.referenceValue, (c, v) => c.referenceValue = v, 1);
        AddObjReplace(l, "tc.countCriteria.nullToNonNeutral", lg => lg.targetCriteria.countCriteria, (lg, v) => lg.targetCriteria.countCriteria = v, () => new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 });
    }

    static List<MutCase> Sor12Mutations()
    {
        var l = new List<MutCase>();
        // 卡/ability 头
        l.Add(new MutCase { Name = "cardType.0to20", Mutate = tc => { int o = tc.cardType; tc.cardType = 20; return () => tc.cardType = o; } });
        AddAbInt(l, "ability.trigger.605to600", a => a.trigger, (a, v) => a.trigger = v, 600);
        AddAbInt(l, "ability.triggerValue.1to0", a => a.triggerValue, (a, v) => a.triggerValue = v, 0);
        AddAbInt(l, "ability.triggerValue.1to2.runtimeProjectionDrift", a => a.triggerValue, (a, v) => a.triggerValue = v, 2);
        AddAbInt(l, "ability.priority.0to1", a => a.priority, (a, v) => a.priority = v, 1);
        AddAbInt(l, "ability.abilityContext.0to50", a => a.abilityContext, (a, v) => a.abilityContext = v, 50);
        AddAbInt(l, "ability.randomAbilityChoice.0to1", a => a.randomAbilityChoice, (a, v) => a.randomAbilityChoice = v, 1);
        l.Add(new MutCase { Name = "ability.logicArray.empty", Mutate = tc => { var a = tc.abilities[0]; var o = a.logic; a.logic = new CardAbilitiesTruth.LogicDto[0]; return () => a.logic = o; } });
        l.Add(new MutCase { Name = "ability.actingCardCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.actingCardCriteria; a.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => a.actingCardCriteria = o; } });
        l.Add(new MutCase { Name = "ability.boardCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.boardCriteria; a.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; return () => a.boardCriteria = o; } });
        l.Add(new MutCase { Name = "ability.multiCountCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.multiCountCriteria; a.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => a.multiCountCriteria = o; } });
        // damage
        AddDmgInt(l, "damage.minDamage.3to0", d => d.minDamage, (d, v) => d.minDamage = v, 0);
        AddDmgInt(l, "damage.minDamage.3to2", d => d.minDamage, (d, v) => d.minDamage = v, 2);
        AddDmgInt(l, "damage.maxDamage.3to2", d => d.maxDamage, (d, v) => d.maxDamage = v, 2);
        AddDmgInt(l, "damage.maxDamage.3to4", d => d.maxDamage, (d, v) => d.maxDamage = v, 4);
        AddDmgInt(l, "damage.damageType.0to1", d => d.damageType, (d, v) => d.damageType = v, 1);
        AddDmgInt(l, "damage.damageType.0to5", d => d.damageType, (d, v) => d.damageType = v, 5);
        AddDmgInt(l, "damage.valueOptions.0to1", d => d.valueOptions, (d, v) => d.valueOptions = v, 1);
        AddDmgInt(l, "damage.valueOptions.0to90", d => d.valueOptions, (d, v) => d.valueOptions = v, 90);
        // targetCriteria
        AddCritInt(l, "tc.targetsAffected.10to30", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30);
        AddCritInt(l, "tc.targetsAffected.10to20", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 20);
        AddCritInt(l, "tc.targetsAffected.10to0", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 0);
        AddCritInt(l, "tc.friendlyUnits.0to1", c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1);
        AddCritInt(l, "tc.enemyUnits.1to0", c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0);
        AddCritInt(l, "tc.enemyUnits.1to2", c => c.enemyUnits, (c, v) => c.enemyUnits = v, 2);
        AddCritInt(l, "tc.includeHero.0to1", c => c.includeHero, (c, v) => c.includeHero = v, 1);
        AddCritInt(l, "tc.includeMinions.1to0", c => c.includeMinions, (c, v) => c.includeMinions = v, 0);
        AddCritInt(l, "tc.includeMinions.1to2", c => c.includeMinions, (c, v) => c.includeMinions = v, 2);
        AddCritInt(l, "tc.includeRemnants.0to1", c => c.includeRemnants, (c, v) => c.includeRemnants = v, 1);
        AddCritInt(l, "tc.maxTargets.1to0", c => c.maxTargets, (c, v) => c.maxTargets = v, 0);
        AddCritInt(l, "tc.maxTargets.1toMinus1", c => c.maxTargets, (c, v) => c.maxTargets = v, -1);
        AddCritInt(l, "tc.maxTargets.1to17.overCap", c => c.maxTargets, (c, v) => c.maxTargets = v, 17);
        AddCritInt(l, "tc.targetSelectMethod.0to1", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 1);
        AddCritInt(l, "tc.targetSelectMethod.0to6", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 6);
        AddCritInt(l, "tc.targetSelectMethod.0to7", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 7);
        AddCritInt(l, "tc.targetSelectMethod.0to9", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 9);
        AddCommonCriteriaZeroMutations(l);
        AddCommonModifierAndResidueMutations(l);
        return l;
    }

    static List<MutCase> Sor36Mutations()
    {
        var l = new List<MutCase>();
        l.Add(new MutCase { Name = "cardType.0to20", Mutate = tc => { int o = tc.cardType; tc.cardType = 20; return () => tc.cardType = o; } });
        AddAbInt(l, "ability.trigger.605to600", a => a.trigger, (a, v) => a.trigger = v, 600);
        AddAbInt(l, "ability.triggerValue.8to0", a => a.triggerValue, (a, v) => a.triggerValue = v, 0);
        AddAbInt(l, "ability.triggerValue.8to7.runtimeProjectionDrift", a => a.triggerValue, (a, v) => a.triggerValue = v, 7);
        AddAbInt(l, "ability.priority.0to1", a => a.priority, (a, v) => a.priority = v, 1);
        AddAbInt(l, "ability.abilityContext.0to50", a => a.abilityContext, (a, v) => a.abilityContext = v, 50);
        AddAbInt(l, "ability.randomAbilityChoice.0to1", a => a.randomAbilityChoice, (a, v) => a.randomAbilityChoice = v, 1);
        l.Add(new MutCase { Name = "ability.logicArray.empty", Mutate = tc => { var a = tc.abilities[0]; var o = a.logic; a.logic = new CardAbilitiesTruth.LogicDto[0]; return () => a.logic = o; } });
        l.Add(new MutCase { Name = "ability.actingCardCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.actingCardCriteria; a.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => a.actingCardCriteria = o; } });
        l.Add(new MutCase { Name = "ability.boardCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.boardCriteria; a.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; return () => a.boardCriteria = o; } });
        l.Add(new MutCase { Name = "ability.multiCountCriteria.nonNeutral", Mutate = tc => { var a = tc.abilities[0]; var o = a.multiCountCriteria; a.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => a.multiCountCriteria = o; } });
        AddDmgInt(l, "damage.minDamage.5to0", d => d.minDamage, (d, v) => d.minDamage = v, 0);
        AddDmgInt(l, "damage.minDamage.5to4", d => d.minDamage, (d, v) => d.minDamage = v, 4);
        AddDmgInt(l, "damage.maxDamage.5to4", d => d.maxDamage, (d, v) => d.maxDamage = v, 4);
        AddDmgInt(l, "damage.maxDamage.5to6", d => d.maxDamage, (d, v) => d.maxDamage = v, 6);
        AddDmgInt(l, "damage.damageType.0to1", d => d.damageType, (d, v) => d.damageType = v, 1);
        AddDmgInt(l, "damage.damageType.0to5", d => d.damageType, (d, v) => d.damageType = v, 5);
        AddDmgInt(l, "damage.valueOptions.0to1", d => d.valueOptions, (d, v) => d.valueOptions = v, 1);
        AddDmgInt(l, "damage.valueOptions.0to90", d => d.valueOptions, (d, v) => d.valueOptions = v, 90);
        AddCritInt(l, "tc.targetsAffected.10to30", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30);
        AddCritInt(l, "tc.targetsAffected.10to20", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 20);
        AddCritInt(l, "tc.targetsAffected.10to0", c => c.targetsAffected, (c, v) => c.targetsAffected = v, 0);
        AddCritInt(l, "tc.friendlyUnits.0to1", c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1);
        AddCritInt(l, "tc.enemyUnits.1to0", c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0);
        AddCritInt(l, "tc.enemyUnits.1to2", c => c.enemyUnits, (c, v) => c.enemyUnits = v, 2);
        AddCritInt(l, "tc.includeHero.1to0", c => c.includeHero, (c, v) => c.includeHero = v, 0);
        AddCritInt(l, "tc.includeHero.1to2", c => c.includeHero, (c, v) => c.includeHero = v, 2);
        AddCritInt(l, "tc.includeMinions.1to0", c => c.includeMinions, (c, v) => c.includeMinions = v, 0);
        AddCritInt(l, "tc.includeMinions.1to2", c => c.includeMinions, (c, v) => c.includeMinions = v, 2);
        AddCritInt(l, "tc.includeRemnants.1to0", c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0);
        AddCritInt(l, "tc.includeRemnants.1to2", c => c.includeRemnants, (c, v) => c.includeRemnants = v, 2);
        AddCritInt(l, "tc.maxTargets.0to1", c => c.maxTargets, (c, v) => c.maxTargets = v, 1);
        AddCritInt(l, "tc.maxTargets.0toMinus1", c => c.maxTargets, (c, v) => c.maxTargets = v, -1);
        AddCritInt(l, "tc.targetSelectMethod.0to1", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 1);
        AddCritInt(l, "tc.targetSelectMethod.0to4", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 4);
        AddCritInt(l, "tc.targetSelectMethod.0to6", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 6);
        AddCritInt(l, "tc.targetSelectMethod.0to7", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 7);
        AddCritInt(l, "tc.targetSelectMethod.0to9", c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 9);
        AddCommonCriteriaZeroMutations(l);
        AddCommonModifierAndResidueMutations(l);
        return l;
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        var m12 = Sor12Mutations();
        foreach (var m in m12) NegTruthCase(R, pool, "SOR12", m.Name, m.Mutate);
        var m36 = Sor36Mutations();
        foreach (var m in m36) NegTruthCase(R, pool, "SOR36", m.Name, m.Mutate);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 7 · NEG_RUNTIME：运行期 CardDef.TriggerAbilityIndices 与 truth 不符 ⇒ Drift+1、NotMine、零状态；还原恢复
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, string id, string name, Action<CardDef.TriggerAbilityIndexSpec> mutate, Action<CardDef.TriggerAbilityIndexSpec> undo)
    {
        ResetAll();
        var card = Get(pool, id);
        bool before = card != null && RuleCore.LineCPaidFrameOwnsForTest(card);
        var idx = card != null && card.TriggerAbilityIndices != null && card.TriggerAbilityIndices.Length > 0 ? card.TriggerAbilityIndices[0] : null;
        bool ownsAfter = true, snapNull = false, stateSame = false, restored = false; int oc = -1, fired = -1; bool activated = true; Lc c = null; string err = null;
        var ctx = NewCtx(pool, 527700 + _negSeq++); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        var u = PlaceReady(ctx, 0, 5, card); var s0 = USnap.Of(u); int rng0 = ctx.RandomNumbersIndex;
        try
        {
            mutate(idx);
            ownsAfter = RuleCore.LineCPaidFrameOwnsForTest(card);
            snapNull = RuleCore.LineCPaidFrameSnapshotForTest(card) == null;
            oc = RuleCore.LineCPaidTryExecuteForTest(ctx, 0, u, 605, out activated, out fired);
            c = Lc.Now();
            stateSame = USnap.Of(u).Same(s0) && ps.Faith == 20 && ps.SpiritStones == 20 && ctx.RandomNumbersIndex == rng0;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (idx != null) try { undo(idx); } catch (Exception e2) { err = (err ?? "") + " undo:" + e2.Message; } }
        restored = RuleCore.LineCPaidFrameOwnsForTest(card);
        R.Ok(err == null && idx != null && before && !ownsAfter && snapNull && oc == 0 && !activated && fired == 0 && stateSame && restored && c != null && c.Attempts == 1 && c.Drift == 1 && c.Runs == 0 && c.Passed == 0 && c.Rejected == 0 && c.Rows == 0 && c.Steps == 0 && c.Hits == 0 && c.PaidSpirit == 0 && c.FaithChecked == 0,
            "neg.runtimeProjection." + id + "." + name + ".drift1.notMine.zeroState.zeroRng.restored",
            "err=" + (err ?? "-") + " before=" + before + " ownsAfter=" + ownsAfter + " snapNull=" + snapNull + " outcome=" + oc + " activated=" + activated + " fired=" + fired + " stateSame=" + stateSame + " restored=" + restored + " lc=[" + (c == null ? "null" : c.Text()) + "]");
    }
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuntimeDriftCase(R, pool, "SOR12", "index[0].Ca.10to11", s => s.Ca = 11, s => s.Ca = 10);
        RuntimeDriftCase(R, pool, "SOR12", "index[0].TriggerValue.1to2", s => s.TriggerValue = 2, s => s.TriggerValue = 1);
        RuntimeDriftCase(R, pool, "SOR36", "index[0].Ca.10to11", s => s.Ca = 11, s => s.Ca = 10);
        RuntimeDriftCase(R, pool, "SOR36", "index[0].TriggerValue.8to9", s => s.TriggerValue = 9, s => s.TriggerValue = 8);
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
            R.Section("DATA.claimSurface.snapshots.regress", () => SectionData(R, pool));
            R.Section("POS.naturalPlay.SOR36", () => SectionPosSor36(R, pool));
            R.Section("POS.naturalPlay.SOR12", () => SectionPosSor12(R, pool));
            R.Section("NEG.resource.naturalPlay.rejectZeroEffect", () => SectionRejectNatural(R, pool));
            R.Section("EDGE.emptyAndBoundaryPools", () => SectionEdges(R, pool));
            R.Section("NEG.truthLeaf", () => SectionNegTruth(R, pool));
            R.Section("NEG.runtimeProjection", () => SectionNegRuntime(R, pool));
        }
        ResetAll();
        R.Finish();
    }
}
