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
//   ── 会话495 追加：原子引擎 v1–v3（StructuredAbility_AtomEngine）定向动态证据；只读 `RuleCore.StructuredAtom*ForTest` 计数/快照。
//   ATOM_ASH45       真战术 ASH45 Banshee Mask（truth trigger0 [FixedDamage 3→Stun]，ta30 点定）→ 目标取敌方督军槽 → 3 伤 + 眩晕。
//   ATOM_AM42        真战术 AM42 Pinning Fire（同形 [FixedDamage 2→Stun]）→ 敌方督军槽 → 2 伤 + 眩晕。
//   ATOM_GSC28       真部队 GSC28 Hulking Aberrant（ambush 670 [AddStats 自身 近战+2 → Stun 敌方随机1 未眩晕者]，7/0/1/7）：
//                    真打出 ⇒ 只面朝下上场（不触发）；过一回合后真攻击敌方督军 ⇒ 翻开 → 原子两步骤 → 续攻。
//   ATOM_GSC9        真部队 GSC9 Acolyte Hybrid（ambush 单原子 AddStats：近战+2、远程+2；4/1/0/4）同上打法。
//   ATOM_GSC11       真部队 GSC11 Neophyte Heavy（ambush 单原子 FixedDamage 2 点随机敌方；1/5/0/4；v1 关键词路代表）同上打法。
//   ── 会话495续 追加：原子引擎 v4（lane tactic_body_buffothers，ca30 buffOthers 两行永久 addStats）定向动态证据。
//   ATOM_TL44        先真打出 SW5 Hunting Wolf（真卡 1 费 2/0/0/2 Beast）→ 真战术 TL44 Hardened Biology（费3，[ta30_chosen 护甲+2 → ta30_chosen 生命+1]）
//                    点定该狼的实际槽位 → Armour 0→2、Health 2/2→3/3，其它不变；buffed=2 steps=2。
//   ATOM_GOF98       先真打出 SW5 Hunting Wolf → 真战术 GOF98 Gnarled and Rugged（费1，[ta30_chosen 生命+2 → ta90_friendly_beast 近战+2]）点定该狼 →
//                    Health 2/2→4/4、Attack 2→4；buffed=2 steps=2（chosen 确为 keyword35 Beast 时才加攻）。
//   ATOM_AM74        先真打出 4 张 SW5 Hunting Wolf（占满左翼或按实际落位）→ 现场用 MobEvent300Rules.AdjacentUnits 选出带最多相邻友方部队的 chosen →
//                    真战术 AM74 Forged Killers（费3，[ta30_chosen 远程+2 → ta110_adjacent_friendly_minions 远程+2]）点定 chosen 槽 →
//                    chosen 与每个相邻友方非残骸部队 RangedAttack 0→2（chosen 只 +2 不双加），不相邻友军/双方督军不变；buffed=1+相邻数。
//   ── 会话495第三段 追加：原子引擎 v5（EC7 关键词路 ca30 buffOthers ta10 友方含自己 · BL73 战术 [FixedDamage→Stun ta90 仅敌方部队]）定向动态证据。
//   ATOM_BL73        真手牌 BL73 Malicious Volleys（2费 targeted，[2 点伤害 → 若为部队则眩晕]）：本机回合先结束回合让对手 AI 走完，
//                    过到下一自己回合扫描敌方场上存活非残骸部队，优先 Health≥3 且未晕/不免疫者中 Health 最大者作 enemySlot → 真 `SimulatePlay(idx, enemySlot)`；
//                    期望正向：该部队 hp−2 仍存活且 stun 0→1；applied+1 stunned+1；多等至多 3 个 AI 回合仍无部队才改打敌方督军（WARLORD_BRANCH：hp−2 不晕）。
//   ATOM_EC7         先真打出 2 张 SW5 Hunting Wolf 作多目标见证 → 真手牌 EC7 Tormentor Obsessionist（4费 3/4/0/5，狂喜3；真 `SimulatePlay(idx,0)` 上场）→
//                    对该 EC7 本单位调既有自检伤害口 `RuleCore.HurtWithSourceForTest(ctx, ec7, 2, "WF_TEST_FIXTURE_ATOM_EC7")`（若其当前血量>5 才改用刚好降到阈值的最小伤害）→
//                    真 Hurt 扣血 5→3 存活 → 狂喜越线 → FireTriggerOnBoard(ecstasy) → 原子 `原子引擎[AddStats]·EC7·ecstasy` → 己方在场非残骸部队含自己各 RangedAttack +2 恰一次（buffed=目标数）。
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
            // 会话495 · 原子引擎 v1–v3 定向动态证据（见文件头；只读计数/状态，不改规则）
            case "ATOM_ASH45": yield return RunAtomTactic(drv, "ASH45"); break;
            case "ATOM_AM42": yield return RunAtomTactic(drv, "AM42"); break;
            case "ATOM_GSC28": yield return RunAtomAmbushUnit(drv, "GSC28"); break;
            case "ATOM_GSC9": yield return RunAtomAmbushUnit(drv, "GSC9"); break;
            case "ATOM_GSC11": yield return RunAtomAmbushUnit(drv, "GSC11"); break;
            // 会话495续 · 原子引擎 v4（战术 [AddStats buffOthers ×2]，真手牌自然出牌；只读计数/状态，不改规则）
            case "ATOM_TL44": yield return RunAtomFriendlyBuffTactic(drv, "TL44"); break;
            case "ATOM_GOF98": yield return RunAtomFriendlyBuffTactic(drv, "GOF98"); break;
            case "ATOM_AM74": yield return RunAtomAm74(drv); break;
            // 会话495第三段 · 原子引擎 v5（EC7 关键词路 ca30 buffOthers ta10 友方含自己；BL73 战术 [FixedDamage→Stun ta90 仅敌方部队]）
            case "ATOM_BL73": yield return RunAtomBl73(drv); break;
            case "ATOM_EC7": yield return RunAtomEc7(drv); break;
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

    /// <summary>把「刚交回本机的这一拍」收尾到与生产一致（只调既有测试窄口 + 等真实时间，不改规则）。
    /// 生产里 AI 交回合是成对的：`DriveAiTurn` / `AiEndTurnSoon` = `EndTurnAndAdvance(1 - _me); ResetClock(); RefreshAll();`
    /// （BattleDriver.cs:19149-19151 / :35110-35112）。`ResetClock` → `ShowYourTurnHeadsUp` → `HoldForTurnHeadsUp`
    /// 在 1.5 s 后回调 `RuleCore.ResolvePendingTurnDraw`，才跑 `BeginTurnTail`（抽牌 / turn_start / `RefreshForNewTurn` 解疲劳）。
    /// `SimulateAiTurn`（:33909-33919）没有 `ResetClock` 这一拍 ⇒ 本地人类回合的 `PendingTurnDraw` 会一直挂着，
    /// 新上场单位到下一个自己的回合仍 `Exhausted`（会话495 实测）。这里用同一个 ResetClock 的公开测试窄口补排期，
    /// 并等 &gt; 1.5 s 让真 Player 的 Update 把排期回调弹出来；不改引擎/不碰 Exhausted 判据。</summary>
    static IEnumerator SettleLocalTurnStart(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        if (ctx == null || ctx.IsOver || ctx.Active != drv.MyIndex) yield break;
        if (ctx.PendingTurnDraw)
        {
            L("settleTurnStart: turn=" + ctx.Turn + " active=" + ctx.Active + " pending=True → drv.SimulateResetClockForTest()（补生产 AI 交回合的 ResetClock 配对）");
            drv.SimulateResetClockForTest();
            // > BattleDriver.TurnHeadsUpHold（1.5 s）：让 Update 推 _clock 到期执行 ResolvePendingTurnDraw；再多留一点余量。
            yield return new WaitForSeconds(1.8f);
            L("settleTurnStart: after wait turn=" + ctx.Turn + " active=" + ctx.Active + " pending=" + ctx.PendingTurnDraw);
        }
        RuleCore.PumpActionQueues(ctx);
    }

    /// <summary>等到本机回合（对手先手时用 AutoDrive 同一条 SimulateAiTurn 让对手走完这一拍）。</summary>
    static IEnumerator EnsureMyTurn(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        if (ctx == null) yield break;
        // 开局 `RuleCore.BeginTurn` 可能比 AutoDrive 的夹具入口晚一拍（会话495 实测：BEGIN turn=0 active=1）。
        // 先等开局回合真正开始，免得在 turn=0 就抢先 SimulateAiTurn 造成 turn 0→2 的双重开局竞态。
        for (float tOpen = 0f; tOpen < 5f && !ctx.IsOver && ctx.Turn < 1; tOpen += Time.unscaledDeltaTime) yield return null;
        L("ensureMyTurn: opening settled turn=" + ctx.Turn + " active=" + ctx.Active + " pending=" + ctx.PendingTurnDraw);
        int guard = 0;
        while (!ctx.IsOver && ctx.Active != drv.MyIndex && guard++ < 6)
        {
            L("ensureMyTurn: active=" + ctx.Active + " != my=" + drv.MyIndex + " → drv.SimulateAiTurn() 让对手走完 (pass " + guard + ")");
            drv.SimulateAiTurn();
            yield return SettleLocalTurnStart(drv);   // 交回本机 ⇒ 补 ResetClock 配对并等 1.5 s 延迟 tail 真跑完
            yield return new WaitForSeconds(0.6f);
        }
        if (!ctx.IsOver && ctx.Active == drv.MyIndex) yield return SettleLocalTurnStart(drv);   // 自然 AI 驱动已交回本机时同样收尾
        // 回合初抽牌/回合开始队列在原版是「抬头 1.5 s 之后」才补的延迟相位；等它走完再动手，
        // 免得夹具在转场中途做「本回合第一个动作」（会话491 首版 GOF79_NEG 即撞上：同一张卡在 POS 走结构化、在 NEG 没走）。
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.8f);
        RuleCore.PumpActionQueues(ctx);
        L("ensureMyTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + drv.MyIndex + " over=" + ctx.IsOver + " pending=" + ctx.PendingTurnDraw + " settled energy=" + ctx.Players[drv.MyIndex].Energy + "/" + ctx.Players[drv.MyIndex].MaxEnergy);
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
        }
        // 生产 DriveAiTurn 交回本机必成对调 ResetClock（→ 1.5 s 后 ResolvePendingTurnDraw）；SimulateAiTurn 没这一拍。
        // 这里补同一拍并等 ≥1.8 s，让本机新回合的 BeginTurnTail 真跑到（RefreshForNewTurn 解疲劳 + 抽牌 + turn_start）。
        // 若等待期间自然 Update 的 DriveAiTurn 已把回合交回本机并排好补跑，下面这个口同样幂等：pending 已清则直接跳过。
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        u = ctx.Players[me].Board[slot];
        L(fx + " nextOwnTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " overWinner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " unitStillOnSlot=" + (u != null) + " self[" + PraySnap(u) + "] board:" + BoardSnap(ctx));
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

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495 · 原子引擎 v1–v3 定向动态证据（RuleEngine/Core/StructuredAbility_AtomEngine.cs）
    //  · 只读：RuleCore.StructuredAtom*ForTest 计数/快照、UnitState 公开状态、ctx.Events 原文。
    //  · 不直接调 StructuredAtomTryExecute*ForTest 冒充真打；全部走 BattleDriver 的真实产品入口
    //    （SimulatePlay → LocalAct → RuleCore.PlayCard；攻击 = SimulateOpenCommand/SimulateCommand/SimulateResolve，
    //     与 BattleAutoDrive 的 UI 代打同一组口 → DeclareAttack）。
    //  · 伏击（ambush → trigger 670）真实触发条件（RuleCore.DeclareAttackCore / ApplyDamageCore / FlipAmbushOnAttacked）：
    //    面朝下上场的伏击单位在【卡主自己回合】出手（DeclareAttack 先翻开 → FireTriggerAt(ambush) → 续攻再打）
    //    或在自己回合真挨伤害才触发；打出时 PlayCardCore 只发 Rally，不发 Ambush ⇒ AFTER_PLAY 计数应为 0。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomCounters()
    {
        // 名字逐个取自 AtomEngine `_atomKit` 的公开 ForTest 属性（executions/applied/stunned/buffed/steps/declined + drift）
        return "executions=" + RuleCore.StructuredAtomExecutionsForTest + " applied=" + RuleCore.StructuredAtomAppliedForTest
             + " stunned=" + RuleCore.StructuredAtomStunnedForTest + " buffed=" + RuleCore.StructuredAtomBuffedForTest
             + " steps=" + RuleCore.StructuredAtomStepsForTest + " declined=" + RuleCore.StructuredAtomDeclinedForTest
             + " drift=" + RuleCore.StructuredAtomDriftRejectsForTest;
    }

    static string AtomSnap(UnitState u)
    {
        if (u == null) return "unit=null";
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " name=" + (u.Name ?? "?") + " hp=" + u.Health + "/" + u.MaxHealth
             + " atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " alive=" + (u.IsAlive ? 1 : 0)
             + " stun=" + (u.Has("stun") ? 1 : 0) + " isStunned=" + (u.IsStunned ? 1 : 0)
             + " faceDown=" + (u.FaceDown ? 1 : 0) + " hasAmbush=" + (u.Has("ambush") ? 1 : 0)
             + " exhausted=" + (u.Exhausted ? 1 : 0) + " unstunnable=" + (RuleCore.StunBlockedByTraits(u) ? 1 : 0);
    }

    static string AtomBoardSnap(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[p].Board[s];
                if (u == null) continue;
                sb.Append(" [p").Append(p).Append("s").Append(s).Append(' ').Append(AtomSnap(u)).Append(']');
            }
        return sb.ToString();
    }

    static string AtomEnemyList(BattleContext ctx, int seat)
    {
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            sb.Append(" [p").Append(seat).Append("s").Append(s).Append(' ').Append(AtomSnap(u)).Append(']');
        }
        if (sb.Length == 0) sb.Append(" (none)");
        return sb.ToString();
    }

    /// <summary>只读快照：同一套 StructuredAtomSnapshotForTest（编译计划，不执行、不计数）。</summary>
    static string AtomPlanSnap(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0]);
        return "ownsTacticBody=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c) + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush")
             + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null") + " snapshot=[" + plan + "]";
    }

    /// <summary>只挑原子引擎自己的事件原文（不截断），便于 grep 数值/计数；其余事件仍由 EventsSince 给出。</summary>
    static string AtomEngineEvents(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.IndexOf("原子引擎", StringComparison.Ordinal) < 0 && s.IndexOf("B492ATOM", StringComparison.Ordinal) < 0) continue;
            s = s.Replace("\r", " ").Replace("\n", " ");
            sb.Append(" <E").Append(i).Append('>').Append(s);
        }
        return sb.Length == 0 ? " (no 原子引擎/B492ATOM event since E" + from + ")" : sb.ToString();
    }

    // ── 原子引擎 v2：战术正文组合 [FixedDamage → Stun]（ASH45 / AM42）─────────────────────────────────
    // truth（B493）：ASH45 = Banshee Mask，费3，trigger0 ThisCardPlayed，logic[0] ca10 FixedDamage 3 点 ta30 点定 + logic[1] ca130 Stun 同 ta30；
    //                AM42  = Pinning Fire，费2，同形 FixedDamage 2 点。targeted=1，由玩家点定一个「enemy」。
    // Player 真入口：SimulatePlay(idx, slot) → LocalAct → RuleCore.PlayCard（战术分流 PlayTactic(ctx,_me,idx,ChosenTargetSlot(null,slot))）
    //   → PlayTacticCore（side=enemy 时 chosen = ctx.Players[1-p].Board[slot]）→ 正文延迟体 → RunTacticBodyOpsWithDamageHealOwner
    //   → TryExecuteStructuredAtomTactic。真实开局敌方督军在 Board[WarlordSlot]=4（ash45/am42 的 Editor POS 分别用敌方随从槽0/敌方督军槽4）。
    // 期望（B493 POS，无护甲无减伤的敌方督军）：playCode=0；督军 HP −3（ASH45）/ −2（AM42）且存活；Has("stun")=1 且 IsStunned=1；
    //   计数 executions=1 steps=2 applied=1 stunned=1 buffed=0 declined=0 drift=0；
    //   事件顺序：原子引擎[FixedDamage]·<id>·step0 → 原子引擎[Stun]·<id>·step1 → 原子引擎[FixedDamage+Stun]·<id>·tactic（damageHits=1 stunned=1）。
    static IEnumerator RunAtomTactic(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomPlanSnap(c));
        var hero = ctx.Players[foe].Warlord;
        int heroSlot = SlotOf(ctx, foe, hero);
        bool heroAtTarget = hero != null && heroSlot == BoardSpec.WarlordSlot && ReferenceEquals(ctx.Players[foe].Board[BoardSpec.WarlordSlot], hero);
        string heroBefore = AtomSnap(hero);
        L(fx + " targetProbe: targetSlot=" + BoardSpec.WarlordSlot + " foeWarlordAtSlot=" + heroSlot + " atWarlordSlot=" + heroAtTarget + " [" + heroBefore + "]");
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        int h0 = ctx.Players[me].Hand.Count;
        L(fx + " boardBefore:" + AtomBoardSnap(ctx));
        L(fx + " play: handIdx=" + idx + " handCount=" + h0 + " energy=" + e0 + " targetSlot=" + BoardSpec.WarlordSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, BoardSpec.WarlordSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var heroAfter = ctx.Players[foe].Board[BoardSpec.WarlordSlot];
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count
            + " targetSlot=" + BoardSpec.WarlordSlot + " targetBefore[" + heroBefore + "] targetAfter[" + AtomSnap(heroAfter) + "]"
            + " myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── 原子引擎 v1/v3：部队关键词路，触发关键字均为 ambush（670）────────────────────────────────────
    // GSC28（B494）：费6，7/0/1/7，[AddStats 自身 近战+2 → Stun 敌方 ta10 随机1（traitsFilter=100 excludeTrait=1 ⇒ 只挑未眩晕；含督军/随从）]。
    //    期望 RESULT：executions=1 steps=2 buffed=1 stunned=1 applied=0 declined=0 drift=0；enemyStunnedNew=1；
    //    事件含 原子引擎[AddStats]·GSC28·ambush·step0（melee+2 … 已施加到 … Attack=9 RangedAttack=0 Armour=1 Health=7/7）
    //    → 原子引擎[Stun]·GSC28·ambush·step1（… 1/1 个目标结算）→ 原子引擎[AddStats+Stun]·GSC28·ambush（… damageHits=0 buffHits=1 stunHits=1）。
    // GSC9（B494）：费3，4/1/0/4，单原子 AddStats：近战+2、远程+2。期望 executions=1 steps=1 buffed=1 stunned=0 applied=0 declined=0 drift=0；
    //    事件 原子引擎[AddStats]·GSC9·ambush（melee+2 ranged+2 … 已施加到 … Attack=6 RangedAttack=3 Armour=0 Health=4/4）。
    // GSC11（B492）：费3，1/5/0/4，单原子 FixedDamage 2 点随机 1 个敌方（含督军/随从/残骸）。期望 executions=1 steps=1 applied=1 stunned=0 buffed=0 declined=0 drift=0；
    //    事件 原子引擎[FixedDamage]·GSC11·ambush（… 固定值 2 … 对 1/1 张结算 … 本次 1 个目标）。
    // 打法：EnsureMyTurn → 真打出（只面朝下上场，AFTER_PLAY 计数必须为 0）→ SimulateEndTurn → SimulateAiTurn → SettleLocalTurnStart
    //   → 下个自己回合 SimulateOpenCommand(slot) → HasCommand → SimulateCommand(kind) → SimulateResolve(敌方督军槽4)；BEFORE_ATTACK 时仍面朝下才有效。
    static IEnumerator RunAtomAmbushUnit(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId);
        L(fx + " planReadOnly: " + AtomPlanSnap(c));
        string cBeforePlay = AtomCounters();
        int evPlay = ctx.Events.Count;
        L(fx + " boardBeforePlay:" + AtomBoardSnap(ctx));
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ctx.Players[me].Energy + " countersBeforePlay[" + cBeforePlay + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var u = FindOnBoard(ctx, me, cardId);
        int slot = SlotOf(ctx, me, u);
        string cAfterPlay = AtomCounters();
        // 期望：打出只「面朝下上场」——伏击 670 不在 PlayCard 发；计数必须与打出前逐项相同。
        L(fx + "_AFTER_PLAY code=" + code + " landedSlot=" + slot + " onBoard=" + (u != null) + " faceDown=" + (u != null && u.FaceDown) + " hasAmbush=" + (u != null && u.Has("ambush"))
            + " self[" + AtomSnap(u) + "] countersBeforePlay[" + cBeforePlay + "] countersAfterPlay[" + cAfterPlay + "]");
        L(fx + " atomEventsAfterPlay:" + AtomEngineEvents(ctx, evPlay) + " (expect none: PlayCard does not fire ambush)");
        if (u == null || slot < 0) { E(fx + ": " + cardId + " 没上场 ⇒ 如实失败"); L(fx + " eventsAfterPlay:" + EventsSince(ctx, evPlay)); yield break; }
        if (ctx.IsOver) { E(fx + ": battle over right after play"); yield break; }
        if (ctx.Active != me) { E(fx + ": after play active=" + ctx.Active + " != my=" + me + " ⇒ 无法按真人节奏结束本回合"); yield break; }
        if (!u.FaceDown || !u.Has("ambush"))
        {
            E(fx + ": 打出后不是面朝下伏击态（faceDown=" + u.FaceDown + " hasAmbush=" + u.Has("ambush") + "）⇒ 与 PlaysFaceDown(card) 预判不符，停止");
            yield break;
        }
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn()（新上场已耗尽，且伏击只在卡主自己回合翻开才触发 ⇒ 必须过一回合再用它真攻击）");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " board:" + AtomBoardSnap(ctx));
        if (!ctx.IsOver && ctx.Active != me)
        {
            L(fx + " aiTurn: drv.SimulateAiTurn()（对手回合：若 AI 攻击了面朝下的我单位，按原版只在卡主回合触发 ⇒ 对手回合只翻开、不触发伏击）");
            drv.SimulateAiTurn();
        }
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        u = ctx.Players[me].Board[slot];
        if (u == null || u.Card == null || u.Card.Id != cardId) u = FindOnBoard(ctx, me, cardId);
        slot = SlotOf(ctx, me, u);
        string cAtNext = AtomCounters();
        L(fx + " nextOwnTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " overWinner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " slot=" + slot + " self[" + AtomSnap(u) + "] counters[" + cAtNext + "]");
        L(fx + " boardAtNextOwnTurn:" + AtomBoardSnap(ctx));
        if (ctx.IsOver) { E(fx + ": 过一回合后对局已结束 ⇒ 不做攻击（如实记录）"); yield break; }
        if (u == null || slot < 0 || !u.IsAlive)
        {
            E(fx + ": 过对手回合后 " + cardId + " 不在场或已死 ⇒ 无法由其攻击触发伏击（如实记录，非伪造）；countersBeforePlay[" + cBeforePlay + "] countersNow[" + cAtNext + "]");
            L(fx + " eventsSincePlay:" + EventsSince(ctx, evPlay));
            yield break;
        }
        if (!u.FaceDown || !u.Has("ambush"))
        {
            E(fx + "_NOT_HIT_REVEALED: 对手 AI 回合里它已被翻开（faceDown=" + u.FaceDown + " hasAmbush=" + u.Has("ambush") + "）⇒ 原版只在卡主回合触发，这次伏击不结算；countersBeforePlay[" + cBeforePlay + "] countersNow[" + cAtNext + "]（应无新增原子计数）⇒ 环境未命中，不是夹具失败");
            L(fx + " eventsSincePlay:" + EventsSince(ctx, evPlay));
            yield break;
        }
        // 真 UI 攻击入口（与 BattleAutoDrive.NextUiAction 第②支同一条链）：点自己单位 → 选打法 → 点敌方目标 → 结算。
        // 打法取「该单位主攻击型」：GSC28(7/0)/GSC9(4/1) 近战；GSC11(1/5) 远程；选择器没给该档时改用另一档（并如实打印）。
        bool opened = drv.SimulateOpenCommand(slot);
        bool hasMelee = drv.HasCommand(AttackKind.Melee);
        bool hasRanged = drv.HasCommand(AttackKind.Ranged);
        bool preferRanged = u.RangedAttack > u.Attack;
        AttackKind kind;
        if (preferRanged) kind = hasRanged ? AttackKind.Ranged : AttackKind.Melee;
        else kind = hasMelee ? AttackKind.Melee : AttackKind.Ranged;
        bool kindOk = (kind == AttackKind.Ranged && hasRanged) || (kind == AttackKind.Melee && hasMelee);
        int targetSlot = BoardSpec.WarlordSlot;
        L(fx + " attackSelector: opened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " preferRanged=" + preferRanged + " pick=" + kind + " kindOk=" + kindOk
            + " targetSlot=" + targetSlot + " targetBefore[" + AtomSnap(ctx.Players[foe].Board[targetSlot]) + "] selfBefore[" + AtomSnap(u) + "]");
        if (!opened || !kindOk) { E(fx + ": 攻击选择器不可用（opened=" + opened + " kindOk=" + kindOk + "）⇒ 不攻击，如实记录"); if (opened) drv.SimulateDeselect(); yield break; }
        bool[] occBefore = new bool[BoardSpec.Size]; bool[] stunBefore = new bool[BoardSpec.Size];
        for (int s2 = 0; s2 < BoardSpec.Size; s2++) { var e2 = ctx.Players[foe].Board[s2]; occBefore[s2] = e2 != null; stunBefore[s2] = e2 != null && e2.Has("stun"); }
        int evAtk = ctx.Events.Count;
        string c1 = AtomCounters();
        L(fx + " attack: slot=" + slot + " kind=" + kind + " targetSlot=" + targetSlot + " energy=" + ctx.Players[me].Energy + " countersBefore[" + c1 + "] enemiesBefore[" + AtomEnemyList(ctx, foe) + "]");
        drv.SimulateCommand(kind);
        int rcode = drv.SimulateResolve(targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var uAfter = ctx.Players[me].Board[slot];
        if (uAfter == null || uAfter.Card == null || uAfter.Card.Id != cardId) uAfter = FindOnBoard(ctx, me, cardId);
        int newlyStunned = 0, totalStunned = 0;
        for (int s2 = 0; s2 < BoardSpec.Size; s2++)
        {
            var e2 = ctx.Players[foe].Board[s2];
            if (e2 == null) continue;
            if (e2.Has("stun")) { totalStunned++; if (!(occBefore[s2] && stunBefore[s2])) newlyStunned++; }
        }
        string c2 = AtomCounters();
        L(fx + "_RESULT card=" + cardId + " simCode=" + rcode + " attackedFromSlot=" + slot + " kind=" + kind + " targetSlot=" + targetSlot
            + " selfBeforeAttack[" + AtomSnap(u) + "] selfAfter[" + AtomSnap(uAfter) + "]"
            + " enemyStunnedNew=" + newlyStunned + " enemyStunnedTotal=" + totalStunned
            + " countersBeforeAttack[" + c1 + "] countersAfter[" + c2 + "] countersBeforePlay[" + cBeforePlay + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evAtk));
        L(fx + " events:" + EventsSince(ctx, evAtk));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495续 · 原子引擎 v4：战术正文 [AddStats buffOthers → AddStats buffOthers]（TL44 / GOF98 / AM74）
    //  · lane = tactic_body_buffothers（StructuredAtomOwnsBuffOthersTacticForTest）；旧 v2 口径 StructuredAtomOwnsTacticBodyForTest 对它们应为 False。
    //  · 真入口：drv.SimulatePlay(idx, targetSlot) → LocalAct → RuleCore.PlayCard（战术分流）→ PlayTactic(ctx,_me,idx,ChosenTargetSlot(null,slot))
    //    → PlayTacticCore：旧正文 PickSide(ops)=="own" ⇒ chosen = ctx.Players[_me].Board[targetSlot]（友方目标：slot = 我方目标单位所在格号）。
    //    → RunTacticBodyOpsWithDamageHealOwner → TryExecuteStructuredAtomTactic → TryExecuteStructuredAtomBuffOthersTactic。
    //  · 只读计数沿用 B492ATOM kit：executions/steps/buffed（=成功施加的目标次数）/applied/stunned/declined/drift；未直接调任何 TryExecute*ForTest。
    //  · 日志格式（AtomEngine :994-1016）：逐步 `原子引擎[AddStats]·CARD·stepN：组合步骤 N/2 ca30 buffOthers（<shape> · 永久 addStats 固定值 fold=1）melee+.. ranged+.. armour+.. health+..
    //    ⇒ 生效 h/M 个目标：#0 名字(slot=..) Attack a→b RangedAttack a→b Armour a→b Health h/m→h2/m2 ✓ …；计数[executions=..,applied=..,stunned=..,buffed=..,steps=..,declined=..]`
    //    汇总 `原子引擎[AddStats+AddStats]·CARD·tactic：按 truth logic 行序组合结算完成 2 步（buffHits=N）；计数[同左]`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomBuffOthersPlan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0]);
        return "ownsBuffOthers=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") + " snapshot=[" + plan + "]";
    }

    /// <summary>AM74 ta110 只读预览：AdjacentUnits(chosen) 原序里哪些是「友方、非残骸、仍在场、非督军、部队」——与 truth ta110 过滤同口径（friendlyUnits=1/includeMinions=1/excludeRemnants）。</summary>
    static List<UnitState> AtomAm74QualifiedNeighbors(BattleContext ctx, int me, UnitState chosen)
    {
        var res = new List<UnitState>();
        if (ctx == null || chosen == null) return res;
        var raw = MobEvent300Rules.AdjacentUnits(ctx, chosen);
        for (int i = 0; i < raw.Count; i++)
        {
            var a = raw[i];
            if (a == null || a.Card == null) continue;
            if (ReferenceEquals(a, chosen)) continue;
            if (ReferenceEquals(a, ctx.Players[me].Warlord)) continue;   // includeMinions 剔督军
            if (a.IsRemnant || !a.IsAlive) continue;                    // excludeRemnants / 只算在场
            if (!a.Card.IsUnit) continue;
            res.Add(a);
        }
        return res;
    }

    static string AtomUnitList(BattleContext ctx, List<UnitState> list)
    {
        if (list == null || list.Count == 0) return "(none)";
        var sb = new StringBuilder();
        int n = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            if (a == null) continue;
            sb.Append(" #").Append(n++).Append(" slot=").Append(MobEvent300Rules.SlotOf(ctx, a)).Append('[').Append(AtomSnap(a)).Append(']');
        }
        return n == 0 ? "(none)" : sb.ToString();
    }

    // ── TL44 / GOF98：先真打出 1 张 SW5 Hunting Wolf（真卡，1 费 2/0/0/2，keywordId=35 Beast）作友方目标 ──────────
    // 期望（真实基数以日志 targetBefore 为准；SW5 卡面 2 攻 / 0 远 / 0 甲 / 2 血，已有 Player 日志 GOF79_POS 一致）：
    //  TL44：playCode=0、energy −3；目标 Attack 2→2、RangedAttack 0→0、Armour 0→2、Health 2/2→3/3（Max 2→3）；我方督军/敌方督军不变；
    //        计数增量 executions+1 steps+2 buffed+2 applied+0 stunned+0 declined+0 drift+0；atomEvents：
    //        step0 shape=ta30_chosen 增量 armour+2 health+0：`#0 Hunting Wolf(slot=3) … Armour 0→2 Health 2/2→2/2 ✓`、`生效 1/1`；
    //        step1 shape=ta30_chosen 增量 armour+0 health+1：`#0 Hunting Wolf(slot=3) … Armour 2→2 Health 2/2→3/3 ✓`、`生效 1/1`；
    //        汇总 `原子引擎[AddStats+AddStats]·TL44·tactic：…（buffHits=2）`。
    //  GOF98：playCode=0、energy −1；目标 Attack 2→4、RangedAttack 0→0、Armour 0→0、Health 2/2→4/4；其余单位/双方督军不变；
    //        计数增量 executions+1 steps+2 buffed+2 applied+0 stunned+0 declined+0 drift+0；atomEvents：
    //        step0 shape=ta30_chosen 增量 health+2：`#0 Hunting Wolf(slot=3) Attack 2→2 … Health 2/2→4/4 ✓`、`生效 1/1`；
    //        step1 shape=ta90_friendly_beast 增量 melee+2：`#0 Hunting Wolf(slot=3) Attack 2→4 … Health 4/4→4/4 ✓`、`生效 1/1`（chosen 是 keyword35 Beast 才生效）；
    //        汇总 `原子引擎[AddStats+AddStats]·GOF98·tactic：…（buffHits=2）`。
    static IEnumerator RunAtomFriendlyBuffTactic(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomBuffOthersPlan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队前置）"); yield break; }
        string whyBeast = null; bool? isBeastDef = wolfDef.IsKeyword(35, out whyBeast);
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId + " IsKeyword(35)=" + (isBeastDef.HasValue ? isBeastDef.Value.ToString() : "unknown") + " why=" + (whyBeast ?? ""));
        // ① 先真打出 SW5（与 GOF79_POS 同一条：AddToHand 真 CardDef → drv.SimulatePlay(idx,0)）
        string cPre = AtomCounters();
        int evW = ctx.Events.Count;
        int ew0 = ctx.Players[me].Energy;
        var instW = AddToHand(ctx, me, wolfDef);
        int idxW = HandIndexOf(ctx, me, instW);
        L(fx + " baseUnitPlay: card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ew0 + " countersBefore[" + cPre + "]");
        L(fx + " boardBeforeBaseUnit:" + AtomBoardSnap(ctx));
        int codeW = drv.SimulatePlay(idxW, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var wolf = FindOnBoard(ctx, me, "SW5");
        int wolfSlot = SlotOf(ctx, me, wolf);
        bool wolfIsBeast = false; string why2 = null;
        if (wolf != null && wolf.Card != null) { bool? k = wolf.Card.IsKeyword(35, out why2); wolfIsBeast = k.HasValue && k.Value; }
        string cAfterW = AtomCounters();
        L(fx + "_BASE_UNIT_AFTER_PLAY code=" + codeW + " landedSlot=" + wolfSlot + " onBoard=" + (wolf != null) + " alive=" + (wolf != null && wolf.IsAlive)
            + " cardKeywordId=" + (wolf != null && wolf.Card != null ? wolf.Card.KeywordId : -999) + " IsKeyword(35)=" + wolfIsBeast
            + " self[" + AtomSnap(wolf) + "] energyBefore=" + ew0 + " energyAfter=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterW + "]");
        L(fx + " boardAfterBaseUnit:" + AtomBoardSnap(ctx));
        L(fx + " atomEventsAfterBaseUnit:" + AtomEngineEvents(ctx, evW) + " (expect none: SW5 is not an atom card)");
        if (wolf == null || wolfSlot < 0 || !wolf.IsAlive) { E(fx + ": SW5 没落在我方场上 ⇒ 前置失败，如实记录"); L(fx + " eventsAfterBaseUnit:" + EventsSince(ctx, evW)); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 打出 SW5 后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // ② 真战术：AddToHand 真 CardDef → drv.SimulatePlay(idx, wolfSlot)（slot = 我方目标单位实际槽位）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string wolfBefore = AtomSnap(wolf);
        string myBl = AtomSnap(ctx.Players[me].Warlord);
        string foeBl = AtomSnap(ctx.Players[foe].Warlord);
        L(fx + " targetProbe: targetSlot=" + wolfSlot + " target[" + wolfBefore + "] isBeast35=" + wolfIsBeast + " myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + wolfSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, wolfSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var wolfAfter = ctx.Players[me].Board[wolfSlot];
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " targetSlot=" + wolfSlot
            + " targetBefore[" + wolfBefore + "] targetAfter[" + AtomSnap(wolfAfter) + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnap(ctx.Players[foe].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── AM74：先真打出 4 张 SW5 Hunting Wolf（各 1 费；抬能量 20 够付）→ 现场按 MobEvent300Rules.AdjacentUnits 择优 ──────────────
    // 真实落位由 BoardSlots.Insert 决定（不硬编码）：每次 SimulatePlay(idx,0) 后打印整盘；4 张打完后对我方每个在场的 SW5 调
    //   MobEvent300Rules.AdjacentUnits(ctx,u)（与产品 ta110 同一个相邻表，原序：随从先外侧后内侧），只读挑出「相邻友方非残骸部队」最多的一个作 chosen。
    // 期望形态（若落位为左翼 slot0..3 四张全在）：chosen 取迭代到的第一个最大相邻者 = slot1（相邻原序 slot0 外侧、slot2 内侧；slot3 不相邻）；
    //   生效后：chosen RangedAttack 0→2；相邻的 slot0、slot2 各 0→2；不相邻友军 slot3 仍 0；所有 SW5 Attack 2→2、Armour 0→0、Health 2/2→2/2；
    //   双方督军不变；playCode=0、energy −3；计数增量 executions+1 steps+2 buffed=3 applied+0 stunned+0 declined+0 drift+0。
    // 通用判据（不依赖具体落位）：chosen 与 AtomAm74QualifiedNeighbors 列出的每个相邻友军 RangedAttack 各 +2（chosen 只 +2）；其余友军/双方督军不变；
    //   buffed 增量 = 1 + qualifiedAdjacentCount；steps=2；日志 step0 `ta30_chosen … ranged+2` 生效 1/1 chosen；step1 `ta110_adjacent_friendly_minions … ranged+2`
    //   生效 k/k（k=qualifiedAdjacentCount，顺序按 AdjacentUnits 原序）；汇总 `buffHits=N`（N=1+k）。
    static IEnumerator RunAtomAm74(BattleDriver drv)
    {
        string fx = "ATOM_AM74";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("AM74");
        if (c == null) { E(fx + ": CardDatabase 找不到 AM74"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomBuffOthersPlan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队前置）"); yield break; }
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId);
        string cPre = AtomCounters();
        int evBase = ctx.Events.Count;
        L(fx + " boardBeforeBasePlays:" + AtomBoardSnap(ctx));
        const int BaseCopies = 4;
        int okPlays = 0;
        for (int k = 1; k <= BaseCopies; k++)
        {
            if (ctx.IsOver || ctx.Active != me) { E(fx + ": basePlay#" + k + " 之前 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 停止铺设"); break; }
            var instW = AddToHand(ctx, me, wolfDef);
            int idxW = HandIndexOf(ctx, me, instW);
            int eBefore = ctx.Players[me].Energy;
            int evk = ctx.Events.Count;
            L(fx + " basePlay#" + k + ": card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + eBefore + " counters[" + AtomCounters() + "]");
            int codeW = drv.SimulatePlay(idxW, 0);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(1.0f);
            RuleCore.PumpActionQueues(ctx);
            if (codeW == RuleCodes.OK) okPlays++;
            L(fx + " basePlay#" + k + " done: code=" + codeW + " energyAfter=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "] atomEvents:" + AtomEngineEvents(ctx, evk));
            L(fx + " boardAfterBasePlay#" + k + ":" + AtomBoardSnap(ctx));
        }
        string cAfterBase = AtomCounters();
        int wolvesOnBoard = 0;
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[me].Board[s]; if (u != null && u.Card != null && u.Card.Id == "SW5" && u.IsAlive) wolvesOnBoard++; }
        L(fx + "_BASE_UNITS_READY okPlays=" + okPlays + " wolvesOnBoard=" + wolvesOnBoard + " energy=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterBase + "] atomEventsSinceBase:" + AtomEngineEvents(ctx, evBase));
        if (wolvesOnBoard < 2) { E(fx + ": 我方场上 SW5 不足 2 个（" + wolvesOnBoard + "）⇒ 不可能有相邻友方部队，如实失败"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 铺完后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // 只读相邻诊断 + 择优：chosen = 拥有最多「相邻友方非残骸部队」的在场 SW5（平手保留槽号小者）
        UnitState chosen = null; int chosenSlot = -1; List<UnitState> chosenAdj = null;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null || u.Card.Id != "SW5" || !u.IsAlive || s == BoardSpec.WarlordSlot) continue;
            var raw = MobEvent300Rules.AdjacentUnits(ctx, u);
            var q = AtomAm74QualifiedNeighbors(ctx, me, u);
            L(fx + " adjacencyProbe: candidateSlot=" + s + " self[" + AtomSnap(u) + "] raw[" + AtomUnitList(ctx, raw) + "] qualified[" + AtomUnitList(ctx, q) + "] qualifiedCount=" + q.Count);
            if (q.Count > 0 && (chosen == null || q.Count > chosenAdj.Count)) { chosen = u; chosenSlot = s; chosenAdj = q; }
        }
        if (chosen == null || chosenAdj == null || chosenSlot < 0) { E(fx + ": " + wolvesOnBoard + " 张 SW5 落位后没有任何一张带相邻友方部队 ⇒ 无法验证 ta110 正向路径，如实失败；board:" + AtomBoardSnap(ctx)); yield break; }
        // 真战术：AddToHand → drv.SimulatePlay(idx, chosenSlot)（slot = chosen 的实际槽位；友方目标走 PickSide=own → Board[targetSlot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string chosenBefore = AtomSnap(chosen);
        string adjBefore = AtomUnitList(ctx, chosenAdj);
        string myBl = AtomSnap(ctx.Players[me].Warlord);
        string foeBl = AtomSnap(ctx.Players[foe].Warlord);
        int adjCount = chosenAdj.Count;
        L(fx + " targetProbe: chosenSlot=" + chosenSlot + " chosen[" + chosenBefore + "] qualifiedAdjacentCount=" + adjCount + " qualifiedAdjacent[" + adjBefore + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + chosenSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, chosenSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var chosenAfter = ctx.Players[me].Board[chosenSlot];
        L(fx + "_RESULT card=AM74 playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " chosenSlot=" + chosenSlot
            + " chosenBefore[" + chosenBefore + "] chosenAfter[" + AtomSnap(chosenAfter) + "]"
            + " qualifiedAdjacentAfter[" + AtomUnitList(ctx, chosenAdj) + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnap(ctx.Players[foe].Warlord) + "]"
            + " qualifiedAdjacentCount=" + adjCount + " expectedBuffed=" + (1 + adjCount)
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495第三段 · 原子引擎 v5（StructuredAbility_AtomEngine :63-68 / :1218-1327 执行体；仅测试夹具）
    //   ① EC7：lane keyword_unit_addstats_friendly（trigger715 ecstasy → ca30 buffOthers 永久 ranged+2，ta10_friendly_minions_self
    //      = 己方在场非残骸部队含自己，各 +2 恰一次；不含督军/敌方）。只读门 StructuredAtomOwnsFriendlyAddStatsKeywordForTest；
    //      触发 = 既有自检伤害口 RuleCore.HurtWithSourceForTest（真 Hurt→ApplyDamage→CheckEcstasyCrossing→FireTriggerOnBoard(ecstasy)
    //      → 关键词队列体 → 原子执行体）；不是直接调原子入口、不写日志。
    //   ② BL73：lane tactic_body_damage_stun_ta90（targeted 战术 trigger0 [ca10 FixedDamage 2 点 ta30 点定 → ca130 Stun ta90_enemy_minions
    //      仅敌方非残骸存活部队]）。只读门 StructuredAtomOwnsDamageStunTa90TacticForTest；真手牌 SimulatePlay(idx, enemySlot)。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomSnapPlus(UnitState u)
    {
        if (u == null) return "unit=null";
        return AtomSnap(u) + " remnant=" + (u.IsRemnant ? 1 : 0);
    }

    /// <summary>v5 只读计划快照（不执行、不计数）：两个 v5 lane 的认领门 + StructuredAtomSnapshotForTest 统一字段。</summary>
    static string AtomV5Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0]);
        return "ownsFriendlyAddStatsKeyword(EC7)=" + RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)
             + " ownsDamageStunTa90Tactic(BL73)=" + RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)
             + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c)
             + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush")
             + " snapshot=[" + plan + "]";
    }

    // ── BL73 Malicious Volleys（2 费，targeted；truth [FixedDamage 固定 2 点 Normal ta30 点定 → Stun ta90 仅敌方非残骸存活部队]）──────────
    // 真手牌自然出牌：drv.SimulatePlay(idx, enemySlot)。旧正文 PickSide=enemy ⇒ chosen=ctx.Players[foe].Board[enemySlot]（敌方单位实际槽位）。
    // 目标取证：人类先手第 1 回合敌方场上通常只有督军 ⇒ 先过对手 AI 回合（最多 3 轮），每轮扫描 ctx.Players[foe].Board 的存活非残骸部队：
    //   优先选 Health≥3（2 点打不死 ⇒ 正向验证「伤害后存活且被眩晕」）、未带 stun、无 unstunnable 免疫者中 Health 最大者（平手槽号小者）；
    //   若有部队但都不足 3 血，则等满 3 轮后取当前 Health 最大者如实跑（可能走致死不晕分支）；若始终没有任何部队 ⇒ 改打敌方督军槽 4。
    // 期望正向（选到敌方部队且 Health≥3）：playCode=0、能量 −2；该部队 hp H→H−2 且仍存活、`stun 0→1 isStunned 0→1`、remnant=0；
    //   双方督军 hp 不变；计数增量 executions+1 steps+2 applied+1 stunned+1 buffed+0 declined+0 drift+0；atomEvents 依次：
    //   `原子引擎[FixedDamage]·BL73·step0：…chosenAbility 10…固定值 2…对 1/1 张结算…`（波3 行）+ `…step0：组合步骤 0/2 doDamage 固定 2 点（ta30 点定目标）⇒ 命中 1；计数[…]`
    //   → `原子引擎[Stun]·BL73·step1：…chosenAbility 130（stun）⇒ <目标名> 获得 trait stun(100)…` + `…step1：组合步骤 1/2 ca130 Stun（ta90_enemy_minions · …）⇒ 1/1 个目标结算（chosen=<目标名>）；计数[…]`
    //   → `原子引擎[FixedDamage+Stun]·BL73·tactic：按 truth logic 行序组合结算完成 2 步（damageHits=1 stunned=1）；计数[…]`。
    // 期望 WARLORD_BRANCH（敌方督军槽 4）：playCode=0、能量 −2；督军 hp H→H−2 存活、stun 0→0；计数增量 executions+1 steps+2 applied+1 stunned+0 buffed+0 declined+0 drift+0；
    //   step0 命中 1；step1 `⇒ 0/0 个目标结算（chosen=<督军名>）`（无「获得 trait stun(100)」）；汇总 `damageHits=1 stunned=0`。标 `ATOM_BL73_WARLORD_BRANCH`。
    // 若选到的部队不足 3 血被打死：hp→0、alive=0、stun=0，applied+1 stunned+0，step1 `0/1 个目标结算（chosen=<名>,已死）`，汇总 damageHits=1 stunned=0（path=TROOP_LETHAL_NO_STUN，如实记录）。
    static IEnumerator RunAtomBl73(BattleDriver drv)
    {
        string fx = "ATOM_BL73";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard("BL73");
        if (c == null) { E(fx + ": CardDatabase 找不到 BL73"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomV5Plan(c));
        L(fx + " opening: mySeat=" + me + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] board:" + AtomBoardSnap(ctx));
        const int MaxAiRounds = 3;
        int rounds = 0;
        UnitState target = null; int targetSlot = -1; string pickWhy = null;
        while (true)
        {
            if (ctx.IsOver) { E(fx + ": battle over while scanning (turn=" + ctx.Turn + ")"); yield break; }
            var troops = new List<UnitState>();
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[foe].Board[s];
                if (u == null || u.Card == null) continue;
                if (s == BoardSpec.WarlordSlot || ReferenceEquals(u, ctx.Players[foe].Warlord)) continue;
                if (!u.Card.IsUnit || !u.IsAlive || u.IsRemnant) continue;
                troops.Add(u);
            }
            UnitState bestPos = null; int bestPosSlot = -1; UnitState bestAny = null; int bestAnySlot = -1;
            for (int i = 0; i < troops.Count; i++)
            {
                var u = troops[i]; int s = MobEvent300Rules.SlotOf(ctx, u);
                bool immune = RuleCore.StunBlockedByTraits(u); bool alreadyStunned = u.Has("stun");
                L(fx + " scan: roundsWaited=" + rounds + " turn=" + ctx.Turn + " troopSlot=" + s + " self[" + AtomSnapPlus(u) + "] immune=" + immune + " alreadyStunned=" + alreadyStunned);
                if (u.Health >= 3 && !immune && !alreadyStunned && (bestPos == null || u.Health > bestPos.Health)) { bestPos = u; bestPosSlot = s; }
                if (bestAny == null || u.Health > bestAny.Health || (u.Health == bestAny.Health && u.Armor > bestAny.Armor)) { bestAny = u; bestAnySlot = s; }
            }
            L(fx + " enemyTroopScan: roundsWaited=" + rounds + " turn=" + ctx.Turn + " enemyTroops=" + troops.Count + " list[" + AtomUnitList(ctx, troops) + "] bestHpGe3Slot=" + bestPosSlot + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "]");
            if (bestPos != null) { target = bestPos; targetSlot = bestPosSlot; pickWhy = "TROOP_HP_GE3_ALIVE_UNSTUNNED_UNIMMUNE"; break; }
            if (rounds >= MaxAiRounds)
            {
                if (bestAny != null) { target = bestAny; targetSlot = bestAnySlot; pickWhy = "TROOP_NO_HP_GE3_BEST_AVAILABLE"; }
                else { target = ctx.Players[foe].Warlord; targetSlot = BoardSpec.WarlordSlot; pickWhy = "WARLORD_FALLBACK_NO_ENEMY_TROOP"; }
                break;
            }
            if (ctx.Active != me) { E(fx + ": 等待下一自己回合前 active=" + ctx.Active + " != my=" + me + " ⇒ 停止"); yield break; }
            L(fx + " waitNextOwnTurn: roundsWaited=" + rounds + " → drv.SimulateEndTurn()（过对手 AI 回合，等敌方部队上场/成长后再真打 BL73）");
            drv.SimulateEndTurn();
            yield return new WaitForSeconds(0.8f);
            L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] board:" + AtomBoardSnap(ctx));
            if (ctx.IsOver) { E(fx + ": battle over right after SimulateEndTurn ⇒ 如实记录"); yield break; }
            if (ctx.Active != me)
            {
                L(fx + " aiTurn: drv.SimulateAiTurn()");
                drv.SimulateAiTurn();
            }
            if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(0.6f);
            RuleCore.PumpActionQueues(ctx);
            rounds++;
            L(fx + " nextOwnTurn: roundsWaited=" + rounds + " turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " board:" + AtomBoardSnap(ctx));
            if (ctx.IsOver) { E(fx + ": battle over during AI round " + rounds + " ⇒ 如实记录"); yield break; }
            if (ctx.Active != me) { E(fx + ": AI 回合结束后 active=" + ctx.Active + " != my=" + me + " ⇒ 停止"); yield break; }
        }
        if (target == null || targetSlot < 0 || targetSlot >= BoardSpec.Size) { E(fx + ": 目标选择异常 target=" + (target != null) + " slot=" + targetSlot); yield break; }
        RaiseEnergy(ctx, me);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string tgtBefore = AtomSnapPlus(target);
        string myBl = AtomSnapPlus(ctx.Players[me].Warlord);
        string foeBl = AtomSnapPlus(ctx.Players[foe].Warlord);
        L(fx + " targetPick: path=" + pickWhy + " aiRoundsWaited=" + rounds + " turn=" + ctx.Turn + " targetSlot=" + targetSlot + " target[" + tgtBefore + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: card=BL73 handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + targetSlot + " countersBefore[" + c0 + "] boardBefore:" + AtomBoardSnap(ctx));
        int code = drv.SimulatePlay(idx, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string tgtAfter = AtomSnapPlus(target);
        bool stillAtSlot = ReferenceEquals(ctx.Players[foe].Board[targetSlot], target);
        string path;
        if (pickWhy.StartsWith("WARLORD", StringComparison.Ordinal)) path = "WARLORD_FALLBACK";
        else if (!target.IsAlive) path = "TROOP_LETHAL_NO_STUN";
        else if (target.IsStunned || target.Has("stun")) path = "TROOP_ALIVE_STUNNED";
        else path = "TROOP_ALIVE_NOT_STUNNED";
        L(fx + "_RESULT card=BL73 playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " aiRoundsWaited=" + rounds + " targetPick=" + pickWhy + " path=" + path + " targetSlot=" + targetSlot
            + " targetBefore[" + tgtBefore + "] targetAfter[" + tgtAfter + "] targetStillAtSlot=" + stillAtSlot
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnapPlus(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        if (pickWhy.StartsWith("WARLORD", StringComparison.Ordinal))
            L(fx + "_WARLORD_BRANCH: 等待 " + rounds + " 个对手回合后敌方场上仍无任何存活非残骸部队 ⇒ 按预案改打敌方督军槽 " + targetSlot + "；期望 hp−2 不晕、applied+1 stunned+0、step1 `0/0 个目标结算`；这是督军排除分支，不是正向 ta90 部队分支");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── EC7 Tormentor Obsessionist（4 费，3/4/0/5，Infantry，ecstasy=3；truth trigger715 → ca30 buffOthers 永久 ranged+2，ta10 友方非残骸部队含自己）──
    // 打法：EnsureMyTurn → RaiseEnergy(20) → 先真打出 2 张 SW5 Hunting Wolf（各1费；多目标见证，SW5 远程 0；已有实测落位 slot3→slot2）→
    //       真手牌 EC7 `SimulatePlay(idx,0)`（4费；第三张落位按实际日志，预期 slot1；上场不触发狂喜，AFTER_PLAY 原子计数应零增量）→
    //       对本单位 EC7 调既有自检伤害口 `RuleCore.HurtWithSourceForTest(ctx, ec7, dmg, "WF_TEST_FIXTURE_ATOM_EC7")`
    //       （正常 hp=5、阈值 X=3 ⇒ dmg=2，5→3：跨线且存活；仅当真实 hp−2 仍 >X 时改用 hp−X 使恰好降到阈值，仍存活；若 hp≤X 则伤害无法造成越线，如实记录）。
    // 期望（正常 5/5）：AFTER_PLAY self[... atk=3 rng=4 armour=0 hp=5/5 ...]；HURT 后 EC7 hp 5→3（Max 仍5）存活、Attack 3→3、Armour0→0；
    //   狂喜越线日志 `**狂喜 3**越过阈值（5 → 3，阈值 3）` → 触发 ECSTASY → 原子日志仅一条：
    //   `原子引擎[AddStats]·EC7·ecstasy：trigger 715 → ca30 buffOthers 永久 addStats（ta10_friendly_minions_self · fold=1）melee+0 ranged+2 armour+0 health+0 ⇒ 生效 3/3 个目标：`
    //   `#0 Hunting Wolf(slot=3) Attack 2→2 RangedAttack 0→2 Armour 0→0 Health 2/2→2/2 ✓；#1 Hunting Wolf(slot=2) … RangedAttack 0→2 … ✓；#2 Tormentor Obsessionist(slot=1,自己) Attack 3→3 RangedAttack 4→6 Armour 0→0 Health 3/5→3/5 ✓；计数[executions=1,applied=0,stunned=0,buffed=3,steps=1,declined=0]`
    //   （目标顺序 = 波3 PlayOrder：先生效的 SW5 在前、最后上场的 EC7 自己在后；逐目标 +2 恰一次；具体 slot 以实际落位日志为准）。
    //   结算后：EC7 RangedAttack 4→6（只 +2 一次）、两张 SW5 RangedAttack 0→2 各 +2；所有 Attack/Armour/Health/Max 除 EC7 被伤害的 hp 5→3 外不变；
    //   我方督军 ASH1、敌方督军、敌方单位均不变；原子计数（伤害前→伤害后） executions+1 steps+1 buffed=3 applied+0 stunned+0 declined+0 drift+0；无旧正文二次加值。
    static IEnumerator RunAtomEc7(BattleDriver drv)
    {
        string fx = "ATOM_EC7";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("EC7");
        if (c == null) { E(fx + ": CardDatabase 找不到 EC7"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomV5Plan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队见证前置）"); yield break; }
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId);
        // ① 先真打出 2 张 SW5（真卡、各 1 费）作多目标见证；落位由引擎 BoardSlots.Insert 决定，只读打印
        string cPre = AtomCounters();
        int evBase = ctx.Events.Count;
        L(fx + " boardBeforeBasePlays:" + AtomBoardSnap(ctx));
        const int BaseCopies = 2;
        int okPlays = 0;
        for (int k = 1; k <= BaseCopies; k++)
        {
            if (ctx.IsOver || ctx.Active != me) { E(fx + ": basePlay#" + k + " 之前 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 停止铺设"); break; }
            var instW = AddToHand(ctx, me, wolfDef);
            int idxW = HandIndexOf(ctx, me, instW);
            int eBefore = ctx.Players[me].Energy;
            int evk = ctx.Events.Count;
            L(fx + " basePlay#" + k + ": card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + eBefore + " counters[" + AtomCounters() + "]");
            int codeW = drv.SimulatePlay(idxW, 0);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(1.0f);
            RuleCore.PumpActionQueues(ctx);
            if (codeW == RuleCodes.OK) okPlays++;
            L(fx + " basePlay#" + k + " done: code=" + codeW + " energyAfter=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "] atomEvents:" + AtomEngineEvents(ctx, evk));
            L(fx + " boardAfterBasePlay#" + k + ":" + AtomBoardSnap(ctx));
        }
        string cAfterBase = AtomCounters();
        L(fx + "_BASE_UNITS_READY okPlays=" + okPlays + " energy=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterBase + "] atomEventsSinceBase:" + AtomEngineEvents(ctx, evBase));
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 铺完 SW5 后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // ② 真手牌 EC7 上场
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        string cPrePlay = AtomCounters();
        int e1 = ctx.Players[me].Energy;
        L(fx + " play: card=EC7 handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e1 + " slot=0 countersBefore[" + cPrePlay + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var ec7 = FindOnBoard(ctx, me, "EC7");
        int ec7Slot = SlotOf(ctx, me, ec7);
        string cAfterPlay = AtomCounters();
        L(fx + "_AFTER_PLAY code=" + code + " landedSlot=" + ec7Slot + " onBoard=" + (ec7 != null) + " energyBefore=" + e1 + " energyAfter=" + ctx.Players[me].Energy + " self[" + AtomSnapPlus(ec7) + "] countersBefore[" + cPrePlay + "] countersAfter[" + cAfterPlay + "] (expect no atom event on play)");
        L(fx + " atomEventsAfterPlay:" + AtomEngineEvents(ctx, evPlay));
        L(fx + " boardAfterPlay:" + AtomBoardSnap(ctx));
        if (ec7 == null || ec7Slot < 0 || !ec7.IsAlive) { E(fx + ": EC7 没落到我方场上或已死（code=" + code + "）⇒ 如实失败"); L(fx + " eventsAfterPlay:" + EventsSince(ctx, evPlay)); yield break; }
        // ③ 触发狂喜：对 EC7 本单位走既有自检伤害口（真 Hurt → CheckEcstasyCrossing → FireTriggerOnBoard(ecstasy) → 原子执行体）
        int ex = ec7.Card != null ? ec7.Card.EcstasyX : -1;
        int hpBefore = ec7.Health;
        int dmg = 2;
        if (ex > 0 && hpBefore > ex && hpBefore - 2 > ex) dmg = hpBefore - ex;   // 仅真实血量被加成到 >5 时：把「2 点」换成刚好降到阈值 X 的最小伤害（仍存活）
        var friends = new List<UnitState>();
        int expectedTargets = 0;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null) continue;
            if (s == BoardSpec.WarlordSlot || ReferenceEquals(u, ctx.Players[me].Warlord)) continue;
            friends.Add(u);
            if (u.IsAlive && !u.IsRemnant && u.Card.IsUnit) expectedTargets++;
        }
        int evHurt = ctx.Events.Count;
        string cHurtBefore = AtomCounters();
        string myBl = AtomSnapPlus(ctx.Players[me].Warlord);
        string foeBl = AtomSnapPlus(ctx.Players[foe].Warlord);
        L(fx + " beforeTrigger: ec7Slot=" + ec7Slot + " ecstasyX=" + ex + " hpBefore=" + hpBefore + "/" + ec7.MaxHealth + " plannedDamage=" + dmg + " expectedTargets=" + expectedTargets + " self[" + AtomSnapPlus(ec7) + "] counters[" + cHurtBefore + "]");
        L(fx + " friendlyBefore[" + AtomUnitList(ctx, friends) + "] myWarlordBefore[" + myBl + "] foeWarlordBefore[" + foeBl + "] enemiesBefore[" + AtomEnemyList(ctx, foe) + "]");
        int dealt = RuleCore.HurtWithSourceForTest(ctx, ec7, dmg, "WF_TEST_FIXTURE_ATOM_EC7");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        L(fx + "_RESULT card=EC7 playCode=" + code + " hurtRequested=" + dmg + " hurtReturnedDealt=" + dealt + " ecstasyX=" + ex + " ec7Slot=" + ec7Slot + " ec7HpBefore=" + hpBefore + "/" + ec7.MaxHealth
            + " expectedTargets=" + expectedTargets + " ec7Alive=" + (ec7.IsAlive ? 1 : 0) + " ec7Stun=" + (ec7.Has("stun") ? 1 : 0)
            + " countersBeforeHurt[" + cHurtBefore + "] countersAfter[" + cAfter + "]");
        L(fx + " friendlyAfter[" + AtomUnitList(ctx, friends) + "] myWarlordAfter[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] (before[" + myBl + "]) foeWarlordAfter[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] (before[" + foeBl + "]) enemiesAfter[" + AtomEnemyList(ctx, foe) + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evHurt));
        L(fx + " events:" + EventsSince(ctx, evHurt));
    }
}
