// ProfileDataAssertE13.cs — 执行代理 `E13`（2026-10-24）的断言宿主
//
// 本文件**只放断言**（⛔ 不改产品行为、不建场景、不进 `Editor/BattleScene.cs`）。
// 调用方式（主对话在宿主收尾处加两行，想并进总数就带后一行）：
//
//     ProfileDataAssertE13.Run();
//     pass += ProfileDataAssertE13.Pass; fail += ProfileDataAssertE13.Fail;
//
// ==================================================================
//  三件覆盖的内容（判据逐条写在每条断言的消息里）
// ------------------------------------------------------------------
//  A. **成就进度真写点**（`BattleDriver.AwardBattleAchievements`）：
//     · 按**原版 challenge 原文**找到对应的 `Ach_N`（数据 = `Resources/profile_cosmetics.json` 资产真数）；
//     · 打督军伤害 / 拿骷髅 / 涨信仰 ⇒ 各自那条成就**累加**（不是覆盖）；
//     · 0 值不写；**单机局不算「Multiplayer」那两条**（灭自证：那条闸真的在）；
//     · 真联机排位局才 +1（播放数 / 胜场）。
//  B. **对局历史落盘 / 重载往返**：写 → 清内存 → 从盘读回 ⇒ 条数、字段、录像名一致；
//     超过 `ReplayStore.MaxKept`（50）从最旧删。
//  C. **旧录像可见（兜底行）**：本表空、盘上有录像 ⇒ `BattleLogData.DisplayRows()` 仍列得出
//     且 `ReplayStore.Load()` 读得回来（= 行上那颗回放钮走的就是这一条）；同名的真记录不会重复列。
//
//  D. 🆕 **成就跨档提示**（2026-10-28 `B89-E16` 追加，账 `个人资料_成就_排行:29`）：
//     跨一档 ⇒ `AchievementMilestoneToast` 弹一条；文案 = 官方格式串 + 称号 + 档；
//     **勋章图 = `defaultTierIcon[tier-1]`**（档 1..5 ↔ `medal1..5`，证据 → `AchievementsManager__GetIconByTier.c`
//     + `assetripper_out/…/Intro.unity:7141`）；通道 = `ToastNotificationController`（⛔ 不是 `MessageToast`/错误横幅）。
//
// ⚠️ **不碰玩家真档**：B/C 都把 `OverrideDir` 指到临时目录；A 把 `ProfileData.SavePathOverrideForTest`
//    指到临时文件（虽然批处理本来就不落盘 —— 双保险）。
// 🔴 **删档类调用的顺序（2026-10-24 热修 `E11`）**：`ReplayStore.ResetForTest()` 是**删文件**的 ——
//    调它的时候 `OverrideDir` **必须还指着临时目录**，调完才还原 `OverrideDir`（见 `finally` 里那段注）。
//    ⛔ 顺序反了 = 删掉玩家的真录像（10-24 事故，证据 → `资料/普查产出_1024c/RE1_战斗回放完整审查.md` B1）。
// ==================================================================
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using CardPresentation.Net;      // `MsgStart`（录像头）
using UnityEngine;

public static class ProfileDataAssertE13
{
    const string P = "[E13] ";

    /// <summary>本类这一趟的通过 / 失败数（主对话想并进宿主的合计数就加这两格）。</summary>
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        string tmp = null;
        try
        {
            tmp = Path.Combine(Path.GetTempPath(), "wf_e13_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);

            // A 节：成就写点（临时存档路径 —— 批处理本来就不写盘，这里是双保险）
            ProfileData.SavePathOverrideForTest = Path.Combine(tmp, "profile.json");
            RunAchievementWritePoints();

            // D 节：成就**跨档提示**（B89-E16 追加；在同一份临时存档上跑，阈值真跨得过）
            RunAchievementMilestoneToast();

            // E 节：🆕 2026-12-26（会话440）成就描述本地化 + 进度口径（原版 LocalizedText / NextMilestone / slider）
            RunAchievementLocalizationAndProgress();

            // F 节：🆕 2026-12-26（会话440）头像/头衔原版显示顺序（catalog 源序 ord + 原版稳定两键）
            RunCosmeticOrderViews();

            // B 节：对局历史落盘
            RunBattleLogPersistence(Path.Combine(tmp, "battlelog"));

            // C 节：录像兜底
            RunReplayFallback(Path.Combine(tmp, "battlelog_empty"), Path.Combine(tmp, "replays"));
        }
        catch (System.Exception e)
        {
            Ok(false, "断言宿主抛异常（后面的条目没跑完）：" + e);
        }
        finally
        {
            // ---------------- 收尾：把改写口全部还回去、删临时目录 ----------------
            // 🔴 **顺序照 `Editor/NetSelfTest.cs:925-929`**：两个 `ResetForTest()` 必须在
            //    **`OverrideDir` 还指着临时目录**的时候调，**然后**才还原 `OverrideDir`。
            //    ⛔ 顺序反了 = 删掉玩家的真录像 —— 2026-10-24 就是这么丢的：原来这里是
            //    `ReplayStore.OverrideDir = null;` 在前、`ReplayStore.ResetForTest();` 在后 ⇒
            //    `ReplayStore.Dir` 落回 `persistentDataPath/WarpforgeReplays`（🆕 2026-11-03 B128 起 = `SaveRoot.Path/WarpforgeReplays`）⇒ 整目录被清空（而且当时一声不响）。
            //    证据与善后 → `资料/普查产出_1024c/RE1_战斗回放完整审查.md` B1；
            //    `ReplayStore.ResetForTest` 现在另有「没设 `OverrideDir` 就拒绝」的硬挡兜底（B2）。
            //    ⚠️ `BattleLogData.ResetForTest()` 是「清内存 + 从盘重读」，同样要**还在临时目录上**时读 ——
            //       否则读进来的是玩家的真对战记录（不是删，但自检不该碰它；`BattleLogData.StoreOn` 那道门只管写）。
            if (!string.IsNullOrEmpty(ReplayStore.OverrideDir)) ReplayStore.ResetForTest();
            if (!string.IsNullOrEmpty(BattleLogData.OverrideDir)) BattleLogData.ResetForTest();
            ReplayStore.OverrideDir = null;
            BattleLogData.OverrideDir = null;
            ProfileData.SavePathOverrideForTest = null;
            try { if (tmp != null && Directory.Exists(tmp)) Directory.Delete(tmp, true); }
            catch (System.Exception e) { Debug.LogWarning(P + "临时目录没删干净（不影响断言）：" + e.Message); }
        }
        Debug.Log(P + $"=== E13 合计：{Pass} 通过 / {Fail} 失败 ===");
    }

