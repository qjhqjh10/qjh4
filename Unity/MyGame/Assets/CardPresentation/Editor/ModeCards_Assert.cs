// ModeCards_Assert.cs — 会话452 施工子代理：模式卡（玩页各模式窗）域内独立 Editor 断言
//
// ============================ 它盯的是什么 ============================
//   会话452「主界面模式卡里面界面和功能」补缺后的行为锁（全部在本域内，不改别的域）：
//   A 帮助弹窗文案回官方：小冲突窗（`SkirmishEventWindow`）帮助改回官方 `Event_Description/Skirmish/{HelpTitle,Help}`，
//     排位窗（`RankedEventWindow`）按本窗 `DeckGameMode` 取 `Classic/*` 或 `Skirmish/*` 那一对（改前：小冲突印的是
//     扩展通行证 `ExpansionPass/{Title,GeneralHelp}`+实参 20；排位窗两个词条为 null ⇒ 弹窗全空）。
//   B 教程模式窗（`TutorialModePopup`）文案走官方词条：`MainMenu/Tutorial/PlayTutorial`（en Play Tutorial / zh 播放教程）·
//     `MainMenu/Tutorial/Completed` + 实参 "n/6"（en Completed: n/6 / zh 已完成：n/6）·
//     `Event_Description/Generic/GameMode`（en Game mode / zh 游戏模式）。改前三条全印死英文。
//   C 开关（`ChangeRankedToggle`）：
//     · 排位窗 `RankedEventWindow.ChangeRankedButtonClick()` —— 真切 `RankedData.IsRanked`、开关粒贴图跟着换、
//       **不再弹自造提示窗**（原版 `ChangeRankedModeToggle.Clicked` 只切状态 + `ToggleDisplay.Setup`）。
//     · 小冲突窗经典式左列 `SkirmishEventWindow.ToggleClassicRankedMode()` —— 与排位窗同一格真值同款行为；改前恒 false、
//       点一下只弹自造 `MainMenu/Ranked/OfflineNote`、开关粒恒画 `…_toggle_on`。
//   D 主菜单第 6 张奖励活动卡（`RankedArmyBonusCard`，`Reward Event Container 1x1`）—— 改前整卡无命中件（死卡）；
//     现在有整卡 `Hit` + `WindowButton.onClick` 非空。
//
// ============================ 怎么运行 ============================
//   `ModeCards_Assert.Run();` 之后读 `Pass` / `Fail`。已接在主宿 `Editor/MainMenuScene.cs` 合计行之前（同一物理区域）。
//   需要 `WindowsManager.Instance` 活着（MainMenuScene 宿主满足）；没有 ⇒ C 段按「前提不成立」记红，不静默跳过。
//   ⚠️ 本文件是静态 + Editor 宿主断言，不等于 Player 真机实拍；鼠标实点/截图/原版动态新采见交付 md。
//
// ============================ 鉴别力（改坏哪里会红） ============================
//   A：把 Skirmish 的帮助词条改回 `ExpansionPass/*` ⇒ A1/A2/A5 红；删掉 RankedEventWindow 的两个覆写 ⇒ A6/A7 红。
//   B：把 PlayLabel/CompletedLabel/HeaderTitleLabel 的调用换回 `PlayText` / `"Completed: "` / `TitleText` ⇒ B 段红；
//      把 `CompletedLabel` 的实参拼法改掉 ⇒ B3/B4 红。
//   C：给任一开关加回 `ShowPopUp` ⇒ `TopWindow` 变 / `openWindows.Count` 变 ⇒ C3/C6 红；
//      把 `ClassicRankedMode` 改回恒 false 或删 `SetClassicRankedToggle` ⇒ C4/C5/C7/C8 红；
//      排位窗开关粒不换图 ⇒ C2 红。
//   D：删掉 `RankedArmyBonusCard.Build` 末尾那颗 `Hit` ⇒ D1 红；把 `onClick` 置空 ⇒ D2 红。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CardPresentation;
using CardPresentation.ScoreBars;
using RuleEngine;
using UnityEngine;

