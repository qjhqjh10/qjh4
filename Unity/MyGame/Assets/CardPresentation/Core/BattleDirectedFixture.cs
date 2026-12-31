// BattleDirectedFixture.cs — 🔶 仅测试（非原版/非产品路径）：Player 定向动态证据夹具（会话491）
//
// ── 为什么有它 ───────────────────────────────────────────────────────────────────────────────────────
//   会话485–486 落账的三批结构化 owner（GOF79 / Unstable81 18 行 / Pray655 23 行）只有 Editor L1 断言绿，
//   没有 Player 定向命中证据。自然局（-wfdrive 随机发牌）抽不到指定卡、也摆不出「有/无野兽」「真祈祷」等条件。
//   本文件只在 **自动驱动 `-wfdrive` + 环境变量 `WF_AUTODRIVE_TEST_FIXTURE` 设了已知名字** 时才做动作；
//   未设/空白 ⇒ `RunIfRequested` 第一条就 `yield break`：零注入、零日志、零状态变化、零随机消耗。
//   与 `BattleAutoDrive.InjectTestEnvCards`（WF_AUTODRIVE_TEST_ENV）同一纪律：测试夹具不是产品功能。
//
// ── 做法 ─────────────────────────────────────────────────────────────────────────────────────────────
//   在换牌完成、第一步之前，向**本机座位**的真实 BattleContext 注入真卡（CardDatabase 里的真 CardDef）：
//     · 手牌 + 能量（只为本夹具把 Energy/MaxEnergy 抬到 20，够付真卡费用）→ 走 `BattleDriver.SimulatePlay`
//       （与 `-wfdrive` 自然出牌同一条入口：LocalAct → RuleCore.PlayCard → 真实触发/结算泵）；
//     · 致死/祈祷动作走产品既有公开入口：Unstable 用既有自检伤害口 `RuleCore.HurtWithSourceForTest`
//       （同一 Hurt→CleanupDeaths→Pump 真链），Pray 用 `BattleDriver.SimulateUseAbility`（与真实点击同一条路）。
//   夹具**只读**引擎读数并打日志；不改规则、不伪造日志、不写 PersistentEffects、不改 RNG 表。
//
// ── 场景（WF_AUTODRIVE_TEST_FIXTURE）────────────────────────────────────────────────────────────────
//   GOF79_NEG        无友方野兽：真打出 GOF79 → 近战仍 3；owner exec+1 / declined+1 / applied+0。
//   GOF79_POS        先真打出 SW5 Hunting Wolf（真卡 keyword35 Beast）→ 再真打出 GOF79 → 近战 3→4；applied+1。
//   UNSTABLE66       真打出 GOF66 Rokkit Boy（3/5/5）→ 自检伤害口致死 → 观察随机自爆伤害/目标/计数。
//   UNSTABLE3        真打出 GOF3 Bomb Squig（2/2，abilities[0]=Backlash80 / [1]=Unstable81）→ 致死 →
//                    观察事件顺序（Backlash 先、不稳定后）与计数。
//   UNSTABLE3_CHAIN  真打出 3 张 GOF3 → 致死第 1 张 → 观察随机自爆是否命中并连锁打死另一张（随机，不保证命中）。
//   PRAY655_SOR15    真打出 SOR15 Celestian → `SimulateUseAbility` 真祈祷 → PE 挂载计数 + 旧 ops「Gain Shield」仍在。
//   PRAY655_SOR26    真打出 SOR26 Aestred-Thurga → 真祈祷 → PE 挂载 + 旧 ops（友方 +1 生命）+ 兄弟 t660 Shield 仍在。
//   PRAY655_SOR6     真打出 SOR6 Battle Sister Gunner → 真祈祷（需选敌方目标：试敌方督军槽）→ PE + 旧 ops 2 伤。
//
// ── 红线 ───────────────────────────────────────────────────────────────────────────────────────────
//   ⛔ 不把本夹具的绿当成验收：它只证明「真 Player 真入口走到该 owner 并产生对应读数」这一条定向证据。
//   ⛔ 不改任何 owner/truth/台账；未设环境变量时本文件对产品/默认自然局零影响。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;   // BattleDriver 在这个命名空间（同 BattleAutoDrive.cs 的 using）
using RuleEngine;
using UnityEngine;

