// SocialProbeMap.cs — 会话446 分域施工 · 社交域（好友 / 聊天 / 联盟 / 挑战弹窗）的复刻侧语义键注册
//
// 定位：只读量具的「键表」。把复刻外壳里真实存在的节点注册到通用底座
//       RuntimeProbeRegistry（Core/ShellRuntimeProbe.cs），供 snapshot / watch 直接用
//       social.* 逻辑键取样；不改产品行为、不建对象、不调产品写口、不读任何业务状态。
//
// 启用：[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] 幂等注册；也可由自检显式调 RegisterAll()。
//       注册的只是字典里的委托（417 条），不解析节点；只有快照真正请求某个键时才走 resolver。
//       resolver 延迟到当帧去找当前活着的窗口/行；找不到（未打开 / 该分支未构建 / 0 行 / 已销毁）返回 null
//       ⇒ 通用底座按 unresolved / registry_null 记录，不猜、不建节点。resolver 内部异常一律吞成 null。
//
// 两类键：
//   ① 单节点键（如 social.friends.search.add_btn.icon）→ 一个 Transform（GameObject 上的 Label / ImageQuad /
//      Nine 根 / WindowButton 宿主等由通用探针按组件类型采；返回 Transform 是为了让该 GO 的全部可视组件进节点）。
//   ② 行族键（如 social.friends.row.name / social.chat.row.message）→ Component[]：按当前 UI 顺序返回「每一行」
//      里的同名节点；通用探针为每个 GO 发 key、key#1、key#2 …（与查询同名多条的 UniqueKey 规则一致）。
//      行族在 0 行时返回 null ⇒ registry_null；行数变化会直接反映为节点数变化。
//
// 键名只覆盖「查过源码确实会建的节点」（Shell/SocialWindow.cs、AlliancesTab.cs、AllianceSearchTab.cs、
// AllianceMemberTab.cs、FriendsTab.cs、ChatPanel.cs、DuelPopupWindow.cs、AllianceMemberOptionsPopup.cs、
// PopUpGameWindow.cs、MainMenuRuntime.cs）。取不到的资源（CardArt 缺图）会让对应九宫格/图片节点缺席，
// 这是产品资源层的事，探针不补建。纯逻辑态（好友/禁言/徽章计数/窗口栈/弹窗标志…）走 SocialRuntimeStateProbe。

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CardPresentation
{
    public static class SocialProbeMap
    {
        public const string Version = "social-probe-map/1";
        /// <summary>RegisterAll 预期注册的键数（与 Register* 的 Add/Many 调用数逐组相加：26+102+90+38+74+23+38+26）。</summary>
        public const int ExpectedKeyCount = 417;

        static readonly object Gate = new object();
        static bool _registered;
        static int _added;

        /// <summary>本适配器已注册的键数（不含其他域写入 RuntimeProbeRegistry 的键）。</summary>
        public static int RegisteredCount { get { lock (Gate) return _added; } }

        /// <summary>运行期自动注册（PlayerBuild 启动后一次；Editor Play 每次启动一次；编辑模式批处理不触发）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoRegister()
        {
            try { RegisterAll(); } catch { /* 探针注册绝不影响启动 */ }
        }

        /// <summary>幂等注册全部社交语义键；返回本适配器注册的键数。多次调用不会重复添加。</summary>
        public static int RegisterAll()
        {
            lock (Gate)
            {
                if (_registered) return _added;
                int n = 0;
                try
                {
                    RegisterWindow(ref n);
                    RegisterAllianceSearch(ref n);
                    RegisterAllianceMember(ref n);
                    RegisterFriends(ref n);
                    RegisterChat(ref n);
                    RegisterDuel(ref n);
                    RegisterMemberOptions(ref n);
                    RegisterPopups(ref n);
                }
                finally { _added = n; _registered = true; }
                return n;
            }
        }

        // ============================================================ 注册小工具

        static void Add(string key, Func<Transform> resolver, ref int n)
        {
            if (resolver == null) return;
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component>)(() =>
            {
                try { return resolver(); } catch { return null; }
            }));
            n++;
        }

        static void Many(string key, Func<Component[]> resolver, ref int n)
        {
            if (resolver == null) return;
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try { return resolver(); } catch { return null; }
            }));
            n++;
        }

        /// <summary>在 root 下按「逐级精确子名」找节点（不用 Transform.Find，避免名字里带 '/' 的节点被当路径）。</summary>
        static Transform At(Transform root, params string[] path)
        {
            Transform cur = root;
            for (int i = 0; i < path.Length && cur != null; i++) cur = Child(cur, path[i]);
            return cur;
        }

        static Transform Child(Transform parent, string name)
        {
            if (parent == null || string.IsNullOrEmpty(name)) return null;
            int n = parent.childCount;
            for (int i = 0; i < n; i++)
            {
                Transform c = parent.GetChild(i);
                if (c != null && c.name == name) return c;
            }
            return null;
        }

        static void Walk(Transform t, List<Transform> outp)
        {
            if (t == null) return;
            int n = t.childCount;
            for (int i = 0; i < n; i++)
            {
                Transform c = t.GetChild(i);
                if (c == null) continue;
                outp.Add(c);
                Walk(c, outp);
            }
        }

        static Transform[] Children(Transform parent, string name)
        {
            if (parent == null) return null;
            var list = new List<Transform>();
            int n = parent.childCount;
            for (int i = 0; i < n; i++)
            {
                Transform c = parent.GetChild(i);
                if (c != null && c.name == name) list.Add(c);
            }
            return list.ToArray();
        }

        static Transform FirstDesc(Transform root, string name)
        {
            if (root == null) return null;
            var all = new List<Transform>();
            Walk(root, all);
            for (int i = 0; i < all.Count; i++) if (all[i].name == name) return all[i];
            return null;
        }

        static Component[] DescNamed(Transform root, string name)
        {
            if (root == null) return null;
            var all = new List<Transform>();
            Walk(root, all);
            var hit = new List<Component>();
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].name == name) hit.Add(all[i]);
            return hit.Count == 0 ? null : hit.ToArray();
        }

        /// <summary>对每个 row 取同一个相对子路径，按 row 顺序返回（跳过该行缺失的节点）。</summary>
        static Component[] PerRow(Transform[] rows, params string[] sub)
        {
            if (rows == null || rows.Length == 0) return null;
            var hit = new List<Component>();
            for (int i = 0; i < rows.Length; i++)
            {
                var t = At(rows[i], sub);
                if (t != null) hit.Add(t);
            }
            return hit.Count == 0 ? null : hit.ToArray();
        }

        // ============================================================ 根解析（只读；只碰当前活着的实例）

        static Transform SocialRoot()
        {
            var w = SocialWindow.LastOpened;
            return w != null ? w.transform : null;
        }

        static Transform SearchRoot()
        {
            return At(SocialRoot(), "Content Area", "Tabs", "Alliances Tab", "AllianceNotMemberVariant");
        }

        static Transform MemberRoot()
        {
            return At(SocialRoot(), "Content Area", "Tabs", "Alliances Tab", "AllianceMemberVariant");
        }

        static Transform FriendsRoot()
        {
            return At(SocialRoot(), "Content Area", "Tabs", "Friends Tab");
        }

        static Transform ChatRoot()
        {
            var w = ChatPanel.LastOpened;
            return w != null ? w.transform : null;
        }

        static Transform DuelRoot()
        {
            var w = DuelPopupWindow.LastOpened;
            return w != null ? w.transform : null;
        }

        static Transform MemberOptionsRoot()
        {
            var w = AllianceMemberOptionsPopup.LastOpened;
            return w != null ? w.transform : null;
        }

        static Transform MainMenuRoot()
        {
            var m = MainMenuRuntime.InstanceOrFind();
            return m != null ? m.transform : null;
        }

        /// <summary>
        /// 主菜单右上 ChatPreview：MainMenuRuntime.BuildChatPreview(safeH) 挂在壳的 SafeAreaOnlyHorizontal 下（不等于 MainMenuRuntime.transform），
        /// 所以按实例私有字段 _chatPreview 直接取它（只读字段，不调用任何方法）；字段还没建 ⇒ null。
        /// </summary>
        static Transform MainMenuPreviewRoot()
        {
            try
            {
                var m = MainMenuRuntime.InstanceOrFind();
                if (m == null) return null;
                var fi = typeof(MainMenuRuntime).GetField("_chatPreview", BindingFlags.Instance | BindingFlags.NonPublic);
                if (fi == null) return null;
                return fi.GetValue(m) as Transform;
            }
            catch { return null; }
        }

        /// <summary>当前仍开着（activeInHierarchy 且 CurrentState == Open）的消息弹窗；twoButtons 区分两钮确认框 / 单钮提示。</summary>
        static PopUpGameWindow ActivePopup(bool twoButtons)
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    for (int i = wm.openWindows.Count - 1; i >= 0; i--)
                    {
                        var p = wm.openWindows[i] as PopUpGameWindow;
                        if (p == null || p.TwoButtons != twoButtons) continue;
                        if (p.gameObject.activeInHierarchy && p.CurrentState == WindowState.Open) return p;
                    }
                }
            }
            catch { }
            try
            {
                var arr = UnityEngine.Object.FindObjectsByType<PopUpGameWindow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (arr != null)
                {
                    for (int i = arr.Length - 1; i >= 0; i--)
                    {
                        var p = arr[i];
                        if (p != null && p.gameObject.activeInHierarchy && p.TwoButtons == twoButtons && p.CurrentState == WindowState.Open) return p;
                    }
                }
            }
            catch { }
            return null;
        }

        static Transform ConfirmPopRoot() { var p = ActivePopup(true); return p != null ? p.transform : null; }
        static Transform MessagePopRoot() { var p = ActivePopup(false); return p != null ? p.transform : null; }

        // ============================================================ A · SocialWindow 壳 + 两页签

        static void RegisterWindow(ref int n)
        {
            Func<Transform> root = SocialRoot;

            Add("social.window.root", () => root(), ref n);
            Add("social.window.content_area", () => At(root(), "Content Area"), ref n);
            Add("social.window.tab_buttons", () => At(root(), "Content Area", "Tab Buttons"), ref n);
            Add("social.window.tabs_holder", () => At(root(), "Content Area", "Tabs"), ref n);
            Add("social.window.page.alliances", () => At(root(), "Content Area", "Tabs", "Alliances Tab"), ref n);
            Add("social.window.page.friends", () => At(root(), "Content Area", "Tabs", "Friends Tab"), ref n);

            // 左栏两颗页签（GameObject 名 SocialTabButton_0/1；子节点由 MainMenuSubmenuWindow.BuildTabButton 建）
            string[][] tabs = { new[] { "alliances", "SocialTabButton_0" }, new[] { "friends", "SocialTabButton_1" } };
            string[] parts = { "Highlight", "Icon", "Text Background", "Text", "Badge Highlight", "Hit" };
            string[] suffix = { "highlight", "icon", "text_bg", "text", "badge", "hit" };
            for (int t = 0; t < tabs.Length; t++)
            {
                string k = "social.window.tab." + tabs[t][0];
                string node = tabs[t][1];
                Add(k + ".btn", () => At(root(), "Content Area", "Tab Buttons", "Buttons", node), ref n);
                for (int p = 0; p < parts.Length; p++)
                {
                    string part = parts[p];
                    Add(k + "." + suffix[p], () => At(root(), "Content Area", "Tab Buttons", "Buttons", node, part), ref n);
                }
            }

            // 主菜单右上 ChatPreview（MainMenuRuntime.BuildChatPreview：Container(ImageQuad, Filled) / 两行 Label / Button 图标 / ChatHit）
            Func<Transform> mm = MainMenuPreviewRoot;
            Add("social.mainmenu.chatpreview.root", () => mm(), ref n);
            Add("social.mainmenu.chatpreview.container", () => At(mm(), "Container"), ref n);
            Add("social.mainmenu.chatpreview.row0", () => At(mm(), "Message Preview"), ref n);
            Add("social.mainmenu.chatpreview.row1", () => At(mm(), "Message Preview (1)"), ref n);
            Add("social.mainmenu.chatpreview.icon", () => At(mm(), "Button"), ref n);
            Add("social.mainmenu.chatpreview.hit", () => At(mm(), "ChatHit"), ref n);
        }

        // ============================================================ B · Alliances 未入盟：Join/Create、邀请、开放目录、搜索、详情

        static void RegisterAllianceSearch(ref int n)
        {
            Func<Transform> root = SearchRoot;

            // ---- 头部两钮 + 列表壳
            Add("social.alliances.search.root", () => root(), ref n);
            Add("social.alliances.header", () => At(root(), "Alliance Header Buttons"), ref n);
            Add("social.alliances.header.join_tab.btn", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Search"), ref n);
            Add("social.alliances.header.join_tab.image", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Search", "Image"), ref n);
            Add("social.alliances.header.join_tab.text", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Search", "Button Text"), ref n);
            Add("social.alliances.header.create_tab.btn", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Create"), ref n);
            Add("social.alliances.header.create_tab.image", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Create", "Image"), ref n);
            Add("social.alliances.header.create_tab.text", () => At(root(), "Alliance Header Buttons", "Generic Tab UI Button Create", "Button Text"), ref n);
            Add("social.alliances.header.join_hit", () => At(root(), "Alliance Header Buttons", "JoinHit"), ref n);
            Add("social.alliances.header.create_hit", () => At(root(), "Alliance Header Buttons", "CreateHit"), ref n);
            Add("social.alliances.list_view", () => At(root(), "List View"), ref n);

            // ---- 搜索框 + 搜索钮（List View 下）
            Add("social.alliances.search.field", () => At(root(), "List View", "Search Field"), ref n);
            Add("social.alliances.search.bg", () => At(root(), "List View", "Search Field", "Background"), ref n);
            Add("social.alliances.search.placeholder", () => At(root(), "List View", "Search Field", "Text Area", "Placeholder"), ref n);
            Add("social.alliances.search.text", () => At(root(), "List View", "Search Field", "Text Area", "Text"), ref n);
            Add("social.alliances.search.hit", () => At(root(), "List View", "Search Field", "SearchHit"), ref n);
            Add("social.alliances.search.go_btn", () => At(root(), "List View", "Generic Round Button Variant"), ref n);
            Add("social.alliances.search.go_bg", () => At(root(), "List View", "Generic Round Button Variant", "Bg"), ref n);
            Add("social.alliances.search.go_icon", () => At(root(), "List View", "Generic Round Button Variant", "Image"), ref n);
            Add("social.alliances.search.go_hit", () => At(root(), "List View", "Generic Round Button Variant", "GoHit"), ref n);

            // ---- 列表区：Invitations + Open Alliances
            Add("social.alliances.list_area", () => At(root(), "List View", "List Area"), ref n);
            Add("social.alliances.invitations", () => At(root(), "List View", "List Area", "Invitations"), ref n);
            Add("social.alliances.invitations.title", () => At(root(), "List View", "List Area", "Invitations", "Title"), ref n);
            Add("social.alliances.invitations.list", () => At(root(), "List View", "List Area", "Invitations", "List"), ref n);
            Add("social.alliances.open", () => At(root(), "List View", "List Area", "Open Alliances"), ref n);
            Add("social.alliances.open.title", () => At(root(), "List View", "List Area", "Open Alliances", "Title"), ref n);
            Add("social.alliances.open.viewport", () => At(root(), "List View", "List Area", "Open Alliances", "Viewport"), ref n);
            Add("social.alliances.open.list", () => At(root(), "List View", "List Area", "Open Alliances", "Viewport", "List"), ref n);

            // ---- 邀请行（AllianceSearchTab.BuildInvitationRow：root "Invitation List Entry"）
            Func<Transform> invList = () => At(root(), "List View", "List Area", "Invitations", "List");
            Func<Transform[]> invRows = () => Children(invList(), "Invitation List Entry");
            Many("social.alliances.invitations.row.root", () => { var r = invRows(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.alliances.invitations.row.bg", () => PerRow(invRows(), "background"), ref n);
            Many("social.alliances.invitations.row.badge_drawer", () => PerRow(invRows(), "BadgeDrawer"), ref n);
            Many("social.alliances.invitations.row.name", () => PerRow(invRows(), "Title"), ref n);
            Many("social.alliances.invitations.row.region", () => PerRow(invRows(), "Region"), ref n);
            Many("social.alliances.invitations.row.members_header", () => PerRow(invRows(), "Members Header"), ref n);
            Many("social.alliances.invitations.row.member_count", () => PerRow(invRows(), "Member Count"), ref n);
            Many("social.alliances.invitations.row.ranking_header", () => PerRow(invRows(), "Ranking Header"), ref n);
            Many("social.alliances.invitations.row.ranking_icon", () => PerRow(invRows(), "Icon"), ref n);
            Many("social.alliances.invitations.row.ranking_value", () => PerRow(invRows(), "Ranking Value"), ref n);
            Many("social.alliances.invitations.row.join_btn", () => PerRow(invRows(), "Join"), ref n);
            Many("social.alliances.invitations.row.join_btn.bg", () => PerRow(invRows(), "Join", "Bg"), ref n);
            Many("social.alliances.invitations.row.join_btn.text", () => PerRow(invRows(), "Join", "Button Text"), ref n);
            Many("social.alliances.invitations.row.join_btn.hit", () => PerRow(invRows(), "Join", "Hit"), ref n);
            Many("social.alliances.invitations.row.reject_btn", () => PerRow(invRows(), "Reject"), ref n);
            Many("social.alliances.invitations.row.reject_btn.bg", () => PerRow(invRows(), "Reject", "Bg"), ref n);
            Many("social.alliances.invitations.row.reject_btn.text", () => PerRow(invRows(), "Reject", "Button Text"), ref n);
            Many("social.alliances.invitations.row.reject_btn.hit", () => PerRow(invRows(), "Reject", "Hit"), ref n);
            Many("social.alliances.invitations.row.info_hit", () => PerRow(invRows(), "InfoHit"), ref n);

            // ---- 开放联盟行（AllianceSearchTab.BuildAllianceListRow：root "Entry"；按钮节点名 "Generic UI Button"）
            Func<Transform> openList = () => At(root(), "List View", "List Area", "Open Alliances", "Viewport", "List");
            Func<Transform[]> openRows = () => Children(openList(), "Entry");
            Many("social.alliances.open.row.root", () => { var r = openRows(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.alliances.open.row.bg", () => PerRow(openRows(), "background"), ref n);
            Many("social.alliances.open.row.badge_drawer", () => PerRow(openRows(), "BadgeDrawer"), ref n);
            Many("social.alliances.open.row.name", () => PerRow(openRows(), "Title"), ref n);
            Many("social.alliances.open.row.region", () => PerRow(openRows(), "Region"), ref n);
            Many("social.alliances.open.row.members_header", () => PerRow(openRows(), "Members Header"), ref n);
            Many("social.alliances.open.row.member_count", () => PerRow(openRows(), "Member Count"), ref n);
            Many("social.alliances.open.row.ranking_header", () => PerRow(openRows(), "Ranking Header"), ref n);
            Many("social.alliances.open.row.ranking_icon", () => PerRow(openRows(), "Icon"), ref n);
            Many("social.alliances.open.row.ranking_value", () => PerRow(openRows(), "Ranking Value"), ref n);
            Many("social.alliances.open.row.join_btn", () => PerRow(openRows(), "Generic UI Button"), ref n);
            Many("social.alliances.open.row.join_btn.bg", () => PerRow(openRows(), "Generic UI Button", "Bg"), ref n);
            Many("social.alliances.open.row.join_btn.text", () => PerRow(openRows(), "Generic UI Button", "Button Text"), ref n);
            Many("social.alliances.open.row.join_btn.hit", () => PerRow(openRows(), "Generic UI Button", "Hit"), ref n);
            Many("social.alliances.open.row.info_hit", () => PerRow(openRows(), "InfoHit"), ref n);

            // ---- 未入盟 GeneralDetails（AllianceSearchTab.GeneralDetails；搜索态只读）
            Func<Transform> det = () => At(root(), "GeneralDetails");
            Add("social.alliances.details.root", () => det(), ref n);
            Add("social.alliances.details.content", () => At(det(), "Content"), ref n);
            Add("social.alliances.details.badge_drawer", () => At(det(), "Content", "BadgeDrawer"), ref n);
            Add("social.alliances.details.name", () => At(det(), "Content", "Alliance name text", "Text"), ref n);
            Add("social.alliances.details.alliance_rating.row", () => At(det(), "Content", "Alliance Rating Display"), ref n);
            Add("social.alliances.details.alliance_rating.icon", () => At(det(), "Content", "Alliance Rating Display", "Main Icon"), ref n);
            Add("social.alliances.details.alliance_rating.value", () => At(det(), "Content", "Alliance Rating Display", "Individual rating value", "Text"), ref n);
            Add("social.alliances.details.draft_rating.row", () => At(det(), "Content", "Draft Rating Display"), ref n);
            Add("social.alliances.details.draft_rating.icon", () => At(det(), "Content", "Draft Rating Display", "Main Icon"), ref n);
            Add("social.alliances.details.draft_rating.value", () => At(det(), "Content", "Draft Rating Display", "Individual rating value", "Text"), ref n);
            Add("social.alliances.details.config_fields", () => At(det(), "Content", "Config fields"), ref n);
            Add("social.alliances.details.extra_info", () => At(det(), "Content", "Config fields", "extra_info"), ref n);
            Add("social.alliances.details.description", () => At(det(), "Content", "Description input text", "description text", "Text"), ref n);
            Add("social.alliances.details.divisor_members", () => At(det(), "Content", "Divisor line members"), ref n);
            Add("social.alliances.details.members_label", () => At(det(), "Content", "MemberList", "members label", "Text"), ref n);
            Add("social.alliances.details.member_list", () => At(det(), "Content", "MemberList"), ref n);
            Add("social.alliances.details.member_scroll_view", () => At(det(), "Content", "MemberList", "Scroll View"), ref n);
            Add("social.alliances.details.member_content", () => At(det(), "Content", "MemberList", "Scroll View", "Viewport", "Content"), ref n);

            // ---- Create 表单（AllianceSearchTab.BuildCreateView：root "Create Alliance View"）
            Func<Transform> cr = () => At(root(), "Create Alliance View");
            Add("social.alliances.create.root", () => cr(), ref n);
            Add("social.alliances.create.title_name", () => At(cr(), "Name input title"), ref n);
            Add("social.alliances.create.name_input", () => At(cr(), "Name Input"), ref n);
            Add("social.alliances.create.name_input.placeholder", () => At(cr(), "Name Input", "template", "Text Area", "Placeholder"), ref n);
            Add("social.alliances.create.name_input.text", () => At(cr(), "Name Input", "template", "Text Area", "Text"), ref n);
            Add("social.alliances.create.name_input.hit", () => At(cr(), "Name Input", "template", "Hit"), ref n);
            Add("social.alliances.create.title_desc", () => At(cr(), "Desc input title"), ref n);
            Add("social.alliances.create.desc_input", () => At(cr(), "Desc Input"), ref n);
            Add("social.alliances.create.desc_input.placeholder", () => At(cr(), "Desc Input", "template", "Text Area", "Placeholder"), ref n);
            Add("social.alliances.create.desc_input.text", () => At(cr(), "Desc Input", "template", "Text Area", "Text"), ref n);
            Add("social.alliances.create.desc_input.hit", () => At(cr(), "Desc Input", "template", "Hit"), ref n);
            Add("social.alliances.create.price_label", () => At(cr(), "Create Alliance Text"), ref n);
            Add("social.alliances.create.price_btn", () => At(cr(), "Price Display Button"), ref n);
            Add("social.alliances.create.price_btn.icon", () => At(cr(), "Price Display Button", "icon"), ref n);
            Add("social.alliances.create.price_btn.text", () => At(cr(), "Price Display Button", "text"), ref n);
            Add("social.alliances.create.price_btn.hit", () => At(cr(), "Price Display Button", "Hit"), ref n);
            Add("social.alliances.create.language_title", () => At(cr(), "Select Language"), ref n);
            Add("social.alliances.create.language_dropdown", () => At(cr(), "LanguagesDropdown"), ref n);
            Add("social.alliances.create.language_dropdown.label", () => At(cr(), "LanguagesDropdown", "Label"), ref n);
            Add("social.alliances.create.privacy_title", () => At(cr(), "Select Privacy"), ref n);
            Add("social.alliances.create.privacy_dropdown", () => At(cr(), "Privacy Dropdown"), ref n);
            Add("social.alliances.create.privacy_dropdown.label", () => At(cr(), "Privacy Dropdown", "Label"), ref n);
        }

        // ============================================================ C · Alliances 已入盟：General / Edit / 成员行 / 奖杯 / 联盟 ChatPreview

        static void RegisterAllianceMember(ref int n)
        {
            Func<Transform> root = MemberRoot;

            Add("social.alliance.member.root", () => root(), ref n);
            Add("social.alliance.member.header", () => At(root(), "Alliance Header Buttons (1)"), ref n);
            Add("social.alliance.member.header.divisor", () => At(root(), "Alliance Header Buttons (1)", "Divisor line"), ref n);
            Add("social.alliance.member.header.tab_buttons", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons"), ref n);

            // ---- 二级页签 Info(General) / Trophies
            Add("social.alliance.member.tab.info.btn", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Info"), ref n);
            Add("social.alliance.member.tab.info.image", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Info", "Image"), ref n);
            Add("social.alliance.member.tab.info.text", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Info", "Button Text"), ref n);
            Add("social.alliance.member.tab.trophies.btn", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Trophies"), ref n);
            Add("social.alliance.member.tab.trophies.image", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Trophies", "Image"), ref n);
            Add("social.alliance.member.tab.trophies.text", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "Generic Tab UI Button Trophies", "Button Text"), ref n);
            Add("social.alliance.member.tab.info.hit", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "InfoHit"), ref n);
            Add("social.alliance.member.tab.trophies.hit", () => At(root(), "Alliance Header Buttons (1)", "Tab buttons", "TrophiesHit"), ref n);

            // ---- General（AllianceGeneralDetails Variant.Member：root GeneralDetails）
            Func<Transform> gd = () => At(root(), "GeneralDetails");
            Func<Transform> gc = () => At(gd(), "Content");
            Add("social.alliance.member.general.root", () => gd(), ref n);
            Add("social.alliance.member.general.content", () => gc(), ref n);
            Add("social.alliance.member.general.badge_drawer", () => At(gc(), "BadgeDrawer"), ref n);
            Add("social.alliance.member.general.name", () => At(gc(), "Alliance name text", "Text"), ref n);
            Add("social.alliance.member.general.alliance_rating.row", () => At(gc(), "Alliance Rating Display"), ref n);
            Add("social.alliance.member.general.alliance_rating.icon", () => At(gc(), "Alliance Rating Display", "Main Icon"), ref n);
            Add("social.alliance.member.general.alliance_rating.value", () => At(gc(), "Alliance Rating Display", "Individual rating value", "Text"), ref n);
            Add("social.alliance.member.general.draft_rating.row", () => At(gc(), "Draft Rating Display"), ref n);
            Add("social.alliance.member.general.draft_rating.icon", () => At(gc(), "Draft Rating Display", "Main Icon"), ref n);
            Add("social.alliance.member.general.draft_rating.value", () => At(gc(), "Draft Rating Display", "Individual rating value", "Text"), ref n);
            Add("social.alliance.member.general.config_fields", () => At(gc(), "Config fields"), ref n);
            Add("social.alliance.member.general.extra_info", () => At(gc(), "Config fields", "extra_info"), ref n);
            // Edit 控件只由 Admin/Leader（SelfRoleId >= 2）显示；节点始终建了，显隐看通用探针的 active/alpha。
            Add("social.alliance.member.edit.btn", () => At(gc(), "Config fields", "Edit button"), ref n);
            Add("social.alliance.member.edit.image", () => At(gc(), "Config fields", "Edit button", "Image"), ref n);
            Add("social.alliance.member.edit.hit", () => At(gc(), "Config fields", "Edit button", "Hit"), ref n);
            Add("social.alliance.member.edit.confirm_btn", () => At(gc(), "Config fields", "Confirm button"), ref n);
            Add("social.alliance.member.edit.confirm_image", () => At(gc(), "Config fields", "Confirm button", "Image"), ref n);
            Add("social.alliance.member.edit.confirm_hit", () => At(gc(), "Config fields", "Confirm button", "Hit"), ref n);
            Add("social.alliance.member.edit.cancel_btn", () => At(gc(), "Config fields", "Cancel button"), ref n);
            Add("social.alliance.member.edit.cancel_image", () => At(gc(), "Config fields", "Cancel button", "Image"), ref n);
            Add("social.alliance.member.edit.cancel_hit", () => At(gc(), "Config fields", "Cancel button", "Hit"), ref n);
            Add("social.alliance.member.edit.language_dropdown", () => At(gc(), "Config fields", "LanguagesDropdown"), ref n);
            Add("social.alliance.member.edit.language_dropdown.label", () => At(gc(), "Config fields", "LanguagesDropdown", "Label"), ref n);
            Add("social.alliance.member.edit.privacy_dropdown", () => At(gc(), "Config fields", "Privacy Dropdown"), ref n);
            Add("social.alliance.member.edit.privacy_dropdown.label", () => At(gc(), "Config fields", "Privacy Dropdown", "Label"), ref n);
            Add("social.alliance.member.general.description", () => At(gc(), "Description input text", "description text", "Text"), ref n);
            // TextInputField.Create(content, …, "Description input text") 的根 GameObject 名恒为 "template"（直接挂在 Content 下）。
            Add("social.alliance.member.edit.description_input", () => At(gc(), "template"), ref n);
            Add("social.alliance.member.edit.description_input.placeholder", () => At(gc(), "template", "Text Area", "Placeholder"), ref n);
            Add("social.alliance.member.edit.description_input.text", () => At(gc(), "template", "Text Area", "Text"), ref n);
            Add("social.alliance.member.edit.description_input.hit", () => At(gc(), "template", "Hit"), ref n);
            Add("social.alliance.member.general.divisor_members", () => At(gc(), "Divisor line members"), ref n);
            Add("social.alliance.member.general.member_list", () => At(gc(), "MemberList"), ref n);
            Add("social.alliance.member.general.members_label", () => At(gc(), "MemberList", "members label", "Text"), ref n);
            Add("social.alliance.member.general.member_scroll_view", () => At(gc(), "MemberList", "Scroll View"), ref n);
            Func<Transform> mcontent = () => At(gc(), "MemberList", "Scroll View", "Viewport", "Content");
            Add("social.alliance.member.general.member_content", () => mcontent(), ref n);

            // ---- 成员行（AllianceMemberRow.Build：root "Alliance Member Entry"；评分节点名里带字面 '/'，用逐级/递归精确名找）
            Func<Transform[]> rows = () => Children(mcontent(), "Alliance Member Entry");
            Many("social.alliance.member.row.root", () => { var r = rows(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.alliance.member.row.bg", () => PerRow(rows(), "background"), ref n);
            Many("social.alliance.member.row.index", () => PerRow(rows(), "member index"), ref n);
            Many("social.alliance.member.row.avatar", () => PerRow(rows(), "Avatar Item Small"), ref n);
            Many("social.alliance.member.row.avatar.highlight", () => PerRow(rows(), "Avatar Item Small", "Highlight"), ref n);
            Many("social.alliance.member.row.avatar.image_container", () => PerRow(rows(), "Avatar Item Small", "Image Container"), ref n);
            Many("social.alliance.member.row.avatar.border", () => PerRow(rows(), "Avatar Item Small", "Player_Profile_Border"), ref n);
            Many("social.alliance.member.row.status", () => PerRow(rows(), "connection status"), ref n);
            Many("social.alliance.member.row.name", () => PerRow(rows(), "member name"), ref n);
            Many("social.alliance.member.row.role", () => PerRow(rows(), "member role"), ref n);
            Many("social.alliance.member.row.draft_icon", () => PerRow(rows(), "Draft Rating/Main Icon"), ref n);
            Many("social.alliance.member.row.draft_value", () => PerRow(rows(), "Draft Rating/Individual rating value"), ref n);
            Many("social.alliance.member.row.ranked_icon", () => PerRow(rows(), "Ranked Rating/Main Icon"), ref n);
            Many("social.alliance.member.row.ranked_value", () => PerRow(rows(), "Ranked Rating/Individual rating value"), ref n);
            Many("social.alliance.member.row.hit", () => PerRow(rows(), "Hit"), ref n);

            // ---- 奖杯页（AllianceMemberTab.BuildTrophies / BuildTrophyCell）
            Func<Transform> tw = () => At(root(), "TrophiesWindow");
            Add("social.alliance.member.trophies.root", () => tw(), ref n);
            Add("social.alliance.member.trophies.name", () => At(tw(), "CurrentActiveBadge Name", "Text"), ref n);
            Add("social.alliance.member.trophies.count", () => At(tw(), "CurrentActiveBadge Count", "Text"), ref n);
            Add("social.alliance.member.trophies.badge", () => At(tw(), "CurrentActiveBadge"), ref n);
            Add("social.alliance.member.trophies.divisor", () => At(tw(), "Divisor line Trophies"), ref n);
            Add("social.alliance.member.trophies.scroll_rect", () => At(tw(), "Scroll Rect"), ref n);
            Func<Transform> drawer = () => At(tw(), "Scroll Rect", "Item Drawer");
            Add("social.alliance.member.trophies.item_drawer", () => drawer(), ref n);
            Func<Transform[]> cells = () => Children(drawer(), "TrophyDisplay");
            Many("social.alliance.member.trophies.cell.root", () => { var r = cells(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.alliance.member.trophies.cell.highlight", () => PerRow(cells(), "Collectable Highlight"), ref n);
            Many("social.alliance.member.trophies.cell.bg", () => PerRow(cells(), "bg"), ref n);
            Many("social.alliance.member.trophies.cell.badge_drawer", () => PerRow(cells(), "BadgeDrawer"), ref n);
            Many("social.alliance.member.trophies.cell.title", () => PerRow(cells(), "title"), ref n);
            Many("social.alliance.member.trophies.cell.progress", () => PerRow(cells(), "Progress"), ref n);
            Many("social.alliance.member.trophies.cell.progress.bar", () => PerRow(cells(), "Progress", "ProgressBar"), ref n);
            Many("social.alliance.member.trophies.cell.progress.counter", () => PerRow(cells(), "Progress", "ProgressBar", "counter"), ref n);
            Many("social.alliance.member.trophies.cell.progress.outline", () => PerRow(cells(), "Progress", "ProgressBar", "Outline"), ref n);
            Many("social.alliance.member.trophies.cell.progress.fill", () => PerRow(cells(), "Progress", "ProgressBar", "Background", "Fill Area", "Fill"), ref n);
            Many("social.alliance.member.trophies.cell.hit", () => PerRow(cells(), "Hit"), ref n);

            // ---- 联盟 ChatPreview（AllianceMemberTab.BuildChatPreview：root ChatPreview，仅已入盟且有 Alliance 消息时可见）
            Func<Transform> cp = () => At(root(), "ChatPreview");
            Add("social.alliance.member.chatpreview.root", () => cp(), ref n);
            Add("social.alliance.member.chatpreview.container", () => At(cp(), "Container"), ref n);
            Add("social.alliance.member.chatpreview.container.image", () => At(cp(), "Container", "Image"), ref n);
            Add("social.alliance.member.chatpreview.row0", () => At(cp(), "Container", "Message Preview"), ref n);
            Add("social.alliance.member.chatpreview.row0.text", () => At(cp(), "Container", "Message Preview", "text"), ref n);
            Add("social.alliance.member.chatpreview.row1", () => At(cp(), "Container", "Message Preview (1)"), ref n);
            Add("social.alliance.member.chatpreview.row1.text", () => At(cp(), "Container", "Message Preview (1)", "text"), ref n);
            Add("social.alliance.member.chatpreview.button", () => At(cp(), "Button"), ref n);
            Add("social.alliance.member.chatpreview.button.icon", () => At(cp(), "Button", "Icon"), ref n);
            Add("social.alliance.member.chatpreview.button.hit", () => At(cp(), "Button", "Hit"), ref n);
        }

        // ============================================================ D · Friends 页：搜索/Add/Duel、空态/行、状态点、行内三钮

        static void RegisterFriends(ref int n)
        {
            Func<Transform> root = FriendsRoot;

            Add("social.friends.root", () => root(), ref n);
            Add("social.friends.header", () => At(root(), "Header"), ref n);
            Add("social.friends.find_panel", () => At(root(), "Header", "Find players panel"), ref n);
            Add("social.friends.search.field", () => At(root(), "Header", "Find players panel", "Search Field"), ref n);
            Add("social.friends.search.bg", () => At(root(), "Header", "Find players panel", "Search Field", "Background"), ref n);
            Add("social.friends.search.placeholder", () => At(root(), "Header", "Find players panel", "Search Field", "Text Area", "Placeholder"), ref n);
            Add("social.friends.search.text", () => At(root(), "Header", "Find players panel", "Search Field", "Text Area", "Text"), ref n);
            Add("social.friends.search.hit", () => At(root(), "Header", "Find players panel", "Search Field", "SearchFieldHit"), ref n);
            Add("social.friends.search.title", () => At(root(), "Header", "Find players panel", "Search Player"), ref n);

            Add("social.friends.add_btn", () => At(root(), "Header", "Find players panel", "Add Friend Button"), ref n);
            Add("social.friends.add_btn.image", () => At(root(), "Header", "Find players panel", "Add Friend Button", "Image"), ref n);
            Add("social.friends.add_btn.icon", () => At(root(), "Header", "Find players panel", "Add Friend Button", "Icon"), ref n);
            Add("social.friends.add_btn.hit", () => At(root(), "Header", "Find players panel", "Add Friend Button", "Hit"), ref n);

            Add("social.friends.duel_btn", () => At(root(), "Header", "Find players panel", "Instant duel Button"), ref n);
            Add("social.friends.duel_btn.image", () => At(root(), "Header", "Find players panel", "Instant duel Button", "Image"), ref n);
            Add("social.friends.duel_btn.icon", () => At(root(), "Header", "Find players panel", "Instant duel Button", "Icon"), ref n);
            Add("social.friends.duel_btn.hit", () => At(root(), "Header", "Find players panel", "Instant duel Button", "Hit"), ref n);

            Func<Transform> list = () => At(root(), "Friends List");
            Add("social.friends.list.root", () => list(), ref n);
            Add("social.friends.list.title", () => At(list(), "Friends Title"), ref n);
            Add("social.friends.list.divisor", () => At(list(), "Divisor line"), ref n);
            Add("social.friends.list.container", () => At(list(), "Friends Container"), ref n);
            Add("social.friends.list.viewport", () => At(list(), "Friends Container", "Viewport"), ref n);
            Func<Transform> content = () => At(list(), "Friends Container", "Viewport", "Content");
            Add("social.friends.list.content", () => content(), ref n);

            // 好友行（FriendsTab.BuildFriendRow：root "Friend Info Item"；按 SortedFriendsForTest 的顺序构建可见行）
            Func<Transform[]> rows = () => Children(content(), "Friend Info Item");
            Many("social.friends.row.root", () => { var r = rows(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.friends.row.bg", () => PerRow(rows(), "background", "Bg"), ref n);
            Many("social.friends.row.status_container", () => PerRow(rows(), "Connection Status"), ref n);
            Many("social.friends.row.status_connected", () => PerRow(rows(), "Connection Status", "Connected Image"), ref n);
            Many("social.friends.row.status_disconnected", () => PerRow(rows(), "Connection Status", "Disconnected"), ref n);
            Many("social.friends.row.name", () => PerRow(rows(), "Friend name"), ref n);
            Many("social.friends.row.profile_btn", () => PerRow(rows(), "Show Profile Button"), ref n);
            Many("social.friends.row.profile_btn.image", () => PerRow(rows(), "Show Profile Button", "Image"), ref n);
            Many("social.friends.row.profile_btn.hit", () => PerRow(rows(), "Show Profile Button", "Hit"), ref n);
            Many("social.friends.row.challenge_btn", () => PerRow(rows(), "Challenge button"), ref n);
            Many("social.friends.row.challenge_btn.image", () => PerRow(rows(), "Challenge button", "Image"), ref n);
            Many("social.friends.row.challenge_btn.hit", () => PerRow(rows(), "Challenge button", "Hit"), ref n);
            Many("social.friends.row.delete_btn", () => PerRow(rows(), "Delete friend button"), ref n);
            Many("social.friends.row.delete_btn.image", () => PerRow(rows(), "Delete friend button", "Image"), ref n);
            Many("social.friends.row.delete_btn.hit", () => PerRow(rows(), "Delete friend button", "Hit"), ref n);
        }

        // ============================================================ E · ChatPanel：频道页签、消息行、输入/发送、选项面板

        static void RegisterChat(ref int n)
        {
            Func<Transform> root = ChatRoot;

            Add("social.chat.root", () => root(), ref n);
            Add("social.chat.holder", () => At(root(), "Holder"), ref n);
            Add("social.chat.close_background", () => At(root(), "Holder", "CloseBackground"), ref n);
            Add("social.chat.close_background.image", () => At(root(), "Holder", "CloseBackground", "Image"), ref n);
            Add("social.chat.close_background.hit", () => At(root(), "Holder", "CloseBackground", "CloseHit"), ref n);
            Add("social.chat.absorb_hit", () => At(root(), "AbsorbHit"), ref n);

            Func<Transform> chat = () => At(root(), "Holder", "Chat");
            Add("social.chat.panel", () => chat(), ref n);
            Add("social.chat.panel.background", () => At(chat(), "ChatBackground"), ref n);
            Add("social.chat.tab_buttons", () => At(chat(), "Tab Buttons"), ref n);
            Add("social.chat.tab_buttons.buttons", () => At(chat(), "Tab Buttons", "Buttons"), ref n);

            // 频道键：_activeChannels = Global 恒在 + Alliance 仅入盟且 FeatureChecker 开；页签 GO 名按槽位 "Orange Tab Toggle {i}"
            string[] slots = { "0", "1" };
            string[] names = { "global", "alliance" };
            string[] tabParts = { "button_bg", "Icon", "Label", "Hit" };
            string[] tabSuffix = { "bg", "icon", "label", "hit" };
            for (int t = 0; t < slots.Length; t++)
            {
                string slot = "Orange Tab Toggle " + slots[t];
                string k = "social.chat.tabbtn." + names[t];
                Add(k, () => At(root(), "Holder", "Chat", "Tab Buttons", "Buttons", slot), ref n);
                for (int p = 0; p < tabParts.Length; p++)
                {
                    string part = tabParts[p];
                    Add(k + "." + tabSuffix[p], () => At(root(), "Holder", "Chat", "Tab Buttons", "Buttons", slot, part), ref n);
                }
            }

            Add("social.chat.tabs_holder", () => At(chat(), "Tabs"), ref n);
            Add("social.chat.tab.global.root", () => At(chat(), "Tabs", "Chat Tab Global"), ref n);
            Add("social.chat.tab.global.content", () => At(chat(), "Tabs", "Chat Tab Global", "Viewport", "Content"), ref n);
            Add("social.chat.tab.alliance.root", () => At(chat(), "Tabs", "Chat Tab Alliance"), ref n);
            Add("social.chat.tab.alliance.content", () => At(chat(), "Tabs", "Chat Tab Alliance", "Viewport", "Content"), ref n);

            // 消息行：只在「当前活动 ChatTab」的 Content 下（ChatTab.Rebuild 每次重建成 "ChatMessageRow"）
            Func<Transform[]> rows = () =>
            {
                var w = ChatPanel.LastOpened;
                if (w == null) return null;
                var cur = w.CurrentTabView as ChatTab;
                if (cur == null) return null;
                return Children(At(cur.transform, "Viewport", "Content"), "ChatMessageRow");
            };
            Many("social.chat.row.root", () => { var r = rows(); return r == null || r.Length == 0 ? null : Array.ConvertAll(r, t => (Component)t); }, ref n);
            Many("social.chat.row.bg", () => PerRow(rows(), "RowBackground"), ref n);
            Many("social.chat.row.friend_header", () => PerRow(rows(), "Friend Header"), ref n);
            Many("social.chat.row.player_header", () => PerRow(rows(), "Player Header"), ref n);
            // 两侧 Header 都有 Sender/Time（对齐由 Text 的 alignLeft/alignRight 控制）；行族按行序取，不按对方/本人拆。
            Func<Transform[]> headers = () =>
            {
                var r = rows();
                if (r == null) return null;
                var hit = new List<Transform>();
                for (int i = 0; i < r.Length; i++)
                {
                    var h = Child(r[i], "Friend Header") ?? Child(r[i], "Player Header");
                    hit.Add(h);
                }
                return hit.ToArray();
            };
            Many("social.chat.row.sender", () => PerRow(headers(), "Sender"), ref n);
            Many("social.chat.row.time", () => PerRow(headers(), "Time"), ref n);
            Many("social.chat.row.avatar_frame", () => PerRow(headers(), "Profile border", "Border"), ref n);
            Many("social.chat.row.avatar_content", () => PerRow(headers(), "Profile border", "Profile content"), ref n);
            Many("social.chat.row.avatar_profile_border", () => PerRow(headers(), "Profile border"), ref n);
            Many("social.chat.row.avatar_profile_hit", () => PerRow(headers(), "Profile border", "Hit"), ref n);
            Many("social.chat.row.message", () => PerRow(rows(), "Message"), ref n);
            Many("social.chat.row.message_hit", () => PerRow(rows(), "MessageHit"), ref n);

            // 输入区 + 发送钮（ChatPanel.Build；TextInputField 绑在 InputField (TMP) 上）
            Func<Transform> enter = () => At(chat(), "Enter Text");
            Add("social.chat.enter_text", () => enter(), ref n);
            Add("social.chat.enter_text.background", () => At(chat(), "Enter Text", "Background"), ref n);
            Add("social.chat.input", () => At(chat(), "Enter Text", "InputField (TMP)"), ref n);
            Add("social.chat.input.placeholder", () => At(chat(), "Enter Text", "InputField (TMP)", "Text Area", "Placeholder"), ref n);
            Add("social.chat.input.text", () => At(chat(), "Enter Text", "InputField (TMP)", "Text Area", "Text"), ref n);
            Add("social.chat.input.hit", () => At(chat(), "Enter Text", "InputField (TMP)", "InputHit"), ref n);
            Add("social.chat.send_btn", () => At(chat(), "Enter Text", "Button"), ref n);
            Add("social.chat.send_btn.image", () => At(chat(), "Enter Text", "Button", "Image"), ref n);
            Add("social.chat.send_btn.hit", () => At(chat(), "Enter Text", "Button", "Hit"), ref n);

            Add("social.chat.close_btn", () => At(chat(), "Generic Close Button Orange"), ref n);
            Add("social.chat.close_btn.background", () => At(chat(), "Generic Close Button Orange", "Background"), ref n);
            Add("social.chat.close_btn.icon", () => At(chat(), "Generic Close Button Orange", "Icon"), ref n);
            Add("social.chat.close_btn.hit", () => At(chat(), "Generic Close Button Orange", "Hit"), ref n);

            // 玩家选项面板（默认隐藏；点非本人头像才开）：Name + 五钮
            Func<Transform> opt = () => At(chat(), "Player Options Panel");
            Add("social.chat.options.panel", () => opt(), ref n);
            Add("social.chat.options.background", () => At(opt(), "Background"), ref n);
            Add("social.chat.options.name", () => At(opt(), "Name"), ref n);
            Add("social.chat.options.buttons", () => At(opt(), "Buttons"), ref n);
            string[][] btns =
            {
                new[] { "add_friend", "Add as a friend" },
                new[] { "challenge", "Challenge" },
                new[] { "report", "Report" },
                new[] { "block", "Block" },
                new[] { "profile", "Profile" },
            };
            for (int i = 0; i < btns.Length; i++)
            {
                string k = "social.chat.options." + btns[i][0];
                string node = btns[i][1];
                Add(k, () => At(opt(), "Buttons", node), ref n);
                Add(k + ".image", () => At(opt(), "Buttons", node, "Image"), ref n);
                Add(k + ".text", () => At(opt(), "Buttons", node, "Button Text"), ref n);
                Add(k + ".hit", () => At(opt(), "Buttons", node, "Hit"), ref n);
            }
        }

        // ============================================================ F · 好友挑战弹窗 DuelPopupWindow（MessagePopupWindowDuel）

        static void RegisterDuel(ref int n)
        {
            Func<Transform> root = DuelRoot;

            Add("social.duel.root", () => root(), ref n);
            Add("social.duel.dark", () => At(root(), "Menu Dark Background", "Image"), ref n);
            Add("social.duel.dark.hit", () => At(root(), "Menu Dark Background", "CloseHit"), ref n);
            Add("social.duel.absorb_hit", () => At(root(), "AbsorbHit"), ref n);
            Add("social.duel.window", () => At(root(), "Window"), ref n);
            Add("social.duel.background", () => At(root(), "Window", "Generic Popup Background", "Image"), ref n);
            Add("social.duel.mask", () => At(root(), "Window", "Generic Popup Background", "Mask"), ref n);
            Add("social.duel.mask.fill", () => At(root(), "Window", "Generic Popup Background", "Mask", "Background fill"), ref n);
            Add("social.duel.message", () => At(root(), "Window", "MessageText"), ref n);
            Add("social.duel.buttons", () => At(root(), "Window", "Buttons"), ref n);

            // 模式钮：ConfigureModeButton 以活动闸 SetActive；Classic 复刻内 const false（原版口径「不在活动期整颗藏」）。
            Add("social.duel.skirmish.btn", () => At(root(), "Window", "Buttons", "Button Skirmish"), ref n);
            Add("social.duel.skirmish.image", () => At(root(), "Window", "Buttons", "Button Skirmish", "Image"), ref n);
            Add("social.duel.skirmish.icon", () => At(root(), "Window", "Buttons", "Button Skirmish", "Skirmish image"), ref n);
            Add("social.duel.skirmish.text", () => At(root(), "Window", "Buttons", "Button Skirmish", "Button Text"), ref n);
            Add("social.duel.skirmish.hit", () => At(root(), "Window", "Buttons", "Button Skirmish", "Hit"), ref n);
            Add("social.duel.classic.btn", () => At(root(), "Window", "Buttons", "Button Classic"), ref n);
            Add("social.duel.classic.image", () => At(root(), "Window", "Buttons", "Button Classic", "Image"), ref n);
            Add("social.duel.classic.icon", () => At(root(), "Window", "Buttons", "Button Classic", "Classic Image"), ref n);
            Add("social.duel.classic.text", () => At(root(), "Window", "Buttons", "Button Classic", "Button Text"), ref n);
            Add("social.duel.classic.hit", () => At(root(), "Window", "Buttons", "Button Classic", "Hit"), ref n);

            Add("social.duel.close_btn", () => At(root(), "Window", "Generic Rounded Button Green"), ref n);
            Add("social.duel.close_btn.icon", () => At(root(), "Window", "Generic Rounded Button Green", "Icon"), ref n);
            Add("social.duel.close_btn.hit", () => At(root(), "Window", "Generic Rounded Button Green", "Hit"), ref n);
        }

        // ============================================================ G · 联盟成员选项弹窗（AllianceMemberOptionsPopup：root "Member Options Panel"）

        static void RegisterMemberOptions(ref int n)
        {
            Func<Transform> root = MemberOptionsRoot;

            Add("social.alliance.options.root", () => root(), ref n);
            Add("social.alliance.options.dark", () => At(root(), "Menu Dark Background"), ref n);
            Add("social.alliance.options.background_hit", () => At(root(), "BackgroundHit"), ref n);
            Add("social.alliance.options.background", () => At(root(), "bg"), ref n);
            Add("social.alliance.options.name", () => At(root(), "Name"), ref n);
            Add("social.alliance.options.buttons", () => At(root(), "Buttons"), ref n);

            // 8 颗（与 AllianceMemberOptionsPopup.Buttons 的 Node 名逐字一致）；显隐由 Apply() 按角色/自己是/是好友置 active。
            string[][] btns =
            {
                new[] { "challenge", "Challenge" },
                new[] { "add_friend", "Add as a friend" },
                new[] { "profile", "Profile" },
                new[] { "promote", "Promote" },
                new[] { "demote", "Demote" },
                new[] { "kick", "Kick" },
                new[] { "quit", "Quit" },
                new[] { "debug_add_skulls", "Debug Add Skulls" },
            };
            for (int i = 0; i < btns.Length; i++)
            {
                string k = "social.alliance.options.btn." + btns[i][0];
                string node = btns[i][1];
                Add(k, () => At(root(), "Buttons", node), ref n);
                Add(k + ".image", () => At(root(), "Buttons", node, "Image"), ref n);
                Add(k + ".text", () => At(root(), "Buttons", node, "Button Text"), ref n);
                Add(k + ".hit", () => At(root(), "Buttons", node, "Hit"), ref n);
            }
        }

        // ============================================================ H · 通用确认/提示弹窗（PopUpGameWindow：删除好友 / Block / Add / Report / OK…）

        static void RegisterPopups(ref int n)
        {
            // 两钮确认框：GameObject 名 "MessagePopupWindow2Buttons"；左=主回调(primary/onPrimary)，右=次回调(secondary/onSecondary)
            Func<Transform> c = ConfirmPopRoot;
            Add("social.popup.confirm.root", () => c(), ref n);
            Add("social.popup.confirm.dark", () => At(c(), "Menu Dark Background"), ref n);
            Add("social.popup.confirm.absorb_hit", () => At(c(), "AbsorbHit"), ref n);
            Add("social.popup.confirm.window", () => At(c(), "Window"), ref n);
            Add("social.popup.confirm.background", () => At(c(), "Window", "Generic Popup Background"), ref n);
            Add("social.popup.confirm.mask", () => At(c(), "Window", "Mask"), ref n);
            Add("social.popup.confirm.mask.fill", () => At(c(), "Window", "Mask", "Background fill"), ref n);
            Add("social.popup.confirm.message", () => At(c(), "Window", "MessageText"), ref n);
            Add("social.popup.confirm.message_hit", () => At(c(), "Window", "MessageText Hit"), ref n);
            Add("social.popup.confirm.buttons", () => At(c(), "Window", "Buttons"), ref n);
            Add("social.popup.confirm.primary.btn", () => At(c(), "Window", "Buttons", "ButtonLeft"), ref n);
            Add("social.popup.confirm.primary.image", () => At(c(), "Window", "Buttons", "ButtonLeft", "Image"), ref n);
            Add("social.popup.confirm.primary.text", () => At(c(), "Window", "Buttons", "ButtonLeft", "Button Text"), ref n);
            Add("social.popup.confirm.secondary.btn", () => At(c(), "Window", "Buttons", "ButtonRight"), ref n);
            Add("social.popup.confirm.secondary.image", () => At(c(), "Window", "Buttons", "ButtonRight", "Image"), ref n);
            Add("social.popup.confirm.secondary.text", () => At(c(), "Window", "Buttons", "ButtonRight", "Button Text"), ref n);

            // 单钮提示框：GameObject 名 "MessagePopupWindow"（如 Add Friend 校验失败官方 InvalidName/CantFind）
            Func<Transform> m = MessagePopRoot;
            Add("social.popup.message.root", () => m(), ref n);
            Add("social.popup.message.dark", () => At(m(), "Menu Dark Background"), ref n);
            Add("social.popup.message.absorb_hit", () => At(m(), "AbsorbHit"), ref n);
            Add("social.popup.message.window", () => At(m(), "Window"), ref n);
            Add("social.popup.message.background", () => At(m(), "Window", "Generic Popup Background"), ref n);
            Add("social.popup.message.message", () => At(m(), "Window", "MessageText"), ref n);
            Add("social.popup.message.buttons", () => At(m(), "Window", "Buttons"), ref n);
            Add("social.popup.message.primary.btn", () => At(m(), "Window", "Buttons", "Generic UI Button"), ref n);
            Add("social.popup.message.primary.image", () => At(m(), "Window", "Buttons", "Generic UI Button", "Image"), ref n);
            Add("social.popup.message.primary.text", () => At(m(), "Window", "Buttons", "Generic UI Button", "Button Text"), ref n);
        }
    }
}
