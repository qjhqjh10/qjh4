// B463_BG05_Assert.cs — 会话463 · BG-05：旧 `RankedData.ApplyMatchResult` 闸按模式隔离的 Editor 断言。
//
// 入口（主对话实跑；本施工代理**只做过 typecheck**，没跑 Unity/Player）：
//     Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B463_BG05_Assert.Run -logFile <日志>
//   日志筛 `[B463-BG05]`；末行 `=== B463_BG05 合计：N 通过 / M 失败 ===`，M 必须为 0。
//   ⚠️ 本文件**没有**接进 `MainMenuScene.RunCore`（不在本代理白名单内）；直接 `-executeMethod` 即可单独跑。
//
// ============================ 被测（产品） ============================
//   · `Shell/BattleLogScore.cs` 新增的旧闸判据：`LegacyRankedGate`（只读纯函数）+ `TrySettleLegacyRanked`（旧闸唯一执行口：
//     过闸才调旧 `RankedData.ApplyMatchResult`，否则返回 false、什么都不读写）。
//   · `Battle/RankedData.cs` 旧 `ApplyMatchResult` 本体**未改**（旧向量语义保留：胜⇒连败归零、负/平⇒+1、PointDelta 原样）。
//   · `Battle/BattleDriver.cs` 收局段（`ShowEndPanelAndFreezeInput`，约 :32716）改走 `TrySettleLegacyRanked`。
//   · 新 Score（`BattleLogScore.Compute` / `LocalRankedLedger` / `localClassic`/`localFast`）**未改**；B8 断言旧闸调用不动它们。
//
// ============================ 真源（期望值不是拿产品常量抄的） ============================
//   E:/warpforge/05_工具/server/server.py（原版离线假服务器，Python 正本）：
//     :7835 `r = self.state.ranked_fast if fast else self.state.ranked`（经典/小冲突两本独立账）
//     :7839-7842 `if not is_ranked:` 非排位 ⇒ 不动分、不动连胜（只回显旧值）
//     :8043 练习(520)/教程(1107) 不动分；:8051 平局 ⇒ 不计排位分；:8052 经典支 `and not _draw`；:8062 小冲突支 `and not _draw`
//   E:/warpforge/05_工具/mod/WfOfflineProbe/Server/InjectionPipeline.cs（假服务器 C# 同口径）：
//     :1334-1335 `rankedBranch = OnFastModeMatchFinished || OnRankedV2MatchFinished || OnRankedV3MatchFinished`
//     :1343/:1345 平局只记日志、`!draw` 才调 `Ranked.ApplyResult`
//   ⇒ 旧经典字段只允许：Classic + 单机 + 非回放 + IsRanked 开 + 非平局（Victory/Defeat）。
//      修前：驱动只看 `!_replaySession && _net == null && !_rankedSettled && RankedData.IsRanked` ⇒ 经典排位开关开着时
//            小冲突/练习/教程/选秀/平局都进旧 `ApplyMatchResult`（负/平把旧 LossStreak +1、胜把它清零并落盘）。
//
// ============================ 覆盖 ============================
//   G  纯函数真值表：Classic+单机+非回放+排位开+胜/负 ⇒ 允许；Classic 平局 ⇒ 拒绝；Classic 非排位（胜/负/平）⇒ 拒绝；
//      Classic 联机/回放（胜/负/平）⇒ 拒绝；其余 14 档 `GameMode`（胜/负/平，全局排位开）⇒ 全部拒绝。
//   B  生产入口行为（隔离临时 `SaveCenter.OverrideRoot` + `RankedData.OverrideDir`，finally 全还原）：
//      B1 Classic 排位负 ⇒ 真调旧 ApplyMatchResult：LossStreak 2→3、Points 10→7（注入 delta=-3）、其余旧字段不动；
//         ReloadForTest 从临时中央档读回同样值（旧落盘仍工作）。
//      B2 Classic 排位胜 ⇒ 真调旧 ApplyMatchResult：LossStreak 2→0（胜归零，旧口径未改）、Points 10→17（注入 +7）。
//      B3 Classic 排位平 ⇒ 拒绝：LossStreak 仍 2、Points 仍 10、中央档 raw 逐字节未变（假服务器平局三分支都跳过）。
//      B4 Classic 非排位（全局 IsRanked=false）胜/负/平 ⇒ 全拒绝，旧字段与 raw 不动。
//      B5 全局 IsRanked=true + 非 Classic 十四档（小冲突/两种练习/教程/选秀/回放/其它）胜/负/平 ⇒ 全拒绝，旧字段与 raw 不动。
//      B6 联机（online=true，Classic 排位开）胜/负/平 ⇒ 全拒绝，旧字段与 raw 不动。
//      B7 回放（replay=true，Classic 排位开）胜/负/平 ⇒ 全拒绝，旧字段与 raw 不动。
//      B8 上述全部调用（含 B1/B2 真正落旧账的两次）都不碰新 `localClassic/localFast` 账本（逐字段指纹仍干净初值）。
//   S  源码接线：驱动收局段含 `BattleLogScore.TrySettleLegacyRanked(Ctx.PlayMode, _net != null, _replaySession, RankedData.IsRanked, oc, out legacyScore)`；
//      驱动不再出现 `_rankedScore = RankedData.ApplyMatchResult(oc)`；两个新产品函数都在。
//
// ============================ 鉴别力（改坏哪里会红） ============================
//   · 把驱动改回旧条件（只读全局 IsRanked）⇒ B3/B5 红（旧 LossStreak 被 +1/清零、raw 被写）、S1/S2 红。
//   · 判据漏掉平局 ⇒ B3 红（旧 ApplyMatchResult 对 Draw 会把 LossStreak 2→3 并落盘）。
//   · 判据漏掉 mode==Classic ⇒ B5 红（小冲突/练习等负局把旧 LossStreak 2→3）。
//   · 判据漏掉 classicRanked ⇒ B4 红（非排位胜会清零连败 / 负会 +1）。
//   · 判据漏掉 online / replay ⇒ B6/B7 红。
//   · 为了让断言绿去改旧 ApplyMatchResult 公式/改 SaveNow ⇒ B1/B2 的值或 raw 断言红。
//   · 把旧闸接到新账本里（或误改 Compute）⇒ B8 红 / 既有 D4BattleLogScore_Assert 451 向量红。
using System;
using System.IO;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static class B463_BG05_Assert
{
    const string P = "[B463-BG05] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话463 · BG-05：旧 RankedData 排位闸按模式隔离（只读判据真值表 + 生产入口行为 + 源码接线） ===");
        RunSafe("G 判据真值表", SectionGateTable);
        RunHost();
        RunSafe("S 源码接线", SectionSource);
        Debug.Log(P + "=== B463_BG05 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    static void RunSafe(string name, Action a)
    {
        try { a(); }
        catch (Exception e) { Ok(false, name + " 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
    }

    // ====================================================================================================================
    //  G · 只读判据真值表（纯函数）
    // ====================================================================================================================
    static void SectionGateTable()
    {
        Debug.Log(P + "--- G · BattleLogScore.LegacyRankedGate 真值表（参数 = 模式 / online / replay / classicRanked / outcome） ---");
        var win = BattleLogData.Outcome.Victory;
        var lose = BattleLogData.Outcome.Defeat;
        var draw = BattleLogData.Outcome.Draw;

        // ---- 允许：只有 Classic + 单机 + 非回放 + 排位开 + 非平局 ----
        Gate(GameMode.Classic, false, false, true, win, true, "G01 Classic + 单机 + 非回放 + 排位开 + Victory ⇒ 允许（旧闸应调 ApplyMatchResult）");
        Gate(GameMode.Classic, false, false, true, lose, true, "G02 Classic + 单机 + 非回放 + 排位开 + Defeat ⇒ 允许（旧闸应调 ApplyMatchResult）");

        // ---- 拒绝：Classic 平局 ----
        Gate(GameMode.Classic, false, false, true, draw, false, "G03 Classic + 排位开 + Draw ⇒ 拒绝（假服务器：三分支平局都不计排位分/连胜）");

        // ---- 拒绝：Classic 非排位（全局 RankedData.IsRanked=false）----
        Gate(GameMode.Classic, false, false, false, win, false, "G04 Classic 非排位 + Victory ⇒ 拒绝（假服务器非排位不动分/连胜）");
        Gate(GameMode.Classic, false, false, false, lose, false, "G05 Classic 非排位 + Defeat ⇒ 拒绝");
        Gate(GameMode.Classic, false, false, false, draw, false, "G06 Classic 非排位 + Draw ⇒ 拒绝");

        // ---- 拒绝：联机 / 回放（即使 Classic + 排位开）----
        Gate(GameMode.Classic, true, false, true, win, false, "G07 Classic 联机 + 排位开 + Victory ⇒ 拒绝（服务端权威，本机不记）");
        Gate(GameMode.Classic, true, false, true, lose, false, "G08 Classic 联机 + 排位开 + Defeat ⇒ 拒绝");
        Gate(GameMode.Classic, true, false, true, draw, false, "G09 Classic 联机 + 排位开 + Draw ⇒ 拒绝");
        Gate(GameMode.Classic, false, true, true, win, false, "G10 Classic 回放 + 排位开 + Victory ⇒ 拒绝（回放不是真打）");
        Gate(GameMode.Classic, false, true, true, lose, false, "G11 Classic 回放 + 排位开 + Defeat ⇒ 拒绝");
        Gate(GameMode.Classic, false, true, true, draw, false, "G12 Classic 回放 + 排位开 + Draw ⇒ 拒绝");

        // ---- 拒绝：其余全部 GameMode（全局排位开；胜/负/平三态）----
        var outcomes = new[] { win, lose, draw };
        var outcomeNames = new[] { "Victory", "Defeat", "Draw" };
        var all = (GameMode[])Enum.GetValues(typeof(GameMode));
        int nonClassic = 0;
        for (int m = 0; m < all.Length; m++)
        {
            var mode = all[m];
            if (mode == GameMode.Classic) continue;
            nonClassic++;
            for (int k = 0; k < outcomes.Length; k++)
                Gate(mode, false, false, true, outcomes[k], false,
                     "G13 非 Classic 模式 " + mode + "（" + (int)mode + "）+ 全局排位开 + " + outcomeNames[k] + " ⇒ 拒绝（不写旧经典字段）");
        }
        Ok(nonClassic == 14 && all.Length == 15, "G14 枚举覆盖：GameMode 共 " + all.Length + " 档，其中非 Classic " + nonClassic + " 档全部测到（期望 15/14）");
    }

    static void Gate(GameMode mode, bool online, bool replay, bool ranked, BattleLogData.Outcome oc, bool want, string what)
    {
        bool got = BattleLogScore.LegacyRankedGate(mode, online, replay, ranked, oc);
        Ok(got == want, what + "｜期望 " + (want ? "允许" : "拒绝") + " 实得 " + (got ? "允许" : "拒绝"));
    }

    // ====================================================================================================================
    //  B · 生产入口行为（临时档；finally 还原宿主状态）
    // ====================================================================================================================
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

    /// <summary>给旧字段一组有辨识度的基线：Points=10 / LossStreak=2 / Season=3 / LastPlayed=2 / SavedTier=1（IsRanked 另由 Toggle 控制）。</summary>
    static void SetBaseline()
    {
        RankedData.SetPointsForTest(10);
        RankedData.SetLossStreakForTest(2);
        RankedData.SetSeasonForTest(3, 2);
        RankedData.SetSavedTierForTest(1);
    }

    /// <summary>测试注入的旧 PointDelta（⚠️ 只在临时档里；验证旧公式原样执行：胜 +7 / 负 −3）。</summary>
    static long LegacyDelta(BattleLogData.Outcome o)
    {
        if (o == BattleLogData.Outcome.Victory) return 7;
        if (o == BattleLogData.Outcome.Defeat) return -3;
        return 100;
    }

    static bool Try(GameMode mode, bool online, bool replay, bool classicRanked, BattleLogData.Outcome oc, out RankedMatchScore score)
    {
        return BattleLogScore.TrySettleLegacyRanked(mode, online, replay, classicRanked, oc, out score);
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

    static void RunHost()
    {
        // ---- 原样拍下宿主状态（只读 getter 与原行为一致）----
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

        string tmp = Path.Combine(Path.GetTempPath(), "wf_b463_bg05_" + Guid.NewGuid().ToString("N"));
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
            SectionBehavior(tmp);
        }
        catch (Exception e)
        {
            Ok(false, "B 宿主段抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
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
                    catch (Exception e) { Debug.LogWarning(P + "finally 还原 RankedData 出声：" + e.Message); }
                }
            }
            finally
            {
                RankedData.OverrideDir = oldRankedDir;
                SaveCenter.OverrideRoot = oldCenterRoot;
                RestoreMirror(SaveKeys.PlayerSeason, oldMirror);
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception e) { Debug.LogWarning(P + "清理临时目录出声：" + e.Message); }
                Debug.Log(P + "finally：OverrideDir/SaveCenter.OverrideRoot/PlayerSeason 镜像登记/RankedData(旧字段+两份新账本+开关+PointDelta) 已还原，临时目录已清。");
            }
        }
    }

    static void SectionBehavior(string tmp)
    {
        Debug.Log(P + "--- B · 旧闸生产入口 BattleLogScore.TrySettleLegacyRanked → 旧 RankedData 字段（临时档 " + tmp + "） ---");
        var win = BattleLogData.Outcome.Victory;
        var lose = BattleLogData.Outcome.Defeat;
        var draw = BattleLogData.Outcome.Draw;
        var three = new[] { win, lose, draw };
        var threeNames = new[] { "Victory", "Defeat", "Draw" };

        RankedData.ToggleRankedMode(true);
        Ok(RankedData.IsRanked, "B0 前提：ToggleRankedMode(true) ⇒ 全局 RankedData.IsRanked=true");
        SetBaseline();
        var lc0 = LedgerSig(RankedData.LocalLedgerSnapshotForTest(false));
        var lf0 = LedgerSig(RankedData.LocalLedgerSnapshotForTest(true));

        // ======================================================================
        //  B1 · Classic + 排位开 + 单机 + 非回放 + Defeat ⇒ 必须调用旧 ApplyMatchResult
        // ======================================================================
        Debug.Log(P + "--- B1 · Classic 排位 Defeat ⇒ 旧闸放行并真调 ApplyMatchResult（旧公式原样） ---");
        var b0 = SnapOld();
        RankedMatchScore sc;
        bool r1 = Try(GameMode.Classic, false, false, RankedData.IsRanked, lose, out sc);
        var b1 = SnapOld();
        Ok(r1 && b0.LossStreak == 2 && b0.Points == 10, "B1a 前提：基线旧字段 LossStreak=2 Points=10，全局排位开｜" + b0);
        Ok(r1 && sc.MatchWon == 0 && sc.Suspicious == false && sc.DeltaKnown && sc.PointsBefore == 10 && sc.PointsAfter == 7 && sc.LossStreak == 3,
            "B1b ★ Classic 排位 Defeat ⇒ 调用旧 ApplyMatchResult（返回 true）：MatchWon=0、Points 10→7（注入 delta=-3）、LossStreak=3（负 ⇒ 旧连败 +1）｜applied=" + r1 + " score{MatchWon=" + sc.MatchWon + ",DeltaKnown=" + sc.DeltaKnown + ",before=" + sc.PointsBefore + ",after=" + sc.PointsAfter + ",lossStreak=" + sc.LossStreak + "}");
        Ok(b1.Points == 7 && b1.LossStreak == 3 && b1.Season == 3 && b1.Last == 2 && b1.Tier == 1 && b1.IsRanked,
            "B1c 旧字段落账：Points 10→7、LossStreak 2→3；Season/LastPlayed/SavedTier/IsRanked 原样不动｜" + b1);
        RankedData.ReloadForTest();
        var b1r = SnapOld();
        Ok(b1r.Points == 7 && b1r.LossStreak == 3 && b1r.Season == 3 && b1r.Last == 2 && b1r.Tier == 1 && b1r.IsRanked,
            "B1d 放行时旧账仍照旧落盘：ReloadForTest 从临时中央档读回 Points=7 LossStreak=3 Season=3 LastPlayed=2 SavedTier=1 IsRanked=true｜" + b1r);

        // ======================================================================
        //  B2 · Classic + 排位开 + Victory ⇒ 放行；胜把连败清零（旧 ApplyMatchResult 语义未改）
        // ======================================================================
        Debug.Log(P + "--- B2 · Classic 排位 Victory ⇒ 放行；旧公式「胜 ⇒ 连败归零」原样 ---");
        SetBaseline();
        var b2a = SnapOld();
        bool r2 = Try(GameMode.Classic, false, false, RankedData.IsRanked, win, out sc);
        var b2 = SnapOld();
        Ok(r2 && b2a.LossStreak == 2 && sc.MatchWon == 1 && sc.DeltaKnown && sc.PointsBefore == 10 && sc.PointsAfter == 17 && sc.LossStreak == 0,
            "B2a ★ Classic 排位 Victory ⇒ 调用旧 ApplyMatchResult（返回 true）：MatchWon=1、Points 10→17（注入 delta=+7）、LossStreak 2→0｜applied=" + r2 + " score{MatchWon=" + sc.MatchWon + ",DeltaKnown=" + sc.DeltaKnown + ",before=" + sc.PointsBefore + ",after=" + sc.PointsAfter + ",lossStreak=" + sc.LossStreak + "}");
        Ok(b2.Points == 17 && b2.LossStreak == 0 && b2.Season == 3 && b2.Last == 2 && b2.Tier == 1 && b2.IsRanked,
            "B2b 旧字段落账：Points=17、LossStreak=0；Season/LastPlayed/SavedTier/IsRanked 原样不动｜" + b2);

        // ======================================================================
        //  B3 · Classic + 排位开 + Draw ⇒ 拒绝（假服务器平局三分支都跳过）
        // ======================================================================
        Debug.Log(P + "--- B3 · Classic 排位 Draw ⇒ 闸拒绝（假服务器平局跳过，不写旧账） ---");
        SetBaseline();
        var b3a = SnapOld(); string raw3a = Raw();
        bool r3 = Try(GameMode.Classic, false, false, RankedData.IsRanked, draw, out sc);
        var b3 = SnapOld();
        Ok(!r3 && SameOld(b3a, b3) && Raw() == raw3a,
            "B3a ★ Classic 排位 Draw ⇒ 拒绝：旧字段整组不动（LossStreak 仍 2、Points 仍 10）、临时中央档 raw 逐字节未变｜applied=" + r3 + " before=" + b3a + " after=" + b3);
        Ok(sc.MatchWon == 0 && sc.LossStreak == 0 && !sc.DeltaKnown && sc.PointsBefore == 0 && sc.PointsAfter == 0,
            "B3b 拒绝时 out score = default（未被旧 ApplyMatchResult 写过）｜MatchWon=" + sc.MatchWon + " LossStreak=" + sc.LossStreak + " DeltaKnown=" + sc.DeltaKnown);

        // ======================================================================
        //  B4 · Classic 非排位（全局 IsRanked=false）胜/负/平 ⇒ 全拒绝
        // ======================================================================
        Debug.Log(P + "--- B4 · Classic 非排位（IsRanked=false）胜/负/平 ⇒ 全拒绝 ---");
        RankedData.ToggleRankedMode(false);
        Ok(!RankedData.IsRanked, "B4 前提：ToggleRankedMode(false) ⇒ 全局 IsRanked=false");
        for (int k = 0; k < three.Length; k++)
        {
            SetBaseline();
            var a = SnapOld(); string rawA = Raw();
            bool ap = Try(GameMode.Classic, false, false, RankedData.IsRanked, three[k], out sc);
            var b = SnapOld();
            Ok(!ap && SameOld(a, b) && Raw() == rawA && !sc.DeltaKnown && sc.MatchWon == 0 && sc.LossStreak == 0,
                "B4 ★ Classic 非排位 + " + threeNames[k] + " ⇒ 拒绝：旧字段不动、raw 未变、score=default｜applied=" + ap + " after=" + b);
        }
        RankedData.ToggleRankedMode(true);
        Ok(RankedData.IsRanked, "B4 收尾：ToggleRankedMode(true) ⇒ 全局 IsRanked=true（给 B5 用）");

        // ======================================================================
        //  B5 · 全局 IsRanked=true + 非 Classic 十四档（胜/负/平）⇒ 全拒绝
        // ======================================================================
        Debug.Log(P + "--- B5 · 全局 IsRanked=true + 小冲突/练习/教程/选秀/回放/其它（胜/负/平）⇒ 旧闸全拒绝 ---");
        SetBaseline();
        var b5a = SnapOld(); string raw5a = Raw();
        var nonClassic = new[]
        {
            GameMode.Skirmish, GameMode.OfflinePractice, GameMode.OwnDeckTraining, GameMode.Tutorial, GameMode.ClosedDeck,
            GameMode.Replay, GameMode.TutorialReplay, GameMode.Duel, GameMode.RankedFriendly, GameMode.Battle4Warpforge,
            GameMode.PracticeLodge, GameMode.Dungeon, GameMode.CutScene, GameMode.Campaign,
        };
        for (int m = 0; m < nonClassic.Length; m++)
        {
            var mode = nonClassic[m];
            bool anyApplied = false; bool anyScore = false;
            for (int k = 0; k < three.Length; k++)
            {
                RankedMatchScore s;
                bool ap = Try(mode, false, false, RankedData.IsRanked, three[k], out s);
                if (ap) anyApplied = true;
                if (s.MatchWon != 0 || s.LossStreak != 0 || s.DeltaKnown || s.PointsBefore != 0 || s.PointsAfter != 0) anyScore = true;
            }
            var now = SnapOld();
            bool rawSame = Raw() == raw5a;
            Ok(!anyApplied && !anyScore && SameOld(b5a, now) && rawSame,
                "B5 ★ 全局 IsRanked=true + " + mode + "（Victory/Defeat/Draw 三态）⇒ 全拒绝：旧字段保持 " + now + "、raw 未变｜anyApplied=" + anyApplied + " anyScore=" + anyScore + " rawSame=" + rawSame);
        }

        // ======================================================================
        //  B6 · 联机（online=true，Classic 排位开）胜/负/平 ⇒ 全拒绝
        // ======================================================================
        Debug.Log(P + "--- B6 · 联机 Classic（online=true，排位开）胜/负/平 ⇒ 全拒绝 ---");
        for (int k = 0; k < three.Length; k++)
        {
            SetBaseline();
            var a = SnapOld(); string rawA = Raw();
            bool ap = Try(GameMode.Classic, true, false, RankedData.IsRanked, three[k], out sc);
            var b = SnapOld();
            Ok(!ap && SameOld(a, b) && Raw() == rawA && !sc.DeltaKnown && sc.MatchWon == 0 && sc.LossStreak == 0,
                "B6 ★ 联机 Classic（online=true）+ 排位开 + " + threeNames[k] + " ⇒ 拒绝：旧字段不动、raw 未变｜applied=" + ap + " after=" + b);
        }

        // ======================================================================
        //  B7 · 回放（replay=true，Classic 排位开）胜/负/平 ⇒ 全拒绝
        // ======================================================================
        Debug.Log(P + "--- B7 · 回放 Classic（replay=true，排位开）胜/负/平 ⇒ 全拒绝 ---");
        for (int k = 0; k < three.Length; k++)
        {
            SetBaseline();
            var a = SnapOld(); string rawA = Raw();
            bool ap = Try(GameMode.Classic, false, true, RankedData.IsRanked, three[k], out sc);
            var b = SnapOld();
            Ok(!ap && SameOld(a, b) && Raw() == rawA && !sc.DeltaKnown && sc.MatchWon == 0 && sc.LossStreak == 0,
                "B7 ★ 回放 Classic（replay=true）+ 排位开 + " + threeNames[k] + " ⇒ 拒绝：旧字段不动、raw 未变｜applied=" + ap + " after=" + b);
        }

        // ======================================================================
        //  B8 · 新账本（localClassic/localFast）不被旧闸调用触碰
        // ======================================================================
        Debug.Log(P + "--- B8 · 旧闸全部调用（含 B1/B2 真正落旧账）不碰新 localClassic/localFast ---");
        string lcNow = LedgerSig(RankedData.LocalLedgerSnapshotForTest(false));
        string lfNow = LedgerSig(RankedData.LocalLedgerSnapshotForTest(true));
        Ok(lc0 == lcNow && lf0 == lfNow,
            "B8 新 Score 账本逐字段指纹不变（仍干净初值）：classic=" + lcNow + " fast=" + lfNow + "｜起点 classic=" + lc0 + " fast=" + lf0);
    }

    // ====================================================================================================================
    //  S · 源码接线（只读；行为主判据仍是 B）
    // ====================================================================================================================
    static void SectionSource()
    {
        Debug.Log(P + "--- S · 源码静态补充（Application.dataPath 下只读） ---");
        string assets = Application.dataPath;
        string driver = ReadOrNull(Path.Combine(assets, "CardPresentation", "Battle", "BattleDriver.cs"));
        string score = ReadOrNull(Path.Combine(assets, "CardPresentation", "Shell", "BattleLogScore.cs"));
        Ok(driver != null, "S0 读到 BattleDriver.cs（" + assets + "）");
        if (driver != null)
        {
            string call = "BattleLogScore.TrySettleLegacyRanked(Ctx.PlayMode, _net != null, _replaySession, RankedData.IsRanked, oc, out legacyScore)";
            Ok(driver.Contains(call), "S1 ★ 驱动收局旧闸改走 `BattleLogScore.TrySettleLegacyRanked(Ctx.PlayMode, _net != null, _replaySession, RankedData.IsRanked, oc, out legacyScore)`（模式来自 Ctx.PlayMode，与 RecordBattleLog 同一格）");
            Ok(!driver.Contains("_rankedScore = RankedData.ApplyMatchResult(oc)"), "S2 ★ 驱动里不再有直调 `_rankedScore = RankedData.ApplyMatchResult(oc)`（旧闸无法绕过判据）");
            int first = driver.IndexOf("RankedMatchScore legacyScore;", StringComparison.Ordinal);
            int next = first < 0 ? -1 : driver.IndexOf("void RecordBattleLog()", first, StringComparison.Ordinal);
            string gateSlice = (first >= 0 && next > first) ? driver.Substring(first, next - first) : "";
            Ok(gateSlice.Contains("_rankedSettled = true;") && gateSlice.Contains("_rankedScore = legacyScore;") && gateSlice.Contains("RankedMatchScore legacyScore;"),
                "S3 放行才写 `_rankedScore = legacyScore` 与 `_rankedSettled = true`（拒绝时两者都不动；`_rankedSettled` 仍由 Begin 复位）");
            Ok(driver.Contains("if (!_rankedSettled)") && !driver.Contains("if (!_replaySession && _net == null && !_rankedSettled && RankedData.IsRanked)"),
                "S4 旧条件 `!_replaySession && _net == null && !_rankedSettled && RankedData.IsRanked` 已不在驱动里");
        }
        Ok(score != null, "S0 读到 BattleLogScore.cs");
        if (score != null)
        {
            Ok(score.Contains("public static bool LegacyRankedGate(GameMode mode, bool online, bool replay, bool classicRanked, BattleLogData.Outcome outcome)"),
                "S5 BattleLogScore.cs 含只读判据 `LegacyRankedGate(mode, online, replay, classicRanked, outcome)`");
            Ok(score.Contains("public static bool TrySettleLegacyRanked(GameMode mode, bool online, bool replay, bool classicRanked,") && score.Contains("score = RankedData.ApplyMatchResult(outcome);"),
                "S6 BattleLogScore.cs 含执行口 `TrySettleLegacyRanked`，过闸后原样调用 `RankedData.ApplyMatchResult(outcome)`");
            string gateSrc = SliceBetween(score, "// ============================================================ 旧 `RankedData` 排位闸", "/// <summary>组装一条 `BattleLogData.Match`");
            Ok(gateSrc.Length > 500 && !gateSrc.Contains("_lossStreak") && !gateSrc.Contains(".Points =") && !gateSrc.Contains("SettleLocalLedger"),
                "S7 BattleLogScore.cs 的新增闸代码不碰旧 `_lossStreak`/旧 `Points`、不调新账本 SettleLocalLedger（只把放行委托给旧 ApplyMatchResult）");
        }
    }

    static string ReadOrNull(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch { return null; }
    }

    static string SliceBetween(string src, string startMarker, string endMarker)
    {
        if (string.IsNullOrEmpty(src)) return "";
        int i = src.IndexOf(startMarker, StringComparison.Ordinal);
        if (i < 0) return "";
        int j = src.IndexOf(endMarker, i + startMarker.Length, StringComparison.Ordinal);
        if (j < 0) return "";
        return src.Substring(i, j - i);
    }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); }
        else { Fail++; Debug.LogError(P + "FAIL " + msg); }
    }
}
