// PointerLayer.cs — 阶段二「外壳」的**公共指针层**（全壳唯一一条「真鼠标 → 界面」的路径）
//
// ============================ 为什么必须有 ============================
// 🔴 2026-09-23 查出（详据见 `项目任务.md` §三 第 15 条 **第 23 条**）：**整层菜单在真鼠标下点不动** ——
//    `WindowButton` 只实现老式的 `OnMouseUpAsButton()`（`Shell/WindowButton.cs`；⚠️ 2026-10-19 订正：原写 `Shell/PromptPopup.cs`），而
//      ① **Unity 要求同一物体上有 `Collider` 才会派发它**，本工程却**零处 `AddComponent<...Collider>`**
//         （`ImageQuad` 里 0 处引用；只有 `BoardLayout.cs` 里那句 `DestroyImmediate(…GetComponent<Collider>())` / `Editor/CardBaseDemo.cs` 里那句 `DestroyImmediate(floor.GetComponent<Collider>())` 两处**删** collider）；
//      ② `ProjectSettings.asset:932 activeInputHandler: **1**` = **只用新 Input System**
//         ⇒ 老式 `OnMouseXxx` 系列**根本不派发**。
//    ⇒ 自检之所以一直全绿，是因为它们走 `ClickForTest()` **直调 action**（那条注释写得很清楚）。
// ✅ **能点的先例就在工程里**：**卡组编辑**走 `Mouse.current` 轮询 + 自己算命中
//    （`Deck/DeckRuntime.cs` 的 `HandlePointer()` / `Hit()` —— ⛔ 按【符号】认，别抄行号），用户验过「左键看大图 / 右键加牌 / 滚轮」。
//    ⇒ 把那条路**收口成这一份**：`WindowButton` 与滚动区都从它拿输入
//      （CLAUDE.md §三：两处写同一条规则 = 迟早不一致）。
//
// ============================ 它做什么 ============================
// 每帧（**只在 Play 里跑** —— 批处理下 MonoBehaviour 的 `Update` 不执行，
// 所以它对自检完全无副作用；自检要验就直调 `ClickAt`/`WheelAt`/`HoverAt`/`DragAt`/`TickAt`/`KeyFrame`）：
//   ① 滚轮 → 命中哪个滚动区就滚哪个（`MenuScroll.Wheel`）
//   ② 左键 → **按下与抬起落在同一个 `WindowButton` 上**才算点中（UGUI 的语义），调它的 `onClick`
//   ③ 🆕 **悬停**（`HoverAt`）→ 指针下那一颗进/出悬停态（原版 UGUI 的 `IPointerEnter/Exit`）
//   ④ 🆕 **拖拽**（`DragAt`）→ 越过 **5px** 阈值就把这一套动作判成「拖滚动区」，
//      抬起时**不再点按钮**（原版串行值 `m_DragThreshold = 5`，`Intro.unity:5429`；⚠️ 2026-11-04 订正：原写 `EventSystem.cs:68` 的 **10** —— 那是 **uGUI 默认值**，不是原版值）
//   ⑤ 🆕 **推进滚动区的惯性/回弹**（`TickScrolls` → `MenuScroll.Tick`）
//   ⑥ 🆕 **A49 键盘导航**：ESC 关当前窗（门槛 = 那扇窗自己的 `closeOnEsc`）+ 方向键选 + 回车确认
//      （`KeyFrame`；判据与「我们挑的」三处 → 下面「键盘导航（A49）」那一节）
// 命中顺序：**渲染队列大的先**（画在上面的先吃），同队列再比 `z`（越小越靠前 —— 照 `CardInteraction.HitTest`）；
//           **队列与 z 都相同 ⇒ 后兄弟优先**（= 原版 uGUI 的层级遍历序，见 `IsAboveInHierarchy`；2026-10-22 W62-D2）。
//
// ⚠️ **仍没实现的（出声，不静默）**：
//   · ✅ **摇杆/手柄那条输入 —— 2026-10-17（T12）已接**：左摇杆（原版 type=2 的 axis 0/1）→ 方向；
//     `Submit` 的 `joystick button 0` → `buttonSouth`；`Cancel` 的 `joystick button 1` → `buttonEast`。
//     判据 → 「键盘导航」那一节 ② 与 `Update` 里那段。
//   · ✅ **选中态的视觉**（原版 `Selectable` 的 `Selected` 态）—— **2026-10-07（A77⑮①）做了**：
//     `WindowButton.SetSelected` + `WindowButton.BtnState`（优先级照 UGUI `currentSelectionState`），
//     本文件的 `Select()` 负责通知「原来那颗退、新那颗上」（见那个方法的注释）。
//   · **右键**：🔴 **原版就没有** —— UGUI `Button.OnPointerClick` 首行就是
//     `if (eventData.button != PointerEventData.InputButton.Left) return;`（`Button.cs`）⇒
//     原版 UI 对右键**什么都不做**。我们跟着不做（铁律 11 的「原版本身就没有」那一档）。
//   · **悬停换图**（原版 `SpriteSwap` 那 630 个按钮）—— 本版只做了统一色偏，**已记账**（同上）。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CardPresentation
{
    /// <summary>指针层。**惰性取用**（`Instance` 没有就现建一台）—— 不依赖 `Awake/OnEnable`：
    /// 🔴 2026-09-23 踩过：自检跑在**编辑模式**，而编辑模式下 `Awake/OnEnable` **只对 `[ExecuteAlways]` 的脚本**才跑
    /// （`WindowHolder` 正是因此才加那个特性 + 显式 `RegisterNow()`）。指针层**不挂 `[ExecuteAlways]`**：
    /// 挂了的话编辑器里开着场景也会轮询鼠标、点一下场景就派发按钮，得不偿失。</summary>
    [DefaultExecutionOrder(-50)]
    public class PointerLayer : MonoBehaviour
    {
        static PointerLayer _inst;

        /// <summary>当前这一台；**没有就现建一台**（见类注释：不依赖生命周期回调）。</summary>
        public static PointerLayer Instance
        {
            get
            {
                if (_inst != null) return _inst;
                _inst = Object.FindFirstObjectByType<PointerLayer>();
                if (_inst == null)
                {
                    var go = new GameObject("Pointer Layer");
                    // 🔴 2026-10-11 修（真鼠标点不动 · A1491）：**必须活过场景切换**。
                    //   不这么做时它落在**当前场景**里，而「切主菜单」是单场景加载 ⇒ 随 Shell 场景一起被销毁，
                    //   之后**运行期再没有任何人重建它**（全仓唯一的「惰性现建」在 `#if UNITY_EDITOR` 的自检里）
                    //   ⇒ 真鼠标点击从此无声：无日志、无异常、无报错。
                    //
                    // 🔴🔴 **2026-10-11 就地补修（铁律 5）—— 上面那一句【必须加 `isPlaying` 闸】。**
                    //   **症状**：加完之后 `MainMenuScene.Run` **整条崩**（`InvalidOperationException: The following
                    //   game object is invoking the DontDestroyOnLoad method: Pointer Layer. Notice that
                    //   DontDestroyOnLoad can only be used in play mode and, as such, cannot be part of an editor
                    //   script.`，栈 = `TopBar.OpenSettings → WindowsManager.OpenByRef → EnsureHost →
                    //   PointerLayer.Ensure → get_Instance`）。**实测日志** → `_tmp_view/ui_1019/menu_run.log`。
                    //   **错因**：编辑器宿主（`MainMenuScene.Run` 一族）**不在 Play 模式**下跑，
                    //   而 `EnsureHost` 会走这条 getter ⇒ 只要有哪条自检开一次窗就抛。
                    //   🔑 **本仓早就记过这个坑**：`Battle/RemnantSfx.cs` 的 `DontDestroyOnLoad` 写着「**绝不要 `DontDestroyOnLoad`
                    //   —— 它在编辑器 / 批处理里会直接抛**」，正解写法在 `Net/NetRuntime.cs`：
                    //   `if (Application.isPlaying && …) Object.DontDestroyOnLoad(go);`
                    //   ⚠️ 这个坑**第十五会话没被发现**，因为那一会话按口径「一条自检都没跑」——
                    //   正好是「player 里修好了、批处理里全崩」的反向版本（`A1504`）。
                    if (Application.isPlaying) Object.DontDestroyOnLoad(go);
                    _inst = go.AddComponent<PointerLayer>();
                }
                return _inst;
            }
        }

        readonly List<MenuScroll> _scrolls = new List<MenuScroll>();
        WindowButton _down;

        // ---- 悬停 / 按下 / 拖拽 的运行时状态（照 UGUI `EventSystem` + `StandaloneInputModule`）----
        /// <summary>原版 `EventSystem.m_DragThreshold` 的**序列化值 = 5**（`Intro.unity:5429`；⚠️ 2026-11-04 订正：原写「默认值（`EventSystem.cs:68`）」= 10，那是 **uGUI 默认值**、不是原版值）。
        /// 越过它 ⇒ 这一套「按下 → 抬起」判成拖拽，**抬起时不再点按钮**。</summary>
        public const float DragThreshold = 5f;

        WindowButton _hover;
        MenuScroll _dragScroll;
        Vector2 _pressPx, _lastPx;
        bool _pressed, _dragging, _haveLastPx;

        // ---- 🆕 2026-10-25（拖拽排序前置件）：**按件拖拽** ----
        // 判据 = 原版 `DragAndDropItem` + `RecyclableScrollRect` 那一族（转引 →
        //   `资料/完全复刻/报告/C_收藏_第1轮.md` §③ 请求 1 ②）；本轮只补**输入层**（move / up 的分发），
        //   数据重排（`ReorderCollectionByHierarchy`）与格子接线归收藏线。
        // 🔴 **与滚动区互斥，且可拖件优先**（用户给的规格原话：「先判可拖件，再判滚动区」）。
        struct DragSource
        {
            public WindowButton Button;
            public System.Action<Vector2> OnDrag;    // 每次移动发（设计 px）
            public System.Action<Vector2> OnDrop;    // 抬起发（设计 px；**只有真的拖起来过才发**）
            public bool ScrollGate;                  // 🆕 B141-W32 · 3-10：这颗件要不要走原版的方向门（= 原版 `DragAndDropItem.Initialize(父 ScrollRect)` 那一档）
        }
        readonly List<DragSource> _drags = new List<DragSource>();
        DragSource _dragItem;
        bool _itemDragging;

        /// <summary>正在被拖的那颗按钮（没在拖件 ⇒ null）。</summary>
        public WindowButton DraggingItemButton { get { return _itemDragging && _dragItem.Button != null ? _dragItem.Button : null; } }
        /// <summary>拖件状态（自检读口）：按下了可拖件吗 / 已经在拖了吗。</summary>
        public bool ItemPressActive { get { return _dragItem.Button != null; } }
        public bool ItemDragging { get { return _itemDragging; } }
        /// <summary>🆕 2026-10-18（`N67`）：「键盘设备不可见」那条警告只报一次（别每帧刷屏）。</summary>
        bool _warnedNoKeyboard;

        /// <summary>此刻指针压着的那一颗（没有就是 null）。</summary>
        public WindowButton HoveredButton { get { return _hover; } }
        /// <summary>正在拖的滚动区（没在拖就是 null）。</summary>
        public MenuScroll DraggingScroll { get { return _dragging ? _dragScroll : null; } }

        // ============================================================ 文本焦点（键盘）
        //
        // 类头原来写着「**键盘：本轮没实现**」—— 2026-09-23 做「Cards 页完整筛选面板」时补上：
        // 那一栏第 1 行是**搜索框**（原版 `CardNameFilter` + `EverguildInputField` + `TMP_InputField`），
        // 没有键盘它就是个死框（红线：不许静默失败）。**将来的 `Import Deck Popup` 也要它。**
        //
        // ⚠️ **收口不到卡组编辑那一套**：那边是 `DeckRuntime.Update` 里自己轮询 `Keyboard.current`
        //    + `onTextInput`（`Deck/DeckRuntime.cs` 的 `HandleTyping`），它不是 `WindowButton` 体系。
        //    这份是给**外壳/菜单**用的，两者**语义相同、各写一份**（明账，与「滚动也是两份」同性质）。
        //
        // 用法：`BeginText(初值, 上限, 提交, 取消, 每次改动)`；自检直调 `TypeChar/Backspace/EndText`
        //（批处理里 `Update` 不跑 ⇒ 这三条是自检唯一入口）。

        /// <summary>有焦点没有。</summary>
        public bool TextEditing { get { return _editing; } }
        /// <summary>当前编辑缓冲。</summary>
        public string TextBuffer { get { return _buf; } }

        bool _editing;
        string _buf = "";
        int _maxLen = 24;
        System.Action<string> _onCommitText, _onChangedText;
        System.Action _onCancelText;
        readonly List<char> _typed = new List<char>();

        public void BeginText(string initial, int maxLen, System.Action<string> onCommit,
                              System.Action onCancel = null, System.Action<string> onChanged = null)
        {
            _editing = true; InputTextFrame.Claim(this);   // ✅ 已复刻（2026-11-05 · B144-A · 迁旧输入后打字没有事件 ⇒ 由 `InputTextFrame` 每帧取 `Input.inputString`，见该类的契约）
            _buf = initial ?? "";
            _maxLen = maxLen > 0 ? maxLen : 24;
            _onCommitText = onCommit; _onCancelText = onCancel; _onChangedText = onChanged;
            _typed.Clear();
            if (_onChangedText != null) _onChangedText(_buf);
        }

        public void TypeChar(char c)
        {
            if (!_editing || char.IsControl(c) || _buf.Length >= _maxLen) return;
            _buf += c;
            if (_onChangedText != null) _onChangedText(_buf);
        }

        public void Backspace()
        {
            if (!_editing || _buf.Length == 0) return;
            _buf = _buf.Substring(0, _buf.Length - 1);
            if (_onChangedText != null) _onChangedText(_buf);
        }

        /// <summary>结束编辑。**提交与取消走同一个函数**（两条路各写一份迟早不一致 —— 照 `DeckRuntime.EndTextEdit`）。</summary>
        public void EndText(bool commit)
        {
            if (!_editing) return;
            string s = _buf;
            _editing = false; _buf = ""; _typed.Clear(); InputTextFrame.Release(this);   // ✅ 2026-11-05 B144-A：交还打字焦点（见 `BeginText`）
            var cb = commit ? _onCommitText : null;
            var cb2 = _onCancelText;
            _onCommitText = null; _onCancelText = null; _onChangedText = null;
            if (cb != null) cb(s);
            else if (cb2 != null) cb2();
        }

        void HandleTyping()
        {
            if (!_inputEnabled || !_editing) return;   // 🆕 2026-10-28（B93_E24）：输入层停用 ⇒ 打字整段不跑（= 原版 `Process()` 不跑、`SendUpdateEventToSelectedObject` 压根没被调用，`StandaloneInputModule.cs:299`）
            foreach (char __c in InputTextFrame.Take(this)) OnText(__c);   // ✅ 已复刻（2026-11-05 · B144-A · `onTextInput` 事件 → 每帧取 `Input.inputString`；「同一帧只取一次 / 只有焦点能取」由 `InputTextFrame` 保证）
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // 🆕 **2026-10-18（`N67`）出声**：这一下 ESC 是「取消编辑」、**不是**「关窗」——
                //   原来两条都静默，日志里分不出「ESC 被文本框吃掉」与「ESC 根本没进来」。
                Debug.Log("[Key] ESC ⇒ **结束文本框编辑（取消）**；这一下按原版**不关窗**"
                          + "（`PointerLayer.Update` 的 `wasEditing` 守卫）—— 再按一次才是关窗。");
                EndText(false); return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { EndText(true); return; }   // ✅ 2026-11-05 B144-A：`enterKey/numpadEnterKey` → `Return/KeypadEnter`，1:1
            // 🆕 2026-11-03（B121-COLL-01）：Ctrl+V 粘贴 —— 判据与「为什么 TypeChar 仍拒 `\n`」见类尾 `InsertText` 的 doc
            if (Input.GetKeyDown(KeyCode.Backspace)) Backspace(); if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.V)) InsertText(GUIUtility.systemCopyBuffer); for (int i = 0; i < _typed.Count; i++) TypeChar(_typed[i]);   // ✅ 2026-11-05 B144-A：`backspaceKey/ctrlKey/vKey` → `Backspace`/左右 Ctrl/`V`，1:1
            _typed.Clear();
        }

        // ⚠️ `OnEnable/OnDisable` 是**全类唯一一份**（下面 `_inst` 的清理也在这两个里）——
        //    2026-09-23 加键盘时一度各写了一份 ⇒ `error CS0111: already defines a member`。
        void OnEnable()
        {
            // 🆕 2026-12-27（会话447 追修 · 真鼠标一次单击把勾选行翻了两次）：**指针层必须全场只有一台**。
            //   症状（s448 Player 实跑）：点「超采样」一行，`ToggleSuperSampling` 连续跑两次（开→关），净结果不变；
            //   同次点页签只记一次。页签 `WindowButton` 有 `allowClickWhenAlreadySelected=false` + `isOn` 守卫：
            //   第一台把 `Current` 切过去后，第二台的重复派发被守卫吃掉 ⇒ 日志只一条；勾选行没有这道守卫，于是两台的
            //   `Update()` 各派发一次 `Click()`。
            //   根因（静态 + Player 日志 `[PL] OnEnable 场景=DontDestroyOnLoad` 后又一条 `场景=MainMenu`）：
            //   ① `Instance` 在启动期 `new GameObject("Pointer Layer") + DontDestroyOnLoad` 建的第一台常驻；
            //   ② `Assets/CardPresentation/Scenes/MainMenu.unity` 里还烘着一台**序列化的 `PointerLayer`**（运行时惰性建的
            //      对象被存进场景），场景加载后它也 `OnEnable` 并逐帧 `Update()`；旧 `OnEnable` 只打日志不认 `_inst`
            //      ⇒ 两台同时派发。`ShowDropdown`/`HideAllDropdowns` 等幂等动作看不出，非幂等开关一按就暴露。
            //   修法：**只在真 Play**（编辑态自检允许 `AddComponent<PointerLayer>()` 做文本夹具，行为不变）——
            //   第一台在 `OnEnable` 就认领 `_inst`；后来者发现 `_inst` 已是别人 ⇒ 立刻 `enabled=false` 停掉自己的
            //   `Update`，并 `Destroy(this)` 摘掉这个重复组件（⛔ 不销毁它所在的整个 GameObject）。不依赖场景资产清理。
            if (Application.isPlaying && _inst != null && _inst != this)
            {
                Debug.LogWarning("[PL] 检测到重复的 `PointerLayer`（场景=" + gameObject.scene.name + " 父="
                               + (transform.parent != null ? transform.parent.name : "<null>")
                               + "）⇒ 本台**停用并摘除**，派发只由常驻那一台做（防一次真点被两路 Update 各点一次）。");
                enabled = false;
                Destroy(this);
                return;
            }
            if (Application.isPlaying && _inst == null) _inst = this;
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧输入后**没有** `onTextInput` 事件）：打字改由 `InputTextFrame` 每帧取 `Input.inputString`，见 `BeginText`/`HandleTyping`
            // 🩺 2026-10-11 临时诊断（`A1491` 收口前删）：指针层什么时候活起来、挂在谁下面
            Debug.Log($"[PL] OnEnable 父={(transform.parent != null ? transform.parent.name : "<null>")} 场景={gameObject.scene.name}");
        }

        void OnDisable()
        {
            // ✅ 2026-11-05 B144-A：没有事件要退订了（见 `OnEnable` 那一行）；焦点由 `EndText` 的 `InputTextFrame.Release(this)` 交还
            if (_inst == this) _inst = null;
            // 🩺 2026-10-11 临时诊断（`A1491` 收口前删）：**它是不是在这里死的**
            Debug.Log($"[PL] OnDisable 场景={gameObject.scene.name} 父={(transform.parent != null ? transform.parent.name : "<null>")}");
        }

        void OnText(char c) { if (_editing && !char.IsControl(c)) _typed.Add(c); }

        /// <summary>没有就建一台。`root` 给了就当它的子节点。</summary>
        public static PointerLayer Ensure(Transform root = null)
        {
            // 🔴 2026-10-10 修（真鼠标在 player 里点不动 · 见账 `A1491`）：
            //   **`SetParent` 那一支原来是【死代码】** —— `Instance` 的 getter 自己就会惰性现建一台
            //   **无父**的，于是第一句 `return` 直接把它带走了，下面那句 `SetParent(root)` 永远到不了。
            //   后果：指针层落在**当前场景**里，而「切主菜单」是**单场景加载**（`ShellRuntime.LoadMainMenu`）
            //   ⇒ 壳场景卸载时它一起被销毁，`OnDisable` 又把 `_inst` 清掉
            //   ⇒ **运行期再没有任何人建它**（全仓唯一的「惰性现建」调用点在 `MenuDraw` 的
            //   `#if UNITY_EDITOR` 自检里）⇒ **真鼠标点击从此无声、无日志、无异常**。
            // 🔴 2026-10-11 **再修 · 第一次修错了，留痕**（同账 `A1491`）：
            //   上一次的改法是「给它 `SetParent(root)`」—— **那反而把它害死了**：
            //   挂到壳根下之后，它就成了 `ShellRuntime.Build()` **拆除循环的直接子件**，被自己的重建循环销毁
            //   （那个循环只跳过 `WindowsManager` 与含 `WindowHolder` 的节点）。诊断日志实测：
            //   `切场景【前】 PL=True 父=<null> 场景=Shell` ⇒ 它既无父、又在 Shell 场景里 ⇒ **必死**。
            //   ⇒ 正确做法 = **`DontDestroyOnLoad`**（见 `Instance` getter 里那句）：不依赖任何父节点活着、
            //   也不进任何场景的拆除范围。`root` 参数**保留在签名里**（调用点一个都不用改），但**不再使用**。
            return Instance;
        }

        /// <summary>登记一个滚动区（滚轮才会找到它）。**窗口重开时旧的要清掉**，见 `UnregisterOwnedBy`。</summary>
        public static void RegisterScroll(MenuScroll s)
        {
            if (Instance == null || s == null) return;
            Instance.PruneScrolls();                 // 🆕 顺手清一遍死条目 ⇒ 登记表**不会只增不减**
            if (!Instance._scrolls.Contains(s)) Instance._scrolls.Add(s);
        }

        /// <summary>🆕 **把某个宿主名下的滚动区全撤掉**（窗口/页面重建时调）。
        /// 🔴 **为什么需要它**（2026-09-27 修的一颗地雷）：窗口的 `Setup()` 是「把 Root 的子节点全删了重建」，
        ///    而重建出来的滚动区是**新对象**、旧的仍留在登记表里 —— 旧那些的 `Owner` 是**窗口根**
        ///    （重建时根不会死）⇒ 光靠 `Owner == null` 判不出它们已经没用了。
        ///    表现：登记表**每次开窗涨一批**，而且**旧条目还能被滚轮命中**（`OnChanged` 指向已经销毁的节点）。
        ///    📌 判据与「滚动区只增不减」那条 → `项目任务.md` §〇 A ②。</summary>
        public static void UnregisterOwnedBy(GameObject owner)
        {
            if (Instance == null || owner == null) return;
            for (int i = Instance._scrolls.Count - 1; i >= 0; i--)
            {
                var s = Instance._scrolls[i];
                if (s == null || s.Owner == owner) Instance._scrolls.RemoveAt(i);
            }
            // 🆕 2026-10-25：同一时刻把**该宿主名下的可拖件**一起撤掉（纯加法；不碰滚动区既有语义）
            UnregisterDragsOwnedBy(owner);
        }

        /// <summary>清掉全部滚动区登记（**换场景/壳重建**时调）。</summary>
        public static void ClearScrolls()
        {
            if (Instance != null) Instance._scrolls.Clear();
        }

        /// <summary>登记表里还剩几条（自检用 —— 「只增不减」那颗雷就是靠它对账）。</summary>
        public static int ScrollCountForTest { get { return Instance != null ? Instance._scrolls.Count : 0; } }

        /// <summary>清掉**已经死了**的条目（宿主销毁 / 根本没设宿主）。
        /// ⚠️ **只清「死的」，不清「关着的」** —— 页签切走走的是 `SetActive(false)`，
        ///    那些区**还会回来**，清掉就得重建时才登记得上（`HitScroll` 里那条 `continue` 就是干这个的）。</summary>
        void PruneScrolls()
        {
            for (int i = _scrolls.Count - 1; i >= 0; i--)
            {
                var s = _scrolls[i];
                // 🔴 `s.Owner == null` 有两个来源：**指向的对象被销毁**（Unity 的假 null）与**从没设过**。
                //    全工程 18 处登记**每一处都设了 `Owner`**（2026-09-27 逐处核过）⇒ 这里当成「死的」是安全的。
                if (s == null || s.Owner == null) _scrolls.RemoveAt(i);
            }
        }

        // ============================================================ 按件拖拽登记（🆕 2026-10-25）
        //
        // 纯加法：**不改** `enter/exit/click` 任何一条语义；只在「按下 → 移动 → 抬起」那条路上多认一种件。
        // 与滚动区**互斥且可拖件优先**（用户规格：先判可拖件，再判滚动区）——
        // 所以「可拖件同时落在一个滚动区里」时，**拖动那颗件不会滚列表**；要滚就拖空白处。

        /// <summary>把一颗 `WindowButton` 登记成**可拖件**。
        /// <para>`onDrag(pagePx)` 在**越过 `DragThreshold` 后每帧移动**都发（第一次越阈值那一下也发）；
        /// `onDrop(pagePx)` 在抬起时发 —— **只有真的拖起来过才发**（没越过阈值 = 普通点击，照旧派发 `onClick`）。</para>
        /// <para>⚠️ 坐标是**指针那一帧的设计 px**（与 `MoveTo` / `ClickAt` 同一帧），不是屏幕像素。
        /// 同一颗按钮重复登记 ⇒ **覆盖**（不叠加）。</para></summary>
        public static void RegisterDrag(WindowButton b, System.Action<Vector2> onDrag, System.Action<Vector2> onDrop, bool scrollGate = false)
        {
            if (b == null)
            {
                Debug.LogWarning("[Ptr] `RegisterDrag` 收到 null 按钮 ⇒ 这一条没登记上（出声，不静默）");
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[Ptr] `RegisterDrag` 时 `PointerLayer` 还没建出来 ⇒ **拖动这条不会发生**"
                               + "（先 `PointerLayer.Ensure()`；出声，不静默）");
                return;
            }
            Instance.PruneDrags();
            for (int i = Instance._drags.Count - 1; i >= 0; i--)
                if (Instance._drags[i].Button == b) Instance._drags.RemoveAt(i);
            Instance._drags.Add(new DragSource { Button = b, OnDrag = onDrag, OnDrop = onDrop, ScrollGate = scrollGate });
        }

        /// <summary>撤掉一颗可拖件（没登记过 ⇒ 什么都不做）。</summary>
        public static void UnregisterDrag(WindowButton b)
        {
            if (Instance == null || b == null) return;
            for (int i = Instance._drags.Count - 1; i >= 0; i--)
                if (Instance._drags[i].Button == null || Instance._drags[i].Button == b) Instance._drags.RemoveAt(i);
        }

        /// <summary>🆕 **把某个宿主名下的可拖件全撤掉**（窗口/页面重建时调；与 `UnregisterOwnedBy` 同族）。
        /// `owner` 为 null ⇒ 只清死条目。</summary>
        public static void UnregisterDragsOwnedBy(GameObject owner)
        {
            if (Instance == null) return;
            for (int i = Instance._drags.Count - 1; i >= 0; i--)
            {
                var d = Instance._drags[i];
                if (d.Button == null) { Instance._drags.RemoveAt(i); continue; }
                if (owner == null) continue;
                if (d.Button.gameObject == owner || d.Button.transform.IsChildOf(owner.transform))
                    Instance._drags.RemoveAt(i);
            }
        }

        /// <summary>清掉全部可拖件登记（**换场景/壳重建**时调；与 `ClearScrolls` 配对）。</summary>
        public static void ClearDrags()
        {
            if (Instance != null) Instance._drags.Clear();
        }

        /// <summary>登记表里还剩几条（自检用）。</summary>
        public static int DragCountForTest { get { return Instance != null ? Instance._drags.Count : 0; } }

        /// <summary>查一颗按钮是不是可拖件（顺带清死条目）。</summary>
        bool TryGetDrag(WindowButton b, out DragSource src)
        {
            src = default(DragSource);
            if (b == null) return false;
            for (int i = _drags.Count - 1; i >= 0; i--)
            {
                var d = _drags[i];
                if (d.Button == null) { _drags.RemoveAt(i); continue; }
                if (d.Button == b) { src = d; return true; }
            }
            return false;
        }

        void PruneDrags()
        {
            for (int i = _drags.Count - 1; i >= 0; i--)
                if (_drags[i].Button == null) _drags.RemoveAt(i);
        }

        void Update()
        {
            bool wasEditing = _editing;
            HandleTyping();                 // 键盘先吃（在编辑文本时鼠标照样能点，两条不互斥）

            // ⑥ 🆕 A49 键盘导航（方向键选 + 回车确认 + ESC 关窗）—— 判据见「键盘导航」那一节
            // ⚠️ `wasEditing` = **这一帧的键盘归文本框**（`HandleTyping` 刚用 ESC/回车把编辑收掉了）
            //    ⇒ 导航不许接着把同一次 ESC 当成「关窗」（否则「取消编辑」会顺手关掉整扇窗）。
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：下面整块改成读旧 `Input`（见逐行）。
            // 🆕 **原注保留（`N67`，2026-10-18）**：这一块以前会在「键盘设备没建出来」时打一次警告 ——
            //   「按 ESC 没反应」在日志里与「窗根本没接 ESC」**分不开**，那次真机零日志只能逐句读代码。
            //   ⚠️ **旧输入下那一档不存在**（`Input.GetKey*` 永远可调、设备缺失不会变成 null）⇒ 那段警告随之删除。
            //   ⚠️ 仍存在、且**仍然看不见**的是**窗口失焦**那一档（旧输入的后台行为看 Player Settings 的
            //   `Run In Background`）—— 进程内没有痕迹，只能靠「先把游戏窗口置前再发键」。
            //   原 `Keyboard.current == null` 的三条后果，迁移后各自的归宿：
            //     · 打字：→ `InputTextFrame` 每帧取 `Input.inputString`（无键盘时恒空串，不报错）；
            //     · 方向键/回车/ESC 导航：→ `Input.GetAxisRaw` / `GetButtonDown` / `GetKeyDown`（同上，恒 false）；
            //     · 手柄：→ 同一条轴（`InputManager.asset` 的 alt 绑定已含手柄）。
            //   ⇒ 结论：**这一类「设备没建出来」的静默失败在旧输入下被彻底消除**，代价是失去那条诊断日志。
            //
            // 🆕 **2026-10-17（T12 · 手柄导航）**：左侧摇杆 + 南键/A + 东键/B —— 判据 = 原版
            //   `InputManager_2.json` 里那几条：`Horizontal`/`Vertical` 的 **type=2 摇杆轴（axis 0/1、
            //   joyNum 0、dead 0.19、gravity 0、sensitivity 1）** · `Submit` 的 alt **`joystick button 0`** ·
            //   `Cancel` 的 alt **`joystick button 1`**。
            //   ⚠️ 摇杆自带的 0.19 死区不必在这里再判一次：UGUI `DetermineMoveDirection(..., 0.6f)`
            //   那道 0.6 的死区更严 ⇒ 方向判定结果与「先过 0.19 再过 0.6」等价。
            // ✅ 已复刻（2026-11-05 · B144-A · 调度台裁定用 `GetAxisRaw`）：原版那几条轴**本来就内含键盘与手柄**（alt 绑定），叠加语义不变。
            if (!wasEditing)
            {
                float ax = Input.GetAxisRaw("Horizontal");      // = 键盘量 + 手柄量（同原来两边相加）
                float ay = Input.GetAxisRaw("Vertical");
                bool submit = Input.GetButtonDown("Submit");    // `Submit` 的 alt = `joystick button 0`（南键/A）
                bool cancel = Input.GetKeyDown(KeyCode.Escape)  // ESC 仍走原路（「取消编辑」那一帧由 `wasEditing` 挡掉）
                              || Input.GetButtonDown("Cancel"); // `Cancel` 的 alt = `joystick button 1`（东键/B）
                KeyFrame(cancel, ax, ay, submit, Time.unscaledTime);
            }

            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：`Mouse.current` 非空 ≡ `Input.mousePresent`；下面指针/左键/滚轮一律读 `Input.*`
            if (!Input.mousePresent) return;

            Vector3 wp = LayoutSpace.ScreenToWorld(Input.mousePosition, LayoutSpace.Cam);   // ✅ 2026-11-05 B144-A：`mouse.position.ReadValue()` → `Input.mousePosition`
            // 🔴 **2026-10-18（A990②）**：这一帧 = 「**设计 px × 父链缩放**」——
            //    `MenuDraw.PixelOfDesign` 是 `LayoutSpace.FromPixel` 的逆（x 用**实测** `VisibleWidth`）。
            //    改前是 `LayoutSpace.ToPixel`（x 写死 108px/世界单位）⇒ **只在 16:9 与设计帧重合**
            //    （4:3 差 0.75 倍 · 21:9 差 1.3125 倍）。
            //    🔴 **谁受影响（这一帧的下游都受影响）**：`HitScroll` / `AxisOf` 比的是
            //    **字面设计 px**（`MenuScroll.Viewport` / `ContentX1/2` / `Offset` 一律设计 px，
            //    判据 → `MenuScroll` 那边那一节的注释）⇒ 非 16:9 下**滚动区的命中范围会围着画布中心
            //    胀/缩 `1/r` 倍**（4:3 胀 33%：旁边那一列上滚轮也会滚这一区）。
            //    ⚠️ **按钮命中那一半（`HitButton`/`CollectHits`）本来就不偏** —— 它的中心与半宽都从
            //    **同一个世界坐标**算出来，倍率会自己约掉；本行换帧之后 `HitBoxPx` **必须跟着换**
            //    （否则两边不再同一帧 —— 那才是真会点不中），见那里的注释。
            //    ⚠️ 副作用（如实记）：`_lastPx` 的「指针动了多少」与 `DragThreshold`（5px）也跟着换了量纲
            //    —— 16:9 下**逐位不变**；非 16:9 下「5 设计 px」比「5×108 帧 px」在横向小 `r` 倍
            //    （两条都不是屏幕 px，原版那个 `m_DragThreshold` 我们本来就没有等价物）。
            Vector2 px = MenuDraw.PixelOfDesign(wp);

            // ① 悬停：指针动过、或这一帧有滚动区被推动过（内容会跑到指针底下）就重算一次
            bool scrollMoved = false;
            if (!_haveLastPx || (px - _lastPx).sqrMagnitude > 0.0001f)
            {
                _haveLastPx = true; _lastPx = px;
                HoverAt(px.x, px.y);
            }

            // ② 拖拽 + 点击（同一套「按下 → 移动 → 抬起」；照原版 EventSystem 的 5px 阈值，`Intro.unity:5429`）
            if (Input.GetMouseButtonDown(0))
            {
                _pressed = true; _dragging = false;
                _pressPx = px;
                _down = HitButton(px.x, px.y);
                // 🆕 2026-10-25：**先判可拖件，再判滚动区**（可拖件优先 ⇒ 同时落在滚动区里也不会滚列表）
                _dragItem = default(DragSource);
                _itemDragging = false;
                DragSource ds0;
                if (TryGetDrag(_down, out ds0)) { _dragItem = ds0; _dragScroll = null; }   // ⚠️ 可拖件优先：按下这一刻**不接管**滚动；带 `ScrollGate` 的件在**越过阈值**那一拍才按方向把这一下转交出去（`B141-W32` · 3-10）
                else _dragScroll = HitScroll(px.x, px.y);
                // 🆕 A49：原版鼠标**按下**也会改「选中」（`StandaloneInputModule.ProcessMousePress` →
                //    `DeselectIfSelectionChanged`）—— 点在空白处 ⇒ 选中变 null（原版就是清掉）。
                //    键盘与鼠标**共用这一份选中**，所以它必须挂在这条唯一输入路上。
                Select(_down);
                if (_down != null) _down.Press();
            }
            else if (_pressed && Input.GetMouseButton(0))
            {
                // 🔴 **2026-11-04（`B141-W32` · 条目 3-10）**：原版可拖件的**方向门**（判据 = `DragAndDropItem__OnBeginDrag.c:33-37`）：
                //   越过阈值那一帧先算 `|atan2(Δy,Δx)|·Rad2Deg`，**30°~150°（竖向）⇒ 这一下不给格、转交 ScrollRect**
                //   （`:38` 那一支 `scrollRect.OnBeginDrag`）⇒ 清掉 `_dragItem` 后走下面那条**既有**的滚动区分支。
                if (_dragItem.Button != null && _dragItem.ScrollGate && !_itemDragging
                    && (px - _pressPx).magnitude > DragThreshold && IsScrollDragAngle(px - _pressPx))
                {
                    var sc0 = HitScroll(_pressPx.x, _pressPx.y);   // = 原版那颗件的 `scrollRect`（`Initialize(父 ScrollRect)` 注入的那一个）
                    if (sc0 != null) { _dragItem = default(DragSource); _dragScroll = sc0; _dragging = true; sc0.BeginDrag(AxisOf(sc0, _pressPx)); }
                }
                if (_dragItem.Button != null)
                {
                    // 🆕 2026-10-25：可拖件那条路（越过阈值那一下也发一次 onDrag）
                    if (!_itemDragging && (px - _pressPx).magnitude > DragThreshold)
                    {
                        _itemDragging = true;
                        _dragging = true;
                        if (_dragItem.OnDrag != null) _dragItem.OnDrag(px);
                    }
                    else if (_itemDragging && _dragItem.OnDrag != null)
                    {
                        _dragItem.OnDrag(px);
                    }
                }
                else
                {
                    if (!_dragging && _dragScroll != null
                        && (px - _pressPx).magnitude > DragThreshold)
                    {
                        _dragging = true;
                        _dragScroll.BeginDrag(AxisOf(_dragScroll, _pressPx));
                    }
                    if (_dragging) _dragScroll.DragTo(AxisOf(_dragScroll, px));
                }
            }
            else if (_pressed && Input.GetMouseButtonUp(0))
            {
                if (_itemDragging)
                {
                    // 🆕 2026-10-25：**拖起来过 ⇒ 抬起发 onDrop，不派发点击**（同 UGUI：拖拽吃掉了这一下）
                    if (_dragItem.OnDrop != null) _dragItem.OnDrop(px);
                }
                else if (_dragging)
                {
                    if (_dragScroll != null) _dragScroll.EndDrag();   // 速度留着 ⇒ 下一帧带惯性
                }
                else
                {
                    var up = HitButton(px.x, px.y);
                    bool fired = up != null && up == _down;
                    // 🆕 **真实点击记录**（用户 2026-09-24 要的）：批处理验不到「真点一下会怎样」，
                    //    这里把「点了哪儿 / 命中了谁（含被压住的候选）/ 这一下实际触发什么」落成一行。
                    //    见 `Core/ClickLog.cs` 文件头。⚠️ 只在 `Enabled` 时写，不影响任何派发逻辑。
                    if (ClickLog.Enabled)
                    {
                        ClickLog.Begin(SceneManager.GetActiveScene().name, "PointerLayer", px);
                        LogHit(up, up == _down, fired, px.x, px.y);
                        // 收尾由 `ClickLog` 的帧末驱动做（出口多也不会漏）
                    }
                    if (fired) up.Click();
                }
                if (_down != null) _down.Release();
                _pressed = false; _down = null; _dragScroll = null;
                _dragItem = default(DragSource); _itemDragging = false;
            }

            // ③ 滚轮（拖拽中不吃 —— 同 UGUI：拖的时候不响应滚轮）
            if (!_dragging)
            {
                // 🆕 **2026-10-18（W16）**：取整个 `Vector2`（原来是 `.y`）—— 触控板/倾斜滚轮的
                //   **横向分量**要能驱动横向滚动区（见下面那条私有重载）。普通鼠标滚轮 `x` 恒 0
                //   ⇒ 与旧的 `float dy = ….y` 逐位相同。
                Vector2 sc = Input.mouseScrollDelta;   // ✅ 2026-11-05 B144-A：`mouse.scroll.ReadValue()` → `Input.mouseScrollDelta`（同为「一格 ±1」的 Vector2）
                if (Mathf.Abs(sc.y) >= 1f || Mathf.Abs(sc.x) >= 1f)
                {
                    if (WheelAt(px.x, px.y, sc)) scrollMoved = true;
                }
            }

            // ④ 推一帧惯性/回弹（照 UGUI `LateUpdate`；用 `unscaledDeltaTime` 与 UGUI 一致）
            if (TickAt(Time.unscaledDeltaTime)) scrollMoved = true;

            // 滚完之后内容可能跑到指针底下了 ⇒ 悬停重算一次
            if (scrollMoved) HoverAt(px.x, px.y);
        }

        /// <summary>滚动轴上的指针坐标（横向给 x、纵向给 y）—— `MenuScroll` 只认一个分量。
        /// <para>🔴 **2026-10-11（A167）**：`MenuScroll` 内部**一律是设计 px**（`Viewport` / `ContentX1/2` /
        /// `Offset` 全是宿主按原版矩形给的**设计**值），而这里的 `px` 是**指针那一帧**
        /// （`PixelOfDesign(ScreenToWorld(mouse))` —— 相机不随窗根缩放）⇒ 喂给 `BeginDrag` / `DragTo` 之前
        /// **要除回设计 px**（M == 1 时逐位不变）。
        /// <para>🔴 **2026-10-18（A990②）就地订正（铁律 5）**：本行原来把 `px` 叫「**世界 px**」
        /// （`ToPixel(ScreenToWorld(mouse))`）—— 那个名字在非 16:9 下**不是**设计 px 的同倍率兄弟
        /// （`ToPixel` 的 x 写死 108）⇒ 这一除**除不掉宽高比那个因子**（4:3 下还剩 0.75 倍）。
        /// 换帧之后（见 `Update` 里那一行）本函数**一个字都没改**，而它对**任何宽高比**都恰好还原成设计 px ✔。</para>
        /// <para>📌 **判据 = 原版**：`ScrollRect.OnBeginDrag/OnDrag` 用的都是
        /// `RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Viewport, …)` ⇒ 指针坐标在
        /// **视口的局部单位**里（= 我们这份设计 px），**不是**屏幕像素 —— 所以拖拽的「走了多远」本来就该
        /// 按设计单位算（原版放大后拖同样的手感、内容走同样的设计距离）✔。</para>
        /// **改坏法**：把这一除去掉 ⇒ 开关开着的窗里拖拽位移是 `M` 倍（1.2 倍窗 ⇒ 拖一点内容跑 1.2 倍），
        /// 而 `HitScroll` 那条**不会**跟着红（两条各自独立）。</para></summary>
        static float AxisOf(MenuScroll s, Vector2 px)
        {
            var m = ScrollScale(s);
            return s != null && s.Vertical
                ? UnScaleAbout(LayoutSpace.DesignPxH * 0.5f, px.y, m.y)
                : UnScaleAbout(LayoutSpace.DesignPxW * 0.5f, px.x, m.x);
        }

        /// <summary>🆕 **2026-10-11（A167）**：一个滚动区所在那一级的缩放 = `Owner` 的 `lossyScale`
        /// （拿不到 `Owner` ⇒ `(1,1)` ⇒ 退回旧行为）。判据同 `MenuDraw.PosInDesignSpace`：
        /// 乘在**窗口根**上的那一级（`TransformScalerBySmallScreenUI`），一路含下来。</summary>
        static Vector2 ScrollScale(MenuScroll s)
        {
            var t = s != null && s.Owner != null ? s.Owner.transform : null;
            var k = t != null ? t.lossyScale : Vector3.one;
            return new Vector2(ScaleAbs(k.x), ScaleAbs(k.y));
        }

        /// <summary>设计 px → 指针那一帧（**设计 px × 父链缩放**）：逐分量 `c + (v − c)·M`（`c` = 画布中心）。
        /// 窗根被乘 M 时，设计点 d **渲出来**在 `M·d` ⇒ 它的画布 px = `c + (设计 px − c)·M`
        /// （与 `Shell/SettingsWindow.cs` 的 `Screen()` 那条把固定 0.9 烘进矩形的仿射**同一个形状**）。
        /// ⚠️ 前提 = **窗根在世界原点**（与 `MenuDraw.PosInDesignSpace` 同一条，见它的注释）。
        /// <para>🔴 **2026-10-18（A990②）就地订正（铁律 5）**：本行原来写「→ 指针那一帧（**世界 px**）」
        /// 并引 `ToPixel(d)` —— **那半句只对 16:9 成立**（`ToPixel` 的 x 写死 108）。改后指针那一帧
        /// **就是设计 px 那一帧**（`MenuDraw.PixelOfDesign` = `FromPixel` 的逆）⇒ 本函数**一个字都不用改**
        /// （它本来就是「设计 px × M」），而它两侧的**输入**换了帧。</para></summary>
        static PxRect DesignToPtrPx(PxRect r, Vector2 m)
        {
            return new PxRect(ScaleAbout(LayoutSpace.DesignPxW * 0.5f, r.x1, m.x),
                              ScaleAbout(LayoutSpace.DesignPxH * 0.5f, r.y1, m.y),
                              ScaleAbout(LayoutSpace.DesignPxW * 0.5f, r.x2, m.x),
                              ScaleAbout(LayoutSpace.DesignPxH * 0.5f, r.y2, m.y));
        }
        static float ScaleAbout(float centerPx, float v, float m) { return centerPx + (v - centerPx) * m; }
        static float UnScaleAbout(float centerPx, float v, float m) { return centerPx + (v - centerPx) / m; }

        /// <summary>把「命中 / 候选 / 派发没派发」三样交给 `ClickLog`。</summary>
        static void LogHit(WindowButton up, bool sameSpot, bool fired, float px, float py)
        {
            if (up == null) return;      // 空点：`ClickLog.Begin` 已经记了点位，正文会写「这一点上没有命中」
            var q = up.GetComponentInChildren<ImageQuad>();
            ClickLog.Hit("命中 `" + up.name + "`" + PathOf(up.transform)
                         + " · 队列 " + (q != null ? q.RenderQueue.ToString() : "?")
                         + " · z " + (q != null ? q.transform.position.z.ToString("F3") : "?"),
                         up.absorbOnly
                             // 🆕 2026-10-06（A94）：吸收层**不是**「忘了绑」 —— 措辞必须与下一条分开，
                             //    否则每次点窗内空白处都会在点击记录里留下一条看着像缺陷的红字。
                             //    判据 → `MenuDraw.Absorb` 的注释（原版面板那颗 `Image` 吃掉了这一下）。
                             ? "= **窗内面板的吸收层**：同原版 —— 这一下**什么都不做**（不关窗、不派发）"
                             : (up.onClick == null ? "🔴 **这个命中区没有绑动作**（`onClick == null`）" : null));
            ClickLog.Candidates(HitLines(px, py));
            ClickLog.Hit(fired ? "→ **已派发** `onClick`"
                               : (sameSpot ? "→ **没派发**（未满足按下/抬起同一件）" : "→ **没派发**（按下与抬起不在同一件上）"));
        }

        /// <summary>短父链（往上取 3 层，够定位是哪一页的哪个件）。</summary>
        static string PathOf(Transform t)
        {
            var s = "";
            var cur = t != null ? t.parent : null;
            for (int i = 0; i < 3 && cur != null; i++) { s = "/" + cur.name + s; cur = cur.parent; }
            return s;
        }

        /// <summary>这一点上**所有**候选件（含被压住的），按「渲染队列↓ · z↑ · **后兄弟先**」排 ——
        /// 第一个才是真吃到的（与 <see cref="HitButton"/> 的判据**逐条同源**：队列 → z → `IsAboveInHierarchy`）。
        /// 🔴 这一列专治本工程反复踩的「同一个队列谁盖谁不可控」那一族坑。
        /// <para>🔴 **2026-10-22（W62-D2）**：原来的排序只到 z 为止 ⇒ 同队列同 z 时列表顺序 = `CollectHits`
        /// 的枚举序，而真正的赢家已经改按层级序取（见 `IsAboveInHierarchy`）⇒ 不补这一段的话，
        /// 点击日志会把「Q=3156 z=0 的 Shop 排在 Rewards 前面」印成「Shop 才是吃到的」——**日志与实况不符**。</para></summary>
        static List<string> HitLines(float px, float py)
        {
            var list = new List<string>();
            var all = CollectHits(px, py);
            all.Sort((a, b) =>
            {
                if (a.q.RenderQueue != b.q.RenderQueue) return b.q.RenderQueue.CompareTo(a.q.RenderQueue);
                float za = a.q.transform.position.z, zb = b.q.transform.position.z;
                if (Mathf.Abs(za - zb) > ZTieEps) return za.CompareTo(zb);
                if (IsAboveInHierarchy(a.q.transform, b.q.transform)) return -1;
                if (IsAboveInHierarchy(b.q.transform, a.q.transform)) return 1;
                return 0;
            });
            int n = Mathf.Min(all.Count, 8);
            for (int i = 0; i < n; i++)
            {
                var q = all[i].q;
                list.Add("q=" + q.RenderQueue + " z=" + q.transform.position.z.ToString("F3")
                         + "  `" + all[i].btn.name + "`" + PathOf(all[i].btn.transform));
            }
            return list;
        }

        // ============================================================ 🆕 A49 键盘导航
        //
        // 🔴 **判据（照本地 UGUI 源码复刻，不凭印象）**：
        //
        //  ① **方向键选 + 回车确认 = `StandaloneInputModule` 那一整套**
        //     （`Unity/MyGame/Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/EventSystem/InputModules/StandaloneInputModule.cs`）：
        //     顺序固定 —— `SendUpdateEventToSelectedObject()`（:299）→ `SendMoveEventToSelectedObject()`（:311）
        //     → `SendSubmitEventToSelectedObject()`（:313）；**move 没被用掉才 submit**。
        //     **原版真的跑这一套**：它的输入模块是 `EverguildInput : StandaloneInputModule`
        //     （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/EverguildInput.cs:5`），而
        //     `EverguildInput.Process()` 的第一条语句就是 `UnityEngine_EventSystems_StandaloneInputModule__Process`
        //     （`d:/2/tools/decomp_full/EverguildInput__Process.c` 亲读）。
        //  ② **键位 = 原版的 `InputManager`**（`d:/2/新解包资源/assets_full/globalgamemanagers/InputManager/InputManager_2.json`
        //     逐条实读）：`Horizontal` = `left`/`right` + alt `a`/`d` · `Vertical` = `down`/`up` + alt `s`/`w`
        //     · `Submit` = `return` / `enter` + `space`（另有 `joystick button 0`）· `Cancel` = `escape`（另有 `joystick button 1`）。
        //     ✅ **2026-10-17（T12）**：摇杆那几条**已接**（左摇杆 axis 0/1 + `buttonSouth`/`buttonEast`，
        //     真值见 `InputManager_2.json`）。⚠️ 原版没配十字键 ⇒ 只认左摇杆。
        //  ③ **ESC 关窗 = 原版 `WindowsManager.Update`**（`d:/2/tools/decomp_full/WindowsManager__Update.c`）：
        //     `Input.GetKeyDown(0x1b = KeyCode.Escape)` → 打给 **`currentWindow`**（字段 0x58，
        //     实证 = `WindowsManager__get_CurrentWindow.c` 读的就是 0x58）：先问一个 bool 虚方法
        //     （虚表 **0x1f8**、`GameWindow__IsOpen.c` 读的是 `*(int*)(this + 0x68) == 1`）、false 就 return，
        //     再调 **0x1e8** 那个动作。
        //     🔴 **2026-10-07（A77㉑⑦）「那两跳是谁」已从推断升级为【坐实】**：`d:/2/tools/il2cpp_out/dump.cs`
        //     的 `GameWindow` 一节带 **`Slot:` 号** —— `ESCPressed` = **Slot 11**、`IsOpen` = **Slot 12**；
        //     而 `Close` = Slot 8 = 虚表 **0x1b8**（`GameWindow__Close` 的反汇编里就是 `mov rdx,[rax+0x1c0];
        //     call [rax+0x1b8]`）⇒ 每槽 0x10 ⇒ Slot 11 = 0x1e8、Slot 12 = 0x1f8，与 `Update` 里那两个槽位
        //     逐一对上。（原来是「**中间那一跳读不出方法名**、按它接」，现已可去掉那个保留。）
        //     🔴 **`ESCPressed` 内部是【两道】门槛、按序**（反汇编 VA **0x180835ab0** 逐条读出来）：
        //       ① `EventSystemController.Instance.eventSystem.enabled` —— `call 0x181258290`
        //          （`SingletonBehaviour<EventSystemController>.get_Instance`，类指针 = `DAT_1842bdc50`）
        //          → `mov rcx,[rax + 0x20]`（= `EventSystemController.eventSystem`，`dump.cs` 实读的偏移）
        //          → `call 0x182feb6f0`（`Behaviour.get_enabled`）→ `test al,al; je <return>`
        //          ⇒ **输入系统没启用 ⇒ ESC 不关窗**；
        //       ② `if (*(char*)(this + 0x39) == 0) return;` —— 0x39 正是 `closeOnESC`
        //          （`GameWindow__ToggleESC.c` 写的就是 `param_1 + 0x39`；字段序旁证：`type` 在 0x20、
        //          `useDefaultCloseSoundIfNull`(默认 true) 在 0x38、`closeOnESC` 在 0x39、`updateNavPanel` 在 0x3a、
        //          `extraScaleSmallScreen`(默认 1.0f) 在 0x3c、`CurrentState` 在 0x68）。
        //     两道都过 ⇒ `Close()`（虚表 0x1b8）+ `updateNavPanel` 那一支。
        //     ⇒ **顺序 = `IsOpen()` ⇒ 输入系统启用 ⇒ `closeOnEsc` ⇒ 关**（我们这一侧就在 `KeyCancel`：
        //        第一跳 `IsOpen`、第二跳 `PointerLayer.InputEnabled`、第三跳在那扇窗自己的 `ESCPressed` 里）。
        //     🔴 **订正（铁律 5）**：`资料/待办判据_审查发现_1005.md` ㉑①-a 把第一道门槛写成
        //     「`ChatPreviewMessage.Instance != null && Instance.message.enabled`」—— **那一句是错的**：
        //     `ChatPreviewMessage` 是 `MonoBehaviour`、**没有 `Instance`**；而**同一个类指针槽**在两个互不相干的
        //     文件里被当 `this` 传给 `EventSystemController` 的方法（`CombatCameraZoom__HandleManualControl.c` →
        //     `EventSystemController__IsPointerOverUIObject`；`EverguildTooltipManager__Update.c` →
        //     `EventSystemController__GetPointerEventData`）⇒ 那个槽 = **`EventSystemController`**，
        //     0x20 就是它的 `eventSystem` 字段（`dump.cs` 实读））；
        //     逐条证据 → `资料/普查产出_1007/波8_A77_21_A49审查响应.md` §2·①。
        //     ⚠️ 我们这边**没有 UGUI `EventSystem`** ⇒ 第一道门槛用**唯一那条输入路**当等价物
        //     （`InputEnabled`，**我们挑的**，见那个字段的注释）。
        //
        //  ④ **全场只有一份「选中」**（键盘与鼠标共用）：原版鼠标**按下**也会改选中
        //     （`StandaloneInputModule.ProcessMousePress` → `DeselectIfSelectionChanged`；
        //     点在空白处 ⇒ 选中变成 null）⇒ 它必须住在**这一条输入路**里、与指针命中共用同一份遍历
        //     （`资料/阶段二_滚动与指针_原版规格.md` §3·2：别在第二处再写一份命中逻辑）。
        //
        // ⚠️ **我们挑的 / 查不到的（铁律 3 —— 每一处都标出来）**：
        //   · **「第一颗」是哪一颗**：原版那一刻取的是 `EventSystem.currentSelectedGameObject`（非空时）
        //     否则 `firstSelectedGameObject`（`StandaloneInputModule.cs:280-288`），而**那台 `EventSystem`
        //     的实例本地解包资源里没有**（全库 24.7 万文件 grep `m_HorizontalAxis` / `m_FirstSelected` = **零命中**）
        //     ⇒ **「开窗后默认选中谁」取不到判据**。我们定义成「**最上面那扇窗**里、层级序第一颗可用的
        //     `WindowButton`」，在两个时刻触发：
        //       (a) **开窗时**（`WindowsManager.OpenWindow` → `SelectFirstIn`）—— ⚠️ **这一个【时刻】也是我们挑的**：
        //           原版那个 `ActivateModule` **只在输入模块被激活时跑一次**（`EventSystem.cs:542`），
        //           **不是每次开窗**（判据 → ㉑⑥；`WindowsManager.OpenWindow` 那一行的注释里写着）；
        //       (b) **方向键/回车进来时若当前没有选中** —— 原版 `SendMoveEventToSelectedObject` 在
        //           `currentSelectedGameObject == null` 时**什么都不做**（`ExecuteEvents.Execute(null, …)` 空转），
        //           照抄的话「点了一下空白 = 选中被清掉」之后**键盘就死了**。
        //   · ✅ **选中态画出来了**（**2026-10-07（A77⑮①）做的**，本条原来写的是「选中是真的、但看不见」）：
        //     原版 `Selectable` 的独立 `Selected` 视觉 = `m_SelectedColor` / `m_SpriteState.m_SelectedSprite`
        //     ⇒ 现在落在 `WindowButton.SetSelected(bool)` + `BtnState`（优先级照 UGUI `currentSelectionState`：
        //     Pressed ＞ Selected ＞ Highlighted ＞ Normal），本文件的 `Select()` 换人时两颗都通知。
        //     ⚠️ **仍然「看不见」的那些是另一回事、已如实记账**：`MenuDraw.Hit` 建的命中区里那颗 quad 是
        //     **透明的**（`SetTint(0,0,0,0)`），而 `WindowButton.Collect()` 收的是**自己子树**里的 quad
        //     ⇒ 那种钮的色偏**打在透明件上**（悬停也一样，不是本批引入）。判据 = 原版 `Selectable.m_TargetGraphic`
        //     那一颗要跟着变；我们的等价物是 `Bind` 传进来的 `target`，但 `Bind` 会关掉色偏（换图那一档）。
        //   · **摇杆/手柄**没接（见 ②）。

        /// <summary>原版 `StandaloneInputModule.m_RepeatDelay`（本机 UGUI 源码
        /// `…/com.unity.ugui@27635d171b1a/Runtime/UGUI/EventSystem/InputModules/StandaloneInputModule.cs:73`，
        /// **字段初始值 = 0.5**）。
        /// 🔴 **2026-10-07（A77㉑⑥）措辞订正（铁律 5）**：这里原来写「**实测**默认 0.5」—— **不严谨**。
        /// 我们手上的是**源码里的字段初始值**（= **默认值假设**），**不是原版那一份序列化出来的实参**：
        /// `assets_full` 里**没有 `EventSystem` GameObject**、`m_RepeatDelay` 字段名全库**零命中**
        /// ⇒ 原版运行时的值**取不到**。默认配置下两者应当一致，但**没有验过**，如实标成假设。</summary>
        public const float RepeatDelay = 0.5f;
        /// <summary>原版 `StandaloneInputModule.m_InputActionsPerSecond`（同文件 `:70`，**字段初始值 = 10**）。
        /// ⇒ 换方向 / 已过重复延迟之后，同一秒最多触发 10 次。
        /// ⚠️ 与上一条同性质：**默认值假设**，不是原版运行时的实测值（判据 → `RepeatDelay` 那段）。</summary>
        public const float InputActionsPerSecond = 10f;

        // ------------------------------------------------------------ 🆕 A77㉑①：输入层开着没有（ESC 的第一道门槛）

        static bool _inputEnabled = true;

        /// <summary>🆕 **输入层开着没有** —— 对位原版 `EventSystemController.Instance.eventSystem.enabled`
        /// （`GameWindow.ESCPressed()` 的**第一道门槛**，反汇编逐条 → `Shell/WindowsManager.cs` 的 `ESCPressed`）。
        /// <para>🔴 **在我们这边它是【我们挑的】等价物**：原版读的是 UGUI `EventSystem.enabled`，而本仓
        /// **没有 UGUI `EventSystem`**（那台 `EventSystem` 的实例在 `assets_full` 里根本不存在；
        /// 唯一那条输入路就是本类 ⇒ 用它当等价物）。**门槛的形状照原版**：为 `false` 时按 ESC **不关窗**。</para><para>🆕 **2026-10-28 就地订正（`B93_E24` · 铁律 5）**：上面「ESC 的第一道门槛」**只说了它的一面** —— 原版写的是 `eventSystem.enabled`，**停的是整个 UGUI 输入模块**（点击 / 拖拽 / 滚轮 / 悬停 enter-exit / 方向键 / 回车 / 打字**全停**，并清掉选中与指针缓存；判据 → `判据/B93_Q12_SetInputEnabled语义对齐.md` §二，含 `EventSystem.cs:429-444/472-531` · `PointerInputModule.cs:394-406` · `StandaloneInputModule.cs:269-315`）。我们**已对齐的五个口**：`HitButton`（:1564）· `HitScroll`（:1706）· `KeySubmit`（:925）· `KeyMove`（:940）· `HandleTyping`（:199），外加 `SetInputEnabled(false)` 里的状态清理（`ClearInputState`，类尾）。⛔ **`KeyCancel` 不问这一位** —— ESC 的门槛在原版就在窗里（`GameWindow.ESCPressed`）。</para>
        /// <para>出厂值 `true`（= 原版那台 EventSystem 出厂是启用的）。原版改这一位的是
        /// `EventSystemController.Toggle(bool)`（虚表实读 = `eventSystem.enabled = option`，与
        /// `ChatPreviewMessage.Enable` 同体 ⇒ ICF），我们对应 `SetInputEnabled`。</para>
        /// <para>⚠️ **2026-10-28 更正（B90-N1 · 铁律 5）**：原写「生产上无一处置 `false`；按 `EventSystemController__Toggle` 全量反编译 0 命中 ⇒ 原版也没人关」—— **两句都错**：① `RankedEventDivisionChangeWindow[NewSystem].Open()` 就置 `false`（`…__Open.c:38-52`；本仓 = `Shell/RankedDivisionChangeWindow.cs` 的 `Open()/Close()/AnimationFinished()` 三处）；
        /// ② 后半句是**按名字 grep 的假阴性** —— 那个调用被 ICF 折叠成 `ChatPreviewMessage__Enable`（真身仍是 `EventSystemController`，见 `dump.cs:44782/:104632`）。
        /// ⇒ 运行时**不再恒 `true`**：排位升段窗开着 = `false`。</para></summary>
        public static bool InputEnabled { get { return _inputEnabled; } }

        /// <summary>开关输入层（= 原版 `EventSystemController.Toggle(bool)`）。出声（红线：不许静默失败）——
        /// 「ESC 按了没反应」要么是这道门槛、要么是缺陷，必须能从日志里分辨。🆕 **2026-10-28（B93_E24）**：停用时**整条输入路停摆**（不只是 ESC），所以日志与语义都改成「整个输入层停用」；`why` = 谁开的闸（可选，零调用点改动），不填也能跑。</summary>
        public static void SetInputEnabled(bool on, string why = null)
        {
            if (_inputEnabled == on) return;
            _inputEnabled = on; if (!on) ClearInputState();     // 🆕 B93_E24 = 原版 `OnDisable → DeactivateModule → ClearSelection`（`EventSystem.cs:429-444` · `PointerInputModule.cs:394-406`），实现见类尾同名方法
            Debug.Log($"[Key] 输入层 **{(on ? "启用" : "停用")}**（对位原版 `EventSystemController.Toggle({on.ToString().ToLowerInvariant()})`：" +
                      $"它写的就是 `eventSystem.enabled` ⇒ 停用时 ① `GameWindow.ESCPressed` 的第一道门槛不过、ESC 不关窗 ② **整个输入层停摆**：点击/拖拽/滚轮/悬停/方向键/回车/打字全停 + 清选中与指针缓存；谁开的闸：{why ?? "<未命名>"}；恢复时同样谁开的闸谁负责开回来）");
        }

        /// <summary>原版 `GetAxisEventData(x, y, 0.6f)` 里那个死区（`StandaloneInputModule.cs:509`）。</summary>
        public const float MoveDeadZone = 0.6f;

        /// <summary>`MoveDirection` 的值**照 UGUI**（`EventSystem/EventData/MoveDirection.cs`：None 0 · Left 1 · Up 2 · Right 3 · Down 4）。</summary>
        const int DirNone = 0, DirLeft = 1, DirUp = 2, DirRight = 3, DirDown = 4;

        // ---- 选中态 + 重复键节流状态（照 `StandaloneInputModule` 的 `m_ConsecutiveMoveCount` / `m_PrevActionTime` / `m_LastMoveVector`）----
        WindowButton _sel;
        int _moveCount;
        float _movePrevTime;
        Vector2 _moveLast;

        /// <summary>此刻的「选中」（键盘的落点；没有就是 null）。**带存活检查** —— 那颗钮被销毁 / 关掉
        /// （原版对应 `Selectable.OnDisable` 会把选中清掉）⇒ 这里返回 null 并顺手清干净。</summary>
        public WindowButton Selected
        {
            get
            {
                if (_sel == null) return null;                      // Unity 的假 null 也走这一条
                if (!_sel.isActiveAndEnabled)
                {
                    _sel.SetSelected(false);                        // 🆕 A77⑮①：把选中态的视觉一起退掉
                    _sel = null; return null;
                }
                return _sel;
            }
        }

        /// <summary>把选中挪到某一颗（`null` = 取消选中）。**= 原版 `EventSystem.SetSelectedGameObject`**：
        /// 鼠标按下与键盘移动**共用这一个入口**（原版 `ProcessMousePress` → `DeselectIfSelectionChanged`）。
        /// 🔴 **吸收层按 `null` 处理**（`WindowButton.absorbOnly`，见 `MenuDraw.Absorb`）——
        /// 原版 `DeselectIfSelectionChanged` 点在**没有 `Selectable`** 的 Graphic 上就是
        /// `SetSelectedGameObject(null)` ⇒ 点窗内面板 = **取消选中**（而不是「选中一块点不动的面板」）。
        /// <para>🆕 **A77⑮①**：换人时**两颗都要通知**（原来的 <see cref="WindowButton.SetSelected"/>(false)、
        /// 新的 `(true)`）—— 原版 `EventSystem` 就是这么发 `OnDeselect` / `OnSelect` 的，
        /// 而 `Selectable.OnSelect/OnDeselect` 各写一次 `hasSelection` 再重画一次
        /// （`Selectable.cs:1329/1356`）。少了这一跳 = 选中态**看得见地卡在旧的那颗上**。</para></summary>
        public void Select(WindowButton b)
        {
            if (b != null && b.absorbOnly) b = null;      // A94：面板不是 `Selectable`
            if (_sel == b) return;
            var prev = _sel;                              // Unity 的假 null 也走这一条
            _sel = b;
            if (prev != null) prev.SetSelected(false);    // = 原版 `OnDeselect`（`hasSelection = false`）
            if (b != null) b.SetSelected(true);           // = 原版 `OnSelect`（`hasSelection = true`）
        }

        /// <summary>选中某个窗里的**第一颗**（层级序）可用按钮 —— 见上面「我们挑的」①。
        /// 窗里一颗都没建出来时**不动**选中（不静默清空）。
        /// 🔴 **吸收层不算**（`WindowButton.absorbOnly`，见 `MenuDraw.Absorb`）：原版面板不是 `Selectable`，
        /// 方向键 / 默认选中都不该停在它上面 —— 少了这一跳，「默认选中」会落在一块**点了没反应**的面板上。</summary>
        public void SelectFirst(GameObject windowRoot)
        {
            if (windowRoot == null) return;
            var all = windowRoot.GetComponentsInChildren<WindowButton>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                // 判据只在 `Navigable` 一处：吸收层不算（A94）+ 没有命中区的钮**导航不到**（候选集与这里同一判据）
                if (!Navigable(b)) continue;
                Select(b);
                return;
            }
        }

        /// <summary>同上的静态入口（`WindowsManager.OpenWindow` 用；没有指针层就什么都不做）。</summary>
        public static void SelectFirstIn(GameObject windowRoot)
        {
            if (Instance == null) return;
            Instance.SelectFirst(windowRoot);
        }

        /// <summary>🆕 **一帧的键盘入口** —— 对位原版 `StandaloneInputModule.Process()` 里那三跳
        /// （`…__Update` → `…__Move` → `…__Submit`）。`Update` 每帧调它；**自检也调它**
        /// （批处理里没有输入事件，`Keyboard.current` 是空的 ⇒ 这是唯一入口）。
        /// <para>`esc`/`submit` = **本帧按下**；`ax`/`ay` = 轴的**原始值**（原版 `GetAxisRaw` 那条，数字键就是 ±1/0）；
        /// `time` = `Time.unscaledTime`（<c>&lt; 0</c> ⇒ 现取）。返回**这一帧键盘有没有被吃掉**。</para>
        /// <para>⚠️ **文本框有焦点时整段不接手**（原版 `InputField` 也是自己吃掉这些键）——
        /// 而且 `Update` 那边还有一道 `wasEditing` 守卫：ESC 刚把编辑**取消**掉的那一帧也不许接着关窗。</para>
        /// </summary>
        public bool KeyFrame(bool esc, float ax, float ay, bool submit, float time = -1f)
        {
            if (_editing)                 // 键盘归文本框
            {
                // 🆕 **2026-10-18（`N67`）出声**：文本框有焦点时 ESC 会被这一句吃掉 ⇒ 窗不关。
                //   原来这里是**静默 return**，与「ESC 没进进程」在日志上完全一样（N67 真机那次零日志）。
                if (esc)
                    Debug.Log("[Key] ESC 被**文本框**吃掉了（`PointerLayer.TextEditing == true`）⇒ 这一下**不关窗**；"
                              + "若这个框所属的窗其实已经关了，那就是「ESC 按了没反应」的来历"
                              + "（`_editing` 是**进程级**状态，关窗不会清它 —— 本条只出声，没改行为）。");
                return false;
            }
            if (esc && KeyCancel()) return true;        // ESC 先吃（原版它在 `WindowsManager.Update` 里）
            bool used = KeyMove(ax, ay, time);          // = `SendMoveEventToSelectedObject`（恒 false，见该方法）
            if (!used && submit) used = KeySubmit();    // = `SendSubmitEventToSelectedObject`
            return used;
        }

        /// <summary>**ESC** = 原版 `WindowsManager.Update` 那一段 + `GameWindow.ESCPressed()` 的门槛。
        /// <para>🔴 **三跳、按原版顺序**（逐条 → 「键盘导航」③）：
        /// ① 取**最上面那扇**（原版 `currentWindow`，我们 = `TopWindow`）；没有 ⇒ 转给**常驻主菜单**（见下面那段）；
        /// ② **`IsOpen()`**（原版 `Update` 里虚表 `0x1f8` 那一跳：`*(int*)(this+0x68) == 1`）—— 不是 `Open` 态就 **return**；
        /// ③ 那扇窗自己的 `ESCPressed()`，里面还有两道：**输入层启用** + **`closeOnEsc`**。</para>
        /// <para>🆕 **A77㉑①**：② 是这一轮补上的（原来没有 ⇒ 「被压到 `Background` 的窗也能被 ESC 关掉」）。
        /// 它**必须**与 `WindowsManager.ShowPreviousWindow` 成对（关掉弹窗后底窗要回 `Open`，否则底窗就再也关不掉了）。</para>
        /// <para>🆕 **A77⑮② / A216（2026-10-07）**：① 的「没有窗」那一支**不再是「什么都不做」** ——
        /// 原版那一刻 `currentWindow` 是**常驻的 `baseMenu`**（`MainMenuWindow`），它把 ESC 覆写成
        /// 「开「退出游戏」弹窗」⇒ 我们这一支转给 `MainMenuRuntime.EscapePressed()`（**常驻主菜单不在场 ⇒ 仍是 false**）。</para>
        /// 返回**有没有真的关掉一扇窗**（关不掉 = 门槛没过：`IsOpen` 为假 / 输入层停用 / 那扇窗 `closeOnEsc == false`，
        /// 三种都**什么都不做**；⚠️ 主菜单那一支返回的是「**有没有真的弹了退出窗**」，同样是「这一下有没有被用掉」的口径）。</summary>
        public bool KeyCancel()
        {
            var wm = WindowsManager.Instance;
            var w = wm != null ? wm.TopWindow : null;
            // 🆕 **2026-10-12（`A1629`）**：最上面那扇**就是常驻主菜单**（`WindowsManager.BaseMenu`）时，
            //   本方法走下面那条「主菜单那一支」—— **原版那一刻 `currentWindow` 正是它**
            //   （`MainMenuWindow` 自己在窗口栈里；判据 → `Shell/MainMenuWindow.cs` 的文件头），
            //   而 `MainMenuWindow.ESCPressed()` 覆写成「叫出退出游戏弹窗」⇒ 与「一扇窗都没有」那一支**同一条链**。
            //   🔴 **⛔ 不走本方法末尾那句 `Select(null)`**：原版没有那一步（那是我们为「真的关掉了一扇窗」加的），
            //   走它会**把刚弹出来的退出窗里默认选中的那颗抹掉**（`WindowsManager.OpenWindow` 结尾那句
            //   `PointerLayer.SelectFirstIn(win.gameObject)` 刚把它放进弹窗）—— 这正是原来那条
            //   「别在这里清 `_sel`」的告警要挡的，现在多了一扇窗会走到这里 ⇒ 判据写在这儿。
            if (w == null || (wm != null && w == wm.BaseMenu))   // 原版：`currentWindow` 是主菜单（或为 null）
            {
                // 🆕 **2026-10-07（A77⑮② / A216）**：原版那一刻 `currentWindow` **不是 null** —— 它是**常驻的
                //   `baseMenu`（`MainMenuWindow`）**，而 `MainMenuWindow.ESCPressed()` 覆写成
                //   「`base.ESCPressed(); SettingsMenu.ExitGamePopup();`」⇒ **主菜单上按 ESC 会叫出「退出游戏」弹窗**。
                //   我们的主菜单**不是 `WindowsManager` 的窗**（`Shell/MainMenuRuntime.cs` 自己那棵树、没有 `baseMenu` 字段）
                //   ⇒ 这一支就是那条链的**等价物**：直接把 ESC 转给常驻主菜单（它不在场 ⇒ `false`，
                //   一扇窗都没有且没有主菜单时仍是「什么都不做」，与原来一致）。判据全文 → `MainMenuRuntime.EscapePressed`。
                //   ⚠️ **别在这里清 `_sel`** —— 主菜单那条链会 `OpenWindow` 那扇弹窗，
                //   而 `OpenWindow` → `SelectFirstIn` **刚把选中放进弹窗里**（清了就把它抹掉了）。
                return MainMenuRuntime.EscapePressed();
            }
            if (!w.IsOpen())                           // 原版 `WindowsManager.Update` 那道 `IsOpen()` 门槛（A77㉑①）
            {
                // 出声（红线：不许静默失败）—— 这一条不是缺陷，是原版的规矩：**不在 `Open` 态的窗不响应 ESC**
                Debug.Log($"[Key] ESC 不关 `{w.name}` —— 它现在不在 `Open` 态（`CurrentState = {w.CurrentState}`）；" +
                          "原版 `WindowsManager.Update` 先问 `IsOpen()`（`0x68 == 1`），为假直接 return");
                return false;
            }
            bool closed = w.ESCPressed();              // 门槛（输入层 / `closeOnEsc`）在那扇窗自己身上
            if (closed) Select(null);                  // 关掉的那扇窗里的选中作废（🆕 走 `Select` ⇒ 把选中态的视觉一起退掉）
            return closed;
        }

        /// <summary>**回车/空格** = 原版 `SendSubmitEventToSelectedObject`（`StandaloneInputModule.cs:470-484`）：
        /// 没有选中 ⇒ 直接 false；否则把 submit 事件打给选中那一颗。
        /// `Button.OnSubmit` → `Press()` → `onClick.Invoke()`（`UI/Core/Button.cs`）⇒ 我们调 `Click()`。
        /// ⚠️ **不调 `Press()`/`Release()`**：原版 submit 会闪一下按下态（`OnFinishSubmit` 协程收回来），
        ///    而**批处理里没有帧循环**能把那个态收回去；且 `Press/Release` 是鼠标那条路的东西。🆕 **2026-10-28（B93_E24）**：输入层停用（`_inputEnabled == false` = 原版 `eventSystem.enabled = false`）时**第一句就返回 false** —— 原版那一帧 `EventSystem.Update()` 整段不跑 ⇒ `SendSubmitEventToSelectedObject`（`StandaloneInputModule.cs:299`）压根没被调用。</summary>
        public bool KeySubmit()
        {
            if (!_inputEnabled) { Debug.Log("[Key] 回车/空格**不派发** —— 输入层停用中（= 原版 `eventSystem.enabled = false`：`EventSystem.Update()` 不跑 ⇒ `SendSubmitEventToSelectedObject` 那一支整段不跑，`StandaloneInputModule.cs:299/308`；谁开的闸见停用那一条日志）"); return false; } var b = Selected;   // 🆕 2026-10-28（B93_E24）
            if (b == null) return false;               // 原版第一句就是这个 null 守卫
            b.Click();
            return true;
        }

        /// <summary>**方向键** = 原版 `SendMoveEventToSelectedObject`（`StandaloneInputModule.cs:511-556`）逐条：
        /// ① 两轴都 ≈0 ⇒ 计数清零、不动；② 同方向连按有节流（`m_ConsecutiveMoveCount == 1` 时等 `RepeatDelay`，
        /// 换方向或已过延迟则按 `1 / InputActionsPerSecond`）；③ `DetermineMoveDirection(x, y, 0.6f)` 得 `moveDir`；
        /// ④ 只有 `moveDir != None` 才走移动那一跳，且**计数与时间无条件更新**（原版就是写在那个分支里的）。
        /// <para>返回值：**恒 false** —— 原版 `Selectable.Navigate` 只写 `eventData.selectedObject`
        /// （`UI/Core/Selectable.cs:875-879`）而 `BaseEventData.selectedObject` 的 setter 转
        /// `EventSystem.SetSelectedGameObject`，**两支都不调 `Use()`** ⇒ `axisEventData.used` 恒 false
        /// ⇒ 原版**即使方向键真的移动了选中，回车那一跳照样跑**。这里照它。</para></summary>
        public bool KeyMove(float ax, float ay, float time = -1f)
        {
            if (!_inputEnabled) return false; if (time < 0f) time = Time.unscaledTime;   // 🆕 2026-10-28（B93_E24）：输入层停用 ⇒ 方向键整段不跑（= 原版 `Process()` 不跑、`SendMoveEventToSelectedObject` 没被调用，`StandaloneInputModule.cs:308`）；⚠️ 恒 false 不变（本方法原本就恒 false）

            // ① `GetRawMoveVector()` 之后那条「两轴都约等于 0」的守卫
            if (Mathf.Approximately(ax, 0f) && Mathf.Approximately(ay, 0f)) { _moveCount = 0; return false; }

            // ② 节流
            var move = new Vector2(ax, ay);
            bool similarDir = Vector2.Dot(move, _moveLast) > 0f;
            if (similarDir && _moveCount == 1)
            {
                if (time <= _movePrevTime + RepeatDelay) return false;
            }
            else if (time <= _movePrevTime + 1f / InputActionsPerSecond) return false;

            // ③ `GetAxisEventData(movement.x, movement.y, 0.6f)`
            int dir = DetermineMoveDirection(ax, ay, MoveDeadZone);
            if (dir == DirNone) { _moveCount = 0; return false; }

            // ④ 计数/时间**无条件**更新（原版在 `moveDir != None` 分支里就是无条件写的，
            //    哪怕 `ExecuteEvents.Execute` 因为目标为 null 而空转）
            if (!similarDir) _moveCount = 0;
            _moveCount++;
            _movePrevTime = time;
            _moveLast = move;

            // ⑤ 「没有选中」时照原版什么都不做（`ExecuteEvents.Execute(null, …)` 就是空转）——
            //    ⚠️ 但那样键盘就死了 ⇒ 这里走「我们挑的」①(b)：先补一颗默认选中（见本节头那条）。
            var from = Selected;
            if (from == null)
            {
                SelectFirst(TopWindowRoot());          // 只做「补默认选中」；移动留到下一次按键
                return false;
            }

            var to = FindInDirection(from, dir);
            if (to != null)
            {
                Select(to);
                // 🔴 **2026-10-07（A77⑮①）删掉了原来那条「选中态没有视觉反馈」的一次性告警** ——
                //    它不再是事实：选中态现在画在 `PointerLayer.Select` → `WindowButton.SetSelected` 上
                //    （原版 `Selectable.Selected` 的等价物，判据见那两个方法的注释）。
                //    ⚠️ **仍然要出的是另一件事**（见文件头那条）：`MenuDraw.Hit` 那种**透明命中区**上的色偏
                //    本来就看不见（悬停也一样）—— 那是既有账，不是这条告警要说的。
            }
            return false;
        }

        /// <summary>最上面那扇窗的根（= **原版 `Selectable` 全局表**在我们这边的「默认选中」来源）。
        /// 没有 WindowsManager / 没有窗 ⇒ null。</summary>
        static GameObject TopWindowRoot()
        {
            var wm = WindowsManager.Instance;
            var w = wm != null ? wm.TopWindow : null;
            return w != null ? w.gameObject : null;
        }

        // ---- 设备读数（原版 `InputManager` 的键位表 → 我们这边的 `Keyboard.current` / `Gamepad.current`）----
        // 出处 = `…/assets_full/globalgamemanagers/InputManager/InputManager_2.json`（逐条实读），见本节 ②。
        // 🆕 **2026-10-17（T12）**：摇杆那几条**已接** —— type=2 的 axis 0/1（左摇杆）→ `AxisX/AxisY(Gamepad)`；
        //   `Submit` 的 `joystick button 0` → `buttonSouth`；`Cancel` 的 `joystick button 1` → `buttonEast`。

        /// <summary>`Horizontal`：`right`/`left` + alt `d`/`a`。静止 = 0（原版数字键的 `GetAxisRaw` 就是 ±1/0）。
        /// 用 `isPressed`（按住）而不是 `wasPressedThisFrame` —— 原版那个轴**按住会重复**（节流见 `KeyMove`）。</summary>
        static float AxisX(Keyboard kb)
        {
            float v = 0f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) v += 1f;
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) v -= 1f;
            return v;
        }

        /// <summary>`Vertical`：`up`/`down` + alt `w`/`s`。**y 向上为正**（与 UGUI 的 `Vector3.up` 同向）。</summary>
        static float AxisY(Keyboard kb)
        {
            float v = 0f;
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) v += 1f;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) v -= 1f;
            return v;
        }

        /// <summary>`Submit`：`return` / `enter`（小键盘）+ `space` —— 原版 `InputManager` 里同名的那三键，
        /// `GetButtonDown` 的语义 = **按下的这一帧**。</summary>
        static bool SubmitDown(Keyboard kb)
            => kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
               || kb.spaceKey.wasPressedThisFrame;

        // 🆕 **2026-10-17（T12 · 手柄导航）** —— 判据 = 原版 `InputManager_2.json` 那几条（见 `Update` 里那段）：
        //   `Horizontal`/`Vertical` 的 **type=2 摇杆轴 = axis 0 / 1**（= 左摇杆 x / y）·
        //   `Submit` 的 alt = **`joystick button 0`**（= `buttonSouth`/A）·
        //   `Cancel` 的 alt = **`joystick button 1`**（= `buttonEast`/B）。
        //   ⚠️ 原版只配了**左摇杆**（axis 0/1），没配十字键（legacy 里十字键是 axis 6/7）⇒ 这里**不**加 D-pad。
        static float AxisX(Gamepad gp) => gp.leftStick.x.ReadValue();
        static float AxisY(Gamepad gp) => gp.leftStick.y.ReadValue();
        static bool SubmitDown(Gamepad gp) => gp.buttonSouth.wasPressedThisFrame;

        /// <summary>UGUI `BaseInputModule.DetermineMoveDirection(x, y, deadZone)` 的原样复刻
        /// （`EventSystem/InputModules/BaseInputModule.cs:159-172`）：先按**圆**判死区（`sqrMagnitude &lt; dz²`），
        /// 再 `|x| > |y|` 取左右、否则上下 —— **平手算上下**（原版就是这样，别「修正」成先判 y）。</summary>
        static int DetermineMoveDirection(float x, float y, float deadZone)
        {
            if (new Vector2(x, y).sqrMagnitude < deadZone * deadZone) return DirNone;
            if (Mathf.Abs(x) > Mathf.Abs(y)) return x > 0 ? DirRight : DirLeft;
            return y > 0 ? DirUp : DirDown;
        }

        /// <summary>`Selectable.FindSelectable(Vector3 dir)` 的复刻（`UI/Core/Selectable.cs:778-860`）：
        /// ① **起点 = 该方向那条矩形边上的点**（`GetPointOnRectEdge`：中心 + `size ⊙ dir/2`，`dir` 先按
        ///    `max(|x|,|y|)` 归一 —— 四个轴向本来就已经是 1）；
        /// ② **候选 = 场上所有活着的 `WindowButton`**（原版是全局的 `Selectable.s_Selectables` 表 ——
        ///    **不是**「只在本窗里找」；⚠️ 我们 `ToBackground()` 不关物体 ⇒ 底下的窗也还在候选里，**与原版同**）；
        /// ③ 只收 `dot > 0` 的，打分 `dot / |v|²` 取最大（原版注释：「像吹气球那样沿 dir 涨大，先碰到的赢」）。
        /// <para>⚠️ 坐标系：**算在「画布像素、y 向上」里**（与 `RectTransform.rect` / `Vector3.up` 同向）——
        /// 指针那一侧的口径是 y **向下**，两处都翻一次的话方向判据会跟着错，所以统一在这一处翻。</para></summary>
        WindowButton FindInDirection(WindowButton from, int dir)
        {
            Vector2 d = dir == DirRight ? new Vector2(1f, 0f)
                     : dir == DirLeft ? new Vector2(-1f, 0f)
                     : dir == DirUp ? new Vector2(0f, 1f) : new Vector2(0f, -1f);

            Vector2 c0; Vector2 h0;
            if (!HitBox(from, out c0, out h0)) return null;
            Vector2 start = new Vector2(c0.x + d.x * h0.x, c0.y + d.y * h0.y);      // `GetPointOnRectEdge`

            float best = float.NegativeInfinity;
            WindowButton pick = null;
            foreach (var b in AllButtons())
            {
                if (b == from) continue;
                // 吸收层（A94，见 `MenuDraw.Absorb`）与「没有命中区」的都不进候选 —— 判据只在 `Navigable` 一处
                if (!Navigable(b)) continue;
                Vector2 c1; Vector2 h1;
                if (!HitBox(b, out c1, out h1)) continue;
                Vector2 v = c1 - start;
                float dot = Vector2.Dot(d, v);
                if (dot <= 0f) continue;                                            // 反方向 / 零距离 → 跳过
                float score = dot / v.sqrMagnitude;
                if (score > best) { best = score; pick = b; }
            }
            return pick;
        }

        /// <summary>一颗按钮的命中区（**画布像素、y 向上**）：中心 + 半宽半高。
        /// 指针命中（`CollectHits`，y 向下）与键盘导航（`FindInDirection`，y 向上）**共用这一份遍历** ——
        /// 「同一个件在两处各量一遍」正是迟早不一致的那一类（CLAUDE.md §三）。</summary>
        static bool HitBox(WindowButton b, out Vector2 centerUp, out Vector2 half)
        {
            centerUp = Vector2.zero; half = Vector2.zero;
            Vector2 cDown; Vector2 h;
            if (!HitBoxPx(b, out cDown, out h)) return false;
            centerUp = new Vector2(cDown.x, -cDown.y);                              // y 翻成 UGUI 口径
            half = h;
            return true;
        }

        /// <summary>一颗按钮的命中区（画布像素、**y 向下** = 原版 `m_AnchoredPosition` 那套口径）。
        /// 「哪一颗 = 命中区」的判据只在 `HitQuad` 一处。</summary>
        static bool HitBoxPx(WindowButton b, out Vector2 center, out Vector2 half)
        {
            ImageQuad q;
            return HitBoxPx(b, out center, out half, out q);
        }

        // ============================================================ 🆕 2026-10-11（A167）：命中/滚动区都要吃【父链缩放】
        //
        // 🔴 **病灶**：本函数（以及 `HitScroll`）原来一半在**世界**帧、一半在**设计**帧 ——
        //    `center` 取 `q.transform.position`（**已缩放**的视觉世界坐标）再 `ToPixel`，
        //    而 `half` 用的是 `q.WorldW/WorldH`（= **建它时传进去的那个数**，`ImageQuad` 那条
        //    「`WorldW` 不含父链缩放」的订正写着，见 `Shell/SettingsWindow.cs` 的 `Screen()` 注释）
        //    ⇒ 窗根一被 `TransformScalerBySmallScreenUI` 乘 M（`SmallScreenUI` 开关开 **且**
        //    `extraScaleSmallScreen ≠ 1`），**中心对、尺寸偏小 `1/M`**（1.2 倍窗 ⇒ 命中区只剩 83%、
        //    1.35 倍窗 ⇒ 74%）—— 症状是「看着在钮上、点不动」，**且只在开关打开时才现形**。
        //    📌 判据 = 原版 UGUI 射线：`Graphic.Raycast` 走
        //    `RectTransformUtility.RectangleContainsScreenPoint`（`UI/Core/Graphic.cs:868-930`）——
        //    它把屏幕点**逆变换进该 RectTransform 的局部空间** ⇒ **父链一缩放，命中区跟着缩**
        //    （= 「命中区永远等于**画出来**的那块」）。原版 `TransformScalerBySmallScreenUI` 乘的正是窗口根
        //    ⇒ 原版放大后命中区同比例变大。我们这一份必须等价。
        //
        // 🔴 **同族一起判过（A167 原文要求，⛔ 别只修这一处）—— 三处逐条结论**：
        //    · `Shell/MenuScroll.cs`：**类内部**（`Viewport` / `ContentX1/2` / `Offset` / `Shift` / `Place` /
        //      `ClampLo/Hi`）**一律是设计 px**，与宿主（`MenuDraw.Clip = Viewport`、内容按设计 px 摆）
        //      自洽 ⇒ **类本体一个字都不用改**；错的是它**跨到指针那一侧的边界**（`HitScroll` 拿世界 px 的
        //      指针去比设计 px 的 `Viewport`、`BeginDrag/DragTo` 的「轴坐标」同理）。**那两处就在本文件**
        //      ⇒ 本批在 `HitScroll` / `AxisOf` 里各换算一次（判据见那两个方法）。
        //    · `Shell/MenuDraw.cs` 的 `ClipRect` / `QuadRectPx`：**整条裁切管线活在设计 px**（`clip` =
        //      原版 prefab 上那个 `RectMask2D` 框、各调用方给的 `vis` 也一律设计 px）⇒ 返回设计 px 是对的；
        //      它的**位置项**那一次「世界 → 设计」的除法已在 **A298（本批前一件 W4）** 收口到
        //      `PosInDesignSpace` ⇒ **本批一字不动**（⛔ 别顺手改，那会推翻刚接好的那份口径）。
        //    · 各宿主的**几何断言**（`q.WorldW * 108f` 量宽高、`CheckRectPx` 一族）：它们比的是
        //      「设计 px vs 原版字面量」——**同帧自洽**，而自检跑在**出厂态**（开关关 ⇒ M == 1）⇒ **不需要改**；
        //      ⚠️ 真正带电的是「**拿它们去量一个被缩放过（M ≠ 1）的窗**」——A327 那几条两态夹具就是这种场合，
        //      量之前必须自己乘/除 M（本批 A327 的夹具逐处显式写了那一次换算）。
        //
        // 📌 两态断言（开关关 = 逐值不变 / 开关开 = 命中区 = 设计矩形 × M）在 `Editor/SettingsScene.cs`。

        // ============================================================ 🆕 2026-10-14（A1814）：命中区 ≠ 画出来那块
        //
        // 🔴 **判据（原版两关，本地都能读）**：
        //   · `GraphicRaycaster.cs:327` = `RectangleContainsScreenPoint(graphic.rectTransform,
        //     pointerPosition, eventCamera, **graphic.raycastPadding**)` ⇒ 射线认的是**那件自己的
        //     `RectTransform` 矩形 + 它自己的 `m_RaycastPadding`**；`m_PreserveAspect` **不在这一句里**
        //     （它只改生成的网格 ⇒ **只改画面、不改射线区**）。
        //   · 样板（本仓已收口）= `Battle/BattleDriver.cs`；算式**只此一份** =
        //     `MenuDraw.PaddedHitRect`（符号口径 + 退化守卫都在那份 doc 里）。
        // 🔴 **我们原来错在哪**：命中区是从「那一颗 `ImageQuad` 画出来多大」现算的（本函数下面那两行）
        //   ⇒ **「原版布局框」与「画出来那块」被合成一个数**。保宽高比时两者不等 —— 顶栏齿轮那一格：
        //   布局框 `87.78 × 61.73`、179² 的贴图内缩之后**只画 61.73²**（左右各少 13.03）
        //   ⇒ 真机「看着在齿轮上、点不动」（`A1814`；真机日志 `_tmp_view/click_log.txt`）。

        /// <summary>🆕 **命中区不是它画出来那块**时的登记表（本类唯一入口 = <see cref="RegisterHitRect"/>）。
        ///
        /// <para>🔴 **为什么用登记表，而不是在子树里另挂一颗 `Hit` quad（`MenuDraw.Hit` 那条路）**：
        /// ① 顶栏那 4 颗钮的 `WindowButton` **必须留在画出来那颗 quad 上** —— `Editor/MainMenuScene.cs`
        /// 一族断言认的就是「挂载点 = `SettingsBtn/Image`」、以及「那一点上吃到的**还是这颗按钮**」；
        /// ② <see cref="HitQuad"/> 取的是**按钮自己那一颗**（`GetComponentInChildren` **self 优先**）
        /// ⇒ 子树里另挂一颗**永远轮不到**；改成按名字取会动全工程每一颗钮（且 `Hit` / `HitBox`
        /// 这两个名字**已经有主**：`MenuDraw.MakeHitQuad` 与 `Shell/{SettingsWindow,CampaignRewardWindow}.cs`）；
        /// ③ 登记表**不往场景里加任何节点** ⇒ 不碰「同一层的图不许压住」那条通用检查（`Editor/DeckScene`
        /// 的 `TestLayout`）、不多一次 draw call、也不改「顶栏带子里几张图」那种计数。</para>
        ///
        /// <para>🔴 **帧**：登记的是【设计帧】的两个矩形（`M = 1`、16:9 时**画出来的样子**）；
        /// 命中区由 <see cref="ApplyHitRectOverride"/> 按**比例**从「画出来那块」的**指针帧**读数推出来
        /// ⇒ **父链缩放（A167）与非 16:9（A990②）都自动跟对**，本文件里**不再写第二份换算**。</para></summary>
        struct HitRectOverride { public WindowButton Btn; public PxRect Drawn; public PxRect Hit; }
        static readonly System.Collections.Generic.List<HitRectOverride> _hitRects =
            new System.Collections.Generic.List<HitRectOverride>();

        /// <summary>登记「这颗钮的命中区**不是**它画出来那块」（原版 `Graphic.m_RaycastPadding` 的语义）。
        /// 全工程唯一调用点 = `Shell/TopBar.cs` 的 `Wire`（顶栏那 4 颗钮）。
        /// <para><paramref name="drawn"/> = 它**画出来**那块（设计 px —— ⛔ 不是原版布局框：保宽高比时两者不等）；
        /// <paramref name="hit"/> = 它**应该**吃指针那块（设计 px）—— 由
        /// `MenuDraw.PaddedHitRect(原版布局框, 原版那块 `Image` 的 `m_RaycastPadding`)` 算出来。</para>
        /// <para>⚠️ 只登记**非零 pad** 的那些（pad = 0 ⇒ `hit` 就等于 `drawn`，登记它只是白跑一趟）。</para></summary>
        public static void RegisterHitRect(WindowButton b, PxRect drawn, PxRect hit)
        {
            if (b == null) return;
            // 死条目（上一个场景里那些按钮已经销毁）顺手清掉 —— 与 `_scrolls` 那条路同一条规矩
            for (int i = _hitRects.Count - 1; i >= 0; i--) if (_hitRects[i].Btn == null) _hitRects.RemoveAt(i);
            _hitRects.Add(new HitRectOverride { Btn = b, Drawn = drawn, Hit = hit });
        }

        /// <summary>把登记的那块换到**指针帧**上（算式只此一份 —— 生产命中与三个自检口共用）。
        /// 斜率 = 从「画出来那块」的指针帧读数反推（`half.x * 2 / Drawn.W`）⇒ 两侧同量纲、倍率自己约掉；
        /// 退化（登记的框宽/高 ≈ 0）⇒ **不换**（照旧用画出来那块，⛔ 不造一块能盖住全屏的命中区）。</summary>
        static void ApplyHitRectOverride(WindowButton b, ref Vector2 center, ref Vector2 half)
        {
            for (int i = 0; i < _hitRects.Count; i++)
            {
                var o = _hitRects[i];
                if (o.Btn != b) continue;
                if (o.Drawn.W <= 1e-4f || o.Drawn.H <= 1e-4f) return;
                float kx = half.x * 2f / o.Drawn.W, ky = half.y * 2f / o.Drawn.H;
                center = new Vector2(center.x + (o.Hit.CX - o.Drawn.CX) * kx,
                                     center.y + (o.Hit.CY - o.Drawn.CY) * ky);
                half = new Vector2(half.x * (o.Hit.W / o.Drawn.W), half.y * (o.Hit.H / o.Drawn.H));
                return;
            }
        }

        /// <summary>同上，顺手把那一颗 quad 也交出来（`CollectHits` 要用它列候选）。</summary>
        static bool HitBoxPx(WindowButton b, out Vector2 center, out Vector2 half, out ImageQuad q)
        {
            center = Vector2.zero; half = Vector2.zero;
            q = HitQuad(b);
            if (q == null) return false;
            // 🔴 **B106_W8（2026-10-31）**：算式**搬进类尾的 `QuadBoxPx`**（本类唯一一份）—— 本函数与「并集」那条路
            //   （`UnionOtherQuads`）共用它，⛔ 别在这里再写一份。原来内联在这里的就是下面这几样：
            //   中心 `ToDesignPixel(裸世界坐标)` · 半宽 `WorldW × |lossyScale.x| × PxPerWorldX ÷ 2` · 半高 `… × k ÷ 2`。
            // 🔴 **2026-10-18（A990②）**：中心那一项**必须与 `Update` 里那枚指针同一帧**
            //    （那边已改走 `MenuDraw.PixelOfDesign`）⇒ 这里也走它。
            //    ⚠️ **传的是裸世界坐标**（⛔ 不是 `PosInDesignSpace`）：这一路的语义是
            //    「指针那一帧」—— 窗根被 `TransformScalerBySmallScreenUI` 乘 M 时，中心与**画出来那块**
            //    一起放大（A167 要的就是这个），喂除过缩放的那个版本反而会把它除回去。
            //    改前是 `LayoutSpace.PxX(p.x)`（x 写死 108）—— 与指针那一帧在**非 16:9** 下差
            //    `r = VisibleWidth / DesignWidth` 倍（4:3 ⇒ 0.75）⇒ 中心与指针不同帧。
            if (!QuadBoxPx(q, out center, out half)) return false;
            // 🔴 A167：尺寸项乘**父链缩放**（`lossyScale` 一路含自己那一级 ⇒ 连「靠 `localScale` 定宽」
            //    那种件也对：`Battle/SkillPanel.cs` 写的 `localScale = 目标宽 / WorldW` 照样还原成
            //    「世界宽 × K」）。`M == 1` 时逐位不变（开关出厂关 ⇒ 零回归）。
            //    **改坏法**：去掉这两个因子 ⇒ 在「开关开 + 窗根 ×1.2」下命中区比画出来的小一圈
            //    ⇒ `Editor/SettingsScene.cs` 的 A167 那两条（远边上的点：修好后点得中、改坏后点不中）立刻红。
            // 🔴 **2026-10-18（A990②）**：**x 的斜率换成 `PxPerWorldX`**（y 仍然是 `k`）——
            //    = `WorldW × |ls.x| × PxPerWorldX ÷ 2`（4:3 下 = 108 那条的 **1/0.75 = 1.333 倍**）。
            //    ⛔ **两半必须同时换**：只换中心不换半宽 ⇒ 非 16:9 下命中区被**缩小 `r` 倍**
            //    （4:3 只剩 75% —— 正是「看着在钮上、点不动」那个症状），而**16:9 下照样全绿**（差 8.7e-8）。
            //    ⚠️ 为什么 y 不换：可见高度恒 10 世界单位 = 1080px ⇒ y 的斜率**恒 = k**（`PxY` 那一句）。
            // 🆕 **2026-10-14（A1814）**：命中区**不是它画出来那块**时（原版 `m_RaycastPadding`），
            //    按比例把那两块换过来 —— 判据与「为什么用登记表」→ `RegisterHitRect` 上面那一整段。
            //    ⚠️ 没登记过 = 逐位不变（出厂态：只有顶栏那 4 颗钮登记）。
            ApplyHitRectOverride(b, ref center, ref half);
            // 🔴 **B106_W8（2026-10-31）：命中区 = 可射线件的【并集】** —— 判据与缓存口径 → 类尾 `UnionOtherQuads`。
            //    本钮子树里**其它**在激活链上的 `ImageQuad` 各算一块、与本块取外接盒（原来只认 `HitQuad` 那一颗
            //    ⇒ 子树里另有一颗可射线件时那一块**点了没反应**，静默）。
            //    ⚠️ 上面换过的那一块**不再二次叠 pad**（登记表是**逐钮**的，记的就是最终那一块）。
            UnionOtherQuads(b, q, ref center, ref half);
            return true;
        }

        /// <summary>取一个缩放分量的**模**（非有限 / ≈0 ⇒ 1）。
        /// ⚠️ 用绝对值：镜像过的父链 `lossyScale` 可以是**负**的，而命中区是一个**尺寸**
        /// （同族退化处置 = `MenuDraw.DivByScale`，那里是除、这里是乘）。</summary>
        static float ScaleAbs(float s)
            => (float.IsNaN(s) || float.IsInfinity(s) || Mathf.Abs(s) < 1e-6f) ? 1f : Mathf.Abs(s);

        /// <summary>一颗按钮的**命中用 quad**（没有 = 这颗不可命中/不可导航）。
        /// 🔴 **`GetComponentInChildren` 而不是 `GetComponent`**：`AddHit` 是 `ImageQuad.Create(hit, …)` 建的
        /// —— 那是**子物体**，quad 不在按钮自己那一层（2026-09-23 自检报「命中表里一个都没有」才看出来）。</summary>
        static ImageQuad HitQuad(WindowButton b)
        {
            if (b == null || !b.isActiveAndEnabled) return null;
            var q = b.GetComponentInChildren<ImageQuad>();
            if (q == null || !q.gameObject.activeInHierarchy) return null;
            return q;
        }

        /// <summary>场上所有**可用**的按钮（原版 `Selectable.s_Selectables` 的等价物）。
        /// **事件时才扫描**（不是每帧）：`FindObjectsByType` 只在真有输入时走一次。
        /// ⚠️ 用数组而不是 `List` 是为了不给每次导航分配（`CollectHits` 的注释同此）。</summary>
        static WindowButton[] AllButtons()
            => Object.FindObjectsByType<WindowButton>(FindObjectsSortMode.None);

        // ============================================================ 🆕 2026-10-18（A964 前置）：给自检开三个【只读】口
        //
        // 🔴 **为什么必须有**：A964 要写「命中区覆盖」探针，判据 = **凡参与点击命中的节点，它的命中区矩形
        //    必须覆盖它画出来的矩形**。而上面那几样（`HitBoxPx` · `HitQuad` · `AllButtons`）
        //    **全是 `private static`** ⇒ 探针拿不到「某颗钮的命中区矩形」，只能**自己把 `HitBoxPx` 的算式
        //    抄一遍** ⇒ ① 违反 CLAUDE.md §三「两处写同一条规则 = 迟早不一致」；② 更糟的是
        //    **改坏实现时探针跟着一起错 = 自证**（探针就再也验不出东西了）。
        //
        // 🔴 **为什么必须是 `public`、不能是 `internal`**：本仓 **0 个 `.asmdef`**
        //    （`find MyGame/Assets -name "*.asmdef"` ⇒ 空）⇒ 运行期在 `Assembly-CSharp.dll`、
        //    而**自检宿主全在 `Editor/**`** ⇒ `Assembly-CSharp-Editor.dll`。`internal` 是**程序集级**
        //    ⇒ **编辑器那一侧看不见它**。判据 = `资料/已知的坑.md:2927`「**`internal` 在自检里用不了**……
        //    要开读口就用 `public`」。⇒ 三个口一律 `public static`，命名沿用本类既有约定
        //    （`ButtonCountForTest` · `ButtonCountUnder` · `HoveredForTest`）。
        //
        // 🔴 **转发不加工 —— 这是这三个口的全部纪律**：函数体只允许 `=> 私有实现(...)` **一跳**。
        //    ⛔ **不许在这里重算 / 修正 / 夹取 / 补默认值 / 换坐标系**：任何加工都会让探针量到的
        //    **不是生产逻辑**，而 A964 立项要的正是「探针必须量**生产那一份**」。
        //    🔴 **改坏法（自检这条口本身有没有走形）**：哪天有人在这三个口里塞了算式，
        //    生产侧改坏（命中区缩小）时探针**照样全绿** —— 那就等于没验。
        //    ⚠️ 生产路径**一处都不调**这三个口；它们只把 `private` 的实现转发出来。
        //
        // ⚠️ **调用这三个口之前，先【逐扇窗把它开一次】**（`WindowsManager.CloseAllWindows()` → 逐扇 `OpenWindow`
        //    → 扫 → 关，一次只开一扇）。🔴 **`HitQuad` 恒 `null` 有【三个】原因，分不清就会报一片假红**
        //    （三条都在 `HitQuad` 那六行里，按【符号】认它、⛔ 别抄行号）：
        //      ① 那一颗**不 `activeAndEnabled`**（第一句）；
        //      ② 它的子树里**根本没有 `ImageQuad`**（第二句的 `GetComponentInChildren` 给 null
        //         —— 「忘了建命中区」，**这才是 A8 那一族真缺陷**）；
        //      ③ **有 quad、但 quad 不在激活链上**（第二句的 `!activeInHierarchy`
        //         —— 多半是**那扇窗没开** / 页签切走了）。
        //    `HitQuadForTest(b) == null` 只说「不可命中」，**不说是哪一条** ⇒ ⛔ 把 ③（窗没开）
        //    报成 ②（缺 quad）= **把「窗没开」写成了「缺陷」= 一片假红**。
        //    另：`GameWindow.CurrentState == Background` 的窗里的钮按 `PointerReachable`
        //    **本来就不参与指针命中** ⇒ 别把它们算进「不可命中」的账里（那是原版行为，不是缺陷）。

        /// <summary>自检用：这一颗钮的**命中区矩形**（画布 px、**y 向下**，与 `HitBoxPx` 同口径）
        /// **+ 它的命中用 quad**。返回 `false` = 它今天**不可命中**（见本节头那三个原因）。
        /// <para>严格转发 <see cref="HitBoxPx(WindowButton, Vector2, Vector2, ImageQuad)"/>
        /// （**唯一实现**）—— ⛔ 探针别再抄一份算式（抄了 = 改坏实现时探针跟着一起错）。</para>
        /// <para>口径提醒：`center`/`half` 是**世界帧**、且 `half` 已含**父链缩放**（A167，`HitBoxPx` 的注释）。</para></summary>
        public static bool HitBoxForTest(WindowButton b, out Vector2 center, out Vector2 half, out ImageQuad quad)
            => HitBoxPx(b, out center, out half, out quad);

        /// <summary>自检用：这一颗钮的**命中用 quad**（`null` = 它今天不可命中/不可导航）。
        /// 严格转发 <see cref="HitQuad"/>（**唯一实现**）—— ⛔ 在这里复算 `GetComponentInChildren`
        /// 等于让探针量一份**跟生产无关**的副本。
        /// 🔴 `null` 有**三个**来源、分不清就会假红（见本节头）⇒ **先开窗再扫**。</summary>
        public static ImageQuad HitQuadForTest(WindowButton b) => HitQuad(b);

        /// <summary>自检用：场上**所有** `WindowButton`（**含不可命中的**；只要可命中的请自己过 `HitQuadForTest`）。
        /// 严格转发 <see cref="AllButtons"/>（**唯一实现** —— 与生产命中 / 键盘导航**同一张表**）。
        /// ⚠️ 它是 `FindObjectsByType` **全场景现扫**：批处理里探针建的夹具**也会被收进来**
        /// ⇒ 夹具用完必须 `DestroyImmediate`（批处理没有帧循环，`Destroy` 不生效）。</summary>
        public static WindowButton[] AllButtonsForTest() => AllButtons();

        // ============================================================ 可被自检直调的两条入口
        // （批处理里没有输入事件 ⇒ 自检用它们量「这一处到底吃不吃得到这次输入」）

        /// <summary>在画布像素点 `(px,py)` 上滚一格（`dy` 是 `Mouse.current.scroll` 的原值 ——
        /// **本机实测一格 ±1**，2026-10-22 `[SCROLLPROBE] raw=1.0000`，见 `MenuScroll.ScrollUnitsPerNotch`）。
        /// 返回**是不是真的滚到了某个区**。</summary>
        public bool WheelAt(float px, float py, float dy)
        {
            var s = HitScroll(px, py);
            if (s == null) return false;
            s.Wheel(dy);
            return true;
        }

        /// <summary>🆕 **2026-10-18（W16）**：把整个 `scroll` 向量喂进来 —— 照 uGUI `ScrollRect.OnScroll`
        /// 的「只允许一根轴」那两支（`MyGame/Library/PackageCache/com.unity.ugui@…/UI/Core/ScrollRect.cs:659-670`：
        /// **另一根轴的分量更大时就用它**）。
        ///
        /// <para>本处**只做横向区那一支**：`!Vertical` 且 `|dx| &gt;= |dy|` ⇒ 用原始 `dx`（触控板横向滑）。
        /// ⛔ **纵向区一个字都不改**（仍只用 `sc.y`）—— 原版纵向那支（`:659-664`）的符号换算、
        /// 以及「`dx` 占优」这条落在纵向列表上的观感，**都没验过**；不在这件里顺手改（要对齐另开一件）。</para>
        ///
        /// <para>⚠️ **符号**：`MenuScroll.Wheel` 现在收的是**原始 `dy`**（`Offset -= dy·NotchK`；往下滚 = 看后项），
        /// 横向这条支路给 `-sc.x`（与我们横向现有方向口径同号）。
        /// 🔴 **若把 `MenuScroll.Wheel` 改成 uGUI 原式（`Offset += dy`），这里必须同步改成 `+sc.x`** ——
        /// 两处是同一个口径（`W13_横向滚动.md` §五·2）。</para></summary>
        /// <summary>滚轮那一路的**真入口**（`Update` 用这一个：取 `Mouse.current.scroll.ReadValue()`）。
        /// 🆕 **2026-10-24（L1）改成 `public`** —— 只为自检能直调它验「半格也滚得动」（判据 `C1-B08`）；
        /// 生产调用点仍然只有 `Update` 一处，行为不变（⛔ 别把它当第二个生产入口去用）。</summary>
        public bool WheelAt(float px, float py, Vector2 sc)
        {
            var s = HitScroll(px, py);
            if (s == null) return false;
            float f = sc.y;
            if (!s.Vertical && Mathf.Abs(sc.x) >= Mathf.Abs(sc.y)) f = -sc.x;
            // 🔴 **2026-10-24（L1 · `C1-B08`）：这里原来还有第二道同款自造闸 `if (Mathf.Abs(f) < 1f) return false;`**
            //   —— 它与 `MenuScroll.Wheel` 那道**成对**，只删下游那道等于没改（这一道在上游先丢掉）。
            //   判据同 `MenuScroll.Wheel`：uGUI `ScrollRect.OnScroll` **没有阈值**，任何非零 delta 都位移；
            //   零 delta 在 UGUI 里也只影响 `m_Scrolling`（`data.IsScrolling()`），不产生位移 ⇒ 这里 return false。
            if (f == 0f) return false;
            s.Wheel(f);
            return true;
        }

        /// <summary>在画布像素点 `(px,py)` 上点一下（**按下与抬起同一处**的语义）。
        /// 返回**是不是真的点到了某个 `WindowButton`**（红线：点不到要能说出来，不许静默）。</summary>
        public bool ClickAt(float px, float py)
        {
            var b = HitButton(px, py);
            if (b == null) return false;
            b.Click();
            return true;
        }

        /// <summary>只做命中、不派发（自检量「这一点上是谁」时用）。</summary>
        public WindowButton ButtonAt(float px, float py) { return HitButton(px, py); }

        /// <summary>只做命中、不滚（同上）。</summary>
        public MenuScroll ScrollUnder(float px, float py) { return HitScroll(px, py); }

        /// <summary>一颗按钮算不算「可导航」—— **全类唯一判据**（`FindInDirection` 的候选集、
        /// `ButtonCountForTest`、`ButtonCountUnder` 三处都走它，别各写一份）。
        /// 两条：**不是吸收层**（`absorbOnly` —— 原版面板不是 `Selectable`，见 `MenuDraw.Absorb`）+
        /// **有命中区**（`HitQuad != null`，= 有 `ImageQuad` 且在激活链上）。</summary>
        static bool Navigable(WindowButton b) { return b != null && !b.absorbOnly && HitQuad(b) != null; }

        /// <summary>自检用：此刻**全场景**可导航的按钮数。
        /// 🔴 **2026-10-07（A77㉑⑤）就地订正（铁律 5）**：本行原来写「（= `FindInDirection` 的候选集大小）」——
        /// **与代码不符**：`FindInDirection` 遍历候选集时**把起点那一颗跳过去了**（`if (b == from …) continue;`）
        /// ⇒ 这个数 = 那个候选集 **+ 起点自己**（起点也可导航时）。
        /// ⚠️ 而且它是**全场景**计数（`FindObjectsByType`）—— 拿它当「场上只有 N 颗」的**前置断言**是**脆**的
        /// （别的宿主/别的窗只要漏关一颗就红，而红的原因与本段要断的事无关）。
        /// ⇒ 探针段一律用**子树**版本 `ButtonCountUnder`，这个数只当**上界 / 打印**（判据 → ㉑⑤）。</summary>
        public static int ButtonCountForTest
        {
            get
            {
                int n = 0;
                foreach (var b in AllButtons()) if (Navigable(b)) n++;
                return n;
            }
        }

        /// <summary>🆕 **某一棵子树里**可导航的按钮数（与 `ButtonCountForTest` **同一判据** = `Navigable`）。
        /// 为什么要它：全场景计数会被**别的窗**顶高 ⇒ 「本探针窗里只有 N 颗」这类前置断言必须按子树量；
        /// 收到子树之后它同时成了**鉴别器**（探针自己多一颗 / 少一颗命中区就红，而不是被别家的噪声掩盖）。</summary>
        public static int ButtonCountUnder(GameObject root)
        {
            if (root == null) return 0;
            int n = 0;
            var all = root.GetComponentsInChildren<WindowButton>(true);
            for (int i = 0; i < all.Length; i++) if (Navigable(all[i])) n++;
            return n;
        }

        // ------------------------------------------------------------ 🆕 悬停 / 拖拽 / 帧推（自检直调口）

        /// <summary>把指针挪到 `(px,py)` 上：**派发进/出悬停态**（原版 `IPointerEnter/Exit`）。
        /// 返回这一刻指针下的那一颗（没有就是 null）。批处理里 `Update` 不跑 ⇒ 这是唯一入口。</summary>
        public WindowButton HoverAt(float px, float py)
        {
            var h = HitButton(px, py);
            if (h == _hover) return h;
            if (_hover != null) _hover.Exit();
            _hover = h;
            if (_hover != null) _hover.Enter();
            return h;
        }

        /// <summary>自检用：此刻的悬停件（不重算）。</summary>
        public WindowButton HoveredForTest { get { return _hover; } }

        /// <summary>按下（自检直调；`Update` 里那一段的另一条入口）。
        /// 返回按到了哪一颗（决定抬起时算不算点中）。</summary>
        public WindowButton PressAt(float px, float py)
        {
            _pressed = true; _dragging = false;
            _pressPx = new Vector2(px, py);
            _down = HitButton(px, py);
            _dragItem = default(DragSource);
            _itemDragging = false;
            DragSource dsAt;
            if (TryGetDrag(_down, out dsAt)) { _dragItem = dsAt; _dragScroll = null; }   // 可拖件优先（⚠️ 同 `Update`：`ScrollGate` 的件在越阈值那一拍才按方向转交）
            else _dragScroll = HitScroll(px, py);
            Select(_down);          // 🆕 A49：与 `Update` 里那一路同一件事（原版鼠标按下即改选中），别少这一句
            if (_down != null) _down.Press();
            return _down;
        }

        /// <summary>按住移动（自检直调）。**越过 `DragThreshold` 才转成拖拽** —— 返回是不是在拖。
        /// ⚠️ 真的抬起由 `ReleaseAt` 收尾（它决定「这一下到底算点击还是算拖」）。</summary>
        public bool MoveTo(float px, float py)
        {
            if (!_pressed) return false;
            var p = new Vector2(px, py);
            // 🔴 **2026-11-04（`B141-W32` · 3-10）**：与 `Update` 那条路**逐字同一条**方向门（`IsScrollDragAngle`）——
            //   自检直调口必须与生产路同语义，否则「批处理绿 / 真机不对」。
            if (_dragItem.Button != null && _dragItem.ScrollGate && !_itemDragging
                && (p - _pressPx).magnitude > DragThreshold && IsScrollDragAngle(p - _pressPx))
            {
                var sc1 = HitScroll(_pressPx.x, _pressPx.y);   // 同 `Update` 那条路（= 原版那颗件的 `scrollRect`）
                if (sc1 != null) { _dragItem = default(DragSource); _dragScroll = sc1; _dragging = true; sc1.BeginDrag(AxisOf(sc1, _pressPx)); }
            }
            if (_dragItem.Button != null)
            {
                if (!_itemDragging && (p - _pressPx).magnitude > DragThreshold)
                {
                    _itemDragging = true;
                    _dragging = true;
                    if (_dragItem.OnDrag != null) _dragItem.OnDrag(p);
                }
                else if (_itemDragging && _dragItem.OnDrag != null)
                {
                    _dragItem.OnDrag(p);
                }
                return _itemDragging;
            }
            if (!_dragging && _dragScroll != null && (p - _pressPx).magnitude > DragThreshold)
            {
                _dragging = true;
                _dragScroll.BeginDrag(AxisOf(_dragScroll, _pressPx));
            }
            if (_dragging) _dragScroll.DragTo(AxisOf(_dragScroll, p));
            return _dragging;
        }

        /// <summary>抬起（自检直调）。**在拖拽中 ⇒ 只结束拖、不点按钮**（照原版：
        /// 越过阈值那一下已经被 ScrollRect 吃了，按钮的 `onClick` 不会再派发）。
        /// 返回这一下**有没有真的点中**。</summary>
        public bool ReleaseAt(float px, float py)
        {
            bool fired = false;
            if (_itemDragging)
            {
                // 🆕 2026-10-25：拖起来过 ⇒ 发 `onDrop`、**不派发点击**
                if (_dragItem.OnDrop != null) _dragItem.OnDrop(new Vector2(px, py));
            }
            else if (_dragging)
            {
                if (_dragScroll != null) _dragScroll.EndDrag();
            }
            else
            {
                var up = HitButton(px, py);
                fired = up != null && up == _down;
                if (fired) up.Click();
            }
            if (_down != null) _down.Release();
            _pressed = false; _down = null; _dragScroll = null;
            _dragItem = default(DragSource); _itemDragging = false;
            return fired;
        }

        /// <summary>推一帧惯性/回弹（自检直调；Play 里由 `Update` 每帧调）。
        /// 返回**有没有任何一个滚动区动过**。⚠️ `dt&lt;=0` 直接返回 false（照 UGUI 那条 `deltaTime > 0` 守卫）。</summary>
        public bool TickAt(float dt)
        {
            if (dt <= 0f) return false;
            bool moved = false;
            for (int i = _scrolls.Count - 1; i >= 0; i--)
            {
                var s = _scrolls[i];
                if (s == null || s.Owner == null) { _scrolls.RemoveAt(i); continue; }
                if (!s.Enabled) continue;                     // 🆕 原版 `ScrollRect.enabled = false` ⇒ 不推进惯性/回弹
                if (s.Tick(dt)) moved = true;
            }
            return moved;
        }

        // ============================================================ 输入闸（🆕 2026-10-17 · N8）
        //
        // 全屏黑场（`LoadingMenu`）与降级遮罩（`BlockingOverlay`）在屏上时，**指针**一条都不许吃。

        /// <summary>此刻**指针输入**要不要被吃掉 —— `HitButton` / `HitScroll` 两条命中口的第一句都问它，
        /// `ClickAt` / `WheelAt` / `ButtonAt` / `ScrollUnder` / `PressAt` / `ReleaseAt` / `HoverAt` 因此自动继承。
        ///
        /// <para>🔴 **判据（原版实读）**：黑图 `Panel` 的 `Image.m_RaycastTarget = 1`
        /// （场景 `bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/MonoBehaviour_1960.json:22`，prefab 同值）
        /// + `Game UI` 上的 `GraphicRaycaster`（`MonoBehaviour_2579.json`）⇒ **原版靠 uGUI 射线把整屏点击
        /// 吃在黑洞图上**。我们这条线不走 uGUI 射线（`HitButton` 自己扫 `WindowButton`）⇒ 必须显式问一句。
        /// 判据全文 → `资料/普查产出_1017/UI/R4_黑场挡点击诊断.md` §四。</para>
        ///
        /// <para>🔴 **为什么用 `activeInHierarchy`、⛔ 不用现成的 `LoadingMenu.IsShowing`（α > 0.001）**：
        /// 原版 `LoadingFade` 第一句就把 α 设成与目标**相反**那个值（`show=true` ⇒ α=0）再补间，
        /// 而**射线靶不乘 alpha**（`m_RaycastTarget` 与颜色无关、`m_RaycastPadding = 0`）
        /// ⇒ 原版的拦截区间 = **`Panel` active 的整段**。`IsShowing` 会漏掉**淡入起始**与**淡出末尾**两段
        /// （那两段 `Panel` 还在屏上、原版照样吃点击）⇒ 判别式只能是「`Panel` 在激活链上」。</para>
        ///
        /// <para>⚠️ **只拦指针**：`KeyCancel` / `KeySubmit` / `HandleTyping` / `ClickForTest` 一律不动 ——
        /// 原版 `WindowsManager__Update.c` 的 ESC 分支里**没有任何 loading / 遮挡门槛**
        /// （键盘不走 uGUI 射线），而 `ClickForTest` 是自检/工具直调口（不许被黑场挡掉）。🆕 **2026-10-28（`B93_E24`）**：**另一把闸 `_inputEnabled`（`InputEnabled`）才是连键盘一起停的那把** —— 这一位只挡指针、那一位停整个输入模块；⛔ **别把两者合并**（合并会让上面那句「只拦指针」变成假话，也会让黑场那条诊断误报）。</para>
        ///
        /// <para>⚠️ **批处理/编辑态也要判得对**：`ShellRuntime.Instance` **只在 `Awake` 里赋、批处理下恒 null**
        /// （判据 → `Editor/ShellScene.cs` 的 `LoadingMenu`）⇒ 取不到实例时退到 `LoadingMenu.Current`（`Build()` 里登记）。
        /// 两条都取不到 ⇒ **不挡**（与改前逐位相同）。</para></summary>
        public static bool InputBlocked
        {
            get
            {
                if (BlockingOverlay.IsBlocking) return true;         // 降级件也接上（改前零消费者）
                var rt = ShellRuntime.Instance;
                var loading = rt != null && rt.Loading != null ? rt.Loading : LoadingMenu.Current;
                if (loading == null) return false;
                // 🔴 **2026-11-01（`B115_W18` · `B-310`）：转圈件那条【不挡指针】**（原为 `if (loading.Controller.IsShowing) return true;`）。
                //   判据（我现读 `bundle_scenes_scenes_mainmenuwarpforge`）：`Holder`（`loadingIndicator` = GO 41）子树里**唯一**
                //   `m_RaycastTarget = 1` 的件是暗底 `Menu Dark Background`（`MonoBehaviour_2499.json`），而它 `m_IsActive = 0`
                //   （`GameObject/Menu Dark Background_478.json`）；骷髅/齿轮 `m_RaycastTarget = 0`（`MB_2446`/`MB_2501`）且坐在它下面 ⇒ 这条路上**没有射线靶**。
                return loading.Panel != null && loading.Panel.gameObject.activeInHierarchy;
            }
        }

        // ============================================================ 命中

        /// <summary>命中顺序：**渲染队列大的先**（画在上面的先吃），同队列再比 `z`（越小越靠前）；一颗钮的**命中区本身** = 子树里可射线件的**并集**（`HitBoxPx` → 类尾 `UnionOtherQuads`，2026-10-31 B106_W8）。
        /// **队列与 `z` 都相同 ⇒ 后兄弟优先**（判据见 <see cref="IsAboveInHierarchy"/>）。</summary>
        WindowButton HitButton(float px, float py)
        {
            if (InputBlocked || !_inputEnabled) return null;   // 🆕 N8：黑场/遮罩。🆕 2026-10-28（B93_E24）：`!_inputEnabled` = 原版 `eventSystem.enabled = false` ⇒ `EventSystem.Update()` 整段不跑 ⇒ 一整帧没有任何指针事件（`EventSystem.cs:472-531` · `StandaloneInputModule.cs:294-315`）。⚠️ 两条闸各判各的（前者只拦指针、后者连键盘），⛔ 别合并。
            WindowButton best = null;
            ImageQuad bestQuad = null;
            int bestQ = int.MinValue;
            float bestZ = float.MaxValue;
            foreach (var c in CollectHits(px, py))
            {
                // 🆕 2026-10-25（账 #230 · `CustomRaycaster.Raycast`）：**教程期的点击过滤**。
                //   原版 `CustomRaycaster.Raycast` = `base.Raycast(...)` 之后
                //   `RaycastFilter.FilterRaycastResults(resultAppendList)` —— 也就是**射线结果表在排序/取最上面之前**
                //   被 `RemoveAll` 剪掉（`cpp2il/.../CustomRaycaster.cs:7-11` · `RaycastFilter.cs:115-161`）。
                //   本函数就是那张「射线结果表」的等价物（`CollectHits` 的候选 → 下面按 队列/z/层级 取赢家）
                //   ⇒ 剪枝必须在**进 `take` 判据之前**：剪晚一步，被禁的件就会先赢下 `best`、再被跳过 = 什么都不响。
                //   ⚠️ 两个 GameObject 都传（按钮根 + 真正被射到的那颗 `ImageQuad`），理由 → `RaycastFilter.AllowsHit`。
                //   ⚠️ 表空 ⇒ `AllowsHit` 恒真（原版「空表 = 不过滤」），所以**非教程期这一句是零影响**。
                //   判据全文 → `资料/完全复刻/报告/E6_N10五条+未分类_第2轮.md` §③·3 请求 1。
                if (!RaycastFilter.AllowsHit(c.btn.gameObject, c.q.gameObject)) continue;
                var q = c.q; float z = q.transform.position.z;
                bool take;
                if (best == null) take = true;
                else if (q.RenderQueue != bestQ) take = q.RenderQueue > bestQ;
                else if (z < bestZ - ZTieEps) take = true;
                else if (z > bestZ + ZTieEps) take = false;
                else take = IsAboveInHierarchy(q.transform, bestQuad.transform);
                if (!take) continue;
                best = c.btn; bestQuad = q; bestQ = q.RenderQueue; bestZ = z;
            }
            return best;
        }

        /// <summary>`z` 差在这个量以内算**同一层**（`ImageQuad` 的 z 恒 0，只有少数件手写过 z）。</summary>
        const float ZTieEps = 1e-4f;

        /// <summary>同渲染队列、同 `z` 时的平局判据 —— **后兄弟优先**（= 原版 uGUI 射线在「渲染顺序相同」时的层级序）。
        ///
        /// <para>🔴 **判据（uGUI 的遍历序）**：`GraphicRaycaster.Raycast` 把命中的每一颗 `Graphic` 收进同一张表，
        /// 表里带 `depth`（同一画布内的绘制序，由 `Canvas` 按层级遍历赋：**父先子后、兄弟按 `m_Children` 顺序**），
        /// 最后按 `depth` 取**最上面**那一颗 ⇒ **后兄弟画在后、先吃到指针**。</para>
        ///
        /// <para>🔴 **我们为什么需要它（2026-10-22 · W62-D2 真机缺陷）**：本工程分层靠**渲染队列**，
        /// 而队列是逐件手写的常量 ⇒ 「同队列 + `z` 都是 0」在相邻件上很常见。原来平局会落到
        /// 「`FindObjectsByType` 的枚举顺序」= **谁先被扫到谁赢**，实测那就是**前兄弟**赢：
        /// 左栏导航 Shop(idx2)/Rewards(idx3) 两颗命中区在同一点上时 Shop 赢，
        /// 于是**点「奖励」的上沿命中「商店」**（`_tmp_view/click_log.txt:8604-8611`）。
        /// 改成层级序 = 与原版同一口径；配合 `MainMenuRuntime` 把命中区改成原版可射线件的并集
        /// （相邻只叠 2.615 px 而不是 16.4 px），那 2.6 px 的重叠带里赢家 = **Rewards（后兄弟）**。</para>
        ///
        /// <para>比较法：从**根向下**逐级比 `GetSiblingIndex()`（同一级下标相同 ⇒ 必然是同一个父 ⇒ 继续往下比）；
        /// 若一条链是另一条的前缀（祖先 vs 后代）⇒ **后代赢**（子件画在父件之后）。</para>
        /// <para>⛔ 别改成「比 `CollectHits` 的枚举顺序」或「比 `GetInstanceID()`」—— 那两者都不是渲染序。</para></summary>
        static bool IsAboveInHierarchy(Transform a, Transform b)
        {
            if (a == b) return false;
            if (a == null) return false;
            if (b == null) return true;
            var sa = new List<Transform>();
            for (var t = a; t != null; t = t.parent) sa.Add(t);
            var sb = new List<Transform>();
            for (var t = b; t != null; t = t.parent) sb.Add(t);
            int n = Mathf.Min(sa.Count, sb.Count);
            for (int k = 1; k <= n; k++)
            {
                int ia = sa[sa.Count - k].GetSiblingIndex();
                int ib = sb[sb.Count - k].GetSiblingIndex();
                if (ia != ib) return ia > ib;
            }
            return sa.Count > sb.Count;      // 前缀：后代在上
        }

        /// <summary>🆕 **2026-10-07（A77⑮④）：这一颗现在吃得到指针吗** —— 它所属的那扇窗（有的话）必须是 `Open`。
        ///
        /// <para>🔴 **判据（原版）**：被压到背景的窗**根本不在射线的最上面**。`GameWindow.ToBackground()`
        /// 只写状态、**不关物体**（`GameWindow__ToBackground.c` 全body = `*(undefined4*)(this+0x68) = 2;`
        /// —— 我们那份逐字同），而**新窗的 `Menu Dark Background` 是一颗整屏的射线靶**
        /// （全库 **88** 个 `BackgroundCloseButton`，**88/88 的宿主都带 `Image.m_RaycastTarget = 1`**，
        /// 其中 85 个节点就叫 `Menu Dark Background`；判据 → `资料/待办判据_1006.md` 的 A84② 那一段）
        /// ⇒ 底窗那一片的点击**永远落在上层的压暗层 / 面板上**，落不到底窗的按钮。</para>
        ///
        /// <para>🔴 **我们为什么非拦这一道**：本工程挑赢家是**按渲染队列**（`HitButton`），而队列是**逐窗**定的
        /// ⇒ 底窗某个内容档可能**高过**上层压暗层那一档 —— 实测例：`PlayerProfileWindow.QHit = 3155` ＞
        /// `PromptPopup.QShade = 3140`、＞ `DailyRewardPopup.QShade = 3002`。不拦 ⇒ **弹窗盖着全屏窗时，
        /// 点到的是下面那扇的钮**（2026-10-07 查出，属「既有行为、非某批引入」）。</para>
        ///
        /// <para>⚠️ **只管【指针】这一条路**：原版 `Selectable.s_Selectables` 是**全局表**、`ToBackground()` 不碰它
        /// ⇒ 方向键的候选集**仍然含底窗的钮**（`FindInDirection` 一个字没改 —— 见它那句「与原版同」）。</para>
        ///
        /// <para>⚠️ **只拦 `Background` 这一态、不拦 `Closed`**：`Closed` 的窗本来就 `SetActive(false)`
        /// （`GameWindow.Close`），它的钮早就进不了命中表；而「刚 `Create` 出来、还没 `OpenWindow`」的窗
        /// 也停在这个态上 —— 那种窗不该被这条规矩影响（判据是「**被压到背景**」，不是「没开着」）。</para></summary>
        static bool PointerReachable(WindowButton b)
        {
            var w = b.GetComponentInParent<GameWindow>(true);
            return w == null || w.CurrentState != WindowState.Background;   // 不属于任何窗（外壳顶栏 / 主菜单那棵树）⇒ 一直可点
        }

        static bool _saidBgSkip;

        /// <summary>这一点上**所有**候选命中区（未排序）。`HitButton`（挑赢家）与
        /// `HitLines`（点击记录里列候选）**共用这一份遍历** —— 两处各写一遍迟早不一致。</summary>
        static List<(WindowButton btn, ImageQuad q)> CollectHits(float px, float py)
        {
            var list = new List<(WindowButton, ImageQuad)>();
            // **事件时才扫描**（不是每帧）：`FindObjectsByType` 只在真有滚轮/按下/抬起时走一次。
            // 🔴 遍历与「哪一颗算命中区」**收口在 `AllButtons` / `HitQuad` / `HitBoxPx`** ——
            //    键盘导航（`FindInDirection`）用的是**同一份**；两处各写一遍 = 迟早不一致（CLAUDE.md §三）。
            var all = AllButtons();
            for (int i = 0; i < all.Length; i++)
            {
                // 🆕 A77⑮④：被压到背景的窗**不参与指针命中**（判据 → `PointerReachable`）
                if (!PointerReachable(all[i]))
                {
                    if (!_saidBgSkip)     // 只说一次（红线：不许静默失败 —— 但也不能每次点击刷屏）
                    {
                        _saidBgSkip = true;
                        Debug.Log("[Key] 指针命中跳过了**被压到背景**的窗里的按钮（`" + (all[i] != null ? all[i].name : "<null>")
                                  + "` 等）—— 原版那一刻它们被上层的整屏压暗层盖住（见 `PointerReachable` 的判据）。"
                                  + "这项**只影响指针**：方向键的候选集照原版仍是全局的。");
                    }
                    continue;
                }
                Vector2 c, half; ImageQuad q;
                if (YieldToHostSkip(all[i]) || !HitBoxPx(all[i], out c, out half, out q)) continue;   // B102_HOVER：归别家派发的件直接剪掉（见类尾让位表）
                if (!QuadContainsPx(q, c, half, px, py)) continue;         // 点判据（**读 `transform.rotation`**）→ 类尾 `QuadContainsPx`
                // ↑ 原来是 `Mathf.Abs(px-c.x) > half.x` / `Mathf.Abs(py-c.y) > half.y` 两句；θ == 0 时 `QuadContainsPx` 走**同一条直路**、逐位不变（2026-11-02 `B116_W14`）
                list.Add((all[i], q));
            }
            return list;
        }

        /// <summary>命中的滚动区 = **后登记的优先**（后开的窗盖在前面的窗上）；
        /// **已经切走 / 关掉的页里的区跳过**（页签切换是 `SetActive`，那些区还留在表里）；
        /// 🆕 **宿主已经销毁的条目直接删掉**（原来只判 `!= null` ⇒ Unity 的假 null 让它**判不出**，
        /// 死条目照样能被滚轮命中）。判据 → `项目任务.md` §〇 A ②。
        /// 🆕 **2026-10-11（A167）**：`Viewport` 是**设计 px**、`px/py` 是**指针那一帧** ⇒ 比之前先把视口
        /// 换算到指针那一帧（`DesignToPtrPx`，判据见它）。**改坏法**：不换算 ⇒ 开关开着的窗里视口的
        /// 命中范围比画出来的小 `1/M`（1.2 倍窗 ⇒ 边缘 17% 只是「滚不动」，**静默**）。
        /// <para>🔴 **2026-10-18（A990②）就地订正（铁律 5）**：本行原来写「`px/py` 是**世界 px**」——
        /// 换帧之后**两侧同一帧**，本函数**一个字都没改**；非 16:9 下原来**两层**错（除 `M` 只治了缩放那一层，
        /// 宽高比那一层还在：4:3 下滚动区的命中范围围着画布中心**胀 1/0.75 = 1.33 倍** ⇒ 相邻那一列上滚轮
        /// 也会滚这一区），今天两层都闭合 ✔。</para></summary>
        MenuScroll HitScroll(float px, float py)
        {
            if (InputBlocked || !_inputEnabled) return null;   // 🆕 N8：黑场/遮罩期间滚轮落到空处。🆕 2026-10-28（B93_E24）：输入层停用时同样落空（原版 `EventSystem.Update()` 不跑 ⇒ `ProcessMouseEvent` 的滚轮支路整段不跑，`StandaloneInputModule.cs:306`）。
            for (int i = _scrolls.Count - 1; i >= 0; i--)
            {
                var s = _scrolls[i];
                if (s == null || s.Owner == null) { _scrolls.RemoveAt(i); continue; }   // 死的 ⇒ 删
                if (!s.Owner.activeInHierarchy) continue;                                // 关着的 ⇒ 跳过（还会回来）
                if (!s.Enabled) continue;                                                // 🆕 原版 `ScrollRect.enabled = false` ⇒ 不吃指针
                var v = DesignToPtrPx(s.Viewport, ScrollScale(s));
                if (px >= v.x1 && px <= v.x2
                    && py >= v.y1 && py <= v.y2) return s;
            }
            return null;
        }

        // ============================================================ 🆕 2026-10-28（B93_E24）：输入层停用时的状态清理
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂）。
        //
        // 判据 = 原版 `eventSystem.enabled = false` 的第二步：
        //   `EventSystem.OnDisable`（`EventSystem.cs:429-444`）→ `DeactivateModule()` → `ClearSelection()`，
        //   而 `PointerInputModule.ClearSelection`（`PointerInputModule.cs:394-406`）干三件事：
        //   ① 对每个 pointer 调 `HandlePointerExitAndEnter(pointer, null)` ⇒ **对正在悬停的件派 `OnPointerExit`**
        //   ② `m_PointerData.Clear()` ⇒ **指针缓存清空**（停用前按住的拖拽，恢复后**不会接上**）
        //   ③ `SetSelectedGameObject(null)` ⇒ **选中被清掉**
        // ⚠️ 与 `InputBlocked`（黑场）**无关**：那条闸不碰任何状态，恢复后一切照旧 —— 这里清状态是**另一件事**。
        // ⚠️ **不清** `_lastPx` / `_haveLastPx`：原版恢复后**有一帧完全不吃输入**（`EventSystem.cs:514` 的 `changedModule` 那一跳），
        //   我们没有帧节流口 ⇒ 留着这一对更接近那个形状（精确对齐未做，见 `报告/B93_E24.md`）。
        // 🔴 **不清** `_editing` / `_typed` / `_buf`：原版那一步是 `ClearSelection` 顺带把 `InputField` 反选掉
        //   （`OnDeselect` → `DeactivateInputField`），而本类的文本框链**没有「反选」这个入口**
        //   （`EndText(true)` 会**提交**、`EndText(false)` 会**取消**，两者都不是「失焦」）⇒ 归入「没查清」，不在本批自造。
        static void ClearInputState()
        {
            var pl = _inst != null ? _inst : Object.FindFirstObjectByType<PointerLayer>();   // ⛔ **只找、绝不新建**（`Instance` 会惰性造一台 + `DontDestroyOnLoad`，在编辑器/批处理里会抛 —— 见 `Instance` 的 doc 那段病史）
            if (pl == null) { Debug.Log("[Key] 输入层停用时**没有 PointerLayer 实例** ⇒ 悬停/按下/选中这一组状态无从清理（批处理/编辑态的正常情形；Play 里出现 = 这一位在输入层建起来之前就被关了）"); return; }
            if (pl._hover != null) { pl._hover.Exit(); pl._hover = null; }   // ① = `HandlePointerExitAndEnter(pointer, null)`
            pl._pressed = false; pl._down = null;                            // ② = `m_PointerData.Clear()`（含「按住中」那一档）
            pl._dragScroll = null; pl._dragItem = default(DragSource);
            pl._itemDragging = false; pl._dragging = false;
            pl.Select(null);                                                 // ③ = `SetSelectedGameObject(null)`（顺带退掉选中视觉）
        }

        // ============================================================ B102_HOVER（2026-10-30）：**自派发件的让位表**
        // 判据 = 原版只有一个 `EventSystem`（UGUI）⇒ 同一颗按钮的悬停 / 按下 / 点击**只有一条派发链**。
        // 本工程有**两份**派发：本类（`HoverAt` / `PressAt` / `HitButton`）与 `Deck/DeckRuntime` 自己那一套
        // （`UpdateButtonHover` / `UpdateButtonPress` / `HandleButtons`；为什么那边自己写，见 `DeckRuntime.Build()`
        // 末尾那三条 —— 本窗的指针语义带模态状态，本类无状态表达不了）。
        // 两边都打到**同一批 `WindowButton`** 时：
        //   ① `Enter` / `Exit` 有 `Hovered` 守卫 ⇒ 同向**幂等**，不会各换一次图；
        //   ② 但两条链的**命中判据不同**（本类 = quad 矩形、那边 = `_btns` 区域表）⇒ 边界上能**同时点亮两颗**；
        //   ③ 那边 `HandleButtons` 自己按 `ClickCueById` 播 cue，而本类 `Click()` 的 `PlayClickSound()`
        //      排在**空的 `onClick` 之前**（`WindowButton.Click`：`PlayClickSound(); if (onClick != null) …`）
        //      ⇒ 点一下**响两声**（`DeckRuntime.cs:1417` 那句「`Click()` 的 `onClick` 是空、空转」**只对了一半**）；
        //   ④ 本类没有模态 / 抽屉状态 ⇒ 那边挡住的时候本类照样点亮（`PointerReachable` 只管「被压到背景的窗」）。
        // ⇒ 那边建钮时调 `YieldToHost(wb)` 登记，本类**不派发**这些件（`CollectHits` 里直接剪掉）。
        // ⚠️ **只剪「那边自己会派发」的那几颗**（`DeckRuntime.Hover` / `HoverTint` 建的）；
        //    顶栏那 4 颗（设置 / 信箱 / 头像 / 挑战）**仍然靠本类派发**，⛔ 别一起剪。
        // ⚠️ **键盘导航那一半没剪**（`Navigable` / `FindInDirection` 仍会选到这些件）—— 那是**另一件事**
        //    （选中态视觉 + 回车派发），本批只治「同一颗被两条**指针**链各派发一次」。
        static readonly HashSet<WindowButton> _yieldToHost = new HashSet<WindowButton>();

        /// <summary>登记「这颗件的指针派发归**别家**（`DeckRuntime`）」—— 本类此后不对它做悬停 / 按下 / 点击。
        /// ⚠️ 登记表是 **static**：`PointerLayer` 实例可能晚建（原版 `WindowsManager.EnsureHost` 才建，
        ///    见 `Instance` 那段病史）⇒ 实例**建之前**登记的那些不能丢。
        /// 死条目在每次登记时顺手清（口径同 `PruneScrolls`：宿主重建会销毁旧钮）。</summary>
        public static void YieldToHost(WindowButton b)
        {
            if (b == null) return;                                            // 没有钮 ⇒ 无从让位（`DeckRuntime.Hover` 的 `q == null` 那一支已经早退）
            if (_yieldToHost.Count > 0) _yieldToHost.RemoveWhere(x => x == null);
            _yieldToHost.Add(b);
        }

        /// <summary>自检用：清空让位表 —— A2 灭自证专用（清掉以后本类**应当又能**命中那些钮，
        /// 清不掉说明这些钮本来就不在本类的命中范围里 ⇒ 那 A1 是**空转绿**，不是修好了）。</summary>
        public static void ClearYieldToHostForTest() { _yieldToHost.Clear(); }

        /// <summary>自检用：现在登记了几颗（⛔ 不重算、只读数）。</summary>
        public static int YieldToHostCountForTest { get { return _yieldToHost.Count; } }

        /// <summary>这颗件是不是「归别家派发」—— 命中表在这一句上剪枝（唯一出口，⛔ 别在别处再判一次）。</summary>
        static bool YieldToHostSkip(WindowButton b) { return _yieldToHost.Count > 0 && b != null && _yieldToHost.Contains(b); }

        // ============================================================ B106_W8（2026-10-31）：命中区 = 【可射线件的并集】
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂）。
        //
        // 🔴 **判据（原版，不是我们挑的）**：一颗钮的「可点区域」= 它子树里**每一颗**可射线件各按
        //   **自己的** `m_RaycastPadding` 修正之后**取并集** —— ⛔ 不是 `m_TargetGraphic` 那一处
        //   （出处 = `Shell/MenuDraw.cs` 的 `Union(...)` doc；三条反例与四关判据 →
        //     `资料/普查产出_第四会话/普查_全仓命中区与关闭键族.md` §〇-1）。
        //   本类原来只认**一颗** quad（`HitQuad`：self-first）⇒ 钮子树里另有一颗可射线件时，
        //   那一块**点了没反应**（静默；与 A26「裸节点点不动」同族）。
        //
        // ⚠️ **两处「我们与 uGUI 的差」必须说清（铁律 3/5·c）**：
        //   ① 「哪一颗算可射线件」—— 原版判 `Graphic.m_RaycastTarget`，**我们这棵树没有这个位**
        //      ⇒ 等价物取「子树里**所有在激活链上的** `ImageQuad`」。今天安全：原版 `m_RaycastTarget = 0`
        //      的可见件我们**根本没有**单独建 quad（`MenuDraw.Rect/Text` 建的是「画的那一块」，
        //      而「另建透明命中区」那一族 `MenuDraw.Hit` 本来就是**一颗 quad 一颗钮**）。
        //      🔶 自己设计（非原版）：「可射线件」的判定 = 子树里所有在激活链上的 `ImageQuad` —— 原版判
        //      `m_RaycastTarget`，我们这棵树没有这个位、且四类命中区的建法逐条核过（上面那一句）· 判据缺这一位而不是缺值
        //      · 调度台 2026-10-31 裁定
        //      改坏法：哪天给某颗「纯装饰」件建了 quad，它就会被并进命中区 —— ⚠️ **本批没有断言钉这一档**
        //      （要一个「装饰件」夹具；如实记在 `报告/B106_W8.md` 的「没覆盖」里，⛔ 别以为 `B106_W8_Assert` 管到了）。
        //   ② 「`m_RaycastPadding` 在哪」—— 我们的 pad 是**建的时候就烘进 quad 尺寸**了的
        //      （`MenuDraw.Hit` → `PaddedClip`/`PaddedHitRect` → `MakeHitQuad`；`Shell/DeckInfoPopup.cs` 的
        //      `WarlordPad` 同）。唯一**不烘尺寸**的一族 = `RegisterHitRect` 登记表（出厂态只有顶栏那 4 颗）
        //      ⇒ 它仍在 `ApplyHitRectOverride` 里、只作用于**主件**（登记表逐钮记的就是「这颗钮最终那一块」）
        //      ⇒ 并集**不再二次叠 pad**。⛔ 别在别处再写一份 `±pad` 算式（唯一一份 = `MenuDraw.PaddedRect`）。
        //
        // ⚠️ **性能**：命中检测在**指针移动路径**上（`Update → HoverAt`，指针一动就跑一次全表）
        //   ⇒ 子树扫描**必须缓存**，⛔ 别每帧 `GetComponentsInChildren`。缓存失效判据 = `Transform.hierarchyCount`
        //   （子树节点数；加/删子件会变，**O(子树) 的廉价判据**，远轻于一次 `GetComponentsInChildren` 的数组分配 + 组件查找）。
        //   单个 quad 的**激活态**每次现判（`activeInHierarchy`，它变化不改节点数）。
        //   ⚠️ 已知边界：**只加一个 `ImageQuad` 组件、不加节点**这种结构变化检测不到（今天没有这条路径）；
        //   真出现时调 `InvalidateHitUnion(b)`。

        struct QuadSet { public ImageQuad[] Quads; public int Sig; }
        static readonly Dictionary<WindowButton, QuadSet> _quadSets = new Dictionary<WindowButton, QuadSet>();
        static int _quadSetPruneAt = 256;

        /// <summary>清掉已销毁的钮的缓存条目（口径同 `PruneScrolls`：宿主重建会销毁旧钮）。</summary>
        static void PruneQuadSets()
        {
            var dead = new List<WindowButton>();
            foreach (var kv in _quadSets) if (kv.Key == null) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) _quadSets.Remove(dead[i]);
            _quadSetPruneAt = Mathf.Max(256, _quadSets.Count * 2);
        }

        /// <summary>本钮子树里的**全部** `ImageQuad`（含停用的；**缓存**，`GetComponentsInChildren` 只在结构变时跑）。</summary>
        static ImageQuad[] QuadsOf(WindowButton b)
        {
            int sig = b.transform.hierarchyCount;
            QuadSet set;
            if (_quadSets.TryGetValue(b, out set) && set.Sig == sig) return set.Quads;
            if (_quadSets.Count >= _quadSetPruneAt) PruneQuadSets();
            var qs = b.GetComponentsInChildren<ImageQuad>(true);
            _quadSets[b] = new QuadSet { Quads = qs, Sig = sig };
            return qs;
        }

        /// <summary>自检 / 接线用：扔掉某一颗钮的并集缓存（结构变了但 `hierarchyCount` 没变的那种情况才需要；
        /// 常规增删节点**不用调**）。`b == null` ⇒ 全清。</summary>
        public static void InvalidateHitUnion(WindowButton b)
        {
            if (b == null) _quadSets.Clear();
            else _quadSets.Remove(b);
        }

        /// <summary>自检用：现在缓存了几颗钮的并集（⛔ 不重算、只读数 —— 「只增不减」那颗雷靠它对账）。</summary>
        public static int HitUnionCacheCountForTest { get { return _quadSets.Count; } }

        /// <summary>一颗 quad 的命中区（画布 px、**y 向下**）—— 🔴 **全类唯一一份算式**（A167 父链缩放 × A990② 宽高比）。
        /// 口径与原来内联在 `HitBoxPx` 里的那四句**逐字相同**（来历 → 那里那一整段注释，⛔ 别再抄一份）。
        /// 返回 `false` = 这颗今天不进命中表（假 null / 不在激活链上）。⚠️ 它给的是**局部半宽半高**（未旋转），旋转件的**点**判据 = 类尾 `QuadContainsPx`（2026-11-02 `B116_W14`）。</summary>
        static bool QuadBoxPx(ImageQuad q, out Vector2 center, out Vector2 half)
        {
            center = Vector2.zero; half = Vector2.zero;
            if (q == null || !q.gameObject.activeInHierarchy) return false;
            var ls = q.transform.lossyScale;
            float k = LayoutSpace.DesignPxH / LayoutSpace.DesignHeight;
            center = LayoutSpace.ToDesignPixel(q.transform.position);
            half = new Vector2(q.WorldW * ScaleAbs(ls.x) * LayoutSpace.PxPerWorldX * 0.5f,
                               q.WorldH * ScaleAbs(ls.y) * k * 0.5f);
            return true;
        }

        /// <summary>把「本钮子树里**其它**可射线件」并进 `center/half`（外接盒；**只扩不缩**）。
        /// `primary` = `HitQuad(b)`（已经算过、且**已按 `RegisterHitRect` 登记表**换过）—— 这里**跳过它**：
        /// 否则登记表那次换算会被它自己**未换算**的那一块并回来（顶栏那 4 颗 pad 全是负的、今天看不出，
        /// 但语义会错，且将来出现正 pad 就真错）。
        /// 单 quad（出厂态绝大多数钮）⇒ **早退、逐位不变**（⛔ 别把它写成「先重算再写回」——多一次浮点往返）。</summary>
        static void UnionOtherQuads(WindowButton b, ImageQuad primary, ref Vector2 center, ref Vector2 half)
        {
            var qs = QuadsOf(b);
            if (qs == null || qs.Length <= 1) return;
            float x1 = center.x - half.x, x2 = center.x + half.x;
            float y1 = center.y - half.y, y2 = center.y + half.y;
            bool grew = false;
            for (int i = 0; i < qs.Length; i++)
            {
                var q = qs[i];
                if (q == null || q == primary) continue;
                Vector2 c, h;
                if (!QuadBoxPx(q, out c, out h)) continue;      // 停用的件不进并集（原版：不在激活链上就不吃射线）
                if (c.x - h.x < x1) { x1 = c.x - h.x; grew = true; }
                if (c.x + h.x > x2) { x2 = c.x + h.x; grew = true; }
                if (c.y - h.y < y1) { y1 = c.y - h.y; grew = true; }
                if (c.y + h.y > y2) { y2 = c.y + h.y; grew = true; }
            }
            if (!grew) return;                                   // 别的件全落在本块里 ⇒ 逐位不变（不改写 center/half）
            center = new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            half = new Vector2((x2 - x1) * 0.5f, (y2 - y1) * 0.5f);
        }

        // ============================================================ B106_W79（2026-10-31）：这一点上【所有】候选命中区（只读口）
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂）。
        //
        // 🔴 **为什么要有它**：`Editor/B103F4_Assert.cs` 的 `ClickByQuad` 只报「中心命中的那颗 ≠ 期望那颗」，
        //   **不说是谁赢了** ⇒ 同一像素上叠着两颗 `InfoHit`（其中一颗属于陈旧的 `ShopTabPage`、宿主窗已销毁）时，
        //   日志只剩「引用不等」四个字，查不下去（`shop.log:131964` 就是这种局面，见 `报告/B106_D5.md` §三）。
        //
        // ⚠️ **一跳转发、⛔ 不加工**（同 A964 那三个口 `AllButtonsForTest` / `HitBoxPxForTest` / … 的纪律）：
        //   返回的就是 `HitButton` 挑赢家之前吃到的那张表（`CollectHits`）—— 已经过
        //   `PointerReachable`（被压到背景的窗剪掉）与 `YieldToHostSkip`（归别家派发的件剪掉），
        //   但**没有**过 `RaycastFilter.AllowsHit`（那是 `HitButton` 里逐颗判的教程期过滤）
        //   ⇒ 这里列出来的 ⊇ 真正参与挑赢家的集合；⛔ 别拿它当「这个像素只点得到这些」。
        // ⚠️ **顺序 = `AllButtons()` 的枚举序**（未排序、**不是**渲染序）⇒ ⛔ 别拿它当层级/队列判据，
        //   要判「谁赢了」仍然只能问 `ButtonAt`。
        /// <summary>自检用：画布像素点 `(px,py)` 上**所有**候选命中区（未排序；口径见上面那段）。
        /// 与 `ButtonAt` 走**同一份**遍历，只是把整张表交出来而不是只交赢家。</summary>
        public static List<WindowButton> ButtonsAtForTest(float px, float py)
        {
            var hits = CollectHits(px, py);
            var list = new List<WindowButton>(hits.Count);
            for (int i = 0; i < hits.Count; i++) list.Add(hits[i].btn);
            return list;
        }

        // ============================================================ B116_W14（2026-11-02）：点判据要**读旋转**
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂）。
        //
        // 🔴 **判据**：原版命中的是 uGUI 的 `Graphic.Raycast` → `RectTransformUtility.RectangleContainsScreenPoint`
        //   ⇒ 把屏幕点**逆变换进该件的局部空间**再与矩形比，**不是**取它的轴对齐外接盒（AABB）。
        //   原版 `RectangleContainsScreenPoint` 的方法体**没导出**（`d:/2/tools/decomp_full/` 里没有 `UnityEngine.UI`
        //   那一份），但**同一个二进制里有它的同语义消费者**可以取证：
        //   `UnityEngine.UI.Extensions.RaycastMask__IsRaycastLocationValid.c:67-68` 先调
        //   `RectTransformUtility.ScreenPointToLocalPointInRectangle(...)` 拿到**局部点**，`:69-78` 再拿
        //   `rect`+`pivot` 把它换算成局部矩形坐标去比 ⇒ 「局部空间判据」这一条是**实读**出来的，不是推断。
        //   ⇒ 本函数的判据 = **uGUI 标准语义 + 同二进制的同语义消费者**（⛔ 不是逐字照抄某个方法体）。
        //
        // 🔴 **我们原来错在哪（静默、两个方向都错）**：`QuadBoxPx` 只读 `lossyScale`，**一次都没读
        //   `transform.rotation`** ⇒ 旋转件（今天只有草拟窗两张卡背 `Shell/DraftModeWindow.cs:3077/:3084`）
        //   画出来是**转的**、命中区却是**未旋转**的那一块 ⇒ 四个角上各差一块：
        //   「角上点得中」= **假命中**（把非命中区算成命中）·「边上点不中」= **假不命中**。两者都零报错。
        //   ⚠️ 今天那两件是**纯展示**（不可点）⇒ 生产上零可观测；但「画得出来就得点得到」是原版口径。
        //
        // 🔑 **帧**：`center`/`half` 是**设计 px、y 向下**（`QuadBoxPx` 的产出，已含父链缩放 + 宽高比换算）。
        //   旋转角在**世界帧**里定义，而设计 px 的 x/y 斜率**可以不等**（非 16:9：x = `PxPerWorldX`、
        //   y = `DesignPxH/DesignHeight`）⇒ ⛔ **别**把这个角度直接套在设计 px 的偏移上（非 16:9 会把矩形判歪）。
        //   所以旋转分支走：设计 px → 世界（`ToDesignPixel` 的逆）→ 投到 quad 自己的两根轴上 → 比。
        //   ⚠️ 16:9 下两种做法等价（两个斜率都是 108）。
        //
        // 🔴 **零旋转逐位不变**：`rotation` 是单位时走**原来那两句 `Mathf.Abs` 的直路** —— ⛔ 不是「算式在 θ=0
        //   时等价」：世界往返会引入 1 ulp 级差异，边界点（`|dx| == half.x`）上能翻转。
        //   ⇒ 出厂态那几百颗钮**一个字节的判定都不变**。
        //
        // ⚠️ **与「并集 / 登记表」的交界**：`UnionOtherQuads` / `ApplyHitRectOverride` 产出的 `center`/`half`
        //   是**未旋转帧**的外接盒。今天「主件带旋转」与它们**零交集**（登记表只服务顶栏那 4 颗；并集只在
        //   子树里有多颗可射线件时生效，而两件旋转卡背都是**单 quad** 子树）⇒ 这里**不另立一套语义**；
        //   真出现那种组合先回源判原版（外接盒本来就是我们的近似，不是原版做法）。
        /// <summary>画布像素点 `(px,py)`（**y 向下**）落不落在这颗 quad 的命中矩形里 —— **含 `transform.rotation`**
        /// （判据与来历 → 上面那一整段）。<paramref name="q"/> 为空 ⇒ 退成轴对齐判据。</summary>
        static bool QuadContainsPx(ImageQuad q, Vector2 center, Vector2 half, float px, float py)
        {
            Vector3 ax = Vector3.right, ay = Vector3.up;
            if (q != null)
            {
                var rot = q.transform.rotation;      // **世界**旋转（父链已含）；与 `lossyScale` 同一帧
                ax = rot * Vector3.right;
                ay = rot * Vector3.up;
            }
            // θ == 0（出厂态：除那两件卡背以外的**全部**钮）⇒ 原来那两句，**逐位不变**
            if (Mathf.Abs(ax.x - 1f) <= 1e-6f && Mathf.Abs(ax.y) <= 1e-6f && Mathf.Abs(ax.z) <= 1e-6f
             && Mathf.Abs(ay.x) <= 1e-6f && Mathf.Abs(ay.y - 1f) <= 1e-6f && Mathf.Abs(ay.z) <= 1e-6f)
                return Mathf.Abs(px - center.x) <= half.x && Mathf.Abs(py - center.y) <= half.y;

            float kx = LayoutSpace.PxPerWorldX;                        // x 斜率（非 16:9 ≠ 108）
            float ky = LayoutSpace.DesignPxH / LayoutSpace.DesignHeight;   // y 斜率（恒 108）
            float dx = (px - center.x) / kx;                            // 设计 px → 世界（x）
            float dy = (center.y - py) / ky;                            // 设计 px → 世界（y 向上）= `ToDesignPixel` 的逆
            float lx = dx * ax.x + dy * ax.y;                           // 投到 quad 自己的局部 +x
            float ly = dx * ay.x + dy * ay.y;                           // 投到 quad 自己的局部 +y
            return Mathf.Abs(lx) <= half.x / kx && Mathf.Abs(ly) <= half.y / ky;
        }

        /// <summary>🆕 **2026-11-03（`B121-COLL-01`）**：整段插入（**允许 `\n`**）—— 只服务 Ctrl+V 粘贴
        /// （追加在类尾，本文件 38 条账按行号引用，别插进既有成员之间）。
        /// <para>判据（原版）：`Import Deck Popup.prefab ▸ … ▸ Text` 是 `TMP_InputField`，
        /// `m_LineType = 1`（`MultiLineSubmit`）· `m_CharacterLimit = 0`（无限）—— 玩家靠平台粘贴喂一整串
        /// base64（调用侧 `ImportDeckPopup` 的 `BeginText(_text, 4096, …)` 给的是 4096 上限）。</para>
        /// <para>⚠️ **`TypeChar` 仍然拒控制字符**（那条不动）：`HandleTyping` 里回车已经被判成「提交」，
        /// 若 `\n` 也进 `TypeChar`，两条路会互相打架 ⇒ **换行只从粘贴这条口进来**。</para>
        /// <para>⚠️ 超长按 `_maxLen` 截断（与原版 `m_CharacterLimit` 同义：截断、不报错）。</para></summary>
        public void InsertText(string s)
        {
            if (!_editing || string.IsNullOrEmpty(s)) return;
            for (int i = 0; i < s.Length && _buf.Length < _maxLen; i++)
            {
                char c = s[i];
                if (c == '\r') continue;                        // CRLF → LF（Windows 剪贴板）
                if (char.IsControl(c) && c != '\n') continue;   // 其它控制字符照旧丢
                _buf += c;
            }
            if (_onChangedText != null) _onChangedText(_buf);
        }

        // 🆕 2026-11-04（`B141-W32` · 条目 3-10）追加在**类尾**（⛔ 别插进成员之间 —— 本文件被账按 `文件:行号` 引用）。
        /// <summary>原版可拖件的**方向门**：这一次拖拽该不该**让给滚动区**（竖向拖 = 滚列表，⛔ 不拖格）。
        ///
        /// <para>判据 = `d:/2/tools/decomp_full/DragAndDropItem__OnBeginDrag.c:32-38` 逐行实读：
        /// `f = |atan2(eventData.delta.y, eventData.delta.x)|`（`FUN_180486da0` = `Mathf.Atan2`）→ `× 57.29578`（Rad2Deg，
        /// `DAT_1834b2e98` 现读）→ `& 0x7FFFFFFF`（= 取绝对值，`DAT_1834b2e60`）→
        /// **`if (f &lt; 30 || 150 &lt; f)` 才拖格**（`DAT_1834b3168 = 30` · `DAT_1834b2d90 = 150`，两个常量都用
        /// `工具/read_literal.py` 现读）；**否则那一支把 `BeginDrag` 转交 `ScrollRect`**（同文件 `:38`，
        /// 虚槽 `0x3f8` = `ScrollRect.OnBeginDrag`），并在 `OnDrag` 里同样转发（`__OnDrag.c:14-20`）。
        /// ⚠️ 与 `SupportMethods__IsScrollDragThreshold`（60°~120°，另一条**行拖**用的窄带）**不是同一个门**，
        /// ⛔ 别把两条合并（那会把 30°~60°、120°~150° 这四段的方向判错）。</para>
        /// <para>⚠️ 我们传的是**按下至今的累计位移**（原版是 `eventData.delta` = 越阈值那一帧的帧位移）；
        /// 方向语义相同、噪声更小（帧位移只有 ~5px 时角度抖）。如实记。</para>
        /// ✅ 已复刻（2026-11-04 · B141/W32 · `DragAndDropItem__OnBeginDrag.c:32-38`；回归断言 `B141_W32_Assert` §D）</summary>
        public static bool IsScrollDragAngle(Vector2 delta)
        {
            if (delta.sqrMagnitude <= 0f) return false;
            float ang = Mathf.Abs(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            return ang >= 30f && ang <= 150f;
        }
    }
}
