// SocialAlliance_Assert.cs — 会话446 · 社交域恢复：联盟（Alliances）全流程本地权威模拟断言
//
// 对应审计 `资料/完全复刻/取证/会话441/social/社交域原版对照静态审计_1226.md`：S0.3 已入盟视图可达 / S0.4 联盟徽章 /
// S0.5 联盟聊天预览 / S2 联盟全流程（邀请 · 公开加入 · 创建 · Edit · 成员升降踢退转 · 持久化 · 系统事件）/ S4.1 默认奖杯。
//
// 怎么用：
//   SocialAlliance_Assert.Run();                 // 自建一扇 SocialWindow + 临时 SaveCenter 根，跑完自拆自还原
//   pass += SocialAlliance_Assert.Pass; fail += SocialAlliance_Assert.Fail;
// 零前提：不依赖宿主窗口、不碰玩家真档（SaveCenter.OverrideRoot 指向系统临时目录并在 finally 还原）。
// 只用公开 API：按钮一律经 `WindowButton.Click()`（真点击回调），输入一律 `TextInputField` 的 BeginEdit/FeedText/Tick。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEngine;

public static class SocialAlliance_Assert
{
    static readonly CheckSink _sink = new CheckSink("[SocialAlliance] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }
    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }

    static int _allianceBadgeCount()
    {
        UiBadgeNotificationManager.Refresh(typeof(AlliancesNotificationBadge));
        List<BadgeNotification> list;
        if (!UiBadgeNotificationManager.Notifications.TryGetValue(typeof(AlliancesNotificationBadge), out list) || list == null) return 0;
        return list.Count;
    }