    // ==================================================================
    //  断言小工具（与 `E4` / `E7` 同形：本类自己记一份 Pass/Fail）
    // ==================================================================
    static bool Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + $"   ✓ {msg}"); return true; }
        Fail++; Debug.LogError(P + $"   ✗ {msg}"); return false;
    }

    static bool Eq<T>(T got, T want, string msg)
    {
        return Ok(EqualityComparer<T>.Default.Equals(got, want), msg + $"（实得 {got} / 期望 {want}）");
    }

    static ProfileData.Achievement AchById(string id)
    {
        var all = ProfileData.Achievements;
        for (int i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i];
        return null;
    }

    // ==================================================================
    //  A · 成就写点
    // ==================================================================
    static void RunAchievementWritePoints()
    {
        Debug.Log(P + "--- A · 成就进度真写点 ---");

        // ---- A0 键绑对了没有（期望值来自**资产真数**，不是我们自己的常量）----
        if (!Ok(ProfileData.Loaded && ProfileData.Achievements.Count > 0, "A0（前提）成就清单读进来了（profile_cosmetics.json）"))
            return;

        Eq(ProfileData.FindIdByChallenge(ProfileData.ChallengeDamageToWarlord), "Ach_1",
           "A0 `Damage To Warlord` 绑到 Ach_1");
        Eq(ProfileData.FindIdByChallenge(ProfileData.ChallengeCollectSkulls), "Ach_19",
           "A0 `Collect Skulls` 绑到 Ach_19");
        Eq(ProfileData.FindIdByChallenge(ProfileData.ChallengeGainFaith), "Ach_63",
           "A0 `Gain Faith` 绑到 Ach_63");
        Eq(ProfileData.FindIdByChallenge(ProfileData.ChallengeRankedPlayed), "Ach_37",
           "A0 `Play Ranked Multiplayer Matches` 绑到 Ach_37");
        Eq(ProfileData.FindIdByChallenge(ProfileData.ChallengeRankedWon), "Ach_38",
           "A0 `Win Ranked Multiplayer Matches` 绑到 Ach_38");

        var ach1 = AchById("Ach_1");
        Ok(ach1 != null && ach1.Thresholds != null && ach1.Thresholds.Length == 5 && ach1.Thresholds[0] == 1000,
           "A0 Ach_1 的阈值 = 资产真数（5 档、首档 1000）—— 证明绑到的是「Slay the Warlord」那条，不是同名别的");

        // ---- A1 打督军伤害 → Ach_1 累加 ----
        int b1 = ProfileData.AchievementValue("Ach_1");
        int b19 = ProfileData.AchievementValue("Ach_19");
        int b63 = ProfileData.AchievementValue("Ach_63");
        // 🆕 2026-10-25（`X2`）：形参换新版（模式 + 阵营），`rankedNetMatch` 那个布尔**已删**（判据 §F2）。
        //   这里用 `OfflinePractice`（**非**排位/轮抽）⇒ 只验「督军伤害 / 骷髅 / 信仰」这三条。
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0,
                                             damageToEnemyWarlord: 120, skullsCollected: 3,
                                             faithGained: 7, mode: RuleEngine.GameMode.OfflinePractice,
                                             faction: "Ultramarines", won: true, replay: false);
        Eq(ProfileData.AchievementValue("Ach_1"), b1 + 120, "A1 打督军 120 伤害 ⇒ `Damage To Warlord` +120");
        Eq(ProfileData.AchievementValue("Ach_19"), b19 + 3, "A1 拿了 3 颗骷髅 ⇒ `Collect Skulls` +3");
        Eq(ProfileData.AchievementValue("Ach_63"), b63 + 7, "A1 涨了 7 点信仰 ⇒ `Gain Faith` +7");

        // ---- A2 第二次结算 = **累加**（灭自证：写成覆盖的话这条会红）----
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0, 30, 1, 2,
                                             RuleEngine.GameMode.OfflinePractice, "Ultramarines", false, false);
        Eq(ProfileData.AchievementValue("Ach_1"), b1 + 150, "A2 再打 30 ⇒ **累加**成 +150（⛔ 不是覆盖成 30）");
        Eq(ProfileData.AchievementValue("Ach_19"), b19 + 4, "A2 再拿 1 颗 ⇒ 累计 +4");
        Eq(ProfileData.AchievementValue("Ach_63"), b63 + 9, "A2 再涨 2 点信仰 ⇒ 累计 +9");

        // ---- A3 0 值不写（也不落盘）----
        int c1 = ProfileData.AchievementValue("Ach_1");
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0, 0, 0, 0,
                                             RuleEngine.GameMode.OfflinePractice, "Ultramarines", false, false);
        Eq(ProfileData.AchievementValue("Ach_1"), c1, "A3 全 0 的一局 ⇒ 进度一动不动");

        // ---- A4 🔴 **2026-10-25（`X2`）口径变更（判据 §F2，主对话裁断）** ----
        //    原版 `GamesPlayed__OnTrigger.c` 判的是**模式**（`IRankedEvent` / `IDraftEvent` 的运行时类型），
        //    **没有「对手是不是真人」这一条** ⇒ 单机排位（`Classic`）也算。
        //    （改前 E13 这里断的是「单机局**不**涨」—— 那条口径已按原版推翻，见判据 §F2。）
        int r37 = ProfileData.AchievementValue("Ach_37");
        int r38 = ProfileData.AchievementValue("Ach_38");
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0, 0, 0, 0,
                                             RuleEngine.GameMode.Classic, "Ultramarines", true, false);
        Eq(ProfileData.AchievementValue("Ach_37"), r37 + 1, "A4 单机**排位**（`Classic`）⇒ `Play Ranked…` +1（★ 原版判模式、不判对手是不是人）");
        Eq(ProfileData.AchievementValue("Ach_38"), r38 + 1, "A4 那一局赢了 ⇒ `Win Ranked…` +1");

        // ---- A5 ★ 灭自证：**非**排位/轮抽的模式 ⇒ 两条都不涨（证明涨的不是「什么局都加」）----
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0, 0, 0, 0,
                                             RuleEngine.GameMode.OfflinePractice, "Ultramarines", true, false);
        Eq(ProfileData.AchievementValue("Ach_37"), r37 + 1, "A5 ★ `OfflinePractice` ⇒ `Play Ranked…` **不动**");
        Eq(ProfileData.AchievementValue("Ach_38"), r38 + 1, "A5 ★ 同上 ⇒ `Win Ranked…` **不动**");

        // ---- A5b 输了 ⇒ `Win Ranked…` 不动（灭自证：不是「玩了就加」）----
        BattleDriver.AwardBattleAchievements(new RuleEngine.AchievementTally(), 0, 0, 0, 0,
                                             RuleEngine.GameMode.Classic, "Ultramarines", false, false);
        Eq(ProfileData.AchievementValue("Ach_37"), r37 + 2, "A5b 再打一局排位（输了）⇒ `Play Ranked…` 仍 +1");
        Eq(ProfileData.AchievementValue("Ach_38"), r38 + 1, "A5b 输了 ⇒ `Win Ranked…` 不动（灭自证）");

        // ---- A6 写进去的值在「档位 / 积分」那一侧算得出来（接口贯通）----
        int tier = ProfileData.AchievementTierOf(ach1);
        Ok(tier >= 1 && tier <= 5, "A6 写点之后 `AchievementTierOf` 落在 1..5（实得 " + tier + "）");
    }

    // ==================================================================
    //  E · 🆕 会话440：成就描述本地化（D4-LOC-001..005）+ 进度条口径（D4-ACH-003）
    //  原版判据：`Achievement.LocalizedText = string.Format(GetTranslation("Achievements/<id>"), NextMilestone.targetValue)`；
    //  `NextMilestone = FirstOrDefault(targetValue > HighestValue) ?? Last`；`TargetTier = IndexOf(NextMilestone)+1`；
    //  `AchievementContainer.OnInitialize`：`slider.maxValue = NextMilestone.targetValue; slider.value = CurrentValue`。
    //  （反编译出处见 `取证/会话439/D4/原版静态取证.md` §四；官方译文见 `Resources/official_names.json`。）
    // ==================================================================
    static void RunAchievementLocalizationAndProgress()
    {
        Debug.Log(P + "--- E · 成就描述本地化与进度口径（会话440） ---");
        var a17 = AchById("Ach_17"); var a18 = AchById("Ach_18"); var a20 = AchById("Ach_20");
        if (!Ok(a17 != null && a18 != null && a20 != null, "E0（前提）Ach_17/18/20 三条都在清单里")) return;
        Eq(a17.Challenge, "连续登录{0}天", "E1 Ach_17 保留官方中文**模板**（旧码在这里退回英文 `Log in counter`）");
        Eq(a18.Challenge, "连续登录{0}天", "E1 Ach_18 保留官方中文模板（旧码退回 `Log in consecutively `）");
        Eq(a20.Challenge, "在选秀比赛中达到{0}胜利", "E1 Ach_20 保留官方中文模板（旧码退回 `Victories in Draft`）");
        // 临时档全新 ⇒ 三条 Highest=0 ⇒ NextMilestone 首档（30 / 7 / 3）
        Eq(ProfileData.AchievementDescriptionOf(a17), "连续登录30天", "E2 零进度 Ach_17 上屏 = 连续登录30天（首档 30 填入）");
        Eq(ProfileData.AchievementDescriptionOf(a18), "连续登录7天", "E2 零进度 Ach_18 上屏 = 连续登录7天（首档 7 填入）");
        Eq(ProfileData.AchievementDescriptionOf(a20), "在选秀比赛中达到3胜利", "E2 零进度 Ach_20 上屏 = 在选秀比赛中达到3胜利（首档 3 填入）");
        // Ach_18 阈值 [7,14,28,90,180]：写到 14 ⇒ 首个 >14 的档 = 28
        ProfileData.SetAchievementValue("Ach_18", 14);
        Eq(ProfileData.AchievementDescriptionOf(a18), "连续登录28天", "E3 Ach_18 进度 14 ⇒ 下一档 28 填入描述");
        // Ach_20 阈值 [3,6,8,10,12]：写到 4 ⇒ Highest=4 ⇒ NextMilestone=6（第 2 档）
        ProfileData.SetAchievementValue("Ach_20", 4);
        Eq(ProfileData.AchievementTierOf(a20), 2, "E4 Ach_20 进度 4：越过首档 3 ⇒ TargetTier=2");
        Eq(ProfileData.AchievementDescriptionOf(a20), "在选秀比赛中达到6胜利", "E4 描述换成下一档 6");
        Ok(System.Math.Abs(ProfileData.AchievementProgress01(a20, 2) - 4f / 6f) < 1e-4f,
           "E5 进度条填充 = Current 4 ÷ NextMilestone.max 6 = 0.6667（原版 0→本档总阈值；旧「段内归一」得 (4−3)/(6−3)=0.3333）实得 "
           + ProfileData.AchievementProgress01(a20, 2).ToString("F4"));
        // Highest≠Current：SetAchievementValue 把它改回 1（不触发任何累加）⇒ Highest 仍 4 ⇒ 档位/下一档仍按 4 选，滑块值按 Current=1
        ProfileData.SetAchievementValue("Ach_20", 1);
        Eq(ProfileData.AchievementTierOf(a20), 2, "E6 Current=1 但 Highest=4 ⇒ NextMilestone 仍第 2 档（原版用 HighestValue 找档）");
        Eq(ProfileData.AchievementDescriptionOf(a20), "在选秀比赛中达到6胜利", "E6 描述阈值仍 6（不随 Current 回落）");
        Ok(System.Math.Abs(ProfileData.AchievementProgress01(a20, 2) - 1f / 6f) < 1e-4f,
           "E6 滑块值 = CurrentValue 1 ÷ max 6 = 0.1667（实得 " + ProfileData.AchievementProgress01(a20, 2).ToString("F4") + "）");
        // 全档达成：Ach_17 阈值 [30,60,90,180,365]，写 400 ⇒ NextMilestone=Last(365)，Tier=5，填充封顶 1
        ProfileData.SetAchievementValue("Ach_17", 400);
        Eq(ProfileData.AchievementTierOf(a17), 5, "E7 Ach_17 进度 400 全达 ⇒ TargetTier=5（最后一档）");
        Eq(ProfileData.AchievementDescriptionOf(a17), "连续登录365天", "E7 全达后描述取最后一档 365");
        Ok(ProfileData.AchievementProgress01(a17, 5) >= 0.9999f, "E7 进度 400 ≥ max 365 ⇒ 填充 1（视觉满条封顶）");
        // 还原三条临时进度（Highest 只在内存里，随临时档丢弃）
        ProfileData.SetAchievementValue("Ach_17", 0);
        ProfileData.SetAchievementValue("Ach_18", 0);
        ProfileData.SetAchievementValue("Ach_20", 0);
    }

    // ==================================================================
    //  F · 🆕 会话440：头像/头衔原版显示顺序（D4-AVATAR-002..007 / D4-TITLE-001..006 实证范围）
    //  判据：`取证/会话440/D4_order/原版排序取证.md` §六 §七。原版源序 = Addressables `cosmetics` 桶序 = uniqueId 升序
    //  （取证写成每条 `ord`）；头像 `OrderBy(!IsUnlocked).ThenBy(cardArmy)` 稳定、头衔 `OrderByDescending(IsUnlocked).ThenBy(cardArmy)` 稳定。
    //  🔶离线夹具：全解锁（用户 2026-09-17 口径）+ 无隐藏（远端 FeatureConfig 静态取不到）⇒ 全解锁视图只剩 cardArmy ↑ 再 ord ↑。
    //  ⛔ 期望表**写死原版实证的 uniqueId 序列**（不读实现常量/不读生成器）。
    // ==================================================================
    static readonly string[] _expAvatarHead15 = {
        "0c3168615ceea4cf6aefe4e01f2af4a7", "1e37d0badcd16ad44940faf16479911e", "28574c62ebc3149708b8ed7984de5a14",
        "2b5b54e60749c471490b3cd96687acea", "2c8553c89fcce0945ba96d5e040910eb", "2fa11f56b16e912459b2c9ba6db73247",
        "339b34310be10e54d942b61a8a5200e3", "3a65e0454212c48d0a1c03a500b83262", "4b9ba5e31e16a49e28ff40ef14527892",
        "50be05ef5acc04e45b4602509f222e7b", "53444d8a5e6e12840a5996cd7ba7231b", "587022c4d5ced4389a98b0b12f64954b",
        "616be8c43312a774caf2bf11db162451", "62d5b5963212f9e4bb0df75a206c50ce", "66cfa253088624c48b8be3159d3c4187" };
    static readonly string[] _expTitleHead12 = {
        "0834f36ddcb51844bae1e3a11bf0afc1", "13876e78f1210534cb709ba66b4eeb9f", "2d27ce49c21f03946a02dadae47d82f8",
        "474fb885999314a4888b09648fdeef4a", "4c742970ea150a84c845f2fbbc32f240", "6106f206aabd294489abc24896ae9fb5",
        "6ab80938c684b324fbb77b443894b2fc", "93608b2e1b505fd4b91ce4f420e49bd2", "ab395cbf3d80e6048bd75d3bc06dfe97",
        "b140f7e726b372f4a8f1b092ec2e3798", "b1ffce6d249a9c3488ccafa02cd0cbaa", "bb26af09dcbf97d46b5890d8c9fa28ea" };

    static void RunCosmeticOrderViews()
    {
        Debug.Log(P + "--- F · 头像/头衔原版显示顺序（会话440） ---");
        var av = ProfileData.Avatars; var ti = ProfileData.Titles;
        // F0 元数据（生成器新抽的原版 SO 字段）
        int badMeta = 0, ordSeen = 0;
        for (int i = 0; i < av.Count; i++)
        {
            var it = av[i];
            if (it.InInventory != 1 || (it.Show != 5 && it.Show != 10) || it.Ord < 0 || it.Ord >= av.Count) badMeta++;
            ordSeen |= 1 << 0;
        }
        var seenOrdA = new HashSet<int>();
        for (int i = 0; i < av.Count; i++) if (!seenOrdA.Add(av[i].Ord)) badMeta++;
        for (int i = 0; i < ti.Count; i++)
        {
            var it = ti[i];
            if (it.InInventory != 1 || (it.Show != 5 && it.Show != 10) || it.Ord < 0 || it.Ord >= ti.Count) badMeta++;
        }
        var seenOrdT = new HashSet<int>();
        for (int i = 0; i < ti.Count; i++) if (!seenOrdT.Add(ti[i].Ord)) badMeta++;
        Eq(badMeta, 0, "F0 元数据：469 头像 + 462 头衔的 inv∈{1} · show∈{Show5,OnlyIfOwned10} · ord 为 0..n-1 的排列（生成器会话440 回补）");
        // F1 旧存档下标兼容：JSON 数组顺序冻结为旧版（规范表）—— 下标语义没被重排破坏
        Eq(av.Count, 469, "F1 规范头像表仍 469 条");
        Eq(ti.Count, 462, "F1 规范头衔表仍 462 条");
        Eq(av[0].Id, "bc95b722eeb0a4ad3b69858f5295237e", "F1 `Avatars[0]` 仍是旧序的 Aggressor Sergeant（旧档 avatarIndex=0 不漂）");
        Eq(ti[0].Id, "ab395cbf3d80e6048bd75d3bc06dfe97", "F1 `Titles[0]` 仍是旧序的重型支援 All Generic 10（旧档 titleIndex=0 不漂）");
        // F2 离线全解锁视图：条数全放行 + 首屏 ID 序列 = 原版实证（Gadriel…Dreadnought / 领导者…战争之主）
        var avView = ProfileData.AvatarViewIndices();
        var tiView = ProfileData.TitleViewIndices();
        Eq(avView.Count, 469, "F2 头像全解锁视图 469 条（Show/OnlyIfOwned 全放行）");
        Eq(tiView.Count, 462, "F2 头衔全解锁视图 462 条");
        int avBad = 0; string avGot = "";
        for (int i = 0; i < _expAvatarHead15.Length && i < avView.Count; i++)
        {
            string id = av[avView[i]].Id; if (i < 15) avGot += (i > 0 ? "," : "") + av[avView[i]].Name;
            if (id != _expAvatarHead15[i]) avBad++;
        }
        Eq(avBad, 0, "F2 头像显示前 15 = 原版 catalog UM 前 15（Gadriel, Attack Bike, Intercessor Sergeant, Uriel Ventris, … Dreadnought）\n        实得：" + avGot);
        int tiBad = 0; string tiGot = "";
        for (int i = 0; i < _expTitleHead12.Length && i < tiView.Count; i++)
        {
            tiGot += (i > 0 ? "," : "") + ti[tiView[i]].Name;
            if (ti[tiView[i]].Id != _expTitleHead12[i]) tiBad++;
        }
        Eq(tiBad, 0, "F2 头衔显示前 12 = 原版 catalog Neutral 前 12（领导者,无痛感,幸存者,深海打击者,异形,战略储备,孤独的行动者,散兵,重型支援,危险的,精英,战争之主）\n        实得：" + tiGot);
        // F3 全表规则自洽：视图每项 key = (Army, Ord) 单调不减（全解锁 ⇒ 只剩 ThenBy(cardArmy) 稳定在 catalog 源序上）
        int nonMono = 0;
        for (int i = 1; i < avView.Count; i++) { var p = av[avView[i - 1]]; var c = av[avView[i]]; if (p.Army > c.Army || (p.Army == c.Army && p.Ord > c.Ord)) nonMono++; }
        for (int i = 1; i < tiView.Count; i++) { var p = ti[tiView[i - 1]]; var c = ti[tiView[i]]; if (p.Army > c.Army || (p.Army == c.Army && p.Ord > c.Ord)) nonMono++; }
        Eq(nonMono, 0, "F3 全表两键单调：(cardArmy, ord) 升序（阵营分组 UM→Goff→…→SW；头衔 Neutral 19 条最先）");
        // F4 原版算法闸（夹具：只有默认项解锁）—— 验证的不只是「按阵营排」，解锁优先真的生效、OnlyIfOwned 真的过滤
        int defIdx = av.FindIndex(x => x.Id == ProfileData.DefaultAvatarId);
        Ok(defIdx >= 0, "F4 前提：默认头像 `d151b095…`（Avatar_UM_Starter_Intercessor）在头像表里（实下标 " + defIdx + "）");
        var avLocked = ProfileData.AvatarViewIndices(_ => false, null, null);       // 全部未解锁（默认头像恒真仍解锁）
        int expAvLocked = 0; for (int i = 0; i < av.Count; i++) if (av[i].Show == 5) expAvLocked++;
        Eq(avLocked.Count, expAvLocked, "F4 夹具全未解锁 ⇒ 仅 Show(5) 64 条可见（OnlyIfOwned 405 条未解锁不进列表）");
        Eq(avLocked.Count > 0 ? avLocked[0] : -1, defIdx, "F4 夹具全未解锁 ⇒ 唯一恒解锁的默认头像排第 1（OrderBy(!IsUnlocked) 优先于 cardArmy）");
        int equippableOnlyOwned = av.FindIndex(x => x.Show == ProfileData.ShowOnlyIfOwned);
        var avEquipped = ProfileData.AvatarViewIndices(_ => false, av[equippableOnlyOwned].Id, null);
        Eq(avEquipped.Count, expAvLocked + 1, "F4 夹具：未解锁但**当前已装备**的 OnlyIfOwned 头像额外保留 1 条（原版 b__1 的 id==当前装备 例外）");
        int stIdx = ti.FindIndex(x => x.Id == ProfileData.StarterTitleId);
        var tiLocked = ProfileData.TitleViewIndices(_ => false, null);
        int expTiLocked = 0; for (int i = 0; i < ti.Count; i++) if (ti[i].Show == 5) expTiLocked++;
        Eq(tiLocked.Count, expTiLocked, "F4 头衔夹具全未解锁 ⇒ 仅 Show(5) 101 条可见（OnlyIfOwned 361 条未解锁不进列表）");
        Eq(tiLocked.Count > 0 ? tiLocked[0] : -1, stIdx, "F4 头衔夹具全未解锁 ⇒ 唯一恒解锁的 starter（招募 370bd66e…，army10）排第 1（解锁优先压过 Neutral 的 cardArmy0）");
        var tiHidden = ProfileData.TitleViewIndices(null, it => it.Id == ProfileData.StarterTitleId);
        Eq(tiHidden.Count, 461, "F4 `isHidden` 夹具：藏掉 starter ⇒ 462−1=461（!IsHidden 过滤真生效）");
        bool starterShown = false; for (int i = 0; i < tiHidden.Count; i++) if (ti[tiHidden[i]].Id == ProfileData.StarterTitleId) starterShown = true;
        Ok(!starterShown, "F4 …且被藏的那条确实不在视图里（不是只改计数）");
    }

    // ==================================================================
    //  B · 对局历史落盘 / 重载往返
    // ==================================================================
    static BattleLogData.Match Mk(string hero, string foe, BattleLogData.Outcome r, string replayFile)
    {
        return new BattleLogData.Match
        {
            Result = r, OwnHeroName = hero, EnemyHeroName = foe,
            OwnName = "E13 Me", EnemyName = "E13 Foe",
            OwnSkulls = 2, EnemySkulls = 1, Mode = "OfflinePractice",
            ReplayFile = replayFile ?? "",
        };
    }

    static void RunBattleLogPersistence(string dir)
    {
        Debug.Log(P + "--- B · 对局历史落盘 / 重载往返 ---");

        BattleLogData.OverrideDir = dir;
        BattleLogData.DeleteStoreForTest();          // 先清掉上一趟残留（必须已设 OverrideDir，否则它拒绝执行）
        BattleLogData.ReloadForTest();
        Eq(BattleLogData.Count, 0, "B0（前提）临时目录里原来是空的");

        BattleLogData.Add(Mk("E13 Hero A", "E13 Hero B", BattleLogData.Outcome.Victory, ""));
        BattleLogData.Add(Mk("E13 Hero C", "E13 Hero D", BattleLogData.Outcome.Defeat, ""));
        BattleLogData.Add(Mk("E13 Hero E", "E13 Hero F", BattleLogData.Outcome.Draw, "20260101_000000_E13HeroE_vs_E13HeroF.json"));
        Eq(BattleLogData.Count, 3, "B1 写进 3 条");
        Ok(SaveCenter.ReadThroughLegacy(SaveKeys.BattleLogData, BattleLogData.StorePath) != null, "B1 落盘文件真的出现了（读口 = `SaveCenter.ReadThroughLegacy` · 落点 " + SaveCenter.PathOf(SaveKeys.BattleLogData) + "）");   // 🆕 2026-11-06（B150）：⛔ 别用 `File.Exists(StorePath)` —— Play 下产品只写中央档

        // 🔴 **清内存再读盘** —— 不清的话下面那条「读回 3 条」可能只是内存里那 3 条（自证）
        BattleLogData.ResetForTest();
        Eq(BattleLogData.Count, 0, "B2 清空内存后条数 = 0（⇒ 下面读回的值只可能来自盘）");
        BattleLogData.ReloadForTest();
        Eq(BattleLogData.Count, 3, "B2 从盘读回 3 条");
        if (BattleLogData.Count == 3)
        {
            Eq(BattleLogData.All[0].OwnHeroName, "E13 Hero E", "B2 读回的顺序不变（新的在前，第 0 条 = 最后写的那一局）");
            Eq(BattleLogData.All[0].Result, BattleLogData.Outcome.Draw, "B2 结果（枚举）往返一致");
            Eq(BattleLogData.All[0].ReplayFile, "20260101_000000_E13HeroE_vs_E13HeroF.json", "B2 录像文件名往返一致");
            Eq(BattleLogData.All[0].OwnSkulls, 2, "B2 骷髅数往返一致");
            Eq(BattleLogData.All[0].Mode, "OfflinePractice", "B2 模式字符串往返一致");
        }

        // ---- B3 「留 50 局」口径（与 ReplayStore.MaxKept 同一格数，⛔ 不另立数）----
        for (int i = 0; i < ReplayStore.MaxKept; i++)
            BattleLogData.Add(Mk("E13 Bulk " + i, "E13 Foe", BattleLogData.Outcome.Victory, ""));
        Eq(BattleLogData.Count, ReplayStore.MaxKept, "B3 超过上限 ⇒ 只留 " + ReplayStore.MaxKept + " 条（从最旧的删）");
        if (BattleLogData.Count > 0)
            Eq(BattleLogData.All[0].OwnHeroName, "E13 Bulk " + (ReplayStore.MaxKept - 1), "B3 留下的是最新那一批（第 0 条 = 最后写的）");
        BattleLogData.ReloadForTest();
        Eq(BattleLogData.Count, ReplayStore.MaxKept, "B3 修剪结果**也落了盘**（重读还是 " + ReplayStore.MaxKept + " 条）");
    }

    // ==================================================================
    //  C · 旧录像可见（历史项丢了，录像文件还在）
    // ==================================================================
    static void RunReplayFallback(string emptyLogDir, string replayDir)
    {
        Debug.Log(P + "--- C · 盘上录像兜底行 ---");

        // ---- C1 造一份真录像（走正式写口）----
        ReplayStore.OverrideDir = replayDir;     // 🔴 **先指到临时目录**（下一行是删文件的；⛔ 顺序反了 = 删真录像）
        ReplayStore.ResetForTest();
        var rec = new ReplayRecord
        {
            savedAt = "2026-10-24 00:00:00", mySeat = 0, result = 0,
            myHero = "E13 Hero A", foeHero = "E13 Hero B",
            start = new MsgStart { mode = "Classic", myName = "E13 Me", foeName = "E13 Foe", arena = "Battle" },
        };
        string fn = ReplayStore.Save(rec);
        Ok(!string.IsNullOrEmpty(fn) && File.Exists(Path.Combine(replayDir, fn)), "C1 录像文件存下来了（" + fn + "）");
        Eq(ReplayStore.List().Count, 1, "C1 `ReplayStore.List()` 列得出这一份");
        var load = ReplayStore.Load(fn);
        Ok(load != null, "C1 `ReplayStore.Load()` 读得回来（= 行上那颗回放钮走的就是这一条）");

        // ---- C2 本表**空**（模拟「重启后历史项丢失」）----
        BattleLogData.OverrideDir = emptyLogDir;
        BattleLogData.DeleteStoreForTest();
        BattleLogData.ReloadForTest();
        Eq(BattleLogData.Count, 0, "C2（前提）本表是空的");

        var rows = BattleLogData.DisplayRows();
        Eq(rows.Count, 1, "C2 本表空、盘上有 1 份录像 ⇒ 页面那份仍列出 1 行");
        if (rows.Count == 1)
        {
            Eq(rows[0].ReplayFile, fn, "C2 兜底行的 `ReplayFile` = 盘上那份文件名（点回放就是放它）");
            Ok(rows[0].FromDisk, "C2 那一行标着 `FromDisk`（⇒ 不是真打出来的记录）");
            Eq(rows[0].OwnHeroName, "E13 Hero A", "C2 督军名从录像头读出来");
            Eq(rows[0].EnemyHeroName, "E13 Hero B", "C2 对手督军名从录像头读出来");
            Eq(rows[0].Result, BattleLogData.Outcome.Victory, "C2 结果从录像头读出来（result=0 ⇒ 胜）");
            Eq(rows[0].Mode, "Classic", "C2 模式从录像头读出来");
        }

        // ---- C3 本表里有同名记录 ⇒ **不重复列**（灭自证：去重是活的）----
        BattleLogData.Add(Mk("E13 Hero A", "E13 Hero B", BattleLogData.Outcome.Victory, fn));
        var rows2 = BattleLogData.DisplayRows();
        int same = 0; bool fromDisk = false;
        for (int i = 0; i < rows2.Count; i++)
            if (rows2[i].ReplayFile == fn) { same++; fromDisk = rows2[i].FromDisk; }
        Eq(same, 1, "C3 本表已有这一份录像 ⇒ 只列 1 行（不重复）");
        Ok(!fromDisk, "C3 剩下的那一行是**本表记录**（不是兜底行）");
    }

    // ==================================================================
    //  D · 成就**跨档提示**（原版 `Achievement.OnReachMilestone` 的 ⑤）
    //     期望值全部来自**资产真数 / 官方词条 / 反编译口径**，⛔ 不回读 `AchievementMilestoneToast` 的常量。
    // ==================================================================
    static void RunAchievementMilestoneToast()
    {
        Debug.Log(P + "--- D · 成就跨档提示（原版 OnReachMilestone ⑤）---");

        var a = AchById("Ach_1");
        if (!Ok(a != null && a.Thresholds != null && a.Thresholds.Length >= 2,
                "D0（前提）Ach_1 至少 2 档阈值（否则跨不满一档，下面的断言会静默空转）"))
            return;

        int cur = ProfileData.AchievementValue("Ach_1");
        int thr1 = a.Thresholds[0], thr2 = a.Thresholds[1];
        if (!Ok(cur < thr1, $"D0（前提）Ach_1 当前进度 {cur} **还没到首档** {thr1}（否则本节「跨一档」不成立）"))
            return;

        // 词条是**数据**（官方表），不是我们的常量 —— 缺了就先红，别让文案那条断言测到「空串档」
        string title = Loc.T("Achievements/Title/Ach_1");
        if (!Ok(!string.IsNullOrEmpty(title) && title != "Achievements/Title/Ach_1",
                "D0（前提）`Achievements/Title/Ach_1` 在官方词条表里（否则文案那条测的是称号取空那一档）"))
            return;
        string fmt = Loc.T("Achievements/NewAchievementMessage");

        AchievementMilestoneToast.ResetForTest();
        ToastNotifications.ClearLive();

        // ---- D1 跨第 1 档：弹 1 条 · 文案 = 官方格式串 · 勋章 = medal1 ----
        ProfileData.AddAchievementValue("Ach_1", thr1 - cur);
        Eq(ProfileData.AchievementValue("Ach_1"), thr1, $"D1 进度正好顶到首档阈值（资产真数 {thr1}）");
        Eq(AchievementMilestoneToast.FiredCount, 1, "D1 跨 1 档 ⇒ 弹 1 条（原版「每命中一个 milestone 调一次」）");
        Eq(AchievementMilestoneToast.LastText, string.Format(fmt, title + " 1"),
           "D1 文案 = `Format(I2(NewAchievementMessage), I2(称号) + \" \" + 1)`（原版 ②③④ 逐句）");
        Eq(AchievementMilestoneToast.LastIconArt, "40k_Achievements_icon_medal1",
           "D1 勋章 = `defaultTierIcon[0]` = medal1（`AchievementsManager__GetIconByTier.c` + Intro.unity:7141 的 5 条 PPtr）");

        // ---- D2 跨第 2 档：再多 1 条 · 勋章换 medal2（**档↔图**那条映射真的在走） ----
        ProfileData.AddAchievementValue("Ach_1", thr2 - thr1);
        Eq(AchievementMilestoneToast.FiredCount, 2, "D2 再跨一档 ⇒ 累计 2 条");
        Eq(AchievementMilestoneToast.LastIconArt, "40k_Achievements_icon_medal2", "D2 勋章换到 medal2");

        // ---- D3 真弹到屏上了吗：通道 = ToastNotification（⛔ 不是 MessageToast/错误横幅）----
        var tn = ToastNotifications.Instance;
        if (!Ok(tn != null, "D3（前提）壳里有 `ToastNotificationController`（`ScheduleNotification` 才有落点）"))
            return;
        tn.Step(0.02f);      // 批处理没有帧循环 ⇒ 自己泵一拍，把 `Schedule` 的队列排空
        Eq(tn.LastShownType, ToastNotifications.ToastNotificationType.Achievement,
           "D3 真正走的通道 = `ToastNotification`（原版 `ToastNotificationType.Achievement = 0` → `Toast` 模板）");
        Ok(tn.LiveCount >= 2, $"D3 两条跨档提示都实例化了（实得 {tn.LiveCount} 条活飘窗）");
        // ⚠️ 取**最后**一颗：`Holder` 的子件顺序 = 实例化顺序（先 tier1 后 tier2），`Find("Toast")` 会拿回 tier1 那条。
        var live = tn.Holder != null && tn.Holder.childCount > 0
                 ? tn.Holder.GetChild(tn.Holder.childCount - 1) : null;
        Ok(live != null && (live.name == "Toast" || live.name == "Toast(Clone)"), "D3 飘窗节点名 = `Toast`（原版模板名，⛔ 别改名；🔴 2026-10-28 B89_RD：`Instantiate` 会给克隆体加 `(Clone)` 后缀 —— 本仓既有旁证 `MainMenuRuntime.cs:3394` / `ErrorMessageBanner.cs:70`，所以两种写法都算「没改名」）");
        var iconTr = live != null ? live.Find("Icon") : null;
        var q = iconTr != null ? iconTr.GetComponent<ImageQuad>() : null;
        Eq(q != null && q.Texture != null ? q.Texture.name : null, "40k_Achievements_icon_medal2",
           "D3 最后那条的 `Icon` quad 上贴的**就是** medal2（不是模板默认的 medal1 —— 这条挡「只传了图名、没真换上」）");
        ToastNotifications.ClearLive();
    }
}
