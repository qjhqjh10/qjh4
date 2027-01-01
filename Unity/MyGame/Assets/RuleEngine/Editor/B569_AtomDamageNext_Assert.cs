// B569_AtomDamageNext_Assert.cs — 会话516 · 线 damage_next：普通战术 trigger0 伤害族下一波（trigger0_tactic_damage_next，Order=130）
//
// 被测产品：Core/StructuredAbility_AtomComposer_TacticDamageNext.cs（新 partial；内核只加注册 1 行 + Reset 1 行）。
//   · TacticDamageNext.HandScaledDamage（ca10 · vo80 = min + max × 敌方手牌数）：实卡 GSC59 Day of Ascension 单 ability 单行 → 整卡闭合。
//   · TacticDamageNext.StunDormant（ca130 · fm=1/休眠残块形，只调既有 CtlStunOne）：实卡 GOF30 Attack Squig 第二行；第一行委托既有 TacticDamageBulkHandler.TacticDamageBulk.Damage → 整卡闭合。
//   · 旧 58 卡自然认领逐 id + truth 行序 kinds 逐字钉死；本帧自然新增恰 2 卡（58→60），其余 56 张盘点未认领卡逐卡仍 NOTMINE。
// 口径：仅 Editor/ownerprobe L1（net8 离屏）；不是原版动态对拍/批验收；夹具全在内存，不改 truth/台账/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B569_AtomDamageNext_Assert
{
    const string Tag = "B569DMGN";
    const int SeedBase = 569000;
    const string KHand = "TacticDamageNext.HandScaledDamage";
    const string KStun = "TacticDamageNext.StunDormant";
    const string KDmg = "TacticDamageBulk.Damage";
    const string Gsc59 = "GSC59";
    const string Gof30 = "GOF30";

    // 基线（主仓 HEAD d4fdb467，evidence/claims_base.tsv）自然认领 58 卡：逐 id + truth 行序 kinds，本帧不得改动任何一条。
    static readonly string[] Old58 = {
        "ASH39=>AddTrait,LineA.Stun",
        "ASH49=>TacticDamageBulk.Damage",
        "ASH50=>Heal,AddTrait",
        "ASH36=>LineA.Recall,TacticCostChange.BuffEffectCost",
        "AM47=>TacticUtility.ResetDuty,LineA.DrawExpanded",
        "AM39=>TacticDamageBulk.Damage",
        "BL52=>TacticDamageBulk.Damage",
        "BL44=>AddTrait,AddTrait",
        "DA41=>Heal,LineA.BuffMana",
        "DA59=>LineA.BuffMana,LineA.BuffMana",
        "DA58=>LineA.Destroy,LineA.BuffMana,LineA.BuffMana",
        "EC37=>LineA.FixedDamage,LineA.Draw",
        "GOF35=>BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "GOF53=>TacticUtility.HandBuffCost",
        "GOF36=>BuffOthers3.AddTrait,BuffOthers3.AddTrait",
        "GOF32=>TacticDamageBulk.Damage",
        "GOF44=>TacticDamageBulk.Damage",
        "GOF99=>TacticDamageBulk.Damage,LineA.RemoveTrait",
        "GSC40=>TacticDamageBulk.Damage",
        "SOR46=>AddTrait,AddTrait",
        "SOR52=>TacticDamageBulk.Damage",
        "SOR60=>AddStats,AddStats,LineA.BuffMana",
        "SOR61=>TacticUtility.HandBuffCost",
        "SOR75=>AddTrait,Heal",
        "SAU41=>LineA.Reanimate",
        "SAU43=>AddTrait,LineA.RemoveTrait,LineA.RemoveTrait",
        "SAU46=>LineA.SummonFixed,LineA.SummonFixed,LineA.VfxOnly",
        "SAU49=>LineA.Reanimate",
        "SAU56=>LineA.Destroy,TacticDamageBulk.Damage",
        "TAU45=>LineA.Stun,AddTrait",
        "TL43=>Heal,AddStats",
        "TL45=>AddTrait,AddStats",
        "TL46=>TacticDamageBulk.Damage",
        "UM34=>TacticDamageBulk.Damage",
        "UM37=>TacticDamageBulk.Damage",
        "UM42=>AddTrait,AddStats",
        "UM54=>AddStats,AddTrait",
        "UM62=>TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "a84a5b49f0ca9144585058db6987c2a0=>TacticDamageBulk.Damage",
        "cc11838649ff68a40b7d5d2b9fccd2bc=>BuffOthers2.AddStats,TacticUtility.ResetDuty",
        "d3e99cb18b8cbba4081486f57f510f75=>TacticDamageBulk.Damage",
        "e3b5735d801fcbd49aa8d3975a5b0c31=>LineA.FixedDamage,BuffOthers2.AddTrait",
        "e3d67d86f73f7564eb0bf886ec848af6=>LineA.FixedDamage,BuffOthers2.AddStats",
        "e59ac9e46f4ea804784e954c3b820e77=>LineA.SummonFixed,LineA.SummonFixed",
        "f45dd53721b645b4ab45d334edb986af=>TacticDamageBulk.Damage",
        "f8260229254a09746af6d9ff7a9b0b54=>BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
        "24fcaf45556573549b922c06cad3aa2c=>LineA.Destroy,LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead=>LineA.Reanimate",
        "453b0e8f88e094a17866a6979f389ef5=>TacticDamageBulk.Damage",
        "468db99b4b10d0745bab346df37d3fb2=>TacticDamageBulk.Damage",
        "708c0306e73fd494eb0f718ddaeea48a=>TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37=>LineA.FixedDamage,BuffOthers2.AddStats",
        "9c3562ffa183ede41b1626d9c9dc1e2f=>LineA.SummonFixed",
        "9e0eecf8cb9a8df49bf18cc5d9051109=>BuffOthers2.AddStats,BuffOthers2.AddStats",
        "9f75a6fe11922eb409ffbad4ecdeb405=>BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "461354d98aa5e3142afa4eb4922e5456=>BuffOthers3.AddStats,BuffOthers3.AddStats",
        "55b8e3d2040f86d4190ffb1a91abb5ed=>BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "7c45a641ec845994097d185af58715f6=>LineA.Recall,TacticCostChange.BuffEffectCost",
    };
    static readonly string[] New2 = {
        "GSC59=>TacticDamageNext.HandScaledDamage",
        "GOF30=>TacticDamageBulk.Damage,TacticDamageNext.StunDormant",
    };
    // 其余 56 张「trigger0 ca10/ca12 未开工」盘点卡（不含本帧认领的 GSC59/GOF30）：本帧逐卡必须仍 NOTMINE。
    static readonly string[] StillUnclaimed56 = {
        "ASH46", "dc7e575c0a328f446be1521c23ec850b", "ASH54", "ASH21", "ASH30", "1ff4815a506d2f34e94ec2f50900d352", "AM44", "AM75", "3f38d2e2c83df4b4c9052ef4a510cfbb", "BL33", "DA43", "DA33", "DA38", "EC42", "5a8a11b2a89796f48b34fbec8db6f452", "GOF43", "b9665eadf1207ff49bcf0a730b0b7f9d", "EC41", "EC50", "EC29", "GSC35", "GSC56", "GSC46", "GSC75", "GSC72", "30007162b68992e41a422f2061705b65", "GOF95", "GOF103", "64a657fc5ed5bbb4fa7b585cf29c1e95", "GOF16", "GOF15", "b4d6d186eb95a3f468013c5be649ee3b", "GOF52", "GOF41", "SOR22", "SOR31", "SOR53", "8901e35c5de30eb48804da6651cfb132", "SOR55", "SW49", "SW59", "SW42", "SW33", "TAU63", "TL62", "TL56", "UM77", "UM89", "UM52", "UM116", "cf0b346f70e748c4bbfc4dc03ab39ead", "UM115", "4cdc1b5f965f99945b685bca7660e9fa", "EC60", "BL58", "SAU59"
    };

    // ── 计数快照（只读 ForTest）──────────────────────────────────────────────────────────────────────────────
    sealed class Kit
    {
        public int NRuns, NSteps, NHits, NDeclined, NDrift, NHandRows, NStunRows, NHurt, NStunCalls;
        public int D2Runs, D2Steps, D2Hits, D2Declined, D2Drift, D2Rolls;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStat, BTrait;
        public int OE, OA, OS, OB, OStep, OD, ODr;
    }
    static Kit Now()
    {
        return new Kit
        {
            NRuns = RuleCore.StructuredTacticDamageNextRunsForTest, NSteps = RuleCore.StructuredTacticDamageNextStepsForTest, NHits = RuleCore.StructuredTacticDamageNextHitsForTest, NDeclined = RuleCore.StructuredTacticDamageNextDeclinedForTest, NDrift = RuleCore.StructuredTacticDamageNextDriftRejectsForTest,
            NHandRows = RuleCore.StructuredTacticDamageNextHandScaledRowsForTest, NStunRows = RuleCore.StructuredTacticDamageNextStunRowsForTest, NHurt = RuleCore.StructuredTacticDamageNextHurtCallsForTest, NStunCalls = RuleCore.StructuredTacticDamageNextStunCallsForTest,
            D2Runs = RuleCore.StructuredTacticDamageBulkRunsForTest, D2Steps = RuleCore.StructuredTacticDamageBulkStepsForTest, D2Hits = RuleCore.StructuredTacticDamageBulkHitsForTest, D2Declined = RuleCore.StructuredTacticDamageBulkDeclinedForTest, D2Drift = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest, D2Rolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest, BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest,
            BHeals = RuleCore.StructuredAtomRowComposerHealsForTest, BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStat = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTrait = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest, OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDriftRejectsForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
        };
    }
    static bool D2CoreSame(Kit b, Kit a) { return a.D2Runs == b.D2Runs && a.D2Steps == b.D2Steps && a.D2Hits == b.D2Hits && a.D2Declined == b.D2Declined && a.D2Drift == b.D2Drift; }
    static bool BuiltinSame(Kit b, Kit a) { return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BDrift == b.BDrift && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStat == b.BStat && a.BTrait == b.BTrait; }
    static bool LegacySame(Kit b, Kit a) { return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr; }
    static string KDelta(Kit b, Kit a)
    {
        return "next[runs+" + (a.NRuns - b.NRuns) + " steps+" + (a.NSteps - b.NSteps) + " hits+" + (a.NHits - b.NHits) + " declined+" + (a.NDeclined - b.NDeclined) + " drift+" + (a.NDrift - b.NDrift) + " handRows+" + (a.NHandRows - b.NHandRows) + " stunRows+" + (a.NStunRows - b.NStunRows) + " hurtCalls+" + (a.NHurt - b.NHurt) + " stunCalls+" + (a.NStunCalls - b.NStunCalls) + "]"
            + " d2[runs+" + (a.D2Runs - b.D2Runs) + " steps+" + (a.D2Steps - b.D2Steps) + " hits+" + (a.D2Hits - b.D2Hits) + " rolls+" + (a.D2Rolls - b.D2Rolls) + "] d2CoreSame=" + D2CoreSame(b, a) + " builtinSame=" + BuiltinSame(b, a) + " legacySame=" + LegacySame(b, a);
    }
    /// <summary>一次本帧成功 Dispatch：自有 runs+1/steps+hits/declined 按期望/Drift 不增；damage2 帧计数与内核九计数/旧原子计数全不动。</summary>
    static bool ExecNext(Kit b, Kit a, int steps, int hits, int declined, int handRows, int stunRows, int hurt, int stunCalls)
    {
        return a.NRuns - b.NRuns == 1 && a.NSteps - b.NSteps == steps && a.NHits - b.NHits == hits && a.NDeclined - b.NDeclined == declined && a.NDrift - b.NDrift == 0
            && a.NHandRows - b.NHandRows == handRows && a.NStunRows - b.NStunRows == stunRows && a.NHurt - b.NHurt == hurt && a.NStunCalls - b.NStunCalls == stunCalls
            && D2CoreSame(b, a) && a.D2Rolls == b.D2Rolls && BuiltinSame(b, a) && LegacySame(b, a);
    }
    static bool Pure(Kit b, Kit a) { return a.NRuns == b.NRuns && a.NSteps == b.NSteps && a.NHits == b.NHits && a.NDeclined == b.NDeclined && a.NHandRows == b.NHandRows && a.NStunRows == b.NStunRows && a.NHurt == b.NHurt && a.NStunCalls == b.NStunCalls && a.NDrift == b.NDrift && D2CoreSame(b, a) && a.D2Rolls == b.D2Rolls && BuiltinSame(b, a) && LegacySame(b, a); }

    // ── 夹具 ──────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B569_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int ranged = 1)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B569_HERO0") }, new List<CardDef> { Hero("B569_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 20; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static void DealHand(BattleContext ctx, int p, List<CardDef> pool, params string[] ids)
    {
        foreach (var id in ids) { var c = Get(pool, id); if (c != null) ctx.Players[p].Hand.Add(ctx.NewInstance(c)); }
    }
    static int Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Stat(UnitState u)
    {
        return u == null ? "null" : (u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " stun=" + (u.Has(KeywordTable.Stun) ? 1 : 0) + "/" + u.KwValue(KeywordTable.Stun) + " tmp=" + Tmp(u));
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static string Tail(BattleContext ctx, int from, int want)
    {
        var sb = new StringBuilder(); int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count && n < want; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf("[TacticDamageNext]", StringComparison.Ordinal) >= 0) { sb.Append(" || ").Append(s); n++; } } return sb.ToString();
    }
    static bool TryNext(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired, out string why)
    {
        fired = 0; why = null;
        var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
        if (tc == null) { why = "no truth"; return false; }
        return RuleCore.TacticDamageNextTryExecuteForTest(ctx, owner, card, tc, chosen, out fired);
    }

    // ── 合成 truth DTO（只进内存；不进 truth.json）───────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10EnemyAllClean() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }; }
    static CardAbilitiesTruth.CriteriaDto HandCount() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, enemyUnits = 1, includeMinions = 1, includeSpells = 1 }; }
    static CardAbilitiesTruth.DamageDto Dmg(int min, int max, int type, int vo) { return new CardAbilitiesTruth.DamageDto { minDamage = min, maxDamage = max, damageType = type, valueOptions = vo }; }
    static CardAbilitiesTruth.LogicDto Vo80(int min, int max) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta10EnemyAllClean(), multiplier = HandCount(), damage = Dmg(min, max, 0, 80) }; }
    static CardAbilitiesTruth.BuffDto DormantStatsBuff() { return new CardAbilitiesTruth.BuffDto { buffType = 1, armourChange = 1, healthChange = 3, healthValueOptions = 17 }; }
    static CardAbilitiesTruth.BuffDto DormantStunBuff() { return new CardAbilitiesTruth.BuffDto { untilPlayerTurnStart = 1, buffType = 3, trait = 100, healthValueOptions = 17 }; }
    static CardAbilitiesTruth.LogicDto RowDmg(int n, int fm = 0) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(n, n, 0, 0), furtherMultiplier = fm, buff = DormantStatsBuff() }; }
    static CardAbilitiesTruth.LogicDto RowStunDormant(int fm = 1, bool dmg = true, bool stunBuff = true)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30(), furtherMultiplier = fm, damage = dmg ? Dmg(1, 1, 0, 0) : Dmg(0, 0, 0, 0), buff = stunBuff ? DormantStunBuff() : null };
    }
    static CardAbilitiesTruth.AbilityDto Ab(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.AbilityDto[] abs) { return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = abs }; }
    static RuleCore.TacticDamageNextSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.TacticDamageNextDecodeTruthForTest(tc, out why); }
    static T Shallow<T>(T o) where T : class { return (T)typeof(T).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, null); }
    static CardAbilitiesTruth.CardDto CloneTc(CardAbilitiesTruth.CardDto t)
    {
        var c = Shallow(t);
        if (t.abilities != null)
        {
            c.abilities = new CardAbilitiesTruth.AbilityDto[t.abilities.Length];
            for (int i = 0; i < t.abilities.Length; i++)
            {
                var a = Shallow(t.abilities[i]);
                if (a.logic != null)
                {
                    a.logic = new CardAbilitiesTruth.LogicDto[a.logic.Length];
                    for (int j = 0; j < t.abilities[i].logic.Length; j++)
                    {
                        var l = Shallow(t.abilities[i].logic[j]);
                        if (l.targetCriteria != null) l.targetCriteria = Shallow(l.targetCriteria);
                        if (l.multiplier != null) l.multiplier = Shallow(l.multiplier);
                        if (l.damage != null) l.damage = Shallow(l.damage);
                        if (l.buff != null) l.buff = Shallow(l.buff);
                        a.logic[j] = l;
                    }
                }
                c.abilities[i] = a;
            }
        }
        return c;
    }

    static string ClaimSig(CardDef c)
    {
        var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
        if (snaps == null || snaps.Length != 1) return "<snap" + (snaps == null ? "null" : snaps.Length.ToString()) + ">";
        return string.Join(",", snaps[0].StepKinds);
    }
    static SortedDictionary<string, string> ClaimMap(List<CardDef> pool, out int claims)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal); claims = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            claims++; map[c.Id] = ClaimSig(c);
        }
        return map;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  A · 注册顺序 / 全池自然认领（旧 58 逐字不变 + 新 2）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        string order = RuleCore.TacticDamageNextRegisteredForTest();
        // 会话516 范围更新（eventctx_exec 合入）：新增 trigger0_tactic_followup410 同以 Order=130 注册在本帧之后（原版同序后继帧），本帧仍在新序尾部且紧随其后；不再要求是全表最后一项。
        R.Ok(order.EndsWith("trigger0_tactic_damage_next@130>trigger0_tactic_followup410@130", StringComparison.Ordinal), "data.order.newFrameAt130.followedByEventCtxFollowup410At130", order);
        R.Ok(order.IndexOf("trigger0_tactic_atom_mix@120", StringComparison.Ordinal) >= 0 && order.IndexOf("trigger0_tactic_atom_mix@120", StringComparison.Ordinal) < order.Length - 1, "data.order.atomMix120BeforeNew", order);
        R.Ok(order.IndexOf("trigger0_tactic_damage_bulk@5", StringComparison.Ordinal) >= 0 || order.IndexOf("trigger0_tactic@0", StringComparison.Ordinal) == 0, "data.order.legacyFirst", order);

        RuleCore.ResetStructuredAtomRowComposerForTest();
        int claims; var map = ClaimMap(pool, out claims);
        R.Ok(claims == 76 && map.Count == 76, "data.claims.total76MergedWorld", "claims=" + claims + " map=" + map.Count);
        var exp = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var s in Old58) { int k = s.IndexOf("=>", StringComparison.Ordinal); exp[s.Substring(0, k)] = s.Substring(k + 2); }
        int oldOk = 0, oldBad = 0; string firstBad = "";
        foreach (var kv in exp)
        {
            string got; if (!map.TryGetValue(kv.Key, out got)) got = "<missing>";
            if (got == kv.Value) oldOk++; else { oldBad++; if (firstBad.Length == 0) firstBad = kv.Key + " exp=" + kv.Value + " got=" + got; }
        }
        R.Ok(oldOk == 58 && oldBad == 0, "data.claims.old58.idAndKindsExact", "oldOk=" + oldOk + " oldBad=" + oldBad + " " + firstBad);
        int newOk = 0; var newIds = new List<string>();
        foreach (var kv in map) if (!exp.ContainsKey(kv.Key)) { newIds.Add(kv.Key); foreach (var s in New2) if (s == kv.Key + "=>" + kv.Value) newOk++; }
        // 会话516 范围更新：Old58 之外共 18 张 = 本帧自有 GSC59/GOF30 恰 2 张 + 同波其余线正当认领 16 张（costchange2/draw_next/buffothers3b/buffothers3 等）；本帧自有仍恰 2 且逐格 New2 匹配。
        R.Ok(newIds.Count == 18 && newOk == 2, "data.claims.newOwnExactly2.GSC59.GOF30.plus16OtherLinePeers", "new=" + string.Join(";", newIds.ConvertAll(k => k + "=>" + map[k])));
        R.Ok(RuleCore.StructuredTacticDamageNextDriftRejectsForTest == 0, "data.claims.ownDrift0", "ownDrift=" + RuleCore.StructuredTacticDamageNextDriftRejectsForTest);
        R.Ok(RuleCore.StructuredAtomRowComposerDriftForTest == 2, "data.claims.kernelDriftStill2", "kernelDrift=" + RuleCore.StructuredAtomRowComposerDriftForTest);
        R.Ok(RuleCore.StructuredTacticDamageNextRunsForTest == 0 && RuleCore.StructuredTacticDamageBulkRunsForTest == 0, "data.claims.scanIsPureZeroRuns", "nextRuns=" + RuleCore.StructuredTacticDamageNextRunsForTest + " d2Runs=" + RuleCore.StructuredTacticDamageBulkRunsForTest);
        int stillOk = 0, stillBad = 0; string firstStill = "";
        foreach (var id in StillUnclaimed56) { if (map.ContainsKey(id)) { stillBad++; if (firstStill.Length == 0) firstStill = id; } else stillOk++; }
        R.Ok(stillOk == 56 && stillBad == 0, "data.claims.other56StillUnclaimed", "stillOk=" + stillOk + " stillBad=" + stillBad + " " + firstStill);
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  B · 真卡解码/投影/负向
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionLiveDecode(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gsc59 = Get(pool, Gsc59); var gof30 = Get(pool, Gof30);
        RuleCore.ResetStructuredAtomRowComposerForTest();
        string d59 = RuleCore.TacticDamageNextFrameDiagForTest(gsc59);
        R.Ok(d59 == "PLAN rows=1 projection=ok | step0=TacticDamageNext.HandScaledDamage@ta10_allfiltered_clean", "live.GSC59.frameDiag.plan1.handScaled@ta10_allfiltered_clean", d59);
        string tc59; var s59 = RuleCore.TacticDamageNextDecodeTruthForTest(CardAbilitiesTruth.Find(Gsc59), out tc59);
        R.Ok(s59 != null && tc59 == null && s59.RowCount == 1 && s59.FrameKey == "trigger0_tactic_damage_next" && s59.Ca[0] == 10 && s59.Ta[0] == 10 && s59.Kind[0] == KHand && s59.Shape[0] == "ta10_allfiltered_clean", "live.GSC59.snapshot.kind/ca/ta/shape", "why=" + tc59 + " " + (s59 == null ? "null" : string.Join(",", s59.Kind)));
        R.Ok(s59 != null && s59.Amount[0] == 0 && s59.MaxAmount[0] == 1 && s59.DamageType[0] == 0 && s59.ValueOptions[0] == 80 && s59.FurtherMultiplier[0] == 0, "live.GSC59.snapshot.payload.min0.max1.type0.vo80.fm0", s59 == null ? "null" : ("amt=" + s59.Amount[0] + " max=" + s59.MaxAmount[0] + " vo=" + s59.ValueOptions[0] + " fm=" + s59.FurtherMultiplier[0]));
        R.Ok(s59 != null && s59.CardType == 20 && s59.Keyword == 0 && s59.Targeted == 0 && s59.CardMaxTargets == 0 && s59.Name == "Day of Ascension", "live.GSC59.snapshot.cardMeta", s59 == null ? "null" : ("name=" + s59.Name + " targeted=" + s59.Targeted));

        string d30 = RuleCore.TacticDamageNextFrameDiagForTest(gof30);
        R.Ok(d30 == "PLAN rows=2 projection=ok | step0=TacticDamageBulk.Damage@ta30_chosen | step1=TacticDamageNext.StunDormant@ta30_chosen", "live.GOF30.frameDiag.plan2.bulkThenStunDormant@ta30_chosen", d30);
        string tc30; var s30 = RuleCore.TacticDamageNextDecodeTruthForTest(CardAbilitiesTruth.Find(Gof30), out tc30);
        R.Ok(s30 != null && tc30 == null && s30.RowCount == 2 && s30.FrameKey == "trigger0_tactic_damage_next" && s30.Ca[0] == 10 && s30.Ca[1] == 130 && s30.Kind[0] == KDmg && s30.Kind[1] == KStun && s30.Ta[0] == 30 && s30.Ta[1] == 30 && s30.Shape[0] == "ta30_chosen" && s30.Shape[1] == "ta30_chosen", "live.GOF30.snapshot.twoRows.ca10Bulk+ca130StunDormant", "why=" + tc30 + " " + (s30 == null ? "null" : string.Join(",", s30.Kind)));
        R.Ok(s30 != null && s30.Amount[0] == 1 && s30.MaxAmount[0] == 1 && s30.ValueOptions[0] == 0 && s30.FurtherMultiplier[0] == 1 && s30.FurtherMultiplier[1] == 1, "live.GOF30.snapshot.row0.fixed1.fm1.row1.fm1", s30 == null ? "null" : ("amt=" + s30.Amount[0] + " max=" + s30.MaxAmount[0] + " fm=" + string.Join("/", s30.FurtherMultiplier)));
        R.Ok(s30 != null && s30.Targeted == 1 && s30.Keyword == 0 && s30.Name == "Attack Squig", "live.GOF30.snapshot.cardMeta", s30 == null ? "null" : ("name=" + s30.Name + " targeted=" + s30.Targeted));

        // 其余 56 张盘点卡逐卡 NOTMINE（含 13 张已由 damage2/AtomMix 引擎认领但未落账的卡：本帧不截胡、不重复认领）
        int nm = 0, bad = 0; string first = "";
        foreach (var id in StillUnclaimed56)
        {
            var c = Get(pool, id); if (c == null) { bad++; continue; }
            string d = RuleCore.TacticDamageNextFrameDiagForTest(c);
            if (d.StartsWith("NOTMINE:", StringComparison.Ordinal)) nm++; else { bad++; if (first.Length == 0) first = id + " -> " + d; }
        }
        R.Ok(bad == 0 && nm >= 55, "live.unclaimedCards.allNotMine", "notMine=" + nm + " bad=" + bad + " " + first);
        // 旧 damage2 认领的 16 张：直接问本帧也一律 NOTMINE（旧 owner 优先）
        int d2n = 0, d2bad = 0; string d2first = "";
        foreach (var kv in new SortedDictionary<string, string>(StringComparer.Ordinal) { { "ASH49", "" }, { "d3e99cb18b8cbba4081486f57f510f75", "" }, { "AM39", "" }, { "453b0e8f88e094a17866a6979f389ef5", "" }, { "BL52", "" }, { "a84a5b49f0ca9144585058db6987c2a0", "" }, { "708c0306e73fd494eb0f718ddaeea48a", "" }, { "GSC40", "" }, { "f45dd53721b645b4ab45d334edb986af", "" }, { "SAU56", "" }, { "GOF99", "" }, { "GOF32", "" }, { "GOF44", "" }, { "SOR52", "" }, { "468db99b4b10d0745bab346df37d3fb2", "" }, { "TL46", "" }, { "UM37", "" }, { "UM34", "" } })
        {
            var c = Get(pool, kv.Key); if (c == null) { d2bad++; continue; }
            string d = RuleCore.TacticDamageNextFrameDiagForTest(c);
            if (d.StartsWith("NOTMINE:", StringComparison.Ordinal)) d2n++; else { d2bad++; if (d2first.Length == 0) d2first = kv.Key + " -> " + d.Substring(0, Math.Min(120, d.Length)); }
        }
        R.Ok(d2bad == 0 && d2n == 18, "live.oldDamage2Family18.allNotMineYield", "notMine=" + d2n + " bad=" + d2bad + " " + d2first);
    }
    static int CountOf(string[] arr, string v) { int n = 0; foreach (var x in arr) if (x == v) n++; return n; }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  C · GSC59 Day of Ascension 正例（真实 truth + CardDatabase）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionGsc59(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gsc59 = Get(pool, Gsc59);
        if (gsc59 == null) { R.Ok(false, "gsc59.setup", "missing"); return; }
        // G1 · 直驱：敌方手牌 3 张 → 全体敌方(督军+2 随从+1 残骸) 各 3 伤；己方单位/己方手牌/敌方牌库不计
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 1);
            var e1 = Place(ctx, 1, 1, FakeUnit("B569_G1_E1", 2, 5)); var e2 = Place(ctx, 1, 2, FakeUnit("B569_G1_E2", 2, 2)); var e3 = Place(ctx, 1, 3, FakeUnit("B569_G1_E3", 2, 5)); var rem = Place(ctx, 1, 5, FakeUnit("B569_G1_REM", 1, 4)); rem.IsRemnant = true;
            var f1 = Place(ctx, 0, 1, FakeUnit("B569_G1_F1", 2, 5)); var f2 = Place(ctx, 0, 2, FakeUnit("B569_G1_F2", 1, 6));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health;
            DealHand(ctx, 1, pool, "GOF1", "AM39", "UM34"); DealHand(ctx, 0, pool, "ASH49", "GOF30");
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = TryNext(ctx, 0, gsc59, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            bool state = e1.IsAlive && e1.Health == 2 && e1.MaxHealth == 5 && e1.Armor == 0 && Tmp(e1) == 0 && !e2.IsAlive && e2.Health <= 0 && e3.IsAlive && e3.Health == 2 && e3.MaxHealth == 5 && e3.Armor == 0 && rem.IsRemnant && rem.IsAlive && rem.Health == 1 && rem.MaxHealth == 4 && rem.Armor == 0
                && f1.IsAlive && f1.Health == 5 && f2.IsAlive && f2.Health == 6 && h1.Health == h1hp - 3 && h0.Health == h0hp && ctx.Players[0].Hand.Count == 2 && ctx.Players[1].Hand.Count == 3 && ctx.Players[1].Deck.Count == 20;
            bool logs = CountLog(ctx, ev0, "[TacticDamageNext]·GSC59·step0：ca10 vo80 HandScaledDamage 公式 min + max × 目标数 = 0 + 1 × 3 = 3") == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 5 && CountLog(ctx, ev0, "「B569_HERO1」 ca10 vo80 动态伤害 3 点") == 1 && CountLog(ctx, ev0, "[TacticDamageNext]·GSC59·tactic：trigger0_tactic_damage_next") == 1 && LogIdx(ctx, ev0, "HandScaledDamage 公式") < LogIdx(ctx, ev0, "唯一原语 Hurt");
            bool kit = ExecNext(k0, k1, 1, 5, 0, 1, 0, 5, 0);
            R.Ok(ok && fired == 5 && ctx.RandomNumbersIndex - ri0 == 0 && state, "pos.GSC59.direct.enemyHand3.allEnemies(warlord+3units+remnant)3dmg.friendlyAndOwnHandAndDeckIgnored", "ok=" + ok + " fired=" + fired + " why=" + why + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(e3) + " | " + Stat(rem) + " | " + Stat(f1) + " | h0=" + h0.Health + " h1=" + h1.Health + "/" + h1.MaxHealth + Tail(ctx, ev0, 2));
            R.Ok(kit, "pos.GSC59.direct.counters.nextRun1_Steps1_Hits5.handRows1.hurtCalls5.d2/builtin/legacyUntouched", KDelta(k0, k1));
            R.Ok(logs, "pos.GSC59.direct.logs.formulaBeforeHurt.fiveHurtIncludingWarlord.summary", "formula=" + CountLog(ctx, ev0, "HandScaledDamage 公式") + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") + " summary=" + CountLog(ctx, ev0, "·tactic：trigger0_tactic_damage_next"));
        }
        // G2 · 敌方手牌数 0/1/2/4 动态：每个敌方目标(督军+随从2 个)受到恰为张数的伤害；空手 0 伤仍走 2 次 Hurt（原语处理 0 量）且 HP 不变
        foreach (int n in new int[] { 0, 1, 2, 4 })
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 20 + n);
            var e1 = Place(ctx, 1, 1, FakeUnit("B569_G2_E1", 2, 9)); var own = Place(ctx, 0, 2, FakeUnit("B569_G2_OWN", 2, 9));
            var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health;
            string[] cards = { "GOF1", "AM39", "UM34", "ASH49" };
            for (int i = 0; i < n; i++) DealHand(ctx, 1, pool, cards[i]);
            DealHand(ctx, 0, pool, "GOF1", "AM39", "UM34");
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = TryNext(ctx, 0, gsc59, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            bool state = e1.IsAlive && e1.Health == 9 - n && e1.MaxHealth == 9 && e1.Armor == 0 && own.Health == 9 && h1.Health == h1hp - n && ctx.Players[1].Hand.Count == n && ctx.Players[0].Hand.Count == 3;
            bool kit = ExecNext(k0, k1, 1, 2, 0, 1, 0, 2, 0);
            R.Ok(ok && fired == 2 && state && kit && ctx.RandomNumbersIndex - ri0 == 0, "pos.GSC59.dynamic.enemyHand" + n + ".warlordAndUnitTake" + n + ".rng0", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(own) + " | h1=" + h1.Health + "/" + h1hp + " " + KDelta(k0, k1));
        }
        // G3 · 敌方督军阵亡（只有 2 血 + 手牌 2 张）→ 击杀走 Hurt 死亡链；仍计命中=目标已处理
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 30); var e1 = Place(ctx, 1, 1, FakeUnit("B569_G3_E1", 2, 5)); var h1 = ctx.Players[1].Warlord; h1.Health = 2; DealHand(ctx, 1, pool, "GOF1", "AM39");
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 0, gsc59, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 2 && !h1.IsAlive && h1.Health <= 0 && e1.IsAlive && e1.Health == 3 && e1.MaxHealth == 5 && ExecNext(k0, k1, 1, 2, 0, 1, 0, 2, 0), "pos.GSC59.lethalOnWarlord.h2.dmg2.dead.unitAlsoHit5to3.hits2", "ok=" + ok + " fired=" + fired + " " + Stat(h1) + " | " + Stat(e1) + " | " + KDelta(k0, k1));
        }
        // G4 · 自然 PlayCard：真手牌 → 生产链 → 本帧；付 10 能；敌方手牌 2 → 全体 2 伤
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0];
            var e1 = Place(ctx, 1, 1, FakeUnit("B569_G4_E1", 2, 6)); var e2 = Place(ctx, 1, 2, FakeUnit("B569_G4_E2", 2, 6)); var own = Place(ctx, 0, 1, FakeUnit("B569_G4_OWN", 2, 6));
            DealHand(ctx, 1, pool, "GOF1", "ASH49"); DealHand(ctx, 0, pool, "GOF30");
            var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health;
            p0.Hand.Add(ctx.NewInstance(gsc59)); int idx = p0.Hand.Count - 1; int e0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 0, out placed, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = code == RuleCodes.OK && p0.Energy == e0 - 10 && p0.Energy == 10 && e1.IsAlive && e1.Health == 4 && e2.IsAlive && e2.Health == 4 && own.Health == 6 && h1.Health == h1hp - 2;
            bool kit = ExecNext(k0, k1, 1, 3, 0, 1, 0, 3, 0);
            R.Ok(state && kit && ctx.RandomNumbersIndex - ri0 == 0 && p0.Hand.Count == 1, "pos.GSC59.natural.PlayCard.code0.paid10.enemyHand2.warlord+2unitsTake2dmg.nextRun1_Steps1_Hits3", "code=" + code + " energy=" + e0 + "→" + p0.Energy + " placed=" + placed + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(own) + " | " + KDelta(k0, k1) + Tail(ctx, ev0, 2));
            R.Ok(CountLog(ctx, ev0, "[TacticDamageNext]·GSC59·tactic：trigger0_tactic_damage_next") == 1 && CountLog(ctx, ev0, "普通战术 trigger0 整卡闭合结算完成 1 步") == 1, "pos.GSC59.natural.log.productionFramePath", "summary=" + CountLog(ctx, ev0, "trigger0_tactic_damage_next") + " chain=" + CountLog(ctx, ev0, "整卡闭合结算完成"));
        }
        // G5 · 敌方玩家 1 打出（owner=1）：数的是 owner 的敌方手牌 = 玩家 0 手牌
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 50); var myUnit = Place(ctx, 0, 1, FakeUnit("B569_G5_P0U", 2, 7)); var theirUnit = Place(ctx, 1, 1, FakeUnit("B569_G5_P1U", 2, 7));
            DealHand(ctx, 0, pool, "GOF1", "AM39", "UM34"); DealHand(ctx, 1, pool, "ASH49");
            var h0 = ctx.Players[0].Warlord; int h0hp = h0.Health;
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 1, gsc59, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 2 && myUnit.IsAlive && myUnit.Health == 4 && theirUnit.Health == 7 && h0.Health == h0hp - 3 && ExecNext(k0, k1, 1, 2, 0, 1, 0, 2, 0), "pos.GSC59.owner1.countsOwner0Hand3.enemySideP0Takes3", "ok=" + ok + " fired=" + fired + " " + Stat(myUnit) + " | " + Stat(theirUnit) + " | h0=" + h0.Health + "/" + h0hp);
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  D · GOF30 Attack Squig 正例（两行整卡：ca10 既有 TacticDamageBulkHandler + ca130 StunDormant）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionGof30(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gof30 = Get(pool, Gof30);
        if (gof30 == null) { R.Ok(false, "gof30.setup", "missing"); return; }
        // F1 · 直驱：点定敌方随从 → 1 伤 + 眩晕；休眠 +1甲/+3血 不施加；其他单位/督军不动
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 101);
            var e1 = Place(ctx, 1, 1, FakeUnit("B569_F1_E1", 3, 6)); var e2 = Place(ctx, 1, 2, FakeUnit("B569_F1_E2", 2, 4)); var f1 = Place(ctx, 0, 1, FakeUnit("B569_F1_F1", 2, 6));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health, e2hp = e2.Health, f1hp = f1.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = TryNext(ctx, 0, gof30, e1, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            bool state = e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Attack == 3 && e1.RangedAttack == 1
                && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1
                && e2.IsAlive && e2.Health == e2hp && !e2.Has(KeywordTable.Stun) && f1.IsAlive && f1.Health == f1hp && !f1.Has(KeywordTable.Stun) && h0.Health == h0hp && h1.Health == h1hp && !h0.Has(KeywordTable.Stun) && !h1.Has(KeywordTable.Stun);
            int i0 = LogIdx(ctx, ev0, "[TacticDamageNext]·GOF30·step0："), i1 = LogIdx(ctx, ev0, "[TacticDamageNext]·GOF30·step1：");
            bool logs = i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "[TacticDamageNext]·GOF30·step0：ca10 doDamage（TacticDamageBulk · ta30_chosen · 固定 Normal vo0/type0 1") == 1 && CountLog(ctx, ev0, "[TacticDamageNext]·GOF30·step1：") >= 1 && CountLog(ctx, ev0, "[TacticDamageNext]·GOF30·step1：「B569_F1_E1」 ca130 Stun（TacticDamageNext.StunDormant · ta30_chosen · fm=1") == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 1;
            bool kit = ExecNext(k0, k1, 2, 2, 0, 0, 1, 0, 1);
            R.Ok(ok && fired == 2 && state && ctx.RandomNumbersIndex - ri0 == 0, "pos.GOF30.direct.fired2.hurt1+stun1.dormantBuffNotApplied.hp5/6.arm0", "ok=" + ok + " fired=" + fired + " why=" + why + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(f1) + Tail(ctx, ev0, 3));
            R.Ok(kit, "pos.GOF30.direct.counters.nextRun1_Steps2_Hits2.stunRows1.stunCalls1.hurtCalls0.d2FrameUntouched.builtin/legacyUntouched", KDelta(k0, k1));
            R.Ok(logs, "pos.GOF30.direct.logs.step0BulkThenStep1StunDormant.oneHurt.oneStun", "i0=" + i0 + " i1=" + i1 + " bulk=" + CountLog(ctx, ev0, "TacticDamageBulk · ta30_chosen · 固定 Normal vo0/type0 1") + " stun=" + CountLog(ctx, ev0, "TacticDamageNext.StunDormant · ta30_chosen · fm=1") + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)"));
            R.Ok(CountLog(ctx, ev0, "[TacticDamageNext]·GOF30·tactic：trigger0_tactic_damage_next") == 1, "pos.GOF30.direct.summaryLog", "summary=" + CountLog(ctx, ev0, "·tactic：trigger0_tactic_damage_next"));
        }
        // F2 · 再施放一次（已眩晕目标重施加）：仍 1 伤；CtlStunOne 对已眩晕返回真（重施加），不叠第二层
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 102); var e1 = Place(ctx, 1, 1, FakeUnit("B569_F2_E1", 3, 6));
            Kit k0 = Now(); int fired1, fired2; string why1, why2;
            bool ok1 = TryNext(ctx, 0, gof30, e1, out fired1, out why1); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool ok2 = TryNext(ctx, 0, gof30, e1, out fired2, out why2); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
            R.Ok(ok1 && ok2 && fired1 == 2 && fired2 == 2 && e1.Health == 4 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1 && ExecNext(k0, k1, 2, 2, 0, 0, 1, 0, 1) && ExecNext(k1, k2, 2, 2, 0, 0, 1, 0, 1), "pos.GOF30.twice.reStunReturnsTrue.hp4/6.singleStunLayer.kw1", "ok1=" + ok1 + " ok2=" + ok2 + " fired=" + fired1 + "/" + fired2 + " " + Stat(e1) + " | " + KDelta(k1, k2));
        }
        // F3 · 点定 1 血敌人：先伤害致死 → 后置眩晕对该死目标 CtlStunOne 返回假；fired=1，declined 计 0（totalHits>0）
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 103); var e1 = Place(ctx, 1, 1, FakeUnit("B569_F3_E1", 3, 1));
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 0, gof30, e1, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 1 && !e1.IsAlive && e1.Health <= 0 && ExecNext(k0, k1, 2, 1, 0, 0, 1, 0, 1), "pos.GOF30.lethalTarget.fired1(onlyHurt).stunOnDeadNoHit", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(e1) + " | " + KDelta(k0, k1));
        }
        // F4 · chosen=null（点定卡未给目标）：ta30 适配器给 Empty（合法空目标表）⇒ 两行都走、零目标零命中：fired=0、declined+1、零伤害零眩晕、无半执行
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 104); var e1 = Place(ctx, 1, 1, FakeUnit("B569_F4_E1", 3, 6));
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 0, gof30, null, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 0 && e1.Health == 6 && e1.MaxHealth == 6 && e1.Armor == 0 && !e1.Has(KeywordTable.Stun) && ExecNext(k0, k1, 2, 0, 1, 0, 1, 0, 0), "boundary.GOF30.chosenNull.emptyTargetTable.zeroHits.declined1.zeroState", "ok=" + ok + " fired=" + fired + " " + Stat(e1) + " | " + KDelta(k0, k1));
        }
        // F5 · chosen 带 Synapse ⇒ 执行前守卫让回旧路；零计数零状态零伤害零眩晕
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 105); var e1 = Place(ctx, 1, 1, FakeUnit("B569_F5_E1", 3, 6)); e1.AddKeyword(KeywordTable.Synapse, 1);
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 0, gof30, e1, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(!ok && fired == 0 && e1.Health == 6 && !e1.Has(KeywordTable.Stun) && Pure(k0, k1), "neg.GOF30.chosenSynapse.preExecutionGuardYield.zeroCounters", "ok=" + ok + " " + Stat(e1) + " | " + KDelta(k0, k1) + " syn=" + e1.Has(KeywordTable.Synapse));
        }
        // F6 · 目标带 unstunnable(250)：伤害仍生效 1；CtlStunOne 免疫返回假 → fired=1、stunCalls=1、状态只掉血不眩晕
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 106); var e1 = Place(ctx, 1, 1, FakeUnit("B569_F6_E1", 3, 6)); e1.AddKeyword("unstunnable", 1);
            Kit k0 = Now(); int fired; string why; bool ok = TryNext(ctx, 0, gof30, e1, out fired, out why); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
            R.Ok(ok && fired == 1 && e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && !e1.Has(KeywordTable.Stun) && ExecNext(k0, k1, 2, 1, 0, 0, 1, 0, 1), "pos.GOF30.unstunnableTarget.hurtStillHits1.stunImmuneNoHit.stunCallsStill1", "ok=" + ok + " fired=" + fired + " " + Stat(e1) + " | " + KDelta(k0, k1));
        }
        // F7 · 自然 PlayCard：真手牌付 1 能 → 本帧两行；点定敌方随从 e1
        {
            RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(pool, SeedBase + 110); var p0 = ctx.Players[0];
            var e1 = Place(ctx, 1, 1, FakeUnit("B569_F7_E1", 3, 6)); var e2 = Place(ctx, 1, 2, FakeUnit("B569_F7_E2", 2, 4)); var own = Place(ctx, 0, 1, FakeUnit("B569_F7_OWN", 2, 6));
            p0.Hand.Add(ctx.NewInstance(gof30)); int idx = p0.Hand.Count - 1; int en0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 0, out placed, e1); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = code == RuleCodes.OK && p0.Energy == en0 - 1 && p0.Energy == 19 && e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1 && e2.Health == 4 && own.Health == 6 && !e2.Has(KeywordTable.Stun) && !own.Has(KeywordTable.Stun);
            bool kit = ExecNext(k0, k1, 2, 2, 0, 0, 1, 0, 1);
            R.Ok(state && kit && ctx.RandomNumbersIndex - ri0 == 0, "pos.GOF30.natural.PlayCard.code0.paid1.hurt1+stun1.nextRun1_Steps2_Hits2", "code=" + code + " energy=" + en0 + "→" + p0.Energy + " placed=" + placed + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + KDelta(k0, k1) + Tail(ctx, ev0, 3));
            R.Ok(CountLog(ctx, ev0, "[TacticDamageNext]·GOF30·tactic：trigger0_tactic_damage_next") == 1 && CountLog(ctx, ev0, "普通战术 trigger0 整卡闭合结算完成 2 步") == 1, "pos.GOF30.natural.log.productionFrameTwoSteps", "summary=" + CountLog(ctx, ev0, "trigger0_tactic_damage_next") + " chain=" + CountLog(ctx, ev0, "整卡闭合结算完成 2 步"));
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  E · 合成正例 / 负例（纯 truth 解码；证明通用形状而非卡号）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegT(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        R.Ok(s == null && why != null && why.IndexOf(needle ?? "", StringComparison.Ordinal) >= 0, "neg." + label, "snap=" + (s == null ? "null" : "PLAN") + " why=" + why);
    }
    static void NegS(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle) { NegT(R, label, tc, needle); }
    static void SectionSynth(OwnerAssertReporter R)
    {
        // 纯函数 vo80 公式：min + max × 目标数（×fm 若 fm>0），不是 (min+max)×n
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(0, 1, 3, 0) == 3, "synth.formula.min0.max1.cnt3.fm0=>3", RuleCore.TacticDamageNextHandScaledAmountForTest(0, 1, 3, 0).ToString());
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(1, 2, 3, 0) == 7, "synth.formula.min1.max2.cnt3=>7(not9)", RuleCore.TacticDamageNextHandScaledAmountForTest(1, 2, 3, 0).ToString());
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(2, 3, 0, 0) == 2, "synth.formula.cnt0.returnsMin2", RuleCore.TacticDamageNextHandScaledAmountForTest(2, 3, 0, 0).ToString());
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(0, 1, 4, 1) == 4, "synth.formula.fm1.cnt4=>4", RuleCore.TacticDamageNextHandScaledAmountForTest(0, 1, 4, 1).ToString());
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(1, 2, 3, 2) == 13, "synth.formula.fm2.cnt3=>1+2*6=13", RuleCore.TacticDamageNextHandScaledAmountForTest(1, 2, 3, 2).ToString());
        R.Ok(RuleCore.TacticDamageNextHandScaledAmountForTest(5, 7, 0, 0) == 5, "synth.formula.cnt0.max7.returnsMin5", RuleCore.TacticDamageNextHandScaledAmountForTest(5, 7, 0, 0).ToString());

        // 正例 · vo80 任意 min/max 泛型（非 GSC59 专属数值）
        { string why; var s = Snap(Tc("B569_SYN_VO80", Ab(0, Vo80(0, 1))), out why); R.Ok(s != null && s.RowCount == 1 && s.Kind[0] == KHand && s.Amount[0] == 0 && s.MaxAmount[0] == 1 && s.ValueOptions[0] == 80 && s.FurtherMultiplier[0] == 0 && s.Ca[0] == 10, "synth.pos.vo80.min0.max1", "why=" + why); }
        { string why; var s = Snap(Tc("B569_SYN_VO80B", Ab(0, Vo80(2, 3))), out why); R.Ok(s != null && s.Amount[0] == 2 && s.MaxAmount[0] == 3 && s.Kind[0] == KHand, "synth.pos.vo80.min2.max3.genericPayload", "why=" + why); }
        { var r = Vo80(0, 1); r.furtherMultiplier = 1; r.targetCriteria = Ta30(); string why; var s = Snap(Tc("B569_SYN_VO80C", Ab(0, r)), out why); R.Ok(s != null && s.FurtherMultiplier[0] == 1 && s.Kind[0] == KHand && s.Ta[0] == 30, "synth.pos.vo80.fm1.ta30ChosenAccepted", "why=" + why); }
        { var r = Vo80(0, 1); r.multiplier.friendlyUnits = 0; string why; var s = Snap(Tc("B569_SYN_VO80D", Ab(0, r)), out why); R.Ok(s != null && s.Kind[0] == KHand, "synth.pos.vo80.baseline", "why=" + why); }

        // 负例 · vo80 值/修饰/兄弟载荷
        { var r = Vo80(0, 1); r.damage.valueOptions = 0; NegT(R, "vo80.vo0WithMultiplier", Tc("B569_N1", Ab(0, r)), "valueOptions"); }
        { var r = Vo80(0, 1); r.damage.damageType = 5; NegT(R, "vo80.type5", Tc("B569_N2", Ab(0, r)), "damageType=5"); }
        { var r = Vo80(-1, 1); NegT(R, "vo80.minNegative", Tc("B569_N3", Ab(0, r)), "min>=0"); }
        { var r = Vo80(0, 0); NegT(R, "vo80.max0", Tc("B569_N4", Ab(0, r)), "max>=1"); }
        { var r = Vo80(0, 1); r.furtherMultiplier = 2; NegT(R, "vo80.fm2", Tc("B569_N5", Ab(0, r)), "furtherMultiplier=2"); }
        { var r = Vo80(0, 1); r.playersAffected = 10; NegT(R, "vo80.pa10", Tc("B569_N6", Ab(0, r)), "playersAffected=10"); }
        { var r = Vo80(0, 1); r.chanceOfHappening = 25; NegT(R, "vo80.chance25", Tc("B569_N7", Ab(0, r)), "chanceOfHappening=25"); }
        { var r = Vo80(0, 1); r.checkIfCasterInPlay = 1; NegT(R, "vo80.checkCaster", Tc("B569_N8", Ab(0, r)), "checkIfCasterInPlay"); }
        { var r = Vo80(0, 1); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; NegT(R, "vo80.siblingBuffNonNeutral", Tc("B569_N9", Ab(0, r)), "兄弟载荷"); }
        { var r = Vo80(0, 1); r.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF1" } }; NegT(R, "vo80.siblingSummonNonNeutral", Tc("B569_N10", Ab(0, r)), "兄弟载荷"); }
        { var r = Vo80(0, 1); r.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; NegT(R, "vo80.siblingHealNonNeutral", Tc("B569_N11", Ab(0, r)), "兄弟载荷"); }
        { var r = Vo80(0, 1); r.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; NegT(R, "vo80.siblingManaNonNeutral", Tc("B569_N12", Ab(0, r)), "兄弟载荷"); }
        // 负例 · vo80 multiplier 封闭形状
        { var r = Vo80(0, 1); r.multiplier.targetsAffected = 10; NegT(R, "vo80.multTa10", Tc("B569_N13", Ab(0, r)), "≠50"); }
        { var r = Vo80(0, 1); r.multiplier.friendlyUnits = 1; r.multiplier.enemyUnits = 0; NegT(R, "vo80.multFriendlyHand", Tc("B569_N14", Ab(0, r)), "friendlyUnits"); }
        { var r = Vo80(0, 1); r.multiplier.enemyUnits = 0; NegT(R, "vo80.multEnemyUnits0", Tc("B569_N15", Ab(0, r)), "enemyUnits"); }
        { var r = Vo80(0, 1); r.multiplier.includeMinions = 0; NegT(R, "vo80.multNoMinions", Tc("B569_N16", Ab(0, r)), "includeMinions"); }
        { var r = Vo80(0, 1); r.multiplier.includeSpells = 0; NegT(R, "vo80.multNoSpells", Tc("B569_N17", Ab(0, r)), "includeSpells"); }
        { var r = Vo80(0, 1); r.multiplier.includeHero = 1; NegT(R, "vo80.multIncludeHero", Tc("B569_N18", Ab(0, r)), "池旗"); }
        { var r = Vo80(0, 1); r.multiplier.includeRemnants = 1; NegT(R, "vo80.multIncludeRemnants", Tc("B569_N19", Ab(0, r)), "池旗"); }
        { var r = Vo80(0, 1); r.multiplier.maxTargets = 1; NegT(R, "vo80.multMaxTargets1", Tc("B569_N20", Ab(0, r)), "maxTargets"); }
        { var r = Vo80(0, 1); r.multiplier.keywordFilter = 5; NegT(R, "vo80.multKeywordFilter", Tc("B569_N21", Ab(0, r)), "筛选"); }
        { var r = Vo80(0, 1); r.multiplier.conditionsFilter = 40; NegT(R, "vo80.multCond40", Tc("B569_N22", Ab(0, r)), "条件筛选"); }
        { var r = Vo80(0, 1); r.multiplier.filterSpecificCards = new[] { "GOF1" }; NegT(R, "vo80.multSpecificCards", Tc("B569_N23", Ab(0, r)), "filterSpecificCards"); }
        { var r = Vo80(0, 1); r.multiplier.excludeNotSelf = 1; NegT(R, "vo80.multExcludeFlag", Tc("B569_N24", Ab(0, r)), "排除旗"); }
        { var r = Vo80(0, 1); r.multiplier = null; NegT(R, "vo80.multAbsent", Tc("B569_N25", Ab(0, r)), "multiplier 缺席"); }
        // 负例 · 卡级/ability 级闸
        { var t = Tc("B569_N26", Ab(0, Vo80(0, 1))); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 1275, _traitValue = 2 } }; NegT(R, "card.nonInertTraitOath", t, "不在封闭集"); }
        { var t = Tc("B569_N27", Ab(0, Vo80(0, 1))); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 } }; string why; var s = Snap(t, out why); R.Ok(s != null && s.Kind[0] == KHand, "pos.inertEphemeralTraitAllowed", "why=" + why); }
        { var t = Tc("B569_N28", Ab(0, Vo80(0, 1))); t.keyword = 10; NegT(R, "card.keyword10", t, "keyword=10"); }
        { var t = Tc("B569_N29", Ab(0, Vo80(0, 1))); t.hasActiveAbility = 1; NegT(R, "card.hasActive1", t, "hasActiveAbility"); }
        { var t = Tc("B569_N30", Ab(0, Vo80(0, 1)), Ab(0, Vo80(0, 1))); NegT(R, "ability.twoTrigger0Abilities", t, "abilities.Length=2"); }
        { var t = Tc("B569_N31", Ab(600, Vo80(0, 1))); NegT(R, "ability.trigger600", t, "非全零"); }
        { var t = Tc("B569_N32", Ab(0, Vo80(0, 1))); t.abilities[0].priority = 1; NegT(R, "ability.priority1", t, "非全零"); }
        { var t = Tc("B569_N33", Ab(0, Vo80(0, 1))); t.abilities[0].abilityContext = 50; NegT(R, "ability.ctx50", t, "非全零"); }
        { var t = Tc("B569_N34", Ab(0, Vo80(0, 1))); t.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; NegT(R, "ability.boardCriteriaNonNeutral", t, "闸非中性"); }
        { var t = Tc("B569_N35", Ab(0, Vo80(0, 1))); t.cardType = 0; NegT(R, "card.cardType0Unit", t, "cardType=0"); }
        { var t = Tc("B569_N36", Ab(0, Vo80(0, 1))); t.hasAlternativeAbility = 1; NegT(R, "card.hasAlternative1", t, "hasAlternativeAbility"); }

        // 正例 · 合成 GOF30-like 休眠眩晕族
        { var t = Tc("B569_SYN_STUN", Ab(0, RowDmg(1, 1), RowStunDormant(1, true, true))); string why; var s = Snap(t, out why); R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == KDmg && s.Kind[1] == KStun && s.FurtherMultiplier[0] == 1 && s.FurtherMultiplier[1] == 1 && s.Ca[1] == 130, "synth.pos.gof30Like.directDecode.rows2.bulk+stunDormant", "why=" + why); }
        { var t = Tc("B569_SYN_STUN4", Ab(0, RowDmg(1, 0), RowStunDormant(0, false, true))); string why; var s = Snap(t, out why); R.Ok(s != null && s.Kind[1] == KStun && s.FurtherMultiplier[1] == 0, "synth.pos.stun.fm0.withDormantStunBuffOnly", "why=" + why); }
        { var t = Tc("B569_SYN_STUN5", Ab(0, RowDmg(1, 1), RowStunDormant(0, true, true))); string why; var s = Snap(t, out why); R.Ok(s != null && s.Kind[1] == KStun && s.FurtherMultiplier[1] == 0, "synth.pos.stun.fm0.withDormantFixedDamageAndStunBuff", "why=" + why); }
        { var t = Tc("B569_N37", Ab(0, RowDmg(2, 0), RowStunDormant(0, true, false))); NegT(R, "stun.dormantFixedDamageOnly.legacyV2TerritoryRejected", t, "无休眠 stun"); }
        { var t = Tc("B569_N38", Ab(0, RowDmg(3, 1), RowStunDormant(1, false, false))); NegT(R, "stun.fm1OnlyNeutralBuff.legacyV2TerritoryRejected", t, "无休眠 stun"); }
        { var t = Tc("B569_N39", Ab(0, RowDmg(3, 0), RowStunDormant(0, false, false))); NegT(R, "stun.plainNeutralLegacyLaneRejected", t, "纯中立"); }
        // 负例 · StunDormant
        { var r = RowStunDormant(0, false, false); var t = Tc("B569_N40", Ab(0, r)); NegT(R, "stun.pureNeutralFm0BelongsToOldLineA", t, "纯中立"); }
        { var r = RowStunDormant(1, true, true); r.furtherMultiplier = 2; NegT(R, "stun.fm2", Tc("B569_N41", Ab(0, RowDmg(1, 1), r)), "furtherMultiplier=2"); }
        { var r = RowStunDormant(1, true, true); r.damage = Dmg(2, 3, 0, 0); NegT(R, "stun.dormantDamageNotFixed", Tc("B569_N42", Ab(0, RowDmg(1, 1), r)), "休眠 damage 非封闭形"); }
        { var r = RowStunDormant(1, true, true); r.damage = Dmg(1, 1, 5, 0); NegT(R, "stun.dormantDamageType5", Tc("B569_N43", Ab(0, RowDmg(1, 1), r)), "休眠 damage 非封闭形"); }
        { var r = RowStunDormant(1, true, true); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 390, untilPlayerTurnStart = 1 }; NegT(R, "stun.dormantBuffWrongTrait", Tc("B569_N44", Ab(0, RowDmg(1, 1), r)), "休眠 buff 非封闭"); }
        { var r = RowStunDormant(1, true, true); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2, untilPlayerTurnStart = 1 }; NegT(R, "stun.dormantBuffStatChange", Tc("B569_N45", Ab(0, RowDmg(1, 1), r)), "休眠 buff 非封闭"); }
        { var r = RowStunDormant(1, true, true); r.playersAffected = 10; NegT(R, "stun.pa10", Tc("B569_N46", Ab(0, RowDmg(1, 1), r)), "playersAffected=10"); }
        { var r = RowStunDormant(1, true, true); r.chanceOfHappening = 50; NegT(R, "stun.chance50", Tc("B569_N47", Ab(0, RowDmg(1, 1), r)), "chanceOfHappening=50"); }
        { var r = RowStunDormant(1, true, true); r.multiplier = Ta10EnemyAllClean(); NegT(R, "stun.multiplierPresent", Tc("B569_N48", Ab(0, RowDmg(1, 1), r)), "multiplier 非缺席"); }
        { var r = RowStunDormant(1, true, true); r.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 }; NegT(R, "stun.siblingHealNonNeutral", Tc("B569_N49", Ab(0, RowDmg(1, 1), r)), "兄弟载荷"); }
        { var r = RowStunDormant(1, true, true); r.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; NegT(R, "stun.siblingManaNonNeutral", Tc("B569_N50", Ab(0, RowDmg(1, 1), r)), "兄弟载荷"); }
        { var t = Tc("B569_SYN_STUN_ONLY", Ab(0, RowStunDormant(1, true, true))); string why; var s = Snap(t, out why); R.Ok(s != null && s.RowCount == 1 && s.Kind[0] == KStun && s.Ca[0] == 130 && s.FurtherMultiplier[0] == 1, "synth.pos.stunDormantOnly.oneRowWholeCardClosable", "why=" + why); }
        { var t = Tc("B569_N51", Ab(0, RowStunDormant(1, true, true), new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = Ta30(), buff = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 30 } })); NegT(R, "stun.mixedWithUnknownCa30Bt8Rejected", t, "chosenAbility=30"); }
        // 负例 · 混合不认识的 ca / 全既有形不重复认领
        { var t = Tc("B569_N52", Ab(0, RowDmg(1, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = Ta30(), buff = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 30 } })); NegT(R, "mix.ca30Bt8Unsupported", t, "chosenAbility=30"); }
        { var t = Tc("B569_N53", Ab(0, RowDmg(1, 1))); NegT(R, "mix.pureExistingOnly.notDuplicateClaim", t, "不重复认领"); }
        { var t = Tc("B569_N54", Ab(0, new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(2, 4, 5, 90) })); NegT(R, "mix.pureExistingRangeOnly.notDuplicateClaim", t, "不重复认领"); }
        { var r = Vo80(0, 1); r.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 77 }; NegT(R, "vo80.targetAffected77Unregistered", Tc("B569_N55", Ab(0, r)), "目标形状"); }
        { var r = Vo80(0, 1); r.targetCriteria = Ta30(); string why; var s = Snap(Tc("B569_SYN_VO80_TA30", Ab(0, r)), out why); R.Ok(s != null && s.Kind[0] == KHand && s.Ta[0] == 30, "synth.pos.vo80.onTa30ChosenAcceptedAnyRegisteredTargetShape", "why=" + why); }
        { var r = Vo80(0, 1); r.targetCriteria = null; NegT(R, "vo80.targetAbsent", Tc("B569_N56", Ab(0, r)), "目标形状"); }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  F · 运行期 Drift 闸：投影不符 ⇒ 本帧独立 Drift+1（同卡同因一次）、整卡 false、零计数零状态零 RNG；随后 Reset 归零
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var tc59 = CardAbilitiesTruth.Find(Gsc59);
        // 占位 CardDef（非真池运行期对象）不携带 abilityDamage/conditions/mult 行 ⇒ 运行期投影必不符
        var fake59 = new CardDef(Gsc59, "Day of Ascension", "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0);
        var ctx = Ctx(pool, SeedBase + 201); var e1 = Place(ctx, 1, 1, FakeUnit("B569_DR1_E1", 2, 6)); var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health; DealHand(ctx, 1, pool, "GOF1", "AM39");
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; bool ok = RuleCore.TacticDamageNextTryExecuteForTest(ctx, 0, fake59, tc59, null, out fired); Kit k1 = Now(); RuleCore.PumpActionQueues(ctx);
        bool pure = a(k0, k1) && fired == 0 && ctx.RandomNumbersIndex == ri0 && e1.Health == 6 && h1.Health == h1hp && CountLog(ctx, ev0, "[TacticDamageNext]") == 0;
        R.Ok(!ok && !pure && k1.NDrift - k0.NDrift == 1 && k1.NRuns == k0.NRuns && k1.NSteps == k0.NSteps && k1.NHits == k0.NHits && D2CoreSame(k0, k1) && BuiltinSame(k0, k1) && LegacySame(k0, k1) && fired == 0 && ctx.RandomNumbersIndex == ri0 && e1.Health == 6 && h1.Health == h1hp, "drift.runtimeProjectionMismatch.reject.zeroState.selfDrift+1", "ok=" + ok + " " + KDelta(k0, k1) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1));
        // 同卡同因第二次只记一次
        int fired2; bool ok2 = RuleCore.TacticDamageNextTryExecuteForTest(ctx, 0, fake59, tc59, null, out fired2); Kit k2 = Now();
        R.Ok(!ok2 && k2.NDrift == k1.NDrift && k2.NRuns == k0.NRuns, "drift.sameCardSameReasonCountedOnce", "drift=" + k1.NDrift + "→" + k2.NDrift);
        RuleCore.ResetStructuredTacticDamageNextForTest();
        R.Ok(RuleCore.StructuredTacticDamageNextDriftRejectsForTest == 0 && RuleCore.StructuredTacticDamageNextRunsForTest == 0, "drift.resetClearsOwnCounters", "drift=" + RuleCore.StructuredTacticDamageNextDriftRejectsForTest);
    }
    static bool a(Kit b, Kit a2) { return a2.NRuns == b.NRuns && a2.NSteps == b.NSteps && a2.NHits == b.NHits && a2.NDrift == b.NDrift && D2CoreSame(b, a2) && BuiltinSame(b, a2) && LegacySame(b, a2); }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA_ORDER_CLAIMS", delegate { SectionData(R, pool); });
            R.Section("LIVE_DECODE", delegate { SectionLiveDecode(R, pool); });
            R.Section("POS_GSC59", delegate { SectionGsc59(R, pool); });
            R.Section("POS_GOF30", delegate { SectionGof30(R, pool); });
            R.Section("SYNTH_POS_NEG", delegate { SectionSynth(R); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { RuleCore.ResetStructuredTacticDamageNextForTest(); }
        R.Finish();
    }
}
