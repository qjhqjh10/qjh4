// AllianceMemberTab.cs — 社交窗「联盟」页的**第二支**：已在盟里那一态
//   （原版 `AllianceMemberTab`，挂在 `AllianceNotMemberVariant` 的**兄弟**节点 `AllianceMemberVariant` 下，
//     **出厂 act = F**）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/社交_联盟与好友页.md` §B·5（**两个 `GeneralDetails` 不是同一份**）· §B·11（二级页签）·
// §A·1 第 **255–379 行**（这一支那 120 个节点）· §A·2·3（成员行 `AllianceMemberEntry` 独立根）。
//
// ---- 🔴 三条判据 ----
// ① **这一支本地【走不到】**：原版 `AlliancesTab.ToFocus` 按 `AlliancesManager.CurrentGroupCached`（服务器）
//    在 `AllianceSearchTab`(0x30) 与 `AllianceMemberTab`(0x38) 之间二选一 —— 本地那个值恒空
//    ⇒ **永远停在未入盟支**（判据 → `多人界面_入口与调用.md` §③ 社交那一条）。
//    **我们照样把它建出来**（用户口径「有什么复刻什么」），只是**永远不亮** —— 这是**忠实地走不到**，
//    不是漏做。自检里我们**手动 `SetActive(true)`** 把它验一遍（`MainMenuScene` 那一段）。
// ② **`GeneralDetails` 有两份、同名不同 pid**（§B·5）：**这一支（`AllianceMemberVariant`）用的是
//    RT `-4327119531760820061`（act T）那份**；未入盟支（`AllianceNotMemberVariant`）那份是
//    RT `-8680982849342087005`（act F）。
//    ⇒ 我们的做法是**一份 builder、两棵都建**（`AllianceGeneralDetails.Build(..., Variant)`）：
//      **这一棵**（`AllianceMemberTab`）几何取 **act T**（A29，2026-10-04）；
//      **未入盟支那一棵**（`AllianceSearchTab`）几何取 **act F**、出厂 act F（A55②，2026-10-04，
//      见 `AlliancesTab.cs` 的 `BuildGeneralDetails()` 与 `HandleDisplayAlliance`）。
//    🔴 **2026-10-04（A29）：改之前那棵树是「两份实例各取一半」**（上半段 act F / 下半段 act T）——
//      判据、逐节点清单与这次的处置都写在 `AllianceGeneralDetails.Build` 那段注释里。
// ③ **二级页签 `General` / `Trophies` 只在这一支里有**（§B·11）：`AllianceMemberTab.generalButton` →
//    `Generic Tab UI Button Info`（文案 **`General`**，节点名却是 `Info`）/ `trophiesButton` → `…Trophies`。
//    ⚠️ `TrophiesWindow` 出厂 act **F** ⇒ 点 `Trophies` 才亮（这个切换是纯本地的，**能用**）。
//
// ---- 出厂 act=F 的件（**不建**，逐条写明为什么）----
//   · 🔴 **2026-10-04 更正（A29）**：这一行原来写「`Config fields` 下的 `LanguagesDropdown` /
//     `Privacy Dropdown` / `Edit` / `Confirm` / `Cancel`（五个 act F ⇒ 不建）」—— **那是另一份实例
//     （act F）的取值**。**这一支（act T）里那五个全是 `T`、反而是 `extra_info` 是 `F`**
//     （普查 `社交_联盟与好友页.md:279-315`）⇒ 现在**建那五个、去掉 `extra_info`**
//     （判据与逐值见 `AllianceGeneralDetails.Build` 的「A29」那一段）。
//   · 两处 `Secondary Icon`（评级旁边的小图标，act F）；
//   · 成员行里的 `Avatar Name`（act F）与 `Raycast Target`（act F，那是命中层，我们另建 `Hit`）；
//   · `GeneralDetails>DEBUG_TEXTS`（原档调试残留，§C·2 明说别照抄）；
//   · ⚠️ **2026-11-04 就地订正（铁律 5 · `B142-E18`）**：这一行原来写「两个下拉的 `Template`（Unity 内置模板）」—— **已过期**：它是原版【真有】的子树（`B90-N5` 起建，`B142-E18` 补齐 `Viewport ▸ Content` 两层），⛔ 别再按旧话把它当「不建」。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `AllianceMemberTab`。</summary>
    public class AllianceMemberTab : SocialView
    {
        protected override int QOff { get { return AlliancesTab.QBandMember; } }

        // 队列档（本视图内 0–4）
        const int L_Panel = 0, L_Btn = 1, L_Art = 2, L_Text = 3, L_Hit = 3;
        const int L_Line = 1;

        // ---- 奖杯格 `TrophyDisplay` **内部**那一叠（🔴 按**原版兄弟序**派，⛔ 不是按「种类」派）----
        //   判据 = 原始 JSON 的 `m_Children`（uGUI 按兄弟序画 ⇒ **后面的压前面的**）：
        //     · `bundle_menus_assets_all/RectTransform/RectTransform_-3094581417016303453.json`
        //       （`TrophyDisplay`）= `[Collectable Highlight, bg, BadgeDrawer, title, Progress]`
        //       ⇒ `bg` **压** `Collectable Highlight`（那圈描边只在格子**外**沿露出来）；
        //     · `…/RectTransform_8075696931376455843.json`（`ProgressBar`）= `[Background, Outline, counter]`，
        //       而 `end` 是 `…/RectTransform_-1375540381073612637.json`（`Fill`）**唯一**的子
        //       ⇒ `Outline` **压** `end`（两者重叠 ≈ 5.7px）。
        //   ⇒ 格子里从下到上 = Ring < Back < Slot < End < Frame < Text（**6 层**）。
        //   ⚠️ **一处如实标注的「近似」（FX-1 记的，本批照旧）**：原版 `title` 是 `TrophyDisplay` 的第四颗子件、
        //      `Progress` 是第五颗 ⇒ 严格照兄弟序，进度条整叠应当压在 `title` **上面**；这里把 `title` 摆在
        //      `LC_Text`（最上一档）。两者**不重叠**（见 `BuildTrophyCell` 里那一行的算式：`title` 底边 = 格 +277.83
        //      < 进度条顶边 = 格 +282.90）⇒ **画面上分不出来**。**这一条不是「照原版」，是「已知且不可见」的近似**。
        //      🔴 **2026-10-04（A74②）为什么不顺手改成严格版**：严格版要 **7 个号/格**
        //      （`Ring < bg < title < 槽底 < end < 描边 < counter`），而带子只有 **90** 号、格数上限 **15**
        //      ⇒ `7 × 15 = 105 > 90`，装不下（多出来的 15 号会撞上聊天窗那一段 3300–3308）。
        //      按 FX-1 那条告诫（「别借用旁边的号」）**保持现状**，不拿 `LC_Slot` 去顶 `title`。
        //
        // ============================================================================================
        // 🔴 **2026-10-04（A74②）：队列号改成【按格号错开】—— 一格一整段带**
        // ============================================================================================
        //   **为什么**（判据 = 原始 `m_Children` 兄弟序 + **零间距**网格 `AllianceTrophyGrid.GapX = 0`）：
        //     原版 `Item Drawer` 是 `GridLayoutGroup`，每格 `TrophyDisplay` 是**按序 Instantiate 的兄弟**，
        //     而 uGUI **按兄弟序整棵整棵地画** ⇒ **第 i 格的整棵子树都画在第 i−1 格整棵子树之上**。
        //     这件事在 `Collectable Highlight` 上**看得见**：它比格子大一圈
        //     （`−31.07 / −41.38 / +31.39 / +31.36`），而 `GapX = 0`（两格紧挨着）
        //     ⇒ 它的**左/上那一圈压在左邻、上邻身上**（原版：后画的整格赢），
        //     **右/下那一圈被右邻、下邻压住**。
        //     ⛔ 我们原来按「**同类同号**」摆（`hl` 全格一个号、`bg` 全格一个号）⇒ 第 i 格的 `hl`
        //     落在第 i−1 格的 `bg` **下面** —— 与原版**正好相反**（今天 `hl` 恒灭 ⇒ 看不见，但这是真偏离）。
        //   **做法**：每格一段 **6 个号**的带、格号越大带越高 ⇒ 格内那 6 层的相对次序不变，
        //     而**任意两格的任意两件**都保持「格号大的在上」= 原版的整棵子树次序。
        //   **带 = 3210–3299（90 个号）**：
        //     · 起点 3210 = 本页带 3200–3209 **之后**（⛔ 不再借 3204 —— 见下面那条更正）；
        //     · 终点 3299 = 聊天窗 `ChatPanel.QBase = 3300` **之前**（层带不许重叠：那一档是别的窗的）。
        //   **为什么 90 个号够（= 最多 15 格）**：只有**与视口相交**的格才建（`BuildTrophyRows` 里
        //     `MenuDraw.ClipRect` 那一支），而视口高 `1079.84 − 378.51 = 701.33`、排距 `354 + 15 = 369`
        //     ⇒ 偏移落在 `(59.67, 377)` 时**三排同时可见**（第 1 排底 755.51 − s > 378.51 且
        //     第 3 排顶 1139.51 − s < 1079.84）⇒ 最多 **3 排 × 5 列 = 15 格**。
        //     🔴 **这道上限要守住**：超了会越到聊天窗那一档上 ⇒ `BuildTrophyRows` 里数到 `QCellMax`
        //     就 `LogError` **出声**并夹住（⛔ 不许静默越界）。
        //   ⚠️ **编号取「建出来的第几格」而不是 `n` 里的下标 `i`**：视口外的格**不建** ⇒ 下标会跳号，
        //     而建出来的那一批在 row-major 序里是**连续**的一段 ⇒ 按建出来的次序编号，相对次序与原版逐格相同。
        const int QCellBase = 3210;        // 奖杯格那一带的起点（页带 3200–3209 之后、聊天窗 3300 之前）
        const int QCellStride = 6;         // 一格 6 个号（= 格内那 6 层）
        const int QCellMax = 15;           // 带子装得下的格数 = 5 列 × 3 排（见上面那道几何推导）
        // 格内阶梯（**一格内**的偏移，-1 最底、5 最上）：
        // 🔴 **2026-10-25（E4 · 账 88④ 进度条填充）**：**7 层塞进 6 号** —— 阶梯整体下移一格，
        //   把 `LC_Ring` 放到 `-1`：第 0 格那一号 = `3210 - 1 = 3209`，正好是本页带
        //   （`QBandMember` = 3205–3209）**唯一没被用掉的那一个**（`L_Panel..L_Text` 只吃到 3208）。
        //   换来 `LC_Fill` 这一层（原版兄弟序 `槽底 < Fill < end`，三者两两重叠 ⇒ **必须各占一个号**）。
        //   ⚠️ 代价（如实记）：相邻两格现在**共享一个号** —— 第 i 格的 `LC_Text`(5) 与第 i+1 格的
        //   `LC_Ring`(-1) 同号（都是 `3210+6i+5`）。两者**几何不重叠**（Ring 只画格沿外一圈 52px 描边、
        //   Text 在格内 y+237 起）⇒ 同号只在「万一」时才有意义；⛔ 别再往下挪（`-2` 就会撞 `L_Text`=3208）。
        const int LC_Ring = -1;            // `Collectable Highlight`（最底：只露格子外那一圈）
        const int LC_Back = 0;             // 格子底板 `bg`
        const int LC_Slot = 1;             // `ProgressBar>Background`（槽底）
        const int LC_Fill = 2;             // `Fill Area>Fill`（进度填充；🆕 2026-10-25 新增）
        const int LC_End = 3;              // `Fill>end`（端帽，钉在 Fill 的**右**边、跟着填充头走）
        const int LC_Frame = 4;            // `ProgressBar>Outline`（描边，压 `end`）
        const int LC_Text = 5;             // `title` / `counter`（字压一切；`Hit` 仍用 `L_Hit`：透明区不吃层序）
        /// <summary>一格占的那一段带里的**第 `layer` 层号**。`builtIndex` = **建出来的第几格**（⛔ 不是 `n` 的下标）。</summary>
        static int CellQueue(int builtIndex, int layer)
        {
            return QCellBase + Mathf.Clamp(builtIndex, 0, QCellMax - 1) * QCellStride + layer;
        }
        //   🔴 **2026-10-04（A74②）更正：`LC_Ring` 原来是 `-1`（= 借 3204）** —— 证据与理由本来写在
        //      上面（「本页带 3200–3209 十个号、一格要 6 层、`L_*` 只有 5 个号 ⇒ 最低那一号借 3204」）。
        //      现在格子有**专属带**（3210 起）⇒ **那个 `-1` 特例整个消失**，3204 也不再被任何件借用
        //      （FX-1 留的告诫「⛔ 别把别的件挪到 -1 上」就此了结 —— **没有 `-1` 了**）。
        //      ⚠️ 这条更正**没有**推翻 FX-1 的任何结论：兄弟序那一套（`bg` 压 `hl`、`Outline` 压 `end`）
        //      与「同类同号」的错，都还在、都还是对的 —— 改的只是**号段**。
        //   ⚠️ `Hit` 仍是 `L_Hit`（页带 3208）**没进格子带** —— 它是**透明命中区**（`α=0`），
        //     队列只决定**点击优先级**、不决定画面；它与别的命中区**在屏幕上不重叠** ⇒ 同号无害
        //     （挪进格子带反而会压过页带里别的命中区，没有任何好处）。

        // ---- 真值 ----
        static readonly PxRect HeaderBtnR = new PxRect(331.17f, 116.65f, 1920.00f, 188.83f);
        static readonly PxRect HeadDivR = new PxRect(330.67f, 185.15f, 1920.50f, 188.83f);
        static readonly PxRect TabsRowR = new PxRect(359.97f, 116.65f, 1417.27f, 185.15f);
        static readonly PxRect InfoBtnR = new PxRect(359.97f, 117.08f, 619.97f, 184.72f);
        static readonly PxRect TrophiesBtnR = new PxRect(632.42f, 117.08f, 892.42f, 184.72f);
        // 🔴 **2026-10-18（P1 §八 #3）**：这里原来有一条 `TabBtnBorder = (188,0,99,30)`，**声明了却从未使用**
        //   （底图走 `Rect` = 单块拉伸）。现在九宫格那两套 border（两张 sprite **各一份**）收在
        //   文件尾的 `AllianceTabBg` 里 —— 本文件与 `AllianceSearchTab` **共用那一份**，
        //   ⛔ 别在这里再复制一遍数值（铁律 6）。
        static readonly Color TabOnCol = new Color(1f, 0.631f, 0f, 1f), TabOffCol = new Color(1f, 0.544f, 0f, 1f);
        // ✅ 已复刻（2026-11-04 · B141-W70 · W129 5-07，**等价而非新接线**）：原版
        //   `Social Submenu Variant ▸ Alliances Tab/…/Tab buttons ▸ Generic Tab UI Button {Info,Trophies,Search,Create}`
        //   **4 颗**的 `m_SpriteState.m_SelectedSprite` = `{guid 1d28baa3…}` = **`40K_tab_button_overwindow`**（= 本行 `ArtTabOff`，
        //   `trans=0` 死值 —— 原版四态一像素都不变）。⇒ ⛔ **不接 `WindowButton.selectedArt`**：
        //   我们这里底图是 `AllianceTabBg.Build` **每次重建**的九宫格（绑上去会 dangle），而且真接了会在
        //   「`on` 态页签被键盘选中」时从 `40K_tab_button` 画成 `_overwindow` —— 与原版「四态不变」**相反**。
        const string ArtTabOn = "40K_tab_button", ArtTabOff = "40K_tab_button_overwindow";

        /// <summary>`GeneralDetails`（= 原版 `AllianceView`）**根节点**的矩形。
        /// 🔴 **出处 = `AllianceMemberVariant>GeneralDetails`**（RT `-4327119531760820061`，act **T**，
        /// 普查 `社交_联盟与好友页.md:264`）—— **正是我们这棵树该用的那一份**
        /// （我们这一支 = `AllianceMemberVariant`，见文件头 ②）。
        /// ⚠️ **另一份**（`AllianceNotMemberVariant>GeneralDetails`，RT `-8680982849342087005`，act **F**，
        /// 同份普查 `:171`）= **332.67,162.04→1919.00,1080.02** —— 与这一份差 **(左 1.5px、上 26.79px)**，
        /// 是「**查看别的盟**」那一态（`AllianceSearchTab.HandleDisplayAlliance` 才把它点亮）用的。
        /// 🔴 **2026-10-04（A29）改**：这里原来取的是 act F 那一份 —— 判据与逐节点清单见
        /// `AllianceGeneralDetails.Build` 的「A29」那一段。
        /// 📌 它同时是那棵树 `GeneralDetails>Content` 的矩形（两份**同一个矩形**，
        /// 逐字段相同 ⇒ 只留一个常量，免得两处各写一遍迟早不一致，CLAUDE.md §三）。</summary>
        public static readonly PxRect GeneralR = new PxRect(331.17f, 188.83f, 1920.00f, 1080.05f);
        public static readonly PxRect TrophiesR = new PxRect(366.97f, 189.04f, 1921.00f, 1079.84f);

        /// <summary>🆕 2026-10-04（A30）：`TrophiesWindow>Scroll Rect` 的矩形 —— 它**同时是视口**。
        /// 出处 = 普查 `社交_联盟与好友页.md:356`（`366.97,378.51→1921.00,1079.84`，组件
        /// `ScrollRect,RectMask2D,Image`）+ 原始 JSON 实读
        /// （`MonoBehaviour_920958765198729379.json` 的 `m_Viewport → 3982199931461492899`
        ///  = **这个节点自己的 RT**）—— 两条独立路对上 ⇒ 这一格**没有**另建 `Viewport` 子节点
        /// （与 `MemberList>Scroll View>Viewport` 那份不同，别照那边抄）。</summary>
        public static readonly PxRect TrophyScrollR = new PxRect(366.97f, 378.51f, 1921.00f, 1079.84f);

        /// <summary>`Scroll Rect>Item Drawer` 那个 `GridLayoutGroup` 的参数 —— 见本文件末尾的
        /// `AllianceTrophyGrid`（放命名空间那一层，自检在**编辑器程序集**里也要调它的 `ColumnsFor`）。</summary>

        static readonly PxRect ChatPreviewR = new PxRect(1479.80f, 109.80f, 1879.80f, 169.80f);

        Transform _general, _trophies;

        // ---- 🆕 2026-12-26（会话446 · 联盟离线 S2）：General 数据绑定 / 奖杯页头 / 联盟聊天预览 的活句柄 ----
        /// <summary>`GeneralDetails` 的数据绑定（见 `AllianceGeneralBinding`）；`Build` 时由 `AllianceGeneralDetails.Build` 交出。</summary>
        public AllianceGeneralBinding GeneralBinding { get; private set; }
        Label _trophyNameLabel, _trophyCountLabel, _previewRow1, _previewRow2;
        Transform _trophyBadgeNode; PxRect _trophyBadgeRect;
        /// <summary>两颗页签的**节点**（底图的九宫格挂在它下面、名字仍叫 `Image`）。
        /// 🔴 **2026-10-18（P1 §八 #3）**：类型从 `ImageQuad` 改成 `Transform` —— 九宫格底图是
        /// **九块子件**，换图要走 `AllianceTabBg.Build` 重建（`SetTexture` 换不了角块切分，见那个类的 doc）。</summary>
        Transform _infoBg, _trophiesBg;

        /// <summary>🆕 2026-10-03（A25④）：`MemberList>Scroll View` 那一格的**纵向滚动区**
        /// （全壳唯一一份滚动实现 = `MenuScroll`）。由 `AllianceGeneralDetails.Build` 建好后写进来
        /// （滚动视口归那一层所有 —— `SocialPage.Clip` 也是从那儿设的）。
        /// 🔴 原版档位**先读再定**：`AllianceMemberVariant>GeneralDetails>MemberList>Scroll View` 是
        /// `Image + ScrollRect` `h=0 v=1` · **`m_MovementType=1`(Elastic)** · `m_Inertia=1`
        /// · `m_Elasticity=0.1` · `decel=0.135` · `m_ScrollSensitivity=50`（原始 JSON 实读：
        /// `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-2224558054710517597.json`
        /// 的 `m_MovementType: 1` + `m_Content → -1690316978600091485`）；
        /// 视口身上是 `Image + Mask`（`showGraphic=0`）—— 我们拿 `Viewport` 那个节点自己的矩形当视口。
        /// ⚠️ **2026-10-04 更正 + 记账（A35③ 审查查出）** —— 这一段原来写「它**整套几何**用的是另一份实例
        /// （`AllianceNotMemberVariant>GeneralDetails`…）」：**说重了，实际是【两份混着用】**。
        /// 逐节点核过（判据 = 普查 `社交_联盟与好友页.md:264-330` 那份 act T 子树 vs `:171-240` 那份 act F 子树）：
        /// <list type="bullet">
        /// <item>我们这棵树的**上半段 = `AllianceNotMemberVariant>GeneralDetails`**（RT `-8680982849342087005`，
        /// 原版 **act F**）：根 `332.67,162.04→1919.00,1080.02` · `BadgeDrawer 360.40,170.48→610.95,405.60`
        /// · 盟名 `614.88,177.48→1114.24,248.56` · 两个评级块 y `237.38 / 318.21` · `Config fields
        /// 1079.54,183.02→1862.35,243.02`。</item>
        /// <item>**下半段 = `AllianceMemberVariant>GeneralDetails`**（RT `-4327119531760820061`，act **T**，
        /// 也就是**这棵树该用的那一份**）：`Description input text 1130.44,288.85→1879.21,482.08` ·
        /// `Divisor line members 330.67,489.85→1920.50,493.53` · `MemberList 369.42,446.55→1880.92,1080.05`
        /// · `members label 369.42,447.01→964.25,488.44` · `Scroll View 369.67,493.63→1880.67,1080.05`
        /// —— 这几处**都对**。</item>
        /// </list>
        /// ⇒ 🔴 **这一棵树的几何是「两份实例各取一半」= 真偏离**（act T 那份的上半段整体比 act F **低 26.79px**
        /// （根 `y 162.04 → 188.83`）、**左移 1.5px**（根 `x 332.67 → 331.17`））。
        /// 🔴 **同一处的第二半（更要紧）**：`Config fields` 五个子件的**显隐也是取的 act F 那份**，与 act T **正好相反** ——
        /// act F 里 `extra_info`=T、`LanguagesDropdown`/`Privacy Dropdown`/`Edit`/`Confirm`/`Cancel` 全 **F**
        /// （普查 `:186-220`：`:187` vs `:188,201,214,217,220`）；
        /// act T 里 `extra_info`=**F**、那五个全 **T**（普查 `:279-313`：`:280` vs `:281,294,307,310,313`）。
        /// <para>✅ **2026-10-04（A29）上面两条都已收掉** —— 这棵树现在**整套几何、整套显隐都取 act T 那一份**
        /// （`GeneralR` = 331.17,188.83→1920.00,1080.05；上半段十几处矩形逐个换；`Config fields` 那一行
        /// 换成两个下拉 + 三个钮、去掉 `extra_info`）。逐值判据与出处见 `AllianceGeneralDetails.Build`
        /// 的「A29」那一段。⛔ **A35 那句「本批没有动它」的记账到此作废**（不是推翻，是那条待办做完了）。</para>
        /// <para>✅ **2026-10-04（A55②）第二条记账也收掉了**：那一棵（**未入盟支**
        /// `AllianceNotMemberVariant>GeneralDetails`，RT `-8680982849342087005`，act F）**已经建出来**
        /// —— 挂在 `AlliancesTab.cs` 的 `AllianceSearchTab.BuildGeneralDetails()` 下，几何取 `GeoF`、
        /// 出厂 act F，由 `HandleDisplayAlliance`（「查看别的盟」那一态，
        /// `decomp_full/AllianceSearchTab__HandleDisplayAlliance.c`：把 `join`/`create` 两个菜单关掉、
        /// 把 `allianceView` 点亮再 `AllianceView.Draw(group)`）点亮。
        /// ⛔ 本行原来写的「**一个 `GeneralDetails` 都没有** ⇒ **还欠一棵**」**到此作废**（那条待办做完了）。</para></summary>
        public MenuScroll MemberScroll;

        /// <summary>`GeneralDetails>MemberList>Scroll View>Viewport>Content`（行挂它下面；重建时清它）。</summary>
        Transform _memberContent;

        /// <summary>🆕 2026-10-04（A30）：`TrophiesWindow>Scroll Rect` 那一格的**纵向滚动区**
        /// （与 `MemberScroll` 同一份实现 = `MenuScroll`；`TrophiesWindow` 与 `GeneralDetails` 是一对互斥支）。
        /// 🔴 原版档位**先读再定**（原始 JSON 实读
        /// `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_920958765198729379.json` =
        /// `TrophiesWindow>Scroll Rect` 上的 `ScrollRect`）：`m_Horizontal 0 / m_Vertical 1` ·
        /// **`m_MovementType = 1`（Elastic）** · `m_Inertia 1` · `m_Elasticity 0.1` · `m_DecelerationRate 0.135`
        /// · `m_ScrollSensitivity 50` · `m_Content → 4634450164399136931`（= `Item Drawer`）·
        /// `m_Viewport → 3982199931461492899` = **它自己那个 RT**（⇒ 视口就是 `Scroll Rect` 自己的矩形，
        /// 这一格**没有**另建一个 `Viewport` 子节点 —— 与 `MemberList>Scroll View` 那份不同）。
        /// 身上组件 = `ScrollRect + RectMask2D + Image`（那层 `Image` 是 `&lt;无图> Simple (1,1,1,0)`）。
        /// ⚠️ 与社交另两处不同：**只有它这一格的 `RectMask2D.m_Softness = (0,50)`**
        /// （`_tmp_view/q1_rm2d.txt:45`；`Open Alliances>Viewport` 与 `Friends Container/Viewport` 都是 `(0,0)`）——
        /// 软边怎么接见 `TrophyClipSoftness` 那段注释。</summary>
        public MenuScroll TrophyScroll;

        /// <summary>`TrophiesWindow>Scroll Rect>Item Drawer`（奖杯格挂它下面；重建时清它）。</summary>
        Transform _trophyContent;

        public GameObject GeneralView { get { return _general != null ? _general.gameObject : null; } }
        public GameObject TrophiesView { get { return _trophies != null ? _trophies.gameObject : null; } }

        /// <summary>由 `AllianceGeneralDetails.Build` 建完 `Content` 后登记（重建成员列要清它）。
        /// ⚠️ 只为「清空重填」用 —— **别在外面拿它摆件**（画图一律走本视图那几个助手）。</summary>
        public void SetMemberContent(Transform content) { _memberContent = content; }

        /// <summary>自检用：按当前 `SocialData.Members` 重画成员列（= 原版 `AllianceMemberList` 清空重填那条路）。
        /// **只给自检**（同 `FriendsTab.RebuildForTest` / `LeaderboardWindow.RebuildForTest`）。
        /// 🔴 **2026-10-04（A35⑧）：那一句早退原来是【静默】的**（`if (…) return;`）—— 形状危险：
        /// 真走到那一支就是「点了/滚了，什么都没发生、也什么都没说」（工程红线：不许静默失败）。
        /// 正常路径上到不了（`AllianceGeneralDetails.Build` 建完 `Content` 一定会 `SetMemberContent`），
        /// 所以补的是**出声**而不是改行为。</summary>
        public void RebuildMembersForTest()
        {
            if (_memberContent == null)
            {
                Debug.LogWarning("[Social] `AllianceMemberTab.RebuildMembersForTest`："
                               + "`MemberList>Scroll View>Viewport>Content` 还没登记（`SetMemberContent`）"
                               + "⇒ **成员列这一格不会重画**（画出来的还是上一次那一批行）。");
                return;
            }
            AllianceMemberRow.BuildAll(this, _memberContent, MemberScroll);
        }

        /// <summary>由 `AllianceMemberTab.BuildTrophies` 建完 `Item Drawer` 后登记（重建奖杯格要清它）。
        /// ⚠️ 只为「清空重填」用 —— **别在外面拿它摆件**（同 `SetMemberContent` 那条）。</summary>
        public void SetTrophyContent(Transform content) { _trophyContent = content; }

        /// <summary>🆕 2026-10-04（A30）：按当前 `SocialData.AllianceTrophies` 重画奖杯格
        /// （= 原版 `AllianceTrophiesView` 清空重填 `trophyHolder` 那条路；`trophyEntryPrefab` 逐条 Instantiate）。
        /// **只给自检**（本地奖杯数恒 0 —— 原版那个数是服务器的），滚轮回调也走它。
        /// 形状照 `RebuildMembersForTest`（**没登记就出声**，不静默）。</summary>
        public void RebuildTrophiesForTest()
        {
            if (_trophyContent == null)
            {
                Debug.LogWarning("[Social] `AllianceMemberTab.RebuildTrophiesForTest`："
                               + "`TrophiesWindow>Scroll Rect>Item Drawer` 还没登记（`SetTrophyContent`）"
                               + "⇒ **奖杯格这一格不会重画**（画出来的还是上一次那一批格）。");
                return;
            }
            BuildTrophyRows(_trophyContent);
        }

        public void Build()
        {
            BuildHeader();
            _general = Node(Root, "GeneralDetails", GeneralR);
            // ⚠️ 盟名走 `SocialData.GetCurrentPlayerAllianceName`（**当前盟**的名字 —— 这一支就是「我在的盟」那个盟；
            //    🆕 2026-10-28 B89-E22 · 账 139：那一口 = 原版 `AlliancesManager.GetCurrentPlayerAllianceName` 的等价物）。
            //    未入盟支那一棵传的是「**正在看的那个盟**」的名字，见 `AlliancesTab.cs` 的 `HandleDisplayAlliance`。
            string myAlliance; SocialData.GetCurrentPlayerAllianceName(out myAlliance);
            AllianceGeneralBinding gb;
            AllianceGeneralDetails.Build(this, _general, GeneralR, AllianceGeneralDetails.Variant.Member,
                                         myAlliance, out _, out gb);
            GeneralBinding = gb;
            _trophies = Node(Root, "TrophiesWindow", TrophiesR);
            BuildTrophies(_trophies);
            BuildChatPreview();
            ShowGeneral();       // 出厂：`TrophiesWindow` act F ⇒ 默认 General 那一支
        }

        // ---------------------------------------------------------- 二级页签

        void BuildHeader()
        {
            var head = Node(Root, "Alliance Header Buttons (1)", HeaderBtnR);
            Nine(head, "40k_Separator_Fade_Sides_Horizontal", HeadDivR, new Vector4(63f, 0f, 63f, 0f),
                 "Divisor line", L_Line, new Color(0.875f, 0.552f, 0.286f, 1f));
            var row = Node(head, "Tab buttons", TabsRowR);
            // 🔴 **2026-10-18（第七轮）：两颗页签的字走词条 —— 认过树才接的**（本文件这两颗的节点名
            //   `"Generic Tab UI Button Info"` / `"… Trophies"` 就是 `Toggle` 的第 3 实参）。
            //   配对判据（逐颗按 pid 读原版）：
            //     · `Generic Tab UI Button Info/Button Text` = TMP `General` + `mTerm` **`Settings/General/Title`**
            //       —— 🔴 **原版自己复用了【设置窗】那条通用词条**（表里 `Settings/General/Title` 那条，**本批不新增**）；
            //       它的父链 = `Button Text < Generic Tab UI Button Info < Tab buttons < Alliance Header Buttons (1)
            //       < AllianceMemberVariant < Alliances Tab < …` ⇒ **与我们这一颗逐节同名**；
            //     · `Generic Tab UI Button Trophies/Button Text` = TMP `Trophies` + `mTerm` **`SocialMenu/Alliances/Trophies`**
            //       （父链同上）⇒ 同一条。
            //   ⚠️ 这与 `Alliances invitations:` 那处的差别：那里**同名文案身上的 term 是别的窗的键**且父链对不上；
            //     这里是**父链逐节同名 + 节点名逐字相同** ⇒ 配对成立（不是凭名字像）。
            //   ⛔ 节点名那两个实参（`"Generic Tab UI Button Info"` / `"… Trophies"`）一字未动。
            _infoBg = Toggle(row, InfoBtnR, "Generic Tab UI Button Info", Loc.T("Settings/General/Title"), true);
            _trophiesBg = Toggle(row, TrophiesBtnR, "Generic Tab UI Button Trophies", Loc.T("SocialMenu/Alliances/Trophies"), false);
            Hit(row, "InfoHit", InfoBtnR, L_Hit, ShowGeneral);
            Hit(row, "TrophiesHit", TrophiesBtnR, L_Hit, ShowTrophies);
        }

        // ============================================================================================
        // 🔴 **13 处 `alignLeft` 对齐表**（全文件 **只此一处** —— 铁律 6：真值只写一份）
        // ============================================================================================
        // **判据 = 原版 `m_HorizontalAlignment` 的原文**（`1` = Left · `2` = Center · `4` = Right）。
        // 判据命令（本文件这一族**两个根**，各一条）：
        //   · `python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "AllianceMemberVariant" --depth 20 --md`
        //     ⇒ 读那一行的「对齐=」列（例：页签键报 `Center/Midline`）；
        //   · 成员行那一族是**独立根**（`AllianceMemberEntry`）：
        //     `python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all --rt 6030421012472178610 --md`。
        // 🔴 **原始 JSON 复核点**（两份实例各一份，⛔ 不是转述 —— 这两条正是「同名不同档」的那一对）：
        //   · `AllianceMemberVariant > {Alliance,Draft} Rating Display > Individual rating value`
        //     = **`Left/Midline`** ⇒ `m_HorizontalAlignment = 1`
        //     （`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-69344794122919773.json` /
        //      `…_-7031947786318323549.json`）；
        //   · `Alliance Member Entry > {Draft,Ranked} Rating > Individual rating value`
        //     = **`Right/Midline`** ⇒ `m_HorizontalAlignment = 4`
        //     （`…/MonoBehaviour_-6736837615115902813.json` / `…_5962791513722300338.json`）。
        //   ⇒ 🔴 **同名不同档**：这两族**必须按祖先链各取各的**（铁律 5·c）。
        //     此前两份普查（`资料/普查产出_1011/W5_A307_A255_A258.md:110-111` · `W5b_A317.md` §四·2）
        //     把「`Individual rating value` ×3 全是 `Right`」当成一句话 ⇒ **照它做会把上面那两处
        //     本来对的 `Left` 改成居中**（本件按 `Left` 落的）。
        //
        // | # | 站（节点） | 原版 | 我们这一侧 |
        // |---|---|---|---|
        // | 1 | 二级页签 `Button Text`（`General`/`Trophies`，1 个调用点） | `Center`(2) | **`alignLeft: false`**（原来没传 ⇒ 借缺省 `true` 被 `MenuDraw.AlignLeft` 推到左边缘，**真偏离**）· 标称 `60f` → **`44f`**（A413） |
        // | 2 | `CurrentActiveBadge Name/Text` | `Left`(1) | `alignLeft: true`（显式化，原缺省同值） |
        // | 3 | `CurrentActiveBadge Count/Text` | `Left`(1) | 同上 |
        // | 4 | 聊天行 `Message Preview/text` | `Left`(1) | 同上 |
        // | 5 | `Alliance name text/Text` | `Left`(1) | 同上 |
        // | 6 | `Config fields/extra_info`（act F 那棵） | `Right`(4) | **不动**（本来就对：`alignLeft: false` + `MenuDraw.AlignRight`） |
        // | 7 | `description text/Text` | `Left`(1) | `alignLeft: true`（显式化） |
        // | 8 | `members label/Text` | `Left`(1) | 同上（**另有 A412：这一颗不吃自适应**，见那一行的注释） |
        // | 9 | `{Alliance,Draft} Rating Display/Individual rating value`（2 个调用点） | `Left`(1) | **`false` → `true`**（原来传 `false` = 居中，**真偏离**）· 标称 `45f` → **`42f`**（A413） |
        // | 10 | 成员行 `member index` | `Center`(2) | **`alignLeft: false`**（原来没传 ⇒ 左对齐，**真偏离**） |
        // | 11 | 成员行 `member name` | `Left`(1) | `alignLeft: true`（显式化） |
        // | 12 | 成员行 `member role` | `Left`(1) | 同上 |
        // | 13 | 成员行 `{Draft,Ranked} Rating/Individual rating value`（2 个调用点） | `Right`(4) | `alignLeft: false`（已有）+ **`MenuDraw.AlignRight`**（这个口只有「左/居中」两档 ⇒ 右对齐要在 `Text(...)` 之后另接，先例 = `Shell/ProfileTab.cs` 的 `Consecutive login days`） |
        //
        // ⚠️ **两件事要把话说清**（别把「显式化」读成「改行为」）：
        //   · #2/#3/#4/#5/#7/#8/#11/#12 = **零行为变化**（缺省本来就是 `true`）—— 它们今天**是**对的；
        //     显式写出来的价值是「**钉住这个节点是 `Left`**」：谁把它改成 `false`，渲出来的左缘就离开矩形左缘。
        //   · 🔴 **`wrap` / `alignLeft` 的缺省今天都已经删掉**（两个口的形参必填，见
        //     `Shell/SocialWindow.cs` 的 `SocialPage.Text` / `SocialView.Text`）⇒ 这 13 处**必须逐处显式**，
        //     本表就是「谁该写什么」的唯一真值表。
        // ⚠️ `alignLeft: false` 的语义 = **不调 `MenuDraw.AlignLeft`**（不是「反向对齐」）——
        //   `SocialView.Text` 里那句是 `if (alignLeft) MenuDraw.AlignLeft(lb, r);` ⇒ 传 `false` 时
        //   没有任何对齐动作，字停在 TMP 自己那一档（原版 `m_HorizontalAlignment = 2` 的两处
        //   —— #1 / #10 —— 要的正是这个）。
        // ⚠️ **两条账不在本表里**（另有出处，别混进来）：`SocialView.Text` 的 `wrap` 真值 ⇒
        //   `Shell/SocialWindow.cs` 的 `SocialPage.Text` 头（A213 表）· 标称字号那一族 ⇒ A413 / A406。
        // ============================================================================================

        Transform Toggle(Transform parent, PxRect r, string name, string text, bool on)
        {
            var n = Node(parent, name, r);
            // 🔴 **2026-10-18（P1 §八 #3）**：底图从 `Rect`（单块拉伸）改成**九宫格**
            //   （原版这两颗 `Image.Type = Sliced` · `m_PixelsPerUnitMultiplier = 1.5`）；
            //   border 两张 sprite 各一份，统一在文件尾的 `AllianceTabBg`。改前 489px 整图横向压进
            //   260px（÷1.88）⇒ 圆角端帽被压扁。底图节点名仍是 `Image`（原版子件名）。
            AllianceTabBg.Build(Page, n, r, on, ArtTabOn, ArtTabOff, TabOnCol, TabOffCol, QOff + L_Btn);
            // 🔴 **A319 #1**：原版 `Generic Tab UI Button {Info,Trophies}/Button Text` = **`Center`(2)**
            //   （`menu_dump … "AllianceMemberVariant"` 那份的「对齐=」列报 `Center/Midline`）。
            //   原来没传 `alignLeft` ⇒ 借缺省 `true` 被 `MenuDraw.AlignLeft` 推到左边缘（**真偏离**）。
            // 🔴 **2026-10-12（A413）：标称字号 `60f` → `44f`** —— 原版 `m_fontSize = **44.0**`
            //   （同一行实读：`字号=44.0 基准=12.0 auto[12.0~44.0]`；`Info`/`Trophies` 两颗**逐颗**读过）。
            //   ⚠️ **同族陷阱**：`Alliance Header Buttons/Tab buttons/Generic Tab UI Button {Search,Create}/Button Text`
            //   **才是 60**（`字号=60.0 auto[12.0~60.0]`）—— 同一个 `Tab buttons` 家族**两套值**，
            //   ⛔ 别按名字猜（铁律 5·c）。📌 `F2_字号线收尾.md` §五·5 把那一对写成 `{Join,Create}`
            //   **是错的**：这两棵树里**没有 `Join`**（本处只管 `{Info,Trophies}` 这一对）。
            //   验收：`44 > autoMinPx 12` ⇒ `MenuDraw.TextBox` 那条守卫**照旧为真**、自适应跑的档不受影响
            //   （改的只是「自适应不跑」那一档会现形的声明值）。
            var tabBtnR = new PxRect(r.x1 + 9.66f, r.y1 + 4.66f, r.x2 - 9.66f, r.y2 + 4.66f);
            var lbTab = Text(n, tabBtnR, text, Color.white,
                 "Button Text", 44f, L_Text, 12f, wrap: false, alignLeft: false);
            // 🆕 **2026-10-16（A712 阶段 2）**：纵向那一半 —— 原版
            //   `Alliance Header Buttons (1)/Tab buttons/Generic Tab UI Button {Info,Trophies}/Button Text`
            //   = `对齐=Center/Midline` ⇒ `m_VerticalAlignment = 4096 (Midline)`
            //   （判据 = `python 工具/menu_dump.py bundle_menus_assets_all "AllianceMemberVariant" --depth 20 --md`。
            //    ⚠️ **两颗同档**：同一族的 `{Search,Create}` 那对在 `AlliancesTab`，那边也是 `Midline`）。
            MenuDraw.SetVAlign(lbTab, Label.VAlign.Midline, tabBtnR);
            // 🔴 **2026-10-08（波 C3 · A213 的 17 处收尾）：本文件有 6 处原版 `m_TextWrappingMode = 0`**
            //   （`SocialPage.Text` / `SocialView.Text` 的 `wrap` 缺省是 `true` = `Normal`，而
            //    `SetAutoFitBox` → `SetWrapWidth` 会**无条件**把它开成 `Normal`）——
            //    真值逐条现读的判据只写一处：`Shell/SocialWindow.cs` 的 `SocialPage.Text` 文档头
            //    （§A213 那张表在 `资料/普查产出_1008/波C3_A212其余_A213_A214.md`）。本文件这 6 处是：
            //      · 本行（页签键 `Button Text`，原版 `Generic Tab UI Button {General,Trophies}/Button Text` = **0**）
            //      · `本文件` 关注徽标 `CurrentActiveBadge Name > Text`（`Featured: Trophy Name`）= **0**
            //      · `本文件` 同族 `CurrentActiveBadge Count > Text`（`45 Trophies Achieved!`）= **0**
            //      · `:711` 聊天行 `MsgRow > text`（`…/Message Preview > text`，fs23）= **0**
            //      · `:877` 概览 `GeneralDetails/Content/Alliance name text > Text` = **0**
            //      · `:1182` 名次 `member index > Text` = **0**
            //   ⛔ 其余 7 处（`:899`/`:944`/`:952`/`:1029`/`:1200`/`:1202`/`:1220`）原版都是 **1**
            //   ⇒ **不许一刀切**把它们也关掉（那 7 处改了就是**新的**偏离）。
            //   🔴 **2026-10-11（A258）**：上面那 6 处（已显式传 `false`）**一个字没动**，而**那 7 处现在各自显式传
            //   `wrap: true`**（与缺省值逐字等价）。⚠️ **缺省值本批没删成**（阻塞点 = `Editor/MainMenuScene.cs`
            //   一条 7 实参的 `Clip` 探针，那文件不在白名单）⇒ 判据与最小改法只写在
            //   `Shell/SocialWindow.cs` 的 `SocialPage.Text` 文档头，**别在这儿抄第二份**。
            //   ⛔ **行号那一串会漂** —— 认节点名，别认行号。
            return n;              // 2026-10-18：返**节点**（九宫格底图挂在它下面），⛔ 不是 `ImageQuad` 了
        }

        // ---------------------------------------------------------- 🆕 2026-10-27（E9 · 账 53）
        /// <summary>原版 `AllianceMemberTab.onTrophyTab` —— **上次停在哪一支**（`Initialize` 按它恢复：
        /// 假 ⇒ `General`、真 ⇒ `Trophies`）。三个写点逐句照原版（`out_cpp2il_dev_ilspy/AllianceMemberTab.cs:28-105`）：
        /// `Initialize` 的两个分支各写一次 · `ShowGeneralView` ⇒ false · `ShowTrophiesView` ⇒ true。</summary>
        bool _onTrophyTab;

        /// <summary>自检读口：现在停在奖杯支吗。</summary>
        public bool OnTrophyTab { get { return _onTrophyTab; } }

        /// <summary>= 原版 `AllianceMemberTab.Initialize()`（**逐句**，判据
        /// `AllianceMemberTab__Initialize.c` ＋ `out_cpp2il_dev_ilspy/AllianceMemberTab.cs:28-72`）：
        /// ① `gameObject.SetActive(true)`；② 按 `onTrophyTab` 点亮对应那一支、关掉另一支、`isOn` 置位、
        /// `onTrophyTab` 写回；③ `AlliancesManager.GetCurrentGroup(view.Draw)` —— **重拉数据再重画**。
        /// <para>本地等价物：③ 换成「按当前 `SocialData` 重填那一列」（`General` ⇒ 成员列、
        /// `Trophies` ⇒ 奖杯格），见 `ShowGeneral` / `ShowTrophies` 的末句。</para>
        /// <para>🔴 **谁调它**：原版是 `AlliancesTab.ToFocus/Refresh`（每次进联盟页都重跑）。我们挂
        /// <see cref="OnEnable"/> —— 同一件事（联盟页/本支被点亮时），只是钩子不同
        /// （`AlliancesTab.cs` 不在本批白名单内）。**这就是「页签态记忆」的落地点**（账 53①）。</para>
        /// <para>⚠️ `AddComponent` 那一刻 GameObject 已激活 ⇒ `OnEnable` 会**先跑一次**，
        /// 那时 `_general` 还是 null ⇒ 直接返回（否则会对着 null 切显隐）。</para></summary>
        public void Initialize()
        {
            if (_general == null) return;        // 还没 `Build()`
            gameObject.SetActive(true);
            if (!_onTrophyTab) ShowGeneral();    // 原版：`generalButton.isOn = true` + 显示 General + `onTrophyTab = false`
            else ShowTrophies();                 // 原版：`trophiesButton.isOn = true` + 显示 Trophies + `onTrophyTab = true`
        }

        /// <summary>见 <see cref="Initialize"/>。幂等（只切显隐 + 重填一次）。
        /// 🆕 会话447：同时订阅离线聊天仓库的更新 —— 联盟频道的普通消息（聊天窗里发的）也会让本页 ChatPreview 重算；
        /// 只收到 Commit/AllianceChanged 才刷新的话，关掉聊天窗回来看到的是旧预览。</summary>
        void OnEnable()
        {
            EnsureAllianceChatSubscription();
            Initialize();
        }

        void OnDisable()
        {
            if (_allianceChatSubscribed) { SocialOfflineStore.ChatUpdated -= OnAllianceChatUpdated; _allianceChatSubscribed = false; }
        }

        bool _allianceChatSubscribed;
        void EnsureAllianceChatSubscription()
        {
            if (_allianceChatSubscribed) return;
            SocialOfflineStore.ChatUpdated += OnAllianceChatUpdated;
            _allianceChatSubscribed = true;
        }

        void OnAllianceChatUpdated(string channel)
        {
            if (this == null) return;
            if (!string.IsNullOrEmpty(channel) && channel != SocialData.AllianceChatChannel) return;
            RefreshChatPreview();
        }

        public void ShowGeneral()
        {
            if (_general != null) _general.gameObject.SetActive(true);
            if (_trophies != null) _trophies.gameObject.SetActive(false);
            SwapTabArt(false);
            _onTrophyTab = false;                // 原版 `ShowGeneralView`
            // 原版这一支末尾 `instance.GetCurrentGroup(generalView.Draw)` = 重拉数据 → 重画。
            // 本地等价物 = 按当前 `SocialData.Members` 清空重填成员列（同一条「清空重填」路）。
            if (_memberContent != null) AllianceMemberRow.BuildAll(this, _memberContent, MemberScroll);
            // 🆕 会话446：General 的字段全部按当前 Group 快照重铺（未入盟 ⇒ 保持出厂占位），并刷新联盟聊天预览。
            if (GeneralBinding != null) GeneralBinding.RefreshFromSocialData();
            RefreshChatPreview();
        }

        public void ShowTrophies()
        {
            if (_general != null) _general.gameObject.SetActive(false);
            if (_trophies != null) _trophies.gameObject.SetActive(true);
            SwapTabArt(true);
            _onTrophyTab = true;                 // 原版 `ShowTrophiesView`
            RefreshTrophyHeader();
            if (_trophyContent != null) BuildTrophyRows(_trophyContent);   // 原版 `GetCurrentGroup(trophiesView.Draw)`
            RefreshChatPreview();
        }

        // ============================================================ 🆕 2026-12-26（会话446 · 联盟离线 S2）
        /// <summary>联盟状态变更后由 `AlliancesTab.Refresh` 调用：保留当前二级页签，只把数据重铺一遍。
        /// 原版 `Initialize` 末尾的 `AlliancesManager.GetCurrentGroup(view.Draw)` 就是重拉数据重画。</summary>
        public void RefreshFromSocialData()
        {
            if (_general == null) return;
            RefreshTrophyHeader();
            if (_onTrophyTab)
            {
                if (_trophyContent != null) BuildTrophyRows(_trophyContent);
            }
            else
            {
                if (GeneralBinding != null) GeneralBinding.RefreshFromSocialData();
                if (_memberContent != null) AllianceMemberRow.BuildAll(this, _memberContent, MemberScroll);
            }
            RefreshChatPreview();
        }

        /// <summary>奖杯页头两行 + 大徽章：按当前 `AllianceTrophyModel` 定义/状态重算（原版 `AllianceTrophiesView.Draw`
        /// 写 `selectedBadgeText` / `countText` / `selectedBadgeDisplay.Draw(featuredTrophy.GetCurrentStatus())`）。</summary>
        void RefreshTrophyHeader()
        {
            if (_trophyNameLabel != null) _trophyNameLabel.SetText(FeaturedTrophyText());
            if (_trophyCountLabel != null) _trophyCountLabel.SetText(TrophyCountText());
            if (_trophyBadgeNode != null)
            {
                for (int i = _trophyBadgeNode.childCount - 1; i >= 0; i--) SocialWindow.DestroySafe(_trophyBadgeNode.GetChild(i).gameObject);
                var fDef = FeaturedTrophyDef();
                int fTier = fDef != null ? Mathf.Max(1, AllianceTrophyModel.CurrentTier(fDef, AllianceTrophyModel.StateOf(fDef))) : 0;
                if (fDef == null || AllianceBadgeArt.DrawTierFrame(_trophyBadgeNode, _trophyBadgeRect, fTier, "Frame", Page.Q + QOff + L_Art) == null)
                    Node(_trophyBadgeNode, "Frame", _trophyBadgeRect);
                if (fDef == null || AllianceBadgeArt.Draw(_trophyBadgeNode, _trophyBadgeRect, fDef.RewardBadgeId, "Badge", Page.Q + QOff + L_Art + 1) == null)
                    Node(_trophyBadgeNode, "Badge", _trophyBadgeRect);
            }
        }

        /// <summary>联盟聊天预览（`ChatPreview(channelType=1)`）刷新：原版 `ChatPreview.UpdatePreviews(channel, messages)`
        /// —— 只在本实例对应频道（Alliance）、且消息数 ≥ 1 时取**最后两条**填两行并 `Show`；0 条保持隐藏。
        /// 已退盟 ⇒ 一律隐藏（Member 整支也不在）。点开走既有 `Win.OpenChat()`（`StartingChannel = Alliance`）。</summary>
        public void RefreshChatPreview()
        {
            if (_chatPreview == null) return;
            bool inAlliance = SocialData.AllianceIsMember;
            if (!inAlliance) { AllianceChannelPreviewCount = 0; SetChatPreviewVisible(false); return; }
            // 🔶 会话454：与聊天窗同一取数口 —— 只有自有云在线∧当前云盟 overlay 有效时才只取 Alliance 云来源行；否则原表本体（旧行为零变化）。
            var all = SocialCloudChatBridge.VisibleMessagesForChannel(SocialData.AllianceChatChannel);
            var picked = new System.Collections.Generic.List<SocialData.ChatMessage>();
            for (int i = all.Count - 1; i >= 0 && picked.Count < 2; i--)
                if (all[i] != null && all[i].Channel == SocialData.AllianceChatChannel) picked.Insert(0, all[i]);
            if (picked.Count == 0) { AllianceChannelPreviewCount = 0; SetChatPreviewVisible(false); return; }
            string t0 = SocialData.Text(picked[0]);
            if (_previewRow1 != null) MainMenuRuntime.SetPreviewRow(_previewRow1, picked[0].Sender, t0);
            if (_previewRow2 != null)
            {
                if (picked.Count > 1) MainMenuRuntime.SetPreviewRow(_previewRow2, picked[1].Sender, SocialData.Text(picked[1]));
                else if (_previewRow2.gameObject.activeSelf) _previewRow2.gameObject.SetActive(false);
            }
            // 预览可见数 = 实际填进两行的条数（1 或 2）；未读/总数读口见 AllianceChannelPreviewCount。
            AllianceChannelPreviewCount = picked.Count;
            SetChatPreviewVisible(true);
        }

        /// <summary>最近一次联盟预览实际填入的行数（0 = 隐藏；1 或 2；自检读口）。</summary>
        public int AllianceChannelPreviewCount { get; private set; }
        /// <summary>联盟预览两行当前文字（自检读口；隐藏也返回）。</summary>
        public string AlliancePreviewRowText(int row)
        {
            var lb = row == 0 ? _previewRow1 : _previewRow2;
            return lb != null ? lb.Text : null;
        }

        void SwapTabArt(bool trophiesOn)
        {
            // 🔴 **2026-10-18（P1 §八 #3）**：原版 `EverguildToggle.ToggleSprite` 是
            //   `Image.sprite = isOn ? onSprite : offSprite`（**每颗按自己的 `m_IsOn` 各取各的**）——
            //   改前我们把**同一张 onSprite** 刷到两颗身上、只靠染色区分。这里改成**各按各的状态**取图，
            //   并且因为两张 sprite 的 `m_Border` 不同，换图必须**重建九宫格**（`AllianceTabBg.Build`）。
            AllianceTabBg.Build(Page, _infoBg, InfoBtnR, !trophiesOn, ArtTabOn, ArtTabOff, TabOnCol, TabOffCol, QOff + L_Btn);
            AllianceTabBg.Build(Page, _trophiesBg, TrophiesBtnR, trophiesOn, ArtTabOn, ArtTabOff, TabOnCol, TabOffCol, QOff + L_Btn);
        }

        // ---------------------------------------------------------- `TrophiesWindow`（`AllianceTrophiesView`）

        /// <summary>联盟奖杯页。两个标题：有数据时走**官方词条**（`Trophies/CurrentFeatured` 与
        /// `Trophies/Count{,/Singular}`，判据 = `AllianceTrophiesView.Draw` 那三处 `GetTranslation`）；
        /// 没有数据时退回 prefab 里的字面样例串（`Featured: Trophy Name` / `45 Trophies Achieved!`
        /// —— 那两条都是资产里的真字符串，不是我们编的）。⇒ 见 `FeaturedTrophyText` / `TrophyCountText`。
        /// 奖杯行是 `TrophyDisplay`（`Item Drawer` 里的一个，运行期按数量生成）。
        /// 🔴 这一支**本地走不到**（见文件头 ①）⇒ 我们只把**看得见的骨架**照建。</summary>
        void BuildTrophies(Transform root)
        {
            var nm = Node(root, "CurrentActiveBadge Name",
                          new PxRect(598.41f, 217.39f, 1493.50f, 267.22f));
            _trophyNameLabel = Text(nm, new PxRect(598.41f, 217.39f, 1493.50f, 267.22f), FeaturedTrophyText(),
                 Color.white, "Text", 50f, L_Text, 12f, wrap: false, alignLeft: true);   // A319 #2（原版 `Left`(1)）· 原版 `折行=0`（判据见 `Toggle` 那段）
            var cnt = Node(root, "CurrentActiveBadge Count",
                           new PxRect(597.94f, 267.62f, 1504.44f, 318.73f));
            _trophyCountLabel = Text(cnt, new PxRect(597.94f, 267.62f, 1504.44f, 318.73f), TrophyCountText(),
                 Color.white, "Text", 40f, L_Text, 12f, wrap: false, alignLeft: true);   // A319 #3（原版 `Left`(1)）· 原版 `折行=0`（同上）
            // `CurrentActiveBadge`：那一枚大徽标（`AllianceBadgeDrawer`）—— 图 = `featuredTrophy.reward` 那一枚
            //   （2026-10-28 B88-B7 起画真图；`AllianceBadgeArt` 的 id→图 表，判据 R8 §二）
            var badgeR = new PxRect(414.00f, 204.89f, 579.95f, 360.62f);
            var badge = Node(root, "CurrentActiveBadge", badgeR);
            _trophyBadgeNode = badge; _trophyBadgeRect = badgeR;
            // 🔴 **2026-10-27（E9 · 账 73③ 的「可画那一半」）**：原版 `selectedBadgeDisplay.Draw(...)` 会先
            //   `SetTierFrame(tier)`（`AllianceBadgeDrawer__SetTierFrame` → `LoadTierFrame`，下标
            //   `Math.Max(0, tier-1)`）再画那一枚徽记。**档位框的图本地有**（`Alliance_Trophies_TIER1..4`
            //   在 `Resources/Art/ui_menu/`，`AllianceTrophyArt.GetTierFrame` 已能用；同一格奖杯在
            //   `BuildTrophyCell` 里早就在这么画）⇒ 这一半**照画**。
            //   ⚠️ 徽记本身（`Badge`）：**2026-10-28（B88-B7）已接上** —— 16 份 `AllianceBadge` SO 的 id→图 全解出
            //   （判据 `B88_R8_安卓包徽章挖掘.md` §二）；下面 522 行起画的就是它。旧注「判据空」已作废。
            var fDef = FeaturedTrophyDef();
            var fTier = fDef != null
                ? Mathf.Max(1, AllianceTrophyModel.CurrentTier(fDef, AllianceTrophyModel.StateOf(fDef))) : 0;
            // 🔴 **2026-10-28（B88-B7 · 顺手修，铁律 14）**：这一句原来传的是 `L_Art`（= 2）**直接给 `MenuDraw.Rect`**
            //   —— 那个口的第 5 实参是**绝对渲染队列**（别处一律 `Page.Q + QOff + …`，见 `NineSoft` / `TextSoft`），
            //   队列 2 = 整页最底 ⇒ 框会被页底压住（画了看不见）。这里补上页带基址。
            if (fDef == null || AllianceBadgeArt.DrawTierFrame(badge, badgeR, fTier, "Frame", Page.Q + QOff + L_Art) == null)
                Node(badge, "Frame", badgeR);
            // 🔴 **2026-10-28（B88-B7 · 账 73③ 的**徽记**那一半）**：原版 `selectedBadgeDisplay.Draw(...)` 画的就是
            //   `featuredTrophy.reward`（`AllianceBadge`）那张图 —— 判据此前记成「判据空」，**已被 B88 资源挖掘推翻**
            //   （16 份 SO 的 id→图 全解出，见 `AllianceBadgeArt`）。这里按 featured 那一枚的 `RewardBadgeId` 画。
            if (fDef == null) Node(badge, "Badge", badgeR);       // 无定义表 ⇒ 不知道是哪一枚：只建结构（⛔ 不拿默认徽章冒充）
            else if (AllianceBadgeArt.Draw(badge, badgeR, fDef.RewardBadgeId, "Badge", Page.Q + QOff + L_Art + 1) == null)
                Node(badge, "Badge", badgeR);
            Nine(root, "40k_Separator_Fade_Sides_Horizontal", new PxRect(331.07f, 376.71f, 1920.10f, 380.39f),
                 new Vector4(63f, 0f, 63f, 0f), "Divisor line Trophies", L_Line,
                 new Color(0.875f, 0.552f, 0.286f, 1f));
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：这颗 `Scroll Rect` 就是**裁切状态的载体**。
            //    ⚠️ **本页没有 `Viewport` 节点**（原版树是 `TrophiesWindow/Scroll Rect/{Viewport}/Item Drawer`，
            //    我们少了中间那层）⇒ 同 `AvatarTab`/`TitleTab`：`ViewportClip` **直接挂在现成的
            //    `Scroll Rect` 上**（它的 rect 就是 `TrophyScrollR` = 滚动区的视口矩形，零结构改动，
            //    `FindAbove` 从 `Item Drawer` 走一级就命中）。
            //    参数：`padding = (0,0,0,0)` · `softness = TrophyClipSoftness = (0,50)`
            //    （原版 `TrophiesWindow>Scroll Rect` 那个 `RectMask2D` 实读）。
            var scroll = ViewportClip.Hang(root, "Scroll Rect", TrophyScrollR, Vector4.zero, TrophyClipSoftness).transform;
            // 🆕 **2026-10-04（A30）：这一格补上纵向滚动区 + 裁切**（此前是**一个空节点** ⇒ 奖杯一多就
            //   **画到框外**：原版那层 `RectMask2D` 没人等效）。做法与社交另两处
            //   （`Open Alliances` / `Friends Container`）和成员列**同一套**（同一份 `MenuScroll`）：
            //   **先有滚动区、再谈裁切** —— 只补裁切会把后面的格**藏掉**而不是可滚。
            //   🔴 **2026-10-13（A435 阶段 2 · 丙）**：裁切状态已迁到上面 `ViewportClip.Hang` 那颗节点上。
            //   ⚠️ 档位 = 原版 `m_MovementType = 1`（**Elastic**）—— ⛔ 别套 `BattleLogPopup` 那一档。
            //   ⚠️ `Owner` 取 `TrophiesWindow` **这一棵**（点 `General` 键切回来时它是关的 ⇒
            //     这一格必须一起失去滚轮命中；`HitScroll` 判的就是 `Owner.activeInHierarchy`）。
            var sc = MenuScroll.TopAligned(TrophyScrollR, 0f, 50f);     // 内容高在 `BuildTrophyRows` 里按格数写；原版 `TrophiesWindow/Scroll Rect` = 50（D_N29）
            sc.Owner = root.gameObject;
            sc.Elastic = true;
            sc.OnChanged = RebuildTrophiesForTest;                 // 滚轮只改 `Offset`、**画是调用方的事**
            SocialPage.RegisterScroll(sc);                         // 指针层要认识它，滚轮才落得到这一格上
            TrophyScroll = sc;

            // 内容容器（原版 `Item Drawer` = 那个带 `GridLayoutGroup` + `ContentSizeFitter(VerticalFit=1 MinSize)`
            // 的节点）：出厂高 **377**（= 通式在 1 排的取值，两条路对上，见 `AllianceTrophyGrid.H1Row`）
            var drawer = Node(scroll, "Item Drawer", new PxRect(TrophyScrollR.x1, TrophyScrollR.y1,
                                                               TrophyScrollR.x2, TrophyScrollR.y1 + AllianceTrophyGrid.H1Row));
            SetTrophyContent(drawer);      // 🔴 A435·丙起：裁切在**上一行那颗 `Scroll Rect` 的 `ViewportClip`** 上
            BuildTrophyRows(drawer);
        }

        /// <summary>奖杯格（原版 `TrophyDisplay`）—— 按 `Scroll Rect>Item Drawer` 那个 `GridLayoutGroup` 逐格摆。
        /// 🔴 **格位要自己推**（`menu_dump` 的布局算法只做 V/H、不做 grid，普查 §C·3）——判据 = UGUI
        /// `GridLayoutGroup.cs:184/188`，参数逐值实读原始 JSON（见本文件末尾 `AllianceTrophyGrid` 那段注释）。
        /// 视口宽 1554.03 ⇒ **5 列**（`376.97,401.51` 那一格 = 视口左上 + (10, 23) 可反证）。
        /// 🆕 2026-10-04（A30）：格按**滚动偏移之后**的位置摆（`MenuScroll.Shift`）、
        /// 整格滚出视口的**不建**；裁切（框 + `(0,50)` 软边）长在 `Scroll Rect` 那颗 `ViewportClip` 上
        /// （A435·丙 起 —— 原来那句「画之前 `SetClip(视口)`、画完清掉」已作废）。</summary>
        void BuildTrophyRows(Transform drawer)
        {
            for (int i = drawer.childCount - 1; i >= 0; i--) SocialWindow.DestroySafe(drawer.GetChild(i).gameObject);
            // 🆕 **2026-10-25（代理 G 执行）**：格数优先取 `AllianceTrophyModel`（有定义表时 = 可见定义数；
            //   没有 ⇒ `-1` ⇒ 退回原来的 `SocialData.AllianceTrophies` 计数，**行为不变**）。
            //   判据 = 原版 `AllianceTrophiesView.Draw` 按 `trophies` 列表逐条 Instantiate；
            //   定义表本地没有（见 `AllianceTrophyModel.WhyNoDefs`）。
            int nModel = AllianceTrophyModel.VisibleCountOrMinusOne;
            int n = nModel >= 0 ? nModel : SocialData.AllianceTrophies;
            var sc = TrophyScroll;
            // 🔴 **裁切/摆位只有一个来源 = 滚动区的 `Viewport`**（同 `FriendsTab.BuildRows` 那条收口：
            //    没有滚动区时才退回常量 —— 两处取不同矩形 = 迟早不一致）。
            var vpR = sc != null ? sc.Viewport : TrophyScrollR;
            int cols = AllianceTrophyGrid.ColumnsFor(vpR.W);
            int rows = Mathf.CeilToInt(n / (float)cols);

            // 内容高 = UGUI `GridLayoutGroup.cs:188` 的 MinSize：
            //   `padding.vertical + (cell.y + spacing.y) × 排数 − spacing.y`
            //   （原版那个 `ContentSizeFitter` 的 `m_VerticalFit = 1 (MinSize)` —— 原始 JSON 实读
            //    `MonoBehaviour_-909385972349017949.json` 挂在 `Item Drawer` GO 上）
            //   ⇒ 1 排 = 377（= 原版出厂那个 `sizeDelta.y`）、0 排 = 8。
            //   ⚠️ 空表那一支**照样要写**（不写 ⇒ 上一次的内容高留在区里 = 静默的脏值）。
            float h = AllianceTrophyGrid.PadT + AllianceTrophyGrid.PadB + rows * AllianceTrophyGrid.CellH + (rows - 1) * AllianceTrophyGrid.GapY;
            if (sc != null) sc.ContentX2 = vpR.y1 + h;
            // 🔴 **先把 `Item Drawer` 摆到位、再建格** —— 格是按「绝对画布坐标」算 `localPosition` 的
            //    （`MenuDraw.Local` = 绝对中心 − **父节点世界位置**）⇒ 建完再挪父节点，整排会跟着偏
            //    （同 `FriendsTab.BuildRows` 那条实测教训）。
            drawer.localPosition = MenuDraw.Local(drawer.parent, vpR.x1, vpR.y1, vpR.x2, vpR.y1 + h);

            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：原来这里是 `_trophyClip = vpR; SetClip(vpR);` 那一对
            //    —— **删掉了**。裁切状态（框 + `(0,50)` 软边）长在 `BuildTrophy` 建的
            //    `Scroll Rect` 那颗 `ViewportClip` 上：三条 `*Soft` 助手与 `Page.*` 那条路都沿父链取它。
            //    ⛔ 留着 = 形参永远非空 ⇒ `Resolve` 走第 1 支 ⇒ 节点一个像素都不生效（静默）。
            // 🔴 **2026-10-04（A74②）**：`built` = **建出来的第几格**（⛔ 不是 `n` 里的下标 `i`）——
            //   它是格子队列带的编号来源（见本类顶部那段），因为**视口外的格不建**、下标会跳号。
            int built = 0;
            // 🔴 **2026-10-25（N9 · 账 76/89）**：重建之前清选中态表（旧格的描边会被销毁 ⇒ 不清就会点亮死节点）。
            ResetTrophyHighlights();
            for (int i = 0; i < n; i++)
            {
                int col = i % cols, row = i / cols;
                float x = vpR.x1 + AllianceTrophyGrid.PadL + col * (AllianceTrophyGrid.CellW + AllianceTrophyGrid.GapX);
                float y = vpR.y1 + AllianceTrophyGrid.PadT + row * (AllianceTrophyGrid.CellH + AllianceTrophyGrid.GapY);
                var r = new PxRect(x, y, x + AllianceTrophyGrid.CellW, y + AllianceTrophyGrid.CellH);
                if (sc != null)
                {
                    r = sc.Shift(r);                                  // 内容坐标 → 屏幕坐标（**只偏移、不裁**）
                    // 整格滚出视口 ⇒ **连节点一起不建**（省 quad，顺带它的点击区也不存在）。
                    // 🔴 求交那一份 = `MenuDraw.Visible`（**全工程唯一一份**求交；`ClipRect` 是它「顺带夹出
                    //    可见矩形」的那版，别在这儿再写一遍 `Max/Min`）。⚠️ 2026-10-07 更正（铁律 5 / A12①）：
                    //    原文写「= `MenuDraw.ClipRect`（全工程唯一一份）」—— 收口后那两句是**同一份**。
                    // 🔴 **2026-10-13（A776 · δ 族）**：形参由**自持的 `vpR`** 换成 **`null`（走父链节点）** ——
                    //    原来这是**第二状态源**：节点搬了粗筛还停在旧矩形（白建 / 漏建几块，静默）。
                    //    **逐处算过的等价推算（本处不是「一刀切」）**：
                    //      · 节点框 = `ClipPx`（世界坐标反推，A497 实测残差 **−6.1e-5 px**）；
                    //      · 节点 `padding = Vector4.zero` ⇒ `RenderClip == ClipPx`（`PaddedClip` 首句早退）；
                    //      · 而节点与 `vpR` **是同一条来源**：`ViewportClip.Hang(root, "Scroll Rect",
                    //        TrophyScrollR, …)` 与 `MenuScroll.TopAligned(TrophyScrollR, 0f)` ⇒ `sc.Viewport ==
                    //        TrophyScrollR` ⇒ 两者差**只有那趟 float32 往返**（~1e-4 px 量级）
                    //        ⇒ **远小于 0.05px 容差**（`NearPx` 那一档）⇒ 逐位等价。
                    //      · ⚠️ 自检宿主都先把 `cam.aspect` 钉成 `LayoutSpace.DesignAspect` 才建树
                    //        （`Editor/*.cs` 那句「批处理默认 4:3」）⇒ 那趟往返在自检里就是纯浮点误差。
                    //    ⛔ 别再退回裸 `ClipRect(r, vpR, …)`（A776 就是把它当缺陷记的）。
                    if (!MenuDraw.VisibleAbove(drawer, r, null)) continue;
                }
                // 🔴 **2026-10-04（A74②）：格数上限出声**（`QCellMax` = 那一带装得下的格数）。
                //   ⛔ 不许静默越界 —— 越过去就画到聊天窗（3300–3308）那一档上了，而画面上看不出来。
                //   ⚠️ 只在**第一次**越界时喊一声（`==` 而不是 `>=`）：连喊 N 条同一句话就是噪声。
                if (built == QCellMax)
                    Debug.LogError($"[Social] 奖杯格一次建了 **超过 {QCellMax} 格**，超出队列带 `{QCellBase}–"
                                 + $"{QCellBase + QCellMax * QCellStride - 1}` 的容量（`QCellMax = {QCellMax}` 格）"
                                 + " —— 多出来的格子**会与别的窗的层带重叠**（下一个是聊天窗 3300）。"
                                 + "要么改小格子/视口，要么给这一带扩容。");
                BuildTrophyCell(drawer, r, built);
                built++;
            }
        }

        /// <summary>一格 `TrophyDisplay`（原版那棵树，逐值见普查 `:358-372`）。
        /// <para>🔴 **2026-10-04（A30）订正两处几何**：① 格内偏移原来写的是**相对视口左上**的数
        /// （`Progress` 写 `x+35`/`x+283`，而那是 `401.97−366.97`）—— 单行硬摆时看不出来，
        /// 换到网格后**每一格都偏 10px** ⇒ 现在一律**相对格子自己**；② `Background`（进度条底）
        /// 原来拿的是 `ProgressBar`（Slider）那个矩形，现在是普查里 `Background` 自己的
        /// `400.72,693.93→649.97,722.46` + 它自己的染色 `(0.299,0.289,0.689,1)`。</para>
        /// <para>✅ **2026-10-04（A55③）把「本体」补齐**（A30 只做了滚动区）：`bg` · `BadgeDrawer` ·
        /// `title` · `Fill`/`end`/`Outline` · `Collectable Highlight`(act F) · 「点格子开
        /// `trophyInfoPopup`」那条命中路 —— 逐件几何/染色/九宫/`ppuMul` 见下面每行注释（出处 = 普查 `:359-372`）。
        /// 五张图**都已在 `Resources/Art/`**：`UI_Deck_Selection_Back_simple`（`ui_deck/`）·
        /// `40k_campaign_bar_{bg,fill,end,outline}` · `OctagonUI_Border_SDF`（`ui_menu/`）。</para>
        /// <para>🔴 **2026-10-04（FX-1）层序改成「照原版兄弟序」**（原来按「种类」派队列 ⇒ 两处**正好反的**）：
        /// 本格那一段带里的号（`CellQueue(builtIndex, LC_*)` —— 定义与逐条判据见本类顶部 ——
        /// 判据 = 原始 JSON 的 `m_Children`：`TrophyDisplay` = `[Collectable Highlight, bg, …]` ·
        /// `ProgressBar` = `[Background, Outline, counter]` 而 `end` 是 `Fill` 唯一的子）。
        /// 修的两处：**`bg` 压 `Collectable Highlight`**（原来 `hl` 在 `bg` 上面）·
        /// **`Outline` 压 `end`**（原来 `end` 在 `Outline` 上面）。</para>
        /// <para>🔴 **两处已知偏离，如实记着**（都不是「猜的」，是**没有那套机制**）：
        /// ① 原版 `Background` / `Fill` / `Outline` 三个 `Image` 上都挂着 **`Mask`（`showGraphic=1`）**
        ///    —— 出厂进度 0 ⇒ `Fill` 宽 **0** ⇒ 它的 `Mask` 把子件 `end` 整个裁掉。**我们没有掩码体系**
        ///    （同 `ProfileTab` 文件头那条「只建节点、不做真裁切」）⇒ 这一格会把 `end` 端帽画出来。
        ///    ⚠️ 本地奖杯数恒 0 ⇒ 一格都不建，**看不到**；哪天有真进度数据、`Fill` 撑开了，这两者才一致。
        ///    📌 **2026-10-04（FX-1）**：`end` 与 `Outline` 重叠的那 ≈5.7px 现在由 `Outline` 压住
        ///    （队列按原版兄弟序，见上面那段）—— 单看这一处，明暗关系已经与原版一致。
        /// ② `title` / `counter` 的**字**：奖杯名与进度在服务器 ⇒ 我们按「零值」摆（`""` / `0/0`），
        ///    不拿 prefab 里的样例串（`Trophy Name ` / `100/200`）—— 一格一个名字会被当成真数据
        ///    （口径 = `SocialData` 文件头「别为了好看塞假数据」）。**节点、字号、对齐照建**。</para></summary>
        /// <para>🔴 **2026-10-04（A74②）：队列号按【格号】错开** —— 本格用自己那一段带
        /// `CellQueue(builtIndex, LC_*)`（见本类顶部那一段），⛔ 不再是「同类同号」。
        /// `builtIndex` = **建出来的第几格**（不是 `n` 里的下标 —— 视口外的格不建，下标会跳号）。</para>
        void BuildTrophyCell(Transform drawer, PxRect r, int builtIndex)
        {
            var cell = Node(drawer, "TrophyDisplay", r);
            // 🔴 本格那一段带的号是**绝对**的（3210 起），而本类那三个助手一律算 `Page.Q + QOff + qOff`
            //    （= 3205 + qOff）⇒ 这里把绝对号减回**页内偏移**。恒等式：
            //    `3205 + (CellQueue(i, L) − 3205) == CellQueue(i, L)`。
            int CellQ(int layer) { return CellQueue(builtIndex, layer) - (Page.Q + QOff); }

            // 🔴 **2026-10-25（N9 · 账 73/76/88/89）**：**一格奖杯的数据源**提前到这里算一次
            //   （原来只在画徽记时才取 ⇒ 标题/进度/选中态拿不到）。
            //   · 有定义表时 = 该格的 `AllianceTrophyDef` + 它的进度态（档位 = `CurrentTier`）；
            //   · 没有定义表（**本地默认**，见 `AllianceTrophyModel.WhyNoDefs`）⇒ `null`，
            //     下面三件一律按「无数据」处理（⛔ 不编一个名字/进度出来）。
            var trophyDef = AllianceTrophyModel.VisibleAt(builtIndex);
            var trophyState = AllianceTrophyModel.StateOf(trophyDef);
            int trophyTier = AllianceTrophyModel.CurrentTier(trophyDef, trophyState);

            // `Collectable Highlight`（八角描边 · 九宫 52 · `fillCenter=0` · 染色 `(1,0.545,0,1)` · ppuMul 0.94）
            //   —— **出厂 act F**：原版 `AllianceTrophyEntry.Initialize` 第一句就是
            //   `highlight.SetActive(false)`（反编译 `AllianceTrophyEntry__Initialize.c:19`，字段 0x48）。
            //   🔴 **点亮它的判据是 `IsFeatured`**（2026-10-04 FX-1 订正 —— 原来写的是「可收集/达成」）：
            //   `AllianceTrophiesView.Draw` **只对 `AllianceTrophy.IsFeatured` 为真的那一枚**调
            //   `ToggleSelected`（`AllianceTrophiesView__Draw.c:192-196`：
            //   `cVar3 = AllianceTrophy__get_IsFeatured(uVar8,0); if (cVar3 != '\0') { …ToggleSelected… }`），
            //   而 `ToggleSelected` 才是 `SetActive(entry+0x48, 1)` 那一处（`…__ToggleSelected.c`）
            //   —— `Select`/`Deselect` 全仓**没有调用点**。我们这边奖杯状态在服务器 ⇒ 照出厂态
            //   **建了但关着**（节点在 ⇒ 那一态可切；⛔ 别当成「装饰件不建」—— 它是有状态的那一件）。
            //   矩形比格子大（`(0,0)→(1,1)` + sizeDelta 62.46×72.74 ⇒ 四周各溢出一圈）。
            //   🔴 **队列 = `CellQ(LC_Ring)`（本格带的最底那一号，3210 + 6×格号）**：原版 `TrophyDisplay`
            //   的 `m_Children` 里它是**第一颗**子件 ⇒ 画在 `bg` **下面**（露出来的只有格子边缘外那一圈）。
            //   ⚠️ 改之前它是 `L_Art`(2) > `bg`(0) —— **正好反的**，点亮时整圈会盖在格子内容上。
            //   🔴 **2026-10-04（A74②）**：它同时靠「格号越大带越高」压过**左邻/上邻**的整棵子树
            //   （原版是后画的整格在上）—— 这是本批改的那一条，判据见本类顶部那段。
            var hl = NineSoft(cell, "OctagonUI_Border_SDF",
                              new PxRect(r.x1 - 31.07f, r.y1 - 41.38f, r.x1 + 329.39f, r.y1 + 385.36f),
                              new Vector4(52f, 52f, 52f, 52f), "Collectable Highlight", CellQ(LC_Ring),
                              new Color(1f, 0.545f, 0f, 1f), false,
                              new Vector4(52f / 0.94f, 52f / 0.94f, 52f / 0.94f, 52f / 0.94f));
            // 🆕 2026-10-31（`B109_E33` · R15 §1·5 / #5）：原版这一枚挂 `UI Glow SDF Noise` 的
            //   `UI Highlight Alliance trophy`（判据：`Material_-6653266153491287024.json`，引用它的 2 个 Image
            //   的 sprite = 8880629346401627699、`m_PixelsPerUnitMultiplier = 0.94` —— 与本处 `52/0.94` 逐位吻合）。
            MenuFxMaterials.ApplyAll(hl, MenuFxMaterials.GlowSdfAllianceTrophy);
            if (hl != null) hl.SetActive(false);
            // 🔴 **2026-10-25（N9 · 账 76/86/89）**：**选中态**接上 —— 原版 `Select` / `Deselect` 就是
            //   `highlight.SetActive(true/false)`，`AllianceTrophiesView.ToggleSelected` = **先关上一枚、再点亮新那枚**。
            //   我们原来只有「出厂就关」这一档、没有任何状态 ⇒ `IsFeatured` 那一枚永远点不亮。
            RegisterTrophyHighlight(builtIndex, hl);
            if (trophyDef != null && trophyDef.IsFeatured) ToggleSelected(builtIndex);

            // `bg`（格子底板）：`UI_Deck_Selection_Back_simple` 440×656 · 九宫 (197,0,199,0) · Sliced
            //   ⚠️ 无 `ppuMul`（=1）；⚠️ 九宫左右角块 **197+199 = 396 > 格宽 298** ⇒ 按轴等比压扁
            //   （原版 `Image.GetAdjustedBorders` 也是这么退化的，见 `ImageQuad.CreateNineSlice`）。
            //   原版这颗身上是 `EverguildButton trans=0 (None)` ⇒ **没有悬停/按下换图**（不绑 `WindowButton.Bind`）。
            //   🔴 **队列 = `CellQ(LC_Back)`**：它是 `TrophyDisplay` 的**第二颗**子件 ⇒ **压**
            //   `Collectable Highlight`、被 `title`/`Progress` 压（逐条见上面那一组常量），
            //   同时**压过左邻/上邻的整棵子树**、被右邻/下邻的整棵子树压（A74②）。
            NineSoft(cell, "UI_Deck_Selection_Back_simple", r, new Vector4(197f, 0f, 199f, 0f), "bg", CellQ(LC_Back));

            // `BadgeDrawer`（那一枚徽标：Frame + Badge）—— 徽标图的来源在服务器（盟自己的存档）
            var bdr = new PxRect(r.x1 + 33.98f, r.y1 + 6.98f, r.x1 + 264.03f, r.y1 + 237.03f);
            var bd = Node(cell, "BadgeDrawer", bdr);
            // 🆕 **2026-10-25（代理 G · 补 `AlliancesTrophyController.GetTierFrame`）**：
            //   档位框 = `Alliance_Trophies_TIER1..4`（原版 `tierFrames[Math.Max(0, tier-1)]`，
            //   伪码见 `AllianceTrophyArt` 文件头）。有定义表时按**该格奖杯的当前档**取框；
            //   没有定义表（本地默认）⇒ 节点照建、**不画**（= 服务器档位未知，⛔ 不猜一档）。
            //   队列 = `CellQ(LC_Slot)`(2)：在 `bg`(1) 之上、与进度槽同档 —— 两者几何不重叠（徽记 y 6.98..237，
            //   进度槽在格底），同档不冲突（严格兄弟序要 7 号/格，见 `LC_*` 那段说明）。
            // 🔴 **2026-10-25（N9 · 账 10①）**：原版下标是 `Math.Max(0, tier - 1)` ⇒ **tier == 0 也取 TIER1**；
            //   我们原来 `trophyTier > 0` 才画 ⇒ tier 0 一档框都没有（和原版差一档）。
            // 🔴 **2026-10-28（B88-B7 · 顺手修，铁律 14）**：`CellQ(...)` 吐的是**页内偏移**（`CellQueue − (Page.Q+QOff)`），
            //   只对 `NineSoft`/`TextSoft` 那些**会自己加 `Page.Q + QOff`** 的助手成立。这两层原来直接喂给
            //   `MenuDraw.Rect`（那口收**绝对**队列）⇒ 实际队列只有 `5+6i`，**比格子底板（3210+6i）低 3200 号** = 框与徽记
            //   全被 `bg` 压住（画了看不见）。这里补上页带基址。
            if (trophyDef == null || AllianceBadgeArt.DrawTierFrame(bd, bdr, Mathf.Max(1, trophyTier), "Frame",
                                                                  Page.Q + QOff + CellQ(LC_Slot)) == null)
                Node(bd, "Frame", bdr);
            // 🔴 **2026-10-25（N9 · 账 88③ / 8）**：徽记 = 原版 `badgeDrawer.Draw(GetCurrentStatus())`，
            //   `GroupBadge` 那两个字段就是 `CurrentStatus` 吐的 `(trophyId, tierLevel)`。
            // 🔴 **2026-10-28（B88-B7 · 账 88 的最后一枚，判据已齐）**：那张 SO **找到了** ——
            //   16 份 `AllianceBadge` 在 `bundle_cosmeticsso_assets_all`，`uniqueId → Sprite` 16/16 已解出
            //   （判据 `B88_R8_安卓包徽章挖掘.md` §二，映射落成 `AllianceBadgeArt`）⇒ 按 `reward` 的 id 取真图。
            //   ⚠️ 旧注释说「判据空 / 拿 id 当图名试一次」**已作废**（`AM_Forge_Badge` 这种 id 从来不是图名）。
            //   ⚠️ 无定义表（本地默认）⇒ 不知道该画哪一枚，**只建结构**（⛔ 不拿默认徽章冒充这一格的奖励）。
            if (trophyDef == null)
                Node(bd, "Badge", bdr);
            else if (AllianceBadgeArt.Draw(bd, bdr, trophyDef.RewardBadgeId, "Badge",
                                           Page.Q + QOff + CellQ(LC_Slot) + 1) == null)
            {
                Node(bd, "Badge", bdr); WarnNoBadgeArtOnce(trophyDef.RewardBadgeId);
            }

            // `title`（奖杯名）—— 原版 `Center/Middle` · 字号 38 auto[12,38] · 折行 1（普查 `:364`）
            //   🔴 队列 = `CellQ(LC_Text)` —— **这一处是「近似」，如实记着**：原版 `title` 是 `TrophyDisplay`
            //   的**第四颗**子件、`Progress` 是第五颗 ⇒ 原版**进度条整叠压在 `title` 上面**；要严格照兄弟序排
            //   还差**一个号**（严格版要 7 号/格，而带子只有 90 号、格数上限 15 ⇒ `7×15 = 105` 装不下）。
            //   两者**不重叠**（`title` 底边 = 格 +277.83 < 进度条顶边 = 格 +282.90）⇒ **画面上分不出来**；
            //   这里按「字压一切」摆，与 `bg` 的那层关系（字在底板之上，两者确实重叠）是对的 ——
            //   而且万一将来两者真重叠了，「字在上」也不会让字被压掉。
            //   ⛔ 真要做严格版：先给这一带扩容到 7 号/格（`QCellStride` 与 `QCellMax` 一起改），
            //    **别**借用旁边的号（FX-1 那条告诫原样成立）。
            TextSoft(cell, new PxRect(r.x1 + 23.94f, r.y1 + 237.03f, r.x1 + 273.00f, r.y1 + 277.83f),
                     TrophyTitleOf(trophyDef), Color.white, "title", 38f, CellQ(LC_Text), 12f, false);

            // `Progress` > `ProgressBar`（原版是 `Slider` + `ProgressBar` 组件；出厂 `value` = 0）
            var prog = Node(cell, "Progress",
                            new PxRect(r.x1 + 25.00f, r.y1 + 299.07f, r.x1 + 273.00f, r.y1 + 324.54f));
            var bar = Node(prog, "ProgressBar",
                           new PxRect(r.x1 + 23.75f, r.y1 + 282.90f, r.x1 + 273.00f, r.y1 + 330.46f));
            // 🔴 **2026-10-25（N9 · 账 88②）**：`dontShowProgress` 为真、或**已满档** ⇒ **整条进度条关掉**
            //   （原版 `AllianceTrophiesView.Draw` 里那是两支早退、节点根本不建；我们建好后 `SetActive(false)`
            //   —— 可观测等价：一整棵不渲染，也不会残留命中区）。
            if (!ShowTrophyProgress(trophyDef, trophyState, trophyTier)) prog.gameObject.SetActive(false);

            // `Background`（槽底）：`40k_campaign_bar_bg` 42×18 · 九宫 (20,0,20,0) · ppuMul 0.9
            //   🔴 队列 = `CellQ(LC_Slot)`：`ProgressBar` 的**第一颗**子件 ⇒ 压 `bg`、被 `Outline`/`counter` 压。
            var bgq = NineSoft(bar, "40k_campaign_bar_bg",
                               new PxRect(r.x1 + 23.75f, r.y1 + 292.42f, r.x1 + 273.00f, r.y1 + 320.95f),
                               new Vector4(20f, 0f, 20f, 0f), "Background", CellQ(LC_Slot),
                               new Color(0.299f, 0.289f, 0.689f, 1f), true,
                               new Vector4(20f / 0.9f, 0f, 20f / 0.9f, 0f));
            var bgT = bgq != null ? bgq.transform : bar;      // 取不到图时退回挂在 `ProgressBar` 上（不静默丢节点）

            // `Fill Area` > `Fill`（原版出厂宽 **0** —— `Slider.value` 系列化就是 0）
            //   > `end`（端帽：`40k_campaign_bar_end` 22×18 · Simple · preserveAspect · 染色 α **0.698**）
            //
            // 🔴 **2026-10-25（E4 · 账 88④）：填充宽度画出来了**。判据逐句现读
            //   `ProgressBar__SetProgress.c`（`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ProgressBar.cs:25-58`）：
            //     `slider.wholeNumbers = useWholeNumbers` → `slider.maxValue = maxValue` → `slider.value = value`
            //     （Unity `Slider` 自己把 `value` 夹在 `[minValue=0, maxValue]`）⇒ **填充比例 =
            //     `Clamp01(value / maxValue)`**（这里**没有**按里程碑等分那套 —— 那是计分条 `AllianceScoreBar` 的）。
            //   `value / maxValue` 的取法 = `AllianceTrophyEntry__Initialize.c:136-190`：
            //     · `target = GetTargetMilestone()`；`target == 0` ⇒ **`value = 1, maxValue = 1`**（那一支）；
            //     · 否则 `value = save.groupScore`, `maxValue = target`。
            //   `end` 的钉法 = prefab 实读（`RectTransform_-1932795137986862941.json`）：
            //     `anchorMin = anchorMax = (1, 0.5)` · `pivot = (1, 0.5)` · `anchoredPos = (5.7, -1)` ·
            //     `sizeDelta = 29.4369 × 31.8572` ⇒ 它钉在 **`Fill` 的右边**（= 填充头），
            //     ⇒ 填充宽度一变，端帽**跟着走**（改前我们把它写死在槽左边 = 零宽那一档的巧合位置）。
            var fa = Node(bgT, "Fill Area",
                          new PxRect(r.x1 + 23.75f, r.y1 + 294.84f, r.x1 + 273.00f, r.y1 + 318.53f));
            float fillT01 = TrophyFillFraction(trophyDef, trophyState);
            float fillL = r.x1 + 23.75f, fillFullR = r.x1 + 273.00f;
            float fillHead = fillL + (fillFullR - fillL) * fillT01;      // 填充头 = `Fill` 的右边缘
            var fillR = new PxRect(fillL, r.y1 + 294.84f, fillHead, r.y1 + 318.53f);
            var fillGo = NineSoft(fa, "40k_campaign_bar_fill", fillR,
                                  new Vector4(10f, 0f, 10f, 0f), "Fill", CellQ(LC_Fill),
                                  new Color(1f, 0.509f, 0f, 1f), true,
                                  new Vector4(10f / 0.9f, 0f, 10f / 0.9f, 0f));
            // 🔴 **零宽那一支**：`MenuDraw.ClipRect:75`（有裁切时）对 `W ≤ 0.01` 的矩形判「不建」
            //   ⇒ `NineSoft` 会返回 null。**但节点必须在**（原版树里 `Fill` 就是这一层、`end` 挂在它下面）
            //   ⇒ 退回一个**只占位、不画图**的节点（`Fill` 的**零宽**是原版出厂的**真值**，不是我们省的）。
            //   ⚠️ **队列**：零宽时它没有 quad ⇒ 取哪一档都看不出来；有宽度时它必须**单独一号**
            //   （`LC_Fill`，位置在 `LC_Slot` 与 `LC_End` 之间 = 原版兄弟序 `槽底 < Fill < end`）。
            if (fillGo == null) fillGo = Node(fa, "Fill", fillR).gameObject;
            var fillT = fillGo.transform;
            // `end` 的队列 = `CellQ(LC_End)`：它在 `Fill` 里 ⇒ 压 `Fill`、被 `Outline` 压（原版兄弟序）。
            //   x 区间照 prefab 的锚/轴推：右边界 = 填充头 + 5.7、宽 29.4369 ⇒ 左 = 填充头 − 23.7369。
            //   ⚠️ 填充为 0 时填充头 = 槽左（`r.x1+23.75`）⇒ 左 = `r.x1+0.01`、右 = `r.x1+29.45`
            //      —— 与改前那两个字面值**逐位相同**（零宽这一档没有行为变化）。
            RectSoft(fillT, "40k_campaign_bar_end",
                     new PxRect(fillHead - 23.7369f, r.y1 + 291.75f, fillHead + 5.70f, r.y1 + 323.61f),
                     "end", CellQ(LC_End), new Color(1f, 1f, 1f, 0.698f), true);

            // `Outline`（那一圈描边）：`40k_campaign_bar_outline` 46×22 · 九宫 (20,0,20,0) · ppuMul 0.9
            //   🔴 队列 = `CellQ(LC_Frame)`：`ProgressBar` 的**第二颗**子件 ⇒ **压** `Background` 整棵子树
            //   （含 `Fill>end`，两者重叠 ≈ 5.7px）。改之前它是 `L_Panel`(0) < `end` 的 `L_Art`(2) —— **反的**。
            NineSoft(bar, "40k_campaign_bar_outline",
                     new PxRect(r.x1 + 23.75f, r.y1 + 292.42f, r.x1 + 273.00f, r.y1 + 320.95f),
                     new Vector4(20f, 0f, 20f, 0f), "Outline", CellQ(LC_Frame),
                     new Color(1f, 0.841f, 0f, 1f), true,
                     new Vector4(20f / 0.9f, 0f, 20f / 0.9f, 0f));

            // `counter`（`100/200` 那一串）—— ⚠️ 它挂在 **`ProgressBar`** 下（普查 `:372` 的缩进是 11 级、
            //   与 `Background`/`Outline` 同层）；A30 那版借挂在 `Progress` 上了，本批订正。
            //   原版 `Center/Middle` · 字号 26.95 auto[12,35] · 折行 1。
            //   🔴 队列 = `CellQ(LC_Text)`：`ProgressBar` 的**第三颗**子件 ⇒ 连 `Outline` 也压在它下面。
            TextSoft(bar, new PxRect(r.x1 + 37.59f, r.y1 + 294.87f, r.x1 + 261.61f, r.y1 + 320.43f),
                     TrophyCounterOf(trophyDef, trophyState, trophyTier), Color.white, "counter", 26.95f, CellQ(LC_Text), 12f, false);

            // 「点格子开 `trophyInfoPopup`」那条命中路（原版 `AllianceTrophyEntry.backgroundButton` →
            //   `HandleClick` 发 `OnClick` → `AllianceTrophiesView.HandleTrophyClick` →
            //   `WindowsManager.OpenWindow(trophyInfoPopup, 那一枚奖杯)`；
            //   反编译 `AllianceTrophiesView__HandleTrophyClick.c` / `AllianceTrophyEntry__Initialize.c`）。
            //   🆕 **2026-10-04（A70）：那个弹窗建出来了** —— `Shell/TrophyInfoPopup.cs`（照原版 prefab
            //   `Alliance Trophy Info Popup` 逐节点搭的），这里**真的开它**（不再只出声）。
            //   ⚠️ 奖杯数据仍在服务器（`AllianceTrophy` 由 `AlliancesTrophyController` 从远端配置建）
            //   ⇒ 弹窗开出来是**零值态**（名字/描述/进度留空、徽标不画），它在 `Open()` 里如实出声。
            //   ⚠️ 本地奖杯数恒 0 ⇒ 一格都不建 ⇒ **这条命中路本地走不到**（文件头 ①）；
            //   队列号 = `L_Hit`（页带，**没进格子带** —— 透明命中区只吃点击优先级，见本类顶部那段）。
            Hit(cell, "Hit", r, L_Hit, () => OpenTrophyPopup(trophyDef, trophyState, trophyTier));
        }

        /// <summary>点奖杯格 → 开 `TrophyInfoPopup`（原版 `AllianceTrophiesView.HandleTrophyClick`：
        /// `WindowsManager.OpenWindow(trophyInfoPopup, 那一枚奖杯)`）。
        /// 🔴 **2026-10-25（E4 · 账 74）**：原来这里调的是 **无参** `TrophyInfoPopup.Open(wm)` ⇒ 弹窗恒为零值态
        /// （名字/描述/进度/徽标全空，即使 `AllianceTrophyModel` 里有那份定义也传不进去）。
        /// 原版那一下传的是**那一枚 `AllianceTrophy` 实例**，弹窗里 `TrophyInfoPopup` 从它读
        /// `Data.LocalizedName / Data.LocalizedDescription / Save.CurrentValue / GetTargetMilestone() / IsFeatured`
        /// （`TrophyInfoPopup__Open.c`）⇒ 我们照 `TrophyInfoPopup.TrophyView` 那一份逐字段填（同一个语义）。
        /// ⚠️ 本地没有定义表时 `def == null` ⇒ 仍然传 `null`（= 零值态，与改前一致，⛔ 不编数据）。</summary>
        void OpenTrophyPopup(AllianceTrophyDef def, AllianceTrophyState st, int tier)
        {
            Say("点奖杯那一格：原版 `AllianceTrophyEntry.backgroundButton` → `HandleClick` → "
              + "`AllianceTrophiesView.HandleTrophyClick` → `WindowsManager.OpenWindow(trophyInfoPopup, 那一枚奖杯)`。");
            var wm = Win != null && Win.Manager != null ? Win.Manager : WindowsManager.Instance;
            if (wm == null)
            {
                Debug.LogWarning("[Social] 没有 `WindowsManager` ⇒ `TrophyInfoPopup` 开不了"
                               + "（先走 `WindowsManager.EnsureHost()`）。");
                return;
            }
            if (def == null) { TrophyInfoPopup.Open(wm); return; }     // 无定义表 ⇒ 零值态（同改前）
            TrophyInfoPopup.Open(wm, BuildTrophyView(def, st, tier));
        }

        /// <summary>点一格奖杯时交给 `TrophyInfoPopup.Open` 的那份视图数据（原版 `TrophyInfoPopup.Open` 从 `AllianceTrophy` 读数的那几格）。
        /// 🆕 会话453（N-08b）抽成公开纯函数：`Editor/SocialAlliance_Assert` 的 R 段据此直接断「占位奖杯的展示描述带离线占位声明、
        /// 官方 Default_Trophy 不带」，不用起窗口也能验。
        /// <para>占位奖杯的描述 = 借 `Default_Trophy` 的官方词条正文 **+ `OfflinePlaceholderNotice`（🔶 自拟边界说明）**；
        /// 只改弹窗展示，不改 `def.DescTerm` 模型字段（仍对齐假服务器投影）。</para></summary>
        public static TrophyInfoPopup.TrophyView BuildTrophyView(AllianceTrophyDef def, AllianceTrophyState st, int tier)
        {
            if (def == null) return TrophyInfoPopup.TrophyView.Empty;
            int target = AllianceTrophyModel.TargetMilestone(def, st);
            // 🆕 会话453（N-08b）：13 条离线占位奖杯的描述是**借 Default_Trophy 的官方词条**（官方独立描述查不到）。
            // 详情弹窗在借来的正文后追加一段 🔶 自拟边界说明，明示「离线占位·非官方 / 徽记是占位映射」，不冒充官方定义。
            // 只改传给弹窗的展示文案；`def.DescTerm` 模型字段保持借用词条（对齐假服务器投影），官方 Default_Trophy 不加。
            string descText = string.IsNullOrEmpty(def.DescTerm) ? "" : Loc.T(def.DescTerm);
            if (def.IsOfflinePlaceholder)
                descText = (descText.Length > 0 ? descText + "\n\n" : "") + AllianceTrophyModel.OfflinePlaceholderNotice;
            return new TrophyInfoPopup.TrophyView
            {
                Name = TrophyTitleOf(def),
                Description = descText,
                Value = st.GroupScore,
                Max = target == int.MinValue ? 0 : target,
                Featured = def.IsFeatured,
                // 原版：`progressHolder.SetActive(!progressBar.IsFilled && !Data.DontShowProgress)`
                ShowProgress = ShowTrophyProgress(def, st, tier),
            };
        }

        // ============================================================ 软边（`RectMask2D.m_Softness`）
        //
        // 🔴 **为什么这一格单独一条画图路**：`SocialPage.Rect/Nine/Text/Hit` 只转 `Clip`、
        //    **没有软边那个形参**（`SocialPage` / `SocialView` 上也没有 `ClipSoftness` 字段 ——
        //    全壳只有 `MenuWindowBase` 与 `PlayerProfileWindow` 那两处自己声明了）。
        //    而**社交这四处滚动里只有这一格**的原版 `m_Softness ≠ (0,0)`（`_tmp_view/q1_rm2d.txt:45`；
        //    `Open Alliances>Viewport` / `Friends Container/Viewport` 都是 `(0,0)`）。
        //    ⚠️ 队列档与取图仍走宿主（`Page.Q + QOff` / `Page.ArtOf`），与那几路**同一口径**。
        //    🔴 **2026-10-13（A435 阶段 2 · 丙）**：软边**已经迁到 `Scroll Rect` 那颗 `ViewportClip` 上**
        //    （见 `BuildTrophy` 里 `ViewportClip.Hang(…)` 那一段）⇒ 下面三条软边助手
        //    **不再自己转 `clip`/`clipSoftness`**，一律传 `null` 让 `MenuDraw.*` 沿父链解析到那颗节点。
        //    ⛔ `TrophyClipSoftness` **留着**（它是节点的取值来源，也是回落那一档的带宽）—— 别删。

        /// <summary>原版 `TrophiesWindow>Scroll Rect` 那个 `RectMask2D` 的 `m_Softness`
        /// （**画布像素**：`x` 管左右两条边、`y` 管上下两条边 ⇒ `(0,50)` = 上下各 50px 渐隐）。
        /// 🔴 **类型是 `Vector2Int`**：它现在**同时**是那颗 `ViewportClip` 节点的 `softness`
        /// （`ViewportClip.softness` 照原版 `RectMask2D.m_Softness` 就是 `Vector2Int`）——
        /// ⛔ 别再加一份「节点专用」的副本（两处写同一个值 = 迟早不一致）。</summary>
        static readonly Vector2Int TrophyClipSoftness = new Vector2Int(0, 50);

        /// <summary>🔴 **2026-10-13（A435 阶段 2 · 丙）：`_trophyClip` 字段已删。**
        /// 它原来是「这一格画内容时的裁切边界」—— 现在那份状态长在 `Scroll Rect` 那颗
        /// `ViewportClip` 上（见 `BuildTrophy` 里 `ViewportClip.Hang(…)` 那一段），
        /// 上面三条助手一律传 `null` 让 `MenuDraw.*` 沿父链解析。</summary>

        /// <summary>九宫格 + 软边（`SocialView.Nine` 的软边版）。
        /// 🆕 2026-10-04（A55③）：补 `borderOutPx` —— 原版那几件的 `m_PixelsPerUnitMultiplier`
        /// 会**缩放画出来的角块**（角块 = `m_Border ÷ ppuMul`，见 `MenuDraw.Nine` 的同名形参注释）。
        /// 奖杯格这一族里三张带 ppuMul 的：`OctagonUI Border SDF` 52 ÷ **0.94** = 55.319 ·
        /// `40k_campaign_bar_bg` / `_outline` 20 ÷ **0.9** = 22.222 · `40k_campaign_bar_fill` 10 ÷ **0.9** = 11.111
        /// （普查 `:359,367,369,371` 的 `ppuMul=` 那一列）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：`clip`/`clipSoftness` **不再自己传** —— 传 `null`
        /// 让 `MenuDraw.Nine` 沿父链解析到 `Scroll Rect` 那颗 `ViewportClip`（框与 `(0,50)` 软边都在它身上）。</summary>
        GameObject NineSoft(Transform parent, string art, PxRect r, Vector4 border, string name, int qOff,
                            Color? tint = null, bool fillCenter = true, Vector4? borderOutPx = null)
        {
            var tex = Page.ArtOf(art);              // 取不到会记进宿主窗的 `MissingArt`（自检会红）
            if (tex == null) return null;
            return MenuDraw.Nine(parent, tex, r, border, tex.width, tex.height, Page.Q + QOff + qOff,
                                 tint, fillCenter, name, borderOutPx: borderOutPx);
        }

        /// <summary>一张图 + 软边（`SocialView.Rect` 的软边版，`NineSoft` 的同族）。
        /// `art == null` 不给（这一族全是**有图的**件；纯色件走 `SocialView.Rect` + `CardArt.Solid()`）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：同 `NineSoft` —— 裁切状态走父链上的节点。</summary>
        ImageQuad RectSoft(Transform parent, string art, PxRect r, string name, int qOff,
                           Color? tint = null, bool keepAspect = false)
        {
            var tex = Page.ArtOf(art);
            if (tex == null) return null;
            return MenuDraw.Rect(parent, tex, r, name, Page.Q + QOff + qOff, tint, keepAspect);
        }

        /// <summary>一段字 + 软边（`SocialView.Text` 的软边版）。
        /// ⚠️ 顺序与 `MenuWindowBase.Text` 一致：**先定字号、再裁**（`SetText`/`SetGlyphHeight` 会把
        /// mesh 重算回去 ⇒ 裁早了等于没裁）。
        /// 🔴 2026-10-04（A30）：`alignLeft` 也与 `SocialView.Text` **同义** —— 奖杯那格的 `counter`
        /// 原版是 **`Center/Middle`**（普查 `:372`）⇒ 传 `false`（此前那一行借用 `Text(...)` 的缺省
        /// `alignLeft: true`，**把居中的数按左对齐画了** —— 顺带订正）。
        /// 🔴 **2026-10-13（A403①）：`autoMinPx` / `alignLeft` 的缺省值【已删 · 两个形参都必填】**
        /// —— 与 A323（`SocialPage.Text` / `SocialView.Text` / `ProfilePage.Text`）**同一套口径**：
        /// 缺省值**不是原版概念**（原版只有**逐个节点**的真值）⇒ 去掉它才能**倒逼逐处现读**。
        /// · **`alignLeft` 那一个原本就是【死的】**：本口**只有两个调用点**（本文件 `BuildTrophyCell` 里
        ///   `title` 与 `counter` 各一处，现读 `本文件` / `本文件`），**两处都显式传了 `alignLeft: false`**
        ///   ⇒ 删它**零行为变化**（判据 = `grep -n "TextSoft(" Shell/AllianceMemberTab.cs` ⇒ 只有那两处）。
        /// · **`autoMinPx` 是被 C# 一起拽下来的**：`CS1737`（必填形参不许排在可选形参后面）⇒ 要删
        ///   `alignLeft` 的缺省就得连它前面那个一起定。**同样是零行为变化** —— 那两个调用点今天
        ///   也都显式传了 `12f`。</summary>
        Label TextSoft(Transform parent, PxRect r, string text, Color color, string name, float fontPx, int qOff,
                       float autoMinPx, bool alignLeft)
        {
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：两处都改走**节点态**那一版 ——
            //   ① 求交：`ClipRect`（纯矩形函数，手上没有 `Transform`）换成 `ClipRectAbove`；
            //   ② `ClipText` 收的必须是**调用方原样那一份**（这里 = `null`），它内部自己解析
            //      （节点挪了/后挂都跟得上，A484）。⛔ 别把解析后的框传进去（那会存成快照）。
            if (!MenuDraw.ClipRectAbove(parent, r, null, out _)) return null;
            var lb = MenuDraw.TextBox(parent, r, text, color, name, fontPx, autoMinPx, Page.Q + QOff + qOff);
            if (lb != null && alignLeft) MenuDraw.AlignLeft(lb, r);
            if (lb != null) MenuDraw.ClipText(lb, null, Vector2.zero);
            return lb;
        }

        // ---------------------------------------------------------- 联盟聊天预览（属于**这一支**）

        /// <summary>`ChatPreview`（`1479.80,109.80→1879.80,169.80`）—— ⚠️ **它是联盟这一支的孩子、
        /// 不属于好友页**（§B·10）。两条消息行是 `ChatPreviewMessage`；底下那颗钮开的是 `ChatPanel`。</summary>
        void BuildChatPreview()
        {
            var cp = Node(Root, "ChatPreview", ChatPreviewR);
            _chatPreview = cp;
            var box = Node(cp, "Container", new PxRect(1479.50f, 109.80f, 1851.80f, 169.80f));
            Nine(box, "Closed-Chat_background", new PxRect(1479.50f, 109.80f, 1851.80f, 169.80f),
                 Vector4.zero, "Image", L_Panel);
            _previewRow1 = MsgRow(box, new PxRect(1494.50f, 112.80f, 1851.80f, 139.80f), "Message Preview");
            _previewRow2 = MsgRow(box, new PxRect(1494.50f, 139.80f, 1851.80f, 166.80f), "Message Preview (1)");
            var btn = Node(cp, "Button", new PxRect(1851.80f, 109.80f, 1879.80f, 169.80f));
            Rect(btn, "40k_alliances_icon_chat", new PxRect(1851.80f, 109.80f, 1879.80f, 169.80f),
                 "Icon", L_Art, null, true);
            Hit(btn, "Hit", new PxRect(1851.80f, 109.80f, 1879.80f, 169.80f), L_Hit, () =>
            {
                Say("`ChatPreview` 那颗钮：原版开**聊天窗**（`ChatPreview.OpenChat` → `WindowsManager`）。");
                // 🔴 聊天窗本身已建（`Shell/ChatPanelWindow.cs`）⇒ 这里**真的开它**，不是只出声。
                if (Win != null) Win.OpenChat();
            });
            // 🆕 **2026-10-17（`A1640`）**：语义与主菜单那块**逐条相同**（判据 → `A1639` 那五条反编译，
            //   见 `Shell/MainMenuRuntime.BuildChatPreview` 末尾那一大段）——「**有消息才画、读了就收**」，
            //   而本仓**没有聊天数据源** ⇒「没有消息」恒真 ⇒ 它**出厂就不该出现**。
            //   ⛔ **别在别处再写一句 `SetActive`**：显隐只走下面那个口（两处写同一条规则 = 迟早不一致）。
            SetChatPreviewVisible(false);
        }

        /// <summary>`ChatPreview`（联盟页那一块 `1479.80,109.80→1879.80,169.80`）—— 只用来做显隐（`A1640`）。
        /// <para>⚠️ 它是**联盟这一支自己的孩子**（与主菜单那块是两个不同 prefab 实例）⇒ 各自一个开关，
        /// ⛔ 别拿主菜单那个 `SetChatPreviewVisible` 去关它（那是另一个对象）。</para></summary>
        Transform _chatPreview;

        /// <summary>联盟页 `ChatPreview` 的**唯一显隐口**（本仓 `ChatPreview.Show()` 的等效物）。
        /// 出厂**关**（判据同 `A1639`：没有消息源 ⇒ 永远不该出现）。</summary>
        public void SetChatPreviewVisible(bool on)
        {
            if (_chatPreview == null) return;
            if (_chatPreview.gameObject.activeSelf != on) _chatPreview.gameObject.SetActive(on);
        }

        /// <summary>那块「聊天预览」现在**看得见没有**（自检用）。⚠️ 判据只能是 `activeSelf`
        /// （`Find` / `GetComponentsInChildren(true)` **含 inactive**，拿它们断会假绿）。</summary>
        public bool ChatPreviewVisible { get { return _chatPreview != null && _chatPreview.gameObject.activeSelf; } }

        Label MsgRow(Transform parent, PxRect r, string name)
        {
            var row = Node(parent, name, r);
            // 原版两条预览的文案是富文本（`<color=#00FF20>Player Name:</color> Message`），字号 23
            return Text(row, r, "<color=#00FF20>Player Name:</color> Message", Color.white, "text", 23f, L_Text, 0f,
                 wrap: false, alignLeft: true);                                 // A319 #4（原版 `Left`(1)）· 原版 `折行=0`（判据见 `Toggle` 那段）
        }

        // ============================================================ 奖杯格的选中态（2026-10-25 · N9 · 账 76/86/89）
        // 🔴 新增成员**追加在类尾**（2026-10-25 纪律）：本文件被账按行号引用得多，别插进已有成员之间。

        readonly System.Collections.Generic.List<GameObject> _trophyHl = new System.Collections.Generic.List<GameObject>();
        int _trophySel = -1;

        /// <summary>重建奖杯格之前清一次（否则旧格的描边残留在表里 ⇒ `Select` 会去点亮一个已销毁的节点）。</summary>
        void ResetTrophyHighlights() { _trophyHl.Clear(); _trophySel = -1; }

        /// <summary>登记某一格的描边（`builtIndex` = 建出来的第几格，与 `BuildTrophyCell` 同一个号）。</summary>
        void RegisterTrophyHighlight(int builtIndex, GameObject hl)
        {
            while (_trophyHl.Count <= builtIndex) _trophyHl.Add(null);
            _trophyHl[builtIndex] = hl;
        }

        /// <summary>= 原版 `AllianceTrophyEntry.Select`：`highlight.SetActive(true)`。</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= _trophyHl.Count) return;
            var hl = _trophyHl[index];
            if (hl == null) return;
            hl.SetActive(true);
            _trophySel = index;
        }

        /// <summary>= 原版 `AllianceTrophyEntry.Desselect`：`highlight.SetActive(false)`。</summary>
        public void Desselect()
        {
            if (_trophySel >= 0 && _trophySel < _trophyHl.Count && _trophyHl[_trophySel] != null)
                _trophyHl[_trophySel].SetActive(false);
            _trophySel = -1;
        }

        /// <summary>= 原版 `AllianceTrophiesView.ToggleSelected(entry)`：**先关上一枚、再点亮这一枚**
        /// （判据 `AllianceTrophiesView__ToggleSelected.c`）。</summary>
        public void ToggleSelected(int index)
        {
            Desselect();
            Select(index);
        }

        /// <summary>当前点亮的是第几格（-1 = 一枚都没亮；自检读口）。</summary>
        public int SelectedTrophy { get { return _trophySel; } }

        /// <summary>`CurrentActiveBadge Count` 那一行（「N Trophies Achieved!」）。
        /// 🔴 **2026-10-25（E4 · 账 73③）就地订正（铁律 5）**：N9 那一版写的是
        /// 「原版那两句是 I2 **复数词条**（`Trophies/Count` 与 `…/Count/Singular`），**本地没有 value**
        /// ⇒ 用 prefab 出厂串的字面形状拼」—— **「本地没有 value」不成立**：官方本地化表（`K07` 并入的那份）
        /// 里这两条**都在**：`SocialMenu/Alliances/Trophies/Count` = `You have achieved {0} trophies!` /
        /// `你已经获得了{0}个奖杯！`；`…/Count/Singular` = `You have achieved 1 trophy!` / `你获得了1个战利品！`。
        /// ⇒ 现在走 `Loc.T`（判据 = 原版 `AllianceTrophiesView.cs:267-277`：`count != 1` 取 `Count` 并
        /// `string.Format(count)`、`count == 1` 取 `Count/Singular`（那一支**不带参数**））。
        /// 达成数（🆕 会话451 订正）= 有定义表用 `AllianceTrophyModel.AchievedVisibleCount`（可见定义里 `CurrentTier &gt; 0` 的枚数，
        /// 原版 `AllianceTrophiesView.Draw` 的 `allianceTrophy2 += currentTier &gt; 0`）；没有定义表则 `SocialData.AllianceTrophies`。
        /// ⚠️ 旧写法用 `VisibleCountOrMinusOne`（可见定义数 = 网格格数）：只装 1 条默认奖杯时两者恰好同为 1；会话451 装上 13 条离线占位后
        /// 14 格可见但只有 Default 已达成 ⇒ 页头仍须是官方单数词条 `You have achieved 1 trophy!`，不能变成 14。</summary>
        static string TrophyCountText()
        {
            int n = AllianceTrophyModel.AchievedVisibleCount;
            if (n < 0) n = SocialData.AllianceTrophies;
            if (n == 1) return Loc.T("SocialMenu/Alliances/Trophies/Count/Singular");
            return string.Format(Loc.T("SocialMenu/Alliances/Trophies/Count"), n);
        }

        /// <summary>`CurrentActiveBadge Name` 那一行（原版 `selectedBadgeText`）。
        /// 判据 = 原版 `AllianceTrophiesView.Draw`（`AllianceTrophiesView.cs:236-256`）：
        /// 只有**存在 featured 那一枚奖杯**时才
        /// `selectedBadgeText.text = string.Format(Loc("SocialMenu/Alliances/Trophies/CurrentFeatured"), 那一枚的名字)`；
        /// **没有 featured 那一支什么都不做** ⇒ 保留 prefab 出厂样例串 `Featured: Trophy Name`（本文件那个字面量）。
        /// 🔴 **2026-10-25（E4 · 账 73③）**：原来这一格**恒**为 prefab 样例串（N9 只做了 Count 那一行）。
        /// ⚠️ 那条词条在官方表里**有值**（`Displayed Trophy: {0}` / `展示的战利品：{0}`）⇒ 走 `Loc.T`。</summary>
        static string FeaturedTrophyText()
        {
            var def = FeaturedTrophyDef();
            if (def == null) return "Featured: Trophy Name";     // 原版无 featured ⇒ 不动（prefab 出厂串）
            return string.Format(Loc.T("SocialMenu/Alliances/Trophies/CurrentFeatured"), TrophyTitleOf(def));
        }

        /// <summary>当前 featured 的那一枚（原版 `AllianceTrophiesView.Draw` 里那个 `allianceTrophy`）。
        /// 本地：`AllianceTrophyModel.Defs` 里 `IsFeatured` 且**可见**的第一枚；没有 ⇒ null。
        /// ✅ **2026-10-28（B88-B7 · 账 73③）**：那个大徽标的**两层都画了**（档位框 `Alliance_Trophies_TIER1..4`
        /// ＋ 徽记 `featuredTrophy.reward` 那张图）—— id→图 见 `AllianceBadgeArt`（旧注「本地无映射」已作废）。</summary>
        static AllianceTrophyDef FeaturedTrophyDef()
        {
            var defs = AllianceTrophyModel.Defs;
            if (defs == null) return null;
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                if (d != null && d.IsFeatured && AllianceTrophyModel.IsVisible(d, AllianceTrophyModel.StateOf(d)))
                    return d;
            }
            return null;
        }

        // ---- 一格奖杯的三件数据（账 8 / 88）----
        /// <summary>奖杯名：原版 `AllianceTrophyData.title` 是 **LocalizedLabel ⇒ 词条 key**
        /// （`AllianceTrophyEntry.Initialize` 里 `trophyTitle.text = Data.LocalizedName`）。
        /// 无定义表 / 空 key ⇒ **空串**（原版出厂也是空，⛔ 不编一个名字）。</summary>
        static string TrophyTitleOf(AllianceTrophyDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.TitleTerm)) return "";
            return Loc.T(def.TitleTerm);
        }

        /// <summary>进度条那一格该不该显示：原版 `AllianceTrophyEntry.Initialize` 那一段（逐句现读
        /// `AllianceTrophyEntry.cs:127-190`）是三条**并列**的早退，任一条成立 ⇒ `progress.gameObject.SetActive(false)`：
        /// ① `dontShowProgress` ② **`progress.IsFilled`**（= `value >= maxValue` ⇒ 已满档）
        /// ③ `CurrentTier >= challenge.rewards.Length`（档数超过里程碑条数）。
        /// 无定义表 ⇒ **显示**（出厂 `0/0` 就是原版的出厂态）。
        /// 🔴 **2026-10-25（E4 · 账 88）补上第 ② 条** —— 原来只有 ①③，满档时进度条还挂在那儿（原版已关）。</summary>
        static bool ShowTrophyProgress(AllianceTrophyDef def, AllianceTrophyState st, int tier)
        {
            if (def == null) return true;
            if (def.DontShowProgress) return false;              // ①
            int target = AllianceTrophyModel.TargetMilestone(def, st);
            if (target == 0) return false;                       // ② `target == 0` ⇒ value=maxValue=1 ⇒ IsFilled
            if (target != int.MinValue && st.GroupScore >= target) return false;   // ② 已满档
            int len = def.MilestoneTargets != null ? def.MilestoneTargets.Length : 0;
            return !(len > 0 && tier >= len);                    // ③
        }

        /// <summary>进度填充比例（0..1）= 原版 `Slider` 的 `Clamp01(value / maxValue)`，
        /// 其中 `(value, maxValue)` 照 `AllianceTrophyEntry.Initialize` 取：
        /// `target = GetTargetMilestone()`；`target == 0` ⇒ `(1, 1)`；否则 `(save.groupScore, target)`。
        /// 无定义表 / 无里程碑（`int.MinValue`）⇒ **0**（原版那一支 `Enumerable.Last(empty)` 会抛，本地没有等价态
        /// ⇒ 按出厂零宽处理，⛔ 不编一个比例出来）。
        /// ⚠️ 与计分条（`AllianceScoreBar`）的 `InterpolateMilestones` **不是同一套**：那一条是**按档等分**，
        /// 这一条就是**段内线性**（`ProgressBar.SetProgress` 只写 `slider.value/maxValue`，没有分段逻辑）。</summary>
        static float TrophyFillFraction(AllianceTrophyDef def, AllianceTrophyState st)
        {
            if (def == null) return 0f;
            int target = AllianceTrophyModel.TargetMilestone(def, st);
            if (target == int.MinValue) return 0f;
            int value, maxValue;
            if (target == 0) { value = 1; maxValue = 1; }
            else { value = Mathf.Max(0, st.GroupScore); maxValue = target; }
            if (maxValue <= 0) return 0f;
            return Mathf.Clamp01(value / (float)maxValue);
        }

        /// <summary>`counter` 那串 `{groupScore}/{target}`（原版 `AllianceTrophyEntry.Initialize` 里
        /// `progress.SetProgress(groupScore, target, "{0}/{1}")` 的文字那一半）。
        /// 没有目标里程碑（`int.MinValue`）⇒ 空串。</summary>
        static string TrophyCounterOf(AllianceTrophyDef def, AllianceTrophyState st, int tier)
        {
            if (def == null) return "0/0";
            int target = AllianceTrophyModel.TargetMilestone(def, st);
            if (target == int.MinValue) return "";
            return st.GroupScore + "/" + target;
        }

        static readonly System.Collections.Generic.HashSet<string> _noBadgeWarned =
            new System.Collections.Generic.HashSet<string>();
        /// <summary>徽记图取不到就**出声一次**（每个 id 只报一次，免得一屏 15 格刷 15 行）。</summary>
        static void WarnNoBadgeArtOnce(string id)
        {
            string key = id ?? "";
            if (!_noBadgeWarned.Add(key)) return;
            // 🔴 2026-10-28（B88-B7）：原文说「本地没有 SO、没有 id→图 映射 ⇒ 判据空」—— **已作废**
            //   （16 份 SO 找到、映射见 `AllianceBadgeArt`）。现在这一句只在**图取不到**时出现。
            Debug.Log("[Alliance] 奖杯徽记图取不到：`" + key + "` ⇒ 这一格**不画徽记**"
                    + "（原版那一枚 = `AllianceTrophyData.reward` 的 `AllianceBadge.badgeImage`；"
                    + "id→图 表见 `AllianceBadgeArt.Entries`，图在 `Resources/Art/ui_menu/Alliance_Trophies_*`）");
        }
    }

    // ==================================================================
    //  `GeneralDetails`（= 原版 `AllianceView`）
    // ==================================================================

    /// <summary>原版 `AllianceView`（节点名 `GeneralDetails`）——原版**两支各一份实例**
    /// （同名不同 pid，§B·5）。🔴 **2026-10-04（A55②）起两份都建**（此前只建了一棵）：
    /// <list type="bullet">
    /// <item>**已入盟支那一棵** = `AllianceMemberVariant>GeneralDetails`（RT `-4327119531760820061`，act **T**）
    /// —— `AllianceMemberTab` 建它（几何取 act T，A29 定的）。</item>
    /// <item>**未入盟支那一棵** = `AllianceNotMemberVariant>GeneralDetails`（RT `-8680982849342087005`，act **F**）
    /// —— `AllianceSearchTab` 建它（几何取 act F，**出厂关着**），由「**点公开列表里某个盟 → 看它的详情**」
    /// 那一态点亮（原版 `AllianceSearchTab.HandleDisplayAlliance`，见 `AlliancesTab.cs` 同名方法）。</item>
    /// </list>
    /// ⚠️ 本段原来写「**一份 builder，建两棵独立的树**」—— 那是**没兑现的说法**（`grep Build(` 只有一处调用，
    /// 2026-10-04 A35③ 审查查出、A29 就地订正；**A55② 把第二棵补上了** —— 那次留的 `r` 形参 / 这次的
    /// `Variant` 形参就是那个口子）。
    /// 🔴 **两份的几何**：**不是纯平移、更不是等比缩放**（左锚件差 **(+1.5, −26.79)**、右锚件 x 差 **−1.0**
    /// —— 因为根的右边界 `1919.00` vs `1920.00`、宽差 2.5）⇒ **逐值各写一套字面值**（`GeoT` / `GeoF`），
    /// ⛔ 别拿一份去推算另一份。</summary>
    public static class AllianceGeneralDetails
    {
        /// <summary>两棵 `GeneralDetails`（同名不同 pid，§B·5）—— `Build` 用哪一套几何 + 哪一套显隐。</summary>
        public enum Variant
        {
            /// <summary>`AllianceMemberVariant>GeneralDetails`（RT `-4327119531760820061`，act **T**）。
            /// `Config fields` 那一行建**两个下拉 + 三个钮**、`extra_info` 不建（普查 `:279-315`）。</summary>
            Member,
            /// <summary>`AllianceNotMemberVariant>GeneralDetails`（RT `-8680982849342087005`，act **F**）。
            /// `Config fields` 那一行**只建 `extra_info`**（那只读摘要）、那五个控件不建（普查 `:186-222`）。</summary>
            Search,
        }

        /// <summary>🆕 **2026-10-12（A392）：两个评级块那一格的空态串 = `'-------'`（7 个连字符）**
        /// —— 原版预制体**自己在那一格里写的就是这个**：
        /// `AllianceMemberVariant>GeneralDetails>Content>{Alliance,Draft} Rating Display>Individual rating value`，
        /// 判据 = `python 工具/menu_dump.py bundle_menus_assets_all "AllianceMemberVariant" --depth 7 --md`
        /// 的「文字（字号/对齐/色）」列两行逐字是 `'-------'`；原始 JSON 实读两份实例
        /// （`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-69344794122919773.json` 与
        /// `…_-7031947786318323549.json`，`len(m_text) = 7` 用 python 逐字节数过）。
        /// <para>**为什么用「资产里的字面串」而不是留空串**（本件改的就是这一点）：与本文件同族已有的两处**同一口径**
        /// —— `extra_info` 的 `English / Private`（`本文件`）与 `members label` 的 `Members: --/20`，
        /// 那两格与这两格的共同点 = **运行期那个值在服务器上、本地没有源**（铁律 11：缺的部分照原版补，
        /// ⛔ 不自己发明、也不留一个原版没有的空白）。**同族先例** = `Shell/RankedTab.cs` 的 `ScoreEmpty`
        /// —— 同一类节点（`AllianceRatingDisplay>Individual rating value`）、同样是「照预制体自己在值那一格写的」；
        /// ⚠️ **那颗是 6 个连字符、本处是 7 个** ⇒ **各取各的，别互相套用**。</para>
        /// <para>🔴 **一处如实标注（读过分编译方法体，⛔ 不是猜）**：原版**运行期**会把这一格**覆盖成数字** ——
        /// `AllianceView__Draw.c:154,185` 两处都调 `AllianceRatingDisplay__Initialize(…, 评级 int, …)`，
        /// 而 `AllianceRatingDisplay__Initialize.c` 里那条路是 `System_Int32__ToString` /
        /// `System_String__Format` 算完就 `set_text`（那颗 = prefab 的 `ratingText`，反编译里是 `*(param_1 + 0x20)`）
        /// ⇒ **在那个状态下破折号画不出来**，
        /// 它只在「预制体出厂态 / 没人赋值」时可见（另证：`d:/2/tools/il2cpp_out/stringliteral.json` 里
        /// **没有** 7 连字符这条字面量 —— 表里有 `-` / `--` / `---` / 10 个 / 21 个，**没有 7 个**
        /// ⇒ 它不是代码产出的串，纯粹是资产字段）。
        /// 我们拿不到那个数字（盟评级在服务器）⇒ 显示**资产自带的空态串**；⛔ **不是**抄同族成员行那两颗的
        /// 示例数字（`member` 那两格原版写的是 `'32'`，那是**数据那一档**的样例，此处本来就只有破折号）。</para></summary>
        public const string RateEmpty = "-------";

        /// <summary>`MemberList>Scroll View` / `Viewport` 的矩形 = **369.67,493.63→1880.67,1080.05**。
        /// 🔴 **出处 = `AllianceMemberVariant>GeneralDetails>MemberList>Scroll View`**（RT `-1553194882346393437`，
        /// 普查 `资料/普查产出_0927/社交_联盟与好友页.md:323`）—— **正是 `AllianceMemberTab` 那一棵该用的那一份**。
        /// 原版 `Scroll View` 是 `Image + ScrollRect h=0 v=1`、`Viewport` 是 `Image + Mask`（`showGraphic=0`）。
        /// 🔴 **`Scroll View` 与 `Viewport` 在这个 prefab 里是同一个矩形**（逐字段相同）⇒ 只留一个常量，
        /// 免得两处各写一遍迟早不一致（CLAUDE.md §三）。滚动区（`MenuScroll.Viewport`）就用它。
        /// ⚠️ **另一棵**（`AllianceNotMemberVariant` 下那份，act F）的视口 = `SearchViewportR`（下面那个），
        /// **不是这个数** —— 两棵各取各的。
        /// ⚠️ **2026-10-04 更正（A35③）**：本段原来把两份实例写反了（说 369.67… 出自
        /// `AllianceNotMemberVariant>GeneralDetails`、把 371.17… 派给 `AllianceMemberVariant`）——
        /// **反了**：`AllianceNotMemberVariant>GeneralDetails>MemberList>Scroll View`
        /// （RT `8161084728224702627`，act F）才是 **371.17,466.85→1882.17,1080.02**（普查 `:230`）。
        /// 两个 `GeneralDetails` 的父链/act 见本文件里 `MemberScroll` 的注释（同处还有一条「几何混了两份」的记账）。</summary>
        public static readonly PxRect MemberViewportR = new PxRect(369.67f, 493.63f, 1880.67f, 1080.05f);

        /// <summary>`AllianceNotMemberVariant>GeneralDetails>MemberList>Scroll View` / `Viewport` 的矩形
        /// = **371.17,466.85→1882.17,1080.02**（🆕 2026-10-04 A55② 补：未入盟支那一棵的视口）。
        /// 出处 = 普查 `社交_联盟与好友页.md:230`（RT `8161084728224702627`，act F 那一棵）——
        /// ⚠️ 与 `MemberViewportR`（act T 的 `369.67,493.63→1880.67,1080.05`）**不是同一个矩形**
        /// （上边差 26.78、左差 1.5、右差 1.5），别混用。</summary>
        public static readonly PxRect SearchViewportR = new PxRect(371.17f, 466.85f, 1882.17f, 1080.02f);

        // ============================================================ 🔴 2026-10-04（A55②）：两套几何
        //
        // 原版两份 `GeneralDetails` 的逐节点真值（**同名不同 pid、数值也不同**）。
        // 判据 = 普查 `资料/普查产出_0927/社交_联盟与好友页.md`：
        //   · **act T 那一份**（`AllianceMemberVariant>GeneralDetails`，RT `-4327119531760820061`）= `:264-348`
        //   · **act F 那一份**（`AllianceNotMemberVariant>GeneralDetails`，RT `-8680982849342087005`）= `:171-240`
        // 每个常量后面的 `:NNN` 就是它那一行的行号（⛔ 不是「自洽的算式」）。
        // 🔴 **两套的差不是常数**：左锚件 **(+1.5, −26.79)**、右锚件 x **−1.0**、底锚件 y **−0.03**
        //    （根：act T `331.17,188.83→1920.00,1080.05` vs act F `332.67,162.04→1919.00,1080.02`）
        //    ⇒ **逐值各写一套**（铁律 5·c：一个值 ≠ 全部情况）。

        /// <summary>一棵 `GeneralDetails` 的整套几何。</summary>
        sealed class Geo
        {
            public PxRect Badge;        // `BadgeDrawer`（`Frame` / `Badge` 与它同矩形）
            public PxRect Name;         // `Alliance name text`
            public float RateX1, RateIconX2, RateX2, RateH;   // 两个评级块共用的横向四值
            public float RateY1, RateY2;                      // 两块各自的 y（高恒 `RateH`）
            public PxRect Cfg;          // `Config fields`（`HorizontalLayoutGroup` 的容器）
            public PxRect? ExtraInfo;   // `Config fields>extra_info`（= 原版 `AllianceView.regionText`；**两棵各一份，运行期都亮**）
            public PxRect Desc;         // `Description input text`
            public PxRect DescText;     // └ `description text`
            public PxRect Divider;      // `Divisor line members`
            public PxRect List;         // `MemberList`
            public PxRect ListLabel;    // └ `members label`
            public PxRect Viewport;     // └ `Scroll View` = `Viewport`（两份**同一个矩形**）
        }

        /// <summary>**act T 那一份**（普查 `:264-348`）—— `AllianceMemberVariant>GeneralDetails`，
        /// 也是 `AllianceMemberTab` 那一棵（A29 定的）。</summary>
        static readonly Geo GeoT = new Geo
        {
            Badge = new PxRect(358.90f, 197.27f, 609.45f, 432.39f),      // :267
            Name = new PxRect(613.38f, 204.27f, 1112.74f, 275.35f),      // :270
            RateX1 = 613.38f, RateIconX2 = 673.38f, RateX2 = 1099.96f, RateH = 80.83f,   // :271-278
            RateY1 = 264.16f, RateY2 = 344.99f,                          // :271 / :275
            Cfg = new PxRect(1080.54f, 209.81f, 1863.35f, 269.81f),      // :279
            // 🔴 **2026-10-28（B89-E22）判据翻案**：原注释「act T 里它是 act F ⇒ 不建」**只说了序列化出厂态**；
            //   原版 `AllianceView.Draw` 里是**无条件** `regionText.gameObject.SetActive(true)`
            //   （`out_cpp2il_dev_ilspy/AllianceView.cs:459-460`），进编辑态才关 ⇒ **运行期在两棵上都亮**。
            //   ⇒ 本格**已建**（矩形 = 普查 `:280`，act T 那一份），另一半（`Editor/MainMenuScene.cs:14480`
            //   那条「不建」断言）同一批改掉了。
            ExtraInfo = new PxRect(1080.54f, 209.81f, 1534.23f, 269.81f), // :280
            Desc = new PxRect(1130.44f, 288.85f, 1879.21f, 482.08f),     // :316
            DescText = new PxRect(1146.32f, 291.64f, 1863.33f, 481.71f), // :319
            Divider = new PxRect(330.67f, 489.85f, 1920.50f, 493.53f),   // :320
            List = new PxRect(369.42f, 446.55f, 1880.92f, 1080.05f),     // :321
            ListLabel = new PxRect(369.42f, 447.01f, 964.25f, 488.44f),  // :322
            Viewport = MemberViewportR,                                  // :323-324
        };

        /// <summary>**act F 那一份**（普查 `:171-240`）—— `AllianceNotMemberVariant>GeneralDetails`，
        /// 原版由 `AllianceSearchTab.HandleDisplayAlliance` 点亮（「看别的盟」那一态）。</summary>
        static readonly Geo GeoF = new Geo
        {
            Badge = new PxRect(360.40f, 170.48f, 610.95f, 405.60f),      // :174
            Name = new PxRect(614.88f, 177.48f, 1114.24f, 248.56f),      // :177
            RateX1 = 614.88f, RateIconX2 = 674.88f, RateX2 = 1101.46f, RateH = 80.83f,   // :178-185
            RateY1 = 237.38f, RateY2 = 318.21f,                          // :178 / :182
            Cfg = new PxRect(1079.54f, 183.02f, 1862.35f, 243.02f),      // :186
            ExtraInfo = new PxRect(1408.66f, 183.02f, 1862.35f, 243.02f), // :187（act F 里它是 **T**）
            Desc = new PxRect(1129.44f, 262.06f, 1878.21f, 455.29f),     // :223
            DescText = new PxRect(1145.32f, 264.85f, 1862.33f, 454.92f), // :226
            Divider = new PxRect(332.17f, 463.06f, 1919.50f, 466.74f),   // :227
            List = new PxRect(370.92f, 419.76f, 1882.42f, 1080.02f),     // :228
            ListLabel = new PxRect(370.92f, 420.23f, 965.75f, 461.65f),  // :229
            Viewport = SearchViewportR,                                  // :230-231
        };

        /// <summary>建一棵 `GeneralDetails`。`variant` 决定**用哪一套几何 + 哪一套显隐**；
        /// `allianceName` 是盟名那一行（已入盟支那棵传当前盟的名字、未入盟支那棵传「正在看的那个盟」的名字）。
        /// **返回盟名那个 `Label`** —— 未入盟支那棵要在切进详情态时改字，调用方得留个句柄；
        /// `scroll` 交出的成员列滚动区同理（两棵树的视口不同，各自的主人要拿它做自检/回调）。
        /// ⚠️ 第一形参是 `SocialView`（不是 `AllianceMemberTab`）：两棵树分属**两个不同的子视图**
        /// （`AllianceMemberTab` / `AllianceSearchTab`，都派生自 `SocialView`）。`MemberScroll` /
        /// `SetMemberContent` 只有 `AllianceMemberTab` 有 ⇒ 那里按类型判一下（见方法末）。</summary>
        public static Label Build(SocialView v, Transform root, PxRect r, Variant variant, string allianceName,
                                  out MenuScroll scroll)
        {
            AllianceGeneralBinding ignored;
            return Build(v, root, r, variant, allianceName, out scroll, out ignored);
        }

        public static Label Build(SocialView v, Transform root, PxRect r, Variant variant, string allianceName,
                                  out MenuScroll scroll, out AllianceGeneralBinding binding)
        {
            var g = variant == Variant.Member ? GeoT : GeoF;

            // ============================================================ 判据（**铁律 4：先按父链/用途字段判用途，再取那一份的值**）
            //   · 原版挂着**两个** `GeneralDetails`（同名不同 pid，§B·5）：
            //     `AllianceMemberVariant>GeneralDetails`（RT `-4327119531760820061`，**act T**）与
            //     `AllianceNotMemberVariant>GeneralDetails`（RT `-8680982849342087005`，act **F**）；
            //   · **两份各自都对，按用途各取各的**（不是「谁权威」）：
            //       - `AllianceMemberTab`（已入盟支，二级页签 `General`/`Trophies`、`ChatPreview` 都只在它里面）
            //         ⇒ 取 **act T** —— 那一态里 `LanguagesDropdown`/`Privacy Dropdown`/`Edit`/`Confirm`/`Cancel`
            //         五个**全亮**、`extra_info` 灭（普查 `:279-315`）。**A29（2026-10-04）定的**。
            //       - `AllianceSearchTab`（未入盟支）⇒ 取 **act F** —— 原版由 `HandleDisplayAlliance`
            //         （「**点公开列表里某个盟 → 看它的详情**」）把它点亮
            //         （`decomp_full/AllianceSearchTab__HandleDisplayAlliance.c`：关掉 `join`/`create`
            //         两个菜单 → `SetActive(allianceView, true)` → `AllianceView.Draw(group)`；
            //         点亮之前先把 `AllianceView.content` 关掉、拿到 group 由 `Draw` 再开 —— 见下）。
            //         那一态里 `extra_info`（`English / Private` 那行**只读摘要**）亮、可编辑的那五件全灭
            //         （普查 `:186-222`）—— **正好与 act T 那份相反**。**A55②（2026-10-04）建的**。
            //   ⚠️ A29 之前那棵树是「两份实例各取一半」（上半段 act F / 下半段 act T）；A55② 之前
            //      **act F 那棵压根没建**。两笔账现在都清了。

            // `GeneralDetails>Content`：原版这棵树**多一层 `Content`**（与根同矩形，普查 `:265`（act T）/
            //   `:172`（act F））⇒ 照建。⚠️ 原版 `HandleDisplayAlliance` 点亮 `allianceView` 之后
            //   **先把 `content` 关掉**、等 `AllianceView.Draw(group)` 拿到数据才开（避免闪一帧空面板）
            //   —— 我们没有那个异步源（盟数据在服务器）⇒ 这一层**建完就开着**（`Variant.Search` 那棵整棵树出厂关着，
            //   见 `AllianceSearchTab.BuildGeneralDetails`），并把「哪些是服务器数据」在调用方出声。
            var content = Node(root, "Content", r);
            var bind = new AllianceGeneralBinding { View = v, Variant = variant, Root = root, Content = content, BadgeRect = g.Badge };
            binding = bind;

            // `BadgeDrawer`（盟徽：Frame + Badge）—— 徽标图的来源在服务器（盟自己的存档）
            var bd = Node(content, "BadgeDrawer", g.Badge);
            Node(bd, "Frame", g.Badge);
            Node(bd, "Badge", g.Badge);
            bind.BadgeDrawer = bd;

            // 盟名（原版静态样例是 `Alliance Name bla bla`；我们读数据源，空就空着）
            var nm = Node(content, "Alliance name text", g.Name);
            var nameLabel = v.Text(nm, g.Name, allianceName ?? "", Color.white, "Text", 50f, 3, 18f,
                                   wrap: false, alignLeft: true);   // A319 #5（原版 `Left`(1)）· 原版 `折行=0`（判据见本文件 `Toggle` 那段）
            bind.NameLabel = nameLabel;
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `对齐=Left/Midline` ⇒ `m_VerticalAlignment = 4096`
            //  （判据 = 上面那条 `AllianceMemberVariant --depth 20` 的同一次 dump，节点 `Alliance name text`）。
            MenuDraw.SetVAlign(nameLabel, Label.VAlign.Midline, g.Name);

            // 两个评级块：`Alliance Rating Display`（段位图标）/ `Draft Rating Display`（骷髅图标）
            // 🔴 **两块的 `Main Icon` 不是同一张图**：一个 `40k_UI_icon_ranked_Skirmish`、
            //    一个 `40k_battle_Win Skull`（普查 `:273` / `:277`）。
            // 🆕 2026-10-12（A392）：值那一格用 `RateEmpty`（= 原版资产里那一格自己的 `'-------'`），
            //    原来传的是**空串** —— 判据与理由全写在 `RateEmpty` 的头注释里（⛔ 别在这儿抄第二份）。
            Transform aRow, dRow; Label aLb, dLb;
            RatingRow(v, content, g, g.RateY1, "Alliance Rating Display", "40k_UI_icon_ranked_Skirmish", RateEmpty, out aRow, out aLb);
            RatingRow(v, content, g, g.RateY2, "Draft Rating Display", "40k_battle_Win_Skull", RateEmpty, out dRow, out dLb);
            bind.AllianceRatingRow = aRow; bind.AllianceRatingLabel = aLb; bind.AllianceRatingRect = new PxRect(g.RateX1, g.RateY1, g.RateX2, g.RateY1 + g.RateH);
            bind.DraftRatingRow = dRow; bind.DraftRatingLabel = dLb; bind.DraftRatingRect = new PxRect(g.RateX1, g.RateY2, g.RateX2, g.RateY2 + g.RateH);

            var cf = Node(content, "Config fields", g.Cfg);
            // ---- 🆕 2026-10-28（B89-E22 · 账 93⑤ / 97 / 100 / 101③）：改盟设置那一态的六个句柄 ----
            //   原版 `AllianceView` 的六个字段（`regionText` / `languageDropdown` / `privacyDropdown` /
            //   `toggleEditButton` / `saveButton` / `cancelButton`）在 `Draw` 末尾、`OnToggleEditClicked`、
            //   `OnEditCancel` 三处被**同一组 SetActive 梯子**切来切去
            //   （判据 = `out_cpp2il_dev_ilspy/AllianceView.cs:483-538`）。那一份梯子只在下面 `EditChrome` 里写一遍。
            //   ⚠️ `isCurrentGroup` **恒真**：这一支就是「我在的盟」（`AllianceMemberTab`）；未入盟支那棵
            //   （`Variant.Search` = 看**别人**的盟）不建这五件（原版 `Edit` 在那份里也灭、切不到）。
            Transform langNode = null, privNode = null, editNode = null, confirmNode = null, cancelNode = null;
            Transform regionNode = null;

            // `extra_info` = 原版那个 `regionText`（原版**两棵各一份**）。
            // 🔴 **2026-10-28 就地订正（铁律 5）**：本段原来写「它在 act T 那份里是 act F ⇒ 在这棵上不建」——
            //   **那只是 prefab 的序列化出厂态**：原版 `AllianceView.Draw` 末尾**无条件**
            //   `regionText.gameObject.SetActive(true)`（`out_cpp2il_dev_ilspy/AllianceView.cs:459-460`），
            //   进编辑态才关、退编辑态又开 ⇒ **运行期在【两棵】上都亮**；act F / act T 只是 prefab 里存的那一档。
            //   ✅ **act T 这一格 2026-10-28（B89-E22b）已建**：原先不建只因 `Editor/MainMenuScene.cs:14480`
            //   那条「不建」断言钉着（现在已同批改成「建了 + 开着」，矩形/文字都按普查 `:280` 钉住）。
            if (g.ExtraInfo.HasValue)
            {
                var ei = g.ExtraInfo.Value;
                // 文案 = **资产里那一行的字面样例串**（act F 普查 `:187` / act T 普查 `:280`，两处同一串）——
                //   运行期那两个值（语言 / 隐私）来自 `Group.region` / `Group.privacy`（**服务器**）⇒ 本地没有源。
                //   口径与 `Members: --/20`、奖杯页那两个样例串**同一档**（⛔ 不编真数据）。
                //   ⚠️ 原版运行期拼的是 `termTranslation + "/" + translation`（**不带空格**），与这串样例差两个空格 ——
                //   我们手上只有样例串，照它画（画面上同一行的同样两个字，只差那两格空格）。
                //   对齐照原版 `Right/Middle`（`SocialView.Text` 只给「左对齐 / 居中」两档 ⇒ 右对齐自己接一下）。
                var lb = v.Text(cf, ei, "English / Private", Color.white, "extra_info", 40f, 3, 18f,
                                alignLeft: false, wrap: true);   // A258：原版 `折行=1`
                if (lb != null) { MenuDraw.AlignRight(lb, ei); regionNode = lb.transform; }
                bind.RegionLabel = lb;
            }
            if (variant == Variant.Member)
            {
                // ---- 已入盟支那一棵（act T）：五个子件**全建** ----
                //   `Config fields` 是 `HorizontalLayoutGroup`（spacing 14.5）；
                //   ⚠️ 五件的 x 是布局跑出来的（逐值照普查 `:281-315`；相邻两件之间正好 = spacing 14.5）。
                //   ✅ 2026-10-28（`B90-N5`）：展开面**已建**（`AllianceDropdownBox`）—— 原写「靠 Unity 内置 `Template`、不建」已作废。
                // 🆕 2026-12-26（会话446 · 联盟离线 S2 / 审计 A15）：Edit / Confirm / Cancel 改为真回填、真保存、真取消。
                var chrome = new EditChrome();
                AllianceDropdownBox langBox, privBox;
                langNode = Dropdown(v, cf, "LanguagesDropdown",
                         new PxRect(1130.90f, 210.41f, 1380.90f, 269.81f),      // :281
                         new PxRect(1355.90f, 230.11f, 1375.90f, 250.11f), SocialData.LanguageOptionLabels(), out langBox);      // :283
                privNode = Dropdown(v, cf, "Privacy Dropdown",
                         new PxRect(1395.40f, 210.41f, 1645.40f, 269.81f),      // :294
                         new PxRect(1620.40f, 230.11f, 1640.40f, 250.11f), SocialData.PrivacyOptionLabels(), out privBox);      // :296
                chrome.LangBox = langBox; chrome.PrivBox = privBox;
                bind.Chrome = chrome;
                editNode = YellowBtn(v, cf, "Edit button",
                          new PxRect(1659.90f, 209.81f, 1718.05f, 269.81f),      // :307
                          "40k_general_bt_yellow_edit",
                          new PxRect(1662.00f, 212.49f, 1712.15f, 267.13f),      // :309
                          () => { bind.BeginEdit(); });
                confirmNode = YellowBtn(v, cf, "Confirm button",
                          new PxRect(1732.55f, 209.81f, 1790.70f, 269.81f),      // :310
                          "40k_general_bt_yellow_confirm",
                          new PxRect(1734.23f, 215.18f, 1787.20f, 261.95f),      // :312
                          () => { bind.ConfirmEdit(); });
                cancelNode = YellowBtn(v, cf, "Cancel button",
                          new PxRect(1805.20f, 209.81f, 1863.35f, 269.81f),      // :313
                          "40k_general_bt_yellow_back",
                          new PxRect(1804.80f, 208.31f, 1860.95f, 266.31f),      // :315
                          () => { bind.CancelEdit(); });
                chrome.Languages = langNode; chrome.Privacy = privNode;
                chrome.Edit = editNode; chrome.Confirm = confirmNode; chrome.Cancel = cancelNode;
                chrome.Region = regionNode;
                // 出厂 / 退出编辑态（原版 `AllianceView.Draw` 末尾 + `OnEditCancel`）：四件关、`regionText` 开、
                // `Edit` = `isCurrentGroup && role >= GroupRole.Admin(2)`。`role` 走 `SocialData.SelfRoleId()`；
                // ⚠️ 会话446 订正（铁律 5）：旧行 `role <= 0 || role >= 2` 把 **Member(0) 显示 Edit / Moderator(1) 隐藏**
                // （审计 A14 判偏离；原版 `AllianceView.cs:466-478` 位判据 = role >= Admin）⇒ 现在只认 role >= 2。
                int role = SocialData.SelfRoleId();
                chrome.Apply(false, role >= 2);
                // 🆕 2026-10-29（`B95_MISC` · 账 社交:100 ③）：**描述那一格真的能输入** —— 原版它是
                //   `EverguildInputField`（`TMP_InputField` 子类）「`Description input text`」，prefab 里一直都在；
                //   本仓没有 uGUI `TMP_InputField` ⇒ 用等价物 `Shell/TextInputField.cs`（同一套 `40K_dropdown_bg`
                //   九宫底 + 占位字 + 命中区 + 键盘）。矩形取原版那一格 `Description input text`（`g.Desc`）。
                //   ⚠️ 出厂隐藏（原版 `Draw` 末尾那几句只切 `interactable`、不切显隐；但我们这一格是**另一个控件**，
                //      非编辑态留着它会盖住下方说明 ⇒ 按「编辑态才出现」处理，并在 `EditChrome.Apply` 里跟着开合）。
                var descInput = TextInputField.Create(content, g.Desc,
                    new PromptContext.InputData("Description input text", "",
                                                TMPro.TMP_InputField.ContentType.Standard, ""),
                    0, MenuDraw.QText - 1);
                if (descInput != null) { chrome.DescInput = descInput; descInput.gameObject.SetActive(false); }
                else Debug.LogWarning("[Alliance] `descriptionText` 的输入框没建出来（`TextInputField.Create` 返回 null）"
                                    + " —— 如实说：这一格仍然打不了字（⛔ 不假装能输）");
            }

            // 联盟简介（`Description input text`；原版样例是一串 Aliance Description，属调试残留 §C·2）
            //   ⚠️ 两份的矩形不同（act T `1130.44,288.85→1879.21,482.08` / act F `1129.44,262.06→1878.21,455.29`）
            var desc = Node(content, "Description input text", g.Desc);
            var dtx = Node(desc, "description text", g.DescText);
            var lbDesc = v.Text(dtx, g.DescText, "", new Color(1f, 1f, 1f, 1f), "Text", 38f, 3, 0f, wrap: true,
                   alignLeft: true);   // A319 #7（原版 `Left`(1)）· A258：原版 `折行=1`
            bind.DescLabel = lbDesc;
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `对齐=Left/**Top**` ⇒ `m_VerticalAlignment = **256 (Top)**`
            //  （判据 = `python 工具/menu_dump.py bundle_menus_assets_all "AllianceMemberVariant" --depth 20 --md`
            //   ⇒ 节点 `description text` = `717.00×190.07 · 字号=38.0 · 对齐=Left/Top`）。
            // 🔴 **本处是「Top」这一档在全仓的【第一处】生产调用**（`Top`/`Bottom` 要**框高** ⇒ 这里传的
            //   `g.DescText` **必须**是原版那个框（717×190.07）—— 传我们自己的窄框就会算错半框）。
            // ⚠️ **两条如实登记的保留**：① 我们传的是**空串**（原版那串是调试残留的长文案）⇒ 这一档
            //   **画面上看不出差别**（`OneLineBoxWorld` 量不到可见字 ⇒ `OurInkCenterWorld` 走守卫报 0，
            //   位移 = `OrigInkCenterPx(Top)` = **+79.03px**，但**没有可见字可移**）；
            //   ② 🔴 **原版这一格 `折行=1` = 多行，而本模型对多行串的 `Top` 没有正确口径**（本笔现推）：
            //   `RefreshBounds` 把**整块的行盒中心**摆在节点上，而位移只有**一行**的量级 ⇒ 落完之后
            //   **首行墨心**在 `节点 + (n−1)/2×行盒高 + 目标`（单行时那一项才为 0）。
            //   ⇒ **今天无害（空串），但谁把这段描述写进去、或谁要照这一处复制到真有多行文案的地方，
            //   必须先解决多行口径**（`W11` §5·4 / `WA712` §六·5 都是空白；要改 `Label.VOffsetWorldNow`
            //   吃块高 —— 那是机制本体）。**同一天 `Shell/ReferralPopupWindow.cs` 的 `Descripton`（真·3 行）
            //   就是照这条判据【没落】**（理由写在那一处，本笔没改机制）。
            MenuDraw.SetVAlign(lbDesc, Label.VAlign.Top, g.DescText);

            // 成员区分隔线 + `MemberList`
            v.Nine(content, "40k_Separator_Fade_Sides_Horizontal", g.Divider,
                   new Vector4(63f, 0f, 63f, 0f), "Divisor line members", 1,
                   new Color(0.875f, 0.552f, 0.286f, 1f));
            var ml = Node(content, "MemberList", g.List);
            var lbl = Node(ml, "members label", g.ListLabel);
            // 🔴 **2026-10-12（A412）：这一颗【不吃自适应】** —— `autoMinPx` 由 `18f` 改成 **`0f`**。
            //   判据 = 原版 `m_enableAutoSizing = **0**`（**原始 MB 实读两份实例，逐字段同值** ——
            //   `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_5317387791711264931.json`
            //   （GO `-2659507220284251997`）与 `…_6451041557333008547.json`（GO `5602064994046501027`）：
            //   `m_text='Members: --/20'` · `m_fontSize=40.0` · `m_fontSizeBase=40.0` · `m_fontSizeMin=18.0`
            //   · `m_fontSizeMax=72.0` · `m_enableAutoSizing=0` · `m_HorizontalAlignment=1(Left)` ·
            //   `m_TextWrappingMode=1`）。
            //   ⚠️ **`autoMinPx = 0f` 的全部效果 = 不调 `SetAutoFitBox`**（`Shell/MenuDraw.cs` 那条守卫
            //   `if (autoMinPx > 0f && fontPx > autoMinPx)` 不成立）⇒ 没有别的副作用。
            //   ⚠️ **字号仍然画 38.35**：`SetGlyphHeight(fontPx)` 在守卫**之前**、与自适应无关
            //   （只在 `fontPx <= 0` 时才跳过）⇒ 改完**不会变成 0**。**改的是「状态」，不是「字」。**
            //   🔴 **同时如实记一条【已知偏离】（没改，留给标称那一笔）**：我们传 **38.35**、
            //   原版 `m_fontSize = **40.0**` —— 自适应关掉之后就是**永远画 38.35**（关之前是
            //   「可能被缩、也可能不缩」的不确定态）。⚠️ **本件没跑 Unity** ⇒ **画面差没实测**，
            //   不写成「无可见差」；能断的是**状态**（`Label.AutoSizing`）。
            // 🔴 **A319 #8**：原版 `Left`(1) ⇒ `alignLeft: true`（显式化，原缺省同值）。
            // 🔴 **2026-10-25（N9 · 账 31）**：原版这里是**运行期刷**的 `Members {n}/{cap}`（`n` = 成员数、
            //   `cap` = `AlliancesConfig.maxMemberCount`）。本仓没有那份配置 ⇒ `cap` 取 prefab 出厂样例里印的
            //   **20**（`SocialData.MemberCap`，理由写在那个字段头上）；`n` = 当前成员表条数。
            //   ⚠️ 成员表没有运行时数据源 ⇒ **在建树这一刻算一次就够**（列表不会变）。
            var lbMembers = v.Text(lbl, g.ListLabel,
                   Loc.T("SocialMenu/Alliances/Members") + " " + SocialData.Members.Count + "/" + SocialData.MemberCap,
                   Color.white, "Text", 38.35f, 3, 0f, wrap: true,
                   alignLeft: true);   // A258：原版 `折行=1`
            bind.MembersLabel = lbMembers;
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `members label` = `对齐=Left/**Midline**`
            //  （同一份 dump；`594.83×41.42 · 字号=40.0`）。
            MenuDraw.SetVAlign(lbMembers, Label.VAlign.Midline, g.ListLabel);
            var sv = Node(ml, "Scroll View", g.Viewport);
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：这颗 `Viewport` 是**裁切状态的载体**
            //    （原版这上面是 `Image + Mask`(`showGraphic=0`)）—— 参数取原版实读的全 0
            //    ⇒ 与迁移前的 `v.SetClip(vp0)`（`vp0 = sc.Viewport`，同一个 `g.Viewport`）逐位同值。
            //    ⚠️ 两种变体（act T / act F）的 `g.Viewport` **不同** ⇒ 两棵树**各自**建一颗节点（各自记名）。
            var vp = ViewportClip.Hang(sv, "Viewport", g.Viewport, Vector4.zero, Vector2Int.zero).transform;
            // 🆕 2026-10-03（A25④）：**照原版把滚动区补上**（此前这一格一处滚动都没有 —— 见 `MemberScroll` 注释）。
            //   ⚠️ 顺序要紧：**先有滚动区、再谈裁切** —— 只补裁切会把后面的行**藏掉**而不是可滚
            //     （`BattleLogPopup` 上就是先补滚动区才对的）。
            //   ⚠️ `Owner` 取 `GeneralDetails` **这一棵**（不是整页）：点 `Trophies` 键切走（或切到另一支）时
            //     它是关的，这一格必须**一起失去滚轮命中**（`HitScroll` 判的就是 `Owner.activeInHierarchy`）。
            //   ⚠️ 两棵树的视口**矩形不同**（act T `369.67,493.63…` / act F `371.17,466.85…`）⇒ 取 `g.Viewport`。
            var sc = MenuScroll.TopAligned(g.Viewport, 0f, 50f);        // 内容高在 `AllianceMemberRow.BuildAll` 里按条数写；原版 `MemberList/Scroll View` = 50（D_N29）
            sc.Owner = root.gameObject;
            sc.Elastic = true;                                     // 原版 `m_MovementType = 1` = Elastic
            SocialPage.RegisterScroll(sc);                         // 指针层要认识它，滚轮才落得到这一格上

            var mcontent = Node(vp, "Content", new PxRect(g.Viewport.x1, g.Viewport.y1,
                                                          g.Viewport.x2, g.Viewport.y1 + 184f));
            // 滚轮只改 `Offset`、**画是调用方的事**（这条回调 = 原版 `AllianceMemberList` 清空重填那条路）。
            // 🔴 2026-10-04（A55②）：这里从 `v.RebuildMembersForTest`（方法组）改成**闭包** ——
            //    因为 `v` 现在可能是 `AllianceSearchTab`（没有那个方法）。行的建法与原来**同一份**
            //    （`AllianceMemberRow.BuildAll`），`AllianceMemberTab.RebuildMembersForTest` 那条
            //    「没登记就出声」的守卫**照旧供外部调用**（自检走它）。
            sc.OnChanged = () => AllianceMemberRow.BuildAll(v, mcontent, sc);

            var mt = v as AllianceMemberTab;
            if (mt != null)
            {
                mt.MemberScroll = sc;
                mt.SetMemberContent(mcontent);   // 🔴 A435·丙起：裁切在 `AllianceGeneralDetails` 建的 `Viewport` 节点上
            }
            AllianceMemberRow.BuildAll(v, mcontent, sc);
            scroll = sc;
            // 🆕 会话446：已入盟（或有旧静态夹具）时立刻把真实 Group 快照铺上；否则保持出厂占位。
            bind.RefreshFromSocialData();
            return nameLabel;
        }

        /// <summary>一个**可展开**的下拉（`Config fields` 里那两个 / 建盟页那两个）：九宫底 + 箭头 + 展开列表。
        /// ⚠️ 底图/箭头与染色**逐值照普查**（`:281-283`）：`40K_dropdown_field_closed` 727×102 九宫 (60,35,60,35)
        /// · 染色 `(1,0.4745098,0.09803922,1)`；`40K_dropdown_arrow_closed` 46×19 · 染色 `(0.36078432,0.1882353,0.05882353,1)`。
        /// 🔴 **2026-10-28（`B90-N5`）就地订正**：旧注释写「展开要 `Template`（Unity 内置模板，§B·13 明说别当业务节点）⇒ 不建」
        /// —— **不成立**（`Template` 是原版 prefab **真有的子树**，rect/贴图/九宫/字号见 `普查产出_0927/社交_联盟与好友页.md:284-300`）
        /// ⇒ 现在真能展开；几何/素材/开合全在 `AllianceDropdownBox`（⛔ 别在这儿抄第二份），`options` = 展开后那几行。</summary>
        static Transform Dropdown(SocialView v, Transform parent, string name, PxRect fieldR, PxRect arrowR, string[] options, out AllianceDropdownBox box)
        {
            // ⚠️ `arrowR` 留着只为「两处实参与原版实值对得上」这一条可核（`AllianceDropdownBox` 内部
            //   按 `fieldR` 算同一个矩形：`x2−25 … x2−5`、`cy±10`）—— 两处调用点传的值与它逐值相同。
            // ⚠️ 字号/内缩/列表框几何/条目底与悬停·选中图**全部**在 `AllianceDropdownBox`（一份判据一处）。
            // ⚠️ 展开列表**第一次点开才建**（原版 `Template` 在 prefab 里就是 act F）；列表与那块「点别处收起」的
            //   全屏挡板都挂在**这个节点**下面 ⇒ 编辑态一切走（`SetActive(false)`）时连挡板一起失效，
            //   不会留下吃点击的隐形层（`PointerLayer.HitQuad` 那条 `activeInHierarchy`）。
            // ⚠️ 本方法**不加行**：下游还有 5 条 A 行按行号指着（`AllianceMemberEntry` / `AllianceMemberList` 等）。
            box = AllianceDropdownBox.Create(v, parent, name, fieldR, options);
            return box.Node;             // `Create` 恒非 null（节点建不出来时它自己出声）
        }

        /// <summary>一颗黄圆钮（`Edit` / `Confirm` / `Cancel`）：`40k_general_bt_yellow`（71×71 · Simple ·
        /// **preserveAspect** · 染色 `(1,0.773,0.333,1)`，普查 `:307`）+ 图标（`…_edit`/`_confirm`/`_back`）。
        /// ⚠️ 三件的 `Button Text`（'X'）出厂 **act F**（普查 `:308,311,314`）⇒ 不建（原版就是图标钮）。
        /// 🔴 **悬停/按下那两张图是【查到的原版值】**（不是同族先例 —— 2026-10-04 用 `工具/menu_dump.py`
        /// 直读这三颗的 `m_SpriteState`，三颗一致：`HL=40k_general_bt_yellow_hover`；
        /// 按下那张 = `40k_general_bt_yellow_pressed`，原版普查件 `资料/普查产出_1003/按钮悬停图_普查.md:36` 明列）。</summary>
        static Transform YellowBtn(SocialView v, Transform parent, string name, PxRect btnR, string icon,
                              PxRect iconR, System.Action onClick)
        {
            var n = Node(parent, name, btnR);
            var bg = v.Rect(n, "40k_general_bt_yellow", btnR, "Image", 1,
                            new Color(1f, 0.773f, 0.333f, 1f), true);
            v.Rect(n, icon, iconR, "Image", 2, null, true);
            // 🆕 2026-10-28（B89-E22 · 账 97/100）：原来这一口只收一句 `Say` 文案 ⇒ 「Edit / Cancel」切不动状态。
            //   改成收一个 `Action`（原版这三颗各挂一个 `onClick`：`OnToggleEditClicked` / `OnEditSave` / `OnEditCancel`）。
            v.Hit(n, "Hit", btnR, 3, onClick, bg, null,
                  "40k_general_bt_yellow_hover", "40k_general_bt_yellow_pressed");
            return n;   // 调用方要按句柄切显隐（原版 `toggleEditButton` / `saveButton` / `cancelButton`）
        }

        /// <summary>一个评级块：`Main Icon` + `Individual rating value`（🔴 **左对齐** —— 见下）。
        /// ⚠️ 原版还有 `Secondary Icon`（act **F**）⇒ 不建。
        /// 行内两件的 x 一律取**这一套几何**的 `RateX1/RateIconX2/RateX2`（两份各一套，见 `Geo`）。
        /// <para>🔴 **2026-10-12（A319 #9）就地订正（铁律 5，保留更正痕迹）**：本段原来写「**右对齐**」，
        /// 代码里也传着 `alignLeft: false`（= 居中）—— **两条都错**。原版是 **`Left/Midline`**
        /// （`m_HorizontalAlignment = **1**`；原始 JSON 实读两份实例
        /// `MonoBehaviour_-69344794122919773.json` / `…_-7031947786318323549.json`，
        /// 同一条读数见 `menu_dump … "AllianceMemberVariant"` 的「对齐=」列）。
        /// **错因**：把这一族与**成员行**那一族（`Alliance Member Entry > {Draft,Ranked} Rating >
        /// Individual rating value` = **`Right`(4)**）当成了同一档 —— **同名不同档**，必须按祖先链取
        /// （铁律 5·c）。此前两份普查（`普查产出_1011/W5_A307_A255_A258.md:110-111` · `W5b_A317.md` §四·2）
        /// 写的「×3 全是 `Right`」**只对成员行那两处成立**。
        /// ⚠️ **今天零可观测差异**（这两格的文案恒传空串，空串下左/中/右三档在画面上同形）——
        /// 订正的是**声明**，不是画面；这条也如实写在这里。</para>
        /// <para>🔴 **2026-10-12（A413）标称 `45f` → `42f`**：原版 `m_fontSize = **42.0**`、
        /// `m_fontSizeBase = 31.3799991607666`、`auto[18.0~42.0]`（上两份 JSON 实读，两颗同值；
        /// `menu_dump` 那一行同报 `字号=42.0 基准=31.38`）。验收：`42 > autoMinPx 18` ⇒ 自适应那条路
        /// **一位不受影响**，改的只是「自适应不跑」那一档会现形的声明值。</para></summary>
        static void RatingRow(SocialView v, Transform root, Geo g, float y, string name, string art, string value,
                              out Transform rowOut, out Label labelOut)
        {
            var row = Node(root, name, new PxRect(g.RateX1, y, g.RateX2, y + g.RateH));
            v.Rect(row, art, new PxRect(g.RateX1, y, g.RateIconX2, y + g.RateH), "Main Icon", 2, null, true);
            var valR = new PxRect(g.RateIconX2, y, g.RateX2, y + g.RateH);
            var val = Node(row, "Individual rating value", valR);
            var lbRate = v.Text(val, valR, value ?? "", Color.white,
                   "Text", 42f, 3, 18f, alignLeft: true, wrap: true);   // A319 #9（原版 `Left`(1)）· A413（42f）· A258：原版 `折行=1`
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `{Alliance,Draft} Rating Display/Individual rating value`
            //   = `对齐=Left/**Midline**`（同一份 dump，两颗同档）⇒ `m_VerticalAlignment = 4096`。
            MenuDraw.SetVAlign(lbRate, Label.VAlign.Midline, valR); if (lbRate != null) lbRate.SetSmallScreenFontSizes(45f, 0f);   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：`Social Submenu Variant ▸ {Alliance Member Entry ▸ Ratings,Draft Rating Display,Alliance Rating Display}` = 45/0）
            rowOut = row; labelOut = lbRate;
        }

        static Transform Node(Transform parent, string name, PxRect r) { return MenuDraw.Node(parent, name, r); }

        /// <summary>🆕 **2026-10-28（B89-E22 · 账 93⑤ / 97 / 100）**：改盟设置那一态的**唯一一份** `SetActive` 梯子。
        /// <para>判据 = `out_cpp2il_dev_ilspy/AllianceView.cs` 三处逐句：`Draw` 末尾（`:521-538` 前那段）·
        /// `OnToggleEditClicked`（`:483-519`）· `OnEditCancel`（`:521-538`）· `Draw` 里 `regionText` 那句（`:459-460`）。三处合成两条：
        /// · **出厂 / 退出编辑**：`saveButton` / `cancelButton` / `privacyDropdown` / `languageDropdown` **关**、
        ///   `regionText` **开**、`toggleEditButton` = `isCurrentGroup &amp;&amp; role &gt;= GroupRole.Admin`（退出编辑时**无条件开**）；
        /// · **进编辑**：那四件**开**、`regionText` 与 `toggleEditButton` **关**。</para>
        /// <para>⚠️ 原版另有两条**本地落不了**（如实留白，⛔ 不假装做了）：
        /// ① `descriptionText.interactable = !alliance.blockDescriptionChange &amp;&amp; !me.blockDescriptionChange`
        /// ——🔴 **2026-10-30（`B103_W2`）就地订正（铁律 5）**：原文写「我们那一格是 `Label`，没有 `interactable`」**已过期** —— 2026-10-29（`B95_MISC`）起那一格是**真输入框** `TextInputField`（`DescInput`），「能不能输」由**编辑态才 `SetActive(true)`** 等价实现；`blockDescriptionChange` 两格是**服务器字段**（本地无值）⇒ 恒按可编辑处理；
        /// ② 进编辑时两个下拉的 `.value`（`(int)privacy` / `IndexOf(GroupLanguages, region)`）—— 🔴 **同上就地订正**：原文写「我们那两个是『合上的假下拉』（没有选项表、没有 `Template`）」**已过期**（`B90-N5` 2026-10-28 起 = `AllianceDropdownBox`，选项表与 `Template` 都真有）
        /// ⇒ 真残差只剩「**初值**」这两格（服务器字段 `Group.privacy` / `Group.region`，本地无值）。</para></summary>
        public sealed class EditChrome
        {
            public Transform Languages, Privacy, Edit, Confirm, Cancel, Region; public TextInputField DescInput;   // 🆕 2026-10-29（B95_MISC · 账 社交:100 ③）
            public AllianceDropdownBox LangBox, PrivBox;   // 🆕 会话446：两个真下拉句柄（编辑态回填/取值）
            static void On(Transform t, bool on) { if (t != null) t.gameObject.SetActive(on); }
            /// <summary>`editing` = 进/出编辑态；`idleEdit` = **退出编辑时** `Edit` 要不要出现
            /// （出厂那一档由 `role &gt;= Admin` 决定；原版 `OnEditCancel` 是无条件开）。</summary>
            public void Apply(bool editing, bool idleEdit)
            {
                On(Languages, editing); On(Privacy, editing);
                On(Confirm, editing); On(Cancel, editing);
                On(Region, !editing);
                On(Edit, !editing && idleEdit);
                // 🆕 2026-10-29（`B95_MISC` · 账 社交:100 ③）：进编辑态 = **真的能打字**。原版 `AllianceView.OnToggleEditClicked.c:23-31`
                //   `descriptionText.interactable = !alliance.blockDescriptionChange && !me.blockDescriptionChange` ——
                //   「interactable = 点进去就能输」那半我们照做；`blockDescriptionChange` 那两格是**服务器字段**（本地无值）
                //   ⇒ 恒按「可编辑」处理（原版本机两格都为 0 时也是这一档），并在 `Confirm` 处出声说明提交要服务器。
                //   退出编辑 ⇒ 收起键盘并**丢弃**未提交的改动（原版没有本地暂存这条路）。
                if (DescInput != null)
                {
                    if (editing) DescInput.gameObject.SetActive(true);
                    else { DescInput.EndEdit(false); DescInput.gameObject.SetActive(false); }
                }
            }
        }
    }

    // ==================================================================
    //  奖杯格的网格（原版 `TrophiesWindow>Scroll Rect>Item Drawer` 的 `GridLayoutGroup`）
    // ==================================================================

    /// <summary>🆕 2026-10-04（A30）：`Scroll Rect>Item Drawer` 那个 `GridLayoutGroup` 的参数 ——
    /// **逐值实读原始 JSON** `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_3577077230339809443.json`
    /// （挂在 `Item Drawer` GO `-436770581587566429` 上；普查 `社交_联盟与好友页.md:357` 同值）：
    /// `m_CellSize 298×354` · `m_Spacing (x 0, y 15)` · `m_Padding (左10, 右10, 上23, 下0)` ·
    /// `m_Constraint 0`(Flexible) ⇒ 列数由宽度式算（`GridLayoutGroup.cs:184`）。
    /// ⚠️ **Unity** 的 `RectOffset` 序是 **(左,右,上,下)** —— 普查那份表也是这个序，第一格
    /// `376.97,401.51` = 视口左上 + (padLeft 10, padTop 23) 可反证（普查 `:358`）。
    /// <para>**为什么单独一个 `public static` 类**：自检在**编辑器程序集**里要调 `ColumnsFor`
    /// （与 `AllianceMemberRow.ColumnsFor` 同一个理由）；常量也一并放这，免得格位算式两处各写一遍。</para></summary>
    public static class AllianceTrophyGrid
    {
        public const float CellW = 298f, CellH = 354f, GapX = 0f, GapY = 15f;
        public const float PadL = 10f, PadR = 10f, PadT = 23f, PadB = 0f;
        /// <summary>原版那份 `Item Drawer` 出厂的高度（`378.51→755.51` = **377**）= 通式在「1 排」的取值
        /// （`23 + 0 + 1×354 + 0`）—— 两条路对上（普查 `:357`）。</summary>
        public const float H1Row = PadT + PadB + CellH;
        /// <summary>列数式 = `GridLayoutGroup.cs:184`（与 `AllianceMemberRow.ColumnsFor` **同一份原式**、
        /// 只换 cell 参数）：`Max(1, Floor((width − padding.horizontal + spacing.x + 0.001f)/(cellSize.x + spacing.x)))`。
        /// 视口宽 1554.03 ⇒ `Floor(1534.031/298)` = **5 列**。</summary>
        public static int ColumnsFor(float contentW)
        {
            return Mathf.Max(1, Mathf.FloorToInt(
                (contentW - (PadL + PadR) + GapX + 0.001f) / (CellW + GapX)));
        }
    }

    // ==================================================================
    //  成员行（原版 `AllianceMemberEntry`，§A·2·3 的独立根 `6030421012472178610`）
    // ==================================================================

    /// <summary>成员行（750×100 —— 与 `MemberList>Scroll View>Viewport>Content` 的
    /// `GridLayoutGroup` cellSize **逐值相同**，所以直接吃 cell 尺寸即可，不用再推）。
    /// ⚠️ 行里**两处评级圆**用的图不同：`Draft Rating` = **骷髅** · `Ranked Rating` = **段位图标**。</summary>
    public static partial class AllianceMemberRow
    {
        // ---- 行几何 / 网格（原版 `MemberList>Scroll View>Viewport>Content` 的 `GridLayoutGroup`）----
        /// <summary>`GridLayoutGroup` cellSize **750×100** · spacing (10,**7.22**) · pad **(左0,右0,上9,下75)**
        /// （普查 §B·12 表）—— 与该容器里那个行实例的 rect 逐值对得上
        /// （§A·1 第 326 行 `369.67,502.63→1119.67,602.63` = 视口左上 **+ (padLeft 0, padTop 9)**）。
        /// ⚠️ 收成常量是为了让「内容高」这条算式只有一处（`BuildAll` 里用它写 `MenuScroll.ContentX2`）。
        /// 🔴 **`PadL` 是 0**（2026-10-03 订正：原来写的是 `369.67f + 9f`，把 padTop 也加到了 x 上
        /// ⇒ 每一行**右移 9px**；原版那个 `RectOffset` 是 `(left 0, right 0, top 9, bottom 75)`）。
        /// 🆕 2026-10-04（A40）：`CellGapX`（= `m_Spacing.x = 10`）与 `PadR`（= 0）**补进来** ——
        /// 列数式与两列的 x 步进（`cellW + 10 = 760`）都要它们（原始 JSON 实读
        /// `MonoBehaviour_6868526478606655651.json`：`m_Spacing {'x': 10.0, 'y': 7.21999979019165}` ·
        /// `m_Padding {'Left': 0, 'Right': 0, 'Top': 9, 'Bottom': 75}` · `m_CellSize {'x': 750, 'y': 100}` ·
        /// `m_Constraint 0`）。</summary>
        public const float CellW = 750f, CellH = 100f, CellGapX = 10f, CellGapY = 7.22f;
        public const float PadL = 0f, PadR = 0f, PadT = 9f, PadB = 75f;

        /// <summary>原版 `AllianceMemberEntry.isPlayerEntryColor` —— **`IsPlayer` 那一行的换色**（账 26③）。
        /// <para>判据（**prefab 序列化字段实读，不是我们挑的**）：`(0.15258681774139404, 0.48235294222831726, 0.0, 1.0)`，
        /// `bundle_menus_assets_all/MonoBehaviour_-4586463415933622350.json:44-49`；另两份实例
        /// `…_-2068273713529560925.json` / `…_4905926295992066211.json` **同值**。
        /// 作用对象 = `graphicsToChangeColorIfIsPlayer` 那两颗 PPtr 反查出的 `background` 与 `Image`
        /// （`GameObject/background_5687845496662894514.json` · `GameObject/Image_-2532075377729034318.json`）。</para></summary>
        static readonly Color IsPlayerEntryColor = new Color(0.15258681774139404f, 0.48235294222831726f, 0f, 1f);

        /// <summary>按数据条数逐格建（原版 `AllianceMemberList` 用 `entryPrefab` 逐条 Instantiate）。
        /// 格位按 `GridLayoutGroup`（cell **750×100** · spacing **(10, 7.22)** · pad (0,0,9,75) ·
        /// `m_Constraint 0` Flexible）推。
        /// 🆕 2026-10-03（A25④）：`sc != null` 时格按**滚动偏移之后**的位置摆（`MenuScroll.Shift`）、
        /// 整格滚出视口的**不建**；裁切长在 `AllianceGeneralDetails` 建的 `Viewport` 那颗 `ViewportClip` 上
        /// （A435·丙 起 —— 原来那句「画之前 `SetClip(视口)`、画完清掉」已作废）。
        /// 🆕 2026-10-04（A40）：**改两列**（原版就是两列）—— 见下面那段注释。</summary>
        public static void BuildAll(SocialView v, Transform content, MenuScroll sc)
        {
            for (int i = content.childCount - 1; i >= 0; i--) SocialWindow.DestroySafe(content.GetChild(i).gameObject);
            var all = SortedMembers();   // 🔴 2026-10-25（N9 · 账 31）：原版按 `Rating` 降序 + 行号取排序后序号 —— 见类尾 `SortedMembers`
            int n = all.Count;

            // 🔴 列数：原版那个 `GridLayoutGroup` 的 `m_Constraint = 0`（Flexible）⇒ 列数由**宽度式**算
            //   （UGUI `GridLayoutGroup.cs:184`）。视口宽 **1511**（= `MemberViewportR.W`）·
            //   `cellSize.x 750` · `spacing.x 10` · `padding.horizontal 0`
            //   ⇒ `Max(1, Floor((1511 − 0 + 10 + 0.001)/760))` = **2 列**
            //   （`750 + 10 + 750 = 1510 ≤ 1511`，装得下两列而装不下三列）。
            //   ⚠️ `ColumnsFor` 取「**滚动区的视口**」——与 `FriendsTab.ColumnsFor(ContainerR.W)` 同一口径；
            //   没有滚动区时才退回常量矩形（`Viewport` 是那份真值的唯一来源）。
            //   📌 **2026-10-04（A40）**：这一段原来写「本行的『行数』仍取『每行一条』= 本文件现在的排法」
            //   并把两列**记成待办**（A35 顺手查出）—— 本批照原版改成两列了。
            var vp0 = sc != null ? sc.Viewport : AllianceGeneralDetails.MemberViewportR;
            int cols = ColumnsFor(vp0.W);
            int rows = Mathf.CeilToInt(n / (float)cols);

            // 🔴 内容高写进滚动区（= 原版 `Content` 上 `ContentSizeFitter` 跑出来的高度），**按【排数】算**。
            //   不写 ⇒ `ContentX1 == ContentX2 == Viewport.y1` ⇒ `ClampLo == ClampHi == 0` ⇒ **这一格滚不动**，
            //   而下面「整格滚出视口 ⇒ 不建」那道守卫会把后面的格**彻底藏掉**（同 `BattleLogPopup` 那条）。
            //   算式 = UGUI 那份唯一判据 `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/
            //   Layout/GridLayoutGroup.cs:188` 的 MinSize：
            //   `padding.vertical + (cell.y + spacing.y) × 排数 − spacing.y`
            //   ⇒ 这里 `= (PadT + PadB) + 排数×CellH + (排数−1)×CellGapY`。
            //   🔴 **2026-10-04 订正（A35④）**：空表那一支原来写 **`0f`**，原版是 **76.78** ——
            //   `排数 = 0` ⇒ `(9 + 75) + 0 − 7.22 = 76.78`，而原版那份**0 子节点实例**的
            //   `Content.sizeDelta.y` 正是 **76.78**（`AllianceNotMemberVariant>GeneralDetails>…>Content`，
            //   RT `-1825538911737290589`，普查 `社交_联盟与好友页.md:232`）—— **两条独立路对上**。
            //   同一条算式还反证了 `AllianceGeneralDetails.Build` 里 `Content` 的出厂高 `184`：
            //   `排数 = 1` ⇒ `84 + 100 + 0 = 184` ✓。
            //   ⚠️ **空表那一支照样要写**（写 76.78，不是 0）—— 不写 ⇒ 上一次的内容高留在区里 = 静默的脏值。
            float h = PadT + PadB + rows * CellH + (rows - 1) * CellGapY;
            if (sc != null) sc.ContentX2 = vp0.y1 + h;
            // 🔴 **先把 `Content` 摆到位、再建格**（= 原版 `ContentSizeFitter` 把内容容器撑到 MinSize；
            //   格是按「绝对画布坐标」算 `localPosition` 的 ⇒ 建完再挪父节点，整排会跟着偏 ——
            //   同 `FriendsTab.BuildRows` 那条实测教训）。
            content.localPosition = MenuDraw.Local(content.parent, vp0.x1, vp0.y1, vp0.x2, vp0.y1 + h);
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：原来这里是 `if (sc != null) v.SetClip(vp0);` /
            //    末尾 `v.SetClip(null);` 那一对 —— **删掉了**：裁切状态长在 `AllianceGeneralDetails.Build`
            //    建的 `Viewport` 那颗 `ViewportClip` 上（`v.Nine/Rect/Text/Hit/Cosmetic` 沿父链取它）。
            //    ⛔ 留着 = `SocialPage.Clip` 非空 ⇒ 形参赢 ⇒ 节点一像素都不生效（静默）。
            for (int i = 0; i < n; i++)
            {
                int col = i % cols, row = i / cols;
                // padLeft 0 · padRight 0（原版 pad = (0,0,9,75)）；**x 的步进 = cellW + spacing.x = 760**
                float x = vp0.x1 + PadL + col * (CellW + CellGapX);
                float y = vp0.y1 + PadT + row * (CellH + CellGapY);
                var r = new PxRect(x, y, x + CellW, y + CellH);
                if (sc != null)
                {
                    r = sc.Shift(r);                                   // 内容坐标 → 屏幕坐标（**只做偏移、不裁**）
                    // 🔴 求交那一份 = `MenuDraw.Visible`（**全工程唯一一份**求交；`ClipRect` 是它「顺带夹出
                    //    可见矩形」的那版，别在这儿再写一遍 `Max/Min`）。⚠️ 2026-10-07 更正（铁律 5 / A12①）：
                    //    原文写「= `MenuDraw.ClipRect`（**全工程唯一一份**）」—— 收口后那两句是**同一份**。
                    // 🔴 **2026-10-13（A776 · δ 族）**：`vp0` 这一份自持矩形**不再喂给粗筛**（第二状态源），
                    //    改走父链上的那颗 `Viewport` 节点（`AllianceGeneralDetails.Build` 建的、
                    //    `Hang` 的矩形就是同一个 `g.Viewport`，`sc = TopAligned(g.Viewport, 0f)` ⇒ `vp0 ==
                    //    sc.Viewport == g.Viewport`）。等价推算与残差量级见 `BuildTrophyRows` 那一处
                    //    （节点框 ≡ 自持矩形，只差一趟 float32 往返 ~1e-4px ≪ 0.05px）。
                    //    ⚠️ 两种变体的 `g.Viewport` 不同（act T / act F）⇒ `content` 挂在**各自那棵树**的
                    //    节点下，解析到的是各自那一颗 —— 这正是不再自持的好处。
                    if (!MenuDraw.VisibleAbove(content, r, null)) continue;
                }
                Build(v, content, all[i], r, i + 1);   // 🔴 行号 = 排序后序号（1 起），见 `SortedMembers`
            }
        }

        /// <summary>🆕 2026-10-04（A40）：**网格列数** —— 原版 `GridLayoutGroup` 那一式，逐字照抄
        /// `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Layout/GridLayoutGroup.cs:184`：
        /// <c>cellCountX = Max(1, FloorToInt((width − padding.horizontal + spacing.x + 0.001f) / (cellSize.x + spacing.x)))</c>
        /// —— 三个细节都要照抄：① 分子吃 **`padding.horizontal = 左 + 右`**；② `spacing.x` 是**加在分子上**；
        /// ③ 末尾那个 **`+ 0.001f`**（整除边界上的决胜项）。
        /// <para>**为什么是个 `public static`**：`FriendsTab.ColumnsFor` 的先例 —— 纯函数，自检要拿**若干个内容宽**
        /// 去调它、与照原式独立算出来的字面量逐值对（只看这一屏 1511 一种宽度分不出写法的对错）。
        /// ⚠️ 与 `FriendsTab.ColumnsFor` 是**同一份原式、各自的 cell 参数**（两处的 cell/pad 不同，合并不了；
        /// 真要收成一份得动 `FriendsTab.cs`，不在本批白名单内 —— 已记在报告里）。
        /// ⚠️ `public`（不是 `internal`）：自检在**编辑器程序集**里，跨程序集看不到 `internal`
        /// （⚠️ **2026-10-15 就地订正（W14 · 铁律 5）**：原来这半句指「先例 → `SocialPage.SetClip` 那段注释」——
        /// **那段注释已随 A753 = A744 的「全删」整体删掉** ⇒ 指针悬空。改指**还在的那一份**：
        /// `资料/已知的坑.md` 的「`internal` 在自检里用不了」那一节；它另带一句更该看的 ——
        /// **别拿「有先例」说服自己**，先确认你看到的那个先例到底是哪一个类）。</para></summary>
        public static int ColumnsFor(float contentW)
        {
            return Mathf.Max(1, Mathf.FloorToInt(
                (contentW - (PadL + PadR) + CellGapX + 0.001f) / (CellW + CellGapX)));
        }

        /// <summary>一行（坐标都是**行内相对**，逐值照 §A·2·3 的表 —— 那份表用的根尺寸正好是 750×100）。</summary>
        public static void Build(SocialView v, Transform content, SocialData.Member m, PxRect r, int rowNumber = -1)
        {
            var row = MenuDraw.Node(content, "Alliance Member Entry", r);
            // 🔴 **2026-10-27（E9 · 账 26③）**：原版 `AllianceMemberEntry.Initialize` 末尾
            //   `if (member.IsPlayer) foreach (var g in graphicsToChangeColorIfIsPlayer) g.color = isPlayerEntryColor;`
            //   （判据 `out_cpp2il_dev_ilspy/AllianceMemberEntry.cs:280-295`：那是个 `Graphic[]` 的 `color` 赋值）。
            //   ① 色值 = **prefab 序列化字段实读** `(0.15258681774139404, 0.48235294222831726, 0.0, 1.0)`
            //      （`bundle_menus_assets_all/MonoBehaviour_-4586463415933622350.json:44-49`；另两份实例同值）；
            //   ② 作用对象 = 那两颗 PPtr 反查出来的 `background` 与 `Image`（本函数建的同名两颗）。
            //   ⇒ `IsPlayer` 时这两颗的 tint 换成它，否则维持原色。⛔ 别把颜色乘一层（原版是 `=` 覆盖）。
            var bgTint = m.IsPlayer ? IsPlayerEntryColor : new Color(1f, 0.3596305f, 0f, 1f);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Social Submenu Variant.prefab` 2 颗 `background < Alliance Member Entry` 的 `m_Color` 逐位 = (1, 0.3596305, 0, 1)，sprite = `40K_dropdown_bg_0`）
            var stripTint = m.IsPlayer ? IsPlayerEntryColor : new Color(0.4811321f, 0.1822391f, 0f, 1f);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Social Submenu Variant.prefab` 2 颗 `Image < background < Alliance Member Entry` 的 `m_Color` 逐位）
            v.Nine(row, "40K_dropdown_bg", r, new Vector4(23f, 20f, 23f, 20f), "background", 0, bgTint);
            // `background/Image`（左侧那条深色竖带）+ 名次数字
            v.Rect(row, null, new PxRect(r.x1 + 2.24f, r.y1 + 2.52f, r.x1 + 47.54f, r.y1 + 97.59f),
                   "Image", 0, stripTint);
            var idxR = new PxRect(r.x1 + 2.52f, r.y1 + 2.56f, r.x1 + 47.04f, r.y1 + 97.34f);
            // 🆕 **2026-10-17（`A1024③`）**：原版 `member index` = **Asar**（`R_A1024_字体按用途普查.md` §2·5·1）
            var lbIdx = v.Text(row, idxR,
                   (rowNumber >= 0 ? rowNumber : m.Index).ToString(), Color.white, "member index", 40f, RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 3), 18f, wrap: false,
                   alignLeft: false, face: TmpFont.Face.LatinUi);   // A319 #10（原版 `Center`(2)）· 原版 `折行=0`
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `member index` = `对齐=Center/**Midline**`
            //   （同一份 dump；`Alliance Member Entry` 那一族 ⇒ **同名不同档**，与 `Individual rating value`
            //   那两族一样要**按祖先链各取各的**，见本文件头 `alignLeft` 表那一段）。
            MenuDraw.SetVAlign(lbIdx, Label.VAlign.Midline, idxR);
            // 头像（`Avatar Item Small`：Highlight + Border + Image ⇒ 层号 0/1/2）—— 立绘走 `CardArt.Cosmetics`。✅ 已复刻（2026-11-04 · B140 · 画序 1/2 原来对调致 Border 压死立绘（同 `AvatarTab.cs:443-451` 那 469 格全黑），已改回；断言 `Editor/B140_WQ_Assert.cs`）
            var av = new PxRect(r.x1 + 50.57f, r.y1 + 11.87f, r.x1 + 149.44f, r.y1 + 114.93f);
            var avn = MenuDraw.Node(row, "Avatar Item Small", av);
            v.Rect(avn, "Player_Avatar_selected", AllianceMemberRowAvatarGeo.HighlightRect(av),
                   "Highlight", RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 0), null, true);
            var imgC = MenuDraw.Node(avn, "Image Container", new PxRect(av.x1, av.y1, av.x2, av.y1 + 65.69f));
            v.Cosmetic(imgC, m.AvatarArt, AllianceMemberRowAvatarGeo.ImageRect(av), "Image", RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 2));
            v.Rect(avn, "Player_Profile_Border", AllianceMemberRowAvatarGeo.BorderRect(av),
                   "Border", RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 1), null, true);
            // 在线状态点 —— 🔴 **2026-10-31（`B106_W12` · AUD05 社交窗 §1·2 A26）：原版是【单颗 Image + 三档颜色】**，
            //   不是我们原来那两颗（绿 `40K_icon_status_online` / 红 `40K_icon_status_offline`）。
            //   判据（逐句）：`decomp_full/AllianceMemberEntry__Initialize.c:166-192` +
            //   `cpp2il/out_cpp2il_dev_ilspy/AllianceMemberEntry.cs:234-260`：
            //     `status = ChatGlobalManager.GetPlayerStatus(member.id)`；
            //     `Away(2)` ⇒ 黄 `(1, .9216, .0157, 1)` · `Connected(3)` ⇒ 绿 `(0, 1, 0, 1)` ·
            //     其余 ⇒ **透明 `(0,0,0,0)`**，**但 `member.IsPlayer` 那一行恒绿**。
            //   ⇒ **原版没有离线精灵**：那颗 Image 的 `m_Sprite` 实读 = `40K_icon_status_online`
            //     （`Assets/ChatMessageRow.prefab` 同族的 `Alliance Member Entry.prefab`：
            //      `m_Sprite: {guid: af6e51c13c75a6b48840fc2113df3597}`、`m_PreserveAspect: 1`、
            //      出厂 `m_Color (0, 1, 0.0736, 1)`），档位**只靠 tint** 区分。
            v.Rect(row, StatusArt, new PxRect(r.x1 + 52.90f, r.y1 + 68.33f, r.x1 + 75.46f, r.y1 + 97.35f),
                   "connection status", RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 3), StatusColorOf(m), true);
            var memNameR = new PxRect(r.x1 + 149.44f, r.y1 + 11.87f, r.x1 + 694.75f, r.y1 + 59.26f);
            var lbMemName = v.Text(row, memNameR, m.Name ?? "",
                   Color.white, "member name", 50f, RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 3), 18f, wrap: true, alignLeft: true);   // A319 #11（原版 `Left`(1)）· A258：原版 `折行=1`
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `member name` = `对齐=Left/**Midline**`（同一份 dump）。
            //   ⚠️ 同格的 `member role`（下一句）原版是 `Left/**Middle**` ⇒ **两行不同档**，⛔ 别一刀切。
            MenuDraw.SetVAlign(lbMemName, Label.VAlign.Midline, memNameR);
            v.Text(row, new PxRect(r.x1 + 149.44f, r.y1 + 59.26f, r.x1 + 495.52f, r.y1 + 98.56f), RoleText(m.Role),
                   new Color(0.887f, 0.887f, 0.887f, 1f), "member role", 41.45f, RowArtQueue(v, rowNumber >= 0 ? rowNumber : m.Index, 3), 18f, wrap: true,
                   alignLeft: true);   // A319 #12（原版 `Left`(1)）· A258：原版 `折行=1`
            // 两处评级（`VerticalLayoutGroup` 里上下两行，各 46.5 高）
            // 🔴 2026-10-12（A391）：两颗的【折行**不同档**】—— Draft `折行=1` / Ranked `折行=0`
            //    （判据与理由 → `Rating` 的头注释，⛔ 别在这儿抄第二份）。
            Rating(v, row, r, 3.36f, "Draft Rating", "40k_battle_Win_Skull", m.DraftRating, rightPivot: false, wrap: true);
            Rating(v, row, r, 49.86f, "Ranked Rating", "40k_UI_icon_ranked_Skirmish", RankedRatingText(m), rightPivot: true, wrap: false);
            v.Hit(row, "Hit", r, 3, () => OpenMemberOptions(m, r));
        }

        /// <summary>点成员那一行 ⇒ **开成员选项弹窗**。
        /// <para>原版链路：`AllianceMemberList.HandleMemberClick(member, memberTransform)` 只是转发
        /// `OnMemberClicked` → 订阅方 `AllianceView.OnMemberClicked`（`AllianceView.cs:595-612`）=
        /// `WindowsManager.OpenWindow(memberOptionsPopup, member)` + 把窗摆到那一行。</para>
        /// <para>🔴 **2026-10-25（N9 · 账 30/99）**：那扇窗（22 节点）与入口
        /// `WindowsManager.OpenAllianceMemberOptions` **早就建好了**，但**游戏内一直没有调用点**
        /// —— 成员行点击只 `Say` ⇒ 那扇窗永远打不开。本轮接上。</para>
        /// <para>⚠️ **两处本地拿不到**（如实记，⛔ 不编）：
        /// ① ~~`MemberView.Role` 是 int、我们的 `Member.Role` 只有显示串 ⇒ 传 0~~ ——
        ///    🔴 **2026-10-27（E9 · 账 30①）已补**：`SocialData.Member` 新增 **`RoleId`**（int，
        ///    `GroupRole` 0..3）⇒ 这里传 `m.RoleId`；`MyRole` 走 `SocialData.SelfRoleId()`
        ///    （原版 `CurrentPlayerCache.role`；没数据时 0 = 最低档，与原版「无数据」等价）；
        /// ② ~~`IsFriend` 没有数据源~~ —— 🔴 **同日已接**：`SocialData.IsFriend(m.Id)`
        ///    （全仓唯一一份，`ChatPanel.IsFriend` 也转调它）；`Member.Id` 早在 C5 批就有了；
        /// ③ ~~原版还会把窗**摆到那一行旁边**（`memberTransform.position` + 一次 `anchoredPosition` 重算）——
        ///    我们的窗只有 `RootRect(anchor)` 那条算式、**没有「已建好后按锚点重排」的口**
        ///    （那口在 `AllianceMemberOptionsPopup.cs` / `WindowsManager.cs`，**不在本批白名单内**）⇒ 仍居中。~~
        ///    🔴 **2026-10-28（B89-E22 · 账 30③）已补**：`AllianceMemberOptionsPopup.SetAnchor(Vector2?)`
        ///    就是那个「已建好后按锚点重排」的口（内部复用同一份 `RootRect(anchor)` 重建，⛔ 不是另一套平移算式）。
        ///    🆕 **2026-12-27（会话454）订正**：原版落点**不是行中心** —— 反汇编 `AllianceView.OnMemberClicked`（RVA 0x7AFD20）：
        ///    `transform.position = memberTransform.position` 之后把 `anchoredPosition.y` 再减 `memberRect.height × 0.5`；
        ///    本窗 pivot=(0.5,0) ⇒ **整窗底边中点落在被点成员行的底边中点**（行内 x 取行中心）。
        ///    现在传 `AnchorForRow(rowRow)`；旧代码传行中心、而 `RootRect` 又把窗绕锚点竖直居中 ⇒ 落点偏低半行。</para>
        /// <para>⇒ 因此 `Promote / Demote / Kick` 三颗（要 `outrank = SameGroup &amp;&amp; Role &lt; MyRole`）
        /// 只在**真有 role 数据**时才出现；`Quit` 只在「点的是自己」时出。这是「只知道这些」时的诚实子集。</para></summary>
        static void OpenMemberOptions(SocialData.Member m, PxRect rowRow)
        {
            var mv = new AllianceMemberOptionsPopup.MemberView
            {
                Name = m != null ? (m.Name ?? "") : "",
                Id = m != null ? m.Id : null,   // 🆕 会话446：本地权威写操作按 GroupMember.id 定位目标
                // 🆕 2026-10-27（E9 · 账 30①）：`Role` 改吃 **数值** `Member.RoleId`
                //   （原版 `AllianceMemberOptionsPopup.MemberView.Role` = `GroupMember.role`，int）。
                //   原来恒传 0 ⇒ `outrank = SameGroup && Role < MyRole` 恒假 ⇒ Promote/Demote/Kick 永远不出。
                Role = m != null ? m.RoleId : 0,
                IsSelf = m != null && m.IsPlayer,
                // 🆕 2026-10-27（E9 · 账 30②）：`IsFriend` 接上**唯一那份**好友判定
                //   （`SocialData.IsFriend(id)`，原版 `FriendsData.IsFriend(playerId)`；`ChatPanel` 也转调这里）。
                //   ⚠️ 本地好友表恒空 ⇒ 判据恒「查不到 ⇒ Add as a friend 可点」；真数据来了自己生效。
                IsFriend = m != null && SocialData.IsFriend(m.Id),
                SameGroup = true,
                // 🆕 2026-10-27（E9 · 账 30①）：`MyRole` 见 `SocialData.SelfRoleId()`（原版
                //   `AlliancesManager.controller.CurrentPlayerCache.role`）。默认 0 ⇒ 与原版「无数据」等价。
                MyRole = SocialData.SelfRoleId(),
                // ⚠️ 会话446：权限判据仍是 `outrank = SameGroup && Role < MyRole`；`Role` 吃的是**成员 DTO 的 RoleId**
                //   （投影时由本地权威仓库写回）；`IsFriend` 仍走 `SocialData.IsFriend(m.Id)`（核心好友域维护）。
            };
            var win = WindowsManager.OpenAllianceMemberOptions(mv);
            // 🆕 2026-10-28（B89-E22 · 账 30③）：把窗摆到**被点的那一行**上
            //   （原版 `OnMemberClicked`：先 `position = 行位置`，再把 `anchoredPosition.y` 减行高一半）。
            //   🆕 会话454：落点 = 行底边中点（原版 pivot(0.5,0) 的窗底边贴住行底边）—— 算式只在 `AnchorForRow` 一处。
            if (win != null) win.SetAnchor(AllianceMemberOptionsPopup.AnchorForRow(rowRow));
            Debug.Log("[Alliance] 点成员行 ⇒ 开 `AllianceMemberOptionsPopup`（原版 `AllianceView.OnMemberClicked`），"
                    + "并把窗摆到那一行（`SetAnchor`）。`Role`/`IsFriend` 本地无数据 ⇒ "
                    + "权限那三颗（Promote/Demote/Kick）不会出现。"
                    + (win == null ? "⚠️ 窗没开出来" : ""));
        }

        /// <summary>一处评级：`Main Icon` + `Individual rating value`（**右对齐**）。
        /// ⚠️ 上下两块的 `Main Icon` 的 pivot **不同**（上 `(.5,.5)`、下 `(1,.5)` ⇒ 下那块是贴右的），
        /// 逐值照 §A·2·3 第 474/478 行。
        /// <para>🔴 **2026-10-12（A319 #13）：右对齐要【自己接一下】** —— `SocialView.Text` 那个口
        /// 只有「左对齐 / 居中」两档（见 `Shell/SocialWindow.cs` 的 `alignLeft`），原版这里却是
        /// **`Right`(4)**（`Alliance Member Entry > {Draft,Ranked} Rating > Individual rating value`，
        /// `m_HorizontalAlignment = 4`；原始 JSON 实读 `MonoBehaviour_-6736837615115902813.json` /
        /// `…_5962791513722300338.json`）⇒ 照先例在 `Text(...)` **之后**另接 `MenuDraw.AlignRight(lb, tr)`
        /// （先例 = `Shell/ProfileTab.cs` 的 `Consecutive login days`：同样传 `alignLeft: false`
        /// 再 `AlignRight`）。⚠️ `alignLeft: false` 那一句**保留**（两个动作各管一半：
        /// 前者不调 `AlignLeft`，后者按矩形右缘摆）—— ⛔ 别只留一句。</para>
        /// <para>🔴 **2026-10-12（A391）：两颗的【折行】不是同一档 —— 新增 `wrap` 形参**。
        /// 原版：`Draft Rating/Individual rating value` = **`折行=1`** · `Ranked Rating/…` = **`折行=0`**
        /// （判据 = 本件亲跑 `python 工具/menu_dump.py bundle_menus_assets_all --rt 6030421012472178610
        /// --depth 6 --md`，两行的「折行=」列逐字 `折行=1` / `折行=0`；原始 JSON 实读、并**核过各属哪一行**
        /// —— `Draft Rating` 的三个子件里有 `RectTransform_-3889825537448877917` ⇒ MB
        /// `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-6736837615115902813.json`
        /// （`m_TextWrappingMode = 1`）；`Ranked Rating` 的子件里有 `RectTransform_-5810472960067917902`
        /// ⇒ MB `…/MonoBehaviour_5962791513722300338.json`（`= 0`）。两份的
        /// `m_HorizontalAlignment = 4`(Right) / `m_VerticalAlignment = 4096`(Midline) 同值）。
        /// 🔴 **原来两个调用点共用一句 `wrap: true`，那句 inline 注释写的「A258：原版 `折行=1`」
        /// 只对 Draft 那一颗成立**（Ranked 那一颗是**真偏离**）。**错因**：A258 按「这一族的
        /// `Individual rating value` 都长一样」推的，而原版这一族里**同名不同档**
        /// —— 同一份 dump 里 `member name` / `member role` 是 `1`、`member index` 是 `0`
        /// （铁律 5·c「一个值 ≠ 全部情况」；同一坑的另一面见本文件 `Toggle` 上方那张 13 处对齐表）。
        /// ⚠️ **`wrap` 与 `rightPivot` 是两个独立的原版属性**（这里只是恰好一起变）⇒ 各传各的，
        /// ⛔ **别拿 `rightPivot` 去推折行档**（那会把两件事绑死、下一个人看不出它们是两件）。</para>
        /// <para>🔴 **顺序（H35 §三·2 的先例，⛔ 别改）**：折行必须在**对齐之前**落定 ——
        /// `SocialPage.Text` 内部就是 `TextBox` → `SetWrapping(false)` →（`alignLeft` 那一档）
        /// （`Shell/SocialWindow.cs` 那两句的次序注释），而本函数的 `MenuDraw.AlignRight(lb, tr)`
        /// 排在 `v.Text(...)` **之后** ⇒ 「先折行、后对齐」天然成立
        /// （`Label.AlignRightOn` 是按**当时的 `WorldW`** 反推位置的 ⇒ 反过来写会偏 `(旧宽−新宽)/2`）。
        /// **加 `wrap` 形参不改这个次序**：两颗仍然是 `Text(...)` 之后再 `AlignRight`。</para>
        /// ⚠️ **今天这一改的可见差**：Ranked 那一格原版矩形 **130** 宽、值传的是名字里的 `"32"`（自检夹具）
        /// 或数据 —— 短串下折行档**画面上同形**；改的是**声明**（真值档），并让断言能咬住它
        /// （`Label.WrappingMode` 直接报原版原文的 `0`/`1`；断言**待接线** —— 落点与现成文案写在
        /// `资料/普查产出_1012/H39_口径与折行文案.md` §五·1，⛔ 本件改不了 `Editor/*`）。</summary>
        static void Rating(SocialView v, Transform row, PxRect r, float dy, string name, string art,
                           string value, bool rightPivot, bool wrap)
        {
            float x1 = rightPivot ? r.x1 + 610.18f : r.x1 + 675.18f;
            v.Rect(row, art, new PxRect(x1, r.y1 + dy, x1 + 65f, r.y1 + dy + 46.5f), name + "/Main Icon", 2, null, true);
            var tr = new PxRect(r.x1 + 610.18f, r.y1 + dy, r.x1 + 740.18f, r.y1 + dy + 46.5f);
            var lb = v.Text(row, tr, value ?? "",
                            Color.white, name + "/Individual rating value", 42f, 3, 18f, alignLeft: false, wrap: wrap);
            if (lb != null) MenuDraw.AlignRight(lb, tr);   // A319 #13：原版 `Right`(4)
            // 🆕 **2026-10-16（A712 阶段 2）**：原版 `{Draft,Ranked} Rating/Individual rating value`
            //   = `对齐=Right/**Midline**`（两颗同档；判据 = `AllianceMemberVariant --depth 20` 那一份 dump ——
            //   ⚠️ 与**上面页内**那两颗同名的 `{Alliance,Draft} Rating Display/Individual rating value`
            //   （`Left/Midline`）是**同名不同档**，见本文件头那张表：横向取 `Right`、纵向**两颗都是 `Midline`**）。
            //   ⚠️ `lb` 可能是 null（`v.Text` 在裁切整块在框外时会不建）⇒ 这里必须带判空。
            if (lb != null) MenuDraw.SetVAlign(lb, Label.VAlign.Midline, tr); if (lb != null) lb.SetSmallScreenFontSizes(45f, 0f);   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：`Alliance Member Entry ▸ Ratings ▸ {Ranked,Draft} Rating` = 45/0）

            // 🔴 **2026-10-25（E4 · 账 60①）：`disableIfZero`**。原版 `AllianceRatingDisplay.Initialize`
            //   （`AllianceRatingDisplay.cs:15-60` 的方法体头两句）：
            //   `if (disableIfZero && value == 0) { gameObject.SetActive(false); return; }`
            //   —— 两处调用点**都传 `true`** ⇒ **值 0 时整块评级关掉**（不是画个空字）。
            //   我们原来恒画「图标 + 空字」⇒ 零值成员行上多出两块浮空图标（账 60①）。
            //   ⚠️ 我们的值是**显示串**（`DraftRating` / `RankedRating`）：`null` / 空串 / 能解析成 0 的串
            //      一律按「值 == 0」处理（`int.TryParse` 失败但串非空 ⇒ 当真值显示，⛔ 不猜）。
            bool zero = string.IsNullOrEmpty(value);
            if (!zero)
            {
                int parsed;
                zero = int.TryParse(value.Trim(), out parsed) && parsed == 0;
            }
            if (zero)
            {
                // 节点照建、只是关掉（原版也是先建后 `SetActive(false)`；自检按节点名找得到 ——
                // `MenuCheck.FindChild` 走 `GetComponentsInChildren<Transform>(true)`，含 inactive）。
                // ⚠️ 这一族两个子件的**节点名里带斜杠**（`"Draft Rating/Main Icon"` /
                //    `"Draft Rating/Individual rating value"`）⇒ `Transform.Find` 会把斜杠当**路径分隔**、
                //    永远找不到 ⇒ 只能逐个子件**按整名精确比**。
                string iconName = name + "/Main Icon", valName = name + "/Individual rating value";
                for (int i = 0; i < row.childCount; i++)
                {
                    var c = row.GetChild(i);
                    if (c.name == iconName || c.name == valName) c.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>成员列表的**排序视图**（原版 `AllianceMemberList.Initialize`）：
        /// `OrderByDescending(m =&gt; m.Rating)` —— **评分高的在前**，行号取**排序后的序号（1 起）**。
        /// <para>🔴 **2026-10-25（N9 · 账 31）**：我们原来直接吃 `SocialData.Members` 的**存储序**、
        /// 行号印的是 `Member.Index` ⇒ 两条都不对。</para>
        /// <para>⚠️ 原版用的是 LINQ `OrderByDescending` ⇒ **稳定**（同分保持原相对次序）。
        /// `List.Sort` 是**不稳定**的 ⇒ 这里显式用「同分比原下标」的比较器，
        /// ⛔ 别图省事改成 `src.Sort(...)`（会让同分成员的行序在两次重建之间跳）。</para>
        /// <para>⚠️ `Member.Rating` 是**数值评分**（原版 `GroupMember.Rating`，int）；行里印的
        /// `DraftRating` / `RankedRating` 只是**显示串**，不能拿来排序。</para></summary>
        public static System.Collections.Generic.List<SocialData.Member> SortedMembers()
        {
            var src = SocialData.Members;
            int n = src.Count;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            System.Array.Sort(order, (x, y) =>
            {
                int c = src[y].Rating.CompareTo(src[x].Rating);
                return c != 0 ? c : x.CompareTo(y);
            });
            var list = new System.Collections.Generic.List<SocialData.Member>(n);
            for (int i = 0; i < n; i++) list.Add(src[order[i]]);
            return list;
        }

        /// <summary>行里 `member role` 那一格的文字。
        /// 判据（逐句现读 `AllianceMemberEntry.cs:159-230` 的 `Initialize`）：
        /// `string term = "SocialMenu/Alliances/Role/" + member.role.ToString();` →
        /// `playerRole.text = LocalizationManager.GetTranslation(term, …)` ——
        /// 原版那一格印的是 **`GroupRole` 枚举名的词条**，不是原始串。
        /// <para>🔴 **2026-10-25（E4 · 账 26①）**：我们原来直接把 `Role` 原串印出去。
        /// 现在：`Role` **恰好是那 4 个枚举名之一**（`Member` / `Moderator` / `Admin` / `Leader`，
        /// 判据 = 官方本地化表里 `SocialMenu/Alliances/Role/*` 的 4 条：`…/Member` `…/Moderator`
        /// `…/Admin` `…/Leader`）⇒ 走 `Loc.T`；否则**原样印**（我们的 `Role` 是显示串，
        /// prefab 出厂样例是 `Alliance Master`，与那 4 个枚举名不是一套词汇 ⇒ ⛔ 不给它硬套前缀）。</para></summary>
        public static string RoleText(string role)
        {
            if (string.IsNullOrEmpty(role)) return "";
            switch (role)
            {
                case "Member": case "Moderator": case "Admin": case "Leader":
                    return Loc.T("SocialMenu/Alliances/Role/" + role);
                default:
                    return role;
            }
        }

        // ============================================================ 🆕 2026-10-31（`B106_W12`）：成员在线三档
        //   🔴 判据（逐句）→ `decomp_full/AllianceMemberEntry__Initialize.c:166-192` +
        //     `cpp2il/out_cpp2il_dev_ilspy/AllianceMemberEntry.cs:234-260`（同一段两种读法，结论一致）：
        //       `ChatPlayerStatus s = ChatGlobalManager.GetPlayerStatus(member.id);`
        //       `Away(2)`      ⇒ awayColor      = (1, 0.9216, 0.0157, 1)      // 常量 `_DAT_1834b3040`
        //       否则 `Connected(3)` ⇒ connectedColor = (0, 1, 0, 1)           // 常量 `_DAT_1834b2c00`
        //       否则（Default 0 / Disconnected 1 / 其它）⇒ `member.IsPlayer ? connectedColor : (0,0,0,0)`
        //     ⚠️ 注意「自己恒绿」只落在**最后那一支**里 —— 自己若是 `Away` 依旧是黄（照抄，⛔ 别改写成无条件绿）。
        public const int StatusDefault = 0, StatusDisconnected = 1, StatusAway = 2, StatusConnected = 3;

        /// <summary>原版那颗 Image 的图（`m_Sprite` 实读；**原版没有 offline 精灵**）。</summary>
        public const string StatusArt = "40K_icon_status_online";

        public static readonly Color StatusAwayColor = new Color(1f, 0.9216f, 0.0157f, 1f);
        public static readonly Color StatusConnectedColor = new Color(0f, 1f, 0f, 1f);
        public static readonly Color StatusNoneColor = new Color(0f, 0f, 0f, 0f);

        // 🔶 自己设计（非原版）：成员的**在线状态表** · 原版由远端聊天/在线服务下发
        //   （`ChatGlobalManager.GetPlayerStatus(id)`），关服后本地永远拿不到 · 调度台 2026-10-31 裁定。
        //   形状照原版：按 `member.id` 查、取 `ChatPlayerStatus` 的 0..3；表里没有就落到**唯一兜底口径**
        //   `SocialData.ResolveStatus`（⚠️ 2026-10-31 订正：现**优先 `Member.Status`**，`Online` 只作兜底）。
        static readonly System.Collections.Generic.Dictionary<string, int> _presence =
            new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>🔶 自己设计（见上）：喂一条在线状态（`StatusDefault/Disconnected/Away/Connected`）。
        /// 生产路径上今天**没有调用方**（本地没有在线服务）；自检用它验 Away 那一档。</summary>
        public static void SetPresence(string memberId, int status)
        {
            if (string.IsNullOrEmpty(memberId)) return;
            _presence[memberId] = status;
        }

        /// <summary>🔶 自己设计（见上）：清空在线状态表（自检跨用例隔离；原版无此口）。</summary>
        public static void ClearPresence() { _presence.Clear(); }

        /// <summary>这一行的原版 `ChatPlayerStatus`（0..3）。先查 `_presence`（自检钩子，生产无调用方）；查不到 ⇒ 落到唯一兜底口径 <see cref="SocialData.ResolveStatus"/>（⚠️ 2026-10-31 起**优先 `Member.Status`**，`Online` 只作兜底）。</summary>
        public static int StatusOf(SocialData.Member m)
        {
            if (m == null) return StatusDefault;
            int st;
            if (!string.IsNullOrEmpty(m.Id) && _presence.TryGetValue(m.Id, out st)) return st;
            return SocialData.ResolveStatus(m);   // 唯一兜底口径（Member.Status 四档优先，Online 只作兜底，且会出声一次）
        }

        /// <summary>这一行状态点的 tint（原版三档色；`StatusOf` 的取值 → 颜色的**唯一一份**映射）。</summary>
        public static Color StatusColorOf(SocialData.Member m)
        {
            if (m == null) return StatusNoneColor;
            int st = StatusOf(m);
            if (st == StatusAway) return StatusAwayColor;
            if (st == StatusConnected) return StatusConnectedColor;
            // 原版最后一支：其余状态一律透明，**只有「自己」那一行例外（恒绿）**。
            return m.IsPlayer ? StatusConnectedColor : StatusNoneColor;
        }
    }

    /// <summary>联盟两个页（`AllianceMemberTab` 的 `{General,Trophies}` 与 `AllianceSearchTab` 的
    /// `{Join,Create}`）**共用的页签底图九宫格** —— 2026-10-18（`P1_弹窗排版_卡组卡牌.md` §八 #3）收口。
    ///
    /// <para>🔴 **判据 = 贴图自己的 `m_Border`**（`d:/2/新解包资源/assets_full/sharedassets0/Sprite/` 逐张现读）
    /// ＋ prefab 的 `m_PixelsPerUnitMultiplier = 1.5`（`menu_dump.py bundle_menus_assets_all
    /// "AllianceMemberVariant" --depth 12` 那两行页签都印着 `九宫… | Sliced … ppuMul=1.5`）：
    /// · `40K_tab_button` **489×79** · `m_Border = (183, 0, 128, 29)`
    /// · `40K_tab_button_overwindow` **489×97** · `m_Border = (188, 0, 99, 30)`</para>
    ///
    /// <para>🔴 **两张图各一份 border**（不是同一份值的复制）：原版 `Image.Type = Sliced` 切的是**当前那张
    /// sprite 自己的** `m_Border`，而 `EverguildToggle` 换 sprite 时 uGUI 会**重新切一遍**
    /// ⇒ 我们换图也必须**重建**九宫格（只 `SetTexture` 的话角块仍按旧 border 切，端帽比例错）。</para>
    ///
    /// <para>⚠️ **别把 `border` 与 `borderOutPx` 混为一谈**：`MenuDraw.Nine` 的 `border` 收**贴图 px**，
    /// `m_PixelsPerUnitMultiplier` 走 `borderOutPx`（= `border ÷ 1.5`，判据 → `ImageQuad.CreateNineSlice`
    /// 的同名参数注释）。⚠️ 本工程里页签底图**只有这一份九宫格参数**，⛔ 别在调用点再抄一遍数值。</para></summary>
    internal static class AllianceTabBg
    {
        static readonly Vector4 BorderOff = new Vector4(188f, 0f, 99f, 30f);   // 40K_tab_button_overwindow · 489×97
        static readonly Vector4 BorderOn = new Vector4(183f, 0f, 128f, 29f);   // 40K_tab_button · 489×79
        /// <summary>两张页签底图的 `m_PixelsPerUnitMultiplier`（prefab 实读 = 1.5）。</summary>
        const float PpuMul = 1.5f;

        /// <summary>把一颗页签的底图（重）建成九宫格 —— 节点名仍是 `Image`（照原版子件名），挂在页签节点下。
        /// <param name="on"/> = 原版那颗 `EverguildToggle.m_IsOn`：决定取哪张 sprite / 哪份 border / 哪个染色。
        /// 旧的那一层会先被撤掉（`MainMenuSubmenuWindow.DestroySafe` —— 批处理下自动走 `DestroyImmediate`）。</summary>
        internal static void Build(SocialPage page, Transform node, PxRect r, bool on,
                                   string onArt, string offArt, Color onCol, Color offCol, int qOff)
        {
            if (page == null || node == null) return;
            // 先撤掉旧的底图层（可能不止一层：运行时 `Object.Destroy` 到帧末才真销毁 ⇒ 按名字全清一遍）
            for (int i = node.childCount - 1; i >= 0; i--)
            {
                var ch = node.GetChild(i);
                if (ch != null && ch.name == "Image") MainMenuSubmenuWindow.DestroySafe(ch.gameObject);
            }
            var tex = page.Win != null ? page.Win.Art(on ? onArt : offArt) : null;
            if (tex == null)
            {
                // 红线：不许静默失败 —— 图取不到就说出来（`Win.Art` 已把它记进 `MissingArt`）
                SocialPage.Say("[Social] 页签底图取不到：" + (on ? onArt : offArt) + " ⇒ 那一层不画");
                return;
            }
            var border = on ? BorderOn : BorderOff;
            MenuDraw.Nine(node, tex, r, border, tex.width, tex.height, page.Q + qOff,
                          on ? onCol : offCol, true, "Image", border / PpuMul);
        }
    }

    // ==================================================================
    //  下拉的**展开面**（原版 `TMP_Dropdown` 的 `Template` 子树）
    // ==================================================================

    /// <summary>一个**可展开**的下拉（合上面 + `Template` 列表 + 选中语义）。
    /// <para>🔴 **判据（2026-10-28 `B90-N5` 现读，全部来自 prefab，⛔ 不是猜的）**：</para>
    /// <para>**几何** —— `资料/普查产出_0927/社交_联盟与好友页.md` 的 `Template` 子树（act T 那份 `:284-300`，
    /// 建盟页那份 `:191-205` 同值；两处的「field → list」相对关系**逐项相同**）：</para>
    /// <list type="bullet">
    /// <item>`Template`（列表根）= 250×573.96 的框，**挂在 field 上**：`list.x1 = field.x1`、
    ///   `list.x2 = field.x2 − 5`、`list.top = field.center.y + 22`
    ///   （判据：`m_AnchorMin/Max (0,0.5)-(1,0.5)` + `m_Pivot (0.5,1)` + `m_AnchoredPosition (−2.5,−22)` +
    ///   `m_SizeDelta (−4.9998, 573.96)`；两处实值 = `1130.90,262.11→1375.90,836.07` / `1129.90,235.32→1374.90,809.28`）。</item>
    /// <item>`Viewport` 宽 = **两档**（原版 `m_VSliderExpand` 成立）：**不滚动 ⇒ 撑满列表宽**（245）；**要滚动 ⇒ 列表宽 − 17**（那 17 = `Scrollbar` 宽 **20** + `m_VerticalScrollbarSpacing` **−3**）。⚠️ prefab 里 `m_SizeDelta.x = −17` 只是**序列化那一帧**的值，运行期由 `SetLayoutHorizontal` 改写。</item>
    /// <item>`Item` 高 **40.8707**（`m_SizeDelta (0, 40.8707)`），条目自顶向下紧排（uGUI `Dropdown.AddItem` 的
    ///   `anchoredPosition = (0, −i·itemHeight)`）。</item>
    /// <item>`Item Label` 相对 Item：`x1+20 / x2−10 / y1+1 / y2−2`（由 `m_AnchorMin/Max (0,0)-(1,1)` +
    ///   `m_SizeDelta (−30,−3)` + `m_AnchoredPosition (5,−0.5)` 解出，**与实值 `1149.90…1347.90` 对得上**）；
    ///   字号 **30** · `auto[18~40]` · 色 `(0.783,0.783,0.783,1)` · `Left/Midline` · 折行=1。</item>
    /// <item>`Item Background` = 整条 Item，`40K_dropdown_item`（717×92，Simple 不切片）。</item>
    /// </list>
    /// <para>**列表高度**：`min(选项数, 14) × 40.8707` —— 14 = `floor(573.96 / 40.8707)`，即 prefab 那份
    /// `Template` 框**自己装得下的行数**（uGUI `Dropdown.Show()` 就是按 `itemHeight × 可见行数` 改
    /// `m_Template.sizeDelta.y`）。我们的两张表（语言 14 / 隐私 2）**都 ≤ 14** ⇒ **内容永不滚动**。</para>
    /// <para>**滚动**（✅ 2026-11-05 `B143-W5` 补建 —— ⛔ 别再按旧口径说「不建」）：原版 `Template` 上带
    /// `ScrollRect` + 子件 `Scrollbar ▸ Sliding Area ▸ Handle`，我们已照建并接上 `MenuScroll`（几何与字段见类尾
    /// `BuildScrollbar`）；今天 `Content` 高 == `Viewport` 高 ⇒ `m_VerticalScrollbarVisibility 2` 把它整根关着。</para>
    /// <para>🔴 **`Item Checkmark`（2026-11-01 `B-229` 补建）**：原版是 `Item` 的**第三颗子件**
    /// （顺序 = `Item Background` → `Item Checkmark` → `Item Label`），组件 = `Image`：
    /// `m_Sprite` = Unity **内置** `Checkmark`（`m_FileID 15 / m_PathID 6419449077939965772`；图 40×40）·
    /// `m_Type 0`(Simple，**拉伸**) · `m_PreserveAspect 0` · `m_Color (1,1,1,1)`；
    /// RT：`anchorMin/Max (0, 0.5)` · `pivot (.5,.5)` · `m_AnchoredPosition (10, 0)` · `m_SizeDelta (20, 20)`
    /// ⇒ **实绘 20×20、中轴 = 行左起 10**（正好落在 `Item Background` 与 `Item Label` 左内缩 20 之间，
    /// **与字不重叠**）。判据 = `d:/2/新解包资源/assets_full/bundle_menus_assets_all/` 的
    /// `RectTransform_8469044752002744230.json` + `MonoBehaviour_471234375723155366.json`（2026-11-01 现读；
    /// ⚠️ `battlearena1` 那份 `Item` **逐值相同**，见 `Battle/SettingsPanel.cs` 的 `LstChkS / LstChkCx`）。
    /// 它是原版 `Toggle`（`MB -4426061888752746586`）的 `graphic` —— `Toggle.isOn` 决定它显隐，
    /// **`isOn` 跟的是 `_value`（当前值）而不是 `_selRow`（选中行）** ⇒ 那条「按下别的行、却没点成」的路上，
    /// 底图（`_selected`）挪走了、勾**仍留在当前值那一行**（= 原版就长这样）。</para>
    /// <para>🔶 **自己设计（非原版）：勾的贴图用 `40K_settings_icon_checkmark`（66×51）替 Unity 内置 `Checkmark`** ——
    /// 为什么必须自定：那颗内置图**本地 `Resources/` 里没有导入**（运行时只走编辑器
    /// `AssetDatabase.GetBuiltinExtraResource&lt;Sprite&gt;("UI/Skin/…")`，打包后取不到；`assets_full` /
    /// 全盘按名字也搜不到一份可用 PNG）。⇒ **沿用既定替代口径**（不是本轮新挑的）：
    /// `Shell/SettingsWindow.cs:752-753` 与 `Battle/SettingsPanel.cs:730-733` 两处同名的那颗勾早就换成了这张，
    /// 本轮照同一条。拉伸方式照原版 `m_PreserveAspect = 0`（Simple 拉伸），与那两处一致。</para>
    /// <para>🔶 **自己设计（非原版）**：**哪个状态配哪张图** —— `_selected` 标当前值、`_hover` 标悬停、
    /// 其余 `40K_dropdown_item`。为什么必须自己定：原版那三张图的切换写在 `Toggle` 的
    /// `m_SpriteState` / `m_Colors` 里，**本机那份 dump 对 `Item` 只给了 `Toggle ; isOn=1`、没给这两组字段**
    /// （普查 `:297` 那一行的「字段:」列是空的）⇒ 判据拿不到。裁定：调度台 2026-10-28（`B90-N5` 授权「必要时自行决策」）。</para>
    /// <para>**开合行为**（uGUI `Dropdown` 的标准机制，原版就是它）：
    /// 点合上面 ⇒ 展开；展开时点**任何别处** ⇒ 只收起（`Dropdown.CreateBlocker()` 造一块**全屏挡板**，
    /// 那块挡板吃下这一下、不传给底下的控件）；点某一条 ⇒ 记住值 + 收起 + 写合上面的字。
    /// 挡板与列表都是 **field 的子节点** ⇒ 离开编辑态（`SetActive(false)`）时**连挡板一起失效**
    /// （`PointerLayer.HitQuad` 里 `activeInHierarchy` 那一关，见它 ③）。</para></summary>
    public sealed class AllianceDropdownBox
    {
        // ---- 几何（逐值见类头；单位 = 设计 px、y 向下）----
        public const float ItemH = 40.8707f;
        public const float ListTopGap = 22f;        // list.top = field.cy + 22
        public const float ListWidthLoss = 5f;      // list 宽 = field 宽 − 5
        public const float ScrollbarW = 17f;        // `SbW 20 + SbSpacing −3`；**只有要滚动时** item 宽才 = list 宽 − 它（不滚动撑满，见 `BuildList` 的 `needBar`）
        public const int MaxVisibleRows = 14;       // floor(573.96 / 40.8707)
        /// <summary>✅ 已复刻（2026-11-04 · B142-E31）：`Content` 模板高 **41.7226** − `Item` 高 **40.8707** = **0.8519**
        /// （`Social Submenu Variant.prefab` 的 `Content` `m_SizeDelta.y = 41.7226`）—— 原版 `Show():926-932` 的内容高 =
        /// `n × 40.8707 + 0.8519`，首行/末行各让 `ItemGap/2 = 0.426`（`TMP_Dropdown.cs:842-843` 的 `offsetMin.y` / `offsetMax.y`）。
        /// ⚠️ 与 `Battle/SettingsPanel.LstItemGap` / `Shell/SettingsWindow.LstItemGap` **同一个数**（三处下拉同源）。</summary>
        public const float ItemGap = 0.8519f;

        // ---- 渲染队列（🔴 **绝对档**，理由见下）----
        //   ⚠️ 这里**不走** `SocialView.*` 的 `QOff + qOff`：那个偏移是**私有**的（`SocialView.QOff` 是
        //   `protected abstract`），而本类要给自检/两个宿主页共用 ⇒ 用绝对档并把区间钉死。
        //   📌 区间 = **3331–3334**（`SocialWindow` 那张层带地图里 3327–3399 是空的；必须在页带 3200–3209
        //   与奖杯格 3210–3299 **之上**，否则展开的列表会被同一页的东西压住）。
        const int QBlocker = 3331;      // 全屏挡板（**必须**低于条目命中档，否则点不动条目）
        const int QListBg = 3332;
        const int QItemBg = 3333;
        const int QItemText = 3334;

        /// <summary>下拉项（`Item`）的选中图 —— 原版 `m_SpriteState.m_SelectedSprite`。
        /// ✅ 已复刻（2026-11-04 · B141-W70 · W129 5-07）：判据 = `Social Submenu Variant.prefab` 的
        /// **6 个 `Item` 模板**逐颗现读 = `{fileID: 21300000, guid: 9c5732feaf7e3b141a4c76f00cacfc0b}`
        /// → guid 反查切片名 = **`40K_dropdown_item_selected`**（`Resources/Art/ui_deck/` 里取得到）。
        /// ⚠️ 它与 `ItemArtName` 的「选中行」底图**同一张**，但语义两回事（`Selectable.currentSelectionState`
        /// vs 我们的 `_selRow`）⇒ `BindRow` 里**按 `selectedArt:` 显式传**，⛔ 别用 `ItemArtName` 顶替。
        /// 🔴 **合上面那两颗九宫格下拉框（原版 `_field_opened`）的接线**：W70 当初按「`BindNine` 会压扁九宫格中段」
        /// 暂缓，那个机制缺陷已在 `WindowButton.SetOn` 修掉（九宫格子块只换图、比例留在各自那一格）
        /// ⇒ `B141-W81` 已接上（见 `Create` 末尾）。</summary>
        public const string ItemSelArt = "40K_dropdown_item_selected";

        static readonly PxRect FullR = new PxRect(0f, 0f, 1920f, 1080f);

        readonly Transform _field;
        readonly PxRect _fieldR;
        readonly string[] _options;
        readonly System.Action<int> _onChanged;
        readonly System.Func<string, Texture2D> _art;
        readonly Label _caption;
        // 合上面那两对「合上 / 展开」的图**各建一份、按开合切 `SetActive`**（⛔ 不换纹理）：
        //   九宫那张是 `CreateNineSlice` 的 9 颗子件（`MenuDraw.Nine` 返回 `GameObject`，不是单颗 quad），
        //   逐颗换纹理会把切片拆散；而两版贴图**同尺寸**（727×102 / 46×19）⇒ 各建一份最省事也最不容易错。
        readonly GameObject _bgClosed, _bgOpen;
        readonly ImageQuad _arrowClosed, _arrowOpen;

        Transform _list, _blocker, _viewport, _content;   // ✅ 已复刻（2026-11-04 · B142-E18 · 判据 = `Social Submenu Variant.prefab` 的 `Template ▸ Viewport ▸ Content ▸ Item n`：`_viewport` = `Viewport` 节点（挂 `ViewportClip`，等价原版那颗 `Mask`）、`_content` = 条目真正挂的那一层）
        readonly System.Collections.Generic.List<ImageQuad> _itemQuads = new System.Collections.Generic.List<ImageQuad>();
        /// <summary>每行的 `Item Checkmark`（原版 `Item` 的第三颗子件）；`null` = 那张图取不到 ⇒ 这一行没有勾。
        /// 🔴 **`B-229`（2026-11-01）**：原来这个位置是一个只 `Add`、从不读的 `_itemBgs`（死字段）—— 已删；
        /// 现在这一列**真的被 `RefreshItemArt` 读**（`SetActive(i == _value)`，见那边的注释）。</summary>
        readonly System.Collections.Generic.List<ImageQuad> _itemChecks = new System.Collections.Generic.List<ImageQuad>();
        /// <summary>每行的命中区节点（`MenuDraw.Hit` 的返回）—— 换底图后要拿它上面的 `WindowButton` 重新 `Bind`。</summary>
        readonly System.Collections.Generic.List<Transform> _itemHits = new System.Collections.Generic.List<Transform>();
        int _value = -1;
        /// <summary>`_selected` 那一档**此刻**落在哪一行（= 原版那颗 `Item` 的 `Selectable.hasSelection`）。
        /// 初始 / 每次 <see cref="Open"/> 都回到 `_value`（= 原版 `Dropdown.Show()` 的 `if (isOn) Select()`）；
        /// **按下别的行那一刻就挪过去、`OnPointerUp` 不清**（原版 `Selectable.OnPointerDown → Select()`，
        /// `OnPointerExit` 也不清）—— 见 `MoveSelectionTo`。
        /// <para>⚠️ 它**不是** `_value`：`_value` = 原版 `Toggle.isOn`（画的是 `Item Checkmark` ——
        /// 🔴 **2026-11-01 `B-229` 已补建**，见类头；勾**只跟 `_value`**），
        /// `_selRow` = 原版 `m_SpriteState.m_SelectedSprite` 那一档。两者只在「静止 + 值没变」时重合。</para>
        /// <para>🔴 **判据（2026-11-01 现读，B-147）**：`bundle_menus_assets_all` 的 `Dropdown ▸ Template ▸ Viewport ▸ Content ▸ Item`
        /// 那颗 `Toggle`（`GameObject/Item.json` 的 MB `-4426061888752746586`）= `m_Transition 2`(SpriteSwap)，
        /// **`m_SpriteState.m_SelectedSprite` 非空**（`m_FileID 3 / m_PathID 534451138392065100`；另 5 份 `Item` 实例逐值相同）
        /// ⇒ 这一档**真有图**，不是「原版 1199/1276 颗 null」那一族。</para>
        int _selRow = -1;
        bool _open;

        /// <summary>展开着吗（自检读）。</summary>
        public bool IsOpen { get { return _open; } }
        /// <summary>当前选项下标；`-1` = 还没选过（原版缺省也是 -1，`Dropdown.value` 的初值）。</summary>
        public int Value { get { return _value; } }
        /// <summary>合上面那颗框节点（= 原版 `languageDropdown` / `privacyDropdown` 这个 GO，显隐梯子切它）。</summary>
        public Transform Node { get { return _field; } }

        /// <summary>自检读口：第 <paramref name="i"/> 行那颗 `Item Checkmark`（原版 `Item` 的第三颗子件）。
        /// `null` = 那一行没有勾（图取不到 / 下标越界 / 列表还没建）。**只读**。</summary>
        public ImageQuad CheckAt(int i)
        {
            return (i >= 0 && i < _itemChecks.Count) ? _itemChecks[i] : null;
        }

        /// <summary>自检读口：此刻**显示着勾**的那一行的下标；一个都没显 ⇒ `-1`。
        /// 口径与 <see cref="RefreshItemArt"/> 同一条（`i == _value` 才亮）—— ⛔ 别在断言里另抄一份判据。</summary>
        public int CheckShownRow
        {
            get
            {
                for (int i = 0; i < _itemChecks.Count; i++)
                    if (_itemChecks[i] != null && _itemChecks[i].gameObject.activeSelf) return i;
                return -1;
            }
        }

        /// <summary>自检读口：列表根（原版 `Template`）；还没建过 ⇒ `null`。</summary>
        public Transform ListRoot { get { return _list; } } public Transform ViewportRoot { get { return _viewport; } } public Transform ContentRoot { get { return _content; } }   // ✅ 已复刻（2026-11-04 · B142-E18 · 判据 = `Social Submenu Variant.prefab` 的 `Template ▸ Viewport`（`!u!224 &224737469884136080`）`▸ Content`（`!u!224 &224868640879826322`）`▸ Item n` —— `ViewportRoot` / `ContentRoot` 是给自检读层级用的两个口；`ListRoot` 仍是 `Template`）

        AllianceDropdownBox(Transform field, PxRect fieldR, Label caption, GameObject bgClosed, GameObject bgOpen,
                            ImageQuad arrowClosed, ImageQuad arrowOpen,
                            string[] options, System.Action<int> onChanged, System.Func<string, Texture2D> art)
        {
            _field = field; _fieldR = fieldR; _caption = caption;
            _bgClosed = bgClosed; _bgOpen = bgOpen; _arrowClosed = arrowClosed; _arrowOpen = arrowOpen;
            _options = options ?? new string[0];
            _onChanged = onChanged; _art = art;
        }

        /// <summary>建一个下拉（**合上面**现在就建；**展开面**第一次打开时才建 —— 原版 `Template` 是 act F、
        /// 运行期由 `Dropdown.Show()` 实例化条目）。
        /// <paramref name="fieldR"/> = 合上面那个框的**绝对矩形**。</summary>
        public static AllianceDropdownBox Create(SocialView v, Transform parent, string name, PxRect fieldR,
                                                 string[] options, System.Action<int> onChanged = null)
        {
            var f = MenuDraw.Node(parent, name, fieldR);
            var art = (System.Func<string, Texture2D>)(n => v.Page != null ? v.Page.ArtOf(n) : null);
            // 合上面的底：`40K_dropdown_field_closed`（727×102 · 九宫 (60,35,60,35) · 染色 (1,0.4745098,0.09803922,1)），
            //   展开态换成 `…_opened`（同尺寸）——「各建一份按开合切」的理由见字段那一段。
            GameObject bgClosed = null, bgOpen = null;
            var bgTex = art(ArtFieldClosed);
            if (bgTex != null) bgClosed = MenuDraw.Nine(f, bgTex, fieldR, new Vector4(60f, 35f, 60f, 35f),
                                                        bgTex.width, bgTex.height, QListBg - 1,
                                                        new Color(1f, 0.4745098f, 0.09803922f, 1f), true, "Bg");   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Social Submenu Variant.prefab` 16 颗 `Image.m_Color` 逐位；同 `:2526`）
            var bgTexOpen = art(ArtFieldOpened);
            if (bgTexOpen != null) bgOpen = MenuDraw.Nine(f, bgTexOpen, fieldR, new Vector4(60f, 35f, 60f, 35f),
                                                          bgTexOpen.width, bgTexOpen.height, QListBg - 1,
                                                          new Color(1f, 0.4745098f, 0.09803922f, 1f), true, "Bg Opened");   // ✅ 已复刻（2026-11-04 · B142-E5 · 同上一颗）
            if (bgOpen != null) bgOpen.SetActive(false);
            // 合上面的字（原版 `Label`：内缩 左10/上7/右10/下6 · 字号 14 · auto[10~45] · 色 0.67 · Left/Midline · 折行=0）
            var capR = new PxRect(fieldR.x1 + 10f, fieldR.y1 + 7f, fieldR.x2 - 10f, fieldR.y2 - 6f);
            var cap = MenuDraw.TextBox(f, capR, "", new Color(0.67f, 0.67f, 0.67f, 1f), "Label", 14f, 10f,
                                       QItemText, 45f, 0f);
            if (cap != null) MenuDraw.SetVAlign(cap, Label.VAlign.Midline, capR);
            var arrowTex = art("40K_dropdown_arrow_closed");
            // 箭头矩形 = 实值（`field.x2−25 … field.x2−5`、`cy±10`；判据：`1355.90,230.11→1375.90,250.11` 对
            //   `field 1130.90..1380.90 / 210.41..269.81`），46×19 原图带 `preserveAspect`。
            var arrowR = new PxRect(fieldR.x2 - 25f, fieldR.CY - 10f, fieldR.x2 - 5f, fieldR.CY + 10f);
            ImageQuad arrowClosed = null, arrowOpen = null;
            if (arrowTex != null)
                arrowClosed = MenuDraw.Rect(f, arrowTex, arrowR, "Arrow", QItemText,
                                            new Color(0.36078432f, 0.1882353f, 0.05882353f, 1f), true);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Social Submenu Variant.prefab` 4 颗 `Arrow.m_Color` 逐位）
            var arrowTexOpen = art("40K_dropdown_arrow_opened");
            if (arrowTexOpen != null)
                arrowOpen = MenuDraw.Rect(f, arrowTexOpen, arrowR, "Arrow Opened", QItemText,
                                          new Color(0.36078432f, 0.1882353f, 0.05882353f, 1f), true);   // ✅ 已复刻（2026-11-04 · B142-E5 · 同 `Arrow` 那 4 颗）
            if (arrowOpen != null) arrowOpen.gameObject.SetActive(false);
            var box = new AllianceDropdownBox(f, fieldR, cap, bgClosed, bgOpen, arrowClosed, arrowOpen,
                                              options, onChanged, art);
            // 合上面自己那颗命中区（原版 `TMP_Dropdown` 就是一个 `IPointerClickHandler`）：
            //   展开时它被**全屏挡板**压在下面 ⇒ 吃到的是挡板（= 收起），与原版「再点一下也收起」同一个结果。
            // ✅ 已复刻（2026-11-04 · B141 · `B141-W81` · 判据 = `Social Submenu Variant.prefab` 的 6 个
            //   `LanguagesDropdown` / `Privacy Dropdown` 逐颗现读）：合上面那颗的 `m_SelectedSprite` =
            //   **`40K_dropdown_field_opened`**（`m_Transition = 2`；`m_HighlightedSprite` / `m_PressedSprite` /
            //   `m_SelectedSprite` **三档同值** = guid `6c66073c…`；常态 = `40K_dropdown_field_closed`）。
            //   🔴 W70 当初**没接**，理由是 `BindNine` 会压扁九宫格中段 —— 那个机制缺陷已在 `WindowButton.SetOn`
            //   修掉（九宫格子块只换图、比例留在各自那一格）⇒ 本批接上，走 `BindNine`（9 块都要换）。
            //   ⚠️ 展开态仍由 `SetOpenVisual` 切成 `#Bg Opened`（同一张图）—— 两条路等价，⛔ 别去动那条。
            var fieldHit = MenuDraw.Hit(f, "Hit", fieldR, QItemBg, box.Toggle);
            if (fieldHit != null && bgClosed != null)
            {
                var fieldWb = fieldHit.GetComponent<WindowButton>();
                if (fieldWb != null)
                    fieldWb.BindNine(bgClosed, ArtFieldClosed, ArtFieldOpened, ArtFieldOpened, ArtFieldOpened);
                else Debug.LogWarning("[Social] 下拉框 `" + name + "` 的命中区上没有 `WindowButton` ⇒ 悬停/按下**不换图**");
            }
            return box;
        }

        /// <summary>开 / 关（点合上面那颗）。</summary>
        public void Toggle() { if (_open) Close(); else Open(); }

        /// <summary>展开：第一次会现建列表。</summary>
        public void Open()
        {
            if (_open) return;
            if (_options.Length == 0) { SocialPage.Say("[Social] 下拉没有任何选项 ⇒ 打不开。"); return; }
            if (_list == null) BuildList();
            if (_list == null) return;
            _open = true;
            _list.gameObject.SetActive(true);
            // 每次展开都把「选中行」挪回当前值那行（= 原版 `Dropdown.Show()` 的 `if (isOn) Select()`）——
            // 上次「按下过别的行、却没点到」留下的那个选中态不跨次保留。
            _selRow = _value; RefreshItemArt();
            SetOpenVisual(true);
            if (_blocker != null) _blocker.gameObject.SetActive(true);
        }

        /// <summary>收起（点条目 / 点别处 / 程序调）。</summary>
        public void Close()
        {
            if (!_open) return;
            _open = false;
            if (_list != null) _list.gameObject.SetActive(false);
            SetOpenVisual(false);
        }

        /// <summary>设值（**不**触发 `onChanged`，与原版 `Dropdown.SetValueWithoutNotify` 同义）。
        /// <paramref name="i"/> 越界 ⇒ 出声 + 不动。</summary>
        public void SetValue(int i)
        {
            if (i < -1 || i >= _options.Length)
            {
                SocialPage.Say("[Social] 下拉设值 " + i + " 越界（共 " + _options.Length + " 项）⇒ 不改。");
                return;
            }
            _value = i;
            if (_caption != null) _caption.SetText(i >= 0 ? _options[i] : "");
            RefreshItemArt();
        }

        /// <summary>选第 <paramref name="i"/> 条：记值 + 收起 + 回调（原版 `Dropdown.onValueChanged`）。
        /// ⚠️ 原版 `Dropdown` 只在**值真的变了**时才发 `onValueChanged` ⇒ 这里同口径。
        /// 选完**一定收起**（uGUI `AddItem` 的 lambda 里 `Hide()`）。</summary>
        public void Pick(int i)
        {
            bool changed = i != _value;
            SetValue(i);
            Close();
            if (changed && _onChanged != null) _onChanged(i);
        }

        // ---------------------------------------------------------------- 内部

        void BuildList()
        {
            int n = _options.Length;
            int rows = n < MaxVisibleRows ? n : MaxVisibleRows;
            float w = _fieldR.W - ListWidthLoss;
            float top = _fieldR.CY + ListTopGap;
            var listR = new PxRect(_fieldR.x1, top, _fieldR.x1 + w, top + rows * ItemH + ItemGap);   // ✅ 已复刻（2026-11-04 · B142-E31 · 判据 = uGUI `TMP_Dropdown.Show():926-932`：`sizeDelta.y = itemSize.y × n + offsetMin.y − offsetMax.y`，本 prefab 的 `offsetMin.y = 0.426` / `offsetMax.y = −0.426`（= `itemTemplateRect − contentRect + localPosition`，`TMP_Dropdown.cs:842-843`）⇒ **面板 = 内容高 = n × 40.8707 + 0.8519**；`extraSpace = 573.96 − 内容高 > 0` ⇒ 面板缩到内容高。⚠️ 原版 14 项时 = 573.04（< 序列化满高 573.96））
            _list = MenuDraw.Node(_field, "Template", listR);
            if (_list == null) { SocialPage.Say("[Social] 下拉列表节点建不出来 ⇒ 打不开。"); return; }
            var bgTex = _art("40K_dropdown_bg");
            if (bgTex != null)
                MenuDraw.Nine(_list, bgTex, listR, new Vector4(23f, 20f, 23f, 20f), bgTex.width, bgTex.height,
                              QListBg, new Color(1f, 0.4745098f, 0.09803922f, 1f), true, "Bg");   // ✅ 已复刻（2026-11-04 · B141 · 判据 = `Social Submenu Variant.prefab:20174/21319/23796/24779/32090/33073` 六颗 `Template ▸ Image.m_Color` 逐位（0.4745098 = 121/255 · 0.09803922 = 25/255）；断言 = `B141_W70_Assert` C3/C4）
            var itemTex = _art("40K_dropdown_item");
            if (itemTex == null)
                SocialPage.Say("[Social] `40K_dropdown_item` 取不到 ⇒ 列表只有字、没有条目底（判据图缺）。");
            // 🔴 **`B-229`（2026-11-01）**：勾那张图（原版 = Unity 内置 `Checkmark`，本机 `Resources/` 没有
            //   ⇒ 换 `40K_settings_icon_checkmark`，理由与先例 → 类头那条 `🔶 自己设计`）。
            //   取不到 ⇒ 出声、那一列不建（`_itemChecks` 里补 `null` 占位，保持与行下标对齐）。
            var chkTex = _art("40K_settings_icon_checkmark");
            if (chkTex == null)
                SocialPage.Say("[Social] `40K_settings_icon_checkmark` 取不到 ⇒ 下拉里**没有「当前值」那颗勾**"
                             + "（原版那颗 `Item Checkmark` 的替代图缺）。");
            // 🔴 **`B143-W5`（2026-11-05，调度台裁定「照原版」）**：原版 `ScrollRect.m_VSliderExpand` 是**运行期算的**
            //   （prefab 的 ScrollRect 块里**没有**这个字段，本行下方脚本已核）；它的三条输入都有序列化出处 =
            //   `m_VerticalScrollbarVisibility: 2` + `m_VerticalScrollbar ≠ null` + `Viewport`/`Scrollbar` 都是 `Template` 的**子件**
            //   （判据 `ScrollRect.cs:560-567`）。成立后 `SetLayoutHorizontal`（`:1166-1176`）**先**把 `Viewport` 撑满
            //   （`anchorMin 0 / anchorMax 1 / sizeDelta 0 / anchoredPosition 0`），**只有 `vScrollingNeeded` 才再缩
            //   `−(m_VSliderWidth + m_VerticalScrollbarSpacing) = −(20 + (−3)) = −17`** ⇒ 原版是**两档**：不滚动 = **满宽 245**
            //   / 要滚动 = **228**。⛔ 别再把它写死成 −17（`m_SizeDelta.x` 只是 prefab 那一帧的序列化值）。
            float viewH = listR.H;                                  // 面板高 = `rows × ItemH + ItemGap`
            float contentH = n * ItemH + ItemGap;                   // 原版 `Show()` 的 `Content` 高 = **全部 n 行**
            bool needBar = contentH > viewH + 0.01f;                // = `ScrollRect.vScrollingNeeded`（`:1103-1109`，阈值 0.01）
            float itemW = needBar ? w - ScrollbarW : w;             // 要滚动 ⇒ 让出 17（= `SbW 20` + `SbSpacing −3`）；否则撑满
            var vpR = new PxRect(listR.x1, listR.y1, listR.x1 + itemW, listR.y1 + rows * ItemH + ItemGap); var vc = ViewportClip.Hang(_list, "Viewport", vpR, Vector4.zero, Vector2Int.zero); _viewport = vc.transform; var contentR = new PxRect(vpR.x1, vpR.y1, vpR.x2, vpR.y1 + rows * ItemH + ItemGap); _content = MenuDraw.Node(vc.transform, "Content", contentR);   // ✅ 已复刻（2026-11-04 · B142-E18 / E31 · 判据 = `Social Submenu Variant.prefab` 的 `Template ▸ Viewport`（`!u!224 &224737469884136080`：`m_SizeDelta.x = −17`（**序列化值**；⚠️ 运行期是**两档**：不滚动撑满 / 要滚动才 −17，见本方法上方的 `needBar`）；`m_SizeDelta.y = 0` + 四边拉伸锚 ⇒ **高 = Template 高**；`!u!114 &114189131814739177` = `Mask`、`m_ShowMaskGraphic: 0`）`▸ Content`（`!u!224 &224868640879826322`）`▸ Item n`。⚠️ 原版是 `Mask`(stencil)、掩码形状 = 内置 `UIMask` 图（`{fileID: 10917}`，32²/border 10；⚠️ 2026-11-05 `B143-W5` 现读订正：不是 `Background`）的圆角矩形；我们只有矩形裁切 ⇒ 用 `ViewportClip.Hang(…, zero, zero)` 等效（不是 `RectMask2D`）。🔴 **高 = `rows × ItemH + ItemGap`（B142-E31 起）**：`Show():926-932` 让 `Content` 高 = 内容高、`extraSpace > 0` 时面板也缩到内容高 ⇒ `Viewport`（`sd.y = 0`）跟着变成内容高；条目从 `Content` 顶下让 `ItemGap/2 = 0.426`、底边同样留 0.426（`TMP_Dropdown.cs:964` 的 `offsetMin.y + itemSize·(n−1−i) + itemSize·pivot.y`）⇒ **条目恒在框内、不必再用「与 Item 同算式」去博那 1 ULP**）
            BuildScrollbar(listR, vpR, contentR, vc, needBar, contentH);   // ✅ 已复刻（2026-11-05 · B143-W5 · `Template ▸ Scrollbar` + 原版 `Template` 上那颗 `ScrollRect` 的等价物 —— 判据见类尾 `BuildScrollbar` 段头）
            _selRow = _value;      // 建列表那一刻：`_selected` 落在当前值那行（= 原版 `Dropdown.Show()` 的 `if (isOn) Select()`）
            for (int i = 0; i < rows; i++)
            {
                float y1 = top + ItemGap * 0.5f + i * ItemH;   // ✅ 已复刻（2026-11-04 · B142-E31 · 原版首行顶 = `Content` 顶 + 0.426（`TMP_Dropdown.cs:964` 的 `offsetMin.y`；末行底同样留 0.426）—— 🔴 这一刀**必须**与上面 `Content` 高 `+ ItemGap` 同批：只改高 ⇒ 整块下移 0.43px，只改这行 ⇒ 末行被视口切掉 0.43px）
                var row = MenuDraw.Node(_content, "Item " + i, new PxRect(listR.x1, y1, listR.x1 + itemW, y1 + ItemH));   // ✅ 已复刻（2026-11-04 · B142-E18 · 原版 `Item` 的父件是 `Content`、不是 `Template`；绝对矩形一字未改 ⇒ `MenuDraw.Node` 走 `Local(parent, r)`，落点只由传进来的矩形决定）
                ImageQuad q = null;
                if (itemTex != null && row != null)
                    q = MenuDraw.Rect(row, itemTex, new PxRect(listR.x1, y1, listR.x1 + itemW, y1 + ItemH),
                                      "Item Background", QItemBg, new Color(1f, 0.4739555f, 0.0990566f, 1f), false);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Social Submenu Variant.prefab` 6 颗 `Item Background ▸ Image.m_Color` 逐位 = (1, 0.4739555, 0.0990566, 1)；⚠️ 与 `B141-TINTS-ROUND` 的 0.4745098 **不是同一个值**）
                var lbR = new PxRect(listR.x1 + 20f, y1 + 1f, listR.x1 + itemW - 10f, y1 + ItemH - 2f);
                var lb = MenuDraw.TextBox(row, lbR, _options[i], new Color(0.783f, 0.783f, 0.783f, 1f),
                                          "Item Label", 30f, 18f, QItemText, 40f, 0f);
                if (lb != null) MenuDraw.AlignLeft(lb, lbR);
                // 🔴 **`B-229`**：勾（原版 `Item Checkmark` 的 rect 逐值 = 实绘 20×20、中轴 = 行左起 10）。
                //   `m_Type 0` + `m_PreserveAspect 0` ⇒ **拉伸填满 20×20**（`keepAspect: false`），照原版字段；
                //   ⚠️ 替代图是 66×51，拉伸方式和 `Battle/SettingsPanel.cs:1787` / `Shell/SettingsWindow.cs:3691`
                //   两处同名那颗**完全一致**（同一张替代图、同一个 20×20 框）。
                //   队列取 `QItemText`：它比 `QItemBg` 高（否则会被整条条目底压住），而**与 `Item Label` 同档不冲突**
                //   —— 勾占 x ∈ [行左, 行左+20]、字的左内缩正好是 20 ⇒ **两者矩形不相交**，同队列也不会打架。
                var chkR = new PxRect(listR.x1, y1 + (ItemH - 20f) * 0.5f, listR.x1 + 20f, y1 + (ItemH + 20f) * 0.5f);
                var chk = (chkTex != null && row != null)
                        ? MenuDraw.Rect(row, chkTex, chkR, "Item Checkmark", QItemText, Color.white, false)
                        : null;
                int idx = i;
                // 命中：队列必须高于挡板（QBlocker），否则点条目会落到「点别处 ⇒ 收起」那一支。
                // 🔴 **B-78（`B112_A`）**：`art` 必须给**常态图名** —— 按下图只由 `WindowButton.PressedNames`
                //   那条唯一规则从它推（`40K_dropdown_item → 40K_dropdown_item_press`）；原来传 null ⇒ 按下不换图。
                //   原版那颗 `Toggle` 是 `m_Transition = 2` + `m_SpriteState.m_PressedSprite = _press`（有按下态）。
                var hit = MenuDraw.Hit(row, "Hit", new PxRect(listR.x1, y1, listR.x1 + itemW, y1 + ItemH), QItemBg + 1,
                                       () => Pick(idx), q, "40K_dropdown_item");
                _itemHits.Add(hit);
                // 🔴 **B-147**：按下那一刻把「选中行」挪到这一行（= 原版 `Selectable.OnPointerDown → Select()`）。
                //   ⛔ **不能调 `Select()` / `EventSystem.SetSelectedGameObject`** —— 壳里没有 UGUI `EventSystem`
                //   （全仓 `grep SetSelectedGameObject` = 0 命中）⇒ 这是它的**等价物**，接线方式本身属自设计
                //   （见 `MoveSelectionTo` 的 `🔶 自己设计` 标记）；**行为判据**照原版 `Selectable.currentSelectionState`。
                if (hit != null)
                {
                    var hwb = hit.GetComponent<WindowButton>();
                    if (hwb != null) hwb.onDown = () => MoveSelectionTo(idx);
                }
                _itemChecks.Add(chk);
                _itemQuads.Add(q);
            }
            // 全屏挡板（原版 `Dropdown.CreateBlocker()`）：**最后建**、档最低 ⇒ 条目与合上面都压得住它。
            _blocker = MenuDraw.Hit(_list, "Blocker", FullR, QBlocker, Close);
            if (_blocker == null) SocialPage.Say("[Social] 下拉挡板建不出来 ⇒ 展开后点别处收不起来。");
            _list.gameObject.SetActive(false);
            RefreshItemArt();
        }

        /// <summary>把每个条目的底图刷成「当前值 / 其它」（🔶 映射见类头）。
        /// 🔴 **B-78（`B112_A`）**：换完还要把新底图当成这颗钮的**常态**重新 `Bind` 一次 —— 否则悬停离开时
        /// `WindowButton.Exit()` 会还原成**构建时**的常态图（`_normalTex`），把当前值那行的 `_selected` 悄悄抹掉。</summary>
        void RefreshItemArt()
        {
            for (int i = 0; i < _itemQuads.Count; i++)
            {
                if (_itemQuads[i] == null) continue;
                // 🔴 **B-147**：「选中行」与「当前值行」是**两档** —— 底图跟 `_selRow`（原版 `m_SelectedSprite`），
                //   不是跟 `_value`（原版那是 `Toggle.isOn`，画的是 `Item Checkmark`）。两者只在静止时重合。
                SwapArt(_itemQuads[i], ItemArtName(i));
                BindRow(i);
                // 🔴 **B-229**：勾**只跟 `_value`**（原版 `Toggle.graphic` 的显隐由 `Toggle.isOn` 决定，
                //   而 `Dropdown.Show()` 给每一行设的就是 `isOn = (i == value)`）——
                //   ⛔ **别写成 `i == _selRow`**：那样「按下别的行却没点成」时勾会跟着选中行跑，
                //   而原版那一刻勾仍然钉在当前值上（`_selRow` 只换底图）。
                if (i < _itemChecks.Count && _itemChecks[i] != null)
                    _itemChecks[i].gameObject.SetActive(i == _value);
            }
        }

        /// <summary>开合两态的四颗图切换（各两份、切 `SetActive`；理由见字段那一段）。</summary>
        void SetOpenVisual(bool open)
        {
            if (_bgClosed != null) _bgClosed.SetActive(!open);
            if (_bgOpen != null) _bgOpen.SetActive(open);
            if (_arrowClosed != null) _arrowClosed.gameObject.SetActive(!open);
            if (_arrowOpen != null) _arrowOpen.gameObject.SetActive(open);
        }

        /// <summary>换条目底图。🔴 **2026-11-05（`B150` #11）就地订正**：原写着「同尺寸变体 ⇒ `SetTexture` 冲掉 `_aspect` 也冲成同一个值、不需要拉回」—— **不成立**：建时写进 `_aspect` 的是**矩形**比例（`MenuDraw.Rect` 建完紧跟 `quad.SetAspect((x2-x1)/(y2-y1))`，`Shell/MenuDraw.cs:1677-1679`），不是贴图比例（717/92 = 7.793 VS 5.994）。
        /// ⇒ 必须走 `keepAspect: true`，否则 `WorldW = WorldH × _aspect` 被算大 1.3 倍，并污染 `WindowButton` 的 `_targetAspect`（换图后永远拉不回 5.994）。
        /// ⚠️ 三张图（`40K_dropdown_item` / `_hover` / `_selected`）确实是同尺寸变体，但那**救不了** `_aspect` —— 见上面那两句。</summary>
        void SwapArt(ImageQuad q, string name)
        {
            if (q == null) return;
            var tex = _art(name);
            if (tex == null) return;              // 取不到就留在旧图上（`MissingArt` 已记）
            q.SetTexture(tex, keepAspect: true);
        }

        /// <summary>第 <paramref name="i"/> 行**该有的常态图**（原版 `m_SpriteState`：选中 ⇒ `m_SelectedSprite`，
        /// 否则 ⇒ `Image.m_Sprite` 那张常态图）。唯一取图口 ⇒ ⛔ 别在别处再写一遍这两个图名。</summary>
        string ItemArtName(int i) => i == _selRow ? ItemSelArt : "40K_dropdown_item";

        /// <summary>把第 <paramref name="i"/> 行接回 `WindowButton`：**常态图** = 它这一刻该有的那张；
        /// **选中行的悬停图也绑「选中」那张** —— UGUI 的 `Selected` **排在 `Highlighted` 之上**
        /// （`Selectable.currentSelectionState`），悬停选中行时原版画的是 `m_SelectedSprite`、⛔ 不是 `_hover`。
        /// <para>⚠️ `SetNormalTex` **必须排在 `Bind` 之后**：`Bind` 取的是 quad **此刻**贴的那张图，
        /// 而正在按下的那一行此刻贴的是 `_press` ⇒ 不纠正的话松开时会还原成按下图。</para></summary>
        void BindRow(int i)
        {
            if (i < 0 || i >= _itemQuads.Count || _itemQuads[i] == null) return;
            if (i >= _itemHits.Count || _itemHits[i] == null) return;
            var wb = _itemHits[i].GetComponent<WindowButton>();
            if (wb == null) return;
            var normalTex = _art(ItemArtName(i));
            if (normalTex == null) return;        // 取不到就留在旧图上（`MissingArt` 已记）
            wb.Bind(_itemQuads[i], "40K_dropdown_item", i == _selRow ? ItemArtName(i) : null,
                    null, ItemSelArt);   // ✅ 已复刻（2026-11-04 · B141-W70 · W129 5-07）：第五格 = 原版 `Item ▸ m_SelectedSprite`（`ItemSelArt`；`Bind` 幂等，前四格与上次逐位相同）
            wb.SetNormalTex(normalTex);
        }

        /// <summary>🔶 自己设计（非原版）：**接线方式** —— 「按下 ⇒ 选中行挪过去」这个动作，原版是 UGUI
        /// `Selectable.OnPointerDown → EventSystem.SetSelectedGameObject`（由 `EventSystem` 统一派发
        /// `OnSelect` / `OnDeselect`）；**为什么拿不到**：我们这个外壳**没有 UGUI `EventSystem`**
        /// （全仓 `grep SetSelectedGameObject` = 0 命中，壳里的指针走 `Shell/PointerLayer`）⇒ 没有那个全局派发器，
        /// `Select()` 无从调用。⇒ 用「每行 `WindowButton.onDown` 一个回调」做等价物。调度台 2026-11-01 裁定（`B-147`）。
        /// <para>**行为判据照原版**（不是照我们的方便）：① `OnPointerDown → Select()` —— **按下那一刻**就挪；
        /// ② `Selectable.OnPointerUp` **不清**选中（`OnPointerExit` 也不清）⇒ 拖出去再松手，选中**留在那一行**；
        /// ③ 优先级 `Pressed &gt; Selected &gt; Highlighted &gt; Normal` —— 所以按下那几帧画 `_press`、
        /// 松手后画 `_selected`（本类不自己抢这两档：只改 `WindowButton` 的**常态图引用**）。</para>
        /// <para>⚠️ 与 `_value` 的关系：`Pick()`（点中）会 `SetValue` ⇒ 两者随后重新合一；只是「按下又没点成」
        /// 那一路会留下 `_selRow != _value` —— **原版就是这样**（选中挪走了、`Toggle.isOn` 没变，
        /// 原版那时靠 `Item Checkmark` 指示当前值）。✅ **`B-229`（2026-11-01）起那颗勾已经建了**，
        /// 所以这一档现在**看得见**：底图跟着 `_selRow` 走、勾钉在 `_value` 那一行。</para>
        void MoveSelectionTo(int idx)
        {
            int old = _selRow;
            if (old == idx) return;
            _selRow = idx;
            if (old >= 0 && old < _itemQuads.Count && _itemQuads[old] != null)
            {
                BindRow(old);
                var wbOld = (old < _itemHits.Count && _itemHits[old] != null)
                            ? _itemHits[old].GetComponent<WindowButton>() : null;
                // 旧选中行此刻**没被按住**（按下的那一行是 `idx`）⇒ 立刻换回来；
                // 仍悬停着就不硬换（悬停那一档的图归 `WindowButton` 管，硬换会抹掉它）。
                if (wbOld == null || (!wbOld.Hovered && !wbOld.Pressed))
                {
                    var texOld = _art(ItemArtName(old));
                    if (texOld != null) _itemQuads[old].SetTexture(texOld, keepAspect: true);   // ⚠️ 同 `SwapArt`：`_aspect` 是**矩形**比例，⛔ 别用一实参重载把它冲成贴图比例（`B150` #11）
                }
            }
            BindRow(idx);   // 新选中行：只改常态/悬停图的**引用** —— 按下那几帧的显示仍归 `WindowButton`（`_press`）
        }

        // ✅ 已复刻（2026-11-04 · B141 · `B141-W81` · 判据 = `Social Submenu Variant.prefab` 的 6 个下拉框逐颗实读）：
        //   合上面的常态图 = `_closed`；悬停 / 按下 / 选中三档**同值** = `_opened`（`m_Transition = 2`，三个 sprite 同一 guid）。
        //   常量收在这里（类尾）⇒ 不挪既有成员的行号；`Create` 与 `_art` 调用点共用同一份名字（⛔ 别再写第二份字面量）。
        const string ArtFieldClosed = "40K_dropdown_field_closed", ArtFieldOpened = "40K_dropdown_field_opened";

        // ============================================================ 滚动（原版 `Template` 上那颗 `ScrollRect` ＋ `Template ▸ Scrollbar`）
        // ✅ 已复刻（2026-11-05 · B143-W5 · 判据 = `Social Submenu Variant.prefab`：
        //   `ScrollRect !u!114 &114502290573962188`（`:20204`）· `Scrollbar !u!224 &224916014319211171`（`:20633`）
        //   与它的组件 `!u!114 &114535744792750200`（`:20703`）· `Sliding Area !u!224 &224403888976083535`（`:20755`）
        //   · `Handle !u!224 &224893598567297033`（`:20764`）；行为判据 = 本机 uGUI
        //   `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/ScrollRect.cs:1155-1241`）
        //
        // 🔴 **今天逐像素零变化**（三条，缺一条都不成立）：
        //   ① `Content` 高恒 = `Viewport` 高（两者都 = `rows × ItemH + ItemGap`）⇒ 原版 `vScrollingNeeded`
        //      （`ScrollRect.cs:1103-1109`：`contentBounds > viewBounds + 0.01`）恒 **false**；
        //   ② `m_VerticalScrollbarVisibility = 2`(AutoHideAndExpandViewport) ⇒ 那一刻 `Scrollbar` 被 `SetActive(false)`
        //      （`UpdateOneScrollbarVisibility`，`:1226-1241`）⇒ 与「建出来就关着」等价；
        //   ③ `MenuScroll` 的 `MinOffset == MaxOffset == 0` ⇒ 滚轮 / 拖拽的位移量恒 0。
        //
        // ⚠️ **已知未对齐（⛔ 不在本件范围、别顺手改）**：原版 `m_VSliderExpand`（`ScrollRect.cs:560-567`：
        //   `Viewport` 与 `Scrollbar` 都是 `Template` 的子件 ⇒ 成立）在**不需要滚动**时会把 `Viewport` 的
        //   `sizeDelta.x` 置 0（`SetLayoutHorizontal`，`:1166-1176`）⇒ 原版这一刻 `Viewport` 宽 = **Template 满宽**，
        //   而我们是 `Template − 17`（`vpR` 的算式见 `BuildList`）。这条会改动 **17px 可见宽度** ⇒ 另立一条账。
        /// <summary>原版 `Scrollbar` 的 `m_SizeDelta.x`（`!u!224 &224916014319211171`：`aMin(1,0) aMax(1,1) pivot(1,1)`）。
        /// `ScrollbarW = SbW + SbSpacing = 17` —— 即条目宽让出来的那 17px（同一份判据，⛔ 别写第二个 17）。</summary>
        public const float SbW = 20f;
        /// <summary>原版 `ScrollRect.m_VerticalScrollbarSpacing = **−3**`（`!u!114 &114502290573962188` 现读）。</summary>
        public const float SbSpacing = -3f;
        /// <summary>原版 `Scrollbar.m_Size = **0.9273075**`（`!u!114 &114535744792750200` 现读；= Handle 占滑区高的比例）。</summary>
        public const float SbHandleSize = 0.9273075f;
        /// <summary>原版 `Scrollbar.m_Direction = **2**`(BottomToTop) ⇒ 值 0 时 Handle 贴底（我们 y 向下 ⇒ 贴 `y2`）。</summary>
        public const int SbDirection = 2;
        /// <summary>原版 `Scrollbar.m_NumberOfSteps = **0**`（连续，不按步进）。</summary>
        public const int SbSteps = 0;
        /// <summary>原版 `ScrollRect.m_MovementType = **2**`(Clamped) ⇒ `MenuScroll.Elastic = false`（缺省即它）。</summary>
        public const int MovementType = 2;
        /// <summary>原版 `ScrollRect.m_ScrollSensitivity = **1.0**`（`OnScroll`：`position += delta × 它`；一格 = 1 设计 px）。
        /// `MenuScroll.NotchPx` 同一单位 ⇒ 直接喂它（⛔ 别拿缺省的 48 顶替 —— 那是「未现读视图」的兜底）。</summary>
        public const float ScrollSensitivity = 1f;

        Transform _scrollbar, _slidingArea;
        ImageQuad _handle;
        MenuScroll _scroll;

        /// <summary>自检读口：滚动区（原版 `Template` 上那颗 `ScrollRect` 的等价物 = `MenuScroll`）；列表没建过 ⇒ `null`。</summary>
        public MenuScroll Scroll { get { return _scroll; } }
        /// <summary>自检读口：`Template ▸ Scrollbar` 节点；没建过 ⇒ `null`。</summary>
        public Transform ScrollbarRoot { get { return _scrollbar; } }
        /// <summary>自检读口：`Scrollbar ▸ Sliding Area ▸ Handle`；图取不到 ⇒ `null`。</summary>
        public Transform HandleRoot { get { return _handle != null ? _handle.transform : null; } }
        /// <summary>滚动条这一刻显不显示 —— 原版 `m_VerticalScrollbarVisibility = 2` 的 AutoHide 结果。
        /// 今天恒 `false`（`Content` 高 == `Viewport` 高 ⇒ `vScrollingNeeded == false`）。</summary>
        public bool ScrollbarShown { get { return _scrollbar != null && _scrollbar.gameObject.activeSelf; } }
        /// <summary>原版 `ScrollRect.verticalNormalizedPosition` 的等价物（一般 1 = 顶 · 0 = 底）。
        /// 🔴 **内容装得下时是 0、不是 1** —— 原版那一支（`ScrollRect.cs:1039-1053`）走
        /// `Mathf.Approximately(contentBounds.size.y, viewBounds.size.y)` 后**还要比**
        /// `viewBounds.min.y > contentBounds.min.y`；我们这一档两者**逐位同高** ⇒ 比较为 false ⇒ 返回 **0**。
        /// 今天恒 `0`（`Content` 高 == `Viewport` 高）；写口同原版 `SetNormalizedPosition`：无范围时夹回 0。</summary>
        public float VerticalNormalizedPosition
        {
            get { return (_scroll == null || _scroll.MaxOffset <= 0f) ? 0f : 1f - _scroll.Offset / _scroll.MaxOffset; }
            set
            {
                if (_scroll == null) return;
                float max = _scroll.MaxOffset;
                _scroll.SetOffset(max <= 0f ? 0f : (1f - value) * max);
            }
        }

        /// <summary>建 `Template ▸ Scrollbar ▸ Sliding Area ▸ Handle`，并把 `MenuScroll` 接到 `Viewport` / `Content` 上
        /// （= 原版 `Template` 上那颗 `ScrollRect`）。三个矩形全部由 `UguiRect.Child` 按原版序列化五元组算出，
        /// **本方法不改任何既有几何**。✅ 已复刻（2026-11-05 · B143-W5 · 判据见本段头）</summary>
        void BuildScrollbar(PxRect listR, PxRect vpR, PxRect contentR, ViewportClip vc, bool needBar, float contentH)
        {
            // ---- Scrollbar（原版 `aMin(1,0) aMax(1,1) pos(0,0) sd(20,0) pivot(1,1)` ⇒ 贴 `Template` 右沿、上下同高）----
            var sbR = UguiRect.Child(listR, UguiRect.A10, UguiRect.A11, UguiRect.P11, Vector2.zero,
                                     new Vector2(SbW, 0f));
            _scrollbar = MenuDraw.Node(_list, "Scrollbar", sbR);
            if (_scrollbar == null) { SocialPage.Say("[Social] 下拉滚动条节点建不出来 ⇒ 只能看前 " + MaxVisibleRows + " 项。"); return; }
            // 原版那颗 `Image` 挂在 `Scrollbar` **自己**身上（内置 `Background`、`m_Type 1`(Sliced)、白 a=1）。
            //   本工程不能给 `Node` 挂图 ⇒ 开一颗子件；节点名取 `scroll_bg`（⛔ 不叫 `bg` —— `Template` 下已经有一颗
            //   `Bg`，同名会让 `FindChild` 的命中取决于遍历序）。替代口径与 `Shell/SettingsWindow.cs:3697` 同一先例。
            var sbBg = _art("Background");
            if (sbBg == null) SocialPage.Say("[Social] 下拉滚动条底图 `Background` 取不到 ⇒ 那颗件不画（原版是内置 `Background`）。");
            else MenuDraw.Rect(_scrollbar, sbBg, sbR, "scroll_bg", QItemText, null, false);
            // ---- Sliding Area（原版 `aMin(0,0) aMax(1,1) sd(−20,−20) pivot(.5,.5)` ⇒ 四边各缩 10、宽 20 − 20 = **0**）----
            var slideR = UguiRect.Child(sbR, UguiRect.A00, UguiRect.A11, UguiRect.P50c, Vector2.zero,
                                        new Vector2(-20f, -20f));
            _slidingArea = MenuDraw.Node(_scrollbar, "Sliding Area", slideR);
            // ---- Handle（原版 `aMin(0,0) aMax(1, 0.9273075) pos(0,0) sd(20,20) pivot(.5,.5)`）----
            //   高 = 滑区高 × `m_Size` + 20；`m_Value 0` + `m_Direction 2`(BottomToTop) ⇒ 贴底。
            var handleR = UguiRect.Child(slideR, UguiRect.A00, new Vector2(1f, SbHandleSize), UguiRect.P50c, Vector2.zero,
                                         new Vector2(20f, 20f));
            var handleTex = _art("40k_menu_scroll_bar_fill");   // 原版是内置 `UISprite`（本机没导入）⇒ 同 `SettingsWindow.cs:846` 的替代件
            if (handleTex == null) SocialPage.Say("[Social] 下拉滚动条滑块 `40k_menu_scroll_bar_fill` 取不到 ⇒ 滑块不画。");
            else if (_slidingArea != null) _handle = MenuDraw.Rect(_slidingArea, handleTex, handleR, "Handle", QItemText, null, false);
            // ---- ScrollRect（等价物 = `MenuScroll`，字段逐条对原版 `!u!114 &114502290573962188`）----
            // ✅ 2026-11-05（B143-W5 · W7 复核补）：**要滚动时**内容范围必须用**原版真实内容高**（全部 n 行）——
            //   否则 `MenuScroll.MaxOffset`（只认已建的 `rows` 行 = 14）恒 0 ⇒ 与 `needBar` 相反 ⇒
            //   `BindScrollbar → SyncScrollbar` 会在下面把刚显示出来的滚动条**又关掉**（n > 14 永不显示）。
            //   **不滚动时**仍传 `contentR.H`（与改前**逐位相同**）⇒ 把「零变化」变成结构保证，而不是靠数值巧合。
            _scroll = MenuScroll.TopAligned(vpR, needBar ? contentH : contentR.H, ScrollSensitivity);   // `m_Content` = `Content` · `m_Viewport` = `Viewport`
            _scroll.Elastic = false;      // `m_MovementType 2`(Clamped)；`m_Elasticity 0.1` / `m_DecelerationRate 0.135` 是 `MenuScroll` 的常量（全库一致）
            _scroll.Inertia = true;       // `m_Inertia 1`（`MenuScroll` 缺省即 true，这里显式写出来免得被当默认值兜底）
            _scroll.Owner = _list.gameObject;   // 原版 `ScrollRect` 挂在 `Template` 那份上：列表一关（`SetActive(false)`）⇒ 指针层 `HitScroll` 跳过它
            _scroll.ClipNode = vc;              // 原版 `m_Viewport`（裁切 = 那颗 `Mask`，我们的等价物是 `ViewportClip`）
            SocialPage.RegisterScroll(_scroll); // 滚轮才落得到这一格（`PointerLayer.HitScroll` 的唯一入口）
            // ---- 可见性（原版 `m_VerticalScrollbarVisibility = 2`：不需要滚就整根关掉）----
            // ⚠️ `needBar` 由 `BuildList` 算**一次**传进来（它同时决定 Viewport/Item 宽 —— 两处写同一条规则迟早不一致）。
            _scrollbar.gameObject.SetActive(needBar);
            // ✅ 已复刻（2026-11-05 · B143-W7 · 判据 = `MenuScroll.ScrollbarBinding` 段头：原版 `Social Submenu Variant.prefab`
            //   的 6 份 `Scrollbar` 逐字段相同 —— ColorTint 四态 + `m_ColorMultiplier 1` + `m_FadeDuration 0.1`
            //   + `m_TargetGraphic` = **Handle 自己的 Image**；外加 `Handle` 可拖）。未绑 ⇒ `MenuScroll` 一切照旧。
            if (_handle != null && _scroll != null)
                _scroll.BindScrollbar(new MenuScroll.ScrollbarBinding
                {
                    Root = _scrollbar, Handle = _handle.transform, HandleQuad = _handle,
                    HandleRect = handleR, Track = slideR, Size = SbHandleSize, PadY = 20f,
                });
        }
    }

    /// <summary>🆕 **2026-10-30（`B101_W3`）**：`Avatar Item Small` 三层的**视觉矩形** —— 原版
    /// `RectTransform.m_LocalScale`（`Highlight ×1.9` / `Border ×1.25` / `Image ×2.0`）**绕各自布局框中心**放大后的结果。
    /// <para>判据（逐条实算）→ `资料/完全复刻/报告/B101_P1_prefab视觉参数普查.md` §2·1 与 §3·1：
    /// prefab **9/9 实例同值**；`AvatarDisplay__ChangeAvatar` / `__ChangeBorder` **只 `set_sprite`、不碰 scale**
    /// ⇒ 倍数全在 prefab 里、运行期不变（铁律 5·c）。</para>
    /// <para>🔴 收成纯函数的两个理由：① `AllianceMemberRow.Build` 原来三处各自内联一个 `PxRect`、**倍率一个都没乘**
    /// （成员行立绘只有原版的 50%）；② 纯函数才能让自检拿布局框直接算 —— ⛔ 别在断言里抄第二份数字
    /// （`Editor/B101W3_Assert.cs` 的 A 段）。</para>
    /// <para>⚠️ 倍率**转调** `Shell/AvatarTab.cs` 的 `ScaleHighlight / ScaleBorder / ScaleImage` 与 `ScaleAboutCenter`
    /// （全工程唯一一份；`ProfileTab` / `RankedTab` 那两格同一条），⛔ 别在这儿另写 1.9 / 1.25 / 2.0。</para>
    /// <para>⚠️ 画序仍是 `Highlight → Border → Image`（立绘压框）—— `Player_Profile_Border` 中心是不透明黑，
    /// 放大后三者重叠更多，⛔ 画反了立绘会整块黑（同 `AvatarTab` 的 `W18` 那条）。</para></summary>
    public static class AllianceMemberRowAvatarGeo
    {
        /// <summary>`Highlight`（图 `Player_Avatar_selected`）：布局框 `(av.x1, av.y1−3.53, av.x2+3.34, av.y2−36.37)` ×1.9 ⇒ 194.20 宽。</summary>
        public static PxRect HighlightRect(PxRect av)
        {
            return AvatarTab.ScaleAboutCenter(
                new PxRect(av.x1, av.y1 - 3.53f, av.x2 + 3.34f, av.y2 - 36.37f), AvatarTab.ScaleHighlight);
        }

        /// <summary>`Image`（立绘）：布局框 `(av.x1, av.y1−2.70, av.x2, av.y1+62.99)` ×2.0 ⇒ 197.74 宽。</summary>
        public static PxRect ImageRect(PxRect av)
        {
            return AvatarTab.ScaleAboutCenter(
                new PxRect(av.x1, av.y1 - 2.70f, av.x2, av.y1 + 62.99f), AvatarTab.ScaleImage);
        }

        /// <summary>`Border`（图 `Player_Profile_Border`）：布局框 `(av.x1, av.y1+6.57, av.x2, av.y1+72.26)` ×1.25 ⇒ 123.59 宽。</summary>
        public static PxRect BorderRect(PxRect av)
        {
            return AvatarTab.ScaleAboutCenter(
                new PxRect(av.x1, av.y1 + 6.57f, av.x2, av.y1 + 72.26f), AvatarTab.ScaleBorder);
        }
    }

    // ================================================================ 🆕 2026-10-31（`B106_W12`）：社交页签的两个红点 provider
    //
    // 为什么在这里：AUD05 社交窗 §4·2 / AUD06 第 2 轮 `FP-SOCIAL-05` 都点出
    //   `AlliancesNotificationProvider` / `FriendsNotificationProvider` **全仓 0 命中** ⇒ 那两颗页签红点
    //   `Recount()` 恒 0（定义早挂上了，见 `BadgeNotifications.BadgeWiring.DefinitionsForTab`）。
    //   ⚠️ **理想落点是新建 `Shell/SocialBadgeProviders.cs`**，但本批文件所有权只给了本文件
    //   （报告 `报告/B106_W12.md` §剩余施工单 已记「搬去独立文件」这条）。
    //
    // 🔴 判据（原版两个 provider 的方法体，逐条读过）：
    //   · `AlliancesManager : INotificationProvider<AlliancesNotificationBadge>`
    //     （`cpp2il/out_cpp2il_dev_ilspy/AlliancesManager.cs:12` / `:1755`；
    //      机器码 `decomp_full/AlliancesManager__CheckNotification.c`）：
    //       ① `!IsAlliancesUnlocked` ⇒ 空；
    //       ② **`controller.CurrentPlayerCache != null`（已入盟）⇒ 空**；
    //       ③ 否则 ⇒ `Repeat(new AlliancesNotificationBadge(), groupInvitationsCache.Count)`
    //          —— **一条待处理邀请 = 一条通知**（不是「有个 1」）。
    //   · `ChatGlobalManager : INotificationProvider<FriendsBadge>`
    //     （`cpp2il/out_cpp2il_dev_ilspy/ChatGlobalManager.cs:16` / `:3101`；
    //      机器码 `decomp_full/ChatGlobalManager__CheckNotification.c`）：
    //       `Repeat(new FriendsBadge(), PendingPracticeMatches.Count)`
    //       🔴 **注意它不是「好友请求数」**——原版这一格数的是**挂起的练习对局**（别按名字改）。
    //
    // 我们的两个数据源都**真实存在**（不是空壳）：
    //   `SocialData.AllianceName`（null ⇒ 未入盟，判据 = 原版 `CurrentGroupCached`）+ `SocialData.Invitations`；
    //   `ChallengeData.PendingPracticeMatches`。
    public sealed class AlliancesNotificationProvider : INotificationProvider
    {
        public System.Type NotificationType { get { return typeof(AlliancesNotificationBadge); } }
        public System.Collections.Generic.IEnumerable<INotificationProvider> ChildProviders { get { return null; } }

        public System.Collections.Generic.IEnumerable<BadgeNotification> CheckNotification()
        {
            // 已入盟 ⇒ 原版不发（判据 ②）
            if (!string.IsNullOrEmpty(SocialData.AllianceName)) yield break;
            var inv = SocialData.Invitations;
            int n = inv != null ? inv.Count : 0;
            for (int i = 0; i < n; i++) yield return new AlliancesNotificationBadge();
        }
    }

    public sealed class FriendsNotificationProvider : INotificationProvider
    {
        public System.Type NotificationType { get { return typeof(FriendsBadge); } }
        public System.Collections.Generic.IEnumerable<INotificationProvider> ChildProviders { get { return null; } }

        public System.Collections.Generic.IEnumerable<BadgeNotification> CheckNotification()
        {
            var pending = ChallengeData.PendingPracticeMatches;
            int n = pending != null ? pending.Count : 0;
            for (int i = 0; i < n; i++) yield return new FriendsBadge();
        }
    }

    /// <summary>把上面两个 provider 登记进全局聚合器（幂等）。
    /// <para>调用点 = `MainMenuRuntime.Build()` 里紧挨 `BadgeWiring.RegisterDefaults()` 那一句
    /// （那条注释写明「主菜单这条独立建场路必须自己登记 provider」——红点是**读时**算的，
    /// 晚登记不会漏，但也别指望它自己出现）。</para>
    /// <para>⛔ **别改成「先清空再登记」**：provider 表是全局的，清掉会让别的宿主丢档
    /// （同 `BadgeWiring.RegisterDefaults` 那条纪律）。</para></summary>
    public static class SocialBadgeProviders
    {
        static AlliancesNotificationProvider _alliances;
        static FriendsNotificationProvider _friends;

        public static void EnsureRegistered()
        {
            if (_alliances == null) { _alliances = new AlliancesNotificationProvider(); UiBadgeNotificationManager.Register(_alliances); }
            if (_friends == null) { _friends = new FriendsNotificationProvider(); UiBadgeNotificationManager.Register(_friends); }
        }

        /// <summary>自检用：把两个 provider 摘掉并清空缓存的登记句柄（原版无此口）。</summary>
        public static void ResetForTest()
        {
            if (_alliances != null) { UiBadgeNotificationManager.Unregister(_alliances); _alliances = null; }
            if (_friends != null) { UiBadgeNotificationManager.Unregister(_friends); _friends = null; }
        }
    }


    // ==================================================================
    //  🆕 2026-10-31（B107_W13 · N93）—— `AllianceMemberRow` 的第二段
    // ==================================================================
    // 🔴 纪律：本文件被 `账/社交_聊天.tsv` 按行号引用（现读最高 `:2220`）⇒ 这一整段只追加在**文件尾**；
    //    `AllianceMemberRow` 的声明行就地加 `partial`（零行数变化）。

    public static partial class AllianceMemberRow
    {
        /// <summary>#N93 行里 `Ranked Rating` 该显示的串 = 原版 `AllianceMemberEntry.Initialize` 的那一条赛季闸：
        /// `if (member.season == group.currentSeason) value = member.Rating; else value = 0;`
        /// （判据 = `out_cpp2il_dev_ilspy/AllianceMemberEntry.cs:196-207` ·
        /// `decomp_full/AllianceMemberEntry__Initialize.c:118-125`）。
        /// <para>⚠️ 哪一格吃这条闸：prefab 里 `playerRating` 字段落在 **`Ranked Rating`** 那颗 GO 上
        /// （`Alliance Member Entry.prefab`：`playerRating: {fileID: 114976365255789935}` 在该 GO 的组件表里，
        /// 该 GO 的 `m_Name: Ranked Rating`），`draftRating` 落在 `Draft Rating` 上；`Draft` 那格由**限时轮抽活动**
        /// （`TimedDraftEvent`，P3 远端）供值，不走赛季闸。</para>
        /// <para>返回 `null` ⇔ 评级 0：`AllianceRatingDisplay.Initialize(…, disableIfZero: true, …)` 在 0 时整块关闭
        /// ⇒ `Rating()` 的零值支会自动隐藏那两颗子件（见 `Rating` 的注释）。</para>
        /// <para>⚠️ 本地两格都**没有生产写入方**（服务端字段）⇒ 默认 `Season = 0 == CurrentSeason = 0` ⇒ 照常显示，
        /// 既有夹具可见态不变。</para></summary>
        public static string RankedRatingText(SocialData.Member m)
        {
            if (m == null) return null;
            return m.Season == SocialData.CurrentSeason ? m.RankedRating : null;
        }

        // ================================================================================================
        //  🆕 2026-11-01（`B115_W9` · 旧任务 `UI-11`）：**头像三层的渲染队列按【行】分段**
        // ================================================================================================
        //  改前 = `AllianceMemberTab.cs` 那三处队列实参恒 `2`（经 `SocialView.Rect/Cosmetic` 的
        //    `Page.Q + QOff + qOff`）⇒ **所有行同一个号**，行与行之间由「到相机的 3D 距离」决胜
        //    （CLAUDE §三「分层要用渲染队列，不能用 z」那条的同一个根因）⇒ 谁压谁**不定**。
        //
        //  🔴 **判据（原版为什么会重叠、以及重叠时谁在上）**：
        //    · 原版每一行是**一棵独立的 `AllianceMemberEntry` prefab 实例**（`§A·2·3` 独立根
        //      `6030421012472178610`），三层 `Highlight / Image / Border` 是**同一行的子件**
        //      ⇒ uGUI 在**同一 CanvasRenderer 序**里按**兄弟序**画：行内三层按建序叠加、
        //      后建的那一行压前一行（原版**没有**逐行设置 `sortingOrder` 的地方）。
        //    · 重叠是**几何事实**（我们自己量出来的，不是看图猜的）：`HighlightRect` =
        //      `(av.x1, av.y1−3.53, av.x2+3.34, av.y2−36.37)` 再 ×1.9 about center
        //      ⇒ 相对行顶 **−23.25 … +110.15**；行距 = `CellH(100) + CellGapY(7.22)` = **107.22**
        //      ⇒ **相邻两行在 y∈[83.97, 110.15]（26.18px）上真重叠**
        //      （`Image` −23.67…+107.70、`Border` +10.23…+92.34 同理）。⛔ 所以「行与行不重叠」是错的。
        //
        //  🔴 **为什么不塞进页带**：`QOff + L_Art` 这一带（`QBandMember` 3205–3209）只剩 5 个号
        //    （`L_Panel/L_Btn/L_Art/L_Text(+L_Hit)` 已吃到 3208）⇒ 装不下「每行 4 层」。
        //    改用 `QCellBase` 之上那段 **3210–3299**，它与本页**结构互斥**（两条闸都在代码里）：
        //      ① `ShowGeneral` / `ShowTrophies` 每次都 `SetActive(false)` 另一棵（`:457-458` / `:468-469`）
        //         ⇒ 成员行（`GeneralDetails`）与奖杯格（`TrophiesWindow`）**永远不会同时渲染**；
        //      ② 入盟支 `AllianceMemberTab` 与未入盟支 `AllianceSearchTab` 互斥（同一页的两种状态）
        //         —— 与页带 3200–3209 被两支**共用**是同一条前提（`AlliancesTab:124-126`），不新开假设。
        //    ⚠️ 号段容量：90 个号 / 每行 4 层 = **22 档**，而联盟成员上限 `Members: --/20`（原版那一格）
        //       ⇒ `rowNumber` **never 超过 20** ⇒ **一次折叠都不会发生**（`% 22` 只是防御）。
        //    ⚠️ 可见行数上界（另一条独立上界）：视口高 586.42 / 行距 107.22 ⇒ 每列最多 6 行同屏。
        const int QRowArtBase = 3210;   // 这一段与奖杯格带（`QCellBase` 3210）**共用**，靠上面 ①② 两条闸
        const int QRowArtStride = 4;    // 一行 4 层：0 `Highlight` < 1 `Border` < 2 `Image` < 3 字/状态点（1/2 于 2026-11-04 `B140_WQ` 对调，判据 = prefab 子件序）
        const int QRowArtBands = 22;    // 22 行 × 4 层 = 88 个号（3210–3297，3298/3299 留空）

        /// <summary>某一行的**某一层**该用的**页内偏移**（`SocialView.Rect/Cosmetic/Text` 会再加
        /// `Page.Q + QOff` ⇒ 这里把它减掉，传进去落地就是**绝对渲染队列**）。
        /// <para>`rowNumber` = 排序后序号（1 起，`BuildAll` 传的就是 `i + 1`）—— 相邻行 ⇒ 档号 +4，
        /// 所以「后建那一行的 `Border`（+2）> 前一行的 `Image`（+1）」恒成立。</para>
        /// <para>🔴 **为什么第 3 层是「字 / 状态点」而不是别的**：这些件**几何上**必须压在头像的
        /// `Highlight`/`Image` 之上（`Highlight` 实绘 x 从 `r.x1+4.58` 起、`Image` 到 `r.x1+165.69`，
        /// 而 `member index` 占 `x∈[2.52,47.04]`、`member name/role` 从 `149.44` 起、状态点 `52.90…75.46`
        /// 整颗落在头像框里）；它们彼此**不重叠**（三段的 x 区间互斥）⇒ 可以共用一层。
        /// 它们在 y 上都不越过行距（最高的 `member index` 到 97.34 &lt; 107.22）⇒ **不需要跨行次序**。</para>
        /// <para>⚠️ 页没接上（`v`/`Page` 为 null）⇒ 每层退回改前的常量（`2` / `3`）：那种情况下
        /// `v.Rect` 自己就会 NRE，这里的回退只是「别把一个空引用错误伪装成队列错误」。</para></summary>
        static int RowArtQueue(SocialView v, int rowNumber, int layer)
        {
            if (v == null || v.Page == null) return layer < 3 ? 2 : 3;
            // `QOff` 是 `SocialView` 的 `protected abstract`（本类读不到）⇒ 按**宿主类型**取同一份常量
            // （两支各自的 `QOff` 就是在 `AllianceMemberTab:45` / `AllianceSearchTab:15` 里写的那两个）。
            int qOff = v is AllianceSearchTab ? AlliancesTab.QBandSearch : AlliancesTab.QBandMember;
            int band = ((rowNumber < 0 ? 0 : rowNumber) % QRowArtBands) * QRowArtStride;
            return QRowArtBase + band + layer - (v.Page.Q + qOff);
        }
    }
}
