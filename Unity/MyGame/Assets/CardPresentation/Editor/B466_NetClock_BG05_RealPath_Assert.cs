// B466_NetClock_BG05_RealPath_Assert.cs — 会话466 · 把 463 的两件 Editor 单元式断言再往前推一层：
//   SHELL-BATTLE-R01-001（联机真人局后续己方回合 ResetClock）
//   SHELL-RULE-BG05-001（旧 RankedData.LossStreak 只许 Classic 排位单机非平局写）
//
// 入口（主对话实跑；本施工代理只做 Roslyn typecheck，未跑 Unity / Player / 双实例）：
//     Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B466_NetClock_BG05_RealPath_Assert.Run -logFile <日志>
//   日志筛 `[B466NET] `；末行 `=== B466 合计：P 通过 / F 失败 / G 缺口（需主线程真 Player/双实例） ===`。
//   失败数必须为 0；缺口是**如实标出的未覆盖面**，不算通过。
//
// ============================ R01 · 真 socket + 真 BattleDriver.ApplyLoggedAction ============================
//   · 两台**真的** TCP 环回会话（NetSession.NewTcp + StartHost/CheckConnection + Pump），
//     两个**真的** BattleDriver（AddComponent<BattleDriver>，不是 BareHost），用**生产重载**
//     `NetBattle.Attach(BattleDriver, NetSession, NetPendingBattle)` 接上（它调 d.AttachNet）。
//   · 主机座位 0 先手、客机座位 1 后手；开局无换牌（openMulligan:false + RuleCore.BeginTurn）。
//     真 socket 上只走 EndTurn：主机自己的回合走 `NetKind.Applied(preApplied:false)` 到客机；
//     客机自己的回合走 `NetKind.Action` 到主机。两种报文各自经过 `NetBattle.Tick → Dispatch →
//     _d.ApplyLoggedAction(m)`（**463 WP-R01 改的那一处就是它的 EndsTurn 支**）。
//     ⇒ 接收端 `AfterNetEndsTurnApplied → ResetClock` 与 `RefreshAll` 等尾巴都是产品代码真的在跑。
//   · 夹具只模拟【交棒那一端】的本机半段（与 B463 同一口径）：`NetApply.Apply(EndTurn)` 换边 +
//     `NetBattle.OnLocalAction(EndTurn)` 广播/上交。真实 `EndPlayerTurn` 是表现层入口，裸驱动跑不了；
//     `_reducedNextTurn` 一律用产品静态判据 `ShouldReduceNextTurn(...)` 现算再 `SetReducedNextTurnForTest`。
//   · 每个己方回合先 `TickClockForTest` 消耗 15/18/21 s（残值 45/41/38，都 > 催时阈值 35），再种
//     hurry / noActions / 动作计数 / CardsPlayed；交棒后故意保留/种上 `_clockInCountdown=true` 作残留锁存压力。
//     收到对方 EndTurn 落地后断言：ClockLeft 回满 60（或缩时 10）、五个状态位清零、抬头恰好 +1、对局未中止、
//     新表真的按 1× 走。若把 463 的修复改回只 `ShowYourTurnHeadsUp()` ⇒ 时钟停在残值/0、锁存不清、本件红。
//   · 缩时：主机与客机各走一遍「总时长走完→hurry 置位→15 s 倒计时→归零 + 0 动作 ⇒ ShouldReduceNextTurn=true」
//     → 交棒 → 对手的 ResetClock 给对手 60 → 对手正常结束（其 EndPlayerTurn 会重算写回 false）→ 回到超时方时
//     ClockLeft=10 且还能走（1 s→9）；之后正常交棒对照回 60。两条方向（主机超时 / 客机超时）都走真 socket。
//
//   ⚠️ 裸驱动没有 HUD / 棋盘 / 手牌视图（`interaction == null`、`_endPanel == null`）。`ApplyLoggedAction` 在
//     `AfterNetEndsTurnApplied()` 之后还会 `RefreshAll(); UpdateHud(); …`；`RefreshAll → SyncHand → interaction.SetCards`
//     会空引用（463 笔记已记：裸驱动走不完表现层）。`NetBattle.Tick` 的 `DispatchAll` 逐帧 try/catch 把异常记成
//     `[Net] 处理 Action/Applied 时炸了：…` 后继续泵。⇒ 本件断言的是**异常之前已经同步做完的时钟复位**；
//     每一条时钟断言同时核对 ClockLeft/五状态位/抬头计数，若异常发生在 ResetClock 完成之前它们不会全成立。
//     异常若真的出现，会在日志末尾以 INFO 汇总条数（诊断用，不作通过条件；哨兵见 notes）。
//
// ============================ BG05 · 真 BattleDriver 收局方法 ============================
//   · 每个场景一个真 `BattleDriver`，由反射**直接调用产品私有收局方法 `ShowEndPanelAndFreezeInput()`**
//     （生产里由 UpdateHud 在 `Ctx.IsOver` 后调用；裸驱动进不去 UpdateHud 的 HUD 分支）。方法体内的
//     `if (!_rankedSettled) { … BattleLogScore.TrySettleLegacyRanked(Ctx.PlayMode, _net != null, _replaySession,
//     RankedData.IsRanked, oc, out legacyScore) … }` 原样执行；之后 `_endPanel == null` 按产品原行为 LogError 返回。
//   · 输入用真实字段摆好：`Ctx.PlayMode`、`Ctx.Winner`（1=座位0胜 / 2=座位1胜 / 3=平；由 RuleCore.Forfeit /
//     CheckWinner 同一格写入）、`RankedData.ToggleRankedMode`（全局 IsRanked）、`AttachNet(new NetBattle())`（online）、
//     反射 `_replaySession=true`（replay；真值是 PlayReplay 设的同一格）。
//   · 临时档隔离照抄 B463_BG05_Assert（SaveCenter.OverrideRoot + RankedData.OverrideDir + 快照还原），不碰玩家真档。
//   · 矩阵（_me = 0）：
//       Classic 排位开（IsRanked=true）：Victory / Defeat ⇒ 必须放行并真调旧 ApplyMatchResult、落盘可重读；Draw ⇒ 拒绝。
//       Classic 排位关（IsRanked=false）：胜/负/平 ⇒ 全拒绝。
//       小冲突 Skirmish（IsRanked=true）：胜/负/平 ⇒ 全拒绝（旧经典字段不动；它自己的新账本不归旧闸）。
//       练习 OfflinePractice / OwnDeckTraining（IsRanked=true）：胜/负/平 ⇒ 全拒绝。
//       其余 11 档非 Classic GameMode（IsRanked=true）：各胜/负/平 ⇒ 全拒绝。
//       联机（Classic、IsRanked=true、_net≠null）：胜/负/平 ⇒ 全拒绝。
//       回放（Classic、IsRanked=true、_replaySession=true）：胜/负/平 ⇒ 全拒绝。
//     拒绝 = `drv.RankedSettled == false`、`drv.RankedScore` 为 default、旧字段整组（Points/LossStreak/Season/
//     LastPlayed/SavedTier/IsRanked）与该场景基线逐字段相等、PlayerSeason 临时原始档逐字节未变。
//   · 改回旧条件（只看全局 IsRanked）⇒ 小冲突/练习/Draw 等场景会写旧 LossStreak/Points 并落盘 ⇒ 红。
//
// ============================ 鉴别力边界（如实） ============================
//   · 不是真 Player / 真双实例：未验真点击「结束回合」的 EndPlayerTurn、HUD 表盘/倒计时动画、StartTurn 真的出声、
//     RefreshAll 之后的演出尾巴、真 Player 打完一局的收局与 EndPanel。这些列在 GAP 行里。
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using CardPresentation;
using CardPresentation.Net;
using RuleEngine;
using UnityEditor;
using UnityEngine;

