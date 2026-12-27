// AvatarTab.cs — 玩家档案窗第 2 页：`Avatar Tab`（原版类名 `AvatarTab`）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/档案窗_Avatar与Title页.md` —— §A1 是**层 × 参数**表（工具逐行），
// §A-补 1/2/3 是工具给不了的那部分（`activeSelf` 条件 / 图参数 / **格子怎么排**）。
// 表 = `python 工具/menu_dump.py bundle_menus_assets_all --rt -4150415914498688462 --depth 8 --md`
//
// ---- 🔴 这一页与 `Title Tab` 的差别（同构的那一半**共用一套画法**）----
//   · `Selected Item Panel` 里**不是空的**：装的是 `Avatar Menu Item`（大图预览 + 名字），
//     而 `Title Tab` 那份装的是 `ProfileItemDisplay`（只有图 + 字）。
//   · 多了 `Toggle borde` 这个**活**节点（`AvatarTab.toggleAvatarBorderIcon`）—— 切「显不显示头像边框」。
//     ⚠️ 同一个名字在 `Title Tab` 里是**死节点**（出厂 F、全包无引用）⇒ 别当成一份。
//   · 网格格子 = **`Avatar Item Small`（180×180）**，而 `Title Tab` 用的是 325.9×130 的横条。
//
// ---- 🔴 格子的版式**是真值**（不像 Title 那页得自己挑）----
//   预制体里 `Item Drawer` 底下有**1 个实例** `Avatar Item Small_Ref`（180×180），**它就是 `itemPrefab`**
//   —— 运行期先 `SetActive(false)` 再逐格 `Instantiate`（`AvatarTab__InitializeGameObjects.c:60/152/206`）
//   ⇒ 它的内部结构可以直接照抄（下面 `CellOffsets` 那几行）。出处：普查文件 §A-补 3。
//
// ---- 数据 ----
//   清单来自**原版资产**（469 张可选头像 SO → `Resources/profile_cosmetics.json`），**不是玩家存档**
//   （判据 → `Shell/ProfileData.cs` 文件头）。**显示名是我们从资源名反推的**。
//   ⚠️ 原版预制体里那两个**占位值**记在这里备查（**不画**）：`Avatar Name` 的 `m_text = 'TEST NAME'`。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `Avatar Tab`（`AvatarTab`）。</summary>
    public class AvatarTab : ProfilePage
    {
        public override WindowTabType Type { get { return WindowTabType.ProfileAvatar; } }
        protected override int PageIndex { get { return 1; } }
        public override PxRect PageRect
        {
            get { return new PxRect(PlayerProfileWindow.WideL, PlayerProfileWindow.RedT,
                                    PlayerProfileWindow.ContentR, PlayerProfileWindow.AreaB); }
        }

        // ============================================================ 真值（绝对画布像素 · 左上原点）
        // ⚠️ 页根**两侧各溢 16.33**（真值，正本 §2·1）。

        /// <summary>`Selected Item Panel`：`318.37,292.02 → 587.32,758.89`。</summary>
        const float SelL = 318.37f, SelT = 292.02f, SelR = 587.32f, SelB = 758.89f;
        /// <summary>`Selected Item Panel/Avatar Menu Item`：`318.37,360.15 → 585.45,633.73`。
        /// 挂 `EverguildButton + AvatarDisplay + ItemDrawerComponents`（`AvatarDisplay` 字段
        /// `avatarHolder/avatarImage/avatarName/button/highlight/...`）。</summary>
        const float MiL = 318.37f, MiT = 360.15f, MiR = 585.45f, MiB = 633.73f;
        /// <summary>`Avatar Menu Item/Image Container`：`318.37,360.15 → 585.45,573.73`（267.08×213.58）。</summary>
        const float IcL = 318.37f, IcT = 360.15f, IcR = 585.45f, IcB = 573.73f;
        /// <summary>`Image Container/Highlight`（**选中高亮**）：`318.37,355.60 → 588.79,571.03`。
        /// 图 `Player_Avatar_selected`（256×256）· `preserveAspect`。
        /// 🔴 原版**这一份（大图那份）实际不会亮** —— 两个调用点都写死 `highlight = false`
        /// （`AvatarTab__RefreshDisplays.c:47` 传 `0,0`、`AvatarTab__OnAvatarClick.c:38` 第 4 参 `0`）
        /// ⇒ 我们照实：**只给网格格子用**，大图那份恒关。</summary>
        const float HlL = 318.37f, HlT = 355.60f, HlR = 588.79f, HlB = 571.03f;
        public const string ArtHighlight = "Player_Avatar_selected";
        /// <summary>`Image Container/Border`（**头像边框**）：`318.37,381.51 → 585.45,595.09`。
        /// 图 `Player Profile Border`（256×286）· `preserveAspect`。
        /// ⚠️ **传的必须是导入后的文件名**（下划线版）—— `CardArt.MenuUi` **不做「空格→下划线」转换**，
        /// 写成精灵名 `Player Profile Border` 会**静默取不到**（2026-09-27 就这么红过一条）。
        /// 它由 `Toggle borde` 那个钮控制显隐（`AvatarTab.ToggleAvatarBorder` / `CheckEnableAvatarBorder`）。</summary>
        const float BdL = 318.37f, BdT = 381.51f, BdR = 585.45f, BdB = 595.09f;
        public const string ArtBorder = "Player_Profile_Border";
        /// <summary>`Image Container/Image`（**头像立绘那一层**）：`318.37,357.45 → 585.45,571.03`
        /// —— 这是**布局矩形**（267.08×213.58），**实绘还要 ×2.0**（`ScaleImage`，绕中心放大 ⇒ 实绘 534.16×427.16，
        /// `preserveAspect` 后 427.16²）。🔴 判据 = prefab 的 `m_LocalScale = 2.0`（S5 §①，12/12 实例同值）。
        /// ⚠️ 预制体里这件的 `m_Sprite = 0`（原版运行期由 `AvatarDisplay.avatarImage` 喂）。</summary>
        const float ImL = 318.37f, ImT = 357.45f, ImR = 585.45f, ImB = 571.03f;
        /// <summary>`Avatar Menu Item/Avatar Name`：`303.37,253.13 → 600.45,321.03` ·
        /// TMP 字号 **35** · auto **[15~35]** · 色 **(1, 0.693, 0.00784)**。
        /// ⚠️ 它比父件宽（303.37..600.45 vs 318.37..585.45）—— 真值。</summary>
        const float AnL = 303.37f, AnT = 253.13f, AnR = 600.45f, AnB = 321.03f;
        const float AnPx = 35f, AnAutoMin = 15f;
        static readonly Color NameColor = new Color(1f, 0.693f, 0.00784f, 1f);

        /// <summary>`Select Avatar Button`：`343.49,670.43 → 562.21,736.48` · `UI_Button_Mulligan`（Simple）。</summary>
        const float BtnL = 343.49f, BtnT = 670.43f, BtnR = 562.21f, BtnB = 736.48f;
        const float BtL = 354.25f, BtT = 677.86f, BtR = 550.74f, BtB = 729.05f;
        /// <summary>`Toggle borde`：`343.49,771.43 → 562.21,837.48`（**这一份是活的**）。
        /// ⚠️ 节点名原版就拼成 `borde`（不是 `border`）。文案 `'Toggle Border'`（36 · auto[10~36]，**有 Localize**）。</summary>
        const float TbL = 343.49f, TbT = 771.43f, TbR = 562.21f, TbB = 837.48f;
        const float TbtL = 354.25f, TbtT = 778.86f, TbtR = 550.74f, TbtB = 830.05f;
        public const string ArtButton = "UI_Button_Mulligan";
        /// <summary>词条取样；**`Core/Loc.cs` 表里还没有这个键时就地兜底**（两列 = 官方原文）。
        /// <para>🔴 **2026-10-17（`N37①`）为什么需要它**：`Demo/AvatarMenu/SelectAvatarButton`
        /// **不在 `Core/Loc.cs` 的手写表里**，而本批白名单只允许动 `MenuDeck/CantImportDeck` 那一行
        /// ⇒ 先走本地兜底（中/英两列照官方表；其余 10 语言走 `Loc.Lang13Current` 取官方列）。
        /// 等主对话把这条键补进 `Loc`，本函数**自动改用 `Loc.T`**（判据 = `Loc.HasEntry`）。
        /// ⚠️ **2026-10-19（`N71` 现核）就地订正（铁律 5）**：本段原写「`Loc.T` 只在非中英档才查
        /// 13 语言表」—— **自 2026-10-18（`N80`）起不成立**：`Loc.T` 的第三档现在对**中/英档**也兜
        /// 官方全表（`Core/Loc.cs` 现读 = `Table → bulk → 官方全表 → 缺键`）⇒ 直接 `Loc.T(键)` 也能取到。
        /// 本函数**保留**（缺键时仍有英文兜底；已有调用点行为不变），⛔ 不必改回直接 `Loc.T`。</para></summary>
        static string AvatarButtonTerm(string term, string en, string zh)
        {
            if (Loc.HasAnyTerm(term)) return Loc.T(term);
            if (Loc.Current == AvailableLanguages.Chinese) return zh;
            if (Loc.Current == AvailableLanguages.English) return en;
            string v13 = Loc.Lang13Current(term);      // 其余 10 语言：官方列（缺列回退英文）
            return string.IsNullOrEmpty(v13) ? en : v13;
        }

        /// <summary>`Select Avatar Button/Button Text` 的**上屏文案** —— 🆕 **2026-10-17（`N37①`）起走官方词条**
        /// （上屏经 `AvatarButtonTerm`：Loc 表里有键走 `Loc.T`、没有就照官方两列兜底）。
        /// <para>🔴 **原版 prefab 这颗没有 `Localize`/`mTerm`**（2026-10-17 逐组件现读：三个
        /// `m_text = "Selecionar"` 的节点上只有 TMP + `EverguildTextMeshPro` + `EverguildButtonMaterialModifier`，
        /// **没有任何带词条字段的组件**）⇒ 原版 prefab 里占位就是葡语 `Selecionar`、没有本地化接线。</para>
        /// <para>✅ **2026-10-19（`W57`）全包普查复核（独立重做，铁律 5·c）**：`bundle_menus_assets_all`
        /// 里 `m_text = 'Selecionar'` 的 TMP 共 **3 颗**（`Player Profile Window/…/Avatar Tab/Selected Item
        /// Panel/Select Avatar Button/Button Text` · `…/Title Tab/…` 同名节点 · `Profile Cosmetic Tab/…`），
        /// 三颗的 GameObject 上 `Localize` 组件数 = **0**；同包 `mTerm = Demo/AvatarMenu/SelectAvatarButton`
        /// 的 `Localize` = **0 条** ⇒ 「prefab 无 mTerm」坐实（不是「翻了一个包没找到」）。</para>
        /// <para>官方表里有键 `Demo/AvatarMenu/SelectAvatarButton` = `Select` / `选择` ⇒ **接它**
        /// （比葡语占位更接近玩家看到的成品）。⚠️ **「原版用的就是这条键」是【推断】**：
        /// prefab 无 `mTerm` 可依 —— ⛔ 别写成「原版就是这条键」。</para></summary>
        public const string BtnLabelTerm = "Demo/AvatarMenu/SelectAvatarButton";
        /// <summary>原版 prefab 出厂原文（葡语占位 `Selecionar`）—— ⛔ 不上屏，只留作判据。</summary>
        public const string BtnLabelFactory = "Selecionar";
        /// <summary>🔴 **2026-10-18（`W22`）**：`Toggle borde/Button Text` 的**官方词条键** ——
        /// **判据是 prefab 自己**（不是猜的）：`Avatar Tab/Selected Item Panel/Toggle borde/Button Text`
        /// 那件 GameObject 上挂的 `Localize` 组件 `mTerm = "Demo/AvatarMenu/ToggleBorder"`。
        /// <para>读法/实例（三颗同族 `Toggle borde` 逐颗按 pid 现读，`mTerm` **全同**）：
        /// `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-6561044466830837198.json`（**Avatar Tab** · 本页用的这颗）·
        /// `MonoBehaviour_-2955158983638475911.json`（`Profile Cosmetic Tab`）·
        /// `MonoBehaviour_-9170721748395918798.json`（`Title Tab` —— 那页的 `Toggle borde` 是**死节点**，我们不建）。
        /// 三颗的 `m_Script.m_PathID = 8610481073976370760`（= `Localize`），组件表里与 TMP 并列。</para>
        /// <para>官方 13 语言表（`Resources/official_loc_13lang.json` 现读，键在索引 **5907**）=
        /// `Toggle Border` / **`切换边框`**（13 列**全非空**：es `Alternar Borde` · ru `Переключить рамку` · …）。</para>
        /// <para>⚠️ 这条键**不在手写 `Loc.Table` 里**（`Loc.HasEntry` = false，本批白名单也不允许动 `Core/**`），
        /// 但 `Loc.T` 自 **2026-10-18（`N71`）** 起在「`Table` → bulk → **官方全表**」的第三档会兜到它
        /// ⇒ 中/英/其余 10 语言**四档都能取到**（⛔ 别写死中文、⛔ 别在本文件再抄一份本地兜底）。</para></summary>
        public const string ToggleBorderTerm = "Demo/AvatarMenu/ToggleBorder";
        /// <summary>原版 prefab 那颗 TMP 的**出厂原文**（`'Toggle Border'`）—— ⛔ 不上屏，只留作判据
        /// （与 `TtlLabelFactory` / `BtnLabelFactory` 同口径；上屏走 `Loc.T(ToggleBorderTerm)`）。</summary>
        public const string ToggleBorderLabel = "Toggle Border";

        /// <summary>`Item Display Panel` + 它的三件（与 `Title Tab` 逐位相同 —— 同一套壳）。</summary>
        const float DisL = 632.79f, DisT = 210.69f, DisR = 1701.49f, DisB = 868.61f;
        const float TtlL = 654.16f, TtlT = 147.51f, TtlR = 1166.61f, TtlB = 210.70f;
        const float TtlPx = 35f, TtlAutoMin = 18f;
        /// <summary>`Select Item` 的**出厂原文**（原版 prefab 那颗 TMP 的 `m_text = "Select your avatar"`）。
        /// 🔴 **2026-10-17（`A1756`）起上屏走词条** `Demo/AvatarMenu/SelectAvatar`
        /// （官方两列 = `Select your avatar` / `选择你的头像`；同值键还有 `PlayerProfile/SelectAvatarTip`）
        /// ⇒ ⛔ 别再把这个常量直接印到界面上。
        /// ✅ **2026-10-18（W18）判据已坐实**（不再是「同值推断」）：该件 GameObject 上的 `Localize`
        /// 组件 `mTerm = "Demo/AvatarMenu/SelectAvatar"`（读法同 `TitleTab.TtlLabelTerm` 那段注释；
        /// 文件 = `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_3351280201059105330.json`）。</summary>
        public const string TtlLabelFactory = "Select your avatar";
        public const string ArtPanel = "UI_Deck_Information_submenu_Back";
        public static readonly Vector4 PanelBorder = new Vector4(18f, 18f, 18f, 18f);
        const float VpL = 654.16f, VpT = 210.69f, VpR = 1680.12f, VpB = 855.46f;
        /// <summary>🆕 **2026-10-04：这个 `Scroll Rect` 上 `RectMask2D.m_Softness` 的原版真值 = (0,50)**
        /// —— **纵向** 50px 渐隐带（x 是硬边）。
        /// 🔴 判据（`d:/4/_tmp_view/q1_rm2d.txt:221-222`）：
        /// `Player Profile Window/Menu Area/Tab  Area/Tab Content/Avatar Tab/Item Display Panel/Scroll Rect`
        /// soft = **(0,50)**。⚠️ 同一扇窗的 `Trophies Tab/Scroll/Viewport` 与
        /// `Ranking Tab/AllFactions/scroll rect/viewport` 是 **(0,0)** —— **逐页不同，别互推**（铁律 5·c）。
        /// ⚠️ 机制与代价 → `MenuDraw.ApplySoftEdges`。</summary>
        static readonly Vector2 VpSoft = new Vector2(0f, 50f);
        /// <summary>`Item Drawer`（内容容器）：宽 **1044.65**（比视口宽 18.69 ⇒ 两侧各溢 9.35）。
        /// `GridLayoutGroup`：`cellSize **180×180**` · `spacing **(25,50)**` · `padding L13 T40` ·
        /// `UpperLeft` 起、水平优先。**5 列**（`floor((1044.65−13+25)÷205)`）。</summary>
        const float GridL = 654.16f, GridT = 210.70f, GridW = 1044.65f;
        const float CellW = 180f, CellH = 180f, GapX = 25f, GapY = 50f, PadL = 13f, PadT = 40f;

        // ---- 格子内部（**相对格子左上角**的偏移；出处：普查文件 §A-补 3 的 `Avatar Item Small_Ref` 那几行）----
        // 🔴 `Avatar Name` 落在**格子之外**（y 180..221.31）—— 正好插进 `GridLayoutGroup` 留的 **50px 行距**里。
        //    别把它「修正」回格子内。
        const float CImgL = 0f, CImgT = 0f, CImgR = 180f, CImgB = 142.63f;          // Image Container（布局矩形）
        // ⚠️ **2026-10-24（E18）就地订正（铁律 5）**：`CHlB` 原来写的是 **144.49**，那是这一件的
        //   **高**、不是「距格子顶的下边偏移」（错因：抄表时把 `尺寸` 列当成了 `底边` 列）。
        //   实据 = `资料/普查产出_0927/档案窗_Avatar与Title页.md:57` 的绝对框
        //   `667.16,247.17→850.50,391.65`，减去格子左上 `667.16,250.70` ⇒ **0,−3.53 · 183.34,140.95**
        //   （高 = 140.95 + 3.53 = **144.48** ≈ 那条表的 144.49 ✓ 自洽）。
        //   ⇒ 改前那面**选中金框比原版高 3.53px**（上下各多 1.77），放大 ×1.9 之后会变成 6.7px —— 顺手改掉。
        const float CHlL = 0f, CHlT = -3.53f, CHlR = 183.34f, CHlB = 140.95f;       // Highlight（**出厂 T**；布局框，实绘 ×1.9）
        const float CBdL = 0f, CBdT = 14.26f, CBdR = 180f, CBdB = 156.89f;          // Border（布局框，实绘 ×1.25）
        const float CArtL = 0f, CArtT = -2.70f, CArtR = 180f, CArtB = 139.93f;      // Image 立绘（布局框，实绘 ×2.0）
        const float CNmL = 0f, CNmT = 180f, CNmR = 180f, CNmB = 221.31f;            // Avatar Name（**出厂 F**）
        const float CNmPx = 36f, CNmAutoMin = 12f;

        // ============================================================ 🔴 三层的 `m_LocalScale`（实绘放大）
        // **上面那四组是【布局矩形】**（`RectTransform` 的 anchor/pos/sizeDelta 算出来的框，一个像素都不动）；
        // 原版真正画出来的框 = **布局矩形绕自己的 pivot (0.5,0.5) 再乘下面这三个倍数**。
        //
        // 🔴 **判据（第一权威 = prefab 的 `RectTransform.m_LocalScale`，2026-10-24 由只读代理 S5 逐颗读出）**：
        //   `资料/普查产出_1024b/S5_头像组装.md` §① 的表 + 「**12/12 个 `AvatarDisplay` 实例全同** ⇒ 系统级真值」。
        //   · 头像 `Image`（= `AvatarDisplay.avatarImage`）  × **2.0**
        //   · 框  `Border`（= `AvatarDisplay.avatarHolder`） × **1.25**
        //   · 高亮 `Highlight`（选中光晕，图 `Player_Avatar_selected`） × **1.9**
        //   ⚠️ `AvatarDisplay__ChangeAvatar.c:57` / `__ChangeBorder.c:50` **只 `set_sprite`、不碰 scale**
        //     ⇒ 倍数**全在 prefab 里**，运行期不会变（不是「运行时按状态改」的那一类，铁律 5·c）。
        //   ⚠️ 同族的第二份独立证据（**小号 `Avatar Item Small`**，即 `ProfileTab` / `RankedTab` 那两格）：
        //     `Editor/BattleScene.cs:24532`（A1512）逐字写着「`Border`（自己 `m_LocalScale 1.25`）」
        //     与「`Image`（自己 `m_LocalScale 2.0`）」—— 与这里同值。
        //   ⚠️ 第三份（**顶栏那颗 `Avatar Item Small`**，另一个 build 点）：`Shell/TopBar.cs` 的 `BuildTopAvatar`
        //     从**场景** prefab 独立推出同一个结论（`Image m_LocalScale = 2.0` / `Border ×1.25`），
        //     且按它与原版实拍逐点比对过（2026-09-27）—— 三处同值，⛔ 别再「按截图缩小它」。
        //
        // 🔴 **为什么必须放大（用户 2026-10-24 的原话：「头像框里面的头像应该更大，甚至超出头像框」）**：
        //   头像 sprite 是 **512² 画布 + 自带透明边**（≈ 主流款 alpha bbox 288×384，左右各留 108px）⇒
        //   放大 2.0 之后**可见内容宽 285.26×288/512 = 160.46**，而框（PA 内接后）宽 **159.59**
        //   ⇒ **1.006×（几乎等宽）**、头顶**戳出框顶**（原版 y −40.59 vs 框顶 −3.57 ≈ 37px）。
        //   ⛔ **不放大**时可见内容只有 **80.23** 宽 = 框宽的 **0.628×** —— 正是用户说的「缩小在里面」。
        //   ⛔ **别改用 `localScale`**：本工程惯例是**把倍数乘进矩形**（先例 `Shell/BoosterInfoPopup.cs:626`
        //     的 `51.88f * iconScl`），`MenuDraw.SetPxSize` 那条路不写 `localScale`。
        public const float ScaleImage = 2.0f, ScaleBorder = 1.25f, ScaleHighlight = 1.9f;

        /// <summary>把一个**布局矩形**绕它自己的中心放大 —— 原版 `m_LocalScale`（pivot = `(0.5,0.5)`）的几何效果。
        /// <para>🔴 **本批唯一实现**（`ProfileTab` / `RankedTab` 那两格也转调这里）：本批白名单只允许动
        /// `AvatarTab` / `ProfileTab` / `RankedTab` 三份 ⇒ 先寄在 `AvatarTab` 上；等 `ProfilePage`（三页的公共底座）
        /// 可写时应收口到那里，⛔ 别在第三处再抄一份（同规则两处写 = 迟早不一致）。</para>
        /// <para>判据 = uGUI：`pivot` 处的点不动、其余按 `scale` 线性摊开（`Transform.localScale` 的语义）。</para></summary>
        public static PxRect ScaleAboutCenter(PxRect r, float s)
        {
            if (Mathf.Approximately(s, 1f)) return r;
            float cx = (r.x1 + r.x2) * 0.5f, cy = (r.y1 + r.y2) * 0.5f;
            return new PxRect(cx + (r.x1 - cx) * s, cy + (r.y1 - cy) * s,
                              cx + (r.x2 - cx) * s, cy + (r.y2 - cy) * s);
        }

        MenuScroll _scroll;
        Transform _grid;
        Label _bigName;          // 大图那份的 `Avatar Name`
        ImageQuad _bigArt, _bigHighlight;
        Label _btnLabel;         // `Select Avatar Button > Button Text`
        WindowButton _btnHit;
        readonly List<ImageQuad> _cellArt = new List<ImageQuad>();
        readonly List<ImageQuad> _cellHl = new List<ImageQuad>();
        /// <summary>每个建出来的格子对应**清单里的第几条**（换选中时要按它点亮对的那一格）。</summary>
        readonly List<int> _cellIdx = new List<int>();
        // 🆕 会话445 · SHELL-D4-007：大图预览的 `AvatarDisplay.ToggleLock` 等价开关（只作用于非 TMP 图形件；见类尾 `ApplyBigPreviewLock`）。
        ImageQuadMaterialModifier _bigArtMod, _bigBorderMod, _bigHlMod;

        /// <summary>🆕 2026-10-22（P1）：**预览**的那一张（点格子只改它；`Select` 钮才写 `ProfileData.AvatarIndex`）。
        /// 原版 = `AvatarTab.currentItem`（`OnAvatarClick` 写）+ `OnOpen` 里用 `PlayerAvatarItem` 重设
        /// （`AvatarTab__RefreshDisplays.c` 末尾那一路）。</summary>
        public int PreviewIndex = 0;
        /// <summary>已装备的那一张（= `ProfileData.AvatarIndex`，全工程唯一一份）。</summary>
        public int Equipped { get { return ProfileData.AvatarIndex; } }

        /// <summary>格子左上（**内容坐标**，未加滚动偏移）。`GridLayoutGroup` 的 UpperLeft + 水平优先。</summary>
        public static void CellXY(int col, int row, out float x, out float y)
        {
            x = GridL + PadL + col * (CellW + GapX);
            y = GridT + PadT + row * (CellH + GapY);
        }

        /// <summary>一屏列数（5）—— 自检要断它。</summary>
        public static int Columns
        {
            get { return Mathf.Max(1, Mathf.FloorToInt((GridW - PadL + GapX) / (CellW + GapX))); }
        }

        protected override void Build()
        {
            // 🆕 2026-10-22（P1）：**先**定预览项（原版 `RefreshDisplays` 也是先取 `PlayerAvatarItem` 再刷大图）
            PreviewIndex = Mathf.Clamp(ProfileData.AvatarIndex, 0, Mathf.Max(0, Avatars.Count - 1));
            // ---- ① `Item Display Panel`（与 `Title Tab` 逐位相同的那套壳）----
            var disp = Node("Item Display Panel", new PxRect(DisL, DisT, DisR, DisB));
            Nine(disp, ArtPanel, new PxRect(DisL, DisT, DisR, DisB), PanelBorder, "Background", 0);

            var vp = new PxRect(VpL, VpT, VpR, VpB);
            var scrollNode = Node(disp, "Scroll Rect", vp);
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：裁切状态**长在视口节点上**（= 原版那个 `RectMask2D`）。
            //    ⚠️ **本页没有 `Viewport` 节点** —— 视口矩形是建在 `Scroll Rect` 这一层上的
            //    （原版树是 `Item Display Panel/Scroll Rect/Viewport/Item Drawer`；我们少了中间那层，
            //    见 A435 迁移表 §二·A 注①）。⇒ 走注①那条**【低风险】路**：把 `ViewportClip` **直接挂在
            //    现成的 `Scroll Rect` 节点上**（它的 rect 本来就是视口矩形，`FindAbove` 从 `Item Drawer`
            //    走一级就命中）—— **零结构改动**。
            //    ⛔ **别顺手插一层 `Viewport`**：那会挪 `Item Drawer` 的父节点（`Editor/MainMenuScene.cs`
            //    有一条量**世界坐标**的断言，插层后要逐字复核）—— 那是另立的账，不是本次迁移。
            //    参数：`padding = (0,0,0,0)`（原版 `Scroll Rect` 那个 `RectMask2D` 实读）
            //    · `softness = VpSoft = (0,50)`（同一份判据 → 上面 `VpSoft` 那段注释）。
            var vc = scrollNode.gameObject.AddComponent<ViewportClip>();
            vc.padding = Vector4.zero;
            vc.softness = new Vector2Int((int)VpSoft.x, (int)VpSoft.y);
            // 🔴 **2026-10-18（A840 · S1）**：补一句 `CaptureNow()` —— 把**刚写进这个节点的那个矩形**记成基准
            //   （= 框的中心那一帧，口径 → `ViewportClip` 文件头 §①）。⛔ 少了它，这个视口**逐位回落到旧写法**
            //   （实时反推 + `LiveDerivations`）：本页整块面板被挪过之后，框与被比矩形就**不在同一帧**。
            //   ⚠️ **必须在这里调**（`AddComponent` 之后、`BuildRows` 之前）：`MenuDraw.ApplyPxRect` 写矩形时
            //   组件还不存在（那一句的穿透写在 `ApplyPxRect` 尾）—— 同 `ViewportClip.Hang` 里那句
            //   `vc.SetBaseRect(r)` 的位置理由（`CardPresentation/Shell/ViewportClip.cs`）。⛔ 别改成 `OnEnable` 里自动抓（文件头 `CardPresentation/Shell/ViewportClip.cs` 明令）。
            vc.CaptureNow();
            _scroll = NewScroll(vp, GridW, 0f, true, 50f);   // 原版 `Avatar Tab/Item Display Panel/Scroll Rect` = 50（D_N29）
            // 🔴 **2026-10-13（A465 · W-A435己）**：构建循环那一行（`BuildRows` 里
            //   `if (!_scroll.Intersects(r)) continue;`）从今天起读**同一颗节点**的状态
            //   （`MenuScroll.Intersects` 走 `ClipNode.State.RenderClip`）—— 那颗节点就是上面
            //   `scrollNode`（本页没有 `Viewport` 层，`ViewportClip` 直接挂在 `Scroll Rect` 上，见上）。
            //   ⚠️ 今天两值同（节点框 = `vp`、`padding` 全 0）⇒ **逐个位不变**。
            _scroll.ClipNode = vc;
            // 🔴 **滚轮要能重画**：`MenuScroll` 只改 `Offset`，**画是调用方的事** ——
            //    不接这个回调 = 滚轮转了、格子一个都不动（**静默失败**，2026-09-27 修）。
            //    接法照 `ForgeTab.BuildRewardCells` / `CollectionWindow.RebuildCardsCells` 那条已有的路。
            _scroll.OnChanged = RebuildRows;
            _grid = Node(scrollNode, "Item Drawer", new PxRect(GridL, GridT, GridL + GridW, GridT));

            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：原来这里是「`Clip = vp; ClipSoftness = VpSoft;`
            //    → `BuildRows()` → `Clip = null; ClipSoftness = Vector2.zero;`」那一对 —— **整对删掉**
            //    （裁切状态已迁到 `Scroll Rect` 节点上，见上面那一段）。留着它 = 形参永远非空 ⇒
            //    `Resolve` 走第 1 支 ⇒ **节点一个像素都不生效**（静默，唯一痕迹 = `NodeShadowedByParam`）。
            BuildRows();

            // 🔴 **A406（2026-10-12）逐站实读**：`Avatar Tab/Item Display Panel/Select Item`
            //   原版 `auto[18.0~35.0] 基准=26.1` ⇒ 上限 35（= 标称）· base **26.1**。判据 =
            //   `python 工具/menu_dump.py bundle_menus_assets_all "Player Profile Window" --depth 25 --md`。
            // 🔴 **A1024③（2026-10-17）换面**：本页只有**大图那颗** `Avatar Name` 是 `Asar-Regular SDF`
            //    （判据 = `menu_dump … "Player Profile Window"` 的 `Selected Item Panel ▸ Avatar Menu Item ▸ Avatar Name`）；
            //    `Select Item` / 两个 `Button Text` / 格子里的 `Avatar Name` 全是 **Pragati** ⇒ `LatinCardBody`。
            Text(disp, Loc.T("Demo/AvatarMenu/SelectAvatar"), new PxRect(TtlL, TtlT, TtlR, TtlB), Color.white, "Select Item",
                 TtlPx, 3, autoFit: true, autoMinPx: TtlAutoMin, alignLeft: true, wrap: true,
                 autoMaxPx: 35f, basePx: 26.1f, face: TmpFont.Face.LatinCardBody);

            // ---- ② `Selected Item Panel`：当前选中的头像（大图 + 名 + 两个钮）----
            var sel = Node("Selected Item Panel", new PxRect(SelL, SelT, SelR, SelB));
            var big = Node(sel, "Avatar Menu Item", new PxRect(MiL, MiT, MiR, MiB));

            var ic = Node(big, "Image Container", new PxRect(IcL, IcT, IcR, IcB));
            // 🔴 `Highlight` 挂在 **`Image Container`** 下（不是 `Avatar Menu Item` 下）—— 照原版树。
            //    大图这份**恒关**（见常量注释）。
            // 🔴 **2026-10-24（E18）**：三层都按原版 `m_LocalScale` **绕各自布局矩形的中心放大**
            //    （头像 ×2.0 / 框 ×1.25 / 高亮 ×1.9 —— 判据与理由见 `ScaleImage` 那一段常量注释）。
            _bigHighlight = Rect(ic, ArtHighlight, ScaleAboutCenter(new PxRect(HlL, HlT, HlR, HlB), ScaleHighlight),
                                 "Highlight", 4, null, true);
            if (_bigHighlight != null) { _bigHighlight.gameObject.SetActive(false); _bigHlMod = ImageQuadMaterialModifier.Attach(_bigHighlight); }
            // ⚠️ **别用 `Rect(ic, null, …)`** —— `CardArt.Solid()` 是**不透明白块**，会变成面板正中一大块白。
            //    没有图就**不建**（`CosmeticRect` 取不到时返回 null）。
            // 🔴🔴 **2026-10-18（W18）画序订正（铁律 5）**：原来是 `Highlight 4 → Image 4 → Border 5`
            //    —— **立绘被边框压住**，而 `Player_Profile_Border` 的中心是**不透明黑**
            //    （实测 RGBA `(0,0,0,255)`）⇒ 大图那块整片黑、头像一张看不见（用户 2026-10-18 真机点名）。
            //    原版兄弟序 = **`Highlight → Border → Image`**（`Image` 最后 = 画在最上面）
            //    ⇒ 队列必须是 `Highlight 4 < Border 5 < Image 6`。同族先例（已收口）：
            //    `ProfileTab.L_ArtOverFrame` / `RankedTab.L_ArtOverFrame` / `TopBar.QBarAvatarFrame<QBarAvatar`。
            WarnIfAvatarMissing(Avatars.Count > 0 ? Avatars[PreviewIndex].Art : null);
            _bigArt = CosmeticRect(ic, Avatars.Count > 0 ? Avatars[PreviewIndex].Art : null,
                                   ScaleAboutCenter(new PxRect(ImL, ImT, ImR, ImB), ScaleImage), "Image", 6);
            if (_bigArt != null) _bigArtMod = ImageQuadMaterialModifier.Attach(_bigArt);
            _bigBorder = Rect(ic, BorderArtName(), ScaleAboutCenter(new PxRect(BdL, BdT, BdR, BdB), ScaleBorder), "Border", 5, null, true);
            if (_bigBorder != null) _bigBorderMod = ImageQuadMaterialModifier.Attach(_bigBorder);   // 🆕 C4：存下来 —— 原版 `AvatarDisplay.avatarHolder`，每次 `Initialize` → `ChangeBorder` 都重设 sprite（见类尾 `ChangeBorder`）
            // 🔴 **2026-10-07（A62 子表 A · A28）**：原版 `Avatar Tab > Selected Item Panel > Avatar Name`
            //   （`'TEST NAME'`）是 **`折行=0 auto[15~35]`**（判据 = `md "Player Profile Window" --depth 25 --md`）
            //   ⇒ `SetAutoFitBox` 内部会无条件开折行 ⇒ 显式关掉（A205：关这一下顺带把版面推下去）。
            // 🔴 **A406**：`Avatar Tab/Selected Item Panel/Avatar Menu Item/Avatar Name`
            //   原版 `auto[15.0~35.0] 基准=36.0` ⇒ 上限 35（= 标称）· base **36.0**（同一条 dump）。
            _bigName = Text(big, "", new PxRect(AnL, AnT, AnR, AnB), NameColor, "Avatar Name",
                            AnPx, 6, autoFit: true, autoMinPx: AnAutoMin, alignLeft: false, wrap: false,
                            autoMaxPx: 35f, basePx: 36f, face: TmpFont.Face.LatinUi);
            if (_bigName != null) _bigName.SetWrapping(false);

            // 两个钮：**图和文字都挂在钮节点【里面】**（照原版树：`Select Avatar Button > Button Text`）
            var btn = Node(sel, "Select Avatar Button", new PxRect(BtnL, BtnT, BtnR, BtnB));
            var selQ = Rect(btn, ArtButton, new PxRect(BtnL, BtnT, BtnR, BtnB), "Image", 7);
            // 🔴 **A62 · A29**：原版 `Button Text`（`'Selecionar'`）是 **`折行=0 auto[10~36]`** ⇒ 关掉。
            // 🔴 **A406**：`Avatar Tab/Selected Item Panel/Select Avatar Button/Button Text`
            //   原版 `auto[10.0~36.0] 基准=12.0` ⇒ 上限 36（= 标称）· base **12.0**。
            // 🔴🔴 **2026-10-23（P5）画序订正：字必须**严格**排在底图之上（`Q+8` > 底图 `Q+7`）** ——
            //   实拍（`_tmp_view/menu/11_档案窗_头像页.png`）那颗钮**一个字都没有**，而同页的
            //   `Toggle borde`（同一套写法）中文正常。两者的唯一差别 = 这颗钮此刻是 **`interactable = false`**
            //   ⇒ `WindowButton.RefreshGray` 把底图材质换成 `Everguild/UI/Greyscale`（一份**新材质**）。
            //   改前字与底图**同为 `Q+7`**：同队列的透明件按「到相机距离」排（CLAUDE.md §三），
            //   距离相等时由材质当决胜键 —— 换灰材质那一下就把顺序翻了过来 ⇒ 底图盖住字。
            //   **判据**：① 同一颗钮在**头衔页**（那颗钮当时**没变灰**）中文正常（`_p5_title_btn.png`）；
            //            ② 参考图 `账户-头像参考图.png` 里原版**灰钮上照样印白字「正在使用」**；
            //            ③ 原版 prefab 的 `Button Text` 是 `Select Avatar Button` 的**子件**（永远画在 Image 之上）。
            //   ⛔ 别改回同队列：那等于把「字在不在」交给材质决胜键（静默、且只在变灰时才现形）。
            var selTx = Text(btn, ButtonLabel(), new PxRect(BtL, BtT, BtR, BtB), Color.white, "Button Text",
                             CNmPx, 8, autoFit: true, autoMinPx: 10f, alignLeft: false, wrap: false,
                             autoMaxPx: 36f, basePx: 12f, face: TmpFont.Face.LatinCardBody);
            if (selTx != null) selTx.SetWrapping(false);
            _btnLabel = selTx;
            // 🆕 A17：原版 `Avatar Tab>Selected Item Panel>Select Avatar Button` 是 SpriteSwap（普查 §块 5 第 8 行）
            // ⚠️ 命中区顺延到 `Q+9`（原 `Q+8` 与字同号）—— 那颗 quad 是**透明**的，抬一号只为不留新的同号并列。
            var selHit = Hit(sel, "SelectHit", new PxRect(BtnL, BtnT, BtnR, BtnB), 9, OnSelectClicked, selQ, ArtButton,
                clickCue: WindowSounds.SelectAvatarCue);
            _btnHit = selHit != null ? selHit.GetComponent<WindowButton>() : null;

            var tbn = _toggleBorderNode = Node(sel, "Toggle borde", new PxRect(TbL, TbT, TbR, TbB));
            var tbQ = Rect(tbn, ArtButton, new PxRect(TbL, TbT, TbR, TbB), "Image", 7);
            // 🔴 **A62 · A30**：原版 `Toggle borde > Button Text`（`'Toggle Border'`）**`折行=0 auto[10~36]`** ⇒ 关掉。
            // 🔴 **A406**：`Avatar Tab/Selected Item Panel/Toggle borde/Button Text`
            //   原版 `auto[10.0~36.0] 基准=12.0` ⇒ 上限 36 · base **12.0**（与上面那颗**同值但是两棵、各读过一次**）。
            // 🔴 **2026-10-18（`W22`）**：文案**走官方词条**（原版这颗 `Localize.mTerm = "Demo/AvatarMenu/ToggleBorder"`，
            //   官方两列 `Toggle Border` / `切换边框`）—— 改前写死 `ToggleBorderLabel` 英文 ⇒ **中文档下这颗仍是英文**
            //   （用户 2026-10-18 第六轮真机截图点名）。⛔ 别再直接印常量。
            // 🔴 **2026-10-23（P5）**：与上面那颗钮同一条画序纪律 —— 字 `Q+8` **严格**在底图 `Q+7` 之上
            //   （这颗钮今天不变灰、所以改前「碰巧对」；它的队列关系与上面那颗**逐位同形**，
            //    留成同号就是留一颗同类的雷）。理由与实拍判据 → 上面 `Select Avatar Button` 那段。
            var tbTx = Text(tbn, Loc.T(ToggleBorderTerm), new PxRect(TbtL, TbtT, TbtR, TbtB), Color.white, "Button Text",
                            CNmPx, 8, autoFit: true, autoMinPx: 10f, alignLeft: false, wrap: false,
                            autoMaxPx: 36f, basePx: 12f, face: TmpFont.Face.LatinCardBody);
            if (tbTx != null) tbTx.SetWrapping(false);
            // 🆕 A17：`Toggle borde` 同族（普查 §块 5 第 9 行）；命中区 `Q+9`（同上面那条理由）
            Hit(sel, "BordeHit", new PxRect(TbL, TbT, TbR, TbB), 9, ToggleBorder, tbQ, ArtButton,
                clickCue: WindowSounds.SelectAvatarCue);

            Refresh();
        }

        /// <summary>格子。原版 = `Instantiate(itemPrefab, contentHolder)` 对**过滤后的全表**逐张生成
        /// （`AvatarTab__InitializeGameObjects.c:140-160`，`:152` 是那句 `Instantiate`）——**没有任何视口判据**。
        /// 🔴 **2026-10-25（D7 · 铁律 5）**：本方法原来有一句 `if (!_scroll.Intersects(r)) continue;`
        /// （「一屏只建看得见的那些」= **我们自加的口径**，注释还自陈过）—— **已删**：原版逐格建。
        /// 视口外的格子由 `ViewportClip`（`RectMask2D` 的等价物）裁掉，⛔ 不再靠「不建」来省。
        /// ⚠️ 代价如实记：本页 469 格 ⇒ 每格都建（真机首开略慢）；「不建」是偏离，不是优化（照原版优先）。</summary>
        void BuildRows()
        {
            var items = Avatars;
            // 🆕 2026-12-26（会话440）：显示顺序走原版视图（`ProfileData.AvatarViewIndices`：全解锁夹具下 = cardArmy 升序 + 同阵营
            //   catalog `ord` 升序）；`items` 仍是规范表（下标 = `AvatarIndex`/旧存档兼容）。`view[i]` = 第 i 个显示格对应的规范下标。
            string equippedId = items.Count > 0 ? items[Mathf.Clamp(ProfileData.AvatarIndex, 0, items.Count - 1)].Id : null;
            // 会话445 · SHELL-D4-007：解锁探针接进产品路径（默认 null = 离线全解锁不变；自检注入部分拥有夹具才出现锁格）。
            var view = ProfileData.AvatarViewIndices(ProfileData.UnlockProbeOverrideForTest, equippedId, null);
            int n = view.Count, cols = Columns;
            int rows = n == 0 ? 0 : (n + cols - 1) / cols;
            float contentH = rows == 0 ? 0f : PadT + rows * CellH + (rows - 1) * GapY;
            _scroll.ContentX2 = GridT + contentH;
            // 🔴 2026-11-03（B128 · 界面-P-07）：第一可见行 —— 每格画序按「可见行档 × 列」算，判据见类尾 `QCellOrderBase`
            int firstRow = Mathf.Max(0, Mathf.FloorToInt((VpT + _scroll.Offset - (GridT + PadT)) / (CellH + GapY)));

            _cellArt.Clear(); _cellHl.Clear(); _cellIdx.Clear();
            for (int i = 0; i < n; i++)
            {
                int canonical = view[i];               // 规范下标（= `Avatars` 位置 = 旧存档 `AvatarIndex` 语义）
                var item = items[canonical];           // ← 本格真正显示的那一条（⛔ 不是 `items[i]`）
                // 原版 `AvatarTab.IsAvatarLocked(avatar) = (id != PlayerAvatarID) && !avatar.IsUnlocked`：当前已装备永不算锁格；
                // 其余未解锁（Show5 可见但没拥有）⇒ `AvatarDisplay.ToggleLock(true)`。全解锁默认下恒 false。
                bool isEquippedCell = canonical == ProfileData.AvatarIndex;
                bool cellLocked = !isEquippedCell && !ProfileData.IsAvatarUnlocked(item);
                int col = i % cols, row = i / cols;
                int slot = Mathf.Clamp(row - firstRow, 0, QCellOrderSlots - 1);
                int qCell = QCellOrderBase + (slot * cols + col) * QCellOrderLayers - Q;
                float x, y; CellXY(col, row, out x, out y);
                var r = _scroll.Shift(new PxRect(x, y, x + CellW, y + CellH));
                // 🔴 **子件一律从偏移后的 `r` 起算**（`ox/oy` = 这一格**在屏幕上**的左上角）。
                //    拿未偏移的 `x/y` 摆子件 = 一滚就「底板走了、图与字没走」（2026-09-27 修，同 `ForgeTab` 的写法）。
                float ox = r.x1, oy = r.y1;

                var cell = Node(_grid, "Avatar Item Small_" + i, r);
                // 子件按**格子内偏移**摆（`Shift` 已经把整个格子搬到屏幕上了）
                // 🔴 **2026-10-24（E18）**：`Image Container` 是**布局框**（不放大）；它底下三层各自放大
                //    （头像 ×2.0 / 框 ×1.25 / 高亮 ×1.9，见 `ScaleImage` 那段常量注释）。
                //    ⚠️ **放大后的框会溢出 `Image Container` / 格子**（原版也溢出：头像实绘 360×285.26
                //    比容器 180×142.63 大一倍）—— 父链上**没有任何 `Mask`**，溢出不裁（判据 = S5 §①
                //    「无任何遮罩」）；**只有滚动视口那层 `RectMask2D` 照常裁边**，与原版一致。
                var ic = Node(cell, "Image Container",
                              new PxRect(ox + CImgL, oy + CImgT, ox + CImgR, oy + CImgB));
                var hl = Rect(ic, ArtHighlight,
                              ScaleAboutCenter(new PxRect(ox + CHlL, oy + CHlT, ox + CHlR, oy + CHlB),
                                               ScaleHighlight),
                              "Highlight", qCell, null, true);
                if (hl != null) hl.gameObject.SetActive(i == Selected);   // 出厂 F，选中的那一格才亮
                // 🔴🔴 **2026-10-18（W18）画序订正（铁律 5）** —— **这一页 469 格全黑**的根因：
                //   原来 `Highlight 1 → Image 2 → Border 3` ⇒ **边框压在立绘上面**，而
                //   `Player_Profile_Border` 的中心是**不透明黑**（实测中心像素 `(0,0,0,255)`，
                //   透明只占 15.5%）⇒ 每格的立绘被一整块黑盖死（用户 2026-10-18 只看到 469 个空盾）。
                //   原版兄弟序 = **`Highlight → Border → Image`**（`Image` 最后 = 画在最上面；
                //   判据 = `资料/普查产出_0927/档案窗_Avatar与Title页.md` §A1 第 41–43 行，
                //   同族先例 = `ProfileTab.L_ArtOverFrame` 那段注释，2026-09-27 已在别的页修过同一条病）。
                //   ⇒ 队列改成 `Highlight < Border < Image`（Name 4 / Hit 5 顺延，互不重叠）。✅ 已复刻（2026-11-03 · B128 · 判据 = `Avatar Item Small.prefab` 子件序 + `m_SortingOrder/m_OverrideSorting/Canvas` 全 0 命中 ⇒ uGUI 按层级序画、「后建那一格在上」；三层号改成**每格一档** `qCell/+1/+2`，档位算法见类尾 `QCellOrderBase`）
                // 🔴 **2026-10-24（E18）**：框与立绘各自**绕布局框中心放大**（×1.25 / ×2.0）——
                //   放大后立绘仍然**整体压在框之上**（画序没动，只是两者都比布局框大）。
                var cellBorder = Rect(ic, ArtBorder,
                     ScaleAboutCenter(new PxRect(ox + CBdL, oy + CBdT, ox + CBdR, oy + CBdB), ScaleBorder),
                     "Border", qCell + 1, null, true);
                WarnIfAvatarMissing(item.Art);     // ⛔ 取不到图必须出声（不许静默留白）
                var art = CosmeticRect(ic, item.Art,
                                       ScaleAboutCenter(new PxRect(ox + CArtL, oy + CArtT, ox + CArtR, oy + CArtB),
                                                        ScaleImage), "Image", qCell + 2);
                // `Avatar Name` 在**格子外**（oy+CNmT..oy+CNmB），落在行距里 —— 真值
                // 🔴 **2026-10-07（A62 子表 A · A31 / 判据 §③「碰巧对」）**：原版这一件是 **`折行=1`**，
                //   我们原来**没显式声明**（靠 `SetAutoFitBox` 顺带打开）⇒ 补 `wrap: true` 钉死。
                // 🔴 **A406（2026-10-12）逐站实读**：`Avatar Tab/Item Display Panel/Scroll Rect/Item Drawer/
                //   Avatar Item Small_Ref/Avatar Name` 原版 `auto[12.0~36.0] 基准=36.0`
                //   ⇒ 上限 36（= 标称）· base **36.0**（⚠️ 与上面大图那份的 base 同、上限同，但**两棵各读一次**）。
                // 🔴🔴 **2026-10-24（E12 · P1-7）：建成之后立刻 `SetActive(false)`** —— 原版这一件**不上屏**：
                //   ① prefab 里它 `m_IsActive = **F**`（`资料/普查产出_0927/档案窗_Avatar与Title页.md` §A，
                //      `Avatar Name` 那一行的「激活」列 = F）；
                //   ② 运行期只有 `AvatarDisplay.ChangeAvatar` 对它 `set_text`，**没有任何 `SetActive`**
                //      （`decomp_full/AvatarDisplay__ChangeAvatar.c` / `AvatarTab__OnAvatarClick.c`）；
                //   ③ 用户参考图 `账户-头像参考图.png` 的格子里**只有立绘、没有名字**。
                //   ⇒ **建、但关着**（同 `ProfileTab` 的 `Player Info/Avatar Item Small/Avatar Name` 那条处置）。
                //   ⛔ 别改成「不建」：节点留着，哪天原版那一格真打开就有东西可显示（本工程纪律：
                //     结构照原版建、显隐照原版字段）。
                var cellNameLb = Text(cell, item.Name, new PxRect(ox + CNmL, oy + CNmT, ox + CNmR, oy + CNmB),
                     Color.white, "Avatar Name", CNmPx, qCell + 2, autoFit: true, autoMinPx: CNmAutoMin, alignLeft: false, wrap: true,
                     autoMaxPx: 36f, basePx: 36f, face: TmpFont.Face.LatinCardBody);
                if (cellNameLb != null) cellNameLb.gameObject.SetActive(false);
                int captured = canonical;              // 点格 = 选中那一条的规范下标（`PreviewIndex`/`AvatarIndex` 同一语义）
                Hit(cell, "Hit", r, 5, () => Select(captured));
                // ---- 会话445 · SHELL-D4-007：原版 `EverguildButton.SoftDisable(true)` → `EverguildButtonMaterialModifier.GetModifiedMaterial`
                //   ⇒ **所有非 TMP 子 Graphic**（Highlight / Border / Image / 透明 Raycast Target）换 `Everguild/UI/Greyscale`（_GreyScale=1），
                //   `Avatar Name`（TMP）不灰、无锁图标、按钮仍可点（软禁用不改 interactable）。
                //   复刻等价物 = 工程既有 `Battle/ImageQuadMaterialModifier`（同一张随包原版 shader，逐 quad 一份材质；先例 WindowButton/ForgeTab）。
                //   ⛔ 不是自造灰罩/SetTint 压暗（材质色是乘法，无法做亮度去饱和）。
                // 🔴 会话445 实跑订正：`ViewportClip` 的 (0,50) 软边会把压在视口渐隐带的画切成**独立子 quad**
                //   `Highlight_soft00` / `Border_soft00` / `Image_soft00`（它们是原件的孩子、真的上屏）。只给原件四颗 Attach
                //   会漏掉这些可见副本（实跑锁格共 7 个 ImageQuad，仅 4 个有 modifier）。原版 `GetGraphicsInChildren` 的语义是
                //   **所有非 TMP 图形件** ⇒ 这里在整格建完（含 Hit）后枚举整棵子树里的每个 ImageQuad，逐个 Attach/置灰。
                //   unlocked 格仍 Attach（默认 GreyScale=false，不换材质、不改像素）；锁格全部进入同一张原版 Greyscale shader。
                var cellQuads = cell.GetComponentsInChildren<ImageQuad>(true);
                for (int qi = 0; qi < cellQuads.Length; qi++)
                {
                    var q = cellQuads[qi];
                    if (q == null) continue;
                    var mod = ImageQuadMaterialModifier.Attach(q);
                    if (cellLocked && mod != null) mod.SetGreyScale(true);
                }
                _cellArt.Add(art); _cellHl.Add(hl); _cellIdx.Add(canonical);
            }
        }

        /// <summary>🆕 **2026-10-18（W18）**：头像贴图取不到时**出声**（⛔ 不许静默留白 —— 上一版整页
        /// 469 格全黑，运行期连一行日志都没有，只能靠真机截图发现）。
        /// 每个图名只报一次（469 格 × 每次滚动重建，不设闸会刷屏）。
        /// ⚠️ 这里**只是探一下**（`CardArt.Cosmetics` 内部有缓存，第二次是字典命中，不重复 IO）；
        /// 真正的绘制仍走 `CosmeticRect`（它取不到会记进宿主的 `MissingArt`，自检读那份）。</summary>
        static void WarnIfAvatarMissing(string art)
        {
            if (string.IsNullOrEmpty(art)) return;
            if (CardArt.Cosmetics(art) != null) return;
            if (!_warnedMissingArt.Add(art)) return;
            Debug.LogWarning("[Profile] 头像图**取不到**：`Resources/Art/avatars/" + art + "` ⇒ 这一格只剩盾框。"
                           + "清单来自 `Resources/profile_cosmetics.json`（生成器 `工具/gen_profile_cosmetics.py`），"
                           + "图的导入器 = `工具/import_original_art.py` 的 `COSMETIC_AVATAR_SRC`。");
        }
        static readonly HashSet<string> _warnedMissingArt = new HashSet<string>();

        /// <summary>这一屏建出来的格子数（自检用：469 条全建会卡，必须只建看得见的）。</summary>
        public int BuiltCells { get { return _cellArt.Count; } }

        /// <summary>🆕 **2026-10-24（E12 · P1-7）**：格子里**一共有几颗 `Avatar Name`**
        /// （证明是「**建了但关着**」而不是「根本没建」—— 这两件事在截图上一模一样，必须分开断）。</summary>
        public int CellNameCount
        {
            get
            {
                if (_grid == null) return 0;
                int n = 0;
                for (int i = 0; i < _grid.childCount; i++)
                    if (_grid.GetChild(i).Find("Avatar Name") != null) n++;
                return n;
            }
        }

        /// <summary>🆕 **2026-10-24（E12 · P1-7）**：格子那些 `Avatar Name` 里**现在有几颗是激活的**
        /// （原版恒 **0** —— prefab `m_IsActive = F`、运行期只 `set_text` 不 `SetActive`）。</summary>
        public int ActiveCellNameCount
        {
            get
            {
                if (_grid == null) return 0;
                int n = 0;
                for (int i = 0; i < _grid.childCount; i++)
                {
                    var nm = _grid.GetChild(i).Find("Avatar Name");
                    if (nm != null && nm.gameObject.activeSelf) n++;
                }
                return n;
            }
        }

        /// <summary>🆕 **2026-10-13（A465 · W-A435己）**：这一页那个**纵向**滚动区（**自检用** ——
        /// 同 `LeaderboardWindow.RowsScroll` / `BattleLogTab.RowsScroll` 那条理由：断言要能读到
        /// `ClipNode` 与 `Viewport` 两态）。⛔ 生产代码不用它。</summary>
        public MenuScroll RowsScroll { get { return _scroll; } }

        /// <summary>滚轮改了偏移 ⇒ 重画格子（挂在 `MenuScroll.OnChanged` 上）。
        /// 🔴 **必须先清**：回调会重入这里，不清的话每滚一格就叠一层（同 `ForgeTab.BuildRewardCells`
        /// 那条「幂等」注释）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：原来这里还重设了一次 `Clip`/`ClipSoftness`
        /// （`Build()` 那次是在 `BuildRows` 外面给的）—— **那一对删掉了**：裁切状态现在长在
        /// `Scroll Rect` 那个节点上，重画时**自动继续生效**，不需要重设。</summary>
        void RebuildRows()
        {
            if (_grid == null) return;
            for (int i = _grid.childCount - 1; i >= 0; i--) DestroyNow(_grid.GetChild(i).gameObject);
            BuildRows();
        }

        // ============================================================ 数据
        //
        // 🔴 清单来自**原版资产**（469 张可选头像 SO），不是玩家存档 —— 判据 → `Shell/ProfileData.cs` 文件头。
        //    ⚠️ 显示名是我们从资源名反推的（`Avatar_UM_Attack Bike` → `Attack Bike`）。
        public static List<ProfileData.Item> Avatars { get { return ProfileData.Avatars; } }

        /// <summary>「正在使用」词条（原版 `AvatarTab.ToggleSelectButton` 里「选中的那张 == 当前装备」那一支；
        /// 官方表 `PlayerProfile/InUse` = `In use` / `正在使用`；参考图两颗钮都印这个）。</summary>
        public const string InUseTerm = "PlayerProfile/InUse";
        /// <summary>🆕 会话445 · SHELL-D4-007：未解锁第三态官方词条 `PlayerProfile/Unavailable` = Unavailable / **不可用**
        /// （原版 `AvatarTab.ToggleSelectButton` 与 `ProfileItemDisplay.ToggleButton`；取证 §4.3）。⛔ 表里没有 `PlayerProfile/Locked`。</summary>
        public const string UnavailableTerm = "PlayerProfile/Unavailable";

        /// <summary>当前**预览**的下标。🔴 **2026-09-27 收口：已装备那一份读写都走 `ProfileData.AvatarIndex`**
        /// （原来它是这个页签实例上的字段 ⇒ 关掉档案窗就没了，主菜单顶栏那块头像读不到它）。
        /// 🆕 **2026-10-22（P1）**：本属性从「已装备」改成「**预览**」（原版 `AvatarTab.currentItem` 语义）——
        /// 点格子只换预览；**装备**在 `Select Avatar Button`（`ConfirmSelect`）。
        /// ⚠️ **默认 0 是我们挑的**（原版的默认头像靠一个解不出来的常量挑，见 `ProfileData.AvatarIndex` 注释）。</summary>
        public int Selected { get { return PreviewIndex; } set { PreviewIndex = value; } }
        /// <summary>要不要画头像边框（`Toggle borde` 那个钮）。原版由 `PlayerAvatarDataManager` 的边框字段驱动；
        /// 🆕 2026-10-22 起**落盘**（`ProfileData.AvatarBorderOn`）。</summary>
        public bool BorderOn
        {
            get { return ProfileData.AvatarBorderOn; }
            set { ProfileData.AvatarBorderOn = value; }
        }

        /// <summary>点格子 = **只预览**（原版 `AvatarTab.OnAvatarClick` → `AvatarDisplay.Initialize` +
        /// `ToggleSelectButton`，**不**写 `PlayerAvatarDataManager`；装备在那颗钮上）。</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= Avatars.Count) { Debug.Log("[Profile] 头像预览越界：" + index); return; }
            PreviewIndex = index;
            Refresh();
        }

        /// <summary>装备当前预览的那张 —— 原版 `AvatarTab.OnChoseAvatar/SetAvatar`（`SetCurrentItem` + 上传）。
        /// 我们的等价物 = `ProfileData.AvatarIndex`（唯一一份，会落盘）。</summary>
        public void ConfirmSelect()
        {
            if (PreviewIndex < 0 || PreviewIndex >= Avatars.Count)
            {
                Debug.Log("[Profile] `Select`（头像页）：**还没预览任何一张**");
                return;
            }
            // 原版 `AvatarTab.OnChoseAvatar`：`if (!mainDisplay.avatar.IsUnlocked) return;`（取证 §4.1 可点性）——
            // 锁格可点开预览，但装备入口必须拒绝。探针 null（全解锁）时恒放行；未解锁默认项/初始项仍恒真。
            if (!ProfileData.IsAvatarUnlocked(Avatars[PreviewIndex]))
            {
                Debug.LogWarning("[Profile] `Select`（头像页）：预览的「" + Avatars[PreviewIndex].Name
                               + "」未解锁 ⇒ 不可装备（原版 OnChoseAvatar 的 IsUnlocked 闸；AvatarIndex 未改）");
                return;
            }
            ProfileData.AvatarIndex = PreviewIndex; ProfileData.SetEquippedBorder(ProfileData.EquippedBorderIndex);   // 🆕 B90-N1（FP-PROFILE-02）：原版 `PlayerAvatarDataManager.SetCurrentItem` 会把整份外观写回 `CosmeticData` ⇒ 我们借这一拍把边框那一格也落盘（同值 flush；写口 = `ProfileData.SetEquippedBorder`）
            Refresh();
            Debug.Log("[Profile] 已装备头像「" + Avatars[PreviewIndex].Name + "」（# " + PreviewIndex
                    + "）—— 写进 `ProfileData.AvatarIndex`（顶栏读它），并落盘到 "
                    + "`persistentDataPath/WarpforgeProfile/profile.json`");
        }

        /// <summary>每次切到本页：预览回到**已装备的那张**（原版 `RefreshDisplays` 末尾那条）。</summary>
        public override void OnOpen()
        {
            PreviewIndex = Mathf.Clamp(ProfileData.AvatarIndex, 0, Mathf.Max(0, Avatars.Count - 1));
            Refresh();
        }

        /// <summary>切头像边框 —— 原版 `AvatarTab.ToggleAvatarBorder`（`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AvatarTab.cs:634-685`）：
        /// <code>
        /// var active = FindActiveAvatarBorder(); if (active == null) return;
        /// var item = PlayerAvatarDataManager.IsDefaultBorderEquipped() ? active : DefaultAvatarBorderItem;
        /// PlayerAvatarDataManager.SetCurrentItem(item, callback: 若本页 activeInHierarchy 则 RefreshDisplays);
        /// </code>
        /// ⇒ 它是**在「当前可用（父活动进行中）的边框」与「Default」之间换装**，不是显示/隐藏开关：
        ///   `IsDefaultBorderEquipped` = `PlayerAvatarBorder == null || id == "36ae26bb6bd304e79bd17fe02fbd3725"`（同文件 `:1800-1816`）。
        /// <para>🔴 会话447 订正：旧码翻 `ProfileData.AvatarBorderOn`（自设的显隐开关）并只 `Refresh()`，从未调 `SetEquippedBorder`，
        ///    与反编译不符。现在走唯一的落盘写口 <see cref="ProfileData.SetEquippedBorder"/>(0/activeIdx)，随后本页在层级中则 Refresh。</para>
        /// <para>⚠️ 边界：`FindActiveAvatarBorder` 末尾的「活动优先 + Default 兜底」仍是既有 🔶 自设计（B93S4Assert G3 锁着其非空口径）；
        ///    真原版在没有任何活动边框时它返回 null、`CheckEnableAvatarBorder` 会把这颗钮 SetActive(false)。今天四条限时边框父活动均已过期，
        ///    ⇒ 这里拿到的是 Default 兜底、再点是无操作（不会再把边框隐藏掉）。`AvatarBorderOn` 只留作旧档/旧渲染口径，不再由本钮翻转。</para>
        /// <para>🆕 会话451 · 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ `ProfileData.OfflineAllBordersSelectable`
        ///    打开（默认）时本钮改为**循环切换** `Borders` 下一条 0→1→2→3→4→0……（实现 = 类尾 `ToggleBorderCycleOffline`，
        ///    下标由 `ProfileData.NextSelectableBorderIndex` 纯计算）；开关关掉时下面的原版代码逐句照旧。</para></summary>
        public void ToggleBorder()
        {
            // 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选（Default + 4 条限时 = 5 条均可选）。
            //   开关打开（默认）⇒ 循环切换（见类尾 `ToggleBorderCycleOffline`）；关掉 ⇒ 下面的原版 `ToggleAvatarBorder` 一字不动。
            if (ProfileData.OfflineAllBordersSelectable) { ToggleBorderCycleOffline(); return; }
            var active = ProfileData.FindActiveAvatarBorder();
            if (active == null) return;                      // 原版 `if (!cosmeticItemAvatarBorder) return;`
            var list = ProfileData.Borders;
            int activeIdx = list != null ? list.IndexOf(active) : -1;
            if (activeIdx < 0) return;
            var equipped = ProfileData.EquippedBorder;
            bool defaultEquipped = equipped == null || (list.Count > 0 && equipped.id == list[0].id);   // 原版 IsDefaultBorderEquipped
            if (!defaultEquipped)
            {
                ProfileData.SetEquippedBorder(0);            // 原版 equip DefaultAvatarBorderItem
            }
            else if (activeIdx != 0)
            {
                ProfileData.SetEquippedBorder(activeIdx);    // 原版 equip 当前活动边框
            }
            // 原版 callback：`if (this != null && gameObject.activeInHierarchy) RefreshDisplays();`
            if (this != null && gameObject.activeInHierarchy) Refresh();
            Debug.Log("[Profile] `ToggleAvatarBorder`：当前装备「" + (equipped != null ? equipped.n : "<空>")
                    + "」→ 可用边框「" + active.n + "」(#" + activeIdx + ") ⇒ 现在已装备「"
                    + (ProfileData.EquippedBorder != null ? ProfileData.EquippedBorder.n : "<空>") + "」（落盘走 SetEquippedBorder）");
        }

        /// <summary>把「当前预览的头像」刷一遍：大图那块（立绘 + 名）+ 格子上的选中高亮 + 边框显隐 + 那颗钮。
        /// 出处：原版 `AvatarTab.RefreshDisplays` → `AvatarDisplay.Initialize(...)`；
        /// 「旧选 `ToggleHighlight(false)` + 新选 `true`」那条链在 `AvatarTab__OnAvatarClick.c:25/28`。
        /// ⚠️ **不重建格子**（原版也只切 `Highlight` 的 active）—— 所以换预览**不需要重跑 `BuildRows`**。</summary>
        public void Refresh()
        {
            bool has = PreviewIndex >= 0 && PreviewIndex < Avatars.Count;
            ChangeAvatar(PreviewIndex);   // 原版 `AvatarDisplay.ChangeAvatar`：`avatarName.text` + `avatarImage.sprite` / `enabled = (sprite != null)`（类尾）
            ChangeBorder();               // 原版 `AvatarDisplay.ChangeBorder`：每次 `Initialize` 都重设边框图；`border == null` ⇒ 什么都不做（类尾）
            // 原版大图 `AvatarDisplay.Initialize(..., isLocked)` → `ToggleLock(isLocked)`（取证 §4.1）：预览未解锁头像时大图同样灰化。
            bool previewLocked = has && PreviewIndex != ProfileData.AvatarIndex && !ProfileData.IsAvatarUnlocked(Avatars[PreviewIndex]);
            ApplyBigPreviewLock(previewLocked);
            // ⚠️ 两跳顺序照 `decomp_full/AvatarDisplay__Initialize.c`：ChangeAvatar → ChangeBorder → ToggleHighlight → ToggleLock。
            //    后两跳在本页：大图 `Highlight` 恒关（两个原版调用点都传 `highlight = false`）；`ToggleLock` 自会话445 SHELL-D4-007 起
            //    按 `IsAvatarLocked`（id≠已装备 且 未解锁）真实生效；离线默认全解锁时恒 false（首屏不变）。
            // 🔴 2026-10-31（C4）：原来这里只写 `_bigName/_bigArt`、**从不重设边框图** —— 换边框后大图不跟（真缺口，本轮补）。
            //    ⛔ 别把这两跳并回 `Refresh` 行内：`AvatarDisplay` 的那两个方法名是本档的映射词汇（账按名字对账），拆出来才核得动。
            if (_bigHighlight != null) _bigHighlight.gameObject.SetActive(false);   // 大图那份恒关（见常量注释）
            for (int k = 0; k < _cellHl.Count; k++)
                if (_cellHl[k] != null) _cellHl[k].gameObject.SetActive(k < _cellIdx.Count && _cellIdx[k] == PreviewIndex);
            // 边框：`Toggle borde` 那颗**钮**的显隐（原版 `AvatarTab.CheckEnableAvatarBorder`）。
            //   ⚠️ 下面那个 `BorderOn` 循环**仍然是我们简化出来的**（开关边框图那一层）；钮的显隐已按原版补上。
            ApplyBorderLayer();   // 判据：ILSpy `AvatarTab.CheckEnableAvatarBorder` ⇒ `SetActive(FindActiveAvatarBorder() != null)`
            for (int k = 0; k < _grid.childCount; k++)
            {
                var bd = _grid.GetChild(k).Find("Image Container/Border");
                if (bd != null) bd.gameObject.SetActive(BorderOn);
            }
            // 钮三态（原版 `AvatarTab.ToggleSelectButton`）：预览==已装备 ⇒ `PlayerProfile/InUse` 不可点；未解锁 ⇒ `PlayerProfile/Unavailable`
            //   不可点（会话445 补的第三态）；其余已解锁 ⇒ Select 可点。
            if (_btnLabel != null) _btnLabel.SetText(ButtonLabel());
            // 原版 `ToggleSelectButton`：`interactable = avatar.IsUnlocked && id != 当前装备`（取证 §4.1）。未解锁第三态禁用。
            if (_btnHit != null) _btnHit.Interactable = has && PreviewIndex != ProfileData.AvatarIndex && ProfileData.IsAvatarUnlocked(Avatars[PreviewIndex]);
        }

        /// <summary>那颗钮当前该印什么（自检也读它）。</summary>
        public string ButtonLabel()
        {
            bool has = PreviewIndex >= 0 && PreviewIndex < Avatars.Count;
            // 原版 `AvatarTab.ToggleSelectButton`（IL2 :219-275；取证 §4.1）三分支，判定顺序照原版：
            //   ① id == 当前装备 → `PlayerProfile/InUse`（In use / 正在使用）
            //   ② !IsUnlocked     → `PlayerProfile/Unavailable`（Unavailable / **不可用**）← 会话445 补的第三态（旧实现只有两态）
            //   ③ 其他            → Select（`Demo/AvatarMenu/SelectAvatarButton` 与官方 `MainMenu/General/Select` 同文 Select/选择）
            if (has && PreviewIndex == ProfileData.AvatarIndex) return AvatarButtonTerm(InUseTerm, "In use", "正在使用");
            if (has && !ProfileData.IsAvatarUnlocked(Avatars[PreviewIndex])) return AvatarButtonTerm(UnavailableTerm, "Unavailable", "不可用");
            return AvatarButtonTerm(BtnLabelTerm, "Select", "选择");
        }

        /// <summary>会话445 · SHELL-D4-007：大图 `AvatarDisplay.ToggleLock` 的复刻等价物 —— 只换/还原非 TMP 图形件（Image/Border/Highlight）
        /// 的材质为原版 `Everguild/UI/Greyscale`（`ImageQuadMaterialModifier`）；TMP `Avatar Name` 不动。取不到原版 shader 时 modifier 出声并保持原色。</summary>
        void ApplyBigPreviewLock(bool locked)
        {
            if (_bigHlMod != null) _bigHlMod.SetGreyScale(locked);
            if (_bigBorderMod != null) _bigBorderMod.SetGreyScale(locked);
            if (_bigArtMod != null) _bigArtMod.SetGreyScale(locked);
        }

        void OnSelectClicked() { DoShine(ShineDuration); ConfirmSelect(); }

        // ============================================================ 头像边框层（2026-10-28 · B88_B3）
        // 判据：`AvatarTab.CheckEnableAvatarBorder`（ILSpy `AvatarTab.cs:17755`）＝
        //   `toggleAvatarBorderIcon.gameObject.SetActive(FindActiveAvatarBorder() != null)`；
        // `AvatarBorderController.Initialize()` / `Initialize(PlayerInfo)`（ILSpy `AvatarBorderController.cs`）
        //   两句**逐字相同**：`if (goldenAvatarBorder.IsUnlocked) borderImage.sprite = ….imageReference.Load()`。
        // ⇒ 本页的等价物 = ① 边框图读「已装备的那一条」（`ProfileData.EquippedBorderArtName`）
        //                 ② 那颗钮的显隐读 `ProfileData.FindActiveAvatarBorder() != null`。
        // ⚠️ **新成员一律在类尾**（`CLAUDE.md` §三）：本页 `:443`/`:613` 两条账落点行号不动。

        /// <summary>`Toggle borde` 那一整颗（原版 `AvatarTab.toggleAvatarBorderIcon`）。
        /// 声明在**类尾**：插在字段区会让本页两条账落点整体下移。</summary>
        Transform _toggleBorderNode;

        /// <summary>边框层当前该画哪张图 —— 已装备边框（`borders[].art` 归一空格后的资源名），
        /// 取不到回落写死常量 <see cref="ArtBorder"/>。</summary>
        public static string BorderArtName()
        {
            var a = ProfileData.EquippedBorderArtName;
            return string.IsNullOrEmpty(a) ? ArtBorder : a;
        }

        /// <summary>原版 `AvatarTab.CheckEnableAvatarBorder`：按「有没有可用边框」决定**那颗钮**显不显示。
        /// <para>🆕 会话451 · 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ `ProfileData.OfflineAllBordersSelectable`
        /// 打开（默认）时只要 `ProfileData.Borders` 还有可选边框（5 条都在）就显示这颗钮 —— 不再要求「有父活动此刻在期」；
        /// 开关关掉时照旧 = `FindActiveAvatarBorder() != null`（原版那一句）。</para></summary>
        public void ApplyBorderLayer()
        {
            if (_toggleBorderNode == null) return;
            // 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ 离线开关打开时「有可选边框就显示」。
            if (ProfileData.OfflineAllBordersSelectable)
            {
                var list = ProfileData.Borders;
                _toggleBorderNode.gameObject.SetActive(list != null && list.Count > 0);
                return;
            }
            var active = ProfileData.FindActiveAvatarBorder();
            _toggleBorderNode.gameObject.SetActive(active != null);
        }

        // ============================================================ `DoBorderRefresh`（2026-10-28 · B90-N1 补）
        // 判据（🥇 `decomp_full/AvatarTab__DoBorderRefresh.c` 全文，2026-10-28 现读）——
        //   `if (this != null) { var go = gameObject; if (go.activeInHierarchy) RefreshDisplays(); }`
        //   （`RefreshDisplays` 那一跳见 `AvatarTab__RefreshDisplays.c`；本页 `Refresh()` 就是它的等价物，见 `:609` 那段 doc）
        // 🔴 **账 `个人资料_成就_排行:76` 原写「只在【活动期间】才重刷边框（活动态在 LiveOps）」—— 那句是错的**：
        //   该 `.c` 里**没有任何活动态判断**、也**没有** `LiveOpsManager` 引用。同族的
        //   `AvatarTab___ToggleAvatarBorder_b__20_0.c` 与它**逐字相同**（两者都是 `SetCurrentItem(…, callback)` 的回调形状）。
        //   已就地订正（铁律 5），并照真判据落地。
        /// <summary>原版 `AvatarTab.DoBorderRefresh()`：**本页此刻在层级里活动着**才重刷（否则什么都不做）。
        /// <para>⚠️ 状态机口径：原版两句守卫是 `this != null` + `gameObject.activeInHierarchy`；
        /// 我们这边第二句等价物 = `activeInHierarchy`（Unity 同一个属性，逐字照抄）。</para></summary>
        public void DoBorderRefresh()
        {
            if (this == null) return;                      // 原版第一句 `Object.op_Equality(this, null)`
            if (!gameObject.activeInHierarchy) return;      // 原版第二句 `GameObject.get_activeInHierarchy`
            Refresh();
        }

        // ============================================================ `AvatarDisplay` 的两跳（🆕 2026-10-31 · C4）
        //
        //  🔴 为什么补在这里、**不新建一个抽屉**：`AvatarDisplay : ItemDrawer<PlayerAvatar>` 但**不在 `ItemDrawerConfig`**
        //     （映射表 `ItemTypeSets` 的 `PlayerAvatar` 三档全是 `AvatarDrawer`）⇒ 原版工厂 `ItemDrawer.Draw` **永远选不到它**
        //     （`decomp_full` 全库 `AvatarDisplay__Draw` **只有它自己那份 `.c`** = 零调用点）。52 个 prefab 是
        //     **直接挂组件**、由各窗自己调 `Initialize(...)` / `Draw(...)`（`AvatarTab` / `PlayerInfoDisplay` /
        //     `AllianceMemberEntry` / `BattleAlliancePanel` / `PlayerProfileUIController`）。
        //     ⇒ 登记进 `DrawerImpls` 会造出**零调用死档**（同施工单 C1 对 `RandomCardIconDrawer` 的处置）；
        //       正确落点是**现有口径**（本页自绘）里补齐这两跳 —— 账 `个人资料_成就/排行:61-71` 早已按「等价实现」
        //       逐条记着（`ChangeAvatar` / `ChangeBorder` / `Draw` / `Initialize` …），本轮把其中**唯一被写成等价
        //       但其实没做的那一半**（`ChangeBorder` 的 `sprite` 重设）补实。
        //     ⚠️ 纯文字口径：`AvatarDisplay.ChangeAvatar` 还有一句 `name = "Avatar Display " + LocalizedName`（改 GameObject 名）。
        //       我们**不做**：本页节点的名字是自检/账的**结构词汇**（`Avatar Menu Item` / `Image Container/Border` …），
        //       改名零玩家可见效果、却会打断那些锚点 ⇒ 如实记在报告里（⛔ 不是漏做）。

        /// <summary>大图那层 `Image Container/Border`（原版 `AvatarDisplay.avatarHolder`）。声明在类尾：插在字段区会挪本文件账落点。</summary>
        ImageQuad _bigBorder;

        /// <summary>原版 `AvatarDisplay.ChangeAvatar(PlayerAvatar)`（🥇 `decomp_full/AvatarDisplay__ChangeAvatar.c` 全文）：
        /// 存引用 → `name = "Avatar Display " + LocalizedName` → `avatarImage.sprite = avatar.Image` +
        /// **`avatarImage.enabled = (sprite != null)`** → `avatarName.text = avatar.LocalizedName`。
        /// <para>我们：`Image` 那两层 = `_bigArt` / `_bigName`；`enabled = (sprite != null)` 落成
        /// 「有图 ⇒ 开、没图 ⇒ 关」（`ImageQuad` 没有 `enabled` 位，`SetActive` 是同一件事）。
        /// ⚠️ 改名那一句见上面那一段（刻意不做）。</para></summary>
        public void ChangeAvatar(int index)
        {
            bool has = index >= 0 && index < Avatars.Count;
            if (_bigName != null) _bigName.SetText(has ? Avatars[index].Name : "");
            if (_bigArt == null) return;
            var tex = has ? CardArt.Cosmetics(Avatars[index].Art) : null;
            if (tex != null) { _bigArt.SetTexture(tex); _bigArt.gameObject.SetActive(true); }
            else _bigArt.gameObject.SetActive(false);       // = 原版 `enabled = (sprite != null)`
        }

        /// <summary>原版 `AvatarDisplay.ChangeBorder(CosmeticItemAvatarBorder)`（🥇 `decomp_full/AvatarDisplay__ChangeBorder.c`）：
        /// **`border == null ⇒ 整段 return`**（不清图、不关层）；否则 `avatarHolder.sprite = border.Image` +
        /// `avatarHolder.enabled = (sprite != null)`。
        /// <para>我们：`border` 的等价物 = 已装备那条（`ProfileData.EquippedBorderArtName`，空格归一后的资源名）。
        /// **取不到 ⇒ 什么都不做**（照抄原版那条早退）。</para>
        /// <para>🔴 为什么必须有这一跳：原版**每次 `Initialize` 都调它**（点任意一格 → `OnAvatarClick` → `mainDisplay.Initialize`
        /// → `ChangeBorder`）⇒ 换掉已装备边框后，点一下就跟着变。我们原来只在 `Build()` 里取一次图 ⇒ **大图边框不跟**（2026-10-31 C4 补）。</para></summary>
        public void ChangeBorder()
        {
            if (_bigBorder == null) return;
            string art = ProfileData.EquippedBorderArtName;
            if (string.IsNullOrEmpty(art)) return;          // = 原版 `border == null` 那条早退（⛔ 不要在这里清图/关层）
            var tex = CardArt.MenuUi(art);
            if (tex != null) { _bigBorder.SetTexture(tex); _bigBorder.gameObject.SetActive(true); }
            else _bigBorder.gameObject.SetActive(false);    // = 原版 `enabled = (sprite != null)`
        }

        // ---- 自检读口（只读；⛔ 生产路径不用）----

        /// <summary>大图立绘现在贴的是哪张图（`null` = 没建）。</summary>
        public Texture BigArtTextureForTest { get { return _bigArt != null ? _bigArt.Texture : null; } }
        /// <summary>大图立绘现在开着吗（原版 `avatarImage.enabled`）。</summary>
        public bool BigArtActiveForTest { get { return _bigArt != null && _bigArt.gameObject.activeSelf; } }
        /// <summary>大图边框层现在贴的是哪张图（`null` = 没建）。</summary>
        public Texture BigBorderTextureForTest { get { return _bigBorder != null ? _bigBorder.Texture : null; } }
        /// <summary>大图边框层现在开着吗（原版 `avatarHolder.enabled`）。</summary>
        public bool BigBorderActiveForTest { get { return _bigBorder != null && _bigBorder.gameObject.activeSelf; } }
        /// <summary>大图上那行名字现在是什么（原版 `avatarName.text`）。</summary>
        public string BigNameForTest { get { return _bigName != null ? _bigName.Text : null; } }
        /// <summary>大图 `Highlight` 现在开着吗（原版 `AvatarDisplay.highlight`；本页两个调用点都传 `false`）。</summary>
        public bool BigHighlightActiveForTest { get { return _bigHighlight != null && _bigHighlight.gameObject.activeSelf; } }

        // ============================================================ #3 扫光：`AvatarDisplay.DoShine`（🆕 2026-10-31 · B110_S1）
        //
        // 🥇 判据 = `decomp_full/AvatarDisplay__DoShine.c` 全文 + 唯一调用点 `AvatarTab__OnChoseAvatar.c:21`：
        //   ① `:28-45` `if (instanceMaterial == null) { instanceMaterial = new Material(image.material);
        //      image.material = instanceMaterial; }` —— **每颗头像一份材质实例**（缓存在 `+0x90`）。
        //      `+0x60` = `avatarImage`（判据 = `AvatarDisplay__ChangeAvatar.c:58-69` 用同一个偏移 `set_sprite`）。
        //   ② `:46-52` `DOTween.Kill(image.material)`。
        //   ③ `:53-70` `SetVector("_Shine_Movement", (0, 0.2, 0, 0))` → `DOVector((0, 1, 0, 0), "_Shine_Movement", time)`。
        //      `time` = `DAT_1834b2df0` = **4.0f**；起点 `0x1834b32b4 = 0.2`、终点 `0x1834b2f14 = 1.0`（`.rdata` 直读）。
        //      ⚠️ 属性名 = `0x184242a78 = "_Shine_Movement"`（**不是** `_Color`：原版全程没写过 `_Color`）。
        //   ④ `:71-84` `DOTween.Kill(avatarHolder)` → `avatarHolder.transform.DOPunchScale(...)`。
        //      `+0x68` = `avatarHolder`（判据 = `AvatarDisplay__ChangeBorder.c:45-52` 用同一偏移 `set_sprite`）。
        //      punch 向量 = `Vector3.one`（`dump.cs` 里 `Vector3` 静态区 `+0xC` = `oneVector`）× `0x1834b2dc4` = **0.1**；
        //      时长 `0x1834b2dc8 = 0.3` · vibrato **0** · elasticity `0x1834b2bb8 = 1.0`。
        //      ⚠️ 抖的是**边框图**（`avatarHolder`），⛔ 别改成 `_bigArt` —— 原版就是抖边框那一颗。
        //   ⑤ 原版那条 `if (!button.interactable) return;`（`:12-17`）在本页是**结构性**的：
        //      `WindowButton.Interactable = false` 时 `OnPointerClick` 根本进不来（`Shell/WindowButton.cs` 三处 `if (m_Interactable)` 闸）。
        //
        // ⚠️ **缓动**：原版 `DOVector` 没给 ease ⇒ 吃 DOTween 出厂默认（`Ease.OutQuad` = 6；本工程
        //    `Resources/DOTweenSettings.asset` 的 `defaultEaseType` 也是 6）。原版那份 `DOTweenSettings` 本地没定位到
        //    ⇒ 这一点**没有原版实据**，按 DOTween 出厂默认写（如实记在报告「没查清」）。
        // ⚠️ **材质色**：`ImageQuad.SetMaterial` **不搬 `_Color`** ⇒ 换材质前后必须自己存/恢复 tint（本仓踩过两次）。

        /// <summary>原版 `DoShine` 的四个常量（全部 `.rdata` 直读，见上面那一段）。声明在类尾：插在字段区会挪本文件账落点。</summary>
        public const float ShineDuration = 4f;
        public const float ShineStartY = 0.2f;
        public const float ShineEndY = 1f;
        public const float PunchScale = 0.1f;
        public const float PunchDuration = 0.3f;
        public const int PunchVibrato = 0;
        public const float PunchElasticity = 1f;

        /// <summary>原版材质出厂 `_Shine_Movement.y`（`Material_1349812993706917952.json` = 0.9994769096374512）
        /// —— 扫光**停在屏幕外**，所以「没扫过」时上屏与普通材质逐像素一致。</summary>
        public const float ShineRestY = 0.9994769096374512f;

        const string ShineMatPath = "Art/vfx/WFUI_FxShine";
        static readonly int ShineMovementId = Shader.PropertyToID("_Shine_Movement");

        /// <summary>本页的扫光材质实例（原版 `AvatarDisplay.instanceMaterial`，`+0x90`）。</summary>
        Material _shineMat;
        /// <summary>材质已经挂在哪一颗 quad 上（quad 被重建过就要重挂，否则扫光**静默不出现**）。</summary>
        ImageQuad _shineAppliedTo;

        /// <summary>自检读口：`DoShine` 一共被调过几次。</summary>
        public int ShineCountForTest { get; private set; }
        /// <summary>自检读口：扫光材质此刻是不是真的挂在**当前这颗**大图上（`false` = quad 换过但没重挂）。</summary>
        public bool ShineMaterialAttachedForTest { get { return _bigArt != null && _shineAppliedTo == _bigArt; } }
        /// <summary>自检读口：扫光材质实例（`null` = 还没扫过）。</summary>
        public Material ShineMaterialForTest { get { return _shineMat; } }

        /// <summary>原版 `AvatarDisplay.DoShine(float time)`（🥇 `decomp_full/AvatarDisplay__DoShine.c` 全文）。
        /// 调用点 = `OnSelectClicked`（= 原版 `AvatarTab.OnChoseAvatar`，`AvatarTab__OnChoseAvatar.c:21`）。</summary>
        public void DoShine(float time)
        {
            if (_bigArt == null) return;              // 原版 `ItemDrawer.get_image()` 为空 ⇒ 整段不做

            // ① 首次：`new Material(image.material)` 缓存成实例（原版 `:28-45`）
            if (_shineMat == null)
            {
                var proto = Resources.Load<Material>(ShineMatPath);
                if (proto == null)
                {
                    // ⛔ 不许静默失败：这一拍就是没有扫光，出声（少一次扫光 ≠ 画成别的样子）
                    Debug.LogWarning("[Profile] 扫光材质取不到：`Resources/" + ShineMatPath + ".mat`"
                                   + "（原版 `FX Shine UI Avatar Menu` ⇒ 我们 `WFUI_FxShine`）⇒ 这一拍不扫光。");
                    return;
                }
                _shineMat = new Material(proto);
                _shineMat.SetVector(ShineMovementId, new Vector4(0f, ShineRestY, 0f, 0f));   // 出厂值：扫光停在屏幕外
            }
            if (_shineAppliedTo != _bigArt)
            {
                // 🔴 `SetMaterial` 只搬 `mainTexture` 与渲染队列，**不搬 `_Color`** ⇒ 自己存/恢复（本仓踩过两次）
                var keep = _bigArt.Tint;
                _bigArt.SetMaterial(_shineMat);
                _bigArt.SetTint(keep);
                _shineAppliedTo = _bigArt;
            }

            // ② `DOTween.Kill(image.material)`（原版 `:46-52`）—— 连点时先把上一条杀干净
            DG.Tweening.DOTween.Kill(_shineMat);

            // ③ 起点 → 终点：`_Shine_Movement` 从 (0,0.2,0,0) 扫到 (0,1,0,0)（原版 `:53-70`）
            _shineMat.SetVector(ShineMovementId, new Vector4(0f, ShineStartY, 0f, 0f));
            var move = DG.Tweening.ShortcutExtensions.DOVector(
                           _shineMat, new Vector4(0f, ShineEndY, 0f, 0f), "_Shine_Movement", time);
            CardTween.Use(move, DG.Tweening.Ease.OutQuad, _bigArt);   // DOTween 出厂默认缓动 = OutQuad

            // ④ 边框那一颗抖一下（原版 `:71-84`；目标 = `avatarHolder`，⛔ 不是头像图）
            if (_bigBorder != null)
            {
                DG.Tweening.DOTween.Kill(_bigBorder);
                var tf = _bigBorder.transform;
                var baseScale = tf.localScale;
                var punch = DG.Tweening.ShortcutExtensions.DOPunchScale(
                                tf, Vector3.one * PunchScale, PunchDuration, PunchVibrato, PunchElasticity);
                // 批处理下没有帧循环 ⇒ punch 被打断时可能停在半路：走完 / 被打断都显式复位
                //（同 `Shell/CollectionWindow.cs` 的 `PunchCardCell` 那条纪律）
                // ⚠️ `OnComplete/OnKill` 是 `DG.Tweening.TweenSettingsExtensions` 的扩展方法；
                //    本文件**不能**加 `using DG.Tweening;`（会挪下游所有账落点行号）⇒ 全限定写。
                DG.Tweening.TweenSettingsExtensions.OnComplete(punch, () => { if (tf != null) tf.localScale = baseScale; });
                DG.Tweening.TweenSettingsExtensions.OnKill(punch, () => { if (tf != null) tf.localScale = baseScale; });
                CardTween.Use(punch, DG.Tweening.Ease.Linear, _bigBorder);
            }

            ShineCountForTest++;
        }

        // ================================================================================================
        //  🆕 2026-11-03（`B128` · 旧任务 `界面-P-07`）：**格子三层的渲染队列按【当前可见行 × 列】分段**
        // ================================================================================================
        //  改前 = 三处队列实参恒 `1/2/3`（经 `ProfilePage.Rect/CosmeticRect/Text` 的 `Q + qOff`）⇒ **469 格共用
        //    同一批号**，格与格之间由「到相机的 3D 距离」决胜（= CLAUDE §三「分层要用渲染队列，不能靠 z」那条
        //    的同一个根因）⇒ 谁压谁**不定**，而且**恒是「更靠近屏幕中心」的那一格赢**：透视相机
        //    （`ShellRuntime`：fov 40 / planeDistance 100）下离屏心越远 ⇒ 到相机越远 ⇒ 越早画
        //    ⇒ **屏心右边 / 下边的那些相邻对子会画反**（原版要的是「后建的那一格在上」）。
        //
        //  🔴 **判据（原版为什么重叠、重叠时谁在上）**：
        //    · `Avatar Item Small.prefab`（`d:/2/tools/assetripper_out/ExportedProject/Assets/Avatar Item Small.prefab`，
        //      2026-11-03 现读）：子件序 = `Raycast Target → Image Container{Highlight → Border → Image → Avatar Name}`；
        //      **`m_SortingOrder` / `m_OverrideSorting` / `Canvas` 组件全 0 命中**（只有 `CanvasRenderer` / `CanvasGroup`）
        //      ⇒ uGUI 按**层级序**画：格内三层按兄弟序，**后建的那一格压先建的**
        //      （`AvatarTab__InitializeGameObjects.c:152` 逐格 `Instantiate` ⇒ 建序 = 列表序 = 行优先）。
        //    · 重叠是**几何事实**（不是看图猜的）：立绘实绘 = 布局框 ×2.0 ⇒ 360×285.26，格距 = 205×230
        //      ⇒ 四邻（左右 / 上下 / 斜角）在透明四边上必相交；宽立绘更狠（实测 `Avatar_All_Servo Skull`
        //      alpha bbox 381/512 ⇒ 实绘可见宽 **267.9 > 行距 205**，真重叠 63px）；`Border`（×1.25 = 225 宽）
        //      与左右邻也相交 20px。
        //
        //  🔴 **为什么不按「每格一个绝对档」静态铺开**（`AllianceMemberTab.RowArtQueue` 那种 22×4）：
        //    · 本页 469 格 × 3 层 = **1407 个号**；页带之上能用的空段只有 `3220–3999`（780 个），
        //      再往上 **4000 起是 Overlay pass** —— `ToastNotifications`(4072+) / `LoadingMenu`(4090) /
        //      `TutorialPointerUi`(4110+) 都在那儿，**必须永远压在最上面**。
        //    · 往下也不行：本页页带只有 10 个号（`3160 + PageIndex*10` = 3170–3179），再往下就是窗框/压暗层。
        //    ⇒ **改成「按当前可见行分配」**：`BuildRows` 本来就挂在 `MenuScroll.OnChanged` 上（一滚就整页重建，
        //      `:293`），所以每次重建时用 `_scroll.Offset` 算出**第一可见行**，把可见的那几行映射成 0..7 号档；
        //      视口外（被 `RectMask2D` 裁掉、根本看不见）的行折叠到边界档上，不影响画面。
        //
        //  🔴 **档位落点 = `3180` 起、每行 5 列 × 3 层 = 15 号、8 行 = 120 号（3180–3299）**：
        //    · `3180–3219` = 本窗**其它五页**的页带（`TitleTab` 3180 / `BattleLogTab` 3190 /
        //      `AchievementsMenu` 3200 / `RankedTab` 3210）—— `PlayerProfileWindow` 一次只激活一页
        //      ⇒ 本页可见时那几段**全空**（与 `AllianceMemberTab` 直接占用 `3210–3299` 是同一条前提：
        //      互斥的页共用号段）。
        //    · `3220–3299` = 空闲（`AllianceMemberTab` 的奖杯格 / 成员行带在**社交窗**里，两窗互斥）。
        //    · 上界卡在 **3299**：3300 起是弹窗带（`GenericOptionsPanel` 3330 / `BlockingOverlay` 3338 /
        //      `AllianceMemberOptionsPopup` 3340 / `PurchasePremiumWindow` 3521 / `PopUpGameWindow` 3560 …）——
        //      弹窗开在档案窗之上时**必须压住格子**（`WindowsManager.OpenWindow` 弹窗支只给底窗
        //      `ToBackground()`，基类**不关物体** ⇒ 档案窗仍然在画）。
        //    · 8 行容量：视口高 644.77 / 行距 230 ⇒ 同屏最多 3 行整 + 上下各溢 1 行（立绘上下各溢 71 / 28.6）
        //      ⇒ 同屏最多 5 行；留到 8 行是给「滚到两行交界」的余量。
        //    ⚠️ 格内第 3 层（`Avatar Name`）也挂 `qCell + 2`：原版它在 `Image` **之后**（兄弟序更靠后），
        //      但这一件**原版就不上屏**（`m_IsActive = F`、运行期无 `SetActive`，见 `BuildRows` 那段），
        //      ⇒ 与 `Image` 同号不会造成可见差；`Hit`（透明命中 quad，`PointerLayer` 只按**命中 quad 之间**的
        //      队列排序、格与格的命中框互不重叠）保持原来的 5 不动。
        const int QCellOrderBase = 3180;     // 绝对渲染队列起点（本页 `Q` = `QPageBase + 1*10` = 3170）｜✅ 已复刻（2026-11-04 · B141 · 判据 = 原版两扇**不同画布**：档案窗 `PopUps` 排序层 / `3 - PopUp Holder` 永远压在开包窗（`2 - Canvas Holder`，`Default`）之上 ⇒ 开包窗整带被降到 `PlayerProfileWindow.QShade − 28` = 3122–3149，**严格低于**本页 3170 与格子带 3180–3299；见 `BoosterPackOpenWindow.QBase` 那段）
        const int QCellOrderLayers = 3;      // 一格 3 层：0 `Highlight` < 1 `Border` < 2 `Image`
        const int QCellOrderSlots = 8;       // 8 行档 × 5 列 × 3 层 = 120 号（3180–3299）

        // ============================================================ 🆕 会话451 · 离线全边框选择（🔶 自己设计（非原版））
        //
        //  🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选（Default + EC Release + Expansion pass +
        //     Expansion pass UM Guilliman + SW Release 共 5 条）。
        //  原版 `AvatarTab.ToggleAvatarBorder`（判据见上面 `ToggleBorder`）= 只在 `Default` ↔ `FindActiveAvatarBorder()` 之间换装；
        //  离线按用户裁定把 `Toggle borde` 改为**循环切换**：每次点击装备 `ProfileData.Borders` 的下一条，顺序 0→1→2→3→4→0……。
        //   · 「下一条」= `ProfileData.NextSelectableBorderIndex(当前下标)`（纯计算；开关关着时它返回原版口径的结果）。
        //   · 落盘仍走唯一写口 `ProfileData.SetEquippedBorder(index)`（写 `SaveDto.equippedBorderIndex`）。
        //   · 切完照原版 callback：`if (this != null && gameObject.activeInHierarchy) Refresh();`
        //   · 日志带旧/新边框名与下标（真机验收靠日志 + 画面 + 存档）。
        //  ⚠️ 只由 `ToggleBorder` 在 `OfflineAllBordersSelectable == true` 时调用；开关关着走原版那段、不经过这里。
        //  ⚠️ 声明在类尾：新成员不插进上面的账落点之间。
        void ToggleBorderCycleOffline()
        {
            var list = ProfileData.Borders;
            if (list == null || list.Count == 0) return;                 // 没有可选边框 ⇒ 不写盘（同原版 `if (!cosmeticItemAvatarBorder) return;` 的早退）
            int oldRaw = ProfileData.EquippedBorderIndex;
            int oldIdx = oldRaw >= 0 && oldRaw < list.Count ? oldRaw : 0;
            string oldName = list[oldIdx] != null ? list[oldIdx].n : "<空>";
            int next = ProfileData.NextSelectableBorderIndex(oldRaw);
            if (!ProfileData.SetEquippedBorder(next)) return;            // 唯一落盘写口（失败时它自己会出声）
            // 原版 callback：`if (this != null && gameObject.activeInHierarchy) RefreshDisplays();`
            if (this != null && gameObject.activeInHierarchy) Refresh();
            string newName = next >= 0 && next < list.Count && list[next] != null ? list[next].n : "<空>";
            Debug.Log("[Profile][BORDERSEL] `ToggleAvatarBorder`（离线全可选 · 循环切换）：旧「" + oldName + "」#(" + oldIdx + ") → 新「"
                    + newName + "」#(" + next + ")；顺序 0→1→2→3→4→0（落盘走 SetEquippedBorder）");
        }
    }
}
