// ShopTabPage.cs —— 从 `Shell/ShopWindow.cs` 里拆出来的（A1506：MonoBehaviour 的类名【必须】与文件名相同，
// 否则 Unity 建不出 MonoScript ⇒ 存场景时被烘成内联 `!u!115` 存根 ⇒ player 加载即崩）。零行为改动。
using UnityEngine;

namespace CardPresentation
{
    // ============================================================ 一页

    /// <summary>商店的一页。原版 `ShopTab : WindowTabBase`（`CardShopTab` / `ItemShopTab` 都继承它）。
    /// **四个页共用这一份 View**（🆕 2026-10-27：第 4 页 = VIP，原版 `VIPCardShopTab : CardShopTab`；前三页逐节点同构、只差时间条的第一个子件，VIP 页多一行 `VIP Status` 与一块非 VIP 遮罩 —— 见类尾）。</summary>
    public class ShopTabPage : WindowTabBase
    {
        /// <summary>🆕 会话444：页类型由离线 storefront 清单（`ShopData.Pages[_page].Tab`）驱动，⛔ 不再按固定页号 switch。
        /// 生产清单：0 Packs = `ShopCrates`（原版 BoosterShopTab）· 1 Gold 真页 = `ShopDaily`（原版 GoldShopTab；枚举槽位复用，枚举本体不在本域白名单）· 2 Items 样例 = `ShopItems` · 3 VIP 样例 = `ShopVip`。
        /// 旧样例夹具清单（仅 Editor 批处理旧断言 · `ShopStorefrontManifest.LegacyFixtureEntries`）：1 = Daily 样例（Daily Shop Tab）· 2 = Items · 3 = VIP。</summary>
        public override WindowTabType Type
        {
            get
            {
                var pages = ShopData.Pages;
                if (pages != null && _page >= 0 && _page < pages.Length) return pages[_page].Tab;
                return WindowTabType.ShopItems;
            }
        }

        MainMenuSubmenuWindow _win;
        Transform _root;
        int _page;

        /// <summary>**没有主图**的商品名（画了占位板 + 出声 —— 红线：不许静默失败）。</summary>
        public readonly System.Collections.Generic.List<string> NoArtOffers =
            new System.Collections.Generic.List<string>();

        /// <summary>🆕 **`Packs Scroll View` 的纵向滚动区**（原版实测：`h=0 v=1 mode=1(**Elastic**)` ·
        /// `inertia=1` · `elasticity=0.1` · `decel=0.135` · `Viewport` 带 `RectMask2D`）。
        /// 2026-10-03 之前**没接** ⇒ 每页第 3 行起（≥5 件商品）**真画到屏外、够不着**
        /// （`Content` 由 `ContentSizeFitter(V=Preferred)` 撑到 `行数×475+7`，视口只有 952.38 高）。</summary>
        MenuScroll _gridScroll;
        /// <summary>自检用：批处理里没有滚轮事件 ⇒ 直调 `MenuScroll` 那几条（**和真滚同一条**）。</summary>
        public MenuScroll GridScroll { get { return _gridScroll; } }

        /// <summary>🆕 **2026-10-13（A435 阶段 2 · 乙 · A26/A465）**：本页 `Packs Scroll View/Viewport`
        /// 那颗 `ViewportClip`（= 原版 `Viewport` 上那个 `RectMask2D`）。
        /// ⚠️ **`Setup()` 会 `DestroyChildren(_root)` 把它整棵清掉** ⇒ 每次 `Setup()` 都要重挂、重赋给
        /// `_gridScroll.ClipNode`（`Setup` 里那两行）；`_gridScroll` 本身**复用**（见 `BuildGrid` 的 `else` 支），
        /// 所以不重赋就会**静默**停在已销毁的那颗组件上（Unity 的 `!= null` 对已销毁对象判 false ⇒ 回落旧路）。
        /// 自检用：`GridScroll.ClipNode` 直接读得到。</summary>
        ViewportClip _gridVp;

        // 🆕 会话451（新口径 · 对齐原版实拍底部的金色横向滚动条）：生产新增强包页（离线自设店 13 件，prefab 时代内容宽 2853.3；🆕 会话453 N-06 运行期校正后内容宽 3054.53 > 视口 1589.3）
        //   原版 `ScrollRect.m_HorizontalScrollbarVisibility = AutoHide(1)` 在**运行期内容溢出时显示滚动条**（uGUI `ScrollRect.cs:1220-1240`
        //   `UpdateOneScrollbarVisibility`：非 Permanent 档 `SetActive(hScrollingNeeded)`；`hScrollingNeeded = content.size.x > view.size.x + .01`）。
        //   旧注释「AutoHide 无条件 SetActive(false)」是误读；原版实拍 `_tmp_view/s450_orig_capture/01_orig_after_nav_shop.png` 底部可见米白滑块。
        //   旧夹具页（legacy/gold fixture）保持旧行为（建、关），既有 B116_W4/W15 断言一条不动；只有生产 `ProductionPacksActive && IsRealOfferPage` 激活并按 Offset/内容比摆滑块。
        Transform _packSbRoot, _packSbHandle;
        // 🆕 会话451续（补齐拖动）：生产九宫格滑块的 9 个子块各挂 WindowButton + PointerLayer.RegisterDrag，直接拖滑块→SetOffset→内容/滑块同步。
        //   与 `MenuScroll.ScrollbarBinding` 的纵向实现同形（这里只读复用公开的 PointerLayer.RegisterDrag / MenuDraw.PointerFramePxFromDesign，不改共享 MenuScroll）。
        readonly System.Collections.Generic.List<WindowButton> _packSbDragButtons = new System.Collections.Generic.List<WindowButton>();
        bool _packSbDragging;
        float _packSbDragStartPx, _packSbDragStartNorm, _packSbPtrPerDesignX = 1f, _packSbShowW;

        /// <summary>🆕 **2026-10-18（N63）**：`TimeCounter` 的两颗字（`RefreshText` / `Time`）——
        /// 换语言时由 <see cref="RefreshLanguageTexts"/> 重设（`Loc` 不发静态事件，见 `Loc.SetLanguage`）。</summary>
        Label _refreshText, _refreshTime;

        /// <summary>🆕 **2026-10-18（N63）**：换语言后重设页内文案。页签文字由 `ShopWindow` 的左栏负责；
        /// 这里只处理本页 `TimeCounter` 那两颗（截图 `10_settings_english.png` 里「可用的」不随语档变）。</summary>
        public void RefreshLanguageTexts()
        {
            if (_refreshText != null) _refreshText.SetText(Loc.T("MenuShop/RefreshCounter"));
            if (_refreshTime != null) _refreshTime.SetText(ShopData.RefreshTime);
        }

        public void SetHost(MainMenuSubmenuWindow win, Transform root, int page)
        { _win = win; _root = root; _page = page; }

        /// <summary>🆕 **2026-10-18**：商品「类型」行（原版 `type`，例 `Booster Pack`）的显示文案。
        /// 官方表有 `MenuShop/ShopItemType/&lt;去空格的类型&gt;` 这一族（现读手写表 5 条 / 官方全表 15 条）⇒ 有键走词条，没键原样
        /// （⛔ 先 `HasAnyTerm` 守一道：三档一起算；只用 `HasEntry` 会让 10 类只落官方全表的类型印原始英文）。</summary>
        static string TypeText(string type)
        {
            if (string.IsNullOrEmpty(type)) return type;
            string key = "MenuShop/ShopItemType/" + type.Replace(" ", "");
            return Loc.HasAnyTerm(key) ? Loc.T(key) : type;
        }

        // ============================================================ 矩形（原版实测）

        /// <summary>页根 = `Tabs` 的整矩形（三页的根都是 `aMin(0,0)/aMax(1,1)/pos(0,0)/sizeDelta(0,0)` ⇒ 撑满父）。</summary>
        public static PxRect PageRect { get { return MainMenuSubmenuWindow.TabsRect; } }

        /// <summary>`daily shop header`：实测 **167.17,70.94 → 1920.00,155.94**（高 **85**）。</summary>
        public static readonly PxRect Header = new PxRect(167.17f, 70.94f, 1920.00f, 155.94f);

        /// <summary>`…/TimeCounter`：实测 **367.47,70.94 → 678.87,150.94**（311.40 × 80）。
        /// 它是个 `HorizontalLayoutGroup`（spacing **5** · `ChildControlW/H = 1` · `ForceExpandW = 0`/`H = 1` ·
        /// `MiddleCenter`）⇒ 两个子件的**位置与尺寸都是算出来的**。</summary>
        public static readonly PxRect TimeCounter = new PxRect(367.47f, 70.94f, 678.87f, 150.94f);

        /// <summary>`Packs Scroll View`：实测 **329.76,127.62 → 1920.00,1080.00**。</summary>
        public static readonly PxRect ScrollView = new PxRect(329.76f, 127.62f, 1920.00f, 1080.00f);

        /// <summary>🆕 **2026-10-04：这个 `Viewport` 上 `RectMask2D.m_Softness` 的原版真值 = (0,25)**
        /// —— **纵向** 25px 渐隐带（x 是硬边）。
        /// 🔴 判据（`d:/4/_tmp_view/q1_rm2d.txt` 扫的是**3 个菜单族包 = 150+1+5 = 156** 个 `RectMask2D`；
        /// ⚠️ **全库是 222 个**，多出来的 65 个在 13 个 `battlearena*`、1 个在
        /// `bundle_scenes_scenes_mainmenuwarpforge` —— 逐包数字 / 两条复现命令 / `m_Script` 的 PathID 判据
        /// → `MenuWindowBase.ClipSoftness` 的注释）。**三页各有一条、值都是 (0,25)**：
        /// ⚠️ **2026-10-05 二次订正（铁律 5）**：这里 2026-10-04 那次写「原来那个 222 **没有出处** ⇒
        /// 该表自己的表头加起来是 156」—— **订过头了**（错因 = 把菜单族那三包当成了全库）；
        /// **222 一直是对的**，本条这几处的取值不受影响。
        ///   · `Card Shop Tab/Packs Scroll View/Viewport`（:177-178）
        ///   · `Daily Shop Tab/Packs Scroll View/Viewport`（:295-296）
        ///   · `Item Shop Tab/Packs Scroll View/Viewport`（:59-60）
        /// ⚠️ 同一批里 `Card Shop VIP Tab Variant` / `Shop Menu Variant/…/Shop Tab` / `Item Shop Tab No Automatic
        ///    Ordering` 也都是 (0,25)，而 `Packs Tab` / `Gold Tab` / `Generic Shop Tab` 是 (0,0) —— **我们只用三页**。
        /// ⚠️ 机制与代价 → `MenuDraw.ApplySoftEdges`（几何等效：按渐隐带内沿切开 + 逐顶点 alpha 斜坡）。</summary>
        public static readonly Vector2 PacksSoft = new Vector2(0f, 25f);

        /// <summary>`…/Content` 上的 `GridLayoutGroup`（原文 `MonoBehaviour`）：
        /// **cell 335.6 × 475** · `spacing (0,0)` · `padding (0,0,7,0)` · `m_Constraint 0`(**Flexible**) · `UpperLeft` / `Horizontal`。
        /// 🔴 序列化里的 `m_ConstraintCount = 2` 是**死值**（UGUI 只在 `FixedColumnCount`/`FixedRowCount` 两档读它）⇒ 真实列数走 Flexible 那条 `floor(Content 宽 ÷ cellSize.x)` = **4**（判据 → `判据/AUD05_state_matrix_商店窗.md` §1·1）。
        /// ⚠️ `ShopTab.Setup` 小屏档还会乘 `contentLayoutElementsSizeMultiplierSmallScreens`（**1.18**）——
        /// 🆕 **2026-10-31（`B106_W14`）已接**：`SmallScreenUI.Enabled` 为真时 `CellW/H` 的**有效值**乘
        /// <see cref="SmallGridScale"/>（判据 `ShopTab.cs:186-235` 逐句：只在 `smallScreenUI` 为真时乘、且
        /// **只乘一次**、乘的是 `gridLayoutContent.cellSize`）。16:9 下两档都是 4 列（4×396.008 = 1584.03 ≤ 1590.24）。</summary>
        public const float CellW = 335.6f, CellH = 475f, GridPadT = 7f;
        public static int GridCols { get { return Mathf.Max(1, Mathf.FloorToInt(ScrollView.W / CellWNow)); } }   // 🔴 2026-10-30（`B103_F5`）：原版 `GridLayoutGroup` 是 **Flexible**，列数 = `floor(Content 宽 ÷ cellSize.x)`；Content 拉伸（`ContentSizeFitter` 只控高）⇒ 宽 ≡ 视口宽 1590.24 ⇒ **4 列**（4×335.6 = 1342.4 ≤ 1590.24 < 5×335.6）。⛔ 别写回 `m_ConstraintCount` 的 2 —— 那是死值。🆕 2026-10-31（`B106_W14`）：格宽改读 `CellWNow`（含小屏 ×1.18 那一档），桌面上与 `CellW` 逐位相同。

        /// <summary>`Empty Collection Warning`：实测 **164.76,42.62 → 1970.00,1080.00**（**比父还宽，左右都溢出**）。</summary>
        public static readonly PxRect EmptyWarn = new PxRect(164.76f, 42.62f, 1970.00f, 1080.00f);
        /// <summary>🔴 **2026-10-18（A891 的续 · 第四轮）：那句空态文案走词条**（原来写死英文 —— 见下）。
        /// <para>键 = 原版那颗 `Warning` 的 `Localize.mTerm` 原文 **`MenuCollection/NoDecksFound`**
        /// （原版 `Collection Menu Variant > Decks Tab … > Empty Collection Warning/Warning` 那一份，
        /// **与本窗这一份同一条 mTerm**）。英文列 = 那颗 TMP 的 `m_text` 原文、**含原版自己的语病**
        /// （`There are no **deck** …` 单数，见 <see cref="TxtEmptyEn"/>）；中文列 = 「在您选择的过滤器中，您的收藏里没有卡组」（2026-10-14 官方 zh-CN 表；原「没有符合当前筛选的卡组」）。</para>
        /// <para>⛔ **别改回 `const`** —— 常量跟不了语言（这正是它原来「中文档印英文」的原因）。
        /// 渲染只读本属性；消费点 = `Build()` 那一处 `_win.Text(ew, TxtEmpty, …)`。</para>
        /// <para>⚠️ 本窗每一页都有商品 ⇒ 它**恒不显示**（`ew.gameObject.SetActive(false)`），
        /// 但文案仍按词条走（将来真出现空列表时直接就是对的）。</para></summary>
        public static string TxtEmpty { get { return Loc.T(TxtEmptyTerm); } }
        /// <summary>上面那条词条的**键**（原版 `Localize.mTerm` 原文；自检/诊断口与
        /// <see cref="TxtEmpty"/> 共用这一份）。</summary>
        public const string TxtEmptyTerm = "MenuCollection/NoDecksFound";
        /// <summary>无卡组那句的**英文兜底**。
        /// 🔴 **2026-10-14 就地订正（铁律 5 · `W4`/`A1803`）**：原来这里写「原版那颗 TMP 的 `m_text` **原文**，
        /// **含原版自己的语病**（`no deck` 单数）—— ⛔ 别顺手修正」—— **两句都错**：
        /// 官方 I2 表 `MenuCollection/NoDecksFound` 的 EN 是 **复数 `decks`**（`There are no decks in your
        /// collection for the selected filters`）⇒ **单数 `deck` 是我们自己写错的、不是原版语病**。
        /// （那串「原版 TMP 原文」是 **prefab 的静态默认值**，不是运行时真值 —— 运行时喂的是 I2 表。）
        /// ⇒ 按用户 2026-10-14 口径「**照抄官方**」取表里的值。
        /// 🔴 **2026-10-31（`B106_W14` · AUD05 收藏窗 §4·3④）**：EN 再补 **` or game mode`** —— 官方 I2 表
        /// （`官方本地化_en+zh-CN.json` 的 `terms["MenuCollection/NoDecksFound"]`）逐字是
        /// `There are no decks in your collection for the selected filters or game mode`；改前那句**少了尾段**，
        /// 而 `Core/Loc.cs:776`（`B106_W12` 已改）喂的正是带 `or game mode` 的表值 ⇒ 两处**必须逐字一致**，
        /// 否则「兜底串 vs 词条串」分叉（`Editor/DeckScene.cs` / `Editor/ShopScene.cs` 各有一条盯着它）。</summary>
        public const string TxtEmptyEn = "There are no decks in your collection for the selected filters or game mode";

        // ---- 格里（相对 `Catalog Item Shop Container` 的 335.6×475；`menu_rect --root-size 335.6x475 --relative`）----
        public static readonly PxRect CellBg = new PxRect(-1f, -1f, 336.60f, 476f);
        /// <summary>`Available Counter`。🔴 **原版的锚点落在 `y = 476`** —— 那是**格子底边之内 1px**
        /// （格子高 475、`background` 是 −1..476）。而它的 TMP 是 **`v = Geometry`（`m_VerticalAlignment 4096`）
        /// + 零高框** ⇒ 垂直方向以锚点为中心 ⇒ **原版自己有半截落在格底之外、和下一行挨着**。
        /// ✅ 2026-11-05（B144-C）按原版改回：框中心 = **476**（22 px 高 ⇒ 465..487），半截出格；宿主断言同步改成**断中心**（B131 UI 三#10）。
        /// ⛔ 别再退回「把整条抬进格子里」（452..474 那一版）；它也⛔ 不再算 `资料/阶段二_商店_原版规格.md` §六 的那条偏离。</summary>
        public static readonly PxRect CellAvail = new PxRect(18.87f, 465f, 315.33f, 487f);
        public static readonly PxRect CellPrice = new PxRect(79.69f, 412.73f, 255.91f, 446.17f);
        /// <summary>🆕 会话445（SHELL-SHOP-002）：Catalog `Price Display > icon` 的**原版布局锚点**。
        /// 判据 = `取证/会话441/shop/menu_dump_Catalog_Item_Shop_Container.txt`：`icon 104.5,413.2 → 137.5,446.2`（33.06×33.06 · ARF 高控宽1:1 · 全高同 Price Display 33.06）。
        /// ⚠️ prefab 该 icon 另有 `m_LocalScale = 1.2`（dump 标「视觉框×1.2 → 39.68²」，上下各溢出钮面约 3px）。本工程按用户验收口径「最终 icon 渲染矩形完整落在价钮可见区内」以**布局框原尺寸 33.06²** 绘制（不再乘 1.2）：中心/锚点仍是原版 `(121.0,429.7)`，只是避免溢出钮面；⛔ 不改文字去躲图标。</summary>
        public static readonly PxRect CellPriceIcon = new PxRect(104.5f, 413.2f, 137.5f, 446.2f);
        /// <summary>🆕 会话445：Catalog `Price Display > text` 原版布局框：dump `140.8,413.2 → 233.1,446.2`（92.22×33.06 · Center/Capline · auto[13.46~40] base39 · 白）。
        /// 旧码用 112.04..247.86，宽度/起点与 dump 不符且与旧 icon 位重叠；恢复成原版 HLG 排出来的位置（icon 右沿 137.5 → 文字框左沿 140.8）。</summary>
        public static readonly PxRect CellPriceText = new PxRect(140.8f, 413.2f, 233.1f, 446.2f);
        public static readonly PxRect CellCount = new PxRect(-1f, 372.23f, 336.60f, 404.78f);
        public static readonly PxRect CellCountText = new PxRect(58.48f, 381.47f, 277.12f, 403.28f);
        public static readonly PxRect CellDrawer = new PxRect(-1f, 52.05f, 336.60f, 381.53f);
        public static readonly Color PriceTint = new Color(0.902f, 0.637f, 0.18f, 1f);       // `40K_button` 的 `m_Color`

        /// <summary>🆕 **2026-10-17（界面线 `T07` · `A1753` #10）**：价签 `Button Text` 的**屏上颜色**。
        /// 原版那一颗挂 `Pragati-Regular Light Cream`，`_FaceColor = (0.992, 0.868, 0.733)`、顶点色白
        /// （屏上 = 顶点色 × 材质色 ⇒ 就是材质本色）。判据 = `资料/普查产出_1017/UI/R_T07_剩余四项.md` §4·2 #10。</summary>
        public static readonly Color PriceInk = new Color(0.992f, 0.868f, 0.733f, 1f);
        /// <summary>🆕 **2026-10-17（`A1753` #5）**：`Available Counter`（`Available: 1/5`）的屏上颜色 ——
        /// 原版材质 `Pragati-Regular Off White Warm`，`_FaceColor = (0.972, 0.937, 0.866)`、顶点白。</summary>
        public static readonly Color AvailableInk = new Color(0.972f, 0.937f, 0.866f, 1f);

        // 🔴 **我们自己划出来的三块**（原版那两行字是 `Card Drawer` 画在卡上的，见文件头）：
        //    名字 / 类型 / 主图**各占一条，谁也不压谁** —— 第一版把两行"顶"在抽屉区底部，
        //    而主图占满整个抽屉区 ⇒ **字压在商品图上**（Cards 页一眼就看出来，而**断言全绿**）。
        public static readonly PxRect CellTypeBand = new PxRect(9f, 282f, 325.6f, 316f);
        public static readonly PxRect CellNameBand = new PxRect(9f, 318f, 325.6f, 366f);
        /// <summary>主图的框：抽屉区**去掉下面那两条文字带**之后的余量。
        /// 🆕 A8：`ItemDrawer.Draw` 的 `box` 就吃它（见 `DrawerStyle` 的注释）。</summary>
        public static readonly PxRect CellArtBox = new PxRect(11f, 64f, 325.6f, 272f);

        /// 🔶 自己设计（非原版）：商店格走抽屉路线时的主图框 / 类型带 / 名字带版式 · 原版走 `ItemDrawer`，这套版式是我们挑的（原版判据拿不到） · TODO(谁定的)｜原注：<summary>🆕 A8：商店格**走抽屉那条路**时用的版式（`ItemDrawer.Draw` 那一份）。三处**我们挑的**：
        /// · `NodeName = "Art"` —— 既有的四条断言按 `FindChild(cell,"Art")` 找主图（`Art` / `ArtPlaceholder` 二选一），
        ///   名字换了那几条会**静默跳过**（`RectOf` 拿不到就 `continue`）⇒ 名字必须留 `Art`。
        /// · `IconFill = 1f` —— `ItemDrawer` 把主图画成 `min(box) × IconFill` 的**居中方块**、
        ///   再按图自身宽高比内接（`ItemDrawer.Square` + `MenuDraw.Rect(keepAspect)`）。
        ///   ⚠️ **它不等于「老路逐像素相同」** —— 2026-10-04（A34-F7）订正：
        ///   老路是**直接内接 `CellArtBox`**（314.6 × 208），而抽屉是**内接一个 208² 的方块**
        ///   ⇒ 只有「图比框宽」（`aspect ≤ 1`，如第 0 格那份）时两者才是同一个矩形；
        ///   **`Sautekh Booster`（959×914，aspect 1.049）会两轴各缩 4.7%**（218.24×208 → 208×198.24）。
        ///   ⇒ 由 <see cref="DrawerBox"/> 把方框按图的宽高比放大，**把两者重新对齐**（那一条现在对 4 件全成立）。
        /// · `QuantityPx / NamePx = 0` —— 数量由这一格自己的 `Counter` 画、名字由 `CellNameBand` 画
        ///   （原版这两个开关来自每条 `ItemDrawerReference.options` 的 `stackable` / `showName`。
        ///   🔴 **2026-10-03 就地更正（铁律 5 · A86）**：原括注「**那张配置表本地没有**」—— **假的**：
        ///   映射表 §② 已把那 20 条记录的 `options` 三字段**逐类型解出**（判据齐）；
        ///   真实原因是**我们还没把它接进来**（见 `ItemDrawer.cs` 文件头）。）</summary>
        public static ItemDrawerStyle DrawerStyle
        {
            get
            {
                var st = ItemDrawerStyle.Default(QCellArt, QCellArt, QCellText);
                st.NodeName = "Art";
                st.IconFill = 1f;
                st.QuantityPx = 0f;
                st.NamePx = 0f;
                return st;
            }
        }

        /// <summary>🆕 **2026-10-04（A34-F7）**：交给 `ItemDrawer.Draw` 的那个「抽屉框」。
        /// <para>抽屉把主图画成 **居中方块**（`min(box) × IconFill`）再按图内接；而这条格子的老路
        /// （`ShopOffer.Art` + `MenuDraw.Rect(..., keepAspect)`）是**直接内接 `CellArtBox`**。
        /// 两者只在 `aspect ≤ 1` 时相等 —— 图比框宽时抽屉那边**两轴各缩 ~4.7%**
        /// （实测 `Sautekh Booster` 959×914：老路 218.24×208，抽屉 208×198.24）。
        /// ⇒ 按图的长宽比把方框放大到刚好装下那个内接矩形（**上限 = 框宽**，再大就会越出 `CellArtBox`）。</para>
        /// <para>判据：原版唯一一份**抽屉几何旁证** —— `Daily Reward Popup Item Drawer` 里那个抽屉实例的
        /// `Content/Image` **与抽屉根同矩形 + `preserveAspect`**（`ItemDrawer.cs` 文件头 §「一条真的几何旁证」）
        /// ⇒ 原版的图是**内接抽屉框**，不是内接一个正方形。⚠️ 方框本身仍**是我们挑的**
        /// （🔴 **2026-10-03 更正（铁律 5 · A86）**：原括注「抽屉 prefab 本地没有」**是假的** ——
        /// 那批 prefab 整棵 dump 得出来；真实原因是我们**还没照 dump 出来的几何改**，见 `ItemDrawer.cs` 文件头 ②），
        /// 但它的目标是「**渲出来的矩形与换路前逐像素相同**」—— 自检对 4 件逐格断这个。</para></summary>
        public static PxRect DrawerBox(PxRect band, float texAspect)
        {
            float a = texAspect > 0f ? texAspect : 1f;
            float side = Mathf.Clamp(band.H * a, band.H, band.W);
            return new PxRect(band.CX - side * 0.5f, band.CY - side * 0.5f,
                              band.CX + side * 0.5f, band.CY + side * 0.5f);
        }

        /// <summary>🆕 A8：本页**走抽屉**的格数（`ItemDrawer`）/ **走兜底**的格数（`ShopOffer.Art` + 占位板）。
        /// 自检拿它断「两条路各走了一次」，**不是**靠数节点反推。</summary>
        public int DrawerCells, FallbackCells;
        /// <summary>没有主图时画的占位板（**中性灰底 + 短名**，不拿别的图冒充）。</summary>
        public static readonly Color ArtPlaceholderTint = new Color(0.16f, 0.16f, 0.18f, 1f);

        public static readonly Color WarnColor = new Color(0f, 0f, 0f, 1f);                  // 原版那行是**纯黑字**

        // 渲染队列：**这一层是「页」**（窗外壳 3005…3014 之下，弹窗 3110+ 之上）
        // 🆕 会话445（SHELL-SHOP-002 修复）：Catalog 价签内部改为三层严格递增：
        //   `QCellPrice(3026)` 价钮底图（及透明命中） < `QCellPriceIcon(3027)` 价格币种小图 < `QCellPriceText(3032)` 价格文字。
        //   旧码把 `Price Icon` 与底图同在 3026 且 icon 先建后画 ⇒ 被后画的 `40K_button` 压在下面（实拍只露左缘 5px 楔形）。
        //   3028..3031 维持 Counter/CounterText/Empty/InfoHit 原档；文字提到 3032 后仍低于上层弹窗/VIP 遮罩（3033+）。
        public const int QHeader = 3020, QHeaderText = 3021, QGrid = 3022,
                         QCellBg = 3023, QCellArt = 3024, QCellText = 3025,
                         QCellPrice = 3026, QCellPriceIcon = 3027, QCellCount = 3028, QCellCountText = 3029,
                         QEmpty = 3030,
                         /// <summary>🔶 自己设计（非原版）：主图上那颗「开卡包详情窗」的命中区（`InfoHit`，矩形 = 主图框 `CellArtBox`）· 为什么必须自己定：原版那颗是 `ShopOfferContainer.OnClick → OpenContainer`（从 offer 取 AssetGroup 0xc 的窗口），而我们用的这族 `CatalogItemContainer` 只画抽屉、不开窗 —— 判据链在这一格断了（`阶段二_商店_原版规格.md` §五·二 末尾）· 调度台 2026-10-31 裁定
                         /// 比价格钮的命中区（`QCellPrice`）**低** —— 两块矩形本来不重叠，
                         /// 真叠上时让**购买**优先（`PointerLayer` 取队列最高的那个）。</summary>
                         QCellInfoHit = 3031,
                         QCellPriceText = 3032;   // 🆕 会话445：价格文字在 Price Icon(3027) 之上（原 3027 与图标同档）

        // ============================================================ 建

