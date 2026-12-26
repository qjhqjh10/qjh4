// MainMenuProbeMap.cs — 会话446 · D1 主菜单/左导航/顶栏/模式卡 + A8 通知红点/Toast + A9 收件箱入口 的复刻语义键注册表
//
// 口径（用户 2026-12-26）：先只做「只读运行时探针/工具」，不急着跑验证；等某个功能域全部复刻完，
// 再进入原版/复刻两端实机采新数据、逐项对拍。本文件本身不采样、不写盘、不碰产品状态。
//
// 设计：
//   · 只调用既有底座 CardPresentation.RuntimeProbeRegistry（不改 ShellRuntimeProbe.cs）；键 = 逻辑名，值是
//     「延迟解析器」——探针 snapshot / watch 真要读这个键时才去当前场景树里找真实组件；找不到返回 null，
//     底座按 unresolved 记账（不编造节点/不拿替身顶）。
//   · 只读：只做 Transform.Find / GetComponent / 读公开属性；不写字段、不调 SetActive / onClick / Show / Recount。
//   · 默认休眠：只在 WF_RUNTIME_DIR 非空（= 通用底座启用）时注册；未设置环境变量 → 本文件零注册、零分配。
//   · 幂等：static ctor 之外只在 [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] 注册一次；Map[key]=resolver 覆盖同键，
//     且 SubsystemRegistration 复位 _installed（兼容 Editor 关域重载）。
//   · 异常安全：解析器只做空判断+读取；万一产品侧对象半销毁/字段抛异常，RuntimeProbeRegistry.TryResolve 会捕获并记 error。
//
// 键名约定：
//   d1.menu.* / d1.nav.* / d1.topbar.* / d1.chatpreview.* / d1.mode.*   —— 复刻外壳（D1）
//   a8.badge.* / a8.toast.message.* / a8.toast.notification.*          —— 通知红点 / 两类 Toast（A8）
//   a9.inbox.window.*                                                   —— 收件箱窗（A9，窗未打开时 unresolved 属预期）
//   第六颗「事件钮」d1.nav.event.* 是复刻 🔶 自建设计（原版无永久第六颗），单列并注明；不进默认 enter 场景。
//
// 不注册（实际结构不存在 / 被替代 / 条件数据未触发 → 见设计文档逐项缺口表）：
//   · EventBadge 的视觉节点：原版 prefab 本机拿不到，复刻 EventBadgeController 只建逻辑壳（无子节点）→ 无键可注册；
//     其运行态由 MainMenuRuntimeStateProbe（domain_state_mainmenu.jsonl → eventBadges）读。
//   · 主菜单 Offer / 特惠 / 轮播 / Claim / Reward Event Faction Bonus / Raid or Army Release 进度子树的默认态：
//     仅当 liveop 活动数据命中时才实例化；当前本地目录恒无在期活动 → 默认结构不存在（条件键 d1.mode.event.* 只覆盖
//     已能定位的三个节点，其余列缺口）。
//   · 动态创建的 Toast 条目 / 模式卡子节点集合：generic snapshot 一次只拍一个已解析 GameObject；这类「集合/时序」
//     归 MainMenuRuntimeStateProbe 的 toastNotifications.live[] / modeCards[].children[]。
using System;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>D1 主菜单/导航/顶栏/模式卡 + A8 通知 + A9 收件箱：RuntimeProbeRegistry 语义键（只读、延迟解析）。</summary>
    public static class MainMenuProbeMap
    {
        public const string ProbeName = "MainMenuProbeMap/1";
        const string EnvDir = "WF_RUNTIME_DIR";
        static bool _installed;

        /// <summary>Editor 关域重载时复位安装标记（不改底座）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _installed = false; }

        /// <summary>运行期自动注册：仅当通用底座启用（WF_RUNTIME_DIR 非空）才登记；幂等、绝不影响启动。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            try
            {
                if (_installed) return;
                string dir = null;
                try { dir = Environment.GetEnvironmentVariable(EnvDir); } catch { }
                if (string.IsNullOrEmpty(dir)) return;
                _installed = true;
                RegisterAll();
            }
            catch { /* 探针注册绝不影响游戏启动 */ }
        }

        // ============================================================ 注册小工具
        static void T(string key, Func<Component> resolver) { RuntimeProbeRegistry.RegisterTarget(key, resolver); }
        static void G(string key, Func<GameObject> resolver) { RuntimeProbeRegistry.RegisterNode(key, resolver); }

        // ============================================================ 只读结构定位（延迟：每次解析都取当前场景的真实对象）
        static MainMenuRuntime Rt()
        {
            var rt = MainMenuRuntime.Instance;
            if (rt != null) return rt;
            var all = UObject.FindObjectsByType<MainMenuRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return all != null && all.Length > 0 ? all[0] : null;
        }

        static Transform F(Transform parent, string path)
        {
            if (parent == null || string.IsNullOrEmpty(path)) return null;
            return parent.Find(path);
        }

        static GameObject Go(Transform t) { return t != null ? t.gameObject : null; }

        static ImageQuad Quad(Transform parent, string path)
        {
            var t = F(parent, path);
            return t != null ? t.GetComponent<ImageQuad>() : null;
        }

        static Label Lab(Transform parent, string path)
        {
            var t = F(parent, path);
            return t != null ? t.GetComponent<Label>() : null;
        }

        static WindowButton Btn(Transform parent, string path)
        {
            var t = F(parent, path);
            if (t == null) return null;
            var wb = t.GetComponent<WindowButton>();
            if (wb != null) return wb;
            return t.GetComponentInChildren<WindowButton>(true);
        }

        /// <summary>Safe area Only Horizontal（壳常驻）。不调用 ShellRuntime.SafeAreaOnlyHorizontal 取 getter（它会 Ensure 补建）；
        /// 只做 Transform.Find，找不到再看独立场景（无壳）下 MainMenuRuntime 根的直接子件。</summary>
        static Transform SafeH(MainMenuRuntime rt)
        {
            if (rt == null) return null;
            var shell = ShellRuntime.Instance;
            Transform t = null;
            if (shell != null) t = F(shell.transform, "Safe area Only Horizontal");
            if (t == null) t = F(rt.transform, "Safe area Only Horizontal");
            return t;
        }

        static Transform MenuWin(MainMenuRuntime rt)
        {
            var w = MainMenuRuntime.Window;
            if (w != null) return w.transform;
            return rt != null ? F(rt.transform, "MainMenu") : null;
        }

        static Transform NavPanel(MainMenuRuntime rt)
        {
            if (rt == null) return null;
            var t = F(SafeH(rt), "Navigation Panel");
            if (t == null) t = F(rt.transform, "Navigation Panel");
            return t;
        }

        static Transform UpperBar(MainMenuRuntime rt)
        {
            if (rt == null) return null;
            var t = F(SafeH(rt), "Upper bar");
            if (t == null) t = F(rt.transform, "Upper bar");
            return t;
        }

        static Transform ChatPreview(MainMenuRuntime rt)
        {
            if (rt == null) return null;
            var t = F(SafeH(rt), "ChatPreview");
            if (t == null) t = F(rt.transform, "ChatPreview");
            return t;
        }

        // ---- 左导航：原版五颗（节点名照 MainMenuRuntime.BuildNavigationPanel / NavButton）----
        static readonly string[] NavIds = { "home", "collection", "shop", "rewards", "social" };
        static readonly string[] NavButtonNames =
        {
            "Main Menu Navigation Button - Home",
            "Main Menu Navigation Button - Collection",
            "Main Menu Navigation Button - Shop",
            "Main Menu Navigation Button - Rewards",
            "Main Menu Navigation Button - Social",
        };

        static Transform NavButton(MainMenuRuntime rt, int idx)
        {
            var holder = F(NavPanel(rt), "Buttons Container");
            return F(holder, NavButtonNames[idx]);
        }

        // ---- 顶栏资源：语义币种 → 已建出的 CounterRef（按货币枚举值，不按位置下标——显隐会让下标漂）----
        const int CurGold = 0, CurCrystals = 10, CurBlackStones = 20, CurRaidMedals = 60,
                  CurGachaTickets = 70, CurCampaignPoints = 71, CurEnergy = 72;

        static TopBar.Parts PartsFor(MainMenuRuntime rt)
        {
            var p = TopBar.LastBuilt;
            var bar = UpperBar(rt);
            if (p == null || bar == null || p.Root != bar) return null;
            return p;
        }

        static TopBar.Parts.CounterRef CounterRefFor(int currency)
        {
            var p = PartsFor(Rt());
            if (p == null || p.Counters == null) return null;
            for (int i = 0; i < p.Counters.Count; i++)
            {
                var c = p.Counters[i];
                if (c != null && c.Spec != null && c.Spec.Currency == currency) return c;
            }
            return null;
        }

        static ImageQuad CounterIcon(int currency)
        {
            var c = CounterRefFor(currency);
            if (c == null || c.Label == null) return null;
            // TopBar.BuildResourcesBar：Label 被 SetParent 到九宫格 `Resource Bar Background`；
            // 那个九宫格的父件 = 这一格的 `Resource Counter Item`；图标是 item 下的 `Icon/Image`。
            var pg = c.Label.transform.parent;
            var item = pg != null ? pg.parent : null;
            return Quad(item, "Icon/Image");
        }

        // ---- 模式卡：五张离线兜底手挑卡（节点名照 MainMenuRuntime._placeAllCards 的 Put 实参）----
        static readonly string[] ModeIds = { "skirmish", "ranked", "draft", "practice", "tutorial" };
        static readonly string[] ModeNodes =
        {
            "Base Game Mode Container 1x2 - Skirmish",
            "Base Game Mode Container 1x2 - Ranked",
            "Draft Game Mode Container 1x2",
            "Base Game Mode Container 1x1 - Practice",
            "Base Game Mode Container 1x1 - Tutorial",
        };

        static Transform ModeContent(MainMenuRuntime rt)
        {
            var mw = MenuWin(rt);
            return F(mw, "Safe area All/GameModes/Viewport/Content");
        }

        static Transform ModeCard(MainMenuRuntime rt, string id)
        {
            int i = Array.IndexOf(ModeIds, id);
            if (i < 0) return null;
            return F(ModeContent(rt), ModeNodes[i]);
        }

        static Transform OpsCard(MainMenuRuntime rt) { return F(ModeContent(rt), RankedArmyBonusCard.RootName); }
        static Transform EventCard(MainMenuRuntime rt) { return F(ModeContent(rt), "Base Game Mode Container 1x2 Raid or Army Release"); }

        // ---- A8.1 壳侧 MessageToast：外层 MessageToast GO → 内层 ErrorMessageBanner GO → Container/Error Mensage_Ref(Clone) ×5 ----
        static Transform MsgToastRoot() { var m = MessageToast.Instance; return m != null ? m.transform : null; }
        static Transform MsgBannerRoot() { var m = MessageToast.Instance; return m != null && m.Banner != null ? m.Banner.transform : null; }

        static Transform MsgItemRoot(int i)
        {
            var c = F(MsgBannerRoot(), "Container");
            if (c == null) return null;
            int seen = 0;
            for (int k = 0; k < c.childCount; k++)
            {
                var ch = c.GetChild(k);
                if (ch != null && ch.name == "Error Mensage_Ref(Clone)")
                {
                    if (seen == i) return ch;
                    seen++;
                }
            }
            return null;
        }

        // ---- A8.2 壳侧 ToastNotificationController ----
        static Transform NotifToastRoot()
        {
            var t = ToastNotifications.Instance;
            if (t != null) return t.transform;
            return F(SafeH(Rt()), ToastNotifications.NodeName);
        }

        // ---- A9 收件箱窗（只在已创建时解析；未打开 → null → unresolved 属预期）----
        static InboxWindow InboxWin()
        {
            var all = UObject.FindObjectsByType<InboxWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all == null || all.Length == 0) return null;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.activeInHierarchy) return all[i];
            return all[0];
        }

        // ============================================================ 全部注册
        static void RegisterAll()
        {
            RegisterMenuShell();
            RegisterNav();
            RegisterTopBar();
            RegisterChatPreview();
            RegisterModeCards();
            RegisterBadges();
            RegisterMessageToast();
            RegisterNotificationToast();
            RegisterInboxWindow();
        }

        // ------------------------------------------------------------ D1 主菜单窗口根/背景
        static void RegisterMenuShell()
        {
            G("d1.menu.root", () => Go(MenuWin(Rt())));
            T("d1.menu.background", () => Quad(MenuWin(Rt()), "Background/Gradient"));
        }

        // ------------------------------------------------------------ D1 左导航（五颗原版 + 一颗自建设计）
        static void RegisterNav()
        {
            T("d1.nav.panel.background", () => Quad(NavPanel(Rt()), "Background"));
            T("d1.nav.panel.shadow", () => Quad(NavPanel(Rt()), "Panel Shadow"));
            T("d1.nav.panel.separator_left", () => Quad(NavPanel(Rt()), "Separators Left"));
            T("d1.nav.panel.separator_right", () => Quad(NavPanel(Rt()), "Separators Right"));
            G("d1.nav.panel.buttons", () => Go(F(NavPanel(Rt()), "Buttons Container")));
            G("d1.nav.panel", () => Go(NavPanel(Rt())));

            for (int i = 0; i < NavIds.Length; i++)
            {
                string id = NavIds[i]; int idx = i;
                string pre = "d1.nav." + id + ".";
                G(pre + "button", () => Go(NavButton(Rt(), idx)));
                // 「bg」= 按钮底部名牌底板 `Text Background`（原版 prefab 里那颗单独 Image；按钮根没有自己的背景 quad）
                T(pre + "bg", () => Quad(NavButton(Rt(), idx), "Text Background"));
                T(pre + "icon", () => Quad(NavButton(Rt(), idx), "Image"));
                T(pre + "title", () => Lab(NavButton(Rt(), idx), "Text"));
                // Selected highlight：复刻只给「当前选中（或正在淡出）」的那一颗建节点；未选中 → null → unresolved 属预期。
                T(pre + "overlay", () => Quad(NavButton(Rt(), idx), "Selected highlight"));
            }

            // 🔶 自建设计（非原版）：第六颗「Event Navigation Button」——原版按在期事件动态建若干颗，复刻只建一颗总入口且恒隐藏。
            // 单独用 d1.nav.event.* 暴露（只给 root，不进默认 enter 模板）。
            G("d1.nav.event.button", () => Go(F(F(NavPanel(Rt()), "Buttons Container"), "Event Navigation Button")));
        }

        // ------------------------------------------------------------ D1 顶栏
        static void RegisterTopBar()
        {
            G("d1.topbar.root", () => Go(UpperBar(Rt())));
            T("d1.topbar.background", () => Quad(UpperBar(Rt()), "Background"));

            G("d1.topbar.settings.button", () => Go(F(UpperBar(Rt()), "SettingsBtn")));
            T("d1.topbar.settings.icon", () => Quad(UpperBar(Rt()), "SettingsBtn/Image"));

            G("d1.topbar.inbox.button", () => Go(F(UpperBar(Rt()), "TopBarButtons/InboxBtn")));
            T("d1.topbar.inbox.icon", () => Quad(UpperBar(Rt()), "TopBarButtons/InboxBtn/Image"));

            // 挑战钮（原版 ChallengeButton 运行期按待处理挑战数显隐；复刻默认 inactive）；Feedback 仅留盒恒隐。
            G("d1.topbar.challenge.button", () => Go(F(UpperBar(Rt()), "TopBarButtons/Challenge button")));
            G("d1.topbar.feedback.button", () => Go(F(UpperBar(Rt()), "TopBarButtons/Feedback Button")));

            G("d1.topbar.profile.root", () => Go(F(UpperBar(Rt()), "Player Profile")));
            T("d1.topbar.profile.background", () => Quad(UpperBar(Rt()), "Player Profile/Background"));
            T("d1.topbar.profile.name", () => Lab(UpperBar(Rt()), "Player Profile/Player Name"));
            T("d1.topbar.profile.avatar_border", () => Quad(UpperBar(Rt()), "Player Profile/Avatar Item Small/Border"));
            // 立绘：BuildTopAvatar 只在一张头像图都取不到时才是 null（那档只剩盾）→ 条件键。
            T("d1.topbar.profile.avatar", () => Quad(UpperBar(Rt()), "Player Profile/Avatar Item Small/Image"));
            T("d1.topbar.profile.level.icon", () => Quad(UpperBar(Rt()), "Player Profile/Player Level/Icon"));
            T("d1.topbar.profile.level.text", () => Lab(UpperBar(Rt()), "Player Profile/Player Level/Player Level Text"));

            G("d1.topbar.resources.root", () => Go(F(UpperBar(Rt()), "Resources Bar")));
            G("d1.topbar.resources.container", () => Go(F(UpperBar(Rt()), "Resources Bar/Resources Container")));

            // 各资源：qty = 数字 Label；icon = 左边圆形图标 ImageQuad。只有「这一格真被建出来」才解析得到：
            //   crystals/black_stones/gold 恒显；campaign_points 有 Wallet 持有数(默认 2000)才显；
            //   gacha_tickets / raid_medals WalletKey=null → 恒不建；energy 仅 EnergyInResourcesBar=true 才建。
            RegisterCurrency("campaign_points", CurCampaignPoints);
            RegisterCurrency("gacha_tickets", CurGachaTickets);
            RegisterCurrency("raid_medals", CurRaidMedals);
            RegisterCurrency("crystals", CurCrystals);
            RegisterCurrency("black_stones", CurBlackStones);
            RegisterCurrency("gold", CurGold);
            RegisterCurrency("energy", CurEnergy);
        }

        static void RegisterCurrency(string id, int currency)
        {
            T("d1.topbar.resources." + id + ".qty", () => { var c = CounterRefFor(currency); return c != null ? c.Label : null; });
            T("d1.topbar.resources." + id + ".icon", () => CounterIcon(currency));
        }

        // ------------------------------------------------------------ D1 聊天预览（右上，出厂 activeSelf=false）
        static void RegisterChatPreview()
        {
            G("d1.chatpreview.root", () => Go(ChatPreview(Rt())));
            T("d1.chatpreview.container", () => Quad(ChatPreview(Rt()), "Container"));
            T("d1.chatpreview.icon", () => Quad(ChatPreview(Rt()), "Button"));
            T("d1.chatpreview.message0", () => Lab(ChatPreview(Rt()), "Message Preview"));
            T("d1.chatpreview.message1", () => Lab(ChatPreview(Rt()), "Message Preview (1)"));
        }

        // ------------------------------------------------------------ D1 模式卡区 + 变体专属 + 运营/奖励活动卡
        static void RegisterModeCards()
        {
            var mw = MenuWin(Rt());
            G("d1.mode.gamemodes", () => Go(F(mw, "Safe area All/GameModes")));
            G("d1.mode.viewport", () => Go(F(mw, "Safe area All/GameModes/Viewport")));
            G("d1.mode.content", () => Go(F(mw, "Safe area All/GameModes/Viewport/Content")));

            for (int i = 0; i < ModeIds.Length; i++)
            {
                string id = ModeIds[i];
                string pre = "d1.mode." + id + ".";
                G(pre + "root", () => Go(ModeCard(Rt(), id)));
                T(pre + "art", () => Quad(ModeCard(Rt(), id), "Background Image"));
                T(pre + "title", () => Lab(ModeCard(Rt(), id), "Event Title"));
                G(pre + "border", () => Go(F(ModeCard(Rt(), id), "Border")));

                // Timer 行：复刻只在 liveop 归属事件给了到期时刻（hasTimerRow）时才建这三颗；默认离线兜底卡不建
                // → 默认状态下 unresolved 属预期。Draft 原版就无 Timer 行，不注册。
                if (id != "draft")
                {
                    T(pre + "timer.description", () => Lab(ModeCard(Rt(), id), "Timer Description"));
                    T(pre + "timer.icon", () => Quad(ModeCard(Rt(), id), "Clock Icon"));
                    T(pre + "timer.text", () => Lab(ModeCard(Rt(), id), "Timer Text"));
                }
            }

            // Draft 专属 State 条（节点常建；无进行中的选秀时 State 整条 activeSelf=false）。
            G("d1.mode.draft.state", () => Go(F(ModeCard(Rt(), "draft"), "State")));
            T("d1.mode.draft.victories", () => Lab(ModeCard(Rt(), "draft"), "State/Victory Counter Icon/Victories"));

            // Ranked 专属 Rating 子树（仅这张卡完整落在视口内时建；默认偏移 0 → 在）。
            G("d1.mode.ranked.rating", () => Go(F(ModeCard(Rt(), "ranked"), "Rating")));
            G("d1.mode.ranked.seals", () => Go(F(ModeCard(Rt(), "ranked"), "Rating/Mission Milestones Progress/steps")));
            G("d1.mode.ranked.global_rating", () => Go(F(ModeCard(Rt(), "ranked"), "Rating/Global Rating")));

            // 运营/奖励活动卡：复刻的 🔶 本地模拟 `Reward Event Container 1x1`（RankedArmyBonusCard；数据 = Resources/Art/ranked_army_bonus.json）。
            // 原版这张卡的标题/剩余时间/加成阵营来自 liveop 服务端，数值不可作 vanilla 对照；只登记真实节点供 L2/结构观察。
            G("d1.mode.ops.reward_event.root", () => Go(OpsCard(Rt())));
            T("d1.mode.ops.reward_event.title", () => Lab(OpsCard(Rt()), "Event Title"));
            T("d1.mode.ops.reward_event.timer.text", () => Lab(OpsCard(Rt()), "Timer With Time Description/Timer Text"));
            T("d1.mode.ops.reward_event.timer.clock", () => Quad(OpsCard(Rt()), "Timer With Time Description/Clock Icon"));
            G("d1.mode.ops.reward_event.border", () => Go(F(OpsCard(Rt()), "Border")));
            T("d1.mode.ops.reward_event.badge", () => Quad(OpsCard(Rt()), "Feature Badge"));

            // 条件键：只有 liveop 在期活动（本地目录今天恒空）驱动才实例化的容器；默认无节点 → unresolved 属预期。
            G("d1.mode.event.root", () => Go(EventCard(Rt())));
            T("d1.mode.event.title", () => Lab(EventCard(Rt()), "Event Title"));
            G("d1.mode.event.progression", () => Go(F(EventCard(Rt()), "Event Progression")));
        }

        // ------------------------------------------------------------ A8 红点（UiBadgeNotification；OneText = 计数 Label）
        static void RegisterBadges()
        {
            for (int i = 0; i < NavIds.Length; i++)
            {
                int idx = i; string pre = "a8.badge.nav." + NavIds[i];
                G(pre, () => Go(F(NavButton(Rt(), idx), "Badge Highlight")));
                T(pre + ".text", () => Lab(NavButton(Rt(), idx), "OneText"));
            }
            // 🔶 自建的第六颗也挂了同一套徽记（原版没有这一颗）；单独分组，不进默认 enter 模板。
            G("a8.badge.nav.event", () => Go(F(F(F(NavPanel(Rt()), "Buttons Container"), "Event Navigation Button"), "Badge Highlight")));
            T("a8.badge.nav.event.text", () => Lab(F(F(NavPanel(Rt()), "Buttons Container"), "Event Navigation Button"), "OneText"));

            // 顶栏两颗：SettingsBtn（原版 definitions=[] 恒不亮）+ InboxBtn（未读计数）。
            G("a8.badge.topbar.settings", () => Go(F(UpperBar(Rt()), "SettingsBtn/Badge Highlight")));
            T("a8.badge.topbar.settings.text", () => Lab(UpperBar(Rt()), "SettingsBtn/OneText"));
            G("a8.badge.topbar.inbox", () => Go(F(UpperBar(Rt()), "TopBarButtons/InboxBtn/Badge Highlight")));
            T("a8.badge.topbar.inbox.text", () => Lab(UpperBar(Rt()), "TopBarButtons/InboxBtn/OneText"));
        }

        // ------------------------------------------------------------ A8.1 瞬时横幅 UIMessageController / MessageToast（壳侧 5 条一池）
        static void RegisterMessageToast()
        {
            G("a8.toast.message.root", () => Go(MsgToastRoot()));
            G("a8.toast.message.banner", () => Go(MsgBannerRoot()));
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                G("a8.toast.message.item" + idx, () => Go(MsgItemRoot(idx)));
                T("a8.toast.message.item" + idx + ".text", () => Lab(MsgItemRoot(idx), "ErrorMesage Text"));
            }
        }

        // ------------------------------------------------------------ A8.2 任务/经验/等级飘窗 ToastNotificationController
        static void RegisterNotificationToast()
        {
            G("a8.toast.notification.root", () => Go(NotifToastRoot()));
            G("a8.toast.notification.holder", () => Go(F(NotifToastRoot(), ToastNotifications.HolderNodeName)));
            G("a8.toast.notification.templates", () => Go(F(NotifToastRoot(), ToastNotifications.TemplatesNodeName)));
            // 四份模板都挂在常关的 Templates 下（静态 prefab 克隆源，不是活动飘窗）；默认 live 飘窗为 0 条、无固定节点键。
        }

        // ------------------------------------------------------------ A9 收件箱窗（仅窗存在时解析；离线原版/复刻内容各自自建，不作 vanilla 内容对照）
        static void RegisterInboxWindow()
        {
            G("a9.inbox.window.root", () => Go(InboxWin() != null ? InboxWin().transform : null));
            T("a9.inbox.window.title", () => { var w = InboxWin(); return Lab(w != null ? w.transform : null, "Content/Title"); });
            G("a9.inbox.window.message_list", () => { var w = InboxWin(); return Go(F(w != null ? w.transform : null, "Content/Message List")); });
            G("a9.inbox.window.message_display", () => { var w = InboxWin(); return Go(F(w != null ? w.transform : null, "Content/Message Display")); });
            T("a9.inbox.window.no_news", () => { var w = InboxWin(); return Lab(w != null ? w.transform : null, "Content/No News Warning"); });
        }
    }
}
