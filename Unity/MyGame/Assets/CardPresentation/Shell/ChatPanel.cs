// ChatPanel.cs — 多人界面那一批 第 4 件之二：**聊天窗**（原版 `ChatPanel`，类 `ChatPanel : GameWindowWithTabs`）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/聊天窗与挑战弹窗.md` —— §A 是 `ChatPanel` 的**层 × 参数**表（35 个 RT）·
// §A·2 是**运行期才存在**的那两棵树（`Chat Tab` / `ChatMessageRow`，在**另一个 bundle**
// `bundle_mainmenualwaysloaded_assets_all`）· §C·2 是布局组的参数与布局后位 · §D 是反编译侧的入口/调用/监听。
//
// ---- 🔴 五条判据（读原始 JSON 定的）----
// ① **窗口属性**（`ChatPanel` 组件 pid `1773913423464410674`）：`type = 1`(**Popup**) ·
//    `windowsPlacement = 5`(**Canvas**) · `closeOnESC = 1` · `updateNavPanel = 0` · `extraScaleSmallScreen = 1`。
//    ⚠️ **它是 Popup 不是 Fullscreen**（与社交窗相反）—— 开会把当前主窗压到背景。
// ② 🔴 **聊天消息行【原版有模板】**：`bundle_mainmenualwaysloaded_assets_all/GameObject/ChatMessageRow.json`
//    （根 RT `7760131448890879999`，组件 `ChatMessageUI`）。
//    ⚠️ 这条**推翻了**正本 `阶段二_多人界面_原版规格.md:277` 原来那句「聊天消息行全档查不到 ⇒ 要我们自己造」——
//    那句已就地订正（铁律 5）。**别自己造行**。
// ③ **页签是运行期生成的**（`TabButtons.tabButtonPrefab` = 那个 act F 的 `Orange Tab Toggle` 自己）：
//    `TabbedWindowComponents.tabPrefab` 跨文件指向 `bundle_mainmenualwaysloaded_assets_all` 的 `Chat Tab`；
//    `tabHolder` = `Chat/Tabs`（**无任何组件的空叶子**）。
//    🔴 频道枚举 = **`ChatRoom { Global = 0, Alliance = 1 }`**（只有两个值）。
//    原版按 `ChatGlobalManager.subscribedChannels`（服务器）建页签 ⇒ **本地一个频道都订阅不到**。
//    ⇒ **这是我们挑的**：按枚举把两个频道页签都建出来（否则整扇窗是空的、玩家以为坏了），
//      并在下面出声说明。⚠️ 视觉顺序 = 创建顺序（`m_ReverseArrangement=1` + `AddTabButton` 的
//      `SetSiblingIndex(0)`）⇒ **Global 在上、Alliance 在下**。
// ④ **`Enter Text` 的序列化高是 0，真实高 66.53**（`ContentSizeFitter` VerticalFit=PreferredSize 跑出来的）
//    ⇒ 用它和它两个孩子的**运行期**矩形（§A·1 第 71–77 行），别用序列化那份 0。
// ⑤ **`Player Options Panel` 出厂 act F**（点消息行上那个头像才亮）；5 个钮全要服务器。
//
// ---- 用户口径（2026-09-26）----
// 「**网络聊天功能暂时不做**，但**界面照建、数据留空态**」⇒ 输入框真能打字、发送键**本地回显**（见文件尾 `ChatSend`）；
// 真正的收发消息**没有**（没有服务器，也没有 `ChatGlobalManager` 的对等物）—— 2026-10-30（`B102_CHAT`）就地订正上一句。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `ChatPanel`。</summary>
    public partial class ChatPanel : GameWindowWithTabs
    {
        // 队列档（本窗自成一档；页与子件在它之上） —— 与社交窗的 3200 段、档案窗的 3160 段都不重叠
        // 🔴 **2026-10-13（A348）就地收窄（铁律 5）**：这一颗原来也是 `public` —— 实测**全仓代码引用 0**
        //    （唯一命中是 `Shell/AllianceMemberTab.cs` 的一句**注释**里提到 `ChatPanel.QBase = 3300`，
        //    那是层带说明、不是引用）。⚠️ 收窄判据要**两遍数**：先按「别的文件引用了没有」扫全仓，
        //    再在【本文件】里数一遍（同文件另一个顶层类要用就得留 —— 见下面那一段）。
        const int QBase = 3300;
        // ⚠️ 这几个**必须 public** —— 消息行在**另一个类**（`ChatMessageRow`）里建，它引用 `ChatPanel.Q*`。
        // ✅ **2026-10-11（A252）可见性收窄（只收回 `QBg`）**：A252 的判据表是按「**别的文件**引用了没有」
        //   扫的，而这里还有一类**它扫不到**的用法 —— **同一个文件里的另一个类**用**限定名**引用本类常量：
        //   排 `const` 的边界要在【本文件】里再数一遍 ⇒ `QBg` 是这一组里**唯一**两处都 0 引用的。
        //   留 `public` 的逐个带出处（**按内容认，⛔ 不写行号** —— 行号会漂）：
        //   `QContent`(`ChatMessageRow.Build` 建 `RowBackground` 那一行) · `QHead`(同方法里 `Sender`/`Time` 两行) ·
        //   `QFrame`(建 `Border`=`Player_Profile_Border`) · `QAvatar`(建 `Profile content`) ·
        //   `QText`(建正文 `Message`) · `QHit`(同方法里 `MenuDraw.Hit(pb,"Hit",…)`) 都在 `ChatMessageRow` 里；
        //   `QPanel` 另有 `Editor/CollectionScene.cs`（1 处）。⛔ 收它们 = 当场 CS0122。
        public const int QPanel = QBase;         // ✅ 留 `public`：`Editor/CollectionScene.cs` 引用（1 处）
        const int QBg = QBase + 1;               // 3301 窗底九宫 / 输入框底 / 发送键底（只在 `ChatPanel` 内用）
        public const int QContent = QBase + 2;   // ✅ 留 `public`：`ChatMessageRow` 建 `RowBackground` 那行引用
        // 🔴 **消息行内部的五级阶梯 —— 照原版兄弟序，不许合并**（2026-09-28 从解包 JSON 读出；
        //    此前记的是「没有画面尺子 ⇒ 没定」，现在**有**了）：
        //    · 一条消息行的 `m_Children`（`bundle_mainmenualwaysloaded_assets_all/RectTransform/
        //      RectTransform_7760131448890879999.json:22-39`）＝
        //        `RowBackground`(0) → `Player Header`(1) → `Friend Header`(2) → `Message`(3)
        //    · 头部内部（`RectTransform_-6649793586198712321.json`，Friend 侧 `…8335.json` 同序）＝
        //        `Sender`(0) → `Time`(1) → `Profile border`(2)
        //    · 而**框是 `Profile border` 自己身上的 Image**，`Profile content`（立绘）是它**唯一**的子节点
        //    ⇒ 实际画序 = **行底 < 信使名/时间 < 框 < 立绘 < 正文**
        //      （**头像压文字、正文压过头像** —— 头像会伸进 y=47 的正文带，原版由 `Message` 盖住它，
        //       而 `ChatMessageUI__Awake/Set` 里**没有**任何运行期改序 ⇒ 兄弟序就是最终序）。
        //    ⚠️ **我们原来把整组头像放在信使名/时间【下面】（反了）**，今天按这条改正。
        // ✅ 2026-10-11（A252）：这四个 + `QHit` **留 `public`** —— `ChatMessageRow` 用限定名引用（见上，按内容认）。
        public const int QHead = QBase + 3, QFrame = QBase + 4, QAvatar = QBase + 5, QText = QBase + 6;
        public const int QHit = QBase + 8;       // ✅ 留 `public`：`ChatMessageRow` + `Editor/CollectionScene.cs`（2 处）

        public static ChatPanel LastOpened { get; private set; }

        // ---------------------------------------------------------- 真值（§A·1，绝对画布像素）
        static readonly PxRect RootR = new PxRect(-78.12f, 0f, 1893.88f, 1080f);
        static readonly PxRect HolderR = new PxRect(-78.12f, -4f, 1893.88f, 1076f);
        static readonly PxRect CloseBgR = new PxRect(-2056.50f, -651.18f, 3872.26f, 1723.18f);
        static readonly Color CloseBgTint = new Color(0f, 0f, 0f, 0.518f);
        static readonly PxRect ChatR = new PxRect(563.88f, 146f, 1863.88f, 1076f);
        static readonly PxRect TabBtnColR = new PxRect(229.54f, 182.82f, 590.71f, 1006.61f);
        /// <summary>`Tab Buttons` 的 `VerticalLayoutGroup`：spacing 0 · align 2 (UpperRight) · **reverse=1** ⇒
        /// 子件 165×157.684，**从上往下**排，右对齐到 x=590.71。</summary>
        static readonly Vector2 TabBtnSz = new Vector2(165f, 157.684f);
        static readonly PxRect ChatBgR = new PxRect(563.88f, 146f, 1863.88f, 1076f);
        static readonly PxRect TabsR = new PxRect(613.88f, 161f, 1813.88f, 911f);
        // `Enter Text`：**运行期**矩形（CSF 跑出来的 66.53 高）
        static readonly PxRect EnterR = new PxRect(613.88f, 959.47f, 1813.88f, 1026.00f);
        static readonly PxRect InputR = new PxRect(653.88f, 979.47f, 1773.88f, 1006.00f);
        static readonly PxRect SendBtnR = new PxRect(1750.38f, 972.735f, 1790.38f, 1012.735f);
        static readonly PxRect CloseBtnR = new PxRect(1799.29f, 122.80f, 1873.67f, 198.40f);
        static readonly PxRect CloseIconR = new PxRect(1807.44f, 130.78f, 1864.30f, 188.90f);
        /// <summary>🔴 **2026-10-18（A1053）**：关窗钮那两颗子件（`Background` / `Icon`，同矩形 `CloseIconR`）
        /// **自己的** `m_RaycastPadding`（原版实读 `(-20)⁴`；分量序 L,B,R,T · **负 = 外扩**）
        /// ⇒ 命中区 = `CloseIconR` 外扩 20 = **96.86 × 98.13**（⛔ 不是根矩形 `CloseBtnR` 的 74.38×75.60）。
        /// 算式只走 `MenuDraw.PaddedRect`；口径 → `资料/普查产出_第四会话/普查_全仓命中区与关闭键族.md` §〇-1。</summary>
        static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);
        static readonly PxRect OptPanelR = new PxRect(176.58f, 349f, 563.88f, 739f);
        static readonly PxRect OptNameR = new PxRect(186.16f, 349f, 554.30f, 399f);
        /// <summary>`Player Options Panel/Buttons` 的 VLG：每键 357.3×57.6、步进 67.6（spacing 10）、
        /// 首键顶 = 399.00（§A·1 第 83–92 行逐键给出）。</summary>
        const float OptRowH = 57.6f, OptRowStep = 67.6f;

        public readonly List<string> MissingArt = new List<string>();
        /// <summary>两个频道键的底图（`button_bg`）—— **选中/未选中都在**，换的是**贴图**不是显隐
        /// （见 `TabButton` 上面那段四态判据 + `RefreshHighlights`）。</summary>
        readonly ImageQuad[] _tabBg = new ImageQuad[2];
        /// <summary>两个频道键的按钮 —— A17 的悬停/按下换图挂在它身上；切页换底图之后要 `SetNormalTex`。</summary>
        readonly WindowButton[] _tabBtn = new WindowButton[2];
        Transform[] _tabRoots = new Transform[2];
        Transform _holder, _tabCol, _enterText, _options;
        public int BuiltMessages { get; private set; }

        /// 🔶 自己设计（非原版）：聊天窗两个频道 `Channels = { Global, Alliance }` · 原版频道枚举值与页签文案取不到（判据③） · TODO(谁定的)｜原注：<summary>本窗的两个频道（`ChatRoom` 枚举的值 + 页签文案）。**这是我们挑的**（判据 ③）。</summary>
        public static readonly string[] Channels = { "Global", "Alliance" };

        // 会话446（S3/C04）：`Channels` 是**规范频道名表**（Global=0 / Alliance=1，静态映射与既有断言仍可用）；
        // 但一个 ChatPanel 实例实际订阅/建页的频道是**动态的**：Global 恒有；Alliance 仅当本地已在盟
        // （`SocialData.AllianceName` 非空）且 FeatureChecker(Alliances) 开着时才加入（= 原版 ChatGlobalManager.Initialize
        // 只订 Global，`IsInGroup` 才加订 Alliance）。未入盟时只有 1 个页签、也禁止往 Alliance 发。
        readonly List<string> _activeChannels = new List<string>();
        /// <summary>本实例当前订阅/建出的频道（最多 2 个，顺序 Global → Alliance）。自检读口。</summary>
        public IReadOnlyList<string> ActiveChannels { get { return _activeChannels; } }
        /// <summary>当前应订阅的频道（静态纯函数，按当下 `SocialData.AllianceName` / FeatureChecker 求值）。</summary>
        public static List<string> ComputeSubscribedChannels()
        {
            var list = new List<string> { "Global" };
            if (SocialOfflineStore.IsAllianceChannelActive()) list.Add("Alliance");
            return list;
        }

        public GameObject OptionsPanel { get { return _options != null ? _options.gameObject : null; } }
        public Transform TabsHolder { get { return tabHolder; } }
        public Transform EnterTextNode { get { return _enterText; } }

        /// <summary>取图（`ChatMessageRow` 那个静态 builder 也要用 ⇒ public）。取不到记进 `MissingArt`。</summary>
        public Texture2D Art(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t == null && !MissingArt.Contains(name)) MissingArt.Add(name);
            return t;
        }        static Transform Node(Transform p, string n, PxRect r) { return MenuDraw.Node(p, n, r); }
        ImageQuad Rect(Transform p, string art, PxRect r, string n, int q, Color? tint = null, bool keepAspect = false)
        { return MenuDraw.Rect(p, art == null ? CardArt.Solid() : Art(art), r, n, q, tint, keepAspect); }
        GameObject Nine(Transform p, string art, PxRect r, Vector4 b, string n, int q, Color? tint = null, Vector4? borderOutPx = null)
        { var t = Art(art); return t == null ? null : MenuDraw.Nine(p, t, r, b, t.width, t.height, q, tint, true, n, borderOutPx: borderOutPx); }
        /// <summary>本窗私有的一段字（`MenuDraw.TextBox` 的薄包装；本文件另有一个**静态** `Text`，
        /// 那个收 `clip`/`clipSoft`、是聊天行专用的，见下方 `ChatMessageRow.Build`）。
        /// <para>🔴 **2026-10-13（A403② + A493#10）：`autoMin` / `alignLeft` 的缺省值【已删 · 必填】**
        /// —— 口径同 A323（缺省值**不是原版概念**，原版只有**逐个节点**的真值）。
        /// ⚠️ 与 `AllianceMemberTab.TextSoft`（A403①）**不同**：那一边 `alignLeft` 的缺省是**死的**
        /// （两个调用点都显式传），**这一边是【活的】** —— 现读 `Enter Text/InputField (TMP)` 上面那条
        /// `Text(inputArea, InputR, "Type message", …)`（⛔ 按**内容**找，别按行号 —— A403 立项时它在 `:219`，
        /// 改完之后必然漂）**没传** `alignLeft` ⇒ 它今天吃的是缺省的 `true`。**所以删缺省之前必须先给那一行显式写出来**，
        /// 否则等于**静默**把那一处改成「不对齐（= 居中）」。本批已显式补 `alignLeft: true` + `autoMin: 0f`。
        /// · `autoMax` / `autoBase` **保留缺省**（`&lt;= 0` ⇒ 旧行为）—— 本窗四处调用点原版**全是
        ///   `m_enableAutoSizing = 0`**，两格**不适用**，多开一个永远填不上的口才是留洞
        ///   （逐站判据见 `资料/普查产出_1012/F2_字号线收尾.md` §2·6 的 `ChatPanel` 表）。</para></summary>
        Label Text(Transform p, PxRect r, string s, Color c, string n, float px, int q, float autoMin,
                   bool alignLeft, float autoMax = 0f, float autoBase = 0f,
                   TmpFont.Face face = TmpFont.Face.LatinCardBody)   // ✅ 已复刻（2026-11-05 · B148-W6）：缺省面 Cjk→Pragati（判据 `B144` §1·1；中文仍由 `Label.ActualFace` 翻回 CJK）
        {
            var lb = MenuDraw.TextBox(p, r, s, c, n, px, autoMin, q, autoMax, autoBase, face: face);
            if (lb != null && alignLeft) MenuDraw.AlignLeft(lb, r);
            return lb;
        }

        // ---------------------------------------------------------- 建

        public static ChatPanel Create(WindowsManager mgr)
        {
            var go = new GameObject("ChatPanel");
            var win = go.AddComponent<ChatPanel>();
            win.type = WindowType.Popup;                      // 实证 type = 1
            win.placement = WindowsPlacement.Canvas;          // 实证 windowsPlacement = 5
            win.closeOnEsc = true;                            // 实证 closeOnESC = 1
            win.extraScaleSmallScreen = 1f;                   // 实证 1.0
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            ChatMessageRow.RecoverPendingTranslations();   // 会话447：上次在途的翻译请求不跨开窗残留
            Build();
            if (tabButtons != null) tabButtons.Click(StartTabIndex());      // #N92：`ChatPanelContext.startingChannel` 有值就落那个页，否则 Global（视觉第 1 个）
            RefreshHighlights();
        }

        public void Build()
        {
            MenuDraw.ClearChildren(transform);
            MissingArt.Clear();

            _holder = Node(transform, "Holder", HolderR);

            // `CloseBackground`：纯色 (0,0,0,0.518) + **点外关闭**（原版 `BackgroundCloseButton`，没有 Button 组件）
            var cb = Node(_holder, "CloseBackground", CloseBgR);
            Rect(cb, null, CloseBgR, "Image", QPanel, CloseBgTint);
            // 🔴 **2026-10-05（§三第29条 A77⑧）：压暗层的命中区改走公共件 `MenuDraw.ShadeHit`。**
            //   档 = **压暗层自己那一档**（`QPanel` = `QBase` = 3300），且**严格低于**本窗内容命中区最低档
            //   （`QHit` = 3308）—— 原编码本来就是 `QPanel`、**合规矩**，这一批只是收口到一份实现
            //   （⚠️ 不这么办会踩的那条坑见 `MenuDraw.ShadeHit` 的注释：同档时谁吃到命中退化成枚举顺序 ⇒
            //    「点不动的钮看着像正常工作」）。规矩与出处 → `资料/待办判据_阶段二与联机.md` §A25⑥ /（一）。
            //   ⚠️ 它**不传** `art`/`hoverArt`：压暗层是全屏纯色、没有悬停换图
            //   （对比 `CollectionWindow` 那颗 `Shared/Close Button` —— 那是**关窗钮、不是压暗层**，
            //    它带 SpriteSwap，⛔ 别往 `ShadeHit` 上收）。
            MenuDraw.ShadeHit(cb, CloseBgR, QPanel, QHit, () => Close(), "CloseHit");

            var chat = Node(_holder, "Chat", ChatR);

            // 左栏两个频道键（`Tab Buttons` VLG：reverse + UpperRight）
            _tabCol = Node(chat, "Tab Buttons", TabBtnColR);
            var tb = _tabCol.gameObject.AddComponent<TabButtons>();
            tabButtons = tb;
            tb.options.Clear();
            visualTypes.Clear();
            // 会话446：重开/重建时按当下联盟状态重算订阅频道；先清旧实例的引用（页/键已随 ClearChildren 销毁）
            for (int k = 0; k < _tabBg.Length; k++) { _tabBg[k] = null; _tabBtn[k] = null; _tabRoots[k] = null; }
            _activeChannels.Clear();
            _activeChannels.AddRange(ComputeSubscribedChannels());
            var holder = Node(_tabCol, "Buttons", TabBtnColR);
            for (int i = 0; i < _activeChannels.Count; i++)
            {
                bool isAlliance = _activeChannels[i] == "Alliance";
                float top = TabBtnColR.y1 + i * TabBtnSz.y;
                _tabRoots[i] = TabButton(holder, i, _activeChannels[i], top, top + TabBtnSz.y);
                tb.options.Add(new TabButtons.Option
                {
                    type = isAlliance ? WindowTabType.ChatAlliance : WindowTabType.ChatGlobal,
                    button = _tabRoots[i].GetComponentInChildren<WindowButton>(true),
                });
                visualTypes.Add(isAlliance ? WindowTabType.ChatAlliance : WindowTabType.ChatGlobal);
            }
            // 🔴 照原版：`tabButtonPrefab` 是**克隆母版**，`Initialize` 一进来就把它关掉。
            //    我们没有第三份，就把最后一个键当母版（原版也是这么用的）—— ⚠️ 但那会让它**不显示**。
            //    两个频道都要看得见 ⇒ **不设母版**（`tabButtonPrefab` 留 null），并在这里说明：
            //    这是**我们与原版的一处不同**（原版从服务器列表建，天然有第 3 个当母版）。
            tb.Initialize(this);

            // 聊天框底 + 页签内容区
            Nine(chat, "Chat_background", ChatBgR, new Vector4(138f, 113f, 137f, 107f), "ChatBackground", QBg,
                 new Color(1f, 1f, 1f, 0.867f));
            // 🆕 **2026-10-06（A94）：聊天框底吸收点击**。判据 = 原版 prefab
            //   `ChatPanel > Holder > Chat > ChatBackground` 那颗 `Image` 的 **`m_RaycastTarget = 1`**
            //   （2026-10-06 `rayscan` 实读）—— 射线打到它自己，父链上没有点击处理器
            //   （关窗那颗 `BackgroundCloseButton` 挂在更外层的 `CloseBackground` 上）⇒ 原版**什么都不做**。
            MenuDraw.Absorb(transform, "AbsorbHit", ChatBgR, QPanel, QHit);
            tabHolder = Node(chat, "Tabs", TabsR);

            // 输入行（运行期真实矩形，判据 ④）· 🔴 **2026-10-30（`B102_AUD04` · AUD02 普查）**：`Enter Text/Background` 那颗原版 `Image` 的 **`m_PixelsPerUnitMultiplier = 2.0`**（uGUI `Image.cs:1157` `multipliedPixelsPerUnit = pixelsPerUnit / pixelsPerUnitMultiplier` ⇒ **乘数在【分母】**）⇒ **画出来的角块 = `m_Border ÷ 2` = 26.5 / 21.5 / 26 / 21.5**（`m_Border=(53,43,52,43)` · 贴图 536×115 · `m_Type=Sliced`）。原来直接把 `m_Border` 原值当边宽用 = **角块大一倍**。⚠️ **UV 切分仍按 `m_Border` 原值**（走 `border` 形参），⛔ 别把 `border` 一起除 —— 那会改掉图里的切分位置
            _enterText = Node(chat, "Enter Text", EnterR);
            Nine(_enterText, "Chat_text_background", EnterR, new Vector4(53f, 43f, 52f, 43f), "Background", QBg, borderOutPx: new Vector4(26.5f, 21.5f, 26f, 21.5f));
            var input = Node(_enterText, "InputField (TMP)", InputR);
            // ✅ 已复刻（2026-11-04 · B141_W68 · 判据 `判据/B141_W129_对账_UI动画.md` W11/4-23 ＋ `ChatPanel.prefab` 的 `InputField (TMP)/Text Area ▸ RectMask2D`）：
            //   原版两颗 TMP 的父件是 `Text Area`（挂 `RectMask2D`：pad `(−8,−5,−8,−5)` 负=外扩 · soft `(0,0)`）。
            //   改前两颗字直接挂在 `InputField (TMP)` 上、只被外层 `Chat Tab/Viewport` 裁
            //   ⇒ 不是原版那条掩码（差 5–8 px）。⇒ 补这颗节点，两颗字挂到它下面（`ClipText` 由父链解析）。
            var inputArea = ViewportClip.Hang(input, "Text Area", InputR,
                                              TextInputField.AreaPad, TextInputField.AreaSoftness).transform;
            // 🔴 **A406（2026-10-12）逐站实读**：`ChatPanel/Holder/Chat/Enter Text/InputField (TMP)/Text Area/Placeholder`
            //   原版 `字号=28.0 基准=28.0`（**没有 `auto[…]` 段** ⇒ `m_enableAutoSizing = 0`）
            //   ⇒ `autoMax`/`autoBase` **不适用**；我们也传 `autoMin = 0`（缺省）⇒ **两边一致**。
            //   判据 = `python 工具/menu_dump.py bundle_menus_assets_all "ChatPanel" --depth 10 --md`。
            // 🔴 **2026-10-13（A493#10 落地）对齐真值 = `Left/Middle`** —— **同一颗节点、同一份 dump**
            //   现读（本批亲跑，不是抄别处的表）：
            //   `| ······6 | Placeholder | … | 'Type message' 字号=28.0 基准=28.0 对齐=Left/Middle 折行=3 色=(1,1,1,0.439) |`
            //   我们**今天就是按 Left 画的**（`Text` 的 `alignLeft` 缺省当时是 `true`）⇒ 这里显式写出来
            //   是**零行为变化**；写出来之后 `Text` 的缺省才敢删（见那个口的头）。
            //   ⛔ **就地订正 `资料/普查产出_1012/H37_字距顺序与静默口.md:133`**（A477 清单表第 #10 行）：
            //   那一行**原版对齐那一格是对的**（`Left/Middle`），但**「现在怎么画的」那一格写着「居中」——
            //   是错的**。错因：那件扫描器的判据是「附近没有 `Align*` 也没有 `alignLeft: true`」，它**看不到
            //   形参的缺省值**；而本口当时 `alignLeft` 的缺省**正是 `true`**（`if (lb != null && alignLeft)
            //   MenuDraw.AlignLeft(lb, r);` 是**真的跑了的**）⇒ 今天就画 Left。本批已按**现读代码 + 原版 dump**
            //   结账（铁律：两份说法打架比没有更糟 —— 表里那一格留在原处当痕迹，以本条为准）。
            //   ⚠️ 同族还剩一处**真偏离**，是 `H37 §四·3` 那 6 处「没查全」里的 `Message`
            //   （**现读**见下方 `ChatMessageRow.Build` 正文那一段；A477 立项时是 `:670`、A493#10 那批是 `:696`，行号已漂）
            //   （原版 `Left/Top`，我们两侧都没对齐 ⇒ 画成居中）—— ~~不在本批三条账上，只报不改~~
            //   ✅ **2026-10-14（A525）已补 `alignLeft: true`**（原来只在 `资料/普查产出_1013/W403_A414_对齐与字号.md` §七·1 挂着）。
            //   上面那句「只报不改」是 W403 立项时的话，改法落地后就地作废（铁律 5：保留更正痕迹）。
            // 🔴 **2026-10-18（第七轮）：占位符走词条** —— 键 = 原版那颗 `Placeholder` 的
            //   `Localize.mTerm` 原文 `MainMenu/Chat/TypeMessage`（1 颗；父链 =
            //   `Placeholder < Text Area < InputField (TMP) < Enter Text < Chat < Holder < ChatPanel`
            //   ⇒ **节点名与路径都和我们这一颗一致**）。
            //   英文列 = TMP 原文 `Type message`；中文列 = 「输入消息」(`zh_CN.csv:183` 精确命中)。
            //   ⛔ 节点名 `"Placeholder"` 与那串字号/对齐实参没动。
            // 🔴 **A1024③（2026-10-17）换面**：`ChatPanel` + `ChatMessageRow` 两棵根里 **0 颗 Asar**
            //    （判据 = `menu_dump … bundle_menus_assets_all "ChatPanel"` / `… bundle_mainmenualwaysloaded_assets_all
            //    "ChatMessageRow"` 逐颗现读）⇒ 本窗全部 `LatinCardBody`（Pragati）。
            var ph = Text(inputArea, InputR, Loc.T("MainMenu/Chat/TypeMessage"), new Color(1f, 1f, 1f, 0.439f), "Placeholder", 28f, QText,
                 autoMin: 0f, alignLeft: true, face: TmpFont.Face.LatinCardBody);
            // 🔴 **2026-10-14（A526）**：原版这一颗是 **`折行 = 3`（`PreserveWhitespaceNoWrap`）**，
            //   而 `MenuDraw.TextBox` 建出来的恒是 `Normal(1)` ⇒ **只有输入框这一族这一格不对**
            //   （同族 `ChatMessageRow/{Sender,Time,Message}` 原版都是 `1` ⇒ 那一族我们对）。
            //   判据 = A493#10 那一行 dump 的原文（本批重读，逐字）：
            //     `| ······6 | Placeholder | … | 'Type message' 字号=28.0 基准=28.0 对齐=Left/Middle 折行=3 色=(1,1,1,0.439) |`
            //   ⚠️ **顺序**：`SetWrappingMode` 内部会 `ForceRelayout()`（A205）⇒ **它之后必须重新对齐一次**
            //   （`Battle/Label.cs` 那个口的头写着「要在对齐/量宽之前调」；同形先例 = `Deck/DeckRuntime.cs` 里 `_fltInputText.SetWrappingMode(…)` 之后那次对齐
            //   的 `SetWrappingMode(3)` → `AlignLeftOn`）。⛔ 别拿 `SetWrapping(false)` 顶替 —— 那是 `0` 档。
            if (ph != null) { ph.SetWrappingMode(3); MenuDraw.AlignLeft(ph, InputR); }   // 重排会把 TMP 子节点挪走 ⇒ 对齐要压在它后面
            // 🔴 **2026-10-30（`B102_CHAT`）**：原版 `Text Area/Text`（字号 28 · Left/Top · 折行 3 · 白 · 文案零宽空格）—— 我们**原来没有这一颗**（只有 `Placeholder`）⇒ 打进字去没地方显示、看着像「打不了字」（判据 = `资料/普查产出_0927/聊天窗与挑战弹窗.md:76`）
            var textLb = Text(inputArea, InputR, "\u200b", Color.white, "Text", 28f, QText, autoMin: 0f, alignLeft: true, face: TmpFont.Face.LatinCardBody);
            if (textLb != null) { textLb.SetWrappingMode(3); MenuDraw.AlignLeft(textLb, InputR); }   // 重排会把 TMP 子节点挪走 ⇒ 对齐压在它后面
            TextInputField.Bind(input, new PromptContext.InputData("ChatInput", "MainMenu/Chat/TypeMessage"), ph, textLb, ChatSend.CharLimit, v => ChatSend.SubmitByEnter(this), StripRichTextTags);   // B107_W27：末位 `sanitize` = 原版 `m_OnValueChanged → TextMessageValidationTools.RemoveRichTextTags` 那一跳（`ChatPanel.cs:154-161`）；`Update()` 那份轮询保留（幂等空转，W13 口径）
            MenuDraw.Hit(input, "InputHit", InputR, QHit, () => ChatSend.Begin(this));
            // 🔴 原来**这两行**是「`[Chat] 输入框**打不了字**`」的 `Debug.Log`（点输入框只出声 = 静默失败）—— 现在接真输入，
            //   那两句措辞搬进 `ChatSend.Begin` 并改成「离线也能打字」的如实说明；发送键同理（原来的 `:292` → `ChatSend.Send`）。
            var send = Node(_enterText, "Button", SendBtnR);
            var sendIcon = Rect(send, "40k_UI_Chat_send", SendBtnR, "Image", QBg, null, true);
            // 🆕 **2026-10-19（N70 · U3）：悬停 / 按下反馈** —— 判据 = 原版 `ChatPanel > Enter Text > Button`
            //   （`everguild` 那颗 `EverguildButton`）：**`m_Transition = 1 (ColorTint)`** · `m_TargetGraphic` =
            //   **它自己那颗 `Image`**（本处那颗 `40k_UI_Chat_send` 图标）· `m_Colors` 是 UGUI 默认那组
            //   （HL `0.9607843` / PR `0.7843137` / fade `0.1`）—— 逐字段现读
            //   `python -I 工具/menu_dump.py bundle_menus_assets_all "ChatPanel" --depth 4`（那一行印 `trans=1`）。
            //   ⚠️ `TintOn` 而不是 `Bind`：原版 `m_SpriteState` 四格全空 ⇒ **不换图**、只做色偏。
            var sendHit = MenuDraw.Hit(send, "Hit", SendBtnR, QHit, () => ChatSend.Send(this),
                clickCue: WindowSounds.SendMessageCue);
            // 🔴 **2026-10-30（`B102_CHAT`）**：原来这里只打一句「**没有服务器 ⇒ 发不出去**」（= 静默失败）⇒ 现在真走**本地回显**（见文件尾 `ChatSend.Send`）。
            var sendWb = sendHit != null ? sendHit.GetComponent<WindowButton>() : null;
            if (sendWb != null && sendIcon != null) sendWb.TintOn(sendIcon);
            // 🔴 **2026-10-25（E4 · 账 311②）**：`CheckChatBan` 要按禁言态置灰/置文字 ⇒ 这两颗得抓住。
            _sendBtn = sendWb; _inputHint = ph;

            // 右上关闭钮（`ChatPanel.closeButton` 指的就是它）
            // 🔴🔴 **2026-10-18（A1149 第一半）圆底盘【挂点】归真**（本件 = 第九会话 P6）：
            //   改前圆底盘画在一颗**自造子件 `Background Round`** 上、而 `Generic Close Button Orange` 是颗**裸节点**；
            //   原版那颗 `Image` **就长在根节点自己身上**（无独立子件名）。
            //   判据（逐字段直读）=
            //   `python -I d:/tmp/wf_b4probe/pa.py bundle_menus_assets_all "ChatPanel" 8`：
            //   根 `Chat/Holder/Chat/Generic Close Button Orange` 自己带 `Image`：
            //   `UI_Button_Round_background` · `m_Type=0`(Simple) · **`m_PreserveAspect=1`** ·
            //   `m_PixelsPerUnitMultiplier=1.0` · `m_RaycastTarget=0` · 矩形 **74.39×75.61**；
            //   贴图 `m_Rect` = **237×237 正方** ⇒ 实绘 **74.39×74.39**。
            //   ⇒ 照兄弟窗先例 `Shell/BaseOfferPopup.cs` / `Shell/ReferralPopupWindow.cs` 的形状
            //   （`Rect` 画在根节点上、图取不到才退回 `Node`）。矩形与 `keepAspect` **改前就是对的**（本处只改挂点）。
            // 🆕 **2026-10-18（A1058 · 第六会话批 2）**：悬停换图那一层 = **子件 `Background`**
            //   （画的是 `40k_general_bt_yellow`，= 下面那颗 `closeFaceQ`），⛔ **不是圆底盘**。
            //   判据（原版 prefab 亲读）=
            //   `python -I d:/tmp/wf_hit/rcunion.py bundle_menus_assets_all "ChatPanel" --depth 8`：
            //   根 `Chat/Holder/Chat/Generic Close Button Orange` 那颗 `EverguildButton` 的
            //   **`m_TargetGraphic` = pid-1690241084677247438**；解该 pid ⇒ **所属 GO 名 = `Background`**、
            //   贴图 pid `5693181797853584851` → `40k_general_bt_yellow`（`d:/4/_tmp_view/sprite_pids_ALL.json`）。
            //   ⚠️ **2026-10-18 更正（铁律 5）**：原注释写「`trans=2` 换的是它自己的 Image」——
            //   **那句是错的**（错因 = 只读 `m_Transition`、没读 `m_TargetGraphic`）⇒
            //   改前悬停把**圆底盘**换成黄圆图、黄圆本身不变。
            var closeBase = Rect(chat, "UI_Button_Round_background", CloseBtnR, "Generic Close Button Orange", QBg, null, true);
            var close = closeBase != null ? closeBase.transform : Node(chat, "Generic Close Button Orange", CloseBtnR);
            var closeFaceQ = Rect(close, "40k_general_bt_yellow", CloseIconR, "Background", QContent, null, true);
            Rect(close, "40k_general_bt_yellow_close", CloseIconR, "Icon", QContent + 1, null, true);
            // 🆕 A17：原版 `Chat>Holder>ChatPanel>Generic Close Button Orange` 是 SpriteSwap（实测 HL 见下）
            // 🆕 **2026-10-18（A1053 · 第六会话批 2）**：**命中区**归真值 —— 原版圆底盘
            //   `m_RaycastTarget = 0`，吃射线的是同矩形两颗子件（56.86×58.12）按 `(-20)⁴` 外扩
            //   ⇒ **96.86 × 98.13**；改前传根矩形 `CloseBtnR`（74.38×75.60）⇒ 每边小 11.2。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "ChatPanel" --depth 10
            //   --substr "Generic Close Button"`（实读 `96.86 x 98.13`）。
            MenuDraw.Hit(close, "Hit", MenuDraw.PaddedRect(CloseIconR, ClosePad),
                         QHit, () => Close(), closeFaceQ, "40k_general_bt_yellow",
                         "40k_general_bt_yellow_hover", clickCue: WindowSounds.DefaultCloseCue);

            // 玩家选项面板（出厂 act F；点消息行上的头像才亮）
            _options = Node(chat, "Player Options Panel", OptPanelR);
            Nine(_options, "40k_topmarquee_currency_display BW", OptPanelR, new Vector4(15f, 15f, 15f, 15f),
                 "Background", QContent, new Color(0.311f, 0.201f, 0.201f, 1f));
            // 🔴 **A406**：`Holder/Chat/Player Options Panel/Name` 原版
            //   `auto[10.0~**40.0**] 基准=**21.0**` ⇒ 上限 40（= 标称）· base **21.0**（同一条 dump）。
            // 🔴 **2026-10-25（E4 · 账 303/314/330）**：把 `Name` 那一颗抓在手里 —— 它现在要按
            //   **被点的那条消息**填 `messageData.playerName`（原版 `ChatPlayerOptionsPanel.ShowOptionsFor`
            //   第一句 `title.text = messageData.playerName`）。改前它恒为 prefab 样例串 `Fulanito Name`。
            _optName = Text(_options, OptNameR, "Fulanito Name", Color.white, "Name", 40f, QText, 10f, false, 40f, 21f, face: TmpFont.Face.LatinCardBody);
            MenuDraw.SetVAlign(_optName, Label.VAlign.Capline, OptNameR);   // 原版 `Name` 的 `m_VerticalAlignment = 8192 (Capline)`（prefab 现读，Chat/ChatPanel 两份同值）
            // `Buttons`（原版是个 `VerticalLayoutGroup`，5 个键排在它下面 —— 保留这一层，别把键挂到面板上）· 🔴 **2026-10-30（`B102_AUD04` · AUD02 普查）**：五颗的底图 `UI_Button_Mulligan` 原版 `Image` 的 **`m_PixelsPerUnitMultiplier = 3.0`** ⇒ **画出来的角块 = `m_Border ÷ 3` = 111 / 32 / 111 / 32**（`m_Border=(333,96,333,96)` · 贴图 410×124 · `m_Type=Sliced`）。原来直接拿 `m_Border` 原值 = 横轴角块 178.65（画出来比原版宽 61%）。⚠️ 行高 `OptRowH = 57.6 < 32+32` ⇒ **竖轴被 uGUI `GetAdjustedBorders` 按轴夹成 28.8**（原版同样夹，⛔ 不是画错；横轴不夹）。⚠️ **UV 切分仍按 `m_Border`**（`333+333 > 410` ⇒ uGUI 会把中段 uv 夹成零宽，原版同样）
            var optBtns = Node(_options, "Buttons", new PxRect(176.58f, 399f, 563.88f, 727f));
            string[] acts = { "Add as a friend", "Challenge", "Report message", "Block player", "Profile" };
            string[] nodes = { "Add as a friend", "Challenge", "Report", "Block", "Profile" };
            // 🆕 **2026-10-19（战斗线 `T17`）**：四颗钮的**官方词条**（逐颗实读 `bundle_menus_assets_all`
            //   的 `Localize.mTerm`：`MainMenu/Chat/{Add,Challenge,Report,Block}`）。
            //   `Profile` 那颗 prefab 上**没有 `Localize`** ⇒ 保留原 TMP 文本 `Profile`（⛔ 别拿
            //   `PlayerProfile/Profile` 硬套 —— 它是另一扇窗的标题，没有证据表明原版这颗钮用它）。
            //   ⚠️ `acts[i]` 仍是**动作 id**（`OnOption` 按它分支 + 日志），`actTerms[i]` 只决定**印什么字**。
            // 会话446：第 5 颗 `Profile` 的官方 Localize mTerm = `PlayerProfile/Profile`（prefab GO 1587397909062814 实读，审计 C15；
            // 旧注释「prefab 没有 Localize」是错的）⇒ 五颗全部走官方词条。
            string[] actTerms = { "MainMenu/Chat/Add", "MainMenu/Chat/Challenge", "MainMenu/Chat/Report",
                                  "MainMenu/Chat/Block", "PlayerProfile/Profile" };
            for (int i = 0; i < nodes.Length; i++)
            {
                float y = OptPanelR.y1 + 50f + i * OptRowStep;
                var rowR = new PxRect(OptPanelR.x1 + 15f, y, OptPanelR.x2 - 15f, y + OptRowH);
                var row = Node(optBtns, nodes[i], rowR);
                var rowNine = Nine(row, "UI_Button_Mulligan", rowR, new Vector4(333f, 96f, 333f, 96f), "Image", QContent, borderOutPx: new Vector4(111f, 32f, 111f, 32f));
                // 🔴 **A406**：`Holder/Chat/Player Options Panel/Buttons/{Add as a friend,Challenge,Report,
                //   Block,Profile}/Button Text` 五颗**逐颗读过** —— 全是 `auto[10.0~**30.0**] 基准=**12.0**`
                //   ⇒ 上限 30（= 标称）· base **12.0**。判据 = 同一条 `menu_dump … "ChatPanel" --depth 10 --md`。
                string shown = actTerms[i] != null ? Loc.T(actTerms[i]) : acts[i];
                var textR = new PxRect(rowR.x1 + 12.69f, rowR.y1 - 19.65f, rowR.x2 - 13.84f, rowR.y1 + 57.14f);
                var bt = Text(row, textR, shown, Color.white, "Button Text", 30f, QText, 10f, false, 30f, 12f, face: TmpFont.Face.LatinCardBody);
                MenuDraw.SetVAlign(bt, Label.VAlign.Capline, textR);   // 原版五颗 `Button Text` 都是 `m_VerticalAlignment = 8192 (Capline)`（prefab 逐颗现读）
                string act = acts[i];
                // 🆕 A17：原版 `Chat>Player Options Panel>Buttons>*` 五颗都是 SpriteSwap（普查 §块 5 第 19 行）
                // 🆕 **2026-10-19（战斗线 `T16` · 命中区全仓普查）**：命中区 = **底图 ∪ `Button Text`**
                //   （原版那两颗**都吃射线**：钮底图 `Image.m_RaycastTarget=1`、`Button Text` 那颗 TMP
                //    也 `m_RaycastTarget=1`，两处 pad 都是 `(0,0,0,0)`；判据 = 本包 prefab 直读
                //    `ChatPanel::Holder/Chat/Player Options Panel/Buttons/<5 颗>`）。
                //   原版并集 = **357.30×86.17**（文字那颗 330.77×86.17 把整行上下各撑出 ≈20.9）。
                //   ⚠️ **我们画的 `Button Text` 只有 76.79 高**（`rowR.y1−19.65 … +57.14`）⇒ 并集按
                //   **我们画出来的文字框**算（77.25 高），⛔ 不照抄原版 86.17 —— 那会在画的东西外面
                //   留一圈点得到但看不见的区。文字高度差 9.4px 是**另一笔**（A406 的文字几何），
                //   不属本件（本件不改视觉 rect）。
                var hitR = MenuDraw.Union(rowR, textR);
                var oh = MenuDraw.Hit(row, "Hit", hitR, QHit, () => OnOption(act),
                                      clickCue: WindowSounds.PositiveCue);
                var owb = oh != null ? oh.GetComponent<WindowButton>() : null;
                if (owb != null) owb.BindNine(rowNine, "UI_Button_Mulligan");
                // 🔴 **2026-10-25（E4 · 账 330②）**：`Add as a friend` 这颗的可点态是**按被点的那条消息**
                //   算的 —— 原版 `ChatPlayerOptionsPanel.ShowOptionsFor` 里
                //   `AddButton.interactable = 好友表里查不到该 playerId`（判据 `ChatPlayerOptionsPanel.cs:74-112`）。
                //   抓在手里，由 `ShowOptionsFor(message)` 每次刷。
                if (act == "Add as a friend") _optAddFriend = owb;
            }
            _options.gameObject.SetActive(false);   // 出厂 act F（判据 ⑤）

            BuildTabs();
            if (MissingArt.Count > 0)
                Debug.LogWarning("[Chat] ⚠️ 有 " + MissingArt.Count + " 张图取不到（**这些件没画**）："
                                 + string.Join("、", MissingArt.ToArray()));
        }

        // ============================================================ 频道键的四态（A118①）
        // 🔴 **2026-10-07 就地订正（原来这两处与原版都不符）**：① 那一层只建**一份**、贴图**写死
        //    `40K_settings_button_hover`**；② `RefreshHighlights` 里 `SetActive(i == sel)`
        //    ⇒ **未选中时整层根本不在**（原版画的是 `offSprite`），而且**没有悬停/按下两档**。
        //
        // 判据（`bundle_menus_assets_all`，逐字段实读；图名由 `工具/menu_dump.py` 的 `sprite_index()` 解出）：
        //   · 对象 = `GameObject/Orange Tab Toggle.json`（出厂 act T）与
        //     `GameObject/Orange Tab Toggle_2394806283186384434.json`（出厂 act F）——
        //     🔴 **本窗用的是后者**：`ChatPanel > Tab Buttons` 那颗 `TabButtons` 组件的
        //     `tabButtonPrefab` 逐字指向 **act F 那一份**（`MonoBehaviour_-2151756644979855822.json` →
        //     pid `631496939800931890` = 那份上的 `EverguildToggle`）。键内几何两份一致
        //     （`button_bg` 铺满 165×157.684 · `Icon` (0,17.34)-(160,142.67) · `Label` (5,106.04)-(160,146.04)），
        //     我们现有的数就是照它们来的。
        //   · 组件 = 类 **`EverguildToggle`**（pid `-3271546083985396321` / `631496939800931890`）：
        //     `m_Transition = 2`(SpriteSwap) · **`colorTintOnValueChange = 0`** ⇒ `offColor(0.75,…)` **不生效**
        //     （切页**只换图、不换色**）· `changeSpriteOnValueChange = 1` ·
        //     `spriteToChange` = `m_TargetGraphic` = `button_bg` 那颗 Image ·
        //     `offSprite = 40K_settings_button`（未选中）· `onSprite = 40K_settings_button_hover`（选中）·
        //     `m_SpriteState.m_HighlightedSprite = 40K_settings_button_selected`（**悬停**那一档；
        //      那一张**不是** `_hover`）· `m_PressedSprite = 40K_settings_button_pressed`（按下那一档）·
        //     `m_SelectedSprite = 40K_settings_button_hover`（= `onSprite`；那是 uGUI 的「键盘选中」态，
        //      指针操作下不会出现 ⇒ 与选中态**同图**、无可观测差异，不复刻这一档）。
        //   · 语义（`d:/2/tools/decomp_full/EverguildToggle__ToggleSprite.c`）= `Image.set_sprite(isOn ?
        //     onSprite : offSprite)`（**改 `sprite`、不改颜色**）；`EverguildToggle__DoStateTransition.c:17`
        //     先调基类 `Selectable.DoStateTransition` ⇒ 悬停期间由 `overrideSprite` 顶上、离开落回 `sprite`
        //     ⇒ **两态自洽**。
        //   · 🔴 我们这套的对应物 = `WindowButton.SwapTo`（悬停换 `_tex`）/ `Exit`（落回 `_normalTex`）
        //     ⇒ **切页换完底图必须 `SetNormalTex`**，否则离开悬停会还原成「切页之前那张」
        //     （先例：`PlayerProfileWindow.RefreshHighlights`，同一条纪律）。
        //   ⚠️ 原版 `EverguildToggle.graphic = null`（页签**没有** `On` 子件）—— 与阵营格那种
        //      「`graphic` 指 `On` 遮一层」的情形**不是一回事**，⛔ 别照搬。
        const string TabArtOff = "40K_settings_button";              // offSprite = 未选中 · ✅ 已复刻（2026-11-04 · B141-W60 · W129 5-17）：`ChatPanel.prefab/Holder/Chat/Tab Buttons/Orange Tab Toggle` 现读四态 = off `40K_settings_button` · on/selected `40K_settings_button_hover` · hover `40K_settings_button_selected` · pressed `40K_settings_button_pressed`（与下面四行**逐值相同**，故本批零改动）
        const string TabArtOn = "40K_settings_button_hover";         // onSprite  = 选中
        const string TabArtHover = "40K_settings_button_selected";   // m_HighlightedSprite（悬停）
        const string TabArtPressed = "40K_settings_button_pressed";  // m_PressedSprite（按下）

        /// <summary>🔴 **2026-10-25（N9 · 账 313）**：频道页签的**图标**（原版按频道给，不是同一张）。
        /// <para>判据（三条一起）：① `ChatPanel.SetupTabs` 给每个频道传
        /// `icon = ChannelType == 0 ? globalIcon : allianceIcon`；② 那两颗字段在组件
        /// `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_1773913423464410674.json` 上
        /// （`globalIcon` pid `1694953385498620726` → `40K_Chat_icon_Global`；
        /// `allianceIcon` pid `-4762003504173451848` → `40K_Chat_icon_Alliance v2`）；
        /// ③ 贴图动作 = `TabButtons.AddTabButton` 里的 `Image.set_sprite(icon)`。</para>
        /// <remarks>`Channels[0] = "Global"` · `Channels[1] = "Alliance"`（本文件 :115）⇒ 下标就是 `ChannelType`。
        /// ⚠️ 导出资产名里那个空格是 `_`（`40K_Chat_icon_Alliance_v2`）—— 与 `LeaderboardWindow` 那两页签
        /// 用的是**同一批图**（自检 `MainMenuScene.cs:10420/11472` 已断言过贴图名）。</remarks></summary>
        static string TabChannelIcon(int idx)
        {
            return (idx == 0) ? "40K_Chat_icon_Global" : "40K_Chat_icon_Alliance_v2";
        }

        /// <summary>`button_bg` 的色。🔴 **两份 prefab 的值不同**：act T 那份是 `(1, 0.5723677, 0, 1)`，
        /// **act F 那份（= 本窗 `tabButtonPrefab` 实际克隆的那份）是 `(1, 0.4274509847, 0, 1)`** —— 取后者
        /// （我们原来的 0.427 一直是对的，可反证）。⚠️ 两颗 Image 都带 `m_PixelsPerUnitMultiplier = 0.92`，
        /// 本工程 `ImageQuad` 没有这个属性（Simple 图上影响很小，如实记着）。</summary>
        static readonly Color TabBgTint = new Color(1f, 0.427f, 0f, 1f);

        /// <summary>一个频道键（底 `button_bg` + **按频道分的图标** + 文案）。
        /// <para>🔴 **2026-10-25（N9 · 账 313）**：原来两个频道键**都**画母版那张 `40K_icon_menu_chat`。
        /// 原版 `ChatPanel.SetupTabs` 是给每个频道传 `icon = ChannelType == 0 ? globalIcon : allianceIcon`，
        /// 由 `TabButtons.AddTabButton` 里 `Image.set_sprite(icon)` 贴上去
        /// （组件 `MonoBehaviour_1773913423464410674.json`：`globalIcon` pid `1694953385498620726` →
        /// **`40K_Chat_icon_Global`**；`allianceIcon` pid `-4762003504173451848` → **`40K_Chat_icon_Alliance v2`**；
        /// 两条判据的落点见 `TabChannelIcon` 的注释）。⇒ 现在按频道取图，与 `LeaderboardWindow` 那两页签同一批图。</para>
        /// <remarks>⚠️ 原版那个模板上挂的 `Label` **自己就是 inactive 的**（§A·1 第 67 行），
        /// 所以它的文案 `General` 是**设置窗的 term 残留**（`Settings/General/Title`）—— 我们**不用它**，
        /// 用频道的名字（`Global` / `Alliance`），并在这里说明这是我们的选择。</remarks></summary>
        Transform TabButton(Transform parent, int idx, string label, float y1, float y2)
        {
            var r = new PxRect(TabBtnColR.x2 - TabBtnSz.x, y1, TabBtnColR.x2, y2);
            var b = Node(parent, "Orange Tab Toggle " + idx, r);
            // `button_bg`：**两态都在**（原版换的是这张 Image 的 `sprite`）—— 出厂一律画 `offSprite`，
            // 选中那一档由 `RefreshHighlights` 换图（原版 `EverguildToggle.ToggleSprite` 就是那一刻跑的）。
            _tabBg[idx] = Rect(b, TabArtOff, r, "button_bg", QBg, TabBgTint);
            var iconR = new PxRect(r.x1, r.y1 + 17.34f, r.x2 - 5f, r.y2 - 15.01f);
            Rect(b, TabChannelIcon(idx), iconR, "Icon", QContent, null, true);
            // 🔴 **A406**：`Orange Tab Toggle/Label/Tab Toggle Title` 原版
            //   `auto[10.0~**35.0**] 基准=**35.0**` ⇒ 上限 35（= 标称）· base **35.0**。
            //   ⚠️ **两份实例逐字段读过、同值**（act T 那份 RT `-8278251871369237089` 与
            //   本窗 `tabButtonPrefab` 实际克隆的 act F 那份 RT `2421717888838184498`）——
            //   「只看 ChatPanel 树里那一份」在这里恰好也对，但是**读过才知道**。
            Text(b, new PxRect(r.x1 + 5f, r.y1 + 106.04f, r.x2 - 5f, r.y1 + 146.04f), label, Color.white,
                 "Label", 35f, QText, 10f, false, 35f, 35f, face: TmpFont.Face.LatinCardBody);
            // 🔴 A17 的两档**逐颗显式给**（`40K_settings_button` 那条后备规则推出的是
            //    `40K_settings_button_hover`，而原版这一颗的悬停图是 `…_selected`）——
            //    不显式给就是「悬停换了张错的图」+ `MissingSwapArt` 记一条。
            var hit = MenuDraw.Hit(b, "Hit", r, QHit, () => tabButtons.Click(idx),
                                   _tabBg[idx], TabArtOff, TabArtHover, TabArtPressed,
                                   clickCue: WindowSounds.SelectToggleCue);
            _tabBtn[idx] = hit != null ? hit.GetComponent<WindowButton>() : null;
            // ✅ 已复刻（2026-11-04 · B141-W44 · 5-07）：`Orange Tab Toggle` 的
            //   `m_SpriteState.m_SelectedSprite` = **`40K_settings_button_hover`**（= 它的 `onSprite`；
            //   判据 → `报告/B141_W129_ButtonFx.md` §5-07 / 本函数上面那段逐字段实读）。
            //   `MenuDraw.Hit` 不收 `selectedArt` ⇒ 建完后按同一组四态图再 `Bind` 一次（前四格逐位不变）。
            if (_tabBtn[idx] != null) _tabBtn[idx].Bind(_tabBg[idx], TabArtOff, TabArtHover, TabArtPressed, TabArtOn);
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C9）**：原版这两颗频道键是 `EverguildToggle` +
            //   **`allowClickWhenAlreadySelected = 0`** ⇒ 再点当前频道时连按钮音一起跳过。
            if (_tabBtn[idx] != null)
            {
                _tabBtn[idx].allowClickWhenAlreadySelected = false;
                _tabBtn[idx].isOn = () => tabButtons != null && tabButtons.CurrentVisualIndex == idx;
            }
            return b;
        }

        /// <summary>两个频道页（`Chat Tab`：`Viewport`(`RectMask2D`) → `Content`，消息行挂 `Content`）。</summary>
        void BuildTabs()
        {
            tabs.Clear();
            for (int i = 0; i < _activeChannels.Count; i++)
            {
                var t = Node(tabHolder, "Chat Tab " + _activeChannels[i], TabsR);
                var page = t.gameObject.AddComponent<ChatTab>();
                page.SetHost(this, t, TabsR, _activeChannels[i]);
                tabs.Add(page);
                t.gameObject.SetActive(false);
            }
            foreach (var t in tabs) t.Setup();
            var tab = tabs.Count > 0 ? tabs[0] as ChatTab : null;
            if (tab != null) tab.OnOpen();
        }

        /// <summary>切页：**换底图**，不换色、不显隐。
        /// 判据 = 原版 `EverguildToggle.ToggleSprite`（`Image.set_sprite(isOn ? onSprite : offSprite)`；
        /// `colorTintOnValueChange = 0` ⇒ `offColor` 不生效）—— 见 `TabButton` 上面那段四态判据。
        /// 🆕 2026-10-07（A118①）：原来这里是 `SetActive(i == sel)`（**未选中那一层根本不建**）。</summary>
        public override void RefreshHighlights()
        {
            int sel = tabButtons != null ? tabButtons.CurrentVisualIndex : -1;
            for (int i = 0; i < _tabBg.Length; i++)
            {
                if (_tabBg[i] == null) continue;
                var t = Art(i == sel ? TabArtOn : TabArtOff);
                if (t == null) continue;                  // 取不到就留在旧图上（`Art` 已记进 `MissingArt`）
                _tabBg[i].SetTexture(t);
                // 🔴 `SetTexture` 会把 `_aspect` 冲成**贴图自己的**比值（两张都是 168/156 = 1.0769）——
                //    拉回「按原版矩形定的」那个（165/157.684 = 1.0464）。不拉回来这颗 quad 的 `WorldW`
                //    会从 165 变成 169.8：**画面形状看不出、逻辑宽度被改掉**（同 `WindowButton.SetOn`
                //    与 `PlayerProfileWindow.RefreshHighlights` 那条纪律）。
                _tabBg[i].SetAspect(TabBtnSz.x / TabBtnSz.y);
                // 选中态是**这里**换的底图 ⇒ 同步给按钮记的「常态图」（否则悬停退出会还原成切页前那张）。
                if (_tabBtn[i] != null) _tabBtn[i].SetNormalTex(t);
            }
        }

        void OnOption(string act)
        {
            var m = OptionsFor;
            var wm = Manager != null ? Manager : WindowsManager.Instance;
            if (act == "Challenge")
            {
                // 会话446（C16）：原版 `ChatPlayerOptionsPanel.Challenge` 用**当前消息的 playerName + playerId** 组
                // `PlayerDuelPopUpData` → `ChallengeManager.OpenStartChallengeWindow`。⛔ 不再硬编码 prefab 调试名 Everrookie2。
                if (m == null || string.IsNullOrEmpty(m.Sender))
                {
                    Debug.LogWarning("[Chat] `Challenge`：当前没有选中任何消息（OptionsFor 为空）⇒ 不开挑战窗（⛔ 不用调试名顶替）");
                    return;
                }
                if (wm == null) wm = WindowsManager.Get();
                var d = ChallengeManager.OpenStartChallengeWindow(m.Sender, wm, m.PlayerId);
                if (d == null) Debug.LogWarning("[Chat] `Challenge`：挑战弹窗没开成（ChallengeManager.OpenStartChallengeWindow 返回 null）");
                return;
            }
            if (act == "Profile")
            {
                // 会话446（C15）：开**真实对方资料窗**（与好友行 Show Profile 同一个共用口），不再只写日志
                if (m == null) { Debug.LogWarning("[Chat] `Profile`：没有选中消息 ⇒ 不开资料窗"); return; }
                SocialProfile.Open(wm, m);
                return;
            }
            // 🔴 **2026-10-25（N9 · 账 329）**：原版 `Block player` / `Report message` / `Add as a friend` 三条**先弹一次二次确认**
            //   （`ChatPlayerOptionsPanel.ShowConfirmation`）。会话446：确认文案改官方词条并填入发送者名（审计 C12–C14）；
            //   Block 走离线仓库（屏蔽名单落盘 + 立刻清历史/预览）；Add 走离线仓库加好友（成功置灰）；Report 仅离线日志边界。
            if (act == "Block player" || act == "Report message" || act == "Add as a friend")
            {
                string who = m != null ? (m.Sender ?? "") : "";
                ShowConfirmation(ConfirmTextOf(act, who), () =>
                {
                    if (act == "Block player")
                    {
                        // 会话447：消息缺 PlayerId（只可能是离线夹具/残缺远端数据）时原版按 playerId 拉黑无从定位 ⇒
                        // 不静默假装已屏蔽：保留面板、给出边界提示。
                        bool blocked = SocialOfflineStore.BlockPlayer(m != null ? m.PlayerId : null);
                        if (blocked)
                        {
                            if (_options != null) _options.gameObject.SetActive(false);
                            OptionsFor = null;
                        }
                        else
                        {
                            LastOfflineNotice = OfflineBlockNoIdNotice;
                            try { MessageToast.Show(OfflineBlockNoIdNotice, false); } catch (System.Exception) { }
                            Debug.LogWarning("[Chat] `Block player` 未执行：当前消息没有 PlayerId ⇒ 无法定位要屏蔽的玩家；已提示用户。");
                        }
                    }
                    else if (act == "Add as a friend")
                    {
                        // 🔶 会话453（自建云好友桥）：云在线 ⇒ 用这条消息的真实云 pid（= 服务端 senderPid）走自有云 `friends.add`（异步）。
                        //    ⛔ 不写本地离线表、⛔ 不落回离线 `SocialOfflineStore.AddFriend` 假装成功；合成 id（offline-* / wf-seed* …）/ 缺失 / 是自己 / 已是好友
                        //    由桥立即以可读错误（或 already 成功）收口 + toast。成功与否只认桥回调（服务器回包），回包前不清/不宣告任何结果；
                        //    成功且面板仍对着同一条消息 ⇒ 原版：Add 钮置灰。云未启用 / 离线 / 降级时 CloudOnlineNow=false ⇒ 下面的旧离线路径逐字不变。
                        if (SocialCloudFriendsBridge.CloudOnlineNow)
                        {
                            string cloudPid = m != null ? (m.PlayerId ?? "") : "";
                            LastCloudAddNotice = "正在自有云添加好友…";
                            Debug.Log("[Chat] `Add as a friend` ⇒ 自有云在线，发送 friends.add（pid=" + (cloudPid.Length == 0 ? "<无>" : cloudPid) + "，等待服务器确认）");
                            bool started;
                            try
                            {
                                started = SocialCloudFriendsBridge.TryBeginAddFriendByPid(cloudPid, m != null ? m.Sender : null, delegate (SocialCloudFriendsBridge.SocialCloudFriendOpResult r)
                                {
                                    if (r != null && r.Success)
                                    {
                                        LastCloudAddNotice = r.Message ?? "";
                                        if (_optAddFriend != null && ReferenceEquals(OptionsFor, m)) _optAddFriend.Interactable = false;      // 原版：云回包确认成功后才把 Add 钮置灰
                                        Debug.Log("[Chat] `Add as a friend` ⇒ 自有云 friends.add 已确认：「" + (r.TargetName ?? who) + "」already=" + r.Already);
                                    }
                                    else
                                    {
                                        LastCloudAddNotice = r != null ? (r.Message ?? "") : "添加好友失败。";
                                        Debug.LogWarning("[Chat] `Add as a friend` 自有云未成功（code=" + (r != null ? r.Code : "null") + "，unconfirmed=" + (r != null && r.Unconfirmed) + "）⇒ " + LastCloudAddNotice);
                                    }
                                });
                            }
                            catch (System.Exception e)
                            {
                                Debug.LogWarning("[Chat] `Add as a friend` 自有云派发异常：" + e.GetType().Name);
                                started = false;
                            }
                            if (started) return;
                            // 检查后瞬间降级/离线：如实提示，⛔ 不落回离线本地表假装成功（toast 由这里弹，桥未接管）。
                            LastCloudAddNotice = "自有云连接不可用，添加好友请求未发送（已切回离线好友视图）。";
                            try { MessageToast.ShowError(LastCloudAddNotice, false); } catch (System.Exception) { }
                            Debug.LogWarning("[Chat] `Add as a friend` 自有云在线态刚结束（未发送）：" + LastCloudAddNotice);
                            return;
                        }
                        var res = m == null ? null : SocialOfflineStore.AddFriend(m.PlayerId, m.Sender);
                        if (res != null && (res.Ok || res.Outcome == SocialOfflineStore.AddFriendOutcome.AlreadyFriend))
                        {
                            if (_optAddFriend != null) _optAddFriend.Interactable = false;      // 原版：成功后 Add 钮置灰
                            if (res.Ok) Debug.Log("[Chat] `Add as a friend` ⇒ 🔶 离线本地好友表已加入「" + who + "」");
                        }
                        else
                        {
                            // 原版失败走 `CustomErrors/ErrorCloudscript`；离线目录查无此人时退回官方 CantFind 文案
                            string err = Loc.T("CustomErrors/ErrorCloudscript");
                            if (string.IsNullOrEmpty(err) || err == "CustomErrors/ErrorCloudscript") err = Loc.T("Demo/FriendsMenu/CantFind");
                            MessageToast.Show(err);
                            Debug.LogWarning("[Chat] `Add as a friend` 失败（" + (res != null ? res.Outcome.ToString() : "null") + "）⇒ 已提示：" + err);
                        }
                    }
                    else
                    {
                        // 🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥）：云在线 ⇒ 走自建云 `moderation.report`
                        //（有服务端 messageId 按消息举报；本地消息有 PlayerId 时退 `{reportedPid,reason}`；ok:true 只记日志、不弹离线提示；
                        // 语义失败/超时/401 由桥按既有 OfflineReportNotice 收口）。云未启用/离线/降级时 TryReport 返回 false ⇒ 下面的旧离线分支逐字不变。
                        if (!SocialCloudChatBridge.TryReport(m))
                        {
                            // 原版：`Report` 确认后走 `gameAnalytics.SendReportMessage(playerId, msg+data)`（分析/后台上报，无本地可见状态改变）。
                            // 会话447：离线无后端 ⇒ **不上报、不伪造成功**；但确认后不能毫无反应 ⇒ 给一条明确的离线边界提示（🔶 自拟文案）。
                            Debug.LogWarning("[Chat] `Report message`：离线边界 —— 未上报（原版走 `gameAnalytics.SendReportMessage`，需在线后端）。"
                                    + " 待上报内容：playerId=" + (m != null ? m.PlayerId : "<null>") + " sender=" + who
                                    + " text=\"" + (m != null ? (m.Text ?? "") : "") + "\"");
                            try { MessageToast.Show(OfflineReportNotice, false); } catch (System.Exception) { }
                            LastOfflineNotice = OfflineReportNotice;
                        }
                    }
                });
                return;
            }
            LogServerOnly(act);
        }

        /// <summary>确认之后**仍要服务器**的那两条（`SendReportMessage` / `AddFriendToList`）—— ⚠️ 2026-10-28（`B90-N5`）就地订正：原文把 `BlockPlayer` 也算在内，而它方法体 0 处后端调用、现已走 `Shell/ChatCache.BlockPlayer`。</summary>
        void LogServerOnly(string act)
        {
            Debug.Log("[Chat] `" + act + "`：要**服务器**（原版 `ChatPlayerOptionsPanel." + act.Replace(" ", "") + "`）。");
        }

        /// <summary>三条危险动作的确认文案。⚠️ **这几句是我们自拟的**：原版那三句是 I2 词条
        /// （`资料/普查产出_1013/WL2_四扇小窗.md:297` 现核：`…PopupButtonString` 那几个**不是序列化字段**、
        /// 运行时从 I2 填）⇒ 本地一个 value 都没有，⛔ 不硬套官方键。</summary>
        static string ConfirmTextOf(string act, string playerName)
        {
            // 会话446（C12–C14）：原版 `ChatPlayerOptionsPanel.ShowConfirmation` 的正文是 I2 词条（带发送者名）；
            // 旧实现自拟英文三句。现在逐条走官方键并 `string.Format(译文, 发送者名)`（`{0:0}` / 纯 `{0}` 对 string 都取原名）。
            string key;
            switch (act)
            {
                case "Block player": key = "MainMenu/Chat/BlockConfirmation"; break;
                case "Report message": key = "MainMenu/Chat/ReportConfirmation"; break;
                case "Add as a friend": key = "MainMenu/Chat/AddConfirmation"; break;
                default: key = "MainMenu/General/Confirm"; break;
            }
            string fmt = Loc.T(key);
            if (string.IsNullOrEmpty(fmt)) return "";
            string name = playerName ?? "";
            try { return string.Format(fmt, name); }
            catch (System.FormatException) { return fmt; }
        }

        /// <summary>确认弹窗（等价实现 = ShowConfirmation，原版判据 `ChatPlayerOptionsPanel.cs:168-221`）：
        /// OK ⇒ **先跑回调再关窗**；Cancel ⇒ 只关窗；`localizeTexts:false` + `closeOnEsc:false`。
        /// <para>⚠️ 原版两颗钮的词条是**运行时从 I2 填**的（同 `AllianceMemberOptionsPopup` 那一族）⇒ 本机读不到；
        /// 这里取本仓通用那一对 `MainMenu/General/OK` / `MainMenu/General/Cancel`
        /// （`Shell/CardDetailPopup.cs:2102-2103` 逐字段实读过同一对）—— **这是我们的选择，不是原版判据**。</para></summary>
        public void ShowConfirmation(string confirmationText, System.Action onConfirm)
        {
            var wm = Manager;
            if (wm == null)
            {
                Debug.LogWarning("[Chat] 没有 `WindowsManager` ⇒ 确认弹窗开不了（原版 `ShowConfirmation` 这一跳）");
                return;
            }
            wm.ShowPopUp(confirmationText, Loc.T("MainMenu/General/OK"),
                         onConfirm != null ? onConfirm : (System.Action)(() => { }),
                         Loc.T("MainMenu/General/Cancel"), null);
        }

        /// <summary>消息行数变化时重画当前页（自检用；原版是 `ChatTab.CheckMessages`）。</summary>
        public void RefreshMessages()
        {
            foreach (var t in tabs)
            {
                var ct = t as ChatTab;
                if (ct != null && ct.gameObject.activeSelf) ct.Rebuild();
            }
        }

        // ============================================================ 选项面板 / 禁言（2026-10-25 · E4 · 账 303/314/330/311）
        // 🔴 新增成员一律追加在类尾（同日纪律：本文件被账按行号引用得多，插进已有成员之间会把下游行号整体推移）。

        Label _optName;
        Label _inputHint;
        WindowButton _optAddFriend, _sendBtn;

        /// <summary>当前选项面板对着的那条消息（`null` = 面板没开 / 已收起）。自检读口。</summary>
        public SocialData.ChatMessage OptionsFor { get; private set; }

        /// <summary>= 原版 `ChatPanel.ShowOptionsPanel(message)` + `ChatPlayerOptionsPanel.ShowOptionsFor(message)`：
        /// 按**被点的那条消息**填面板并摆出来。判据逐句现读（`ChatPanel.cs:561-563` ·
        /// `ChatPlayerOptionsPanel.cs:74-112`）：① `title.text = messageData.playerName`；
        /// ② `AddButton.interactable = 好友表里查不到该 playerId`。
        /// <para>🆕 **2026-10-27（C5 · 账 328）**：**按行定位这一跳已接** —— 原版
        /// `ChatPlayerOptionsPanel.ShowOptionsFor` 里那句「x/z 取面板自己的、y 取被点消息的 `transform.position.y`」
        /// （判据 `decomp_full/ChatPlayerOptionsPanel__ShowOptionsFor.c:52-66` + `…__SetPositionInScreen.c`）：
        /// 我们全是画布 px ⇒ 等价 = **保持面板自身矩形的高与 x，把中心 y 平移到被点那一行**（⛔ 不夹边界，原版也不夹）。</para>
        /// <para>⚠️ 本地**没有** `playerId` 的写入方：`SocialData.ChatMessage.PlayerId` 是本轮新加的字段，
        /// 默认 null ⇒ ② 退化成「一律可点」（与改前同观感），但**链路已经通了**：真数据填上 id 与好友表
        /// 之后这两条自己就生效（⛔ 不编一个假 id）。</para></summary>
        public void ShowOptionsFor(SocialData.ChatMessage m, float rowCenterY = float.NaN)
        {
            if (_options == null) { Debug.LogWarning("[Chat] 选项面板没建起来（`_options == null`）—— 点不开"); return; }
            OptionsFor = m;
            if (_optName != null)
                _optName.SetText(m != null && !string.IsNullOrEmpty(m.Sender) ? m.Sender : "");
            if (_optAddFriend != null)
            {
                // 原版 `AddButton.interactable = 好友表里查不到该 playerId`；离线加好友也可只凭显示名成功入库 ⇒ 名字命中同样置灰
                bool alreadyFriend = m != null && (IsFriend(m.PlayerId) || SocialOfflineStore.IsFriendName(m.Sender));
                _optAddFriend.Interactable = !alreadyFriend;
            }
            _options.gameObject.SetActive(true); if (!float.IsNaN(rowCenterY)) { float dy = rowCenterY - (OptPanelR.y1 + OptPanelR.y2) * 0.5f; MenuDraw.ApplyPxRect(_options, _options.parent, new PxRect(OptPanelR.x1, OptPanelR.y1 + dy, OptPanelR.x2, OptPanelR.y2 + dy)); }
            Debug.Log("[Chat] 开选项面板：对着「" + (m != null ? m.Sender : "?") + "」（id=" + (m != null ? (m.PlayerId ?? "<无>") : "<无>") + "）"
                    + "（原版 `ChatPanel.ShowOptionsPanel → ChatPlayerOptionsPanel.ShowOptionsFor(message)`；"
                    + "Add/Block/Profile/Challenge 走离线本地权威，Report 仅离线边界提示）");
        }

        /// <summary>好友表里有没有这个 id（原版 `FriendsManager` 的本地等价）。
        /// ⚠️ `SocialData.Friend.Id` 是本轮新加的字段；空 id 一律当「查不到」。</summary>
        public static bool IsFriend(string playerId)
        {
            // ✅ 2026-10-27（C5 · 账 373）：规则**收口**到 `SocialData.IsFriend`（全仓唯一一份实现）。
            //    两处写同一规则 = 迟早不一致；这里保留同名包装，免破既有调用点。
            //    判据 = 原版 `FriendsData.IsFriend(string playerId)`（`FriendsData.cs:40`），按 id 查好友表。
            //    空 id 一律 false；好友表恒空 ⇒ 生产侧今天恒 false。
            return SocialData.IsFriend(playerId);
        }

        /// <summary>= 原版 `ChatPanel.OnTabChange()`（判据 `ChatPanel.cs:462-470`，逐句）：
        /// `base.OnTabChange()` → **`optionsPanel.SetActive(false)`** → `CheckChatBan()`。
        /// 🔴 原来我们**没有覆写** ⇒ 选项面板挂在 `Chat` 下、不随页签收 ⇒ 切页之后它还亮着（账 311①）。</summary>
        protected override void OnTabChange()
        {
            base.OnTabChange();
            if (_options != null && _options.gameObject.activeSelf)
            {
                _options.gameObject.SetActive(false);
                Debug.Log("[Chat] 切页 ⇒ 收起 `Player Options Panel`（原版 `ChatPanel.OnTabChange` 第一句）");
            }
            OptionsFor = null;
            CheckChatBan();
            // 🔶 会话454（自建云聊天桥）：切页后立刻停旧频道轮询并清游标；下一拍 Tick 按新页重新起算（Alliance 仅云在线∧当前云盟 overlay 有效时才归云，否则走旧本地视图/本地发送）。
            if (SocialCloudRuntime.Enabled) SocialCloudChatBridge.OnChannelChanged(this);
        }

        /// <summary>🔶 自己设计（非原版文案）：离线无法上报时的明确边界提示（`Report message` 确认之后弹；⛔ 不写「举报已提交」）。</summary>
        public const string OfflineReportNotice = "离线边界：当前未连接服务器，举报不会上报。";
        /// <summary>🔶 自己设计（非原版文案）：消息缺少玩家标识时的屏蔽边界提示（原版一定带 playerId）。</summary>
        public const string OfflineBlockNoIdNotice = "离线边界：这条消息没有玩家标识，无法屏蔽。";
        /// <summary>会话447：最近一次给用户看的离线边界提示（Report / 无 id 屏蔽 / 翻译收口）；自检读口（也允许自检清空）。</summary>
        public static string LastOfflineNotice { get; set; }

        /// <summary>🔶 会话453（自拟文案，非原版词条）：最近一次聊天选项 `Add as a friend` 走自有云 `friends.add` 的收口提示
        /// （pending = 等待服务器确认；成功 / 失败 = 桥回调里的 Message）。自检读口；默认 null ⇒ 离线路径从不写它。</summary>
        public static string LastCloudAddNotice { get; set; }

        /// <summary>= 原版 `ChatPanel.CheckChatBan()`（判据 `ChatPanel.cs:472-530`，逐句）：
        /// 按**当前页那个频道**问一次禁言 —— 禁言 ⇒ 发送键 / 输入框 `interactable = false` + 输入框写那句禁言文案；
        /// 没禁 ⇒ 都恢复、输入框清空。
        /// <para>🔴 **本地没有禁言数据源**：原版读 `PlayerDataManager.singletonManager.IsBannedFromChat(channelType)`
        /// （PlayFab 玩家档案）⇒ 接线口 = <see cref="ChatBanProvider"/>（**默认 null = 不禁言**）。</para>
        /// <para>⚠️ 两处**如实差异**（今天观感不受影响，因为默认不禁言）：
        /// ① 我们的「输入框」是**占位文字**（`MainMenu/Chat/TypeMessage`），没有真 `TMP_InputField`
        /// ⇒ 「清空输入框」那一支**不执行**（清掉占位串反而是错的样子）；
        /// ② 禁言文案原版是 I2 词条（本地无 value）⇒ 用 <see cref="BannedInputText"/> 那句自拟措辞。</para></summary>
        public void CheckChatBan()
        {
            int channelType = CurrentChannelType();
            // 会话446（C17）：测试钩子 `ChatBanProvider` 优先（旧 B102CHAT 的注入路径原样可用）；没设时走 🔶 本地可配置
            // per-channel 模拟禁言（SocialOfflineStore，默认全 false，可落盘）。两者都不是真实服务器封禁。
            bool banned = ChatBanProvider != null ? ChatBanProvider(channelType) : SocialOfflineStore.IsChannelMuted(channelType);
            if (_sendBtn != null) _sendBtn.Interactable = !banned;
            if (_inputHint != null)
                _inputHint.SetText(banned ? Loc.T("MainMenu/Chat/ChatBanned") : Loc.T("MainMenu/Chat/TypeMessage"));   // 官方词条（旧实现自拟英文 BannedInputText 已不用）
            if (banned)
            {
                var input = ChatSend.InputOf(this);
                if (input != null && input.Editing) input.EndEdit(false);      // 原版 CheckChatBan 把输入置为不可交互：正在编辑的也退出（TextInputField 无 Interactable 属性，闸在 Begin/Send 两道）
            }
            Debug.Log("[Chat] 禁言检查：频道 " + channelType + " ⇒ " + (banned ? "**已禁言**（发送键置灰 · 输入不可用 · 官方 ChatBanned 文案）" : "没禁言")
                    + (ChatBanProvider == null ? "（数据源 = SocialOfflineStore 本地模拟禁言）" : "（数据源 = 测试注入 ChatBanProvider）"));
        }

        /// <summary>禁言判据的接线口：参数 = 频道号（`0 = Global` / `1 = Alliance`，同 `ChatChannel.ChannelType`）。
        /// **默认 `null` = 一律没禁言**（本地没有 `PlayerDataManager.IsBannedFromChat` 的等价数据）。</summary>
        public static System.Func<int, bool> ChatBanProvider;

        /// 🔶 自己设计（非原版）：禁言时输入框里那句 `BannedInputText` · 原版是 I2 词条、本地无 value（原版判据拿不到） · TODO(谁定的)｜原注：<summary>禁言时输入框里那句。⚠️ 原版是 I2 词条（本地无 value）⇒ **这句是我们自拟的**。</summary>
        public const string BannedInputText = "You are banned from this chat channel.";

        /// <summary>当前页那个频道的号（`0 = Global` / `1 = Alliance`）—— 取不到页时按 0。</summary>
        public int CurrentChannelType()
        {
            string ch = CurrentChannelName;
            return ch == "Alliance" ? 1 : 0;
        }

        /// <summary>当前页的频道名（没有活动页 ⇒ 本实例订阅的第一个频道，恒为 Global）。</summary>
        public string CurrentChannelName
        {
            get
            {
                var tab = CurrentTabView as ChatTab;
                if (tab != null && !string.IsNullOrEmpty(tab.Channel)) return tab.Channel;
                return _activeChannels.Count > 0 ? _activeChannels[0] : "Global";
            }
        }
    }


    // ==================================================================
    //  `ChatMessageRow`（原版 `ChatMessageUI`，行模板 RT `7760131448890879999`）
    // ==================================================================

    /// <summary>消息行（聊天窗里**唯一**的「一行长什么样」的判据 —— §A·2 第 126–138 行）。
    /// 行里**两套头**：`Player Header`（自己发的，头像靠右）/ `Friend Header`（别人的，头像靠左），
    /// 同一时刻只亮一套；正文 `Message` 永远在 y=47。⚠️ 那个 y 是普查**按 uGUI 重算**的
    /// （`menu_dump` 因为 `m_IgnoreLayout` 那个 bug 把行内 y 全算偏了，§0·1 + §A·2 那两段）。
    /// 🔴 **行内一律按「相对行左上角」的偏移摆**（普查找那张表用的就是相对值；行宽由 viewport 给）——
    /// 别拿某个子节点的**世界坐标**去当像素用（那是两套单位，混了会静默摆歪）。</summary>
    public static partial class ChatMessageRow
    {
        const float PadX = 25f;          // 表里 `Player Header`/`Message` 的 x1 = 25.00
        const float HeadTop = RowPadTop, HeadH = 25f;   // #N127：头部的顶偏移就是 VLG 的 `m_Padding.Top` ⇒ 引用唯一写点，⛔ 别再写死 10
        const float MsgTop = 47f;
        const float PBW = 146.03f, PBH = 163.14f;   // `Profile border` 146.03×163.14
        const float PBdx = 45f, PBdy = 15f;         // `a=(1,1) p=(0.5,1) pos=(45,15)`（自己发）/ `a=(0,1) pos=(-45,15)`（别人）

        /// <summary>一段文字 + **按裁切边界处理**（🆕 2026-10-05 · A38 顺手发现①）。
        /// 语义与 `MatchLogRow.Text` 逐条对齐（那一族两扇窗共用）：① **整块在框外 ⇒ 连节点都不建**
        /// （收口到 `MenuDraw.Visible`）；② 压在框边上的字**真的切**（`MenuDraw.ClipText` —— 原版
        /// `RectMask2D` 对文字与图**一视同仁**，TMP 逐字夹顶点 + 按同一仿射改 uv）。
        /// ⚠️ 裁的时机：`ClipText` 必须在**字号/换行/对齐都定完**之后调（`SetGlyphHeight` /
        /// `SetAutoFitBox` / `RefreshBounds` 任何一次重排都会把 mesh 重算回去）⇒ 本函数的调用方
        /// 一律「先建 → 再 `Align*` → 最后 `ClipText`」。
        /// 🆕 **2026-10-05（A78①）**：`clipSoft` = 软边（原版 `RectMask2D.m_Softness`，画布像素）——
        /// 原版掩码对文字**也是逐像素削 alpha** 的，所以文字不吃软边就等于「边带那一条不对」（静默）。
        /// ⚠️ 它**没有默认值**：漏传要**编不过**（照 `MenuDraw.Rect` 的 `uv0` 那条纪律），不是运行期静默。</summary>
        static Label Text(Transform p, PxRect r, string s, Color col, string n, float px, int q, PxRect? clip,
                          Vector2 clipSoft, bool alignLeft = false, bool alignRight = false,
                          TmpFont.Face face = TmpFont.Face.LatinCardBody)   // ✅ 已复刻（2026-11-05 · B148-W6）：缺省面 Cjk→Pragati（判据 `B144` §1·1；中文仍由 `Label.ActualFace` 翻回 CJK）
        {
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：改走 **`VisibleAbove`**（节点态那一版）——
            //   调用点（`ChatTab.Rebuild`）现在传的 `clip` 是 `null`（裁切状态在视口节点上）
            //   ⇒ 沿用裸 `Visible` 的话这里**永远放行**（静默：压在视口外的整行文字照建）。
            if (!MenuDraw.VisibleAbove(p, r, clip)) return null;
            // 🔴 **2026-10-12（A406）：本口【故意不加】`autoMaxPx` / `autoBasePx`** ——
            //   它的调用点全是 `ChatMessageRow`（独立根 `bundle_mainmenualwaysloaded_assets_all/GameObject/ChatMessageRow.json`）
            //   的件，而那一族**原版 `m_enableAutoSizing = 0`**（判据：
            //   `python 工具/menu_dump.py bundle_mainmenualwaysloaded_assets_all "ChatMessageRow" --depth 8 --md`
            //   ⇒ `Player Header/Sender` fs=18 基准=18 · `Time` 同 · `Message` fs=22 基准=22，**都没有 `auto[…]` 段**）
            //   ⇒ 上限/base **两格对本站不适用**；本口也固定传 `autoMinPx = 0f` ⇒ **与原来逐位等价**，
            //   **不需要**多开两个形参（多开=留一个永远不会被填的口）。
            //   ⚠️ **2026-10-14（A527）就地订正（铁律 5）**：这句原来写「它的**四个**调用点」——
            //   **现读只有 3 处**（`ChatMessageRow.Build` 里的 `Sender` / `Time` / `Message`；
            //   A406 立项时那 3 处在 `:678`/`:680`/`:698`，A435 阶段 2 之后漂到 `:722`/`:724`/`:749`）。
            //   **结论不变**（三处都是 `ChatMessageRow` 的件 ⇒ 不上上限/base 那两格），被订正的只是那个数。
            var lb = MenuDraw.TextBox(p, r, s, col, n, px, 0f, q, face: face);
            if (lb == null) return null;
            if (alignLeft) MenuDraw.AlignLeft(lb, r);
            else if (alignRight) MenuDraw.AlignRight(lb, r);
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：原来这里是 `if (clip.HasValue) MenuDraw.ClipText(...)`。
            //   `clip` 现在恒为 `null` ⇒ 那个守卫恒假 ⇒ **这一族文字整块不吃裁切**（静默）。
            //   ⇒ 改成**无条件调**：`MenuDraw.ClipText` 内部自己解析（`ViewportClip.Resolve`）——
            //   没有节点、也没有显式框时它会**早退返回 false**（不会白挂守卫）；
            //   有节点时按**当下**的节点框裁（守卫每次重排都重新解析，A484 的判据）。
            //   ⚠️ 交出去的 `clip` 必须是**调用方原样那一份**（这里就是 `null`）—— ⛔ 别把解析后的框传进来。
            MenuDraw.ClipText(lb, clip, clipSoft);
            return lb;
        }

        /// <param name="clip">**显式覆盖**那一档的裁切边界（画布像素；`null` = 交给父链上的视口节点）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：生产调用点（`ChatTab.Rebuild`）现在传 **`null`** ——
        /// 裁切状态长在 `ChatTab/Viewport` 那颗 `ViewportClip` 上（迁移前是逐件传那一页的 `Viewport`）。
        /// 图/九宫格/命中区各自吃 `clip`（`MenuDraw` 那三个口传到 `Resolve`，非空 = 显式赢、`null` = 沿父链），
        /// 文字走上面那个 `Text` 包装。
        /// ✅ 软边（原版 `Viewport` 的 `m_Softness = (0,22)`）**已接**（🆕 2026-10-05 · A78①）——
        /// 值来自 `ChatTab.VpSoft`（原档逐字实读）；⚠️ **节点在时以节点的 `softness` 为准**，
        /// 本参数是**回落那一档**的带宽。
        /// 🔴 **命中区照旧【不吃】软边**（`MenuDraw.Hit` 故意不收它）：原版 `m_Softness` 只改渲染
        /// （掩码在 shader 里削 alpha），射线那一面只看矩形 ⇒ 命中区跟着缩就是**行为偏离**。</param>
        /// <param name="clipSoft">软边带宽（画布像素 · `(0,0)` = 硬边）。见 `ChatTab.VpSoft`。</param>
        public static void Build(ChatPanel win, Transform content, SocialData.ChatMessage m, PxRect r,
                                 PxRect? clip = null, Vector2 clipSoft = default(Vector2))
        {
            var row = MenuDraw.Node(content, "ChatMessageRow", r);
            float w = r.W;

            // `RowBackground`：`a=(0,0)-(1,1)` 全拉伸 · `WF_9Sliced` 九宫 (62,62,62,62)
            // 🔴 **2026-10-25（N9 · 账 300）**：**底色分两侧**。原来两侧都吃预制体模板色
            //   `(0.00392,0.0143,0.106,0.706)` —— 原版运行期在 `ChatMessageUI.Set` 里按 `isPlayer` 换掉：
            //   `background.color = isPlayer ? (0.0431,0.0941,0.1333,0.808) : (0.1059,0.0039,0.0039,0.706)`
            //   （判据 = prefab `bundle_mainmenualwaysloaded_assets_all/MonoBehaviour/
            //    MonoBehaviour_-7156338170297815041.json` 实读）。⇒ 见 `RowBgColor`。
            var bgTex = win.Art("WF_9Sliced");
            if (bgTex != null)
                MenuDraw.Nine(row, bgTex, r, new Vector4(62f, 62f, 62f, 62f), bgTex.width, bgTex.height,
                              ChatPanel.QContent, RowBgColor(m.Mine), true, "RowBackground",
                              clip: clip, clipSoftness: clipSoft);

            // 🔴 **2026-10-25（N9 · 账 301）**：**左右内边距按发信侧交换**。原版 `ChatMessageUI.SetLayout`
            //   把两个 padding 对调（prefab 的 VLG 基准是 `L25 / R60 / T10 / B10`）：
            //   **自己发 = L25 / R60**（名字在左、头像在右）、**别人发 = L60 / R25**。
            //   我们原来两侧恒 25 ⇒ 内容在「头像那一侧」多出 **35px**，头像自己（`PBdx` 是相对头内边距沿算的）
            //   也跟着偏 35。⇒ 见 `RowPadLeft` / `RowPadRight`（⛔ 别在别处再写一份 25/60）。
            float padL = RowPadLeft(m.Mine), padR = RowPadRight(m.Mine);

            // 头部：自己发的那套（`Player Header`）或别人的那套（`Friend Header`）
            var headR = new PxRect(r.x1 + padL, r.y1 + HeadTop, r.x2 - padR, r.y1 + HeadTop + HeadH);
            var head = MenuDraw.Node(row, m.Mine ? "Player Header" : "Friend Header", headR);

            // `Sender`（绿）与 `Time`（灰）铺在同一个矩形上：**一份左对齐、一份右对齐**
            // —— 自己发 ⇒ 名字靠右、时间靠左；别人发 ⇒ 反过来（两套头是镜像的）。
            var sR = new PxRect(headR.x1, headR.y1, headR.x2, headR.y1 + 24.38f);
            Text(head, sR, m.Sender ?? "", new Color(0.337f, 0.843f, 0.4f, 1f), "Sender", 18f, ChatPanel.QHead, clip,
                 clipSoft, alignLeft: !m.Mine, alignRight: m.Mine, face: TmpFont.Face.LatinCardBody);
            Text(head, sR, SocialData.TimeText(m), new Color(0.84f, 0.84f, 0.84f, 1f), "Time", 18f, ChatPanel.QHead, clip,
                 clipSoft, alignLeft: m.Mine, alignRight: !m.Mine, face: TmpFont.Face.LatinCardBody);

            // 头像框（`Profile border` + 里面的立绘）：自己发贴**右沿**（+45）、别人发贴**左沿**（−45），
            // 顶边都从头部顶边往上 15（`p=(0.5,1) pos.y=15`）。
            float pcx = m.Mine ? (r.x2 - padR + PBdx) : (r.x1 + padL - PBdx);
            var pbr = new PxRect(pcx - PBW * 0.5f, headR.y1 - PBdy, pcx + PBW * 0.5f, headR.y1 - PBdy + PBH);
            var pb = MenuDraw.Node(head, "Profile border", pbr);
            // ⚠️ 框与立绘的**先后照原版**：框（`Profile border` 自己身上的 Image）先、立绘（它唯一的子节点）后
            //    ⇒ 立绘盖住框（框心是不透明黑，立绘在下面就会整块看不见）。
            MenuDraw.Rect(pb, win.Art("Player_Profile_Border"), pbr, "Border", ChatPanel.QFrame, null, true, clip,
                          clipSoft);
            var pcR = new PxRect(pbr.x1 + 2.8f - 127.59f, pbr.y1 + 16.3f - 128.6f,
                                 pbr.x1 + 2.8f + 127.59f, pbr.y1 + 16.3f + 128.6f);
            MenuDraw.Rect(pb, string.IsNullOrEmpty(m.AvatarArt) ? null : CardArt.Cosmetics(m.AvatarArt),
                          pcR, "Profile content", ChatPanel.QAvatar, null, true, clip, clipSoft);

            // 正文（`Message`：22px · Left/Top · 折行）—— 顶边恒在 y=47（= padT10 + 头高25 + 间距12）
            // 🔴 **2026-10-14（A525）**：原来两侧对齐一个都没传 ⇒ 标签留在矩形中心（画成居中）；`alignLeft: true` 才是原版 `Left/Top` 的另一半。
            //   **上面那句注释一直是对的、是代码不对**（`H37 §四·3` 把它列在「没查全」里、W403 补跑 dump 查实）。
            //   判据 = 原版 `menu_dump … bundle_mainmenualwaysloaded_assets_all "ChatMessageRow" --depth 8 --md`：
            //     `| ·1 | Message | … | 'This is the message' 字号=22.0 基准=22.0 对齐=Left/Top 折行=1 色=(1,1,1,1) |`
            // 🆕 **2026-10-31（B106_W13）**：**框高改为随行高**（原来写死 `r.y1 + MsgTop + 30f` ⇒ 多行消息会溢出）。
            //   行高由 `ChatTab.RowHeightFor` 按原版 CSF 算式给（`57 + 正文实测高`，与 OSA `_DefaultItemSize 60` 取大）⇒ 底边 = `r.y2 − 10`（10 = 原版 VLG 的 `m_Padding.Bottom`）。
            var msgLb = Text(row, new PxRect(r.x1 + padL, r.y1 + MsgTop, r.x2 - padR, r.y2 - RowPadBottom), BodyText(m),
                 Color.white, "Message", 22f, ChatPanel.QText, clip, clipSoft, alignLeft: true,
                 face: TmpFont.Face.LatinCardBody); if (msgLb != null) msgLb.CjkFallbackFace = true; ApplyTranslationFont(msgLb, m);   // B109_E21：原版从不整颗翻面 —— 拉丁面 + CJK fallback（判据 `判据/B109_D1_八条红.md` §3 修法 A）

            // 点头像 ⇒ 开玩家选项面板（原版 `ChatMessageUI.OnMessageClicked` / `ChatPlayerOptionsPanel`）
            // ⚠️ `clip` 也传下去（判据 = 原版 `RectMask2D` 的**射线那一面**：框外的点判不中任何东西）
            //    ⇒ 滚出视口的行**点不到**、压在视口边上的命中区**截到视口内**。
            // 🔴 **2026-10-25（E4 · 账 303/314/330 同一根因）**：原来这里只是「面板显隐取反」——
            //   **被点的那条消息 `m` 整个丢了** ⇒ 面板标题恒为 prefab 样例串、`Add as a friend` 恒可点、
            //   也没法按行定位。原版那三跳是：
            //     `ChatMessageUI.ShowOptions()`（`:270`）→ `ChatPanel.ShowOptionsPanel(message)`（`:561-563`，
            //     三行就一句 `optionsPanel.ShowOptionsFor(message)`）→
            //     `ChatPlayerOptionsPanel.ShowOptionsFor(ChatMessageUI message)`（`:74-112`）。
            //   ⇒ 现在把 `m` 原样传下去（`ShowOptionsFor` 是唯一消费口）。
            // 🔴 **2026-10-27（C5 · 账 296/299/328）**：① 头像命中区**只给「别人」那一侧**（原版 `portraitButton`
            //   只挂在 `Friend Header` 的 `Profile border` 上 —— 自己发的头像点不到，我们原来两侧都建）；
            //   ② **整行命中**挂在那颗 `MessageHit` 上 ⇒ 原版 `messageButton → OnMessageClicked`；
            //   ③ 队列：整行 = `QHit`（**必须高于 `Absorb` 那层 `QHit−1`**，否则聊天框底的吸收层先吃掉），
            //   头像 = `QHit+1`（高于整行 ⇒ **点头像优先**，不然点谁都退化成「点行翻译」）。
            if (!m.Mine) MenuDraw.Hit(pb, "Hit", pbr, ChatPanel.QHit + 1, () => win.ShowOptionsFor(m, (r.y1 + r.y2) * 0.5f), clip: clip); MenuDraw.Hit(row, "MessageHit", r, ChatPanel.QHit, () => OnRowClicked(win, m), clip: clip);
        }

        // ============================================================ 分侧参数（2026-10-25 · 账 300/301）
        // 🔴 **新增成员一律追加在类尾**（2026-10-25 纪律）：本文件被别的账/报告按行号引用得多，
        //    插进已有成员之间会把下游行号整体推移（同一天在 `Net/NetBattle.cs` 上踩过一次）。

        /// <summary>行底色分两侧（原版 `ChatMessageUI.Set` 里那句 `background.color = isPlayer ? A : B`）。
        /// <para>判据 = prefab `bundle_mainmenualwaysloaded_assets_all/MonoBehaviour/
        /// MonoBehaviour_-7156338170297815041.json` 实读：自己发 `(0.0431, 0.0941, 0.1333, 0.808)` ·
        /// 别人发 `(0.1059, 0.0039, 0.0039, 0.706)`。</para>
        /// <para>⚠️ 我们原来两侧都吃**预制体模板色** `(0.00392, 0.0143, 0.106, 0.706)` ——
        /// 那不是任何一侧的运行期色（账 300 的 P1）。</para></summary>
        public static Color RowBgColor(bool mine)
        {
            return mine ? new Color(0.0431f, 0.0941f, 0.1333f, 0.808f)
                        : new Color(0.1059f, 0.0039f, 0.0039f, 0.706f);
        }

        /// <summary>行左内边距（原版 `ChatMessageUI.SetLayout` 的两个 padding **按发信侧对调**：
        /// 自己发 = L25 / R60（名字在左、头像在右）；别人发 = L60 / R25）。
        /// ⚠️ 判据只此一处，⛔ 别在别处再写一份 25/60。</summary>
        public static float RowPadLeft(bool mine) { return mine ? PadX : PadX + PadSwap; }
        /// <summary>行右内边距（同上）。</summary>
        public static float RowPadRight(bool mine) { return mine ? PadX + PadSwap : PadX; }
        /// <summary>两个 padding 的差（60 − 25）。原版 `namePadding = 60` · `timePadding = 25`。</summary>
        public const float PadSwap = 35f;

        // ============================================================ 🆕 2026-10-27（C5 批 · 账 299）
        // 🔴 纪律：这一段**追加在类尾**（本文件被账按行号引用 ⇒ 只允许末尾追加）。
        static readonly HashSet<string> _saidOnce = new HashSet<string>();

        /// <summary>= 原版 `ChatMessageUI.OnMessageClicked()`（**逐句**，判据
        /// `out_cpp2il_dev_ilspy/ChatMessageUI.cs:280-315`）：① `type ∈ {Announcement(100), Message(50)}`
        /// ⇒ `TranslateMessage()`（走远端 `TranslationService`）；② `type == DeckShare(150)`
        /// ⇒ 取 `data` 的末行 → `CardDeck.DeserializeDeckString` → 开 `DeckInfoPopup`（**Import** 态）。
        /// <para>⚠️ **两处如实差异**：① 翻译走远端 ⇒ 本地**只出声一次、保持原文**
        /// （⛔ 不假装翻译过；`TranslationStatus` 三态字段留在 `SocialData.ChatMessage` 上给账 302 消费）；
        /// ② 卡组串用本仓的 `DeckLibrary.ImportString`（= 原版 `DeserializeDeckString` 的等价件，
        /// 与 `Shell/CollectionData.ImportDeck` 同一条链，⛔ 不另写一份解析）。</para></summary>
        static void OnRowClicked(ChatPanel win, SocialData.ChatMessage m)
        {
            if (win == null || m == null) return;
            if (m.Type == SocialData.ChatMessage.TypeMessage || m.Type == SocialData.ChatMessage.TypeAnnouncement)
            {
                // 会话447（C18）：原版 `TranslateMessage()` 的三态机照原样走 —— `Normal → Translating`（官方「正在转换」尾注 +
                // 绿材质）→ 调 `TranslationService.Translate(msg, onSuccess, onError)`。离线没有翻译服务（请求不可达）⇒
                // **只可能走 onError 那支**：稍后自动回 `Normal`、保持原文，并给一条明确的离线边界提示。
                // ⛔ 绝不把状态置成 `Translated(2)` / 不编译文（不伪装成功）。
                BeginTranslate(win, m);
                return;
            }
            if (m.Type != SocialData.ChatMessage.TypeDeckShare)
            {
                if (_saidOnce.Add("type" + m.Type))
                    Debug.Log("[Chat] 点消息行：类型 " + m.Type + " 在原版 `OnMessageClicked` 里**没有分支**（只有 50/100/150 三档）⇒ 什么都不做。");
                return;
            }
            // ---- DeckShare：`data` 的**末行**才是卡组串（原版 `data.Split("\n")` → `Enumerable.Last`）
            string data = m.LocData;
            if (string.IsNullOrEmpty(data))
            {
                Debug.LogWarning("[Chat] `DeckShare` 消息没有 `LocData`（原版 `data`）⇒ 打不开卡组详情（⛔ 不编一个空卡组）。");
                return;
            }
            int cut = data.LastIndexOf('\n');
            string deckString = cut >= 0 ? data.Substring(cut + 1) : data;
            var deck = RuleEngine.DeckLibrary.ImportString(deckString, CollectionData.Card);
            if (deck == null)
            {
                Debug.LogWarning("[Chat] `DeckShare` 的卡组串**解析不出来** ⇒ 打不开卡组详情（⛔ 不静默）。");
                return;
            }
            var mgr = win.Manager;
            if (mgr == null)
            {
                Debug.LogWarning("[Chat] 没有 `WindowsManager` ⇒ `DeckShare` 的卡组详情开不了。");
                return;
            }
            var info = new CollectionData.DeckInfo
            {
                Name = deck.Name ?? "",
                WarlordId = deck.WarlordId,
                Count = deck.CardIds != null ? deck.CardIds.Count : 0,
                CardbackId = deck.CardbackId,
                GameMode = deck.GameMode,
            };
            var hero = CollectionData.Card(deck.WarlordId);
            info.Faction = hero != null ? hero.Faction : "";
            // 原版 = `new DeckInfoContext(deck, Import, selectButton: null, checkOwnership, editButtonAction: null)`
            // ⇒ 我们的等价构造 = `CreateForPicked(…, State=Import, isPlayerDeck:false（别人的分享）, 无选卡组钮)`
            var popup = DeckInfoPopup.CreateForPicked(mgr, -1, deck, info,
                                                      DeckInfoPopup.DeckInfoState.Import, false, null, null);
            mgr.OpenWindow(popup);
            Debug.Log("[Chat] `DeckShare` ⇒ 开 `Deck info Popup`（**Import** 态）· 卡组「" + info.Name + "」"
                    + "（原版 `ChatMessageUI.OnMessageClicked` → `WindowsManager.OpenWindow<DeckInfoPopup>(context)`）");
        }
    }


    // ==================================================================
    //  `ChatSend`（原版 `ChatPanel.SendMessage(string)` 的**本地等价**）
    // ==================================================================

    /// <summary>聊天窗「输入框 / 发送键」那两个口的实现。
    /// <para>🔴 **为什么单开一个文件尾部的静态类、而不往 `ChatPanel` 类里加成员**：
    /// `Shell/ChatPanel.cs` 被账按 `文件:行号` 引用 40+ 处（`账/社交_聊天.tsv` 里 `ChatMessageRow`
    /// 那一族全在 700–960 行）⇒ 往 `ChatPanel` 类里插成员会把它们**整体推移**。本类追加在**文件末尾**
    /// （`ChatMessageRow` 之后、命名空间收尾之前）⇒ 上面**每一行的行号零变化**（同族先例 = 本文件里的
    /// 静态类 `ChatMessageRow`）。</para>
    /// <para>🔴 **口径**：用户 2026-09-26「**网络聊天暂时不做，界面照建**」。真正的收发走 Photon Chat
    /// （已关服，判 D）；但「点了只打日志」属**静默失败**（铁律：不许静默）⇒ 现在做**本地回显**：
    /// 消息进 `SocialData.ChatMessages`，自己那一页立刻多一行（= 玩家在自己屏幕上真的看见自己发的话）。
    /// ⛔ 它**不假装发出去了**：每次发送都**出声**说明「只在本机回显、对端收不到」。</para>
    /// <para>判据：原版 `ChatPanel.SendMessage(string)`（`ChatPanel.cs:687`，方法体内经
    /// `ChatGlobalManager.SendMessage*` 走 Photon）· 输入框那颗 `EverguildInputField` 的
    /// `m_CharacterLimit = 200` / `m_ContentType = Standard` / `m_LineType = SingleLine`
    /// （判据 = `assets_full/bundle_menus_assets_all` 的 `ChatPanel/Holder/Chat/Enter Text/InputField (TMP)`；
    /// 普查原文 `资料/普查产出_0927/聊天窗与挑战弹窗.md:73`）。</para></summary>
    public static class ChatSend
    {
        /// <summary>输入框容量 —— 原版 `EverguildInputField.m_CharacterLimit = 200`（判据见类头）。</summary>
        public const int CharLimit = 200;

        /// <summary>输入框那颗节点（原版 `ChatPanel/Holder/Chat/Enter Text/InputField (TMP)`）。
        /// ⛔ 按**路径**找，不按兄弟序（本窗的子件顺序改过多次）。</summary>
        public const string InputPath = "Holder/Chat/Enter Text/InputField (TMP)";

        /// <summary>正文那颗 `Label`（原版 `Text Area/Text`；2026-10-30 新建，⛔ 别和 `Placeholder` 混）—— ⚠️ `B150` #7：2026-11-04（`B141-W68`）在 `InputField (TMP)` 与本颗之间补了原版那层 `Text Area`（`:241` 的 `ViewportClip.Hang`）⇒ 路径必须多这一层。</summary>
        public const string TextPath = "Holder/Chat/Enter Text/InputField (TMP)/Text Area/Text";

        /// <summary>发送键那颗节点的路径（原版 `Enter Text/Button`）。</summary>
        public const string SendPath = "Holder/Chat/Enter Text/Button";

        /// <summary>最后一次发出去的正文（自检读口；`null` = 还没发过）。</summary>
        public static string LastSent { get; private set; }
        /// <summary>成功本地回显的条数（自检读口）。</summary>
        public static int SendCount { get; private set; }

        /// <summary>🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥）：云端已异步受理一条发送（只记「最后发出的正文」，回执/回退落地前不计入 SendCount）。</summary>
        internal static void NoteCloudSendAccepted(string text) { LastSent = text ?? ""; }

        /// <summary>🔶 与上同：云端发送最终在本机落地一行（回执并入 / 己方历史回声认领 / 回退本机回显）⇒ 计入 SendCount 恰好一次（由桥的发送记录保证不重复）。</summary>
        internal static void NoteCloudSendLanded(string text) { LastSent = text ?? ""; SendCount++; }

        /// <summary>输入框那颗可输入件（没建起来 ⇒ `null`，调用方必须**出声**）。</summary>
        public static TextInputField InputOf(ChatPanel win)
        {
            if (win == null) return null;
            var t = win.transform.Find(InputPath);
            return t != null ? t.GetComponent<TextInputField>() : null;
        }

        /// <summary>正文那颗 `Label`（自检读口；`null` = 没建起来）。</summary>
        public static Label TextLabelOf(ChatPanel win)
        {
            if (win == null) return null;
            var t = win.transform.Find(TextPath);
            return t != null ? t.GetComponent<Label>() : null;
        }

        /// <summary>当前页那个频道的号（`0 = Global` / `1 = Alliance`）—— 与 `ChatPanel.CurrentChannelType()` 同口径，
        /// 但那边是 `private` ⇒ 本类自己算一遍（⛔ 只有这一份实现：`ChatPanel.Channels` 是唯一真值）。</summary>
        public static int ChannelIndexOf(ChatPanel win)
        {
            // 会话446：频道号按实例当前页的频道名映射（Global=0 / Alliance=1）；没开页回落 0
            return win != null ? win.CurrentChannelType() : 0;
        }

        /// <summary>当前页那个频道是否**已禁言**（原版 `PlayerDataManager.IsBannedFromChat(channelType)`；
        /// 本仓的接线口 = <see cref="ChatPanel.ChatBanProvider"/>，默认 `null` = 一律没禁言）。</summary>
        public static bool IsBanned(ChatPanel win)
        {
            int ch = ChannelIndexOf(win);
            var p = ChatPanel.ChatBanProvider;
            return p != null ? p(ch) : SocialOfflineStore.IsChannelMuted(ch);      // 会话446：测试注入优先；没注入 ⇒ 🔶 本地模拟频道禁言（默认 false）
        }

        /// <summary>= 点输入框（原版 `TMP_InputField` 自己吃 `IPointerClickHandler` ⇒ 进编辑态）。
        /// <para>禁言时**不进编辑**（原版 `CheckChatBan` 把输入框 `interactable = false`）。</para></summary>
        public static void Begin(ChatPanel win)
        {
            // 🆕 会话462：真实 Player 离线游客不可使用聊天 —— 输入框不进入编辑（账号态照旧）。
            if (!AccountGuestPolicy.ChatAllowed) { Debug.Log("[Chat][AccountGate] 离线游客：聊天输入被禁（登录账号后可用）"); return; }
            var input = InputOf(win);
            if (input == null)
            {
                Debug.LogWarning("[Chat] 输入框那颗 `TextInputField` 不在（`" + InputPath + "`）⇒ **点输入框打不了字**（如实说，不静默）");
                return;
            }
            if (IsBanned(win))
            {
                Debug.LogWarning("[Chat] 当前频道**已禁言** ⇒ 输入框不进入编辑（原版 `ChatPanel.CheckChatBan` 把输入框置灰）。");
                return;
            }
            input.BeginEdit();
            // 🔶 会话454：日志按「当前频道此刻是否由自有云接管」如实输出（只改措辞，不改行为）；未接管/离线时保留原离线文案逐字不变。
            string channel = win != null ? win.CurrentChannelName : "Global";
            bool cloudTakeover = SocialCloudChatBridge.IsChannelCloudActive(channel);
            if (cloudTakeover)
            {
                Debug.Log("[Chat] 输入框进入编辑 —— 当前频道「" + channel + "」由自有云在线接管：按发送键将走自有云 chat.send（channel=" + channel
                        + "，异步受理；回执成功才作为服务端消息并入，失败则本机回显并提示未送达云端）。");
            }
            else
            {
                Debug.Log("[Chat] 输入框进入编辑 —— ⚠️ **离线**：打进去的字按发送键只会在**本机**回显一行、对端收不到"
                        + "（原版这一路走 Photon Chat，已关服；用户 2026-09-26 口径「网络聊天暂不做，界面照建」）。");
            }
        }

        /// <summary>= 原版 `ChatPanel.Update()` 里那条「**回车发送**」（判据 `decomp_full/ChatPanel__Update.c:7-16`）：
        /// `GetKeyDown(KeypadEnter = 0x10F) || GetKeyDown(Return = 0x0D)`，且 **左 Shift `0x130` / 右 Shift `0x12F` 都没按**
        /// ⇒ 走与发送键**同一段**逻辑（原版那两处是同一份代码的两份拷贝：`Update` 与 `TrySendMessage`）。
        /// <para>⚠️ **如实差异（还没接的那一半）**：原版这一段在 `Update` 里**全局收键**（输入框没焦点也能发）；
        /// 我们只在**编辑态**收 Enter（借 `TextInputField` 的 `onSubmit` 回调）⇒ 焦点外按 Enter 不发。
        /// 要完全对齐得给 `ChatPanel` 加一个 `Update` —— 本文件被账按行号引用 40+ 处，插成员会把它们整体推移，
        /// 所以**这一条留在账上，下一轮再做**（⛔ 不是「不做」）。</para></summary>
        public static void SubmitByEnter(ChatPanel win)
        {
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager：`leftShiftKey/rightShiftKey.isPressed` → `Input.GetKey(KeyCode.LeftShift/RightShift)`，1:1）
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                Debug.Log("[Chat] Enter + Shift ⇒ **不发**（原版 `ChatPanel.Update` 里 Shift 按住时跳过发送，只退出编辑）。");
                return;
            }
            Send(win);
        }

        /// <summary>= 点发送键（原版 `ChatPanel.SendMessage(string)` → `ChatGlobalManager.SendMessageToChannel/…`）。
        /// <para>本地等价 = **回显进 `SocialData.ChatMessages`**（`ChatTab.Rebuild` 按 `Channel` 过滤后画出来）
        /// ＋ 清空输入框 ＋ 重画当前页。⚠️ 与原版的**唯一差异**：不经过网络 ⇒ 对端看不到（如实出声）。</para>
        /// <returns>`true` = 真的多了一行（自检读口）；`false` = 空串 / 禁言 / 没有输入框（三种都出声）。</returns></summary>
        public static bool Send(ChatPanel win)
        {
            // 🆕 会话462：游客兜底 —— 即使有旧窗口实例/直调，也不走云发送也不走本地回显。
            if (!AccountGuestPolicy.ChatAllowed) { Debug.Log("[Chat][AccountGate] 离线游客：发送被拒（不写本机聊天档、不发云）"); return false; }
            if (win == null)
            {
                Debug.LogWarning("[Chat] 发送键：没有窗实例 ⇒ 不发（不静默）。");
                return false;
            }
            var input = InputOf(win);
            if (input == null)
            {
                Debug.LogWarning("[Chat] 发送键：输入框那颗 `TextInputField` 不在（`" + InputPath + "`）⇒ 拿不到正文、不发（如实说）。");
                return false;
            }
            string text = ChatPanel.StripRichTextTags(input.Value);   // #N91：原版 `m_OnValueChanged → TextMessageValidationTools.RemoveRichTextTags`（`ChatPanel.cs:154-161`）
            // 闸的顺序照原版 `ChatPanel__TrySendMessage.c`：**先禁言（原版直接 return）→ 再空白检查（原版 `IsNullOrWhiteSpace` + 一条日志）**
            if (IsBanned(win))
            {
                Debug.LogWarning("[Chat] 发送键：当前频道**已禁言** ⇒ 不发（原版 `TrySendMessage` 第 1 道闸 = `IsBannedFromChat`，且 `CheckChatBan` 把发送键置灰）。");
                return false;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                Debug.Log("[Chat] 发送键：输入框是**空的 / 只有空白** ⇒ 什么都不发（原版 `TrySendMessage` 用 `string.IsNullOrWhiteSpace` 判这一道）。");
                return false;
            }

            // 会话446（S3/C09–C11）：发本机也是走统一离线写口 —— 去重 → 屏蔽过滤 → TryCacheMessage → 落盘 → 通知 UI/主菜单预览。
            // 频道取本实例当前页（动态订阅：Global 恒有；Alliance 仅入盟后才有这页）。
            string channel = win.CurrentChannelName;
            var msg = new SocialData.ChatMessage
            {
                Type = SocialData.ChatMessage.TypeMessage,   // 50 = `Message`（原版 `ChatMessageType.Message`）
                Channel = channel,
                Sender = ProfileData.PlayerName,             // 原版 `playerName` 取自本机玩家档案
                Text = text,
                Mine = true,                                 // ⇒ `ChatMessageRow` 走 `Player Header`（头像靠右）
                AvatarArt = ProfileData.AvatarArt,
                // 原版 `ChatMessageData.timestamp` 是**服务器**毫秒；本地没有服务器时钟 ⇒ 取本机 UTC（`TimeText` 会算成「几秒前」）
                TimestampMs = (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds,
            };
            // 🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥；会话454 扩到 Alliance）：云在线且该频道此刻归云接管 ⇒ 走自建云 `chat.send`（异步受理）。
            //   · Global：云在线即归云；Alliance：云在线 ∧ 当前云盟 overlay 有效（SocialCloudChatBridge.IsChannelCloudActive）。
            //   · 不立即 TryPost 假装已发出：回执成功才由桥按服务端 message.id/senderPid/文本并入本地表；
            //   · 失败/超时/401/畸形回包由桥回退到本方法原来那条 `SocialOfflineStore.TryPost` 本机回显 + 离线风格提示；
            //   · 离线/降级/未启用 / Alliance 但不在云联盟 overlay ⇒ TryBeginSend 返回 false ⇒ 下面本地模拟路径逐字不变。
            if (SocialCloudChatBridge.TryBeginSend(win, channel, text, msg))
            {
                input.EndEdit(true);      // 已异步受理：与原版发完清输入框一致（回执前不写本地表；失败回退由桥本机回显）
                input.Clear();
                return true;
            }

            var posted = SocialOfflineStore.TryPost(channel, msg);
            if (!posted.Posted)
            {
                if (posted.Duplicate)
                    Debug.Log("[Chat] 发送键：与频道最后一条完全相同（原版 `ChatGlobalManager.IsMessageRepeated`）⇒ 不重复发布、不重复入缓存（输入框保留）。");
                else if (posted.Filtered)
                    Debug.LogWarning("[Chat] 发送键：发送者在屏蔽名单里 ⇒ 不入缓存。");
                else
                    Debug.LogWarning("[Chat] 发送键：离线写口拒收（" + (posted.Reason ?? "?") + "）⇒ 不加行。");
                return false;
            }
            LastSent = text;
            SendCount++;

            input.EndEdit(true);      // 先收编辑态（保住值，下面 Clear 才有意义）
            input.Clear();            // 原版发完清空输入框 ⇒ 占位字自己亮回来
            win.RefreshMessages();    // 原版 `ChatTab.CheckMessages`：当前页按新条数重画（离线仓库已广播过一次，幂等重画）

            Debug.Log("[Chat] ⇒ 本机回显第 " + SendCount + " 条（频道 " + channel + "）：「" + text + "」"
                    + " —— ⚠️ **离线本地模拟**：原版这一跳是 `ChatGlobalManager.SendMessage*`（Photon Chat，已关服）⇒ "
                    + "已去重/落盘/刷新预览，但**对端收不到**（不假装跨端投递）。");
            return true;
        }
    }


    // ==================================================================
    //  🆕 2026-10-31（B107_W13）—— 类尾第二段 `partial ChatPanel`（N91 去富文本 / N92 起始频道）
    // ==================================================================
    // 🔴 纪律：本文件被账按 `文件:行号` 引用 40+ 处（`ChatSend` 那一族现读最高 `:1083`）⇒ 这一整段
    //    **只许追加在 `ChatSend`（:985-1135）之后**；`ChatPanel` 的声明行就地加 `partial`（**零行数变化**）。
    //    理由与先例 → 本文件 `ChatSend` 类头那段。

    /// <summary>`ChatPanel` 的两条追加件（原版判据见各成员 doc）。</summary>
    public partial class ChatPanel
    {
        /// <summary>原版 `ChatPanel.ChatPanelContext`（`out_cpp2il_dev_ilspy/ChatPanel.cs:16-24`，**嵌套类**）：
        /// 开窗上下文只带一格 `startingChannel`（`ChatRoom`：`Global = 0` / `Alliance = 1`）。
        /// <para>原版开窗 = `WindowsManager.OpenWindow(chatPanel, new ChatPanelContext(room))`
        /// → `ChatPanel.Open()` 里 `FirstOrDefault(tabs, t => t.channel.ChannelType == startingChannel)` → `ChangeTab`。</para>
        /// <para>⚠️ 我们的「按引用复用」入口 `WindowsManager.OpenByRef` 传的是 `null`（`WindowsManager.cs:940`）⇒
        /// 走 `OpenWindow(data)` 的调用点用它；走 `OpenByRef` 的调用点请在 `Open()` 之前直接设
        /// <see cref="StartingChannel"/>（同一跳语义，见那个属性的 doc）。</para></summary>
        public class ChatPanelContext
        {
            public string startingChannel;
            public ChatPanelContext(string channel) { startingChannel = channel; }
        }

        string _startingChannel;

        /// <summary>#N92 本次打开要落哪个频道（`"Global"` / `"Alliance"`；`null`/未知 = Global）。
        /// <para>= 原版 `ChatPanelContext.startingChannel` 在**本仓两条开窗路**上的统一入口：
        /// `OpenWindow(win, new ChatPanelContext(...))`（原版那条）与「先设这个属性、再 `Open()`」（`OpenByRef` 那条）。</para>
        /// <para>语义照原版：**一次性** —— `Open()` 取完就清（`StartTabIndex`），下次没人设就回 Global、不会沿用上一次的频道。</para></summary>
        public string StartingChannel { get { return _startingChannel; } set { _startingChannel = value; } }

        /// <summary>= 原版 `ChatPanel.Open()` 第一跳的前半（`data as ChatPanelContext`）。判据 =
        /// `out_cpp2il_dev_ilspy/ChatPanel.cs:245-260`（`object obj = data; … typeof(ChatPanelContext)`）。
        /// <para>⚠️ 只在拿到 `ChatPanelContext` 时写 —— `OpenWindow(win, null)` / `OpenByRef` 都会传 `null`，
        /// 那时**不能**把调用方刚设好的 <see cref="StartingChannel"/> 清掉。</para></summary>
        protected override void SetupData(object data)
        {
            var ctx = data as ChatPanelContext;
            if (ctx != null) _startingChannel = ctx.startingChannel;
            base.SetupData(data);      // 原版 `GameWindow.SetupData` 只写 data/options；`null` 清空 `Data` 是既有语义
        }

        /// <summary>频道名 → 页签下标。`Channels`（`{ "Global", "Alliance" }`）是**唯一真值**；
        /// 取不到 ⇒ **0**（原版 `FirstOrDefault` 取不到时不 `ChangeTab`，我们保留「默认落第一个」这条既有行为）。</summary>
        public static int TabIndexForChannel(string channel)
        {
            if (string.IsNullOrEmpty(channel)) return 0;
            for (int i = 0; i < Channels.Length; i++) if (Channels[i] == channel) return i;
            return 0;
        }

        int StartTabIndex()
        {
            // 会话446（C04）：起始频道只在**本实例实际订阅的频道**里找（`FirstOrDefault(t => t.channel.ChannelType == startingChannel)` 的等价）；
            // 请求 Alliance 但本机没入盟（没有该页）⇒ 回落到 Global 第 0 页。静态 `TabIndexForChannel` 仍是规范映射（Global 0 / Alliance 1）。
            int idx = 0;
            if (!string.IsNullOrEmpty(_startingChannel))
            {
                int at = _activeChannels.IndexOf(_startingChannel);
                if (at >= 0) idx = at;
            }
            _startingChannel = null;      // 原版 context 每次开窗由调用方新传 ⇒ 用完即清（防「上次开 Alliance、这次没传却也落 Alliance」）
            return idx;
        }

        // ---------------------------------------------------------------- #N91 输入框去富文本标签
        /// <summary>#N91 原版 `TextMessageValidationTools.RemoveRichTextTags` 的**标签黑名单**（18 条，**逐条照抄**）。
        /// <para>判据 = `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/TextMessageValidationTools.cs` 的静态构造
        /// （`new string[18]` 逐槽赋值）+ `decomp_full/TextMessageValidationTools__RemoveRichTextTags.c`
        /// （`CacheString.Clear()` → `Append(target)` → 逐个 `Replace(tag, "")`）。</para>
        /// <para>🔴 **只有这 18 条**：`<b>` / `<i>` / `<color=…>` 等**都不在黑名单里**（原版会原样保留、由 TMP 渲染）。
        /// ⛔ 别顺手把「所有 `<…>`」都剥掉 —— 那是另一套行为、与玩家在原版里看到的字不一致。</para>
        /// <para>⚠️ 逐条 `Replace` 是**精确子串**匹配：`<size=40>` 会变成 `40>`（原版同样是这个结果，⛔ 别「修好」它）。</para></summary>
        public const int RichTextTagCount = 18;

        static readonly string[] RichTextTagsToRemove =
        {
            "<align=", "<alpha=", "<cspace=", "<font=", "<indent=", "<line-height=",
            "<line-indent=", "<link=", "<margin=", "<mspace=", "<nobr>", "<page>",
            "<pos=", "<size=", "<sprite=", "<style=", "<voffset=", "<width=",
        };

        /// <summary>= 原版 `TextMessageValidationTools.RemoveRichTextTags(string)`：把上面 18 条子串**逐个剔除**。
        /// `null`/空 ⇒ 原样返回空串（原版这里会 NRE；服务端/输入框不会给 null ⇒ 我们回空、不崩）。</summary>
        public static string StripRichTextTags(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            string outp = s;
            for (int i = 0; i < RichTextTagsToRemove.Length; i++)
                outp = outp.Replace(RichTextTagsToRemove[i], "");
            return outp;
        }

        /// <summary>#N91 的**实时**那一半：原版在 `Start` 里给 `TMP_InputField.m_OnValueChanged` 挂一条
        /// `RemoveRichTextTags(m_Text) → text = 结果`（`out_cpp2il_dev_ilspy/ChatPanel.cs:154-161`；另一份等价
        /// `ValidateInput` 在 `:651-655`）⇒ **边打边剔**。
        /// 🔶 自己设计（非原版）：本仓没有 uGUI `TMP_InputField`（输入框是 `Shell/TextInputField`，**没有 value-changed 事件**）
        /// ⇒ 用「编辑态每帧比对、变了就 `SetValue` 回去」等价这一跳 · 为什么必须自己定：`TextInputField.cs` 不在本执行代理白名单
        /// （要给它加 `Func&lt;string,string&gt;` 钩子是**更干净**的接法，已写进 `报告/B107_W13.md`「需要调度台接线」）·
        /// 执行代理 B107_W13 2026-10-31。发送那一路另有一道（`ChatSend.Send` 里同一次剥离），⛔ 两道不能少任何一道。</summary>
        void Update()
        {
            ChatMessageRow.TickTranslations();   // 会话447：到期的离线翻译请求按 onError 收口（无请求时是一次空表早退）
            // 🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥；会话454 扩到 Alliance + 接管态重画）：只有自建云开关打开时才驱动桥的主线程 Tick
            //（当前云接管频道的历史轮询 / 登录·降级·入退盟时重画视图 / 云端在途翻译·发送·举报看门狗）；默认关闭 ⇒ 这一行不进，旧离线路径零新增工作、零线程/网络/UI。
            if (SocialCloudRuntime.Enabled) SocialCloudChatBridge.Tick(this);
            var input = ChatSend.InputOf(this);
            if (input == null || !input.Editing) return;
            string v = input.Value ?? "";
            string s = StripRichTextTags(v);
            if (!string.Equals(s, v, System.StringComparison.Ordinal)) input.SetValue(s);
        }

        /// <summary>会话447：窗被关掉/销毁时把在途的离线翻译请求回 Normal（请求是内存态，不留在消息上装「正在转换」）。
        /// 🔶 会话453：同时通知自建云聊天桥停历史轮询 / 作废在途回包（云未启用时该调用只做一次空表清理）。</summary>
        void OnDisable()
        {
            ChatMessageRow.RecoverPendingTranslations();
            SocialCloudChatBridge.OnPanelClosed(this);
        }
    }


    // ==================================================================
    //  🆕 2026-10-31（B107_W13）—— `ChatMessageRow` 的第二段（N127：行内边距的唯一写点）
    // ==================================================================
    public static partial class ChatMessageRow
    {
        /// <summary>行 `VerticalLayoutGroup.m_Padding` 的**上下**内边距（设计 px）—— 原版 `ChatMessageRow.prefab` 的
        /// VLG `m_Padding = L25 / R60 / T10 / B10`（判据见 `ChatTab.cs` 那段行高注释与 `Editor/B107_W2_Assert.cs`）。
        /// <para>🔴 **#N127：这是【唯一】写点** —— 本文件的 `Build` 用 `RowPadBottom`，`ChatTab.RowPadTop/Bottom` 也
        /// 改成引用这里（原来两处各写一遍 `10`，改一处忘另一处就静默不一致）。</para></summary>
        public const float RowPadTop = 10f, RowPadBottom = 10f;

        // ============================================================ 🆕 2026-10-31（B109_E21 · AUD05 J2）
        //   聊天翻译三态视觉（`Normal` / `Translating` / `Translated`）。判据 →
        //   `资料/完全复刻/判据/B109_R13_AUD05剩余.md` §2：
        //     · 原版 `ChatMessageUI.SetMessageText()`（`out_il2csharp/ChatMessageUI.cs:126-152`）：
        //         `messageText.text = data.GetMessage();`
        //         `0 Normal`      ⇒ `fontMaterial = normalFontMaterial`（**不动**，见下）；
        //         `1 Translating` ⇒ `fontMaterial = translatingFontMaterial` 且
        //                           `text = text.TrimEnd('\n') + $" ({translatingTip})"`
        //                           （prefab 上那颗 TMP 的 `translatingTip.mTerm = "MainMenu/Messages/Translating"`）；
        //         `2 Translated`  ⇒ `fontMaterial = translatedFontMaterial`（正文不再改）。
        //     · 枚举值（`ChatMessageData.cs:258-263`）= 本仓 `SocialData.ChatMessage.TranslationStatus`。
        //     · 三份材质**只有** `_FaceColor` + `_FaceDilate`/`_OutlineWidth` + `_StencilRead/WriteMask` 不同，
        //       图集 / shader / 字形**三份相同**（`assets_full/bundle_fonts_assets_all/Material/` 实读：
        //       `Material_-5050103597772954521` / `-7792147938614732247` / `122820007967670363`）。
        //   🔴 **`Normal` 那份不用另建**：它就是 `Pragati-Regular SDF.asset` 的 `m_Material`
        //      （guid `3592247d55255dd45b76cf283131676e` → `Assets/WarpforgeVFX/Materials/Pragati-Regular Atlas Material.mat`），
        //      逐字段与解包原版一致（`_FaceColor (1,1,1,1)` · `_FaceDilate/_OutlineWidth 0` · `_ScaleRatioB/C 0.89285713`）。
        //   🔴 **纪律**：本段追加在**类尾**（本文件被账按 `文件:行号` 引用）。
        //   ⚠️ **如实差异**：远端 `TranslationService` 是 P3（关服）⇒ 生产局里 `TranslationStatus` 恒 0，
        //      另两态**只有自检能进**（⛔ 不把翻译「本地化」成假的 Translated）。

        /// <summary>三态值（原版 `ChatMessageData.ChatMessageTranslation`：`Normal=0 / Translating=1 / Translated=2`）。
        /// ⛔ 别改数 —— 它同时是 `SocialData.ChatMessage.TranslationStatus` 的取值。</summary>
        public const int TransNormal = 0, TransTranslating = 1, TransTranslated = 2;

        /// <summary>译中文案词条（prefab 上 `translatingTip.mTerm`）。</summary>
        public const string TranslatingTipTerm = "MainMenu/Messages/Translating";

        /// <summary>两份翻译态材质（`Assets/CardPresentation/Resources/Fonts/`，文件名照原版 `m_Name`）。</summary>
        const string GreenMatPath = "Fonts/Pragati-Regular Light Green";
        const string CreamMatPath = "Fonts/Pragati-Regular Light Cream";

        /// <summary>三态之后的**正文串**（= 原版 `SetMessageText` 那一串赋值跑完的结果）。
        /// <para>`Translating` ⇒ 先削掉结尾的**换行**、再追加 `" (" + 词条 + ")"`；其余两态原样。</para>
        /// <para>⚠️ 只削 `'\n'`（原版 `TrimEnd('\n')`），⛔ **不是** `TrimEnd()` —— 末尾的空格要留住。
        /// ⚠️ `Translated` 的正文 = `GetMessage()` 给的那一份；本仓 `SocialData.ChatMessage` **没有**
        /// 独立的 `translatedMessage` 字段（原版 `ChatMessageData.translatedMessage`），承载靠 `Text`
        /// —— `Shell/SocialData.cs` 不在本批白名单，补字段的补丁见报告 §「需要调度台接线」。</para></summary>
        public static string BodyText(SocialData.ChatMessage m)
        {
            string t = SocialData.Text(m) ?? "";
            if (m == null || m.TranslationStatus != TransTranslating) return t;
            return t.TrimEnd('\n') + " (" + Loc.T(TranslatingTipTerm) + ")";
        }

        /// <summary>按三态换**字体材质**（原版 `SetMessageText` 里那三句 `fontMaterial = …`）。
        /// <para>`Normal` **什么都不做** —— 原版赋的 `normalFontMaterial` 就是我方字体资产自带的那份。</para>
        /// <para>⚠️ 正文含汉字时 `Label.ActualFace` 会强制回 CJK 面（Noto 图集）⇒ Pragati 的材质套上去会
        /// **取错图集**（静默画错）⇒ 这种情况**不换并出声**。</para></summary>
        public static void ApplyTranslationFont(Label lb, SocialData.ChatMessage m)
        {
            if (lb == null || m == null) return;
            string res, what;
            switch (m.TranslationStatus)
            {
                case TransNormal: return;
                case TransTranslating: res = GreenMatPath; what = "Translating"; break;
                case TransTranslated: res = CreamMatPath; what = "Translated"; break;
                default:
                    if (_saidOnce.Add("trans" + m.TranslationStatus))
                        Debug.LogWarning("[Chat] 未知的翻译态 " + m.TranslationStatus
                                       + "（原版只有 0/1/2 三档）⇒ 按 Normal 处理（不换材质）。");
                    return;
            }
            if (lb.ActualFace != TmpFont.Face.LatinCardBody)
            {
                if (_saidOnce.Add("transFace"))
                    Debug.LogWarning("[Chat] 翻译态「" + what + "」没换材质：正文含汉字 ⇒ 这个标签实际用 CJK 面"
                                   + "（Noto 图集），Pragati 的材质套上去会取错图集（⛔ 不静默）。");
                return;
            }
            var mat = TransMaterial(res, what);
            if (mat != null) lb.SetFontMaterial(mat);
        }

        static readonly Material[] _transMats = new Material[3];

        /// <summary>取一份翻译态材质（缓存；取不到**出声**，⛔ 不静默退回）。</summary>
        static Material TransMaterial(string resPath, string what)
        {
            int i = resPath == GreenMatPath ? TransTranslating : TransTranslated;
            if (_transMats[i] != null) return _transMats[i];
            var m = Resources.Load<Material>(resPath);
            if (m == null)
            {
                if (_saidOnce.Add("transMiss" + i))
                    Debug.LogWarning("[Chat] `Resources/" + resPath + ".mat` 取不到 ⇒ 翻译态「" + what
                                   + "」不换材质（⛔ 不静默）。");
                return null;
            }
            _transMats[i] = m;
            return m;
        }

        // ============================================================ 🆕 会话447（C18）：翻译请求的离线边界（三态机照原版，只走失败支）
        // 🔶 自己设计（非原版数值）：离线「请求在途」的停留时长。原版 `TranslationService.Translate` 是远端异步调用，
        //    `Normal → Translating`（绿材质 + 官方 `MainMenu/Messages/Translating` 尾注）后等回调；成功才 `Translated`（米色 + 译文），
        //    失败（`onError`）把 `translationStatus` 写回 `Normal` 再刷新。离线无服务可调 ⇒ 用一段短暂的本地在途窗口模拟
        //    「已发出、等回包」，到点**只能按 onError 回到 Normal**，并提示用户这是离线边界。选 450 ms 只为让 Translating
        //    这一帧在 60fps 下看得见；不改变任何原版语义（成功支不可达、不伪造译文）。
        public const int OfflineTranslatePendingMs = 450;
        /// <summary>🔶 自己设计（非原版文案）：离线无翻译服务时的明确边界提示（不冒充「已翻译/翻译失败」的服务器错误）。</summary>
        public const string OfflineTranslateNotice = "离线边界：翻译服务不可用，未翻译，保持原文。";

        sealed class PendingTranslation
        {
            public SocialData.ChatMessage Message;
            public long DeadlineMs;
            // 🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥）：云端在途翻译标记。Cloud=true 的条目由 SocialCloudChatBridge 的回包 / 看门狗 / 离线收口，
            // 本地 450ms 离线计时器（TickTranslations）**跳过**它们；RequestId 把桥的回调与这一条对应起来。离线条目 Cloud=false，行为逐字不变。
            public bool Cloud;
            public string RequestId;
        }
        static readonly List<PendingTranslation> _translating = new List<PendingTranslation>();
        static long _transClockMs;
        /// <summary>自检用：最近一次点行翻译的模拟时钟（毫秒；只在没给 nowMs 的自检推进时使用）。</summary>
        public static long TranslateClockForTest { get { return _transClockMs; } set { _transClockMs = value; } }
        /// <summary>离线在途的翻译请求数（自检读口）。</summary>
        public static int PendingTranslationCount { get { return _translating.Count; } }

        static long WallMs() { return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds; }

        /// <summary>= 原版 `ChatMessageUI.OnMessageClicked → TranslateMessage()` 的入口：只有 `Normal(0)` 才发起（其余状态早退，原版第一句）。
        /// 置 `Translating(1)` → 重画当前页（正文尾注 + 字体材质）→ 记录一笔离线在途请求；结果只能由 <see cref="TickTranslations"/> 按失败收口。</summary>
        public static bool BeginTranslate(ChatPanel win, SocialData.ChatMessage m)
        {
            if (m == null) return false;
            if (m.Type != SocialData.ChatMessage.TypeMessage && m.Type != SocialData.ChatMessage.TypeAnnouncement) return false;
            if (m.TranslationStatus != TransNormal) return false;       // 原版：非 Normal 直接 return（不重复提交）
            // 🔶 自己设计（非原版 · 服务器相关 / 会话453 自建云聊天桥）：云在线 ⇒ 走自建云 `chat.translate`（标 Cloud=true 的在途条目，本地 450ms 计时器不碰）；
            // 服务端当前恒回 HTTP 200 ok:false unavailable ⇒ 桥收到后回 Normal + OfflineTranslateNotice；只有将来回 translatedText 才进 Translated。离线时返回 false ⇒ 下面逐字不变。
            if (SocialCloudChatBridge.TryBeginCloudTranslate(win, m)) return true;
            m.TranslationStatus = TransTranslating;
            long baseNow = _transClockMs > 0 ? _transClockMs : WallMs();     // 自检可钉时钟（TranslateClockForTest）；生产走真实墙钟
            _translating.Add(new PendingTranslation { Message = m, DeadlineMs = baseNow + OfflineTranslatePendingMs });
            if (win != null) win.RefreshMessages();
            ChatPanel.LastOfflineNotice = OfflineTranslateNotice;
            Debug.Log("[Chat] 点消息行 = 原版 `TranslateMessage()`：已置 `Translating`（官方「" + Loc.T(TranslatingTipTerm) + "」尾注）并「发出」翻译请求。"
                    + "⚠️ 离线边界：没有 `TranslationService` 远端 ⇒ 不会译出任何文字，约 " + OfflineTranslatePendingMs + "ms 后按原版 onError 支回 `Normal`、保持原文。");
            return true;
        }

        /// <summary>推进离线翻译请求：到期的请求一律按原版 `onError` 收口（状态回 `Normal`、重画当前页）并提示离线边界。
        /// 生产由 `ChatPanel.Update` 每帧调用；批处理自检可传 <paramref name="nowMs"/> 手动推进（没有帧循环）。</summary>
        public static void TickTranslations(long nowMs = 0)
        {
            if (_translating.Count == 0) return;
            long now = nowMs > 0 ? nowMs : (_transClockMs > 0 ? _transClockMs : WallMs());
            if (nowMs > 0) _transClockMs = nowMs;
            bool any = false;
            for (int i = _translating.Count - 1; i >= 0; i--)
            {
                var p = _translating[i];
                if (p == null || p.Message == null) { _translating.RemoveAt(i); continue; }
                if (p.Cloud) continue;                           // 🔶 云端在途翻译不归本地 450ms 离线计时器管（由 SocialCloudChatBridge.Tick 的回包/看门狗收口）
                if (now < p.DeadlineMs) continue;
                p.Message.TranslationStatus = TransNormal;       // = 原版 onError：translationStatus = Normal
                _translating.RemoveAt(i); any = true;
            }
            if (!any) return;
            var cp = ChatPanel.LastOpened;
            if (cp != null && cp.CurrentState == WindowState.Open) cp.RefreshMessages();
            ChatPanel.LastOfflineNotice = OfflineTranslateNotice;
            try { MessageToast.Show(OfflineTranslateNotice, false); } catch (System.Exception) { }
            Debug.LogWarning("[Chat] 翻译请求收口：离线无 `TranslationService`（原版远端）⇒ 按 onError 回到 `Normal`，原文未改；已提示用户：" + OfflineTranslateNotice);
        }

        /// <summary>把仍在途的翻译请求全部按失败回 `Normal`（关窗/重建时调用：请求本身是内存态，不该跨关闭残留成永久「正在转换」）。
        /// 不弹提示（用户已离开）。</summary>
        public static void RecoverPendingTranslations()
        {
            SocialCloudChatBridge.ForgetPendingTranslations();   // 🔶 同步忘掉云端在途记录（迟到回包静默忽略；云未启用时是空表清理）
            if (_translating.Count == 0) return;
            for (int i = 0; i < _translating.Count; i++)
            {
                var p = _translating[i];
                if (p != null && p.Message != null && p.Message.TranslationStatus == TransTranslating) p.Message.TranslationStatus = TransNormal;
            }
            _translating.Clear();
            Debug.Log("[Chat] 翻译请求随聊天窗关闭/重建而取消 ⇒ 在途项全部回 `Normal`（原版请求也是内存态）。");
        }

        // ============================================================ 🆕 会话453 · 自建云聊天桥的翻译在途口（🔶 自己设计 · 服务器相关）
        /// <summary>🔶 自己设计（非原版 · 服务器相关）：`SocialCloudChatBridge.TryBeginCloudTranslate` 用 —— 把 Normal 消息置 Translating、
        /// 记一条 **Cloud=true** 的在途翻译（本地 450ms 计时器跳过它）、重画当前页。返回 false = 状态已变 / 类型不符，桥不得派发。</summary>
        internal static bool BeginCloudTranslatePending(ChatPanel win, SocialData.ChatMessage m, string requestId)
        {
            if (m == null || string.IsNullOrEmpty(requestId)) return false;
            if (m.Type != SocialData.ChatMessage.TypeMessage && m.Type != SocialData.ChatMessage.TypeAnnouncement) return false;
            if (m.TranslationStatus != TransNormal) return false;       // 原版：非 Normal 直接 return（不重复提交）
            m.TranslationStatus = TransTranslating;
            _translating.Add(new PendingTranslation { Message = m, DeadlineMs = 0, Cloud = true, RequestId = requestId });
            if (win != null) win.RefreshMessages();
            return true;
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：云端翻译回包 / 看门狗 / 掉线的统一收口。按 RequestId 找 **Cloud=true** 的在途条目（找不到 = 已关窗复原或重复回包 ⇒ 忽略、不动消息）。
        /// 成功且带非空译文 ⇒ `TranslatedText = 译文` + `Translated`（原文 Text 保留）；否则一律按原版 onError 回 `Normal`、保持原文，并在 notifyOnFailure 时给既有 OfflineTranslateNotice（不伪造译文）。</summary>
        internal static bool CompleteCloudTranslate(string requestId, bool success, string translatedText, bool notifyOnFailure)
        {
            if (string.IsNullOrEmpty(requestId)) return false;
            PendingTranslation hit = null;
            for (int i = 0; i < _translating.Count; i++)
            {
                var p = _translating[i];
                if (p != null && p.Cloud && string.Equals(p.RequestId, requestId, System.StringComparison.Ordinal))
                {
                    hit = p;
                    _translating.RemoveAt(i);
                    break;
                }
            }
            if (hit == null) return false;
            var m = hit.Message;
            bool ok = success && m != null && !string.IsNullOrEmpty(translatedText);
            if (ok)
            {
                m.TranslatedText = translatedText;
                m.TranslationStatus = TransTranslated;
            }
            else if (m != null)
            {
                m.TranslationStatus = TransNormal;       // = 原版 onError：translationStatus = Normal（原文不改、绝不进 Translated）
            }
            var cp = ChatPanel.LastOpened;
            if (cp != null && cp.CurrentState == WindowState.Open) cp.RefreshMessages();
            if (ok)
            {
                Debug.Log("[Chat] 云端翻译成功 ⇒ Translated：显示服务端回包 translatedText（原文仍在 Text，Text 字段未被改写）。");
            }
            else
            {
                if (notifyOnFailure)
                {
                    ChatPanel.LastOfflineNotice = OfflineTranslateNotice;
                    try { MessageToast.Show(OfflineTranslateNotice, false); } catch (System.Exception) { }
                }
                Debug.LogWarning("[Chat] 云端翻译未能产出译文 ⇒ 按原版 onError 回 Normal、保持原文（不伪造）"
                                 + (m == null ? "；消息已不在" : "") + (notifyOnFailure ? "；已提示用户：" + OfflineTranslateNotice : "（关窗/重建中，不弹提示）"));
            }
            return true;
        }

        /// <summary>自检用：重置翻译在途表（不动消息数据）。</summary>
        public static void ResetTranslationStateForTest() { _translating.Clear(); _transClockMs = 0; SocialCloudChatBridge.ForgetPendingTranslations(); }
    }
}