        public override void Setup()
        {
            if (_root == null || _win == null) { Debug.LogWarning("[Shop] `ShopTabPage.Setup()` 打在一具**已销毁**的页上（`_page=" + _page + "`）⇒ 跳过（否则会以 `parent == null` 把整页建到场景根、长出孤儿命中区 —— 判据 → `资料/完全复刻/判据/B107_ShopScene孤儿子树.md`）；调用栈：\n" + System.Environment.StackTrace); return; } _win.DestroyChildren(_root);
            NoArtOffers.Clear();
            var page = PageRect;
            var spec = ShopData.Pages[_page];

            // ---- ① `daily shop header`（Grid 族才建；`Line` 出厂 INACT ⇒ 不建）----
            // 🆕 会话444：原版 `Packs Tab` 的 `Header` 出厂 INACT / 无计时器（dump：Header act 空、无 timer PPtr）⇒ 真实 Packs 页**不建整天头**。
            //   Grid 族 fixture 页（Daily/Items/VIP）照旧建头 + TimeCounter；VIP 多一行 VIP Status（非 VIP 整行不建）。
            if (!spec.Flexible)
            {
                var hdr = MainMenuSubmenuWindow.Node(_root, "daily shop header", Header);
                BuildTimeCounter(hdr, spec.TimerAsText); if (_page == VipPage && ShopData.IsVip) BuildVipStatus(hdr);   // VIP 页多一行（原版 `daily shop header/VIP Status`；非 VIP 时整行 `SetActive(false)` ⇒ 不建，见类尾那一段）
            }

            // ---- ② `Packs Scroll View` → `Viewport` → `Content`（GridLayoutGroup）----
            // 🆕 **2026-10-31（`B106_W14`）**：两族的 `Packs Scroll View` **矩形不同**（判据 `AUD05_state_matrix_商店窗.md`
            //   §2·3 vs §2·4）：Grid 族 = `329.76,127.62 → 1920,1080`（1590.24×952.38，页头让出 56.68）；
            //   Flexible 族（本页 = `Packs Tab`/`BoosterShopTab`）= `163.5,0 → 1752.8,1009.1`（相对 `Tabs`）⇒
            //   绝对 **`330.67,70.94 → 1919.97,1080`**（1589.31×1009.06，页头 **INACT** ⇒ 从页顶起）。见 `FlexScrollView`。
            // 🆕 会话447：只有原版 `Packs Tab`（BoosterOfferCell 页）有 `Scrollbar Horizontal` 子树（出厂 INACT）；`Gold Tab` dump 里**没有**该子树 ⇒ 按 builder 区分，不再所有 Flexible 页都建。
            var sv = MainMenuSubmenuWindow.Node(_root, "Packs Scroll View", ScrollRectNow); if (IsFlexiblePage && spec.Builder == ShopCellBuilder.BoosterOfferCell) BuildScrollbarHorizontal(sv);   // 🆕 2026-11-02（`B116_W4` · `B-320`）：`Packs Tab`/`Generic Shop Tab` 的 `Packs Scroll View/Scrollbar Horizontal` 整棵（原版 `m_IsActive: 0`，见 `ScrollbarH` 的 doc）—— **同物理行追加 ⇒ 行数零变化**（本文件被账按 `文件:行号` 引用）
            // ⚠️ `Scroll View`/`Viewport` 自己的 `Image` 是 `UIMask` 且 **alpha = 0** ⇒ 不画
            var vp = MainMenuSubmenuWindow.Node(sv, "Viewport", ScrollRectNow);
            // 🔴 **2026-10-13（A435 阶段 2 · 乙 · A26）**：裁切状态**长在这颗视口节点上** ——
            //   参数 = 原版那两个字段的实读值（判据与逐页出处 → `PacksSoft` 那段注释）：
            //   `m_Padding = (0,0,0,0)` · `m_Softness = (0,25)`（**纵向** 25px 渐隐带、x 是硬边）。
            //   ⚠️ 原来是 `BuildGrid` 里一对「`_win.Clip = ScrollView; _win.ClipSoftness = PacksSoft;`
            //   → 循环 → 两件原样放回」—— **那四行已整对删掉**（留着 = 形参永远非空 ⇒ `Resolve` 第 1 支
            //   ⇒ 节点一个像素都不生效，静默；唯一痕迹 = `ViewportClip.NodeShadowedByParam`）。
            //   ⚠️ **别用 `ViewportClip.Hang`**：那颗走 `MenuDraw.Node`，与这里的
            //   `MainMenuSubmenuWindow.Node` 虽然今天逐句等价，但这一行是既有代码、**只加不换**更稳
            //   （`MenuDraw.Node` / `MenuWindowBase.Node` 等价性 → 两者各自的注释）。
            _gridVp = vp.gameObject.AddComponent<ViewportClip>();
            _gridVp.padding = Vector4.zero;
            // 🆕 2026-10-31（`B106_W14`）：软边**两族不同** —— Grid 族 `RectMask2D.m_Softness = (0,25)`（纵向渐隐带），
            //   Flexible 族 = **(0,0)**（`AUD05_state_matrix_商店窗.md` §2·4 实读：`Packs Tab/Packs Scroll View/Viewport`）。
            //   ⛔ 别把 Grid 那档套过来：那是「照 copy 一个值」的坑（同一份文档 §2·4 就点名两族这个字段**不同**）。
            var soft = IsFlexiblePage ? Vector2.zero : PacksSoft;
            _gridVp.softness = new Vector2Int((int)soft.x, (int)soft.y);
            // 🔴 **2026-10-18（A840 · S1）**：补一句 `CaptureNow()` —— 把**刚写进这个节点的那个矩形**记成基准
            //   （= 框的中心那一帧，口径 → `ViewportClip` 文件头 §①）。⛔ 少了它，这个视口**逐位回落到旧写法**
            //   （实时反推 + `LiveDerivations`）：节点或它的**祖先**被挪过之后，框与被比矩形就**不在同一帧**。
            //   ⚠️ **必须在这里调**（`AddComponent` 之后、`BuildGrid` 之前）：`MenuDraw.ApplyPxRect` 写矩形时
            //   组件还不存在（那一句的穿透写在 `ApplyPxRect` 尾），所以只能由本行补 —— 同 `ViewportClip.Hang`
            //   里那句 `vc.SetBaseRect(r)` 的位置理由（`CardPresentation/Shell/ViewportClip.cs`）。⛔ 别改成 `OnEnable` 里自动抓（文件头 `CardPresentation/Shell/ViewportClip.cs` 明令）。
            _gridVp.CaptureNow();
            var content = MainMenuSubmenuWindow.Node(vp, "Content", ScrollRectNow);
            BuildGrid(content); if (_page == VipPage && !ShopData.IsVip) BuildVipBlock(sv);   // 非 VIP ⇒ 原版把 `playerIsNotVIPObject`（`Packs Scroll View/No VIP` 整块遮罩）打开，见类尾那一段

            // ---- ③ `Empty Collection Warning`（出厂 INACT；原版在列表为空时显示）----
            var ew = MainMenuSubmenuWindow.Node(_root, "Empty Collection Warning", EmptyWarn);
            var wl = _win.Text(ew, TxtEmpty, EmptyWarn.x1, EmptyWarn.x2, EmptyWarn.y1, EmptyWarn.y2, 5,
                               WarnColor, "Warning", 36f, face: TmpFont.Face.LatinCardBody);
            if (wl != null) { wl.SetRenderQueue(QEmpty); MenuDraw.AlignRight(wl, EmptyWarn); }
            // 我们的每一页都有商品 ⇒ **恒不显示**（留着是为了将来真出现空列表时能用）
            ew.gameObject.SetActive(false);

            if (NoArtOffers.Count > 0) WarnNoArt(); if (_page == CratesPage && _win != null && _win.CurrentTab == WindowTabType.ShopCrates) TryOpenContainerArmy();   // 🆕 2026-10-28（B91_W5）crates 支 —— 判据/时机/为什么带 `CurrentTab` 闸，见 `TryOpenContainerArmy` 的 doc（⛔ 别把这两句拆成两行：本文件多处账按 `文件:行号` 钉着）
            // 🔴 2026-12-27 用户裁定（最高优先 · 撤除会话453 在此挂的 🔶 自设计旧版已购卡包入口）：原版商店没有「旧版已购卡包」区块 ⇒ 生产 Setup 不再调用 `ShopLegacyInventoryEntry.Attach`。
            //   旧 7 变体库存无论多少，都不创建/显示任何折叠条、面板、文本、红点或命中区（旧库存原样留在存档：不删/不清零/不改写/不迁移、不扣钱）；正常商店只保留原版 13 件货架 0 价开包。
            //   `Shell/ShopLegacyInventoryEntry.cs` 只作不挂载的存档兼容代码保留（`ProductionMountEnabled=false` ⇒ Attach 恒 null）；开包链/数据层（`BoosterOpenLedger` 等）不动。
            //   （沿用原 4 行占位：本文件多处账按 `文件:行号` 钉着，撤除调用但行数不变。）
        }

        /// <summary>`TimeCounter`（`HorizontalLayoutGroup`：spacing 5 · `ChildControlW/H=1` ·
        /// `ForceExpandW=0` / `H=1` · `MiddleCenter`）。
        /// 🔴 子件的宽是**各自的首选宽**（`ChildControlWidth=1`）—— 文字那种量出来才知道，
        ///    所以只能**先建、量渲染宽、再摆位**（照 UGUI 的语义：整组在容器里居中）。</summary>
        void BuildTimeCounter(Transform hdr, bool asText)
        {
            var tc = MainMenuSubmenuWindow.Node(hdr, "TimeCounter", TimeCounter);
            var parts = new System.Collections.Generic.List<Transform>();
            var widths = new System.Collections.Generic.List<float>();

            if (asText)
            {
                // 🔴 **2026-10-18（第四轮）：这一颗的字走词条** —— 键 = 原版那颗 `RefreshText` 的
                //   `Localize.mTerm` 原文 **`MenuShop/RefreshCounter`**（4 颗同键；`Card Shop Tab` 那颗
                //   TMP = `Refreshes in:`、`Daily Shop Tab` 那颗 = **葡语占位串** `Atualiza em:`
                //   —— 但**同一条 mTerm** ⇒ 原版两页共用一条键，我们也共用）。
                //   ⚠️ 原来读的是 `Shell/ShopData.cs` 里那个**写死的英文常量** `ShopData.RefreshText`
                //   —— 它留着当「原版英文原文」的留档（⛔ 那份文件不在本批白名单里，一个字没动它）。
                //   ⛔ 节点名 `"RefreshText"` 不动（`Editor/ShopScene.cs` 按名找）。
                var lb = _win.Text(tc, Loc.T("MenuShop/RefreshCounter"), TimeCounter.x1, TimeCounter.x2,
                                   TimeCounter.y1, TimeCounter.y2, 5, Color.white, "RefreshText", 30f,
                                   TimeCounter.W, 10f, 30f, 25f, face: TmpFont.Face.LatinCardBody);
                // 🆕 **2026-10-10（A1212 块 6）接上自适应**：原版那一颗四格 = `10 / 30 / 25 / 0`，
                //   出处 = `资料/普查产出_第十会话/R6_包装层战斗与其余.md` §3（块 6 逐处表 =
                //   `资料/普查产出_第十一会话/RA1212_切块表.md` 块 6 #15）。闸（`MenuDraw.TextCore`）三条：
                //   `wrapPx 311.40 > 0` ∧ `autoMinPx 10 > 0` ∧ `fontPx 30 > 10` ⇒ 全真，真生效。
                //   ⚠️ 原版 `折行 = 0` ⇒ `SetAutoFitBox` 顺带打开的 `Normal(1)` 要**显式还原**
                //   （两条路的帮助器都**没有**任何 wrap 还原，见块表那段注）。
                if (lb != null) { lb.SetWrapping(false); lb.SetRenderQueue(QHeaderText); parts.Add(lb.transform); widths.Add(lb.WorldW * 108f); _refreshText = lb; }
            }
            else
            {
                // `Clock Icon`：`LayoutElement.preferredWidth = 26`（实测）。容器的 `ChildControlHeight = 1`
                // 会把它的框撑到内容高（80），但原版那张 `Image` 是 **`preserveAspect`** ⇒ 实际画出来是
                // **26×26 居中**。⇒ 这里直接按 26² 画，别拿 26×80 去拉（那会把钟抻长）。
                // 🔴 节点要**摆在与文字同一套矩形上**（= 容器中心），否则后面那步「只改 x」会把 y 留在错的初值上
                //    —— 第一版就是这么错的：图标画在屏外，而**所有断言全绿**（断言只管「节点在不在」）。
                var ic = MainMenuSubmenuWindow.Node(tc, "Clock Icon",
                                                    new PxRect(TimeCounter.x1, TimeCounter.y1, TimeCounter.x2, TimeCounter.y2));
                const float side = 26f;
                var tex = _win.Art("WF_icon_clock");
                if (tex != null)
                {
                    var q = ImageQuad.Create(ic, tex,
                                             MainMenuSubmenuWindow.Local(ic, TimeCounter.CX, TimeCounter.CY),
                                             LayoutSpace.Px(side), new Vector2(0.5f, 0.5f), "Icon");
                    if (q != null) { q.SetAspect((float)tex.width / tex.height); q.SetRenderQueue(QHeaderText); }
                }
                parts.Add(ic); widths.Add(side);
            }

            // `Time`（`LayoutElement.minWidth = 111.31`，实测）
            // 🆕 **2026-10-10（A1212 块 6）接上自适应**：原版那一颗四格 = `15 / 30 / 25 / 0`
            //   （出处 = `RA1212_切块表.md` 块 6 #16）。闸三条全真（`311.40 > 0` ∧ `15 > 0` ∧ `30 > 15`）。
            //   ⚠️ `折行 = 0` ⇒ 显式还原（同上）。
            var tm = _win.Text(tc, ShopData.RefreshTime, TimeCounter.x1, TimeCounter.x2,
                               TimeCounter.y1, TimeCounter.y2, 5, Color.white, "Time", 30f,
                               TimeCounter.W, 15f, 30f, 25f, face: TmpFont.Face.LatinCardBody);
            if (tm != null)
            {
                tm.SetWrapping(false); tm.SetRenderQueue(QHeaderText); parts.Add(tm.transform); widths.Add(111.31f);
                _refreshTime = tm;
                // 🆕 **2026-10-17（W_A_TimerDisplay）**：真倒计时 —— 原版这一格就是 `TimerDisplay`
                //   （`ShopTab.Setup` → `TimerDisplay.Initialize(CheckTimer(...), "")`）。
                //   🔴 **2026-10-27（B88_J1）就地订正（铁律 5）**：原来写「三页统一按 9 点规则（我们挑的）」——
                //     原版 `SetStore` 第 ① 步是**按页问 `CheckTimer`**、假就**整块隐藏**，只有
                //     `CardShopTab`/`CosmeticsShopTab` 返回 true ⇒ 现在按页分档（见方法 `PageShowsTimer`）。
                //   · 本机时钟（无服务器 —— 本项目允许的偏离）。
                //   · 原版这一颗 `useLastMinutesText = 1` ⇒ 最后 5 分钟描述串换成 `MainMenu/LastMinutes`（`MonoBehaviour_-5363483528564307958.json` 实读；常量 `DAT_1834b3380` = 5.0）。
                if (PageShowsTimer(out System.DateTime _timerDue))
                    TimerDisplay.Attach(tm, () => TimerDisplay.ShopRefreshAt(System.DateTime.Now), "", "商店 TimeCounter", null, TimerDisplay.LastMinutesText());
                else tc.gameObject.SetActive(false);   // 原版 `SetStore()` ②：`CheckTimer` 假 ⇒ 整块 `SetActive(false)`
            }

            // 居中排：总宽 = Σ + spacing×(n−1)，从容器中心往两边分
            float total = 0f;
            for (int i = 0; i < widths.Count; i++) total += widths[i];
            total += 5f * (widths.Count - 1);
            float x = TimeCounter.CX - total * 0.5f;
            for (int i = 0; i < parts.Count && tc.gameObject.activeSelf; i++)   // 整块被 `SetStore` 藏掉时不再量/摆（TMP 在未激活件上量不出尺寸）
            {
                float w = widths[i];
                float cx = x + w * 0.5f;
                var lb = parts[i].GetComponent<Label>();
                if (lb != null) lb.AlignLeftOn(LayoutSpace.FromPixel(x, 0f).x);
                // 🔴 **2026-10-11（A306⑥）**：`− tc.position.x` → `− MenuDraw.PosInDesignSpace(tc).x`
                // ——**同一份量纲病（少除一层父级 `lossyScale`）的窄版（只 x 分量）**。
                // ⚠️ **同一个 `if/else` 的另一支（上一行 `AlignLeftOn`）2026-10-11（A228）已经修过了**
                // （`Battle/Label.cs` 的 `ParentXInDesignSpace()` 除的是**标签父件** = `tc` 的 `lossyScale`）
                // ⇒ 这一支原来**一支修了一支没修**（同一处代码两个分支两套口径）。本次把两支对齐：
                // · `AlignLeftOn` 除 `tc.lossyScale.x`；本行除 `tc.parent.lossyScale.x`（`PosInDesignSpace` 的语义）。
                // · **两者在「`tc` 自己不带 `localScale`」时逐位同值** —— 而 `tc` 是
                //   `MainMenuSubmenuWindow.Node(hdr, "TimeCounter", TimeCounter)` 建的（只写 `localPosition`
                //   ⇒ `localScale = 1`）⇒ **本处两支口径现在完全一致**。
                // · ⚠️ 若哪天有人给 `tc` 挂 `localScale`，两支会分家；那时按 `PosInDesignSpace` 这条统一
                //   （`AlignLeftOn` 那边是 `Battle/Label.cs` 的公共件，不在本批白名单）。
                // 📌 `k == 1`（缩放开关出厂关着）时与改前**逐位相同**。
                // 🔴 **改坏法**：换回裸 `tc.position.x` ⇒ **今天一条现有断言都不会红**
                // （`k == 1` 两式逐位相同 ⇒ 这是**潜伏缺陷**）⇒ 要补的两态断言写在
                // `资料/普查产出_1011/W4_子3.md` §四，由调度台安排。
                else parts[i].localPosition = new Vector3(
                        LayoutSpace.FromPixel(cx, 0f).x - MenuDraw.PosInDesignSpace(tc).x,
                        parts[i].localPosition.y, 0f);
                x += w + 5f;
            }
        }

        /// <summary>`GridLayoutGroup`：`cellSize (335.6,475)` · `spacing (0,0)` · `padding.top 7` ·
        /// `constraint Flexible / count 2` · `startCorner UpperLeft` · `startAxis Horizontal`
        /// ⇒ 格位 = `(col, row) × (335.6, 475) + (0, 7)`（相对 `Content` 左上角）。
        /// 🆕 **2026-10-03：接上纵向滚动 + 裁切**（原来第 3 行起真画到屏外）——
        /// 原版这一件是 `ScrollRect(h=0 v=1 mode=1(**Elastic**) · inertia=1 · elasticity=0.1 · decel=0.135)`
        /// + `Viewport` 上的 `RectMask2D`（`menu_dump.py bundle_menus_assets_all "Card Shop Tab"` 实读）。
        /// 🆕 **2026-10-31（`B106_W14`）：两族分家**（判据 `判据/AUD05_state_matrix_商店窗.md` §1·3/§1·4/§2·2/§2·4/§3·1）：
        /// · **Grid 族**（Cards/Daily/Items/VIP）= 纵向滚动 · `cellSize 335.6×475`（小屏 ×1.18）· 列数现算 · `pad.top 7`；
        /// · **Flexible 族**（本页 = Crates/Boosters，原版 `BoosterShopTab` ↔ prefab `Packs Tab`）=
        ///   **横向滚动**（`ScrollRect h=1 v=0`）· **恒 2 行** · `itemSize`/`spacing`/`padding` 见下方
        ///   `FlexItemW…`（🆕 会话453 N-06：**原版运行期实测** 343×266 actual @1600×900 ⇒ 设计 px 411.6×319.2，
        ///   列距 355 / 行距 277 actual；序列化 prefab 的 372.9×427.9 / 28,32 / 50,25,25,0 是陈旧静态值，
        ///   只在显式旧夹具模式 `PrefabFlex*` 里保留给既有断言）。小屏 ×1.05 仍只乘 itemSize。列数由**件数**决定（`ceil(n/2)`，序列化 `columns 200` 只是上限）。
        /// </summary>
        void BuildGrid(Transform content)
        {
            var offers = ShopData.Offers(_page);
            var pageSpec = (_page >= 0 && _page < ShopData.Pages.Length) ? ShopData.Pages[_page] : default(ShopData.PageSpec);
            // 🆕 A8：两条路的计数**每次重建都归零**（`Setup` 与滚动回调都会走到这儿）
            DrawerCells = 0; FallbackCells = 0; OfferCells = 0; GoldCells = 0;
            bool flex = IsFlexiblePage;
            float cw = PageCellW, ch = PageCellH;
            // 🆕 会话453（N-06）：Flexible 的间距/留白按「运行期校正值（生产） / prefab 静态值（仅旧夹具）」分档；
            //   Grid 族不进这支。位置与内容宽仍走原版 `FlexibleGridLayout` 那两条式子，只是代入值换成原版运行期实测。
            float fGapX = flex ? FlexGapXNow : 0f, fGapY = flex ? FlexGapYNow : 0f;
            float fPadL = flex ? FlexPadLNow : 0f, fPadR = flex ? FlexPadRNow : 0f, fPadT = flex ? FlexPadTNow : 0f;
            // 列 / 行 / 内容两端（两族各一套式子；Grid 族 = 原来的算式，逐位未变）
            int cols = flex ? Mathf.Max(1, (offers.Length + 1) / 2) : GridCols;
            int rows = flex ? Mathf.Min(2, Mathf.Max(1, offers.Length)) : (offers.Length + cols - 1) / cols;
            // Grid：`ContentSizeFitter(Vertical = Preferred)` ⇒ 内容高 = 行数 × 475 + 7（原版就是这个式子；小屏档下 475→560.5 而 pad 7 **不乘**）
            float contentH = rows * ch + GridPadT;
            // Grid：原版 `Content` 是**拉伸**的（`ContentSizeFitter` 只控高、anchors (0,0)-(1,1)）⇒ 宽 = 视口宽 **1590.24**，⛔ 不是 `列数×格宽`（那只占左半边 1342.4、右余 247.84 —— `m_ChildAlignment = 0 UpperLeft` 不留左侧）。
            // Flex：`Content` 宽由件数给出（`FlexibleGridLayout.cs:270-280`）= (itemW+gapX)×cols − gapX + padL + padR
            //   🆕 会话453（N-06）：生产档代入运行期校正值（itemW 411.6 · gapX 14.4 · padL 24.53 · padR 62.4）
            //   ⇒ 13 件 / 7 列 = 3054.53 设计 px；旧夹具档代入 prefab 静态值（372.9 / 28 / 50 / 25）逐位同旧。
            float contentW = flex ? (cw + fGapX) * cols - fGapX + fPadL + fPadR : ScrollRectNow.W;
            var vpRect = ScrollRectNow;

            if (_gridScroll == null)
            {
                // 原版各 `… Shop Tab/Packs Scroll View` 灵敏度 = 1.0（D_N29）；Flexible 族也是 1.0（序列化未另给）
                _gridScroll = flex ? MenuScroll.LeftAligned(vpRect, contentW, 1f)   // 原版 `Packs Tab`：`ScrollRect h=1 v=0` ⇒ **横向**
                                   : MenuScroll.TopAligned(vpRect, contentH, 1f);
                // 🔴 档位 = 原版 `m_MovementType = 1` ⇒ UGUI **Elastic**（真值 `0 Unrestricted / 1 Elastic / 2 Clamped`；
                //    本文件原注释写的「`mode=1(Clamped)`」是【反的】，2026-10-04 已在
                //    `资料/阶段二_滚动与指针_原版规格.md` §一 订正 —— A28 把行为补上）。
                //    判据（原始 JSON 实读，逐页都读过）：`python 工具/menu_dump.py bundle_menus_assets_all "<页名>"`
                //    ⇒ `Card Shop Tab` / `Daily Shop Tab` / `Item Shop Tab`（= 我们那三页）的 `Packs Scroll View`
                //    **都是 `h=0 v=1 mode=1`**（⚠️ 包里另有 `Generic Shop Tab` 那种**不在我们三页里**的同类件，别拿它当判据）。
                //    🆕 Flexible 族 `Packs Tab` 是 `h=1 v=0`、同 `mode 1 / inertia 1 / 0.1 / 0.135`（`AUD05…商店窗.md` §2·4）。
                _gridScroll.Elastic = true;
                _gridScroll.Owner = _root.gameObject;
                _gridScroll.OnChanged = RebuildForScroll;
                PointerLayer.RegisterScroll(_gridScroll);
            }
            else
            {
                // 切页/换内容 ⇒ 同一份滚动区只改两端（**别新建** —— 旧注册条目的 `Owner` 是窗口根、不会自己死）
                // ⚠️ `ContentX1/2` 在纵向档装的是 **y** 两端、横向档装的是 **x** 两端（`MenuScroll` 自己的约定，别混）
                _gridScroll.ContentX1 = flex ? vpRect.x1 : vpRect.y1;
                _gridScroll.ContentX2 = flex ? vpRect.x1 + contentW : vpRect.y1 + contentH;
                _gridScroll.Stop();                 // 旧速度别带到新内容上
            }
            // Grid 族：内容比视口窄 ⇒ 横向本来就没有可滚的余地（原版 `h=0`）
            // Flex 族相反：`h=1 v=0` ⇒ 竖向不可滚，横向由件数决定

            // 🔴 **2026-10-13（A435 阶段 2 · 乙 · A465）**：构建循环那一路（「整块在视口外 ⇒ 不建」）
            //   也要吃那颗视口节点。⚠️ **每次 `BuildGrid` 都重赋** —— `Setup()` 会把上一轮那颗节点整棵
            //   销毁，而 `_gridScroll` 是**复用**的（上面那个 `else` 支）⇒ 不重赋就会静默停在已销毁的组件上。
            _gridScroll.ClipNode = _gridVp;
            // 🆕 会话451：生产增强包页的底部横向滚动条（与 Offset/内容比同步；旧夹具页此调用为空操作）。
            SyncPackScrollbar(contentW, vpRect);

            // 🔴 **`Clip` 与 `ClipSoftness` 那一对（旧写法）已在 2026-10-13 删掉** —— 见 `Setup()` 里
            //    `_gridVp` 那一段：状态现在长在 `Packs Scroll View/Viewport` 那颗 `ViewportClip` 上，
            //    本循环里所有件（`_win.Rect` / `_win.Text` / `_win.AddHit` 建的）都挂在 `Content` 之下
            //    ⇒ 沿父链解析到**同一份**（框 = `ScrollRectNow` 反推、`pad` 全 0、`softness` = (0,25) 或 (0,0)）。
            //    ⚠️ 原来那一段留着的理由（「谁设 `Clip` 谁顺手把 `ClipSoftness` 设对」）随字段一起作废。
            for (int i = 0; i < offers.Length; i++)
            {
                int col, row;
                float x1, y1;
                if (flex)
                {
                    // `FlexibleGridLayout`：子件位置 = (pad.left + col×(itemW+gapX), pad.top + row×(itemH+gapY))。
                    // 🔴 **填法 = 先往下填满 `rows` 再换列**（不是先往右填）：判据 = `FlexibleGridLayout__DoesItemFit.c`
                    //   （它从 `(param_2 = 起始行, param_3 = 固定列)` 起 **行 +1 逐个试**，列不动）＋ 序列化 `rows 2` /
                    //   `columns 200`（上限）⇒ 列数 = `ceil(n/2)`、`col = i / 2 · row = i % 2`。
                    col = i / 2; row = i % 2;
                    // 🆕 会话453（N-06）：生产档用运行期校正的 gap/pad；`cw/ch` 已含小屏 ×1.05（只乘 itemSize，与原版 Setup 一致）。
                    x1 = vpRect.x1 + fPadL + col * (cw + fGapX);
                    y1 = vpRect.y1 + fPadT + row * (ch + fGapY);
                }
                else
                {
                    col = i % cols; row = i / cols;
                    x1 = vpRect.x1 + col * cw;
                    y1 = vpRect.y1 + GridPadT + row * ch;   // 内容坐标（偏移 0 时）
                }
                var rc = new PxRect(x1, y1, x1 + cw, y1 + ch);
                var r = _gridScroll.Shift(rc);                        // 内容坐标 → 屏幕坐标（**只做偏移**）
                if (!_gridScroll.Intersects(r)) continue;             // 整格在视口外 ⇒ 不建（点击区也没了）
                // 🆕 会话444：真实 Packs 页 → 独立 builder `BoosterOfferCell`（原版 Booster Offer Container）；Catalog `BuildCell` 只留 fixture 页。
                if (pageSpec.Builder == ShopCellBuilder.BoosterOfferCell)
                    BuildOfferCell(MainMenuSubmenuWindow.Node(content, "BoosterOfferContainer_" + i, r), r, i, offers[i]);
                else if (pageSpec.Builder == ShopCellBuilder.GoldInAppOfferCell)
                    BuildGoldCell(MainMenuSubmenuWindow.Node(content, "InAppShopContainer_" + i, r), r, i, offers[i]);
                else
                    BuildCell(MainMenuSubmenuWindow.Node(content, "CatalogItemShopContainer_" + i, r), r, i, offers[i]);
            }
        }

        // ============================================================ 🆕 2026-12-26（会话444 · B2 Phase B 第一片）：真实 Packs 页
        //  原版 `Packs Tab`（`BoosterShopTab`）的每个 offer 挂一颗 `Booster Offer Container`（`Shell/BoosterOfferCell.cs`）。
        //  与 Catalog `BuildCell` 彻底分家：Catalog 常量/几何/旧断言（fixture 页）一个字没动。

        /// <summary>本页是不是真实卡包货架页（清单 `Builder == BoosterOfferCell`）。</summary>
        public bool IsRealOfferPage { get { return _page >= 0 && _page < ShopData.Pages.Length && ShopData.Pages[_page].Builder == ShopCellBuilder.BoosterOfferCell; } }

        /// <summary>自检读口：最近一页重建时真实货架 builder 建了几格。</summary>
        public int OfferCells { get; private set; }
        /// <summary>自检读口：真实货架页缺图（底图/立绘）出声次数（每次重建累计）。</summary>
        public static int OfferMissingArtWarnings { get; private set; }
        public static void ResetOfferCountersForTest() { OfferMissingArtWarnings = 0; }

        void BuildOfferCell(Transform cell, PxRect r, int idx, ShopOffer o)
        {
            OfferCells++;
            if (!string.IsNullOrEmpty(o.Art) && BoosterOfferShelf.OfferArtTexture(o.Art) == null)
            {
                OfferMissingArtWarnings++;
                if (!NoArtOffers.Contains(o.Name)) NoArtOffers.Add(o.Name);
            }
            // 价签文字 = 与 `PriceTextForTest` 同一份 `PriceTextOf`；价钮硬禁 = `PriceButtonBlocked`（真实未接线恒真，除非已拥有走 Open）。
            int captured = idx;
            string txt = PriceTextOf(idx);
            bool blocked = PriceButtonBlocked(idx);
            bool owned = IsOwnedCell(idx);
            BoosterOfferCell.Build(_win, cell, r, idx, o, txt, blocked, owned,
                                   () => OpenBoosterInfo(captured),
                                   () => ClickOfferPrice(captured));
        }

        /// <summary>自检读口：真实货架页每格 `(WindowButton whole, WindowButton price)`（找不到对应节点给 null）。
        /// whole = `BoosterOfferContainer_i/raycast target` 上的 `WindowButton`；price = `…/name-bg/Price Display Button/Hit` 上的 `WindowButton`。</summary>
        public void OfferButtonsForTest(int idx, out WindowButton whole, out WindowButton price)
        {
            whole = null; price = null;
            var content = _root != null ? _root.Find("Packs Scroll View/Viewport/Content") : null;
            var cell = content != null ? content.Find("BoosterOfferContainer_" + idx) : null;
            if (cell == null) return;
            var rt = cell.Find("raycast target");
            whole = rt != null ? rt.GetComponent<WindowButton>() : null;
            var pb = cell.Find("name-bg/Price Display Button");
            var hit = pb != null ? pb.Find("Hit") : null;
            price = hit != null ? hit.GetComponent<WindowButton>() : null;
        }

