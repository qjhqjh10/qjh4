// B539_AtomGateStackCriteria_Assert.cs — 会话511 · Wave3 闸 I：doNotStack 与 ability 级 targetCriteria 独立 Gate（纯模型 + 生产接线正/负/边界/漂移 + 自然认领面）
//
// 被测 = Core/StructuredAbility_AtomComposer_GateStackCriteria.cs（AtomGateStackCriteria.EvaluateAbilityTargetCriteria / EvaluateDoNotStackBuff /
//        EvaluateDoNotStackHandBuff / EvaluateRow / BuffOtherFieldsNeutralExceptDoNotStack）
//        + BuiltinAtoms.AtomRowComposerDecodeAddStats（仅内置 ca30 主动行 activeRow=true 接 doNotStack 闸 I；默认 false：ca20 休眠残形 / 线 C ca40 付费行保持旧严格）
//        + BuiltinFrames.AtomTrigger0TacticFrame.TryDecodeTruth（ability.targetCriteria 接闸）
//        + LineC_PaidTactics.TryDecodeTruth（只放宽正文 ability[0] targetCriteria）+ LineC_PaidFrames.TryDecodeTruth（付费 ability targetCriteria 接闸）。
// 原版依据（d:/2/tools/decomp_full；clean d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp；均为只读实读）：
//   A) CardAbility__CanTriggerAbility.c:131-138 `CheckIfMeetsCriteria(thisCard,targetCard,targetCard,ability+0x30)`；FilterMethods__CheckIfMeetsCriteria.c:56-58
//      `iVar17=*(int*)(param_4+0x10); if(iVar17==0) return 1;` ⇒ targetsAffected=0(any) 先于一切筛选恒真（残格忽略）；其它 ta 不开放。
//   B) CardScript__AddEffect.c:376 `if ((*(int *)(lVar8 + 0x80) == 0) && (*(char *)(param_2 + 0x75) == '\0'))` 在 switch(buffType) case 1/2/10 公共合并循环内：
//      doNotStack=1 ⇒ 不并入既有 activeEffects、循环后 List.Add 新记录，增量照常全额施加；PlayerHand__AddHandEffect.c:89 唯一写点（手牌强制置1）。
//      clean 唯一读点 CardScript.cs:10777；其它 buffType 分支不读 +0x75（休眠旗标）。
// 性质：Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收。⛔ 不改 truth JSON/台账/旧断言/旧 owner 表；只对内存 DTO 与运行期缓存做可还原突变。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B539_AtomGateStackCriteria_Assert
{
    const string Tag = "B539GATESTK";
    const int SeedBase = 539000;
    static List<CardDef> _pool;
    static int _seed;

    // ── 计数（v23 独立九计数；ForTest 只读）──────────────────────────────────────────────────────────────────
    sealed class Kit { public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits; }
    static Kit Now()
    {
        return new Kit
        {
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest,
            Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest, Heals = RuleCore.StructuredAtomRowComposerHealsForTest,
            HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
        };
    }
    static void ResetMine() { RuleCore.ResetStructuredAtomRowComposerForTest(); }
    static bool AllZero(Kit k) { return k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Drift == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0; }
    // 会话513 最小原位适配：全池 Owns 扫描的已知边界 Drift=2（3a52026b… Cadian Honour / GOF38 Proper Killy 投影不符各1，owns=false 零执行），其余计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int drift, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Drift - b.Drift == drift
            && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait;
    }
    static string KD(Kit a) { return "[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " actual=" + a.HealActual + " stat=" + a.StatHits + " trait=" + a.TraitHits + "]"; }

    // ── 夹具（同 B529：真池 + 合成督军/部队；只跑离屏 RuleEngine）────────────────────────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B539_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B539_HERO0") }, new List<CardDef> { Hero("B539_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth); }

    static AtomGateStackCriteriaDecision Tc(CardAbilitiesTruth.CriteriaDto c) { return AtomGateStackCriteria.EvaluateAbilityTargetCriteria(c); }
    static AtomGateStackCriteriaDecision Dns(CardAbilitiesTruth.BuffDto b) { return AtomGateStackCriteria.EvaluateDoNotStackBuff(b); }
    static CardAbilitiesTruth.BuffDto B(int buffType, int dns) { return new CardAbilitiesTruth.BuffDto { buffType = buffType, doNotStack = dns }; }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §1 纯模型 · ability 级 targetCriteria（无副作用，无 BattleContext）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionModelAbility(OwnerAssertReporter R)
    {
        var d = Tc(null);
        R.Ok(d != null && d.Verdict == AtomGateStackCriteriaVerdict.Pass && d.Code == AtomGateStackCriteria.CodeTcNeutral && d.TargetsAffected == 0 && d.Passed, "model.tc.null.absentIsDefaultAny.passNeutral", d == null ? "null" : d.ToString());
        d = Tc(new CardAbilitiesTruth.CriteriaDto());
        R.Ok(d.Verdict == AtomGateStackCriteriaVerdict.Pass && d.Code == AtomGateStackCriteria.CodeTcNeutral, "model.tc.allZero.passNeutral", d.ToString());
        d = Tc(new CardAbilitiesTruth.CriteriaDto { countCriteria = new CardAbilitiesTruth.CountCriteriaDto() });
        R.Ok(d.Verdict == AtomGateStackCriteriaVerdict.Pass && d.Code == AtomGateStackCriteria.CodeTcNeutral, "model.tc.zeroNestedCountCriteria.passNeutral", d.ToString());

        // ta=0 any + 残格：全部 Pass any_vacuous（原版 iVar17==0 立即 return 1；残格不读）
        var anyShapes = new[]
        {
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("friendlyIncludeMinions", new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("enemyHeroIncludeRemnants", new CardAbilitiesTruth.CriteriaDto { enemyUnits = 1, includeHero = 1, includeRemnants = 1 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("conditionsFilter220", new CardAbilitiesTruth.CriteriaDto { conditionsFilter = 220, excludeCondition = 1 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("filterSpecificCards", new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1, filterSpecificCards = new[] { "AM12", "GOF6" } }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("excludeEnchantments", new CardAbilitiesTruth.CriteriaDto { excludeEnchantments = new[] { 7 } }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("maxTargetsCrop", new CardAbilitiesTruth.CriteriaDto { maxTargets = 1, targetSelectMethod = 2 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("statFilters", new CardAbilitiesTruth.CriteriaDto { attackFilter = 3, attackFilterOption = 2, currentHealthFilter = 1, currentHealthFilterOption = 3, manaCostFilter = 2, manaCostFilterOption = 1, rarityFilter = 3, rarityFilterOption = 9 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("armyKeywordTrait", new CardAbilitiesTruth.CriteriaDto { chosenArmy = 100, armyFilter = 1, keywordFilter = 5, traitsFilter = 1260, excludeTrait = 1 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("excludeFlags", new CardAbilitiesTruth.CriteriaDto { excludeNotSelf = 1, excludeSimilarCards = 1, excludeTargetted = 1, excludeFriendlyHero = 1, excludeEnemyHero = 1, excludeRace = 1 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("negativeResiduals", new CardAbilitiesTruth.CriteriaDto { friendlyUnits = -1, maxTargets = -5, attackFilter = -99 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("selectFromChooseResolution", new CardAbilitiesTruth.CriteriaDto { selectFromChooseResolution = 1 }),
        };
        for (int i = 0; i < anyShapes.Length; i++)
        {
            var x = anyShapes[i]; var dd = Tc(x.Value);
            R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Pass && dd.Code == AtomGateStackCriteria.CodeTcAnyVacuous && dd.TargetsAffected == 0 && dd.Passed, "model.tc.ta0Vacuous." + x.Key + ".passIgnoresResiduals", dd.ToString());
        }
        // 纯函数：不改输入
        var keep = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1, conditionsFilter = 220, maxTargets = 1 };
        Tc(keep);
        R.Ok(keep.targetsAffected == 0 && keep.friendlyUnits == 1 && keep.includeMinions == 1 && keep.conditionsFilter == 220 && keep.maxTargets == 1, "model.tc.pure.inputUnchanged", "ta=" + keep.targetsAffected);

        // boardCriteria 自有标量 / nested countCriteria 污染 → Unsupported（不是 TargetCriteria 形状；不猜）
        var badShapes = new[]
        {
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("playerTurn", new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("countOptions", new CardAbilitiesTruth.CriteriaDto { countOptions = 10 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("triggerIf", new CardAbilitiesTruth.CriteriaDto { triggerIf = 2 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("referenceValue", new CardAbilitiesTruth.CriteriaDto { referenceValue = 3 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("nestedCountCriteria", new CardAbilitiesTruth.CriteriaDto { countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1 } }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("anyPlusPlayerTurn", new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, playerTurn = 10 }),
            new KeyValuePair<string, CardAbilitiesTruth.CriteriaDto>("ta10PlusCountOptions", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, countOptions = 10 }),
        };
        for (int i = 0; i < badShapes.Length; i++)
        {
            var x = badShapes[i]; var dd = Tc(x.Value);
            R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && dd.Code == AtomGateStackCriteria.CodeTcBoardContaminated && !dd.Passed, "model.tc.boardContaminated." + x.Key + ".unsupported", dd.ToString());
        }

        // 非零 targetsAffected：本版一律 Unsupported（不冒充 Reject，不判候选）
        int[] tas = { 10, 20, 30, 55, 90, 120, 1, 999, -1 };
        for (int i = 0; i < tas.Length; i++)
        {
            var dd = Tc(new CardAbilitiesTruth.CriteriaDto { targetsAffected = tas[i], friendlyUnits = 1, includeMinions = 1, conditionsFilter = 220 });
            R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && dd.Code == AtomGateStackCriteria.CodeTcFiltered && dd.TargetsAffected == tas[i], "model.tc.filtered.ta" + tas[i] + ".unsupportedNotPass", dd.ToString());
        }
        var d2 = Tc(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 });
        R.Ok(d2.Verdict == AtomGateStackCriteriaVerdict.Unsupported && d2.Code == AtomGateStackCriteria.CodeTcFiltered && d2.Reason != null && d2.Reason.IndexOf("ta30", StringComparison.Ordinal) >= 0, "model.tc.ta30.identityNotOpened.unsupported", d2.ToString());
        var d3 = Tc(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1 });
        var d4 = Tc(new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1 });
        R.Ok(d3.Code == d4.Code && d3.Verdict == AtomGateStackCriteriaVerdict.Pass && d4.Verdict == AtomGateStackCriteriaVerdict.Pass, "model.tc.explicitTa0EqualsOmittedTa.residualAny", d3.Code + " / " + d4.Code);
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §2 纯模型 · doNotStack（BuffDto / HandBuffDto / LogicDto）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionModelDoNotStack(OwnerAssertReporter R)
    {
        var d = Dns(null);
        R.Ok(d.Verdict == AtomGateStackCriteriaVerdict.Unsupported && d.Code == AtomGateStackCriteria.CodeDnsBuffAbsent && !d.Passed, "model.dns.buffNull.unsupported", d.ToString());
        d = Dns(B(1, 0));
        R.Ok(d.Verdict == AtomGateStackCriteriaVerdict.Pass && d.Code == AtomGateStackCriteria.CodeDnsNeutral && d.BuffType == 1 && !d.DoNotStack, "model.dns.bt1.flag0.neutralPass", d.ToString());
        d = Dns(B(1, 1));
        R.Ok(d.Verdict == AtomGateStackCriteriaVerdict.Pass && d.Code == AtomGateStackCriteria.CodeDnsBt1Separate && d.BuffType == 1 && d.DoNotStack && d.Passed, "model.dns.bt1.flag1.separateEntryPass", d.ToString());
        int[] badVals = { 2, -1, 7 };
        for (int i = 0; i < badVals.Length; i++) { var dd = Dns(B(1, badVals[i])); R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && dd.Code == AtomGateStackCriteria.CodeDnsBadValue, "model.dns.bt1.flagOutOfDomain" + badVals[i] + ".unsupported", dd.ToString()); }
        int[] closedBt = { 2, 10 };
        for (int i = 0; i < closedBt.Length; i++) { var dd = Dns(B(closedBt[i], 1)); R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && dd.Code == AtomGateStackCriteria.CodeDnsBt2Bt10 && dd.BuffType == closedBt[i], "model.dns.bt" + closedBt[i] + ".flag1.separateButNotOpened.unsupported", dd.ToString()); }
        int[] unreadBt = { 3, 4, 5, 6, 8, 9, 12, 15, 16, 20, 25, 30, 40, 70, 85, 90, 95, 100 };
        for (int i = 0; i < unreadBt.Length; i++)
        {
            var dd = Dns(B(unreadBt[i], 1));
            R.Ok(dd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && dd.Code == AtomGateStackCriteria.CodeDnsBranchUnread && dd.BuffType == unreadBt[i], "model.dns.bt" + unreadBt[i] + ".branchUnread.notOpened.unsupported", dd.ToString());
        }
        var flag0bt3 = Dns(B(3, 1));
        var flag0 = Dns(B(3, 0));
        R.Ok(flag0.Verdict == AtomGateStackCriteriaVerdict.Pass && flag0.Code == AtomGateStackCriteria.CodeDnsNeutral && flag0bt3.Verdict == AtomGateStackCriteriaVerdict.Unsupported, "model.dns.bt3.flag0NeutralVsFlag1Unsupported.boundary", flag0 + " || " + flag0bt3);

        // 其余旗标继续严查（doNotStack 已放行也不豁免）
        var okB = B(1, 1); okB.meleeAttackChange = 2; okB.untilEndOfTurn = 1;
        R.Ok(AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(okB), "model.dns.otherFields.neutralMinimal.true", "-");
        var p1 = B(1, 1); p1.permanentBuff = 1;
        var p2 = B(1, 1); p2.extrinsic = 1;
        var p3 = B(1, 1); p3.extrinsicVariable = 1;
        var p4 = B(1, 1); p4.newRace = 1;
        var p5 = B(1, 1); p5.markOfChaosType = 1;
        var p6 = B(1, 1); p6.daemonHostType = 1;
        var p7 = B(1, 1); p7.mutationType = 1;
        var p8 = B(1, 1); p8.triggerEnchantAnim = 1;
        var p9 = B(1, 1); p9.effectName = "X";
        var p10 = B(1, 1); p10.effectText = "X";
        var p11 = B(1, 1); p11.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 0, m_PathID = 7 };
        var badBs = new[] { new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("permanentBuff", p1), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("extrinsic", p2), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("extrinsicVariable", p3), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("newRace", p4), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("markOfChaosType", p5), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("daemonHostType", p6), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("mutationType", p7), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("triggerEnchantAnim", p8), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("effectName", p9), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("effectText", p10), new KeyValuePair<string, CardAbilitiesTruth.BuffDto>("enchantment", p11) };
        for (int i = 0; i < badBs.Length; i++)
        {
            var x = badBs[i];
            R.Ok(!AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(x.Value) && Dns(x.Value).Verdict == AtomGateStackCriteriaVerdict.Pass, "model.dns.otherFlags." + x.Key + ".gateOnlyPolicy.stillCaughtByOtherFieldsCheck", "-");
        }

        // handBuff.cardEffect
        var hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(null);
        R.Ok(hd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && hd.Code == AtomGateStackCriteria.CodeDnsBuffAbsent, "model.dns.handBuff.null.unsupported", hd.ToString());
        hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(new CardAbilitiesTruth.HandBuffDto());
        R.Ok(hd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && hd.Code == AtomGateStackCriteria.CodeDnsBuffAbsent, "model.dns.handBuff.cardEffectNull.unsupported", hd.ToString());
        hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(new CardAbilitiesTruth.HandBuffDto { cardEffect = B(2, 0) });
        R.Ok(hd.Verdict == AtomGateStackCriteriaVerdict.Pass && hd.Code == AtomGateStackCriteria.CodeDnsNeutral, "model.dns.handBuff.flag0.neutralPass", hd.ToString());
        hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(new CardAbilitiesTruth.HandBuffDto { cardEffect = B(2, 1) });
        R.Ok(hd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && hd.Code == AtomGateStackCriteria.CodeDnsHandForced && !hd.Passed, "model.dns.handBuff.flag1.forcedByAddHandEffect.notOpened", hd.ToString());
        hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(new CardAbilitiesTruth.HandBuffDto { cardEffect = B(2, 3) });
        R.Ok(hd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && hd.Code == AtomGateStackCriteria.CodeDnsBadValue, "model.dns.handBuff.flagOutOfDomain.unsupported", hd.ToString());

        // EvaluateRow 汇总
        var rd = AtomGateStackCriteria.EvaluateRow(null);
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && rd.Code == AtomGateStackCriteria.CodeRowNull, "model.dns.row.null.unsupported", rd.ToString());
        rd = AtomGateStackCriteria.EvaluateRow(new CardAbilitiesTruth.LogicDto { chosenAbility = 10 });
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Pass && rd.Code == AtomGateStackCriteria.CodeDnsNeutral, "model.dns.row.noFlag.neutralPass", rd.ToString());
        rd = AtomGateStackCriteria.EvaluateRow(new CardAbilitiesTruth.LogicDto { buff = B(1, 1) });
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Pass && rd.Code == AtomGateStackCriteria.CodeDnsBt1Separate, "model.dns.row.buffBt1Flag1.pass", rd.ToString());
        rd = AtomGateStackCriteria.EvaluateRow(new CardAbilitiesTruth.LogicDto { buff = B(3, 1) });
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && rd.Code == AtomGateStackCriteria.CodeDnsBranchUnread, "model.dns.row.buffBt3Flag1.unsupported", rd.ToString());
        rd = AtomGateStackCriteria.EvaluateRow(new CardAbilitiesTruth.LogicDto { handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = B(2, 1) } });
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && rd.Code == AtomGateStackCriteria.CodeDnsHandForced, "model.dns.row.handBuffOnly.passHandNotOpened.unsupported", rd.ToString());
        rd = AtomGateStackCriteria.EvaluateRow(new CardAbilitiesTruth.LogicDto { buff = B(1, 1), handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = B(2, 1) } });
        R.Ok(rd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && rd.Code == AtomGateStackCriteria.CodeDnsHandForced, "model.dns.row.buffPassButHandUnsupported.rowUnsupported", rd.ToString());
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §3 live truth 分布（真实 DTO，只读）：doNotStack 22 处/14 卡；ability.targetCriteria 形状与分类
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTruthData(OwnerAssertReporter R)
    {
        // 14 张卡（12 张在 cards_engine v50 池 + 2 张仅 truth：4604… / 4b82… 的同名隐藏/废弃副本）逐行交模型。
        string[] dnsIds = { "26d4ded12b28a3742b5c8fc155e29803", "38871853fabb5244d8148766829230cd", "4604f2deaa3fad6418e2d8f4b3dc36e4", "461354d98aa5e3142afa4eb4922e5456", "4b8214d3b5e589f42beab20e56ca21b0", "851f73daf747eb642934a16429b391db", "9e0eecf8cb9a8df49bf18cc5d9051109", "DA68", "GOF2", "SW25", "UM86", "b14d1db2b0730d649b3bec35af100363", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc" };
        int buffOcc = 0, handOcc = 0, bt1Pass = 0, unsupported = 0, cardsWith = 0; var unsupCodes = new List<string>(); var rowPass = new List<string>();
        for (int i = 0; i < dnsIds.Length; i++)
        {
            var tc = CardAbilitiesTruth.Find(dnsIds[i]);
            if (tc == null || tc.abilities == null) { R.Ok(false, "truth.dns.cardPresent." + dnsIds[i], "missing"); continue; }
            bool any = false;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null) continue;
                    if (lg.buff != null && lg.buff.doNotStack != 0)
                    {
                        any = true; buffOcc++;
                        var dd = Dns(lg.buff);
                        if (dd.Verdict == AtomGateStackCriteriaVerdict.Pass && dd.Code == AtomGateStackCriteria.CodeDnsBt1Separate) { bt1Pass++; rowPass.Add(dnsIds[i] + ":ab" + ai + ":lg" + li + ":bt1"); }
                        else { unsupported++; unsupCodes.Add("buff:" + dnsIds[i] + ":ab" + ai + ":lg" + li + ":bt" + lg.buff.buffType + ":" + dd.Code); }
                        // 对照：行汇总不得比单 buff 更宽
                        var rr = AtomGateStackCriteria.EvaluateRow(lg);
                        if (dd.Verdict != AtomGateStackCriteriaVerdict.Pass && rr.Verdict == AtomGateStackCriteriaVerdict.Pass) R.Ok(false, "truth.dns.rowNeverWider." + dnsIds[i] + ".ab" + ai + ".lg" + li, rr.ToString());
                    }
                    if (lg.handBuff != null && lg.handBuff.cardEffect != null && lg.handBuff.cardEffect.doNotStack != 0)
                    {
                        any = true; handOcc++;
                        var hd = AtomGateStackCriteria.EvaluateDoNotStackHandBuff(lg.handBuff);
                        if (hd.Verdict == AtomGateStackCriteriaVerdict.Unsupported && hd.Code == AtomGateStackCriteria.CodeDnsHandForced) { unsupported++; unsupCodes.Add("hand:" + dnsIds[i] + ":ab" + ai + ":lg" + li + ":bt" + lg.handBuff.cardEffect.buffType + ":" + hd.Code); }
                        else R.Ok(false, "truth.dns.handExpectedForcedNotOpened." + dnsIds[i], hd.ToString());
                        var rr2 = AtomGateStackCriteria.EvaluateRow(lg);
                        if (rr2.Verdict == AtomGateStackCriteriaVerdict.Pass && lg.buff != null && lg.buff.doNotStack != 0 && Dns(lg.buff).Verdict != AtomGateStackCriteriaVerdict.Pass) R.Ok(false, "truth.dns.rowNeverWiderHand." + dnsIds[i], rr2.ToString());
                    }
                }
            }
            if (any) cardsWith++;
        }
        R.Ok(cardsWith == 14, "truth.dns.cards14", "cardsWith=" + cardsWith);
        R.Ok(buffOcc == 21 && handOcc == 1, "truth.dns.occurrences.buff21_handBuffCardEffect1_total22", "buff=" + buffOcc + " hand=" + handOcc);
        R.Ok(bt1Pass == 17 && unsupported == 5, "truth.dns.policy.bt1Separate17_unsupported5_bt3x3_bt2handx1_bt2buffx1", "passBt1=" + bt1Pass + " unsupported=" + unsupported + " | " + string.Join(" ; ", unsupCodes.ToArray()));
        // 具体代表：DA68 / 9e0e / UM86 / SW25 / b14d / GOF2 / 非池 4604
        var da = CardAbilitiesTruth.Find("DA68");
        R.Ok(da != null && Dns(da.abilities[0].logic[0].buff).Verdict == AtomGateStackCriteriaVerdict.Pass && Dns(da.abilities[0].logic[1].buff).Code == AtomGateStackCriteria.CodeDnsBt1Separate && Tc(da.abilities[0].targetCriteria).Code == AtomGateStackCriteria.CodeTcFiltered && Tc(da.abilities[0].targetCriteria).TargetsAffected == 10,
            "truth.DA68.bothBt1SeparatePass.abilityTargetCriteriaTa10FilteredUnsupported", da == null ? "missing" : Tc(da.abilities[0].targetCriteria).Code);
        var mol = CardAbilitiesTruth.Find("9e0eecf8cb9a8df49bf18cc5d9051109");
        R.Ok(mol != null && Dns(mol.abilities[0].logic[0].buff).Code == AtomGateStackCriteria.CodeDnsBt1Separate && Dns(mol.abilities[0].logic[1].buff).Code == AtomGateStackCriteria.CodeDnsBt1Separate && Tc(mol.abilities[0].targetCriteria).Passed, "truth.MasterOfDeathwing.twoBt1Pass.targetNeutral", "ok");
        var um = CardAbilitiesTruth.Find("UM86");
        R.Ok(um != null && Dns(um.abilities[0].logic[0].buff).Passed && !Dns(um.abilities[0].logic[1].buff).DoNotStack && Dns(um.abilities[0].logic[1].buff).Code == AtomGateStackCriteria.CodeDnsNeutral && Dns(um.abilities[1].logic[0].buff).Passed, "truth.UM86.ab0lg0Pass.lg1NeutralNoFlag.ab1lg0Pass", "ok");
        CardAbilitiesTruth.CardDto sw = CardAbilitiesTruth.Find("SW25"), mb = CardAbilitiesTruth.Find("b14d1db2b0730d649b3bec35af100363"), ef = CardAbilitiesTruth.Find("ef596edae1828bd46bfc4348535a3acc");
        R.Ok(sw != null && Dns(sw.abilities[0].logic[0].buff).Code == AtomGateStackCriteria.CodeDnsBranchUnread && mb != null && Dns(mb.abilities[0].logic[0].buff).Code == AtomGateStackCriteria.CodeDnsBranchUnread && ef != null && Dns(ef.abilities[0].logic[0].buff).Code == AtomGateStackCriteria.CodeDnsBranchUnread && Dns(ef.abilities[0].logic[1].buff).Code == AtomGateStackCriteria.CodeDnsBt1Separate,
            "truth.SW25_b14d_ef596lg0.bt3UnreadUnsupported.ef596lg1Bt1Pass", "ok");
        var gof2 = CardAbilitiesTruth.Find("GOF2");
        var g2 = gof2 != null ? gof2.abilities[1].logic[1] : null;
        R.Ok(g2 != null && Dns(g2.buff).Code == AtomGateStackCriteria.CodeDnsBt2Bt10 && AtomGateStackCriteria.EvaluateDoNotStackHandBuff(g2.handBuff).Code == AtomGateStackCriteria.CodeDnsHandForced && AtomGateStackCriteria.EvaluateRow(g2).Verdict == AtomGateStackCriteriaVerdict.Unsupported,
            "truth.GOF2.ab1lg1.buffBt2Unsupported.handBuffForcedUnsupported.notSelfDesignedHandPath", "ok");
        CardAbilitiesTruth.CardDto np = CardAbilitiesTruth.Find("4604f2deaa3fad6418e2d8f4b3dc36e4"), np2 = CardAbilitiesTruth.Find("4b8214d3b5e589f42beab20e56ca21b0");
        R.Ok(np != null && Dns(np.abilities[0].logic[0].buff).Passed && np2 != null && Dns(np2.abilities[0].logic[0].buff).Passed, "truth.nonPoolTruthOnly4604_4b82.bt1Pass.cataloguedNotRuntimeClaimed", "ok");

        // ability 级 targetCriteria（normal abilities[] 实测形状）：ta0 残格 15 处（13 池 + 2 仅 truth）
        string[] ta0Ids = { "AM56", "BL6", "GOF104", "GOF20", "GOF77", "SAU2", "SAU75", "SOR49", "SW14", "TL24", "TL69", "TL70", "a84a5b49f0ca9144585058db6987c2a0" };
        string[] ta0Ab = { "ab1", "ab0", "ab0", "ab0", "ab1", "ab0", "ab0", "ab0", "ab1", "ab0", "ab0", "ab0", "ab1" };
        int ta0Ok = 0;
        for (int i = 0; i < ta0Ids.Length; i++)
        {
            var tc = CardAbilitiesTruth.Find(ta0Ids[i]);
            int ai = ta0Ab[i] == "ab1" ? 1 : 0;
            var dd = tc != null && tc.abilities != null && ai < tc.abilities.Length ? Tc(tc.abilities[ai].targetCriteria) : null;
            if (dd != null && dd.Verdict == AtomGateStackCriteriaVerdict.Pass && dd.Code == AtomGateStackCriteria.CodeTcAnyVacuous && dd.TargetsAffected == 0) ta0Ok++;
            else R.Ok(false, "truth.tc.ta0Residual." + ta0Ids[i] + "." + ta0Ab[i], dd == null ? "missing" : dd.ToString());
        }
        R.Ok(ta0Ok == 13, "truth.tc.ta0Residual.pool13CardsAllAnyVacuousPass", "ok=" + ta0Ok);
        var cds = CardAbilitiesTruth.Find("cd155c09a88e15c428b29ef000bd8954");
        R.Ok(cds != null && Tc(cds.abilities[0].targetCriteria).Code == AtomGateStackCriteria.CodeTcAnyVacuous && Tc(cds.abilities[1].targetCriteria).Code == AtomGateStackCriteria.CodeTcAnyVacuous, "truth.tc.ta0Residual.truthOnlyCacophonicSurgeTwoMore", "ok");
        var tl43 = CardAbilitiesTruth.Find("TL43");
        R.Ok(tl43 != null && Tc(tl43.abilities[0].targetCriteria).Code == AtomGateStackCriteria.CodeTcNeutral, "truth.tc.claimedTL43.targetCriteriaAbsentNeutralPass", "ok");
        var sor53 = CardAbilitiesTruth.Find("SOR53");
        R.Ok(sor53 != null && Tc(sor53.abilities[0].targetCriteria).Passed && Tc(sor53.abilities[1].targetCriteria).Passed, "truth.tc.claimedSOR53.bodyAndPaidAbsentNeutralPass", "ok");
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §4 生产接线 · 内置 trigger0_tactic（既有 16 张自然认领零回归 + ability.targetCriteria 新形状正/负/边界/漂移）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void CheckV23ClaimSet(OwnerAssertReporter R, string tag)
    {
        var laneIds = new List<string>(); var kindInfo = new List<string>();
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            laneIds.Add(c.Id);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            kindInfo.Add(c.Id + "[" + ks + "]");
        }
        laneIds.Sort(StringComparer.Ordinal); kindInfo.Sort(StringComparer.Ordinal);
        // 会话511 最小原位适配（Wave4 合并世界实测）：v23 自然认领 16→20 卡（+SOR60 圣火[AddStats/AddStats/LineA.BuffMana]、+27a4b748…/SAU41/SAU49[LineA.Reanimate]）；闸 I 接线本身不新增/不减少整卡（Δ0 是指相对 s510 的 16 卡世界；s511 的 +4 来自同会话 reanimate/manaprim/ta113 三线）。仍精确硬钉。
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：v23 自然认领 20→23 卡（+9c3562ff…/SAU46/e59ac9e4…，来自 summonbuff 新帧）；闸 I 接线本身不新增/不减少整卡。仍精确硬钉。
        // 会话513 最小原位适配（s512 三线合并实测）：v23 自然认领 23→50 卡（新增见 B520 注释）；闸 I 接线本身不新增/不减少整卡。仍精确硬钉。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：v23 正文自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 让路旧路不在集内）；kinds 按 55 卡实测重算（原 50 卡逐字不变）⇒ 闸 I 接线本身仍不新增/不减少整卡。仍精确硬钉。
        string[] claim = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
        string[] kinds = { "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]", "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]", "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]", "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]", "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[LineA.DrawExpanded]", "BL44[AddTrait/AddTrait]", "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]", "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant]", "GOF32[TacticDamageBulk.Damage]", "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]", "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[TacticDamageNext.HandScaledDamage]", "SAU41[LineA.Reanimate]", "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]", "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[LineA.DrawExpanded]", "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]", "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]", "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]", "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]", "c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]", "dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]", "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]" };
        R.Ok(laneIds.Count == claim.Length && string.Join(",", laneIds.ToArray()) == string.Join(",", claim), tag + ".v23ClaimSet.exact58InS515MergeWorld", "n=" + laneIds.Count + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(kindInfo.Count == kinds.Length && string.Join(" ", kindInfo.ToArray()) == string.Join(" ", kinds), tag + ".v23ClaimKinds.exact58OrderAndAtomsInS515MergeWorld", string.Join(" ", kindInfo.ToArray()));
    }

    static void WireAbilityBuiltin(OwnerAssertReporter R)
    {
        ResetMine();
        CheckV23ClaimSet(R, "wire.builtin");
        R.Ok(KnownBoundaryDrift2Only(Now()), "wire.builtin.claimScan.readOnlyNoCounters", KD(Now()));
        var card = Get("TL43"); var tc = CardAbilitiesTruth.Find("TL43");
        if (card == null || tc == null) { R.Ok(false, "wire.builtin.tl43.setup", "missing"); return; }

        // 正例：truth ability[0].targetCriteria 注入 ta0(any)+残格 → 闸 Pass any_vacuous → 仍认领、仍可执行、行为逐项同基线。
        ResetMine(); var ctx = Ctx(SeedBase + 101); var target = Place(ctx, 0, 2, Troop("B539_N1_T", 2, 4, 1));
        if (target == null) { R.Ok(false, "wire.builtin.tl43.ta0.setupTarget", "missing"); return; }
        target.Health = 1;
        var ab0 = tc.abilities[0]; var oldTcrit = ab0.targetCriteria;
        bool ownsMut = false, claimed = false, restored = false; int fired = -1; Kit k0 = new Kit(), k = new Kit(); string err = null; int ri0 = ctx.RandomNumbersIndex;
        try
        {
            ab0.targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1 };   // ta 缺省=0，残格非零
            R.Ok(AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab0.targetCriteria).Code == AtomGateStackCriteria.CodeTcAnyVacuous, "wire.builtin.tl43.ta0Residual.gateSaysAnyVacuous", "ok");
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            R.Ok(ownsMut && sn != null && sn.Length == 1 && string.Join("/", sn[0].StepKinds) == "Heal/AddStats", "wire.builtin.tl43.ta0Residual.stillOwnedSameTwoSteps", "owns=" + ownsMut + " snap=" + (sn == null ? -1 : sn.Length));
            ResetMine(); k0 = Now();
            claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { ab0.targetCriteria = oldTcrit; }
        k = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && claimed && fired == 2 && target.Attack == 4 && target.RangedAttack == 1 && target.Armor == 0 && target.Health == 4 && target.MaxHealth == 4 && TempCount(target) == 1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k, 1, 2, 2, 0, 0, 1, 3, 1, 0),
            "wire.builtin.tl43.ta0Residual.claimedExecuted.heal3actual3.attack2to4.EOTtemp1.sameAsBaseline", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + CoreStats(target) + " temp=" + TempCount(target) + " " + KD(k));
        R.Ok(restored && AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab0.targetCriteria).Code == AtomGateStackCriteria.CodeTcNeutral, "wire.builtin.tl43.ta0Residual.restoredNeutralOwnedAgain", "restored=" + restored);
        ResetMine();

        // 边界：ta0+playerTurn(棋盘标量污染) → Unsupported → 静默 NotMine 零计数零 Drift。
        AbilNeg(R, card, tc, "ta0BoardScalar", delegate { tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, playerTurn = 10 }; }, delegate { tc.abilities[0].targetCriteria = null; });
        // 负例：ta10 真筛选 / ta30 / ta20 / ta90 → Unsupported 静默拒认。
        AbilNeg(R, card, tc, "ta10Filtered", delegate { tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, delegate { tc.abilities[0].targetCriteria = null; });
        AbilNeg(R, card, tc, "ta30", delegate { tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }, delegate { tc.abilities[0].targetCriteria = null; });
        AbilNeg(R, card, tc, "ta20", delegate { tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }, delegate { tc.abilities[0].targetCriteria = null; });
        AbilNeg(R, card, tc, "ta90", delegate { tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1, conditionsFilter = 40 }; }, delegate { tc.abilities[0].targetCriteria = null; });
        // 负例（其它闸未动）：actingCardCriteria 注入仍被严格中性挡。
        AbilNeg(R, card, tc, "actingStillStrict", delegate { tc.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; }, delegate { tc.abilities[0].actingCardCriteria = null; });

        // 漂移：ta0 any + conditionsFilter≠0 ⇒ 闸 Pass、形状可解码，但运行期 unitConditions 缺 truth (ab=0,lg=-1,role=target,cond=40) 投影行 ⇒ Drift 恰一次、整卡不认领、零 runs/steps/hits。
        ResetMine(); err = null; bool ownedDrift = true, second = true; int snapLen = -1; Kit kd = new Kit();
        try
        {
            tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1, conditionsFilter = 40 };
            ownedDrift = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { tc.abilities[0].targetCriteria = null; }
        kd = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && !ownedDrift && !second && snapLen == 0 && restored && kd.Drift == 1 && kd.Runs == 0 && kd.Steps == 0 && kd.Hits == 0 && kd.Declined == 0 && kd.Heals == 0 && kd.StatHits == 0 && kd.TraitHits == 0,
            "wire.builtin.tl43.ta0AnyWithConditionsFilter40.runtimeProjectionDriftOnce.notClaimed.zeroExec.restored", "err=" + (err ?? "-") + " drift=" + kd.Drift + " " + KD(kd) + " restored=" + restored);
        ResetMine();
    }

    static void AbilNeg(OwnerAssertReporter R, CardDef card, CardAbilitiesTruth.CardDto tc, string name, Action mutate, Action undo)
    {
        ResetMine(); string err = null; bool owns = true; int snapLen = -1; Kit k = new Kit(); bool restored = false;
        try { mutate(); owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length; }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { undo(); }
        k = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && !owns && snapLen == 0 && restored && AllZero(k), "wire.builtin.tl43.neg." + name + ".silentNotMine.zeroDriftZeroCounters.restored", "err=" + (err ?? "-") + " owns=" + owns + " snap=" + snapLen + " restored=" + restored + " " + KD(k));
        ResetMine();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §5 生产接线 · doNotStack（bt1 活动 AddStats 放行；真执行/多次施放独立记录/到期；其余分支仍拒；运行期投影漂移）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static CardDatabase.AbilityBuffSpec BuffSpec(CardDef card, int ab, int lg, bool hand)
    {
        var bs = CardDatabase.AbilityBuffsOf(card);
        if (bs == null) return null;
        for (int i = 0; i < bs.Count; i++) { var b = bs[i]; if (b != null && b.Ab == ab && b.Lg == lg && b.IsHandBuff == hand) return b; }
        return null;
    }

    static void WireDnsBuiltin(OwnerAssertReporter R)
    {
        var card = Get("TL43"); var tc = CardAbilitiesTruth.Find("TL43");
        if (card == null || tc == null) { R.Ok(false, "wire.dns.tl43.setup", "missing"); return; }
        var lg1 = tc.abilities[0].logic[1]; var lg0 = tc.abilities[0].logic[0];
        var spec1 = BuffSpec(card, 0, 1, false);
        R.Ok(spec1 != null && lg1.buff.buffType == 1 && lg1.buff.doNotStack == 0 && spec1.DoNotStack == 0 && spec1.BuffType == 1, "wire.dns.tl43.baseline.runtimeSpecMatchesTruth.flag0", spec1 == null ? "spec missing" : "rtDns=" + spec1.DoNotStack);

        // 正例：真值 DTO + 运行期缓存同时置位（模拟 live truth/runtime 一致的 bt1 doNotStack=1）→ 认领、解码、执行；连放两次各自独立记录并各自到期。
        ResetMine(); var ctx = Ctx(SeedBase + 201); var target = Place(ctx, 0, 2, Troop("B539_N2_T", 2, 4, 1));
        if (target == null) { R.Ok(false, "wire.dns.tl43.setupTarget", "missing"); return; }
        target.Health = 1;
        int oldDto = lg1.buff.doNotStack, oldRt = spec1 != null ? spec1.DoNotStack : 0;
        bool ownsMut = false, claimed1 = false, claimed2 = false, restored = false; int fired1 = -1, fired2 = -1; Kit k0 = new Kit(), k1 = new Kit(); string err = null; int ri0 = ctx.RandomNumbersIndex;
        bool atAfter1 = false, atAfter2 = false, eotBack = false;
        try
        {
            lg1.buff.doNotStack = 1; spec1.DoNotStack = 1;
            ownsMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            R.Ok(ownsMut && sn != null && sn.Length == 1 && string.Join("/", sn[0].StepKinds) == "Heal/AddStats" && sn[0].StepMelee[1] == 2, "wire.dns.tl43.bt1Flag1.coherentTruthRuntime.owned.kindsHeal_AddStats.rawMelee2", "owns=" + ownsMut + " snap=" + (sn == null ? -1 : sn.Length));
            ResetMine(); k0 = Now();
            claimed1 = DirectTactic(ctx, 0, card, target, out fired1);
            k1 = Now(); atAfter1 = target.Attack == 4 && target.RangedAttack == 1 && target.Armor == 0 && target.Health == 4 && target.MaxHealth == 4 && TempCount(target) == 1;
            claimed2 = DirectTactic(ctx, 0, card, target, out fired2);
            atAfter2 = target.Attack == 6 && TempCount(target) == 2;   // 第二次施放：又一条独立记录 +2（⛔ 不合并成一条 +4）
            EndAndPump(ctx); eotBack = ctx.Active == 1 && target.Attack == 2 && TempCount(target) == 0;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { lg1.buff.doNotStack = oldDto; if (spec1 != null) spec1.DoNotStack = oldRt; }
        restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && claimed1 && fired1 == 2 && atAfter1 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k1, 1, 2, 2, 0, 0, 1, 3, 1, 0),
            "wire.dns.tl43.firstCast.bt1DoNotStack1.executed.heal1to4.attack2to4.EOTtemp1.runs1_steps2_hits2_heals1_actual3_stat1", "err=" + (err ?? "-") + " claimed=" + claimed1 + " fired=" + fired1 + " atk=" + target.Attack + " temp=" + TempCount(target) + " " + KD(k1));
        R.Ok(claimed2 && fired2 == 1 && atAfter2 && eotBack, "wire.dns.tl43.secondCast.separateSecondRecord.attack6.temp2.afterOwnEndTurn.attack2.temp0.zeroStateLeft", "claimed2=" + claimed2 + " fired2=" + fired2 + " atk=" + target.Attack + " temp=" + TempCount(target));
        R.Ok(restored && lg1.buff.doNotStack == oldDto && spec1 != null && spec1.DoNotStack == oldRt, "wire.dns.tl43.positive.restoredTruthAndRuntimeOwnedAgain", "restored=" + restored);
        ResetMine();

        // 漂移：只改 truth DTO（运行期仍 0）→ 闸 Pass/形状可解码，但 runtime abilityBuffs.DoNotStack=0≠truth1 ⇒ Drift 恰一次、不认领、零执行。
        ResetMine(); err = null; bool od = true, second = true; int snapLen = -1; Kit kd = new Kit();
        try
        {
            lg1.buff.doNotStack = 1;
            od = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { lg1.buff.doNotStack = oldDto; }
        kd = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && !od && !second && snapLen == 0 && restored && kd.Drift == 1 && kd.Runs == 0 && kd.Steps == 0 && kd.Hits == 0 && kd.Declined == 0 && kd.Heals == 0 && kd.StatHits == 0,
            "wire.dns.tl43.truthOnlyFlag1.runtimeProjectionDriftOnce.notClaimed.zeroExec.restored", "err=" + (err ?? "-") + " drift=" + kd.Drift + " " + KD(kd) + " restored=" + restored);
        ResetMine();

        // 负例：bt1 doNotStack=1 但夹带 permanentBuff=1（其它旗标仍严查）→ 静默拒认、零 Drift。
        int oldPerm = lg1.buff.permanentBuff; err = null; bool o1 = true; int sl1 = -1; Kit kn = new Kit();
        try { lg1.buff.doNotStack = 1; lg1.buff.permanentBuff = 1; o1 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); sl1 = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length; }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { lg1.buff.doNotStack = oldDto; lg1.buff.permanentBuff = oldPerm; }
        kn = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && !o1 && sl1 == 0 && restored && AllZero(kn), "wire.dns.tl43.flag1PlusPermanentBuffOtherFieldCaught.silentReject.zeroDrift.restored", "err=" + (err ?? "-") + " " + KD(kn));

        // 边界：doNotStack 域外值 2 / -1 → 闸 Unsupported ⇒ 静默拒认零 Drift。
        int[] badv = { 2, -1 };
        for (int i = 0; i < badv.Length; i++)
        {
            ResetMine(); err = null; bool o = true; int sl = -1; Kit kb = new Kit();
            try { lg1.buff.doNotStack = badv[i]; o = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); sl = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length; }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { lg1.buff.doNotStack = oldDto; }
            kb = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            R.Ok(err == null && !o && sl == 0 && restored && AllZero(kb), "wire.dns.tl43.flagOutOfDomain" + badv[i] + ".silentNotMine.zeroDrift.restored", "err=" + (err ?? "-") + " " + KD(kb));
        }
        ResetMine();

        // 负例：ca20 休眠 buff 残形不接 doNotStack 闸（TL43 lg0 dormant bt1 health+3）→ 仍拒。
        int oldDorm = lg0.buff.doNotStack; err = null; bool oD = true; int slD = -1; Kit kdo = new Kit();
        try { lg0.buff.doNotStack = 1; oD = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); slD = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length; }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { lg0.buff.doNotStack = oldDorm; }
        kdo = Now(); restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(err == null && !oD && slD == 0 && restored && AllZero(kdo), "wire.dns.tl43.dormantCa20BuffFlag1.stillStrict.zeroDrift.restored", "err=" + (err ?? "-") + " " + KD(kdo));
        ResetMine();

        // 负例：bt3 addTrait 行 doNotStack=1 仍按旧严格中性拒（ASH50 row1 bt3 trait985）。
        var ash = Get("ASH50"); var atc = CardAbilitiesTruth.Find("ASH50");
        if (ash != null && atc != null)
        {
            var ab = atc.abilities[0].logic[1].buff; int od1 = ab.doNotStack; bool oA = true; err = null; int slA = -1; Kit ka = new Kit();
            try { ab.doNotStack = 1; oA = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ash); slA = RuleCore.StructuredAtomRowComposerSnapshotForTest(ash).Length; }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { ab.doNotStack = od1; }
            ka = Now(); bool rr = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ash);
            R.Ok(err == null && atc.abilities[0].logic[1].buff.buffType == 3 && !oA && slA == 0 && rr && AllZero(ka), "wire.dns.ASH50.bt3AddTraitFlag1.notOpened.silentReject.zeroDrift.restored", "err=" + (err ?? "-") + " " + KD(ka));
        }
        else R.Ok(false, "wire.dns.ASH50.setup", "missing");
        ResetMine();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §6 生产接线 · 线 C 付费帧（SOR53 body ta0残格放行 / paids 仍严格；SOR7 targetCriteria 接闸但 doNotStack bt1 未接付费行仍严格）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void WirePaid(OwnerAssertReporter R)
    {
        ResetMine();
        var sor53 = Get("SOR53"); var t53 = CardAbilitiesTruth.Find("SOR53");
        if (sor53 == null || t53 == null || t53.abilities.Length < 2) { R.Ok(false, "wire.paidTactic.SOR53.setup", "missing"); return; }
        bool baseOwn = RuleCore.LineCPaidTacticFrameOwnsForTest(sor53);
        R.Ok(baseOwn && RuleCore.LineCPaidTacticFrameSnapshotForTest(sor53) != null, "wire.paidTactic.SOR53.baselineOwned", "own=" + baseOwn);
        var a0 = t53.abilities[0]; var o0 = a0.targetCriteria; var a1 = t53.abilities[1]; var o1 = a1.targetCriteria;
        bool owns = false, restored = false; string err = null;
        try
        {
            a0.targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1 };   // body ta0 residual
            owns = RuleCore.LineCPaidTacticFrameOwnsForTest(sor53);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { a0.targetCriteria = o0; }
        R.Ok(err == null && owns, "wire.paidTactic.SOR53.bodyTa0Residual.gatePass.stillOwned", "err=" + (err ?? "-") + " owns=" + owns);
        err = null; owns = true;
        try
        {
            a0.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 };
            owns = RuleCore.LineCPaidTacticFrameOwnsForTest(sor53);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { a0.targetCriteria = o0; }
        R.Ok(err == null && !owns, "wire.paidTactic.SOR53.bodyTa10Filtered.unsupported.notOwned", "err=" + (err ?? "-") + " owns=" + owns);
        err = null; owns = true;
        try
        {
            a1.targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1 };   // paid ability ta0 residual：本版不放宽
            owns = RuleCore.LineCPaidTacticFrameOwnsForTest(sor53);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { a1.targetCriteria = o1; }
        restored = RuleCore.LineCPaidTacticFrameOwnsForTest(sor53);
        R.Ok(err == null && !owns && restored, "wire.paidTactic.SOR53.paidAbilityResidual.remainsStrictNeutral.notOwned.restored", "err=" + (err ?? "-") + " owns=" + owns + " restored=" + restored);
        R.Ok(AllZero(Now()), "wire.paidTactic.ownsForTest.readOnlyNoV23Counters", KD(Now()));

        // 付费单位帧 SOR7（trigger605 ca40 bt1 addStats）：targetCriteria 残格 ta0 放行；ta30 仍拒；doNotStack=1 一致注入放行。
        var sor7 = Get("SOR7"); var t7 = CardAbilitiesTruth.Find("SOR7");
        if (sor7 == null || t7 == null) { R.Ok(false, "wire.paidUnit.SOR7.setup", "missing"); return; }
        var a7 = t7.abilities[0]; var ob7 = a7.targetCriteria; var b7 = a7.logic[0].buff; int od7 = b7.doNotStack; var sp7 = BuffSpec(sor7, 0, 0, false); int ort7 = sp7 != null ? sp7.DoNotStack : -1;
        bool bOwn7 = RuleCore.LineCPaidFrameOwnsForTest(sor7);
        R.Ok(bOwn7 && sp7 != null && ort7 == 0, "wire.paidUnit.SOR7.baselineOwned.runtimeSpecDns0", "own=" + bOwn7 + " rt=" + ort7);
        err = null; owns = false;
        try { a7.targetCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeMinions = 1 }; owns = RuleCore.LineCPaidFrameOwnsForTest(sor7); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { a7.targetCriteria = ob7; }
        R.Ok(err == null && owns, "wire.paidUnit.SOR7.targetTa0Residual.gatePass.stillOwned", "err=" + (err ?? "-") + " owns=" + owns);
        err = null; owns = true;
        try { a7.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; owns = RuleCore.LineCPaidFrameOwnsForTest(sor7); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { a7.targetCriteria = ob7; }
        R.Ok(err == null && !owns, "wire.paidUnit.SOR7.targetTa30.unsupported.notOwned", "err=" + (err ?? "-") + " owns=" + owns);
        // 边界（保守边界）：线 C 付费帧的运行期投影不审计 abilityBuffs.DoNotStack；本轮 doNotStack bt1 只接内置 ca30 主动 AddStats，付费 ca40 buffSelf 仍严格中性：
        // 即便 truth+runtime 一致置 1 也保持 NotOwned（旧 B524 SOR7 负例不红；纯模型对它仍 Pass separate，是否开放交主对话）。
        bool dnsOwn = true, beforeDns = RuleCore.LineCPaidFrameOwnsForTest(sor7); err = null; string modelCode = null;
        try
        {
            b7.doNotStack = 1; if (sp7 != null) sp7.DoNotStack = 1;
            modelCode = Dns(b7).Code;
            dnsOwn = RuleCore.LineCPaidFrameOwnsForTest(sor7);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { b7.doNotStack = od7; if (sp7 != null) sp7.DoNotStack = ort7; }
        bool dnsRestored = RuleCore.LineCPaidFrameOwnsForTest(sor7);
        R.Ok(err == null && beforeDns && !dnsOwn && dnsRestored && modelCode == AtomGateStackCriteria.CodeDnsBt1Separate, "wire.paidUnit.SOR7.bt1DoNotStack1.modelPassesButPaidUnitFrameNotWired.stillNotOwned.restored", "err=" + (err ?? "-") + " before=" + beforeDns + " dnsOwn=" + dnsOwn + " restored=" + dnsRestored + " model=" + modelCode);

        // 付费单位帧 ASH24 row1 是 bt3 addTrait：doNotStack=1 仍拒（旧负例保持）。
        var ash24 = Get("ASH24"); var t24 = CardAbilitiesTruth.Find("ASH24");
        if (ash24 != null && t24 != null)
        {
            var b24 = t24.abilities[0].logic[1].buff; int od24 = b24.doNotStack; bool o24 = true; err = null;
            try { b24.doNotStack = 1; o24 = RuleCore.LineCPaidFrameOwnsForTest(ash24); }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { b24.doNotStack = od24; }
            bool r24 = RuleCore.LineCPaidFrameOwnsForTest(ash24);
            R.Ok(err == null && b24.buffType == 3 && !o24 && r24, "wire.paidUnit.ASH24.bt3Flag1.notOpened.stillNotOwned.restored", "err=" + (err ?? "-") + " o=" + o24 + " r=" + r24);
        }
        else R.Ok(false, "wire.paidUnit.ASH24.setup", "missing");
        R.Ok(AllZero(Now()), "wire.paidUnit.ownsForTest.readOnlyNoV23Counters", KD(Now()));
        ResetMine();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  §7 自然认领影响面（live pool 只读枚举）：Δ0 与原因
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionImpact(OwnerAssertReporter R)
    {
        ResetMine();
        // doNotStack 12 张池内卡（真值/runtime 均带旗标）均未被三帧认领：全部另有先行结构闸（cardTraits/maxTargets/cardType/多 ability/未注册目标形状…）。
        string[] dnsPool = { "26d4ded12b28a3742b5c8fc155e29803", "38871853fabb5244d8148766829230cd", "461354d98aa5e3142afa4eb4922e5456", "851f73daf747eb642934a16429b391db", "9e0eecf8cb9a8df49bf18cc5d9051109", "DA68", "GOF2", "SW25", "UM86", "b14d1db2b0730d649b3bec35af100363", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc" };
        var dnsOwned = new List<string>();
        for (int i = 0; i < dnsPool.Length; i++)
        {
            var c = Get(dnsPool[i]); if (c == null) { R.Ok(false, "impact.dns.poolMissing." + dnsPool[i], "missing"); continue; }
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) || RuleCore.LineCPaidTacticFrameOwnsForTest(c) || RuleCore.LineCPaidFrameOwnsForTest(c)) dnsOwned.Add(dnsPool[i]);
        }
        R.Ok(dnsOwned.Count == 5 && dnsOwned[0] == "461354d98aa5e3142afa4eb4922e5456" && dnsOwned[1] == "9e0eecf8cb9a8df49bf18cc5d9051109" && dnsOwned[2] == "b14d1db2b0730d649b3bec35af100363" && dnsOwned[3] == "e874c2bd84895e64694daa44bd5fd5c2" && dnsOwned[4] == "ef596edae1828bd46bfc4348535a3acc", "impact.dns.12PoolCards.onlyHardwiredDestructionS515BuffOthers3AndMasterOfDeathwingS513BuffOthers2Claimed.othersUnclaimed", "owned=" + string.Join(",", dnsOwned.ToArray()));
        var mol = Get("9e0eecf8cb9a8df49bf18cc5d9051109"); var storm = Get("851f73daf747eb642934a16429b391db");
        string dMol = mol == null ? "null" : RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(mol);
        string dStorm = storm == null ? "null" : RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(storm);
        R.Ok(dMol.IndexOf("cardTraits", StringComparison.Ordinal) >= 0 && dStorm.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0, "impact.dns.blockersOtherThanFlag.masterOfDeathwingCardTraits.stormMaxTargets1", dMol + " || " + dStorm);

        // ability.targetCriteria normal 非中性：运行期池 86 卡；本版闸只 Pass ta0 残格 13 池卡。会话513 合并世界实测：86 卡中仅 a84a5b49…（damage2 区间伤）被正当认领，ta0 残格 13 卡中仅同卡被认领 ⇒ 其余 12 仍未认领（其余原阻断结论不变）。
        int nn = 0; var newOwned = new List<string>();
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null) continue; var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.abilities == null) continue;
            bool non = false; for (int a = 0; a < tc.abilities.Length; a++) { var ab = tc.abilities[a]; if (ab != null && !AtomGateStackCriteria.AtomGateCriteriaStrictNeutralForTest(ab.targetCriteria)) { non = true; break; } }
            if (!non) continue; nn++;
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) || RuleCore.LineCPaidTacticFrameOwnsForTest(c) || RuleCore.LineCPaidFrameOwnsForTest(c)) newOwned.Add(c.Id);
        }
        // 会话516 范围更新（eventctx_exec 合入）：非中性 ability.targetCriteria 池 86 卡中 EC40 现由 EventCtx.FollowUpSchedule 帧正当整卡认领（kinds=LineA.FixedDamage/EventCtx.FollowUpSchedule），连同 a84a… 共 2 张被认领，其余 84 仍不认领。
        R.Ok(nn == 86 && newOwned.Count == 2 && newOwned[0] == "a84a5b49f0ca9144585058db6987c2a0" && newOwned[1] == "EC40", "impact.abilityTc.pool86NonNeutralCards.onlyA84aNowClaimedByS513Damage2.othersUnclaimed", "n=" + nn + " owned=" + string.Join(",", newOwned.ToArray()));
        string[] ta0Pool = { "AM56", "BL6", "GOF104", "GOF20", "GOF77", "SAU2", "SAU75", "SOR49", "SW14", "TL24", "TL69", "TL70", "a84a5b49f0ca9144585058db6987c2a0" };
        int ta0StillNot = 0;
        for (int i = 0; i < ta0Pool.Length; i++)
        {
            var c = Get(ta0Pool[i]); if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && !RuleCore.LineCPaidTacticFrameOwnsForTest(c) && !RuleCore.LineCPaidFrameOwnsForTest(c)) ta0StillNot++;
        }
        R.Ok(ta0StillNot == 12, "impact.abilityTc.pool13Ta0ResidualCards.12StillNotClaimed.a84aNowClaimedByDamage2", "stillNot=" + ta0StillNot);
        string dSau = Get("SAU75") == null ? "null" : RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(Get("SAU75"));
        string dSor = Get("SOR49") == null ? "null" : RuleCore.StructuredAtomRowComposerCreateFixedFrameDiagForTest(Get("SOR49"));
        R.Ok(dSau.IndexOf("decodeFail", StringComparison.Ordinal) >= 0 && dSau.IndexOf("LineA.CreateFixed multiplier 非中性", StringComparison.Ordinal) >= 0 && dSor.IndexOf("decodeFail", StringComparison.Ordinal) >= 0 && dSor.IndexOf("LineA.BuffMana ca60 multiplier 非缺席/any", StringComparison.Ordinal) >= 0,
            "impact.abilityTc.SAU75_SOR49.nowPassAbilityGate.blockedLaterAtRowCompanion.CreateFixedOrBuffManaDynamicMultiplier.notHalfExecuted", "SAU75=" + dSau + " || SOR49=" + dSor);
        R.Ok(AllZero(Now()), "impact.scan.readOnly.zeroCountersZeroDrift", KD(Now()));
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("MODEL_ABILITY", delegate { SectionModelAbility(R); });
            R.Section("MODEL_DONOTSTACK", delegate { SectionModelDoNotStack(R); });
            R.Section("TRUTH_DATA", delegate { SectionTruthData(R); });
            R.Section("WIRE_BUILTIN_ABILITY", delegate { WireAbilityBuiltin(R); });
            R.Section("WIRE_BUILTIN_DONOTSTACK", delegate { WireDnsBuiltin(R); });
            R.Section("WIRE_PAID", delegate { WirePaid(R); });
            R.Section("IMPACT", delegate { SectionImpact(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
