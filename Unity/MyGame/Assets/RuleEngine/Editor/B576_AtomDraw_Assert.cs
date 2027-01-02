// B576_AtomDraw_Assert.cs — 会话517 · Wave2 P-DRAW · M2-01：生产级通用原子 Draw（顶抽 N / ta65 定向抽）+ 退役 TacticDrawNext 帧 · Editor 断言（net8 ownerprobe 可运行）
//
// 被测（全部在隔离镜像 P-DRAW/mirror 内）：
//   Core/StructuredAbility_AtomComposer_AtomDraw.cs（新增：AtomDrawHandler Kind="Draw" + 封闭形状解码/休眠记录 + 两唯一原语执行 + public ForTest 门面）
//   Core/StructuredAbility_AtomRegistryManifest.cs（退役旧帧描述符 trigger0_tactic_draw_next；追加 8 参描述符 atom.draw：UnifiedBodyAtoms=true/Core=false）
// 口径：只经 public API/ForTest 门面（⛔ 不引用任何 internal 类型）；真池 CardDatabase.Load + 真 truth CardAbilitiesTruth.Find；合成 DTO 只进内存。
// 覆盖：REG（登记/退役/帧表/成员）· POOL（全池 76→四卡换主其它 72 逐字不变 + 四卡 live 解码载荷）· POS_LIVE（四卡生产 PlayCard 真执行，扣费/抽牌/随机/疲劳/满手/无候选/休眠不施加/Synapse 让路 + kernel.v23 台账）
//       · POS_SYNTH（参数族 pa/fm/ta65 裁剪/无放回随机/上限内不掷骰/fm 不吃/休眠只记录/多行同令牌）· NEG（头闸/行闸/ta65 filters/休眠封闭闸逐项拒认 + 拒认 DTO 真执行口零计数零状态零 RNG）。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收；L2 见 L2FixturePlan.tsv（主对话重建 Player 实跑）。不改 truth/台账/旧断言/旧 owner 表。
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using RuleEngine;

public static class B576_AtomDraw_Assert
{
    const string Tag = "B576DRAW";
    const int SeedBase = 576000;
    const string IdAsh53 = "ASH53";                               // Reclaim the Stars（可见）
    const string IdMaster = "dcbd28525888ce54aaa93a47ba4de1e6";   // Master Tactician（隐藏 ephemeral）
    const string IdDevout = "SOR58";                              // Devout Warriors（可见）
    const string IdScryer = "c4ff279078605aa42942c8dd16b77147";   // Scryer's Gaze（隐藏 ephemeral spellType90）
    const string KindDraw = "Draw";
    const string FrameKeyUnified = "trigger0_tactic";
    const string OldFrameKey = "trigger0_tactic_draw_next";
    const int DrawClaimCount = 76;
    // 会话517 Wave2 ADAPT-W2 适配：原值 dae9ea42… 是 P-DRAW 单线「改前基线」（P-DRAW/evidence/baseline_claims_minus_draw4.tsv）：当时其余 72 条不变。
    // 三试点合并后，除四张 Draw 卡外的 72 条中 GSC59/GOF30 两张又被 P-DMG 换主为 trigger0_tactic|Damage / trigger0_tactic|Damage+Stun，故 72 条整体 SHA256 更新为合并世界实测值。
    // 实测来源：ADAPT-W2 mirror `ownerprobe -v B576_AtomDraw` 日志 logs/b576_r0_verbose.out（n=72 sha=5d707d22…）；下方同时点名两张换主卡，其余 70 条仍被同一哈希整包钉死（非删除/非放宽）。
    const string MergedOther72Sha256 = "5d707d22275ba6b7a9fe8aa552eec8d5f0a89af38f61cd3a34bdea57ec80c55b";
    static readonly string[] DrawIds = { IdAsh53, IdMaster, IdDevout, IdScryer };

    static void CleanupAll()
    {
        try { RuleCore.ResetStructuredAtomRowComposerForTest(); } catch { }
    }