        // ============================================================ 🆕 2026-12-26（会话447 · SHELL-SHOP-001 续）：原版 Gold Tab 真页（GoldShopTab / InAppOfferContainer）
        //  生产页 1 `store.gold`：原版 `Gold Tab` 壳（Flexible 两行，无 header/计时/滚动条子树）+ `GoldOfferShelf` 5 档官方词条 + `GoldOfferCell`。
        //  与 Packs 真货架（IsRealOfferPage）分开：Gold 是真钱 IAP，⛔ 不走容器账本/开包/旧模拟库存；价签 `--` + 灰硬禁，直调 Buy 回 BuyRealMoney。

        /// <summary>本页是不是 Gold Tab 真页（清单 `Builder == GoldInAppOfferCell`；生产仅页 1；夹具模式恒 false）。</summary>
        public bool IsRealGoldPage { get { return _page >= 0 && _page < ShopData.Pages.Length && ShopData.Pages[_page].Builder == ShopCellBuilder.GoldInAppOfferCell; } }

        /// <summary>自检读口：最近一页重建时 Gold `InAppOfferContainer` builder 建了几格。</summary>
        public int GoldCells { get; private set; }
        /// <summary>自检读口：整卡点击请求 Gold 详情（原版 OnClick→Popup；离线暂无该弹窗，只出声计数）的次数 / 最近下标。</summary>
        public static int GoldInfoRequests { get; private set; }
        public static int LastGoldInfoPage = -1, LastGoldInfoIndex = -1;
        public static void ResetGoldCountersForTest() { GoldInfoRequests = 0; LastGoldInfoPage = -1; LastGoldInfoIndex = -1; GoldOfferCell.ResetArtGapNoteForTest(); }

        void BuildGoldCell(Transform cell, PxRect r, int idx, ShopOffer o)
        {
            GoldCells++;
            int captured = idx;
            string txt = PriceTextOf(idx);
            bool blocked = PriceButtonBlocked(idx);
            GoldOfferCell.Build(_win, cell, r, idx, o, txt, blocked,
                                () => RequestGoldInfo(captured),
                                () => ClickOfferPrice(captured));
        }

        /// <summary>Gold 整卡点击：原版 `InAppOfferContainer.OnClick → OpenWindow(EventComponentReferenceType.Popup)`；
        /// 离线 Gold 详情弹窗未复刻 ⇒ 只记请求 + 出声（⛔ 不扣款、不发起支付、不冒充已打开原版弹窗；如实列缺口）。</summary>
        void RequestGoldInfo(int idx)
        {
            GoldInfoRequests++; LastGoldInfoPage = _page; LastGoldInfoIndex = idx;
            var offs = ShopData.Offers(_page);
            string nm = offs != null && idx >= 0 && idx < offs.Length ? offs[idx].Name : ("#" + idx);
            Debug.Log("[Shop][Gold] 整卡点击「" + nm + "」：原版 InAppOfferContainer.OnClick 打开 offer Popup；离线 Gold 详情弹窗尚未复刻 ⇒ 本次只记录请求（不扣款/不发起支付）");
        }

        /// <summary>自检读口：Gold 页每格 `(WindowButton whole, WindowButton price)`。
        /// whole = `InAppShopContainer_i/raycast target`；price = `…/name-bg/Price Display Button/Hit`。</summary>
        public void GoldButtonsForTest(int idx, out WindowButton whole, out WindowButton price)
        {
            whole = null; price = null;
            var content = _root != null ? _root.Find("Packs Scroll View/Viewport/Content") : null;
            var cell = content != null ? content.Find("InAppShopContainer_" + idx) : null;
            if (cell == null) return;
            var rt = cell.Find("raycast target");
            whole = rt != null ? rt.GetComponent<WindowButton>() : null;
            var pb = cell.Find("name-bg/Price Display Button");
            var hit = pb != null ? pb.Find("Hit") : null;
            price = hit != null ? hit.GetComponent<WindowButton>() : null;
        }

        /// <summary>滚动回调（`MenuScroll.OnChanged`）—— 只重画栅格，不重建整页
        /// （整页重建会把页头、页签、滚动区登记一起搅动）。
        /// 🔴 **幂等**：必须先清 `Content` 的子节点（同 `ForgeTab.BuildArmyItems` 那条教训 —— 不清就越建越多）。</summary>
        void RebuildForScroll()
        {
            var content = _root.Find("Packs Scroll View/Viewport/Content");
            if (content == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(content.GetChild(i).gameObject);
            NoArtOffers.Clear();
            BuildGrid(content);
            if (NoArtOffers.Count > 0) WarnNoArt();
        }

        /// <summary>「有商品没有主图」这条**出声**（红线：不许静默失败）。</summary>
        void WarnNoArt()
        {
            Debug.LogWarning("[Shop] ⚠️ 第 " + (_page + 1) + " 页有 " + NoArtOffers.Count
                             + " 件商品**没有主图**（画的是中性灰占位板，**没拿别的图冒充**）："
                             + string.Join("、", NoArtOffers.ToArray())
                             + " —— 原版这一步是服务端给的货图，我们编的商品表里没填 `Art`（正本 §六 第 2 条）");
        }

        /// <summary>一格 `Catalog Item Shop Container`。格里几何照 `menu_rect --root-size 335.6x475 --relative` 原文。
        /// 🔴 **名字 / 类型两行是我们加的**（原版这两行由 `Card Drawer` 把卡画出来）。
        /// 🔴 **2026-10-03 就地更正（铁律 5 · A86）**：本行原来接着写「而我们没有 `ItemDrawerConfig` 那张
        /// 『类型 → 抽屉 prefab』表」—— **假的**：那张表 **2026-10-04 已整张解出**
        /// （`资料/普查产出_1004/ItemDrawerConfig_映射表.md`；我们的那份在 `ItemDrawer.ItemTypeSets`）；
        /// 我们缺的是**`Card Drawer` 那个抽屉变体本身没建** ⇒ 抽屉那一侧画的是**我们自建的 4 个抽屉**。
        /// 🆕 **2026-10-03（A8）**：主图改走 **原版那条链** `ItemDrawer.Draw(..., DrawerOverride.Shop, ...)`
        /// （见下面那段注释），老路（`ShopOffer.Art` + 占位板）**原样留着当兜底**。</summary>
        void BuildCell(Transform cell, PxRect r, int idx, ShopOffer o)
        {
            // `background`：`UI_Deck_Selection_Back_simple`（**Simple**，不是 Sliced）+ `Mask(showGraphic=1)`
            _win.Rect(cell, "UI_Deck_Selection_Back_simple",
                      CellRect(r, CellBg), "background", QCellBg);

            // 商品主图（原版 `background` 的 `m_Sprite` 是 0、运行期由服务端赋图）
            // ⚠️ **主图的框是「抽屉区去掉下面两条文字带」** —— 第一版让它占满整个抽屉区，
            //    于是我们加的那两行字**压在商品图上**（Cards 页一眼可见，而**断言全绿**）。
            //
            // 🆕 **2026-10-03（A8）：补上原版那条链** —— `CatalogItemContainer.OnInitialize` 原版干的是
            //   `ItemDrawer.Draw(this.drawerHolder, item, 1, DrawerOverride.Shop(0x14), 0)`
            //   （`d:/2/tools/decomp_full/CatalogItemContainer__OnInitialize.c` 逐步读出来的），
            //   **不是**自己填一张图。我们此前是自己填 `ShopOffer.Art`。
            // 🔴 **这条链是【加法】**：`ItemDrawer.HasArt(spec, Shop)` 为真 ⇒ 走抽屉；
            //    **为假 ⇒ 下面那条老路（`ShopOffer.Art` + 占位板）一字不动**。
            //    ⇒ 今天只有 Cards 页那 4 件卡包走抽屉（它们有图）；Daily/Items 页 6 件 `Art = null`
            //      ⇒ `Spec` 判 `Unknown` ⇒ `HasArt` 假 ⇒ 照旧走占位板 + 出声。
            // ⚠️ `spec` 的 id 用**商品名**当替身 —— 原版那个 id 是服务端 `ObtainableItem.targetId`，
            //    我们的 `ShopOffer` 里没有这一栏（`ShopData.cs` **不在本次白名单**）⇒ **这是我们挑的**。
            var spec = ItemDrawer.Spec(o.Name, o.Art, ShopData.ShortName(o.Name));
            if (ItemDrawer.HasArt(spec, DrawerOverride.Shop))
            {
                DrawerCells++;
                // 🔴 **抽屉框按图的长宽比放大**（A34-F7）—— 否则图比框宽的那几件会两轴各缩 ~4.7%，
                //    而断言只覆盖第 0 格 ⇒ 静默。判据与算式 → `DrawerBox` 的注释。
                var artBand = CellRect(r, CellArtBox);
                var artTex = CardArt.MenuUi(o.Art);
                var artBox = artTex != null && artTex.height > 0
                           ? DrawerBox(artBand, (float)artTex.width / artTex.height)
                           : artBand;
                var drew = ItemDrawer.Draw(cell, artBox, spec, 1, DrawerOverride.Shop, DrawerStyle);
                // 红线：不许静默失败 —— 判据说「有图」却没画出来 / 落了占位板 / 用了退档图，都要出声
                if (drew.Node == null)
                    Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件 `" + o.Name
                                     + "`：`ItemDrawer.HasArt` 说**有图**，可 `Draw` 什么都没画（`Drawer = "
                                     + (drew.Drawer ?? "<null>") + "`）");
                else if (drew.Placeholder)
                    Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件 `" + o.Name
                                     + "`：抽屉**落了占位板**（图名 `" + o.Art + "` 运行时取不到）");
                else if (drew.FallbackArt)
                    Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件 `" + o.Name
                                     + "`：抽屉用了**退档图**（`" + drew.Art + "`）");
            }
            else if (!string.IsNullOrEmpty(o.Art))
            {
                FallbackCells++;
                _win.Rect(cell, o.Art, CellRect(r, CellArtBox), "Art", QCellArt, null, true);
            }
            else
            {
                FallbackCells++;
                // **没有主图 ⇒ 画一块占位板并出声**（不拿别的图冒充；红线：不许静默失败）
                // 🔴 **不要铺满整个主图框** —— 第一版就是铺满的，实拍出来是**一大块灰板**，
                //    看着像「这一格坏了」。改成**小一号居中的板 + 物品短名**（同战役奖励窗那套）。
                if (!NoArtOffers.Contains(o.Name)) NoArtOffers.Add(o.Name);
                var ar = CellRect(r, CellArtBox);
                var pr = new PxRect(ar.CX - 84f, ar.CY - 84f, ar.CX + 84f, ar.CY + 84f);
                _win.Rect(cell, null, pr, "ArtPlaceholder", QCellArt, ArtPlaceholderTint);
                // 🔴 **2026-10-09（A1173）**：autosize 收进 `Text` 的形参（原来是先 `Text`、再手工补一次）。
                //    ⚠️ 框 = **内缩 8 之后那一格**（`pr.W−16` × `pr.H−16`）—— 与上面那对 `x1+8/x2−8` 同一个框。
                var pl = _win.Text(cell, ShopData.ShortName(o.Name), pr.x1 + 8f, pr.x2 - 8f,
                                   pr.y1 + 8f, pr.y2 - 8f, 5, new Color(0.78f, 0.78f, 0.82f, 1f),
                                   "PlaceholderName", 24f,
                                   wrapPx: pr.W - 16f, autoMinPx: 14f, autoMaxPx: 24f, face: TmpFont.Face.LatinCardBody);
                if (pl != null) pl.SetRenderQueue(QCellText);
            }

            // 🆕 2026-10-03（§三 第 29 条 A6）：`Booster Pack` 那一类商品 —— **点主图开 `Booster Info Popup`**。
            // 🔴 **入口是我们定的、不是复刻**：原版走 `ShopOfferContainer.OnClick → OpenContainer`
            //    （从 offer 取 AssetGroup 0xc 的窗口），而**我们用的这族 `CatalogItemContainer`
            //    只画抽屉、不开窗**（2026-10-03 查实；判据 → `阶段二_商店_原版规格.md` §五·二 末尾）。
            //    只在卡包上接：那扇窗的内容是**卡包保底进度**，非卡包商品套不上。
            if (o.Type == "Booster Pack")
                // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B12）**：原版
                //   `Shop Menu Variant/…/Comsetic Item Shop Container/raycast target` = **`Purchase Click`**
                //   ⇒ cue 落 `PurchaseCue`。⚠️ 语义差异（我们这颗是「开 `BoosterInfoPopup`」、原版是
                //   `OpenContainer`）属界面线既有账，本次只归音。
                MenuDraw.Hit(cell, "InfoHit", CellRect(r, CellArtBox), QCellInfoHit, () => OpenBoosterInfo(idx),
                             clickCue: WindowSounds.PurchaseCue);

            // 🆕 **2026-10-18（第五十一会话 · 真机「中英混排」）**：类型行原来直接印 `o.Type`（英文）。
            //   官方表有 `MenuShop/ShopItemType/<去空格的类型>` 那一族 ⇒ 有键就走词条，没键原样。
            //   ⚠️ 先 `HasEntry` 守一道：`Loc.T` 缺键会把**键名**印出来（本会话商店页签就栽过一次）。

            // 我们加的两行字（**标明是我们加的**；各自一条带，谁也不压谁）
            // 🔴 **必须开自适应字号**：`Ultramarines Booster` 在 fs30 下实测宽 **328px**，
            //    而名字带只有 **316.6px** ⇒ `AlignRight` 之后**左边越出格子 2.8px**
            //    （同 `资料/已知的坑.md` 那条「AutoFitBox：字号对而溢出，自检照样全绿」）。
            //    ⚠️ 顺序：**先 `SetAutoFitBox` 再 `AlignRight`** —— 对齐是按**当前**文字宽度算的。
            //    🔴 **2026-10-09（A1173）**：那一刀 `SetAutoFitBox` 收进 `Text` 的形参；**次序不变**
            //      （漏斗里那两步排在返回之前 ⇒ 仍早于下面这句 `AlignRight`）。
            {
                var tyR = CellRect(r, CellTypeBand);
                var ty = _win.Text(cell, TypeText(o.Type), tyR.x1, tyR.x2, tyR.y1, tyR.y2, 5,
                                   new Color(0.717f, 0.717f, 0.717f, 1f), "Type", 26f,
                                   wrapPx: tyR.W, autoMinPx: 16f, autoMaxPx: 26f, face: TmpFont.Face.LatinCardBody);
                if (ty != null)
                {
                    ty.SetRenderQueue(QCellText);
                    MenuDraw.AlignRight(ty, tyR);
                }
                var nmR = CellRect(r, CellNameBand);
                var nm = _win.Text(cell, o.Name, nmR.x1, nmR.x2, nmR.y1, nmR.y2, 5, Color.white, "Name", 30f,
                                   wrapPx: nmR.W, autoMinPx: 18f, autoMaxPx: 30f, face: TmpFont.Face.LatinCardBody);
                if (nm != null)
                {
                    nm.SetRenderQueue(QCellText);
                    MenuDraw.AlignRight(nm, nmR);
                }
            }

            // 🔶 自己设计（非原版）：`Available` 显隐闸 = `AvailableMax > 0`（有限购信息才画）；原版 `CatalogItemContainer` **没有** `SetActive` 闸（显隐由 prefab 出厂 / 服务端 `hasLimit` 决定，本地无代码判据）⇒ 这一条是我们定的 · 调度台 2026-10-31 裁定
            // 🔴 **2026-10-19（N72 现核 · 铁律 5 就地订正）**：本行原文写「hAlign Right」——**不成立**。
            //   现跑 `menu_dump.py bundle_menus_assets_all "Catalog Item Shop Container"`，**6 份同名变体逐个实读**
            //   全是 `对齐=Center/Midline`（`m_HorizontalAlignment = 2` + `m_VerticalAlignment = 4096`）；
            //   错因 = `资料/阶段二_商店_原版规格.md:143` 那格 `Right` 是**旧工具 hAlign 错位**留下的值
            //   （同 `阶段二_战斗入口_原版规格.md` 文件头那条横幅）。⇒ 横向**不调 `Align*`**（`Label` 出厂就是
            //   按框中心摆整块，见 `Battle/Label.cs` 的 `RefreshBounds`），对齐由框本身（`CellAvail`）给。
            if (o.AvailableMax > 0)
            {
                var ar = CellRect(r, CellAvail);
                // 🆕 **2026-10-17（A1236）：判据已查实 ⇒ 改【值】，⛔ 不动共用闸。**
                //   按 `A1208` 的既定口径「先看原版那一颗的 `m_fontSizeBase`」：
                //   全包 50 颗 `m_text` 含 `'Available:'` 的 TMP 里，本处用的是 **5 颗那一档**，
                //   逐颗实读 = **`fs 16 / min 16 / max 31.5 / base 39 / 折行 0`**
                //   （本次全包扫 `bundle_menus_assets_all/MonoBehaviour/*.json`）。
                //   `base(39) > min(16)` ⇒ **原版有可缩余量**、我们原来把 `fontPx` 抄成了运行时字号 16
                //   ⇒ 现在标称改 **39**（= `m_fontSizeBase`，TMP 自适应的起点）+ 三格照实传。
                //   ⚠️ 闸 `fontPx > autoMinPx` 现在是 `39 > 16` ✓ ⇒ `SetAutoFitBox` 真会执行。
                //   ⚠️ 原版**折行 = 0**：`SetAutoFitBox` 内部那句 `SetWrapWidth` 会**无条件**把模式开成
                //   `Normal` ⇒ 返回后必须 `SetWrapping(false)` 还原（同 `EnergySinglePlayerOnly…:453` 的成对写法）。
                // 🆕 会话442 B2 A1：前缀走官方 `MenuShop/Available`（EN `Available` / ZH `已拥有的`），不再硬编码英文造成中英混排。
                // 冒号后照现有界面的 `: ` 排法；数字（剩余/上限）语义待 B5/C2 真实 availability/已购分账时重接。
                string availHead = TermOr("MenuShop/Available", "Available");
                var al = _win.Text(cell, availHead + ": " + o.Available + "/" + o.AvailableMax,
                                   ar.x1, ar.x2, ar.y1, ar.y2, 5, AvailableInk, "Available Counter", 39f,
                                   wrapPx: ar.W, autoMinPx: 16f, autoMaxPx: 31.5f, autoBasePx: 39f, face: TmpFont.Face.LatinCardBody);
                if (al != null)
                {
                    al.SetWrapping(false);        // 原版 `m_TextWrappingMode = 0`
                    al.SetRenderQueue(QCellText);
                    // 🆕 **2026-10-16（A712 阶段 2）**：纵向那一半 —— 原版这颗 `Available Counter`
                    //   是 `v = Geometry (4096)` = **`Midline`**（判据 = `CellAvail` 那条注释自己逐字写的
                    //   `m_VerticalAlignment 4096`）。✅ 2026-11-05（B144-C）框也按原版落了：`CellAvail` 中心 = 476，
                    //   零高锚点 + Midline ⇒ 文字中心 476（半截出格，原版如此）
                    //   ⇒ 档位与框**两边都照原版**（同 A712 阶段 2 的口径）。
                    MenuDraw.SetVAlign(al, Label.VAlign.Midline, ar);
                    // 🔴 **2026-10-19（N72）**：横向 **Center** —— 原版 6 份变体实读 `Center/Midline`，
                    //   我们原来 `AlignRight` 把整串往右推 ~55px。⛔ **别改回 `AlignRight`**：那条是旧施工图的错值。
                    //   不调 `Align*` = 整块按 `ar` 的中心摆（`Label.RefreshBounds` 的出厂口径）。
                }
            }

            // `Counter`（拥有数角标）+ 它的 `Text (TMP)` `x14`
            {
                var cr = CellRect(r, CellCount);
                var cq = _win.Rect(cell, "40K_main_deck_card_counter", cr, "Counter", QCellCount, null, true); if (cq != null) { var uvC = cq.UvRect; cq.SetUvRect(new Rect(uvC.x, uvC.y + uvC.height, uvC.width, -uvC.height)); }   // 🔴 2026-11-02（`B116_W4` · `B-320`）：原版这颗挂 `UIFlippable` —— `m_Horizontal: 0` / **`m_Veritical: 1`**（`Card Shop Tab.prefab` 的 `MonoBehaviour &114947810564538834`；⚠️ **原文字段名就拼成 `Veritical`**）⇒ **上下翻**，用**负高 UV** 表达（判据 + 机制断言 → `CounterFlipV` 的 doc 与 `Editor/B116W4_Assert.cs` 的 A 段）
                var tr = CellRect(r, CellCountText);
                // 🆕 **2026-10-10（A1212 块 6）接上自适应**：原版那一颗（`x{Owned}` 角标）四格 =
                //   `18 / 72 / 32 / 1`（出处 = `RA1212_切块表.md` 块 6 #18）。闸三条全真（`23 > 18`）。
                //   ⚠️ 折行 = **1** ⇒ 不用还原（`SetAutoFitBox` 顺带开的就是 `Normal(1)`）。
                var tl = _win.Text(cell, "x" + ShopData.OwnedOf(_page, idx),
                                   tr.x1, tr.x2, tr.y1, tr.y2, 5, Color.white, "Text (TMP)", 23f,
                                   tr.W, 18f, 72f, 32f, face: TmpFont.Face.LatinCardBody);
                if (tl != null)
                {
                    tl.SetRenderQueue(QCellCountText);
                    // 🔴 **2026-10-18（N59）**：原版 `Counter/Text (TMP)` 是 **`Center/Middle`**（判据 =
                    //   `Catalog Item Shop Container` dump：框 58.48..277.12、对齐 Center/Middle）。
                    //   我们原来 `AlignRight` ⇒ `x3` 被推到计数药丸（居中只画 ~105px 宽）外面。
                    MenuDraw.SetVAlign(tl, Label.VAlign.Midline, tr);
                }
            }

            // `Price Display Button` → `Generic UI Button`（`40K_button`，Simple + preserveAspect，金色）
            {
                var pr = CellRect(r, CellPrice);
                // 🆕 2026-10-03 A17：原版这一颗是 SpriteSwap —— `40K_button` → `40K_button_hover`
                //（普查 §块 2 第 1 行：`Catalog Item Shop Container>background>price-bg>Price Display Button>Generic UI Button`）
                var priceQ = _win.Rect(cell, "40K_button", pr, "Generic UI Button", QCellPrice, PriceTint, true);
                // 🔴 **2026-10-18（N59）**：原版 `Price Display` = **金币图标 + 数字**
                //   （`Catalog Item Shop Container` dump：`Price Display` 86.36,416.86 → 247.86,442.54，
                //   子件 `icon` = `40k_topmarquee_currency_gold`、ARF 高控宽 1:1；我们原来只画数字）。
                // 🆕 **2026-10-31（`B106_W14`）**：两档「已拥有」要在**建图标之前**就知道 —— 原版那两档走的是
                //   `priceDisplay.Setup(Loc("MenuShop/Owned"))` / `Setup(Format(Loc(…OpenButton), n))`，都是
                //   **只给文本**那条重载（`PriceDisplay.cs:20` `Setup(string buttonText, Sprite iconSprite)`，图标为 null）
                //   ⇒ 已拥有档**不画货币图标**。⚠️ 文本框仍留原位（原版靠 `LayoutGroupContentFixer.FixLayout` 重排，
                //   我们按固定矩形摆、不做重排）—— 这半句是我们挑的，如实记在报告里。
                int ownedN = ShopData.OwnedOf(_page, idx);
                bool ownedShown = IsOwnedCell(idx);
                var iconR = CellRect(r, CellPriceIcon);   // 🆕 会话445：原版 HLG 左件锚点 104.5..137.5 / 413.2..446.2（旧 86.36..112.04 是错位的小方框）
                // 🆕 2026-12-26（会话443 · B2 A4）：价格图标 = 原版 `PriceDisplay.Setup(CurrencyValue)` 的 `currency.GetIcon(IconSize.Small)`
                //   ⇒ **由 `o.Price.Currency` 枚举决定**（`ShopPriceRules.IconArtForDisplay`），不再恒画金图标：
                //   gold→`40k_topmarquee_currency_gold` · crystals→`…_crystal` · blackStones→`…_blackstone` · gachaTickets→`…_ticket` ·
                //   energy→`…_energy` · campaignPoints→`40K_genearl_icon_Campaign_points`。各名字的原版出处/证据档位见 `Shell/ShopPrice.cs` 文件头。
                //   · 原版**不画**图标的档：已拥有（`Setup(string)` icon=null）· 真钱（`PriceDisplayButton` 走 `Setup(buttonText)`）· 免费（`SetupFree` → `Setup(translation)`）· `--`。
                //   · 缺图（raidMedals 本地无对应小图 / 清单里的贴图在工程里取不到）⇒ `ShopPriceRules` **出声一次 + 记录**，这里**不画**
                //     （显式兜底；⛔ 不再退回金图标顶替）。`Price Icon` 节点只在真画时建（既有断言 `Find("Price Icon") == null` 继续成立）。
                //   · 仍接住那颗 quad：售罄/买不起时它要**跟着价签钮一起灰**（原版它在 `Generic UI Button` 子树里、挂 `EverguildButtonMaterialModifier`，见 `wb.TintOn`）。
                ImageQuad iconQ = null;
                if (!ownedShown)
                {
                    string iconArt = ShopPriceRules.IconArtForDisplay(o.Price);
                    if (!string.IsNullOrEmpty(iconArt))
                        iconQ = _win.Rect(cell, iconArt, iconR, "Price Icon", QCellPriceIcon, null, true);   // 🆕 会话445：严格在价钮底图(3026)之上、价格文字(3032)之下
                }
                var textR = CellRect(r, CellPriceText);   // 🆕 会话445：恢复原版 dump Price Display/text 框 140.8..233.1 / 413.2..446.2
                // 🆕 **2026-10-10（A1212 块 6）接上自适应**：原版那一颗（价格）四格 = `13.46 / 40 / 39 / 0`
                //   （出处 = `RA1212_切块表.md` 块 6 #19）。闸三条全真（`30 > 13.46`）。
                //   🔴 **同层另有【一颗也叫 `Button Text`】**（`INACT`/空串/`fs12·base12·auto[12~38]`）
                //   —— 切块表点名「**别抄它**」；本处只填这一颗自己的四格，**节点名一个字不动**
                //   （`Editor/ShopScene.cs` 按名找）。
                //   ⚠️ 折行 = **0** ⇒ 显式还原（同 `RefreshText`）。
                // 🔴 **2026-10-25（`C` 商店域）**：价格文本的三档照原版 `PriceDisplay`（判据 `PriceDisplay.cs:20-100`）：
                //   · **免费** ⇒ `Loc.T("MainMenu/Free")`（`SetupFree` 的 `PRICE_FREE`）；
                //   · **空** ⇒ **`--`**（`Setup(string)` 里 `buttonText == null ⇒ "--"`）；
                //   · **`useStrikeThrough`** ⇒ 文本**前插 `<s>`**（TMP 删除线；原版**只插开头那一个、不闭合**，
                //     `TryInsertStrikeThrough` 逐字如此）。⚠️ 今天商品表里没有一件打开后两档（组件补齐、数据可开）。
                // 🆕 **2026-10-31（`B106_W14`）**：价格区补上原版那两档「已拥有」——
                //   · **`CatalogItemContainer` 族**（第 0~3 页，**且必须是外观件 `CosmeticItem`**；卡包/通货/票券这类消耗品**不进**这一档 —— `B106_W72`）⇒ `priceDisplay.Setup(Loc("MenuShop/Owned"))`：
                //     价格区印 **`Owned`**，且 `interactable` 里 **AND 掉 `!已拥有`**（判据 = `CatalogItemContainer.cs:240-283`，
                //     `.c` 版 `decomp_full/CatalogItemContainer__Refresh.c:40-160`）；
                //   · **`ShopOfferContainer` / `PriceDisplayButton.Setup(IShopOffer)` 那一路**（第 4 页 = Crates/Boosters，
                //     原版 `Packs Tab` ⇒ `BoosterShopTab`）⇒ `已拥有数 > 0` 时印 **`Open ({n})`** 且 **强制可点**
                //     （判据 = `PriceDisplayButton.cs:91-101`：`Interactable = true; priceDisplay.Setup(Format(Loc("MenuShop/ShopContainer/OpenButton"), n));`）。
                //   🔶 自己设计（非原版）：**「哪一页走哪一族」这个接线**——原版由服务端 item 的派生类型决定（`ShopOfferDataV2` vs `ContainerOfferData`），
                //     我们这一侧商品表是自编的（没有那个类型）⇒ 按**页**分（第 4 页 = offer 族，其余 = catalog 族）· 调度台 2026-10-31 裁定。
                // 🆕 2026-12-26（会话443 · B2 A4）：价签文本走**唯一**的 `PriceTextOf(idx)`（与 `PriceTextForTest` 同一份）；
                //   原版三支：已拥有 ⇒ `Owned` / `Open ({n})`；否则 `ShopPriceRules`：
                //   · 普通币种 ⇒ `Amount.ToString("N0", 当前文化)`（旧硬编码 "1 800"/"300,00" 等展示串已废）；· 免费 ⇒ 官方 `MainMenu/Free`；
                //   · 真钱 ⇒ 有本地化 IAP 串印该串，没有印 `--`；· unavailable/未定义 ⇒ `--`；· `StrikeThrough` ⇒ 开头插原版 `<s>`（不闭合）。
                string ptxt = PriceTextOf(idx);
                var lt = _win.Text(cell, ptxt, textR.x1, textR.x2, textR.y1, textR.y2, 5, PriceInk,
                                   "Button Text", 30f, textR.W, 13.46f, 40f, 39f,
                                   face: TmpFont.Face.LatinCardBody);
                if (lt != null) { lt.SetWrapping(false); lt.SetRenderQueue(QCellPriceText); }
                var hit = MainMenuSubmenuWindow.New(cell, "Hit");
                var hq = ImageQuad.Create(hit, CardArt.Solid(),
                                          MainMenuSubmenuWindow.Local(hit, pr.x1, pr.y1, pr.x2, pr.y2),
                                          LayoutSpace.Px(pr.H), new Vector2(0.5f, 0.5f), "Hit");
                if (hq != null)
                {
                    hq.SetAspect(pr.W / pr.H);
                    hq.SetTint(new Color(0f, 0f, 0f, 0f));
                    hq.SetRenderQueue(QCellPrice);
                }
                var wb = hit.gameObject.AddComponent<WindowButton>();
                int captured = idx;
                wb.onClick = () => Buy(captured);
                // 🆕 2026-12-26（会话442 · B2 A3）：原版 `PriceDisplayButton.Interactable=false` = **硬禁用**（`Selectable.interactable=false`）：
                // 外观仍走原版 Greyscale 灰材质（SetSoftDisabled(true)），同时把 `WindowButton.Interactable` 置假 ⇒ Click 在 `!_interactable` 早退，
                // 不换悬停/按下、不派发 onClick、不弹窗。旧版只灰不硬禁（点了仍进 Buy 再拒绝）是自设计，已撤。
                bool priceBlocked = PriceButtonBlocked(idx);
                wb.Bind(priceQ, "40K_button"); if (iconQ != null) wb.TintOn(iconQ); if (priceBlocked) wb.SetSoftDisabled(true); wb.Interactable = !priceBlocked;   // 保留原版禁用灰材质；语义改硬禁｜🔴 2026-10-29（`B97_W15` · 账 `商店:297` 残差）**售罄 ⇒ 变灰**：原版闸 = `CatalogItemContainer__Refresh.c:45-51`（`max<1` 或 `已购<max`）+ `:65-77` `PriceDisplayButton.set_Interactable(0)` → `EverguildButton__DoStateTransition` → `SwitchMaterial` → **换 `Everguild/UI/Greyscale` 材质**（闸 `colorTintGreyOnDisable=1`，70/70）⇔ 我们的 `SetSoftDisabled`/`RefreshGray`；⛔ **不是** `m_DisabledColor`（那批钮 70/70 `m_Transition=2`(SpriteSwap) + `customColorTintTransitions=0` + `m_DisabledSprite=null` ⇒ 自写颜色段被整段跳过，0.7843 是死值）。`TintOn(iconQ)` = 原版 `Price Display/icon` 在 `Generic UI Button` 子树里、挂 `EverguildButtonMaterialModifier` ⇒ 要**跟着一起灰**（我们摆成格的兄弟 ⇒ 走 A1725 第四组那个口；价格文本是纯白字、`Greyscale` 后逐像素不变）。🔶 自己设计（非原版）：**软禁用**（灰了照样点得动、点下去 `RefuseSoldOut`/`RefuseOwned`/`RefuseCannotAfford` 拒绝 + 出声）—— 原版是硬禁用（`interactable=false`，点了什么都不发生），与本工程红线「点了必须有反应」冲突 · 调度台 2026-10-29 裁定（`判据/B97_R5_零散剩余施工单.md` §一·补 ①）
            }
        }

        /// <summary>把「格内局部矩形」换算成绝对矩形（格内几何是相对 `Catalog Item Shop Container` 的）。</summary>
        static PxRect Rect(PxRect cell, PxRect inner)
        {
            return new PxRect(cell.x1 + inner.x1, cell.y1 + inner.y1, cell.x1 + inner.x2, cell.y1 + inner.y2);
        }

        /// <summary>买一件。**照边界②：不扣钱**，只记账 + **出声**（红线：点了必须有反应）。
        /// 🆕 2026-10-03：**先过「传奇重复购买」那道确认**（判据 → `ShopData.NeedsLegendaryConfirm`；
        /// 原版 `CatalogItemContainer__TryPurchase` 就是这个顺序：先弹 `MenuShop/ExtraLegendaryWarning`、
        /// 确认了才走 `ShopItemContainer.TryPurchase`）。⚠️ 取消 = **什么都不做**（原版那条 `Cancel` 分支就是返回）。🆕 2026-10-29（`B97_SHOP2` · 账 `商店:297`）**限购售罄比这两道都早** —— 原版那道闸在 `CatalogItemContainer.Refresh` 的 `interactable = false` 上，见函数体第一句与 `RefuseSoldOut`。</summary>
        public string Buy(int idx)
        {
            // 🔴 原版「限购售罄」闸；🆕 2026-10-31（`B106_W14`）：售罄之后补原版另两道闸（已拥有 / 买不起，判据 → `PriceButtonBlocked`）—— 顺序照 `CatalogItemContainer__Refresh.c` 那一个布尔式，售罄最先。
            // 🆕 2026-12-26（会话443 · B2 A4）：买不起之前再加**可付闸**（真钱任何档 / unavailable / 未定义币种 ⇒ 离线不可购；`Buy`/`DoBuy` 数据路径都拒，⛔ 绝不发起真实支付）。
            //   `PriceButtonBlocked` 同一口径 ⇒ 该格价钮硬禁 `Interactable=false`（不派发、不弹窗）；这里挡的是绕过按钮的直调（脚本/旧入口/弹窗）。
            // 🆕 2026-12-26（会话444 · B2 Phase B 第一片）：**真实卡包货架页**单独分叉（先于一切旧自拟购买闸）。
            //   · 未拥有 ⇒ 交易账本 Phase C 未接线；已拥有 ⇒ 「开真实容器」接线尚不安全（见 PriceButtonBlocked 注释）⇒ **一律拒绝**：
            //     出声 + 计数 + 回 `ShopData.BuyTradeNotWired`。⛔ 不弹等待窗、不扣款、不入库、不扣假 Available、不进旧自拟 RollPack。
            if (IsRealOfferPage)
            {
                // 🆕 会话445：已拥有真实容器走原版 `Open ({n})` 开包（不买卖、不扣币）。
                // 🆕 会话446（Phase C）：未拥有 ⇒ `BuyRealContainer`：无带证据报价仍 `RefuseTradeNotWired`（生产恒此档）；
                //   有真报价才判可付/买得起，进了 `DoBuy → DoRealBuy → ShopData.Buy → OfflineShopLedger` 真实扣款入库。
                if (ShopData.OwnedOf(_page, idx) > 0) return OpenOwnedOffer(idx);
                return BuyRealContainer(idx);
            }
            if (ShopData.SoldOut(_page, idx)) return RefuseSoldOut(idx);
            else if (IsOwnedCell(idx) && IsOfferFamily) return OpenOwnedOffer(idx);
            else if (IsOwnedCell(idx)) return RefuseOwned(idx);
            else if (!PricePayable(idx)) return RefusePriceNotPayable(idx);
            else if (!CanAfford(_page, idx)) return RefuseCannotAfford(idx);
            if (ShopData.NeedsLegendaryConfirm(_page, idx))
            {
                Debug.Log("[Shop] 这一件是**传奇（Rarity 4）且已拥有 1 张** ⇒ 照原版先弹确认框"
                          + "（`MenuShop/ExtraLegendaryWarning`）—— 确认了才买");
                if (_win != null && _win.Manager != null)
                {
                    int captured = idx;
                    ShowLegendaryConfirm(_win.Manager, () => DoBuy(captured));
                    return "";
                }
                Debug.LogWarning("[Shop] 没有 `WindowsManager` ⇒ **弹不出确认框**（这一件按原版不该直接买）");
                return "";
            }
            return DoBuy(idx);
        }

        /// <summary>把「买传奇」那扇确认框开出来 —— **左 = `Cancel`（不买）· 右 = `OK`（买）**。
        /// 生产路径 <see cref="Buy"/> 与自检都**只走这一处**（⛔ 别在调用点另拼一遍两颗钮的顺序）。
        ///
        /// <para>🔴 **2026-10-24（`A11` · 铁律 5 就地订正：这里原来左右是反的）**。
        /// 原版 `d:/2/tools/decomp_full/CatalogItemContainer__TryPurchase.c:30-50` 与
        /// `CraftingPanel__TryCrafting.c:26-49` 是**同一形状**：`buttons[0] = Cancel`（左）、
        /// `buttons[1] = OK`（右）；而 `PopUpGameWindow.ConfigurePopUp` 的 `LiveButtons[0]` = `ButtonLeft`
        /// ⇒ `ShowPopUp(…, primaryButton, secondButton)` 的 **primary = 左**。
        /// 改前我们把 `OK` 当 primary 传 ⇒ 商店那扇**左 OK / 右 Cancel**，与隔壁锻造确认窗
        /// （左 Cancel / 右 OK）自相矛盾。⇒ 现在按原版：**primary = `Cancel`（回调 null ⇒ 只关窗）·
        /// secondary = `OK`（回调 = 真正的购买）**。
        /// ⚠️ 两颗钮**都**要「点下去关窗」：原版 `ConfigurePopUp` 无条件挂
        /// `PopUpGameWindow.PopUpWindowButtonPressed`（第二个监听专门关窗）。我们这里由
        /// `WindowsManager.ShowPopUp` 那层包装负责（先 `Close()` 再跑调用方回调，⛔ 别绕开它直调
        /// `ShowMessagePopUp`，那样 Cancel 那颗就关不掉）。</para>
        /// <para>⚠️ 文案走词条（`MainMenu/General/Cancel` = 「取消」· `MainMenu/General/OK` = **「好的」**）——
        /// 改前这里写着「中文列『确定』」，那是**过期**的：官方本地化表 `MainMenu/General/OK` 的 ZH 列
        /// 实读 = 「好的」（`数据/游戏数据/官方本地化_en+zh-CN.json`，2026-10-24 现读）。
        /// 键名出处 = 原版 `CatalogItemContainer__TryPurchase.c:37,41,43` 传的那两个地址
        /// （`0x42BE718` / `0x42BE120`）的地址表实读。</para>
        /// <returns>开出来的那扇窗（`WindowsManager` 为 null / 建失败时为 null）—— 自检读口。</returns>
        public static PopUpGameWindow ShowLegendaryConfirm(WindowsManager mgr, System.Action onConfirm)
        {
            if (mgr == null) return null;
            mgr.ShowPopUp(ShopData.LegendaryWarnText,
                          Loc.T("MainMenu/General/Cancel"), null,          // 左：Cancel（不买，只关窗）
                          Loc.T("MainMenu/General/OK"), onConfirm);        // 右：OK（买）
            return mgr.popUpWindow as PopUpGameWindow;
        }

        /// <summary>真正掏钱那一步（确认框点**右钮 OK** 之后走的也是它）。
        /// <para>🆕 **2026-10-12（A439）：买到手 ⇒ 弹领奖窗**（非容器档那几件）。判据见下面那一段注释。</para></summary>
        string DoBuy(int idx)
        {
            // 🆕 会话444：真实卡包货架**永不走下方旧自拟 `DoBuy` 链**（不弹领奖窗、不进旧模拟 RollPack）。
            // 🆕 会话446（Phase C）：真实页分叉到 `DoRealBuy`：无带证据报价 ⇒ 仍拒绝（生产恒此档，不弹等待窗）；
            //   有真报价 ⇒ 打开原版等待框（同步开合）→ `ShopData.Buy` → `OfflineShopLedger` 真实交易 → 成功后 `Setup()` 刷成 `Open (n)`（不自动拆包，交玩家点 Open）。
            if (IsRealOfferPage) return DoRealBuy(idx);
            // 🆕 2026-12-26（会话443 · B2 A4）：数据层最后一道闸 —— 进任何弹窗/记账之前，**不可付的报价一律拒绝**
            //   （真钱无论 IAP 串有无、unavailable、未定义币种）。`Buy` 已先挡一次；这里挡传奇确认回调/任何绕过 `Buy` 的直调。
            //   拒绝 = 出声 + 计数，**不开等待窗**、不弹错误窗、不碰拥有数/限购、⛔ 不调用真实支付。
            var offersPre = ShopData.Offers(_page);
            if (offersPre != null && idx >= 0 && idx < offersPre.Length && !ShopPriceRules.IsPurchasable(offersPre[idx].Price)) return RefusePriceNotPayable(idx);
            // ---- 🆕 2026-10-28（B88_B5）：**原版那一扇「正在处理您的购买…」等待框** ----
            // 判据（🥇 VA 级反汇编 + 源码级还原 + 官方词条，三源一致）→
            //   `资料/完全复刻/判据/B88_R6_ShopStore购买链_VA判定.md` §一/§二。
            // 原版 `ShopStore.TryPurchase`（泛型实例 RVA `0x1253FA0`）的**第一句、早于任何分支**：
            //   `WindowsManager.Instance.ShowPopUp("MenuShop/WaitingPopup", localizeTexts: true,
            //                                     closeOnEsc: false, primaryButton: null, secondButton: null)`
            // ⇒ **0 颗钮 · Esc 关不掉 · 只能等回包后由回调收掉**。
            // 文案键现成（`official_loc_13lang.json`：EN `Processing your purchase...` · ZH `正在处理您的购买...`）
            // ⇒ ⛔ 不用编文案。
            // 🔴 **照原版结构原样接、⛔ 不加延迟**（调度台 2026-10-28 裁定）：我们的购买是**同步**的
            //   ⇒ 这两句会在**同一帧内**开窗又关窗、玩家看不见 —— 那是**原版结构落在同步购买链上的副产品，
            //   不是缺陷**（原版看得见是因为中间隔着一次网络往返）。⇒ 自检**只断结构**
            //   （弹过 / 0 颗钮 / 随后被收掉），⛔ **不断「可见时长」**。
            var wm = _win != null ? _win.Manager : null;
            if (wm != null)
            {
                LastWaitingPopup = wm.ShowMessagePopUp(WaitingPopupTerm, null, null, null, null, closeOnEsc: false);
                // 自检读口：弹起那一刻主钮是否已被藏掉（= 原版 0 颗钮那一档真的落地了）
                LastWaitingPopupHadNoButton = LastWaitingPopup != null && !LastWaitingPopup.PrimaryVisible;
            }
            else
            {
                LastWaitingPopup = null;
                LastWaitingPopupHadNoButton = false;
                Debug.LogWarning("[Shop] 没有 `WindowsManager` ⇒ 弹不出原版那句「正在处理您的购买…」"
                               + "（原版 `ShopStore.TryPurchase` 第一句：0 颗钮、Esc 关不掉）");
            }
            string got = ShopData.Buy(_page, idx);
            // = 原版三条回调的**共用第一句** `WindowsManager.HidePopUp(forceHide: true)`：
            //   `ShopStore…TryPurchase_b__0.c:17` · `…HandlePurchaseComplete_1.c:13` · `…HandlePurchaseError_2.c:13`。
            // ⚠️ 时序照原版：**先关等待框，再 `Setup()` / 开下一扇窗**（⛔ 别反过来 —— 两扇窗会抢栈顶）。
            if (wm != null) wm.HidePopUp(true);
            if (got == ShopData.BuySoldOut) return OnPurchaseSoldOut(idx, got); else if (!ShopData.PurchaseSucceeded(got)) return OnPurchaseFailed(idx, got); else Debug.Log("[Shop] 买了 " + got + "（**不做真实经济**：资源固定 2000（用户 2026-10-24 从 9999 改）、不扣钱 —— 用户 2026-09-17 边界②）");   // 🔴 售罄那一档与「越界」分家：原版售罄**没有任何弹窗**（`B97_SHOP2` 2026-10-29）
            // 拥有数变了 ⇒ 重建这一页（**卡变了就重建视图**，同卡池那条纪律）
            Setup();   // 🔴 2026-10-29（`B97_W15` · 账 `商店:297`）本句已经把 `Content` 整棵重建（`Setup → BuildGrid → BuildCell`），而 `BuildCell` 现在会按 `ShopData.SoldOut` 给价签钮上灰 ⇒ **买成功后那一格真的重画、并且变灰**。⛔ 施工单里那句「买成功后调 `RebuildForScroll()`」**不要再加**：同一帧会把格连建两遍（`RebuildForScroll` 的唯一调用点是滚动回调 `_gridScroll.OnChanged`）
            // ---- 到手之后那一扇窗：**两条路，按原版的档分开**（A439）----
            //
            // 🔴 判据（第一权威 = 反编译方法体）：**原版按「这一件是哪一档 offer」走两条完全不同的路**——
            //   · **容器档**（`ContainerOfferData`，买卡包那种）⇒ `ContainerService.OpenContainer` 的
            //     回包里 `RewardService.Collect(rewards, showAnimation: **0**, …)`
            //     （`ContainerService.__c__DisplayClass2_0___OpenContainer_g__OnComplete_0.c:107`）
            //     ⇒ **不开领奖窗**，紧跟着 `:110-146` 才 `BoosterPackOpenWindow.Initialize(...)`
            //     ⇒ 我们这一侧 = 下面那句 `OpenBoosterPack(idx)`（**已经有了，别动**）。
            //   · **商品档**（`ShopOfferDataV2` = 我们这三页的非卡包货）⇒ `ShopOfferEventV2.OpenOfferContainer`
            //     的回包里 `RewardService__Collect(rewards, **1**, onCollected, 0, 1, 0, 1, 0)`
            //     （`Everguild.LiveOps.ShopOfferEventV2.__c__DisplayClass15_0___OpenOfferContainer_g__HandleSuccess_0.c:23`
            //     —— 第 2 参实读到 `1`）⇒ **开窗**，「窗里画的就是这一件发的那几条」。
            //     ⚠️ **同一族的 `ContainerOfferEvent` 那条是 `0`**（同名列 `…ContainerOfferEvent…:23`）
            //     ⇒ **两条不能一起接**，这里按 `Type` 分开正是为此。
            // 🔴 **还有一个更硬的判据**：原版那个开关**是 per-offer 的数据**，不是写死的 ——
            //   `ContainerService.__c__DisplayClass1_0___OpenContainer_g__OnComplete_0.c:20-22` 里
            //   `Collect(param_2, offer.<虚属性>, …)` 取的就是 `ShopOfferBase.ShowRewardOnPurchase`
            //   （`ContainerOfferData` 那条反编译出来是**常量 false**；本地那 4 个 `ShopOfferDataV2`
            //   SO 逐张实读到 `showRewardOnPurchase: 1`）⇒ **容器档恒不开、商品档开**。
            //   我们这一侧的对位 = `Type == "Booster Pack"`（容器档，本文件既有那条判据）+ `Grants`。
            // 🔴 **窗里装什么都不在窗这边**（数据在 `ShopData.Grants`，判据与出处写在 `ShopOffer.Grants` 上）——
            //   本函数只管「什么时候开、开的哪几条」，⛔ 别在这里再写一份奖励表。
            var offers = ShopData.Offers(_page);
            bool inRange = idx >= 0 && idx < offers.Length;
            if (inRange && offers[idx].Type == "Booster Pack")
            {
                // 🆕 2026-10-03（§三 第 29 条 **A7**）：**买完开包**。
                // 🔶 自己设计（非原版）：「买完开包」的入口挂在购买成功之后 · 原版这条链的上游在服务端（买成功 → 服务端回执 → 弹开包窗），本地没有 · TODO(谁定的)｜原注：🔴 入口是我们定的那一处：原版这条链的上游在服务端（买成功 → 服务端回执 → 弹开包窗），
                //    本地没有 ⇒ 我们把它接在**购买成功之后**（`§五·三` 只说「规格已备好、没建」，没给入口判据）。
                // ⚠️ `BoosterPackOpenWindow` 是 `type = 0 (Fullscreen)` ⇒ `OpenWindow` 会**把商店关掉**
                //    （原版 `OpenWindowCO` 对全屏窗就是这个行为），这是照原版的，不是我们图省事。
                OpenBoosterPack(idx);
            }
            else
            {
                var grants = ShopData.GrantsOf(_page, idx);
                if (grants == null)
                {
                    // 红线：**不许静默失败** —— 商品档却没有奖励表 = 数据漏填/越界，说出来
                    string nm = inRange ? offers[idx].Name : ("#" + idx + "（越界）");
                    Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页的 `" + nm + "` **没有奖励表** ⇒ 不弹领奖窗"
                                     + "（A439：原版这一档是 `RewardService.Collect(..., showAnimation: 1, …)`；"
                                     + "我们这一侧的奖励表在 `ShopData` 的 `ShopOffer.Grants`，这一件没填）");
                }
                else
                {
                    RewardWindow.ShowCollected(grants, collected => Setup());
                }
            }
            return got;
        }