public static class B466_NetClock_BG05_RealPath_Assert
{
    const string P = "[B466NET] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>如实出口：裸 Editor 宿主里验不到、要主线程真 Player / 真双实例的覆盖面。不算通过。</summary>
    public static int Gaps { get; private set; }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "✓ " + msg); }
        else { Fail++; Debug.LogError(P + "✗ " + msg); }
    }

    static void Near(float got, float want, float tol, string msg)
    {
        Ok(Mathf.Abs(got - want) <= tol, msg + $"（实得 {got:F3} / 期望 {want:F1} ±{tol}）");
    }

    static void Gap(string msg) { Gaps++; Debug.Log(P + "GAP " + msg); }
    static void Info(string msg) { Debug.Log(P + "INFO " + msg); }

    static void RunSafe(string name, Action body)
    {
        try { body(); }
        catch (Exception e)
        {
            Ok(false, name + " 抛出异常（本组后面的断言没跑到，⛔ 不算通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    // ---- 日志捕获（只作诊断：数一数裸驱动在落地之后到底炸了几次表现层；不参与通过/失败判定）----
    static readonly List<string> _errors = new List<string>();
    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            _errors.Add(msg ?? "");
    }
    static int CountDispatchTailErrors()
    {
        int n = 0;
        for (int i = 0; i < _errors.Count; i++)
            if (_errors[i].Contains("时炸了") && _errors[i].StartsWith("[Net] 处理", StringComparison.Ordinal)) n++;
        return n;
    }
    static string FirstDispatchTailError()
    {
        for (int i = 0; i < _errors.Count; i++)
            if (_errors[i].Contains("时炸了") && _errors[i].StartsWith("[Net] 处理", StringComparison.Ordinal))
            {
                string s = _errors[i].Replace("\r", " ").Replace("\n", " | ");
                return s.Length > 260 ? s.Substring(0, 260) + "…" : s;
            }
        return "<无>";
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gaps = 0; _errors.Clear();
        Debug.Log(P + "=== 会话466 · R01 真 socket 时钟复位 + BG05 真 BattleDriver 收局旧闸 ===");
        bool prevSfxEnabled = WarpforgeVFX.WFSoundPlayer.Enabled;
        WarpforgeVFX.WFSoundPlayer.Enabled = false;      // 批处理只计数不发声（同 B463 / BattleScene.Run）
        Application.logMessageReceived += OnLog;
        try
        {
            RunSafe("R01 真 socket 联机时钟（主机/客机 三来三回 + 双向缩时）", SectionR01RealSocket);
            RunSafe("BG05 真 BattleDriver 收局（模式×结果矩阵，临时档）", SectionBg05DriverEnd);
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            WarpforgeVFX.WFSoundPlayer.Enabled = prevSfxEnabled;
            _pool = null;
        }
        Debug.Log(P + "=== B466 合计：" + Pass + " 通过 / " + Fail + " 失败 / " + Gaps + " 缺口（需主线程真 Player/双实例） ===");
        if (Application.isBatchMode) EditorApplication.Exit(Fail == 0 ? 0 : 1);
    }

    // ==================================================================
    //  通用夹具工具
    // ==================================================================
    static List<CardDef> _pool;
    static List<CardDef> Pool()
    {
        if (_pool == null) _pool = CardDatabase.Load();
        return _pool;
    }

    static void SetField(BattleDriver d, string name, object val)
    {
        var f = typeof(BattleDriver).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (f == null) throw new MissingFieldException("BattleDriver", name);
        f.SetValue(d, val);
    }

    static List<CardDef> Shuffle(List<CardDef> src, int seed)
    {
        var l = new List<CardDef>(src);
        var r = new System.Random(seed);
        for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        return l;
    }

    static int FreePort()
    {
        var l = new TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start(); int p = ((System.Net.IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p;
    }

    static float FakeNetBattleClock() { return 0f; }

    // ==================================================================
    //  R01 · 真 socket + 真 BattleDriver
    // ==================================================================
    sealed class NetRig
    {
        public GameObject go;
        public BattleDriver drv;
        public NetBattle nb;
        public NetSession sess;
        public bool isHost;
        public int seat;
        public string tag;
        public void Detach() { try { if (drv != null) drv.AttachNet(null); } catch { } }
        public void DestroyGo() { try { if (go != null) UnityEngine.Object.DestroyImmediate(go); } catch { } go = null; }
    }

    static bool PumpSessions(NetSession hs, NetSession cs, Func<bool> cond, int timeoutMs)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            hs.Pump(); cs.Pump();
            if (cond()) return true;
            Thread.Sleep(5);
        }
        hs.Pump(); cs.Pump();
        return cond();
    }

    static bool PumpUntilActive(NetSession hs, NetSession cs, NetBattle hNB, NetBattle cNB, NetRig receiver, int timeoutMs)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            hs.Pump(); cs.Pump();
            hNB.Tick(); cNB.Tick();
            if (receiver.drv != null && receiver.drv.Ctx != null && receiver.drv.Ctx.Active == receiver.seat) return true;
            Thread.Sleep(3);
        }
        hs.Pump(); cs.Pump();
        hNB.Tick(); cNB.Tick();
        return receiver.drv != null && receiver.drv.Ctx != null && receiver.drv.Ctx.Active == receiver.seat;
    }

    static BattleContext NewOnlineCtx(List<CardDef> pool, List<CardDef> deck0, List<CardDef> deck1, int seed, int firstSeat)
    {
        // 两端构造完全相同（同一套绝对座位 0/1）—— 同 NetBattleTest §3。
        var ctx = RuleCore.NewBattle(deck0, deck1, seed, cardPool: pool, openMulligan: false,
                                     vars: GameplayVariables.Classic, firstSeat: firstSeat);
        if (ctx == null) return null;
        ctx.PlayMode = GameMode.Skirmish;           // 真人在线（对手不是 AI；driver 侧 _net≠null ⇒ OpponentIsAi=false）
        ctx.BotSeat = -1;
        RuleCore.BeginTurn(ctx);                    // 无换牌支：开第 1 回合（Turn=1、能量、起手抽牌）—— 同 B463 MakeRig
        return ctx;
    }

    /// <summary>交棒那一端的产品两行（夹具半段，见文件头）：引擎落地 + 广播。返回引擎码。</summary>
    static int LocalEndTurn(NetRig actor)
    {
        var m = new MsgAction { kind = (int)AiActionKind.EndTurn, actor = actor.seat };
        int code = NetApply.Apply(actor.drv.Ctx, m, actor.seat);       // = RuleCore.EndTurn + BeginTurn（NetApply 的 EndTurn 支）
        if (code == RuleCodes.OK) actor.nb.OnLocalAction(new AiAction { Kind = AiActionKind.EndTurn });
        return code;
    }

    /// <summary>接收端刚经真 socket 落地一条 EndTurn：断言 AppliedLoggedAction → AfterNetEndsTurnApplied → ResetClock 的看得见的后果。</summary>
    static void AssertArrival(NetRig rx, int holdsBefore, float expectSeconds, string tg)
    {
        var d = rx.drv;
        Near(d.ClockLeft, expectSeconds, 0.01f, tg + " ⑦ ★ 真 socket 落地后 ClockLeft = " + expectSeconds.ToString("F0") + " s（满额起表）");
        Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
           tg + " ⑧ ★ ResetClock 全套复位：CountingDown=false / Hurry=false / NoActions=false / 动作计数=0 / CardsPlayed=0（实得 "
               + d.ClockCountingDown + "/" + d.HurrySaidThisTurn + "/" + d.NoActionsLatched + "/" + d.ActionsThisTurnForTest + "/" + d.CardsPlayedThisTurn + "）");
        int dh = d.TurnHeadsUpHolds - holdsBefore;
        Ok(dh == 1, tg + " ⑨ 「你的回合」抬头恰好触发 1 次（TurnHeadsUpHolds +" + dh + "；ResetClock 内一次，EndsTurn 支不再另调）");
        Ok(!rx.nb.Aborted && d.Ctx != null && !d.Ctx.IsOver,
           tg + " ⑩ 对局未被打岔中止/判负：NetBattle.Aborted=" + rx.nb.Aborted + " · Ctx.IsOver=" + (d.Ctx != null && d.Ctx.IsOver));
        float b = d.ClockLeft;
        d.TickClockForTest(1f);
        Near(d.ClockLeft, b - 1f, 0.02f, tg + " ⑪ 新表真的会走且是 1×（推 1 s：" + b.ToString("F1") + " → " + d.ClockLeft.ToString("F2") + " s；锁存没残留成 4× / 没卡在 0）");
    }

    static void RunNormalPly(NetRig actor, NetRig other, int round, NetSession hs, NetSession cs)
    {
        string tg = "R-P" + round + "[" + actor.tag + "→" + other.tag + "]";
        float start = actor.drv.ClockLeft;
        float used = 12f + round * 3f;                 // 15 / 18 / 21 s
        float residual = start - used;                 // 45 / 41 / 38（都 > 35 ⇒ 本拍不触发催时语音）
        actor.drv.TickClockForTest(used);
        Near(actor.drv.ClockLeft, residual, 0.05f, tg + " ① 本机己方回合从 " + start.ToString("F1") + " s 走表 " + used.ToString("F0") + " s ⇒ 剩 " + residual.ToString("F0") + " s");

        // 种「上一回合没清干净」的残值（真实活局由上一回合遗留；经既有测试口/公开引擎计数写入）。
        SetField(actor.drv, "_hurrySaidThisTurn", true);
        SetField(actor.drv, "_noActionsUiShown", true);
        actor.drv.Ctx.ThisTurnActionCounter = round + 1;
        SetField(actor.drv, "_cardsPlayedThisTurn", round + 2);
        actor.drv.SetReducedNextTurnForTest(false);    // = EndPlayerTurn : 非超时结束回合时按 ShouldReduceNextTurn(false,…) 写回 false
        Ok(actor.drv.HurrySaidThisTurn && actor.drv.NoActionsLatched && actor.drv.ActionsThisTurnForTest == round + 1 && actor.drv.CardsPlayedThisTurn == round + 2,
           tg + " ② 夹具：本回合已种旧锁存/计数（hurry/noActions/actions/cards 实得 " + actor.drv.HurrySaidThisTurn + "/" + actor.drv.NoActionsLatched + "/" + actor.drv.ActionsThisTurnForTest + "/" + actor.drv.CardsPlayedThisTurn + "）");

        int code = LocalEndTurn(actor);
        Ok(code == RuleCodes.OK && actor.drv.Ctx.Active == other.seat,
           tg + " ③ 本机交棒落地：NetApply.EndTurn OK 且引擎轮到对端（code=" + RuleCodes.Describe(code) + " · Active=" + actor.drv.Ctx.Active + " · Turn=" + actor.drv.Ctx.Turn + "）");

        // 残留倒计时锁存压力：交棒后仍为 true（B463 T 同一手法），必须在对端结束回合、本机 ResetClock 时被清。
        SetField(actor.drv, "_clockInCountdown", true);
        Ok(actor.drv.HurrySaidThisTurn && actor.drv.NoActionsLatched && actor.drv.ActionsThisTurnForTest == round + 1 && actor.drv.CardsPlayedThisTurn == round + 2 && actor.drv.ClockCountingDown,
           tg + " ④ 对端回合期间本机旧锁存/计数/倒计时标志原样留着（未提前清零）｜实得 hurry=" + actor.drv.HurrySaidThisTurn + " noActions=" + actor.drv.NoActionsLatched + " actions=" + actor.drv.ActionsThisTurnForTest + " cards=" + actor.drv.CardsPlayedThisTurn + " countdown=" + actor.drv.ClockCountingDown);

        actor.drv.TickClockForTest(5f);                // 现在是对端回合（Ctx.Active != _me）⇒ TickClock 首闸早退
        Near(actor.drv.ClockLeft, residual, 0.05f, tg + " ⑤ 对手回合期间本机表停走：交棒残值 " + residual.ToString("F0") + " s 推 5 s 后仍不动");

        int hold0 = other.drv.TurnHeadsUpHolds;
        // 两台都要 Tick：actor.isHost 时 actor.nb 就是主机层；否则 other 是主机。
        NetBattle hNB = actor.isHost ? actor.nb : other.nb;
        NetBattle cNB = actor.isHost ? other.nb : actor.nb;
        bool arrived = PumpUntilActive(hs, cs, hNB, cNB, other, 6000);
        Ok(arrived, tg + " ⑥ 真 socket（" + actor.tag + "→" + other.tag + "）这条 EndTurn 已被对端 NetBattle 收下并经 ApplyLoggedAction 落地：Active 翻到 " + other.seat + "（实际 " + other.drv.Ctx.Active + "）");
        AssertArrival(other, hold0, 60f, tg);
    }

    static void SectionR01RealSocket()
    {
        Gap("R01-G1 表现层尾巴：真 socket 落地后 ApplyLoggedAction 在 ResetClock 之后还会走 RefreshAll/UpdateHud/NetAfterTurnStart/RecMsg；裸驱动无 HUD/棋盘/相机，RefreshAll→SyncHand→interaction.SetCards 会空引用（463 已知）。本件验到复位完成；HUD 表盘/倒计时动画/StartTurn 实际出声/尾巴完整跑完需真 Player 或真双实例。");
        Gap("R01-G2 交棒那一端的真实 EndPlayerTurn（玩家点结束回合或 15 s 到点自动结束 → StopClockVisuals → 算出 _reducedNextTurn → OnLocalAction）在本件里按生产同一行语义夹具模拟（NetApply.Apply + SetReducedNextTurnForTest）；真实点击/超时演出需真 Player。");

        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "R01-0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;

        string prevOverride = NetConfig.OverridePath;
        string tmp = Path.Combine(Path.GetTempPath(), "wf_b466_r01_" + Guid.NewGuid().ToString("N") + ".json");
        NetConfig.OverridePath = tmp;
        var cfg = NetConfig.Current;
        int oldPort = cfg.port; string oldIp = cfg.ip; string oldPwd = cfg.password; bool oldAlt = cfg.altPorts; int oldRole = cfg.role;
        NetSession hs = null, cs = null;
        NetRig host = null, guest = null;
        NetBattle.SetClockForTest(FakeNetBattleClock);   // NetBattle 掉线倒计时冻住（不推它就不走；本件不测掉线）
        try
        {
            int seed = 20261229;
            int firstSeat = 0;
            var hostDeck = Shuffle(DeckBuilder.StarterDeck(pool, "Ultramarines", DeckBuilder.ClassicDeckSize, new System.Random(461), unitsOnly: false), seed ^ 0x1111);
            var cliDeck = Shuffle(DeckBuilder.StarterDeck(pool, "Goff", DeckBuilder.ClassicDeckSize, new System.Random(462), unitsOnly: false), seed ^ 0x2222);
            Ok(hostDeck.Count > 20 && cliDeck.Count > 20, "R01-1 前提：两副牌凑好了（主机 " + hostDeck.Count + " 张 / 客机 " + cliDeck.Count + " 张 · seed=" + seed + " · firstSeat=" + firstSeat + "）");

            int port = FreePort();
            hs = NetSession.NewTcp(); cs = NetSession.NewTcp();
            cfg.port = port; cfg.ip = "127.0.0.1"; cfg.password = ""; cfg.altPorts = false;
            bool started = hs.StartHost(cfg);
            Ok(started, "R01-2 主机真 TCP 会话起来监听（127.0.0.1:" + port + "）");
            cs.CheckConnection(cfg);
            bool lobby = PumpSessions(hs, cs, () => hs.State == NetState.Lobby && cs.State == NetState.Lobby, 8000);
            Ok(lobby, "R01-3 真 socket 握手走完（主机 " + hs.State + " / 客机 " + cs.State + "）");
            if (!lobby) return;

            var hctx = NewOnlineCtx(pool, hostDeck, cliDeck, seed, firstSeat);
            var cctx = NewOnlineCtx(pool, hostDeck, cliDeck, seed, firstSeat);
            Ok(hctx != null && cctx != null, "R01-4 前提：两端真引擎状态建好（RuleCore.NewBattle ×2）");
            if (hctx == null || cctx == null) return;

            var goH = new GameObject("B466_R01_Host");
            host = new NetRig { go = goH, drv = goH.AddComponent<BattleDriver>(), sess = hs, isHost = true, seat = 0, tag = "主机" };
            host.drv.SetMySeat(0);
            var start = new MsgStart
            {
                seed = seed, mode = "Skirmish", arena = "Battle", hostFirst = firstSeat,
                hostFaction = "Ultramarines", clientFaction = "Goff",
            };
            host.nb = NetBattle.Attach(host.drv, hs, NetPendingBattle.FromStart(start, isHost: true));   // 生产重载：d.AttachNet + WireSession
            host.drv.SetCtxForTest(hctx);                 // 产品夹具口（Ctx = ctx; ResetClock()）
            host.drv.ApplyMatchTypeFromContextForTest();  // 产品赋值口：Skirmish 无电脑 ⇒ matchType 200 ⇒ 60 s
            host.drv.SimulateResetClockForTest();

            var goC = new GameObject("B466_R01_Guest");
            guest = new NetRig { go = goC, drv = goC.AddComponent<BattleDriver>(), sess = cs, isHost = false, seat = 1, tag = "客机" };
            guest.drv.SetMySeat(1);
            guest.nb = NetBattle.Attach(guest.drv, cs, NetPendingBattle.FromStart(start, isHost: false));
            guest.drv.SetCtxForTest(cctx);
            guest.drv.ApplyMatchTypeFromContextForTest();
            guest.drv.SimulateResetClockForTest();

            hs.EnterBattle(); cs.EnterBattle();
            Ok(hs.State == NetState.InBattle && cs.State == NetState.InBattle, "R01-5 两端真会话都进了 InBattle（主机 " + hs.State + " / 客机 " + cs.State + "）");
            Ok(host.drv.Net != null && guest.drv.Net != null && !ReferenceEquals(host.drv.Net, guest.drv.Net)
               && !host.drv.OpponentIsAiForTest && !guest.drv.OpponentIsAiForTest,
               "R01-6 两台真 BattleDriver 各挂各的 NetBattle（不是假的空 new NetBattle）；OpponentIsAi 两侧都 false（真人局）");
            Ok(host.drv.MyIndex == 0 && guest.drv.MyIndex == 1 && host.nb.MySeat == 0 && guest.nb.MySeat == 1
               && hctx.Active == firstSeat && cctx.Active == firstSeat,
               "R01-7 座位绝对编号：主机 MySeat/MyIndex=0、客机=1；两端引擎 Active=" + firstSeat + "（先手）· Turn=" + hctx.Turn);
            Near(host.drv.ClockLeft, 60f, 0.01f, "R01-8 主机（先手）开场表和 60 s");
            Near(guest.drv.ClockLeft, 60f, 0.01f, "R01-9 客机开场表读数（setup ResetClock 的结果；首回合尚未轮到它）");
            Ok(Mathf.Abs(host.drv.TurnSecondsForThisMatch - 60f) < 0.01f && Mathf.Abs(guest.drv.TurnSecondsForThisMatch - 60f) < 0.01f && host.drv.matchType == 200,
               "R01-10 本局时长 = 60 s（matchType=" + host.drv.matchType + " ⇒ host " + host.drv.TurnSecondsForThisMatch.ToString("F0") + " / guest " + guest.drv.TurnSecondsForThisMatch.ToString("F0") + "）");
            Ok(host.drv.TurnHeadsUpHolds >= 1 && guest.drv.TurnHeadsUpHolds == 0,
               "R01-11 开场只有先手主机拿过「你的回合」抬头（host holds=" + host.drv.TurnHeadsUpHolds + " · guest holds=" + guest.drv.TurnHeadsUpHolds + "）");
            Ok(NetProtocol.Fingerprint(hctx) == NetProtocol.Fingerprint(cctx), "R01-12 开局两端引擎指纹一致（同输入同种子）");

            // 客机在开局还没轮到它、setup 留在 60；真实「后来回到客机」的残值是它自己打出来的。
            // 为让【客机第一次经 socket 轮到】也有判别力，这里用既有测试口给它摆一份「仿佛上一回合没清」的残态。
            SetField(guest.drv, "_clockLeft", 37f);
            SetField(guest.drv, "_hurrySaidThisTurn", true);
            SetField(guest.drv, "_noActionsUiShown", true);
            cctx.ThisTurnActionCounter = 2;
            SetField(guest.drv, "_cardsPlayedThisTurn", 1);
            SetField(guest.drv, "_clockInCountdown", true);
            Ok(Mathf.Abs(guest.drv.ClockLeft - 37f) < 0.01f && guest.drv.HurrySaidThisTurn && guest.drv.NoActionsLatched
               && guest.drv.ActionsThisTurnForTest == 2 && guest.drv.CardsPlayedThisTurn == 1 && guest.drv.ClockCountingDown,
               "R01-13 夹具：客机首回合前预置残态（时钟 37 s · hurry/noActions/countdown 均置位 · 动作数 2 · CardsPlayed 1）—— 新代码必须整套冲掉；旧代码会原样留着");

            // ---- 三来三回：主机先手 Turn1 本地开场；之后每次交棒都经真 socket 落到对端 ----
            //   ply0 主机→客机（客机第一回合） · ply1 客机→主机（主机第2次己方回合）
            //   ply2 主机→客机（客机第2次）     · ply3 客机→主机（主机第3次）
            //   ply4 主机→客机（客机第3次）     · ply5 客机→主机（主机第4次）
            //   ⇒ 主机 3 次经真 socket 回到己方回合；客机 1 次首次 + 2 次回到己方（共 3 次都经真 socket）。
            for (int ply = 0; ply < 6; ply++)
            {
                bool hostActs = (ply % 2) == 0;
                NetRig actor = hostActs ? host : guest;
                NetRig other = hostActs ? guest : host;
                int round = ply / 2 + 1;
                RunNormalPly(actor, other, round, hs, cs);
            }

            Ok(NetProtocol.Fingerprint(host.drv.Ctx) == NetProtocol.Fingerprint(guest.drv.Ctx),
               "R01-14 六个 ply 之后两端引擎指纹仍一致（主机 " + NetProtocol.Fingerprint(host.drv.Ctx) + " / 客机 " + NetProtocol.Fingerprint(guest.drv.Ctx) + " · Turn " + host.drv.Ctx.Turn + "/" + guest.drv.Ctx.Turn + "）");
            Info("R01 真 socket 六次落地后：主机 ClockLeft=" + host.drv.ClockLeft.ToString("F1") + " holds=" + host.drv.TurnHeadsUpHolds
               + " · 客机 ClockLeft=" + guest.drv.ClockLeft.ToString("F1") + " holds=" + guest.drv.TurnHeadsUpHolds
               + " · Dispatch 尾巴异常捕获数=" + CountDispatchTailErrors() + "（裸驱动无表现层，见文件头与 GAP）首条=" + FirstDispatchTailError());

            // ============================================================
            //  缩时 · 主机方向：主机走完总时长 → 15 s 倒计时 → 归零且 0 动作 ⇒ 下一次回到主机 10 s
            // ============================================================
            {
                string tg = "R缩时[主机]";
                float hNow = host.drv.ClockLeft;           // 59
                host.drv.TickClockForTest(hNow);           // 走完总时长 → 进超时倒计时（不把倒计时走完，避免裸驱动跑 EndPlayerTurn 表现层）
                Ok(host.drv.ClockCountingDown && Mathf.Abs(host.drv.ClockLeft - 15f) < 0.01f && host.drv.HurrySaidThisTurn,
                   tg + " ① 主机走完总时长 ⇒ 进 15 s 超时倒计时且 hurry 已置位（实得 countdown=" + host.drv.ClockCountingDown + " left=" + host.drv.ClockLeft.ToString("F2") + " hurry=" + host.drv.HurrySaidThisTurn + "）");
                SetField(host.drv, "_clockLeft", 0f);      // 夹具：倒计时走到 0（同 B463 T）
                Ok(host.drv.ClockLeft <= 0f && host.drv.ClockCountingDown, tg + " ② 夹具：倒计时归零（_clockLeft=" + host.drv.ClockLeft.ToString("F2") + " · CountingDown=" + host.drv.ClockCountingDown + "）");
                bool reducedH = BattleDriver.ShouldReduceNextTurn(true, host.drv.Ctx.Active == host.seat, host.drv.OpponentIsAiForTest, host.drv.ActionsThisTurnForTest);
                Ok(reducedH && !host.drv.OpponentIsAiForTest && host.drv.ActionsThisTurnForTest == 0,
                   tg + " ③ 生产判据 ShouldReduceNextTurn(超时=true, 是我方回合=" + (host.drv.Ctx.Active == host.seat) + ", 对手是AI=" + host.drv.OpponentIsAiForTest + ", 本回合动作=" + host.drv.ActionsThisTurnForTest + ") ⇒ true（真人局缩时）");
                host.drv.SetReducedNextTurnForTest(reducedH);          // = EndPlayerTurn 算出并写回的缩时标志
                SetField(host.drv, "_clockInCountdown", false);        // = EndPlayerTurn 末尾 StopClockVisuals 清的视觉标志（不清 _clockLeft）
                Ok(host.drv.ClockLeft <= 0f && host.drv.ReducedNextTurnForTest && !host.drv.ClockCountingDown,
                   tg + " ④ 主机交棒前：表停在 0、缩时标志挂起、倒计时视觉已收（left=" + host.drv.ClockLeft.ToString("F2") + " reduced=" + host.drv.ReducedNextTurnForTest + " countdown=" + host.drv.ClockCountingDown + "）");

                // 主机超时交棒 → 客机（客机自己没超时 ⇒ 它这一回合该是满额 60，不是 10）
                int holdG = guest.drv.TurnHeadsUpHolds;
                int cE1 = LocalEndTurn(host);
                Ok(cE1 == RuleCodes.OK && host.drv.Ctx.Active == guest.seat, tg + " ⑤ 主机超时交棒落地（code=" + RuleCodes.Describe(cE1) + " · Active=" + host.drv.Ctx.Active + " · Turn=" + host.drv.Ctx.Turn + "）");
                bool ar1 = PumpUntilActive(hs, cs, host.nb, guest.nb, guest, 6000);
                Ok(ar1, tg + " ⑥ 真 socket Applied → 客机落地主机这条 EndTurn");
                AssertArrival(guest, holdG, 60f, tg + "·客机满额");

                // 客机正常结束自己的回合 → 回到主机：主机上一次超时留下的缩时标志此刻才生效 ⇒ 10 s
                int holdH = host.drv.TurnHeadsUpHolds;
                float gStart = guest.drv.ClockLeft;        // 59（上一条自检推了 1 s）
                guest.drv.TickClockForTest(9f);            // 59 → 50
                Near(guest.drv.ClockLeft, gStart - 9f, 0.05f, tg + " ⑦ 客机本回合走表 9 s（" + gStart.ToString("F1") + " → " + (gStart - 9f).ToString("F1") + " s，> 35 不催时）");
                guest.drv.SetReducedNextTurnForTest(false);            // = EndPlayerTurn 非超时重算写回 false
                int cE2 = LocalEndTurn(guest);
                Ok(cE2 == RuleCodes.OK && guest.drv.Ctx.Active == host.seat, tg + " ⑧ 客机正常交棒落地（code=" + RuleCodes.Describe(cE2) + " · Active=" + guest.drv.Ctx.Active + " · Turn=" + guest.drv.Ctx.Turn + "）");
                bool ar2 = PumpUntilActive(hs, cs, host.nb, guest.nb, host, 6000);
                Ok(ar2, tg + " ⑨ 真 socket Action → 主机落地客机这条 EndTurn");
                AssertArrival(host, holdH, 10f, tg + "·主机缩时");

                // 主机在这个 10 s 回合正常结束（非超时 ⇒ EndPlayerTurn 重算写回 reduced=false）→ 客机满额 60
                host.drv.SetReducedNextTurnForTest(false);
                int holdG2 = guest.drv.TurnHeadsUpHolds;
                int cE3 = LocalEndTurn(host);
                Ok(cE3 == RuleCodes.OK && host.drv.Ctx.Active == guest.seat && !host.drv.ReducedNextTurnForTest,
                   tg + " ⑩ 主机缩时回合正常结束：reduced 重算写回 false 并交棒（code=" + RuleCodes.Describe(cE3) + " · Active=" + host.drv.Ctx.Active + " · reduced=" + host.drv.ReducedNextTurnForTest + "）");
                bool ar3 = PumpUntilActive(hs, cs, host.nb, guest.nb, guest, 6000);
                Ok(ar3, tg + " ⑪ 真 socket Applied → 客机落地主机这条 EndTurn");
                AssertArrival(guest, holdG2, 60f, tg + "·对照复位");
            }

            // ============================================================
            //  缩时 · 客机方向：客机走完总时长 → 归零且 0 动作 ⇒ 下一次回到客机 10 s
            // ============================================================
            {
                string tg = "R缩时[客机]";
                float gNow = guest.drv.ClockLeft;          // 59（上一条自检推了 1 s；还没人超时过）
                guest.drv.TickClockForTest(gNow);
                Ok(guest.drv.ClockCountingDown && Mathf.Abs(guest.drv.ClockLeft - 15f) < 0.01f && guest.drv.HurrySaidThisTurn && !guest.drv.ReducedNextTurnForTest,
                   tg + " ① 客机走完总时长 ⇒ 进 15 s 超时倒计时、hurry 置位、缩时标志此刻还是 false（实得 countdown=" + guest.drv.ClockCountingDown + " left=" + guest.drv.ClockLeft.ToString("F2") + " hurry=" + guest.drv.HurrySaidThisTurn + " reduced=" + guest.drv.ReducedNextTurnForTest + "）");
                SetField(guest.drv, "_clockLeft", 0f);
                Ok(guest.drv.ClockLeft <= 0f && guest.drv.ClockCountingDown, tg + " ② 夹具：客机倒计时归零（_clockLeft=" + guest.drv.ClockLeft.ToString("F2") + " · CountingDown=" + guest.drv.ClockCountingDown + "）");
                bool reducedG = BattleDriver.ShouldReduceNextTurn(true, guest.drv.Ctx.Active == guest.seat, guest.drv.OpponentIsAiForTest, guest.drv.ActionsThisTurnForTest);
                Ok(reducedG && !guest.drv.OpponentIsAiForTest && guest.drv.ActionsThisTurnForTest == 0,
                   tg + " ③ 生产判据 ShouldReduceNextTurn(超时=true, 是我方回合=" + (guest.drv.Ctx.Active == guest.seat) + ", 对手是AI=" + guest.drv.OpponentIsAiForTest + ", 本回合动作=" + guest.drv.ActionsThisTurnForTest + ") ⇒ true");
                guest.drv.SetReducedNextTurnForTest(reducedG);
                SetField(guest.drv, "_clockInCountdown", false);
                Ok(guest.drv.ClockLeft <= 0f && guest.drv.ReducedNextTurnForTest && !guest.drv.ClockCountingDown,
                   tg + " ④ 客机交棒前：表停在 0、缩时标志挂起、倒计时视觉已收（left=" + guest.drv.ClockLeft.ToString("F2") + " reduced=" + guest.drv.ReducedNextTurnForTest + " countdown=" + guest.drv.ClockCountingDown + "）");

                // 客机超时交棒 → 主机（主机自己没超时、reduced=false）⇒ 主机满额 60
                int holdH = host.drv.TurnHeadsUpHolds;
                int cE4 = LocalEndTurn(guest);
                Ok(cE4 == RuleCodes.OK && guest.drv.Ctx.Active == host.seat, tg + " ⑤ 客机超时交棒落地（code=" + RuleCodes.Describe(cE4) + " · Active=" + guest.drv.Ctx.Active + " · Turn=" + guest.drv.Ctx.Turn + "）");
                bool ar4 = PumpUntilActive(hs, cs, host.nb, guest.nb, host, 6000);
                Ok(ar4, tg + " ⑥ 真 socket Action → 主机落地客机这条 EndTurn");
                AssertArrival(host, holdH, 60f, tg + "·主机满额");

                // 主机正常结束 → 回到客机：客机上次超时留下的缩时标志此刻生效 ⇒ 10 s
                host.drv.SetReducedNextTurnForTest(false);
                int holdG = guest.drv.TurnHeadsUpHolds;
                float hStart = host.drv.ClockLeft;         // 59
                host.drv.TickClockForTest(7f);             // 59 → 52（仅走一点表；归零后的主机表已由 AssertArrival 证实会走）
                Near(host.drv.ClockLeft, hStart - 7f, 0.05f, tg + " ⑦ 主机本回合走表 7 s（" + hStart.ToString("F1") + " → " + (hStart - 7f).ToString("F1") + " s）");
                int cE5 = LocalEndTurn(host);
                Ok(cE5 == RuleCodes.OK && host.drv.Ctx.Active == guest.seat, tg + " ⑧ 主机正常交棒落地（code=" + RuleCodes.Describe(cE5) + " · Active=" + host.drv.Ctx.Active + " · Turn=" + host.drv.Ctx.Turn + "）");
                bool ar5 = PumpUntilActive(hs, cs, host.nb, guest.nb, guest, 6000);
                Ok(ar5, tg + " ⑨ 真 socket Applied → 客机落地主机这条 EndTurn");
                AssertArrival(guest, holdG, 10f, tg + "·客机缩时");
                Ok(Mathf.Abs(host.drv.ClockLeft - (hStart - 7f)) < 0.05f && host.drv.Ctx.Active == guest.seat,
                   tg + " ⑩ 客机这次 10 s 回合是从「归零过」恢复的：客机 ClockLeft=10→推 1 s 后 " + guest.drv.ClockLeft.ToString("F2") + " s；主机交棒残值 " + host.drv.ClockLeft.ToString("F1") + " s 留在自己身上等下次复位");
            }

            Ok(NetProtocol.Fingerprint(host.drv.Ctx) == NetProtocol.Fingerprint(guest.drv.Ctx),
               "R01-15 缩时两方向共 5 次真 socket 交棒之后两端引擎指纹仍一致（主机 " + NetProtocol.Fingerprint(host.drv.Ctx) + " / 客机 " + NetProtocol.Fingerprint(guest.drv.Ctx) + " · Turn " + host.drv.Ctx.Turn + "/" + guest.drv.Ctx.Turn + "）");
            Info("R01 结束读数：主机 ClockLeft=" + host.drv.ClockLeft.ToString("F2") + " holds=" + host.drv.TurnHeadsUpHolds
               + " · 客机 ClockLeft=" + guest.drv.ClockLeft.ToString("F2") + " holds=" + guest.drv.TurnHeadsUpHolds
               + " · 引擎 Active 主机=" + host.drv.Ctx.Active + " 客机=" + guest.drv.Ctx.Active
               + " · Dispatch 尾巴异常捕获数=" + CountDispatchTailErrors() + " 首条=" + FirstDispatchTailError());
        }
        finally
        {
            if (host != null) host.Detach();
            if (guest != null) guest.Detach();
            try { if (hs != null) hs.Close(false); } catch { }
            try { if (cs != null) cs.Close(false); } catch { }
            if (host != null) host.DestroyGo();
            if (guest != null) guest.DestroyGo();
            try { cfg.port = oldPort; cfg.ip = oldIp; cfg.password = oldPwd; cfg.altPorts = oldAlt; cfg.role = oldRole; } catch { }
            NetConfig.OverridePath = prevOverride;
            NetBattle.SetClockForTest(null);
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            Info("R01 cleanup：两台裸驱动已摘联机层并销毁、两条真会话已关、NetConfig 字段与 OverridePath 已还原、NetBattle 假钟已撤。");
        }
    }

    // ==================================================================
    //  BG05 · 真 BattleDriver.ShowEndPanelAndFreezeInput（旧 RankedData 闸）
    // ==================================================================
    struct OldSnap
    {
        public long Points; public int LossStreak; public int Season; public int Last; public int Tier; public bool IsRanked;
        public override string ToString()
        {
            return "{Points=" + Points + ", LossStreak=" + LossStreak + ", Season=" + Season + ", LastPlayed=" + Last + ", SavedTier=" + Tier + ", IsRanked=" + IsRanked + "}";
        }
    }

    static OldSnap SnapOld()
    {
        return new OldSnap
        {
            Points = RankedData.Points, LossStreak = RankedData.LossStreak, Season = RankedData.SeasonNumber,
            Last = RankedData.LastPlayedSeason, Tier = RankedData.SavedTier, IsRanked = RankedData.IsRanked,
        };
    }

    static bool SameOld(OldSnap a, OldSnap b)
    {
        return a.Points == b.Points && a.LossStreak == b.LossStreak && a.Season == b.Season && a.Last == b.Last && a.Tier == b.Tier && a.IsRanked == b.IsRanked;
    }

    /// <summary>旧字段基线：Points=10 / LossStreak=2 / Season=3 / LastPlayed=2 / SavedTier=1（IsRanked 由 ToggleRankedMode 控制）。</summary>
    static void SetBaseline()
    {
        RankedData.SetPointsForTest(10);
        RankedData.SetLossStreakForTest(2);
        RankedData.SetSeasonForTest(3, 2);
        RankedData.SetSavedTierForTest(1);
    }

    /// <summary>测试注入的旧 PointDelta（只在临时档；旧公式原样执行：胜 +7 / 负 −3 / 平 +100 仅用于识别误放行）。</summary>
    static long LegacyDelta(BattleLogData.Outcome o)
    {
        if (o == BattleLogData.Outcome.Victory) return 7;
        if (o == BattleLogData.Outcome.Defeat) return -3;
        return 100;
    }

    static string Raw()
    {
        try { return SaveCenter.GetRaw(SaveKeys.PlayerSeason) ?? ""; } catch { return ""; }
    }

    static string LedgerSig(LocalRankedState s)
    {
        if (s == null) return "<null>";
        return "{rating=" + s.rating + ",maxRating=" + s.maxRating + ",wins=" + s.wins + ",losses=" + s.losses + ",draws=" + s.draws
             + ",season=" + s.season + ",streak=" + s.streak + ",shieldsSeason=" + s.shieldsSeason
             + ",shields=" + (s.shields == null ? 0 : s.shields.Length) + ",byArmy=" + (s.byArmy == null ? 0 : s.byArmy.Length)
             + ",byArmyMax=" + (s.byArmyMax == null ? 0 : s.byArmyMax.Length) + "}";
    }

    static string MirrorOf(string key)
    {
        try { return SaveCenter.LegacyMirrorPathOf(key); } catch { return null; }
    }

    static void RestoreMirror(string key, string oldPath)
    {
        try
        {
            string now = SaveCenter.LegacyMirrorPathOf(key);
            if (!string.Equals(now, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                SaveCenter.UnregisterLegacyMirror(key);
                if (!string.IsNullOrEmpty(oldPath)) SaveCenter.RegisterLegacyMirror(key, oldPath);
            }
        }
        catch (Exception e) { Debug.LogWarning(P + "RestoreMirror(" + key + ") 出声：" + e.Message); }
    }

    static Exception InvokeShowEndPanel(BattleDriver d)
    {
        var mi = typeof(BattleDriver).GetMethod("ShowEndPanelAndFreezeInput", BindingFlags.Instance | BindingFlags.NonPublic);
        if (mi == null) throw new MissingMethodException("BattleDriver", "ShowEndPanelAndFreezeInput");
        try { mi.Invoke(d, null); return null; }
        catch (TargetInvocationException e) { return e.InnerException ?? e; }
    }

    /// <summary>结局 → Ctx.Winner 编码（1=座位0胜 · 2=座位1胜 · 3=平；本件 _me=0）。</summary>
    static int WinnerCode(BattleLogData.Outcome oc, int me)
    {
        if (oc == BattleLogData.Outcome.Victory) return me + 1;
        if (oc == BattleLogData.Outcome.Defeat) return (1 - me) + 1;
        return 3;
    }

    static void SectionBg05DriverEnd()
    {
        Gap("BG05-G1 本件直接调产品收局方法 ShowEndPanelAndFreezeInput（裸驱动进不去 UpdateHud 的 HUD 分支）；没有真 Player 打完一整局走到收局、没有 EndPanel/开门视频，也没有走真实 Player 存档。真对局收局需主线程真 Player 或双实例。");

        string oldRankedDir = RankedData.OverrideDir;
        string oldCenterRoot = SaveCenter.OverrideRoot;
        string oldMirror = MirrorOf(SaveKeys.PlayerSeason);

        long sPoints = RankedData.Points;
        bool sIsRanked = RankedData.IsRanked;
        int sLoss = RankedData.LossStreak;
        int sSeason = RankedData.SeasonNumber;
        int sLast = RankedData.LastPlayedSeason;
        int sTier = RankedData.SavedTier;
        var sRanks = RankedData.Ranks;
        int sLegend = RankedData.LegendaryElo;
        Func<BattleLogData.Outcome, long> sDelta = RankedData.PointDelta;
        var sClassic = RankedData.LocalLedgerSnapshotForTest(false);
        var sFast = RankedData.LocalLedgerSnapshotForTest(true);

        string tmp = Path.Combine(Path.GetTempPath(), "wf_b466_bg05_" + Guid.NewGuid().ToString("N"));
        bool touched = false;
        try
        {
            Directory.CreateDirectory(tmp);
            SaveCenter.OverrideRoot = Path.Combine(tmp, "live");
            RankedData.OverrideDir = Path.Combine(tmp, "ranked");
            Directory.CreateDirectory(SaveCenter.OverrideRoot);
            Directory.CreateDirectory(RankedData.OverrideDir);
            touched = true;

            RankedData.ResetForTest();            // 旧字段回零、新账本回干净初值；只动内存
            RankedData.PointDelta = LegacyDelta;  // 旧公式的增减注入（测完随宿主快照还原）
            DriveBg05Matrix(tmp);
        }
        catch (Exception e)
        {
            Ok(false, "BG05 宿主段抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                if (touched)
                {
                    // 仍在临时档位下把内存/临时档还原回进宿主前的值（⛔ 不写玩家真档）
                    try
                    {
                        if (RankedData.IsRanked != sIsRanked) RankedData.ToggleRankedMode(sIsRanked);
                        RankedData.SetPointsForTest(sPoints);
                        RankedData.SetLossStreakForTest(sLoss);
                        RankedData.SetSeasonForTest(sSeason, sLast);
                        RankedData.SetSavedTierForTest(sTier);
                        RankedData.SetRanksForTest(sRanks, sLegend);
                        RankedData.PointDelta = sDelta;
                        RankedData.SetLocalLedgerForTest(false, sClassic);
                        RankedData.SetLocalLedgerForTest(true, sFast);
                    }
                    catch (Exception e) { Debug.LogWarning(P + "BG05 finally 还原 RankedData 出声：" + e.Message); }
                }
            }
            finally
            {
                RankedData.OverrideDir = oldRankedDir;
                SaveCenter.OverrideRoot = oldCenterRoot;
                RestoreMirror(SaveKeys.PlayerSeason, oldMirror);
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception e) { Debug.LogWarning(P + " BG05 清理临时目录出声：" + e.Message); }
                Info("BG05 cleanup：OverrideDir / SaveCenter.OverrideRoot / PlayerSeason 镜像登记 / RankedData（旧字段+两份新账本+开关+PointDelta）已还原，临时目录已清。");
            }
        }
    }

    static void DriveBg05Matrix(string tmp)
    {
        Debug.Log(P + "--- BG05 · 真 BattleDriver 收局 → BattleLogScore.TrySettleLegacyRanked → 旧 RankedData（临时档 " + tmp + "） ---");
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "BG05-0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;

        int seed = 20261230;
        var d0 = Shuffle(DeckBuilder.StarterDeck(pool, "Ultramarines", DeckBuilder.ClassicDeckSize, new System.Random(471), unitsOnly: false), seed ^ 0x1111);
        var d1 = Shuffle(DeckBuilder.StarterDeck(pool, "Goff", DeckBuilder.ClassicDeckSize, new System.Random(472), unitsOnly: false), seed ^ 0x2222);
        var ctx = RuleCore.NewBattle(d0, d1, seed, cardPool: pool, openMulligan: false, vars: GameplayVariables.Classic, firstSeat: 0);
        Ok(ctx != null, "BG05-1 前提：一个真 BattleContext 建好（收局只读它的 PlayMode/Winner；每场仍用全新真 BattleDriver）");
        if (ctx == null) return;

        var lc0 = LedgerSig(RankedData.LocalLedgerSnapshotForTest(false));
        var lf0 = LedgerSig(RankedData.LocalLedgerSnapshotForTest(true));

        var V = BattleLogData.Outcome.Victory;
        var L = BattleLogData.Outcome.Defeat;
        var D = BattleLogData.Outcome.Draw;
        var three = new[] { V, L, D };
        var threeNames = new[] { "Victory", "Defeat", "Draw" };

        // ---- 允许：Classic 排位开 + 单机 + 非回放 + 非平局 ----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("C-R-" + threeNames[k], ctx, GameMode.Classic, false, false, three[k], true, three[k] != D);

        // ---- Classic 非排位（全局 IsRanked=false）：胜/负/平全拒绝 ----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("C-U-" + threeNames[k], ctx, GameMode.Classic, false, false, three[k], false, false);

        // ---- 小冲突（全局开）：胜/负/平全拒绝 ----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("SK-" + threeNames[k], ctx, GameMode.Skirmish, false, false, three[k], true, false);

        // ---- 两种练习（全局开）----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("PRAC-" + threeNames[k], ctx, GameMode.OfflinePractice, false, false, three[k], true, false);
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("TRAIN-" + threeNames[k], ctx, GameMode.OwnDeckTraining, false, false, three[k], true, false);

        // ---- 其余 11 档非 Classic（全局开）：各胜/负/平全拒绝 ----
        var others = new[]
        {
            GameMode.Tutorial, GameMode.ClosedDeck, GameMode.Replay, GameMode.TutorialReplay, GameMode.Duel,
            GameMode.RankedFriendly, GameMode.Battle4Warpforge, GameMode.PracticeLodge, GameMode.Dungeon, GameMode.CutScene, GameMode.Campaign,
        };
        for (int m = 0; m < others.Length; m++)
            for (int k = 0; k < three.Length; k++)
                RunBg05Scenario("M-" + others[m] + "-" + threeNames[k], ctx, others[m], false, false, three[k], true, false);

        // ---- 联机（Classic + 排位开 + _net≠null）：胜/负/平全拒绝 ----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("ON-" + threeNames[k], ctx, GameMode.Classic, true, false, three[k], true, false);

        // ---- 回放（Classic + 排位开 + _replaySession=true）：胜/负/平全拒绝 ----
        for (int k = 0; k < three.Length; k++)
            RunBg05Scenario("RP-" + threeNames[k], ctx, GameMode.Classic, false, true, three[k], true, false);

        string lcNow = LedgerSig(RankedData.LocalLedgerSnapshotForTest(false));
        string lfNow = LedgerSig(RankedData.LocalLedgerSnapshotForTest(true));
        Ok(lc0 == lcNow && lf0 == lfNow,
           "BG05-B8 旧闸全部场景（含两次真落旧账）都不碰新 Score 的 localClassic/localFast 账本：逐字段指纹不变｜classic=" + lcNow + " fast=" + lfNow);
    }

    static void RunBg05Scenario(string id, BattleContext ctx, GameMode mode, bool online, bool replay, BattleLogData.Outcome oc, bool classicRanked, bool expectApply)
    {
        if (RankedData.IsRanked != classicRanked) RankedData.ToggleRankedMode(classicRanked);
        SetBaseline();
        ctx.PlayMode = mode;
        ctx.Winner = WinnerCode(oc, 0);          // 夹具把「已打完的记分牌」摆好（真值是 RuleCore.Forfeit / CheckWinner 写同一格）
        var before = SnapOld(); string raw0 = Raw();

        var go = new GameObject("B466_BG05_" + id);
        BattleDriver drv = null; Exception ex = null; bool settled = false; RankedMatchScore sc = default(RankedMatchScore);
        try
        {
            try
            {
                drv = go.AddComponent<BattleDriver>();
                drv.SetMySeat(0);
                if (online) drv.AttachNet(new NetBattle());      // = Classic 联机：_net≠null（空壳只用来翻这一格；不跑网络）
                if (replay) SetField(drv, "_replaySession", true);
                drv.SetCtxForTest(ctx);
                ex = InvokeShowEndPanel(drv);                   // ← 产品收局方法本体（含旧闸唯一执行口）
                settled = drv.RankedSettled;
                sc = drv.RankedScore;
            }
            catch (Exception e) { ex = e; }

            var after = SnapOld();
            string tag = id + "[" + mode + " online=" + online + " replay=" + replay + " oc=" + oc + " IsRanked=" + classicRanked + "]";
            Ok(ex == null, tag + " 前提：真 BattleDriver.ShowEndPanelAndFreezeInput 跑完未抛异常（" + (ex == null ? "无异常" : ex.GetType().Name + ": " + ex.Message) + "）");

            if (expectApply)
            {
                bool win = oc == BattleLogData.Outcome.Victory;
                long wantPoints = win ? 17 : 7;
                int wantStreak = win ? 0 : 3;
                int wantMatchWon = win ? 1 : 0;
                Ok(settled, tag + " ★ 放行：驱动收局真调旧 ApplyMatchResult ⇒ RankedSettled=true（实得 " + settled + "）");
                Ok(sc.MatchWon == wantMatchWon && sc.DeltaKnown && !sc.Suspicious && sc.PointsBefore == 10 && sc.PointsAfter == wantPoints && sc.LossStreak == wantStreak,
                   tag + " ★ 旧公式原样返回：MatchWon=" + wantMatchWon + " · Points 10→" + wantPoints + " · 注入 delta " + (win ? "+7" : "-3") + " · LossStreak→" + wantStreak + "（实得 MatchWon=" + sc.MatchWon + " DeltaKnown=" + sc.DeltaKnown + " Suspicious=" + sc.Suspicious + " before=" + sc.PointsBefore + " after=" + sc.PointsAfter + " streak=" + sc.LossStreak + "）");
                Ok(after.Points == wantPoints && after.LossStreak == wantStreak && after.Season == 3 && after.Last == 2 && after.Tier == 1 && after.IsRanked,
                   tag + " ★ 旧字段落账：Points/LossStreak 更新为 " + wantPoints + "/" + wantStreak + "，Season/LastPlayed/SavedTier/IsRanked 原样（实得 " + after + "）");
                string raw1 = Raw();
                RankedData.ReloadForTest();
                var back = SnapOld();
                Ok(raw1 != raw0 && back.Points == wantPoints && back.LossStreak == wantStreak && back.Season == 3 && back.Last == 2 && back.Tier == 1 && back.IsRanked,
                   tag + " ★ 放行时旧账照旧落盘：PlayerSeason 临时原始档有变且 ReloadForTest 读回同一组值（raw " + raw0.Length + "→" + raw1.Length + " 字节 · 读回 " + back + "）");
            }
            else
            {
                Ok(!settled, tag + " ★ 拒绝：驱动收局没有调旧 ApplyMatchResult ⇒ RankedSettled 仍 false（实得 " + settled + "）");
                Ok(sc.MatchWon == 0 && sc.LossStreak == 0 && !sc.DeltaKnown && !sc.Suspicious && sc.PointsBefore == 0 && sc.PointsAfter == 0,
                   tag + " 拒绝时 RankedScore 仍是 default（MatchWon=" + sc.MatchWon + " LossStreak=" + sc.LossStreak + " DeltaKnown=" + sc.DeltaKnown + " before=" + sc.PointsBefore + " after=" + sc.PointsAfter + "）");
                Ok(SameOld(before, after), tag + " ★ 旧字段整组逐字段不动：LossStreak 仍 " + after.LossStreak + "、Points 仍 " + after.Points + "、Season/LastPlayed/SavedTier/IsRanked 原样（before " + before + " → after " + after + "）");
                Ok(Raw() == raw0, tag + " ★ 拒绝时不落盘：PlayerSeason 临时原始档逐字节未变（" + raw0.Length + " 字节）");
            }
        }
        finally
        {
            if (drv != null) { try { drv.AttachNet(null); } catch { } }
            try { UnityEngine.Object.DestroyImmediate(go); } catch { }
        }
    }
}
