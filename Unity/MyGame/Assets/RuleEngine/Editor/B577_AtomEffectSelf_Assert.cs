// B577_AtomEffectSelf_Assert.cs — 会话517 · 基础框架 Wave2 · 线 P-SELF · M2-02
//   CardEffect 自身通道原子（bt1 属性 / bt3 特性，Kind="CardEffect"，manifest 模块 atom.card_effect）+ 退役 TacticSelfBuff 分族帧 trigger0_tactic_selfbuff。
//
// 被测：Core/StructuredAbility_AtomComposer_AtomCardEffectSelf.cs（新增：全局通用原子 + 参数载荷 + 唯一原语执行 + 运行期投影钩 + 公共 ForTest 驱动）
//       Core/StructuredAbility_AtomRegistryManifest.cs（摘除 frame.tactic_selfbuff 描述符、表尾追加 atom.card_effect 8 参描述符）
//       Core/StructuredAbility_AtomComposer_BuiltinAtoms.cs（1 行最小共享扩展：旧 v23-v13 dormant 旁表整卡钩对 UnifiedGenericPath 让路；新原子自带整卡钩）
// 只用 public API / *ForTest（Editor 程序集不碰 internal 类型）。真池 CardDatabase.Load + live truth + live 选项 SO（choice_option_cards.json 经公开 LoadChoiceOptionCards 灌旁表）；
// 合成 truth DTO 只进内存、不写任何文件。⛔ 不改旧断言/B573/B575/Program.cs/truth/台账；本类不是 Unity 权威/Player L2。
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using RuleEngine;

public static class B577_AtomEffectSelf_Assert
{
    const string Tag = "[B577SELF]";
    const int SeedBase = 577000;
    const int BT1 = 1, BT3 = 3;
    const int Perm = 0, Eot = 1, Pts = 2;
    const string Kind = "CardEffect";
    const string OldFrameKey = "trigger0_tactic_selfbuff";
    const string OldChannel = "frame.tactic_selfbuff";
    const string KernelChannel = "kernel.v23";

    static readonly string[] LiveIds = {
        "2882d40f009bf8c46a89e975c37d00ab", "2aa8026988b605d40874798f3992bc81", "2ef504be18b9be54a91ef4e6750d86c7",
        "35b64a8458fc60745b2f49204081c1cb", "4604f2deaa3fad6418e2d8f4b3dc36e4", "5b8d4332867628448a3b0e66882f8f1b",
        "59a4d20eed92a624c9512a392b163bf3", "9a13583b689e99c43b33020d7dac6e2f", "9f7068f052d4a8b4f99b007134f2d8f1",
        "ae8e1ca230ab7714e87b50e5cfe47db5", "b5cdf76897db0a84ca518725d20168a7", "c69c3f3a38002844ca8e3324850df22a",
        "d34f1b514c330e646b609a106bb8a76a", "da8a1ba85a045484eb90f55394873119", "ea971f5e838a9c14aa3790af44e42e19" };

    // 会话517 Wave2 最小原位适配（ADAPT-W2）：原常量 PoolHistShaBefore/PoolOwnedShaBefore 取自 P-SELF 单线改前基线（b29835e5…/1f2aaca0…，仅 P-SELF 世界成立）。
    // 三试点（P-DRAW Draw / P-DMG Damage+Stun / P-SELF CardEffect）合并后，可玩池 1142 张的 owner 分布与逐卡 owner 串随之变化：
    //   · 认领总数仍 105（hist NONE 1037 + 8 个在册帧 105）；行组合器 v23 仍 76；新原子 CardEffect 在可玩池认领 0（旧 SelfBuff 双 handler 已摘、认领 0）；
    //   · 6 张换主：ASH53/SOR58/dcbd2852…/c4ff2790… → trigger0_tactic|Draw；GSC59 → trigger0_tactic|Damage；GOF30 → trigger0_tactic|Damage+Stun。
    // 下列三项为合并世界实测值（来源：ADAPT-W2 mirror `ownerprobe -v B577_AtomEffectSelf` 日志 logs/b577_r0_verbose.out 的 FAIL 明细 claims/histSha/ownedSha/ownedLen；回填后复跑全绿）。
    // 检查语义不变：仍精确钉死 105 认领 + 整份直方图 SHA256 + 全部 105 张 id=owner 序列 SHA256（非放宽为目标子集或删检查）。
    const string PoolHistShaBefore = "b1ed4e68bc1f9066cff71696d968140c16500f5da50af36e464e135785b8d6ab";
    const string PoolOwnedShaBefore = "52f6664ed972045fd64f7058164e70c38fa4285c9063098be95b58165801139d";
    const int PoolClaimsBefore = 105, PoolRowComposerOwnsBefore = 76;

