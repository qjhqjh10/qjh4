// B562_AtomDamageBulk2_Assert.cs — 会话514 · 线 damage2b：普通战术 trigger0 伤害正文 · 晚位多原子混排帧（trigger0_tactic_atom_mix，Order=120）
//
// 被测产品：Core/StructuredAbility_AtomComposer_TacticAtomMix.cs（新文件；只注册 1 个入口帧；ca10 行调用既有 TacticDamageBulkHandler，其它行按内核同一注册 handler 序分派；
//   两枚私有封闭目标适配器 ta10_enemy_all_trait70_nocrop / ta30_enemy_unit_filtered_chosen 均走既有 ResolveUnitTargets）。
// 口径（会话514 最终）：旧 50 卡自然 owned/kinds 逐字不变；本帧自然新增恰 2 卡 —— SAU56 / GOF99（单 ability、全部 truth 行闭合＝整卡闭合）。多 ability 卡一律在卡闸整卡让路旧路：8901e35c…（ability[0] 正文＋ability[1] trigger605 付费段）实测 NotMine 零认领/零计数/零 Drift/零状态，不截胡旧路整卡结算（Unity [SOR1] 回归修复）。
//   · 夹具：真池 CardDatabase.Load + 真 truth；合成 DTO 只进内存；不写 truth/台账/Resources/旧断言。仅 Editor/ownerprobe L1，不是原版动态对拍/批验收。
//   · 注意：TacticAtomMixFrameDiagForTest 是「直接问本帧」的纯解码诊断，不看 Order 更早的帧；部分旧 owner 持有的卡（如 e3d67d86… Waaagh! Energy）
//     直接问本帧也会解码成功，但自然认领（StructuredAtomOwnsRowComposerTacticForTest / 生产 AtomComposerDecodeAnyFrame）先问更早帧 ⇒ 仍归旧帧、kinds 不变。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B562_AtomDamageBulk2_Assert
{
    const string Tag = "B562MIX";
    const int SeedBase = 562000;
    const string KDmg = "TacticDamageBulk.Damage";
    const string KDestroy = "LineA.Destroy";
    const string KRemove = "LineA.RemoveTrait";

    // s513 收尾后的自然认领 53 = 旧 50（逐 id + truth 行序 kinds，逐字钉住） + 本帧新增 3。（会话514 最终：本帧实际新增 2 张单 ability，另加 costchange 他线 Peer3，见 New3 下方注释；8901e35c… 多 ability 让路旧路。）
    static readonly string[] Old50 = {
        "24fcaf45556573549b922c06cad3aa2c=>LineA.Destroy,LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead=>LineA.Reanimate",
        "453b0e8f88e094a17866a6979f389ef5=>TacticDamageBulk.Damage",
        "468db99b4b10d0745bab346df37d3fb2=>TacticDamageBulk.Damage",
        "708c0306e73fd494eb0f718ddaeea48a=>TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37=>LineA.FixedDamage,BuffOthers2.AddStats",
        "9c3562ffa183ede41b1626d9c9dc1e2f=>LineA.SummonFixed",
        "9e0eecf8cb9a8df49bf18cc5d9051109=>BuffOthers2.AddStats,BuffOthers2.AddStats",
        "9f75a6fe11922eb409ffbad4ecdeb405=>BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "AM39=>TacticDamageBulk.Damage",
        "AM47=>TacticUtility.ResetDuty,LineA.DrawExpanded",
        "ASH39=>AddTrait,LineA.Stun",
        "ASH49=>TacticDamageBulk.Damage",
        "ASH50=>Heal,AddTrait",
        "BL44=>AddTrait,AddTrait",
        "BL52=>TacticDamageBulk.Damage",
        "DA41=>Heal,LineA.BuffMana",
        "DA58=>LineA.Destroy,LineA.BuffMana,LineA.BuffMana",
        "DA59=>LineA.BuffMana,LineA.BuffMana",
        "EC37=>LineA.FixedDamage,LineA.Draw",
        "GOF32=>TacticDamageBulk.Damage",
        "GOF35=>BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "GOF44=>TacticDamageBulk.Damage",
        "GOF53=>TacticUtility.HandBuffCost",
        "GSC40=>TacticDamageBulk.Damage",
        "SAU41=>LineA.Reanimate",
        "SAU43=>AddTrait,LineA.RemoveTrait,LineA.RemoveTrait",
        "SAU46=>LineA.SummonFixed,LineA.SummonFixed,LineA.VfxOnly",
        "SAU49=>LineA.Reanimate",
        "SOR46=>AddTrait,AddTrait",
        "SOR52=>TacticDamageBulk.Damage",
        "SOR60=>AddStats,AddStats,LineA.BuffMana",
        "SOR61=>TacticUtility.HandBuffCost",
        "SOR75=>AddTrait,Heal",
        "TAU45=>LineA.Stun,AddTrait",
        "TL43=>Heal,AddStats",
        "TL45=>AddTrait,AddStats",
        "TL46=>TacticDamageBulk.Damage",
        "UM34=>TacticDamageBulk.Damage",
        "UM37=>TacticDamageBulk.Damage",
        "UM42=>AddTrait,AddStats",
        "UM54=>AddStats,AddTrait",
        "a84a5b49f0ca9144585058db6987c2a0=>TacticDamageBulk.Damage",
        "cc11838649ff68a40b7d5d2b9fccd2bc=>BuffOthers2.AddStats,TacticUtility.ResetDuty",
        "d3e99cb18b8cbba4081486f57f510f75=>TacticDamageBulk.Damage",
        "e3b5735d801fcbd49aa8d3975a5b0c31=>LineA.FixedDamage,BuffOthers2.AddTrait",
        "e3d67d86f73f7564eb0bf886ec848af6=>LineA.FixedDamage,BuffOthers2.AddStats",
        "e59ac9e46f4ea804784e954c3b820e77=>LineA.SummonFixed,LineA.SummonFixed",
        "f45dd53721b645b4ab45d334edb986af=>TacticDamageBulk.Damage",
        "f8260229254a09746af6d9ff7a9b0b54=>BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
    };
    static readonly string[] New3 = {
        "GOF99=>TacticDamageBulk.Damage,LineA.RemoveTrait",
        "SAU56=>LineA.Destroy,TacticDamageBulk.Damage",
    };
    // 会话514 合并世界最小适配（最终口径，仅期望）：主仓并入 costchange 线（trigger0_tactic_costchange_bulk，Order=-20）的 3 张自然认领卡 ⇒ 旧 50 + 本帧 New3（2 张单 ability：SAU56/GOF99）+ 他线 Peer3（3 张）= 55。他线 3 张逐 id + truth 行序 kinds 钉死（实测，非放宽）：ASH36 与隐藏 7c45a641… 为 [LineA.Recall,TacticCostChange.BuffEffectCost]、UM62 为 [TacticCostChange.BuffEffectCost,LineA.DrawExpanded]；本帧自有计数/断言除多 ability 改钉让路外不动。原 8901e35c… 多 ability 已由产品卡闸整卡让路旧路，不属任何认领集合。
    static readonly string[] Peer3 = {
        "ASH36=>LineA.Recall,TacticCostChange.BuffEffectCost",
        "7c45a641ec845994097d185af58715f6=>LineA.Recall,TacticCostChange.BuffEffectCost",
        "UM62=>TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
    };
    // 会话515 最小原位适配：主仓并入 buffothers3 线（trigger0_tactic_buffothers3_bulk，Order=6）后自然认领 55→58；新增恰 3 张他线卡，逐 id + truth 行序 kinds 钉死（实测，非放宽）：隐藏 461354d9… Hardwired Destruction = [BuffOthers3.AddStats,BuffOthers3.AddStats]；55b8e3d2… Master of Arms = [BuffOthers3.AddTrait,BuffOthers3.AddStats]；GOF36 Scrag ’Em = [BuffOthers3.AddTrait,BuffOthers3.AddTrait]。本帧自有计数/断言不动。
    static readonly string[] PeerBuffOthers3 = {
        "461354d98aa5e3142afa4eb4922e5456=>BuffOthers3.AddStats,BuffOthers3.AddStats",
        "55b8e3d2040f86d4190ffb1a91abb5ed=>BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "GOF36=>BuffOthers3.AddTrait,BuffOthers3.AddTrait",
    };
    // 会话516 最小原位适配：合并 4 条新线后全池自然认领 58→76；新增恰 18 张他线卡（含 eventctx EC40/UM39），逐 id + truth 行序 kinds 钉死（实测）：
    // 会话517 Wave2 最小原位适配（三试点合并实测）：全池自然认领仍 76；Peer516Delta18 中 6 项 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… =>Draw（P-DRAW）；GSC59=>Damage、GOF30=>Damage,Stun（P-DMG）；Old50/New3/Peer3/PeerBuffOthers3 逐字不变。
    static readonly string[] Peer516Delta18 = {
        "3e99603a7b7b2c54c8f1ad40250ee2ae=>LineA.DrawExpanded,TacticCostChange.PrevFilteredCost",
        "508002f5d7ee54f4686aefa2e6adce41=>BuffOthers3.AddStats,BuffOthers3.AddTrait",
        "8425b809e9e64e24f9035f709f5aaee4=>BuffOthers3.AddStats,BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "9f4e1b7ea9f00da458c6a859a4e958c8=>BuffOthers3.AddStats,BuffOthers3.AddTrait",
        "ASH53=>Draw",
        "GOF30=>Damage,Stun",
        "GSC59=>Damage",
        "SAU58=>TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "SOR58=>Draw",
        "b14d1db2b0730d649b3bec35af100363=>BuffOthers3.AddTrait",
        "b3dce3f10cc118541910156ec8da1d9b=>LineA.DrawExpanded,TacticCostChange.BuffEffectCost",
        "c4ff279078605aa42942c8dd16b77147=>Draw",
        "cbc9d98e39cc7fb4fa6f94c7e69bda18=>LineA.CreateFixed,TacticCostChange.HandBuffCost",
        "dcbd28525888ce54aaa93a47ba4de1e6=>Draw",
        "e874c2bd84895e64694daa44bd5fd5c2=>BuffOthers3.AddStats",
        "ef596edae1828bd46bfc4348535a3acc=>BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "EC40=>LineA.FixedDamage,EventCtx.FollowUpSchedule",
        "UM39=>EventCtx.FollowUpSchedule",
    };

    // ── 计数（本帧独立 + 既有 damage2 handler 自身计数 + 内置 v23 九计数 + 旧 _atomKit/v21 + LineA.Destroy 自身计数；全只读 ForTest）──────────
    sealed class Kit
    {
        public int MixRuns, MixSteps, MixHits, MixDeclined, MixDrift;
        public int D2Runs, D2Steps, D2Hits, D2Declined, D2Drift, D2Rolls;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr, V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
        public int DsRows, DsCalls, DsDestroyed, DsDead, DsInvuln, DsRemnants, DsOther, DsLastDT, DsDec, DsLastTrig, DsLastSrc;
    }
    static Kit Now()
    {
        return new Kit
        {
            MixRuns = RuleCore.StructuredTacticAtomMixRunsForTest, MixSteps = RuleCore.StructuredTacticAtomMixStepsForTest, MixHits = RuleCore.StructuredTacticAtomMixHitsForTest, MixDeclined = RuleCore.StructuredTacticAtomMixDeclinedForTest, MixDrift = RuleCore.StructuredTacticAtomMixDriftRejectsForTest,
            D2Runs = RuleCore.StructuredTacticDamageBulkRunsForTest, D2Steps = RuleCore.StructuredTacticDamageBulkStepsForTest, D2Hits = RuleCore.StructuredTacticDamageBulkHitsForTest, D2Declined = RuleCore.StructuredTacticDamageBulkDeclinedForTest, D2Drift = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest, D2Rolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest, BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest, BHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest, OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest, V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
            DsRows = RuleCore.StructuredAtomDestroyRowsForTest, DsCalls = RuleCore.StructuredAtomDestroyCallsForTest, DsDestroyed = RuleCore.StructuredAtomDestroyedForTest, DsDead = RuleCore.StructuredAtomDestroySkippedDeadForTest, DsInvuln = RuleCore.StructuredAtomDestroySkippedInvulnerableForTest, DsRemnants = RuleCore.StructuredAtomDestroyedRemnantForTest, DsOther = RuleCore.StructuredAtomDestroySkippedOtherForTest,
            DsLastDT = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, DsDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest, DsLastTrig = RuleCore.StructuredAtomDestroyLastTriggerForTest, DsLastSrc = RuleCore.StructuredAtomDestroyLastActingSourceForTest,
        };
    }
    static bool BuiltinSame(Kit a, Kit b)
    {
        return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BDrift == b.BDrift && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStatHits == b.BStatHits && a.BTraitHits == b.BTraitHits;
    }
    static bool LegacySame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static bool D2CoreSame(Kit a, Kit b) { return a.D2Runs == b.D2Runs && a.D2Steps == b.D2Steps && a.D2Hits == b.D2Hits && a.D2Declined == b.D2Declined && a.D2Drift == b.D2Drift; }
    static bool DestroySame(Kit a, Kit b)
    {
        return a.DsRows == b.DsRows && a.DsCalls == b.DsCalls && a.DsDestroyed == b.DsDestroyed && a.DsDead == b.DsDead && a.DsInvuln == b.DsInvuln && a.DsRemnants == b.DsRemnants && a.DsOther == b.DsOther && a.DsLastDT == b.DsLastDT && a.DsDec == b.DsDec && a.DsLastTrig == b.DsLastTrig && a.DsLastSrc == b.DsLastSrc;
    }
    static string KDelta(Kit b, Kit a)
    {
        return "mix[runs+" + (a.MixRuns - b.MixRuns) + " steps+" + (a.MixSteps - b.MixSteps) + " hits+" + (a.MixHits - b.MixHits) + " declined+" + (a.MixDeclined - b.MixDeclined) + " drift+" + (a.MixDrift - b.MixDrift) + "]"
            + " dmg2[run+" + (a.D2Runs - b.D2Runs) + " steps+" + (a.D2Steps - b.D2Steps) + " hits+" + (a.D2Hits - b.D2Hits) + " decl+" + (a.D2Declined - b.D2Declined) + " drift+" + (a.D2Drift - b.D2Drift) + " rolls+" + (a.D2Rolls - b.D2Rolls) + "]"
            + " builtinSame=" + BuiltinSame(b, a) + " legacySame=" + LegacySame(b, a)
            + " destroy[rows+" + (a.DsRows - b.DsRows) + " calls+" + (a.DsCalls - b.DsCalls) + " destroyed+" + (a.DsDestroyed - b.DsDestroyed) + " dead+" + (a.DsDead - b.DsDead) + " invuln+" + (a.DsInvuln - b.DsInvuln) + " remnants+" + (a.DsRemnants - b.DsRemnants) + " other+" + (a.DsOther - b.DsOther) + " lastDT=" + a.DsLastDT + " dec=" + a.DsDec + " trig=" + a.DsLastTrig + " src=" + a.DsLastSrc + "]";
    }
    /// <summary>一次成功 Dispatch 的帧级口径：本帧 runs+1/steps+hits/declined 按期望；自有 Drift 不增；damage2 帧计数（runs/steps/hits/declined/drift）不被本帧触碰；内置九计数与旧 _atomKit/v21 全同。Rolls/LineA.Destroy 自身计数另行断言。</summary>
    static bool ExecMix(Kit b, Kit a, int steps, int hits, int declined)
    {
        return a.MixRuns - b.MixRuns == 1 && a.MixSteps - b.MixSteps == steps && a.MixHits - b.MixHits == hits && a.MixDeclined - b.MixDeclined == declined && a.MixDrift - b.MixDrift == 0 && D2CoreSame(b, a) && BuiltinSame(b, a) && LegacySame(b, a);
    }
    /// <summary>零执行/拒认/仅解码：一切计数逐字不变（含 rolls 与 Destroy 自身计数）。</summary>
    static bool Pure(Kit b, Kit a)
    {
        return a.MixRuns == b.MixRuns && a.MixSteps == b.MixSteps && a.MixHits == b.MixHits && a.MixDeclined == b.MixDeclined && a.MixDrift == b.MixDrift && D2CoreSame(b, a) && a.D2Rolls == b.D2Rolls && BuiltinSame(b, a) && LegacySame(b, a) && DestroySame(b, a);
    }

    // ── 夹具 ─────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B562_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int ranged = 1)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B562_HERO0") }, new List<CardDef> { Hero("B562_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Stat(UnitState u)
    {
        return u == null ? "null" : (u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " stl=" + u.KwValue(KeywordTable.Stealth) + " hasStl=" + (u.Has(KeywordTable.Stealth) ? 1 : 0) + " tmp=" + Tmp(u));
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }

    static bool Try(BattleContext ctx, CardDef card, UnitState chosen, out int fired, out string why)
    {
        why = null; fired = 0;
        var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
        if (tc == null) { why = "no truth"; return false; }
        return RuleCore.TacticAtomMixTryExecuteForTest(ctx, 0, card, tc, chosen, out fired);
    }

    // ── 合成 truth DTO（只进内存）─────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10EnemyAllClean() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10Trait70() { var c = Ta10EnemyAllClean(); c.traitsFilter = 70; return c; }
    static CardAbilitiesTruth.CriteriaDto Ta30EnemyFiltered() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }; }
    static CardAbilitiesTruth.DamageDto Dmg(int min, int max, int type, int vo) { return new CardAbilitiesTruth.DamageDto { minDamage = min, maxDamage = max, damageType = type, valueOptions = vo }; }
    static CardAbilitiesTruth.LogicDto RowDmgC(CardAbilitiesTruth.CriteriaDto c, int n) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = c, damage = Dmg(n, n, 0, 0) }; }
    static CardAbilitiesTruth.LogicDto RowDmg(int n) { return RowDmgC(Ta30(), n); }
    static CardAbilitiesTruth.LogicDto RowFilteredDmg(int n) { return RowDmgC(Ta30EnemyFiltered(), n); }
    static CardAbilitiesTruth.LogicDto RowDestroy() { return new CardAbilitiesTruth.LogicDto { chosenAbility = 110, targetCriteria = Ta30() }; }
    static CardAbilitiesTruth.LogicDto RowTrait70() { return new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = Ta10Trait70(), buff = new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 70 } }; }
    static CardAbilitiesTruth.LogicDto RowRange(int lo, int hi) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(lo, hi, 5, 90) }; }
    static CardAbilitiesTruth.AbilityDto Ab(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.AbilityDto[] abs) { return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = abs }; }
    static CardAbilitiesTruth.CardDto One(params CardAbilitiesTruth.LogicDto[] rows) { return Tc("B562_SYN", Ab(0, rows)); }
    static RuleCore.TacticAtomMixSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.TacticAtomMixDecodeTruthForTest(tc, out why); }

    static T Shallow<T>(T o) where T : class { return (T)typeof(T).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, null); }
    static CardAbilitiesTruth.CardDto CloneTc(CardAbilitiesTruth.CardDto t)
    {
        var c = Shallow(t);
        if (t.cardTraits != null) c.cardTraits = (CardAbilitiesTruth.CardTraitDto[])t.cardTraits.Clone();
        if (t.abilities != null)
        {
            c.abilities = new CardAbilitiesTruth.AbilityDto[t.abilities.Length];
            for (int ai = 0; ai < t.abilities.Length; ai++)
            {
                var a0 = t.abilities[ai]; if (a0 == null) continue;
                var a = Shallow(a0); c.abilities[ai] = a;
                if (a0.logic == null) continue;
                a.logic = new CardAbilitiesTruth.LogicDto[a0.logic.Length];
                for (int li = 0; li < a0.logic.Length; li++)
                {
                    var l0 = a0.logic[li]; if (l0 == null) continue;
                    var l = Shallow(l0); a.logic[li] = l;
                    if (l0.damage != null) l.damage = Shallow(l0.damage);
                    if (l0.targetCriteria != null) l.targetCriteria = Shallow(l0.targetCriteria);
                    if (l0.buff != null) l.buff = Shallow(l0.buff);
                    if (l0.heal != null) l.heal = Shallow(l0.heal);
                }
            }
        }
        return c;
    }

    // ==================================================================================================
    //  DATA：全池自然认领精确枚举（合并世界 55 = 旧 50 逐字 + 本帧新 2 + costchange 他线 3，均逐 id/kinds；8901e35c… 多 ability 让路不认领）/ 行级路由读数 / 旧 owner 让路
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var actual = new List<string>(); int badSnap = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (snap == null || snap.Length != 1 || snap[0] == null || snap[0].StepKinds == null || snap[0].StepKinds.Length == 0) { badSnap++; actual.Add(c.Id + "=><bad-snapshot>"); continue; }
            actual.Add(c.Id + "=>" + string.Join(",", snap[0].StepKinds));
        }
        actual.Sort(StringComparer.Ordinal);
        var exp = new List<string>(Old50); exp.AddRange(New3); exp.AddRange(Peer3); exp.AddRange(PeerBuffOthers3); exp.AddRange(Peer516Delta18); exp.Sort(StringComparer.Ordinal);
        string aStr = string.Join(" | ", actual.ToArray()), eStr = string.Join(" | ", exp.ToArray());
        R.Ok(badSnap == 0 && actual.Count == 76 && aStr == eStr, "data.census.fullPoolNaturalOwned.exact58.old50Literal.new2OwnSingleAbilityPlusPeer3CostChangePlusPeer3BuffOthers3Exact", "owned=" + actual.Count + " badSnap=" + badSnap + (aStr == eStr ? "" : " actual={" + aStr + "} expected={" + eStr + "}"));
        R.Ok(RuleCore.StructuredAtomRowComposerDriftForTest == 2 && RuleCore.StructuredTacticAtomMixDriftRejectsForTest == 0, "data.census.kernelKnownBoundaryDriftStill2.mixOwnDrift0.noDriftIncrement", "kernelDrift=" + RuleCore.StructuredAtomRowComposerDriftForTest + " mixDrift=" + RuleCore.StructuredTacticAtomMixDriftRejectsForTest);

        // 旧 50 每张逐条复核：owned=true 且 kinds 逐字==基线（含 s513 BuffOthers2 的 7 张、damage2 的 16 张、utility3 等）
        int oldOk = 0; var oldBad = new StringBuilder();
        foreach (var kv in Old50)
        {
            int p = kv.IndexOf("=>", StringComparison.Ordinal); string id = kv.Substring(0, p), kinds = kv.Substring(p + 2);
            var c = Get(pool, id);
            if (c == null) { oldBad.Append(id).Append("(missing) "); continue; }
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            bool ok = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && snap != null && snap.Length == 1 && snap[0] != null && snap[0].StepKinds != null && string.Join(",", snap[0].StepKinds) == kinds;
            if (ok) oldOk++; else oldBad.Append(id).Append("(was ").Append(kinds).Append(" now ").Append(snap != null && snap.Length == 1 && snap[0] != null && snap[0].StepKinds != null ? string.Join(",", snap[0].StepKinds) : "none").Append(") ");
        }
        R.Ok(oldOk == 50, "data.old50.eachStillOwned.kindsVerbatimUnchanged", "oldOk=" + oldOk + "/50 " + oldBad.ToString());
        // 三张原在 s513 BuffOthers2 owner 手里（damage2 直接问会拒/或也会解）的卡：自然 owner 仍是 Order=5 旧帧 kinds，不被本帧抢
        var waa = Get(pool, "e3d67d86f73f7564eb0bf886ec848af6"); var war = Get(pool, "e3b5735d801fcbd49aa8d3975a5b0c31"); var spi = Get(pool, "760bd3afde513774d96d6492f995fd37");
        R.Ok(waa != null && war != null && spi != null
            && string.Join(",", RuleCore.StructuredAtomRowComposerSnapshotForTest(waa)[0].StepKinds) == "LineA.FixedDamage,BuffOthers2.AddStats"
            && string.Join(",", RuleCore.StructuredAtomRowComposerSnapshotForTest(war)[0].StepKinds) == "LineA.FixedDamage,BuffOthers2.AddTrait"
            && string.Join(",", RuleCore.StructuredAtomRowComposerSnapshotForTest(spi)[0].StepKinds) == "LineA.FixedDamage,BuffOthers2.AddStats",
            "data.s513BuffOthers2Cards.waaagh/warHowl/spiritLeech.naturalOwnerStillOrder5Frame.kindsUnchanged", waa != null ? string.Join(",", RuleCore.StructuredAtomRowComposerSnapshotForTest(waa)[0].StepKinds) : "missing");

        // 新增整卡逐 id + kinds + 行序细节（顺序路由直接问本帧；这三张同时自然 owned）
        var sau = Get(pool, "SAU56"); var gof = Get(pool, "GOF99"); var fury = Get(pool, "8901e35c5de30eb48804da6651cfb132");
        if (sau == null || gof == null || fury == null) { R.Ok(false, "data.new3.cardsInPool", "missing"); return; }
        string dSau = RuleCore.TacticAtomMixFrameDiagForTest(sau), dGof = RuleCore.TacticAtomMixFrameDiagForTest(gof), dFury = RuleCore.TacticAtomMixFrameDiagForTest(fury);
        R.Ok(dSau == "PLAN rows=2 projection=ok | step0=LineA.Destroy@ta30_chosen | step1=TacticDamageBulk.Damage@ta110_adjacent_to_chosen", "data.new.SAU56.MethodicalDestruction.rows2.DestroyThenDamage.ta110", dSau);
        R.Ok(dGof == "PLAN rows=2 projection=ok | step0=TacticDamageBulk.Damage@ta10_allfiltered_clean | step1=LineA.RemoveTrait@ta10_enemy_all_trait70_nocrop", "data.new.GOF99.SkragEveryStash.rows2.DamageThenRemoveStealth.trait70Adapter", dGof);
        // 会话514 最终口径：8901e35c… truth 含 ability[0] trigger0 正文＋ability[1] trigger605 UseFaith 付费段，多 ability ⇒ 产品卡闸整卡让路旧路（不再正文级认领/不截胡旧路整卡结算）。
        R.Ok(dFury.StartsWith("NOTMINE: abilities[1] 存在（trigger=605", StringComparison.Ordinal) && dFury.IndexOf("多 ability 卡整卡让路旧路", StringComparison.Ordinal) >= 0 && dFury.IndexOf("不截胡、不半执行", StringComparison.Ordinal) >= 0, "data.new.8901e35c.FuryOfTheRighteous.notMineWholeCard.multiAbilityYieldsToOldRoute.trigger605", dFury);
        string furyWhy; var sSau = Snap(CardAbilitiesTruth.Find("SAU56"), out _); var sGof = Snap(CardAbilitiesTruth.Find("GOF99"), out _); var sFury = Snap(CardAbilitiesTruth.Find("8901e35c5de30eb48804da6651cfb132"), out furyWhy);
        R.Ok(sSau != null && sSau.RowCount == 2 && sSau.Kind[0] == KDestroy && sSau.Kind[1] == KDmg && sSau.CaNum[0] == 110 && sSau.CaNum[1] == 10 && sSau.Ta[0] == 30 && sSau.Ta[1] == 110 && sSau.DmgRange[1] == 1 && sSau.DmgAmount[1] == 2 && sSau.DmgMax[1] == 3 && sSau.DmgType[1] == 5 && sSau.DmgVo[1] == 90 && !string.IsNullOrEmpty(sSau.RowLogicCanons[0]) && !string.IsNullOrEmpty(sSau.RowLogicCanons[1]),
            "data.new.SAU56.snapshot.kindsDestroy+Dmg.ta30_110.range2_3.vo90.type5", sSau == null ? "null" : ("rows=" + sSau.RowCount + " kinds=" + string.Join(",", sSau.Kind) + " ca=" + string.Join(",", sSau.CaNum) + " ta=" + string.Join(",", sSau.Ta) + " amt=" + sSau.DmgAmount[1] + ".." + sSau.DmgMax[1]));
        R.Ok(sGof != null && sGof.RowCount == 2 && sGof.Kind[0] == KDmg && sGof.Kind[1] == KRemove && sGof.CaNum[0] == 10 && sGof.CaNum[1] == 30 && sGof.Ta[0] == 10 && sGof.Ta[1] == 10 && sGof.DmgRange[0] == 0 && sGof.DmgAmount[0] == 1 && sGof.Ta[1] == 10 && sGof.Shape[1] == "ta10_enemy_all_trait70_nocrop" && !string.IsNullOrEmpty(sGof.RowLogicCanons[1]),
            "data.new.GOF99.snapshot.kindsDmg+RemoveTrait.fixed1AllEnemies.thenStealthCarriersOnly", sGof == null ? "null" : ("rows=" + sGof.RowCount + " kinds=" + string.Join(",", sGof.Kind) + " shape1=" + sGof.Shape[1]));
        // 会话514 最终口径：多 ability 整卡拒绝，快照必须 null（不得只返回 ability[0] 的半张快照）；拒因点名 abilities[1] trigger605。
        R.Ok(sFury == null && furyWhy != null && furyWhy.IndexOf("abilities[1] 存在（trigger=605", StringComparison.Ordinal) >= 0 && furyWhy.IndexOf("整卡让路旧路", StringComparison.Ordinal) >= 0, "data.new.8901e35c.snapshot.multiAbility.wholeNotMine.noHalfAbility0Snapshot", "snap=" + (sFury == null ? "null" : "accepted") + " why=" + furyWhy);
        // 行级路由读数（真卡；只读）
        string w;
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(sau, 0, 0, out w) == "Accepted:" + KDestroy + ":ta30_chosen" && RuleCore.TacticAtomMixRowDecodeForTest(sau, 0, 1, out w) == "Accepted:" + KDmg + ":ta110_adjacent_to_chosen", "data.row.SAU56.lg0.Destroy@ta30.lg1.Dmg@ta110", w ?? "");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(gof, 0, 0, out w) == "Accepted:" + KDmg + ":ta10_allfiltered_clean" && RuleCore.TacticAtomMixRowDecodeForTest(gof, 0, 1, out w) == "Accepted:" + KRemove + ":ta10_enemy_all_trait70_nocrop", "data.row.GOF99.lg0.Dmg@clean.lg1.RemoveTrait@trait70", w ?? "");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(fury, 0, 0, out w) == "Accepted:" + KDmg + ":ta30_enemy_unit_filtered_chosen", "data.row.8901e35c.lg0.Dmg@filteredTa30", w ?? "");
        // 半合法：伤害行本身可被既有 damage2 原子接受，但整卡第二行被既有原子/目标面拒绝 ⇒ 本帧整卡 NotMine（不半执行）
        var gof30 = Get(pool, "GOF30"); var ash46 = Get(pool, "ASH46"); var ec41 = Get(pool, "EC41"); var gof41 = Get(pool, "GOF41");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(gof30, 0, 0, out w) == "Accepted:" + KDmg + ":ta30_chosen" && RuleCore.TacticAtomMixRowDecodeForTest(gof30, 0, 1, out w) == "Rejected" && w != null && w.IndexOf("LineA.Stun", StringComparison.Ordinal) >= 0 && RuleCore.TacticAtomMixFrameDiagForTest(gof30).StartsWith("NOTMINE", StringComparison.Ordinal),
            "data.halfLegal.GOF30.row0DamageAccepted.row1Fm1StunRejectedByExistingAtom.wholeNotMine", w ?? "");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(ash46, 0, 0, out w) == "Accepted:" + KDmg + ":ta10_enemy_all_random_crop" && RuleCore.TacticAtomMixRowDecodeForTest(ash46, 0, 1, out w) == "Rejected" && RuleCore.TacticAtomMixFrameDiagForTest(ash46).IndexOf("logic[1] targetCriteria", StringComparison.Ordinal) >= 0, "data.halfLegal.ASH46.row0DamageAccepted.row1Ca260NoHandler.wholeNotMine", w ?? "");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(ec41, 0, 0, out w) == "Accepted:" + KDmg + ":ta10_allfiltered_clean" && RuleCore.TacticAtomMixRowDecodeForTest(ec41, 0, 1, out w) == "Rejected" && RuleCore.TacticAtomMixFrameDiagForTest(ec41).IndexOf("不在已注册原子", StringComparison.Ordinal) >= 0, "data.halfLegal.EC41.row0DamageAccepted.row1Bt8MarkOfChaosNoAtom.wholeNotMine", w ?? "");
        R.Ok(RuleCore.TacticAtomMixRowDecodeForTest(gof41, 0, 0, out w) == "Accepted:" + KDmg + ":ta10_enemy_all_random_crop" && RuleCore.TacticAtomMixRowDecodeForTest(gof41, 0, 1, out w) == "Rejected" && RuleCore.TacticAtomMixFrameDiagForTest(gof41).IndexOf("不在已注册原子", StringComparison.Ordinal) >= 0, "data.halfLegal.GOF41.row0RangeDamageAccepted.row1Ca260EnchantNoAtom.wholeNotMine", w ?? "");
        // 旧结构化 owner / 付费帧 / 旧通用原子 lane 让路（纯读；不抢）
        R.Ok(RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "AM53")).IndexOf("structured_damageheal", StringComparison.Ordinal) >= 0 && RuleCore.LineCPaidTacticFrameOwnsForTest(Get(pool, "SOR53")) && RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "SOR53")).IndexOf("abilities[1] 存在（trigger=605", StringComparison.Ordinal) >= 0 && RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "SOR43")).IndexOf("旧通用原子", StringComparison.Ordinal) >= 0 && RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "TL42")).IndexOf("旧通用原子", StringComparison.Ordinal) >= 0,
            "data.legacyYield.AM53_structuredDamageHeal.SOR53_multiAbilityGateThenOldPaidStillOwns_DiagNowCardGate.SOR43_TL42_legacyAtomLane.notMineHere", "AM53=" + RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "AM53")) + " | SOR53=" + RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "SOR53")) + " | SOR43=" + RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "SOR43")) + " | TL42=" + RuleCore.TacticAtomMixFrameDiagForTest(Get(pool, "TL42")));
    }

    // ==================================================================================================
    //  POS_LIVE：三张新卡真池 CardDef + live truth；直驱本帧 + 生产 PlayCard 自然打出
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var SAU56 = Get(pool, "SAU56"); var GOF99 = Get(pool, "GOF99"); var fury = Get(pool, "8901e35c5de30eb48804da6651cfb132");
        if (SAU56 == null || GOF99 == null || fury == null) { R.Ok(false, "pos.setup.cards", "missing"); return; }

        // ── S1 · SAU56 Methodical Destruction 直驱：先摧毁点定敌方单位（CtlDestroyOne，不经 Hurt），再对其左右邻格（预解于摧毁前）各掷 [2,3] 火焰伤害 ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 1);
            var far = Place(ctx, 1, 0, FakeUnit("B562_S1_FAR", 4, 4)); var outer = Place(ctx, 1, 1, FakeUnit("B562_S1_OUTER", 3, 6)); var anchor = Place(ctx, 1, 2, FakeUnit("B562_S1_ANCHOR", 2, 6)); var inner = Place(ctx, 1, 3, FakeUnit("B562_S1_INNER", 2, 6)); var own = Place(ctx, 0, 2, FakeUnit("B562_S1_OWN", 2, 6));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health;
            if (far == null || outer == null || anchor == null || inner == null || own == null) { R.Ok(false, "pos.SAU56.setup", "missing"); return; }
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, SAU56, anchor, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            int dOuter = 6 - outer.Health, dInner = 6 - inner.Health;
            bool state = !anchor.IsAlive && anchor.Health <= 0 && outer.IsAlive && inner.IsAlive && dOuter >= 2 && dOuter <= 3 && dInner >= 2 && dInner <= 3 && outer.MaxHealth == 6 && inner.MaxHealth == 6 && outer.Armor == 0 && inner.Armor == 0 && Tmp(outer) == 0 && Tmp(inner) == 0
                && far.Health == 4 && far.MaxHealth == 4 && own.Health == 6 && h0.Health == h0hp && h1.Health == h1hp;
            int iStep0 = LogIdx(ctx, ev0, "[TacticAtomMix]·SAU56·step0"), iStep1 = LogIdx(ctx, ev0, "[TacticAtomMix]·SAU56·step1");
            bool logs = iStep0 >= 0 && iStep1 > iStep0 && CountLog(ctx, ev0, "[TacticAtomMix]·SAU56·step0：ca110 Destroy（LineA.Destroy") == 1 && CountLog(ctx, ev0, "[TacticAtomMix]·SAU56·step1：ca10 doDamage（TacticDamageBulk · ta110_adjacent_to_chosen") == 1 && CountLog(ctx, ev0, "唯一原语 Hurt") == 2 && CountLog(ctx, ev0, "[TacticAtomMix]·SAU56·tactic：trigger0_tactic_atom_mix") == 1 && CountLog(ctx, ev0, "fired=3）") >= 1;
            bool kit = ExecMix(k0, k1, 2, 3, 0) && k1.D2Rolls - k0.D2Rolls == 2 && k1.DsRows - k0.DsRows == 1 && k1.DsCalls - k0.DsCalls == 1 && k1.DsDestroyed - k0.DsDestroyed == 1 && k1.DsDead == k0.DsDead && k1.DsInvuln == k0.DsInvuln && k1.DsRemnants == k0.DsRemnants && k1.DsOther == k0.DsOther && k1.DsLastDT == 30 && k1.DsDec == 1 && k1.DsLastTrig == 0 && k1.DsLastSrc == 0;
            R.Ok(ok && fired == 3 && state && ctx.RandomNumbersIndex - ri0 == 2, "pos.SAU56.direct.fired3(kill1+dmg2).anchorDestroyed.adjacentOuterInnerEachRoll2..3.far/own/warlordsUntouched", "ok=" + ok + " fired=" + fired + " why=" + why + " dOuter=" + dOuter + " dInner=" + dInner + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(anchor) + " | " + Stat(outer) + " | " + Stat(inner) + " | " + Stat(far) + " | " + Stat(own));
            R.Ok(kit, "pos.SAU56.direct.counters.mixRun1_Steps2_Hits3.d2HandlerRolls+2.d2FrameCountersUntouched.destroyOwn+1.deathType30.builtin/legacyUnchanged", KDelta(k0, k1));
            R.Ok(logs, "pos.SAU56.direct.logs.step0LineADestroyBefore.step1TacticDamageBulk.HurtOnlyForTwoNeighbours", "iStep0=" + iStep0 + " iStep1=" + iStep1 + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt") + " summary=" + CountLog(ctx, ev0, "[TacticAtomMix]·SAU56·tactic：trigger0_tactic_atom_mix"));
        }
        // ── S2 · SAU56 生产入口自然 PlayCard（真手牌 → TryExecuteStructuredAtomTactic → 本帧）；付 7 能 ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 2); var p0 = ctx.Players[0];
            var far = Place(ctx, 1, 0, FakeUnit("B562_S2_FAR", 4, 4)); var outer = Place(ctx, 1, 1, FakeUnit("B562_S2_OUTER", 3, 6)); var anchor = Place(ctx, 1, 2, FakeUnit("B562_S2_ANCHOR", 2, 6)); var inner = Place(ctx, 1, 3, FakeUnit("B562_S2_INNER", 2, 6)); var own = Place(ctx, 0, 2, FakeUnit("B562_S2_OWN", 2, 6));
            var h0n = ctx.Players[0].Warlord; var h1n = ctx.Players[1].Warlord; int h0n0 = h0n.Health, h1n0 = h1n.Health;
            p0.Hand.Add(ctx.NewInstance(SAU56)); int idx = p0.Hand.Count - 1;
            int e0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 2, out placed, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            int dOuter = 6 - outer.Health, dInner = 6 - inner.Health;
            bool state = !anchor.IsAlive && outer.IsAlive && inner.IsAlive && dOuter >= 2 && dOuter <= 3 && dInner >= 2 && dInner <= 3 && far.Health == 4 && own.Health == 6 && h1n.Health == h1n0 && h0n.Health == h0n0;
            bool kit = ExecMix(k0, k1, 2, 3, 0) && k1.D2Rolls - k0.D2Rolls == 2 && k1.DsRows - k0.DsRows == 1 && k1.DsCalls - k0.DsCalls == 1 && k1.DsDestroyed - k0.DsDestroyed == 1 && k1.DsLastDT == 30 && k1.DsDec == 1;
            R.Ok(code == RuleCodes.OK && p0.Energy == e0 - 7 && p0.Energy == 13 && state && ctx.RandomNumbersIndex - ri0 == 2 && kit && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]·SAU56·tactic：trigger0_tactic_atom_mix") == 1,
                "pos.SAU56.natural.PlayCard.code0.paid7.destroyAnchor.damageBothNeighbours.mixRun1_Steps2_Hits3.d2Rolls2", "code=" + code + " energy=" + e0 + "→" + p0.Energy + " placed=" + placed + " dOuter=" + dOuter + " dInner=" + dInner + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(anchor) + " | " + Stat(outer) + " | " + Stat(inner) + " | " + KDelta(k0, k1));
        }
        // ── S3 · GOF99 Skrag Every Stash! 直驱：行0 对全体敌方（督军+随从+残骸）固定 1；行1 只对「行0 前带 stealth 的敌方目标」摘 stealth ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 10);
            var s1 = Place(ctx, 1, 1, FakeUnit("B562_S3_STEALTH_SURV", 2, 5)); s1.AddKeyword(KeywordTable.Stealth, 1);
            var s2 = Place(ctx, 1, 2, FakeUnit("B562_S3_STEALTH_HP1", 2, 1)); s2.AddKeyword(KeywordTable.Stealth, 1);
            var plain = Place(ctx, 1, 3, FakeUnit("B562_S3_PLAIN", 2, 5));
            var rem = Place(ctx, 1, 5, FakeUnit("B562_S3_REMNANT_STEALTH", 2, 3)); rem.IsRemnant = true; rem.AddKeyword(KeywordTable.Stealth, 1);
            var fs = Place(ctx, 0, 1, FakeUnit("B562_S3_FRIENDLY_STEALTH", 2, 5)); fs.AddKeyword(KeywordTable.Stealth, 1);
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, GOF99, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            bool state = s1.IsAlive && s1.Health == 4 && s1.MaxHealth == 5 && s1.Attack == 2 && Tmp(s1) == 0 && !s1.Has(KeywordTable.Stealth) && s1.KwValue(KeywordTable.Stealth) == 0 && s1.HasRemovedTrait(KeywordTable.Stealth)
                && !s2.IsAlive && s2.Health <= 0 && s2.Has(KeywordTable.Stealth)
                && plain.IsAlive && plain.Health == 4 && plain.Attack == 2 && Tmp(plain) == 0 && !plain.Has(KeywordTable.Stealth) && !plain.HasRemovedTrait(KeywordTable.Stealth)
                && rem.IsRemnant && rem.IsAlive && rem.Health == 2 && rem.MaxHealth == 3 && rem.Has(KeywordTable.Stealth) && rem.KwValue(KeywordTable.Stealth) == 1
                && fs.IsAlive && fs.Health == 5 && fs.Has(KeywordTable.Stealth) && fs.KwValue(KeywordTable.Stealth) == 1 && !fs.HasRemovedTrait(KeywordTable.Stealth)
                && h1.Health == 29 && h1.MaxHealth == 40 && h0.Health == h0hp && h0.MaxHealth == 40 && Tmp(h1) == 0;
            int iStep0 = LogIdx(ctx, ev0, "[TacticAtomMix]·GOF99·step0"), iStep1 = LogIdx(ctx, ev0, "[TacticAtomMix]·GOF99·step1");
            bool logs = iStep0 >= 0 && iStep1 > iStep0 && CountLog(ctx, ev0, "[TacticAtomMix]·GOF99·step0：ca10 doDamage（TacticDamageBulk · ta10_allfiltered_clean · 固定 Normal vo0/type0 1") == 1 && CountLog(ctx, ev0, "[TacticAtomMix]·GOF99·step1：ca30 buffOthers removeTrait(4) stealth(70)（LineA.RemoveTrait") == 1
                && CountLog(ctx, ev0, "「B562_S3_STEALTH_SURV」 ca30 buffOthers removeTrait(4) stealth(70)") == 1 && CountLog(ctx, ev0, "「B562_S3_STEALTH_HP1」 removeTrait(70 stealth) ⇒ 目标已死/已离场") == 1 && CountLog(ctx, ev0, "「B562_S3_REMNANT_STEALTH」 是残骸") == 1 && CountLog(ctx, ev0, "真正移除 1 · 未带/跳过 2") == 1 && CountLog(ctx, ev0, "fired=6）") >= 1;
            bool kit = ExecMix(k0, k1, 2, 6, 0) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1);
            R.Ok(ok && fired == 6 && state && ctx.RandomNumbersIndex == ri0, "pos.GOF99.direct.fired6(dmg5+remove1).allEnemiesHit1.survivingStealthStripped(wholly).deadStealthSkipped.remnantStealthNotStripped.friendlyStealthUntouched", "ok=" + ok + " fired=" + fired + " why=" + why + " | " + Stat(s1) + " | " + Stat(s2) + " | " + Stat(plain) + " | " + Stat(rem) + " | " + Stat(fs) + " | h1 " + Stat(h1));
            R.Ok(kit, "pos.GOF99.direct.counters.mixRun1_Steps2_Hits6.zeroRolls.zeroDestroy.zeroBuiltinLegacyDelta", KDelta(k0, k1));
            R.Ok(logs, "pos.GOF99.direct.logs.damageStepBeforeRemoveTraitStep.trait70Adapter.targetedOnlyStealthCarriers", "iStep0=" + iStep0 + " iStep1=" + iStep1 + " removeLog=" + CountLog(ctx, ev0, "整条移除（不论层数）") + " deadSkip=" + CountLog(ctx, ev0, "目标已死/已离场") + " remnantSkip=" + CountLog(ctx, ev0, "是残骸"));
        }
        // ── S4 · GOF99 生产入口自然 PlayCard（targeted=0 → targetSlot -1）；付 3 能 ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0];
            var s1 = Place(ctx, 1, 1, FakeUnit("B562_S4_STEALTH_SURV", 2, 5)); s1.AddKeyword(KeywordTable.Stealth, 1);
            var s2 = Place(ctx, 1, 2, FakeUnit("B562_S4_STEALTH_HP1", 2, 1)); s2.AddKeyword(KeywordTable.Stealth, 1);
            var plain = Place(ctx, 1, 3, FakeUnit("B562_S4_PLAIN", 2, 5));
            var fs = Place(ctx, 0, 1, FakeUnit("B562_S4_FRIENDLY_STEALTH", 2, 5)); fs.AddKeyword(KeywordTable.Stealth, 1);
            p0.Hand.Add(ctx.NewInstance(GOF99)); int idx = p0.Hand.Count - 1;
            int e0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = s1.IsAlive && s1.Health == 4 && !s1.Has(KeywordTable.Stealth) && s1.KwValue(KeywordTable.Stealth) == 0 && !s2.IsAlive && plain.IsAlive && plain.Health == 4 && fs.IsAlive && fs.Health == 5 && fs.Has(KeywordTable.Stealth) && ctx.Players[1].Warlord.Health == 29 && Tmp(s1) == 0 && Tmp(plain) == 0 && Tmp(ctx.Players[1].Warlord) == 0;
            bool kit = ExecMix(k0, k1, 2, 5, 0) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1);
            R.Ok(code == RuleCodes.OK && p0.Energy == e0 - 3 && p0.Energy == 17 && state && ctx.RandomNumbersIndex == ri0 && kit && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]·GOF99·tactic：trigger0_tactic_atom_mix") == 1,
                "pos.GOF99.natural.PlayCard.code0.paid3.allEnemiesHit1(hero+3Minions=4dmgHits).survivorStealthRemoved(+1).mixRun1_Steps2_Hits5.zeroRng", "code=" + code + " energy=" + e0 + "→" + p0.Energy + " placed=" + placed + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(s1) + " | " + Stat(s2) + " | " + Stat(plain) + " | " + Stat(fs) + " | " + KDelta(k0, k1));
        }
        // ── S5 · GOF99 边界：场上没有任何带 stealth 的敌方目标 ⇒ 行1 预解 Empty（合法零目标）仍整卡结算；行0 照常打督军 1；hits=1；不 declined ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 12);
            var plain = Place(ctx, 1, 1, FakeUnit("B562_S5_PLAIN", 2, 5)); var fs = Place(ctx, 0, 1, FakeUnit("B562_S5_FRIENDLY_STEALTH", 2, 5)); fs.AddKeyword(KeywordTable.Stealth, 1);
            var h1 = ctx.Players[1].Warlord; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, GOF99, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 2 && plain.Health == 4 && h1.Health == 29 && fs.Health == 5 && fs.Has(KeywordTable.Stealth) && ctx.RandomNumbersIndex == ri0 && ExecMix(k0, k1, 2, 2, 0) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1) && CountLog(ctx, ev0, "真正移除 0 · 未带/跳过 0") == 1,
                "pos.GOF99.edge.noEnemyStealth.row1EmptyLegal.wholeClaimed.fired2(hero+1minion).removeHits0.zeroRng", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(plain) + " | " + Stat(h1) + " | " + KDelta(k0, k1));
        }
        // ── S6 · 8901e35c Fury of the Righteous：多 ability（ability[0] trigger0 正文＋ability[1] trigger605 付费段）⇒ 卡闸整卡让路旧路；直驱本帧 NotMine，零状态零计数不半执行 ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 20);
            var e = Place(ctx, 1, 1, FakeUnit("B562_S6_TARGET", 2, 5)); var e2 = Place(ctx, 1, 2, FakeUnit("B562_S6_OTHER_ENEMY", 2, 5)); var fr = Place(ctx, 0, 1, FakeUnit("B562_S6_FRIENDLY", 2, 5));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, fury, e, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            bool state = e.IsAlive && e.Health == 5 && e.MaxHealth == 5 && e.Attack == 2 && e.RangedAttack == 1 && e.Armor == 0 && Tmp(e) == 0 && e.KwValue(KeywordTable.Stealth) == 0
                && e2.Health == 5 && e2.Attack == 2 && e2.RangedAttack == 1 && e2.MaxHealth == 5 && Tmp(e2) == 0 && fr.Health == 5 && fr.Attack == 2 && fr.RangedAttack == 1 && Tmp(fr) == 0 && h0.Health == h0hp && h1.Health == h1hp && Tmp(h0) == 0 && Tmp(h1) == 0;
            bool logs = CountLog(ctx, ev0, "[TacticAtomMix]") == 0 && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0 && CountLog(ctx, ev0, "[TacticDamageBulk]") == 0;
            R.Ok(!ok && fired == 0 && state && ctx.RandomNumbersIndex == ri0 && logs, "neg.8901e35c.multiAbility.direct.notMine.wholeCardYields.zeroHalfExec.zeroState.orNothingDamagedDormantNotApplied.zeroRng.zeroMixLogs", "ok=" + ok + " fired=" + fired + " why=" + why + " | " + Stat(e) + " | " + Stat(e2) + " | " + Stat(fr) + " | h1 " + Stat(h1) + " | rngΔ=" + (ctx.RandomNumbersIndex - ri0));
            R.Ok(Pure(k0, k1) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1) && logs, "neg.8901e35c.multiAbility.direct.counters.pureZeroMixRunsStepsHitsDeclinedDrift.zeroRolls.zeroDestroy.builtinLegacyUntouched", KDelta(k0, k1));
        }
        // ── S7 · 8901e35c 指向敌方督军（includeHero=1）或在场残骸（includeRemnants=1）：卡闸先行整卡 NotMine，不造成任何伤害/修正 ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 21); var h1 = ctx.Players[1].Warlord; var h0 = ctx.Players[0].Warlord; int riH = ctx.RandomNumbersIndex; Kit kH0 = Now(); int f; string w;
            bool okH = Try(ctx, fury, h1, out f, out w); Kit kH1 = Now();
            R.Ok(!okH && f == 0 && h1.Health == 30 && h1.MaxHealth == 40 && h1.Attack == 0 && Tmp(h1) == 0 && h0.Health == 34 && ctx.RandomNumbersIndex == riH && Pure(kH0, kH1) && kH1.D2Rolls == kH0.D2Rolls, "neg.8901e35c.multiAbility.heroTarget.notMine.zeroHalfExec.enemyWarlordStays30to30.noDormant.noRng.zeroCounters", "ok=" + okH + " fired=" + f + " h1 " + Stat(h1) + " h0 " + Stat(h0) + " | " + KDelta(kH0, kH1));
        }
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 22); var rem = Place(ctx, 1, 5, FakeUnit("B562_S7_REMNANT", 2, 3)); rem.IsRemnant = true; int ri0 = ctx.RandomNumbersIndex; Kit kR0 = Now(); int f; string w;
            bool okR = Try(ctx, fury, rem, out f, out w); Kit kR1 = Now();
            R.Ok(!okR && f == 0 && rem.IsRemnant && rem.IsAlive && rem.Health == 3 && rem.MaxHealth == 3 && rem.Attack == 2 && rem.RangedAttack == 1 && Tmp(rem) == 0 && ctx.RandomNumbersIndex == ri0 && Pure(kR0, kR1) && kR1.D2Rolls == kR0.D2Rolls && DestroySame(kR0, kR1),
                "neg.8901e35c.multiAbility.remnantTarget.notMine.zeroHalfExec.hpStays3of3.staysRemnant.noDormant.noRng.zeroCounters", "ok=" + okR + " fired=" + f + " why=" + w + " " + Stat(rem) + " | " + KDelta(kR0, kR1));
        }
        // ── S8 · 8901e35c 生产入口自然 PlayCard：本帧卡闸 NotMine ⇒ 零计数零本帧日志、由旧路结算（实测付 2 能、点定敌方随从 5→4；本帧不截胡不半执行） ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 23); var p0 = ctx.Players[0];
            var e = Place(ctx, 1, 1, FakeUnit("B562_S8_TARGET", 2, 5)); var fr = Place(ctx, 0, 1, FakeUnit("B562_S8_FRIENDLY", 2, 5)); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
            p0.Hand.Add(ctx.NewInstance(fury)); int idx = p0.Hand.Count - 1;
            int e0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 1, out placed, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = e.IsAlive && e.Health == 4 && e.Attack == 2 && e.RangedAttack == 1 && Tmp(e) == 0 && fr.Health == 5 && fr.Attack == 2 && fr.RangedAttack == 1 && Tmp(fr) == 0 && h0.Health == 34 && h1.Health == 30 && Tmp(h1) == 0;
            bool kit = Pure(k0, k1) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0 && CountLog(ctx, ev0, "[TacticAtomMix]") == 0 && CountLog(ctx, ev0, "[TacticDamageBulk]") == 0;
            R.Ok(code == RuleCodes.OK && p0.Energy == e0 - 2 && p0.Energy == 18 && state && ctx.RandomNumbersIndex == ri0 && kit && CountLog(ctx, ev0, "[TacticAtomMix]·8901e35c5de30eb48804da6651cfb132·step0") == 0,
                "pos.8901e35c.natural.PlayCard.code0.paid2.oldRouteTakesOver.chosenEnemyHp5to4.mixFrameNotMine.zeroMixCounters.zeroMixLogs.zeroRng", "code=" + code + " energy=" + e0 + "→" + p0.Energy + " placed=" + placed + " | " + Stat(e) + " | " + Stat(fr) + " | " + Stat(h1) + " | " + KDelta(k0, k1));
        }
        // ── S9 · 8901e35c 边界：chosen=null ⇒ 卡闸先行 NotMine（不是 ta30 Empty/declined 路径）；零状态零计数零 RNG ──
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 24); var e = Place(ctx, 1, 1, FakeUnit("B562_S9_E", 2, 5)); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, fury, null, out fired, out why); Kit k1 = Now();
            R.Ok(!ok && fired == 0 && e.Health == 5 && e.Attack == 2 && e.RangedAttack == 1 && Tmp(e) == 0 && ctx.RandomNumbersIndex == ri0 && Pure(k0, k1) && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1), "neg.8901e35c.multiAbility.edge.chosenNull.notMineAtCardGate.zeroRunsStepsHitsDeclined.zeroStateZeroRng", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(e) + " | " + KDelta(k0, k1));
        }
    }

    // ==================================================================================================
    //  POS_SYNTH / NEG_SYNTH：纯 truth 形状闸（只进内存 DTO；零计数零 RNG）
    // ==================================================================================================
    static void NegS(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        R.Ok(s == null && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0), label, "snap=" + (s == null ? "null" : "accepted") + " why=" + why);
    }
    static void SectionSynth(OwnerAssertReporter R)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
        Kit k0 = Now();
        // 正例：混排封闭形
        {
            var tc = One(RowDestroy(), RowDmg(3)); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == KDestroy && s.Kind[1] == KDmg && s.Shape[0] == "ta30_chosen" && s.DmgAmount[1] == 3 && s.DmgRange[1] == 0, "syn.destroyThenFixedDamage3.accepted.rows2.kinds/shapes/amount", s == null ? ("why=" + why) : ("kinds=" + string.Join(",", s.Kind)));
        }
        {
            var tc = One(RowDmg(1), RowTrait70()); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == KDmg && s.Kind[1] == KRemove && s.Shape[0] == "ta30_chosen" && s.Shape[1] == "ta10_enemy_all_trait70_nocrop" && s.Ta[1] == 10, "syn.fixedDamage1(chosen)ThenRemoveStealthTrait70.accepted.rows2.privateTrait70Shape", s == null ? ("why=" + why) : ("kinds=" + string.Join(",", s.Kind) + " shapes=" + string.Join(",", s.Shape)));
        }
        {
            var tc = One(RowFilteredDmg(5)); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 1 && s.Kind[0] == KDmg && s.Shape[0] == "ta30_enemy_unit_filtered_chosen" && s.DmgAmount[0] == 5, "syn.filteredTa30EnemyUnit.damage5.accepted.privateFilteredChosenShape", s == null ? ("why=" + why) : ("kind=" + s.Kind[0] + " shape=" + s.Shape[0]));
        }
        {
            var tc = Tc("B562_SYN_EP", Ab(0, RowDmg(2), RowTrait70())); tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 } }; string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == KDmg && s.Kind[1] == KRemove, "syn.cardTrait.ephemeralOnly.accepted", s == null ? ("why=" + why) : ("rows=" + s.RowCount));
        }
        {
            var tc = Tc("B562_SYN_LATER", Ab(0, RowDestroy(), RowRange(2, 4)), Ab(90, RowDmg(1))); string why; var s = Snap(tc, out why);
            // 会话514 最终口径：本帧只收单 ability 整卡；合成卡 ability[0] 混排可解＋ability[1] trigger90 ⇒ 整卡 NotMine 零快照，不截胡后续 ability 的旧路 owner。
            R.Ok(s == null && why != null && why.IndexOf("abilities[1] 存在（trigger=90", StringComparison.Ordinal) >= 0 && why.IndexOf("多 ability 卡整卡让路旧路", StringComparison.Ordinal) >= 0, "syn.laterAbilityTrigger90.wholeRejected.notThisFrame.multiAbilityYieldsToOldRoute.noHalfSnapshot", s == null ? ("why=" + why) : ("rows=" + s.RowCount + " range=" + s.DmgAmount[1] + ".." + s.DmgMax[1]));
        }
        {
            var row = RowDmg(1); row.furtherMultiplier = 1; row.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 3 }; var tc = One(RowDestroy(), row); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == KDestroy && s.Kind[1] == KDmg && s.DmgAmount[1] == 1, "syn.mixed.fm1WithDormantBuffOnDamageRow.damage2PolicyPreserved.accepted", s == null ? ("why=" + why) : ("rows=" + s.RowCount));
        }
        {
            var row = RowDmg(3); row.furtherMultiplier = 1; var tc = One(row, RowTrait70()); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 2 && s.Kind[1] == KRemove, "syn.mixed.fm1OnDamageRow.accepted(buffOthers2PolicyReusedViaDamageHandler)", s == null ? ("why=" + why) : ("rows=" + s.RowCount));
        }
        Kit kAfterPos = Now();
        R.Ok(Pure(k0, kAfterPos), "syn.posDecodeOnly.zeroCountersZeroRollsZeroDestroyDelta", KDelta(k0, kAfterPos));

        // 负例 A：半合法混排（部分行本可被既有原子接受，但另一行不是）⇒ 整卡拒认
        var validRow = One(RowDmg(1), new CardAbilitiesTruth.LogicDto { chosenAbility = 260, targetCriteria = Ta30() }); NegS(R, "neg.ca260EnchantRowAfterAcceptedDamage.wholeRejected", validRow, "不在已注册原子");
        var stunBad = One(RowDmg(1), new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30(), furtherMultiplier = 1 }); NegS(R, "neg.damageOkThenCa130Fm1RejectedByLineAStun.wholeRejected", stunBad, "LineA.Stun");
        var bt8 = One(RowDestroy(), new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = Ta30(), buff = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 30 } }); NegS(R, "neg.destroyOkThenCa30Bt8MarkOfChaosNoAtom.wholeRejected", bt8, null);
        // 私有 trait70 适配器封闭闸
        { var r = RowTrait70(); r.targetCriteria.traitsFilter = 985; NegS(R, "neg.trait70.traitsFilter985.notClassified.wholeRejected", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.targetCriteria.excludeTrait = 1; NegS(R, "neg.trait70.excludeTrait1.notClassified", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.targetCriteria.maxTargets = 1; NegS(R, "neg.trait70.maxTargets1CropNotInShape", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.targetCriteria.friendlyUnits = 1; r.targetCriteria.enemyUnits = 0; NegS(R, "neg.trait70.friendlyPool.notEnemyAllShape", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.targetCriteria.includeHero = 0; NegS(R, "neg.trait70.heroExcluded.notShape(includeHero!=1)", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 985 }; NegS(R, "neg.trait985RemoveTraitNotInPrivateTrait70Adapter", One(RowDmg(1), r), "targetCriteria"); }
        { var r = RowTrait70(); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 1 }; NegS(R, "neg.bt1BuffWithTrait70Criteria.notClassifiedByPrivateAdapter.noOtherAdapterForTraitsFilter", One(RowDmg(1), r), "targetCriteria"); }
        // 私有 ta30 filtered-chosen 适配器封闭闸
        { var r = RowFilteredDmg(1); r.targetCriteria.maxTargets = 1; NegS(R, "neg.filteredTa30.maxTargets1.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.includeRemnants = 0; NegS(R, "neg.filteredTa30.remnantsExcluded.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.includeHero = 0; NegS(R, "neg.filteredTa30.heroExcluded.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.friendlyUnits = 1; NegS(R, "neg.filteredTa30.hasFriendlyFlag.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.keywordFilter = 10; NegS(R, "neg.filteredTa30.keywordFilter.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.traitsFilter = 70; NegS(R, "neg.filteredTa30.traitsFilter.notShape", One(r), "targetCriteria"); }
        { var r = RowFilteredDmg(1); r.targetCriteria.conditionsFilter = 220; NegS(R, "neg.filteredTa30.conditionsFilter.notShape", One(r), "targetCriteria"); }
        // 与 half-legal 同类的合成执行（只含混合坏行）全部拒认；有效前缀不执行
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
        {
            var row0 = RowDmg(1); var bad = new CardAbilitiesTruth.LogicDto { chosenAbility = 260, targetCriteria = Ta30() }; var tc = One(row0, bad);
            string why; var s = Snap(tc, out why); Kit k1 = Now();
            R.Ok(s == null && Pure(k0, k1), "neg.synth.halfLegal.ca260.decodeOnly.wholeReject.zeroCounters", "why=" + why + " | " + KDelta(k0, k1));
        }
        // 负例 B：卡级 / ability 头 / ability 级闸
        { var t = Tc("B562_N_NO_DMG", Ab(0, RowDestroy(), RowTrait70())); NegS(R, "neg.noCa10Row.destroy+removeStealth.notThisDamageFamily", t, "不含 ca10"); }
        { var t = Tc("B562_N_T0", Ab(0, RowDmg(1), RowDestroy()), Ab(0, RowDmg(1))); NegS(R, "neg.laterAbilityAlsoTrigger0.secondParagraphRejectedWhole", t, "abilities[1] 存在（trigger=0"); }
        { var t = Tc("B562_N_T0CTX", Ab(0, RowDmg(1), RowDestroy()), Ab(0, RowRange(1, 2))); t.abilities[1].abilityContext = 50; NegS(R, "neg.laterTrigger0Ctx50.gatedParagraphRejectedWhole", t, "abilities[1] 存在（trigger=0"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].trigger = 10; NegS(R, "neg.ability0Trigger10", t, "ability[0] 头"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].triggerValue = 1; NegS(R, "neg.ability0TriggerValue1", t, "ability[0] 头"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].priority = 1; NegS(R, "neg.ability0Priority1", t, "ability[0] 头"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].abilityContext = 50; NegS(R, "neg.ability0Context50", t, "ability[0] 头"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].randomAbilityChoice = 1; NegS(R, "neg.ability0RandomAbilityChoice1", t, "ability[0] 头"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].targetCriteria = Ta30(); NegS(R, "neg.abilityTargetCriteriaInjected", t, "criteria 闸非中性"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].actingCardCriteria = Ta30(); NegS(R, "neg.abilityActingCriteriaInjected", t, "criteria 闸非中性"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].boardCriteria = Ta30(); NegS(R, "neg.abilityBoardCriteriaInjected", t, "criteria 闸非中性"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].multiCountCriteria = Ta30(); NegS(R, "neg.abilityMultiCountCriteriaInjected", t, "criteria 闸非中性"); }
        { var t = One(RowDmg(1), RowDestroy()); t.cardType = 10; NegS(R, "neg.cardType10.notTactic", t, "cardType=10"); }
        { var t = One(RowDmg(1), RowDestroy()); t.hasActiveAbility = 1; NegS(R, "neg.hasActiveAbility1", t, "hasActiveAbility"); }
        { var t = One(RowDmg(1), RowDestroy()); t.keyword = 5; NegS(R, "neg.keyword5", t, "keyword=5"); }
        { var t = One(RowDmg(1), RowDestroy()); t.maxTargets = 17; NegS(R, "neg.cardMaxTargets17", t, "maxTargets=17"); }
        { var t = One(RowDmg(1), RowDestroy()); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 1275, _traitValue = 4 } }; NegS(R, "neg.cardTraitsOath1275", t, "cardTraits"); }
        { var t = One(RowDmg(1), RowDestroy()); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 1 } }; NegS(R, "neg.cardTraitsEphemeralValue1NotInert", t, "cardTraits"); }
        { var t = One(); NegS(R, "neg.emptyLogic", t, "logic 为空"); }
        { var t = One(RowDmg(1), RowDestroy()); t.abilities[0].logic[1] = null; NegS(R, "neg.nullLogicRow", t, "为 null"); }
        NegS(R, "neg.nullTruth", null, "truth 为空");
        { var t = Tc("B562_N_NULLAB", null); NegS(R, "neg.nullAbility0", t, "无 abilities[0]"); }
        // 负例 C：既有 damage2 原子策略（在新帧里逐字沿用；坏 ca10 行即使前面已有合法 Destroy 行也整卡拒认）
        { var r = RowDmgC(Ta30(), 0); r.damage = Dmg(1, 2, 5, 0); NegS(R, "neg.ca10.vo0type5.rangeRejected", One(RowDmg(1), r), "damageType=5"); }
        { var r = new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(1, 1, 0, 0) }; r.damage.damageType = 5; NegS(R, "neg.ca10.fixedVo0Type5.rejected", One(RowDmg(1), r), "damageType=5"); }
        { var r = RowRange(3, 3); NegS(R, "neg.ca10.vo90minEqMax.rejected", One(r), "min<max"); }
        { var r = RowDmg(1); r.playersAffected = 10; NegS(R, "neg.ca10.pa10AfterValidDestroyRow.wholeRejected", One(RowDestroy(), r), "playersAffected=10"); }
        { var r = RowDmg(1); r.furtherMultiplier = 2; NegS(R, "neg.ca10.fm2.rejected", One(r), "furtherMultiplier=2"); }
        { var r = RowDmg(1); r.furtherMultiplier = -1; NegS(R, "neg.ca10.fmNeg1.rejected", One(r), "furtherMultiplier=-1"); }
        { var r = RowDmg(1); r.chanceOfHappening = 50; NegS(R, "neg.ca10.chance50.rejected", One(r), "chanceOfHappening=50"); }
        { var r = RowDmg(1); r.checkIfCasterInPlay = 1; NegS(R, "neg.ca10.checkIfCasterInPlay1.rejected", One(r), "checkIfCasterInPlay=1"); }
        { var r = RowDmg(1); r.multiplier = Ta30(); NegS(R, "neg.ca10.multiplierPresent.rejected", One(r), "multiplier 非缺席"); }
        { var r = RowDmg(0); r.damage = Dmg(0, 0, 0, 0); NegS(R, "neg.ca10.fixedZero.rejected", One(RowDestroy(), r), "非固定正整数"); }
        { var r = RowDmg(1); r.damage = null; NegS(R, "neg.ca10.damageAbsent.rejected", One(RowDestroy(), r), "damage 缺席"); }
        { var r = RowDmg(1); r.damage = Dmg(0, 1, 0, 80); NegS(R, "neg.ca10.vo80DynamicMultiplier.rejected", One(r), "valueOptions=80"); }
        { var r = RowDmg(1); r.damage = Dmg(0, 0, 0, 101); NegS(R, "neg.ca10.vo101.rejected", One(r), "valueOptions=101"); }
        { var r = RowDmg(1); r.damage = Dmg(1, 0, 0, 0); NegS(R, "neg.ca10.fixedShapeMinGtMaxRejectedAfterValidDestroyRow", One(RowDestroy(), r), "非固定正整数"); }
        // 章末：全部合成只读解码/拒认零计数零 RNG
        Kit kEnd = Now();
        R.Ok(Pure(k0, kEnd), "syn.neg.allDecodeOnly.zeroCounters.zeroRolls.zeroDestroy.d2FrameUntouched", KDelta(k0, kEnd));
    }

    // ==================================================================================================
    //  NEG_LIVE：34 张未认领 live 卡逐张 NotMine + 零半执行零状态零 RNG；旧 owner/非普通战术让路
    // ==================================================================================================
    static void SectionNegLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 37 阻断表 − 3 张由 s513 BuffOthers2 自然持有（e3d67d86/e3b5735d/760bd3af，已由 owned 集合保持）= 34 张仍未认领。
        // 会话514 最终口径（仅更新实测拒因期望）：产品卡闸「只收单 ability 整卡」先于旧 owner/行解码审计 ⇒ 多 ability 卡（含后续 trigger0/90/410/600/605 及触发帧已认领者）统一在卡闸 NotMine：abilities[1] 存在（trigger=…）。仍要求逐卡 !claimed、fired0、双方盘面/督军/RNG 原样、全部计数零、零原子日志。
        var neg = new[] {
            new[] { "dc7e575c0a328f446be1521c23ec850b", "abilities[1] 存在（trigger=0" }, new[] { "1ff4815a506d2f34e94ec2f50900d352", "abilities[1] 存在（trigger=0" }, new[] { "AM75", "abilities[1] 存在（trigger=0" }, new[] { "b9665eadf1207ff49bcf0a730b0b7f9d", "abilities[1] 存在（trigger=0" },
            new[] { "DA43", "abilities[1] 存在（trigger=0" }, new[] { "EC50", "abilities[1] 存在（trigger=0" }, new[] { "GSC56", "abilities[1] 存在（trigger=0" }, new[] { "GSC75", "abilities[1] 存在（trigger=0" }, new[] { "SW42", "abilities[1] 存在（trigger=0" }, new[] { "SW49", "不含 ca10" },
            new[] { "b4d6d186eb95a3f468013c5be649ee3b", "abilities[1] 存在（trigger=0" }, new[] { "64a657fc5ed5bbb4fa7b585cf29c1e95", "abilities[1] 存在（trigger=0" }, new[] { "4cdc1b5f965f99945b685bca7660e9fa", "abilities[1] 存在（trigger=0" },
            new[] { "ASH46", "logic[1] targetCriteria" }, new[] { "EC42", "abilities[1] 存在（trigger=410" }, new[] { "EC40", "abilities[1] 存在（trigger=410" }, new[] { "EC41", "不在已注册原子" }, new[] { "GOF30", "LineA.Stun" }, new[] { "GOF41", "不在已注册原子" },
            new[] { "30007162b68992e41a422f2061705b65", "abilities[1] 存在（trigger=90" }, new[] { "GOF103", "logic[0] targetCriteria" }, new[] { "cf0b346f70e748c4bbfc4dc03ab39ead", "SpellType=90" },
            new[] { "3f38d2e2c83df4b4c9052ef4a510cfbb", "criteria 闸非中性" }, new[] { "GSC46", "criteria 闸非中性" }, new[] { "UM115", "cardTraits" }, new[] { "UM116", "cardTraits" }, new[] { "5a8a11b2a89796f48b34fbec8db6f452", "SpellType=260" }, new[] { "GSC59", "multiplier" },
            new[] { "ASH54", "abilities[1] 存在（trigger=600" }, new[] { "SOR53", "abilities[1] 存在（trigger=605" }, new[] { "SOR55", "abilities[1] 存在（trigger=605" },
            // 旧结构化/旧通用原子 lane 让路（自然 owned 仍 false；直接问本帧也 NOTMINE）
            new[] { "AM53", "structured_damageheal" }, new[] { "TAU54", "structured_damageheal" }, new[] { "SOR43", "旧通用原子" }, new[] { "TL42", "旧通用原子" },
            // 非普通战术（runtime type / SpellType 另族）
            new[] { "TAU63", "≠tactic" }, new[] { "TL56", "≠tactic" }, new[] { "UM52", "≠tactic" }, new[] { "BL58", "≠tactic" }, new[] { "SW59", "≠tactic" }, new[] { "GOF52", "≠tactic" }, new[] { "AM6", "≠tactic" }, new[] { "SW21", "≠tactic" },
        };
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
        int okN = 0; var bad = new StringBuilder();
        for (int n = 0; n < neg.Length; n++)
        {
            var card = Get(pool, neg[n][0]);
            if (card == null) { R.Ok(false, "neg.live." + neg[n][0] + ".inPool", "missing"); continue; }
            string diag = RuleCore.TacticAtomMixFrameDiagForTest(card);
            bool diagOk = diag.StartsWith("NOTMINE", StringComparison.Ordinal) && diag.IndexOf(neg[n][1], StringComparison.Ordinal) >= 0;
            var ctx = Ctx(pool, SeedBase + 200 + n);
            var e = Place(ctx, 1, 1, FakeUnit("B562_NEG_E", 2, 10)); var o = Place(ctx, 0, 1, FakeUnit("B562_NEG_O", 2, 10)); var h1 = ctx.Players[1].Warlord; int h0Before = ctx.Players[0].Warlord.Health; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool claimed = Try(ctx, card, e, out fired, out why); Kit k1 = Now();
            bool ok = diagOk && !claimed && fired == 0 && e.Health == 10 && e.Attack == 2 && e.Attack == 2 && e.RangedAttack == 1 && e.Armor == 0 && e.MaxHealth == 10 && Tmp(e) == 0 && !e.Has(KeywordTable.Stealth) && o.Health == 10 && o.Attack == 2 && Tmp(o) == 0 && h1.Health == h10 && ctx.Players[0].Warlord.Health == h0Before && ctx.RandomNumbersIndex == ri0 && Pure(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0 && CountLog(ctx, ev0, "[TacticDamageBulk]") == 0;
            if (ok) okN++; else bad.Append(neg[n][0]).Append("(diag=").Append(diag.Length > 60 ? diag.Substring(0, 60) : diag).Append(" claimed=").Append(claimed).Append(" fired=").Append(fired).Append(") ");
            if (n < 5 || !ok) R.Ok(ok, "neg.live." + neg[n][0] + ".notMine.zeroHalfExec.zeroStateZeroRng.zeroCounters", "diag=" + (diag.Length > 110 ? diag.Substring(0, 110) : diag));
        }
        R.Ok(okN == neg.Length, "neg.live.allNotMineCards.zeroHalfExecution", "ok=" + okN + "/" + neg.Length + " " + bad.ToString());
        // 旧 owner 的不变量：结构性让路（旧 DamageHeal/paid/legacy atom）实测既有归属为真
        R.Ok(RuleCore.StructuredDamageHealOwnsTacticForTest(Get(pool, "AM53")) && RuleCore.LineCPaidTacticFrameOwnsForTest(Get(pool, "SOR53")) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, "AM53")), "neg.live.legacyOwnersStillHold.AM53.SOR53.notCountedByComposer", "AM53=" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, "AM53")) + " SOR53paid=" + RuleCore.LineCPaidTacticFrameOwnsForTest(Get(pool, "SOR53")));
    }

    // ==================================================================================================
    //  DRIFT：truth 形状可解但运行期投影不符 ⇒ 整卡 false、本帧 Drift+1、零 runs/steps/hits/rolls、零状态零 RNG
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var sau = Get(pool, "SAU56"); var gof = Get(pool, "GOF99"); var fury = Get(pool, "8901e35c5de30eb48804da6651cfb132");
        var tcSau = CardAbilitiesTruth.Find("SAU56"); var tcGof = CardAbilitiesTruth.Find("GOF99"); var tcFury = CardAbilitiesTruth.Find("8901e35c5de30eb48804da6651cfb132");
        if (sau == null || gof == null || fury == null || tcSau == null || tcGof == null || tcFury == null) { R.Ok(false, "drift.setup", "missing"); return; }

        // D1 · SAU56（单 ability → 内置整卡审计体）：truth 行1 区间 [2,3]→[3,4]；运行期 card 仍 2..3 → 投影 abilityDamage 不一致
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 301); var outer = Place(ctx, 1, 1, FakeUnit("B562_D1_OUTER", 3, 6)); var anchor = Place(ctx, 1, 2, FakeUnit("B562_D1_ANCHOR", 2, 6)); var inner = Place(ctx, 1, 3, FakeUnit("B562_D1_INNER", 2, 6));
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            var mut = CloneTc(tcSau); mut.abilities[0].logic[1].damage.minDamage = 3; mut.abilities[0].logic[1].damage.maxDamage = 4;
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticAtomMixTryExecuteForTest(ctx, 0, sau, mut, anchor, out fired); Kit k1 = Now();
            R.Ok(sd != null && sd.RowCount == 2 && sd.DmgAmount[1] == 3 && sd.DmgMax[1] == 4 && !claimed && fired == 0 && anchor.IsAlive && anchor.Health == 6 && outer.Health == 6 && inner.Health == 6 && ctx.RandomNumbersIndex == ri0 && k1.MixDrift - k0.MixDrift == 1 && k1.MixRuns == k0.MixRuns && k1.MixSteps == k0.MixSteps && k1.MixHits == k0.MixHits && k1.D2Rolls == k0.D2Rolls && k1.DsRows == k0.DsRows && k1.DsCalls == k0.DsCalls && BuiltinSame(k0, k1) && LegacySame(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0,
                "drift.D1.SAU56.truthRange2_3to3_4.runtimeStill2_3.projectionMismatch.notExecuted.ownDrift+1.zeroDestroyZeroRollsZeroState", "shape=" + (sd != null ? ("rows=" + sd.RowCount + " range=" + sd.DmgAmount[1] + ".." + sd.DmgMax[1]) : ("null " + dw)) + " claimed=" + claimed + " fired=" + fired + " | " + Stat(anchor) + " | " + KDelta(k0, k1));
            // 原 truth 未污染：随后同 ctx 真卡原 truth 正常执行（anchor 被摧毁，两邻各掉2..3）
            int fired2; string w2; bool ok2 = Try(ctx, sau, anchor, out fired2, out w2);
            R.Ok(ok2 && fired2 == 3 && !anchor.IsAlive && tcSau.abilities[0].logic[1].damage.minDamage == 2 && tcSau.abilities[0].logic[1].damage.maxDamage == 3, "drift.D1.restoredTruthExecutes.destroy1+dmg2.fired3", "fired=" + fired2 + " why=" + w2 + " " + Stat(anchor) + " | " + Stat(outer) + " | " + Stat(inner));
        }
        // D2 · GOF99（单 ability → 内置整卡审计体）：truth 行0 固定 1→2；运行期 card 仍 1 → 投影 abilityDamage 不一致、不施加任何伤害/摘 stealth
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 302); var s1 = Place(ctx, 1, 1, FakeUnit("B562_D2_STEALTH", 2, 5)); s1.AddKeyword(KeywordTable.Stealth, 1); var h1 = ctx.Players[1].Warlord;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            var mut = CloneTc(tcGof); mut.abilities[0].logic[0].damage.minDamage = 2; mut.abilities[0].logic[0].damage.maxDamage = 2;
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticAtomMixTryExecuteForTest(ctx, 0, gof, mut, null, out fired); Kit k1 = Now();
            R.Ok(sd != null && sd.RowCount == 2 && sd.DmgAmount[0] == 2 && !claimed && fired == 0 && s1.IsAlive && s1.Health == 5 && s1.Has(KeywordTable.Stealth) && s1.KwValue(KeywordTable.Stealth) == 1 && !s1.HasRemovedTrait(KeywordTable.Stealth) && h1.Health == 30 && ctx.RandomNumbersIndex == ri0 && k1.MixDrift - k0.MixDrift == 1 && k1.MixRuns == k0.MixRuns && k1.MixHits == k0.MixHits && k1.D2Rolls == k0.D2Rolls && DestroySame(k0, k1) && BuiltinSame(k0, k1) && LegacySame(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0,
                "drift.D2.GOF99.truthFixed1to2.runtimeStill1.projectionMismatch.notExecuted.noDamageNoStealthRemoval.ownDrift+1", "shape=" + (sd != null ? ("dmg=" + sd.DmgAmount[0]) : ("null " + dw)) + " claimed=" + claimed + " fired=" + fired + " | " + Stat(s1) + " | h1 " + Stat(h1) + " | " + KDelta(k0, k1));
            int fired2; string w2; bool ok2 = Try(ctx, gof, null, out fired2, out w2);
            R.Ok(ok2 && fired2 == 3 && s1.Health == 4 && !s1.Has(KeywordTable.Stealth) && h1.Health == 29 && tcGof.abilities[0].logic[0].damage.minDamage == 1, "drift.D2.restoredTruthExecutes.fired3(dmg2:hero+stealthMinion;remove1).stealthStripped", "fired=" + fired2 + " why=" + w2 + " " + Stat(s1) + " | " + Stat(h1));
        }
        // D3 · 8901e35c（多 ability：ability[0] trigger0 正文＋ability[1] trigger605）：卡闸在任何投影审计之前整卡 NotMine ⇒ truth 突变不进入 Drift 路径、Drift 不增、零执行零状态；还原后仍 NotMine（让路旧路，本帧不半执行 ability[0]）。
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 303); var e = Place(ctx, 1, 1, FakeUnit("B562_D3_E", 2, 5)); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            var mut = CloneTc(tcFury); mut.abilities[0].logic[0].damage.minDamage = 2; mut.abilities[0].logic[0].damage.maxDamage = 2;
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticAtomMixTryExecuteForTest(ctx, 0, fury, mut, e, out fired); Kit k1 = Now();
            R.Ok(sd == null && dw != null && dw.IndexOf("abilities[1] 存在（trigger=605", StringComparison.Ordinal) >= 0 && !claimed && fired == 0 && e.IsAlive && e.Health == 5 && e.Attack == 2 && e.RangedAttack == 1 && Tmp(e) == 0 && ctx.RandomNumbersIndex == ri0 && Pure(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0,
                "drift.D3.8901e35c.multiAbility.gateNotMineBeforeProjectionAudit.truthMutNotEntered.ownDrift+0.noExec.zeroState", "snap=" + (sd != null ? "accepted" : "null") + " why=" + dw + " claimed=" + claimed + " fired=" + fired + " | " + Stat(e) + " | " + KDelta(k0, k1));
            // 还原 truth（本就没改 tcFury 原对象）：再走同一真实入口仍被卡闸 NotMine，零执行零状态零 Drift（由旧路在真实 PlayCard 整体结算，S8 已证；本帧绝不半跑 ability[0]）。
            int fired2; string w2; bool ok2 = Try(ctx, fury, e, out fired2, out w2); Kit k2 = Now();
            R.Ok(!ok2 && fired2 == 0 && e.IsAlive && e.Health == 5 && e.Attack == 2 && e.RangedAttack == 1 && Tmp(e) == 0 && tcFury.abilities[0].logic[0].damage.minDamage == 1 && Pure(k0, k2) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0, "drift.D3.restoredTruthStillNotMine.multiAbilityYieldsToOldRoute.zeroExecNoHalfAbility0.zeroDriftZeroState", "ok=" + ok2 + " fired=" + fired2 + " " + Stat(e) + " | " + KDelta(k0, k2));
        }
        // D4 · 8901e35c：truth 休眠 buff 值被改（ranged -2 → -3）同样在卡闸先拒（多 ability），不进入投影审计、Drift 不增、不施加任何 buff、零状态零计数。
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
            var ctx = Ctx(pool, SeedBase + 304); var e = Place(ctx, 1, 1, FakeUnit("B562_D4_E", 2, 5)); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            var mut = CloneTc(tcFury); mut.abilities[0].logic[0].buff.rangeAttackChange = -3;
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticAtomMixTryExecuteForTest(ctx, 0, fury, mut, e, out fired); Kit k1 = Now();
            R.Ok(sd == null && dw != null && dw.IndexOf("abilities[1] 存在（trigger=605", StringComparison.Ordinal) >= 0 && !claimed && fired == 0 && e.Health == 5 && e.Attack == 2 && e.RangedAttack == 1 && Tmp(e) == 0 && ctx.RandomNumbersIndex == ri0 && Pure(k0, k1) && CountLog(ctx, ev0, "原子引擎[TacticAtomMix]") == 0 && tcFury.abilities[0].logic[0].buff.rangeAttackChange == -2 && e.RangedAttack == 1,
                "drift.D4.8901e35c.multiAbility.dormantBuffTruth-2to-3.gateNotMineBeforeProjectionAudit.ownDrift+0.noExec.noBuffApplied.zeroState", "snap=" + (sd != null ? "accepted" : "null") + " why=" + dw + " claimed=" + claimed + " fired=" + fired + " | " + Stat(e) + " | " + KDelta(k0, k1));
        }
        // 收尾：Reset 清零自有 Drift
        RuleCore.ResetStructuredTacticAtomMixForTest();
        R.Ok(RuleCore.StructuredTacticAtomMixDriftRejectsForTest == 0 && RuleCore.StructuredTacticAtomMixRunsForTest == 0, "drift.reset.ownCountersZeroed", "mixDrift=" + RuleCore.StructuredTacticAtomMixDriftRejectsForTest);
    }
    static bool PureIgnoringMixDrift(Kit b, Kit a)
    {
        return a.MixRuns == b.MixRuns && a.MixSteps == b.MixSteps && a.MixHits == b.MixHits && a.MixDeclined == b.MixDeclined && D2CoreSame(b, a) && a.D2Rolls == b.D2Rolls && BuiltinSame(b, a) && LegacySame(b, a) && DestroySame(b, a);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_LIVE", delegate { SectionPosLive(R, pool); });
            R.Section("POS_SYNTH_NEG_SYNTH", delegate { SectionSynth(R); });
            R.Section("NEG_LIVE", delegate { SectionNegLive(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { RuleCore.ResetStructuredTacticAtomMixForTest(); }
        R.Finish();
    }
}