        /// <summary>最近一次开出来的 `Booster Pack Open Window`（自检用）。</summary>
        public BoosterPackOpenWindow LastBoosterPack;

        /// <summary>🆕 2026-10-03（A7）：开「开包窗」（买完卡包那条链的落地）。
        /// 🔴 **入口是我们定的** —— 判据与取舍 → `Shell/BoosterPackOpenWindow.cs` 文件头。</summary>
        public BoosterPackOpenWindow OpenBoosterPack(int idx)
        {
            LastBoosterPack = null;
            if (_win == null || _win.Manager == null)
            {
                Debug.LogWarning("[Shop] 没有 `WindowsManager` ⇒ 开不了 `Booster Pack Open Window`");
                return null;
            }
            // 🆕 会话445（SHELL-SHOP-003）：`Create` 的窗在 `Open()` 里只记成就、**延迟首次 Build**；这里设好真实 Page/Index 后才 Build 一次。
            //   · 真实货架条 + 真实库存 >0 ⇒ 严格入口 `ShowOwnedContainer`：只认 `BoosterOpenOwned.TryTakeOwnedCards` 的真实五槽，失败绝不回退 RollPack，关窗返回 null。
            //   · 其余（真实未拥有条仅自检直调窗口本体 / 旧样例）⇒ 既有 `Show` 行为不变（B109_E2/B102PACK/B117/A7 窗口夹具仍靠它）。
            var offers = ShopData.Offers(_page);
            bool realOwnedStrict = IsRealOfferPage && offers != null && idx >= 0 && idx < offers.Length
                                   && offers[idx].IsRealContainerOffer && ShopData.OwnedOf(_page, idx) > 0;
            var w = BoosterPackOpenWindow.Create(_win.Manager);
            _win.Manager.OpenWindow(w);
            if (realOwnedStrict)
            {
                bool ok = w.ShowOwnedContainer(_page, idx);
                if (!ok)
                {
                    Debug.LogWarning("[Shop] 真实已拥有容器 `" + (idx >= 0 && idx < offers.Length ? offers[idx].ContainerId : "?") + "` 严格 Open 失败："
                                     + (w.OpenFailureReason ?? "未知") + " ⇒ 关窗、不扣第二次、不回退自拟 RollPack、不谎报开包");
                    try { w.Close(); } catch (System.Exception) { }
                    LastBoosterPack = null;
                    return null;
                }
            }
            else w.Show(_page, idx);
            LastBoosterPack = w;
            return w;
        }

        /// <summary>最近一次开出来的 `Booster Info Popup`（自检用）。</summary>
        public BoosterInfoPopup LastBoosterInfo;

        /// <summary>🆕 2026-10-03（A6）：开「卡包详情窗」。
        /// 🔴 **入口是我们定的**（原版那条 `ShopOfferContainer.OnClick → OpenContainer` 我们没有）——
        /// 判据与取舍 → `BoosterInfoPopup.cs` 文件头。</summary>
        public BoosterInfoPopup OpenBoosterInfo(int idx)
        {
            LastBoosterInfo = null;
            if (_win == null || _win.Manager == null)
            {
                Debug.LogWarning("[Shop] 没有 `WindowsManager` ⇒ 开不了 `Booster Info Popup`");
                return null;
            }
            var w = BoosterInfoPopup.Create(_win.Manager);
            w.Host = _win as ShopWindow;                 // 购买那条链要走商店的传奇确认闸门
            _win.Manager.OpenWindow(w);
            w.Show(_page, idx);
            LastBoosterInfo = w;
            return w;
        }

        public string Dump()
        {
            return "ShopPage[" + ShopData.PageLabel(_page) + "] 商品 " + ShopData.Offers(_page).Length + " 件";
        }

        // ============================================================ 原版 `ShopTab.SetStore()` 的第 ① 步
        // 🔶 自己设计（非原版）：三页 ↔ 原版类的**对应关系**本地没有判据（prefab 只给节点名），
        //   而 `ItemShopTab.CheckTimer` 要的是 LiveOps store 事件数据（本机没有）；`DailyShopTab` 这个类
        //   **原版根本不存在**（`grep "class .*ShopTab" dump.cs`：ShopTab / ItemShopTab / CardShopTab /
        //   CosmeticsShopTab / GoldShopTab / BoosterShopTab / VIPCardShopTab）。⇒ **只有 Cards 页**
        //   按 `CardShopTab` 的 9 点规则返回 true（🆕 VIP 页同理：`VIPCardShopTab : CardShopTab` **不 override `CheckTimer`** ⇒ 也是 true）；**Daily / Items 返回 false（整块隐藏）**。
        //   依据 / 反证 / 还差什么 → `资料/完全复刻/报告/B88_J1_两条悬案裁定.md`「第二批」。调度台 2026-10-27 裁定。

        /// <summary>原版 `ShopTab.SetStore()` 的第 ① 步：**先问本页「要不要显示刷新计时器」**
        /// （虚方法 `CheckTimer(out DateTime timer)`；`decomp_full/ShopTab__SetStore.c:22-40`：
        /// 假 ⇒ 整个 `TimeCounter` 块 `SetActive(false)`；真 ⇒ `SetActive(true)` ＋ `TimerDisplay.Initialize(timer, "")`）。
        /// <para>四个 override（`dump.cs:91035 / 91086 / 91193 / 91733` 现读 ＋ 各自 `.c`）：
        /// · 基类 `ShopTab.CheckTimer` = **恒 false**（`ShopTab__CheckTimer.c` 全文 = `out = DateTime.Now; return false;`）；
        /// · `CardShopTab` / `CosmeticsShopTab` = **9 点规则**（`<9 点取当天、否则次日` ＋ 9h），返回 `0 &lt; (target−now).TotalMinutes`；
        /// · `ItemShopTab` = `LiveOpsUtility.IsTimedEvent(store, out millis)`；
        /// · `GoldShopTab` / `BoosterShopTab` **不 override** ⇒ 走基类 = false。</para></summary>
        public bool PageShowsTimer(out System.DateTime due)
        {
            if (_page == VipPage)   // 🆕 会话444：只剩 VIP fixture 页（原版 `VIPCardShopTab : CardShopTab`，不 override CheckTimer ⇒ 9 点规则）。Packs 真实页（`BoosterShopTab`）无计时（header 都不建）；Daily/Items fixture 页恒隐藏。
            {
                due = TimerDisplay.ShopRefreshAt(System.DateTime.Now);
                return (due - System.DateTime.Now).TotalMinutes > 0.0;
            }
            due = System.DateTime.Now;   // 基类 `ShopTab.CheckTimer` 就是 `out = Now; return false;`
            return false;
        }

        // ============================================================ VIP 页（第 4 页 · 原版 `VIPCardShopTab : CardShopTab`）
        //
        // ---- 判据（全部从解包资源 / 反编译字段读，⛔ 不是截图估的）----
        // 几何：`工具/menu_dump.py bundle_menus_assets_all "Card Shop VIP Tab Variant"`
        //   ＋ `工具/menu_rect.py bundle_menus_assets_all "Card Shop VIP Tab Variant" --size 1752.83x1009.06 --relative --cs`
        //   （本页 prefab 的 `m_Father = 0` ⇒ 量法与另外三页**同一套**：相对 `Tabs` 左上角量，再统一 +(167.17, 70.94)）
        // 生命周期（`d:/2/tools/decomp_full/VIPCardShopTab__{OnOpen,OnClose,ToFocus,VipTimerOnOnRunOutOfTime,CheckVIPState}.c` 逐方法）：
        //   · `OnOpen`   = `RefreshOffers(); CheckVIPState();` ＋ 调试钮闸 ＋ `vipTimer.OnRunOutOfTime += VipTimerOnOnRunOutOfTime`
        //   · `OnClose`  = `vipTimer.OnRunOutOfTime -= VipTimerOnOnRunOutOfTime;`（就这一句）
        //   · `ToFocus`  = `RefreshOffers(); CheckVIPState();`
        //   · `VipTimerOnOnRunOutOfTime` = `CheckVIPState();`
        //   · `CheckVIPState` = `bool can = Store.CanPurchase;`（**本地逻辑**：`DailyStore.get_CanPurchase` RVA `0x8CC740` = `requiredItem == null || 背包里有它`；⛔ 不是服务端。铁律 5 订正 2026-10-28 B88_B5）⇒ `playerIsVIPObject.SetActive(can);`
        //                       `playerIsNotVIPObject.SetActive(!can);` ＋（`can` 时）`vipTimer.Initialize(GetExpirationDate(RequiredItem))`
        // 🔴 **那两个 GameObject 是谁，是现解 prefab 的 PPtr 定的**（⛔ 不是按名字猜 —— 树里有两个同名 `No VIP`）：
        //   `playerIsVIPObject`    = PPtr `-8306817185179266151` = **`daily shop header/VIP Status/Yes VIP`**
        //   `playerIsNotVIPObject` = PPtr `-252537654527552615` = **`Packs Scroll View/No VIP` 那整块遮罩**
        //   ⛔ 头部那个同名 `No VIP`（`VIP Status/No VIP`）**不是它**：那个出厂 `m_IsActive = 0`，
        //      而且全包**没有任何 MonoBehaviour 引用它** ⇒ 原版自己也不画 ⇒ 我们不建。
        // ⚠️ 页头那颗 `Reset`（文案 `Grant VIP (1 day)`）就是 `DebugGrantVIPButton` 所在件
        //   （PPtr `-5385996312866024551` → GO `Reset`）：`OnOpen` 里那道闸
        //   `!EnvironmentHelper.IsPlayerFacingEnv && SettingsDebugButtons.DebugUIEnabledUI && Store.RequiredItem != null`
        //   在**玩家面恒假** ⇒ 原版玩家看不到它 ⇒ **不建**（账 330 已按 debug-only 判 D）。

        /// <summary>VIP 页在 `ShopData.Pages` 里的下标（第 4 页）。</summary>
        public const int VipPage = 3;

        /// <summary>页头那三颗字的官方词条（= 原版 prefab 里 `Localize.mTerm` 实读；EN/ZH 两列都在
        /// `CardPresentation/Resources/official_loc_13lang.json`：`You are VIP. Time Remaining:` / `您是 VIP。剩余时间：`、
        /// `You have to become VIP to access this store` / `您必须成为 VIP 才能访问此商店`、
        /// `Stay consistent with your daily streak and you’ll gain VIP status.` / `坚持每日连胜，您将获得 VIP 身份。`）。</summary>
        public const string VipHeaderTerm = "MenuShop/VIPCardStore/YouAreVIPHeader",
                            VipNotTerm = "MenuShop/VIPCardStore/YouAreNotVIP",
                            VipTooltipTerm = "MenuShop/VIPCardStore/YouAreNotVIPTooltip";

