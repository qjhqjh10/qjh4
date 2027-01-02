// B578_AtomDamageStun_Assert.cs — 会话517 · 基础框架 Wave2 · M2-03 · P-DMG 试点：生产级通用原子 Damage（Fixed / Range / HandScaled vo80）+ Stun（休眠残块只记不施加）
//
// 被测产品：Core/StructuredAbility_AtomComposer_AtomDamageStun.cs（新增：AtomDamageHandler / AtomStunHandler + 公共只读 ForTest）
//           Core/StructuredAbility_AtomRegistryManifest.cs（+atom.damage_stun 描述符；摘除 trigger0_tactic_damage_next 登记，源码留作回退）
// 口径：只经 public API / ForTest；真池 CardDatabase.Load + live truth；夹具全在内存；不改 truth/台账/Resources/旧断言；不跑 Unity/游戏/Player；不写盘。
// 覆盖：登记身份（帧 20→19、旧帧不在注册表、新模块 3/2 资格）；全池 1142 卡认领 76 不变，仅 GSC59→trigger0_tactic|Damage、GOF30→trigger0_tactic|Damage+Stun，其余 74 映射逐字一致，六个 ca10/ca130 边界卡仍 DECLINE；
//       GSC59：自然 PlayCard 付 10 能 · 敌方手牌 0/1/2/4 → 敌督军+单位各受 0/1/2/4 · RNGΔ0 · 公式/ Hurt 日志 · kernel.v23 令牌 atomv23:GSC59#1；
//       GOF30：两行 Fixed Damage + Dormant Stun 同一令牌 atomv23:GOF30#1 · runs1 steps2 hits2 · 目标 1 伤 + 眩晕 trait100 单层、休眠 +1甲/+3血 不施加 · 重施加/致死/空目标/突触让路/unstunnable/自然 PlayCard；
//       Damage 三取值策略与封闭负例、Stun 封闭负例、整卡合成负例（缺 Stun 原子 / 缺 Damage 原子 ⇒ 不认领不半执行零计数零状态）；Range 原子级每存活目标独立 ctx RNG 读数；旧 TL43 窄形回归。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B578_AtomDamageStun_Assert
{
    const string Tag = "[B578DMGSTUN]";
    const string KindDamage = "Damage";
    const string KindStun = "Stun";
    const int SeedBase = 578000;

    // 基线（主仓 HEAD cec8da9e，evidence/claims_only_before.tsv）：除 GSC59/GOF30 外的 74 条认领逐卡逐字（id=>frame|kinds）。P-DMG 单线时这 74 条必须原样。
    // 会话517 Wave2 ADAPT-W2 适配（三试点合并实测）：P-DRAW 同时合入后，74 条中 4 张 Draw 卡 ASH53/SOR58/c4ff2790…/dcbd2852… 由 trigger0_tactic_draw_next|LineA.DrawExpanded 换主为 trigger0_tactic|Draw（4 行已按合并世界实测更新）；
    // 其余 70 条逐字不变（含旧窄形 TL43/ASH50/ASH39/AM47 等）。本表只钉非 GSC59/GOF30 的 74 条；GSC59/GOF30 由上面两条单独钉。
    static readonly string[] BaselineOther74 = {
        "24fcaf45556573549b922c06cad3aa2c=>trigger0_tactic|LineA.Destroy+LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead=>linea_reanimate_tactic|LineA.Reanimate",
        "3e99603a7b7b2c54c8f1ad40250ee2ae=>trigger0_tactic_costchange_bulk|LineA.DrawExpanded+TacticCostChange.PrevFilteredCost",
        "453b0e8f88e094a17866a6979f389ef5=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "461354d98aa5e3142afa4eb4922e5456=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddStats+BuffOthers3.AddStats",
        "468db99b4b10d0745bab346df37d3fb2=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "508002f5d7ee54f4686aefa2e6adce41=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddStats+BuffOthers3.AddTrait",
        "55b8e3d2040f86d4190ffb1a91abb5ed=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddTrait+BuffOthers3.AddStats",
        "708c0306e73fd494eb0f718ddaeea48a=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37=>trigger0_tactic_buffothers_bulk|LineA.FixedDamage+BuffOthers2.AddStats",
        "7c45a641ec845994097d185af58715f6=>trigger0_tactic_costchange_bulk|LineA.Recall+TacticCostChange.BuffEffectCost",
        "8425b809e9e64e24f9035f709f5aaee4=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddStats+BuffOthers3.AddTrait+BuffOthers3.AddStats",
        "9c3562ffa183ede41b1626d9c9dc1e2f=>linea_summon_variant_tactic|LineA.SummonFixed",
        "9e0eecf8cb9a8df49bf18cc5d9051109=>trigger0_tactic_buffothers_bulk|BuffOthers2.AddStats+BuffOthers2.AddStats",
        "9f4e1b7ea9f00da458c6a859a4e958c8=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddStats+BuffOthers3.AddTrait",
        "9f75a6fe11922eb409ffbad4ecdeb405=>trigger0_tactic_buffothers_bulk|BuffOthers2.AddStats+BuffOthers2.AddTrait",
        "AM39=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "AM47=>trigger0_tactic_utility_bulk|TacticUtility.ResetDuty+LineA.DrawExpanded",
        "ASH36=>trigger0_tactic_costchange_bulk|LineA.Recall+TacticCostChange.BuffEffectCost",
        "ASH39=>trigger0_tactic|AddTrait+LineA.Stun",
        "ASH49=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "ASH50=>trigger0_tactic|Heal+AddTrait",
        "ASH53=>trigger0_tactic|Draw",
        "BL44=>trigger0_tactic|AddTrait+AddTrait",
        "BL52=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "DA41=>trigger0_tactic|Heal+LineA.BuffMana",
        "DA58=>trigger0_tactic|LineA.Destroy+LineA.BuffMana+LineA.BuffMana",
        "DA59=>trigger0_tactic|LineA.BuffMana+LineA.BuffMana",
        "EC37=>trigger0_tactic|LineA.FixedDamage+LineA.Draw",
        "EC40=>trigger0_tactic_followup410|LineA.FixedDamage+EventCtx.FollowUpSchedule",
        "GOF32=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "GOF35=>trigger0_tactic_buffothers_bulk|BuffOthers2.AddTrait+BuffOthers2.AddStats",
        "GOF36=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddTrait+BuffOthers3.AddTrait",
        "GOF44=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "GOF53=>trigger0_tactic_utility_bulk|TacticUtility.HandBuffCost",
        "GOF99=>trigger0_tactic_atom_mix|TacticDamageBulk.Damage+LineA.RemoveTrait",
        "GSC40=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "SAU41=>linea_reanimate_tactic|LineA.Reanimate",
        "SAU43=>trigger0_tactic|AddTrait+LineA.RemoveTrait+LineA.RemoveTrait",
        "SAU46=>trigger0_tactic|LineA.SummonFixed+LineA.SummonFixed+LineA.VfxOnly",
        "SAU49=>linea_reanimate_tactic|LineA.Reanimate",
        "SAU56=>trigger0_tactic_atom_mix|LineA.Destroy+TacticDamageBulk.Damage",
        "SAU58=>trigger0_tactic_costchange_bulk|TacticCostChange.BuffEffectCost+LineA.DrawExpanded",
        "SOR46=>trigger0_tactic|AddTrait+AddTrait",
        "SOR52=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "SOR58=>trigger0_tactic|Draw",
        "SOR60=>trigger0_tactic|AddStats+AddStats+LineA.BuffMana",
        "SOR61=>trigger0_tactic_utility_bulk|TacticUtility.HandBuffCost",
        "SOR75=>trigger0_tactic|AddTrait+Heal",
        "TAU45=>trigger0_tactic|LineA.Stun+AddTrait",
        "TL43=>trigger0_tactic|Heal+AddStats",
        "TL45=>trigger0_tactic|AddTrait+AddStats",
        "TL46=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "UM34=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "UM37=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "UM39=>trigger0_tactic_followup410|EventCtx.FollowUpSchedule",
        "UM42=>trigger0_tactic|AddTrait+AddStats",
        "UM54=>trigger0_tactic|AddStats+AddTrait",
        "UM62=>trigger0_tactic_costchange_bulk|TacticCostChange.BuffEffectCost+LineA.DrawExpanded",
        "a84a5b49f0ca9144585058db6987c2a0=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "b14d1db2b0730d649b3bec35af100363=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddTrait",
        "b3dce3f10cc118541910156ec8da1d9b=>trigger0_tactic_costchange_bulk|LineA.DrawExpanded+TacticCostChange.BuffEffectCost",
        "c4ff279078605aa42942c8dd16b77147=>trigger0_tactic|Draw",
        "cbc9d98e39cc7fb4fa6f94c7e69bda18=>trigger0_tactic_costchange_bulk|LineA.CreateFixed+TacticCostChange.HandBuffCost",
        "cc11838649ff68a40b7d5d2b9fccd2bc=>trigger0_tactic_buffothers_bulk|BuffOthers2.AddStats+TacticUtility.ResetDuty",
        "d3e99cb18b8cbba4081486f57f510f75=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "dcbd28525888ce54aaa93a47ba4de1e6=>trigger0_tactic|Draw",
        "e3b5735d801fcbd49aa8d3975a5b0c31=>trigger0_tactic_buffothers_bulk|LineA.FixedDamage+BuffOthers2.AddTrait",
        "e3d67d86f73f7564eb0bf886ec848af6=>trigger0_tactic_buffothers_bulk|LineA.FixedDamage+BuffOthers2.AddStats",
        "e59ac9e46f4ea804784e954c3b820e77=>linea_summon_variant_tactic|LineA.SummonFixed+LineA.SummonFixed",
        "e874c2bd84895e64694daa44bd5fd5c2=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddStats",
        "ef596edae1828bd46bfc4348535a3acc=>trigger0_tactic_buffothers3_bulk|BuffOthers3.AddTrait+BuffOthers3.AddStats",
        "f45dd53721b645b4ab45d334edb986af=>trigger0_tactic_damage_bulk|TacticDamageBulk.Damage",
        "f8260229254a09746af6d9ff7a9b0b54=>trigger0_tactic_buffothers_bulk|BuffOthers2.AddStats+BuffOthers2.AddStats+LineA.CreateFixed",
    };

    static void CleanupAll()
    {
        try { RuleCore.ResetStructuredAtomRowComposerForTest(); } catch { }
    }

    // ── 夹具（与 B569/B575 同口径：真池 + 合成白板单位；不跑 Unity）────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B578_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int ranged = 1)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B578_HERO0") }, new List<CardDef> { Hero("B578_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 20; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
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
    static bool SrcHas(UnitState u, string needle)
    {
        if (u == null || u.TempBuffs == null || needle == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && b.Src != null && b.Src.IndexOf(needle, StringComparison.Ordinal) >= 0) return true; }
        return false;
    }
    static string SnapText(RuleCore.AtomExecChannelSnapshotForTest s)
    {
        return "runs=" + s.Runs + " steps=" + s.Steps + " hits=" + s.Hits + " declined=" + s.Declined + " drift=" + s.Drift + " seq=" + s.CastSeq + " atoms=[" + s.AtomsText + "]";
    }
    static string OldDamageNextCounters()
    {
        return "dn[runs=" + RuleCore.StructuredTacticDamageNextRunsForTest + " steps=" + RuleCore.StructuredTacticDamageNextStepsForTest + " hits=" + RuleCore.StructuredTacticDamageNextHitsForTest + " declined=" + RuleCore.StructuredTacticDamageNextDeclinedForTest + " drift=" + RuleCore.StructuredTacticDamageNextDriftRejectsForTest
            + " handRows=" + RuleCore.StructuredTacticDamageNextHandScaledRowsForTest + " stunRows=" + RuleCore.StructuredTacticDamageNextStunRowsForTest + " hurtCalls=" + RuleCore.StructuredTacticDamageNextHurtCallsForTest + " stunCalls=" + RuleCore.StructuredTacticDamageNextStunCallsForTest + "]";
    }
    static bool OldDamageNextZero()
    {
        return RuleCore.StructuredTacticDamageNextRunsForTest == 0 && RuleCore.StructuredTacticDamageNextStepsForTest == 0 && RuleCore.StructuredTacticDamageNextHitsForTest == 0 && RuleCore.StructuredTacticDamageNextDeclinedForTest == 0 && RuleCore.StructuredTacticDamageNextDriftRejectsForTest == 0
            && RuleCore.StructuredTacticDamageNextHandScaledRowsForTest == 0 && RuleCore.StructuredTacticDamageNextStunRowsForTest == 0 && RuleCore.StructuredTacticDamageNextHurtCallsForTest == 0 && RuleCore.StructuredTacticDamageNextStunCallsForTest == 0;
    }
    static bool OldDamageBulkZero()
    {
        return RuleCore.StructuredTacticDamageBulkRunsForTest == 0 && RuleCore.StructuredTacticDamageBulkStepsForTest == 0 && RuleCore.StructuredTacticDamageBulkHitsForTest == 0 && RuleCore.StructuredTacticDamageBulkDeclinedForTest == 0 && RuleCore.StructuredTacticDamageBulkDriftRejectsForTest == 0 && RuleCore.StructuredTacticDamageBulkRollsForTest == 0;
    }
    static string OldBulkCounters()
    {
        return "d2[runs=" + RuleCore.StructuredTacticDamageBulkRunsForTest + " steps=" + RuleCore.StructuredTacticDamageBulkStepsForTest + " hits=" + RuleCore.StructuredTacticDamageBulkHitsForTest + " declined=" + RuleCore.StructuredTacticDamageBulkDeclinedForTest + " drift=" + RuleCore.StructuredTacticDamageBulkDriftRejectsForTest + " rolls=" + RuleCore.StructuredTacticDamageBulkRollsForTest + "]";
    }

    // ── 合成 truth DTO（只进内存；不进 truth.json）──────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10EnemyAllClean() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }; }
    static CardAbilitiesTruth.CriteriaDto HandCount() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, enemyUnits = 1, includeMinions = 1, includeSpells = 1 }; }
    static CardAbilitiesTruth.DamageDto Dmg(int min, int max, int type, int vo) { return new CardAbilitiesTruth.DamageDto { minDamage = min, maxDamage = max, damageType = type, valueOptions = vo }; }
    static CardAbilitiesTruth.BuffDto DormantStatsBuff() { return new CardAbilitiesTruth.BuffDto { buffType = 1, armourChange = 1, healthChange = 3, healthValueOptions = 17 }; }
    static CardAbilitiesTruth.BuffDto DormantStunBuff() { return new CardAbilitiesTruth.BuffDto { untilPlayerTurnStart = 1, buffType = 3, trait = 100, healthValueOptions = 17 }; }
    static CardAbilitiesTruth.LogicDto FixedRow(int n, int fm = 0) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(n, n, 0, 0), furtherMultiplier = fm }; }
    static CardAbilitiesTruth.LogicDto RangeRow(int min, int max, int fm = 0) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(min, max, 5, 90), furtherMultiplier = fm }; }
    static CardAbilitiesTruth.LogicDto Vo80(int min, int max) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta10EnemyAllClean(), multiplier = HandCount(), damage = Dmg(min, max, 0, 80) }; }
    static CardAbilitiesTruth.LogicDto RowDmgLike(int n, int fm = 1) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(n, n, 0, 0), furtherMultiplier = fm, buff = DormantStatsBuff() }; }
    static CardAbilitiesTruth.LogicDto RowStunDormant(int fm = 1, bool dmg = true, bool stunBuff = true)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30(), furtherMultiplier = fm, damage = dmg ? Dmg(1, 1, 0, 0) : Dmg(0, 0, 0, 0), buff = stunBuff ? DormantStunBuff() : null };
    }
    static CardAbilitiesTruth.AbilityDto Ab(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.AbilityDto[] abs) { return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = abs }; }
    static CardDef Placeholder(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }

    static void PosLogic(OwnerAssertReporter R, string name, CardAbilitiesTruth.LogicDto lg, string expected)
    {
        string why; string got = RuleCore.AtomDamageStunDecodeLogicForTest(lg, out why);
        R.Ok(got == expected && why == null, name, "got=" + (got ?? "<null>") + " why=" + (why ?? "<null>"));
    }
    static void NegLogic(OwnerAssertReporter R, string name, CardAbilitiesTruth.LogicDto lg, string needle)
    {
        string why; string got = RuleCore.AtomDamageStunDecodeLogicForTest(lg, out why);
        R.Ok(got == null && why != null && why.IndexOf(needle ?? "", StringComparison.Ordinal) >= 0, name, "got=" + (got ?? "<null>") + " why=" + (why ?? "<null>"));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  A · REGISTRY：唯一正文帧 + 新全局模块；旧 damage_next 帧不在注册表（源码保留）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionRegistry(OwnerAssertReporter R)
    {
        CleanupAll();
        string info = RuleCore.AtomUnifiedBodyRegisteredFrameInfoForTest();
        R.Ok(info == "trigger0_tactic|AtomThisCardPlayedFrame|0|unified", "reg.trigger0tacticIsUnifiedThisCardPlayedFrameOrder0", info);
        var frames = RuleCore.AtomRegistryRegisteredFramesForTest(); var orders = RuleCore.AtomRegistryRegisteredFrameOrdersForTest();
        int idxTactic = Array.IndexOf(frames, "trigger0_tactic"); int idxOld = Array.IndexOf(frames, "trigger0_tactic_damage_next");
        // 合并实测：帧表 20→17（retiredDamageNext + P-DRAW retiredDrawNext + P-SELF retiredSelfBuff 三个退役帧位均不在注册表）；其余 17 帧原序。
        R.Ok(frames.Length == 17 && orders.Length == 17 && idxOld < 0 && Array.IndexOf(frames, "trigger0_tactic_draw_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_selfbuff") < 0, "reg.frameTable20to17.retiredDamageNextDrawNextSelfbuffNotRegistered", "n=" + frames.Length + " idxOld=" + idxOld + " frames=" + string.Join(">", frames));
        // 合并实测：三试点退役帧 damage_next/draw_next/selfbuff 均不在册；其余存活帧仍在（原专门帧 utility/atom_mix/damage_bulk/active_duty/followup 等），统一帧 trigger0_tactic 下标1、Order0，其余 Order 逐项保持（orders 见下）。
        bool ordersExact = orders.Length == 17 && orders[0] == -20 && orders[1] == 0 && orders[2] == 5 && orders[3] == 5 && orders[4] == 6 && orders[5] == 40 && orders[6] == 44 && orders[14] == 120 && orders[15] == 130 && orders[16] == 130;
        R.Ok(idxTactic == 1 && ordersExact && Array.IndexOf(frames, "trigger0_tactic_damage_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_atom_mix") >= 0 && Array.IndexOf(frames, "trigger0_tactic_utility_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_followup410") >= 0 && Array.IndexOf(frames, "trigger0_tactic_damage_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_draw_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_selfbuff") < 0 && Array.IndexOf(frames, "trigger400_active_duty_fixed_stun") >= 0,
            "reg.onlyThreeTrialFramesRetired.peerSurvivingFramesOrderKept", "idxTactic=" + idxTactic + " orders=" + string.Join(",", orders));
        // 旧帧源码留作回退：其自有 ForTest 直调仍在；观察入口帧顺序串不含旧帧
        string order = RuleCore.TacticDamageNextRegisteredForTest();
        // 合并实测：生产活序（旧帧源码 ForTest 报告的入口帧表）不再含 damage_next/draw_next/selfbuff；存活序列精确等于下列合并后字符串（utility@100 → atom_mix@120 → followup410@130 尾部原样）。
        const string mergedLiveOrder = "trigger0_tactic_costchange_bulk@-20>trigger0_tactic@0>trigger0_tactic_damage_bulk@5>trigger0_tactic_buffothers_bulk@5>trigger0_tactic_buffothers3_bulk@6>linea_reanimate_tactic@40>linea_summon_variant_tactic@44>trigger0_tactic_utility_bulk@100>trigger0_tactic_atom_mix@120>trigger0_tactic_followup410@130";
        R.Ok(order == mergedLiveOrder && order.IndexOf("trigger0_tactic_damage_next", StringComparison.Ordinal) < 0 && order.IndexOf("trigger0_tactic_draw_next", StringComparison.Ordinal) < 0 && order.IndexOf("trigger0_tactic_selfbuff", StringComparison.Ordinal) < 0,
            "reg.retiredFramesRemovedFromLiveOrder.survivingOrderAtomMixFollowupUntouched", order);

        var kinds = RuleCore.AtomRegistryRegisteredKindsForTest();
        // 合并实测：全局 handler 28 = 原26 − SelfBuff双(2) + 三试点追加块 [24]Draw [25]Damage [26]Stun [27]CardEffect；P-DMG 的 Damage/Stun 仍存在但不再紧挨表尾（后接 P-SELF 的 CardEffect），旧分族原子仍不在全局表。
        R.Ok(kinds.Length == 28 && kinds[24] == "Draw" && kinds[25] == KindDamage && kinds[26] == KindStun && kinds[27] == "CardEffect" && Array.IndexOf(kinds, "TacticDamageNext.HandScaledDamage") < 0 && Array.IndexOf(kinds, "TacticDamageNext.StunDormant") < 0 && Array.IndexOf(kinds, "TacticDamageBulk.Damage") < 0,
            "reg.globalHandlersMerged28.atomBlockDraw24Damage25Stun26CardEffect27.oldFamilyAtomsStillNotGlobal", "n=" + kinds.Length + " [24]=" + (kinds.Length > 24 ? kinds[24] : "?") + " [25]=" + (kinds.Length > 25 ? kinds[25] : "?") + " [26]=" + (kinds.Length > 26 ? kinds[26] : "?") + " [27]=" + (kinds.Length > 27 ? kinds[27] : "?"));

        var m = RuleCore.AtomRegistryManifestForTest();
        int idxNew = -1, idxRetired = -1;
        for (int i = 0; i < m.Length; i++) { if (m[i].Id == "atom.damage_stun") idxNew = i; if (m[i].Id == "frame.tactic_damage_next") idxRetired = i; }
        // 合并实测：manifest 仍 16 条 = 13 旧存活 + [13]atom.draw + [14]atom.damage_stun + [15]atom.card_effect；旧 damage_next 描述符不在。
        R.Ok(m.Length == 16 && idxNew == 14 && idxRetired < 0 && m[13].Id == "atom.draw" && m[15].Id == "atom.card_effect", "reg.manifest16entries.retiredSlotGone.newModuleAtIndex14.betweenAtomDrawAndAtomCardEffect", "n=" + m.Length + " idxNew=" + idxNew + " idxRetired=" + idxRetired + " m13=" + m[13].Id + " m15=" + m[15].Id);
        bool shapeOk = false, capsOk = false;
        if (idxNew >= 0)
        {
            var d = m[idxNew];
            shapeOk = d.Order == 17 && d.UnifiedBodyAtoms && !d.UnifiedBodyCore && d.Timing == "C01" && d.LegacyTokenPrefix == null;
            capsOk = d.Capabilities != null && d.Capabilities.Length == 2 && d.Capabilities[0] == "atom.Damage" && d.Capabilities[1] == "atom.Stun";
        }
        R.Ok(shapeOk, "reg.module.atom.damage_stun.8argDefaultUnifiedAtomsTrueCoreFalse.Order17.TimingC01.noLegacyTokenPrefix", idxNew >= 0 ? ("order=" + m[idxNew].Order + " elig=" + m[idxNew].UnifiedBodyAtoms + " core=" + m[idxNew].UnifiedBodyCore + " timing=" + m[idxNew].Timing) : "missing");
        R.Ok(capsOk, "reg.module.capabilities.atom.Damage+atom.Stun", idxNew >= 0 ? string.Join("+", m[idxNew].Capabilities) : "missing");
        int elig = 0, core = 0, legacyFlagged = 0, legacyDirty = 0;
        for (int i = 0; i < m.Length; i++)
        {
            var d = m[i];
            if (d.UnifiedBodyAtoms) elig++;
            if (d.UnifiedBodyCore) core++;
            // 会话517 Wave2：三试点新原子模块（atom.draw / atom.damage_stun / atom.card_effect）按设计 UnifiedBodyAtoms=true/Core=false，单独归类；其余旧模块必须全 false。
            bool legacy = d.Id != "builtin.targets" && d.Id != "builtin.atoms" && d.Id != "atom.draw" && d.Id != "atom.damage_stun" && d.Id != "atom.card_effect";
            if (legacy) { if (d.UnifiedBodyAtoms || d.UnifiedBodyCore) legacyDirty++; else legacyFlagged++; }
        }
        // 合并实测：eligible=5（两核心 + Draw/Damage+Stun/CardEffect 三新原子）、core 仍 2、其余 11 个旧模块显式 false、dirty=0。
        R.Ok(elig == 5 && core == 2 && legacyFlagged == 11 && legacyDirty == 0, "reg.capability.eligibleBuiltin2+ThreeTrialAtoms5.coreStill2.11legacyExplicitlyFalse", "elig=" + elig + " core=" + core + " legacyFlagged=" + legacyFlagged + " dirty=" + legacyDirty);
        R.Ok(Array.IndexOf(kinds, "Heal") == 0 && Array.IndexOf(kinds, "AddStats") == 1 && Array.IndexOf(kinds, "AddTrait") == 2, "reg.builtinCoreHandlersUnchanged", kinds.Length >= 3 ? kinds[0] + "/" + kinds[1] + "/" + kinds[2] : "?");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  B · POOL：全池 1142 卡认领 76 不变；仅两卡换主；其余 74 映射逐字一致；边界卡仍 DECLINE
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        CleanupAll();
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        int claims = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            claims++; map[c.Id] = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(c);
        }
        R.Ok(pool.Count == 1142 && claims == 76 && map.Count == 76, "pool.claimsStill76of1142", "claims=" + claims + " map=" + map.Count + " pool=" + pool.Count);
        string g59 = ""; map.TryGetValue("GSC59", out g59);
        R.Ok(g59 == "trigger0_tactic|" + KindDamage, "pool.GSC59.ownerUnifiedFrameViaDamageAtom", "GSC59=" + g59);
        string g30 = ""; map.TryGetValue("GOF30", out g30);
        R.Ok(g30 == "trigger0_tactic|" + KindDamage + "+" + KindStun, "pool.GOF30.ownerUnifiedFrameViaDamageThenStun.twoRowsTwoAtoms", "GOF30=" + g30);

        var exp = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var s in BaselineOther74) { int k = s.IndexOf("=>", StringComparison.Ordinal); exp[s.Substring(0, k)] = s.Substring(k + 2); }
        int ok = 0, bad = 0; string firstBad = "";
        foreach (var kv in exp)
        {
            string got; if (!map.TryGetValue(kv.Key, out got)) got = "<missing>";
            if (got == kv.Value) ok++; else { bad++; if (firstBad.Length == 0) firstBad = kv.Key + " exp=" + kv.Value + " got=" + got; }
        }
        int extras = 0; var extraIds = new StringBuilder();
        foreach (var kv in map) if (kv.Key != "GSC59" && kv.Key != "GOF30" && !exp.ContainsKey(kv.Key)) { extras++; extraIds.Append(kv.Key).Append("=>").Append(kv.Value).Append("; "); }
        R.Ok(exp.Count == 74 && ok == 74 && bad == 0 && extras == 0, "pool.other74claimsExactOwnerAndKindsMergedWorld.onlySixTrialCardsSwitchedVsPreWave2Blocked", "exp=74 ok=" + ok + " bad=" + bad + " extras=" + extras + " " + firstBad + extraIds);
        int unifiedNew = 0; foreach (var kv in map) { if (kv.Key == "GSC59" || kv.Key == "GOF30") continue; int bar = kv.Value != null ? kv.Value.IndexOf('|') : -1; if (bar <= 0 || kv.Value.Substring(0, bar) != "trigger0_tactic") continue; var ks = kv.Value.Substring(bar + 1).Split('+'); if (Array.IndexOf(ks, KindDamage) >= 0 || Array.IndexOf(ks, KindStun) >= 0) unifiedNew++; }
        R.Ok(unifiedNew == 0, "pool.noOtherCardOwnedByDamageOrStunAtoms", "unexpected=" + unifiedNew);

        string[][] boundary = {
            new[] { "ASH45", "logic[1]", "ca130 无休眠 stun 序列化残块" }, new[] { "AM42", "logic[1]", "ca130 无休眠 stun 序列化残块" }, new[] { "BL73", "logic[1]", "ca130 无休眠 stun 序列化残块" },
            new[] { "ASH73", "logic[0]", "damageType=3" }, new[] { "EC42", "logic[1]", "chosenAbility=320" }, new[] { "EC41", "logic[1]", "chosenAbility=30" },
        };
        foreach (var b in boundary)
        {
            var c = Get(pool, b[0]); var pl = RuleCore.AtomDamageStunPlanForTest(c);
            bool stillClaimed = c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            R.Ok(c != null && !stillClaimed && !pl.Ok && pl.Text != null && pl.Text.StartsWith("DECLINE:", StringComparison.Ordinal) && pl.Text.IndexOf(b[1], StringComparison.Ordinal) >= 0 && pl.Text.IndexOf(b[2], StringComparison.Ordinal) >= 0,
                "pool.boundary." + b[0] + ".stillUnclaimed.declinedByClosedGate", "claimed=" + stillClaimed + " " + (pl.Text ?? "null").Substring(0, Math.Min(260, (pl.Text ?? "null").Length)));
        }
        // 普通中性 ca130 仍归旧 LineA.Stun（TAU45 旧认领）；非 tactic 英雄/单位（AM66/AM5）仍不归正文帧
        string tau45 = ""; map.TryGetValue("TAU45", out tau45);
        R.Ok(tau45 == "trigger0_tactic|LineA.Stun+AddTrait", "pool.TAU45.plainStunStillOwnedByOldLineA.Stun", "TAU45=" + tau45);
        var am66 = RuleCore.AtomDamageStunPlanForTest(Get(pool, "AM66")); var um36 = RuleCore.AtomDamageStunPlanForTest(Get(pool, "UM36"));
        R.Ok(!am66.Ok && am66.Text.StartsWith("DECLINE:", StringComparison.Ordinal) && am66.Text.IndexOf("hero", StringComparison.Ordinal) >= 0 && !um36.Ok, "pool.AM66heroStillNotOrdinaryBody.UM36stillYieldToLegacyDrawDeck", "AM66=" + am66.Text + " | UM36=" + (um36.Text ?? "").Substring(0, Math.Min(80, (um36.Text ?? "").Length)));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  C · GSC59 Day of Ascension（单行 HandScaled vo80 Damage）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionGsc59(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gsc59 = Get(pool, "GSC59");
        if (gsc59 == null) { R.Ok(false, "gsc59.setup", "missing"); return; }
        // NAT · 自然 PlayCard：真手牌 → 生产链 → 唯一正文帧通用路径；付 10 能；敌方手牌 2 → 敌方督军+2 单位各 2 伤
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0];
            var e1 = Place(ctx, 1, 1, Troop("B578_N_E1", 2, 6)); var e2 = Place(ctx, 1, 2, Troop("B578_N_E2", 2, 6)); var own = Place(ctx, 0, 1, Troop("B578_N_OWN", 2, 6));
            DealHand(ctx, 1, pool, "GOF1", "ASH49"); DealHand(ctx, 0, pool, "GOF30");
            var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health;
            p0.Hand.Add(ctx.NewInstance(gsc59)); int idx = p0.Hand.Count - 1; int e0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 0, out placed, null); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool state = code == RuleCodes.OK && e0 == 20 && p0.Energy == 10 && e1.IsAlive && e1.Health == 4 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e2.IsAlive && e2.Health == 4 && own.IsAlive && own.Health == 6 && h1.Health == h1hp - 2 && p0.Hand.Count == 1 && ctx.Players[1].Hand.Count == 2;
            R.Ok(state && ctx.RandomNumbersIndex - ri0 == 0, "pos.GSC59.natural.PlayCard.code0.paid10.enemyHand2.warlord+2unitsTake2.friendlyUntouched.rng0", "code=" + code + " energy=" + e0 + "→" + p0.Energy + " placed=" + placed + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(own) + " | " + Stat(h1));
            R.Ok(snap.Runs == 1 && snap.Steps == 1 && snap.Hits == 3 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=3 declined=0 drift=0)",
                "pos.GSC59.natural.kernelLedgerRuns1Steps1Hits3.singleDamageAtom.tokenSeq1", SnapText(snap));
            R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 1 && RuleCore.StructuredAtomRowComposerHitsForTest == 3 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "pos.GSC59.natural.kernelForTestProjectionMirrorsLedger", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest);
            int iF = LogIdx(ctx, ev0, "[RowComposer]·GSC59·step0：ca10 vo80 HandScaledDamage 公式 min + max × 目标数 = 0 + 1 × 2 = 2"), iH = LogIdx(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)");
            bool logs = iF >= 0 && iH > iF && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 3 && CountLog(ctx, ev0, "ca10 vo80 HandScaledDamage 汇总（cast atomv23:GSC59#1 · shape=ta10_allfiltered_clean · 目标 3 · 命中 3 · 已死跳过 0 · 掷骰 0）") == 1 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成 1 步") == 1 && CountLog(ctx, ev0, "[TacticDamageNext]") == 0;
            R.Ok(logs, "pos.GSC59.natural.logs.formulaBeforeThreeHurts.summaryUnifiedFrame1Step.tokenAtomv23GSC59#1.noLegacyFrameLogs", "iF=" + iF + " iH=" + iH + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") + " summary=" + CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成 1 步") + " oldLogs=" + CountLog(ctx, ev0, "[TacticDamageNext]"));
            R.Ok(OldDamageNextZero() && OldDamageBulkZero(), "pos.GSC59.natural.retiredDamageNextAndDamageBulkChannelsZero.noDoubleRun", OldDamageNextCounters() + " " + OldBulkCounters());
        }
        // DYN · 敌方手牌数 0/1/2/4：敌督军(默认血) + 敌单位(9血) 各受恰为张数的伤害；己方单位/己方手牌/敌方牌库不计；0 张仍走 Hurt 但 HP 不变；RNGΔ0
        foreach (int n in new int[] { 0, 1, 2, 4 })
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 20 + n);
            var e1 = Place(ctx, 1, 1, Troop("B578_G2_E1", 2, 9)); var own = Place(ctx, 0, 2, Troop("B578_G2_OWN", 2, 9));
            var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health;
            string[] cards = { "GOF1", "AM39", "UM34", "ASH49" };
            for (int i = 0; i < n; i++) DealHand(ctx, 1, pool, cards[i]);
            DealHand(ctx, 0, pool, "GOF1", "AM39", "UM34");
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gsc59, null, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool state = ok && fired == 2 && e1.IsAlive && e1.Health == 9 - n && e1.MaxHealth == 9 && e1.Armor == 0 && Tmp(e1) == 0 && own.IsAlive && own.Health == 9 && h1.Health == h1hp - n && ctx.Players[1].Hand.Count == n && ctx.Players[0].Hand.Count == 3 && ctx.Players[1].Deck.Count == 20 && ctx.RandomNumbersIndex - ri0 == 0;
            R.Ok(state, "pos.GSC59.dynamic.enemyHand" + n + ".enemyWarlordAndUnitTake" + n + ".ownUnitOwnHandDeckIgnored.rng0", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(own) + " | " + Stat(h1) + " enemyHand=" + ctx.Players[1].Hand.Count + " ownHand=" + ctx.Players[0].Hand.Count);
            R.Ok(snap.Runs == 1 && snap.Steps == 1 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=2 declined=0 drift=0)", "pos.GSC59.dynamic.enemyHand" + n + ".ledgerRuns1Steps1Hits2.damageOnly", SnapText(snap));
            string formula = "ca10 vo80 HandScaledDamage 公式 min + max × 目标数 = 0 + 1 × " + n + " = " + n + "（敌方手牌计数经既有 CountEval.CountTargets · ta50 enemy hand · Normal 确定值不掷骰 · cast atomv23:GSC59#1）";
            R.Ok(CountLog(ctx, ev0, formula) == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 2 && CountLog(ctx, ev0, "「B578_G2_E1」 ca10 vo80 动态伤害 " + n + " 点 Normal") == 1 && CountLog(ctx, ev0, "「" + "B578_HERO1" + "」 ca10 vo80 动态伤害 " + n + " 点 Normal") == 1 && OldDamageNextZero(), "pos.GSC59.dynamic.enemyHand" + n + ".logFormulaHurtCount2.oldChannelsZero", "formula=" + CountLog(ctx, ev0, formula) + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") + " old=" + OldDamageNextCounters());
        }
        // MIX · 直驱：敌方手牌 3 → 敌军全体(督军+3单位+残骸)各 3；2血单位阵亡；残骸仍是残骸；己方/敌方牌库不计
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 30);
            var e1 = Place(ctx, 1, 1, Troop("B578_MIX_E1", 2, 5)); var e2 = Place(ctx, 1, 2, Troop("B578_MIX_E2", 2, 2)); var e3 = Place(ctx, 1, 3, Troop("B578_MIX_E3", 2, 5)); var rem = Place(ctx, 1, 5, Troop("B578_MIX_REM", 1, 4)); rem.IsRemnant = true;
            var f1 = Place(ctx, 0, 1, Troop("B578_MIX_F1", 2, 5)); var f2 = Place(ctx, 0, 2, Troop("B578_MIX_F2", 1, 6));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health;
            DealHand(ctx, 1, pool, "GOF1", "AM39", "UM34"); DealHand(ctx, 0, pool, "ASH49", "GOF30");
            int ri0 = ctx.RandomNumbersIndex; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gsc59, null, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool state = ok && fired == 5 && e1.IsAlive && e1.Health == 2 && e1.MaxHealth == 5 && e1.Armor == 0 && Tmp(e1) == 0 && !e2.IsAlive && e2.Health <= 0 && e3.IsAlive && e3.Health == 2 && e3.MaxHealth == 5 && rem.IsRemnant && rem.IsAlive && rem.Health == 1 && rem.MaxHealth == 4 && f1.IsAlive && f1.Health == 5 && f2.IsAlive && f2.Health == 6 && h1.Health == h1hp - 3 && h0.Health == h0hp && ctx.Players[0].Hand.Count == 2 && ctx.Players[1].Hand.Count == 3 && ctx.Players[1].Deck.Count == 20 && ctx.RandomNumbersIndex - ri0 == 0;
            R.Ok(state && snap.Runs == 1 && snap.Steps == 1 && snap.Hits == 5 && snap.AtomsText == "Damage(runs=1 steps=1 hits=5 declined=0 drift=0)", "pos.GSC59.mixed.enemyHand3.allEnemies(warlord+3units+remnant)take3.2hpDies.remnantKept.friendlyDeckIgnored.ledgerHits5", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(e3) + " | " + Stat(rem) + " | " + Stat(f1) + " | " + Stat(f2) + " | " + SnapText(snap));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  D · GOF30 Attack Squig（两行同一令牌：row0 Fixed Damage → row1 Dormant Stun）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionGof30(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gof30 = Get(pool, "GOF30");
        if (gof30 == null) { R.Ok(false, "gof30.setup", "missing"); return; }
        // F1 · 直驱：点定敌方随从 → 1 伤 + 眩晕 trait100 单层；休眠 +1甲/+3血 不施加；其它单位/督军不动；同令牌两步
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 101);
            var e1 = Place(ctx, 1, 1, Troop("B578_F1_E1", 3, 6)); var e2 = Place(ctx, 1, 2, Troop("B578_F1_E2", 2, 4)); var f1 = Place(ctx, 0, 1, Troop("B578_F1_F1", 2, 6));
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp = h0.Health, h1hp = h1.Health, e2hp = e2.Health, f1hp = f1.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool state = ok && fired == 2 && e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Attack == 3 && e1.RangedAttack == 1
                && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1
                && e2.IsAlive && e2.Health == e2hp && !e2.Has(KeywordTable.Stun) && Tmp(e2) == 0 && f1.IsAlive && f1.Health == f1hp && !f1.Has(KeywordTable.Stun) && h0.Health == h0hp && h1.Health == h1hp && !h0.Has(KeywordTable.Stun) && !h1.Has(KeywordTable.Stun);
            R.Ok(state && ctx.RandomNumbersIndex - ri0 == 0, "pos.GOF30.direct.fired2.targetTakes1dmg.hp5/6.arm0.maxHp6.atk3.rng1.stunTrait100.kw1.tmp0.dormantBuffNotApplied.othersUntouched.rng0", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(f1) + " | h=" + h0.Health + "/" + h1.Health);
            R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=1 declined=0 drift=0)",
                "pos.GOF30.direct.kernelLedgerRuns1Steps2Hits2.twoAtomsInTruthOrder.tokenSeq1", SnapText(snap));
            R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 2 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 0 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0,
                "pos.GOF30.direct.kernelForTestProjectionMirrorsLedger.builtinExtrasZero", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest);
            int i0 = LogIdx(ctx, ev0, "[RowComposer]·GOF30·step0："), i1 = LogIdx(ctx, ev0, "[RowComposer]·GOF30·step1：");
            string s0 = "step0：ca10 doDamage（AtomDamage · cast atomv23:GOF30#1 · ta30_chosen · 固定 Normal vo0/type0 1 · fm=1";
            string s1 = "step1：「B578_F1_E1」 ca130 Stun（AtomStun · cast atomv23:GOF30#1 · ta30_chosen · fm=1 · 休眠残块只入闸不施加 damage=1 buff=1）⇒ 唯一原语 CtlStunOne 返回真：已施加/重施加（施加前已眩晕 0）";
            bool logs = i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, s0) == 1 && CountLog(ctx, ev0, s1) == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 1 && CountLog(ctx, ev0, "HP 6/6→5/6（存活 1）") == 1 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成 2 步") == 1 && CountLog(ctx, ev0, "[TacticDamageNext]") == 0;
            R.Ok(logs, "pos.GOF30.direct.logs.step0DamageThenStep1Stun.sameCastTokenAtomv23GOF30#1.oneHurt.oneStun.unifiedFrame2Steps", "i0=" + i0 + " i1=" + i1 + " s0=" + CountLog(ctx, ev0, s0) + " s1=" + CountLog(ctx, ev0, s1) + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") + " oldLogs=" + CountLog(ctx, ev0, "[TacticDamageNext]"));
            R.Ok(OldDamageNextZero() && OldDamageBulkZero(), "pos.GOF30.direct.retiredDamageNextAndBulkChannelsZero.noDoubleRun", OldDamageNextCounters() + " " + OldBulkCounters());
        }
        // F2 · 连打两次：第二次已眩晕 → CtlStunOne 返回真（重施加）但不叠层；仍只 1 伤；休眠 buff 仍 0 条；令牌 #1→#2；逐原子累加
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 102); var e1 = Place(ctx, 1, 1, Troop("B578_F2_E1", 3, 6)); int fired1, fired2;
            RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired1); RuleCore.PumpActionQueues(ctx);
            bool after1 = e1.Health == 5 && e1.MaxHealth == 6 && Tmp(e1) == 0 && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1;
            int ev1 = ctx.Events.Count;
            RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired2); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            R.Ok(after1 && fired1 == 2 && fired2 == 2 && e1.IsAlive && e1.Health == 4 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Attack == 3 && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1,
                "pos.GOF30.twice.secondCastRestunsReturnsTrue.singleStunLayer.kw1.noSecondDormantBuff.hp4/6.tmp0", "fired=" + fired1 + "/" + fired2 + " | " + Stat(e1));
            R.Ok(snap.Runs == 2 && snap.Steps == 4 && snap.Hits == 4 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 2 && snap.AtomsText == "Damage(runs=2 steps=2 hits=2 declined=0 drift=0); Stun(runs=2 steps=2 hits=2 declined=0 drift=0)",
                "pos.GOF30.twice.ledgerRuns2Steps4Hits4.perAtom2/2.seq2", SnapText(snap));
            R.Ok(CountLog(ctx, 0, "·GOF30·step0：ca10 doDamage（AtomDamage · cast atomv23:GOF30#1") == 1 && CountLog(ctx, 0, "·GOF30·step1：ca130 Stun（AtomStun · cast atomv23:GOF30#1") == 1 && LogIdx(ctx, ev1, "·GOF30·step0：ca10 doDamage（AtomDamage · cast atomv23:GOF30#2") >= 0 && LogIdx(ctx, ev1, "·GOF30·step1：ca130 Stun（AtomStun · cast atomv23:GOF30#2") >= 0 && CountLog(ctx, ev1, "已施加/重施加（施加前已眩晕 1）") == 1,
                "pos.GOF30.twice.tokensAtomv23GOF30#1Then#2.reStunObservedAlreadyStunned1", "cast1=" + CountLog(ctx, 0, "cast atomv23:GOF30#1") + " cast2=" + CountLog(ctx, 0, "cast atomv23:GOF30#2") + " restun=" + CountLog(ctx, ev1, "（施加前已眩晕 1）"));
        }
        // F3 · 致死：1 血目标先吃 1 伤死亡 → 行序第二的 Stun 对尸调用 CtlStunOne 返回假；fired1；通道 hits1/declined0，Stun 原子 hits0/declined1
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 103); var e1 = Place(ctx, 1, 1, Troop("B578_F3_E1", 3, 1)); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            R.Ok(ok && fired == 1 && !e1.IsAlive && e1.Health <= 0 && ctx.RandomNumbersIndex - ri0 == 0, "boundary.GOF30.lethalTarget.row0HurtKills.row1StunOnDeadReturnsFalse.fired1", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1));
            R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 1 && snap.Declined == 0 && snap.Drift == 0 && snap.AtomsText == "Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=0 declined=1 drift=0)" && CountLog(ctx, ev0, "唯一原语 CtlStunOne 返回假（非单位/不在场/unstunnable 免疫等）") == 1,
                "boundary.GOF30.lethalTarget.ledgerHits1.StunAtomHits0Declined1.channelNotDeclined", SnapText(snap));
        }
        // F4 · chosen=null（ta30 给合法空表）：两行都走、零目标零命中；fired0；通道 runs1 steps2 hits0 declined1；状态零变化
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 104); var e1 = Place(ctx, 1, 1, Troop("B578_F4_E1", 3, 6)); int ri0 = ctx.RandomNumbersIndex; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, null, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            R.Ok(ok && fired == 0 && e1.IsAlive && e1.Health == 6 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && !e1.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == ri0, "boundary.GOF30.chosenNull.emptyTargetTable.fired0.zeroState.rng0", "ok=" + ok + " fired=" + fired + " | " + Stat(e1));
            R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 0 && snap.Declined == 1 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=0 declined=1 drift=0); Stun(runs=1 steps=1 hits=0 declined=1 drift=0)", "boundary.GOF30.chosenNull.ledgerRuns1Steps2Hits0Declined1", SnapText(snap));
        }
        // F5 · chosen 带 Synapse：唯一正文帧既有的执行前守卫让回旧复读路 → 零计数零状态零伤害零眩晕
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 105); var e1 = Place(ctx, 1, 1, Troop("B578_F5_E1", 3, 6)); e1.AddKeyword(KeywordTable.Synapse, 1); int ri0 = ctx.RandomNumbersIndex; int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            R.Ok(!ok && fired == 0 && e1.Health == 6 && e1.Armor == 0 && Tmp(e1) == 0 && !e1.Has(KeywordTable.Stun) && e1.Has(KeywordTable.Synapse) && ctx.RandomNumbersIndex == ri0, "neg.GOF30.chosenSynapse.preExecutionGuardYields.zeroState", "ok=" + ok + " fired=" + fired + " | " + Stat(e1));
            R.Ok(snap.Runs == 0 && snap.Steps == 0 && snap.Hits == 0 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 0 && snap.AtomsText == "" && OldDamageNextZero(), "neg.GOF30.chosenSynapse.ledgerAllZero.noHalfExecution", SnapText(snap) + " " + OldDamageNextCounters());
        }
        // F6 · 目标带 unstunnable(250)：伤害仍生效 1；CtlStunOne 免疫返回假 → fired1、只掉血不眩晕、零休眠 buff
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 106); var e1 = Place(ctx, 1, 1, Troop("B578_F6_E1", 3, 6)); e1.AddKeyword("unstunnable", 1); int fired;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof30, e1, out fired); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            R.Ok(ok && fired == 1 && e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && !e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 0, "pos.GOF30.unstunnableTarget.hurtStillLands1.stunImmuneReturnsFalse.fired1", "ok=" + ok + " fired=" + fired + " | " + Stat(e1));
            R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 1 && snap.Declined == 0 && snap.AtomsText == "Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=0 declined=1 drift=0)", "pos.GOF30.unstunnableTarget.ledgerStunAtomDeclinedButChannelHits1", SnapText(snap));
        }
        // F7 · 自然 PlayCard：真手牌付 1 能 → 唯一正文帧通用路径两行；点定敌方随从 e1
        {
            CleanupAll();
            var ctx = Ctx(pool, SeedBase + 110); var p0 = ctx.Players[0];
            var e1 = Place(ctx, 1, 1, Troop("B578_F7_E1", 3, 6)); var e2 = Place(ctx, 1, 2, Troop("B578_F7_E2", 2, 4)); var own = Place(ctx, 0, 1, Troop("B578_F7_OWN", 2, 6));
            p0.Hand.Add(ctx.NewInstance(gof30)); int idx = p0.Hand.Count - 1; int en0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int placed; int code = RuleCore.PlayCard(ctx, 0, idx, 0, out placed, e1); RuleCore.PumpActionQueues(ctx);
            var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool state = code == RuleCodes.OK && en0 == 20 && p0.Energy == 19 && p0.Hand.Count == 0 && e1.IsAlive && e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && Tmp(e1) == 0 && e1.Attack == 3 && e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1 && e2.IsAlive && e2.Health == 4 && !e2.Has(KeywordTable.Stun) && own.IsAlive && own.Health == 6 && !own.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex - ri0 == 0;
            R.Ok(state, "pos.GOF30.natural.PlayCard.code0.paid1.targetHp5/6.stunned.kw1.tmp0.othersUntouched.rng0", "code=" + code + " energy=" + en0 + "→" + p0.Energy + " placed=" + placed + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(own));
            R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=1 declined=0 drift=0)" && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成 2 步") == 1 && CountLog(ctx, ev0, "cast atomv23:GOF30#1") >= 2 && OldDamageNextZero() && OldDamageBulkZero(),
                "pos.GOF30.natural.productionChain.unifiedFrame2Steps.sameToken.once.oldFramesZero", SnapText(snap) + " castLogs=" + CountLog(ctx, ev0, "cast atomv23:GOF30#1") + " " + OldDamageNextCounters());
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  E · 合成 truth 解码：Damage 三策略正例/封闭负例；Stun 休眠残块正例/封闭负例
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionSynthDecode(OwnerAssertReporter R, List<CardDef> pool)
    {
        if (pool == null) { R.Ok(false, "synth.setup", "pool null"); return; }
        // 纯函数：min + max × (count × fm)；不是 (min+max)×n；fm=0 视为 1
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(0, 1, 3, 0) == 3, "synth.formula.min0.max1.cnt3.fm0=>3", RuleCore.AtomDamageStunHandScaledAmountForTest(0, 1, 3, 0).ToString());
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(1, 2, 3, 0) == 7, "synth.formula.min1.max2.cnt3=>7(not9)", RuleCore.AtomDamageStunHandScaledAmountForTest(1, 2, 3, 0).ToString());
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(2, 3, 0, 0) == 2, "synth.formula.cnt0.returnsMin2", RuleCore.AtomDamageStunHandScaledAmountForTest(2, 3, 0, 0).ToString());
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(0, 1, 4, 1) == 4, "synth.formula.fm1.cnt4=>4", RuleCore.AtomDamageStunHandScaledAmountForTest(0, 1, 4, 1).ToString());
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(1, 2, 3, 2) == 13, "synth.formula.fm2.cnt3=>1+2*6=13", RuleCore.AtomDamageStunHandScaledAmountForTest(1, 2, 3, 2).ToString());
        R.Ok(RuleCore.AtomDamageStunHandScaledAmountForTest(5, 7, 0, 0) == 5, "synth.formula.cnt0.max7.returnsMin5", RuleCore.AtomDamageStunHandScaledAmountForTest(5, 7, 0, 0).ToString());

        // 正例 · Damage Fixed / Range / HandScaled
        PosLogic(R, "synth.pos.damage.fixed.1..1.vo0.type0.fm0", FixedRow(1), "Damage|Fixed|min=1|max=1|type=0|vo=0|fm=0|dormantBuff=0|dormantSummon=0|dormantHeal=0");
        PosLogic(R, "synth.pos.damage.fixed.generic3..3.fm1", FixedRow(3, 1), "Damage|Fixed|min=3|max=3|type=0|vo=0|fm=1|dormantBuff=0|dormantSummon=0|dormantHeal=0");
        { var r = FixedRow(1, 1); r.buff = DormantStatsBuff(); PosLogic(R, "synth.pos.damage.fixed.withDormantStatsBuff.gof30Row0Shape.dormantRecordedOnly", r, "Damage|Fixed|min=1|max=1|type=0|vo=0|fm=1|dormantBuff=1|dormantSummon=0|dormantHeal=0"); }
        { var r = FixedRow(2, 0); r.heal = new CardAbilitiesTruth.HealDto { minValue = 4, maxValue = 4, valueOptions = 0 }; PosLogic(R, "synth.pos.damage.fixed.withDormantHeal.recordedOnly", r, "Damage|Fixed|min=2|max=2|type=0|vo=0|fm=0|dormantBuff=0|dormantSummon=0|dormantHeal=1"); }
        PosLogic(R, "synth.pos.damage.range.vo90.type5.2..5", RangeRow(2, 5), "Damage|Range|min=2|max=5|type=5|vo=90|fm=0|dormantBuff=0|dormantSummon=0|dormantHeal=0");
        PosLogic(R, "synth.pos.damage.range.fm1.acceptedAsNoOpScale", RangeRow(3, 7, 1), "Damage|Range|min=3|max=7|type=5|vo=90|fm=1|dormantBuff=0|dormantSummon=0|dormantHeal=0");
        PosLogic(R, "synth.pos.damage.handScaled.vo80.min0.max1.closedTa50EnemyHand", Vo80(0, 1), "Damage|HandScaled|min=0|max=1|type=0|vo=80|fm=0|dormantBuff=0|dormantSummon=0|dormantHeal=0");
        { var r = Vo80(2, 3); r.furtherMultiplier = 1; r.targetCriteria = Ta30(); PosLogic(R, "synth.pos.damage.handScaled.genericMin2Max3.fm1.ta30Chosen", r, "Damage|HandScaled|min=2|max=3|type=0|vo=80|fm=1|dormantBuff=0|dormantSummon=0|dormantHeal=0"); }
        // 真 truth 行锚点
        { string why; string g59 = RuleCore.AtomDamageStunDecodeLogicForTest(CardAbilitiesTruth.Find("GSC59").abilities[0].logic[0], out why); R.Ok(g59 == "Damage|HandScaled|min=0|max=1|type=0|vo=80|fm=0|dormantBuff=0|dormantSummon=0|dormantHeal=0", "synth.real.GSC59row0.decodesHandScaled0..1.vo80", "got=" + (g59 ?? "null") + " why=" + why); }
        { string why; string g30 = RuleCore.AtomDamageStunDecodeLogicForTest(CardAbilitiesTruth.Find("GOF30").abilities[0].logic[0], out why); R.Ok(g30 == "Damage|Fixed|min=1|max=1|type=0|vo=0|fm=1|dormantBuff=1|dormantSummon=0|dormantHeal=0", "synth.real.GOF30row0.decodesFixed1.dormantBuffRecorded", "got=" + (g30 ?? "null") + " why=" + why); }
        { string why; string g30 = RuleCore.AtomDamageStunDecodeLogicForTest(CardAbilitiesTruth.Find("GOF30").abilities[0].logic[1], out why); R.Ok(g30 == "Stun|Dormant|ca=130|fm=1|dormantDamage=1|dormantStunBuff=1", "synth.real.GOF30row1.decodesDormantStun", "got=" + (g30 ?? "null") + " why=" + why); }
        { string why; string a49 = RuleCore.AtomDamageStunDecodeLogicForTest(CardAbilitiesTruth.Find("ASH49").abilities[0].logic[0], out why); R.Ok(a49 != null && a49.StartsWith("Damage|Range|min=1|max=3|type=5|vo=90|fm=0|", StringComparison.Ordinal), "synth.real.ASH49row0.vo90rangeDecodesAsRange(notRoutedToThisAtom)", "got=" + (a49 ?? "null") + " why=" + why); }

        // 负例 · Damage 修饰/取值/公式
        NegLogic(R, "synth.neg.damage.fixed.zero", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(0, 0, 0, 0) }, "非固定正整数");
        NegLogic(R, "synth.neg.damage.fixed.negativeMin", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(-1, -1, 0, 0) }, "非固定正整数");
        NegLogic(R, "synth.neg.damage.fixed.minNeMax", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(2, 3, 0, 0) }, "非固定正整数");
        NegLogic(R, "synth.neg.damage.fixed.damageType3(ash73Like)", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(5, 5, 3, 0) }, "damageType=3");
        { var r = FixedRow(1); r.multiplier = HandCount(); NegLogic(R, "synth.neg.damage.fixed.multiplierPresent", r, "multiplier 非缺席"); }
        NegLogic(R, "synth.neg.damage.furtherMultiplier2", FixedRow(1, 2), "furtherMultiplier=2");
        { var r = FixedRow(1); r.playersAffected = 10; NegLogic(R, "synth.neg.damage.playersAffected10", r, "playersAffected=10"); }
        { var r = FixedRow(1); r.chanceOfHappening = 25; NegLogic(R, "synth.neg.damage.chance25", r, "chanceOfHappening=25"); }
        { var r = FixedRow(1); r.checkIfCasterInPlay = 1; NegLogic(R, "synth.neg.damage.checkIfCasterInPlay", r, "checkIfCasterInPlay"); }
        NegLogic(R, "synth.neg.damage.vo101.dynamicRejected", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(1, 1, 0, 101) }, "valueOptions=101");
        NegLogic(R, "synth.neg.damage.vo140.dynamicRejected", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(1, 1, 0, 140) }, "valueOptions=140");
        NegLogic(R, "synth.neg.damage.vo204.dynamicRejected", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(1, 1, 0, 204) }, "valueOptions=204");
        NegLogic(R, "synth.neg.damage.range.type0NotRandom", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(1, 3, 0, 90) }, "damageType=0≠5(Random)");
        NegLogic(R, "synth.neg.damage.range.minEqualsMax", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(3, 3, 5, 90) }, "min<max");
        NegLogic(R, "synth.neg.damage.range.min0", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(0, 3, 5, 90) }, "min<max");
        NegLogic(R, "synth.neg.damage.range.fm2", RangeRow(1, 3, 2), "furtherMultiplier=2");
        { var r = RangeRow(1, 3); r.multiplier = HandCount(); NegLogic(R, "synth.neg.damage.range.multiplierPresent", r, "multiplier 非缺席"); }
        NegLogic(R, "synth.neg.damage.chosenAbilityNot10", new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = Ta30(), damage = Dmg(1, 1, 0, 0) }, "NotMine: chosenAbility=30");

        // 负例 · HandScaled vo80 封闭形状
        { var r = Vo80(0, 1); r.multiplier = null; NegLogic(R, "synth.neg.vo80.multiplierAbsent", r, "vo80 multiplier 缺席"); }
        { var r = Vo80(0, 1); r.multiplier.targetsAffected = 10; NegLogic(R, "synth.neg.vo80.multTa10", r, "targetsAffected=10≠50"); }
        { var r = Vo80(0, 1); r.multiplier.enemyUnits = 0; r.multiplier.friendlyUnits = 1; NegLogic(R, "synth.neg.vo80.multFriendlyHand", r, "friendlyUnits"); }
        { var r = Vo80(0, 1); r.multiplier.enemyUnits = 0; NegLogic(R, "synth.neg.vo80.multEnemyUnits0", r, "enemyUnits≠1"); }
        { var r = Vo80(0, 1); r.multiplier.includeMinions = 0; NegLogic(R, "synth.neg.vo80.multNoMinions", r, "includeMinions"); }
        { var r = Vo80(0, 1); r.multiplier.includeSpells = 0; NegLogic(R, "synth.neg.vo80.multNoSpells", r, "includeSpells"); }
        { var r = Vo80(0, 1); r.multiplier.includeHero = 1; NegLogic(R, "synth.neg.vo80.multIncludeHero", r, "池旗"); }
        { var r = Vo80(0, 1); r.multiplier.includeRemnants = 1; NegLogic(R, "synth.neg.vo80.multIncludeRemnants", r, "池旗"); }
        { var r = Vo80(0, 1); r.multiplier.maxTargets = 1; NegLogic(R, "synth.neg.vo80.multMaxTargets1", r, "maxTargets=1"); }
        { var r = Vo80(0, 1); r.multiplier.keywordFilter = 5; NegLogic(R, "synth.neg.vo80.multKeywordFilter", r, "筛选"); }
        { var r = Vo80(0, 1); r.multiplier.conditionsFilter = 40; NegLogic(R, "synth.neg.vo80.multConditionFilter", r, "条件筛选"); }
        { var r = Vo80(0, 1); r.multiplier.filterSpecificCards = new[] { "GOF1" }; NegLogic(R, "synth.neg.vo80.multFilterSpecificCards", r, "filterSpecificCards"); }
        { var r = Vo80(0, 1); r.multiplier.excludeNotSelf = 1; NegLogic(R, "synth.neg.vo80.multExcludeFlag", r, "排除旗"); }
        { var r = Vo80(0, 1); r.damage = Dmg(0, 1, 5, 80); NegLogic(R, "synth.neg.vo80.damageType5", r, "vo80 damageType=5"); }
        { var r = Vo80(-1, 1); NegLogic(R, "synth.neg.vo80.minNegative", r, "min>=0"); }
        { var r = Vo80(0, 0); NegLogic(R, "synth.neg.vo80.max0", r, "max>=1"); }
        { var r = Vo80(0, 1); r.furtherMultiplier = 2; NegLogic(R, "synth.neg.vo80.fm2", r, "furtherMultiplier=2"); }
        { var r = Vo80(0, 1); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; NegLogic(R, "synth.neg.vo80.siblingBuffNonNeutral", r, "兄弟载荷"); }
        { var r = Vo80(0, 1); r.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF1" } }; NegLogic(R, "synth.neg.vo80.siblingSummonNonNeutral", r, "兄弟载荷"); }
        { var r = Vo80(0, 1); r.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; NegLogic(R, "synth.neg.vo80.siblingHealNonNeutral", r, "兄弟载荷"); }
        { var r = Vo80(0, 1); r.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; NegLogic(R, "synth.neg.vo80.siblingManaNonNeutral", r, "兄弟载荷"); }
        { var r = Vo80(0, 1); r.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; NegLogic(R, "synth.neg.vo80.siblingHandBuffNonNeutral", r, "兄弟载荷"); }
        { var r = Vo80(0, 1); r.playersAffected = 10; NegLogic(R, "synth.neg.vo80.pa10", r, "playersAffected=10"); }
        { var r = Vo80(0, 1); r.chanceOfHappening = 25; NegLogic(R, "synth.neg.vo80.chance25", r, "chanceOfHappening=25"); }
        { var r = Vo80(0, 1); r.checkIfCasterInPlay = 1; NegLogic(R, "synth.neg.vo80.checkIfCasterInPlay", r, "checkIfCasterInPlay"); }
        { var r = Vo80(0, 1); r.damage.valueOptions = 0; NegLogic(R, "synth.neg.vo0WithMultiplierTreatedFixedThenRejected", r, "multiplier 非缺席"); }

        // 正例 · Stun 休眠残块形
        PosLogic(R, "synth.pos.stun.gof30Row1Like.fm1.dormantDamage1+buff1", RowStunDormant(1, true, true), "Stun|Dormant|ca=130|fm=1|dormantDamage=1|dormantStunBuff=1");
        PosLogic(R, "synth.pos.stun.fm0.dormantStunBuffOnly", RowStunDormant(0, false, true), "Stun|Dormant|ca=130|fm=0|dormantDamage=0|dormantStunBuff=1");
        PosLogic(R, "synth.pos.stun.fm0.dormantFixedDamagePlusStunBuff", RowStunDormant(0, true, true), "Stun|Dormant|ca=130|fm=0|dormantDamage=1|dormantStunBuff=1");
        // 负例 · Stun 封闭闸
        NegLogic(R, "synth.neg.stun.plainNeutralFm0.belongsToOldLineA", RowStunDormant(0, false, false), "纯中立");
        NegLogic(R, "synth.neg.stun.fm0.dormantFixedDamageOnly.noStunBuff.legacyV2Territory", new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30(), damage = Dmg(2, 2, 0, 0) }, "无休眠 stun");
        NegLogic(R, "synth.neg.stun.fm1.neutralBuff.noStunBuff", RowStunDormant(1, false, false), "无休眠 stun");
        NegLogic(R, "synth.neg.stun.fm2", RowStunDormant(2, true, true), "furtherMultiplier=2");
        { var r = RowStunDormant(1, true, true); r.damage = Dmg(2, 3, 0, 0); NegLogic(R, "synth.neg.stun.dormantDamageRangeNotFixed", r, "休眠 damage 非封闭形"); }
        { var r = RowStunDormant(1, true, true); r.damage = Dmg(1, 1, 5, 0); NegLogic(R, "synth.neg.stun.dormantDamageType5", r, "休眠 damage 非封闭形"); }
        { var r = RowStunDormant(1, true, true); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 390, untilPlayerTurnStart = 1 }; NegLogic(R, "synth.neg.stun.dormantBuffWrongTrait390", r, "休眠 buff 非封闭"); }
        { var r = RowStunDormant(1, true, true); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2, untilPlayerTurnStart = 1 }; NegLogic(R, "synth.neg.stun.dormantBuffStatChange", r, "休眠 buff 非封闭"); }
        { var r = RowStunDormant(1, true, true); r.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 100, untilEndOfTurn = 1, healthValueOptions = 17 }; NegLogic(R, "synth.neg.stun.dormantBuffWrongExpiryEot", r, "休眠 buff 非封闭"); }
        { var r = RowStunDormant(1, true, true); r.multiplier = Ta10EnemyAllClean(); NegLogic(R, "synth.neg.stun.multiplierPresent", r, "multiplier 非缺席"); }
        { var r = RowStunDormant(1, true, true); r.playersAffected = 10; NegLogic(R, "synth.neg.stun.pa10", r, "playersAffected=10"); }
        { var r = RowStunDormant(1, true, true); r.chanceOfHappening = 50; NegLogic(R, "synth.neg.stun.chance50", r, "chanceOfHappening=50"); }
        { var r = RowStunDormant(1, true, true); r.checkIfCasterInPlay = 1; NegLogic(R, "synth.neg.stun.checkIfCasterInPlay", r, "checkIfCasterInPlay"); }
        { var r = RowStunDormant(1, true, true); r.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 }; NegLogic(R, "synth.neg.stun.siblingHealNonNeutral", r, "非中性"); }
        { var r = RowStunDormant(1, true, true); r.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; NegLogic(R, "synth.neg.stun.siblingManaNonNeutral", r, "非中性"); }
        { var r = RowStunDormant(1, true, true); r.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF1" } }; NegLogic(R, "synth.neg.stun.siblingSummonNonNeutral", r, "非中性"); }
        { var r = RowStunDormant(1, true, true); r.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; NegLogic(R, "synth.neg.stun.siblingHandBuffNonNeutral", r, "非中性"); }
        NegLogic(R, "synth.neg.stun.otherCaNotMine", new CardAbilitiesTruth.LogicDto { chosenAbility = 20, targetCriteria = Ta30() }, "NotMine: chosenAbility=20");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  F · 合成整卡负例「缺任一行原子 ⇒ 整卡不认领、零计数零状态、不半执行」
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void RunSynthDecline(OwnerAssertReporter R, List<CardDef> pool, string tag, CardAbilitiesTruth.CardDto tc, string needleA, string needleB)
    {
        CleanupAll();
        var ctx = Ctx(pool, SeedBase + 300 + tag.Length); var e1 = Place(ctx, 1, 1, Troop("B578_SYN_E_" + tag, 3, 6)); int hp0 = e1.Health; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        string why;
        bool ok = RuleCore.AtomDamageStunTryExecuteTruthForTest(ctx, 0, Placeholder(tc.id), tc, e1, out fired, out why); RuleCore.PumpActionQueues(ctx);
        var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
        bool declined = !ok && fired == 0 && why != null && why.StartsWith("DECLINE:", StringComparison.Ordinal) && why.IndexOf(needleA, StringComparison.Ordinal) >= 0 && why.IndexOf(needleB, StringComparison.Ordinal) >= 0;
        R.Ok(declined, "neg.wholeCard." + tag + ".declinedAtDecode.zeroCountersZeroState", "ok=" + ok + " fired=" + fired + " why=" + (why ?? "null"));
        R.Ok(snap.Runs == 0 && snap.Steps == 0 && snap.Hits == 0 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 0 && snap.AtomsText == "" && e1.IsAlive && e1.Health == hp0 && e1.Armor == 0 && Tmp(e1) == 0 && !e1.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.wholeCard." + tag + ".noHalfExecution.noHurt.noStun.noToken.noLog.rng0", SnapText(snap) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " | " + Stat(e1));
    }
    static void SectionSyntheticWholeCard(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 1) row0 合法 GOF30 形 Fixed，row1 ca130 缺休眠 stun 残块（普通中性伤害块）⇒ Stun 原子拒认 → 整卡 decline 于 logic[1]，row0 不先打伤害
        var tcNoStun = Tc("B578_SYN_NO_STUN_BUFF", Ab(0, RowDmgLike(1, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30(), furtherMultiplier = 1, damage = Dmg(1, 1, 0, 0), buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 390, untilPlayerTurnStart = 1 } }));
        RunSynthDecline(R, pool, "missingStun_row0Valid_row1WrongBuff", tcNoStun, "logic[1]", "ca130 休眠 buff 非封闭");
        // 2) row0 合法 Fixed + row1 完全无该原子的 ca 码(110 Destroy 非本模块) ⇒ 整卡 decline 于 logic[1] chosenAbility=110
        var tcNoStun2 = Tc("B578_SYN_ROW1_CA999", Ab(0, RowDmgLike(1, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 999, targetCriteria = Ta30() }));
        RunSynthDecline(R, pool, "missingStun_row1UnknownCa999", tcNoStun2, "logic[1]", "chosenAbility=999");
        // 3) row0 无原子认领(ca110) + row1 是合法的 GOF30 休眠 Stun 形 ⇒ 整卡 decline 于 logic[0]；row1 不得单独挂晕（伤害也无）
        var tcNoDmg = Tc("B578_SYN_ROW0_CA110_ROW1_VALID_STUN", Ab(0, new CardAbilitiesTruth.LogicDto { chosenAbility = 110, targetCriteria = Ta30() }, RowStunDormant(1, true, true)));
        RunSynthDecline(R, pool, "missingDamage_row0UnknownCa110_row1ValidStun", tcNoDmg, "logic[0]", "chosenAbility=110");
        // 4) row0 ca10 Fixed 但非 Normal(type3，ASH73 形) ⇒ Damage 拒认；row1 合法 Stun 也不得执行
        var tcBadDmg = Tc("B578_SYN_ROW0_TYPE3_ROW1_VALID_STUN", Ab(0, new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = Ta30(), damage = Dmg(5, 5, 3, 0) }, RowStunDormant(1, true, true)));
        RunSynthDecline(R, pool, "closedDamage_row0Type3Rejected_row1ValidStunNotRun", tcBadDmg, "logic[0]", "damageType=3");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  G · Range 取值策略：真 truth vo90 行（ASH49 row0 1..3 type5）在原子级 ForTest 直调：每存活目标独立 ctx.GetRandomInt(min,max+1)，掷骰次数=存活目标数
    //  ⚠️ 仅参数分支读数：ASH49 生产归属仍是旧 damage_bulk 帧（见 B 段 74 条映射）；本段不声称它改走统一帧。
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionRangeAtom(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ash49 = Get(pool, "ASH49");
        if (ash49 == null) { R.Ok(false, "range.setup", "ASH49 missing"); return; }
        CleanupAll();
        var ctx = Ctx(pool, SeedBase + 401); var e1 = Place(ctx, 1, 1, Troop("B578_R_E1", 2, 8)); var e2 = Place(ctx, 1, 2, Troop("B578_R_E2", 2, 8)); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired; string why;
        bool ok = RuleCore.AtomDamageStunTryExecuteRowForTest(ctx, 0, ash49, 0, new List<UnitState> { e1, e2 }, out fired, out why);
        int d1 = 8 - e1.Health, d2 = 8 - e2.Health; int rng = ctx.RandomNumbersIndex - ri0;
        R.Ok(ok && fired == 2 && d1 >= 1 && d1 <= 3 && d2 >= 1 && d2 <= 3 && rng == 2 && e1.IsAlive && e1.MaxHealth == 8 && e2.IsAlive && e2.MaxHealth == 8, "range.atomLevel.ASH49row0.vo90type5[1,3].twoAliveTargets.hit2.eachDamageIn1..3.oneRollPerTarget.rngDelta2", "ok=" + ok + " fired=" + fired + " why=" + (why ?? "null") + " dmg=" + d1 + "/" + d2 + " rngΔ=" + rng + " | " + Stat(e1) + " | " + Stat(e2));
        R.Ok(CountLog(ctx, ev0, "ca10 doDamage 随机区间[1,3] 掷出 ") == 2 && CountLog(ctx, ev0, "每目标独立掷") == 2 && CountLog(ctx, ev0, "（AtomDamage · cast forTest:atom-level:ASH49 · fortest_atom_direct · 随机区间 vo90/type5 [1,3] · fm=0（Fixed/Range 不读倍率）") == 1 && CountLog(ctx, ev0, "掷骰 2 次") == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") == 2 && CountLog(ctx, ev0, "[TacticDamageNext]") == 0,
            "range.atomLevel.logs.twoIndependentRolls.twoHurts.summaryRolled2.usesCtxRng", "rollLogs=" + CountLog(ctx, ev0, "ca10 doDamage 随机区间[1,3] 掷出 ") + " summary=" + CountLog(ctx, ev0, "掷骰 2 次") + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(actingCard=null, kind=Spell)") + " tail=" + ctx.Events[ctx.Events.Count - 1]);
        var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
        R.Ok(snap.Runs == 0 && snap.Steps == 0 && snap.Hits == 0 && snap.CastSeq == 0 && OldDamageNextZero() && OldDamageBulkZero(), "range.atomLevel.forTestDirectDoesNotTouchAnyProductionLedgerOrOldChannels", SnapText(snap) + " " + OldDamageNextCounters() + " " + OldBulkCounters());
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  H · 旧行为回归：TL43 仍走唯一正文帧的旧窄形路径 Heal+AddStats（令牌 atomv23:TL43#1、旧 9 投影原值）；旧帧源码可回退直调
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionLegacyRegression(OwnerAssertReporter R, List<CardDef> pool)
    {
        CleanupAll();
        var ctx = Ctx(pool, SeedBase + 501);
        var tl43 = Get(pool, "TL43"); var chosen = Place(ctx, 0, 2, Troop("B578_TL43_TARGET", 2, 4)); Place(ctx, 0, 6, Troop("B578_TL43_OTHER", 3, 5)); Place(ctx, 1, 0, Troop("B578_TL43_ENEMY", 2, 4));
        chosen.Health = 1; int fired;
        bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl43, chosen, out fired); RuleCore.PumpActionQueues(ctx);
        var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
        R.Ok(ok && fired == 2 && chosen.Health == 4 && chosen.Attack == 4 && chosen.MaxHealth == 4 && SrcHas(chosen, "atomv23:TL43#1"), "legacy.TL43.unifiedFrameNarrowPathStillExecutesHealAndAddStats.tokenAtomv23TL43#1", "ok=" + ok + " fired=" + fired + " | " + Stat(chosen) + " src=" + SrcHas(chosen, "atomv23:TL43#1"));
        R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Heal(runs=1 steps=1 hits=1 declined=0 drift=0); AddStats(runs=1 steps=1 hits=1 declined=0 drift=0)", "legacy.TL43.kernelLedgerUnchanged.runs1Steps2Hits2", SnapText(snap));
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 2 && RuleCore.StructuredAtomRowComposerHealsForTest == 1 && RuleCore.StructuredAtomRowComposerHealActualForTest == 3 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 1 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0 && OldDamageNextZero() && OldDamageBulkZero(),
            "legacy.TL43.legacy9ProjectionsUnchanged.heals1healActual3statHits1.traitHits0.newDamageStunUntouched", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " healActual=" + RuleCore.StructuredAtomRowComposerHealActualForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest + " traitHits=" + RuleCore.StructuredAtomRowComposerTraitHitsForTest);
        // 旧 damage_next 源码保留作回退：其自有 ForTest 直调仍可用（只读诊断，不经注册表、不改活路由）
        string old59 = RuleCore.TacticDamageNextFrameDiagForTest(Get(pool, "GSC59")); string old30 = RuleCore.TacticDamageNextFrameDiagForTest(Get(pool, "GOF30"));
        R.Ok(old59 == "PLAN rows=1 projection=ok | step0=TacticDamageNext.HandScaledDamage@ta10_allfiltered_clean" && old30 == "PLAN rows=2 projection=ok | step0=TacticDamageBulk.Damage@ta30_chosen | step1=TacticDamageNext.StunDormant@ta30_chosen",
            "legacy.retiredFrameSourceKeptForRollback.ownForTestDiagStillReadsBothCards", "GSC59=" + old59 + " | GOF30=" + old30);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            SectionRegistry(R);
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.Count >= 1351, "host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
            if (pool != null && pool.Count > 0)
            {
                R.Section("POOL_OWNERSHIP", delegate { SectionPool(R, pool); });
                R.Section("POS_GSC59", delegate { SectionGsc59(R, pool); });
                R.Section("POS_GOF30", delegate { SectionGof30(R, pool); });
                R.Section("SYNTH_DECODE", delegate { SectionSynthDecode(R, pool); });
                R.Section("SYNTH_WHOLE_CARD_NEG", delegate { SectionSyntheticWholeCard(R, pool); });
                R.Section("RANGE_ATOM_LEVEL", delegate { SectionRangeAtom(R, pool); });
                R.Section("LEGACY_REGRESSION", delegate { SectionLegacyRegression(R, pool); });
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { CleanupAll(); }
        R.Finish();
    }
}