    // ── 夹具（同 B570 口径：真池 + 合成白板单位；不跑 Unity）────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B576_PAD_" + p + "_" + i, "Pad" + i, "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 1, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, string sub) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub ?? "Infantry"); }
    static CardDef Spell(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B576_HERO0") }, new List<CardDef> { Hero("B576_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    /// <summary>topToBottom[0] = 牌库顶（我方 Deck 末尾 = 顶，RuleCore.MoveDeckTopToHand 口径）；内部按底→顶 Add，实例经 ctx.NewInstance。</summary>
    static void DeckTop(BattleContext ctx, int seat, params CardDef[] topToBottom)
    {
        var ps = ctx.Players[seat]; ps.Deck.Clear();
        if (topToBottom == null) return;
        for (int i = topToBottom.Length - 1; i >= 0; i--) ps.Deck.Add(ctx.NewInstance(topToBottom[i]));
    }
    static int PlayLive(BattleContext ctx, CardDef card, out int placed)
    {
        var ps = ctx.Players[0]; ps.Hand.Add(ctx.NewInstance(card)); int idx = ps.Hand.Count - 1; int e0 = ps.Energy;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed, null); RuleCore.PumpActionQueues(ctx); return code;
    }
    static string Names(List<CardInstance> list) { var sb = new StringBuilder(); if (list != null) foreach (var h in list) sb.Append(h != null && h.Card != null ? (h.Card.Name ?? h.Card.Id ?? "?") : "null").Append(','); return sb.ToString(); }
    static string Ids(List<CardInstance> list) { var sb = new StringBuilder(); if (list != null) foreach (var h in list) sb.Append(h != null && h.Card != null ? (h.Card.Id ?? "?") : "null").Append(','); return sb.ToString(); }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static string Sha256Hex(string s)
    {
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }
    }

    // ── 计数读数：唯一台账 kernel.v23（Runs/Steps/Hits/Declined/Drift/CastSeq/AtomsText）+ 旧通道必须保持为 0 ───────────────
    sealed class Kit
    {
        public RuleCore.AtomExecChannelSnapshotForTest K;
        public int ORuns, OSteps, OHits, ODeclined, ODrift, DRows, DTop, DTut;
    }
    static Kit Now()
    {
        return new Kit
        {
            K = RuleCore.AtomExecSnapshotForTest("kernel.v23"),
            ORuns = RuleCore.StructuredTacticDrawNextRunsForTest, OSteps = RuleCore.StructuredTacticDrawNextStepsForTest, OHits = RuleCore.StructuredTacticDrawNextHitsForTest,
            ODeclined = RuleCore.StructuredTacticDrawNextDeclinedForTest, ODrift = RuleCore.StructuredTacticDrawNextDriftRejectsForTest,
            DRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DTop = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, DTut = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
        };
    }
    static string KD(Kit b, Kit a)
    {
        return "kernel[v23] runs+" + (a.K.Runs - b.K.Runs) + " steps+" + (a.K.Steps - b.K.Steps) + " hits+" + (a.K.Hits - b.K.Hits) + " declined+" + (a.K.Declined - b.K.Declined) + " drift+" + (a.K.Drift - b.K.Drift) + " seq+" + (a.K.CastSeq - b.K.CastSeq)
            + " atoms=[" + a.K.AtomsText + "] oldFrame[runs+" + (a.ORuns - b.ORuns) + " steps+" + (a.OSteps - b.OSteps) + " hits+" + (a.OHits - b.OHits) + " declined+" + (a.ODeclined - b.ODeclined) + " drift+" + (a.ODrift - b.ODrift) + "] oldLineAAtom[rows+" + (a.DRows - b.DRows) + " top+" + (a.DTop - b.DTop) + " tutor+" + (a.DTut - b.DTut) + "]";
    }
    static bool OldChannelsSame(Kit b, Kit a)
    {
        return a.ORuns == b.ORuns && a.OSteps == b.OSteps && a.OHits == b.OHits && a.ODeclined == b.ODeclined && a.ODrift == b.ODrift && a.DRows == b.DRows && a.DTop == b.DTop && a.DTut == b.DTut;
    }
    /// <summary>正常执行增量：kernel runs/steps/hits/declined/castSeq 精确增量、Drift 不变；旧 DrawNext 通道与旧 LineA 原子计数逐字不变。</summary>
    static bool ExecDelta(Kit b, Kit a, int runs, int steps, int hits, int declined)
    {
        return a.K.Runs - b.K.Runs == runs && a.K.Steps - b.K.Steps == steps && a.K.Hits - b.K.Hits == hits && a.K.Declined - b.K.Declined == declined && a.K.Drift == b.K.Drift && a.K.CastSeq - b.K.CastSeq == runs && OldChannelsSame(b, a);
    }
    static bool PureZero(Kit b, Kit a)
    {
        return a.K.Runs == b.K.Runs && a.K.Steps == b.K.Steps && a.K.Hits == b.K.Hits && a.K.Declined == b.K.Declined && a.K.Drift == b.K.Drift && a.K.CastSeq == b.K.CastSeq && a.K.AtomsText == b.K.AtomsText && OldChannelsSame(b, a);
    }
    /// <summary>单次施放（1 run）的逐原子台账文本精确读数：Draw(runs=1 steps=… hits=… declined=… drift=0)。</summary>
    static string SingleAtomText(int steps, int hits, int declined)
    {
        return KindDraw + "(runs=1 steps=" + steps + " hits=" + hits + " declined=" + declined + " drift=0)";
    }
    static void HardReset() { RuleCore.ResetStructuredAtomRowComposerForTest(); }

    // ── 合成 truth DTO（只进内存）────────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CardTraitDto Trait(string name, int t, int v) { return new CardAbilitiesTruth.CardTraitDto { name = name, _trait = t, _traitValue = v }; }
    static CardAbilitiesTruth.CardTraitDto Eph() { return Trait("ephemeral", 5, 0); }
    static CardAbilitiesTruth.LogicDto Top(int pa = 10, int fm = 0, CardAbilitiesTruth.CriteriaDto tc = null) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = tc }; }
    static CardAbilitiesTruth.CriteriaDto TutorCrit(int minions = 0, int spells = 0, int kw = 0, int max = 1, int choose = 0, int friendly = 1, int enemy = 0)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = friendly, enemyUnits = enemy, includeMinions = minions, includeSpells = spells, keywordFilter = kw, maxTargets = max, selectFromChooseResolution = choose };
    }
    static CardAbilitiesTruth.LogicDto Tutor(int pa = 10, int fm = 0, int minions = 0, int spells = 0, int kw = 0, int max = 1, int choose = 0, CardAbilitiesTruth.CriteriaDto crit = null)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = crit ?? TutorCrit(minions, spells, kw, max, choose) };
    }
    static CardAbilitiesTruth.AbilityDto Ability(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { Ability(0, rows) } }; }
    static CardDef SynthCard() { return new CardDef("B576_SYNTH", "B576_SYNTH", "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }

    static RuleCore.AtomDrawSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.AtomDrawDecodeTruthForTest(tc, out why); }
    static bool Reject(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        bool ok = s == null && !string.IsNullOrEmpty(why) && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0);
        return R.Ok(ok, label, "snap=" + (s == null ? "null" : "accepted(Draw)") + " why=" + why);
    }
    static bool Accept(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string mode, int count, int pa)
    {
        string why; var s = Snap(tc, out why);
        bool tgtOk = s != null && s.TargetShape.Length > 0 && (s.TargetShape[0] == "linea_ca0_draw_any" || s.TargetShape[0] == "linea_ca0_draw_expanded");
        bool ok = s != null && s.FrameKey == FrameKeyUnified && s.UnifiedGenericPath && s.RowCount >= 1 && s.Kind[0] == KindDraw && s.Mode[0] == mode && s.DrawCount[0] == count && s.PlayersAffected[0] == pa && s.Ca[0] == 0 && tgtOk;
        return R.Ok(ok, label, s != null ? ("frame=" + s.FrameKey + " unified=" + s.UnifiedGenericPath + " kind=" + s.Kind[0] + " mode=" + s.Mode[0] + " count=" + s.DrawCount[0] + " pa=" + s.PlayersAffected[0] + " target=" + s.TargetShape[0] + " rows=" + s.RowCount) : ("why=" + why));
    }

    // ==================================================================================================
    //  REG：登记面 —— atom.draw 描述符 8 参默认合格；旧 DrawNext 帧不在注册表/成员/描述符
    // ==================================================================================================
    static void SectionReg(OwnerAssertReporter R)
    {
        CleanupAll();
        var frames = RuleCore.AtomRegistryRegisteredFramesForTest(); var orders = RuleCore.AtomRegistryRegisteredFrameOrdersForTest();
        int ixOld = Array.IndexOf(frames, OldFrameKey); int ixUnified = Array.IndexOf(frames, FrameKeyUnified);
        // 会话517 Wave2 最小原位适配（三试点合并实测）：旧 DrawNext 已退役；P-SELF 的 trigger0_tactic_selfbuff 与 P-DMG 的 trigger0_tactic_damage_next 同批退役 ⇒ 帧表 19→17，统一帧 trigger0_tactic(Order0) 由下标2前移到下标1。
        R.Ok(frames.Length == 17 && orders.Length == 17 && ixOld < 0 && ixUnified == 1 && frames[ixUnified] == FrameKeyUnified && orders[ixUnified] == 0 && frames[0] == "trigger0_tactic_costchange_bulk" && frames[2] == "trigger0_tactic_damage_bulk" && frames[3] == "trigger0_tactic_buffothers_bulk" && Array.IndexOf(frames, "trigger0_tactic_selfbuff") < 0 && Array.IndexOf(frames, "trigger0_tactic_damage_next") < 0,
            "REG.frames.oldDrawNextRetired17Keys.order0UnifiedStillAtIndex1.selfbuffAndDamageNextAlsoRetired", "n=" + frames.Length + " ixOld=" + ixOld + " ixUnified=" + ixUnified + " frames[0..3]=" + frames[0] + "," + frames[1] + "," + frames[2] + "," + frames[3]);
        R.Ok(!RuleCore.StructuredTacticDrawNextFrameRegisteredForTest, "REG.oldFrame.notRegisteredInRegistry", "registered=" + RuleCore.StructuredTacticDrawNextFrameRegisteredForTest);
        string info = RuleCore.AtomUnifiedBodyRegisteredFrameInfoForTest();
        R.Ok(info == "trigger0_tactic|AtomThisCardPlayedFrame|0|unified", "REG.unifiedFrame.stillSoleThisCardPlayedOrder0", info);

        var kinds = RuleCore.AtomRegistryRegisteredKindsForTest();
        int drawIdx = Array.IndexOf(kinds, KindDraw); int drawCnt = 0; for (int i = 0; i < kinds.Length; i++) if (kinds[i] == KindDraw) drawCnt++;
        int ixLineADraw = Array.IndexOf(kinds, "LineA.Draw"), ixLineAExp = Array.IndexOf(kinds, "LineA.DrawExpanded");
        // 会话517 Wave2 最小原位适配（三试点合并实测）：handler 28 = 原26 − SelfBuff双(2) + Draw + Damage + Stun + CardEffect；Draw 不再表尾，而是三试点追加块首位下标24，其后依次 Damage(25)/Stun(26)/CardEffect(27)；原有键（含 LineA.Draw=6 / LineA.DrawExpanded=5）序逐字不变。
        R.Ok(kinds.Length == 28 && drawCnt == 1 && drawIdx == 24 && kinds[25] == "Damage" && kinds[26] == "Stun" && kinds[27] == "CardEffect" && kinds[0] == "Heal" && kinds[1] == "AddStats" && kinds[2] == "AddTrait" && kinds[3] == "LineA.FixedDamage" && kinds[4] == "LineA.Stun" && ixLineADraw == 6 && ixLineAExp == 5,
            "REG.handlers.28Kinds.existingOrderKept.newDrawAppendedFirstOfAtomBlockAt24.thenDamageStunCardEffect", "n=" + kinds.Length + " drawIdx=" + drawIdx + " drawCnt=" + drawCnt + " first5=" + kinds[0] + "," + kinds[1] + "," + kinds[2] + "," + kinds[3] + "," + kinds[4] + " tail4=" + kinds[24] + "," + kinds[25] + "," + kinds[26] + "," + kinds[27] + " ixLineADraw=" + ixLineADraw + " ixLineAExpanded=" + ixLineAExp);
        var shapes = RuleCore.AtomRegistryRegisteredShapesForTest();
        R.Ok(shapes.Length == 21 && shapes[0] == "ta30_chosen" && shapes[1] == "linea_ca0_draw_any" && shapes[2] == "linea_ca0_draw_expanded" && shapes[20] == "eventctx_ca320_schedule",
            "REG.adapters.noNewAdapter21ShapesUnchanged.drawReusesExistingGlobalAdapters", "n=" + shapes.Length + " [0..2]=" + shapes[0] + "," + shapes[1] + "," + shapes[2] + " last=" + shapes[shapes.Length - 1]);

        var m = RuleCore.AtomRegistryManifestForTest();
        RuleCore.AtomRegistryModuleInfoForTest draw = null; bool hasOld = false; int regOld = 0;
        for (int i = 0; i < m.Length; i++)
        {
            if (m[i].Id == "atom.draw") draw = m[i];
            if (m[i].Id == "frame.tactic_draw_next") hasOld = true;
            if (m[i].RegisterMethodName == "RegisterRowComposerTacticDrawNext") regOld++;
        }
        R.Ok(m.Length == 16 && draw != null && !hasOld && regOld == 0 && draw.Order == 16 && draw.Category == "Atom" && draw.Timing == "C01" && draw.HasRegister && !draw.HasReset && draw.RegisterMethodName == "RegisterRowComposerAtomDraw" && draw.LegacyTokenPrefix == null && draw.UnifiedBodyAtoms && !draw.UnifiedBodyCore
            && draw.Capabilities != null && draw.Capabilities.Length == 3 && draw.Capabilities[0] == "atom.Draw" && draw.Capabilities[1] == "draw.top" && draw.Capabilities[2] == "draw.tutor",
            "REG.manifest.16Entries=15remaining+atomDraw.atomDrawDescriptor8argDefaultsUnifiedEligibleNotCore.oldFrameDescriptorGone",
            "n=" + m.Length + " hasOld=" + hasOld + " regOld=" + regOld + (draw != null ? (" draw{order=" + draw.Order + " cat=" + draw.Category + " timing=" + draw.Timing + " atoms=" + draw.UnifiedBodyAtoms + " core=" + draw.UnifiedBodyCore + " reset=" + draw.HasReset + " reg=" + draw.RegisterMethodName + " prefix=" + (draw.LegacyTokenPrefix ?? "null") + " caps=" + string.Join(",", draw.Capabilities) + "}") : " draw=null"));
        bool orderInc = true; for (int i = 1; i < m.Length; i++) if (m[i] == null || m[i - 1] == null || m[i].Order <= m[i - 1].Order) orderInc = false;
        R.Ok(orderInc && RuleCore.AtomRegistryIsSealedForTest, "REG.manifest.declarationOrderStrictlyIncreasing.bootSealed", "increasing=" + orderInc + " sealed=" + RuleCore.AtomRegistryIsSealedForTest);

        var members = RuleCore.AtomRegistryBootMembersForTest();
        int mcH = 0, mcA = 0, mcF = 0, oldMember = 0, drawMember = 0;
        for (int i = 0; i < members.Length; i++)
        {
            var parts = members[i].Split('|');
            if (parts.Length == 4)
            {
                if (parts[1] == "handler") mcH++; else if (parts[1] == "adapter") mcA++; else if (parts[1] == "frame") mcF++;
            }
            if (members[i].IndexOf("trigger0_tactic_draw_next", StringComparison.Ordinal) >= 0) oldMember++;
            if (members[i] == "atom.draw|handler|Draw|24") drawMember++;
        }
        // 会话517 Wave2 最小原位适配（三试点合并实测）：Boot 成员 66=handler28+adapter21+frame17；atom.draw 仍恰自有 1 条 `atom.draw|handler|Draw|24`（handler 注册序下标24）；旧 DrawNext frame 成员 0。
        R.Ok(members.Length == 66 && mcH == 28 && mcA == 21 && mcF == 17 && oldMember == 0 && drawMember == 1, "REG.bootMembers.66=28h+21a+17f.oldDrawNextFrameMemberGone.atomDrawOwnsDrawHandlerAt24", "total=" + members.Length + " h=" + mcH + " a=" + mcA + " f=" + mcF + " oldMember=" + oldMember + " drawMember=" + drawMember);

        // 干跑整表：键不重复、全部接受（不落活表）；单跑 atom.draw 只接受 1 个 handler 键 Draw。
        var ids = new string[m.Length]; for (int i = 0; i < m.Length; i++) ids[i] = m[i].Id;
        var dup = RuleCore.AtomRegistryDryRunValidateIdsForTest(ids);
        // 合并实测：整表干跑接受 66 键（28h+21a+17f，无重复）；单跑 atom.draw 仍只登记 1 个 handler 键 Draw（无新帧/适配器）。
        R.Ok(dup != null && dup.Length == 0 && RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(ids) == 66 && RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(new[] { "atom.draw" }) == 1,
            "REG.dryrun.fullManifestNoDuplicates66.atomDrawModuleRegistersExactlyOneHandlerKey", "dups=" + (dup == null ? -1 : dup.Length) + " acceptedFull=" + RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(ids) + " acceptedAtomDraw=" + RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(new[] { "atom.draw" }));
    }

    // ==================================================================================================
    //  POOL：全池认领只有四卡换主（旧 DrawNext → 统一帧通用路径 Draw）；其它 72 条 id|owner 逐字不变；四卡 live 载荷
    // ==================================================================================================
    static void SectionPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        CleanupAll();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "POOL.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);

        var all = new List<string>(); var owner4 = new StringBuilder(); int n = 0; int drawOwned = 0; var drawSeen = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            n++;
            string owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(c);
            if (owner == FrameKeyUnified + "|" + KindDraw) { drawOwned++; drawSeen.Add(c.Id); }
            else all.Add(c.Id + "|" + owner);
        }
        all.Sort(StringComparer.Ordinal); drawSeen.Sort(StringComparer.Ordinal);
        string hash = Sha256Hex(string.Join("\n", all.ToArray()));
        R.Ok(n == DrawClaimCount && drawOwned == 4 && string.Join(",", drawSeen.ToArray()) == string.Join(",", new[] { IdAsh53, IdScryer, IdDevout, IdMaster }.OrderByOrdinal()),
            "POOL.claims.still76.onlyFourCardsSwitchToUnifiedFrameViaDrawAtom", "claims=" + n + " drawOwned=" + drawOwned + " ids=" + string.Join(",", drawSeen.ToArray()));
        // 合并世界实测：其余 72 条整包哈希 = 合并后实际 5d707d22…（来源见常量注释）；其中恰含 P-DMG 换主的 GSC59/GOF30 两条合并世界 owner，其余 70 条相对改前逐字不变。
        bool g59Merged = all.Contains("GSC59|trigger0_tactic|Damage"), g30Merged = all.Contains("GOF30|trigger0_tactic|Damage+Stun");
        R.Ok(all.Count == 72 && hash == MergedOther72Sha256 && g59Merged && g30Merged, "POOL.other72.unifiedFrameNowOwnedByIdOwnerSetMatchesMergedWave2Baseline.sha256.damageCardsNamed", "n=" + all.Count + " sha=" + hash + " want=" + MergedOther72Sha256 + " g59Merged=" + g59Merged + " g30Merged=" + g30Merged);

        string tl43 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "TL43")); string am47 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM47"));
        string um36 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "UM36")); string g59 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")); string g30 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GOF30"));
        bool stillYieldsUm36 = !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, "UM36"));
        // 会话517 Wave2 最小原位适配（三试点合并实测）：TL43（统一帧旧窄形 Heal+AddStats）与 AM47（utility 专门帧）原样；GSC59/GOF30 已由 P-DMG 换主为统一帧真实原子 Damage / Damage+Stun；
        // UM36 仍不被 v23 认领（owner=NONE；末位诊断文案改由新原子给出，不再含旧 draw_next 字样），其让路旧 DrawDeck owner 的语义由通用路径 Why 单独证明。
        string um36Why = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "UM36"));
        R.Ok(tl43 == "trigger0_tactic|Heal+AddStats" && am47 == "trigger0_tactic_utility_bulk|TacticUtility.ResetDuty+LineA.DrawExpanded" && g59 == "trigger0_tactic|Damage" && g30 == "trigger0_tactic|Damage+Stun" && stillYieldsUm36 && um36.StartsWith("NONE|", StringComparison.Ordinal) && um36Why != null && um36Why.StartsWith("让路旧 owner", StringComparison.Ordinal),
            "POOL.owners.TL43LegacyAndAM47UtilityUntouched.GSC59Damage.GOF30DamageStun.UM36StillYieldsToOldDrawDeckOwnerViaGuard", "TL43=" + tl43 + " | AM47=" + am47 + " | GSC59=" + g59 + " | GOF30=" + g30 + " | UM36=" + um36 + " owns=" + !stillYieldsUm36 + " genericWhy=" + um36Why);

        string[] expGen =
        {
            IdAsh53 + "=OK|Draw|targets:linea_ca0_draw_any", IdMaster + "=OK|Draw|targets:linea_ca0_draw_any",
            IdDevout + "=OK|Draw|targets:linea_ca0_draw_expanded", IdScryer + "=OK|Draw|targets:linea_ca0_draw_expanded",
        };
        int gb = 0; var gd = new StringBuilder();
        foreach (var pair in expGen)
        {
            int eq = pair.IndexOf('='); string id = pair.Substring(0, eq); string want = pair.Substring(eq + 1);
            string got = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, id));
            if (got != want) { gb++; gd.Append(id).Append(" got=").Append(got).Append(" want=").Append(want).Append("; "); }
        }
        R.Ok(gb == 0, "POOL.genericDecode.fourCardsOwnedByGenericPath.viaExistingAdaptersDrawAtomOnly", "bad=" + gb + " " + gd);

        // live truth 精确载荷（四卡）：走与生产同一帧 TryDecodeTruth。
        string why; var sAsh = Snap(CardAbilitiesTruth.Find(IdAsh53), out why);
        bool aOk = sAsh != null && sAsh.CardId == IdAsh53 && sAsh.FrameKey == FrameKeyUnified && sAsh.UnifiedGenericPath && sAsh.RowCount == 1 && sAsh.Kind[0] == KindDraw && sAsh.Ca[0] == 0 && sAsh.Targeted == 0 && sAsh.MaxTargets == 5 && sAsh.AbilityCount == 2 && sAsh.Mode[0] == "top" && sAsh.DrawCount[0] == 5 && sAsh.PlayersAffected[0] == 10 && sAsh.FurtherMultiplier[0] == 5 && sAsh.Ta[0] == 0 && sAsh.TargetShape[0] == "linea_ca0_draw_any" && sAsh.DormantDamage[0] == 0 && sAsh.DormantBuffType[0] == 0;
        R.Ok(aOk, "POOL.live.ASH53.ReclaimTheStars.unifiedGeneric.top.pa10.fm5.count5.ta0.anyAdapter.sibling600OnlyOneRowNoDormant", sAsh != null ? (sAsh.Mode[0] + " count=" + sAsh.DrawCount[0] + " pa=" + sAsh.PlayersAffected[0] + " fm=" + sAsh.FurtherMultiplier[0] + " ta=" + sAsh.Ta[0] + " shape=" + sAsh.TargetShape[0] + " ab=" + sAsh.AbilityCount + " cardMaxT=" + sAsh.MaxTargets) : ("why=" + why));

        var sDc = Snap(CardAbilitiesTruth.Find(IdMaster), out why);
        bool dOk = sDc != null && sDc.UnifiedGenericPath && sDc.RowCount == 1 && sDc.Kind[0] == KindDraw && sDc.Targeted == 0 && sDc.MaxTargets == 0 && sDc.AbilityCount == 2 && sDc.Mode[0] == "top" && sDc.DrawCount[0] == 1 && sDc.PlayersAffected[0] == 10 && sDc.FurtherMultiplier[0] == 0 && sDc.TargetShape[0] == "linea_ca0_draw_any" && sDc.DormantDamage[0] == 0 && sDc.DormantBuffType[0] == 0;
        R.Ok(dOk, "POOL.live.dcbd.MasterTactician.unifiedGeneric.top.pa10.fm0default1.count1.ephemeralAllowed.sibling145Ignored", sDc != null ? (sDc.Mode[0] + " count=" + sDc.DrawCount[0] + " pa=" + sDc.PlayersAffected[0] + " fm=" + sDc.FurtherMultiplier[0] + " shape=" + sDc.TargetShape[0] + " ab=" + sDc.AbilityCount) : ("why=" + why));

        var sSo = Snap(CardAbilitiesTruth.Find(IdDevout), out why);
        bool sOk = sSo != null && sSo.UnifiedGenericPath && sSo.RowCount == 1 && sSo.Kind[0] == KindDraw && sSo.Targeted == 0 && sSo.MaxTargets == 1 && sSo.AbilityCount == 2 && sSo.Mode[0] == "tutor" && sSo.DrawCount[0] == 0 && sSo.PlayersAffected[0] == 10 && sSo.FurtherMultiplier[0] == 0 && sSo.Ta[0] == 65 && sSo.TargetShape[0] == "linea_ca0_draw_expanded" && sSo.IncludeMinions[0] == 1 && sSo.IncludeSpells[0] == 0 && sSo.KeywordFilter[0] == 0 && sSo.TutorMaxTargets[0] == 1 && sSo.DormantDamage[0] == 0 && sSo.DormantBuffType[0] == 0;
        R.Ok(sOk, "POOL.live.SOR58.DevoutWarriors.unifiedGeneric.tutor.ta65.friendlyMinionsOnly.kw0.maxT1.pa10.sibling605Ignored", sSo != null ? (sSo.Mode[0] + " ta=" + sSo.Ta[0] + " minions=" + sSo.IncludeMinions[0] + " spells=" + sSo.IncludeSpells[0] + " kw=" + sSo.KeywordFilter[0] + " max=" + sSo.TutorMaxTargets[0] + " pa=" + sSo.PlayersAffected[0]) : ("why=" + why));

        var sSc = Snap(CardAbilitiesTruth.Find(IdScryer), out why);
        bool cOk = sSc != null && sSc.UnifiedGenericPath && sSc.RowCount == 1 && sSc.Kind[0] == KindDraw && sSc.Targeted == 0 && sSc.MaxTargets == 1 && sSc.AbilityCount == 1 && sSc.Mode[0] == "tutor" && sSc.DrawCount[0] == 0 && sSc.PlayersAffected[0] == 10 && sSc.Ta[0] == 65 && sSc.TargetShape[0] == "linea_ca0_draw_expanded" && sSc.IncludeMinions[0] == 0 && sSc.IncludeSpells[0] == 1 && sSc.KeywordFilter[0] == 0 && sSc.TutorMaxTargets[0] == 1
            && sSc.DormantDamage[0] == 2 && sSc.DormantHeal[0] == 0 && sSc.DormantBuffType[0] == 1 && sSc.DormantBuffRanged[0] == -2 && sSc.DormantBuffMelee[0] == 0 && sSc.DormantBuffArmour[0] == 0 && sSc.DormantBuffHealth[0] == 0 && sSc.DormantBuffTrait[0] == 0 && sSc.DormantBuffTraitValue[0] == 0 && sSc.DormantBuffExpiry[0] == 2;
        R.Ok(cOk, "POOL.live.c4ff.ScryersGaze.unifiedGeneric.tutor.ta65.friendlySpellsOnly.spellType90.ephemeral.dormantRecordedOnly(damage2,bt1,range-2,PTS).notRejectReason", sSc != null ? (sSc.Mode[0] + " ta=" + sSc.Ta[0] + " minions=" + sSc.IncludeMinions[0] + " spells=" + sSc.IncludeSpells[0] + " max=" + sSc.TutorMaxTargets[0] + " dormant(dmg=" + sSc.DormantDamage[0] + ",heal=" + sSc.DormantHeal[0] + ",bt=" + sSc.DormantBuffType[0] + ",range=" + sSc.DormantBuffRanged[0] + ",exp=" + sSc.DormantBuffExpiry[0] + ")") : ("why=" + why));

        int pb = 0; var pd = new StringBuilder();
        foreach (var id in DrawIds)
        {
            string pw; string rw = RuleCore.AtomDrawRuntimeProbeScratchForTest(Get(pool, id), out pw);
            if (rw != null || pw != null) { pb++; pd.Append(id).Append(" rw=").Append(rw ?? "null").Append(" pw=").Append(pw ?? "null").Append("; "); }
        }
        R.Ok(pb == 0, "POOL.projection.fourLiveCardsUnifiedGenericPlanProjectsClean.scratchNoDrift", "bad=" + pb + " " + pd);
        HardReset();   // 全池认领只读门对既有旧帧卡的已知内核 Drift 属基线行为；清零后再核本原子解码阶段零计数零 Drift。
        Kit kz = Now();
        R.Ok(kz.K.Runs == 0 && kz.K.Steps == 0 && kz.K.Hits == 0 && kz.K.Declined == 0 && kz.K.Drift == 0 && kz.K.CastSeq == 0 && kz.ORuns == 0 && kz.OSteps == 0 && kz.OHits == 0 && kz.ODrift == 0 && kz.DRows == 0,
            "POOL.decodeOnly.zeroKernelCounters.zeroOldDrawNextChannel.zeroOldLineAAtomCounters", KD(kz, Now()));
    }

    // ==================================================================================================
    //  POS_LIVE：四张 live 卡经生产入口 RuleCore.PlayCard 真手牌自然打出（扣费、手牌/牌库/弃牌/疲劳/随机/台账/日志）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── 1) ASH53 Reclaim the Stars(7 费, fm5)：顶抽 5。牌库顶→底 T1,S1,T2,T3,S2,T4,T5 ⇒ 手牌前 5 张，余 [T5,T4]（顶 T4）。RNG0、无疲劳。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 1); var ps = ctx.Players[0]; var foe = ctx.Players[1];
            DeckTop(ctx, 0, Troop("T1", 2, 2, 1, "Infantry"), Spell("S1"), Troop("T2", 2, 2, 1, "Vehicle"), Troop("T3", 2, 2, 1, "Infantry"), Spell("S2"), Troop("T4", 2, 2, 1, "Beast"), Troop("T5", 2, 2, 1, "Infantry"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int foeHand0 = foe.Hand.Count, foeDeck0 = foe.Deck.Count, foeFat0 = foe.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdAsh53), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 7 && ps.Energy == 13 && placed == -1 && Names(ps.Hand) == "T1,S1,T2,T3,S2," && ps.Deck.Count == 2 && Ids(ps.Deck) == "T5,T4," && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdAsh53
                && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && foe.Hand.Count == foeHand0 && foe.Deck.Count == foeDeck0 && foe.Fatigue == foeFat0 && !ctx.IsOver;
            R.Ok(code == RuleCodes.OK && state, "POS.live.ASH53.realPlayCard.cost7.energy20to13.draw5TopOrder.hand5.deck7to2.remainingT5T4.discardPlayed.fatigue0.rng0", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " disc=" + Ids(ps.Discard) + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0 + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            bool logs = CountLog(ctx, ev0, "原子引擎[RowComposer]·ASH53·step0：ca0 drawCard（Atom.Draw · 牌库顶普通抽 · playersAffected=10 · 每侧固定 5 张 · fm=5") == 1 && CountLog(ctx, ev0, "唯一原语 RuleCore.Draw 调用 5/5 次") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·ASH53·tactic：v23 通用行序列组合结算完成 1 步") == 1 && CountLog(ctx, ev0, "fired=5 runs=1 steps=1 hits=5 declined=0 drift=0") >= 1 && CountLog(ctx, ev0, "原子引擎[DrawNext]") == 0;
            R.Ok(logs, "POS.live.ASH53.logs.unifiedDispatchStep0.atomDrawTop.fixed5.RuleCoreDraw5of5.noOldDrawNextLog", "step0=" + CountLog(ctx, ev0, "[RowComposer]·ASH53·step0") + " summary=" + CountLog(ctx, ev0, "·ASH53·tactic：v23") + " old=" + CountLog(ctx, ev0, "[DrawNext]"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 5, 0) && k1.K.AtomsText == SingleAtomText(1, 5, 0) && k1.K.AtomsText == "Draw(runs=1 steps=1 hits=5 declined=0 drift=0)",
                "POS.live.ASH53.kernelLedger.runs1.steps1.hits5.declined0.seq1.atomDraw(1/1/5/0).oldChannelsZero", KD(k0, k1));
        }
        // ── 2) dcbd Master Tactician(2 费, fm0)：Draw a card。ephemeral 静态层不归正文；只顶抽 1 张 T1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 2); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("T1", 2, 2, 1, "Infantry"), Spell("S1"), Troop("T2", 2, 2, 1, "Vehicle"), Troop("T3", 2, 2, 1, "Infantry"), Spell("S2"), Troop("T4", 2, 2, 1, "Beast"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdMaster), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 2 && ps.Energy == 18 && placed == -1 && Names(ps.Hand) == "T1," && ps.Deck.Count == 5 && Ids(ps.Deck) == "T4,S2,T3,T2,S1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdMaster;
            R.Ok(code == RuleCodes.OK && state, "POS.live.dcbd.MasterTactician.realPlayCard.cost2.energy20to18.draw1TopT1.fm0defaults1.hand1.deck6to5.fatigue0.rng0.ephemeralStaticNotAppliedByAtom", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(CountLog(ctx, ev0, "Atom.Draw · 牌库顶普通抽 · playersAffected=10 · 每侧固定 1 张 · fm=0") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·" + IdMaster + "·tactic：v23 通用行序列组合结算完成 1 步") == 1,
                "POS.live.dcbd.logs.fm0defaults1.fullId.unifiedDispatch", "fixed1=" + CountLog(ctx, ev0, "每侧固定 1 张 · fm=0") + " summary=" + CountLog(ctx, ev0, "·" + IdMaster + "·tactic：v23"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "POS.live.dcbd.kernelLedger.runs1.steps1.hits1.seq1.atomDraw(1/1/1/0).oldChannelsZero", KD(k0, k1));
        }
        // ── 3) SOR58 Devout Warriors(1 费)：Draw a troop。牌库顶→底 X1, U_ONLY(Infantry), X2 ⇒ 唯一候选 U_ONLY，不掷骰，从牌库中间抽出，余两张战术原序。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 3); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("X1"), Troop("U_ONLY", 2, 2, 1, "Infantry"), Spell("X2"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && ps.Energy == 19 && placed == -1 && Names(ps.Hand) == "U_ONLY," && ps.Deck.Count == 2 && Ids(ps.Deck) == "X2,X1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdDevout;
            R.Ok(code == RuleCodes.OK && state, "POS.live.SOR58.realPlayCard.cost1.energy20to19.singleMinionCandidateFromMiddle.U_ONLY.hand1.twoSpellsRemainInOrder.rng0.noFatigue", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(CountLog(ctx, ev0, "Atom.Draw · 定向抽 ta65 inDeckFiltered · pa=10 · 己方牌库 2 张 → 候选 1（includeMinions=1 includeSpells=0 keywordFilter=0 maxTargets=1）→ 选中 1 · 随机裁剪消耗 0 格 · fm=0 不参与指定牌支张数") == 1 && CountLog(ctx, ev0, "Dd2DrawSpecificInstance 成功 1/1 次") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·SOR58·tactic：v23 通用行序列组合结算完成 1 步") == 1,
                "POS.live.SOR58.logs.tutor.candidates1.selected1.cropRolls0.Dd2Success1of1.unifiedDispatch", "tutorLines=" + CountLog(ctx, ev0, "定向抽 ta65"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "POS.live.SOR58.kernelLedger.runs1.steps1.hits1.seq1.atomDraw(1/1/1/0).oldChannelsZero", KD(k0, k1));
        }
        // ── 4) c4ff Scryer's Gaze(1 费)：Draw a Stratagem。牌库顶→底 U1, S_ONLY(tactic), U2 ⇒ 唯一法术候选 S_ONLY，不掷骰；休眠 damage2/buff ranged-2 只记录不施加（无伤害事件、单位属性/临时增益不变、只扣 1 费）。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 4); var ps = ctx.Players[0]; var hero = ps.Warlord; var foeHero = ctx.Players[1].Warlord;
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S_ONLY"), Troop("U2", 2, 2, 1, "Vehicle"));
            var ownUnit = Place(ctx, 0, 0, Troop("WIT1", 3, 5, 2, "Infantry")); var foeUnit = Place(ctx, 1, 0, Troop("WIT2", 4, 6, 3, "Infantry"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = hero.Health, ha0 = hero.Attack, hr0 = hero.RangedAttack, hArm0 = hero.Armor, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdScryer), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && ps.Energy == 19 && placed == -1 && Names(ps.Hand) == "S_ONLY," && ps.Deck.Count == 2 && Ids(ps.Deck) == "U2,U1," && ps.Fatigue == f0 && hero.Health == h0 && hero.Attack == ha0 && hero.RangedAttack == hr0 && hero.Armor == hArm0 && ctx.RandomNumbersIndex == r0
                && foeHero.Health == 30 && ownUnit.Attack == 3 && ownUnit.Health == 5 && ownUnit.MaxHealth == 5 && ownUnit.RangedAttack == 2 && ownUnit.Armor == 0 && (ownUnit.TempBuffs == null || ownUnit.TempBuffs.Count == 0)
                && foeUnit.Attack == 4 && foeUnit.Health == 6 && foeUnit.MaxHealth == 6 && foeUnit.Armor == 0 && (foeUnit.TempBuffs == null || foeUnit.TempBuffs.Count == 0);
            R.Ok(code == RuleCodes.OK && state, "POS.live.c4ff.ScryersGaze.realPlayCard.cost1.energy20to19.singleSpellCandidateFromMiddle.S_ONLY.hand1.spellsOnly.troopsUntouched.rng0.dormantDamage2AndNegRangeBuffRecordedNotApplied", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " hero=" + hero.Attack + "/" + hero.RangedAttack + "/" + hero.Health + "/" + hero.Armor + " own=" + ownUnit.Attack + "/" + ownUnit.RangedAttack + "/" + ownUnit.Health + "/" + ownUnit.Armor + " temp=" + (ownUnit.TempBuffs == null ? 0 : ownUnit.TempBuffs.Count) + " foe=" + foeUnit.Attack + "/" + foeUnit.Health + " foeHeroHp=" + foeHero.Health);
            R.Ok(CountLog(ctx, ev0, "Atom.Draw · 定向抽 ta65 inDeckFiltered · pa=10 · 己方牌库 2 张 → 候选 1（includeMinions=0 includeSpells=1 keywordFilter=0 maxTargets=1）→ 选中 1 · 随机裁剪消耗 0 格 · fm=0 不参与指定牌支张数 · 休眠残键(只记录不施加) damage=2 heal=0 buffType=1 buffRangeChange=-2") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·" + IdScryer + "·tactic：v23 通用行序列组合结算完成 1 步") == 1 && CountLog(ctx, ev0, "Hurt") == 0,
                "POS.live.c4ff.logs.candidates1.spellsOnly.rolls0.dormantRecordedInLog(damage2,bt1,range-2).noHurt", "tutorLines=" + CountLog(ctx, ev0, "定向抽 ta65") + " dormantLog=" + CountLog(ctx, ev0, "buffRangeChange=-2") + " hurt=" + CountLog(ctx, ev0, "Hurt"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "POS.live.c4ff.kernelLedger.runs1.steps1.hits1.seq1.atomDraw(1/1/1/0).oldChannelsZero", KD(k0, k1));
        }
        // ── 5) SOR58 多候选随机裁剪：候选 U1,U2,U3（中间夹战术 X）maxT1 ⇒ 恰好掷 1 次 ctx.GetRandomInt(0,当前个数)，只抽中其一进手；不抽非部队 X。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 5); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("X"), Troop("U2", 2, 2, 1, "Vehicle"), Troop("U3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex, f0 = ps.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            string drawn = ps.Hand.Count == 1 ? ps.Hand[0].Card.Id : "count" + ps.Hand.Count;
            bool isTroop = drawn == "U1" || drawn == "U2" || drawn == "U3";
            R.Ok(code == RuleCodes.OK && isTroop && ps.Hand.Count == 1 && ps.Deck.Count == 3 && Names(ps.Deck).IndexOf("X,", StringComparison.Ordinal) >= 0 && ps.Fatigue == f0 && ctx.RandomNumbersIndex - r0 == 1,
                "POS.live.SOR58.multiCandidate.3troops+1spell.maxT1.randomCrop.oneRngRoll.oneOfU1U2U3.drawnIntoHand.spellXNotDrawn", "code=" + code + " drawn=" + drawn + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "POS.live.SOR58.multiCandidate.kernelLedger.runs1.hits1.atomDraw(1/1/1/0).rng1", KD(k0, k1));
        }
        // ── 6) c4ff 多法术候选：两份战术 S1,S2 中随机取 1（中间单位 U1 被 includeSpells 排除）；RNGΔ1；只进一张 tactic。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 6); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("S1"), Troop("U1", 2, 2, 1, "Infantry"), Spell("S2"));
            int r0 = ctx.RandomNumbersIndex, f0 = ps.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdScryer), out placed); Kit k1 = Now();
            string drawn = ps.Hand.Count == 1 ? ps.Hand[0].Card.Id : "count" + ps.Hand.Count;
            bool okDraw = (drawn == "S1" || drawn == "S2") && ps.Hand.Count == 1 && ps.Hand[0].Card.Type == "tactic" && ps.Deck.Count == 2 && ps.Fatigue == f0 && ctx.RandomNumbersIndex - r0 == 1;
            R.Ok(code == RuleCodes.OK && okDraw, "POS.live.c4ff.multiSpellCandidate.S1_U1_S2.maxT1.randomCrop.oneRngRoll.oneOfS1S2.unitU1ExcludedByIncludeSpells", "code=" + code + " drawn=" + drawn + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "POS.live.c4ff.multiSpellCandidate.kernelLedger.runs1.hits1.atomDraw(1/1/1/0).rng1", KD(k0, k1));
        }
        // ── 7) SOR58 无合格牌：牌库只有两张战术 ⇒ 命中 0、declined+1、仍扣 1 费；手牌空、牌库/疲劳/血量/随机全不动（定向抽不疲劳）。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 7); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("S1"), Spell("S2"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && ps.Hand.Count == 0 && ps.Deck.Count == 2 && Ids(ps.Deck) == "S2,S1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "候选 0") == 1 && CountLog(ctx, ev0, "fired=0") >= 1;
            R.Ok(code == RuleCodes.OK && state, "POS.live.SOR58.noMinionCandidate.deck2spells.fired0.declined1.costStillPaid.hand0.deckUnchanged.fatigueUnchanged.hpUnchanged.rng0", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0);
            R.Ok(ExecDelta(k0, k1, 1, 1, 0, 1) && k1.K.AtomsText == SingleAtomText(1, 0, 1), "POS.live.SOR58.noCandidate.kernelLedger.runs1.steps1.hits0.declined1.atomDraw(1/1/0/1).oldChannelsZero", KD(k0, k1));
        }
        // ── 8) ASH53 牌库不足/疲劳：2 张库存抽完后余 3 次走 RuleCore.Draw 原生疲劳（fatigue 3→6；伤害 4+5+6=15 血）；hits 仍 5；手牌 2 张。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 8); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S1"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdAsh53), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 7 && Names(ps.Hand) == "U1,S1," && ps.Deck.Count == 0 && ps.Fatigue == f0 + 3 && ps.Fatigue == 6 && (h0 - ps.Warlord.Health) == 15 && ps.Warlord.Health == 19 && ctx.RandomNumbersIndex == r0 && !ctx.IsOver;
            R.Ok(code == RuleCodes.OK && state, "EDGE.live.ASH53.draw5WithDeck2.hand2then.fatigue3to6.heroHpLoses15(dmg4+5+6=15 via RuleCoreDraw).hitsStill5.rng0", "code=" + code + " hand=" + Names(ps.Hand) + " deck=" + ps.Deck.Count + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0 + " hpLoss=" + (h0 - ps.Warlord.Health));
            R.Ok(ExecDelta(k0, k1, 1, 1, 5, 0) && k1.K.AtomsText == SingleAtomText(1, 5, 0), "EDGE.live.ASH53.fatigueDraws.countedAsDrawCalls.hits5.kernelDraw(1/1/5/0)", KD(k0, k1));
        }
        // ── 9) 边界：c4ff 满手定向抽 ⇒ 选中牌离库进墓地（手牌保持上限不动），Dd2 仍成功 fired1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 9); var ps = ctx.Players[0]; var card = Get(pool, IdScryer); var tc = CardAbilitiesTruth.Find(IdScryer);
            int lim = RuleCore.HandMaxFor(ctx); for (int i = 0; i < lim; i++) ps.Hand.Add(ctx.NewInstance(Pad(0, i)));
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S_FULL"), Troop("U2", 2, 2, 1, "Vehicle"));
            int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, card, tc, null, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = ex && fired == 1 && ps.Hand.Count == lim && ps.Deck.Count == 2 && Ids(ps.Deck) == "U2,U1," && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "S_FULL" && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "手牌已满 ⇒ 进墓地") == 1;
            R.Ok(state, "EDGE.live.c4ff.fullHand(" + lim + ").tutor.selectedSpellLeavesDeck.goesGraveyard.handStaysFull.fired1.fatigue0.rng0", "ex=" + ex + " fired=" + fired + " hand=" + ps.Hand.Count + "/" + lim + " deck=" + Ids(ps.Deck) + " disc=" + Ids(ps.Discard) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0), "EDGE.live.c4ff.fullHand.kernelLedger.runs1.steps1.hits1.atomDraw(1/1/1/0)", KD(k0, k1));
        }
        // ── 10) 边界：空牌库定向抽（SOR58）⇒ 候选 0、不调 Draw、不疲劳、零随机、fired0 declined1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 10); var ps = ctx.Players[0]; var card = Get(pool, IdDevout); var tc = CardAbilitiesTruth.Find(IdDevout);
            ps.Deck.Clear(); int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, card, tc, null, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool state = ex && fired == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0;
            R.Ok(state, "EDGE.live.SOR58.emptyDeck.tutor.zeroCandidates.fired0.declined1.noFatigue.noDraw.hand0.rng0", "ex=" + ex + " fired=" + fired + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0);
            R.Ok(ExecDelta(k0, k1, 1, 1, 0, 1) && k1.K.AtomsText == SingleAtomText(1, 0, 1), "EDGE.live.SOR58.emptyDeck.kernelLedger.runs1.steps1.hits0.declined1.atomDraw(1/1/0/1)", KD(k0, k1));
        }
        // ── 11) 让路守卫：chosen 带 Synapse(突触) ⇒ 解码/投影可过但整卡让回旧复读路，零计数零状态。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 11); var ps = ctx.Players[0]; var card = Get(pool, IdAsh53); var tc = CardAbilitiesTruth.Find(IdAsh53);
            var u = Place(ctx, 0, 0, Troop("B576_SYN", 2, 5, 1, "Infantry")); u.AddKeyword(KeywordTable.Synapse, 1);
            int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string pw; string rw = RuleCore.AtomDrawRuntimeProbeScratchForTest(card, out pw);
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, card, tc, u, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            R.Ok(rw == null && pw == null && !ex && fired == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && PureZero(k0, k1),
                "NEG.guard.chosenSynapse.decodesButYieldsWholeCard.zeroKernelCounters.zeroOldChannels.zeroState.zeroRng", "rw=" + (rw ?? "null") + " ex=" + ex + " fired=" + fired + " hand=" + ps.Hand.Count + " " + KD(k0, k1));
        }
        HardReset();
    }

    // ==================================================================================================
    //  POS_SYNTH：参数族解码正例 + 通用执行（合成 DTO 只进内存；同一帧/handler/台账）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R)
    {
        var sc = SynthCard();
        // ① 解码族：顶抽 pa∈{0,10,20} × fm∈{0,1,2,3,5}；ta0 带残格仍顶抽；tutor 合法组合；chance100 必中；ephemeral/cardMaxT/targeted 展示元数据。
        Accept(R, "POS.synth.decode.top.pa10.fm0.count1", Tc("S_TOP0", Top(10, 0)), "top", 1, 10);
        Accept(R, "POS.synth.decode.top.pa10.fm1.count1", Tc("S_TOP1", Top(10, 1)), "top", 1, 10);
        Accept(R, "POS.synth.decode.top.pa10.fm5.count5", Tc("S_TOP5", Top(10, 5)), "top", 5, 10);
        Accept(R, "POS.synth.decode.top.pa0.Both.fm2.count2", Tc("S_BOTH", Top(0, 2)), "top", 2, 0);
        Accept(R, "POS.synth.decode.top.pa20.Enemy.fm3.count3", Tc("S_ENEMY", Top(20, 3)), "top", 3, 20);
        Accept(R, "POS.synth.decode.top.ta0residualFiltersStillTop", Tc("S_RESID", Top(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1, includeSpells = 1, keywordFilter = 5, maxTargets = 1, targetSelectMethod = 4 })), "top", 2, 10);
        Accept(R, "POS.synth.decode.tutor.minionsOnly.kw0.max1", Tc("S_TUTM", Tutor(10, 0, 1, 0, 0, 1)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.spellsOnly.max2", Tc("S_TUTS", Tutor(10, 0, 0, 1, 0, 2)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.minionsAndSpells.max2", Tc("S_TUTB", Tutor(10, 0, 1, 1, 0, 2)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.max0.noCap", Tc("S_TUT0", Tutor(10, 0, 1, 0, 0, 0)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.pa0.accepted", Tc("S_TUTP0", Tutor(0, 0, 1, 0, 0, 1)), "tutor", 0, 0);
        Accept(R, "POS.synth.decode.tutor.fm3.ignoredForCount", Tc("S_TUTF3", Tutor(10, 3, 1, 0, 0, 1)), "tutor", 0, 10);
        {
            var t100 = Top(10, 1); t100.chanceOfHappening = 100; Accept(R, "POS.synth.decode.top.chance100.alwaysHitsNoRoll", Tc("S_C100", t100), "top", 1, 10);
        }
        {
            var ephT = Tc("S_EPH", Top(10, 1)); ephT.cardTraits = new[] { Eph() }; ephT.maxTargets = 7; ephT.targeted = 1;
            Accept(R, "POS.synth.decode.top.ephemeralTrait.cardMaxT7.targeted1.ok", ephT, "top", 1, 10);
        }
        {
            // 两行纯 ca0 正文：首行带闭合休眠残键（旧 LineA.DrawExpanded 的兄弟中性闸拒认 ⇒ 旧窄形路径不认领），由统一帧通用路径 Draw 原子两行同时接管。
            var lg1 = Top(10, 1); lg1.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
            var lg2 = Top(10, 2);
            var multi = Tc("S_MULTIROW", lg1, lg2); string why; var ms = Snap(multi, out why);
            R.Ok(ms != null && ms.RowCount == 2 && ms.Kind[0] == KindDraw && ms.Kind[1] == KindDraw && ms.Mode[0] == "top" && ms.Mode[1] == "top" && ms.DrawCount[0] == 1 && ms.DrawCount[1] == 2 && ms.UnifiedGenericPath && ms.DormantDamage[0] == 2 && ms.DormantDamage[1] == 0,
                "POS.synth.decode.multiRow.allCa0DrawRowsTwoStepsBoundToDrawAtom.unifiedGeneric", ms != null ? ("rows=" + ms.RowCount + " kinds=" + string.Join("+", ms.Kind) + " counts=" + string.Join("+", Array.ConvertAll(ms.DrawCount, x => x.ToString())) + " generic=" + ms.UnifiedGenericPath) : ("why=" + why));
        }

        // ② 执行：顶抽 pa0 Both fm2 → 先施放方后另一方各抽2；fired4=Σ实际 Draw 调用；RNG0。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 101); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2"), Spell("A3")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"), Spell("B3"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_BOTH", Top(0, 2)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 4 && Names(p0.Hand) == "A1,A2," && Names(p1.Hand) == "B1,B2," && p0.Deck.Count == 1 && p1.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 4, 0) && k1.K.AtomsText == SingleAtomText(1, 4, 0),
                "POS.synth.exec.top.pa0Both.fm2.ownerDraws2thenOtherDraws2.fired4.hits4.rng0.kernelDraw(1/1/4/0)", "ex=" + ex + " fired=" + fired + " own=" + Names(p0.Hand) + " other=" + Names(p1.Hand) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ③ 执行：顶抽 pa20 Enemy fm3 → 只另一方抽3；施放方不动；fired3。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 102); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2"), Spell("A3")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"), Spell("B3"), Spell("B4"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_ENEMY", Top(20, 3)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 3 && p0.Hand.Count == 0 && p0.Deck.Count == 3 && Names(p1.Hand) == "B1,B2,B3," && p1.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 3, 0) && k1.K.AtomsText == SingleAtomText(1, 3, 0),
                "POS.synth.exec.top.pa20Enemy.fm3.onlyOpponentDraws3.ownerUntouched.fired3.rng0", "ex=" + ex + " fired=" + fired + " own=" + Names(p0.Hand) + " other=" + Names(p1.Hand) + " " + KD(k0, k1));
        }
        // ④ 执行：施放方 owner=1（敌方座位）时 pa10 抽其自己（owner 侧参数化，不写死玩家0）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 103); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 1, sc, Tc("S_EX_OWNER1", Top(10, 2)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && p0.Hand.Count == 0 && Names(p1.Hand) == "B1,B2," && p1.Deck.Count == 0 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0) && k1.K.AtomsText == SingleAtomText(1, 2, 0),
                "POS.synth.exec.top.ownerSeat1.pa10Self.drawsCasterSide.two.fired2.kernelSeq1", "ex=" + ex + " fired=" + fired + " own0=" + Names(p0.Hand) + " own1=" + Names(p1.Hand) + " " + KD(k0, k1));
        }
        // ⑤ 执行：ta0 带残格（friendlyUnits=1/includeMinions=1/keywordFilter=5/maxT1/method4）仍走顶抽 fm2 → 抽顶两张（不按残格筛选、不裁不掷骰）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 104); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Spell("R1"), Troop("R2", 2, 2, 1, "Infantry"), Troop("R3", 2, 2, 1, "Vehicle"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_RESID", Top(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1, includeSpells = 1, keywordFilter = 5, maxTargets = 1, targetSelectMethod = 4 })), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && Names(p0.Hand) == "R1,R2," && p0.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0) && k1.K.AtomsText == SingleAtomText(1, 2, 0),
                "POS.synth.exec.top.ta0residualFiltersStillTopDraw.fm2.drawsR1R2.notCrop.fired2.rng0.viaExpandedAdapter", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " " + KD(k0, k1));
        }
        // ⑥ 执行：tutor includeMinions+includeSpells max2，候选5（3 units+2 spells）>2 ⇒ 无放回随机裁剪恰好掷2次、得2张、余3；候选含单位与法术两类。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 105); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Vehicle"), Spell("SC2"), Troop("M3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TB", Tutor(10, 0, 1, 1, 0, 2)), null, out fired); Kit k1 = Now();
            bool pickedOk = p0.Hand.Count == 2; if (pickedOk) foreach (var h in p0.Hand) { string n = h.Card.Id; if (!(n == "M1" || n == "SC1" || n == "M2" || n == "SC2" || n == "M3")) pickedOk = false; }
            R.Ok(ex && fired == 2 && pickedOk && p0.Deck.Count == 3 && ctx.RandomNumbersIndex - r0 == 2 && ExecDelta(k0, k1, 1, 1, 2, 0) && k1.K.AtomsText == SingleAtomText(1, 2, 0),
                "POS.synth.exec.tutor.minionsAndSpells.max2.candidates5.withoutReplacement.randomCrop2Rolls.fired2.deck3.hand2", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑦ 执行：tutor includeMinionsOnly max0（不限）⇒ 候选3全取不裁不掷骰；战术SC1/SC2不取；RNG0 fired3。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 106); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Vehicle"), Spell("SC2"), Troop("M3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TALL", Tutor(10, 0, 1, 0, 0, 0)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 3 && Names(p0.Hand) == "M1,M2,M3," && Ids(p0.Deck) == "SC2,SC1," && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 3, 0) && k1.K.AtomsText == SingleAtomText(1, 3, 0),
                "POS.synth.exec.tutor.minionsOnly.max0.takesAll3NoCrop.spellsStayDeckOrder.fired3.rng0", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑧ 执行：tutor includeSpells max3 候选2≤上限 ⇒ 全取不掷骰；fm3 不改变张数（仍2，不是6）；RNG0。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 107); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Infantry"), Spell("SC2"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TS", Tutor(10, 3, 0, 1, 0, 3)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && Names(p0.Hand) == "SC1,SC2," && Ids(p0.Deck) == "M2,M1," && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0) && k1.K.AtomsText == SingleAtomText(1, 2, 0),
                "POS.synth.exec.tutor.spellsOnly.max3.candidates2leCap.takeAllNoRoll.fm3DoesNotMultiplyCardCount.still2", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑨ 休眠残键只记录不施加：顶抽 fm2 + 休眠 damage{2..2 Normal vo0} + 休眠 buff bt1 melee+2（静态正增量）→ 只抽 2 张；无 Hurt/掉血/临时增益。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 108); var p0 = ctx.Players[0]; var h = p0.Warlord; int hHp = h.Health, hAtk = h.Attack; var u = Place(ctx, 0, 0, Troop("WIT_A", 3, 5, 2, "Infantry"));
            DeckTop(ctx, 0, Spell("D1"), Spell("D2"), Spell("D3"));
            var lg = Top(10, 2); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 }; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 };
            var tcD = Tc("S_EX_DORM_STAT", lg); string dw; var sd = Snap(tcD, out dw);
            bool rec = sd != null && sd.Mode[0] == "top" && sd.DormantDamage[0] == 2 && sd.DormantBuffType[0] == 1 && sd.DormantBuffMelee[0] == 2 && sd.DormantBuffRanged[0] == 0 && sd.DormantHeal[0] == 0;
            int r0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, tcD, null, out fired); Kit k1 = Now();
            bool clean = u.Attack == 3 && u.Health == 5 && u.MaxHealth == 5 && (u.TempBuffs == null || u.TempBuffs.Count == 0) && h.Health == hHp && h.Attack == hAtk && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "Hurt") == 0;
            R.Ok(rec && ex && fired == 2 && Names(p0.Hand) == "D1,D2," && clean && ExecDelta(k0, k1, 1, 1, 2, 0) && k1.K.AtomsText == SingleAtomText(1, 2, 0),
                "POS.synth.dormant.damage2Normal+bt1staticMelee2.recordedInPayload.rowDormant.onlyDraws2.noStatApplied.noTempBuffs.noHurt.heroHpSame", "rec=" + rec + " ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " u=" + u.Attack + "/" + u.Health + " temp=" + (u.TempBuffs == null ? 0 : u.TempBuffs.Count) + " hp=" + h.Health + "/" + hHp + " " + KD(k0, k1));
        }
        // ⑩ 休眠残键只记录不施加：顶抽 fm1 + 休眠 buff bt3 trait350 value2 untilEndOfTurn=1（形态=可解码 AddTrait）→ 只抽 1；场上单位无 blast、无临时增益。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 109); var p0 = ctx.Players[0]; var u = Place(ctx, 0, 0, Troop("WIT_B", 3, 5, 2, "Infantry"));
            DeckTop(ctx, 0, Spell("E1"), Spell("E2"));
            var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 350, traitValue = 2, untilEndOfTurn = 1 };
            var tcT = Tc("S_EX_DORM_TRAIT", lg); string dw; var sd = Snap(tcT, out dw);
            bool rec = sd != null && sd.Mode[0] == "top" && sd.DormantBuffType[0] == 3 && sd.DormantBuffTrait[0] == 350 && sd.DormantBuffTraitValue[0] == 2 && sd.DormantBuffExpiry[0] == 1 && sd.DormantDamage[0] == 0;
            Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, tcT, null, out fired); Kit k1 = Now();
            bool clean = u.KwValue("blast") == 0 && (u.TempBuffs == null || u.TempBuffs.Count == 0) && u.Attack == 3 && u.Health == 5;
            R.Ok(rec && ex && fired == 1 && Names(p0.Hand) == "E1," && clean && ExecDelta(k0, k1, 1, 1, 1, 0) && k1.K.AtomsText == SingleAtomText(1, 1, 0),
                "POS.synth.dormant.bt3EotBlast2.recordedOnly.onlyDraws1.unitBlast0.noTempBuffs", "rec=" + rec + " ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " blast=" + u.KwValue("blast") + " temp=" + (u.TempBuffs == null ? 0 : u.TempBuffs.Count) + " " + KD(k0, k1));
        }
        // ⑪ 多行同原子：两行顶抽 pa10（fm1 再 fm2；首行带休眠 damage2 只记录）→ 同一 run 内按 truth 行序连抽 1+2=3 张；runs1 steps2 hits3 单令牌序号1；休眠不施加（无 Hurt/掉血）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 110); var p0 = ctx.Players[0]; var h = p0.Warlord; int hHp = h.Health, hAtk = h.Attack;
            DeckTop(ctx, 0, Spell("Q1"), Spell("Q2"), Spell("Q3"), Spell("Q4"), Spell("Q5"));
            var lg1 = Top(10, 1); lg1.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
            int r0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TWOROWS", lg1, Top(10, 2)), null, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            bool clean = h.Health == hHp && h.Attack == hAtk && CountLog(ctx, ev0, "Hurt") == 0;
            R.Ok(ex && fired == 3 && Names(p0.Hand) == "Q1,Q2,Q3," && Names(p0.Deck) == "Q5,Q4," && clean && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 2, 3, 0) && k1.K.CastSeq - k0.K.CastSeq == 1 && k1.K.AtomsText == "Draw(runs=1 steps=2 hits=3 declined=0 drift=0)",
                "POS.synth.exec.multiRow.twoTopRows.fm1thenFm2.sameRunSingleCastSeq.drawnQ1Q2Q3InRowOrder.runs1.steps2.hits3.atomDraw(1/2/3/0).dormantNotApplied", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Names(p0.Deck) + " hp=" + h.Health + "/" + hHp + " " + KD(k0, k1));
        }
        HardReset();
    }

    // ==================================================================================================
    //  NEG：形状闸（统一正文头闸 + Draw 封闭行闸 + ta65 filters + 休眠闸）逐项拒认；拒认 DTO 走真执行口零半执行
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R)
    {
        Kit k0 = Now();
        string w; R.Ok(Snap(null, out w) == null && !string.IsNullOrEmpty(w), "NEG.decode.nullTruth", w);
        // ── 时机/整卡头闸（唯一正文帧 AtomUnifiedBodyHeadWhy，纯形状不看 ca）──
        { var t = Tc("N_CARD10", Top()); t.cardType = 10; Reject(R, "NEG.frame.cardType10.notTactic", t, "cardType=10"); }
        { var t = Tc("N_ACTIVE", Top()); t.hasActiveAbility = 1; Reject(R, "NEG.frame.hasActiveAbility1", t, "hasActiveAbility"); }
        { var t = Tc("N_ALT", Top()); t.hasAlternativeAbility = 1; Reject(R, "NEG.frame.hasAlternativeAbility1", t, "hasAlternativeAbility"); }
        { var t = Tc("N_KW", Top()); t.keyword = 5; Reject(R, "NEG.frame.keyword5.staticKeywordLayer", t, "keyword=5"); }
        { var t = Tc("N_TGT", Top()); t.targeted = 2; Reject(R, "NEG.frame.targeted2", t, "targeted=2"); }
        { var t = Tc("N_MAX17", Top()); t.maxTargets = 17; Reject(R, "NEG.frame.cardMaxTargets17.outOf0to16", t, "maxTargets=17"); }
        { var t = Tc("N_MAXNEG", Top()); t.maxTargets = -1; Reject(R, "NEG.frame.cardMaxTargets-1.outOf0to16", t, "maxTargets=-1"); }
        { var t = Tc("N_TRAIT", Top()); t.cardTraits = new[] { Trait("rally", 10, 0) }; Reject(R, "NEG.frame.nonEphemeralCardTrait.rally10", t, "cardTraits[0]"); }
        { var t = Tc("N_EPHVAL", Top()); t.cardTraits = new[] { Trait("ephemeral", 5, 1) }; Reject(R, "NEG.frame.ephemeralNonzeroValue", t, "cardTraits[0]"); }
        { var t = Tc("N_TWO_T0", Top()); t.abilities = new[] { Ability(0, Top()), Ability(0, Top()) }; Reject(R, "NEG.frame.multiTrigger0Abilities.rejected", t, "abilities[1] 也是 trigger==0"); }
        { var t = Tc("N_TRIG600", Top()); t.abilities[0].trigger = 600; t.abilities[0].triggerValue = 5; Reject(R, "NEG.frame.ability0.trigger600", t, "trigger/triggerValue"); }
        { var t = Tc("N_CTX", Top()); t.abilities[0].abilityContext = 50; Reject(R, "NEG.frame.ability0.context50", t, "abilityContext"); }
        { var t = Tc("N_PRIO", Top()); t.abilities[0].priority = 3; Reject(R, "NEG.frame.ability0.priority3", t, "priority"); }
        { var t = Tc("N_RAND", Top()); t.abilities[0].randomAbilityChoice = 1; Reject(R, "NEG.frame.ability0.randomAbilityChoice1", t, "randomAbilityChoice"); }
        { var t = Tc("N_BOARD", Top()); t.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.frame.ability0.boardCriteriaNonNeutral", t, "board/multiCount"); }
        { var t = Tc("N_ACTING", Top()); t.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1 }; Reject(R, "NEG.frame.ability0.actingCardCriteriaNonNeutral", t, "acting/target/board"); }
        { var t = Tc("N_ABTGT", Top()); t.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.frame.ability0.abilityTargetCriteriaNonNeutral", t, "targetCriteria 闸"); }
        { var t = Tc("N_EMPTY", new CardAbilitiesTruth.LogicDto[0]); Reject(R, "NEG.frame.logicEmpty", t, "logic 为空"); }
        // ── 行归属 / 纯抽牌正文封闭形 ──
        { Reject(R, "NEG.row.chosenAbility10.damageNotDraw.genericPathYieldsToRegisteredSpecialistFrame", Tc("N_CA10", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 } }), "trigger0_tactic_damage_bulk"); }
        { Reject(R, "NEG.row.chosenAbility60.manaNotDraw", Tc("N_CA60", new CardAbilitiesTruth.LogicDto { chosenAbility = 60 }), "chosenAbility=60"); }
        { Reject(R, "NEG.row.drawThenCa30.mixedBodyRejectedWhole.notHalfExecuted", Tc("N_MIX", Top(10, 2), new CardAbilitiesTruth.LogicDto { chosenAbility = 30, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 } }), "logic[1] chosenAbility=30"); }
        { Reject(R, "NEG.row.drawThenCa60.mixedBodyRejectedWhole", Tc("N_MIX60", Top(10, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 60 }), "logic[1] chosenAbility=60"); }
        { Reject(R, "NEG.row.ta30.drawWithChosenTarget.notDrawShape", Tc("N_TA30", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 })), null); }
        { Reject(R, "NEG.row.ta120.notDrawShape", Tc("N_TA120", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 })), null); }
        { Reject(R, "NEG.row.ta10.notDrawShape", Tc("N_TA10", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 })), null); }
        { Reject(R, "NEG.row.pa30.invalidPlayersAffected", Tc("N_PA30", Top(30, 1)), "playersAffected=30"); }
        { Reject(R, "NEG.row.fmNegative", Tc("N_FMNEG", Top(10, -1)), "furtherMultiplier=-1"); }
        { var lg = Top(10, 1); lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.row.multiplierDynamicCount.rejected", Tc("N_MULT", lg), "multiplier 非严格中性"); }
        { var lg = Top(10, 1); lg.chanceOfHappening = 50; Reject(R, "NEG.row.chance50.needsRoll.rejected", Tc("N_C50", lg), "chanceOfHappening=50"); }
        { var lg = Top(10, 1); lg.chanceOfHappening = 1; Reject(R, "NEG.row.chance1.needsRoll.rejected", Tc("N_C1", lg), "chanceOfHappening=1"); }
        { var lg = Top(10, 1); lg.checkIfCasterInPlay = 1; Reject(R, "NEG.row.checkIfCasterInPlay1.rejected", Tc("N_CASTER", lg), "checkIfCasterInPlay=1"); }
        // ── tutor ta65 封闭 filters ──
        { Reject(R, "NEG.tutor.chooseResolution1.D1Rejected", Tc("N_D1", Tutor(10, 0, 1, 0, 0, 1, 1)), "selectFromChooseResolution=1"); }
        { Reject(R, "NEG.tutor.includeHero1.rejected", Tc("N_TUT_TARGETHERO", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, includeHero = 1 })), "include/exclude 牌种旗标"); }
        { Reject(R, "NEG.tutor.includeMinions0Spells0.rejected", Tc("N_TUT_NONE", Tutor(10, 0, 0, 0, 0, 1)), "includeMinions/includeSpells 同为 0"); }
        { Reject(R, "NEG.tutor.friendlyUnits0.rejected", Tc("N_TUT_FRIENDLY0", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 0, includeMinions = 1, maxTargets = 1 })), "friendlyUnits=1∧enemyUnits=0"); }
        { Reject(R, "NEG.tutor.enemyUnits1.rejected", Tc("N_TUT_ENEMY1", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, enemyUnits = 1, includeMinions = 1, maxTargets = 1 })), "friendlyUnits=1∧enemyUnits=0"); }
        { Reject(R, "NEG.tutor.keywordFilterNegative.rejected", Tc("N_TUT_KWNEG", Tutor(10, 0, 1, 0, -1, 1)), "keywordFilter=-1"); }
        { Reject(R, "NEG.tutor.maxTargetsNegative.rejected", Tc("N_TUT_MAXNEG", Tutor(10, 0, 1, 0, 0, -1)), "maxTargets=-1"); }
        { Reject(R, "NEG.tutor.targetSelectMethod1.rejected", Tc("N_TUT_SEL1", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 1 })), "targetSelectMethod=1"); }
        { Reject(R, "NEG.tutor.traitsFilterNonZero.rejected", Tc("N_TUT_TRAITSF", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, traitsFilter = 70 })), "特性/条件筛选"); }
        { Reject(R, "NEG.tutor.pa20Enemy.rejected", Tc("N_TUT_PA20", Tutor(20, 0, 1, 0, 0, 1)), "定向抽只收 pa∈{0,10}"); }
        // ── 休眠兄弟块封闭闸（越界残形拒认；闭合残形已在 POS 记录不施加）──
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 5, valueOptions = 90 }; Reject(R, "NEG.dormant.damageRandomRange.notClosedRejected", Tc("N_DD_RANGE", lg), "休眠 damage"); }
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 3, valueOptions = 0 }; Reject(R, "NEG.dormant.damageNonNormalType3.rejected", Tc("N_DD_TYPE", lg), "damageType=3"); }
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = -2, maxDamage = -2, damageType = 0, valueOptions = 0 }; Reject(R, "NEG.dormant.damageNegativeNotPositive.rejected", Tc("N_DD_NEG", lg), "非固定正等值"); }
        { var lg = Top(10, 1); lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; Reject(R, "NEG.dormant.healRange.notFixed.rejected", Tc("N_DH_RANGE", lg), "休眠 heal"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; Reject(R, "NEG.dormant.buffBt2costChange.TAU57ShapeNotAccepted", Tc("N_DB_BT2", lg), "buffType=2"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 70 }; Reject(R, "NEG.dormant.buffBt4removeTrait.rejected", Tc("N_DB_BT4", lg), "buffType=4"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, meleeAttackValueOptions = 90 }; Reject(R, "NEG.dormant.buffBt1dynamicValueOptions90.rejected", Tc("N_DB_VO90", lg), "动态取值选项"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, doNotStack = 1 }; Reject(R, "NEG.dormant.buffBt1doNotStackFlag.rejected", Tc("N_DB_DNS", lg), "夹带旗标"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, untilEnemyTurnStart = 1 }; Reject(R, "NEG.dormant.buffBt1untilEnemyTurnStart.rejected", Tc("N_DB_UNTIL", lg), "休眠 buff(bt1)"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, permanentBuff = 1 }; Reject(R, "NEG.dormant.buffBt1permanentBuffFlag.rejected", Tc("N_DB_PERM", lg), "夹带旗标"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 350, traitValue = 2, rangeAttackChange = -1 }; Reject(R, "NEG.dormant.buffBt3negativeAttr.rejected", Tc("N_DB_BT3NEG", lg), "bt3"); }
        { var lg = Top(10, 1); lg.handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 }, limitedUses = 1, numberOfUses = 1 }; Reject(R, "NEG.dormant.handBuffNonNeutral.rejected", Tc("N_DHAND", lg), "handBuff 非中性"); }
        { var lg = Top(10, 1); lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; Reject(R, "NEG.dormant.manaBuffNonNeutral.rejected", Tc("N_DMANA", lg), "manaBuff 非中性"); }
        { var lg = Top(10, 1); lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" }, chooseCardInPlay = 1 }; Reject(R, "NEG.dormant.summonNonNeutral.rejected", Tc("N_DSUMMON", lg), "summon 非中性"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, rangeAttackChange = -2, untilPlayerTurnStart = 1, trait = 70 }; Reject(R, "NEG.dormant.buffBt1withTraitResidue.rejected", Tc("N_DB_TRAIT", lg), "夹带 trait"); }
        { var lg = Tutor(10, 0, 1, 0, 0, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; Reject(R, "NEG.dormant.tutorRow.buffBt2costChange.rejectedWholeRow", Tc("N_DT_BT2", lg), "buffType=2"); }
        R.Ok(PureZero(k0, Now()), "NEG.decode.allRejected.zeroKernelCounters.zeroOldChannels.zeroState", KD(k0, Now()));

        // 负例 DTO 直接塞进统一帧真执行口 ⇒ 不执行、零计数零状态零 RNG（含首行合法顶抽+次行非抽牌的混排：整卡拒认、绝不半抽）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 201); var p0 = ctx.Players[0]; DeckTop(ctx, 0, Spell("N1"), Spell("N2")); int r0 = ctx.RandomNumbersIndex; int f0 = p0.Fatigue, h0 = p0.Warlord.Health; Kit kk0 = Now(); int fired;
            bool exMix = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_MIX", Top(10, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 30 }), null, out fired);
            bool exD1 = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_D1", Tutor(10, 0, 1, 0, 0, 1, 1)), null, out fired);
            bool exTa30 = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_TA30", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 })), null, out fired);
            bool exDorm = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_DORM", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 } }), null, out fired);
            bool exPa = RuleCore.AtomDrawTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_PA30", Top(30, 2)), null, out fired);
            Kit kk1 = Now();
            R.Ok(!exMix && !exD1 && !exTa30 && !exDorm && !exPa && fired == 0 && p0.Hand.Count == 0 && p0.Deck.Count == 2 && Names(p0.Deck) == "N2,N1," && p0.Fatigue == f0 && p0.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && PureZero(kk0, kk1),
                "NEG.exec.rejectedDtOs.mix_drawThenCa30_D1_ta30_dormantBt2_pa30.allReturnFalse.fired0.hand0.deckUnchanged.zeroCounters.zeroState.zeroRng", "ex=" + exMix + "/" + exD1 + "/" + exTa30 + "/" + exDorm + "/" + exPa + " fired=" + fired + " hand=" + p0.Hand.Count + " deck=" + Names(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(kk0, kk1));
        }
        HardReset();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            R.Section("REG", delegate { SectionReg(R); });
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("POOL", delegate { SectionPool(R, pool); });
            R.Section("POS_LIVE", delegate { SectionPosLive(R, pool); });
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R); });
            R.Section("NEG", delegate { SectionNeg(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { CleanupAll(); }
        R.Finish();
    }
}

static class B576OrderByOrdinalExt
{
    public static string[] OrderByOrdinal(this string[] a)
    {
        var c = (string[])a.Clone(); Array.Sort(c, StringComparer.Ordinal); return c;
    }
}
