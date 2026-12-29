// B467_BattleEndOriginalSilence_Assert.cs — 会话468 · 战斗结算「原版没有的东西不要做」回归断言
//
// 用户口径（会话468）：复刻版战斗结束时，原版没有的两种东西一律不要再出现：
//   ① 骷髅行上方那颗白色小字副标题（「12 回合」/「敌方战将最低生命 X」/「我方投降」…）—— 只在我们这版有
//      （旧 `EndPanel` 的 `end_sub` Label），原版 `EndBattlePanel` 子树零说明文字 ⇒ 已整件删除。
//   ② 右下角结算时弹的本地模拟进度飘窗：成就达成 / 「+N 收藏点数」/ 收藏升级 / 任务完成 —— 离线原版不弹
//      ⇒ `ToastNotifications` 新增可重入静音作用域；`BattleDriver` 结算的本地进度块整段在里面跑：
//         **数据进度/落盘照旧写入，飘窗不弹、不排队、不建控制器、不出声**。
//
// 本件自包含（主对话可直接单跑，或把 Run() 接到宿主聚合行）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B467_BattleEndOriginalSilence_Assert.Run -logFile -
// 判读：看日志里 `[B467SILENT] === 合计：N 通过 / 0 失败 ===`（⛔ 不看退出码）。
// 边界（如实记）：
//   · 飘窗行为用**真控制器**验（临时 `ToastNotifications.Build(root)`；如果宿主里已有一颗 Built 的控制器则复用、不销毁它）；
//     作用域外 `Show`/`Schedule` 必须照常能弹 —— 证明不是把飘窗全局关掉。
//   · `DailyData` 用公开自检口 `ResetMissionsForTest()` 起/收；飘窗计数 `MissionToastQueuedCount` 是累计量，域外那一条会 +1 且句柄已撤。
//   · `BattleDriver` 结算整局不在本件里打（那由 `BattleScene` 大宿主验）；这里验源码接线（静音块覆盖哪些调用）+ 调用点/断言口径。
//   · `EndPanel` 运行期读口（`SubText` 为空 / 子树无 `end_sub`）另在 `B120_W2_Assert.Run` 与 `BattleScene` §12 对活面板验；本件做源码结构断言。
using System;
using UnityEngine;
using CardPresentation;