public static class ModeCards_Assert
{
    const string P = "[MODECARDS452] ";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    static CheckSink _sink = new CheckSink(P);

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool cond, string msg) { MenuCheck.True(_sink, cond, msg); }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    public static void Run()
    {
        _sink = new CheckSink(P);
        Pass = 0; Fail = 0;

        var prevLang = Loc.Current;
        bool prevRanked = RankedData.IsRanked;
        var prevLast = LiveOpsEventWindow.LastOpened;
        var prevHelp = LiveOpsEventWindow.LastHelpPopup;
        bool? prevForce = SkirmishEventWindow.ForceActiveEventForTest;
        try
        {
            SectionA_OfficialHelpTerms();
            SectionB_TutorialLabels();
            SectionC_TogglesAndHelpRuntime();
            SectionD_RewardBonusCardClick();
            SectionE_LeaderboardLocal();
            SectionF_SkirmishLocalRewards();
            SectionF2_LocalOnlySkirmishRewardDisplay();
            SectionG_DraftLocalEconomy();
            SectionH_RankedDivisionLocalLedger();
            SectionI_GoldenSevenCards();
        }
        catch (Exception e)
        {
            Tr(false, "ModeCards_Assert 段异常（算红，⛔ 不是跳过）：" + e.GetType().Name + "：" + e.Message);
        }
        finally
        {
            SkirmishEventWindow.ForceActiveEventForTest = prevForce;
            LiveOpsEventWindow.LastOpened = prevLast;
            LiveOpsEventWindow.LastHelpPopup = prevHelp;
            try { Loc.RestoreForTest(prevLang); } catch { }
            try { if (RankedData.IsRanked != prevRanked) RankedData.ToggleRankedMode(prevRanked); } catch { }
            Pass = _sink.Pass; Fail = _sink.Fail;
        }
        Debug.Log(P + "MODECARDS452 合计：" + Pass + " 通过 / " + Fail + " 失败");
    }

    // ------------------------------------------------------------------ A 官方帮助词条
    static void SectionA_OfficialHelpTerms()
    {
        MenuCheck.Section(_sink, "A 模式窗帮助：官方 Skirmish/Classic 词条（非 ExpansionPass）");
        Loc.RestoreForTest(AvailableLanguages.English);
        C(Loc.T("Event_Description/Skirmish/HelpTitle"), "Welcome to the Skirmish!", "A1 en 小冲突帮助标题 = 官方 `Event_Description/Skirmish/HelpTitle`");
        Tr(Loc.T("Event_Description/Skirmish/Help").Contains("12-card decks"), "A2 en 小冲突帮助正文含 `12-card decks`（官方规则全文）");
        Tr(!Loc.T("Event_Description/Skirmish/Help").Contains("Expansion Pass"), "A2b 小冲突帮助正文不含扩展通行证字样（⛔ 改回 ExpansionPass/GeneralHelp ⇒ 红）");
        C(SkirmishEventWindow.HelpTitleTermKey, "Event_Description/Skirmish/HelpTitle", "A3 小冲突窗帮助标题键常量 = `Event_Description/Skirmish/HelpTitle`");
        C(SkirmishEventWindow.HelpBodyTermKey, "Event_Description/Skirmish/Help", "A4 小冲突窗帮助正文键常量 = `Event_Description/Skirmish/Help`");
        Tr(Loc.T(SkirmishEventWindow.HelpBodyTermKey).IndexOf('{') < 0, "A5 小冲突帮助正文无 `{n}` 占位符（旧实参 20 不再需要/不该残留）");
        Loc.RestoreForTest(AvailableLanguages.Chinese);
        C(Loc.T("Event_Description/Skirmish/HelpTitle"), "欢迎来到小规模战斗！", "A6 zh 小冲突帮助标题 = 官方中文");
        Tr(Loc.T("Event_Description/Skirmish/Help").Contains("12张卡组"), "A7 zh 小冲突帮助正文含官方中文 `12张卡组`");
        C(Loc.T("Event_Description/Classic/HelpTitle"), "欢迎来到经典模式！", "A8 zh 经典帮助标题 = 官方中文");
        C(RankedEventWindow.HelpTitleTermFor((int)RuleEngine.GameMode.Classic), "Event_Description/Classic/HelpTitle", "A9 排位窗（经典）= 帮助标题键 Classic/HelpTitle");
        C(RankedEventWindow.HelpBodyTermFor((int)RuleEngine.GameMode.Classic), "Event_Description/Classic/Help", "A10 排位窗（经典）= 帮助正文键 Classic/Help");
        C(RankedEventWindow.HelpTitleTermFor((int)RuleEngine.GameMode.Skirmish), "Event_Description/Skirmish/HelpTitle", "A11 排位窗（小冲突）= 帮助标题键 Skirmish/HelpTitle");
        C(RankedEventWindow.HelpBodyTermFor((int)RuleEngine.GameMode.Skirmish), "Event_Description/Skirmish/Help", "A12 排位窗（小冲突）= 帮助正文键 Skirmish/Help");
        Tr(Loc.T("Event_Description/Classic/Help").Contains("30张卡组"), "A13 zh 经典帮助正文含官方中文 `30张卡组`");
    }

    // ------------------------------------------------------------------ B 教程窗文案
    static void SectionB_TutorialLabels()
    {
        MenuCheck.Section(_sink, "B 教程模式窗文案：官方词条（en/zh）");
        Loc.RestoreForTest(AvailableLanguages.English);
        C(TutorialModePopup.PlayLabel(), "Play Tutorial", "B1 en `PlayTutorialButton/Button Text` = `Play Tutorial`");
        C(TutorialModePopup.CompletedLabel(0, 6), "Completed: 0/6", "B2 en `Completed Text` = `Completed: 0/6`");
        C(TutorialModePopup.CompletedLabel(3, 6), "Completed: 3/6", "B3 en 完成 3 关 ⇒ `Completed: 3/6`（实参拼法 `n/总`）");
        C(TutorialModePopup.HeaderTitleLabel(), "Game mode", "B4 en `Window Title` = `Game mode`（与 prefab 出厂原文同字）");
        Loc.RestoreForTest(AvailableLanguages.Chinese);
        C(TutorialModePopup.PlayLabel(), "播放教程", "B5 zh `PlayTutorialButton/Button Text` = 官方 `播放教程`（⛔ 改回 PlayText ⇒ 红）");
        C(TutorialModePopup.CompletedLabel(0, 6), "已完成：0/6", "B6 zh `Completed Text` = 官方 `已完成：0/6`（⛔ 改回 `Completed: ` ⇒ 红）");
        C(TutorialModePopup.CompletedLabel(3, 6), "已完成：3/6", "B7 zh 完成 3 关 ⇒ `已完成：3/6`");
        C(TutorialModePopup.HeaderTitleLabel(), "游戏模式", "B8 zh `Window Title` = 官方 `游戏模式`（⛔ 改回 TitleText ⇒ 红）");
        C(TutorialModePopup.CompletedLabel(0, 1), "已完成：0/1", "B9 总关数来自实参（0/1）⇒ 非写死 6");
    }

    // ------------------------------------------------------------------ C 开关 & 帮助弹窗（真窗口）
    static void SectionC_TogglesAndHelpRuntime()
    {
        MenuCheck.Section(_sink, "C 排位/小冲突窗：开关真切（无弹窗）+ 帮助弹窗真取到官方正文");
        Loc.RestoreForTest(AvailableLanguages.English);
        var mgr = WindowsManager.Instance;
        Tr(mgr != null, "C0 前提：`WindowsManager.Instance` 非空（C 段要开真窗）");
        if (mgr == null) return;

        // ---- C1..C8 小冲突窗经典式左列 ----
        SkirmishEventWindow sk = null;
        try
        {
            SkirmishEventWindow.ForceActiveEventForTest = false;
            sk = SkirmishEventWindow.Create(mgr);
            Tr(sk != null, "C1a 前提：`SkirmishEventWindow.Create` 出窗");
            if (sk != null)
            {
                mgr.OpenWindow(sk);
                Tr(sk.CurrentState == WindowState.Open, "C1b 前提：小冲突窗 `Open` 成功");
                var knob = sk.ClassicToggleKnobForTest;
                Tr(knob != null && knob.Texture != null, "C1c 前提：经典式左列 `ChangeRankedToggle/Image` 开关粒在");
                bool before = RankedData.IsRanked;
                C(knob != null && knob.Texture != null ? knob.Texture.name : null, RankedEventWindow.ToggleKnobArt(before),
                  "C1 ★ 开关粒初值 = `RankedData.IsRanked` 对应的那张（改前恒 `…_toggle_on`）");
                int n0 = mgr.openWindows != null ? mgr.openWindows.Count : -1;
                var top0 = mgr.TopWindow;
                sk.ToggleClassicRankedMode();
                C(RankedData.IsRanked, !before, "C2 ★ `ToggleClassicRankedMode()` 真切 `RankedData.IsRanked`（取反）");
                C(sk.ClassicToggleRankedForTest, !before, "C3 `ClassicToggleRankedForTest` 跟新状态同源");
                C(knob != null && knob.Texture != null ? knob.Texture.name : null, RankedEventWindow.ToggleKnobArt(!before),
                  "C4 ★ 开关粒贴图跟着换到新状态那张");
                Tr(mgr.TopWindow == top0, "C5 ★ 切开关**不弹任何自造提示窗**（TopWindow 没变；⛔ 加回 ShowPopUp ⇒ 红）");
                C(mgr.openWindows != null ? mgr.openWindows.Count : -1, n0, "C6 ★ `openWindows.Count` 不变（没多开窗）");
                sk.ToggleClassicRankedMode();
                C(RankedData.IsRanked, before, "C7 再切一次回到原状态（可逆）");
                C(knob != null && knob.Texture != null ? knob.Texture.name : null, RankedEventWindow.ToggleKnobArt(before), "C8 贴图回到原状态那张");

                // 帮助弹窗：官方 Skirmish 正文
                var pop = sk.OpenHelp();
                Tr(pop != null && pop.TitleLabel != null && pop.DescriptionLabel != null, "C9 前提：小冲突窗帮助弹窗开出来且两行 Label 在");
                if (pop != null && pop.TitleLabel != null && pop.DescriptionLabel != null)
                {
                    C(pop.TitleTerm, SkirmishEventWindow.HelpTitleTermKey, "C10 ★ 帮助标题词条 = `Event_Description/Skirmish/HelpTitle`（非 ExpansionPass）");
                    C(pop.TitleLabel.Text, Loc.T(SkirmishEventWindow.HelpTitleTermKey), "C11 ★ 帮助标题解析 = 官方 `Welcome to the Skirmish!`");
                    C(pop.DescriptionLabel.Text, Loc.T(SkirmishEventWindow.HelpBodyTermKey), "C12 ★ 帮助正文 = 官方 Skirmish 规则全文（非扩展通行证）");
                    Tr(pop.DescriptionLabel.Text != null && pop.DescriptionLabel.Text.IndexOf("12-card decks", StringComparison.Ordinal) >= 0, "C13 帮助正文真含 `12-card decks`");
                }
                if (pop != null) pop.Close();
            }
        }
        catch (Exception e) { Tr(false, "C 小冲突线段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            if (sk != null) { try { if (sk.CurrentState != WindowState.Closed) sk.Close(); } catch { } RewardsWindow.DestroySafe(sk.gameObject); }
        }

        // ---- C20..C32 排位窗 ----
        RankedEventWindow rk = null;
        try
        {
            rk = RankedEventWindow.Create(mgr);
            Tr(rk != null, "C20a 前提：`RankedEventWindow.Create` 出窗");
            if (rk != null)
            {
                mgr.OpenWindow(rk);
                Tr(rk.CurrentState == WindowState.Open, "C20b 前提：排位窗 `Open` 成功");
                var knob = FindDeep(rk.transform, "ChangeRankedToggle") != null ? FindDeep(FindDeep(rk.transform, "ChangeRankedToggle"), "Image") : null;
                var kq = knob != null ? knob.GetComponent<ImageQuad>() : null;
                Tr(kq != null && kq.Texture != null, "C20c 前提：排位窗 `ChangeRankedToggle/Image` 开关粒在");
                bool before = RankedData.IsRanked;
                C(kq != null && kq.Texture != null ? kq.Texture.name : null, RankedEventWindow.ToggleKnobArt(before), "C21 排位窗开关粒初值 = 当前状态那张");
                int n0 = mgr.openWindows != null ? mgr.openWindows.Count : -1;
                var top0 = mgr.TopWindow;
                rk.ChangeRankedButtonClick();
                C(RankedData.IsRanked, !before, "C22 ★ `ChangeRankedButtonClick()` 真切 `RankedData.IsRanked`");
                C(kq != null && kq.Texture != null ? kq.Texture.name : null, RankedEventWindow.ToggleKnobArt(!before), "C23 ★ 排位窗开关粒贴图跟着换");
                Tr(mgr.TopWindow == top0, "C24 ★ 排位窗切开关**不再弹自造 OfflineNote**（TopWindow 没变）");
                C(mgr.openWindows != null ? mgr.openWindows.Count : -1, n0, "C25 ★ `openWindows.Count` 不变");
                rk.ChangeRankedButtonClick();
                C(RankedData.IsRanked, before, "C26 再切一次回到原状态");

                // 帮助弹窗：官方 Classic 正文
                var pop = rk.OpenHelp();
                Tr(pop != null && pop.TitleLabel != null && pop.DescriptionLabel != null, "C27 前提：排位窗帮助弹窗开出来且两行 Label 在");
                if (pop != null && pop.TitleLabel != null && pop.DescriptionLabel != null)
                {
                    C(pop.TitleTerm, RankedEventWindow.HelpTitleTermClassic, "C28 ★ 排位窗（经典）帮助标题词条 = `Event_Description/Classic/HelpTitle`（改前 null ⇒ 空弹窗）");
                    C(pop.TitleLabel.Text, Loc.T(RankedEventWindow.HelpTitleTermClassic), "C29 ★ 帮助标题解析 = 官方 `Welcome to Classic mode!`");
                    C(pop.DescriptionLabel.Text, Loc.T(RankedEventWindow.HelpBodyTermClassic), "C30 ★ 帮助正文 = 官方 Classic 规则全文");
                    Tr(pop.DescriptionLabel.Text != null && pop.DescriptionLabel.Text.IndexOf("30-card decks", StringComparison.Ordinal) >= 0, "C31 帮助正文真含 `30-card decks`");
                }
                if (pop != null) pop.Close();
            }
        }
        catch (Exception e) { Tr(false, "C 排位线段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            if (rk != null) { try { if (rk.CurrentState != WindowState.Closed) rk.Close(); } catch { } RewardsWindow.DestroySafe(rk.gameObject); }
        }
    }

    // ------------------------------------------------------------------ D 奖励活动卡
    static void SectionD_RewardBonusCardClick()
    {
        MenuCheck.Section(_sink, "D 主菜单奖励活动卡 `Reward Event Container 1x1`：整卡命中件");
        var root = new GameObject("ModeCards452_BonusProbe", typeof(RectTransform));
        try
        {
            var card = RankedArmyBonusCard.Create(root.transform);
            Tr(card != null, "D0 前提：`RankedArmyBonusCard.Create` 建出卡");
            if (card == null) return;
            var hit = card.HitNode;
            Tr(hit != null, "D1 ★ 卡上有整卡命中区 `Hit`（改前没有 ⇒ 死卡）");
            var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
            Tr(wb != null, "D2 前提：`Hit` 上挂 `WindowButton`");
            Tr(wb != null && wb.onClick != null, "D3 ★ `Hit` 的 `WindowButton.onClick` 非空（点了有动作，不是装饰）");
            var evt = new RankedArmyBonusData.Event { title = "T", endsInSeconds = 3600f, affectedArmies = new[] { 10, 50, 110 } };
            card.Initialize(evt);
            Tr(card != null && card.ArmyImageCount == 3, "D4 初始化后仍活着（3 个加成阵营）且命中区仍有效");
            Tr(card != null && card.HitNode != null, "D5 `Initialize` 之后命中区仍在（未被 Clean/Destroy 掉）");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // ------------------------------------------------------------------ E 排行榜本地离线模拟榜
    static string TextOf(Transform root, string name)
    {
        var n = FindDeep(root, name);
        if (n == null) return null;
        var lb = n.GetComponent<Label>();
        if (lb == null) lb = n.GetComponentInChildren<Label>(true);
        return lb != null ? lb.Text : null;
    }

    static void SectionE_LeaderboardLocal()
    {
        MenuCheck.Section(_sink, "E 排行榜：本地离线模拟榜（真实行/排序/阵营真过滤/赛季切换，🔶 自设计数据）");
        bool prevSim = LeaderboardData.LocalSimulationEnabled;
        LeaderboardData.LocalSimulationEnabled = true;
        try
        {
            var cl = LeaderboardData.Rows(LeaderboardKind.Classic, LeaderboardTab.Player, null, true);
            C(cl.Count, 14, "E1 经典榜 Player = 13 名离线对手 + 本机玩家 = 14 行（生产不再恒空）");
            int selfIdx = -1; bool sorted = true; bool ranksOk = true;
            for (int i = 0; i < cl.Count; i++)
            {
                if (cl[i].IsSelf) selfIdx = i;
                if (cl[i].Rank != i + 1) ranksOk = false;
                if (i > 0 && int.Parse(cl[i - 1].Points) < int.Parse(cl[i].Points)) sorted = false;
            }
            Tr(selfIdx >= 0, "E2 本机玩家行 IsSelf=true 在榜内");
            Tr(ranksOk, "E3 名次 = 1..N 连续");
            Tr(sorted, "E4 行按 Points 降序（真排序，不是写死顺序）");
            if (selfIdx >= 0)
            {
                C(cl[selfIdx].Points, RankedData.LocalLedgerRating(false).ToString(), "E5 本机行 Points = 本地经典排位账本实际分 `RankedData.LocalLedgerRating(false)`");
                C(LeaderboardLocalSimulation.SelfPosition(LeaderboardKind.Classic, null, true), cl[selfIdx].Rank, "E6 `SelfPosition` == 行表里本机名次（同源）");
            }
            var goff = LeaderboardData.Rows(LeaderboardKind.Classic, LeaderboardTab.Player, "Goff", true);
            C(goff.Count, 1, "E7 阵营筛选 Goff ⇒ 只剩 Goff 的离线对手 1 行（本机属 Ultramarines ⇒ 不入榜）");
            C(goff.Count > 0 ? goff[0].Name : null, "Ghazghkull Thraka", "E8 被筛出的那一行 = Goff 种子");
            Tr(goff.Count > 0 && !goff[0].IsSelf, "E9 筛选后没有本机行（真过滤，不特殊照顾）");
            var ultra = LeaderboardData.Rows(LeaderboardKind.Classic, LeaderboardTab.Player, "Ultramarines", true);
            C(ultra.Count, 2, "E10 阵营筛选 Ultramarines ⇒ 离线 UM 对手 1 + 本机 1 = 2 行");
            var last = LeaderboardData.Rows(LeaderboardKind.Classic, LeaderboardTab.Player, null, false);
            C(last.Count, cl.Count, "E11 上一赛季视图同样 14 行");
            bool diff = false; for (int i = 0; i < last.Count && i < cl.Count; i++) if (i != selfIdx && last[i].Points != cl[i].Points) diff = true;
            Tr(diff, "E12 上一赛季离线对手分数表与当前赛季不同（`showCurrent=false` 工作表真换）");
            var sk = LeaderboardData.Rows(LeaderboardKind.Skirmish, LeaderboardTab.Player, null, true);
            C(sk.Count, 14, "E13 小冲突榜 Player = 14 行");
            bool skDiff = false; for (int i = 0; i < sk.Count && i < cl.Count; i++) if (!sk[i].IsSelf && !cl[i].IsSelf && sk[i].Points != cl[i].Points) skDiff = true;
            Tr(skDiff, "E14 小冲突与经典离线对手分数不同（分榜曲线）");
            if (sk.Count > 0)
            {
                int si = -1; for (int i = 0; i < sk.Count; i++) if (sk[i].IsSelf) si = i;
                Tr(si >= 0, "E15 小冲突榜含本机行");
                if (si >= 0) C(sk[si].Points, RankedData.LocalLedgerRating(true).ToString(), "E16 小冲突本机行 = `RankedData.LocalLedgerRating(true)`（fast 账本）");
            }
            var al = LeaderboardData.Rows(LeaderboardKind.Skirmish, LeaderboardTab.Alliances, null, true);
            C(al.Count, 8, "E17 小冲突榜 Alliances = 8 个离线联盟行");
            bool alOk = true; for (int i = 0; i < al.Count; i++) if (string.IsNullOrEmpty(al[i].Guild) || string.IsNullOrEmpty(al[i].Badge) || al[i].BadgeTier < 1) alOk = false;
            Tr(alOk, "E18 联盟行都有 Guild/合法徽章 id/徽章 tier");
            var alGoff = LeaderboardData.Rows(LeaderboardKind.Skirmish, LeaderboardTab.Alliances, "Goff", true);
            C(alGoff.Count, 1, "E19 联盟页按阵营过滤 Goff ⇒ 1 行");
            var dr = LeaderboardData.Rows(LeaderboardKind.Draft, LeaderboardTab.Alliances, null, true);
            C(dr.Count, 8, "E20 轮抽榜 Alliances = 8 行（无本机行）");
            bool drSelf = false; for (int i = 0; i < dr.Count; i++) if (dr[i].IsSelf) drSelf = true;
            Tr(!drSelf, "E21 轮抽榜不造本机行");

            var mgr = WindowsManager.Instance;
            if (mgr == null) { Tr(false, "E22 前提：`WindowsManager.Instance` 非空（排行榜真窗）"); return; }
            LeaderboardWindow lb = null;
            try
            {
                lb = LeaderboardWindow.Create(mgr, LeaderboardKind.Classic);
                mgr.OpenWindow(lb);
                Tr(lb.CurrentState == WindowState.Open, "E22 前提：经典排行榜窗 `Open` 成功");
                C(lb.CurrentTab, LeaderboardTab.Player, "E23 默认页签 Player");
                int n0 = lb.BuiltRows;
                Tr(n0 > 0, "E24 ★ 默认打开即渲染出可滚动真实行（BuiltRows=" + n0 + "；改前恒 0）");
                var scroll = lb.RowsScroll;
                Tr(scroll != null && scroll.ContentX2 > scroll.Viewport.H, "E25 滚动内容高 > 视口高（14 行可滚）");
                int topCount = mgr.openWindows != null ? mgr.openWindows.Count : -1;
                var top0 = mgr.TopWindow;
                lb.SelectArmy("Goff");
                C(lb.SelectedArmy, "Goff", "E26 `SelectArmy(\"Goff\")` 选中阵营");
                C(lb.BuiltRows, 1, "E27 ★ 阵营筛选后列表真只剩 1 行（改前只打日志、行数不变）");
                Tr(mgr.TopWindow == top0 && (mgr.openWindows != null ? mgr.openWindows.Count : -1) == topCount, "E28 筛选不弹窗、不多开窗");
                lb.SelectArmy("Goff");
                Tr(lb.SelectedArmy == null && lb.BuiltRows == n0, "E29 再点同一阵营 = 取消筛选，行数回到 " + n0);
                lb.OnSeasonButton();
                C(lb.ShowCurrent, false, "E30 ★ 上一赛季键 ⇒ 真切到上一赛季视图（`ShowCurrent=false`；改前只弹自造 OfflineNote）");
                Tr(mgr.TopWindow == top0 && (mgr.openWindows != null ? mgr.openWindows.Count : -1) == topCount, "E31 赛季切换不弹任何自造提示窗");
                Tr(lb.BuiltRows > 0, "E32 上一赛季视图仍渲染出真实行（BuiltRows=" + lb.BuiltRows + "）");
                lb.OnSeasonButton();
                C(lb.ShowCurrent, true, "E33 再点 ⇒ 切回当前赛季");
            }
            finally
            {
                if (lb != null) { try { if (lb.CurrentState != WindowState.Closed) lb.Close(); } catch { } RewardsWindow.DestroySafe(lb.gameObject); }
            }
        }
        catch (Exception e) { Tr(false, "E 段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            LeaderboardData.LocalSimulationEnabled = prevSim;
        }
    }

    // ------------------------------------------------------------------ F 小冲突本地离线活动：真实进度 + 领奖
    static LiveOpsLocalEvent SyntheticFastModeEvent()
    {
        var now = DateTime.UtcNow;
        return new LiveOpsLocalEvent
        {
            EventId = "S452_Local_FastMode_Test", SoName = "S452 合成（仅自检）", Kind = LiveOpsLocalKind.FastMode,
            Enabled = true, UploadToLive = true,
            StartMs = new DateTimeOffset(now.AddHours(-1)).ToUnixTimeMilliseconds(),
            EndMs = new DateTimeOffset(now.AddHours(2)).ToUnixTimeMilliseconds(),
            Expirable = false, ExpireMs = 0,
            Labels = new LiveOpsLocalLabel[0], Assets = new LiveOpsLocalAsset[0],
            Components = new KeyValuePair<int, string>[0],
        };
    }

    static void SectionF_SkirmishLocalRewards()
    {
        MenuCheck.Section(_sink, "F 小冲突活动期 Reward Display：真实胜场进度 / 五档状态 / Collect 真发奖落盘（🔶 本地离线活动）");
        string prevDir = MilestoneLocalSimulation.OverrideDir;
        string tmp = Path.Combine(Path.GetTempPath(), "wf_s452_skirmish_" + Guid.NewGuid().ToString("N"));
        bool hadGold = Wallet.Gold.ContainsKey(Wallet.KeyGold), hadCry = Wallet.Gold.ContainsKey(Wallet.KeyCrystals);
        int keepGold = Wallet.Of(Wallet.KeyGold), keepCry = Wallet.Of(Wallet.KeyCrystals);
        var prevForce = SkirmishEventWindow.ForceActiveEventForTest;
        var prevStates = SkirmishEventWindow.ForceMilestoneStatesForTest;
        var prevOverride = LiveOpsLocalCatalog.FastModeEventsOverrideForTest;
        var log = BattleLogData.All;
        List<BattleLogData.Match> backup = log != null ? new List<BattleLogData.Match>(log) : null;
        SkirmishEventWindow sk = null;
        try
        {
            MilestoneLocalSimulation.OverrideDir = tmp;
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            MilestoneLocalSimulation.DeleteLocalStateForTest();
            Wallet.Gold[Wallet.KeyGold] = 2000; Wallet.Gold[Wallet.KeyCrystals] = 2000;

            // ---- 纯规则：胜场投影 / 阈值奖励 ----
            var t0 = MilestoneLocalSimulation.CreateLocalTable(0, 0);
            C(t0.Length, 5, "F1 五档里程碑（scoringLines=5）");
            bool scoresOk = true; for (int i = 0; i < 5; i++) if (t0[i].score != MilestoneLocalSimulation.LocalThresholds[i]) scoresOk = false;
            Tr(scoresOk, "F2 阈值 = 内嵌配置 " + string.Join("/", MilestoneLocalSimulation.LocalThresholds) + "（改前五档全 1256 占位）");
            bool locked0 = true; for (int i = 0; i < 5; i++) if (t0[i].state != GenericScoringMilestoneState.Locked) locked0 = false;
            Tr(locked0, "F3 0 胜 ⇒ 五档全 Locked（改前全 Unlocked 占位）");
            bool rewardOk = true; for (int i = 0; i < 5; i++) if (t0[i].rewards == null || t0[i].rewards.Length != 1 || t0[i].rewards[0].Id != MilestoneLocalSimulation.LocalRewardCurrency[i] || t0[i].rewards[0].Quantity != MilestoneLocalSimulation.LocalRewardAmounts[i]) rewardOk = false;
            Tr(rewardOk, "F4 每档 rewards 非空且 = 内嵌奖励配置（金币/水晶）");
            // 边界：1 胜 ⇒ 10 分，恰达第1档阈值（>= 判据）⇒ [Unlocked, Locked, Locked, Locked, Locked]。
            // 🔴 会话452 实跑打回订正：原 F5 夹具写成「10 胜(100分) 只 unlock 第1档」—— 那是断言错，不是产品错：
            //   10 胜 = 100 分同时越过 10/30/60/100 四个阈值，按原版 `currentScore >= milestone` 应前 4 档 Unlocked。
            //   产品 `FromScore` 的 `>=` 边界正确（1 胜=10 分已解锁首档见 F5、6 胜=60 分第3档 Unlocked 见 F21、10 胜第4档 F25/F33 全绿）。
            var t1 = MilestoneLocalSimulation.CreateLocalTable(1, 0);
            bool st1 = t1[0].state == GenericScoringMilestoneState.Unlocked && t1[1].state == GenericScoringMilestoneState.Locked
                       && t1[2].state == GenericScoringMilestoneState.Locked && t1[3].state == GenericScoringMilestoneState.Locked
                       && t1[4].state == GenericScoringMilestoneState.Locked;
            Tr(st1, "F5 1 胜(10分，恰好 == 首档阈值)：仅第1档 Unlocked，其余四档 Locked");
            var t10 = MilestoneLocalSimulation.CreateLocalTable(10, 0);
            bool st10 = t10[0].state == GenericScoringMilestoneState.Unlocked && t10[1].state == GenericScoringMilestoneState.Unlocked
                        && t10[2].state == GenericScoringMilestoneState.Unlocked && t10[3].state == GenericScoringMilestoneState.Unlocked
                        && t10[4].state == GenericScoringMilestoneState.Locked;
            Tr(st10, "F5b 10 胜(100分)：前四档(10/30/60/100)均 Unlocked，第5档(150) Locked");
            var t7c2 = MilestoneLocalSimulation.CreateLocalTable(7, 2);
            bool st7c2 = t7c2[0].state == GenericScoringMilestoneState.Collected && t7c2[1].state == GenericScoringMilestoneState.Collected && t7c2[2].state == GenericScoringMilestoneState.Unlocked && t7c2[3].state == GenericScoringMilestoneState.Locked;
            Tr(st7c2, "F6 7 胜(70分) 已领2档：前2档 Collected、第3档 Unlocked、第4档 Locked（原版 FromScore 投影）");
            var mix = new List<BattleLogData.Match>
            {
                new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" },
                new BattleLogData.Match { Result = BattleLogData.Outcome.Defeat, Mode = "Skirmish" },
                new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Classic" },
                new BattleLogData.Match { Result = BattleLogData.Outcome.Draw, Mode = "Skirmish" },
            };
            C(MilestoneLocalSimulation.CountLocalSkirmishWins(mix), 1, "F7 胜场只数 Mode==Skirmish ∧ Victory（负/平/经典不算）");

            // ---- 运行时：BattleLogData.All 真实记录 → 窗口 → Collect ----
            log.Clear();   // 只动内存；finally 原样恢复
            var snap0 = MilestoneLocalSimulation.TakeLocalSnapshot();
            Tr(snap0.Wins == 0 && snap0.Score == 0 && !MilestoneLocalSimulation.HasClaimable(snap0.Table), "F8 清空记录（0 胜）⇒ 0 分、无可领档");
            int cw0, gw0, cy0; bool claimed0 = MilestoneLocalSimulation.TryClaimLocal(out cw0, out gw0, out cy0);
            Tr(!claimed0 && Wallet.Of(Wallet.KeyGold) == 2000 && Wallet.Of(Wallet.KeyCrystals) == 2000, "F9 无可领档时 TryClaimLocal=false、钱包一分不变");
            log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            var snap1 = MilestoneLocalSimulation.TakeLocalSnapshot();
            Tr(snap1.Wins == 1 && snap1.Score == 10 && snap1.Table[0].state == GenericScoringMilestoneState.Unlocked && !MilestoneLocalSimulation.HasClaimable(new[] { snap0.Table[0] }), "F10 1 胜 ⇒ Wins=1/Score=10/第1档 Unlocked、可领");
            int cwn, gn, cn; bool ok1 = MilestoneLocalSimulation.TryClaimLocal(out cwn, out gn, out cn);
            Tr(ok1 && cwn == 1 && gn == MilestoneLocalSimulation.LocalRewardAmounts[0] && cn == 0, "F11 ★ 第1档 Collect：真领 1 档，gold +" + MilestoneLocalSimulation.LocalRewardAmounts[0]);
            C(Wallet.Of(Wallet.KeyGold), 2100, "F12 ★ 本地钱包 gold 真入账 2000→2100");
            C(MilestoneLocalSimulation.LocalCollectedForTest, 1, "F13 已领档数 = 1");
            Tr(File.Exists(MilestoneLocalSimulation.StorePath), "F14 ★ 已领档数已落盘 `skirmish_event.json`");
            Tr(!MilestoneLocalSimulation.HasClaimable(MilestoneLocalSimulation.TakeLocalSnapshot().Table), "F15 领完第1档后（仍1胜）暂无新可领档");
            Tr(!MilestoneLocalSimulation.TryClaimLocal(out cwn, out gn, out cn) && Wallet.Of(Wallet.KeyGold) == 2100, "F16 重复领奖被拒（不重复发钱）");
            log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            Tr(MilestoneLocalSimulation.TakeLocalSnapshot().Table[0].state == GenericScoringMilestoneState.Collected && MilestoneLocalSimulation.TakeLocalSnapshot().Table[1].state == GenericScoringMilestoneState.Unlocked, "F17 3 胜(30分)：第1档 Collected、第2档 Unlocked");
            Tr(MilestoneLocalSimulation.TryClaimLocal(out cwn, out gn, out cn) && cwn == 1 && gn == MilestoneLocalSimulation.LocalRewardAmounts[1], "F18 第2档 Collect ⇒ 领 1 档 gold+" + MilestoneLocalSimulation.LocalRewardAmounts[1]);
            C(Wallet.Of(Wallet.KeyGold), 2300, "F19 钱包 gold 2100→2300");
            for (int i = 0; i < 3; i++) log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            Tr(MilestoneLocalSimulation.TakeLocalSnapshot().Table[2].state == GenericScoringMilestoneState.Unlocked, "F20 6 胜(60分)：第3档 Unlocked");
            Tr(MilestoneLocalSimulation.TryClaimLocal(out cwn, out gn, out cn) && cwn == 1 && gn == 0 && cn == MilestoneLocalSimulation.LocalRewardAmounts[2], "F21 第3档奖励 = crystals+" + MilestoneLocalSimulation.LocalRewardAmounts[2]);
            C(Wallet.Of(Wallet.KeyCrystals), 2000 + MilestoneLocalSimulation.LocalRewardAmounts[2], "F22 钱包 crystals 真入账");
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            C(MilestoneLocalSimulation.LocalCollectedForTest, 3, "F23 ★ 重新从盘读回：已领档数仍 3（持久化）");
            Tr(MilestoneLocalSimulation.TakeLocalSnapshot().Collected == 3, "F24 快照 Collected=3");
            for (int i = 0; i < 4; i++) log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            var snap10 = MilestoneLocalSimulation.TakeLocalSnapshot();
            Tr(snap10.Wins == 10 && snap10.Score == 100 && snap10.Table[3].state == GenericScoringMilestoneState.Unlocked && snap10.Table[0].state == GenericScoringMilestoneState.Collected, "F25 10 胜(100分)：第4档 Unlocked、前3档 Collected");

            // 活动期真窗（走生产判据链：本地目录塞一条在期合成 FastMode，不给 ForceActiveEventForTest）
            SkirmishEventWindow.ForceActiveEventForTest = null; SkirmishEventWindow.ForceMilestoneStatesForTest = null;
            LiveOpsLocalCatalog.FastModeEventsOverrideForTest = new[] { SyntheticFastModeEvent() };
            Tr(SkirmishEventWindow.HasActiveSkirmishEvent, "F26 前提：注入在期 FastMode ⇒ HasActiveSkirmishEvent=true（生产判据链）");
            var mgr = WindowsManager.Instance;
            if (mgr == null) { Tr(false, "F27 前提：WindowsManager.Instance 非空"); return; }
            sk = SkirmishEventWindow.Create(mgr);
            mgr.OpenWindow(sk);
            Tr(sk.CurrentState == WindowState.Open, "F27 前提：小冲突活动期窗打开");
            C(sk.VictoryCountTextForTest, "10", "F28 ★ `Total Victories` = 本机真实小冲突胜场 10（改前写死 0）");
            C(TextOf(FindDeep(sk.transform, "Score Bar Line Level 1"), "Score"), MilestoneLocalSimulation.LocalThresholds[0].ToString(), "F30 第1档 Score 文本 = 阈值 10（改前全 1256）");
            C(TextOf(FindDeep(sk.transform, "Score Bar Line Level 4"), "Score"), MilestoneLocalSimulation.LocalThresholds[3].ToString(), "F31 第4档 Score 文本 = 阈值 100");
            C(TextOf(FindDeep(sk.transform, "Score Bar Line Level 5"), "Score"), MilestoneLocalSimulation.LocalThresholds[4].ToString(), "F32 第5档 Score 文本 = 阈值 150");
            var chN = FindDeep(sk.transform, "CollectHit");
            var chWb = chN != null ? chN.GetComponent<WindowButton>() : null;
            Tr(chWb != null && chWb.Interactable, "F33 ★ 第4档可领 ⇒ `Collect` 可点（改前生产恒不可点）");
            int goldBefore = Wallet.Of(Wallet.KeyGold), cryBefore = Wallet.Of(Wallet.KeyCrystals);
            if (chWb != null) chWb.Click();
            C(Wallet.Of(Wallet.KeyGold), goldBefore + MilestoneLocalSimulation.LocalRewardAmounts[3], "F34 ★ 真点 Collect ⇒ 第4档 gold+" + MilestoneLocalSimulation.LocalRewardAmounts[3] + " 进本地钱包");
            C(Wallet.Of(Wallet.KeyCrystals), cryBefore, "F35 第4档不发水晶（余额不变）");
            C(MilestoneLocalSimulation.LocalCollectedForTest, 4, "F36 已领档数 3→4 并落盘");
            Tr(chWb != null && !chWb.Interactable, "F37 ★ 领完 ⇒ Collect 变不可点（无新可领档）");
            C(MilestoneLocalSimulation.TakeLocalSnapshot().Table[3].state, GenericScoringMilestoneState.Collected, "F38 第4档状态变 Collected（箱子开图分支）");
        }
        catch (Exception e) { Tr(false, "F 段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            if (sk != null) { try { if (sk.CurrentState != WindowState.Closed) sk.Close(); } catch { } RewardsWindow.DestroySafe(sk.gameObject); }
            LiveOpsLocalCatalog.FastModeEventsOverrideForTest = prevOverride;
            SkirmishEventWindow.ForceActiveEventForTest = prevForce; SkirmishEventWindow.ForceMilestoneStatesForTest = prevStates;
            if (backup != null) { log.Clear(); log.AddRange(backup); }
            if (hadGold) Wallet.Gold[Wallet.KeyGold] = keepGold; else Wallet.Gold.Remove(Wallet.KeyGold);
            if (hadCry) Wallet.Gold[Wallet.KeyCrystals] = keepCry; else Wallet.Gold.Remove(Wallet.KeyCrystals);
            try { MilestoneLocalSimulation.DeleteLocalStateForTest(); } catch { }
            MilestoneLocalSimulation.OverrideDir = prevDir;
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            try { if (!string.IsNullOrEmpty(tmp) && Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        }
    }

    // ------------------------------------------------------------------ F2 会话453：本地小冲突进度（无官方 FastMode 事件）也必须在生产窗里可领
    //   真实 Player 发现：种子档有 1 场本地小冲突胜利 ⇒ REWARDS 角标 local+1，但点小冲突只画经典式左列（无 Reward Display/Collect），
    //   领不到、角标不灭。本段走**生产路径**（无 FastMode 事件、ForceActiveEventForTest=null）：真实胜场>0 ⇒ UsesLocalSkirmishRewardDisplay=true
    //   ⇒ Reward Display + Collect 真发奖/落盘/刷新，领完 provider=0；官方 HasActiveSkirmishEvent 仍 false（不误开活动语义）。
    static void SectionF2_LocalOnlySkirmishRewardDisplay()
    {
        MenuCheck.Section(_sink, "F2 会话453：无官方活动但本机真实小冲突胜场>0 ⇒ 生产窗本地 Reward Display · Collect 真领 · 回落角标归 0");
        string prevDir = MilestoneLocalSimulation.OverrideDir;
        string tmp = Path.Combine(Path.GetTempPath(), "wf_s453_skclaim_" + Guid.NewGuid().ToString("N"));
        bool hadGold = Wallet.Gold.ContainsKey(Wallet.KeyGold), hadCry = Wallet.Gold.ContainsKey(Wallet.KeyCrystals);
        int keepGold = Wallet.Of(Wallet.KeyGold), keepCry = Wallet.Of(Wallet.KeyCrystals);
        var prevForce = SkirmishEventWindow.ForceActiveEventForTest;
        var prevStates = SkirmishEventWindow.ForceMilestoneStatesForTest;
        var prevOverride = LiveOpsLocalCatalog.FastModeEventsOverrideForTest;
        var log = BattleLogData.All;
        List<BattleLogData.Match> backup = log != null ? new List<BattleLogData.Match>(log) : null;
        SkirmishEventWindow sk = null;
        try
        {
            MilestoneLocalSimulation.OverrideDir = tmp;
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            MilestoneLocalSimulation.DeleteLocalStateForTest();
            Wallet.Gold[Wallet.KeyGold] = 2000; Wallet.Gold[Wallet.KeyCrystals] = 2000;
            if (log == null) { Tr(false, "F2-0 前提：BattleLogData.All 非空"); return; }
            log.Clear();
            // 生产判据：不注入 ForceActiveEventForTest、不给在期 FastMode 事件（只动内存/临时目录，finally 全复原）
            SkirmishEventWindow.ResetEventProbeForTest();
            SkirmishEventWindow.ForceMilestoneStatesForTest = null;
            LiveOpsLocalCatalog.FastModeEventsOverrideForTest = null;

            Tr(!SkirmishEventWindow.HasActiveSkirmishEvent, "F2-1 前提：官方 FastMode 活动不在期（HasActiveSkirmishEvent=false）");
            Tr(!SkirmishEventWindow.UsesLocalSkirmishRewardDisplay && MilestoneLocalSimulation.LocalWins() == 0,
               "F2-2 零胜干净档：LocalWins=0 ⇒ UsesLocalSkirmishRewardDisplay=false（左列仍经典式；默认观感不变）");

            log.Add(new BattleLogData.Match { Result = BattleLogData.Outcome.Victory, Mode = "Skirmish" });
            Tr(MilestoneLocalSimulation.LocalWins() == 1, "F2-3 种入 1 场真实本地小冲突胜利（Mode=Skirmish / Result=Victory，同真实 Player 档）");
            Tr(!SkirmishEventWindow.HasActiveSkirmishEvent,
               "F2-4 ★ 全局官方语义不变：本地有胜场但无在期 FastMode ⇒ HasActiveSkirmishEvent 仍 false（Duel 门控/模式卡/倒计时不误判为官方活动期）");
            Tr(SkirmishEventWindow.UsesLocalSkirmishRewardDisplay,
               "F2-5 ★ 本地有真实胜场 ⇒ UsesLocalSkirmishRewardDisplay=true（仅本窗左列显示判据扩展）");

            var mgr = WindowsManager.Instance;
            if (mgr == null) { Tr(false, "F2-6 前提：WindowsManager.Instance 非空"); return; }
            sk = SkirmishEventWindow.Create(mgr);
            mgr.OpenWindow(sk);
            Tr(sk.CurrentState == WindowState.Open, "F2-6 前提：小冲突窗打开（无官方活动、无 Force 注入，走生产路径）");
            C(sk.LastLeftModeForTest, "LocalRewardDisplay",
              "F2-7 ★ 左列模式 = LocalRewardDisplay（官方活动不在期，靠本地真实胜场画 Reward Display）");
            Tr(sk.LocalRewardDisplayShownForTest && sk.RewardDisplayShownForTest,
               "F2-8 ★ LocalRewardDisplayShownForTest=true 且 RewardDisplayShownForTest=true（只读诊断）");
            Tr(FindDeep(sk.transform, "Reward Display") != null,
               "F2-9 ★ 左列建出 `Reward Display`（改前此路只建经典式 `Ranked Division Info` ⇒ 玩家看不到奖励/领不了）");
            Tr(FindDeep(sk.transform, "Ranked Division Info") == null, "F2-10 ★ 不建经典式 `Ranked Division Info`（两棵互斥）");
            C(sk.VictoryCountTextForTest, "1", "F2-11 ★ `Total Victories` = 本机真实小冲突胜场 1");
            C(TextOf(sk.transform, "Reward Help"), Loc.T("Ranked/Skirmish/Progression"), "F2-12 `Reward Help` 仍为官方词条 `Ranked/Skirmish/Progression`");
            C(TextOf(sk.transform, "Score Bar Line Level 1"), MilestoneLocalSimulation.LocalThresholds[0].ToString(), "F2-13 第1档 Score = 本地阈值 10");
            C(TextOf(sk.transform, "Score Bar Line Level 5"), MilestoneLocalSimulation.LocalThresholds[4].ToString(), "F2-14 第5档 Score = 本地阈值 150");
            Tr(FindDeep(sk.transform, "Timer") == null && FindDeep(sk.transform, "Timer Icon") == null && !SkirmishEventWindow.TimerDeadline.HasValue,
               "F2-15 ★ 无官方截止时刻 ⇒ 不建活动倒计时 Timer/Timer Icon、TimerDeadline=null（不编日期、不印 `--`、不冒充官方活动）");

            var lines = sk.ScoreBarForTest != null ? sk.ScoreBarForTest.ScoringLines : null;
            Tr(lines != null && lines.Length == 5 && lines[0] != null && lines[0].ReadyToCollectVisible
               && lines[1] != null && !lines[1].ReadyToCollectVisible,
               "F2-16 ★ 记分条按本地进度：1 胜=10分 ⇒ 第1档高亮亮、第2档灭");
            var chN = FindDeep(sk.transform, "CollectHit");
            var chWb = chN != null ? chN.GetComponent<WindowButton>() : null;
            Tr(chWb != null && chWb.Interactable, "F2-17 ★ 1 胜已达首档 ⇒ 生产窗 `Collect` 可点（改前无 Reward Display/Collect，永远领不到）");

            var prov = new LocalEventRewardBadgeProvider();
            int badgeBefore = 0; foreach (var _ in prov.CheckNotification()) badgeBefore++;
            C(badgeBefore, 1, "F2-18 领前本地回落角标可领档数 = 1（REWARDS 红点的本地贡献）");
            int goldBefore = Wallet.Of(Wallet.KeyGold), cryBefore = Wallet.Of(Wallet.KeyCrystals);
            if (chWb != null) chWb.Click();    // 与鼠标点击同一 WindowButton 派发口（Editor 无真鼠标；真鼠标实拍由运行期验收）
            C(Wallet.Of(Wallet.KeyGold), goldBefore + MilestoneLocalSimulation.LocalRewardAmounts[0],
              "F2-19 ★ 点 Collect ⇒ TryClaimLocal 真发首档 gold+" + MilestoneLocalSimulation.LocalRewardAmounts[0] + " 进本地钱包");
            C(Wallet.Of(Wallet.KeyCrystals), cryBefore, "F2-20 首档不发水晶（余额不变）");
            C(MilestoneLocalSimulation.LocalCollectedForTest, 1, "F2-21 已领档数 0→1");
            Tr(File.Exists(MilestoneLocalSimulation.StorePath), "F2-22 ★ 已领档数写盘 `skirmish_event.json`（临时目录夹具）");
            Tr(chWb != null && !chWb.Interactable, "F2-23 ★ RefreshLocalRewardState：领完唯一可领档 ⇒ Collect 变不可点");
            var snapAfter = MilestoneLocalSimulation.TakeLocalSnapshot();
            C(snapAfter.Table[0].state, GenericScoringMilestoneState.Collected, "F2-24 ★ 领后第1档状态 = Collected（已领）");
            C(snapAfter.Table[1].state, GenericScoringMilestoneState.Locked, "F2-25 第2档仍 Locked（30分/3胜才够）");
            Tr(lines != null && lines[0] != null && !lines[0].ReadyToCollectVisible, "F2-26 ★ 领后刷新：第1档高亮灭（ReadyToCollectVisible=false）");
            C(sk.VictoryCountTextForTest, "1", "F2-27 领后胜场文本仍 = 1");
            int badgeAfter = 0; foreach (var _ in prov.CheckNotification()) badgeAfter++;
            C(badgeAfter, 0, "F2-28 ★★ 领完全部可领档 ⇒ 本地回落 provider 发出 0 条（角标本地贡献 0，REWARDS 红点本地部分熄灭）");
            Tr(LocalEventRewardBadgeProvider.LastCreatedCount == 0 && LocalEventRewardBadgeProvider.LastClaimableTiers == 0 && LocalEventRewardBadgeProvider.LastCollected == 1,
               "F2-29 provider 诊断：LastCreatedCount=0 · LastClaimableTiers=0 · LastCollected=1");

            // 重启模拟（从盘重读已领档）+ 重开同一扇窗：胜场仍在 ⇒ 仍显示本地 Reward Display，不回退经典式、不重复发奖、角标仍 0
            sk.Close(); RewardsWindow.DestroySafe(sk.gameObject); sk = null;
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            C(MilestoneLocalSimulation.LocalCollectedForTest, 1, "F2-30 重启模拟：从 `skirmish_event.json` 读回已领档数 1");
            var sk2 = SkirmishEventWindow.Create(mgr);
            sk = sk2;
            mgr.OpenWindow(sk2);
            C(sk2.CurrentState, WindowState.Open, "F2-30b 重开后窗状态 Open");
            C(sk2.LastLeftModeForTest, "LocalRewardDisplay", "F2-31 重开：仍有 1 胜 ⇒ LastLeftMode 仍 LocalRewardDisplay（领完不回退经典式）");
            Tr(sk2.LocalRewardDisplayShownForTest, "F2-32 重开：LocalRewardDisplayShownForTest 仍 true");
            C(sk2.VictoryCountTextForTest, "1", "F2-33 重开：胜场文本仍 1");
            var ch2N = FindDeep(sk2.transform, "CollectHit");
            var ch2Wb = ch2N != null ? ch2N.GetComponent<WindowButton>() : null;
            Tr(ch2Wb != null && !ch2Wb.Interactable, "F2-34 重开：已无可领档 ⇒ Collect 仍不可点（不重复发奖）");
            var lines2 = sk2.ScoreBarForTest != null ? sk2.ScoreBarForTest.ScoringLines : null;
            Tr(lines2 != null && lines2[0] != null && !lines2[0].ReadyToCollectVisible && lines2[1] != null && !lines2[1].ReadyToCollectVisible,
               "F2-35 重开：第1档（已领）高亮灭、第2档（未达）高亮灭");
            int badgeAfterReopen = 0; foreach (var _ in prov.CheckNotification()) badgeAfterReopen++;
            C(badgeAfterReopen, 0, "F2-36 重开后 provider 仍 0（角标不再亮）");
        }
        catch (Exception e) { Tr(false, "F2 段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            if (sk != null) { try { if (sk.CurrentState != WindowState.Closed) sk.Close(); } catch { } RewardsWindow.DestroySafe(sk.gameObject); }
            LiveOpsLocalCatalog.FastModeEventsOverrideForTest = prevOverride;
            SkirmishEventWindow.ForceActiveEventForTest = prevForce; SkirmishEventWindow.ForceMilestoneStatesForTest = prevStates;
            if (backup != null && log != null) { log.Clear(); log.AddRange(backup); }
            if (hadGold) Wallet.Gold[Wallet.KeyGold] = keepGold; else Wallet.Gold.Remove(Wallet.KeyGold);
            if (hadCry) Wallet.Gold[Wallet.KeyCrystals] = keepCry; else Wallet.Gold.Remove(Wallet.KeyCrystals);
            try { MilestoneLocalSimulation.DeleteLocalStateForTest(); } catch { }
            MilestoneLocalSimulation.OverrideDir = prevDir;
            MilestoneLocalSimulation.ReloadLocalStateForTest();
            try { if (!string.IsNullOrEmpty(tmp) && Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        }
    }

    // ------------------------------------------------------------------ G 轮抽本地经济规则
    static void SectionG_DraftLocalEconomy()
    {
        MenuCheck.Section(_sink, "G 轮抽本地经济：重掷价目 / 退赛退款规则 / 领奖奖励表（🔶 本地自设计）");
        Tr(DraftModeWindow.ReRollCosts != null && DraftModeWindow.ReRollCosts.Length == 3, "G1 重掷价格表非空（3 档：首/中/末档沿用）");
        if (DraftModeWindow.ReRollCosts != null && DraftModeWindow.ReRollCosts.Length == 3)
        {
            C(DraftModeWindow.ReRollCosts[0], 100, "G2 第1次重掷价 = 100");
            C(DraftModeWindow.ReRollCosts[1], 150, "G3 第2次重掷价 = 150");
            C(DraftModeWindow.ReRollCosts[2], 200, "G4 第3次起价 = 200");
        }
        C(DraftModeWindow.ReRollCurrency, Wallet.KeyGold, "G5 重掷扣费货币 = 本地钱包金币（Wallet 持久）");
        var paid1 = new DraftRunSave { joinState = (int)DraftJoinState.Joined, payState = (int)DraftPayState.Premium, matchesWon = 0, matchesLost = 0 };
        C(DraftModeWindow.RefundForRun(paid1), TimedDraftLocal.PremiumCost, "G6 付费报名未开打 ⇒ 全额退 PremiumCost");
        paid1.payState = (int)DraftPayState.PremiumTen;
        C(DraftModeWindow.RefundForRun(paid1), TimedDraftLocal.PremiumTenCost, "G7 付费10连未开打 ⇒ 全额退 PremiumTenCost");
        paid1.matchesWon = 1;
        C(DraftModeWindow.RefundForRun(paid1), 0, "G8 已打过至少一场 ⇒ 不退");
        paid1.matchesWon = 0; paid1.payState = (int)DraftPayState.Free;
        C(DraftModeWindow.RefundForRun(paid1), 0, "G9 免费报名 ⇒ 不退");
        paid1.payState = (int)DraftPayState.Premium; paid1.joinState = (int)DraftJoinState.Finished;
        C(DraftModeWindow.RefundForRun(paid1), 0, "G10 已收尾（Finished）⇒ 不退");
        C(DraftModeWindow.RefundForRun(null), 0, "G11 null run ⇒ 0（不抛）");
        int g, c; DraftModeWindow.RewardForWins(0, out g, out c);
        Tr(g == DraftModeWindow.DraftRewardGoldByWins[0] && c == DraftModeWindow.DraftRewardCrystalByWins[0], "G12 0 胜奖励 = 表[0]（保底 gold " + g + "）");
        DraftModeWindow.RewardForWins(3, out g, out c);
        Tr(g == DraftModeWindow.DraftRewardGoldByWins[3] && c == DraftModeWindow.DraftRewardCrystalByWins[3], "G13 3 胜奖励 = 表[3]（gold " + g + " / crystals " + c + "）");
        DraftModeWindow.RewardForWins(99, out g, out c);
        int last = DraftModeWindow.DraftRewardGoldByWins.Length - 1;
        Tr(g == DraftModeWindow.DraftRewardGoldByWins[last] && c == DraftModeWindow.DraftRewardCrystalByWins[last], "G14 超末档胜场取末档（不越界）");
        C(DraftModeWindow.DraftRewardGoldByWins.Length, DraftModeWindow.DraftRewardCrystalByWins.Length, "G15 金/水晶奖励表等长（同一胜场下标）");
    }

    // ------------------------------------------------------------------ H 模式窗内本地账本实际数据
    static void SectionH_RankedDivisionLocalLedger()
    {
        MenuCheck.Section(_sink, "H 排位窗段位块：模式窗内展示本地排位账本实际分/名次（PlayerRankDisplay 默认不动）");
        var mgr = WindowsManager.Instance;
        if (mgr == null) { Tr(false, "H0 前提：WindowsManager.Instance 非空"); return; }
        var keepCl = RankedData.LocalLedgerSnapshotForTest(false);
        var keepFast = RankedData.LocalLedgerSnapshotForTest(true);
        var prevLast = LiveOpsEventWindow.LastOpened;
        RankedEventWindow rk = null;
        try
        {
            C(PlayerRankDisplay.Current, 7, "H1 前提：`PlayerRankDisplay.Current` 默认仍传奇7（本会话未改默认）");
            // 干净账本（无对局）⇒ 不填评分两格
            RankedData.SetLocalLedgerForTest(false, LocalRankedLedger.Fresh());
            rk = RankedEventWindow.Create(mgr); mgr.OpenWindow(rk);
            Tr(rk.CurrentState == WindowState.Open, "H2 前提：排位窗打开（干净本地账本）");
            Tr(!RankedDivisionInfo.LastLocalLedgerShown, "H3 账本无对局记录 ⇒ 评分两格保持留空（旧外观/旧断言不变）");
            rk.Close(); RewardsWindow.DestroySafe(rk.gameObject); rk = null;
            // 有真实战绩 ⇒ 填实际分/离线榜名次
            var st = LocalRankedLedger.Fresh(); st.rating = 47; st.maxRating = 47; st.wins = 3; st.losses = 1; st.streak = 1;
            RankedData.SetLocalLedgerForTest(false, st);
            rk = RankedEventWindow.Create(mgr); mgr.OpenWindow(rk);
            Tr(rk.CurrentState == WindowState.Open, "H4 前提：排位窗打开（本地经典账本 3胜1负/47分）");
            Tr(RankedDivisionInfo.LastLocalLedgerShown && RankedDivisionInfo.LastLocalLedgerRating == 47, "H5 ★ 模式窗内展示本地账本实际分 47（Global Rating）");
            var leg = FindDeep(rk.transform, "Legendary Ratings");
            string grTxt = leg != null ? TextOf(FindDeep(leg, "Global Rating"), "Individual rating value") : null;
            string posTxt = leg != null ? TextOf(FindDeep(leg, "Position"), "Individual rating value") : null;
            C(grTxt, "47", "H7 ★ `Global Rating/Individual rating value` 文本 = 本地账本实际分 `47`");
            int wantPos = LeaderboardLocalSimulation.SelfPosition(LeaderboardKind.Classic, null, true);
            C(posTxt, "#" + wantPos, "H8 ★ `Position/Individual rating value` = 本地离线模拟榜名次 `#" + wantPos + "`");
            Tr(RankedDivisionInfo.LastLocalLedgerRating != 0, "H9 读口 `LastLocalLedgerRating` 同源 47");
        }
        catch (Exception e) { Tr(false, "H 段异常：" + e.GetType().Name + "：" + e.Message); }
        finally
        {
            if (rk != null) { try { if (rk.CurrentState != WindowState.Closed) rk.Close(); } catch { } RewardsWindow.DestroySafe(rk.gameObject); }
            RankedData.SetLocalLedgerForTest(false, keepCl); RankedData.SetLocalLedgerForTest(true, keepFast);
            LiveOpsEventWindow.LastOpened = prevLast;
        }
    }

    // ------------------------------------------------------------------ I 主界面 golden 七卡（会话452 动态验收打回）
    static void SectionI_GoldenSevenCards()
    {
        MenuCheck.Section(_sink, "I 主菜单「玩」页：原版动态 golden 7 卡（两行栅格/名称/日期/几何）");
        var prevLang = Loc.Current;
        try
        {
            C(MainMenuRuntime.GoldenCardCountForTest, 7, "I1 golden 7 卡（含离线 mod 注入的 2v2/在线对战；不是旧手挑5+1）");
            string[] wantKinds = { "skirmish", "ranked", "2v2", "draft", "online", "practice", "tutorial" };
            bool kindsOk = true; for (int i = 0; i < 7; i++) if (MainMenuRuntime.GoldenCardKindForTest(i) != wantKinds[i]) kindsOk = false;
            Tr(kindsOk, "I2 列主序：小冲突/经典(ranked窗)/2v2/选秀/在线对战/练习/播放教程");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(0), "Base Game Mode Container 1x2 - Skirmish", "I3 卡0节点名");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(1), "Base Game Mode Container 1x2 - Ranked", "I4 卡1=经典卡仍挂既有排位经典入口节点（名字保留兼容旧断言）");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(2), "Base Game Mode Container 1x1 - Team2v2", "I5 卡2=2v2（离线 mod 注入卡）");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(4), "OnlineGameCard", "I6 卡4=在线对战（离线 mod 注入卡名）");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(5), "Base Game Mode Container 1x1 - Practice", "I7 卡5=练习");
            C(MainMenuRuntime.GoldenCardNodeNameForTest(6), "Base Game Mode Container 1x1 - Tutorial", "I8 卡6=播放教程");
            C(MainMenuRuntime.GoldenCardArtForTest(2), "Container_Image_Ranked", "I9 2v2 卡图复用经典 `Container_Image_Ranked`（drawData 复用经典）");
            C(MainMenuRuntime.GoldenCardArtForTest(4), "card_um_guilliman", "I10 在线对战卡图 = mod `card_um_guilliman`");

            // 几何（会话456 恢复原版 prefab 档；设计 px 1920×1080）。rows=2 first-fit（原版 FlexibleGridLayout itemSize 535×414.4 · spacing 20×20）：
            //   0 小冲突 1×2 tall → col0 rows0-1      1 经典 1×2 tall → col1 rows0-1
            //   2 2v2    1×1      → col2 row0          3 选秀 1×2 tall → col3 rows0-1
            //   4 在线   1×1      → col2 row1（补满）   5 练习 1×1 → col4 row0      6 播放教程 1×1 → col4 row1
            // 期望值全部写死原版字面量（⛔ 不从实现常量反推）：x = 205 + 555c（205/760/1315/1870/2425）；y = 182.8 + 434.4r（182.8/617.2）；w=535；h=848.8 / 414.4。
            int[] exCol = { 0, 1, 2, 3, 2, 4, 4 };
            int[] exRow = { 0, 0, 0, 0, 1, 0, 1 };
            bool[] exTall = { true, true, false, true, false, false, false };
            float[] exX = { 205f, 760f, 1315f, 1870f, 1315f, 2425f, 2425f };
            float[] exY = { 182.8f, 182.8f, 182.8f, 182.8f, 617.2f, 182.8f, 617.2f };   // 会话469订正：播放教程=col4 row1 ⇒ y=182.8+434.4=617.2（与上行 exRow[6]=1 自洽；旧182.8是456改序前残留，产品实读617.2正确）
            float[] exH = { 848.8f, 848.8f, 414.4f, 848.8f, 414.4f, 414.4f, 414.4f };
            bool rectOk = true, slotOk = true, oldSizeGone = true;
            for (int i = 0; i < 7; i++)
            {
                var r = MainMenuRuntime.GoldenCardRect(i);
                if (Mathf.Abs(r.x1 - exX[i]) > 0.05f || Mathf.Abs(r.y1 - exY[i]) > 0.05f || Mathf.Abs(r.W - 535f) > 0.01f || Mathf.Abs(r.H - exH[i]) > 0.01f) rectOk = false;
                if (Mathf.Abs(r.x2 - (exX[i] + 535f)) > 0.05f || Mathf.Abs(r.y2 - (exY[i] + exH[i])) > 0.05f) rectOk = false;
                if (MainMenuRuntime.GoldenCardColForTest(i) != exCol[i] || MainMenuRuntime.GoldenCardRowForTest(i) != exRow[i] || MainMenuRuntime.GoldenCardTallForTest(i) != exTall[i]) slotOk = false;
                if (Mathf.Abs(r.W - 412f) < 0.01f && Mathf.Abs(r.H - 319f) < 0.01f) oldSizeGone = false;
            }
            Tr(rectOk, "I11 ★ 7 卡版式矩形 = 原版尺寸 rows=2 first-fit：5 列 (205/760/1315/1870/2425) · 两行 (182.8/617.2) · 宽 535 · 高 848.8(tall)/414.4(1×1)");
            Tr(slotOk, "I11b ★ 逐卡档位/槽位：小冲突 tall col0 · 经典 tall col1 · 2v2 1×1 col2r0 · 选秀 tall col3 · 在线 1×1 col2r1 · 练习 1×1 col4r0 · 播放教程 1×1 col4r1");
            Tr(oldSizeGone && MainMenuRuntime.GoldenCardW == 535f && MainMenuRuntime.GoldenCardH == 414.4f && MainMenuRuntime.GoldenCardHTall == 848.8f
               && MainMenuRuntime.GoldenColStep == 555f && MainMenuRuntime.GoldenRowStep == 434.4f && MainMenuRuntime.GoldenRow0 == 182.8f,
               "I11c ★ 旧 mod 适配 412×319 / spacing14 不再作为生产尺寸；生产常量 = 535×(414.4|848.8) · 列步555 · 行步434.4 · 行0顶182.8");
            var r0 = MainMenuRuntime.GoldenCardRect(0); var r2 = MainMenuRuntime.GoldenCardRect(2); var r6 = MainMenuRuntime.GoldenCardRect(6);
            Tr(Mathf.Abs(r6.x2 - 2960f) <= 0.05f && r6.x2 > MainMenuRuntime.ModeViewportForTest.x2 && r6.x2 <= MainMenuRuntime.GoldenContentRight + 0.01f,
               "I12 ★ 最右卡（播放教程 col4）右缘 = 2960 > 视口右缘 1920（内容超出视口 ⇒ 必须横向滚动才能看全）；且 = GoldenContentRight");
            Tr(Mathf.Abs(r0.y2 - 1031.6f) <= 0.05f && Mathf.Abs(r2.y2 - 597.2f) <= 0.05f && Mathf.Abs(r6.y2 - 1031.6f) <= 0.05f && r0.y1 >= MainMenuRuntime.ModeViewportForTest.y1,
               "I13 ★ 竖向全部在视口内：tall 底 1031.6；1×1 行0 底 597.2 / 行1 顶 617.2 底 1031.6（顶 182.8 ≥ 视口顶 71.33）");
            Tr(Mathf.Abs(MainMenuRuntime.GoldenContentRight - 2960f) <= 0.05f && Mathf.Abs(MainMenuRuntime.ModeContentX2ForTest - MainMenuRuntime.GoldenContentRight) <= 0.01f,
               "I14 ★ `GoldenContentRight` = 2960（205 + 4×555 + 535）；`ModeContentX2` 同源 = 2960");
            var vpI = MainMenuRuntime.ModeViewportForTest;
            float maxOffI = Mathf.Max(0f, MainMenuRuntime.ModeContentX2ForTest - vpI.x2);
            Tr(Mathf.Abs(vpI.x2 - 1920f) <= 0.1f && Mathf.Abs(maxOffI - 1040f) <= 0.1f,
               "I14b ★ 横向滚动行程 = 内容右缘 2960 − 视口右缘 1920 = 最大偏移 1040px（> 0，MenuScroll 真能滚）");
            Tr(Mathf.Abs((r6.x2 - maxOffI) - vpI.x2) <= 0.1f && (r6.x1 - maxOffI) >= vpI.x1 - 0.01f && (r0.x1 - maxOffI) < vpI.x1,
               "I14c ★ 滚到 max offset 1040 后：最右卡（col4 练习/播放教程）整张落进视口（1385..1920 ⊆ 167.04..1920）；最左 col0 已滑出视口左侧");

            // 名称/日期（中文 golden 实拍）
            Loc.RestoreForTest(AvailableLanguages.Chinese);
            C(MainMenuRuntime.GoldenCardTitle(0), "小冲突", "I15 标题0=小冲突（官方 Skirmish）");
            C(MainMenuRuntime.GoldenCardTitle(1), "经典", "I16 ★标题1=经典（改前误叫排位）");
            C(MainMenuRuntime.GoldenCardTitle(2), "2v2", "I17 标题2=2v2");
            C(MainMenuRuntime.GoldenCardTitle(3), "选秀", "I18 标题3=选秀");
            C(MainMenuRuntime.GoldenCardTitle(4), "在线对战", "I19 标题4=在线对战");
            C(MainMenuRuntime.GoldenCardTitle(5), "练习", "I20 标题5=练习");
            C(MainMenuRuntime.GoldenCardTitle(6), "播放教程", "I21 ★标题6=播放教程（改前叫教学）");
            C(MainMenuRuntime.GoldenDateText(MainMenuRuntime.GoldenEnd2027Ms), "2027年2月28日", "I22 ★2027 组日期 = `2027年2月28日`（golden）");
            C(MainMenuRuntime.GoldenDateText(MainMenuRuntime.GoldenEnd2099Ms), "2099年12月31日", "I23 ★远期组日期 = `2099年12月31日`（golden）");
            long[] ends = { MainMenuRuntime.GoldenEnd2027Ms, MainMenuRuntime.GoldenEnd2027Ms, MainMenuRuntime.GoldenEnd2027Ms, MainMenuRuntime.GoldenEnd2099Ms, MainMenuRuntime.GoldenEnd2099Ms, MainMenuRuntime.GoldenEnd2099Ms, MainMenuRuntime.GoldenEnd2099Ms };
            bool endsOk = true; for (int i = 0; i < 7; i++) if (MainMenuRuntime.GoldenCardEndMsForTest(i) != ends[i]) endsOk = false;
            Tr(endsOk, "I24 结束时间分组：小冲突/经典/2v2 = 2027 组；选秀/在线对战/练习/播放教程 = 2099 组");
            Tr(MainMenuRuntime.GoldenSubtitle(0).IndexOf("结束于", StringComparison.Ordinal) >= 0 && MainMenuRuntime.GoldenSubtitle(0).IndexOf("2027年2月28日", StringComparison.Ordinal) >= 0, "I25 底部行 = 官方「结束于：」+ 日期");
            Tr(MainMenuRuntime.GoldenSubtitle(4).IndexOf("2099年12月31日", StringComparison.Ordinal) >= 0, "I26 在线对战底部行继承 Tutorial 远期日期 2099年12月31日");
            Loc.RestoreForTest(AvailableLanguages.English);
            C(MainMenuRuntime.GoldenCardTitle(1), "Classic", "I27 en 标题1=Classic");
            C(MainMenuRuntime.GoldenCardTitle(6), "Play Tutorial", "I28 en 标题6=Play Tutorial（官方词条）");
            C(MainMenuRuntime.GoldenDateText(MainMenuRuntime.GoldenEnd2027Ms), "2027-02-28", "I29 en 日期格式 2027-02-28");
        }
        finally { try { Loc.RestoreForTest(prevLang); } catch { } }
    }
}