        /// <summary>`VIP Status`（原版 `daily shop header/VIP Status`）：相对值 **720.72,12.10 → 1032.11,60.99**
        /// （311.40 × 48.89 · 锚 `(0.5,1)-(0.5,1)` · `pos (0,−12.1)` ⇒ 挂在页头**顶边**、水平居中）
        /// ＋ `Tabs` 左上角 **(167.17, 70.94)** ⇒ 绝对 **887.89,83.04 → 1199.28,131.93**。</summary>
        public static readonly PxRect VipStatus = new PxRect(887.89f, 83.04f, 1199.28f, 131.93f);
        /// <summary>`VIP Icon`（`40K_icon_card_VIP` 512²、`Simple + preserveAspect` ⇒ 画出来 68.353²）：
        /// 锚 `(0,0.5)` of `Yes VIP` · `pos (−34.176,0)` ⇒ **右边缘贴着 `Yes VIP` 的左边缘**（= `VIP Status` 的左边）
        /// ⇒ 绝对 **819.54,73.31 → 887.89,141.66**。</summary>
        public static readonly PxRect VipIcon = new PxRect(819.54f, 73.31f, 887.89f, 141.66f);
        /// <summary>`VIP Timer`（221.56 × 48.889 · 锚 `(1,0.5)` of `Yes VIP` · `pos (+6.8999,0)`）
        /// ⇒ 位置**随 `Yes VIP` 的宽度走**，而那颗字的宽在原版是 `ContentSizeFitter(h = PreferredSize)` 量出来的
        /// ⇒ 我们**先建字、量渲染宽、再摆**（与 `BuildTimeCounter` 那条同一口径）。</summary>
        public const float VipTimerGap = 6.9f, VipTimerW = 221.56f, VipTimerH = 48.889f;
        /// <summary>非 VIP 遮罩：整块 = `Packs Scroll View` 同矩形（`No VIP` 与 `Block Input` 都是 `a(0,0)-(1,1)`）。</summary>
        public static readonly PxRect VipBlock = ScrollView;
        /// <summary>`Shadow drop`：`a(0,0)-(1,1)` ＋ `sizeDelta (−716.733,−798.19)` ⇒ 居中 873.51 × 154.19；
        /// 绝对 = **688.12,526.72 → 1561.63,680.90**（图 `40k_Smooth shadow background` 102² · 九宫 50,50,50,50 ·
        /// `m_Type = 1 Sliced` · 色 `(0,0,0,0.7647)` · `m_PixelsPerUnitMultiplier = 1`）。</summary>
        public static readonly PxRect VipShadow = new PxRect(688.12f, 526.72f, 1561.63f, 680.90f);
        /// <summary>遮罩上那行字（原版 `Packs Scroll View/No VIP/No VIP`：锚与轴心都居中 · `sizeDelta (0,112.064)`
        /// ⇒ **宽也是 CSF 量出来的**）。⚠️ 宽度本地量不出 ⇒ 我们给一个**以遮罩中心为中心**的 800 宽框
        /// （`Label` 出厂按框中心摆 ⇒ 视觉等价）；**高 112.064 与 y 是原版值**：547.78 → 659.84。</summary>
        public static readonly PxRect VipBlockText = new PxRect(724.88f, 547.78f, 1524.88f, 659.84f);
        /// <summary>遮罩上那颗 `tooltip trigger`（`40k_generic_bt_info` · 51.014 × 48.48 ·
        /// `m_RaycastPadding = (−15,−15,−15,−15)`（**负 = 外扩**））。绝对 = **1136.98,579.57 → 1187.99,628.05**。</summary>
        public static readonly PxRect VipTipIcon = new PxRect(1136.98f, 579.57f, 1187.99f, 628.05f);

        /// <summary>VIP 页的渲染队列：**整块压在格子里最高的那一档（`QCellInfoHit = 3031`）之上**
        /// —— 遮罩要同时挡住**视线与点击**（原版 `Block Input` 的 `m_RaycastTarget = 1`）。</summary>
        public const int QVipBlock = 3033, QVipShadow = 3034, QVipText = 3035,
                         QVipAbsorb = 3036, QVipTipHit = 3037;

        /// <summary>VIP 页的到期倒计时（`OnClose` 要退订 ⇒ 留一份；节点被 `Setup()` 重建后 Unity 的 `!= null` 判假）。</summary>
        TimerDisplay _vipTimer;
        Transform _vipStatusNode, _vipBlockNode;

        /// <summary>自检/诊断读口：VIP 状态行建了没有（= 原版 `playerIsVIPObject` 开着）。</summary>
        public bool VipStatusShown { get { return _vipStatusNode != null; } }
        /// <summary>自检/诊断读口：非 VIP 遮罩建了没有（= 原版 `playerIsNotVIPObject` 开着）。</summary>
        public bool VipBlockShown { get { return _vipBlockNode != null; } }
        /// <summary>自检/诊断读口：遮罩那颗「吃点击」的命中区（`PointerLayer` 取队列最高那颗 ⇒ 点价签不该买得到）。</summary>
        public WindowButton VipBlockHit { get; private set; }

        /// <summary>原版 `VIPCardShopTab.OnOpen` = `RefreshOffers(); CheckVIPState();`
        /// ＋ 调试钮闸（玩家面恒假 ⇒ 不建，见本节头）＋ `vipTimer.OnRunOutOfTime += VipTimerOnOnRunOutOfTime`。
        /// ⚠️ 我们这两步都落在 `Setup()` 里（`RefreshOffers` = 重建货架；`CheckVIPState` = 按 VIP 态建状态行 / 遮罩），
        /// 订阅在 <see cref="BuildVipStatus"/> 里挂 —— ⛔ 别在别处再造一套（两处写同一条规则 = 迟早不一致）。🆕 2026-10-28（`B91_W5`）：**crates 页**同 VIP —— 这一跳是原版 `BoosterShopTab.OnOpen` 的 `RefreshOffers()`；它那第二句 `TryOpenContainerArmy()` 挂在 `Setup()` 末尾。</summary>
        public override void OnOpen()
        {
            if (_page == VipPage || _page == CratesPage) Setup();
        }

        /// <summary>原版 `VIPCardShopTab.OnClose` 全文一句：`vipTimer.OnRunOutOfTime -= VipTimerOnOnRunOutOfTime;`</summary>
        public override void OnClose()
        {
            if (_vipTimer != null) _vipTimer.OnRunOutOfTime -= OnVipTimerRunOutOfTime;
        }

        /// <summary>原版 `VIPCardShopTab.ToFocus` = `RefreshOffers(); CheckVIPState();`</summary>
        public override void ToFocus()
        {
            if (_page == VipPage) Setup();
        }

        /// <summary>原版 `VIPCardShopTab.VipTimerOnOnRunOutOfTime()` = `CheckVIPState();`
        /// ⚠️ 本机的 VIP 到期时刻**机制在本地**（`InventoryManager.GetExpirationDate(Store.RequiredItem)` = 背包里那条实例的 `EphemeralEndTime`），缺的只是**输入** `RequiredItem`（那份 store SO 未导出）⇒ 取不到
        /// ⇒ 计时器恒 `--`、这个回调**今天不会被触发**（如实记；⛔ 别为了「看起来会动」编一个到期时刻）。</summary>
        void OnVipTimerRunOutOfTime()
        {
            if (_page == VipPage) Setup();
        }

        /// <summary>VIP 状态行（原版 `daily shop header/VIP Status`）—— **只有 VIP 态才建**
        /// （原版 `playerIsVIPObject.SetActive(canPurchase)`；非 VIP 时整行不画）。</summary>
        void BuildVipStatus(Transform hdr)
        {
            var status = MainMenuSubmenuWindow.Node(hdr, "VIP Status", VipStatus);
            _vipStatusNode = status;

            // `Yes VIP`：原版这颗 TMP `m_HorizontalAlignment = 1 (Left)` · `m_VerticalAlignment = 8192 (Capline)` ·
            //   `fs 36` · 宽由 `ContentSizeFitter(h = PreferredSize)` 量（prefab 里 `sizeDelta.x = 0`）。
            var yes = _win.Text(status, Loc.T(VipHeaderTerm), VipStatus.x1, VipStatus.x2,
                                VipStatus.y1, VipStatus.y2, 5, Color.white, "Yes VIP", 36f,
                                wrapPx: VipStatus.W, face: TmpFont.Face.LatinCardBody);
            float textW = 0f;
            if (yes != null)
            {
                // 原版那颗的宽 = 内容宽 ⇒ 不折行（`Text` 里那句 `SetWrapWidth` 会开 `Normal` ⇒ 这里显式还原，同 `RefreshText`）
                yes.SetWrapping(false);
                yes.SetRenderQueue(QVipText);
                MenuDraw.AlignLeft(yes, VipStatus);                       // 原版 h = Left：字从 `VIP Status` 左边起
                MenuDraw.SetVAlign(yes, Label.VAlign.Capline, VipStatus); // 原版 v = Capline (8192)
                textW = yes.WorldW * 108f;
            }

            // `VIP Icon`：右边缘贴着 `Yes VIP` 的左边缘（见 `VipIcon` 的注释）
            _win.Rect(status, "40K_icon_card_VIP", VipIcon, "VIP Icon", QVipText, null, true);

            // `VIP Timer`：锚 `(1,0.5)` of `Yes VIP` + `pos (+6.8999,0)` ⇒ 起点 = 字宽之右
            float tx1 = VipStatus.x1 + textW + VipTimerGap;
            var timerR = new PxRect(tx1, VipStatus.y1, tx1 + VipTimerW, VipStatus.y1 + VipTimerH);
            var timerNode = MainMenuSubmenuWindow.Node(status, "VIP Timer", timerR);
            {
                // `Icon`：`sizeDelta.x = 30` · `preserveAspect` ⇒ 画出来 30×30，竖向居中（同 `BuildTimeCounter` 那颗钟）
                const float side = 30f;
                var tex = _win.Art("WF_icon_clock");
                if (tex != null)
                {
                    var ic = MainMenuSubmenuWindow.Node(timerNode, "Icon",
                        new PxRect(timerR.x1, timerR.CY - side * 0.5f, timerR.x1 + side, timerR.CY + side * 0.5f));
                    var q = ImageQuad.Create(ic, tex,
                                             MainMenuSubmenuWindow.Local(ic, timerR.x1 + side * 0.5f, timerR.CY),
                                             LayoutSpace.Px(side), new Vector2(0.5f, 0.5f), "Icon");
                    if (q != null) { q.SetAspect((float)tex.width / tex.height); q.SetRenderQueue(QVipText); }
                }
            }
            // `Timer Text`：`fs 32` · h = Left · v = Capline（8192）；从图标右边 30 起
            var tt = _win.Text(timerNode, "--", timerR.x1 + 30f, timerR.x2, timerR.y1, timerR.y2, 5,
                               Color.white, "Timer Text", 32f, wrapPx: timerR.W - 30f,
                               face: TmpFont.Face.LatinCardBody);
            if (tt != null)
            {
                tt.SetWrapping(false);
                tt.SetRenderQueue(QVipText);
                MenuDraw.SetVAlign(tt, Label.VAlign.Capline, timerR);
                // 原版 `CheckVIPState`（can 那一支）：`vipTimer.Initialize(InventoryManager.GetExpirationDate(RequiredItem))`
                // 🔴 那个到期时刻**机制在本地**（`InventoryManager__GetExpirationDate_object_.c` 逐句：背包里那条实例的 `EphemeralState.EphemeralEndTime`），缺的只是输入 `RequiredItem`（来自 LiveOps 的 `DailyStoreData`，那份 store SO 本地没有）
                //    ⇒ 取不到 ⇒ 显示 `--` 并**出声一次**（`TimerDisplay` 的 `unknownReason`；⛔ 不编日期）。
                _vipTimer = TimerDisplay.Attach(tt, () => ShopData.VipExpiresAt, "", "VIP 到期时间",
                                               ShopData.VipExpiryUnknownReason, TimerDisplay.LastMinutesText());
                // 原版 `OnOpen` 那一句 `vipTimer.OnRunOutOfTime += VipTimerOnOnRunOutOfTime`
                if (_vipTimer != null) _vipTimer.OnRunOutOfTime += OnVipTimerRunOutOfTime;
            }
        }

        /// <summary>非 VIP 时那块遮罩（原版 `Packs Scroll View/No VIP`）：
        /// `Block Input`（黑 α 0.2196 整块吃点击）＋ `Shadow drop`（`40k_Smooth shadow background`）
        /// ＋ 一行提示字 ＋ 一颗信息 `tooltip trigger`。</summary>
        void BuildVipBlock(Transform sv)
        {
            var blk = MainMenuSubmenuWindow.Node(sv, "No VIP", VipBlock);
            _vipBlockNode = blk;

            // `Block Input`：prefab 里**没有 sprite**、色 `(0,0,0,0.2196)`、`m_RaycastTarget = 1`
            //   ⇒ 原版就是「一整块黑 + 吃掉这一下」（面板上没有任何 `IPointerClickHandler` ⇒ 点了什么都不发生）。
            _win.Rect(blk, null, VipBlock, "Block Input", QVipBlock, new Color(0f, 0f, 0f, 0.2196f));
            // 命中区：**档必须高于格子里所有命中区**（`QCellInfoHit = 3031`），否则遮罩只挡视线、点价签照样买得到。
            //   走 `MenuDraw.Absorb`（= 原版「面板自己吃射线、什么都不做」的等价物：`absorbOnly` 不悬停变色、
            //   点击记录里也不会被误报成「忘了绑动作」）。⚠️ 它内部算 `q = qContentMin − 1` ⇒ 传 `QVipAbsorb + 1`。
            var hit = MenuDraw.Absorb(blk, "BlockInputHit", VipBlock, QCellInfoHit, QVipAbsorb + 1);
            VipBlockHit = hit != null ? hit.GetComponent<WindowButton>() : null;

            // `Shadow drop`：`m_Type = 1 (Sliced)` · 九宫 50,50,50,50（贴图 102²）· 色 `(0,0,0,0.7647)`
            _win.Nine(blk, "40k_Smooth_shadow_background", VipShadow, new Vector4(50f, 50f, 50f, 50f),
                      QVipShadow, new Color(0f, 0f, 0f, 0.7647f), true, "Shadow drop", null, 102f, 102f);

            // 那行字：色白 · `fs 51.11` · 折行 1 · h = Left / v = Midline (4096)（判据 = prefab 字段）；
            //   框是**以遮罩中心为中心**的 800 宽（原版宽是 CSF 量的，见 `VipBlockText`），`Label` 出厂按框中心摆。
            var txt = _win.Text(blk, Loc.T(VipNotTerm), VipBlockText.x1, VipBlockText.x2,
                                VipBlockText.y1, VipBlockText.y2, 5, Color.white, "No VIP", 51.11f,
                                wrapPx: VipBlockText.W, face: TmpFont.Face.LatinCardBody);
            if (txt != null)
            {
                txt.SetRenderQueue(QVipText);
                MenuDraw.SetVAlign(txt, Label.VAlign.Midline, VipBlockText);
            }

            // `tooltip trigger`（`40k_generic_bt_info`）：触发器字段原样 —— `text` 见 `VipTooltipTerm` · `localize = 1` ·
            //   `title = ""` · `tooltipAnchor = 17 (TopCenter)` · `offset = (0, −52.06, 0)` · `registerEvents = 1` ·
            //   `preventPassingClickEventToParent = 0`（⇒ 点它什么都不做）· `m_RaycastPadding = (−15,−15,−15,−15)`。
            _win.Rect(blk, "40k_generic_bt_info", VipTipIcon, "tooltip trigger", QVipText, null, true);
            var tipHit = MenuDraw.Hit(blk, "Hit",
                                      new PxRect(VipTipIcon.x1 - 15f, VipTipIcon.y1 - 15f,
                                                 VipTipIcon.x2 + 15f, VipTipIcon.y2 + 15f),
                                      QVipTipHit, null);
            var wb = tipHit != null ? tipHit.GetComponent<WindowButton>() : null;
            if (wb != null)
            {
                // ⚠️ 用 `tipTextFunc`（不是 `tipText`）：`Loc.T` 是每次现取，静态字段会把建窗那一刻的语言冻住
                wb.tipTextFunc = () => Loc.T(VipTooltipTerm);
                wb.tipAnchor = 17;                          // 原版 `tooltipAnchor = 17`（TopCenter）
                wb.tipOffset = new Vector3(0f, -52.06f, 0f); // 原版 `offset = (0, −52.06, 0)`
            }
        }

        // ============================================================ 购买等待框（类尾 · 原版 `ShopStore.TryPurchase` 第一句）
        // ⚠️ 一律追加在**类尾**：本文件有 3 条 A 档落点钉在 `:827`（`OpenBoosterPack`），
        //    往它前面插成员会整段漂移（2026-10-25 N9 那次的原形）。
        /// <summary>原版购买开始那一刻那扇等待框的**文案键**（不是明文 —— 原版传的
        /// `localizeTexts: true`，`PopUpGameWindow.SetText` 会拿它过 `LocalizationManager.GetTranslation`）。
        /// <para>出处：① 反汇编 `0x1812540BB` → `rdx = [rip+0x307EB1E]` → VA `0x1842D2BE0`；
        /// `script.json` 的 `ScriptString` 表在该地址的值 = **`MenuShop/WaitingPopup`**；
        /// ② `out_cpp2il_dev_ilspy/Everguild.LiveOps/ShopStore.cs:518` 同句；
        /// ③ 词条真值在 `Resources/official_loc_13lang.json`：EN `Processing your purchase...` ·
        /// ZH `正在处理您的购买...`（其余 11 语也在）。⇒ **⛔ 不用编文案**。</para></summary>
        public const string WaitingPopupTerm = "MenuShop/WaitingPopup";

        /// <summary>最近一次购买弹出来的那扇等待框（自检读口）。
        /// ⚠️ 购买返回时它**已经被收掉**（`HidePopUp(true)` = 原版三条回调的共用第一句）⇒
        /// 想看「当时弹没弹、几颗钮」要读这个引用 + <see cref="LastWaitingPopupHadNoButton"/>。</summary>
        public static PopUpGameWindow LastWaitingPopup;

        /// <summary>那次等待框弹起时，**主钮是否已被藏掉**（= 原版「0 颗钮」那一档真的落地）。
        /// 判据 = `PopUpGameWindow__ConfigurePopUp(3 参)` 对每颗 `LiveButtons` 调 `SetActive(false)`；
        /// 详见 <see cref="PopUpGameWindow.PrimaryVisible"/>。</summary>
        public static bool LastWaitingPopupHadNoButton;

        // ============================================================ 🆕 2026-10-28（B91_W5）：Crates/Boosters 页（原版 `BoosterShopTab : ShopTab`）
        // ⚠️ 一律追加在类尾（本文件有十几条账按 `文件:行号` 钉着）。

        /// <summary>Crates/Boosters 页（真实 Packs 页）在 `ShopData.Pages` 里的下标。🆕 会话444：旧第 5 页（index 4）已撤；
        /// 真实 Packs 页移到 **index 0**（原版 `BoosterShopTab` / `ShopTabType.CratesShop = 0`）。沿用的符号名 `CratesPage` 仍指「卡包页」。</summary>
        public const int CratesPage = 0;

        /// <summary>🆕 会话444：真实 Packs 页下标别名（与 <see cref="CratesPage"/> 同值；语义更直白）。</summary>
        public const int PacksPage = CratesPage;

        /// <summary>自检读口：本页是不是 Crates/Boosters 页。</summary>
        public bool IsCratesPageForTest { get { return _page == CratesPage; } }

        /// <summary>自检读口：最近一次「按 `OpenData.army` 自动开容器」命中的商品下标（−1 = 没命中 / 没跑）。</summary>
        public int LastAutoOpenedOffer { get; private set; } = -1;

        /// <summary>原版 `BoosterShopTab.TryOpenContainerArmy(ShopWindow.OpenData context)` 的等价物。
        /// <para>判据（第一权威 = 反汇编方法体 `decomp_full/BoosterShopTab__TryOpenContainerArmy.c`；
        /// 源码级旁证 `cpp2il/out_cpp2il_dev_ilspy/BoosterShopTab.cs:89-140`）逐句：</para>
        /// <list type="number">
        /// <item>`context.army == CardArmy.Neutral` ⇒ **直接 return**（`.c` 第一句 `if (*(int *)(param_2 + 0x10) != 0)` 的反面）；</item>
        /// <item>否则遍历本页的报价容器，取每件的**阵营**与 `context.army` **逐件比**（`.c` 里 `(**(vtable+0x1b8))(…)` 那个虚调用 = `ObtainableItem.cardArmy`）；</item>
        /// <item>命中的那一件调 `ShopOfferContainer.OpenContainer()`（**开那件报价的窗口**，不是「买 + 拆包」——
        ///   `ShopOfferContainer__OpenContainer.c` 全文 = `GetComponentReference(…, 0xc)` → `WindowsManager.OpenWindow(…)`，
        ///   **只有**那条 `CanXxx` 为假时才落 `base.OnClick()` 那条购买路）；</item>
        /// <item>随后 `*(int *)(param_2 + 0x10) = 0;` —— **把这次提示消费掉**（原文如此），⇒ 再切回本页不会重复开。</item>
        /// </list>
        /// <para>🔴 **我们这一侧的落点（如实标）**：
        /// · 「开那件报价的窗口」= <see cref="OpenBoosterInfo"/>（`Shell/BoosterInfoPopup.cs` 文件头已认定：**它就是
        ///   `ShopOfferContainer.OpenContainer` 那一跳的等价物**）；⛔ **不是** <see cref="OpenBoosterPack"/>（那是**买完拆包**，原版在服务端回执之后）。
        /// · 「每件的阵营」= **主图名反查**（`BoosterPackOpenWindow.ArmyOfArt`，全工程唯一那张 商品主图 → 阵营 的表）；
        ///   原版比的是 `ObtainableItem.cardArmy`（服务端 SO 给），本机没有那批 SO ⇒ 这是我们挑的替代，⛔ 别在这里再写第二份表。</para>
        /// <para>⚠️ **没命中时原版不出声**；我们补一条 `LogWarning`（红线：不许静默失败），且**不**清掉 `army`
        /// （原版只在命中那一支写 0 —— 照抄，⛔ 别"顺手清掉"）。</para></summary>
        void TryOpenContainerArmy()
        {
            LastAutoOpenedOffer = -1;
            var sw = _win as ShopWindow;
            var ctx = sw != null ? sw.Context : null;
            if (ctx == null) return;                                   // 原版：`Context` 为 null ⇒ 整段跳过
            if (ctx.army == ArmyIcons.Neutral) return;                  // ① 原版 `.c` 第一句：Neutral ⇒ return
            var offers = ShopData.Offers(_page);
            for (int i = 0; i < offers.Length; i++)                     // ② 逐件比阵营
            {
                bool realOffer = ShopData.IsRealShelfOffer(offers[i]);
                string fac = null;
                if (realOffer)
                {
                    // 🆕 会话444：真实容器货架直接用原版容器行的 `cardArmy`（`ContainerArmy` = CardArmy 枚举整数；比图名反查更硬）。
                    //   `ContainerArmy==0`（传奇变体行/未标）不匹配任何非 Neutral 提示。
                    if (offers[i].ContainerArmy != ctx.army) continue;
                }
                else
                {
                    fac = BoosterPackOpenWindow.ArmyOfArt(offers[i].Art);
                    if (string.IsNullOrEmpty(fac)) continue;                // 非「按阵营分」的卡包（如 generic）⇒ 不匹配
                    if (ArmyIcons.Id(fac) != ctx.army) continue;
                }
                LastAutoOpenedOffer = i;
                OpenBoosterInfo(i);                                     // ③ 原版 `ShopOfferContainer.OpenContainer()`
                Debug.Log("[Shop] crates 页：按 `OpenData.army = " + ctx.army + "`（" + (ArmyIcons.Faction(ctx.army) ?? "认不出")
                        + "）自动开了第 " + (i + 1) + " 件（`" + offers[i].Name + "`）的详情窗；随后把这次提示消费掉"
                        + "（原版 `BoosterShopTab__TryOpenContainerArmy.c` 末句 `context.army = 0`）");
                ctx.army = ArmyIcons.Neutral;                           // ④ 原版消费掉这次提示（⛔ 别挪到 Log 之前，否则日志印 0）
                return;
            }
            Debug.LogWarning("[Shop] crates 页：`OpenData.army = " + ctx.army + "`（" + (ArmyIcons.Faction(ctx.army) ?? "认不出")
                           + "）在本页 " + offers.Length + " 件里**没有对应的卡包** ⇒ 不弹窗（原版这一支也不出声）");
        }

        // ============================================================ 🆕 2026-10-28（`B93_E13` · G1）
        // 原版 `VIPCardShopTab.VipTimerOnOnRunOutOfTime()` 的自检读口（**追加在类尾**，不动既有成员行号）。
        //
        // 判据（`VIPCardShopTab__VipTimerOnOnRunOutOfTime.c` = **一句** `CheckVIPState()`；
        //   `VIPCardShopTab__OnOpen.c` 里那一句 `vipTimer.OnRunOutOfTime += VipTimerOnOnRunOutOfTime`）
        // ⇒ 我们的等价物 = `_vipTimer.OnRunOutOfTime += OnVipTimerRunOutOfTime`（`BuildVipStatus`）+
        //    `OnVipTimerRunOutOfTime` 里那句 `Setup()`（**逐字等价**：`CheckVIPState` 就是按 VIP 态重建状态行/遮罩）。
        //
        // 🔴 **今天这个回调一次都不会被调用**，而且**不是因为我们没接**：本机拿不到 VIP 到期时刻
        //    （`InventoryManager.GetExpirationDate(Store.RequiredItem)` 的那个 `RequiredItem` 在远端 store SO 里，
        //    见 `ShopData.VipExpiresAt` 恒 null + `VipExpiryUnknownReason`）⇒ `TimerDisplay` 恒 `--`、永不走完。
        //    ⇒ **不许为了「看起来会动」编一个到期时刻**（用户口径：不编日期）。
        //    这条断言盯的正是「**数据缺 ⇒ 不假装倒计时**」：目标时刻必须是 null、文本必须是 `--`。

        /// <summary>自检读口：VIP 页那颗倒计时（`null` = 这一页不是 VIP 页 / 没建）。</summary>
        public TimerDisplay VipTimerNode { get { return _vipTimer; } }

        /// <summary>自检读口：VIP 页**有没有到期时刻**（原版 `InventoryManager.GetExpirationDate(RequiredItem)` 的结果）。
        /// 本机恒 `null`（数据在远端 store SO）⇒ 倒计时不许印出一个具体日期。</summary>
        public static bool VipExpiryKnown { get { return ShopData.VipExpiresAt.HasValue; } }

        /// <summary>原版 `VIPCardShopTab.VipTimerOnOnRunOutOfTime()` = `CheckVIPState()`。**只有计时器真的走完**
        /// （原版 `TimerDisplay.OnRunOutOfTime`）才会被调到；本机永远不会（见上）。直接调它可以验等价物。</summary>
        public void VipTimerRunOutOfTime()
        {
            OnVipTimerRunOutOfTime();
        }

        // ============================================================ 🆕 2026-10-29（执行代理 `B97_REMOTE1`）
        //   账 `商店:203` —— 原版 `PurchasePremiumWindow.OnPurchasedFailed(string purchaseID)` 的等价物。
        //   判据（`decomp_full/PurchasePremiumWindow__OnPurchasedFailed.c` 逐句）：
        //     ① `ErrorPopupWindowController.ShowErrorMessage(10)`（10 = `CustomError.InternetUnreachable`）
        //     ② `WindowsManager.HidePopUp(forceHide: true)`（收掉「正在处理您的购买…」等待框）
        //     ③ 清掉 `itemBeingPurchased`（本地无此字段：我们每次都是**同步**买完，没有「在途订单」这一态）。
        //   ⚠️ 顺序：原版是「先弹错误、后收等待框」；我们这边收等待框在 `DoBuy` 里**先**跑（那是既有次序，
        //     而且不能反过来 —— 否则等待框会盖在错误窗上面）。最终画面一致：错误窗在最上层。
        //   ⚠️ 本地**唯一**会走到这里的成因 = 「这一件在本页取不到」（`ShopData.BuyNotFound`）；
        //     服务端回包那一支仍然不可达（原版已关服，判据在远端）—— 那一格已如实记在账 `商店:203` 的差异列。

        /// <summary>自检读口：本地购买**失败支**走过几次（原版 `onFailPurchase` 那条）。</summary>
        public static int PurchaseFailedCalls { get; private set; }
        /// <summary>自检读口：最近一次失败支拿到的返回值（= `ShopData.BuyNotFound`）。</summary>
        public static string LastPurchaseFailResult { get; private set; }
        /// <summary>自检读口：最近一次失败支的点位（页下标 / 件下标）。</summary>
        public static int LastPurchaseFailPage = -1, LastPurchaseFailIndex = -1;

        /// <summary>自检收尾：把失败支的三个读口清零。</summary>
        public static void ResetPurchaseFailForTest()
        {
            PurchaseFailedCalls = 0; LastPurchaseFailResult = null;
            LastPurchaseFailPage = -1; LastPurchaseFailIndex = -1;
        }

        /// <summary>原版 `PurchasePremiumWindow.OnPurchasedFailed` 那一支（见本节头）。
        /// <para>返回 `got` 原样交给 <see cref="DoBuy"/> 的调用方（`DoBuy` 返回的是「买到了什么」那句话，
        /// 失败时它就是 `ShopData.BuyNotFound` —— ⛔ 别在这里编一句「买到了 X」）。</para></summary>
        string OnPurchaseFailed(int idx, string got)
        {
            PurchaseFailedCalls++;
            LastPurchaseFailResult = got;
            LastPurchaseFailPage = _page;
            LastPurchaseFailIndex = idx;
            Debug.LogWarning("[Shop] 购买**失败**（第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件）：`ShopData.Buy` 返回 `"
                           + got + "` —— 这一件在本页不存在（原版这一支来自服务端回包，本地 0 命中）"
                           + " ⇒ 照原版 `PurchasePremiumWindow.OnPurchasedFailed` 走错误弹窗（`ShowErrorMessage(10)`）"
                           + "，⛔ 不谎报「买到了」。");
            // ① 原版第一句：错误弹窗（10 = `CustomError.InternetUnreachable`）
            ErrorPopupWindowController.ShowErrorMessage(CustomError.InternetUnreachable);
            return got;
        }

        // ============================================================ 🆕 2026-10-29（执行代理 `B97_SHOP2`）
        //   账 `商店:297` —— 原版「限购售罄」那一档在**购买入口**上的闸（判据全文 → `ShopData.SoldOut`）。
        //   原版把这道闸做在 `CatalogItemContainer.Refresh()` 里：售罄 ⇒ `Selectable.set_interactable(0)`
        //   （`decomp_full/CatalogItemContainer__Refresh.c:45-51` 算 `bVar12`、`:65-77` 落 `interactable`）
        //   ⇒ **点击根本不进购买链**、连 `MenuShop/WaitingPopup` 都不弹。
        //   ⇒ 我们的对位 = `Buy(idx)` 的第一句（早于传奇确认、早于 `DoBuy` 的等待框）；
        //     `DoBuy` 里那一条（`OnPurchaseSoldOut`）是**数据层再挡一次**（`ShopData.Buy` 自己也会返回 `BuySoldOut`）。
        //   ⚠️ **仍存的差异**（已写进账 `商店:297` 的差异列）：原版售罄格的**按钮不可点且变灰**，
        //     我们的 `MenuDraw.Hit` 是建树时挂的闭包 ⇒ **点得到**，由这里**拒绝 + 出声**。
        //     变灰那一档的判据没解（`PriceDisplayButton__set_Interactable.c` 只做
        //     `Selectable.set_interactable(value)` + 一个 `Behaviour.enabled = value`，颜色来自 prefab 的
        //     `m_DisabledColor`，那个值尚未取）⇒ 待接线（⛔ 别自己编一个灰色）。

