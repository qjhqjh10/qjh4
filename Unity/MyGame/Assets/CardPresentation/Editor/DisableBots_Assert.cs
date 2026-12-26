// DisableBots_Assert.cs — 会话447 · 设置域：General「Disable Bots」消费链断言（2026-12-27）
//
// 口径：只断**本次接线的判据与实时开关读取**；自包含 `public static void Run()`，不依赖 MainMenuScene / SettingsScene
// 宿主，不建窗口、不写玩家真设置（GeneralFlags 只在 `PersistOverride=true` 下改内存并在 finally 还原）。
// 入口：`-executeMethod DisableBots_Assert.Run`。
//
// 期望值全部来自原版静态取证（⛔ 不是拿我们自己的实现证明自己）：
//   · `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/Everguild/MatchMakerManager.cs:438-489`
//     —— `ChangeToBotBattle` 在 `modTools.CantMatchWithBots || GameStaticData.noBotsModeOn` 时只有
//        `playMode == Classic && !GameModes.IsHuman` 还放行 bot；`CanMatchWithHumans`：Classic ⇒ IsHuman，其余 ⇒ true。
//   · `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/SearchOpponentManager.cs:189-450 / 1518-1568`
//     —— 等不到人且 noBotsModeOn：`CanMatchWithHumans` 为真 ⇒ 等待 100000f，等满 `OnError("MainMenu/MatchMaking/noPlayers")`；
//        为假（Classic 且 !IsHuman）⇒ 12f，等满仍 `ChangeToBotBattle → StartBotBattle`。
//   · `Everguild/MatchMakerManager.cs:518+ MatchMakingError` + `Intro.unity` MonoBehaviour &385（`SubmitButton.mTerm = MainMenu/General/OK`）
//     —— 单钮弹窗，正文 = 上面那条 I2 键。
//   · 官方本地化：`Unity/数据/游戏数据/官方本地化_13lang.json`（= 工程 `Resources/official_loc_13lang.json`）
//     `MainMenu/MatchMaking/noPlayers`：en = Matchmaking Failed.\nYou can turn "Disable Bots" off on the settings to match against a bot. ·
//     zh = 匹配失败。（官方中文只有这一句；⛔ 不自拟译文/提示）。
using System;
using CardPresentation;
using UnityEngine;

