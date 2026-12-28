// B463_WP_R01_Assert.cs — 会话463 · WP-R01：联机真人局「后续己方回合不重置回合时钟」修复的 Editor 断言。
//
// 入口（主对话实跑；本施工代理**只做了 Roslyn typecheck**，未跑 Unity/Player/真双实例）：
//     Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B463_WP_R01_Assert.Run -logFile <日志>
//   日志筛 `[B463-R01] `；末行 `=== B463_WP_R01 合计：162 通过 / 0 失败 ===`，失败数必须为 0；批处理下失败会以 exit code 1 退出。
//   ⚠️ 本文件**没有**接进 `BattleScene.RunCore`（不在本代理白名单内）；直接 `-executeMethod` 单独跑。
//
// ============================ 被测（产品） ============================
//   · `Battle/BattleDriver.cs`：`ApplyLoggedAction` 的 `NetApply.EndsTurn(m)` 支 → 私有 `AfterNetEndsTurnApplied()`：
//       联机活局（`_net != null ∧ !_logReplaying ∧ !_replaySession ∧ Ctx != null ∧ !Ctx.IsOver ∧ Ctx.Active == _me`）
//       ⇒ `ResetClock()`（满额起表 + StartTurn 音效 + 「你的回合」抬头 + 1.5 s hold，全在 ResetClock 里，只一次）；
//       其余档（回放 / 重连重放 / 单机 / 未轮到我 / 已结束）⇒ 保持改前行为，只调 `ShowYourTurnHeadsUp()`（不碰时钟、不播 StartTurn）。
//   · `ResetClock()` / `ShowYourTurnHeadsUp()` 本体**未改**（只在 ResetClock 上方加了 helper、改了 doc）。
//
// ============================ 两类断言 ============================
//   S 源码结构（只读 BattleDriver.cs 文本，去注释后正则）：钉接线 —— ApplyLoggedAction 只经 helper；helper 的闸与两分支；
//     ResetClock 的复位字段与 myTurnNow 单一闸；ShowYourTurnHeadsUp 自己的三闸；EndPlayerTurn 仍重算缩时标志。
//     ⚠️ 这一组是**结构护栏**，证明不了运行期；运行期见下面各节。
//   P/H/G/T/R/N 运行期（真 `BattleDriver` + 真 `RuleCore` 引擎状态；裸 GameObject，无 HUD/棋盘/相机）：
//     · P：`ShouldReduceNextTurn` 真值表。
//     · H：主机（座位 0、先手）3 次「对面结束回合 → 再轮到我方」；G：客机（座位 1、后手）第一次轮到自己 + 3 次回到己方。
//       每转一圈都先走表消耗时间、再种满旧残值（催时/无行动锁存/动作数/CardsPlayed/残留倒计时），断言：
//       ClockLeft 回满 60 s、ClockCountingDown=false、HurrySaidThisTurn=false、NoActionsLatched=false、
//       ActionsThisTurnForTest==0、CardsPlayedThisTurn==0、StartTurn 恰好 +1、TurnHeadsUpHolds 恰好 +1、新表按 1× 走。
//     · T：联机真人局超时到 0（总时长 → 15 s 倒计时 → 0）后下一己方回合仍起表；且 0 动作超时 ⇒ 10 s 缩时；
//       对照：有动作超时 ⇒ 不缩时 ⇒ 60 s。主机、客机各跑一遍。
//     · R：`_logReplaying=true`（PlayReplay 与 NetReplay 重连重放都用它）与 `_replaySession=true` ⇒ 残值不动、锁存/计数不清、
//       不播 StartTurn、只保留既有抬头（hold +1）；两个闸都关掉后同一台驱动同一残值 ⇒ 活局复位回来（对照，灭自证）。
//     · N：单机（`_net==null`）· 联机但未轮到我 · 已结束（`Ctx.Winner!=0`）⇒ 不改时钟、不播 StartTurn。
//
// ============================ 夹具怎么模拟联机（如实写明边界） ============================
//   · `BattleDriver` 是活的；`drv.AttachNet(new NetBattle())` 只让 `_net != null`（⇒ `OpponentIsAi == false`，真人局），
//     **不建 socket、不跑 NetBattle.Tick**。
//   · 引擎换边用产品同一份 `NetApply.Apply(ctx, MsgAction{EndTurn}, seat)`（内部 = RuleCore.EndTurn + BeginTurn）；这等价于
//     `ApplyLoggedAction` 在 `NetApply.Apply` 之后那一刻的引擎状态。
//   · 随后经反射调用**产品那一个** `AfterNetEndsTurnApplied()` —— 即 `ApplyLoggedAction` 的 EndsTurn 支唯一动作。
//     ⛔ 不直接调 `ApplyLoggedAction` 的原因：裸驱动没有 `interaction` / 棋盘 / 相机，它在引擎落地之后的 `RefreshAll()`
//     → `SyncHand()` → `interaction.SetCards` 会空引用（本仓既有记录：裸驱动走不完表现层）。⇒ 本件**不验**表现层
//     RefreshAll/UpdateHud，也**不验**真 socket 的 NetBattle.Dispatch → ApplyLoggedAction 整链；那两条归真双实例/Player 实跑。
//   · 「本机结束回合」在真实产品里走 `EndPlayerTurn`（会 `StopClockVisuals` 并把 `_reducedNextTurn` 算出来）。裸驱动同样
//     跑不了它的 `RefreshAll` ⇒ 夹具按它的同一行语义模拟：只把引擎交出去、`_clockLeft` 原样残留、视觉倒计时由夹具清；
//     缩时标志用产品静态判据 `ShouldReduceNextTurn(...)` 现算再 `SetReducedNextTurnForTest(...)`（= EndPlayerTurn 算出的那个值）。
//   · 反射读写的私有字段只有：`_logReplaying`（无测试口）· `_clockLeft` / `_clockInCountdown` / `_hurrySaidThisTurn` /
//     `_noActionsUiShown` / `_cardsPlayedThisTurn`（后五个用来种「上一回残留」或造归零态；读口全走产品公开 ForTest 属性）。
//   · ⚠️ 未验 / 已知不在本件：真 socket 两端的 NetBattle.Dispatch 入口（主机 Action / 客机 Applied·preApplied）整链、
//     真 `EndPlayerTurn`（含 RefreshAll / StopClockVisuals）、StartTurn 实际出声、HUD 文案与 1.5 s 表现、重连后的首回合时钟。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using CardPresentation;
using CardPresentation.Net;
using RuleEngine;
using UnityEditor;
using UnityEngine;

