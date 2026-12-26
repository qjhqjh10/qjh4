// CollectionRuntimeProbeInteraction.cs — 会话446 · B 域专用「只读交互轨迹」探针（默认休眠）
//
// 用途：在真实真鼠标/滚轮/按键输入下，逐帧记录「指针状态 → 命中/悬停对象 → 拖拽目标位姿/alpha → 滚动偏移」，
//       补通用 ShellRuntimeProbe（只读注册目标属性、不认识 PointerLayer/拖拽残影）抓不到的交互动态。
// 门控：WF_RUNTIME_DIR 非空 且 WF_RUNTIME_INTERACTION != "0"（默认开）。未设 ⇒ 不建对象、不建文件、不读 Input。
// 输出：<WF_RUNTIME_DIR>/interaction_trace.jsonl（UTF-8 无 BOM、LF、invariant 数字；schema = wf-interaction-trace/1）
//   {"kind":"meta",...} 首行；{"kind":"pointer_event","type":"down|up|wheel|hover_change",...}；
//   {"kind":"interaction_sample",...} 热态逐帧 / 冷却后尾随 350ms；空闲时每 WF_RUNTIME_INTERACTION_IDLE_MS（默认 500）一行心跳。
// 只读边界（🔴 不写任何游戏输入/状态）：
//   · 只用 UnityEngine.Input 的只读查询（mousePosition / GetMouseButton / mouseScrollDelta / GetKey）——工程 activeInputHandler=2（旧+新并存），
//     产品 BattleDriver 等也走 UnityEngine.Input ⇒ 可编译。⛔ 不调用 Input.Simulate*、不写 PointerLayer/EventSystem 任何字段。
//   · 读 PointerLayer 的公开只读 getter（实例引用取私有静态 _inst，不调会懒建对象的 Instance getter）：HoveredButton / ItemDragging / ItemPressActive / DraggingItemButton / DraggingScroll /
//     TextEditing / TextBuffer(只记长度) / Selected / PointerLayer.InputEnabled。
//   · 读 CollectionWindow 公开只读字段：DeckDragActive / DeckDragFromPos / DeckCells / CardsScroll 等 MenuScroll 公开 Offset/Velocity/Dragging。
//   · 读 DeckRuntime 公开只读 getter：UiDraggingForTest / UiDragSlotViewForTest / UiDragRowForTest / UiRowDragArmed / UiRowDragDetachedId /
//     UiCardGhostGo / UiCosmeticPreviewGo / UiCosmeticDragging / UiCosmeticPreviewActive / DragPiecesFollowingCount / DragAutoScrollDeltaForTest /
//     UiHoverKeys() / PoolScrollPx / DeckScrollPx / UiCosmScrollPx 等；另只读反射 2 个私有量：_cardDragNode(跟手父节点)、
//     _dragPieces(每项 t/offset/queue) —— 全为读引用/读值，不调方法、不改容器；cosmetic 预览走公开 UiCosmeticPreviewGo。
//   · 读 RewardsWindow.tabs 里 ForgeTab/CampaignTab 的公开 MenuScroll（TrackScroll/ArmyScroll）；读 CardDetailPopup.LastOpened 公开 SlotView/IsSwapping。
//   · 鼠标屏幕坐标→1920×1080 左上原点的换算只是「按帧比例估算」(design_est_*)，不是产品 LayoutSpace 的正式换算；产品实际命中另由 PointerLayer 读数给。
//   · 异常安全：整帧 try/catch；连续异常 >30 帧自动停写（不影响游戏）。缓冲写盘：事件立即 flush，样本每 0.25s/30 行 flush，退出时 flush。
// 未覆盖边界（设计文档 §交互轨迹）：① 原生 uGUI/新 InputSystem 路由的悬停对象读不到（复刻外壳自绘走 PointerLayer，已覆盖）；
//   ② WindowButton 的 tint/材质切换、粒子/SFX、文本编辑 IME 逐键不做；③ 不读/不落剪贴板；④ 本文件不被 wf_runtime_diff.py 消费（独立 schema，后续适配器）。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>B 域只读交互轨迹探针（默认休眠；仅 WF_RUNTIME_DIR 门控）。</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class CollectionInteractionTraceProbe : MonoBehaviour
    {
        public const string Schema = "wf-interaction-trace/1";
        public const string ProbeName = "CollectionInteractionTraceProbe/1";
        public const string FileName = "interaction_trace.jsonl";

        static CollectionInteractionTraceProbe _instance;
        StreamWriter _w;
        bool _enabled;
        bool _closed;
        int _seq;
        int _errors;
        double _lastFlush;
        int _sinceFlush;

        double _idleMs = 500.0;
        double _tailMs = 350.0;
        string _scenario = "", _domain = "";

        bool _hasPrev;
        bool _prevL, _prevM, _prevR;
        Vector2 _prevWheel;
        string _prevHoverName, _prevHoverPath;
        double _tailUntilMs;
        double _lastHeartbeatMs;
        readonly Dictionary<string, double> _prevScrollOffsets = new Dictionary<string, double>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try
            {
                if (_instance != null) return;
                if (string.IsNullOrEmpty(CollectionProbeIo.Env("WF_RUNTIME_DIR"))) return;
                if (CollectionProbeIo.Env("WF_RUNTIME_INTERACTION") == "0") return;
                var go = new GameObject("~CollectionInteractionTraceProbe");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<CollectionInteractionTraceProbe>();
            }
            catch { /* 探针绝不影响启动 */ }
        }

        void Awake()
        {
            if (_instance != null && _instance != this) { try { Destroy(this); } catch { } return; }
            _instance = this;
            try
            {
                string dir = CollectionProbeIo.Env("WF_RUNTIME_DIR");
                if (string.IsNullOrEmpty(dir)) { _enabled = false; return; }
                _scenario = CollectionProbeIo.Env("WF_RUNTIME_SCENARIO") ?? "";
                _domain = CollectionProbeIo.Env("WF_RUNTIME_DOMAIN") ?? "";
                double idle; if (double.TryParse(CollectionProbeIo.Env("WF_RUNTIME_INTERACTION_IDLE_MS") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out idle) && idle >= 50.0) _idleMs = idle;
                double tail; if (double.TryParse(CollectionProbeIo.Env("WF_RUNTIME_INTERACTION_TAIL_MS") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out tail) && tail >= 0.0) _tailMs = tail;
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, FileName);
                _w = new StreamWriter(path, false, new UTF8Encoding(false));
                _w.NewLine = "\n";
                _w.AutoFlush = false;
                _enabled = true;
                _lastFlush = Time.realtimeSinceStartup;
                var meta = CollectionProbeIo.Obj(
                    "schema", Schema, "kind", "meta", "side", "replica", "probe", ProbeName, "probeVersion", 1,
                    "domain", string.IsNullOrEmpty(_domain) ? "B.collection_deck_reward" : _domain, "scenario", _scenario,
                    "utc", CollectionProbeIo.IsoNow(), "utc_ms", CollectionProbeIo.UtcMs(),
                    "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()), "app_time_s", CollectionProbeIo.Dbl(Time.time),
                    "frame", Time.frameCount, "unity", Application.unityVersion, "platform", Application.platform.ToString(),
                    "screen", CollectionProbeIo.Obj("width", Screen.width, "height", Screen.height, "y_origin", "bottom-left"),
                    "idle_ms", _idleMs, "tail_ms", _tailMs, "time_scale", CollectionProbeIo.Dbl(Time.timeScale),
                    "pointer_source", "UnityEngine.Input (read-only queries; activeInputHandler=2 both)",
                    "design_est_basis", "mouse_px / screen * (1920,1080) with top-left origin (estimate only; not product LayoutSpace)",
                    "read_only_sources", new List<object> {
                        "UnityEngine.Input.mousePosition/GetMouseButton/mouseScrollDelta/GetKey (read-only)",
                        "PointerLayer private static _inst (read-only reflection; NOT the lazy-creating Instance getter) → HoveredButton/DraggingItemButton/DraggingScroll/ItemDragging/ItemPressActive/TextEditing/TextBuffer.Length/Selected/InputEnabled",
                        "CollectionWindow.DeckDragActive/DeckDragFromPos/DeckCells + public MenuScroll fields",
                        "DeckRuntime.Instance public read-only Ui* getters (UiDraggingForTest/UiDragSlotViewForTest/UiCardGhostGo/UiCosmeticPreviewGo/UiCosmeticDragging/UiCosmeticPreviewActive/DragPiecesFollowingCount/DragAutoScrollDeltaForTest/UiHoverKeys/scroll px...)",
                        "read-only reflection: DeckRuntime._cardDragNode, DeckRuntime._dragPieces (t/offset/queue); cosmetic preview via public UiCosmeticPreviewGo",
                        "RewardsWindow.tabs public MenuScroll (ForgeTab/CampaignTab TrackScroll/ArmyScroll)",
                        "CardDetailPopup.LastOpened public SlotView/IsSwapping (slot transforms only)"
                    },
                    "notes", "只读；不改输入状态/不驱动 UI；热态逐帧、冷却尾随、空闲心跳；独立于 wf-runtime-trace/1 与 wf_runtime_diff.py"
                );
                WriteLine(CollectionProbeJson.Serialize(meta));
                Flush();
            }
            catch (Exception e)
            {
                _enabled = false;
                try { Debug.LogWarning("[CollectionInteractionTraceProbe] 初始化失败（探针关闭，不影响游戏）：" + e.Message); } catch { }
                CloseQuiet();
            }
        }

        void OnApplicationQuit() { Flush(); CloseQuiet(); }
        void OnDestroy()
        {
            Flush(); CloseQuiet();
            if (_instance == this) _instance = null;
        }

        void CloseQuiet()
        {
            if (_closed) return;
            _closed = true; _enabled = false;
            try { if (_w != null) { _w.Flush(); _w.Dispose(); } } catch { }
            _w = null;
        }

        void Flush()
        {
            try { if (_w != null) { _w.Flush(); _lastFlush = Time.realtimeSinceStartup; _sinceFlush = 0; } } catch { }
        }

        void WriteLine(string line)
        {
            if (_w == null) return;
            try { _w.WriteLine(line); _sinceFlush++; } catch { }
        }

        static T G<T>(Func<T> f, T fallback) { try { return f(); } catch { return fallback; } }
        static double? D(double v) { return CollectionProbeIo.Dbl(v); }
        static double? D(float v) { return CollectionProbeIo.Dbl(v); }
        static List<object> V3(Vector3 v) { return new List<object> { D(v.x), D(v.y), D(v.z) }; }

        /// <summary>只读采样一个 Transform 的位姿/缩放/旋转/alpha（alpha 优先 CanvasGroup，其次首块 ImageQuad.Tint.a）。</summary>
        static Dictionary<string, object> SampleTransform(Transform t)
        {
            if (t == null) return null;
            try
            {
                GameObject go = t.gameObject;
                Vector3 lp = t.localPosition, ls = t.localScale, le = t.localEulerAngles, wp = t.position;
                double? alpha = null; string alphaSrc = null;
                CanvasGroup cg = t.GetComponent<CanvasGroup>();
                if (cg != null) { alpha = D(cg.alpha); alphaSrc = "CanvasGroup"; }
                else
                {
                    ImageQuad q = t.GetComponent<ImageQuad>();
                    if (q == null) q = t.GetComponentInChildren<ImageQuad>(true);
                    if (q != null) { try { alpha = D(q.Tint.a); alphaSrc = "ImageQuad.Tint"; } catch { } }
                    else
                    {
                        Label lb = t.GetComponentInChildren<Label>(true);
                        if (lb != null) { try { alpha = D(lb.color.a); alphaSrc = "Label.color"; } catch { } }
                    }
                }
                return CollectionProbeIo.Obj(
                    "name", go.name, "active_self", go.activeSelf, "active_in_hierarchy", go.activeInHierarchy,
                    "local_pos", V3(lp), "local_scale", V3(ls), "local_euler", V3(le), "world_pos", V3(wp),
                    "alpha", alpha, "alpha_source", alphaSrc);
            }
            catch { return null; }
        }

        static Dictionary<string, object> PointerInfo(Component c)
        {
            if (c == null) return null;
            try
            {
                GameObject go = c.gameObject;
                return CollectionProbeIo.Obj("name", go != null ? go.name : null, "path", CollectionProbeIo.PathOf(c.transform),
                    "component", c.GetType().Name, "active_in_hierarchy", go != null && go.activeInHierarchy);
            }
            catch { return null; }
        }

        void EmitPointerEvent(string type, string button, Vector3 mouse, float dx, float dy, Vector2 wheel, string hoverName, string hoverPath)
        {
            _seq++;
            var d = CollectionProbeIo.Obj(
                "schema", Schema, "kind", "pointer_event", "type", type, "seq", _seq,
                "t_ms", D(CollectionProbeIo.NowMs()), "app_time_s", D(Time.time), "frame", Time.frameCount, "utc_ms", CollectionProbeIo.UtcMs(),
                "scenario", _scenario, "button", button,
                "mouse_px", new List<object> { D(mouse.x), D(mouse.y) }, "design_est", new List<object> { D(dx), D(dy) },
                "wheel", new List<object> { D(wheel.x), D(wheel.y) },
                "hovered_name", hoverName, "hovered_path", hoverPath);
            WriteLine(CollectionProbeJson.Serialize(d));
            Flush();
        }

        void AddScroll(string name, MenuScroll s, List<object> list, Dictionary<string, double> next, ref bool active)
        {
            if (s == null) return;
            try
            {
                double offset = G(() => (double)s.Offset, 0.0);
                double vel = G(() => (double)s.Velocity, 0.0);
                bool dragging = G(() => s.Dragging, false);
                double prev; bool had = _prevScrollOffsets.TryGetValue(name, out prev);
                bool moved = (had && Math.Abs(prev - offset) > 0.0001) || Math.Abs(vel) > 0.0001 || dragging;
                if (moved) active = true;
                next[name] = offset;
                list.Add(CollectionProbeIo.Obj("name", name, "offset", offset, "velocity", D(vel), "dragging", dragging,
                    "vertical", G(() => s.Vertical, false), "min_offset", D(G(() => s.MinOffset, 0f)), "max_offset", D(G(() => s.MaxOffset, 0f)),
                    "view_x1", D(G(() => s.Viewport.x1, 0f)), "view_y1", D(G(() => s.Viewport.y1, 0f)), "view_w", D(G(() => s.Viewport.W, 0f)), "view_h", D(G(() => s.Viewport.H, 0f)),
                    "owner", G(() => s.Owner != null ? s.Owner.name : null, null)));
            }
            catch { }
        }

        void LateUpdate()
        {
            if (!_enabled || _closed) return;
            try { Sample(); _errors = 0; }
            catch (Exception e)
            {
                _errors++;
                if (_errors == 1) { try { WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "error", "probe", ProbeName, "msg", e.GetType().Name + ": " + e.Message, "t_ms", D(CollectionProbeIo.NowMs())))); Flush(); } catch { } }
                if (_errors > 30) { _enabled = false; Flush(); }
            }
            try
            {
                double now = Time.realtimeSinceStartup;
                if (_w != null && (now - _lastFlush >= 0.25 || _sinceFlush >= 30)) Flush();
            }
            catch { }
        }

        void Sample()
        {
            double now = Time.realtimeSinceStartup;
            double nowMs = now * 1000.0;
            Vector3 mouse = Vector3.zero; bool left = false, right = false, middle = false; Vector2 wheel = Vector2.zero; bool esc = false, enter = false;
            try
            {
                mouse = Input.mousePosition;
                left = Input.GetMouseButton(0); right = Input.GetMouseButton(1); middle = Input.GetMouseButton(2);
                wheel = Input.mouseScrollDelta;
                esc = Input.GetKey(KeyCode.Escape); enter = Input.GetKey(KeyCode.Return);
            }
            catch { }
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            float dx = mouse.x / sw * 1920f;
            float dy = (1f - mouse.y / sh) * 1080f;

            // ---------- PointerLayer（只读 getter）
            // ⚠️ 不读 PointerLayer.Instance：该 getter 在 _inst 为空时会 new GameObject("Pointer Layer")（会催生产品对象）。
            //    改为只读私有静态 _inst；产品自己 Ensure 之前视为未创建（pointer_layer=null），绝不替它创建。
            PointerLayer pl = null; try { pl = CollectionProbeReflect.GetStatic(typeof(PointerLayer), "_inst") as PointerLayer; } catch { }
            Component hovered = null; Component dragItemBtn = null; Component selected = null; MenuScroll draggingScroll = null;
            bool itemDragging = false, itemPress = false, textEditing = false, inputEnabled = true; int textLen = 0;
            if (pl != null)
            {
                hovered = G<Component>(() => pl.HoveredButton, null);
                itemDragging = G(() => pl.ItemDragging, false);
                itemPress = G(() => pl.ItemPressActive, false);
                dragItemBtn = G<Component>(() => pl.DraggingItemButton, null);
                draggingScroll = G<MenuScroll>(() => pl.DraggingScroll, null);
                textEditing = G(() => pl.TextEditing, false);
                textLen = G(() => pl.TextBuffer != null ? pl.TextBuffer.Length : 0, 0);
                selected = G<Component>(() => pl.Selected, null);
                inputEnabled = G(() => PointerLayer.InputEnabled, true);
            }
            Dictionary<string, object> hoverInfo = PointerInfo(hovered);
            string hoverName = hoverInfo != null ? hoverInfo["name"] as string : null;
            string hoverPath = hoverInfo != null ? hoverInfo["path"] as string : null;

            bool hoverChanged = _hasPrev && !string.Equals(hoverPath ?? "", _prevHoverPath ?? "", StringComparison.Ordinal);
            if (_hasPrev)
            {
                if (left != _prevL) EmitPointerEvent(left ? "down" : "up", "left", mouse, dx, dy, wheel, hoverName, hoverPath);
                if (right != _prevR) EmitPointerEvent(right ? "down" : "up", "right", mouse, dx, dy, wheel, hoverName, hoverPath);
                if (middle != _prevM) EmitPointerEvent(middle ? "down" : "up", "middle", mouse, dx, dy, wheel, hoverName, hoverPath);
                if (Math.Abs(wheel.x) > 0.0001f || Math.Abs(wheel.y) > 0.0001f) EmitPointerEvent("wheel", null, mouse, dx, dy, wheel, hoverName, hoverPath);
                if (hoverChanged)
                {
                    EmitPointerEvent(string.IsNullOrEmpty(hoverPath) ? "hover_leave" : (string.IsNullOrEmpty(_prevHoverPath) ? "hover_enter" : "hover_change"), null, mouse, dx, dy, wheel, hoverName, hoverPath);
                    if (hovered != null && !string.IsNullOrEmpty(hoverPath))
                    {
                        // hover_change 事件里补一条 from（首行已写盘）；单独行保持事件形状一致
                        _seq++;
                        WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "pointer_event", "type", "hover_from", "seq", _seq,
                            "t_ms", D(CollectionProbeIo.NowMs()), "app_time_s", D(Time.time), "frame", Time.frameCount,
                            "from_name", _prevHoverName, "from_path", _prevHoverPath, "to_name", hoverName, "to_path", hoverPath)));
                    }
                }
            }

            // ---------- CollectionWindow（只读 getter / 公开字段）
            CollectionWindow cw = null;
            try { var wm = WindowsManager.Instance; if (wm != null) cw = wm.GetOpenWindow<CollectionWindow>(); if (cw != null && !cw.gameObject.activeInHierarchy) cw = null; } catch { cw = null; }
            bool colDeckDrag = false; int colDeckDragFrom = -1; Dictionary<string, object> colInfo = null;
            if (cw != null)
            {
                colDeckDrag = G(() => cw.DeckDragActive, false);
                colDeckDragFrom = G(() => cw.DeckDragFromPos, -1);
                colInfo = CollectionProbeIo.Obj("window_state", G(() => cw.CurrentState.ToString(), null), "tab", G(() => cw.CurrentTab.ToString(), null),
                    "deck_list_drag_active", colDeckDrag, "deck_list_drag_from_pos", colDeckDragFrom);
                if (colDeckDrag)
                {
                    var cells = new List<object>();
                    try
                    {
                        var list = cw.DeckCells;
                        int n = list != null ? Math.Min(list.Count, 64) : 0;
                        for (int i = 0; i < n; i++)
                        {
                            Dictionary<string, object> tr = SampleTransform(list[i]);
                            if (tr != null) { tr["slot"] = i; cells.Add(tr); }
                        }
                    }
                    catch { }
                    colInfo["deck_cells"] = cells;
                }
            }

            // ---------- DeckRuntime（只读公开 getter + 3 个只读反射引用）
            Dictionary<string, object> deckInfo = null; bool deckDragHot = false;
            DeckRuntime dr = null; try { dr = DeckRuntime.Instance; } catch { }
            if (dr != null && dr.Root != null)
            {
                bool dragging = G(() => dr.UiDraggingForTest, false);
                int dragSlotView = G(() => dr.UiDragSlotViewForTest, -1);
                int dragRow = G(() => dr.UiDragRowForTest, -1);
                bool rowArmed = G(() => dr.UiRowDragArmed, false);
                string detachedId = G(() => dr.UiRowDragDetachedId, null);
                bool ghostActive = G(() => dr.UiCardGhostActive, false);
                bool cosmDragging = G(() => dr.UiCosmeticDragging, false);
                bool previewActive = G(() => dr.UiCosmeticPreviewActive, false);
                int piecesCount = G(() => dr.DragPiecesFollowingCount, 0);
                float autoScrollDelta = G(() => dr.DragAutoScrollDeltaForTest, 0f);
                var hoverKeys = G<List<string>>(() => dr.UiHoverKeys(), null);

                GameObject ghostGo = G<GameObject>(() => dr.UiCardGhostGo, null);
                GameObject previewGo = G<GameObject>(() => dr.UiCosmeticPreviewGo, null);
                GameObject dragNodeGo = CollectionProbeReflect.GetField(dr, "_cardDragNode") as GameObject;

                var pieces = new List<object>();
                try
                {
                    var raw = CollectionProbeReflect.GetField(dr, "_dragPieces") as IEnumerable;
                    if (raw != null)
                    {
                        int guard = 0;
                        foreach (object dp in raw)
                        {
                            if (dp == null || guard++ >= 64) continue;
                            Transform pt = CollectionProbeReflect.GetField(dp, "t") as Transform;
                            object offObj = CollectionProbeReflect.GetField(dp, "offset");
                            Vector3 off = offObj is Vector3 ? (Vector3)offObj : Vector3.zero;
                            object qObj = CollectionProbeReflect.GetField(dp, "queue");
                            int q = qObj is int ? (int)qObj : -1;
                            pieces.Add(CollectionProbeIo.Obj("transform", SampleTransform(pt), "offset", V3(off), "queue", q));
                        }
                    }
                }
                catch { }

                object draggedCard = null;
                if (dragging && dragSlotView >= 0)
                {
                    try
                    {
                        Transform pcell = FindDeepByName(dr.Root, "pool_" + dragSlotView);
                        draggedCard = SampleTransform(pcell);
                    }
                    catch { }
                }

                deckDragHot = dragging || ghostActive || cosmDragging || previewActive || piecesCount > 0 || !string.IsNullOrEmpty(detachedId) || rowArmed || dragSlotView >= 0;

                var de = CollectionProbeIo.Obj(
                    "tab", G(() => dr.ActiveTab, -1), "root_active", dr.Root.gameObject.activeInHierarchy,
                    "row_drag_active", dragging, "drag_slot_view", dragSlotView, "drag_row", dragRow,
                    "row_drag_armed", rowArmed, "row_drag_detached_id", detachedId,
                    "card_ghost_active", ghostActive, "card_ghost", SampleTransform(ghostGo != null ? ghostGo.transform : null),
                    "card_drag_node", SampleTransform(dragNodeGo != null ? dragNodeGo.transform : null),
                    "dragged_pool_card", draggedCard,
                    "cosmetic_dragging", cosmDragging, "cosmetic_preview_active", previewActive,
                    "cosmetic_preview", SampleTransform(previewGo != null ? previewGo.transform : null),
                    "drag_pieces_count", piecesCount, "drag_pieces", pieces,
                    "drag_auto_scroll_delta", D(autoScrollDelta),
                    "scroll_pool_px", D(G(() => dr.PoolScrollPx, 0f)), "scroll_pool_max_px", D(G(() => dr.MaxPoolScrollPx, 0f)),
                    "scroll_deck_px", D(G(() => dr.DeckScrollPx, 0f)), "scroll_deck_max_px", D(G(() => dr.MaxDeckScrollPx, 0f)),
                    "scroll_cosmo_px", D(G(() => dr.UiCosmScrollPx, 0f)), "scroll_cosmo_max_px", D(G(() => dr.MaxCosmoScrollPx, 0f)),
                    "scroll_filter_px", D(G(() => dr.UiFilterScrollPx, 0f)),
                    "filter_drawer_slide", D(G(() => dr.FilterDrawerSlide, -1f)), "cosmo_filter_drawer_slide", D(G(() => dr.CosmoFilterDrawerSlide, -1f)),
                    "filters_open", G(() => dr.FiltersOpen, false), "cosmo_filters_open", G(() => dr.CosmoFiltersOpen, false),
                    "hover_keys", hoverKeys != null ? new List<object>(hoverKeys.ToArray()) : null,
                    "last_notice", G(() => dr.UiLastSay, null));
                deckInfo = de;
            }

            // ---------- 奖励页滚动对象（只读 tabs 里的公开 MenuScroll）
            RewardsWindow rw = null; try { var wm = WindowsManager.Instance; if (wm != null) rw = wm.GetOpenWindow<RewardsWindow>(); if (rw != null && !rw.gameObject.activeInHierarchy) rw = null; } catch { rw = null; }

            // ---------- 卡牌详情（只读公开 SlotView/IsSwapping）
            CardDetailPopup cd = null;
            try
            {
                cd = CardDetailPopup.LastOpened;
                if (cd != null && (!cd.gameObject.activeInHierarchy || !cd.IsOpen())) cd = null;
            }
            catch { cd = null; }
            Dictionary<string, object> detailInfo = null;
            if (cd != null)
            {
                var slots = new List<object>();
                int sc = G(() => cd.SlotCount, 0);
                for (int i = 0; i < sc && i < CollectionProbeMap.CardDetailSlots; i++)
                {
                    CardView v = null; int si = i; try { v = cd.SlotView(si); } catch { }
                    slots.Add(CollectionProbeIo.Obj("slot", si, "transform", SampleTransform(v != null ? v.transform : null)));
                }
                detailInfo = CollectionProbeIo.Obj("open", true, "card_id", G(() => cd.Card != null ? cd.Card.Id : null, null),
                    "slot_count", sc, "is_swapping", G(() => cd.IsSwapping, false), "slots", slots);
            }

            // ---------- 滚动对象汇总
            var scrolls = new List<object>(); var nextOffsets = new Dictionary<string, double>(StringComparer.Ordinal); bool scrollActive = false;
            AddScroll("pointer_layer.dragging", draggingScroll, scrolls, nextOffsets, ref scrollActive);
            if (cw != null)
            {
                AddScroll("col.cards", G<MenuScroll>(() => cw.CardsScroll, null), scrolls, nextOffsets, ref scrollActive);
                AddScroll("col.decks", G<MenuScroll>(() => cw.DeckScroll, null), scrolls, nextOffsets, ref scrollActive);
                AddScroll("col.cosmo", G<MenuScroll>(() => cw.CosmoScroll, null), scrolls, nextOffsets, ref scrollActive);
                AddScroll("col.styles", G<MenuScroll>(() => cw.StyleScroll, null), scrolls, nextOffsets, ref scrollActive);
                AddScroll("col.filter", G<MenuScroll>(() => cw.FilterScroll, null), scrolls, nextOffsets, ref scrollActive);
                AddScroll("col.deck_mode", G<MenuScroll>(() => cw.DeckModeScroll, null), scrolls, nextOffsets, ref scrollActive);
            }
            if (rw != null)
            {
                try
                {
                    for (int i = 0; i < rw.tabs.Count; i++)
                    {
                        var tab = rw.tabs[i];
                        var ft = tab as ForgeTab;
                        if (ft != null)
                        {
                            AddScroll("reward.forge.track", G<MenuScroll>(() => ft.TrackScroll, null), scrolls, nextOffsets, ref scrollActive);
                            AddScroll("reward.forge.army", G<MenuScroll>(() => ft.ArmyScroll, null), scrolls, nextOffsets, ref scrollActive);
                        }
                        var ct = tab as CampaignTab;
                        if (ct != null)
                        {
                            AddScroll("reward.campaign.track", G<MenuScroll>(() => ct.TrackScroll, null), scrolls, nextOffsets, ref scrollActive);
                            AddScroll("reward.campaign.army", G<MenuScroll>(() => ct.ArmyScroll, null), scrolls, nextOffsets, ref scrollActive);
                        }
                    }
                }
                catch { }
            }

            // ---------- 活跃判定 / 写盘节流
            bool anyButton = left || right || middle;
            bool pointerLayerBusy = itemDragging || itemPress || draggingScroll != null || textEditing;
            bool busy = anyButton || pointerLayerBusy || colDeckDrag || deckDragHot || scrollActive || Math.Abs(wheel.y) > 0.0001f || Math.Abs(wheel.x) > 0.0001f;
            if (busy) _tailUntilMs = nowMs + _tailMs;
            bool hot = busy || nowMs <= _tailUntilMs || hoverChanged;
            if (hot || nowMs - _lastHeartbeatMs >= _idleMs)
            {
                _lastHeartbeatMs = nowMs;
                _seq++;
                var pointerLayer = pl == null ? null : CollectionProbeIo.Obj(
                    "hovered", hoverInfo,
                    "item_press_active", itemPress, "item_dragging", itemDragging,
                    "dragging_item_button", PointerInfo(dragItemBtn),
                    "dragging_scroll", draggingScroll != null ? G(() => draggingScroll.Owner != null ? draggingScroll.Owner.name : "(unnamed)", null) : null,
                    "text_editing", textEditing, "text_len", textLen,
                    "selected", PointerInfo(selected), "input_enabled", inputEnabled);
                var sample = CollectionProbeIo.Obj(
                    "schema", Schema, "kind", "interaction_sample", "seq", _seq, "hot", hot,
                    "t_ms", D(nowMs), "app_time_s", D(Time.time), "frame", Time.frameCount, "utc_ms", CollectionProbeIo.UtcMs(),
                    "scaled_dt_ms", D(Time.deltaTime * 1000f), "unscaled_dt_ms", D(Time.unscaledDeltaTime * 1000f), "time_scale", D(Time.timeScale),
                    "scenario", _scenario,
                    "pointer", CollectionProbeIo.Obj(
                        "x", D(mouse.x), "y", D(mouse.y), "z", D(mouse.z),
                        "design_est_x", D(dx), "design_est_y", D(dy),
                        "buttons", CollectionProbeIo.Obj("left", left, "right", right, "middle", middle),
                        "wheel", new List<object> { D(wheel.x), D(wheel.y) },
                        "keys", CollectionProbeIo.Obj("esc", esc, "enter", enter)),
                    "pointer_layer", pointerLayer,
                    "collection", colInfo,
                    "deck_editor", deckInfo,
                    "card_detail", detailInfo,
                    "scrolls", scrolls,
                    "scroll_active", scrollActive);
                WriteLine(CollectionProbeJson.Serialize(sample));
            }

            // ---------- 更新上帧
            _prevL = left; _prevM = middle; _prevR = right; _prevWheel = wheel;
            _prevHoverName = hoverName; _prevHoverPath = hoverPath; _hasPrev = true;
            _prevScrollOffsets.Clear();
            foreach (var kv in nextOffsets) _prevScrollOffsets[kv.Key] = kv.Value;
        }

        static Transform FindDeepByName(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            var q = new Queue<Transform>(); q.Enqueue(root); int guard = 0;
            while (q.Count > 0 && guard++ < 30000)
            {
                Transform t = q.Dequeue(); if (t == null) continue;
                if (t.gameObject.name == name) return t;
                int n = 0; try { n = t.childCount; } catch { }
                for (int i = 0; i < n; i++) { Transform c = null; try { c = t.GetChild(i); } catch { } if (c != null) q.Enqueue(c); }
            }
            return null;
        }
    }
}