public static class DisableBots_Assert
{
    const string P = "[DisableBots] ";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    static bool Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "  ✓ " + msg); return true; }
        Fail++; Debug.LogError(P + "  ✗ " + msg); return false;
    }

    static bool Eq(string got, string want, string what)
    {
        return Ok(got == want, what + "（期望「" + want + "」，实得「" + got + "」）");
    }

    static bool Near(float got, float want, string what)
    {
        return Ok(Mathf.Abs(got - want) <= 1e-3f, what + "（期望 " + want + "，实得 " + got + "）");
    }

    /// <summary>单独入口：`-executeMethod DisableBots_Assert.Run`。所有静态态在 finally 里按原值放回。</summary>
    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话447 · Disable Bots 消费链断言（原版判据矩阵 / 实时开关读取 / 官方提示词条）===");

        bool gfPWas = SettingsWindow.GeneralFlags.PersistOverride;
        bool gfBotsWas = SettingsWindow.GeneralFlags.DisableBots;
        bool gfNotifWas = SettingsWindow.GeneralFlags.DisableNotifications;
        bool gfTouchWas = SettingsWindow.GeneralFlags.TouchInput;

        try
        {
            // ============================================================ A · 原版 CanMatchWithHumans
            Debug.Log(P + "--- A · 原版 `CanMatchWithHumans`：只有 Classic 看 `IsHuman`，其余模式恒可配真人 ---");
            Ok(!SearchFallbackPolicy.CanMatchWithHumans(PlayModes.Classic, false),
               "A1 `Classic` + `IsHuman=false` ⇒ `CanMatchWithHumans=false`（新号/未证明为人时原版只给 12s bot 支）");
            Ok(SearchFallbackPolicy.CanMatchWithHumans(PlayModes.Classic, true),
               "A2 `Classic` + `IsHuman=true` ⇒ true");
            Ok(SearchFallbackPolicy.CanMatchWithHumans(PlayModes.Skirmish, false),
               "A3 `Skirmish(13)` + `IsHuman=false` ⇒ true（非 Classic 不看 IsHuman）");
            Ok(SearchFallbackPolicy.CanMatchWithHumans(PlayModes.Skirmish, true), "A4 `Skirmish(13)` + `IsHuman=true` ⇒ true");
            Ok(SearchFallbackPolicy.CanMatchWithHumans(PlayModes.ClosedDeck, false), "A5 `ClosedDeck(7)`（轮抽）⇒ true（原版非 Classic）");
            Ok(SearchFallbackPolicy.CanMatchWithHumans(PlayModes.Duel, false), "A6 `Duel(1)`（好友挑战）⇒ true（原版非 Classic）");

            // ============================================================ B · Disable Bots 关：一律照旧
            Debug.Log(P + "--- B · `Disable Bots=false`：三组组合都不拦，等待/去向保持原样 ---");
            foreach (var pm in new[] { PlayModes.Skirmish, PlayModes.Classic })
                foreach (bool human in new[] { false, true })
                {
                    string tag = pm + "/IsHuman=" + human;
                    Ok(!SearchFallbackPolicy.IsBotFallbackBlocked(pm, human, false), "B `" + tag + "` + 开关关 ⇒ 不拦");
                    Near(SearchFallbackPolicy.EffectiveWaitSeconds(pm, human, false, 12f), 12f, "B `" + tag + "` + 开关关 ⇒ 等待仍 12s（有效秒数）");
                    Ok(SearchFallbackPolicy.ActionWhenWaitExpires(pm, human, false) == SearchFallbackPolicy.WaitExpiryAction.BotFallback,
                       "B `" + tag + "` + 开关关 ⇒ 等满转 bot（`OnSearchDone` → `StartBotBattle`）");
                }
            Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.Skirmish, false, false, 1f), 1f,
                 "B 开关关 ⇒ 调用方原秒数原样保留（练习带指定对手的 1s 档也不受策略影响 —— 虽然练习根本不传策略）");

            // ============================================================ C · Disable Bots 开：按原版矩阵
            Debug.Log(P + "--- C · `Disable Bots=true`：只拦 `CanMatchWithHumans=true` 的那几格 ---");
            foreach (bool human in new[] { false, true })
            {
                string tag = "Skirmish/IsHuman=" + human;
                Ok(SearchFallbackPolicy.IsBotFallbackBlocked(PlayModes.Skirmish, human, true), "C1 `" + tag + "` + 开关开 ⇒ **拦**（不转 bot）");
                Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.Skirmish, human, true, 12f), 100000f,
                     "C2 `" + tag + "` + 开关开 ⇒ 等待改成原版 **100000s**（不是 12s、不是立刻取消）");
                Ok(SearchFallbackPolicy.ActionWhenWaitExpires(PlayModes.Skirmish, human, true) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError,
                   "C3 `" + tag + "` + 开关开 ⇒ 等满 `OnError(MainMenu/MatchMaking/noPlayers)` 单钮弹窗（不调 OnSearchDone）");
            }
            Ok(SearchFallbackPolicy.IsBotFallbackBlocked(PlayModes.Classic, true, true), "C4 `Classic` + `IsHuman=true` + 开关开 ⇒ **拦**");
            Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.Classic, true, true, 12f), 100000f, "C5 同上 ⇒ 等待 100000s");
            Ok(SearchFallbackPolicy.ActionWhenWaitExpires(PlayModes.Classic, true, true) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError,
               "C6 同上 ⇒ 等满 noPlayers 提示、不转 bot");

            Ok(!SearchFallbackPolicy.IsBotFallbackBlocked(PlayModes.Classic, false, true),
               "C7 `Classic` + `IsHuman=false` + 开关开 ⇒ **不拦**（照原版 `ChangeToBotBattle`: Classic 且非人仍放行 bot）");
            Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.Classic, false, true, 12f), 12f,
                 "C8 同上 ⇒ 等待仍 12s（原版 `!CanMatchWithHumans` 支先返回 12.0f）");
            Ok(SearchFallbackPolicy.ActionWhenWaitExpires(PlayModes.Classic, false, true) == SearchFallbackPolicy.WaitExpiryAction.BotFallback,
               "C9 同上 ⇒ 等满照旧转 bot（`ChangeToBotBattle` 的 Classic 非人支）");

            Ok(SearchFallbackPolicy.IsBotFallbackBlocked(PlayModes.ClosedDeck, false, true), "C10 `ClosedDeck(7)` + 开关开 ⇒ **拦**（原版非 Classic 受约束）");
            Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.ClosedDeck, false, true, 12f), 100000f, "C11 同上 ⇒ 100000s");
            Ok(SearchFallbackPolicy.ActionWhenWaitExpires(PlayModes.ClosedDeck, false, true) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError,
               "C12 同上 ⇒ 等满 noPlayers（复刻轮抽本来就没有转 bot 分支，见交付报告边界）");

            Ok(SearchFallbackPolicy.IsBotFallbackBlocked(PlayModes.Duel, false, true), "C13 `Duel(1)` + 开关开 ⇒ 原版判据上**拦**（CanMatchWithHumans 恒真）");
            Near(SearchFallbackPolicy.EffectiveWaitSeconds(PlayModes.Duel, false, true, 12f), 100000f, "C14 同上 ⇒ 100000s（原版 Duel 不论开关都是 100000s 支）");
            Ok(SearchFallbackPolicy.ActionWhenWaitExpires(PlayModes.Duel, false, true) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError,
               "C15 同上 ⇒ 等满 noPlayers（复刻好友挑战走 P2P，不经过本策略，见交付报告）");

            // ⚠️ 练习（OfflinePractice）不走策略不是靠上面这几个纯函数证明的：原版 `PracticeModePopup → StartMatch` 直连 bot、
            //    不读 `noBotsModeOn`；复刻里它调 `BeginSearch()` 不传策略实参，故下面的运行时读口与它无关（报告「不受约束」一节）。

            // ============================================================ D · 实时开关读取（只写内存，不写 PlayerPrefs）
            Debug.Log(P + "--- D · 实时读取 `SettingsWindow.GeneralFlags.DisableBots`（`PersistOverride=true`，只改内存）---");
            int prefsWas = PlayerPrefs.GetInt(SettingsWindow.GeneralFlags.BotsPrefKey, 0);
            SettingsWindow.GeneralFlags.PersistOverride = true;
            SettingsWindow.GeneralFlags.RestoreForTest(false, gfNotifWas, gfTouchWas);       // 内存清零（⛔ 不动盘）

            Ok(!SearchFallbackPolicy.RuntimeIsBotFallbackBlocked(PlayModes.Skirmish), "D1 开关内存值 false ⇒ `RuntimeIsBotFallbackBlocked(Skirmish)=false`");
            Near(SearchFallbackPolicy.RuntimeWaitSeconds(PlayModes.Skirmish, 12f), 12f, "D2 开关内存值 false ⇒ `RuntimeWaitSeconds(Skirmish,12)=12`");
            Ok(SearchFallbackPolicy.RuntimeActionWhenWaitExpires(PlayModes.Skirmish) == SearchFallbackPolicy.WaitExpiryAction.BotFallback,
               "D3 开关内存值 false ⇒ 等满去向 = BotFallback");
            Ok(!SearchFallbackPolicy.RuntimeIsBotFallbackBlocked(PlayModes.Classic),
               "D4 开关内存值 false ⇒ Classic 也不拦（且短路，不必读 `GameModes.IsHuman`）");

            SettingsWindow.GeneralFlags.DisableBots = true;                                  // ⚠️ PersistOverride=true ⇒ Save() 直接 return，不落 PlayerPrefs
            Ok(SearchFallbackPolicy.RuntimeIsBotFallbackBlocked(PlayModes.Skirmish), "D5 把 DisableBots 内存值翻 true ⇒ Skirmish 立刻被拦（真读开关，不是死常量）");
            Near(SearchFallbackPolicy.RuntimeWaitSeconds(PlayModes.Skirmish, 12f), 100000f, "D6 同上 ⇒ `RuntimeWaitSeconds(Skirmish,12)=100000`（起手等待被覆盖）");
            Near(SearchFallbackPolicy.RuntimeWaitSeconds(PlayModes.Skirmish, 1f), 100000f, "D7 同上 ⇒ 任何既有等待秒数都被原版 100000f 覆盖（若传了策略）");
            Ok(SearchFallbackPolicy.RuntimeActionWhenWaitExpires(PlayModes.Skirmish) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError,
               "D8 同上 ⇒ 等满去向 = NoPlayersError（Tick 到点实时再判一次）");
            Ok(PlayerPrefs.GetInt(SettingsWindow.GeneralFlags.BotsPrefKey, 0) == prefsWas,
               "D9 `PersistOverride=true` 下翻开关 ⇒ `PlayerPrefs[\"DisableBots\"]` 未被写（自检不碰玩家真设置）");

            SettingsWindow.GeneralFlags.DisableBots = false;
            Near(SearchFallbackPolicy.RuntimeWaitSeconds(PlayModes.Skirmish, 12f), 12f, "D10 翻回 false ⇒ Skirmish 等待恢复 12s");
            Ok(SearchFallbackPolicy.RuntimeActionWhenWaitExpires(PlayModes.Skirmish) == SearchFallbackPolicy.WaitExpiryAction.BotFallback,
               "D11 翻回 false ⇒ 等满恢复 BotFallback");

            // ============================================================ E · 官方提示文案 / 键 / 常量
            Debug.Log(P + "--- E · 官方提示：键 / 按钮 / 官方 13 语言表原文（⛔ 不自拟）---");
            Eq(SearchingMatchPopup.NoPlayersTerm, "MainMenu/MatchMaking/noPlayers", "E1 原版 `OnError` 的 I2 键 = `MainMenu/MatchMaking/noPlayers`");
            Eq(SearchingMatchPopup.SubmitTerm, "MainMenu/General/OK", "E2 原版 `MatchMakerManager.SubmitButton.mTerm` = `MainMenu/General/OK`");
            Ok(Loc.HasAnyTerm(SearchingMatchPopup.NoPlayersTerm), "E3 `Loc.HasAnyTerm(noPlayers)` = true（官方表能取到，不会把键名印到屏上）");
            Eq(Loc.Lang13Of(SearchingMatchPopup.NoPlayersTerm, "en"),
               "Matchmaking Failed.\nYou can turn \"Disable Bots\" off on the settings to match against a bot.",
               "E4 官方 EN 原文逐字（官方本地化_13lang.json）");
            Eq(Loc.Lang13Of(SearchingMatchPopup.NoPlayersTerm, "zh"), "匹配失败。", "E5 官方 zh-CN 原文逐字（官方中文只有这一句，照原表不自拟）");
            string zhNow = Loc.T(SearchingMatchPopup.NoPlayersTerm);
            Ok(!string.IsNullOrEmpty(zhNow) && zhNow != SearchingMatchPopup.NoPlayersTerm, "E6 `Loc.T(noPlayers)` 非空且不是键名本身（实得「" + zhNow + "」）");
            Ok(Loc.HasAnyTerm(SearchingMatchPopup.SubmitTerm), "E7 `Loc.HasAnyTerm(MainMenu/General/OK)` = true（原版那颗 `SubmitButton` 的文案取得到）");
            Near(SearchFallbackPolicy.NoBotsWaitSeconds, 100000f, "E8 策略常量 `NoBotsWaitSeconds` = 原版机器码/反编译里的 1e+05f");
            Near(SearchingMatchPopup.WaitForOpponentSeconds, 12f, "E9 既有 `WaitForOpponentSeconds` 仍 = 原版「不能匹配真人」12.0f（未被误改）");
        }
        catch (Exception e)
        {
            Ok(false, "Disable Bots 断言抛异常（前面已过的仍计数；本项为红）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            SettingsWindow.GeneralFlags.RestoreForTest(gfBotsWas, gfNotifWas, gfTouchWas);   // 内存原值放回
            SettingsWindow.GeneralFlags.PersistOverride = gfPWas;
            Debug.Log(P + $"=== 合计：{Pass} 通过 / {Fail} 失败 ===" + (Fail == 0 ? " ✅" : " ❌ 有红项，见上面 ✗"));
        }
    }
}
