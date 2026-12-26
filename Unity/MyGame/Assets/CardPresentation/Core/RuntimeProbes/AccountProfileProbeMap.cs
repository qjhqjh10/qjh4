// AccountProfileProbeMap.cs — 会话446 · 账号界面组（D3 设置 / A6 账户登录 / D4 个人资料）复刻侧只读语义键注册
//
// 定位：只把「复刻产品里真实存在的节点」按稳定语义键登记到 RuntimeProbeRegistry；不建对象、不 Hook、不改产品、不写盘。
//   · [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] 自动注册；ShellRuntimeProbe.Enabled（WF_RUNTIME_DIR 非空）才注册；
//     未设环境变量 ⇒ 一个 lambda 都不登记（零常驻开销）。可重复调用 RegisterAll()，幂等。
//   · 所有 resolver 每次调用都重新取「当前那一份」控件树：SettingsWindow.Open/Build、PlayerProfileWindow.Open/Build、
//     AvatarTab/TitleTab/AchievementsMenu/BattleLogTab 的 RebuildRows 都会重建子节点；本文件绝不缓存 Transform。
//   · 找不到 / 对象未创建 / 窗口没开 / 行数不够 / 首次下拉列表尚未克隆 ⇒ 返回 null，由 ShellRuntimeProbe 记 unresolved，不猜替身。
//   · 键的取值是「该节点自身或其后代里第一颗视觉组件」：Node=GameObject/Transform（看显隐/矩形）；Vis=Label / ImageQuad /
//     TMP_Text / Image / RawImage / Graphic / Renderer（看文本/材质/tint/font/灰化）。二者都只做 Transform.Find / GetComponent 读取。
//   · 路径真值出处（只读对照，不在此重复抄数）：
//       Shell/SettingsWindow.cs   Build/BuildTabs/BuildGeneralPage/BuildAudioPage/BuildGraphicsPage/BuildBuildSupportPage 等
//       Shell/PlayerProfileWindow.cs Build/BuildTabBar/BuildPages
//       Shell/ProfileTab.cs       BuildTopRow/BuildPlayerInfo/BuildRanking/BuildRankCard/BuildEvents/BuildNameWindow
//       Shell/AvatarTab.cs / TitleTab.cs / AchievementsMenu.cs / BattleLogTab.cs / MatchLogRow.cs
//       Shell/MenuDraw.cs（Node / Rect / Nine / Text 的 GameObject 名 = 传入的 name）
//   · 本文件只读、只新增；未改动 ShellRuntimeProbe.cs / wf_runtime_*.py / 产品源码 / 账本。
using System;
using System.Collections.Generic;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>账号界面（设置 D3 · 账户登录 A6 · 个人资料 D4）复刻侧语义键表。只读、延迟解析、幂等。</summary>
    public static class AccountProfileProbeMap
    {
        // ============================================================ 数量常量（键表 / 场景 / 说明文档三处共用口径）
        public const int AvatarCellCount = 15;       // 头像页首屏 5 列 × 3 行（AvatarTab.Columns=5；节点名 Avatar Item Small_0..）
        public const int TitleCellCount = 12;        // 头衔页首屏 3 列 × 4 行（TitleTab 网格；节点名 TitleDrawer_0..）
        public const int AchievementCellCount = 8;   // 成就页 2 列 × 4 行（AchievementsMenu.Columns=2；节点名 Achievement Container，动态重建）
        public const int BattleLogRowCount = 6;      // 战斗记录首屏典型 3 行；登记 0..5 供不同分辨率/行高状态（行节点名 Match Log，动态重建）
        public const int RankSealCount = 4;          // 当前排名卡封印颗数 = MainMenuRuntime.RankedSealFallbackCount（复刻自定演示颗数）

        public const string SettingsRootName = "Main Menu Settings Window";
        public const string ProfileRootName = "Player Profile Window";

        static bool _registered;
        static readonly object Gate = new object();
        static readonly List<string> _keys = new List<string>();
        static readonly HashSet<string> _keySet = new HashSet<string>();

        /// <summary>本轮实际登记到 RuntimeProbeRegistry 的键（去重、稳定序）。</summary>
        public static List<string> RegisteredKeys { get { lock (Gate) return new List<string>(_keys); } }
        public static int RegisteredCount { get { lock (Gate) return _keys.Count; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoRegister()
        {
            try
            {
                if (!ShellRuntimeProbe.Enabled) return;      // 未设 WF_RUNTIME_DIR ⇒ 不登记（零影响）
                RegisterAll();
            }
            catch { /* 探针注册绝不影响游戏启动 */ }
        }

        /// <summary>幂等注册全部键。重复调用不会重复登记；返回本次/累计已登记键数。</summary>
        public static int RegisterAll()
        {
            lock (Gate)
            {
                if (_registered) return _keys.Count;
                RegisterSettings();
                RegisterAccountAndLogin();
                RegisterProfileWindowAndTabs();
                RegisterProfileTab();
                RegisterAvatars();
                RegisterTitles();
                RegisterAchievements();
                RegisterBattleLog();
                RegisterRenameWindow();
                _registered = true;
                return _keys.Count;
            }
        }

        // ============================================================ 根句柄（不缓存；每次取产品当前那份）
        static Transform SettingsT()
        {
            try
            {
                SettingsWindow w = SettingsWindow.Instance;
                if (w != null) return w.transform;
            }
            catch { }
            return FindSceneRoot(SettingsRootName);
        }

        static Transform ProfileT()
        {
            try
            {
                PlayerProfileWindow w = PlayerProfileWindow.LastOpened;
                if (w != null) return w.transform;
            }
            catch { }
            return FindSceneRoot(ProfileRootName);
        }

        /// <summary>兜底：在场景根里按名字找（含未激活）。只读；只找 parent==null 的根，避免匹配到同名子件。</summary>
        static Transform FindSceneRoot(string rootName)
        {
            try
            {
                Transform[] all = UObject.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (all == null) return null;
                for (int i = 0; i < all.Length; i++)
                {
                    Transform t = all[i];
                    if (t == null) continue;
                    if (t.parent == null && t.name == rootName) return t;
                }
            }
            catch { }
            return null;
        }

        // ============================================================ 登记原语
        static void Remember(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_keySet.Add(key)) _keys.Add(key);
        }

        /// <summary>登记一个普通节点（Transform 组件；snapshot 会带 active / RectTransform 几何）。</summary>
        static void AddNode(string key, Func<Transform> root, string path)
        {
            Remember(key);
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try
                {
                    Transform r = root();
                    if (r == null) return null;
                    Transform t = string.IsNullOrEmpty(path) ? r : r.Find(path);
                    if (t == null) return null;
                    return new Component[] { t };
                }
                catch { return null; }
            }));
        }

        /// <summary>登记一个动态节点（解析器自己返回 GameObject）。</summary>
        static void AddNodeGo(string key, Func<GameObject> finder)
        {
            Remember(key);
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try
                {
                    GameObject go = finder != null ? finder() : null;
                    if (go == null) return null;
                    return new Component[] { go.transform };
                }
                catch { return null; }
            }));
        }

        /// <summary>登记一个「视觉」节点：路径命中后取该 GO 自身或后代第一颗可读视觉组件。</summary>
        static void AddVis(string key, Func<Transform> root, string path)
        {
            Remember(key);
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try
                {
                    Transform r = root();
                    if (r == null) return null;
                    Transform t = string.IsNullOrEmpty(path) ? r : r.Find(path);
                    if (t == null) return null;
                    Component v = PickVisual(t.gameObject);
                    return v == null ? null : new Component[] { v };
                }
                catch { return null; }
            }));
        }

        static void AddVisGo(string key, Func<GameObject> finder)
        {
            Remember(key);
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try
                {
                    GameObject go = finder != null ? finder() : null;
                    if (go == null) return null;
                    Component v = PickVisual(go);
                    return v == null ? null : new Component[] { v };
                }
                catch { return null; }
            }));
        }

        /// <summary>自身优先、后代兜底地取第一颗视觉组件。只读 GetComponent/GetComponentInChildren。</summary>
        static Component PickVisual(GameObject go)
        {
            if (go == null) return null;
            try
            {
                Component c = go.GetComponent<Label>(); if (c != null) return c;
                c = go.GetComponent<ImageQuad>(); if (c != null) return c;
                c = go.GetComponent<TMPro.TMP_Text>(); if (c != null) return c;
                c = go.GetComponent<UnityEngine.UI.Image>(); if (c != null) return c;
                c = go.GetComponent<UnityEngine.UI.RawImage>(); if (c != null) return c;
                c = go.GetComponent<UnityEngine.UI.Graphic>(); if (c != null) return c;
                c = go.GetComponent<Renderer>(); if (c != null) return c;
                c = go.GetComponentInChildren<Label>(true); if (c != null) return c;
                c = go.GetComponentInChildren<ImageQuad>(true); if (c != null) return c;
                c = go.GetComponentInChildren<TMPro.TMP_Text>(true); if (c != null) return c;
                c = go.GetComponentInChildren<UnityEngine.UI.Graphic>(true); if (c != null) return c;
                c = go.GetComponentInChildren<Renderer>(true); if (c != null) return c;
            }
            catch { }
            return null;
        }

        /// <summary>按名字取第 ordinal 个同名直接子节点（战斗记录行 / 成就格都叫同名）。只读。</summary>
        static GameObject NthChild(Transform parent, string expectedName, int ordinal)
        {
            if (parent == null || ordinal < 0) return null;
            int seen = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c == null) continue;
                if (!string.IsNullOrEmpty(expectedName) && c.name != expectedName) continue;
                if (seen == ordinal) return c.gameObject;
                seen++;
            }
            return null;
        }

        static Transform FindNth(Transform parent, string expectedName, int ordinal)
        {
            GameObject go = NthChild(parent, expectedName, ordinal);
            return go != null ? go.transform : null;
        }

        static Transform ProfileChild(string pathUnderWindow)
        {
            Transform p = ProfileT();
            if (p == null) return null;
            try { return p.Find(pathUnderWindow); } catch { return null; }
        }

        static GameObject ChildNamed(Transform t, string name)
        {
            if (t == null) return null;
            Transform c = t.Find(name);
            return c != null ? c.gameObject : null;
        }

        // ============================================================ D3 · 设置窗外壳 / 页签
        const string PWin = "Menu Area";
        const string PTabs = "Menu Area/Mask Tabs buttons/Tab Buttons";
        const string PGeneral = "Menu Area/General Tab";
        const string PMedia = "Menu Area/Media Tab";
        const string PAccount = "Menu Area/Account Tab";
        const string PGraphics = "Menu Area/Graphics Tab";
        const string PSupport = "Menu Area/Support Tab";
        const string PLogin = "Menu Area/Account Tab/Login Window";

        static void RegisterSettings()
        {
            Func<Transform> S = SettingsT;

            // ---- 窗外壳
            AddNodeGo("d3.window.root", () => { Transform t = SettingsT(); return t != null ? t.gameObject : null; });
            AddVis("d3.window.shade", S, "Menu Dark Background");
            AddNode("d3.window.area", S, PWin);
            AddNode("d3.window.mask", S, PWin + "/Mask");
            AddVis("d3.window.fill", S, PWin + "/Background fill");
            AddVis("d3.window.close", S, PWin + "/Generic Close Button");
            AddVis("d3.window.close.icon", S, PWin + "/Generic Close Button/Icon");
            AddNode("d3.window.close.hit", S, PWin + "/Generic Close Button/Hit");
            AddNode("d3.window.tabs.mask", S, "Menu Area/Mask Tabs buttons");
            AddNode("d3.window.tabs.bar", S, PTabs);

            // ---- 五页签：原版名 General/Media/Account/Graphics/Support；复刻节点名 General/Audio/Account/Graphics/Support
            //     按钮三件套 = button_bg(ImageQuad，选中换贴图) / Icon(ImageQuad) / Tab Toggle Title(Label)
            string[] tabKeys = { "general", "media", "account", "graphics", "support" };
            string[] tabNodes = { "General", "Audio", "Account", "Graphics", "Support" };
            for (int i = 0; i < tabKeys.Length; i++)
            {
                string k = "d3.tab." + tabKeys[i];
                string b = PTabs + "/" + tabNodes[i];
                AddNode(k + ".root", S, b);
                AddVis(k + ".bg", S, b + "/button_bg");
                AddVis(k + ".icon", S, b + "/Icon");
                AddVis(k + ".title", S, b + "/Tab Toggle Title");
                AddNode(k + ".hit", S, b + "/Hit");
            }

            // ---- 五个内容页根 + 页标题
            string[] pageKeys = { "general", "media", "account", "graphics", "support" };
            string[] pages = { PGeneral, PMedia, PAccount, PGraphics, PSupport };
            for (int i = 0; i < pageKeys.Length; i++)
            {
                AddNode("d3.content." + pageKeys[i] + ".root", S, pages[i]);
                AddVis("d3.content." + pageKeys[i] + ".title", S, pages[i] + "/Tab Title");
            }

            // ---- General 页
            AddVis("d3.general.version", S, PGeneral + "/VersionText");
            string lang = PGeneral + "/Language Selector";
            AddNode("d3.general.lang.root", S, lang);
            AddNode("d3.general.lang.field", S, lang + "/LanguagesDropdown");
            AddVis("d3.general.lang.bg", S, lang + "/LanguagesDropdown/bg");
            AddVis("d3.general.lang.caption", S, lang + "/LanguagesDropdown/Label");
            AddVis("d3.general.lang.arrow", S, lang + "/LanguagesDropdown/Arrow");
            AddNode("d3.general.lang.template", S, lang + "/LanguagesDropdown/Template");
            AddNode("d3.general.lang.list", S, lang + "/LanguagesDropdown/Dropdown List");      // 首开后才有；未开 ⇒ unresolved
            AddVis("d3.general.lang.list.bg", S, lang + "/LanguagesDropdown/Dropdown List/bg");
            AddNode("d3.general.lang.list.viewport", S, lang + "/LanguagesDropdown/Dropdown List/Viewport");
            AddNode("d3.general.lang.list.content", S, lang + "/LanguagesDropdown/Dropdown List/Viewport/Content");
            AddVis("d3.general.lang.label", S, lang + "/SelectLanguageText");
            AddNode("d3.general.lang.hit", S, lang + "/LanguageHit");

            // General 复选行：Toggle=方框底、CheckMark=勾（仅 on 时 active）、Label、HitBox/HitLabel
            RegisterSettingToggle(S, "d3.general.bots", PGeneral + "/Disable Bots");
            RegisterSettingToggle(S, "d3.general.notifications", PGeneral + "/Disable Notifications");   // 复刻 PC 恒 inactive；保留键用于证明它确实没显示
            RegisterSettingToggle(S, "d3.general.touch", PGeneral + "/Touch Input");

            // General 底部两钮
            RegisterBigButton(S, "d3.general.redeem", PGeneral + "/Redeem Code");
            RegisterBigButton(S, "d3.general.exit", PGeneral + "/Close Game Button");

            // ---- Media 页（原版 Media Tab）· 三条音量滑条
            RegisterAudioRow(S, "d3.media.music", PMedia + "/Audio Settings/Music Container", "slider_vol0");
            RegisterAudioRow(S, "d3.media.fx", PMedia + "/Audio Settings/FX Container", "slider_vol1");
            RegisterAudioRow(S, "d3.media.voice", PMedia + "/Audio Settings/Voiceovers Container", "slider_vol2");

            // Media · 窗口模式下拉（PC 档可见）
            string vis = PMedia + "/Visual Settings";
            string wm = vis + "/WindowMode Selector";
            AddNode("d3.media.window_mode.root", S, wm);
            AddVis("d3.media.window_mode.rowlabel", S, wm + "/Label");
            AddNode("d3.media.window_mode.field", S, wm + "/Dropdown");
            AddVis("d3.media.window_mode.bg", S, wm + "/Dropdown/bg");
            AddVis("d3.media.window_mode.caption", S, wm + "/Dropdown/Label");
            AddVis("d3.media.window_mode.arrow", S, wm + "/Dropdown/Arrow");
            AddNode("d3.media.window_mode.template", S, wm + "/Dropdown/Template");
            AddNode("d3.media.window_mode.list", S, wm + "/Dropdown/Dropdown List");             // 首开后才有
            AddVis("d3.media.window_mode.list.bg", S, wm + "/Dropdown/Dropdown List/bg");
            AddNode("d3.media.window_mode.list.viewport", S, wm + "/Dropdown/Dropdown List/Viewport");
            AddNode("d3.media.window_mode.list.content", S, wm + "/Dropdown/Dropdown List/Viewport/Content");
            AddNode("d3.media.window_mode.hit", S, wm + "/Hit");

            // ---- Graphics 页
            string q = PGraphics + "/Quality Selector";
            string qf = q + "/Quality DropDown";
            AddNode("d3.graphics.quality.root", S, qf);
            AddVis("d3.graphics.quality.bg", S, qf);                 // 复刻：Quality DropDown 自身即 ImageQuad（底图+绿 tint）
            AddVis("d3.graphics.quality.arrow", S, qf + "/Arrow");
            AddVis("d3.graphics.quality.caption", S, q + "/Quality Value");       // 当前档名（Label）
            AddVis("d3.graphics.quality.rowlabel", S, q + "/Quality selector text");
            AddNode("d3.graphics.quality.template", S, qf + "/Template");
            AddNode("d3.graphics.quality.list", S, qf + "/Dropdown List");        // 首开后才有
            AddVis("d3.graphics.quality.list.bg", S, qf + "/Dropdown List/bg");
            AddNode("d3.graphics.quality.list.viewport", S, qf + "/Dropdown List/Viewport");
            AddNode("d3.graphics.quality.list.content", S, qf + "/Dropdown List/Viewport/Content");
            AddNode("d3.graphics.quality.hit", S, q + "/QualityHit");

            string tih = PGraphics + "/Text In Hand Selector";
            string tihf = tih + "/Text in Hand DropDown";
            AddNode("d3.graphics.text_in_hand.root", S, tih);
            AddNode("d3.graphics.text_in_hand.field", S, tihf);
            AddVis("d3.graphics.text_in_hand.bg", S, tihf + "/bg");
            AddVis("d3.graphics.text_in_hand.arrow", S, tihf + "/Arrow");
            AddVis("d3.graphics.text_in_hand.caption", S, tihf + "/Label");
            AddVis("d3.graphics.text_in_hand.rowlabel", S, tih + "/Quality selector text");   // 复刻该行说明文字沿用此名
            AddNode("d3.graphics.text_in_hand.template", S, tihf + "/Template");
            AddNode("d3.graphics.text_in_hand.list", S, tihf + "/Dropdown List");
            AddNode("d3.graphics.text_in_hand.hit", S, tih + "/TextInHandHit");

            AddNode("d3.graphics.scroll.root", S, PGraphics + "/Scroll View");
            AddNode("d3.graphics.scroll.viewport", S, PGraphics + "/Scroll View/Viewport");
            string gc = PGraphics + "/Scroll View/Viewport/Content";
            AddNode("d3.graphics.scroll.content", S, gc);
            // 四颗复选行在 Content 下、由 RebuildGfxRows 每次清空重建 —— resolver 每次重新 Find。
            RegisterSettingToggle(S, "d3.graphics.small_screen", gc + "/Small Screen UI");
            RegisterSettingToggle(S, "d3.graphics.auto_zoom", gc + "/Auto Zoom");
            RegisterSettingToggle(S, "d3.graphics.super_sampling", gc + "/Use super sampling");
            RegisterSettingToggle(S, "d3.graphics.vsync", gc + "/VSync");

            string fps = gc + "/FPS Limit";
            AddNode("d3.graphics.fps.root", S, fps);
            AddVis("d3.graphics.fps.title", S, fps + "/Title");
            AddNode("d3.graphics.fps.slider", S, fps + "/FPS Slider");
            AddVis("d3.graphics.fps.bg", S, fps + "/FPS Slider/Background");
            AddVis("d3.graphics.fps.fill", S, fps + "/FPS Slider/Fill");
            AddVis("d3.graphics.fps.handle", S, fps + "/FPS Slider/Handle");
            AddVis("d3.graphics.fps.tick30", S, fps + "/FPS Slider/30 FPS");
            AddVis("d3.graphics.fps.tick60", S, fps + "/FPS Slider/60 FPS");
            AddVis("d3.graphics.fps.tick_unlimited", S, fps + "/FPS Slider/Unlimited");
            AddNode("d3.graphics.fps.hit", S, fps + "/Hit");
            AddNode("d3.graphics.fps.handle_hit", S, fps + "/Handle Hit");

            // ---- Support 页（复刻按 PC 平台档：FAQ/联系/邮箱/隐私 可见，Helpshift/mobile/ToS 关）
            AddVis("d3.support.faq_text", S, PSupport + "/Faq Text");
            RegisterSupportButton(S, "d3.support.faq_button", PSupport + "/Faq Button");
            AddVis("d3.support.contact_text", S, PSupport + "/Contact Text");
            RegisterSupportButton(S, "d3.support.contact_button", PSupport + "/Contact Button");
            RegisterSupportButton(S, "d3.support.support_button", PSupport + "/Support Button");
            AddVis("d3.support.email_text", S, PSupport + "/Email Text");
            AddNode("d3.support.bottom_links", S, PSupport + "/bottom links");
            AddVis("d3.support.terms.root", S, PSupport + "/bottom links/Terms of Service");
            AddVis("d3.support.terms.text", S, PSupport + "/bottom links/Terms of Service/Terms of Service Text");
            AddVis("d3.support.terms.icon", S, PSupport + "/bottom links/Terms of Service/External Link Icon");
            AddVis("d3.support.privacy.root", S, PSupport + "/bottom links/Privacy Policy");
            AddVis("d3.support.privacy.icon", S, PSupport + "/bottom links/Privacy Policy/External Link Icon");
            AddVis("d3.support.privacy.label", S, PSupport + "/bottom links/Privacy Policy/Privacy Policy Button/Button Text");
            AddVis("d3.support.faq_mobile", S, PSupport + "/Faq Text Mobile");
            AddVis("d3.support.email_mobile", S, PSupport + "/Email Text Mobile");
        }

        /// <summary>复选行四件套：root / toggle(方框底) / check(勾；off 时 inactive) / label / 命中点。</summary>
        static void RegisterSettingToggle(Func<Transform> root, string key, string path)
        {
            AddNode(key + ".root", root, path);
            AddVis(key + ".toggle", root, path + "/Toggle");
            AddVis(key + ".check", root, path + "/CheckMark");
            AddVis(key + ".label", root, path + "/Label");
            // General 行 = 两个分离命中点 HitBox/HitLabel；Graphics 行 = 整行一个 Hit（不登记不存在的键）
            if (key.StartsWith("d3.graphics.", StringComparison.Ordinal))
            {
                AddNode(key + ".hit", root, path + "/Hit");
            }
            else
            {
                AddNode(key + ".hit_box", root, path + "/HitBox");
                AddNode(key + ".hit_label", root, path + "/HitLabel");
            }
        }

        static void RegisterBigButton(Func<Transform> root, string key, string path)
        {
            AddNode(key + ".root", root, path);
            AddVis(key + ".bg", root, path + "/bg");
            AddVis(key + ".label", root, path + "/Button Text");
            AddNode(key + ".hit", root, path + "/Hit");
        }

        static void RegisterSupportButton(Func<Transform> root, string key, string path)
        {
            AddNode(key + ".root", root, path);
            AddVis(key + ".bg", root, path + "/bg");
            AddVis(key + ".label", root, path + "/Button Text");
            AddNode(key + ".hit", root, path + "/Hit");
            AddVis(key + ".icon", root, path + "/External Link Icon");
        }

        static void RegisterAudioRow(Func<Transform> root, string key, string rowPath, string sliderName)
        {
            AddNode(key + ".root", root, rowPath);
            AddVis(key + ".label", root, rowPath + "/Label");
            string sp = rowPath + "/" + sliderName;
            AddNode(key + ".slider", root, sp);
            AddVis(key + ".bg", root, sp + "/slider_bg");
            AddVis(key + ".fill", root, sp + "/slider_fill");
            AddVis(key + ".handle", root, sp + "/slider_handle");
            AddNode(key + ".hit", root, rowPath + "/Hit");
            AddNode(key + ".handle_hit", root, rowPath + "/Handle Hit");
        }

        // ============================================================ A6 · 账户页 + 登录窗（都在设置窗 Account Tab 下）
        static void RegisterAccountAndLogin()
        {
            Func<Transform> S = SettingsT;

            AddVis("d3.account.pid.root", S, PAccount + "/Player Id");
            AddVis("d3.account.pid.label", S, PAccount + "/Player Id/Label");
            AddVis("d3.account.pid.icon", S, PAccount + "/Player Id/External Link Icon");

            string form = PAccount + "/Account Form";
            AddNode("d3.account.form", S, form);
            AddVis("d3.account.email.label", S, form + "/EmailText");
            RegisterInput(S, "d3.account.email", form + "/InputEmail");
            AddVis("d3.account.password.label", S, form + "/PasswordText");
            RegisterInput(S, "d3.account.password", form + "/InputPassword");
            RegisterLink(S, "d3.account.reset", form + "/Reset Password");
            RegisterLink(S, "d3.account.forgot", form + "/Forgot Password");
            AddVis("d3.account.error", S, form + "/Error Message");

            AddNode("d3.account.newsletter.root", S, PAccount + "/Subscribe Newsletter");
            AddVis("d3.account.newsletter.label", S, PAccount + "/Subscribe Newsletter/Label");
            AddNode("d3.account.newsletter.hit", S, PAccount + "/Subscribe Newsletter/Hit");

            string social = PAccount + "/Social Media Links";
            AddNode("d3.account.social.root", S, social);
            string[] socNodes = { "Discord Button", "IG Button", "Facebook Button", "Twitter Button", "Youtube Button" };
            string[] socKeys = { "discord", "instagram", "facebook", "twitter", "youtube" };
            for (int i = 0; i < socNodes.Length; i++)
            {
                string k = "d3.account.social." + socKeys[i];
                string p = social + "/" + socNodes[i];
                AddNode(k + ".root", S, p);
                AddVis(k + ".image", S, p + "/Image");
                AddVis(k + ".text", S, p + "/Button Text");      // 复刻照原版恒关；保留键证明它 inactive
                AddNode(k + ".hit", S, p + "/Hit");
            }

            string btns = PAccount + "/Buttons";
            AddNode("d3.account.buttons", S, btns);
            // 注意：复刻未注册态那颗的节点名带一个尾随空格 "Login Button "（AcLoginBtnName）—— 原样照真实节点名登记
            RegisterBigButton(S, "d3.account.btn.register", btns + "/Unregistered Buttons/Register Button");
            RegisterBigButton(S, "d3.account.btn.login_disabled", btns + "/Unregistered Buttons/Login Button ");
            RegisterBigButton(S, "d3.account.btn.twitch", btns + "/Twitch Button");
            RegisterBigButton(S, "d3.account.btn.delete", btns + "/Delete Button");
            RegisterBigButton(S, "d3.account.btn.switch", btns + "/Registered Buttons/Switch Account Button");
            RegisterBigButton(S, "d3.account.btn.logout", btns + "/Registered Buttons/Logout Button");
            AddNode("d3.account.unregistered", S, btns + "/Unregistered Buttons");
            AddNode("d3.account.registered", S, btns + "/Registered Buttons");

            // ---- 登录窗 BasicLoginWithEmailWindow（复刻：Account Tab 子节点 "Login Window"，出厂 SetActive(false)）
            AddNode("d3.login.root", S, PLogin);
            AddVis("d3.login.filler", S, PLogin + "/Backgroun filler");          // 产品节点名原样（Backgroun）
            AddVis("d3.login.panel", S, PLogin + "/Generic Popup Background");
            AddNode("d3.login.mask", S, PLogin + "/Mask");
            AddVis("d3.login.fill", S, PLogin + "/Mask/Background fill");
            AddVis("d3.login.email.label", S, PLogin + "/EmailText");
            RegisterInput(S, "d3.login.email", PLogin + "/InputEmail");
            AddVis("d3.login.password.label", S, PLogin + "/PasswordText");
            RegisterInput(S, "d3.login.password", PLogin + "/InputPassword");
            RegisterLink(S, "d3.login.forgot", PLogin + "/Forgot Password");
            string box = PLogin + "/ErrorMensajeContainer";                      // 产品节点名原样（Mensaje）
            AddNode("d3.login.errorbox", S, box);
            AddVis("d3.login.loading", S, box + "/Animated Loading Image");
            AddVis("d3.login.cog", S, box + "/Animated Loading Image/Cog");
            AddVis("d3.login.error", S, box + "/Error Message");
            RegisterBigButton(S, "d3.login.submit", PLogin + "/Login Button");
            AddVis("d3.login.close", S, PLogin + "/Generic Close Button Green");
            AddVis("d3.login.close.icon", S, PLogin + "/Generic Close Button Green/Icon");
            AddNode("d3.login.close.hit", S, PLogin + "/Generic Close Button Green/Hit");
        }

        static void RegisterInput(Func<Transform> root, string key, string path)
        {
            AddNode(key + ".input", root, path);
            AddVis(key + ".bg", root, path + "/bg");
            AddVis(key + ".placeholder", root, path + "/Text Area/Placeholder");
            AddVis(key + ".text", root, path + "/Text Area/Text");
            AddNode(key + ".hit", root, path + "/Hit");
        }

        static void RegisterLink(Func<Transform> root, string key, string path)
        {
            AddNode(key + ".root", root, path);
            AddVis(key + ".label", root, path + "/Text");
            AddNode(key + ".hit", root, path + "/Hit");
        }

        // ============================================================ D4 · 资料窗外壳 / 页签 / 六页
        const string PProfileArea = "Menu Area/Tab  Area";                  // 产品节点名两个空格（Tab  Area）
        const string PProfileContent = "Menu Area/Tab  Area/Tab Content";
        const string PProfileTab = "Menu Area/Tab  Area/Tab Content/Profile Tab";
        const string PAvatarTab = "Menu Area/Tab  Area/Tab Content/Avatar Tab";
        const string PTitleTab = "Menu Area/Tab  Area/Tab Content/Title Tab";
        const string PBattleTab = "Menu Area/Tab  Area/Tab Content/Battle Log Tab";
        const string PAchvTab = "Menu Area/Tab  Area/Tab Content/Trophies Tab";
        const string PRankingTab = "Menu Area/Tab  Area/Tab Content/Ranking Tab";

        static void RegisterProfileWindowAndTabs()
        {
            Func<Transform> P = ProfileT;
            AddNodeGo("d4.profile.window", () => { Transform t = ProfileT(); return t != null ? t.gameObject : null; });
            AddVis("d4.profile.shade", P, "Menu Dark Background");
            AddNode("d4.profile.menu_area", P, PWin);
            AddNode("d4.profile.tabarea", P, PProfileArea);
            AddNode("d4.profile.content", P, PProfileContent);
            AddNode("d4.profile.tabbar", P, "Menu Area/Tab Buttons");
            AddVis("d4.profile.close", P, PProfileArea + "/Generic Close Button Orange");
            AddNode("d4.profile.close.hit", P, PProfileArea + "/Generic Close Button Orange/Hit");

            // 左侧页签按钮：节点名照产品 Tabs[]；短键用于稳定语义
            string[] keys = { "profile", "avatar", "title", "battlelog", "achievements", "ranked" };
            string[] nodes = { "Profile Button", "Avatar Button", "Title Button", "Battle Log Button", "Trophies", "Ranked" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = "d4.profile.tab." + keys[i];
                string b = "Menu Area/Tab Buttons/" + nodes[i];
                AddNode(k + ".root", P, b);
                AddVis(k + ".bg", P, b + "/button_bg");
                AddVis(k + ".icon", P, b + "/Icon");
                AddVis(k + ".title", P, b + "/Tab Toggle Title");
                AddNode(k + ".hit", P, b + "/Hit");
            }

            // 六个页根：前五页是原版五页；Ranking Tab 是复刻 RankedTab 占位页（Tabs 里 Ranked 按钮复刻自己 SetActive(false)）
            AddNode("d4.profile.page.profile.root", P, PProfileTab);
            AddNode("d4.profile.page.avatar.root", P, PAvatarTab);
            AddNode("d4.profile.page.title.root", P, PTitleTab);
            AddNode("d4.profile.page.battlelog.root", P, PBattleTab);
            AddNode("d4.profile.page.achievements.root", P, PAchvTab);
            AddNode("d4.profile.page.ranked.root", P, PRankingTab);
        }

        // ---- ProfileTab（资料主页：身份头 / 排名两卡 / 三块精通 / 改名浮层）
        static void RegisterProfileTab()
        {
            Func<Transform> P = ProfileT;
            string info = PProfileTab + "/Player Info";

            // 身份头（国际服无联盟档 / 有联盟档 两套节点都在树里，产品按实际状态显隐）
            AddVis("d4.profile.head.avatar_art", P, info + "/Avatar Item Small/Image Container/Image");
            AddVis("d4.profile.head.avatar_border", P, info + "/Avatar Item Small/Image Container/Border");
            AddVis("d4.profile.head.avatar_highlight", P, info + "/Avatar Item Small/Image Container/Highlight");
            AddNode("d4.profile.head.avatar_hit", P, info + "/AvatarHit");
            AddVis("d4.profile.head.avatar_name", P, info + "/Avatar Item Small/Avatar Name");
            AddVis("d4.profile.head.player_id", P, PProfileTab + "/PlayerId/playerIdText");

            string noAlli = info + "/Info Section without Alliance/Name and Title Holder";
            AddVis("d4.profile.head.player_name", P, noAlli + "/NameHolder/Player Name");
            AddVis("d4.profile.head.player_title", P, noAlli + "/Player Title");
            AddVis("d4.profile.head.edit_name.icon", P, noAlli + "/NameHolder/Edit Name Button/Icon");
            AddNode("d4.profile.head.edit_name.hit", P, noAlli + "/NameHolder/EditNameHit");

            string withAlli = info + "/Info Section with Alliance";
            AddVis("d4.profile.head_with_alliance.player_name", P, withAlli + "/Name and Title Holder/Player Name");
            AddVis("d4.profile.head_with_alliance.player_title", P, withAlli + "/Name and Title Holder/Player Title");
            AddVis("d4.profile.head_with_alliance.edit_name.icon", P, withAlli + "/Name and Title Holder/Edit Name Button/Icon");
            AddVis("d4.profile.head_with_alliance.alliance_name", P, withAlli + "/Alliance Info/Alliance Name");
            AddVis("d4.profile.head_with_alliance.alliance_rating", P, withAlli + "/Alliance Info/Alliance Rating Display/Individual rating value");
            AddVis("d4.profile.head.level", P, info + "/Player Level/Player Level Text");

            // ---- 排名两卡。注意：BuildRankCard 每次 Build 都会重建 "Ranking" 子树；resolver 每次重新 Find。
            string rank = PProfileTab + "/Ranking";
            AddNode("d4.rank.root", P, rank);
            RegisterRankCardCommon(P, "d4.rank.current", rank + "/Current Rank");
            // Current 的封印条（仅非传奇档画 4 颗；全部未点亮，全是 Empty 占位 —— 复刻自定演示颗数，非原版进度真值）
            string seals = rank + "/Current Rank/Content/footer/MainRating/Mission Milestones Progress";
            AddNode("d4.rank.current.seals.root", P, seals);
            AddNode("d4.rank.current.seals.steps", P, seals + "/steps");
            for (int i = 0; i < RankSealCount; i++)
            {
                string sealName = i == 0 ? "RankedSealStep" : "RankedSealStep (" + (i + 1) + ")";
                AddNode("d4.rank.current.seals.step" + i, P, seals + "/steps/" + sealName);
                AddVis("d4.rank.current.seals.step" + i + ".empty", P, seals + "/steps/" + sealName + "/Empty");
            }
            AddNode("d4.rank.current.main_rating", P, rank + "/Current Rank/Content/footer/MainRating");
            AddNode("d4.rank.current.global_rating", P, rank + "/Current Rank/Content/footer/MainRating/Global Rating");
            AddVis("d4.rank.current.global_rating.value", P, rank + "/Current Rank/Content/footer/MainRating/Global Rating/Individual rating value");
            AddNode("d4.rank.current.footer", P, rank + "/Current Rank/Content/footer");
            AddVis("d4.rank.current.highest_faction_rating", P, rank + "/Current Rank/Content/footer/Highest Faction Rating/Rating Text/Individual rating value");

            RegisterRankCardCommon(P, "d4.rank.highest", rank + "/Highest Rank");
            AddNode("d4.rank.highest.main_rating", P, rank + "/Highest Rank/Content/footer/MainRating");
            // 传奇支才有（BuildLegendaryPointsRow 仅在 legendary 时调用）；非传奇档以下四键 unresolved 属预期
            AddVis("d4.rank.highest.legendary_title", P, rank + "/Highest Rank/Content/legendary title");
            AddVis("d4.rank.highest.legendary_counter", P, rank + "/Highest Rank/Content/Legendarey Counter");
            AddVis("d4.rank.highest.legendary_counter.icon", P, rank + "/Highest Rank/Content/Legendarey Counter/Rating Text/Main Icon");
            AddVis("d4.rank.highest.legendary_counter.value", P, rank + "/Highest Rank/Content/Legendarey Counter/Rating Text/Individual rating value");

            // 传奇专用的另一张卡（复刻结构照 prefab 建但本地无段位数据 ⇒ 整卡出厂关；与 Highest Rank 互斥）
            string leg = rank + "/Legendary Display Profile";
            AddNode("d4.rank.legendary_display.root", P, leg);
            AddVis("d4.rank.legendary_display.bg", P, leg + "/Generic Window Red Background Small");
            AddVis("d4.rank.legendary_display.division_image", P, leg + "/Content/DivisionImage");
            AddVis("d4.rank.legendary_display.legendary_title", P, leg + "/Content/legendary title");
            AddVis("d4.rank.legendary_display.counter.value", P, leg + "/Content/Legendary Counter/Rating Text/Individual rating value");
            // 三档奖杯行（原版名 Gold/Silver/Bronze；每行两颗字 = Victories number / Victories text）
            string[] trophyNames = { "Gold", "Silver", "Bronze" };
            string[] trophyKeys = { "gold", "silver", "bronze" };
            for (int i = 0; i < trophyNames.Length; i++)
            {
                string row = leg + "/Content/Player Profile Ranked Trophies " + trophyNames[i];
                AddNode("d4.rank.legendary_display.trophy_" + trophyKeys[i] + ".root", P, row);
                AddVis("d4.rank.legendary_display.trophy_" + trophyKeys[i] + ".num", P, row + "/Victories number");
                AddVis("d4.rank.legendary_display.trophy_" + trophyKeys[i] + ".text", P, row + "/Victories text");
                AddVis("d4.rank.legendary_display.trophy_" + trophyKeys[i] + ".icon", P, row + "/Icon");
            }

            // ---- Events：战将精通 / 最高锻造厂等级 / 当前战役（注意 Warlord 节点名中间两个空格）
            string ev = PProfileTab + "/Events";
            AddNode("d4.profile.events.root", P, ev);
            RegisterProfileEvent(P, "d4.profile.events.warlord", ev + "/Warlord  Mastery Container");
            RegisterProfileEvent(P, "d4.profile.events.forge", ev + "/Forge Profile Container");
            RegisterProfileEvent(P, "d4.profile.events.campaign", ev + "/Campaign Profile Container");
        }

        static void RegisterRankCardCommon(Func<Transform> P, string k, string cardPath)
        {
            AddNode(k + ".card", P, cardPath);
            AddVis(k + ".bg", P, cardPath + "/Generic Window Red Background Small");
            AddNode(k + ".content", P, cardPath + "/Content");
            AddVis(k + ".title", P, cardPath + "/Content/Title");
            AddVis(k + ".title_bg", P, cardPath + "/Content/RankTitleBG");
            AddVis(k + ".division_text", P, cardPath + "/Content/DivisionText");
            AddVis(k + ".division_image", P, cardPath + "/Content/DivisionImage");
            AddVis(k + ".division_image.rank_image", P, cardPath + "/Content/DivisionImage/RankImage");   // 出厂 inactive
            AddNode(k + ".leaderboard_button", P, cardPath + "/LeaderboardButton");                       // 出厂 inactive
            AddNode(k + ".timer", P, cardPath + "/Content/Timer");                                        // 出厂 inactive
        }

        static void RegisterProfileEvent(Func<Transform> P, string k, string path)
        {
            AddNode(k + ".root", P, path);
            AddVis(k + ".base", P, path + "/Player Profile Container Base");
            AddVis(k + ".title", P, path + "/Title");
            AddVis(k + ".badge", P, path + "/Badge");
            AddVis(k + ".army_name", P, path + "/ArmyName");
            AddVis(k + ".level", P, path + "/Level");
        }

        // ---- AvatarTab（头像页）：左侧大预览 + 右侧网格首屏 15 格
        static void RegisterAvatars()
        {
            Func<Transform> P = ProfileT;
            string disp = PAvatarTab + "/Item Display Panel";
            AddNode("d4.avatar.panel", P, disp);
            AddVis("d4.avatar.panel.background", P, disp + "/Background");
            AddNode("d4.avatar.scroll.root", P, disp + "/Scroll Rect");
            AddVis("d4.avatar.scroll.title", P, disp + "/Select Item");
            AddNode("d4.avatar.grid", P, disp + "/Scroll Rect/Item Drawer");

            // 每格：Image 的 ImageQuad.Grey / material.shader = 锁态灰化真值；Border/Highlight 同为被 SetGreyScale 的件。
            // TMP「Avatar Name」恒 inactive 且不灰；保留键用于核对。
            for (int i = 0; i < AvatarCellCount; i++)
            {
                string k = "d4.avatar.cell[" + i + "]";
                string c = disp + "/Scroll Rect/Item Drawer/Avatar Item Small_" + i;
                AddNode(k + ".root", P, c);
                AddVis(k + ".image", P, c + "/Image Container/Image");
                AddVis(k + ".border", P, c + "/Image Container/Border");
                AddVis(k + ".highlight", P, c + "/Image Container/Highlight");
                AddVis(k + ".name", P, c + "/Avatar Name");
                AddNode(k + ".hit", P, c + "/Hit");
            }

            string sel = PAvatarTab + "/Selected Item Panel";
            AddNode("d4.avatar.preview.panel", P, sel);
            AddNode("d4.avatar.preview.item", P, sel + "/Avatar Menu Item");
            AddVis("d4.avatar.preview.highlight", P, sel + "/Avatar Menu Item/Image Container/Highlight");
            AddVis("d4.avatar.preview.image", P, sel + "/Avatar Menu Item/Image Container/Image");
            AddVis("d4.avatar.preview.border", P, sel + "/Avatar Menu Item/Image Container/Border");
            AddVis("d4.avatar.preview.name", P, sel + "/Avatar Menu Item/Avatar Name");
            AddNode("d4.avatar.select.root", P, sel + "/Select Avatar Button");
            AddVis("d4.avatar.select.image", P, sel + "/Select Avatar Button/Image");
            AddVis("d4.avatar.select.label", P, sel + "/Select Avatar Button/Button Text");
            AddNode("d4.avatar.select.hit", P, sel + "/SelectHit");
            AddNode("d4.avatar.toggle_border.root", P, sel + "/Toggle borde");           // 产品节点名原样（borde）
            AddVis("d4.avatar.toggle_border.label", P, sel + "/Toggle borde/Button Text");
            AddNode("d4.avatar.toggle_border.hit", P, sel + "/BordeHit");
        }

        // ---- TitleTab（头衔页）：左侧大预览 + 右侧网格（只建与视口相交的格；节点序号 = 视图序 i，非规范下标）
        static void RegisterTitles()
        {
            Func<Transform> P = ProfileT;
            string disp = PTitleTab + "/Item Display Panel";
            AddNode("d4.title.panel", P, disp);
            AddVis("d4.title.panel.background", P, disp + "/Background");
            AddNode("d4.title.scroll.root", P, disp + "/Scroll Rect");
            AddVis("d4.title.scroll.title", P, disp + "/Select Item");
            AddNode("d4.title.grid", P, disp + "/Scroll Rect/Item Drawer");

            for (int i = 0; i < TitleCellCount; i++)
            {
                string k = "d4.title.cell[" + i + "]";
                string c = disp + "/Scroll Rect/Item Drawer/TitleDrawer_" + i;
                string ct = c + "/Content";
                AddNode(k + ".root", P, c);
                AddNode(k + ".content", P, ct);
                AddVis(k + ".highlight", P, ct + "/highlight");
                AddVis(k + ".background", P, ct + "/Background");
                AddVis(k + ".faction", P, ct + "/Image");
                AddVis(k + ".faction_top", P, ct + "/Image/Image Top");
                AddVis(k + ".title", P, ct + "/Title");
                AddVis(k + ".lock", P, ct + "/Lock");                 // 锁态 = 这颗锁图 active（原版不改名/不灰）
                AddNode(k + ".hit", P, c + "/Hit");
            }

            string sel = PTitleTab + "/Selected Item Panel";
            AddNode("d4.title.preview.panel", P, sel);
            AddVis("d4.title.preview.image", P, sel + "/Image");
            AddVis("d4.title.preview.name", P, sel + "/Avatar Name");      // 产品节点名沿用 Avatar Name
            AddNode("d4.title.select.root", P, sel + "/Select Avatar Button");
            AddVis("d4.title.select.image", P, sel + "/Select Avatar Button/Image");
            AddVis("d4.title.select.label", P, sel + "/Select Avatar Button/Button Text");
            AddNode("d4.title.select.hit", P, sel + "/SelectHit");
        }

        // ---- AchievementsMenu（成就页）：左侧四分类 + 右上积分 + 右侧 2×4 条目（切分类整批重建）
        static void RegisterAchievements()
        {
            Func<Transform> P = ProfileT;
            AddVis("d4.achv.background", P, PAchvTab + "/bg/Image");
            string buttons = PAchvTab + "/buttons";
            AddNode("d4.achv.tabs.root", P, buttons);
            for (int i = 0; i < 4; i++)
            {
                string k = "d4.achv.tab[" + i + "]";
                string name = i == 0 ? "Achievement Type Toggle" : "Achievement Type Toggle (" + i + ")";
                string b = buttons + "/" + name;
                AddNode(k + ".root", P, b);
                AddVis(k + ".bg", P, b + "/button_bg");
                AddVis(k + ".title", P, b + "/Tab Toggle Title");
                AddNode(k + ".hit", P, b + "/Hit");
            }

            string scroll = PAchvTab + "/Scroll";
            string holder = scroll + "/Viewport/ContainerHolder";
            AddNode("d4.achv.scroll.root", P, scroll);
            AddNode("d4.achv.scroll.viewport", P, scroll + "/Viewport");
            AddNode("d4.achv.scroll.holder", P, holder);
            AddVis("d4.achv.counter.icon", P, PAchvTab + "/Counter/Image");
            AddVis("d4.achv.counter.label", P, PAchvTab + "/Counter/EverguildTextMeshPro");
            AddNode("d4.achv.counter.root", P, PAchvTab + "/Counter");

            // 8 格同名 "Achievement Container"，按序取；切分类后旧节点销毁重建 ⇒ resolver 每次重新 NthChild。
            Func<Transform> holderT = () => ProfileChild(holder);
            for (int i = 0; i < AchievementCellCount; i++)
            {
                int ord = i;
                string k = "d4.achv.cell[" + i + "]";
                Func<GameObject> cell = () => NthChild(holderT(), "Achievement Container", ord);
                AddNodeGo(k + ".root", cell);
                AddVisGo(k + ".background", () => ChildNamed(cell() != null ? cell().transform : null, "Background"));
                AddVisGo(k + ".title", () => ChildNamed(cell() != null ? cell().transform : null, "title"));
                AddVisGo(k + ".description", () => ChildNamed(cell() != null ? cell().transform : null, "description"));
                AddVisGo(k + ".rewards", () => ChildNamed(cell() != null ? cell().transform : null, "rewards"));
                AddVisGo(k + ".reward_icon", () => ChildNamed(cell() != null ? cell().transform : null, "rewardIcon"));
                AddVisGo(k + ".medal", () => ChildNamed(cell() != null ? cell().transform : null, "Image"));
                AddVisGo(k + ".progress.background", () => Deep(cell(), "Progress/Slider/Background"));
                AddVisGo(k + ".progress.fill", () => Deep(cell(), "Progress/Slider/Background/Fill Area/Fill"));
                AddVisGo(k + ".progress.fill_end", () => Deep(cell(), "Progress/Slider/Background/Fill Area/Fill/end"));
                AddVisGo(k + ".progress.outline", () => Deep(cell(), "Progress/Slider/Outline"));
                AddVisGo(k + ".progress.counter", () => Deep(cell(), "Progress/Slider/counter"));
                AddNodeGo(k + ".progress.root", () => Deep(cell(), "Progress"));
                AddNodeGo(k + ".progress.slider", () => Deep(cell(), "Progress/Slider"));
            }
        }

        static GameObject Deep(GameObject start, string relativePath)
        {
            if (start == null) return null;
            try
            {
                Transform t = start.transform.Find(relativePath);
                return t != null ? t.gameObject : null;
            }
            catch { return null; }
        }

        // ---- BattleLogTab + MatchLogRow（战斗记录页）：动态可见行，行节点全部同名 "Match Log"
        static void RegisterBattleLog()
        {
            Func<Transform> P = ProfileT;
            string mt = PBattleTab + "/Matches";
            string content = mt + "/Viewport/Content";
            AddNode("d4.battlelog.root", P, PBattleTab);
            AddNode("d4.battlelog.matches", P, mt);
            AddNode("d4.battlelog.viewport", P, mt + "/Viewport");
            AddNode("d4.battlelog.content", P, content);
            AddNode("d4.battlelog.open_popup.root", P, PBattleTab + "/Open Log Popup Button");
            AddVis("d4.battlelog.open_popup.image", P, PBattleTab + "/Open Log Popup Button/Image");

            Func<Transform> contentT = () => ProfileChild(content);
            for (int r = 0; r < BattleLogRowCount; r++)
            {
                int ord = r;
                string k = "d4.battlelog.row[" + r + "]";
                Func<GameObject> row = () => NthChild(contentT(), "Match Log", ord);
                AddNodeGo(k + ".root", row);
                AddVisGo(k + ".background", () => Rel(row(), "Background"));
                AddVisGo(k + ".result", () => Rel(row(), "Result"));          // Asar / 胜绿·负红·平奶油 / 材质与字效
                AddVisGo(k + ".mode", () => Rel(row(), "Mode"));

                AddNodeGo(k + ".replay.root", () => Rel(row(), "ReplayButton"));
                AddVisGo(k + ".replay.bg", () => Rel(row(), "ReplayButton/Image"));
                AddVisGo(k + ".replay.icon", () => Rel(row(), "ReplayButton/replayicon"));
                AddNodeGo(k + ".pin.root", () => Rel(row(), "PinButton"));
                AddVisGo(k + ".pin.bg", () => Rel(row(), "PinButton/Image"));      // Pin 态：底图 tint 白→绿（产品改 bg，不改 pinicon）
                AddVisGo(k + ".pin.icon", () => Rel(row(), "PinButton/pinicon"));
                AddNodeGo(k + ".details.root", () => Rel(row(), "Details"));
                AddVisGo(k + ".details.sword", () => Rel(row(), "Details/Sword"));

                // 我方（Player Info） / 敌方（Enemy Info）对称字段
                AddVisGo(k + ".hero", () => Rel(row(), "Player Info/Hero Name"));
                AddVisGo(k + ".player", () => Rel(row(), "Player Info/Player Name"));
                AddVisGo(k + ".alliance", () => Rel(row(), "Player Info/Alliance Name"));
                AddVisGo(k + ".score", () => Rel(row(), "Player Info/Score"));
                AddVisGo(k + ".scoreicon", () => Rel(row(), "Player Info/Score Icon"));
                AddVisGo(k + ".scoreicon_alt", () => Rel(row(), "Player Info/Score Icon (1)"));     // 现代排位分支才建
                AddVisGo(k + ".skull", () => Rel(row(), "Player Info/Skulls"));                       // 仅 Skulls>0 才建
                AddVisGo(k + ".skullcounter", () => Rel(row(), "Player Info/skullCounter"));

                AddVisGo(k + ".hero_enemy", () => Rel(row(), "Enemy Info/Hero Name"));
                AddVisGo(k + ".player_enemy", () => Rel(row(), "Enemy Info/Player Name"));
                AddVisGo(k + ".alliance_enemy", () => Rel(row(), "Enemy Info/Alliance Name"));
                AddVisGo(k + ".score_enemy", () => Rel(row(), "Enemy Info/Score"));
                AddVisGo(k + ".scoreicon_enemy", () => Rel(row(), "Enemy Info/Score Icon"));
                AddVisGo(k + ".scoreicon_alt_enemy", () => Rel(row(), "Enemy Info/Score Icon (1)"));
                AddVisGo(k + ".skull_enemy", () => Rel(row(), "Enemy Info/Skulls"));                 // 敌方骷髅 UV 镜像翻转（uvRect）
                AddVisGo(k + ".skullcounter_enemy", () => Rel(row(), "Enemy Info/skullCounter"));
                AddNodeGo(k + ".enemy_click_hit", () => Rel(row(), "Enemy Info/EnemyClickHit"));
                AddNodeGo(k + ".enemy_catcher", () => Rel(row(), "Enemy Info/GameObject"));
            }
        }

        static GameObject Rel(GameObject start, string relativePath)
        {
            return Deep(start, relativePath);
        }

        // ============================================================ D4 · 改名浮层 ChooseNameWindow（ProfileTab 内，出厂关闭）
        static void RegisterRenameWindow()
        {
            Func<Transform> P = ProfileT;
            string w = PProfileTab + "/ChooseNameWindow";
            string inp = w + "/Choose Name Input Field";
            string btn = w + "/Change Name Button";
            string close = w + "/Generic Close Button Green";
            AddNode("d4.rename.root", P, w);
            AddVis("d4.rename.dark_bg", P, w + "/Dark Background");
            AddNode("d4.rename.dark_bg_hit", P, w + "/DarkBgHit");
            AddVis("d4.rename.panel", P, w + "/Generic Popup Background");
            AddNode("d4.rename.mask", P, w + "/Mask");
            AddVis("d4.rename.fill", P, w + "/Mask/Background fill");
            AddNode("d4.rename.input.root", P, inp);
            AddVis("d4.rename.input.bg", P, inp + "/Image");
            AddNode("d4.rename.input.text_area", P, inp + "/Text Area");
            AddVis("d4.rename.input.placeholder", P, inp + "/Text Area/Placeholder");
            AddVis("d4.rename.input.text", P, inp + "/Text Area/Text");           // 输入后的实时文本（含光标下划线 _）
            AddNode("d4.rename.input.hit", P, inp + "/InputHit");
            AddVis("d4.rename.message", P, w + "/MessageText");
            AddNode("d4.rename.confirm.root", P, btn);
            AddVis("d4.rename.confirm.bg", P, btn + "/Generic UI Button");
            AddVis("d4.rename.confirm.label", P, btn + "/Button Text");           // 首次免费档文案（官方 FreeButton 词条）
            AddNode("d4.rename.confirm.price_root", P, btn + "/Price Display");   // 出厂 inactive；非免费档才亮
            AddVis("d4.rename.confirm.price_icon", P, btn + "/Price Display/icon");
            AddVis("d4.rename.confirm.price_text", P, btn + "/Price Display/text");
            AddNode("d4.rename.confirm.hit", P, btn + "/ChangeNameHit");
            AddVis("d4.rename.close.root", P, close);
            AddVis("d4.rename.close.icon", P, close + "/Icon");
            AddNode("d4.rename.close.hit", P, close + "/Hit");
        }
    }
}
