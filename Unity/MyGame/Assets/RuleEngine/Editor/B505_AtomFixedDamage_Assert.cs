// B505_AtomFixedDamage_Assert.cs — 会话498 · 原子引擎 v11：定值普通伤害能力族参数化 lane `tactic_body_fixed_damage`
//   ca10 doDamage 固定 min==max>0 Normal/vo0 · 1..4 行 · ta30 chosen / ta10 仅敌 H/M/R 子集 / ta110 相邻敌方 H/M/R · 行上休眠 buff/summon 残键只入闸不施放。
//   闭合 4 卡 / 6 行：9238…(隐藏)、SAU38(可见)、TL42(可见)、eb17…(隐藏)；可见常规 2 卡 2 行，隐藏 2 卡 4 行。
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out landed)（真手牌→扣费→离手→正文）。
//   一套参数化执行体覆盖全部 4 卡；事实表 `_atomFixedDamageCanons` 只是机读 canon 快照，不是执行分支。
//   ca10 只读 damage；休眠 buff（bt1 固定整数增量，含 9238 负值 -2）与零引用 summon 全程不施放/不召唤/不写 TempBuff；每点伤害走唯一 RuleCore.Hurt；0 RNG；不改 truth/台账/旧 lane。
//   · DATA：全池新 lane 认领集恰 4 卡 6 行；逐卡快照 Lane/Atom/行 kind+金额+形状/非伤害字段全 0；旧通用面仍 18 卡 25 行；v6/v7/v8/v9/v10 面仍旧集合；旧谓词全 false；隐藏/可见元数据登记。
//   · POS ：四卡逐卡自然出牌：TL42 敌方督军+部队+残骸全体 1（护盾整下吸收仍计 Hurt、残骸/已死/己方）、SAU38 点定 2（护甲 1 减为 1）、
//           eb17 点定 8（护甲 2 减为 6）+ 相邻外侧/内侧各 3（残骸含）、9238 点定 1 + 相邻各 1（不含锚点自己）；扣费/离手/计数/日志/0 RNG/无休眠属性变化。
//   · EDGE：休眠残键整回合不出现（四卡）；9238/eb17 直接给友方 chosen ⇒ ta30 不筛镜像照打、row1 敌方滤光邻友；eb17 内锚致命仍照打预定相邻表（含敌方督军）；
//           9238 以敌方督军为锚 ⇒ 两翼最内各 1；直调 null/已死 chosen；TL42 无敌人合法 0 目标 declined1；TL42 直调忽略 chosen；TL42/eb17 同局重复施放累计。
//   · NEG ：错入口（关键词入口/关键词部队走战术入口/非法 owner）/未收编六卡与邻形零认领零计数零状态零日志零RNG；运行期投影逐字段漂移 ⇒ Drift+1 整卡回落零计数零状态零日志零RNG；
//           truth 漂移逐字段 ⇒ 静默 false 零计数零 Drift；每例 finally 还原并复核重新认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不代表真 UI 可玩/批验收/核销。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B505_AtomFixedDamage_Assert
{
    const string Tag = "B505ATOMFD";
    const int SeedBase = 505000;
    const string Lane = "tactic_body_fixed_damage";
    const string Dam = "FixedDamage";
    const string Dam2 = "FixedDamage+FixedDamage";

    // 期望表（ordinal 排序：数字 GUID 9238… 在前，其后 SAU38 / TL42 / eb17…）
    static readonly string[] ExpectedIds =
    {
        "9238c27730a0c424288d46ed0f4a742c", "SAU38", "TL42", "eb17cd22c6a5d7941a7456838d927ab1",
    };
    static readonly string[] ExpectedNames = { "Master of the Fleet", "Extermination Protocol", "Darkened Skies", "Particle Whip" };
    static readonly int[] ExpectedRows = { 2, 1, 1, 2 };
    static readonly int[][] ExpectedAmounts = { new[] { 1, 1 }, new[] { 2 }, new[] { 1 }, new[] { 8, 3 } };
    static readonly string[][] ExpectedShapes =
    {
        new[] { "ta30_chosen", "ta110_adjacent_enemy_hmr" },
        new[] { "ta30_chosen" },
        new[] { "ta10_enemy_hmr" },
        new[] { "ta30_chosen", "ta110_adjacent_enemy_hmr" },
    };
    static readonly int[] ExpectedTargeted = { 1, 1, 0, 1 };
    static readonly int[] ExpectedCost = { 2, 1, 2, 6 };
    static readonly int[] ExpectedInventoryOptions = { 10, 0, 0, 10 };       // 10 = NotInInventory（隐藏）
    static readonly int[] ExpectedShowInCollection = { 0, 5, 5, 0 };        // 0 = Hide；5 = Show
    static readonly bool[] ExpectedCantBeRandomlyCreated = { true, false, false, true };
    // 规则卡机读 canon（wf_rulecard.py show 原样；truth 未漂移的对照）
    static readonly string[][] ExpectedCanon =
    {
        new[]
        {
            "buff=buffType=1;rangeAttackChange=-2;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=30",
            "buff=buffType=1;rangeAttackChange=-2;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
        },
        new[] { "buff=buffType=1;rangeAttackChange=2;chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=targetsAffected=30" },
        new[] { "buff=buffType=1;healthChange=3;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10" },
        new[]
        {
            "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=8;minDamage=8;targetCriteria=maxTargets=1;targetsAffected=30",
            "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
        },
    };
    // 休眠 buff 真值（逐行）：{ melee, ranged, armour, health, untilPlayerTurnStart }；六行皆有 buff（HasDormantBuff 恒 true）
    static readonly int[][][] ExpectedBuff =
    {
        new[] { new[] { 0, -2, 0, 0, 1 }, new[] { 0, -2, 0, 0, 1 } },
        new[] { new[] { 0, 2, 0, 0, 0 } },
        new[] { new[] { 0, 0, 0, 3, 0 } },
        new[] { new[] { 1, 0, 0, 0, 1 }, new[] { 1, 0, 0, 0, 1 } },
    };
    // truth criteria 逐行真值：{ Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, MaxTargets }
    static readonly int[][][] ExpectedCrit =
    {
        new[] { new[] { 30, 0, 1, 1, 1, 1, 0 }, new[] { 110, 0, 1, 1, 1, 1, 0 } },
        new[] { new[] { 30, 0, 0, 0, 0, 0, 0 } },
        new[] { new[] { 10, 0, 1, 1, 1, 1, 0 } },
        new[] { new[] { 30, 0, 0, 0, 0, 0, 1 }, new[] { 110, 0, 1, 1, 1, 1, 0 } },
    };
    static string AtomOf(int k) { return ExpectedRows[k] == 1 ? Dam : Dam2; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }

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

    // ==================================================================================================
    //  夹具（全部 id 带 B505_ 前缀；棋盘格位避开 WarlordSlot=4）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B505_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int ranged = 1) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B505_HERO0") }, new List<CardDef> { Hero("B505_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Stat(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " tmp=" + Tmp(u) + " alive=" + u.IsAlive + " rem=" + u.IsRemnant + " shield=" + u.HasShield;
    }
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        return Stat(u);
    }
    static string BoardSig(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var pl = ctx.Players[p];
            sb.Append("P").Append(p).Append(" W=").Append(Rich(pl.Warlord));
            for (int s = 0; s < 9; s++)
            {
                if (s == BoardSpec.WarlordSlot) continue;
                var u = pl.Board[s];
                if (u != null) sb.Append(" B").Append(s).Append('=').Append(Rich(u));
            }
        }
        return sb.ToString();
    }
    static string PowerSig(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var pl = ctx.Players[p];
            if (pl.Warlord != null) sb.Append(pl.Warlord.Name).Append(":a").Append(pl.Warlord.Attack).Append(" r").Append(pl.Warlord.RangedAttack).Append(" ar").Append(pl.Warlord.Armor).Append(" mh").Append(pl.Warlord.MaxHealth).Append(" tb").Append(Tmp(pl.Warlord)).Append(';');
            for (int s = 0; s < 9; s++)
            {
                if (s == BoardSpec.WarlordSlot) continue;
                var u = pl.Board[s];
                if (u != null) sb.Append(u.Name).Append(":a").Append(u.Attack).Append(" r").Append(u.RangedAttack).Append(" ar").Append(u.Armor).Append(" mh").Append(u.MaxHealth).Append(" tb").Append(Tmp(u)).Append(';');
            }
        }
        return sb.ToString();
    }
    static string FullSig(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var pl = ctx.Players[p];
            sb.Append("P").Append(p).Append(" e=").Append(pl.Energy).Append('/').Append(pl.MaxEnergy).Append(" h=").Append(pl.Hand.Count).Append(" d=").Append(pl.Deck.Count).Append(" x=").Append(pl.Discard.Count).Append(" | ");
        }
        sb.Append(BoardSig(ctx));
        return sb.ToString();
    }
    static string NamesOnBoard(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            sb.Append("P").Append(p).Append(":W=").Append(ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Name : "null");
            for (int s = 0; s < 9; s++) { if (s == BoardSpec.WarlordSlot) continue; var u = ctx.Players[p].Board[s]; if (u != null) sb.Append(" B").Append(s).Append('=').Append(u.Name); }
            sb.Append(" | ");
        }
        return sb.ToString();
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
    /// <summary>只数本引擎自己写出的原子日志行（以「原子引擎[」开头）；引擎/原语日志里引用了 by 串的（如 Shield 挡下 …·伤害）不算原子行。</summary>
    static int AtomLogIdx(BattleContext ctx, int from, string prefix)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.StartsWith(prefix, StringComparison.Ordinal)) return i; }
        return -1;
    }
    static int CountAtomLines(BattleContext ctx, int from)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.StartsWith("原子引擎[", StringComparison.Ordinal)) n++; }
        return n;
    }
    static int CountSub(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, p = 0;
        while ((p = s.IndexOf(needle, p, StringComparison.Ordinal)) >= 0) { n++; p += needle.Length; }
        return n;
    }
    static string LogAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    static string Tail(BattleContext ctx, int from, int max = 12)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 200) s = s.Substring(0, 200);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static bool Direct(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
    {
        return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired);
    }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool BuffRowRuntimeOk(CardDatabase.AbilityBuffSpec b, int lg, int[] buf)
    {
        if (b == null) return false;
        return b.Ab == 0 && b.Lg == lg && !b.IsHandBuff && b.BuffType == 1
            && b.MeleeAttackChange == buf[0] && b.RangeAttackChange == buf[1] && b.ArmourChange == buf[2] && b.HealthChange == buf[3] && b.UntilPlayerTurnStart == buf[4]
            && b.MeleeAttackValueOptions == 0 && b.RangeAttackValueOptions == 0 && b.ArmourValueOptions == 0 && b.HealthValueOptions == 0
            && b.CostChange == 0 && b.CostValueOptions == 0 && b.RandomValueChange == 0 && b.Trait == 0 && b.TraitValue == 0 && b.NewRace == 0
            && b.PermanentBuff == 0 && b.DoNotStack == 0 && b.MarkOfChaosType == 0 && b.DaemonHostType == 0 && b.MutationType == 0
            && b.Extrinsic == 0 && b.ExtrinsicVariable == 0 && b.UntilEndOfTurn == 0 && b.UntilEnemyTurnStart == 0 && b.UntilFollowingPlayerTurnStart == 0 && b.UntilNextAttack == 0
            && string.IsNullOrEmpty(b.EnchantmentId) && b.EnchantmentPathId == 0;
    }
    static bool SummonNeutralRuntime(CardDef.AbilitySummonSpec s, int lg)
    {
        if (s == null) return false;
        if (s.Ab != 0 || s.Lg != lg) return false;
        if (s.UnitsToSummon != null && s.UnitsToSummon.Length > 0) return false;
        return s.IsForEnemy == 0 && s.CreateAtPos == 0 && s.MoveToPos == 0 && s.SummonAllTargets == 0 && s.ChooseCardInPlay == 0 && s.KeepEffects == 0 && s.ShouldRemoveFromCemetery == 0;
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var mine = new List<string>(); int mineRows = 0;
        var gen = new List<string>(); int genRows = 0;
        var v6 = new List<string>(); var v7 = new List<string>(); var v8 = new List<string>(); var v9 = new List<string>(); var v10 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var sm = RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            bool owns = RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c);
            if ((sm != null && sm.Length > 0) || owns)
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
        }
        mine.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal); v8.Sort(StringComparer.Ordinal); v9.Sort(StringComparer.Ordinal); v10.Sort(StringComparer.Ordinal);
        string gotMine = string.Join(",", mine.ToArray()); string wantMine = string.Join(",", ExpectedIds);
        R.Ok(mine.Count == 4 && gotMine == wantMine, "data.v11Scan.exact4CardsOrdinal", "got=" + gotMine + " want=" + wantMine);
        R.Ok(mine.Count == 4 && mineRows == 6, "data.v11Scan.fourCardsSixRows", "cards=" + mine.Count + " rows=" + mineRows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        string got6 = string.Join(",", v6.ToArray()); string got7 = string.Join(",", v7.ToArray()); string got8 = string.Join(",", v8.ToArray()); string got9 = string.Join(",", v9.ToArray()); string got10 = string.Join(",", v10.ToArray());
        R.Ok(v6.Count == 6 && got6 == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Snapshot.stillOldSixCards", "got=" + got6);
        R.Ok(v7.Count == 6 && got7 == "DA50,GOF101,SAU44,TAU43,TAU74,e01e8e933ad574b44bce5473ae486667", "data.v7Snapshot.stillOldSixCards", "got=" + got7);
        R.Ok(v8.Count == 2 && got8 == "GSC69,SOR27", "data.v8Snapshot.stillOldTwoCards", "got=" + got8);
        R.Ok(v9.Count == 4 && got9 == "DA47,SOR43,SW54,TAU55", "data.v9Snapshot.stillOldFourCards", "got=" + got9);
        R.Ok(v10.Count == 11 && got10 == "4eec3b13d157dae48b14ed412169e692,507f79fa60945d04e93fe806aca912b7,6ba4b132d24528844a86304f8ce67833,7693f2b21b2f85644b739da990bc2216,9215799995ff7a941b14737e27021032,98d3c65702746b04baf7f5ead1a9e507,GOF33,GOF45,aa45079b714e3ff498549e533c5954a1,b3735ef3d1408d544b0947e31f898e20,d19e8b68aaa9a884781d06697ad237a6", "data.v10Snapshot.stillOldElevenCards", "got=" + got10);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Name == ExpectedNames[k] && s.Lane == Lane && s.Atom == AtomOf(k) && s.Keyword == null && s.TriggerNumber == 0 && s.Amount == ExpectedAmounts[k][0];
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount);
            bool kinds = s != null && s.StepKinds != null && s.StepKinds.Length == n;
            for (int i = 0; kinds && i < n; i++) kinds &= s.StepKinds[i] == Dam;
            R.Ok(kinds, "data." + id + ".snapshot.fixedDamageStepsOnly", s == null || s.StepKinds == null ? "null" : string.Join("+", s.StepKinds));
            bool amts = s != null && s.StepAmounts != null && s.StepAmounts.Length == n;
            for (int i = 0; amts && i < n; i++) amts &= s.StepAmounts[i] == ExpectedAmounts[k][i];
            R.Ok(amts, "data." + id + ".snapshot.stepAmountsByRow", s == null || s.StepAmounts == null ? "null" : Arr(s.StepAmounts));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == n;
            for (int i = 0; shapes && i < n; i++) shapes &= s.StepTargetShapes[i] == ExpectedShapes[k][i];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapesByRow", s == null || s.StepTargetShapes == null ? "null" : string.Join(" | ", s.StepTargetShapes));
            bool zeros = s != null && s.StepExpiry != null && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null
                && s.StepTraits != null && s.StepTraitValues != null && s.StepDormantMelee != null && s.StepDormantRanged != null
                && s.StepExpiry.Length == n && s.StepMelee.Length == n && s.StepRanged.Length == n && s.StepArmour.Length == n && s.StepHealth.Length == n
                && s.StepTraits.Length == n && s.StepTraitValues.Length == n && s.StepDormantMelee.Length == n && s.StepDormantRanged.Length == n;
            for (int i = 0; zeros && i < n; i++)
                zeros &= s.StepExpiry[i] == 0 && s.StepMelee[i] == 0 && s.StepRanged[i] == 0 && s.StepArmour[i] == 0 && s.StepHealth[i] == 0
                    && s.StepTraits[i] == 0 && s.StepTraitValues[i] == 0 && s.StepDormantMelee[i] == 0 && s.StepDormantRanged[i] == 0;
            R.Ok(zeros, "data." + id + ".snapshot.noActiveBuffStatsTraitExpiryOnAnyStep", s == null ? "null" : "expiry=" + Arr(s.StepExpiry) + " melee=" + Arr(s.StepMelee) + " ranged=" + Arr(s.StepRanged) + " armour=" + Arr(s.StepArmour) + " health=" + Arr(s.StepHealth) + " traits=" + Arr(s.StepTraits));
            R.Ok(RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c), "data." + id + ".ownsV11", "owns v11 lane");
            bool anyOld = RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)
                || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)
                || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c);
            R.Ok(!anyOld, "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "penitence") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c); var s9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c); var s10 = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(s6) && Empty(s7) && Empty(s8) && Empty(s9) && Empty(s10), "data." + id + ".onlyV11SnapshotSurface", "generic/v6/v7/v8/v9/v10 surfaces must stay empty for v11");

            // truth 事实表
            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lgs = ab != null ? ab.logic : null;
            string gc = ab != null ? RuleCore.StructuredGatedTraitGateCanonForTest(ab) : "NOAB";
            R.Ok(gc == null, "data." + id + ".truthAbilityCanonNull", "got=[" + (gc ?? "null") + "]");
            bool canonOk = lgs != null && lgs.Length == n;
            for (int i = 0; canonOk && i < n; i++) canonOk &= RuleCore.StructuredGatedTraitLogicCanonForTest(lgs[i]) == ExpectedCanon[k][i];
            R.Ok(canonOk, "data." + id + ".truthLogicCanonExact", lgs == null ? "null" : "rows=" + lgs.Length);
            bool truthHead = tc != null && ab != null && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && tc.targeted == ExpectedTargeted[k] && ab.trigger == 0 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 0 && ab.randomAbilityChoice == 0
                && RuleCore.TruthCriteriaAbsentForTest(ab.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.targetCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.multiCountCriteria);
            R.Ok(truthHead, "data." + id + ".truth.abilityHead", tc == null ? "null" : "ctx=" + ab.abilityContext + " targeted=" + tc.targeted + " rows=" + (lgs == null ? -1 : lgs.Length));
            for (int i = 0; lgs != null && i < n; i++)
            {
                string rn = "data." + id + ".truth.row" + i;
                var lg = lgs[i]; var d = lg.damage; var b = lg.buff; var cm = lg.targetCriteria; int[] buf = ExpectedBuff[k][i]; int[] cr = ExpectedCrit[k][i];
                R.Ok(lg.chosenAbility == 10 && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0 && RuleCore.TruthCriteriaAbsentForTest(lg.multiplier)
                    && d != null && d.minDamage == ExpectedAmounts[k][i] && d.maxDamage == ExpectedAmounts[k][i] && d.damageType == 0 && d.valueOptions == 0,
                    rn + ".ca10FixedNormalVo0", "ca=" + lg.chosenAbility + " dmg=" + (d == null ? "null" : d.minDamage + "-" + d.maxDamage + "/t" + d.damageType + "/vo" + d.valueOptions));
                bool bn = b != null && b.buffType == 1 && b.meleeAttackChange == buf[0] && b.rangeAttackChange == buf[1] && b.armourChange == buf[2] && b.healthChange == buf[3] && b.untilPlayerTurnStart == buf[4]
                    && b.untilEndOfTurn == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                    && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0
                    && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                    && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.triggerEnchantAnim == 0
                    && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0 && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                    && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
                R.Ok(bn, rn + ".dormantBuffTruthFacts", b == null ? "null" : "bt=" + b.buffType + " m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + " pts=" + b.untilPlayerTurnStart);
                var sm2 = lg.summon;
                bool sn = sm2 == null || ((sm2.unitsToSummon == null || sm2.unitsToSummon.Length == 0) && sm2.isForEnemy == 0 && sm2.createAtPos == 0 && sm2.moveToPos == 0 && sm2.summonAllTargets == 0 && sm2.chooseCardInPlay == 0 && sm2.keepEffects == 0 && sm2.shouldRemoveFromCemetery == 0);
                R.Ok(sn, rn + ".summonTruthNeutralZeroRefPlaceholder", sm2 == null ? "null" : "ids=" + (sm2.unitsToSummon == null ? "null" : sm2.unitsToSummon.Length.ToString()) + " enemy=" + sm2.isForEnemy);
                bool cn = cm != null && cm.targetsAffected == cr[0] && cm.friendlyUnits == cr[1] && cm.enemyUnits == cr[2] && cm.includeHero == cr[3] && cm.includeMinions == cr[4] && cm.includeRemnants == cr[5] && cm.maxTargets == cr[6]
                    && cm.traitsFilter == 0 && cm.excludeTrait == 0 && cm.keywordFilter == 0 && cm.excludeRace == 0 && cm.chosenArmy == 0 && cm.armyFilter == 0 && cm.conditionsFilter == 0 && cm.excludeCondition == 0 && cm.targetSelectMethod == 0
                    && cm.includeSelf == 0 && cm.includeSpells == 0 && cm.includeWhispers == 0 && cm.includeWeapons == 0 && cm.includeHeroParts == 0 && cm.excludeNotSelf == 0 && cm.excludeSimilarCards == 0 && cm.excludeTargetted == 0 && cm.excludeFriendlyHero == 0 && cm.excludeEnemyHero == 0
                    && cm.attackFilter == 0 && cm.attackFilterOption == 0 && cm.currentHealthFilter == 0 && cm.currentHealthFilterOption == 0 && cm.manaCostFilter == 0 && cm.manaCostFilterOption == 0 && cm.rarityFilter == 0 && cm.rarityFilterOption == 0 && cm.spellType == 0 && cm.selectFromChooseResolution == 0
                    && cm.playerTurn == 0 && cm.countOptions == 0 && cm.triggerIf == 0 && cm.referenceValue == 0 && (cm.filterSpecificCards == null || cm.filterSpecificCards.Length == 0) && (cm.excludeEnchantments == null || cm.excludeEnchantments.Length == 0);
                R.Ok(cn, rn + ".criteriaTruthFacts", cm == null ? "null" : "ta=" + cm.targetsAffected + " f/e=" + cm.friendlyUnits + "/" + cm.enemyUnits + " h/m/r=" + cm.includeHero + "/" + cm.includeMinions + "/" + cm.includeRemnants + " max=" + cm.maxTargets);
            }

            // 运行期投影（只读）
            R.Ok(c.CardType == 20 && !c.IsUnit && c.Targeted == ExpectedTargeted[k] && c.Cost == ExpectedCost[k], "data." + id + ".runtime.cardKind.targeted.cost", "type=" + c.CardType + " isUnit=" + c.IsUnit + " targeted=" + c.Targeted + " cost=" + c.Cost);
            R.Ok(c.InventoryOptions == ExpectedInventoryOptions[k] && c.ShowInCollectionOptions == ExpectedShowInCollection[k] && c.CantBeRandomlyCreated == ExpectedCantBeRandomlyCreated[k], "data." + id + ".runtime.visibilityFacts", "inv=" + c.InventoryOptions + " show=" + c.ShowInCollectionOptions + " cant=" + c.CantBeRandomlyCreated);
            var rows = c.TriggerAbilityRowsOf(0); var idx = c.TriggerAbilityIndices;
            bool rtRows = rows != null && rows.Length == n && idx != null && idx.Length == n;
            for (int i = 0; rtRows && i < n; i++)
                rtRows &= rows[i] != null && rows[i].Ab == 0 && rows[i].Lg == i && rows[i].Trigger == 0 && rows[i].TriggerValue == 0 && rows[i].Ca == 10 && rows[i].Pa == 0
                    && idx[i] != null && idx[i].Ab == 0 && idx[i].Lg == i && idx[i].Trigger == 0 && idx[i].TriggerValue == 0 && idx[i].Ca == 10 && idx[i].Pa == 0;
            R.Ok(rtRows, "data." + id + ".runtime.triggerRowsAndIndices", rows == null ? "null" : "rows=" + rows.Length + " idx=" + (idx == null ? "null" : idx.Length.ToString()));
            bool rtCrit = c.AbilityTargetCriteriaVersioned;
            for (int i = 0; rtCrit && i < n; i++)
            {
                var cs = c.AbilityTargetCriteriaAt(0, i); int[] cr = ExpectedCrit[k][i];
                rtCrit &= cs != null && cs.TargetsAffected == cr[0] && cs.FriendlyUnits == cr[1] && cs.EnemyUnits == cr[2] && cs.IncludeHero == cr[3] && cs.IncludeMinions == cr[4] && cs.IncludeRemnants == cr[5] && cs.MaxTargets == cr[6]
                    && cs.TraitsFilter == 0 && cs.ExcludeTrait == 0 && cs.KeywordFilter == 0 && cs.ExcludeRace == 0 && cs.ChosenArmy == 0 && cs.ArmyFilter == 0 && cs.TargetSelectMethod == 0 && cs.IncludeSelf == 0 && cs.PlayerTurn == -1;
            }
            R.Ok(rtCrit, "data." + id + ".runtime.abilityTargetCriteriaByRow", "versioned=" + c.AbilityTargetCriteriaVersioned);
            var buffs = CardDatabase.AbilityBuffsOf(c);
            bool rtBuffs = buffs != null && buffs.Count == n;
            for (int i = 0; rtBuffs && i < n; i++) { CardDatabase.AbilityBuffSpec b = null; for (int q = 0; q < buffs.Count; q++) if (buffs[q] != null && buffs[q].Lg == i) b = buffs[q]; rtBuffs &= BuffRowRuntimeOk(b, i, ExpectedBuff[k][i]); }
            R.Ok(rtBuffs, "data." + id + ".runtime.dormantAbilityBuffsByRow", buffs == null ? "null" : "count=" + buffs.Count);
            bool rtDmg = c.HasAbilityDamage && c.HasAbilityHeal && c.HasAbilityManaBuff && c.HasAbilitySummon && c.AbilityHealSole() == null && c.AbilityManaBuffSole() == null;
            for (int i = 0; rtDmg && i < n; i++)
            {
                var d = c.AbilityDamageAt(0, i); int amt = ExpectedAmounts[k][i];
                rtDmg &= d != null && d.Ab == 0 && d.Lg == i && d.Min == amt && d.Max == amt && d.Type == 0 && d.ValueOptions == 0
                    && c.AbilityHealAt(0, i) == null && c.AbilityManaBuffAt(0, i) == null && SummonNeutralRuntime(c.AbilitySummonAt(0, i), i);
            }
            R.Ok(rtDmg, "data." + id + ".runtime.damageRows.healManaNull.summonNeutralPlaceholder", "dmgRows=" + c.AbilityDamageAt(0, 0));
            R.Ok(c.AbilityActingCriteriaVersioned && c.AbilityActingCriteriaRowCount == 0 && c.AbilityActingCriteriaAt(0) == null && c.AbilityLevelCriteriaVersioned && c.AbilityLevelCriteriaRowCount == 0 && c.AbilityLevelCriteriaAt(0) == null, "data." + id + ".runtime.actingLevelCriteriaEmpty", "acting=" + c.AbilityActingCriteriaRowCount + " level=" + c.AbilityLevelCriteriaRowCount);
            R.Ok(c.ConditionsVersioned && c.Conditions != null && c.Conditions.Count == 0, "data." + id + ".runtime.unitConditionsEmptyPinned", "count=" + (c.Conditions == null ? "null" : c.Conditions.Count.ToString()));
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 未收编六卡：本 lane 零认领，且不被任何原子 lane 认领（旧路照常）
        string[] uncollected = { "UM37", "SOR8", "GSC72", "ASH21", "EC29", "SW33" };
        for (int i = 0; i < uncollected.Length; i++)
        {
            var c = Get(pool, uncollected[i]);
            bool anyAtom = c != null && (RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || !Empty(RuleCore.StructuredAtomSnapshotForTest(c)) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomKeywordForCardForTest(c) != null);
            var s11 = c == null ? null : RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            R.Ok(c != null && !anyAtom && Empty(s11), "data.uncollectedSlice.notOwnedByAnyAtomLane." + uncollected[i], c == null ? "missing" : "anyAtom=" + anyAtom);
        }
        // 旧原子 lane 卡 / 邻形：均不归 v11（⛔ 不翻旧账；不在事实表 ⇒ 静默 false 零 Drift）
        string[] notOurs =
        {
            "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33", "DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667", "SOR27", "GSC69",
            "TL44", "GOF98", "AM74", "EC7", "BL73", "AM42", "ASH45", "AM25", "EC25", "GSC9", "AM29", "AM32", "EC5", "GSC11", "SOR21", "SOR32", "GSC28",
            "DA47", "SOR43", "SW54", "TAU55", "4eec3b13d157dae48b14ed412169e692", "507f79fa60945d04e93fe806aca912b7", "6ba4b132d24528844a86304f8ce67833", "7693f2b21b2f85644b739da990bc2216", "9215799995ff7a941b14737e27021032", "98d3c65702746b04baf7f5ead1a9e507", "GOF33", "GOF45", "aa45079b714e3ff498549e533c5954a1", "b3735ef3d1408d544b0947e31f898e20", "d19e8b68aaa9a884781d06697ad237a6",
            "UM37", "SOR8", "GSC72", "ASH21", "EC29", "SW33",
            "GOF100", "UM42", "TL45", "SOR46", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "ASH39", "TAU45", "ASH63", "SAU43", "GOF36", "GOF43",
            "GOF52", "SW56", "GSC45", "ASH50", "TAU42", "GOF60", "DA24", "AM67", "UM72", "BL39", "BL40", "GOF4", "GOF74", "GOF85", "TL68", "UM80", "SOR54", "SOR56", "ASH64",
        };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s11 = c == null ? null : RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && Empty(s11), "data.notV11." + notOurs[i], c == null ? "missing" : "must not own v11");
        }
        R.Ok(Drift == 0 && ZeroCounts(), "data.notV11Scan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真手牌自然 PlayCard）
    // ==================================================================================================
    static void PosTL42(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_TL_OWN3", 2, 6, 3));
        var ownRem = PlaceReady(ctx, 0, 2, FakeUnit("B505_TL_OWNREM", 2, 4, 1)); ownRem.IsRemnant = true;
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_TL_E3", 2, 6, 2));
        var eRem = PlaceReady(ctx, 1, 2, FakeUnit("B505_TL_EREM", 2, 3, 4)); eRem.IsRemnant = true;
        var eShield = PlaceReady(ctx, 1, 1, FakeUnit("B505_TL_ESHIELD", 2, 5, 3)); eShield.AddKeyword(KeywordTable.Shield, 1);
        var eDead = PlaceReady(ctx, 1, 5, FakeUnit("B505_TL_EDEAD", 2, 4, 1)); eDead.Health = 0;
        if (own3 == null || ownRem == null || e3 == null || eRem == null || eShield == null || eDead == null || h0 == null || h1 == null) { R.Ok(false, "pos.TL42.setup", "null"); return; }
        string sigOwn3 = Rich(own3), sigOwnRem = Rich(ownRem), sigH0 = Rich(h0), sigDead = Rich(eDead);
        string power0 = PowerSig(ctx);
        int h1Hp0 = h1.Health, h1Max0 = h1.MaxHealth;
        int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        R.Ok(eShield.HasShield && ownRem.IsRemnant && eRem.IsRemnant && !eDead.IsAlive, "pos.TL42.setup.shieldAndRemnantsAndDead", Stat(eShield) + " | " + Stat(eDead));
        int code = PlayFromHand(ctx, Get(pool, "TL42"), -1);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0, "pos.TL42.naturalPlay.OK.cost2.handLeft", "code=" + code + " energy=" + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(h1.Health == h1Hp0 - 1 && h1.MaxHealth == h1Max0 && h1.IsAlive && Tmp(h1) == 0, "pos.TL42.enemyWarlordTakes1.noHeal.noMaxHealth+3", "hero1 " + Stat(h1) + " baseline hp/max=" + h1Hp0 + "/" + h1Max0);
        R.Ok(e3.Health == 5 && e3.IsAlive, "pos.TL42.enemyMinionTakes1", Stat(e3));
        R.Ok(eRem.Health == 2 && eRem.IsAlive && eRem.IsRemnant, "pos.TL42.enemyRemnantTakes1", Stat(eRem));
        R.Ok(eShield.Health == 5 && eShield.IsAlive && !eShield.HasShield, "pos.TL42.enemyShieldedUnitAbsorbsWholeHit.shieldConsumed.hpUnchanged", Stat(eShield));
        R.Ok(Rich(eDead) == sigDead && !eDead.IsAlive, "pos.TL42.deadEnemyNotInTargets.untouched", Stat(eDead));
        R.Ok(Rich(own3) == sigOwn3 && Rich(ownRem) == sigOwnRem && Rich(h0) == sigH0, "pos.TL42.ownWarlordMinionsRemnantUntouched", Stat(own3) + " | " + Stat(ownRem) + " | " + Stat(h0));
        R.Ok(PowerSig(ctx) == power0, "pos.TL42.dormantHealth+3NeverApplied.attackRangeArmourMaxHpTempBuffsAllUnchanged", "before=" + power0 + " || after=" + PowerSig(ctx));
        R.Ok(Exec == 1 && Steps == 1 && Applied == 4 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.TL42.counters.exec1_steps1_applied4HurtCallsInclShielded.buffed0", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.TL42.zeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i0 = AtomLogIdx(ctx, ev0, "原子引擎[FixedDamage]·TL42·step0"); int iS = AtomLogIdx(ctx, ev0, "原子引擎[FixedDamage]·TL42·tactic");
        string L0 = LogAt(ctx, i0), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && iS > i0 && CountAtomLines(ctx, ev0) == 2, "pos.TL42.logs.step0_then_summaryOnly", "i0=" + i0 + " iS=" + iS + " atomLines=" + CountAtomLines(ctx, ev0) + " " + Tail(ctx, ev0, 14));
        R.Ok(L0.IndexOf("组合步骤 0/1 doDamage 固定 1 点（ta10_enemy_hmr；truth 行序 0，先行解齐目标表再按序 Hurt）⇒ 命中 4/4 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B505_HERO1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_TL_E3", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_TL_EREM", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_TL_ESHIELD", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B505_TL_OWN3", StringComparison.Ordinal) < 0 && L0.IndexOf("B505_TL_OWNREM", StringComparison.Ordinal) < 0 && L0.IndexOf("B505_TL_EDEAD", StringComparison.Ordinal) < 0 && L0.IndexOf("☠", StringComparison.Ordinal) < 0,
            "pos.TL42.log.step0.fourLivingEnemyTargetsOnly", L0);
        R.Ok(LS.IndexOf("按 truth logic 行序组合结算完成 1 步（damageHits=4）", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=4", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.TL42.log.summary.damageHits4", LS);
        R.Ok(CountLog(ctx, ev0, "结构化·TL42") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.TL42.oldTextPathNotRun", Tail(ctx, ev0, 16));
        ResetMine();
    }

    static void PosSAU38(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_SA_OWN3", 3, 6, 2));
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B505_SA_E2", 2, 6, 2));
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B505_SA_ANCHOR", 2, 8, 3)); anchor.Armor = 1;
        var e5 = PlaceReady(ctx, 1, 5, FakeUnit("B505_SA_E5", 2, 6, 2));
        if (own3 == null || e2 == null || anchor == null || e5 == null || h0 == null || h1 == null) { R.Ok(false, "pos.SAU38.setup", "null"); return; }
        string sigH0 = Rich(h0), sigH1 = Rich(h1), sigOwn = Rich(own3), sigE2 = Rich(e2), sigE5 = Rich(e5);
        int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayFromHand(ctx, Get(pool, "SAU38"), 3);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 1 && ctx.Players[0].Hand.Count == 0, "pos.SAU38.naturalPlay.OK.cost1.handLeft", "code=" + code + " energy=" + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health == 7 && anchor.IsAlive, "pos.SAU38.chosenTakes2minusArmour1=1", Stat(anchor));
        R.Ok(anchor.Armor == 1 && anchor.Attack == 2 && anchor.RangedAttack == 3 && anchor.MaxHealth == 8 && Tmp(anchor) == 0, "pos.SAU38.chosenArmourKept.dormantRange+2NeverApplied.rangedStays3", Stat(anchor));
        R.Ok(Rich(h0) == sigH0 && Rich(h1) == sigH1 && Rich(own3) == sigOwn && Rich(e2) == sigE2 && Rich(e5) == sigE5, "pos.SAU38.onlyChosenHit.othersInclWarlordsAndAdjacentUntouched", Stat(e2) + " | " + Stat(e5) + " | " + Stat(h1));
        R.Ok(Exec == 1 && Steps == 1 && Applied == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.SAU38.counters.exec1_steps1_applied1.buffed0", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.SAU38.zeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SAU38·step0"); int iS = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SAU38·tactic");
        string L0 = LogAt(ctx, i0), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && iS > i0 && CountAtomLines(ctx, ev0) == 2, "pos.SAU38.logs.step0_then_summaryOnly", "i0=" + i0 + " iS=" + iS + " " + Tail(ctx, ev0, 12));
        R.Ok(L0.IndexOf("组合步骤 0/1 doDamage 固定 2 点（ta30_chosen；truth 行序 0，先行解齐目标表再按序 Hurt）⇒ 命中 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_SA_ANCHOR", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 8→7", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_SA_E2", StringComparison.Ordinal) < 0, "pos.SAU38.log.step0.chosen8to7", L0);
        R.Ok(LS.IndexOf("结算完成 1 步（damageHits=1）", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0, "pos.SAU38.log.summary.damageHits1", LS);
        R.Ok(CountLog(ctx, ev0, "结构化·SAU38") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.SAU38.oldTextPathNotRun", Tail(ctx, ev0, 16));
        ResetMine();
    }

    static void PosParticleWhip(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "eb17cd22c6a5d7941a7456838d927ab1";
        var ctx = Ctx(pool, SeedBase + 30);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_PW_OWN3", 2, 6, 1));
        var e0u = PlaceReady(ctx, 1, 0, FakeUnit("B505_PW_E0", 2, 10, 2));
        var e1u = PlaceReady(ctx, 1, 1, FakeUnit("B505_PW_E1REM", 2, 5, 1)); e1u.IsRemnant = true;
        var anchor = PlaceReady(ctx, 1, 2, FakeUnit("B505_PW_ANCHOR", 3, 12, 5)); anchor.Armor = 2;
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_PW_E3", 2, 10, 2));
        var e5 = PlaceReady(ctx, 1, 5, FakeUnit("B505_PW_E5", 2, 10, 2));
        if (own3 == null || e0u == null || e1u == null || anchor == null || e3 == null || e5 == null || h0 == null || h1 == null) { R.Ok(false, "pos.eb17.setup", "null"); return; }
        string power0 = PowerSig(ctx); string names0 = NamesOnBoard(ctx); string sigH0 = Rich(h0); int hand1 = ctx.Players[1].Hand.Count, deck1 = ctx.Players[1].Deck.Count;
        int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayFromHand(ctx, Get(pool, id), 2);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 6 && ctx.Players[0].Hand.Count == 0, "pos.eb17.naturalPlay.OK.cost6.handLeft", "code=" + code + " energy=" + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health == 6 && anchor.IsAlive && anchor.Armor == 2, "pos.eb17.chosenRow0Takes8minusArmour2=6.armourKept", Stat(anchor));
        R.Ok(e1u.Health == 2 && e1u.IsAlive && e1u.IsRemnant, "pos.eb17.outerAdjacentRemnantRow1Takes3", Stat(e1u));
        R.Ok(e3.Health == 7 && e3.IsAlive, "pos.eb17.innerAdjacentRow1Takes3", Stat(e3));
        R.Ok(e0u.Health == 10 && e5.Health == 10 && h1.Health == 30 && h1.IsAlive && Rich(h0) == sigH0 && own3.Health == 6, "pos.eb17.farOtherWingEnemyWarlordOwnUnitsUntouched", Stat(e0u) + " | " + Stat(e5) + " | " + Stat(h1) + " | " + Stat(own3));
        R.Ok(anchor.Health == 6, "pos.eb17.chosenNotHitAgainByRow1AdjacencyExcludesAnchor", Stat(anchor));
        R.Ok(PowerSig(ctx) == power0, "pos.eb17.dormantMelee+1UntilPtsNeverApplied.allStatsMaxHpTempBuffsUnchanged", "before=" + power0 + " || after=" + PowerSig(ctx));
        R.Ok(NamesOnBoard(ctx) == names0 && ctx.Players[1].Hand.Count == hand1 && ctx.Players[1].Deck.Count == deck1, "pos.eb17.dormantSummonNullSlotNeverSummoned.boardOccupantsDeckHandUnchanged", NamesOnBoard(ctx));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.eb17.counters.exec1_steps2_applied3.buffed0", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.eb17.zeroRng.maxTargets1MirrorIgnoredNoRoll", "rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountAtomLines(ctx, ev0) == 3, "pos.eb17.logs.step0_step1_summaryOnly", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0, 16));
        R.Ok(L0.IndexOf("组合步骤 0/2 doDamage 固定 8 点（ta30_chosen；truth 行序 0，先行解齐目标表再按序 Hurt）⇒ 命中 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_PW_ANCHOR", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 12→6", StringComparison.Ordinal) >= 0, "pos.eb17.log.step0.chosen8armour12to6", L0);
        R.Ok(L1.IndexOf("组合步骤 1/2 doDamage 固定 3 点（ta110_adjacent_enemy_hmr；truth 行序 1，先行解齐目标表再按序 Hurt）⇒ 命中 2/2 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B505_PW_E1REM", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_PW_E3", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_PW_E1REM", StringComparison.Ordinal) < L1.IndexOf("B505_PW_E3", StringComparison.Ordinal)
            && L1.IndexOf("残骸", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_PW_ANCHOR", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_PW_E0", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_PW_E5", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_HERO1", StringComparison.Ordinal) < 0,
            "pos.eb17.log.step1.adjacentOuterRemnantThenInner.anchorFarOtherWingHeroExcluded", L1);
        R.Ok(LS.IndexOf("按 truth logic 行序组合结算完成 2 步（damageHits=3）", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("steps=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.eb17.log.summary.damageHits3", LS);
        R.Ok(CountLog(ctx, ev0, "结构化·" + id) == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0 && CountAtomLines(ctx, ev0) == 3 && CountLog(ctx, ev0, "召唤") == 0, "pos.eb17.oldTextPathAndSummonAbsent", Tail(ctx, ev0, 16));
        ResetMine();
    }

    static void PosMasterOfFleet(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "9238c27730a0c424288d46ed0f4a742c";
        var ctx = Ctx(pool, SeedBase + 40);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_MF_OWN3", 2, 6, 1));
        var e0u = PlaceReady(ctx, 1, 0, FakeUnit("B505_MF_E0", 2, 5, 4));
        var e1u = PlaceReady(ctx, 1, 1, FakeUnit("B505_MF_E1", 2, 5, 4));
        var anchor = PlaceReady(ctx, 1, 2, FakeUnit("B505_MF_ANCHOR", 2, 5, 3));
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_MF_E3", 2, 5, 4));
        var e5 = PlaceReady(ctx, 1, 5, FakeUnit("B505_MF_E5", 2, 5, 4));
        if (own3 == null || e0u == null || e1u == null || anchor == null || e3 == null || e5 == null || h0 == null || h1 == null) { R.Ok(false, "pos.9238.setup", "null"); return; }
        string power0 = PowerSig(ctx); string sigH0 = Rich(h0); int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayFromHand(ctx, Get(pool, id), 2);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0, "pos.9238.naturalPlay.OK.cost2.handLeft", "code=" + code + " energy=" + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health == 4 && anchor.IsAlive, "pos.9238.chosenRow0Takes1", Stat(anchor));
        R.Ok(e1u.Health == 4 && e3.Health == 4 && e1u.IsAlive && e3.IsAlive, "pos.9238.outerAndInnerAdjacentRow1EachTake1", Stat(e1u) + " | " + Stat(e3));
        R.Ok(anchor.Health == 4, "pos.9238.chosenTakes1OnlyNot2.adjacencyExcludesAnchorItself", Stat(anchor));
        R.Ok(e0u.Health == 5 && e5.Health == 5 && h1.Health == 30 && Rich(h0) == sigH0 && own3.Health == 6, "pos.9238.farOtherWingEnemyWarlordOwnUnitsUntouched", Stat(e0u) + " | " + Stat(e5) + " | " + Stat(h1) + " | " + Stat(own3));
        R.Ok(PowerSig(ctx) == power0, "pos.9238.dormantRange-2UntilPtsNeverApplied.noUnitRangedOrAnyStatDecreased", "before=" + power0 + " || after=" + PowerSig(ctx));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.9238.counters.exec1_steps2_applied3.buffed0", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.9238.zeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountAtomLines(ctx, ev0) == 3, "pos.9238.logs.step0_step1_summaryOnly", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0, 16));
        R.Ok(L0.IndexOf("组合步骤 0/2 doDamage 固定 1 点（ta30_chosen；truth 行序 0，先行解齐目标表再按序 Hurt）⇒ 命中 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_MF_ANCHOR", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 5→4", StringComparison.Ordinal) >= 0, "pos.9238.log.step0.chosenTa30MirrorEnemyHmrIgnoredHitOnce", L0);
        R.Ok(L1.IndexOf("组合步骤 1/2 doDamage 固定 1 点（ta110_adjacent_enemy_hmr；truth 行序 1，先行解齐目标表再按序 Hurt）⇒ 命中 2/2 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B505_MF_E1", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_MF_E3", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_MF_E1", StringComparison.Ordinal) < L1.IndexOf("B505_MF_E3", StringComparison.Ordinal)
            && L1.IndexOf("B505_MF_ANCHOR", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_MF_E0", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_MF_E5", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_HERO1", StringComparison.Ordinal) < 0,
            "pos.9238.log.step1.adjacentOuterThenInner.anchorFarOtherWingHeroExcluded", L1);
        R.Ok(LS.IndexOf("按 truth logic 行序组合结算完成 2 步（damageHits=3）", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("steps=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.9238.log.summary.damageHits3", LS);
        R.Ok(CountLog(ctx, ev0, "结构化·" + id) == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.9238.oldTextPathNotRun", Tail(ctx, ev0, 16));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeDormantNeverAppliedFullRound(OwnerAssertReporter R, List<CardDef> pool)
    {
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            ResetMine();
            string id = ExpectedIds[k]; var card = Get(pool, id);
            var ctx = Ctx(pool, SeedBase + 1000 + k);
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_DORM_OWN3", 2, 8, 2));
            var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B505_DORM_E2", 2, 10, 2));
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_DORM_E3", 2, 10, 3));
            var e1u = PlaceReady(ctx, 1, 1, FakeUnit("B505_DORM_E1REM", 2, 6, 1)); e1u.IsRemnant = true;
            if (card == null || own3 == null || e2 == null || e3 == null || e1u == null || h0 == null || h1 == null) { R.Ok(false, "edge.dormant." + id + ".setup", "null"); continue; }
            string power0 = PowerSig(ctx);
            int target = RequiredTargeted(k) ? 3 : -1;
            int code = PlayFromHand(ctx, card, target);
            string afterCast = BoardSig(ctx);
            int expApplied = k == 0 ? 3 : k == 1 ? 1 : k == 2 ? 4 : 3;   // 9238: h1+adj2? anchor slot3 -> row0 chosen1 + row1 e2+h1 =3 ; TL42: h1,e3,e2,e1rem=4 ; eb17: anchor+e2+h1=3 ; SAU38: anchor=1
            R.Ok(code == RuleCodes.OK && PowerSig(ctx) == power0, "edge.dormant." + id + ".afterCast.noAttackRangeArmourMaxHpTempBuffChange", "code=" + code + " diff=" + (PowerSig(ctx) == power0 ? "none" : PowerSig(ctx)));
            R.Ok(Exec == 1 && Steps == ExpectedRows[k] && Applied == expApplied && Buffed == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && Tmp(h0) == 0 && Tmp(h1) == 0 && Tmp(own3) == 0 && Tmp(e2) == 0 && Tmp(e3) == 0 && Tmp(e1u) == 0, "edge.dormant." + id + ".counters.applied" + expApplied + ".noTempBuffs", Counters());
            EndAndPump(ctx);
            R.Ok(BoardSig(ctx) == afterCast, "edge.dormant." + id + ".afterCasterEndTurn.boardExactlyAsAfterCast", "diff=" + (BoardSig(ctx) == afterCast ? "none" : BoardSig(ctx)));
            BeginAndPump(ctx); R.Ok(BoardSig(ctx) == afterCast, "edge.dormant." + id + ".opponentTurnStart.boardExactlyAsAfterCast", "diff=" + (BoardSig(ctx) == afterCast ? "none" : BoardSig(ctx)));
            EndAndPump(ctx); R.Ok(BoardSig(ctx) == afterCast, "edge.dormant." + id + ".opponentTurnEnd.boardExactlyAsAfterCast", "diff=" + (BoardSig(ctx) == afterCast ? "none" : BoardSig(ctx)));
            BeginAndPump(ctx);
            R.Ok(BoardSig(ctx) == afterCast && PowerSig(ctx) == power0 && Exec == 1 && Steps == ExpectedRows[k] && Applied == expApplied && Buffed == 0 && Declined == 0 && Drift == 0, "edge.dormant." + id + ".casterNextTurnStart.neverAppliedNeverExpiredCountersUnchanged", "diff=" + (BoardSig(ctx) == afterCast ? "none" : BoardSig(ctx)) + " " + Counters());
            ResetMine();
        }
    }
    static bool RequiredTargeted(int k) { return ExpectedTargeted[k] != 0; }

    static void Edge9238ChosenOwnUnitMirrorIgnored(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "9238c27730a0c424288d46ed0f4a742c";
        var ctx = Ctx(pool, SeedBase + 1101);
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_MIR_OWN3", 2, 10, 4));
        var own2 = PlaceReady(ctx, 0, 2, FakeUnit("B505_MIR_OWN2", 2, 10, 3));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_MIR_E3", 2, 10, 2));
        if (own3 == null || own2 == null || e3 == null || h0 == null || h1 == null) { R.Ok(false, "edge.9238.mirror.setup", "null"); return; }
        int h0Hp = h0.Health, h1Hp = h1.Health; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = Direct(ctx, 0, Get(pool, id), own3, out fired);
        R.Ok(claimed && fired == 1 && own3.Health == 9 && own3.IsAlive && own2.Health == 10 && h0.Health == h0Hp && h1.Health == h1Hp && e3.Health == 10, "edge.9238.directFriendlyChosen.ta30IgnoresEnemyHmrMirror.hitsChosenOwnUnit1Only", "claimed=" + claimed + " fired=" + fired + " OWN3 " + Stat(own3) + " OWN2 " + Stat(own2));
        R.Ok(own3.Attack == 2 && own3.RangedAttack == 4 && own3.Armor == 0 && own3.MaxHealth == 10 && Tmp(own3) == 0 && own2.RangedAttack == 3 && Tmp(own2) == 0, "edge.9238.dormantRange-2NotAppliedEvenToChosenOwnUnit", Stat(own3) + " | " + Stat(own2));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.9238.mirror.counters.applied1.rng0", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); string LS = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
        R.Ok(L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_MIR_OWN3", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("目标表为空", StringComparison.Ordinal) >= 0 && LS.IndexOf("damageHits=1", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 3, "edge.9238.mirror.logs.row0ChosenHit.row1EnemyFilterRejectsFriendlyAdjacency", L0 + " || " + L1 + " || " + LS);
        ResetMine();
    }

    static void EdgeEb17ChosenOwnUnitMirrorIgnored(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "eb17cd22c6a5d7941a7456838d927ab1";
        var ctx = Ctx(pool, SeedBase + 1102);
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_PWM_OWN3", 2, 12, 4));
        var own2 = PlaceReady(ctx, 0, 2, FakeUnit("B505_PWM_OWN2", 2, 10, 3));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_PWM_E3", 2, 10, 2));
        if (own3 == null || own2 == null || e3 == null || h0 == null || h1 == null) { R.Ok(false, "edge.eb17.mirror.setup", "null"); return; }
        int h0Hp = h0.Health, h1Hp = h1.Health; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = Direct(ctx, 0, Get(pool, id), own3, out fired);
        R.Ok(claimed && fired == 1 && own3.Health == 4 && own3.IsAlive && own2.Health == 10 && h0.Health == h0Hp && h1.Health == h1Hp && e3.Health == 10, "edge.eb17.directFriendlyChosen.ta30IgnoresDormantMaxTargets1.hitsChosen8Only", "claimed=" + claimed + " fired=" + fired + " OWN3 " + Stat(own3) + " OWN2 " + Stat(own2));
        R.Ok(own3.Attack == 2 && own3.RangedAttack == 4 && Tmp(own3) == 0 && own2.Attack == 2 && Tmp(own2) == 0 && ctx.RandomNumbersIndex == ri0, "edge.eb17.directFriendlyChosen.dormantMelee+1NotApplied.rng0DespiteMaxTargets1Mirror", Stat(own3) + " | rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "edge.eb17.mirror.counters.applied1", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); string LS = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
        R.Ok(L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 12→4", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LS.IndexOf("damageHits=1", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 3, "edge.eb17.mirror.logs.row0Chosen8.row1EnemyFilterZero", L0 + " || " + L1 + " || " + LS);
        ResetMine();
    }

    static void EdgeEb17LethalInnerAnchor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "eb17cd22c6a5d7941a7456838d927ab1";
        var ctx = Ctx(pool, SeedBase + 1103);
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_PWL_OWN3", 2, 8, 1));
        var h1 = ctx.Players[1].Warlord;
        var far = PlaceReady(ctx, 1, 1, FakeUnit("B505_PWL_FAR", 2, 10, 2));
        var outer = PlaceReady(ctx, 1, 2, FakeUnit("B505_PWL_OUTER", 2, 10, 2));
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B505_PWL_ANCHOR", 3, 5, 4));
        var r5 = PlaceReady(ctx, 1, 5, FakeUnit("B505_PWL_R5", 2, 10, 2));
        if (own3 == null || far == null || outer == null || anchor == null || r5 == null || h1 == null) { R.Ok(false, "edge.eb17.lethal.setup", "null"); return; }
        string ownSig = Rich(own3); int anchorAtk = anchor.Attack, outerRng = outer.RangedAttack; int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayFromHand(ctx, Get(pool, id), 3);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 6, "edge.eb17.lethal.naturalPlay.OK.cost6", "code=" + code + " energy=" + ctx.Players[0].Energy + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health <= 0 && !anchor.IsAlive, "edge.eb17.lethal.innerAnchorDiesInRow0(8>=5)", Stat(anchor));
        R.Ok(outer.Health == 7 && outer.IsAlive, "edge.eb17.lethal.outerNeighbourStillTakes3AfterAnchorDied", Stat(outer));
        R.Ok(h1.Health == 27 && h1.IsAlive, "edge.eb17.lethal.enemyWarlordIsInnerAdjacentStillTakes3AfterAnchorDied", "hero1 " + Stat(h1));
        R.Ok(far.Health == 10 && r5.Health == 10 && Rich(own3) == ownSig, "edge.eb17.lethal.farOtherWingOwnUnitUntouched", Stat(far) + " | " + Stat(r5) + " | " + Stat(own3));
        R.Ok(anchor.Attack == anchorAtk && outer.RangedAttack == outerRng && Tmp(outer) == 0 && Tmp(h1) == 0 && Tmp(own3) == 0, "edge.eb17.lethal.dormantMelee+1NeverAppliedToAnyHitter", "anchor " + Stat(anchor) + " | outer " + Stat(outer));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.eb17.lethal.counters.exec1_steps2_applied3.rng0", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); string LS = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
        R.Ok(L0.IndexOf("固定 8 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_PWL_ANCHOR", StringComparison.Ordinal) >= 0 && L0.IndexOf("☠", StringComparison.Ordinal) >= 0, "edge.eb17.lethal.log.step0.anchorKilled", L0);
        R.Ok(L1.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_PWL_OUTER", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_HERO1", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_PWL_OUTER", StringComparison.Ordinal) < L1.IndexOf("B505_HERO1", StringComparison.Ordinal)
            && L1.IndexOf("B505_PWL_ANCHOR", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_PWL_FAR", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_PWL_R5", StringComparison.Ordinal) < 0 && L1.IndexOf("已死/已离场略过", StringComparison.Ordinal) < 0,
            "edge.eb17.lethal.log.step1.presetTableStillHitsOuterThenHero.anchorNotInOwnAdjacency", L1);
        R.Ok(LS.IndexOf("结算完成 2 步（damageHits=3）", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 3, "edge.eb17.lethal.log.summary.damageHits3", LS);
        ResetMine();
    }

    static void Edge9238HeroAnchor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        const string id = "9238c27730a0c424288d46ed0f4a742c";
        var ctx = Ctx(pool, SeedBase + 1104);
        var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_MFH_OWN3", 2, 6, 1));
        var h1 = ctx.Players[1].Warlord;
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B505_MFH_E2", 2, 5, 4));
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_MFH_E3", 2, 5, 4));
        var e5 = PlaceReady(ctx, 1, 5, FakeUnit("B505_MFH_E5", 2, 5, 4));
        var e6 = PlaceReady(ctx, 1, 6, FakeUnit("B505_MFH_E6", 2, 5, 4));
        if (own3 == null || e2 == null || e3 == null || e5 == null || e6 == null || h1 == null) { R.Ok(false, "edge.9238.hero.setup", "null"); return; }
        string power0 = PowerSig(ctx); int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayFromHand(ctx, Get(pool, id), BoardSpec.WarlordSlot);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 2, "edge.9238.hero.naturalPlayAtEnemyWarlord.OK.cost2", "code=" + code + " energy=" + ctx.Players[0].Energy + " " + Tail(ctx, ev0));
        R.Ok(h1.Health == 29 && h1.IsAlive, "edge.9238.hero.enemyWarlordChosenTakesRow0OneOnly", "hero1 " + Stat(h1));
        R.Ok(e3.Health == 4 && e5.Health == 4 && e3.IsAlive && e5.IsAlive, "edge.9238.hero.leftInnerThenRightInnerAdjacentEachTake1", Stat(e3) + " | " + Stat(e5));
        R.Ok(e2.Health == 5 && e6.Health == 5 && own3.Health == 6, "edge.9238.hero.outerWingUnitsAndOwnMinionUntouched", Stat(e2) + " | " + Stat(e6) + " | " + Stat(own3));
        R.Ok(PowerSig(ctx) == power0, "edge.9238.hero.dormantRange-2NeverApplied", "before=" + power0 + " || after=" + PowerSig(ctx));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.9238.hero.counters.applied3WarlordTakes1Only.rng0", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); string LS = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
        R.Ok(L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_HERO1", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 30→29", StringComparison.Ordinal) >= 0, "edge.9238.hero.log.step0.warlord30to29", L0);
        R.Ok(L1.IndexOf("ta110_adjacent_enemy_hmr", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_MFH_E3", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_MFH_E5", StringComparison.Ordinal) >= 0 && L1.IndexOf("B505_MFH_E3", StringComparison.Ordinal) < L1.IndexOf("B505_MFH_E5", StringComparison.Ordinal)
            && L1.IndexOf("B505_MFH_E2", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_MFH_E6", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_HERO1", StringComparison.Ordinal) < 0 && L1.IndexOf("B505_MFH_OWN3", StringComparison.Ordinal) < 0, "edge.9238.hero.log.step1.leftInnerThenRightInnerWarlordNotInOwnAdjacency", L1);
        R.Ok(LS.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 3, "edge.9238.hero.log.summary.damageHits3", LS);
        ResetMine();
    }

    static void EdgeDirectNullChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        int[] idx = { 0, 1, 3 };
        for (int q = 0; q < idx.Length; q++)
        {
            int k = idx[q]; ResetMine();
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            var ctx = Ctx(pool, SeedBase + 1200 + q);
            var h1 = ctx.Players[1].Warlord; h1.Health = 30;
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_NULL_E3", 2, 10, 2));
            var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B505_NULL_E2", 2, 10, 2));
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_NULL_OWN3", 2, 10, 2));
            if (e3 == null || e2 == null || own3 == null || h1 == null) { R.Ok(false, "edge." + id + ".nullChosen.setup", "null"); continue; }
            string before = FullSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = Direct(ctx, 0, Get(pool, id), null, out fired);
            R.Ok(claimed && fired == 0, "edge." + id + ".nullChosen.claimedFired0", "claimed=" + claimed + " fired=" + fired);
            R.Ok(Exec == 1 && Steps == n && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge." + id + ".nullChosen.exec1_steps" + n + "_applied0_declined1", Counters());
            R.Ok(FullSig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == n + 1, "edge." + id + ".nullChosen.zeroStateZeroRng.atomLines" + (n + 1), "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " " + Tail(ctx, ev0, 8));
            string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[" + AtomOf(k) + "]·" + id + "·tactic"));
            bool logs = L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L0.IndexOf("目标表为空", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0;
            if (n == 2) { string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); logs &= L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("目标表为空", StringComparison.Ordinal) >= 0; }
            R.Ok(logs, "edge." + id + ".nullChosen.logs.allRowsEmpty.damageHits0", L0 + " || " + LE);
            ResetMine();
        }
    }

    static void EdgeDeadChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        int[] idx = { 0, 1, 3 };
        for (int q = 0; q < idx.Length; q++)
        {
            int k = idx[q]; ResetMine();
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            var ctx = Ctx(pool, SeedBase + 1300 + q);
            var h1 = ctx.Players[1].Warlord; h1.Health = 30;
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_DEAD_E3", 2, 10, 2));
            var dead = PlaceReady(ctx, 1, 2, FakeUnit("B505_DEAD_CHOSEN", 2, 10, 2)); dead.Health = 0;
            var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B505_DEAD_E1", 2, 10, 2));
            if (e3 == null || dead == null || e1 == null || h1 == null) { R.Ok(false, "edge." + id + ".deadChosen.setup", "null"); continue; }
            string before = FullSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
            bool claimed = Direct(ctx, 0, Get(pool, id), dead, out fired);
            R.Ok(claimed && fired == 0 && FullSig(ctx) == before, "edge." + id + ".deadChosen.claimedFired0.zeroState", "claimed=" + claimed + " fired=" + fired + " diff=" + (FullSig(ctx) == before ? "none" : FullSig(ctx)));
            R.Ok(Exec == 1 && Steps == n && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0 && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == n + 1, "edge." + id + ".deadChosen.exec1_steps" + n + "_applied0_declined1.rng0.atomLines" + (n + 1), Counters() + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[" + AtomOf(k) + "]·" + id + "·tactic"));
            bool logs = L0.IndexOf("命中 0/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_DEAD_CHOSEN 已死/已离场略过", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0;
            if (n == 2) { string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); logs &= L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("目标表为空", StringComparison.Ordinal) >= 0; }
            R.Ok(logs, "edge." + id + ".deadChosen.logs.row0SkipsDead.row1NoLivingAnchor", L0 + " || " + LE);
            ResetMine();
        }
    }

    static void EdgeTL42NoEnemiesAndIgnoresChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) 敌方督军已死且无任何敌方部队/残骸：自然出牌仍扣费、合法 0 目标 Exec1 Steps1 Applied0 Declined1。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1401);
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; h1.Health = 0;
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_TLZ_OWN3", 2, 6, 2));
            if (own3 == null || h0 == null || h1 == null) { R.Ok(false, "edge.TL42.zero.setup", "null"); }
            else
            {
                string boardBefore = BoardSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, e0 = ctx.Players[0].Energy;
                int code = PlayFromHand(ctx, Get(pool, "TL42"), -1);
                string afterBoard = BoardSig(ctx);
                R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Deck.Count == 26, "edge.TL42.zeroTargets.naturalPlayOK.costStillPaid2", "code=" + code + " energy=" + e0 + "→" + ctx.Players[0].Energy + " " + Tail(ctx, ev0));
                R.Ok(afterBoard == boardBefore && afterBoard.IndexOf("B505_TLZ_OWN3", StringComparison.Ordinal) >= 0 && h1.Health == 0 && own3.Health == 6 && ctx.RandomNumbersIndex == ri0, "edge.TL42.zeroTargets.noBoardChange.zeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " boardDiff=" + (afterBoard == boardBefore ? "none" : afterBoard));
                R.Ok(Exec == 1 && Steps == 1 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge.TL42.zeroTargets.claimedCounted.exec1_steps1_applied0_declined1", Counters());
                string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TL42·step0")); string LS = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TL42·tactic"));
                R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L0.IndexOf("目标表为空", StringComparison.Ordinal) >= 0 && LS.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 2, "edge.TL42.zeroTargets.logs.emptyTable.damageHits0", L0 + " || " + LS);
            }
        }
        // (b) 非点定 ta10：直调故意塞友方 chosen 也被无视，只打敌方全体（含督军/残骸），己方不动。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1402);
            var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_TLI_OWN3", 2, 6, 2));
            var ownRem = PlaceReady(ctx, 0, 2, FakeUnit("B505_TLI_OWNREM", 2, 4, 1)); ownRem.IsRemnant = true;
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_TLI_E3", 2, 6, 2));
            var eRem = PlaceReady(ctx, 1, 2, FakeUnit("B505_TLI_EREM", 2, 4, 1)); eRem.IsRemnant = true;
            if (own3 == null || ownRem == null || e3 == null || eRem == null || h0 == null || h1 == null) { R.Ok(false, "edge.TL42.ignoreChosen.setup", "null"); }
            else
            {
                string sigOwn = Rich(own3) + " || " + Rich(ownRem) + " || " + Rich(h0); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
                bool claimed = Direct(ctx, 0, Get(pool, "TL42"), own3, out fired);
                R.Ok(claimed && fired == 3 && h1.Health == 29 && e3.Health == 5 && eRem.Health == 3 && Rich(own3) + " || " + Rich(ownRem) + " || " + Rich(h0) == sigOwn, "edge.TL42.directFriendlyChosenIgnored.enemyHeroMinionRemnantTake1.ownUntouched", "claimed=" + claimed + " fired=" + fired + " " + Stat(e3) + " | " + Stat(eRem) + " | " + Stat(h1));
                R.Ok(Exec == 1 && Steps == 1 && Applied == 3 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.TL42.ignoreChosen.counters.applied3.rng0", Counters());
                string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TL42·step0"));
                R.Ok(L0.IndexOf("命中 3/3", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_TLI_OWN3", StringComparison.Ordinal) < 0 && L0.IndexOf("B505_TLI_OWNREM", StringComparison.Ordinal) < 0 && L0.IndexOf("B505_TLI_E3", StringComparison.Ordinal) >= 0 && L0.IndexOf("B505_TLI_EREM", StringComparison.Ordinal) >= 0 && CountAtomLines(ctx, ev0) == 2, "edge.TL42.ignoreChosen.log.onlyEnemies", L0);
            }
        }
        ResetMine();
    }

    static void EdgeRepeatCast(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) TL42 同局连打两张：敌方三目标各再 -1；计数累计 exec2 steps2 applied6；费用 -4；RNG0。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1501);
            var h1 = ctx.Players[1].Warlord;
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_TLR_E3", 2, 6, 2));
            var eRem = PlaceReady(ctx, 1, 2, FakeUnit("B505_TLR_EREM", 2, 4, 1)); eRem.IsRemnant = true;
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_TLR_OWN3", 2, 6, 2));
            if (e3 == null || eRem == null || own3 == null || h1 == null) { R.Ok(false, "edge.TL42.repeat.setup", "null"); }
            else
            {
                string ownSig = Rich(own3); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
                int c1 = PlayFromHand(ctx, Get(pool, "TL42"), -1);
                R.Ok(c1 == RuleCodes.OK && h1.Health == 29 && e3.Health == 5 && eRem.Health == 3 && Exec == 1 && Steps == 1 && Applied == 3 && ctx.Players[0].Energy == 18 && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 2, "edge.TL42.repeat.cast1.threeEnemiesMinus1.applied3.energy18", Stat(e3) + " | " + Stat(eRem) + " | " + Stat(h1) + " " + Counters());
                int ev1 = ctx.Events.Count;
                int c2 = PlayFromHand(ctx, Get(pool, "TL42"), -1);
                R.Ok(c2 == RuleCodes.OK && h1.Health == 28 && e3.Health == 4 && eRem.Health == 2 && eRem.IsRemnant && eRem.IsAlive && Rich(own3) == ownSig, "edge.TL42.repeat.cast2.threeEnemiesMinus2Total.ownUntouched", Stat(e3) + " | " + Stat(eRem) + " | " + Stat(h1));
                R.Ok(Exec == 2 && Steps == 2 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.Players[0].Energy == 16 && ctx.RandomNumbersIndex == ri0, "edge.TL42.repeat.cumulative.exec2_steps2_applied6.energy16.rng0", Counters() + " energy=" + ctx.Players[0].Energy);
                string LS = LogAt(ctx, LogIdx(ctx, ev1, "原子引擎[FixedDamage]·TL42·tactic"));
                R.Ok(CountAtomLines(ctx, ev1) == 2 && LS.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=6", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0, "edge.TL42.repeat.secondCastSummary.countersCumulative", LS);
            }
        }
        // (b) eb17 同局连打两张点定同一锚点：锚点 20→12→4（每次 8），相邻两敌各 10→7→4（每次 3）；休眠 melee+1 始终不施加；无召唤；累计 exec2 steps4 applied6；费用 -12；RNG0。
        ResetMine();
        {
            const string id = "eb17cd22c6a5d7941a7456838d927ab1";
            var ctx = Ctx(pool, SeedBase + 1502);
            var h1 = ctx.Players[1].Warlord;
            var anchor = PlaceReady(ctx, 1, 2, FakeUnit("B505_PWR_ANCHOR", 3, 20, 5));
            var e1u = PlaceReady(ctx, 1, 1, FakeUnit("B505_PWR_E1", 2, 10, 2));
            var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B505_PWR_E3", 2, 10, 2));
            var own3 = PlaceReady(ctx, 0, 3, FakeUnit("B505_PWR_OWN3", 2, 6, 1));
            if (anchor == null || e1u == null || e3 == null || own3 == null || h1 == null) { R.Ok(false, "edge.eb17.repeat.setup", "null"); }
            else
            {
                string names0 = NamesOnBoard(ctx); string ownSig = Rich(own3); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
                int c1 = PlayFromHand(ctx, Get(pool, id), 2);
                R.Ok(c1 == RuleCodes.OK && anchor.Health == 12 && e1u.Health == 7 && e3.Health == 7 && h1.Health == 30 && Exec == 1 && Steps == 2 && Applied == 3 && Buffed == 0 && ctx.Players[0].Energy == 14 && ctx.RandomNumbersIndex == ri0 && Tmp(anchor) == 0 && anchor.Attack == 3 && Tmp(e1u) == 0 && Tmp(e3) == 0 && CountAtomLines(ctx, ev0) == 3, "edge.eb17.repeat.cast1.anchor20to12.adjacent10to7.applied3.energy14.noDormantBuffApplied", Stat(anchor) + " | " + Stat(e1u) + " | " + Stat(e3) + " " + Counters());
                int ev1 = ctx.Events.Count;
                int c2 = PlayFromHand(ctx, Get(pool, id), 2);
                R.Ok(c2 == RuleCodes.OK && anchor.Health == 4 && anchor.IsAlive && e1u.Health == 4 && e3.Health == 4 && h1.Health == 30 && Rich(own3) == ownSig, "edge.eb17.repeat.cast2.anchorTo4.adjacentTo4.heroOwnUntouched", Stat(anchor) + " | " + Stat(e1u) + " | " + Stat(e3));
                R.Ok(anchor.Attack == 3 && anchor.RangedAttack == 5 && Tmp(anchor) == 0 && Tmp(e1u) == 0 && Tmp(e3) == 0 && e1u.Attack == 2 && e3.Attack == 2, "edge.eb17.repeat.cast2.dormantMelee+1NeverApplied", Stat(anchor) + " | " + Stat(e1u) + " | " + Stat(e3));
                R.Ok(NamesOnBoard(ctx) == names0 && ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Deck.Count == 26, "edge.eb17.repeat.cast2.noSummonBoardOccupantsUnchanged", NamesOnBoard(ctx));
                R.Ok(Exec == 2 && Steps == 4 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.Players[0].Energy == 8 && ctx.RandomNumbersIndex == ri0, "edge.eb17.repeat.cumulative.exec2_steps4_applied6.energy8.rng0", Counters() + " energy=" + ctx.Players[0].Energy);
                string LS = LogAt(ctx, LogIdx(ctx, ev1, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
                R.Ok(CountAtomLines(ctx, ev1) == 3 && LS.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("applied=6", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=0", StringComparison.Ordinal) >= 0, "edge.eb17.repeat.secondCastSummary.countersCumulative", LS);
            }
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG — 错入口 / 邻形不认领 / 运行期投影漂移 / truth 漂移
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1901);
        var chosen = PlaceReady(ctx, 1, 3, FakeUnit("B505_NEG_TGT", 2, 14, 3));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B505_NEG_OWN", 2, 14, 2));
        if (chosen == null || own == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sig = FullSig(ctx); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        string[] kws = { "regiment", "penitence", "ecstasy", "ambush" };
        // (a) v11 四张战术都是正文路（Keyword=null）：走关键词队列体入口一律 false 零计数零状态零日志零 RNG。
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var card = Get(pool, id);
            bool anyClaimed = false; int anyFired = 0;
            var fakeCarrier = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
            for (int w = 0; w < kws.Length; w++) { int firedK; if (RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, kws[w], chosen, out firedK)) anyClaimed = true; anyFired += firedK; }
            R.Ok(card != null && !anyClaimed && anyFired == 0 && ZeroCounts() && FullSig(ctx) == sig && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0, "neg.keywordEntry.v11TacticNotClaimed." + id, "anyClaimed=" + anyClaimed + " fired=" + anyFired + " " + Counters());
        }
        // (b) 反向：关键词/部队路原子卡走战术入口一律 false 零计数零状态零日志零 RNG。
        string[] units = { "AM25", "EC7", "SOR27", "GSC69", "AM29", "EC5", "GSC28" };
        for (int i = 0; i < units.Length; i++)
        {
            var c = Get(pool, units[i]); int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = Direct(ctx, 0, c, chosen, out firedT);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && FullSig(ctx) == sig && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0, "neg.tacticEntry.rejectsKeywordUnit." + units[i], "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (c) 邻形/其它 owner 战术：v11 不认领，直调战术入口 false 零计数零状态零日志零 RNG。
        //     会话513 最小原位适配：UM37 现由 damage2 新帧 TacticDamageBulk.Damage 正当整卡认领并真结算（fired=1 固定4伤；正例见 B559），已移出本负向邻表（原在列会真实改血+写3条日志并级联污染后续全部条目与 invalidOwner/nullCard 基线）；v11 谓词面仍不认领它。其余原 41 项不变。
        //     会话514 最小原位适配：GOF99 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当认领并真结算（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait，正例见 B562），移出负向邻表（原在列会真实结算并级联污染后续邻例与 invalidOwner/nullCard 基线）；SOR31 已在列，原位换仍未被任何 owner 认领的真卡 SOR48（B526 拒认环成员：abilities=2/maxTargets=3 非单 ability 帧形，实测零计数零状态），其余原 41 项不变。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领并真结算（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait；正例见 B566），移出本 v11 负向邻表（原在列会真结算并级联污染后续邻例及 invalidOwner/nullCard 基线）；原位换仍未收编真卡 SAU58（B513 负例实测未认领、零计数零状态），邻表条数/断言行数不变。
        string[] neighbors =
        {
            "SOR31", "SOR8", "GSC72", "ASH21", "EC29", "SW33",
            "GOF100", "AM14", "AM37", "SW43", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "BL50", "GOF34", "ASH63", "SOR48", "SAU58", "GOF43",
            "GOF52", "SW56", "GSC45", "EC23", "TAU42", "GOF60", "DA24", "AM67", "UM72", "BL39", "BL40", "GOF4", "GOF74", "GOF85", "TL68", "UM80", "SOR54", "SOR56", "ASH64",
        };
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]); int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = Direct(ctx, 0, c, chosen, out firedT);
            var s11 = c == null ? null : RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && FullSig(ctx) == sig && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0 && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && Empty(s11), "neg.tacticEntry.v11NotOursNeighbour." + neighbors[i], c == null ? "missing" : "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (d) 旧 lane 卡不被 v11 认领（谓词面；执行归各自旧 lane，不在此直调）
        for (int i = 0; i < 4; i++)
        {
            var c = Get(pool, ExpectedIds[i]);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) && RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c), "neg.predicates.v11CardOnlyOwnedByV11." + ExpectedIds[i], "cross-lane predicates");
        }
        // (e) owner 非法（2 / -1）：直调战术入口 false 零计数零状态零日志零 RNG。
        int[] badOwners = { 2, -1 };
        for (int i = 0; i < badOwners.Length; i++)
        {
            int firedBad; bool claimedBad = Direct(ctx, badOwners[i], Get(pool, "SAU38"), chosen, out firedBad);
            R.Ok(!claimedBad && firedBad == 0 && ZeroCounts() && FullSig(ctx) == sig && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0, "neg.tacticEntry.invalidOwner" + badOwners[i] + ".rejected", "claimed=" + claimedBad + " fired=" + firedBad + " " + Counters());
        }
        // (f) null card：false 零计数零状态零日志零 RNG。
        {
            int firedNull; bool claimedNull = Direct(ctx, 0, null, chosen, out firedNull);
            R.Ok(!claimedNull && firedNull == 0 && ZeroCounts() && FullSig(ctx) == sig && CountAtomLines(ctx, ev0) == 0, "neg.tacticEntry.nullCard.rejected", "claimed=" + claimedNull + " fired=" + firedNull + " " + Counters());
        }
        ResetMine();
    }

    // ── 运行期投影漂移（Drift+1 整卡回落 → 还原后重新认领）──────────────────────────────────────────────
    delegate Action RuntimeMut(CardDef c);
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);

    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo LevelDictField = typeof(CardDef).GetField("_abilityLevelCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ActingDictField = typeof(CardDef).GetField("_abilityActingCriteria", BindingFlags.NonPublic | BindingFlags.Instance);

    static RuntimeMut RM_Row(int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityRowsOf(0)[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
    }
    static RuntimeMut RM_Index(int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
    }
    static RuntimeMut RM_BuffInt(int lg, string field, int v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_BuffStr(int lg, string field, string v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_BuffLong(int lg, string field, long v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); long old = (long)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_BuffBool(int lg, string field, bool v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); bool old = (bool)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_Crit(int lg, string field, int v)
    {
        return c => { var s = CritOf(c, lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_CritArr(int lg, string field, string[] v)
    {
        return c => { var s = CritOf(c, lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); var old = (string[])fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_Dmg(int lg, string field, int v)
    {
        return c => { var d = c.AbilityDamageAt(0, lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); };
    }
    static RuntimeMut RM_SummonInt(int lg, string field, int v)
    {
        return c => { var s = c.AbilitySummonAt(0, lg); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_SummonIds(int lg, string[] v)
    {
        return c => { var s = c.AbilitySummonAt(0, lg); var old = s.UnitsToSummon; s.UnitsToSummon = v; return () => s.UnitsToSummon = old; };
    }
    static RuntimeMut RM_Targeted(int v)
    {
        return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); };
    }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows)
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("CardDatabase._abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = rows;
            return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); };
        };
    }
    static RuntimeMut RM_BuffMapNull()
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("CardDatabase._abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = null;
            return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); };
        };
    }
    static RuntimeMut RM_HealInject() { return c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); return () => c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); }; }
    static RuntimeMut RM_ManaInject() { return c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); }; }
    static RuntimeMut RM_LevelInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)LevelDictField.GetValue(c); d[1] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(1); };
    }
    static RuntimeMut RM_ActingInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)ActingDictField.GetValue(c); d[0] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(0); };
    }
    static RuntimeMut RM_CondAdd()
    {
        return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); };
    }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var chosen = PlaceReady(ctx, 1, 3, FakeUnit("B505_RD_CHOSEN", 2, 14, 3));
        var foe = PlaceReady(ctx, 0, 3, FakeUnit("B505_RD_OWN", 2, 14, 2));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, id);
        if (chosen == null || foe == null || h0 == null || h1 == null || card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null id=" + id); return; }
        string before = FullSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; string why = ""; string err = null; Action undo = null;
        try { undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = Direct(ctx, 0, card, chosen, out fired); why = Counters(); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = FullSig(ctx);
        R.Ok(err == null && !claimed && fired == 0 && NoRunCounts() && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0, "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + why + " stateDiff=" + (after == before ? "none" : "CHANGED"));
        bool restored = RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(card);
        R.Ok(restored && Drift == 1 && NoRunCounts() && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 2000;
        var cases = new List<KeyValuePair<string, RuntimeMut>>();
        Action<string, RuntimeMut> add = (name, mut) => cases.Add(new KeyValuePair<string, RuntimeMut>(name, mut));

        // ── 整卡头 Targeted ──
        for (int k = 0; k < ExpectedIds.Length; k++) add(ExpectedIds[k] + "_targetedFlip", RM_Targeted(1 - ExpectedTargeted[k]));

        // ── trigger 行 / 索引：逐卡逐行六格 {Ca,Ab,Lg,Pa,Trigger,TriggerValue} ──
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                add(id + "_row" + i + "_Ca10to30", RM_Row(i, "Ca", 30));
                add(id + "_row" + i + "_Ab0to1", RM_Row(i, "Ab", 1));
                add(id + "_row" + i + "_Lg" + i + "to" + (i == 0 ? 1 : 0), RM_Row(i, "Lg", (i == 0 ? 1 : 0)));
                add(id + "_row" + i + "_Pa0to10", RM_Row(i, "Pa", 10));
                add(id + "_row" + i + "_Trigger0to1", RM_Row(i, "Trigger", 1));
                add(id + "_row" + i + "_TriggerValue0to1", RM_Row(i, "TriggerValue", 1));
                add(id + "_idx" + i + "_Ca10to30", RM_Index(i, "Ca", 30));
                add(id + "_idx" + i + "_Ab0to1", RM_Index(i, "Ab", 1));
                add(id + "_idx" + i + "_Lg" + i + "to" + (i == 0 ? 1 : 0), RM_Index(i, "Lg", (i == 0 ? 1 : 0)));
                add(id + "_idx" + i + "_Pa0to10", RM_Index(i, "Pa", 10));
                add(id + "_idx" + i + "_Trigger0to1", RM_Index(i, "Trigger", 1));
                add(id + "_idx" + i + "_TriggerValue0to1", RM_Index(i, "TriggerValue", 1));
            }
        }

        // ── abilityDamage 逐行（min/max/type/valueOptions/Ab/Lg）──
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                int amt = ExpectedAmounts[k][i]; int next = i == 0 ? 1 : 0;
                add(id + "_dmg" + i + "_Min" + amt + "to" + (amt + 1), RM_Dmg(i, "Min", amt + 1));
                add(id + "_dmg" + i + "_Max" + amt + "to" + (amt + 1), RM_Dmg(i, "Max", amt + 1));
                add(id + "_dmg" + i + "_Min" + amt + "to0", RM_Dmg(i, "Min", 0));
                add(id + "_dmg" + i + "_Type0to3", RM_Dmg(i, "Type", 3));
                add(id + "_dmg" + i + "_Type0to5", RM_Dmg(i, "Type", 5));
                add(id + "_dmg" + i + "_ValueOptions0to90", RM_Dmg(i, "ValueOptions", 90));
                add(id + "_dmg" + i + "_ValueOptions0to8", RM_Dmg(i, "ValueOptions", 8));
                add(id + "_dmg" + i + "_Ab0to1", RM_Dmg(i, "Ab", 1));
                add(id + "_dmg" + i + "_Lg" + i + "to" + next, RM_Dmg(i, "Lg", next));
            }
        }

        // ── 休眠 buff：逐卡逐行逐字段 ──
        string[] statFields = { "MeleeAttackChange", "RangeAttackChange", "ArmourChange", "HealthChange" };
        string[] voFields = { "MeleeAttackValueOptions", "RangeAttackValueOptions", "ArmourValueOptions", "HealthValueOptions" };
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                string tag = id + "_buff" + i; int[] buf = ExpectedBuff[k][i];
                for (int a = 0; a < 4; a++)
                {
                    add(tag + "_" + statFields[a] + "_" + buf[a] + "to" + (buf[a] + 1), RM_BuffInt(i, statFields[a], buf[a] + 1));
                    if (buf[a] != 0) add(tag + "_" + statFields[a] + "_" + buf[a] + "toNeg" + (-buf[a]), RM_BuffInt(i, statFields[a], -buf[a]));
                    if (buf[a] != 0) add(tag + "_" + statFields[a] + "_" + buf[a] + "toZero", RM_BuffInt(i, statFields[a], 0));
                }
                add(tag + "_BuffType1to2", RM_BuffInt(i, "BuffType", 2));
                add(tag + "_BuffType1to3", RM_BuffInt(i, "BuffType", 3));
                add(tag + "_BuffType1to0", RM_BuffInt(i, "BuffType", 0));
                for (int a = 0; a < 4; a++) add(tag + "_" + voFields[a] + "0to1", RM_BuffInt(i, voFields[a], 1));
                add(tag + "_CostChange0to1", RM_BuffInt(i, "CostChange", 1));
                add(tag + "_CostValueOptions0to90", RM_BuffInt(i, "CostValueOptions", 90));
                add(tag + "_RandomValueChange0to1", RM_BuffInt(i, "RandomValueChange", 1));
                add(tag + "_Trait0to460", RM_BuffInt(i, "Trait", 460));
                add(tag + "_TraitValue0to1", RM_BuffInt(i, "TraitValue", 1));
                add(tag + "_NewRace0to3", RM_BuffInt(i, "NewRace", 3));
                add(tag + "_PermanentBuff0to1", RM_BuffInt(i, "PermanentBuff", 1));
                add(tag + "_DoNotStack0to1", RM_BuffInt(i, "DoNotStack", 1));
                add(tag + "_MarkOfChaosType0to10", RM_BuffInt(i, "MarkOfChaosType", 10));
                add(tag + "_DaemonHostType0to1", RM_BuffInt(i, "DaemonHostType", 1));
                add(tag + "_MutationType0to1", RM_BuffInt(i, "MutationType", 1));
                add(tag + "_Extrinsic0to1", RM_BuffInt(i, "Extrinsic", 1));
                add(tag + "_ExtrinsicVariable0to1", RM_BuffInt(i, "ExtrinsicVariable", 1));
                add(tag + "_UntilEndOfTurn0to1", RM_BuffInt(i, "UntilEndOfTurn", 1));
                add(tag + "_UntilPlayerTurnStart" + buf[4] + "to" + (1 - buf[4]), RM_BuffInt(i, "UntilPlayerTurnStart", 1 - buf[4]));
                add(tag + "_UntilEnemyTurnStart0to1", RM_BuffInt(i, "UntilEnemyTurnStart", 1));
                add(tag + "_UntilFollowingPlayerTurnStart0to1", RM_BuffInt(i, "UntilFollowingPlayerTurnStart", 1));
                add(tag + "_UntilNextAttack0to1", RM_BuffInt(i, "UntilNextAttack", 1));
                add(tag + "_Ab0to1", RM_BuffInt(i, "Ab", 1));
                add(tag + "_Lg" + i + "to" + (i == 0 ? 1 : 0), RM_BuffInt(i, "Lg", (i == 0 ? 1 : 0)));
                add(tag + "_IsHandBuffFalseToTrue", RM_BuffBool(i, "IsHandBuff", true));
                add(tag + "_EnchantmentIdNullToX", RM_BuffStr(i, "EnchantmentId", "B505_ENCH"));
                add(tag + "_EnchantmentPathId0to9", RM_BuffLong(i, "EnchantmentPathId", 9L));
            }
            // abilityBuffs 行集合结构
            add(id + "_buffsZeroRows", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
            add(id + "_buffsNullMapEntry", RM_BuffMapNull());
            add(id + "_buffsNullRow", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[] { null }));
            var c0 = Get(pool, id); var b0 = c0 != null ? BuffOf(c0, 0) : null;
            if (b0 != null)
            {
                add(id + "_buffsDuplicateLg0Row", RM_BuffMapReplace(new[] { b0, b0 }));
                if (n == 2) add(id + "_buffsMissingLg1Row", RM_BuffMapReplace(new[] { BuffOf(c0, 0) }));
            }
            // 载荷注入：heal / mana / summon 逐行逐字段
            add(id + "_healInjectedRow0", RM_HealInject());
            add(id + "_manaInjectedRow0", RM_ManaInject());
            for (int i = 0; i < n; i++)
            {
                string stag = id + "_summon" + i;
                add(stag + "_IsForEnemy0to1", RM_SummonInt(i, "IsForEnemy", 1));
                add(stag + "_CreateAtPos0to1", RM_SummonInt(i, "CreateAtPos", 1));
                add(stag + "_MoveToPos0to1", RM_SummonInt(i, "MoveToPos", 1));
                add(stag + "_SummonAllTargets0to1", RM_SummonInt(i, "SummonAllTargets", 1));
                add(stag + "_ChooseCardInPlay0to1", RM_SummonInt(i, "ChooseCardInPlay", 1));
                add(stag + "_KeepEffects0to1", RM_SummonInt(i, "KeepEffects", 1));
                add(stag + "_ShouldRemoveFromCemetery0to1", RM_SummonInt(i, "ShouldRemoveFromCemetery", 1));
                add(stag + "_Ab0to1", RM_SummonInt(i, "Ab", 1));
                add(stag + "_Lg" + i + "to" + (i == 0 ? 1 : 0), RM_SummonInt(i, "Lg", (i == 0 ? 1 : 0)));
                add(stag + "_UnitsInjected", RM_SummonIds(i, new[] { "B505_NOT_A_CARD" }));
            }
            // acting / level / unitConditions
            add(id + "_actingCriteriaInjected", RM_ActingInject());
            add(id + "_levelCriteriaInjected", RM_LevelInject());
            add(id + "_conditionsInjected", RM_CondAdd());
        }

        // ── 36 格 criteria：逐卡逐行关键镜像格 + 其余全 0 格逐一漂移 ──
        string[] critZeroFields = { "IncludeSpells", "IncludeWhispers", "IncludeWeapons", "IncludeHeroParts", "IncludeSelf", "ExcludeNotSelf", "ExcludeSimilarCards", "ExcludeTargetted", "ExcludeFriendlyHero", "ExcludeEnemyHero",
            "ChosenArmy", "ArmyFilter", "KeywordFilter", "ExcludeRace", "TraitsFilter", "ExcludeTrait", "TargetSelectMethod", "AttackFilter", "AttackFilterOption", "CurrentHealthFilter", "CurrentHealthFilterOption",
            "ManaCostFilter", "ManaCostFilterOption", "RarityFilter", "RarityFilterOption", "SpellType", "SelectFromChooseResolution" };
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                string tag = id + "_crit" + i; int[] cr = ExpectedCrit[k][i];
                int taMut = cr[0] == 30 ? 10 : 30;
                add(tag + "_TargetsAffected" + cr[0] + "to" + taMut, RM_Crit(i, "TargetsAffected", taMut));
                add(tag + "_FriendlyUnits" + cr[1] + "to" + (1 - cr[1]), RM_Crit(i, "FriendlyUnits", 1 - cr[1]));
                add(tag + "_EnemyUnits" + cr[2] + "to" + (1 - cr[2]), RM_Crit(i, "EnemyUnits", 1 - cr[2]));
                add(tag + "_IncludeHero" + cr[3] + "to" + (1 - cr[3]), RM_Crit(i, "IncludeHero", 1 - cr[3]));
                add(tag + "_IncludeMinions" + cr[4] + "to" + (1 - cr[4]), RM_Crit(i, "IncludeMinions", 1 - cr[4]));
                add(tag + "_IncludeRemnants" + cr[5] + "to" + (1 - cr[5]), RM_Crit(i, "IncludeRemnants", 1 - cr[5]));
                add(tag + "_MaxTargets" + cr[6] + "to" + (1 - cr[6]), RM_Crit(i, "MaxTargets", 1 - cr[6]));
                add(tag + "_PlayerTurnMinus1to10", RM_Crit(i, "PlayerTurn", 10));
                for (int f = 0; f < critZeroFields.Length; f++)
                {
                    string fn = critZeroFields[f]; int v = fn == "SpellType" ? 260 : 1;
                    add(tag + "_" + fn + "0to" + v, RM_Crit(i, fn, v));
                }
                add(tag + "_FilterSpecificCardsInjected", RM_CritArr(i, "FilterSpecificCardIds", new[] { "B505_FAKE" }));
                add(tag + "_ExcludeEnchantmentsInjected", RM_CritArr(i, "ExcludeEnchantmentIds", new[] { "B505_FAKE" }));
            }
        }

        for (int i = 0; i < cases.Count; i++)
        {
            string name = cases[i].Key;
            string id = name.Substring(0, name.IndexOf('_'));
            RuntimeDriftCase(R, pool, s++, name, id, cases[i].Value);
        }
        R.Ok(cases.Count > 400, "neg.runtimeDrift.caseCountGt400", "cases=" + cases.Count);
        ResetMine();
    }

    // ── truth 漂移（静默 false、零计数零 Drift、零状态零日志零 RNG → 还原后重新认领）──────────────────────────
    static FieldInfo TruthField(Type t, string name)
    {
        var fi = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (fi == null) throw new MissingFieldException(t.Name, name);
        return fi;
    }
    static TruthMut TM_Abl(string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.AbilityDto), field); var ab = tc.abilities[0]; int old = (int)fi.GetValue(ab); fi.SetValue(ab, v); return () => fi.SetValue(ab, old); };
    }
    static TruthMut TM_LgInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.LogicDto), field); var lg = tc.abilities[0].logic[i]; int old = (int)fi.GetValue(lg); fi.SetValue(lg, v); return () => fi.SetValue(lg, old); };
    }
    static TruthMut TM_BuffInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[0].logic[i].buff; int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static TruthMut TM_BuffStr(int i, string field, string v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[0].logic[i].buff; string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static TruthMut TM_CritInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.CriteriaDto), field); var c = tc.abilities[0].logic[i].targetCriteria; int old = (int)fi.GetValue(c); fi.SetValue(c, v); return () => fi.SetValue(c, old); };
    }
    static TruthMut TM_DmgInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.DamageDto), field); var d = tc.abilities[0].logic[i].damage; int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); };
    }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B505_TD_ANCHOR", 2, 14, 3));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B505_TD_OWN", 2, 14, 2));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (h0 == null || h1 == null || anchor == null || own == null || card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null id=" + id); return; }
        string before = FullSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; int snapLen = -2; string err = null; Action undo = null;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = Direct(ctx, 0, card, anchor, out fired);
            snapLen = RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = FullSig(ctx);
        R.Ok(err == null && !claimed && fired == 0 && ZeroCounts() && snapLen == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountAtomLines(ctx, ev0) == 0, "neg.truthDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters() + " stateDiff=" + (after == before ? "none" : "CHANGED"));
        bool restored = RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(card);
        R.Ok(restored && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 4000;
        var cases = new List<KeyValuePair<string, TruthMut>>();
        Action<string, TruthMut> add = (name, mut) => cases.Add(new KeyValuePair<string, TruthMut>(name, mut));
        string[] statFields = { "meleeAttackChange", "rangeAttackChange", "armourChange", "healthChange" };
        string[] statVos = { "meleeAttackValueOptions", "rangeAttackValueOptions", "armourValueOptions", "healthValueOptions" };
        string[] truthCritZero =
        {
            "keywordFilter", "traitsFilter", "excludeTrait", "chosenArmy", "armyFilter", "excludeRace", "conditionsFilter", "excludeCondition", "targetSelectMethod", "includeSelf", "includeSpells", "includeWhispers", "includeWeapons", "includeHeroParts",
            "excludeNotSelf", "excludeSimilarCards", "excludeTargetted", "excludeFriendlyHero", "excludeEnemyHero", "attackFilter", "attackFilterOption", "currentHealthFilter", "currentHealthFilterOption", "manaCostFilter", "manaCostFilterOption",
            "rarityFilter", "rarityFilterOption", "spellType", "selectFromChooseResolution", "playerTurn", "countOptions", "triggerIf", "referenceValue",
        };
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            // 整卡级
            add(id + "_cardType20to0", tc => { int o = tc.cardType; tc.cardType = 0; return () => tc.cardType = o; });
            add(id + "_hasActiveAbility0to1", tc => { int o = tc.hasActiveAbility; tc.hasActiveAbility = 1; return () => tc.hasActiveAbility = o; });
            add(id + "_hasAlternativeAbility0to1", tc => { int o = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return () => tc.hasAlternativeAbility = o; });
            add(id + "_targetedFlip", tc => { int o = tc.targeted; tc.targeted = 1 - o; return () => tc.targeted = o; });
            add(id + "_abilitiesAppendedSecond145", tc => { var o = tc.abilities; var extra = new CardAbilitiesTruth.AbilityDto { trigger = 145, priority = 3, logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } } } }; tc.abilities = new[] { o[0], extra }; return () => tc.abilities = o; });
            add(id + "_abilitiesEmptied", tc => { var o = tc.abilities; tc.abilities = new CardAbilitiesTruth.AbilityDto[0]; return () => tc.abilities = o; });
            // ability 头
            add(id + "_ab_trigger0to1", TM_Abl("trigger", 1));
            add(id + "_ab_triggerValue0to1", TM_Abl("triggerValue", 1));
            add(id + "_ab_priority0to1", TM_Abl("priority", 1));
            add(id + "_ab_abilityContext0to40", TM_Abl("abilityContext", 40));
            add(id + "_ab_randomAbilityChoice0to1", TM_Abl("randomAbilityChoice", 1));
            add(id + "_ab_actingCardCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.actingCardCriteria; ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.actingCardCriteria = o; });
            add(id + "_ab_targetCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.targetCriteria; ab.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.targetCriteria = o; });
            add(id + "_ab_boardCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.boardCriteria; ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.boardCriteria = o; });
            add(id + "_ab_multiCountCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.multiCountCriteria; ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.multiCountCriteria = o; });

            for (int i = 0; i < n; i++)
            {
                string rn = id + "_row" + i;
                int li = i;   // 内联 lambda 推迟执行：捕获副本，避免 for 循环变量 i 越界
                // 行核心
                add(rn + "_chosenAbility10to30", TM_LgInt(i, "chosenAbility", 30));
                add(rn + "_chosenAbility10to130", TM_LgInt(i, "chosenAbility", 130));
                add(rn + "_playersAffected0to10", TM_LgInt(i, "playersAffected", 10));
                add(rn + "_playersAffected0to20", TM_LgInt(i, "playersAffected", 20));
                add(rn + "_furtherMultiplier0to1", TM_LgInt(i, "furtherMultiplier", 1));
                add(rn + "_furtherMultiplier0to2", TM_LgInt(i, "furtherMultiplier", 2));
                add(rn + "_chanceOfHappening0to50", TM_LgInt(i, "chanceOfHappening", 50));
                add(rn + "_checkIfCasterInPlay0to1", TM_LgInt(i, "checkIfCasterInPlay", 1));
                add(rn + "_multiplierInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => lg.multiplier = o; });
                int amt = ExpectedAmounts[k][i];
                add(rn + "_damageMin" + amt + "to" + (amt + 1), TM_DmgInt(i, "minDamage", amt + 1));
                add(rn + "_damageMax" + amt + "to" + (amt + 1), TM_DmgInt(i, "maxDamage", amt + 1));
                add(rn + "_damageMin" + amt + "to0", TM_DmgInt(i, "minDamage", 0));
                add(rn + "_damageMax" + amt + "to0", TM_DmgInt(i, "maxDamage", 0));
                add(rn + "_damageType0to3", TM_DmgInt(i, "damageType", 3));
                add(rn + "_damageType0to5", TM_DmgInt(i, "damageType", 5));
                add(rn + "_damageValueOptions0to90", TM_DmgInt(i, "valueOptions", 90));
                add(rn + "_damageValueOptions0to8", TM_DmgInt(i, "valueOptions", 8));
                add(rn + "_damageNulled", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.damage; lg.damage = null; return () => lg.damage = o; });
                add(rn + "_healInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; return () => lg.heal = o; });
                add(rn + "_handBuffInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; return () => lg.handBuff = o; });
                add(rn + "_manaBuffInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return () => lg.manaBuff = o; });
                add(rn + "_summonIsForEnemySet1", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } int o = sm.isForEnemy; sm.isForEnemy = 1; return () => { sm.isForEnemy = o; lg.summon = oSummon; }; });
                add(rn + "_summonCreateAtPosSet1", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } int o = sm.createAtPos; sm.createAtPos = 1; return () => { sm.createAtPos = o; lg.summon = oSummon; }; });
                add(rn + "_summonUnitsInjected", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } var o = sm.unitsToSummon; sm.unitsToSummon = new[] { "B505_NOT_A_CARD" }; return () => { sm.unitsToSummon = o; lg.summon = oSummon; }; });

                // 休眠 buff 真值漂移
                int[] buf = ExpectedBuff[k][i];
                add(rn + "_buff_buffType1to3", TM_BuffInt(i, "buffType", 3));
                add(rn + "_buff_buffType1to2", TM_BuffInt(i, "buffType", 2));
                add(rn + "_buff_buffType1to0", TM_BuffInt(i, "buffType", 0));
                for (int a = 0; a < 4; a++)
                {
                    add(rn + "_buff_" + statFields[a] + "_" + buf[a] + "to" + (buf[a] + 1), TM_BuffInt(i, statFields[a], buf[a] + 1));
                    if (buf[a] != 0)
                    {
                        add(rn + "_buff_" + statFields[a] + "_" + buf[a] + "toNeg" + (-buf[a]), TM_BuffInt(i, statFields[a], -buf[a]));
                        add(rn + "_buff_" + statFields[a] + "_" + buf[a] + "to0", TM_BuffInt(i, statFields[a], 0));
                    }
                    add(rn + "_buff_" + statFields[a] + "_zeroAttrAlsoSet1", TM_BuffInt(i, statFields[a], buf[a] == 0 ? 1 : buf[a] + 2));
                }
                for (int a = 0; a < 4; a++) add(rn + "_buff_" + statVos[a] + "0to1", TM_BuffInt(i, statVos[a], 1));
                add(rn + "_buff_costChange0to1", TM_BuffInt(i, "costChange", 1));
                add(rn + "_buff_costValueOptions0to90", TM_BuffInt(i, "costValueOptions", 90));
                add(rn + "_buff_randomValueChange0to1", TM_BuffInt(i, "randomValueChange", 1));
                add(rn + "_buff_trait0to460", TM_BuffInt(i, "trait", 460));
                add(rn + "_buff_traitValue0to1", TM_BuffInt(i, "traitValue", 1));
                add(rn + "_buff_newRace0to3", TM_BuffInt(i, "newRace", 3));
                add(rn + "_buff_triggerEnchantAnim0to1", TM_BuffInt(i, "triggerEnchantAnim", 1));
                add(rn + "_buff_extrinsic0to1", TM_BuffInt(i, "extrinsic", 1));
                add(rn + "_buff_extrinsicVariable0to1", TM_BuffInt(i, "extrinsicVariable", 1));
                add(rn + "_buff_permanentBuff0to1", TM_BuffInt(i, "permanentBuff", 1));
                add(rn + "_buff_doNotStack0to1", TM_BuffInt(i, "doNotStack", 1));
                add(rn + "_buff_markOfChaosType0to10", TM_BuffInt(i, "markOfChaosType", 10));
                add(rn + "_buff_daemonHostType0to1", TM_BuffInt(i, "daemonHostType", 1));
                add(rn + "_buff_mutationType0to3", TM_BuffInt(i, "mutationType", 3));
                add(rn + "_buff_untilEndOfTurn0to1", TM_BuffInt(i, "untilEndOfTurn", 1));
                add(rn + "_buff_untilPlayerTurnStart" + buf[4] + "to" + (1 - buf[4]), TM_BuffInt(i, "untilPlayerTurnStart", 1 - buf[4]));
                add(rn + "_buff_untilEnemyTurnStart0to1", TM_BuffInt(i, "untilEnemyTurnStart", 1));
                add(rn + "_buff_untilFollowingPlayerTurnStart0to1", TM_BuffInt(i, "untilFollowingPlayerTurnStart", 1));
                add(rn + "_buff_untilNextAttack0to1", TM_BuffInt(i, "untilNextAttack", 1));
                add(rn + "_buff_effectNameAdded", TM_BuffStr(i, "effectName", "B505_BUFF"));
                add(rn + "_buff_effectTextAdded", TM_BuffStr(i, "effectText", "B505_BUFF"));
                add(rn + "_buff_enchantmentRefAdded", tc => { var b = tc.abilities[0].logic[li].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 0, m_PathID = 123 }; return () => b.enchantment = o; });
                add(rn + "_buff_nulled", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.buff; lg.buff = null; return () => lg.buff = o; });

                // truth criteria 逐格
                int[] cr = ExpectedCrit[k][i];
                int taMut = cr[0] == 30 ? 10 : cr[0] == 10 ? 30 : 10;
                add(rn + "_crit_targetsAffected" + cr[0] + "to" + taMut, TM_CritInt(i, "targetsAffected", taMut));
                add(rn + "_crit_friendlyUnits" + cr[1] + "to" + (1 - cr[1]), TM_CritInt(i, "friendlyUnits", 1 - cr[1]));
                add(rn + "_crit_enemyUnits" + cr[2] + "to" + (1 - cr[2]), TM_CritInt(i, "enemyUnits", 1 - cr[2]));
                add(rn + "_crit_includeHero" + cr[3] + "to" + (1 - cr[3]), TM_CritInt(i, "includeHero", 1 - cr[3]));
                add(rn + "_crit_includeMinions" + cr[4] + "to" + (1 - cr[4]), TM_CritInt(i, "includeMinions", 1 - cr[4]));
                add(rn + "_crit_includeRemnants" + cr[5] + "to" + (1 - cr[5]), TM_CritInt(i, "includeRemnants", 1 - cr[5]));
                add(rn + "_crit_maxTargets" + cr[6] + "to" + (1 - cr[6]), TM_CritInt(i, "maxTargets", 1 - cr[6]));
                for (int f = 0; f < truthCritZero.Length; f++)
                {
                    string fn = truthCritZero[f]; int v = fn == "spellType" ? 260 : fn == "conditionsFilter" ? 40 : 1;
                    add(rn + "_crit_" + fn + "0to" + v, TM_CritInt(i, fn, v));
                }
                add(rn + "_crit_filterSpecificCardsInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.filterSpecificCards; c.filterSpecificCards = new[] { "B505_FAKE" }; return () => c.filterSpecificCards = o; });
                add(rn + "_crit_excludeEnchantmentsInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.excludeEnchantments; c.excludeEnchantments = new[] { 1 }; return () => c.excludeEnchantments = o; });
                add(rn + "_crit_countCriteriaInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.countCriteria; c.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; return () => c.countCriteria = o; });
            }
        }
        for (int i = 0; i < cases.Count; i++)
        {
            string name = cases[i].Key;
            string id = name.Substring(0, name.IndexOf('_'));
            TruthDriftCase(R, pool, s++, name, id, cases[i].Value);
        }
        R.Ok(cases.Count > 500, "neg.truthDrift.caseCountGt500", "cases=" + cases.Count);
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
            R.Ok(AbilityBuffsField != null && ConditionsField != null && LevelDictField != null && ActingDictField != null, "host.reflection.mutators.ready", "buffMap=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " level=" + (LevelDictField != null) + " acting=" + (ActingDictField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosTL42(R, pool); PosSAU38(R, pool); PosParticleWhip(R, pool); PosMasterOfFleet(R, pool); });
            R.Section("EDGE", delegate { EdgeDormantNeverAppliedFullRound(R, pool); Edge9238ChosenOwnUnitMirrorIgnored(R, pool); EdgeEb17ChosenOwnUnitMirrorIgnored(R, pool); EdgeEb17LethalInnerAnchor(R, pool); Edge9238HeroAnchor(R, pool); EdgeDirectNullChosen(R, pool); EdgeDeadChosen(R, pool); EdgeTL42NoEnemiesAndIgnoresChosen(R, pool); EdgeRepeatCast(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