public static class BattleDirectedFixture
{
    const string Tag = "[AutoDrive][TEST-FIXTURE]";

    static void L(string s) { Debug.Log(Tag + " " + s); }
    static void E(string s) { Debug.LogError(Tag + " " + s); }

    /// <summary>未设 `WF_AUTODRIVE_TEST_FIXTURE` ⇒ 立刻返回（零日志零动作）。设了未知名字 ⇒ 报错并什么都不做。</summary>
    public static IEnumerator RunIfRequested(BattleDriver drv)
    {
        string raw = null;
        try { raw = Environment.GetEnvironmentVariable("WF_AUTODRIVE_TEST_FIXTURE"); } catch { raw = null; }
        if (string.IsNullOrWhiteSpace(raw)) yield break;
        string fx = raw.Trim().ToUpperInvariant();
        var ctx = drv != null ? drv.Ctx : null;
        if (drv == null || ctx == null) { E("no driver/ctx fx=" + fx + " (TEST-ONLY)"); yield break; }
        L("BEGIN fixture=" + fx + " mySeat=" + drv.MyIndex + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " (TEST-ONLY WF_AUTODRIVE_TEST_FIXTURE; not product path)");
        switch (fx)
        {
            case "GOF79_NEG": yield return RunGof79(drv, false); break;
            case "GOF79_POS": yield return RunGof79(drv, true); break;
            case "UNSTABLE66": yield return RunUnstable66(drv); break;
            case "UNSTABLE3": yield return RunUnstable3(drv, 1, false); break;
            case "UNSTABLE3_CHAIN": yield return RunUnstable3(drv, 3, true); break;
            case "PRAY655_SOR15": yield return RunPray(drv, "SOR15", -1); break;
            case "PRAY655_SOR26": yield return RunPray(drv, "SOR26", -1); break;
            case "PRAY655_SOR6": yield return RunPray(drv, "SOR6", BoardSpec.WarlordSlot); break;
            default: E("unknown fixture=\"" + raw + "\" ⇒ 什么都不做 (TEST-ONLY)"); yield break;
        }
        L("END fixture=" + fx + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " winner=" + ctx.Winner);
    }

    // ── 公共小工具（只读/注入）──────────────────────────────────────────────────────────────────────
    static CardDef FindCard(string id)
    {
        var pool = CardDatabase.Load();
        return pool != null ? CardDatabase.FindById(pool, id) : null;
    }