    // ------------------------------------------------------------ 小工具
    static Transform Child(Transform p, string name)
    {
        if (p == null) return null;
        for (int i = 0; i < p.childCount; i++) { var c = p.GetChild(i); if (c.name == name) return c; }
        return null;
    }
    static Transform Deep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++) { var r = Deep(root.GetChild(i), name); if (r != null) return r; }
        return null;
    }
    static string LabelText(Transform node)
    {
        if (node == null) return null;
        var lb = node.GetComponent<Label>();
        return lb != null ? lb.Text : null;
    }
    static WindowButton ButtonOf(Transform hitOrOwner)
    {
        if (hitOrOwner == null) return null;
        return hitOrOwner.GetComponent<WindowButton>() ?? hitOrOwner.GetComponentInChildren<WindowButton>(true);
    }
    static bool Click(Transform hitOrOwner)
    {
        var wb = ButtonOf(hitOrOwner);
        if (wb == null) return false;
        wb.Click();
        return true;
    }
    static bool TypeInto(TextInputField f, string s)
    {
        if (f == null) return false;
        f.EndEdit(false); f.BeginEdit(); f.FeedText(s); f.Tick();
        return f.Value == s;
    }
    static Transform FindRow(Transform root, string rowName, string titleChild, string title)
    {
        if (root == null) return null;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].name != rowName) continue;
            var t = Child(all[i], titleChild);
            if (t != null && LabelText(t) == title) return all[i];
        }
        return null;
    }
    static Transform FindMemberRow(Transform memberTabRoot, string memberName)
    {
        if (memberTabRoot == null) return null;
        var all = memberTabRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].name != "Alliance Member Entry") continue;
            var nm = Child(all[i], "member name");
            if (nm != null && LabelText(nm) == memberName) return all[i];
        }
        return null;
    }
    static PopUpGameWindow PopUp(WindowsManager wm) { return wm != null ? wm.popUpWindow as PopUpGameWindow : null; }
    static void ClickPopUpButton(PopUpGameWindow pop, string btnName)
    {
        if (pop == null) return;
        var node = Deep(pop.transform, btnName);
        var wb = node != null ? node.GetComponentInChildren<WindowButton>(true) : null;
        if (wb != null) wb.Click();
    }

    static SocialData.AllianceGroupDto MakeGroup(string id, string name, string desc, string region, int privacy, int rating, int draft, string badgeId, int badgeTier, long lastActivityMs)
    {
        return new SocialData.AllianceGroupDto
        {
            Id = id, Name = name, Desc = desc, Region = region, Privacy = privacy, Rating = rating, DraftRating = draft,
            BadgeId = badgeId, BadgeTier = badgeTier, MemberMax = 20, Season = 0, LastActivityMs = lastActivityMs,
            Members = new List<SocialData.AllianceMemberDto>(),
        };
    }
    static SocialData.AllianceMemberDto MakeMember(string id, string name, int roleId, int rating, int status, bool isPlayer)
    {
        return new SocialData.AllianceMemberDto
        {
            Id = id, Name = name, RoleId = roleId, Role = RoleNameOf(roleId), Online = status != 1, Status = status, IsPlayer = isPlayer,
            Rating = rating, Season = 0, DraftRating = rating > 0 ? (rating / 10).ToString() : "0", RankedRating = rating.ToString(),
        };
    }
    static string RoleNameOf(int r) { return r == 3 ? "Leader" : r == 2 ? "Admin" : r == 1 ? "Moderator" : "Member"; }
    static SocialData.AllianceGroupDto CloneGroup(SocialData.AllianceGroupDto g) { return JsonUtility.FromJson<SocialData.AllianceGroupDto>(JsonUtility.ToJson(g)); }

    // ============================================================ 入口
    public static void Run(SocialWindow sw = null)
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "SocialAlliance · 联盟全流程本地权威模拟（S0.3/S0.4/S0.5/S2/S4.1）");

        string prevRoot = SaveCenter.OverrideRoot;
        string tmpRoot = Path.Combine(Path.GetTempPath(), "wf_s446_alliance_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(tmpRoot);
        bool hadLoaded = SocialData.AllianceLoaded;
        string backupState = hadLoaded ? SocialData.AllianceExportStateForTest() : null;
        // 核心社交仓库（好友/聊天）在本测试里只会被「联盟系统事件经 TryPost 落盘」顺带 EnsureLoaded —— 记下它原本是否已载入，
        // 收尾时把内存聊天表恢复原状（不把本测试的聊天种子/系统事件留给宿主后面的断言）。
        bool hadCoreLoaded = SocialOfflineStore.Loaded;
        var priorChat = new List<SocialData.ChatMessage>(SocialData.ChatMessages);
        SocialWindow own = null;
        WindowsManager wm = null;
        try
        {
            wm = WindowsManager.Get();
            Tr(wm != null, "（前提）`WindowsManager.Get()` 拿得到（弹窗/聊天宿主）");
            SaveCenter.OverrideRoot = tmpRoot;
            SocialData.ReloadAllianceFromDiskForTest();

            // ======================================================== S0.2/S0.3 首次种子 + 未入盟态
            MenuCheck.Section(_sink, "A · 新档种子与未入盟态（S0.2/S0.3）");
            Tr(!SocialData.AllianceIsMember, "A1 新档（临时 SaveCenter 根为空）⇒ 未入盟");
            var seedInv = SocialData.AllianceSnapshotForTest().Invited;
            var seedCat = SocialData.AllianceSnapshotForTest().Catalog;
            C(seedInv != null ? seedInv.Count : -1, 1, "A2 🔶 首次种子：1 条本地邀请（Iron Tide）");
            C(seedCat != null ? seedCat.Count : -1, 3, "A2 🔶 首次种子：3 条本地目录（Open 未满 / Open 满员 / Private 只读）");
            Tr(SaveCenter.Exists(SocialData.AllianceStateKey), "A3 种子/状态已写入独立键 `AllianceState`（不碰好友/聊天键）");

            own = SocialWindow.Create(null);
            Tr(own != null, "A4 `SocialWindow.Create(null)` 建得出来");
            if (own == null) return;
            own.Open();
            var alloc = own.PageAlliances;
            Tr(alloc != null && alloc.Search != null && alloc.Member != null, "A5 `AlliancesTab` 两支都建出来了");
            if (alloc == null || alloc.Search == null || alloc.Member == null) return;
            var search = alloc.Search; var memberTab = alloc.Member;
            Tr(search.gameObject.activeSelf && !memberTab.gameObject.activeSelf, "A6 未入盟：Search active / Member inactive");
            A(seedInv, seedCat);
            int badgeN = _allianceBadgeCount();
            C(badgeN, 1, "A7 未入盟 ⇒ AlliancesNotificationBadge 计数 = 邀请数 1");
            var invList = Deep(search.transform, "Invitations");
            Tr(invList != null && invList.gameObject.activeSelf, "A8 邀请列表非空 ⇒ `Invitations` 整颗可见");
            var invRow = FindRow(search.transform, "Invitation List Entry", "Title", "Iron Tide");
            Tr(invRow != null, "A9 邀请行 `Iron Tide` 建出来了（真实读 `SocialData.Invitations` 投影）");
            Tr(FindRow(search.transform, "Entry", "Title", "Dawn Sentinels") != null, "A10 开放列表行 `Dawn Sentinels` 可点");
            var privRow = FindRow(search.transform, "Entry", "Title", "Silent Watchers");
            var privBtn = privRow != null ? Child(privRow, "Generic UI Button") : null;
            C(privBtn != null ? LabelText(Child(privBtn, "Button Text")) : null, Loc.T("SocialMenu/Alliances/Privacy/Private"),
              "A11 Private 行按钮文字 = 官方 `SocialMenu/Alliances/Privacy/Private`（只读不可加入）");
            // 四段排序：非满员在前（Dawn 7/20, Silent 4/20（Private 未满））→ 活跃日在后优先… 只断关键相对序：
            int dawnY = RowY(search.transform, "Entry", "Title", "Dawn Sentinels"), crimsonY = RowY(search.transform, "Entry", "Title", "Crimson Legion");
            Tr(dawnY >= 0 && crimsonY >= 0 && dawnY < crimsonY, "A12 排序：未满的 Open（Dawn）排在满员（Crimson）之前（原版 OrderBy(IsFull)）");

            // ======================================================== Dismiss（拒绝邀请）→ 只移出该邀请
            MenuCheck.Section(_sink, "B · Dismiss 邀请（只移出邀请、落盘、徽章）");
            {
                var st = SocialData.AllianceSnapshotForTest();
                var second = CloneGroup(st.Invited[0]); second.Id = "wf-test-second-wind"; second.Name = "Second Wind"; second.Rating = 410;
                second.Members = new List<SocialData.AllianceMemberDto> { MakeMember("sw-1", "Wind Leader", 3, 410, 3, false), MakeMember("sw-2", "Wind Scout", 0, 200, 3, false) };
                st.Invited.Add(second);
                SocialData.AllianceInstallStateForTest(st, persist: true);
                C(SocialData.Invitations.Count, 2, "B1 装一份 2 条邀请的状态后 `SocialData.Invitations.Count`=2");
                C(_allianceBadgeCount(), 2, "B2 徽章计数 = 2");
                var row2 = FindRow(search.transform, "Invitation List Entry", "Title", "Second Wind");
                Tr(row2 != null && Child(row2, "Reject") != null, "B3 `Second Wind` 邀请行与 Dismiss(`Reject`) 钮在");
                bool clicked = row2 != null && Click(Child(Child(row2, "Reject"), "Hit"));
                Tr(clicked, "B4 点 `Reject/Hit`（官方 Dismiss 钮）");
                C(SocialData.Invitations.Count, 1, "B5 Dismiss ⇒ 只移出 `Second Wind`，另一条 `Iron Tide` 保留");
                C(SocialData.AllianceSnapshotForTest().Invited[0].Name, "Iron Tide", "B5b 剩下的仍是 Iron Tide");
                Tr(!SocialData.AllianceIsMember, "B6 Dismiss 不会让人入盟");
                C(_allianceBadgeCount(), 1, "B7 徽章计数回到 1");
                SocialData.ReloadAllianceFromDiskForTest();
                C(SocialData.Invitations.Count, 1, "B8 重载（盘上）后仍只剩 1 条邀请（Dismiss 已落盘）");
                var row2b = FindRow(search.transform, "Invitation List Entry", "Title", "Second Wind");
                Tr(row2b == null, "B9 重载刷新后 `Second Wind` 行消失");
            }

            // ======================================================== 接受邀请 → Member 同窗切换
            MenuCheck.Section(_sink, "C · 接受邀请（UI Join）→ 同窗切已入盟 General / 预览 / 评分 / 落盘");
            string selfName = null;
            {
                _allianceBadgeCount();
                var invRow2 = FindRow(search.transform, "Invitation List Entry", "Title", "Iron Tide");
                Tr(invRow2 != null, "C0 邀请行 `Iron Tide` 仍在（Reload 刷新后）");
                bool ok = invRow2 != null && Click(Child(Child(invRow2, "Join"), "Hit"));
                Tr(ok, "C1 点邀请行 `Join/Hit`");
                Tr(SocialData.AllianceIsMember, "C2 接受邀请 ⇒ 已入盟（本地权威状态）");
                Tr(memberTab.gameObject.activeSelf && !search.gameObject.activeSelf, "C3 ★ 同一扇窗内 Search inactive / Member active（S0.3，无需重开）");
                Tr(memberTab.GeneralView != null && memberTab.GeneralView.activeSelf, "C4 Member 默认 General 可见");
                var cur = SocialData.AllianceSnapshotForTest().Current;
                Tr(cur != null && cur.Name == "Iron Tide", "C5 当前联盟 = Iron Tide");
                C(SocialData.AllianceName, "Iron Tide", "C6 `SocialData.AllianceName` 投影 = Iron Tide");
                C(SocialData.Invitations.Count, 0, "C7 接受后该邀请被移出 Invitations");
                C(_allianceBadgeCount(), 0, "C8 已入盟 ⇒ Alliances 徽章计数 0（原版 CheckNotification 不入盟才发）");
                if (cur != null)
                {
                    var self = cur.Members.Find(m => m.IsPlayer);
                    Tr(self != null, "C9 成员列表含自己（IsPlayer）");
                    if (self != null)
                    {
                        selfName = self.Name;
                        C(self.RoleId, 0, "C10 🔶 受邀加入者角色 = Member(0)（服务端不可知处自设计）");
                        C(self.Id, SocialData.AllianceSelfPlayerId, "C11 🔶 自己的本地稳定成员 id");
                    }
                    C(cur.Members.Count, 6, "C12 成员数 = 原 5 + 自己 = 6");
                    C(SocialData.Members.Count, 6, "C13 `SocialData.Members` 投影 6 行");
                    C(SocialData.MyRoleId, 0, "C14 `MyRoleId` 投影 = 0（Member）");
                }
                var gb = memberTab.GeneralBinding;
                Tr(gb != null && gb.Shown != null, "C15 Member `GeneralDetails` 已绑定 Group 快照");
                if (gb != null)
                {
                    C(gb.NameLabel != null ? gb.NameLabel.Text : null, "Iron Tide", "C16 General 盟名 = Iron Tide");
                    C(gb.AllianceRatingLabel != null ? gb.AllianceRatingLabel.Text : null, "820", "C17 Alliance Rating 显示真实 group.rating = 820（不再 -------）");
                    Tr(gb.AllianceRatingRow != null && gb.AllianceRatingRow.gameObject.activeSelf, "C17b Alliance Rating 行可见（disableIfZero=false）");
                    C(gb.DraftRatingLabel != null ? gb.DraftRatingLabel.Text : null, "45", "C18 Draft Rating 显示 group.draftRating = 45");
                    Tr(gb.DraftRatingRow != null && gb.DraftRatingRow.gameObject.activeSelf, "C18b Draft=45 ≠ 0 ⇒ 行可见");
                    C(gb.RegionLabel != null ? gb.RegionLabel.Text : null, Loc.T("SocialMenu/Alliances/Language/English") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Private"),
                      "C19 摘要 = 官方 Language/English + \"/\" + Privacy/Private（原版拼接无空格）");
                    C(gb.DescLabel != null ? gb.DescLabel.Text : null, "A steadfast company that answers every call to war. Offline sample alliance.", "C20 描述 = group.description.Trim()");
                    C(gb.MembersLabel != null ? gb.MembersLabel.Text : null, Loc.T("SocialMenu/Alliances/Members") + " 6/20", "C21 成员计数 = 官方 Members: 6/20");
                    Tr(gb.BadgeDrawer != null && gb.BadgeDrawer.childCount == 2 && Child(gb.BadgeDrawer, "Frame") != null && Child(gb.BadgeDrawer, "Badge") != null,
                       "C22 BadgeDrawer 重画出 Frame + Badge 两层（SOR_Forge_Badge · TIER2）");
                    Tr(gb.Chrome != null && gb.Chrome.Edit != null && !gb.Chrome.Edit.gameObject.activeSelf, "C23 ★ Member(0) 不显示 Edit（原版 role>=Admin 才显；审计 A14）");
                }
                // 成员行按 Rating 降序（原版 AllianceMemberList）
                var sorted = AllianceMemberRow.SortedMembers();
                bool desc = sorted.Count == 6;
                for (int i = 1; i < sorted.Count && desc; i++) if (sorted[i - 1].Rating < sorted[i].Rating) desc = false;
                Tr(desc, "C24 ★ Member General 成员列表按 Rating 降序（投影 Rating 来自 Group.Members）");
                Tr(FindRow(memberTab.transform, "Alliance Member Entry", "member name", selfName) != null, "C25 成员列真的画出了自己的行（高亮 IsPlayer）");
                // 系统事件 + 聊天预览
                var chat = SocialData.ChatMessages;
                SocialData.ChatMessage last = null; for (int i = chat.Count - 1; i >= 0; i--) if (chat[i] != null && chat[i].Channel == SocialData.AllianceChatChannel) { last = chat[i]; break; }
                Tr(last != null && last.Type == SocialData.ChatMessage.TypeJoin && last.Sender == selfName, "C26 ★ 入盟成功 ⇒ 联盟频道追加 Join 系统事件（sender = 自己）");
                Tr(last != null && SocialData.Text(last) == string.Format(Loc.T("SocialMenu/Alliances/Messages/Join"), selfName), "C27 事件按官方模板渲染：「{playerName} joined the Alliance」");
                Tr(memberTab.ChatPreviewVisible, "C28 ★ 联盟频道有消息 ⇒ ChatPreview 可见（S0.5）");
                C(memberTab.AllianceChannelPreviewCount, 1, "C29 预览实际填入 1 行（仅 1 条消息）");
                string row0 = memberTab.AlliancePreviewRowText(0) ?? "";
                Tr(row0.Contains(selfName) && row0.Contains(string.Format(Loc.T("SocialMenu/Alliances/Messages/Join"), selfName)),
                   "C30 预览第 1 行 = 绿色名字 + `SocialData.Text(Join)` 摘要（实得：" + row0 + "）");
                var cp = Deep(memberTab.transform, "ChatPreview");
                var cpHit = cp != null ? Deep(Child(cp, "Button"), "Hit") : null;
                bool clickedChat = cp != null && Click(cpHit);
                Tr(clickedChat, "C31 点 ChatPreview 图标命中区");
                var chatWin = ChatPanel.LastOpened;
                Tr(chatWin != null, "C32 点击后真的打开了 `ChatPanel`（Walking Skeleton 到聊天窗）");
                if (chatWin != null)
                {
                    bool hasAlliance = false;
                    if (chatWin.ActiveChannels != null) for (int i = 0; i < chatWin.ActiveChannels.Count; i++) if (chatWin.ActiveChannels[i] == ChatPanel.Channels[1]) hasAlliance = true;
                    Tr(hasAlliance, "C33 已入盟 ⇒ 聊天窗 ActiveChannels 含联盟频道（Pill/Core 聊天域接线后生效）");
                    try { chatWin.Close(); } catch (Exception) { }
                }
                // 落盘 → 重载
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(SocialData.AllianceIsMember && SocialData.AllianceName == "Iron Tide", "C34 重载（重新读盘）后仍在 Iron Tide");
                Tr(memberTab.gameObject.activeSelf && !search.gameObject.activeSelf, "C35 重载后 UI 仍停 Member（AllianceChanged → Refresh）");
                C(SocialData.Members.Count, 6, "C36 重载后成员表 6 行（角色/评分一并从盘恢复）");
            }

            // ======================================================== Quit（自己退盟，经成员菜单真点击）
            MenuCheck.Section(_sink, "D · Quit：点自己那行 → 选项菜单（仅 Quit）→ 真退出 → 回未入盟");
            {
                var selfRow = FindMemberRow(memberTab.transform, selfName);
                Tr(selfRow != null, "D0 找到自己的成员行");
                bool opened = selfRow != null && Click(Child(selfRow, "Hit"));
                Tr(opened, "D1 点成员行 `Hit` 开 `AllianceMemberOptionsPopup`");
                var pop = AllianceMemberOptionsPopup.LastOpened;
                Tr(pop != null && pop.HasData, "D2 选项面板在、且带数据（HasData）");
                if (pop != null)
                {
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IChallenge).gameObject.activeSelf, "D3 自己那行：Challenge 隐藏（!isSelf）");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IAddFriend).gameObject.activeSelf, "D4 自己那行：Add as a friend 隐藏");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IProfile).gameObject.activeSelf, "D5 自己那行：Profile 隐藏");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf && !pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf && !pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf,
                       "D6 自己那行：Promote / Demote / Kick 隐藏（outrank = Role<MyRole 不成立）");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IQuit).gameObject.activeSelf, "D7 自己那行：Quit 可见");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IDebug).gameObject.activeSelf, "D8 DEBUG_ADDSKULLS 恒隐藏");
                    C(pop.BtnText(AllianceMemberOptionsPopup.IQuit) != null ? pop.BtnText(AllianceMemberOptionsPopup.IQuit).Text : null, Loc.T("SocialMenu/Alliances/Quit"), "D9 Quit 文案 = 官方词条");
                    // Quit 原版不弹确认：点一下应直接退盟
                    Tr(Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IQuit), "Hit")), "D10 点 Quit 命中区");
                    Tr(PopUp(wm) == null, "D11 ★ Quit 不弹确认框（旧的自造英文确认已删；原版只有转交才确认）");
                }
                Tr(!SocialData.AllianceIsMember, "D12 Quit ⇒ 不再是任何联盟成员");
                Tr(SocialData.AllianceName == null && SocialData.Members.Count == 0, "D13 当前联盟缓存 / 成员表清空");
                Tr(search.gameObject.activeSelf && !memberTab.gameObject.activeSelf, "D14 ★ UI 切回未入盟 Search（Member inactive）");
                Tr(!memberTab.ChatPreviewVisible, "D15 退盟后联盟聊天预览不可见");
                var chatD = SocialData.ChatMessages;
                SocialData.ChatMessage lastD = null; for (int i = chatD.Count - 1; i >= 0; i--) if (chatD[i] != null && chatD[i].Channel == SocialData.AllianceChatChannel) { lastD = chatD[i]; break; }
                Tr(lastD != null && lastD.Type == SocialData.ChatMessage.TypeLeave && lastD.Sender == selfName, "D16 退盟 ⇒ 联盟频道追加 Leave 系统事件（sender = 自己）");
                C(lastD != null ? SocialData.Text(lastD) : null, string.Format(Loc.T("SocialMenu/Alliances/Messages/Leave"), selfName), "D17 Leave 事件走官方模板 {playerName} left the Alliance");
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(!SocialData.AllianceIsMember, "D18 重载后仍是未入盟（Quit 已落盘）");
                Tr(search.gameObject.activeSelf && !memberTab.gameObject.activeSelf, "D19 重载刷新后 UI 仍是 Search");
            }

            // ======================================================== 公开加入的权限/状态闸 + 真加入
            MenuCheck.Section(_sink, "E · 公开加入（Open 未满才可）→ 成员 General/评分/徽章/落盘");
            {
                C(SocialData.OpenAlliances.Count, 3, "E0 Quit 后目录仍 3 条（Iron Tide 是 Private 不回到公开列表）");
                var rFull = SocialData.AllianceJoinOpen("Crimson Legion");
                Tr(!rFull.Ok, "E1 满员 Open（20/20）⇒ 本地权威拒绝加入");
                var rPriv = SocialData.AllianceJoinOpen("Silent Watchers");
                Tr(!rPriv.Ok, "E2 Private ⇒ 拒绝加入（控制器再验 privacy == Open）");
                Tr(!SocialData.AllianceIsMember && SocialData.OpenAlliances.Count == 3, "E3 失败不做任何部分修改（仍未入盟、目录 3 条）");
                var dawnRow = FindRow(search.transform, "Entry", "Title", "Dawn Sentinels");
                var dawnBtn = dawnRow != null ? Child(Child(dawnRow, "Generic UI Button"), "Hit") : null;
                bool clicked = Click(dawnBtn);
                Tr(clicked, "E4 点 `Dawn Sentinels` 行尾 Join 钮");
                Tr(SocialData.AllianceIsMember && SocialData.AllianceName == "Dawn Sentinels", "E5 Join 公开联盟成功 → 当前联盟 = Dawn Sentinels");
                var cur = SocialData.AllianceSnapshotForTest().Current;
                var self = cur != null ? cur.Members.Find(m => m.IsPlayer) : null;
                Tr(self != null && self.RoleId == 0, "E6 🔶 公开加入者角色 = Member(0)");
                C(cur != null ? cur.Members.Count : -1, 8, "E7 成员数 7 + 自己 = 8");
                var gb = memberTab.GeneralBinding;
                Tr(gb != null && gb.Shown != null && gb.Shown.Name == "Dawn Sentinels", "E8 General 绑定刷新为 Dawn Sentinels");
                if (gb != null)
                {
                    C(gb.AllianceRatingLabel != null ? gb.AllianceRatingLabel.Text : null, "1040", "E9 评分来自新组 = 1040");
                    C(gb.DraftRatingLabel != null ? gb.DraftRatingLabel.Text : null, "120", "E10 Draft 评分 = 120（≠0 ⇒ 行可见）");
                    C(gb.RegionLabel != null ? gb.RegionLabel.Text : null, Loc.T("SocialMenu/Alliances/Language/English") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Open"), "E11 摘要 = English/Open");
                    Tr(gb.DescLabel != null && gb.DescLabel.Text.StartsWith("First light, first line."), "E12 描述来自该组");
                    C(gb.MembersLabel != null ? gb.MembersLabel.Text : null, Loc.T("SocialMenu/Alliances/Members") + " 8/20", "E13 Members: 8/20");
                    Tr(gb.Chrome != null && !gb.Chrome.Edit.gameObject.activeSelf, "E14 角色 Member(0) ⇒ Edit 仍隐藏");
                    Tr(gb.BadgeDrawer != null && gb.BadgeDrawer.childCount == 2, "E15 徽章重画（UM_Forge_Badge · TIER2）");
                }
                C(SocialData.OpenAlliances.Count, 2, "E16 加入后目录里不再列出 Dawn Sentinels（2 条）");
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(SocialData.AllianceIsMember && SocialData.AllianceName == "Dawn Sentinels", "E17 重载后仍是 Dawn Sentinels");
                C(SocialData.Members.Count, 8, "E18 重载后成员 8");
                // 经 API 退盟（已在 D 验过 UI 路径）
                var lv = SocialData.AllianceLeave();
                Tr(lv.Ok && !SocialData.AllianceIsMember, "E19 API 退盟成功，回未入盟");
            }

            // ======================================================== 创建联盟
            MenuCheck.Section(_sink, "F · 创建联盟（Create 真读四格 → Leader → 落盘 → 同窗 Member）");
            {
                var createHit = Deep(search.transform, "CreateHit");
                bool openedCreate = Click(createHit);
                Tr(openedCreate, "F0 点联盟页 `Create` 页签");
                var cv = search.CreateAllianceView;
                Tr(cv != null && cv.activeSelf, "F1 `Create Alliance View` 激活");
                Tr(search.LanguageBoxForTest != null && search.PrivacyBoxForTest != null, "F2 两个真下拉句柄在");
                C(search.LanguageBoxForTest != null ? search.LanguageBoxForTest.Value : -99, 0, "F3 语言下拉缺省 value=0（Global，原版 TMP_Dropdown 缺省）");
                C(search.PrivacyBoxForTest != null ? search.PrivacyBoxForTest.Value : -99, 0, "F4 隐私下拉缺省 value=0（Open）");
                var continueHit = cv != null ? Deep(cv.transform, "Price Display Button") : null;
                continueHit = continueHit != null ? Child(continueHit, "Hit") : null;
                Tr(continueHit != null, "F5 `Continue`（Price Display Button/Hit）在");
                // 负例：空名
                TypeInto(search.NameInput, ""); TypeInto(search.DescInput, "");
                search.ResetLastCreateForTest();
                Click(continueHit);
                Tr(!SocialData.AllianceIsMember, "F6 空名称 ⇒ 校验拒绝、未创建（仍未入盟）");
                C(search.LastCreateName ?? "", "", "F7 `Continue` 仍如实收下参数（LastCreateName = 空串）");
                // 正例
                Tr(TypeInto(search.NameInput, "My Test Guild"), "F8 往 Name Input 真输入 `My Test Guild`");
                Tr(TypeInto(search.DescInput, "  we fight at dawn  "), "F9 往 Desc Input 真输入（带首尾空格，保存时应 Trim）");
                search.LanguageBoxForTest.Pick(2);   // GroupLanguages[2] = "Chinese"
                search.PrivacyBoxForTest.Pick(1);    // Private
                C(search.LanguageBoxForTest.Value, 2, "F10 语言下拉选中下标 2");
                C(search.PrivacyBoxForTest.Value, 1, "F11 隐私下拉选中下标 1（Private）");
                search.ResetLastCreateForTest();
                Click(continueHit);
                C(search.LastCreateName, "My Test Guild", "F12 `Continue` 收到 Name");
                C(search.LastCreateDesc, "  we fight at dawn  ", "F13 `Continue` 收到 Desc（原始输入）");
                C(search.LastCreateLanguage, "Chinese", "F14 `Continue` 真读语言下拉 → GroupLanguages[2] = Chinese");
                C(search.LastCreatePrivacy, 1, "F15 `Continue` 真读隐私下拉 = 1");
                Tr(SocialData.AllianceIsMember, "F16 ★ 创建成功 ⇒ 已入盟");
                var cur = SocialData.AllianceSnapshotForTest().Current;
                Tr(cur != null && cur.Name == "My Test Guild", "F17 当前联盟 = My Test Guild");
                if (cur != null)
                {
                    C(cur.Desc, "we fight at dawn", "F18 描述 = Trim 后的输入");
                    C(cur.Region, "Chinese", "F19 语言 = 下拉选中值 Chinese");
                    C(cur.Privacy, 1, "F20 隐私 = 下拉选中值 1（Private）");
                    C(cur.Rating, 0, "F21 新盟 Rating = 0");
                    C(cur.DraftRating, 0, "F22 新盟 DraftRating = 0");
                    C(cur.BadgeId, AllianceBadgeArt.DefaultBadgeId, "F23 默认徽章 = Default_Badge（原版 DefaultTrophy 回落）");
                    C(cur.BadgeTier, 1, "F24 默认徽章档 = TIER1");
                    C(cur.MemberMax, 20, "F25 成员上限 = 20（AlliancesConfig.maxMemberCount 默认值）");
                    C(cur.Members.Count, 1, "F26 成员只有自己");
                    var self = cur.Members[0];
                    C(self.RoleId, 3, "F27 ★ 创建者为 Leader(3)");
                    C(self.Role, "Leader", "F28 角色显示 = Leader");
                    Tr(self.IsPlayer && self.Id == SocialData.AllianceSelfPlayerId, "F29 自己 IsPlayer + 稳定 Id");
                    Tr(!string.IsNullOrEmpty(cur.Id), "F30 生成了稳定的本地 Group Id");
                }
                C(SocialData.AllianceName, "My Test Guild", "F31 `AllianceName` = My Test Guild");
                C(SocialData.MyRoleId, 3, "F32 `MyRoleId` = 3（Leader）");
                Tr(memberTab.gameObject.activeSelf && !search.gameObject.activeSelf, "F33 ★ UI 同窗切到 Member（Search inactive）");
                Tr(memberTab.GeneralView.activeSelf, "F34 General 可见");
                var gb = memberTab.GeneralBinding;
                if (gb != null)
                {
                    C(gb.NameLabel != null ? gb.NameLabel.Text : null, "My Test Guild", "F35 General 盟名 = My Test Guild");
                    C(gb.DescLabel != null ? gb.DescLabel.Text : null, "we fight at dawn", "F36 General 描述 = we fight at dawn");
                    C(gb.RegionLabel != null ? gb.RegionLabel.Text : null, Loc.T("SocialMenu/Alliances/Language/Chinese") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Private"), "F37 摘要 = 官方 中文/私人");
                    C(gb.MembersLabel != null ? gb.MembersLabel.Text : null, Loc.T("SocialMenu/Alliances/Members") + " 1/20", "F38 Members: 1/20");
                    C(gb.AllianceRatingLabel != null ? gb.AllianceRatingLabel.Text : null, "0", "F39 Alliance Rating=0 仍显示 `0`（disableIfZero=false）");
                    Tr(gb.AllianceRatingRow != null && gb.AllianceRatingRow.gameObject.activeSelf, "F40 Alliance Rating 行（0 值）仍可见");
                    Tr(gb.DraftRatingRow != null && !gb.DraftRatingRow.gameObject.activeSelf, "F41 ★ Draft Rating=0 ⇒ 整行隐藏（disableIfZero=true，原版 AllianceView.cs:401）");
                    Tr(gb.Chrome != null && gb.Chrome.Edit.gameObject.activeSelf, "F42 ★ Leader(3) ⇒ Edit 可见（role>=Admin）");
                    Tr(gb.Chrome != null && !gb.Chrome.Confirm.gameObject.activeSelf && !gb.Chrome.Cancel.gameObject.activeSelf && !gb.Chrome.Languages.gameObject.activeSelf && !gb.Chrome.Privacy.gameObject.activeSelf,
                       "F43 非编辑态：Confirm/Cancel/两个下拉隐藏，摘要可见");
                }
                Tr(SaveCenter.Exists(SocialData.AllianceStateKey), "F44 `AllianceState.json` 在盘上");
                // 落盘 → 重载
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(SocialData.AllianceIsMember && SocialData.AllianceName == "My Test Guild", "F45 重载后仍在 My Test Guild");
                var rcur = SocialData.AllianceSnapshotForTest().Current;
                Tr(rcur != null && rcur.Desc == "we fight at dawn" && rcur.Region == "Chinese" && rcur.Privacy == 1 && rcur.Members.Count == 1 && rcur.Members[0].RoleId == 3,
                   "F46 重载后 Desc/Region/Privacy/Leader 全部保留");
                Tr(memberTab.gameObject.activeSelf && !search.gameObject.activeSelf, "F47 重载刷新后 UI 仍是 Member");
                C(SocialData.Invitations.Count, 0, "F48 建盟不会凭空发邀请；仍为空");
                // 同名拒绝
                var rDup = SocialData.AllianceCreateGroup("my test guild", "dup", "Global", 0);
                Tr(!rDup.Ok, "F49 同名（忽略大小写）建盟被本地权威拒绝（当前已在盟也会被拒）");
            }
            string createdId = SocialData.AllianceSnapshotForTest().Current.Id;

            // ======================================================== Edit：回填 / Cancel 还原 / Confirm 保存 / 落盘
            MenuCheck.Section(_sink, "G · Edit 改盟设置（回填 · Cancel 不改 · Confirm 保存落盘 · 权限）");
            {
                var gb = memberTab.GeneralBinding;
                Tr(gb != null && gb.Chrome != null, "G0 绑定与 EditChrome 在");
                if (gb != null && gb.Chrome != null)
                {
                    var chrome = gb.Chrome;
                    bool clicked = Click(Child(chrome.Edit, "Hit"));
                    Tr(clicked, "G1 点 Edit 钮");
                    Tr(gb.Editing, "G2 进入编辑态");
                    Tr(chrome.Confirm.gameObject.activeSelf && chrome.Cancel.gameObject.activeSelf && chrome.Languages.gameObject.activeSelf && chrome.Privacy.gameObject.activeSelf,
                       "G3 编辑态：Confirm / Cancel / LanguagesDropdown / Privacy Dropdown 都显示");
                    Tr(!chrome.Edit.gameObject.activeSelf, "G4 编辑态：Edit 钮隐藏");
                    Tr(chrome.Region != null && !chrome.Region.gameObject.activeSelf, "G5 编辑态：摘要 extra_info 隐藏（原版 section 518）");
                    Tr(chrome.DescInput != null && chrome.DescInput.gameObject.activeSelf, "G6 描述输入框显示、可输入");
                    C(chrome.LangBox.Value, 2, "G7 ★ 语言下拉回填当前 group.region 的下标（Chinese → 2）");
                    C(chrome.PrivBox.Value, 1, "G8 ★ 隐私下拉回填当前 group.privacy（Private → 1）");
                    C(chrome.DescInput.Value, "we fight at dawn", "G9 描述框回填当前 group.desc");
                    // ---- Cancel：改一半 → 取消 → 什么都不变
                    chrome.PrivBox.Pick(0);
                    chrome.LangBox.Pick(5);   // German
                    chrome.DescInput.SetValue("  should not be saved  ");
                    Click(Child(chrome.Cancel, "Hit"));
                    Tr(!gb.Editing, "G10 Cancel ⇒ 退出编辑态");
                    Tr(!chrome.Confirm.gameObject.activeSelf && chrome.Edit.gameObject.activeSelf && chrome.Region.gameObject.activeSelf, "G11 Cancel ⇒ 还原显隐（Edit/摘要回来、Confirm/Cancel/下拉收起）");
                    var afterCancel = SocialData.AllianceSnapshotForTest().Current;
                    Tr(afterCancel.Desc == "we fight at dawn" && afterCancel.Region == "Chinese" && afterCancel.Privacy == 1, "G12 ★ Cancel 不改仓库状态（Desc/Region/Privacy 原样）");
                    var afterCancelReload = ReloadAndGetCurrent();
                    Tr(afterCancelReload.Desc == "we fight at dawn" && afterCancelReload.Region == "Chinese" && afterCancelReload.Privacy == 1, "G13 ★ Cancel 不落盘（重载后仍原样）");
                    Tr(gb.DescLabel.Text == "we fight at dawn", "G14 Cancel 后 General 描述文字仍是旧值");
                    C(gb.RegionLabel.Text, Loc.T("SocialMenu/Alliances/Language/Chinese") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Private"), "G15 Cancel 后摘要仍是旧值");
                    // ---- 再次进入：回填必须是仓库真值（不是上次编辑残留）
                    Click(Child(chrome.Edit, "Hit"));
                    Tr(gb.Editing, "G16 再次进入编辑态");
                    C(chrome.LangBox.Value, 2, "G17 再次进入：语言下拉重新回填 2（不是上次选的 5）");
                    C(chrome.PrivBox.Value, 1, "G18 再次进入：隐私下拉重新回填 1");
                    C(chrome.DescInput.Value, "we fight at dawn", "G19 再次进入：描述框重新回填仓库值（不是上次未提交的 should not be saved）");
                    // ---- Confirm：真保存
                    chrome.DescInput.SetValue("  Updated description  ");
                    chrome.PrivBox.Pick(0);   // Open
                    chrome.LangBox.Pick(5);   // German
                    Click(Child(chrome.Confirm, "Hit"));
                    Tr(!gb.Editing, "G20 Confirm ⇒ 退出编辑态");
                    Tr(SocialData.AllianceLastPersistOk, "G21 Confirm ⇒ `SaveCenter.Set(AllianceState)` 成功");
                    var afterSave = SocialData.AllianceSnapshotForTest().Current;
                    C(afterSave.Desc, "Updated description", "G22 ★ Desc = m_Text.Trim() 后保存（首尾空格已去）");
                    C(afterSave.Privacy, 0, "G23 ★ Privacy 保存为下拉选中的 Open(0)");
                    C(afterSave.Region, "German", "G24 ★ Region 保存为 GroupLanguages[5] = German");
                    C(gb.DescLabel != null ? gb.DescLabel.Text : null, "Updated description", "G25 ★ UI 描述摘要立刻刷新（同窗）");
                    C(gb.RegionLabel != null ? gb.RegionLabel.Text : null, Loc.T("SocialMenu/Alliances/Language/German") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Open"), "G26 ★ UI 语言/隐私摘要立刻刷新 = 德语/开放");
                    Tr(chrome.Edit.gameObject.activeSelf && !chrome.Confirm.gameObject.activeSelf && chrome.Region.gameObject.activeSelf, "G27 保存后仍为 Leader ⇒ Edit/摘要可见、编辑控件收起");
                    var afterSaveReload = ReloadAndGetCurrent();
                    C(afterSaveReload.Desc, "Updated description", "G28 ★ 重载（盘上）Desc 仍是 Updated description");
                    C(afterSaveReload.Region, "German", "G29 重载后 Region=German");
                    C(afterSaveReload.Privacy, 0, "G30 重载后 Privacy=Open");
                    C(afterSaveReload.Id, createdId, "G31 编辑不改 Group Id");
                    // ---- 直接 API 权限：Member/Moderator 不可改
                    var stNow = SocialData.AllianceSnapshotForTest();
                    stNow.Current.Members[0].RoleId = 1; stNow.Current.Members[0].Role = "Moderator";
                    SocialData.AllianceInstallStateForTest(stNow, persist: true);
                    var rMod = SocialData.AllianceUpdateCurrentGroup("hack", 1, "Global");
                    Tr(!rMod.Ok && SocialData.AllianceSnapshotForTest().Current.Desc == "Updated description", "G32 Moderator(1) 调 UpdateCurrentGroup 被拒、状态不变");
                    Tr(!memberTab.GeneralBinding.Chrome.Edit.gameObject.activeSelf, "G33 Moderator(1) ⇒ Edit 不可见");
                    stNow.Current.Members[0].RoleId = 2; stNow.Current.Members[0].Role = "Admin";
                    SocialData.AllianceInstallStateForTest(stNow, persist: true);
                    Tr(memberTab.GeneralBinding.Chrome.Edit.gameObject.activeSelf, "G34 Admin(2) ⇒ Edit 可见");
                    var rAdm = SocialData.AllianceUpdateCurrentGroup("Admin edit", 1, "Global");
                    C(rAdm.Ok, true, "G35 Admin(2) 可保存改盟设置");
                    C(SocialData.AllianceSnapshotForTest().Current.Desc, "Admin edit", "G36 Admin 的修改生效");
                    stNow.Current.Members[0].RoleId = 0; stNow.Current.Members[0].Role = "Member";
                    SocialData.AllianceInstallStateForTest(stNow, persist: true);
                    Tr(!memberTab.GeneralBinding.Chrome.Edit.gameObject.activeSelf, "G37 Member(0) ⇒ Edit 不可见（审计 A14 修正）");
                    var rMem = SocialData.AllianceUpdateCurrentGroup("hack2", 0, "Global");
                    Tr(!rMem.Ok && SocialData.AllianceSnapshotForTest().Current.Desc == "Admin edit", "G38 Member(0) 调 UpdateCurrentGroup 被拒、状态不变");
                }
            }

            // ======================================================== 构造一个五人联盟（Leader + Admin + Moderator + 2 Member）测成员操作 / 评分 / 零值 / 奖杯
            string selfId = SocialData.AllianceSelfPlayerId;
            SocialData.AllianceStateDto crafted = null;
            {
                crafted = new SocialData.AllianceStateDto();
                var g = MakeGroup("wf-test-company", "Test Company", "  Crafted for member-op tests  ", "English", 0, 1234, 56, "UM_Forge_Badge", 2, 1766000000000L);
                g.Members.Add(MakeMember(selfId, selfName, 3, 100, 3, true));
                g.Members.Add(MakeMember("m-bob", "Bob", 2, 900, 3, false));
                g.Members.Add(MakeMember("m-cara", "Cara", 1, 500, 2, false));
                g.Members.Add(MakeMember("m-dan", "Dan", 0, 700, 1, false));
                g.Members.Add(MakeMember("m-eve", "Eve", 0, 300, 3, false));
                // MakeMember 的 DraftRating = rating/10；为了让断言确定，直接改 Dan 的显示串与状态表：
                g.Members[0].DraftRating = "11"; g.Members[1].DraftRating = "90"; g.Members[2].DraftRating = "50"; g.Members[3].DraftRating = "70"; g.Members[4].DraftRating = "30";
                crafted.Current = g;
                SocialData.AllianceInstallStateForTest(crafted, persist: true);
            }

            MenuCheck.Section(_sink, "H · General 真实组数据（评分/零值规则/徽章/成员排序/描述 Trim）+ Trophies 默认奖杯");
            {
                var gb = memberTab.GeneralBinding;
                Tr(gb != null && gb.Shown != null && gb.Shown.Name == "Test Company", "H0 General 显示 Test Company");
                if (gb != null)
                {
                    C(gb.NameLabel.Text, "Test Company", "H1 盟名 = Test Company");
                    C(gb.AllianceRatingLabel.Text, "1234", "H2 Alliance Rating = 1234");
                    C(gb.DraftRatingLabel.Text, "56", "H3 Draft Rating = 56");
                    Tr(gb.DraftRatingRow.gameObject.activeSelf && gb.AllianceRatingRow.gameObject.activeSelf, "H4 两个评分行都可见（非零）");
                    C(gb.DescLabel.Text, "Crafted for member-op tests", "H5 描述 = group.description.Trim()（去首尾空格）");
                    C(gb.RegionLabel.Text, Loc.T("SocialMenu/Alliances/Language/English") + "/" + Loc.T("SocialMenu/Alliances/Privacy/Open"), "H6 摘要 English/Open");
                    C(gb.MembersLabel.Text, Loc.T("SocialMenu/Alliances/Members") + " 5/20", "H7 Members: 5/20");
                    C(gb.BadgeDrawer.childCount, 2, "H8 徽章两层（UM_Forge_Badge · TIER2）");
                    Tr(gb.Chrome.Edit.gameObject.activeSelf, "H9 自己是 Leader ⇒ Edit 可见");
                }
                var sorted = AllianceMemberRow.SortedMembers();
                string order = ""; for (int i = 0; i < sorted.Count; i++) order += (i > 0 ? "," : "") + sorted[i].Name;
                C(order, "Bob,Dan,Cara,Eve," + selfName, "H10 ★ 成员按 Rating 降序（900/700/500/300/100），同分稳定原序");
                C(SocialData.Members.Count, 5, "H11 `SocialData.Members` 5 行");
                C(SocialData.MyRoleId, 3, "H12 `MyRoleId` = 3");
                var rowSelf = FindMemberRow(memberTab.transform, selfName);
                var rowBob = FindMemberRow(memberTab.transform, "Bob");
                Tr(rowSelf != null && rowBob != null, "H13 成员行节点按投影重建（自己 / Bob）");
                Tr(rowSelf != null && LabelText(Child(rowSelf, "member index")) == "5", "H14 自己的行号 = 排序后序号 5（Rating 100 最低）");
                Tr(rowBob != null && LabelText(Child(rowBob, "member index")) == "1", "H15 Bob 行号 = 1");
                C(rowBob != null ? LabelText(Child(rowBob, "member role")) : null, Loc.T("SocialMenu/Alliances/Role/Admin"), "H16 Bob 角色显示 = 官方 Role/Admin（管理员）");
                Tr(rowSelf != null && LabelText(Child(rowSelf, "member name")) == selfName, "H17 自己行名字正确");
                // 零值规则（另一份状态）
                var zeroState = SocialData.AllianceSnapshotForTest();
                zeroState.Current.Rating = 0; zeroState.Current.DraftRating = 0;
                SocialData.AllianceInstallStateForTest(zeroState, persist: false);
                var gbZ = memberTab.GeneralBinding;
                C(gbZ.AllianceRatingLabel.Text, "0", "H18 Alliance Rating=0 ⇒ 文字 `0`");
                Tr(gbZ.AllianceRatingRow.gameObject.activeSelf, "H19 Alliance Rating=0 ⇒ 行**仍可见**（disableIfZero:false）");
                Tr(!gbZ.DraftRatingRow.gameObject.activeSelf, "H20 Draft Rating=0 ⇒ 行**隐藏**（disableIfZero:true）");
                // 装回 crafted（持久化，后面重载也能看到）
                SocialData.AllianceInstallStateForTest(crafted, persist: true);
                Tr(memberTab.GeneralBinding.DraftRatingRow.gameObject.activeSelf, "H21 装回非零状态后 Draft 行重新可见");
            }
            {
                // ---- S4.1 Trophies：点 Trophies 页签
                var troHit = Deep(memberTab.transform, "TrophiesHit");
                Tr(Click(troHit), "H22 点 Trophies 页签");
                Tr(memberTab.OnTrophyTab && memberTab.TrophiesView.activeSelf && !memberTab.GeneralView.activeSelf, "H23 切到 TrophiesWindow");
                var defs = AllianceTrophyModel.Defs;
                Tr(AllianceTrophyModel.HasDefs && defs.Length == 1 && defs[0].Id == "Default_Trophy", "H24 ★ 默认奖杯定义已从原版 `Default_Trophy.asset` 装上（1 条）");
                if (defs.Length >= 1)
                {
                    var d = defs[0];
                    C(d.TitleTerm, "SocialMenu/Alliances/Trophy/Default_Trophy", "H25 标题词条 = SocialMenu/Alliances/Trophy/Default_Trophy");
                    C(d.DescTerm, "SocialMenu/Alliances/Trophies/Default_Trophy/Description", "H26 描述词条 = …/Trophies/Default_Trophy/Description");
                    C(d.RewardBadgeId, "Default_Badge", "H27 奖励徽章 = Default_Badge");
                    Tr(d.MilestoneTargets != null && d.MilestoneTargets.Length == 1 && d.MilestoneTargets[0] == 0, "H28 里程碑 = ConstantChallenge targetValue 0（asset 实读）");
                    Tr(d.IsFeatured && !d.HideIfNotAchieved && !d.DontShowProgress, "H29 IsFeatured / hideIfNotAchieved=0 / dontShowProgress=0");
                }
                string wantName = string.Format(Loc.T("SocialMenu/Alliances/Trophies/CurrentFeatured"), Loc.T("SocialMenu/Alliances/Trophy/Default_Trophy"));
                var nameNode = Deep(memberTab.TrophiesView.transform, "CurrentActiveBadge Name");
                C(nameNode != null ? LabelText(Child(nameNode, "Text")) : null, wantName, "H30 ★ 页头 `Displayed Trophy: United in Battle`（官方词条格式化，不再调试串）");
                var cntNode = Deep(memberTab.TrophiesView.transform, "CurrentActiveBadge Count");
                C(cntNode != null ? LabelText(Child(cntNode, "Text")) : null, Loc.T("SocialMenu/Alliances/Trophies/Count/Singular"), "H31 ★ 达成数 1 ⇒ 官方单数词条 `You have achieved 1 trophy!`");
                var badgeNode = Deep(memberTab.TrophiesView.transform, "CurrentActiveBadge");
                Tr(badgeNode != null && Child(badgeNode, "Frame") != null && Child(badgeNode, "Badge") != null, "H32 页头大徽章重画 Frame + Badge（Default_Badge · TIER1）");
                int cells = 0; foreach (var t in memberTab.TrophiesView.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "TrophyDisplay") cells++;
                Tr(cells >= 1, "H33 ★ Trophies 网格出现 TrophyDisplay 格（实得 " + cells + "；>0=可达）");
                if (cells >= 1)
                {
                    Transform cell0 = null; foreach (var t in memberTab.TrophiesView.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "TrophyDisplay") { cell0 = t; break; }
                    C(cell0 != null ? LabelText(Child(cell0, "title")) : null, Loc.T("SocialMenu/Alliances/Trophy/Default_Trophy"), "H34 第 1 格标题 = 官方 `United in Battle`");
                    Tr(cell0 != null && Child(cell0, "Collectable Highlight") != null && Child(cell0, "Collectable Highlight").gameObject.activeSelf, "H35 IsFeatured 的那枚自动选中（Collectable Highlight 亮）");
                }
                // 回到 General
                var infoHit = Deep(memberTab.transform, "InfoHit");
                Tr(Click(infoHit), "H36 点回 General 页签");
                Tr(!memberTab.OnTrophyTab && memberTab.GeneralView.activeSelf, "H37 回到 GeneralDetails");
            }

            // ======================================================== 成员操作：选项矩阵 / Promote / Demote / Kick / 转交
            MenuCheck.Section(_sink, "I · 成员选项矩阵与写操作（Promote / Demote / Kick / TransferLeadership）");
            {
                // ---- 打开 Dan（Member）的选项
                var pop = OpenRowPopup(memberTab, "Dan");
                Tr(pop != null && pop.HasData, "I0 点 Dan 行 ⇒ 选项面板开、HasData");
                if (pop != null)
                {
                    C(pop.NameLabel != null ? pop.NameLabel.Text : null, "Dan", "I1 面板标题 = Dan");
                    C(pop.View.Id, "m-dan", "I2 面板携带成员 Id = m-dan（本地权威按 id 定位）");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IChallenge).gameObject.activeSelf, "I3 他人：Challenge 可见");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IAddFriend).gameObject.activeSelf, "I4 非好友他人：Add as a friend 可见");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IProfile).gameObject.activeSelf, "I5 他人：Profile 可见");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf, "I6 我是 Leader(3) > Dan(0)：Promote 可见");
                    C(pop.BtnText(AllianceMemberOptionsPopup.IPromote) != null ? pop.BtnText(AllianceMemberOptionsPopup.IPromote).Text : null, Loc.T("SocialMenu/Alliances/Promote"), "I7 目标非 Admin ⇒ Promote 文案 = 官方 Promote");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf, "I8 Dan 是 Member(0) ⇒ Demote 隐藏（role>Member 不成立）");
                    Tr(pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf, "I9 Kick 可见（outrank）");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IQuit).gameObject.activeSelf, "I10 他人：Quit 隐藏");
                    Tr(!pop.BtnNode(AllianceMemberOptionsPopup.IDebug).gameObject.activeSelf, "I11 DEBUG 隐藏");

                    // ---- Promote Dan 0→1（无确认，原版直接发）
                    Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IPromote), "Hit"));
                    Tr(PopUp(wm) == null, "I12 ★ Promote(到 Moderator) 不弹确认（只有 Admin→Leader 才确认）");
                    var dan = FindMember("m-dan");
                    Tr(dan != null && dan.RoleId == 1 && dan.Role == "Moderator", "I13 ★ Promote ⇒ Dan RoleId 0→1 (Moderator)");
                    Tr(!pop.gameObject.activeSelf, "I14 成功后选项面板关闭");
                    C(LastAllianceMsgType(), SocialData.ChatMessage.TypePromoted, "I15 追加 Promoted 系统事件");
                    var pm = LastAllianceMsg();
                    Tr(pm != null && pm.Sender == selfName && pm.TargetPlayer == "Dan" && pm.LocData == "1", "I16 Promoted 事件：actor=自己, target=Dan, role=1");
                    C(pm != null ? SocialData.Text(pm) : null, string.Format(Loc.T("SocialMenu/Alliances/Messages/Promoted"), selfName, "Dan", Loc.T("SocialMenu/Alliances/Role/Moderator")), "I17 事件文字走官方模板（含角色词条 Moderator）");
                    var rowDan = FindMemberRow(memberTab.transform, "Dan");
                    C(rowDan != null ? LabelText(Child(rowDan, "member role")) : null, Loc.T("SocialMenu/Alliances/Role/Moderator"), "I18 成员行角色立刻刷新为 Moderator");
                    var afterPromote = ReloadAndGetCurrent();
                    Tr(afterPromote != null && afterPromote.Members.Find(m => m.Id == "m-dan").RoleId == 1, "I19 Promote 已落盘（重载后 Dan=Moderator）");

                    // ---- Dan 现在 Moderator：Demote 1→0
                    pop = OpenRowPopup(memberTab, "Dan");
                    Tr(pop != null && pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf, "I20 Dan=Moderator ⇒ Demote 可见");
                    if (pop != null)
                    {
                        C(pop.BtnText(AllianceMemberOptionsPopup.IPromote) != null ? pop.BtnText(AllianceMemberOptionsPopup.IPromote).Text : null, Loc.T("SocialMenu/Alliances/Promote"), "I21 目标 Moderator ⇒ Promote 文案仍是 Promote");
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IDemote), "Hit"));
                        Tr(PopUp(wm) == null, "I22 ★ Demote 不弹确认（旧的自造确认已删）");
                        var dan2 = FindMember("m-dan");
                        Tr(dan2 != null && dan2.RoleId == 0 && dan2.Role == "Member", "I23 ★ Demote ⇒ Dan 1→0 (Member)");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypeDemoted, "I24 追加 Demoted 系统事件");
                        var dm = LastAllianceMsg();
                        Tr(dm != null && dm.Sender == selfName && dm.TargetPlayer == "Dan" && dm.LocData == "0", "I25 Demoted 事件：actor=自己, target=Dan, role=0");
                        C(dm != null ? SocialData.Text(dm) : null, string.Format(Loc.T("SocialMenu/Alliances/Messages/Demoted"), selfName, "Dan", Loc.T("SocialMenu/Alliances/Role/Member")), "I26 Demoted 事件文字走官方模板（含 Member 词条）");
                        var rDan = ReloadAndGetCurrent().Members.Find(m => m.Id == "m-dan");
                        Tr(rDan != null && rDan.RoleId == 0, "I27 Demote 已落盘（重载 Dan=Member）");
                    }
                    // ---- Promote Cara（Moderator 1→2 Admin）
                    pop = OpenRowPopup(memberTab, "Cara");
                    Tr(pop != null && pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf && pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf,
                       "I28 Cara(Moderator)：Promote 与 Demote 都可见");
                    if (pop != null)
                    {
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IPromote), "Hit"));
                        var cara = FindMember("m-cara");
                        Tr(cara != null && cara.RoleId == 2 && cara.Role == "Admin", "I29 Cara 1→2 (Admin)");
                        Tr(PopUp(wm) == null, "I30 Promote Moderator→Admin 不弹确认（只有目标是 Admin 才确认）");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypePromoted, "I31 追加 Promoted 事件（role=2）");
                        Tr(LastAllianceMsg() != null && LastAllianceMsg().LocData == "2" && LastAllianceMsg().TargetPlayer == "Cara", "I32 事件 target=Cara role=2");
                        var rCara = ReloadAndGetCurrent().Members.Find(m => m.Id == "m-cara");
                        Tr(rCara != null && rCara.RoleId == 2, "I33 Cara Admin 已落盘");
                    }
                    // ---- Kick Eve
                    pop = OpenRowPopup(memberTab, "Eve");
                    Tr(pop != null && pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf, "I34 Eve(Member)：Kick 可见");
                    if (pop != null)
                    {
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IKick), "Hit"));
                        Tr(PopUp(wm) == null, "I35 ★ Kick 不弹确认（旧的自造确认已删）");
                        Tr(FindMember("m-eve") == null, "I36 ★ Kick ⇒ Eve 从成员表移除");
                        C(SocialData.Members.Count, 4, "I37 成员数 5→4");
                        C(SocialData.AllianceSnapshotForTest().Current.Members.Count, 4, "I38 快照成员数 4");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypeKickPlayer, "I39 追加 KickPlayer 系统事件");
                        var km = LastAllianceMsg();
                        Tr(km != null && km.Sender == selfName && km.TargetPlayer == "Eve", "I40 Kick 事件：{playerName}=自己（操作者）, {targetPlayer}=Eve");
                        C(km != null ? SocialData.Text(km) : null, string.Format(Loc.T("SocialMenu/Alliances/Messages/KickPlayer"), "Eve", selfName), "I41 Kick 事件文字走官方模板 `{targetPlayer} has been kicked by {playerName}`（先 target 再 actor）");
                        C(memberTab.GeneralBinding.MembersLabel.Text, Loc.T("SocialMenu/Alliances/Members") + " 4/20", "I42 General 成员计数立刻变 4/20");
                        Tr(FindMemberRow(memberTab.transform, "Eve") == null, "I43 Eve 的成员行立刻消失");
                        var rAfterKick = ReloadAndGetCurrent();
                        Tr(rAfterKick != null && rAfterKick.Members.Find(m => m.Id == "m-eve") == null && rAfterKick.Members.Count == 4, "I44 Kick 已落盘（重载后 Eve 不在、4 人）");
                    }
                    // ---- 非法权限：Admin 不能动 Admin/Leader；自己不能被 Promote/Demote/Kick
                    var sNow = SocialData.AllianceSnapshotForTest();
                    { var self = sNow.Current.Members.Find(m => m.IsPlayer); self.RoleId = 2; self.Role = "Admin"; }
                    SocialData.AllianceInstallStateForTest(sNow, persist: true);
                    Tr(!SocialData.AlliancePromote("m-cara").Ok, "I45 Admin(2) 不能 Promote 同为 Admin(2) 的 Cara（outrank 不成立）");
                    Tr(!SocialData.AllianceDemote("m-bob").Ok, "I46 Admin(2) 不能 Demote Leader Bob(3)");
                    Tr(!SocialData.AllianceKick("m-cara").Ok, "I47 Admin(2) 不能 Kick Admin Cara");
                    Tr(!SocialData.AllianceKick(selfId).Ok, "I48 不能 Kick 自己");
                    Tr(!SocialData.AlliancePromote(selfId).Ok && !SocialData.AllianceDemote(selfId).Ok, "I49 不能 Promote/Demote 自己");
                    Tr(!SocialData.AllianceTransferLeadership("m-dan").Ok, "I50 只有 Leader 能转交领导权（Admin 调用被拒）");
                    Tr(SocialData.AllianceName == "Test Company" && SocialData.Members.Count == 4, "I51 以上全部失败均未产生部分修改");
                    // 权限矩阵：Admin 看 Cara(Admin) 无管理三钮；看 Dan(Member) 有
                    pop = OpenRowPopup(memberTab, "Cara");
                    Tr(pop != null && !pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf && !pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf && !pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf,
                       "I52 Admin 看 Admin：Promote/Demote/Kick 全隐藏");
                    if (pop != null) { try { pop.Close(); } catch (Exception) { } }
                    pop = OpenRowPopup(memberTab, "Dan");
                    Tr(pop != null && pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf && pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf && !pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf,
                       "I53 Admin 看 Member：Promote/Kick 可见、Demote 隐藏");
                    if (pop != null) { try { pop.Close(); } catch (Exception) { } }
                    // ---- 恢复 Leader 自己，测转交（Bob Admin）：官方确认 + Cancel 不改 + OK 真转交
                    SocialData.AllianceInstallStateForTest(crafted, persist: true);
                    // crafted 里 Eve 还在（重装覆盖了刚才的 Kick；只用于转交用例，随后直接断言转交结果）
                    Tr(SocialData.Members.Count == 5, "I54 重装 crafted（Leader + Bob Admin + Cara Moderator + Dan/Eve Member）");
                    pop = OpenRowPopup(memberTab, "Bob");
                    Tr(pop != null && pop.BtnNode(AllianceMemberOptionsPopup.IPromote).gameObject.activeSelf, "I55 Leader 看 Bob(Admin)：Promote 可见");
                    if (pop != null)
                    {
                        C(pop.BtnText(AllianceMemberOptionsPopup.IPromote) != null ? pop.BtnText(AllianceMemberOptionsPopup.IPromote).Text : null, Loc.T("SocialMenu/Alliances/TransferLeadership"),
                          "I56 ★ 目标 role==Admin(2) ⇒ Promote 文案 = 官方 `TransferLeadership`（审计 A18）");
                        Tr(pop.BtnNode(AllianceMemberOptionsPopup.IDemote).gameObject.activeSelf && pop.BtnNode(AllianceMemberOptionsPopup.IKick).gameObject.activeSelf, "I57 Leader 看 Admin：Demote/Kick 也可见（outrank）");
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IPromote), "Hit"));
                        var confirm = PopUp(wm);
                        Tr(confirm != null && confirm.TwoButtons, "I58 ★ 点升级 Admin ⇒ 弹两钮确认框（原版 ShowConfirmation）");
                        string wantConfirm = string.Format(Loc.T("SocialMenu/Alliances/ConfirmTransferLeadership"), "Bob");
                        Tr(pop.LastConfirmationText == wantConfirm, "I59 ★ 确认文案 = 官方 `ConfirmTransferLeadership` 填 Bob（不是自造英文）");
                        Tr(confirm != null && confirm.MessageShown == wantConfirm, "I60 弹窗实际显示 = 官方译文（当前语档）");
                        Tr(confirm != null && confirm.PrimaryKey == Loc.T("MainMenu/General/OK") && confirm.SecondaryKey == Loc.T("MainMenu/General/Cancel"), "I61 两钮文案 = 官方 OK / Cancel（ShowConfirmation 传的是本地化后的文本，PopUpGameWindow 原样接收）");
                        Tr(FindMember("m-bob").RoleId == 2 && FindMember(selfId).RoleId == 3, "I62 确认前不改状态（Bob 仍 Admin、自己仍 Leader）");
                        if (confirm != null) ClickPopUpButton(confirm, "ButtonRight");   // Cancel
                        Tr(FindMember("m-bob").RoleId == 2 && FindMember(selfId).RoleId == 3, "I63 ★ Cancel ⇒ 不转交、角色不变");
                        Tr(pop.gameObject.activeSelf, "I64 Cancel 后选项面板仍开着");
                        // 再来一次，点 OK（primary = ButtonLeft）
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IPromote), "Hit"));
                        confirm = PopUp(wm);
                        Tr(confirm != null, "I65 再次弹确认框");
                        if (confirm != null) ClickPopUpButton(confirm, "ButtonLeft");   // OK
                        var bob = FindMember("m-bob"); var me = FindMember(selfId);
                        Tr(bob != null && bob.RoleId == 3 && bob.Role == "Leader", "I66 ★★ OK ⇒ Bob 变为 Leader(3)");
                        Tr(me != null && me.RoleId == 2 && me.Role == "Admin", "I67 ★★ 🔶 原 Leader（自己）降为 Admin(2)");
                        Tr(me != null && me.IsPlayer, "I68 自己仍是 IsPlayer");
                        C(SocialData.MyRoleId, 2, "I69 `MyRoleId` 投影 = 2");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypePromoted, "I70 追加 Promoted 系统事件");
                        var tm = LastAllianceMsg();
                        Tr(tm != null && tm.Sender == selfName && tm.TargetPlayer == "Bob" && tm.LocData == "3", "I71 转交事件：actor=原 Leader(自己), target=Bob, role=3");
                        C(tm != null ? SocialData.Text(tm) : null, string.Format(Loc.T("SocialMenu/Alliances/Messages/Promoted"), selfName, "Bob", Loc.T("SocialMenu/Alliances/Role/Leader")), "I72 转交事件走官方 Promoted 模板（Leader 词条）");
                        Tr(!pop.gameObject.activeSelf, "I73 转交成功后选项面板关闭");
                        Tr(memberTab.GeneralBinding.Chrome.Edit.gameObject.activeSelf, "I74 自己现在是 Admin(2) ⇒ Edit 仍可见");
                        var rowBob2 = FindMemberRow(memberTab.transform, "Bob");
                        C(rowBob2 != null ? LabelText(Child(rowBob2, "member role")) : null, Loc.T("SocialMenu/Alliances/Role/Leader"), "I75 Bob 成员行角色立刻刷新为 Leader");
                        var rowMe = FindMemberRow(memberTab.transform, selfName);
                        C(rowMe != null ? LabelText(Child(rowMe, "member role")) : null, Loc.T("SocialMenu/Alliances/Role/Admin"), "I76 自己成员行角色立刻刷新为 Admin");
                        var rAfterTransfer = ReloadAndGetCurrent();
                        Tr(rAfterTransfer != null && rAfterTransfer.Members.Find(m => m.Id == "m-bob").RoleId == 3 && rAfterTransfer.Members.Find(m => m.Id == selfId).RoleId == 2,
                           "I77 ★ 转交已落盘（重载后 Bob=Leader、自己=Admin）");
                    }
                    // ---- 旧 leader 作为 Admin 现在不能再管 Bob（Leader）；但可管 Dan
                    Tr(!SocialData.AllianceDemote("m-bob").Ok && !SocialData.AllianceKick("m-bob").Ok, "I78 转交后 Admin(自己) 不能 Demote/Kick 新 Leader Bob");
                    Tr(SocialData.AlliancePromote("m-dan").Ok, "I79 转交后 Admin(自己) 仍可 Promote 比自己低的 Dan");
                    var rDanAfter = ReloadAndGetCurrent().Members.Find(m => m.Id == "m-dan");
                    Tr(rDanAfter != null && rDanAfter.RoleId == 1, "I80 Dan Promote 已落盘");
                }
            }

            // ======================================================== 退出：非 Leader 退出 / Leader 退出继任 / 最后一人解散
            MenuCheck.Section(_sink, "J · 退出联盟的三种结局（普通成员退出 / Leader 退出继任 / 最后一人解散）");
            {
                // 当前状态（盘上）：Bob Leader, 自己 Admin, Cara Moderator, Dan Moderator(1), Eve Member。自己以 Admin 退出：
                var before = SocialData.AllianceSnapshotForTest().Current;
                Tr(before != null && before.Members.Find(m => m.IsPlayer).RoleId == 2, "J0 前提：自己当前是 Admin（非 Leader）");
                var r = SocialData.AllianceLeave();
                Tr(r.Ok && !SocialData.AllianceIsMember, "J1 普通成员（Admin）退出成功");
                C(LastAllianceMsgType(), SocialData.ChatMessage.TypeLeave, "J2 追加 Leave 系统事件");
                Tr(LastAllianceMsg() != null && LastAllianceMsg().Sender == selfName, "J3 Leave 事件 sender = 退出者自己");
                var snap = SocialData.AllianceSnapshotForTest();
                Tr(snap.Current == null, "J4 当前联盟为空");
                var leftInCatalog = snap.Catalog.Find(g => g.Name == "Test Company");
                Tr(leftInCatalog != null, "J5 🔶 退出的 Open 联盟仍留在本地目录（还有人）");
                if (leftInCatalog != null)
                {
                    C(leftInCatalog.Members.Count, 4, "J6 剩下 4 名成员（Bob/Cara/Dan/Eve）");
                    Tr(leftInCatalog.Members.TrueForAll(m => !m.IsPlayer), "J7 已退出者不再列在成员中");
                    var bob = leftInCatalog.Members.Find(m => m.Id == "m-bob");
                    Tr(bob != null && bob.RoleId == 3, "J8 Bob 仍是 Leader");
                }
                C(SocialData.Members.Count, 0, "J9 `SocialData.Members` 清空");
                Tr(search.gameObject.activeSelf && !memberTab.gameObject.activeSelf, "J10 UI 切回 Search");
                Tr(!memberTab.ChatPreviewVisible, "J11 退盟后联盟预览隐藏（即使联盟频道有历史事件）");
                SocialData.ReloadAllianceFromDiskForTest();
                var reloaded = SocialData.AllianceSnapshotForTest();
                Tr(!SocialData.AllianceIsMember && reloaded.Current == null && reloaded.Catalog.Exists(g => g.Name == "Test Company" && g.Members.Count == 4), "J12 退出结果已落盘（重载：未入盟 + 目录里 Test Company 4 人）");
                // 重新加入这个刚退出的 Open 联盟（UI 行在 Search 列表；验证目录里的组可再入）
                var rowBack = FindRow(search.transform, "Entry", "Title", "Test Company");
                Tr(rowBack != null, "J13 Search 开放列表出现刚退出的 Test Company 行");
                bool rejoin = rowBack != null && Click(Child(Child(rowBack, "Generic UI Button"), "Hit"));
                Tr(rejoin && SocialData.AllianceIsMember && SocialData.AllianceName == "Test Company", "J14 重新加入成功（作为 Member(0)）");
                var rejoined = SocialData.AllianceSnapshotForTest().Current;
                Tr(rejoined != null && rejoined.Members.Find(m => m.IsPlayer).RoleId == 0 && rejoined.Members.Count == 5, "J15 重新加入者角色 Member(0)、成员 5");
                Tr(rejoined != null && rejoined.Members.Find(m => m.Id == "m-bob").RoleId == 3, "J16 原 Leader Bob 保持 Leader");
                // 现在自己是 Member，不能再退？可以退；然后构造 Leader 退出继任 / 最后一人解散 两个场景用 InstallState
                var lv2 = SocialData.AllianceLeave();
                Tr(lv2.Ok && !SocialData.AllianceIsMember, "J17 以 Member 身份再次退出");
                // 场景：Leader 退出且仍有成员 → 最高角色继任
                var s1 = new SocialData.AllianceStateDto();
                var g1 = MakeGroup("wf-test-succession", "Succession Test", "heir test", "English", 1, 200, 0, "Default_Badge", 1, 1766000000000L);
                g1.Members.Add(MakeMember(selfId, selfName, 3, 100, 3, true));
                g1.Members.Add(MakeMember("m-v1", "Vice One", 1, 400, 3, false));
                g1.Members.Add(MakeMember("m-v2", "Vee Two", 0, 300, 3, false));
                s1.Current = g1;
                SocialData.AllianceInstallStateForTest(s1, persist: true);
                var rLead = SocialData.AllianceLeave();
                var afterLead = SocialData.AllianceSnapshotForTest();
                Tr(rLead.Ok && afterLead.Current == null, "J18 Leader 退出成功");
                Tr(!afterLead.Catalog.Exists(g => g.Id == "wf-test-succession"), "J19 🔶 退出的 Private 联盟不再列入公开目录");
                var catSuccession = afterLead.Catalog.Find(g => g.Name == "Succession Test");
                Tr(catSuccession == null, "J20 Private + 自己退出 ⇒ 本地无从再加入（目录无此条）");
                Tr(LastAllianceMsgType() == SocialData.ChatMessage.TypeLeave && LastAllianceMsg().Sender == selfName, "J21 Leader 退出同样追加 Leave 事件");
                // 用同一个 Open 版本验证继任者规则（Open 退后回目录 → 可观察成员角色）
                g1.Privacy = 0; g1.Id = "wf-test-succession-open"; s1.Current = g1; s1.Catalog.Clear();
                SocialData.AllianceInstallStateForTest(s1, persist: true);
                SocialData.AllianceLeave();
                var heirGroup = SocialData.AllianceSnapshotForTest().Catalog.Find(g => g.Id == "wf-test-succession-open");
                Tr(heirGroup != null && heirGroup.Members.Count == 2, "J22 Leader 退出后 Open 组剩 2 人回到目录");
                if (heirGroup != null)
                {
                    var v1 = heirGroup.Members.Find(m => m.Id == "m-v1"); var v2 = heirGroup.Members.Find(m => m.Id == "m-v2");
                    Tr(v1 != null && v1.RoleId == 3 && v1.Role == "Leader", "J23 ★★ 🔶 Leader 退出且仍有人 ⇒ 最高角色（Moderator V1）继任 Leader(3)");
                    Tr(v2 != null && v2.RoleId == 0, "J24 普通成员 V2 角色不变");
                    Tr(heirGroup.Members.TrueForAll(m => !m.IsPlayer), "J25 继任者不是 IsPlayer");
                }
                SocialData.ReloadAllianceFromDiskForTest();
                C(SocialData.AllianceIsMember, false, "J26 重载后仍未入盟");
                var heirReload = SocialData.AllianceSnapshotForTest().Catalog.Find(g => g.Id == "wf-test-succession-open");
                Tr(heirReload != null && heirReload.Members.Find(m => m.Id == "m-v1").RoleId == 3, "J27 继任结果已落盘");
                // 场景：最后一人（Leader 自己）退出 → 解散
                var s2 = new SocialData.AllianceStateDto();
                var g2 = MakeGroup("wf-test-solo", "Solo Pact", "last one", "Global", 0, 50, 0, "Default_Badge", 1, 1766000000000L);
                g2.Members.Add(MakeMember(selfId, selfName, 3, 50, 3, true));
                s2.Current = g2;
                SocialData.AllianceInstallStateForTest(s2, persist: true);
                var rSolo = SocialData.AllianceLeave();
                var afterSolo = SocialData.AllianceSnapshotForTest();
                Tr(rSolo.Ok && afterSolo.Current == null && !afterSolo.Catalog.Exists(g => g.Id == "wf-test-solo"), "J28 ★ 最后一人退出 ⇒ 联盟解散（不进目录）");
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(!SocialData.AllianceIsMember && !SocialData.AllianceSnapshotForTest().Catalog.Exists(g => g.Id == "wf-test-solo"), "J29 解散结果已落盘（重载后无 Solo Pact）");
            }

            // ======================================================== 复位接口
            MenuCheck.Section(_sink, "K · 测试复位 / 不越界");
            {
                int friendsBefore = SocialData.Friends.Count;
                int chatBefore = SocialData.ChatMessages.Count;
                SocialData.ResetAllianceOfflineForTest();
                alloc.Refresh();
                Tr(!SocialData.AllianceIsMember && SocialData.AllianceName == null && SocialData.Members.Count == 0 && SocialData.Invitations.Count == 0 && SocialData.OpenAlliances.Count == 0,
                   "K1 `ResetAllianceOfflineForTest` ⇒ 未入盟 + 视图/目录/成员全空");
                Tr(search.gameObject.activeSelf && !memberTab.gameObject.activeSelf, "K2 复位刷新后 UI = Search active / Member inactive");
                Tr(!memberTab.ChatPreviewVisible, "K3 复位后联盟预览不可见");
                Tr(!AllianceTrophyModel.HasDefs, "K4 复位会撤掉自动装的默认奖杯定义");
                C(SocialData.Friends.Count, friendsBefore, "K5 联盟复位不动好友表（不越界）");
                C(SocialData.ChatMessages.Count, chatBefore, "K6 联盟复位不删聊天历史（不越界）");
                Tr(File.Exists(Path.Combine(tmpRoot, SocialData.AllianceStateKey + ".json")), "K7 联盟自己的存档键 `AllianceState.json` 在盘上");
                string allyRaw = SaveCenter.GetRaw(SocialData.AllianceStateKey) ?? "";
                Tr(allyRaw.Contains("\"Current\"") && allyRaw.Contains("\"Catalog\"") && allyRaw.Contains("\"Invited\"") && !allyRaw.Contains("\"friends\""),
                   "K8 联盟键 payload 只含联盟形状（Current/Catalog/Invited），不含好友/聊天字段（好友/聊天各写自己的键；系统事件经核心 TryPost 写聊天键）");
            }
        }
        catch (Exception e)
        {
            Tr(false, "断言段抛异常（后面的条目没跑完）：" + e);
        }
        finally
        {
            try { if (wm != null) wm.HidePopUp(true); } catch (Exception) { }
            try
            {
                var chat = ChatPanel.LastOpened;
                if (chat != null && chat.gameObject != null && chat.gameObject.activeSelf) chat.Close();
            }
            catch (Exception) { }
            try { if (own != null) SocialWindow.DestroySafe(own.gameObject); } catch (Exception) { }
            try { if (Directory.Exists(tmpRoot)) Directory.Delete(tmpRoot, true); } catch (Exception) { }
            SaveCenter.OverrideRoot = prevRoot;
            // 核心社交仓库：本测试前没载入 ⇒ 复位回「未载入」（下次 EnsureLoaded 按宿主自己的根重新播种）；
            // 之前已载入 ⇒ 只把内存聊天表还原成进来时那份（事件落盘只在临时根，已删）。
            try
            {
                if (!hadCoreLoaded) SocialOfflineStore.ResetForTest();
                else { SocialData.ChatMessages.Clear(); SocialData.ChatMessages.AddRange(priorChat); }
            }
            catch (Exception) { }
            try
            {
                if (hadLoaded) SocialData.AllianceImportStateForTest(backupState);
                else SocialData.ResetAllianceOfflineForTest();
            }
            catch (Exception) { }
            Debug.Log(_sink.P + "=== SocialAlliance 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败 ===");
        }
    }

    static void A(List<SocialData.AllianceGroupDto> inv, List<SocialData.AllianceGroupDto> cat) { }

    static int RowY(Transform root, string rowName, string titleChild, string title)
    {
        var row = FindRow(root, rowName, titleChild, title);
        return row != null ? row.GetSiblingIndex() : -1;   // 行按建成顺序挂同一父节点 ⇒ 兄弟序即排序后顺序
    }

    static SocialData.AllianceGroupDto ReloadAndGetCurrent()
    {
        SocialData.ReloadAllianceFromDiskForTest();
        var s = SocialData.AllianceSnapshotForTest();
        return s != null ? s.Current : null;
    }

    static SocialData.AllianceMemberDto FindMember(string id)
    {
        var cur = SocialData.AllianceSnapshotForTest().Current;
        return cur != null ? cur.Members.Find(m => m != null && m.Id == id) : null;
    }

    static SocialData.ChatMessage LastAllianceMsg()
    {
        var all = SocialData.ChatMessages;
        for (int i = all.Count - 1; i >= 0; i--) if (all[i] != null && all[i].Channel == SocialData.AllianceChatChannel) return all[i];
        return null;
    }
    static int LastAllianceMsgType()
    {
        var m = LastAllianceMsg();
        return m != null ? m.Type : -1;
    }

    static AllianceMemberOptionsPopup OpenRowPopup(AllianceMemberTab memberTab, string memberName)
    {
        var row = FindMemberRow(memberTab.transform, memberName);
        if (row == null) return null;
        var hit = Child(row, "Hit");
        if (!Click(hit)) return null;
        return AllianceMemberOptionsPopup.LastOpened;
    }
}
