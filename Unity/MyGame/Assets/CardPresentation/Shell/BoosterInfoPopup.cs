// BoosterInfoPopup.cs — §三 第 29 条 A6：商店的「Booster Info Popup」（卡包详情窗）
//
// ============================ 出处（唯一正本） ============================
// **几何**：`资料/阶段二_商店_原版规格.md` **§五·二 / §五·二·一**（19 行逐节点几何表）。
//   复现命令：`python 工具/menu_dump.py bundle_menus_assets_all "Booster Info Popup" --depth 7`
//             （绝对矩形 1920×1080 · 左上原点 · y 向下）
// **窗口字段**：MB `assets_full/bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_7872967592023106223.json`
//   —— 原样抄进 `Create()`：`type = 1 (Popup)` · `windowsPlacement = 10 (World)` · `closeOnESC = 1` ·
//   `updateNavPanel = 0` · `extraScaleSmallScreen = 1.2`。
//   该 MB 的绑定字段（**这扇窗的数据入口，全部是运行期赋的**）：
//     `nameText` / `categoryText` / `descriptionText` / `createCounterSlider`(+`createCounterSliderText`) /
//     `foreground` / `background` / `priceDisplayButton` / `closeButton` / `backgroundCloseButton`。
//
// ---- 🔴 入口：**是我们定的，不是复刻**（原版那条链我们没有）----
//   原版开它的是 `ShopOfferContainer.OnClick → OpenContainer`（从 offer 取 AssetGroup 0xc 的窗口 → `OpenWindow`；
//   `阶段二_商店_原版规格.md` §四「点商品」那行 + §五·二 末尾那条 2026-10-03 查实）。
//   而**我们用的那族格子** `CatalogItemContainer.OnInitialize` **只画抽屉、不开窗** ⇒
//   **我们把入口定成「点商店格里那张商品主图」**，而且**只在 `Type == "Booster Pack"` 的格子上接**
//   （这扇窗的内容是卡包保底进度，非卡包商品套不上）。
//   口径同「战斗入口四扇窗」：**入口由我们定、在这里如实标**。
//
// ---- 🔴 我们挑的 / 缺口（逐条出声，红线：不许静默失败）----
//   · **`Artwork/background` 与 `foreground` 两处原版 `m_Sprite` 都是空**（运行期赋卡包图）
//     ⇒ 我们把商品主图放 `background`（它挂着 `BlinkGraphic` = 会闪的那张），
//       `foreground` **只建节点、不画**（哪一张该放前景层，判据不足 —— 留白不猜）。
//     🆕 **2026-10-12（A315）：那颗 `BlinkGraphic` 接上了** —— 此前它一直被画成**静止**的。
//       公共件 = `Shell/BlinkGraphic.cs`（A315 从 `Shell/RewardWindow.cs` 的私有实现抬出来的）；
//       本窗的接线在 `BindBlink`，时钟由 `Tick(dt)` 推（`Update` = 帧循环那条路，自检直调 `Tick`）。
//       判据 = V8 §A315 的 36 实例普查：第 4 个的父链正是 `Booster Info Popup / window / Artwork / background`，
//       `graphic` = 宿主自己身上那颗 `Image`，参数 36/36 = `(1.0, 0.5)`。
//   · 🆕 会话447：**真实容器货架条**（`o.IsRealContainerOffer`）按原版 `BoosterInfoPopup.ToFocus/Open` 逐参：
//     `Title` = 派生显示名（官方词条）、`Category` = 官方类型词 `MenuShop/ShopItemType/BoosterPack`、`Descripton` = 官方 `Item_Description/BoosterPackExplanation*`（按家族映射，经 `DescFor`）、
//     `Artwork/background` = `o.BackgroundArt`（官方族底图模拟映射，挂 BlinkGraphic）、`Artwork/foreground` = `o.Art`（卡包立绘，preserveAspect）、
//     价格 = `ShopPriceRules.Text(o.Price)`（无价 `--`、无图标、在 `Price Display` HLG 框内居中，硬禁）、
//     `counter` = 原版运行时 `CratesSinceLastLegendary + "/30"`（`PlayerDataManager.crateCounters`；离线无该记录 ⇒ 原版 null 档 `0/30`、比例 0、填充宽 0）。
//     仍为派生/近似处：Title/Description 来自官方同族词条而非远程 offer 标签；WebShop Button 保留原版 prefab 外观但离线只出声；`foreground`/`Highlight` 辉光动画未做。
//   · 旧自编 fixture 条（非真实货架）保留历史行为：`Category` 按稀有度拼、`Descripton` = prefab 出厂原文（点名 Sautekh 的占位，原版运行期会被 item 文案覆盖）、
//     保底条出厂占位 `100/200`。
//   · **`WebShop Button`** 原版是外部 WebShop（真钱）⇒ 我们**只出声、不跳转**（用户边界②：不做真实经济）。
//   · **`Highlight`**（`OctagonUI_Filled_Fade_SDF` + `UIBorderGlow`：`animDelay/animTime/playOnEnable`）
//     —— 我们**静态画**；那套辉光动画**没做**（出声）。
//   · **`Tooltip`**（`40k_generic_bt_info`，原版挂 `EverguildTooltipTrigger`）—— ✅ **2026-10-03（A12-P1）已接线**：
//     悬停进全工程的 `Tooltip` 层（`Core/Tooltip.cs`）、离开收；触发器的参数**逐字段照原文**（见 `BuildTooltipHit`）。
//     🔴 **正文是 I2 词条 `MenuShop/BoosterInfo/LegendaryTooltip`**（触发器实测 `text` + `localize = 1`）。
//     🔴 **2026-10-19（`W57`·TOOL-6 就地订正，铁律 5）**：本行原文写「词条表在远端 CCD、本地一个 value 都没有
//        ⇒ 正文留空、不自己编」——**已过期**：该键已在 `Core/Loc.cs` 的 `Table` 里（中英两列都有值）
//        ⇒ 现在**直接取官方词条**（`Loc.T`，见 `TipBody`；与 `ForgeTab.HelpTipBody` 同一条做法）。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `BoosterInfoPopup`（商店格的「卡包详情」窗）。入口见文件头 —— **我们定的**。</summary>
    public class BoosterInfoPopup : GameWindow
    {
        // 队列档：**在商店页（3020–3030）之上、tooltip（3199–3201）之下** ——
        // 🔴 3065–3099 是全工程的一段空档（`CampaignTab` 到 3064、练习窗从 3100 起），
        //    放这里才能让**窗里那个 `Tooltip` 图标**的 tooltip 还看得见（tooltip 队列是常量 3199+）。
        public const int QBase = 3070;
        // ⚠️ `public`（2026-10-04 A47 接线批）：自检宿主要拿 `QShade`/`QHit` 核「压暗命中区档 = 压暗层那一档
        //    且严格 < 本窗内容命中区最低档」这条不变量（`MenuDraw.ShadeRuleOk`）。
        // 🔴 **2026-10-08（A220）收窄**：脚本逐常量扫全工程 `.cs` 的**外部代码引用**（限定名
        //    `BoosterInfoPopup.<档>`，已剔注释）—— `QShade` **1 处** · `QHit` **2 处**
        //    （都在 `Editor/ShopScene.cs`「卡包详情窗」那一段：`MenuDraw.CheckShadeRule` 一条 +
        //    `CheckAbsorbRule` 一条；`QShade` 只出现在后者）⇒ 这两个留 `public`；
        //    同批一起放宽的另外 8 个 **外部 0 处** ⇒ 回 `const`（只有本类自用）。
        //    整段理由见 `Shell/BoosterPackOpenWindow.cs` 里那段常量收窄的理由注。
        //    ⚠️ **`QBase` 不在本次收窄范围**（自建窗起就是 `public`，本批没放宽它）。
        public const int QShade = QBase;       // 3070 压暗整屏（`Menu Dark Background`）
        public const int QHit = QBase + 9;     // 3079 窗内命中区（关闭钮 + 价签 + `WebShop` + `Tooltip`）
        const int QBg = QBase + 1;             // 3071 窗底九宫（`UI_Deck_Information_Back`）
        const int QClose = QBase + 2;          // 3072 关闭钮（底 / `Background` / 图标）
        const int QArt = QBase + 3;            // 3073 卡包立绘（`Image`）
        const int QText = QBase + 4;           // 3074 文字（`Title` / `Category` / `Descripton` / `CrateCounter`）
        const int QBar = QBase + 5;            // 3075 保证进度条（bg / fill / end / outline）+ `Tooltip` 图标
        const int QBarText = QBase + 6;        // 3076 条上那个计数（`counter`）
        const int QBtn = QBase + 7;            // 3077 两颗钮（价签 / `WebShop`）的底与图标
        const int QBtnText = QBase + 8;        // 3078 钮上的字（`Button Text`）

        /// <summary>「点窗外关窗」那个命中区（`Menu Dark Background/CloseHit`）的档。
        ///
        /// 🔴 **判据 = `CLAUDE.md` §三「分层要用渲染队列，不能用 z」**：`ImageQuad.Create` 造出来的 quad
        /// **世界 z 恒为 0**（`LayoutSpace.ToWorld` 就给 0）⇒ 两条命中区**同队列**时，
        /// `PointerLayer.HitButton` 那句「同队列再比 z」就**退化成 `FindObjectsByType` 的枚举顺序** ⇒
        /// 谁吃到命中**不可控**。要唯一，只能靠**队列分档**。
        ///
        /// 🔴 **2026-10-03 实测（原先这里写的是 `QHit`，与窗内四个命中区同档）**：压暗层把
        /// `Tooltip` 图标、`Price Display`（**价签**）、`WebShop Button` 三个命中区**全抢走了**
        /// （`_tmp_view/shop.log:11896` 实得 `CloseHit`）—— 那两颗钮**点不动、点下去只会关窗**
        /// （关闭钮被抢看不出差别，因为两边的动作都是 `Close()`）。唯一性靠的就是这条分档。
        ///
        /// ⇒ 压暗层的命中区要**严格低于窗内所有命中区**（`QHit`），
        /// 同时**高于它下面那一层**（商店页命中区最高 `ShopWindow.QCellInfoHit = 3031` ⇒
        /// 点窗外仍然关窗、不会穿透到商品格上）。
        /// 同族既有做法（都把背景命中区压在自家内容命中区**之下**，只这一扇原来写错）——
        /// `BattleLogPopup` / `LeaderboardWindow` / `DuelPopupWindow` 用 `QPanel`（= 压暗层自己那一档）、
        /// `DeckSelectionPopup` 用 `QDs`、`ImportDeckPopup` 用 `QImp`、`PlayerProfileWindow` 用 `QShade`、
        /// `BoosterPackOpenWindow` 用 `QShade`（= 它自己 `QBase` 那一档；那儿写明「仍**严格低于** `QCard` ⇒ 卡照样能点」）。
        /// 🔴 **2026-10-11 就地订正（W-A · A318 · 铁律 5）**：上面这一串原来带的是 **2026-10-04 之前**的值与行号 ——
        ///   原写「`BattleLogPopup:105` / `LeaderboardWindow:305` / `DuelPopupWindow:117` 用 `QPanel`、
        ///   `DeckSelectionPopup:294` / `ImportDeckPopup:99` 用 `QDsHit−1` / `QImpHit−1`、
        ///   `PlayerProfileWindow:245` 用 `QShade+1`、`BoosterPackOpenWindow:95` 用 `QBase−1`」。
        ///   **四处值已过期**，全是**同一天（2026-10-04 · A47 / A25⑥）那一批**订掉的（判据 = 各自文件里那段「订正档号」注释）：
        ///   `QDsHit−1`（当时 = **3127**；🔴 **2026-10-17（N14）现读：`QDsHit` 已随 `A1529①` 顺延到 3129
        ///   ⇒ 这个表达式今天是 3128，= `QDsText`**）→ **`QDs`**(3125) · `QImpHit−1`(3132) → **`QImp`**(3130) ·
        ///   `QShade+1`(3151) → **`QShade`**(3150) · `QBase−1`(3169，`QCloseSurface` **那个号已删**) → **`QShade`**(3170)。
        ///   ⚠️ **七个行号也全漂了** ⇒ 这一段改**按符号认**（⛔ 别把行号抄回来；全仓「行号已漂」是另一件账 **A338** 在治）。
        /// ✅ **2026-10-04 订正：公共件已经做了** —— `MenuDraw.ShadeHit`（`Shell/MenuDraw.cs`，本批时在 `:1068`，
        /// 内部就是 `MenuDraw.Hit(..., qShade, ...)`，并带一条「`qShade >= qContentMin` 就当场告警」的
        /// 不变量），自检模板 = `MenuDraw.CheckShadeRule(CheckTrue, …, darkHit, darkVisual, qContentMin)`
        /// （⚠️ **2026-10-08（A221③）签名订正**：这里原写 `MenuDraw.ShadeRuleOk(…)` —— 那个 `(darkHit, qShade, qContentMin, out why)`
        /// 的旧签名第二参已由**调用方传的常量** `qShade` 换成**视觉压暗层** `darkVisual`，A77⑬③）。
        /// 本件这一处**编码本来就与之一致**
        /// （`QShadeHit = QShade`），接线改走 `ShadeHit` 归后面那批 —— ⛔ 别再说「没有公共件」。</summary>
        const int QShadeHit = QShade;

        // ============================================================ 真值（§五·二·一 那张表）

        static readonly PxRect DarkR = new PxRect(-1327.30f, -746.18f, 3247.30f, 1826.18f);
        static readonly Color DarkTint = new Color(0f, 0f, 0f, 0.7725490f);   // `Menu Dark Background` 的色

        static readonly PxRect BgR = new PxRect(395.72f, 178.35f, 1547.28f, 895.80f);
        static readonly Vector4 BgBorder = new Vector4(42f, 363f, 655f, 81f);   // 九宫 42,363,655,81

        static readonly PxRect CloseR = new PxRect(1487.06f, 159.83f, 1561.45f, 235.44f);
        /// <summary>`Generic Close Button Orange` 的**两个子件**（底图/图标）同矩形、都 `preserveAspect`。</summary>
        static readonly PxRect CloseArtR = new PxRect(1495.20f, 167.80f, 1552.06f, 225.94f);
        /// <summary>🔴 **2026-10-18（A1053）**：那两颗子件**自己的** `m_RaycastPadding`（原版实读 `(-20)⁴`；
        /// 分量序 L,B,R,T · **负 = 外扩**）⇒ 关窗钮**命中区** = `CloseArtR` 外扩 20 = **96.86 × 98.13**
        /// （⛔ 不是根矩形 `CloseR` 的 74.39×75.61）。算式只走 `MenuDraw.PaddedRect`。
        /// 口径/判据 → `资料/普查产出_第四会话/普查_全仓命中区与关闭键族.md` §〇-1。</summary>
        static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);

        /// <summary>`Artwork`（左半边整块）。`background` 比它内缩 10px、`foreground` 只在上边内缩 10px。</summary>
        static readonly PxRect ArtBgR = new PxRect(405.72f, 198.35f, 950.00f, 841.65f);
        static readonly PxRect ArtFgR = new PxRect(395.72f, 198.35f, 960.00f, 851.65f);

        static readonly PxRect TitleR = new PxRect(976.00f, 260.58f, 1492.72f, 312.58f);
        static readonly PxRect CategoryR = new PxRect(976.00f, 307.92f, 1492.72f, 352.92f);
        static readonly PxRect DescR = new PxRect(976.00f, 356.54f, 1476.00f, 611.24f);
        static readonly PxRect CrateCounterR = new PxRect(976.00f, 619.67f, 1461.28f, 664.67f);

        // 保底进度条：`Slider`(1004.4,664.6→1411.0,714.6) 下四件 + `counter` + `Tooltip`
        static readonly PxRect SliderBgR = new PxRect(1004.40f, 674.60f, 1411.00f, 704.60f);
        static readonly PxRect SliderFillAreaR = new PxRect(1004.40f, 677.40f, 1411.00f, 701.90f);
        static readonly PxRect SliderCounterR = new PxRect(1085.70f, 679.58f, 1329.66f, 704.58f);
        static readonly PxRect TooltipR = new PxRect(1411.00f, 667.18f, 1455.88f, 712.09f);
        static readonly Color BarBgTint = new Color(0.708f, 0.468f, 0.35f, 1f);     // `40k_campaign_bar_bg` 的色
        static readonly Color BarOutlineTint = new Color(1f, 0.626f, 0f, 1f);       // `40k_campaign_bar_outline` 的色
        static readonly Color BarFillTint = new Color(1f, 0.509f, 0f, 1f);          // `40k_campaign_bar_fill` 的色
        static readonly Vector4 BarBgBorder = new Vector4(20f, 0f, 20f, 0f);
        static readonly Vector4 BarFillBorder = new Vector4(10f, 0f, 10f, 0f);

        // 底部两个钮（`Purchase buttons` 是 HLG spacing 15 ⇒ 下面两个矩形是**布局跑完的实测值**）
        static readonly PxRect PriceR = new PxRect(963.50f, 716.30f, 1195.67f, 787.30f);
        /// <summary>🆕 会话447：原版 `Booster Info Popup …/Generic UI Button/Price Display` 的 HLG 实测框（dump 972.3,730.6→1185.1,774.1 · ARF 宽控高 4.8848 · align MiddleCenter · spacing0）。
        /// 真实容器条对齐原版：文本/图标按 HLG 在框内居中（icon 关掉时纯文本居中），不再沿用旧 fixture 的 Right。</summary>
        static readonly PxRect PopUpPriceDisplayR = new PxRect(972.30f, 730.60f, 1185.10f, 774.10f);
        static readonly PxRect WebShopR = new PxRect(1210.70f, 725.90f, 1451.94f, 777.75f);
        static readonly PxRect WebGlowR = new PxRect(1173.70f, 687.30f, 1488.93f, 816.40f);
        static readonly PxRect WebIconR = new PxRect(1239.34f, 725.90f, 1291.22f, 777.75f);
        /// <summary>🔴 **2026-10-07（A77⑫④）就地重算**：旧值 `1291.22 → 1423.22`（= `WebIconR` 的右沿起算）**左右两端都偏**。
        /// 重算命令（现读）= `python 工具/menu_dump.py bundle_menus_assets_all "Booster Info Popup" --depth 16 --md`
        /// ⇒ `WebShop Button > Button Text` = **1296.42,725.86→1428.42,777.74**（宽 132.00 不变）。
        /// **为什么变了**：`WebShop Button` 是 `HorizontalLayoutGroup`（`scaleW=1`）而前一件 `Icon` 的
        /// `m_LocalScale = 1.2`（dump 那行标着 `×1.2 → 视觉 62.26×62.26`）⇒ 推进量 = `51.88 × 1.2 = 62.256`
        /// （不是 `51.88`），而**组内居中**的起始偏移按**乘过缩放**的 requiredSpace 折半 ⇒ 净位移
        /// `51.88 × (1.2 − 1) ÷ 2` = **+5.19**（`1291.22 + 5.19 ≈ 1296.42` ✓；
        /// 也对得上「文字左沿 = 图标**视觉**框右沿 1239.34 + 62.26 − 5.19 = 1296.41」）。
        /// 旧值是**旧工具**的读数（`rect_of` 的 `scale` 还是死参）。</summary>
        static readonly PxRect WebTextR = new PxRect(1296.42f, 725.86f, 1428.42f, 777.74f);
        static readonly Color PriceTint = new Color(0.902f, 0.637f, 0.18f, 1f);     // `40K_button` 的色
        static readonly Color WebBtnTint = new Color(0.333f, 0.878f, 0.336f, 1f);   // `40K_button` 的色
        static readonly Color GlowTint = new Color(1f, 1f, 1f, 0.8f);

        // ---- prefab 自带的出厂文本（**原样用，不自己编词** —— 见文件头）----
        /// <summary>`Descripton` 的出厂文本。⚠️ 它点名 `Sautekh`（原版运行期由 item 文案覆盖）。</summary>
        public const string DescSample =
            "Contains 5 cards for the Sautekh army.\n\nAt least one of the cards is guaranteed to be Rare or better" +
            "\n\nCheck FAQ for more information on Drop Rates.";
        /// <summary>`CrateCounter` 的出厂文本（**末尾那个空格是原文就有的**）。</summary>
        public const string CrateCounterText = "Boosters opened since last Legendary ";
        /// <summary>保底进度条的出厂占位值（原版 prefab 静态模板；运行时 `BoosterInfoPopup.ToFocus` 必用真实计数覆盖，见 `RealGuaranteeCounter`）。</summary>
        public const string CounterSample = "100/200";
        /// <summary>🆕 会话447：原版 `BoosterInfoPopup.ToFocus` 的保底阈值字面量 —— `createCounterSliderText.text = CratesSinceLastLegendary + "/30"`（`BoosterInfoPopup__ToFocus.c` 的 `"/30"` 常量）。</summary>
        public const int GuaranteeThreshold = BoosterOpenLedger.GuaranteeThreshold;   // = 30；唯一字面量在 BoosterOpenLedger（原版 `BoosterInfoPopup__ToFocus.c` 的 "/30"）
        /// <summary>🆕 会话447：原版真实计数文本 `"{n}/30"`（无 `PlayerDataManager.crateCounters` 记录 ⇒ n=0 ⇒ `0/30`）。</summary>
        public static string RealGuaranteeCounter(int cratesSinceLastLegendary)
        {
            int n = cratesSinceLastLegendary < 0 ? 0 : cratesSinceLastLegendary;
            return n.ToString() + "/" + GuaranteeThreshold.ToString();
        }
        /// <summary>`WebShop Button/Button Text` 的出厂文本。</summary>
        public const string WebShopText = "Save More!";

        // ============================================================ 状态

        public int Page { get; private set; }
        public int Index { get; private set; }

        /// <summary>开这一扇的宿主商店窗（`Buy` 要走它身上那条传奇确认闸门）。由入口在 `OpenWindow` 之前塞。</summary>
        public ShopWindow Host;

        /// <summary>最近一次开出来的那一扇（自检用）。</summary>
        public static BoosterInfoPopup LastOpened { get; private set; }

        /// <summary>自检用：这一扇窗现在显示的三段字。</summary>
        public string ShownTitle { get; private set; }
        public string ShownCategory { get; private set; }
        public string ShownPrice { get; private set; }
        /// <summary>🆕 会话447：屏上 `counter` 实显文本（真实容器条 = `0/30`；旧 fixture = 出厂 `100/200`）。</summary>
        public string ShownCounter { get; private set; }

        /// <summary>取不到的图（出声用 —— 红线：不许静默失败）。</summary>
        public readonly System.Collections.Generic.List<string> MissingArt =
            new System.Collections.Generic.List<string>();

        // 自检要按名字找的几个节点
        public Transform DarkNode { get; private set; }
        public Transform ArtBgNode { get; private set; }
        public Transform ArtFgNode { get; private set; }
        public GameObject SliderBgGo { get; private set; }
        public GameObject SliderFillGo { get; private set; }
        public Transform WebShopNode { get; private set; }
        public Transform TooltipNode { get; private set; }
        /// <summary>保底条画出来的**填充宽度**（px）—— 自检比它比 `counter` 的比例。</summary>
        public float SliderFillW { get; private set; }

        Texture2D Art(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            var t = CardArt.MenuUi(n);
            // 🆕 会话444：真实卡包立绘在 `Resources/Art/boosterpack/`（`CardArt.MenuUi` 只走 ui_menu/ui_deck/ui 三批）⇒ 补一档只读回退。
            if (t == null) t = BoosterOfferShelf.OfferArtTexture(n);
            if (t == null && !MissingArt.Contains(n)) MissingArt.Add(n);
            return t;
        }
        static Transform Node(Transform p, string n, PxRect r) { return MenuDraw.Node(p, n, r); }
        ImageQuad Rect(Transform p, string art, PxRect r, string n, int q, Color? tint = null, bool keepAspect = false)
        {
            // ⚠️ `MenuDraw.Rect` **tex == null 就直接 return null** ⇒ 纯色件（原版那种「没 sprite、只有 m_Color」）
            //    必须传 `CardArt.Solid()`（同 `BattleLogPopup.Rect` 那个写法）。
            //    🔴 **2026-10-03 踩过**：这里原来传的是 `null` ⇒ **压暗层根本没画出来**，
            //       而自检那条「压暗层 α = 0.773」把它抓了出来（实得 0.00）。
            var t = string.IsNullOrEmpty(art) ? CardArt.Solid() : Art(art);
            return MenuDraw.Rect(p, t, r, n, q, tint, keepAspect);
        }
        GameObject Nine(Transform p, string art, PxRect r, Vector4 b, string n, int q, Color? tint = null)
        {
            var t = Art(art);
            return t == null ? null : MenuDraw.Nine(p, t, r, b, t.width, t.height, q, tint, true, n);
        }

        // ---------------------------------------------------------- 开

        public static BoosterInfoPopup Create(WindowsManager mgr)
        {
            var go = new GameObject("Booster Info Popup");
            var win = go.AddComponent<BoosterInfoPopup>();
            win.type = WindowType.Popup;                        // 实证 type = 1
            win.placement = WindowsPlacement.World;             // 实证 windowsPlacement = 10（**不是 15**）
            win.closeOnEsc = true;                              // 实证 closeOnESC = 1
            win.extraScaleSmallScreen = 1.2f;                   // 实证 1.2
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            Build();
        }

        /// <summary>开哪一件（照 `CardDetailPopup.ShowCard` 那条先例：先 `OpenWindow` 再喂数据）。</summary>
        public void Show(int page, int index)
        {
            Page = page; Index = index;
            Build();
        }

        // ---------------------------------------------------------- `Artwork/background` 的 `BlinkGraphic`（A315）

        /// <summary>商品主图那颗 `BlinkGraphic`（= 原版 `Booster Info Popup / window / Artwork / background`
        /// 上挂着的那颗；公共件 = `Shell/BlinkGraphic.cs`）。`null` = 还没建过 / 主图取不到 ⇒ 没接。**自检读它**。</summary>
        public BlinkGraphic Blink { get { return _blink; } }
        BlinkGraphic _blink;

        /// <summary>帧循环里的入口（`Update` 推 `Time.deltaTime`，scaled —— 与原版那颗件同一条时间基）。
        /// 🔴 批处理下**没有帧循环** ⇒ 自检**直调** <see cref="Tick"/>（同 `RewardWindow.Tick` 那条约定）。</summary>
        void Update() { Tick(Time.deltaTime); }

        /// <summary>推一拍闪烁。🔴 **本窗就这一条时钟** —— ⛔ 别在别处再推一次（两处推 = 走两倍速，
        /// 同 `WarpforgeEffectPlayer.autoTick` 那条教训）。</summary>
        public void Tick(float dt) { if (_blink != null) _blink.Tick(dt); }

        /// <summary>接线（`Build()` 每次都调一次 ⇒ 重开一件商品 = 时钟归零）。
        /// `quad == null` ⇒ **解绑 + 静音**：那一路 `Build()` 刚报过「主图取不到」，这里再报只是刷屏
        /// （⛔ 不是静默失败 —— 那种情况下本来就没有东西可闪）。</summary>
        void BindBlink(ImageQuad quad)
        {
            _blink = GetComponent<BlinkGraphic>();
            if (_blink == null) _blink = gameObject.AddComponent<BlinkGraphic>();
            _blink.LogTag = "[BoosterInfo]";
            _blink.blinkSpeed = BlinkGraphic.DefaultSpeed;        // 36/36 实例都是这一对（V8 §A315 ②(c)）
            _blink.colorVariation = BlinkGraphic.DefaultVariation;
            if (quad == null) { _blink.Silent = true; _blink.Bind(null, null, null); return; }
            var q = quad;                                         // ⛔ 别直接捕形参（两个委托要活到下一次 `Build()`）
            _blink.Silent = false;
            _blink.Bind(q.gameObject, () => q.Tint, c => q.SetTint(c));
            _blink.Restart();                                     // = 原版 `Start()`：取原色 + 时钟归零、**当帧不写色**
        }

        // ---------------------------------------------------------- 建

        public void Build()
        {
            MenuDraw.ClearChildren(transform);
            MissingArt.Clear();
            _loading = false;   // 🆕 2026-10-31（`B106_W44`）：本函数 = 我们的「刷新」⇒ 每次都把防重入与价签置灰归零
                                //   （原版 `Refresh()` 里 `priceDisplayButton.Setup(offer)` 重判可点那一步的等价物）。

            var offers = ShopData.Offers(Page);
            if (offers == null || Index < 0 || Index >= offers.Length)
            {
                Debug.LogWarning("[BoosterInfo] 商品下标越界（page=" + Page + " idx=" + Index + "）⇒ 不铺内容");
                return;
            }
            var o = offers[Index];

            // ① 压暗层（**点它关窗** = 原版 `BackgroundCloseButton`）
            DarkNode = Node(transform, "Menu Dark Background", DarkR);
            Rect(DarkNode, null, DarkR, "Image", QShade, DarkTint);
            // 🔴 队列用 **`QShadeHit`（压暗层自己那一档）**，**不是 `QHit`** —— 见 `QShadeHit` 的注释：
            //    同档 ⇒ `ImageQuad` 的世界 z 恒为 0 ⇒ `PointerLayer` 只能靠枚举顺序挑赢家，
            //    压暗层会把窗内四个命中区（关闭钮/价签/`WebShop`/`Tooltip` 图标）全抢走。
            // 🆕 **2026-10-04（A47 接线批）**：改走公共件 `MenuDraw.ShadeHit`（档与内容档现场核，
            //    不一样就当场告警）。**行为一字未改** —— `QShadeHit` 本来就 = `QShade`。
            MenuDraw.ShadeHit(DarkNode, DarkR, QShadeHit, QHit, () => Close(), "CloseHit");

            // ② 窗底（`Generic Window Red Background Big` = `UI_Deck_Information_Back` 九宫）
            var window = Node(transform, "window", new PxRect(395.72f, 188.35f, 1524.28f, 851.65f));
            Nine(window, "UI_Deck_Information_Back", BgR, BgBorder, "Generic Window Red Background Big", QBg);
            // 🆕 **2026-10-06（A94）：窗底那块面板吸收点击**。判据 = 原版 prefab
            //   `Booster Info Popup > window > Generic Window Red Background Big` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读）—— 射线打到面板自己，
            //   父链上没有点击处理器（关窗那颗 `BackgroundCloseButton` 挂在压暗层上）⇒ **什么都不做**。
            MenuDraw.Absorb(transform, "AbsorbHit", BgR, QShadeHit, QHit);

            // ③ 关闭钮：原版这一件的**底图本身 `m_Enabled=1`**（与 `Battle Log Popup` 那条不同！），
            //    它自己是 `UI_Button_Round_background`，下面再叠两个子件。
            // 🔴🔴 **2026-10-18（A1149 第一半）圆底盘【挂点 + 矩形】归真**（本件 = 第九会话 P6）。
            //   **改前**：圆底盘用**子件矩形 `CloseArtR`（56.86×58.14）**、画在一颗**自造子件 `Base`** 上
            //     ⇒ 比原版**小约 24%**（原版实绘 74.39×74.39）。
            //   **原版实读**（逐字段直读，⛔ 不是推的；同 `B4_InboxWindow圆底盘归真.md` §1·2 那份口径）：
            //     `python -I d:/tmp/wf_b4probe/pa.py bundle_menus_assets_all "Booster Info Popup" 8` ⇒
            //     根 `Generic Close Button Orange` 自己带 `Image`：`m_Sprite=2381704724431365035`
            //     (`UI_Button_Round_background`) · `m_Type=0`(Simple) · **`m_PreserveAspect=1`** ·
            //     `m_PixelsPerUnitMultiplier=1.0` · `m_RaycastTarget=0` · 矩形 **74.39×75.61**；
            //     两张子件同矩形 56.86×58.13（= 我们的 `CloseArtR`）。
            //     贴图 `UI_Button_Round_background` 的 sprite `m_Rect` = **237×237 正方**、`m_Border`/`m_Offset` 全 0
            //     ⇒ `PA=1` 等比内接进「根那一格」= **实绘 74.39×74.39**（高被缩到宽那一档）。
            //   ⇒ 照兄弟窗先例 `Shell/BaseOfferPopup.cs` / `Shell/ReferralPopupWindow.cs`
            //     （那是唯一与原版同构的写法）：**画在根节点自己身上**、图取不到时才退回 `MenuDraw.Node`。
            //     自造名 `Base` **随之取消**（原版那颗 `Image` 就在根节点上、没有独立子件名）。
            //   ⚠️ 位置/子件序**逐位不变**：`Rect` 与 `Node` 用同一份 `Local(parent, …)` 摆矩形中心
            //     （`MenuDraw.cs` 的 `ImageQuad.Create` / `ApplyPxRect:180-183`），`ImageQuad.Create` 也是 `SetParent(parent, false)` 追加
            //     ⇒ 同一个父 `window`、同一个子件序号（B4 对收件箱那一处已实测同形）。
            //   ⚠️ 命中区/换图层/队列**不受影响**：命中 quad 由下面 `MenuDraw.Hit` 独立建
            //     （`PaddedRect(CloseArtR, ClosePad)` = 96.86×98.13），与圆底盘的矩形成像无关。
            // 🆕 **2026-10-18（A1058 · 第六会话批 2）**：悬停换图那一层 = **子件 `Background`**
            //    （画的是 `40k_general_bt_yellow`，= 下面那颗 `faceQ`），⛔ **不是圆底盘**。
            //    判据（原版 prefab 亲读）=
            //    `python -I d:/tmp/wf_hit/rcunion.py bundle_menus_assets_all "Booster Info Popup" --depth 8`：
            //    根 `Generic Close Button Orange` 那颗 `EverguildButton` 的 **`m_TargetGraphic` = pid-248804322290556241**；
            //    把该 pid 解出来（MonoBehaviour 目录里读该组件）⇒ **所属 GO 名 = `Background`**、
            //    贴图 pid `5693181797853584851` → `40k_general_bt_yellow`（按 pid 反查
            //    `d:/4/_tmp_view/sprite_pids_ALL.json`）。
            //    ⚠️ **2026-10-18 更正（铁律 5）**：原来这一段的注释写「`trans=2` 换的是**它自己那个 Image**」
            //    ⇒ 代码把 `baseQ`（圆底盘）传成了换图目标 ⇒ 悬停**把圆底盘换成黄圆图、黄圆本身不变**
            //    （看着像「换了个底座」）。**错因 = 只读了 `m_Transition`、没读 `m_TargetGraphic`**。
            var baseQ = Rect(window, "UI_Button_Round_background", CloseR, "Generic Close Button Orange", QClose, null, true);
            var close = baseQ != null ? baseQ.transform : Node(window, "Generic Close Button Orange", CloseR);
            // 🔴🔴 **2026-10-18（`A1149` 同批第二条 · 第九会话 P7）黄面/叉【各多一层】归真**：
            //   改前是 `Node(close, "Background")` 里**再套**一颗同名 quad（`Icon` 同形），
            //   即 `close/Background/Background`、`close/Icon/Icon` **各四层**；
            //   原版 `Background` / `Icon` 都是**一颗节点直接带 `Image`**（判据 = 上面那条 `pa.py` 同一跑：
            //   `Generic Close Button Orange` 的 `m_Children` = `[Background, Icon]`，两颗**各自**带 `Image`、
            //   无内层同名 quad）。全 `Shell/` 现读**只有本窗**这么套（`grep -rn 'Node(close, "Background"' Shell/`）。
            //   ⚠️ 队列/命中区/换图目标**一个字没动**（`QClose` 不变、`Hit` 仍绑 `faceQ`）。
            var faceQ = Rect(close, "40k_general_bt_yellow", CloseArtR, "Background", QClose, null, true);
            Rect(close, "40k_general_bt_yellow_close", CloseArtR, "Icon", QClose, null, true);
            // 🆕 **2026-10-18（A1053 · 第六会话批 2）**：**命中区**归真值 —— 原版圆底盘
            //   `m_RaycastTarget = 0`（不吃射线），吃射线的是两个同矩形子件（56.86×58.13）按各自的
            //   `m_RaycastPadding (-20)⁴` 外扩 ⇒ **96.86 × 98.13**；改前传根矩形 `CloseR`（74.39×75.61）
            //   ⇒ 每边小 11.2。判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all
            //   "Booster Info Popup" --depth 8`（实读 `96.86 x 98.13`）。
            MenuDraw.Hit(close, "Hit", MenuDraw.PaddedRect(CloseArtR, ClosePad),
                         QHit, () => Close(), faceQ, "40k_general_bt_yellow",
                         "40k_general_bt_yellow_hover", clickCue: WindowSounds.DefaultCloseCue);

            // ④ `Artwork` —— 🆕 会话447（真实容器货架条逐参对齐原版 `BoosterInfoPopup.Open`）：
            //   原版 `background` ← `LoadAsset(BackgroundImage)`（彩色报价底图，挂 BlinkGraphic）；`foreground` ← `LoadAsset(ForegroundImage)`（卡包立绘，preserveAspect，不闪）；
            //   两张都拿不到才 `enabled=false`。旧自编 fixture 条没有 BackgroundArt 字段 ⇒ 仍走旧路（把 o.Art 放 background，foreground 留空）。
            bool realOffer = o.IsRealContainerOffer;
            var artwork = Node(window, "Artwork", new PxRect(395.72f, 188.35f, 960.00f, 851.65f));
            ArtBgNode = Node(artwork, "background", ArtBgR);
            string bgArtName = realOffer ? o.BackgroundArt : o.Art;
            // 🆕 会话451：生产离线自设店（原版+假服务器）的 offer **没有 BackgroundImage**（BackgroundArt=null）⇒ 原版 background.enabled=false：
            //   有意不建底图 Image、不出缺图声（⛔ 不是缺图，也不拿 40K_shop_offer_bg_* 硬填）。旧真实容器条/夹具条照旧画或出声。
            ImageQuad bgQ = null;
            bool bgExpected = !(realOffer && string.IsNullOrEmpty(bgArtName));
            if (bgExpected)
            {
                bgQ = Rect(ArtBgNode, bgArtName, ArtBgR, "Image", QArt, null, true);
                if (bgQ == null)
                    Debug.LogWarning("[BoosterInfo] ⚠️ 商品「" + o.Name + "」的 `background` 图 `" + (bgArtName ?? "<空>")
                                     + "` 取不到 ⇒ 这一块**空着**（不拿别的图冒充）");
            }
            ArtFgNode = Node(artwork, "foreground", ArtFgR);
            if (realOffer && !string.IsNullOrEmpty(o.Art))
            {
                var fgQ = Rect(ArtFgNode, o.Art, ArtFgR, "Image", QArt, null, true);
                if (fgQ == null)
                    Debug.LogWarning("[BoosterInfo] ⚠️ 商品「" + o.Name + "」的 `foreground` 立绘 `" + (o.Art ?? "<空>")
                                     + "` 取不到 ⇒ 立绘层空着（不拿别的图冒充）");
            }
            // 旧 fixture 条：foreground 原样只建节点（历史行为，not real shelf）。

            // ④·b 🆕 **2026-10-12（A315）：商品主图那颗 `BlinkGraphic` 接上了** ——
            //   原版这一件**本来就是会呼吸的**，我们此前一直画成静止的。
            //   判据（V8 §A315 的实例普查，逐条实读）：`bundle_menus_assets_all` 全库 **36 个 `BlinkGraphic` 实例**，
            //   其中第 4 个的父链 = **`Booster Info Popup / window / Artwork / background`**，宿主名 `background`
            //   ⇒ 就是本窗这一格；`graphic` 指向**宿主自己身上那颗 `Image`**（= 我们的 `bgQ`）。
            //   36/36 的参数都是 `(blinkSpeed 1.0, colorVariation 0.5)`（与 `.ctor` 的立即数逐位相同）。
            //   ⚠️ `bgQ == null`（主图取不到）时**不接**、也不出声：那种情况上面刚报过一条缺图，
            //     这里再报只是刷屏（`Silent = true` 那一档）。
            BindBlink(bgQ);

            // ⑤ 右半边四段字 + 进度条 + 两个钮
            var text = Node(window, "Text", new PxRect(960.00f, 204.40f, 1508.28f, 835.60f));
            BuildTexts(text, o);
            BuildGuaranteeBar(text, o);
            BuildButtons(text, o);

            if (MissingArt.Count > 0)
                Debug.LogWarning("[BoosterInfo] ⚠️ 有 " + MissingArt.Count + " 张图取不到（**这些件没画**）："
                                 + string.Join("、", MissingArt.ToArray())
                                 + " —— 导入器：`工具/import_original_art.py` 的 `MENU_IMAGES`");
            Debug.Log("[BoosterInfo] 开了「" + o.Name + "」的卡包详情窗"
                      + (realOffer
                         ? "（真实容器条：原版 BoosterInfoPopup 版式 + 官方派生标题/类型/说明；无价 `--` 硬禁；保底计数读 `BoosterOpenLedger` 实时值 ⇒ " + ShownCounter + "）"
                         : "（旧自编 fixture 条：Title/Category/Descripton/保底计数为历史占位/拼接）"));
            HintGaps();
        }

        /// <summary>`Title` / `Category` / `Descripton` 三段（字号/对齐/字距照 §五·二·一）。
        /// 🔴 **2026-10-11（A305①）**：本函数四颗 `SetAutoFitBox` 的第 5 个实参 = 原版那一颗的 `m_fontSizeBase`
        /// **原文**（画布 px，逐个亲读原版 MB；表 → `资料/普查产出_1011/V7_A305_A304_普查.md` §二·3 #6~#9）：
        /// `Title **45.2**` · `Category 39` · `Descripton 39` · `CrateCounter 39` · `counter（保底条）36` · `WebShop 12`。
        /// ⚠️ **三颗兄弟各不同** —— 正是铁律 5·c「一个值 ≠ 全部情况」：`Category` 那颗的 base 恰好 = 标称 39，
        /// 所以它**不传**（缺省 = 标称 = 原版值，逐位相同）；其余三颗必须显式传。
        /// ⛔ 上限（第 4 个实参）本轮**一个字没动** —— 「把 `m_fontSize` 当上限传」是另一条（A333）。</summary>
        void BuildTexts(Transform text, ShopOffer o)
        {
            ShownTitle = o.Name;
            ShownCategory = CategoryFor(o);

            var title = MenuDraw.Text(text, TitleR, ShownTitle, Color.white, "Title", 40f, QText, face: TmpFont.Face.LatinUi);
            if (title != null)
            {
                // 🔴 **2026-10-11（A305①）**：第 5 个实参 = 原版这一颗的 `m_fontSizeBase` **原文**（画布 px）。
                //    判据（原版实读，逐个亲读 MB）：`/Booster Info Popup/window/Text/Title`
                //    `m_fontSize 40` · `auto[3~40]` · **`m_fontSizeBase 45.2`**（≠ 标称 ≠ TMP 默认 36）。
                //    逐站表 → `资料/普查产出_1011/V7_A305_A304_普查.md` §二·3 #6。
                title.SetAutoFitBox(LayoutSpace.Px(TitleR.W), LayoutSpace.Px(TitleR.H), 3f, 40f, 45.2f);
                // 🔴 **2026-10-13（A805 同族）就地订正（铁律 5）**：这一句原来排在 `SetAutoFitBox` **之前**
                //    ⇒ 被它的末句 `RefreshBounds()` 抹掉（先自适应、后摆位 —— 判据见 `Shell/BaseOfferPopup.cs` 同族那三处）。
                MenuDraw.AlignLeft(title, TitleR);
            }

            // ⚠️ 字距 **−1.8**（原版 `m_characterSpacing`，原样传）
            var cat = MenuDraw.Text(text, CategoryR, ShownCategory, Color.white, "Category", 39f, QText, face: TmpFont.Face.LatinCardBody);
            if (cat != null)
            {
                // 🔴 **2026-10-13（A805 同族）**：先自适应、后摆位（`SetCharSpacing` 不挪节点、留在前面）。
                cat.SetCharSpacing(-1.8f);
                cat.SetAutoFitBox(LayoutSpace.Px(CategoryR.W), LayoutSpace.Px(CategoryR.H), 3f, 39f);
                MenuDraw.AlignLeft(cat, CategoryR);
            }

            var desc = MenuDraw.Text(text, DescR, DescFor(o), Color.white, "Descripton", 35f, QText, face: TmpFont.Face.LatinCardBody);
            if (desc != null)
            {
                desc.SetAutoFitBox(LayoutSpace.Px(DescR.W), LayoutSpace.Px(DescR.H), 3f, 35f, 39f);   // A305①：base 39
                MenuDraw.AlignLeft(desc, DescR);      // 🔴 A805 同族：挪到 `SetAutoFitBox` 之后
            }

            // ⚠️ 字距 **−2**；对齐是 **Center**（原版这一条与上面三条都不同）
            // 🔴 **2026-10-10（A275）**：这里原来还调了一句 `MenuDraw.AlignLeft(cc, CrateCounterR)` —— **删掉**。
            //    判据 = 原版 prefab 字段（现读）：`CrateCounter` 的 TMP `m_HorizontalAlignment = **2 (Center)**`
            //    （`MonoBehaviour_7693323916674998959.json`）；而上面 `Title`/`Category`/`Descripton`
            //    三个兄弟**全是 `H=1 (Left)`**（⛔ 别把它们的 `AlignLeft` 一起删了）。
            //    ⇒ **不调 `AlignLeft` 就是居中**：`MenuDraw.Text` 建的 Label pivot = `(0.5,0.5)`、
            //      `RefreshBounds` 把字块居中放在锚点上。本仓**没有 `AlignCenter` 助手**，别自己加一个。
            var cc = MenuDraw.Text(text, CrateCounterR, CrateCounterText, Color.white, "CrateCounter", 35f, QText, face: TmpFont.Face.LatinCardBody);
            if (cc != null)
            {
                cc.SetCharSpacing(-2f);
                cc.SetAutoFitBox(LayoutSpace.Px(CrateCounterR.W), LayoutSpace.Px(CrateCounterR.H), 3f, 35f, 39f);   // A305①：base 39
            }
        }

        /// <summary>保底进度条（`Slider` + `ProgressBar`）：底 / 填充 / 描边 / 计数 / 说明图标，五件。
        /// 🔴 **原版的填充宽 = 值比例 × 406.58**（`m_FillRect` = `Fill`，`Fill Area` 是它的锚框）；
        ///    `end` 那枚端帽挂在 `Fill` 下、跟着填充右端走（实测：Fill 宽 0 时端帽中心在 x = 1004.4 − 9.0）。</summary>
        void BuildGuaranteeBar(Transform text, ShopOffer o)
        {
            var slider = Node(text, "Booster pack guarantee Slider", new PxRect(1004.40f, 664.60f, 1411.00f, 714.60f));

            var barBg = Node(slider, "Background", SliderBgR);
            SliderBgGo = Nine(barBg, "40k_campaign_bar_bg", SliderBgR, BarBgBorder, "Image", QBar, BarBgTint);

            // 🆕 会话447（真实容器货架条）：原版 `BoosterInfoPopup.ToFocus` 把 `createCounterSliderText.text` 写成
            //   `CratesSinceLastLegendary + "/30"`；计数来自 `PlayerDataManager.crateCounters[首个 ShopContainerBase 奖励物的 itemId]`，
            //   无记录时原版走 null 分支 → `0` → 屏上 `0/30`（prefab 静态 `100/200` 只是出厂模板，运行时必被覆盖）。
            //   🆕 会话447：离线本地计数正本 = `BoosterOpenLedger`（`SaveKeys.CrateCounters`，与开包事务同一份）；真实条按 `o.ContainerId` 读**实时**计数
            //   （无记录 ⇒ 原版 null 档 0 ⇒ `0/30`、填充比例 0；开包成功一次后重开本窗即 +1 / 出传奇归 0）。旧自编 fixture 条保持历史出厂占位（旧断言仍覆盖 100/200 与 203.29px）。
            bool realOffer = o.IsRealContainerOffer;
            string counterText = realOffer ? RealGuaranteeCounter(BoosterOpenLedger.CratesSinceLastLegendary(o.ContainerId)) : CounterSample;
            ShownCounter = counterText;
            float frac = ValueFraction(counterText);
            var fillArea = Node(slider, "Fill Area", SliderFillAreaR);
            float fx2 = SliderFillAreaR.x1 + SliderFillAreaR.W * frac;
            var fillR = new PxRect(SliderFillAreaR.x1, SliderFillAreaR.y1, fx2, SliderFillAreaR.y2);
            var fill = Node(fillArea, "Fill", fillR);
            SliderFillW = fillR.W;
            if (fillR.W > 0.01f)
            {
                SliderFillGo = Nine(fill, "40k_campaign_bar_fill", fillR, BarFillBorder, "Image", QBar, BarFillTint);
                // `end`：实测尺寸 29.44 × 31.86、中心相对填充右端偏移 (−9.0, +13.3)
                var endR = new PxRect(fx2 - 9.0f - 29.44f * 0.5f, SliderFillAreaR.CY + 13.3f - 31.86f * 0.5f,
                                      fx2 - 9.0f + 29.44f * 0.5f, SliderFillAreaR.CY + 13.3f + 31.86f * 0.5f);
                var end = Node(fill, "end", endR);
                Rect(end, "40k_campaign_bar_end", endR, "Image", QBar, null, true);
            }
            // 进度为 0（原版 `Fill` 宽 = 0）：`Fill` 节点保留零宽，不建填充/端帽 quad（无可见填充像素，等价原版零宽）。

            // 🔴 **2026-10-10（A275 · 同族第二处）**：这里原来也有一句 `MenuDraw.AlignLeft(cnt, SliderCounterR)`
            //    —— **同样删掉**：原版 `counter` 的 TMP `m_HorizontalAlignment = **2 (Center)**`
            //    （`MonoBehaviour_8510044244370989743.json`）。框本身是**左锚**的（`RectTransform_7090266904154481327`：
            //    锚 (.2,.2)-(.8,.7) · `sd (0,0)` · pivot (0,0.5)，父 `Slider` 宽 406.576 ⇒ 框 = 1085.729→1329.674）
            //    —— **Center 说的是「框内居中」，框的位置一个字没动**。
            var cnt = MenuDraw.Text(slider, SliderCounterR, counterText, Color.white, "counter", 26.35f, QBarText, face: TmpFont.Face.LatinCardBody);
            if (cnt != null)
            {
                cnt.SetAutoFitBox(LayoutSpace.Px(SliderCounterR.W), LayoutSpace.Px(SliderCounterR.H), 12f, 35f, 36f);   // A305①：base 36
            }

            var outline = Node(slider, "Outline", SliderBgR);
            Nine(outline, "40k_campaign_bar_outline", SliderBgR, BarBgBorder, "Image", QBar, BarOutlineTint);

            // `Tooltip`（`40k_generic_bt_info`）：图标 + **悬停出 tooltip**（2026-10-03 A12-P1 接线；见 `BuildTooltipHit`）
            TooltipNode = Node(slider, "Tooltip", TooltipR);
            Rect(TooltipNode, "40k_generic_bt_info", TooltipR, "Image", QBar);
            BuildTooltipHit();
        }

        // ============================================================ tooltip（原版 `EverguildTooltipTrigger`）

        /// <summary>正文取值 = 原版那个触发器的 I2 词条（`MenuShop/BoosterInfo/LegendaryTooltip`）。
        /// 🔴 **2026-10-19（`N73` 就地订正，铁律 5）**：本段原文写「词条表在远端 CCD ⇒ 本地没有 ⇒ 留空」
        /// ——**已过期**：该键**早在 `Core/Loc.cs:2785` 的 `Table` 里**（中英两列都有值），
        /// 错因同 `ForgeTab.HelpTipBody`（写于官方本地化并入之前、之后没回来改）。
        /// ⇒ 现在直接读词条（`Loc.T`；缺键时印键名并出声，不静默）。
        /// ⚠️ 语档跟随 `Loc.Current` ⇒ 用**属性**而不是 `const`。</summary>
        public static string TipBody { get { return Loc.T("MenuShop/BoosterInfo/LegendaryTooltip"); } }

        /// <summary>自检用：这个图标被悬停过几次。</summary>
        public static int TipHovers { get; private set; }
        /// <summary>自检用：这个图标的命中区（`PointerLayer.HoverAt` 打到它才算接线通）。</summary>
        public static WindowButton TipHit { get; private set; }

        /// <summary>接线。**原版触发器的实测字段**（GameObject `Tooltip`，父链
        /// `Tooltip &lt; Booster pack guarantee Slider &lt; Text &lt; window &lt; Booster Info Popup`）：
        /// `text = "MenuShop/BoosterInfo/LegendaryTooltip"` · `localize = 1` · `title = ""` ·
        /// `tooltipAnchor = **0**（= None，居中）` · `offset = (0,0,0)` · `registerEvents = 1` ·
        /// `preventPassingClickEventToParent = 0`（⇒ 点它什么都不做）·
        /// **`m_RaycastPadding = (−15,−15,−15,−15)`** · `preventPassingClickEventToParent = 0`（⇒ 点它什么都不做）。
        /// 🔴 最后那条**照做**（这一件只有 44.88²，外扩 15 后才是 74.88²）。
        /// **「负值 = 外扩」怎么证的**（`RectTransformUtility` 的源码不在本地包里 ⇒ 不能直接读）：
        ///   ① 🔴 **2026-10-18 就地订正（铁律 5）**：本行原来写「全包 **11880** 个带 `m_RaycastPadding` 的件里
        ///      **11672** 个是 (0,0,0,0)……**唯一一个正的**在一件 246.8,84.4,338.6,132.4 的怪件上」——
        ///      **两个数和一个「唯一」都不成立**。
        ///      **现读**（`d:/2/新解包资源/assets_full/**` 全扫：`grep -rl "m_RaycastPadding"` 得 22289 个文件，
        ///      再逐件解出四个分量）：
        ///        · 带 `m_RaycastPadding` 的件 **22289** 个（每个文件恰 1 件）；
        ///        · 其中 (0,0,0,0) **21845** 个，**非零 444 个**（共 **28 组**不同取值）；
        ///        · 非零里**绝大多数确实是负值**（−8 / −10 / −11 / −12 / −15 / −20 / −23.13 / −25 / −30 / −40…），
        ///          但**「含正分量」的有 5 组 / 68 处**（⛔ **不是**「唯一一个正的」）：
        ///          `(10,10,10,10)`×52 · `(0,1000,0,0)`×13（例 = `battlearena1` 的 GameObject **`Dark Shade`**，
        ///          该值写在 `bundle_scenes_scenes_battlearena1/MonoBehaviour/MonoBehaviour_4415.json`，
        ///          其 `m_GameObject.m_PathID` = 990 ⇔ `GameObject/Dark Shade_990.json`）·
        ///          `(246.8,84.44,338.6,132.38)`×1 · `(42,25,46.5,27.5)`×1 · `(0.03,−27.62,−59.06,0)`×1。
        ///        · ⚠️ **结论不变、下面的 ② 照旧成立**：定符号靠的是 ②（那条反证是算术），① 只是旁证 ——
        ///          而且订正后 ① **更自洽**：那 52 个**全正**的 `(10,10,10,10)` 按「**正 = 内缩**」读才讲得通，
        ///          与 ② 的「负 = 外扩」正好互为镜像。⛔ **本处代码一行不改**（`TooltipR ± 15f` 本来就是外扩口径）。
        ///        · **错因**：那两个数是从**更早一版范围更窄的扫描**里抄来的，标签却写成了「全包」
        ///          （同族教训：先在文档里查一眼有没有更早的、口径不同的数，别把局部结果当全量）。
        ///   ② **反证**：`Mission Progress Bar/Handle Slide Area/Handle` 的 size 是 **4.141 × 50.597**，
        ///      它的 padding 是 **−25** —— 若负值是**内缩**，那个可拖拽的滚动条把手会变成
        ///      **−45.86 × 0.597**（判不中）⇒ 原版自己的滚动条就废了 ⇒ **只能是外扩**。
        ///   ③ 同一族的旁证：`Generic Close Button Orange/Icon` 的 size 是 0.377²（退化子件）、padding −20 ——
        ///      外扩到 40.38² 才等于那颗关闭钮真正的可点范围。</summary>
        void BuildTooltipHit()
        {
            var hr = new PxRect(TooltipR.x1 - 15f, TooltipR.y1 - 15f, TooltipR.x2 + 15f, TooltipR.y2 + 15f);
            var hit = MenuDraw.Hit(TooltipNode, "Hit", hr, QHit, null);
            if (hit == null) return;
            var wb = hit.GetComponent<WindowButton>();
            if (wb == null) return;
            // 🆕 **2026-10-25（`N5`）：收回到「触发器等价物」**（原版 `EverguildTooltipTrigger` 挂在节点上、
            //   数据在 prefab 序列化字段；`tipText/tipAnchor/tipOffset` 就是那三格）。
            //   🔴 **位置等价已核**：命中区 = `TooltipR ± 15`（外扩那 15 是 `m_RaycastPadding` 口径）⇒ 它的**中心 ==
            //   `(TooltipR.CX, TooltipR.CY)`**，与原 `ShowTip()` 里那个显式世界坐标**同一个点** ⇒ `tipOffset = 0` 即等价。
            //   ⚠️ `onEnter` **保留**（只留「悬停计数 + 首次数一行日志」—— `TipHovers` 是自检读数，见
            //   `Editor/ShopScene.cs`）；**`Tooltip.Show` 那一句已从 `ShowTip()` 删掉**，收起也不再挂 `onExit`
            //   （`tipText` 非空 ⇒ `WindowButton.Exit()` 里的 `HideTip()` 会走同一条全局 `Tooltip.Hide()`）
            //   ⇒ ⛔ 不会两套同挂「进两次、退两次」。
            wb.onEnter = ShowTip;
            // ⚠️ 用 **`tipTextFunc`**（不是 `tipText`）：`TipBody` 是 `Loc.T(...)` 的**属性**，每次取才是当前语档；
            //   静态字段会把建窗那一刻的语言冻住（切语言后下一次悬停仍是旧文）。
            wb.tipTextFunc = () => TipBody;
            wb.tipAnchor = 0;                 // 原版 `tooltipAnchor = 0`（居中）
            wb.tipOffset = Vector3.zero;      // 原版 `offset = (0,0,0)`
            TipHit = wb;
        }

        void ShowTip()
        {
            TipHovers++;
            if (TipHovers == 1)
                Debug.Log("[BoosterInfo] `Tooltip` 悬停：正文 = 官方词条 `MenuShop/BoosterInfo/LegendaryTooltip`（`Loc.T` 现取）。");
            // 🔴 **2026-10-25（`N5`）**：这里原来调 `Tooltip.Show(TipBody, …TooltipR 中心…, 0, zero)` ——
            //   **已删**：弹/收现在由 `WindowButton.tipText` 那条触发链负责（`BuildTooltipHit` 里那三行），
            //   ⛔ 别在这里再调一次（两套同挂 = 进两次退两次）。本方法只剩**悬停计数与首次日志**（自检读数）。
        }

        /// <summary>底部两个钮（原版 `Purchase buttons` 是 `HorizontalLayoutGroup` spacing 15 ⇒
        /// 我们**直接照布局跑完的实测矩形摆**，不自己算布局）。</summary>
        void BuildButtons(Transform text, ShopOffer o)
        {
            var row = Node(text, "Purchase buttons", new PxRect(947.30f, 721.60f, 1468.10f, 782.00f));

            // `Price Display` → `Generic UI Button`（`40K_button` · PA · 金色）
            var pd = Node(row, "Price Display", PriceR);
            var gb = Node(pd, "Generic UI Button", PriceR);
            var priceQ = Rect(gb, "40K_button", PriceR, "Image", QBtn, PriceTint, true);
            // 🆕 2026-12-26（会话443 · B2 A4）：价签文本走 `ShopPriceRules`（数值 N0 / 官方 Free / 真钱 IAP 本地化串或 `--`；旧展示串已删）。
            //   本窗的价签在原版里也是 `Price Display` 文本重载（不带货币图标），所以这里只要文本；真钱未知 ⇒ `--`。
            ShownPrice = ShopPriceRules.Text(o.Price);
            // 🔴 **2026-10-09（A1126 · A2 档）**：这一处原来**没传 autosize 实参** ⇒ 固定 40px。
            //   判据 = 原版那一颗（`bundle_menus_assets_all` ▸ `Booster Info Popup` ▸
            //   `Purchase buttons/Price Display/Generic UI Button/Price Display/text`，逐颗现读 MB）：
            //   **`m_enableAutoSizing = 1`** · `m_fontSizeMin = **13.46**` · `m_fontSizeMax = **40**` ·
            //   `m_fontSizeBase = **39**` · **`m_TextWrappingMode = 0`（折行 = 0）**。
            //   ⚠️ **刻度 = 原版刻度**（本文件 `BuildTexts` 那四颗 `SetAutoFitBox` 的实参就是原版字段原值
            //   —— 见它的头注「画布 px，逐个亲读原版 MB」）⇒ **不做任何比例换算**，四格照抄。
            //   ⚠️ 折行 0 ⇒ `SetAutoFitBox` 内部那句 `SetWrapWidth` 会**无条件**把它开成 `Normal`
            //   ⇒ 紧跟一句 `SetWrapping(false)` 还原自己那一档（写法与下面 `WebShop Button/Button Text` 那一处成对）。
            // 🆕 **2026-10-17（界面线 `T07` · `A1753` #10）**：屏上颜色 = 原版材质 `Pragati-Regular Light Cream`
            //   的 `_FaceColor` **(0.992, 0.868, 0.733)**（顶点白，乘法 ⇒ 就是材质本色）。
            //   判据 = `资料/普查产出_1017/UI/R_T07_剩余四项.md` §4·2 #10（⚠️ 别拿 PnP 卡图的白当判据）。
            // 🆕 会话447：真实容器货架条按原版 `BoosterInfoPopup.ToFocus → priceDisplayButton.Setup(offer)`：
            //   真钱无 IAP 明细 ⇒ `PriceDisplay.Setup("--")`（纯文本、无图标）→ 文本落原版 `Price Display` HLG 框内居中（Center/Capline）；
            //   旧自编 fixture 条保持历史 Right 摆法（旧断言不迁移）。
            bool realPopupOffer = o.IsRealContainerOffer;
            PxRect priceTextR = realPopupOffer ? PopUpPriceDisplayR : PriceR;
            // 🆕 会话451（新口径）：原版 `BoosterInfoPopup.ToFocus → priceDisplayButton.Setup(offer)` 对**普通币种价**同样走
            //   `PriceDisplay.Setup(CurrencyValue)` → 金币条小图 `GetIcon(IconSize.Small)` 在文字左（HLG，同格内价签）。生产离线自设店 = gold 0 ⇒ 这里画原版金币条小图。
            //   旧真实容器条（unavailable `--`）/真钱文本/旧 fixture 无币种价 ⇒ IconArtForDisplay 返 null ⇒ 不画（旧断言不变）。
            //   🔶 几何：HLG 框高 = icon 布局边（格内实测同为 46.88²×1.2；弹窗框高 43.5 ⇒ 布局 43.5²×1.2），文字在右侧余框居中（与格内同一公式）。
            //   ⚠️ 弹窗这颗 icon 的 prefab 逐像素锚点未单独 dump（原版实拍待补），先按同一 PriceDisplay HLG 规则对齐。
            float popIconLayout = priceTextR.H;
            bool popHasIcon = false;
            if (realPopupOffer)
            {
                string popIconArt = ShopPriceRules.IconArtForDisplay(o.Price);
                if (!string.IsNullOrEmpty(popIconArt))
                {
                    float vis = popIconLayout * BoosterOfferCell.PriceIconVisualScale;
                    float icx = priceTextR.x1 + popIconLayout * 0.5f;
                    float icy = (priceTextR.y1 + priceTextR.y2) * 0.5f;
                    var iconVis = new PxRect(icx - vis * 0.5f, icy - vis * 0.5f, icx + vis * 0.5f, icy + vis * 0.5f);
                    var popIconQ = Rect(gb, popIconArt, iconVis, "icon", QBtn, null, true);
                    popHasIcon = popIconQ != null;
                    if (!popHasIcon) Debug.LogWarning("[BoosterInfo] 商品「" + o.Name + "」的价签币种小图 `" + popIconArt + "` 取不到 ⇒ 不画（只出声，不拿别的图顶替）");
                }
            }
            if (popHasIcon) priceTextR = new PxRect(priceTextR.x1 + popIconLayout + 2f, priceTextR.y1, priceTextR.x2, priceTextR.y2);
            var pt = MenuDraw.Text(gb, priceTextR, ShownPrice, new Color(0.992f, 0.868f, 0.733f, 1f), "Button Text", 40f, QBtnText,
                                   priceTextR.W, 13.46f, 40f, 39f, face: TmpFont.Face.LatinCardBody);
            if (pt != null) pt.SetWrapping(false);                    // 原版折行=0（A205：关这一下顺带推版面）
            if (pt != null)
            {
                if (realPopupOffer) MenuDraw.SetVAlign(pt, Label.VAlign.Capline, priceTextR);   // 原版 text 对齐 Center/Capline；横向不调 Align* = 框中心居中
                else MenuDraw.AlignRight(pt, PriceR);                  // 旧 fixture：历史 Right 摆法
            }
            // 原版 `window/Text/Purchase buttons/Price Display/Generic UI Button` 的 `m_onClickSound`
            // = `Purchase Click`（R3 §四·A #38）。⚠️ 同一 prefab **只有这 1 颗** Purchase Click ⇒
            // 下面那两颗钮（`WebShop Button` 等）**不接**（R3 §六·3 已逐颗核清）。
            // 🆕 **2026-10-31（`B106_W44`）**：接住那颗命中区的 `WindowButton`
            //   （= 原版 `BoosterInfoPopup.priceDisplayButton`，字段 `+0xA0`）—— 购买后要置灰，见 `Buy()` 头注。
            var buyHit = MenuDraw.Hit(pd, "Hit", PriceR, QHit, () => Buy(), priceQ, "40K_button",
                                      clickCue: WindowSounds.PurchaseCue);
            _buyBtn = buyHit != null ? buyHit.GetComponent<WindowButton>() : null;
            // 🆕 2026-12-26（会话443 · B2 A4）：离线不可付的报价（真钱任何档 / unavailable / 未定义币种）⇒ 价签**硬禁用 + 原版灰材质**，
            //   沿 A3 口径（`Interactable=false` ⇒ `WindowButton.Click` 早退，不派发 `onClick`、不进 `Buy()`）；`Buy()`/`ShopData.Buy` 另有数据层闸。
            // 🆕 会话446（Phase C）：真实容器条还要过「有带证据报价 + 买得起」；生产无价 ⇒ 与之前一样硬禁。原版 `PriceDisplayButton.Setup`：flag = HasEnoughCurrency。
            bool priceDisabled = !ShopPriceRules.IsPurchasable(o.Price);
            if (o.IsRealContainerOffer)
                priceDisabled = string.IsNullOrEmpty(o.ContainerId) || !OfflineBoosterPriceBook.HasTradablePrice(o.ContainerId)
                                || !ShopPriceRules.IsPurchasable(o.Price) || !ShopPriceRules.CanAfford(o.Price);
            if (priceDisabled && _buyBtn != null) { _buyBtn.SetSoftDisabled(true); _buyBtn.Interactable = false; }

            // `WebShop Button`：自己的 HLG（spacing 0）⇒ 三个子件摆放照实测
            var ws = Node(row, "WebShop Button", WebShopR);
            WebShopNode = ws;
            var glow = Node(ws, "Highlight", WebGlowR);
            Nine(glow, "OctagonUI_Filled_Fade_SDF", WebGlowR, new Vector4(52f, 52f, 52f, 52f), "Image", QBtn, GlowTint);
            var bi = Node(ws, "Button Image", WebShopR);
            // A17：`m_TargetGraphic` 指**子件 `Button Image`**（普查 §块 2 第 5 行）⇒ 换图落在这张上
            var wsQ = Rect(bi, "40K_button", WebShopR, "Image", QBtn, WebBtnTint, true);
            // `Icon`：矩形 51.88² **× `localScale 1.2`** ⇒ 实际画出来是 62.26²（同中心放大）
            const float iconScl = 1.2f, iconSide = 51.88f * iconScl;
            var iconR = new PxRect(WebIconR.CX - iconSide * 0.5f, WebIconR.CY - iconSide * 0.5f,
                                   WebIconR.CX + iconSide * 0.5f, WebIconR.CY + iconSide * 0.5f);
            var ic = Node(ws, "Icon", iconR);
            Rect(ic, "40K_Icon_Discount_Gold", iconR, "Image", QBtn);
            var wt = MenuDraw.Text(ws, WebTextR, WebShopText, Color.white, "Button Text", 34.2f, QBtnText, face: TmpFont.Face.LatinCardBody);
            if (wt != null) wt.SetAutoFitBox(LayoutSpace.Px(WebTextR.W), LayoutSpace.Px(WebTextR.H), 12f, 38f, 12f);   // A305①：base 12
            // 🔴 **2026-10-07（A62 主表 #14）**：原版 `Booster Info Popup > … > WebShop Button > Button Text`
            //   （`'Save More!'`）是 **`折行=0 auto[12~38]`**（判据 = `python 工具/menu_dump.py bundle_menus_assets_all
            //   "Booster Info Popup" --depth 14 --md`，该行 `折行=0`）—— `SetAutoFitBox` 内部会**无条件开折行** ⇒ 显式关掉
            //   （A205：关这一下顺带把版面推下去，否则字段变了、画面没变）。
            if (wt != null) wt.SetWrapping(false);
            MenuDraw.Hit(ws, "Hit", WebShopR, QHit, () =>
                Debug.Log("[BoosterInfo] `WebShop Button`：原版是**打开外部 WebShop（真钱）** —— "
                          + "我们**不做真实经济**（用户 2026-09-17 边界②）⇒ **只出声、不跳转**"), wsQ, "40K_button");
        }

        /// <summary>买（与商店格同一条路：先过传奇确认 → `ShopData.Buy`）。
        /// 🔴 **走开我们那扇 `ShopWindow`**（传奇确认那条闸门在它身上）—— 所以入口把宿主存进 `Host`。
        /// <para>🆕 **2026-10-31（`B106_W44`）：补上原版的「收尾」**。判据（第一权威 = 反编译）=
        /// `BoosterInfoPopup.ProcessPurchase`（ILSpy `cpp2il/out_cpp2il_dev_ilspy/BoosterInfoPopup.cs:331-360`；
        /// `.c` = `decomp_full/BoosterInfoPopup__ProcessPurchase.c`）**前四句逐字**：
        /// `if (loading) return;` → `loading = true;` → `priceDisplayButton.Interactable = false;` → 发起购买；
        /// 成功/失败两个回调都**只** `loading = false` + `refreshCallback`（= `Refresh()`）—— **谁都不 `Close()`**。
        /// ⇒ 收尾 = **价签置灰 + 刷新，窗不关**（我们此前只买了、不置灰）。
        /// 🔶 自己设计（非原版）：置灰走**软禁用**（`SoftDisabled`：灰了仍点得动、点了当场拒绝 + 出声），
        ///    原版是硬禁用 `interactable = false`（点了什么都不发生）—— 与本工程红线「点了必须有反应」冲突 ·
        ///    调度台 2026-10-29 裁定。⚠️ 我们的购买链是**同步**的（原版隔着一次网络往返），所以原版回调里
        ///    那两句 `loading = false` + `Refresh()` 在这里**当帧**落地：失败 ⇒ 清 `loading` + 恢复可点
        ///    （等价于 refresh 之后 `PriceDisplayButton.Setup` 重新判可点那一支）；成功 ⇒ 保持置灰。</para></summary>
        public void Buy()
        {
            BuyCallsForTest++;                                           // 🆕 自检读口：这一下**真的进了购买入口**（把「没点」与「点了没生效」分开）
            // 🆕 2026-12-26（会话443 · B2 A4）：数据层闸 —— 离线不可付（真钱任何档 / unavailable / 未定义）直调 `Buy()` 也不买，
            //   不置 loading、不改价签、不弹窗、不调用真实支付；⛔ 不依赖按钮层硬禁（脚本/旧入口绕过按钮也安全）。
            var offsPre = ShopData.Offers(Page);
            // 🆕 会话444：真实容器货架条在弹窗里**只认带证据的真实报价**（Phase C 账本同 `ShopData.Buy`）。
            //   生产无价 ⇒ 与之前一样：不购买、不扣款、不入库、不进自拟 RollPack。
            //   已拥有时原版 `Open ({n})` 不经过本弹窗的购买钮；本弹窗的价签 `ShownPrice` 为原版 `--` 并硬禁。
            if (offsPre != null && Index >= 0 && Index < offsPre.Length && offsPre[Index].IsRealContainerOffer)
            {
                string cidReal = offsPre[Index].ContainerId;
                if (string.IsNullOrEmpty(cidReal) || !OfflineBoosterPriceBook.HasTradablePrice(cidReal) || !ShopPriceRules.IsPurchasable(offsPre[Index].Price))
                {
                    Debug.LogWarning("[BoosterInfo] 「" + offsPre[Index].Name + "」是真实容器货架条但没有带证据的原版报价（或离线不可付）⇒ "
                                   + "价格闸保持硬禁：不购买、不编价、不扣款、不入库、不进自拟 RollPack");
                    return;
                }
                // 有真报价 ⇒ 落到下方通用链：`Host → ShopTabPage.Buy → BuyRealContainer/DoRealBuy → OfflineShopLedger`。
            }
            if (offsPre != null && Index >= 0 && Index < offsPre.Length && !ShopPriceRules.IsPurchasable(offsPre[Index].Price))
            {
                Debug.LogWarning("[BoosterInfo] 「" + offsPre[Index].Name + "」报价离线不可付（" + offsPre[Index].Price.Status
                               + "，价签 `" + ShownPrice + "`）⇒ 不购买、⛔ 绝不调用真实支付");
                return;
            }
            if (_loading)
            {
                // 原版这一档是 `interactable = false`（点了**什么都不发生**）；我们走软禁用（灰了仍点得动）
                // ⇒ 在这里把「不会再买一次」**说出来**（红线：不许静默失败）。
                Debug.Log("[BoosterInfo] 价签已置灰（原版 `ProcessPurchase` 之后 `priceDisplayButton.Interactable = false`）"
                          + " ⇒ 这一下**不重复购买**");
                return;
            }
            _loading = true;                                             // 原版 `loading = true;`
            if (_buyBtn != null) _buyBtn.SetSoftDisabled(true);          // 原版 `priceDisplayButton.Interactable = false;`
            // 🔴 **判「这次到底买没买到」看拥有数变化，⛔ 不拿返回串判**：`ShopData.PurchaseSucceeded` 只排掉
            //   `越界 / 售罄 / 落盘失败` 三个，而页那一层还会回 `ShopTabPage.BuyOwned`（已拥有）与
            //   `BuyCannotAfford`（买不起）—— 那两个**不在**它的判据里（`PurchaseSucceeded("已拥有")` 回 **true**）
            //   ⇒ 照字符串判会把「被拒绝」当成买到了、价签一直灰着。
            int ownedBefore = ShopData.OwnedOf(Page, Index);
            // ⚠️ `Buy` 在**页**身上（`ShopTabPage.Buy`，传奇确认那道闸门也在那儿）—— 不是窗口身上
            var pg = Host != null ? Host.PageOf(Page) : null;
            if (pg != null)
            {
                Debug.Log("[BoosterInfo] 走商店那条购买链：`" + pg.Buy(Index) + "`");
                if (ShopData.OwnedOf(Page, Index) <= ownedBefore) SettleFailure();   // 原版失败回调：`loading = false` + 刷新
                return;
            }
            Debug.Log("[BoosterInfo] 没有宿主 `ShopWindow`/那一页 ⇒ 直调 `ShopData.Buy`"
                      + "（**不做真实经济**：资源固定 2000（2026-10-24 由 9999 改为 2000）、不扣钱）");
            Debug.Log("[BoosterInfo] " + ShopData.Buy(Page, Index));
            if (ShopData.OwnedOf(Page, Index) <= ownedBefore) SettleFailure();
        }

        /// <summary>原版失败回调那两句（`loading = false` + `refreshCallback`）在本窗的等价物：
        /// 清掉防重入、并把价签**恢复可点**。我们的「刷新」= 下一次 `Build()`（每次 `Open`/`Show` 整棵树重建
        /// ⇒ `_loading` 与 `_buyBtn` 都在那里归零），所以这里不重建、只把两件状态复原。</summary>
        void SettleFailure()
        {
            _loading = false;
            if (_buyBtn != null) _buyBtn.SetSoftDisabled(false);
        }

        // ---------------------------------------------------------- 数据

        /// <summary>`Category` 那一栏 —— **我们拼的**（原版来自服务端 item）。
        /// `Rarity == 4` ⇒ 原文那档 `Legendary Booster Pack`，否则用商品表的 `Type`。</summary>
        public static string CategoryFor(ShopOffer o)
        {
            // 🆕 会话444：真实容器货架条的 `Type` 已是官方类型词（`MenuShop/ShopItemType/BoosterPack` 现取）⇒ 直接显示；fixture 仍按旧规则。
            if (o.IsRealContainerOffer) return o.Type;
            return o.Rarity == 4 ? "Legendary Booster Pack" : o.Type;
        }

        /// <summary>`Descripton` 那一栏 —— fixture 仍用 **prefab 的出厂文本**（见文件头；要换真文案只改这一处）。
        /// 🆕 会话444：真实容器货架条改用**官方说明词条** `Item_Description/BoosterPackExplanation*`（`o.DescriptionTerm`，按家族映射见 BoosterOfferShelf），
        /// 去掉 `<br>`/`<b>` 后按当前语档显示（⛔ 不再把点名 Sautekh 的出厂占位文案套到 11 个真实卡包上）。</summary>
        public static string DescFor(ShopOffer o)
        {
            if (o.IsRealContainerOffer && !string.IsNullOrEmpty(o.DescriptionTerm) && Loc.HasAnyTerm(o.DescriptionTerm))
                return BoosterOfferShelf.CleanOfficialText(Loc.T(o.DescriptionTerm));
            return DescSample;
        }

        /// <summary>`"100/200"` → `0.5`（`ProgressBar` 的填充比例；原版由 `m_Value` 给）。</summary>
        public static float ValueFraction(string counter)
        {
            if (string.IsNullOrEmpty(counter)) return 0f;
            int k = counter.IndexOf('/');
            if (k <= 0) return 0f;
            float a, b;
            if (!float.TryParse(counter.Substring(0, k), out a)) return 0f;
            if (!float.TryParse(counter.Substring(k + 1), out b) || b <= 0f) return 0f;
            return Mathf.Clamp01(a / b);
        }

        /// <summary>把「原版有、我们没做」的两处**当场出声**（红线：不许静默失败）。</summary>
        void HintGaps()
        {
            Debug.Log("[BoosterInfo] ⚠️ 两处如实标注：① `Category`/`Descripton`/保底计数**原版来自服务端 item**"
                      + "（我们用的是**拼的 / prefab 出厂文本 / 出厂占位**）；② `foreground` 与 `Highlight` 的"
                      + "**辉光动画没做**（前者原版空图、后者是 `UIBorderGlow`）。"
                      + " 🔴 2026-10-19（`W57`·TOOL-6 就地订正，铁律 5）：本行原文还有「③ `Tooltip` 的 tooltip 接线做了"
                      + "（悬停出面板）、**正文是空的** —— 词条表在远端 CCD、本地一个 value 都没有 ⇒ 不自己编」——"
                      + "**已过期**：该正文自 `N73`（UI-3，2026-10-19）起 = 官方词条 "
                      + "`MenuShop/BoosterInfo/LegendaryTooltip`（`Loc.T`，见 `TipBody`）。");
        }

        public string Dump()        {
            return "BoosterInfo[" + Page + "/" + Index + "] 「" + ShownTitle + "」· " + ShownCategory
                   + " · " + ShownPrice + " · 保底条填充 " + SliderFillW.ToString("0.0") + "px"
                   + " · 取不到的图 " + MissingArt.Count + " 张"
                   // A315：主图那颗 `BlinkGraphic`（接上了才报，没接就读不到）
                   + " · 主图闪烁 " + (_blink != null && _blink.Bound
                        ? ("时钟 " + _blink.Clock.ToString("F2") + " / t " + _blink.T01.ToString("F2"))
                        : "**没接**");
        }

        // ============================================================ 🆕 2026-10-31（`B106_W44`）：弹窗内购买后的「收尾」
        //
        // 判据（第一权威 = 反编译）→ `Buy()` 头注：原版 `BoosterInfoPopup.ProcessPurchase` 前四句
        //   `if (loading) return;` / `loading = true;` / `priceDisplayButton.Interactable = false;` / 发起购买，
        //   成功与失败的回调**都只** `loading = false` + `refreshCallback`（= `Refresh()`）—— **两个都不 `Close()`**。
        // ⇒ 本窗要补的两样：**价签置灰**（此前没有）与**防重入**（原版 `loading`；我们如果用软禁用，
        //   灰了照样点得动 ⇒ 不加这道闸会**连点连买**，比原版多买）。
        // ⚠️ 新成员按纪律追加在**类尾**（上面 `Dump()` 之后没有任何账的落点）。

        /// <summary>价签那颗命中区上的 `WindowButton`（= 原版 `BoosterInfoPopup.priceDisplayButton`，字段 `+0xA0`）。
        /// 由 `BuildButtons` 每次 `Build()` 重接；`null` = 那一块在视口外没建（`MenuDraw.Hit` 的 `ClipRect`
        /// 早退返回 null）或还在建 ⇒ 不接（那种情况下本来也没有可置灰的钮）。**自检读它**。</summary>
        public WindowButton BuyButtonForTest { get { return _buyBtn; } }
        WindowButton _buyBtn;

        /// <summary>= 原版 `BoosterInfoPopup.loading`（防重入）：`true` 期间再点价签**什么都不做**。
        /// `Build()` 每次归零（= 我们的 `Refresh()` 等价物），`Buy()` 失败时当场清掉（= 原版失败回调那一句）。</summary>
        bool _loading;

        /// <summary>🆕 2026-10-31（`B107_W4`）自检读口：这一扇窗的购买入口**被进入过几次**（`Buy()` 的第一句就 +1，
        /// 早于防重入那道闸 ⇒ 连点两次 = 2）。用途 = 让断言能把「**没点**」（命中区/点击没落到 `onClick` 上）
        /// 与「**点了但没生效**」（进了购买但被拒）分开 —— 只看拥有数变化时这两种是同一个红法。</summary>
        public int BuyCallsForTest { get; private set; }
    }
}