        /// <summary>自检读口：售罄被拒了几次（= 原版 `interactable = false` 那一档被点到的次数）。</summary>
        public static int SoldOutRefusals { get; private set; }
        /// <summary>自检读口：最近一次售罄拒绝的页 / 件下标（`-1` = 没发生过）。</summary>
        public static int LastSoldOutPage = -1, LastSoldOutIndex = -1;

        /// <summary>自检收尾：把售罄那一档的三个读口清零（否则跨段污染）。</summary>
        public static void ResetSoldOutForTest()
        {
            SoldOutRefusals = 0; LastSoldOutPage = -1; LastSoldOutIndex = -1;
        }

        /// <summary>= 原版「售罄 ⇒ 点不进去」的本地形态：**拒绝 + 出声**。
        /// <para>⛔ **不弹错误窗** —— 原版那一档**没有** `OnPurchasedFailed`（错误窗只属于服务端回包失败）；
        /// 也 ⛔ **不静默**（红线：点了必须有反应）。</para></summary>
        string RefuseSoldOut(int idx)
        {
            SoldOutRefusals++;
            LastSoldOutPage = _page; LastSoldOutIndex = idx;
            var offs = ShopData.Offers(_page);
            int max = idx >= 0 && idx < offs.Length ? offs[idx].AvailableMax : 0;
            Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件**已售罄**（限购剩 "
                           + ShopData.AvailableOf(_page, idx) + "/" + max + "）⇒ **不买**。原版把这一档做在按钮的 "
                           + "`interactable = false` 上（`CatalogItemContainer__Refresh.c:45-77`），连购买链都不进；"
                           + "我们这一侧点得到 ⇒ 在这里拒绝（⛔ 不静默、⛔ 不弹错误窗、⛔ 不谎报买到了）");
            return ShopData.BuySoldOut;
        }

        /// <summary>`DoBuy` 的「数据层再挡一次」支：`ShopData.Buy` 回 <see cref="ShopData.BuySoldOut"/> 时走这里。
        /// <para>⚠️ 与 <see cref="OnPurchaseFailed"/> **不是一回事**：那条是「这一件本地不存在」⇒ 原版
        /// `OnPurchasedFailed`（错误窗 10 = `InternetUnreachable`）；售罄在原版**没有任何弹窗**。</para></summary>
        string OnPurchaseSoldOut(int idx, string got)
        {
            SoldOutRefusals++;
            LastSoldOutPage = _page; LastSoldOutIndex = idx;
            Debug.LogWarning("[Shop] `ShopData.Buy` 回 `" + got + "`（第 " + (_page + 1) + " 页第 " + (idx + 1)
                           + " 件已售罄）⇒ 不记账、**不弹错误窗**（原版这一档是按钮不可点，⛔ 不是 `OnPurchasedFailed`）");
            return got;
        }

        // ============================================================ 🆕 2026-10-31（`B106_W14`）：小屏档 / Flexible 族 / 已拥有两档 / 余额闸
        //
        // ---- 判据（一条一句，全部现读，⛔ 不是估的）----
        // ① **小屏系数**（`ShopTab.cs:186-235` 逐句）：`if (!GameStaticData.smallScreenUI) return;` ⇒ 非小屏**一格都不改**；
        //    之后 Grid 族 `gridLayoutContent.cellSize = 原始格尺寸 × contentLayoutElementsSizeMultiplierSmallScreens`、
        //    Flexible 族 `flexibleGridLayoutContent.ItemSize = itemSize × 同一个乘数`。乘数**按 prefab 不同**：
        //    Grid 族 5 份 = **1.18**、Flexible 族 3 份 = **1.05**（`AUD05_state_matrix_商店窗.md` §1·3 / §2·2 逐份实读）。
        //    ⚠️ 本窗 `extraScaleSmallScreen = 1.0`（`Shop Menu Variant` MB 实读）⇒ **窗根不被缩放器放大**，
        //    小屏档**只走这一条格尺寸的乘数**（`TransformScalerBySmallScreenUI.cs` 文件头 ③）。
        // ② **Flexible 族**（`AUD05…商店窗.md` §1·4 / §2·4 / §3·1 S1′）：
        //    `Content` 宽 = (itemW+gapX)×列 − gapX + padL + padR · 子件位置 = (padL + col×(itemW+gapX), padT + row×(itemH+gapY)) ·
        //    `rows 2` · `columns 200`（上限，列数实际由**件数**定）· `itemSize 372.9×427.9` · `spacing (28,32)` ·
        //    `pad (50,25,25,0)` · `ScrollRect h=1 v=0`（横向）· `Viewport.RectMask2D.m_Softness = (0,0)`。
        //    分派依据：本窗第 5 页 = Crates/Boosters，原版 `BoosterShopTab : ShopTab` ↔ prefab `Packs Tab`（`ShopData.Pages[4]`）。
        // ③ **已拥有两档**（两段不同的原版代码，见 `BuildCell` 里那段注释）：catalog 族 ⇒ `Owned`；offer 族 ⇒ `Open ({n})`。
        // ④ **余额闸**：原版 `CatalogItemContainer__Refresh.c:45-77` 把 `HasEnoughCurrency()` 与售罄、已拥有并入**同一个布尔**
        //    再落 `Selectable.set_interactable` ⇒「买不起 ⇒ 按钮不可点 + 变灰」（`PriceDisplayButton.set_Interactable(0)`）。
        // ⑤ **页签禁用**（`ShopWindow__CreateStoreTab.c:95-98`）：`if (*(char*)(storeData + 0x22) == 0) TabButtons.ToggleInteractable(tab, false)`。
        //    🔴 **2026-10-31 现核（`B106_W14`）：那个 `+0x22` 的 bool = `LiveOpsEventData.enabled`** —— §6·4 的 `?` 可以销掉。
        //    三条独立判据：① `Everguild.LiveOps.LiveOpsEventData__IsActive.c:7` 第一句就是 `if (*(char*)(this + 0x22) == '\0')`，
        //    而 `IsActive` 的语义入口正是 `enabled`（`LiveOpsEventData` 里 `public bool enabled;` 是第 4 个布尔字段）；
        //    ② `BaseParentEventWindow__CreateEventTab.c:82-88` 是**同一段形状**（同一个 `+0x22`、同一个 `ToggleInteractable(...false)`），
        //    而我们的 `Shell/ParentEventWindow.cs:1684/1729-1740` 早按 `ev.GetData().enabled == false` 实现并已接线 ⇒ 口径一致；
        //    ③ 反证：`+0x22` 那一路的**同一个取对象调用**在 `ShopWindow__CreateStoreTab.c` 里还被用来读 `+0x68`
        //    （`= ShopStoreData.extraNotificationsToWatch`）⇒ 该对象就是 **store 的 Data**（`ShopStoreData : ShopEventData : LiveOpsEventData`）。
        //    ⇒ 我们这一侧 = 每页一个「store 是否启用」的开关（`ShopWindow.PageEnabled`，默认全 true = 原版各 store 都启用）。

        /// <summary>Grid 族小屏乘数（原版 `contentLayoutElementsSizeMultiplierSmallScreens`，5 份 prefab 逐份实读 = 1.18）。</summary>
        public const float SmallGridScale = 1.18f;
        /// <summary>Flexible 族小屏乘数（3 份 prefab 逐份实读 = 1.05）。</summary>
        public const float SmallFlexScale = 1.05f;

        // ============================================================ 🆕 会话453（N-06）：Flexible 生产档改吃「原版运行期矩形」真值
        //  🔴 真值来源（动态新证据优先于静态 prefab）：主线程实启原版 1600×900（假服务端 strict，pid18000，进商店「增强包」），
        //    wf_agent find 读到的 SCREEN actual px（记录 `d:/4/_tmp_view/s453_n06_original_runtime_rects.txt`；截图
        //    `E:/warpforge/_tmp_view/shots/s453_n06_original_shop_1600.png`）：13 件在售，先填满 2 行再换列，共 7 列。
        //      · 根格 / `foreground`：rect=[296,97,343,266]（col0 上排）· 下排 [296,374,343,266]；列 x=296,651,1006,1361,1716,2071,…（列距 355）· 行距 277（11px 缝）。
        //      · `name-bg`：rect=[298,264,339,99] · 下排 y=542（行距 278）/ 列 x=298,653,1008,1363,1718,2073,…（列距 355）。
        //      · `Price Display Button`：rect=[307,323,230,35] · 下排 y=601（行距 278）/ 列 x=307,662,1017,1372,1727,2082,2437,…（列距 355）。
        //        （name-bg / 价钮的 278 与根格 277 是原版世界角取整到屏幕像素后的 1px 量级差；同一行内都只差 ≤1px。）
        //  ⇒ 反推设计 px（D4 设计空间 1920×1080 → 1600×900 actual：`LayoutSpace` 世界映射 ×5/6，即设计 px = actual×1.2）：
        //      itemW = 343×1.2 = 411.6 · itemH = 266×1.2 = 319.2 · gapX = (355−343)×1.2 = 14.4 · gapY = (277−266)×1.2 = 13.2。
        //  留白（D4 的 FlexScrollView 原点 design 330.67,70.94 → actual 275.56,59.12；原版运行期首格 actual 296,97）：
        //      padL = 296×1.2 − 330.67 = 355.2 − 330.67 = 24.53 · padT = 97×1.2 − 70.94 = 116.4 − 70.94 = 45.46。
        //      padR：运行期矩形本身不直接给右留白 ⇒ 用原版运行期底部横向滑块长度反推（唯一可观测的「内容总宽」）：
        //        原版实拍滑块米白实心段 x≈421..889（含圆角抗锯齿几何宽≈468.4 actual；旧 D4 prefab 档同一公式算 501.4 → 实拍 ≈500，吻合）；
        //        D4 `SyncPackScrollbar` 几何宽 = SlidingArea.W(1080.31) × 视口宽/contentW ⇒ contentW ≈ 1589.30 ÷ (468.4 ÷ (1080.31×5/6)) ≈ 3054.5 design。
        //        ⇒ padR ≈ 3054.53 − [(411.6+14.4)×7 − 14.4 + 24.53] = 3054.53 − 2992.13 = 62.4。**这是由运行期滑块反推的估值（±3 design px 量级）**，⛔ 不是 prefab 序列化读数。
        //      padB：运行期矩形与滑块都量不到它（D4 的 contentH 也不吃它）⇒ 保留 prefab 原值 0，不编新数。
        //  面板/槽位层级仍与原版静态 prefab `Booster Offer Container` 同构（见 `BoosterOfferCell`）；原版运行期把这一族缩放后的内件位置/尺寸全部一致地映射进 343×266 actual（见该文件头 N-06 注）。
        //  小屏档保持原版 `ShopTab.Setup` 语义：只把 itemSize 乘 `SmallFlexScale`（1.05），spacing/padding 不乘。
        //  ⚠️ 下面的 `PrefabFlex*` = 静态 prefab 实读旧值（372.9×427.9 / 28,32 / 50,25,25,0）。它只在 **显式旧夹具模式**
        //     （`ShopStorefrontManifest.LegacyFixturePagesForTest == true` / Gold 夹具）里生效，供既有 Editor 断言逐位不变地继续验旧夹具；
        //     Player 生产 / Editor 非批处理（`ProductionPacksActive == true`）一律走上面的运行期校正值。⛔ 别把 `PrefabFlex*` 当生产真值。
        /// <summary>🆕 会话453 N-06：**原版运行期实测**的 Flexible `itemSize`（1600×900 actual 343×266 → 设计 px 411.6×319.2；生产档生效）。</summary>
        public const float FlexItemW = 411.6f, FlexItemH = 319.2f;
        /// <summary>🆕 会话453 N-06：**原版运行期实测**的列距/行距减去 itemSize（actual 355−343=12 / 277−266=11 → 设计 px 14.4 / 13.2）。</summary>
        public const float FlexGapX = 14.4f, FlexGapY = 13.2f;
        /// <summary>🆕 会话453 N-06：运行期校正 padding（设计 px）。L/T 由原版首格 actual(296,97) 与 D4 视口原点反推；R 由原版运行期滑块长度反推（估值）；B 沿用 prefab 0。</summary>
        public const float FlexPadL = 24.53f, FlexPadR = 62.4f, FlexPadT = 45.46f, FlexPadB = 0f;

        /// <summary>prefab 静态实读旧值（`Packs Tab` / `Generic Shop Tab` 逐字段相同）—— ⛔ 仅供显式旧夹具模式；生产用上面的 `Flex*`。</summary>
        public const float PrefabFlexItemW = 372.9f, PrefabFlexItemH = 427.9f;
        /// <summary>prefab 静态 `spacing (28,32)`（仅旧夹具）。</summary>
        public const float PrefabFlexGapX = 28f, PrefabFlexGapY = 32f;
        /// <summary>prefab 静态 `padding (left 50, right 25, top 25, bottom 0)`（仅旧夹具）。</summary>
        public const float PrefabFlexPadL = 50f, PrefabFlexPadR = 25f, PrefabFlexPadT = 25f, PrefabFlexPadB = 0f;

        // ⑥ **`AdaptFlexibleGridLayoutByAspectRatio.ModifyFlexibleLayout`（非 16:9 那档）· 2026-10-31 现核，本批【没接】**
        //    —— 判据 = `decomp_full/AdaptFlexibleGridLayoutByAspectRatio__ModifyFlexibleLayout.c` 逐句（**方法体在**，R2 报的
        //    「全仓 0 命中」指的是**我们工程里没有这个类**，不是反编译里没有）：
        //      factor = max(`1.0`, `1.77778` ÷ (Screen.width ÷ Screen.height))      ← 两个常量现读：`0x1834b32d0` = 1.77778 · `0x1834b2bb8` = 1.0
        //      newItemSize = (originalItemSize.x, **originalItemSize.y × factor**)   ← **只改高**（`this+0x28` = x、`this+0x2c` = y）
        //      差值的平方和 > `0.0001`（`0x1834b32f8`，**8 字节 double**）才 `LayoutRebuilder.MarkLayoutForRebuild`
        //    ⇒ **它只对「非 16:9」生效**，而在我们这一侧设计空间是**固定 1920×1080**（`LayoutSpace.DesignPxW/H` 是 `const`；
        //    改成原版 `CanvasScaler(Expand)` 那条路 `LayoutSpace.cs:88-105` 记着「当天就回滚」，属 AUD05 §1·1 的高风险件、
        //    须调度台先裁断）⇒ **这里没有可落的地方**：`Screen` 的宽高比在我们这一层**改变不了任何布局**。
        //    ⛔ 别照着抄一个「按 Screen 算但我方设计空间不动」的乘数 —— 那会变成**只在某些窗口上错开**的静默缺陷。

        /// <summary>Flexible 族的 `Packs Scroll View`（判据 `AUD05_state_matrix_商店窗.md` §2·4：相对 `Tabs` 的
        /// `163.5,0 → 1752.8,1009.1`，再 +(167.17, 70.94)）⇒ 绝对 **330.67,70.94 → 1919.97,1080**（1589.31 × 1009.06）。
        /// ⚠️ 与 Grid 族的 `ScrollView`（329.76,127.62→1920,1080）**差 0.91 / 56.68** —— 页头在 Flexible 族是 INACT，所以从页顶起。</summary>
        public static readonly PxRect FlexScrollView = new PxRect(330.67f, 70.94f, 1919.97f, 1080.00f);

        /// <summary>本页的 `Packs Scroll View` 矩形（两族分家，见 <see cref="FlexScrollView"/>）。</summary>
        public PxRect ScrollRectNow { get { return IsFlexiblePage ? FlexScrollView : ScrollView; } }

        /// <summary>本页是不是 **Flexible 族**（原版 `Packs Tab` / `Generic Shop Tab`）。
        /// 我们的第 5 页（`CratesPage`）= Crates/Boosters ⇒ 原版 `BoosterShopTab` ⇔ prefab `Packs Tab` ⇒ **是**。</summary>
        public bool IsFlexiblePage { get { return _page >= 0 && _page < ShopData.Pages.Length && ShopData.Pages[_page].Flexible; } }

        /// <summary>本页属 **offer 族**（`ShopOfferContainer` / `PriceDisplayButton.Setup(IShopOffer)` 那一族）。
        /// 与 <see cref="IsFlexiblePage"/> 同一批（原版 `Packs Tab` 里的格子是 `Booster Offer Container`）。
        /// ⚠️ 「页 → 族」这层映射**是我们接的线**（原版看服务端 item 的派生类型，我们商品表没有那栏）—— 已标 `🔶 自己设计`。</summary>
        public bool IsOfferFamily { get { return IsRealOfferPage; } }

        /// <summary>Grid 族的**有效格宽**（= 335.6 × 小屏 1.18，静态：`GridCols` 要用）。</summary>
        public static float CellWNow { get { return CellW * (SmallScreenUI.Enabled ? SmallGridScale : 1f); } }
        /// <summary>Grid 族的**有效格高**（= 475 × 小屏 1.18）。</summary>
        public static float CellHNow { get { return CellH * (SmallScreenUI.Enabled ? SmallGridScale : 1f); } }

        /// <summary>🆕 会话453（N-06）：本页生效的是不是**原版运行期校正**的 Flexible 几何（= 生产清单的真实增强包页 / Editor 非批处理的同一档）。
        /// false = Grid 族，或显式旧夹具（旧样例 / Gold 夹具）⇒ 沿用 prefab 静态值，旧断言逐位不变。</summary>
        public bool RuntimeFlexLayoutActive { get { return IsFlexiblePage && ShopStorefrontManifest.ProductionPacksActive; } }

        /// <summary>🆕 N-06：本页生效的基础 itemW（未乘小屏系数）。生产真货架 = 运行期实测 <see cref="FlexItemW"/>；旧夹具 = <see cref="PrefabFlexItemW"/>。</summary>
        public float FlexItemWNow { get { return RuntimeFlexLayoutActive ? FlexItemW : PrefabFlexItemW; } }
        /// <summary>🆕 N-06：本页生效的基础 itemH（未乘小屏系数）。</summary>
        public float FlexItemHNow { get { return RuntimeFlexLayoutActive ? FlexItemH : PrefabFlexItemH; } }
        /// <summary>🆕 N-06：本页生效的列间隙（设计 px；不乘小屏系数）。</summary>
        public float FlexGapXNow { get { return RuntimeFlexLayoutActive ? FlexGapX : PrefabFlexGapX; } }
        /// <summary>🆕 N-06：本页生效的行间隙（设计 px；不乘小屏系数）。</summary>
        public float FlexGapYNow { get { return RuntimeFlexLayoutActive ? FlexGapY : PrefabFlexGapY; } }
        /// <summary>🆕 N-06：本页生效的左留白（设计 px）。</summary>
        public float FlexPadLNow { get { return RuntimeFlexLayoutActive ? FlexPadL : PrefabFlexPadL; } }
        /// <summary>🆕 N-06：本页生效的右留白（设计 px；只进 contentW，原版运行期滑块长度反推值见常量注）。</summary>
        public float FlexPadRNow { get { return RuntimeFlexLayoutActive ? FlexPadR : PrefabFlexPadR; } }
        /// <summary>🆕 N-06：本页生效的上留白（设计 px）。</summary>
        public float FlexPadTNow { get { return RuntimeFlexLayoutActive ? FlexPadT : PrefabFlexPadT; } }
        /// <summary>🆕 N-06：本页生效的下留白（设计 px；D4 的 Flexible 内容高式子不吃它，保留诊断读口）。</summary>
        public float FlexPadBNow { get { return RuntimeFlexLayoutActive ? FlexPadB : PrefabFlexPadB; } }

        /// <summary>**本页**的格宽（Flexible 生产档 = 运行期校正 `411.6 × 小屏 1.05`；旧夹具档 = prefab `372.9 × 1.05`；Grid 族 = <see cref="CellWNow"/>）。</summary>
        public float PageCellW { get { return IsFlexiblePage ? FlexItemWNow * (SmallScreenUI.Enabled ? SmallFlexScale : 1f) : CellWNow; } }
        /// <summary>**本页**的格高（同上：生产 `319.2 × 小屏 1.05`；旧夹具 `427.9 × 1.05`）。</summary>
        public float PageCellH { get { return IsFlexiblePage ? FlexItemHNow * (SmallScreenUI.Enabled ? SmallFlexScale : 1f) : CellHNow; } }

        /// <summary>把「格内局部矩形」换算成绝对矩形 —— **按格的缩放比例映射**。
        /// <para>🔴 判据：原版格子里那些件是**按父的归一化锚点**摆的（`Catalog Item Shop Container` 的 `background`
        /// `anchorMin (0,0) / anchorMax (1,1)`、`price-bg` `(0,0.0452)-(1,0.1812)`、`Counter` `(0,0.1493)-(1,0.2175)` … 逐件实读），
        /// 所以 `GridLayoutGroup` 把格改大/改小之后，**内件是逐比例缩放的**（不是「格变大、件不动」）。
        /// ⇒ 我们按 `sx = cell.W/CellW · sy = cell.H/CellH` 把模板矩形映射进实际格。
        /// ⚠️ 桌面 Grid 档 `sx = sy = 1` ⇒ 与旧写法**逐位相同**（现有断言不受影响）。</para></summary>
        PxRect CellRect(PxRect cell, PxRect inner)
        {
            float sx = cell.W / CellW, sy = cell.H / CellH;
            if (Mathf.Abs(sx - 1f) < 1e-4f && Mathf.Abs(sy - 1f) < 1e-4f) return Rect(cell, inner);
            return new PxRect(cell.x1 + inner.x1 * sx, cell.y1 + inner.y1 * sy,
                              cell.x1 + inner.x2 * sx, cell.y1 + inner.y2 * sy);
        }

        /// <summary>词条三档一起算（`Loc.HasAnyTerm`），缺键才回英文兜底 —— ⛔ 不让键名印到屏上。</summary>
        static string TermOr(string key, string en) { return Loc.HasAnyTerm(key) ? Loc.T(key) : en; }

        /// <summary>「已拥有」那一档的价格区文案（见 `BuildCell` 里那段注释的两条原版分支）。</summary>
        string OwnedPriceText(int n)
        {
            // offer 族：`Format(Loc("MenuShop/ShopContainer/OpenButton"), n)` ⇒ `Open ({0})`（官方表 EN/中文「打开 ({0})」）
            if (IsOfferFamily) return TermOr("MenuShop/ShopContainer/OpenButton", "Open ({0})").Replace("{0}", n.ToString());
            // catalog 族：`priceDisplay.Setup(Loc("MenuShop/Owned"))` ⇒ `Owned`（官方表 EN `Owned` / 中文「拥有」）
            return TermOr("MenuShop/Owned", "Owned");
        }

        /// <summary>这一件**在原版「已拥有」那一档里**算不算已拥有（两族判法不同：catalog 族只在 `item is CosmeticItem` 时才算 · offer 族只看 `GetOwnedCount > 0`）⇒ 本文件只有这一处表达（⛔ 别在调用点各写一遍）。🔶 自己设计（非原版）：原版按服务端 item 派生类型判 `is CosmeticItem`，本地无该字段 ⇒ 用 `Type=="Cosmetic"` 映射 · 调度台 2026-10-31 裁定
        /// 判据 = `out_cpp2il_dev_ilspy/CatalogItemContainer.cs:206-257`（`if (item is CosmeticItem) {…} else obj8 = 0;` ⇒ 卡包/通货/票券这类消耗品**不进**「已拥有」档）；offer 族 = `PriceDisplayButton.cs:52-101`（`GetOwnedCount > 0` ⇒ `Open ({n})`，**不分类型**）。</summary>
        public bool IsOwnedCell(int idx) { var o = ShopData.Offers(_page); return idx >= 0 && idx < o.Length && ShopData.OwnedOf(_page, idx) > 0 && (IsOfferFamily || o[idx].Type == "Cosmetic"); }

        /// <summary>价格区这一格现在**该不该灰 / 该不该拦**（原版 `CatalogItemContainer__Refresh.c:45-77` 那一个布尔
        /// + `PriceDisplayButton.cs:52-145` 的已拥有/真钱支）。
        /// <para>· 已拥有 + **offer 族** ⇒ `Open ({n})`，**强制可点**（原版 `Interactable = true`）⇒ **不拦**；
        /// · 已拥有 + catalog 族 ⇒ `interactable` 里 AND 掉 `!已拥有` ⇒ **拦**；
        /// · 未拥有 + **离线不可付的报价**（🆕 会话443 B2 A4：真钱任何档 / unavailable / 未定义币种）⇒ **拦**（硬禁 + 灰材质）；
        /// · 未拥有 + 普通币种 ⇒ 售罄 或 买不起 ⇒ **拦**；免费 ⇒ 不拦（原版 `HasEnoughCurrency` 对 free 恒真）。</para></summary>
        public bool PriceButtonBlocked(int idx)
        {
            // 🆕 会话444/445：真实卡包货架 —— **已拥有真实容器 >0 ⇒ 按原版 `PriceDisplayButton.Setup` 可点 `Open ({n})`（不拦）**；
            //   未拥有 ⇒ 会话446（Phase C）：只有带证据真实报价且余额够才放行（`OfflineShopLedger` 真扣款入库）；生产无价源 ⇒ 仍 `--` 灰+硬禁。
            //   （会话444 曾因 `BoosterPackOpenWindow` 双 Build 先扣后退 RollPack 临时一律硬禁；会话445 已修开包窗为单次延迟 Build + 严格真容器入口。）
            if (IsRealOfferPage)
            {
                // 🆕 会话446（Phase C）：已拥有 >0 ⇒ `Open (n)` 可点；未拥有 ⇒ 只有**带证据的真实报价**才按原版 `PriceDisplayButton.Setup`
                //   判 `HasEnoughCurrency`：可付且买得起 ⇒ 可点；无真源价 / 不可付 / 买不起 ⇒ 硬禁 + 灰。
                //   生产表为空 ⇒ 未拥有 11 件全落回 true（与 Phase B 生产观感/行为逐位相同）。
                if (ShopData.OwnedOf(_page, idx) > 0) return false;
                var realOffs = ShopData.Offers(_page);
                if (realOffs == null || idx < 0 || idx >= realOffs.Length) return true;
                var ro = realOffs[idx];
                if (string.IsNullOrEmpty(ro.ContainerId) || !OfflineBoosterPriceBook.HasTradablePrice(ro.ContainerId)) return true;
                if (!ShopPriceRules.IsPurchasable(ro.Price)) return true;
                return !ShopPriceRules.CanAfford(ro.Price);
            }
            if (IsOwnedCell(idx)) return !IsOfferFamily;
            var o = ShopData.Offers(_page);
            if (o == null || idx < 0 || idx >= o.Length) return false;
            if (!ShopPriceRules.IsPurchasable(o[idx].Price)) return true;   // 🆕 A4：真钱无 IAP ⇒ 原版 `--` + `Interactable=false`；有 IAP 串离线仍无支付通道 ⇒ 同样硬禁
            return ShopData.SoldOut(_page, idx) || !CanAfford(_page, idx);
        }

        /// <summary>这一格的报价在离线版**可不可付**（`ShopPriceRules.IsPurchasable`；越界回 true —— 越界交回原来的 `BuyNotFound` 失败支）。
        /// `Buy` / `DoBuy` 的「真钱/不可用一律拒绝」闸与 `PriceButtonBlocked` 共用同一判据。</summary>
        bool PricePayable(int idx)
        {
            var o = ShopData.Offers(_page);
            if (o == null || idx < 0 || idx >= o.Length) return true;
            return ShopPriceRules.IsPurchasable(o[idx].Price);
        }

        /// <summary>这一格价签**应显的文本**（`BuildCell` 与 <see cref="PriceTextForTest"/> 共用这一份，⛔ 不两处各写）。
        /// 已拥有 ⇒ `Owned` / `Open ({n})`；否则走 `ShopPriceRules.Text(Price, StrikeThrough)`（原版 N0 / Free 词条 / 真钱 IAP 串或 `--` / `<s>`）。</summary>
        public string PriceTextOf(int idx)
        {
            var o = ShopData.Offers(_page);
            if (o == null || idx < 0 || idx >= o.Length) return null;
            ShopOffer off = o[idx];
            if (IsOwnedCell(idx))
            {
                string owned = OwnedPriceText(ShopData.OwnedOf(_page, idx));
                // 原版 `PriceDisplay.Setup(string)` 对传入文本（含 Owned / Open）无条件按 `useStrikeThrough` 开头插 `<s>` ⇒ 统一同一语义。
                return off.StrikeThrough ? ShopPriceRules.StrikePrefix + owned : owned;
            }
            return ShopPriceRules.Text(off.Price, off.StrikeThrough);
        }

        /// <summary>自检读口：这一格的价格文本**现在应该是什么**（直接转调 <see cref="PriceTextOf"/>，与 `BuildCell` 同一份判断，⛔ 不另写一遍）。
        /// ⚠️ 它**不读节点** —— 要读屏上那颗字用 `FindChild(cell,"Button Text")`。</summary>
        public string PriceTextForTest(int idx) { return PriceTextOf(idx); }

        // ---- 余额闸（原版 `CurrencyValue.HasEnoughCurrency()` 的离线对位）----
        //
        // 🆕 2026-12-26（会话443 · B2 A4 + 数据模型最小步）：**旧「展示串 → 数值 / 币种键」整段已撤**
        //   （`ParsePriceAmount` / `CurrencyKeyFor` / `PriceAmountOf` 不再存在；⛔ 运行时不得再从展示串反解金额、按 Type/Name 猜币种）。
        //   现在：金额 = `ShopPrice.Amount`（int），币种 = `ShopPrice.Currency`（原版 GameCurrency 枚举），判据 = `ShopPriceRules.CanAfford`。
        //   🔶 自己设计（非原版）：余额仍是既有离线固定钱包 `Wallet`（每种键未记账都给 `StartAmount = 2000`，用户边界②；
        //   原版查 `InventoryManager` 真实库存/扣款 = Phase C 未做）。`ShopPriceRules.WalletKeyOf(枚举)` 决定查哪个键（gold/crystals/campaignPoints 同顶栏，黑石/票券沿用旧商店键）。
        //   ⇒ 行为保持：gold 2000 / gold 2200 买不起（>2000）；blackStones 300 / gachaTickets 1000 / gold ≤2000 买得起。