    // ── 基础工具 ─────────────────────────────────────────────────────────────────────────────────────────────
    static string Sha256(string s)
    {
        using (var sha = SHA256.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(s ?? ""));
            var sb = new StringBuilder(h.Length * 2);
            for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }
    }
    static string SnapText(RuleCore.AtomExecChannelSnapshotForTest s)
    {
        return "runs=" + s.Runs + " steps=" + s.Steps + " hits=" + s.Hits + " declined=" + s.Declined + " drift=" + s.Drift + " seq=" + s.CastSeq + " atoms=[" + s.AtomsText + "]";
    }
    static RuleCore.AtomExecChannelSnapshotForTest K() { return RuleCore.AtomExecSnapshotForTest(KernelChannel); }
    static RuleCore.AtomExecChannelSnapshotForTest Old() { return RuleCore.AtomExecSnapshotForTest(OldChannel); }
    static bool KernelZero(RuleCore.AtomExecChannelSnapshotForTest s)
    {
        return s.Runs == 0 && s.Steps == 0 && s.Hits == 0 && s.Declined == 0 && s.Drift == 0 && s.CastSeq == 0 && s.AtomsText == "";
    }
    static bool OldChannelZero()
    {
        if (Old().NonZeroCount() != 0) return false;
        return RuleCore.StructuredTacticSelfBuffRunsForTest == 0 && RuleCore.StructuredTacticSelfBuffStepsForTest == 0 && RuleCore.StructuredTacticSelfBuffHitsForTest == 0 && RuleCore.StructuredTacticSelfBuffDeclinedForTest == 0
            && RuleCore.StructuredTacticSelfBuffDriftRejectsForTest == 0 && RuleCore.StructuredTacticSelfBuffStatHitsForTest == 0 && RuleCore.StructuredTacticSelfBuffTraitHitsForTest == 0;
    }
    static void ResetAll()
    {
        try { RuleCore.ResetStructuredAtomRowComposerForTest(); } catch { }
        try { RuleCore.ResetStructuredTacticSelfBuffForTest(); } catch { }
    }

    // ── 夹具（同 B556/B575：真池 + 合成白板督军/部队；不跑 Unity/游戏）────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B577_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    /// <summary>tactic 型运行期卡壳（Type=tactic / CardType=20）：真 truth 卡 id 用；live 选项 SO 不在可玩池，生产选项路给的是 choiceoption 型，本类按普通正文载体 tactic 型驱动。</summary>
    static CardDef TacticCard(string id, string name)
    {
        var c = new CardDef(id, string.IsNullOrEmpty(name) ? id : name, "tactic", "", "common", "Test", 0, 0, 0, 0);
        c.AttachCardType(20);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B577_HERO0") }, new List<CardDef> { Hero("B577_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string Stats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append("/t").Append(b.TargetOwner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.Permanent ? "/perm" : "").Append(b.TraitRec != null ? "/rec" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
    }
    /// <summary>TempBuff 逐格核：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无 / Src 含给定子串。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec, string srcNeedle)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword != isKeyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNextTurn || b.UntilOpponentNextTurn || b.Permanent || (b.TraitRec != null) != wantTraitRec) continue;
            if (srcNeedle != null && (b.Src == null || b.Src.IndexOf(srcNeedle, StringComparison.Ordinal) < 0)) continue;
            return true;
        }
        return false;
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 4) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 260) s = s.Substring(0, 260); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static int BoardCount(BattleContext ctx) { int n = 0; for (int p = 0; p < 2; p++) if (ctx.Players[p] != null && ctx.Players[p].Board != null) for (int s = 0; s < ctx.Players[p].Board.Length; s++) if (ctx.Players[p].Board[s] != null) n++; return n; }

    // ── 合成 truth DTO（只进内存；⛔ 不写 truth 文件）──────────────────────────────────────────────────────────
    static CardAbilitiesTruth.BuffDto Bt1(int m, int r, int a, int h) { return new CardAbilitiesTruth.BuffDto { buffType = BT1, meleeAttackChange = m, rangeAttackChange = r, armourChange = a, healthChange = h }; }
    static CardAbilitiesTruth.BuffDto Bt3(int trait, int traitValue) { return new CardAbilitiesTruth.BuffDto { buffType = BT3, trait = trait, traitValue = traitValue }; }
    static CardAbilitiesTruth.LogicDto Row(CardAbilitiesTruth.BuffDto b) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 40, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, buff = b }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] rows)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = rows } } };
    }
    static CardAbilitiesTruth.CardDto TcWith(string id, CardAbilitiesTruth.BuffDto b) { return Tc(id, Row(b)); }
    static string Dec(CardAbilitiesTruth.CardDto tc) { return RuleCore.AtomCardEffectDecodeGenericForTest(TacticCard(tc.id, tc.name), tc); }
    static bool Exec(BattleContext ctx, int owner, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
    {
        return RuleCore.AtomCardEffectTryExecuteUnifiedForTest(ctx, owner, TacticCard(tc.id, tc.name), tc, chosen, out fired);
    }
    static bool KernelIs(RuleCore.AtomExecChannelSnapshotForTest s, int runs, int steps, int hits, int declined, int seq, string atomsText)
    {
        return s.Runs == runs && s.Steps == steps && s.Hits == hits && s.Declined == declined && s.Drift == 0 && s.CastSeq == seq && s.AtomsText == atomsText;
    }
    static bool LegacyKernelProjectionIs(RuleCore.AtomExecChannelSnapshotForTest s, int runs, int steps, int hits, int declined)
    {
        return RuleCore.StructuredAtomRowComposerRunsForTest == runs && RuleCore.StructuredAtomRowComposerStepsForTest == steps && RuleCore.StructuredAtomRowComposerHitsForTest == hits && RuleCore.StructuredAtomRowComposerDeclinedForTest == declined
            && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0 && RuleCore.StructuredAtomRowComposerHealActualForTest == 0 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 0 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  REG：登记身份 / 退役旧帧 / manifest / Boot 成员
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionRegistration(OwnerAssertReporter R)
    {
        ResetAll();
        string info = RuleCore.AtomUnifiedBodyRegisteredFrameInfoForTest();
        R.Ok(info == "trigger0_tactic|AtomThisCardPlayedFrame|0|unified", "REG.trigger0TacticStillUnifiedThisCardPlayedFrameOrder0", "info=" + info);

        string[] frames = RuleCore.AtomRegistryRegisteredFramesForTest(); int[] orders = RuleCore.AtomRegistryRegisteredFrameOrdersForTest();
        bool oldGone = Array.IndexOf(frames, OldFrameKey) < 0;
        // 合并实测：帧表 20→17 = 原 20 − selfbuff（本线退役）− draw_next（P-DRAW）− damage_next（P-DMG）；trigger0_tactic 仍 Order0/下标1，其余存活帧原序。
        R.Ok(oldGone && frames.Length == 17 && orders.Length == 17 && frames[0] == "trigger0_tactic_costchange_bulk" && frames[1] == "trigger0_tactic" && orders[1] == 0 && frames[2] == "trigger0_tactic_damage_bulk" && frames[3] == "trigger0_tactic_buffothers_bulk" && Array.IndexOf(frames, "trigger0_tactic_draw_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_damage_next") < 0,
            "REG.oldFrameUnregistered.frames20to17.threeRetiredFramesGone.trigger0TacticNowAtOrder0Index1", "n=" + frames.Length + " [0..3]=" + frames[0] + "," + frames[1] + "," + frames[2] + "," + frames[3] + " orders=" + orders[0] + "," + orders[1] + "," + orders[2] + "," + orders[3]);
        // 合并实测：P-DRAW/P-DMG 另摘 draw_next/damage_next；其余「非三试点」帧原样仍在（逐一点名存活者）。
        R.Ok(Array.IndexOf(frames, "linea_reanimate_tactic") >= 0 && Array.IndexOf(frames, "trigger0_tactic_followup410") >= 0 && Array.IndexOf(frames, "trigger0_tactic_utility_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_atom_mix") >= 0 && Array.IndexOf(frames, "trigger0_tactic_damage_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_buffothers_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_buffothers3_bulk") >= 0 && Array.IndexOf(frames, "trigger0_tactic_costchange_bulk") >= 0 && Array.IndexOf(frames, "linea_summon_variant_tactic") >= 0, "REG.otherSurvivingFramesUntouched.stillRegistered.retiredDrawNextDamageNextExcluded", "n=" + frames.Length);

        string[] kinds = RuleCore.AtomRegistryRegisteredKindsForTest(); int cardEffectKinds = 0;
        for (int i = 0; i < kinds.Length; i++) if (kinds[i] == Kind) cardEffectKinds++;
        // 合并实测：28 = 原 26 − SelfBuff 双 handler + Draw + Damage + Stun + CardEffect；CardEffect 全局仍恰 1 个，旧 SelfBuff 双 handler 不在。
        R.Ok(cardEffectKinds == 1 && Array.IndexOf(kinds, "TacticSelfBuff.AddStats") < 0 && Array.IndexOf(kinds, "TacticSelfBuff.AddTrait") < 0 && kinds.Length == 28 && kinds[24] == "Draw" && kinds[25] == "Damage" && kinds[26] == "Stun" && kinds[27] == Kind,
            "REG.kinds:oneGlobalCardEffectHandler.oldSelfBuffTwoHandlersGone.merged28=26-2+DrawDamageStunCardEffect", "n=" + kinds.Length + " cardEffect=" + cardEffectKinds);
        R.Ok(Array.IndexOf(kinds, "Heal") >= 0 && Array.IndexOf(kinds, "AddStats") >= 0 && Array.IndexOf(kinds, "AddTrait") >= 0 && Array.IndexOf(kinds, "LineC.BuffSelfStats") >= 0, "REG.builtinAndLineCHandlersStillRegistered", "n=" + kinds.Length);

        string[] shapes = RuleCore.AtomRegistryRegisteredShapesForTest();
        R.Ok(shapes.Length == 21 && Array.IndexOf(shapes, "ta20_ca40_self") >= 0, "REG.noNewAdapterRegistered.reuseGlobalTa20Ca40Self.shapesStill21", "n=" + shapes.Length);

        var m = RuleCore.AtomRegistryManifestForTest(); bool hasNew = false, oldDescGone = true; string newInfo = "";
        for (int i = 0; i < m.Length; i++)
        {
            var d = m[i];
            if (d.Id == "frame.tactic_selfbuff") oldDescGone = false;
            if (d.Id == "atom.card_effect")
            {
                hasNew = true;
                newInfo = d.Id + "|cat=" + d.Category + "|ord=" + d.Order + "|reg=" + d.RegisterMethodName + "|reset=" + (d.ResetMethodName ?? "<null>") + "|hasReset=" + d.HasReset + "|timing=" + d.Timing + "|prefix=" + (d.LegacyTokenPrefix ?? "<null>") + "|eligible=" + d.UnifiedBodyAtoms + "|core=" + d.UnifiedBodyCore + "|caps=" + string.Join(",", d.Capabilities);
            }
        }
        R.Ok(hasNew && oldDescGone && m.Length == 16, "REG.manifest16:oldSelfBuffDescriptorRemoved.newAtomCardEffectAppended", "count=" + m.Length + " " + newInfo);
        // 合并实测：三试点统一用新增枚举 Category=Atom，Order 表尾追加 16/17/18 ⇒ atom.card_effect 为 Atom/Order18（其余字段逐字同 P-SELF 设计）。
        R.Ok(newInfo == "atom.card_effect|cat=Atom|ord=18|reg=RegisterRowComposerAtomCardEffect|reset=<null>|hasReset=False|timing=C01|prefix=<null>|eligible=True|core=False|caps=atom.CardEffect,channel.Self.bt1_addStats,channel.Self.bt3_addTrait",
            "REG.descriptor:newAtomCategoryAtomOrder18.EligibleWithUnifiedBodyAtomsTrue.CoreFalse.noOwnReset.noOwnToken", newInfo);

        string[] members = RuleCore.AtomRegistryBootMembersForTest(); int atomMembers = 0; string member = "";
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i].IndexOf("frame.tactic_selfbuff|", StringComparison.Ordinal) >= 0 || members[i].IndexOf("frame.tactic_selfbuff", StringComparison.Ordinal) == 0) R.Ok(false, "REG.bootMembers.oldModuleStillPresent", members[i]);
            if (members[i].IndexOf("atom.card_effect|", StringComparison.Ordinal) == 0) { atomMembers++; member = members[i]; }
        }
        R.Ok(atomMembers == 1 && member.StartsWith("atom.card_effect|handler|CardEffect|", StringComparison.Ordinal), "REG.bootMembers:atomModuleExactlyOneHandlerCardEffectAndNoFrame", "members=" + atomMembers + " [" + member + "] total=" + members.Length);
        R.Ok(RuleCore.AtomRegistryIsSealedForTest, "REG.registrySealedAfterBoot", "sealed=" + RuleCore.AtomRegistryIsSealedForTest);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  POOL：全池 diff（改前钉住的摘要逐字相等；新原子在可玩池认领 0）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var hist = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var owned = new StringBuilder();
        int claims = 0, selfbuffOwned = 0, cardEffectOwned = 0, genericOkCount = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            string o = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(c);
            string frame = o.StartsWith("NONE|", StringComparison.Ordinal) ? "NONE" : o.Substring(0, o.IndexOf('|'));
            int h; hist.TryGetValue(frame, out h); hist[frame] = h + 1;
            if (frame != "NONE")
            {
                claims++;
                owned.Append(c.Id).Append('=').Append(o).Append("; ");
                if (frame == OldFrameKey) selfbuffOwned++;
                if (o.IndexOf("|" + Kind, StringComparison.Ordinal) >= 0) cardEffectOwned++;
            }
            string g = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(c);
            if (g != null && g.StartsWith("OK|", StringComparison.Ordinal)) genericOkCount++;
        }
        var hs = new StringBuilder(); foreach (var kv in hist) hs.Append(kv.Key).Append('=').Append(kv.Value).Append("; ");
        string histText = hs.ToString(), ownedText = owned.ToString();
        R.Ok(claims == PoolClaimsBefore && Sha256(histText) == PoolHistShaBefore && Sha256(ownedText) == PoolOwnedShaBefore,
            "POOL.diffZeroVsMergedWave2Baseline:claims105.histogramAndFullOwnedListSha256Identical", "claims=" + claims + " histSha=" + Sha256(histText) + " ownedSha=" + Sha256(ownedText) + " ownedLen=" + ownedText.Length);
        // 合并实测：旧 SelfBuff 帧与 CardEffect 原子在可玩池认领仍 0；通用路径 OK 的恰 6 张 = 生产原子 Draw×4 + Damage(GSC59) + Damage+Stun(GOF30)，无 CardEffect 扩面。
        R.Ok(selfbuffOwned == 0 && cardEffectOwned == 0 && genericOkCount == 6, "POOL.cardEffectAtomClaimsNoPlayableCard.selfbuffGone.genericOkExactlySixRealAtomCardsDraw4Damage1DamageStun1.noExpansion", "selfbuff=" + selfbuffOwned + " cardEffect=" + cardEffectOwned + " genericOk=" + genericOkCount);
        // 合并实测：trigger0_tactic 34→40（+4 Draw、+GSC59/GOF30 两张 Damage 系）；三个退役帧 selfbuff/draw_next/damage_next 均 0 认领不在直方图；其余桶逐字不变（NONE 仍 1037、总 1142）。
        R.Ok(histText.StartsWith("NONE=1037; linea_reanimate_tactic=3; linea_summon_variant_tactic=2; trigger0_tactic=40; ", StringComparison.Ordinal) && histText.IndexOf("trigger0_tactic_selfbuff=", StringComparison.Ordinal) < 0 && histText.IndexOf("trigger0_tactic_draw_next=", StringComparison.Ordinal) < 0 && histText.IndexOf("trigger0_tactic_damage_next=", StringComparison.Ordinal) < 0,
            "POOL.histogram:allThreeRetiredFramesNeverOwnAnyPoolCard.mergedOwnersIntact.trigger0Tactic40", "hist=" + histText);
        int owns = 0; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(pool[i])) owns++;
        R.Ok(owns == PoolRowComposerOwnsBefore, "POOL.rowComposerGateStillOwns76.legacyLanesNotStolen", "owns=" + owns);
        // 合并实测：TL43（旧窄形）与 AM47（utility 专门帧）owner 原样；ASH53 已由 P-DRAW 换主 trigger0_tactic|Draw；GSC59 已由 P-DMG 换主 trigger0_tactic|Damage（各自不再由已退役旧帧认领）。
        R.Ok(RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "TL43")) == "trigger0_tactic|Heal+AddStats" && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "ASH53")) == "trigger0_tactic|Draw"
            && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")) == "trigger0_tactic|Damage" && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM47")) == "trigger0_tactic_utility_bulk|TacticUtility.ResetDuty+LineA.DrawExpanded",
            "POOL.representativeOwnersMergedWorld.TL43LegacyKept.AM47UtilityKept.ASH53Draw.GSC59Damage", "TL43=" + RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "TL43")) + " | ASH53=" + RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "ASH53")) + " | GSC59=" + RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")) + " | AM47=" + RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM47")));
        ResetAll();
        R.Ok(OldChannelZero() && KernelZero(K()), "POOL.pureReadDiagnosticsNoCountersAfterReset", SnapText(K()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  LIVE：15 张 live 选项 SO truth（bt1×11 + bt3×4）经【生产入口】StructuredAtomTryExecuteTacticForTest → 唯一正文帧 → 全局 CardEffect
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void ExpectedLive(string id, out int atk, out int rng, out int arm, out int hp, out int mhp, out string traitKey)
    {
        atk = 2; rng = 1; arm = 0; hp = 5; mhp = 5; traitKey = null;
        if (id == "2882d40f009bf8c46a89e975c37d00ab") { hp = 8; mhp = 8; }
        else if (id == "2aa8026988b605d40874798f3992bc81") { hp = 7; mhp = 7; }
        else if (id == "2ef504be18b9be54a91ef4e6750d86c7") { atk = 5; }
        else if (id == "35b64a8458fc60745b2f49204081c1cb") { rng = 3; }
        else if (id == "4604f2deaa3fad6418e2d8f4b3dc36e4") { arm = 1; }
        else if (id == "5b8d4332867628448a3b0e66882f8f1b") { atk = 4; }
        else if (id == "59a4d20eed92a624c9512a392b163bf3") { traitKey = "stealth"; }
        else if (id == "9a13583b689e99c43b33020d7dac6e2f") { traitKey = "stealth"; }
        else if (id == "9f7068f052d4a8b4f99b007134f2d8f1") { atk = 4; }
        else if (id == "ae8e1ca230ab7714e87b50e5cfe47db5") { arm = 1; }
        else if (id == "b5cdf76897db0a84ca518725d20168a7") { rng = 4; }
        else if (id == "c69c3f3a38002844ca8e3324850df22a") { traitKey = "vanguard"; }
        else if (id == "d34f1b514c330e646b609a106bb8a76a") { rng = 3; }
        else if (id == "da8a1ba85a045484eb90f55394873119") { traitKey = "vanguard"; }
        else if (id == "ea971f5e838a9c14aa3790af44e42e19") { hp = 7; mhp = 7; }
    }
    static void SectionLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var optDefs = CardDatabase.LoadChoiceOptionCards();
        R.Ok(optDefs != null && optDefs.Count >= 57, "LIVE.fixture.choiceOptionCardsLoadedForAbilityBuffsSideTable", "optionDefs=" + (optDefs == null ? -1 : optDefs.Count));
        int acc = 0;
        for (int i = 0; i < LiveIds.Length; i++)
        {
            ResetAll();
            string id = LiveIds[i]; var tc = CardAbilitiesTruth.Find(id);
            if (tc == null) { R.Ok(false, "LIVE." + id.Substring(0, 8) + ".truthPresent", "truth missing"); continue; }
            var card = TacticCard(id, tc.name);
            bool notInPool = Get(pool, id) == null;
            int sideRows = CardDatabase.AbilityBuffsOf(id) != null ? CardDatabase.AbilityBuffsOf(id).Count : -1;
            string owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(card);
            string generic = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(card);
            string why = RuleCore.AtomUnifiedBodyGenericWhyForTest(card);

            var ctx = Ctx(pool, SeedBase + 10 + i);
            var u = Place(ctx, 0, 0, Troop("B577_T_" + i, 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B577_M_" + i, 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B577_F_" + i, 4, 7, 3));
            if (u == null || mate == null || foe == null) { R.Ok(false, "LIVE." + id.Substring(0, 8) + ".setup", "missing units"); continue; }
            int atk, rng, arm, hp, mhp; string traitKey; ExpectedLive(id, out atk, out rng, out arm, out hp, out mhp, out traitKey);
            bool isStat = tc.abilities[0].logic[0].buff.buffType == BT1;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, u, out fired); RuleCore.PumpActionQueues(ctx);
            var k = K();
            bool stats = u.Attack == atk && u.RangedAttack == rng && u.Armor == arm && u.Health == hp && u.MaxHealth == mhp && u.MaxHealth == u.Health && TempCount(u) == 0;
            bool traitOk = traitKey == null ? true : (u.KwValue(traitKey) > 0 && u.TraitEffects != null && u.TraitEffects.Count > 0);
            bool bystanders = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && mate.KwValue("stealth") == 0 && mate.KwValue("vanguard") == 0 && TempCount(mate) == 0
                && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Armor == 0 && foe.Health == 7 && foe.MaxHealth == 7 && foe.KwValue("stealth") == 0 && foe.KwValue("vanguard") == 0 && TempCount(foe) == 0;
            bool ledgerOk = KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && k.AtomNames != null && k.AtomNames.Length == 1 && k.AtomNames[0] == Kind && LegacyKernelProjectionIs(k, 1, 1, 1, 0) && OldChannelZero();
            bool logsOk = CountLog(ctx, ev0, "CardEffect[self]") >= 1 && CountLog(ctx, ev0, "唯一原语") >= 1 && CountLog(ctx, ev0, "TacticSelfBuff") == 0 && CountLog(ctx, ev0, "atomtsb:") == 0
                && CountLog(ctx, ev0, isStat ? (tc.abilities[0].logic[0].buff.untilEndOfTurn == 0 && tc.abilities[0].logic[0].buff.untilPlayerTurnStart == 0 ? "ScbApplyAddStats" : "TsbApplyAddStats") : "TbApplyTrait") >= 1;
            bool owners = owner == "trigger0_tactic|" + Kind && generic == "OK|" + Kind + "|targets:ta20_ca40_self" && why == "OK";
            bool good = ok && fired == 1 && stats && traitOk && bystanders && ctx.RandomNumbersIndex == ri0 && ledgerOk && logsOk && owners && notInPool && sideRows == 1;
            if (good) acc++;
            R.Ok(good, "LIVE." + id.Substring(0, 8) + (isStat ? ".bt1.AddStats" : ".bt3.AddTrait") + ".unifiedFrameClaimedAndExecutedViaProductionEntry.fired1", "inPool=" + (notInPool ? 0 : 1) + " sideRows=" + sideRows + " owner=" + owner + " generic=" + generic + " ok=" + ok + " fired=" + fired + " carrier[" + Stats(u) + " " + (traitKey ?? "-") + "→" + (traitKey != null ? u.KwValue(traitKey).ToString() : "-") + " " + TempDump(u) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " kernel[" + SnapText(k) + "] legacy9[runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " stat=" + RuleCore.StructuredAtomRowComposerStatHitsForTest + " trait=" + RuleCore.StructuredAtomRowComposerTraitHitsForTest + "] oldChannelNonZero=" + Old().NonZeroCount() + " logs=" + logsOk + " " + Tail(ctx, ev0, 1));
        }
        R.Ok(acc == 15, "LIVE.all15RealTruthCardsTakenOverByGlobalCardEffect.exactFinalStats", "accepted=" + acc + "/15");
        ResetAll();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_POS：bt1 四属性/doNotStack/effectName/限时 EOT·PTS 到期；bt3 永久·EOT·PTS·数值词/层数；多行混排；休眠残块只记录
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionSynthPositive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① bt1 四属性同卡一次：melee+1 / ranged+2 / armour+1 / health+3（永久 Scb fold=1）→ 四属性全部走唯一原语。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 41); var u = Place(ctx, 0, 0, Troop("B577_P4", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B577_P4_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B577_P4_F", 4, 7, 3));
            var tc = Tc("B577_SYN_PERM4", Row(Bt1(1, 2, 1, 3))); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            string dec = Dec(tc); bool ok = Exec(ctx, 0, tc, u, out fired); RuleCore.PumpActionQueues(ctx);
            var k = K();
            bool good = u != null && dec == "OK|trigger0_tactic|generic|CardEffect|targets:ta20_ca40_self|adapters:LineCTa20Ca40SelfAdapter" && ok && fired == 1 && Stats(u) == "atk=3 rng=3 arm=1 hp=8/8 alive=1 rem=0" && TempCount(u) == 0
                && mate.Attack == 3 && mate.Health == 6 && foe.Health == 7 && foe.Attack == 4 && ctx.RandomNumbersIndex == ri0
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 1, 1, 1, 0) && OldChannelZero()
                && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") >= 1 && CountLog(ctx, ev0, "addStats(1) melee+1 ranged+2 armour+1 health+3") >= 1;
            R.Ok(good, "SYN.bt1.permanentAllFourStats.melee+1.ranged+2.armour+1.health+3.onlyCarrier", "dec=" + dec + " ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k) + " " + Tail(ctx, ev0, 2));
        }
        // ② effectName 只是表现标签：无标签 / TL49 / 任意串 → 结果逐字相同（bt1 melee+2）。
        {
            string[] labels = { null, "TL49", "任意显示标签 Any#Label" }; int same = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                ResetAll(); var ctx = Ctx(pool, SeedBase + 42 + i); var u = Place(ctx, 0, 0, Troop("B577_EN_" + i, 2, 5, 1));
                var tc = TcWith("B577_SYN_EN_" + i, Bt1(2, 0, 0, 0)); tc.abilities[0].logic[0].buff.effectName = labels[i]; int fired = -1;
                bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
                bool good = ok && fired == 1 && Stats(u) == "atk=4 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)");
                if (good) same++;
                R.Ok(good, "SYN.bt1.effectNameInert.label" + i, "label=" + (labels[i] ?? "<null>") + " ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + SnapText(k));
            }
            R.Ok(same == 3, "SYN.bt1.effectNameInert.all3LabelsSameOutcome", "same=" + same + "/3");
        }
        // ③ bt1 doNotStack=1（live 4604 形）两次施放：每次独立记录、增量照常全额施加（Scb 逐条独立）。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 45); var u = Place(ctx, 0, 0, Troop("B577_DNS", 2, 5, 1));
            var tc = TcWith("B577_SYN_DNS", new CardAbilitiesTruth.BuffDto { buffType = BT1, armourChange = 1, doNotStack = 1, effectName = "TL50" }); int ev0 = ctx.Events.Count; int f1 = -1, f2 = -1;
            bool ok1 = Exec(ctx, 0, tc, u, out f1); bool ok2 = Exec(ctx, 0, tc, u, out f2); var k = K();
            bool good = ok1 && ok2 && f1 == 1 && f2 == 1 && Stats(u) == "atk=2 rng=1 arm=2 hp=5/5 alive=1 rem=0" && TempCount(u) == 0
                && KernelIs(k, 2, 2, 2, 0, 2, Kind + "(runs=2 steps=2 hits=2 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 2, 2, 2, 0) && OldChannelZero()
                && CountLog(ctx, ev0, "doNotStack=1(独立记录，全长施加)") == 2 && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") == 2;
            R.Ok(good, "SYN.bt1.doNotStack1.twiceCast.fullArmourEachTime.independent.scbPrimitiveTwice", "ok=" + ok1 + "/" + ok2 + " fired=" + f1 + "/" + f2 + " " + Stats(u) + " " + SnapText(k));
        }
        // ④ 多行混排：bt1 melee+1 → bt1 health+2 → bt3 vanguard（同一令牌贯穿 3 行；逐原子只有 CardEffect 一种 kind：runs1 steps3 hits3）。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 46); var u = Place(ctx, 0, 0, Troop("B577_MULTI", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B577_MULTI_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B577_MULTI_F", 4, 7, 3));
            var tc = Tc("B577_SYN_MULTI3", Row(Bt1(1, 0, 0, 0)), Row(Bt1(0, 0, 0, 2)), Row(Bt3(980, 0))); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            string dec = Dec(tc); bool ok = Exec(ctx, 0, tc, u, out fired); RuleCore.PumpActionQueues(ctx); var k = K();
            bool good = u != null && dec == "OK|trigger0_tactic|generic|CardEffect+CardEffect+CardEffect|targets:ta20_ca40_self+ta20_ca40_self+ta20_ca40_self|adapters:LineCTa20Ca40SelfAdapter+LineCTa20Ca40SelfAdapter+LineCTa20Ca40SelfAdapter" && ok && fired == 3
                && Stats(u) == "atk=3 rng=1 arm=0 hp=7/7 alive=1 rem=0" && u.KwValue("vanguard") > 0 && TempCount(u) == 0 && mate.Health == 6 && mate.Attack == 3 && foe.Health == 7 && ctx.RandomNumbersIndex == ri0
                && KernelIs(k, 1, 3, 3, 0, 1, Kind + "(runs=1 steps=3 hits=3 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 1, 3, 3, 0) && OldChannelZero() && k.AtomNames.Length == 1
                && CountLog(ctx, ev0, "addStats(1)") >= 2 && CountLog(ctx, ev0, "addTrait(3) vanguard(980)") >= 1 && CountLog(ctx, ev0, "TacticSelfBuff") == 0;
            R.Ok(good, "SYN.multiRow3.bt1+bt1+bt3.allRowsTruthOrder.fired3.sameCastToken.kernelSteps3.perAtomRuns1", "dec=" + dec + " ok=" + ok + " fired=" + fired + " " + Stats(u) + " vanguard=" + u.KwValue("vanguard") + " " + SnapText(k) + " " + Tail(ctx, ev0, 1));
        }
        // ⑤ bt1 限时 EOT：melee+2 → TsbApplyAddStats 挂既有 TempBuff（Src=B03W2|<id>|E|atomv23:<id>#1），本方回合末撤。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 47); var u = Place(ctx, 0, 0, Troop("B577_EOT", 2, 5, 1));
            var b = Bt1(2, 0, 0, 0); b.untilEndOfTurn = 1; var tc = TcWith("B577_SYN_EOT", b); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool on = ok && fired == 1 && Stats(u) == "atk=4 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 1
                && HasTemp(u, false, "attack", 2, 0, false, false, "B03W2|B577_SYN_EOT|E|atomv23:B577_SYN_EOT#1") && ctx.RandomNumbersIndex == ri0
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 1, 1, 1, 0) && OldChannelZero()
                && CountLog(ctx, ev0, "唯一原语 TsbApplyAddStats") >= 1 && CountLog(ctx, ev0, "src=atomv23:B577_SYN_EOT#1") >= 1;
            R.Ok(on, "SYN.bt1.EOT.melee+2.tsb.applied.oneTemp.srcOwnKernelCastToken", "ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k));
            string kStay = SnapText(K()); EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && SnapText(K()) == kStay && OldChannelZero(),
                "SYN.bt1.EOT.afterOwnEndTurn.revertsToBase.temp0.ledgerFrozen", "active=" + ctx.Active + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(K()) + " " + Tail(ctx, ev0, 1));
        }
        // ⑥ bt1 限时 PTS：ranged+2 → UntilMyNextTurn TempBuff（Src …|P|atomv23:<id>#1）；撑过自己回合末与对手回合，施放者下回合开始撤。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 48); var u = Place(ctx, 0, 0, Troop("B577_PTS", 2, 5, 1));
            var b = Bt1(0, 2, 0, 0); b.untilPlayerTurnStart = 1; var tc = TcWith("B577_SYN_PTS", b); int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool on = ok && fired == 1 && Stats(u) == "atk=2 rng=3 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 1
                && HasTemp(u, false, "ranged", 2, 0, true, false, "B03W2|B577_SYN_PTS|P|atomv23:B577_SYN_PTS#1")
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)");
            R.Ok(on, "SYN.bt1.PTS.ranged+2.tsb.applied.oneTemp.myNextTrue.srcP", "ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k));
            string kStay = SnapText(K()); EndAndPump(ctx);
            bool a1 = ctx.Active == 1 && u.RangedAttack == 3 && TempCount(u) == 1 && SnapText(K()) == kStay;
            BeginAndPump(ctx); bool a2 = ctx.Active == 1 && u.RangedAttack == 3 && TempCount(u) == 1;
            EndAndPump(ctx); bool a3 = ctx.Active == 0 && u.RangedAttack == 3 && TempCount(u) == 1;
            BeginAndPump(ctx); bool a4 = ctx.Active == 0 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && SnapText(K()) == kStay && OldChannelZero();
            R.Ok(a1 && a2 && a3 && a4, "SYN.bt1.PTS.survivesOwnEndAndOpponentTurn.revertsAtCasterNextTurnStart.temp0", "a1..a4=" + a1 + "/" + a2 + "/" + a3 + "/" + a4 + " active=" + ctx.Active + " " + Stats(u) + " " + TempDump(u));
        }
        // ⑦ bt1 限时 health+2 与 armour+1 同卡 EOT：Tsb 原语 health/armour 两支；回合末当前生命/护甲/TempBuff 一并还原。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 49); var u = Place(ctx, 0, 0, Troop("B577_EOT_HA", 2, 5, 1));
            var b = Bt1(0, 0, 1, 2); b.untilEndOfTurn = 1; var tc = TcWith("B577_SYN_EOTHA", b); int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool on = ok && fired == 1 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 1 && u.Health == 7 && u.MaxHealth == 7 && TempCount(u) == 2
                && HasTemp(u, false, "health", 2, 0, false, false, "B03W2|B577_SYN_EOTHA|E|atomv23:B577_SYN_EOTHA#1") && HasTemp(u, false, "armour", 1, 0, false, false, "B03W2|B577_SYN_EOTHA|E|atomv23:B577_SYN_EOTHA#1")
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)");
            R.Ok(on, "SYN.bt1.EOT.health+2.armour+1.tsb.bothApplied.twoTemps", "ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0, "SYN.bt1.EOT.healthArmour.revertedAfterOwnEndTurn.temp0", "active=" + ctx.Active + " " + Stats(u) + " " + TempDump(u));
        }
        // ⑧ bt3 限时 EOT：vanguard(980,0) → TbApplyTrait 挂 IsKeyword TempBuff（TraitRec；Src=B476|<id>），回合末撤，副本/敌方不动。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 50); var u = Place(ctx, 0, 0, Troop("B577_KWEOT", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B577_KWEOT_M", 3, 6, 2));
            var b = Bt3(980, 0); b.untilEndOfTurn = 1; b.effectName = "TL49"; var tc = TcWith("B577_SYN_KWEOT", b); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool on = ok && fired == 1 && u.KwValue("vanguard") == 1 && TempCount(u) == 1 && HasTemp(u, true, "vanguard", 1, 0, false, true, "B476|B577_SYN_KWEOT") && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0"
                && mate.KwValue("vanguard") == 0 && TempCount(mate) == 0 && ctx.RandomNumbersIndex == ri0 && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 1, 1, 1, 0) && OldChannelZero()
                && CountLog(ctx, ev0, "唯一原语 TbApplyTrait") >= 1;
            R.Ok(on, "SYN.bt3.EOT.vanguard(980).tbApplyTrait.kw1.oneKeywordTemp.traitRec.onlyCarrier", "ok=" + ok + " fired=" + fired + " kw=" + u.KwValue("vanguard") + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k));
            string kStay = SnapText(K()); EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && u.KwValue("vanguard") == 0 && TempCount(u) == 0 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && mate.KwValue("vanguard") == 0 && SnapText(K()) == kStay && OldChannelZero(),
                "SYN.bt3.EOT.afterOwnEndTurn.vanguardRemoved.temp0.statsUntouched.ledgerFrozen", "active=" + ctx.Active + " kw=" + u.KwValue("vanguard") + " " + Stats(u) + " " + TempDump(u));
        }
        // ⑨ bt3 限时 PTS：stealth(70,0) 带休眠 armour+1 / health+2 → 只施加 stealth（armour/health 不施加）；撑过自己回合末与对手回合，施放者下回合开始撤。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 51); var u = Place(ctx, 0, 0, Troop("B577_KWPTS", 2, 5, 1));
            var b = Bt3(70, 0); b.untilPlayerTurnStart = 1; b.armourChange = 1; b.healthChange = 2; b.effectName = "TL50"; var tc = TcWith("B577_SYN_KWPTS", b); int ev0 = ctx.Events.Count; int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool on = ok && fired == 1 && u.KwValue("stealth") == 1 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && u.MaxHealth == 5 && TempCount(u) == 1
                && HasTemp(u, true, "stealth", 1, 0, true, true, "B476|B577_SYN_KWPTS") && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)")
                && CountLog(ctx, ev0, "dormant attr m=0 r=0 a=1 h=2") >= 1;
            R.Ok(on, "SYN.bt3.PTS.stealth(70).dormantArmour1.health2.recordedNotApplied.myNextTrue.traitRec", "ok=" + ok + " fired=" + fired + " kw=" + u.KwValue("stealth") + " " + Stats(u) + " " + TempDump(u) + " " + SnapText(k));
            string kStay = SnapText(K()); EndAndPump(ctx);
            bool a1 = ctx.Active == 1 && u.KwValue("stealth") == 1 && TempCount(u) == 1 && u.Armor == 0 && u.MaxHealth == 5 && SnapText(K()) == kStay;
            BeginAndPump(ctx); bool a2 = ctx.Active == 1 && u.KwValue("stealth") == 1 && TempCount(u) == 1;
            EndAndPump(ctx); bool a3 = ctx.Active == 0 && u.KwValue("stealth") == 1 && TempCount(u) == 1;
            BeginAndPump(ctx); bool a4 = ctx.Active == 0 && u.KwValue("stealth") == 0 && TempCount(u) == 0 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && SnapText(K()) == kStay && OldChannelZero();
            R.Ok(a1 && a2 && a3 && a4, "SYN.bt3.PTS.stealthSurvivesOwnEndAndOpponentTurn.removedAtCasterNextTurnStart.temp0.dormantNeverApplied", "a1..a4=" + a1 + "/" + a2 + "/" + a3 + "/" + a4 + " active=" + ctx.Active + " kw=" + u.KwValue("stealth") + " " + Stats(u) + " " + TempDump(u));
        }
        // ⑩ bt3 数值词永久：shuriken(1120) traitValue=2 → 写入层数 2；纯存在词 tv=0 写 1（live vanguard/stealth 已证）。⛔ 不改写 traitValue。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 52); var u = Place(ctx, 0, 0, Troop("B577_VALUED", 2, 5, 1));
            var tc = TcWith("B577_SYN_VALUED", Bt3(1120, 2)); int ev0 = ctx.Events.Count; int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); var k = K();
            bool good = ok && fired == 1 && u.KwValue("shuriken") == 2 && TempCount(u) == 0 && u.TraitEffects != null && u.TraitEffects.Count > 0 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0"
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && OldChannelZero() && CountLog(ctx, ev0, "shuriken(1120) traitValue=2（写入层数 2）") >= 1;
            R.Ok(good, "SYN.bt3.permanent.valuedShuriken(1120).tv2.writes2Layers.permNoTemp", "ok=" + ok + " fired=" + fired + " shuriken=" + u.KwValue("shuriken") + " " + Stats(u) + " " + SnapText(k));
        }
        // ⑪ bt1 休眠兄弟块任意形状：damage 区间+类型3 / heal 区间 / summon 2 只 / handBuff / manaBuff → 只记录不拒认、不施加、不掷骰、不放单位。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 53); var u = Place(ctx, 0, 0, Troop("B577_DORM_S", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B577_DORM_SM", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B577_DORM_SF", 4, 7, 3));
            var lg = Row(Bt1(2, 0, 0, 0));
            lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 5, damageType = 3, valueOptions = 0 };
            lg.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 4, valueOptions = 0 };
            lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "4d34dummy0000000000000000000000", "4d34dummy0000000000000000000001" } };
            lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10, limitedUses = 1, numberOfUses = 1 };
            lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 2, friendlyPlayer = 1 };
            var tc = Tc("B577_SYN_DORM_S", lg); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1; int board0 = BoardCount(ctx);
            bool ok = Exec(ctx, 0, tc, u, out fired); RuleCore.PumpActionQueues(ctx); var k = K();
            bool good = ok && fired == 1 && Stats(u) == "atk=4 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && mate.Health == 6 && mate.Attack == 3 && foe.Health == 7 && foe.Attack == 4 && BoardCount(ctx) == board0 && ctx.RandomNumbersIndex == ri0
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && OldChannelZero()
                && CountLog(ctx, ev0, "dormantDamage=2..5 type=3 dormantHeal=2..4 dormantSummon=2 dormantHand=1 dormantMana=1") >= 1 && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") >= 1;
            R.Ok(good, "SYN.bt1.dormantSiblingsArbitraryShape.recordedNotRejected.notApplied.noDamage.noHeal.noSummon.noRng", "ok=" + ok + " fired=" + fired + " " + Stats(u) + " mate[" + Stats(mate) + "] foe[" + Stats(foe) + "] board=" + board0 + "→" + BoardCount(ctx) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + SnapText(k) + " " + Tail(ctx, ev0, 1));
        }
        // ⑫ bt3 休眠属性残键 + 兄弟块：只施加 trait；属性/伤害不施加不掷骰；审计列写入日志。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 54); var u = Place(ctx, 0, 0, Troop("B577_DORM_T", 2, 5, 1)); var foe = Place(ctx, 1, 0, Troop("B577_DORM_TF", 4, 7, 3));
            var b = Bt3(70, 0); b.armourChange = 1; b.healthChange = 2; var lg = Row(b); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 4, maxDamage = 4, damageType = 0, valueOptions = 0 };
            var tc = Tc("B577_SYN_DORM_T", lg); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = Exec(ctx, 0, tc, u, out fired); RuleCore.PumpActionQueues(ctx); var k = K();
            bool good = ok && fired == 1 && u.KwValue("stealth") == 1 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && foe.Health == 7 && ctx.RandomNumbersIndex == ri0
                && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && OldChannelZero()
                && CountLog(ctx, ev0, "dormant attr m=0 r=0 a=1 h=2 damage=4..4 type=0") >= 1 && CountLog(ctx, ev0, "唯一原语 TbApplyTrait") >= 1;
            R.Ok(good, "SYN.bt3.dormantAttrsAndDamageSibling.onlyStealthApplied.statsUntouched.recordedInLog", "ok=" + ok + " fired=" + fired + " kw=" + u.KwValue("stealth") + " " + Stats(u) + " foeHp=" + foe.Health + " " + SnapText(k) + " " + Tail(ctx, ev0, 1));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_EDGE：chosen=null / 已死 / 残骸 / 多次零命中；原语拒收口径与原版一致
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionSynthEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① chosen=null：ta20_ca40_self 共享契约 InvalidRequest → 整卡不执行，kernel 零计数零令牌。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 61); var tc = TcWith("B577_EDGE_NULL", Bt1(3, 0, 0, 0)); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = Exec(ctx, 0, tc, null, out fired); var k = K();
            R.Ok(!ok && fired == 0 && KernelZero(k) && OldChannelZero() && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "ResolveUnitTargets 状态=InvalidRequest") == 1,
                "EDGE.chosenNull.ta20InvalidRequest.wholeCardDeclined.kernelZeroState.zeroCountersZeroToken", "ok=" + ok + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + SnapText(k) + " " + Tail(ctx, ev0, 2));
        }
        // ② chosen 已死：契约给 [chosen] → 认领 runs1/steps1，原语拒收 ⇒ hits0/declined1；死单位属性不变。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 62); var dead = Place(ctx, 0, 0, Troop("B577_DEAD", 2, 5, 1)); if (dead != null) dead.Health = 0;
            var tc = TcWith("B577_EDGE_DEAD", Bt1(0, 0, 0, 3)); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired = -1;
            bool ok = Exec(ctx, 0, tc, dead, out fired); var k = K();
            R.Ok(ok && fired == 0 && Stats(dead) == "atk=2 rng=1 arm=0 hp=0/5 alive=0 rem=0" && ctx.RandomNumbersIndex == ri0 && KernelIs(k, 1, 1, 0, 1, 1, Kind + "(runs=1 steps=1 hits=0 declined=1 drift=0)") && LegacyKernelProjectionIs(k, 1, 1, 0, 1) && OldChannelZero() && CountLog(ctx, ev0, "未施加（已死") >= 1,
                "EDGE.deadCarrier.claimedThenScbPrimitiveDeclines.fired0.kernelHits0.declined1.statsUntouched", "ok=" + ok + " fired=" + fired + " " + Stats(dead) + " " + SnapText(k));
        }
        // ③ chosen 残骸 + bt1 纯护甲/近战（h=0）：原语只收带 healthChange 的 addStats ⇒ 整条不生效 declined1；残骸属性不变。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 63); var rem = Place(ctx, 0, 0, Troop("B577_REM_A", 2, 5, 1)); if (rem != null) rem.IsRemnant = true;
            var tc = TcWith("B577_EDGE_REMA", Bt1(3, 0, 1, 0)); int ev0 = ctx.Events.Count; int fired = -1;
            bool ok = Exec(ctx, 0, tc, rem, out fired); var k = K();
            R.Ok(ok && fired == 0 && Stats(rem) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=1" && KernelIs(k, 1, 1, 0, 1, 1, Kind + "(runs=1 steps=1 hits=0 declined=1 drift=0)") && CountLog(ctx, ev0, "是残骸") >= 1,
                "EDGE.remnant.bt1NoHealthChange.scbPrimitiveDeclines.fired0.declined1.statsUntouched", "ok=" + ok + " fired=" + fired + " " + Stats(rem) + " " + SnapText(k));
        }
        // ④ chosen 残骸 + bt1 health+2（带健康增量）：原语对残骸放行带 healthChange 的 addStats ⇒ 四属性全额施加 fired1。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 64); var rem = Place(ctx, 0, 0, Troop("B577_REM_B", 2, 5, 1)); if (rem != null) rem.IsRemnant = true;
            var tc = TcWith("B577_EDGE_REMB", Bt1(3, 0, 1, 2)); int fired = -1;
            bool ok = Exec(ctx, 0, tc, rem, out fired); var k = K();
            R.Ok(ok && fired == 1 && Stats(rem) == "atk=5 rng=1 arm=1 hp=7/7 alive=1 rem=1" && KernelIs(k, 1, 1, 1, 0, 1, Kind + "(runs=1 steps=1 hits=1 declined=0 drift=0)") && LegacyKernelProjectionIs(k, 1, 1, 1, 0) && OldChannelZero(),
                "EDGE.remnant.bt1WithHealthChange2.scbAllows.health+melee+armourApplied.fired1", "ok=" + ok + " fired=" + fired + " " + Stats(rem) + " " + SnapText(k));
        }
        // ⑤ chosen 残骸 + bt3：TbApplyTrait 对残骸整条不生效 ⇒ fired0/hits0/declined1；关键词/记录/TempBuff 均无。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 65); var rem = Place(ctx, 0, 0, Troop("B577_REM_T", 2, 5, 1)); if (rem != null) rem.IsRemnant = true;
            var tc = TcWith("B577_EDGE_REMT", Bt3(980, 0)); int ev0 = ctx.Events.Count; int fired = -1;
            bool ok = Exec(ctx, 0, tc, rem, out fired); var k = K();
            R.Ok(ok && fired == 0 && rem.KwValue("vanguard") == 0 && TempCount(rem) == 0 && KernelIs(k, 1, 1, 0, 1, 1, Kind + "(runs=1 steps=1 hits=0 declined=1 drift=0)") && CountLog(ctx, ev0, "是残骸") >= 1,
                "EDGE.bt3.onRemnant.tbApplyTraitDeclines.fired0.traitHits0.declined1", "ok=" + ok + " fired=" + fired + " kw=" + rem.KwValue("vanguard") + " " + SnapText(k));
        }
        // ⑥ chosen 已死 + bt3：原语拒收同口径（fired0/declined1）；不改死单位。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 66); var dead = Place(ctx, 0, 0, Troop("B577_DEAD_T", 3, 6, 2)); if (dead != null) dead.Health = 0;
            var tc = TcWith("B577_EDGE_DEADT", Bt3(70, 0)); int fired = -1;
            bool ok = Exec(ctx, 0, tc, dead, out fired); var k = K();
            R.Ok(ok && fired == 0 && dead.KwValue("stealth") == 0 && TempCount(dead) == 0 && Stats(dead) == "atk=3 rng=2 arm=0 hp=0/6 alive=0 rem=0" && KernelIs(k, 1, 1, 0, 1, 1, Kind + "(runs=1 steps=1 hits=0 declined=1 drift=0)"),
                "EDGE.bt3.onDeadCarrier.tbApplyTraitDeclines.fired0.declined1.statsUntouched", "ok=" + ok + " fired=" + fired + " kw=" + dead.KwValue("stealth") + " " + Stats(dead) + " " + SnapText(k));
        }
        // ⑦ 连续三次全零命中：declined 累计 3、hits 恒 0、每施放独立令牌 seq=3；零状态漂移、旧通道恒 0。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 67); var u = Place(ctx, 0, 0, Troop("B577_DECL", 2, 5, 1)); if (u != null) u.Health = 0;
            var tc = TcWith("B577_EDGE_DECL", Bt1(0, 0, 1, 0)); int ri0 = ctx.RandomNumbersIndex; int fired = 0;
            for (int i = 0; i < 3; i++) Exec(ctx, 0, tc, u, out fired);
            var k = K();
            R.Ok(KernelIs(k, 3, 3, 0, 3, 3, Kind + "(runs=3 steps=3 hits=0 declined=3 drift=0)") && LegacyKernelProjectionIs(k, 3, 3, 0, 3) && OldChannelZero() && ctx.RandomNumbersIndex == ri0 && Stats(u) == "atk=2 rng=1 arm=0 hp=0/5 alive=0 rem=0",
                "EDGE.threeDeclines.kernelRuns3.steps3.hits0.declined3.castSeq3.zeroRng.oldChannelZero", "firedLast=" + fired + " " + SnapText(k));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：非 ca40 / 非 bt1·bt3 / 封闭形外参数 → 统一帧 DECLINE、零执行不半跑；正控仍 Accepted
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void Neg(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string d = Dec(tc);
        bool ok = d != null && d.StartsWith("DECLINE|", StringComparison.Ordinal) && (needle == null || d.IndexOf(needle, StringComparison.Ordinal) >= 0);
        R.Ok(ok, "NEG." + label, "decode=" + d);
    }
    static CardAbilitiesTruth.CardDto With(Action<CardAbilitiesTruth.CardDto> mutate, CardAbilitiesTruth.CardDto tc) { mutate(tc); return tc; }
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        // ── 非 ca40：不归 CardEffect，不半执行 ──
        {
            var a = TcWith("B577_N_CA30", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].chosenAbility = 30; Neg(R, "nonCa40.ca30AddStats", a, null);
            var b = TcWith("B577_N_CA20", new CardAbilitiesTruth.BuffDto { buffType = 0 }); b.abilities[0].logic[0].chosenAbility = 20; b.abilities[0].logic[0].heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 }; Neg(R, "nonCa40.ca20Heal", b, null);
            var c = TcWith("B577_N_CA50", Bt1(2, 0, 0, 0)); c.abilities[0].logic[0].chosenAbility = 50; Neg(R, "nonCa40.ca50BuffHand", c, null);
            var d = TcWith("B577_N_CA10", Bt1(2, 0, 0, 0)); d.abilities[0].logic[0].chosenAbility = 10; Neg(R, "nonCa40.ca10Damage", d, null);
            var e = TcWith("B577_N_CA30TRAIT", Bt3(980, 0)); e.abilities[0].logic[0].chosenAbility = 30; Neg(R, "nonCa40.ca30AddTrait", e, null);
        }
        // ── 非 bt1/3：同入口未支持参数 ──
        Neg(R, "bt2.changeCost", TcWith("B577_N_BT2", new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }), "chosenAbility=40");
        Neg(R, "bt4.removeTrait", TcWith("B577_N_BT4", new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 70 }), "chosenAbility=40");
        Neg(R, "bt8.mark", TcWith("B577_N_BT8", new CardAbilitiesTruth.BuffDto { buffType = 8 }), "chosenAbility=40");
        Neg(R, "bt12.enchantment", TcWith("B577_N_BT12", new CardAbilitiesTruth.BuffDto { buffType = 12, enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 123 } }), "chosenAbility=40");
        Neg(R, "bt15.enchant", TcWith("B577_N_BT15", new CardAbilitiesTruth.BuffDto { buffType = 15 }), "chosenAbility=40");
        // ── bt1 活性载荷外 ──
        Neg(R, "bt1.buffAbsent", Tc("B577_N_NOBUFF", Row(null)), "chosenAbility=40");
        Neg(R, "bt1.buffType1AllZeroPayload", TcWith("B577_N_NEUTRAL", new CardAbilitiesTruth.BuffDto { buffType = BT1 }), "全零增量");
        Neg(R, "bt1.negativeMelee", TcWith("B577_N_BNEG", Bt1(-1, 0, 0, 0)), "负增量");
        Neg(R, "bt1.negativeHealth", TcWith("B577_N_BHNEG", Bt1(0, 0, 0, -2)), "负增量");
        Neg(R, "bt1.zeroIncrements", TcWith("B577_N_BZERO", Bt1(0, 0, 0, 0)), "全零增量");
        Neg(R, "bt1.dynamicValueOptions", With(t => t.abilities[0].logic[0].buff.healthValueOptions = 1, TcWith("B577_N_BVO", Bt1(2, 0, 0, 0))), "动态取值选项");
        Neg(R, "bt1.costChange", With(t => t.abilities[0].logic[0].buff.costChange = -1, TcWith("B577_N_BCOST", Bt1(2, 0, 0, 0))), "cost/random");
        Neg(R, "bt1.randomValueChange", With(t => t.abilities[0].logic[0].buff.randomValueChange = 1, TcWith("B577_N_BRAND", Bt1(2, 0, 0, 0))), "cost/random");
        Neg(R, "bt1.carriesTrait", With(t => t.abilities[0].logic[0].buff.trait = 70, TcWith("B577_N_BTRAIT", Bt1(2, 0, 0, 0))), "夹带 trait");
        Neg(R, "bt1.permanentBuffFlag", With(t => t.abilities[0].logic[0].buff.permanentBuff = 1, TcWith("B577_N_BPERM", Bt1(2, 0, 0, 0))), "夹带旗标");
        Neg(R, "bt1.extrinsic", With(t => t.abilities[0].logic[0].buff.extrinsic = 1, TcWith("B577_N_BEXT", Bt1(2, 0, 0, 0))), "夹带旗标");
        Neg(R, "bt1.newRace", With(t => t.abilities[0].logic[0].buff.newRace = 1, TcWith("B577_N_BNEWRACE", Bt1(2, 0, 0, 0))), "夹带旗标");
        Neg(R, "bt1.triggerEnchantAnim", With(t => t.abilities[0].logic[0].buff.triggerEnchantAnim = 1, TcWith("B577_N_BANIM", Bt1(2, 0, 0, 0))), "夹带旗标");
        Neg(R, "bt1.doNotStack2.outOfDomain", With(t => t.abilities[0].logic[0].buff.doNotStack = 2, TcWith("B577_N_BDNS2", Bt1(2, 0, 0, 0))), "doNotStack");
        Neg(R, "bt1.doNotStackButBadPayload", With(t => t.abilities[0].logic[0].buff.doNotStack = 1, TcWith("B577_N_BDNSZERO", Bt1(0, 0, 0, 0))), "全零增量");
        Neg(R, "bt1.effectTextNonEmpty", With(t => t.abilities[0].logic[0].buff.effectText = "some rules text", TcWith("B577_N_BTEXT", Bt1(2, 0, 0, 0))), "effectText");
        Neg(R, "bt1.enchantmentRef", With(t => t.abilities[0].logic[0].buff.enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 9 }, TcWith("B577_N_BENCH", Bt1(2, 0, 0, 0))), "夹带旗标");
        // ── 时限：只收 永久/EOT/PTS ──
        Neg(R, "expiry.eot2", With(t => t.abilities[0].logic[0].buff.untilEndOfTurn = 2, TcWith("B577_N_EOT2", Bt1(2, 0, 0, 0))), "untilEndOfTurn=2");
        Neg(R, "expiry.eotAndPtsBoth", With(t => { t.abilities[0].logic[0].buff.untilEndOfTurn = 1; t.abilities[0].logic[0].buff.untilPlayerTurnStart = 1; }, TcWith("B577_N_BOTH", Bt1(2, 0, 0, 0))), "同时置位");
        Neg(R, "expiry.pts2", With(t => t.abilities[0].logic[0].buff.untilPlayerTurnStart = 3, TcWith("B577_N_PTS3", Bt1(2, 0, 0, 0))), "untilPlayerTurnStart=3");
        Neg(R, "expiry.untilEnemyTurnStartUnproven", With(t => t.abilities[0].logic[0].buff.untilEnemyTurnStart = 1, TcWith("B577_N_ENEMY", Bt1(2, 0, 0, 0))), "untilEnemyTurnStart");
        Neg(R, "expiry.untilFollowingPlayerTurnStartUnproven", With(t => t.abilities[0].logic[0].buff.untilFollowingPlayerTurnStart = 1, TcWith("B577_N_FOLLOW", Bt1(2, 0, 0, 0))), "untilFollowingPlayerTurnStart");
        Neg(R, "expiry.untilNextAttackUnproven", With(t => t.abilities[0].logic[0].buff.untilNextAttack = 1, TcWith("B577_N_NEXTATK", Bt1(2, 0, 0, 0))), "untilNextAttack");
        // ── 行修饰/倍率：封闭形只收全中性 fold=1 ──
        Neg(R, "mod.playersAffected10", With(t => t.abilities[0].logic[0].playersAffected = 10, TcWith("B577_N_PA", Bt1(2, 0, 0, 0))), "playersAffected=10");
        Neg(R, "mod.furtherMultiplier1.scaleNotInClosedShape", With(t => t.abilities[0].logic[0].furtherMultiplier = 1, TcWith("B577_N_FM", Bt1(2, 0, 0, 0))), "furtherMultiplier=1");
        Neg(R, "mod.chanceOfHappening50", With(t => t.abilities[0].logic[0].chanceOfHappening = 50, TcWith("B577_N_CHANCE", Bt1(2, 0, 0, 0))), "chanceOfHappening=50");
        Neg(R, "mod.checkIfCasterInPlay1", With(t => t.abilities[0].logic[0].checkIfCasterInPlay = 1, TcWith("B577_N_CASTER", Bt1(2, 0, 0, 0))), "checkIfCasterInPlay=1");
        Neg(R, "mod.multiplierNonNeutral", With(t => t.abilities[0].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }, TcWith("B577_N_MULT", Bt1(2, 0, 0, 0))), "multiplier 非严格缺席");
        Neg(R, "mod.furtherMultiplierOnBt3AlsoRejected", With(t => t.abilities[0].logic[0].furtherMultiplier = 2, TcWith("B577_N_FM3", Bt3(980, 0))), "furtherMultiplier=2");
        // ── bt3 封闭形外 ──
        Neg(R, "bt3.trait0", TcWith("B577_N_T0", Bt3(0, 0)), "trait=0");
        Neg(R, "bt3.unmappedTrait9999", TcWith("B577_N_TUNK", Bt3(9999, 0)), "未映射");
        Neg(R, "bt3.existenceTrait70WithValue1", TcWith("B577_N_TV1", Bt3(70, 1)), "纯存在词");
        Neg(R, "bt3.valuedShurikenZeroValue", TcWith("B577_N_SH0", Bt3(1120, 0)), "数值词");
        Neg(R, "bt3.negativeDormantArmour", With(t => t.abilities[0].logic[0].buff.armourChange = -1, TcWith("B577_N_TNEG", Bt3(70, 0))), "负增量");
        Neg(R, "bt3.negativeDormantHealth", With(t => t.abilities[0].logic[0].buff.healthChange = -2, TcWith("B577_N_THNEG", Bt3(70, 0))), "负增量");
        Neg(R, "bt3.doNotStackNotOpened", With(t => t.abilities[0].logic[0].buff.doNotStack = 1, TcWith("B577_N_TDNS", Bt3(70, 0))), "夹带旗标");
        Neg(R, "bt3.dynamicValueOptions", With(t => t.abilities[0].logic[0].buff.healthValueOptions = 1, TcWith("B577_N_TVO", Bt3(980, 0))), "动态属性选项");
        Neg(R, "bt3.costChange", With(t => t.abilities[0].logic[0].buff.costChange = -1, TcWith("B577_N_TCOST", Bt3(980, 0))), "cost/random");
        Neg(R, "bt3.randomValueChange", With(t => t.abilities[0].logic[0].buff.randomValueChange = 1, TcWith("B577_N_TRAND", Bt3(980, 0))), "cost/random");
        Neg(R, "bt3.effectTextStrict", With(t => t.abilities[0].logic[0].buff.effectText = "x", TcWith("B577_N_TTEXT", Bt3(980, 0))), "effectText");
        Neg(R, "bt3.expiryBoth", With(t => { t.abilities[0].logic[0].buff.untilEndOfTurn = 1; t.abilities[0].logic[0].buff.untilPlayerTurnStart = 1; }, TcWith("B577_N_TEOTBOTH", Bt3(980, 0))), "同时置位");
        Neg(R, "bt3.permanentBuffFlag", With(t => t.abilities[0].logic[0].buff.permanentBuff = 1, TcWith("B577_N_TPERM", Bt3(980, 0))), "夹带旗标");
        Neg(R, "bt3.extrinsic", With(t => t.abilities[0].logic[0].buff.extrinsic = 1, TcWith("B577_N_TEXT", Bt3(980, 0))), "夹带旗标");
        // ── 目标形状：ca40 只收 ta20_ca40_self ──
        Neg(R, "target.ca40Ta30NotSelfShape", With(t => t.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, TcWith("B577_N_TA30", Bt1(2, 0, 0, 0))), null);

        // 正控：bt1 doNotStack=1 / bt3 数值词 tv=2 仍 Accepted（不因 NEG 扩大误伤）。
        string c1 = Dec(TcWith("B577_N_OK_DNS", new CardAbilitiesTruth.BuffDto { buffType = BT1, armourChange = 1, doNotStack = 1 }));
        string c2 = Dec(TcWith("B577_N_OK_VALUED", Bt3(1120, 2)));
        R.Ok(c1 == "OK|trigger0_tactic|generic|CardEffect|targets:ta20_ca40_self|adapters:LineCTa20Ca40SelfAdapter" && c2 == "OK|trigger0_tactic|generic|CardEffect|targets:ta20_ca40_self|adapters:LineCTa20Ca40SelfAdapter", "NEG.controls.bt1DoNotStack1AndBt3ValuedTv2StillAccepted", "c1=" + c1 + " | c2=" + c2);
        R.Ok(KernelZero(K()) && OldChannelZero(), "NEG.pureDecodeAllRejectsZeroCountersZeroOldChannel", SnapText(K()));

        // 半执行防线：两行卡首行合法 bt1 次行不支持 bt2 → 整卡 DECLINE，执行零计数零状态（首行绝不先施加）。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 71); var u = Place(ctx, 0, 0, Troop("B577_HALF", 2, 5, 1)); var ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            var mixed = Tc("B577_N_HALF", Row(Bt1(2, 0, 0, 0)), Row(new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }));
            string dec = Dec(mixed); int fired = -1; bool ok = Exec(ctx, 0, mixed, u, out fired); RuleCore.PumpActionQueues(ctx);
            bool good = dec.StartsWith("DECLINE|", StringComparison.Ordinal) && dec.IndexOf("logic[1]", StringComparison.Ordinal) >= 0 && dec.IndexOf("chosenAbility=40", StringComparison.Ordinal) >= 0 && !ok && fired == 0
                && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && TempCount(u) == 0 && KernelZero(K()) && OldChannelZero() && ctx.RandomNumbersIndex == ri0 && ctx.Events.Count == ev0;
            R.Ok(good, "NEG.halfExecutionGuard.mixedRow0ValidBt1.row1UnsupportedBt2.wholeCardDeclined.zeroStateZeroCountersZeroLogs", "dec=" + dec + " ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + SnapText(K()));
        }
        // 单行不支持 bt2 执行尝试：同 DECLINE / 零计数零状态零日志。
        {
            ResetAll(); var ctx = Ctx(pool, SeedBase + 72); var u = Place(ctx, 0, 0, Troop("B577_BT2RUN", 2, 5, 1)); var ev0 = ctx.Events.Count;
            var tc = TcWith("B577_N_BT2RUN", new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }); int fired = -1; bool ok = Exec(ctx, 0, tc, u, out fired);
            R.Ok(!ok && fired == 0 && Stats(u) == "atk=2 rng=1 arm=0 hp=5/5 alive=1 rem=0" && KernelZero(K()) && OldChannelZero() && ctx.Events.Count == ev0, "NEG.bt2.costChangeNeverClaimed.noHalfRun.zeroCountersZeroLogs", "ok=" + ok + " fired=" + fired + " " + Stats(u) + " " + SnapText(K()));
        }
        ResetAll();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            SectionRegistration(R);
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
            if (pool != null && pool.Count > 0)
            {
                R.Section("POOL", delegate { SectionPool(R, pool); });
                R.Section("LIVE", delegate { SectionLive(R, pool); });
                R.Section("SYN_POS", delegate { SectionSynthPositive(R, pool); });
                R.Section("SYN_EDGE", delegate { SectionSynthEdge(R, pool); });
                R.Section("NEG", delegate { SectionNeg(R, pool); });
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