    static UnitState FindOnBoard(BattleContext ctx, int seat, string id)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return null;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u != null && u.Card != null && u.Card.Id == id) return u;
        }
        return null;
    }

    static int SlotOf(BattleContext ctx, int seat, UnitState u)
    {
        if (ctx == null || u == null) return -1;
        for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[seat].Board[s], u)) return s;
        return -1;
    }

    static string BoardSnap(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[p].Board[s];
                if (u == null) continue;
                sb.Append(" [p").Append(p).Append("s").Append(s).Append(' ')
                  .Append(u.Card != null ? u.Card.Id : "?").Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
                  .Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack)
                  .Append(" fast=").Append(u.Has("fast") ? 1 : 0).Append(" shield=").Append(u.HasShield ? 1 : 0)
                  .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(']');
            }
        return sb.ToString();
    }

    static string EventsSince(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i] ?? "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            if (s.Length > 260) s = s.Substring(0, 260) + "…";
            sb.Append(" <E").Append(i).Append('>').Append(s);
        }
        return sb.ToString();
    }

    static string Gof79Counters()
    {
        return "exec=" + RuleCore.StructuredGof79ExecutionsForTest + " applied=" + RuleCore.StructuredGof79AppliedForTest
             + " declined=" + RuleCore.StructuredGof79DeclinedForTest + " drift=" + RuleCore.StructuredGof79DriftRejectsForTest;
    }

    static string UnstableCounters()
    {
        return "exec=" + RuleCore.StructuredUnstable81ExecutionsForTest + " declined=" + RuleCore.StructuredUnstable81DeclinedForTest
             + " emptyPool=" + RuleCore.StructuredUnstable81EmptyPoolForTest + " pickRolls=" + RuleCore.StructuredUnstable81TargetPickRollsForTest
             + " dmgRolls=" + RuleCore.StructuredUnstable81DamageRollsForTest + " dmgEvents=" + RuleCore.StructuredUnstable81DamageEventsForTest
             + " totalDealt=" + RuleCore.StructuredUnstable81TotalDealtForTest + " drift=" + RuleCore.StructuredUnstable81DriftRejectsForTest;
    }

    static string UnstableLast()
    {
        return "pool=" + RuleCore.StructuredUnstable81LastPoolSizeForTest + " pickIdx=" + RuleCore.StructuredUnstable81LastPickedIndexForTest
             + " tgtSeat=" + RuleCore.StructuredUnstable81LastTargetSeatForTest + " tgtSlot=" + RuleCore.StructuredUnstable81LastTargetSlotForTest
             + " tgtName=" + (RuleCore.StructuredUnstable81LastTargetNameForTest ?? "null")
             + " rolled=" + RuleCore.StructuredUnstable81LastDamageRolledForTest + " dealt=" + RuleCore.StructuredUnstable81LastDealtForTest
             + " hpBefore=" + RuleCore.StructuredUnstable81LastTargetHealthBeforeForTest + " hpAfter=" + RuleCore.StructuredUnstable81LastTargetHealthAfterForTest;
    }

    static string PrayCounters()
    {
        return "exec=" + RuleCore.StructuredPray655ExecutionsForTest + " attachments=" + RuleCore.StructuredPray655AttachmentsForTest
             + " already=" + RuleCore.StructuredPray655AlreadyPresentForTest + " declined=" + RuleCore.StructuredPray655DeclinedForTest
             + " drift=" + RuleCore.StructuredPray655DriftRejectsForTest;
    }

    /// <summary>等到本机回合（对手先手时用 AutoDrive 同一条 SimulateAiTurn 让对手走完这一拍）。</summary>
    static IEnumerator EnsureMyTurn(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        int guard = 0;
        while (!ctx.IsOver && ctx.Active != drv.MyIndex && guard++ < 6)
        {
            L("ensureMyTurn: active=" + ctx.Active + " != my=" + drv.MyIndex + " → drv.SimulateAiTurn() 让对手走完 (pass " + guard + ")");
            drv.SimulateAiTurn();
            yield return new WaitForSeconds(0.6f);
        }
        // 回合初抽牌/回合开始队列在原版是「抬头 1.5 s 之后」才补的延迟相位；等它走完再动手，
        // 免得夹具在转场中途做「本回合第一个动作」（会话491 首版 GOF79_NEG 即撞上：同一张卡在 POS 走结构化、在 NEG 没走）。
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.8f);
        RuleCore.PumpActionQueues(ctx);
        L("ensureMyTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + drv.MyIndex + " over=" + ctx.IsOver + " settled energy=" + ctx.Players[drv.MyIndex].Energy + "/" + ctx.Players[drv.MyIndex].MaxEnergy);
    }

    static void RaiseEnergy(BattleContext ctx, int seat)
    {
        var ps = ctx.Players[seat];
        int e0 = ps.Energy, m0 = ps.MaxEnergy;
        ps.Energy = 20; ps.MaxEnergy = 20;
        L("energy seat=" + seat + " " + e0 + "/" + m0 + " → " + ps.Energy + "/" + ps.MaxEnergy + " (fixture only)");
    }

    static CardInstance AddToHand(BattleContext ctx, int seat, CardDef def)
    {
        var inst = ctx.NewInstance(def);
        ctx.Players[seat].Hand.Add(inst);
        return inst;
    }

    static int HandIndexOf(BattleContext ctx, int seat, CardInstance inst)
    {
        return ctx.Players[seat].Hand.IndexOf(inst);
    }

    // ── GOF79 ───────────────────────────────────────────────────────────────────────────────────────
    static IEnumerator RunGof79(BattleDriver drv, bool withBeast)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("GOF79: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c79 = FindCard("GOF79");
        if (c79 == null) { E("GOF79: CardDatabase 找不到 GOF79"); yield break; }
        L("GOF79 def: id=" + c79.Id + " name=" + c79.Name + " cost=" + c79.Cost + " isUnit=" + c79.IsUnit + " keywordId=" + c79.KeywordId);

        if (withBeast)
        {
            var cWolf = FindCard("SW5");
            if (cWolf == null) { E("GOF79_POS: CardDatabase 找不到 SW5"); yield break; }
            string why; bool? isBeast = cWolf.IsKeyword(35, out why);
            L("GOF79_POS beast def: id=" + cWolf.Id + " name=" + cWolf.Name + " cost=" + cWolf.Cost + " keywordId=" + cWolf.KeywordId + " IsKeyword(35)=" + (isBeast.HasValue ? isBeast.Value.ToString() : "unknown") + " why=" + (why ?? ""));
            var instW = AddToHand(ctx, me, cWolf);
            int evW = ctx.Events.Count;
            int idxW = HandIndexOf(ctx, me, instW);
            string g0W = Gof79Counters();
            int codeW = drv.SimulatePlay(idxW, 0);
            yield return new WaitForSeconds(1.0f);
            var wolf = FindOnBoard(ctx, me, "SW5");
            int wolfSlot = SlotOf(ctx, me, wolf);
            bool wolfBeast = false; string why2;
            if (wolf != null) { bool? k = wolf.Card.IsKeyword(35, out why2); wolfBeast = k.HasValue && k.Value; }
            L("GOF79_POS after Beast play: handIdx=" + idxW + " code=" + codeW + " onBoard=" + (wolf != null) + " slot=" + wolfSlot + " alive=" + (wolf != null && wolf.IsAlive) + " cardKeywordId=" + (wolf != null ? wolf.Card.KeywordId : -999) + " IsKeyword(35)=" + wolfBeast + " atk=" + (wolf != null ? wolf.Attack : -999) + " hp=" + (wolf != null ? wolf.Health : -999));
            L("GOF79_POS board after Beast:" + BoardSnap(ctx));
            L("GOF79_POS events after Beast:" + EventsSince(ctx, evW));
            L("GOF79_POS counters after Beast: " + Gof79Counters() + " (before=" + g0W + ")");
            if (wolf == null || wolfSlot < 0) { E("GOF79_POS: Beast 没落在我方场上 ⇒ 不做后续，如实失败"); yield break; }
        }
        else
        {
            int beastOnMine = 0;
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var t = ctx.Players[me].Board[s];
                if (t == null || s == BoardSpec.WarlordSlot) continue;
                string w; bool? k = t.Card.IsKeyword(35, out w);
                if (k.HasValue && k.Value) beastOnMine++;
            }
            L("GOF79_NEG precondition: friendlyBeastsOnBoard=" + beastOnMine + " (expect 0)");
        }

        var inst = AddToHand(ctx, me, c79);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string before = Gof79Counters();
        string snap0 = BoardSnap(ctx);
        L("GOF79 play: fixture=" + (withBeast ? "GOF79_POS" : "GOF79_NEG") + " handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ctx.Players[me].Energy + " countersBefore[" + before + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        var u79 = FindOnBoard(ctx, me, "GOF79");
        int slot79 = SlotOf(ctx, me, u79);
        L("GOF79_RESULT fixture=" + (withBeast ? "GOF79_POS" : "GOF79_NEG") + " playCode=" + code + " landedSlot=" + slot79
            + " onBoard=" + (u79 != null) + " attack=" + (u79 != null ? u79.Attack : -999) + " rangedAttack=" + (u79 != null ? u79.RangedAttack : -999)
            + " health=" + (u79 != null ? u79.Health : -999) + "/" + (u79 != null ? u79.MaxHealth : -999)
            + " countersBefore[" + before + "] countersAfter[" + Gof79Counters() + "]");
        L("GOF79 boardBefore:" + snap0);
        L("GOF79 boardAfter:" + BoardSnap(ctx));
        // 只读诊断（不执行、不计数）：同一条运行时所有权谓词在触发**之后**再问一次，用来区分「闸此刻判不了」与「触发时载体/时机不同」。
        bool ownsNow = u79 != null && RuleCore.StructuredGof79OwnsForTest(u79.Card);
        bool handlesNow = u79 != null && RuleCore.StructuredGof79HandlesKeywordForTest(ctx, u79, "rally", null);
        L("GOF79 diagReadOnly: ownsForTest=" + ownsNow + " handlesKeywordForTestNow=" + handlesNow + " unitHasRally=" + (u79 != null && u79.Has("rally")) + " counters[" + Gof79Counters() + "]");
        L("GOF79 events:" + EventsSince(ctx, ev0));
    }

    // ── Unstable81 ─────────────────────────────────────────────────────────────────────────────────
    static IEnumerator RunUnstable66(BattleDriver drv)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("UNSTABLE66: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("GOF66");
        if (c == null) { E("UNSTABLE66: CardDatabase 找不到 GOF66"); yield break; }
        L("UNSTABLE66 def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " keywordId=" + c.KeywordId + " traitsKnown=" + c.CardTraitsKnown);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        int code = drv.SimulatePlay(idx, 0);
        yield return new WaitForSeconds(1.2f);
        var u = FindOnBoard(ctx, me, "GOF66");
        int slot = SlotOf(ctx, me, u);
        L("UNSTABLE66 after play: code=" + code + " slot=" + slot + " onBoard=" + (u != null) + " hp=" + (u != null ? u.Health : -999) + "/" + (u != null ? u.MaxHealth : -999) + " atk=" + (u != null ? u.Attack : -999) + " hasUnstable=" + (u != null && u.Has("unstable")));
        if (u == null || slot < 0) { E("UNSTABLE66: GOF66 没上场 ⇒ 如实失败"); L("UNSTABLE66 events:" + EventsSince(ctx, ev0)); yield break; }
        RuleCore.PumpActionQueues(ctx);
        string c0 = UnstableCounters();
        L("UNSTABLE66 before kill: counters[" + c0 + "]");
        L("UNSTABLE66 boardBeforeKill:" + BoardSnap(ctx));
        int ev1 = ctx.Events.Count;
        int hurt = RuleCore.HurtWithSourceForTest(ctx, u, 99, "WF_TEST_FIXTURE_UNSTABLE81");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        bool still = FindOnBoard(ctx, me, "GOF66") != null;
        L("UNSTABLE66_RESULT kill=HurtWithSourceForTest(99) hurtReturned=" + hurt + " victimStillOnBoard=" + still + " victimAlive=" + u.IsAlive + " victimHp=" + u.Health
            + " countersBefore[" + c0 + "] countersAfter[" + UnstableCounters() + "] last[" + UnstableLast() + "]");
        L("UNSTABLE66 boardAfterKill:" + BoardSnap(ctx));
        L("UNSTABLE66 eventsAfterKill:" + EventsSince(ctx, ev1));
    }

    static IEnumerator RunUnstable3(BattleDriver drv, int copies, bool chainMode)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("UNSTABLE3: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("GOF3");
        if (c == null) { E("UNSTABLE3: CardDatabase 找不到 GOF3"); yield break; }
        L("UNSTABLE3 def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " keywordId=" + c.KeywordId + " mode=" + (chainMode ? "CHAIN" : "SINGLE") + " copies=" + copies);
        var played = new List<UnitState>();
        for (int k = 0; k < copies; k++)
        {
            var inst = AddToHand(ctx, me, c);
            int idx = HandIndexOf(ctx, me, inst);
            int code = drv.SimulatePlay(idx, 0);
            yield return new WaitForSeconds(0.9f);
            L("UNSTABLE3 play#" + (k + 1) + ": code=" + code + " board:" + BoardSnap(ctx));
        }
        RuleCore.PumpActionQueues(ctx);
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var t = ctx.Players[me].Board[s];
            if (t != null && t.Card != null && t.Card.Id == "GOF3") played.Add(t);
        }
        if (played.Count == 0) { E("UNSTABLE3: 没有 GOF3 上场 ⇒ 如实失败"); yield break; }
        var victim = played[0];
        string c0 = UnstableCounters();
        int ev1 = ctx.Events.Count;
        L("UNSTABLE3 before kill: victim=played[0] slot=" + SlotOf(ctx, me, victim) + " hp=" + victim.Health + " counters[" + c0 + "]");
        L("UNSTABLE3 boardBeforeKill:" + BoardSnap(ctx));
        int hurt = RuleCore.HurtWithSourceForTest(ctx, victim, 99, "WF_TEST_FIXTURE_UNSTABLE3");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        int alive3 = 0; for (int i = 0; i < played.Count; i++) if (played[i].IsAlive && SlotOf(ctx, me, played[i]) >= 0) alive3++;
        L("UNSTABLE3_RESULT mode=" + (chainMode ? "CHAIN" : "SINGLE") + " kill=HurtWithSourceForTest(99) hurtReturned=" + hurt + " copiesPlayed=" + played.Count + " stillOnBoardAlive=" + alive3
            + " countersBefore[" + c0 + "] countersAfter[" + UnstableCounters() + "] last[" + UnstableLast() + "]");
        L("UNSTABLE3 boardAfterKill:" + BoardSnap(ctx));
        L("UNSTABLE3 eventsAfterKill:" + EventsSince(ctx, ev1));
    }

    // ── Pray655 ────────────────────────────────────────────────────────────────────────────────────
    static string PraySnap(UnitState u)
    {
        if (u == null) return "unit=null";
        var pe = Enchantments.FindPray(u);
        return "id=" + u.Card.Id + " hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " shield=" + (u.HasShield ? 1 : 0)
             + " pe=" + (pe != null ? "attached" : "none") + " activeEnchantments=" + (u.Instance != null && u.Instance.ActiveEnchantments != null ? u.Instance.ActiveEnchantments.Count : -1)
             + " activeEffects=" + (u.Instance != null && u.Instance.ActiveEffects != null ? u.Instance.ActiveEffects.Count : -1);
    }

    static IEnumerator RunPray(BattleDriver drv, string cardId, int targetSlot)
    {
        string fx = "PRAY655_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " hasActive=" + c.HasActiveAbility + " enchantTrait=" + c.EnchantTrait + " keywordId=" + c.KeywordId);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int code = drv.SimulatePlay(idx, 0);
        yield return new WaitForSeconds(1.2f);
        var u = FindOnBoard(ctx, me, cardId);
        int slot = SlotOf(ctx, me, u);
        RuleCore.PumpActionQueues(ctx);
        L(fx + " after play: code=" + code + " slot=" + slot + " onBoard=" + (u != null) + " counters[" + PrayCounters() + "]");
        if (u == null || slot < 0) { E(fx + ": " + cardId + " 没上场 ⇒ 如实失败"); L(fx + " board:" + BoardSnap(ctx)); yield break; }
        L(fx + " beforePray: self[" + PraySnap(u) + "] board:" + BoardSnap(ctx));
        // 新上场的单位本回合已耗尽（会话491 实测：SOR15 刚落地 CanUseActiveAbility=6 ErrExhausted；Vanguard 不给主动能力充能）
        // ⇒ 像真人一样过一回合：结束我方回合 → 对手 AI 走完这一拍 → 回到我方下一回合再祈祷。
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn()");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver);
        if (!ctx.IsOver && ctx.Active != me)
        {
            drv.SimulateAiTurn();
            yield return new WaitForSeconds(1.0f);
        }
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        u = ctx.Players[me].Board[slot];
        L(fx + " nextOwnTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " overWinner=" + ctx.Winner + " unitStillOnSlot=" + (u != null) + " self[" + PraySnap(u) + "] board:" + BoardSnap(ctx));
        if (ctx.IsOver || u == null || !u.IsAlive) { E(fx + ": 过一回合后单位不在场或对局已结束 ⇒ 如实失败（不做祈祷）"); yield break; }
        int canCode = RuleCore.CanUseActiveAbility(ctx, me, slot, targetSlot);
        string c0 = PrayCounters();
        int ev1 = ctx.Events.Count;
        L(fx + " pray: CanUseActiveAbility(slot=" + slot + ", targetSlot=" + targetSlot + ")=" + canCode + " countersBefore[" + c0 + "]");
        // 与 `-wfhuman` 的 NextUiAction 同一条 UI 入口：点选单位（开选择器）→ 看有没有 Ability 项 → 点它 → 若要目标再点目标。
        // ⚠️ 不用 `SimulateUseAbility` 包装：它内部要求 `u.HasAbility`（旧正文 Ability）或 ④ 档纯主动能力；
        //    带替代行动关键词（`AlternativeActionKeyword` = pray）的卡两者都不满足 ⇒ 包装会直接回 14 ErrNoAbility（会话491 实测），
        //    但选择器里 `Ability` 项是亮的（RuleCore.CanUseActiveAbility=0）。这里逐拍调用同一组 Simulate* 口并记录每一步读数。
        string altKw = u != null ? RuleCore.AlternativeActionKeyword(u) : null;
        bool opened = drv.SimulateOpenCommand(slot);
        bool hasAbilityCmd = drv.HasCommand(AttackKind.Ability);
        L(fx + " praySelector: opened=" + opened + " hasAbilityCmd=" + hasAbilityCmd + " altKeyword=" + (altKw ?? "null") + " unitHasAbility=" + (u != null && u.HasAbility));
        int rcode = -1;
        if (opened && hasAbilityCmd)
        {
            drv.SimulateCommand(AttackKind.Ability);
            if (targetSlot >= 0) rcode = drv.SimulateResolve(targetSlot);
            else rcode = 0;   // 无目标：CommitCommand 内已 Resolve；以计数器/状态为准
        }
        else { drv.SimulateDeselect(); }
        yield return new WaitForSeconds(1.5f);
        var uAfter = ctx.Players[me].Board[slot];
        var pe = uAfter != null ? Enchantments.FindPray(uAfter) : null;
        L(fx + "_RESULT simCode=" + rcode + " canCode=" + canCode + " slotStill=" + (uAfter != null) + " peId=" + (pe != null && pe.Card != null ? pe.Card.Id : "none")
            + " counteredAfter[" + PrayCounters() + "] countersBefore[" + c0 + "]");
        L(fx + " afterPray: self[" + PraySnap(uAfter) + "]");
        L(fx + " boardAfterPray:" + BoardSnap(ctx));
        L(fx + " eventsAfterPray:" + EventsSince(ctx, ev1));
    }
}