        /// <summary>这一件买得起吗（原版 `price.HasEnoughCurrency()` 的离线对位；`ShopPriceRules.CanAfford`）。
        /// <para>⚠️ **不扣钱**（用户 2026-09-17 边界②）：这里只判「够不够」，`ShopData.Buy` 照旧不动钱包。</para></summary>
        public static bool CanAfford(int pageIndex, int i)
        {
            var o = ShopData.Offers(pageIndex);
            if (o == null || i < 0 || i >= o.Length) return true;
            return ShopPriceRules.CanAfford(o[i].Price);
        }

        // ---- 两条新的拒绝支（与 `RefuseSoldOut` 同形：拒绝 + 出声，⛔ 不弹错误窗、⛔ 不谎报买到了）----

        /// <summary>`Buy` 的返回值哨兵：这一件**已拥有**（catalog 族不许再买）。
        /// ⚠️ 与 `ShopData.BuySoldOut` 分开 —— 这两档都**不进** `ShopData.Buy`（闸在 `Buy` 的第一句，
        /// 所以永远不会落到 `PurchaseSucceeded` 那一步）。</summary>
        public const string BuyOwned = "已拥有";
        /// <summary>`Buy` 的返回值哨兵：**买不起**（原版 `HasEnoughCurrency()` 假）。</summary>
        public const string BuyCannotAfford = "买不起";

        /// <summary>自检读口：「已拥有 ⇒ 不许再买」被拒了几次（catalog 族）。</summary>
        public static int OwnedRefusals { get; private set; }
        /// <summary>自检读口：最近一次「已拥有」拒绝的页 / 件下标（`-1` = 没发生过）。</summary>
        public static int LastOwnedPage = -1, LastOwnedIndex = -1;
        /// <summary>自检读口：「买不起」被拒了几次。</summary>
        public static int AffordRefusals { get; private set; }
        /// <summary>自检读口：最近一次「买不起」拒绝的页 / 件下标。</summary>
        public static int LastAffordPage = -1, LastAffordIndex = -1;
        /// <summary>自检读口：offer 族「已拥有 ⇒ Open ({n})」被点了多少次。</summary>
        public static int OwnedOpens { get; private set; }
        /// <summary>自检读口：最近一次 `Open ({n})` 的页 / 件下标。</summary>
        public static int LastOwnedOpenPage = -1, LastOwnedOpenIndex = -1;
        /// <summary>🆕 会话443（B2 A4）自检读口：「价格离线不可付（真钱/不可用）」被拒了几次（`RefusePriceNotPayable`）。</summary>
        public static int PriceRefusals { get; private set; }
        /// <summary>🆕 自检读口：最近一次「价格离线不可付」拒绝的页 / 件下标（`-1` = 没发生过）。</summary>
        public static int LastPriceRefusedPage = -1, LastPriceRefusedIndex = -1;

        /// <summary>自检收尾：把这六档读口清零（否则跨段污染，同 `ResetSoldOutForTest`；🆕 会话443 增 `PriceRefusals`）。</summary>
        public static void ResetOwnedAffordForTest()
        {
            OwnedRefusals = 0; LastOwnedPage = -1; LastOwnedIndex = -1;
            AffordRefusals = 0; LastAffordPage = -1; LastAffordIndex = -1;
            OwnedOpens = 0; LastOwnedOpenPage = -1; LastOwnedOpenIndex = -1;
            PriceRefusals = 0; LastPriceRefusedPage = -1; LastPriceRefusedIndex = -1;
        }

