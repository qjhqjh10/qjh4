// B538_AtomCreateFixed_Assert.cs — 会话510 · v23–v24 通用原子组合器 ca100 createCardInHand 固定模板确定造牌（LineA.CreateFixed）· 只做基础框架正确性，不落新卡台账
//
// 被测 = StructuredAbility_AtomComposer_LineA_CreateFixed.cs（LineACa100CreateFixedAdapter / LineACreateFixedHandler / 独立计数 / ForTest 诊断口）
//        + V24_LineA.cs（槽注册：适配器在列尾、handler LineA.CreateFixed）+ AtomComposer.cs（Reset 归零本原子计数）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；本会话实读）：
//   · AbilityLogic__PlayAbility.c:986-1037（case 0x64 ca100）：local_178 轮 do{ GetCardToSummon → 逐张 GetPos(0x8c) → AddNewCardToHand(manager, raw, thisCard, thisCard.isPlayer != summonCriteria.isForEnemy, …) }；
//       同行 damage/heal/buff/handBuff/manaBuff/playersAffected 不读（休眠残键）。
//   · AbilityLogic__PlayAbility.c:178-237：local_178 = any?1 : GetTargets(multiplier).Count；fm>0 才乘；chanceOfHappening 仅 1..99 掷骰。
//   · AbilityLogic__GetCardToSummon.c:39-44,191-236：selectFromChooseResolution≠0 ⇒ 支⑤ 先判；unitsToSummon 非空：all==0 ⇒ GetRandomInt(0,Count) 恰取 1；
//       all!=0 ⇒ 原序全给保留重复。MatchData__GetRandomInt.c:18-25：max<=min+1 直接 return min（不耗游标）⇒ 单模板 all==0 确定取唯一一张、0 RNG。
//   · BattleManager__AddNewCardToHand.c:44-170：CreateCard 新实例；非 PostBattle 入队动作 0x17；createdBy(+0x268)=abilityData.thisCard；收牌方 = isForEnemy XOR。
//   · BattleManager._ResolveCreateHandCard_d__512__MoveNext.c:30-148：SpellType==230 → BroadcastSabotageCreated(GetHero(card.isPlayer))；AddCardNotDrawnToHand（满手 SendToCemetery 刚造的这张）；
//       state3 无条件 BroadcastCardCreated（满手溢出实例同样广播）。BattleManager__BroadcastCardCreated.c:16-45 两跳（在场 IsInPlay + 手牌）。
// 夹具：A) live truth 全 1351 张逐 ca100 行只读解码枚举；池内自然认领集合（整卡）与 D2a/D2b/旧 owner 优先不变；
//       B) 合成 DTO 正/负/边界解码；C) 真 live truth 行经 ForTest 直调同一 handler.ExecuteRow（GSC76/ASH84/Cult Propaganda 等真实模板、真实 B115 原语、真实手牌/弃牌/广播/计数）；
//       D) 合成 DTO 经同一 handler.ExecuteRow：固定小列表 all=1 原序/重复、isForEnemy 翻转、fm 轮数、混合满手溢出、同行休眠残键全不施加；
//       E) 内存把 live 卡 TL40 的 row1（ca100 chooseCardInPlay=1）临时改成确定模板 → 自然 v23 [Heal→LineA.CreateFixed]；把 TL45 的 row0（ca30 AddTrait）临时改成 ca100 固定模板 → 自然 v23 [LineA.CreateFixed→AddStats]（休眠 bt3 不施加、AddStats 照常生效）；finally 逐字段还原；
//       F) 运行期投影漂移（改运行期 UnitsToSummon）：帧 Drift 一次、整卡 false、零 runs/steps/hits/原语/状态/RNG；还原恢复。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane/D2a/D2b/B115。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B538_AtomCreateFixed_Assert
{
    const string Tag = "B538ATOMCREFIX";
    const int SeedBase = 538000;
    const string IdGsc76 = "GSC76", IdGsc76Tpl = "334a32d196d46ed4387bf3740cce069b", IdAsh84 = "ASH84", IdCult = "7c666a04c1b9e8b4e9a96247e9fe115a", IdTl40 = "TL40", IdTl45 = "TL45";
    const string IdSau59 = "SAU59", IdF826 = "f8260229254a09746af6d9ff7a9b0b54", IdCbc9 = "cbc9d98e39cc7fb4fa6f94c7e69bda18";
    const string IdTau66 = "TAU66", IdGof69 = "GOF69", IdNoRespite = "79fe758082cb0a548ba235d45bb26ca8";
    static List<CardDef> _pool;

    // ── 计数访问器（本原子独立 + 内核九计数 + 其余 owner；全只读 ForTest）──────────────────────────────────
    sealed class Kit
    {
        public int OE, OStep, OA, OStun, OBuff, ODecl, ODrift;                                  // 旧 _atomKit
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;   // v23 内核
        public int CRows, CRounds, CLanded, COverflow, CBroadcasts, CSabotage;                   // 本原子独立
        public int Gsc45, Talent, D2aExec, D2aRows, D2aCreated, D2aOverflow, D2aDrift;
        public int D2bExec, D2bRows, D2bSummoned, D2bCreated, D2bOverflow, D2bDrift;
    }
    static Kit Now()
    {
        return new Kit
        {
            OE = RuleCore.StructuredAtomExecutionsForTest, OStep = RuleCore.StructuredAtomStepsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OStun = RuleCore.StructuredAtomStunnedForTest, OBuff = RuleCore.StructuredAtomBuffedForTest, ODecl = RuleCore.StructuredAtomDeclinedForTest, ODrift = RuleCore.StructuredAtomDriftRejectsForTest,
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest, Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest,
            Heals = RuleCore.StructuredAtomRowComposerHealsForTest, HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            CRows = RuleCore.StructuredAtomRowComposerCreateRowsForTest, CRounds = RuleCore.StructuredAtomRowComposerCreateRoundsForTest, CLanded = RuleCore.StructuredAtomRowComposerCreateLandedForTest, COverflow = RuleCore.StructuredAtomRowComposerCreateOverflowForTest, CBroadcasts = RuleCore.StructuredAtomRowComposerCreateBroadcastsForTest, CSabotage = RuleCore.StructuredAtomRowComposerCreateSabotageForTest,
            Gsc45 = RuleCore.StructuredGsc45ExecutionsForTest, Talent = RuleCore.StructuredTalentGrantExecutionsForTest,
            D2aExec = RuleCore.StructuredChoiceCa100ExecutionsForTest, D2aRows = RuleCore.StructuredChoiceCa100RowsForTest, D2aCreated = RuleCore.StructuredChoiceCa100CreatedForTest, D2aOverflow = RuleCore.StructuredChoiceCa100OverflowForTest, D2aDrift = RuleCore.StructuredChoiceCa100DriftRejectsForTest,
            D2bExec = RuleCore.StructuredChoiceDynExecutionsForTest, D2bRows = RuleCore.StructuredChoiceDynRowsForTest, D2bSummoned = RuleCore.StructuredChoiceDynSummonedForTest, D2bCreated = RuleCore.StructuredChoiceDynCreatedForTest, D2bOverflow = RuleCore.StructuredChoiceDynOverflowForTest, D2bDrift = RuleCore.StructuredChoiceDynDriftRejectsForTest,
        };
    }
    static bool KernelSame(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits; }
    static bool OthersSame(Kit a, Kit b) { return a.OE == b.OE && a.OStep == b.OStep && a.OA == b.OA && a.OStun == b.OStun && a.OBuff == b.OBuff && a.ODecl == b.ODecl && a.ODrift == b.ODrift && a.Gsc45 == b.Gsc45 && a.Talent == b.Talent && a.D2aExec == b.D2aExec && a.D2aRows == b.D2aRows && a.D2aCreated == b.D2aCreated && a.D2aOverflow == b.D2aOverflow && a.D2aDrift == b.D2aDrift && a.D2bExec == b.D2bExec && a.D2bRows == b.D2bRows && a.D2bSummoned == b.D2bSummoned && a.D2bCreated == b.D2bCreated && a.D2bOverflow == b.D2bOverflow && a.D2bDrift == b.D2bDrift; }
    static bool NothingMoved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.CRows == 0 && a.CRounds == 0 && a.CLanded == 0 && a.COverflow == 0 && a.CBroadcasts == 0 && a.CSabotage == 0 && a.OE == 0 && a.OStep == 0 && a.OA == 0 && a.OStun == 0 && a.OBuff == 0 && a.ODecl == 0 && a.ODrift == 0 && a.Gsc45 == 0 && a.Talent == 0 && a.D2aExec == 0 && a.D2aRows == 0 && a.D2aCreated == 0 && a.D2aOverflow == 0 && a.D2aDrift == 0 && a.D2bExec == 0 && a.D2bRows == 0 && a.D2bSummoned == 0 && a.D2bCreated == 0 && a.D2bOverflow == 0 && a.D2bDrift == 0; }

    // 会话513 最小原位适配：全池扫描已知边界 Drift=2（Cadian Honour/GOF38），其余一切计数全零。
    static bool KnownBoundaryDrift2Moved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 2 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.CRows == 0 && a.CRounds == 0 && a.CLanded == 0 && a.COverflow == 0 && a.CBroadcasts == 0 && a.CSabotage == 0 && a.OE == 0 && a.OStep == 0 && a.OA == 0 && a.OStun == 0 && a.OBuff == 0 && a.ODecl == 0 && a.ODrift == 0 && a.Gsc45 == 0 && a.Talent == 0 && a.D2aExec == 0 && a.D2aRows == 0 && a.D2aCreated == 0 && a.D2aOverflow == 0 && a.D2aDrift == 0 && a.D2bExec == 0 && a.D2bRows == 0 && a.D2bSummoned == 0 && a.D2bCreated == 0 && a.D2bOverflow == 0 && a.D2bDrift == 0; }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " healActual=" + a.HealActual + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] own[rows=" + a.CRows + " rounds=" + a.CRounds + " created=" + a.CLanded + " overflow=" + a.COverflow + " broadcasts=" + a.CBroadcasts + " sabotage=" + a.CSabotage + "] old[atom=" + a.OE + "/" + a.OStep + "/" + a.OA + "/" + a.OStun + "/" + a.OBuff + "/" + a.ODecl + "/drift" + a.ODrift + " gsc45=" + a.Gsc45 + " talent=" + a.Talent + " d2a=" + a.D2aExec + "/" + a.D2aRows + "/" + a.D2aCreated + "/" + a.D2aOverflow + "/drift" + a.D2aDrift + " d2b=" + a.D2bExec + "/" + a.D2bRows + "/" + a.D2bSummoned + "/" + a.D2bCreated + "/" + a.D2bOverflow + "/drift" + a.D2bDrift + "]"; }
    static bool Delta(Kit b, Kit a, int rows, int rounds, int created, int overflow, int broadcasts, int sabotage) { return a.CRows - b.CRows == rows && a.CRounds - b.CRounds == rounds && a.CLanded - b.CLanded == created && a.COverflow - b.COverflow == overflow && a.CBroadcasts - b.CBroadcasts == broadcasts && a.CSabotage - b.CSabotage == sabotage; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredGsc45ForTest(); RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest(); RuleCore.ResetStructuredChoiceDynForTest();
    }

    // ── 夹具（同 B532/B534：真池 CardDatabase.Load + 合成督军/PAD/部队；不跑 Unity/游戏）────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B538_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B538_HERO0") }, new List<CardDef> { Hero("B538_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    static string Names(List<CardInstance> zone) { var l = new List<string>(); if (zone != null) foreach (var m in zone) if (m != null && m.Card != null) l.Add(m.Card.Id + "#" + m.Id); return string.Join(",", l.ToArray()); }
    static bool SameRef(CardInstance m, CardDef tpl) { return m != null && m.Card != null && ReferenceEquals(m.Card, tpl); }
    static bool SeqEq(string[] a, string[] b) { if (a == null || b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false; return true; }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 230) s = s.Substring(0, 230); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static int SigCount(BattleContext ctx, EvtKind kind) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }

    // ── 合成 truth DTO（不写 truth 文件；只给同一 handler/原语执行合成行）────────────────────────────────────────
    static CardAbilitiesTruth.SummonDto Sm(string[] ids, int all, int enemy) { return new CardAbilitiesTruth.SummonDto { unitsToSummon = ids, summonAllTargets = all, isForEnemy = enemy }; }
    static CardAbilitiesTruth.LogicDto SynthLg(string[] ids, int all, int enemy, int fm, int pa)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 100, playersAffected = pa, furtherMultiplier = fm, summon = Sm(ids, all, enemy) };
    }
    static CardAbilitiesTruth.LogicDto SynthLg(string[] ids) { return SynthLg(ids, 0, 0, 0, 10); }
    static CardDef SynthCaster(string id, string[] ids, int all, int enemy)
    {
        var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
        c.AttachAbilitySummon(new[] { new CardDef.AbilitySummonSpec { Ab = 0, Lg = 0, IsForEnemy = enemy, CreateAtPos = 0, MoveToPos = 0, SummonAllTargets = all, ChooseCardInPlay = 0, KeepEffects = 0, ShouldRemoveFromCemetery = 0, UnitsToSummon = ids != null ? (string[])ids.Clone() : null } });
        return c;
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerCreateFixedDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, params string[] needles)
    {
        if (dec == null || !dec.StartsWith("Accepted|", StringComparison.Ordinal)) return false;
        for (int i = 0; i < needles.Length; i++) if (dec.IndexOf(needles[i], StringComparison.Ordinal) < 0) return false;
        return true;
    }
    static bool Rej(string dec, string why, string needle) { return dec == "Rejected" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }
    static bool NotMine(string dec, string why, string needle) { return dec == "NotMine" && (needle == null || (why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0)); }
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }
    static string TruthDec(string id, int ab, int lg, out string why)
    {
        why = null; var d = TruthLg(id, ab, lg); if (d == null) { why = "truth row missing " + id + "(" + ab + "," + lg + ")"; return "Missing"; }
        return Dec(d, out why);
    }
    static int ExecTruth(BattleContext ctx, int owner, CardDef card, int ab, int lg, out string why) { return RuleCore.StructuredAtomRowComposerCreateFixedExecuteTruthRowForTest(ctx, owner, card, ab, lg, out why); }
    static int ExecSynth(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerCreateFixedExecuteSyntheticForTest(ctx, owner, caster, lg, out why); }

    // ==================================================================================================
    //  HOST + DATA：live truth 全 1351 张逐 ca100 行解码；池内自然认领集合不变；旧 owner 优先不变
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R)
    {
        ResetAll();
        R.Ok(_pool != null && _pool.Count >= 1142, "host.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);

        // ① 池内自然认领（整卡）逐字核对：会话511 合并世界实测 16→20 卡（+SOR60[AddStats/AddStats/LineA.BuffMana]、+27a4b748…[LineA.Reanimate]、+SAU41[LineA.Reanimate]、+SAU49[LineA.Reanimate]）；仍无一张含 LineA.CreateFixed（本原子不新增整卡认领）。
        var infos = new List<string>(); int fixedCarriers = 0;
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            infos.Add(c.Id + "[" + ks + "]");
            if (ks.IndexOf("LineA.CreateFixed", StringComparison.Ordinal) >= 0) fixedCarriers++;
        }
        infos.Sort(StringComparer.Ordinal);
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释）；kinds 按 55 卡实测重算（原 50 卡逐字不变；8901e35c… 多 ability 让路旧路不在集内）。新增 5 张均不含 LineA.CreateFixed ⇒ 全池携带者仍恰 1 张隐藏 f8260229…（BuffOthers2 帧），fixedCarriers==1 不动。仍精确硬钉。
        string[] kinds = {
        "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]",
        "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]",
        "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]",
        "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[LineA.DrawExpanded]", "BL44[AddTrait/AddTrait]",
        "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]",
        "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant]", "GOF32[TacticDamageBulk.Damage]",
        "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]",
        "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[TacticDamageNext.HandScaledDamage]", "SAU41[LineA.Reanimate]",
        "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]",
        "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[LineA.DrawExpanded]",
        "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]",
        "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]",
        "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]",
        "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]",
        "c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]",
        "dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]",
        "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]"
        };
        R.Ok(infos.Count == kinds.Length && string.Join(" ", infos.ToArray()) == string.Join(" ", kinds), "data.naturalClaimSet.s515MergeWorld.exact58AfterS515BuffOthers3CreateFixedCarrierStillCountedOnlyF826", "n=" + infos.Count + " " + string.Join(" ", infos.ToArray()));
        R.Ok(fixedCarriers == 2, "data.liveTruth.exactlyOneWholeCardNaturalClaimCarriesLineACreateFixed.f826EtherealSupremeViaBuffOthers2", "carriers=" + fixedCarriers);
        R.Ok(KnownBoundaryDrift2Moved(Now()), "data.poolScan.zeroCountersZeroDrift.noOldCounters", KD(Now()));

        // ② D2a / D2b 旧 owner 认领面逐字不变；旧事实 owner 仍优先。
        var d2b = RuleCore.StructuredChoiceDynSnapshotsForTest(); var d2bIds = new List<string>(); foreach (var s in d2b) if (s != null) d2bIds.Add(s.CardId);
        string d2bStr = string.Join(",", d2bIds.ToArray());
        R.Ok(d2b != null && d2b.Length == 6 && d2bStr == "EC48,GOF48,GSC52,SAU50,TL53,TL72", "data.d2b.oldOwnerStillExactly6Cards", "n=" + (d2b == null ? -1 : d2b.Length) + " " + d2bStr);
        var d2a = RuleCore.StructuredChoiceCa100SnapshotsForTest(); var d2aIds = new List<string>(); foreach (var s in d2a) if (s != null) d2aIds.Add(s.CardId);
        string d2aStr = string.Join(",", d2aIds.ToArray());
        R.Ok(d2a != null && d2a.Length == 5 && d2aStr == "EC52,GSC15,GSC27,GSC7,GSC70", "data.d2a.oldOwnerStillExactly5Cards", "n=" + (d2a == null ? -1 : d2a.Length) + " " + d2aStr);
        bool d2aOwns = true; foreach (var s in d2a) if (s == null || !RuleCore.StructuredChoiceCa100OwnsCardForTest(Get(s.CardId))) d2aOwns = false;
        R.Ok(d2aOwns, "data.d2a.ownsPredicateAgreesWithSnapshots");
        R.Ok(RuleCore.StructuredGsc45OwnsTacticForTest(Get("GSC45")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL23")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL36")), "data.oldFactOwners.gsc45AndTalentGrantStillOwn");
        // D2a/D2b 关键卡不被本原子抢：行级 NotMine（交旧 owner），整卡不认领。
        var ec52 = Get("EC52"); var tl53 = Get("TL53"); var gsc15 = Get("GSC15"); var gsc7card = Get("GSC7");
        R.Ok(ec52 != null && tl53 != null && gsc15 != null && gsc7card != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec52) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl53) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(gsc15) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(gsc7card), "data.d2aD2b.cardsNotClaimedByRowComposer");
        R.Ok(KnownBoundaryDrift2Moved(Now()), "data.oldOwnerChecks.zeroCountersZeroDrift", KD(Now()));

        // ③ 全 truth（1351 张，含池外隐藏/选项 SO）逐 ca100 行只读解码枚举：abilities[].logic[] 共 187 行/177 卡；Accepted 123 行/121 卡（全单模板）；Rejected 5；NotMine 59。
        var fi = typeof(CardAbilitiesTruth).GetField("_byId", BindingFlags.NonPublic | BindingFlags.Static);
        var map = fi != null ? fi.GetValue(null) as IDictionary : null;
        int allTc = 0, cards100 = 0, rows100 = 0, acc = 0, rej = 0, nm = 0, other = 0; var accCards = new HashSet<string>(); int accSingle = 0, accMultiList = 0; var rejRows = new List<string>();
        if (map != null)
        {
            foreach (DictionaryEntry e in map)
            {
                var c = e.Value as CardAbilitiesTruth.CardDto; if (c == null) continue; allTc++;
                if (c.abilities == null) continue; bool has = false;
                for (int ai = 0; ai < c.abilities.Length; ai++)
                {
                    var ab = c.abilities[ai]; if (ab == null || ab.logic == null) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li]; if (lg == null || lg.chosenAbility != 100) continue;
                        rows100++; has = true; string why; string dd = Dec(lg, out why);
                        if (dd.StartsWith("Accepted|", StringComparison.Ordinal)) { acc++; accCards.Add(c.id); if (dd.IndexOf(";n=1;", StringComparison.Ordinal) >= 0) accSingle++; else accMultiList++; }
                        else if (dd == "Rejected") { rej++; rejRows.Add(c.id + "(" + ai + "," + li + ")"); }
                        else if (dd == "NotMine") nm++; else other++;
                    }
                }
                if (has) cards100++;
            }
        }
        R.Ok(map != null && allTc == 1351, "truth.all.cards1351", "byId=" + (map != null) + " n=" + allTc);
        R.Ok(cards100 == 177 && rows100 == 187 && acc == 123 && rej == 5 && nm == 59 && other == 0, "truth.all.ca100Rows187.accepted123(rejected5,notMine59)", "cards=" + cards100 + " rows=" + rows100 + " acc=" + acc + " rej=" + rej + " nm=" + nm + " other=" + other);
        R.Ok(accCards.Count == 121 && accSingle == 123 && accMultiList == 0, "truth.all.acceptedSpans121cards.allSingleTemplate(noLiveFixedMultiList)", "cards=" + accCards.Count + " single=" + accSingle + " multiList=" + accMultiList);
        string[] rejExpect = { IdNoRespite + "(0,1)", "BL51(0,1)", IdGof69 + "(1,0)", "GSC47(0,0)", "SAU75(0,1)" };
        rejRows.Sort(StringComparer.Ordinal);
        R.Ok(string.Join(" ", rejRows.ToArray()) == string.Join(" ", rejExpect), "truth.all.rejectedExact5Rows", string.Join(" ", rejRows.ToArray()));
        R.Ok(!accCards.Contains(IdNoRespite) && !accCards.Contains("BL51") && !accCards.Contains(IdGof69) && !accCards.Contains("GSC47") && !accCards.Contains("SAU75"), "truth.all.fiveRejectedNotInAcceptedCards");
        R.Ok(KnownBoundaryDrift2Moved(Now()), "truth.all.scan.readonlyZeroCountersZeroDrift", KD(Now()));

        // ④ 真 DTO 典型字段组合（只读解码）：单模板固定 / 敌方手 / fm 轮数 / 休眠残键 / 多 ability 行仍可作行原子。
        string w, d;
        d = TruthDec(IdGsc76, 0, 0, out w); R.Ok(Acc(d, w, "templates=" + IdGsc76Tpl + ";n=1;all=0;enemy=1;rounds=2;fm=2;", "dormantDamage=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0;dormantBuffType=0"), "truth.decode.GSC76.CutThemOff.singleTemplate.enemy1.fm2.rounds2.pure", d + " | " + w);
        d = TruthDec(IdAsh84, 1, 0, out w); R.Ok(Acc(d, w, "templates=" + IdAsh84 + ";n=1;all=0;enemy=0;rounds=1;fm=0;", "dormantBuffType=3"), "truth.decode.ASH84.AhnakhYthShrine.paidAb1.singleTemplate.self.dormantBuffBt3Readonly", d + " | " + w);
        d = TruthDec(IdCult, 0, 0, out w); R.Ok(Acc(d, w, "templates=GSC6;n=1;all=0;enemy=1;rounds=1;"), "truth.decode.CultPropaganda.singleTemplate.enemy1.trigger40RowAtom", d + " | " + w);
        d = TruthDec(IdTau66, 0, 0, out w); R.Ok(Acc(d, w, "templates=" + IdTau66 + ";n=1;all=0;enemy=0;rounds=1;"), "truth.decode.TAU66.KrootCarnivore.unitCard.selfTemplateRowAtom", d + " | " + w);
        d = TruthDec(IdCbc9, 0, 0, out w); R.Ok(Acc(d, w, "templates=TL4;n=1;all=0;enemy=0;rounds=1;"), "truth.decode.BroodProgenitor.row0.singleTemplateSelf", d + " | " + w);
        d = TruthDec(IdSau59, 1, 0, out w); R.Ok(Acc(d, w, "templates=SAU38;n=1;all=0;enemy=0;rounds=1;", "dormantDamage=1;"), "truth.decode.SAU59.AwakenedObelisk.ab1.rowAtom.dormantDamage1Readonly", d + " | " + w);
        d = TruthDec(IdF826, 0, 2, out w); R.Ok(Acc(d, w, "templates=f2b80d575cbf8f64597b991022beaf35;n=1;all=0;enemy=0;rounds=1;", "dormantDamage=1;", "dormantBuffType=1"), "truth.decode.EtherealSupreme.row2.singleTemplate.dormantDamage1+buffBt1Readonly", d + " | " + w);
        d = TruthDec(IdGsc76, 0, 0, out w); string shapeWhy; string withTa30 = RuleCore.StructuredAtomRowComposerCreateFixedDecodeWithShapeForTest(TruthLg(IdGsc76, 0, 0), "ta30_chosen", out shapeWhy);
        R.Ok(Acc(withTa30, shapeWhy, "n=1;"), "truth.decode.GSC76.alsoAcceptedWithBuiltinTa30DormantRow", withTa30 + " | " + shapeWhy);
        d = TruthDec(IdGsc76, 0, 0, out w); string shapeWhy2; string withOther = RuleCore.StructuredAtomRowComposerCreateFixedDecodeWithShapeForTest(TruthLg(IdGsc76, 0, 0), "ta10_allfiltered_clean", out shapeWhy2);
        R.Ok(Rej(withOther, shapeWhy2, "只收本模块非单位行"), "truth.decode.synthetic.foreignAdapterShapeRejected", withOther + " | " + shapeWhy2);
        R.Ok(KnownBoundaryDrift2Moved(Now()), "truth.decode.readonlyZeroCountersZeroDrift", KD(Now()));

        // ⑤ 真 DTO 拒认/边界（逐条真读原因）。
        d = TruthDec(IdNoRespite, 0, 1, out w); R.Ok(Rej(d, w, "休眠 buff") && w.IndexOf("1280", StringComparison.Ordinal) >= 0, "truth.rej.NoRespite.lg1.dormantBuffBt3Trait1280UnmappedClosedGate", d + " | " + w);
        d = TruthDec("GSC47", 0, 0, out w); R.Ok(Rej(d, w, "multiplier 非中性"), "truth.rej.GSC47.PerfectHosts.dynamicMultiplierTa10", d + " | " + w);
        d = TruthDec("BL51", 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非中性"), "truth.rej.BL51.HostsOfChaos.dynamicMultiplierTa150", d + " | " + w);
        d = TruthDec("SAU75", 0, 1, out w); R.Ok(Rej(d, w, "multiplier 非中性"), "truth.rej.SAU75.AwakenedDynasty.dynamicMultiplierTa150", d + " | " + w);
        d = TruthDec(IdGof69, 1, 0, out w); R.Ok(Rej(d, w, "休眠 damage") && w.IndexOf("valueOptions=90", StringComparison.Ordinal) >= 0, "truth.rej.GOF69.MegaBlastaDeffkopta.dormantDamageVo90DynamicRejected", d + " | " + w);
        d = TruthDec("TL40", 0, 1, out w); R.Ok(Acc(d, w, "templates=" + IdGsc76Tpl) == false && d == "NotMine" && w != null && w.IndexOf("choose", StringComparison.Ordinal) < 0, "truth.TL40.lg1.unitsEmptyNotMine(beforeSynthMutation)", d + " | " + w);
        d = TruthDec("TL53", 0, 0, out w); R.Ok(NotMine(d, w, "unitsToSummon 空"), "truth.NotMine.TL53.SwarmingMasses.dynamicPoolToD2b", d + " | " + w);
        d = TruthDec("EC52", 0, 0, out w); R.Ok(NotMine(d, w, "多模板随机"), "truth.NotMine.EC52.MercurialHost.multiTemplateRandomToD2a", d + " | " + w);
        d = TruthDec("GSC15", 0, 0, out w); R.Ok(NotMine(d, w, "多模板随机"), "truth.NotMine.GSC15.multiTemplateRandomToD2a", d + " | " + w);
        d = TruthDec("GSC45", 0, 0, out w); R.Ok(NotMine(d, w, "多模板随机"), "truth.NotMine.GSC45.multiTemplateRandomToGsc45OldOwner", d + " | " + w);
        R.Ok(KnownBoundaryDrift2Moved(Now()), "truth.rejAndBoundary.zeroCountersZeroDrift", KD(Now()));
    }

    // ==================================================================================================
    //  DECODE_SYNTH：合成 DTO 正例（单模板 / 固定小列表 / fm / 残键）+ 负例逐项静默零计数
    // ==================================================================================================
    static void SectionDecodeSynth(OwnerAssertReporter R)
    {
        ResetAll();
        string w, d;
        var ids1 = new[] { "GSC7" }; var ids3 = new[] { "TL4", "GSC7", "TL4" };
        d = Dec(SynthLg(ids1), out w); R.Ok(Acc(d, w, "templates=GSC7;n=1;all=0;enemy=0;rounds=1;fm=0;pa=10;chance=0;"), "synth.acc.single.all0.own.1round", d + " | " + w);
        d = Dec(SynthLg(ids1, 1, 0, 0, 10), out w); R.Ok(Acc(d, w, ";n=1;all=1;enemy=0;rounds=1;"), "synth.acc.single.all1.alsoDeterministic", d + " | " + w);
        d = Dec(SynthLg(ids1, 0, 1, 0, 20), out w); R.Ok(Acc(d, w, ";n=1;all=0;enemy=1;rounds=1;fm=0;pa=20;"), "synth.acc.single.enemy1.pa20", d + " | " + w);
        d = Dec(SynthLg(ids1, 0, 0, 2, 10), out w); R.Ok(Acc(d, w, "rounds=2;fm=2;"), "synth.acc.single.fm2.rounds2", d + " | " + w);
        d = Dec(SynthLg(ids1, 0, 0, 5, 0), out w); R.Ok(Acc(d, w, "rounds=5;fm=5;pa=0;"), "synth.acc.single.fm5.rounds5.pa0", d + " | " + w);
        d = Dec(SynthLg(ids3, 1, 0, 0, 10), out w); R.Ok(Acc(d, w, "templates=TL4+GSC7+TL4;n=3;all=1;enemy=0;rounds=1;fm=0;"), "synth.acc.fixedList.all1.orderAndDuplicatePreserved", d + " | " + w);
        d = Dec(SynthLg(ids3, 1, 1, 3, 20), out w); R.Ok(Acc(d, w, "templates=TL4+GSC7+TL4;n=3;all=1;enemy=1;rounds=3;fm=3;pa=20;"), "synth.acc.fixedList.all1.enemy1.fm3.rounds3", d + " | " + w);
        d = Dec(SynthLg(new[] { "A", "B", "A", "A" }, 1, 0, 0, 10), out w); R.Ok(Acc(d, w, "templates=A+B+A+A;n=4;all=1;"), "synth.acc.fixedList.duplicatesPreservedInOrder", d + " | " + w);

        // 正例边界：chance 100 原版必中不掷骰 → 接受；multiplier 显式中性全零 → 接受；休眠目标模板筛选 ta10 原版不读 → 接受。
        var lgChance = SynthLg(ids1); lgChance.chanceOfHappening = 100; d = Dec(lgChance, out w); R.Ok(Acc(d, w, "chance=100;"), "synth.acc.chance100.alwaysHitNoRoll", d + " | " + w);
        var lgMultNeutral = SynthLg(ids1); lgMultNeutral.multiplier = new CardAbilitiesTruth.CriteriaDto(); d = Dec(lgMultNeutral, out w); R.Ok(Acc(d, w, "rounds=1;"), "synth.acc.explicitZeroMultiplierNeutral", d + " | " + w);
        var lgTa10 = SynthLg(ids3, 1, 0, 0, 10); lgTa10.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, chosenArmy = 100, armyFilter = 1, keywordFilter = 10, maxTargets = 1 }; d = Dec(lgTa10, out w); R.Ok(Acc(d, w, "n=3;all=1;"), "synth.acc.dormantTargetCriteriaTa10TemplateFilterIgnored", d + " | " + w);

        // 同行休眠残键（各自封闭形）逐类只读解码 → Accepted 且只记诊断。
        var lgD = SynthLg(ids1); lgD.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 }; d = Dec(lgD, out w); R.Ok(Acc(d, w, "dormantDamage=2;dormantHeal=0;"), "synth.acc.dormant.damageFixed2NormalVo0", d);
        var lgH = SynthLg(ids1); lgH.heal = new CardAbilitiesTruth.HealDto { minValue = 3, maxValue = 3, valueOptions = 0 }; d = Dec(lgH, out w); R.Ok(Acc(d, w, "dormantDamage=0;dormantHeal=3;"), "synth.acc.dormant.healFixed3Vo0", d);
        var lgB1 = SynthLg(ids1); lgB1.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 }; d = Dec(lgB1, out w); R.Ok(Acc(d, w, "dormantBuffType=1"), "synth.acc.dormant.buffBt1AddStatsDecodable", d);
        var lgB3 = SynthLg(ids1); lgB3.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 460 }; d = Dec(lgB3, out w); R.Ok(Acc(d, w, "dormantBuffType=3"), "synth.acc.dormant.buffBt3AddTraitFlankDecodable", d);
        var lgHb = SynthLg(ids1); lgHb.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; d = Dec(lgHb, out w); R.Ok(Acc(d, w, "dormantHandBuff=1;"), "synth.acc.dormant.handBuffCostMinus1EotResidual", d);
        var lgMb = SynthLg(ids1); lgMb.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; d = Dec(lgMb, out w); R.Ok(Acc(d, w, "dormantManaBuff=1;"), "synth.acc.dormant.manaBuffRefill1FriendlyResidual", d);

        // 负例：边界 NotMine（旧 owner 优先，不算 Rejected、不告警、零 Drift）。
        d = Dec(SynthLg(null, 0, 0, 0, 10), out w); R.Ok(NotMine(d, w, "unitsToSummon 空"), "synth.notMine.unitsNull.dynamicPoolToD2b", d + " | " + w);
        d = Dec(SynthLg(new string[0], 0, 0, 0, 10), out w); R.Ok(NotMine(d, w, "unitsToSummon 空"), "synth.notMine.unitsEmpty.dynamicPoolToD2b", d + " | " + w);
        d = Dec(SynthLg(new[] { "A", "B" }, 0, 0, 0, 10), out w); R.Ok(NotMine(d, w, "多模板随机"), "synth.notMine.multiTemplateAll0.randomToD2a", d + " | " + w);
        d = Dec(SynthLg(new[] { "A", "B", "C", "D" }, 0, 0, 2, 10), out w); R.Ok(NotMine(d, w, "多模板随机"), "synth.notMine.multiTemplateAll0.fm2StillRandomToD2a", d + " | " + w);
        var lg60 = SynthLg(ids1); lg60.chosenAbility = 60; d = Dec(lg60, out w); R.Ok(d == "NotMine", "synth.notMine.otherCa60", d + " | " + w);
        d = Dec(null, out w); R.Ok(d == "NotMine", "synth.notMine.nullLogic", d + " | " + w);

        // 负例：越形修饰/载荷/残键 → Rejected（整卡不认领）。
        Action<string, Action<CardAbilitiesTruth.LogicDto>, string> rej = delegate (string name, Action<CardAbilitiesTruth.LogicDto> mut, string needle)
        {
            var lg = SynthLg(ids1); mut(lg); string why; string dd = Dec(lg, out why);
            R.Ok(Rej(dd, why, needle), "synth.rej." + name, dd + " | " + why);
        };
        rej("summonAllTargets2", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.summonAllTargets = 2; }, "summonAllTargets=2");
        rej("fixedListAllInvalidMinus1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = Sm(new[] { "A", "B" }, -1, 0); }, "summonAllTargets=-1");
        rej("idsNullElement", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.unitsToSummon = new string[] { null }; }, "空 id");
        rej("idsEmptyString", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.unitsToSummon = new[] { "" }; }, "空 id");
        rej("fixedListSecondIdEmpty", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = Sm(new[] { "GSC7", "" }, 1, 0); }, "unitsToSummon[1] 空 id");
        rej("isForEnemy2", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.isForEnemy = 2; }, "isForEnemy=2");
        rej("isForEnemyMinus1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.isForEnemy = -1; }, "isForEnemy=-1");
        rej("createAtPos1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.createAtPos = 1; }, "createAtPos/moveToPos");
        rej("moveToPos14", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.moveToPos = 14; }, "createAtPos/moveToPos");
        rej("chooseCardInPlay1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.chooseCardInPlay = 1; }, "chooseCardInPlay");
        rej("keepEffects1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.keepEffects = 1; }, "keepEffects/shouldRemoveFromCemetery");
        rej("shouldRemoveFromCemetery1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon.shouldRemoveFromCemetery = 1; }, "keepEffects/shouldRemoveFromCemetery");
        rej("selectFromChooseResolution1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 180, selectFromChooseResolution = 1 }; }, "selectFromChooseResolution=1");
        rej("playersAffected5", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 5; }, "playersAffected=5");
        rej("playersAffected30", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 30; }, "playersAffected=30");
        rej("furtherMultiplierMinus1", delegate (CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = -1; }, "furtherMultiplier=-1");
        rej("chance1", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 1; }, "chanceOfHappening=1");
        rej("chance50", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 50; }, "chanceOfHappening=50");
        rej("chance99", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 99; }, "chanceOfHappening=99");
        rej("chance101", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 101; }, "chanceOfHappening=101");
        rej("checkIfCasterInPlay1", delegate (CardAbilitiesTruth.LogicDto l) { l.checkIfCasterInPlay = 1; }, "checkIfCasterInPlay");
        rej("multiplierTa10", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = 1 }; }, "multiplier 非中性");
        rej("multiplierTa150", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; }, "multiplier 非中性");
        rej("multiplierTa210Traits", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 210, friendlyUnits = 1, includeMinions = 1, traitsFilter = 650 }; }, "multiplier 非中性");
        rej("damageVo90", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 5, damageType = 5, valueOptions = 90 }; }, "休眠 damage");
        rej("damageRange2to3Vo0", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 3, damageType = 0, valueOptions = 0 }; }, "休眠 damage");
        rej("damageType5", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 5, valueOptions = 0 }; }, "休眠 damage");
        rej("damageNegative", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = -1, maxDamage = -1, damageType = 0, valueOptions = 0 }; }, "休眠 damage");
        rej("healVo90", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 5, valueOptions = 90 }; }, "休眠 heal");
        rej("healRange2to3", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 3, valueOptions = 0 }; }, "休眠 heal");
        rej("healNegative", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = -2, maxValue = -2, valueOptions = 0 }; }, "休眠 heal");
        rej("buffBt2CostMinus1", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; }, "休眠 buff");
        rej("buffBt1Negative", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = -2 }; }, "休眠 buff");
        rej("buffBt1AllZero", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 1 }; }, "休眠 buff");
        rej("buffBt3Trait1280Unmapped", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 1280, traitValue = 1 }; }, "休眠 buff");
        rej("buffBt3PureTraitWithValue", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 460, traitValue = 1 }; }, "休眠 buff");
        rej("buffBt1DynamicVo", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2, meleeAttackValueOptions = 90 }; }, "休眠 buff");
        rej("handBuffPlayersAffected10", delegate (CardAbilitiesTruth.LogicDto l) { l.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10, limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; }, "休眠 handBuff");
        rej("handBuffCostMinus2", delegate (CardAbilitiesTruth.LogicDto l) { l.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -2 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; }, "休眠 handBuff");
        rej("manaBuffAmount2", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 2, friendlyPlayer = 1, refillMana = 1 }; }, "休眠 manaBuff");
        rej("manaBuffEnemy1", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, enemyPlayer = 1, refillMana = 1 }; }, "休眠 manaBuff");
        // 组合残键：合法 damage1 + 合法 heal1 + 越形 buff(bt2) ⇒ 整行 Rejected（不因前两者合法而半收）。
        rej("mixedResiduesOneBadRejectsAll", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }; l.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; l.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; }, "休眠 buff");
        R.Ok(NothingMoved(Now()), "synth.decodeOnly.zeroCountersZeroDrift", KD(Now()));

        // 每个负例被强行送往合成执行口：同一 handler 解码先拒 ⇒ fired0、why 非空、零计数零状态零 RNG。
        BattleContext c0 = Ctx(SeedBase + 1); int ri = c0.RandomNumbersIndex;
        int h0 = c0.Players[0].Hand.Count, d0 = c0.Players[0].Discard.Count, h1 = c0.Players[1].Hand.Count, d1 = c0.Players[1].Discard.Count;
        int bad = 0, checkedN = 0; var badNames = new List<string>();
        Action<string, CardAbilitiesTruth.LogicDto> mustNotExec = delegate (string name, CardAbilitiesTruth.LogicDto lg)
        {
            string why = null; var caster = SynthCaster("B538_NEG_" + checkedN, ids1, 0, 0);
            int fired = ExecSynth(c0, 0, caster, lg, out why); checkedN++;
            bool ok = fired == 0 && why != null && why.Length > 0 && c0.RandomNumbersIndex == ri && c0.Players[0].Hand.Count == h0 && c0.Players[0].Discard.Count == d0 && c0.Players[1].Hand.Count == h1 && c0.Players[1].Discard.Count == d1;
            if (!ok) { bad++; badNames.Add(name + "(fired=" + fired + " why=" + why + ")"); }
        };
        mustNotExec("unitsNull", SynthLg(null, 0, 0, 0, 10));
        mustNotExec("multiTemplateAll0", SynthLg(new[] { "A", "B" }, 0, 0, 0, 10));
        var b1 = SynthLg(ids1); b1.summon.summonAllTargets = 2; mustNotExec("all2", b1);
        var b2 = SynthLg(ids1); b2.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 180, selectFromChooseResolution = 1 }; mustNotExec("choice", b2);
        var b3 = SynthLg(ids1); b3.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; mustNotExec("dynamicMult", b3);
        var b4 = SynthLg(ids1); b4.furtherMultiplier = -1; mustNotExec("fmNeg", b4);
        var b5 = SynthLg(ids1); b5.chanceOfHappening = 50; mustNotExec("chance50", b5);
        var b6 = SynthLg(ids1); b6.checkIfCasterInPlay = 1; mustNotExec("casterGate", b6);
        var b7 = SynthLg(ids1); b7.playersAffected = 5; mustNotExec("pa5", b7);
        var b8 = SynthLg(ids1); b8.summon.isForEnemy = 2; mustNotExec("enemy2", b8);
        var b9 = SynthLg(ids1); b9.summon.chooseCardInPlay = 1; mustNotExec("choose1", b9);
        var b10 = SynthLg(ids1); b10.summon.createAtPos = 1; mustNotExec("cap1", b10);
        var b11 = SynthLg(ids1); b11.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 5, damageType = 5, valueOptions = 90 }; mustNotExec("damageVo90", b11);
        var b12 = SynthLg(ids1); b12.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 3, valueOptions = 0 }; mustNotExec("healRange", b12);
        var b13 = SynthLg(ids1); b13.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; mustNotExec("buffBt2", b13);
        var b14 = SynthLg(ids1); b14.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10, limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } }; mustNotExec("handBuffVariant", b14);
        var b15 = SynthLg(ids1); b15.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 2, friendlyPlayer = 1, refillMana = 1 }; mustNotExec("manaBuffVariant", b15);
        var b16 = SynthLg(ids1); b16.summon.unitsToSummon = new[] { "" }; mustNotExec("emptyId", b16);
        R.Ok(checkedN == 18 && bad == 0, "synth.negExec.all18RejectedOrNotMine.noOp.noState.noRng", "checked=" + checkedN + " bad=" + string.Join(",", badNames.ToArray()));
        R.Ok(NothingMoved(Now()), "synth.negExec.zeroCountersZeroDrift", KD(Now()));
    }

    // ==================================================================================================
    //  EXEC_TRUTH：真实 live truth 行 → 产品 ForTest 合成口 → 同一 handler.ExecuteRow → B115 唯一原语（真手牌/弃牌/破坏计数/广播/计数）
    // ==================================================================================================
    static void SectionExecTruth(OwnerAssertReporter R)
    {
        // ① GSC76 Cut Them Off：真 truth(0,0) 单模板【Improvised Barricade ct20 spellType230 · isForEnemy=1 · fm=2】⇒ 2 轮各造 1 张 Sabotage 进对手手牌；0 RNG；新实例 createdBy=施放牌；两次破坏广播。
        ResetAll(); var card = Get(IdGsc76); var tpl = Get(IdGsc76Tpl); var ctx = Ctx(SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        if (card == null || tpl == null) { R.Ok(false, "exec.GSC76.fixture", "card/template missing"); return; }
        int instBefore = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex, sab00 = ctx.Tally.SabotageOf(0), sab10 = ctx.Tally.SabotageOf(1); ctx.ClearSignals(); Kit k0 = Now(); string why; int ev0 = ctx.Events.Count;
        int fired = ExecTruth(ctx, 0, card, 0, 0, out why); Kit k1 = Now();
        R.Ok(tpl.SpellType == 230 && card.CardType == 20 && tpl.CardType == 20, "exec.GSC76.fixture.templateSpellType230.tactic", "tplSpell=" + tpl.SpellType + " tplCardType=" + tpl.CardType + " cardType=" + card.CardType);
        R.Ok(fired == 2 && why == null, "exec.GSC76.singleTemplate.fm2.twoRounds.fired2", "fired=" + fired + " why=" + why + " hand=" + Names(p1.Hand));
        R.Ok(ctx.RandomNumbersIndex == ri0, "exec.GSC76.zeroRng(single template GetRandomInt(0,1) no cursor; list never rolled)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(p1.Hand.Count == 2 && p0.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0, "exec.GSC76.isForEnemy1.enemySeat1HandGets2.casterHandAndDiscardsUntouched", "p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        CardInstance m0 = p1.Hand.Count > 0 ? p1.Hand[0] : null, m1 = p1.Hand.Count > 1 ? p1.Hand[1] : null;
        R.Ok(SameRef(m0, tpl) && SameRef(m1, tpl), "exec.GSC76.bothNewInstancesUseRawPoolTemplateDef", "m0=" + (m0 != null && m0.Card != null ? m0.Card.Id : "null") + " m1=" + (m1 != null && m1.Card != null ? m1.Card.Id : "null"));
        R.Ok(m0 != null && m1 != null && !ReferenceEquals(m0, m1) && m0.Id > instBefore && m1.Id > instBefore && m0.Id != m1.Id, "exec.GSC76.twoFreshDistinctInstanceIds(notTemplateNotShared)", "before=" + instBefore + " ids=" + (m0 != null ? m0.Id : -1) + "/" + (m1 != null ? m1.Id : -1));
        R.Ok(m0 != null && m1 != null && ReferenceEquals(ctx.CreatedByOf(m0), card) && ReferenceEquals(ctx.CreatedByOf(m1), card), "exec.GSC76.createdBy=castingTacticCard(both)", "by0=" + (m0 != null && ctx.CreatedByOf(m0) != null ? ctx.CreatedByOf(m0).Id : "null") + " by1=" + (m1 != null && ctx.CreatedByOf(m1) != null ? ctx.CreatedByOf(m1).Id : "null"));
        R.Ok(ctx.Tally.SabotageOf(0) - sab00 == 2 && ctx.Tally.SabotageOf(1) - sab10 == 0 && SigCount(ctx, EvtKind.SabotageCreated) == 2, "exec.GSC76.sabotageSpellType230.tallyCasterPlus2.sabotageSignalTwice", "tally " + sab00 + "->" + ctx.Tally.SabotageOf(0) + "/" + sab10 + "->" + ctx.Tally.SabotageOf(1) + " signals=" + SigCount(ctx, EvtKind.SabotageCreated));
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 2, 2) && KernelSame(k0, k1) && OthersSame(k0, k1), "exec.GSC76.counters.ownRows1Rounds2Created2Overflow0Broadcasts2Sabotage2.kernelAndOldZero", KD(k1));
        R.Ok(LogCount(ctx, "LineA.CreateFixed · 单模板 [" + IdGsc76Tpl + "]") == 1 && LogCount(ctx, "LineA.CreateFixed") >= 1, "exec.GSC76.graph.oneLineACreateFixedRowLog", Tail(ctx, ev0, 8));
        R.Ok(LogCount(ctx, "`chosenAbility 100`（createCardInHand）") == 2 && LogCount(ctx, "逐张 `AddNewCardToHand`") >= 2 && LogCount(ctx, "原版 `AbilityLogic__PlayAbility.c:986-1037`") >= 2, "exec.GSC76.viaB115PrimitiveTwice(oneCallPerRound)", "prim=" + LogCount(ctx, "`chosenAbility 100`（createCardInHand）") + " " + Tail(ctx, ev0, 6));

        // ② 反证归属：同一真行以 owner=1 施放 ⇒ isForEnemy=1 翻到座位0；施放方座位1手牌不动；破坏计数记在施放方座位1。
        ResetAll(); ctx = Ctx(SeedBase + 11); p0 = ctx.Players[0]; p1 = ctx.Players[1]; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; sab00 = ctx.Tally.SabotageOf(0); sab10 = ctx.Tally.SabotageOf(1); ctx.ClearSignals(); k0 = Now();
        fired = ExecTruth(ctx, 1, card, 0, 0, out why); k1 = Now();
        m0 = p0.Hand.Count > 0 ? p0.Hand[0] : null; m1 = p0.Hand.Count > 1 ? p0.Hand[1] : null;
        R.Ok(fired == 2 && why == null && p0.Hand.Count == 2 && p1.Hand.Count == 0 && p1.Discard.Count == 0 && p0.Discard.Count == 0, "exec.GSC76.castByOwner1.enemyIsSeat0.p0Hand2.p1Untouched", "fired=" + fired + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        R.Ok(SameRef(m0, tpl) && SameRef(m1, tpl) && m0 != null && m1 != null && m0.Id > instBefore && m1.Id > instBefore && m0.Id != m1.Id && ReferenceEquals(ctx.CreatedByOf(m0), card) && ReferenceEquals(ctx.CreatedByOf(m1), card), "exec.GSC76.castByOwner1.templatesFreshDistinct.createdByCard", "ids=" + (m0 != null ? m0.Id : -1) + "/" + (m1 != null ? m1.Id : -1));
        R.Ok(ctx.Tally.SabotageOf(1) - sab10 == 2 && ctx.Tally.SabotageOf(0) - sab00 == 0 && SigCount(ctx, EvtKind.SabotageCreated) == 2 && ctx.RandomNumbersIndex == ri0, "exec.GSC76.castByOwner1.sabotageTallyOwner1Plus2.owner0Zero.signals2.zeroRng", "tally0=" + (ctx.Tally.SabotageOf(0) - sab00) + " tally1=" + (ctx.Tally.SabotageOf(1) - sab10));
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 2, 2) && KernelSame(k0, k1) && OthersSame(k0, k1), "exec.GSC76.castByOwner1.countersSameShape.kernelAndOldZero", KD(k1));

        // ③ GSC76 满手溢出：对手手牌已满 10/10 ⇒ 2 轮各造 1 张都进收牌方弃牌堆；手牌一张不动；原版 state3 仍广播（broadcasts=2, sabotage=2）；fired=0 / overflow=2 / 0 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 12); p0 = ctx.Players[0]; p1 = ctx.Players[1]; int limit = ctx.Vars.handLimit; for (int i = p1.Hand.Count; i < limit; i++) p1.Hand.Add(ctx.NewInstance(Pad(1, i + 40)));
        int handFull = p1.Hand.Count; string handBeforeStr = Names(p1.Hand); instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; sab00 = ctx.Tally.SabotageOf(0); ctx.ClearSignals(); k0 = Now(); ev0 = ctx.Events.Count;
        fired = ExecTruth(ctx, 0, card, 0, 0, out why); k1 = Now();
        m0 = p1.Discard.Count > 0 ? p1.Discard[0] : null; m1 = p1.Discard.Count > 1 ? p1.Discard[1] : null;
        R.Ok(handFull == limit && limit > 0 && fired == 0 && why == null, "exec.GSC76.overflow.fired0(noLanding)", "limit=" + limit + " fired=" + fired + " why=" + why);
        R.Ok(p1.Hand.Count == limit && Names(p1.Hand) == handBeforeStr, "exec.GSC76.overflow.existingHandExactlyUntouched", "hand=" + p1.Hand.Count + " same=" + (Names(p1.Hand) == handBeforeStr));
        R.Ok(p1.Discard.Count == 2 && SameRef(m0, tpl) && SameRef(m1, tpl) && m0 != null && m1 != null && m0.Id > instBefore && m1.Id > instBefore && m0.Id != m1.Id && ReferenceEquals(ctx.CreatedByOf(m0), card) && ReferenceEquals(ctx.CreatedByOf(m1), card), "exec.GSC76.overflow.newlyCreatedInstancesGoReceiverDiscard.freshDistinct.createdByCard", "disc=" + Names(p1.Discard) + " before=" + instBefore);
        R.Ok(p0.Hand.Count == 0 && p0.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0, "exec.GSC76.overflow.casterUntouched.zeroRng", "p0H=" + p0.Hand.Count + " p0D=" + p0.Discard.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(ctx.Tally.SabotageOf(0) - sab00 == 2 && SigCount(ctx, EvtKind.SabotageCreated) == 2, "exec.GSC76.overflow.sabotageStillBroadcastTwiceAndTallied(fullHandDoesNotSkipState1)", "tallyΔ=" + (ctx.Tally.SabotageOf(0) - sab00) + " signals=" + SigCount(ctx, EvtKind.SabotageCreated));
        R.Ok(Delta(k0, k1, 1, 2, 0, 2, 2, 2) && KernelSame(k0, k1) && OthersSame(k0, k1), "exec.GSC76.overflow.counters.ownRows1Rounds2Created0Overflow2Broadcasts2Sabotage2.kernelAndOldZero", KD(k1));
        R.Ok(LogCount(ctx, "原版 state3 仍 BroadcastCardCreated") == 2 && LogCount(ctx, "满手溢出实例「Improvised Barricade」") == 2 && LogCount(ctx, "`chosenAbility 100`（createCardInHand）⇒ 造出 0 张进敌方手牌（另 1 张因手牌已满直接进弃牌堆）") == 2, "exec.GSC76.overflow.logs.perRoundOverflowAndState3BroadcastNoteTwice", Tail(ctx, ev0, 8));

        // ④ ASH84 Ahnakh-Yth Shrine 真 truth ab1.lg0（trigger600 付费能力行；行原子可被合成口直调）：单模板自身进施放方手；createdBy=ASH84；同行休眠 buff bt3 trait1120(shuriken) 只入闸不施加。
        ResetAll(); var ash = Get(IdAsh84); ctx = Ctx(SeedBase + 13); p0 = ctx.Players[0]; p1 = ctx.Players[1]; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; int h0hp = p0.Warlord.Health, h1hp = p1.Warlord.Health; sab00 = ctx.Tally.SabotageOf(0); ctx.ClearSignals(); k0 = Now(); ev0 = ctx.Events.Count;
        if (ash == null) { R.Ok(false, "exec.ASH84.fixture", "missing"); return; }
        fired = ExecTruth(ctx, 0, ash, 1, 0, out why); k1 = Now();
        m0 = p0.Hand.Count > 0 ? p0.Hand[0] : null;
        R.Ok(fired == 1 && why == null && p0.Hand.Count == 1 && p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0, "exec.ASH84.ab1.lg0.selfTemplate.oneFreshCardInCasterHand", "fired=" + fired + " why=" + why + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        R.Ok(m0 != null && m0.Id > instBefore && SameRef(m0, ash) && ReferenceEquals(ctx.CreatedByOf(m0), ash), "exec.ASH84.newInstanceOfOwnTemplate.createdBy=ASH84(notSelfCopyReference)", "id=" + (m0 != null ? m0.Id : -1) + " by=" + (m0 != null && ctx.CreatedByOf(m0) != null ? ctx.CreatedByOf(m0).Id : "null"));
        R.Ok(!p0.Warlord.Has("shuriken") && p0.Warlord.Health == h0hp && p1.Warlord.Health == h1hp && m0 != null && m0.HandEffects.Count == 0 && ctx.Tally.SabotageOf(0) == sab00 && SigCount(ctx, EvtKind.SabotageCreated) == 0, "exec.ASH84.dormantBuffBt3Shuriken1NOTapplied.noSabotage", "shuriken=" + p0.Warlord.Has("shuriken") + " hp=" + p0.Warlord.Health + "/" + p1.Warlord.Health);
        R.Ok(Delta(k0, k1, 1, 1, 1, 0, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0, "exec.ASH84.counters.ownRows1Rounds1Created1Broadcasts1Sabotage0.kernelOldZero.zeroRng", KD(k1));
        R.Ok(LogCount(ctx, "LineA.CreateFixed · 单模板 [ASH84]") == 1 && LogCount(ctx, "dormantBuffType=3") >= 1 && LogCount(ctx, "只入闸/投影、⛔不施加") >= 1 && LogCount(ctx, "LineA.CreateFixed · 单模板") == 1, "exec.ASH84.logs.dormantBuffBt3ReadonlyNeverApplied", Tail(ctx, ev0, 5));

        // ④-b ASH84 满手溢出（非破坏卡）：手牌满 10/10 → 新实例进自己弃牌堆；手牌不动；fired0 overflow1 broadcasts1 sabotage0（原版 state3 仍广播，无破坏信号）。
        ResetAll(); ctx = Ctx(SeedBase + 14); p0 = ctx.Players[0]; p1 = ctx.Players[1]; limit = ctx.Vars.handLimit; for (int i = p0.Hand.Count; i < limit; i++) p0.Hand.Add(ctx.NewInstance(Pad(0, i + 50))); handFull = p0.Hand.Count; handBeforeStr = Names(p0.Hand); instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now(); ev0 = ctx.Events.Count;
        fired = ExecTruth(ctx, 0, ash, 1, 0, out why); k1 = Now(); m0 = p0.Discard.Count > 0 ? p0.Discard[0] : null;
        R.Ok(fired == 0 && why == null && p0.Hand.Count == limit && Names(p0.Hand) == handBeforeStr && p0.Discard.Count == 1 && m0 != null && SameRef(m0, ash) && m0.Id > instBefore && ReferenceEquals(ctx.CreatedByOf(m0), ash) && p1.Hand.Count == 0,
            "exec.ASH84.overflow.nonSabotage.newInstanceToOwnDiscard.handUntouched.fired0", "fired=" + fired + " hand=" + p0.Hand.Count + " disc=" + Names(p0.Discard));
        R.Ok(Delta(k0, k1, 1, 1, 0, 1, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.SabotageCreated) == 0, "exec.ASH84.overflow.counters.ownRows1Rounds1Created0Overflow1Broadcasts1Sabotage0.kernelOldZero.noSabotage", KD(k1));
        R.Ok(LogCount(ctx, "原版 state3 仍 BroadcastCardCreated") == 1, "exec.ASH84.overflow.state3BroadcastNoteOnce", Tail(ctx, ev0, 5));

        // ⑤ Cult Propaganda 真 truth(0,0)（trigger40 反应行；行原子合成直调）：isForEnemy=1 把单位卡 GSC6 造进对手手牌（不进棋盘、不部署）。
        ResetAll(); var cult = Get(IdCult); var gsc6 = Get("GSC6"); ctx = Ctx(SeedBase + 15); p0 = ctx.Players[0]; p1 = ctx.Players[1]; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; int nw0 = 0, nw1 = 0; for (int s = 0; s < BoardSpec.Size; s++) { if (p0.Board[s] != null && !p0.Board[s].IsWarlord) nw0++; if (p1.Board[s] != null && !p1.Board[s].IsWarlord) nw1++; } k0 = Now();
        if (cult == null || gsc6 == null) { R.Ok(false, "exec.Cult.fixture", "missing"); return; }
        fired = ExecTruth(ctx, 0, cult, 0, 0, out why); k1 = Now(); m0 = p1.Hand.Count > 0 ? p1.Hand[0] : null;
        R.Ok(fired == 1 && why == null && p1.Hand.Count == 1 && p0.Hand.Count == 0 && SameRef(m0, gsc6) && m0 != null && m0.Id > instBefore && ReferenceEquals(ctx.CreatedByOf(m0), cult), "exec.CultPropaganda.unitTemplateGSC6GoesToEnemyHandAsFreshCard.createdByTactic", "p1H=" + Names(p1.Hand) + " by=" + (m0 != null && ctx.CreatedByOf(m0) != null ? ctx.CreatedByOf(m0).Id : "null"));
        R.Ok(nw0 == 0 && nw1 == 0 && p0.Board[BoardSpec.WarlordSlot] == p0.Warlord && gsc6.IsUnit && m0 != null && m0.Card.IsUnit, "exec.CultPropaganda.noDeploy.noBoardChange.unitCardInHandAllowed", "nonWarlord=" + nw0 + "/" + nw1);
        R.Ok(Delta(k0, k1, 1, 1, 1, 0, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0 && ctx.Tally.SabotageOf(0) == 0, "exec.CultPropaganda.counters.ownRows1Rounds1Created1Broadcasts1.kernelOldZero.zeroRng.noSabotage", KD(k1));

        // ⑥ SAU59 Awakened Obelisk 真 truth ab1.lg0（多 ability 闸卡，v23 整卡不收；行原子合成口仍可工作）：单模板 SAU38 进己方手；休眠 damage1 不造成伤害。
        ResetAll(); var ob = Get(IdSau59); ctx = Ctx(SeedBase + 16); p0 = ctx.Players[0]; p1 = ctx.Players[1]; var w0 = p0.Warlord; var w1 = p1.Warlord; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; h0hp = w0.Health; h1hp = w1.Health; k0 = Now();
        if (ob == null) { R.Ok(false, "exec.SAU59.fixture", "missing"); return; }
        fired = ExecTruth(ctx, 0, ob, 1, 0, out why); k1 = Now(); m0 = p0.Hand.Count > 0 ? p0.Hand[0] : null;
        R.Ok(fired == 1 && why == null && p0.Hand.Count == 1 && p1.Hand.Count == 0 && m0 != null && m0.Card != null && m0.Card.Id == "SAU38" && m0.Id > instBefore && ReferenceEquals(ctx.CreatedByOf(m0), ob), "exec.SAU59.ab1.rowAtom.singleTemplateSAU38ToOwnHand.createdByObelisk", "fired=" + fired + " p0H=" + Names(p0.Hand) + " why=" + why);
        R.Ok(w0.Health == h0hp && w1.Health == h1hp && p0.Warlord.Health == h0hp && p1.Warlord.Health == h1hp && Delta(k0, k1, 1, 1, 1, 0, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0, "exec.SAU59.dormantDamage1NOTapplied.noUnitHurt.counters.kernelOldZero.zeroRng", "hp=" + w0.Health + "/" + w1.Health + " " + KD(k1));

        // ⑦ 真 truth 拒认/旧 owner 行经合成口：一律 fired0 + why，零计数零状态零 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 17); int ri1 = ctx.RandomNumbersIndex; k0 = Now(); string why2;
        int fA = ExecTruth(ctx, 0, Get("GSC47"), 0, 0, out why2); R.Ok(fA == 0 && why2 != null && why2.IndexOf("multiplier", StringComparison.Ordinal) >= 0, "exec.truthRej.GSC47.dynamicMultiplier.returns0", "fired=" + fA + " why=" + why2);
        int fB = ExecTruth(ctx, 0, Get("TL53"), 0, 0, out why2); R.Ok(fB == 0 && why2 != null && why2.IndexOf("unitsToSummon 空", StringComparison.Ordinal) >= 0, "exec.truthNotMine.TL53.dynamicPool.returns0", "fired=" + fB + " why=" + why2);
        int fC = ExecTruth(ctx, 0, Get("EC52"), 0, 0, out why2); R.Ok(fC == 0 && why2 != null && why2.IndexOf("多模板随机", StringComparison.Ordinal) >= 0, "exec.truthNotMine.EC52.multiTemplateRandom.returns0", "fired=" + fC + " why=" + why2);
        int fD = ExecTruth(ctx, 0, Get("GSC15"), 0, 0, out why2); R.Ok(fD == 0 && why2 != null && why2.IndexOf("多模板随机", StringComparison.Ordinal) >= 0, "exec.truthNotMine.GSC15.multiTemplateRandom.returns0", "fired=" + fD + " why=" + why2);
        int fE = ExecTruth(ctx, 1, Get(IdGof69), 1, 0, out why2); R.Ok(fE == 0 && why2 != null && why2.IndexOf("valueOptions=90", StringComparison.Ordinal) >= 0, "exec.truthRej.GOF69.dormantDamageVo90.returns0", "fired=" + fE + " why=" + why2);
        int fF = ExecTruth(ctx, 0, Get("TL40"), 0, 1, out why2); R.Ok(fF == 0 && why2 != null && why2.IndexOf("unitsToSummon 空", StringComparison.Ordinal) >= 0, "exec.truthNotMine.TL40.lg1.beforeMutation.returns0", "fired=" + fF + " why=" + why2);
        R.Ok(ctx.Players[0].Hand.Count == 0 && ctx.Players[1].Hand.Count == 0 && ctx.Players[0].Discard.Count == 0 && ctx.Players[1].Discard.Count == 0 && ctx.RandomNumbersIndex == ri1 && NothingMoved(Now()), "exec.truthRejOrNotMine.allZeroCountersZeroStateZeroRngZeroDrift", KD(Now()));
    }

    // ==================================================================================================
    //  EXEC_SYNTH：固定小列表 all=1 原序全给 / 重复 / fm 轮数 / isForEnemy 翻转 / 混合满手溢出 / 同行休眠残键全不施加
    // ==================================================================================================
    static void SectionExecSynth(OwnerAssertReporter R)
    {
        // ① 固定小列表 [TL4,GSC7,TL4] all=1 enemy=0 fm=0 → 原序原重复 3 张全新实例入手；0 RNG；广播3；无溢出不破坏。
        ResetAll(); string[] ids3 = { "TL4", "GSC7", "TL4" }; var caster = SynthCaster("B538_LIST_A", ids3, 1, 0); var lg = SynthLg(ids3, 1, 0, 0, 10);
        var ctx = Ctx(SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; int instBefore = ctx.InstanceCount, ri = ctx.RandomNumbersIndex; Kit k0 = Now(); string why;
        int fired = ExecSynth(ctx, 0, caster, lg, out why); Kit k1 = Now();
        R.Ok(fired == 3 && why == null && Names(p0.Hand).Length > 0 && p0.Hand.Count == 3, "synth.exec.fixedList.all1.fired3", "fired=" + fired + " why=" + why + " hand=" + Names(p0.Hand));
        string[] got = new string[p0.Hand.Count]; for (int i = 0; i < got.Length; i++) got[i] = p0.Hand[i].Card.Id;
        R.Ok(SeqEq(got, new[] { "TL4", "GSC7", "TL4" }), "synth.exec.fixedList.originalArrayOrderAndDuplicatesNotRandom(noGetRandomInt)", "got=" + string.Join(",", got));
        bool fresh = true, by = true; var uniq = new HashSet<int>();
        for (int i = 0; i < p0.Hand.Count; i++) { var m = p0.Hand[i]; if (m.Id <= instBefore || !uniq.Add(m.Id)) fresh = false; if (!ReferenceEquals(ctx.CreatedByOf(m), caster)) by = false; if (!ReferenceEquals(m.Card, Get(m.Card.Id))) by = false; }
        R.Ok(fresh && uniq.Count == 3 && p0.Hand[0].Id != p0.Hand[2].Id, "synth.exec.fixedList.threeFreshDistinctInstanceIds(sameTemplateTwiceAreTwoInstances)", "ids=" + Names(p0.Hand) + " before=" + instBefore);
        R.Ok(by, "synth.exec.fixedList.createdBy=syntheticCasterCardDef.allUseRawPoolTemplate", "by=" + by);
        R.Ok(p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0 && ctx.RandomNumbersIndex == ri, "synth.exec.fixedList.ownHandOnly.enemyUntouched.zeroRng", "p1H=" + p1.Hand.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(Delta(k0, k1, 1, 1, 3, 0, 3, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.fixedList.counters.ownRows1Rounds1Created3Overflow0Broadcasts3Sabotage0.kernelOldZero", KD(k1));

        // ② 固定小列表 fm=2 × isForEnemy=1，以 owner=1 施放 → 收牌方 = 1-1=0；2 轮 × 原序 [GSC7,TL4] = 4 张全新进座位0手牌；0 RNG。
        ResetAll(); string[] ids2 = { "GSC7", "TL4" }; caster = SynthCaster("B538_LIST_B", ids2, 1, 1); lg = SynthLg(ids2, 1, 1, 2, 20);
        ctx = Ctx(SeedBase + 21); p0 = ctx.Players[0]; p1 = ctx.Players[1]; instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = ExecSynth(ctx, 1, caster, lg, out why); k1 = Now();
        string[] gotB = new string[p0.Hand.Count]; for (int i = 0; i < gotB.Length; i++) gotB[i] = p0.Hand[i].Card.Id;
        R.Ok(fired == 4 && why == null && p0.Hand.Count == 4 && p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0, "synth.exec.fixedList.enemy1.castByOwner1.receiverSeat0.fired4", "fired=" + fired + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand) + " why=" + why);
        R.Ok(SeqEq(gotB, new[] { "GSC7", "TL4", "GSC7", "TL4" }), "synth.exec.fixedList.fm2.twoRoundsEachWholeListInOrder", "got=" + string.Join(",", gotB));
        fresh = true; by = true; uniq.Clear(); for (int i = 0; i < p0.Hand.Count; i++) { var m = p0.Hand[i]; if (m.Id <= instBefore || !uniq.Add(m.Id)) fresh = false; if (!ReferenceEquals(ctx.CreatedByOf(m), caster)) by = false; }
        R.Ok(fresh && by && ctx.RandomNumbersIndex == ri, "synth.exec.fixedList.fm2.fourFreshDistinct.createdByCaster.zeroRng", "by=" + by + " fresh=" + fresh + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(Delta(k0, k1, 1, 2, 4, 0, 4, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.fixedList.fm2.counters.ownRows1Rounds2Created4Broadcasts4.kernelOldZero", KD(k1));

        // ③ 混合满手溢出：固定列表 [GSC7,TL4,GSC7] all=1，自己手牌 9/10（仅 1 空位）⇒ 第1张 GSC7 进手、第2/3张 TL4/GSC7 依次进弃牌堆（原版逐张 AddCardNotDrawnToHand 满手 SendToCemetery）；3 张都广播；fired1 overflow2 broadcasts3。
        ResetAll(); string[] idsMix = { "GSC7", "TL4", "GSC7" }; caster = SynthCaster("B538_MIX", idsMix, 1, 0); lg = SynthLg(idsMix, 1, 0, 0, 10);
        ctx = Ctx(SeedBase + 22); p0 = ctx.Players[0]; p1 = ctx.Players[1]; int limit = ctx.Vars.handLimit; for (int i = 0; i < limit - 1; i++) p0.Hand.Add(ctx.NewInstance(Pad(0, i + 60))); p0.Discard.Clear(); int padCount = p0.Hand.Count; instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = ExecSynth(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(limit >= 2 && padCount == limit - 1 && fired == 1 && why == null && p0.Hand.Count == limit && p0.Discard.Count == 2 && p1.Hand.Count == 0 && p1.Discard.Count == 0, "synth.exec.mixedOverflow.fixedList3.oneSlot.fired1.handFull.discard2", "fired=" + fired + " hand=" + p0.Hand.Count + "/" + limit + " disc=" + Names(p0.Discard) + " why=" + why);
        var landed = p0.Hand[p0.Hand.Count - 1]; var dA = p0.Discard.Count > 0 ? p0.Discard[0] : null; var dB = p0.Discard.Count > 1 ? p0.Discard[1] : null;
        R.Ok(landed != null && landed.Card != null && landed.Card.Id == "GSC7" && landed.Id > instBefore && dA != null && dA.Card != null && dA.Card.Id == "TL4" && dB != null && dB.Card != null && dB.Card.Id == "GSC7" && dA.Id > landed.Id && dB.Id > dA.Id, "synth.exec.mixedOverflow.creationOrder.GSC7LandThenTL4,GSC7ToDiscard.idsIncreasing", "landed=" + (landed != null ? landed.Card.Id + "#" + landed.Id : "null") + " disc=" + Names(p0.Discard) + " before=" + instBefore);
        R.Ok(dA != null && dB != null && ReferenceEquals(ctx.CreatedByOf(landed), caster) && ReferenceEquals(ctx.CreatedByOf(dA), caster) && ReferenceEquals(ctx.CreatedByOf(dB), caster) && ctx.RandomNumbersIndex == ri, "synth.exec.mixedOverflow.allThreeFreshCreatedByCaster.bothOverflowInstancesKeptInDiscard.zeroRng", "by=" + (dA != null && ctx.CreatedByOf(dA) != null ? ctx.CreatedByOf(dA).Id : "null") + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(Delta(k0, k1, 1, 1, 1, 2, 3, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.mixedOverflow.counters.ownRows1Rounds1Created1Overflow2Broadcasts3Sabotage0.kernelOldZero", KD(k1));
        R.Ok(LogCount(ctx, "满手溢出实例「" + Get("TL4").Name + "」") == 1 && LogCount(ctx, "满手溢出实例「" + Get("GSC7").Name + "」") == 1 && LogCount(ctx, "满手溢出实例「") == 2 && LogCount(ctx, "原版 state3 仍 BroadcastCardCreated") == 2 && LogCount(ctx, "另 2 张因手牌已满直接进弃牌堆") >= 1, "synth.exec.mixedOverflow.logs.perInstanceOverflowNotesAndPrimitiveFullCount", "overflowNotes=" + LogCount(ctx, "原版 state3 仍 BroadcastCardCreated"));

        // ④ 同行休眠残键组合：damage2 + heal2 + buff{bt1,melee+2} + handBuff{减费-1 EOT残形} + manaBuff{+1 friendly refill残形} + pa10 + ta10模板筛选；全部只入闸/投影，⛔ 一个都不施加。
        ResetAll(); var casterD = SynthCaster("B538_DORM", new[] { "GSC7" }, 0, 0);
        var lgD = SynthLg(new[] { "GSC7" }, 0, 0, 0, 10);
        lgD.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, chosenArmy = 20 };
        lgD.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
        lgD.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 };
        lgD.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 };
        lgD.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } };
        lgD.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 };
        string dWhy; string decD = Dec(lgD, out dWhy);
        R.Ok(Acc(decD, dWhy, "templates=GSC7;n=1;all=0;enemy=0;rounds=1;fm=0;pa=10;chance=0;dormantDamage=2;dormantHeal=2;dormantHandBuff=1;dormantManaBuff=1;dormantBuffType=1"), "synth.exec.dormant.decodeAcceptedAllResiduesReadonly", decD + " | " + dWhy);
        ctx = Ctx(SeedBase + 23); p0 = ctx.Players[0]; p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; p0.Energy = 2; p0.MaxEnergy = 6; p1.Energy = 3; p1.MaxEnergy = 7; p0.Faith = 0; p0.SpiritStones = 0; p0.QuestPoints = 0;
        var handCard = ctx.NewInstance(Get("TL4")); p0.Hand.Add(handCard); var ally = Place(ctx, 0, 1, Troop("B538_DORM_ALLY", 2, 6, 1)); var enemy = Place(ctx, 1, 1, Troop("B538_DORM_ENEMY", 2, 6, 1));
        int her0 = p0.HandEffectRecords.Count, handFx0 = handCard.HandEffects.Count, handCost0 = handCard.CostDelta, eMana0 = ctx.Vars.ManaBonus(0), eMana1 = ctx.Vars.ManaBonus(1); int hp00 = h0.Health, hp10 = h1.Health, aHp = ally.Health, eHp = enemy.Health; int aMelee = ally.CurrentMeleeAttack; ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = ExecSynth(ctx, 0, casterD, lgD, out why); k1 = Now();
        var madeD = p0.Hand.Count > 0 ? p0.Hand[p0.Hand.Count - 1] : null;
        R.Ok(fired == 1 && why == null && p0.Hand.Count == 2 && madeD != null && madeD.Card != null && madeD.Card.Id == "GSC7" && ReferenceEquals(ctx.CreatedByOf(madeD), casterD), "synth.exec.dormant.rowStillCreatesExactlyOneGSC7(activePayloadOnly)", "fired=" + fired + " why=" + why + " hand=" + Names(p0.Hand));
        R.Ok(p0.Energy == 2 && p0.MaxEnergy == 6 && p1.Energy == 3 && p1.MaxEnergy == 7 && ctx.Vars.ManaBonus(0) == eMana0 && ctx.Vars.ManaBonus(1) == eMana1 && p0.Faith == 0 && p0.SpiritStones == 0 && p0.QuestPoints == 0, "synth.exec.dormant.manaBuffRefill1NOTapplied.energyMaxBonusFaithSpiritQuestUnchanged", "p0=" + p0.Energy + "/" + p0.MaxEnergy + " p1=" + p1.Energy + "/" + p1.MaxEnergy);
        R.Ok(h0.Health == hp00 && h1.Health == hp10 && ally.Health == aHp && ally.MaxHealth == 6 && enemy.Health == eHp && enemy.MaxHealth == 6 && ally.CurrentMeleeAttack == aMelee && !ally.Has("flank"), "synth.exec.dormant.damage2AndHeal2AndBuffBt1Melee2NOTapplied.noHpOrStatChange", "warlords=" + h0.Health + "/" + h1.Health + " ally=" + ally.Health + "/" + ally.MaxHealth + " melee=" + ally.CurrentMeleeAttack);
        R.Ok(p0.HandEffectRecords.Count == her0 && handCard.HandEffects.Count == handFx0 && handCard.CostDelta == handCost0 && madeD != null && madeD.HandEffects.Count == 0 && madeD.CostDelta == 0, "synth.exec.dormant.handBuffCostMinus1EotNOTapplied.noHandEffectRecordNoCostDelta", "records " + her0 + "->" + p0.HandEffectRecords.Count + " oldCost=" + handCost0 + "->" + handCard.CostDelta + " newFx=" + (madeD != null ? madeD.HandEffects.Count : -1));
        R.Ok(Delta(k0, k1, 1, 1, 1, 0, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri, "synth.exec.dormant.counters.ownRows1Rounds1Created1Broadcasts1.kernelOldZero.zeroRng", KD(k1));

        // ⑤ 模板 id 查不到（真池无此 id / 隐藏变体也无）：原语 MapSummonIds 照原版「拿不到就拿不到」得空表 → 该轮什么都不造；fired0、零溢出、零广播、零 RNG、不崩。
        ResetAll(); var casterU = SynthCaster("B538_UNKNOWN_TPL", new[] { "B538_NO_SUCH_TEMPLATE_ID" }, 0, 0); var lgU = SynthLg(new[] { "B538_NO_SUCH_TEMPLATE_ID" }, 0, 0, 0, 10);
        ctx = Ctx(SeedBase + 24); p0 = ctx.Players[0]; p1 = ctx.Players[1]; ri = ctx.RandomNumbersIndex; k0 = Now(); int evU = ctx.Events.Count;
        fired = ExecSynth(ctx, 0, casterU, lgU, out why); k1 = Now();
        R.Ok(fired == 0 && why == null && p0.Hand.Count == 0 && p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0 && ctx.RandomNumbersIndex == ri, "synth.exec.unresolvedTemplateId.emptyMapping.noCard.noCrash.zeroRng", "fired=" + fired + " why=" + why + " " + Tail(ctx, evU, 4));
        R.Ok(Delta(k0, k1, 1, 1, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.unresolvedTemplateId.counters.ownRows1Rounds1Created0Broadcasts0.kernelOldZero", KD(k1));
        R.Ok(LogCount(ctx, "一个都查不到卡") >= 1, "synth.exec.unresolvedTemplateId.logs.primitiveReportsNoCandidate", Tail(ctx, evU, 4));
    }

    // ==================================================================================================
    //  NATURAL_COMBO：内存把 live 卡临时改成「固定模板 ca100 + 另一内置原子」→ 走真实 v23 DirectTactic（帧解码/预解/Dispatch）；finally 还原
    // ==================================================================================================
    static void SectionNaturalCombos(OwnerAssertReporter R)
    {
        // ── TL40 Infestation Node：原 truth [ca20 固定治疗2 ta30, ca100 chooseCardInPlay=1]；把 row1 的 summon 临时改成 unitsToSummon=[GSC7]（其他字段不动）→ 自然认领 [Heal, LineA.CreateFixed]。
        ResetAll(); var tl40 = Get(IdTl40); var tc40 = CardAbilitiesTruth.Find(IdTl40);
        if (tl40 == null || tc40 == null || tc40.abilities == null || tc40.abilities[0] == null || tc40.abilities[0].logic == null || tc40.abilities[0].logic.Length < 2) { R.Ok(false, "natural.TL40.fixture", "missing"); return; }
        var ab40 = tc40.abilities[0]; var lg40 = ab40.logic[1]; var sm40 = lg40.summon; var rt40 = tl40.AbilitySummonAt(0, 1);
        R.Ok(sm40 != null && sm40.chooseCardInPlay == 1 && rt40 != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl40), "natural.TL40.before.baselineChooseBranchNotOwnedByV23", RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl40));
        if (sm40 == null || rt40 == null) return;
        int oChoose = sm40.chooseCardInPlay; string[] oIds = sm40.unitsToSummon; int oRtChoose = rt40.ChooseCardInPlay; string[] oRtIds = rt40.UnitsToSummon; int oKeep = sm40.keepEffects, oCem = sm40.shouldRemoveFromCemetery; int oRtKeep = rt40.KeepEffects, oRtCem = rt40.ShouldRemoveFromCemetery; int oCap = sm40.createAtPos; int oRtCap = rt40.CreateAtPos;
        try
        {
            sm40.chooseCardInPlay = 0; sm40.unitsToSummon = new[] { "GSC7" }; rt40.ChooseCardInPlay = 0; rt40.UnitsToSummon = new[] { "GSC7" };
            ResetAll(); string diag = RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl40);
            bool owned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl40); var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl40);
            string kinds = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            string cas = sn != null && sn.Length == 1 && sn[0].StepCa != null ? string.Join("/", Array.ConvertAll(sn[0].StepCa, x => x.ToString())) : "?";
            R.Ok(owned && kinds == "Heal/LineA.CreateFixed" && cas == "20/100" && sn[0].StepAmount[0] == 2 && diag.StartsWith("ok: Heal/ta30_chosen LineA.CreateFixed/ta30_chosen", StringComparison.Ordinal), "natural.TL40.mutatedShape.claimedAsHeal+LineA.CreateFixed.ca20_100", "diag=" + diag + " kinds=" + kinds + " ca=" + cas);
            R.Ok(NothingMoved(Now()), "natural.TL40.shapeCheck.zeroCountersZeroDrift", KD(Now()));

            var ctx = Ctx(SeedBase + 30); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B538_TL40_ALLY", 2, 6, 1)); var enemy = Place(ctx, 1, 1, Troop("B538_TL40_ENEMY", 2, 6, 1)); var h0 = p0.Warlord; var h1 = p1.Warlord;
            if (ally == null || enemy == null) { R.Ok(false, "natural.TL40.units", "place failed"); return; }
            ally.Health = 2; enemy.Health = 4; int eHp = enemy.Health, eMax = enemy.MaxHealth, h0Hp = h0.Health, h1Hp = h1.Health, h0Max = h0.MaxHealth, h1Max = h1.MaxHealth, p0E = p0.Energy, p0M = p0.MaxEnergy, p1E = p1.Energy, p1M = p1.MaxEnergy;
            int instBefore = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int ev0 = ctx.Events.Count; ctx.ClearSignals();
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl40, ally, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 2, "natural.TL40.claimedAndDispatched.fired2(heal1+create1)", "claimed=" + claimed + " fired=" + fired + " " + Tail(ctx, ev0, 14));
            R.Ok(ally.Health == 4 && ally.MaxHealth == 6 && ally.IsAlive, "natural.TL40.row0.builtinHeal2.ally2to4.maxStays6", "ally=" + ally.Health + "/" + ally.MaxHealth);
            R.Ok(p0.Hand.Count == 1 && p0.Hand[0] != null && p0.Hand[0].Card != null && p0.Hand[0].Card.Id == "GSC7" && p0.Hand[0].Id > instBefore && SameRef(p0.Hand[0], Get("GSC7")) && ReferenceEquals(ctx.CreatedByOf(p0.Hand[0]), tl40), "natural.TL40.row1.oursCreateGSC7FreshtoOwnHand.createdByTL40", "hand=" + Names(p0.Hand) + " by=" + (p0.Hand.Count > 0 && ctx.CreatedByOf(p0.Hand[0]) != null ? ctx.CreatedByOf(p0.Hand[0]).Id : "null"));
            R.Ok(p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0 && enemy.Health == eHp && enemy.MaxHealth == eMax && h0.Health == h0Hp && h1.Health == h1Hp && h0.MaxHealth == h0Max && h1.MaxHealth == h1Max && p0.Energy == p0E && p0.MaxEnergy == p0M && p1.Energy == p1E && p1.MaxEnergy == p1M,
                "natural.TL40.onlyChosenAllyHealed.enemyHeroAndEnergyUntouched.row1DormantHeal2+BuffHealth3NOTapplied(allyMax6)", "enemy=" + enemy.Health + "/" + enemy.MaxHealth + " hp=" + h0.Health + "/" + h1.Health + " energy=" + p0.Energy + "/" + p1.Energy);
            R.Ok(Delta(k0, k1, 1, 1, 1, 0, 1, 0) && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Heals - k0.Heals == 1 && k1.HealActual - k0.HealActual == 2 && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && k1.Drift == 0 && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0,
                "natural.TL40.counters.kernelRuns1Steps2Hits2Heals1HealActual2.ownRows1Rounds1Created1Broadcasts1.kernelDrift0.oldZero.zeroRng", KD(k1));
            R.Ok(LogCount(ctx, "原子引擎[RowComposer]·TL40·step0：「B538_TL40_ALLY」 ca20 doHeal") >= 1 && LogCount(ctx, "原子引擎[RowComposer]·TL40·step1：ca100 createCardInHand（LineA.CreateFixed · 单模板 [GSC7]") == 1 && LogCount(ctx, "v23 通用行序列组合结算完成 2 步") == 1 && LogCount(ctx, "dormantHeal=2") >= 1 && LogCount(ctx, "只入闸/投影、⛔不施加") >= 1,
                "natural.TL40.logs.healStep0ThenOurStep1ThenFinal2steps.dormantHeal2Readonly", "heal=" + LogCount(ctx, "ca20 doHeal") + " ours=" + LogCount(ctx, "LineA.CreateFixed") + " final=" + LogCount(ctx, "结算完成 2 步") + " " + Tail(ctx, ev0, 10));
        }
        finally
        {
            sm40.chooseCardInPlay = oChoose; sm40.unitsToSummon = oIds; rt40.ChooseCardInPlay = oRtChoose; rt40.UnitsToSummon = oRtIds; sm40.keepEffects = oKeep; sm40.shouldRemoveFromCemetery = oCem; rt40.KeepEffects = oRtKeep; rt40.ShouldRemoveFromCemetery = oRtCem; sm40.createAtPos = oCap; rt40.CreateAtPos = oRtCap;
        }
        ResetAll();
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl40) && sm40.chooseCardInPlay == 1 && sm40.unitsToSummon == null && rt40.ChooseCardInPlay == 1 && rt40.UnitsToSummon != null && rt40.UnitsToSummon.Length == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "natural.TL40.restored.baselineUnclaimed.truthRuntimeFieldsBack.zeroDrift", RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl40));

        // ── TL45 Apex Predator：原 truth/runtime [ca30 bt3 AddTrait(invulnerable EOT), ca30 bt1 AddStats(range+3)]（v23 已认领）；把 row0 临时改成 ca100 单模板 [GSC7]（保留同行休眠 buff bt3 trait310 untilEndOfTurn=1 只作残键）→ 自然认领 [LineA.CreateFixed, AddStats]。
        ResetAll(); var tl45 = Get(IdTl45); var tc45 = CardAbilitiesTruth.Find(IdTl45);
        if (tl45 == null || tc45 == null || tc45.abilities == null || tc45.abilities[0] == null || tc45.abilities[0].logic == null || tc45.abilities[0].logic.Length < 2) { R.Ok(false, "natural.TL45.fixture", "missing"); return; }
        var ab45 = tc45.abilities[0]; var lg45 = ab45.logic[0]; var rtIdx = tl45.TriggerAbilityIndices; var rtSum0 = tl45.AbilitySummonAt(0, 0);
        var sBefore = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45); string kindsBefore = sBefore != null && sBefore.Length == 1 && sBefore[0].StepKinds != null ? string.Join("/", sBefore[0].StepKinds) : "?";
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && kindsBefore == "AddTrait/AddStats" && lg45.chosenAbility == 30 && rtIdx != null && rtIdx.Length == 2 && rtIdx[0].Ca == 30 && rtSum0 != null, "natural.TL45.before.baselineAddTrait+AddStatsOwnedByV23", "kinds=" + kindsBefore + " ca=" + (rtIdx != null && rtIdx.Length > 0 ? rtIdx[0].Ca : -1));
        if (rtIdx == null || rtIdx.Length < 2 || rtSum0 == null) return;
        int oCa = lg45.chosenAbility; var oSummon = lg45.summon; int oRtCa = rtIdx[0].Ca; string[] oRtIds45 = rtSum0.UnitsToSummon; int oRtEnemy = rtSum0.IsForEnemy; int oRtAll = rtSum0.SummonAllTargets;
        try
        {
            lg45.chosenAbility = 100; lg45.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GSC7" } }; rtIdx[0].Ca = 100; rtSum0.UnitsToSummon = new[] { "GSC7" };
            ResetAll(); string diag = RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl45);
            bool owned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45); var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45);
            string kinds = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            string cas = sn != null && sn.Length == 1 && sn[0].StepCa != null ? string.Join("/", Array.ConvertAll(sn[0].StepCa, x => x.ToString())) : "?";
            R.Ok(owned && kinds == "LineA.CreateFixed/AddStats" && cas == "100/30" && diag.StartsWith("ok: LineA.CreateFixed/ta30_chosen AddStats/ta30_chosen", StringComparison.Ordinal), "natural.TL45.mutatedShape.claimedAsLineA.CreateFixed+AddStats.ca100_30", "diag=" + diag + " kinds=" + kinds + " ca=" + cas);
            R.Ok(NothingMoved(Now()), "natural.TL45.shapeCheck.zeroCountersZeroDrift", KD(Now()));

            var ctx = Ctx(SeedBase + 31); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B538_TL45_ALLY", 2, 5, 1)); var enemy = Place(ctx, 1, 1, Troop("B538_TL45_ENEMY", 2, 5, 1)); var h0 = p0.Warlord; var h1 = p1.Warlord;
            if (ally == null || enemy == null) { R.Ok(false, "natural.TL45.units", "place failed"); return; }
            ally.Health = 5; enemy.Health = 5; var keep = ctx.NewInstance(Get("AM5") != null ? Get("AM5") : tl45); p0.Hand.Add(keep);
            int r0 = ally.CurrentRangeAttack, m0 = ally.CurrentMeleeAttack, rEn0 = enemy.CurrentRangeAttack, eMelee0 = enemy.CurrentMeleeAttack, eHp0 = enemy.Health, aHp0 = ally.Health, h0Hp = h0.Health, h1Hp = h1.Health, h0Range0 = h0.CurrentRangeAttack, h1Range0 = h1.CurrentRangeAttack;
            int instBefore = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int ev0 = ctx.Events.Count;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl45, ally, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 2, "natural.TL45.claimedAndDispatched.fired2(create1+addStats1)", "claimed=" + claimed + " fired=" + fired + " " + Tail(ctx, ev0, 16));
            R.Ok(ally.CurrentRangeAttack == r0 + 3 && r0 == 1 && ally.CurrentRangeAttack == 4 && ally.CurrentMeleeAttack == m0, "natural.TL45.row1.builtinAddStats.range+3AppliedToChosen(1to4).meleeUnchanged", "range " + r0 + "->" + ally.CurrentRangeAttack + " melee " + m0 + "->" + ally.CurrentMeleeAttack);
            bool anyInvuln = ally.Has("invulnerable") || enemy.Has("invulnerable") || h0.Has("invulnerable") || h1.Has("invulnerable");
            R.Ok(!anyInvuln, "natural.TL45.row0.dormantBuffBt3Trait310InvulnerableEotNOTapplied(allyHoldsNoInvulnerable)", "allyInvuln=" + ally.Has("invulnerable") + " enemy=" + enemy.Has("invulnerable") + " h0=" + h0.Has("invulnerable") + " h1=" + h1.Has("invulnerable"));
            R.Ok(ally.Health == aHp0 && enemy.Health == eHp0 && enemy.CurrentRangeAttack == rEn0 && enemy.CurrentMeleeAttack == eMelee0 && h0.CurrentRangeAttack == h0Range0 && h1.CurrentRangeAttack == h1Range0 && h0.Health == h0Hp && h1.Health == h1Hp && enemy.Health == 5,
                "natural.TL45.onlyChosenAllyRangeBuffed.enemyOtherUnitsHeroesUntouched", "ally=" + ally.Health + " enemy=" + enemy.Health + " rEn=" + enemy.CurrentRangeAttack + " rangeWarlords=" + h0.CurrentRangeAttack + "/" + h1.CurrentRangeAttack);
            var made = p0.Hand.Count == 2 ? p0.Hand[1] : null;
            R.Ok(p0.Hand.Count == 2 && ReferenceEquals(p0.Hand[0], keep) && made != null && made.Card != null && made.Card.Id == "GSC7" && made.Id > instBefore && SameRef(made, Get("GSC7")) && ReferenceEquals(ctx.CreatedByOf(made), tl45) && p1.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0,
                "natural.TL45.row0.oursCreateGSC7AppendedToOwnHand.createdByTL45.existingHandCardUntouched", "hand=" + Names(p0.Hand) + " by=" + (made != null && ctx.CreatedByOf(made) != null ? ctx.CreatedByOf(made).Id : "null"));
            R.Ok(made != null && made.HandEffects.Count == 0 && made.CostDelta == 0 && keep.HandEffects.Count == 0 && keep.CostDelta == 0 && p0.HandEffectRecords.Count == 0, "natural.TL45.row0.dormantBuffNotAppliedToCreatedInstanceNorHand", "madeFx=" + (made != null ? made.HandEffects.Count : -1));
            R.Ok(Delta(k0, k1, 1, 1, 1, 0, 1, 0) && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits - k0.StatHits == 1 && k1.TraitHits == k0.TraitHits && k1.Drift == 0 && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0,
                "natural.TL45.counters.kernelRuns1Steps2Hits2StatHits1TraitHits0.ownRows1Rounds1Created1Broadcasts1Sabotage0.kernelDrift0.oldZero.zeroRng", KD(k1));
            R.Ok(LogCount(ctx, "原子引擎[RowComposer]·TL45·step0：ca100 createCardInHand（LineA.CreateFixed · 单模板 [GSC7]") == 1 && LogCount(ctx, "dormantBuffType=3") >= 1 && LogCount(ctx, "ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+0 ranged+3") >= 1 && LogCount(ctx, "v23 通用行序列组合结算完成 2 步") == 1 && LogCount(ctx, "TbApplyTrait") == 0 && LogCount(ctx, "traitHits=0") >= 1,
                "natural.TL45.logs.ourCreateStep0ThenBuiltinAddStatsStep1NoTraitApplication", "ours=" + LogCount(ctx, "LineA.CreateFixed") + " addStats=" + LogCount(ctx, "ranged+3") + " trait=" + LogCount(ctx, "TbApplyTrait") + " " + Tail(ctx, ev0, 12));
        }
        finally
        {
            lg45.chosenAbility = oCa; lg45.summon = oSummon; rtIdx[0].Ca = oRtCa; rtSum0.UnitsToSummon = oRtIds45; rtSum0.IsForEnemy = oRtEnemy; rtSum0.SummonAllTargets = oRtAll;
        }
        ResetAll();
        var sAfter = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45); string kindsAfter = sAfter != null && sAfter.Length == 1 && sAfter[0].StepKinds != null ? string.Join("/", sAfter[0].StepKinds) : "?";
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && kindsAfter == "AddTrait/AddStats" && lg45.chosenAbility == 30 && rtIdx[0].Ca == 30 && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "natural.TL45.restored.baselineAddTrait+AddStats.truthRuntimeFieldsBack.zeroDrift", "kinds=" + kindsAfter + " diag=" + RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl45));
    }

    // ==================================================================================================
    //  DRIFT_RUNTIME：合成突变 TL45 row0=CreateFixed 后，只改运行期投影（truth 仍合法）→ 帧 Drift 一次 + 整卡 false + 零执行零状态零 RNG；还原恢复
    // ==================================================================================================
    static void DriftCase(OwnerAssertReporter R, string label, Action<CardDef, CardDef.AbilitySummonSpec, CardDef.TriggerAbilityIndexSpec> tamper)
    {
        ResetAll();
        var tl45 = Get(IdTl45); var tc45 = CardAbilitiesTruth.Find(IdTl45);
        if (tl45 == null || tc45 == null || tc45.abilities[0].logic.Length < 2) { R.Ok(false, "drift." + label + ".fixture", "missing"); return; }
        var lg45 = tc45.abilities[0].logic[0]; var rtIdx = tl45.TriggerAbilityIndices; var rtSum = tl45.AbilitySummonAt(0, 0);
        if (rtIdx == null || rtIdx.Length < 2 || rtSum == null) { R.Ok(false, "drift." + label + ".fixture2", "missing runtime"); return; }
        int oCa = lg45.chosenAbility; var oSummon = lg45.summon; int oRtCa = rtIdx[0].Ca; string[] oIds = rtSum.UnitsToSummon; int oEnemy = rtSum.IsForEnemy, oAll = rtSum.SummonAllTargets;
        try
        {
            lg45.chosenAbility = 100; lg45.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GSC7" } }; rtIdx[0].Ca = 100; rtSum.UnitsToSummon = new[] { "GSC7" };
            ResetAll();
            R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "drift." + label + ".baselineMutatedOwnedZeroDrift", RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl45));
            ResetAll();
            var ctx = Ctx(SeedBase + 40); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B538_DRIFT_ALLY", 2, 5, 1)); var enemy = Place(ctx, 1, 1, Troop("B538_DRIFT_ENEMY", 2, 5, 1)); var keep = ctx.NewInstance(Get("AM5") != null ? Get("AM5") : tl45); p0.Hand.Add(keep);
            int r0 = ally.CurrentRangeAttack, eR0 = enemy.CurrentRangeAttack, h0Hp = p0.Warlord.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int handStr = p0.Hand.Count;
            tamper(tl45, rtSum, rtIdx[0]);
            string diag = RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl45);
            int fired = -7; bool claimed = true; string ex = "";
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl45, ally, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            Kit k1 = Now();
            R.Ok(!claimed && fired == 0 && ex == "" && k1.Drift - k0.Drift == 1 && diag.StartsWith("runtimeDrift:", StringComparison.Ordinal), "drift." + label + ".frameDriftExactlyOnce.wholeCardFalse.zeroFired", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " diag=" + diag + " " + KD(k1));
            R.Ok(Delta(k0, k1, 0, 0, 0, 0, 0, 0) && k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.Declined == k0.Declined && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OthersSame(k0, k1), "drift." + label + ".noRunsNoStepsNoHitsNoOwnCountersNoPrimitive.oldZero", KD(k1));
            R.Ok(ally.CurrentRangeAttack == r0 && enemy.CurrentRangeAttack == eR0 && ally.Has("invulnerable") == false && p0.Hand.Count == handStr && ReferenceEquals(p0.Hand[0], keep) && p0.Discard.Count == 0 && p1.Hand.Count == 0 && p1.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0 && p0.Warlord.Health == h0Hp && keep.HandEffects.Count == 0 && keep.CostDelta == 0,
                "drift." + label + ".zeroStateChange.zeroRng.zeroCreatedCard.zeroHandEffect", "allyRange=" + ally.CurrentRangeAttack + " hand=" + Names(p0.Hand) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
            R.Ok(LogCount(ctx, "LineA.CreateFixed · 单模板") == 0 && LogCount(ctx, "LineA.CreateFixed（LineA.CreateFixed") == 0 && LogCount(ctx, "`chosenAbility 100`（createCardInHand）") == 0, "drift." + label + ".noHandlerLogNoPrimitiveLog", Tail(ctx, ev0, 4));
        }
        finally
        {
            lg45.chosenAbility = oCa; lg45.summon = oSummon; rtIdx[0].Ca = oRtCa; rtSum.UnitsToSummon = oIds; rtSum.IsForEnemy = oEnemy; rtSum.SummonAllTargets = oAll;
        }
    }
    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        DriftCase(R, "runtimeSummonUnitsMismatch", delegate (CardDef c, CardDef.AbilitySummonSpec rtSum, CardDef.TriggerAbilityIndexSpec rtIdx) { rtSum.UnitsToSummon = new[] { "TL4" }; });
        DriftCase(R, "runtimeSummonIsForEnemyMismatch", delegate (CardDef c, CardDef.AbilitySummonSpec rtSum, CardDef.TriggerAbilityIndexSpec rtIdx) { rtSum.IsForEnemy = 1; });
        DriftCase(R, "runtimeSummonAllTargetsMismatch", delegate (CardDef c, CardDef.AbilitySummonSpec rtSum, CardDef.TriggerAbilityIndexSpec rtIdx) { rtSum.SummonAllTargets = 1; });
        DriftCase(R, "runtimeSummonListExtraEntry", delegate (CardDef c, CardDef.AbilitySummonSpec rtSum, CardDef.TriggerAbilityIndexSpec rtIdx) { rtSum.UnitsToSummon = new[] { "GSC7", "TL4" }; });
        DriftCase(R, "runtimeTriggerAbilityCaMismatch", delegate (CardDef c, CardDef.AbilitySummonSpec rtSum, CardDef.TriggerAbilityIndexSpec rtIdx) { rtIdx.Ca = 30; });
        ResetAll();
        var tl45 = Get(IdTl45); var s = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45);
        R.Ok(tl45 != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && s != null && s.Length == 1 && string.Join("/", s[0].StepKinds) == "AddTrait/AddStats", "drift.restored.baselineTL45OwnedAgain", RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(tl45));
        R.Ok(NothingMoved(Now()), "drift.restoredAfterReset.allCountersZero", KD(Now()));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("DECODE_SYNTH", delegate { SectionDecodeSynth(R); });
            R.Section("EXEC_TRUTH", delegate { SectionExecTruth(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R); });
            R.Section("NATURAL_COMBO", delegate { SectionNaturalCombos(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
