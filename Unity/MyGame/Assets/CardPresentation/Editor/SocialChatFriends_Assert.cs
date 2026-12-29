// SocialChatFriends_Assert.cs — 会话446 · 社交域（离线仓库 S0.1 / 合成种子 S0.2 / 主菜单预览 S0.5 / 好友 S1 / 聊天 S3）独立 Editor 断言。
//
// 独立入口（不依赖也不改 MainMenuScene 的夹具隔离）：
//   Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod SocialChatFriends_Assert.Run -logFile <log>
// 通过看 `[SOCIAL446] === 合计：N 通过 / 0 失败 ===`。本件自建空场景 + 主菜单探针 + WindowsManager，
// 全部存档写到 `%TEMP%/wf_social446_<guid>`（SaveCenter.OverrideRoot），收尾还原/清盘，绝不碰玩家真档。
//
// 覆盖（每条都走生产入口，不直接改内部字段来伪造结果）：
//   R 仓库+种子：清数据新档 → 盘上两份 key 写出；好友 3（Connected/Away/Disconnected 各一，全带离线样例标记）；Global 样例 2 条。
//   P 主菜单预览：MainMenuRuntime.Build 后 ChatPreview 可见、两行 = 最后两条、可点开 ChatPanel（只 1 个 Global 键）。
//   C 聊天：真输入发送 → 行/预览即时更新 → 落盘；与末条重复被拒（仅比末条）；非末条的旧文可再发；屏蔽重启仍过滤；
//            未入盟不可往 Alliance 发、未入盟只有 1 键；入盟后 2 键且 Alliance 可发；禁言 per-channel（官方 ChatBanned 文案）落盘重载仍生效。
//   O 聊天玩家选项：Profile 文案走词条并真开对方资料窗；Add 走官方确认并真加好友/置灰；Challenge 用真实发送者+PlayerId（绝无 Everrookie2）；
//            Report/Block 用官方确认词条；Block 清历史/预览并落盘。
//   F 好友页：三状态行真渲染；Add 成功入库/行出现/落盘/重载仍在；非法/重复/本人 → 官方 InvalidName；离线目录查无 → CantFind；
//            三枚行内钮 = 真人资料窗 / 带 id 的挑战弹窗 / 官方三键删除确认（取消不删、确认删除并重载不返）。
//   B 红点：ChallengeData.AddPending/RemovePending 即时刷新 FriendsBadge；Friends 键组件 Recount 后 CurrentCount/TargetFade 正确。
//
// 🔴 会话469 · SHELL-COLL-004 定性（审计子代理只读产品代码后注，不改任何期望）：
//   · 账本 COLL-004 / 报告456 写的「UpdateChatPreviews 跳过 IsSampleMessage 合成样例」**已被会话458 撤回**
//     （`Shell/MainMenuRuntime.cs:3895`：取数循环只筛 `Channel=="Global"`，同行注释明写「撤回会话456的样例过滤」，文件内已无 IsSampleMessage 调用；游客早退闸在 `:3882`）；
//     会话462 又加产品口径 `AccountGuestPolicy`：真实 Player（`SaveRoot.ProfileModeActive=true`）游客态聊天入口整块隐藏（含样例），登录账号态零未读也常驻圆图标；
//     生产新档默认**不播**合成种子（`SocialOfflineStore.SampleSeedsEnabled`：仅 `WF_REPLICA_SOCIAL_SEEDS=1` 或 Editor `ResetForTest()` 的 `_seedForceForTest` 才播）。
//   · 本文件是 Editor 自检旧宿主：不设 `SaveRoot.ProductProfilesForTest` ⇒ `AccountGuestPolicy.Active=false`（旧的 Editor 行为），且 `ResetForTest()` 强制允许播种
//     ⇒ 新档仍有 2 条 Global 样例，`UpdateChatPreviews` 在当前产品下仍会取到它们并 `ShowChatPreview()`。所以下面 S0.5 / S3「样例点亮气泡、两行=Vesper/Orin、点开 ChatPanel」
//     等期望**与当前 Editor 模式产品逐条一致、仍成立、不改**；真实消息/云消息的断言也未放宽。
//   · 真实 Player 的新口径（游客隐藏 / 账号常驻）不由此文件覆盖，由账号/游客自检（`AccountGuestP0_Assert` 等）负责；若要让本文件跑产品两档，须显式开产品模式并整段重写夹具，不是订正旧期望。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SocialChatFriends_Assert
{
    const string P = "[SOCIAL446] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    static string _savedRoot, _tempRoot, _prevAlliance;
    static bool _prevAlliancesFeature = true;
    static GameObject _menuRoot;
    static MainMenuRuntime _menu;
    static WindowsManager _wm;
    static bool _wmOwned;

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 社交域离线仓库 / 种子 / 预览 / 聊天 / 好友 断言开始 ===");
        try { RunCore(); }
        catch (Exception e) { Ok(false, "RunCore 抛异常（其后断言未跑完）：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
        finally { Cleanup(); Debug.Log(P + "=== 合计：" + Pass + " 通过 / " + Fail + " 失败 ==="); }
    }

    // ============================================================ 主体
    static void RunCore()
    {
        _savedRoot = SaveCenter.OverrideRoot;
        _tempRoot = Path.Combine(Path.GetTempPath(), "wf_social446_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(_tempRoot);
        SaveCenter.OverrideRoot = _tempRoot;
        SaveCenter.ResetForTest();
        ChatCache.ResetForTest();
        SocialData.ResetForTest();
        SocialOfflineStore.ResetForTest();
        _prevAlliance = SocialData.AllianceName;
        _prevAlliancesFeature = FeatureChecker.IsEnabled(FeatureChecker.Alliances);
        _wmOwned = WindowsManager.Instance == null;

        SectionRepositorySeed();
        SectionMenuPreviewAndOpen();
        var chat = ChatPanel.LastOpened;
        if (chat == null) { Ok(false, "前提：主菜单预览点开没拿到 ChatPanel.LastOpened ⇒ 后续聊天/好友段无法继续"); return; }
        SectionChatSendDedupePersist(chat);
        SectionChatOptionsBlock(chat);
        SectionTranslation(chat);
        SectionMute(chat);
        var chat2 = SectionAllianceDynamic(chat);
        SectionFriendsAndBadges(chat2 == null ? chat : chat2);
        SectionFinalPersistence();
        SectionSampleSeedIsolation();
    }

    // ============================================================ 🆕 会话451：合成种子隔离入口（S-ISO）
    /// <summary>收尾后单独在临时根里验证：① `WF_REPLICA_SOCIAL_SEEDS=0` 时新档**不播也不写**合成样例（好友/聊天/联盟演示种子）；
    /// ② 默认开时行为与原 S0.1/S0.2 一致；③ `ClearSamples()` 只移除样例好友/样例消息并落盘，保留用户自己的数据，幂等。
    /// 全程只动自建临时根；结束时还原环境变量并把主测试根恢复成「默认开的新档」。</summary>
    static void SectionSampleSeedIsolation()
    {
        Debug.Log(P + "--- S-ISO · 合成种子隔离入口：WF_REPLICA_SOCIAL_SEEDS=0 不播不写；ClearSamples 只清样例 ---");
        string prevEnv = Environment.GetEnvironmentVariable(SocialOfflineStore.SeedEnvVar);
        string prevRoot = SaveCenter.OverrideRoot;
        string isoRoot = Path.Combine(Path.GetTempPath(), "wf_social451_seed_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(isoRoot);
        try
        {
            SaveCenter.OverrideRoot = isoRoot;
            SaveCenter.ResetForTest();
            Environment.SetEnvironmentVariable(SocialOfflineStore.SeedEnvVar, "0");
            Ok(!SocialOfflineStore.SampleSeedsEnabled, "S-ISO1 `" + SocialOfflineStore.SeedEnvVar + "=0` ⇒ SampleSeedsEnabled=false");
            SocialOfflineStore.ResetForTest();
            SocialOfflineStore.EnsureLoaded();
            Ok(SocialData.Friends.Count == 0, "S-ISO2 ★ 关种子后新档好友 0 条（实得 " + SocialData.Friends.Count + "）");
            Ok(SocialData.ChatMessages.Count == 0, "S-ISO3 ★ 关种子后新档聊天 0 条（实得 " + SocialData.ChatMessages.Count + "）");
            Ok(!File.Exists(SaveCenter.PathOf(SaveKeys.FriendsData)) && !File.Exists(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)),
               "S-ISO4 ★ 关种子后好友/聊天档都没被写盘（合成样例不落任何档）");
            Ok(!File.Exists(SaveCenter.PathOf(SocialOfflineStore.LocalStateKey)), "S-ISO4b 关种子后本地社交状态档也没被写盘");
            // 联盟：ResetAllianceOfflineForTest 会把 _allianceLoaded 置 true；这里用生产重读口让它从空根真正走一遍「无档」分支。
            SocialData.ReloadAllianceFromDiskForTest();
            Ok(SocialData.OpenAlliances.Count == 0 && SocialData.Invitations.Count == 0 && !SocialData.AllianceIsMember && SocialData.AllianceName == null,
               "S-ISO5 ★ 关种子后联盟演示种子也不播：目录/邀请 0、未入盟（实得目录 " + SocialData.OpenAlliances.Count + " / 邀请 " + SocialData.Invitations.Count + "）");
            Ok(!File.Exists(SaveCenter.PathOf(SocialData.AllianceStateKey)), "S-ISO6 ★ 关种子后联盟档 `" + SocialData.AllianceStateKey + "` 也没被写盘");
        }
        finally
        {
            Environment.SetEnvironmentVariable(SocialOfflineStore.SeedEnvVar, prevEnv);
            SaveCenter.OverrideRoot = prevRoot;
            try { if (Directory.Exists(isoRoot)) Directory.Delete(isoRoot, true); } catch (Exception) { }
        }

        try { Environment.SetEnvironmentVariable(SocialOfflineStore.SeedEnvVar, null); } catch (Exception) { }   // 下面走「默认开」对照（若外部原本设了值，本方法末尾还原）
        Ok(SocialOfflineStore.SampleSeedsEnabled, "S-ISO7 还原环境变量后 SampleSeedsEnabled=true（默认开，原新档行为不变）");
        SocialOfflineStore.ResetForTest();          // 清原临时根（此时 OverrideRoot 已还原到 _tempRoot）→ 下次载入按新档重新播种
        SocialOfflineStore.EnsureLoaded();
        Ok(SocialData.Friends.Count == 3 && CountChannel("Global") == 2 && CountChannel("Alliance") == 0,
           "S-ISO8 默认开：新档仍播 3 好友 + 2 条 Global 样例（原 S0.1/S0.2 行为不变；实得 " + SocialData.Friends.Count + " / " + CountChannel("Global") + "）");

        var addReal = SocialOfflineStore.AddFriendByName("Aragorn451");
        Ok(addReal.Ok, "S-ISO9 前提：用户自己加一名好友 Aragorn451（实得 " + addReal.Outcome + "）");
        var post = SocialOfflineStore.TryPost("Global", new SocialData.ChatMessage { Sender = ProfileData.PlayerName, PlayerId = "local-user-451", Text = "SOCIAL451 用户自己的消息", Mine = true });
        Ok(post.Posted, "S-ISO10 前提：用户自己发一条 Global 消息成功（实得 " + (post.Posted ? "posted" : post.Reason) + "）");

        var clr = SocialOfflineStore.ClearSamples();
        Ok(clr.FriendsRemoved == 3 && clr.MessagesRemoved == 2 && clr.FriendsSaved && clr.ChatSaved,
           "S-ISO11 ★ ClearSamples：移除样例好友 3 / 样例消息 2 并各自落盘（实得 " + clr.FriendsRemoved + " / " + clr.MessagesRemoved + " saved=" + clr.FriendsSaved + "/" + clr.ChatSaved + " · LastSaveOk=" + SocialOfflineStore.LastSaveOk + "）");
        Ok(SocialData.Friends.Count == 1 && SocialData.Friends[0] != null && SocialData.Friends[0].Name == "Aragorn451",
           "S-ISO12 ★ 用户自己加的好友保留（仅剩 Aragorn451；实得 " + SocialData.Friends.Count + "）");
        Ok(SocialData.ChatMessages.Count == 1 && SocialData.ChatMessages[0] != null && SocialData.ChatMessages[0].Text == "SOCIAL451 用户自己的消息",
           "S-ISO13 ★ 用户自己发的消息保留（仅剩 1 条；实得 " + SocialData.ChatMessages.Count + "）");
        SocialOfflineStore.ReloadForTest();
        Ok(SocialData.Friends.Count == 1 && SocialData.ChatMessages.Count == 1 && SocialData.Friends.Exists(f => f != null && f.Name == "Aragorn451"),
           "S-ISO14 ★ 重启回读：样例不再回来，用户好友/消息仍在（实得 " + SocialData.Friends.Count + " / " + SocialData.ChatMessages.Count + "）");
        var clr2 = SocialOfflineStore.ClearSamples();
        Ok(!clr2.RemovedAnything && clr2.FriendsRemoved == 0 && clr2.MessagesRemoved == 0 && SocialData.Friends.Count == 1 && SocialData.ChatMessages.Count == 1,
           "S-ISO15 幂等：没有样例时再清 0/0、不误删用户数据（实得 " + clr2.FriendsRemoved + " / " + clr2.MessagesRemoved + "，剩 " + SocialData.Friends.Count + " / " + SocialData.ChatMessages.Count + "）");
        try { Environment.SetEnvironmentVariable(SocialOfflineStore.SeedEnvVar, prevEnv); } catch (Exception) { }   // 还原外部环境（通常本来就是 null）
    }

    static void SectionRepositorySeed()
    {
        Debug.Log(P + "--- S0.1/S0.2 · 清数据新档：离线仓库 → 盘上 key + 合成种子 ---");
        // 主菜单探针：与 MainMenuScene.Build 同一套最小前置（空场景 + 正交画布相机 + LayoutSpace.Apply）
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0.019607844f);
        cam.aspect = LayoutSpace.DesignAspect; LayoutSpace.Apply(cam);
        _menuRoot = new GameObject("Social446_MainMenuProbe");
        _menu = _menuRoot.AddComponent<MainMenuRuntime>();
        _menu.Build();                 // 生产建场入口：最开头 EnsureLoaded → 新档播种 → BuildChatPreview 末尾 UpdateChatPreviews
        if (WindowsManager.Instance == null) _wm = WindowsManager.Get(); else _wm = WindowsManager.Instance;

        Ok(SocialOfflineStore.Loaded, "S0.1 主菜单 Build 后仓库 Loaded=true");
        Ok(File.Exists(SaveCenter.PathOf(SaveKeys.FriendsData)), "S0.1 新档已把好友表写到盘：FriendsData.json");
        Ok(File.Exists(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)), "S0.1 新档已把聊天历史写到盘：" + SocialOfflineStore.ChatHistoryKey + ".json");
        Ok(SocialOfflineStore.LastSaveOk, "S0.1 最近一次落盘 LastSaveOk=true");

        var fr = SocialData.Friends;
        Ok(fr.Count == 3, "S0.2 好友种子 = 3 条（实得 " + fr.Count + "）");
        bool has3 = false, has2 = false, has1 = false, marked = true;
        long fid = 0; bool idsOk = true; var seenIds = new HashSet<string>();
        for (int i = 0; i < fr.Count; i++)
        {
            var f = fr[i];
            if (f.Status == 3) has3 = true; else if (f.Status == 2) has2 = true; else if (f.Status == 1) has1 = true;
            if (string.IsNullOrEmpty(f.Name) || !f.Name.EndsWith(SocialOfflineStore.SampleMark)) marked = false;
            if (string.IsNullOrEmpty(f.Id) || !seenIds.Add(f.Id)) idsOk = false;
            fid++;
        }
        Ok(has3 && has2 && has1, "S0.2 好友覆盖 Connected(3) / Away(2) / Disconnected(1) 三态各一");
        Ok(marked, "S0.2 每个好友名都带显式「" + SocialOfflineStore.SampleMark + "」标记（不冒充真人）");
        Ok(idsOk, "S0.2 每个好友有稳定非空且互异的 Id（" + fid + " 个）");

        var msgs = SocialData.ChatMessages;
        int global = 0, alliance = 0; bool senderMarked = true, textMarked = true;
        for (int i = 0; i < msgs.Count; i++)
        {
            var m = msgs[i];
            if (m.Channel == "Global") global++; else if (m.Channel == "Alliance") alliance++;
            if (string.IsNullOrEmpty(m.Sender) || !m.Sender.EndsWith(SocialOfflineStore.SampleMark)) senderMarked = false;
            if (string.IsNullOrEmpty(m.Text) || !m.Text.Contains("离线样例")) textMarked = false;
            if (m.Mine) senderMarked = false;
        }
        Ok(global == 2 && alliance == 0, "S0.2 聊天种子：Global 2 条 / Alliance 0 条（实得 " + global + " / " + alliance + "）");
        Ok(senderMarked && textMarked, "S0.2 种子消息发信人带离线样例标记、正文自述离线样例、非本机发送（Mine=false）");
        Ok(!ChatCache.CheckBlockedList("offline-sample-vesper"), "S0.1 新档屏蔽名单为空（样例可见）");
    }

    static void SectionMenuPreviewAndOpen()
    {
        Debug.Log(P + "--- S0.5 · 主菜单 ChatPreview：新档种子自然点亮 → 可点开 → 起始 Global ---");
        var menu = _menu;
        Ok(menu.ChatPreviewVisible, "S0.5 种子 Global 2 条后主菜单 ChatPreview 可见（原版「有消息才 Show」自然点亮，不是常显开关）");
        menu.StepChatPreview(1f);
        Ok(!menu.ChatPreviewTweening, "S0.5 预览出场动画步进 1s 后收尾（tween=false）");
        var r1 = PreviewLabel(menu, 1); var r2 = PreviewLabel(menu, 2);
        Ok(r1 != null && r2 != null && r1.gameObject.activeSelf && r2.gameObject.activeSelf, "S0.5 预览两行都激活");
        string t1 = r1 != null ? r1.Text : "", t2 = r2 != null ? r2.Text : "";
        Ok(t1.Contains("Vesper") && t1.Contains("离线样例"), "S0.5 预览第 1 行 = 倒数第 2 条（Vesper 样例）：「" + t1 + "」");
        Ok(t2.Contains("Orin") && t2.Contains("离线样例"), "S0.5 预览第 2 行 = 最后一条（Orin 样例）：「" + t2 + "」");

        var hit = FindDeep(menu.transform, "ChatHit");
        var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
        Ok(wb != null && wb.onClick != null, "S0.5 主菜单 ChatHit 命中件可点");
        if (wb != null && wb.onClick != null) wb.onClick();
        var chat = ChatPanel.LastOpened;
        Ok(chat != null && chat.CurrentState == WindowState.Open && chat.gameObject.activeInHierarchy, "S0.5 点 ChatHit ⇒ 真开 ChatPanel（LastOpened open）");
        Ok(!menu.ChatPreviewVisible, "S0.5 点击后预览收起（原版 OpenChat OnComplete 第一句 SetActive(false)）");
        if (chat == null) return;
        Ok(chat.ActiveChannels.Count == 1 && chat.ActiveChannels[0] == "Global", "S3 未入盟：只订阅 Global 一键（实得 " + chat.ActiveChannels.Count + " 键）");
        Ok(chat.tabs.Count == 1 && chat.CurrentTabView is ChatTab && ((ChatTab)chat.CurrentTabView).Channel == "Global", "S3 ChatPanel 起始页 = Global");
        var rows = ChatTabRows(chat);
        var senders = ChatTabSenders(chat);
        // 🔴 会话447 订正：`ChatTabRows` 读的是每行正文节点 `Message`（原版 `ChatMessageRow` 里绿色发信人单独在
        //   `Friend Header/Sender`、正文只有消息体）。旧断言在**纯正文**里找 "Vesper"/"Orin"（是发信人不是正文）
        //   ⇒ 两条种子其实都建出来了也会红。现在分开验：2 行 · 发信人节点分别 Vesper（离线样例）/ Orin（离线样例）·
        //   正文分别是对应的两条离线样例正文（比旧写法更强，不是放宽）。
        string row0 = rows.Count > 0 ? rows[0] : ""; string row1 = rows.Count > 1 ? rows[1] : "";
        string snd0 = senders.Count > 0 ? senders[0] : ""; string snd1 = senders.Count > 1 ? senders[1] : "";
        Ok(rows.Count == 2 && senders.Count == 2
           && snd0.Contains("Vesper") && snd0.Contains("离线样例") && snd1.Contains("Orin") && snd1.Contains("离线样例")
           && row0.Contains("【离线样例】") && row0.Contains("欢迎来到本地聊天") && row1.Contains("【离线样例】") && row1.Contains("好友与聊天记录"),
           "S0.5/S3 点开后 Global 页显示种子两条（行数 " + rows.Count + " · 发信人=[" + string.Join(" | ", senders.ToArray()) + "] · 正文0=「" + row0 + "」· 正文1=「" + row1 + "」）");
        Ok(FindDeep(chat.transform, "Player Options Panel") != null && !FindDeep(chat.transform, "Player Options Panel").gameObject.activeSelf, "S3 选项面板出厂隐藏");
        Ok(chat.tabs.Count == 1 && ChatPanel.ComputeSubscribedChannels().Count == 1, "S3 ComputeSubscribedChannels 未入盟 = 1");
    }

    static void SectionChatSendDedupePersist(ChatPanel chat)
    {
        Debug.Log(P + "--- S3/C09–C11 · 发送 → 去重 → 落盘 → 重载仍在 → 预览即时更新 ---");
        var menu = _menu;
        var input = ChatSend.InputOf(chat);
        Ok(input != null && ChatSend.TextLabelOf(chat) != null, "C09 前提：聊天输入件与正文标签在");
        if (input == null) return;
        string msgA = "SOCIAL446 第一条消息"; string msgB = "SOCIAL446 第二条不同内容";
        int n0 = SocialData.ChatMessages.Count;
        int built0 = BuiltRows(chat);
        Ok(TypeInto(input, msgA), "C09 真输入路径（BeginEdit+FeedText+Tick）写入 msgA");
        bool okA = ChatSend.Send(chat);
        Ok(okA, "C09 发送返回 true（走 SocialOfflineStore.TryPost）");
        Ok(SocialData.ChatMessages.Count == n0 + 1, "C09 消息表 +1（" + n0 + " → " + SocialData.ChatMessages.Count + "）");
        var last = LastGlobal();
        Ok(last != null && last.Mine && last.Channel == "Global" && last.Sender == ProfileData.PlayerName && last.Text == msgA && last.Type == SocialData.ChatMessage.TypeMessage,
           "C09 末条 = 本机发送（Mine=true / Global / Sender=ProfileData.PlayerName / Type=50 Message）");
        Ok(input.Value == "", "C09 发送后输入框清空");
        var rowsA = ChatTabRows(chat);
        Ok(rowsA.Count == built0 + 1 && rowsA[rowsA.Count - 1].Contains(msgA), "C09 当前 Global 页行数 +1 且最后一行正文 = msgA（实得「" + (rowsA.Count > 0 ? rowsA[rowsA.Count - 1] : "") + "」）");
        Ok(menu.ChatPreviewVisible, "S0.5 发送后主菜单预览仍/即时可见");
        string p1 = PreviewText(menu, 1), p2 = PreviewText(menu, 2);
        Ok(p1.Contains("Orin"), "S0.5 发送后预览第 1 行 = 旧的最后一条 Orin（自动上移）");
        Ok(p2.Contains(ProfileData.PlayerName) && p2.Contains(msgA), "S0.5 发送后预览第 2 行即时更新为本机新消息（实得「" + p2 + "」）");
        Ok(File.Exists(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)) && File.ReadAllText(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)).Contains(msgA),
           "C10 发送后聊天历史已落盘（文件内含 msgA）");

        // 去重：连续两条完全相同 ⇒ 第二条被 IsMessageRepeated 拒（只比该频道末条），不入表、不重画
        int nA = SocialData.ChatMessages.Count; int bA = BuiltRows(chat);
        Ok(TypeInto(input, msgA), "C11 再次输入与末条完全相同的 msgA");
        bool dupA = ChatSend.Send(chat);
        Ok(!dupA, "C11 连续同文第二条 ⇒ Send 返回 false（被去重闸拒）");
        Ok(SocialData.ChatMessages.Count == nA && BuiltRows(chat) == bA, "C11 重复消息不入表、不增行");
        Ok(input.Value == msgA, "C11 被拒后输入框保留原文（未清空、不静默吞掉）");
        input.Clear(); input.EndEdit(false);

        Ok(TypeInto(input, msgB) && ChatSend.Send(chat), "C11 换成不同文本 msgB ⇒ 发送成功");
        Ok(TypeInto(input, msgB), "C11 再输入一条与末条相同的 msgB");
        bool dupB = ChatSend.Send(chat);
        Ok(!dupB && BuiltRows(chat) == bA + 1, "C11 第二条连续 msgB 被拒；当前页仅 +1 行");
        input.Clear(); input.EndEdit(false);

        Ok(TypeInto(input, msgA) && ChatSend.Send(chat), "C11 msgA 现在不是末条（末条是 msgB）⇒ 可再次发送（原版只与末条比，不做全表去重）");
        var lastNow = LastGlobal();
        Ok(lastNow != null && lastNow.Text == msgA, "C11 末条回到 msgA");
        int nTotal = SocialData.ChatMessages.Count;
        Ok(nTotal == 5, "C11 此时 Global 共 5 条（种子 2 + msgA + msgB + msgA；实得 " + nTotal + "）");
        string p2b = PreviewText(menu, 2);
        Ok(p2b.Contains(msgA), "S0.5 再次发送后预览第 2 行 = 最新 msgA");

        // 冷重启：丢内存、保留盘 → 重新载入
        SocialOfflineStore.ReloadForTest();
        Ok(SocialOfflineStore.Loaded, "C10 重载后 Loaded=true");
        Ok(SocialData.Friends.Count == 3, "F04 重载后好友仍 3 条种子");
        var g = GlobalMessages();
        Ok(g.Count == nTotal, "C10 重载后 Global 历史仍 " + nTotal + " 条（实得 " + g.Count + "）");
        var mineCount = 0; foreach (var m in g) if (m.Mine && m.Sender == ProfileData.PlayerName) mineCount++;
        Ok(mineCount == 3, "C10 重载后本机发的 3 条都在（Mine=true）");
        var lastReloaded = LastGlobal();
        Ok(lastReloaded != null && lastReloaded.Text == msgA && lastReloaded.TimestampMs > 0 && lastReloaded.Type == 50, "C10 重载后末条字段（Text/TimestampMs/Type）完整");
        chat.RefreshMessages(); menu.UpdateChatPreviews();
        Ok(ChatTabRows(chat).Count == nTotal, "C10 重载后聊天页重画出行数 = " + nTotal);
    }

    static void SectionChatOptionsBlock(ChatPanel chat)
    {
        Debug.Log(P + "--- S3/C12–C16 · 玩家选项：Profile / Add / Challenge / Report / Block ---");
        var menu = _menu;
        var orin = FindByPlayerId("offline-sample-orin");
        Ok(orin != null, "C15 前提：重载后仍有 Orin 样例消息（非好友，Add 可点）");
        if (orin == null) return;
        string orinName = orin.Sender;
        chat.ShowOptionsFor(orin, 0f);
        var opt = chat.OptionsPanel;
        Ok(opt != null && opt.activeSelf, "C15 ShowOptionsFor ⇒ 选项面板显示");
        if (opt == null) return;
        // ---- 文案：Profile 走官方 PlayerProfile/Profile ----
        var profileText = FindDeep(opt.transform, "Buttons/Profile/Button Text");
        var profileLb = profileText != null ? profileText.GetComponent<Label>() : null;
        Ok(profileLb != null && profileLb.Text == Loc.T("PlayerProfile/Profile"), "C15 Profile 钮文案 = Loc.T(\"PlayerProfile/Profile\")（实得「" + (profileLb != null ? profileLb.Text : "<null>") + "」）");

        // ---- Add as a friend：官方确认 → 真加好友 → 钮置灰 ----
        var addNode = FindDeep(opt.transform, "Buttons/Add as a friend");
        var addBtn = addNode != null ? FindExact<WindowButton>(addNode.transform, "Hit") : null;
        Ok(addBtn != null && addBtn.Interactable, "C13 前提：Orin 尚非好友 ⇒ Add 钮可点");
        if (addBtn != null)
        {
            addBtn.onClick();
            var pop = _wm.popUpWindow as PopUpGameWindow;
            string wantAdd = string.Format(Loc.T("MainMenu/Chat/AddConfirmation"), orinName);
            Ok(pop != null && pop.MessageShown == wantAdd, "C13 Add 确认文案 = 官方 MainMenu/Chat/AddConfirmation 填发送者名（实得「" + (pop != null ? pop.MessageShown : "<null>") + "」）");
            ClickPopupButton(pop, "ButtonLeft");
            Ok(SocialData.IsFriend("offline-sample-orin"), "C13 确认后好友表含 Orin（id = 离线样例 id）");
            Ok(SocialData.Friends.Count == 4, "C13 好友数 3 种子 → 4（实得 " + SocialData.Friends.Count + "）");
            Ok(!addBtn.Interactable, "C13 成功加入后 Add 钮置灰（interactable=false）");
            string rawFriend = File.Exists(SaveCenter.PathOf(SaveKeys.FriendsData)) ? File.ReadAllText(SaveCenter.PathOf(SaveKeys.FriendsData)) : "";
            Ok(rawFriend.Contains("offline-sample-orin") && rawFriend.Contains(orinName), "C13 新增好友已写入 FriendsData.json");
        }

        // ---- Profile：真实对方资料窗 ----
        var profBtn = FindDeep(opt.transform, "Buttons/Profile/Hit");
        var profWb = profBtn != null ? profBtn.GetComponent<WindowButton>() : null;
        Ok(profWb != null && profWb.onClick != null, "C15 Profile 命中件可点");
        if (profWb != null && profWb.onClick != null)
        {
            profWb.onClick();
            var pw = PlayerProfileWindow.LastOpened;
            Ok(pw != null && pw.CurrentState == WindowState.Open, "C15 点 Profile ⇒ 真开 PlayerProfileWindow");
            Ok(pw != null && pw.ViewedPlayer == orinName, "C15 资料窗对象 = 消息发送者 Orin（ViewedPlayer 实得「" + (pw != null ? pw.ViewedPlayer : "<null>") + "」；不是本地玩家自己）");
            var osnap = SocialProfile.LastOpenedSnapshot;
            Ok(osnap != null && osnap.PlayerId == "offline-sample-orin" && osnap.IsOfflineSample && osnap.HasFriendRecord && !osnap.IsSameAllianceMember,
               "C15d 会话447：离线快照 = 样例 Orin（id 来自聊天消息/本机好友表；非本盟成员）");
            Ok(pw != null && pw.PageRoots != null && pw.PageRoots.Length == 6 && pw.PageRoots[0] != null
               && FindDeep(pw.PageRoots[0], "OfflineProfileCard") != null && FindDeep(pw.PageRoots[0], "OfflineProfilePlayerId") != null
               && FindDeep(pw.PageRoots[3], "OfflineProfileCard") != null,
               "C15e 会话447：他人资料窗不再是空态 —— Profile 页有离线资料卡（PlayerId/好友状态行），其余各页带边界说明");
            if (pw != null) pw.Close();
        }

        // ---- Challenge：真实 sender + playerId，绝不 Everrookie2 ----
        var chalBtn = FindDeep(opt.transform, "Buttons/Challenge/Hit");
        var chalWb = chalBtn != null ? chalBtn.GetComponent<WindowButton>() : null;
        Ok(chalWb != null && chalWb.onClick != null, "C16 Challenge 命中件可点");
        if (chalWb != null && chalWb.onClick != null)
        {
            chalWb.onClick();
            var duel = DuelPopupWindow.LastOpened;
            Ok(duel != null && duel.CurrentState == WindowState.Open, "C16 点 Challenge ⇒ 开 DuelPopupWindow");
            Ok(duel != null && duel.OpponentName == orinName, "C16 对手名 = 当前消息发送者 Orin（实得「" + (duel != null ? duel.OpponentName : "<null>") + "」）");
            Ok(duel != null && duel.PlayerId == "offline-sample-orin", "C16 PlayerId 保留 = offline-sample-orin（实得「" + (duel != null ? duel.PlayerId : "<null>") + "」）");
            var msgLb = FindDeep(duel != null ? duel.transform : null, "MessageText");
            var ml = msgLb != null ? msgLb.GetComponent<Label>() : null;
            string wantDuel = string.Format(DuelPopupWindow.MessageFormat, orinName);
            Ok(ml != null && ml.Text == wantDuel, "C16 弹窗正文按官方 ChallengeConfirmation 填真实对手名");
            Ok(ml != null && !ml.Text.Contains("Everrookie2"), "C16 弹窗正文不含 prefab 调试名 Everrookie2");
            if (duel != null) _wm.CloseWindow<DuelPopupWindow>();
        }

        // ---- Report：官方确认词条 + 离线日志边界（不改状态） ----
        int beforeReport = SocialData.ChatMessages.Count; int friendsBefore = SocialData.Friends.Count;
        var repWb = FindDeep(opt.transform, "Buttons/Report/Hit") != null ? FindDeep(opt.transform, "Buttons/Report/Hit").GetComponent<WindowButton>() : null;
        Ok(repWb != null && repWb.onClick != null, "C14 Report 命中件可点");
        if (repWb != null && repWb.onClick != null)
        {
            repWb.onClick();
            var pop = _wm.popUpWindow as PopUpGameWindow;
            string want = string.Format(Loc.T("MainMenu/Chat/ReportConfirmation"), orinName);
            Ok(pop != null && pop.MessageShown == want, "C14 Report 确认文案 = 官方 MainMenu/Chat/ReportConfirmation（实得「" + (pop != null ? pop.MessageShown : "<null>") + "」）");
            ClickPopupButton(pop, "ButtonLeft");
            Ok(SocialData.ChatMessages.Count == beforeReport && SocialData.Friends.Count == friendsBefore, "C14 Report 确认后不伪造本地状态改变（消息数/好友数不变，仅离线日志）");
            Ok(ChatPanel.LastOfflineNotice == ChatPanel.OfflineReportNotice, "C14b 会话447：Report 确认后给用户明确的离线边界提示（不上报、不冒充成功）：「" + (ChatPanel.LastOfflineNotice ?? "<null>") + "」");
        }

        // ---- 会话447：缺 PlayerId 的消息点 Block ⇒ 不能定位要屏蔽谁；给边界提示、不假装已屏蔽（面板不收起、名单不写） ----
        {
            var noId = new SocialData.ChatMessage { Sender = "NoIdSender", PlayerId = null, Text = "离线夹具：没有 playerId 的消息", Mine = false, Type = SocialData.ChatMessage.TypeMessage, Channel = "Global" };
            chat.ShowOptionsFor(noId, 0f);
            var blkWbNo = FindDeep(opt.transform, "Buttons/Block/Hit") != null ? FindDeep(opt.transform, "Buttons/Block/Hit").GetComponent<WindowButton>() : null;
            Ok(blkWbNo != null && blkWbNo.onClick != null, "C12b 前提：无 id 消息也能开选项面板、Block 命中件可点");
            if (blkWbNo != null)
            {
                ChatPanel.LastOfflineNotice = null;
                blkWbNo.onClick();
                var popNo = _wm.popUpWindow as PopUpGameWindow;
                ClickPopupButton(popNo, "ButtonLeft");
                Ok(ChatPanel.LastOfflineNotice == ChatPanel.OfflineBlockNoIdNotice, "C12c ★ 缺 PlayerId 的 Block：给明确离线边界提示「" + (ChatPanel.LastOfflineNotice ?? "<null>") + "」");
                Ok(opt.activeSelf && chat.OptionsFor == noId, "C12d 未屏蔽成功 ⇒ 选项面板保持打开、OptionsFor 不变（不静默收起装成功）");
                Ok(!File.Exists(SaveCenter.PathOf(SaveKeys.BlockedPlayers)) || !File.ReadAllText(SaveCenter.PathOf(SaveKeys.BlockedPlayers)).Contains("NoIdSender"), "C12e 屏蔽名单也没有被写进任何东西");
                chat.ShowOptionsFor(orin, 0f);   // 还原成下面的真实 Block 用例所点的 Orin
            }
        }

        // ---- Block：官方确认 → 落盘屏蔽 → 本地立即清历史/预览；重启仍过滤；后续入站被滤 ----
        int beforeBlock = SocialData.ChatMessages.Count;
        var blkWb = FindDeep(opt.transform, "Buttons/Block/Hit") != null ? FindDeep(opt.transform, "Buttons/Block/Hit").GetComponent<WindowButton>() : null;
        Ok(blkWb != null && blkWb.onClick != null, "C12 Block 命中件可点");
        if (blkWb != null && blkWb.onClick != null)
        {
            blkWb.onClick();
            var pop = _wm.popUpWindow as PopUpGameWindow;
            string want = string.Format(Loc.T("MainMenu/Chat/BlockConfirmation"), orinName);
            Ok(pop != null && pop.MessageShown == want, "C12 Block 确认文案 = 官方 MainMenu/Chat/BlockConfirmation 填名字（实得「" + (pop != null ? pop.MessageShown : "<null>") + "」）");
            ClickPopupButton(pop, "ButtonLeft");
        }
        Ok(ChatCache.CheckBlockedList("offline-sample-orin"), "C12 确认后屏蔽名单含 offline-sample-orin");
        Ok(File.Exists(SaveCenter.PathOf(SaveKeys.BlockedPlayers)) && File.ReadAllText(SaveCenter.PathOf(SaveKeys.BlockedPlayers)).Contains("offline-sample-orin"), "C12 屏蔽名单已落盘 BlockedPlayers.json");
        int afterBlock = 0; bool orinLeft = false; foreach (var m in SocialData.ChatMessages) { if (m.PlayerId == "offline-sample-orin") orinLeft = true; else if (m.Channel == "Global") afterBlock++; }
        Ok(!orinLeft && afterBlock == beforeBlock - 1, "C12 屏蔽后本地历史立即清除 Orin 的消息（剩 " + afterBlock + " 条 Global）");
        Ok(chat.OptionsPanel != null && !chat.OptionsPanel.activeSelf, "C12 屏蔽后选项面板收起");
        var rowsAfterBlock = ChatTabRows(chat);
        bool orinRow = false; foreach (var t in rowsAfterBlock) if (t.Contains("Orin")) orinRow = true;
        Ok(!orinRow, "C12 聊天页重画后不再有 Orin 的行");
        string bp1 = PreviewText(_menu, 1), bp2 = PreviewText(_menu, 2);
        Ok(_menu.ChatPreviewVisible && !bp1.Contains("Orin") && !bp2.Contains("Orin"), "C12 主菜单预览立即刷新且不含被屏蔽者");

        // 屏蔽后的入站：被屏蔽者被滤掉；其他人正常入站并刷新 UI/预览/落盘
        int beforeIn = SocialData.ChatMessages.Count;
        var filtered = SocialOfflineStore.TryPost("Global", new SocialData.ChatMessage { Sender = orinName, PlayerId = "offline-sample-orin", Text = "屏蔽后不该出现的入站", Mine = false });
        Ok(!filtered.Posted && filtered.Filtered && SocialData.ChatMessages.Count == beforeIn, "C12 TryPost：屏蔽玩家的入站被过滤，不入表");
        var inbound = SocialOfflineStore.TryPost("Global", new SocialData.ChatMessage { Sender = "Vesper" + SocialOfflineStore.SampleMark, PlayerId = "offline-sample-vesper", Text = "SOCIAL446 样例入站回复", Mine = false });
        Ok(inbound.Posted && inbound.Saved, "S3 TryPost：未屏蔽的入站成功并落盘");
        Ok(SocialData.ChatMessages.Count == beforeIn + 1, "S3 入站后消息表 +1");
        Ok(BuiltRows(chat) == beforeIn + 1, "S3 入站后已开着的聊天页即时重画（行数 " + BuiltRows(chat) + "）");
        string ip2 = PreviewText(_menu, 2);
        Ok(ip2.Contains("SOCIAL446 样例入站回复") && ip2.Contains("Vesper"), "S0.5 入站后主菜单预览第 2 行即时更新为最新入站（实得「" + ip2 + "」）");

        // 屏蔽重启仍生效
        SocialOfflineStore.ReloadForTest();
        Ok(ChatCache.CheckBlockedList("offline-sample-orin"), "C12 重载（模拟重启）后屏蔽名单仍含 Orin");
        bool orinAfterReload = false; bool inboundAfterReload = false;
        foreach (var m in SocialData.ChatMessages) { if (m.PlayerId == "offline-sample-orin") orinAfterReload = true; if (m.Text == "SOCIAL446 样例入站回复") inboundAfterReload = true; }
        Ok(!orinAfterReload, "C12 重载后历史里仍没有被屏蔽者的消息");
        Ok(inboundAfterReload && SocialData.ChatMessages.Count == beforeIn + 1, "C10 重载后保留入站消息（共 " + SocialData.ChatMessages.Count + " 条）");
        chat.RefreshMessages(); _menu.UpdateChatPreviews();
        Ok(ChatTabRows(chat).Count == beforeIn + 1 && !PreviewText(_menu, 2).Contains("Orin"), "C12 重载后重画：行数正确、预览不含 Orin");
    }

    static void SectionTranslation(ChatPanel chat)
    {
        Debug.Log(P + "--- S3/C18 · 点消息行翻译：原版三态机只走「失败回 Normal」支（不伪造 Translated） ---");
        const string target = "SOCIAL446 样例入站回复";
        SocialData.ChatMessage m = null;
        foreach (var x in SocialData.ChatMessages) if (x != null && x.Text == target) { m = x; break; }
        Ok(m != null && m.TranslationStatus == ChatMessageRow.TransNormal, "C18 前提：找到 Vesper 入站消息，初始 Normal");
        if (m == null) return;
        chat.RefreshMessages();
        Transform content = chat.CurrentTabView != null ? chat.CurrentTabView.transform.Find("Viewport/Content") : null;
        Func<Transform> findHit = () =>
        {
            if (content == null) return null;
            for (int i = 0; i < content.childCount; i++)
            {
                var row = content.GetChild(i);
                if (row == null || row.name != "ChatMessageRow") continue;
                var msgT = row.Find("Message");
                var lb = msgT != null ? msgT.GetComponent<Label>() : null;
                if (lb != null && (lb.Text ?? "").Contains(target)) return row.Find("MessageHit");
            }
            return null;
        };
        var hitT = findHit();
        var hitWb = hitT != null ? hitT.GetComponent<WindowButton>() : null;
        Ok(hitWb != null && hitWb.onClick != null, "C18 前提：该消息行的整行命中件 `MessageHit` 可点（原版 OnMessageClicked）");
        if (hitWb == null) return;
        var savedNotice = ChatPanel.LastOfflineNotice;
        ChatMessageRow.ResetTranslationStateForTest();
        ChatMessageRow.TranslateClockForTest = 1000;
        try
        {
            hitWb.Click();
            Ok(m.TranslationStatus == ChatMessageRow.TransTranslating && ChatMessageRow.PendingTranslationCount == 1, "C18 ★ 点消息行 ⇒ 进入原版 `Translating(1)`（在途 1 条）");
            string shown = "";
            content = chat.CurrentTabView != null ? chat.CurrentTabView.transform.Find("Viewport/Content") : null;
            for (int i = 0; content != null && i < content.childCount; i++)
            {
                var row = content.GetChild(i); if (row == null || row.name != "ChatMessageRow") continue;
                var lb = row.Find("Message") != null ? row.Find("Message").GetComponent<Label>() : null;
                if (lb != null && (lb.Text ?? "").Contains(target)) shown = lb.Text;
            }
            string tip = Loc.T(ChatMessageRow.TranslatingTipTerm);
            Ok(shown.Contains(target) && shown.Contains(tip) && shown.TrimEnd().EndsWith(")"), "C18b Translating 行正文 = 原文 + 官方尾注「" + tip + "」（实得「" + shown + "」，不编译文）");
            Ok(ChatPanel.LastOfflineNotice == ChatMessageRow.OfflineTranslateNotice, "C18c 同时记录离线边界提示（不冒充已翻译）");
            var hitAgainT = findHit();
            var hitAgain = hitAgainT != null ? hitAgainT.GetComponent<WindowButton>() : null;
            if (hitAgain != null) hitAgain.Click();
            Ok(m.TranslationStatus == ChatMessageRow.TransTranslating && ChatMessageRow.PendingTranslationCount == 1, "C18d 在途时再点同一行 ⇒ 原版第一句 `status != Normal ⇒ return`，不重复提交");
            ChatMessageRow.TickTranslations(1200);
            Ok(m.TranslationStatus == ChatMessageRow.TransTranslating, "C18e 未到期（1200 < 1450ms）仍在途，不提前收口");
            ChatMessageRow.TickTranslations(1450);
            Ok(m.TranslationStatus == ChatMessageRow.TransNormal && ChatMessageRow.PendingTranslationCount == 0, "C18f ★ 到期 ⇒ 离线无 `TranslationService`，按原版 onError 回到 `Normal`（从未进入 Translated(2)）");
            Ok(string.IsNullOrEmpty(m.TranslatedText), "C18g 不伪造译文（TranslatedText 仍为空）");
            string after = "";
            content = chat.CurrentTabView != null ? chat.CurrentTabView.transform.Find("Viewport/Content") : null;
            for (int i = 0; content != null && i < content.childCount; i++)
            {
                var row = content.GetChild(i); if (row == null || row.name != "ChatMessageRow") continue;
                var lb = row.Find("Message") != null ? row.Find("Message").GetComponent<Label>() : null;
                if (lb != null && (lb.Text ?? "").Contains(target)) after = lb.Text;
            }
            Ok(after == target && !after.Contains("(" + tip + ")"), "C18h 收口后正文恢复原文、尾注消失（实得「" + after + "」）");
            Ok(ChatPanel.LastOfflineNotice == ChatMessageRow.OfflineTranslateNotice, "C18i 收口时向用户给出离线边界提示：「" + ChatMessageRow.OfflineTranslateNotice + "」");
            // 非 Message/Announcement（例如系统事件）不触发翻译；原版 `OnMessageClicked` 只对 50/100 调 TranslateMessage
            var sys = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeJoin, Sender = "x", LocData = "", Channel = "Alliance", Text = "" };
            Ok(!ChatMessageRow.BeginTranslate(chat, sys) && sys.TranslationStatus == ChatMessageRow.TransNormal, "C18j 系统事件类型不进入翻译（保持 Normal）");
            // 持久化兜底：在途态(1) 不写进聊天档（请求是内存态；重启不能永远停在「正在转换」）
            string raw = File.Exists(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)) ? File.ReadAllText(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey)) : "";
            Ok(!raw.Contains("\"translationStatus\":1"), "C18k 聊天档里没有残留的 translationStatus:1");
        }
        finally
        {
            ChatMessageRow.ResetTranslationStateForTest();
            ChatPanel.LastOfflineNotice = savedNotice;
        }
    }

    static void SectionMute(ChatPanel chat)
    {
        Debug.Log(P + "--- S3/C17 · 本地模拟禁言：per-channel · 官方 ChatBanned · 落盘重载仍生效 ---");
        var input = ChatSend.InputOf(chat);
        if (input == null) { Ok(false, "C17 前提：输入件不在"); return; }
        Ok(!SocialOfflineStore.IsChannelMuted(0) && !ChatSend.IsBanned(chat), "C17 默认不禁言（Global）");
        Ok(input.PlaceholderLabel != null && input.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/TypeMessage"), "C17 默认占位 = 官方 TypeMessage");
        SocialOfflineStore.SetChannelMuted(0, true);
        Ok(SocialOfflineStore.IsChannelMuted(0) && !SocialOfflineStore.IsChannelMuted(1), "C17 设 Global 禁言 ⇒ Global true / Alliance false");
        Ok(ChatSend.IsBanned(chat) && chat.CurrentChannelType() == 0, "C17 当前 Global 页被判禁言");
        Ok(input.PlaceholderLabel != null && input.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/ChatBanned"), "C17 禁言文案 = 官方 Loc.T(\"MainMenu/Chat/ChatBanned\")（实得「" + (input.PlaceholderLabel != null ? input.PlaceholderLabel.Text : "<null>") + "」）");
        var sendNode = chat.transform.Find(ChatSend.SendPath);
        var sendWb = sendNode != null ? sendNode.GetComponentInChildren<WindowButton>(true) : null;
        Ok(sendWb != null && !sendWb.Interactable, "C17 禁言时发送键不可交互（Interactable=false）");
        input.EndEdit(false);
        ChatSend.Begin(chat);
        Ok(!input.Editing, "C17 禁言时点输入框经 ChatSend.Begin 不进入编辑态");
        int n = SocialData.ChatMessages.Count;
        input.SetValue("SOCIAL446 禁言时不该发出");
        bool bannedSend = ChatSend.Send(chat);
        Ok(!bannedSend && SocialData.ChatMessages.Count == n, "C17 禁言时 ChatSend.Send 返回 false、不入表");
        Ok(File.Exists(SaveCenter.PathOf(SocialOfflineStore.LocalStateKey)), "C17 禁言状态落盘 _ours_SocialLocalState.json");

        SocialOfflineStore.ReloadForTest();
        Ok(SocialOfflineStore.IsChannelMuted(0), "C17 重载后 Global 禁言仍生效（盘上读回）");
        chat.CheckChatBan();
        Ok(ChatSend.IsBanned(chat) && input.PlaceholderLabel != null && input.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/ChatBanned"), "C17 重载后 CheckChatBan 仍显示官方禁言文案");
        SocialOfflineStore.ClearMutesForTest();
        Ok(!SocialOfflineStore.IsChannelMuted(0) && !ChatSend.IsBanned(chat), "C17 清禁言后恢复");
        Ok(sendWb != null && sendWb.Interactable && input.PlaceholderLabel != null && input.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/TypeMessage"), "C17 解禁后发送键恢复、占位回官方 TypeMessage");
        SocialOfflineStore.ReloadForTest();
        Ok(!SocialOfflineStore.IsChannelMuted(0), "C17 清禁言后重载仍为 false（不误伤）");
        chat.RefreshMessages(); _menu.UpdateChatPreviews();
    }

    static ChatPanel SectionAllianceDynamic(ChatPanel chat)
    {
        Debug.Log(P + "--- S3/C04 · 频道动态：未入盟禁发 Alliance → 入盟后 2 键、Alliance 可发、Global 预览不被联盟消息污染 ---");
        var reply = SocialOfflineStore.TryPost("Alliance", new SocialData.ChatMessage { Sender = ProfileData.PlayerName, Text = "未入盟不该发出", Mine = true });
        Ok(!reply.Posted && reply.Reason == "channel_inactive" && CountChannel("Alliance") == 0, "C04 未入盟往 Alliance 发 ⇒ 拒收（channel_inactive），无 Alliance 消息");
        Ok(ChatPanel.ComputeSubscribedChannels().Count == 1, "C04 未入盟订阅表 = [Global]");
        chat.Close();

        SocialData.AllianceName = "SocialOfflineProbeAlliance";
        Ok(ChatPanel.ComputeSubscribedChannels().Count == 2 && SocialOfflineStore.IsAllianceChannelActive(), "C04 入盟后订阅表 = [Global, Alliance]");
        var c2 = _menu.OpenChat();
        Ok(c2 != null && c2.CurrentState == WindowState.Open && c2 != chat, "C04 重新开聊天窗得到按当下联盟状态重建的新实例");
        if (c2 == null) return chat;
        Ok(c2.ActiveChannels.Count == 2 && c2.ActiveChannels[0] == "Global" && c2.ActiveChannels[1] == "Alliance", "C04 入盟后 2 个频道键（Global → Alliance）");
        Ok(c2.tabs.Count == 2 && c2.CurrentChannelName == "Global", "C04 两页签建出，默认仍 Global");
        c2.tabButtons.Click(1);
        Ok(c2.CurrentTabView is ChatTab && c2.CurrentChannelName == "Alliance" && c2.CurrentChannelType() == 1, "C04 点第二键 ⇒ 当前页 = Alliance（频道号 1）");
        Ok(!ChatSend.IsBanned(c2), "C17 未禁言的 Alliance 频道可发");
        var input2 = ChatSend.InputOf(c2);
        bool okAlliance = input2 != null && TypeInto(input2, "SOCIAL446 联盟频道消息") && ChatSend.Send(c2);
        Ok(okAlliance, "C04 Alliance 频道发送成功");
        var lastAll = LastOfChannel("Alliance");
        Ok(lastAll != null && lastAll.Text == "SOCIAL446 联盟频道消息" && lastAll.Mine && lastAll.Channel == "Alliance", "C04 Alliance 消息入表（Channel=Alliance / Mine=true）");
        Ok(CountChannel("Global") == 5, "C04 Alliance 发送不影响 Global 频道的 5 条");
        string ap1 = PreviewText(_menu, 1), ap2 = PreviewText(_menu, 2);
        Ok(!ap1.Contains("联盟频道消息") && !ap2.Contains("联盟频道消息"), "C04 Global 主菜单预览不被 Alliance 消息污染");
        string rawChat = File.ReadAllText(SaveCenter.PathOf(SocialOfflineStore.ChatHistoryKey));
        Ok(rawChat.Contains("SOCIAL446 联盟频道消息") && rawChat.Contains("\"channel\":\"Alliance\""), "C10 Alliance 消息按频道落盘");

        // 禁言分频道：只禁 Alliance ⇒ 当前页被禁、切回 Global 不受影响
        SocialOfflineStore.SetChannelMuted(1, true);
        Ok(ChatSend.IsBanned(c2) && input2.PlaceholderLabel != null && input2.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/ChatBanned"), "C17 只禁 Alliance：当前 Alliance 页禁言（官方文案）");
        c2.tabButtons.Click(0);
        Ok(c2.CurrentChannelName == "Global" && !ChatSend.IsBanned(c2), "C17 切回 Global：不受 Alliance 禁言影响");
        Ok(input2.PlaceholderLabel != null && input2.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/TypeMessage"), "C17 切页后占位回官方 TypeMessage");
        c2.tabButtons.Click(1);
        Ok(ChatSend.IsBanned(c2), "C17 再切回 Alliance：禁言重查生效");
        SocialOfflineStore.ClearMutesForTest();
        c2.CheckChatBan();
        Ok(!ChatSend.IsBanned(c2) && input2.PlaceholderLabel != null && input2.PlaceholderLabel.Text == Loc.T("MainMenu/Chat/TypeMessage"), "C17 清禁言后 Alliance 恢复可发");
        c2.tabButtons.Click(0);

        SocialOfflineStore.ReloadForTest();
        Ok(CountChannel("Alliance") == 1 && CountChannel("Global") == 5, "C10 重载后两频道历史都在（Alliance 1 / Global 5）");
        c2.RefreshMessages();
        SocialData.AllianceName = _prevAlliance;
        Ok(ChatPanel.ComputeSubscribedChannels().Count == 1, "C04 退盟后订阅表回 [Global]");
        c2.Close();
        return c2;
    }

    static void SectionFriendsAndBadges(ChatPanel chatOpenOrNull)
    {
        Debug.Log(P + "--- S1/F02–F10 · 好友页三态 / 加好友 / 官方失败提示 / 三行内钮 / 删除官方确认；S05 红点 ---");
        // 目前好友：3 种子 + Orin（聊天 Add 入库）= 4；Bram 在、Aragorn 尚未加
        Ok(SocialData.Friends.Count == 4, "F04 进入好友段前提：好友 4 条（3 种子 + 聊天加的 Orin；实得 " + SocialData.Friends.Count + "）");
        var sw = SocialWindow.Create(_wm);
        _wm.OpenWindow(sw);
        Ok(sw.CurrentState == WindowState.Open, "S1 前提：SocialWindow 打开");
        sw.tabButtons.Click(1);   // Friends
        var page = sw.PageFriends;
        Ok(page != null && page.gameObject.activeSelf, "S1 切到 Friends 页（active）");
        if (page == null) return;
        page.RebuildForTest();
        var content = page.transform.Find("Friends List/Friends Container/Viewport/Content");
        Ok(content != null, "S1 前提：Friends Container/Viewport/Content 行容器在");
        if (content == null) return;
        var rows = FriendRows(content);
        Ok(rows.Count == 4, "S1 4 条好友 ⇒ 建出 4 行（实得 " + rows.Count + "）");
        var vesper = FindFriendRow(content, "Vesper" + SocialOfflineStore.SampleMark);
        var kestrel = FindFriendRow(content, "Kestrel" + SocialOfflineStore.SampleMark);
        var bram = FindFriendRow(content, "Bram" + SocialOfflineStore.SampleMark);
        var orin = FindFriendRow(content, "Orin" + SocialOfflineStore.SampleMark);
        Ok(vesper != null && kestrel != null && bram != null && orin != null, "F05 四行名字都渲染出来（Vesper/Kestrel/Bram/Orin）");
        Ok(StateOn(vesper, "Connected Image") && !StateOn(vesper, "Disconnected"), "F07 Connected 好友 Vesper：亮在线点、不亮离线点");
        Ok(StateOn(kestrel, "Connected Image") && !StateOn(kestrel, "Disconnected"), "F07 Away 好友 Kestrel：亮在线图（Away 色）");
        Ok(!StateOn(bram, "Connected Image") && StateOn(bram, "Disconnected"), "F07 Disconnected 好友 Bram：亮离线点");
        var kq = kestrel != null ? kestrel.Find("Connection Status/Connected Image") : null;
        var kqi = kq != null ? kq.GetComponent<ImageQuad>() : null;
        Ok(kqi != null && Mathf.Abs(kqi.Tint.r - 0.9960785f) < 0.01f && Mathf.Abs(kqi.Tint.g - 0.5960785f) < 0.01f, "F07 Away 点着 AwayColor (0.996,0.596,0.118)");
        var vq = vesper != null ? vesper.Find("Connection Status/Connected Image") : null;
        var vqi = vq != null ? vq.GetComponent<ImageQuad>() : null;
        Ok(vqi != null && Mathf.Abs(vqi.Tint.r - 0.3093533f) < 0.01f && Mathf.Abs(vqi.Tint.g - 0.6415094f) < 0.01f, "F07 Connected 点着 ConnectedColor (0.309,0.642,0.257)");
        var sorted = FriendsTab.SortedFriendsForTest();
        Ok(sorted.Count == 4 && sorted[0].Name.StartsWith("Vesper"), "F06 排序：Connected 的 Vesper 排最前（降序名 + 稳定在线优先）");
        int ior = -1, ik = -1; for (int i = 0; i < sorted.Count; i++) { if (sorted[i].Name.StartsWith("Orin")) ior = i; if (sorted[i].Name.StartsWith("Kestrel")) ik = i; }
        Ok(ior >= 0 && ik >= 0 && ior < ik, "F06 只有 Connected 优先：Disconnected 的 Orin 仍排在 Away 的 Kestrel 之前（旧实现按 bool Online 会把 Away 提前 ⇒ 红）");

        // ---- S05 红点：FriendsBadge 只数挂起练习挑战，由 ChallengeData 变更即时刷新 ----
        SocialBadgeProviders.EnsureRegistered(); ChallengeData.ClearPending();
        var fbadgeQuad = sw.Badges != null && sw.Badges.Length > 1 ? sw.Badges[1] : null;
        var fbadge = fbadgeQuad != null ? fbadgeQuad.GetComponent<UiBadgeNotification>() : null;
        Ok(fbadge != null, "S05 前提：Friends 页签红点组件在");
        if (fbadge != null)
        {
            fbadge.Recount(); fbadge.SnapToTargetForTest();
            Ok(fbadge.CurrentCount == 0 && Mathf.Abs(fbadge.TargetFade) < 0.001f, "S05 无挂起挑战 ⇒ Friends 键计数 0 / 目标 alpha 0");
            ChallengeData.AddPending(new PracticeChallenge { PlayerName = "OfflineRival", ModeKey = "MainMenu/GameMode/Skirmish" });
            int mgrCount = 0; List<BadgeNotification> nb;
            if (UiBadgeNotificationManager.Notifications.TryGetValue(typeof(FriendsBadge), out nb) && nb != null) mgrCount = nb.Count;
            Ok(mgrCount == 1, "S05 AddPending 后管理器里 FriendsBadge 通知即时 = 1（实得 " + mgrCount + "；旧实现只刷兄弟类 ChallengeMatch ⇒ 这里仍 0）");
            fbadge.Recount(); fbadge.SnapToTargetForTest();
            Ok(fbadge.CurrentCount == 1 && Mathf.Abs(fbadge.TargetFade - 1f) < 0.001f, "S05 Friends 键组件 Recount ⇒ CurrentCount=1 / TargetFade=1");
            ChallengeData.AddPending(new PracticeChallenge { PlayerName = "OfflineRival2", ModeKey = "MainMenu/GameMode/Skirmish" });
            UiBadgeNotificationManager.Refresh(typeof(FriendsBadge));
            fbadge.Recount(); fbadge.SnapToTargetForTest();
            Ok(fbadge.CurrentCount == 2, "S05 两条挂起 ⇒ Friends 键计数 2");
            Ok(ChallengeData.RemovePending("OfflineRival") && ChallengeData.RemovePending("OfflineRival2"), "S05 撤掉两条挂起");
            mgrCount = 0; if (UiBadgeNotificationManager.Notifications.TryGetValue(typeof(FriendsBadge), out nb) && nb != null) mgrCount = nb.Count;
            Ok(mgrCount == 0, "S05 RemovePending 后 FriendsBadge 通知即时归零（实得 " + mgrCount + "）");
            fbadge.Recount(); fbadge.SnapToTargetForTest();
            Ok(fbadge.CurrentCount == 0 && Mathf.Abs(fbadge.TargetFade) < 0.001f, "S05 撤完 ⇒ 组件计数 0 / 目标 alpha 0");
            ChallengeData.AddPending(new PracticeChallenge { PlayerName = "OfflineRival3", ModeKey = "MainMenu/GameMode/Skirmish" });
            fbadge.Recount(); Ok(fbadge.CurrentCount == 1, "S05 再加一条供收尾前确认");
            ChallengeData.ClearPending();
            mgrCount = 0; if (UiBadgeNotificationManager.Notifications.TryGetValue(typeof(FriendsBadge), out nb) && nb != null) mgrCount = nb.Count;
            Ok(mgrCount == 0, "S05 ClearPending 后即时归零（实得 " + mgrCount + "）");
            fbadge.Recount(); fbadge.SnapToTargetForTest();
            Ok(fbadge.CurrentCount == 0, "S05 ClearPending 后组件计数 0");
        }

        // ---- F03 加好友：合法名 → 真入库 → 行出现 → 落盘 ----
        var addHit = FindDeep(page.transform, "Header/Find players panel/Add Friend Button/Hit");
        var addWb = addHit != null ? addHit.GetComponent<WindowButton>() : null;
        Ok(page.SearchInput != null && addWb != null && addWb.onClick != null, "F03 前提：搜索框输入件 + Add Friend 命中件在");
        if (page.SearchInput == null || addWb == null) return;
        Ok(TypeInto(page.SearchInput, "Aragorn"), "F03 往搜索框真输入 Aragorn");
        addWb.onClick();
        Ok(SocialData.Friends.Exists(f => f != null && f.Name == "Aragorn"), "F03 Add Friend ⇒ Aragorn 真进好友表");
        Ok(SocialData.Friends.Count == 5, "F03 好友数 4 → 5（实得 " + SocialData.Friends.Count + "）");
        var aragorn = FindFriendRow(content, "Aragorn");
        Ok(aragorn != null && FriendRows(content).Count == 5, "F03 新好友行出现（5 行，含 Aragorn）");
        Ok(!string.IsNullOrEmpty(page.LastAddFriendNotice) && page.LastAddFriendNotice.Contains("离线"), "F03 反馈明示离线本地结果：「" + page.LastAddFriendNotice + "」");
        var af = SocialData.Friends.Find(f => f != null && f.Name == "Aragorn");
        Ok(af != null && !string.IsNullOrEmpty(af.Id) && af.Id.StartsWith("offline-local-"), "F03 离线生成稳定本地 id（" + (af != null ? af.Id : "<null>") + "）");
        string rawF = File.ReadAllText(SaveCenter.PathOf(SaveKeys.FriendsData));
        Ok(rawF.Contains("Aragorn") && rawF.Contains(af.Id), "F04 新好友整表落盘 FriendsData.json");
        Ok(page.SearchInput.Value == "", "F03 成功后搜索框清空");

        // ---- F02 非法 / 重复 / 本人 → 官方 InvalidName ----
        ExpectAddNotice(page, addWb, ProfileData.PlayerName, "Demo/FriendsMenu/InvalidName", "本人名", 5);
        ExpectAddNotice(page, addWb, "  aragorn  ", "Demo/FriendsMenu/InvalidName", "已有好友（Trim + 忽略大小写）", 5);
        ExpectAddNotice(page, addWb, "   ", "Demo/FriendsMenu/InvalidName", "纯空白", 5);
        // ---- F03 查无此人（离线目录策略）→ 官方 CantFind ----
        ExpectAddNotice(page, addWb, "!!!", "Demo/FriendsMenu/CantFind", "离线目录不可解析名 !!!", 5);

        // ---- 落盘重载：Aragorn 仍在 ----
        SocialOfflineStore.ReloadForTest();
        page.RefreshStatuses();
        Ok(SocialData.Friends.Count == 5 && SocialData.Friends.Exists(f => f != null && f.Name == "Aragorn"), "F04 重载后 5 条好友仍在（含 Aragorn）");
        Ok(FriendRows(content).Count == 5 && FindFriendRow(content, "Aragorn") != null, "F04 重载重画后 5 行、Aragorn 行仍在");

        // ---- F10 删除：官方三键确认；取消不删；确认删除并重载不返 ----
        bram = FindFriendRow(content, "Bram" + SocialOfflineStore.SampleMark);
        var delWb = ButtonInRow(bram, "Delete friend button");
        Ok(delWb != null && delWb.onClick != null, "F10 前提：Bram 行的 Delete 钮可点");
        if (delWb != null)
        {
            delWb.onClick();
            var pop = _wm.popUpWindow as PopUpGameWindow;
            string wantText = string.Format(Loc.T("Demo/FriendsMenu/DeleteFriendConfirmation"), "Bram" + SocialOfflineStore.SampleMark);
            Ok(pop != null && pop.MessageShown == wantText, "F10 删除确认正文 = 官方 DeleteFriendConfirmation 填好友名（实得「" + (pop != null ? pop.MessageShown : "<null>") + "」）");
            Ok(pop != null && pop.PrimaryShown == Loc.T("Demo/FriendsMenu/DeleteFriendButton"), "F10 确认钮文案 = 官方 DeleteFriendButton（实得「" + (pop != null ? pop.PrimaryShown : "<null>") + "」）");
            Ok(pop != null && pop.SecondaryShown == Loc.T("Demo/MainMenu/CancelButton"), "F10 取消钮文案 = 官方 Demo/MainMenu/CancelButton（实得「" + (pop != null ? pop.SecondaryShown : "<null>") + "」）");
            ClickPopupButton(pop, "ButtonRight");     // 取消
            Ok(SocialData.Friends.Exists(f => f != null && f.Name == "Bram" + SocialOfflineStore.SampleMark), "F10 点取消 ⇒ Bram 仍在好友表");
            Ok(FriendRows(content).Count == 5, "F10 点取消 ⇒ 行数仍 5");
            var delWb2 = ButtonInRow(FindFriendRow(content, "Bram" + SocialOfflineStore.SampleMark), "Delete friend button");
            Ok(delWb2 != null, "F10 取消后可再次点删除");
            if (delWb2 != null)
            {
                delWb2.onClick();
                var pop2 = _wm.popUpWindow as PopUpGameWindow;
                Ok(pop2 != null && pop2.MessageShown == wantText, "F10 第二次弹同一官方确认");
                ClickPopupButton(pop2, "ButtonLeft");    // 确认删除
            }
        }
        Ok(!SocialData.Friends.Exists(f => f != null && f.Name == "Bram" + SocialOfflineStore.SampleMark), "F10 确认删除 ⇒ Bram 已从好友表移除");
        Ok(SocialData.Friends.Count == 4, "F10 好友数 5 → 4（实得 " + SocialData.Friends.Count + "）");
        Ok(FriendRows(content).Count == 4 && FindFriendRow(content, "Bram" + SocialOfflineStore.SampleMark) == null, "F10 行立即消失（4 行，无 Bram）");
        string rawAfterDel = File.ReadAllText(SaveCenter.PathOf(SaveKeys.FriendsData));
        Ok(!rawAfterDel.Contains("Bram" + SocialOfflineStore.SampleMark) && rawAfterDel.Contains("Aragorn"), "F04 删除已落盘（文件无 Bram、仍有 Aragorn）");
        SocialOfflineStore.ReloadForTest();
        page.RefreshStatuses();
        Ok(SocialData.Friends.Count == 4 && !SocialData.Friends.Exists(f => f != null && f.Name == "Bram" + SocialOfflineStore.SampleMark), "F10 重载后 Bram 不返（4 条）");
        Ok(FriendRows(content).Count == 4 && FindFriendRow(content, "Bram" + SocialOfflineStore.SampleMark) == null, "F10 重载重画后仍无 Bram 行");

        // ---- F08 行内 Show Profile → 真实对方资料窗 ----
        vesper = FindFriendRow(content, "Vesper" + SocialOfflineStore.SampleMark);
        var showProf = ButtonInRow(vesper, "Show Profile Button");
        Ok(showProf != null && showProf.onClick != null, "F08 前提：Vesper 行 Show Profile 钮可点");
        if (showProf != null)
        {
            showProf.onClick();
            var pw = PlayerProfileWindow.LastOpened;
            Ok(pw != null && pw.CurrentState == WindowState.Open, "F08 行内 Show Profile ⇒ 真开 PlayerProfileWindow（不再只写日志）");
            Ok(pw != null && pw.ViewedPlayer == "Vesper" + SocialOfflineStore.SampleMark, "F08 资料窗 ViewedPlayer = 好友 Vesper（实得「" + (pw != null ? pw.ViewedPlayer : "<null>") + "」）");
            if (pw != null) pw.Close();
        }

        // ---- F09 行内 Challenge → 带真实 name + id 的挑战弹窗 ----
        vesper = FindFriendRow(content, "Vesper" + SocialOfflineStore.SampleMark);
        var chal = ButtonInRow(vesper, "Challenge button");
        Ok(chal != null && chal.onClick != null, "F09 前提：Vesper 行 Challenge 钮可点");
        if (chal != null)
        {
            chal.onClick();
            var duel = DuelPopupWindow.LastOpened;
            string vname = "Vesper" + SocialOfflineStore.SampleMark;
            Ok(duel != null && duel.CurrentState == WindowState.Open, "F09 行内 Challenge ⇒ 真开好友挑战弹窗");
            Ok(duel != null && duel.OpponentName == vname, "F09 挑战对手名 = 好友 Vesper（实得「" + (duel != null ? duel.OpponentName : "<null>") + "」）");
            Ok(duel != null && duel.PlayerId == "offline-sample-vesper", "F09 挑战 PlayerId = friend.Id offline-sample-vesper（实得「" + (duel != null ? duel.PlayerId : "<null>") + "」）");
            var ml = FindDeep(duel != null ? duel.transform : null, "MessageText");
            var mll = ml != null ? ml.GetComponent<Label>() : null;
            Ok(mll != null && mll.Text == string.Format(DuelPopupWindow.MessageFormat, vname), "F09 弹窗正文 = 官方模板填好友名");
            if (duel != null) _wm.CloseWindow<DuelPopupWindow>();
        }
        sw.Close();
    }

    static void SectionFinalPersistence()
    {
        Debug.Log(P + "--- 收尾核对：好友 / 聊天 / 屏蔽 / 禁言 全部重启后一致 ---");
        SocialOfflineStore.ReloadForTest();
        Ok(SocialData.Friends.Count == 4, "持久化：好友 4 条（Vesper/Kestrel/Orin/Aragorn）实得 " + SocialData.Friends.Count);
        Ok(SocialData.Friends.Exists(f => f != null && f.Id == "offline-sample-orin") && SocialData.Friends.Exists(f => f != null && f.Name == "Aragorn"), "持久化：Orin 与 Aragorn 都在");
        Ok(!SocialData.Friends.Exists(f => f != null && f.Name.StartsWith("Bram")), "持久化：Bram 已删不在");
        Ok(ChatCache.CheckBlockedList("offline-sample-orin"), "持久化：屏蔽名单仍含 Orin");
        Ok(CountChannel("Global") == 5 && CountChannel("Alliance") == 1, "持久化：聊天 Global 5 / Alliance 1");
        Ok(!SocialOfflineStore.IsChannelMuted(0) && !SocialOfflineStore.IsChannelMuted(1), "持久化：禁言默认已清（两频道 false）");
    }

    // ============================================================ 夹具 / 小工具
    static void ExpectAddNotice(FriendsTab page, WindowButton addWb, string input, string termKey, string what, int expectCount)
    {
        Ok(TypeInto(page.SearchInput, input), "F02 输入「" + what + "」");
        addWb.onClick();
        string want = Loc.T(termKey);
        Ok(page.LastAddFriendNotice == want, "F02 " + what + " ⇒ LastAddFriendNotice = 官方 " + termKey + "（实得「" + page.LastAddFriendNotice + "」）");
        var pop = _wm.popUpWindow as PopUpGameWindow;
        Ok(pop != null && pop.MessageShown == want, "F02 " + what + " ⇒ 真弹消息窗且正文 = 官方 " + termKey + "（实得「" + (pop != null ? pop.MessageShown : "<null>") + "」）");
        Ok(SocialData.Friends.Count == expectCount, "F02 " + what + " ⇒ 好友表不变（仍 " + expectCount + " 条）");
        _wm.HidePopUp(true);
    }

    static Label PreviewLabel(MainMenuRuntime menu, int row)
    {
        if (menu == null) return null;
        var t = FindDeep(menu.transform, row == 1 ? "Message Preview" : "Message Preview (1)");
        return t != null ? t.GetComponent<Label>() : null;
    }

    static string PreviewText(MainMenuRuntime menu, int row)
    {
        var lb = PreviewLabel(menu, row);
        return lb != null ? (lb.Text ?? "") : "";
    }

    static bool TypeInto(TextInputField f, string s)
    {
        if (f == null) return false;
        f.EndEdit(false);
        f.BeginEdit();
        f.FeedText(s);
        f.Tick();
        return f.Value == s;
    }

    static int BuiltRows(ChatPanel chat)
    {
        var tab = chat != null ? chat.CurrentTabView as ChatTab : null;
        return tab != null ? tab.BuiltRows : -1;
    }

    /// <summary>读当前活动 ChatTab 画出来的每一行正文（读渲染树里的 Label，不读数据表）。</summary>
    static List<string> ChatTabRows(ChatPanel chat)
    {
        var list = new List<string>();
        var tab = chat != null ? chat.CurrentTabView as ChatTab : null;
        if (tab == null) return list;
        var content = tab.transform.Find("Viewport/Content");
        if (content == null) return list;
        for (int i = 0; i < content.childCount; i++)
        {
            var row = content.GetChild(i);
            if (row.name != "ChatMessageRow") continue;
            var lb = row.Find("Message") != null ? row.Find("Message").GetComponent<Label>() : null;
            list.Add(lb != null ? (lb.Text ?? "") : "<无正文标签>");
        }
        return list;
    }

    /// <summary>读当前活动 ChatTab 画出来的每一行的**发信人节点**（原版 `ChatMessageRow/{Player|Friend} Header/Sender`；
    /// 与正文 `Message` 是两个独立节点 —— 会话447 订正初始种子断言时补的读口）。</summary>
    static List<string> ChatTabSenders(ChatPanel chat)
    {
        var list = new List<string>();
        var tab = chat != null ? chat.CurrentTabView as ChatTab : null;
        if (tab == null) return list;
        var content = tab.transform.Find("Viewport/Content");
        if (content == null) return list;
        for (int i = 0; i < content.childCount; i++)
        {
            var row = content.GetChild(i);
            if (row.name != "ChatMessageRow") continue;
            Transform st = row.Find("Friend Header/Sender");
            if (st == null) st = row.Find("Player Header/Sender");
            var lb = st != null ? st.GetComponent<Label>() : null;
            list.Add(lb != null ? (lb.Text ?? "") : "<无发信人标签>");
        }
        return list;
    }

    static int CountChannel(string channel) { int n = 0; foreach (var m in SocialData.ChatMessages) if (m != null && m.Channel == channel) n++; return n; }
    static List<SocialData.ChatMessage> GlobalMessages() { var l = new List<SocialData.ChatMessage>(); foreach (var m in SocialData.ChatMessages) if (m != null && m.Channel == "Global") l.Add(m); return l; }
    static SocialData.ChatMessage LastGlobal() { var l = GlobalMessages(); return l.Count > 0 ? l[l.Count - 1] : null; }
    static SocialData.ChatMessage LastOfChannel(string channel) { SocialData.ChatMessage last = null; foreach (var m in SocialData.ChatMessages) if (m != null && m.Channel == channel) last = m; return last; }
    static SocialData.ChatMessage FindByPlayerId(string id) { foreach (var m in SocialData.ChatMessages) if (m != null && m.PlayerId == id) return m; return null; }

    static List<Transform> FriendRows(Transform content)
    {
        var l = new List<Transform>();
        if (content == null) return l;
        for (int i = 0; i < content.childCount; i++) { var c = content.GetChild(i); if (c != null && c.name == "Friend Info Item") l.Add(c); }
        return l;
    }

    static Transform FindFriendRow(Transform content, string name)
    {
        foreach (var row in FriendRows(content))
        {
            var n = row.Find("Friend name");
            var lb = n != null ? n.GetComponent<Label>() : null;
            if (lb != null && lb.Text == name) return row;
        }
        return null;
    }

    static bool StateOn(Transform row, string statusChild)
    {
        if (row == null) return false;
        var t = row.Find("Connection Status/" + statusChild);
        return t != null && t.gameObject.activeSelf;
    }

    static WindowButton ButtonInRow(Transform row, string buttonNode)
    {
        if (row == null) return null;
        var n = row.Find(buttonNode);
        var hit = n != null ? n.Find("Hit") : null;
        return hit != null ? hit.GetComponent<WindowButton>() : null;
    }

    static void ClickPopupButton(PopUpGameWindow pop, string nodeName)
    {
        if (pop == null) { Ok(false, "ClickPopupButton(" + nodeName + ")：弹窗是 null"); return; }
        var n = FindDeep(pop.transform, nodeName);
        var wb = n != null ? n.GetComponentInChildren<WindowButton>(true) : null;
        if (wb == null || wb.onClick == null) { Ok(false, "ClickPopupButton(" + nodeName + ")：找不到按钮或未接点击"); return; }
        wb.onClick();
    }

    static T FindExact<T>(Transform root, string childName) where T : Component
    {
        if (root == null) return null;
        var t = root.Find(childName);
        return t != null ? t.GetComponent<T>() : null;
    }

    static Transform FindDeep(Transform root, string path)
    {
        if (root == null) return null;
        // 先按相对路径直接找（支持 "A/B/C"）
        var direct = root.Find(path);
        if (direct != null) return direct;
        // 再按最终节点名递归找
        string name = path;
        int cut = path.LastIndexOf('/');
        if (cut >= 0) name = path.Substring(cut + 1);
        return FindDeepByName(root, name);
    }

    static Transform FindDeepByName(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeepByName(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); }
        else { Fail++; Debug.LogError(P + "FAIL " + msg); }
    }

    static void Cleanup()
    {
        try { ChallengeData.ClearPending(); } catch { }
        try { if (_wm != null) { _wm.HidePopUp(true); _wm.CloseAllWindows(); } } catch { }
        try { if (_menuRoot != null) UnityEngine.Object.DestroyImmediate(_menuRoot); } catch { }
        _menuRoot = null; _menu = null;
        if (_wmOwned)
        {
            try { if (_wm != null) UnityEngine.Object.DestroyImmediate(_wm.gameObject); } catch { }
            try { var anchors = GameObject.Find("Window Anchors"); if (anchors != null) UnityEngine.Object.DestroyImmediate(anchors); } catch { }
        }
        _wm = null;
        try
        {
            // 清盘（此时 OverrideRoot 仍指向本件临时目录）→ 清内存 → 还原全局
            SocialOfflineStore.ResetForTest();
            SocialData.ResetForTest();
            ChatCache.ResetForTest();
            SocialData.AllianceName = _prevAlliance;
            FeatureChecker.SetEnabledForTest(FeatureChecker.Alliances, _prevAlliancesFeature);
            SaveCenter.OverrideRoot = _savedRoot;
            SaveCenter.ResetForTest();
            if (!string.IsNullOrEmpty(_tempRoot) && Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, true);
        }
        catch (Exception e) { Debug.LogWarning(P + "清理临时存档时出声：" + e.Message); }
    }
}
