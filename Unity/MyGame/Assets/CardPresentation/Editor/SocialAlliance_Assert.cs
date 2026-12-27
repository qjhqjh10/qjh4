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
    /// <summary>Unity `-executeMethod SocialAlliance_Assert.Run` 的无参入口（会话447：Unity 只认 0 参静态方法；
    /// 旧写法 `Run(SocialWindow sw = null)` 带可选参数仍算 1 参，executeMethod 直接拒绝、断言根本没跑）。</summary>
    public static void Run() { Run(null); }

    /// <summary>宿主内复用已开着的社交窗：`SocialAlliance_Assert.Run(sw)`；独立命令行用上面的 `Run()`。</summary>
    public static void Run(SocialWindow sw)
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "SocialAlliance · 联盟全流程本地权威模拟（S0.3/S0.4/S0.5/S2/S4.1）");
        // 会话447：本件独立跑（不经 MainMenuRuntime.Build）时红点 provider 还没人登记 ⇒ A7/B2/… 的 `_allianceBadgeCount()` 会恒 0。
        // 在生产同一条登记口上幂等登记一次（MainMenuRuntime.Build 也调它；不改计数语义）。
        SocialBadgeProviders.EnsureRegistered();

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
            Tr(SaveCenter.Exists(SocialData.AllianceStateKey), "A3 种子/状态已写入独立键 `" + SocialData.AllianceStateKey + "`（`_ours_` 前缀是 SaveCenter 门槛；不碰好友/聊天键）");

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
                Tr(last != null && SocialData.Text(last) == AllianceEventText("SocialMenu/Alliances/Messages/Join", selfName, null, null), "C27 事件按官方模板渲染：「{playerName} joined the Alliance」");
                Tr(memberTab.ChatPreviewVisible, "C28 ★ 联盟频道有消息 ⇒ ChatPreview 可见（S0.5）");
                C(memberTab.AllianceChannelPreviewCount, 1, "C29 预览实际填入 1 行（仅 1 条消息）");
                string row0 = memberTab.AlliancePreviewRowText(0) ?? "";
                Tr(row0.Contains(selfName) && row0.Contains(AllianceEventText("SocialMenu/Alliances/Messages/Join", selfName, null, null)),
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
                    // 🆕 会话454：实路（点成员行 → `OpenMemberOptions` → `SetAnchor(AnchorForRow(row))`）落点 = 被点行**底边中点**。
                    //   原版 `AllianceView.OnMemberClicked`：position=行中心 → anchoredPosition.y −= 行高×0.5；本窗 pivot=(0.5,0)。
                    var selfRt = selfRow != null ? selfRow.GetComponent<RectTransform>() : null;
                    Vector2 selfCenterPx = selfRow != null ? LayoutSpace.ToDesignPixel(selfRow.position) : Vector2.zero;
                    float wantAx = selfCenterPx.x;
                    float wantAy = selfCenterPx.y + (selfRt != null ? selfRt.rect.height * 108f * 0.5f : 0f);
                    bool anchorOk = pop.Anchor.HasValue && selfRt != null
                                 && Mathf.Abs(pop.Anchor.Value.x - wantAx) <= 0.05f
                                 && Mathf.Abs(pop.Anchor.Value.y - wantAy) <= 0.05f;
                    Tr(anchorOk, "D2a ★ 会话454：`Anchor` = 被点行底边中点（x=" + wantAx.ToString("F2") + " · y=" + wantAy.ToString("F2")
                                 + " 设计px；实得 " + (pop.Anchor.HasValue ? pop.Anchor.Value.x.ToString("F2") + "," + pop.Anchor.Value.y.ToString("F2") : "null") + "）");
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
                C(lastD != null ? SocialData.Text(lastD) : null, AllianceEventText("SocialMenu/Alliances/Messages/Leave", selfName, null, null), "D17 Leave 事件走官方模板 {playerName} left the Alliance");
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
                Tr(SaveCenter.Exists(SocialData.AllianceStateKey), "F44 `" + SocialData.AllianceStateKey + ".json` 在盘上");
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
                    // 🔴 会话447（实跑 G38 唯一红）：旧夹具拿 G32/G34 **之前**的 `stNow`（Desc="Updated description"）只改角色
                    //   再 InstallState ⇒ 把 G35 刚保存成功的 "Admin edit" 回滚掉了；随后断言却拿 "Admin edit" 当「调用前状态」。
                    //   产品 `AllianceUpdateCurrentGroup` 在 self.RoleId<2 时直接 Fail、未提交任何字段（rMem.Ok=false 正确）。
                    //   夹具改为从**当下**（Admin 已保存后）取快照再降为 Member，并逐字段对比调用前后（Desc/Region/Privacy 都不得变）。
                    var stMem = SocialData.AllianceSnapshotForTest();
                    stMem.Current.Members[0].RoleId = 0; stMem.Current.Members[0].Role = "Member";
                    SocialData.AllianceInstallStateForTest(stMem, persist: true);
                    Tr(!memberTab.GeneralBinding.Chrome.Edit.gameObject.activeSelf, "G37 Member(0) ⇒ Edit 不可见（审计 A14 修正）");
                    var beforeMemEdit = SocialData.AllianceSnapshotForTest().Current;
                    var rMem = SocialData.AllianceUpdateCurrentGroup("hack2", 0, "Global");
                    var afterMemEdit = SocialData.AllianceSnapshotForTest().Current;
                    Tr(!rMem.Ok && !string.IsNullOrEmpty(rMem.Error)
                       && afterMemEdit != null && beforeMemEdit != null
                       && afterMemEdit.Desc == "Admin edit" && afterMemEdit.Desc == beforeMemEdit.Desc
                       && afterMemEdit.Region == "Global" && afterMemEdit.Region == beforeMemEdit.Region
                       && afterMemEdit.Privacy == 1 && afterMemEdit.Privacy == beforeMemEdit.Privacy,
                       "G38 Member(0) 调 UpdateCurrentGroup 被拒、状态不变（实际 rMem.Ok=" + rMem.Ok + " · Error=" + (rMem.Error ?? "<空>") + " · 调用前 Desc=" + (beforeMemEdit != null ? beforeMemEdit.Desc : "<null>") + " · 调用后 Desc=" + (afterMemEdit != null ? afterMemEdit.Desc : "<null>") + "）");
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
                // 🆕 会话451：自动装上的定义集 = 原版 SO `Default_Trophy`（第 1 条）+ 照离线假服务器 `AlliancesConfig.trophies` 的
                // 13 条 `Trophy_1..13` 占位（🔶 非官方真值；见 AllianceTrophyModel 文件头）。旧期望「1 条」作废。
                Tr(AllianceTrophyModel.HasDefs && defs.Length == AllianceTrophyModel.OfflineDefCount && defs.Length == 14 && defs[0].Id == "Default_Trophy",
                   "H24 ★ 奖杯定义集已装上：原版 `Default_Trophy.asset`（第 1 条）+ 13 条离线占位 `Trophy_1..13` = 14 条（实得 " + (defs != null ? defs.Length : -1) + "）");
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
                    // 🆕 会话454：三颗旧显示 prefab 西语占位串（Retar / Añadir como amigo / Perfil）的钮改走官方词条。
                    C(pop.BtnText(AllianceMemberOptionsPopup.IChallenge) != null ? pop.BtnText(AllianceMemberOptionsPopup.IChallenge).Text : null, Loc.T("MainMenu/Chat/Challenge"), "I5a ★ Challenge 文案 = 官方 `MainMenu/Chat/Challenge`（中文：挑战；不再显示 Retar）");
                    C(pop.BtnText(AllianceMemberOptionsPopup.IAddFriend) != null ? pop.BtnText(AllianceMemberOptionsPopup.IAddFriend).Text : null, Loc.T("MainMenu/Chat/Add"), "I5b ★ Add as a friend 文案 = 官方 `MainMenu/Chat/Add`（中文：添加为朋友；不再显示 Añadir como amigo）");
                    C(pop.BtnText(AllianceMemberOptionsPopup.IProfile) != null ? pop.BtnText(AllianceMemberOptionsPopup.IProfile).Text : null, Loc.T("PlayerProfile/Profile"), "I5c ★ Profile 文案 = 官方 `PlayerProfile/Profile`（中文：个人资料；不再显示 Perfil）");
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
                    C(pm != null ? SocialData.Text(pm) : null, AllianceEventText("SocialMenu/Alliances/Messages/Promoted", selfName, "Dan", Loc.T("SocialMenu/Alliances/Role/Moderator")), "I17 事件文字走官方模板（含角色词条 Moderator）");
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
                        C(pop.BtnText(AllianceMemberOptionsPopup.IDemote) != null ? pop.BtnText(AllianceMemberOptionsPopup.IDemote).Text : null, Loc.T("SocialMenu/Alliances/Demote"), "I21a ★ Demote 文案 = 官方 `SocialMenu/Alliances/Demote`（中文：降级）");
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IDemote), "Hit"));
                        Tr(PopUp(wm) == null, "I22 ★ Demote 不弹确认（旧的自造确认已删）");
                        var dan2 = FindMember("m-dan");
                        Tr(dan2 != null && dan2.RoleId == 0 && dan2.Role == "Member", "I23 ★ Demote ⇒ Dan 1→0 (Member)");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypeDemoted, "I24 追加 Demoted 系统事件");
                        var dm = LastAllianceMsg();
                        Tr(dm != null && dm.Sender == selfName && dm.TargetPlayer == "Dan" && dm.LocData == "0", "I25 Demoted 事件：actor=自己, target=Dan, role=0");
                        C(dm != null ? SocialData.Text(dm) : null, AllianceEventText("SocialMenu/Alliances/Messages/Demoted", selfName, "Dan", Loc.T("SocialMenu/Alliances/Role/Member")), "I26 Demoted 事件文字走官方模板（含 Member 词条）");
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
                        C(pop.BtnText(AllianceMemberOptionsPopup.IKick) != null ? pop.BtnText(AllianceMemberOptionsPopup.IKick).Text : null, Loc.T("SocialMenu/Alliances/KickPlayer"), "I34a ★ Kick 文案 = 官方 `SocialMenu/Alliances/KickPlayer`（中文：赶走玩家）");
                        Click(Child(pop.BtnNode(AllianceMemberOptionsPopup.IKick), "Hit"));
                        Tr(PopUp(wm) == null, "I35 ★ Kick 不弹确认（旧的自造确认已删）");
                        Tr(FindMember("m-eve") == null, "I36 ★ Kick ⇒ Eve 从成员表移除");
                        C(SocialData.Members.Count, 4, "I37 成员数 5→4");
                        C(SocialData.AllianceSnapshotForTest().Current.Members.Count, 4, "I38 快照成员数 4");
                        C(LastAllianceMsgType(), SocialData.ChatMessage.TypeKickPlayer, "I39 追加 KickPlayer 系统事件");
                        var km = LastAllianceMsg();
                        Tr(km != null && km.Sender == selfName && km.TargetPlayer == "Eve", "I40 Kick 事件：{playerName}=自己（操作者）, {targetPlayer}=Eve");
                        C(km != null ? SocialData.Text(km) : null, AllianceEventText("SocialMenu/Alliances/Messages/KickPlayer", selfName, "Eve", null), "I41 Kick 事件文字走官方模板 `{targetPlayer} has been kicked by {playerName}`（先 target 再 actor）");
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
                        C(tm != null ? SocialData.Text(tm) : null, AllianceEventText("SocialMenu/Alliances/Messages/Promoted", selfName, "Bob", Loc.T("SocialMenu/Alliances/Role/Leader")), "I72 转交事件走官方 Promoted 模板（Leader 词条）");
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
                Tr(File.Exists(Path.Combine(tmpRoot, SocialData.AllianceStateKey + ".json")), "K7 联盟自己的存档键 `" + SocialData.AllianceStateKey + ".json` 在盘上");
                string allyRaw = SaveCenter.GetRaw(SocialData.AllianceStateKey) ?? "";
                // 会话447：退盟后 Current=null，JsonUtility 不写 null 字段 ⇒ payload 里没有 "Current" 键是正常；必须有显式
                // `"HasCurrent":false`（否则 FromJson 会把缺失的 Current 物化成非 null 空子树，重开又当在盟）+ Catalog/Invited，且无好友/聊天字段。
                Tr(allyRaw.Contains("\"HasCurrent\":false") && allyRaw.Contains("\"Catalog\"") && allyRaw.Contains("\"Invited\"") && !allyRaw.Contains("\"friends\"") && !allyRaw.Contains("\"messages\""),
                   "K8 联盟键 payload：未入盟时显式 `\"HasCurrent\":false` + Catalog/Invited，不含好友/聊天字段（实得前 200 字：" + (allyRaw.Length > 200 ? allyRaw.Substring(0, 200) : allyRaw) + "）");
            }

            // ======================================================== 会话447：邀请他人入盟（原版 ProfileTab.inviteToAllianceButton）
            MenuCheck.Section(_sink, "L · 离线邀请他人入盟 / 取消邀请（AM-09/A22：角色门槛 · 已在盟/满员不可邀 · 落盘重载）");
            string invSelfName = ProfileData.PlayerName;
            {
                var si = new SocialData.AllianceStateDto();
                var gi = MakeGroup("wf-test-invite", "Invite Co", "invite tests", "English", 0, 100, 0, "Default_Badge", 1, 1766000000000L);
                gi.Members.Add(MakeMember("local-player", invSelfName, 3, 100, 3, true));
                gi.Members.Add(MakeMember("m-bob", "Bob", 2, 90, 3, false));
                gi.Members.Add(MakeMember("m-cara", "Cara", 1, 80, 3, false));
                gi.Members.Add(MakeMember("m-dan", "Dan", 0, 70, 3, false));
                si.Current = gi;
                // 未入盟：一律不可邀请
                SocialData.ResetAllianceOfflineForTest();
                Tr(!SocialData.AllianceCanInvitePlayer("x-stranger", "Stranger One") && SocialData.AllianceInviteEligibility("x-stranger", "Stranger One") == "viewer_not_in_alliance",
                   "L1 未入盟 ⇒ 对方资料页不出现邀请按钮（原版 ProfileTab: `IsInGroup` 不成立）");
                Tr(!SocialData.AllianceInvitePlayer("x-stranger", "Stranger One").Ok && SocialData.AllianceSentInviteCount == 0, "L2 未入盟调 AllianceInvitePlayer 被拒、无部分修改");

                SocialData.AllianceInstallStateForTest(si, persist: true);
                Tr(!SocialData.AllianceCanInvitePlayer("", ""), "L3 目标无 id 无名 ⇒ 不可邀（target_unknown）");
                Tr(!SocialData.AllianceCanInvitePlayer("m-bob", "Bob") && SocialData.AllianceInviteEligibility("m-bob", "Bob") == "target_is_member",
                   "L4 目标已在本盟成员表 ⇒ 不可邀（原版 `!Any(members, id)` 条件）");
                Tr(!SocialData.AllianceCanInvitePlayer("local-player", invSelfName) && SocialData.AllianceInviteEligibility("local-player", invSelfName) == "target_is_self", "L5 不能邀请自己");
                Tr(SocialData.AllianceCanInvitePlayer("x-stranger", "Stranger One"), "L6 ★ Leader(3) + 对方不在本盟 + 未满员 ⇒ 可邀请");
                Tr(SocialData.AllianceInviteEligibility("x-stranger", "Stranger One") == "", "L6b 资格原因码为空串");

                var rInv = SocialData.AllianceInvitePlayer("x-stranger", "Stranger One");
                Tr(rInv.Ok, "L7 ★ AllianceInvitePlayer 成功（🔶 本地记入 SentInvites）");
                Tr(SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One") && SocialData.AllianceSentInviteCount == 1, "L8 已邀请：HasInvitedPlayer=true、发送名单 1 条（原版 HasBeenInvited ⇒ 按钮换 CancelInvitation）");
                Tr(!SocialData.AllianceInvitePlayer("x-stranger", "Stranger One").Ok && SocialData.AllianceSentInviteCount == 1, "L9 重复邀请同一人 ⇒ 被拒、名单不重复");
                SocialData.ReloadAllianceFromDiskForTest();
                var invReload = SocialData.AllianceSnapshotForTest();
                Tr(SocialData.AllianceIsMember && invReload.Current != null && invReload.Current.Name == "Invite Co", "L10 重载后仍在 Invite Co（HasCurrent 判定未被 JsonUtility 空子树骗过）");
                Tr(invReload.SentInvites != null && invReload.SentInvites.Count == 1
                   && invReload.SentInvites[0].TargetId == "x-stranger" && invReload.SentInvites[0].TargetName == "Stranger One" && SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One"),
                   "L11 ★ 已发出的邀请随 AllianceState 落盘 → 重开后仍在（按钮仍应显示 CancelInvitation）");
                var rCan = SocialData.AllianceCancelInvitation("x-stranger", "Stranger One");
                Tr(rCan.Ok && !SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One") && SocialData.AllianceSentInviteCount == 0, "L12 ★ CancelInvitation 成功撤回、名单回 0（按钮换回 InvitePlayer）");
                Tr(!SocialData.AllianceCancelInvitation("x-stranger", "Stranger One").Ok, "L13 没有对应邀请时取消 ⇒ 被拒");
                SocialData.ReloadAllianceFromDiskForTest();
                Tr(SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One"), "L14 撤回已落盘（重载后仍未邀请）");

                // 角色门槛：原版只要求 >= Moderator(1)（Admin 也可）；Member(0) 不行
                var sAdm = SocialData.AllianceSnapshotForTest(); sAdm.Current.Members[0].RoleId = 2;
                SocialData.AllianceInstallStateForTest(sAdm, persist: false);
                Tr(SocialData.AllianceCanInvitePlayer("x-admin-target", "Admin Target"), "L15 Admin(2) 也可邀请（>= Moderator）");
                var sMod = SocialData.AllianceSnapshotForTest(); sMod.Current.Members[0].RoleId = 1;
                SocialData.AllianceInstallStateForTest(sMod, persist: false);
                Tr(SocialData.AllianceCanInvitePlayer("x-mod-target", "Mod Target") && SocialData.AllianceInvitePlayer("x-mod-target", "Mod Target").Ok,
                   "L16 ★ Moderator(1) 可邀请（原版 role >= GroupRole.Moderator）");
                Tr(SocialData.AllianceCancelInvitation("x-mod-target", "Mod Target").Ok, "L16b Moderator 也可取消自己联盟发出的邀请");
                var sMem = SocialData.AllianceSnapshotForTest(); sMem.Current.Members[0].RoleId = 0;
                SocialData.AllianceInstallStateForTest(sMem, persist: false);
                Tr(!SocialData.AllianceCanInvitePlayer("x-mem-target", "Mem Target") && SocialData.AllianceInviteEligibility("x-mem-target", "Mem Target") == "viewer_role_below_moderator",
                   "L17 ★ Member(0) 不可邀请（按钮隐藏）");
                Tr(!SocialData.AllianceInvitePlayer("x-mem-target", "Mem Target").Ok && SocialData.AllianceSentInviteCount == 0, "L18 Member(0) 调 AllianceInvitePlayer 被拒、名单不变");
                Tr(!SocialData.AllianceCancelInvitation("x-none", "None").Ok, "L19 无权限/无记录时取消被拒");

                // 满员（MemberMax）不可邀
                var sFull = SocialData.AllianceSnapshotForTest(); sFull.Current.Members[0].RoleId = 3;
                sFull.Current.MemberMax = 20;
                for (int i = sFull.Current.Members.Count; i < 20; i++) sFull.Current.Members.Add(MakeMember("m-fill-" + i, "Fill " + i, 0, 10, 3, false));
                SocialData.AllianceInstallStateForTest(sFull, persist: false);
                Tr(SocialData.AllianceInviteEligibility("x-full-target", "Full Target") == "alliance_full" && !SocialData.AllianceCanInvitePlayer("x-full-target", "Full Target"),
                   "L20 ★ 本盟已满员（20/20）⇒ 不可邀请（原版 memberCount < maxMemberCount 条件）");
                Tr(!SocialData.AllianceInvitePlayer("x-full-target", "Full Target").Ok && SocialData.AllianceSentInviteCount == 0, "L21 满员时 AllianceInvitePlayer 被拒、名单不变");

                // 退盟后「本盟发出的邀请」一并清掉（不是新联盟的）
                SocialData.AllianceInstallStateForTest(si, persist: false);
                Tr(SocialData.AllianceInvitePlayer("x-ghost", "Ghost") .Ok && SocialData.AllianceSentInviteCount == 1, "L22 前提：先发出一条邀请");
                var rQuit = SocialData.AllianceLeave();
                Tr(rQuit.Ok && !SocialData.AllianceIsMember && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("x-ghost", "Ghost"),
                   "L23 退盟后 SentInvites 清空（未入盟 HasInvited=false；不把旧盟邀请带进下一个盟）");

                // ---------------- 他人资料窗（真 PlayerProfileWindow + 🔶 离线资料卡）
                MenuCheck.Section(_sink, "M · 他人资料窗（SocialProfile.Open：六页真窗 + 离线可得资料 + 原版 InvitePlayer/CancelInvitation 按钮）");
                SocialData.AllianceInstallStateForTest(si, persist: true);
                var pw = SocialProfile.Open(wm, "Stranger One", "x-stranger");
                Tr(pw != null && pw.CurrentState == WindowState.Open && SocialProfile.LastOpenedWindow == pw, "M1 SocialProfile.Open ⇒ 真开 PlayerProfileWindow");
                if (pw != null)
                {
                    var ps = SocialProfile.LastOpenedSnapshot;
                    Tr(ps != null && ps.PlayerId == "x-stranger" && !ps.HasFriendRecord && !ps.IsSameAllianceMember && ps.ShowInviteButton && !ps.HasBeenInvited,
                       "M2 离线快照：id=x-stranger、非本机好友、非本盟成员、可邀请、尚未邀请");
                    var roots = pw.PageRoots;
                    Tr(roots != null && roots.Length == 6, "M3 原版六页根都在");
                    bool cards = roots != null && roots.Length == 6, notes = true;
                    for (int i = 0; roots != null && i < roots.Length && i < 6; i++)
                    {
                        if (roots[i] == null || Deep(roots[i], "OfflineProfileCard") == null) cards = false;
                        var nt = roots[i] != null ? Child(roots[i], "Stranger Note") : null;
                        if (nt == null || LabelText(nt) != SocialProfile.OfflineBoundaryNote) notes = false;
                    }
                    Tr(cards && roots != null && roots[0] != null && Deep(roots[0], "OfflineProfilePlayerId") != null, "M4 ★ 六页都追加了离线资料卡；Profile 页有 PlayerId 行");
                    Tr(notes, "M5 六页的离线边界文案替换为 OfflineBoundaryNote（不再只有旧的空态一句）");
                    C(roots != null && roots.Length > 0 ? LabelText(Deep(roots[0], "OfflineProfilePlayerId")) : null,
                      string.Format(Loc.T("PlayerProfile/PlayerIdDisplay"), "x-stranger"), "M6 Profile 页 PlayerId 行 = 官方 PlayerIdDisplay 填对方 id");
                    string fs = roots != null && roots.Length > 0 ? LabelText(Deep(roots[0], "OfflineProfileFriendStatus")) : null;
                    Tr(fs != null && fs.Contains("无本机好友记录"), "M7 非好友 ⇒ 本机好友状态如实写「无本机好友记录」（不冒充在线）");
                    string al = roots != null && roots.Length > 0 ? LabelText(Deep(roots[0], "OfflineProfileAlliance")) : null;
                    Tr(al != null && al.Contains("离线未记录"), "M8 非本盟成员 ⇒ 所在联盟写「离线未记录」，不编造别的盟");
                    var ib = roots != null && roots.Length > 0 ? Child(roots[0], "InviteToAllianceButton") : null;
                    Tr(ib != null && LabelText(Child(ib, "Button Text")) == Loc.T("SocialMenu/Alliances/InvitePlayer"),
                       "M9 ★ Leader + 对方非成员 + 未满 ⇒ 出现邀请按钮，文案 = 官方 InvitePlayer「" + Loc.T("SocialMenu/Alliances/InvitePlayer") + "」");
                    if (ib != null)
                    {
                        Click(Child(ib, "Hit"));
                        Tr(SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One") && LabelText(Child(ib, "Button Text")) == Loc.T("SocialMenu/Alliances/CancelInvitation"),
                           "M10 ★ 点邀请 ⇒ 本地 SentInvites 记入、按钮文案切为官方 CancelInvitation");
                        Click(Child(ib, "Hit"));
                        Tr(!SocialData.AllianceHasInvitedPlayer("x-stranger", "Stranger One") && LabelText(Child(ib, "Button Text")) == Loc.T("SocialMenu/Alliances/InvitePlayer"),
                           "M11 ★ 再点（取消邀请）⇒ 撤回、按钮文案切回 InvitePlayer");
                    }
                    // 其他五页：逐页官方字段名 + 离线不可得边界（不编内容）
                    bool[] hasHead = new bool[6]; bool[] hasUnavailable = new bool[6];
                    for (int i = 0; roots != null && i < roots.Length && i < 6; i++)
                    {
                        hasHead[i] = Deep(roots[i], "OfflineProfileHeading") != null;
                        hasUnavailable[i] = Deep(roots[i], "OfflineProfileUnavailable") != null;
                    }
                    Tr(hasHead[1] && hasHead[2] && hasHead[3] && hasHead[4] && hasHead[5] && hasUnavailable[1] && hasUnavailable[2] && hasUnavailable[3] && hasUnavailable[4] && hasUnavailable[5],
                       "M12 Avatar/Title/Battle Log/Trophies/Ranking 五页都有对应标题 + 「离线不可得」边界（不伪造服务器数据）");
                    C(roots != null && roots.Length > 2 ? LabelText(Deep(roots[2], "OfflineProfileHeading")) : null, Loc.T("PlayerProfile/Title"),
                      "M13 Title 页标题 = 官方 PlayerProfile/Title");
                    C(roots != null && roots.Length > 5 ? LabelText(Deep(roots[5], "OfflineProfileHeading")) : null, Loc.T("PlayerProfile/CurrentRank"),
                      "M14 Ranking 页标题 = 官方 PlayerProfile/CurrentRank");
                    pw.Close();
                }

                // 看本盟成员 Bob（Admin）：显示同盟身份；不出现邀请按钮（已在本盟）
                var pwB = SocialProfile.Open(wm, "Bob", "m-bob");
                var psB = SocialProfile.LastOpenedSnapshot;
                Tr(pwB != null && psB != null && psB.IsSameAllianceMember && psB.AllianceName == "Invite Co" && psB.AllianceRoleId == 2 && psB.AllianceRole == Loc.T("SocialMenu/Alliances/Role/Admin"),
                   "M15 本盟成员资料：快照 = 同盟 Invite Co · 官方角色名 Admin");
                if (pwB != null && pwB.PageRoots != null && pwB.PageRoots.Length > 0)
                {
                    string al2 = LabelText(Deep(pwB.PageRoots[0], "OfflineProfileAlliance"));
                    Tr(al2 != null && al2.Contains("Invite Co") && al2.Contains(Loc.T("SocialMenu/Alliances/Role/Admin")), "M16 Profile 页所在联盟行 = Invite Co · 官方管理员角色名（实得：" + al2 + "）");
                    Tr(Child(pwB.PageRoots[0], "InviteToAllianceButton") == null && !psB.ShowInviteButton, "M17 ★ 看本盟成员 ⇒ 不出现邀请按钮（原版「对方不在本盟」不成立）");
                    pwB.Close();
                }

                // 看本机好友 Vesper（非盟员、离线样例）：好友状态 + 样例标记如实显示。
                // 🔶 不依赖宿主是否已播种：若本机好友表里没有这条样例（例如宿主做过 BeginTestIsolation），就临时补一条、测完删掉。
                bool tempFriend = !SocialData.Friends.Exists(f => f != null && f.Id == "offline-sample-vesper");
                if (tempFriend) SocialData.Friends.Add(new SocialData.Friend { Name = "Vesper" + SocialOfflineStore.SampleMark, Id = "offline-sample-vesper", Status = 3, Online = true });
                var pwF = SocialProfile.Open(wm, "Vesper" + SocialOfflineStore.SampleMark, "offline-sample-vesper");
                var psF = SocialProfile.LastOpenedSnapshot;
                Tr(pwF != null && psF != null && psF.IsOfflineSample && psF.HasFriendRecord && psF.FriendStatus == 3 && psF.FriendStatusText.Contains("Connected"),
                   "M18 离线样例好友 Vesper：快照标注 IsOfflineSample、好友状态 Connected（不冒充真人）");
                if (pwF != null && pwF.PageRoots != null && pwF.PageRoots.Length > 0)
                {
                    string fs2 = LabelText(Deep(pwF.PageRoots[0], "OfflineProfileFriendStatus"));
                    string hd = LabelText(Deep(pwF.PageRoots[0], "OfflineProfileHeading"));
                    Tr(fs2 != null && fs2.Contains("Connected") && hd != null && hd.Contains("离线样例"), "M19 ★ Profile 页显示好友状态 Connected 且标题明示「离线样例」");
                    pwF.Close();
                }
                if (tempFriend) SocialData.Friends.RemoveAll(f => f != null && f.Id == "offline-sample-vesper");
                SocialData.ResetAllianceOfflineForTest();
            }

            // ======================================================== 会话447：Duel 模式钮的离线边界（引擎侧口；按钮接线见交付回报）
            MenuCheck.Section(_sink, "N · 挑战弹窗模式钮的离线边界口（ChallengeManager.HandleDuelModePressed）");
            {
                ChallengeManager.ClearDuelAttemptForTest();
                ChallengeManager.Reset();
                bool started = ChallengeManager.HandleDuelModePressed("Skirmish", "Vesper" + SocialOfflineStore.SampleMark, "offline-sample-vesper");
                Tr(!started, "N1 离线点 Skirmish ⇒ 不发起（返回 false，不假装已发邀约）");
                Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelMode == "Skirmish" && ChallengeManager.LastDuelOpponent == "Vesper" + SocialOfflineStore.SampleMark,
                   "N2 记录本次尝试：boundary=offline_no_transport / mode=Skirmish / 真实对手名");
                Tr(ChallengeManager.State == DuelState.Idle, "N3 ★ 状态保持 Idle（不置假的 InviteSent）");
                Tr(ChallengeManager.HandleDuelModePressed("Classic", "Kestrel" + SocialOfflineStore.SampleMark, "offline-sample-kestrel") == false && ChallengeManager.LastDuelMode == "Classic" && ChallengeManager.State == DuelState.Idle,
                   "N4 Classic 同样只给离线边界、状态不变");

                // N5+：经生产入口开挑战弹窗 ⇒ 两模式钮离线可见、可点，点了不再是「只写日志」：给边界提示并记状态
                ChallengeManager.ClearDuelAttemptForTest();
                var duel = ChallengeManager.OpenStartChallengeWindow("DuelTarget", wm, "offline-duel-target-id");
                Tr(duel != null && duel.CurrentState == WindowState.Open && DuelPopupWindow.LastOpened == duel, "N5 `ChallengeManager.OpenStartChallengeWindow` ⇒ 真开 DuelPopupWindow");
                if (duel != null)
                {
                    var bs = Deep(duel.transform, "Button Skirmish"); var bc = Deep(duel.transform, "Button Classic");
                    Tr(bs != null && bc != null && bs.gameObject.activeSelf && bc.gameObject.activeSelf, "N6 ★ 离线适配：两个模式钮都可见（原版不在活动期会整颗隐藏 ⇒ 离线显式放开入口）");
                    // 🆕 会话453（N-08c）：原版两颗 Button Text 各挂 I2.Localize（MainMenu/GameMode/Skirmish|Classic，LocalizeOnAwake=1）；
                    // prefab 的 'Skirmish'/'Continue' 只是 m_text 出厂字面量。复刻运行时文案 = 当前语档词条译文。
                    string skTxt = bs != null ? LabelText(Child(bs, "Button Text")) : null;
                    string clTxt = bc != null ? LabelText(Child(bc, "Button Text")) : null;
                    C(skTxt, Loc.T("MainMenu/GameMode/Skirmish"), "N6b ★ Duel `Button Skirmish/Button Text` = 原版词条 MainMenu/GameMode/Skirmish 当前语档译文（实得 " + (skTxt ?? "<null>") + "）");
                    C(clTxt, Loc.T("MainMenu/GameMode/Classic"), "N6c ★ Duel `Button Classic/Button Text` = 原版词条 MainMenu/GameMode/Classic 当前语档译文，不再是模板字面量 Continue（实得 " + (clTxt ?? "<null>") + "）");
                    Tr(Loc.T("MainMenu/GameMode/Skirmish") != "MainMenu/GameMode/Skirmish" && Loc.T("MainMenu/GameMode/Classic") != "MainMenu/GameMode/Classic"
                       && Loc.T("MainMenu/GameMode/Classic") != "Continue",
                       "N6d （前提）两条词条当前语档有真译文且 Classic ≠ 模板字面量 Continue（防键名退化/英文旧值假绿）");
                    var skWb = bs != null && Child(bs, "Hit") != null ? ButtonOf(Child(bs, "Hit")) : null;
                    var clWb = bc != null && Child(bc, "Hit") != null ? ButtonOf(Child(bc, "Hit")) : null;
                    Tr(skWb != null && skWb.Interactable && !skWb.SoftDisabled, "N7 ★ Skirmish 钮可交互（不再因无活动卡组而灰）");
                    if (skWb != null)
                    {
                        skWb.Click();
                        Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelMode == "Skirmish" && ChallengeManager.LastDuelOpponent == "DuelTarget" && ChallengeManager.State == DuelState.Idle,
                           "N8 ★★ 点 Skirmish ⇒ 走离线边界口（boundary / mode / 真实对手名；State 仍 Idle，不置假的 InviteSent）");
                    }
                    if (clWb != null)
                    {
                        clWb.Click();
                        Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelMode == "Classic" && ChallengeManager.LastDuelOpponent == "DuelTarget" && ChallengeManager.State == DuelState.Idle,
                           "N9 ★★ 点 Classic ⇒ 同样走离线边界口（不再是只打日志）");
                    }
                    Tr(duel.OpponentName == "DuelTarget" && duel.PlayerId == "offline-duel-target-id", "N10 文本/携带 id 仍是真实对手（未改写成调试名）");
                    Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelPlayerId == "offline-duel-target-id",
                       "N10b 会话451：弹窗携带的真实对手 id 一路传到边界口（LastDuelPlayerId=offline-duel-target-id；实得 " + (ChallengeManager.LastDuelPlayerId ?? "<null>") + "）");
                    try { duel.Close(); } catch (Exception) { }
                }

                // 🆕 会话451（N11–N14）：旧 447 是「ChallengeManager 开窗后从外面重绑 WindowButton.onClick」；现在收口进 DuelPopupWindow 本体
                //   （Build 末尾 ApplyOfflineModeButtons + OnMode 自己 CanPlay → HandleDuelModePressed）。⇒ **不经 ChallengeManager 的包装**
                //   直接走 DuelPopupWindow.OpenStartChallengeWindow 也必须自带离线可见/可点/真路由（防有人把窗内改动还原而外面重绑掩盖）。
                ChallengeManager.ClearDuelAttemptForTest();
                ChallengeManager.Reset();
                var duelDirect = DuelPopupWindow.OpenStartChallengeWindow(wm, new DuelPopupWindow.DuelPopUpData("DirectTarget", "direct-id-451"));
                Tr(duelDirect != null && duelDirect.CurrentState == WindowState.Open, "N11 直接 `DuelPopupWindow.OpenStartChallengeWindow`（不经 ChallengeManager 包装）开出同一扇窗");
                if (duelDirect != null)
                {
                    var bs2 = Deep(duelDirect.transform, "Button Skirmish"); var bc2 = Deep(duelDirect.transform, "Button Classic");
                    Tr(bs2 != null && bc2 != null && bs2.gameObject.activeSelf && bc2.gameObject.activeSelf,
                       "N12 ★ 直接开窗也两钮可见（🔶 离线适配在窗自己 `Build→ApplyOfflineModeButtons`，不靠调用方）");
                    var skWb2 = bs2 != null && Child(bs2, "Hit") != null ? ButtonOf(Child(bs2, "Hit")) : null;
                    var clWb2 = bc2 != null && Child(bc2, "Hit") != null ? ButtonOf(Child(bc2, "Hit")) : null;
                    Tr(skWb2 != null && skWb2.Interactable && !skWb2.SoftDisabled && clWb2 != null && clWb2.Interactable && !clWb2.SoftDisabled,
                       "N13 ★ 直接开窗两钮都可交互（不再灰）");
                    if (skWb2 != null)
                    {
                        skWb2.Click();      // 原生 onClick（DuelButton 绑的 () => OnMode("Skirmish")）
                        Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelMode == "Skirmish"
                           && ChallengeManager.LastDuelOpponent == "DirectTarget" && ChallengeManager.LastDuelPlayerId == "direct-id-451" && ChallengeManager.State == DuelState.Idle,
                           "N14 ★★ 原生 onClick ⇒ OnMode ⇒ HandleDuelModePressed：boundary/mode/对手名/真实 id 全对、State 仍 Idle（实得 mode="
                           + (ChallengeManager.LastDuelMode ?? "<null>") + " id=" + (ChallengeManager.LastDuelPlayerId ?? "<null>") + "）");
                    }
                    ChallengeManager.ClearDuelAttemptForTest();
                    if (clWb2 != null)
                    {
                        clWb2.Click();
                        Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.LastDuelMode == "Classic" && ChallengeManager.LastDuelOpponent == "DirectTarget"
                           && ChallengeManager.LastDuelPlayerId == "direct-id-451" && ChallengeManager.State == DuelState.Idle,
                           "N15 ★★ Classic 同理（原生路径：mode=Classic / DirectTarget / direct-id-451）");
                    }
                    try { duelDirect.Close(); } catch (Exception) { }
                }
                ChallengeManager.ClearDuelAttemptForTest();
            }

            // ======================================================== 会话447：AllianceEventScorePanel.RefreshFromLocalAlliance（DraftModeWindow 接线点）
            MenuCheck.Section(_sink, "O · 联盟活动记分面板按本地离线联盟状态绑定（In Alliance / No Alliance；不编分数）");
            {
                var host = new GameObject("A103OfflineHost");
                try
                {
                    SocialData.ResetAllianceOfflineForTest();
                    var panel = AllianceEventScorePanel.Create(host.transform, 0f, 0f);
                    Tr(panel != null, "O0 前提：`AllianceEventScorePanel.Create` 建得出来");
                    if (panel != null)
                    {
                        panel.RefreshFromLocalAlliance();
                        Tr(!panel.IsInAlliance && panel.NoAllianceGo.activeSelf && !panel.InAllianceGo.activeSelf, "O1 未入盟 ⇒ 走原版 No Alliance 支（Join Alliances Button 可见）");
                        Tr(!panel.ViewLeaderboardButton.gameObject.activeSelf && !panel.NoAllianceLeaderboardButton.gameObject.activeSelf, "O2 榜 id 离线无源 ⇒ 原版两颗榜钮都隐藏（SetLeaderboardId(null)）");
                        var sO = new SocialData.AllianceStateDto();
                        var gO = MakeGroup("wf-test-scorepanel", "Score Panel Alli", "score", "English", 0, 77, 0, "Default_Badge", 1, 1766000000000L);
                        gO.Members.Add(MakeMember("local-player", ProfileData.PlayerName, 3, 77, 3, true));
                        sO.Current = gO;
                        SocialData.AllianceInstallStateForTest(sO, persist: false);
                        Tr(panel.IsInAlliance && panel.InAllianceGo.activeSelf && !panel.NoAllianceGo.activeSelf, "O3 ★ 入盟状态变更（AllianceChanged）⇒ 面板自动切到 In Alliance 支");
                        Tr(LabelText(panel.AllianceName) == "Score Panel Alli", "O4 In Alliance 的 `Alliance Name` 来自本地当前联盟快照（实得：" + (LabelText(panel.AllianceName) ?? "<null>") + "）");
                        Tr(!panel.ViewLeaderboardButton.gameObject.activeSelf, "O5 In Alliance 支的榜钮仍隐藏（榜 id 无源不伪造）");
                        Tr(panel.ScoreInfo != null && panel.ScoreInfo.ScoreLabels.Count == 5 && panel.ScoreInfo.ScoreLabels[0] != null && panel.ScoreInfo.ScoreLabels[0].Text == "1256",
                           "O6 活动分数/里程碑离线无源 ⇒ 记分条保持 prefab 出厂占位（不编活动分）");
                        SocialData.AllianceLeave();
                        Tr(!panel.IsInAlliance && panel.NoAllianceGo.activeSelf && !panel.InAllianceGo.activeSelf, "O7 退盟 ⇒ 面板自动回 No Alliance 支");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(host); }
            }

            // ======================================================== 会话447：公开联盟四段排序 · 第 4 键方向回归（实跑 MainMenuScene 抓到）
            MenuCheck.Section(_sink, "P · 公开联盟列表四段排序：第 4 键 memberCount 是 ThenBy 升序（≠ 降序）");
            {
                // 原版真值（ilspy `AlliancesController.cs`：FetchGroupList :474-513 / FetchGroupListFiltered :610-649 / 缓存刷新 :1749-1788）：
                //   ① OrderBy(IsFull) ② ThenByDescending(lastActivity.Date) ③ ThenByDescending(rating) ④ **ThenBy(memberCount) 升序**。
                // 夹具：11 条全部未满、同活跃日(0)、同评分("")，只有成员数 1..11 递增 ⇒ 原版稳定排序 = Open1,Open2,…,Open11（升序）。
                // 446 误按审计正文写成「成员数降序」⇒ 成员多的 Open11 反成第一行，旧 MainMenuScene 播到底只见 Open6..Open1（首尾倒置）。
                var sortSrc = SocialData.OpenAlliances;
                try
                {
                    sortSrc.Clear();
                    for (int i = 1; i <= 11; i++)
                        sortSrc.Add(new SocialData.AllianceListing { Name = "Sort " + i, Region = "Global", Members = i, MemberMax = 20, Rating = "", LastActivityMs = 0 });
                    alloc.Search.RebuildForTest();
                    int y1 = RowY(alloc.Search.transform, "Entry", "Title", "Sort 1");
                    int y2 = RowY(alloc.Search.transform, "Entry", "Title", "Sort 2");
                    int y3 = RowY(alloc.Search.transform, "Entry", "Title", "Sort 3");
                    C(y1, 0, "P1 ★ 同满员/同日/同评分时，成员数最少的 Sort 1（1 人）排第 1 行（原版第四键 ThenBy 升序；旧降序实现此处为 -1/未建）");
                    C(y2, 1, "P2 Sort 2（2 人）排第 2 行（升序）");
                    C(y3, 2, "P3 Sort 3（3 人）排第 3 行（升序；不是 11/10/9 倒置）");
                }
                finally
                {
                    sortSrc.Clear();
                    alloc.Search.RebuildForTest();
                }
            }

            // ======================================================== 会话451：建盟费用（显示 + 扣费机制；离线占位 C1×0 取自假服务器）
            MenuCheck.Section(_sink, "Q · 建盟费用：离线假服务器占位 C1×0 ⇒ 显示官方 MainMenu/Free（不是 1000）；成功按价扣、余额不足拒绝且不改状态");
            {
                int walletStart = 0; bool walletTouched = false;
                try
                {
                    AllianceCreationPrice.ResetForTest();
                    C(AllianceCreationPrice.CurrencyCode, "C1", "Q1 默认离线价格币种 = C1（假服务器 AlliancesConfig.createAlliancePrice.currency 占位）");
                    C(AllianceCreationPrice.CurrencyType, 40, "Q1b 默认币种类型 = 40（GameCurrency.free；假服务器离线 CurrencyConfig 里 C1 的 type）");
                    C(AllianceCreationPrice.Amount, 0, "Q1c 默认数额 = 0（免费；假服务器占位 amount）");
                    Tr(AllianceCreationPrice.IsOfflinePlaceholderInUse && AllianceCreationPrice.IsFreeCurrency, "Q1d 默认处于离线占位态且是免费货币（🔶 非官方原价；官方真实建盟价查不到）");
                    string wantFree = Loc.T("MainMenu/Free");
                    C(AllianceCreationPrice.ButtonText, wantFree, "Q2 ★ 运行期文案：免费货币 ⇒ 官方词条 MainMenu/Free（Free / 免费），不是 prefab 样例 1000（实得 " + AllianceCreationPrice.ButtonText + "）");
                    Tr(AllianceCreationPrice.ButtonText != "1000" && !AllianceCreationPrice.ShowsCurrencyIcon, "Q3 ★ 不再是样例 1000，且免费不显示货币图标（原版 PriceDisplay.SetupFree）");

                    var cvQ = alloc.Search != null ? alloc.Search.CreateAllianceView : null;
                    Tr(cvQ != null, "Q4 前提：Create Alliance View 已随 Search 建出");
                    if (cvQ != null)
                    {
                        var pbQ = Deep(cvQ.transform, "Price Display Button");
                        var txQ = pbQ != null ? Child(pbQ, "text") : null;
                        var icQ = pbQ != null ? Child(pbQ, "icon") : null;
                        C(txQ != null ? LabelText(txQ) : null, wantFree, "Q5 ★ UI `Price Display Button/text` 显示官方 MainMenu/Free（原版 Initialize → createButton.Setup(price) → PriceDisplay.Setup 会重写 prefab 样例）");
                        Tr(icQ != null && !icQ.gameObject.activeSelf, "Q6 ★ UI 上免费货币图标已隐藏（icon 节点 inactive）");
                        // 🆕 会话453（N-08a）：原版 HLG 重排。纯函数断两态几何（模板双件=prefab dump；免费单件=组中心），
                        // 再断建盟页这次构建真的走了免费重排（节点最终世界位置另由 MainMenuScene 的 CheckAtWorld 逐 px 钉住）。
                        string layWhy;
                        Tr(AllianceCreationPriceLayout.SelfCheck(out layWhy),
                           "Q6b ★ 原版 HLG 模型：模板态(icon可见+文本67.06) 复现 dump text 546.75..613.81 / icon 495.15..542.06；免费单件态文字中心=组中心 552.134、宽88左右对称" + (layWhy == null ? "" : " —— 异常：" + layWhy));
                        Tr(AllianceCreationPriceLayout.LastReflowApplied && txQ != null && txQ.GetComponent<Label>() != null,
                           "Q6c ★★ 建盟页构建走过免费态 HLG 重排（icon 隐藏 + FixLayout ⇒ MiddleCenter 单文字居中；LastReflowApplied=" + AllianceCreationPriceLayout.LastReflowApplied
                           + " · 量宽有效=" + AllianceCreationPriceLayout.LastMeasureValid + " · 量得首选宽 " + AllianceCreationPriceLayout.LastMeasuredWidthPx.ToString("F2") + "px · 写回排版框 " + AllianceCreationPriceLayout.LastBoxWidthPx.ToString("F2") + "px）");
                        Tr(AllianceCreationPriceLayout.GroupCenterPx > 552.13f && AllianceCreationPriceLayout.GroupCenterPx < 552.14f
                            && Mathf.Abs(AllianceCreationPriceLayout.IconAdvancePx - 56.295912f) < 0.001f,
                           "Q6d 模型常量来自原版 prefab：组中心 " + AllianceCreationPriceLayout.GroupCenterPx.ToString("F5") + "px（437.553+229.162/2）· 图标推进 46.91326×1.2=" + AllianceCreationPriceLayout.IconAdvancePx.ToString("F6"));
                        var noteQ = Deep(cvQ.transform, "OfflinePriceBoundary");
                        string noteQt = noteQ != null ? LabelText(noteQ) : null;
                        Tr(!string.IsNullOrEmpty(noteQt) && noteQt.Contains("非官方") && noteQt.Contains("假服务器") && noteQt.Contains("C1"),
                           "Q7 价格旁保留 🔶 边界说明（明示离线自设计/非官方、来源假服务器占位 C1×0）：「" + noteQt + "」");
                    }

                    // ---- Q8–Q10：默认占位价（C1 free × 0）建盟成功 ⇒ 走到扣费口但净扣 0，真实钱包不动
                    SocialData.AllianceInstallStateForTest(new SocialData.AllianceStateDto(), persist: true);
                    walletStart = Wallet.Of(Wallet.KeyCrystals); walletTouched = true;
                    int beforeOwned = CurrencyExtensions.GetOwnedCount(GameCurrency.crystals);
                    int charge0 = AllianceCreationPrice.ChargeCount;
                    var rFree = SocialData.AllianceCreateGroup("Fee Free Guild", "free default", "Global", 0);
                    Tr(rFree.Ok && SocialData.AllianceIsMember && SocialData.AllianceName == "Fee Free Guild", "Q8 ★ 默认占位价（C1×0）建盟成功（实得 Ok=" + rFree.Ok + " err=" + (rFree.Error ?? "") + "）");
                    Tr(AllianceCreationPrice.ChargeCount == charge0 + 1 && AllianceCreationPrice.LastChargedAmount == 0,
                       "Q9 ★ 成功建盟走到扣费口一次、记 LastChargedAmount=0（免费；ChargeCount " + charge0 + "→" + AllianceCreationPrice.ChargeCount + "）");
                    C(Wallet.Of(Wallet.KeyCrystals), walletStart, "Q10 ★ 免费建盟不扣水晶钱包（余额与建盟前一致，实得 " + Wallet.Of(Wallet.KeyCrystals) + "）");
                    C(CurrencyExtensions.GetOwnedCount(GameCurrency.crystals), beforeOwned, "Q10b 顶栏/商店同一本账的拥有数也不变（" + beforeOwned + "）");

                    // ---- Q11–Q14：注入非零测试价（🔶 仅自检；C2 水晶 × 150）⇒ 成功建盟真扣 150
                    int wBefore = Wallet.Of(Wallet.KeyCrystals);
                    if (wBefore < 150) { Wallet.Grant(Wallet.KeyCrystals, 150 - wBefore + 50); wBefore = Wallet.Of(Wallet.KeyCrystals); }
                    AllianceCreationPrice.SetPriceForTest("C2", (int)GameCurrency.crystals, 150);
                    Tr(!AllianceCreationPrice.IsOfflinePlaceholderInUse && !AllianceCreationPrice.IsFreeCurrency && AllianceCreationPrice.ButtonText == "150" && AllianceCreationPrice.ShowsCurrencyIcon && AllianceCreationPrice.HasEnoughCurrency(),
                       "Q11 ★ 注入测试价 C2×150 ⇒ 非免费：文案=150、显示图标、余额足够为真（owned=" + wBefore + "）");
                    SocialData.AllianceInstallStateForTest(new SocialData.AllianceStateDto(), persist: true);
                    int charge1 = AllianceCreationPrice.ChargeCount;
                    var rPaid = SocialData.AllianceCreateGroup("Fee Paid Guild", "paid test price", "Global", 0);
                    int wAfter = Wallet.Of(Wallet.KeyCrystals);
                    Tr(rPaid.Ok && SocialData.AllianceName == "Fee Paid Guild", "Q12 ★ 非零测试价建盟成功（实得 Ok=" + rPaid.Ok + " err=" + (rPaid.Error ?? "") + "）");
                    C(wAfter, wBefore - 150, "Q13 ★★ 建盟成功按价格真扣 150 水晶（同一本 Wallet 账：前 " + wBefore + " → 后 " + wAfter + "）");
                    Tr(AllianceCreationPrice.ChargeCount == charge1 + 1 && AllianceCreationPrice.LastChargedAmount == 150, "Q14 扣费口记录 LastChargedAmount=150、调用 +1（实得 " + AllianceCreationPrice.LastChargedAmount + "）");

                    // ---- Q15–Q18：余额不足（测试价 = 当前余额 + 1）⇒ 拒绝建盟、不扣钱、不留半截状态、不进扣费口
                    int bal = wAfter;
                    AllianceCreationPrice.SetPriceForTest("C2", (int)GameCurrency.crystals, bal + 1);
                    Tr(!AllianceCreationPrice.HasEnoughCurrency(), "Q15 前提：测试价 " + (bal + 1) + " > 余额 " + bal + " ⇒ HasEnoughCurrency=false");
                    SocialData.AllianceInstallStateForTest(new SocialData.AllianceStateDto(), persist: true);
                    int charge2 = AllianceCreationPrice.ChargeCount;
                    var rPoor = SocialData.AllianceCreateGroup("Fee Too Expensive", "no money", "Global", 0);
                    Tr(!rPoor.Ok && !string.IsNullOrEmpty(rPoor.Error) && rPoor.Error.Contains("不足"), "Q16 ★ 余额不足建盟被拒并带原因（实得 Ok=" + rPoor.Ok + " err=" + (rPoor.Error ?? "") + "）");
                    int wPoor = Wallet.Of(Wallet.KeyCrystals);
                    C(wPoor, bal, "Q17 ★ 余额不足时一分钱没扣（钱包仍 " + wPoor + "）");
                    Tr(AllianceCreationPrice.ChargeCount == charge2, "Q18 ★ 余额不足在建盟前被挡下：扣费口没被调用（ChargeCount 仍 " + charge2 + "）");
                    var poorMem = SocialData.AllianceSnapshotForTest();
                    Tr(poorMem.Current == null && !SocialData.AllianceIsMember && poorMem.Catalog.Count == 0 && poorMem.Invited.Count == 0,
                       "Q19 ★ 失败不留半截状态：内存里未入盟、Current 为空、目录/邀请不增");
                    SocialData.ReloadAllianceFromDiskForTest();
                    var poorDisk = SocialData.AllianceSnapshotForTest();
                    Tr(poorDisk.Current == null && !SocialData.AllianceIsMember && poorDisk.Catalog.Count == 0,
                       "Q20 ★ 盘上也没有半截新盟（重读后仍未入盟、目录仍空）");
                }
                finally
                {
                    AllianceCreationPrice.ResetForTest();
                    if (walletTouched)
                    {
                        try { int wNow = Wallet.Of(Wallet.KeyCrystals); if (wNow != walletStart) Wallet.Grant(Wallet.KeyCrystals, walletStart - wNow); } catch (Exception) { }
                    }
                    SocialData.ResetAllianceOfflineForTest();
                }
            }

            // ======================================================== 会话451：离线占位奖杯集（假服务器 AlliancesConfig.trophies 投影）+ 原版达成数语义
            MenuCheck.Section(_sink, "R · 联盟奖杯：原版 Default_Trophy（SO）+ 13 条离线占位 Trophy_1..13（🔶 非官方真值）；格数 14 / 达成数 1");
            {
                SocialData.AllianceInstallStateForTest(new SocialData.AllianceStateDto(), persist: false);
                Tr(!AllianceTrophyModel.HasDefs && AllianceTrophyModel.VisibleCountOrMinusOne == -1 && AllianceTrophyModel.AchievedVisibleCount == -1,
                   "R0 未入盟/复位 ⇒ 无定义表：可见数/达成数都 = -1（调用方退回旧计数）");
                var stR = new SocialData.AllianceStateDto();
                var gR = MakeGroup("wf-test-trophies", "Trophy Guild", "trophies", "English", 0, 10, 0, "Default_Badge", 1, 1766000000000L);
                gR.Members.Add(MakeMember("local-player", ProfileData.PlayerName, 3, 10, 3, true));
                stR.Current = gR;
                SocialData.AllianceInstallStateForTest(stR, persist: false);
                var defsR = AllianceTrophyModel.Defs;
                Tr(AllianceTrophyModel.DefaultDefsAutoInstalled && defsR != null && defsR.Length == 14 && AllianceTrophyModel.OfflineDefCount == 14,
                   "R1 ★ 入盟自动装 14 条定义（1 条原版 SO + 13 条离线占位；实得 " + (defsR != null ? defsR.Length : -1) + "）");
                if (defsR != null && defsR.Length == 14)
                {
                    C(defsR[0].Id, AllianceTrophyModel.DefaultTrophyId, "R2 第 1 条仍是 Default_Trophy");
                    Tr(!defsR[0].IsOfflinePlaceholder && defsR[0].IsFeatured, "R2b Default_Trophy 不标离线占位且是 featured（当前组徽章 Default_Trophy）");
                    int[] wantArmy = { 10, 50, 20, 60, 40, 30, 80, 70, 90, 100, 110, 120, 130 };
                    // 🆕 会话453（N-08b）：占位徽记改走各阵营官方 Forge 徽章（AllianceBadge SO 的 cardArmy 实读；id 表 = AllianceBadgeArt.Entries）。
                    // 这是 🔶 自己设计的「占位阵营 → 官方 Forge 徽章图」映射；假服务器现行模板仍是 Default_Badge，官方奖杯奖励表仍查不到。
                    string[] wantBadge = { "UM_Forge_Badge", "BL_Forge_Badge", "GOFF_Forge_Badge", "LEV_Forge_Badge", "SAU_Forge_Badge",
                                           "SH_Forge_Badge", "SOR_Forge_Badge", "TAU_Forge_Badge", "GSC_Forge_Badge", "AM_Forge_Badge",
                                           "DA_Forge_Badge", "EC_Forge_Badge", "SW_Forge_Badge" };
                    bool okIds = true, okTitles = true, okFlags = true, okMile = true, okArmy = true, okBadgeMap = true, okBadgeArt = true, okDesc = true; string bad = "", badBadge = "";
                    var seenBadgeIdsR = new HashSet<string>(); var seenSpritesR = new HashSet<string>();
                    for (int i = 0; i < 13; i++)
                    {
                        var d = defsR[i + 1]; string wantId = "Trophy_" + (i + 1);
                        if (d == null || d.Id != wantId || !d.IsOfflinePlaceholder) { okIds = false; bad += " id#" + (i + 1) + "=" + (d != null ? d.Id : "null"); continue; }
                        string tt = Loc.T(d.TitleTerm) ?? "";
                        if (d.TitleTerm != "SocialMenu/Alliances/Trophy/" + wantId || tt.Length == 0 || tt == d.TitleTerm) { okTitles = false; bad += " title#" + wantId + "=" + tt; }
                        if (d.IsFeatured || !d.KeepPointsOnLeave || d.HideIfNotAchieved || d.DontShowProgress) okFlags = false;
                        if (d.Army != wantArmy[i]) okArmy = false;
                        if (d.RewardBadgeId != wantBadge[i]) { okBadgeMap = false; badBadge += " " + wantId + "→" + (d.RewardBadgeId ?? "<null>") + "(期望" + wantBadge[i] + ")"; }
                        string spriteR;
                        if (!AllianceBadgeArt.TryGetSpriteName(d.RewardBadgeId, out spriteR) || !seenBadgeIdsR.Add(d.RewardBadgeId) || !seenSpritesR.Add(spriteR))
                        { okBadgeArt = false; badBadge += " art#" + wantId + "=" + (spriteR ?? "<无>"); }
                        if (d.DescTerm != AllianceTrophyModel.OfflinePlaceholderDescTerm) okDesc = false;
                        var m = d.MilestoneTargets;
                        if (m == null || m.Length != 3 || m[0] != 10 || m[1] != 25 || m[2] != 50) okMile = false;
                    }
                    Tr(okIds, "R3 ★ 后 13 条 = Trophy_1..Trophy_13 且全部 IsOfflinePlaceholder=true（🔶 照假服务器自设计配置投影，不冒充官方 SO）" + (okIds ? "" : " 异常:" + bad));
                    Tr(okTitles, "R4 13 条标题都走官方 13 语言表实存词条 SocialMenu/Alliances/Trophy/Trophy_1..13（有真实译文，不是自造键）" + (okTitles ? "" : " 异常:" + bad));
                    Tr(okMile && okArmy && okFlags, "R5 ★ 占位数值照假服务器配置：里程碑 [10,25,50] · keepPointsOnLeave=true · hideIfNotAchieved=false · dontShowProgress=false · IsFeatured=false · army 映射 10/50/20/60/40/30/80/70/90/100/110/120/130");
                    Tr(okBadgeMap, "R5b ★★ 占位徽记 = 🔶 自己设计的占位映射：按 army 取该阵营官方 Forge 徽章 id（UM/BL/GOFF/LEV/SAU/SH/SOR/TAU/GSC/AM/DA/EC/SW_Forge_Badge；不是假服务器模板的 Default_Badge，也不声称官方奖杯奖励表）" + (okBadgeMap ? "" : " 异常:" + badBadge));
                    Tr(okBadgeArt && seenBadgeIdsR.Count == 13 && seenSpritesR.Count == 13 && !seenBadgeIdsR.Contains(AllianceBadgeArt.DefaultBadgeId),
                       "R5c ★ 13 个占位奖励徽章 id 互异、全部命中官方 AllianceBadge SO 映射（13 个不同 Sprite）、无一回落 Default_Badge（实得 " + seenBadgeIdsR.Count + " ids / " + seenSpritesR.Count + " sprites）" + (okBadgeArt ? "" : " 异常:" + badBadge));
                    Tr(okDesc, "R6 描述仍借 Default_Trophy 的描述词条（官方 Trophy_N 独立描述查不到；假服务器同款兜底，🔶 非官方）");
                    C(AllianceTrophyModel.VisibleCountOrMinusOne, 14, "R7 ★ 可见定义数（网格格数）= 14：假服务器 14 条 hideIfNotAchieved 全 false");
                    C(AllianceTrophyModel.AchievedVisibleCount, 1, "R8 ★★ 已达成数 = 1：只有 targetValue=0 的 Default_Trophy CurrentTier=1；13 条占位 0 分停 0 档（原版页头计数 = currentTier>0 的枚数）");
                    C(SocialData.AllianceTrophies, 1, "R9 SocialData.AllianceTrophies（达成数投影）仍 = 1");
                    // 页头（H31 已在 H 段断过真实节点）：featured 仍是 Default，不因多了 13 条占位（或换了占位徽记图）而变
                    var feat = defsR[0]; Tr(feat.IsFeatured && AllianceTrophyModel.IsVisible(feat, AllianceTrophyModel.StateOf(feat)), "R10 featured 仍是 Default_Trophy 且可见（占位全 IsFeatured=false ⇒ 页头展示/描边不变）");
                    var t1 = AllianceTrophyModel.Find("Trophy_1"); var s1 = AllianceTrophyModel.StateOf(t1);
                    C(AllianceTrophyModel.CurrentTier(t1, s1), 0, "R11 Trophy_1 在 0 分组分下 = 0 档（不伪造已达成进度）");
                    C(AllianceTrophyModel.TargetMilestone(t1, s1), 10, "R12 Trophy_1 下一档目标 = 10（占位里程碑 [10,25,50] 第一档）");
                    // 档位换算对占位同样成立（阈值两侧换档；证明占位不是死数据）
                    AllianceTrophyModel.SetScoreForTest("Trophy_1", 10); var s1b = AllianceTrophyModel.StateOf(t1);
                    C(AllianceTrophyModel.CurrentTier(t1, s1b), 1, "R13 注分 10 到 Trophy_1 ⇒ 到第 1 档（占位定义走同一档位换算）");
                    C(AllianceTrophyModel.AchievedVisibleCount, 2, "R14 达成数随之 1 → 2（Default + Trophy_1）");
                    // ---- R16–R18（会话453 · N-08b）：占位映射 helper 的两侧 + 详情弹窗展示文案显式标注占位 ----
                    string fbR;
                    bool mapUm = AllianceBadgeArt.TryGetForgeBadgeIdForArmy(10, out fbR) && fbR == "UM_Forge_Badge";
                    bool mapBl = AllianceBadgeArt.TryGetForgeBadgeIdForArmy(50, out fbR) && fbR == "BL_Forge_Badge";
                    bool mapNone = !AllianceBadgeArt.TryGetForgeBadgeIdForArmy(0, out fbR) && !AllianceBadgeArt.TryGetForgeBadgeIdForArmy(-10, out fbR)
                                   && !AllianceBadgeArt.TryGetForgeBadgeIdForArmy(999, out fbR) && fbR == null;
                    int forgeHits = 0; bool onlyForge = true;
                    for (int a = 10; a <= 130; a += 10)
                    {
                        string idA;
                        if (AllianceBadgeArt.TryGetForgeBadgeIdForArmy(a, out idA)) { forgeHits++; if (!idA.EndsWith("_Forge_Badge", StringComparison.Ordinal)) onlyForge = false; }
                    }
                    Tr(mapUm && mapBl && mapNone && forgeHits == 13 && onlyForge,
                       "R16 占位徽章 helper：army10→UM_Forge_Badge（不是 UM_Event_Badge）· army50→BL_Forge_Badge（不是 BL_Event1_Badge）· 13 个 army 全命中 Forge 徽章 · 0/负/未知(999) 返回 false 且不出 id（实得 hits=" + forgeHits + "）");
                    string baseDescR = Loc.T(AllianceTrophyModel.OfflinePlaceholderDescTerm) ?? "";
                    var viewDefR = AllianceMemberTab.BuildTrophyView(defsR[0], AllianceTrophyModel.StateOf(defsR[0]), AllianceTrophyModel.CurrentTier(defsR[0], AllianceTrophyModel.StateOf(defsR[0])));
                    Tr(baseDescR.Length > 0 && viewDefR.Description == baseDescR && !viewDefR.Description.Contains("离线占位"),
                       "R17 官方 Default_Trophy 的详情弹窗描述 = 官方词条原文、**不加**占位声明（实得「" + (viewDefR.Description ?? "<null>") + "」）");
                    bool allNoticeR = true; string noticeR = AllianceTrophyModel.OfflinePlaceholderNotice;
                    for (int i = 1; i < defsR.Length; i++)
                    {
                        var dv = defsR[i]; var sv = AllianceTrophyModel.StateOf(dv);
                        var vv = AllianceMemberTab.BuildTrophyView(dv, sv, AllianceTrophyModel.CurrentTier(dv, sv));
                        if (vv.Description != baseDescR + "\n\n" + noticeR) { allNoticeR = false; bad += " notice#" + dv.Id; }
                    }
                    Tr(allNoticeR && noticeR.Contains("离线占位") && noticeR.Contains("非官方") && noticeR.Contains("Forge"),
                       "R18 ★ 13 条占位奖杯的详情弹窗展示描述 = 借 Default 正文 + 🔶 自拟《离线占位·非官方》声明（明示定义/描述非官方、徽记是按阵营借的官方 Forge 图占位）" + (allNoticeR ? "" : " 异常:" + bad));
                }
                SocialData.ResetAllianceOfflineForTest();
                Tr(!AllianceTrophyModel.HasDefs && AllianceTrophyModel.Find("Trophy_1") == null && AllianceTrophyModel.AchievedVisibleCount == -1,
                   "R15 复位（离盟）撤掉整套自动定义（含 13 条占位及其状态），不残留");
            }

            // ======================================================== 会话451续：BattlePanel 联盟面板供数（AllianceBattlePanelData + 真窗呈现）
            MenuCheck.Section(_sink, "S · BattlePanel 联盟面板供数：真实对手名/显示称号 + 本地权威联盟快照或内置模拟名册 + 模拟个人分；真实在线 P2P 不冒充；同窗复用评分复位");
            {
                GameObject cvS = null; AlliancePanelWindow winS = null;
                try
                {
                    // ---- S1–S4：本地没有任何联盟世界 ⇒ 内置 13 阵营模拟名册兜底 ----
                    SocialData.AllianceInstallStateForTest(new SocialData.AllianceStateDto(), persist: false);
                    var vS1 = AllianceBattlePanelData.Resolve("Bot Vex", false, "Probe Title", "probe_avatar", "Ultramarines", 12345);
                    Tr(vS1.AllianceSimulated && !vS1.OpponentIsOnlinePeer, "S1 离线人机对手 ⇒ AllianceSimulated=true / OpponentIsOnlinePeer=false（🔶 联盟身份是本地模拟，不冒充真账号）");
                    C(vS1.PlayerName, "Bot Vex", "S1b 对手名 = 名牌真实显示名（原样，不改写）");
                    C(vS1.Title, "Probe Title", "S1c 称号 = HUD 同源显示称号（原样传入面板 Title 组）");
                    C(vS1.AvatarArt, "probe_avatar", "S1d 头像 = HUD 同源美术键（原样传入面板）");
                    Tr(vS1.AllianceName == "Dawn Sentinels" && vS1.BadgeId == "UM_Forge_Badge" && vS1.BadgeTier == 2 && vS1.AllianceScore == 1040
                       && vS1.Source == "local_sim_roster:10" && vS1.SourceMembers == 0,
                       "S2 ★ 空本地世界 ⇒ 按对手实际阵营 Ultramarines(army=10) 取内置模拟名册：Dawn Sentinels / UM_Forge_Badge×TIER2 / 联盟分1040 / 来源 local_sim_roster:10（实得 "
                       + vS1.AllianceName + " / " + vS1.BadgeId + "×" + vS1.BadgeTier + " / " + vS1.AllianceScore + " / " + vS1.Source + "）");
                    Tr(vS1.PlayerScore >= AllianceBattlePanelData.SimulatedScoreMin && vS1.PlayerScore <= AllianceBattlePanelData.SimulatedScoreMax,
                       "S3 ★ 个人分 = 🔶 本地确定性模拟 " + AllianceBattlePanelData.SimulatedScoreMin + ".." + AllianceBattlePanelData.SimulatedScoreMax + "（实得 " + vS1.PlayerScore + "；非真实段位）");
                    var vS1b = AllianceBattlePanelData.Resolve("Bot Vex", false, "Probe Title", "probe_avatar", "Ultramarines", 12345);
                    Tr(vS1b.PlayerScore == vS1.PlayerScore && vS1b.AllianceName == vS1.AllianceName && vS1b.BadgeTier == vS1.BadgeTier,
                       "S3b 同 seed/阵营 ⇒ 完全确定性（不碰任何 RNG；同分同联盟）");

                    bool all13 = true; string bad13 = ""; var seenNames = new HashSet<string>();
                    foreach (var e in ArmyIcons.All)
                    {
                        var v = AllianceBattlePanelData.Resolve("Bot", false, null, null, e.Faction, 77);
                        string sprite;
                        bool badgeOk = AllianceBadgeArt.TryGetSpriteName(v.BadgeId, out sprite);
                        if (!v.AllianceSimulated || string.IsNullOrEmpty(v.AllianceName) || !seenNames.Add(v.AllianceName) || !badgeOk
                            || v.BadgeTier < 1 || v.BadgeTier > AllianceTrophyArt.MaxTierFrame || v.AllianceScore <= 0
                            || v.PlayerScore < AllianceBattlePanelData.SimulatedScoreMin || v.PlayerScore > AllianceBattlePanelData.SimulatedScoreMax
                            || v.Source != "local_sim_roster:" + e.Army)
                        { all13 = false; bad13 += " " + e.Faction + "→" + v.AllianceName + "/" + v.BadgeId + "/" + v.Source + "/tier" + v.BadgeTier + "/r" + v.AllianceScore; }
                    }
                    Tr(all13 && seenNames.Count == 13, "S4 ★ 13 个阵营都出得了内置模拟联盟身份：名字 13 个互异、徽章 id 全是 AllianceBadgeArt 真有的 Forge 徽章、档位 1..4、联盟分>0、个人分在 1..120、按阵营各自入册" + (all13 ? "" : " 异常:" + bad13));
                    var vUnknown = AllianceBattlePanelData.Resolve("Bot Unknown", false, null, null, "NotARealFaction", 9);
                    Tr(vUnknown.AllianceSimulated && !string.IsNullOrEmpty(vUnknown.AllianceName) && vUnknown.Source.StartsWith(AllianceBattlePanelData.SourceLocalRosterPrefix) && vUnknown.AllianceScore > 0,
                       "S4b 未知/空阵营名 ⇒ 按 seed 确定性落到名册内一个阵营（不崩、不空态；来源 " + vUnknown.Source + "）");

                    // ---- S5–S7：本地权威快照 A（玩家自己的当前联盟 = Dawn Sentinels[UM]；目录有 Obsidian Fleet[BL]） ----
                    var stS = new SocialData.AllianceStateDto();
                    var ownS = MakeGroup("wf-s-own-dawn", "Dawn Sentinels", "my own local alliance", "English", 0, 777, 0, "UM_Forge_Badge", 2, 1766000000000L);
                    ownS.Members.Add(MakeMember("local-player", ProfileData.PlayerName, 3, 777, 3, true));
                    ownS.Members.Add(MakeMember("wf-s-own-dawn-m2", "Brother Probe", 0, 500, 3, false));
                    stS.Current = ownS;
                    var blS = MakeGroup("wf-s-obsidian", "Obsidian Fleet", "local catalog BL group", "English", 0, 1333, 0, "BL_Forge_Badge", 3, 1766000000000L);
                    blS.Members.Add(MakeMember("wf-s-obsidian-m1", "Warsmith Probe", 3, 1333, 3, false));
                    blS.Members.Add(MakeMember("wf-s-obsidian-m2", "Legionary Probe", 0, 900, 3, false));
                    blS.Members.Add(MakeMember("wf-s-obsidian-m3", "Legionary Probe II", 0, 800, 2, false));
                    stS.Catalog.Add(blS);
                    SocialData.AllianceInstallStateForTest(stS, persist: false);
                    Tr(SocialData.AllianceLoaded && SocialData.AllianceIsMember && SocialData.AllianceName == "Dawn Sentinels",
                       "S5 前提：本地权威快照已装入（玩家在 Dawn Sentinels，目录有 Obsidian Fleet）");
                    var vOwnUm = AllianceBattlePanelData.Resolve("Bot UM", false, "", null, "Ultramarines", 5);
                    Tr(vOwnUm.AllianceName != "Dawn Sentinels" && vOwnUm.AllianceName == "Ultramar Vanguard" && vOwnUm.Source == "local_sim_roster:10"
                       && vOwnUm.BadgeId == "UM_Forge_Badge" && vOwnUm.AllianceScore == 1040,
                       "S6 ★★ 玩家自己的当前联盟（Dawn Sentinels · UM · 成员含 IsPlayer）被排除：不把对手算进我的盟；内置名册撞上我的盟名时换同阵营备用名 Ultramar Vanguard（实得 "
                       + vOwnUm.AllianceName + " / " + vOwnUm.Source + "）");
                    var vBl = AllianceBattlePanelData.Resolve("Bot BL", false, "HUD Title", "bl_avatar", "BlackLegion", 5);
                    Tr(vBl.Source == "local_snapshot:wf-s-obsidian" && vBl.AllianceName == "Obsidian Fleet" && vBl.AllianceScore == 1333
                       && vBl.BadgeId == "BL_Forge_Badge" && vBl.BadgeTier == 3 && vBl.SourceMembers == 3,
                       "S7 ★★ 本地权威快照里有同阵营（BlackLegion→BL_Forge_Badge）的目录组 ⇒ 优先用它（Obsidian Fleet / 1333 / BL_Forge_Badge×TIER3 / 成员 3，与联盟页同一份数据；实得 "
                       + vBl.AllianceName + " / " + vBl.AllianceScore + " / " + vBl.BadgeId + "×" + vBl.BadgeTier + " / members=" + vBl.SourceMembers + " / " + vBl.Source + "）");
                    var vSor = AllianceBattlePanelData.Resolve("Bot SOR", false, "", null, "Sororitas", 5);
                    Tr(vSor.Source == "local_sim_roster:80" && vSor.AllianceName == "Iron Tide" && vSor.AllianceScore == 820 && vSor.BadgeId == "SOR_Forge_Badge" && vSor.BadgeTier == 2,
                       "S8 本地快照里没有可用的 Sororitas 组 ⇒ 回落内置模拟名册 Iron Tide / 820 / SOR_Forge_Badge×TIER2（实得 " + vSor.AllianceName + " / " + vSor.Source + "）");

                    // ---- S9–S16：本地权威快照 B（玩家自己的盟不是 UM；目录有 UM 组 Ultramar Shieldhost）⇒ 用该快照组喂真窗 AlliancePanelWindow.Open ----
                    var stB = new SocialData.AllianceStateDto();
                    var ownB = MakeGroup("wf-s-own-other", "My Own Cadre", "my own", "Global", 0, 400, 0, "Default_Badge", 1, 1766000000000L);
                    ownB.Members.Add(MakeMember("local-player", ProfileData.PlayerName, 3, 400, 3, true));
                    stB.Current = ownB;
                    var umB = MakeGroup("wf-s-um-shield", "Ultramar Shieldhost", "local catalog UM group", "English", 0, 1212, 0, "UM_Forge_Badge", 2, 1766000000000L);
                    umB.Members.Add(MakeMember("wf-s-um-shield-m1", "Captain Probe", 3, 1212, 3, false));
                    umB.Members.Add(MakeMember("wf-s-um-shield-m2", "Sergeant Probe", 2, 900, 3, false));
                    umB.Members.Add(MakeMember("wf-s-um-shield-m3", "Brother Probe", 0, 700, 1, false));
                    stB.Catalog.Add(umB);
                    SocialData.AllianceInstallStateForTest(stB, persist: false);
                    var vUm = AllianceBattlePanelData.Resolve("Brother Target", false, "HUD Title", "um_avatar", "Ultramarines", 5);
                    Tr(vUm.Source == "local_snapshot:wf-s-um-shield" && vUm.AllianceName == "Ultramar Shieldhost" && vUm.AllianceScore == 1212
                       && vUm.BadgeId == "UM_Forge_Badge" && vUm.BadgeTier == 2 && vUm.SourceMembers == 3,
                       "S9 ★★ 目录里有 UM 组 ⇒ 取本地权威快照：Ultramar Shieldhost / 1212 / UM_Forge_Badge×TIER2 / 成员 3（实得 " + vUm.AllianceName + " / " + vUm.AllianceScore + " / " + vUm.Source + " members=" + vUm.SourceMembers + "）");

                    cvS = new GameObject("[Social451] AlliancePanel Canvas", typeof(Canvas));
                    var cvComp = cvS.GetComponent<Canvas>(); cvComp.renderMode = RenderMode.ScreenSpaceOverlay;
                    var hostS = new GameObject("[Social451] AlliancePanel Host", typeof(RectTransform));
                    hostS.transform.SetParent(cvS.transform, false);
                    var hostRtS = (RectTransform)hostS.transform;
                    hostRtS.anchorMin = Vector2.zero; hostRtS.anchorMax = Vector2.one; hostRtS.offsetMin = Vector2.zero; hostRtS.offsetMax = Vector2.zero;
                    winS = AlliancePanelWindow.Create(hostRtS, "Alliance Panel", hostRtS);
                    Tr(winS != null, "S10 前提：`AlliancePanelWindow` 在临时 Canvas 下建得出来（画布档）");
                    if (winS != null)
                    {
                        winS.Open(vUm.PlayerName, vUm.Title, vUm.AllianceName, vUm.BadgeId, vUm.BadgeTier, vUm.PlayerScore, vUm.AllianceScore, vUm.AvatarArt, vUm.AvatarBorderArt);
                        C(winS.NameLabel != null ? winS.NameLabel.Text : null, "Brother Target", "S11 ★ 面板 `Name Text` = 对手真实显示名");
                        Tr(winS.TitleHolderNode != null && winS.TitleHolderNode.gameObject.activeSelf && winS.TitleLabel != null && winS.TitleLabel.Text == "HUD Title",
                           "S12 ★ 面板 `TitleHolder` 开、`Title Text` = HUD 同源称号（实得开=" + (winS.TitleHolderNode != null && winS.TitleHolderNode.gameObject.activeSelf) + " 文本=" + (winS.TitleLabel != null ? winS.TitleLabel.Text : "<null>") + "）");
                        Tr(winS.AllianceGroupNode != null && winS.AllianceGroupNode.gameObject.activeSelf && winS.NotInAllianceNode != null && !winS.NotInAllianceNode.gameObject.activeSelf,
                           "S13 ★★ 有联盟支：`Alliance` 组开、`NotInAnAlliance` 空态行关（面板不再恒为空态）");
                        C(winS.AllianceNameLabel != null ? winS.AllianceNameLabel.Text : null, "Ultramar Shieldhost", "S14 ★ `Alliance Name` = 所选本地权威快照组的名字");
                        C(winS.PlayerRatingLabel != null ? winS.PlayerRatingLabel.Text : null, vUm.PlayerScore.ToString(), "S15 ★ `Player Rating Display` 的 value = 模拟个人分（" + vUm.PlayerScore + "）");
                        C(winS.AllianceRatingLabel != null ? winS.AllianceRatingLabel.Text : null, "1212", "S16 ★ `Alliance Rating Display` 的 value = 本地权威快照组的 Rating 1212");
                        var expBadgeTex = AllianceBadgeArt.Get(vUm.BadgeId);
                        C(winS.AllyBadgeArtName, expBadgeTex != null ? expBadgeTex.name : null, "S17 ★ 面板徽章图 = UM_Forge_Badge 实际贴图（AllianceBadgeArt 真图，不是默认占位）");
                        var expFrameTex = AllianceTrophyArt.GetTierFrame(vUm.BadgeTier);
                        C(winS.AllyBadgeFrameArtName, expFrameTex != null ? expFrameTex.name : null, "S18 ★ 面板档位框 = TIER2 实际贴图（AllianceTrophyArt，与联盟分/档位同源）");

                        // ---- S19–S21：真实在线 P2P 对端（无跨端社交字段）⇒ 不模拟真人；同窗复用时两格评级要复位为空态串 ----
                        var vOnline = AllianceBattlePanelData.Resolve("RealPeer", true, "Peer Title", "peer_avatar", "Ultramarines", 12345);
                        Tr(vOnline.OpponentIsOnlinePeer && !vOnline.AllianceSimulated, "S19 真实在线 P2P 对端 ⇒ OpponentIsOnlinePeer=true / AllianceSimulated=false");
                        Tr(vOnline.PlayerName == "RealPeer" && vOnline.Title == "Peer Title" && vOnline.AvatarArt == "peer_avatar"
                           && string.IsNullOrEmpty(vOnline.AllianceName) && string.IsNullOrEmpty(vOnline.BadgeId) && vOnline.BadgeTier == 0
                           && vOnline.PlayerScore == -1 && vOnline.AllianceScore == -1 && vOnline.Source == AllianceBattlePanelData.SourceOnlineNoPayload,
                           "S20 ★ 在线真名/显示称号/头像保留；联盟名空 / 徽章空 / 档 0 / 两分 -1 / 来源 online_p2p_no_social_payload（不拿模拟联盟冒充真人）");
                        winS.Open(vOnline.PlayerName, vOnline.Title, vOnline.AllianceName, vOnline.BadgeId, vOnline.BadgeTier, vOnline.PlayerScore, vOnline.AllianceScore, vOnline.AvatarArt, vOnline.AvatarBorderArt);
                        C(winS.NameLabel != null ? winS.NameLabel.Text : null, "RealPeer", "S21 复用同一面板开在线对端：名字换成 RealPeer");
                        Tr(winS.NotInAllianceNode != null && winS.NotInAllianceNode.gameObject.activeSelf && winS.AllianceGroupNode != null && !winS.AllianceGroupNode.gameObject.activeSelf,
                           "S22 ★ 在线对端无联盟资料 ⇒ 原版 `NotInAnAlliance` 空态（不显示上一位人机对手的模拟联盟）");
                        Tr(winS.PlayerRatingLabel != null && winS.PlayerRatingLabel.Text == AlliancePanelWindow.PlayerRateEmpty
                           && winS.AllianceRatingLabel != null && winS.AllianceRatingLabel.Text == AlliancePanelWindow.AllianceRateEmpty,
                           "S23 ★★ 同窗从带分人机对手再开到 -1 在线对端：两格评级复位为原版空态串（实得「" + (winS.PlayerRatingLabel != null ? winS.PlayerRatingLabel.Text : "<null>") + "」/「" + (winS.AllianceRatingLabel != null ? winS.AllianceRatingLabel.Text : "<null>") + "」，不残留 1212/模拟分）");
                        // 再开回人机对手（同一窗）⇒ 分数/联盟重新写回（复位是双向的）
                        winS.Open(vUm.PlayerName, "", vUm.AllianceName, vUm.BadgeId, vUm.BadgeTier, vUm.PlayerScore, vUm.AllianceScore, null, null);
                        Tr(winS.NotInAllianceNode != null && !winS.NotInAllianceNode.gameObject.activeSelf && winS.AllianceGroupNode != null && winS.AllianceGroupNode.gameObject.activeSelf
                           && winS.PlayerRatingLabel.Text == vUm.PlayerScore.ToString() && winS.AllianceRatingLabel.Text == "1212",
                           "S24 ★ 再开回人机对手：有联盟支/两格评级重新写回；空称号 ⇒ TitleHolder 由原版按空隐藏（开=" + (winS.TitleHolderNode != null && winS.TitleHolderNode.gameObject.activeSelf) + "）");
                        Tr(winS.TitleHolderNode != null && !winS.TitleHolderNode.gameObject.activeSelf, "S25 空称号 ⇒ TitleHolder 关（原版按称号空不空分叉）");
                    }
                }
                finally
                {
                    try { if (winS != null) UnityEngine.Object.DestroyImmediate(winS.gameObject); } catch (Exception) { }
                    try { if (cvS != null) UnityEngine.Object.DestroyImmediate(cvS); } catch (Exception) { }
                    try { SocialData.ResetAllianceOfflineForTest(); } catch (Exception) { }
                }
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

    /// <summary>官方联盟系统事件模板的期望串（= `SocialData.Text` 对 Join/Leave/KickPlayer/Promoted/Demoted 的同一套占位符替换：
    /// 模板里是 `{playerName}` / `{targetPlayer}` / `{locData}` **命名占位符**，不是 `string.Format` 的 `{0}`）。
    /// 会话447：旧断言把官方模板直接丢给 `string.Format(template, selfName)` ⇒ 实跑在 C27 抛 FormatException 把整段打断；
    /// 这里独立按官方原文替换算期望，仍与产品 `SocialData.Text` 对拍（不是拿被测输出当期望）。</summary>
    static string AllianceEventText(string termKey, string actor, string target, string roleText)
    {
        string t = Loc.T(termKey) ?? "";
        if (actor != null) t = t.Replace("{playerName}", actor);
        if (target != null) t = t.Replace("{targetPlayer}", target);
        if (roleText != null) t = t.Replace("{locData}", roleText);
        return t;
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