public static class B463_WP_R01_Assert
{
    const string P = "[B463-R01] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "✓ " + msg); }
        else { Fail++; Debug.LogError(P + "✗ " + msg); }
    }

    static void Near(float got, float want, float tol, string msg)
    {
        Ok(Mathf.Abs(got - want) <= tol, msg + $"（实得 {got:F3} / 期望 {want:F1} ±{tol}）");
    }

    static void RunSafe(string name, Action body)
    {
        try { body(); }
        catch (Exception e)
        {
            Ok(false, name + " 抛出异常（本组后面的断言没跑到，⛔ 不算通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话463 · WP-R01：联机真人局后续己方回合时钟复位（ApplyLoggedAction → AfterNetEndsTurnApplied → ResetClock） ===");
        bool prevSfxEnabled = WarpforgeVFX.WFSoundPlayer.Enabled;
        WarpforgeVFX.WFSoundPlayer.Enabled = false;      // 批处理只计数不发声（同 BattleScene.Run）；BattleSfx.Played / LastField 照旧记账
        try
        {
            RunSafe("S 源码结构与接线", SectionSource);
            RunSafe("P ShouldReduceNextTurn 判据", SectionReducePredicate);
            RunSafe("H 主机（座位0）多来回", SectionHostRoundTrips);
            RunSafe("G 客机（座位1）多来回", SectionGuestRoundTrips);
            RunSafe("T 联机超时到 0 / 缩时 10 s", SectionTimeout);
            RunSafe("R 回放 / 重连重放闸", SectionReplayGate);
            RunSafe("N 非活局 / 非我方 / 已结束 负例", SectionNegativeGates);
        }
        finally
        {
            _pool = null;
            WarpforgeVFX.WFSoundPlayer.Enabled = prevSfxEnabled;
        }
        Debug.Log(P + "=== B463_WP_R01 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
        if (Application.isBatchMode) EditorApplication.Exit(Fail == 0 ? 0 : 1);
    }

    // ==================================================================
    //  夹具 / 工具
    // ==================================================================
    static List<CardDef> _pool;

    static List<CardDef> Pool()
    {
        if (_pool == null) _pool = CardDatabase.Load();
        return _pool;
    }

    sealed class Rig : IDisposable
    {
        public GameObject go;
        public BattleDriver drv;
        public void Dispose()
        {
            if (drv != null) { try { drv.AttachNet(null); } catch { } }
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static List<CardDef> Shuffle(List<CardDef> src, int seed)
    {
        var l = new List<CardDef>(src);
        var r = new System.Random(seed);
        for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        return l;
    }

    /// <summary>建一台活的 `BattleDriver` + 一局真引擎状态（Skirmish 无电脑 ⇒ matchType 200 ⇒ 回合时长 60 s / 缩时 10 s）。</summary>
    static Rig MakeRig(List<CardDef> pool, int seed, int seat, int firstSeat, bool net)
    {
        var d0 = DeckBuilder.StarterDeck(pool, "Ultramarines", DeckBuilder.ClassicDeckSize, new System.Random(seed), unitsOnly: false);
        var d1 = DeckBuilder.StarterDeck(pool, "Goff", DeckBuilder.ClassicDeckSize, new System.Random(seed + 1), unitsOnly: false);
        var deck0 = Shuffle(d0, seed ^ 0x5111);
        var deck1 = Shuffle(d1, seed ^ 0x5222);
        var ctx = RuleCore.NewBattle(deck0, deck1, seed, cardPool: pool, openMulligan: false,
                                     vars: GameplayVariables.Classic, firstSeat: firstSeat);
        if (ctx == null) throw new Exception("RuleCore.NewBattle 返回 null");
        ctx.PlayMode = GameMode.Skirmish;
        ctx.BotSeat = -1;
        RuleCore.BeginTurn(ctx);                    // = BattleDriver.Begin 无换牌支那一拍：开第 1 回合（Turn=1、能量、起手抽牌）

        var go = new GameObject("B463_WP_R01_" + seat + (net ? "_net" : "_solo"));
        var drv = go.AddComponent<BattleDriver>();
        drv.SetMySeat(seat);
        if (net) drv.AttachNet(new NetBattle());    // _net != null ⇒ OpponentIsAi == false（真人局）；本断言不跑 socket
        drv.SetCtxForTest(ctx);                     // 产品夹具口：Ctx = ctx; ResetClock()
        drv.ApplyMatchTypeFromContextForTest();     // 走产品赋值口：Skirmish 无电脑 ⇒ matchType 200
        drv.SimulateResetClockForTest();            // matchType 落定后再拨一次：按 60 s 起算（B140_WM 同一手法）
        return new Rig { go = go, drv = drv };
    }

    static void SetField(BattleDriver d, string name, object val)
    {
        var f = typeof(BattleDriver).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (f == null) throw new MissingFieldException("BattleDriver", name);
        f.SetValue(d, val);
    }

    static void InvokeAfterNetEndsTurnApplied(BattleDriver d)
    {
        var mi = typeof(BattleDriver).GetMethod("AfterNetEndsTurnApplied", BindingFlags.Instance | BindingFlags.NonPublic);
        if (mi == null) throw new MissingMethodException("BattleDriver", "AfterNetEndsTurnApplied");
        try { mi.Invoke(d, null); }
        catch (TargetInvocationException e)
        {
            if (e.InnerException != null) throw new Exception("AfterNetEndsTurnApplied 内部抛出：" + e.InnerException.GetType().Name + ": " + e.InnerException.Message + "\n" + e.InnerException.StackTrace, e.InnerException);
            throw;
        }
    }

    /// <summary>引擎侧「某座位结束回合」（产品同一份 NetApply.Apply；EndTurn 支 = RuleCore.EndTurn + RuleCore.BeginTurn）。</summary>
    static int EngineEndTurn(BattleDriver d)
    {
        var ctx = d.Ctx;
        var m = new MsgAction { kind = (int)AiActionKind.EndTurn, actor = ctx.Active };
        return NetApply.Apply(ctx, m, d.MyIndex);
    }

    static int _lastSfxDelta;
    static bool _lastSfxWasStartTurn;
    static int _lastHoldsDelta;

    /// <summary>测一次 `AfterNetEndsTurnApplied()` 的三个可数副作用：BattleSfx 请求播放次数/最后一条、抬头 hold 增量。</summary>
    static void MeasuredHook(BattleDriver d)
    {
        int p0 = BattleSfx.Played;
        int h0 = d.TurnHeadsUpHolds;
        InvokeAfterNetEndsTurnApplied(d);
        _lastSfxDelta = BattleSfx.Played - p0;
        _lastSfxWasStartTurn = BattleSfx.LastField == BattleSfx.StartTurn;
        _lastHoldsDelta = d.TurnHeadsUpHolds - h0;
    }

    // ==================================================================
    //  S · 源码结构（去注释后的代码文本；只钉接线与单一闸，不替代运行期）
    // ==================================================================
    static string Collapse(string s) { return Regex.Replace(s ?? "", @"\s+", " ").Trim(); }

    static int CountOf(string s, string sub)
    {
        int n = 0, p = 0;
        while (s != null && sub != null && sub.Length > 0)
        {
            int i = s.IndexOf(sub, p, StringComparison.Ordinal);
            if (i < 0) break;
            n++; p = i + sub.Length;
        }
        return n;
    }

    /// <summary>把注释 / 字符串 / 字符字面量的内容替换成空格（**长度与换行不变**，下标仍对得上原文）。
    /// 只为让下面「方法体花括号配对」和「正则只看代码」不被注释里的花括号 / 同名单词干扰。</summary>
    static string MaskCode(string s)
    {
        if (string.IsNullOrEmpty(s)) return s ?? "";
        var a = s.ToCharArray();
        int n = a.Length, i = 0;
        while (i < n)
        {
            char c = a[i];
            if (c == '/' && i + 1 < n && a[i + 1] == '/')
            {
                while (i < n && a[i] != '\n') { if (a[i] != '\r') a[i] = ' '; i++; }
                continue;
            }
            if (c == '/' && i + 1 < n && a[i + 1] == '*')
            {
                while (i < n && !(a[i] == '*' && i + 1 < n && a[i + 1] == '/'))
                {
                    if (a[i] != '\n' && a[i] != '\r') a[i] = ' ';
                    i++;
                }
                if (i < n) { a[i] = ' '; if (i + 1 < n) a[i + 1] = ' '; i += 2; }
                continue;
            }
            if (c == '@' && i + 1 < n && a[i + 1] == '"')
            {
                a[i] = ' '; a[i + 1] = ' '; i += 2;
                while (i < n)
                {
                    if (a[i] == '"')
                    {
                        if (i + 1 < n && a[i + 1] == '"') { a[i] = ' '; a[i + 1] = ' '; i += 2; continue; }
                        a[i] = ' '; i++; break;
                    }
                    if (a[i] != '\n' && a[i] != '\r') a[i] = ' ';
                    i++;
                }
                continue;
            }
            if (c == '"' || c == '\'')
            {
                char q = c; a[i] = ' '; i++;
                while (i < n)
                {
                    if (a[i] == '\\' && i + 1 < n)
                    {
                        a[i] = ' ';
                        if (a[i + 1] != '\n' && a[i + 1] != '\r') a[i + 1] = ' ';
                        i += 2; continue;
                    }
                    char d = a[i];
                    if (d != '\n' && d != '\r') a[i] = ' ';
                    i++;
                    if (d == q) break;
                }
                continue;
            }
            i++;
        }
        return new string(a);
    }

    /// <summary>按去注释/字符串后的同长度副本配花括号，从**原文**切出方法体（含外层 `{}`）。找不到 ⇒ null。</summary>
    static string MethodBody(string original, string masked, string signature)
    {
        int sig = masked.IndexOf(signature, StringComparison.Ordinal);
        if (sig < 0) return null;
        int open = masked.IndexOf('{', sig + signature.Length);
        if (open < 0) return null;
        int depth = 0;
        for (int i = open; i < masked.Length; i++)
        {
            if (masked[i] == '{') depth++;
            else if (masked[i] == '}')
            {
                depth--;
                if (depth == 0) return original.Substring(open, i - open + 1);
            }
        }
        return null;
    }

    static void SectionSource()
    {
        const string Rel = "CardPresentation/Battle/BattleDriver.cs";
        string path = System.IO.Path.Combine(Application.dataPath, Rel);
        Ok(System.IO.File.Exists(path), "S0 前提：源码读得到 " + path);
        if (!System.IO.File.Exists(path)) return;
        string src = System.IO.File.ReadAllText(path);
        string masked = MaskCode(src);

        string apply = MethodBody(src, masked, "public int ApplyLoggedAction(MsgAction m)");
        Ok(apply != null, "S1 前提：找得到 ApplyLoggedAction 方法体");
        if (apply != null)
        {
            string code = Collapse(MaskCode(apply));
            Ok(Regex.IsMatch(code, @"if \(NetApply\.EndsTurn\(m\)\) AfterNetEndsTurnApplied\(\);"),
               "S2 ★ ApplyLoggedAction 的 `if (NetApply.EndsTurn(m))` 支只调 `AfterNetEndsTurnApplied();`（权威流 EndTurn 之后唯一的时钟/抬头入口）｜🧨 改回直接 ShowYourTurnHeadsUp() ⇒ 红");
            Ok(!code.Contains("ShowYourTurnHeadsUp("),
               "S3 ★ ApplyLoggedAction 方法体内不再直接调 ShowYourTurnHeadsUp()（联机活局由 ResetClock 调一次；回放/重连由 helper 的 else 调一次）⇒ 不双触发");
            Ok(CountOf(code, "ResetClock()") == 2,
               $"S4 ★ ApplyLoggedAction 里 ResetClock() 仍只有既有两处 MulliganDone 路径（:380/:453 附近；实得 {CountOf(code, "ResetClock()")} 处）—— EndsTurn 支不内联、统一走 helper");
        }

        string helper = MethodBody(src, masked, "void AfterNetEndsTurnApplied()");
        Ok(helper != null, "S5 前提：找得到 AfterNetEndsTurnApplied 方法体（ApplyLoggedAction → 它）");
        if (helper != null)
        {
            string code = Collapse(MaskCode(helper));
            Ok(Regex.IsMatch(code, @"if \(_net != null && !_logReplaying && !_replaySession && Ctx != null && !Ctx\.IsOver && Ctx\.Active == _me\) ResetClock\(\); else ShowYourTurnHeadsUp\(\);"),
               "S6 ★ helper 闸：_net≠null ∧ !_logReplaying ∧ !_replaySession ∧ Ctx≠null ∧ !IsOver ∧ Active==_me ⇒ ResetClock()；否则（回放/重连重放/单机/非我方/已结束）只 ShowYourTurnHeadsUp()");
            Ok(CountOf(code, "ResetClock()") == 1 && CountOf(code, "ShowYourTurnHeadsUp()") == 1,
               $"S7 ★ helper 内 ResetClock() 与 ShowYourTurnHeadsUp() 各只出现 1 次（实得 {CountOf(code, "ResetClock()")}/{CountOf(code, "ShowYourTurnHeadsUp()")}）⇒ 两分支互斥；活局那一支只由 ResetClock 调抬头一次");
            Ok(code.Contains("_aiTimer = NextAiFirstActionDelay(); _aiSteps = 0; _aiRejected.Clear();"),
               "S8 ★ helper 保留原 EndsTurn 支的 AI 计时/步数/排除名单复位（提取方法不丢原有副作用）");
        }

        string reset = MethodBody(src, masked, "void ResetClock()");
        Ok(reset != null, "S9 前提：找得到 ResetClock 方法体");
        if (reset != null)
        {
            string code = Collapse(MaskCode(reset));
            bool state = code.Contains("_clockLeft = ClockSuppressedForThisMatch ? 0f : TurnSecondsForThisMatch;")
                      && code.Contains("_clockInCountdown = false;")
                      && code.Contains("_hurrySaidThisTurn = false;")
                      && code.Contains("_noActionsUiShown = false;")
                      && code.Contains("ResetTurnActionCounter();")
                      && code.Contains("_cardsPlayedThisTurn = 0;");
            Ok(state, "S10 ★ ResetClock 仍复位：表满额（含缩时 TurnSecondsForThisMatch）/ 倒计时 / 催时锁存 / 无行动锁存 / 动作计数 / CardsPlayed");
            bool gate = code.Contains("bool myTurnNow = Ctx != null && !Ctx.IsOver && Ctx.Active == _me;")
                     && code.Contains("if (myTurnNow) BattleSfx.Play(BattleSfx.StartTurn);")
                     && code.Contains("if (myTurnNow) ShowYourTurnHeadsUp();");
            Ok(gate, "S11 ★ ResetClock 的 StartTurn 与抬头共用同一道闸 myTurnNow（轮到我方且未结束）；活局走 helper → ResetClock 时两者各播一次");
            Ok(CountOf(code, "ShowYourTurnHeadsUp()") == 1 && CountOf(code, "BattleSfx.Play(BattleSfx.StartTurn)") == 1,
               $"S12 ★ ResetClock 内 ShowYourTurnHeadsUp() / BattleSfx.Play(StartTurn) 各恰好 1 次（实得 {CountOf(code, "ShowYourTurnHeadsUp()")}/{CountOf(code, "BattleSfx.Play(BattleSfx.StartTurn)")}）");
        }

        string heads = MethodBody(src, masked, "void ShowYourTurnHeadsUp()");
        Ok(heads != null, "S13 前提：找得到 ShowYourTurnHeadsUp 方法体");
        if (heads != null)
        {
            string code = Collapse(MaskCode(heads));
            Ok(code.Contains("if (Ctx == null || Ctx.IsOver || Ctx.Active != _me) return;"),
               "S14 ★ ShowYourTurnHeadsUp 自己的三道闸仍在（Ctx==null ∨ IsOver ∨ Active≠_me ⇒ return）；回放/重连/非我方经 helper 的 else 调它也不会越闸抬头");
        }

        string endTurn = MethodBody(src, masked, "void EndPlayerTurn(bool fromUi = false, bool timeOut = false)");
        bool red = endTurn != null && Collapse(MaskCode(endTurn)).Contains("_reducedNextTurn = ShouldReduceNextTurn(timeOut, Ctx.Active == _me, _opponentIsAiForTest ?? OpponentIsAi, TurnActionCounter);");
        Ok(red, "S15 ★ EndPlayerTurn 仍在本机交回合时按原版四条重算 _reducedNextTurn（timeOut ∧ 我方回合 ∧ 非AI ∧ 动作数=0）；联机 _net≠null ⇒ OpponentIsAi=false");
    }

    // ==================================================================
    //  P · ShouldReduceNextTurn 真值表（缩时的四条原版判据）
    // ==================================================================
    static void SectionReducePredicate()
    {
        Ok(BattleDriver.ShouldReduceNextTurn(true, true, false, 0), "P1 超时 ∧ 我方回合 ∧ 对手是真人(againstAi=false) ∧ 动作数 0 ⇒ 缩时 = true");
        Ok(!BattleDriver.ShouldReduceNextTurn(true, true, false, 1), "P2 本回合有 1 个动作 ⇒ 不缩时");
        Ok(!BattleDriver.ShouldReduceNextTurn(true, true, true, 0), "P3 对手是 AI（againstAi=true）⇒ 不缩时（原版 !IsAgainstAI）");
        Ok(!BattleDriver.ShouldReduceNextTurn(false, true, false, 0), "P4 不是超时（手动结束回合）⇒ 不缩时");
        Ok(!BattleDriver.ShouldReduceNextTurn(true, false, false, 0), "P5 不是本机回合（isPlayerTurn=false）⇒ 不缩时");
        Ok(!BattleDriver.ShouldReduceNextTurn(false, false, true, 3), "P6 四条全不成立 ⇒ 不缩时");
    }

    // ==================================================================
    //  H · 主机（座位 0、先手）：多次「对面结束回合 → 再轮到我方」
    // ==================================================================
    static void SectionHostRoundTrips()
    {
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "H0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;
        using (var rig = MakeRig(pool, 20261228, seat: 0, firstSeat: 0, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            Ok(d.MyIndex == 0 && ctx.Active == 0 && d.Net != null && !d.OpponentIsAiForTest && Mathf.Abs(d.TurnSecondsForThisMatch - 60f) < 0.01f,
               $"H1 前提：主机座位 0 · 先手 · 联机活局（_net≠null ⇒ OpponentIsAi={d.OpponentIsAiForTest}）· 本局时长 {d.TurnSecondsForThisMatch:F0} s（Skirmish/200）");
            Near(d.ClockLeft, 60f, 0.01f, "H2 第一回合（开场 ResetClock）表满额 60 s");
            int returns = 3;
            for (int r = 1; r <= returns; r++)
            {
                // ⚠️ 起点不能写死 60：r=2、3 轮开始前，**上一轮的 H12 自检**已经合法推掉了 1 s（60→59，表没有 ResetClock）。
                //    ResetClock 给的满额 60 由每一轮的 H8 断言；这里从**本拍实读的起点**扣 used ⇒ 残值 45/41/38。
                float startClock = d.ClockLeft;
                float used = 12f + r * 3f;                 // 15 / 18 / 21 s（残值 45 / 41 / 38，都 > 催时阈值 35 ⇒ TickClock 不触发语音）
                float residual = startClock - used;
                d.TickClockForTest(used);
                Near(d.ClockLeft, residual, 0.05f, $"H3.{r} 主机第 {r} 轮己方回合从 {startClock:F1} s 起走表 {used:F0} s ⇒ 剩 {residual:F0} s");
                // 种「上一回没清干净」的残值（真实 Live 里这些由上一回合遗留）
                SetField(d, "_hurrySaidThisTurn", true);
                SetField(d, "_noActionsUiShown", true);
                ctx.ThisTurnActionCounter = r + 1;
                SetField(d, "_cardsPlayedThisTurn", r + 2);
                // 本机结束回合（乐观落地）：引擎换边 → 主机侧没有 ResetClock，_clockLeft 原样残留
                int c1 = EngineEndTurn(d);
                Ok(c1 == RuleCodes.OK && ctx.Active == 1, $"H4.{r} 主机结束回合后引擎换边到客机（code={RuleCodes.Describe(c1)} · Active={ctx.Active}）");
                Ok(d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == r + 1 && d.CardsPlayedThisTurn == r + 2,
                   $"H5.{r} 对手回合期间主机侧旧锁存/计数原样留着（不是提前清零）｜实得 hurry={d.HurrySaidThisTurn} noActions={d.NoActionsLatched} actions={d.ActionsThisTurnForTest} cards={d.CardsPlayedThisTurn}");
                Near(d.ClockLeft, residual, 0.05f, $"H6.{r} 对手回合期间主机表不走、残值 {residual:F0} s 未被动过");
                // 客机结束回合 → 权威流落回主机
                int c2 = EngineEndTurn(d);
                Ok(c2 == RuleCodes.OK && ctx.Active == 0, $"H7.{r} 客机结束回合落地后轮到主机（code={RuleCodes.Describe(c2)} · Active={ctx.Active} · Turn={ctx.Turn}）");
                SetField(d, "_clockInCountdown", true);     // 压力：进 ResetClock 前带一个残留倒计时标志（必须被清）
                MeasuredHook(d);                            // = ApplyLoggedAction 的 EndsTurn 支 → AfterNetEndsTurnApplied()
                Near(d.ClockLeft, 60f, 0.01f, $"★ H8.{r} 主机第 {r} 次回到己方回合：ClockLeft 回满 60 s");
                Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
                   $"★ H9.{r} 同一拍全复位：CountingDown=false / Hurry=false / NoActions=false / 动作计数=0 / CardsPlayed=0（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
                Ok(_lastSfxDelta == 1 && _lastSfxWasStartTurn,
                   $"★ H10.{r} StartTurn 音效恰好请求 1 次（实得 +{_lastSfxDelta} 次；最后一条 = {BattleSfx.LastField ?? "（无）"}）");
                Ok(_lastHoldsDelta == 1,
                   $"★ H11.{r} 「你的回合」抬头只触发 1 次（TurnHeadsUpHolds +{_lastHoldsDelta}；ResetClock 内一次，EndsTurn 支不再另调）");
                float before = d.ClockLeft;
                d.TickClockForTest(1f);
                Near(d.ClockLeft, before - 1f, 0.02f, $"H12.{r} 新回合表真的会走且是 1×（推 1 s：{before:F0} → {d.ClockLeft:F2} s；锁存没残留成 4×）");
            }
        }
    }

    // ==================================================================
    //  G · 客机（座位 1、后手）：第一次轮到自己 + 多次「主机结束回合 → 再轮到我方」
    // ==================================================================
    static void SectionGuestRoundTrips()
    {
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "G0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;
        using (var rig = MakeRig(pool, 20261229, seat: 1, firstSeat: 0, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            Ok(d.MyIndex == 1 && ctx.Active == 0 && d.Net != null && !d.OpponentIsAiForTest && Mathf.Abs(d.TurnSecondsForThisMatch - 60f) < 0.01f,
               $"G1 前提：客机座位 1 · 主机先手（Active={ctx.Active}）· 联机活局（OpponentIsAi={d.OpponentIsAiForTest}）· 时长 {d.TurnSecondsForThisMatch:F0} s");
            Ok(d.TurnHeadsUpHolds == 0, "G2 前提：开局不是客机回合 ⇒ 一次抬头 hold 都没有（实得 " + d.TurnHeadsUpHolds + "）");
            Near(d.ClockLeft, 60f, 0.01f, "G3 夹具初值：客机开局 _clockLeft 由 ResetClock 置 60（虽不是它的回合）");
            // 主机（先手）结束第 1 回合 → 客机第一次轮到自己（旧代码只补抬头：无 StartTurn、不 ResetClock）
            int c0 = EngineEndTurn(d);
            Ok(c0 == RuleCodes.OK && ctx.Active == 1, $"G4 主机结束第 1 回合落地 ⇒ 轮到客机（code={RuleCodes.Describe(c0)} · Active={ctx.Active}）");
            MeasuredHook(d);
            Near(d.ClockLeft, 60f, 0.01f, "★ G5 客机第一次轮到自己：走 ResetClock ⇒ ClockLeft = 60 s");
            Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
               $"★ G6 第一回合状态干净：CountingDown/Hurry/NoActions/动作计数/CardsPlayed 实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}");
            Ok(_lastSfxDelta == 1 && _lastSfxWasStartTurn, $"★ G7 客机第一次轮到自己：StartTurn 恰好 1 次（旧代码 0 次）｜实得 +{_lastSfxDelta} · {BattleSfx.LastField ?? "（无）"}");
            Ok(_lastHoldsDelta == 1, $"★ G8 客机第一次轮到自己：抬头 hold 恰好 1 次（不双触发）｜实得 +{_lastHoldsDelta}");
            int returns = 3;
            for (int r = 1; r <= returns; r++)
            {
                // ⚠️ 起点不能写死 60：r=2、3 轮开始前，**上一轮的 G18 自检**已经合法推掉了 1 s（60→59）。
                //    ResetClock 给的满额 60 由每一轮的 G14 断言；这里从**本拍实读的起点**扣 used ⇒ 残值 41/38/36。
                float startClock = d.ClockLeft;
                float used = 17f + 2f * r;                 // 19 / 21 / 23 s（残值 41 / 38 / 36，都 > 35）
                float residual = startClock - used;
                d.TickClockForTest(used);
                Near(d.ClockLeft, residual, 0.05f, $"G9.{r} 客机第 {r} 轮己方回合从 {startClock:F1} s 起走表 {used:F0} s ⇒ 剩 {residual:F0} s");
                SetField(d, "_hurrySaidThisTurn", true);
                SetField(d, "_noActionsUiShown", true);
                ctx.ThisTurnActionCounter = r + 1;
                SetField(d, "_cardsPlayedThisTurn", r + 2);
                int c1 = EngineEndTurn(d);
                Ok(c1 == RuleCodes.OK && ctx.Active == 0, $"G10.{r} 客机结束回合后引擎换边到主机（code={RuleCodes.Describe(c1)} · Active={ctx.Active}）");
                Ok(d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == r + 1 && d.CardsPlayedThisTurn == r + 2,
                   $"G11.{r} 主机回合期间客机侧旧锁存/计数原样留着｜实得 hurry={d.HurrySaidThisTurn} noActions={d.NoActionsLatched} actions={d.ActionsThisTurnForTest} cards={d.CardsPlayedThisTurn}");
                Near(d.ClockLeft, residual, 0.05f, $"G12.{r} 主机回合期间客机表不走、残值 {residual:F0} s 未被动过");
                int c2 = EngineEndTurn(d);
                Ok(c2 == RuleCodes.OK && ctx.Active == 1, $"G13.{r} 主机结束回合落地后轮到客机（code={RuleCodes.Describe(c2)} · Active={ctx.Active} · Turn={ctx.Turn}）");
                SetField(d, "_clockInCountdown", true);     // 压力：进 ResetClock 前带一个残留倒计时标志
                MeasuredHook(d);
                Near(d.ClockLeft, 60f, 0.01f, $"★ G14.{r} 客机第 {r} 次回到己方回合：ClockLeft 回满 60 s");
                Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
                   $"★ G15.{r} 同一拍全复位：CountingDown=false / Hurry=false / NoActions=false / 动作计数=0 / CardsPlayed=0（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
                Ok(_lastSfxDelta == 1 && _lastSfxWasStartTurn,
                   $"★ G16.{r} StartTurn 音效恰好请求 1 次（实得 +{_lastSfxDelta} 次；最后一条 = {BattleSfx.LastField ?? "（无）"}）");
                Ok(_lastHoldsDelta == 1,
                   $"★ G17.{r} 抬头 hold 恰好 1 次（实得 +{_lastHoldsDelta}；ResetClock 内一次，EndsTurn 支不再另调）");
                float before = d.ClockLeft;
                d.TickClockForTest(1f);
                Near(d.ClockLeft, before - 1f, 0.02f, $"G18.{r} 新回合表真的会走且是 1×（推 1 s：{before:F0} → {d.ClockLeft:F2} s）");
            }
        }
    }

    // ==================================================================
    //  T · 联机真人局：超时到 0 后下一己方回合仍起表；0 动作超时 ⇒ 下一回合 10 s；有动作超时 ⇒ 不缩时 ⇒ 60 s
    // ==================================================================
    static void SectionTimeout()
    {
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "T0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;
        TimeoutScenario(pool, seat: 0, firstSeat: 0, seed: 20261230, tag: "T-HOST");
        TimeoutScenario(pool, seat: 1, firstSeat: 0, seed: 20261231, tag: "T-GUEST");
    }

    static void TimeoutScenario(List<CardDef> pool, int seat, int firstSeat, int seed, string tag)
    {
        using (var rig = MakeRig(pool, seed, seat, firstSeat, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            if (ctx.Active != seat)
            {
                // 后手：先让先手方把第 1 回合交出来，进入本机自己的回合（同一份 helper）
                int cInit = EngineEndTurn(d);
                MeasuredHook(d);
                Ok(cInit == RuleCodes.OK && ctx.Active == seat, $"{tag}0 夹具：先手方结束第 1 回合 ⇒ 轮到本机（Active={ctx.Active}）");
            }
            Ok(d.Net != null && !d.OpponentIsAiForTest && ctx.Active == seat && Mathf.Abs(d.ClockLeft - 60f) < 0.01f && !d.ReducedNextTurnForTest,
               $"{tag}1 前提：联机真人局（OpponentIsAi={d.OpponentIsAiForTest}）· 本机回合 · 表满 60 s · 缩时标志初始 false");

            // ---- A · 超时且本回合 0 动作 ⇒ 下一己方回合 10 s ----
            d.TickClockForTest(60f);                       // 60 → 0 ⇒ 转入 15 s 倒计时（不把倒计时走完，避免裸驱动跑 EndPlayerTurn 的表现层）
            Ok(d.ClockCountingDown, $"{tag}2 总时长走满 60 s ⇒ 进入超时后的倒计时段（ClockCountingDown=true）");
            Near(d.ClockLeft, 15f, 0.01f, $"{tag}3 倒计时从 15 s 起（CountdownSecondsForThisMatch）");
            Ok(d.HurrySaidThisTurn, $"{tag}4 已越过 35 s 催时阈值 ⇒ hurry 锁存已置位（这个残值下一回合必须被清）");
            SetField(d, "_clockLeft", 0f);
            Ok(d.ClockLeft <= 0f && d.ClockCountingDown, $"{tag}5 夹具：倒计时走到 0（_clockLeft=0；未调 EndPlayerTurn，表现层不参与）");
            bool reducedA = BattleDriver.ShouldReduceNextTurn(true, ctx.Active == seat, d.OpponentIsAiForTest, d.ActionsThisTurnForTest);
            Ok(reducedA, $"{tag}6 生产判据 ShouldReduceNextTurn(超时=true, 是我方回合=true, 对手是AI=false, 本回合动作={d.ActionsThisTurnForTest}) ⇒ true");
            d.SetReducedNextTurnForTest(reducedA);         // = EndPlayerTurn :16798 那一行按生产判据算出来的结果
            int cA1 = EngineEndTurn(d);
            Ok(cA1 == RuleCodes.OK && ctx.Active == 1 - seat, $"{tag}7 超时交回合落地：引擎换边到对手（code={RuleCodes.Describe(cA1)} · Active={ctx.Active}）");
            SetField(d, "_clockInCountdown", false);       // = EndPlayerTurn 末尾 StopClockVisuals 清的视觉标志（不清 _clockLeft，此刻停在 0）
            Ok(d.ClockLeft <= 0f && d.ReducedNextTurnForTest && !d.ClockCountingDown,
               $"{tag}8 对手回合期间：表停在 0、缩时标志挂起、倒计时视觉已收（模拟 StopClockVisuals；旧代码此后整局不再计时）");
            int cA2 = EngineEndTurn(d);
            Ok(cA2 == RuleCodes.OK && ctx.Active == seat, $"{tag}9 对手结束回合落地 ⇒ 又一次轮到本机（code={RuleCodes.Describe(cA2)} · Active={ctx.Active} · Turn={ctx.Turn}）");
            SetField(d, "_clockInCountdown", true);        // 压力：进 ResetClock 前带一个残留的倒计时标志
            MeasuredHook(d);
            Near(d.ClockLeft, 10f, 0.01f, $"★ {tag}10 超时缩时：下一己方回合 ClockLeft = 10 s（不是 0、不是 60）");
            Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
               $"★ {tag}11 缩时回合状态同样全部复位（CountingDown/Hurry/NoActions/动作计数/CardsPlayed 实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 1 && _lastSfxWasStartTurn, $"★ {tag}12 超时后下一回合 StartTurn 恰好 1 次（实得 +{_lastSfxDelta} · {BattleSfx.LastField ?? "（无）"}）");
            Ok(_lastHoldsDelta == 1, $"★ {tag}13 抬头 hold 恰好 1 次（实得 +{_lastHoldsDelta}）");
            float before = d.ClockLeft;
            d.TickClockForTest(1f);
            Near(d.ClockLeft, before - 1f, 0.02f, $"★ {tag}14 曾经归零的表现在重新走表（推 1 s：{before:F0} → {d.ClockLeft:F2} s）");

            // ---- B · 对照：超时但本回合有动作 ⇒ 不缩时，下一己方回合回满 60 s ----
            ctx.ThisTurnActionCounter = 3;
            bool reducedB = BattleDriver.ShouldReduceNextTurn(true, ctx.Active == seat, d.OpponentIsAiForTest, d.ActionsThisTurnForTest);
            Ok(!reducedB, $"{tag}15 对照判据：超时但本回合动作数={d.ActionsThisTurnForTest} ⇒ ShouldReduceNextTurn=false");
            d.SetReducedNextTurnForTest(reducedB);         // = EndPlayerTurn 重算会写回 false
            int cB1 = EngineEndTurn(d); int cB2 = EngineEndTurn(d);
            Ok(cB1 == RuleCodes.OK && cB2 == RuleCodes.OK && ctx.Active == seat, $"{tag}16 对照：双方各结束一次 ⇒ 再次轮到本机（Active={ctx.Active} · Turn={ctx.Turn}）");
            MeasuredHook(d);
            Ok(Mathf.Abs(d.ClockLeft - 60f) < 0.01f && _lastSfxDelta == 1 && _lastHoldsDelta == 1,
               $"★ {tag}17 对照：不缩时 ⇒ 下一己方回合回满 60 s、StartTurn +1、抬头 +1（实得 ClockLeft={d.ClockLeft:F1} · sfx+{_lastSfxDelta} · holds+{_lastHoldsDelta}）");
        }
    }

    // ==================================================================
    //  R · 回放 / 重连重放闸：不重置时钟、不清锁存、不播 StartTurn；既有抬头保留；闸关掉后活局复位回来（对照）
    // ==================================================================
    static void SectionReplayGate()
    {
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "R0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;
        using (var rig = MakeRig(pool, 20261232, seat: 0, firstSeat: 0, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            Ok(d.Net != null && ctx.Active == d.MyIndex && d.MyIndex == 0, "R1 前提：联机活局主机 · 轮到本机");
            d.TickClockForTest(23f);
            Near(d.ClockLeft, 37f, 0.05f, "R2 夹具：先走掉 23 s ⇒ 残值 37 s");
            SetField(d, "_hurrySaidThisTurn", true);
            SetField(d, "_noActionsUiShown", true);
            ctx.ThisTurnActionCounter = 3;
            SetField(d, "_cardsPlayedThisTurn", 2);

            // (a) `_logReplaying = true`：PlayReplay（放录像）与 NetReplay（重连全量重放）两条都置它
            SetField(d, "_logReplaying", true);
            MeasuredHook(d);
            Near(d.ClockLeft, 37f, 0.01f, "★ R3 重放/重连重放（_logReplaying=true）：时钟残值 37 s 原样不动（不重置）");
            Ok(!d.ClockCountingDown && d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == 3 && d.CardsPlayedThisTurn == 2,
               $"★ R4 重放/重连重放：催时锁存 / 无行动锁存 / 动作计数 / CardsPlayed 全部不被清（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 0, $"★ R5 重放/重连重放：不播 StartTurn（BattleSfx.Played 增量 = {_lastSfxDelta}，期望 0）");
            Ok(_lastHoldsDelta == 1, $"★ R6 重放/重连重放：既有抬头行为保留（只补抬头；TurnHeadsUpHolds +{_lastHoldsDelta}，期望 +1）");
            SetField(d, "_logReplaying", false);

            // (b) `_replaySession = true`（且 _logReplaying=false）：同样不改
            d.SetReplaySessionForTest(true);
            MeasuredHook(d);
            Near(d.ClockLeft, 37f, 0.01f, "★ R7 回放会话（_replaySession=true，_logReplaying=false）：时钟残值仍 37 s 不改");
            Ok(!d.ClockCountingDown && d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == 3 && d.CardsPlayedThisTurn == 2,
               $"★ R8 回放会话：催时锁存 / 无行动锁存 / 动作计数 / CardsPlayed 全部不被清（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 0, $"★ R9 回放会话：不播 StartTurn（BattleSfx.Played 增量 = {_lastSfxDelta}，期望 0）");
            Ok(_lastHoldsDelta == 1, $"★ R10 回放会话：既有抬头行为保留（TurnHeadsUpHolds +{_lastHoldsDelta}，期望 +1）");
            d.SetReplaySessionForTest(false);

            // (c) 对照（灭自证）：两个闸都关掉 ⇒ 同一台驱动、同一残值 ⇒ 活局复位回来
            MeasuredHook(d);
            Near(d.ClockLeft, 60f, 0.01f, "★ R11 对照：两个回放闸都关掉后同一台驱动同一残值 ⇒ 活局 ResetClock 正常回满 60 s");
            Ok(!d.ClockCountingDown && !d.HurrySaidThisTurn && !d.NoActionsLatched && d.ActionsThisTurnForTest == 0 && d.CardsPlayedThisTurn == 0,
               $"★ R12 对照：催时/无行动锁存与动作计数全部被清（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 1 && _lastSfxWasStartTurn, $"★ R13 对照：StartTurn 恰好 1 次（实得 +{_lastSfxDelta} · {BattleSfx.LastField ?? "（无）"}；证明 R5/R9 的 +0 不是音效通道坏了）");
            Ok(_lastHoldsDelta == 1, $"★ R14 对照：抬头仍恰好 1 次（实得 +{_lastHoldsDelta}；不因 ResetClock 而双触发）");
        }
    }

    // ==================================================================
    //  N · 负例：单机（_net==null）· 联机但未轮到我 · 已结束（Ctx.Winner != 0）⇒ 都不 ResetClock
    // ==================================================================
    static void SectionNegativeGates()
    {
        var pool = Pool();
        Ok(pool != null && pool.Count > 100, "N0 前提：卡池装得起来（" + (pool == null ? 0 : pool.Count) + " 张）");
        if (pool == null || pool.Count <= 100) return;

        // ---- 单机（_net == null）----
        using (var rig = MakeRig(pool, 20261233, seat: 0, firstSeat: 0, net: false))
        {
            var d = rig.drv; var ctx = d.Ctx;
            Ok(d.Net == null && d.OpponentIsAiForTest && ctx.Active == 0 && d.MyIndex == 0,
               "N1 前提：单机（_net==null ⇒ OpponentIsAi=true）· Active=本机");
            d.TickClockForTest(15f);
            Near(d.ClockLeft, 45f, 0.05f, "N2 夹具：单机走表 15 s ⇒ 残值 45 s");
            SetField(d, "_hurrySaidThisTurn", true);
            SetField(d, "_noActionsUiShown", true);
            ctx.ThisTurnActionCounter = 2;
            SetField(d, "_cardsPlayedThisTurn", 1);
            MeasuredHook(d);
            Near(d.ClockLeft, 45f, 0.01f, "★ N3 单机（_net==null）：即使直接走这条支也不改时钟（残值 45 s）");
            Ok(!d.ClockCountingDown && d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == 2 && d.CardsPlayedThisTurn == 1,
               $"★ N4 单机：锁存/计数不被清（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 0, $"★ N5 单机：不播 StartTurn（增量 {_lastSfxDelta}）");
            Ok(_lastHoldsDelta == 1, $"★ N6 单机：只补抬头（既有行为；hold +{_lastHoldsDelta}）");
        }

        // ---- 联机但未轮到我（客机在主机回合）----
        using (var rig = MakeRig(pool, 20261234, seat: 1, firstSeat: 0, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            Ok(d.Net != null && ctx.Active == 0 && d.MyIndex == 1, "N7 前提：联机客机但在主机回合（Active=0 ≠ _me=1）");
            SetField(d, "_clockLeft", 33f);
            SetField(d, "_hurrySaidThisTurn", true);
            SetField(d, "_noActionsUiShown", true);
            ctx.ThisTurnActionCounter = 2;
            SetField(d, "_cardsPlayedThisTurn", 1);
            int holdsBefore = d.TurnHeadsUpHolds;
            MeasuredHook(d);
            Near(d.ClockLeft, 33f, 0.01f, "★ N8 联机但未轮到我：不改时钟（钳入的残值 33 s 原样）");
            Ok(!d.ClockCountingDown && d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == 2 && d.CardsPlayedThisTurn == 1 && d.TurnHeadsUpHolds == holdsBefore,
               $"★ N9 联机但未轮到我：锁存/计数不清、也不抬头（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn} · holds {holdsBefore}→{d.TurnHeadsUpHolds}）");
            Ok(_lastSfxDelta == 0, $"★ N10 联机但未轮到我：不播 StartTurn（增量 {_lastSfxDelta}）");
            Ok(_lastHoldsDelta == 0, $"★ N11 联机但未轮到我：hold 增量 {_lastHoldsDelta}（ShowYourTurnHeadsUp 自己按 Active≠_me 早退）");
        }

        // ---- 已结束（Ctx.Winner != 0 ⇒ IsOver）----
        using (var rig = MakeRig(pool, 20261235, seat: 0, firstSeat: 0, net: true))
        {
            var d = rig.drv; var ctx = d.Ctx;
            ctx.Winner = 1;                                 // IsOver == (Winner != 0)
            SetField(d, "_clockLeft", 44f);
            SetField(d, "_hurrySaidThisTurn", true);
            SetField(d, "_noActionsUiShown", true);
            ctx.ThisTurnActionCounter = 2;
            SetField(d, "_cardsPlayedThisTurn", 1);
            Ok(ctx.IsOver && ctx.Active == 0 && d.MyIndex == 0 && d.Net != null, "N12 前提：联机主机·Active=本机·但 Ctx.Winner=1 ⇒ IsOver=true");
            MeasuredHook(d);
            Near(d.ClockLeft, 44f, 0.01f, "★ N13 对局已结束（IsOver）：不改时钟（残值 44 s 原样）");
            Ok(!d.ClockCountingDown && d.HurrySaidThisTurn && d.NoActionsLatched && d.ActionsThisTurnForTest == 2 && d.CardsPlayedThisTurn == 1,
               $"★ N14 对局已结束：锁存/计数不被清（实得 {d.ClockCountingDown}/{d.HurrySaidThisTurn}/{d.NoActionsLatched}/{d.ActionsThisTurnForTest}/{d.CardsPlayedThisTurn}）");
            Ok(_lastSfxDelta == 0, $"★ N15 对局已结束：不播 StartTurn（增量 {_lastSfxDelta}）");
            Ok(_lastHoldsDelta == 0, $"★ N16 对局已结束：不抬头（hold 增量 {_lastHoldsDelta}；ShowYourTurnHeadsUp 自己按 IsOver 早退）");
        }
    }
}