        /// <summary>🆕 会话443（B2 A4）：「价格离线不可付」拒绝支（真钱任何档 / `unavailable` / 未定义币种）。
        /// 原版这一档做在 `PriceDisplayButton.Interactable = false`（真钱无 IAP ⇒ `--` 且禁用）；我们另在数据层再挡一次
        /// （绕过按钮直调 `Buy` / `DoBuy` / 确认回调）⇒ 回 <see cref="ShopData.BuyRealMoney"/> 或 <see cref="ShopData.BuyPriceUnavailable"/>：
        /// **出声 + 计数；⛔ 不弹窗、⛔ 不开等待窗、⛔ 不动拥有数/限购、⛔ 不调用任何真实支付**。</summary>
        string RefusePriceNotPayable(int idx)
        {
            PriceRefusals++;
            LastPriceRefusedPage = _page; LastPriceRefusedIndex = idx;
            var offs = ShopData.Offers(_page);
            ShopPrice p = idx >= 0 && idx < offs.Length ? offs[idx].Price : default(ShopPrice);
            bool real = p.IsRealMoney;
            Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件**离线不可购**：币种 " + p.Currency + "（" + (int)p.Currency
                             + "）· 状态 " + p.Status + " · 价签 `" + ShopPriceRules.PlainText(p) + "` ⇒ **不买**"
                             + (real ? "（原版真钱靠 IAP 明细 + 真实支付；离线没有支付通道，⛔ 绝不发起真实支付"
                                     : "（原版 `unavailable`/无价 ⇒ `--`，不可点）")
                             + "（⛔ 不静默、⛔ 不弹窗、⛔ 不谎报买到了）");
            return real ? ShopData.BuyRealMoney : ShopData.BuyPriceUnavailable;
        }

        /// <summary>catalog 族「已拥有 ⇒ 不许再买」的拒绝支（原版这一格 `interactable = false`）。
        /// <para>⛔ 不弹错误窗（原版这一档没有 `OnPurchasedFailed`）；⛔ 不静默。</para></summary>
        string RefuseOwned(int idx)
        {
            OwnedRefusals++;
            LastOwnedPage = _page; LastOwnedIndex = idx;
            Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件**已拥有 "
                             + ShopData.OwnedOf(_page, idx) + " 份** ⇒ 价格区印 `Owned`、原版这一格 `interactable = false`"
                             + "（`CatalogItemContainer.cs:240-283`）⇒ **不买**（⛔ 不静默、⛔ 不弹错误窗、⛔ 不谎报买到了）");
            return BuyOwned;
        }

        /// <summary>「买不起」的拒绝支（原版 `!price.HasEnoughCurrency()` 那一档 = `interactable = false`）。</summary>
        string RefuseCannotAfford(int idx)
        {
            AffordRefusals++;
            LastAffordPage = _page; LastAffordIndex = idx;
            var offs = ShopData.Offers(_page);
            bool inRange = offs != null && idx >= 0 && idx < offs.Length;
            ShopPrice price = inRange ? offs[idx].Price : default(ShopPrice);
            int need = inRange ? price.Amount : -1;      // 🆕 会话443：直接读数值 `ShopPrice.Amount`（⛔ 不再从展示串解析）
            string key = inRange ? ShopPriceRules.WalletKeyOf(price.Currency) : null;
            int have = !string.IsNullOrEmpty(key) ? Wallet.Of(key) : 0;
            Debug.LogWarning("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件**买不起**（要 " + need + " " + price.Currency
                             + "，钱包[" + key + "] " + have + "）⇒ 原版这一格 `Selectable.interactable = false`"
                             + "（`CatalogItemContainer__Refresh.c:45-77`）⇒ **不买**（⛔ 不静默、⛔ 不谎报买到了）");
            return BuyCannotAfford;
        }

        /// <summary>offer 族「已拥有 ⇒ `Open ({n})`」那一档点了做什么。
        /// <para>判据：原版 `PriceDisplayButton.cs:91-101` 只把文案换成 `Open ({n})` 且 `Interactable = true`；
        /// 真正的动作在 `ShopOfferContainer.OnClick → OpenContainer`（从 offer 取 AssetGroup 0xc 的窗口）——
        /// 那一族我们没有，我们的等价物 = 卡包详情/开包入口 <see cref="OpenBoosterInfo"/>（与格上 `InfoHit` 同一入口）。</para></summary>
        string OpenOwnedOffer(int idx)
        {
            OwnedOpens++;
            LastOwnedOpenPage = _page; LastOwnedOpenIndex = idx;
            // 🆕 会话445（SHELL-SHOP-003）：真实已拥有容器 → 走 `OpenRealOwnedContainer`（原版 Open(n) 点开真实容器五槽开包），失败出声回失败哨兵；旧样例仍开详情窗。
            if (IsRealOfferPage)
            {
                bool ok = OpenRealOwnedContainer(idx);
                return ok ? "" : ShopData.BuyTradeNotWired;
            }
            Debug.Log("[Shop] 第 " + (_page + 1) + " 页第 " + (idx + 1) + " 件已拥有 "
                      + ShopData.OwnedOf(_page, idx) + " 份 ⇒ 原版印 `Open ({n})` 且强制可点，点了走 "
                      + "`ShopOfferContainer.OnClick → OpenContainer` ⇒ 我们开卡包详情/开包入口（`OpenBoosterInfo`）");
            OpenBoosterInfo(idx);
            return "";
        }

        // ============================================================ 🆕 2026-12-26（会话444 · B2 Phase B 第一片）：真实卡包货架的价钮 / 交易硬禁 / Open
        // ⚠️ 新成员集中在这里（本文件多处账按 `文件:行号` 钉着；新逻辑不改既有成员行号）。

        /// <summary>自检读口：真实卡包货架被离线拒绝了几次（交易未接线 + 已拥有 Open 亦未接线）。</summary>
        public static int TradeRefusals { get; private set; }
        /// <summary>自检读口：最近一次离线交易拒绝的页 / 件下标（`-1` = 没发生）。</summary>
        public static int LastTradeRefusedPage = -1, LastTradeRefusedIndex = -1;
        /// <summary>自检读口：真实「已拥有 → Open」实际发起开真实容器的次数。本轮恒 0（接线不安全，见下）；留读口供 Phase C 对照。</summary>
        public static int RealContainerOpens { get; private set; }
        /// <summary>自检读口：已拥有 Open 被拒的次数（⛔ 不扣库存、不开窗、不退 RollPack）。</summary>
        public static int RealOpenRefusals { get; private set; }
        /// <summary>自检收尾：把真实货架读口清零（跨段不污染）。</summary>
        public static void ResetTradeStateForTest() { TradeRefusals = 0; LastTradeRefusedPage = -1; LastTradeRefusedIndex = -1; RealContainerOpens = 0; RealOpenRefusals = 0; LegacyContainerOpens = 0; LegacyOpenRefusals = 0; LastLegacyOpenedId = null; }

        /// <summary>真实卡包货架「价钮」的唯一入口（`BoosterOfferCell` 的价钮 onClick 调它；自检也可直调模拟绕过按钮）。
        /// · 🆕 会话445：已拥有真实容器（`ShopData.OwnedOf > 0`＝真实 `BoosterInventory` 库存）⇒ 原版 `Open ({n})` → `OpenOwnedOffer → OpenRealOwnedContainer` 真开包；
        /// · 🆕 会话446（Phase C）：未拥有 ⇒ `Buy(idx)`：无带证据报价仍 `RefuseTradeNotWired`（生产恒此档）；有真报价且买得起 ⇒ `DoRealBuy → OfflineShopLedger` 真扣款/入库并刷新 `Open (n)`。</summary>
        public string ClickOfferPrice(int idx)
        {
            if (!IsRealOfferPage) return Buy(idx);
            if (ShopData.OwnedOf(_page, idx) > 0) return OpenOwnedOffer(idx);
            // 🆕 会话446（Phase C）：未拥有 → 走 `Buy` 的真实页分叉；无带证据报价仍 `RefuseTradeNotWired`（生产恒此档），有真报价才进真实交易。
            return Buy(idx);
        }

        /// <summary>🆕 会话445（SHELL-SHOP-003）：真实已拥有容器的 `Open ({n})` 开包路径。
        /// 前置：真实货架条 · 容器 id 非空 · 真实 `Inventories.Containers` 库存 >0；随后 `OpenBoosterPack(idx)` 以严格模式
        /// `ShowOwnedContainer` 只 Build 一次：`BoosterOpenOwned.TryTakeOwnedCards`（扣真实库存 1 + `BoosterTables.RollPackIds` 原版五槽）
        /// 成功才算开包，随即 `Setup()` 把价签刷新为 `Open (n−1)` 或 `--`（库存0）。失败 ⇒ 不扣/已回滚、关窗、出声计数 `RealOpenRefusals`，不回退自拟 RollPack。</summary>
        bool OpenRealOwnedContainer(int idx)
        {
            var offs = ShopData.Offers(_page);
            if (offs == null || idx < 0 || idx >= offs.Length || !offs[idx].IsRealContainerOffer) { RealOpenRefusals++; Debug.LogWarning("[Shop] 真实 Open 被拒：非法真实货架条下标 " + idx); return false; }
            string cid = offs[idx].ContainerId;
            int have = ShopData.OwnedOf(_page, idx);
            if (string.IsNullOrEmpty(cid) || have <= 0)
            {
                RealOpenRefusals++;
                Debug.LogWarning("[Shop] 真实容器 Open 被拒：报价 #" + idx + " 容器 id=`" + (cid ?? "<空>") + "` 真实库存=" + have + " ⇒ 不开窗、不扣库存、不谎报");
                return false;
            }
            int invBefore = BoosterOpenOwned.OwnedCount(cid);
            var w = OpenBoosterPack(idx);
            if (w == null || !w.OpenedFromRealContainer)
            {
                RealOpenRefusals++;
                Debug.LogWarning("[Shop] 真实容器 `" + cid + "` Open 失败：" + ((w != null ? w.OpenFailureReason : null) ?? "窗口未成功建出/严格开包未成功")
                                 + " ⇒ 现有库存 " + BoosterOpenOwned.OwnedCount(cid) + "（原 " + invBefore + "）· 已回滚/未扣、不生成自拟卡");
                LastBoosterPack = null;
                return false;
            }
            RealContainerOpens++;
            Debug.Log("[Shop] 真实容器 `" + cid + "` 已拥有 " + have + " 份 ⇒ 原版 Open：真实库存 " + invBefore + " → "
                      + BoosterOpenOwned.OwnedCount(cid) + "（扣 1），BoosterPackOpenWindow 严格五槽开出 "
                      + (w.Cards != null ? w.Cards.Length : 0) + " 张；随后刷新货架价签");
            Setup();   // 价签按新库存刷新：n>1 ⇒ `Open (n−1)`；n=0 ⇒ `--` + 灰硬禁
            return true;
        }

        /// <summary>真实货架离线交易未接线拒绝支（与真钱 `RefusePriceNotPayable` / 买不起 / 已拥有各档分开计数）。</summary>
        string RefuseTradeNotWired(int idx)
        {
            TradeRefusals++;
            LastTradeRefusedPage = _page; LastTradeRefusedIndex = idx;
            var offs = ShopData.Offers(_page);
            string nm = idx >= 0 && offs != null && idx < offs.Length ? offs[idx].Name : ("#" + idx);
            string cid = idx >= 0 && offs != null && idx < offs.Length ? offs[idx].ContainerId : null;
            int ownedN = idx >= 0 && offs != null && idx < offs.Length ? ShopData.OwnedOf(_page, idx) : 0;
            if (ownedN > 0)
            {
                // 🆕 会话445：正常情况下已拥有会走 OpenOwnedOffer；只有上层绕过正路时才会落到这里，仍安全拒绝。
                RealOpenRefusals++;
                Debug.LogWarning("[Shop] 真实卡包货架「" + nm + "」（容器 `" + (cid ?? "<无>") + "`）已拥有 " + ownedN + " 份 ⇒ 应走 Open ({n}) 开包，不进入购买/拒绝支（本次被直接调用 ⇒ 安全拒绝，不扣库存、不谎报）");
            }
            else
            {
                Debug.LogWarning("[Shop] 真实卡包货架「" + nm + "」（容器 `" + (cid ?? "<无>") + "`）**没有带证据的原版报价**："
                                 + "Phase C 离线交易引擎 `OfflineShopLedger` 已接通（真实钱包扣款→真实容器入库→回读/回滚），"
                                 + "但本容器原版 store 价格/币种本地查不到、没有价格真源 ⇒ 价格闸保持 `--` 硬禁：**不买**"
                                 + "（⛔ 不编价、不扣款、不入库、不扣假 Available、不弹等待窗、不谎报买到、不进 RollPack）");
            }
            return ShopData.BuyTradeNotWired;
        }

        // ============================================================ 🆕 会话446（Phase C · SHELL-SHOP-001）：真实容器价钮的购买分叉
        //   ⛔ 生产态（价格真源为空）走不到真实交易：`BuyRealContainer` 第一道就是 `OfflineBoosterPriceBook.HasTradablePrice`，恒 false → `RefuseTradeNotWired`。
        //   🔶 自己设计（非原版）：原版 `ShopOfferContainer` 点价钮 → `OnClick/TryPurchase` → `ShopStore.TryPurchase`（远端）；离线本地等价物 = `OfflineShopLedger.TryBuyBooster`（见该文件头）。
        //   等待框仍照既有 `DoBuy`：原版 `MenuShop/WaitingPopup`（0 钮、Esc 不可关）；离线交易同步 ⇒ 同帧开合；⛔ 不加假网络延迟（非本切片范围）。

        /// <summary>真实未拥有条目的购买前置闸（与原版 `PriceDisplayButton.Setup` 同序：可付 → 买得起）。</summary>
        string BuyRealContainer(int idx)
        {
            var offs = ShopData.Offers(_page);
            if (offs == null || idx < 0 || idx >= offs.Length || !offs[idx].IsRealContainerOffer) return RefuseTradeNotWired(idx);
            var o = offs[idx];
            if (string.IsNullOrEmpty(o.ContainerId) || !OfflineBoosterPriceBook.HasTradablePrice(o.ContainerId) || !ShopPriceRules.IsPurchasable(o.Price))
                return RefuseTradeNotWired(idx);
            if (!CanAfford(_page, idx)) return RefuseCannotAfford(idx);
            return DoBuy(idx);   // real page ⇒ DoRealBuy
        }

        /// <summary>🆕 会话446（Phase C）：真实页的 `DoBuy`。只有带证据可付报价才走到这里（否则 `RefuseTradeNotWired`）。
        /// 成功 = `ShopData.Buy → OfflineShopLedger` 真扣款 + 真入库 + 两份盘回读确认 ⇒ `Setup()` 刷成官方 `Open (n)`（⛔ 不自动开包/不发假卡）。</summary>
        string DoRealBuy(int idx)
        {
            var pre = ShopData.Offers(_page);
            if (pre == null || idx < 0 || idx >= pre.Length || !pre[idx].IsRealContainerOffer) return RefuseTradeNotWired(idx);
            var o = pre[idx];
            if (string.IsNullOrEmpty(o.ContainerId) || !OfflineBoosterPriceBook.HasTradablePrice(o.ContainerId) || !ShopPriceRules.IsPurchasable(o.Price))
                return RefuseTradeNotWired(idx);
            var wm = _win != null ? _win.Manager : null;
            LastWaitingPopup = null; LastWaitingPopupHadNoButton = false;
            if (wm != null)
            {
                LastWaitingPopup = wm.ShowMessagePopUp(WaitingPopupTerm, null, null, null, null, closeOnEsc: false);
                LastWaitingPopupHadNoButton = LastWaitingPopup != null && !LastWaitingPopup.PrimaryVisible;
            }
            string got = ShopData.Buy(_page, idx);
            if (wm != null) wm.HidePopUp(true);
            if (!ShopData.PurchaseSucceeded(got))
            {
                Debug.LogWarning("[Shop] 真实容器「" + o.ContainerId + "」购买失败：`" + got + "` ⇒ 未扣款/已回滚、未入库、不刷成 Open (n)、不谎报买到"
                                 + (OfflineShopLedger.LastOutcome.Reason != null ? "｜" + OfflineShopLedger.LastOutcome.Reason : ""));
                return got;
            }
            var oc = OfflineShopLedger.LastOutcome;
            // 🆕 会话451续（用户：可以装入复刻游戏内部的就放在游戏内部；购买/发卡本地离线模拟不联网）：
            //   生产自有离线店（`IsOfflineModStoreOffer`）对齐原版静态真值「买成功即开」：账本已扣金币→入真实库存1→立刻走已验证的
            //   `OpenRealOwnedContainer`（严格 ShowOwnedContainer：扣库存1→overlay 五槽/30 保底摇5张→发卡入库），成功后库存回0、货架价签回实际金币价；
            //   若开包窗因任何原因没开成：不谎报，库存仍1，回退到「打开 (1)」手动路径（`OpenRealOwnedContainer` 失败分支会出声/计数）。
            //   旧官方 11 容器夹具（PHC 合成价）保持两步入账（买后 Open(1)，不自动开）逐条不变。
            if (o.IsOfflineModStoreOffer)
            {
                bool autoOpened = false;
                try { autoOpened = OpenRealOwnedContainer(idx); }
                catch (System.Exception e) { Debug.LogWarning("[Shop] 买后自动开包异常：" + e.GetType().Name + "：" + e.Message + " ⇒ 库存已入库，保留手动「打开 (1)」路径"); }
                if (!autoOpened)
                {
                    Debug.LogWarning("[Shop] 「" + o.Name + "」已扣款并入库（钱包 " + oc.WalletBefore + " → " + oc.WalletAfter + "，库存 " + oc.OwnedBefore + " → " + oc.OwnedAfter
                                     + "），但买后自动开包未成功 ⇒ 保留真实库存 " + ShopData.OwnedOf(_page, idx) + "，货架刷成手动「打开(n)」可再点；不重复扣款");
                    Setup();
                }
                return got;
            }
            Debug.Log("[Shop] 真实容器购买成功：`" + o.ContainerId + "` · 扣 " + oc.PriceAmount + " " + oc.Currency + "（钱包 " + oc.WalletBefore + " → " + oc.WalletAfter
                      + "）· 真实容器库存 " + oc.OwnedBefore + " → " + oc.OwnedAfter + " · 已落盘；刷新货架为 `Open (" + oc.OwnedAfter + ")`（旧官方夹具：两步开包，玩家点 Open 走真五槽）");
            Setup();   // 价签从带价变为官方 Open (n)；重建同一页（含新库存）
            return got;
        }

        // ============================================================ B106_W79（2026-10-31）：宿主只读口
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂）。
        //
        // 🔴 **为什么要有它**：`OpenBoosterInfo` / `OpenBoosterPack` 的第一句都是
        //   `if (_win == null || _win.Manager == null) { 出声; return null; }` ⇒ **宿主没了**的页面上那颗
        //   `InfoHit` 是一颗「点了只会打一条警告」的命中区，而且它和活窗的同名命中区**同像素重叠**。
        //   自检原来读不到 `_win`（private）⇒ 判不了「这一页的宿主还活着吗」（`报告/B106_D5.md` §三·§六 ②③）。
        //
        // ⚠️ **`== null` 对【已销毁】的宿主同样成立**（Unity 的假 null）—— 这就是自检要的那一档：
        //   「宿主窗已销毁 / 从没 `SetHost` 过」两种情形在这里都是 `null`，**要区分得另记一个标志**
        //   （今天不需要：两种情形都该被那条卫生断言抓）。
        /// <summary>自检只读口：这一页挂在哪扇宿主窗上（= `SetHost` 灌进来的 `_win`；假 null = 已销毁或从没灌过）。</summary>
        public MainMenuSubmenuWindow OwnerWin { get { return _win; } }

        // ============================================================ B116_W4（2026-11-02 · 账 `B-320`）
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用，插一行整段下游就漂；现读账最深落点 = `:1524`）。

        /// <summary>`Counter` 的 uv —— **负高 = 上下翻**。
        /// <para>判据 = 原版 `Card Shop Tab.prefab` 的 `…/Catalog Item Shop Container/background/Counter` 上挂的 `UIFlippable`
        /// （`MonoBehaviour &114947810564538834`：`m_Horizontal: 0` · `m_Veritical: 1`；
        /// ⚠️ **字段名在 prefab 里就拼成 `m_Veritical`**，按 `m_Vertical` 搜会 0 命中）。
        /// `Daily Shop Tab.prefab` / `Item Shop Tab.prefab` 各一份、值相同（三份各 1 处 `UIFlippable`）。
        /// 这颗 `Counter` 的矩形（锚点 `y 0.14931637…0.21753846` 落在 `background` 477 高上）就是本文件的
        /// <see cref="CellCount"/>（= `372.23…404.78`，逐位对上），⇒ **节点早就建了**（`BuildCell`），
        /// `B-320` 缺的是**这一翻**（审计原文「我们商店页里没有 `Counter`」是**看漏了** `:688`）。</para>
        /// <para>机制：`ImageQuad.RebuildMesh` 的 uv 数组 = `{ (xMin,yMin), (xMax,yMin), (xMax,yMax), (xMin,yMax) }`，
        /// 顶点序 = 左下/右下/右上/左上 ⇒ `y = 1, height = -1` 时**左下顶点取图的上沿** = 上下翻。
        /// 工程里「负宽」镜像有 5 处先例（`CollectionWindow.cs:2453` 等），**负高零先例**
        /// ⇒ 由 `Editor/B116W4_Assert.cs` 的 A 段逐值钉住（含 `Rect(0,0,1,1)` 基线与灭自证）。</para>
        /// <para>⚠️ 生产落点（`BuildCell`）**不是**直接写这一句，而是「读回 `UvRect` 再把 v 那一段翻过来」——
        /// 因为 `MenuDraw.Rect` 会**先**按视口裁切算一份 uv（滚到底时那半格会被截），直接覆盖会把裁切丢掉
        /// （Counter 会画到视口外）。**没被裁时两者逐值相同**：`(0,0,1,1)` ⇒ `(0,1,1,-1)`。</para></summary>
        public static readonly Rect CounterFlipV = new Rect(0f, 1f, 1f, -1f);

        /// <summary>`Packs Scroll View/Scrollbar Horizontal` 的矩形。
        /// <para>原版实读（`Packs Tab.prefab` / `Generic Shop Tab.prefab` 同值，`RectTransform &224313026266067498`）：
        /// `m_AnchorMin (0,0)` · `m_AnchorMax (1,0)` · `m_AnchoredPosition (173.65668, 15.14)` ·
        /// `m_SizeDelta (-509.1857, 5.469)` · `m_Pivot (0,0)`；父 = `Packs Scroll View` **1589.30 × 1009.06**
        /// （= <see cref="FlexScrollView"/>）⇒ 宽 `1589.30 − 509.1857` = **1080.114**、高 **5.469**，
        /// 距父**下沿** 15.14 ⇒ 折成本文件这套「像素、y 向下」= `504.33, 1059.39 → 1584.44, 1064.86`。</para>
        /// <para>⚠️ 原版这颗 **`m_IsActive: 0`**；且 `Packs Scroll View` 的 `ScrollRect.m_HorizontalScrollbarVisibility = 1`（**AutoHide**）。
        /// 🆕 会话451 订正：旧注写「AutoHide ⇒ uGUI 无条件 SetActive(false) ⇒ 恒不显示」是**误读** —— 实读
        /// `Library/PackageCache/com.unity.ugui@…/Runtime/UGUI/UI/Core/ScrollRect.cs:1094-1110,1220-1240`：`hScrollingNeeded` 在运行时 =
        /// `m_ContentBounds.size.x > m_ViewBounds.size.x + 0.01`，`UpdateOneScrollbarVisibility` 非 Permanent 档 `SetActive(hScrollingNeeded)`。
        /// ⇒ 内容溢出的原版运行期**显示**本件；原版实拍 `_tmp_view/s450_orig_capture/01_orig_after_nav_shop.png` 底部金色/米白滑块可见。
        /// 生产增强包页（13 件，溢满）由 `SyncPackScrollbar` 激活并按 Offset/内容比摆滑块；**旧夹具页仍照旧建、关**（B116_W4/W15 原样）。</para></summary>
        public static readonly PxRect ScrollbarH = new PxRect(504.33f, 1059.39f, 1584.44f, 1064.86f);

        /// <summary>`Scrollbar Horizontal/Arrow Left 1`（`RT &224320256170494724`：锚点 `(0,0.5)` · `pos (3.8147E-06, 0)` ·
        /// `sizeDelta 36.57007×36.692` · `pivot (1,0.5)` ⇒ 右沿贴父左沿、竖向居中）。</summary>
        public static readonly PxRect ArrowLeft1 = new PxRect(467.76f, 1043.78f, 504.33f, 1080.47f);
        /// <summary>`Scrollbar Horizontal/Arrow Left 1 2`（`RT &224089843903986396`）—— 与上一颗**只差 `pos.x = 10`**。</summary>
        public static readonly PxRect ArrowLeft1B = new PxRect(477.76f, 1043.78f, 514.33f, 1080.47f);
        /// <summary>`Arrow Left 1*` 的 uv —— **负宽 = 水平镜像**（工程里已有 5 处先例）。
        /// 判据 = 两颗上各挂一份 `UIFlippable`：`m_Horizontal: 1` / `m_Veritical: 0`
        /// （`Packs Tab.prefab` 的 `&114217368724061974` / `&114060945828524476`）。</summary>
        public static readonly Rect ArrowFlipH = new Rect(1f, 0f, -1f, 1f);
        /// <summary>箭头底图（`Resources/Art/ui_menu/40k_general_bt_arrow.png`；原版 sprite `40k_general_bt_arrow`，
        /// `m_Type 0 (Simple)` · **`m_PreserveAspect: 0`** ⇒ 拉伸到框，⛔ 别开等比）。</summary>
        public const string ArrowSprite = "40k_general_bt_arrow";
        /// <summary>滚动条那一层：**低于**货架 `QGrid` 3022 —— 原版它排在 `Packs Scroll View` 的 `Viewport` **之前**（画在内容底下）。</summary>
        public const int QScrollbar = 3019;

        /// <summary>建 `Packs Scroll View/Scrollbar Horizontal`（原版 `Packs Tab` = 我们的第 5 页 Crates / `Generic Shop Tab`）。
        /// <para>⚠️ **件数已闭合**：`B116_W4`（`B-320`）建了壳 + 两颗 `Arrow Left 1`；`B116_W15`（`B-325`）补齐了
        /// `Sliding Area` / `Handle` / `Arrow Right 1` / `Arrow Right 2` ⇒ 与原版 `m_Children` **5 项逐位同序**。
        /// （原版这条账拆成两条的原因：`B-320` = `UIFlippable` 翻转机制，只覆盖**挂翻转的两颗左箭头**；
        /// 右箭头**没有** `UIFlippable`，是纯「节点没建」。）
        /// 🆕 **2026-11-02（`B116_W25` · `B-330`）多出第 6 颗 `Background`**：原版父件**自身**挂着一颗红底
        /// `Image`，而本工程的图像只能落在节点上 ⇒ 用子件表达它，并放在五颗原版子件**之后**（`index 5`）。
        /// ⛔ 前五颗的次序判据一个字没动（`Editor/B116W4_Assert.cs` 的 D-⓪/D-① 逐位比）。</para>
        /// <para>🔴 **旧夹具页建完 `SetActive(false)`**（沿用 `m_IsActive: 0` 出厂态）；🆕 会话451：生产增强包页（`ProductionPacksActive && IsRealOfferPage`）
        /// 按 uGUI AutoHide 运行时真值在内容溢出时显示，滑块由 `SyncPackScrollbar` 缩放/定位（透明整卡/箭头九宫格参数一字未动）。</para></summary>
        void BuildScrollbarHorizontal(Transform sv)
        {
            if (sv == null) return;
            var sb = MainMenuSubmenuWindow.Node(sv, "Scrollbar Horizontal", ScrollbarH);
            if (sb == null) return;
            // ⚠️ **建件顺序 = 原版 `m_Children` 序**（`RT &224313026266067498`）：
            //   `Sliding Area` → `Arrow Right 1` → `Arrow Right 2` → `Arrow Left 1` → `Arrow Left 1 2`。
            //   `B116_W4` 只建了后两颗；前三颗是 `B-325`（本批）补的。
            var sa = MainMenuSubmenuWindow.Node(sb, "Sliding Area", SlidingArea);
            if (sa != null) BuildHandle(sa);
            BuildArrowPlain(sb, "Arrow Right 1", ArrowRight1);
            BuildArrowPlain(sb, "Arrow Right 2", ArrowRight2);
            BuildArrowFlip(sb, "Arrow Left 1", ArrowLeft1);
            BuildArrowFlip(sb, "Arrow Left 1 2", ArrowLeft1B);
            BuildScrollbarBack(sb);   // 🆕 `B116_W25`（账 `B-330`）：原版挂在 `Scrollbar Horizontal` **自身**上的红底（五颗之后，见类尾）
            // 🆕 会话451：生产增强包页（ProductionPacksActive && IsRealOfferPage）显示；旧夹具/legacy 仍按旧口径建、关（B116_W4/W15 原样）。
            _packSbRoot = null; _packSbHandle = null; _packSbDragButtons.Clear(); _packSbDragging = false;
            if (IsRealOfferPage && ShopStorefrontManifest.ProductionPacksActive)
            {
                _packSbRoot = sb;
                _packSbHandle = sa != null ? sa.Find("Handle") : null;
                WirePackScrollbarDrag();
            }
            sb.gameObject.SetActive(_packSbRoot != null);
        }

        /// <summary>🆕 会话451续：给生产滑块九宫格子块挂可拖（原版 Scrollbar Handle 可拖；只影响生产增强包页）。失败只出声，静态展示/滚轮/拖内容仍可用。</summary>
        void WirePackScrollbarDrag()
        {
            _packSbDragButtons.Clear();
            if (_packSbHandle == null) return;
            try
            {
                var quads = _packSbHandle.GetComponentsInChildren<ImageQuad>(true);
                for (int i = 0; i < quads.Length; i++)
                {
                    var q = quads[i];
                    if (q == null) continue;
                    var wb = q.GetComponent<WindowButton>();
                    if (wb == null) wb = q.gameObject.AddComponent<WindowButton>();
                    wb.target = q;          // 原版 m_TargetGraphic = Handle 的 Image（九宫格九块各自为政、同色偏）
                    wb.tintOnHover = true;  // 与 MenuScroll.ScrollbarTint 同源（WindowButton 的 Highlight/Pressed 常量）
                    PointerLayer.RegisterDrag(wb, pos => PackScrollbarDrag(pos), pos => _packSbDragging = false);
                    _packSbDragButtons.Add(wb);
                }
                Vector2 c = new Vector2(SlidingArea.CX, SlidingArea.CY);
                float p0 = MenuDraw.PointerFramePxFromDesign(c, _packSbHandle).x;
                float p1 = MenuDraw.PointerFramePxFromDesign(new Vector2(c.x + 1f, c.y), _packSbHandle).x;
                float k = p1 - p0;
                _packSbPtrPerDesignX = Mathf.Abs(k) < 1e-4f ? 1f : k;
            }
            catch (System.Exception e) { Debug.LogWarning("[Shop] 生产横向滚动条拖拽登记异常（不影响显隐/滚轮/拖内容）：" + e.GetType().Name + "：" + e.Message); }
        }

        /// <summary>自检读口：生产九宫格滑块挂了几个可拖命中件（正常 9 = 九宫格 9 块；旧夹具页 0）。</summary>
        public int PackScrollbarDragPiecesForTest { get { return _packSbDragButtons.Count; } }

        /// <summary>滑块拖动（指针帧 px；与 MenuScroll.ScrollbarDragTo 同口径：起始归一化位置 + 横向位移/可走宽度）。</summary>
        void PackScrollbarDrag(Vector2 px)
        {
            if (_gridScroll == null || _gridScroll.MaxOffset <= 0f) return;
            float trackW = SlidingArea.W, showW = _packSbShowW;
            float travel = trackW - showW;
            if (travel <= 0.01f) return;
            if (!_packSbDragging) { _packSbDragging = true; _packSbDragStartPx = px.x; _packSbDragStartNorm = Mathf.Clamp01(_gridScroll.Offset / _gridScroll.MaxOffset); }
            float k = Mathf.Abs(_packSbPtrPerDesignX) < 1e-4f ? 1f : _packSbPtrPerDesignX;
            float dxDesign = (px.x - _packSbDragStartPx) / k;
            _gridScroll.SetOffset(Mathf.Clamp01(_packSbDragStartNorm + dxDesign / travel) * _gridScroll.MaxOffset);
        }

        /// <summary>🆕 会话451：生产增强包页的横向滚动条（原版 AutoHide 在溢出时显示；滑块占轨道 = 视口/内容，左沿随 Offset 线性移动）。
        /// 旧夹具页（_packSbRoot==null）逐像素不变。Handle 是九宫格根：按比例缩根 X 并移到目标中心（子块随根缩放）。</summary>
        void SyncPackScrollbar(float contentW, PxRect vp)
        {
            if (_packSbRoot == null) return;
            float maxOff = Mathf.Max(0f, contentW - vp.W);
            bool show = maxOff > 0.01f;
            if (_packSbRoot.gameObject.activeSelf != show) _packSbRoot.gameObject.SetActive(show);
            if (!show || _packSbHandle == null || _gridScroll == null) return;
            float ratio = Mathf.Clamp01(vp.W / Mathf.Max(1f, contentW));
            float trackW = SlidingArea.W;
            float showW = Mathf.Max(1f, trackW * ratio);
            _packSbShowW = showW;
            float norm = Mathf.Clamp01(_gridScroll.Offset / maxOff);
            float x1 = SlidingArea.x1 + norm * (trackW - showW);
            float cx = x1 + showW * 0.5f;
            // 根按原全宽建（子块坐标以根中心为基准）⇒ 先把根中心摆到目标滑块中心，再把根 X 缩放为 ratio；视觉宽 = 原宽×ratio = showW。
            MenuDraw.ApplyPxRect(_packSbHandle, _packSbHandle.parent,
                new PxRect(cx - trackW * 0.5f, SlidingArea.y1, cx + trackW * 0.5f, SlidingArea.y2));
            _packSbHandle.localScale = new Vector3(ratio, 1f, 1f);
        }

        /// <summary>一颗「原版挂了 `UIFlippable`（水平镜像）」的箭头静态件。</summary>
        void BuildArrowFlip(Transform parent, string nodeName, PxRect r)
        {
            var q = _win.Rect(parent, ArrowSprite, r, nodeName, QScrollbar, null, false);
            if (q == null)
            {
                Debug.LogWarning("[Shop] ★ `" + nodeName + "` 没画出来（`" + ArrowSprite + "` 取不到图？）—— 这是缺口，不是「被裁掉了」");
                return;
            }
            q.SetUvRect(ArrowFlipH);
        }

        // ============================================================ B116_W15（2026-11-02 · 账 `B-325`）
        // `Scrollbar Horizontal` 子树**剩下的三颗**（`Sliding Area` / `Handle` / `Arrow Right 1` / `Arrow Right 2`）。
        // 追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用；现读账最深落点 `:1524`，本段全在其后）。
        //
        // 🔴 判据（2026-11-02 本代理现读 `D:/2/tools/assetripper_out/ExportedProject/Assets/Packs Tab.prefab`
        //   —— 与 `Generic Shop Tab.prefab` **逐字节同构**，`diff` 只差 `m_Name` 与页脚本 `m_Script`，
        //   两族同 fileID / 同值；`RT &224313026266067498` 的 `m_Children` 有序 5 项）：
        //   · `Sliding Area`（`RT &224302127217294661` / GO `&1618682377417806`）：**只有 RectTransform、没有 Image**
        //     锚点 `(0,0.5)–(1,0.5)` · `pos (0.006164551, 0)` · `sizeDelta (0.2, 21.6125)` · `pivot (.5,.5)` · `m_IsActive: 1`
        //     ⇒ 横向拉伸父宽（1080.114 + 0.2 = **1080.314**）、高 **21.6125**、竖向居中。
        //   · `Handle`（`RT &224969106005120503`）：锚点 `(0,0)–(1,1)` · `pos (0,0)` · `sizeDelta (0,0)` · `pivot (.5,.5)`
        //     ⇒ **完全填满 `Sliding Area`**（同矩形）。`Image`：`m_Color (0.90588236, 0.83137256, 0.63529414, 1)`
        //     · `m_Sprite` guid `d185926faff3c9f46a8a4dc25a4ccabe` = **`GenericRoundedSquare`**（32×32 · `m_Border 9/9/9/9`）
        //     · `m_Type 1`（**Sliced**）· `m_PreserveAspect: 0`。
        //     🔴 **2026-11-02（`B116_W25` · `B-330`）就地订正**：本段原写「**这张图我们取不到**
        //     （`B109_资源可用性.tsv:52` = `PRESENT_NOT_LOADABLE`）⇒ 本批用同色纯色块」—— **已过期**。
        //     图已导入 `Resources/Art/ui_menu/`（`工具/import_original_art.py` 的 `MENU_IMAGES` 那一行），
        //     `BuildHandle` 现在走 **`_win.Nine`（border 9）**；本段第 1 行那颗红底也一起补上了（`BuildScrollbarBack`）。
        //     ⚠️ 仍然成立：**这一整棵在原版恒不显示**（`ScrollRect.m_HorizontalScrollbarVisibility = 1` = AutoHide
        //     ⇒ uGUI 无条件 `SetActive(false)`），所以它的价值是**节点级闭合 + 参数级吻合**，不是画面。
        //   · `Arrow Right 1`（`RT &224711914853252429`）：锚点 `(1,0.5)` · `pos (-0.00012207031, 0)` · `pivot (0,.5)`
        //     · `sizeDelta 36.570007 × 36.692` ⇒ 右沿贴父右沿、**向右伸出**（左沿 = 父右沿）。
        //   · `Arrow Right 2`（`RT &224875609422105747`）：只差 `pos.x = -9.400024`。
        //     两颗 `Image`：sprite guid `35e30868f503dba41a4ea45738aec243` = **`40k_general_bt_arrow`**（已有）
        //     · `m_Color (1,1,1,1)` · `m_Type 0`（Simple）· `m_PreserveAspect: 0` ⇒ 拉伸到框。
        //   🔴 **两颗右箭头没有 `UIFlippable`**（`Arrow Left 1*` 才有 H=1）⇒ **不翻 uv**，这也是
        //     `B-325` 与 `B-320`（翻转机制）不是同一条账的原因；⛔ 别顺手给它们加镜像。

        /// <summary>`Scrollbar Horizontal/Sliding Area` 的矩形 —— 横向拉伸父宽（+0.2）、高 21.6125、竖向居中。
        /// <para>算式：父 = <see cref="ScrollbarH"/>（`504.33,1059.39 → 1584.44,1064.86`，宽 1080.11 / 高 5.47 / 中心 `1044.385, 1062.125`）
        /// ⇒ 宽 `1080.11 + 0.2 = 1080.31` · 中心 x `1044.385 + 0.006164551 = 1044.3912`
        /// ⇒ `504.2362 … 1584.5462`；高 `21.6125` 竖向居中 ⇒ `1051.31875 … 1072.93125`。</para>
        /// <para>⚠️ 它**比父高 5.47 还高**（21.6125）—— 这是原版 prefab 的实读值，不是我们算错；⛔ 别「顺手夹到父框里」。</para></summary>
        public static readonly PxRect SlidingArea = new PxRect(504.24f, 1051.32f, 1584.55f, 1072.93f);

        /// <summary>`Scrollbar Horizontal/Sliding Area/Handle` 的矩形 —— 原版 `sizeDelta (0,0)` + 四向拉伸 ⇒ **与 `Sliding Area` 逐值相同**。
        /// <para>⛔ 别按「滑块应该短一点」去编一个宽度：原版 `sizeDelta = (0,0)`，`Scrollbar` 运行时才按 `m_Size` 调它。</para></summary>
        public static readonly PxRect HandleRect = new PxRect(504.24f, 1051.32f, 1584.55f, 1072.93f);

        /// <summary>`Handle` 的 `Image.m_Color`（prefab 实读 `0.90588236, 0.83137256, 0.63529414, 1` = 米白）。</summary>
        public static readonly Color HandleTint = new Color(0.90588236f, 0.83137256f, 0.63529414f, 1f);

        /// <summary>`Handle` 的原版底图名（`GenericRoundedSquare`，`m_Type 1` Sliced · `m_Border 9`）。
        /// <para>🔴 **2026-11-02（`B116_W25` · 账 `B-330`）就地订正**：原文写「**本工程取不到**（`PRESENT_NOT_LOADABLE`）
        /// ⇒ 今天画同色块」—— **已过期**。图已于本批导入 `Resources/Art/ui_menu/`（`工具/import_original_art.py`
        /// 的 `MENU_IMAGES`，源 `ui_extract/duplicateassetisolation_assets_all/Sprite/`），
        /// `B109_资源可用性.tsv:52` 那一行应随之翻面（该表由调度台维护，本代理不改账本）。
        /// ⛔ 别再按「取不到」给 `BuildHandle` 加纯色兜底。</para></summary>
        public const string HandleSprite = "GenericRoundedSquare";

        /// <summary>`GenericRoundedSquare` 的九宫格边界（**贴图 px**，原版 sprite JSON 现读 `m_Border (9,9,9,9)`）。
        /// <para>⚠️ 本工程的图像不走 Unity Sprite（`ArtBaker.ApplyImportSettings` 把 `Resources/Art` 下这批设成
        /// `textureType = Default`，我们自己按 UV 摆）⇒ **border 只能是代码常量**，别指望 `.meta` 里的 `spriteBorder`。</para>
        /// <para>两块用的 border **相同、画出来的角块不同**：`Handle` 的 `m_PixelsPerUnitMultiplier: 1` ⇒ 角块 9px；
        /// 红底那颗是 **2** ⇒ 角块 `9 ÷ 2` = 4.5px（走 `MenuDraw.Nine` 的 `borderOutPx`，⛔ 别把 4.5 写进 border）。</para></summary>
        public static readonly Vector4 HandleBorder = new Vector4(9f, 9f, 9f, 9f);

        /// <summary>`Scrollbar Horizontal` **自身**那颗红底（原版挂在父件上的 `Image`）的 `m_Color`
        /// —— prefab 实读 `0.5471698, 0.11594599, 0.080010675, 1`。</summary>
        public static readonly Color ScrollbarBackTint = new Color(0.5471698f, 0.11594599f, 0.080010675f, 1f);

        /// <summary>`Scrollbar Horizontal/Arrow Right 1` —— 右沿贴父右沿、向右伸出 `36.570007`。
        /// <para>`1584.44 + 0 = 左沿` · `+36.570007 = 1621.01`；y 与 `Arrow Left 1` 同（`1043.78 … 1080.47`）。</para></summary>
        public static readonly PxRect ArrowRight1 = new PxRect(1584.44f, 1043.78f, 1621.01f, 1080.47f);

        /// <summary>`Scrollbar Horizontal/Arrow Right 2` —— 只差 `pos.x = -9.400024` ⇒ 左沿 `1584.44 − 9.400024 = 1575.04`。</summary>
        public static readonly PxRect ArrowRight2 = new PxRect(1575.04f, 1043.78f, 1611.61f, 1080.47f);

        /// <summary>`Handle` 那一层：**低于**箭头（`QScrollbar` 3019）—— 原版 `Sliding Area` 是 `m_Children[0]`，画在箭头底下。
        /// <para>同队列（3019）时两张透明 quad 到相机距离相同 ⇒ 压盖次序不定；本层用 3018 把它钉死在下面
        /// （分层口径见 `CLAUDE.md` §三「分层要用渲染队列，不能用 z」）。`ShopTabPage` 里 3018 之前没人占。</para></summary>
        public const int QScrollbarBack = 3018;

        /// <summary>🆕 `B116_W25`（账 `B-330`）：`Scrollbar Horizontal` **自身红底**那一层（3017）。
        /// <para>次序 = 红底 3017 &lt; `Handle` 3018 &lt; 箭头 3019 —— 原版同理：父件自己的 `Image` 先画、子件后画。
        /// 3017 在本文件此前的分层里没人占（3018 是 `B116_W15` 给 `Handle` 占的）。</para></summary>
        public const int QScrollbarBg = 3017;

        /// <summary>建 `Sliding Area/Handle`（原版那颗米白滑块）。
        /// <para>🔴 **2026-11-02（`B116_W25` · 账 `B-330`）：改成真九宫格** —— `GenericRoundedSquare` 已导入
        /// `Resources/Art/ui_menu/`（`工具/import_original_art.py` 的 `MENU_IMAGES` 那一行；源 = 切片缓存
        /// `ui_extract/duplicateassetisolation_assets_all/Sprite/`，32×32 · `m_Border (9,9,9,9)`）。
        /// 原版 `Image`：`m_Type 1`(Sliced) · `m_PixelsPerUnitMultiplier: 1` ⇒ `borderOutPx` 不传 = 与 border 同值。
        /// ⛔ **别退回 `CardArt.Solid()` 同色块** —— 那会少掉四个 9px 圆角，`Editor/B116W4_Assert.cs` 的
        /// D·`Handle` 底图名那条会当场红（它先断 `Resources.Load` 非空、再断名字）。</para></summary>
        void BuildHandle(Transform parent)
        {
            var go = _win.Nine(parent, HandleSprite, HandleRect, HandleBorder, QScrollbarBack, HandleTint,
                               true, "Handle");
            if (go == null)
                Debug.LogWarning("[Shop] ★ `Sliding Area/Handle` 没画出来（底图 `" + HandleSprite + "` 取不到 ——"
                                 + " `Resources/Art/ui_menu/GenericRoundedSquare.png` 没导入？"
                                 + " 重导：`python 工具/import_original_art.py --apply --only GenericRoundedSquare`）");
        }

        /// <summary>一颗**没有 `UIFlippable`** 的箭头（原版 `Arrow Right 1` / `Arrow Right 2`）。
        /// ⚠️ 与 <see cref="BuildArrowFlip"/> 的唯一差别：**不调 `SetUvRect`**（不镜像）。
        /// ⛔ 别为了「两族看起来对称」给右箭头也套 `ArrowFlipH` —— 原版只给左箭头挂 `UIFlippable`。</summary>
        void BuildArrowPlain(Transform parent, string nodeName, PxRect r)
        {
            var q = _win.Rect(parent, ArrowSprite, r, nodeName, QScrollbar, null, false);
            if (q == null)
            {
                Debug.LogWarning("[Shop] ★ `" + nodeName + "` 没画出来（`" + ArrowSprite + "` 取不到图？）—— 这是缺口，不是「被裁掉了」");
                return;
            }
        }

        // ============================================================ B116_W25（2026-11-02 · 账 `B-330`）
        //  `GenericRoundedSquare` 导入 + `Scrollbar Horizontal` **自身**那颗红底。
        //  追加在**类尾**（⛔ 不插在成员之间 —— 本文件被账按 `文件:行号` 引用）。
        // 判据（`Packs Tab.prefab` 现读，与 `Generic Shop Tab.prefab` 同值）：GO `&1724804207875695` 上挂的
        //   `Image &114632457200066912` —— `m_Sprite` = `GenericRoundedSquare` · `m_Color (0.5471698, 0.11594599, 0.080010675, 1)`
        //   · `m_Type 1`(Sliced) · `m_PreserveAspect 0` · **`m_PixelsPerUnitMultiplier: 2`** ⇒ 角块 `9 ÷ 2` = **4.5px**。
        //  ⚠️ 原版这颗 Image 是**父件自己的组件**、不是子节点；本工程的图像只能落在节点上（`ImageQuad`）
        //   ⇒ 建一颗子件 `Background` 放在原版五颗子件**之后**（`index 5`）。⛔ 别挪到 `index 0`：
        //   `Editor/B116W4_Assert.cs` 的 D-⓪ 断的是「**前五颗**逐位同序」= 原版 `m_Children` 判据。
        //  ⚠️ 矩形 = `ScrollbarH`（父件自己的盒子 1080.11 × 5.47）；竖向 `4.5 + 4.5 = 9 > 5.47`
        //   ⇒ 角块按 uGUI `GetAdjustedBorders` **逐轴**压扁（`ImageQuad.CreateNineSlice` 已照抄这条）。

        /// <summary>🆕 `B116_W25`（账 `B-330`）：`Scrollbar Horizontal` **自身**那颗红底（原版 `Image &114632457200066912`）。</summary>
        void BuildScrollbarBack(Transform sb)
        {
            var go = _win.Nine(sb, HandleSprite, ScrollbarH, HandleBorder, QScrollbarBg, ScrollbarBackTint,
                               true, "Background", new Vector4(4.5f, 4.5f, 4.5f, 4.5f));
            if (go == null)
                Debug.LogWarning("[Shop] ★ `Scrollbar Horizontal` 的红底没画出来（底图 `" + HandleSprite + "` 取不到 ——"
                                 + " `Resources/Art/ui_menu/GenericRoundedSquare.png` 没导入？"
                                 + " 重导：`python 工具/import_original_art.py --apply --only GenericRoundedSquare`）");
        }

        // ============================================================ 🆕 会话453（N-05 · 🔶 自己设计，非原版）：旧版已购卡包入口（ShopLegacyInventoryEntry）的页面接线 + 只读诊断口
        //  🔴 2026-12-27 用户裁定：可见自设计入口已从生产撤除 —— `Setup()` 不再调用 `Attach`（生产恒不挂载）；以下只保留存档兼容数据路径与只读诊断口（读口在撤除后恒为「无入口」）。
        //   · 页面回调 `OpenLegacyOwnedContainer`：严格真实已拥有容器链（只走 BoosterOpenLedger，不碰钱包/报价/在售货架）—— 保留不动，但生产 UI 已无任何入口会调到它；
        //   · 自检/诊断读口（入口可见性、种类/总数、折叠条 WindowButton、各行 Open WindowButton、展开状态、打开/拒绝计数）。

        /// <summary>只读：本生产 Packs 页上的旧版已购卡包入口组件（2026-12-27 撤除后生产恒 null；旧口径零旧库存/非生产页也 null）。</summary>
        public ShopLegacyInventoryEntry LegacyInventoryEntryForTest { get { return ShopLegacyInventoryEntry.Find(_root); } }
        /// <summary>只读：旧版已购卡包入口此刻是否显示在屏上（2026-12-27 撤除后恒 false）。</summary>
        public bool LegacyInventoryEntryVisible { get { var e = LegacyInventoryEntryForTest; return e != null && e.gameObject.activeInHierarchy; } }
        /// <summary>只读：入口面板当前是否展开。</summary>
        public bool LegacyInventoryExpanded { get { var e = LegacyInventoryEntryForTest; return e != null && e.Expanded; } }
        /// <summary>只读：即时读 7 个旧变体里有库存的种类数（不看缓存）。</summary>
        public int LegacyInventoryOwnedKinds { get { return ShopLegacyInventoryEntry.OwnedLegacyKindCount(); } }
        /// <summary>只读：即时读 7 个旧变体的库存总包数（不看缓存）。</summary>
        public int LegacyInventoryOwnedTotal { get { return ShopLegacyInventoryEntry.TotalLegacyOwned(); } }
        /// <summary>自检读口：折叠条命中件（没显示 ⇒ null）。</summary>
        public WindowButton LegacyInventoryToggleButtonForTest { get { var e = LegacyInventoryEntryForTest; return e != null ? e.ToggleButtonForTest : null; } }
        /// <summary>自检读口：展开后某旧变体那一行的打开命中件（折叠/无库存/非旧 id ⇒ null）。</summary>
        public WindowButton LegacyInventoryOpenButtonForTest(string containerId) { var e = LegacyInventoryEntryForTest; return e != null ? e.OpenButtonForTest(containerId) : null; }

        /// <summary>只读：本页经旧版已购入口成功开出的包数。</summary>
        public static int LegacyContainerOpens { get; private set; }
        /// <summary>只读：旧版已购入口开包被拒次数（无库存/表缺/落盘失败等；账本不扣或已回滚）。</summary>
        public static int LegacyOpenRefusals { get; private set; }
        /// <summary>只读：最近一次成功经本入口开出的旧官方容器 id。</summary>
        public static string LastLegacyOpenedId { get; private set; }

        /// <summary>🆕 会话453（N-05 · 🔶 自己设计，非原版）：旧版已购容器（旧 7 变体之一）的「打开」入口。⛔ 2026-12-27 起可见入口已撤除、生产无调用方：只作存档兼容数据路径保留（旧库存不删/不清零/不改写/不迁移）。
        /// <para>与官方已拥有 `OpenRealOwnedContainer` 同一条严格链：`BoosterPackOpenWindow.ShowOwnedLegacyContainer(offer, seed)` →
        /// `BoosterOpenOwned.TryTakeOwnedCards` → `BoosterOpenLedger.TryOpenRealContainer`（扣旧 id 库存 1 并落盘回读 → 官方 `booster_tables.json` 原容器五槽摇卡 → 发卡入库 → 保底计数）。</para>
        /// <para>⛔ 不扣金币/不碰钱包/不走 OfflineShopLedger/不生成新可售条目；失败 ⇒ 关窗、不谎报、旧库存不扣或已回滚；成功 ⇒ `Setup()` 重画商店（撤除后不再有可见入口）。</para></summary>
        public bool OpenLegacyOwnedContainer(string containerId)
        {
            int ordinal = ShopLegacyInventoryEntry.OrdinalOf(containerId);
            if (ordinal < 0)
            {
                LegacyOpenRefusals++;
                Debug.LogWarning("[Shop][LegacyInventory] 旧版入口拒绝：`" + (containerId ?? "<空>") + "` 不在旧 7 变体清单里 ⇒ 不开窗、不扣库存");
                return false;
            }
            if (_win == null || _win.Manager == null)
            {
                LegacyOpenRefusals++;
                Debug.LogWarning("[Shop][LegacyInventory] 旧版入口拒绝：`" + containerId + "` 没有 WindowsManager ⇒ 开不了开包窗（库存原样保留）");
                return false;
            }
            if (_page != ShopData.RealPacksPage || !IsRealOfferPage || !ShopStorefrontManifest.ProductionPacksActive)
            {
                LegacyOpenRefusals++;
                Debug.LogWarning("[Shop][LegacyInventory] 旧版入口拒绝：当前不是生产增强包页（page=" + _page + " · realOffer=" + IsRealOfferPage + " · production=" + ShopStorefrontManifest.ProductionPacksActive + "）⇒ 不开窗、不扣库存");
                return false;
            }
            int have = BoosterOpenOwned.OwnedCount(containerId);
            ShopOffer offer = default(ShopOffer);
            bool hasOffer = false;
            try { hasOffer = ShopLegacyInventoryEntry.TryGetOffer(containerId, out offer); }
            catch (System.Exception e) { hasOffer = false; Debug.LogWarning("[Shop][LegacyInventory] 读旧官方容器条异常：" + e.GetType().Name + "：" + e.Message); }
            // 🆕 会话469（N-05 残留）：旧官方传奇变体行原版 cardArmy=0 ⇒ 开包窗 Army 落 null（CardBack(null)/SDF null/通用 Standard 卡包/armyText 所有军队）。
            //   喂给开包窗前用副本补齐派生阵营（五槽 DropTableItem.army 一致值；证据见 ShopLegacyInventoryEntry.ResolveOpenOffer）。库存/账本/发卡不动。
            if (hasOffer) offer = ShopLegacyInventoryEntry.ResolveOpenOffer(offer);
            if (have <= 0 || !hasOffer || !offer.IsRealContainerOffer || !string.Equals(offer.ContainerId, containerId, System.StringComparison.Ordinal))
            {
                LegacyOpenRefusals++;
                Debug.LogWarning("[Shop][LegacyInventory] 旧版容器 Open 被拒：`" + containerId + "` 真实旧库存=" + have + " · 官方容器条=" + (hasOffer ? "有" : "缺（booster_tables.json / BoosterOfferShelf 取不到）") + " ⇒ 不开窗、不扣库存、不谎报");
                return false;
            }
            int seed = ShopLegacyInventoryEntry.SeedForOrdinal(ordinal);
            BoosterPackOpenWindow w = null;
            bool ok = false;
            string why = null;
            try
            {
                w = BoosterPackOpenWindow.Create(_win.Manager);
                _win.Manager.OpenWindow(w);
                ok = w.ShowOwnedLegacyContainer(offer, seed);
                if (!ok) why = w.OpenFailureReason;
            }
            catch (System.Exception e)
            {
                why = e.GetType().Name + "：" + e.Message;
                ok = false;
            }
            if (w == null || !ok)
            {
                LegacyOpenRefusals++;
                LastBoosterPack = null;
                Debug.LogWarning("[Shop][LegacyInventory] 旧版容器 `" + containerId + "` 严格 Open 失败：" + (why ?? "窗口未成功建出/严格开包未成功")
                                 + " ⇒ 关窗、不伪装成功；现有旧库存 " + BoosterOpenOwned.OwnedCount(containerId) + "（原 " + have + "）· 不扣或已回滚、不生成自拟卡");
                try { if (w != null) w.Close(); } catch (System.Exception) { }
                return false;
            }
            LegacyContainerOpens++;
            LastLegacyOpenedId = containerId;
            LastBoosterPack = w;
            Debug.Log("[Shop][LegacyInventory] 🔶 旧版已购容器 `" + containerId + "` 已拥有 " + have + " 份 ⇒ 既有严格真实容器 Open：旧库存 " + have + " → "
                      + BoosterOpenOwned.OwnedCount(containerId) + "（扣 1）；BoosterPackOpenWindow 用官方 booster_tables 原容器五槽开出 "
                      + (w.Cards != null ? w.Cards.Length : 0) + " 张（seed=" + seed + "，不扣金币/不联网）；随后重画商店，入口按最新库存显示/归零隐藏");
            Setup();   // 整页重建：旧版已购区按最新数量重画；全部开完 ⇒ Attach 不再建任何节点
            return true;
        }
    }
}
