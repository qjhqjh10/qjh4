// B508_AtomSingleAddTrait_Assert.cs — 会话499 · 原子引擎 v13：普通正文「单步 AddTrait（TbApplyTrait）」参数化 lane `body_single_addtrait`
//   战术正文 trigger0（Flickerjump / Path of the Warrior / SAU47 / GOF64）+ 部队 Rally trigger0 关键词 "rally"（TAU12 / TL27）· ca30 buffOthers · buffType3 addTrait · 1..3 行。
//   闭合 6 卡 / 9 行：可见 4 卡 5 行（SAU47 Curse of the Phaeron 1 行；GOF64 Pyromaniaks 1 行；TAU12 Darkstrider Rally 1 行；TL27 Exocrine Rally 2 行）；
//   隐藏 2 卡 4 行（67adbc7f… Flickerjump 3 行；1bfe0893… Path of the Warrior 1 行）。
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 POS = 真手牌 RuleCore.PlayCard 自然打出（战术正文 trigger0；部队从手牌部署触发真实 Rally）。
//   一套参数化执行体覆盖全表；_atomSingleAddTraitFacts 只是机读 canon 事实表（整卡全部 ability/logic canon 原样登记 + 运行期 Conditions 签名），不是执行分支。
//   落状态唯一原语 = 既有 TbApplyTrait（永久 ApplyTraitEffect timingBits0；EOT timingBits1+IsKeyword TempBuff 回合末撤；PTS timingBits2+UntilMyNextTurn 施放者下回合开始撤）；0 RNG；不改 truth/台账/旧 lane。
//   · DATA：全池新 lane 认领集恰 6 卡 9 行（按 ordinal 卡号）；逐卡快照 Lane/Atom/Keyword/Trigger/逐行 Kind/形状/trait 号/原 traitValue/到期/休眠属性全 0；
//           旧通用面仍 18 卡 25 行；v6/v7/v8/v9/v10 旧集合不变；旧谓词对新 lane 六卡全 false；旧 TriggerBindingCount 仍 4；runtime unitConditions 隐藏卡陷阱逐卡钉住。
//   · POS ：Flickerjump 真手牌点定有静态 stealth 的 TAU12：shuriken1+flying EOT、flank 永久（有 stealth 才给），0 费 0 RNG，回合末只撤 EOT 两层，flank 跨整回合保留；
//           Path of the Warrior：己方督军+全部存活非残骸部队 shuriken+1（ASH62 静态 shuriken2→3 叠加），残骸/敌方不动，EndTurn 全部回基线（ASH62 回 2）；
//           SAU47：敌方全部存活非残骸部队 vulnerable+2 永久（督军/残骸/友方不动；lg1 ca3 休眠 buff melee+2 不施放）；GOF64：己方督军+全部部队 blast+3 EOT（TL27 静态 blast5→8；TAU8 2→5），回合末全回；
//           TAU12 自然部署：仅与载体相邻的己方 Drone 部队永久得 stealth（非相邻 Drone/相邻非 Drone/督军/敌方不动），跨整回合保留、无 TempBuff、0 RNG；
//           TL27 自然部署点定敌方部队：chosen vulnerable+2 永久，与 chosen 相邻的敌方存活非残骸部队 vulnerable+2 永久，远处敌人/督军/残骸/友方不动。
//   · EDGE：Flickerjump 无 stealth 目标只给两层限时（TAU8 静态 flying1→2 后回合末回 1，静态层保留）；同回合连打两张叠层与到期（flank2 永久留）；null chosen/残骸目标合法空表；Synapse 让路零计数零状态；
//           Path 仅督军仍命中；GOF64 同回合连打两张 blast 累加且 EOT 全撤保留静态；SAU47 无敌方部队合法 0 目标 declined；TAU12 相邻两 Drone 各得一层、相邻非 Drone+远处 Drone 场景只中相邻 Drone、空盘只邻督军 0 目标、已带静态 stealth 的 Drone 层数 1→2；
//           TL27 双邻部队各得一层且远处/静态值不动、chosen 空/只剩无邻兵、重复部署永久累加（同 trait timing0 合并 TraitValue=4）、chosen=敌方督军时 ta30 仍照 truth 直返。
//   · NEG ：错入口（战术走关键词、部队走战术入口/错关键词/孤儿载体）、旧 lane 卡与邻形不认领；运行期投影逐字段漂移 ⇒ Drift+1 整卡回落零计数零状态零日志零 RNG；
//           truth 漂移（OwnerDriftMatrix 全 abilities 叶子 + 手写整卡/数组/休眠 payload 用例）⇒ 静默 false 零计数零 Drift；每例 finally 还原并复核重新认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不代表真 UI 可玩/批验收/核销。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B508_AtomSingleAddTrait_Assert
{
    const string Tag = "B508ATOMSAT";
    const int SeedBase = 508000;
    const string Lane = "body_single_addtrait";
    const string TraitAtom = "AddTrait";
    const string TraitTriple = "AddTrait+AddTrait+AddTrait";
    const string TraitDouble = "AddTrait+AddTrait";

    // 期望表（ordinal 排序：1bfe… Path < 67adbc… Flickerjump < GOF64 < SAU47 < TAU12 < TL27）
    const int KPath = 0, KFlicker = 1, KGoF = 2, KSau = 3, KTau = 4, KTl = 5;
    static readonly string[] ExpectedIds =
    {
        "1bfe0893592c9dd40bed8d68d5d2b516", "67adbc7f7bce2bd4c8f6937fab3134e5", "GOF64", "SAU47", "TAU12", "TL27",
    };
    static readonly string[] ExpectedNames = { "Path of the Warrior", "Flickerjump", "Pyromaniaks", "Curse of the Phaeron", "Darkstrider", "Exocrine" };
    static readonly int[] ExpectedRows = { 1, 3, 1, 1, 1, 2 };
    static readonly int[] ExpectedCardType = { 20, 20, 20, 20, 0, 0 };
    static readonly int[] ExpectedTargeted = { 0, 1, 0, 0, 0, 1 };
    static readonly int[] ExpectedCost = { 2, 0, 3, 4, 3, 8 };
    static readonly string[] ExpectedAtom = { TraitAtom, TraitTriple, TraitAtom, TraitAtom, TraitAtom, TraitDouble };
    static readonly string[] ExpectedKeyword = { null, null, null, null, "rally", "rally" };
    static readonly int[] ExpectedRuntimeBuffRows = { 1, 3, 1, 2, 1, 2 };
    static readonly int[] ExpectedRuntimeConditionRows = { 1, 1, 0, 0, 0, 0 };
    static readonly string[] ExpectedAbilityCanon =
    {
        "null", "null", "null", "null", "trigger=46|null", "null",
    };
    static readonly string[] ExpectedLogicCanonByCard =
    {
        // Path of the Warrior
        "buff=buffType=3;trait=1120;traitValue=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=4;minDamage=2;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
        // Flickerjump ×3
        "buff=buffType=3;trait=1120;traitValue=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=30`" +
        "buff=buffType=3;trait=390;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=30`" +
        "buff=buffType=3;trait=460;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=90;traitsFilter=70",
        // GOF64
        "buff=buffType=3;trait=350;traitValue=3;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
        // SAU47 lg0 + lg1(ca3 sibling)
        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10`" +
        "buff=buffType=3;meleeAttackChange=2;trait=480;chosenAbility=3;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10",
        // TAU12 ab0 talent + ab1 rally
        "chosenAbility=100;summon=unitsToSummon=[\"f279c5cf1c3e16e4db6b9df4d941ad11\"]||" +
        "buff=buffType=3;trait=70;chosenAbility=30;summon=unitsToSummon=[\"f279c5cf1c3e16e4db6b9df4d941ad11\"];targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=30;targetsAffected=100",
        // TL27 ×2
        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=targetsAffected=30`" +
        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=110",
    };
    static readonly string[][] ExpectedShapes =
    {
        new[] { "ta10_friendly_hero_minions" },
        new[] { "ta30_chosen", "ta30_chosen", "ta90_friendly_minions_trait70" },
        new[] { "ta10_friendly_hero_minions" },
        new[] { "ta10_enemy_minions" },
        new[] { "ta100_adjacent_self_friendly_minions_kw30" },
        new[] { "ta30_chosen", "ta110_adjacent_target_enemy_minions" },
    };
    static readonly int[][] ExpectedTraitNumber =
    {
        new[] { 1120 }, new[] { 1120, 390, 460 }, new[] { 350 }, new[] { 480 }, new[] { 70 }, new[] { 480, 480 },
    };
    static readonly int[][] ExpectedTraitValue =
    {
        new[] { 1 }, new[] { 1, 0, 0 }, new[] { 3 }, new[] { 2 }, new[] { 0 }, new[] { 2, 2 },
    };
    static readonly int[][] ExpectedExpiry =
    {
        new[] { 1 }, new[] { 1, 1, 0 }, new[] { 1 }, new[] { 0 }, new[] { 0 }, new[] { 0, 0 },
    };
    static readonly string[][] ExpectedTraitKey =
    {
        new[] { "shuriken" }, new[] { "shuriken", "flying", "flank" }, new[] { "blast" }, new[] { "vulnerable" }, new[] { "stealth" }, new[] { "vulnerable", "vulnerable" },
    };
    static readonly string[][] ExpectedTriggerSig =
    {
        new[] { "0:0:0:0:30:0" },
        new[] { "0:0:0:0:30:0", "0:1:0:0:30:0", "0:2:0:0:30:0" },
        new[] { "0:0:0:0:30:0" },
        new[] { "0:0:0:0:30:0", "0:1:0:0:3:0" },
        new[] { "0:0:46:0:100:0", "1:0:0:0:30:0" },
        new[] { "0:0:0:0:30:0", "0:1:0:0:30:0" },
    };
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static int InternalLayers(int traitNumber, int traitValue)
    {
        // 带值词（shuriken/blast/vulnerable）写 traitValue；纯存在词（stealth/flying/flank，tv=0）写 1 层。
        return traitValue > 0 ? traitValue : 1;
    }

    // ── 计数（B492ATOM 原 kit）──
    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }
    static bool ZeroCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0; }
    static bool NoRunCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift }; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Signed(a.Exec - b.Exec) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " buffed" + Signed(a.Buffed - b.Buffed)
             + " steps" + Signed(a.Steps - b.Steps) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift);
    }
    static bool DeltaOk(Kit b, Kit a, int expectedExec, int expectedSteps, int expectedBuffed, int expectedDeclined)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Buffed - b.Buffed == expectedBuffed && a.Declined - b.Declined == expectedDeclined
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Drift - b.Drift == 0;
    }

    // ==================================================================================================
    //  夹具（全部自造卡 id 带 B508_ 前缀；棋盘每侧连续——左 3,2,1,0 右 5,6,7,8，从贴督军格起）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B508_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int keywordId, string sub)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, 2, 5, 1, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B508_HERO0") }, new List<CardDef> { Hero("B508_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static int SlotL(int idx) { return BoardSlots.SlotOf(BoardSlots.Left, idx); }
    static int SlotR(int idx) { return BoardSlots.SlotOf(BoardSlots.Right, idx); }
    /// <summary>棋盘放置（保持每侧自贴督军起连续；idx 0=贴督军）。card 取真卡池或自造卡。</summary>
    static UnitState Place(BattleContext ctx, int p, int side, int idx, CardDef card)
    {
        if (ctx == null || card == null) return null;
        int slot = BoardSlots.SlotOf(side, idx);
        if (!BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int PlayHand(BattleContext ctx, CardDef card, UnitState chosen, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static int PlayHandAt(BattleContext ctx, int requestedSlot, CardDef card, UnitState chosen, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, requestedSlot, out placed, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
    {
        return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired);
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
    {
        return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired);
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void AdvanceFullRound(BattleContext ctx)
    {
        EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append("] te[");
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r == null) continue; sb.Append(r.Trait).Append('/').Append(r.TraitValue).Append("/tb").Append(r.TimingBits).Append("/bt").Append(r.BuffType).Append(r.StructuredW2 ? "/W" : "/w").Append(r.Extrinsic ? "/X" : "").Append(';'); }
        sb.Append("] tmp[");
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            sb.Append(b.IsKeyword ? "KW:" : "S:").Append(b.Name).Append('=').Append(b.Value).Append("/o").Append(b.Owner).Append("/to").Append(b.TargetOwner).Append("/my").Append(b.UntilMyNextTurn ? 1 : 0).Append("/op").Append(b.UntilOpponentNextTurn ? 1 : 0).Append("/rec").Append(b.TraitRec != null ? "Y" : "N").Append("/src").Append(b.Src ?? "null").Append(';');
        }
        sb.Append(']');
        return sb.ToString();
    }
    static string Temps(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            sb.Append('{').Append(b.IsKeyword ? "KW:" : "S:").Append(b.Name).Append('=').Append(b.Value).Append(" o").Append(b.Owner).Append(" to").Append(b.TargetOwner).Append(" my").Append(b.UntilMyNextTurn ? 1 : 0).Append(" op").Append(b.UntilOpponentNextTurn ? 1 : 0)
              .Append(" perm").Append(b.Permanent ? 1 : 0).Append(" extr").Append(b.Extrinsic ? 1 : 0).Append(" rec=").Append(b.TraitRec != null ? "Y" : "N").Append(" src=").Append(b.Src ?? "null").Append(" card=").Append(b.SourceCard ?? "null").Append("};");
        }
        return "tempBuffs[" + TempCount(u) + "]=" + sb;
    }
    /// <summary>某目标身上该 trait + timingBits 的 TbApplyTrait 记录条数（buffType3 / 非 extrinsic / StructuredW2）。</summary>
    static int RecCount(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2) n++; }
        return n;
    }
    static UnitState.TraitEffectRecord LastRec(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2) return r; }
        return null;
    }
    static bool RecOk(UnitState u, string key, int timingBits, int value)
    {
        var r = LastRec(u, key, timingBits);
        return r != null && r.TraitValue == value && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }
    /// <summary>TbApplyTrait 限时关键词 TempBuff 逐格：IsKeyword / Name / Value / Owner=TargetOwner=施放者 / UntilMyNextTurn / 非 Opp / 非 Permanent / 非 Extrinsic / TraitRec 非空 / Src="B476|"+cardId。</summary>
    static int CountKwTemps(UnitState u, string name, int value, int owner, bool untilMy, string cardId)
    {
        if (u == null || u.TempBuffs == null) return 0;
        string wantSrc = "B476|" + cardId;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMy && !b.UntilOpponentNextTurn
                && !b.Permanent && !b.Extrinsic && b.TraitRec != null && string.Equals(b.Src, wantSrc, StringComparison.Ordinal) && !string.IsNullOrEmpty(b.SourceCard)) n++;
        }
        return n;
    }
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static int CountSub(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, p = 0;
        while ((p = s.IndexOf(needle, p, StringComparison.Ordinal)) >= 0) { n++; p += needle.Length; }
        return n;
    }
    static string EvAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }

    // ==================================================================================================
    //  DATA：全池认领集 / 逐卡快照 / 旧面冻结 / 事实表与运行期投影
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var mine = new List<string>(); int mineRows = 0;
        var gen = new List<string>(); int genRows = 0;
        var v6 = new List<string>(); var v7 = new List<string>(); var v8 = new List<string>(); var v9 = new List<string>(); var v10 = new List<string>(); var v12 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var sm = RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c);
            bool owns = RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c);
            if (!Empty(sm) || owns)
            {
                mine.Add(c.Id);
                if (sm != null && sm.Length == 1 && sm[0] != null && sm[0].Lane == Lane) mineRows += sm[0].StepKinds != null ? sm[0].StepKinds.Length : 0;
            }
            var sg = RuleCore.StructuredAtomSnapshotForTest(c);
            if (sg != null && sg.Length == 1 && sg[0] != null) { gen.Add(c.Id); genRows += sg[0].StepKinds != null ? sg[0].StepKinds.Length : 0; }
            if (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c)) v6.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)) v7.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c)) v8.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)) v9.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c)) v10.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)) v12.Add(c.Id);
        }
        mine.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal); v8.Sort(StringComparer.Ordinal); v9.Sort(StringComparer.Ordinal); v10.Sort(StringComparer.Ordinal); v12.Sort(StringComparer.Ordinal);
        string gotMine = string.Join(",", mine.ToArray()); string wantMine = string.Join(",", ExpectedIds);
        R.Ok(mine.Count == 6 && gotMine == wantMine, "data.v13Scan.exact6Cards", "got=" + gotMine + " want=" + wantMine);
        R.Ok(mine.Count == 6 && mineRows == 9, "data.v13Scan.sixCardsNineRows", "cards=" + mine.Count + " rows=" + mineRows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        R.Ok(string.Join(",", v6.ToArray()) == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Snapshot.stillOldSixCards", string.Join(",", v6.ToArray()));
        R.Ok(string.Join(",", v7.ToArray()) == "DA50,GOF101,SAU44,TAU43,TAU74,e01e8e933ad574b44bce5473ae486667", "data.v7Snapshot.stillOldSixCards", string.Join(",", v7.ToArray()));
        R.Ok(string.Join(",", v8.ToArray()) == "GSC69,SOR27", "data.v8Snapshot.stillOld2Cards", string.Join(",", v8.ToArray()));
        R.Ok(string.Join(",", v9.ToArray()) == "DA47,SOR43,SW54,TAU55", "data.v9Snapshot.stillOld4Cards", string.Join(",", v9.ToArray()));
        R.Ok(v10.Count == 11 && string.Join(",", v10.ToArray()) == "4eec3b13d157dae48b14ed412169e692,507f79fa60945d04e93fe806aca912b7,6ba4b132d24528844a86304f8ce67833,7693f2b21b2f85644b739da990bc2216,9215799995ff7a941b14737e27021032,98d3c65702746b04baf7f5ead1a9e507,GOF33,GOF45,aa45079b714e3ff498549e533c5954a1,b3735ef3d1408d544b0947e31f898e20,d19e8b68aaa9a884781d06697ad237a6", "data.v10Snapshot.stillOld11Cards", string.Join(",", v10.ToArray()));
        R.Ok(string.Join(",", v12.ToArray()) == "AM14,AM37,GSC32", "data.v12Snapshot.stillOld3Cards", string.Join(",", v12.ToArray()));
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670,   // 会话499 v14：主对话授权 4→6（末尾追加 Stimulation710/Cruelty720）；rally 仍不绑定、前四映射不变
            "data.oldBindingTable.extendedByV14.count6.rallyStillNotBound", "count=" + RuleCore.StructuredAtomTriggerBindingCountForTest + " rally=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("rally"));
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            var c = Get(pool, id);
            R.Ok(c != null && c.Name == ExpectedNames[k], "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Name == ExpectedNames[k] && s.Lane == Lane && s.Atom == ExpectedAtom[k] && s.Keyword == ExpectedKeyword[k] && s.TriggerNumber == 0 && s.Amount == 0;
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount);
            bool kinds = s != null && s.StepKinds != null && s.StepKinds.Length == n && s.StepAmounts != null && s.StepAmounts.Length == n;
            for (int i = 0; kinds && i < n; i++) kinds &= s.StepKinds[i] == TraitAtom && s.StepAmounts[i] == 0;
            R.Ok(kinds, "data." + id + ".snapshot.singleAddTraitStepsAmountsZero", s == null || s.StepKinds == null ? "null" : string.Join("+", s.StepKinds));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == n;
            for (int i = 0; shapes && i < n; i++) shapes &= s.StepTargetShapes[i] == ExpectedShapes[k][i];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapesByRow", s == null || s.StepTargetShapes == null ? "null" : string.Join(" | ", s.StepTargetShapes));
            bool trOk = s != null && s.StepTraits != null && s.StepTraitValues != null && s.StepExpiry != null && s.StepDormantMelee != null && s.StepDormantRanged != null
                && s.StepTraits.Length == n && s.StepTraitValues.Length == n && s.StepExpiry.Length == n && s.StepDormantMelee.Length == n && s.StepDormantRanged.Length == n
                && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null && s.StepMelee.Length == n;
            for (int i = 0; trOk && i < n; i++)
                trOk &= s.StepTraits[i] == ExpectedTraitNumber[k][i] && s.StepTraitValues[i] == ExpectedTraitValue[k][i] && s.StepExpiry[i] == ExpectedExpiry[k][i]
                     && s.StepDormantMelee[i] == 0 && s.StepDormantRanged[i] == 0 && s.StepMelee[i] == 0 && s.StepRanged[i] == 0 && s.StepArmour[i] == 0 && s.StepHealth[i] == 0;
            R.Ok(trOk, "data." + id + ".snapshot.traitNumberValueExpiry.dormantZero", s == null ? "null" : "traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry) + " dm=" + Arr(s.StepDormantMelee) + " dr=" + Arr(s.StepDormantRanged));
            R.Ok(RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c), "data." + id + ".ownsV13", "owns v13 lane");
            bool oldFalse = !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)
                && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)
                && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c)
                && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c);
            R.Ok(oldFalse, "data." + id + ".notAnyOldForTestPredicate", "all old lane predicates must be false for v13 card");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "penitence") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy"),
                "data." + id + ".oldKeywordPredicateAlwaysFalse", "old binding-keyword predicate must not claim v13");
            string kwForCard = RuleCore.StructuredAtomKeywordForCardForTest(c);
            R.Ok(kwForCard == ExpectedKeyword[k], "data." + id + ".genericKeywordForCard", "got=" + (kwForCard ?? "null") + " want=" + (ExpectedKeyword[k] ?? "null"));
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c); var s9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c); var s10 = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c); var s12 = RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(s6) && Empty(s7) && Empty(s8) && Empty(s9) && Empty(s10) && Empty(s12), "data." + id + ".onlyV13SnapshotSurface", "generic/v6/v7/v8/v9/v10/v12 surfaces must stay empty for v13");

            // truth canon（规则卡机读串原样对照；Gt 助手来自既有公开 ForTest 门）
            var tc = CardAbilitiesTruth.Find(id);
            bool tcOk = tc != null && tc.cardType == ExpectedCardType[k] && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && tc.targeted == ExpectedTargeted[k] && tc.abilities != null;
            var abCan = new List<string>();
            var abLogicCan = new List<string>();
            int truthRows = 0;
            if (tcOk) for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null) { tcOk = false; break; }
                abCan.Add(RuleCore.StructuredGatedTraitGateCanonForTest(ab) ?? "null");
                var oneAb = new StringBuilder();
                if (ab.logic != null) for (int li = 0; li < ab.logic.Length; li++) { if (li > 0) oneAb.Append('`'); oneAb.Append(RuleCore.StructuredGatedTraitLogicCanonForTest(ab.logic[li]) ?? "null"); truthRows++; }
                abLogicCan.Add(oneAb.ToString());
            }
            string logicCan = string.Join("||", abLogicCan.ToArray());
            bool canonOk = tcOk && string.Join("|", abCan.ToArray()) == ExpectedAbilityCanon[k] && logicCan == ExpectedLogicCanonByCard[k];
            R.Ok(canonOk, "data." + id + ".truthCanonMatchesFact", tcOk ? ("ab=[" + string.Join("|", abCan.ToArray()) + "] logic=[" + logicCan + "]") : "truth structure mismatch");
            R.Ok(tcOk && truthRows == n + (k == KSau ? 1 : 0) + (k == KTau ? 1 : 0), "data." + id + ".truthRowCount", "truthRows=" + truthRows + " owned=" + n);

            R.Ok(c.CardType == ExpectedCardType[k] && c.IsUnit == (ExpectedCardType[k] == 0) && c.Targeted == ExpectedTargeted[k] && c.Cost == ExpectedCost[k], "data." + id + ".runtime.cardKind.targeted.cost", "type=" + c.CardType + " isUnit=" + c.IsUnit + " targeted=" + c.Targeted + " cost=" + c.Cost);
            var allIdx = c.TriggerAbilityIndices;
            bool idxOk = allIdx != null && allIdx.Length == ExpectedTriggerSig[k].Length;
            for (int i = 0; idxOk && i < allIdx.Length; i++) { var ar = allIdx[i]; idxOk &= ar != null && (ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa) == ExpectedTriggerSig[k][i]; }
            R.Ok(idxOk, "data." + id + ".runtime.triggerAbilityIndicesWholeCard", allIdx == null ? "null" : "count=" + allIdx.Length);
            var buffs = CardDatabase.AbilityBuffsOf(c);
            R.Ok(buffs != null && buffs.Count == ExpectedRuntimeBuffRows[k], "data." + id + ".runtime.abilityBuffsRowCount", buffs == null ? "null" : "count=" + buffs.Count);
            R.Ok(c.ConditionsVersioned && c.Conditions != null && c.Conditions.Count == ExpectedRuntimeConditionRows[k], "data." + id + ".runtime.unitConditionsRowCount", c.Conditions == null ? "null" : "count=" + c.Conditions.Count);
            if (k == KFlicker && c.Conditions != null && c.Conditions.Count == 1)
            {
                var cd = c.Conditions[0];
                R.Ok(cd != null && cd.Ability == -3 && cd.Logic == 0 && cd.Role == "nontarget" && cd.Condition == 10 && cd.Name == "canAttack" && !cd.Exclude, "data." + id + ".runtime.hiddenCondition.nontarget.canAttack", cd == null ? "null" : cd.Ability + "/" + cd.Logic + "/" + cd.Role + "/" + cd.Condition + "/" + cd.Name);
            }
            if (k == KPath && c.Conditions != null && c.Conditions.Count == 1)
            {
                var cd = c.Conditions[0];
                R.Ok(cd != null && cd.Ability == -3 && cd.Logic == -1 && cd.Role == "cardtarget" && cd.Condition == 275 && cd.Name == "isWarlordOrVehicle" && !cd.Exclude, "data." + id + ".runtime.hiddenCondition.cardtarget.isWarlordOrVehicle", cd == null ? "null" : cd.Ability + "/" + cd.Logic + "/" + cd.Role + "/" + cd.Condition + "/" + cd.Name);
            }
            if (k == KTau)
            {
                R.Ok(c.TriggerAbilityIndices != null && c.TriggerAbilityIndices.Length == 2 && c.TriggerAbilityIndices[0].Ab == 0 && c.TriggerAbilityIndices[0].Trigger == 46 && c.TriggerAbilityIndices[0].Ca == 100
                    && c.TriggerAbilityRowsOf(0) != null && c.TriggerAbilityRowsOf(0).Length == 1 && c.TriggerAbilityRowsOf(0)[0].Ab == 1 && c.TriggerAbilityRowsOf(0)[0].Lg == 0 && c.TriggerAbilityRowsOf(0)[0].Ca == 30,
                    "data.TAU12.runtime.talentAbilityUntouched.rallyRowIsAb1", "talent row ab0/tr46/ca100 stays outside trigger0 rows");
                var r3 = c.AbilityTargetCriteriaAt(1, 0);
                R.Ok(r3 != null && r3.TargetsAffected == 100 && r3.FriendlyUnits == 1 && r3.IncludeMinions == 1 && r3.IncludeHero == 0 && r3.KeywordFilter == 30 && r3.ExcludeRace == 0 && r3.MaxTargets == 0, "data.TAU12.runtime.rallyCriteria.ta100.friendlyMinions.drone30", r3 == null ? "null" : "ta=" + r3.TargetsAffected + " kw=" + r3.KeywordFilter);
                var sm1 = c.AbilitySummonAt(1, 0);
                R.Ok(sm1 != null && sm1.UnitsToSummon != null && sm1.UnitsToSummon.Length == 1 && sm1.UnitsToSummon[0] == "f279c5cf1c3e16e4db6b9df4d941ad11" && sm1.IsForEnemy == 0 && sm1.SummonAllTargets == 0, "data.TAU12.runtime.dormantSummonPinned.notSummoned", sm1 == null ? "null" : string.Join(",", sm1.UnitsToSummon ?? new string[0]));
            }
            if (k == KSau)
            {
                var sb = CardDatabase.AbilityBuffsOf(c); CardDatabase.AbilityBuffSpec sib = null;
                if (sb != null) for (int q = 0; q < sb.Count; q++) if (sb[q] != null && sb[q].Ab == 0 && sb[q].Lg == 1) sib = sb[q];
                R.Ok(sib != null && sib.BuffType == 3 && sib.Trait == 480 && sib.TraitValue == 0 && sib.MeleeAttackChange == 2 && sib.UntilEndOfTurn == 0, "data.SAU47.runtime.ca3SiblingDormantBuffPinnedNotApplied", sib == null ? "null" : "type=" + sib.BuffType + " trait=" + sib.Trait + " tv=" + sib.TraitValue + " melee=" + sib.MeleeAttackChange);
                var rr = c.TriggerAbilityRowsOf(0);
                R.Ok(rr != null && rr.Length == 2 && rr[0].Ca == 30 && rr[1].Ca == 3 && rr[1].Lg == 1, "data.SAU47.runtime.twoTrigger0Rows.onlyLg0Owned", rr == null ? "null" : "len=" + rr.Length);
            }
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 旧 lane / 邻形 / 其它 rally 单位：均不归 v13（全池扫描已锁；这里点名邻形作诊断）
        string[] notOurs =
        {
            "AM45", "UM33", "SOR40", "AM50", "GOF72", "TAU73", "DA50", "TAU43", "e01e8e933ad574b44bce5473ae486667", "GOF101", "TAU74", "SAU44", "SOR27", "GSC69", "AM14", "AM37", "GSC32",
            "TL44", "GOF98", "AM74", "EC7", "BL73", "AM42", "ASH45", "AM25", "EC25", "GSC9", "AM29", "AM32", "EC5", "GSC11", "SOR21", "SOR32", "GSC28", "DA47", "SOR43", "SW54", "TAU55",
            "GOF33", "GOF45", "GOF79", "GOF97", "GSC45", "ASH73", "BL39", "BL40", "GOF4", "GOF74", "GOF85", "TL68", "UM80", "SOR54", "SOR56", "ASH64", "33eabec155f628440a426a4ba480ec24",
            "TAU4", "TAU6", "TAU8", "TAU10", "TAU25", "TAU33", "TAU37", "TAU71", "TAU72", "GOF62", "GOF81", "ASH16", "SW29", "SW12", "TAU9", "TAU35", "SOR33", "UM2", "EC6", "SAU9", "TL26", "BL71", "SW6", "BL66", "SW10", "UM16", "AM4", "GSC67", "AM19", "ASH70", "DA21", "GOF7", "GOF89", "SAU15", "ASH42", "ASH37", "AM41", "SW50", "TAU39", "TAU50", "TAU53", "TL63", "TL64", "GSC57", "UM60",
        };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s = c == null ? null : RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) && Empty(s), "data.notV13." + notOurs[i], c == null ? "missing" : "must not own v13");
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }


    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0));
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard
    // ==================================================================================================
    static void PosFlicker(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "67adbc7f7bce2bd4c8f6937fab3134e5";
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, id); var target = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); var bystander = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU4")); var enemy = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "SW5"));
        if (card == null || target == null || bystander == null || enemy == null) { R.Ok(false, "pos.Flickerjump.setup", "pool missing"); return; }
        R.Ok(target.KwValue("stealth") == 1 && target.KwValue("shuriken") == 0 && target.KwValue("flying") == 0 && target.KwValue("flank") == 0 && TempCount(target) == 0 && target.TraitEffects.Count == 0, "pos.Flickerjump.targetBaseline.realTAU12.staticStealthOnly", Rich(target));
        string bys = Rich(bystander), ens = Rich(enemy), h0s = Rich(h0), h1s = Rich(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
        int code = PlayHand(ctx, card, target, out placed);
        R.Ok(code == RuleCodes.OK && placed == -1 && p0.Energy == energy0 && p0.Hand.Count == 0 && p0.Discard.Count + p0.Deck.Count >= 0, "pos.Flickerjump.naturalPlayCard.tacticLandsNoSlot.cost0Paid", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count);
        R.Ok(target.KwValue("shuriken") == 1 && target.KwValue("flying") == 1 && target.KwValue("flank") == 1 && target.KwValue("stealth") == 1 && TempCount(target) == 2 && target.TraitEffects.Count == 3, "pos.Flickerjump.targetGetsShuriken1FlyingFlank.fromStealth", Rich(target));
        R.Ok(CountKwTemps(target, "shuriken", 1, 0, false, id) == 1 && CountKwTemps(target, "flying", 1, 0, false, id) == 1 && CountKwTemps(target, "flank", 1, 0, false, id) == 0 && Temps(target).Contains("KW:shuriken=1") && Temps(target).Contains("KW:flying=1"),
            "pos.Flickerjump.eotLayersHaveKeywordTempBuffs.flankNone", Temps(target));
        R.Ok(RecCount(target, "shuriken", 1) == 1 && RecOk(target, "shuriken", 1, 1) && RecCount(target, "flying", 1) == 1 && RecOk(target, "flying", 1, 1) && RecCount(target, "flank", 0) == 1 && RecOk(target, "flank", 0, 1) && RecCount(target, "flank", 1) == 0,
            "pos.Flickerjump.records.shuriken1Tb1.flying1Tb1.flank1Tb0Permanent", Rich(target));
        R.Ok(Rich(bystander) == bys && Rich(enemy) == ens && Rich(h0) == h0s && Rich(h1) == h1s, "pos.Flickerjump.bystanderFriendlyOther.enemy.warlordsUntouched", "bystander=" + Rich(bystander) + " enemy=" + Rich(enemy));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 3, 3, 0) && Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.Flickerjump.counters.exec1_steps3_buffed3.noRngDormantDamageNotRolled", Counters() + " delta[" + KitDelta(k0, Now()) + "] rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step1"), i2 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step2"), i3 = LogIdx(ctx, ev0, "原子引擎[" + TraitTriple + "]·" + id + "·tactic：按 truth logic 行序组合结算完成 3 步（buffHits=3）");
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && i3 > i2 && CountLog(ctx, ev0, "原子引擎[") == 4, "pos.Flickerjump.atomLogs.threeStepsThenSummary", Tail(ctx, ev0, 8));
        string L0 = EvAt(ctx, i0), L1 = EvAt(ctx, i1), L2 = EvAt(ctx, i2);
        R.Ok(L0.Contains("untilEndOfTurn(本回合结束撤) addTrait(3) shuriken(1120) traitValue=1") && L0.Contains("生效 1/1 个目标") && L1.Contains("untilEndOfTurn(本回合结束撤) addTrait(3) flying(390)") && L2.Contains("permanent(永久无到期) addTrait(3) flank(460)") && L2.Contains("生效 1/1 个目标") && CountLog(ctx, ev0, "✗未生效") == 0,
            "pos.Flickerjump.atomLogs.expiryAndTraitText", L0 + " || " + L1 + " || " + L2);
        if (code != RuleCodes.OK || target.KwValue("flank") != 1) { R.Ok(false, "pos.Flickerjump.stopOnMiss", "not applied as expected"); return; }
        // EOT：只撤两层限时；flank 永久保留；静态 stealth 原样
        int evEnd = ctx.Events.Count; Kit kBeforeEnd = Now();
        EndAndPump(ctx);
        R.Ok(target.IsAlive && target.KwValue("shuriken") == 0 && target.KwValue("flying") == 0 && target.KwValue("flank") == 1 && target.KwValue("stealth") == 1 && TempCount(target) == 0 && target.TraitEffects.Count == 1,
            "pos.Flickerjump.endTurn.eotLayersReverted.flankPermanentStays", Rich(target) + " | " + Temps(target));
        R.Ok(RecCount(target, "shuriken", 1) == 0 && RecCount(target, "flying", 1) == 0 && RecCount(target, "flank", 0) == 1 && RecOk(target, "flank", 0, 1) && Rich(bystander) == bys && Rich(enemy) == ens, "pos.Flickerjump.endTurn.onlyFlankRecordRemains.othersSame", Rich(target));
        R.Ok(DeltaOk(kBeforeEnd, Now(), 0, 0, 0, 0) && Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Drift == 0 && CountLog(ctx, evEnd, "原子引擎[") == 0, "pos.Flickerjump.endTurn.countersFrozen.noExtraAtomLog", Counters() + " " + Tail(ctx, evEnd, 4));
        // 永久：过完整一轮（对手回合往返＋自己下回合开始后）flank 仍在、无 TempBuff
        BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(target.IsAlive && target.KwValue("shuriken") == 0 && target.KwValue("flying") == 0 && target.KwValue("flank") == 1 && TempCount(target) == 0 && RecCount(target, "flank", 0) == 1 && Exec == 1 && Steps == 3 && Buffed == 3 && Drift == 0, "pos.Flickerjump.permanent.flankSurvivesOpponentRoundAndOwnBegin", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(target));
        ResetMine();
    }

    static void PosPath(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "1bfe0893592c9dd40bed8d68d5d2b516";
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, id);
        var ash = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "ASH62")); var tau4 = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU4")); var tau8 = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, "TAU8")); var rem = Place(ctx, 0, BoardSlots.Right, 3, Get(pool, "SW5"));
        var foe = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "SW5"));
        if (card == null || ash == null || tau4 == null || tau8 == null || rem == null || foe == null) { R.Ok(false, "pos.Path.setup", "pool missing"); return; }
        rem.IsRemnant = true;
        R.Ok(h0.KwValue("shuriken") == 0 && ash.KwValue("shuriken") == 2 && tau4.KwValue("shuriken") == 0 && tau8.KwValue("shuriken") == 0 && rem.IsRemnant && TempCount(h0) == 0 && TempCount(ash) == 0, "pos.Path.baseline.hero0.ASH62staticShuriken2.remnantMarked", Rich(h0) + " || " + Rich(ash) + " || " + Rich(rem));
        string h0s = Rich(h0), ashs = Rich(ash), tau4s = Rich(tau4), tau8s = Rich(tau8), rems = Rich(rem), foes = Rich(foe), h1s = Rich(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; string stH0 = Stats(h0); Kit k0 = Now();
        int code = PlayHand(ctx, card, null, out placed);
        R.Ok(code == RuleCodes.OK && placed == -1 && p0.Energy == energy0 - 2 && p0.Hand.Count == 0, "pos.Path.naturalPlayCard.cost2", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy);
        R.Ok(h0.KwValue("shuriken") == 1 && ash.KwValue("shuriken") == 3 && tau4.KwValue("shuriken") == 1 && tau8.KwValue("shuriken") == 1, "pos.Path.allFriendlyHeroAndLivingMinionsShuriken+1.staticStackASH62_2to3", "H0=" + h0.KwValue("shuriken") + " ASH=" + ash.KwValue("shuriken") + " TAU4=" + tau4.KwValue("shuriken") + " TAU8=" + tau8.KwValue("shuriken"));
        R.Ok(CountKwTemps(h0, "shuriken", 1, 0, false, id) == 1 && CountKwTemps(ash, "shuriken", 1, 0, false, id) == 1 && CountKwTemps(tau4, "shuriken", 1, 0, false, id) == 1 && CountKwTemps(tau8, "shuriken", 1, 0, false, id) == 1 && TempCount(h0) == 1 && TempCount(ash) == 1 && TempCount(tau4) == 1 && TempCount(tau8) == 1,
            "pos.Path.eachTargetOneShurikenEotKeywordTempBuffValue1", "H0 " + Temps(h0) + " || ASH " + Temps(ash));
        R.Ok(RecCount(h0, "shuriken", 1) == 1 && RecCount(ash, "shuriken", 1) == 1 && RecOk(ash, "shuriken", 1, 1) && RecCount(tau4, "shuriken", 1) == 1 && RecCount(tau8, "shuriken", 1) == 1, "pos.Path.eachTargetOneTimedRecord.val1.tb1", Rich(ash));
        R.Ok(Rich(rem) == rems && Rich(foe) == foes && Rich(h1) == h1s && Stats(h0) == stH0 && Stats(ash) == "Dire Avenger atk=2 rng=4 arm=0 hp=4/4 alive=1 rem=0" && Stats(tau4) == "Guardian Drone atk=0 rng=1 arm=0 hp=3/3 alive=1 rem=0" && Stats(tau8) == "Missile Drone atk=0 rng=2 arm=0 hp=3/3 alive=1 rem=0",
            "pos.Path.remnantEnemyEnemyWarlordUntouched.statsUnchanged", "REM=" + Rich(rem) + " FOE=" + Rich(foe) + " H0=" + Stats(h0));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 1, 4, 0) && Exec == 1 && Steps == 1 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.Path.counters.exec1_steps1_buffed4.noRngDormantDamage2to4NotRolled", Counters() + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=4）");
        string L0 = EvAt(ctx, i0);
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("ta10_friendly_hero_minions") && L0.Contains("untilEndOfTurn(本回合结束撤) addTrait(3) shuriken(1120) traitValue=1") && L0.Contains("生效 4/4 个目标") && CountLog(ctx, ev0, "✗未生效") == 0 && !L0.Contains("SW5") , "pos.Path.atomLogs.step0_summaryOnly.exactText", L0 + " || " + EvAt(ctx, i1));
        if (code != RuleCodes.OK || ash.KwValue("shuriken") != 3) { R.Ok(false, "pos.Path.stopOnMiss", "not applied"); return; }
        EndAndPump(ctx);
        R.Ok(Rich(h0) == h0s && Rich(ash) == ashs && Rich(tau4) == tau4s && Rich(tau8) == tau8s && Rich(rem) == rems && Rich(foe) == foes, "pos.Path.endTurn.allTargetsRevertedToBaseline.ASH62BackToStatic2", "H0 " + Rich(h0) + " || ASH " + Rich(ash) + " || TAU4 " + Rich(tau4) + " || TAU8 " + Rich(tau8));
        R.Ok(TempCount(h0) == 0 && TempCount(ash) == 0 && TempCount(tau4) == 0 && TempCount(tau8) == 0 && RecCount(ash, "shuriken", 1) == 0 && Exec == 1 && Steps == 1 && Buffed == 4 && Drift == 0, "pos.Path.endTurn.noTempNoTimedRecord.countersFrozen", Counters());
        ResetMine();
    }

    static void PosGof64(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "GOF64";
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, id);
        var eox = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TL27")); var tau8 = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU8")); var ash = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, "ASH62")); var rem = Place(ctx, 0, BoardSlots.Right, 3, Get(pool, "SW5"));
        var foe = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "SW5"));
        if (card == null || eox == null || tau8 == null || ash == null || rem == null || foe == null) { R.Ok(false, "pos.GOF64.setup", "pool missing"); return; }
        rem.IsRemnant = true;
        R.Ok(h0.KwValue("blast") == 0 && eox.KwValue("blast") == 5 && tau8.KwValue("blast") == 2 && ash.KwValue("blast") == 0 && TempCount(h0) == 0, "pos.GOF64.baseline.hero0.EoxStaticBlast5.TAU8Static2", Rich(h0) + " || " + Rich(eox) + " || " + Rich(tau8));
        string h0s = Rich(h0), eoxs = Rich(eox), tau8s = Rich(tau8), ashs = Rich(ash), rems = Rich(rem), foes = Rich(foe), h1s = Rich(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; string stH0 = Stats(h0); Kit k0 = Now();
        int code = PlayHand(ctx, card, null, out placed);
        R.Ok(code == RuleCodes.OK && placed == -1 && p0.Energy == energy0 - 3 && p0.Hand.Count == 0, "pos.GOF64.naturalPlayCard.cost3", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy);
        R.Ok(h0.KwValue("blast") == 3 && eox.KwValue("blast") == 8 && tau8.KwValue("blast") == 5 && ash.KwValue("blast") == 3, "pos.GOF64.allFriendlyHeroAndMinionsBlast+3.staticStacks5to8_2to5", "H0=" + h0.KwValue("blast") + " EOX=" + eox.KwValue("blast") + " TAU8=" + tau8.KwValue("blast") + " ASH62=" + ash.KwValue("blast"));
        R.Ok(CountKwTemps(h0, "blast", 3, 0, false, id) == 1 && CountKwTemps(eox, "blast", 3, 0, false, id) == 1 && CountKwTemps(tau8, "blast", 3, 0, false, id) == 1 && CountKwTemps(ash, "blast", 3, 0, false, id) == 1 && TempCount(h0) == 1 && TempCount(eox) == 1 && TempCount(tau8) == 1 && TempCount(ash) == 1,
            "pos.GOF64.eachOf4TargetsOneBlastEotTempBuffValue3", "H0 " + Temps(h0) + " || EOX " + Temps(eox));
        R.Ok(RecOk(h0, "blast", 1, 3) && RecOk(eox, "blast", 1, 3) && RecOk(tau8, "blast", 1, 3) && RecOk(ash, "blast", 1, 3) && RecCount(eox, "blast", 0) == 0 && eox.IsAlive && eox.Card.Id == "TL27", "pos.GOF64.eachTargetOneTimedRecord.val3.tb1.EoxStaticUntouched", Rich(eox));
        R.Ok(Rich(rem) == rems && Rich(foe) == foes && Rich(h1) == h1s && Stats(h0) == stH0 && Stats(eox) == "Exocrine atk=5 rng=10 arm=0 hp=10/10 alive=1 rem=0" && Stats(tau8) == "Missile Drone atk=0 rng=2 arm=0 hp=3/3 alive=1 rem=0" && Stats(ash) == "Dire Avenger atk=2 rng=4 arm=0 hp=4/4 alive=1 rem=0",
            "pos.GOF64.remnantEnemyEnemyWarlordUntouched.statsUnchanged", "REM=" + Rich(rem) + " FOE=" + Rich(foe));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 1, 4, 0) && Exec == 1 && Steps == 1 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.GOF64.counters.exec1_steps1_buffed4.noRngDormantDamage0to0Type5NotRolled", Counters() + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=4）");
        string L0 = EvAt(ctx, i0);
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("untilEndOfTurn(本回合结束撤) addTrait(3) blast(350) traitValue=3") && L0.Contains("生效 4/4 个目标") && CountLog(ctx, ev0, "✗未生效") == 0, "pos.GOF64.atomLogs.step0_summaryOnly.exactText", L0 + " || " + EvAt(ctx, i1));
        if (code != RuleCodes.OK || eox.KwValue("blast") != 8) { R.Ok(false, "pos.GOF64.stopOnMiss", "not applied"); return; }
        EndAndPump(ctx);
        R.Ok(Rich(h0) == h0s && Rich(eox) == eoxs && Rich(tau8) == tau8s && Rich(ash) == ashs && Rich(rem) == rems && Rich(foe) == foes, "pos.GOF64.endTurn.allTargetsRevertedToBaseline.EoxBackToStatic5.TAU8Back2", "H0 " + Rich(h0) + " || EOX " + Rich(eox) + " || TAU8 " + Rich(tau8) + " || ASH62 " + Rich(ash));
        R.Ok(TempCount(h0) == 0 && TempCount(eox) == 0 && TempCount(tau8) == 0 && TempCount(ash) == 0 && RecCount(eox, "blast", 1) == 0 && Exec == 1 && Steps == 1 && Buffed == 4 && Drift == 0, "pos.GOF64.endTurn.noTempNoTimedRecord.countersFrozen", Counters());
        ResetMine();
    }

    static void PosSau47(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "SAU47";
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, id);
        var friend = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "AM12"));
        var e1 = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62")); var e2 = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "AM12")); var e3 = Place(ctx, 1, BoardSlots.Right, 2, Get(pool, "SW5")); var eRem = Place(ctx, 1, BoardSlots.Right, 3, Get(pool, "TAU4"));
        var eLeft = Place(ctx, 1, BoardSlots.Left, 0, Get(pool, "TAU8"));
        if (card == null || friend == null || e1 == null || e2 == null || e3 == null || eRem == null || eLeft == null) { R.Ok(false, "pos.SAU47.setup", "pool missing"); return; }
        eRem.IsRemnant = true;
        R.Ok(e1.KwValue("vulnerable") == 0 && e2.KwValue("vulnerable") == 0 && e3.KwValue("vulnerable") == 0 && eLeft.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && friend.KwValue("vulnerable") == 0 && TempCount(e1) == 0, "pos.SAU47.baseline.noVulnerableOnAnyWitness", Rich(e1) + " || " + Rich(e2) + " || " + Rich(e3));
        string fs = Rich(friend), e1s = Rich(e1), e2s = Rich(e2), e3s = Rich(e3), erems = Rich(eRem), elefts = Rich(eLeft), h0s = Rich(h0), h1s = Rich(h1);
        string stF = Stats(friend), stE1 = Stats(e1), stE2 = Stats(e2), stE3 = Stats(e3), stER = Stats(eRem), stEL = Stats(eLeft), stH1 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
        int code = PlayHand(ctx, card, null, out placed);
        R.Ok(code == RuleCodes.OK && placed == -1 && p0.Energy == energy0 - 4 && p0.Hand.Count == 0, "pos.SAU47.naturalPlayCard.cost4", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy);
        R.Ok(e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && e3.KwValue("vulnerable") == 2 && eLeft.KwValue("vulnerable") == 2, "pos.SAU47.allEnemyLivingNonRemnantMinionsVulnerable+2.bothWings", "e1=" + e1.KwValue("vulnerable") + " e2=" + e2.KwValue("vulnerable") + " e3=" + e3.KwValue("vulnerable") + " eLeft=" + eLeft.KwValue("vulnerable"));
        R.Ok(RecCount(e1, "vulnerable", 0) == 1 && RecOk(e1, "vulnerable", 0, 2) && RecCount(e2, "vulnerable", 0) == 1 && RecOk(e2, "vulnerable", 0, 2) && RecCount(e3, "vulnerable", 0) == 1 && RecCount(eLeft, "vulnerable", 0) == 1 && TempCount(e1) == 0 && TempCount(e2) == 0 && TempCount(e3) == 0 && TempCount(eLeft) == 0,
            "pos.SAU47.eachTargetOnePermanentRecord.val2.tb0.noTempBuff", Rich(e1) + " || " + Rich(e2));
        R.Ok(Rich(eRem) == erems && Rich(h1) == h1s && Rich(friend) == fs && Rich(h0) == h0s && Stats(friend) == stF && Stats(e1) == stE1 && Stats(e2) == stE2 && Stats(e3) == stE3 && Stats(eRem) == stER && Stats(eLeft) == stEL && Stats(h1) == stH1,
            "pos.SAU47.enemyRemnantEnemyHero.friendlyUnitsAndHeroUntouched.ca3DormantMelee+2NotApplied", "REM=" + Rich(eRem) + " H1=" + Rich(h1) + " FRIEND=" + Rich(friend));
        R.Ok(e1.KwValue("vulnerable") == 2 && e4CheckNoOpsOnOthers(eRem, h1, friend, h0), "pos.SAU47.dormantDamageNone.attackRangedArmourHealthAllBaseline", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 1, 4, 0) && Exec == 1 && Steps == 1 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.SAU47.counters.exec1_steps1_buffed4.ca3SiblingNotCounted.noRng", Counters() + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=4）");
        string L0 = EvAt(ctx, i0);
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("ta10_enemy_minions") && L0.Contains("permanent(永久无到期) addTrait(3) vulnerable(480) traitValue=2") && L0.Contains("生效 4/4 个目标") && CountLog(ctx, ev0, "✗未生效") == 0 && CountLog(ctx, ev0, "·step1") == 0 && !L0.Contains("doOnlyVfx"),
            "pos.SAU47.atomLogs.onlyLg0.oneStepOneSummary.ca3VfxNotClaimedByV13", L0 + " || " + EvAt(ctx, i1));
        if (code != RuleCodes.OK || e1.KwValue("vulnerable") != 2) { R.Ok(false, "pos.SAU47.stopOnMiss", "not applied"); return; }
        Kit kAfter = Now(); int evRound = ctx.Events.Count;
        AdvanceFullRound(ctx);
        R.Ok(e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && e3.KwValue("vulnerable") == 2 && eLeft.KwValue("vulnerable") == 2 && RecCount(e1, "vulnerable", 0) == 1 && RecOk(e1, "vulnerable", 0, 2) && TempCount(e1) == 0 && TempCount(e2) == 0 && TempCount(e3) == 0 && TempCount(eLeft) == 0,
            "pos.SAU47.permanent.vulnerable2SurvivesFullRound.noTempBuff", "active=" + ctx.Active + " turn=" + ctx.Turn + " e1=" + Rich(e1));
        R.Ok(Rich(eRem) == erems && Rich(h1) == h1s && Rich(friend) == fs && Rich(h0) == h0s && Stats(e1) == stE1 && Stats(e2) == stE2 && Stats(e3) == stE3 && Stats(eLeft) == stEL && Stats(friend) == stF, "pos.SAU47.permanent.targetsStillBuffOthersStillBaseline.statsUnchanged", Rich(eRem) + " || " + Rich(h1) + " || " + Rich(friend));
        R.Ok(DeltaOk(kAfter, Now(), 0, 0, 0, 0) && Exec == 1 && Steps == 1 && Buffed == 4 && Declined == 0 && Drift == 0 && CountLog(ctx, evRound, "原子引擎[") == 0, "pos.SAU47.fullRound.countersFrozen.noExtraAtomLog", Counters());
        ResetMine();
    }
    static bool e4CheckNoOpsOnOthers(UnitState rem, UnitState h1, UnitState friend, UnitState h0)
    {
        return rem != null && h1 != null && friend != null && h0 != null && rem.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && friend.KwValue("vulnerable") == 0 && h0.KwValue("vulnerable") == 0;
    }

    static void PosTau12(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (A) 相邻两 Drone（右翼 dense [TAU4, 插入 TAU12, TAU8]）：两只相邻 Drone 各永久 stealth+1
        ResetMine();
        const string id = "TAU12";
        var ctx = Ctx(pool, SeedBase + 50); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var def = Get(pool, id); var droneA = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU4")); var droneB = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU8"));
        if (def == null || droneA == null || droneB == null) { R.Ok(false, "pos.TAU12.setup", "pool missing"); return; }
        R.Ok(droneA.KwValue("stealth") == 0 && droneA.KwValue("vanguard") == 1 && droneB.KwValue("stealth") == 0 && droneB.KwValue("flying") == 1 && droneB.KwValue("blast") == 2 && TempCount(droneA) == 0 && TempCount(droneB) == 0, "pos.TAU12.baseline.adjacentDronesNoStealth.staticTraitsKnown", Rich(droneA) + " || " + Rich(droneB));
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
        int code = PlayHandAt(ctx, SlotR(1), def, null, out placed);
        var carrier = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == SlotR(1) && carrier != null && carrier.Card != null && carrier.Card.Id == id && ReferenceEquals(p0.Board[SlotR(0)], droneA) && ReferenceEquals(p0.Board[SlotR(2)], droneB) && p0.Energy == energy0 - 3 && p0.Hand.Count == 0,
            "pos.TAU12.naturalPlayCard.deploysBetweenTwoDrones.cost3", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy + " board[5/6/7]=" + (p0.Board[5] != null ? p0.Board[5].Name : "null") + "/" + (p0.Board[6] != null ? p0.Board[6].Name : "null") + "/" + (p0.Board[7] != null ? p0.Board[7].Name : "null"));
        if (carrier == null) return;
        R.Ok(droneA.KwValue("stealth") == 1 && droneB.KwValue("stealth") == 1 && droneA.KwValue("vanguard") == 1 && droneB.KwValue("flying") == 1 && droneB.KwValue("blast") == 2, "pos.TAU12.bothAdjacentDronesGainStealth1.permanent", "A=" + Rich(droneA) + " || B=" + Rich(droneB));
        R.Ok(RecCount(droneA, "stealth", 0) == 1 && RecOk(droneA, "stealth", 0, 1) && RecCount(droneA, "stealth", 1) == 0 && RecCount(droneB, "stealth", 0) == 1 && RecOk(droneB, "stealth", 0, 1) && TempCount(droneA) == 0 && TempCount(droneB) == 0,
            "pos.TAU12.eachDroneOnePermanentRecord.val1.tb0.noTempBuff", Rich(droneA) + " || " + Rich(droneB));
        R.Ok(carrier.KwValue("stealth") == 1 && carrier.KwValue("rally") == 1 && carrier.KwValue("talent") == 1 && carrier.TraitEffects.Count == 0 && TempCount(carrier) == 0 && carrier.KwValue("vulnerable") == 0 && carrier.KwValue("stealth") == 1 && Stats(carrier) == "Darkstrider atk=2 rng=4 arm=0 hp=3/3 alive=1 rem=0",
            "pos.TAU12.carrierItselfOnlyStaticTraitsNoSelfBuff", Rich(carrier));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 1, 2, 0) && Exec == 1 && Steps == 1 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.TAU12.counters.exec1_steps1_buffed2.rngSame", Counters() + " delta[" + KitDelta(k0, Now()) + "] rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU12·rally·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU12·rally：按 truth logic 行序组合结算完成 1 步（buffHits=2）");
        string L0 = EvAt(ctx, i0);
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("ta100_adjacent_self_friendly_minions_kw30") && L0.Contains("permanent(永久无到期) addTrait(3) stealth(70) traitValue=0（写入层数 1）") && L0.Contains("生效 2/2 个目标") && CountLog(ctx, ev0, "✗未生效") == 0 && CountLog(ctx, ev0, "召唤") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0 && !L0.Contains("structural") && !L0.Contains("Structural"),
            "pos.TAU12.atomLogs.rallyStep0.summaryOnly.dormantSummonNotCast", L0 + " || " + EvAt(ctx, i1));
        // 授予是永久记录（timingBits0 无 TempBuff）；但 Stealth 关键词本身照原版 CardScript__OnTurnStart.c:110-118（RuleCore.cs:2165）
        // 在【持有效的该方自己的回合开始】整条摘除（RemoveAll Stealth；StructuredW2 记录一并收账）。⇒ 逐拍验证：己方回合末仍在 → 对手回合仍在 → 己方下回合开始摘除。
        Kit kA = Now(); int evEnd = ctx.Events.Count;
        EndAndPump(ctx);
        R.Ok(droneA.IsAlive && droneB.IsAlive && carrier.IsAlive && droneA.KwValue("stealth") == 1 && droneB.KwValue("stealth") == 1 && RecCount(droneA, "stealth", 0) == 1 && RecCount(droneB, "stealth", 0) == 1 && TempCount(droneA) == 0 && TempCount(droneB) == 0 && DeltaOk(kA, Now(), 0, 0, 0, 0) && CountLog(ctx, evEnd, "原子引擎[") == 0,
            "pos.TAU12.afterOwnEndTurn.stealthStillOnDrones.notEotEffect.noTempBuff", "A=" + Rich(droneA) + " || B=" + Rich(droneB) + " " + Counters());
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && droneA.KwValue("stealth") == 1 && droneB.KwValue("stealth") == 1 && RecCount(droneA, "stealth", 0) == 1 && RecCount(droneB, "stealth", 0) == 1, "pos.TAU12.opponentTurnStart.friendlyDronesStillStealthed", "active=" + ctx.Active + " A=" + Rich(droneA) + " || B=" + Rich(droneB));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && droneA.IsAlive && droneB.IsAlive && carrier.IsAlive && droneA.KwValue("stealth") == 0 && droneB.KwValue("stealth") == 0 && RecCount(droneA, "stealth", 0) == 0 && RecCount(droneB, "stealth", 0) == 0 && TempCount(droneA) == 0 && TempCount(droneB) == 0,
            "pos.TAU12.ownNextTurnStart.stealthExpiresByOriginalOnTurnStart.recordsCollected", "active=" + ctx.Active + " turn=" + ctx.Turn + " A=" + Rich(droneA) + " || B=" + Rich(droneB));
        R.Ok(droneA.KwValue("vanguard") == 1 && droneB.KwValue("flying") == 1 && droneB.KwValue("blast") == 2 && DeltaOk(kA, Now(), 0, 0, 0, 0) && Exec == 1 && Steps == 1 && Buffed == 2 && Declined == 0 && Drift == 0 && CountLog(ctx, evEnd, "原子引擎[") == 0,
            "pos.TAU12.turnCycle.staticTraitsRemain.tallyFrozen.noRetriggerNoExtraAtomLog", "A=" + Rich(droneA) + " || B=" + Rich(droneB) + " " + Counters());
        ResetMine();

        // (B) 混合相邻：内邻 ASH62 非 Drone ✗、外邻 TAU4 Drone ✓、更外 TAU8 Drone 不相邻 ✗
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 51); var q0 = ctx2.Players[0];
        var n0 = Place(ctx2, 0, BoardSlots.Right, 0, Get(pool, "ASH62")); var nearDrone = Place(ctx2, 0, BoardSlots.Right, 1, Get(pool, "TAU4")); var farDrone = Place(ctx2, 0, BoardSlots.Right, 2, Get(pool, "TAU8"));
        if (n0 == null || nearDrone == null || farDrone == null) { R.Ok(false, "pos.TAU12.mixed.setup", "null"); return; }
        string n0s = Rich(n0); int ri2 = ctx2.RandomNumbersIndex, ev2 = ctx2.Events.Count; int placed2;
        int code2 = PlayHandAt(ctx2, SlotR(1), def, null, out placed2);
        var carrier2 = placed2 >= 0 && placed2 < BoardSpec.Size ? q0.Board[placed2] : null;
        R.Ok(code2 == RuleCodes.OK && placed2 == SlotR(1) && carrier2 != null && ReferenceEquals(q0.Board[SlotR(0)], n0) && ReferenceEquals(q0.Board[SlotR(2)], nearDrone) && ReferenceEquals(q0.Board[SlotR(3)], farDrone), "pos.TAU12.mixed.deployBetweenNonDroneAndDrone", "code=" + code2 + " placed=" + placed2);
        R.Ok(nearDrone.KwValue("stealth") == 1 && RecCount(nearDrone, "stealth", 0) == 1 && farDrone.KwValue("stealth") == 0 && RecCount(farDrone, "stealth", 0) == 0 && n0.KwValue("stealth") == 0 && RecCount(n0, "stealth", 0) == 0 && Rich(n0) == n0s,
            "pos.TAU12.mixed.onlyAdjacentDroneGains.adjacentNonDroneAndFarDroneExcluded", "NEAR=" + Rich(nearDrone) + " FAR=" + Rich(farDrone) + " NONDRONE=" + Rich(n0));
        R.Ok(ctx2.RandomNumbersIndex == ri2 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0 && CountLog(ctx2, ev2, "原子引擎[") == 2, "pos.TAU12.mixed.counters.exec1_steps1_buffed1", Counters());
        ResetMine();

        // (C) 空盘：部署到右内格只与督军相邻 → 督军不是 Drone 且 includeHero=0 ⇒ 合法 0 目标
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 52); var r0 = ctx3.Players[0]; var rh = r0.Warlord; string rhs = Rich(rh); int ri3 = ctx3.RandomNumbersIndex, ev3 = ctx3.Events.Count; int placed3;
        int code3 = PlayHandAt(ctx3, SlotR(0), def, null, out placed3);
        var carrier3 = placed3 >= 0 && placed3 < BoardSpec.Size ? r0.Board[placed3] : null;
        R.Ok(code3 == RuleCodes.OK && placed3 == SlotR(0) && carrier3 != null && carrier3.KwValue("stealth") == 1 && carrier3.TraitEffects.Count == 0 && TempCount(carrier3) == 0 && Rich(rh) == rhs && ctx3.RandomNumbersIndex == ri3,
            "pos.TAU12.emptyBoard.onlyWarlordNeighbour.notDrone.legalZeroTargets", "code=" + code3 + " placed=" + placed3 + " carrier=" + (carrier3 == null ? "null" : Rich(carrier3)) + " H0=" + Rich(rh));
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && CountLog(ctx3, ev3, "原子引擎[") == 2 && CountLog(ctx3, ev3, "生效 0/0 个目标（目标表为空）") == 1 && CountLog(ctx3, ev3, "declined=1") == 1,
            "pos.TAU12.emptyBoard.exec1_steps1_buffed0_declined1", Counters() + " " + Tail(ctx3, ev3, 6));
        ResetMine();
    }

    static void PosTl27(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "TL27";
        var ctx = Ctx(pool, SeedBase + 60); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var def = Get(pool, id);
        var friend = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, "TAU8"));
        var e0 = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62")); var chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "AM12")); var e2 = Place(ctx, 1, BoardSlots.Right, 2, Get(pool, "SW5")); var e3 = Place(ctx, 1, BoardSlots.Right, 3, Get(pool, "TAU4"));
        if (def == null || friend == null || e0 == null || chosen == null || e2 == null || e3 == null) { R.Ok(false, "pos.TL27.setup", "pool missing"); return; }
        R.Ok(chosen.KwValue("vulnerable") == 0 && e0.KwValue("vulnerable") == 0 && e2.KwValue("vulnerable") == 0 && e3.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && friend.KwValue("vulnerable") == 0 && TempCount(chosen) == 0, "pos.TL27.baseline.noVulnerableAnywhere", Rich(chosen) + " || " + Rich(e0) + " || " + Rich(e2));
        string fs = Rich(friend), e0s = Rich(e0), e2s = Rich(e2), e3s = Rich(e3), h0s = Rich(h0), h1s = Rich(h1);
        string stF = Stats(friend), stE0 = Stats(e0), stCh = Stats(chosen), stE2 = Stats(e2), stE3 = Stats(e3), stH0 = Stats(h0), stH1 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
        int code = PlayHandAt(ctx, SlotL(0), def, chosen, out placed);
        var carrier = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == SlotL(0) && carrier != null && carrier.Card != null && carrier.Card.Id == id && ReferenceEquals(p0.Board[SlotL(1)], friend) && p0.Energy == energy0 - 8 && p0.Hand.Count == 0,
            "pos.TL27.naturalPlayCard.deploysInnerLeft.cost8.chosenEnemyPassed", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy + " board[3]=" + (p0.Board[3] != null ? p0.Board[3].Name : "null") + " board[2]=" + (p0.Board[2] != null ? p0.Board[2].Name : "null"));
        if (carrier == null) return;
        R.Ok(chosen.KwValue("vulnerable") == 2 && e0.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && e3.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && friend.KwValue("vulnerable") == 0 && h0.KwValue("vulnerable") == 0 && carrier.KwValue("vulnerable") == 0,
            "pos.TL27.chosenAndAdjacentEnemyMinionsVulnerable+2.farEnemyWarlordFriendlyCarrierUntouched", "chosen=" + chosen.KwValue("vulnerable") + " inner=" + e0.KwValue("vulnerable") + " outer=" + e2.KwValue("vulnerable") + " far=" + e3.KwValue("vulnerable") + " H1=" + h1.KwValue("vulnerable") + " friend=" + friend.KwValue("vulnerable"));
        R.Ok(RecCount(chosen, "vulnerable", 0) == 1 && RecOk(chosen, "vulnerable", 0, 2) && RecCount(e0, "vulnerable", 0) == 1 && RecOk(e0, "vulnerable", 0, 2) && RecCount(e2, "vulnerable", 0) == 1 && RecOk(e2, "vulnerable", 0, 2) && RecCount(e3, "vulnerable", 0) == 0 && RecCount(friend, "vulnerable", 0) == 0
            && TempCount(chosen) == 0 && TempCount(e0) == 0 && TempCount(e2) == 0 && TempCount(e3) == 0 && TempCount(friend) == 0 && TempCount(carrier) == 0,
            "pos.TL27.threeTargetsOnePermanentRecord.val2.tb0.noTempBuff", Rich(chosen) + " || " + Rich(e0) + " || " + Rich(e2));
        R.Ok(Rich(e3) == e3s && Rich(h1) == h1s && Rich(friend) == fs && Rich(h0) == h0s && Stats(friend) == stF && Stats(e0) == stE0 && Stats(chosen) == stCh && Stats(e2) == stE2 && Stats(e3) == stE3 && Stats(h0) == stH0 && Stats(h1) == stH1,
            "pos.TL27.farEnemy.friendlyNeighbour.enemyWarlord.worldsUntouched.statsUnchanged", "FAR=" + Rich(e3) + " H1=" + Rich(h1) + " FRIEND=" + Rich(friend) + " CARRIER=" + Stats(carrier));
        R.Ok(carrier.KwValue("blast") == 5 && carrier.KwValue("rally") == 1 && carrier.TraitEffects.Count == 0 && Stats(carrier) == "Exocrine atk=5 rng=10 arm=0 hp=10/10 alive=1 rem=0", "pos.TL27.carrierStaticBlast5RallyOnlyNoSelfBuff", Rich(carrier));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 2, 3, 0) && Exec == 1 && Steps == 2 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "pos.TL27.counters.exec1_steps2_buffed3.rngSame", Counters() + " delta[" + KitDelta(k0, Now()) + "] rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TL27·rally·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TL27·rally·step1"), i2 = LogIdx(ctx, ev0, "原子引擎[" + TraitDouble + "]·TL27·rally：按 truth logic 行序组合结算完成 2 步（buffHits=3）");
        string L0 = EvAt(ctx, i0), L1 = EvAt(ctx, i1);
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3 && L0.Contains("ta30_chosen") && L0.Contains("生效 1/1 个目标") && L1.Contains("ta110_adjacent_target_enemy_minions") && L1.Contains("生效 2/2 个目标") && L1.Contains("写入层数 2") && CountLog(ctx, ev0, "✗未生效") == 0,
            "pos.TL27.atomLogs.step0ChosenOne.step1AdjacentTwo.summary", L0 + " || " + L1 + " || " + EvAt(ctx, i2));
        Kit kA = Now(); int evRound = ctx.Events.Count;
        AdvanceFullRound(ctx);
        R.Ok(chosen.IsAlive && e0.IsAlive && e2.IsAlive && carrier.IsAlive && chosen.KwValue("vulnerable") == 2 && e0.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && e3.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && friend.KwValue("vulnerable") == 0
            && RecCount(chosen, "vulnerable", 0) == 1 && RecOk(chosen, "vulnerable", 0, 2) && RecCount(e0, "vulnerable", 0) == 1 && RecCount(e2, "vulnerable", 0) == 1 && TempCount(chosen) == 0 && TempCount(e0) == 0 && TempCount(e2) == 0,
            "pos.TL27.permanent.vulnerable2SurvivesFullRound.noTempBuff", "chosen=" + Rich(chosen) + " || inner=" + Rich(e0) + " || outer=" + Rich(e2) + " active=" + ctx.Active);
        R.Ok(DeltaOk(kA, Now(), 0, 0, 0, 0) && Exec == 1 && Steps == 2 && Buffed == 3 && Declined == 0 && Drift == 0 && CountLog(ctx, evRound, "原子引擎[") == 0, "pos.TL27.fullRound.tallyFrozen.noRetriggerNoExtraAtomLog", Counters() + " " + Tail(ctx, evRound, 5));
        ResetMine();
    }


    // ==================================================================================================
    //  EDGE：限时/永久分离、静态层叠加保留、重复施放、空表/残骸/Synapse、Ta 形状边界、永久叠加
    // ==================================================================================================
    static void EdgeFlickerNoStealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) 自然打出：点定无 stealth 的友方步兵 ASH62（静态 shuriken=2；abilities[] 无回合触发）：只给 shuriken+1 与 flying（均 EOT），不给 flank；静态 shuriken 2→3 后可精确回 2
        ResetMine();
        const string id = "67adbc7f7bce2bd4c8f6937fab3134e5";
        var ctx = Ctx(pool, SeedBase + 1001); var p0 = ctx.Players[0]; var card = Get(pool, id); var t = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "ASH62"));
        if (card == null || t == null) { R.Ok(false, "edge.FlickerNoStealth.setup", "null"); return; }
        R.Ok(t.KwValue("stealth") == 0 && t.KwValue("shuriken") == 2 && t.KwValue("flying") == 0 && t.KwValue("flank") == 0 && TempCount(t) == 0, "edge.FlickerNoStealth.baseline.ASH62staticShuriken2.noStealth", Rich(t));
        string before = Rich(t); int ri0 = ctx.RandomNumbersIndex; int placed; Kit k0 = Now();
        int code = PlayHand(ctx, card, t, out placed);
        R.Ok(code == RuleCodes.OK && t.KwValue("shuriken") == 3 && t.KwValue("flying") == 1 && t.KwValue("stealth") == 0 && t.KwValue("flank") == 0 && TempCount(t) == 2,
            "edge.FlickerNoStealth.noStealthTargetGetsOnlyShurikenAndFlying.staticShuriken2to3.noFlank", "code=" + code + " " + Rich(t) + " | " + Temps(t));
        R.Ok(RecCount(t, "shuriken", 1) == 1 && RecOk(t, "shuriken", 1, 1) && RecCount(t, "flying", 1) == 1 && RecOk(t, "flying", 1, 1) && RecCount(t, "flank", 0) == 0 && RecCount(t, "flank", 1) == 0 && TempCount(t) == 2 && CountKwTemps(t, "shuriken", 1, 0, false, id) == 1 && CountKwTemps(t, "flying", 1, 0, false, id) == 1,
            "edge.FlickerNoStealth.twoTimedRecordsAndTempBuffs.noFlankRecord", Rich(t));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k0, Now(), 1, 3, 2, 0) && Exec == 1 && Steps == 3 && Buffed == 2 && Declined == 0 && Drift == 0, "edge.FlickerNoStealth.counters.exec1_steps3_buffed2.declined0", Counters());
        EndAndPump(ctx);
        R.Ok(Rich(t) == before && t.KwValue("shuriken") == 2 && t.KwValue("flying") == 0 && t.KwValue("flank") == 0 && TempCount(t) == 0 && RecCount(t, "flying", 1) == 0 && RecCount(t, "shuriken", 1) == 0, "edge.FlickerNoStealth.endTurn.backToBaseline.staticShuriken2Preserved", "before=[" + before + "] after=[" + Rich(t) + "]");
        ResetMine();

        // (b) 直接入口给无 stealth 的 TAU8（静态 flying=1、blast=2）：flying 内部层 1→2，飞行的限时层撤掉后回静态 1；blast 静态不被碰
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 1091); var t2 = Place(ctx2, 0, BoardSlots.Right, 0, Get(pool, "TAU8"));
        if (t2 == null) { R.Ok(false, "edge.FlickerNoStealth.staticFlying.setup", "null"); return; }
        string before2 = Rich(t2); int ri2 = ctx2.RandomNumbersIndex, ev2 = ctx2.Events.Count; int fired2;
        bool claimed2 = DirectTactic(ctx2, 0, card, t2, out fired2);
        R.Ok(claimed2 && fired2 == 2 && t2.KwValue("shuriken") == 1 && t2.KwValue("flying") == 2 && t2.KwValue("blast") == 2 && t2.KwValue("stealth") == 0 && t2.KwValue("flank") == 0 && TempCount(t2) == 2 && RecCount(t2, "flying", 1) == 1 && RecOk(t2, "flying", 1, 1) && RecCount(t2, "shuriken", 1) == 1 && RecCount(t2, "flank", 0) == 0,
            "edge.FlickerNoStealth.directTAU8.staticFlying1to2.timedRecordOnly.val1", "claimed=" + claimed2 + " fired=" + fired2 + " " + Rich(t2) + " | " + Temps(t2));
        R.Ok(ctx2.RandomNumbersIndex == ri2 && Exec == 1 && Steps == 3 && Buffed == 2 && Declined == 0 && Drift == 0 && CountLog(ctx2, ev2, "原子引擎[") == 4, "edge.FlickerNoStealth.directTAU8.counters.exec1_steps3_buffed2", Counters());
        EndAndPump(ctx2);
        R.Ok(Rich(t2) == before2 && t2.KwValue("flying") == 1 && t2.KwValue("blast") == 2 && t2.KwValue("shuriken") == 0 && TempCount(t2) == 0 && RecCount(t2, "flying", 1) == 0, "edge.FlickerNoStealth.directTAU8.endTurn.backToBaseline.staticFlying1Blast2Preserved", "before=[" + before2 + "] after=[" + Rich(t2) + "]");
        ResetMine();
    }

    static void EdgeFlickerStackTwice(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "67adbc7f7bce2bd4c8f6937fab3134e5";
        var ctx = Ctx(pool, SeedBase + 1002); var p0 = ctx.Players[0]; var card = Get(pool, id); var t = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); var other = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU4"));
        if (card == null || t == null || other == null) { R.Ok(false, "edge.FlickerStack.setup", "null"); return; }
        string otherBefore = Rich(other); int ri0 = ctx.RandomNumbersIndex; int placed; Kit k0 = Now();
        int c1 = PlayHand(ctx, card, t, out placed); Kit k1 = Now();
        bool first = c1 == RuleCodes.OK && t.KwValue("shuriken") == 1 && t.KwValue("flying") == 1 && t.KwValue("flank") == 1 && TempCount(t) == 2 && Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && DeltaOk(k0, k1, 1, 3, 3, 0);
        int c2 = PlayHand(ctx, card, t, out placed); Kit k2 = Now();
        R.Ok(first && c2 == RuleCodes.OK && t.KwValue("shuriken") == 2 && t.KwValue("flying") == 2 && t.KwValue("flank") == 2 && t.KwValue("stealth") == 1 && TempCount(t) == 4, "edge.FlickerStack.secondCastSameTurn.addsSecondLayerToAllThreeTraits", "first=" + first + " codes=" + c1 + "," + c2 + " " + Rich(t) + " | " + Temps(t));
        R.Ok(RecCount(t, "shuriken", 1) == 1 && RecOk(t, "shuriken", 1, 2) && RecCount(t, "flying", 1) == 1 && RecOk(t, "flying", 1, 2) && RecCount(t, "flank", 0) == 1 && RecOk(t, "flank", 0, 2) && CountKwTemps(t, "shuriken", 1, 0, false, id) == 2 && CountKwTemps(t, "flying", 1, 0, false, id) == 2,
            "edge.FlickerStack.sameTimingRecordsMergedValue2.twoTempBuffLayersEach", Rich(t));
        R.Ok(Rich(other) == otherBefore && ctx.RandomNumbersIndex == ri0 && DeltaOk(k1, k2, 1, 3, 3, 0) && Exec == 2 && Steps == 6 && Buffed == 6 && Declined == 0 && Drift == 0, "edge.FlickerStack.onlyChosenStacks.counters.exec2_steps6_buffed6.rngSame", Counters() + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
        EndAndPump(ctx);
        R.Ok(t.KwValue("shuriken") == 0 && t.KwValue("flying") == 0 && t.KwValue("flank") == 2 && TempCount(t) == 0 && RecCount(t, "shuriken", 1) == 0 && RecCount(t, "flying", 1) == 0 && RecCount(t, "flank", 0) == 1 && RecOk(t, "flank", 0, 2) && Exec == 2 && Steps == 6 && Buffed == 6,
            "edge.FlickerStack.endTurn.bothTempLayersRevertedFlank2PermanentRemains", Rich(t) + " | " + Temps(t));
        ResetMine();
    }

    static void EdgeFlickerNullRemnantSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string id = "67adbc7f7bce2bd4c8f6937fab3134e5";
        // (a) chosen=null：三行全空表，合法 0 目标
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1003); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, id);
            string before = Rich(h0) + " || " + Rich(h1); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 3 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(h0) + " || " + Rich(h1) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 4 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 3 && CountLog(ctx, ev0, "✗未生效") == 0,
                "edge.Flicker.nullChosen.threeEmptyRows.exec1_steps3_buffed0_declined1", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 8));
        }
        // (b) chosen 是残骸：ta30 两行点了名但 TbApplyTrait 对 buffType3 残骸拒收；ta90 includeRemnants=0 淘汰 ⇒ 0 生效 declined1，残骸原样
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1004); var card = Get(pool, id); var rem = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); rem.IsRemnant = true;
            string before = Rich(rem); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectTactic(ctx, 0, card, rem, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 3 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(rem) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 1 && CountLog(ctx, ev0, "生效 0/1 个目标") == 2 && CountLog(ctx, ev0, "✗未生效") == 2 && CountLog(ctx, ev0, "是残骸") == 2,
                "edge.Flicker.remnantChosen.ta30ListedButTbApplyTraitRejects.ta90Filtered.declined1", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 8));
        }
        // (c) Synapse 让路（战术口径；与 v4/v6/v7/v10 同）：chosen 带突触 ⇒ 直调 false / fired0 / 零计数零状态零 RNG，仅一条让路日志
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1005); var card = Get(pool, id); var chosen = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); chosen.AddKeyword(KeywordTable.Synapse, 1);
            string before = Rich(chosen); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectTactic(ctx, 0, card, chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(chosen) == before && chosen.KwValue("shuriken") == 0 && chosen.KwValue("flying") == 0 && chosen.KwValue("flank") == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && CountLog(ctx, ev0, "组合步骤 ") == 0,
                "edge.Flicker.synapseChosen.yieldsZeroCountsZeroState.noRng", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 4));
        }
        ResetMine();
    }

    static void EdgePathOnlyWarlord(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "1bfe0893592c9dd40bed8d68d5d2b516";
        var ctx = Ctx(pool, SeedBase + 1006); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, id);
        var foe = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "TAU4"));
        if (card == null || foe == null) { R.Ok(false, "edge.PathOnlyWarlord.setup", "null"); return; }
        string h0s = Rich(h0), h1s = Rich(h1), foes = Rich(foe); int ri0 = ctx.RandomNumbersIndex; int placed;
        int code = PlayHand(ctx, card, null, out placed);
        R.Ok(code == RuleCodes.OK && h0.KwValue("shuriken") == 1 && TempCount(h0) == 1 && CountKwTemps(h0, "shuriken", 1, 0, false, id) == 1 && RecCount(h0, "shuriken", 1) == 1 && RecOk(h0, "shuriken", 1, 1) && Rich(h1) == h1s && Rich(foe) == foes,
            "edge.PathOnlyWarlord.friendlyHeroAloneGetsShuriken1Eot.enemyWitnessUntouched", "H0=" + Rich(h0) + " H1=" + Rich(h1) + " FOE=" + Rich(foe));
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.PathOnlyWarlord.counters.exec1_steps1_buffed1.noRng", Counters());
        EndAndPump(ctx);
        R.Ok(Rich(h0) == h0s && TempCount(h0) == 0 && RecCount(h0, "shuriken", 1) == 0, "edge.PathOnlyWarlord.endTurn.heroBackToBaseline", Rich(h0));
        ResetMine();
    }

    static void EdgeGof64StackTwice(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "GOF64";
        var ctx = Ctx(pool, SeedBase + 1007); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var card = Get(pool, id); var eox = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TL27"));
        if (card == null || eox == null) { R.Ok(false, "edge.Gof64Stack.setup", "null"); return; }
        string h0s = Rich(h0), eoxs = Rich(eox); int ri0 = ctx.RandomNumbersIndex; int placed; Kit k0 = Now();
        int c1 = PlayHand(ctx, card, null, out placed); Kit k1 = Now();
        bool first = c1 == RuleCodes.OK && h0.KwValue("blast") == 3 && eox.KwValue("blast") == 8 && TempCount(h0) == 1 && TempCount(eox) == 1 && Exec == 1 && Steps == 1 && Buffed == 2 && DeltaOk(k0, k1, 1, 1, 2, 0);
        int c2 = PlayHand(ctx, card, null, out placed); Kit k2 = Now();
        R.Ok(first && c2 == RuleCodes.OK && h0.KwValue("blast") == 6 && eox.KwValue("blast") == 11 && TempCount(h0) == 2 && TempCount(eox) == 2 && CountKwTemps(h0, "blast", 3, 0, false, id) == 2 && CountKwTemps(eox, "blast", 3, 0, false, id) == 2,
            "edge.Gof64Stack.secondCastSameTurn.blast+6total.staticEox5to11.twoTempEach", "first=" + first + " H0=" + Rich(h0) + " || EOX=" + Rich(eox) + " | " + Temps(eox));
        R.Ok(RecCount(h0, "blast", 1) == 1 && RecOk(h0, "blast", 1, 6) && RecCount(eox, "blast", 1) == 1 && RecOk(eox, "blast", 1, 6) && RecCount(eox, "blast", 0) == 0, "edge.Gof64Stack.sameTimingRecordMergedValue6.staticBaseUntouched", Rich(eox));
        R.Ok(ctx.RandomNumbersIndex == ri0 && DeltaOk(k1, k2, 1, 1, 2, 0) && Exec == 2 && Steps == 2 && Buffed == 4 && Declined == 0 && Drift == 0, "edge.Gof64Stack.counters.exec2_steps2_buffed4.noRng", Counters());
        EndAndPump(ctx);
        R.Ok(Rich(h0) == h0s && Rich(eox) == eoxs && TempCount(h0) == 0 && TempCount(eox) == 0 && RecCount(h0, "blast", 1) == 0 && RecCount(eox, "blast", 1) == 0 && eox.KwValue("blast") == 5, "edge.Gof64Stack.endTurn.bothLayersRemoved.backToBaselineStaticEox5", "H0=" + Rich(h0) + " EOX=" + Rich(eox));
        ResetMine();
    }

    static void EdgeSau47NoMinionsAndSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string id = "SAU47";
        // (a) 敌方只有督军、没有部队：ta10 enemyUnits=1 includeMinions=1 ⇒ 合法 0 目标 Declined1；费用已付，不误伤督军/友方
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1008); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var fr = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU4")); var card = Get(pool, id);
            if (card == null || fr == null) { R.Ok(false, "edge.SauNoMinions.setup", "null"); return; }
            string before = Rich(h0) + " || " + Rich(h1) + " || " + Rich(fr); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed;
            int code = PlayHand(ctx, card, null, out placed);
            R.Ok(code == RuleCodes.OK && p0.Energy == 16 && Rich(h0) + " || " + Rich(h1) + " || " + Rich(fr) == before && ctx.RandomNumbersIndex == ri0, "edge.Sau47.noEnemyMinions.legalZeroTargets.costPaid.zeroState", "code=" + code + " energy=" + p0.Energy + " state=" + Rich(h0) + " " + Rich(h1));
            R.Ok(Exec == 1 && Steps == 1 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 2 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 1 && CountLog(ctx, ev0, "declined=1") == 1 && CountLog(ctx, ev0, "✗未生效") == 0,
                "edge.Sau47.noEnemyMinions.exec1_steps1_buffed0_declined1", Counters() + " " + Tail(ctx, ev0, 6));
        }
        // (b) 任一已解目标带 Synapse（此处敌方部队被夹具挂突触）⇒ 战术口径整卡让路：false 零计数零状态零 RNG，仅一条让路日志
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1009); var h1 = ctx.Players[1].Warlord; var card = Get(pool, id); var e1 = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62")); var e2 = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); e1.AddKeyword(KeywordTable.Synapse, 1);
            string before = Rich(e1) + " || " + Rich(e2) + " || " + Rich(h1); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(e1) + " || " + Rich(e2) + " || " + Rich(h1) == before && e1.KwValue("vulnerable") == 0 && e2.KwValue("vulnerable") == 0 && h1.KwValue("vulnerable") == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "目标表含突触（Synapse）单位 Dire Avenger") == 1 && CountLog(ctx, ev0, "组合步骤 ") == 0,
                "edge.Sau47.synapseOnResolvedTarget.yieldsBeforeAnyApply.zeroCounts.zeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 4));
        }
        ResetMine();
    }

    static void EdgeTau12StaticStealthAdditive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 目标 Drone 已带卡面静态 stealth（TAU10 Stealth Drone）→ 再获一层：KwValue 1→2、新挂一条 timing0 记录（原版 AddTrait 记录仍新建；纯存在词内部 1 层）。直调同一关键词入口（载体预置）。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1010); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); var drone = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU10"));
        if (carrier == null || drone == null) { R.Ok(false, "edge.Tau12Additive.setup", "null"); return; }
        R.Ok(drone.KwValue("stealth") == 1 && drone.KwValue("flying") == 1 && drone.KwValue("longrange") == 0 && carrier.KwValue("stealth") == 1 && drone.TraitEffects.Count == 0, "edge.Tau12Additive.baseline.TAU10staticStealthFlying", Rich(drone) + " || " + Rich(carrier));
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = DirectKeyword(ctx, carrier, "rally", null, out fired);
        R.Ok(claimed && fired == 1 && drone.KwValue("stealth") == 2 && drone.KwValue("flying") == 1 && carrier.KwValue("stealth") == 1 && carrier.TraitEffects.Count == 0 && TempCount(drone) == 0, "edge.Tau12Additive.alreadyStealthedDroneLayer1to2.permanentNoTempBuff", "fired=" + fired + " drone=" + Rich(drone) + " carrier=" + Rich(carrier));
        R.Ok(RecCount(drone, "stealth", 0) == 1 && RecOk(drone, "stealth", 0, 1) && drone.TraitEffects.Count == 1 && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 2,
            "edge.Tau12Additive.oneRecordVal1.tally.exec1_buffed1", Counters() + " " + Rich(drone));
        ResetMine();
    }

    static void EdgeTl27AdjacentFiltersAndNoAdjacent(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string id = "TL27";
        // (a) chosen 在敌方右翼贴督军格（idx0）：相邻 = 外邻 SW5 部队 ✓ + 内邻敌方督军 ✗（includeHero=0）⇒ chosen+SW5 各 +2；督军不动
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1011); var carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, id)); var chosen = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "AM12")); var outer = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); var h1 = ctx.Players[1].Warlord;
            if (carrier == null || chosen == null || outer == null) { R.Ok(false, "edge.Tl27WarlordNeighbour.setup", "null"); return; }
            string h1s = Rich(h1); string co = Rich(carrier); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectKeyword(ctx, carrier, "rally", chosen, out fired);
            R.Ok(claimed && fired == 2 && chosen.KwValue("vulnerable") == 2 && outer.KwValue("vulnerable") == 2 && h1.KwValue("vulnerable") == 0 && Rich(h1) == h1s && RecCount(chosen, "vulnerable", 0) == 1 && RecCount(outer, "vulnerable", 0) == 1 && RecCount(h1, "vulnerable", 0) == 0 && Rich(carrier) == co,
                "edge.Tl27.chosenInnerAdjacentOwnWarlordExcludedByIncludeHero0.outerMinionHit", "fired=" + fired + " chosen=" + Rich(chosen) + " outer=" + Rich(outer) + " H1=" + Rich(h1));
            R.Ok(ctx.RandomNumbersIndex == ri0 && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.Tl27.warlordNeighbour.counters.exec1_steps2_buffed2", Counters());
        }
        // (b) chosen 的相邻里有敌方残骸：includeRemnants=0 ⇒ 残骸被淘汰；另一侧正常部队命中；chosen 仍吃 row0 ⇒ fired2
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1012); var carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, id)); var inner = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62")); var chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "AM12")); var rem = Place(ctx, 1, BoardSlots.Right, 2, Get(pool, "TAU4")); rem.IsRemnant = true;
            if (carrier == null || inner == null || chosen == null || rem == null) { R.Ok(false, "edge.Tl27RemnantNeighbour.setup", "null"); return; }
            string rems = Rich(rem); int fired;
            bool claimed = DirectKeyword(ctx, carrier, "rally", chosen, out fired);
            R.Ok(claimed && fired == 2 && chosen.KwValue("vulnerable") == 2 && inner.KwValue("vulnerable") == 2 && rem.KwValue("vulnerable") == 0 && Rich(rem) == rems && RecCount(rem, "vulnerable", 0) == 0 && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0,
                "edge.Tl27.enemyRemnantNeighbourExcluded.otherAdjacentMinionAndChosenHit", "fired=" + fired + " chosen=" + Rich(chosen) + " inner=" + Rich(inner) + " rem=" + Rich(rem));
        }
        // (c) chosen 孤立无敌邻：row0 命中；row1 合法空表 ⇒ fired1/buffed1/declined0，steps仍2
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1013); var carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, id)); var chosen = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "AM12"));
            if (carrier == null || chosen == null) { R.Ok(false, "edge.Tl27Lone.setup", "null"); return; }
            int ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectKeyword(ctx, carrier, "rally", chosen, out fired);
            R.Ok(claimed && fired == 1 && chosen.KwValue("vulnerable") == 2 && RecCount(chosen, "vulnerable", 0) == 1 && RecOk(chosen, "vulnerable", 0, 2) && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 1 && CountLog(ctx, ev0, "✗未生效") == 0,
                "edge.Tl27.loneChosen.row0Hit.row1LegalEmpty.steps2_buffed1_declined0", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 6));
        }
        // (d) chosen=null：两行皆空（ta30 null 空表；ta110 targetCard null 不建相邻池）⇒ exec1 steps2 buffed0 declined1 fired0
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1014); var carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, id)); var bystander = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "AM12"));
            if (carrier == null || bystander == null) { R.Ok(false, "edge.Tl27Null.setup", "null"); return; }
            string before = Rich(carrier) + " || " + Rich(bystander); int ev0 = ctx.Events.Count; int fired;
            bool claimed = DirectKeyword(ctx, carrier, "rally", null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Rich(carrier) + " || " + Rich(bystander) == before && bystander.KwValue("vulnerable") == 0 && CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 2 && CountLog(ctx, ev0, "declined=1") == 1,
                "edge.Tl27.nullChosen.bothRowsEmpty.exec1_steps2_buffed0_declined1", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        ResetMine();
    }

    static void EdgeTl27RepeatStack(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 同一 chosen 连续两次 Rally：vulnerable 永久层 2→4；同 trait 同 timing0 记录合并 TraitValue=4；无 TempBuff
        ResetMine();
        const string id = "TL27";
        var ctx = Ctx(pool, SeedBase + 1015); var carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, id)); var chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "AM12")); var inner = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62"));
        if (carrier == null || chosen == null || inner == null) { R.Ok(false, "edge.Tl27Repeat.setup", "null"); return; }
        int ri0 = ctx.RandomNumbersIndex; int f1, f2;
        bool c1 = DirectKeyword(ctx, carrier, "rally", chosen, out f1); Kit k1 = Now();
        bool c2 = DirectKeyword(ctx, carrier, "rally", chosen, out f2); Kit k2 = Now();
        R.Ok(c1 && c2 && f1 == 2 && f2 == 2 && chosen.KwValue("vulnerable") == 4 && inner.KwValue("vulnerable") == 4 && RecCount(chosen, "vulnerable", 0) == 1 && RecOk(chosen, "vulnerable", 0, 4) && RecCount(inner, "vulnerable", 0) == 1 && RecOk(inner, "vulnerable", 0, 4) && TempCount(chosen) == 0 && TempCount(inner) == 0,
            "edge.Tl27Repeat.secondRallyStacksPermanent.vulnerable2to4.mergedRecordValue4.noTempBuff", "fired=" + f1 + "," + f2 + " chosen=" + Rich(chosen) + " inner=" + Rich(inner));
        R.Ok(DeltaOk(k1, k2, 1, 2, 2, 0) && Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.Tl27Repeat.counters.exec2_steps4_buffed4.noRng", Counters() + " delta2[" + KitDelta(k1, k2) + "]");
        ResetMine();
    }


    // ==================================================================================================
    //  NEG：错入口 / 邻形不认领
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1901); var h0 = ctx.Players[0].Warlord; var chosen = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        string before = Rich(h0) + " || " + Rich(chosen);
        // (a) 四张战术卡走关键词入口（含 "rally" 与旧绑定词）：一律 false fired0 零计数零状态零日志零 RNG
        string[] kws = { "rally", "regiment", "penitence", "ecstasy", "ambush" };
        for (int k = 0; k < 4; k++)
        {
            int kk = new[] { KPath, KFlicker, KGoF, KSau }[k]; string id = ExpectedIds[kk]; var card = Get(pool, id);
            bool any = false; int sum = 0; var fake = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; fake.SetOwnerSeat(0);
            for (int w = 0; w < kws.Length; w++) { int f; if (DirectKeyword(ctx, fake, kws[w], chosen, out f)) any = true; sum += f; }
            R.Ok(card != null && !any && sum == 0 && ZeroCounts() && Rich(h0) + " || " + Rich(chosen) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                "neg.keywordEntry.v13TacticNotClaimed." + id, "any=" + any + " fired=" + sum + " " + Counters());
        }
        // (b) 两张部队 Rally 卡走战术正文入口 / 错关键词 / 孤儿载体：false fired0 零计数零状态零日志零 RNG
        for (int k = 0; k < 2; k++)
        {
            string id = k == 0 ? "TAU12" : "TL27"; var card = Get(pool, id); int firedT;
            bool claimedT = DirectTactic(ctx, 0, card, chosen, out firedT);
            R.Ok(card != null && !claimedT && firedT == 0 && ZeroCounts() && Rich(h0) + " || " + Rich(chosen) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                "neg.tacticEntry.rejectsRallyUnit." + id, "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
            var carrier = Place(ctx, 0, BoardSlots.Left, 0, card); string withCarrier = Rich(carrier);
            string[] wrong = { "regiment", "ambush", "penitence", "ecstasy", "taunt" };
            bool any = false; int sum = 0;
            for (int w = 0; w < wrong.Length; w++) { int f; if (DirectKeyword(ctx, carrier, wrong[w], null, out f)) any = true; sum += f; }
            var orphan = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; int orphanFired = 0; bool orphanOwned = DirectKeyword(ctx, orphan, "rally", null, out orphanFired);
            R.Ok(!any && sum == 0 && !orphanOwned && orphanFired == 0 && ZeroCounts() && Rich(carrier) == withCarrier && Rich(h0) + " || " + Rich(chosen) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                "neg.keywordEntry.rallyUnit.wrongKeywordsAndOrphanCarrierRejected." + id, "any=" + any + " orphan=" + orphanOwned + "/" + orphanFired + " " + Counters());
            R.Ok(RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(card) && !RuleCore.StructuredAtomOwnsKeywordForTest(card, "rally"), "neg.ownPredicateSplit.v13OwnsUnitOldBindingPredicateFalse." + id, "v13=true old=false");
        }
        // (c) owner 非法（2 / -1）：战术直调 false 零计数零状态零日志零 RNG
        int[] badOwners = { 2, -1 };
        for (int i = 0; i < badOwners.Length; i++)
        {
            int firedBad; bool claimedBad = DirectTactic(ctx, badOwners[i], Get(pool, "GOF64"), chosen, out firedBad);
            R.Ok(!claimedBad && firedBad == 0 && ZeroCounts() && Rich(h0) + " || " + Rich(chosen) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.invalidOwner" + badOwners[i] + ".rejected", "claimed=" + claimedBad + " fired=" + firedBad + " " + Counters());
        }
        // (d) null 入参：只读门安全
        R.Ok(!RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(null) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(null)) && !DirectTactic(ctx, 0, null, chosen, out _) && !DirectKeyword(ctx, null, "rally", null, out _) && ZeroCounts(), "neg.nullInputs.safeFalse", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：运行期投影漂移（Drift+1 整卡回落 → 还原后重新认领）
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);

    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo LevelDictField = typeof(CardDef).GetField("_abilityLevelCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ActingDictField = typeof(CardDef).GetField("_abilityActingCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);

    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int ab, int lg)
    {
        var bs = CardDatabase.AbilityBuffsOf(c);
        if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Ab == ab && bs[i].Lg == lg && !bs[i].IsHandBuff) return bs[i];
        return null;
    }
    static RuntimeMut RM_Targeted(int v)
    {
        return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); };
    }
    static RuntimeMut RM_Index(int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
    }
    static RuntimeMut RM_BuffInt(int ab, int lg, string field, int v)
    {
        return c => { var b = BuffOf(c, ab, lg); if (b == null) throw new InvalidOperationException("buff row missing " + ab + "/" + lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v)
    {
        return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v)
    {
        return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); };
    }
    static RuntimeMut RM_SummonInt(int ab, int lg, string field, int v)
    {
        return c => { var s = c.AbilitySummonAt(ab, lg); if (s == null) throw new InvalidOperationException("summon row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_SummonIds(int ab, int lg, string[] v)
    {
        return c => { var s = c.AbilitySummonAt(ab, lg); if (s == null) throw new InvalidOperationException("summon row missing " + ab + "/" + lg); var old = s.UnitsToSummon; s.UnitsToSummon = v; return () => s.UnitsToSummon = old; };
    }
    static RuntimeMut RM_CondChange()
    {
        return c =>
        {
            if (ConditionsField == null) throw new InvalidOperationException("_conditions not found");
            var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c);
            if (list.Count > 0)
            {
                var old = list[0];
                list[0] = new CardDef.ConditionSpec { Ability = old.Ability, Logic = old.Logic, Role = old.Role, Condition = old.Condition + 1, Name = old.Name, Exclude = old.Exclude, CountOption = old.CountOption, StatOption = old.StatOption, ReferenceValue = old.ReferenceValue };
                return () => list[0] = old;
            }
            list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 });
            return () => list.RemoveAt(list.Count - 1);
        };
    }
    static RuntimeMut RM_LevelInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)LevelDictField.GetValue(c); var old = d.ContainsKey(0) ? d[0] : null; d[0] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => { if (old != null) d[0] = old; else d.Remove(0); }; };
    }
    static RuntimeMut RM_ActingInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)ActingDictField.GetValue(c); var old = d.ContainsKey(0) ? d[0] : null; d[0] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => { if (old != null) d[0] = old; else d.Remove(0); }; };
    }
    static RuntimeMut RM_HealInject(int ab, int lg)
    {
        return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, new[] { new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 1, Max = 1, ValueOptions = 0 } }); return () => HealsField.SetValue(c, old); };
    }
    static RuntimeMut RM_ManaInject(int ab, int lg)
    {
        return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); };
    }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows)
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = rows;
            return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); };
        };
    }

    /// <summary>漂移夹具：按卡型摆出合法载体/目标/邻域；返回可逐字比较的状态签名。</summary>
    static string Witness(BattleContext ctx, List<CardDef> pool, string id, out UnitState carrier, out UnitState chosen)
    {
        carrier = null; chosen = null;
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        if (id == "TAU12")
        {
            carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); var d = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "TAU4"));
            return Rich(carrier) + " || " + Rich(d) + " || " + Rich(h0) + " || " + Rich(h1);
        }
        if (id == "TL27")
        {
            carrier = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, "TL27")); var e0 = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62")); chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "AM12")); var e2 = Place(ctx, 1, BoardSlots.Right, 2, Get(pool, "SW5"));
            return Rich(carrier) + " || " + Rich(e0) + " || " + Rich(chosen) + " || " + Rich(e2) + " || " + Rich(h0) + " || " + Rich(h1);
        }
        var fr = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, "TAU12")); var foe = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "ASH62"));
        if (id == "67adbc7f7bce2bd4c8f6937fab3134e5") chosen = fr;
        return Rich(fr) + " || " + Rich(foe) + " || " + Rich(h0) + " || " + Rich(h1);
    }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var card = Get(pool, id); UnitState carrier, chosen; string before = Witness(ctx, pool, id, out carrier, out chosen);
        if (card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        bool isUnitLane = ExpectedCardType[Array.IndexOf(ExpectedIds, id)] == 0;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; bool claimed = false; int fired = 0; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = isUnitLane ? DirectKeyword(ctx, carrier, "rally", chosen, out fired) : DirectTactic(ctx, 0, card, chosen, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        var ctx2 = Ctx(pool, seed); UnitState c2, ch2; string after = Witness(ctx2, pool, id, out c2, out ch2);
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(card);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 2000;
        var cases = new List<KeyValuePair<string, RuntimeMut>>();
        Action<string, RuntimeMut> add = (name, mut) => cases.Add(new KeyValuePair<string, RuntimeMut>(name, mut));
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k]; int ab = k == KTau ? 1 : 0;
            int[] owned = ExpectedOwnedLogic(k);
            // 整卡头
            add(id + "_targetedFlip", RM_Targeted(1 - ExpectedTargeted[k]));
            // 整卡 TriggerAbilityIndices[0] 逐字段（TAU12 第一行是既有 Talent ab0/tr46/ca100：整卡向量同样钉住）
            add(id + "_index0_CaPlus1", RM_Index(0, "Ca", 30 + 1));
            add(id + "_index0_TriggerPlus1", RM_Index(0, "Trigger", ExpectedTriggerSig[k][0].Split(':')[2] == "46" ? 47 : 1));
            add(id + "_index0_TriggerValue0to1", RM_Index(0, "TriggerValue", 1));
            add(id + "_index0_PaPlus1", RM_Index(0, "Pa", 1));
            add(id + "_index0_AbFlip", RM_Index(0, "Ab", 1));
            for (int j = 0; j < n; j++)
            {
                int lg = owned[j]; string tag = id + "_ab" + ab + "lg" + lg;
                int ta = ExpectedTaOf(k, j);
                add(tag + "_critTaTo" + (ta == 30 ? 10 : 30), RM_Crit(ab, lg, "TargetsAffected", ta == 30 ? 10 : 30));
                add(tag + "_critFriendlyFlip", RM_Crit(ab, lg, "FriendlyUnits", j >= 0 && ExpectedShapeHasFriendly(k, j) ? 0 : 1));
                add(tag + "_critEnemyPlus1", RM_Crit(ab, lg, "EnemyUnits", ExpectedShapeHasEnemy(k, j) ? 2 : 1));
                add(tag + "_critIncludeHeroFlip", RM_Crit(ab, lg, "IncludeHero", ExpectedShapeHasHero(k, j) ? 0 : 1));
                add(tag + "_critIncludeMinionsFlip", RM_Crit(ab, lg, "IncludeMinions", ExpectedShapeHasMinions(k, j) ? 0 : 1));
                add(tag + "_critKeywordFilterPlus1", RM_Crit(ab, lg, "KeywordFilter", ExpectedShapeHasKw(k, j) ? 31 : 5));
                add(tag + "_critTraitsFilterPlus1", RM_Crit(ab, lg, "TraitsFilter", ExpectedShapeHasTrait(k, j) ? 71 : 70));
                add(tag + "_critMaxTargetsPlus1", RM_Crit(ab, lg, "MaxTargets", 1));
                add(tag + "_critExcludeTrait1", RM_Crit(ab, lg, "ExcludeTrait", 1));
                add(tag + "_critIncludeRemnants1", RM_Crit(ab, lg, "IncludeRemnants", 1));
                add(tag + "_critIncludeSelf1", RM_Crit(ab, lg, "IncludeSelf", 1));
                add(tag + "_critPlayerTurnTo1", RM_Crit(ab, lg, "PlayerTurn", 1));
                add(tag + "_buffType3to1", RM_BuffInt(ab, lg, "BuffType", 1));
                add(tag + "_buffTraitPlus1", RM_BuffInt(ab, lg, "Trait", ExpectedTraitNumber[k][j] + 1));
                add(tag + "_buffTraitValuePlus1", RM_BuffInt(ab, lg, "TraitValue", ExpectedTraitValue[k][j] + 1));
                add(tag + "_buffUntilEndFlip", RM_BuffInt(ab, lg, "UntilEndOfTurn", ExpectedExpiry[k][j] == 1 ? 0 : 1));
                add(tag + "_buffUntilPts1", RM_BuffInt(ab, lg, "UntilPlayerTurnStart", 1));
                add(tag + "_buffUntilEnemy1", RM_BuffInt(ab, lg, "UntilEnemyTurnStart", 1));
                add(tag + "_buffUntilFollowing1", RM_BuffInt(ab, lg, "UntilFollowingPlayerTurnStart", 1));
                add(tag + "_buffUntilNextAttack1", RM_BuffInt(ab, lg, "UntilNextAttack", 1));
                add(tag + "_buffExtrinsic1", RM_BuffInt(ab, lg, "Extrinsic", 1));
                add(tag + "_buffExtrinsicVariable1", RM_BuffInt(ab, lg, "ExtrinsicVariable", 1));
                add(tag + "_buffDoNotStack1", RM_BuffInt(ab, lg, "DoNotStack", 1));
                add(tag + "_buffPermanentBuff1", RM_BuffInt(ab, lg, "PermanentBuff", 1));
                add(tag + "_buffMeleePlus1", RM_BuffInt(ab, lg, "MeleeAttackChange", 1));
                add(tag + "_buffRangePlus1", RM_BuffInt(ab, lg, "RangeAttackChange", 1));
                add(tag + "_buffArmourPlus1", RM_BuffInt(ab, lg, "ArmourChange", 1));
                add(tag + "_buffHealthPlus1", RM_BuffInt(ab, lg, "HealthChange", 1));
                add(tag + "_buffCostChange1", RM_BuffInt(ab, lg, "CostChange", 1));
                add(tag + "_buffRandomValueChange1", RM_BuffInt(ab, lg, "RandomValueChange", 1));
                add(tag + "_buffNewRace3", RM_BuffInt(ab, lg, "NewRace", 3));
                add(tag + "_critPlayerTurnMinus2", RM_Crit(ab, lg, "PlayerTurn", -2));
            }
            // 未认领兄弟行（SAU47 lg1 ca3 dormant buff / TAU12 ab0 talent）同样被整卡投影钉住
            if (k == KSau) { add("SAU47_siblingLg1_melee2to3", RM_BuffInt(0, 1, "MeleeAttackChange", 3)); add("SAU47_siblingLg1_buffType3to1", RM_BuffInt(0, 1, "BuffType", 1)); }
            if (k == KTau) { add("TAU12_talentAb0_Ca100to101", RM_Index(0, "Ca", 101)); add("TAU12_talentAb0_Trigger46to47", RM_Index(0, "Trigger", 47)); }
            // damage 休眠投影（全 truth 行）
            if (k == KFlicker) { add("Flicker_dmg00_min1to2", RM_Dmg(0, 0, "Min", 2)); add("Flicker_dmg00_vo90to91", RM_Dmg(0, 0, "ValueOptions", 91)); add("Flicker_dmg01_type5to6", RM_Dmg(0, 1, "Type", 6)); add("Flicker_dmg02_max3to4", RM_Dmg(0, 2, "Max", 4)); }
            else if (k == KPath) { add("Path_dmg00_min2to3", RM_Dmg(0, 0, "Min", 3)); add("Path_dmg00_type5to0", RM_Dmg(0, 0, "Type", 0)); add("Path_dmg00_max4to5", RM_Dmg(0, 0, "Max", 5)); }
            else if (k == KGoF) { add("GOF64_dmg00_type5to0", RM_Dmg(0, 0, "Type", 0)); add("GOF64_dmg00_max0to1", RM_Dmg(0, 0, "Max", 1)); add("GOF64_dmg00_min0to1", RM_Dmg(0, 0, "Min", 1)); }
            else if (k == KSau) { add("SAU47_dmg00_min0to1", RM_Dmg(0, 0, "Min", 1)); add("SAU47_dmg01_max0to1", RM_Dmg(0, 1, "Max", 1)); }
            else if (k == KTau) { add("TAU12_rallyDmg10_min0to1", RM_Dmg(1, 0, "Min", 1)); add("TAU12_talentDmg00_type0to5", RM_Dmg(0, 0, "Type", 5)); }
            else if (k == KTl) { add("TL27_dmg00_min0to1", RM_Dmg(0, 0, "Min", 1)); add("TL27_dmg01_max0to2", RM_Dmg(0, 1, "Max", 2)); }
            // summon 休眠投影
            if (k == KTau) { add("TAU12_rallySummon_isForEnemy1", RM_SummonInt(1, 0, "IsForEnemy", 1)); add("TAU12_rallySummon_all1", RM_SummonInt(1, 0, "SummonAllTargets", 1)); add("TAU12_rallySummon_idsNull", RM_SummonIds(1, 0, null)); add("TAU12_talentSummon_idsOther", RM_SummonIds(0, 0, new[] { "x" })); }
            else if (k == KSau) { add("SAU47_summon00_idsInject", RM_SummonIds(0, 0, new[] { "x" })); }
            else { int lg0 = 0; add(id + "_summon_isForEnemy1", RM_SummonInt(ab, lg0, "IsForEnemy", 1)); add(id + "_summon_idsInject", RM_SummonIds(ab, lg0, new[] { "x" })); }
            // unitConditions（隐藏卡真实条件被改 / 无卡被加）
            add(id + "_conditionsMutated", RM_CondChange());
            // acting/level criteria / heal / mana 列注入
            add(id + "_levelCriteriaInject", RM_LevelInject());
            add(id + "_actingCriteriaInject", RM_ActingInject());
            add(id + "_healInject", RM_HealInject(ab, owned[0]));
            add(id + "_manaInject", RM_ManaInject(ab, owned[0]));
            // buffs 表整体替换：空表（丢行）/ 追加重复行（多行）
            add(id + "_buffRowsEmpty", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
            var orig = CardDatabase.AbilityBuffsOf(Get(pool, id)); var dup = new List<CardDatabase.AbilityBuffSpec>(); if (orig != null) for (int q = 0; q < orig.Count; q++) dup.Add(orig[q]); if (orig != null && orig.Count > 0) dup.Add(orig[0]);
            add(id + "_buffRowsExtra", RM_BuffMapReplace(dup.ToArray()));
        }
        for (int i = 0; i < cases.Count; i++)
        {
            string nm = cases[i].Key; string id = nm.Substring(0, nm.IndexOf('_'));
            if (nm.StartsWith("Flicker_", StringComparison.Ordinal)) id = "67adbc7f7bce2bd4c8f6937fab3134e5";
            else if (nm.StartsWith("Path_", StringComparison.Ordinal)) id = "1bfe0893592c9dd40bed8d68d5d2b516";
            else if (nm.StartsWith("GOF64_", StringComparison.Ordinal)) id = "GOF64";
            else if (nm.StartsWith("TAU12_", StringComparison.Ordinal)) id = "TAU12";
            RuntimeDriftCase(R, pool, s++, nm, id, cases[i].Value);
        }
        ResetMine();
    }
    static int[] ExpectedOwnedLogic(int k)
    {
        switch (k)
        {
            case KPath: return new[] { 0 };
            case KFlicker: return new[] { 0, 1, 2 };
            case KGoF: return new[] { 0 };
            case KSau: return new[] { 0 };
            case KTau: return new[] { 0 };
            default: return new[] { 0, 1 };
        }
    }
    static int ExpectedTaOf(int k, int j) { return ExpectedShapes[k][j].StartsWith("ta30", StringComparison.Ordinal) ? 30 : ExpectedShapes[k][j].StartsWith("ta10", StringComparison.Ordinal) ? 10 : ExpectedShapes[k][j].StartsWith("ta90", StringComparison.Ordinal) ? 90 : ExpectedShapes[k][j].StartsWith("ta100", StringComparison.Ordinal) ? 100 : 110; }
    static bool ExpectedShapeHasFriendly(int k, int j) { return (k == KFlicker && j < 2) || ExpectedShapes[k][j].Contains("_friendly"); }
    static bool ExpectedShapeHasEnemy(int k, int j) { return ExpectedShapes[k][j].Contains("_enemy"); }
    static bool ExpectedShapeHasHero(int k, int j) { return (k == KFlicker && j < 2) || ExpectedShapes[k][j].Contains("_hero"); }
    static bool ExpectedShapeHasMinions(int k, int j) { return (k == KFlicker && j < 2) || ExpectedShapes[k][j].Contains("_minions"); }
    static bool ExpectedShapeHasKw(int k, int j) { return ExpectedShapes[k][j].Contains("_kw"); }
    static bool ExpectedShapeHasTrait(int k, int j) { return ExpectedShapes[k][j].Contains("_trait"); }

    // ==================================================================================================
    //  NEG：truth 漂移（静默 false 零计数零 Drift → 还原重新认领）
    // ==================================================================================================
    // 会话515 最小原位适配（buffothers3 扩面帧，Order=6）：GOF64 Pyromaniaks 的下列 3 个 truth 变异后，v13 事实表仍恰拒（旧计数全零、快照空、还原后重新认领），
    // 但变异真值是合法 BuffOthers3 bt3 addTrait(350 blast)+3 EOT 形（fm 0→1 恒等；同行休眠 heal/manaBuff 为原版 ca30 bt3 不读残键，只入闸不施放）⇒ 新帧整卡正当认领并真结算。
    // 原「整卡拒绝零状态」过时；改为钉新实际归属＋真实施放（己方督军与 Darkstrider 各 blast+3 本回合、静态关键词保留、敌方与休眠 heal/mana 不生效），条数/断言数不变。其余变异仍走原负例。
    static bool BuffOthers3AcceptsMutatedTruth(string name)
    {
        // 会话516 范围更新（buffothers3b 扩面）：隐藏旧 atom-lane 卡 Flickerjump 67adbc7f… 的三行（lg0 shuriken1120 tv1 EOT / lg1 flying390 tv0 EOT / lg2 flank460 tv0 永久）
        // 在 truth 变异态下：旧 v13 事实表仍恰拒（零计数、快照空、还原后重新认领），但变异真值均为合法 ca30 bt3 增益形——
        //   ① 任一 lg.furtherMultiplier 0→1：bt3 恒等 ×1 允许，语义不变；② 任一 lg 注入休眠 heal{1..1}；③ 任一 lg 注入休眠 manaBuff+1 —— 后者二者是原版 ca30 bt3 不读的休眠残键，只入闸不施加。
        // 故新帧 BuffOthers3 整卡正当认领三行并真结算到 chosen=TAU12 Darkstrider；真池原值仍由旧 lane 认领，kernelDrift 仍 2。
        if (name == "GOF64_ab0lg0_furtherMultiplier0to1" || name == "GOF64_ab0lg0_healAdded" || name == "GOF64_ab0lg0_manaBuffAdded") return true;
        const string flickerPrefix = "67adbc7f7bce2bd4c8f6937fab3134e5_ab0lg";
        if (!name.StartsWith(flickerPrefix, StringComparison.Ordinal)) return false;
        return name.EndsWith("_furtherMultiplier0to1", StringComparison.Ordinal) || name.EndsWith("_healAdded", StringComparison.Ordinal) || name.EndsWith("_manaBuffAdded", StringComparison.Ordinal);
    }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMut mutate)
    {
        ResetMine(); RuleCore.ResetStructuredBuffOthers3ForTest();
        var ctx = Ctx(pool, seed); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); UnitState carrier, chosen; string before = Witness(ctx, pool, id, out carrier, out chosen);
        if (card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "missing " + id); return; }
        bool isUnitLane = id == "TAU12" || id == "TL27";
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; bool claimed = false; int fired = 0; int snapLen = -2; string err = null; Action undo = null;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = isUnitLane ? DirectKeyword(ctx, carrier, "rally", chosen, out fired) : DirectTactic(ctx, 0, card, chosen, out fired);
            snapLen = RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        var ctx2 = Ctx(pool, seed); UnitState c2, ch2; string after = Witness(ctx2, pool, id, out c2, out ch2);
        if (BuffOthers3AcceptsMutatedTruth(name))
        {
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; UnitState fr = null; var frList = ctx.Players[0].Board;
            for (int bi = 0; bi < frList.Length; bi++) { var u = frList[bi]; if (u != null && !object.ReferenceEquals(u, h0)) { fr = u; break; } }
            bool isFlicker = id == "67adbc7f7bce2bd4c8f6937fab3134e5";
            int expSteps = isFlicker ? 3 : 1, expHits = isFlicker ? 3 : 2, expTraitHits = isFlicker ? 3 : 2, expFired = isFlicker ? 3 : 2;
            bool b3 = RuleCore.StructuredBuffOthers3RunsForTest == 1 && RuleCore.StructuredBuffOthers3StepsForTest == expSteps && RuleCore.StructuredBuffOthers3HitsForTest == expHits && RuleCore.StructuredBuffOthers3DeclinedForTest == 0 && RuleCore.StructuredBuffOthers3DriftRejectsForTest == 0 && RuleCore.StructuredBuffOthers3StatHitsForTest == 0 && RuleCore.StructuredBuffOthers3TraitHitsForTest == expTraitHits;
            string appliedWhy; bool applied;
            if (isFlicker)
            {
                // 会话516 实测（9 个变异收尾态一致）：chosen=TAU12 Darkstrider 2/4/0/3 血不变；得 shuriken=1 + flying=1（各一条 EOT 限时 TempBuff、TraitRec 非空）与 flank=1（永久记录）；静态关键词 stealth/rally/talent 保留；两督军与敌方 ASH62 Dire Avenger 原样。休眠 heal/manaBuff 不入状态。
                bool frOk = chosen != null && chosen.Card != null && chosen.Card.Id == "TAU12"
                    && chosen.Attack == 2 && chosen.RangedAttack == 4 && chosen.Armor == 0 && chosen.Health == 3 && chosen.MaxHealth == 3 && chosen.IsAlive
                    && chosen.KwValue("stealth") == 1 && chosen.KwValue("rally") == 1 && chosen.KwValue("talent") == 1
                    && chosen.KwValue("shuriken") == 1 && chosen.KwValue("flying") == 1 && chosen.KwValue("flank") == 1
                    && TempCount(chosen) == 2 && RecOk(chosen, "shuriken", 1, 1) && RecOk(chosen, "flying", 1, 1) && RecOk(chosen, "flank", 0, 1) && RecCount(chosen, "shuriken", 1) == 1 && RecCount(chosen, "flying", 1) == 1 && RecCount(chosen, "flank", 0) == 1;
                bool heroesOk = h0 != null && h1 != null && h0.Attack == 0 && h0.RangedAttack == 0 && h0.Armor == 0 && h0.Health == 34 && h0.MaxHealth == 40 && TempCount(h0) == 0
                    && h1.Attack == 0 && h1.RangedAttack == 0 && h1.Armor == 0 && h1.Health == 30 && h1.MaxHealth == 40 && TempCount(h1) == 0;
                applied = frOk && heroesOk; appliedWhy = "applied=" + applied + " frOk=" + frOk + " heroesOk=" + heroesOk;
            }
            else
            {
                applied = h0 != null && h1 != null && fr != null && fr.Card != null && fr.Card.Id == "TAU12"
                    && h0.KwValue("blast") == 3 && TempCount(h0) == 1 && RecOk(h0, "blast", 1, 3) && h1.KwValue("blast") == 0 && TempCount(h1) == 0
                    && fr.KwValue("blast") == 3 && TempCount(fr) == 1 && RecOk(fr, "blast", 1, 3) && fr.KwValue("stealth") == 1 && fr.KwValue("rally") == 1 && fr.KwValue("talent") == 1;
                appliedWhy = "applied=" + applied;
            }
            string label = isFlicker
                ? "neg.truthDrift." + name + ".nowWholeCardAttributedToBuffOthers3NewFrame.flickerjumpShuriken1Flying1EotFlank1PermAppliedToDarkstrider.dormantHealManaInert.v13ZeroCounters"
                : "neg.truthDrift." + name + ".nowWholeCardAttributedToBuffOthers3NewFrame.blast3EotAppliedToFriendlyHeroAndMinion.dormantHealManaInert.v13ZeroCounters";
            R.Ok(err == null && claimed && fired == expFired && ZeroCounts() && snapLen == 0 && b3 && applied && after == before && ctx.RandomNumbersIndex == ri0, label,
                "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters() + " B3[runs=" + RuleCore.StructuredBuffOthers3RunsForTest + " steps=" + RuleCore.StructuredBuffOthers3StepsForTest + " hits=" + RuleCore.StructuredBuffOthers3HitsForTest + " declined=" + RuleCore.StructuredBuffOthers3DeclinedForTest + " drift=" + RuleCore.StructuredBuffOthers3DriftRejectsForTest + " stat=" + RuleCore.StructuredBuffOthers3StatHitsForTest + " trait=" + RuleCore.StructuredBuffOthers3TraitHitsForTest + "] " + appliedWhy + " tempChosen=" + TempCount(chosen) + " CHOSEN[" + (chosen == null ? "null" : Rich(chosen)) + "] H0 " + (h0 == null ? "null" : Temps(h0)) + " || FR " + (fr == null ? "null" : Rich(fr)));
        }
        else
        {
            R.Ok(err == null && !claimed && fired == 0 && ZeroCounts() && snapLen == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                "neg.truthDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " after=" + after));
        }
        bool restored = RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(card);
        R.Ok(restored && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static FieldInfo TruthField(Type t, string name)
    {
        var fi = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (fi == null) throw new MissingFieldException(t.Name, name);
        return fi;
    }
    static TruthMut TM_Top(Type t, string field, int v)
    {
        return tc => { var fi = TruthField(t, field); int old = (int)fi.GetValue(tc); fi.SetValue(tc, v); return () => fi.SetValue(tc, old); };
    }
    static TruthMut TM_Abl(int ai, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.AbilityDto), field); var ab = tc.abilities[ai]; int old = (int)fi.GetValue(ab); fi.SetValue(ab, v); return () => fi.SetValue(ab, old); };
    }
    static TruthMut TM_LgInt(int ai, int li, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.LogicDto), field); var lg = tc.abilities[ai].logic[li]; int old = (int)fi.GetValue(lg); fi.SetValue(lg, v); return () => fi.SetValue(lg, old); };
    }
    static TruthMut TM_BuffInt(int ai, int li, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[ai].logic[li].buff; int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static TruthMut TM_CritInt(int ai, int li, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.CriteriaDto), field); var c = tc.abilities[ai].logic[li].targetCriteria; int old = (int)fi.GetValue(c); fi.SetValue(c, v); return () => fi.SetValue(c, old); };
    }
    static TruthMut TM_BuffStr(int ai, int li, string field, string v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[ai].logic[li].buff; string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static TruthMut TM_LgObj<T>(int ai, int li, string field, T fresh) where T : class
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.LogicDto), field); var lg = tc.abilities[ai].logic[li]; var old = fi.GetValue(lg); fi.SetValue(lg, fresh); return () => fi.SetValue(lg, old); };
    }
    static TruthMut TM_AblObj<T>(int ai, string field, T fresh) where T : class
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.AbilityDto), field); var ab = tc.abilities[ai]; var old = fi.GetValue(ab); fi.SetValue(ab, fresh); return () => fi.SetValue(ab, old); };
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (0) OwnerDriftMatrix：对六卡 truth abilities 树全部数值/字符串叶子逐叶突变 → v13 必须全部拒认（静默、零 Drift）
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var card = Get(pool, id); ResetMine();
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(card); }, delegate(string path) { RuleCore.ResetStructuredAtomForTest(); });
            R.Ok(bad.Count == 0 && ZeroCounts(), "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
            R.Ok(RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(card) && ZeroCounts(), "neg.truthMatrix." + id + ".restoredOwnsZeroCounts", Counters());
        }
        ResetMine();
        int s = SeedBase + 3000;
        var cases = new List<KeyValuePair<string, TruthMut>>();
        Action<string, TruthMut> add = (name, mut) => cases.Add(new KeyValuePair<string, TruthMut>(name, mut));
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k]; int ai = k == KTau ? 1 : 0; int[] owned = ExpectedOwnedLogic(k);
            // 卡级 / 整卡结构
            add(id + "_targetedFlip", tc => { int old = tc.targeted; tc.targeted = 1 - old; return () => tc.targeted = old; });
            add(id + "_hasActiveAbility0to1", TM_Top(typeof(CardAbilitiesTruth.CardDto), "hasActiveAbility", 1));
            add(id + "_hasAlternativeAbility0to1", TM_Top(typeof(CardAbilitiesTruth.CardDto), "hasAlternativeAbility", 1));
            add(id + "_cardTypeFlip", tc => { int old = tc.cardType; tc.cardType = old == 20 ? 0 : 20; return () => tc.cardType = old; });
            add(id + "_abilityCountDropLast", tc => { var old = tc.abilities; tc.abilities = old.Length > 1 ? new[] { old[0] } : new CardAbilitiesTruth.AbilityDto[0]; return () => tc.abilities = old; });
            add(id + "_ownedAbilityAppendExtraLogic", tc => { var ab = tc.abilities[ai]; var old = ab.logic; var extra = new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 70 } }; var arr = new CardAbilitiesTruth.LogicDto[old.Length + 1]; Array.Copy(old, arr, old.Length); arr[old.Length] = extra; ab.logic = arr; return () => ab.logic = old; });
            add(id + "_ownedAbilityAppendExtraLogicReversedOrder", tc => { var ab = tc.abilities[ai]; var old = ab.logic; var extra = new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 70 } }; var arr = new CardAbilitiesTruth.LogicDto[old.Length + 1]; arr[0] = extra; Array.Copy(old, 0, arr, 1, old.Length); ab.logic = arr; return () => ab.logic = old; });
            add(id + "_abilityTrigger0to1", TM_Abl(ai, "trigger", 1));
            add(id + "_abilityTriggerValue0to1", TM_Abl(ai, "triggerValue", 1));
            add(id + "_abilityPriority0to1", TM_Abl(ai, "priority", 1));
            add(id + "_abilityRandomChoice0to1", TM_Abl(ai, "randomAbilityChoice", 1));
            add(id + "_abilityContext0to50", TM_Abl(ai, "abilityContext", 50));
            add(id + "_abilityActingCriteriaAdded", TM_AblObj(ai, "actingCardCriteria", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }));
            add(id + "_abilityTargetCriteriaAdded", TM_AblObj(ai, "targetCriteria", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }));
            add(id + "_abilityBoardCriteriaAdded", TM_AblObj(ai, "boardCriteria", new CardAbilitiesTruth.CriteriaDto { playerTurn = 10, triggerIf = 1, referenceValue = 1, countOptions = 1 }));
            add(id + "_abilityMultiCountAdded", TM_AblObj(ai, "multiCountCriteria", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }));
            // 未认领兄弟行（SAU47 lg1 ca3 / TAU12 既有 Talent ab0）
            if (k == KSau)
            {
                add("SAU47_siblingLg1_chosenAbility3to30", TM_LgInt(0, 1, "chosenAbility", 30));
                add("SAU47_siblingLg1_buffMelee2to3", TM_BuffInt(0, 1, "meleeAttackChange", 3));
                add("SAU47_siblingLg1_buffTrait480to481", TM_BuffInt(0, 1, "trait", 481));
                add("SAU47_siblingLg1_dropped", tc => { var old = tc.abilities[0].logic; tc.abilities[0].logic = new[] { old[0] }; return () => tc.abilities[0].logic = old; });
            }
            if (k == KTau)
            {
                add("TAU12_talentAb0_trigger46to47", TM_Abl(0, "trigger", 47));
                add("TAU12_talentAb0_chosenAbility100to101", TM_LgInt(0, 0, "chosenAbility", 101));
                add("TAU12_talentAb0_summonIdsOther", tc => { var old = tc.abilities[0].logic[0].summon.unitsToSummon; tc.abilities[0].logic[0].summon.unitsToSummon = new[] { "x" }; return () => tc.abilities[0].logic[0].summon.unitsToSummon = old; });
                add("TAU12_talentAb0_summonFlagsEnemy1", tc => { var sm = tc.abilities[0].logic[0].summon; int old = sm.isForEnemy; sm.isForEnemy = 1; return () => sm.isForEnemy = old; });
                add("TAU12_abilitiesDropTalent", tc => { var old = tc.abilities; tc.abilities = new[] { old[1] }; return () => tc.abilities = old; });
            }
            for (int j = 0; j < n; j++)
            {
                int lg = owned[j]; string tag = id + "_ab" + ai + "lg" + lg;
                add(tag + "_chosenAbility30to31", TM_LgInt(ai, lg, "chosenAbility", 31));
                add(tag + "_playersAffected0to10", TM_LgInt(ai, lg, "playersAffected", 10));
                add(tag + "_furtherMultiplier0to1", TM_LgInt(ai, lg, "furtherMultiplier", 1));
                add(tag + "_chance0to1", TM_LgInt(ai, lg, "chanceOfHappening", 1));
                add(tag + "_casterInPlay0to1", TM_LgInt(ai, lg, "checkIfCasterInPlay", 1));
                add(tag + "_multiplierAdded", TM_LgObj(ai, lg, "multiplier", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }));
                add(tag + "_healAdded", TM_LgObj(ai, lg, "heal", new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }));
                add(tag + "_manaBuffAdded", TM_LgObj(ai, lg, "manaBuff", new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }));
                add(tag + "_handBuffAdded", TM_LgObj(ai, lg, "handBuff", new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 } }));
                add(tag + "_buffType3to1", TM_BuffInt(ai, lg, "buffType", 1));
                add(tag + "_buffType3to12", TM_BuffInt(ai, lg, "buffType", 12));
                add(tag + "_traitPlus1", TM_BuffInt(ai, lg, "trait", ExpectedTraitNumber[k][j] + 1));
                add(tag + "_traitValuePlus1", TM_BuffInt(ai, lg, "traitValue", ExpectedTraitValue[k][j] + 1));
                add(tag + "_untilEndFlip", TM_BuffInt(ai, lg, "untilEndOfTurn", ExpectedExpiry[k][j] == 1 ? 0 : 1));
                add(tag + "_untilPts1", TM_BuffInt(ai, lg, "untilPlayerTurnStart", 1));
                add(tag + "_untilEnemy1", TM_BuffInt(ai, lg, "untilEnemyTurnStart", 1));
                add(tag + "_untilFollowing1", TM_BuffInt(ai, lg, "untilFollowingPlayerTurnStart", 1));
                add(tag + "_untilNextAttack1", TM_BuffInt(ai, lg, "untilNextAttack", 1));
                add(tag + "_meleePlus1", TM_BuffInt(ai, lg, "meleeAttackChange", 1));
                add(tag + "_rangePlus1", TM_BuffInt(ai, lg, "rangeAttackChange", 1));
                add(tag + "_armourPlus1", TM_BuffInt(ai, lg, "armourChange", 1));
                add(tag + "_healthPlus1", TM_BuffInt(ai, lg, "healthChange", 1));
                add(tag + "_meleeVO40", TM_BuffInt(ai, lg, "meleeAttackValueOptions", 40));
                add(tag + "_costChange1", TM_BuffInt(ai, lg, "costChange", 1));
                add(tag + "_costVO90", TM_BuffInt(ai, lg, "costValueOptions", 90));
                add(tag + "_randomValueChange1", TM_BuffInt(ai, lg, "randomValueChange", 1));
                add(tag + "_newRace3", TM_BuffInt(ai, lg, "newRace", 3));
                add(tag + "_extrinsic1", TM_BuffInt(ai, lg, "extrinsic", 1));
                add(tag + "_extrinsicVariable1", TM_BuffInt(ai, lg, "extrinsicVariable", 1));
                add(tag + "_triggerEnchantAnim1", TM_BuffInt(ai, lg, "triggerEnchantAnim", 1));
                add(tag + "_permanentBuff1", TM_BuffInt(ai, lg, "permanentBuff", 1));
                add(tag + "_doNotStack1", TM_BuffInt(ai, lg, "doNotStack", 1));
                add(tag + "_markOfChaos10", TM_BuffInt(ai, lg, "markOfChaosType", 10));
                add(tag + "_daemonHost1", TM_BuffInt(ai, lg, "daemonHostType", 1));
                add(tag + "_mutation3", TM_BuffInt(ai, lg, "mutationType", 3));
                add(tag + "_effectNameB508", TM_BuffStr(ai, lg, "effectName", "B508"));
                add(tag + "_effectTextB508", TM_BuffStr(ai, lg, "effectText", "B508"));
                add(tag + "_enchantmentRefAdded", tc => { var b = tc.abilities[ai].logic[lg].buff; var old = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 0, m_PathID = 123 }; return () => b.enchantment = old; });
                add(tag + "_taChanged", TM_CritInt(ai, lg, "targetsAffected", ExpectedTaOf(k, j) == 30 ? 10 : 30));
                add(tag + "_friendlyUnitsPlus1", TM_CritInt(ai, lg, "friendlyUnits", (ExpectedShapeHasFriendly(k, j) ? 1 : 0) + 1));
                add(tag + "_enemyUnitsPlus1", TM_CritInt(ai, lg, "enemyUnits", (ExpectedShapeHasEnemy(k, j) ? 1 : 0) + 1));
                add(tag + "_includeHeroFlip", TM_CritInt(ai, lg, "includeHero", ExpectedShapeHasHero(k, j) ? 0 : 1));
                add(tag + "_includeMinionsFlip", TM_CritInt(ai, lg, "includeMinions", ExpectedShapeHasMinions(k, j) ? 0 : 1));
                add(tag + "_includeRemnants1", TM_CritInt(ai, lg, "includeRemnants", 1));
                add(tag + "_includeSelf1", TM_CritInt(ai, lg, "includeSelf", 1));
                add(tag + "_keywordFilterPlus5", TM_CritInt(ai, lg, "keywordFilter", (ExpectedShapeHasKw(k, j) ? 30 : 0) + 5));
                add(tag + "_traitsFilterPlus1", TM_CritInt(ai, lg, "traitsFilter", (ExpectedShapeHasTrait(k, j) ? 70 : 0) + 1));
                add(tag + "_excludeTrait1", TM_CritInt(ai, lg, "excludeTrait", 1));
                add(tag + "_maxTargets1", TM_CritInt(ai, lg, "maxTargets", 1));
                add(tag + "_targetSelectMethod1", TM_CritInt(ai, lg, "targetSelectMethod", 1));
                // 镜像/筛选位做「真翻转」（原值 0→1 或 1→0；绝不写回原值，免成 no-op 假漂移）
                add(tag + "_friendlyUnitsFlip", TM_CritInt(ai, lg, "friendlyUnits", ExpectedShapeHasFriendly(k, j) ? 0 : 1));
                add(tag + "_enemyUnitsFlip", TM_CritInt(ai, lg, "enemyUnits", ExpectedShapeHasEnemy(k, j) ? 0 : 1));
                add(tag + "_includeHeroFlip0", TM_CritInt(ai, lg, "includeHero", ExpectedShapeHasHero(k, j) ? 0 : 1));
                add(tag + "_includeMinionsFlip0", TM_CritInt(ai, lg, "includeMinions", ExpectedShapeHasMinions(k, j) ? 0 : 1));
                add(tag + "_keywordFilterFlip", TM_CritInt(ai, lg, "keywordFilter", ExpectedShapeHasKw(k, j) ? 0 : 5));
                add(tag + "_traitsFilterFlip", TM_CritInt(ai, lg, "traitsFilter", ExpectedShapeHasTrait(k, j) ? 0 : 1));
                // 休眠 damage：真非默认值（Flicker 1-3/type5/vo90、Path 2-4/type5、GOF64 type5）才测 nulled；中性全零行只做零→非零（JsonUtility 把缺席 damage 物化为非 null 全零对象，nulled 对全零行是语义 no-op，不算漂移）
                bool realDamage = k == KFlicker || k == KPath || k == KGoF;
                var oldDmg = CardAbilitiesTruth.Find(id).abilities[ai].logic[lg].damage;
                if (oldDmg != null)
                {
                    add(tag + "_damageMinPlus1", tc => { var d = tc.abilities[ai].logic[lg].damage; int old = d.minDamage; d.minDamage = old + 1; return () => d.minDamage = old; });
                    add(tag + "_damageMaxPlus1", tc => { var d = tc.abilities[ai].logic[lg].damage; int old = d.maxDamage; d.maxDamage = old + 1; return () => d.maxDamage = old; });
                    add(tag + "_damageTypePlus1", tc => { var d = tc.abilities[ai].logic[lg].damage; int old = d.damageType; d.damageType = old + 1; return () => d.damageType = old; });
                    add(tag + "_damageVoPlus1", tc => { var d = tc.abilities[ai].logic[lg].damage; int old = d.valueOptions; d.valueOptions = old + 1; return () => d.valueOptions = old; });
                    if (realDamage) add(tag + "_damageNulled", tc => { var lg2 = tc.abilities[ai].logic[lg]; var old = lg2.damage; lg2.damage = null; return () => lg2.damage = old; });
                }
                else add(tag + "_damageInjected", TM_LgObj(ai, lg, "damage", new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }));
                // 休眠 summon：真非默认载荷只在 TAU12 rally 行（unitsToSummon=[f279…]）；其余行 DTO 全零占位（物化非 null）→ clear/null 皆语义 no-op，只做零→非零注入
                bool realSummon = k == KTau && ai == 1 && lg == 0;
                var oldSum = CardAbilitiesTruth.Find(id).abilities[ai].logic[lg].summon;
                if (oldSum != null)
                {
                    add(tag + "_summonIsForEnemy1", tc => { var sm = tc.abilities[ai].logic[lg].summon; int old = sm.isForEnemy; sm.isForEnemy = 1; return () => sm.isForEnemy = old; });
                    add(tag + "_summonFlagsAll1", tc => { var sm = tc.abilities[ai].logic[lg].summon; int oa = sm.summonAllTargets, oc = sm.createAtPos, om = sm.moveToPos; sm.summonAllTargets = 1; sm.createAtPos = 1; sm.moveToPos = 1; return () => { sm.summonAllTargets = oa; sm.createAtPos = oc; sm.moveToPos = om; }; });
                    add(tag + "_summonIdsOther", tc => { var sm = tc.abilities[ai].logic[lg].summon; var old = sm.unitsToSummon; sm.unitsToSummon = new[] { "x" }; return () => sm.unitsToSummon = old; });
                    if (realSummon)
                    {
                        add(tag + "_summonIdsCleared", tc => { var sm = tc.abilities[ai].logic[lg].summon; var old = sm.unitsToSummon; sm.unitsToSummon = new string[0]; return () => sm.unitsToSummon = old; });
                        add(tag + "_summonNulled", tc => { var lg2 = tc.abilities[ai].logic[lg]; var old = lg2.summon; lg2.summon = null; return () => lg2.summon = old; });
                    }
                }
                else add(tag + "_summonInjected", TM_LgObj(ai, lg, "summon", new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "x" } }));
            }
        }
        for (int i = 0; i < cases.Count; i++)
        {
            string nm = cases[i].Key; string id = nm.Substring(0, nm.IndexOf('_'));
            if (nm.StartsWith("Flicker", StringComparison.Ordinal)) id = "67adbc7f7bce2bd4c8f6937fab3134e5";
            else if (nm.StartsWith("Path", StringComparison.Ordinal)) id = "1bfe0893592c9dd40bed8d68d5d2b516";
            else if (nm.StartsWith("GOF64", StringComparison.Ordinal)) id = "GOF64";
            else if (nm.StartsWith("SAU47", StringComparison.Ordinal)) id = "SAU47";
            else if (nm.StartsWith("TAU12", StringComparison.Ordinal)) id = "TAU12";
            else if (nm.StartsWith("TL27", StringComparison.Ordinal)) id = "TL27";
            TruthDriftCase(R, pool, s++, nm, id, cases[i].Value);
        }
        ResetMine();
    }

    // ==================================================================================================
    //  Run
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(AbilityBuffsField != null && ConditionsField != null && LevelDictField != null && ActingDictField != null && HealsField != null && ManasField != null, "host.reflection.mutators.ready", "buffMap=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " level=" + (LevelDictField != null) + " acting=" + (ActingDictField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosFlicker(R, pool); PosPath(R, pool); PosGof64(R, pool); PosSau47(R, pool); PosTau12(R, pool); PosTl27(R, pool); });
            R.Section("EDGE", delegate { EdgeFlickerNoStealth(R, pool); EdgeFlickerStackTwice(R, pool); EdgeFlickerNullRemnantSynapse(R, pool); EdgePathOnlyWarlord(R, pool); EdgeGof64StackTwice(R, pool); EdgeSau47NoMinionsAndSynapse(R, pool); EdgeTau12StaticStealthAdditive(R, pool); EdgeTl27AdjacentFiltersAndNoAdjacent(R, pool); EdgeTl27RepeatStack(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
