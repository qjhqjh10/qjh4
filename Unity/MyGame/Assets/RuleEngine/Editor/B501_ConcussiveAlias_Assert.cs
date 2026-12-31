// B501_ConcussiveAlias_Assert.cs — 会话496续 · trait 930（Concussive / 震荡）消费端别名统一回归
//
// 被验口径（主对话裁定：统一消费端，⛔ 不再让写入方镜像第二份状态）：
//   · 规范键 `concussive`：TbApplyTrait 对 trait 930 写的唯一键（TraitEffects 记录也用这个键；B497 已锁「施加面不出现 legacy 键」）。
//   · 遗留键 `concussion`：真实卡面静态 trait（cards_engine.json 写 "Concussive" → CardDef.Normalize 别名表 → "concussion"）、GivePayload.GiveKw 载荷、旧桥/旧存档状态用字。
//   · 唯一判定口 RuleCore.HasConcussiveTrait(UnitState u)（Core/RuleCore.ConcussiveTrait.cs，null 安全）= u.Has("concussion") || u.Has("concussive")。
//   · 两个消费点原地改走它：RuleCore.cs:7459 主攻击震荡（DeclareAttack）、RuleCore.cs:17614 反击口 ApplyConcussionOnAttackDamage。
//   · AtomEngine v8 的镜像桥 AtomUnitAddTraitMirrorLegacyConcussion（写 legacy 键 + 无 TraitRec 的 TempBuff + 日志字样）已删除：GSC69 触发后只有规范 concussive，TempBuffs=3。
//
// 分节（全走真实卡池 CardDatabase.Load + 真引擎入口）：
//   · API（纯函数真值表）：null / 无键 / 仅遗留 / 仅规范 / 两键并存；判定口只读不改层数/记录/TempBuff；其它词不唤醒。
//   · STATIC_LEGACY（真卡面旧键仍生效）：真实静态带 Concussive 的 GOF63 Gunwagon（卡面只有遗留键、无规范键）真 DeclareAttack 近战命中存活敌方 AM28 Chimera → 主攻击 :7459 给敌方挂 stun，StatusApplied(stun) 信号 1 条、日志 1 条。
//   · RUNTIME_KEYS（运行时键）：真实 AM12 Flamer Trooper（卡面无 concussive）分别只 AddKeyword("concussive") / 只 AddKeyword("concussion") / 两键并存 / 无键 → 真 DeclareAttack 打存活敌方 AM10：
//                 前三种都恰好把敌方晕一次（stun KwValue=1、StatusApplied(stun) 1 条、日志 1 条），无键不晕；两键并存不双发、不叠两层；攻击者自己的键不被判定口改动。另：规范键 attacker 致死普通 victim（合成 1 血）→ 离场守卫照旧不给死者挂 stun、零事件零「打晕了」日志。
//   · COUNTER（反击口 :17614）：直接入口（反射调私有 static RuleCore.ApplyConcussionOnAttackDamage，Editor 程序集与 ownerprobe 同一真实方法）逐例覆盖 dealer 仅规范 / 仅遗留 / 两键 / 无键 / victim 带 unstunnable / victim 已死；外加自然反击 L2：敌方 GSC69 经原子 v8 只获规范 concussive 后，AM10 真 DeclareAttack 打它 → 守方反击用规范键把攻方晕住（:17614 真消费），守方自己不被晕。
//   · ATOM_GSC69（真手牌自然触发，不再镜像）：真 PlayCard 上场 → 过整轮到己方下回合真 DeclareAttack 翻开伏击→Ambush：flank=1、blast=2、concussive=1（只规范键；!Has("concussion")、KwValue("concussion")==0）、TraitEffects 3 条规范记录、TempBuffs=3（无遗留别名 TempBuff）、日志「限时TempBuff 2→3 ✓」且不含镜像字样；
//                 续攻真实命中敌方督军 → 督军掉 2 血且 Has("stun")=true/IsStunned（修复核心：规范键真能致晕）；EndTurn 规范词到期全撤、遗留键恒无、计数 Exec1/Steps3/Buffed3 不变（自然攻击已按原版消耗 ambush）。
//   · ATOM_DIRECT_EXPIRY（直接入口补充）：StructuredAtomTryExecuteKeywordForTest 直接触发 GSC69（不翻开、不消耗静态 ambush）→ 只挂规范三词/TempBuff3/记录3；EndTurn 只撤三条规范层，静态 ambush=1 保留、其余回基线。
//   · AM45（真手牌永久授予 → 真攻击）：真 PlayCard 打 AM45 Thunderous Charge 给友方 ASH62 Dire Avenger（真卡，原无 concussive）→ 近战+2/远程+2、只挂规范 concussive=1（无 legacy 键、永久 timingBits0、TempBuff 0）→ ASH62 当回合真 DeclareAttack 近战命中存活敌方 AM28 → 敌方被晕（:7459 真消费规范键）。
// ⚠️ ownerprobe net8 离屏只是内环快测；Unity Editor L1 由主对话权威复跑（本文件不造 .meta）。不跑 Player/游戏。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B501_ConcussiveAlias_Assert
{
    const string Tag = "B501CONCUSS";
    const int SeedBase = 501000;
    const string Canon = "concussive", Legacy = "concussion", StunKey = "stun";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }

    /// <summary>反击口私有 static 的唯一真实方法（Editor 是独立程序集 ⇒ 用反射直接调；ownerprobe 同一方法）。</summary>
    static readonly MethodInfo CounterConcussive = typeof(RuleCore).GetMethod("ApplyConcussionOnAttackDamage", BindingFlags.NonPublic | BindingFlags.Static);
    static void DirectCounterConcussive(BattleContext ctx, UnitState dealer, int victimOwner, int victimSlot, UnitState victim, bool victimDied)
    {
        CounterConcussive.Invoke(null, new object[] { ctx, dealer, victimOwner, victimSlot, victim, victimDied });
    }

    // ==================================================================================================
    //  夹具（同 B497/B499 口径；全部 id 带 B501_ 前缀，合成件只用于空白卡/督军/牌库填充）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B501_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B501_HERO0") }, new List<CardDef> { Hero("B501_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static void AdvanceFullRound(BattleContext ctx)
    {
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
    }

    // ==================================================================================================
    //  只读观测
    // ==================================================================================================
    static string KwDump(UnitState u)
    {
        if (u == null) return "null";
        var list = new List<string>();
        foreach (var kv in u.Keywords) list.Add(kv.Key + "=" + kv.Value);
        list.Sort(StringComparer.Ordinal);
        return string.Join(",", list);
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append("recs[");
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i]; if (r == null) continue;
            sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append("@t").Append(r.TimingBits).Append(r.StructuredW2 ? "W" : "").Append(r.Extrinsic ? "X" : "").Append(r.Permanent ? "P" : "").Append(';');
        }
        sb.Append("] temp[").Append(TempCount(u)).Append("]{");
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            sb.Append(b.IsKeyword ? "K:" : "S:").Append(b.Name).Append('=').Append(b.Value).Append(" ow").Append(b.Owner).Append(" tow").Append(b.TargetOwner)
              .Append(b.UntilMyNextTurn ? " MYN" : "").Append(b.UntilOpponentNextTurn ? " OPN" : "").Append(" rec=").Append(b.TraitRec != null ? "Y" : "N").Append(';');
        }
        sb.Append('}');
        return sb.ToString();
    }
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth
            + " alive=" + u.IsAlive + " rem=" + u.IsRemnant + " fd=" + u.FaceDown + " kw{" + KwDump(u) + "} " + TraitDump(u);
    }
    static int RecCount(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++;
        }
        return n;
    }
    /// <summary>记录逐格：trait 原键 / buffType3 addTrait / TraitValue / timingBits / StructuredW2 / 非 extrinsic / 非 Permanent / 无 markOfChaos·daemonHost。</summary>
    static bool RecOk(UnitState u, string key, int value, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return false;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--)
        {
            var r = u.TraitEffects[i];
            if (r == null || r.Trait != key || r.BuffType != UnitState.BuffTypeAddTrait || r.TimingBits != timingBits || r.Extrinsic) continue;
            if (r.TraitValue == value && r.StructuredW2 && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0) return true;
        }
        return false;
    }
    static int TempOccurrences(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        int n = 0;
        if (u == null || u.TempBuffs == null) return 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && !b.Extrinsic && (b.TraitRec != null) == wantTraitRec) n++;
        }
        return n;
    }
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return -1;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { var s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { var s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static string EvAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    /// <summary>引擎真实可读的结构化事件计数：ctx.Signals 里发给表现层的 EvtKind.StatusApplied（CardId = 关键词 "stun"，Player/Slot = 被晕的那张）。</summary>
    static int StunStatusSignals(BattleContext ctx, int player, int slot)
    {
        int n = 0;
        if (ctx == null || ctx.Signals == null) return n;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.StatusApplied && e.CardId == StunKey && e.Player == player && e.Slot == slot) n++;
        }
        return n;
    }
    /// <summary>同一事件流的留档副本（ctx.ActionLog，AppendLog 追加）；与 Signals 同一条规则不同容器。</summary>
    static int StunStatusArchive(BattleContext ctx, int player, int slot)
    {
        int n = 0;
        if (ctx == null || ctx.ActionLog == null) return n;
        for (int i = 0; i < ctx.ActionLog.Count; i++)
        {
            var e = ctx.ActionLog[i];
            if (e != null && e.Kind == EvtKind.StatusApplied && e.CardId == StunKey && e.Player == player && e.Slot == slot) n++;
        }
        return n;
    }

    // ==================================================================================================
    //  API：唯一判定口真值表（纯读）
    // ==================================================================================================
    static void SectionApi(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 1);
        var u = PlaceReady(ctx, 0, 1, Pad(1, 1));
        R.Ok(u != null && u.Keywords.Count == 0 && u.Card != null && u.Card.Id.StartsWith("B501_PAD_", StringComparison.Ordinal), "api.fixture.blankRealUnitStateNoKeywords", Rich(u));
        if (u == null) return;
        R.Ok(!RuleCore.HasConcussiveTrait(null), "api.nullSafe.false", "HasConcussiveTrait(null) must be false");
        R.Ok(!RuleCore.HasConcussiveTrait(u), "api.noKey.false", KwDump(u));
        u.AddKeyword("stun", 1);
        R.Ok(!RuleCore.HasConcussiveTrait(u), "api.unrelatedKeyword.stunDoesNotCount", KwDump(u));
        u.RemoveAll("stun");
        u.AddKeyword("concussion", 1);
        R.Ok(RuleCore.HasConcussiveTrait(u) && u.KwValue("concussion") == 1, "api.legacyOnly.true", KwDump(u));
        u.RemoveAll("concussion");
        u.AddKeyword("concussive", 1);
        R.Ok(RuleCore.HasConcussiveTrait(u) && u.KwValue("concussive") == 1 && !u.Has("concussion"), "api.canonicalOnly.true", KwDump(u));
        u.AddKeyword("concussion", 1);
        string before = Rich(u);
        R.Ok(RuleCore.HasConcussiveTrait(u), "api.bothKeys.true", KwDump(u));
        R.Ok(Rich(u) == before && u.KwValue("concussive") == 1 && u.KwValue("concussion") == 1 && u.Keywords.Count == 2 && TempCount(u) == 0 && (u.TraitEffects == null || u.TraitEffects.Count == 0), "api.decisionIsPureRead.noLayerRecordTempMutation", Rich(u));
        R.Ok(CounterConcussive != null && CounterConcussive.IsStatic && !CounterConcussive.IsPublic && CounterConcussive.GetParameters().Length == 6, "api.counterEntry.resolvedRealPrivateStaticMethod", CounterConcussive == null ? "null" : CounterConcussive.DeclaringType.FullName + "." + CounterConcussive.Name);
    }

    // ==================================================================================================
    //  STATIC_LEGACY：真实静态卡面（归一成遗留键）经主攻击 :7459 仍然致晕
    // ==================================================================================================
    static void SectionStaticLegacy(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 10);
        var card = Get(pool, "GOF63"); var targetDef = Get(pool, "AM28");
        R.Ok(card != null && targetDef != null, "static.fixture.realCardsInPool", "GOF63=" + (card == null ? "missing" : "ok") + " AM28=" + (targetDef == null ? "missing" : "ok"));
        if (card == null || targetDef == null) return;
        var atk = PlaceReady(ctx, 0, 2, card); var victim = PlaceReady(ctx, 1, 0, targetDef);
        R.Ok(atk != null && victim != null, "static.fixture.placed", atk == null ? "atk null" : Rich(atk));
        if (atk == null || victim == null) return;
        R.Ok(atk.Has(Legacy) && atk.KwValue(Legacy) >= 1 && !atk.Has(Canon) && atk.KwValue(Canon) == 0 && !atk.Has(StunKey), "static.GOF63.realCardFace.onlyLegacyConcussionKey", Rich(atk));
        R.Ok(victim.IsAlive && !victim.Has(StunKey) && !victim.IsStunned, "static.victim.beforeNotStunned", Rich(victim));
        int hp0 = victim.Health, hpA0 = atk.Health, sig0 = StunStatusSignals(ctx, 1, 0), arc0 = StunStatusArchive(ctx, 1, 0), ev0 = ctx.Events.Count;
        int code = RuleCore.DeclareAttack(ctx, 0, 2, 1, 0, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(code == RuleCodes.OK, "static.GOF63.declareAttack.ok", "code=" + code + " active=" + ctx.Active);
        R.Ok(victim.IsAlive && victim.Health < hp0 && victim.Health > 0 && atk.IsAlive, "static.attack.realHitAndBothSurvive", "victim hp " + hp0 + "→" + victim.Health + " attacker hp " + hpA0 + "→" + atk.Health);
        R.Ok(victim.Has(StunKey) && victim.IsStunned && victim.KwValue(StunKey) == 1, "static.legacyConcussive.stunsVictimViaMainAttack", Rich(victim));
        R.Ok(StunStatusSignals(ctx, 1, 0) - sig0 == 1 && StunStatusArchive(ctx, 1, 0) - arc0 == 1, "static.legacyConcussive.oneStatusAppliedStunEvent", "signals=" + (StunStatusSignals(ctx, 1, 0) - sig0) + " archive=" + (StunStatusArchive(ctx, 1, 0) - arc0));
        R.Ok(CountLog(ctx, ev0, "打晕了（Concussion）") == 1 && CountLog(ctx, ev0, "unstunnable") == 0, "static.legacyConcussive.oneConcussionLogNoUnstunnable", "n=" + CountLog(ctx, ev0, "打晕了（Concussion）"));
        R.Ok(atk.Has(Legacy) && atk.KwValue(Legacy) >= 1 && !atk.Has(Canon) && atk.KwValue(Canon) == 0, "static.attackerKeysUnchanged.stillLegacyOnly", Rich(atk));
    }

    // ==================================================================================================
    //  RUNTIME_KEYS：运行时给攻击者挂键（不涉及原子引擎）→ 真 DeclareAttack
    // ==================================================================================================
    static void RuntimeKeyCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, bool canon, bool legacy, bool expectStun)
    {
        var ctx = Ctx(pool, seed);
        var atk = PlaceReady(ctx, 0, 2, Get(pool, "AM12"));     // 真实卡：Flamer Trooper，卡面无 concussive
        var victim = PlaceReady(ctx, 1, 0, Get(pool, "AM10"));  // 真实卡：Cadian Standard Bearer（2 攻 5 血）
        if (atk == null || victim == null) { R.Ok(false, "runtime." + name + ".setup", "atk/victim null"); return; }
        R.Ok(!atk.Has(Canon) && !atk.Has(Legacy) && atk.KwValue(Canon) == 0 && atk.KwValue(Legacy) == 0, "runtime." + name + ".attackerStartsClean", Rich(atk));
        if (canon) atk.AddKeyword(Canon, 1);
        if (legacy) atk.AddKeyword(Legacy, 1);
        R.Ok(RuleCore.HasConcussiveTrait(atk) == expectStun, "runtime." + name + ".predicate", KwDump(atk));
        string atkKwBefore = KwDump(atk);
        int hpA0 = atk.Health, hpV0 = victim.Health, sig0 = StunStatusSignals(ctx, 1, 0), arc0 = StunStatusArchive(ctx, 1, 0), ev0 = ctx.Events.Count;
        int code = RuleCore.DeclareAttack(ctx, 0, 2, 1, 0, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(code == RuleCodes.OK && victim.IsAlive && victim.Health < hpV0 && victim.Health > 0, "runtime." + name + ".declareAttack.okHitAndVictimAlive", "code=" + code + " victim hp " + hpV0 + "→" + victim.Health + " atk hp " + hpA0 + "→" + atk.Health);
        int gotSig = StunStatusSignals(ctx, 1, 0) - sig0, gotArc = StunStatusArchive(ctx, 1, 0) - arc0, gotLog = CountLog(ctx, ev0, "打晕了（Concussion）");
        if (expectStun)
            R.Ok(victim.Has(StunKey) && victim.IsStunned && victim.KwValue(StunKey) == 1 && gotSig == 1 && gotArc == 1 && gotLog == 1, "runtime." + name + ".stunsVictimExactlyOnceViaMainAttack", Rich(victim) + " | stunSignals=" + gotSig + " archive=" + gotArc + " log=" + gotLog);
        else
            R.Ok(!victim.Has(StunKey) && !victim.IsStunned && victim.KwValue(StunKey) == 0 && gotSig == 0 && gotArc == 0 && gotLog == 0, "runtime." + name + ".noStunNoEventNoLog", Rich(victim) + " | stunSignals=" + gotSig + " archive=" + gotArc + " log=" + gotLog);
        R.Ok(KwDump(atk) == atkKwBefore && !atk.Has(StunKey), "runtime." + name + ".attackerKeysUnchangedByAttackAndNotStunned", "kw before={" + atkKwBefore + "} after={" + KwDump(atk) + "} hp " + hpA0 + "→" + atk.Health);
    }

    static void SectionRuntimeKeys(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuntimeKeyCase(R, pool, SeedBase + 20, "canonicalOnly", true, false, true);
        RuntimeKeyCase(R, pool, SeedBase + 21, "legacyOnly", false, true, true);
        RuntimeKeyCase(R, pool, SeedBase + 22, "bothKeys", true, true, true);
        RuntimeKeyCase(R, pool, SeedBase + 23, "noKey", false, false, false);

        // 守卫照旧：规范键 attacker 打死普通 victim（非残骸）→ StunStillOnBoard 返回 null，不给离场的死者挂 stun / 不发事件 / 不打「打晕了」日志
        var ctx = Ctx(pool, SeedBase + 24);
        var atk = PlaceReady(ctx, 0, 2, Get(pool, "AM12"));
        var dead = PlaceReady(ctx, 1, 0, Pad(24, 0));
        R.Ok(atk != null && dead != null && dead.IsAlive && dead.Health == 1 && dead.MaxHealth == 1 && !RuleCore.HasConcussiveTrait(atk), "runtime.lethalGuard.fixtureRealAttackerSyntheticHp1Victim", dead == null ? "null" : Rich(dead));
        if (atk != null && dead != null)
        {
            atk.AddKeyword(Canon, 1);
            int sig0 = StunStatusSignals(ctx, 1, 0), arc0 = StunStatusArchive(ctx, 1, 0), ev0 = ctx.Events.Count;
            int code = RuleCore.DeclareAttack(ctx, 0, 2, 1, 0, ranged: false);
            RuleCore.PumpActionQueues(ctx);
            R.Ok(code == RuleCodes.OK && !dead.IsAlive && ctx.Players[1].Board[0] == null && !dead.Has(StunKey) && dead.KwValue(StunKey) == 0 && StunStatusSignals(ctx, 1, 0) - sig0 == 0 && StunStatusArchive(ctx, 1, 0) - arc0 == 0 && CountLog(ctx, ev0, "打晕了（Concussion）") == 0,
                "runtime.lethalGuard.canonicalAttackerKillsNonRemnant.noStunOnDeadVictimNoEventNoLog", "code=" + code + " " + Rich(dead) + " board=" + (ctx.Players[1].Board[0] == null ? "null" : "occupied") + " signals=" + (StunStatusSignals(ctx, 1, 0) - sig0) + " log=" + CountLog(ctx, ev0, "打晕了（Concussion）"));
        }
    }

    // ==================================================================================================
    //  COUNTER：反击口 ApplyConcussionOnAttackDamage（:17614）
    // ==================================================================================================
    // 直接入口：dealer 仅规范 / 仅遗留 / 两键 / 无键 / victim 带 unstunnable / victim 已死
    static void DirectCounterCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, bool canon, bool legacy, bool victimUnstunnable, bool victimDead, bool expectStun)
    {
        var ctx = Ctx(pool, seed);
        var dealer = PlaceReady(ctx, 0, 2, Get(pool, "AM12"));     // 真实卡，卡面无 concussive；这里只按需 AddKeyword 作为“反击方”
        var victim = PlaceReady(ctx, 1, 0, Get(pool, "AM10"));     // 真实卡，作为挨反击的攻方
        if (dealer == null || victim == null) { R.Ok(false, "counter.direct." + name + ".setup", "dealer/victim null"); return; }
        R.Ok(!dealer.Has(Canon) && !dealer.Has(Legacy) && !victim.Has(StunKey) && !victim.Has(RuleCore.Unstunnable), "counter.direct." + name + ".fixtureClean", "dealer=" + KwDump(dealer) + " victim=" + KwDump(victim));
        if (canon) dealer.AddKeyword(Canon, 1);
        if (legacy) dealer.AddKeyword(Legacy, 1);
        if (victimUnstunnable) victim.AddKeyword(RuleCore.Unstunnable, 1);
        if (victimDead) victim.Health = 0;
        string dealerBefore = Rich(dealer); string victimKwBefore = KwDump(victim);
        int sig0 = StunStatusSignals(ctx, 1, 0), arc0 = StunStatusArchive(ctx, 1, 0), ev0 = ctx.Events.Count;
        DirectCounterConcussive(ctx, dealer, 1, 0, victim, victimDead);
        int gotSig = StunStatusSignals(ctx, 1, 0) - sig0, gotArc = StunStatusArchive(ctx, 1, 0) - arc0, gotLog = CountLog(ctx, ev0, "打晕了（Concussion）");
        if (expectStun)
            R.Ok(victim.Has(StunKey) && victim.IsStunned && victim.KwValue(StunKey) == 1 && gotSig == 1 && gotArc == 1 && gotLog == 1, "counter.direct." + name + ".stunsVictimExactlyOnce", Rich(victim) + " | stunSignals=" + gotSig + " archive=" + gotArc + " log=" + gotLog);
        else
            R.Ok(!victim.Has(StunKey) && !victim.IsStunned && victim.KwValue(StunKey) == 0 && gotSig == 0 && gotArc == 0 && gotLog == 0, "counter.direct." + name + ".noStunNoEventNoLog", Rich(victim) + " | stunSignals=" + gotSig + " archive=" + gotArc + " log=" + gotLog);
        R.Ok(Rich(dealer) == dealerBefore, "counter.direct." + name + ".dealerKeysUnchanged", "before=" + dealerBefore + " after=" + Rich(dealer));
        if (victimUnstunnable)
            R.Ok(gotLog == 0 && CountLog(ctx, ev0, "unstunnable") == 1 && CountLog(ctx, ev0, "打不晕") == 1 && KwDump(victim).IndexOf("unstunnable=1", StringComparison.Ordinal) >= 0, "counter.direct." + name + ".unstunnableGuardLogsRefusalKeepsKey", "log=[" + EvAt(ctx, ev0) + "] kw{" + KwDump(victim) + "}");
        else if (victimDead)
            R.Ok(Rich(victim).IndexOf("hp=0/", StringComparison.Ordinal) >= 0 && victim.IsAlive == false, "counter.direct." + name + ".deadVictimOffBoardNoStun", Rich(victim));
        else
            R.Ok(KwDump(victim) == victimKwBefore + (expectStun ? "," + StunKey + "=1" : "") || KwDump(victim) == victimKwBefore, "counter.direct." + name + ".victimOnlyGainsStunKey", "before={" + victimKwBefore + "} after={" + KwDump(victim) + "}");
    }

    // 自然反击 L2：守方真被攻击 → 用本次打法攻击力反击 → 反击那一下吃守方的规范 concussive
    static void SectionCounter(OwnerAssertReporter R, List<CardDef> pool)
    {
        DirectCounterCase(R, pool, SeedBase + 30, "canonicalOnly", true, false, false, false, true);
        DirectCounterCase(R, pool, SeedBase + 31, "legacyOnly", false, true, false, false, true);
        DirectCounterCase(R, pool, SeedBase + 32, "bothKeys", true, true, false, false, true);
        DirectCounterCase(R, pool, SeedBase + 33, "noKey", false, false, false, false, false);
        DirectCounterCase(R, pool, SeedBase + 34, "unstunnableVictim", true, false, true, false, false);
        DirectCounterCase(R, pool, SeedBase + 35, "deadVictim", true, false, false, true, false);

        // ── 自然反击：敌方 GSC69 经原子 v8 只挂规范 concussive；我方 AM10 真 DeclareAttack 打它 ──
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 36);
        var attacker = PlaceReady(ctx, 0, 2, Get(pool, "AM10"));   // 2 攻 5 血，卡面无 concussive
        var defender = PlaceReady(ctx, 1, 0, Get(pool, "GSC69"));  // 2 攻 4 血，原子 v8 直接关键词入口（owner=敌方）
        if (attacker == null || defender == null) { R.Ok(false, "counter.natural.setup", "null"); return; }
        int fired;
        bool cast = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, defender, "ambush", null, out fired);
        R.Ok(cast && fired == 3 && defender.Has(Canon) && defender.KwValue(Canon) == 1 && !defender.Has(Legacy) && defender.KwValue(Legacy) == 0 && TempCount(defender) == 3,
            "counter.natural.defenderGainsCanonicalOnlyViaAtomV8", "claimed=" + cast + " fired=" + fired + " " + Rich(defender));
        R.Ok(!attacker.IsStunned && !RuleCore.HasConcussiveTrait(attacker) && attacker.IsAlive, "counter.natural.attackerCleanBefore", Rich(attacker));
        int ev0 = ctx.Events.Count, hpA0 = attacker.Health, hpD0 = defender.Health, sig0 = StunStatusSignals(ctx, 0, 2), arc0 = StunStatusArchive(ctx, 0, 2);
        int code = RuleCore.DeclareAttack(ctx, 0, 2, 1, 0, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(code == RuleCodes.OK, "counter.natural.declareAttack.ok", "code=" + code + " active=" + ctx.Active);
        R.Ok(attacker.IsAlive && attacker.Health < hpA0 && defender.IsAlive && defender.Health < hpD0, "counter.natural.realAttackAndRealCounterBothLandedBothSurvive", "attacker hp " + hpA0 + "→" + attacker.Health + " defender hp " + hpD0 + "→" + defender.Health + " || " + EvAt(ctx, Math.Max(0, LogIdx(ctx, ev0, "反击") >= 0 ? LogIdx(ctx, ev0, "反击") : ev0)));
        R.Ok(CountLog(ctx, ev0, "反击") >= 1, "counter.natural.counterattackBranchReallyRan", "n=" + CountLog(ctx, ev0, "反击"));
        R.Ok(!defender.Has(StunKey) && !defender.IsStunned, "counter.natural.defenderNotStunnedAttackerHasNoConcussive", Rich(defender));
        R.Ok(attacker.Has(StunKey) && attacker.IsStunned && attacker.KwValue(StunKey) == 1, "counter.natural.attackerStunnedByDefenderCanonicalViaCounterattack", Rich(attacker));
        R.Ok(StunStatusSignals(ctx, 0, 2) - sig0 == 1 && StunStatusArchive(ctx, 0, 2) - arc0 == 1 && CountLog(ctx, ev0, "打晕了（Concussion）") == 1, "counter.natural.oneStatusAppliedStunEventOneLog", "signals=" + (StunStatusSignals(ctx, 0, 2) - sig0) + " archive=" + (StunStatusArchive(ctx, 0, 2) - arc0) + " log=" + CountLog(ctx, ev0, "打晕了（Concussion）"));
        R.Ok(defender.Has(Canon) && defender.KwValue(Canon) == 1 && !defender.Has(Legacy) && defender.KwValue(Legacy) == 0 && TempCount(defender) == 3 && Exec == 1 && Steps == 3 && Buffed == 3 && Drift == 0, "counter.natural.defenderCanonicalStillOnlyCountersFrozen", Rich(defender) + " " + Counters());
    }

    // ==================================================================================================
    //  ATOM_GSC69：真手牌自然触发 → 只写规范键、不再镜像 → 续攻真晕督军 → EndTurn 规范词撤干净
    // ==================================================================================================
    static void SectionAtomGsc69(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50);
        var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord;
        var ally = PlaceReady(ctx, 0, 1, Get(pool, "AM12"));
        if (ally == null) { R.Ok(false, "atom.GSC69.allySetup", "null"); return; }
        string allyB = Rich(ally), hero0B = Rich(hero0);
        int placed;
        int code = PlayFromHand(ctx, Get(pool, "GSC69"), 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == "GSC69" && placed != BoardSpec.WarlordSlot, "atom.GSC69.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " " + Rich(u));
        if (u == null) return;
        R.Ok(u.FaceDown && u.Has("ambush") && !u.Has("flank") && !u.Has("blast") && !u.Has(Canon) && !u.Has(Legacy) && u.TraitEffects.Count == 0 && TempCount(u) == 0, "atom.GSC69.afterPlay.faceDownAmbushOnlyNoTraits", Rich(u));
        int ri0 = ctx.RandomNumbersIndex;
        AdvanceFullRound(ctx);
        u = p0.Board[placed] ?? u;
        R.Ok(ctx.Active == 0 && u.FaceDown && u.Has("ambush") && !u.Has(Canon) && !u.Has(Legacy) && u.TraitEffects.Count == 0 && TempCount(u) == 0 && Exec == 0 && Steps == 0 && Buffed == 0, "atom.GSC69.nextOwnTurn.stillFaceDownNotTriggeredYet", "active=" + ctx.Active + " " + Rich(u) + " " + Counters());

        int evAtk = ctx.Events.Count, riAtk = ctx.RandomNumbersIndex, hp1 = hero1.Health;
        int ac = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(ac == RuleCodes.OK, "atom.GSC69.declareAttack.ok", "code=" + ac + " active=" + ctx.Active + " slot=" + placed + " " + Rich(u));
        R.Ok(!u.FaceDown && !u.Has("ambush") && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4, "atom.GSC69.ambushRevealedConsumedStatsSame", Rich(u));
        R.Ok(u.Has("flank") && u.KwValue("flank") == 1 && u.Has("blast") && u.KwValue("blast") == 2 && u.Has(Canon) && u.KwValue(Canon) == 1 && !u.Has(Legacy) && u.KwValue(Legacy) == 0,
            "atom.GSC69.gainsCanonicalFlank1Blast2Concussive1.noLegacyKey", Rich(u));
        R.Ok(RecOk(u, "flank", 1, 1) && RecCount(u, "flank", 1) == 1 && RecOk(u, "blast", 2, 1) && RecCount(u, "blast", 1) == 1 && RecOk(u, Canon, 1, 1) && RecCount(u, Canon, 1) == 1
            && RecCount(u, Legacy, 1) == 0 && u.TraitEffects.Count == 3, "atom.GSC69.records.threeCanonicalTimedRecordsNoLegacyRecord", TraitDump(u));
        R.Ok(TempCount(u) == 3 && TempOccurrences(u, true, "flank", 1, 0, false, true) == 1 && TempOccurrences(u, true, "blast", 2, 0, false, true) == 1 && TempOccurrences(u, true, Canon, 1, 0, false, true) == 1
            && TempOccurrences(u, true, Legacy, 1, 0, false, false) == 0, "atom.GSC69.tempBuffs.exactlyThreeCanonicalNoLegacyAliasBuff", TraitDump(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == riAtk, "atom.GSC69.countersExec1Steps3Buffed3.noRng", Counters() + " rng " + riAtk + "→" + ctx.RandomNumbersIndex);
        R.Ok(hero1.Health == hp1 - 2 && hero1.Has(StunKey) && hero1.IsStunned && hero1.KwValue(StunKey) == 1, "atom.GSC69.continuationAttack.realHitDeals2AndStunsEnemyWarlordViaCanonicalKey", "hero1 hp " + hp1 + "→" + hero1.Health + " " + Rich(hero1));
        R.Ok(Rich(ally) == allyB && Rich(hero0) == hero0B && !u.IsStunned, "atom.GSC69.ownAllyOwnWarlordAttackerUntouchedByStun", "ally/hero0 unchanged; attacker stunned=" + u.IsStunned);
        int g0 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step0"), g1 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step1"), g2 = LogIdx(ctx, evAtk, "原子引擎[AddTrait]·GSC69·ambush·step2"), g3 = LogIdx(ctx, evAtk, "原子引擎[AddTrait+AddTrait+AddTrait]·GSC69·ambush：");
        R.Ok(g0 >= 0 && g1 > g0 && g2 > g1 && g3 > g2 && CountLog(ctx, evAtk, "原子引擎[") == 4, "atom.GSC69.atomLogs.step0Step1Step2SummaryOnly", "i=" + g0 + "/" + g1 + "/" + g2 + "/" + g3 + " n=" + CountLog(ctx, evAtk, "原子引擎["));
        string L0 = EvAt(ctx, g0), L1 = EvAt(ctx, g1), L2 = EvAt(ctx, g2), L3 = EvAt(ctx, g3);
        R.Ok(L0.Contains("组合步骤 0/3 ca40 buffSelf") && L0.Contains("addTrait(3) flank(460) traitValue=0（写入层数 1）") && L0.Contains("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 0→1 ✓"), "atom.GSC69.log.step0FlankTimedTemp0to1", L0);
        R.Ok(L1.Contains("组合步骤 1/3 ca40 buffSelf") && L1.Contains("addTrait(3) blast(350) traitValue=2（写入层数 2）") && L1.Contains("KwValue 0→2，记录 0→1 · 新挂 · 限时TempBuff 1→2 ✓"), "atom.GSC69.log.step1Blast2TimedTemp1to2", L1);
        R.Ok(L2.Contains("组合步骤 2/3 ca40 buffSelf") && L2.Contains("untilEndOfTurn(本回合结束撤)") && L2.Contains("addTrait(3) concussive(930) traitValue=0（写入层数 1）") && L2.Contains("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 2→3 ✓")
            && L2.IndexOf("另镜像遗留键", StringComparison.Ordinal) < 0 && L2.IndexOf("concussion", StringComparison.Ordinal) < 0, "atom.GSC69.log.step2ConcussiveTimedTemp2to3.noMirrorFragmentNoLegacyKey", L2);
        R.Ok(L3.Contains("组合结算完成 3 步（buffHits=3）") && CountLog(ctx, evAtk, "另镜像遗留键") == 0 && CountLog(ctx, evAtk, "给了 1 个目标") == 0, "atom.GSC69.log.summaryBuffHits3.noMirrorNoDoubleApply", L3);

        int evEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has(Canon) && !u.Has(Legacy) && u.KwValue("flank") == 0 && u.KwValue("blast") == 0 && u.KwValue(Canon) == 0 && u.KwValue(Legacy) == 0 && u.Keywords.Count == 0 && !RuleCore.HasConcussiveTrait(u),
            "atom.GSC69.expiry.endTurn.allThreeCanonicalTraitsGone.legacyNeverExisted", "kw{" + KwDump(u) + "}");
        R.Ok(u.TraitEffects.Count == 0 && TempCount(u) == 0 && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && u.Has("ambush") == false, "atom.GSC69.expiry.recordsTempZeroStatsRestoredNoAmbushResurrect", Rich(u));
        R.Ok(LogIdx(ctx, evEnd, "3 条「本回合」增益到期") >= 0 && LogIdx(ctx, evEnd, "4 条「本回合」增益到期") < 0, "atom.GSC69.expiry.eotLogCountsExactly3KeywordLayers", "ev=" + CountLog(ctx, evEnd, "条「本回合」增益到期") + " :: " + EvAt(ctx, Math.Max(0, LogIdx(ctx, evEnd, "条「本回合」增益到期"))));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "atom.GSC69.expiry.countersNotDoubleCountedAcrossRemoval", Counters());
        string richBase = Rich(u);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(Rich(u) == richBase && Exec == 1 && Steps == 3 && Buffed == 3, "atom.GSC69.expiry.afterFullRoundStaysBaseline", "turn=" + ctx.Turn + " active=" + ctx.Active + " " + Rich(u));
    }

    // ==================================================================================================
    //  ATOM_DIRECT_EXPIRY：直接关键词入口（不翻开、不消耗静态 ambush）→ EndTurn 只撤三条规范限时层、静态 ambush 保留
    // ==================================================================================================
    static void SectionAtomDirectExpiry(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 55);
        var u = PlaceReady(ctx, 0, 1, Get(pool, "GSC69"));
        R.Ok(u != null && u.Has("ambush") && u.KwValue("ambush") == 1 && !u.Has(Canon) && !u.Has(Legacy) && u.TraitEffects.Count == 0 && TempCount(u) == 0, "atomDirect.fixture.staticAmbushOnlyBeforeCast", Rich(u));
        if (u == null) return;
        int ri0 = ctx.RandomNumbersIndex; int fired;
        bool c = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, "ambush", null, out fired);
        R.Ok(c && fired == 3 && u.KwValue("flank") == 1 && u.KwValue("blast") == 2 && u.Has(Canon) && u.KwValue(Canon) == 1 && !u.Has(Legacy) && u.KwValue(Legacy) == 0 && u.Has("ambush") && u.KwValue("ambush") == 1,
            "atomDirect.cast.gainsCanonicalOnly.staticAmbushKeptNotConsumed", "claimed=" + c + " fired=" + fired + " " + Rich(u));
        R.Ok(TempCount(u) == 3 && TempOccurrences(u, true, "flank", 1, 0, false, true) == 1 && TempOccurrences(u, true, "blast", 2, 0, false, true) == 1 && TempOccurrences(u, true, Canon, 1, 0, false, true) == 1 && TempOccurrences(u, true, Legacy, 1, 0, false, false) == 0,
            "atomDirect.cast.tempExactly3CanonicalNoLegacyBuff", TraitDump(u));
        R.Ok(RecOk(u, "flank", 1, 1) && RecOk(u, "blast", 2, 1) && RecOk(u, Canon, 1, 1) && RecCount(u, Canon, 1) == 1 && RecCount(u, Legacy, 1) == 0 && u.TraitEffects.Count == 3, "atomDirect.cast.recordsThreeCanonicalTimedNoLegacy", TraitDump(u));
        R.Ok(Exec == 1 && Steps == 3 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "atomDirect.cast.countersExec1Steps3Buffed3.noRng", Counters());

        int evEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(!u.Has("flank") && !u.Has("blast") && !u.Has(Canon) && !u.Has(Legacy) && u.KwValue("flank") == 0 && u.KwValue("blast") == 0 && u.KwValue(Canon) == 0 && u.KwValue(Legacy) == 0 && !RuleCore.HasConcussiveTrait(u),
            "atomDirect.expiry.allGrantedTimedTraitsGone.legacyNeverExisted", "kw{" + KwDump(u) + "}");
        R.Ok(u.Has("ambush") && u.KwValue("ambush") == 1 && u.Keywords.Count == 1 && u.TraitEffects.Count == 0 && TempCount(u) == 0 && u.Attack == 2 && u.RangedAttack == 4 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && Exec == 1 && Steps == 3 && Buffed == 3,
            "atomDirect.expiry.staticAmbushRetainedEverythingElseRestoredCountersFrozen", Rich(u) + " " + Counters());
        R.Ok(LogIdx(ctx, evEnd, "3 条「本回合」增益到期") >= 0 && LogIdx(ctx, evEnd, "4 条「本回合」增益到期") < 0, "atomDirect.expiry.eotLogCountsExactly3KeywordLayers", "ev=" + CountLog(ctx, evEnd, "条「本回合」增益到期"));
    }

    // ==================================================================================================
    //  AM45：真手牌永久授予真实友军 → 该友军真 DeclareAttack 用规范键把存活敌方打晕
    // ==================================================================================================
    static void SectionAm45(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 60);
        var ash = PlaceReady(ctx, 0, 2, Get(pool, "ASH62"));    // 真实卡：Dire Avenger，卡面无 concussive
        var foe = PlaceReady(ctx, 1, 0, Get(pool, "AM28"));     // 真实卡：Chimera（3 攻 7 血）
        if (ash == null || foe == null) { R.Ok(false, "am45.setup", "null"); return; }
        R.Ok(ash.Card.Id == "ASH62" && !ash.Has(Canon) && !ash.Has(Legacy) && ash.Attack == 2 && ash.RangedAttack == 4 && ash.Health == 4 && ash.MaxHealth == 4 && ash.IsAlive && !ash.IsStunned, "am45.before.ash62RealBaseStatsNoConcussive", Rich(ash));
        R.Ok(foe.Card.Id == "AM28" && foe.IsAlive && !foe.Has(StunKey) && !foe.IsStunned && foe.Health == 7, "am45.before.enemyAm28AliveNotStunned", Rich(foe));
        int energy0 = ctx.Players[0].Energy, hand0 = ctx.Players[0].Hand.Count, ri0 = ctx.RandomNumbersIndex; int evPlay = ctx.Events.Count;
        int placedT;
        int code = PlayFromHand(ctx, Get(pool, "AM45"), 2, out placedT);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == hand0 && ctx.Players[0].Energy == energy0 - 2 && ctx.Players[0].Discard.Count >= 1, "am45.naturalPlayCard.okCost2HandZeroDiscard", "code=" + code + " placed=" + placedT + " energy " + energy0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        R.Ok(ash.Attack == 4 && ash.RangedAttack == 6 && ash.Armor == 0 && ash.Health == 4 && ash.MaxHealth == 4 && ash.IsAlive, "am45.grant.chosenAsh62Melee+2Ranged+2HealthSame", Rich(ash));
        R.Ok(ash.Has(Canon) && ash.KwValue(Canon) == 1 && !ash.Has(Legacy) && ash.KwValue(Legacy) == 0, "am45.grant.ash62OnlyCanonicalConcussiveKey", Rich(ash));
        R.Ok(RecOk(ash, Canon, 1, 0) && RecCount(ash, Canon, 0) == 1 && RecCount(ash, Legacy, 0) == 0 && TempCount(ash) == 0 && ash.TraitEffects.Count == 1, "am45.grant.permanentCanonicalRecordTiming0NoTempNoLegacyRecord", TraitDump(ash));
        R.Ok(RuleCore.HasConcussiveTrait(ash), "am45.grant.predicateTrueForPermanentCanonical", KwDump(ash));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "am45.grant.countersExec1Steps2Buffed2.noRng", Counters() + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(ash.Exhausted == false && RuleCore.CanAttackNow(ctx, 0, 2, false) == RuleCodes.OK, "am45.grant.ash62StillCanAttackThisTurn", "exhausted=" + ash.Exhausted + " canAttack=" + RuleCore.CanAttackNow(ctx, 0, 2, false));

        int evAtk = ctx.Events.Count, riAtk = ctx.RandomNumbersIndex, hpF0 = foe.Health, hpA0 = ash.Health, sig0 = StunStatusSignals(ctx, 1, 0), arc0 = StunStatusArchive(ctx, 1, 0);
        int ac = RuleCore.DeclareAttack(ctx, 0, 2, 1, 0, ranged: false);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(ac == RuleCodes.OK, "am45.attack.declareAttack.ok", "code=" + ac + " active=" + ctx.Active + " foe=" + Rich(foe));
        R.Ok(foe.IsAlive && foe.Health < hpF0 && foe.Health > 0, "am45.attack.foeRealDamageSurvives", "foe hp " + hpF0 + "→" + foe.Health + "/" + foe.MaxHealth + " alive=" + foe.IsAlive + " " + Rich(foe));
        R.Ok(ash.IsAlive, "am45.attack.ash62SurvivesCounter", "ash hp " + hpA0 + "→" + ash.Health + "/" + ash.MaxHealth + " alive=" + ash.IsAlive + " " + Rich(ash));
        R.Ok(foe.Has(StunKey) && foe.IsStunned && foe.KwValue(StunKey) == 1, "am45.attack.survivingEnemyStunnedByAsh62PermanentCanonicalConcussive", Rich(foe));
        R.Ok(StunStatusSignals(ctx, 1, 0) - sig0 == 1 && StunStatusArchive(ctx, 1, 0) - arc0 == 1 && CountLog(ctx, evAtk, "打晕了（Concussion）") == 1, "am45.attack.oneStatusAppliedStunEventOneLog", "signals=" + (StunStatusSignals(ctx, 1, 0) - sig0) + " archive=" + (StunStatusArchive(ctx, 1, 0) - arc0) + " log=" + CountLog(ctx, evAtk, "打晕了（Concussion）"));
        R.Ok(ash.Has(Canon) && ash.KwValue(Canon) == 1 && !ash.Has(Legacy) && ash.KwValue(Legacy) == 0 && RecCount(ash, Canon, 0) == 1 && TempCount(ash) == 0 && ash.Attack == 4 && ash.RangedAttack == 6 && ctx.RandomNumbersIndex == riAtk && Exec == 1 && Steps == 2 && Buffed == 2 && Drift == 0,
            "am45.after.ash62PermanentCanonicalKeptNoLegacyTempCountersFrozen", Rich(ash) + " " + Counters());
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("API", delegate { SectionApi(R, pool); });
            R.Section("STATIC_LEGACY", delegate { SectionStaticLegacy(R, pool); });
            R.Section("RUNTIME_KEYS", delegate { SectionRuntimeKeys(R, pool); });
            R.Section("COUNTER", delegate { SectionCounter(R, pool); });
            R.Section("ATOM_GSC69", delegate { SectionAtomGsc69(R, pool); });
            R.Section("ATOM_DIRECT_EXPIRY", delegate { SectionAtomDirectExpiry(R, pool); });
            R.Section("AM45_GRANT", delegate { SectionAm45(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
