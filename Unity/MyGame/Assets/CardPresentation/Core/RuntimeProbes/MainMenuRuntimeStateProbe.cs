// MainMenuRuntimeStateProbe.cs — 会话446 · D1/A8 专用运行状态探针（只读；与 ShellRuntimeProbe / diff 工具链相互独立）
//
// 为什么需要它（通用 snapshot/watch 读不到的面）：
//   · WindowButton.Hovered / Pressed / State、rt.SelectedNav —— generic snapshot 只读视觉组件，不读这些交互状态；
//   · 「集合」：模式卡 Content 下到底有哪些卡、每张卡有哪些直接子节点、Toast Holder 里当前有几条 live 飘窗；
//   · 「每帧曲线」：导航选中高亮淡入/淡出（复刻是建/删节点 + tint.a 线性 0.1s，旧的 Selected highlight 在淡出
//     结束即销毁）—— 通用 watch 在 watch_begin 一次性解析 GameObject，抓不到「稍后才建出来的新节点」；
//   · 通知聚合表 UiBadgeNotificationManager.Notifications / 各徽记 CurrentCount/TargetFade/CurrentAlpha；
//   · 两类 Toast 的池/队列状态（UIMessageController 5 条池 active/t/scale；ToastNotificationController live/scheduled）；
//   · 窗口栈（WindowsManager.openWindows / currentWindow / popUpWindow / baseMenu）。
//
// 启用：只认环境变量 WF_RUNTIME_DIR（与通用底座同一个输出目录；未设置 → 零对象、零文件、零分配、零轮询）。
//       WF_RUNTIME_MAINMENU_STATE=0 可单独关它（默认开）。
// 输出：<WF_RUNTIME_DIR>/domain_state_mainmenu.jsonl（UTF-8 无 BOM、LF；新起进程覆盖写）。
//   {"kind":"meta", schema:"wf-runtime-domain-state/1", domain:"mainmenu", side:"replica", probe, unity, screen..., sections[]}
//   {"kind":"state", schema, side:"replica", seq, t_ms, utc_ms, app_time_s, frame, scaled_dt_ms, unscaled_dt_ms, time_scale,
//    changed:[section...], state:{ mainMenu, windows, nav, topBar, modeCards, badges, messageToast, toastNotifications,
//                                  eventBadges, inbox }}
//   每个 LateUpdate 采样一次；任一 section 文本变化就写一行（changed = 变了的 section 名；过渡期间逐帧一行 →
//   可还原 tint/alpha/scale 曲线）；长时间无变化时每 1000 ms 写一行心跳（changed:[]）。seq 从 1 单调递增。
//   t_ms = Time.realtimeSinceStartup*1000；app_time_s = Time.time；其余时钟字段口径与 runtime_trace 一致。
//
// 只读边界：只读上列对象的公开 getter/字段与 Transform 子节点；不调 Recount/Refresh/Ensure/Tick，不触发任何回调，
//   不调用会实例化材质的 getter（Label 只读 .Text/.color；ImageQuad 只读 .Tint）。异常按 section 捕获成 {"_error":...}，
//   绝不外抛到游戏循环。
// 与通用 diff 的关系：本文件不进 runtime_trace.jsonl、不被 wf_runtime_diff.py 消费；是后续专用事件/曲线对拍的原始状态流。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>D1/A8 专用运行状态探针入口（env 门控；只读）。</summary>
    public static class MainMenuRuntimeStateProbe
    {
        public const string Schema = "wf-runtime-domain-state/1";
        public const string Domain = "mainmenu";
        public const string Side = "replica";
        public const string ProbeName = "MainMenuRuntimeStateProbe/1";
        public const string FileName = "domain_state_mainmenu.jsonl";
        const string EnvDir = "WF_RUNTIME_DIR";
        const double HeartbeatMs = 1000.0;

        static StreamWriter _writer;
        static string _path;
        static GameObject _pumpGo;
        static int _seq;
        static string _lastFull;
        static double _lastWriteMs = -1.0;
        static readonly Dictionary<string, string> _lastSections = new Dictionary<string, string>();
        static readonly HashSet<string> _errOnce = new HashSet<string>();
        static double _lastErrorMs = -1.0;

        static readonly string[] NavIds = { "home", "collection", "shop", "rewards", "social" };
        static readonly string[] NavNodes =
        {
            "Main Menu Navigation Button - Home",
            "Main Menu Navigation Button - Collection",
            "Main Menu Navigation Button - Shop",
            "Main Menu Navigation Button - Rewards",
            "Main Menu Navigation Button - Social",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _writer = null; _path = null; _pumpGo = null; _seq = 0; _lastFull = null; _lastWriteMs = -1.0;
            _lastSections.Clear(); _errOnce.Clear(); _lastErrorMs = -1.0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { try { Install(); } catch { /* 探针绝不影响启动 */ } }

        /// <summary>仅 WF_RUNTIME_DIR 非空时启用；重复调用幂等；不抛异常。</summary>
        public static bool Install()
        {
            try
            {
                if (_pumpGo != null) return true;
                string dir = null; try { dir = Environment.GetEnvironmentVariable(EnvDir); } catch { }
                if (string.IsNullOrEmpty(dir)) return false;
                string opt = null; try { opt = Environment.GetEnvironmentVariable("WF_RUNTIME_MAINMENU_STATE"); } catch { }
                if (opt == "0" || string.Equals(opt, "false", StringComparison.OrdinalIgnoreCase)) return false;

                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, FileName);
                _writer = new StreamWriter(_path, false, new UTF8Encoding(false));
                _writer.NewLine = "\n";
                _writer.AutoFlush = true;
                _seq = 0; _lastFull = null; _lastWriteMs = -1.0; _lastSections.Clear(); _errOnce.Clear();
                WriteMeta();
                _pumpGo = new GameObject("~MainMenuStatePump");
                UObject.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<MainMenuRuntimeStatePump>();
                return true;
            }
            catch (Exception e)
            {
                try { Debug.LogWarning("[MainMenuRuntimeStateProbe] 初始化失败（不影响游戏）：" + e.Message); } catch { }
                try { if (_writer != null) _writer.Dispose(); } catch { }
                _writer = null; _pumpGo = null;
                return false;
            }
        }

        static void WriteMeta()
        {
            if (_writer == null) return;
            string unity = null, scenario = null, dom = null, sysLang = null;
            try { unity = Application.unityVersion; } catch { }
            try { scenario = Environment.GetEnvironmentVariable("WF_RUNTIME_SCENARIO"); } catch { }
            try { dom = Environment.GetEnvironmentVariable("WF_RUNTIME_DOMAIN"); } catch { }
            try { sysLang = Application.systemLanguage.ToString(); } catch { }
            var b = new MainMenuJsonObj();
            b.Add("kind", MainMenuJson.Str("meta")).Add("schema", MainMenuJson.Str(Schema)).Add("domain", MainMenuJson.Str(Domain)).Add("side", MainMenuJson.Str(Side))
             .Add("probe", MainMenuJson.Str(ProbeName)).Add("probeVersion", "1")
             .Add("unity", MainMenuJson.Str(unity)).Add("platform", MainMenuJson.Str(SafePlatform()))
             .Add("isEditor", Time.frameCount >= 0 ? (Application.isEditor ? "true" : "false") : "false")
             .Add("screenWidth", MainMenuJson.I(SafeInt(delegate { return Screen.width; }))).Add("screenHeight", MainMenuJson.I(SafeInt(delegate { return Screen.height; })))
             .Add("scenario", MainMenuJson.Str(scenario)).Add("scenarioDomain", MainMenuJson.Str(dom)).Add("systemLanguage", MainMenuJson.Str(sysLang))
             .Add("utc", MainMenuJson.Str(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture))).Add("utc_ms", UtcMs().ToString(CultureInfo.InvariantCulture))
             .Add("startedAppTime", MainMenuJson.Num(Time.realtimeSinceStartup * 1000.0)).Add("appTime", MainMenuJson.Num(Time.time)).Add("frame", MainMenuJson.I(Time.frameCount))
             .Add("file", MainMenuJson.Str(FileName))
             .Add("clockRule", MainMenuJson.Str("t_ms=Time.realtimeSinceStartup*1000; app_time_s=Time.time; scaled_dt_ms=Time.deltaTime*1000; 其余同 runtime_trace"))
             .Add("cadence", MainMenuJson.Str("LateUpdate; write when any section changes, heartbeat every 1000 ms with changed=[]"))
             .Add("sections", MainMenuJson.StrArr(new List<string> { "mainMenu", "windows", "nav", "topBar", "modeCards", "badges", "messageToast", "toastNotifications", "eventBadges", "inbox" }))
             .Add("side_rule", MainMenuJson.Str("复刻 Player 运行期只读状态；原版对应状态需另写 oracle 专用探针，本文件不冒充原版数据"));
            WriteRaw(b.ToString());
        }

        static string SafePlatform() { try { return Application.platform.ToString(); } catch { return null; } }
        static int SafeInt(Func<int> f) { try { return f(); } catch { return -1; } }
        static long UtcMs() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        static void WriteRaw(string line)
        {
            if (_writer == null) return;
            try { _writer.WriteLine(line); } catch { }
        }

        internal static void Tick()
        {
            if (_writer == null) return;
            try { Sample(); }
            catch (Exception e)
            {
                double now = Time.realtimeSinceStartup * 1000.0;
                if (_lastErrorMs < 0 || now - _lastErrorMs > 1000.0)
                {
                    _lastErrorMs = now;
                    var b = new MainMenuJsonObj();
                    b.Add("kind", MainMenuJson.Str("error")).Add("schema", MainMenuJson.Str(Schema)).Add("side", MainMenuJson.Str(Side))
                     .Add("t_ms", MainMenuJson.Num(now)).Add("utc_ms", UtcMs().ToString(CultureInfo.InvariantCulture))
                     .Add("code", MainMenuJson.Str("exception")).Add("msg", MainMenuJson.Str(e.GetType().Name + ": " + e.Message));
                    WriteRaw(b.ToString());
                }
            }
        }

        internal static void Shutdown()
        {
            try { if (_writer != null) _writer.Flush(); } catch { }
        }

        internal static void OnPumpDestroyed(GameObject go)
        {
            if (!ReferenceEquals(go, _pumpGo)) return;
            try { if (_writer != null) { _writer.Flush(); _writer.Dispose(); } } catch { }
            _writer = null; _pumpGo = null;
        }

        static void Sample()
        {
            double nowMs = Time.realtimeSinceStartup * 1000.0;
            var secs = new List<KeyValuePair<string, string>>(12);
            AddSection(secs, "mainMenu", BuildMainMenu);
            AddSection(secs, "windows", BuildWindows);
            AddSection(secs, "nav", BuildNav);
            AddSection(secs, "topBar", BuildTopBar);
            AddSection(secs, "modeCards", BuildModeCards);
            AddSection(secs, "badges", BuildBadges);
            AddSection(secs, "messageToast", BuildMessageToast);
            AddSection(secs, "toastNotifications", BuildToastNotifications);
            AddSection(secs, "eventBadges", BuildEventBadges);
            AddSection(secs, "inbox", BuildInbox);

            var stateSb = new StringBuilder(2048);
            stateSb.Append('{');
            for (int i = 0; i < secs.Count; i++)
            {
                if (i > 0) stateSb.Append(',');
                stateSb.Append(MainMenuJson.Str(secs[i].Key)).Append(':').Append(secs[i].Value);
            }
            stateSb.Append('}');
            string full = stateSb.ToString();

            bool heartbeat = _lastFull != null && _lastWriteMs >= 0 && (nowMs - _lastWriteMs) >= HeartbeatMs;
            if (_lastFull != null && string.Equals(full, _lastFull, StringComparison.Ordinal) && !heartbeat) return;

            var changed = new List<string>();
            if (_lastFull == null)
            {
                for (int i = 0; i < secs.Count; i++) changed.Add(secs[i].Key);
            }
            else
            {
                for (int i = 0; i < secs.Count; i++)
                {
                    string prev;
                    if (!_lastSections.TryGetValue(secs[i].Key, out prev) || !string.Equals(prev, secs[i].Value, StringComparison.Ordinal))
                        changed.Add(secs[i].Key);
                }
            }

            _seq++;
            var b = new MainMenuJsonObj();
            b.Add("kind", MainMenuJson.Str("state")).Add("schema", MainMenuJson.Str(Schema)).Add("side", MainMenuJson.Str(Side))
             .Add("seq", _seq.ToString(CultureInfo.InvariantCulture))
             .Add("t_ms", MainMenuJson.Num(nowMs)).Add("utc_ms", UtcMs().ToString(CultureInfo.InvariantCulture))
             .Add("app_time_s", MainMenuJson.Num((double)Time.time)).Add("frame", MainMenuJson.I(Time.frameCount))
             .Add("scaled_dt_ms", MainMenuJson.Num((double)Time.deltaTime * 1000.0)).Add("unscaled_dt_ms", MainMenuJson.Num((double)Time.unscaledDeltaTime * 1000.0))
             .Add("time_scale", MainMenuJson.Num((double)Time.timeScale))
             .Add("heartbeat", heartbeat ? "true" : "false")
             .Add("changed", MainMenuJson.StrArr(changed))
             .Add("state", full);
            WriteRaw(b.ToString());

            _lastFull = full; _lastWriteMs = nowMs;
            _lastSections.Clear();
            for (int i = 0; i < secs.Count; i++) _lastSections[secs[i].Key] = secs[i].Value;
        }

        static void AddSection(List<KeyValuePair<string, string>> list, string name, Func<string> f)
        {
            string raw;
            try
            {
                raw = f();
                if (raw == null) raw = "null";
            }
            catch (Exception e)
            {
                raw = new MainMenuJsonObj().Add("_error", MainMenuJson.Str(e.GetType().Name + ": " + e.Message)).ToString();
                try
                {
                    if (_errOnce.Add(name + ":" + e.GetType().Name)) Debug.LogWarning("[MainMenuRuntimeStateProbe] " + name + ": " + e.Message);
                }
                catch { }
            }
            list.Add(new KeyValuePair<string, string>(name, raw));
        }

        // ============================================================ 只读结构定位（与 MainMenuProbeMap 同口径，不共享私有状态）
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

        static Transform NavButton(MainMenuRuntime rt, int idx)
        {
            if (idx < 0 || idx >= NavNodes.Length) return null;
            return F(F(NavPanel(rt), "Buttons Container"), NavNodes[idx]);
        }

        static Transform ModeContent(MainMenuRuntime rt)
        {
            return F(MenuWin(rt), "Safe area All/GameModes/Viewport/Content");
        }

        static string CurrencyId(int currency)
        {
            switch (currency)
            {
                case 0: return "gold";
                case 10: return "crystals";
                case 20: return "black_stones";
                case 60: return "raid_medals";
                case 70: return "gacha_tickets";
                case 71: return "campaign_points";
                case 72: return "energy";
                default: return "currency_" + currency.ToString(CultureInfo.InvariantCulture);
            }
        }

        // ============================================================ mainMenu
        static string BuildMainMenu()
        {
            var rt = Rt();
            if (rt == null) return new MainMenuJsonObj().Add("runtimePresent", "false").ToString();
            var w = MainMenuRuntime.Window;
            Transform menu = MenuWin(rt);
            Transform nav = NavPanel(rt);
            var b = new MainMenuJsonObj();
            b.Add("runtimePresent", "true").Add("runtimeEnabled", rt.isActiveAndEnabled ? "true" : "false");
            b.Add("windowPresent", menu != null ? "true" : "false");
            if (menu != null)
                b.Add("windowActiveSelf", menu.gameObject.activeSelf ? "true" : "false")
                 .Add("windowActiveInHierarchy", menu.gameObject.activeInHierarchy ? "true" : "false");
            if (w != null) { try { b.Add("windowState", MainMenuJson.Str(w.CurrentState.ToString())); } catch { } }
            int sel = rt.SelectedNav;
            b.Add("selectedNav", MainMenuJson.I(sel)).Add("selectedNavId", MainMenuJson.Str(sel >= 0 && sel < NavIds.Length ? NavIds[sel] : null));
            b.Add("navPanelActiveSelf", nav != null && nav.gameObject.activeSelf ? "true" : "false")
             .Add("navPanelActiveInHierarchy", nav != null && nav.gameObject.activeInHierarchy ? "true" : "false");
            try { b.Add("chatPreviewVisible", rt.ChatPreviewVisible ? "true" : "false"); } catch { }
            try { b.Add("navHighlightFades", MainMenuJson.I(rt.NavHighlightFadesForTest)); } catch { }
            try
            {
                var ms = rt.ModeScroll;
                if (ms == null) b.Add("scroll", new MainMenuJsonObj().Add("present", "false").ToString());
                else b.Add("scroll", new MainMenuJsonObj().Add("present", "true").Add("enabled", ms.Enabled ? "true" : "false")
                    .Add("offsetPx", MainMenuJson.Num((double)ms.Offset)).Add("velocity", MainMenuJson.Num((double)ms.Velocity)).Add("dragging", ms.Dragging ? "true" : "false").ToString());
            }
            catch { }
            return b.ToString();
        }

        // ============================================================ windows（栈/当前窗/弹窗/常驻 baseMenu）
        static string WinJson(GameWindow w)
        {
            if (w == null) return "null";
            var go = w.gameObject;
            var b = new MainMenuJsonObj();
            b.Add("name", MainMenuJson.Str(go.name)).Add("class", MainMenuJson.Str(w.GetType().Name));
            try { b.Add("state", MainMenuJson.Str(w.CurrentState.ToString())); } catch { }
            b.Add("activeSelf", go.activeSelf ? "true" : "false").Add("activeInHierarchy", go.activeInHierarchy ? "true" : "false");
            try { b.Add("hasType", w.HasType ? "true" : "false").Add("type", MainMenuJson.Str(w.HasType ? w.type.ToString() : null)); } catch { }
            try { b.Add("hasPlacement", w.HasPlacement ? "true" : "false").Add("placement", MainMenuJson.Str(w.HasPlacement ? w.placement.ToString() : null)); } catch { }
            try { b.Add("isBaseMenu", w.IsBaseMenu ? "true" : "false"); } catch { }
            try { b.Add("closeOnEsc", w.closeOnEsc ? "true" : "false").Add("updateNavPanel", w.updateNavPanel ? "true" : "false"); } catch { }
            return b.ToString();
        }

        static string BuildWindows()
        {
            var wm = WindowsManager.Instance;
            if (wm == null) return new MainMenuJsonObj().Add("available", "false").ToString();
            var open = new List<string>();
            try
            {
                var list = wm.openWindows;
                if (list != null)
                    for (int i = 0; i < list.Count; i++)
                    {
                        var w = list[i];
                        if (w == null) continue;
                        open.Add(WinJson(w));
                    }
            }
            catch { }
            var b = new MainMenuJsonObj();
            b.Add("available", "true").Add("openCount", MainMenuJson.I(open.Count)).Add("open", MainMenuJson.RawArr(open));
            try { b.Add("current", wm.currentWindow != null ? WinJson(wm.currentWindow) : "null"); } catch { b.Add("current", "null"); }
            try { b.Add("popUp", wm.popUpWindow != null ? WinJson(wm.popUpWindow) : "null"); } catch { b.Add("popUp", "null"); }
            try { b.Add("baseMenu", wm.BaseMenu != null ? WinJson(wm.BaseMenu) : "null"); } catch { b.Add("baseMenu", "null"); }
            try { var top = wm.TopWindow; b.Add("top", MainMenuJson.Str(top != null ? top.name : null)); } catch { }
            return b.ToString();
        }

        // ============================================================ nav（交互状态 + 图标 tint + overlay alpha + 徽记）
        static string WindowButtonJson(WindowButton wb)
        {
            if (wb == null) return new MainMenuJsonObj().Add("present", "false").ToString();
            var b = new MainMenuJsonObj();
            b.Add("present", "true").Add("hovered", wb.Hovered ? "true" : "false").Add("pressed", wb.Pressed ? "true" : "false");
            try { b.Add("state", MainMenuJson.Str(wb.State.ToString())); } catch { }
            try { b.Add("interactable", wb.Interactable ? "true" : "false"); } catch { }
            try { b.Add("isSelected", wb.IsSelected ? "true" : "false"); } catch { }
            try { b.Add("softDisabled", wb.SoftDisabled ? "true" : "false"); } catch { }
            return b.ToString();
        }

        static MainMenuJsonObj BadgeFields(UiBadgeNotification comp, Transform textParent)
        {
            var b = new MainMenuJsonObj();
            if (comp == null) { b.Add("componentPresent", "false"); return b; }
            b.Add("componentPresent", "true");
            b.Add("count", MainMenuJson.I(comp.CurrentCount)).Add("targetAlpha", MainMenuJson.Num((double)comp.TargetFade)).Add("alpha", MainMenuJson.Num((double)comp.CurrentAlpha))
             .Add("fading", comp.Fading ? "true" : "false").Add("showCounter", comp.showCounter ? "true" : "false");
            var defs = new List<string>();
            try
            {
                var ds = comp.notificationDefinitions;
                if (ds != null)
                    for (int i = 0; i < ds.Count; i++)
                    {
                        var d = ds[i];
                        if (d != null && d.Type != null) defs.Add(MainMenuJson.Str(d.Type.Name));
                    }
            }
            catch { }
            b.Add("definitions", MainMenuJson.RawArr(defs));
            Label lb = textParent != null ? Lab(textParent, "OneText") : null;
            b.Add("shownText", MainMenuJson.Str(lb != null ? lb.Text : null));
            return b;
        }

        static string NavEntry(MainMenuRuntime rt, string id, int index, Transform btn, bool selfDesigned)
        {
            var b = new MainMenuJsonObj();
            b.Add("id", MainMenuJson.Str(id)).Add("index", MainMenuJson.I(index)).Add("selfDesigned", selfDesigned ? "true" : "false");
            if (btn == null) { b.Add("present", "false"); return b.ToString(); }
            var go = btn.gameObject;
            b.Add("present", "true").Add("activeSelf", go.activeSelf ? "true" : "false").Add("activeInHierarchy", go.activeInHierarchy ? "true" : "false");
            b.Add("selected", rt != null && rt.SelectedNav == index ? "true" : "false");
            var icon = Quad(btn, "Image");
            b.Add("iconTint", icon != null ? MainMenuJson.ColorArr(icon.Tint) : "null");
            var overlay = Quad(btn, "Selected highlight");
            if (overlay != null)
                b.Add("overlay", new MainMenuJsonObj().Add("present", "true").Add("alpha", MainMenuJson.Num((double)overlay.Tint.a)).Add("tint", MainMenuJson.ColorArr(overlay.Tint)).ToString());
            else
                b.Add("overlay", new MainMenuJsonObj().Add("present", "false").ToString());
            var wb = btn.GetComponentInChildren<WindowButton>(true);
            b.Add("windowButton", WindowButtonJson(wb));
            var badgeComp = F(btn, "Badge Highlight") != null && F(btn, "Badge Highlight").GetComponent<UiBadgeNotification>() != null
                          ? F(btn, "Badge Highlight").GetComponent<UiBadgeNotification>() : null;
            b.Add("badge", BadgeFields(badgeComp, btn).ToString());
            var title = Lab(btn, "Text");
            b.Add("titleText", MainMenuJson.Str(title != null ? title.Text : null));
            return b.ToString();
        }

        static string BuildNav()
        {
            var rt = Rt();
            var items = new List<string>();
            for (int i = 0; i < NavIds.Length; i++) items.Add(NavEntry(rt, NavIds[i], i, NavButton(rt, i), false));
            Transform ev = F(F(NavPanel(rt), "Buttons Container"), "Event Navigation Button");
            var b = new MainMenuJsonObj();
            b.Add("present", NavPanel(rt) != null ? "true" : "false");
            b.Add("items", MainMenuJson.RawArr(items));
            b.Add("selfDesignedEvent", NavEntry(rt, "event", 5, ev, true));
            return b.ToString();
        }

        // ============================================================ topBar（名牌/等级/计数器/按钮态）
        static string CounterJson(TopBar.Parts.CounterRef c)
        {
            if (c == null) return "null";
            int currency = c.Spec != null ? c.Spec.Currency : -1;
            var lb = c.Label;
            bool iconPresent = false;
            if (lb != null && lb.transform.parent != null)
            {
                var item = lb.transform.parent.parent;
                iconPresent = item != null && item.Find("Icon/Image") != null;
            }
            var b = new MainMenuJsonObj();
            b.Add("id", MainMenuJson.Str(CurrencyId(currency))).Add("currency", MainMenuJson.I(currency));
            b.Add("text", MainMenuJson.Str(lb != null ? lb.Text : null)).Add("shown", MainMenuJson.Str(c.Shown));
            b.Add("value", MainMenuJson.I(c.Value)).Add("target", MainMenuJson.I(c.Target)).Add("from", MainMenuJson.I(c.From)).Add("t", MainMenuJson.Num((double)c.T))
             .Add("animating", c.Animating ? "true" : "false").Add("iconPresent", iconPresent ? "true" : "false");
            if (lb != null) b.Add("textColor", MainMenuJson.ColorArr(lb.color));
            return b.ToString();
        }

        static string BuildTopBar()
        {
            var rt = Rt();
            var bar = UpperBar(rt);
            if (bar == null) return new MainMenuJsonObj().Add("present", "false").ToString();
            var p = TopBar.LastBuilt;
            bool bound = p != null && p.Root == bar;
            var b = new MainMenuJsonObj();
            b.Add("present", "true").Add("partsBound", bound ? "true" : "false")
             .Add("activeSelf", bar.gameObject.activeSelf ? "true" : "false").Add("activeInHierarchy", bar.gameObject.activeInHierarchy ? "true" : "false");
            var nameLb = bound && p.PlayerName != null ? p.PlayerName : Lab(bar, "Player Profile/Player Name");
            b.Add("playerName", MainMenuJson.Str(nameLb != null ? nameLb.Text : null));
            var lvl = Lab(bar, "Player Profile/Player Level/Player Level Text");
            b.Add("levelText", MainMenuJson.Str(lvl != null ? lvl.Text : null));
            var avatar = Quad(bar, "Player Profile/Avatar Item Small/Image");
            b.Add("avatarPresent", avatar != null ? "true" : "false").Add("avatarTint", avatar != null ? MainMenuJson.ColorArr(avatar.Tint) : "null");
            var counters = new List<string>();
            if (bound && p.Counters != null)
                for (int i = 0; i < p.Counters.Count; i++) counters.Add(CounterJson(p.Counters[i]));
            b.Add("counters", MainMenuJson.RawArr(counters));
            if (bound)
            {
                b.Add("overlayOn", p.OverlayOn ? "true" : "false");
                var btns = new MainMenuJsonObj();
                btns.Add("settings", WindowButtonJson(p.SettingsHit)).Add("inbox", WindowButtonJson(p.InboxHit))
                    .Add("profile", WindowButtonJson(p.ProfileHit)).Add("challenge", WindowButtonJson(p.ChallengeHit));
                b.Add("buttons", btns.ToString());
                b.Add("challengeRootPresent", p.ChallengeRoot != null ? "true" : "false")
                 .Add("challengeRootActive", p.ChallengeRoot != null && p.ChallengeRoot.activeSelf ? "true" : "false");
            }
            return b.ToString();
        }

        // ============================================================ modeCards（每张卡的子节点集合 + hover/pressed/标题/tint）
        static string ModeSourceOf(string name)
        {
            if (name == "Base Game Mode Container 1x2 - Skirmish" || name == "Base Game Mode Container 1x2 - Ranked"
                || name == "Draft Game Mode Container 1x2" || name == "Base Game Mode Container 1x1 - Practice"
                || name == "Base Game Mode Container 1x1 - Tutorial") return "replica-fallback";
            if (name == RankedArmyBonusCard.RootName) return "replica-ops-local-sim";
            if (name == "Base Game Mode Container 1x2 Raid or Army Release") return "liveop-event-driven";
            return "other";
        }

        static string ModeCardJson(Transform c, int idx)
        {
            var b = new MainMenuJsonObj();
            b.Add("index", MainMenuJson.I(idx)).Add("name", MainMenuJson.Str(c.name)).Add("source", MainMenuJson.Str(ModeSourceOf(c.name)));
            b.Add("activeSelf", c.gameObject.activeSelf ? "true" : "false").Add("activeInHierarchy", c.gameObject.activeInHierarchy ? "true" : "false");
            b.Add("x", MainMenuJson.Num((double)c.localPosition.x)).Add("y", MainMenuJson.Num((double)c.localPosition.y)).Add("childCount", MainMenuJson.I(c.childCount));
            var title = Lab(c, "Event Title");
            b.Add("titleText", MainMenuJson.Str(title != null ? title.Text : null));
            var art = Quad(c, "Background Image");
            b.Add("artTint", art != null ? MainMenuJson.ColorArr(art.Tint) : "null");
            var wb = c.GetComponentInChildren<WindowButton>(true);
            b.Add("windowButton", WindowButtonJson(wb));
            var kids = new List<string>();
            for (int i = 0; i < c.childCount; i++)
            {
                var ch = c.GetChild(i);
                if (ch == null) continue;
                kids.Add(new MainMenuJsonObj().Add("name", MainMenuJson.Str(ch.name)).Add("activeSelf", ch.gameObject.activeSelf ? "true" : "false")
                    .Add("activeInHierarchy", ch.gameObject.activeInHierarchy ? "true" : "false").Add("childCount", MainMenuJson.I(ch.childCount)).ToString());
            }
            b.Add("children", MainMenuJson.RawArr(kids));
            return b.ToString();
        }

        static string BuildModeCards()
        {
            var rt = Rt();
            var content = ModeContent(rt);
            if (content == null) return new MainMenuJsonObj().Add("present", "false").ToString();
            var cards = new List<string>();
            for (int i = 0; i < content.childCount; i++)
            {
                var c = content.GetChild(i);
                if (c == null) continue;
                cards.Add(ModeCardJson(c, i));
            }
            var b = new MainMenuJsonObj();
            b.Add("present", "true").Add("contentActiveSelf", content.gameObject.activeSelf ? "true" : "false")
             .Add("contentActiveInHierarchy", content.gameObject.activeInHierarchy ? "true" : "false")
             .Add("cardCount", MainMenuJson.I(cards.Count)).Add("cards", MainMenuJson.RawArr(cards));
            return b.ToString();
        }

        // ============================================================ badges（UiBadgeNotification 状态 + 聚合表）
        static string BadgeEntry(string key, Transform btn)
        {
            var b = new MainMenuJsonObj();
            b.Add("key", MainMenuJson.Str(key));
            if (btn == null) { b.Add("present", "false"); return b.ToString(); }
            var q = F(btn, "Badge Highlight");
            var quad = q != null ? q.GetComponent<ImageQuad>() : null;
            var comp = q != null ? q.GetComponent<UiBadgeNotification>() : null;
            b.Add("present", quad != null ? "true" : "false");
            b.Add("quadTint", quad != null ? MainMenuJson.ColorArr(quad.Tint) : "null");
            b.Add("ownerRootActive", btn.gameObject.activeInHierarchy ? "true" : "false");
            var bf = BadgeFields(comp, btn);
            // splice badge fields into one object by serialising both and merging textual braces (keeps one flat object per badge)
            string bj = b.ToString(); string fj = bf.ToString();
            return bj.Substring(0, bj.Length - 1) + "," + fj.Substring(1);
        }

        static string BuildBadges()
        {
            var rt = Rt();
            var list = new List<string>();
            for (int i = 0; i < NavIds.Length; i++) list.Add(BadgeEntry("nav." + NavIds[i], NavButton(rt, i)));
            var bar = UpperBar(rt);
            list.Add(BadgeEntry("topbar.settings", F(bar, "SettingsBtn")));
            list.Add(BadgeEntry("topbar.inbox", F(bar, "TopBarButtons/InboxBtn")));
            list.Add(BadgeEntry("nav.event_selfdesigned", F(F(NavPanel(rt), "Buttons Container"), "Event Navigation Button")));
            var b = new MainMenuJsonObj();
            b.Add("instances", MainMenuJson.RawArr(list));
            int providers = -1; try { providers = UiBadgeNotificationManager.ProviderCount; } catch { }
            b.Add("providerCount", MainMenuJson.I(providers));
            var types = new List<string>();
            try
            {
                var n = UiBadgeNotificationManager.Notifications;
                if (n != null)
                {
                    foreach (var kv in n)
                    {
                        if (kv.Key == null) continue;
                        types.Add(new MainMenuJsonObj().Add("type", MainMenuJson.Str(kv.Key.Name)).Add("count", MainMenuJson.I(kv.Value != null ? kv.Value.Count : 0)).ToString());
                    }
                }
            }
            catch { }
            b.Add("managerNotifications", MainMenuJson.RawArr(types));
            return b.ToString();
        }

        // ============================================================ messageToast（A8.1；壳侧 UIMessageController 5 条池）
        static string BuildMessageToast()
        {
            var mt = MessageToast.Instance;
            if (mt == null) return new MainMenuJsonObj().Add("present", "false").ToString();
            var b = new MainMenuJsonObj();
            b.Add("present", "true");
            ErrorMessageBanner banner = mt.Banner;
            b.Add("built", mt.Built ? "true" : "false").Add("bannerPresent", banner != null ? "true" : "false");
            if (banner != null)
            {
                b.Add("bannerActiveSelf", banner.gameObject.activeSelf ? "true" : "false").Add("bannerActiveInHierarchy", banner.gameObject.activeInHierarchy ? "true" : "false");
                b.Add("itemCount", MainMenuJson.I(banner.ItemCount)).Add("currentIndex", MainMenuJson.I(banner.CurrentIndex)).Add("visibleCount", MainMenuJson.I(banner.VisibleCount))
                 .Add("showCount", MainMenuJson.I(banner.ShowCount)).Add("lastRawText", MainMenuJson.Str(banner.LastRawText)).Add("lastShownText", MainMenuJson.Str(banner.LastShownText));
                var items = new List<string>();
                int n = banner.ItemCount;
                for (int i = 0; i < n; i++)
                {
                    var it = new MainMenuJsonObj();
                    it.Add("i", MainMenuJson.I(i)).Add("active", banner.ActiveOf(i) ? "true" : "false").Add("t", MainMenuJson.Num((double)banner.TimeOf(i)))
                      .Add("scaleX", MainMenuJson.Num((double)banner.ScaleOf(i))).Add("text", MainMenuJson.Str(banner.TextOf(i))).Add("barBuilt", banner.BarBuiltOf(i) ? "true" : "false");
                    try { it.Add("textColor", MainMenuJson.ColorArr(banner.TextColorOf(i))); } catch { }
                    try { it.Add("barTint", MainMenuJson.ColorArr(banner.BarTintOf(i))); } catch { }
                    items.Add(it.ToString());
                }
                b.Add("items", MainMenuJson.RawArr(items));
            }
            return b.ToString();
        }

        // ============================================================ toastNotifications（A8.2；任务/经验/等级飘窗）
        static string BuildToastNotifications()
        {
            var tn = ToastNotifications.Instance;
            if (tn == null) return new MainMenuJsonObj().Add("present", "false").ToString();
            var b = new MainMenuJsonObj();
            b.Add("present", "true").Add("built", tn.Built ? "true" : "false")
             .Add("liveCount", MainMenuJson.I(tn.LiveCount)).Add("scheduledCount", MainMenuJson.I(tn.ScheduledCount)).Add("freeSpot", MainMenuJson.I(tn.FreeSpot))
             .Add("showCount", MainMenuJson.I(tn.ShowCount));
            try { b.Add("lastShownType", MainMenuJson.Str(tn.LastShownType.ToString())); } catch { }
            b.Add("lastShownText", MainMenuJson.Str(tn.LastShownText));
            var live = new List<string>();
            Transform holder = tn.Holder;
            if (holder != null)
            {
                for (int i = 0; i < holder.childCount; i++)
                {
                    var ch = holder.GetChild(i);
                    if (ch == null) continue;
                    live.Add(new MainMenuJsonObj().Add("name", MainMenuJson.Str(ch.name)).Add("activeSelf", ch.gameObject.activeSelf ? "true" : "false")
                        .Add("activeInHierarchy", ch.gameObject.activeInHierarchy ? "true" : "false")
                        .Add("localY", MainMenuJson.Num((double)ch.localPosition.y)).Add("childCount", MainMenuJson.I(ch.childCount)).ToString());
                }
            }
            b.Add("holderPresent", holder != null ? "true" : "false").Add("holderChildren", MainMenuJson.RawArr(live));
            var tmpl = new List<string>();
            for (int t = 0; t < 4; t++)
            {
                var ty = (ToastNotifications.ToastNotificationType)t;
                GameObject go = null; try { go = tn.TemplateOf(ty); } catch { }
                tmpl.Add(new MainMenuJsonObj().Add("type", MainMenuJson.Str(ty.ToString())).Add("present", go != null ? "true" : "false")
                    .Add("activeSelf", go != null && go.activeSelf ? "true" : "false").ToString());
            }
            b.Add("templates", MainMenuJson.RawArr(tmpl));
            return b.ToString();
        }

        // ============================================================ eventBadges（A8.3；原版路径只有逻辑壳，无视觉节点）
        //   🆕 会话453 · N-07b：另附只读诊断 `eventBadgePath*`（原版逻辑壳路径建了几个/来源）与 `localFallback*`
        //   （🔶 自己设计（非原版）本地回落角标 provider：本地小冲突活动可领未领档数 = 红点计数；只读静态快照，无副作用）。
        //   🆕 会话453 · N-07d：`localFallbackNav*` 标明回落角标实际渲染宿主 = 可见的 REWARDS 导航钮（左竖第 4 颗，idx=3，`badges.instances[].key == "nav.rewards"`）；
        //   EVENT 导航钮（idx=5）仍隐藏、不再是回落宿主。实际聚合计数/alpha/文本看 `badges` 段的 `nav.rewards`（原有 + 本地逐条相加）。
        static string BuildEventBadges()
        {
            var ctl = EventBadgeController.InstanceOrNull;
            var b = new MainMenuJsonObj();
            b.Add("controllerPresent", ctl != null ? "true" : "false");
            int lastBuilt = -1; try { if (ctl != null) lastBuilt = ctl.LastBuiltForTest; } catch { }
            b.Add("lastBuilt", MainMenuJson.I(lastBuilt));
            int ebPathCreated = -1; string ebPathSource = null;
            try { ebPathCreated = EventBadgeController.LastCreatedCount; ebPathSource = EventBadgeController.LastSource; } catch { }
            b.Add("eventBadgePathCreated", MainMenuJson.I(ebPathCreated)).Add("eventBadgePathSource", MainMenuJson.Str(ebPathSource));
            int fbCount = -1, fbTiers = -1, fbWins = -1, fbScore = -1, fbCollected = -1, fbEvals = -1;
            string fbSource = null, fbReason = null, fbUtc = null;
            bool fbNavVisible = false, fbProviderAttached = false;
            try
            {
                fbCount = LocalEventRewardBadgeProvider.LastCreatedCount; fbTiers = LocalEventRewardBadgeProvider.LastClaimableTiers;
                fbWins = LocalEventRewardBadgeProvider.LastWins; fbScore = LocalEventRewardBadgeProvider.LastScore;
                fbCollected = LocalEventRewardBadgeProvider.LastCollected; fbEvals = LocalEventRewardBadgeProvider.Evaluations;
                fbSource = LocalEventRewardBadgeProvider.LastSource; fbReason = LocalEventRewardBadgeProvider.LastReason;
                fbUtc = LocalEventRewardBadgeProvider.LastEvaluatedUtc;
                fbNavVisible = MainMenuRuntime.NavItemShown(MainMenuRuntime.RewardsNavIndex);
                fbProviderAttached = MainMenuRuntime.LocalEventRewardBadgeProviderRegisteredForTest;
            }
            catch { }
            b.Add("localFallbackCreated", MainMenuJson.I(fbCount)).Add("localFallbackClaimableTiers", MainMenuJson.I(fbTiers))
             .Add("localFallbackWins", MainMenuJson.I(fbWins)).Add("localFallbackScore", MainMenuJson.I(fbScore))
             .Add("localFallbackCollected", MainMenuJson.I(fbCollected)).Add("localFallbackEvaluations", MainMenuJson.I(fbEvals))
             .Add("localFallbackSource", MainMenuJson.Str(fbSource)).Add("localFallbackReason", MainMenuJson.Str(fbReason))
             .Add("localFallbackEvaluatedUtc", MainMenuJson.Str(fbUtc))
             .Add("localFallbackNavIndex", MainMenuJson.I(MainMenuRuntime.RewardsNavIndex))
             .Add("localFallbackNavKey", MainMenuJson.Str("Rewards"))
             .Add("localFallbackNavProbeKey", MainMenuJson.Str("nav.rewards"))
             .Add("localFallbackNavVisible", fbNavVisible ? "true" : "false")
             .Add("localFallbackProviderRegistered", fbProviderAttached ? "true" : "false");
            var arr = new List<string>();
            var all = UObject.FindObjectsByType<EventBadge>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    var eb = all[i];
                    if (eb == null) continue;
                    var j = new MainMenuJsonObj();
                    j.Add("name", MainMenuJson.Str(eb.gameObject.name)).Add("activeSelf", eb.gameObject.activeSelf ? "true" : "false");
                    bool holderBound = false, textBound = false, playing = false; string txt = null;
                    try { holderBound = eb.notificationHolder != null; } catch { }
                    try { textBound = eb.notificationText != null; if (eb.notificationText != null) txt = eb.notificationText.Text; } catch { }
                    try { playing = eb.IsPlayingForTest; } catch { }
                    j.Add("holderBound", holderBound ? "true" : "false").Add("textBound", textBound ? "true" : "false").Add("playing", playing ? "true" : "false").Add("text", MainMenuJson.Str(txt));
                    arr.Add(j.ToString());
                }
            }
            b.Add("instances", MainMenuJson.RawArr(arr));
            return b.ToString();
        }

        // ============================================================ inbox（A9；仅窗存在时的轻量状态；内容非 vanilla）
        static InboxWindow FindInbox()
        {
            var all = UObject.FindObjectsByType<InboxWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all == null || all.Length == 0) return null;
            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].gameObject.activeInHierarchy) return all[i];
            return all[0];
        }

        static string BuildInbox()
        {
            var w = FindInbox();
            if (w == null) return new MainMenuJsonObj().Add("windowPresent", "false").ToString();
            var t = w.transform;
            var b = new MainMenuJsonObj();
            b.Add("windowPresent", "true").Add("activeSelf", w.gameObject.activeSelf ? "true" : "false").Add("activeInHierarchy", w.gameObject.activeInHierarchy ? "true" : "false");
            try { b.Add("windowState", MainMenuJson.Str(w.CurrentState.ToString())); } catch { }
            var title = Lab(t, "Content/Title");
            b.Add("titleText", MainMenuJson.Str(title != null ? title.Text : null));
            var list = F(t, "Content/Message List/Viewport/Content");
            b.Add("messageRowCount", MainMenuJson.I(list != null ? list.childCount : -1));
            var noNews = Lab(t, "Content/No News Warning");
            b.Add("noNewsPresent", noNews != null ? "true" : "false");
            return b.ToString();
        }
    }

    /// <summary>LateUpdate 泵（独立于 ~ShellRuntimePump；只在本探针启用且 WF_RUNTIME_DIR 非空时创建）。</summary>
    public sealed class MainMenuRuntimeStatePump : MonoBehaviour
    {
        void LateUpdate() { MainMenuRuntimeStateProbe.Tick(); }
        void OnApplicationQuit() { MainMenuRuntimeStateProbe.Shutdown(); }
        void OnDestroy() { MainMenuRuntimeStateProbe.OnPumpDestroyed(gameObject); }
    }

    // ============================================================ 最小 JSON 写出（invariant 数字、UTF-16 转义；不依赖底座私有 MiniJson/RtJson）
    internal static class MainMenuJson
    {
        const string Fmt = "0.########";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Num(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "null";
            return v.ToString(Fmt, Inv);
        }

        public static string I(int v) { return v.ToString(Inv); }

        public static string Str(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder(s.Length + 8);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20 || c == '\u2028' || c == '\u2029') sb.Append("\\u").Append(((int)c).ToString("x4", Inv));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        public static string RawArr(List<string> rawItems)
        {
            if (rawItems == null || rawItems.Count == 0) return "[]";
            return "[" + string.Join(",", rawItems.ToArray()) + "]";
        }

        public static string StrArr(List<string> items)
        {
            if (items == null || items.Count == 0) return "[]";
            var raw = new List<string>(items.Count);
            for (int i = 0; i < items.Count; i++) raw.Add(Str(items[i]));
            return RawArr(raw);
        }

        public static string ColorArr(Color c)
        {
            return "[" + Num((double)c.r) + "," + Num((double)c.g) + "," + Num((double)c.b) + "," + Num((double)c.a) + "]";
        }
    }

    internal sealed class MainMenuJsonObj
    {
        readonly List<string> _p = new List<string>(16);
        public MainMenuJsonObj Add(string key, string rawJson)
        {
            _p.Add(MainMenuJson.Str(key) + ":" + (rawJson ?? "null"));
            return this;
        }
        public MainMenuJsonObj S(string key, string value) { return Add(key, value == null ? "null" : MainMenuJson.Str(value)); }
        public MainMenuJsonObj B(string key, bool value) { return Add(key, value ? "true" : "false"); }
        public MainMenuJsonObj I(string key, int value) { return Add(key, MainMenuJson.I(value)); }
        public MainMenuJsonObj N(string key, double value) { return Add(key, MainMenuJson.Num(value)); }
        public override string ToString() { return "{" + string.Join(",", _p.ToArray()) + "}"; }
    }
}
