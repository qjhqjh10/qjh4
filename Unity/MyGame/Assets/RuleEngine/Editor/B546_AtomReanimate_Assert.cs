// B546_AtomReanimate_Assert.cs — 会话511 · Wave4 线 reanimate · v23–v24 通用原子组合器 ca430 reanimate（LineA.Reanimate + linea_ta10_only_remnants + 帧 linea_reanimate_tactic）· 只做基础框架正确性，不落卡台账
//
// 被测 = StructuredAbility_AtomComposer_LineA_Reanimate.cs（适配器 / handler / 入口帧 / 独立计数 / ForTest 诊断口）
//        + StructuredAbility_AtomEngine_V24_LineA.cs（槽注册 3 行）+ StructuredAbility_AtomComposer.cs（Reset 追加归零本原子计数）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；clean 旁证）：
//   · AbilityLogic__PlayAbility.c:1738-1765（case 0x1ae=430）：逐 possibleTargets 调 AddTransformFromRemnant(target[i], wait=(i==count-1), priority, checkIfCasterInPlay, thisCard, blockPlayerActions)；同行其它载荷不读。
//   · BattleManager__AddTransformFromRemnant.c:36-100：SetLeavingRemnant → BattleAction(0x48) → AddAutoActionToQueue。
//   · BattleManager__ResolveTransformFromRemnant.c:85-92 + DisplayClass555_0 b__0.c:8-35：SetAsUnitTransforming → TransformFromRemnant → onComplete：ResetToValuesInHand(true)→BroadcastUnitReanimated→SetAsUnitInPlay→…→CheckStun→UpdateFigures→BroadcastWhileInPlay→UpdateCardEffects。
//   · CardScript__TransformFromRemnant.c:10-13：清 +0x65（残骸两位）+ UI 回正 + UpdateHealthText。
//   · BattleManagerSupport__BroadcastUnitReanimated.c:20-68 + CardScript__ReactToUnitReanimated.c:6-7：Signal.Raise；unitsInPlay/双方手牌触发 570 Reanimated。
// 夹具：A) live truth 全池普查 ca430 行/570 行；自然认领集合；旧 v23 卡不变。
//       B) 合成 DTO 正/负/边界解码（修饰/倍率/兄弟载荷/目标封闭形）。
//       C) 真 live truth 行：SAU41/27a4/SAU49 走自然 v23 入口全链（残骸翻回、同对象同槽、满血、进场状态、Deploy(Reanimate) 信号、成就计数、0 RNG、计数）；
//          SAU11 ab1 行级随机裁剪（maxTargets=1>候选 ⇒ 恰好 1 次 RNG）；SAU19 ab1 行级正例；SAU20/SAU40 行级拒认。
//       D) 合成 DTO 直调：非法 chosen（非残骸/敌方残骸/离场残骸/null）、二次调用不重复翻、全量档。
//       E) 运行期投影漂移（改运行期 TriggerAbilityIndices）：帧 Drift 一次、整卡 false、零计数零状态零 RNG；还原恢复。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B546_AtomReanimate_Assert
{
    const string Tag = "B546ATOMREANIM";
    const int SeedBase = 546000;
    const string IdReanimate = "27a4b748a7bf358499f038aa09895ead";
    const string IdSau10 = "SAU10", IdSau8 = "SAU8", IdSau9 = "SAU9", IdSau4 = "SAU4";
    const string IdSau3 = "SAU3", IdSau22 = "SAU22", IdSau37 = "SAU37", IdSau71 = "SAU71";
    const string IdSau11 = "SAU11", IdSau19 = "SAU19", IdSau20 = "SAU20", IdSau40 = "SAU40", IdSau41 = "SAU41", IdSau49 = "SAU49", IdSau61 = "SAU61";
    static List<CardDef> _pool;

    // ── 计数访问器（本原子独立 + 内核九计数 + 旧 _atomKit；全只读 ForTest）──────────────────────────────────
    sealed class Kit
    {
        public int OE, OStep, OA, OStun, OBuff, ODecl, ODrift;                                  // 旧 _atomKit
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;   // v23 内核
        public int RRows, RTargets, RReanim, RSkipNull, RSkipNotRem, RSkipOff, RLastTa, RLastCnt; // 本原子独立
    }
    static Kit Now()
    {
        return new Kit
        {
            OE = RuleCore.StructuredAtomExecutionsForTest, OStep = RuleCore.StructuredAtomStepsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OStun = RuleCore.StructuredAtomStunnedForTest, OBuff = RuleCore.StructuredAtomBuffedForTest, ODecl = RuleCore.StructuredAtomDeclinedForTest, ODrift = RuleCore.StructuredAtomDriftRejectsForTest,
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest, Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest,
            Heals = RuleCore.StructuredAtomRowComposerHealsForTest, HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            RRows = RuleCore.StructuredAtomReanimateRowsForTest, RTargets = RuleCore.StructuredAtomReanimateTargetsForTest, RReanim = RuleCore.StructuredAtomReanimateReanimatedForTest, RSkipNull = RuleCore.StructuredAtomReanimateSkippedNullForTest, RSkipNotRem = RuleCore.StructuredAtomReanimateSkippedNotRemnantForTest, RSkipOff = RuleCore.StructuredAtomReanimateSkippedOffBoardForTest,
            RLastTa = RuleCore.StructuredAtomReanimateLastTaForTest, RLastCnt = RuleCore.StructuredAtomReanimateLastTargetCountForTest,
        };
    }
    static bool KernelSame(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits; }
    static bool OthersSame(Kit a, Kit b) { return a.OE == b.OE && a.OStep == b.OStep && a.OA == b.OA && a.OStun == b.OStun && a.OBuff == b.OBuff && a.ODecl == b.ODecl && a.ODrift == b.ODrift; }
    static bool OwnZero(Kit a) { return a.RRows == 0 && a.RTargets == 0 && a.RReanim == 0 && a.RSkipNull == 0 && a.RSkipNotRem == 0 && a.RSkipOff == 0; }
    static bool NothingMoved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OwnZero(a) && a.OE == 0 && a.OStep == 0 && a.OA == 0 && a.OStun == 0 && a.OBuff == 0 && a.ODecl == 0 && a.ODrift == 0; }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " healActual=" + a.HealActual + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] own[rows=" + a.RRows + " targets=" + a.RTargets + " reanim=" + a.RReanim + " skipNull=" + a.RSkipNull + " skipNotRem=" + a.RSkipNotRem + " skipOff=" + a.RSkipOff + " lastTa=" + a.RLastTa + " lastCnt=" + a.RLastCnt + "] old[oe=" + a.OE + "/" + a.OStep + "/" + a.OA + "/" + a.OStun + "/" + a.OBuff + "/" + a.ODecl + "/drift" + a.ODrift + "]"; }
    static bool DeltaOwn(Kit b, Kit a, int rows, int targets, int reanim, int skipNull, int skipNotRem, int skipOff) { return a.RRows - b.RRows == rows && a.RTargets - b.RTargets == targets && a.RReanim - b.RReanim == reanim && a.RSkipNull - b.RSkipNull == skipNull && a.RSkipNotRem - b.RSkipNotRem == skipNotRem && a.RSkipOff - b.RSkipOff == skipOff; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }

    // ── 夹具 ────────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B546_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef ForeignUnit(string id, int attack, int health) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 1, null, subtype: "Infantry"); c.AttachKeywordId(5); return c; }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B546_HERO0") }, new List<CardDef> { Hero("B546_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    /// <summary>在场残骸夹具：直接放在施放方棋盘并把状态设成残骸形态（Health=1、SummonSickness/Exhausted=true —— 与真实翻面后的低血残骸同形）。</summary>
    static UnitState PlaceRemnant(BattleContext ctx, int p, int slot, CardDef card)
    {
        var u = Place(ctx, p, slot, card);
        if (u == null) return null;
        u.IsRemnant = true; u.Health = 1; u.SummonSickness = true; u.Exhausted = true;
        return u;
    }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 200) s = s.Substring(0, 200); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static int ReanimateDeploys(BattleContext ctx, int owner, int slot, int instanceId)
    {
        int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy && e.DeployFrom == DeploySource.Reanimate && e.Player == owner && e.Slot == slot && e.InstanceId == instanceId) n++; }
        return n;
    }

    // ── 合成 truth DTO ─────────────────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto OnlyRem(int maxTargets) { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, includeRemnants = 1, conditionsFilter = 340, maxTargets = maxTargets }; }
    static CardAbilitiesTruth.LogicDto Lg(CardAbilitiesTruth.CriteriaDto c) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 430, targetCriteria = c }; }
    static CardAbilitiesTruth.LogicDto Ta30Lg() { return Lg(Ta30()); }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerReanimateDecodeForTest(lg, out why); }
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
    static int ExecTruth(BattleContext ctx, int owner, string id, int ab, int lg, UnitState chosen, out string why) { return RuleCore.StructuredAtomRowComposerReanimateExecuteTruthRowForTest(ctx, owner, Get(id), ab, lg, chosen, out why); }
    static int ExecSynth(BattleContext ctx, int owner, CardAbilitiesTruth.LogicDto lg, UnitState chosen, out string why) { return RuleCore.StructuredAtomRowComposerReanimateExecuteSyntheticForTest(ctx, owner, Get(IdSau41), lg, chosen, out why); }

    // ==================================================================================================
    //  DATA：live truth 全池普查 ca430 / trigger570；自然认领集合；旧 v23 卡不变
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R)
    {
        ResetAll();
        var ca430 = new List<string>(); var trg570 = new List<string>();
        for (int ci = 0; ci < _pool.Count; ci++)
        {
            var c = _pool[ci]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.abilities == null) continue;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null) continue;
                if (ab.trigger == 570) trg570.Add(c.Id + "(" + ai + ")");
                if (ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++) if (ab.logic[li] != null && ab.logic[li].chosenAbility == 430) ca430.Add(c.Id + "(" + ai + "," + li + ")");
            }
        }
        ca430.Sort(StringComparer.Ordinal); trg570.Sort(StringComparer.Ordinal);
        string[] expCa = { IdReanimate + "(0,0)", IdSau11 + "(1,0)", IdSau19 + "(1,0)", IdSau20 + "(1,0)", IdSau40 + "(1,0)", IdSau41 + "(0,0)", IdSau49 + "(0,0)", IdSau61 + "(0,0)" };
        Array.Sort(expCa, StringComparer.Ordinal);
        string[] expTr = { IdSau22 + "(0)", IdSau3 + "(0)", IdSau37 + "(1)", IdSau4 + "(0)", IdSau71 + "(0)" };   // 可战池 1142 内 5 行 5 卡；truth 全 1351 另有教程卡 847acec…(0) 不在池内
        Array.Sort(expTr, StringComparer.Ordinal);
        R.Ok(string.Join(",", ca430.ToArray()) == string.Join(",", expCa), "data.census.ca430RowsExact8Across8Cards", string.Join(",", ca430.ToArray()));
        R.Ok(string.Join(",", trg570.ToArray()) == string.Join(",", expTr), "data.census.trigger570ReanimatedRowsPoolVisible5Cards(truthAll6InclTutorialNotInPool)", string.Join(",", trg570.ToArray()));
        R.Ok(Get(IdSau10) != null && Get(IdSau10).Faction == "Sautekh" && Get(IdSau41) != null && Get(IdSau41).CardType == 20 && Get(IdSau11) != null && Get(IdSau11).CardType == 0, "data.fixture.sau10IsSautekhUnit.sau41Tactic", "sau10Faction=" + (Get(IdSau10) != null ? Get(IdSau10).Faction : "null"));

        // 自然认领（只读门）：仅 27a4 Reanimate / SAU41 / SAU49 三卡三行；其余 ca430 卡零认领零 Drift。
        string[] claimedIds = { IdReanimate, IdSau41, IdSau49 };
        for (int i = 0; i < claimedIds.Length; i++)
        {
            ResetAll(); var c = Get(claimedIds[i]); string diag = RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(c);
            bool owned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string kinds = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            string cas = sn != null && sn.Length == 1 && sn[0].StepCa != null ? string.Join("/", Array.ConvertAll(sn[0].StepCa, x => x.ToString())) : "?";
            string expShape = claimedIds[i] == IdSau49 ? "LineA.Reanimate/linea_ta10_only_remnants" : "LineA.Reanimate/ta30_chosen";
            R.Ok(diag == "ok: " + expShape && owned && kinds == "LineA.Reanimate" && cas == "430" && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "data.naturalClaimed." + claimedIds[i] + ".LineA.Reanimate/430.zeroDrift", "diag=" + diag + " owned=" + owned + " kinds=" + kinds + " ca=" + cas + " drift=" + RuleCore.StructuredAtomRowComposerDriftForTest);
        }
        string[] unclaimed = { IdSau11, IdSau19, IdSau20, IdSau40, IdSau61 };
        string[] whyHead = { "cardType=0", "cardType=0", "cardType=0", "整卡 abilities 不是恰 1 条", "整卡 abilities 不是恰 1 条" };
        for (int i = 0; i < unclaimed.Length; i++)
        {
            ResetAll(); var c = Get(unclaimed[i]); string diag = RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(c);
            bool owned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            int ours = 0; if (sn != null) for (int k = 0; k < sn.Length; k++) if (sn[k].StepKinds != null) for (int j = 0; j < sn[k].StepKinds.Length; j++) if (sn[k].StepKinds[j] == "LineA.Reanimate") ours++;
            R.Ok(diag.StartsWith("decodeFail: " + whyHead[i], StringComparison.Ordinal) && !owned && ours == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "data.unclaimed." + unclaimed[i] + ".notOurFrame.zeroOurs.zeroDrift", "diag=" + diag + " owned=" + owned + " ours=" + ours + " drift=" + RuleCore.StructuredAtomRowComposerDriftForTest);
        }
        ResetAll(); var k0 = Now();
        R.Ok(NothingMoved(k0), "data.enumerateOnly.zeroCountersZeroDrift", KD(k0));

        // 旧 v23 认领集合本批不变（抽样 TL45 = AddTrait/AddStats）；仅只读门零计数。
        var tl45 = Get("TL45"); var st45 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45); var sn45 = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45);
        string kinds45 = sn45 != null && sn45.Length == 1 && sn45[0].StepKinds != null ? string.Join("/", sn45[0].StepKinds) : "?";
        R.Ok(st45 && kinds45 == "AddTrait/AddStats" && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && NothingMoved(Now()), "data.oldV23.TL45.stillAddTrait+AddStats.zeroCounters", "kinds=" + kinds45 + " " + KD(Now()));
        // 已被既有结构化 owner 认领的 ca430 卡（TalentGrant 认领 SAU19/SAU20 的 trigger46 ab0）：本帧不碰；门仍为 false（整卡不由 row composer 认领）。
        ResetAll(); var st19 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdSau19));
        R.Ok(!st19 && NothingMoved(Now()), "data.oldOwners.SAU19.rowComposerGateStillFalse.zeroOwnCounters", KD(Now()));
    }

    // ==================================================================================================
    //  DECODE_SYNTH：live truth 8 行 + 合成正/负/边界
    // ==================================================================================================
    static void SectionDecode(OwnerAssertReporter R)
    {
        ResetAll();
        string why;
        string d;
        d = TruthDec(IdReanimate, 0, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=30", "shape=ta30_chosen", "maxTargets=0"), "decode.truth.27a4.ab0lg0.accepted.ta30", d + " | " + why);
        d = TruthDec(IdSau41, 0, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=30", "shape=ta30_chosen", "maxTargets=0"), "decode.truth.SAU41.ab0lg0.accepted.ta30", d + " | " + why);
        d = TruthDec(IdSau49, 0, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=10", "shape=linea_ta10_only_remnants", "maxTargets=0"), "decode.truth.SAU49.ab0lg0.accepted.ta10OnlyRem.all", d + " | " + why);
        d = TruthDec(IdSau11, 1, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=10", "shape=linea_ta10_only_remnants", "maxTargets=1"), "decode.truth.SAU11.ab1lg0.rowShapeAccepted.ta10OnlyRem.max1(unit-card not claimed by tactic frame)", d + " | " + why);
        d = TruthDec(IdSau19, 1, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=30", "shape=ta30_chosen"), "decode.truth.SAU19.ab1lg0.rowShapeAccepted.ta30(unit-card not claimed)", d + " | " + why);
        d = TruthDec(IdSau61, 0, 0, out why); R.Ok(Acc(d, why, "ca=430", "ta=30", "shape=ta30_chosen"), "decode.truth.SAU61.ab0lg0.rowShapeAccepted.ta30(card has 2nd row ca320+2nd ability not claimed)", d + " | " + why);
        d = TruthDec(IdSau20, 1, 0, out why); R.Ok(Rej(d, why, "playersAffected=10"), "decode.truth.SAU20.ab1lg0.rejected.nonNeutralPlayersAffected10", d + " | " + why);
        d = TruthDec(IdSau40, 1, 0, out why); R.Ok(Rej(d, why, "buff 非中性") && (why ?? "").IndexOf("healthChange=3", StringComparison.Ordinal) >= 0, "decode.truth.SAU40.ab1lg0.rejected.nonNeutralSiblingBuffHealth+3", d + " | " + why);
        d = TruthDec(IdSau11, 0, 0, out why); R.Ok(NotMine(d, why, "≠430"), "decode.truth.SAU11.ab0lg0.notMine.ca320", d + " | " + why);
        d = TruthDec(IdSau40, 0, 0, out why); R.Ok(NotMine(d, why, "≠430"), "decode.truth.SAU40.ab0lg0.notMine.ca30", d + " | " + why);
        d = TruthDec(IdSau61, 0, 1, out why); R.Ok(NotMine(d, why, "≠430"), "decode.truth.SAU61.ab0lg1.notMine.ca320", d + " | " + why);
        d = TruthDec(IdSau61, 1, 0, out why); R.Ok(NotMine(d, why, "≠430"), "decode.truth.SAU61.ab1lg0.notMine.buff30", d + " | " + why);
        R.Ok(OwnZero(Now()) && Now().Runs == 0, "decode.truth.readOnlyNoCounters", KD(Now()));

        // ── 合成正例：ta30 纯 / ta10 onlyRemnants max0 / max1 ──
        d = Dec(Ta30Lg(), out why); R.Ok(Acc(d, why, "ta=30", "shape=ta30_chosen"), "decode.synth.ta30.pure.accepted", d + " | " + why);
        d = Dec(Lg(OnlyRem(0)), out why); R.Ok(Acc(d, why, "ta=10", "shape=linea_ta10_only_remnants", "maxTargets=0"), "decode.synth.onlyRem.max0.accepted", d + " | " + why);
        d = Dec(Lg(OnlyRem(1)), out why); R.Ok(Acc(d, why, "maxTargets=1"), "decode.synth.onlyRem.max1.accepted", d + " | " + why);
        // ── 修饰非中性 → Rejected ──
        var lg = Ta30Lg(); lg.playersAffected = 10; d = Dec(lg, out why); R.Ok(Rej(d, why, "playersAffected=10"), "decode.synth.mod.playersAffected10.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.playersAffected = 20; d = Dec(lg, out why); R.Ok(Rej(d, why, "playersAffected=20"), "decode.synth.mod.playersAffected20.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.furtherMultiplier = 2; d = Dec(lg, out why); R.Ok(Rej(d, why, "furtherMultiplier=2"), "decode.synth.mod.furtherMultiplier2.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.furtherMultiplier = -1; d = Dec(lg, out why); R.Ok(Rej(d, why, "furtherMultiplier=-1"), "decode.synth.mod.furtherMultiplierMinus1.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.chanceOfHappening = 50; d = Dec(lg, out why); R.Ok(Rej(d, why, "chanceOfHappening=50"), "decode.synth.mod.chance50.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.chanceOfHappening = 100; d = Dec(lg, out why); R.Ok(Rej(d, why, "chanceOfHappening=100"), "decode.synth.mod.chance100.rejected(no probability gate modelled)", d + " | " + why);
        lg = Ta30Lg(); lg.checkIfCasterInPlay = 1; d = Dec(lg, out why); R.Ok(Rej(d, why, "checkIfCasterInPlay=1"), "decode.synth.mod.checkIfCasterInPlay1.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.multiplier = OnlyRem(0); d = Dec(lg, out why); R.Ok(Rej(d, why, "multiplier 非缺席"), "decode.synth.mod.multiplierNonNeutral.rejected", d + " | " + why);
        // ── 同行兄弟载荷非中性 → Rejected（原版 ca430 支不读）──
        lg = Ta30Lg(); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "damage 非中性"), "decode.synth.payload.damage1.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 0, maxDamage = 0, damageType = 0, valueOptions = 0 }; d = Dec(lg, out why); R.Ok(Acc(d, why, "ca=430"), "decode.synth.payload.damageAllZero.accepted(neutral)", d + " | " + why);
        lg = Ta30Lg(); lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "heal 非中性"), "decode.synth.payload.heal1.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 3 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "buff 非中性"), "decode.synth.payload.buffAddStats.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 980, healthChange = 3 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "buff 非中性"), "decode.synth.payload.buffAddTrait.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 1 }, playersAffected = 10 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "handBuff 非中性"), "decode.synth.payload.handBuff.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; d = Dec(lg, out why); R.Ok(Rej(d, why, "manaBuff 非中性"), "decode.synth.payload.manaBuff.rejected", d + " | " + why);
        lg = Ta30Lg(); lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "SAU1" } }; d = Dec(lg, out why); R.Ok(Rej(d, why, "summon 非中性"), "decode.synth.payload.summon.rejected", d + " | " + why);
        // ── 目标封闭形：ta30 夹带筛选 / ta10 onlyRemnants 任一格不符 → 不认领 ──
        var c = Ta30(); c.includeMinions = 1; d = Dec(Lg(c), out why); R.Ok(d == "NotMine" || d == "Rejected", "decode.synth.target.ta30WithExtraInclude.rejectedOrNotMine", d + " | " + why);
        c = Ta30(); c.conditionsFilter = 340; d = Dec(Lg(c), out why); R.Ok(d == "NotMine" || d == "Rejected", "decode.synth.target.ta30WithCondition.rejectedOrNotMine", d + " | " + why);
        c = OnlyRem(0); c.conditionsFilter = 220; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "conditionsFilter=220"), "decode.synth.target.onlyRem.cond220.notMine", d + " | " + why);
        c = OnlyRem(0); c.conditionsFilter = 0; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "conditionsFilter=0"), "decode.synth.target.onlyRem.condMissing.notMine", d + " | " + why);
        c = OnlyRem(0); c.excludeCondition = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "excludeCondition=1"), "decode.synth.target.onlyRem.excludeCondition.notMine", d + " | " + why);
        c = OnlyRem(0); c.includeRemnants = 0; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "includeRemnants=0"), "decode.synth.target.onlyRem.includeRemnants0.notMine", d + " | " + why);
        c = OnlyRem(0); c.friendlyUnits = 0; c.enemyUnits = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "friendlyUnits=0"), "decode.synth.target.onlyRem.enemySide.notMine", d + " | " + why);
        c = OnlyRem(0); c.includeMinions = 0; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "includeMinions=0"), "decode.synth.target.onlyRem.includeMinions0.notMine", d + " | " + why);
        c = OnlyRem(0); c.includeHero = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "includeHero=1"), "decode.synth.target.onlyRem.includeHero1.notMine", d + " | " + why);
        c = OnlyRem(2); d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "maxTargets=2"), "decode.synth.target.onlyRem.maxTargets2.notMine", d + " | " + why);
        c = OnlyRem(1); c.targetSelectMethod = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "targetSelectMethod=1"), "decode.synth.target.onlyRem.selectMethod1.notMine", d + " | " + why);
        c = OnlyRem(0); c.keywordFilter = 5; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "keywordFilter=5"), "decode.synth.target.onlyRem.keywordFilter.notMine", d + " | " + why);
        c = OnlyRem(0); c.attackFilter = 2; c.attackFilterOption = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "attackFilter"), "decode.synth.target.onlyRem.attackFilter.notMine", d + " | " + why);
        c = OnlyRem(0); c.selectFromChooseResolution = 1; d = Dec(Lg(c), out why); R.Ok(NotMine(d, why, "selectFromChooseResolution=1"), "decode.synth.target.onlyRem.chooseResolution.notMine", d + " | " + why);
        lg = Ta30Lg(); lg.chosenAbility = 430 - 1; d = Dec(lg, out why); R.Ok(d == "NotMine", "decode.synth.notMine.ca429", d + " | " + why);
        R.Ok(OwnZero(Now()) && Now().Runs == 0 && Now().Drift == 0, "decode.synth.readOnlyNoCountersNoDrift", KD(Now()));
    }

    // ==================================================================================================
    //  EXEC_SYNTH：合成 DTO 直调 handler.ExecuteRow —— 非法目标边界 / 二次调用幂等 / 全量档
    // ==================================================================================================
    static void SectionExecSynth(OwnerAssertReporter R)
    {
        var sau41 = Get(IdSau41); var sau10 = Get(IdSau10); string why;
        // ── 非法 chosen：己方在场非残骸 → 跳过（不重置活单位）──
        ResetAll(); var ctx = Ctx(SeedBase + 1); var live = Place(ctx, 0, 1, sau10); int liveHp = live.Health; live.SummonSickness = false; live.Exhausted = false; int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int tally0 = ctx.Tally.ReanimatedOf(0); var k0 = Now();
        int fired = ExecSynth(ctx, 0, Ta30Lg(), live, out why); var k1 = Now();
        R.Ok(why == null && fired == 0 && live.IsRemnant == false && live.Health == liveHp && live.IsAlive && ReferenceEquals(ctx.Players[0].Board[1], live) && live.SummonSickness == false && live.Exhausted == false && ctx.Tally.ReanimatedOf(0) == tally0 && ctx.RandomNumbersIndex == ri0 && ctx.Signals.Count == 0, "execSynth.ta30.chosenLiveUnit.notRemnant.skippedZeroState", "fired=" + fired + " why=" + why + " hp=" + live.Health + " sick=" + live.SummonSickness);
        R.Ok(DeltaOwn(k0, k1, 1, 1, 0, 0, 1, 0) && KernelSame(k0, k1) && k1.RLastTa == 30 && k1.RLastCnt == 1 && RuleCore.StructuredAtomRowComposerRunsForTest == 0, "execSynth.ta30.chosenLiveUnit.ownCounters.rows1targets1skipNotRemnant1.kernelUntouched", KD(k1));

        // ── 非法 chosen：敌方残骸（不在施放方棋盘）→ 跳过 ──
        ResetAll(); ctx = Ctx(SeedBase + 2); var enemyRem = PlaceRemnant(ctx, 1, 1, sau10); ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Ta30Lg(), enemyRem, out why); k1 = Now();
        R.Ok(why == null && fired == 0 && enemyRem.IsRemnant && enemyRem.Health == 1 && ReferenceEquals(ctx.Players[1].Board[1], enemyRem) && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0, "execSynth.ta30.enemyRemnant.offCasterBoard.skippedZeroState", "fired=" + fired + " why=" + why + " isRem=" + enemyRem.IsRemnant + " hp=" + enemyRem.Health);
        R.Ok(DeltaOwn(k0, k1, 1, 1, 0, 0, 0, 1) && KernelSame(k0, k1), "execSynth.ta30.enemyRemnant.rows1targets1skipOffBoard1", KD(k1));

        // ── 非法 chosen：不在任何棋盘上的残骸对象 → 跳过 ──
        ResetAll(); ctx = Ctx(SeedBase + 3); var loose = new UnitState(ctx.NewInstance(sau10), false) { IsRemnant = true, Health = 1 }; ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Ta30Lg(), loose, out why); k1 = Now();
        R.Ok(why == null && fired == 0 && loose.IsRemnant && loose.Health == 1 && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0, "execSynth.ta30.offBoardRemnantObject.skippedZeroState", "fired=" + fired + " isRem=" + loose.IsRemnant + " hp=" + loose.Health);
        R.Ok(DeltaOwn(k0, k1, 1, 1, 0, 0, 0, 1) && KernelSame(k0, k1), "execSynth.ta30.offBoardRemnantObject.rows1targets1skipOffBoard1", KD(k1));

        // ── chosen == null（ta30 预解为空表）→ 本轮 0 目标，无效果零 RNG ──
        ResetAll(); ctx = Ctx(SeedBase + 4); var rem0 = PlaceRemnant(ctx, 0, 1, sau10); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Ta30Lg(), null, out why); k1 = Now();
        R.Ok(why == null && fired == 0 && rem0.IsRemnant && rem0.Health == 1 && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0 && ctx.RandomNumbersIndex == ri0, "execSynth.ta30.nullChosen.emptyTargets.zeroEffectZeroRng", "fired=" + fired + " why=" + why);
        R.Ok(DeltaOwn(k0, k1, 1, 0, 0, 0, 0, 0) && k1.RLastCnt == 0 && KernelSame(k0, k1), "execSynth.ta30.nullChosen.rows1targets0", KD(k1));

        // ── 正例 + 二次调用：同一残骸第一次翻回、第二次不再是残骸 ⇒ 0 命中零状态 ──
        ResetAll(); ctx = Ctx(SeedBase + 5); var rem = PlaceRemnant(ctx, 0, 2, sau10); ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Ta30Lg(), rem, out why); k1 = Now();
        bool firstOk = why == null && fired == 1 && !rem.IsRemnant && rem.IsAlive && rem.Health == sau10.Health && rem.MaxHealth == sau10.Health && rem.DeployedTurn == ctx.Turn && rem.SummonSickness && !rem.IsLeavingRemnant && ReferenceEquals(ctx.Players[0].Board[2], rem) && ctx.Tally.ReanimatedOf(0) == 1 && ReanimateDeploys(ctx, 0, 2, rem.InstanceId) == 1 && ctx.RandomNumbersIndex == ri0;
        R.Ok(firstOk, "execSynth.ta30.chosenRemnant.reanimatedInPlace.sameRefSameSlot.fullHealth.deployTurn.sickness.tally1.deploySignal1.zeroRng", "fired=" + fired + " why=" + why + " rem=" + rem.IsRemnant + " hp=" + rem.Health + "/" + rem.MaxHealth + " deployedTurn=" + rem.DeployedTurn + " sick=" + rem.SummonSickness + " tally=" + ctx.Tally.ReanimatedOf(0) + " sig=" + ReanimateDeploys(ctx, 0, 2, rem.InstanceId));
        R.Ok(DeltaOwn(k0, k1, 1, 1, 1, 0, 0, 0) && k1.RLastTa == 30 && k1.RLastCnt == 1 && KernelSame(k0, k1), "execSynth.ta30.first.ownCounters.rows1targets1reanim1.kernelUntouched", KD(k1));
        var k2 = Now(); ctx.ClearSignals(); int riAfter = ctx.RandomNumbersIndex;
        fired = ExecSynth(ctx, 0, Ta30Lg(), rem, out why); var k3 = Now();
        R.Ok(why == null && fired == 0 && !rem.IsRemnant && rem.Health == sau10.Health && ctx.Tally.ReanimatedOf(0) == 1 && ctx.Signals.Count == 0 && ctx.RandomNumbersIndex == riAfter, "execSynth.ta30.secondCallOnAlreadyReanimated.skippedZeroStateNoDoubleTally", "fired=" + fired + " isRem=" + rem.IsRemnant + " tally=" + ctx.Tally.ReanimatedOf(0) + " sig=" + ctx.Signals.Count);
        R.Ok(DeltaOwn(k2, k3, 1, 1, 0, 0, 1, 0) && k3.RLastCnt == 1, "execSynth.ta30.secondCall.skipNotRemnant1.notReanimated", KD(k3));

        // ── 合成 ta10 onlyRemnants maxTargets=0：多残骸全量翻回、非残骸/异阵营残骸/敌方残骸不入选、0 RNG ──
        ResetAll(); ctx = Ctx(SeedBase + 6); var f1 = ForeignUnit("B546_FOREIGN_A", 2, 3); var f2 = ForeignUnit("B546_FOREIGN_B", 2, 3);
        var ownA = PlaceRemnant(ctx, 0, 0, sau10); var ownB = PlaceRemnant(ctx, 0, 1, Get(IdSau8)); var ownLive = Place(ctx, 0, 2, Get(IdSau9)); ownLive.SummonSickness = false; ownLive.Exhausted = false; var ownForeignRem = PlaceRemnant(ctx, 0, 5, f1); var enemyRem2 = PlaceRemnant(ctx, 1, 0, sau10);
        ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Lg(OnlyRem(0)), null, out why); k1 = Now();
        R.Ok(why == null && fired == 2 && !ownA.IsRemnant && !ownB.IsRemnant && ownA.Health == sau10.Health && ownB.Health == Get(IdSau8).Health && ReferenceEquals(ctx.Players[0].Board[0], ownA) && ReferenceEquals(ctx.Players[0].Board[1], ownB), "execSynth.ta10OnlyRem.all.ownSautekhRemnantsBothReanimated.fullHealth", "fired=" + fired + " why=" + why + " ownA=" + ownA.IsRemnant + "/" + ownA.Health + " ownB=" + ownB.IsRemnant + "/" + ownB.Health);
        R.Ok(ownLive.IsRemnant == false && ownLive.Health == Get(IdSau9).Health && ownLive.SummonSickness == false && ownForeignRem.IsRemnant && ownForeignRem.Health == 1 && enemyRem2.IsRemnant && enemyRem2.Health == 1 && ctx.Tally.ReanimatedOf(0) == 2 && ctx.RandomNumbersIndex == ri0, "execSynth.ta10OnlyRem.all.nonRemnant.foreignRemnant.enemyRemnantUntouched.tally2.zeroRng", "ownLive=" + ownLive.IsRemnant + "/" + ownLive.Health + " foreignStillRem=" + ownForeignRem.IsRemnant + " enemyStillRem=" + enemyRem2.IsRemnant + " tally=" + ctx.Tally.ReanimatedOf(0) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(DeltaOwn(k0, k1, 1, 2, 2, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 2 && KernelSame(k0, k1) && ReanimateDeploys(ctx, 0, 0, ownA.InstanceId) == 1 && ReanimateDeploys(ctx, 0, 1, ownB.InstanceId) == 1, "execSynth.ta10OnlyRem.all.countersRows1Targets2Reanim2.deploySignalsForEach.zeroRng", KD(k1));

        // ── 边界：只有异阵营残骸 ∈ pool 但被 onlyRemnants(IsNecronRemnant) 过滤 ⇒ 0 目标 0 命中（仍是已认领行）──
        ResetAll(); ctx = Ctx(SeedBase + 7); var onlyForeign = PlaceRemnant(ctx, 0, 0, f1); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = ExecSynth(ctx, 0, Lg(OnlyRem(0)), null, out why); k1 = Now();
        R.Ok(why == null && fired == 0 && onlyForeign.IsRemnant && onlyForeign.Health == 1 && ctx.RandomNumbersIndex == ri0 && ctx.Tally.ReanimatedOf(0) == 0, "execSynth.ta10OnlyRem.onlyForeignRemnant.filteredOut.zeroTargetsZeroHit", "fired=" + fired + " why=" + why + " stillRem=" + onlyForeign.IsRemnant);
        R.Ok(DeltaOwn(k0, k1, 1, 0, 0, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 0 && KernelSame(k0, k1), "execSynth.ta10OnlyRem.emptyPool.rows1targets0reanim0", KD(k1));
    }

    // ==================================================================================================
    //  EXEC_TRUTH：真 truth 行走 handler.ExecuteRow；SAU11 随机裁剪；SAU19 行级正例；SAU20/SAU40 行级拒认
    // ==================================================================================================
    static void SectionExecTruth(OwnerAssertReporter R)
    {
        string why;
        // ── SAU11 ab1 lg0（ca430 ta10 onlyRemnants maxTargets=1）：3 个己方 Sautekh 残骸 ⇒ 随机裁剪恰取 1（共享 Resolver 掷 1 次）──
        ResetAll(); var ctx = Ctx(SeedBase + 10);
        var r1 = PlaceRemnant(ctx, 0, 0, Get(IdSau10)); var r2 = PlaceRemnant(ctx, 0, 1, Get(IdSau9)); var r3 = PlaceRemnant(ctx, 0, 2, Get(IdSau8));
        int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int tally0 = ctx.Tally.ReanimatedOf(0); var k0 = Now();
        int fired = ExecTruth(ctx, 0, IdSau11, 1, 0, null, out why); var k1 = Now();
        int leftRem = (r1.IsRemnant ? 1 : 0) + (r2.IsRemnant ? 1 : 0) + (r3.IsRemnant ? 1 : 0);
        int goneLive = (r1.IsRemnant ? 0 : 1) + (r2.IsRemnant ? 0 : 1) + (r3.IsRemnant ? 0 : 1);
        R.Ok(why == null && fired == 1 && leftRem == 2 && goneLive == 1 && ctx.Tally.ReanimatedOf(0) - tally0 == 1, "execTruth.SAU11.ab1lg0.ta10OnlyRem.max1.threeCandidates.randomTrimPickExactly1", "fired=" + fired + " why=" + why + " leftRem=" + leftRem + " tallyΔ=" + (ctx.Tally.ReanimatedOf(0) - tally0));
        R.Ok((ctx.RandomNumbersIndex - ri0) == 1, "execTruth.SAU11.ab1lg0.max1.threeCandidates.sharedResolverConsumedExactly1RandomDraw", "rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(DeltaOwn(k0, k1, 1, 1, 1, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 1 && KernelSame(k0, k1), "execTruth.SAU11.ab1lg0.ownCounters.rows1targets1reanim1.kernelUntouched(row-level only)", KD(k1));

        // ── SAU11 边界：候选数==maxTargets==1 ⇒ 不裁剪不掷骰 ──
        ResetAll(); ctx = Ctx(SeedBase + 11); var only = PlaceRemnant(ctx, 0, 0, Get(IdSau10)); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = ExecTruth(ctx, 0, IdSau11, 1, 0, null, out why); k1 = Now();
        R.Ok(why == null && fired == 1 && !only.IsRemnant && only.Health == Get(IdSau10).Health && ctx.RandomNumbersIndex == ri0 && ctx.Tally.ReanimatedOf(0) == 1, "execTruth.SAU11.ab1lg0.max1.oneCandidate.noTrim.zeroRng.reanimated", "fired=" + fired + " why=" + why + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " hp=" + only.Health);
        R.Ok(DeltaOwn(k0, k1, 1, 1, 1, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 1 && KernelSame(k0, k1), "execTruth.SAU11.oneCandidate.counters", KD(k1));

        // ── SAU19 ab1 lg0（ca430 ta30；单位 Rally 行，整卡不由本战术帧认领，仅行级能力正例）──
        ResetAll(); ctx = Ctx(SeedBase + 12); var rem19 = PlaceRemnant(ctx, 0, 1, Get(IdSau10)); ctx.ClearSignals(); k0 = Now();
        fired = ExecTruth(ctx, 0, IdSau19, 1, 0, rem19, out why); k1 = Now();
        R.Ok(why == null && fired == 1 && !rem19.IsRemnant && rem19.Health == Get(IdSau10).Health && rem19.SummonSickness && ReferenceEquals(ctx.Players[0].Board[1], rem19) && ctx.Tally.ReanimatedOf(0) == 1 && ReanimateDeploys(ctx, 0, 1, rem19.InstanceId) == 1, "execTruth.SAU19.ab1lg0.rowLevelPositive.ta30.chosenRemnantReanimated", "fired=" + fired + " why=" + why + " isRem=" + rem19.IsRemnant + " hp=" + rem19.Health + " tally=" + ctx.Tally.ReanimatedOf(0));
        R.Ok(DeltaOwn(k0, k1, 1, 1, 1, 0, 0, 0) && k1.RLastTa == 30 && KernelSame(k0, k1), "execTruth.SAU19.rowLevelPositive.counters", KD(k1));

        // ── SAU20 ab1 lg0：truth playersAffected=10 非中性 ⇒ 拒认零执行零状态 ──
        ResetAll(); ctx = Ctx(SeedBase + 13); var rem20 = PlaceRemnant(ctx, 0, 1, Get(IdSau10)); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = ExecTruth(ctx, 0, IdSau20, 1, 0, rem20, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.IndexOf("playersAffected=10", StringComparison.Ordinal) >= 0 && rem20.IsRemnant && rem20.Health == 1 && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0 && ctx.RandomNumbersIndex == ri0, "execTruth.SAU20.ab1lg0.rejectedNonNeutralPlayersAffected.zeroStateZeroRng", "fired=" + fired + " why=" + why);
        R.Ok(NothingMoved(Now()), "execTruth.SAU20.rejected.zeroCountersZeroDrift", KD(Now()));

        // ── SAU40 ab1 lg0：truth 同行 buff bt1 health+3 非中性 ⇒ 拒认零执行零状态（+3 不施放）──
        ResetAll(); ctx = Ctx(SeedBase + 14); var rem40 = PlaceRemnant(ctx, 0, 1, Get(IdSau10)); ctx.ClearSignals(); k0 = Now();
        fired = ExecTruth(ctx, 0, IdSau40, 1, 0, rem40, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.IndexOf("buff 非中性", StringComparison.Ordinal) >= 0 && rem40.IsRemnant && rem40.Health == 1 && rem40.MaxHealth == Get(IdSau10).Health && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0, "execTruth.SAU40.ab1lg0.rejectedNonNeutralBuff.zeroState.notReanimated.noHealthBuff", "fired=" + fired + " why=" + why + " hp=" + rem40.Health + "/" + rem40.MaxHealth);
        R.Ok(NothingMoved(Now()), "execTruth.SAU40.rejected.zeroCountersZeroDrift", KD(Now()));
    }

    // ==================================================================================================
    //  NATURAL：三张 live 卡走自然 v23 入口（StructuredAtomTryExecuteTacticForTest → TryExecuteStructuredAtomTactic → RowComposer → linea_reanimate_tactic）
    // ==================================================================================================
    static void NaturalSolo(OwnerAssertReporter R, string label, string cardId, int seed, int slot)
    {
        ResetAll();
        var card = Get(cardId); var tpl = Get(IdSau10); var bystanderTpl = Get(IdSau8);
        if (card == null || tpl == null || bystanderTpl == null) { R.Ok(false, "natural." + label + ".fixture", "missing card"); return; }
        var ctx = Ctx(seed + 0); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var rem = PlaceRemnant(ctx, 0, slot, tpl); var bystander = Place(ctx, 0, 5, bystanderTpl); bystander.SummonSickness = false; bystander.Exhausted = false;
        int otherSlot = slot == 1 ? 2 : 1; var otherRem = PlaceRemnant(ctx, 0, otherSlot, bystanderTpl);
        if (rem == null || bystander == null || otherRem == null) { R.Ok(false, "natural." + label + ".place", "place failed"); return; }
        int bHp = bystander.Health, oHp = otherRem.Health, h0Hp = p0.Warlord.Health, h1Hp = p1.Warlord.Health, eM = p0.MaxEnergy;
        int ri0 = ctx.RandomNumbersIndex; int tally0 = ctx.Tally.ReanimatedOf(0); int tally1 = ctx.Tally.ReanimatedOf(1); ctx.ClearSignals();
        var probe = new List<string>(); ctx.CardStateProbe = delegate (UnitState u) { probe.Add(u.CardStateOf(ctx).ToString()); };
        int ev0 = ctx.Events.Count; var k0 = Now();
        int fired = -7; bool claimed = false; string ex = "";
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, rem, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k1 = Now();
        R.Ok(ex == "" && claimed && fired == 1, "natural." + label + ".claimedByV23.fired1", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " " + Tail(ctx, ev0, 16));
        R.Ok(ReferenceEquals(p0.Board[slot], rem) && !rem.IsRemnant && rem.IsAlive && rem.Health == tpl.Health && rem.MaxHealth == tpl.Health && rem.DeployedTurn == ctx.Turn && rem.SummonSickness && !rem.IsLeavingRemnant, "natural." + label + ".target.sameObjectSameSlot.notRemnant.fullHealth(" + tpl.Health + ").deployedTurn.sickness", "sameRef=" + ReferenceEquals(p0.Board[slot], rem) + " isRem=" + rem.IsRemnant + " hp=" + rem.Health + "/" + rem.MaxHealth + " maxHealth=" + rem.MaxHealth + " deployedTurn=" + rem.DeployedTurn + " turn=" + ctx.Turn + " sick=" + rem.SummonSickness + " leaving=" + rem.IsLeavingRemnant);
        R.Ok(otherRem.IsRemnant && otherRem.Health == oHp && bystander.Health == bHp && !bystander.IsRemnant && bystander.SummonSickness == false && bystander.Exhausted == false && p1.Warlord.Health == h1Hp && p0.Warlord.Health == h0Hp && p0.MaxEnergy == eM && ctx.RandomNumbersIndex == ri0, "natural." + label + ".onlyChosenRemnantTouched.otherRemnantLiveBystanderHeroesEnergyUntouched.zeroRng", "otherRem=" + otherRem.IsRemnant + "/" + otherRem.Health + " bystander=" + bystander.Health + "/" + bystander.SummonSickness + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(ctx.Tally.ReanimatedOf(0) - tally0 == 1 && ctx.Tally.ReanimatedOf(1) == tally1 && ReanimateDeploys(ctx, 0, slot, rem.InstanceId) == 1 && ReanimateDeploys(ctx, 1, slot, rem.InstanceId) == 0, "natural." + label + ".tallyReanimated+1.oneDeploySignalWithSourceReanimate.onInstanceId", "tallyΔ=" + (ctx.Tally.ReanimatedOf(0) - tally0) + " sig=" + ReanimateDeploys(ctx, 0, slot, rem.InstanceId));
        R.Ok(probe.Count == 2 && probe[0] == CardStateOptions.inPlayTransforming.ToString() && probe[1] != probe[0], "natural." + label + ".cardStateProbe.markInPlayTransformingThenCleared", "probe=[" + string.Join(",", probe.ToArray()) + "]");
        R.Ok(DeltaOwn(k0, k1, 1, 1, 1, 0, 0, 0) && k1.RLastTa == 30 && k1.RLastCnt == 1 && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 1 && k1.Hits - k0.Hits == 1 && k1.Declined == k0.Declined && k1.Drift == 0 && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OthersSame(k0, k1), "natural." + label + ".counters.kernelRuns1Steps1Hits1.declined0.drift0.ownRows1Targets1Reanim1.oldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca430 reanimate（LineA.Reanimate · ta30_chosen") >= 1 && LogCount(ctx, "LineA.Reanimate）") >= 1 && LogCount(ctx, "v23 通用行序列组合结算完成 1 步") == 1, "natural." + label + ".logs.ownAtomThenKernelSummary", "own=" + LogCount(ctx, "ca430 reanimate（LineA.Reanimate · ta30_chosen") + " final=" + LogCount(ctx, "结算完成 1 步") + " " + Tail(ctx, ev0, 10));
        ctx.CardStateProbe = null;
    }

    static void SectionNatural(OwnerAssertReporter R)
    {
        NaturalSolo(R, IdReanimate, IdReanimate, SeedBase + 20, 1);
        NaturalSolo(R, IdSau41, IdSau41, SeedBase + 21, 2);

        // ── SAU49 Resurrection Orb：ta10 onlyRemnants 全量（maxTargets=0），chosen=null 不参与 —— 己方 Sautekh 在场残骸全部翻回 ──
        ResetAll();
        var sau49 = Get(IdSau49); var tplA = Get(IdSau10); var tplB = Get(IdSau8); var tplLive = Get(IdSau9); var foreign = ForeignUnit("B546_FOREIGN_C", 2, 3); var foreign2 = ForeignUnit("B546_FOREIGN_D", 2, 4);
        if (sau49 == null || tplA == null || tplB == null || tplLive == null) { R.Ok(false, "natural.SAU49.fixture", "missing"); return; }
        var ctx = Ctx(SeedBase + 22); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var ownA = PlaceRemnant(ctx, 0, 0, tplA); var ownB = PlaceRemnant(ctx, 0, 1, tplB); var ownLive = Place(ctx, 0, 2, tplLive); ownLive.SummonSickness = false; ownLive.Exhausted = false;
        var ownForeignRem = PlaceRemnant(ctx, 0, 5, foreign); var ownForeignLive = Place(ctx, 0, 3, foreign2); ownForeignLive.SummonSickness = false; ownForeignLive.Exhausted = false;
        var enemyRem = PlaceRemnant(ctx, 1, 0, tplA);
        int liveHp = ownLive.Health, fRemHp = ownForeignRem.Health, fLiveHp = ownForeignLive.Health, eHp = enemyRem.Health, h0Hp = p0.Warlord.Health, h1Hp = p1.Warlord.Health;
        int ri0 = ctx.RandomNumbersIndex; int tally0 = ctx.Tally.ReanimatedOf(0), tally1 = ctx.Tally.ReanimatedOf(1); ctx.ClearSignals();
        var probe = new List<string>(); ctx.CardStateProbe = delegate (UnitState u) { probe.Add(u.CardStateOf(ctx).ToString()); };
        int ev0 = ctx.Events.Count; var k0 = Now();
        int fired = -7; bool claimed = false; string ex = "";
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sau49, null, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k1 = Now();
        R.Ok(ex == "" && claimed && fired == 2, "natural.SAU49.claimedByV23.ta10OnlyRem.fired2(allFriendlySautekhRemnants)", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " " + Tail(ctx, ev0, 18));
        R.Ok(ReferenceEquals(p0.Board[0], ownA) && ReferenceEquals(p0.Board[1], ownB) && !ownA.IsRemnant && !ownB.IsRemnant && ownA.Health == tplA.Health && ownB.Health == tplB.Health && ownA.SummonSickness && ownB.SummonSickness && ownA.DeployedTurn == ctx.Turn && ownB.DeployedTurn == ctx.Turn, "natural.SAU49.bothSelectedRemnantsReanimatedInPlace.fullHealth.enterPlayState", "ownA=" + ownA.IsRemnant + "/" + ownA.Health + "/" + ownA.SummonSickness + " ownB=" + ownB.IsRemnant + "/" + ownB.Health + "/" + ownB.SummonSickness);
        R.Ok(!ownLive.IsRemnant && ownLive.Health == liveHp && ownLive.SummonSickness == false && ownLive.Exhausted == false && ownForeignRem.IsRemnant && ownForeignRem.Health == fRemHp && !ownForeignLive.IsRemnant && ownForeignLive.Health == fLiveHp && enemyRem.IsRemnant && enemyRem.Health == eHp && p0.Warlord.Health == h0Hp && p1.Warlord.Health == h1Hp, "natural.SAU49.filters.ownNonRemnantUntouched.ownForeignFactionRemnantExcluded.enemyRemnantUntouched.heroesUntouched", "ownLive=" + ownLive.IsRemnant + "/" + ownLive.Health + "/" + ownLive.SummonSickness + " foreignRem=" + ownForeignRem.IsRemnant + "/" + ownForeignRem.Health + " foreignLive=" + ownForeignLive.IsRemnant + "/" + ownForeignLive.Health + " enemyRem=" + enemyRem.IsRemnant + "/" + enemyRem.Health);
        R.Ok(ctx.Tally.ReanimatedOf(0) - tally0 == 2 && ctx.Tally.ReanimatedOf(1) == tally1 && ReanimateDeploys(ctx, 0, 0, ownA.InstanceId) == 1 && ReanimateDeploys(ctx, 0, 1, ownB.InstanceId) == 1 && ReanimateDeploys(ctx, 0, 5, ownForeignRem.InstanceId) == 0 && ReanimateDeploys(ctx, 1, 0, enemyRem.InstanceId) == 0, "natural.SAU49.tallyDelta2.deploySignalsOnlyForTwoReanimated", "tallyΔ=" + (ctx.Tally.ReanimatedOf(0) - tally0) + " sigA=" + ReanimateDeploys(ctx, 0, 0, ownA.InstanceId) + " sigB=" + ReanimateDeploys(ctx, 0, 1, ownB.InstanceId));
        R.Ok(ctx.RandomNumbersIndex == ri0, "natural.SAU49.maxTargets0.allRemnants.zeroRng", "rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(probe.Count == 4 && probe[0] == CardStateOptions.inPlayTransforming.ToString() && probe[1] == CardStateOptions.inPlay.ToString() && probe[2] == CardStateOptions.inPlayTransforming.ToString() && probe[3] == CardStateOptions.inPlay.ToString(), "natural.SAU49.cardStateProbe.perTarget.15_then2_then15_then2(inPlaceSequential)", "probe=[" + string.Join(",", probe.ToArray()) + "]");
        R.Ok(DeltaOwn(k0, k1, 1, 2, 2, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 2 && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 1 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Drift == 0 && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OthersSame(k0, k1), "natural.SAU49.counters.kernelRuns1Steps1Hits2.ownRows1Targets2Reanim2.lastTa10.oldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca430 reanimate（LineA.Reanimate · linea_ta10_only_remnants ta10") >= 1 && LogCount(ctx, "v23 通用行序列组合结算完成 1 步") == 1 && LogCount(ctx, "ca430 Reanimate（LineA.Reanimate · ta30_chosen") == 0, "natural.SAU49.logs.ta10OwnAtomSummary.kernelSummary", "own=" + LogCount(ctx, "linea_ta10_only_remnants ta10") + " final=" + LogCount(ctx, "结算完成 1 步") + " " + Tail(ctx, ev0, 10));
        ctx.CardStateProbe = null;

        // ── 边界：SAU49 无任何己方残骸 ⇒ 仍被认领并结算（runs+1 steps+1 hits0 declined+1），零状态零 RNG ──
        ResetAll(); ctx = Ctx(SeedBase + 23); var liveOnly = Place(ctx, 0, 1, tplA); liveOnly.SummonSickness = false; liveOnly.Exhausted = false; var otherRem = PlaceRemnant(ctx, 1, 1, tplA);
        ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = -7; ex = ""; try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sau49, null, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        k1 = Now();
        R.Ok(ex == "" && claimed && fired == 0 && !liveOnly.IsRemnant && liveOnly.Health == liveHp && liveOnly.SummonSickness == false && otherRem.IsRemnant && otherRem.Health == 1 && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0 && ctx.RandomNumbersIndex == ri0, "natural.SAU49.zeroFriendlyRemnants.claimedZeroFired.zeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " live=" + liveOnly.IsRemnant + "/" + liveOnly.Health + "/" + liveOnly.SummonSickness + " enemy=" + otherRem.IsRemnant);
        R.Ok(DeltaOwn(k0, k1, 1, 0, 0, 0, 0, 0) && k1.RLastTa == 10 && k1.RLastCnt == 0 && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 1 && k1.Hits == k0.Hits && k1.Declined - k0.Declined == 1 && k1.Drift == 0 && OthersSame(k0, k1), "natural.SAU49.zeroRemnants.counters.runs1Steps1Hits0Declined1.ownRows1Targets0", KD(k1));

        // ── 边界：Synapse 守卫 —— chosen 带突触 ⇒ 整卡让回旧复读路（零计数零状态）──
        ResetAll(); ctx = Ctx(SeedBase + 24); var sau41 = Get(IdSau41); var synRem = PlaceRemnant(ctx, 0, 1, tplA); synRem.AddKeyword(KeywordTable.Synapse, 1); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        fired = -7; ex = ""; try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sau41, synRem, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        k1 = Now();
        R.Ok(ex == "" && !claimed && fired == 0 && synRem.IsRemnant && synRem.Health == 1 && ctx.RandomNumbersIndex == ri0 && ctx.Tally.ReanimatedOf(0) == 0 && ctx.Signals.Count == 0, "natural.SAU41.synapseGuard.yieldsToLegacy.zeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " hasSynapse=" + synRem.Has(KeywordTable.Synapse));
        R.Ok(k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.Drift == k0.Drift && OwnZero(k1) && OthersSame(k0, k1), "natural.SAU41.synapseGuard.zeroCounters.zeroDrift", KD(k1));
    }

    // ==================================================================================================
    //  DRIFT_RUNTIME：运行期投影被改（truth 仍合法）→ 帧 Drift 一次 + 整卡 false + 零计数零状态零 RNG；还原恢复
    // ==================================================================================================
    static void DriftCase(OwnerAssertReporter R, string label, string cardId, Action<CardDef> tamper, Action<CardDef> restore)
    {
        ResetAll();
        var card = Get(cardId); var tpl = Get(IdSau10);
        if (card == null || tpl == null) { R.Ok(false, "drift." + label + ".fixture", "missing"); return; }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "drift." + label + ".baselineOwnedZeroDrift", RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(card));
        ResetAll();
        var ctx = Ctx(SeedBase + 30); var rem = PlaceRemnant(ctx, 0, 1, tpl); var other = PlaceRemnant(ctx, 0, 2, Get(IdSau8));
        int ri0 = ctx.RandomNumbersIndex, tally0 = ctx.Tally.ReanimatedOf(0); ctx.ClearSignals(); var k0 = Now(); int ev0 = ctx.Events.Count;
        string diag = ""; string ex = "";
        try
        {
            tamper(card);
            diag = RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(card);
            int fired = -7; bool claimed = true;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, rem, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            var k1 = Now();
            R.Ok(ex == "" && !claimed && fired == 0 && diag.StartsWith("runtimeDrift:", StringComparison.Ordinal) && k1.Drift - k0.Drift == 1, "drift." + label + ".frameDriftExactlyOnce.wholeCardFalse.zeroFired", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " diag=" + diag + " " + KD(k1));
            R.Ok(k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.Declined == k0.Declined && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OwnZero(k1) && OthersSame(k0, k1), "drift." + label + ".zeroRunsZeroStepsZeroHitsZeroOwnCounters.oldZero", KD(k1));
            R.Ok(rem.IsRemnant && rem.Health == 1 && ReferenceEquals(ctx.Players[0].Board[1], rem) && other.IsRemnant && other.Health == 1 && ctx.Tally.ReanimatedOf(0) == tally0 && ctx.Signals.Count == 0 && ctx.RandomNumbersIndex == ri0 && LogCount(ctx, "LineA.Reanimate") == 0 && LogCount(ctx, "v23 通用行序列组合结算完成") == 0, "drift." + label + ".zeroStateChange.zeroRng.zeroSignals.noHandlerOrKernelLog", "rem=" + rem.IsRemnant + "/" + rem.Health + " sig=" + ctx.Signals.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Tail(ctx, ev0, 6));
        }
        finally { restore(card); }
        ResetAll();
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(card).StartsWith("ok: ", StringComparison.Ordinal), "drift." + label + ".restored.ownedAgainZeroDrift", RuleCore.StructuredAtomRowComposerReanimateFrameDiagForTest(card));
    }

    static void SectionDrift(OwnerAssertReporter R)
    {
        DriftCase(R, "SAU41.runtimeTriggerAbilityCaMismatch", IdSau41,
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Ca = 30; },
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Ca = 430; });
        DriftCase(R, "SAU49.runtimeTriggerAbilityTriggerMismatch", IdSau49,
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Trigger = 10; },
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Trigger = 0; });
        DriftCase(R, "Reanimate.runtimeTriggerAbilityPaMismatch", IdReanimate,
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Pa = 10; },
            delegate (CardDef c) { var rt = c.TriggerAbilityIndices; if (rt != null && rt.Length > 0) rt[0].Pa = 0; });
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("DECODE", delegate { SectionDecode(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R); });
            R.Section("EXEC_TRUTH", delegate { SectionExecTruth(R); });
            R.Section("NATURAL", delegate { SectionNatural(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionDrift(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