public static class B467_BattleEndOriginalSilence_Assert
{
    const string Tag = "[B467SILENT] ";
    static int _pass, _fail;

    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string what)
    {
        if (ok) { _pass++; Debug.Log(Tag + "✓ " + what); }
        else { _fail++; Debug.LogError(Tag + "✗ " + what); }
    }

    static string ReadAsset(string assetsRel)
    {
        try
        {
            string p = System.IO.Path.Combine(Application.dataPath, assetsRel);
            return System.IO.File.Exists(p) ? System.IO.File.ReadAllText(p) : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning(Tag + "读源码失败 `" + assetsRel + "`：" + e.Message);
            return null;
        }
    }

    public static void Run()
    {
        _pass = _fail = 0;
        Debug.Log(Tag + "=== B467 战斗结算原版静音（无自加副标题 / 无进度弹窗） ===");
        RunEndPanelSource();
        RunToastSilence();
        RunDailySilence();
        RunSettlementWiring();
        Debug.Log(Tag + "=== 合计：" + _pass + " 通过 / " + _fail + " 失败 ===");
    }

    // ============================================================ 1 · EndPanel 源码：副标题整件已删
    static void RunEndPanelSource()
    {
        Debug.Log(Tag + "--- 1 · EndPanel：不创建/不显示自加副标题 ---");
        string src = ReadAsset("CardPresentation/Battle/EndPanel.cs");
        Check(!string.IsNullOrEmpty(src), "（前提）读得到 `EndPanel.cs`");
        if (string.IsNullOrEmpty(src)) return;
        Check(!src.Contains("\"end_sub\""), "★ EndPanel.cs 不再出现 `end_sub` 节点名（旧副标题的 GameObject/Label 不再创建）");
        Check(!src.Contains("_sub"), "★ EndPanel.cs 不再有 `_sub` 字段 / `Label _title, _sub` / `_sub.SetText`（不是只隐藏，是整件没有）");
        Check(src.Contains("public string SubText { get { return null; } }"),
              "★ `SubText` 保留为历史兼容读口，恒 null（探针 `end_sub_text`/旧自检读不到自造文案）");
        Check(src.Contains("if (_title != null) _title.SetText(ResultText);"),
              "★ 标题仍由 `Outcome → ResultText → _title` 设置（只删副标题，不动原版标题/骷髅/开门行为）");
        Check(!src.Contains("我方投降") && !src.Contains("对方投降") && !src.Contains("敌方战将最低生命 {"),
              "★ 旧副标题的三种自造文案（回合数 / 最低生命 / 投降）没有任何一条留在绘制代码里");
    }

    // ============================================================ 2 · ToastNotifications 静音作用域（重入/恢复/不建控制器）
    static void RunToastSilence()
    {
        Debug.Log(Tag + "--- 2 · ToastNotifications：静音域内不弹/不排/不建控制器；域外照常 ---");
        if (ToastNotifications.ProgressionSilent || ToastNotifications.ProgressionSilenceDepth != 0)
        {
            Check(false, "（前提）进入 B467 前没有遗留静音作用域（实得 ProgressionSilenceDepth=" + ToastNotifications.ProgressionSilenceDepth + "）");
            return;
        }
        Check(!ToastNotifications.ProgressionSilent, "（前提）正常状态 ProgressionSilent = false、深度 0");

        var prior = ToastNotifications.Instance;
        bool hadPrior = prior != null && prior.Built;

        // ---- 2a · 没有控制器的那一档：静音域内绝不能 Ensure/Build 出一颗 ----
        if (!hadPrior)
        {
            ToastNotifications.PushProgressionSilence();
            try
            {
                Check(ToastNotifications.ProgressionSilent && ToastNotifications.ProgressionSilenceDepth == 1,
                      "Push 后 ProgressionSilent = true、嵌套深度 = 1");
                var ctx = new ToastNotifications.Context("b467.should.not.build", ToastNotifications.ToastNotificationType.Achievement);
                bool r1 = ToastNotifications.ShowNotification(ctx);
                bool r2 = ToastNotifications.ScheduleNotification(ctx);
                bool r3 = ToastNotifications.Show(ToastNotifications.ToastNotificationType.CollectionGainXP, "+25 Collector points!");
                bool r4 = ToastNotifications.Schedule(ToastNotifications.ToastNotificationType.Achievement, "b467.no.schedule");
                bool r5 = ToastNotifications.ShowGrantedXpToast(25);
                bool r6 = ToastNotifications.ShowCollectionLevelUp(CardTierConfig.PlayerLevel);
                bool r7 = ToastNotifications.ShowMission(0);
                bool r8 = ToastNotifications.InitializeMissionToast(ctx);
                Check(!r1 && !r2 && !r3 && !r4 && !r5 && !r6 && !r7 && !r8,
                      "静音域内（无控制器）ShowNotification/ScheduleNotification/Show/Schedule/ShowGrantedXpToast/ShowCollectionLevelUp/ShowMission/InitializeMissionToast 全部立即返回 false");
                Check(ToastNotifications.Instance == null,
                      "★ 静音域内没有 Ensure/Build 出 `ToastNotificationController`（Instance 仍为 null）");
                using (ToastNotifications.ProgressionSilence())
                {
                    Check(ToastNotifications.ProgressionSilent && ToastNotifications.ProgressionSilenceDepth == 2,
                          "嵌套 `using (ProgressionSilence())`：深度 = 2、仍静音");
                    Check(!ToastNotifications.ShowNotification(ctx), "嵌套内 ShowNotification 仍返回 false");
                }
                Check(ToastNotifications.ProgressionSilent && ToastNotifications.ProgressionSilenceDepth == 1,
                      "内层 Dispose 只退自己那层：仍静音、深度回 1（可重入）");
                Check(ToastNotifications.Instance == null, "内层退出后仍没有建控制器");
            }
            finally { ToastNotifications.PopProgressionSilence(); }
            Check(!ToastNotifications.ProgressionSilent && ToastNotifications.ProgressionSilenceDepth == 0,
                  "Pop 后恢复：ProgressionSilent = false、深度 = 0");
            Check(ToastNotifications.Instance == null, "恢复本身不顺手建控制器（真正 Show/Schedule 时才懒建）");
        }
        else Debug.Log(Tag + "· 宿主已有 Built 的控制器 ⇒ 跳过「无控制器」子档，只验已有控制器时静音不改计数（单跑 B467 时该子档会执行）");

        // ---- 2b · 有控制器：静音域内不新增/不排队/不替换；域外照常真弹 ----
        GameObject root = null;
        bool owned = false;
        try
        {
            var tn = ToastNotifications.Instance;
            if (tn == null || !tn.Built)
            {
                root = new GameObject("B467_ToastRoot");
                tn = ToastNotifications.Build(root.transform);
                owned = true;
            }
            Check(tn != null && tn.Built, "（前提）得到一颗 Built 的真 `ToastNotifications` 控制器");
            if (tn == null || !tn.Built) return;

            ToastNotifications.ClearLive();
            int showBefore = tn.ShowCount, liveBefore = tn.LiveCount, schedBefore = tn.ScheduledCount;
            ToastNotifications.PushProgressionSilence();
            try
            {
                var ctx = new ToastNotifications.Context("b467.silent.with.controller", ToastNotifications.ToastNotificationType.Achievement);
                var mctx = new ToastNotifications.Context("b467.silent.mission", ToastNotifications.ToastNotificationType.MissionProgress);
                bool r1 = ToastNotifications.ShowNotification(ctx);
                bool r2 = ToastNotifications.ScheduleNotification(ctx);
                bool r3 = ToastNotifications.Show(ToastNotifications.ToastNotificationType.CollectionGainXP, "+77 Collector points!");
                bool r4 = ToastNotifications.Schedule(ToastNotifications.ToastNotificationType.Achievement, "b467.silent.schedule");
                bool r5 = ToastNotifications.ShowMission(0);
                bool r6 = ToastNotifications.ShowCollectionLevelUp(CardTierConfig.PlayerLevel);
                bool r7 = ToastNotifications.ShowGrantedXpToast(77);
                bool r8 = ToastNotifications.InitializeMissionToast(mctx);   // Data 不是 MissionsData：静音时直接 false、不出 LogError
                bool r9 = ToastNotifications.ShowCollectionGainXP(77);
                tn.Step(0.05f);                                              // 即使有谁被排进去，也绝不能在结算里成为在飞飘窗
                Check(!r1 && !r2 && !r3 && !r4 && !r5 && !r6 && !r7 && !r8 && !r9,
                      "静音域内（有控制器）九个进度飘窗入口全部返回 false（成就/收藏XP/升级/任务/派生别名）");
                Check(tn.ShowCount == showBefore && tn.LiveCount == liveBefore && tn.ScheduledCount == schedBefore,
                      "★ 控制器计数一个没动：ShowCount/LiveCount/ScheduledCount 均不变（实得 "
                    + (tn.ShowCount - showBefore) + "/" + (tn.LiveCount - liveBefore) + "/" + (tn.ScheduledCount - schedBefore) + " 增量）");
                Check(ReferenceEquals(ToastNotifications.Instance, tn), "静音域内没有重建/替换控制器（还是同一颗）");
            }
            finally { ToastNotifications.PopProgressionSilence(); }
            Check(!ToastNotifications.ProgressionSilent && ToastNotifications.ProgressionSilenceDepth == 0, "Pop 后作用域外恢复（false / 0）");

            bool shown = ToastNotifications.Show(ToastNotifications.ToastNotificationType.Achievement, "b467.outside.show");
            Check(shown && tn.ShowCount == showBefore + 1 && tn.LiveCount == liveBefore + 1,
                  "★ 作用域外 `Show(Achievement)` 照常真弹：ShowCount +1、LiveCount +1（不是全局关闭飘窗；实得 shown=" + shown + "）");
            bool sched = ToastNotifications.Schedule(ToastNotifications.ToastNotificationType.Achievement, "b467.outside.schedule");
            tn.Step(0.05f);
            Check(sched && tn.ShowCount == showBefore + 2 && tn.LiveCount == liveBefore + 2,
                  "★ 作用域外 `Schedule(Achievement)` 照常入队并在 Step 后弹出：ShowCount/LiveCount 再各 +1");
        }
        catch (Exception e)
        {
            Check(false, "ToastNotifications 静音行为组异常：" + e.GetType().Name + " " + e.Message);
        }
        finally
        {
            try { ToastNotifications.ClearLive(); } catch { }
            if (owned)
            {
                try { ToastNotifications.DisposeForTest(); } catch { }
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
            }
        }
        Check(!ToastNotifications.ProgressionSilent, "收尾：静音已解除（ProgressionSilent = false）");
    }

    // ============================================================ 3 · DailyData：静音域内任务照推进、飘窗不排队；域外照旧
    static void RunDailySilence()
    {
        Debug.Log(Tag + "--- 3 · DailyData：静音域内结算推进任务但不排飘窗；域外照旧排队 ---");
        bool autoWas = DailyData.AutoPopupInEditor;
        try
        {
            DailyData.AutoPopupInEditor = true;          // 编辑期闸打开，才能看出「到底排没排」
            DailyData.ReleaseMissionToastActions();
            DailyData.ResetMissionsForTest();
            Check(!DailyData.CanCollectDaily(0), "（前提）第 0 条每日任务起点未完成、不可领");
            int queuedBefore = DailyData.MissionToastQueuedCount;

            ToastNotifications.PushProgressionSilence();
            try
            {
                // 第 0 条目标 = 对敌方督军造成 45 伤害（现有 RewardsScene #518 同一夹具）
                DailyData.OnBattleEnd(true, 0, 0, 0, 0, damageToEnemyWarlord: 45);
                Check(DailyData.CanCollectDaily(0),
                      "★ 静音域内真打一局结算：第 0 条每日任务进度照常推进到可领取（数据写入没有被静音）");
                Check(DailyData.MissionToastQueuedCount == queuedBefore,
                      "★ 刚完成的任务飘窗没有排队：MissionToastQueuedCount 不变（仍 " + DailyData.MissionToastQueuedCount + "）"
                    + "｜🧨 去掉 `TryShowMissionToast` 的 ProgressionSilent 闸 ⇒ 这里会 +1");
            }
            finally { ToastNotifications.PopProgressionSilence(); }
            Check(!ToastNotifications.ProgressionSilent, "Pop 后 ProgressionSilent = false");

            DailyData.ResetMissionsForTest();
            Check(!DailyData.CanCollectDaily(0), "（重置夹具）第 0 条回到未完成");
            int queuedOutside = DailyData.MissionToastQueuedCount;
            DailyData.OnBattleEnd(true, 0, 0, 0, 0, damageToEnemyWarlord: 45);
            Check(DailyData.CanCollectDaily(0) && DailyData.MissionToastQueuedCount == queuedOutside + 1,
                  "★ 作用域外同一条链仍照常排队（MissionToastQueuedCount +1）—— 静音是有范围的，不是把任务飘窗永久关掉"
                + "（实得 +" + (DailyData.MissionToastQueuedCount - queuedOutside) + "）");
        }
        catch (Exception e)
        {
            Check(false, "DailyData 静音行为组异常：" + e.GetType().Name + " " + e.Message);
        }
        finally
        {
            DailyData.ReleaseMissionToastActions();
            DailyData.ResetMissionsForTest();
            DailyData.AutoPopupInEditor = autoWas;
        }
    }

    // ============================================================ 4 · 结算接线（源码切片）：静音块盖住整段本地进度记账
    static void RunSettlementWiring()
    {
        Debug.Log(Tag + "--- 4 · 结算接线：BattleDriver 进度块整体 try/finally 静音；成就/任务口有闸 ---");
        string drv = ReadAsset("CardPresentation/Battle/BattleDriver.cs");
        Check(!string.IsNullOrEmpty(drv), "（前提）读得到 `BattleDriver.cs`");
        if (!string.IsNullOrEmpty(drv))
        {
            const string open = "try { ToastNotifications.PushProgressionSilence(); DailyData.UpdateChallengeProgress(";
            const string close = "RecFinish(HeroDisplayName(me), HeroDisplayName(foe)); } finally { ToastNotifications.PopProgressionSilence(); }";
            int i = drv.IndexOf(open, StringComparison.Ordinal);
            int j = drv.IndexOf(close, StringComparison.Ordinal);
            Check(i >= 0, "★ 静音块起点：`try { PushProgressionSilence(); DailyData.UpdateChallengeProgress(...)`（最先的本地进度调用在 try 内）");
            Check(j > i, "★ 静音块终点：`RecFinish(...); } finally { PopProgressionSilence(); }`（最后一步后必还原，异常也不泄漏）");
            if (i >= 0 && j > i)
            {
                string block = drv.Substring(i, j - i);
                Check(block.Contains("RecordBattleLog();") && block.Contains("NotifyPracticeMatchWonIfAny();")
                      && block.Contains("RecordVictoryCounterIfAny();"),
                      "★ 对局记录 / 练习通知 / 督军胜场计数都在静音块内（仍照写，只是飘窗静音）");
                Check(block.Contains("AwardAchievements();") && block.Contains("FeedMissionChallengeSignals(_me);")
                      && block.Contains("ChallengeEngine.FeedRunCounters(Ctx.Tally, _me);"),
                      "★ 成就记账 / 任务信号 / 挑战计数都在静音块内（进度照写，成就跨档提示不弹）");
                Check(block.Contains("PlayerProfileState.GrantMatchXp(Ctx.MatchType, Ctx.Winner == _me + 1);"),
                      "★ 收藏 XP 发放 `GrantMatchXp` 在静音块内（XP 照加/落盘，升级与 +N 点数飘窗不弹）");
            }
        }
        string ach = ReadAsset("CardPresentation/Shell/AchievementMilestoneToast.cs");
        Check(!string.IsNullOrEmpty(ach) && ach.Contains("if (ToastNotifications.ProgressionSilent) return;"),
              "★ `AchievementMilestoneToast.Fire` 在静音域内直接返回（不排期、不刷「没排上」告警；进度/最高档写入在它之前）");
        string daily = ReadAsset("CardPresentation/Shell/DailyData.cs");
        Check(!string.IsNullOrEmpty(daily) && daily.Contains("if (ToastNotifications.ProgressionSilent) return;"),
              "★ `DailyData.TryShowMissionToast` 在排期前检查 `ProgressionSilent`（静音域内不 QueueAction，之后也不会延迟弹）");
        string toast = ReadAsset("CardPresentation/Shell/ToastNotifications.cs");
        Check(!string.IsNullOrEmpty(toast) && toast.Contains("public static bool ProgressionSilent")
              && toast.Contains("PushProgressionSilence") && toast.Contains("PopProgressionSilence"),
              "★ `ToastNotifications` 提供 ProgressionSilent / Push / Pop（可重入深度计数）");
    }
}
