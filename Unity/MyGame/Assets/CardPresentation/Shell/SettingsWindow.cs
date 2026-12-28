// SettingsWindow.cs — 主菜单设置窗（原版 `Main Menu Settings Window`，类 `SettingsMenu : GameWindowWithTabs`）
//
// 🆕 **2026-12-26（会话441 · B1 · 用户口径「设置回 vanilla」）就地订正**：
//   · `Online` 整页、General 页的 `Online Button`、开窗时的 NetRuntime 耦合 **已全部撤除**；
//     本窗现在只有原版五页 General / Media(节点名 Audio) / Account / Graphics / Support。
//   · 下文凡提「联机页 / Online Button / 本地模拟账户 / AcLocalNote」的段落均为历史记录；
//     账户与登录现行口径见 AccountState / LoginShowError 的 doc：离线只落官方失败词条，不假成功、不写账号态。
//
// ============================ 为什么这个文件现在才出现 ============================
// 它一直属于「阶段二**第 4 层**及以后，还没开」。后果是：**主菜单右上角那颗齿轮点了没反应**
//   （`MainMenuRuntime.cs` 只建了图、没接点击）= **静默失败**（本工程红线）。
// 2026-09-26 联机线开工，用户拍板「**联机页挂在设置窗里**，设置窗照原版建，先做 图像 / 音频 / 联机 三页」
//   ⇒ 连同窗壳一起建。判据全文 → `资料/联机P2P_设计与交接.md` §3·5。
//
// ============================ 照原版的部分（逐条有出处） ============================
// 出处 = `工具/menu_rect.py bundle_menus_assets_all "Main Menu Settings Window"` + 原始 JSON 实读。
//   · 根 `RectTransform_-7066813013973172314.json`：**`m_LocalScale = (0.9,0.9,0.9)`** ——
//     🔴 **只这一扇窗是 0.9**（`Rewards Base Submenu Variant` / `Shop Menu Variant` 都是 1）
//     ⇒ 子节点按**未缩放的矩形**摆，世界里的位置 = 屏幕中心 + 0.9 ×（矩形中心 − 屏幕中心）。
//     断言要用 `SettingsWindow.Screen(...)` 换算（别直接拿原版矩形当世界坐标 —— 那会差 11%）。
//   · `Menu Dark Background` 4574.60×2572.36，色 **(0,0,0,0.7725)**（无 sprite）。
//   · `Menu Area` [328.10,123.11]–[1602.50,966.19]：底图 `40k_popup`（Sliced，九宫格 169,160,169,160）
//     ```Mask``` [338.50,132.55]–[1592.62,956.39]；`Background fill` [510.62,132.55]–[1592.72,956.39]
//     = `40k_popup_texture` **Tiled**（`m_Type=2`，`ppuMultiplier=2.0` ⇒ 128/2 = **64 px 一格**）。
//     🔴 **2026-10-20（`A1204`）补记父链（铁律 5）**：原版这两颗**不是** `Menu Area` 的孩子 ——
//     `Menu Area > Generic Popup Background > Mask > Background fill`
//     （`Mask` 的 RT `-7710459438390476890`：`Mask` + `Image`，`Background fill` 的 `m_Father` = 它）。
//     我们**压平**成了 `Menu Area` 的三个孩子（`Node(area,"Mask",…)` + `Tiled(area,"Background fill",…)`）
//     —— ⚠️ **可见结果等价**（那把 `Mask` 也有一颗 `Image`，本意是裁 `Background fill`；而
//     `Background fill` 右沿 1592.72 只比遮罩右沿 1592.62 出 **0.10 px**、上下两边齐平 ⇒ 裁掉 0.10 px）。
//     ⛔ 改不改都行，**但别把它与下面那颗 `Mask Tabs buttons` 当成同一颗** ——
//     **它们矩形也不相等**（左沿 338.50 vs **338.2545**）、父子关系也不同。
//   · `Generic Popup Background / Mask` [338.50,132.55]–[1592.62,956.39]（`Mask` + `Image`，见上）。
//   · 🆕 **`Mask Tabs buttons`** [**338.2545**,132.5485]–[1592.6241,956.3875]
//     （`Image(40k_popup, Sliced, ppuMul 0.76)` + **`Mask(showMaskGraphic = 0)`**）
//     **是 `Tab Buttons` 的父级** ⇒ 那一列（含 `Separators`）**被裁**。
//     ✅ **2026-10-20（`A1204`）已落地**（`BuildTabs` 里 `ViewportClip.Hang` 那一颗）——
//     改前**整颗没有**（`Tab Buttons` 直挂 `Menu Area`）。逐字段判据 / 落法 / 更正 → `BuildTabs` 头注释，
//     矩形算式与「为什么不等于上面那颗」→ 常量 `TabsMaskL/TabsMaskT/TabsMaskR/TabsMaskB` 的 doc。
//   · `Generic Close Button` [1559.00,91.61] 75×75（`UI_Button_Round_background`）
//     + `Icon` [1568.31,101.86]–[1624.68,156.35]（`40k_bt_close`）。
//   · `Tab Buttons` 列 [328.10,123.10]–[506.52,966.19]（**178.42 宽**）。
//     🔴 **2026-10-17（A863）就地更正（铁律 5）**：这里原来写的是
//     「VLG **padTop 30** · spacing **0** · align **UpperCenter** · childControlWidth 1 · childControlHeight 0
//     ⇒ 每个键 **178.42 × 157.68**，从 y = 123.10+30 = **153.10** 起往下排」—— **四项里三项是错的**：
//     实读原版 `MonoBehaviour_-8185144684232147034`（= `Tab Buttons` 那颗 `VerticalLayoutGroup`，
//     `m_GameObject = -301262919896891482`）：
//     `m_Padding = (L 0, R 0, T **13**, B 0)` · `m_Spacing = **8.920000076293945**` · `m_ChildAlignment = **5**(MiddleCenter)`
//     · `m_ChildControlWidth = **0**` · `m_ChildControlHeight = 0` · `m_ChildForceExpandWidth = 1` ·
//     `m_ChildForceExpandHeight = 0` · `m_ChildScaleWidth = 0` · `m_ChildScaleHeight = 1`。
//     **五个键**各自的 `m_SizeDelta = (165.0, **157.68350219726562**)`（RT `-1745314864996450394` 等五份，逐份同值）。
//     ⇒ 每个键 **165 × 157.6835**，键顶步进 = `157.6835 + 8.92 = 166.6035`。
//     ⚠️ **别把 `menu_dump` 印的 `141.92` 当成设计值** —— 那一列是**屏幕 px**（= 157.6835 × 0.9，本窗根 `m_LocalScale 0.9`）；
//     同样地 `148.50`（键宽）与 `127.27×96.14`（图标）都是屏幕 px。
//     ⚠️ **横轴那半是 uGUI 的一个反直觉处**（不是笔误）：`m_ChildAlignment = 5` 时
//     `GetAlignmentOnAxis(0) = (5 % 3) × 0.5 = **1.0**（右）` ⇒ `ChildControlWidth = 0` 之下
//     **键贴栏的右沿、左留 `178.42 − 165 = 13.42`**（`GetStartOffset` 的 `surplus × align`）。
//     实读印证：键 x = 设计 **341.52…506.52**（屏幕 403.4…551.9）。
//     ⚠️ 竖轴 `GetAlignmentOnAxis(1) = (5 / 3) × 0.5 = 0.5`（居中）⇒ 5 个键时堆叠几乎占满、
//     首键顶 = **139.11**（屏幕 179.2，= 栏顶 123.10 + padTop 13 + 余量 3.0）。
//     🔴 **2026-10-19（A1183 + `A1186` 裁定 ①）就地更正（铁律 5）**：这里一度写「A1183 起是 6 页 ⇒
//     首键顶 = `TabTop(0, 6)` = **55.794**」—— **那条口径已被用户裁定撤掉**：栏里**只放原版那 5 个键**
//     （`Online` 不进这条栏，它的入口改到 `General` 页那颗钮上 —— 见 `GenOnlineEntry`）。
//     ⇒ **键数回到 5、`TabTop(0, 5)` = 139.09624**（= 原版 prefab 的真值档）。
//     ⚠️ 6 键那一档的几个数（`content` 990.701 · `surplus` −160.611 · 首键顶 **55.794** ·
//     上溢出 67.31 / 下溢出 80.31）**留着当判别式**：哪天有人再往 `specs` 里塞一格，这几条数会立刻回来。
//     ⛔ 别再按「n 页 ⇒ 首键顶 = 某个固定数」背 —— 起排算式只有 `TabTop(i, n)` 一处。
//   · `Separators` [505.07,103.11]–[507.97,986.19]（`40k_Separator_Fade_Sides_Vertical`）。
//   · 内容区 `Tab Content` [506.52,123.11]–[1538.78,966.19]；页标题 `Tab Title` [596.52,189.24]–[1538.78,259.24]
//     （**fs 55 · 左对齐**，实测 `m_HorizontalAlignment=1`）。
//   · 音频页（原版 `Media Tab`）：`Audio Settings` [596.52,**280.147**]–[1280.71,**630.947**]（自读原版实测
//     **280.146985 / 630.946972**，组高 **350.800**），内含 **3 行**、从顶往下。
//     🔴 **2026-10-05 就地更正**：原来这里写「**3 行 × 105 高**」—— **错了**。三行 `… Container` 的
//     `sizeDelta.y` 是 **105 / 106 / 106**（不相等），行顶真值 = **280.147 / 396.414 / 513.680**：
//     组高 350.800 − 三格 317 = 33.800 的余量被 VLG（`ctrlH=0` + `expandH=1`）**每格均摊 11.2667**
//     ⇒ 行顶**步进** = 行高 + 11.2667（= 116.2667 / 117.2667），**不是** 105。
//     ⚠️ 组底 630.947 **比末行底（619.680）低 11.267** —— 那截是 force-expand 的余量，**不是第四行**。
//     🆕 **2026-10-17（T17）**：组底下面就是 `Visual Settings`（[596.52,630.94]–[1485.60,929.50]）>
//     `WindowMode Selector` 行 [596.52,630.94]–[1431.37,690.34]（`Dropdown` 400.67×59.40 + `Template`；
//     `Media Tab` 的 `PlatformBasedComponents`：**PC 档才显示**、android/iOS 关）。
//   · 图像页（原版 `Graphics Tab`）：`Content` [506.52,267.71]–[1538.89,966.19]（VLG）；
//     `Quality Selector` 行 [551.52,267.71]–[1386.37,327.10]（下拉框到 x=952.18、**文字在框右边** [978.86…]）；
//     🆕 **2026-10-17（T17）**：第二条 = `Text In Hand  Selector` [551.52,350.10]–[1386.37,409.50]
//     （`Text in Hand DropDown` 400.67×59.40 + `Template`，VLG spacing 23；运行时**显示**）。
//     勾选行在 `Scroll View` [551.52,432.50]–[1538.89,954.00] 里，`Content` x 563.52–1018.73、
//     **每行 75.641 高、步长 80.641**（🔴 2026-10-10 A176 就地订正：这里原来写「76 高、步长 80.6」，
//     是四舍五入 —— A172 已按原版 `m_SizeDelta.y = 75.64099884033203` + VLG `m_Spacing 5` 精确化）。
//     运行时两种排法（那一行在不在）见 `SmallScreenRow` / `GfxContentH(bool)` 那两处。
//   · `Debug Buttons` 那一排**不建** —— 全量反编译 `SettingsMenu__Awake.c` 里对它 `SetActive(false)`（调试层）。
//
// ============================ 🔴 我们挑的 / 查不到的（不许冒充原版） ============================
//   ① **「联机」这一页原版没有**（搜过 Online/Network/Server/Connect/Region/Ping/Multiplayer/Matchmak，
//      设置窗里一个都没有）⇒ 这一页是**新增设计**（用户 2026-09-26 的规格）。
//   ② **页签文案**：解包里那几个 `Tab Toggle Title` 的 `m_text` 是**西班牙语**（`Gráficos`/`Soporte`/`Cuenta`，
//      第 2 页是 `Multimedia`）、TMP **没挂 I2 词条** ⇒ 英文正式文案本地拿不到。我们写
//      **Graphics / Audio / Online**（英文，与工程别处「先用英文」的口径一致），**这是我们的选择**。
//   ③ **原版五页【全部建了】**（`General` / `Media`→节点名 `Audio` / `Account` / `Graphics` / **`Support`**）
//      + **我们自己加的 `Online`**（见 ①）⇒ **内容页共 6 页**，而**页签栏只有 5 格**。
//      🔴 **2026-10-19（`A1186` 裁定 ①）**：栏里**逐位照原版那 5 个键**（`General / Audio`(原版 `Media`)
//      `/ Account / Graphics / Support`），**`Online` 不在栏里** —— 原版那条栏是 `VerticalLayoutGroup`
//      + **居中对齐** ⇒ 多一格会把原版那 5 格**整体上移 41.65px** 并两头溢出（67.3 / 80.3）
//      ⇒ 用户裁定「保住原版 5 格、逐位不变」。`Online` 的入口 = **`General` 页上一颗文字钮**（裁定 ②），
//      见 `GenOnlineEntry`；⛔ **不画图标**（原版那一族 5 张专用图标一张都没多出来，借哪张都是替原版表态）。
//      🔴 **2026-10-19（A1183）就地更正（铁律 5）**：这里原来写「原版 5 页里 **`Support` 仍未建**
//      —— 整页外链，另立账」。**`Support` 页 2026-10-19 已建**（A1183）⇒ 「原版五页」现在**全在建里**，
//      **六页里没有一格是空的**（`_pages` 那六条 + `BuildTabs` 那五条 `specs`）。
//      ⛔ **点了没实现的页要出声、不静默**。
//      🔴 **语言下拉在 `General` 页**（原版页签序里 General 也是第一个）。
//   · `Support Tab`（原版第 5 页，🆕 2026-10-19 `A1183`）：**整页五个外链钮**，
//     `urlButton` 四条（FAQ / Contact / Privacy Policy / Terms of Service）+ `Support Button`
//     （`SupportTab__OnClickSupport` → `HelpshiftManager.ShowFAQ`，**PC 档关着**）。
//     逐层的显隐表（`PlatformBasedComponents` 三档）与逐值出处 → `Sp*` 常量那一段的头部注释。
//   ③·b 🔴 **`Account` 页的原版行为要把「服务器那半」如实标出来**（本仓红线：不许静默失败）：
//      `AccountTab__Login / _Register / _SwitchAccount / _Logout / _ResetPassword / _OnSuscribe /
//      _InactivateAccount`（`d:/2/tools/decomp_full/`）**每一步都打 PlayFab**（`LoginWithEmailHelper.Login` /
//      `PlayerDataManager.SendAccountConfirmationEmail` …）。**原版服务器已关**（`项目任务.md`）⇒ 我们
//      **本地模拟**这七步（写 `PlayerPrefs` + 在页面上/日志里**明说这是本地模拟**），⛔ 不假装登录成功。
//      逐条的判据与「哪一半是本地模拟」→ `AccountState` 那一段的 doc。

//   ④ **联机页的页面标题、说明行、状态行**都是我们写的文案。
//   ⑤ 原版勾选图与下拉框底的 **sprite PathID 没解出名字**（`-5728790147372056906` / `4411787853012002210`
//      / `4198243566598287219`，UnityPy 按 PathID 反查没查到）⇒ 勾选改用原版**别处**在用的
//      `40K_toggle_on/off`，下拉框底用 `40K_button`。**这是我们的选择**，记在正本 §九。
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;              // 🆕 A176：`GraphicsSettings.currentRenderPipeline`
using UnityEngine.Rendering.Universal;    // 🆕 A176：`UniversalRenderPipelineAsset.renderScale`

namespace CardPresentation
{

    /// <summary>设置窗的原版五页（页签可见序 General → Media → Account → Graphics → Support）。</summary>
    public enum SettingsTab { General = 0, Audio = 1, Account = 2, Graphics = 3, Support = 4 }

    public partial class SettingsWindow : GameWindow
    {
        // ============================================================ 常量（出处见文件头）

        /// <summary>根 `m_LocalScale`。**只这一扇窗是 0.9**，别抄到别的窗上。</summary>
        public const float RootScale = 0.9f;

        /// <summary>🔴 **2026-10-10（`A1216`）：本窗那一族 `Button Text` 的 `AspectRatioFitter` 比值。**
        /// <para>原版 `Main Menu Settings Window` 里 **36 颗 `Button Text`** 几乎每一颗都挂着**同一颗**
        /// `AspectRatioFitter`：`m_Enabled = 1` · `m_AspectMode = 1`（**`WidthControlsHeight` 宽控高**）·
        /// `m_AspectRatio = 5.140573024749756`（逐颗实读；`MonoBehaviour_-1179297001111847002.json` 等）。
        /// 判据全文 → `资料/普查产出_第十会话/R3_三笔查实.md` §三·逐颗表。</para>
        /// <para>🔴 **它意味着 prefab 里存的 `m_SizeDelta.y` 不是运行期高度** —— 跑起来那一刻
        /// `AspectRatioFitter.UpdateRect` 会把**高改写成 `宽 ÷ 比值`**（**保中心、不动 x**）。
        /// ⇒ 凡我们照 prefab 字段抄「框高」的地方，都在按一个**原版跑不到的**值摆字
        /// （本窗这一族一共 **9 颗**：见 `GenBtnTxt*` · `AcBtnText` · `AcSocTxt*`）。</para>
        /// <para>⚠️ **`m_AspectMode = 1` 是「宽控高」不是「高控宽」** —— 方向反了会算出 5.14 倍而不是 1/5.14。</para></summary>
        public const float ArfAspectRatio = 5.140573024749756f;

        public const float PopL = 328.10f, PopT = 123.11f, PopR = 1602.50f, PopB = 966.19f;
        /// <summary>`Generic Popup Background / Mask` 那一颗（RT `-7710459438390476890`，`Mask` + `Image`）的矩形。
        /// ⚠️ **它【不是】** `Tab Buttons` 的父级 —— 两者矩形**同高同右**、**左沿差 0.25**（见 <see cref="TabsMaskL"/>）。
        /// ⚠️ 本文件把它**压平**建在 `Menu Area` 底下（`Build()` 那句 `Node(area, "Mask", …)`）、
        /// `Background fill` 也抬成了兄弟 —— 见文件头那条「补记父链」。</summary>
        public const float MaskL = 338.50f, MaskT = 132.55f, MaskR = 1592.62f, MaskB = 956.39f;
        /// <summary>🔴 **`Mask Tabs buttons`**（= **`Tab Buttons` 的父级**、那一列真正的裁切框）**自己的矩形**。
        /// <para>逐字段来源 = `RectTransform_-423328652650053722`：`m_AnchorMin (0,0)` · `m_AnchorMax (1,1)` ·
        /// `m_Pivot (0.5,0.5)` · `m_AnchoredPosition (**0.139892578125**, **0.178985595703125**)` ·
        /// `m_SizeDelta (**−20.023799896240234**, **−19.2450008392334**)`；父 = `Menu Area`
        /// （RT `-8564182181658067034`：`m_SizeDelta (1274.3934326171875, 843.083984375)` · pivot (0.5,0.5)
        /// · `m_AnchoredPosition (5.2993998527526855, −4.646999835968018)`，父 = 窗根 pivot(0.5,0.5)@(960,540)）。</para>
        /// <para>**算式**（uGUI `RectTransform` 语义，本仓唯一一份推导 → `工具/menu_rect.py` 文件头）：
        /// `Menu Area` 实际矩形 = `[328.1027,123.1050] – [1602.4961,966.1890]`
        /// （= 中心 (965.2994,544.6470) ∓ 半宽半高）⇒ 本件
        /// `x1 = 328.1027 + 0.139893 + |−20.0238|/2 = **338.2545**` ·
        /// `x2 = 1602.4961 + 0.139893 − 20.0238/2 = **1592.6241**` ·
        /// `y1 = 123.1050 + 0.178986 + 19.2450/2 = **132.5485**` ·
        /// `y2 = 966.1890 + 0.178986 − 19.2450/2 = **956.3875**`。</para>
        /// <para>⚠️ **左沿 338.2545 ≠ `MaskL` 338.50（差 0.2455）** —— 那颗兄弟的 `m_SizeDelta.x = −20.268`、
        /// `m_AnchoredPosition.x = 0.262024`（各自的值），**别把两颗当同一颗**。
        /// 判据（独立复算）= `python -I 工具/menu_rect.py bundle_menus_assets_all "Main Menu Settings Window"
        /// --depth 3 --no-ancestor-scale` 印的 **`Mask Tabs buttons  338.25  132.55  1592.62  956.39`** ✓
        /// （`menu_dump.py --rt -423328652650053722` 的屏幕读数 **`400.4 173.3 1529.4 914.7`** 也同源）。</para>
        /// <para>⚠️ **这 0.2455 目前【裁不到任何东西】**：遮罩下最靠左的**绘制件**是键（左沿 341.52）、
        /// 再往左只有 `Tab Buttons` 那颗**裸节点**（328.10，不画）—— 338.25 与 338.50 之间一片空白
        /// ⇒ 用哪个数**可见结果相同**。仍然照原版取 338.2545：**将来若往那一列左边加件，差的正是这一条线**。</para></summary>
        public const float TabsMaskL = 338.2545f, TabsMaskT = 132.5485f, TabsMaskR = 1592.6241f, TabsMaskB = 956.3875f;
        public const float FillL = 510.62f, FillT = 132.55f, FillR = 1592.72f, FillB = 956.39f;
        public const float ShadeW = 4574.60f, ShadeH = 2572.36f;
        public static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.7725f);

        public const float CloseL = 1559.00f, CloseT = 91.61f, CloseR = 1634.00f, CloseB = 166.61f;
        public const float CloseIconL = 1568.31f, CloseIconT = 101.86f, CloseIconR = 1624.68f, CloseIconB = 156.35f;

        public const float BarL = 328.10f, BarT = 123.10f, BarR = 506.52f, BarB = 966.19f;
        /// <summary>左栏 `VerticalLayoutGroup` 的 **`m_Padding.m_Top = 13`**（`m_Left = m_Right = m_Bottom = 0`）。
        /// 🔴 **2026-10-17（A863）就地更正**：原来是 **30** —— **原版是 13**
        /// （实读 `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-8185144684232147034.json`
        /// 的 `m_Padding`；那一颗的 `m_GameObject.m_PathID = -301262919896891482` = 本窗的 `Tab Buttons`）。
        /// ⛔ 别与 `MainMenuSubmenuWindow.BarPadTop`（奖励窗 / 商店 / 收藏窗那一族，**120 / 20 / 30**）混 —— 本窗不走那个基类。
        /// <para>🔴 **2026-10-23（A13 · 界面线第四批）就地订正（铁律 5）**：这一行原来错两处 ——
        /// ① 类名写成 `MenuWindowBase`：**全仓没有这个类**（`grep "class MenuWindowBase"` 零命中）；
        ///    `BarPadTop` 的真身是 `Shell/MainMenuSubmenuWindow.cs:51` 的虚属性（基类缺省 = `BarPadTopBase = 120`，
        ///    逐窗覆写：`Shell/ShopWindow.cs:101 = 20` · `Shell/CollectionWindow.cs:143 = 30` · 奖励 / 社交不覆写 ⇒ 120）。
        /// ② 三个数写的是 `120 / 120 / 30` ⇒ **商店那一格是 20**，不是 120。
        ///    （版本痕迹：`HEAD` 那一版还是 `120 / 117.7`；A5 同日先把 117.7 修成 `120 / 120 / 30`，
        ///     **本批才把商店那格改成 20** —— 两个错是**先后**改的，别以为 A5 那一版就是对的。）
        ///    判据 = 原版 prefab **逐窗现读**（`python -I -X utf8 工具/menu_dump.py bundle_menus_assets_all "&lt;窗&gt;" --depth 3 --no-sprite`
        ///    ⇒ 那一行 `Tab Buttons` 尾部的 VLG 参数）：
        ///    `Shop Menu Variant` = **`spacing=-20.0 … pad=0,0,20,0`** ·
        ///    `Rewards Base Submenu Variant` = `spacing=0.0 … pad=0,0,120,0` ·
        ///    `Collection Menu Variant` = `spacing=0.0 … pad=0,0,30,0`。
        ///    （`RectOffset` 的序列化次序 = left,right,**top**,bottom ⇒ 第三个 0 后面那个数就是 `padTop`。）
        ///    同一组数另见 `资料/普查产出_1023e/A9_界面第三批.md` §2.1（⛔ 别只改本行、不改那边的读数来源）。</para></summary>
        public const float BarPadTop = 13f;
        /// <summary>同上的 `m_Padding.m_Bottom`（原版 **0**）。**单列出来只为把起排算式写全** ——
        /// uGUI 的 `GetStartOffset` 把 `padding.vertical` 算进 requiredSpace。</summary>
        public const float BarPadBottom = 0f;
        /// <summary>页签那一格的**高** —— 原版五个键各自的 `m_SizeDelta.y = **157.68350219726562**`
        /// （`RectTransform_-1745314864996450394` 起五份，逐份同值；`m_ChildControlHeight = 0` ⇒ 用各自的 sizeDelta）。
        /// 🔴 **2026-10-17（A863）就地更正**：旧值 `157.68` 是四舍五入（差 0.0035），改成**序列化原文**。
        /// ⚠️ `menu_dump` 印的 **141.92** 是**屏幕 px**（× 根上那层 0.9），**不是**设计值 —— 见文件头那条更正。</summary>
        public const float TabBtnH = 157.68350219726562f;
        /// <summary>键与键之间的**缝** —— 原版 VLG `m_Spacing = 8.920000076293945`。
        /// 🔴 **2026-10-17（A863）新加**：原来**没有这一项**（等价于 spacing 0）⇒ 键顶步进少了 8.92。
        /// ⛔ 步进别在别处再写一个数（`TabStep = TabBtnH + TabGap` 那一条是唯一出处）。</summary>
        public const float TabGap = 8.920000076293945f;
        /// <summary>键顶步进 = 高 + 缝（**唯一一处**）。</summary>
        public const float TabStep = TabBtnH + TabGap;              // 166.6035
        /// <summary>键那一格的**宽** —— 原版五个键各自的 `m_SizeDelta.x = 165.0`（`m_ChildControlWidth = 0`）。
        /// 左沿 = `BarR − TabW = 341.52`（原版实测设计值 341.52…506.52）——
        /// ⚠️ **贴右沿、不是居中**：`m_ChildAlignment = 5` 时 uGUI 的 `GetAlignmentOnAxis(0)` 是
        /// `(5 % 3) × 0.5 = 1.0`（右），与它 `GetStartOffset` 的 `surplus × align` 合起来就是这个 13.42。</summary>
        public const float TabW = 165f;
        /// <summary>键的左沿（**唯一一处**：贴栏的右沿往里 13.42 —— 见 `TabW`）。</summary>
        public const float TabL = BarR - TabW;                      // 341.52
        /// <summary>🆕 **2026-10-17（A1251）**：`Support` 键右上那颗 `Badge Highlight` 的几何。
        /// <para>判据 = `python -I 工具/menu_dump.py bundle_menus_assets_all "Main Menu Settings Window" --depth 6`
        /// 现读（屏幕 px，根 `m_LocalScale = 0.9`）：`Support > Badge Highlight 519.7,787.6 → 551.2,819.1
        /// **31.50×31.50**`、子件 `OneText 519.7,788.5 → 551.2,820.0`。</para>
        /// <para>⇒ 折回**设计 px**（`x = 960 + (屏 − 960)/0.9`、`y = 540 + (屏 − 540)/0.9`）：
        /// 红点 = `[470.778, 815.111] – [505.778, 850.111]`（**35×35**；图 `40K_notification_number`
        /// 65×65 + `preserveAspect`）；`OneText` 同框、**比它低 1 设计 px**（屏上 +0.9）。</para>
        /// <para>相对**键那一格**：右沿差 `506.52 − 505.778 = 0.742`、顶差 `815.111 − 805.510 = 9.601`
        /// （键顶 = `TabTop(4, 5)` = 805.510253…）。⇒ 本件用「贴右上角」的相对偏移，键数变了也不会飘。</para></summary>
        public const float BadgeW = 35f, BadgeRightGap = 0.742f, BadgeTopOff = 9.601f;
        /// <summary>竖轴对齐系数 = 原版 VLG `m_ChildAlignment = 5 (MiddleCenter)` 的
        /// `GetAlignmentOnAxis(1) = (5 / 3) × 0.5 = **0.5**`（`CalcAlongAxis` 里那个 `align`）。
        /// <para>🔴 **这一项是「原版没在别的键数下出现过」的读数**（原版 `SettingsMenu` 恒为 5 页 ——
        /// 全量反编译里 `SettingsMenu*` 一次都没调过 `TabButtons.AddTabButton / RemoveTabButton`，
        /// 那 5 个键就是 prefab 里序列化的 5 个）⇒ 照 uGUI 语义，**键数与原版不同时余量重新分摊**：
        /// **5 个键 ⇒ 余量 +5.99（首键顶 139.09624，= 原版真值档）**；6 个键 ⇒ 余量 **−160.61**
        /// （首键顶 **55.794**，**上溢出栏 67.31 / 下溢出 80.31** —— `MiddleCenter` 在余量为负时就是两头对半溢出）。
        /// 🔴 **2026-10-19（`A1186` 裁定 ①）**：用户裁定**栏里就放原版那 5 个键**（键数与原版相同）
        /// ⇒ 本项**照原版语义落地**、那个 6 键档**不再出现**；⛔ **常量一个字没动**（`0.5` 是原版字段值）。
        /// ⚠️ 当时列的那三条里，**「改上对齐」与「缩键高」随裁定①作废**（键数回 5 ⇒ 余量又是正的）
        /// —— 记在这里只为「别再翻案」，那条栏本来就只有 5 个键、回到原版即是正解。
        /// 🔴 **2026-10-20（`A1204`）就地更正（铁律 5）**：那三条的**第三条**原来被写成
        /// **「补原版 `Mask Tabs buttons` 那层遮罩」也算一条备选、一并作废** —— **那是错的**：
        /// 那层遮罩**不是**为「6 键溢出」配的补救，它是**原版本来就有的父级节点**
        /// （`Menu Area > Mask Tabs buttons > Tab Buttons`）⇒ 按铁律 11「与原版不符的**全部都要做**」
        /// 它**必须**落地、与键数无关。
        /// 📌 下面那句「原版 `Tab Buttons` 的父级上那层 `Mask` 我们**没实现**（本窗不在本件范围）」
        /// **也已不成立**：**`A1204` 已把它补上**（`BuildTabs` 里 `ViewportClip.Hang` 那一颗，
        /// 判据与落法见那段头注释）。</para></summary>
        public const float TabAlignY = 0.5f;
        /// <summary>第 `i` 个页签的**顶边**（设计 px，未过 `Screen()`）。**唯一一份**起排算式，
        /// 逐句照 uGUI `HorizontalOrVerticalLayoutGroup.GetStartOffset`：
        /// `startOffset = padding.top + (栏高 − (content + padding.vertical)) × align`。
        /// <para>⚠️ 调用方必须传**实际建了几个键**（`n`）—— 余量按 `n` 分摊，写死 5 会算错（铁律 5·c）。</para></summary>
        public static float TabTop(int i, int n)
        {
            float content = n * TabBtnH + (n - 1) * TabGap;
            float surplus = (BarB - BarT) - (content + BarPadTop + BarPadBottom);
            return BarT + BarPadTop + surplus * TabAlignY + i * TabStep;
        }
        public const float BarSepL = 505.07f, BarSepT = 103.11f, BarSepR = 507.97f, BarSepB = 986.19f;

        public const float TabsL = 506.52f, TabsT = 123.11f, TabsR = 1538.78f, TabsB = 966.19f;
        public const float TitleL = 596.52f, TitleT = 189.24f, TitleR = 1538.78f, TitleB = 259.24f;
        public const float PageTitleFontPx = 55f;       // 实测 `Tab Title` fs=55

        // 音频页
        public const float AuL = 596.52f, AuR = 1280.71f;
        /// <summary>`Audio Settings` 组的顶 / 底。原版 `RectTransform -1942814961158094938`：
        /// `anchoredPosition.y = 89.10002136230469`、`sizeDelta.y = 350.79998779296875`
        /// （锚在 `Media Tab`（绝对 506.517765,123.105008→1538.776429,966.188992）的 (0,0.5)→(0.75,0.5)）
        /// ⇒ 绝对 **280.146985 → 630.946972**。⚠️ 旧值写的 280.15/630.95 是**四舍五入**后的。
        /// 🔴 组底**不是**末行的底（末行底 = 619.680）—— 见数组注释里的 force-expand 余量。</summary>
        public const float AuT = 280.146985f, AuB = 630.946972f;
        /// <summary>🔴 **三行的行顶**（原版真值，**逐行给**）。
        ///
        /// <para>出处 = `python 工具/menu_dump.py bundle_menus_assets_all "Audio Settings" --depth 3 --md`
        /// （该工具的 VLG 仿真带 `--verify-layout`，逐 fixture 与手算值对过；本文件这一组数也照它的算式复算过）。
        /// 原版 `Audio Settings` 挂 `VerticalLayoutGroup`：`m_Spacing = 0`、`m_Padding = 0`、
        /// `m_ChildAlignment = 0 (UpperLeft)`、**`m_ChildControlHeight = 0`**、**`m_ChildForceExpandHeight = 1`**。
        /// 三格 `sizeDelta.y = 105 / 106 / 106`（合计 317）⇒ 组高 350.799988 的余量 33.799988 由
        /// `flexible = Max(自己的, 1)` 均摊 ⇒ `fmul = 33.799988 / 3 = 11.266662`。
        /// **行顶步进 = 行高 + fmul** ⇒ 280.146985 → **396.413648** → **513.680310**。</para>
        ///
        /// <para>🔴 **别再用「`AuT` + 序号 × 一个行高」推** —— 那正是旧值（280.15 / 385.15 / 490.15）的错源
        /// （三行行高**不相等**，而且每格还要再涨 fmul）。`AuRowTops[0]` 恒等于 `AuT`（原版第一行的顶就是组顶）。
        /// 位置差：第 2 行 **−11.26**、第 3 行 **−23.53**（我们比原版偏上）。</para></summary>
        public static readonly float[] AuRowTops = { 280.146985f, 396.413648f, 513.680310f };
        /// <summary>三行各自的行高 = 原版三个 `… Container` 的 `sizeDelta.y`（**105 / 106 / 106**）。
        /// ⚠️ 与「行顶步进」（= 行高 + 11.266662）**不是一回事**，别混（`ctrlH=0` ⇒ 容器自己只有这么高，
        /// 多出来的 11.2667 是**格**里的空隙，容器贴在格的顶上）。</summary>
        public static readonly float[] AuRowHs = { 105f, 106f, 106f };
        /// <summary>行内摆法（原版，三行同值）：`Label` 的**顶** = 行顶 **− 13.5**；`… Slider` 的**中心** = 行中心 **+ 11.1**。
        /// <para>算据：`Label` 锚 `(0,0.5)→(0.5,0.5)`、pivot `(0,0.5)`、`anchoredPosition = (0,+35)`、
        /// `sizeDelta.y = 62/63/63` ⇒ 顶 = 行中心 − 35 − 高/2 ⇒（行高 105 时）280.146985+52.5−35−31 = **266.647** = 行顶 − 13.5，
        /// 行高 106 时同理（+53−35−31.5 = +(−13.5)）。
        /// `… Slider` 锚 `(0,0.5)→(1,0.5)`、pivot `(0.5,0.5)`、`anchoredPosition = (0,−11.1)`、`sizeDelta.y = 13`
        /// ⇒ 中心 = 行中心 + 11.1。**逐行实测**：343.747 / 460.514 / 577.780（= 行顶 + 63.60 / +64.10 / +64.10）。</para>
        /// 🔴 简报里那句「滑块中心在行顶 **+63.8**」是**近似**（63.6 与 64.1 的折中）——
        /// 本文件按**逐行真值** `行中心 + 11.1` 落地，别按 63.8 抄成一个常数。</summary>
        public const float AuLabelTopOff = -13.5f, AuSliderCyOff = 11.1f;
        /// <summary>三行 `Label` 各自的高（原版 `sizeDelta.y`：Music **62**、Sound effects / Voiceovers **63**）。
        /// 🔴 旧代码这里写死 `t + 62f`（三行都 62）—— 第 2、3 行各差 1px。</summary>
        public static readonly float[] AuLabelHs = { 62f, 63f, 63f };
        /// <summary>🆕 **2026-10-20（`A1201`）**：三行 `Label` 各自的**横幅锚点跨度** = 原版那一颗的
        /// `aMax.x − aMin.x`（`aMin.x` 恒 **0**、`m_SizeDelta.x` 恒 **0** ⇒ **框宽全由锚点给**）。
        ///
        /// <para>判据 = `python 工具/menu_rect.py bundle_menus_assets_all "Audio Settings" --depth 3 --cs`
        /// （prefab 原值，不跑布局）逐字：
        /// · `Music Container > Label`　　　`N(2,"Label", 0,0.5, **0.5**,0.5, 0,0.5, 0,35, 0,62)`
        /// · `FX Container > Label`　　　　`N(2,"Label", 0,0.5, **1**,0.5,   0,0.5, 0,35, 0,63)`
        /// · `Voiceovers Container > Label` `N(2,"Label", 0,0.5, **1**,0.5,   0,0.5, 0,35, 0,63)`
        /// ⇒ **只有 `Music` 那一颗是半行**。第二路复核（跑布局后的读数，`python 工具/menu_dump.py
        /// bundle_menus_assets_all "Audio Settings" --depth 3`）：三颗的宽 = **307.89 / 615.77 / 615.77**
        /// （屏幕 px；615.77 ÷ 2 = 307.885 ⇒ 与「半行」逐位吻合）。</para>
        ///
        /// <para>🔴 **框宽（= 折行宽）的算式 = 行宽 × 本值**，行宽 = `AuR − AuL`（= 原版 `Audio Settings`
        /// 组宽，逐字段 = `0.75 × 1032.26 − 90` = 684.195 设计 px；见 `BuildAudioPage` 里
        /// `Node(box, …)` 那一句 —— 三行容器撑满组宽）。⛔ **别一刀切取同一个数**：
        /// 旧代码三颗一律传 `AuR − AuL`（整行）⇒ **`Music` 那一格放宽了一倍**（静默，
        /// 因为 `CheckAutoFit` 只断「渲出来 ≤ 框」而那一行的字本来就短）。</para></summary>
        public static readonly float[] AuLabelAnchorWs = { 0.5f, 1f, 1f };
        /// <summary>滑块轨道宽 —— 取**本页容器宽**（原版 Media 页容器撑满 684.19）。
        /// ⚠️ `WfSlider` 自己的常量 561.08 来自**战斗内**那根，别混。</summary>
        public const float AuTrackW = 684.19f;
        /// <summary>🆕 **2026-10-05（A96）**：滑块轨道的**高** —— 原版那三根 `… Slider` 的
        /// `m_SizeDelta.y = **13**`（三根同值，实读 `RectTransform_-5607048967920844890` /
        /// `3300864807740932006` / `6026471101496917926`：锚 `(0,0.5)→(1,0.5)`、`m_LocalScale=(1,1,1)`）。
        /// 🔴 **这是【未缩放】的设计值，传进 `WfSlider` 之前必须过 `RootScale`** ——
        ///   本窗根 `m_LocalScale = 0.9` 是**烘进矩形**的（见 `Screen()` 的注释），而 `WfSlider`
        ///   是按**画布 px** 画的（和 `AuTrackW` 同一条规矩）⇒ 实传 `AuTrackH * RootScale` = **11.7**。
        ///   ⛔ **别传裸 13** —— 那比原版**大 11%**（本文件头第 13-14 行那条坑）。
        /// ⚠️ 判据复核：`python 工具/menu_dump.py bundle_menus_assets_all "Audio Settings" --depth 3 --no-sprite`
        ///    → 那三行的「宽×高」列 = **11.70**（= 13 × 0.9，屏幕上就是这个数）。</summary>
        public const float AuTrackH = 13f;

        // 图像页
        public const float GfxL = 506.52f, GfxT = 267.71f;
        public const float QualL = 551.52f, QualT = 267.71f, QualR = 1386.37f, QualB = 327.10f;
        public const float QualBoxR = 952.18f;          // 下拉框右边缘
        public const float QualTextL = 978.86f;         // 框右边那行字
        /// <summary>🆕 **2026-10-19（战斗线 `T16` · 命中区全仓普查）**：原版 `Quality DropDown` 那颗
        /// `Image` 的 **`m_RaycastPadding = (-25, -16.7, -25, -25)`**（分量序 **L,B,R,T**；**负 = 外扩**）。
        /// <para>判据 = `bundle_menus_assets_all` 直读：`GameObject/Quality DropDown.json` 的 Image 组件
        /// = `MonoBehaviour_3513533195063033766.json`（`m_RaycastTarget = 1` · `m_Enabled = 1` ·
        /// `m_Type = 0` Simple · `m_PreserveAspect = 0`），同节点 `RectTransform_728286333235199910.json`
        /// 的 `m_SizeDelta = 400.66641 × 59.39850`（= 我们的 `QualL…QualBoxR × QualT…QualB`，逐位相同）。
        /// ⇒ 原版命中矩形 = **450.67 × 101.10**（`400.67+25+25` × `59.40+16.7+25`）；
        /// 旧口径只传未加 pad 的 400.66×59.39 ⇒ **上下各漏 16.7 / 25、左右各漏 25**。</para>
        /// <para>⚠️ 本窗根有烘进矩形的 `RootScale 0.9` ⇒ pad 也在**未缩放设计 px** 里加，
        /// 再过本窗的 `Screen()`（与 `QualL` 等常量同一帧）；⛔ 别加在 `Screen()` 之后。</para>
        /// <para>⚠️ 外扩算式一律走 `MenuDraw.PaddedRect`（「正值缩小、负值扩大」的全工程唯一一份）。</para></summary>
        public static readonly Vector4 QualityPad = new Vector4(-25f, -16.7f, -25f, -25f);
        /// <summary>🔴 **2026-10-10（`A1210①`）：下拉框里那颗**值文本**（原版
        /// `Quality Selector > Quality DropDown > Label` = `TMP_Dropdown.m_CaptionText`）的框顶 / 框底。**
        /// <para>判据（现读）= `python -I 工具/menu_dump.py bundle_menus_assets_all "Main Menu Settings Window"
        /// --depth 12 --no-sprite --no-ancestor-scale`：那一颗 = **`561.5 … 942.2` × `274.7 … 321.1`**
        /// （= **380.67 × 46.40** 设计 px）；`python 工具/menu_rect.py bundle_menus_assets_all "Quality DropDown"
        /// --depth 2` 印的是同一块的**屏幕**帧（`601.37…943.97 × 301.23…342.99`）——
        /// ⚠️ 屏幕帧回设计帧**不是简单除 0.9**，要绕过窗根那个中心（见 `Screen()`）：
        /// x 走 `960 + (屏 − 960) ÷ 0.9`、y 走 `540 + (屏 − 540) ÷ 0.9` ⇒ 换算出来**正是上面同一对数**。
        /// 判据全文 → `资料/普查产出_第十会话/R4_布局刻度族查实.md` §3·②。</para>
        /// <para>🔴 **左右内缩 = 10**：`QualL + 10 = 561.52` / `QualBoxR − 10 = 942.18` ——
        /// 与 `General Tab > LanguagesDropdown > Label` **同一档**（`GenCapInset`）：
        /// **它们是同一个 `TMP_Dropdown` 模板**（同 prefab 里 `Text in Hand DropDown > Label` 也逐值相同）
        /// ⇒ 字号 / 色 / 内缩三样**直接复用 `GenCapFontPx` / `GenCapColor` / `GenCapInset`**，
        /// ⛔ 别各抄一份（两处写同一条规则 = 迟早不一致）；**只有框的位置**是这一颗自己的。
        /// ⛔ **别拿 `QualT` / `QualB` 当它的框** —— 那是**整行**（含说明字）的高 59.39，不是这颗 caption 的 46.40。</para>
        /// <para>⚠️ 字号 18 / 基准 14 / 自适应 `18~40` / 折行 0 / `Left/Middle` / 色 `(0.67,0.67,0.67,1)`（灰）
        /// —— 四格与语言那颗**逐值相同**，见 `Quality Value` 那个调用点。</para></summary>
        public const float QualLabelT = 274.70f, QualLabelB = 321.10f;
        public const float ChkL = 563.52f, ChkT = 432.50f, ChkR = 1018.73f;
        /// <summary>勾选行的**行高 / 步进**（**未缩放**设计 px）。
        /// 🔴 **2026-10-07（A172）精确化**：原版那一行的 `m_SizeDelta.y = 75.64099884033203`、VLG `m_Spacing 5`
        /// ⇒ 行高 **75.641**、步进 **80.641**（旧值 76 / 80.6 是四舍五入，第 3 行就攒出 0.12 px）。
        /// 步进取「行高 + spacing」，⛔ 别各写一个数（两处写同一条规则 = 迟早不一致）。</summary>
        public const float ChkRowH = 75.641f, ChkRowGap = 5f, ChkRowStep = ChkRowH + ChkRowGap;
        /// <summary>勾选行在原版 `Scroll View > Viewport > Content` 里的**第几行**（0 起）——
        /// 🔴 **2026-10-07（A172）就地订正**：旧值写的是 `Vsync 第 5 行 · FPS Limit 第 6 行`，
        /// 那是 `menu_dump` 按「7 行全在」排出来的**编辑器快照**，**运行时不是这个值**。
        /// <para>运行时排法（判据全文 → `资料/普查产出_1007/审查_A170两条前提.md` §③）：
        /// `GraphicsTab.OnSetup` 尾部那段链式 `SetActive` **无条件跑**（VA 反汇编钉死）⇒ `Hi FPS` 与
        /// `Android extra compatibility` 运行时**都不在**；`Use super sampling` 只在 **Ultra** 档出现
        /// （`allowSuperSampling` 五档表：0/0/0/0/**1**）⇒ **只有两种排法**：
        /// VeryLow–High = `Small Screen(0) · Auto Zoom(1) · Vsync(2) · FPS Limit(3)`；
        /// Ultra = 中间插一行 `Use super sampling(2)` ⇒ `Vsync(3) · FPS Limit(4)`。
        /// ⚠️ 我们**两支都落**（照上面那两种排法逐字实现）：当前画质档**不允许**超采样 ⇒ VeryLow–High 那支；
        /// **允许** ⇒ Ultra 那支。🔴 **2026-10-10（A176）就地订正**：本行原来写着「我们照 VeryLow–High 那一档落……
        /// 与它那 5 档**没有对应关系 ⇒ 不硬映射**」—— A176 起**有映射了**；🔴 **2026-10-29（W2）再订正**：
        /// 旧映射（「`PC` 档 ≡ 原版非移动那档」= 案 (a)）**已作废** —— 画质档现在就是原版那五档
        /// （`GameStaticData.graphicsQuality`）⇒ 门直接按原版算：`VeryLow…High` ⇒ 那一行**不在**、`Ultra` ⇒ **在**
        /// （`allowSuperSampling` 0/0/0/0/1；判据 → `B94_R-G_画质档位映射.md` §三.2）。⛔ 别再用「不硬映射」当理由把它藏起来。</para>
        /// <para>🔴 第 0 行那一片 = 原版那颗 `EverguildToggle smallScreenToggle` +
        /// `GraphicsTab__SmallScreenToggleClick.c`（同时写 `GameStaticData` 的 `smallScreenUI` / `smallUIChosenManually`）
        /// ⇒ **就是 A165 补的那颗「Small Screen UI」开关**；第 1 行 = `autoZoom`（A172 补，见 `AutoZoom` 那个类）。</para>
        /// <para>🔴 **2026-10-10（A176）再补一格，并且订正「格位号是常数」这个前提**：
        /// `Use super sampling` 那一行**只在允许超采样的档才在**（原版 `allowSuperSampling` = 0/0/0/0/1，
        /// 只有 Ultra 为真），而原版那层 VLG **跳过 inactive 子件**（`LayoutGroup` 只收 `activeInHierarchy` 的 rect 子件，
        /// 真源码 `…/com.unity.ugui@…/Runtime/UGUI/UI/Core/Layout/LayoutGroup.cs` 的 `CalculateLayoutInputHorizontal`）
        /// ⇒ **它一藏，后面两行自己往上挪一格**。所以 Vsync / FPS 的格位号**按「那一行在不在」分两支**
        /// （`VsyncRowNoSS/VsyncRowSS` · `FpsRowNoSS/FpsRowSS`）—— ⛔ 别再写死一个数。</para></summary>
        public const int SmallScreenRow = 0, AutoZoomRow = 1, SuperSamplingRow = 2;
        /// <summary>超采样那一行**不在**时，`Vsync` / `FPS Limit` 落在第几格（= 原版 VeryLow–High 那一档的排法）。</summary>
        public const int VsyncRowNoSS = 2, FpsRowNoSS = 3;
        /// <summary>超采样那一行**在**时，`Vsync` / `FPS Limit` 落在第几格（= 原版 Ultra 那一档的排法，
        /// 整体 +1 格 = **+80.641** 设计 px）。</summary>
        public const int VsyncRowSS = 3, FpsRowSS = 4;

        // ---- 图像页那一列 = 原版**真的 `Scroll View`**（`ScrollRect` + `Viewport(RectMask2D)` + VLG `Content`）----
        // 🆕 **2026-10-06（A170）**：A168 当时把第 5、6 两行**整体上移 67.34**（`GfxRowsShift`）当临时落法
        //   —— 那正是 A168/A170 以为的「这一列的滚动范围」。本件把滚动视图补上、两行回原位、`GfxRowsShift` 删掉。
        // 🔴 **2026-10-07（A172）再一次就近订正**：那个「67.34 滚动范围」**在原版并不存在** ——
        //   两种运行时排法（346.923 / 427.564 —— ⚠️ 旧值 508.205 是错的，2026-10-10 A176 订正，见 `GfxContentH(bool)`）
        //   **都塞得进视口 521.5072**；`Content.m_SizeDelta.y = 300`
        //   且 CSF `m_VerticalFit = 0`（不撑高）⇒ `ScrollRect.GetBounds()` 只取 **Content 自己的矩形**
        //   ⇒ `AdjustBounds` 把内容 bounds 撑到视口大小 ⇒ `CalculateOffset` **恒 0** ⇒ 没有可停留的滚动范围。
        //   ⚠️ 精确说法（审查 §①）：Elastic 下**能抖、有橡皮筋，但停不住** —— 别写成「一动不动」。
        //
        // 🔴 结构判据 = **原版 prefab 字段逐条实读**（`d:/2/新解包资源/assets_full/bundle_menus_assets_all/`）：
        //   · `Scroll View` RT `-7750568603365769306`（父 = `Graphics Tab`，GO = `Scroll View`）：
        //     `m_AnchorMin = m_AnchorMax = (0,1)` · pivot `(0.5,0.5)` · `m_SizeDelta = (987.37, 521.5072)`；
        //     它挂的 `ScrollRect` `-4278272035212787802`：`m_Horizontal 1` · `m_Vertical 1` ·
        //     **`m_MovementType 1`(Elastic)** · `m_Elasticity 0.1` · `m_Inertia 1` · `m_DecelerationRate 0.135` ·
        //     `m_ScrollSensitivity 1`；`m_Content` = 下面那个 `Content`、`m_Viewport` = 下面那个 `Viewport`。
        //     ⚠️ 它序列化的 `m_AnchoredPosition` 是**模板位**（父级 VLG 会覆盖它）⇒ **落位后的绝对矩形**
        //     取 `menu_dump --relative` 排完的那份：`[551.52,432.50]–[1538.89,954.00]`（高 521.50）。
        //   · `Viewport` RT `6815893749579022246`：`m_AnchorMin (0,0)` / `m_AnchorMax (1,1)` ·
        //     `m_SizeDelta = (−24, 0)` · `m_AnchoredPosition (0,0)` ⇒ **左右各内缩 12、上下与 `Scroll View` 齐**
        //     （宽 **963.37**）；挂 `RectMask2D` `-6600671332037066842`：`m_Padding (0,0,0,0)` · `m_Softness (0,0)`（**硬边**）。
        //   · `Content` RT `-5664032482510274650`：`m_AnchorMin (0,1)` / `m_AnchorMax (1,1)` · pivot `(0,1)`；
        //     ⚠️ **2026-10-07 订正两处**（审查 §①）：宽 = **455.21**（不是 455.17；= 963.37 − 序列化的 508.16），
        //     而且序列化的 `m_SizeDelta.x` **只是模板值** —— 宽度其实是 **CSF `m_HorizontalFit = 2`(PreferredSize)** 撑的
        //     （我们那个 455.21 恰好等于它）。纵向那半不受影响：**CSF `m_VerticalFit = 0`**。
        //     挂 VLG `-5468938573918535770`：`m_Spacing 5` · `m_Padding 0` · `m_ChildAlignment 0`(UpperLeft) ·
        //     `m_ChildControlHeight 0` · `m_ChildForceExpandHeight 0`。
        public const float GfxScrollL = 551.52f, GfxScrollT = 432.50f, GfxScrollR = 1538.89f, GfxScrollB = 954.00f;
        /// <summary>`Viewport.m_SizeDelta.x = −24` ⇒ 左右各内缩 **12**（`RectMask2D` 的边界就在这里）。</summary>
        public const float GfxViewInset = 12f;
        public const float GfxViewL = GfxScrollL + GfxViewInset, GfxViewR = GfxScrollR - GfxViewInset;
        /// <summary>内容高（**未缩放**设计 px）= 原版 VLG 那条算式：`勾选行数 × (行高 + m_Spacing) + FPS 行高`
        /// —— `MenuScroll` 的那一端。
        /// <para>🔴 **2026-10-10（A176）：它不是一个常数** —— `Use super sampling` 那一行在不在
        /// 决定勾选行数是 **4（在）还是 3（不在）**（原版 VLG 跳过 inactive 子件，见 `SuperSamplingRow` 那条）：
        /// 4 行 ⇒ 4 × 80.641 + 105 = **427.564**；3 行 ⇒ 3 × 80.641 + 105 = **346.923**。</para>
        /// <para>🔴 **同一次就地订正（铁律 5）**：本行原来写着「⛔ 将来补 `Use super sampling` 那一行时换成 **508.205**」
        /// —— **那个数是错的**（`资料/普查产出_1007/A170_设置窗滚动视图.md:238` 与 `审查_A170两条前提.md:116` 同错）。
        /// 508.205 = **5 个勾选行** + FPS 行（= 6 行 = 5 × 80.641 + 105），可运行时 Ultra 那一档**只多出一行**：
        /// `GraphicsTab__OnSetup.c:222-257` 的尾部 `SetActive` 关掉 `Hi FPS`(0x38) 与
        /// `Android extra compatibility`(0x48)，`…ConfigureSuperSamplingVisibility.c:29` 只放行 `superSampling`(0x40)
        /// ⇒ 可见行 = `SmallScreen(0) · AutoZoom(1) · Use super sampling(2) · Vsync(3) · FPS(4)` = **5 行**（4 勾选 + FPS）。
        /// 两个已知值交叉自洽：**4 行 ⇒ 346.923**（A172 实装）、**7 行 ⇒ 588.84**（A168/A170 那个「7 行」旧值），
        /// **5 行 ⇒ 427.564** 正落在（346.923, 588.84）之间；508.205 落在 5 行与 7 行之间的**那个不存在的 6 行**上。</para>
        /// <para>🔴 **两种排法都比视口高 521.5072 矮**（427.564 和 346.923 都是）⇒ 可滚范围落到 **0** ⇒ 这一列
        /// **停不住任何位移**（= 原版那条链的等效物：`AdjustBounds` 把矮于视口的 content bounds **撑到 view 大小**、
        /// `CalculateOffset` 再夹一道 ⇒ 恒 0。真源码 `…/com.unity.ugui@…/Runtime/UGUI/UI/Core/ScrollRect.cs:1332-1352` 与 `:1386-1426`）；
        /// Elastic 下仍能抖/回弹（同原版）。
        /// ⚠️ 2026-10-09（A269）：`MaxOffset/MinOffset` 现在就是**照 `AdjustBounds` 调整过**的值（矮内容 ⇒ 0），
        /// 那条「`MaxOffset` 是负值 −157.12」的旧口径**已作废**。
        /// ⛔ **A170 那个 `GfxScrollRange = 67.34` 已删**：它算的是「7 行带空格位」那个**运行时不存在的**排法。
        /// ⚠️ 传进 `MenuScroll` 前要 **× `RootScale`**（它跟 `Viewport` 一样是**画布 px** 的量，
        /// 同 `AuTrackH` 那条「别传裸 13」的口径）。</para></summary>
        public static float GfxContentH(bool withSuperSampling)
        {
            int checkRows = withSuperSampling ? 4 : 3;      // 勾选行的格数（FPS 那一行不算）
            return checkRows * ChkRowStep + FpsRowH;
        }

        // ---- 图像页那一列里那几行：`Small Screen UI`(0) · `Auto Zoom`(1) · `Vsync`(2) · `FPS Limit`(3) ----
        // 全部字面量的出处 = `bundle_menus_assets_all` 实读（⛔ 都是**未缩放**的设计值，进 `Screen()` 之前的样子）：
        //   · 行 `FPS Limit`：`sizeDelta=(455.21,105)`，列 `Content` 内第 3 行（VeryLow–High 那一档）；
        //   · 行内 `Title` 框 [16,−14]–[325.6,48]（`m_AnchoredPosition`+`sizeDelta` 解出来）
        //   · 行内 `FPS Slider` 框 [266,84.2]–[757.2,97.2]（= 491.18 × 13）
        //   · 滑块本体 `MonoBehaviour_5646828332852936614.json`：`m_MinValue 0` · `m_MaxValue 2` ·
        //     `m_WholeNumbers 1`（⇒ **只有 0/1/2 三个整数值**）· `m_Direction 0`(LeftToRight)
        //   · 子件 `Background/Sliced Volume_bar_inactive 400×31 border 184,0,184,0 ppuMul 2` ·
        //     `Fill/Sliced Volume_bar_active 64×31 border 30,0,30,0 ppuMul 2` ·
        //     `Handle/Simple Volume_button 110×110 preserveAspect`（序列化 `m_SizeDelta` 46.811×**22.406**；
        //     运行时框高 = 13 + 22.406 = **35.406** —— 见 `FpsHandleSquare` 的那条判据）
        /// <summary>行高 = 原版 `FPS Limit` 的 `m_SizeDelta.y`（**105**，= 94.50 屏 px ÷ 0.9）。</summary>
        public const float FpsRowH = 105f;
        /// <summary>`Title` 在行内的框（左 16 · 顶 −14 · 宽 309.6 · 高 62）—— ⚠️ **顶是负的**（框探出行顶 14 px，
        /// 原版就是这样；上一行 `Vsync` 的框跟它重叠 9 px，但两边的**字**都在各自框里居中 ⇒ 画面上不撞）。</summary>
        public const float FpsTitleL = 16f, FpsTitleTop = -14f, FpsTitleW = 309.55f, FpsTitleH = 62f;
        /// <summary>`FPS Slider` 在行内的框：左 266 · 顶 84.2 · 宽 491.18 · 高 13。</summary>
        public const float FpsSliderL = 266f, FpsSliderTop = 84.2f, FpsSliderW = 491.18f, FpsSliderH = 13f;
        /// <summary>`Handle Slide Area` 的 `m_SizeDelta.x = −10` ⇒ 滑区宽 = 491.18 − 10 = **481.18**（手柄的行程）。</summary>
        public const float FpsTrackInset = 10f;
        /// <summary>手柄的 `m_AnchoredPosition.x` —— 🔴 `Slider` 只驱动手柄的**锚点**、**不动这个偏移**
        /// （实测：`d:/Unity/…/com.unity.ugui/Runtime/UGUI/UI/Core/Slider.cs:618-623` 只写
        /// `m_HandleRect.anchorMin/anchorMax`）⇒ 手柄中心 = 轨道左 **+ 12** + 值/2 × 481.18。
        /// ⚠️ 这根和**音频页**那三根是同一个值（`RectTransform_-6029089631055872090` 也是 11.99988）。</summary>
        public const float FpsHandleOffset = 12f;
        /// <summary>手柄**实画**边长：手柄框（`m_SizeDelta = 46.811 × 22.406`）+ 110×110 **方图** +
        /// `preserveAspect` ⇒ 取短边。
        /// 🔴 **2026-10-07（波 8 · A197）把「框有多高」这一句写全**：那个 **35.406 是【运行时】框高**，
        /// 不是序列化值 —— uGUI `Slider.UpdateVisuals` 把手柄的 `anchorMin.y/anchorMax.y` 写成 **0 / 1**
        /// （本机 `…/com.unity.ugui/Runtime/UGUI/UI/Core/Slider.cs:616-623`）⇒ 运行时框高 =
        /// `Handle Slide Area` 高（= 本窗 **13**）+ 序列化 `m_SizeDelta.y`(**22.406**) = **35.406**。
        /// ⚠️ **同窗音频页那三根是同一个数**（那边滑区也是 13 ⇒ 13 + 22.406 = 35.406）；而**战斗面板**
        /// 那三根是 **34.406**（那边滑区 12 ⇒ 12 + 22.406）—— 两边**同一个算式**、只是滑区高不同。
        /// 波 8 之前音频页传的是**序列化**的 22.406（= 少算了滑区高，小 37%），A197 起两边都按运行时框高给。</summary>
        public const float FpsHandleSquare = 35.406f;
        /// <summary>九宫格端帽 = `m_Border ÷ m_PixelsPerUnitMultiplier(2)`：轨道 184÷2 = **92**、填充 30÷2 = **15**。
        /// 🔴 这是**未缩放**的设计值；`NineOut` 的 `borderOutPx` 跟 `worldW` 是同一套（**画布 px**，
        /// `ImageQuad` 那句「角块不缩放，按 108 px = 1 世界单位」）⇒ **调用点必须 `× RootScale`**
        /// （同 `AuTrackH` 那条「别传裸 13」的口径）。</summary>
        public const float FpsBarCap = 92f, FpsFillCap = 15f;
        /// <summary>三个刻度（原版是 `FPS Slider` 的**子件**）：框 228.02 × 62 · 字号 42 · 居中 · 灰 (0.745)。
        /// 🔴 三个 x 是**相对行左沿**（`FPS Limit`）的 —— 原版 dump 里它们与滑块自己的 x 不同源
        /// （滑块在行内是 266.0，刻度是 163.0 / 403.9 / 640.0），⛔ 别拿滑块左沿去加。</summary>
        public const float FpsTickW = 228.02f, FpsTickH = 62f, FpsFont = 42f;
        public static readonly float[] FpsTickX = { 163f, 403.9f, 640f };
        /// <summary>三个刻度框的**顶**（行内）—— ⚠️ 第 3 个比前两个高 **4.9**（原版 `m_AnchoredPosition.y`
        /// 37.49998474 vs 32.60000229，**原版自己就不齐**）⇒ 照抄，别「顺手对齐」。</summary>
        public static readonly float[] FpsTickTop = { 27.1f, 27.1f, 22.2f };
        public static readonly string[] FpsTickName = { "30 FPS", "60 FPS", "Unlimited" };
        /// <summary>刻度上印的字（原版 TMP 的 `m_text` 是 `'30'` / `'60'` / `'Ilimitado'`（**本地化词条**）；
        /// 英文正式文案本地拿不到 —— 照文件头 ② 的口径用英文 `Unlimited`，同页签文案的处理）。
        /// <para>🆕 **2026-10-18（波 1b · A1062）**：`[2]` 这一格**已经不用来画字了** —— 那一格的显示字
        /// 现在走键 `Settings/Graphics/UnlimitedFPS`（见 `BuildFpsRow` 那个刻度循环）。
        /// 本数组照旧留着（`[0]/[1]` 仍是那两格的字、`[2]` 是**原版那串英文原文**、当出处读）。</para></summary>
        public static readonly string[] FpsTickText = { "30", "60", "Unlimited" };
        public static readonly Color FpsTickColor = new Color(0.745f, 0.745f, 0.745f, 1f);
        public const string ArtFpsBar = "Volume_bar_inactive", ArtFpsFill = "Volume_bar_active",
                            ArtFpsHandle = "Volume_button";

        // ---- General 页（原版 `General Tab`，2026-10-17 建）----
        //
        // 🔴 **全部是【未缩放】的设计值**（进 `Screen()` 之前的样子）—— 出处 = `menu_dump.py
        //    bundle_menus_assets_all "General Tab" --depth 4`（工具印的是**已按根上 0.9 换算过的屏幕 px**，
        //    下面每个数都是 `960 + (屏幕 x − 960) ÷ 0.9` / `540 + (屏幕 y − 540) ÷ 0.9` 反算回来的；
        //    逐值算式写在每个常量自己的注释里，⛔ 别拿屏幕 px 直接当设计值）。
        /// <summary>本页内容列的**左右沿**（原版 `General Tab > Language Selector` / `Checkboxes` /
        /// `Bottom Buttons` 三条的 x 范围都从这开始）。
        /// · 左 = **596.52**：与页标题 `Tab Title` 的左沿同值（原版本页那几颗的左沿都是它）；
        /// · 右 = **1431.33**：屏幕 `1384.2` ⇒ `960 + (1384.2 − 960) ÷ 0.9 = 1431.3333`。
        /// ⚠️ 它**不是** `TabsR`(1538.78) —— 内容列比 `Tab Content` 窄（底下那两个钮那一行才是到 `TabsR`）。</summary>
        public const float GenL = 596.52f, GenR = 1431.33f;

        /// <summary>`Language Selector` 那一行（原版 `General Tab > Language Selector`，组件
        /// `LanguageSelector`）的**顶 / 高**：屏幕 `359.1 → 412.5` ⇒ 顶 `540 + (359.1 − 540) ÷ 0.9 = 339.0`、
        /// 高 `(412.5 − 359.1) ÷ 0.9 = 59.333`。
        /// 🔴 与§23 那句「主菜单 `[597,339 401×59]`」**互相印证**（597/339 就是这一行；401×59 是它里面那个下拉框）。</summary>
        public const float GenSelT = 339.00f, GenSelH = 59.33f;
        /// <summary>下拉框（原版 `LanguagesDropdown`，`Image + TMP_Dropdown`）的右沿：屏幕 `993.5`
        /// ⇒ `960 + 33.5 ÷ 0.9 = 997.22`。左沿 = `GenL`（两者同左沿 ⇒ 宽 **400.70**）。
        /// 底图 = `40K_dropdown_field_closed`（原版 `Image.m_Type = 0`(**Simple**) ⇒ **拉伸**，⛔ 不是九宫格；
        /// 同页底下两颗钮那两张则是 `Simple + preserveAspect`，见 `GenButton`）。
        /// 染色 = 原版 `Image.m_Color = (0.286, 0.965, 0.686, 1)`（对战那扇的同一个控件是 `(0.122,0.973,0.537,1)`）。</summary>
        public const float GenFieldR = 997.22f;
        /// <summary>下拉框里那行**标题文字**（原版 `LanguagesDropdown > Label`）：框 = 屏幕 `641.9…984.5` × `365.4…407.1`
        /// ⇒ 设计 `606.56…987.22` × `346.00…392.33` ⇒ **左右各内缩 10**（`GenL + 10` / `GenFieldR − 10`）。
        /// 字号 **18**（原版 `m_fontSize 18`、auto 18~40、`Left/Middle`）、色 `(0.67,0.67,0.67,1)`（原版灰）。</summary>
        public const float GenCapInset = 10f;
        public const float GenCapFontPx = 18f;
        public static readonly Color GenCapColor = new Color(0.67f, 0.67f, 0.67f, 1f);
        /// <summary>下拉框右端那个箭头（原版 `LanguagesDropdown > Arrow`）：框 20×20、**`preserveAspect`**、
        /// 屏幕 `971…989` × `376.8…394.8` ⇒ 设计 `972.22…992.22` × `358.67…378.67`。
        /// 🔴 **图名是「我们的选择」**：原版那颗 `Image.m_Sprite` 的 PathID(`-1891211968353393973`)
        /// **本地没解出名字**（`menu_dump` 印 `&lt;未解出 …&gt;`）⇒ 用工程别处同一个下拉件在用的
        /// `40K_dropdown_arrow_closed`（46×19，工程里 `AlliancesTab` / `AllianceMemberTab` 两处就是这么接的）。</summary>
        public const float GenArrowL = 972.22f, GenArrowT = 358.67f, GenArrowW = 20f;
        /// <summary>箭头那颗 `Image` 的 `m_Color`（原版实读）。⚠️ 对战那扇同一个控件是 `(0.0196,0.353,0.192,1)`
        /// —— **两处各抄各的**，⛔ 别合并成一个常量。</summary>
        public static readonly Color GenArrowTint = new Color(0.0902f, 0.353f, 0.251f, 1f);
        /// <summary>`Select Language` 那颗标签（原版 `General Tab > Language Selector > SelectLanguageText`）：
        /// 屏幕 `1017.5…1384.2` × `359.0…412.5` ⇒ 设计 `1023.89…`(=`960 + 57.5 ÷ 0.9`)`…1431.33` × `338.89…398.33`。
        /// 文字 `'Select Language'`、字号 **42**、`Left/Middle`、白。词条 = `MainMenu/Settings/ButtonLabel/SelectLanguage`。</summary>
        public const float GenSelTextL = 1023.89f, GenSelTextT = 338.89f;

        /// <summary>`VersionText`（原版那一颗 TMP）：屏幕 `1200.4…1446.1` × `182.8…219.5`
        /// ⇒ 设计 `1227.11…1500.11` × `143.11…183.89`。
        /// 字号 **28**（`m_fontSize 28` / base 26 / auto 1~28）、**`Right/Middle`**（原版就是右对齐）、白。
        /// 🔴 **文字内容**：原版是 `"v" + PlayerDataManager.gameVersionForShowingToPlayers`
        /// （`GeneralTab_OnSetup.c` 实读：`String.Concat("v", …)` ⇒ prefab 里那句 `v0.15.5PREPROD-0` 是**运行时填的**）
        /// ⇒ 我们这边取 `Application.version`（见 `VersionText`）。</summary>
        public const float GenVerL = 1227.11f, GenVerT = 143.11f, GenVerR = 1500.11f, GenVerB = 183.89f;
        public const float GenVerFontPx = 28f;

        /// <summary>`Checkboxes` 组第一行的**行顶**：屏幕 `455.5` ⇒ `540 + (455.5 − 540) ÷ 0.9 = 446.11`。
        /// 🔴 **行高 / 步进直接复用图像页那一对**（`ChkRowH = 75.641` / `ChkRowStep = 80.641`）——
        /// 两页在原版里是**同一个** `VerticalLayoutGroup`（`m_Spacing 5` + `ctrlH 0` + 那几颗
        /// `EverguildToggle` 自己的 `m_SizeDelta.y = 75.641`）：实测本页三行行顶
        /// `446.11 / 526.78 / 607.44`，步进 `80.67 / 80.66` ⇒ 与 80.641 在 dump 的四舍五入内**逐值吻合**。
        /// ⛔ 别在本页另写一个行高常数（两处写同一条规则 = 迟早不一致）。</summary>
        public const float GenChkT = 446.11f;
        /// <summary>勾选框那一格的**宽 / 高**（原版每行里那颗 `Toggle` 的矩形）。
        /// 🔴 **判据 = 隔壁那颗同族开关**：原版 `battlearena1` 的 `BattleSettingsPanel/Auto Zoom Toggle/Toggle`
        /// 与本节这三行**是同一个组件族**（`EverguildToggle` + **同一对图** `-5728790147372056906` /
        /// `4411787853012002210`、同样是 fs42 的 `Label` `Left/Middle`、同样的行高 75.641）
        /// ⇒ 取它实读的 `74.0616 × 57.6656`（= `Shell/SettingsWindow.cs` 的 `Az*` 那一族同源值，
        /// 见 `Battle/SettingsPanel.cs` 的 `AzBoxWPx/AzBoxHPx`），**标签左沿 = 行左 + 79.0**
        /// （`AzLabelLeftPx − AzRowCxPx + AzRowWPx/2 = 79.0`）。
        /// ⚠️ **本地算不出本页那三行的子件实宽**：它们挂在 `HorizontalLayoutGroup`（`ctrlW=1`）下，
        /// `menu_dump` 自己标了「⚠️ 主轴尺寸算不准 ⇒ 表里那几个子节点的值**别照抄**」（印出来是 0.00 宽）。
        /// 两条独立印证这一对值：① 隔壁那个同族开关；② 两者**中间那条 4.94px 的缝**在这两处**逐值相同**
        /// （79.0 − 74.0616 = 4.9384 = `AzBox` 右沿 `−208.36` → `AzLabel` 左沿 `−203.42`）。</summary>
        public const float GenBoxW = 74.0616f, GenBoxH = 57.6656f, GenLabelOff = 79f;

        /// <summary>`Bottom Buttons` 行：屏幕 `755.6…836.6` ⇒ 设计 `779.56…869.56`（高 **90**）、
        /// 左沿 `GenL`、右沿 `TabsR`(1538.78)；两颗钮各 **300×90**、**间距 40**（原版 HLG `m_Spacing 40`）：
        /// `Redeem Code` 设计 `596.52…896.52` · `Close Game Button` `936.52…1236.52`。
        /// 🔴 **2026-10-19（`A1186` 裁定 ②）就地更正（铁律 5）**：这三个右沿原来写的是
        /// `896.56 / 936.56 / 1236.56` —— **加错了 0.04**（`596.52 + 300 = 896.52`）。
        /// 判据 = 原版 `menu_rect` dump 自己印的 `896.52`（`Redeem Code` 那一行）；
        /// 本笔那颗新钮的几何就挂在 `1236.52` 上，所以顺手把这三个数改对（⛔ 别照 .56 那档推算新坐标）。
        /// 两张底图都是 `40K_button`（489×107）`Simple + preserveAspect` + 染色 `(0.369,0.894,0.588,1)`、
        /// 文字白：`Redeem Code` fs **40**、`Exit Game` fs **38**（原版两颗**不一样大**，照抄）。</summary>
        public const float GenBtnT = 779.56f, GenBtnH = 90f, GenBtnW = 300f, GenBtnGap = 40f;
        public const float GenBtn2L = GenL + GenBtnW + GenBtnGap;      // 936.52（见上面那条更正：旧注释写 936.56）
        public const float GenBtnFont1 = 40f, GenBtnFont2 = 38f;
        public static readonly Color GenBtnTint = new Color(0.369f, 0.894f, 0.588f, 1f);

        /// <summary>🔴 **2026-10-10（`A1216`）**：`Bottom Buttons` 那两颗钮里 `Button Text` 的矩形
        /// —— **原版跑 ARF 之后**的样子（设计 px）。四个数**全部从原版那两颗的字段推**，⛔ 不是抄一个现成结果：
        /// <list type="bullet">
        /// <item>**宽** = 钮宽 **300 − 26**：原版那颗 `m_SizeDelta.x = -26`，且锚是**横向拉伸**
        /// （`m_AnchorMin.x = 0` → `m_AnchorMax.x = 1`）⇒ 宽 = 父宽 − 26。</item>
        /// <item>**高** = **宽 ÷ `ArfAspectRatio`** = `274 ÷ 5.140573024749756` = **53.3015**
        /// —— prefab 里存的 `90` 是**没跑 ARF** 的字段值，原版跑不到它。</item>
        /// <item>**左 / 顶** = 居中 + 原版那颗的 `m_AnchoredPosition`
        /// （轴心 `(0.5, 0.5)`、锚横向拉伸；原版存的是 `(-0.30401611328125, +0.6089935302734375)`，
        /// uGUI 的 y 向上而本窗的设计坐标 y 向下 ⇒ 纵向那一项**取负**）。</item>
        /// </list>
        /// <para>判据（现读）= 原版 `… > Bottom Buttons > Redeem Code > Button Text` 的 RectTransform
        /// `RectTransform_7891468692848082854`（`m_AnchorMin/Max` · `m_AnchoredPosition` · `m_SizeDelta`）
        /// ＋ 同节点那颗 ARF 的字段；跑完 ARF 的实测矩形 = **609.21…883.21 × 797.33…850.63**
        /// （`python -I 工具/menu_dump.py bundle_menus_assets_all "Main Menu Settings Window" --depth 12
        /// --no-sprite --no-ancestor-scale` 现读），与下面这组算式**逐位吻合**。
        /// 判据全文 → `资料/普查产出_第十会话/R3_三笔查实.md` §三 / §四。</para>
        /// <para>⛔ **两颗钮共用同一组值** —— 原版那两颗 `Button Text` 的字段**逐值相同**（只文案与字号不同），
        /// ⛔ 别给第二颗另开一份（`CLAUDE.md` §三：两处写同一条规则 = 迟早不一致）。</para>
        /// <para>📌 本笔**只动文字框**：那颗**钮自己**仍是 `GenBtnW × GenBtnH` = 300 × 90
        /// （原版也是 300 × 90，见 `GenBtnW` 那条 —— `R4` §3·③ 已核）。</para></summary>
        public const float GenBtnTxtW = GenBtnW - 26f;                                  // 274
        public const float GenBtnTxtH = GenBtnTxtW / ArfAspectRatio;                    // 53.3015
        public const float GenBtnTxtApx = -0.30401611328125f, GenBtnTxtApy = 0.6089935302734375f;
        /// <summary>文字框左沿相对钮左沿 = `(钮宽 − 文字宽) / 2 + m_AnchoredPosition.x` = **12.6960**。</summary>
        public const float GenBtnTxtL = (GenBtnW - GenBtnTxtW) * 0.5f + GenBtnTxtApx;
        /// <summary>文字框顶相对钮顶（本窗 y 向下 ⇒ `m_AnchoredPosition.y` **取负**）= **17.7403**。</summary>
        public const float GenBtnTxtT = (GenBtnH - GenBtnTxtH) * 0.5f - GenBtnTxtApy;

        /// <summary>下拉框底图的染色（原版 `LanguagesDropdown` 那颗 `Image.m_Color`）。
        /// ⚠️ 与底下两颗钮那个绿**不是同一个值**（(0.28627452,0.9647059,0.6862745) vs (0.369,0.894,0.588)）——
        /// 两处**各抄各的**，⛔ 别合并成一个常量。</summary>
        public static readonly Color GenFieldTint = new Color(0.28627452f, 0.9647059f, 0.6862745f, 1f);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 11 颗 `Image.m_Color` 逐位 = (0.28627452, 0.9647059, 0.6862745, 1)；使用点 5 处：`:2293/:3681/:3933/:4477/:5594`）
        public const string ArtLangField = "40K_dropdown_field_closed";
        /// <summary>✅ 已复刻（2026-11-04 · B141-W44 · 5-07）：**四个下拉框自己**（`LanguagesDropdown` /
        /// `Quality DropDown` / `Text in Hand DropDown` / `Media ▸ Dropdown`）的 `m_SpriteState.m_SelectedSprite`
        /// —— 原版 prefab 逐颗实读 = **`40K_dropdown_field_opened`**（判据 → `报告/B141_W129_ButtonFx.md` §5-07）。
        /// ⚠️ 它同时是这几颗的 `m_HighlightedSprite`（= 悬停图，见上面那条注释）⇒ 选中那一档与悬停同图。</summary>
        public const string ArtLangFieldSel = "40K_dropdown_field_opened";
        /// <summary>下拉箭头 —— 图名是**我们的选择**（原版那颗 PathID 没解出名字），见 `GenArrowL` 那条。</summary>
        public const string ArtLangArrow = "40K_dropdown_arrow_closed";

        /// <summary>General 页那三行**勾选框**的两张图（原版那两格的 `Image.m_Sprite` 的 PathID
        /// `-5728790147372056906` / `4411787853012002210` 本地**没解出名字** ⇒ 图名取**同族那一颗已经接上的**：
        /// `Battle/SettingsPanel.cs` 的 A424 就把这两个 PathID 落成了这两张，且 `Resources/Art/ui_menu/` 里都有）。
        /// 🔴 **与图像页那一族（`40K_toggle_on/off`）不是同一套** —— 两页各照各的原版件，别合并。</summary>
        public const string ArtToggleBox = "40k_dropdown_bg", ArtToggleCheck = "40K_settings_icon_checkmark";
        /// <summary>勾选框的染色 = 原版那颗 `Toggle` 的 `m_Colors.m_NormalColor`
        /// （`Selectable` 的 ColorTint 常态档；那颗 `Image` 自己的 `m_Color` 是白）。
        /// <para>🔴 **判据 = 同族那一颗**（`bundle_scenes_scenes_battlearena1` 的
        /// `BattleSettingsPanel/Auto Zoom Toggle/Toggle` 的 MB `MonoBehaviour_4356.json` 实读
        /// `(0.2862745, 0.9647059, 0.6862745, 1)`）—— 与本页这三行**是同一个组件族 + 同一对图 + 同样的行高 75.641**。
        /// ⚠️ **本页那三颗自己的 `m_Colors` 本地没读到**（`menu_dump` 不印它）⇒ 这一格是**同族推断**，
        /// 不是本页实读（已记进报告 §没查清）。</para></summary>
        public static readonly Color GenBoxTint = new Color(0.2862745f, 0.9647059f, 0.6862745f, 1f);

        /// <summary>General 页签的图标（原版 `40K_settings_button_general`，同一族里确有此图）。</summary>
        public const string ArtTabIconGeneral = "40K_settings_button_general";
        /// <summary>🆕 **2026-10-19（A1175）** `Account` 页签的图标 —— 原版那颗
        /// `Tab Buttons > Account > Icon` 的 `Image.m_Sprite` PathID `8277050904649175715` 解出来就是这个名字
        /// （实读工具 `d:/tmp/wf_w4probe/w4probe.py bundle_menus_assets_all 599645953609269158 3`）。
        /// ⚠️ 那张 `Icon` 自己的 `m_Color.a = 0.8627451`、`m_RaycastTarget = 0`（我们照旧按 PA=1 画）。</summary>
        public const string ArtTabIconAccount = "40K_settings_button_account";
        /// <summary>🆕 **2026-10-19（A1183）** `Support` 页签的图标 —— 原版那颗
        /// `Tab Buttons > Support > Icon` 的 `Image.m_Sprite` PathID **`5210374657225443124`**
        /// 查名字表解出来就是这个名字（同一张 `Icon` 的 `m_Color` = `(1,1,1,0.8627451)`、
        /// `m_Type = 0`(Simple) + **`m_PreserveAspect = 1`** ⇒ 照 PA 画，与另外四个键同一档）。
        /// 🔴 这正是 `A1186` 记着「**留给 `Support` 页、⛔ 别挪用**」的那一张 —— 本件照原版用它。
        /// **没有**把它借给 `Online`：🔴 `A1186` 裁定 ② —— 原版那一族**一共就这 5 张**
        /// （`…_{general,quality,account,graphics,support}`，`ui_extract` 与工程 `Resources/Art/ui_menu/`
        /// 两边逐张核过），**一张都没多出来** ⇒ 借任何一张都是在替原版表态。</summary>
        public const string ArtTabIconSupport = "40K_settings_button_support";
        /// <summary>🆕 **2026-10-19（A1183）** 支持页四颗外链钮上那颗小箭头（原版 GO 名 `External Link Icon`）。
        /// 出处 = `w4probe … "Support Tab" 4`：四颗逐颗实读 `Image.m_Sprite` PathID `-8057500462619036988`
        /// → 名字表解出来 = `Button_External_Link`；`m_Type = 0`(Simple) + **`m_PreserveAspect = 1`** ·
        /// `m_RaycastTarget = 1`（会吃射线 —— 但它与钮自己的命中区重叠，本工程那套取并集 ⇒ 不额外处理）。
        /// ⚠️ **这张图本地【还没导进工程】**（`Resources/` 全树 `find` 零命中，而
        /// `d:/2/Warpforge_tools/data/ui_extract/**/Sprite/Button_External_Link.png` 里有）
        /// ⇒ 与 `A1184` 那六张是**同一族「导入路缺口」**；本件照本窗既有兜底写法先建**同名空节点**（`Tex` 出声）。</summary>
        public const string ArtExtLink = "Button_External_Link";

        // ============================================================ 语言下拉的【12 行列表】（A862，2026-10-17）
        //
        // 判据 = 原版 prefab `Main Menu Settings Window > Menu Area > Mask Tabs buttons > Tab Buttons >
        //        General Tab > Language Selector > LanguagesDropdown > Template` **逐字段实读**：
        //   · 结构：`Template`(Image + ScrollRect + Canvas + `DropdownList`) → `Viewport`(Mask, showGraphic=0)
        //     → `Content` → `Item`(Toggle) → {`Item Background` / `Item Checkmark` / `Item Label`}；
        //     另有 `Template > Scrollbar` → `Sliding Area` → `Handle`。
        //   · RT 字段实读（`RectTransform_-8168062444739330138` = 本窗的 `Template`）：
        //     `aMin(0,0.5) aMax(1,0.5) aPos(-2.5,-22) sizeDelta(-4.9998, **573.9600219726562**) pivot(0.5,1)`
        //     ⇒ 挂在一个 400.666412 宽的 `LanguagesDropdown` 上 ⇒ 设计 **395.666 × 573.960**，
        //     左上角 = **596.556, 390.667**（= 下拉框左沿 596.556 · 框心 368.7 往下 22 —— ⚠️ `aPos.y` 是**向下**）。
        //   · 行为：`TMP_Dropdown.Show()`（本机 ugui 源码 `Runtime/TMP/TMP_Dropdown.cs`，行号那份；
        //     本 build 用的就是**未改动的官方 TMP_Dropdown** —— 三条旁证见报告 §三.3）：
        //     `OnPointerClick:742 → Show():778` → **`Instantiate(m_Template.gameObject)` 得到克隆体、改名
        //     `"Dropdown List"`、`SetParent(m_Template.transform.parent, false)`（⇒ 挂在 `LanguagesDropdown`
        //     下、与 `Template` 同级）** → 逐项摆位 → 淡入 → **`m_Template.gameObject.SetActive(false)`**
        //     → `CreateBlocker()`；点行 ⇒ `OnSelectItem:1247`（按兄弟序算行号）= `value = i` + **末尾 `Hide()`**；
        //     **点空白** ⇒ `CreateBlocker:1009` 那颗铺满全屏的透明 `Blocker` 的 `onClick → Hide`；
        //     **ESC** ⇒ `OnCancel:763 → Hide():765`。
        //
        // 🔴 **`Template` 出厂 `m_IsActive = 0`（恒关）** —— 原型只在 prefab 里，运行时那份是**克隆体**。
        //    本窗照这个结构落地：`Template` 建**一份**（关着，供自检与将来取裁切）、
        //    真正显示的那份叫 **`Dropdown List`**、首开时才建（= 原版的 `Instantiate`）。
        //
        // ⚠️ **我们挑的 / 查不到的（逐条，铁律 3）**：
        //   ① `Item Checkmark` 原版用 Unity **内置** `Checkmark`（40×40，`bundle_Warpforge_unitybuiltinassets`），
        //      **本地 `Resources/` 里没有导入** ⇒ 改用**同窗勾选框那颗** `40K_settings_icon_checkmark`
        //      （同一扇窗、同一种语义；**这是我们的选择**）。
        //   ② `Scrollbar` / `Handle` 原版用内置 `Background` / `UISprite`。`Background` 我们 `ui_menu/` 里有
        //      ⇒ 照用；`UISprite` 没导入 ⇒ 用工程自己那张 `40k_menu_scroll_bar_fill`（**我们的选择**）。
        //   ③ **淡入不做**：原版 `AlphaFadeList(m_AlphaFadeSpeed = 0.15, 0→1)` 要**帧循环**，本工程的
        //      `ImageQuad` / `Label` 没有 alpha 动画口（批处理下也没有帧循环）⇒ 如实记，⛔ 不假装有。
        //   ④ `Template` 上那颗 `Canvas`（`overrideSorting` + `DropdownList.OnEnable` 把 `sortingLayerName`
        //      设成 **`"PopUps"`**，prefab 里的 `m_SortingOrder = 32767`）—— 本工程没有 UGUI `Canvas`/排序层
        //      这套东西，等价物 = **渲染队列**（本窗最高那几档，见 `QBlocker`…`QScroll`）。

        /// <summary>`Template` 面板的**设计矩形**（左上 596.556,390.667 · 395.666 × 573.960）——
        /// 见上面那段 RT 字段实读。⚠️ 屏幕 px 是 `632.9…989.0 × 405.6…922.1`（× 0.9），⛔ 别当设计值用。</summary>
        public const float LstL = 596.556f, LstT = 390.667f, LstR = 992.222f, LstB = 964.627f;
        /// <summary>`Viewport`（原版 `aMin(0,0) aMax(1,1) aPos(0,0) sizeDelta(**-17**,0) pivot(0,1)`）：
        /// 左 = `Template` 左、**右 = `Template` 右 − 17**、上下与 `Template` 同高。
        /// 它挂 `Mask` + `Image`（`UIMask`，**`m_ShowMaskGraphic = 0`** ⇒ **不画**，只当裁切框）。</summary>
        public const float LstVpR = LstR - 17f;                 // 975.222
        /// <summary>`Content`（`aMin(0,1) aMax(1,1) sizeDelta(0, **41.7226**) pivot(0.5,1)`）——
        /// 41.7226 是**模板位**（一个 `Item` 高）；运行时 `Show()` 会按
        /// `sizeDelta.y = itemSize.y × 选项数` 重算（12 项 ⇒ 490.45）。</summary>
        public const float LstContentH1 = 41.7226f;
        /// <summary>`Item` 的**行高** —— 原版 `Item` 的 `m_SizeDelta.y = **40.8707**`
        /// （`aMin(0,0.5) aMax(1,0.5)` ⇒ 宽 = `Content` 宽 378.666）。
        /// ⚠️ `menu_dump` 印的 `36.78` 是**屏幕 px**（× 0.9）。</summary>
        public const float LstItemH = 40.8707f;
        /// <summary>`Item Checkmark`（`aMin/aMax x = 0`、`aPos(10,0)`、`size(20,20)`）：
        /// **中轴在行左起 10**、20×20 ⇒ x `596.556…616.556`。</summary>
        public const float LstChkCx = 10f, LstChkS = 20f;
        /// <summary>`Item Label`（`aMin(0,0) aMax(1,1) aPos(5,-0.5) sizeDelta(**-30,-3**)`）：
        /// ⇒ 行内边距 **左 20 · 右 10 · 上 2 · 下 1**（`x` `596.556+20 … 975.222-10`）。
        /// 字号 **30**（`m_fontSize`，`m_fontSizeBase 14`、auto 18~40）、`Left/Middle`、折行 1、
        /// 色 `(0.783,0.783,0.783,1)` = `0xFFC8C8C8`（那两个字段这条**是一致的**）。</summary>
        public const float LstLblPadL = 20f, LstLblPadR = 10f, LstLblPadT = 2f, LstLblPadB = 1f;
        public const float LstLblFontPx = 30f;
        public static readonly Color LstLblColor = new Color(0.783f, 0.783f, 0.783f, 1f);
        /// <summary>`Template > Scrollbar`（`aMin(1,0) aMax(1,1) sizeDelta(**20**,0) pivot(1,1)`）：
        /// 宽 **20**、贴 `Template` 右沿 ⇒ x `972.222…992.222`、上下与 `Template` 同。
        /// `m_Direction = 2`(BottomToTop)、`m_NumberOfSteps = 0`、`m_Transition = 1`(ColorTint)。</summary>
        public const float LstSbW = 20f;
        /// <summary>`Handle` 的**序列化**高 = 滑动区高 553.96 × `m_Size 0.9273074865341187` + `sizeDelta.y 20`
        /// = **533.69**（贴 `Sliding Area` 的底）⇒ y `430.9…964.6`。
        /// 🔴 **它运行时会被 `ScrollRect.UpdateBounds` 重算**；而本列表 **12 × 40.8707 = 490.45 &lt; 视口 573.96
        /// ⇒ 根本没有可滚范围**（照原版 `AdjustBounds`，同本窗图像页那一列 A172 的那条结论）⇒
        /// 原版 `m_VerticalScrollbarVisibility = **2**(AutoHideAndExpandViewport)` 会把整根 Scrollbar
        /// **SetActive(false)**（内容装得下就不显示）。本窗照办：**Scrollbar 建出来但恒关着**。✅ 2026-11-04（`B142-E73` · 任务 `B142-LSTHANDLE`）：**从手抄的 `533.69f` 改成算式** —— 与 `Battle/SettingsPanel.cs:1790` 的 `slideH = panelH − 20; handleH = slideH × 0.9273074865341187 + 20` **同一口径**（那边 `panelH` = 本窗 `DdPanelHFull`）⇒ 逐位同值 `533.691…`。</summary>
        public const float LstHandleH = (DdPanelHFull - 20f) * 0.9273074865341187f + 20f;
        /// <summary>`ScrollRect` 实读：`m_Horizontal 0` · `m_Vertical 1` · **`m_MovementType 2`(Clamped)**
        /// · `m_Elasticity 0.1` · `m_Inertia 1` · `m_DecelerationRate 0.135` · `m_ScrollSensitivity 1.0`
        /// · `m_VerticalScrollbar` → 上面那颗 · **`m_VerticalScrollbarVisibility 2`** · spacing **−3.0**。
        /// ⚠️ 与图像页那一列**不是同一支**（那边是 `1`(Elastic)）—— 两处各照各的原版件。</summary>
        public const int LstMovementType = 2;

        /// <summary>面板底图 = `40K_dropdown_bg`（119×102 · **九宫 (23,20,23,20)** · `m_Type = 1`(Sliced) ·
        /// **`m_PixelsPerUnitMultiplier = 1.09`**）。⚠️ 它和 General 页那三颗**勾选框底图是同一张**
        /// （同一个 PathID `-5728790147372056906`）—— 但**用法不同**：那边 `Simple + preserveAspect`、
        /// 这边 `Sliced`。⛔ 别把两处的 `m_Type` 合并成一个常量。</summary>
        public const string ArtLstPanel = "40k_dropdown_bg";
        public const float LstPanelTexW = 119f, LstPanelTexH = 102f;
        public static readonly Vector4 LstPanelBorder = new Vector4(23f, 20f, 23f, 20f);
        /// <summary>面板端帽的**实画**尺寸 —— 🔴 **单位是【画布 px】**（`ImageQuad.CreateNineSlice` 的
        /// `borderOutPx` 按 `wl = ol / PixelsPerUnit` 用 ⇒ 与矩形同一个坐标系）。
        /// <para>算式两跳：① uGUI `Image.GenerateSlicedSprite` 把 `m_Border ÷ multipliedPixelsPerUnit`
        /// 当画出来的端帽 —— `multipliedPixelsPerUnit = pixelsPerUnit(1) × m_PixelsPerUnitMultiplier`，
        /// 而本窗贴图 ppu 与画布参考 ppu 都是 100 ⇒ `23 / 1.09 = 21.1009`、`20 / 1.09 = 18.3486`
        /// （**原版 UI 单位**）；② 本窗根上那层 `m_LocalScale = 0.9` 是烘进坐标的
        /// （我们画布 px = 原版渲染 px）⇒ 再 × `RootScale`。</para>
        /// ⛔ 少了第 ② 跳端帽会大 11%；⛔ 也别把 `border`（UV 那一个）跟着缩放 ——
        /// 那个是**贴图 px**、只用来切 uv（见 `CreateNineSlice` 的 `uL = l / texW`）。</summary>
        public static readonly Vector4 LstPanelBorderOut =
            new Vector4(23f / 1.09f * RootScale, 20f / 1.09f * RootScale,
                        23f / 1.09f * RootScale, 20f / 1.09f * RootScale);   // 18.991 / 16.514

        /// <summary>行底图四态（`Item` 那颗 `Toggle` 的 `m_Transition = 2`(SpriteSwap) 的 `m_SpriteState`，
        /// 四个 PathID **逐条在切片索引里核到名字**）：
        /// Normal = `Item Background` 自己那颗 `Image.m_Sprite` = **`40K_dropdown_item`**（717×92 · **无九宫**）·
        /// Highlighted = **`_hover`** · Pressed = **`_press`** · Selected = **`_selected`**。
        /// ⚠️ `m_SelectedSprite` 那一档是**事件系统「选中」**（不是「当前值」）—— 「当前值」那一行原版只动
        /// **勾**那一层（`Toggle.isOn` → `graphic` 的 alpha）。本窗照这个分工。</summary>
        public const string ArtLstItem = "40K_dropdown_item", ArtLstItemHi = "40K_dropdown_item_hover",
                            ArtLstItemPr = "40K_dropdown_item_press", ArtLstItemSel = "40K_dropdown_item_selected";
        /// <summary>`Item Background` 那颗 `Image.m_Color`（原版实读）—— 与勾选框底图那一格**同值**
        /// （逐位 (0.28627452,0.9647059,0.6862745,1)；旧取整 (0.2863,0.9647,0.6863)），但**各抄各的**（两颗不同对象）。</summary>
        public static readonly Color LstItemTint = new Color(0.28627452f, 0.9647059f, 0.6862745f, 1f);   // ✅ 已复刻（2026-11-04 · B141 · 判据 = `Main Menu Settings Window.prefab:16349/21477/35588/36765` 四颗 `Item Background ▸ Image.m_Color`；断言 = `B141_W70_Assert` C1/C2）
        /// <summary>勾那一层用的图 —— **我们的选择**（原版是 Unity 内置 `Checkmark`，本地没导入），见上面 ①。</summary>
        public const string ArtLstCheck = "40K_settings_icon_checkmark";
        /// <summary>滚动条两根 —— 条底照原版用内置 `Background`（我们 `ui_menu/` 里有）；
        /// 把手那张原版是内置 `UISprite`（没导入）⇒ **我们的选择**：工程自己那张
        /// `40k_menu_scroll_bar_fill`（20×50，与 `Background` 同尺寸）。</summary>
        public const string ArtLstSbBg = "Background", ArtLstSbHandle = "40k_menu_scroll_bar_fill";

        /// <summary>列表这一族用的**渲染队列**（本工程没有 UGUI `Canvas` 排序层 ⇒ 拿队列当它，
        /// 同 CLAUDE.md §三 那条「分层要用渲染队列、不能用 z」）。
        /// 序：`BackgroundHit`(3130) &lt; `QOverlay`(3135) &lt; **`QBlocker`(3140)** &lt; `QListBg`(3141)
        /// &lt; `QListItem`(3142) &lt; `QListText`(3143) &lt; `QScroll`(3144)。
        /// 🔴 **挡住「点窗外关窗」那条**：`BackgroundHit` 在 3130 ⇒ 列表开着时点窗外只会关**列表**（原版正是
        /// `Blocker` 盖住整屏、它在 dropdown 那一层 Canvas 的 `sortingOrder - 1`）。</summary>
        public const int QBlocker = 3140, QListBg = 3141, QListItem = 3142, QListText = 3143, QScroll = 3144;
        /// <summary>列表根节点的名字 —— **照原版运行时的名字**（`TMP_Dropdown.Show():820` 的 `"Dropdown List"`）。</summary>
        public const string LangListNodeName = "Dropdown List";

        // ============================================================ 🆕 2026-10-17（T17）通用下拉：画质 / 窗口模式 / 手牌文本
        //
        // 为什么单开一块：设置窗里**同一个 `TMP_Dropdown` 模板**一共四颗 ——
        //   · `General Tab > Language Selector > LanguagesDropdown`（A862 已建，见上面那组 `Lst*`）
        //   · `Graphics Tab > Quality  Selector > Quality DropDown`（本笔：**点一下换下一个 → 真下拉**）
        //   · `Graphics Tab > Text In Hand  Selector > Text in Hand DropDown`（本笔：**整行补建**）
        //   · `Media Tab > Visual Settings > WindowMode Selector > Dropdown`（本笔：**整行补建**）
        // 语言那颗的列表实现带着**自检钉死的几何**（`Template` 原型恒 573.96 高；运行时那份按内容收缩，
        // 见 `Editor/SettingsScene.cs` —— 2026-11-04 `B141-W13` 起自检也断收缩后的高）
        // ⇒ 本笔**不动它的结构**、另建一份**通用**实现给后三颗共用（行为逐句照 A862 与 `TMP_Dropdown`）。
        //
        // 🔴 三颗新下拉的几何（**未缩放设计 px**，逐条出处 = `menu_dump` 实读）：
        //   · `Template` 的 RT 字段四颗**逐值相同**（`RectTransform` 实读）：
        //     `aMin(0,0.5) aMax(1,0.5) aPos(-2.5,-22) sizeDelta(-4.9998, 573.96) pivot(0.5,1)`
        //     ⇒ 挂在 **400.666 宽**的下拉框上：**左 = 框左、右 = 框右 − 5、顶 = 框心 + 22、高 573.96**。
        //   · `Viewport` = `sizeDelta.x −17` ⇒ **右沿 = 面板右 − 17**（`LstVpR` 的同一跳）。
        //   · `Item` 高 **40.8707**、`Content` 模板高 **41.7226** ⇒ 内容高 = `n × 40.8707 + 0.8519`。
        //   · 🔴 **面板会缩到内容高**（`TMP_Dropdown.Show():929-931`：`extraSpace > 0` ⇒ `sizeDelta.y -= extraSpace`）
        //     ⇒ 2 项列表的实际面板只有 **82.59** 高，不是 573.96。
        //     ✅ **2026-11-04（`B141-W13` · B138 §4 `4-05`）已修**：语言那颗也按内容收缩
        //     —— 12 项 = **491.30**、13 项（现读 `Loc.Languages.Length`）= 532.17；`Template` 原型仍 573.96。
        //     ⚠️ 原来这里写着「既有实现却画 573.96 —— 已知偏离、本笔不碰」，**那条已过期**（自检也同批改成按内容高断）。
        //   · `Item Checkmark` / `Item Label` / 行四态图 / 滚动条两根 —— 与语言那颗**同一个模板**，
        //     ⇒ 直接复用 `LstChk*` / `LstLbl*` / `ArtLst*` / `LstHandleH`（⛔ 别各抄一份）。
        /// <summary>`Content` 模板高（41.7226）− `Item` 高（40.8707）= **0.8519** —— `Show():926` 那条
        /// `sizeDelta.y = itemSize.y × n + offsetMin.y − offsetMax.y` 里的常量项。</summary>
        public const float LstItemGap = 0.8519f;
        /// <summary>`Template` 原型的**高**（`sizeDelta.y = 573.9600219726562`）。运行时列表会缩到内容高。</summary>
        public const float DdPanelHFull = 573.96f;
        /// <summary>`Template` 相对下拉框的偏移：**顶 = 框心 + 22**（`aPos.y = −22`、pivot 在顶上 ⇒ 向下 22）、
        /// **右 = 框右 − 5**（`aPos.x = −2.5` 两侧对称 ⇒ 每边 2.5 + 拉伸锚）。</summary>
        public const float DdTplDown = 22f, DdTplRightInset = 5f;
        /// <summary>`Viewport.m_SizeDelta.x = −17` ⇒ 列表右沿比面板右沿内缩 **17**。</summary>
        public const float DdViewportInsetR = 17f;
        /// <summary>下拉框里那颗 **caption**（`… > Label`）相对行顶 / 行底的内缩：顶 **6.99**、底 **6**、
        /// 左右各 **10**（`GenCapInset`；四颗同一档，见 `QualLabelT` 那条 doc 的实测）。</summary>
        public const float DdCapTop = 6.99f, DdCapBottom = 6f;
        /// <summary>箭头（`Arrow`）：20×20、**右沿 = 框右 − 5**、**顶 = 行顶 + 19.69**（逐颗实读同值）。</summary>
        public const float DdArrowTop = 19.69f, DdArrowRightInset = 5f, DdArrowW = 20f;

        // ---- 图像页第二行：`Text In Hand  Selector`（本笔补建）----
        // 屏幕 `[592.37,369.09]–[1343.73,422.55]` ⇒ 设计 `[551.52,350.10]–[1386.37,409.50]`
        //（= `960 + (屏 − 960) ÷ 0.9` / `540 + (屏 − 540) ÷ 0.9`；与 Quality 行的 x 范围逐值相同）。
        public const float TihL = 551.52f, TihT = 350.10f, TihR = 1386.37f, TihB = 409.50f;
        /// <summary>`Text in Hand DropDown` 的右沿：屏幕 `952.97` ⇒ 设计 **952.19**（与 `QualBoxR` 同一档）。</summary>
        public const float TihBoxR = 952.18f;
        /// <summary>行右那行说明字（原版节点名**也叫** `Quality selector text`）的左沿：屏幕 `976.97`
        /// ⇒ 设计 **978.86**（= `QualTextL`）。词条 = `Settings/Graphics/SelectTextOfCardsInHand`。</summary>
        public const float TihTextL = 978.86f;

        // ---- 音频页下半：`Visual Settings > WindowMode Selector`（本笔补建）----
        // `Visual Settings` 组：屏幕 `[632.87,621.85]–[1433.04,890.55]`
        // ⇒ 设计 `[596.52,630.94]–[1485.60,929.50]`（`sizeDelta 889.083 × 298.555`、VLG spacing 0）。
        public const float VsL = 596.52f, VsT = 630.94f, VsR = 1485.60f, VsB = 929.50f;
        /// <summary>`WindowMode Selector` 行：屏幕 `[632.87,621.85]–[1384.23,675.31]`
        /// ⇒ 设计 `[596.52,630.94]–[1431.37,690.34]`；**顶正好 = `AuB`**（原版 `Audio Settings` 的底）。</summary>
        public const float WinL = 596.52f, WinT = 630.94f, WinR = 1431.37f, WinB = 690.34f;
        /// <summary>`Dropdown` 的右沿：屏幕 `993.47` ⇒ 设计 **997.19**（= `GenFieldR` 那一档的 400.67 宽）。</summary>
        public const float WinBoxR = 997.19f;
        /// <summary>行右那行 `Label`（原版 `'Modo Ventana'`，`Localize.mTerm = Settings/Media/WindowMode`）的左沿：
        /// 屏幕 `1017.47` ⇒ 设计 **1023.86**（= `GenSelTextL` 同一档）。</summary>
        public const float WinTextL = 1023.86f;
        /// <summary>🔴 **PC 档才显示**：原版 `Media Tab` 根上那颗 `PlatformBasedComponents` 的表 =
        /// `android(0) → Visual Settings enable 0` · `iOS(10) → 0` · **`PC(20) → 1`**
        /// （`bundle_menus_assets_all` 的 MB 实读；枚举 = `PlatformBasedComponents.PlatformDisplay`）。
        /// 我们是 PC ⇒ **建、且常显**。</summary>
        public const string WinVisualSettingsName = "Visual Settings";

        // ============================================================ 🆕 2026-10-19（A1175）账号页
        // 判据（逐值出处）：
        //   · **几何** = `python 工具/menu_rect.py bundle_menus_assets_all "Account Tab" --depth 4
        //     --no-ancestor-scale`（**未缩放帧 = 设计 px**；本窗所有包装函数收的都是这个坐标系）。
        //     🔴 **必须带 `--no-ancestor-scale`**：不带的话印的是**屏幕 px**（本窗根 `m_LocalScale = 0.9`
        //     已经乘进去），照抄会整体缩 11%。
        //   · **组件 / 词条 / 颜色 / 显隐 / 命中** = `python -I d:/tmp/wf_w4probe/w4probe.py
        //     bundle_menus_assets_all "Account Tab" 4`（逐颗 MB 原字段）＋ 全量反编译
        //     `AccountTab__*.c` / `BasicLoginWithEmailWindow__*.c`（`d:/2/tools/decomp_full/`）。
        //
        // 🔴 **层 × 出现条件**（完整表 = `资料/普查产出_第十会话/W4_A1175.md` §2；这里只留可执行的结论）：
        //   | 层 | 出现条件 | 出处 |
        //   |---|---|---|
        //   | `Register Button` | `!登录态` | `AccountTab__Refresh.c:26`（`+0x30`=registerButton，`SetActive(!bVar4)`）|
        //   | `Login Button `（Unregistered 那颗） | **恒关** | 同上 `:30`（`+0x38`，`SetActive(0)`）—— 出厂就 `m_IsActive=0` |
        //   | `Switch Account Button` | **恒开** | 同上 `:34`（`+0x48`，`SetActive(1)`）|
        //   | `Reset Password` | `登录态` | 同上 `:38`（`+0x50`）|
        //   | `Forgot Password` | **恒关** | 同上 `:43`（`+0x58`，`SetActive(0)`）|
        //   | `Subscribe Newsletter` | `登录态` | 同上 `:48`（`+0x88`）|
        //   | `Logout Button` / `Delete Button` / `Login Window` / `Player Id` | **`Refresh` 一个字都不碰** ⇒ 停在 prefab 值（`Logout`/`Login Window`/`Player Id` = `m_IsActive=0`；⚠️ **`Delete Button` 的 prefab 值是 `1`**，PC 上不显示靠**平台组** + 我们 `:2701 SetActive(isMobilePlatform)`。2026-10-31 订正：原文写「三者都 `m_IsActive=0`」是错的）|
        //       出处：`AccountTab__Refresh.c` 只 `SetActive` 那 6 处（`grep -n SetActive AccountTab*.c` 命中 6 行，全在同一函数）|
        //   | `Login Window` 的**开**点 | `Switch Account Button` 点下去 | `AccountTab__SwitchAccount.c`：`WindowsManager.OpenWindow(param_1 + 0x68)`，`0x68` = `loginWindow` 字段 |
        //   | `Login Window` 的**关**点 | 那颗 `Generic Close Button Green` / `ESC` | 它自己那颗 MB 的 `closeButton` + `closeOnESC = 1`（`MonoBehaviour_6952589498206683046.json`）|
        //   | 五个外链钮的 `Button Text` | **恒关**（`m_IsActive=0`，为无障碍留的） | `AccountTab` 子树逐颗实读 |
        //
        // 🔴 **词条**：这批原版键（`Settings/Account/*` · `MainMenu/Login/*`）**还没进 `Core/Loc.cs`**
        //   （那份文件不在本件白名单）⇒ 走 `AcTerm`：表里有就用表、没有就退**原版英文原文**并且**出声**。
        //
        // `Account Form` —— 输入框那一族（底板 `40K_dropdown_bg` · **Sliced** · 绿 `m_Color`）
        public const float AcFormL = 596.52f, AcFormT = 273.14f, AcFormR = 1516.52f, AcFormB = 685.06f;
        public const float AcLblL = 596.52f, AcLblR = 1056.52f, AcLblH = 60f;      // EmailText / PasswordText
        public const float AcEmailLblT = 261.43f, AcPwdLblT = 390.71f;
        public const float AcInL = 596.52f, AcInR = 1516.52f, AcInH = 60f;         // InputEmail / InputPassword
        public const float AcEmailInT = 320.67f, AcPwdInT = 450.75f;
        /// <summary>`Text Area`（原版挂 `RectMask2D`）—— 左右各内缩 20、上下居中、**高 31**（逐颗实读同值）。</summary>
        public const float AcAreaInset = 20f, AcAreaH = 31f;
        /// <summary>`Reset Password` / `Forgot Password` 那一格（两颗**同矩形、叠在一起** —— 原版就这样，
        /// 由上面那条显隐表分时出场）。字号 **32** · `Right/Baseline` · 白 `a = 0.8235`。</summary>
        public const float AcLinkL = 1056.52f, AcLinkR = 1516.52f, AcLinkT = 403.43f, AcLinkB = 447.80f;
        /// <summary>页内那条错误行（`Account Form > Error Message`）· 字号 **37** · `Left/Baseline` ·
        /// 红 `(1, 0, 0.05804, 1)`；出厂文本 = `"* Invalid Password"`（原版 prefab 的 `m_text` 原文）。</summary>
        public const float AcErrL = 596.52f, AcErrT = 524.59f, AcErrR = 1516.52f, AcErrB = 571.69f;
        public const float AcFormFontPx = 37f, AcLinkFontPx = 32f;
        /// <summary>输入框底板那抹绿 —— 原版 `Image.m_Color` 原文 `(0.2901961, 0.9529412, 0.6823529, 1)`。
        /// ⚠️ 与 General 页 `GenFieldTint`（`0.28627452,0.9647059,0.6862745`）**不是同一个值**（两处各抄各的，别归一）。</summary>
        public static readonly Color AcInTint = new Color(0.2901961f, 0.9529412f, 0.6823529f, 1f);
        public static readonly Color AcLinkColor = new Color(1f, 1f, 1f, 0.8235294f);
        public static readonly Color AcErrColor = new Color(1f, 0f, 0.0580378f, 1f);
        /// <summary>`40K_dropdown_bg` 的九宫格（**贴图 px**，本工程已有的一份 = `LstPanelBorder`）。
        /// `m_PixelsPerUnitMultiplier`：账号页那两颗是 **1.0**、登录弹窗那两颗是 **1.2**（逐颗实读）
        /// ⇒ 角块 = `m_Border ÷ ppuMul`（见 `NineOut` 的 doc）。</summary>
        public const float AcInTexW = 119f, AcInTexH = 102f;
        public static readonly Vector4 AcInBorder = new Vector4(23f, 20f, 23f, 20f);
        /// <summary>输入框底板那张图 —— 原版那四颗的 `Image.m_Sprite` PathID `-5728790147372056906`
        /// 解出来就是 `40K_dropdown_bg`（与语言下拉那族**同一张**）。见 <see cref="AcInput"/>。</summary>
        public const string AcInArt = "40K_dropdown_bg";

        // `Player Id`（原版在页标题右上方；**出厂 `m_IsActive=0`、且 `Refresh` 从不激活它** ⇒ 原版永远不显示）
        public const float AcPidL = 1148.33f, AcPidT = 165.43f, AcPidR = 1515.44f, AcPidB = 204.46f;
        public const float AcPidTextL = 1084.93f, AcPidTextT = 156.38f, AcPidTextR = 1515.44f, AcPidTextB = 208.99f;
        public const float AcPidIconL = 1075.46f, AcPidIconT = 152.00f, AcPidIconR = 1132.30f, AcPidIconB = 208.99f;
        public const float AcPidFontPx = 40f;
        /// <summary>`Player ID: ` 这一截 —— 取自原版 prefab 里那颗 TMP 的 `m_text`（`"Player ID: 325161617"`），
        /// ⛔ 那一串数字是**原版玩家自己的 id**、不是格式的一部分。**我们自己的 id 是本机模拟值**
        /// （`AccountState.PlayerId`，见那一段）。</summary>
        public const string AcPidPrefix = "Player ID: ";
        public const string AcPidIconArt = "Copy@3x";       // 2026-10-31（B109_E34）已导入 `Art/ui_menu/Copy@3x.png`（48×48，`MENU_IMAGES` 登记）；⚠️ 本行原注「本地还没有」不成立（解包里一直有、只是没导）

        // `Subscribe Newsletter`（**整颗就是一个钮**：`EverguildButton` 的 `m_TargetGraphic` = 它自己的 TMP）
        public const float AcNewsL = 596.52f, AcNewsT = 552.99f, AcNewsR = 1195.98f, AcNewsB = 629.70f;
        public const float AcNewsFontPx = 40f;

        // `Social Media Links`（HLG 排的五个外链钮；**逐颗绝对值**见下面那把 `AcSoc*`，⛔ 别按等距推）
        public const float AcSocL = 584.92f, AcSocT = 666.74f, AcSocR = 1222.15f, AcSocB = 747.64f;
        public static readonly string[] AcSocNode =
            { "Discord Button", "IG Button", "Facebook Button", "Twitter Button", "Youtube Button" };
        public static readonly string[] AcSocArt =
            { "Discord-Logo-Color", "Instagram_icon", "fb-icon",
              "Twitter_Social_Icon_Rounded_Square_Color", "YouTube_full-color_icon_(2017).svg" };
        public static readonly string[] AcSocKey =
            { "MainMenu/Settings/ButtonLabel/Discord", "MainMenu/Settings/ButtonLabel/Instagram",
              "MainMenu/Settings/ButtonLabel/Facebook", "MainMenu/Settings/ButtonLabel/Twitter",
              "MainMenu/Settings/ButtonLabel/Youtube" };
        public static readonly string[] AcSocEn = { "Discord", "Instagram", "Facebook", "Twitter", "Youtube" };
        /// <summary>五条外链 —— 出处 = `d:/2/tools/il2cpp_out/stringliteral.json`（原版字面量表，逐条命中）。
        /// 🔴 **按【节点名】对上去的**（Discord 钮 → discord 那条 …）—— ⛔ 不是靠解 `AccountTab__OnSetup.c`
        /// 里那五个 `DAT_` 指针（那要逐个走托管字符串，本件没做）。**这一格是「按语义对」、不是「按地址对」**，
        /// 已写进报告。⚠️ `Twitch Button` **不在这五条里**：原版 Twitch 那条是运行时用玩家存档拼出来的
        /// （`AccountTab__OnSetup.c` 末尾那条 5 段 `String.Concat`）⇒ 我们**不打开外链、只记日志**。</summary>
        public static readonly string[] AcSocUrl =
            { "https://discord.gg/warpforge", "https://www.instagram.com/warpforge40k/",
              "https://www.facebook.com/warpforge40k/", "https://twitter.com/warpforge40k/",
              "https://www.youtube.com/channel/UCFFUq9a3MzPE3AxSE8zm-GQ" };
        public static readonly float[] AcSocX1 = { 584.92f, 712.36f, 839.81f, 967.26f, 1094.70f };
        public static readonly float[] AcSocX2 = { 712.36f, 839.81f, 967.26f, 1094.70f, 1222.15f };
        public static readonly float[] AcSocY1 = { 659.69f, 669.69f, 669.69f, 669.69f, 667.19f };
        public static readonly float[] AcSocY2 = { 754.69f, 744.69f, 744.69f, 744.69f, 747.19f };
        /// <summary>`Button Text`（恒关那一层）：左沿 = 钮左沿 **+12.69**、宽 **101.45**
        /// （五个逐颗实读，两项全同 ⇒ 只留一份）。
        /// 🔴 **2026-10-10（`A1216`）就地更正（铁律 5）**：这里原来还写着「**顶 = 钮顶 +30.12**」
        /// 与一条**逐颗不同**的高 `AcSocTxtH = {33.55, 13.55, 13.55, 13.55, 18.55}` ——
        /// 那两个都是 **prefab 字段值**，**不是原版跑起来的样子**：这五颗与全窗那一族一样挂着
        /// `AspectRatioFitter`（`m_Enabled = 1` · 宽控高 · 比值见 `ArfAspectRatio`）
        /// ⇒ 运行期高 **= 101.45 ÷ 5.140573024749756 = 19.7344，五颗全同**；
        /// 而 ARF **保中心**，五颗的 prefab 框中心本来就都是 **706.585** ⇒ **顶 / 底也五颗全同**。
        /// ⇒ 「钮顶 + 30.12」与「逐颗不同的高」**两条都已不成立**，换成 `AcSocTxtT` / `AcSocTxtB`
        /// 一对**绝对值**（原版跑完 ARF 的实测：**696.71…716.45**，
        /// `python -I 工具/menu_dump.py bundle_menus_assets_all "Main Menu Settings Window" --depth 12
        /// --no-sprite --no-ancestor-scale` 现读）。判据全文 → `资料/普查产出_第十会话/R3_三笔查实.md` §三·逐颗表。
        /// ⚠️ `AcSocTxtW` 保留 2 位（101.45）—— 上面那个 19.7344 是按精确值 101.4460 算的，
        /// 差 0.0008 落在 0.01px 以下，不必把宽度也改精度。**字号 43 / 31.05 交替**（逐颗实读，⛔ 不统一）。</summary>
        public const float AcSocTxtDx = 12.69f, AcSocTxtW = 101.45f;
        /// <summary>那行字的**顶 / 底**（原版 ARF 之后的绝对值，五颗全同；见上面那条更正）。</summary>
        public const float AcSocTxtT = 696.71f, AcSocTxtB = 716.45f;
        public static readonly float[] AcSocTxtFont = { 43f, 31.049999f, 43f, 31.049999f, 43f };

        // `Buttons` —— 原版这颗是个 **100×100 的空容器**（挂 `PlatformBasedComponents`，按平台开关子件），
        // 两个 HLG 组 + 两颗中缝钮都在它下面。⛔ 它自己**没有图**（别给它画东西）。
        public const float AcBtnsL = 972.65f, AcBtnsT = 690.47f, AcBtnsR = 1072.65f, AcBtnsB = 790.47f;
        // `Unregistered Buttons`（HLG · 622×90 · 组内两颗 300×90）
        public const float AcUnregL = 891.25f, AcUnregT = 545.27f, AcUnregR = 1513.25f, AcUnregB = 635.27f;
        public const float AcRegL = 1213.25f, AcRegR = 1513.25f;        // `Register Button`
        public const float AcULoginL = 1202.25f, AcULoginR = 1502.25f;  // `Login Button `（**名字末尾有一个空格**）
        // `Registered Buttons`（HLG · 660×90 · 组内两颗 300×90）
        public const float AcRegdL = 596.52f, AcRegdT = 805.36f, AcRegdR = 1256.52f, AcRegdB = 895.36f;
        public const float AcSwitchL = 596.52f, AcSwitchR = 896.52f;    // `Switch Account Button`
        public const float AcLogoutL = 926.52f, AcLogoutR = 1226.52f;   // `Logout Button`
        // 中缝那两颗（**不在任何 HLG 里**，绝对矩形逐颗实读）
        public const float AcTwitchL = 909.35f, AcTwitchT = 805.36f, AcTwitchR = 1206.66f, AcTwitchB = 895.36f;
        public const float AcDeleteL = 1216.52f, AcDeleteT = 806.07f, AcDeleteR = 1516.52f, AcDeleteB = 896.07f;
        public const float AcBtnFontPx = 40f, AcTwitchFontPx = 38f;
        /// <summary>Twitch 钮那抹洋红 —— 原版 `Image.m_Color` 原文 `(1, 0, 0.8893332, 1)`。</summary>
        public static readonly Color AcTwitchTint = new Color(1f, 0f, 0.8893332f, 1f);
        /// <summary>`Delete Button` 的红 —— 原版 `Image.m_Color` 原文 `(1, 0.0327738, 0, 1)`。</summary>
        public static readonly Color AcDeleteTint = new Color(1f, 0.0327738f, 0f, 1f);
        /// <summary>七颗「大钮」的 `Button Text` 矩形（**逐颗实读** —— ⛔ 不是「钮矩形 ± 同一个内缩」，
        /// 七颗的内缩互不相同：`11.00 / 12.69 / 12.69 / 12.69 / 12.69 / 12.69 / 12.69`）。
        /// 🔴 **2026-10-10（`A1216`）：这里的 `y` 是【ARF 之后】的值**（`x` 照旧 = prefab 字段 ——
        /// ARF 是「宽控高」，**只改高、不动 x、保中心**）。这七颗与全窗那一族一样挂着
        /// `AspectRatioFitter`（`m_Enabled = 1` · 宽控高 · 比值见 `ArfAspectRatio`）
        /// ⇒ **跑起来的高 = 宽 ÷ 5.140573024749756**：
        /// `Register`(277.60) → **54.0018** · `Unregistered Login`(274) → **53.3015** ·
        /// `Twitch`(271.31) → **52.7787** · `Delete`(274) → **53.3015** · `Switch`(274) → **53.3015** ·
        /// `Logout`(274) → **53.3015** · `LoginWindow Login`(283.17) → **55.0857**。
        /// <para>⇒ 其中 **三格（`Register` / `Delete` / `Switch`）prefab 里本来就烘成了 ARF 值**
        /// （差 ≤ 0.002）⇒ **本笔一格没动**；**另四格**（`Unregistered Login` / `Twitch` / `Logout` /
        /// `LoginWindow Login`）原来抄的是 ARF **之前**的字段值 ⇒ 按「保中心」换成 ARF 之后的值
        /// （四格的 `x` 不变，只有 `y1 / y2` 变了）。</para>
        /// <para>判据（现读）= `python -I 工具/menu_dump.py bundle_menus_assets_all "Main Menu Settings Window"
        /// --depth 12 --no-sprite --no-ancestor-scale` 的 `Button Text` 那一列（逐颗与上面七个数吻合）；
        /// 判据全文 → `资料/普查产出_第十会话/R3_三笔查实.md` §三·逐颗表。</para>
        /// 序 = Register · Login(Unregistered) · Twitch · Delete · Switch · Logout · LoginWindow 那颗 Login。</summary>
        public static readonly PxRect[] AcBtnText =
        {
            new PxRect(1224.25f, 562.66f, 1501.85f, 616.66f),   // Register（prefab 已烘成 ARF 值）
            new PxRect(1214.94f, 563.01f, 1488.94f, 616.31f),   // Login Button （Unregistered）· 🔴 ARF 后
            new PxRect( 922.04f, 823.36f, 1193.36f, 876.14f),   // Twitch · 🔴 ARF 后
            new PxRect(1229.21f, 823.81f, 1503.21f, 877.11f),   // Delete（prefab 已烘成 ARF 值）
            new PxRect( 609.21f, 823.10f,  883.21f, 876.40f),   // Switch Account（prefab 已烘成 ARF 值）
            new PxRect( 939.21f, 823.10f, 1213.21f, 876.40f),   // Logout · 🔴 ARF 后
            new PxRect(1251.03f, 497.95f, 1534.20f, 553.04f),   // Login Window 那颗 Login Button · 🔴 ARF 后
        };
        /// <summary>那一圈「名字末尾带空格」的原版 GO 名 —— **逐字照抄**（`bundle_menus_assets_all/GameObject/
        /// Login Button.json` 的 `m_Name` 就是 `"Login Button "`）。⛔ 别「顺手 trim」：自检 `FindChild` 按名字找。
        /// ⚠️ 原版这一列**两颗**都是这个名字（`Unregistered Buttons` 里一颗、`Login Window` 里一颗）。</summary>
        public const string AcLoginBtnName = "Login Button ";

        // ============================================================ 🆕 2026-10-19（A1175）登录弹窗
        // 判据同上（`menu_rect … "Login Window" --no-ancestor-scale` + `w4probe` + 反编译）。
        // 🔴 **它长在 `Account Tab` 的子树里**（原版 `Account Tab > Login Window`，**不是外链 prefab** ——
        // `RectTransform_-7567295423343788122.json` 的 `m_Father` 就是 `Account Tab` 那颗、`m_FileID = 0`）。
        // ⇒ 我们**照原版套在页子树里**、`SetActive` 开关，⛔ 不另立一扇 `GameWindow`。
        public const float LwL = 360.36f, LwT = 264.65f, LwR = 1568.94f, LwB = 664.65f;   // 1208.58 × 400
        /// <summary>`Backgroun filler`（原版拼写就是 `Backgroun`，少一个 `d` —— ⛔ 别改）：
        /// 不透明黑 `(0,0,0,1)`、**无 sprite**、`m_RaycastTarget = 1`。</summary>
        public const float LwFillL = 372.27f, LwFillT = 274.19f, LwFillR = 1556.31f, LwFillB = 650.43f;
        /// <summary>`Mask` + 它下面那颗 `Background fill`（`40k_popup_texture` Tiled · `ppuMul 2` ⇒ **64 px 一格**）。</summary>
        public const float LwMaskL = 370.75f, LwMaskT = 274.09f, LwMaskR = 1559.07f, LwMaskB = 654.85f;
        public const float LwLblL = 402.52f, LwLblR = 840.02f, LwLblH = 60f;
        public const float LwEmailLblT = 308.43f, LwPwdLblT = 437.71f;
        public const float LwInL = 402.52f, LwInR = 1214.52f, LwInH = 60f;
        public const float LwEmailInT = 367.67f, LwPwdInT = 497.75f;
        // ⚠️ 弹窗那两颗输入框的 `Text Area` 内缩与高**与账号页那两颗逐值相同**（20 / 31，逐颗实读）
        //    ⇒ **不另开一对常量**（同一条规则只留一处）—— 共用 `AcAreaInset` / `AcAreaH`。
        /// <summary>🔴 弹窗这两颗输入框的 `m_PixelsPerUnitMultiplier` = **1.2**（账号页那两颗是 1.0）——
        /// uGUI 按 `m_Border ÷ ppuMul` 画角块 ⇒ **角块比账号页那两颗小 1/1.2**。⛔ 别抄成同一个值。</summary>
        public const float LwInPpuMul = 1.2f;
        public const float LwForgotL = 777.02f, LwForgotR = 1214.52f, LwForgotT = 451.74f, LwForgotB = 496.11f;
        /// <summary>`ErrorMensajeContainer`（原版拼写 `Mensaje` = 西语残留，⛔ 别改成 `Message`）——
        /// 一个 HLG：左骷髅 + 右错误行。**打开弹窗时整块关掉**（`BasicLoginWithEmailWindow__Open.c`：
        /// `param_1[0x13]` 那颗 `SetActive(0)`），登录中才亮。</summary>
        public const float LwErrBoxT = 576.78f, LwErrBoxB = 613.51f, LwErrBoxL = 402.52f, LwErrBoxR = 1214.52f;
        public const float LwLoadL = 402.52f, LwLoadT = 576.19f, LwLoadR = 440.42f, LwLoadB = 614.10f;
        /// <summary>🔴 错误行的**右沿 1226.52 超出弹窗右沿 1214.52**（原版就这样 —— HLG 把子件撑出去了）。
        /// **照抄**（铁律 11），并在报告里记一笔。</summary>
        public const float LwErrL = 452.42f, LwErrR = 1226.52f;
        public const float LwBtnL = 1238.33f, LwBtnT = 496.10f, LwBtnR = 1547.50f, LwBtnB = 556.10f;
        public const float LwCloseL = 1526.15f, LwCloseT = 232.15f, LwCloseR = 1601.15f, LwCloseB = 307.15f;
        public const float LwCloseIconL = 1535.46f, LwCloseIconT = 242.40f, LwCloseIconR = 1591.83f, LwCloseIconB = 296.90f;
        public const float LwFormFontPx = 37f, LwLinkFontPx = 32f, LwBtnFontPx = 40f;
        /// <summary>弹窗自己的名字 —— 照原版 GO 名（`Account Tab > Login Window`）。</summary>
        public const string LwNodeName = "Login Window";

        /// <summary>🔴 **2026-10-19（A1175）弹窗那一族的渲染队列** —— 夹在**本窗既有最高档
        /// （语言下拉 `QScroll = 3144`）之上、`Tooltip`（4077–4079，2026-10-20 从 3605–3607 搬来）之下**，
        /// 且**严格高于本页所有内容**（`QContent 3133` / `QText 3134` / 命中 `QOverlay 3135`）。
        /// <para>⚠️ 全工程这一段（3100–3169）本来就是**所有窗共用**的（`BoosterPackOpenWindow` 的注释里
        /// 写着「全屏/弹窗那一整段」）⇒ 撞号是常态（例：`PromptPopup.QShade` = 本窗 `QBlocker` = 3140）。
        /// **本件只保证两件事**：① 弹窗内**自洽**（`QLwBlocker` &lt; `QLwHit`）；② 弹窗整段
        /// **高于本窗内容** —— 否则点弹窗会穿透到底下那一页。</para>
        /// <para>🔴 **`QLwHit` 与 `QLwText` 之间那一档（3149）是给「吃点击」那层留的**：
        /// `MenuDraw.Absorb` **自己算** `q = qContentMin − 1`（= `QLwHit − 1`）⇒ 调用方**别写死**它
        /// （这与 `MenuDraw.Absorb` 那段「档由本函数算，让调用方各挑一档迟早挑错」是同一条）。
        /// —— 它必须**严格低于 `QLwHit`**：那个吸收层盖满整个弹窗，与弹窗里那几颗真按钮**重叠**
        /// ⇒ 同号时谁吃到命中退化成「枚举顺序」（症状：点 `Log in` 有时没反应）。</para>
        /// <para>⚠️ 与 `QLwText`（3149）**同号**是**有意**的：命中那一层只比「哪颗 quad 的队列大」，
        /// 而文字层**没有命中区**（`Label` 不是 `ImageQuad`）⇒ 同号不抢命中
        /// （同 `MenuDraw.Absorb` 那段「q 与某个文字档同号是无害的」）。</para>
        /// <para>🔴 **`QLwHit = 3150` 是全工程「全屏/弹窗那一整段（3100–3169）」里的第 51 个数** ——
        /// 它与 `PlayerProfileWindow.QShade`（3150）**撞号**，已知且**只在两扇窗同开时**才可能有歧义
        /// （那一段本来就全域共用，例：`PromptPopup.QShade` = 本窗 `QBlocker` = 3140）。已写进报告。</para></summary>
        public const int QLwDim = 3145, QLwPanel = 3146, QLwFill = 3147, QLwContent = 3148,
                         QLwText = 3149, QLwHit = 3150;

        // ============================================================ 🆕 2026-10-19（A1183）支持页
        // 判据（逐值出处）：
        //   · **几何** = `python 工具/menu_rect.py bundle_menus_assets_all "Support Tab" --depth 4
        //     --no-ancestor-scale`（**未缩放帧 = 设计 px**；本窗所有包装函数收的就是这个坐标系）。
        //     🔴 **必须带 `--no-ancestor-scale`**：不带的话印的是**屏幕 px**（本窗根 `m_LocalScale = 0.9`
        //     已经乘进去），照抄会整体缩 11%（同账号页那条）。
        //   · **组件 / 词条 / 颜色 / 字号 / 对齐** = `python -I d:/tmp/wf_w4probe/w4probe.py
        //     bundle_menus_assets_all "Support Tab" 4`（逐颗 MB 原字段）。
        //   · **显隐** = 全量反编译 `d:/2/tools/decomp_full/SupportTab__{OnSetup,OnClickSupport,OnDestroy}.c`
        //     + `PlatformBasedComponents__{Start,DisplayPlatform}.c`
        //     + `d:/2/Warpforge_code/Scripts/Assembly-CSharp/PlatformBasedComponents.cs`（枚举值）。
        //
        // 🔴 **层 × 出现条件**（完整表；`PHY` = 本页 `PlatformBasedComponents` 那颗 MB
        //    `MonoBehaviour_-495934671143534682.json`，`SETUP` = `SupportTab__OnSetup.c`）：
        //
        // | 层（原版 GO 名） | 出厂 `m_IsActive` | 运行时条件 | 出处 |
        // |---|---|---|---|
        // | `Support Tab`（页根，挂 `SupportTab` + `PlatformBasedComponents`） | **0** | 由页签切换决定 | 实读：`menu_rect` 印 `INACT` |
        // | ├ `Tab Title`（mTerm `Settings/Support/Title`） | 1 | **恒开**（三档平台组都是 1） | `PHY` |
        // | ├ `Faq Text`（`Settings/Support/FAQText`） | 1 | **PC=1** · iOS/android=**0** | `PHY` |
        // | ├ `Faq Button`（+ `Button Text` / `External Link Icon`） | 1 | **PC=1** · 其他 **0** | `PHY` |
        // | ├ `Contact Text`（`Settings/Support/MiddleText`） | 1 | **PC=1** · 其他 **0** | `PHY` |
        // | ├ `Contact Button`（+ 两子件） | 1 | **PC=1** · 其他 **0** | `PHY` |
        // | ├ `Email Text`（`Settings/Support/ContactText`） | 1 | **PC=1** · 其他 **0** | `PHY` |
        // | ├ `bottom links`（HLG：`Terms of Service` + `Privacy Policy` 两棵） | 1 | **三档都是 1** | `PHY` |
        // | ├ `Support Button`（+ `Button Text`；**没有** `UrlButton`） | 1 | **PC=0** · iOS/android=**1** | `PHY` |
        // | ├ `Faq Text Mobile`（`Settings/Support/FAQTextMobile`） | 1 | **PC=0** · 其他 **1** | `PHY` |
        // | └ `Email Text Mobile`（`Settings/Support/ContactText`） | 1 | **PC=0** · 其他 **1** | `PHY` |
        //
        // 另有两处**代码**判据（`SETUP`）：
        //  ① `termsOfServiceButton`（字段序第 2 个 = `+0x38`）的显隐 ——
        //     🔴 **2026-10-10（`A1209`）就地更正（铁律 5）**：这里原来写「拿到的是**运行时才算得出来的 URL**…
        //     ⇒ 这一颗的显隐**在本地判不了**，本件停在出厂值 1」。**错了 —— 本地判得了、而且恒 `false`**：
        //     那个串 = `GameStaticData.TermsOfServiceUrl`（静态字段偏移 `0x70`，`dump.cs:119411`），
        //     而 `GameStaticData__.cctor.c:147` 在静态构造里**显式赋成 `null`** ⇒ 原版跑起来**恒 `SetActive(false)`**。
        //     判据全文 → `资料/普查产出_第十会话/R4_布局刻度族查实.md` §四。
        //     ⇒ 我们已照此关掉（`BuildSupportPage` 的 ⑧·a，⛔ 只关这一颗）。
        //  ② `supportButton`（字段序第 5 个 = `+0x50`）挂 `OnClickSupport`
        //     → `HelpshiftManager.ShowFAQ(profile.faqId)`（**服务器 SDK**，本地没有）。
        //     ⚠️ 字段序 → 偏移的对应是**由本页自己的 JSON 字段序 + 那颗「没有 `UrlButton`」的结构反推的**
        //     （`MonoBehaviour_7781154552317837222.json`：privacy / terms / faq / contact / support，
        //      与 `+0x50` 那颗恰好就是**唯一没有 `UrlButton`** 的 `Support Button` 互证）。
        //
        // 🔴 **三档平台组**（`PHY` 的 `platforms`；枚举值出处 = `PlatformBasedComponents.cs`：
        //    `android = 0` · `iOS = 10` · **`PC = 20`**）—— **每组都列全了同样那 10 件**，只是开关不同：
        //    · **PC(20)**：`Tab Title` `Faq Text` `Faq Button` `Contact Text` `Contact Button` `Email Text`
        //      `bottom links` **开**；`Support Button` `Faq Text Mobile` `Email Text Mobile` **关**；
        //    · **iOS(10) / android(0)**：`Tab Title` `bottom links` `Support Button` `Faq Text Mobile`
        //      `Email Text Mobile` **开**；其余五件**关**。
        //    ⇒ **我们是 PC 游戏**，而且原版 `PlatformBasedComponents__Start.c` **无条件**只跑
        //      `platformType == 0x14 (= 20 = PC)` 那一组 ⇒ **按 PC 档落地**（这也是原版开局的默认档）。
        //
        // 🔴 **四颗外链钮的 URL**：`SETUP` 里那四条是**托管字符串指针**（`DAT_1842399e8` / `DAT_184236fe8` /
        //    `DAT_1842370e8` + 一条运行时拼的），**本地解不出来**（这三个 `DAT_` 在全量反编译里
        //    **只出现在 `SupportTab__OnSetup.c` 这一处**、`stringliteral.json` 也不带地址 ⇒ 无从对上）。
        //    ⇒ 本件按**语义**把 `stringliteral.json` 里那几条 URL 对到钮上（**这一格是「按语义对」、
        //      不是「按地址对」**，与账号页那五条外链**同一个口径**），并在报告里如实标注。
        //    🔴 **2026-10-10（`A1209`）就地更正（铁律 5）**：这里原来写「⛔ `Terms of Service` 一条都对不上
        //      ⇒ 它**不打开外链、只出声**」—— 「不打开」对，但**理由那句是错的**：
        //      它压根不是「查不到 URL」，而是**原版那一颗恒关**（`GameStaticData.TermsOfServiceUrl`
        //      在静态构造里被显式赋 `null` ⇒ `SetActive(false)`，见上面 ① 与 `BuildSupportPage` 的 ⑧·a）
        //      ⇒ 它**在原版里永远不显示**，点不到，也就无所谓「打开哪一个」。⛔ 别把这一条读成「我们没找到 URL」。
        public const float SpTitleAutoMinPx = 4f;       // 原版 `Support Tab > Tab Title`：min 4 / max 55 / base 55 · 折行 1
        public const float SpFontPx = 35f;              // 本页**十颗** TMP 的 `m_fontSize` 全是 35（逐颗实读）
        public const float SpBtnFontPx = 35f;           // 四颗钮里 `Button Text` 的 `m_fontSize` 也是 35

        // ---- 正文那几行（`Text`）----
        public const float SpFaqTextL = 596.52f, SpFaqTextT = 272.24f, SpFaqTextR = 1538.78f, SpFaqTextB = 357.24f;
        public const float SpContactTextL = 596.52f, SpContactTextT = 452.62f, SpContactTextR = 1538.78f, SpContactTextB = 515.56f;
        public const float SpEmailTextL = 596.52f, SpEmailTextT = 619.75f, SpEmailTextR = 1538.78f, SpEmailTextB = 757.75f;
        public const float SpFaqTextMobL = 596.52f, SpFaqTextMobT = 272.24f, SpFaqTextMobR = 1538.78f, SpFaqTextMobB = 364.22f;
        public const float SpEmailTextMobL = 596.52f, SpEmailTextMobT = 455.25f, SpEmailTextMobR = 1538.78f, SpEmailTextMobB = 593.25f;

        // ---- 四颗外链钮（300×60 那一档；⛔ 宽不是 324 —— `menu_dump` 印的 324 是**屏幕 px**，设计值 360）----
        public const float SpFaqBtnL = 596.52f, SpFaqBtnT = 373.11f, SpFaqBtnR = 956.52f, SpFaqBtnB = 433.11f;
        public const float SpContactBtnL = 596.52f, SpContactBtnT = 529.90f, SpContactBtnR = 956.52f, SpContactBtnB = 589.90f;
        /// <summary>`Support Button` —— 与 `Faq Button` **几乎同一个矩形**（只差 0.74）：它是 **mobile 那一档**
        /// 才亮的那颗（PC 档关着），原版两个平台组**共用同一块位置**（`Faq` vs `Support` 二选一）。
        /// ⛔ **PC 档下它和 `Faq Button` 重叠** —— 原版就是靠平台组不同时亮来错开的，我们照抄这条显隐。</summary>
        public const float SpSupportBtnL = 596.52f, SpSupportBtnT = 372.37f, SpSupportBtnR = 956.52f, SpSupportBtnB = 432.37f;
        /// <summary>钮上那行 `Button Text`（**逐颗实读** —— ⛔ 不是「钮矩形 ± 同一个内缩」：
        /// Faq/Contact 两颗的内缩一样，`Support` 那颗**不一样**）。</summary>
        public const float SpTxtFaqL = 657.72f, SpTxtFaqT = 375.45f, SpTxtFaqR = 942.12f, SpTxtFaqB = 430.77f;
        public const float SpTxtContactL = 657.72f, SpTxtContactT = 532.24f, SpTxtContactR = 942.12f, SpTxtContactB = 587.57f;
        public const float SpTxtSupportL = 624.77f, SpTxtSupportT = 371.50f, SpTxtSupportR = 942.12f, SpTxtSupportB = 433.23f;
        /// <summary>`External Link Icon` 在钮内的框（Faq / Contact 两颗逐值相同：40.12×31.53）。</summary>
        public const float SpIconFaqL = 606.46f, SpIconFaqT = 387.35f, SpIconFaqR = 646.58f, SpIconFaqB = 418.88f;
        public const float SpIconContactT = 544.14f;    // 同一对 x，只是纵移了 156.79

        // ---- `bottom links`（HLG 排的两棵：`Terms of Service` + `Privacy Policy`）----
        // ⚠️ 原版这一组**自己不在 `activeInHierarchy` 里**（它在`Support Tab` 下、而页是关的）
        //    ⇒ `menu_rect` 印的是**布局跑之后**的设计值；本工程不实现 LayoutGroup ⇒ 照这些**绝对值**摆
        //    （同账号页 `Social Media Links` 那几组的既有做法）。
        public const float SpLinksL = 596.52f, SpLinksT = 803.15f, SpLinksR = 1538.78f, SpLinksB = 862.15f;
        public const float SpTermsL = 596.52f, SpTermsT = 803.14f, SpTermsR = 1067.65f, SpTermsB = 862.15f;
        public const float SpTermsTxtL = 646.52f, SpTermsTxtR = 1067.52f;      // `Terms of Service Text`（mTerm `Settings/Support/TermsOfService`）
        public const float SpPrivacyL = 1067.65f, SpPrivacyT = 803.14f, SpPrivacyR = 1538.78f, SpPrivacyB = 862.15f;
        public const float SpPrivacyBtnL = 1117.65f, SpPrivacyBtnR = 1538.65f;  // `Privacy Policy Button`
        public const float SpPrivacyTxtL = 1122.65f, SpPrivacyTxtT = 791.57f, SpPrivacyTxtR = 1538.65f, SpPrivacyTxtB = 872.50f;
        /// <summary>`bottom links` 里那两颗 `External Link Icon`（**逐颗实读**：Terms 那颗宽 40.00、
        /// Privacy 那颗也是 40.00 —— 与上面那两颗 40.12 不是同一个数，两处各抄各的）。</summary>
        public const float SpTermIconL = 596.52f, SpTermIconT = 816.88f, SpTermIconR = 636.52f, SpTermIconB = 848.41f;
        public const float SpPrivIconL = 1067.65f, SpPrivIconR = 1107.65f;
        /// <summary>`Privacy Policy Button` 的绿 —— 原版 `Image.m_Color` 原文
        /// `(0.36862748861312866, 0.8941176533699036, 0.5874372720718384, **0.0**)`：**alpha 是 0**
        /// （那颗钮只画字、底子透明 —— ⛔ 别给它一个实心绿底）。</summary>
        public static readonly Color SpPrivacyTint = new Color(0.36862748861312866f, 0.8941176533699036f,
                                                               0.5874372720718384f, 0f);

        /// <summary>支持页那四颗外链钮的 URL —— **出处 = `d:/2/tools/il2cpp_out/stringliteral.json`**
        /// （逐条在字面量表里命中）。🔴 **按语义对上去的**（FAQ 钮 → helpshift 的 FAQ 那条 …）——
        /// ⛔ **不是**解 `SupportTab__OnSetup.c` 里那三个 `DAT_` 托管字符串指针（本地解不出，见本段头）。
        /// ⚠️ `Terms of Service` **不在这张表里** —— 但**理由不是「查不到」**：原版那一颗**恒关**
        /// （判据见上面 ① 与 `BuildSupportPage` 的 ⑧·a）⇒ 它跑不起来，也就没有「该打开哪条 URL」这一问。</summary>
        public const string SpFaqUrl = "https://everguild.helpshift.com/hc/app/4-warhammer-40-000-warpforge/";
        public const string SpContactUrl = "https://everguild.helpshift.com/hc/en/4-warhammer-40-000-warpforge/contact-us/";
        public const string SpPrivacyUrl = "https://www.warpforge40k.com/privacy-policy/";

        /// <summary>Support Button（PC 档恒隐藏）那颗 = 原版 `HelpshiftManager.ShowFAQ`，需要服务器会话；离线只在日志里说明，不冒充打开。</summary>
        const string SpSdkNote = "(离线无 Helpshift 会话：该客户端 SDK 入口不打开，未发送任何内容)";
        /// <summary>`Terms of Service` 那一下 —— 🔴 **2026-10-10（`A1209`）：这一颗在原版里恒关**
        /// （`GameStaticData.TermsOfServiceUrl` 静态构造里被赋 `null`，见 `BuildSupportPage` ⑧·a）
        /// ⇒ 本方法**跑到等于出问题**（节点关着，点不到它）。留着只为「结构照原样」这条：
        /// 哪天判据变了、那一颗亮起来，这一句会如实出声而不是静默什么都不做。
        /// ⛔ 别顺手编一条 `warpforge40k.com/terms` 顶上（那是「把查不到写成猜测」，本仓金规矩）。</summary>
        const string SpTermsUrlNote = " | Terms of Service: the original keeps this button disabled "
                                    + "(GameStaticData.TermsOfServiceUrl is explicitly nulled in the static ctor) "
                                    + "- no URL to open, so we do NOT open one";

        public const float FontLabel = 40f, FontSmall = 34f, FontButton = 40f;

        /// <summary>🆕 **2026-10-10（A207）**：设置窗**那一族「行标签」**的原版字号 = **42**（不是 40）。
        /// <para>判据（原版逐条实读）=`Small Screen Size Toggle/Label` · `Auto Zoom Toggle/Label` · `Vsync/Label` ·
        /// `FPS Limit/Title` · 三个 FPS 刻度 · 三个音轨行的 `Label` · `Quality Selector/Quality selector text`。
        /// 🔴 **本件亲读了一颗作证**：`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_2205799620510384038.json`
        /// （`m_text = "VSync"`）= **`m_fontSize 42 · m_fontSizeMin 29 · m_fontSizeMax 42 · m_TextWrappingMode 1`**。</para>
        /// <para>⛔ **别把 `FontLabel`（40）与它合并** —— 判据不同（`FontRowLabel` 是**逐颗实读**的原版 42）。
        /// 🔴 **2026-10-10（`A1210①`）就地更正（铁律 5）**：这里原来写着「`FontLabel` 上还站着两个**判据未定**的：
        /// ① `Quality Value` …」—— **① 已经查定了、也已经不站在 `FontLabel` 上了**：
        /// 原版 `Quality DropDown > Label` 是 **18 / 灰**（判据 → `QualLabelT` 那条 doc），
        /// 我们那一颗已按它改掉 ⇒ **`FontLabel` 现在只剩 ② 一个用户**：我们**自己的联机页** IP/Password 两颗
        /// （原版没有这一页 ⇒ 无对应物，是**我们的选择**）。
        /// ⚠️ 全窗字号扫描（`Editor/SettingsScene.cs` 的 `wantPx`）**同时允许 36 与 37.8** ⇒
        /// **合并错了它也不会红** ⇒ 必须分开（本件已另配一条**点名 `VSync`** 的断言来钉这一族）。</para></summary>
        public const float FontRowLabel = 42f;

        // 图（名字都是导入后的文件名 —— `CardArt.MenuUi` **不做空格→下划线转换**）
        public const string ArtPopup = "40k_popup";
        public const string ArtFill = "40k_popup_texture";
        public const string ArtCloseBg = "UI_Button_Round_background";
        public const string ArtCloseIcon = "40k_bt_close";
        /// <summary>🔴 **2026-10-18（A1053）**：关窗钮那颗 `Icon` 子件**自己的** `m_RaycastPadding`
        /// （原版实读 `(-20)⁴`；L,B,R,T · **负 = 外扩**）⇒ 命中区 = 子件矩形（`CloseIconL..CloseIconB`）
        /// 外扩 20 = **96.37 × 94.50**（⛔ 不是根矩形 `CloseL..CloseB` 的 75×75）。
        /// 🔴 **2026-10-19（第九会话 · `A1122`）就地补标注（铁律 5）**：上面这个 `96.37 × 94.50` 是
        ///   **【设计 px】**（未过 `Screen()`）—— 原文**没说是哪一档**，`A1120` 那轮的只读诊断就是拿它当
        ///   **屏上值**去比原版实读的 `86.73 × 85.05`，才误判成「两边都没定死」。
        ///   现算一遍（本窗根 `m_LocalScale` 恒 1、那 0.9 是**烘进坐标**的 —— 见 `Screen()` 与 `RootScale`）：
        ///   **× 0.9 ⇒ 屏上 = 86.73 × 85.04**（= 原版实读 `86.73 × 85.05`；那 0.01 差 = 本表 `CloseIconB`
        ///   比原版实读少 0.01，见 `资料/普查产出_第八会话/E1_A1120两条红.md` §⑤·3，**没改**）。
        ///   原版实读命令（只读、不跑 Unity）：`python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all
        ///   "Main Menu Settings Window" --depth 8 --substr "Generic Close Button"`
        ///   ⇒ `Icon` 含 pad = `86.73 x 85.05`、并打印「父链缩放 =(0.900000,0.900000)」（= 屏幕坐标那一档）。
        /// 算式只走 `MenuDraw.PaddedRect`；口径 → `普查_全仓命中区与关闭键族.md` §〇-1。
        /// ⚠️ 本窗是全仓唯一有 `RootScale 0.9` 的窗：子件**局部**矩形 56.37×54.50 × 0.9 = 屏幕上那 50.73×49.05
        /// —— 我们这套常量本来就是**局部那一档**（设计帧），所以这里直接用局部值 + 局部 pad，⛔ 不用再折 0.9。</summary>
        static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);
        public const string ArtSep = "40k_Separator_Fade_Sides_Vertical";
        public const string ArtTabBg = "40K_settings_button";
        // 会话439 · D3 静态取证（原版 `Main Menu Settings Window.prefab > … > Tab Buttons/*/button_bg.Image.m_Color`）：
        // 五颗页签的底图是 R=G=B 灰度浮雕（α≈179，hover/normal 的明暗已烘进贴图），**固定亮绿 tint 选中/未选同一常量**；
        // 选中只换图 ArtTabBg→ArtTabBgSel。旧码建 button_bg 未传 tint ⇒ 默认白 ⇒ 选中亮灰白（审查 P1「选中页签非原版绿色」根因）。
        public static readonly Color TabBgTint = new Color(0f, 1f, 0.6440792f, 0.70980394f);   // RGBA(0,255,164,181)；乘灰度图与α179后≈原版(7,70,47)观感
        /// <summary>会话439：原版五颗 `Tab Toggle Title` TMP `m_fontColor=(0.76862746,0.8117647,0.6784314,1)`≈#C4CFAD，选中与未选同值（非纯白）。</summary>
        public static readonly Color TabTitleTint = new Color(0.76862746f, 0.8117647f, 0.6784314f, 1f);
        /// <summary>会话439：原版五颗页签 `Icon.Image.m_Color=(1,1,1,0.8627451)` 白×α≈220（复刻旧值纯白α1偏亮约14%）。</summary>
        public static readonly Color TabIconTint = new Color(1f, 1f, 1f, 0.8627451f);
        /// <summary>页签**选中态**的底图。🔴 **2026-10-03 就地更正（A21）**：原来写的是 `…_selected` ——
        /// **原版选中态用的是 `_hover`**（`EverguildToggle.onSprite = 40K_settings_button_hover`，
        /// 判据 → `资料/普查产出_1003/按钮悬停图_普查.md` §一 + 块 1；同族 `PlayerProfileWindow` /
        /// `LeaderboardWindow` / `ChatPanel` / `AchievementsMenu` 四处**早就是这么写的**）。
        /// ⇒ 原版那边 `_selected` 是**悬停**图，本窗把两态配反了。</summary>
        public const string ArtTabBgSel = "40K_settings_button_hover"; public const string ArtTabHover = "40K_settings_button_selected";   // ✅ 已复刻（2026-11-04 · B141 · 5-17）：页签**悬停**图 = 原版 `m_SpriteState.m_HighlightedSprite`（`Main Menu Settings Window.prefab` 5/5 颗逐颗现读 = `_selected`；`_hover` 是选中态 `m_SelectedSprite`）
        public const string ArtButton = "40K_button";
        public const string ArtToggleOn = "40K_toggle_on";
        public const string ArtToggleOff = "40K_toggle_off";

        // ============================================================ 🆕 **2026-10-19（`N70` P0-3）**
        // 设置窗 Graphics 页那 4 行开关（`Small Screen Size Toggle` / `Auto Zoom` / `Use super sampling` /
        // `VSync`）的 `EverguildToggle` 逐字段实读（`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-1083006033978469938.json`；
        // 四行**逐值相同**）：
        //   · `m_Transition = 1`(ColorTint) · `m_FadeDuration = 0.1` · `m_ColorMultiplier = 1`
        //   · `m_TargetGraphic` = 子件 `Toggle` 上那颗 `Image` —— **sprite = `40K_dropdown_bg`**（119×102，
        //     Simple + `m_PreserveAspect = 1`），`m_Color` 白 ⇒ 屏幕上的颜色**全部来自下面这组 ColorTint**；
        //   · `graphic` = 子件 **`CheckMark`**（sprite `40K_settings_icon_checkmark` 66×51）⇒ **开/关只切勾**，
        //     ⛔ 不换方框的图（`changeSpriteOnValueChange = 0` / `colorTintOnValueChange = 0`）。
        // 🔴 **改前**：`Box` 画的是 `40K_toggle_on/off`（**301×120 的开关图**）、点击后**换方框贴图** ——
        //   那是另一族的控件；原版这一列是「绿框 + 勾」。⇒ 现在按上面三项逐条改回。
        //   ⚠️ `ArtToggleBox`（`40k_dropdown_bg`）就是预置体那颗 sprite —— 与下拉列表行那族（`:3160`）同图。
        public static readonly Color ToggleGreenNor = new Color(0.2862745f, 0.9647059f, 0.6862745f, 1f);
        public static readonly Color ToggleGreenHl  = new Color(0.2921413f, 0.9528302f, 0.6816804f, 1f);
        public static readonly Color ToggleGreenPr  = new Color(0.3058473f, 0.8207547f, 0.6105263f, 1f);
        public static readonly Color ToggleGreenSel = new Color(0.2901961f, 0.9529412f, 0.6823530f, 1f);
        public const string ArtInputBg = "InputFieldBackground";
        public const float PopupTexW = 359f, PopupTexH = 336f;
        public static readonly Vector4 PopupBorder = new Vector4(169f, 160f, 169f, 160f);
        /// <summary>`40k_popup_texture` 的平铺格 = 128 ÷ `ppuMultiplier 2`。</summary>
        public const float FillTilePx = 64f;
        /// <summary>`40K_button` 的九宫格 border（贴图 px）—— 同 `SettingsPanel` 投降钮那份实测值。</summary>
        public static readonly Vector4 BtnBorder = new Vector4(234f, 46f, 234f, 46f);
        public const float BtnTexW = 489f, BtnTexH = 107f;
        /// <summary>原版按钮绿（`Resign` 钮 / `OkButton` 同一支色）。</summary>
        public static readonly Color BtnGreen = new Color(0.3686f, 0.8941f, 0.5874f, 1f);
        public static readonly Color BtnGrey = new Color(0.62f, 0.62f, 0.66f, 1f);

        // 渲染队列：整窗一档（设置窗是弹窗，要盖住所有页；`Tooltip` 更高）
        public const int QShade = 3130, QPanel = 3131, QFill = 3132, QContent = 3133, QText = 3134, QOverlay = 3135;
        /// <summary>页签红点那一层（**压在图标之上**）。🆕 **2026-10-17（A1251）**：`Support` 键的
        /// `Badge Highlight` 与 `Icon`（`QOverlay`）在键的右上角**真的重叠** ⇒ 必须单独一档
        /// （同队列 = 谁盖谁不可控，见 `CLAUDE.md` §三「分层要用渲染队列」）。先例 = `ForgeTab` 的
        /// `QArmyBadge = QArmyIcon + 1`（`Shell/ForgeTab.cs` 的 `QArmyIcon`）。</summary>
        public const int QBadge = 3136;

        // ============================================================ 状态

        public SettingsTab Current { get; private set; }
        public static SettingsWindow Instance { get; private set; }

        // ---- 自检/将来接线要用的只读口（**别为了好看把它们藏起来**：自检拿不到就只能瞎猜）----
        public WfSlider[] AudioSliders { get { return _audioSliders; } }
        public Label QualityLabel { get { return _qualityLabel; } }
        /// <summary>只作日志/自检读数（联机页撤下后不再有任何可见 Label 绑定它）。</summary>
        public string Flash { get { return _flash; } }

        /// <summary>🆕 **2026-10-05（A81）**：压暗层的**命中区**节点（「点窗外关窗」）—— 自检用
        /// （`MenuDraw.ShadeRuleOk(darkHit, darkVisual, qContentMin, out why)` 的 `darkHit`；断言入口 =
        /// `MenuDraw.CheckShadeRule`。⚠️ **2026-10-08（A221③）签名订正**：原写第二参 `qShade`（调用方传的常量），
        /// A77⑬③ 起已换成**视觉压暗层** `darkVisual` —— 量的是那颗 quad 的 `RenderQueue`，不是传进来的常量）。</summary>
        public Transform ShadeHit { get { return transform.Find("BackgroundHit"); } }

        // ---- 🆕 2026-10-19（A1175）账号页 / 登录弹窗的只读口（**别为了好看把它们藏起来**：自检拿不到就只能瞎猜）----
        /// <summary>登录弹窗那棵子树（`Account Tab > Login Window`；关着时它自己的 `activeSelf == false`）。</summary>
        public Transform LoginWindowNode { get { return _loginWindow; } }
        /// <summary>弹窗当前**亮着**没有（读 `activeSelf`，不是 `activeInHierarchy` —— 它整条父链都在窗根下）。</summary>
        public bool LoginWindowOpen { get { return _loginWindow != null && _loginWindow.gameObject.activeSelf; } }
        /// <summary>页内 / 弹窗那四颗输入框（自检灌字用：`Text` 只读 + `SetText` 程序化写）。</summary>
        public AcInput AccountEmail { get { return _acEmail; } }
        public AcInput AccountPassword { get { return _acPwd; } }
        public AcInput LoginWindowEmail { get { return _lwEmail; } }
        public AcInput LoginWindowPassword { get { return _lwPwd; } }
        /// <summary>两颗错误行（页内 / 弹窗内）—— 里面是**动态**文案，所以有只读口给自检取。</summary>
        public Label AccountError { get { return _acError; } }
        public Label LoginWindowError { get { return _lwError; } }
        /// <summary>那颗 `Player Id`（恒关，见常量的「层 × 出现条件」表）。</summary>
        public Label AccountPlayerId { get { return _acPid; } }
        /// <summary>登录态（= 本机模拟的那一格，真值在 <see cref="AccountState"/>）。**只读**。</summary>
        public bool AccountLoggedIn { get { return AccountState.Registered; } }
        /// <summary>`AccountState` 的词条缺键清单（自检打印 / 报告用；空 = 那条键已在表里）。</summary>
        public static IList<string> AccountMissingTermKeys { get { return _acMissingKeys; } }

        readonly List<ImageQuad> _tabBgs = new List<ImageQuad>();
        /// <summary>页签底图对应的按钮（A17 换图用）—— **选中态是别人改底图的** ⇒ 换完要同步
        /// 按钮记的「常态图」，否则悬停退出会把选中态还原成未选中的图。</summary>
        readonly List<WindowButton> _tabWbs = new List<WindowButton>();
        readonly List<Transform> _pages = new List<Transform>();
        readonly List<string> MissingArt = new List<string>();

        /// <summary>🆕 2026-10-17：一条「文案跟语言走」的标签 —— `RefreshTexts()` 按它重设。
        /// 存**键**而不是存文本：语言一换就只要 `SetText(Loc.T(Key))`（⛔ 别在别处再存一份译文）。</summary>
        struct Keyed
        {
            public Label Lb; public string Key;
            /// <summary>🆕 **2026-10-09（第十会话 · `D1` 诊断）**：**缺键时的原版英文原文**（`null` = 老行为）。
            /// 见 `Term` 的 doc —— 没有它，`RefreshTexts` 就只能用裸 `Loc.T(键)`，缺键时会**把键名印到页签上**。</summary>
            public string En;
            public Keyed(Label lb, string key, string en = null) { Lb = lb; Key = key; En = en; }
        }
        /// <summary>页签上那几行字（目前只有 `General` 那条的词条是通的 —— 见 `BuildTabs` 的注释）。</summary>
        readonly List<Keyed> _tabLabels = new List<Keyed>();
        /// <summary>General 页里所有要翻译的标签（含那两个钮上的字）。</summary>
        readonly List<Keyed> _genLabels = new List<Keyed>();
        /// <summary>🆕 **2026-10-18（N62）**：三颗勾选行的标签（`Disable Bots` / `Disable Notifications` /
        /// `Touch Input`）—— 长英文折行后 `SetText` 会按 TMP 默认的 **Center** 重排，文字会压到复选框上
        /// （截图 `10_settings_english.png`）。这里存「标签 + 原版框」，在 `RefreshTexts()` 里重落
        /// `SetAlignLeft + AlignLeft`（原版这三颗是 `m_HorizontalAlignment = 1 (Left)`）。</summary>
        readonly List<CheckLabel> _genCheckLabels = new List<CheckLabel>();
        struct CheckLabel { public Label Lb; public PxRect R; }
        /// <summary>🆕 **2026-10-18（第四会话 · 双语③ · 换语言刷新链）**：**音频页 / 联机页**那几件
        /// 「`Build()` 里画一次」的玩家可见文字 —— `RefreshTexts()` 按它重设。
        /// <para>🔴 **为什么不照 `_genLabels` 存 `Keyed`（一个键）**：这一族里有两种 `Keyed` 表达不了的形状 ——
        /// ① **文本由两条键拼出来**（联机页那行说明 = `TitleNote` + `\n` + `TitleNoteBody`）；
        /// ② **不是 `Label`**（两个输入框的**占位提示**，那颗 `Label` 在 `MenuInputField` 内部、外面拿不到）。
        /// ⇒ 这一族登记的是「**把自己那一格重设一遍**」这个动作（⛔ 仍然**不存译文** —— 动作里现算 `Loc.T`）。
        /// ⚠️ 形状与 `_genLabels` 的差别**只有这一处**（存 `Action` 而不是存键），链的走法逐字相同：
        /// 建的那一刻登记、`RefreshTexts()` 里一个 `for` 扫一遍。</para>
        /// <para>🔴 **进链的判据只此一条**：它在 `Build()` 里画一次、而 `RefreshTexts()` 原本管不到它
        /// ⇒ 开着窗换语言时会**停在旧语言**。
        /// ⛔ **点/算的那一刻才取值的不要往这里加** —— `ShowHowToConnect()` / `EchoFlash()` / `RefreshLocalIp()` /
        /// `RedeemCode()` 本来就是每次现算 `Loc.T`，**天然跟语言走**（加进来是多余、还会掩盖真问题）。
        /// 🆕 **2026-10-18 补**：这几个方法**各自**现算 `Loc.T` 没错，但它们**交给状态行的那个 `_flash`**
        /// 原来是「算出来的那句话」⇒ 属**另一条口子**（`SetFlash` / `_flash` 那个属性，见它们的 doc），
        /// ⛔ **仍然别塞进本链**。
        /// ⛔ **也别并进 `_genLabels` / `_tabLabels`**：那两条链路的既有行为一个字不许变。</para></summary>
        readonly List<Action> _onLabels = new List<Action>();

        /// <summary>🆕 2026-10-18（第四会话 · 设置窗未接的标签）：**图像页那几行里「随 `RebuildGfxRows()` 重建」的字**。
        /// <para>🔴 **为什么它必须是一条【独立】短链、⛔ 不能挂进 `_onLabels`**：`RebuildGfxRows()`
        /// （`MenuDraw.ClearChildren` + 把 4~5 行整个重建）挂在 `_gfxScroll.OnChanged` 上 ⇒ **每滚一格都跑一遍**；
        /// 而 `_onLabels` 那条长链**只在 `Build()` 里 `Clear()` 一次** ⇒ 挂进去就会**每滚一次多几条指向
        /// 已销毁 `Label` 的闭包** —— 守卫 `lb != null` 对已销毁对象为 false ⇒ **静默跳过、不报错、无界增长**。</para>
        /// <para>本链的形状与 `_onLabels` **逐字同形**（登记的是「把自己那一格重设一遍」这个动作、⛔ 不存译文；
        /// 登记时机 = 建行的那一刻，扫法 = `RefreshTexts()` 里一个 `for`），只多一条口子：
        /// **`RebuildGfxRows()` 重建行【之前】先 `Clear()` 它**（清了才有「一格一份」的语义）。
        /// ⛔ **别去改 `_onLabels` 本身的结构**（它跟 `_genLabels` 共用 `Build()` 里那次 `Clear()`，动了有连带）。</para></summary>
        readonly List<Action> _gfxRowLabels = new List<Action>();

        // ============================================================ 🆕 2026-10-19（A1175）账号页 / 登录弹窗的控件
        /// <summary>登录弹窗那棵子树（恒挂在 `Account Tab` 下，出厂 `m_IsActive = 0`）—— **关着时是 null 之外唯一的空值**。
        /// 对外只读口 = <see cref="LoginWindowNode"/>。</summary>
        Transform _loginWindow;
        /// <summary>弹窗那颗绿关窗钮的 `Icon` 子件（悬停换图目标 —— 与主关窗钮同一条判据：
        /// `m_TargetGraphic` 指的是**子件 `Icon`**，⛔ 不是圆底盘）。</summary>
        ImageQuad _loginCloseIcon;
        /// <summary>四颗输入框（页内两颗 + 弹窗两颗）—— 本窗自建的那一族（见 <see cref="AcInput"/>）。</summary>
        AcInput _acEmail, _acPwd, _lwEmail, _lwPwd;
        /// <summary>两颗动态文字：页内错误行 / 弹窗错误行、以及那颗 `Player Id`。</summary>
        Label _acError, _lwError, _acPid;
        /// <summary>弹窗里那个 `ErrorMensajeContainer`（左边那颗转圈的骷髅 + 右边错误行）——
        /// **开弹窗时整块关掉**（原版 `BasicLoginWithEmailWindow__Open.c` 那句 `SetActive(0)`）。</summary>
        Transform _lwErrorBox;
        /// <summary>🆕 **B106_W15（2026-10-31）**：弹窗里那颗 `Animated Loading Image`（`Cog` 的父）——
        /// 原版提交时 `SetActive(true)`（判据 = `BasicLoginWithEmailWindow__LoginButtonClick.c` 的 `+0xa0`）。</summary>
        Transform _lwLoading;
        /// <summary>弹窗那颗 `Login Button` 的 `WindowButton`（= 原版 `+0x78` 那颗 `Selectable` ——
        /// 长度闸与等待态都开关它的 `interactable`）。</summary>
        WindowButton _lwLoginBtnWb;
        /// <summary>正在等服务器应答（= 原版 `waitingResponseObject` 那一档）。</summary>
        bool _lwWaiting;
        /// <summary>等待态剩余秒数（见 `BeginLoginWaiting` 的 🔶 说明）。</summary>
        float _loginWaitTimer;
        /// <summary>被 `RefreshAccount()` 开关的那几颗（**判据 = `AccountTab__Refresh.c` 只 `SetActive` 这 6 处**；
        /// 其余几颗（`Logout` / `Delete` / `Twitch` / `Login Window` / `Player Id`）原版**一个字都不碰**
        /// ⇒ 停在 prefab 值，本窗也照原样不碰）。</summary>
        Transform _acRegisterBtn, _acULoginBtn, _acResetBtn, _acForgotBtn, _acNewsBtn, _acSwitchBtn;
        Transform _acLogoutBtn, _acDeleteBtn;

        /// <summary>最后一次操作的结果（人话）。🔴 **现在是一个「现算工厂 + 求值结果」的属性**，
        /// 不再是那个只会记「算出来的那句话」的 `string`。
        /// <para>🆕 **2026-10-18（第四会话 · 联机页 `_flash` 现算工厂）**：原来的写法是
        /// **动作那一刻算出来的结果串存下来、之后只重印那句话** ⇒ 换语言后**旧语言那条结果串一直挂在状态行上**
        /// （历史：联机页曾把 `_flash` 印到状态行；会话441 B1 撤页后它只进日志/自检读数）。
        /// 现在：联机页那 **9 个赋值点**走 `SetFlash(Func&lt;string&gt;)` 存「**怎么算**」，读的时候现算
        /// —— `Loc.T` 的词条现取（换语言即跟着变）、运行期值在**点那一刻**就冻住（⛔ 别让重算去重读现场，
        /// 那会改变非语言行为 —— 见 `SetFlash` 的 doc）。</para>
        /// <para>🔴 **`set` 里为什么要 `_flashGet = null`**：图形页 / 通用页那几条走的是**属性 `set`**
        /// （波 1b 之前它们是 `_flash = "字面量"`，现在赋值右边也走语言表了，**但形状没变** ——
        /// 仍是「那一刻算好、存下来」那一档，不是 `SetFlash` 的现算工厂）—— 不在这儿把工厂清掉，
        /// 那几笔就会被**上一条联机结果**盖回去（静默回归）。
        /// ⚠️ 顺带记：那几条的字**每次现算 `Loc.T` 没错**（`ChooseQualityOption` / `ToggleVsync` … 都是点一下才拼），
        /// 所以它们**天然跟语言走**、不需要登记语言链（`_onLabels` 那条 doc 的判据）。</para></summary>
        string _flash
        {
            get { return _flashGet != null ? _flashGet() : _flashStore; }
            set { _flashGet = null; _flashStore = value; }
        }
        /// <summary>🆕 联机页那几条的「现算工厂」（`null` ⇒ 退回 `_flashStore`）。生命周期见 `Build()` 里那句 `Clear`。</summary>
        Func<string> _flashGet;
        /// <summary>求值结果（= 原来那个 `_flash` 字段）。</summary>
        string _flashStore;

        public static SettingsWindow Create(WindowsManager mgr)
        {
            var go = new GameObject("Main Menu Settings Window");
            var win = go.AddComponent<SettingsWindow>();
            win.type = WindowType.Popup;
            // 🔴 **2026-10-06（A154）就地订正**：这里原来是 `WindowsPlacement.Popup`(15) —— **原版写的是 5 = Canvas**。
            //   判据 = 原版那颗 MB `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_2730265326332837798.json`
            //   （挂在窗体根 GO `-9019961019057471578` 上，与根 RT 的 `m_GameObject` 互校过）的 `windowsPlacement: 5`；
            //   枚举值 → `d:/2/Warpforge_code/Scripts/Assembly-CSharp/WindowsPlacement.cs`（`None=0/Canvas=5/World=10/Popup=15`）。
            //   ⛔ **别推广成「大家都该是 5」**：原版 141 个带该字段的实例里 **15(Popup) 有 96 个（68%）、
            //   5(Canvas) 只有 10 个（7%）**；我们能对上的 26 扇窗里**只有这一扇**不一致
            //   （逐窗表 → `资料/普查产出_1006/A154_A155_窗口档位与缩放.md` §①-a/①-b）。
            //   ⚠️ 我们这套窗口栈里这个档位**只决定挂在哪颗锚点下**（绘制走 `ImageQuad` 显式队列、命中走 `PointerLayer`，
            //   都不看父链）⇒ 画面零影响；但它是一处**与原版的语义偏离**（原版三颗 Holder 是**有序兄弟**、
            //   档位决定叠放与命中优先级，且只有 `3 - PopUp Holder` 额外挂了 `Canvas(overrideSorting)` + `CustomRaycaster`）。
            win.placement = WindowsPlacement.Canvas;
            win.closeOnEsc = true;
            // 🔴 **2026-10-06（A165）就地订正（铁律 5）**：这里原来是 `1f`，注释还写着「实证 1.0」—— **抄错了**。
            //   同一颗 MB（`MonoBehaviour_2730265326332837798.json`）逐字段实读写的是
            //   **`extraScaleSmallScreen: 1.2000000476837158`**（1.2 家族：`BaseOfferPopup`×21 / `RankedRewardEventWindow` /
            //   `ChangeNameWindow` / `BoosterInfoPopup` 也都是 1.2）。⇒ **小屏 UI 开**时本窗放大 **1.2**。
            //   ⚠️ 这一扇 prefab 里**没有**烤 `menuScale`（窗口根上带成品的只有 `TrophyInfoPopup` 那 3 扇）
            //   ⇒ 「不覆盖」那一条与本窗无关，直接走 `extra` 这一支。
            win.extraScaleSmallScreen = 1.2f;             // 原版 MB 原文 1.2（⛔ 不是 1.0）
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            Instance = win;
            return win;
        }

        /// <summary>扳手：**原版未缩放的矩形** → 世界里的实际矩形（根 `m_LocalScale = 0.9`）。
        ///
        /// 🔴 **2026-09-26 实测**：**不能**用「把根节点 `localScale` 设成 0.9」来复刻这个 0.9（**结论仍成立，
        ///   但理由要改，见下面那条订正**）⇒ **把 0.9 烘进每一个矩形**（本文件的画图包装函数统一先过
        ///   `Screen()`），根节点保持 scale 1。
        ///   ⚠️ 这条与工程里那句「分层要用渲染队列不能用 z」同族：**我们的量测/命中都活在 scale 1 那一帧里**。
        ///
        /// 🔴 **2026-10-06 订正（铁律 5 · A165）**：本注原来写的机制是「父节点的缩放**对它不起作用**（实测：
        ///   75px 的钮挂在 0.9 的根下，渲出来仍是 **75.0**）」—— **那半句量错了对象**：`ImageQuad.WorldW/WorldH`
        ///   只是「传进去的那个数」（`_worldH` / `_worldH × _aspect`），**本来就不含父链缩放**；所以「渲出来仍是 75.0」
        ///   量的是**代码值**，不是渲染。**真正的渲染**走 Unity 的层级世界矩阵 —— 同一个矩阵既然把位置挪了 0.9
        ///   （本注后半句自己观察到了），就**也**会把网格乘 0.9（网格是**局部空间**的：`RebuildMesh` 写的顶点是 ±WorldW/2）。
        ///   **旁证（本仓自己的代码就靠这条）**：`Battle/WfSlider.cs` 里**两处**都在给 `localScale` —— 主路径是 `LayoutFill` → `FillPlace` 给**填条那三块子 quad** 设 `localScale.x`，后备路才是原来那句 `_fillRoot.transform.localScale = …`（现读 `:428`）（🔴 **2026-10-21 更正（`A1365` · 铁律 5）**：这里原来**只引了根那一处** —— `A1359` 把填条改成原版的「改锚点」之后，**根那一处已从常规路径退成后备路**（`Layout` 的 `_fillAnchorMode == false` 那一支，只在那三块子 quad 没按名字取到时才走，那一刻 `Create` 已经出声 + `LogWarning`）⇒ 它**不是空指针，但已不是常规路径**，单引它容易被读成「填条还是靠根缩放」。**论断（`localScale` 会缩渲染网格）本身仍然成立**）；
        ///   `Battle/SkillPanel.cs` 直接写 `q.transform.localScale = W01(宽) / q.WorldW`（= 「让这颗 quad 的世界宽 = 目标」）；
        ///   `Battle/AttackSelector.cs` 里那句 `_icons[i].transform.localScale = …` 的图标也是 `localScale = s`。
        ///   ⇒ **结论（烘进矩形、根保持 1）仍然照做**，但换一条站得住的理由：**我们的量测与命中都活在「scale = 1」那一帧**
        ///   （`ImageQuad.WorldW`、`LayoutSpace.PxX/PxY`、`PointerLayer.HitBoxPx` 都只读代码值/世界坐标、**不除也不乘
        ///   `lossyScale`**）⇒ 根上一带缩放，**画面会对、量出来的数全不对**（断言假绿/假红），命中区也会比画出来的小。
        ///   🔴 **这条订正由自检兜底**：`Editor/SettingsScene.cs` 的 A165 ⑤ 那条**前提断言**量的是
        ///   `MeshRenderer.bounds`（世界空间，**渲染真值**）—— 它绿 = 本条成立；它红 = 老注成立，
        ///   那时 `TransformScalerBySmallScreenUI` 得换实现（不能再往窗口根上乘）。
        ///   （A165 的小屏缩放器**就是**往窗口根上乘的 —— 它跟本窗那个 0.9 是两件事：0.9 是**固定的版面**，
        ///   小屏倍数是**运行时可变的**，运行时没法重建所有矩形的坐标。）</summary>
        public static PxRect Screen(float x1, float y1, float x2, float y2)
        {
            const float cx = 960f, cy = 540f;
            float S(float v, float c) { return c + (v - c) * RootScale; }
            return new PxRect(S(x1, cx), S(y1, cy), S(x2, cx), S(y2, cy));
        }

        public override void Open()
        {
            Build();
            OpenTab(Current);
        }

        public void CloseWindow() { Close(); }

        /// <summary>🆕 **2026-10-10（A176）**：= 原版 `SettingsMenu.Close()` —— **先关窗、再看脏位**：
        /// 脏位在 ⇒ `QualitySettingsManager.ApplyGraphicsQuality()`（那一跳里就有 `ChangeResolution()`，
        /// 也就是把玩家那颗「Use super sampling」真正写进 URP `renderScale` 的那一刻）。
        /// <para>逐句判据 = `SettingsMenu__Close.c:16-23`：`PlayerDataManager.SavePlayerData()` →
        /// `GameWindowWithTabs.Close()` → `if (this+0xc0 != 0) { QualitySettingsManager.ApplyGraphicsQuality(); this+0xc0 = 0; }`
        /// —— **没有脏位就什么都不做**（那条 if 是唯一的分支）。</para>
        /// <para>⚠️ 对照原版少做的一件事：`SavePlayerData()` 我们这儿没有对应物 —— 我们的值在 `Set` 那一刻
        /// 就落 `PlayerPrefs` 了（见 `SuperSampling` 类注释 ①），所以这里只剩「应用」那半。</para></summary>
        public override void Close()
        {
            // 🆕 **2026-10-31（B109_E1）= 原版 `SettingsMenu__Close.c` 的【第一句】**（无条件、在 `GameWindowWithTabs.Close` 之前）：
            //   `PlayerDataManager.SavePlayerData()` —— 「垂直同步 / 帧率上限跨会话保留」全靠它：写 `PlayerDataManager.cs:10241-10242`
            //   （`localPlayerData.vsync/FPSLimit = GameStaticData.vsync/FPSLimit`）· 读回 `:10397-10398`。门关着（`SaveCenter.StoreOn`）不出声。
            if (SaveCenter.StoreOn && !LocalPlayerDataStore.SavePlayerData())
                Debug.LogWarning("[Settings] 关窗存总档失败（原版 `SettingsMenu.Close` 第一句）：" + LocalPlayerDataStore.LastError);
            // 🆕 A862：关窗时先把列表收掉（原版 `SettingsMenu__OnDestroy` 那条会连下拉一起清；
            //   我们的列表挂在窗根下 ⇒ 根一销毁就没了，但**光收不显式关**会留下一个活着的 `Blocker`
            //   命中区（队列 3140）挡住下一扇窗 —— 那是静默故障）。⛔ 别删这两句。
            HideLangList();
            // 🆕 2026-10-17（T17）：三颗通用下拉也要显式收 —— 与上面 `HideLangList` 同一条理由
            //   （`Blocker` 挂在窗根下、队列 3140 ⇒ 不收掉会挡住下一扇窗）。
            HideAllDropdowns();
            // 🆕 A1175：登录弹窗同理（它挂在账号页子树里 ⇒ 子树随根一起销毁，但**先显式收掉**这一条
            //   与 `HideLangList` 同一形状：显式收 = 意图清楚 + 将来若把它挪到窗根下也不会留下浮层）。
            HideLoginWindow();
            base.Close();
            SuperSampling.ApplyIfDirty();
            // 🆕 **2026-10-29（W2）**：= 原版 `SettingsMenu__Close.c:16-23` 的**第二段** ——
            //   `if (ApplyGraphicsChangesOnClose) { QualitySettingsManager.ApplyGraphicsQuality(); … = 0; }`
            //   （画质**下拉**改过值才走；与上面超采样那条脏位是两个不同的位，见 `ApplyGraphicsChangesOnClose` 的 doc）。
            ApplyGraphicsQualityOnClose();
        }

        /// <summary>🆕 **A862（2026-10-17）**：`ESC` 先关**语言下拉列表**、再轮到关窗。
        /// <para>判据 = 原版 `TMP_Dropdown.OnCancel(BaseEventData) → Hide()`（本机 ugui 源码
        /// `Runtime/TMP/TMP_Dropdown.cs:763-766`，那段 doc 写着「Called by a BaseInputModule when a Cancel
        /// event occurs」），而它在 UGUI 里**先于**窗自己的 `closeOnESC` 吃到那颗 `Cancel`
        /// （`ExecuteEvents` 按「当前选中对象 → 父链」派发，下拉是 `ICancelHandler` ⇒ 事件被它消费掉）。</para>
        /// <para>本工程**没有 UGUI EventSystem** ⇒ 等价物 = 在窗自己的 `ESCPressed()` 里**抢在 `base` 之前**
        /// 判一次（`PointerLayer.KeyCancel` 的第 ③ 跳调的就是这里）。返回 `true` = 「这一下被用掉了」，
        /// 于是 `PointerLayer` 不会再往下走关窗那条路（那个 bool 是本工程加的，见 `WindowsManager.ESCPressed`）。</para>
        /// ⚠️ **列表没开时不改变任何既有行为**（直接转发 `base`）。</summary>
        public override bool ESCPressed()
        {
            // 🆕 **2026-10-19（A1175）**：登录弹窗在最上面 ⇒ **`ESC` 先关它**（原版那颗 MB 的
            //   `closeOnESC = 1`）。判据/形状与下面那条 `HideLangList` 逐字同族（谁在最上面谁先吃这一下）。
            if (LoginWindowOpen)
            {
                HideLoginWindow();
                Debug.Log("[Settings] ESC：**先关登录弹窗**（原版 `BasicLoginWithEmailWindow.closeOnESC = 1`）—— 窗不关");
                return true;
            }
            // 🆕 2026-10-17（T17）：三颗通用下拉同理 —— **列表开着时 `ESC` 只收列表、不关窗**
            //   （原版 `TMP_Dropdown.OnCancel → Hide()`）。同一时刻最多一颗开着（`ShowDropdown` 先收别的）。
            if (AnyDropdownOpen)
            {
                HideAllDropdowns();
                Debug.Log("[Settings] ESC：**先收下拉列表**（原版 `TMP_Dropdown.OnCancel → Hide()`）—— 窗不关");
                return true;
            }
            if (LangListOpen)
            {
                HideLangList();
                Debug.Log("[Settings] ESC：**先收语言下拉列表**（原版 `TMP_Dropdown.OnCancel → Hide()`）—— 窗不关");
                return true;
            }
            return base.ESCPressed();
        }

        // ============================================================ 建

        void Build()
        {
            var root = transform;
            // ⚠️ **根节点保持 scale 1** —— 原版那个 0.9 由 `Screen()` 烘进坐标（见 `Screen` 的注释）
            for (int i = root.childCount - 1; i >= 0; i--) RewardsWindow.DestroySafe(root.GetChild(i).gameObject);
            _tabBgs.Clear(); _tabWbs.Clear(); _pages.Clear(); MissingArt.Clear();
            // ⚠️ **这三个也要清**：`Build()` 每次开窗都跑（`Open()` 第一句），不清就会攒下**上一棵树里
            //    已经销毁的** quad / label 引用 ⇒ `RefreshTexts` 去碰它们（假 null 守卫挡住了不会炸，
            //    但那一批字就**永远不再更新**了 ⇒ 静默）。
            _tabLabels.Clear(); _genLabels.Clear(); _genCheckLabels.Clear(); _genChecks.Clear(); _langCap = null;
            // 🆕 2026-10-18（换语言刷新链）：`_onLabels` 存的是**闭包**（里面抓着 `Label` / `MenuInputField`）
            //   ⇒ 同上，不清就会指着上一棵树里已销毁的件（`Label` 那条口里虽有守卫，但整条链会白走一遍）。
            _onLabels.Clear();
            // 🆕 2026-10-18（设置窗未接的标签）：图像页那条短链同理（它存的是**闭包**，抓着 `Label`）。
            // ⚠️ 就算不在这儿清、`RebuildGfxRows()` 开头也会清一次 —— 这一句是**防「这次没跑到那一步」**的那一档
            //   （同上面那行 `_tabLabels.Clear()` 一族的理由：不清就指着上一棵树里已销毁的件，整条链白走一遍）。
            _gfxRowLabels.Clear();
            SmallScreenRequestedForTest.Clear();   // B106_W15：小屏字号接线读口（每次建树重记一份）
            // 🆕 2026-10-18（联机页 `_flash` 现算工厂）：那条工厂抓的是**这一棵树里的** `MenuInputField`
            //   （主机 Save 那一条）⇒ 与 `_onLabels` 同一个理由：不清就指着上一棵树里已销毁的件。
            //   ⚠️ `_flashStore` **不清** —— 原来那个 `string` 字段跨 `Build()` 也不清（开窗后状态行上
            //   还挂着上一次那条结果），那是**既有行为**，⛔ 别在本笔顺手改。
            _flashGet = null;
            // 🆕 A862：列表这一族也要清（`_langList` / `_langBlocker` 是 `Build()` 里新挂的子树，
            //   上一棵树的引用会变假 null）；⚠️ `PointerLayer` 那几件不在本窗（列表不注册滚动区，见 `LstHandleH`）。
            _langRows.Clear(); _langList = null; _langBlocker = null; _langBlockerHit = null; _langTemplate = null;
            // 🆕 2026-10-17（T17）通用下拉同理（画质 / 窗口模式 / 手牌文本）——
            //   它们的 `Template` / `Dropdown List` / `Blocker` 都是**这一棵树里的**件。
            _dds.Clear(); _ddBlocker = null; _ddBlockerHit = null;
            _ddQuality = null; _ddWindowMode = null; _ddTextInHand = null;
            _winCap = null; _tihCap = null; _winModeUiIndex = -1; _winModePendingGetter = null;   // 会话450 BUG-4：新树重新跟实时窗口模式
            // 🆕 **2026-10-19（A1175）账号页 / 登录弹窗那一族也要清**：它们全是**这一棵树里的**件
            //   （弹窗子树、四颗输入框、两颗错误行 `Label`）⇒ 与 `_langList` 同一条理由
            //   （不清 = 指着上一棵树里已销毁的件 ⇒ 假 null，守卫挡住不炸但那一格**永远不再更新**）。
            _loginWindow = null; _loginCloseIcon = null; _lwErrorBox = null; _lwCog = null; _cogAngle = 0f;
            _lwLoading = null; _lwLoginBtnWb = null; _lwWaiting = false; _loginWaitTimer = 0f;   // B106_W15
            _acEmail = null; _acPwd = null; _lwEmail = null; _lwPwd = null;
            _acError = null; _lwError = null; _acPid = null;
            _acRegisterBtn = null; _acULoginBtn = null; _acResetBtn = null; _acForgotBtn = null;
            _acNewsBtn = null; _acSwitchBtn = null; _acLogoutBtn = null; _acDeleteBtn = null;

            // 1) 压暗整屏（`Menu Dark Background`：无 sprite 的纯色块）
            Node(root, "Menu Dark Background", 960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f,
                 960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
            Solid(root, "Menu Dark Background", 960f, 540f, ShadeW, ShadeH, ShadeColor, QShade);
            // 🔴 **2026-10-05（A81）**：压暗层的**点击区**（「点窗外关窗」）—— **原来零 `ShadeHit(`**
            //   （`本文件` 只建了 4574.60×2572.36 的那层压暗底，点了什么也不发生）。
            //   判据：原版是压在 `Menu Dark Background` **自身节点**上的 `BackgroundCloseButton`，
            //   由窗口类自己挂/摘 —— `SettingsMenu__Awake.c` 的**同一段**给 `param_1[0x14]`
            //   （关窗钮的 `Button.m_OnClick`，`+0x100`）与 `param_1[0x15]`（`BackgroundCloseButton.onClick`，
            //   `+0x28`）**挂的是同一个处理函数**（虚表 `*(*param_1+0x1c0)`）；`SettingsMenu__OnDestroy.c`
            //   把背景那条摘掉。⇒ 动作照抄本窗那颗关窗钮（`本文件` 的 `Close()`），两颗行为**必须一致**。
            //   档 = **压暗层自己那一档 `QShade`(3130)**，**严格低于**本窗内容命中区档 `QOverlay`(3135)
            //   （本窗全部内容命中区 —— 关窗钮 / 页签 / 画质下拉 / 三颗开关 / 校准钮 / 联机页各钮 /
            //   两个输入框 —— 都在 `QOverlay`）。
            //   ⚠️ **矩形与上面那层逐值相同**（同样过 `Screen()`：本窗根 scale 恒 1、那个 0.9 是烘进坐标的，
            //   见 `Screen` 的注释）—— 别拿未缩放的 `ShadeW/ShadeH` 直接建，那会比可见的压暗底大一圈。
            //   出处 → `资料/待办判据_阶段二与联机.md` §A81 · 公共件规矩 → `MenuDraw.ShadeHit` 的注释。
            {
                var sr = Screen(960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f,
                                960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
                MenuDraw.ShadeHit(root, sr, QShade, QOverlay, () => Close(), "BackgroundHit");
            }

            // 2) 弹窗本体 🔴 2026-10-27（B1UI）补 `m_PixelsPerUnitMultiplier = 0.75`（`menu_dump` 现读）⇒ 端帽 169/0.75 = 225.33 而非 169；改前按 1.0 画（角块小一圈，**并排比才看得出**）
            var area = Node(root, "Menu Area", PopL, PopT, PopR, PopB);
            NineOut(area, "Generic Popup Background", PopL, PopT, PopR, PopB, ArtPopup, PopupTexW, PopupTexH, PopupBorder,
                    new Vector4(PopupBorder.x / 0.75f, PopupBorder.y / 0.75f, PopupBorder.z / 0.75f, PopupBorder.w / 0.75f), QPanel);
            // 🆕 **2026-10-06（A94）：弹窗面板底图吸收点击**。判据 = 原版 prefab
            //   `Main Menu Settings Window > Menu Area > Generic Popup Background` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读），原版 rect = 391.3,164.8→1538.2,923.6。
            //   🔴 **必须过 `Screen()`**：本窗根 scale 恒 1、原版那个 0.9 是**烘进坐标**的
            //   （见 `Screen` 的注释）⇒ `PopL..PopB` 是**未缩放**值，直接传会与画出来的面板差 11%。
            MenuDraw.Absorb(root, "AbsorbHit", Screen(PopL, PopT, PopR, PopB), QShade, QOverlay);
            Node(area, "Mask", MaskL, MaskT, MaskR, MaskB);
            Tiled(area, "Background fill", FillL, FillT, FillR, FillB, ArtFill, FillTilePx, QFill);
            // ⚠️ **`Separators` 不在这里建**（**2026-10-20 · `A1204`**）—— 原版它在 **`Tab Buttons` 底下**
            //   （`Menu Area > Mask Tabs buttons > Tab Buttons > Separators`，逐颗实读 RT `3818736410477690790`：
            //   `m_Father = -453959494957105242`（= `Tab Buttons`），带 `LayoutElement.m_IgnoreLayout = 1`）
            //   ⇒ 它**落在页签那层遮罩里**、会被裁。搬到 `BuildTabs` 里建（父 = `Tab Buttons`）。

            // 3) 关闭钮（圆底 + 图标；**图标是钮的子节点** —— 原版就是这么套的）
            // 🔴🔴 **2026-10-18（A1149 第一半）圆底盘【挂点】归真**（本件 = 第九会话 P7）：
            //   改前圆底盘画在一颗**自造子件 `bg`** 上、而 `Generic Close Button` 是颗**裸节点**；
            //   原版那颗 `Image` **就长在根节点自己身上**（无独立子件名、无 `bg` 这一层）。
            //   判据（逐字段直读）= `python -I d:/tmp/wf_b4probe/pa.py bundle_menus_assets_all
            //   "Main Menu Settings Window" 12`：根 `Menu Area/Generic Close Button` **自己带 `Image`**：
            //   `UI_Button_Round_background` · `m_Type=0`(Simple) · **`m_PreserveAspect=1`** ·
            //   `m_PixelsPerUnitMultiplier=1.0` · `m_RaycastTarget=0`；它下面**唯一**的子件 = `Icon`（50.73×49.05）。
            //   ⚠️ 该 prefab 根 `m_LocalScale = 0.9`，`pa.py` 印的是**已缩放**的 `67.50×67.50`
            //   ⇒ **设计 px = 75×75**（= 我们那对 `CloseL..CloseB` 常量）。贴图 `m_Rect` = **237×237 正方**
            //   ⇒ 实绘 **75×75**（框本身即正方）。
            //   ⇒ 照兄弟窗先例 `Shell/InboxWindow.cs` 的形状（`Rect` 画在根节点上、
            //   图取不到才退回 `Node`）。矩形与 `keepAspect` **改前就是对的**。
            var closeBgQ = Rect(area, "Generic Close Button", CloseL, CloseT, CloseR, CloseB, ArtCloseBg, QContent);   // ⛔ 只画，**不做换图目标**
            var closeN = closeBgQ != null
                ? closeBgQ.transform
                : Node(area, "Generic Close Button", CloseL, CloseT, CloseR, CloseB);
            var closeIconQ = Rect(closeN, "Icon", CloseIconL, CloseIconT, CloseIconR, CloseIconB, ArtCloseIcon, QOverlay);
            // 🆕 **2026-10-18（A1058 · 第六会话批 2）**：换图那一层 = **子件 `Icon`**
            //   （`closeIconQ`，画的是 `ArtCloseIcon` = `40k_bt_close`），⛔ **不是圆底盘 `closeBgQ`**。
            //   判据（原版 prefab 亲读）=
            //   `python -I d:/tmp/wf_hit/rcunion.py bundle_menus_assets_all "Main Menu Settings Window" --depth 8`：
            //   根 `Menu Area/Generic Close Button` 那颗 `EverguildButton` 的
            //   **`m_TargetGraphic` = pid8542793629372546982**；解该 pid
            //   （`python -I d:/tmp/wf_hit/tgt.py bundle_menus_assets_all 8542793629372546982`，读 `MonoBehaviour_8542793629372546982.json`）
            //   ⇒ **所属 GO 名 = `Icon`**、贴图 pid `6553861554683527146` → `40k_bt_close`；
            //   同一颗 `EverguildButton`（`MonoBehaviour_-6660940743103250522.json`）的
            //   `m_SpriteState` = `m_HighlightedSprite 40k_bt_close_hover` · `m_PressedSprite 40k_bt_close_pressed`；
            //   根自己那颗 `UI_Button_Round_background` 带 **`m_RaycastTarget=0`**。
            //   ⚠️ **2026-10-18 更正（铁律 5）**：原注释写「原版这一颗 `trans=2`、`m_TargetGraphic` **就是它自己**，
            //   悬停把 `UI_Button_Round_background` 换成 `40k_bt_close_hover`」—— **那句是错的**
            //   （错因 = 只读 `m_Transition`、没读 `m_TargetGraphic`；换图与被换的是**两个不同层**）。
            //   ⚠️ `art` 传**常态图名** ⇒ 按下图由 `PressedNames` 推出 = `40k_bt_close_pressed`（与上面那格逐字相同）。
            // 🆕 **2026-10-18（A1053 · 第六会话批 2）**：**命中区**归真值 —— 原版根那颗
            //   `UI_Button_Round_background` 带 **`m_RaycastTarget = 0`**（不吃射线），吃射线的只有
            //   子件 `Icon`（`40k_bt_close`，局部 56.37×54.50）按自己的 `m_RaycastPadding (-20)⁴` 外扩
            //   = **96.37 × 94.50**（**设计 px** —— 未过 `Screen()`；屏上 ×0.9 = **86.73 × 85.04**，
            //   算法与出处见 `ClosePad` 那条 doc 上的 `A1122` 那一格）；改前传根矩形（75×75）⇒ 每边小 10.7 / 9.8。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "Main Menu Settings Window"
            //   --depth 8 --substr "Generic Close Button"` —— ⚠️ 该脚本量的是**屏幕坐标**档
            //   （实读 `86.73 x 85.05` + 「父链缩放 =(0.900000,0.900000)」）⇒ 我们这 `96.37 × 94.50`
            //   是照它 **÷0.9 折回【设计帧】**的值（所以别把两个数当同一档去比）。
            var closeHitR = MenuDraw.PaddedRect(new PxRect(CloseIconL, CloseIconT, CloseIconR, CloseIconB), ClosePad);
            Hit(closeN, "Hit", closeHitR.x1, closeHitR.y1, closeHitR.x2, closeHitR.y2, QOverlay, () =>
            {
                Debug.Log("[Settings] 关闭钮");
                Close();
            }, closeIconQ, ArtCloseIcon, "40k_bt_close_hover", clickCue: WindowSounds.DefaultCloseCue);

            // 4) 左栏五个页签 + 六页内容
            //    🔴 **顺序 = `SettingsTab` 的序号**（`OpenTab` 按序号切 `activeSelf`）——
            //    **原版五页全建**（`General / Media / Account / Graphics / Support`，逐位照原版）。
            //    ⚠️ **页码 6 ≠ 键数 5**：`Online` 那一页**不在栏里**（`A1186` 裁定 ①），入口在
            //    `General` 页那颗钮上（裁定 ②）。逐条出处 → `SettingsTab` 的 doc。
            BuildTabs(area);
            _pages.Add(BuildGeneralPage(area));      // 0 General
            _pages.Add(BuildAudioPage(area));        // 1 Audio（= 原版 `Media`）
            _pages.Add(BuildAccountPage(area));      // 2 Account（A1175）
            _pages.Add(BuildGraphicsPage(area));     // 3 Graphics
            _pages.Add(BuildSupportPage(area));      // 4 Support（🆕 A1183 = 原版第 5 格）
        }

        void BuildTabs(Transform area)
        {
            // ============================================================================================
            // 🔴🔴 **2026-10-20 · `A1204`：补上原版 `Tab Buttons` 的**父级那层遮罩**（`Mask Tabs buttons`）。**
            // 改前我们**整颗没有** —— `Tab Buttons` 直接挂在 `Menu Area` 下 ⇒ **页签那一列没有裁切**。
            // ============================================================================================
            // 原版结构（逐颗实读 `d:/2/新解包资源/assets_full/bundle_menus_assets_all`）：
            //   `Main Menu Settings Window > Menu Area > Mask Tabs buttons > Tab Buttons`
            //   · GO `Mask Tabs buttons`（pid `3867140593184898982`）四个组件 =
            //     `RectTransform(-423328652650053722)` · `MonoBehaviour_6350646976119472038`(**`Mask`**) ·
            //     `MonoBehaviour_-4091509089969340506`(**`Image`**) · `CanvasRenderer`；
            //   · `Mask` 那颗：`m_Script.m_PathID = -3041394055549590798`
            //     → `bundle_Waprforge_monoscripts/MonoScript/MonoScript_-3041394055549590798.json` 的
            //     `m_ClassName = **Mask**`（`UnityEngine.UI`）· `m_ShowMaskGraphic = **0**`（**只写模板、
            //     自己不画**）；
            //   · `Image` 那颗：`m_Sprite` = **`40k_popup`** · `m_Type = 1`(Sliced) ·
            //     `m_PixelsPerUnitMultiplier = 0.7599999904632568` · `m_Color = (1,1,1,1)` ——
            //     **被 `m_ShowMaskGraphic = 0` 关掉**（`Mask.GetModifiedMaterial` 给 `ColorWriteMask = 0`）
            //     ⇒ 我们**不画它**（⛔ 别顺手补一张 `40k_popup`，那会多出一圈边框）；
            //   · 它的 RT：`m_AnchorMin (0,0)` · `m_AnchorMax (1,1)` · `m_Pivot (0.5,0.5)` ·
            //     `m_AnchoredPosition (0.139892578125, 0.178985595703125)` ·
            //     `m_SizeDelta (**−20.023799896240234**, **−19.2450008392334**)`（= 父 `Menu Area` 四边各内缩
            //     10.0119 / 9.6225 设计 px）· `m_Children[0] = -453959494957105242`（= `Tab Buttons` 的 RT）。
            //   ⇒ **算出来的裁剪矩形（设计 px）= `[338.2545,132.5485] – [1592.6241,956.3875]`**
            //     （1254.3696 × 823.839；算式与逐字段出处 → `TabsMaskL/TabsMaskT/TabsMaskR/TabsMaskB` 那条 doc）。
            //     🔴 **⛔ 别拿 `MaskL/MaskR` 代进来** —— 那是**另一颗**（`Generic Popup Background/Mask`）的矩形，
            //     左沿差 **0.2455**（338.50 vs 338.2545）；两颗的 `m_SizeDelta.x` / `m_AnchoredPosition.x`
            //     本来就不一样（−20.0238 / 0.139893 vs −20.268 / 0.262024）。
            //     🔴 **⛔ 别拿 `MaskL/MaskT/MaskR/MaskB` 代进来** —— 那四个常量属于**另一颗**节点
            //     （`Generic Popup Background > Mask`），见 `TabsMaskL` 那条 doc。
            //
            // 🔴 **更正（铁律 5）：`资料/普查产出_第十会话/P10_Online改入口.md` §5·3 把它记成 `RectMask2D` —— 记错了。**
            //   实读是 **`UnityEngine.UI.Mask`**（判据 = 上面那颗 `m_Script` 解出的 `m_ClassName`）。
            //   ⚠️ **两者在我们这份模型里等价，所以不影响结论**：
            //     ① 可见形状 —— `Mask` 靠**它那颗 `Image` 画的几何**写模板；那张 `40k_popup` 实测**近乎全不透明**
            //        （判据 = `d:/2/Warpforge_tools/data/ui_extract/menus_assets_all_sprites/Sprite/40k_popup.png`，
            //         359×336 里 alpha=0 的只有最外 1–2 px，占 2346/120624 ≈ 1.9%；中行/中列的 alpha 全程 245）
            //        ⇒ `Mask` 的可见形状 ≈ **它自己的 rect**，与 `RectMask2D` 同一档；
            //     ② 射线那一面 —— 两颗组件都是「矩形包含」（`Mask.IsRaycastLocationValid` =
            //        `RectTransformUtility.RectangleContainsScreenPoint(rectTransform, sp, eventCamera)`，
            //        本地 uGUI 源码 `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Mask.cs`）
            //        ⇒ 落到本仓那份 `ViewportClip` 上逐位相同。
            //   ⚠️ **顺带**：`Generic Popup Background` 底下**还有一颗同名 `Mask`**（RT `-7710459438390476890`，
            //   `Mask` + `Image`，矩形 `[338.50,132.55]–[1592.62,956.39]`，`Background fill` 是它的子件）——
            //   **那是另一颗节点**，本文件用 `Build()` 里那句 `Node(area, "Mask", MaskL, …)` 表示（那
            //   一句把它**压平**成了 `Menu Area` 的孩子、`Background fill` 也抬成了兄弟）。
            //   ⇒ ⛔ **别把这一句删掉去「合并」两颗** —— 它们**矩形不相等**（左沿差 0.2455）、父子关系也不同。
            //
            // 🔴 **落法为什么不是新造一套**：本仓**已经在用**视口裁切（`Shell/ViewportClip.cs`，= 原版
            //   `RectMask2D` 的等效物，生产侧 54 处 / 21 个文件）⇒ 这里照同族形状挂一颗节点即可，
            //   参数取原版实读的**全 0**（`Mask` 没有 `m_Padding` / `m_Softness`；硬边）。
            //   🔴 **裁切状态长在【节点】上**（`ViewportClip.Hang` ⇒ `SetBaseRect(r)`），
            //   而 `MenuDraw.Rect/Nine/Tiled/Text/Hit` 走 `ViewportClip.Resolve` **沿父链找最近的**那一颗
            //   ⇒ **把 `Tab Buttons` 挂进来**，它整棵子树（五个键 + `Separators`）就都被裁了，
            //   一个绘制调用点都不用改。
            //   ⚠️ **框的帧**：`Hang` 收的是 `Screen(...)`（= 本窗那套「0.9 烘进坐标」的屏幕 px）——
            //   与 `MenuDraw.Local(parent, r)` / `MenuDraw.Rect(…)` 收到的是**同一档**（A811 的硬约束：
            //   框的中心必须与被比矩形同帧）。算出 **`[400.429,173.294] – [1529.362,914.749]`**
            //   = 原版 prefab 实读的屏幕矩形 **`[400.4,173.3] – [1529.4,914.7]`**（`menu_dump --rt -423328652650053722`
            //   读数）✓ —— ⚠️ 这里**再不要用 `MaskL` 那一组**：那样算出的左沿是 **400.65**、与原版差 **0.25**
            //   （那 0.25 正是两颗 `Mask` 的左沿之差，见 `TabsMaskL` 的 doc）。
            var tabsMask = ViewportClip.Hang(area, "Mask Tabs buttons",
                                             Screen(TabsMaskL, TabsMaskT, TabsMaskR, TabsMaskB),
                                             Vector4.zero, Vector2Int.zero).transform;
            // ⚠️ 这一句**不改任何矩形**：`MenuDraw.Local(parent, r)` 写的是
            //   `RectCenter(r) − PosInDesignSpace(parent)` ⇒ 子件的落点**只由传进去的 `PxRect` 决定**、
            //   与父节点的实时位置无关（判据 → `Shell/ViewportClip.cs` 文件头「A811 根治」那一节）。
            //   ⇒ 换父级之后 `Tab Buttons` 仍在 `[328.10,123.10] – [506.52,966.19]`（逐位不变）。
            var bar = Node(tabsMask, "Tab Buttons", BarL, BarT, BarR, BarB);
            // 原版 `Separators` 就在 `Tab Buttons` 底下（`m_IgnoreLayout = 1` ⇒ VLG 不管它、停在 RT 自己的矩形上）
            // ⇒ **它也被那层遮罩裁**：矩形 `[505.07,103.11] – [507.97,986.19]` 撞上遮罩框
            //   ⇒ **上端被切 29.44 / 下端被切 29.80 设计 px**（屏上 ×0.9 = 26.50 / 26.82）——
            //   改前我们画满了 883.08 高，改后是 **823.84**。
            //   ⚠️ **既有断言会因此变红**（`Editor/SettingsScene.cs` 的 `BarSepT` 那条 `CheckRectS(…, BarSepT/BarSepB)`，
            //   它的期望值还是**未裁**的那一对）—— 那一条要由**断言宿主那一波**改成裁切后的值，
            //   本件只把「该改成什么」写进报告（`Editor/` 不在本件白名单）。
            // 🔴 **2026-10-17（A1252）画法改成原版的 `Sliced`** —— 原来走 `Rect(...)`（= `Image.Type = Simple`、
            //   整张拉伸）⇒ 上下各 **63 贴图 px** 的淡出端帽被摊成整条 883 高（端帽被拉成中段）。
            //   判据（逐字段实读）：
            //     · `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_159295325986979750.json`：
            //       `m_Type = 1`(Sliced) · `m_PixelsPerUnitMultiplier = 1.0` · `m_FillCenter = 1`；
            //     · `sharedassets0/Sprite/40k_Separator Fade Sides Vertical.json`：
            //       `m_Border = (0,63,0,63)` · `m_Rect = 4×128`（本仓 `Resources/Art/ui_menu/…Vertical.png` 实测 4×128）。
            //   `ppuMul = 1` ⇒ **不用 `NineOut`**（那个口只服务 ppuMul ≠ 1 的两张 FPS 轨道图）。
            //   ⚠️ **矩形一个字不动**（`BarSep*` 不变）：`Editor/SettingsScene.cs` 的 `BarSep` 那条断言只断矩形。
            Nine(bar, "Separators", BarSepL, BarSepT, BarSepR, BarSepB, ArtSep,
                 4f, 128f, new Vector4(0f, 63f, 0f, 63f), QPanel, null);

            // **五个键** = **原版那一列的形状，逐位不变**（`A1186` 裁定 ①；原版五页全建 + `Online` **不进栏**）
            // 🔴 **`Label` 有两个身份，别混**：① `Node(...)` 的**节点名**（= 自检 `FindChild` / `Click` 用的
            //    稳定英文标识，⛔ 不随语言变）② 画在键上那行字的**文案**（走 `Key`，语言一换就变）。
            //    2026-10-17 之前两者是同一个字符串（只有 `Graphics/Audio/Online` 三页、不翻译）；
            //    General 页是**第一个要翻译的** ⇒ 拆开。
            // 🆕 **2026-10-18（波 1b · `A1046(d)`/`A1062`）**：`Graphics/Audio/Online` 三页的 `Key` 也接上了
            //    （原来三条都是 `(string)null`）⇒ **页签现在全走词条、没有一页照 `Label` 原样画**。
            //    ⚠️ `Audio` 那条的键是 `Settings/Media/Title` ⇒ **英文档由 `Audio` 变 `Media`**（波 0b3 已裁、**有意**）。
            //    ⚠️ `Label`（节点名）**一个字没动**：`Graphics` / `Audio` / `Online` 照旧（自检 `FindChild` 靠它）。
            // 🆕 **2026-10-19（A1175）**：`Account` 插在第 3 格（原版序），`Graphics` 顺延到第 4 ——
            //    ⛔ **`specs` 的次序必须与 `SettingsTab` 的序号逐个对上**（`OpenTab` 按序号切页）。
            // 🆕 **2026-10-19（A1183 → `A1186` 裁定 ①）**：`Support` 插在第 5 格（**原版它就是第 5 个**），
            //    **`Online` 从栏里撤掉**（`A1183` 那一笔曾把它顺延到第 6 格 —— 那条口径被裁定撤掉了，铁律 5）。
            //    ⇒ 这五条 `specs` = **原版那 5 个键，逐位不变**；键数回到 5 ⇒ `TabTop` 回到原版真值档
            //    （首键顶 **139.09624**，不是 6 键档的 55.794 —— 见 `TabAlignY` 那条 doc）。
            //    ⚠️ `Support` 的图标 = **`40K_settings_button_support`**（原版那个键的 `Icon.m_Sprite`
            //    PathID `5210374657225443124` 解出来的名字，逐颗实读）。⛔ **`Online` 我们不画图标**
            //    （裁定 ②：那一族 5 张全被原版 5 个键各占一张，见 `ArtTabIconSupport` 那条 doc）。
            var specs = new[]
            {
                new { Tab = SettingsTab.General,  Label = "General",  Key = lkGenTitle,   Icon = ArtTabIconGeneral },              // 原版页签图标有单独一张 general
                new { Tab = SettingsTab.Audio,    Label = "Audio",    Key = lkMediaTitle, Icon = "40K_settings_button_quality" },   // 原版 Media 页用的就是 quality 那张
                new { Tab = SettingsTab.Account,  Label = "Account",  Key = lkAcTitle,    Icon = ArtTabIconAccount },              // A1175：原版 `…_account`，词条 `Settings/Account/Title`
                new { Tab = SettingsTab.Graphics, Label = "Graphics", Key = lkGfxTitle,   Icon = "40K_settings_button_graphics" },
                new { Tab = SettingsTab.Support,  Label = "Support",  Key = lkSupTitle,   Icon = ArtTabIconSupport },              // 🆕 A1183：原版 `…_support`（原版第 5 个键就是它）
            };
            for (int i = 0; i < specs.Length; i++)
            {
                // 🔴 **2026-10-17（A863）**：键的矩形换成**原版那一条算式**（`TabTop` / `TabL` / `TabW`）——
                //   旧写法 `BarT + BarPadTop + i * TabBtnH`（padTop 30 · spacing 0 · 满栏宽）三项全偏：
                //   起排位置、键顶步进、键宽各一处（逐条出处见文件头与那几个常量）。
                //   ⚠️ `TabTop` 要**实际键数**（余量按 n 分摊）⇒ 传 `specs.Length`，⛔ 别写死 5。
                float t = TabTop(i, specs.Length), b = t + TabBtnH;
                var page = Node(bar, specs[i].Label, TabL, t, BarR, b);
                // 会话439：原版 button_bg.Image.m_Color 固定亮绿 tint（选中/未选同一常量；换的是灰度图本身）。旧码漏传⇒白⇒灰白块。
                var bg = Rect(page, "button_bg", TabL, t, BarR, b, ArtTabBg, QContent, TabBgTint);
                _tabBgs.Add(bg);
                // 图标 / 文字**居中于【键】那一格**（⛔ 不是居中于整条栏）—— 原版实读：
                // `Icon` 设计 353.33…494.67 · `Label` 设计 346.56…501.56，两者的中心都是 **424.06**
                // = 键那一格的中心（`(341.52 + 506.52) / 2`）。旧写法居中的是 `(BarL + BarR) / 2 = 417.31`
                // ⇒ 比原版**偏左 6.75**（正是键比栏窄的那 13.42 的一半）。
                // 纵向偏移（相对**键顶**）原版实读：`Icon` **+12.78**、`Label` **+106.0**（底 +145.89）；
                // 我们沿用 13 / 106 / 146（差 ≤0.22，且在 `TabTop` 换算式之后仍然对得上）。
                // 🔴 **2026-09-27 补 `keepAspect`（PA 普查抓的）**：原版 `Menu Area > Mask Tabs buttons >
                //   Tab Buttons > {General/Media/Account/Graphics/Support} > Icon` 全是 **PA=1 + Simple**，
                //   贴图 `40K_settings_button_*` **122×104** 塞进 141.41×106.82 ⇒ 原版实绘 **125.3×106.82**，
                //   我们 141 宽 ⇒ **宽 13%**。（⚠️ 那 6 个同尺寸候选的 pid 取不到，分不出哪一份，但尺寸一致。）
                float cm = (TabL + BarR) * 0.5f;
                Rect(page, "Icon", cm - 141f * 0.5f, t + 13f, cm + 141f * 0.5f, t + 120f, specs[i].Icon, QOverlay,
                     TabIconTint, true);   // 会话439：原版 Icon.Image.m_Color=白×α0.8627451
                // 🆕 **2026-10-19（A1181）**：页签的**自适应**接上 —— 原版 `Tab Toggle Title` 五颗逐颗实读
                //   （`bundle_menus_assets_all > Main Menu Settings Window > … > Tab Buttons > */Label/Tab Toggle Title`）：
                //   `fs 35` · `m_fontSizeMin **10**` · `m_fontSizeMax **35**` · `m_fontSizeBase **35**` ·
                //   `m_TextWrappingMode **0**`（`NoWrap`；量具 = `工具/menu_dump.py`，见 `R2_A1126原版autosize真值.md` §3 注⑥）。
                //   ⚠️ 折行档 = 0 ⇒ `wrapPx` 传 **0**（漏斗内部会补本格框宽当自适应框、并在下游还原 `NoWrap`）。
                var lb = Text(page, "Tab Toggle Title",
                              specs[i].Key != null ? Term(specs[i].Key, specs[i].Label) : specs[i].Label,
                              cm - 155f * 0.5f, cm + 155f * 0.5f,
                              t + 106f, t + 146f, 35f, TabTitleTint, QText,
                              null, 0f, 10f, 35f, 35f, 38f, 10f);   // B106_W15：小屏档 38/10（§3·11 页签栏）；会话439 字色改原版 #C4CFAD
                // 🔴 **2026-10-09（第十会话 · `D1` 诊断 · 真缺陷 β）**：这里原来走**裸 `Loc.T(键)`**
                //   ⇒ 缺键时把**键名本身**印上页签（实测：`Account` 那一格印出 `Settings/Account/Title`）。
                //   改走本窗的两步漏斗 `Term(键, 原版英文)`（同页的页标题 `PageTitle(page, AcTerm(...))` 本来就走对了）；
                //   **`En` 一路带进 `Keyed`** ⇒ `RefreshTexts()` 换语言时也走同一支（那一处原来**同病**）。
                if (specs[i].Key != null) _tabLabels.Add(new Keyed(lb, specs[i].Key, specs[i].Label));

                // 🔴 **2026-10-17（A1251）`Support` 键的 `Badge Highlight`** —— 原版有、我们**整块没建**
                //   （改前全文件 `grep -i badge` = 0 命中）。判据（逐字段现读）：
                //     · dump：`Support > Badge Highlight` 屏上 31.50×31.50（设计 35×35，几何见 `BadgeW` 那条 doc）·
                //       `UiBadgeNotification` + `Image` · 图 `40K_notification_number` **65×65** ·
                //       `Simple` + **`preserveAspect`** · 色 `(0.736,0.736,0.736,1)`；
                //       子件 `OneText`（TMP，**空串**）fs **34** · 基准 **36** · `auto[18,34]` · Center/Middle · **折行 1**；
                //     · 显隐：`SettingsMenu__Awake.c:37-58` 只 `UiBadgeNotification.AddNotificationType(...)`
                //       （匿名通知定义，`:40` 建、`:57` 注册）—— **通知内容在服务端**，本地判不了；
                //       原版这一族走的是 `Show()/Hide()` 的 **alpha 补间**（判据 = `MainMenuRuntime.cs` 的 `Show()/Hide()`），
                //       ⛔ **不是 `SetActive`**。
                //   ⇒ 本工程按「**无通知 ⇒ alpha 0**」建（同 `Shell/MainMenuSubmenuWindow.cs`、
                //     `Shell/TopBar.cs` 那两处），并**出声**（红线：不许静默「画了但其实永远不亮」）。
                //   ⚠️ `OneText` 走本窗那个 `Text` 漏斗（字号/上下限一律 × `RootScale` 0.9 ⇒ 屏上 30.6/32.4/16.2/30.6）。
                if (specs[i].Tab == SettingsTab.Support)
                {
                    float bx2 = BarR - BadgeRightGap, bx1 = bx2 - BadgeW;
                    float by1 = t + BadgeTopOff, by2 = by1 + BadgeW;
                    var badge = Rect(page, "Badge Highlight", bx1, by1, bx2, by2, "40K_notification_number",
                                     QBadge, new Color(0.7373f, 0.7373f, 0.7373f, 0f), true);
                    if (badge != null)
                    {
                        // `OneText` 是**画在红点底图上**的计数 ⇒ 必须比 `QBadge` 再高一档
                        // （本窗 `QText` < `QOverlay` < `QBadge`，照 `QText` 挂会被底图盖住）。
                        Text(badge.transform, "OneText", "", bx1, bx2, by1 + 1f, by2 + 1f,
                             34f, Color.white, QBadge + 1, null, bx2 - bx1, 18f, 34f, 36f);
                    }
                    Debug.Log("[Settings] `Support` 键的 `Badge Highlight` 建出来了，但**恒 alpha 0** —— "
                            + "原版由 `UiBadgeNotification` 按**服务端通知**亮（`SettingsMenu__Awake` 只注册类型、"
                            + "本地拿不到通知内容；显隐是 alpha 补间、不是 SetActive）");
                }
                var tab = specs[i].Tab;
                // 🆕 A17：原版页签是 `EverguildToggle`（`onSprite = 40K_settings_button_hover` ·
                // `offSprite = 40K_settings_button`），而 **`m_SpriteState.m_HighlightedSprite` = `…_selected`**（5/5 颗逐颗现读）
                // —— ✅ 已复刻（2026-11-04 · B141 · 5-17）：**显式**传 `hoverArt: ArtTabHover`，不再靠 `WindowButton` 全局表隐式兜底。
                var tabHit = Hit(page, "Hit", TabL, t, BarR, b, QOverlay, () => OpenTab(tab), bg, ArtTabBg,
                                 hoverArt: ArtTabHover, clickCue: WindowSounds.SelectToggleCue, selectedArt: ArtTabBgSel);
                var twb = tabHit != null ? tabHit.GetComponent<WindowButton>() : null;
                if (twb != null && !_tabWbs.Contains(twb)) _tabWbs.Add(twb);
                // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C9）**：原版这五颗页签是 `EverguildToggle` +
                //   **`allowClickWhenAlreadySelected = 0`** ⇒ 再点当前页时**连按钮音一起跳过**。
                if (twb != null)
                {
                    twb.allowClickWhenAlreadySelected = false;
                    twb.isOn = () => Current == tab;
                }
            }
        }

        /// <summary>换页。**只切 `activeSelf`，不重建**（同 `GameWindowWithTabs.ChangeTab` 的口径）。</summary>
        public void OpenTab(SettingsTab t)
        {
            Current = t;
            // 🆕 A862：切页时先把语言下拉收掉（列表挂在 `General Tab` 的 `LanguagesDropdown` 下、而
            //   `Blocker` 挂在**窗根**下 ⇒ 切走那一页的话列表跟着藏了、`Blocker` 却还盖着整屏 = 静默卡死）。
            HideLangList();
            // 🆕 2026-10-17（T17）：三颗通用下拉同一条理由（列表挂在各自页子树里、`Blocker` 却在窗根下
            //   ⇒ 切走那一页时不收就会「列表没了、挡板还盖着整屏」= 静默卡死）。
            HideAllDropdowns();
            // 🆕 **2026-10-19（A1175）**：登录弹窗是**账号页子树里**的一层浮层（队列 3145–3150 ⇒ 盖在整页之上）
            //   —— 与上面那条 `HideLangList` **同一个理由**：切走那一页时它若还亮着，就会盖在**别的页**上面
            //   （原版它是独立的 `GameWindow`、不存在这个问题；我们把它套在页子树里 ⇒ 这一句是必须的）。
            HideLoginWindow();
            for (int i = 0; i < _pages.Count; i++)
                if (_pages[i] != null) _pages[i].gameObject.SetActive(i == (int)t);
            for (int i = 0; i < _tabBgs.Count; i++)
            {
                if (_tabBgs[i] == null) continue;
                // 选中的用 `_selected` 那张（原版 General 默认选中用的其实是 `_hover` —— 两态差得很少，我们用 selected）
                bool on = i == (int)t;
                var onTex = Tex(on ? ArtTabBgSel : ArtTabBg);
                _tabBgs[i].SetTexture(onTex);
                // 🔴 `SetTexture` 会把 `_aspect` 冲成**贴图自己的**比值 ⇒ 必须把「按原版矩形定的」那个比值拉回来
                //（同族先例 `BattleLogPanel:532` · `AlliancesTab:189`；漏了的话**屏幕形状不变、逻辑宽度被改掉**）
                // 🔴 **2026-10-17（A863）**：分子从 `BarR − BarL`（整条栏 178.42）换成 **`BarR − TabL`（键那格 165）**
                //   —— 键比栏窄 13.42，用旧值会把底图按错的宽高比铺（`Rect` 建的就是 165 宽那一格）。
                _tabBgs[i].SetAspect((BarR - TabL) / TabBtnH);
                if (i < _tabWbs.Count && _tabWbs[i] != null) _tabWbs[i].SetNormalTex(onTex);
            }
            // 🆕 A1175：切到账号页时把「层 × 出现条件」那六条摆一遍（登录态可能刚被别处改过 —— 原版的
            //   `AccountTab.Refresh` 也是每次 `OnOpen` 都跑）
            if (t == SettingsTab.Account) RefreshAccount();
            // 🆕 2026-10-17：切页时**兜一道**文案（别处换过语言的话 —— `Loc` 不发事件，见 `RefreshTexts`）。
            // ⚠️ 它**不动**只会被 `Build` 建一次的那几件（`_genLabels` 里存的引用是活的 ⇒ 直接重设文本，不重建节点）。
            RefreshTexts();
            Debug.Log($"[Settings] 切到 `{t}` 页");
        }

        // ============================================================ 页 0：通用（原版 `General Tab`）
        //
        // 判据（逐值出处见上面那组 `Gen*` 常量）：
        //   · 几何 = `python 工具/menu_dump.py bundle_menus_assets_all "General Tab" --depth 4`（原版 prefab 实读）；
        //   · 组件与行为 = 原版 `GeneralTab`（字段 `languageSelector / disableBotsToggle /
        //     disableNotificationsToggle / touchInputToggle / versionText / RedeemCodeButton / ExitButton`）
        //     + `GeneralTab__OnSetup.c` / `_ToggleDisableBots.c` / `_ToggleDisableNotifications.c` /
        //     `_TouchInputToggle.c` / `_RedeemCode.c`（`d:/2/tools/decomp_full/`，逐句实读）；
        //   · 文案 = `Loc.T(...)`，键名照原版 `Localize.mTerm`（见 `Core/Loc.cs` 的表）。
        // 🔴 **本页没建的一件（如实记）**：
        //   `Debug Buttons` 那一排 —— **原版 `SettingsMenu__Awake.c` 里对它 `SetActive(false)`**（调试层，
        //   与图像页那条同一个理由），所以本页也不画。
        //   ✅ **另一件（下拉的 `Template`）2026-10-17（A862）已建** —— 旧记录写的是
        //   「原版是 Unity 内置模板，点开才实例化 ⇒ 本批没建，改成『点一下换下一个』」：
        //   那一句里 **只有「点开才实例化」是对的**；`Template` 是**这颗 prefab 自己的子树**、
        //   组件是**游戏自己的 `DropdownList`**（不是 Unity 内置），判据与逐字段值见下面那组 `Lst*` 常量。

        const string lkGenTitle     = "Settings/General/Title";
        const string lkDisableBots  = "Settings/General/DisableBots";
        const string lkDisableNotif = "Settings/General/DisableNotifications";
        const string lkTouchInput   = "Settings/General/TouchInput";
        const string lkRedeemCode   = "Settings/General/RedeemCode";
        const string lkExitGame     = "MainMenu/Settings/ButtonLabel/Exit_Game";
        const string lkSelectLang   = "MainMenu/Settings/ButtonLabel/SelectLanguage";

        // ---- 🆕 2026-10-18（第四会话 · 双语③ 波 1 · P2）：**弹窗钮 / 退出确认**那三条 ----
        // 出处：`Core/Loc.cs` 的表（`MainMenu/General/OK` = 原版 mTerm 原文，大写 `OK`）。
        // 🔴 **2026-10-18（波 1b · A1026 裁决）退出窗那两条【改指原版键】`Demo/MainMenu/*`** ——
        //   波 1 当时用的是自拟的 `MainMenu/Settings/ExitGame/{Confirm,Ok}`（因为那三条原版键**当时不在表里**）；
        //   波 0b 已把 `Demo/MainMenu/{ExitGame,ExitButton,CancelButton}` **建进表** ⇒ 调度台裁定**改用原版键名**。
        //   判据 = `d:/2/tools/il2cpp_out/stringliteral.json` 里那三条各 1 条（原版 mTerm 原文），
        //   且与 `Shell/MainMenuRuntime.cs` 那段老注释逐字吻合。
        //   ⚠️ **两张表都搜过才叫查过** —— 只搜 `assets_full` 会得出「原版没有」的假结论（波 0 当年就是这么漏的）。
        //   值逐字相同 ⇒ **中文档零变化**（EN 档也逐字相同）。
        // ⚠️ `lkOk` 保持不变：它是**兑换码弹窗**与**「怎么联机」弹窗**那一颗钮（原版 `MainMenu/General/OK`），
        //    **不是**退出确认窗的钮 ⇒ 不属 A1026 那三条。
        const string lkOk           = "MainMenu/General/OK";
        const string lkExitConfirm  = "Demo/MainMenu/ExitGame";
        const string lkExitOk       = "Demo/MainMenu/ExitButton";
        const string lkExitCancel   = "Demo/MainMenu/CancelButton";

        // ---- 🆕 2026-10-18（第四会话 · 双语③ 波 1b · P2b）：**波 0b 已把键补进表** ⇒ 这批全部接上 ----
        // 全部出处 = `Core/Loc.cs` 的「波 0b 补的 111 条」那一节（逐条依据写在 `Loc.cs` 各自那行）。
        // ⛔ 一律**裸 `Loc.T(k)`**，不留 `HasEntry ? … : 原串` 兜底 —— 键已全在表，兜底就是**静默失败**。
        // ⛔ **2026-10-22（W62-D4）删掉 `lkAudioMixerNote`**：那行说明原版没有、连同词条一起删
        //    （判据见 `BuildAudioPage` 里那一段与 `资料/普查产出_1022/W62_缺陷诊断.md` §D4）。
        // （会话441 · B1）原联机页的 `Settings/Online/*` 自拟键常量已随整页撤除；Net/* 基础设施与 Loc 里那族键不动，只与本窗解耦。

        // ---- 🆕 2026-10-18（第四会话 · **设置窗未接的标签**）：音频页三行标签 + 图像页 `Auto zoom` 那行 ----
        // 🔴 **四条键【早就在表里】，代码画的却是字面量**（音频页三行一直印英文、图像页那行印我们写死的
        //    `"Auto zoom"`）⇒ 属「**未接键**」、不是刷新链问题（判据 = `交件_换语言刷新链.md` §④·2/§④·4）。
        // ⚠️ **接上会改中文档的字**（现值是英文 ⇒ 中文档由 `Music`/`Sound effects`/… 变 音乐/音效/语音/自动缩放）——
        //    调度台 2026-10-18 **已放行**，理由：① 中文档现在印的本来就是英文、接上键才是对的（不是「改文案」）
        //    ② **同四条键今天已经在【战斗侧】接上了**（`Battle/SettingsPanel.cs`（W6：原写死的英文
        //    `const string[] SliderNames` 换键）· `CardPresentation/Battle/SettingsPanel.cs`（P4：`Loc.T(AutoZoomTermKey)`））⇒ ⛔ 不接就是
        //    「**同一条键两扇窗两种表现**」（本仓规矩：一条规则只有一处）。
        // 🔴 `AutoZoom` 那条的【中文列】来自 `zh_CN.csv:57`（`Auto Zoom` 大写 Z ⇒ **近邻**）、另两条音量键的中文
        //    是 `Loc.cs` 自己标「自拟」的（真值在远端 I2 表）—— 拿到 I2 之后要先改那两列。
        // ⛔ 一律**裸 `Loc.T(k)`**（键已全在表，`HasEntry ? … : 原串` 那种兜底就是静默失败）。
        const string lkSetMusic        = "MainMenu/Settings/SettingLabel/Music";
        const string lkSetSoundFx      = "MainMenu/Settings/SettingLabel/SoundFx";
        const string lkSetVoiceOvers   = "Settings/Media/VoiceOvers";
        const string lkGfxAutoZoom     = "Settings/Graphics/AutoZoom";

        // ---- 🆕 2026-10-19（A1175）账号页 / 登录弹窗的**原版词条键** ----
        // 🔴 **2026-10-19（A1185）就地更正（铁律 5）**：这里原来写「这 11 条键**还没进** `Core/Loc.cs`」
        //    —— **已过期**：A1185 那一笔把账号页 / 登录弹窗那 **16 条**（下列 12 条 + 五条社交里的四条，
        //    `…/Youtube` 与 `lkAcTwitch` 是**同一条**）全部补进了 `Core/Loc.cs` 的表。
        //    ⇒ 现在走 `AcTerm(键, 原版英文)` 的**第一档**（表里有走表），**那条 `warning` 不再触发**；
        //    第二档（退原版英文并出声）留着不动 —— 它是**新增键时的安全网**，⛔ 别删。
        //    ⚠️ 三处不变量：**键名逐字照原版 `Localize.mTerm`**（含 `Switch Account` 里那个空格、`E-mail` 里那个连字符）。
        // 出处（逐条）= 原版 prefab 每颗 TMP 上那颗 `Localize.mTerm` 的原文（`w4probe` 逐颗实读）。
        const string lkAcTitle      = "Settings/Account/Title";                  // 页签 + 页标题（原版同一条键两处用）
        const string lkAcEmail      = "MainMenu/Login/Email";                    // 预置英文 `E-mail`
        const string lkAcPassword   = "MainMenu/Login/Password";                 // 预置英文 `Password`
        const string lkAcResetPwd   = "Settings/Account/ResetPassword";          // 预置英文 `Reset Password`
        const string lkAcForgotPwd  = "Settings/Account/ForgotPassword";         // 预置英文 `Forgot Password`
        const string lkAcNewsletter = "Settings/Account/SubscribeToTheNewsletter";
        const string lkAcSignIn     = "MainMenu/Login/SignInButton";             // 预置英文 `Log in`
        const string lkAcRegister   = "MainMenu/Login/Register";                 // 预置英文 `Register`
        /// <summary>⚠️ 原版这条键**中间真有一个空格**（`Settings/Account/Switch Account`）——
        /// 逐字照抄（`Localize.mTerm` 原文），⛔ 别「顺手」改成下划线（改了就取不到词条）。</summary>
        const string lkAcSwitchAcc  = "Settings/Account/Switch Account";
        const string lkAcLogout     = "Settings/Account/Logout";
        const string lkAcDeleteAcc  = "MainMenu/Settings/ButtonLabel/DeleteAccount";   // 预置英文 `Delete account`
        /// <summary>🔴 原版那颗 `Twitch Button` 的 `Localize.mTerm` 指的**就是 Youtube 这条**
        /// （prefab 里的 copy-paste 残留，prefab 文本是 `Link Twitch`）—— **照抄原版**（铁律 11），
        /// 并把这条「原版自己的 prefab 残留」记进报告；⛔ 不自己另造一条 Twitch 键。</summary>
        const string lkAcTwitch     = "MainMenu/Settings/ButtonLabel/Youtube";

        // ---- 🆕 2026-10-19（A1183）支持页（原版 `Support Tab`）的**原版词条键** ----
        // 出处（逐条）= 原版 prefab 每颗 TMP 上那颗 `Localize.mTerm` 的原文
        //   （`python -I d:/tmp/wf_w4probe/w4probe.py bundle_menus_assets_all "Support Tab" 4` 逐颗实读）。
        // 🔴 **这九条 2026-10-19 已进 `Core/Loc.cs`**（本件 = A1185 那一笔的同族）⇒ 与账号页那批**同一条口子**：
        //    `Term(键, 原版英文)` 两步走（表里有走表、没有退原版英文并出声）。⛔ 不自造键。
        const string lkSupTitle     = "Settings/Support/Title";        // ⚠️ 原版**同一条键挂三处**：页签 / 页标题 / `Support Button > Button Text`
        const string lkSupFaqText   = "Settings/Support/FAQText";
        const string lkSupFaqBtn    = "Settings/Support/FAQButton";
        const string lkSupMidText   = "Settings/Support/MiddleText";
        const string lkSupContactBtn = "Settings/Support/ContactButton";
        const string lkSupContactTxt = "Settings/Support/ContactText"; // ⚠️ `Email Text` 与 `Email Text Mobile` **共用这一条**
        const string lkSupTerms     = "Settings/Support/TermsOfService";
        const string lkSupFaqMob    = "Settings/Support/FAQTextMobile";
        /// <summary>⚠️ 这一条**不在** `Settings/Support/` 前缀下（原版就那么写的）：底部两颗链里
        /// `Privacy Policy` 那颗 `Button Text` 挂的是 `MainMenu/Settings/ButtonLabel/PrivacyPolicy`，
        /// 而同一组的 `Terms of Service` 挂的是 `Settings/Support/TermsOfService` ——
        /// **两条前缀不同是原版的**，⛔ 别为了「看着整齐」把它们统一。</summary>
        const string lkSupPrivacy   = "MainMenu/Settings/ButtonLabel/PrivacyPolicy";

        // ---- 🆕 2026-10-18（波 1b · P2b 尾巴 + `A1046`/`A1062`）：本文件**剩下那批还没接的标签** ----
        // 🔴 **键全部早就在表里**（波 0b / 0b2 / 0b3 / 0b4 建好）⇒ 本笔只把调用点的**字面量**换成 `Loc.T(键)`，
        //    ⛔ **不新建、不改任何键**（判据 = `查证_23双语键盘点.md` 表 B1/B2）。
        // ⛔ **一律【裸】`Loc.T(k)`**（`A1025` 最终裁定）：**不留闸门 / 不留兜底** ——
        //    `HasEntry ? Loc.T(k) : 原串` 那种闸门本质就是**静默兜底**，与「不许静默失败」冲突。
        // ⚠️ `Loc.T` **缺键返回键名本身** ⇒ 键名必须逐字对（接错了会**把键名印到屏幕上**）。
        // ⚠️ **节点名一个都不许动** —— `Node(...)` / `FindChild(...)` 用的那串是**稳定英文标识**，
        //    与「画出来那行字」是两回事（见 `BuildTabs` 那条注释）。
        const string lkGfxTitle      = "Settings/Graphics/Title";      // 页签 + 页标题**共用**（原版同 mTerm 两处）
        const string lkMediaTitle    = "Settings/Media/Title";         // ⚠️ 页签 `Audio` 的**英文档由 `Audio` 变 `Media`**（波 0b3 已裁，**有意**）
        const string lkGfxQuality    = "Settings/Graphics/SelectQuality";
        const string lkGfxSmallUI    = "Settings/Graphics/IncreaseUISize";
        const string lkGfxSuperSamp  = "Settings/Graphics/EnableSuperSampling";
        const string lkGfxVsync      = "Settings/Graphics/Vsync";
        const string lkGfxFrameLimit = "Settings/Graphics/FrameLimit";
        const string lkGfxUnlimited  = "Settings/Graphics/UnlimitedFPS";
        const string lkFpsUnlimited  = "Settings/Graphics/FpsText/Unlimited";   // `FpsText()` 里那一句 `unlimited`
        const string lkFpsValue      = "Settings/Graphics/FpsText/Value";       // `FpsText()` 里那一句 `{0} fps`
        const string lkFlashLanguage = "Settings/General/Flash/Language";       // `{0}` = 语言名、`{1}` = 枚举值
        const string lkLangNoTable   = "Settings/General/LangHasNoTable";       // 值里**自带**前导全角空格
        const string lkFlashQuality  = "Settings/Graphics/Flash/Quality";       // `{0}` = 画质档名
        const string lkFlashVsync    = "Settings/Graphics/Flash/Vsync";         // `{0}` = `MainMenu/General/{On,Off}`
        const string lkFlashSmallUI  = "Settings/Graphics/Flash/SmallScreenUI"; // 同上
        const string lkFlashAutoZoom = "Settings/Graphics/Flash/AutoZoom";      // 同上
        const string lkFlashSS       = "Settings/Graphics/Flash/SuperSampling"; // 同上
        const string lkFlashFps      = "Settings/Graphics/Flash/Fps";           // `{0}` = `FpsText()`
        const string lkOn            = "MainMenu/General/On";                   // 🔴 与 13 处弹窗钮共用的 `MainMenu/General/OK` 同族、但**是另一条键**
        const string lkOff           = "MainMenu/General/Off";

        Transform BuildGeneralPage(Transform area)
        {
            var page = Node(area, "General Tab", TabsL, TabsT, TabsR, TabsB);

            // ① 页标题（原版 `General Tab > Tab Title`：TMP `'General'` · fs55 · `Left/Capline`）
            //    🆕 A1181：自适应 = 原版 `4 / 55 / 55` + `折行 1`（逐字段实读，见 `PageTitle` 的注释）
            var title = Text(page, "Tab Title", Loc.T(lkGenTitle), TitleL, TitleR, TitleT, TitleB,
                             PageTitleFontPx, Color.white, QText,
                             null, TitleR - TitleL, 4f, PageTitleFontPx, PageTitleFontPx, 62f, 10f);   // B106_W75 修 R7：小屏两格 `ssMaxPx/ssMinPx` 与 `PageTitle:6355` 逐字同值（本页是内联建标题，原来漏传）
            if (title != null)
            {
                AlignLeft(title, new PxRect(TitleL, TitleT, TitleR, TitleB));
                // 🔴 **2026-11-04（`B141-W13` · B138 §4 `4-10`）**：原版 `General Tab > Tab Title` 的
                //   `m_VerticalAlignment = **8192 (Capline)**`（`Main Menu Settings Window.prefab` 实读）
                //   ⇒ 必须显式设档；不设 = `Label` 出厂档 `Middle`（全窗 5 页标题同一条）。
                //   ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-10` + prefab `m_VerticalAlignment = 8192`）
                MenuDraw.SetVAlign(title, Label.VAlign.Capline, new PxRect(TitleL, TitleT, TitleR, TitleB));
                _genLabels.Add(new Keyed(title, lkGenTitle));
            }

            // ② 版本号（原版 `VersionText`：fs28 · **`Right/Middle`** · 右上角那一格）
            //    文字 = `"v" + 版本`（见 `VersionText()`），⛔ 不写死原版那句 `v0.15.5PREPROD-0`。
            //    🆕 A1181：自适应 = 原版 `1 / 28 / 26`（**base 26 ≠ fs 28** —— 逐字段实读，⛔ 别按 fs 推）+ `折行 1`
            var ver = Text(page, "VersionText", VersionText(), GenVerL, GenVerR, GenVerT, GenVerB,
                           GenVerFontPx, Color.white, QText,
                           null, GenVerR - GenVerL, 1f, 28f, 26f, 32f, 5f);   // B106_W15：小屏档 32/5（§3·11 `VersionText`）
            if (ver != null) AlignRight(ver, new PxRect(GenVerL, GenVerT, GenVerR, GenVerB));

            // ③ 语言（原版 `General Tab > Language Selector`，组件 `LanguageSelector`）
            {
                float selB = GenSelT + GenSelH;
                var row = Node(page, "Language Selector", GenL, GenSelT, GenR, selB);
                // 🔴 节点树**照原版套**：`Language Selector` 下面才是 `LanguagesDropdown`（那颗 `Image` 就在它身上），
                //    框里那行字与箭头**是它的子件**（原版 `LanguagesDropdown > Label / Arrow`）——
                //    ⛔ 别把字挂到 `Language Selector` 那一层（自检 `FindChild` 与将来取裁切都按这条链走）。
                var fld = Node(row, "LanguagesDropdown", GenL, GenSelT, GenFieldR, selB);
                // 下拉框底图：原版那颗 `Image` 是 **`m_Type = 0`(Simple)** ⇒ **拉伸**（⛔ 不是九宫格）+
                //   `m_Color = (0.28627452,0.9647059,0.6862745,1)`（那抹绿是**这一颗自己的** `m_Color` —— 与底下两颗钮
                //   那个绿**不是同一个值**，见 `GenFieldTint` 那条：两处各抄各的）。
                var field = Rect(fld, "bg", GenL, GenSelT, GenFieldR, selB,
                                 ArtLangField, QContent, GenFieldTint);
                // 框里那行**当前语言名**（原版 `LanguagesDropdown > Label`，fs18 · `Left/Middle` · 灰 (0.67)）
                // ⚠️ 字号 18 ⇒ 屏幕上是 16.2px（本窗文字要一起过根上那层 0.9，见 `Text` 的注释）
                //     —— `Editor/SettingsScene.cs` 那条「全窗字号」扫描的允许表已按原版加上这一档。
                // 🆕 **2026-10-19（A1181）**：原版 `LanguagesDropdown > Label` 的四格 = `18 / 40 / 14 · 折行 0`
                //   （逐字段实读）。🔴 **如实记一处「传了但不生效」**：那道共用闸是 `fontPx > autoMinPx`
                //   （`MenuDraw.TextCore`），而这一颗原版 `m_fontSizeMin` **恰等于 `m_fontSize`（18/18）**
                //   ⇒ 传了也**不会**进 `SetAutoFitBox`。参数照样照原版接上（闸一放宽它就活），
                //   ⛔ **不许为了让这一颗生效而把 `autoMinPx` 往下改**（那是发明一个原版没有的值）。
                _langCap = Text(fld, "Label", Loc.LanguageName(Loc.Current),
                                GenL + GenCapInset, GenFieldR - GenCapInset, GenSelT, selB,
                                GenCapFontPx, GenCapColor, QText,
                                null, 0f, 18f, 40f, 14f, 45f, 10f);   // B106_W15：小屏档 45/10（§3·11 语言 caption）
                if (_langCap != null)
                    AlignLeft(_langCap, new PxRect(GenL + GenCapInset, GenSelT, GenFieldR - GenCapInset, selB));
                // 右端那个箭头（原版 `Arrow`：20×20 · **preserveAspect** · 图名是我们的选择，见常量注释；
                //   染色 = 原版那颗 `Image.m_Color` 的 `(0.0902,0.353,0.251,1)` —— 与对战那扇的
                //   `(0.0196,0.353,0.192,1)` **不是同一个值**，两处各抄各的）
                Rect(fld, "Arrow", GenArrowL, GenArrowT, GenArrowL + GenArrowW, GenArrowT + GenArrowW,
                     ArtLangArrow, QOverlay, GenArrowTint, true);
                // 左边那行标签 `Select Language`（词条与**对战那扇窗共用同一条**）
                // 🆕 A1181：自适应 = 原版 `29 / 42 / 36 · 折行 1`（逐字段实读）
                var sel = Text(row, "SelectLanguageText", Loc.T(lkSelectLang), GenSelTextL, GenR,
                               GenSelTextT, GenSelTextT + GenSelH, FontRowLabel, Color.white, QText,
                               null, GenR - GenSelTextL, 29f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 `SelectLanguageText`）
                if (sel != null)
                {
                    AlignLeft(sel, new PxRect(GenSelTextL, GenSelTextT, GenR, GenSelTextT + GenSelH));
                    _genLabels.Add(new Keyed(sel, lkSelectLang));
                }
                // 命中区 = **只有下拉框那一块**（原版 `TMP_Dropdown` 挂在那颗 `LanguagesDropdown` 上；
                //   左边那行标签点下去原版什么也不发生 ⇒ 我们也不接）。
                // ⚠️ 悬停换图：原版那颗 `m_SpriteState` 的悬停图 = `40K_dropdown_field_opened`
                //   （`WindowButton` 的表里就有这一对 —— 与图像页画质那颗同一个底图）。
                // 🔴 **2026-10-17（A862）改行为（铁律 5 就地更正）**：这里原来接的是 `CycleLanguage`
                //   （点一下换下一个 = **已知偏离**，那个方法本笔已删 —— 0 调用点）。现在改接
                //   `ToggleLangList` —— 点开/收起那 12 行列表，与 `TMP_Dropdown.OnPointerClick → Show()` 一致。
                Hit(row, "LanguageHit", GenL, GenSelT, GenFieldR, selB, QOverlay, ToggleLangList,
                    field, ArtLangField, selectedArt: ArtLangFieldSel);
                // 🆕 A862：`Template` 子树（**照原版套在 `LanguagesDropdown` 下**、恒 inactive）。
                // ⚠️ 顺序：先 `bg` / `Label` / `Arrow` 再 `Template` —— 原版的子件序就是
                //   `Label, Arrow, Template`（`TMP_Dropdown` 认的是 `m_Template` 引用、不认序，
                //   但自检 `FindChild` 按名字找，序只影响可读性）。
                _langField = fld;
                BuildLangTemplate(fld);
            }

            // ④ 三个勾选行（原版 `General Tab > Checkboxes`：VLG · 行高 75.641 · spacing 5）
            //   🔴 **B106_W15（2026-10-31）**：原版 `GeneralTab.OnSetup` 第一句就把 `Disable Notifications`
            //     **整行关掉**（判据 = `decomp_full/GeneralTab__OnSetup.c`：`SetActive(*(param_1+0x40).gameObject, 0)`，
            //     `+0x40` = `disableNotificationsToggle`）⇒ General 页**只有两颗可见勾选**。
            //     而 `Checkboxes` 是 `VerticalLayoutGroup`（现读 `MonoBehaviour_-8816793191438516314.json`：
            //     `m_ChildAlignment 0(UpperLeft)` · `m_Spacing 5` · `m_Padding 全 0` · `m_ChildControlHeight 0`）
            //     ⇒ **跳过 inactive 子件** ⇒ `Touch Input` 上移到**第 2 格**（`GenChkT + 1 × ChkRowStep`）。
            //     ⛔ 别让它停在原来的第 3 格（那样第 2 格会空一行）。
            GenToggleRow(page, "Disable Bots", GenChkT, lkDisableBots,
                         () => GeneralFlags.DisableBots, () => GeneralFlags.DisableBots = !GeneralFlags.DisableBots,
                         ToggleDisableBotsLog);
            var notifRow = GenToggleRow(page, "Disable Notifications", GenChkT + ChkRowStep, lkDisableNotif,
                         () => GeneralFlags.DisableNotifications,
                         () => GeneralFlags.DisableNotifications = !GeneralFlags.DisableNotifications,
                         ToggleDisableNotifLog);
            GenToggleRow(page, "Touch Input", GenChkT + ChkRowStep, lkTouchInput,
                         () => GeneralFlags.TouchInput, () => GeneralFlags.TouchInput = !GeneralFlags.TouchInput,
                         ToggleTouchInputLog);
            // 原版恒不显示（行照建、不删件 —— 铁律 11：不因「用不上」而不建）
            if (notifRow != null) notifRow.gameObject.SetActive(false);

            // ⑤ 底下两颗钮（原版 `Bottom Buttons`：HLG spacing 40 · 各 300×90）
            GenButton(page, "Redeem Code", GenL, lkRedeemCode, GenBtnFont1, RedeemCode);
            GenButton(page, "Close Game Button", GenBtn2L, lkExitGame, GenBtnFont2, ExitGame);


            return page;
        }

        // ============================================================ 页 2：账号（原版 `Account Tab`，🆕 A1175）
        //
        // 判据（逐值出处）：
        //   · **几何** = `python 工具/menu_rect.py bundle_menus_assets_all "Account Tab" --depth 4
        //     --no-ancestor-scale`（**未缩放帧 = 设计 px**，本窗所有包装函数收的就是这个坐标系）；
        //   · **组件 / 词条 / 颜色 / 显隐 / 命中** = `python -I d:/tmp/wf_w4probe/w4probe.py
        //     bundle_menus_assets_all "Account Tab" 4` + 全量反编译 `AccountTab__*.c`
        //     / `BasicLoginWithEmailWindow__*.c`（`d:/2/tools/decomp_full/`，逐句实读）；
        //   · **层 × 出现条件**表 = 本文件 `Ac*` 常量那一段的头部注释（完整表 → 报告 §2）。
        //   · **词条** = 每颗 TMP 上那颗 `Localize.mTerm` 的原文（逐颗实读）⇒ 走 `AcTerm`。
        //
        // 🔶 自己设计（非原版）：离线无 PlayFab ⇒ 账户/登录/找回/订阅/删号/兑换等服务器动作一律落成
        //   原版本来也会出现的「连接服务器失败」态：只用官方词条、写在原版错误行/原版弹窗里；
        //   ⛔ 不新增可见控件或自拟说明、⛔ 不写 AccountState、⛔ 不假装注册/登录/发信/删号成功。
        //   官方断网时具体返回哪个枚举查不到（远端已关），这里取官方同文的 ServiceUnavailable。
        const string AcTermPlayfabOffline  = "PlayfabErrors/ServiceUnavailable";
        const string AcTermInvalidEmail    = "PlayfabErrors/InvalidEmailAddress";
        const string AcTermInvalidPassword = "PlayfabErrors/InvalidPassword";

        /// <summary>本页那批原版词条键里、`Core/Loc.cs` **表里还没有**的那些（第一次用到时记一条 + 出声）。
        /// 只读口 = <see cref="AccountMissingTermKeys"/>（自检 / 报告打印用）。空 = 全都进表了。
        /// <para>🔴 **2026-10-19（A1185）之后运行时应当是【空表】**：账号页 / 登录弹窗那 16 条 + 支持页那 9 条
        /// 都已进 `Core/Loc.cs` ⇒ 这个 `List` 现在是**回归哨兵**（哪天有人把键改错、或把表里某条删了，
        /// 它就会长出东西来 + 那声 `warning` 回来）。⛔ **别因为「它是空的」就把它删掉**。</para>
        /// <para>🆕 **2026-10-17（T17）口径**：媒体页 / 图像页那 7 条（`Settings/Media/WindowMode` +
        /// `…/Fullscreen` + `…/Windowed` + `Settings/CardTextInHand/{Default,OnlyDescription,OnlyName}` +
        /// `Settings/Graphics/SelectTextOfCardsInHand`）**现读还不在 `Core/Loc.cs`**（那份文件不在本件白名单）
        /// ⇒ 它们**会**出现在这张表里，那是**预期**、不是回归。补键之后这张表应重新变空。</para></summary>
        static readonly List<string> _acMissingKeys = new List<string>();

        /// <summary>取一条**原版词条**的文案。两步走：
        /// 表里有 → `Loc.T(键)`；表里没有 → **原版英文原文**（prefab 的 `m_text` / 词条英文列），并**出声**
        /// （一条 `Debug.LogWarning` + 记进 <see cref="AccountMissingTermKeys"/>）。形状与
        /// `Shell/AlliancePanelWindow.LocOr`（`:152-159`，「`HasEntry ? Loc.T : prefab 英文`」）**逐字同形**。
        /// <para>🔴 **2026-10-19（A1185）就地更正（铁律 5）**：这里原来写「本页那批原版键**还没进** `Core/Loc.cs`」
        /// —— **已过期**（那一批已进表）⇒ 现在**正常路径走第一档**；第二档留着当**新增键时的安全网**
        /// （⛔ 别删：删了以后任何一条漏进表的键都会**静默印英文**，而且没人知道）。🔴 **2026-10-31（AUD07 P1 · 裁定：保持窄谓词）**：触发那条 `Debug.LogWarning` 的 `Loc.HasEntry(key)` 是**故意只查手写表**的哨兵 —— ⛔ 别改宽成 `HasAnyTerm`（那样「新增键漏进手写表」就再也不告警了）。</para>
        /// <para>⚠️ **不能写成 `Loc.T(键) ?? 兜底`**：`Loc.T` **缺键返回的是键名本身**（不是 null）
        /// ⇒ 那样会把**键名印到屏幕上**。必须先 `Loc.HasAnyTerm`（三档一起算；判据 = `Loc.T` 的 doc）。</para>
        /// <para>⚠️ 本函数**同时是支持页的漏斗**（`Term` → `AcTerm`）—— 支持页那九条键也走同一条路，
        /// 所以那条 `warning` 里说的「账号页」现在是**这一批新页的统称**（键名照原样印出来，不影响判读）。</para></summary>
        static string AcTerm(string key, string origEn)
        {
            if (Loc.HasEntry(key)) return Loc.T(key);
            if (!_acMissingKeys.Contains(key))
            {
                _acMissingKeys.Add(key);
                Debug.LogWarning($"[Settings] 账号页 / 支持页的词条键 `{key}` **还不在 `Core/Loc.cs` 的表里** ⇒ "
                               + $"本格按官方表取值（bulk / 官方 13 语言全表）、三档都没有才退原版英文原文「{origEn}」（⛔ 不是静默：整张缺键清单见 "
                               + "`SettingsWindow.AccountMissingTermKeys`，A1175 / A1185 那两笔都写了这条口子）。");
            }
            return Loc.HasAnyTerm(key) ? Loc.T(key) : origEn;
        }

        /// <summary>**页签 / 通用标签的两步漏斗** —— 表里有就用表、没有退 `en`（**原版英文原文**）。
        /// <para>🔴 **2026-10-09（第十会话 · `D1` 诊断 · 真缺陷 β）**：**⛔ 别在「登记给 `RefreshTexts` 的标签」上
        /// 用裸 `Loc.T(键)`** —— `Loc.T` 按契约在**缺键时返回【键名本身】**（本仓有记），
        /// 于是页签上会直接印出 `Settings/Account/Title` 这种串给玩家看。
        /// 本窗原来就栽在这里：`BuildTabs` 建页签字用 `Loc.T`、而 `RefreshTexts` 里那一段**同病**
        /// ⇒ 开窗那一刻就已经是键名（换一次语言还会再变回来）。</para>
        /// <para>⚠️ **`en == null` ⇒ 退回老行为（`Loc.T(key)`）** —— `_genLabels` 那两条链**逐位不变**
        /// （它们的键都在表里，本来就没有这个病）。</para></summary>
        static string Term(string key, string en) { return en == null ? Loc.T(key) : AcTerm(key, en); }

        /// <summary>🆕 **2026-10-17（T17）**：窗口模式 / 手牌文本那两族词条的两步漏斗 —— 与 `AcTerm`
        /// **同一条规矩**（表里有就用表、没有退**原版英文原文**并**出声一次**），只是日志里换个「哪一页」。
        /// <para>⚠️ 那 6 条键（`Settings/Media/WindowMode*` · `Settings/CardTextInHand/*` ·
        /// `Settings/Graphics/SelectTextOfCardsInHand`）**2026-10-17 现读还不在 `Core/Loc.cs` 里**
        /// （`Loc.cs` 那条只是注释、不是词条）—— 而 `Core/Loc.cs` **不在本件白名单**
        /// ⇒ 本笔只保证「缺键不静默、不把键名印到屏上」，补键由调度台另派。🔴 **2026-10-31（AUD07 P1 · 裁定：保持窄谓词）**：触发 `Debug.LogWarning` 的 `Loc.HasEntry(key)` 与 `AcTerm` **同一条** —— **故意只查手写表**的哨兵，⛔ 别改宽成 `HasAnyTerm`。</para></summary>
        const string WinTermWhere = "设置窗媒体页（WindowMode）";
        const string TihTermWhere = "设置窗图像页（Text In Hand）";
        static string UiTerm(string key, string origEn, string where)
        {
            if (Loc.HasEntry(key)) return Loc.T(key);
            if (!_acMissingKeys.Contains(key))
            {
                _acMissingKeys.Add(key);
                Debug.LogWarning($"[Settings] {where}的词条键 `{key}` **还不在 `Core/Loc.cs` 的表里** ⇒ "
                               + $"本格按官方表取值（bulk / 官方 13 语言全表）、三档都没有才退原版英文原文「{origEn}」（⛔ 不是静默：整张缺键清单见 "
                               + "`SettingsWindow.AccountMissingTermKeys`）。");
            }
            return Loc.HasAnyTerm(key) ? Loc.T(key) : origEn;
        }

        /// <summary>账号版式状态 —— 默认 = **未登录**；本地 `SignIn` 家族只作自检注入夹具。
        /// <para>原版这些值来自 PlayFab 回包；离线无服务器 ⇒ 自检用 SignIn/SignOut/RestoreForTest 注入已登录版式。
        /// 旧的自设计 PlayerPrefs 键 AcRegistered/AcEmail/AcPlayerId 一律不读、不写。</para>
        /// <para>🆕 🔶 自己设计（非原版 · 服务器相关 · 会话453）：可选自建云（`SocialCloudRuntime`）注册/登录成功时，
        /// 账号页写 <see cref="SetCloudOnline"/> 这一组**仅内存**的云在线字段（默认关/默认空 ⇒ 与旧行为逐字一致）；
        /// 它不是 PlayFab 回包、不写盘；登出与 `SignOut`/`ResetForTest`/`RestoreForTest`/`SignIn` 一律清掉。</para></summary>
        public static class AccountState
        {
            public const string EmailPrefKey = "AcEmail";
            public const string IdPrefKey = "AcPlayerId";
            public const string RegisteredPrefKey = "AcRegistered";
            /// <summary>保留字段（旧测试夹具标识）；SignIn/SignOut 现在一律只改内存、从不写盘。</summary>
            public static bool PersistOverride;
            static bool _loaded, _registered;
            static string _email, _id;
            // 🔶 自己设计（非原版 · 服务器相关）：自建云账号在线态。仅内存；默认 false/空；只有 SetCloudOnline 写 true。
            static bool _cloudOnline;
            static string _cloudName, _cloudPid;
            static void Load()
            {
                if (_loaded) return;
                _loaded = true;
                _registered = false;   // 真实初态恒未登录；旧自设计键不驱动 UI
                _email = "";
                _id = (System.Math.Abs(Environment.TickCount) % 900000000 + 100000000).ToString();
            }
            /// <summary>离线态 = 旧语义（`_registered`）；🆕 会话462：产品身份为已登录账号时也返回 true（冷启/重启后靠落盘 identity 恢复原版已登录版式）。</summary>
            public static bool Registered { get { Load(); return _registered || _cloudOnline || (AccountGuestPolicy.Active && AccountIdentityStore.IsLoggedIn); } }
            /// <summary>离线/自检 = 旧 `_email`；云在线/已登录产品账号 = 账号名（账号名落盘在 identity.json，不存密码）。</summary>
            public static string Email { get { Load(); if (_cloudOnline) return _cloudName ?? ""; if (AccountGuestPolicy.Active && AccountIdentityStore.IsLoggedIn) return AccountIdentityStore.AccountName ?? ""; return _email ?? ""; } }
            /// <summary>离线/自检 = 旧本地随机 id；云在线/已登录产品账号 = 服务端账号 pid（⛔ 不回落本地随机值）。</summary>
            public static string PlayerId { get { Load(); if (_cloudOnline) return _cloudPid ?? ""; if (AccountGuestPolicy.Active && AccountIdentityStore.IsLoggedIn) return AccountIdentityStore.AccountPid ?? ""; return _id ?? ""; } }
            /// <summary>🔶 自己设计（非原版 · 服务器相关）：当前是否是自建云在线（注册账号或云游客）。</summary>
            public static bool IsCloudOnline { get { Load(); return _cloudOnline; } }
            /// <summary>🔶 自己设计（非原版 · 服务器相关）：自建云注册/登录成功回调写入（服务端名 + 服务端 pid）；只改内存、不落盘、
            /// 不伪造 PlayFab 回包。⛔ 生产上只有 `SocialCloudRuntime` 成功结果能调它。</summary>
            public static void SetCloudOnline(string name, string pid) { Load(); _cloudOnline = true; _cloudName = name ?? ""; _cloudPid = pid ?? ""; }
            /// <summary>🔶 自己设计（非原版 · 服务器相关）：清掉自建云在线字段（回离线游客；本地自检夹具字段 `_registered/_email/_id` 不动）。</summary>
            public static void ClearCloudOnline() { _cloudOnline = false; _cloudName = ""; _cloudPid = ""; }
            static void ClearCloudFields() { _cloudOnline = false; _cloudName = ""; _cloudPid = ""; }
            /// <summary>自检注入：模拟原版登录成功回包后的内存态（只改内存、不落盘；生产代码不得调用）。</summary>
            public static void SignIn(string email) { Load(); ClearCloudFields(); _registered = true; _email = email ?? ""; }
            /// <summary>自检注入 / 登出后内存态（只改内存、不落盘；生产代码不得调用）。同时清自建云在线字段。</summary>
            public static void SignOut() { Load(); ClearCloudFields(); _registered = false; _email = ""; }
            public static void ResetForTest() { _loaded = true; ClearCloudFields(); _registered = false; _email = ""; }
            public static void RestoreForTest(bool registered, string email) { _loaded = true; ClearCloudFields(); _registered = registered; _email = email ?? ""; }
        }

        /// <summary>原版 SupportMethods.IsValidEmail：非空 + 同一正则（完整串 = d:/2/tools/cpp2il/out_il2csharp/stringliteral.json，357 字符）。</summary>
        static readonly System.Text.RegularExpressions.Regex AcEmailRegex = new System.Text.RegularExpressions.Regex("^((?>[a-zA-Z\\d!#$%&'*+\\-/=?^_{|}~]+\\x20*|\"((?=[\\x01-\\x7f])[^\"\\]|\\[\\x01-\\x7f])*\"\\x20*)*(?<angle><))?((?!\\.)(?>\\.?[a-zA-Z\\d!#$%&'*+\\-/=?^_{|}~]+)+|\"((?=[\\x01-\\x7f])[^\"\\]|\\[\\x01-\\x7f])*\")@(((?!-)[a-zA-Z\\d\\-]+(?<!-)\\.)+[a-zA-Z]{2,}|\\[(((?(?<!\\[)\\.)(25[0-5]|2[0-4]\\d|[01]?\\d?\\d)){4}|[a-zA-Z\\d\\-]*[a-zA-Z\\d]:((?=[\\x01-\\x7f])[^\\\\[\\]]|\\[\\x01-\\x7f])+)\\])(?(angle)>)$");
        static bool AccountIsValidEmail(string mailAddress)
        {
            if (string.IsNullOrEmpty(mailAddress)) return false;
            return AcEmailRegex.IsMatch(mailAddress);
        }

        Transform BuildAccountPage(Transform area)
        {
            var page = Node(area, "Account Tab", TabsL, TabsT, TabsR, TabsB);

            // ① 页标题（原版 `Account Tab > Tab Title`：TMP `'Account'` · **fs55** · `Left/Capline`）
            //    🆕 A1181：自适应下限 = 原版 **10**（`Account` 那一页与另外四页**不同**，逐颗实读；另三页是 4）
            var title = PageTitle(page, AcTerm(lkAcTitle, "Account"), 10f);
            OnLangText(title, () => AcTerm(lkAcTitle, "Account"));

            // ② `Player Id`（原版在页标题右上方的一条 id；**出厂 `m_IsActive=0`、`AccountTab__Refresh` 也不碰它**
            //    ⇒ 原版永远不显示。**照原样建 + 照原样关** —— 铁律 11：不因「用不上」而不建。）
            //    ⚠️ 原版那颗 TMP **长在 `Player Id` 节点自己身上**；本窗的 `Text(...)` 一律建一层子节点
            //       （全窗既有形状，21 处同此）⇒ 这里与全窗保持一致，⛔ 不为这一处另发明一套。
            {
                var pid = Node(page, "Player Id", AcPidL, AcPidT, AcPidR, AcPidB);
                // 🆕 **2026-10-19（A1181）如实记一处「原版关着」**：原版 `Account Tab > Player Id`
                //   那颗 TMP 的字段里**没有** `auto`（`fs 40` · `m_fontSizeBase 40` · `折行 1`，
                //   逐字段实读）⇒ **⛔ 本处不许接自适应**（接了就是**主动制造偏离**，铁律 11 的反面）。
                _acPid = Text(pid, "Label", AcPidPrefix + AccountState.PlayerId, AcPidL, AcPidR, AcPidT, AcPidB,
                              AcPidFontPx, Color.white, QText);
                // 原版 `Player Id` 底下还有两颗子件（实读）：一个空容器 + 那颗「复制」图标（`Copy@3x`）
                Node(pid, "Player Id Text", AcPidTextL, AcPidTextT, AcPidTextR, AcPidTextB);
                var exIcon = Rect(pid, "External Link Icon", AcPidIconL, AcPidIconT, AcPidIconR, AcPidIconB,
                                  AcPidIconArt, QContent, null, true);   // 原版 PA=1 · `Copy@3x`
                // 🔴 **2026-10-09（第十会话 · `D1` 诊断 · 真缺陷 β）**：`Rect` 的**头一句**就是
                //   `if (tex == null) return null;`（见 `MenuDraw`），而 `Copy@3x` **当时没进工程**（2026-10-31 `B109_E34` 已导入 `Art/ui_menu/` 48×48 ⇒ 本兜底现在不再触发，保留只为「图将来又缺」时不静默跳过）。
                //   ⇒ **整颗节点都没建出来**（实测：断言「账号页有 `External Link Icon`（原版 GO 名）」红、实得 False）。
                //   **照本窗同族的兜底写法补**（先例 = 本文件那几处的 `q != null ? q.transform : Node(...)`）：
                //   图缺 ⇒ 建一颗**同名空节点**（⛔ 既不静默跳过、也不伪造一颗「有图」的件）。
                if (exIcon == null) Node(pid, "External Link Icon", AcPidIconL, AcPidIconT, AcPidIconR, AcPidIconB);
                pid.gameObject.SetActive(false);            // 出厂 `m_IsActive = 0`（见上面那条）
            }

            // ③ `Account Form`（邮箱 / 密码 / 两颗链接 / 一条错误行）
            {
                var form = Node(page, "Account Form", AcFormL, AcFormT, AcFormR, AcFormB);
                // 🆕 **2026-10-19（A1181）**：账号页这两颗标签的自适应 = 原版 `Account Form > EmailText / PasswordText`
                //   逐字段实读 `fs 37` · `min **10**` · `max **37**` · `base **37**` · `折行 **1**`
                //   （⚠️ 登录弹窗里同名的两颗**下限不同**（32 / 29）—— 两棵树各取各的，见 `BuildLoginWindow`）。
                // 🆕 会话462：原版离线账号=玩家名 ⇒ 账户页 EmailText 标签改「玩家名」（真实 Player 生效；Editor 旧宿主保持 E-mail 旧断言）。
                bool guiPlayerName = AccountGuestPolicy.Active;
                var lblEmail = Text(form, "EmailText", guiPlayerName ? "玩家名" : AcTerm(lkAcEmail, "E-mail"), AcLblL, AcLblR,
                                    AcEmailLblT, AcEmailLblT + AcLblH, AcFormFontPx, Color.white, QText,
                                    null, AcLblR - AcLblL, 10f, 37f, 37f, 47f, 10f);   // B106_W15：小屏档 47/10（§3·11）
                if (lblEmail != null) AlignLeft(lblEmail, new PxRect(AcLblL, AcEmailLblT, AcLblR, AcEmailLblT + AcLblH));
                OnLangText(lblEmail, () => guiPlayerName ? "玩家名" : AcTerm(lkAcEmail, "E-mail"));
                _acEmail = AcInput.Create(form, "InputEmail", new PxRect(AcInL, AcEmailInT, AcInR, AcEmailInT + AcInH),
                                          1f, "", QContent, QText, QOverlay);   // 原版 Placeholder m_text 为空串

                var lblPwd = Text(form, "PasswordText", AcTerm(lkAcPassword, "Password"), AcLblL, AcLblR,
                                  AcPwdLblT, AcPwdLblT + AcLblH, AcFormFontPx, Color.white, QText,
                                  null, AcLblR - AcLblL, 10f, 37f, 37f, 47f, 10f);   // B106_W15：小屏档 47/10（§3·11）
                if (lblPwd != null) AlignLeft(lblPwd, new PxRect(AcLblL, AcPwdLblT, AcLblR, AcPwdLblT + AcLblH));
                OnLangText(lblPwd, () => AcTerm(lkAcPassword, "Password"));
                _acPwd = AcInput.Create(form, "InputPassword", new PxRect(AcInL, AcPwdInT, AcInR, AcPwdInT + AcInH),
                                        1f, "", QContent, QText, QOverlay);   // 原版 Placeholder m_text 为空串

                // 两颗链接钮**同矩形、叠在一起**（原版实读逐值相同 —— 由「层 × 出现条件」那两条分时出场：
                // `Reset Password` 只在登录态亮、`Forgot Password` 恒关）。
                // ⚠️ 原版那两颗 `EverguildButton` 的 `m_Transition = 1`（**ColorTint**，`m_SpriteState` 四个指针全空）
                //    ⇒ 我们**不传换图**（`Hit` 的 `target`/`art`/`hoverArt` 都留空 = 色偏兜底，与那条判据一致）。
                _acResetBtn = Node(form, "Reset Password", AcLinkL, AcLinkT, AcLinkR, AcLinkB);
                {
                    // 🆕 A1181：原版 `Reset Password` / `Forgot Password` 那颗 TMP（**TMP 就长在钮节点自己身上**）
                    //   逐字段实读 = `fs 32` · `min **29**` · `max **32**` · `base **36**`（**base > fs**！）· `折行 **1**`
                    var lb = Text(_acResetBtn, "Text", AcTerm(lkAcResetPwd, "Reset Password"),
                                  AcLinkL, AcLinkR, AcLinkT, AcLinkB, AcLinkFontPx, AcLinkColor, QText,
                                  null, AcLinkR - AcLinkL, 29f, 32f, 36f, 42f, 10f);   // B106_W15：小屏档 42/10（§3·11 Reset Password）
                    if (lb != null) AlignRight(lb, new PxRect(AcLinkL, AcLinkT, AcLinkR, AcLinkB)); if (lb != null) lb.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 的 `Reset Password < Account Form` 那颗 TMP `m_fontStyle = 4`（Underline）；枚举 4 = `TMP_Text.cs:105`）
                    OnLangText(lb, () => AcTerm(lkAcResetPwd, "Reset Password"));
                    Hit(_acResetBtn, "Hit", AcLinkL, AcLinkT, AcLinkR, AcLinkB, QOverlay,
                        AccountResetPassword);
                }
                _acForgotBtn = Node(form, "Forgot Password", AcLinkL, AcLinkT, AcLinkR, AcLinkB);
                {
                    var lb = Text(_acForgotBtn, "Text", AcTerm(lkAcForgotPwd, "Forgot Password"),
                                  AcLinkL, AcLinkR, AcLinkT, AcLinkB, AcLinkFontPx, AcLinkColor, QText,
                                  null, AcLinkR - AcLinkL, 29f, 32f, 36f, 42f, 10f);   // B106_W15：小屏档 42/10（§3·11 Forgot Password）
                    if (lb != null) AlignRight(lb, new PxRect(AcLinkL, AcLinkT, AcLinkR, AcLinkB)); if (lb != null) lb.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 的 `Forgot Password < Account Form` 那颗 TMP `m_fontStyle = 4`）
                    OnLangText(lb, () => AcTerm(lkAcForgotPwd, "Forgot Password"));
                    Hit(_acForgotBtn, "Hit", AcLinkL, AcLinkT, AcLinkR, AcLinkB, QOverlay,
                        AccountResetPassword);
                }

                // 错误行（原版 fs37 · `Left/Baseline` · 红）—— 出厂文本取自 prefab 的 `m_text` 原文；
                // ⚠️ **每次模拟动作都会往这一行写字**（含「本机模拟」那句）⇒ 它是本页**对玩家的唯一诚实出口**。
                _acError = Text(form, "Error Message", "", AcErrL, AcErrR, AcErrT, AcErrB,
                                AcFormFontPx, AcErrColor, QText,
                                null, AcErrR - AcErrL, 29f, 37f, 37f, 45f, 10f);     // 🆕 A1181：原版 `29 / 37 / 37 · 折行 1` · B106_W15 小屏档 45/10（§3·11）
                if (_acError != null) AlignLeft(_acError, new PxRect(AcErrL, AcErrT, AcErrR, AcErrB));
            }

            // ④ `Subscribe Newsletter`（**整颗就是一个钮**；原版 `EverguildButton.m_TargetGraphic` = 它自己的 TMP
            //    ⇒ `m_Transition = 1`(ColorTint)、不换图）
            {
                _acNewsBtn = Node(page, "Subscribe Newsletter", AcNewsL, AcNewsT, AcNewsR, AcNewsB);
                // 🆕 A1181：原版 `Subscribe Newsletter` 那颗（**TMP 在钮节点自己身上**）逐字段实读 =
                //   `fs 40` · `min **32**` · `max **40**` · `base **44**`（**base > max**）· `折行 **1**`
                var lb = Text(_acNewsBtn, "Label", AcTerm(lkAcNewsletter, "Subscribe to the Newsletter?"),
                              AcNewsL, AcNewsR, AcNewsT, AcNewsB, AcNewsFontPx, Color.white, QText,
                              null, AcNewsR - AcNewsL, 32f, 40f, 44f, 45f, 10f);   // B106_W15：小屏档 45/10（§3·11 Subscribe Newsletter）
                if (lb != null) AlignLeft(lb, new PxRect(AcNewsL, AcNewsT, AcNewsR, AcNewsB)); if (lb != null) lb.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 的 `Subscribe Newsletter < Account Tab` 那颗 TMP `m_fontStyle = 4`）
                OnLangText(lb, () => AcTerm(lkAcNewsletter, "Subscribe to the Newsletter?"));
                Hit(_acNewsBtn, "Hit", AcNewsL, AcNewsT, AcNewsR, AcNewsB, QOverlay,
                    TrySubscribeNewsletter);
            }

            // ⑤ `Social Media Links`（HLG 排的五个外链钮；**逐颗绝对值**照抄 `AcSoc*`）
            {
                var links = Node(page, "Social Media Links", AcSocL, AcSocT, AcSocR, AcSocB);
                for (int i = 0; i < AcSocNode.Length; i++)
                {
                    var n = Node(links, AcSocNode[i], AcSocX1[i], AcSocY1[i], AcSocX2[i], AcSocY2[i]); Rect(n, "Image", AcSocX1[i], AcSocY1[i], AcSocX2[i], AcSocY2[i], AcSocArt[i], QContent, null, true);
                    // 🆕 2026-10-30（B101_R3）：**这五张图以前从来没画过** —— `AcSocArt[]` 只有名字、循环里没有 `Rect` 调用
                    //    （上面那一行是本次补的；五张 logo 已由 `B100_F3` 的 A7-A11 导进 `Resources/Art/ui_menu/`）。
                    //    原版（`Social Media Links` 子树现读）：Image = 各家 logo · Simple · 白 · **PA=1** ·
                    //    视觉 114.7 宽（Discord 85.5 高 / IG·FB·Twitter 67.5 / Youtube 72）⇒ `keepAspect = true`。
                    //    ⚠️ `YouTube_full-color_icon_(2017).svg` 的落盘名自带 `.svg`（`…svg.png`），`CardArt.MenuUi`
                    //    只拼 `ui_menu/<名>` ⇒ 这个名字**原样传**才对得上（⛔ 别去掉 `.svg`）。
                    //    ⛔ 图名一律取自 `AcSocArt[]`（= 原版 `Image.m_Sprite` 解出来的），别另写字符串；自检 = `Editor/B101R3_Assert.cs` 的 `RunSettings()`。
                    // ⚠️ **悬停不换图**：原版这五颗的 `m_SpriteState` 指的是 `40K_button_hover`/`_pressed`
                    //    （同一个 pid 与别处那颗 `40K_button` 完全一致 ⇒ prefab 里的 copy-paste 残留），
                    //    而**常态图是各家自己的 logo** ⇒ 照它换图会把 logo 换成一块通用按钮底。
                    //    **本件按常态图落地、不换图**，并把这条「原版自己的 prefab 残留」记进报告（⛔ 不是静默偏离）。
                    // `Button Text`（原版那颗 `m_IsActive = 0`）—— 与全窗同一形状：`Text(...)` 建一层同名节点
                    // 🆕 **2026-10-19（A1181）**：自适应 = 原版那**五颗** `… Button > Button Text` 逐颗实读
                    //   全是 `min **12**` · `max **38**` · `base **12**` · **折行 0**（`fs` 43 / 31.05 交替，
                    //   与 `AcSocTxtFont` 同一份实读）—— ⚠️ `max 38 < fs 43`，所以短文案**不会**被涨到 43。
                    // 🔴 **2026-10-10（`A1216`）**：框那一格的 `y` 改成 `AcSocTxtT/B` 一对**绝对值**
                    //   （原版 **ARF 之后**的顶 / 底，五颗全同）—— 原来那两格是
                    //   `AcSocY1[i] + AcSocTxtDy` 与再 `+ AcSocTxtH[i]`（**prefab 字段值**，
                    //   原版跑不到）⇒ 为什么换、判据在哪 → `AcSocTxtT` 那条 doc，⛔ 别抄第二份。
                    //   ⚠️ `x` 那半**一个字没动**（ARF 是宽控高，不动 x）。
                    var lb = Text(n, "Button Text", AcTerm(AcSocKey[i], AcSocEn[i]), AcSocX1[i] + AcSocTxtDx,
                                  AcSocX1[i] + AcSocTxtDx + AcSocTxtW, AcSocTxtT, AcSocTxtB,
                                  AcSocTxtFont[i], Color.white, QText,
                                  null, 0f, 12f, 38f, 12f);
                    // 🔴 **2026-10-09（第十会话 · 收口自检红了 4 条）—— 这里原来直接捕 `i`，是个真崩溃**：
                    //   `i` 是 `for` 循环的**共享**变量，而 `OnLangText` 的闭包**不在建的时候跑**、
                    //   是在 `RefreshTexts()` 里才跑（那时 `i` 已等于循环终值）⇒ `AcSocKey[i]` **越界**。
                    //   **实测**：`IndexOutOfRangeException` 从 `SettingsWindow.Open()` 一路抛出
                    //   （`OpenTab` → `RefreshTexts` → `OnLangText` 那条闭包）⇒ **只要开设置窗就崩**，
                    //   连带 `DeckScene`（点齿轮）/ `ShellScene` / `MainMenuScene` / `SettingsScene` **四条自检全挂**。
                    //   ⇒ **必须像紧下面那颗 `Hit` 一样先拷一份**（它在下一行就是这么写的：`int k = i;`；
                    //     音频页那三行也写着「闭包捕 `i` 会让三行全指到最后一行」—— 本条是同一族里**漏掉的那一处**）。
                    int si = i;
                    OnLangText(lb, () => AcTerm(AcSocKey[si], AcSocEn[si]));
                    if (lb != null) lb.gameObject.SetActive(false);   // 原版这五条 `Button Text` 恒关
                    int k = i;
                    Hit(n, "Hit", AcSocX1[i], AcSocY1[i], AcSocX2[i], AcSocY2[i], QOverlay,
                        () => AccountOpenUrl(AcSocNode[k], AcSocUrl[k]));
                }
                // 🆕 会话462 · 原版离线版 ServerLinkProbe.HideSocialLinks / 安卓 hideSocial：两态都隐藏整排外部社媒图标（节点保留不删）。
                if (AccountGuestPolicy.Active) links.gameObject.SetActive(false);
            }

            // ⑥ `Buttons`（原版那颗 100×100 的空容器 —— **自己没图**；两个 HLG 组 + 两颗中缝钮都在它下面）
            {
                var btns = Node(page, "Buttons", AcBtnsL, AcBtnsT, AcBtnsR, AcBtnsB);

                // `Unregistered Buttons`（HLG · 622×90 · 内含 300×90 两颗）
                var unreg = Node(btns, "Unregistered Buttons", AcUnregL, AcUnregT, AcUnregR, AcUnregB);
                // 🔴 **A1181**：七颗大钮末尾那个 `autoMaxPx` = **原版那一颗 `Button Text` 的 `m_fontSizeMax`**
                //   （逐颗实读：五颗 40 —— 那颗默认走 `AcBtnFontPx` 的也是 **40**、`Twitch` 那颗 **38**）
                //   ⇒ 与它自己的 `m_fontSize` **恒相等**（`min 12` / `base 12` / `折行 0` 三格七颗全同）。
                _acRegisterBtn = AccountBigButton(unreg, "Register Button", AcRegL, AcUnregT, AcRegR, AcUnregB,
                                                  BtnGreen, lkAcRegister, "Register", AcBtnText[0], AccountRegister, null,
                                                  40f);
                _acULoginBtn = AccountBigButton(unreg, AcLoginBtnName, AcULoginL, AcUnregT, AcULoginR, AcUnregB,
                                                BtnGreen, lkAcSignIn, "Log in", AcBtnText[1], ShowLoginWindow, null,
                                                40f);
                _acULoginBtn.gameObject.SetActive(false);    // 出厂 `m_IsActive=0`（且 `Refresh` 恒 `SetActive(0)`）

                // `Twitch Button` / `Delete Button`（原版这两颗**不在任何 HLG 里**，绝对矩形逐颗实读）
                AccountBigButton(btns, "Twitch Button", AcTwitchL, AcTwitchT, AcTwitchR, AcTwitchB,
                                 AcTwitchTint, lkAcTwitch, "Link Twitch", AcBtnText[2],
                                 AccountTwitchHiddenLog, AcTwitchFontPx, 38f)
                    .gameObject.SetActive(false);            // 出厂 `m_IsActive=0`（`Refresh` 不碰 ⇒ 原版恒关）
                _acDeleteBtn = AccountBigButton(btns, "Delete Button", AcDeleteL, AcDeleteT, AcDeleteR, AcDeleteB,
                                                AcDeleteTint, lkAcDeleteAcc, "Delete account", AcBtnText[3],
                                                () => SettingsDeleteAccountFlow.InactivateAccount(this), null, 40f);   // 原版 = `InactivateAccount` → `DisplayDeleteAccountMessage`（账 `个人资料_成就_排行:2`；实现在 `Shell/SettingsDeleteAccountFlow.cs`）
                // 🔴 **B106_W15（2026-10-31）**：原版 `Buttons` 的 `PlatformBasedComponents`
                //   （`MB_-5737942901599141978.json`：android=**1** / iOS=**1** / **PC=0**）且
                //   `PlatformBasedComponents.Start` **无条件只跑 PC 组**（`PlatformBasedComponents__Start.c`
                //   比对 `platformType == 0x14(20=PC)` ⇒ 逐个 `DoToggle()` 落到序列化值 0）
                //   ⇒ **PC 上删号钮永远不显示**。我们原来无条件建、留着 ⇒ 多一颗「Delete account」。
                //   ⚠️ 结构照原样留着（换个平台就该亮，⛔ 别删件）。
                if (_acDeleteBtn != null) _acDeleteBtn.gameObject.SetActive(Application.isMobilePlatform);

                // `Registered Buttons`（HLG · 660×90 · 内含 300×90 两颗）
                var regd = Node(btns, "Registered Buttons", AcRegdL, AcRegdT, AcRegdR, AcRegdB);
                // 🔴 `Switch Account Button` 点下去 = **开登录弹窗**（判据 = `AccountTab__SwitchAccount.c`：
                //   `WindowsManager.OpenWindow(param_1 + 0x68)`，`0x68` = `loginWindow` 字段）
                _acSwitchBtn = AccountBigButton(regd, "Switch Account Button", AcSwitchL, AcRegdT, AcSwitchR, AcRegdB,
                                                BtnGreen, lkAcSwitchAcc, "Switch Account", AcBtnText[4], ShowLoginWindow, null,
                                                40f);
                _acLogoutBtn = AccountBigButton(regd, "Logout Button", AcLogoutL, AcRegdT, AcLogoutR, AcRegdB,
                                                BtnGreen, lkAcLogout, "Logout", AcBtnText[5], AccountLogout, null,
                                                40f);
                _acLogoutBtn.gameObject.SetActive(false);    // 出厂 `m_IsActive=0`（原版 `Refresh` 不碰 ⇒ 原版恒关）；🔶 会话454：仅自有云在线时由 `RefreshAccount` 点亮，默认关/离线仍恒关（见 `AccountCloudLogoutVisible`）
            }

            // ⑦ 登录弹窗（`Account Tab > Login Window` —— **一棵子树**，见 `Lw*` 常量那一段）
            BuildLoginWindow(page);

            RefreshAccount();
            return page;
        }

        /// <summary>账号页那六颗「大钮」（300×90 / 297.31×90）的**同一套做法**：底图 `40K_button`
        /// （原版 `m_Type = 0` **Simple + `m_PreserveAspect=1`** ⇒ ⛔ 不是九宫格）+ 染色 + 那行字 + 透明命中区。
        /// <para>🔴 **换图**：原版这六颗的 `m_Transition = 2`(SpriteSwap)，`m_TargetGraphic` = **它自己那颗底图**，
        /// 两个下标解出来就是 `40K_button_hover` / `40K_button_pressed`（与别处 `40K_button` 那一族**同一对**）
        /// ⇒ 与 `GenButton` 同一条路（传常态图名，`WindowButton` 的表里就有这一对）。</para>
        /// <param name="txtRect">那行 `Button Text` 的**原版矩形**（逐颗实读，见 `AcBtnText`）——
        /// ⛔ 别按「钮矩形 ± 一个固定内缩」推，七颗的内缩互不相同。</param>
        /// <param name="fontPx">原版 `m_fontSize`（六颗里五颗 **40**、Twitch 那颗 **38**）。</param>
        /// <remarks>🆕 **2026-10-19（`A1181`）**：自适应 = 原版那一颗 `Button Text` 逐颗实读
        /// `min **12**` · `max = **m_fontSize**`（40，Twitch 那颗 38）· `base **12**` · `折行 **0**`
        /// ⇒ 第 11 个实参 `autoMaxPx` 由调用点给（原版它**恒等于**那一颗的 `m_fontSize`）。
        /// ⚠️ 折行 = 0 ⇒ `wrapPx` 传 0；自适应框宽取 `txtRect`（= 原版 `Button Text` 的矩形，逐颗实读）。</remarks>
        Transform AccountBigButton(Transform parent, string name, float x1, float y1, float x2, float y2,
                                   Color tint, string key, string origEn, PxRect txtRect, Action onClick,
                                   float? fontPx, float autoMaxPx)
        {
            var n = Node(parent, name, x1, y1, x2, y2);
            var bg = Rect(n, "bg", x1, y1, x2, y2, ArtButton, QContent, tint, true);
            var lb = Text(n, "Button Text", AcTerm(key, origEn), txtRect.x1, txtRect.x2, txtRect.y1, txtRect.y2,
                          fontPx.HasValue ? fontPx.Value : AcBtnFontPx, Color.white, QText,
                          null, 0f, 12f, autoMaxPx, 12f, 44f, 12f);   // B106_W15：小屏档 44/12（§3·11 大钮 Button Text）
            OnLangText(lb, () => AcTerm(key, origEn));
            Hit(n, "Hit", x1, y1, x2, y2, QOverlay, onClick, bg, ArtButton);
            return n;
        }

        /// <summary>Twitch 那条外链**没有**可用的常量 URL —— 原版是运行时用玩家存档拼出来的
        /// （`AccountTab__OnSetup.c` 末尾那条 5 段 `System.String.Concat`）⇒ 我们**不打开**它，只记日志。
        /// ⛔ 别顺手编一条 `twitch.tv/warpforge`（那是「把查不到写成猜测」）。</summary>
        const string TwitchUrlNote = " | Twitch link: the original builds it at runtime from the player profile "
                                   + "(5-part string concat) - no constant URL exists locally, so we do NOT open one";

        /// <summary>外链钮那一下（`UrlButton` 的等价物）。**批处理里不真开浏览器**（那会在自检机上弹窗口）；
        /// 交互时走 `Application.OpenURL`。
        /// <para>⚠️ `Application.OpenURL` 是本件**唯一一个对外动作** —— 判据 = 原版那颗 `UrlButton`
        /// （`AccountTab__OnSetup.c` 里逐颗 `UrlButton__Initialize(button, url)`），URL 取自
        /// `d:/2/tools/il2cpp_out/stringliteral.json`（五条逐条命中）。</para></summary>
        void AccountOpenUrl(string what, string url)
        {
            Debug.Log($"[Settings] 账号页外链钮「{what}」→ {url}");
            if (Application.isBatchMode)
            {
                Debug.LogWarning("[Settings] `Application.isBatchMode` ⇒ **不真开浏览器**（自检机上弹窗口没有任何意义）"
                               + " —— 这一句是**有意**的偏离，已写进报告。");
                return;
            }
            Application.OpenURL(url);
        }

        /// <summary>账户页/登录窗动态错误行统一写入口（会话441 B1 · 实拍发现）：官方长文案会折成两行，
        /// `SetText` 后必须重新落「逐行左对齐 + 块左沿锚点」—— 否则多行按默认居中，首行冲出弹窗左边界（实拍 35 号图）。</summary>
        void ShowAccountErrorText(string msg)
        {
            if (_acError == null) return;
            _acError.SetText(msg ?? "");
            _acError.SetAlignLeft(); _acError.ForceRelayout();
            AlignLeft(_acError, new PxRect(AcErrL, AcErrT, AcErrR, AcErrB));
        }
        void ShowLoginErrorText(string msg)
        {
            if (_lwError == null) return;
            _lwError.SetText(msg ?? "");
            _lwError.SetAlignLeft(); _lwError.ForceRelayout();
            AlignLeft(_lwError, new PxRect(LwErrL, LwErrBoxT, LwErrR, LwErrBoxB));
        }

        /// <summary>账户页错误行写一条官方词条（原版 Error Message 只显示官方译文本身，无自拟前缀）。</summary>
        void AccountShowError(string termKey)
        {
            string msg = Loc.T(termKey);
            if (_acError != null) _acError.SetColor(AcErrColor);
            ShowAccountErrorText(msg);
            Debug.LogWarning("[Settings] 账户页错误行 = " + msg + "（官方词条 " + termKey + "）");
        }

        /// <summary>账户页 Reset Password：原版 LoginWithEmailHelper.ResetPassword（Trim → IsValidEmail → 等待/官方错误）。</summary>
        void AccountResetPassword()
        {
            ShowAccountErrorText("");
            string em = (_acEmail != null ? _acEmail.Text : "").Trim();
            if (!AccountIsValidEmail(em)) { AccountShowError(AcTermInvalidEmail); return; }
            // 🔶 自己设计（非原版）：有效邮箱在原版会等待并最终弹 ResetEmailSent；离线无 PlayFab，不谎称已发信。
            AccountShowError(AcTermPlayfabOffline);
        }

        void AccountTwitchHiddenLog()
        {
            Debug.Log("[Settings] Twitch Button 原版恒隐藏（URL 运行时由服务器会话拼出；离线不打开）：" + TwitchUrlNote);
        }

        /// <summary>页内 Register Button：原版 AccountTab.Register（清错 → IsValidEmail → 密码长度 → RegisterToPlayFab）。
        /// 离线替身只复现校验与失败回包（🔶）：⛔ 不写 AccountState、不写盘、不 Refresh 成已登录、不弹订阅窗。</summary>
        public void AccountRegister()
        {
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：仅当可选自建云开关打开且配置有效时走自建云注册；默认关 ⇒ 下面旧离线路径逐字不动。
            if (SocialCloudRuntime.Enabled) { CloudAccountRegister(); return; }
            string em = _acEmail != null ? _acEmail.Text : "";
            string pw = _acPwd != null ? _acPwd.Text : "";
            ShowAccountErrorText("");   // 原版 Register 第一句 errorMessage.text = ""
            if (!AccountIsValidEmail(em)) { AccountShowError(AcTermInvalidEmail); return; }
            if (string.IsNullOrEmpty(pw) || pw.Length < 6) { AccountShowError(AcTermInvalidPassword); return; }
            // 🔶 自己设计（非原版）：校验通过后原版打服务器；离线只落官方「连接服务器错误」失败态。
            AccountShowError(AcTermPlayfabOffline);
        }

        /// <summary>`Switch Account Button` / `Unregistered Buttons` 里那颗 `Login Button ` 点下去 =
        /// **把登录弹窗亮起来**（判据 = `AccountTab__SwitchAccount.c`）。</summary>
        public void ShowLoginWindow()
        {
            if (_loginWindow == null) { Debug.LogWarning("[Settings] 登录弹窗不在树上（`OpenTab` 没建到账号页？）—— 不静默"); return; }
            // 照原版 `BasicLoginWithEmailWindow__Open.c`：两颗输入框清空、错误块关掉、关窗钮恢复可交互
            // 🆕 B106_W15：原版 `Open()` 还做三件 —— 关掉 `Animated Loading Image`（`+0xa0 SetActive(0)`）、
            //   两颗输入框恢复可编辑、那颗 `Login Button` 按长度闸重算（刚打开两格空 ⇒ 不可点）。
            _lwWaiting = false; _loginWaitTimer = 0f;
            if (_lwLoading != null) _lwLoading.gameObject.SetActive(false);
            if (_lwEmail != null) _lwEmail.SetInteractable(true);
            if (_lwPwd != null) _lwPwd.SetInteractable(true);
            if (_lwEmail != null) _lwEmail.SetText("");
            if (_lwPwd != null) _lwPwd.SetText("");
            if (_lwError != null) _lwError.SetColor(AcErrColor);
            ShowLoginErrorText("");
            if (_lwErrorBox != null) _lwErrorBox.gameObject.SetActive(false);
            _loginWindow.gameObject.SetActive(true);
            CheckLoginButtonState();
            Debug.Log("[Settings] 账号页：开 `Login Window`（原版 `Switch Account` 走的就是这一条）");
        }

        /// <summary>关掉登录弹窗（那颗绿关窗钮 / `ESC`）。</summary>
        public void HideLoginWindow()
        {
            if (_loginWindow == null || !_loginWindow.gameObject.activeSelf) return;
            _loginWindow.gameObject.SetActive(false);
            _lwWaiting = false; _loginWaitTimer = 0f;   // B106_W15：关掉弹窗 ⇒ 等待态作废（原版那棵子树整棵关）
            Debug.Log("[Settings] 账号页：关 `Login Window`");
        }

        /// <summary>登录窗错误行（原版失败回调 A5 / helper 同步校验失败）：红字官方词条、藏齿轮、按钮按长度闸恢复、窗不关。
        /// 🔶 自己设计（非原版）只替身「服务器那一跳」；可见状态是原版失败分支的等价结果。</summary>
        void LoginShowError(string termKey)
        {
            _lwWaiting = false; _loginWaitTimer = 0f;
            if (_lwLoading != null) _lwLoading.gameObject.SetActive(false);
            if (_lwEmail != null) _lwEmail.SetInteractable(true);
            if (_lwPwd != null) _lwPwd.SetInteractable(true);
            if (_lwErrorBox != null) _lwErrorBox.gameObject.SetActive(true);
            string msg = Loc.T(termKey);
            if (_lwError != null) _lwError.SetColor(Color.red);
            ShowLoginErrorText(msg);
            CheckLoginButtonState();
            Debug.LogWarning("[Settings] 登录窗错误行 = " + msg + "（官方词条 " + termKey + "）；窗保持打开，未写账号态");
        }

        /// <summary>弹窗里那颗 `Login Button `：= 原版 BasicLoginWithEmailWindow.LoginButtonClick → LoginWithEmailHelper.Login。
        /// 先按原版校验（Trim → IsValidEmail → 密码 <6），合法才进白字等待态；离线结果见 FinishLoginWaiting。</summary>
        public void LoginWindowSubmit()
        {
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：自建云开启时 `_lwEmail` 当账号名用，走 `SocialCloudRuntime.Login`；默认关 ⇒ 旧离线路径逐字不动。
            if (SocialCloudRuntime.Enabled) { CloudLoginSubmit(); return; }
            if (_lwWaiting)
            {
                Debug.Log("[Settings] 登录请求等待中 ⇒ 这一次点击忽略（原版那颗钮此时 `interactable = false`）");
                return;
            }
            string em = (_lwEmail != null ? _lwEmail.Text : "").Trim();   // 原版 helper 第一句 Trim
            string pw = _lwPwd != null ? _lwPwd.Text : "";
            if (!AccountIsValidEmail(em)) { LoginShowError(AcTermInvalidEmail); return; }
            if (string.IsNullOrEmpty(pw) || pw.Length < 6) { LoginShowError(AcTermInvalidPassword); return; }
            BeginLoginWaiting();
        }

        /// <summary>登录弹窗里的 Forgot Password（原版隐藏 _lwError → helper.ResetPassword）。
        /// 无效邮箱 → 本窗错误行 InvalidEmailAddress；有效 → 离线替身给官方连接失败（⛔ 不谎称 ResetEmailSent）。</summary>
        void LoginForgotPassword()
        {
            if (_lwWaiting) return;
            string em = (_lwEmail != null ? _lwEmail.Text : "").Trim();
            if (!AccountIsValidEmail(em)) { LoginShowError(AcTermInvalidEmail); return; }
            LoginShowError(AcTermPlayfabOffline);
        }

        /// <summary>登出（原版按钮恒隐藏且走服务器）。离线只复位自检注入的内存态，不显示自拟说明。</summary>
        public void AccountLogout()
        {
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：自建云开启 ⇒ 登出云会话 + 清云在线内存态回离线游客；默认关 ⇒ 旧路径逐字不动。
            if (SocialCloudRuntime.Enabled || (AccountGuestPolicy.Active && AccountIdentityStore.IsLoggedIn)) { CloudAccountLogout(); return; }
            AccountState.SignOut();
            RefreshAccount();
            Debug.Log("[Settings] 账号页 Logout：原版按钮恒隐藏且走服务器；离线只复位测试注入态");
        }

        // ============================================================ 🆕 B106_W15（2026-10-31）登录弹窗：长度闸 + 等待态
        //
        // 判据（逐句实读 `d:/2/tools/decomp_full/`）：
        //   · 长度闸 = `BasicLoginWithEmailWindow__EmailInputChanged.c`（`*(bool*)(this+0xa8) = 4 < email.Length`）
        //             + `__PasswordInputChanged.c`（`*(bool*)(this+0xa9) = 5 < password.Length`）
        //             + `__CheckLoginButtonState.c`（`loginButton.interactable = emailValid && passwordValid`）；
        //             两颗输入框的 `onValueChanged` 各挂一条（`Open()` 里 `UnityEvent<bool>.AddListener`）；
        //   · 等待态 = `__LoginButtonClick.c`：`set_interactable(loginButton, 0)` → 错误行 `set_text(TryingToLogin)`
        //             → `SetActive(错误行 GameObject, 1)` → `SetActive(+0xa0 Animated Loading Image, 1)` → 打服务器；
        //             还有一句 `ChatPreviewMessage.Enable(…, 0)`（那是聊天预览那条**无关**的副作用，本地无对应物）；
        //   · 收尾 = 回调 A6（成功 ⇒ 关窗）/ A5（失败 ⇒ 错误行染红 + 关等待态）。
        // 🔶 自己设计（非原版）：离线无 PlayFab ⇒ 收尾走原版失败回调 A5 的等价落法（红字官方 ServiceUnavailable +
        //    藏齿轮 + 按钮恢复 + 窗不关 + AccountState 不写）。⛔ 不模拟成功、不关窗、不写账号。

        /// <summary>那颗 `Login Button` 今天该不该可点 —— 原版 `CheckLoginButtonState` 的算式
        /// （`email.Length > 4` ∧ `password.Length > 5`）。</summary>
        public bool LoginButtonEnabled
        {
            get
            {
                // 🆕 会话462 · 原版离线 PC（OFF227/ServerLinkProbe 三后置 + Open 后置）：登录钮恒亮，打开空输入也可点；
                //   真正校验在 CloudLoginSubmit 点击后做（缺名字/太短等给出中文提示），等待/在途由 _lwWaiting/_cloudLoginInFlight 另行禁用。
                if (AccountGuestPolicy.Active) return true;
                int el = _lwEmail != null ? _lwEmail.Text.Length : 0;
                int pl = _lwPwd != null ? _lwPwd.Text.Length : 0;
                // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：自建云开启时第一格是「账号名」不是邮箱 ⇒ 长度闸按 AccountStore 规则
                //   （去首尾空白后 ≥2 字符 ∧ 密码 ≥6 位；上限 20 由提交时校验并写下限提示，与原版「长度闸只挡太短、格式提交时校」同形）。默认关 ⇒ 原版 `el > 4 && pl > 5` 逐字不变。
                if (SocialCloudRuntime.Enabled)
                {
                    string nm = _lwEmail != null ? _lwEmail.Text.Trim() : "";
                    return nm.Length >= CloudAccountNameMin && pl >= CloudPasswordMin;
                }
                return el > 4 && pl > 5;
            }
        }

        /// <summary>= 原版 `CheckLoginButtonState()`：把上面那个算式落到那颗钮的 `interactable` 上。</summary>
        public void CheckLoginButtonState()
        {
            // 🔴 等待态期间**恒不可点**（原版等待态那句 `set_interactable(false)` 之后不会再被输入回调拉回来；
            //   我们这里输入框改文本后仍会走本函数 ⇒ 用 `_lwWaiting` 兜住）。
            if (_lwLoginBtnWb != null) _lwLoginBtnWb.Interactable = !_lwWaiting && LoginButtonEnabled;
        }

        /// <summary>🔶 自己设计（非原版）：等待态的**停留时长**。
        /// 原版这一档的长度 = 服务器 RTT（`LoginWithEmailHelper.Login` 的回调才收尾）⇒ 判据在远端，
        /// 关服后本地永远拿不到。我们本地模拟没有真实 RTT ⇒ 取一个「看得见但不烦人」的固定值。
        /// **只有时长是自定的，状态机本身（钮禁用 / 错误行 / 加载图）照原版**。· 调度台 2026-10-31 裁定</summary>
        const float LoginWaitSeconds = 0.6f;

        /// <summary>= 原版 `BasicLoginWithEmailWindow.LoginButtonClick` 前半段（`:84-102`）：
        /// 钮置不可交互 · 错误块亮起 · 那行字换成 `MainMenu/Login/TryingToLogin` · `Animated Loading Image` 亮。
        /// <para>⚠️ 原版那句 `EventSystemController.Toggle(false)`（禁输入）在本工程没有对应物 ⇒ 等价物 =
        /// **两颗输入框也置不可交互**（同一效果：等待期间编不了）。</para></summary>
        void BeginLoginWaiting()
        {
            _lwWaiting = true;
            _loginWaitTimer = LoginWaitSeconds;
            if (_lwLoginBtnWb != null) _lwLoginBtnWb.Interactable = false;
            if (_lwEmail != null) _lwEmail.SetInteractable(false);
            if (_lwPwd != null) _lwPwd.SetInteractable(false);
            if (_lwErrorBox != null) _lwErrorBox.gameObject.SetActive(true);
            // 官方 I2：`MainMenu/Login/TryingToLogin` = en "Logging in" / zh "登录中"（`官方本地化_en+zh-CN.json`）
            // 原版 LoginButtonClick：错误行先染白再写 Logging in（失败回调才染红）。
            if (_lwError != null) _lwError.SetColor(Color.white);
            ShowLoginErrorText(Loc.T("MainMenu/Login/TryingToLogin"));
            if (_lwLoading != null) _lwLoading.gameObject.SetActive(true);
            Debug.Log("[Settings] 登录：进入等待态（= 原版 `waitingResponseObject` 那一档）");
        }

        /// <summary>收尾 = 原版失败回调 A5 的等价落法（🔶 离线无 PlayFab）：红字官方连接失败、藏齿轮、按钮恢复、窗保持打开。
        /// ⛔ 不调用 AccountState.SignIn、不关窗、不 RefreshAccount、不写 PlayerPrefs。</summary>
        void FinishLoginWaiting()
        {
            _lwWaiting = false;
            _loginWaitTimer = 0f;
            LoginShowError(AcTermPlayfabOffline);
        }

        /// <summary>每帧推进等待态（`Update` 里调）。⚠️ 批处理 `Update` 不跑 ⇒ 自检走 <see cref="PumpLoginWaitForTest"/>。</summary>
        void TickLoginWait(float dt)
        {
            if (!_lwWaiting) return;
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：自建云登录在途 ⇒ 等待时长由真实回调决定，⛔ 不走离线 0.6s 固定收尾、不扣倒计时。
            //   默认关时 `_cloudLoginInFlight` 恒 false ⇒ 旧离线行为逐字不变。
            if (_cloudLoginInFlight) return;
            if (!LoginWindowOpen) { _lwWaiting = false; _loginWaitTimer = 0f; return; }
            _loginWaitTimer -= dt;
            if (_loginWaitTimer <= 0f) FinishLoginWaiting();
        }

        /// <summary>自检用：**按帧推进** `dt` 秒（= 原版跑了这么多秒）。⚠️ 断言要自己断「推进 N 秒后收尾」。</summary>
        public void PumpLoginWaitForTest(float dt) { TickLoginWait(dt); }
        /// <summary>自检用：现在是不是等待态（原版 `waitingResponseObject` 那一档）。</summary>
        public bool LoginWaitingForTest { get { return _lwWaiting; } }
        /// <summary>自检用：那颗 `Login Button` 的 `interactable`（null 钮 ⇒ 恒 `false` + 出声）。</summary>
        public bool LoginButtonInteractableForTest { get { return _lwLoginBtnWb != null && _lwLoginBtnWb.Interactable; } }
        /// <summary>自检用：等待态那行字（原版 `ErrorMensajeContainer > Error Message`）。</summary>
        public string LoginWaitingTextForTest { get { return _lwError != null ? _lwError.Text : null; } }
        /// <summary>自检用：`Animated Loading Image` 那颗节点（null ⇒ 没建出来 —— 断言先断前提）。</summary>
        public Transform LoginLoadingForTest { get { return _lwLoading; } }

        /// <summary>把「层 × 出现条件」那六条开关照原版 `AccountTab__Refresh.c` 摆一遍。
        /// 🔴 **原版那 6 颗开关**（另有**两颗输入框**的文本与 `interactable` —— 那正是原版 `Refresh` 登录态那一支做的）：`Delete` / `Twitch` / `Login Window` / `Player Id` 原版**一个字都不碰**
        /// ⇒ 停在 prefab 值（`Delete` 是 1 且再按平台档、`Player Id` 是 0）。⛔ 别「顺手」把它们也按登录态开关
        /// —— 那会与「原版等于没有这条行为」冲突（铁律 10 第 2 条：判据是那张表，不是我们的直觉）。
        /// 🔶 自己设计（非原版 · 服务器相关 · 会话454）：原版 `Logout` 也恒关（`Refresh` 不碰）；这里**只**在自有云已启用且云在线时点亮它，
        /// 作为退出自有云会话的可见入口（原版已建钮、原版词条/几何原样）。默认关 / 离线 / 仅本地 `SignIn` 自检注入 ⇒ 该条件恒 false，仍照原版隐藏。</summary>
        public void RefreshAccount()
        {
            bool on = AccountState.Registered;
            SetAct(_acRegisterBtn, !on);      // `Refresh.c:26`（`+0x30` = registerButton）
            SetAct(_acULoginBtn, false);      // `:30`（`+0x38`）—— 恒关
            SetAct(_acSwitchBtn, true);       // `:34`（`+0x48`）—— 恒开
            SetAct(_acResetBtn, on);          // `:38`（`+0x50`）
            SetAct(_acForgotBtn, false);      // `:43`（`+0x58`）—— 恒关
            // 🆕 会话462 · 照安卓离线（accounts.js hideNewsletter）：真实 Player 两态都隐藏「订阅新闻通讯」；Editor 旧宿主保持原版开关。
            bool showNews = on && !AccountGuestPolicy.Active;
            SetAct(_acNewsBtn, showNews);     // `:48`（`+0x88`）
            // 🔶 自己设计（非原版 · 服务器相关 · 会话454）：仅自有云在线时点亮原版预建的 `Logout Button`；云登出后 `IsCloudOnline=false` ⇒ 本条把它关回。
            SetAct(_acLogoutBtn, AccountCloudLogoutVisible);
            // 🔴 B106_W15（2026-10-31）· 判据 = `AccountTab__Refresh.c` 登录态那一支（逐句实读）：
            //   密码框 `set_text("**********")`（固定 10 颗星，值出自 `all_strings.txt:10466`）· 邮箱框回填 ·
            //   **两颗都 `set_interactable(false)`**（`+0x70` email / `+0x78` password）⇒ 登录后不可编辑。
            if (_acEmail != null) _acEmail.SetText(on ? AccountState.Email : "");
            if (_acPwd != null) _acPwd.SetText(on ? "**********" : "");
            if (_acEmail != null) _acEmail.SetInteractable(!on);
            if (_acPwd != null) _acPwd.SetInteractable(!on);
            // 🆕 会话462 · 照安卓离线 accounts.js applyConnLabel：清掉旧临时信息后，把常驻红字短句写进原版 errorMessage 行
            //   （账号态「已连接服务器」/ 游客「未连接服务器」；#EB382E）。刷新清空不能再把状态抹掉；真错误/成功提示只在当次临时覆盖。
            if (AccountGuestPolicy.Active) ApplyAccountConnectionHint(); else ShowAccountErrorText("");
            if (_acPid != null) _acPid.SetText(AcPidPrefix + AccountState.PlayerId);
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453）：云在线时记一条明确日志（只含服务端名/pid，不含密码/令牌）；默认关 ⇒ 旧日志逐字不变。
            if (AccountState.IsCloudOnline) Debug.Log($"[Settings][SocialCloud] 🔶 账号页刷新：自有云在线 name={AccountState.Email} pid={AccountState.PlayerId}（登录版式复用原版已登录那一支；Logout 钮={(_acLogoutBtn != null && _acLogoutBtn.gameObject.activeSelf ? "显示" : "隐藏")}）");
            else Debug.Log($"[Settings] 账号页刷新：登录态 = {on}" + (AccountGuestPolicy.Active ? $"（产品身份 {AccountIdentityStore.ActiveKey}）" : "（仅自检注入态；生产路径恒未登录）"));
            MaybeShowNewsletterPopup(showNews);
        }

        static void SetAct(Transform t, bool on) { if (t != null) t.gameObject.SetActive(on); }

        // ============================================================ 页 4：支持（原版 `Support Tab`，🆕 A1183）
        //
        // 判据（逐值出处）= 本文件 `Sp*` 常量那一段的头部注释（**层 × 出现条件**表全文在那里）：
        //   · **几何** = `python 工具/menu_rect.py bundle_menus_assets_all "Support Tab" --depth 4
        //     --no-ancestor-scale`（未缩放帧 = 设计 px）；
        //   · **组件 / 词条 / 颜色 / 字号 / 对齐** = `python -I d:/tmp/wf_w4probe/w4probe.py
        //     bundle_menus_assets_all "Support Tab" 4`（逐颗 MB 原字段）；
        //   · **显隐** = 全量反编译 `SupportTab__OnSetup.c` + `PlatformBasedComponents__{Start,DisplayPlatform}.c`；
        //   · **词条** = 每颗 TMP 上那颗 `Localize.mTerm` 的原文（九条）⇒ 走本窗两步漏斗 `Term`。
        //
        // 🔴 **哪一半是本地模拟**（本仓红线：不许静默失败）：原版四颗 `UrlButton` 走**真外链**、
        //   那颗 `Support Button` 走 `HelpshiftManager.ShowFAQ`（**服务器 SDK**）—— 我们：
        //   · 三条打开**语义对得上**的 URL（`SpFaqUrl` / `SpContactUrl` / `SpPrivacyUrl`），
        //     批处理下**不真开浏览器**（同 `AccountOpenUrl`，那会在自检机上弹窗口）；
        //   · `Terms of Service` —— 🔴 **原版恒关**（`GameStaticData.TermsOfServiceUrl` 在静态构造里被赋 `null`
        //     ⇒ `SetActive(false)`，判据 → `BuildSupportPage` ⑧·a）：**我们照此也把它关掉**，
        //     所以那一下的处理器（`SpTermsNoUrl`）**跑到就等于出了问题**，它只出声；
        //     ⛔ 原来这里写的是「那条 URL **本地查不到** ⇒ 只出声、不打开」——**理由错了**（铁律 5 就地更正）。
        //   · `Support Button` = 服务器 SDK ⇒ 只出声（`SpLocalNote`）；而它 **PC 档本来就关着**。
        Transform BuildSupportPage(Transform area)
        {
            var page = Node(area, "Support Tab", TabsL, TabsT, TabsR, TabsB);

            // ① 页标题（原版 `Support Tab > Tab Title`：TMP `'Support'` · **fs55** · `Left/Capline` ·
            //    自适应 **4 / 55 / 55** · `折行 1` —— 与 General / Media / Graphics 三页**同档**，
            //    ⚠️ 与 `Account` 那页的下限 10 **不同**，逐颗实读）。
            var title = PageTitle(page, Term(lkSupTitle, "Support"), SpTitleAutoMinPx);
            OnLangText(title, () => Term(lkSupTitle, "Support"));

            // ② `Faq Text`（**PC 档亮**）—— 这一行与下面那颗 `Faq Button` 是一组
            var faqText = SpText(page, "Faq Text", lkSupFaqText,
                                 "Questions about the game? Visit the Frequent Asked Questions",
                                 SpFaqTextL, SpFaqTextT, SpFaqTextR, SpFaqTextB, 1, 15f, 35f, 36f, 42f, 10f, 15f);   // B106_W15：小屏档 42/10；🔴 B141-W13：`m_lineSpacing = 15`（原版 prefab 实读）

            // ③ `Faq Button`（`UrlButton` → FAQ 那条 URL；`External Link Icon` 是它的子件）
            var faqBtn = SpUrlButton(page, "Faq Button", SpFaqBtnL, SpFaqBtnT, SpFaqBtnR, SpFaqBtnB,
                                     lkSupFaqBtn, "FAQ", new PxRect(SpTxtFaqL, SpTxtFaqT, SpTxtFaqR, SpTxtFaqB),
                                     new PxRect(SpIconFaqL, SpIconFaqT, SpIconFaqR, SpIconFaqB), BtnGreen,
                                     () => SpOpenUrl("FAQ", SpFaqUrl));

            // ④ `Contact Text`（PC 档亮）
            var contactText = SpText(page, "Contact Text", lkSupMidText, "Do you need help from us?",
                                     SpContactTextL, SpContactTextT, SpContactTextR, SpContactTextB, 1, 29f, 35f, 36f, 42f, 10f);   // B106_W15：小屏档 42/10

            // ⑤ `Contact Button`（`UrlButton` → contact-us 那条 URL）
            var contactBtn = SpUrlButton(page, "Contact Button", SpContactBtnL, SpContactBtnT, SpContactBtnR, SpContactBtnB,
                                         lkSupContactBtn, "Contact",
                                         new PxRect(SpTxtContactL, SpTxtContactT, SpTxtContactR, SpTxtContactB),
                                         new PxRect(SpIconFaqL, SpIconContactT, SpIconFaqR, SpIconContactT + 31.53f),
                                         BtnGreen, () => SpOpenUrl("Contact", SpContactUrl));

            // ⑥ `Support Button`（**PC 档灭、mobile 档亮**；`SupportTab__OnSetup.c` 给它挂 `OnClickSupport`
            //    → `HelpshiftManager.ShowFAQ`，**没有** `UrlButton` ⇒ 它不吃 URL、吃的是那颗 SDK）。
            //    ⚠️ 它与 `Faq Button` **几乎同一块矩形**（只差 0.74）—— 原版就是靠平台档错开这两颗，
            //    我们照抄那条显隐（⛔ 别「看着重叠就挪一个位置」）。
            var supportBtn = SpUrlButton(page, "Support Button", SpSupportBtnL, SpSupportBtnT, SpSupportBtnR, SpSupportBtnB,
                                         lkSupTitle, "Support",
                                         new PxRect(SpTxtSupportL, SpTxtSupportT, SpTxtSupportR, SpTxtSupportB),
                                         null, BtnGreen, () => SpLocalNote("Support Button"));

            // ⑦ `Email Text`（PC 档亮；`ContactText` 那条键与 mobile 那颗**共用**）
            var emailText = SpText(page, "Email Text", lkSupContactTxt,
                                   "You can also contact us at support@everguild.com\nWe'll do our best to help you!",
                                   SpEmailTextL, SpEmailTextT, SpEmailTextR, SpEmailTextB, 1, 18f, 35f, 36f, 45f, 10f, 0f, 25f, true);   // B106_W15：小屏档 45/10（§3·11 `Email Text`）· ✅ 已复刻（2026-11-05 · B144-C · `m_paragraphSpacing 25` + `V=Top(256)`，判据 B131 UI 六#10）

            // ⑧ `bottom links`（HLG 排的两棵；**三档平台组都是 1** ⇒ 恒亮）
            //    ⚠️ 本工程不实现 LayoutGroup ⇒ 照布局跑之后的设计绝对值摆（= 原版的设计意图），
            //    与账号页 `Social Media Links` 那几组同一条做法。
            {
                var links = Node(page, "bottom links", SpLinksL, SpLinksT, SpLinksR, SpLinksB);

                // ⑧·a `Terms of Service`（`EverguildButton` 的 `m_TargetGraphic` = **它自己那颗 TMP**
                //   ⇒ `m_Transition = 1`(ColorTint)、**没有底图**、**不换图**）。
                //   🔴 **2026-10-10（`A1209`）就地更正（铁律 5）**：这里原来写「显隐**本地判不了**、
                //   停在出厂值 1 + PC 档 1」—— **错了：判据本地就能定死，而且原版【恒关】**：
                //   `SupportTab__OnSetup.c` 末尾那句是
                //     `SetActive(TOS, *(*(DAT_18427be00 + 0xb8) + 0x70) != 0)`
                //   而 `DAT_18427be00` = `GameStaticData` 的 `Il2CppClass*`、`+0xb8` 是 `static_fields`
                //   ⇒ 读的静态字段偏移 **`0x70`** = `GameStaticData.TermsOfServiceUrl`
                //   （`dump.cs:119411` 的字段表：`public static readonly string TermsOfServiceUrl; // 0x70`），
                //   而 **`GameStaticData__.cctor.c:147` 在静态构造里把它显式写成 `0`**
                //   （全仓 grep 逐条核过：往这个偏移写 `GameStaticData` 的**只有 cctor 这一处**；
                //    它又是 `static readonly` ⇒ C# 语义上只能由静态构造 / 字段初始化器赋值）
                //   ⇒ **原版运行期恒为 `SetActive(false)`**。
                //   `OnSetup` 确实会被调：`SupportTab` 覆写的是 `protected override void OnSetup()`
                //   （`dump.cs:88806`，虚方法槽）⇒ `.c` 里找不到调用点是正常的。
                //   判据全文 → `资料/普查产出_第十会话/R4_布局刻度族查实.md` §四（含字段表 / cctor 那两句原样）。
                //   ⛔ **只关这一颗** —— 同层 `Privacy Policy` **不在**这个判据里（它 `Initialize` 的是另一个
                //   静态字段），⛔ 别顺手把它一起关掉。
                //   ⛔ **结构照原样留着**（节点 / 图标 / 那行字 / 命中区都建、只把整棵关掉）——
                //   与 `Support Button` 那几颗「按档关」同一条做法：哪天判据变了（比如原版真发了 URL），
                //   去掉下面那一句即可，⛔ 不删件。
                var terms = Node(links, "Terms of Service", SpTermsL, SpTermsT, SpTermsR, SpTermsB);
                SpIcon(terms, "External Link Icon", SpTermIconL, SpTermIconT, SpTermIconR, SpTermIconB);
                var termsLb = SpText(terms, "Terms of Service Text", lkSupTerms, "Terms of Service",
                       SpTermsTxtL, SpTermsT, SpTermsTxtR, SpTermsB, 1, 29f, 35f, 36f, 44f, 10f);   // B106_W15：小屏档 44/10（§3·11）
                Hit(terms, "Hit", SpTermsL, SpTermsT, SpTermsR, SpTermsB, QOverlay,
                    () => SpTermsNoUrl()); if (termsLb != null) termsLb.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 的 `Terms of Service Text < Terms of Service` 那颗 TMP `m_fontStyle = 4`）
                SetAct(terms, false);        // 🔴 原版恒关（判据见上）；⛔ 删不得 —— 见 ⑩ 那条 log

                // ⑧·b `Privacy Policy`（容器 → `External Link Icon` + `Privacy Policy Button`）
                var priv = Node(links, "Privacy Policy", SpPrivacyL, SpPrivacyT, SpPrivacyR, SpPrivacyB);
                SpIcon(priv, "External Link Icon", SpPrivIconL, SpTermIconT, SpPrivIconR, SpTermIconB);
                // 🔴 这一颗的 `Image.m_Color.a = 0`（原版原文，见 `SpPrivacyTint`）⇒ 底盘**透明**，
                //   画面上只有那行字。⛔ 别给它一个实心绿底。
                // ⚠️ `m_PreserveAspect = 1`（与上面那三颗 PA=0 **不是同一档**，逐颗实读）。
                SpUrlButton(priv, "Privacy Policy Button", SpPrivacyBtnL, SpPrivacyT, SpPrivacyR, SpPrivacyB,
                            lkSupPrivacy, "Privacy Policy",
                            new PxRect(SpPrivacyTxtL, SpPrivacyTxtT, SpPrivacyTxtR, SpPrivacyTxtB),
                            null, SpPrivacyTint, () => SpOpenUrl("Privacy Policy", SpPrivacyUrl), keepAspect: true, underlineText: true);   // ✅ 已复刻（2026-11-04 · B142-E5 · 原版 `Button Text < Privacy Policy Button` 那颗 TMP `m_fontStyle = 4`）
            }

            // ⑨ 两颗 **mobile 专用**的行（**PC 档灭**；`android`/`iOS` 才亮）—— 照原版建 + 照原版关。
            var faqMob = SpText(page, "Faq Text Mobile", lkSupFaqMob,
                                "Questions about the game? Check out the Frequent Asked Questions or contact Support",
                                SpFaqTextMobL, SpFaqTextMobT, SpFaqTextMobR, SpFaqTextMobB, 1, 15f, 35f, 36f, 42f, 10f, 15f);   // B106_W15：小屏档 42/10；🔴 B141-W13：`m_lineSpacing = 15`（原版 prefab 实读）
            var emailMob = SpText(page, "Email Text Mobile", lkSupContactTxt,
                                  "You can also contact us at support@everguild.com\nWe'll do our best to help you!",
                                  SpEmailTextMobL, SpEmailTextMobT, SpEmailTextMobR, SpEmailTextMobB, 1, 18f, 35f, 36f, 42f, 10f);   // B106_W15：小屏档 42/10（mobile 那两颗）

            // ⑩ **平台档**（`PHY` = 本页 `PlatformBasedComponents` 那颗 MB）—— 逐件按 **PC(20)** 那一组摆。
            //    出处：原版 `PlatformBasedComponents__Start.c` **无条件**只跑 `platformType == 0x14 (= 20 = PC)`
            //    那一组（枚举 `PlatformDisplay { android = 0, iOS = 10, PC = 20 }`，
            //    `Assembly-CSharp/PlatformBasedComponents.cs`）；我们是 PC 游戏 ⇒ 照它落地。
            //    ⛔ **别把这些件删掉或改成别的显隐** —— 它们是原版的 mobile 档，换个平台就该亮（铁律 11）。
            SetAct(faqText != null ? faqText.transform : null, true);
            SetAct(faqBtn, true);
            SetAct(contactText != null ? contactText.transform : null, true);
            SetAct(contactBtn, true);
            SetAct(emailText != null ? emailText.transform : null, true);
            SetAct(supportBtn, false);                       // PC = 0
            SetAct(faqMob != null ? faqMob.transform : null, false);      // PC = 0
            SetAct(emailMob != null ? emailMob.transform : null, false);  // PC = 0
            // （`Tab Title` 与 `bottom links` 这一层**三档平台组都是 1** ⇒ 本块不碰它们 ——
            //   照原版那两组字段原样留着。⚠️ `bottom links` 里那颗 `Terms of Service` 是**另一条轴**关的
            //   （`SupportTab__OnSetup` 里的 URL 判据，**恒 false**）⇒ 它已经在 ⑧·a 就地关掉，
            //   ⛔ 别以为本块「没碰 = 还亮着」。）

            Debug.Log("[Settings] 支持页：按平台档 **PC(20)** 落地（原版 `PlatformBasedComponents__Start.c` "
                    + "就是无条件跑这一档）—— `Support Button` / 两颗 mobile 行在 PC 上关着；"
                    + "🔴 另有一颗**恒关**的：`bottom links > Terms of Service` —— "
                    + "原版 `SupportTab__OnSetup.c` 的 `SetActive(URL != null)` 里那个 URL = "
                    + "`GameStaticData.TermsOfServiceUrl`（静态字段 `+0x70`），"
                    + "而 `GameStaticData__.cctor.c:147` 把它**显式赋成 null** ⇒ 原版跑起来**永远不显示它**；"
                    + "我们照此 `SetActive(false)`（本条的完整判据 → `资料/普查产出_第十会话/"
                    + "R4_布局刻度族查实.md` §四）。");
            return page;
        }

        /// <summary>支持页那几行的**同一套做法**：走本窗唯一那条文字漏斗（字号 35 · 白 · `QText`）
        /// + **左对齐**（原版这几颗逐颗实读 `hAlign` 全是 1 = `Left`）+ 登记语言链（`OnLangText`）。
        /// ⛔ 别直接调 `MenuDraw.Text`（那会漏掉根上那层 0.9，见 `Text` 的 doc）。</summary>
        /// <param name="wrapOn">原版那一颗的折行档：`1` ⇒ 折行开（框宽 = 本格框宽）、`0` ⇒ `NoWrap`。
        /// ⚠️ 传的是**原版字段值**（0/1），不是像素 —— 换算成漏斗的 `wrapPx` 那一步在函数体里。</param>
        Label SpText(Transform p, string n, string key, string en, float l, float t, float r, float b,
                     int wrapOn, float minPx, float maxPx, float basePx, float ssMaxPx = 0f, float ssMinPx = 0f,
                     float lineSpacingPx = 0f, float paragraphSpacingPx = 0f, bool vTop = false)
        {
            float wrap = wrapOn != 0 ? r - l : 0f;
            var lb = Text(p, n, Term(key, en), l, r, t, b, SpFontPx, Color.white, QText,
                          null, wrap, minPx, maxPx, basePx, ssMaxPx, ssMinPx);
            if (lb != null) AlignLeft(lb, new PxRect(l, t, r, b));
            // 🔴 **2026-11-04（`B141-W13` · B138 §4 `4-13`）**：原版这几颗 TMP 的 `m_lineSpacing` 是
            //   **序列化死的**（`Main Menu Settings Window.prefab` 逐颗实读）：只有 `Faq Text` /
            //   `Faq Text Mobile` 是 **15**（单位 = 字体单位，与 `m_fontSize` 同档 ⇒ 原版值直接传）。
            //   ⚠️ 必须排在 `AlignLeft` 之后（`SetLineSpacing` 内部 `ForceRelayout` 重排 mesh）。
            //   ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-13` + prefab `m_lineSpacing = 15`）
            if (lb != null && lineSpacingPx > 0f) MenuDraw.SetLineSpacing(lb, lineSpacingPx); if (lb != null && paragraphSpacingPx > 0f) MenuDraw.SetParagraphSpacing(lb, paragraphSpacingPx); if (lb != null && vTop) MenuDraw.SetVAlign(lb, Label.VAlign.Top, new PxRect(l, t, r, b));   // ✅ 已复刻（2026-11-05 · B144-C · 原版 `Support Tab/Email Text` 的 `m_paragraphSpacing = 25` + `m_VerticalAlignment = 256 (Top)`；`Faq Text` 只走 lineSpacing 15）
            OnLangText(lb, () => Term(key, en));
            return lb;
        }

        /// <summary>支持页那几颗 `External Link Icon`（原版四颗逐颗实读：`Button_External_Link` ·
        /// `m_Type = 0`(Simple) + **`m_PreserveAspect = 1`**）。
        /// ✅ **那张图 2026-10-30 已导进工程**（`B100_F3` A12 → `Resources/Art/ui_menu/Button_External_Link.png`）⇒ 现在走 `Rect` 真画；保留下面的兜底是因为 `Rect` 头一句 `tex == null ⇒ return null` 会让整颗节点建不出来
        /// ⇒ 照本窗同族的兜底写法补一颗**同名空节点**（⛔ 既不静默跳过、也不伪造「有图」）。
        /// 判据与先例 → `ArtExtLink` 那条 doc（与 `A1184` 那六张是同一族「导入路缺口」）。</summary>
        void SpIcon(Transform p, string n, float l, float t, float r, float b)
        {
            var q = Rect(p, n, l, t, r, b, ArtExtLink, QContent, null, true);
            if (q == null) Node(p, n, l, t, r, b);
        }

        /// <summary>支持页那一族外链钮（360×60 / 421×59）的**同一套做法**：底图 `40K_button` + 染色
        /// + 那行字 + （可选）那颗小箭头 + 透明命中区。
        /// <para>🔴 **换图**：原版这几颗的 `m_Transition = 2`(SpriteSwap)、`m_TargetGraphic` = **它自己那颗底图**，
        /// 两个下标解出来就是 `40K_button_hover` / `_pressed`（与别处那一族**同一对**）⇒ 与 `AccountBigButton`
        /// 同一条路（传常态图名，`WindowButton` 的表里就有这一对）。</para>
        /// <para>⚠️ **底图按不按 PA 画是逐颗不同的**（原版实读）：`Faq` / `Contact` / `Support` 三颗
        /// **`m_PreserveAspect = 0`**（拉伸），只有 `Privacy Policy Button` 那颗是 **1** ⇒ 由调用点传。</para>
        /// <param name="tint">底图 `Image.m_Color` 原文色（三颗绿钮 = `BtnGreen`；`Privacy Policy` 那颗
        /// **alpha 是 0**，见 `SpPrivacyTint`）。</param> <param name="underlineText">原版那一颗的 `Button Text` 是否带下划线（`m_fontStyle = 4`）：`Privacy Policy Button` 是，同族另三颗不是。</param>
        Transform SpUrlButton(Transform parent, string name, float x1, float y1, float x2, float y2,
                              string key, string en, PxRect txtRect, PxRect? iconRect, Color tint, Action onClick,
                              bool keepAspect = false, bool underlineText = false)
        {
            var n = Node(parent, name, x1, y1, x2, y2);
            if (iconRect.HasValue)
                SpIcon(n, "External Link Icon", iconRect.Value.x1, iconRect.Value.y1,
                       iconRect.Value.x2, iconRect.Value.y2);
            var bg = Rect(n, "bg", x1, y1, x2, y2, ArtButton, QContent, tint, keepAspect);
            // 那行字（自适应 = 原版逐颗实读 `min 12 / max 35 / base 12` · **折行 0**）
            var lbText = SpText(n, "Button Text", key, en, txtRect.x1, txtRect.y1, txtRect.x2, txtRect.y2, 0, 12f, 35f, 12f, 44f, 12f);   // B106_W15：小屏档 44/12（§3·11 大钮 Button Text）
            Hit(n, "Hit", x1, y1, x2, y2, QOverlay, onClick, bg, ArtButton); if (underlineText && lbText != null) lbText.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 只有 `Privacy Policy Button` 那颗是 `m_fontStyle = 4`，见调用点）
            return n;
        }

        /// <summary>支持页外链钮那一下（原版 `UrlButton.OnClick` 的等价物）。
        /// ⚠️ 形状与账号页那颗 `AccountOpenUrl` **逐字同形**（本仓「两处写同一条规则 = 迟早不一致」⇒
        /// 这里**不另开一套**：批处理下不真开浏览器、交互时才 `Application.OpenURL`）。
        /// 🔴 `Application.OpenURL` 是本页**唯一一个对外动作**；URL 的出处与「按语义对上」这条限定
        /// → `SpFaqUrl` 那段。</summary>
        void SpOpenUrl(string what, string url)
        {
            Debug.Log($"[Settings] 支持页外链钮「{what}」→ {url}");
            if (Application.isBatchMode)
            {
                Debug.LogWarning("[Settings] `Application.isBatchMode` ⇒ **不真开浏览器**（自检机上弹窗口没有任何意义）"
                               + " —— 这一句是**有意**的偏离，已写进报告。");
                return;
            }
            Application.OpenURL(url);
        }

        /// <summary>`Terms of Service` 那一下：🔴 **原版那一颗恒关**（见 `SpTermsUrlNote` 那段）——
        /// 这一句跑到 = 有一颗本该关着的钮亮着。**依旧如实出声、不打开任何东西**
        /// （⛔ 别顺手编一条 `warpforge40k.com/terms` —— 那是「把查不到写成猜测」，本仓金规矩）。</summary>
        void SpTermsNoUrl()
        {
            Debug.LogWarning("[Settings] 支持页「Terms of Service」：" + SpTermsUrlNote);
        }

        /// <summary>`Support Button` 那一下（原版 `SupportTab__OnClickSupport` → `HelpshiftManager.ShowFAQ`）——
        /// **服务器 SDK，我们没有** ⇒ 只出声（形状同账号页那颗 `AccountLocalNote`）。</summary>
        void SpLocalNote(string what)
        {
            Debug.LogWarning($"[Settings] 支持页「{what}」：{SpSdkNote}");
        }

        /// <summary>🆕 **2026-10-19（A1175）登录弹窗**（原版 `Account Tab > Login Window`，1208.58×400）。
        /// <para>🔴 **它长在页子树里**（原版 `RectTransform_-7567295423343788122.json` 的 `m_Father` 就是
        /// `Account Tab` 那颗、`m_FileID = 0` ⇒ **不是外链 prefab**）⇒ 我们照原版套在页子树里、`SetActive` 开关。
        /// ⛔ 不另立一扇 `GameWindow`（那会把「挂在页里」这条原版结构改掉）。</para>
        /// <para>🔴 **分层**：整段用 `QLwDim < QLwPanel < QLwContent < QLwText`，命中区在 `QLwHit`（全部高于本页内容）
        /// —— 见那组常量的 doc。弹窗里那一整块**吃点击**（原版 `Backgroun filler` 的 `m_RaycastTarget=1`、
        /// 面板/在它后面的东西都没处理器 ⇒ 点了**什么都不发生**）⇒ 挂一层 `QLwBlocker`。</para></summary>
        void BuildLoginWindow(Transform page)
        {
            var lw = Node(page, LwNodeName, LwL, LwT, LwR, LwB);
            _loginWindow = lw;
            // ① `Backgroun filler`（**不透明黑、无 sprite** —— 原版那颗 `Image` 的 `m_Color = (0,0,0,1)`）
            Solid(lw, "Backgroun filler", (LwFillL + LwFillR) * 0.5f, (LwFillT + LwFillB) * 0.5f,
                  LwFillR - LwFillL, LwFillB - LwFillT, new Color(0f, 0f, 0f, 1f), QLwDim);
            // ② `Generic Popup Background`（`40k_popup` 九宫格）+ `Mask` + `Background fill`（Tiled · 64 px 一格）
            Nine(lw, "Generic Popup Background", LwL, LwT, LwR, LwB, ArtPopup, PopupTexW, PopupTexH,
                 PopupBorder, QLwPanel, Color.white);
            var mask = Node(lw, "Mask", LwMaskL, LwMaskT, LwMaskR, LwMaskB);
            Tiled(mask, "Background fill", LwMaskL, LwMaskT, LwMaskR, LwMaskB, ArtFill, FillTilePx, QLwFill);
            // 🔴 弹窗那一整块**吃点击**（原版那一圈射线件全都没处理器 ⇒ 点了没反应；压暗层底下那一页也不该被点到）
            MenuDraw.Absorb(lw, "LwBlocker", Screen(LwL, LwT, LwR, LwB), QLwDim, QLwHit);

            // ③ 两颗标签 + 两颗输入框（与页内那两颗同形，只差矩形与 `ppuMul`）
            // 🔴 **A1181**：⚠️ 这两颗**与页内同名的那两颗下限不同**（逐颗实读：弹窗 `EmailText` = `32 / 37 / 37`、
            //   `PasswordText` = `29 / 37 / 37`；页内那两颗都从 **10** 起）—— ⛔ 别按同族一刀切（铁律 5·c）。
            bool lwPlayerName = AccountGuestPolicy.Active;   // 🆕 会话462：登录窗同账户页改「玩家名」
            var lblE = Text(lw, "EmailText", lwPlayerName ? "玩家名" : AcTerm(lkAcEmail, "E-mail"), LwLblL, LwLblR,
                            LwEmailLblT, LwEmailLblT + LwLblH, LwFormFontPx, Color.white, QLwText,
                            null, LwLblR - LwLblL, 32f, 37f, 37f);
            if (lblE != null) AlignLeft(lblE, new PxRect(LwLblL, LwEmailLblT, LwLblR, LwEmailLblT + LwLblH));
            OnLangText(lblE, () => lwPlayerName ? "玩家名" : AcTerm(lkAcEmail, "E-mail"));
            _lwEmail = AcInput.Create(lw, "InputEmail", new PxRect(LwInL, LwEmailInT, LwInR, LwEmailInT + LwInH),
                                      LwInPpuMul, "", QLwContent, QLwText, QLwHit);   // 原版 Placeholder m_text 为空串
            var lblP = Text(lw, "PasswordText", AcTerm(lkAcPassword, "Password"), LwLblL, LwLblR,
                            LwPwdLblT, LwPwdLblT + LwLblH, LwFormFontPx, Color.white, QLwText,
                            null, LwLblR - LwLblL, 29f, 37f, 37f);
            if (lblP != null) AlignLeft(lblP, new PxRect(LwLblL, LwPwdLblT, LwLblR, LwPwdLblT + LwLblH));
            OnLangText(lblP, () => AcTerm(lkAcPassword, "Password"));
            _lwPwd = AcInput.Create(lw, "InputPassword", new PxRect(LwInL, LwPwdInT, LwInR, LwPwdInT + LwInH),
                                    LwInPpuMul, "", QLwContent, QLwText, QLwHit);   // 原版 Placeholder m_text 为空串
            // 🆕 B106_W15：= 原版 `EmailInputChanged` / `PasswordInputChanged` 挂在 `onValueChanged` 上 ——
            //   每改一个字都重算那颗 `Login Button` 的 `interactable`（`email>4` ∧ `password>5`）。
            if (_lwEmail != null) _lwEmail.OnChanged = CheckLoginButtonState;
            if (_lwPwd != null) _lwPwd.OnChanged = CheckLoginButtonState;
            CheckLoginButtonState();   // 初值（两颗空 ⇒ 不可点，= 原版 `Open()` 末尾那次重算）

            // ④ `Forgot Password`（原版 `EverguildButton` + `trans=1` ⇒ 不换图）
            {
                var f = Node(lw, "Forgot Password", LwForgotL, LwForgotT, LwForgotR, LwForgotB);
                var lb = Text(f, "Text", AcTerm(lkAcForgotPwd, "Forgot Password"), LwForgotL, LwForgotR,
                              LwForgotT, LwForgotB, LwLinkFontPx, AcLinkColor, QLwText,
                              null, LwForgotR - LwForgotL, 29f, 32f, 36f);   // 🆕 A1181：原版 `29 / 32 / 36 · 折行 1`
                if (lb != null) AlignRight(lb, new PxRect(LwForgotL, LwForgotT, LwForgotR, LwForgotB)); if (lb != null) lb.SetFontStyle(TMPro.FontStyles.Underline);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 的 `Forgot Password < Login Window` 那颗 TMP `m_fontStyle = 4`）
                OnLangText(lb, () => AcTerm(lkAcForgotPwd, "Forgot Password"));
                Hit(f, "Hit", LwForgotL, LwForgotT, LwForgotR, LwForgotB, QLwHit,
                    LoginForgotPassword);
            }

            // ⑤ `ErrorMensajeContainer`（HLG：左骷髅 + 右错误行）—— **打开时整块关掉**（原版 `Open()` 那句）
            {
                var box = Node(lw, "ErrorMensajeContainer", LwErrBoxL, LwErrBoxT, LwErrBoxR, LwErrBoxB);
                _lwErrorBox = box;
                // `Animated Loading Image`：**那颗骷髅图就长在它自己身上**（照原版 —— 与两颗关窗钮同一形状：
                // 图在根节点自己身上，⛔ 不是自造一层子件）；子件只有 `Cog` 一颗（原版就是这么一棵）。
                var loadQ = Rect(box, "Animated Loading Image", LwLoadL, LwLoadT, LwLoadR, LwLoadB,
                                 "40K_icon_searching_skull", QLwContent, new Color(1f, 1f, 1f, 0.8431373f));
                var load = loadQ != null ? loadQ.transform
                                         : Node(box, "Animated Loading Image", LwLoadL, LwLoadT, LwLoadR, LwLoadB);
                _lwLoading = load;   // B106_W15：原版提交时 `+0xa0 SetActive(true)`（`Logo`/`Cog` 一起亮）
                _lwCog = Rect(load, "Cog", LwLoadL, LwLoadT, LwLoadR, LwLoadB, "40K_icon_searching_cog", QLwText,
                     new Color(1f, 1f, 1f, 0.8f));
                _lwError = Text(box, "Error Message", "", LwErrL, LwErrR, LwErrBoxT, LwErrBoxB,
                                LwFormFontPx, AcErrColor, QLwText,
                                null, LwErrR - LwErrL, 29f, 37f, 37f);   // 🆕 A1181：原版 `29 / 37 / 37 · 折行 1`
                if (_lwError != null) AlignLeft(_lwError, new PxRect(LwErrL, LwErrBoxT, LwErrR, LwErrBoxB));
                box.gameObject.SetActive(false);          // 原版 `Open()` 里那颗 `SetActive(0)`
            }

            // ⑥ `Login Button`（309.17×60 —— 比页里那几颗小一圈）· 换图与同族同一条
            {
                var n = Node(lw, "Login Button", LwBtnL, LwBtnT, LwBtnR, LwBtnB);
                var bg = Rect(n, "bg", LwBtnL, LwBtnT, LwBtnR, LwBtnB, ArtButton, QLwContent, BtnGreen, true);
                var lb = Text(n, "Button Text", AcTerm(lkAcSignIn, "Log in"), AcBtnText[6].x1, AcBtnText[6].x2,
                              AcBtnText[6].y1, AcBtnText[6].y2, LwBtnFontPx, Color.white, QLwText,
                              null, 0f, 12f, 40f, 12f);   // 🆕 A1181：原版 `12 / 40 / 12 · 折行 0`
                OnLangText(lb, () => AcTerm(lkAcSignIn, "Log in"));
                var btnHit = Hit(n, "Hit", LwBtnL, LwBtnT, LwBtnR, LwBtnB, QLwHit, LoginWindowSubmit, bg, ArtButton);
                // 🆕 B106_W15：那颗钮的 `WindowButton` = 原版 `+0x78` 的 `Selectable`（长度闸 / 等待态开关它）
                _lwLoginBtnWb = btnHit != null ? btnHit.GetComponent<WindowButton>() : null;
            }

            // ⑥·5 🆕 会话462 · 原版离线 PC：登录钮正上方「游客模式」钮（账号态=退出回游客档；游客点击只提示）。见 SettingsWindow.AccountGuestUi.cs
            BuildAccountGuestModeButton(lw);

            // ⑦ `Generic Close Button Green`（75×75 · 图 = `UI_Button_Round_background`）
            //    🔴 换图目标 = **子件 `Icon`**（`EverguildButton.m_TargetGraphic` 实读指的就是那颗 `40k_bt_close`；
            //       根那颗圆底的 `m_RaycastTarget = 0`）—— 与主关窗钮那条判据**逐字相同**。
            {
                var q = Rect(lw, "Generic Close Button Green", LwCloseL, LwCloseT, LwCloseR, LwCloseB,
                             ArtCloseBg, QLwContent);
                var cn = q != null ? q.transform : Node(lw, "Generic Close Button Green", LwCloseL, LwCloseT, LwCloseR, LwCloseB);
                _loginCloseIcon = Rect(cn, "Icon", LwCloseIconL, LwCloseIconT, LwCloseIconR, LwCloseIconB,
                                       ArtCloseIcon, QLwHit);
                // 命中区：子件 `Icon` 矩形按它自己的 `m_RaycastPadding (-20)⁴` 外扩（⛔ 负 = 外扩）
                var hr = MenuDraw.PaddedRect(new PxRect(LwCloseIconL, LwCloseIconT, LwCloseIconR, LwCloseIconB), ClosePad);
                Hit(cn, "Hit", hr.x1, hr.y1, hr.x2, hr.y2, QLwHit, () =>
                {
                    Debug.Log("[Settings] 登录弹窗：关窗钮");
                    HideLoginWindow();
                }, _loginCloseIcon, ArtCloseIcon, "40k_bt_close_hover", clickCue: WindowSounds.DefaultCloseCue);
            }

            lw.gameObject.SetActive(false);              // 出厂 `m_IsActive = 0`（由 `Switch Account` 亮起来）
            CheckLoginButtonState();                     // B106_W15：初值也要落（两格空 ⇒ 那颗钮不可点；`Open()` 会再算一次）
        }

        /// <summary>`VersionText` 那一行的文字 = 原版 `GeneralTab__OnSetup.c` 里那一句
        /// `System.String.Concat("v", PlayerDataManager.gameVersionForShowingToPlayers)`
        /// （`"v"` 是那个方法里唯一一个字面量；prefab 里序列化的 `v0.15.5PREPROD-0` 是**运行时被它覆盖**的）。
        /// ⇒ 我们取自己的 `Application.version`（`ProjectSettings.bundleVersion`）。
        /// ⚠️ 取不到时写 `v` + 一条 `Debug.LogWarning`（⛔ 不拿原版那句冒充 —— 那会让人以为我们是 0.15.5）。</summary>
        static string VersionText()
        {
            string v = Application.version;
            if (string.IsNullOrEmpty(v))
            {
                Debug.LogWarning("[Settings] `Application.version` 是空的（`ProjectSettings.bundleVersion` 没设）"
                               + " ⇒ 版本号那一行只画一个 `v`（不冒充原版那个版本串）。");
                return "v";
            }
            return "v" + v;
        }

        /// <summary>一条「勾选框 + 文字 + 整行命中区」（原版 `General Tab > Checkboxes` 那三行）。
        /// <list type="bullet">
        /// <item>**勾选框**：框 = 行左起 `GenBoxW × GenBoxH`、纵向居中；图 = `40k_dropdown_bg`
        /// （`Simple + preserveAspect`）+ 勾 `40K_settings_icon_checkmark` —— **判据见 `GenBoxW` 那条**
        /// （原版 `BattleSettingsPanel/Auto Zoom Toggle` 是同一个组件族 + 同一对图）。
        /// ⚠️ **与图像页那一族的勾选（`40K_toggle_on/off`）不是同一套图** —— 两页各照各的原版件，
        /// 别为了「看着统一」把哪一边改掉。</item>
        /// <item>**命中区 = 两块**（原版那颗 `Toggle` 的 Image 与 `Label` 的 TMP **都是** `m_RaycastTarget = 1`
        /// ⇒ 点哪块都算）。⚠️ 两块中间那条 **4.94px 的缝**原版点下去什么也不发生（那时射线打到的是背景）
        /// ⇒ **照原版留着缝、不补**（同 `Battle/SettingsPanel.cs` 的 `AzHitPx` 那条口径）。</item>
        /// <item>**勾那一层**按 `state()` 显隐（= 原版 `Toggle.graphic` 由 `Toggle.UpdateVisuals` 按 `isOn` 控制），
        /// 点完由 `RefreshTexts()` 那条链重算 —— 所以这里把三件记进 `_genChecks`。</item>
        /// </list></summary>
        Transform GenToggleRow(Transform page, string name, float t, string key, Func<bool> state, Action flip, Action afterFlip)
        {
            float b = t + ChkRowH, cy = (t + b) * 0.5f;
            var n = Node(page, name, GenL, t, GenR, b);
            float bx1 = GenL, bx2 = GenL + GenBoxW, by1 = cy - GenBoxH * 0.5f, by2 = cy + GenBoxH * 0.5f;
            // 底图那格：**不随开关变**（原版 `EverguildToggle.colorTintOnValueChange = 0` / `changeSpriteOnValueChange = 0`
            // —— 翻转只动**勾**那一层，见 A424 那两条实读）⇒ 这一格建完就不用管它，所以不留引用。
            Rect(n, "Toggle", bx1, by1, bx2, by2, ArtToggleBox, QContent, GenBoxTint, true);
            var chk = Rect(n, "CheckMark", bx1, by1, bx2, by2, ArtToggleCheck, QOverlay, null, true);
            float lx = GenL + GenLabelOff;
            // 🆕 **2026-10-19（A1181）**：自适应 = 原版 `Checkboxes/{Disable Bots,Disable Notifications,Touch Input}/Label`
            //   三颗**逐颗同值** `fs 42` · `min 29` · `max 42` · `base 36` · `折行 1`（逐字段实读）。
            //   ⚠️ 折行宽 = 本格框宽：原版那三颗的宽是 `HorizontalLayoutGroup`（`ctrlW=1`）排出来的，
            //   prefab 里读到的只是 `0×0` 模板位 —— **这一格没有字段值可抄**（如实登记，见 `Text` 的注释）。
            var lb = Text(n, "Label", Loc.T(key), lx, GenR, t, b, FontRowLabel, Color.white, QText,
                          null, GenR - lx, 29f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 勾选行 Label）
            if (lb != null)
            {
                // 🔴 **2026-10-18（N62）**：原版这三颗 `Label` 是 `m_HorizontalAlignment = 1 (Left)`；
                //   TMP 默认是 Center ⇒ 长英文（`Disable Notifications`）折行后会**压到复选框上**。
                //   `SetAlignLeft` 自己不重排 ⇒ 显式 `ForceRelayout` 再落 `AlignLeft`。
                lb.SetAlignLeft();
                lb.ForceRelayout();
                AlignLeft(lb, new PxRect(lx, t, GenR, b));
                _genLabels.Add(new Keyed(lb, key));
                _genCheckLabels.Add(new CheckLabel { Lb = lb, R = new PxRect(lx, t, GenR, b) });
            }
            _genChecks.Add(new CheckRow(chk, state));
            if (chk != null) chk.gameObject.SetActive(state());
            Action hit = () => { flip(); afterFlip(); RefreshTexts(); };
            Hit(n, "HitBox", bx1, by1, bx2, by2, QOverlay, hit, clickCue: WindowSounds.SelectToggleCue);
            Hit(n, "HitLabel", lx, t, GenR, b, QOverlay, hit, clickCue: WindowSounds.SelectToggleCue);
            return n;   // B106_W15：交回行节点（原版 `GeneralTab.OnSetup` 首句要把 `Disable Notifications` 整行 `SetActive(false)`）
        }

        /// <summary>`Bottom Buttons` 那两颗（原版 `Redeem Code` / `Close Game Button`）：各 300×90、
        /// 底图 `40K_button`（**`Simple + preserveAspect`** ⇒ 实画 300×65.66，⛔ 不是九宫格）+
        /// 染色 `(0.369,0.894,0.588,1)` + 白字（两颗字号**不一样**：40 / 38，照原版）。</summary>
        void GenButton(Transform page, string name, float x1, string key, float fs, Action onClick)
        {
            float x2 = x1 + GenBtnW, y2 = GenBtnT + GenBtnH;
            var n = Node(page, name, x1, GenBtnT, x2, y2);
            var aq = Rect(n, "bg", x1, GenBtnT, x2, y2, ArtButton, QContent, GenBtnTint, true);
            // 🆕 **2026-10-19（A1181）**：自适应 = 原版 `Bottom Buttons > */Button Text`
            //   （`Redeem Code` fs40 · `Close Game Button` fs38）两颗逐颗实读都是
            //   `min **12**` · `max = **m_fontSize**`（40 / 38）· `base **12**` · **折行 0**
            //   ⇒ `max` 跟着 `fs` 走（⛔ 别写死 40 —— 第二颗原版就是 38）。
            //   ⚠️ 折行 = 0 ⇒ `wrapPx` 传 0；自适应框宽 = 本格文字框宽（= `GenBtnTxtW`）。
            // 🔴 **2026-10-10（`A1216`）就地更正（铁律 5）**：这一格原来**摊满整颗钮**
            //   （`x1 … x2` × `GenBtnT … GenBtnT + GenBtnH` = **300 × 90**）—— **原版不是这样**：
            //   原版那颗 `Button Text` 是 **274 × 53.3015**（挂 `AspectRatioFitter`，跑起来的高
            //   由**宽**推）⇒ 摊满 = 文字框比原版**宽 26 / 高 36.70**，连带自适应框（`fitW` / `r.H`）
            //   也一起大了一圈。四个数怎么来的 → `GenBtnTxt*` 那组常量（⛔ 别在这儿再推一遍）；
            //   判据全文 → `资料/普查产出_第十会话/R3_三笔查实.md` §三 / §四。
            float tx1 = x1 + GenBtnTxtL, tx2 = tx1 + GenBtnTxtW;
            float ty1 = GenBtnT + GenBtnTxtT, ty2 = ty1 + GenBtnTxtH;
            var lb = Text(n, "Button Text", Loc.T(key), tx1, tx2, ty1, ty2, fs, Color.white, QText,
                          null, 0f, 12f, fs, 12f, 44f, 12f); if (lb != null) lb.SetMarginPx(0f, 0.00775f, 0f, -0.8828f);   // B106_W15：小屏档 44/12（§3·11 `Button Text`）· ✅ 已复刻（2026-11-05 · B144-C · 原版 `Bottom Buttons/*/Button Text` 的 TMP `m_margin = (0, 0.00775, 0, −0.8828)`，本窗 uGUI 档 1 单位 = 1 设计 px）
            if (lb != null) _genLabels.Add(new Keyed(lb, key));
            // 悬停换图与联机页那几颗同一条路（`40K_button` → `40K_button_hover`，`WindowButton` 的表里有）
            var hitNode = Hit(n, "Hit", x1, GenBtnT, x2, y2, QOverlay, () => { Debug.Log($"[Settings] 点了 `{Loc.T(key)}`"); onClick(); },
                aq, ArtButton); if (hitNode == null || !SettingsHitProbe.Covers(n, x1, GenBtnT, x2, y2)) SettingsHitProbe.Report(name, n, x1, GenBtnT, x2, y2);
        }

        /// <summary>把**所有跟着语言走**的字重设一遍：页签上那几行 + General 页那一整页 + 那三颗勾
        /// + 语言下拉那 12 行（`RefreshLangRows`）+ 音频页/联机页那几件「建一次」的（`_onLabels`）。
        /// 🔴 调用点 = `ChooseLanguage`（选中某一行那一刻）、`OpenTab`（切页时兜一道 —— 别处换过语言能追上）、
        /// `ShowLangList`（列表刚建出来）。
        /// <para>🔴 **2026-10-17（A862）**：原来的另一个调用点 `CycleLanguage()`（把语言「往下循环一格」）
        /// **已删** —— 那是上一批的**已知偏离**（原版那颗是 `TMP_Dropdown`，点开一个 12 行的列表）；
        /// 本笔把命中区改接 `ToggleLangList()`、列表也照原版建了 ⇒ 它 0 调用点（本仓规矩：死代码删）。
        /// ⚠️ **对照那半边还在**：`Battle/SettingsPanel.cs` 的语言行**仍是「点一下换下一个」**
        /// （宿主 = `Editor/BattleScene.cs`，不在本件白名单）—— 那是一笔**独立的**既有偏离，⛔ 别以为本笔顺手修了它。</para>
        /// ⛔ **不走 `Loc` 的静态事件**：`Build()` 每次开窗都跑，订了不摘就会攒下一堆已销毁的窗
        /// （见 `Loc.SetLanguage` 那段）。</summary>
        public void RefreshTexts()
        {
            for (int i = 0; i < _tabLabels.Count; i++)
                // 🔴 **2026-10-09（第十会话 · `D1` 诊断 · 真缺陷 β）**：这里原来也是**裸 `Loc.T(键)`**
                //   ⇒ 与 `BuildTabs` 同一个病（缺键时印键名）。**两处必须同时走 `Term`**，
                //   否则「开窗那一刻对、换一次语言又变回键名」——`D1` 就是这么验出来的。
                if (_tabLabels[i].Lb != null) _tabLabels[i].Lb.SetText(Term(_tabLabels[i].Key, _tabLabels[i].En));
            for (int i = 0; i < _genLabels.Count; i++)
                if (_genLabels[i].Lb != null) _genLabels[i].Lb.SetText(Loc.T(_genLabels[i].Key));
            // 🔴 **2026-10-18（N62）**：三颗勾选行换语言后**重新落**「逐行左对齐 + 左缘」——
            //   `SetText` 会按 TMP 默认的 Center 重排；长英文（`Disable Notifications`）会压到复选框上。
            for (int i = 0; i < _genCheckLabels.Count; i++)
            {
                var e = _genCheckLabels[i];
                if (e.Lb == null) continue;
                e.Lb.SetAlignLeft();
                e.Lb.ForceRelayout();
                AlignLeft(e.Lb, e.R);
            }
            // 🆕 2026-10-18（换语言刷新链）：音频页 / 联机页那几件「`Build()` 里画一次」的。
            // ⚠️ 这几件多数落在**当前没显示的那一页**上（换语言只能在 General 页做）—— 照设不误：
            //   切过去时 `OpenTab` 会先激活再调本函数，`Label` 那两条后端都能在未激活时兑现量测
            //   （见 `Label.EnsureMeasured` / `OnEnable → TryApplyPendingWrap`）。
            for (int i = 0; i < _onLabels.Count; i++) _onLabels[i]();
            // 🆕 2026-10-18（设置窗未接的标签）：图像页那几行（`Auto zoom` —— 见 `_gfxRowLabels`：
            //   它们随 `RebuildGfxRows()` 重建 ⇒ 单开一条短链，扫法与上面那条逐字同形）。
            for (int i = 0; i < _gfxRowLabels.Count; i++) _gfxRowLabels[i]();
            // 🆕 2026-10-18（联机页 `_flash` 现算工厂）：状态行是**两截拼**的 —— 前半 `_flash`
            //   （上一次操作的结果，可能是旧语言的词条拼的）+ 后半 `sess.StatusText`。
            //   换语言时整行重印一遍（`_flash` 走工厂现算，见它那个属性）。⚠️ 只在联机页刷
            //   （`_statusLabel` 本来就是那一页的件，别的页上它没显示）。⚠️ 这一句**不是**「兜住静默」：
            //   真 Play 下 `Update` 每帧本来就会重印（见 `Update`）；自检里 `Update` 不跑，所以要有这一句。
            if (_langCap != null) _langCap.SetText(Loc.LanguageName(Loc.Current));
            // 🆕 A862：列表那 12 行也跟着语言走（行内文字 + **哪一行显示勾**）
            RefreshLangRows();
            // 🆕 2026-10-17（T17）：三颗通用下拉的行内文字 / 勾也按当前语言与当前值重挑
            //   （`Labels` 是**现算**的 ⇒ 换语言后选项名跟着变）。
            for (int i = 0; i < _dds.Count; i++) RefreshDropdownRows(_dds[i]);
            RefreshGenChecks();
        }

        /// <summary>那三颗勾的显隐重算（`state()` 现读 —— 值可能刚被别人翻过）。</summary>
        void RefreshGenChecks()
        {
            for (int i = 0; i < _genChecks.Count; i++)
                if (_genChecks[i].Chk != null) _genChecks[i].Chk.gameObject.SetActive(_genChecks[i].State());
        }

        // ---- 🆕 2026-10-18（第四会话 · 双语③ · 换语言刷新链 `_onLabels`）：两条登记口 ----
        // 形状照 `_genLabels`（建的那一刻登记、`RefreshTexts()` 里一个 `for` 扫一遍），只把「存键」
        // 换成「存一段现算文本的 `Func`」—— 理由（拼两条键 / 不是 `Label`）见 `_onLabels` 的注释。
        // ⚠️ 两个口里的 `!= null` 就是 `RefreshTexts()` 那两个 `for` 里守卫的等价物
        //（`lb == null` = 图缺了/建失败；本次开窗内它不会变成已销毁 —— `Build()` 会 `Clear()` 整条链）。

        /// <summary>登记一条「语言一换就重设」的标签。⛔ `text` 里**现算** `Loc.T`，别在别处存译文。</summary>
        void OnLangText(Label lb, Func<string> text)
        {
            if (lb == null) return;
            _onLabels.Add(() => { if (lb != null) lb.SetText(text()); });
        }

        /// <summary>登记一个输入框的**占位提示**（那颗 `Label` 在 `MenuInputField` 内部 ⇒ 只能让它自己重设）。</summary>
        void OnLangPlaceholder(MenuInputField f, Func<string> placeholder)
        {
            if (f == null) return;
            _onLabels.Add(() => f.SetPlaceholder(placeholder()));
        }

        /// <summary>🆕 2026-10-18（设置窗未接的标签）：登记一条「**随 `RebuildGfxRows()` 一起重建**」的行文字
        /// （波 1b 起 = 图像页那 **6** 格：四行标签各一 + `FPS limit` 那一行两条 —— 行标题与第 3 格刻度）。
        /// ⛔ `text` 里**现算** `Loc.T`；形状与 `OnLangText` 逐字同形，
        /// 只是进的是 `_gfxRowLabels` 那条**短链**（为什么不能进长链 → `_gfxRowLabels` 的 doc）。</summary>
        void OnGfxRowText(Label lb, Func<string> text)
        {
            if (lb == null) return;
            _gfxRowLabels.Add(() => { if (lb != null) lb.SetText(text()); });
        }

        // ---- 🆕 2026-10-18（第四会话 · 联机页 `_flash` 现算工厂）：第三条口子 ----
        // ⛔ **不进上面那两条链**：`_onLabels` 登记的是「把某个 `Label` 重设一遍」（一族标签），
        // 而这里登记的是**一个值**（同一个 `_statusLabel` 由 `RefreshOnline()` 统一刷成
        // `_flash + "\n" + 会话状态`）—— 形态不同，硬塞进标签链会让「谁刷状态行」变成两处（迟早打架）。

        /// <summary>登记联机页状态行那句结果串**怎么算**（⛔ **不登记「算出来的那句话」**）。
        /// 读 `_flash` 时现算 ⇒ 换语言后不会再挂着旧语言的词条。
        /// <para>🔴 **运行期值必须在调用点【先取出来】再进闭包**（例：`ip.Text` / `sess.LastError` / `sess.StatusText`）：
        /// 直接写进闭包 ⇒ 每次重算都**重读一遍现场** —— 那会改变**非语言行为**（玩家改了输入框，
        /// 那条「上一次操作的结果」跟着变；或后台线程换掉 `StatusText` 之后旧结果串自己改写）。
        /// 闭包里的**只允许**是 `Loc.T(...)` 这一族（要跟着语言走的）＋上面那些**冻住的**局部量。</para>
        /// <para>⚠️ **生命周期**：`_statusLabel` 与那两个 `MenuInputField` 都随 `Build()` 整棵重建
        /// ⇒ 本工厂在 `Build()` 里跟 `_onLabels` 一起清（`_flashGet = null`）；`_flashStore` 照旧跨 `Build()` 留着。</para>
        /// <para>⚠️ **为什么赋值走属性 `_flash` 的 `set` 也安全**：图形页 / 通用页那几条走的是**属性 `set`**
        /// （波 1b 起赋值右边也走语言表了，形状没变 —— 仍是「当场算好、存下来」那一档），
        /// 那个 `set` 会把工厂清掉 ⇒ 不会出现「新结果被上一条联机结果盖回去」。</para></summary>
        void SetFlash(Func<string> text)
        {
            _flashGet = text;
            _flashStore = text != null ? text() : null;
        }

        /// <summary>🆕 **自检只读口**：`_onLabels` 这条链上登记了几条（音频页 + 联机页那几件「建一次」的）。
        /// 🔴 **它只能当旁证** —— 真判据是「换语言之后那几个节点上的字**真的变了**」（只断这个数 = 弱断言：
        /// 登记了但不生效照样绿）。⛔ 别为了好看藏起来（同 `LangRowCount` 那条：自检拿不到只能瞎猜）。</summary>
        public int OnLabelCount { get { return _onLabels.Count; } }

        /// <summary>🆕 2026-10-18（设置窗未接的标签）**自检只读口**：图像页那条**短链**上登记了几条。
        /// （🔴 **不是固定数**：波 1b 之前 = 1（`Auto zoom`），波 1b 起 = **6** —— `Small Screen UI` ·
        /// `Auto Zoom` · `Use super sampling` · `VSync` 四行各 1、`FPS limit` 那一行 **2**（行标题 + 第 3 格刻度）。）
        /// 🔴 **与 `OnLabelCount` 同一条纪律** —— 只能当旁证：
        /// 真判据是「那一行上印的字 == `Loc.T(键)`」。
        /// <para>⚠️ 它另有一条**只有它测得出**的用法（短链存在的理由）：先读一次、再连调两次
        /// `RebuildGfxRows()`，**两次之后这个数必须一模一样**（不能涨）—— 涨了就是「每滚一格往链上
        /// 多挂几条指向已销毁 `Label` 的闭包」那个静默泄漏（见 `_gfxRowLabels` 的 doc）。</para></summary>
        public int GfxRowLabelCount { get { return _gfxRowLabels.Count; } }

        /// <summary>一条勾选行的两块（勾那一层 + 它读状态的那个口）。</summary>
        struct CheckRow
        {
            public ImageQuad Chk; public Func<bool> State;
            public CheckRow(ImageQuad chk, Func<bool> state) { Chk = chk; State = state; }
        }
        readonly List<CheckRow> _genChecks = new List<CheckRow>();
        /// <summary>下拉框里那行当前语言名（语言一换要重设 —— 它不在上面那两个 `Keyed` 表里：
        /// 它显示的**不是**某个固定词条，而是「当前选中的语言名」）。</summary>
        Label _langCap;

        // ---- 🆕 A862：语言下拉那 12 行列表的状态 ----
        /// <summary>`LanguagesDropdown > Template`（**原型，恒 inactive** —— 原版出厂 `m_IsActive = 0`）。
        /// 建在一个固定的位置、只为自检与将来取裁切能定位它，⛔ 它不参与显示。</summary>
        Transform _langTemplate;
        /// <summary>真正显示的那份（原版 `Show()` 的 `Instantiate` 克隆体，名字 = `"Dropdown List"`）。
        /// **首开时才建**（= 原版的 `CreateDropdownList`）；关掉**不销毁**（`SetActive(false)`）——
        /// ⚠️ 原版 `Hide()` 是淡出后 `Destroy`，我们不做淡出（见常量段 ③）⇒ 留着复用，
        /// **不影响任何一个可观察值**（它关着、也不在命中里）。</summary>
        Transform _langList;
        /// <summary>列表根节点的**父**（= `LanguagesDropdown`，原版 `SetParent(m_Template.transform.parent)`）。</summary>
        Transform _langField;
        /// <summary>12 行的底图 + 勾 + 行号（`refresh` 时按当前语言重挑「哪一行显示勾」）。</summary>
        readonly List<LangRow> _langRows = new List<LangRow>();
        struct LangRow { public ImageQuad Bg; public ImageQuad Chk; public Label Lb; public Transform Hit; public int Idx; }
        /// <summary>列表此刻开着没有（= 原版 `TMP_Dropdown.IsExpanded`，`m_Dropdown != null`）。</summary>
        public bool LangListOpen { get { return _langList != null && _langList.gameObject.activeSelf; } }
        /// <summary>🆕 A862：自检只读口 —— 原型 / 克隆体 / 行数（⛔ 别为了好看藏起来：自检拿不到只能瞎猜）。</summary>
        public Transform LangTemplateNode { get { return _langTemplate; } }
        public Transform LangListNode { get { return _langList; } }
        /// <summary>那颗铺满全屏的 `Blocker`（原版 `CreateBlocker` 建的那颗；点它 = `Hide`）。</summary>
        public Transform LangBlockerNode { get { return _langBlocker; } }
        /// <summary>`Template` 的父（= `LanguagesDropdown`）—— 自检核「列表挂在哪儿」用。</summary>
        public Transform LangFieldNode { get { return _langField; } }
        public int LangRowCount { get { return _langRows.Count; } }
        /// <summary>第 `i` 行那一格的底图（自检量矩形 / 看四态图名）。</summary>
        public ImageQuad LangRowBg(int i) { return (i >= 0 && i < _langRows.Count) ? _langRows[i].Bg : null; }
        /// <summary>第 `i` 行那行字（自检量字号 / 看文案）。</summary>
        public Label LangRowLabel(int i) { return (i >= 0 && i < _langRows.Count) ? _langRows[i].Lb : null; }
        public ImageQuad LangRowCheck(int i) { return (i >= 0 && i < _langRows.Count) ? _langRows[i].Chk : null; }
        /// <summary>第 `i` 行的**命中区节点**（挂 `WindowButton`）—— 自检走真实点击链用。
        /// 🔴 为什么给这个口：行节点名是**运行时按语言拼的**（`"Item 0: English"`，原版 `AddItem:1148`）
        /// ⇒ 换一次语言名字就变，`FindChild(名字)` **不可靠**（不是稳定标识）。</summary>
        public Transform LangRowHit(int i) { return (i >= 0 && i < _langRows.Count) ? _langRows[i].Hit : null; }

        /// <summary>建 `Template` 子树（**一份**，`_langTemplate`）。矩形 / 图 / 字号逐条出处见上面那组 `Lst*` 常量。
        /// <para>⚠️ 它**恒 inactive**（原版出厂值）—— 但**子节点照样建**：原版 `m_Template.gameObject.SetActive(false)`
        /// 之后子件仍在树里，`Show()` 要 `Instantiate` 它。</para></summary>
        void BuildLangTemplate(Transform fld)
        {
            var tpl = Node(fld, "Template", LstL, LstT, LstR, LstB);
            _langTemplate = tpl;
            BuildLangListSubtree(tpl, false);
            tpl.gameObject.SetActive(false);
            Debug.Log("[Settings] 语言下拉的 `Template` 子树建好了（**关着** —— 原版出厂 `m_IsActive = 0`；"
                    + "真正显示的那份叫 `Dropdown List`，见 `TMP_Dropdown.Show():820`）");
        }

        /// <summary>建列表的**一件**（`Template` 与克隆体共用这一份 —— 两处写同一条规则 = 迟早不一致）。
        /// `withRows = false` 时 `Content` 下只放原版那个模板行（文字 `'Option A'`，prefab 里的原文）。</summary>
        void BuildLangListSubtree(Transform listRoot, bool withRows)
        {
            // 🔴 **2026-11-04（`B141-W13` · B138 §4 `4-05`）**：**运行时那份按内容收缩**
            //   —— 原版 `TMP_Dropdown.Show()`（本机 `Library/PackageCache/com.unity.ugui@…/Runtime/TMP/TMP_Dropdown.cs:926-932`）：
            //     `sizeDelta.y = itemSize.y × n + offsetMin.y − offsetMax.y`；
            //     `extraSpace = 面板高 − 内容高`；**`if (extraSpace > 0) sizeDelta.y -= extraSpace`**
            //   ⇒ **面板高 = 内容高 = n × 40.8707 + 0.8519**（`DropdownContentH` 那一份，⛔ 别在这儿再抄一遍算式）。
            //   12 项 = **491.30**（B138 §4 `4-05` 的原版值）· 13 项 = **532.17**（现读 `Loc.Languages.Length = 13`）。
            //   ⛔ `Template` 原型（`withRows = false`）仍按序列化的 **573.96** —— 原版 prefab 里它就是那么高的。
            //   ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-05` + `TMP_Dropdown.Show():926-932`）
            int total = withRows ? Loc.Languages.Length : 1;
            float panelB = withRows ? Mathf.Min(LstB, LstT + DropdownContentH(total)) : LstB;
            // 面板底图：`40K_dropdown_bg` **Sliced**、端帽过 ppuMul 1.09、染色 (0.2863,0.9647,0.6863)
            // 🔴 **2026-10-17（T17）就地更正**：这一句原来 tint 传 **null**（= 白）—— 而原版 `Template`
            //   那颗 `Image.m_Color` 实读是 **(0.28627452,0.9647059,0.6862745,1)**（同一颗 MB 现读；贴图本身是灰的
            //   `(44.6,44.6,44.6)`）⇒ 照原版应染成绿。与三颗新下拉**同一个模板**，一并走 `GenFieldTint`。
            NineOut(listRoot, "bg", LstL, LstT, LstR, panelB, ArtLstPanel, LstPanelTexW, LstPanelTexH,
                    LstPanelBorder, LstPanelBorderOut, QListBg, null, GenFieldTint);
            // `Viewport`（原版 `Mask` + `Image(UIMask, showGraphic = 0)` ⇒ **不画**、只当裁切框）
            // 🔴 裁切状态挂在它身上（= 原版那个 `RectMask2D`）—— 本工程唯一一份（`ViewportClip`）。
            var s = Screen(LstL, LstT, LstVpR, panelB);
            var vpR = new PxRect(s.x1, s.y1, s.x2, s.y2);
            var vp = ViewportClip.Hang(listRoot, "Viewport", vpR, Vector4.zero, Vector2Int.zero).transform;
            // `Content`（`aMin(0,1) aMax(1,1) pivot(0.5,1)`）—— 高 = 行数 × 行高 **+ `LstItemGap`**
            //（原版模板位是 `sizeDelta.y = 41.7226`（= 一个 `Item` 40.8707 + 0.8519）；运行时 `Show()` 按 `itemSize.y × 选项数 + offsetMin.y − offsetMax.y` 重算 ⇒ 多那 0.8519）
            var content = Node(vp, "Content", LstL, LstT, LstVpR, LstT + total * LstItemH + LstItemGap);   // ✅ 已复刻（2026-11-04 · B142-E41 · 判据 `TMP_Dropdown.Show():842-843/927`：`offsetMin.y = +0.4259`、`offsetMax.y = −0.4259` ⇒ 高 = `n×40.8707 + 0.8519`；同函数 `:3675` 的面板早就是这个高 ⇒ 改前两者自相矛盾 0.8519；原型（`total = 1`）也因此回到 prefab 的 41.7226）
            // 滚动条：**建出来但恒关着**（原版 `m_VerticalScrollbarVisibility = 2` + 内容 = 视口高
            // ⇒ `SetVerticalScrollbarVisibility` 会把它 `SetActive(false)`）。见 `LstHandleH` 那条。
            {
                var sb = Node(listRoot, "Scrollbar", LstR - LstSbW, LstT, LstR, panelB);
                // ⚠️ 节点名 `scroll_bg`（⛔ **不叫 `bg`**）：原版那颗 `Image` 挂在 `Scrollbar` **自己**身上，
                //    本工程不能给 `Node` 挂图 ⇒ 只能开一个子件；而面板那颗已经叫 `bg` 了 ——
                //    两个同名会让 `FindChild(listRoot, "bg")` 的命中**取决于遍历序**（迟早不一致）。
                Rect(sb, "scroll_bg", LstR - LstSbW, LstT, LstR, panelB, ArtLstSbBg, QScroll);
                var slide = Node(sb, "Sliding Area", LstR - LstSbW + LstSbW * 0.5f, LstT + 10f,
                                 LstR - LstSbW + LstSbW * 0.5f, panelB - 10f);
                Rect(slide, "Handle", LstR - LstSbW, panelB - LstHandleH, LstR, panelB, ArtLstSbHandle, QScroll);
                sb.gameObject.SetActive(false);
            }
            for (int i = 0; i < total; i++)
                BuildLangItem(content, i, withRows);
        }

        /// <summary>列表里的一行（原版 `Content > Item`，`Toggle` + 三个子件）。
        /// 行顶 = `Content` 顶 + `LstItemGap/2` + `i × LstItemH`（原版 `Show():840-844` 把第 0 项摆在**最上**、
        /// `anchoredPosition.y = offsetMin.y + itemSize.y*(n-1-i) + itemSize.y*pivot.y`）。</summary>
        void BuildLangItem(Transform content, int i, bool real)
        {
            float t = LstT + LstItemGap * 0.5f + i * LstItemH, b = t + LstItemH;   // ✅ 已复刻（2026-11-04 · B142-E41 · 首行顶 = `Content` 顶 + `LstItemGap/2 = 0.42595`；判据 `TMP_Dropdown.Show():842-843/964` 的 `offsetMin.y`；🔴 与 `:3689` 的 `Content` 高**必须成对**（只加高 ⇒ 首/末行内缩仍缺；只加偏移 ⇒ 行相对 `Content` 整体偏 0.426））
            string nm = real ? ("Item " + i + (i < Loc.Languages.Length ? ": " + Loc.LanguageName(Loc.Languages[i]) : ""))
                             : "Item";
            var item = Node(content, nm, LstL, t, LstVpR, b);
            var bg = Rect(item, "Item Background", LstL, t, LstVpR, b, ArtLstItem, QListItem, LstItemTint);
            // 勾：**中轴在行左起 10**（`aPos(10,0)`、20×20）⇒ 左沿 = 行左
            var chk = Rect(item, "Item Checkmark", LstL, (t + b) * 0.5f - LstChkS * 0.5f,
                           LstL + LstChkS, (t + b) * 0.5f + LstChkS * 0.5f, ArtLstCheck, QListText);
            // 字：行内边距 左20 右10 上2 下1；fs 30（屏幕 27 —— 那条全窗字号扫描的允许表已加 27）
            // 🆕 **2026-10-19（A1181）**：自适应 = 原版 `Item Label` 逐字段实读
            //   `fs 30` · `min **18**` · `max **40**`（**不是 30** —— 原版那一颗的 `m_fontSizeMax` 比 `m_fontSize` 大）
            //   · `base **14**` · `折行 **1**`
            var lb = Text(item, "Item Label", real ? Loc.LanguageName(Loc.Languages[i]) : "Option A",
                          LstL + LstLblPadL, LstVpR - LstLblPadR, t + LstLblPadT, b - LstLblPadB,
                          LstLblFontPx, LstLblColor, QListText,
                          null, LstVpR - LstLblPadR - LstL - LstLblPadL, 18f, 40f, 14f);
            if (lb != null) AlignLeft(lb, new PxRect(LstL + LstLblPadL, t + LstLblPadT, LstVpR - LstLblPadR, b - LstLblPadB));
            if (!real) return;   // 原型那一行：静态样子，不接任何行为（原版 `Template` 也关着）
            int idx = i;
            // 命中区 = **整行**；悬停 / 按下换图照原版那颗 `Toggle` 的 `SpriteSwap` 三档
            //（Normal = `40K_dropdown_item` · Highlighted = `_hover` · Pressed = `_press`）
            var hit = Hit3(item, "Hit", LstL, t, LstVpR, b, QListItem, () => ChooseLanguage(idx),
                           bg, ArtLstItem, ArtLstItemHi, ArtLstItemPr, ArtLstItemSel);
            _langRows.Add(new LangRow { Bg = bg, Chk = chk, Lb = lb, Hit = hit, Idx = idx });
        }

        /// <summary>`MenuDraw.Hit` 那一版的本地包装 —— 比本窗那个 `Hit` **多一颗 `pressedArt`**
        /// （原版下拉的行是 `SpriteSwap` 三档，本窗其余命中区只用两档 ⇒ 那个助手没开这个形参）。
        /// ⚠️ 位置实参顺序同 `MenuDraw.Hit`：`hoverArt` 与 `pressedArt` **顺序不能反**。</summary>
        Transform Hit3(Transform p, string n, float x1, float y1, float x2, float y2, int q, Action a,
                       ImageQuad target, string art, string hoverArt, string pressArt, string selectedArt = null)
        {
            var s = Screen(x1, y1, x2, y2);
            var hit = MenuDraw.Hit(p, n, new PxRect(s.x1, s.y1, s.x2, s.y2), q, a, target, art, hoverArt, pressArt);
            BindSelected(hit, target, art, hoverArt, pressArt, selectedArt);
            return hit;
        }

        /// <summary>**点开 / 收起**（原版 `TMP_Dropdown.OnPointerClick → Show()` / `Blocker.onClick → Hide()`）。
        /// ⚠️ 原版 `Show()` **不是 toggle**：已经开着再点框会**直接 return**（`m_Dropdown != null`）；
        /// 而在框上方那一块此刻是被 `Blocker` 盖住的 ⇒ 真实交互里「再点一下框 = 收起」。
        /// 我们**没有** UGUI 那套射线优先级，所以这里显式写成 toggle —— **这一处是我们对齐行为、不是照抄实现**。</summary>
        public void ToggleLangList() { if (LangListOpen) HideLangList(); else ShowLangList(); }

        /// <summary>开列表（= 原版 `Show()`）：首开时**建克隆体**（`Instantiate(Template)` + 改名为
        /// `"Dropdown List"` + 挂到 `Template` 的父下），然后 `SetActive(true)` + 建那颗全屏 `Blocker`。</summary>
        public void ShowLangList()
        {
            if (_langField == null) return;
            // 🆕 2026-10-17（T17）：语言列表与三颗通用下拉**同一时刻只能开一颗**（原版靠每颗自己的
            //   Blocker + UGUI 射线；我们显式收）。
            HideAllDropdowns();
            if (_langList == null)
            {
                // 原版：`m_Dropdown = CreateDropdownList(m_Template.gameObject)` → `name = "Dropdown List"`
                //   → `dropdownRectTransform.SetParent(m_Template.transform.parent, false)`
                // 🔴 **2026-11-04（`B141-W13` · `4-05`）**：克隆体的**高按内容收缩**（原版 `Show():929-932` 那句
                //   `sizeDelta.y -= extraSpace`）—— 与 `BuildLangListSubtree` 里那条算式**同一份**（`DropdownContentH`）。
                //   ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-05`）
                float listB = Mathf.Min(LstB, LstT + DropdownContentH(Loc.Languages.Length));
                _langList = Node(_langField, LangListNodeName, LstL, LstT, LstR, listB);
                BuildLangListSubtree(_langList, true);
            }
            _langList.gameObject.SetActive(true);
            // 全屏 `Blocker`（原版 `CreateBlocker:1009`：铺满 rootCanvas、透明、`onClick → Hide`）。
            // 队列 **QBlocker(3140)** —— 高于本窗所有内容（`QOverlay 3135`）、低于列表（`QListBg 3141`）；
            // 也高于「点窗外关窗」那颗（`QShade 3130`）⇒ 列表开着时点窗外只会关**列表**。
            // ⚠️ 建**一次**（`_langBlocker == null` 才建）—— 每次开都建的话会一层层叠 quad 与命中区。
            if (_langBlocker == null)
            {
                var bs = Screen(960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f, 960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
                _langBlocker = Node(transform, "Blocker", 960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f,
                                    960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
                // 透明底（原版 `blockerImage.color = Color.clear`）⇒ 画一层全 0 alpha 的方块当命中体
                Solid(_langBlocker, "bg", 960f, 540f, ShadeW, ShadeH, new Color(0f, 0f, 0f, 0f), QBlocker);
                _langBlockerHit = MenuDraw.Hit(_langBlocker, "Hit", bs, QBlocker, HideLangList);
            }
            _langBlocker.gameObject.SetActive(true);
            RefreshLangRows();
            Debug.Log($"[Settings] 语言下拉**点开**（{_langRows.Count} 行 —— 原版 `TMP_Dropdown.Show()`："
                    + "`Instantiate(Template)` → `\"Dropdown List\"` → `SetActive(true)` → 建全屏 `Blocker`）");
        }

        /// <summary>收起（= 原版 `Hide()` + `DestroyBlocker`）。⚠️ **不销毁克隆体**（原版会淡出后销毁）——
        /// 我们不做淡出（见常量段 ③）⇒ 留着复用；`Blocker` 也一起关掉。</summary>
        public void HideLangList()
        {
            bool was = LangListOpen;
            if (_langList != null) _langList.gameObject.SetActive(false);
            if (_langBlocker != null) _langBlocker.gameObject.SetActive(false);
            if (was) Debug.Log("[Settings] 语言下拉**收起**（原版 `Hide()` → `AlphaFadeList(0.15, 0)` → "
                             + "`DelayedDestroyDropdownList(0.15)` → `DestroyBlocker`；本窗不做淡出，见 `A862` 常量段 ③）");
        }

        /// <summary>点某一行 ⇒ 选中（= 原版 `OnSelectItem:1247`：按行号定 `value` → **末尾 `Hide()`**）。
        /// ⚠️ 原版那条链的「行号 → 语言」映射 = `LanguageSelector.ResetLanguagesDropdown` 遍历的那个静态
        /// `string[]` 的**下标** —— 我们的等价物 = `Loc.Languages` 的**声明序**（上一批已按枚举取值核过）。</summary>
        public void ChooseLanguage(int i)
        {
            if (i < 0 || i >= Loc.Languages.Length) { Debug.LogWarning($"[Settings] 语言下拉：行号 {i} 越界"); return; }
            var v = Loc.Languages[i];
            HideLangList();
            if (Loc.Current == v) { Debug.Log($"[Settings] 语言已经是「{Loc.LanguageName(v)}」—— 不变"); RefreshLangRows(); return; }
            bool changed = Loc.SetLanguage(v);
            RefreshTexts();
            // 🔴 **2026-10-18（N63）**：设置窗底下可能还开着别的窗（商店/收藏…）—— 它们不是
            //   `Loc` 的订阅者（`Loc` 不发静态事件，见 `Loc.SetLanguage` 的 doc）⇒ 在这里逐个叫一次。
            if (Manager != null && Manager.openWindows != null)
            {
                var wins = Manager.openWindows;
                for (int wi = 0; wi < wins.Count; wi++)
                {
                    var w = wins[wi];
                    if (w != null && !ReferenceEquals(w, this)) w.OnLanguageChanged();
                }
            }
            // 🆕 2026-10-18（波 1b · A1046）：两句都改走语言表 ——
            //   键 `Settings/General/Flash/Language`（`语言 → {0}（{1}）`；`{0}` = 语言名、`{1}` = 枚举值）
            //   + `Settings/General/LangHasNoTable`（那半句的**值里自带前导全角空格** ⇒ 这里 ⛔ 别再补一个）。
            _flash = string.Format(Loc.T(lkFlashLanguage), Loc.LanguageName(Loc.Current), Loc.Current)
                   + (Loc.HasOwnText(Loc.Current) ? "" : Loc.T(lkLangNoTable));
            Debug.Log("[Settings] " + _flash + (changed ? "" : "（值没变）"));
        }

        /// <summary>把 12 行的**勾**那一层按当前语言重挑（= 原版 `Toggle.isOn = value == i` → `graphic` 的 alpha）。
        /// 同时把行底图复位成 Normal（原版 `Show()` 每次都重设 `item.toggle.isOn`）。</summary>
        void RefreshLangRows()
        {
            for (int i = 0; i < _langRows.Count; i++)
            {
                var r = _langRows[i];
                if (r.Chk != null) r.Chk.gameObject.SetActive(Loc.Languages[r.Idx] == Loc.Current);
                if (r.Lb != null) r.Lb.SetText(Loc.LanguageName(Loc.Languages[r.Idx]));
            }
        }
        Transform _langBlocker, _langBlockerHit;

        // ============================================================ 🆕 2026-10-17（T17）通用下拉
        //
        // 逐句照 A862 那份语言下拉（`BuildLangTemplate` / `ShowLangList` / `HideLangList` / `ChooseLanguage` /
        // `RefreshLangRows`）与 `TMP_Dropdown` 源码；**两份不合并**的理由见上面常量块
        // （语言那颗的 `Template` 原型是 573.96 那一档、且它的 `bg` 矩形被自检钉死 ——
        //  2026-11-04 `B141-W13` 起运行时那份也按内容收缩，但 `Template` 仍照序列化值）。
        //
        // 原版行为链（本机 `Library/PackageCache/com.unity.ugui@…/Runtime/TMP/TMP_Dropdown.cs`）：
        //   `OnPointerClick:742 → Show():778`（克隆 `Template` → 改名 `"Dropdown List"` →
        //   挂到 `Template` 的父下 → 面板缩到内容高 → 建全屏透明 `Blocker`）；
        //   点行 ⇒ `OnSelectItem:1247`（按兄弟序定 `value` → **末尾 `Hide()`**）；
        //   点空白 ⇒ `Blocker.onClick → Hide`；`ESC` ⇒ `OnCancel:763 → Hide()`。

        /// <summary>一颗通用下拉的运行时状态（每颗一份；`Build()` 每次重建）。</summary>
        class DropdownBox
        {
            public string Name;                 // 日志用（含页面归属，方便对日志）
            public Transform Field;             // 下拉框节点（= `Template` / `Dropdown List` 的父）
            public Transform Template;          // 恒关原型（原版出厂 `m_IsActive = 0`）
            public Transform List;              // 运行时克隆（`"Dropdown List"`，首开才建）
            public readonly List<DdRow> Rows = new List<DdRow>();
            public Func<string[]> Labels;       // 选项文案（**现算** ⇒ 换语言自动跟着走）
            public Func<int> Value;             // 当前选中下标（**现读** ⇒ 选项变了/别处改了都跟得上）
            public Action<int> Choose;          // 选中之后的动作（写设置 + 出声；越界由调用方兜）
            public float L, T, R, B;            // `Template` 原型的矩形（左/顶/右/底；底只给原型用）
            public bool Open { get { return List != null && List.gameObject.activeSelf; } }
        }

        struct DdRow { public ImageQuad Bg; public ImageQuad Chk; public Label Lb; public Transform Hit; public int Idx; }

        /// <summary>三颗通用下拉的**自检口编号**（0 画质 / 1 窗口模式 / 2 手牌文本）。</summary>
        public const int DdQuality = 0, DdWindowMode = 1, DdTextInHand = 2;

        readonly List<DropdownBox> _dds = new List<DropdownBox>();
        /// <summary>三颗共用一颗全屏透明 `Blocker`（原版每颗 `Show()` 建一颗、`Hide()` 销毁；
        /// 同一时刻只有一颗开着 ⇒ 共用等价、且少一层常驻子树）。</summary>
        Transform _ddBlocker, _ddBlockerHit;

        /// <summary>建一颗通用下拉（`Template` 原型 + 登记进 `_dds`）。矩形按原版 RT 字段从**下拉框矩形**推：
        /// 左 = 框左、右 = 框右 − 5、顶 = 框心 + 22、高 573.96（见常量块）。</summary>
        DropdownBox BuildDropdown(Transform field, float boxL, float boxT, float boxR, float boxB,
                                  Func<string[]> labels, Func<int> value, Action<int> choose, string name)
        {
            float tplT = (boxT + boxB) * 0.5f + DdTplDown;
            var box = new DropdownBox
            {
                Name = name, Field = field,
                L = boxL, T = tplT, R = boxR - DdTplRightInset, B = tplT + DdPanelHFull,
                Labels = labels, Value = value, Choose = choose
            };
            var tpl = Node(field, "Template", box.L, box.T, box.R, box.B);
            box.Template = tpl;
            BuildDropdownSubtree(box, tpl, false);
            tpl.gameObject.SetActive(false);
            _dds.Add(box);
            Debug.Log($"[Settings] 下拉「{name}」的 `Template` 子树建好了（**关着** —— 原版出厂 `m_IsActive = 0`；"
                    + "真正显示的那份叫 `Dropdown List`，见 `TMP_Dropdown.Show():820`）");
            return box;
        }

        /// <summary>`n` 项时 `Content` 的高 = `n × 40.8707 + 0.8519`（= 原版 `Show():926` 那条算式）。</summary>
        static float DropdownContentH(int n) { return n * LstItemH + LstItemGap; }

        /// <summary>运行时列表的面板底（= 原版 `Show():929-931`：内容比模板矮 ⇒ 缩到内容高）。</summary>
        float DropdownPanelB(DropdownBox box)
        {
            var opts = box.Labels();
            int n = Mathf.Max(1, opts == null ? 0 : opts.Length);
            return Mathf.Min(box.B, box.T + DropdownContentH(n));
        }

        /// <summary>建列表的**一件**（`Template` 与克隆体共用这一份 —— 两处写同一条规则 = 迟早不一致）。
        /// `withRows = false` ⇒ 原型：整块 573.96 高、`Content` 里只放原版那个模板行（`'Option A'`）。</summary>
        void BuildDropdownSubtree(DropdownBox box, Transform root, bool withRows)
        {
            string[] opts = box.Labels() ?? new string[0];
            int n = withRows ? Mathf.Max(1, opts.Length) : 1;
            float contentH = DropdownContentH(n);
            // 🔴 原版 `Show():929-931`：内容比模板矮 ⇒ **面板缩到内容高**（2 项 ⇒ 82.59）
            float panelB = withRows ? DropdownPanelB(box) : box.B;
            float vpR = box.R - DdViewportInsetR;
            // 面板底图：`40K_dropdown_bg` **Sliced**、端帽过 ppuMul 1.09；染色 = 原版 `Image.m_Color`
            // (0.28627452,0.9647059,0.6862745,1)（= `GenFieldTint` 那三格逐值相同 —— 同一个模板）。
            NineOut(root, "bg", box.L, box.T, box.R, panelB, ArtLstPanel, LstPanelTexW, LstPanelTexH,
                    LstPanelBorder, LstPanelBorderOut, QListBg, null, GenFieldTint);
            // `Viewport`（原版 `Mask` + `Image(UIMask, showGraphic = 0)` ⇒ 不画、只当裁切框）
            var vp = ViewportClip.Hang(root, "Viewport", Screen(box.L, box.T, vpR, panelB),
                                       Vector4.zero, Vector2Int.zero).transform;
            var content = Node(vp, "Content", box.L, box.T, vpR, box.T + contentH);
            // 滚动条：**建出来但恒关着**（原版 `m_VerticalScrollbarVisibility = 2`；2/3 项内容装得下
            // ⇒ `SetVerticalScrollbarVisibility` 会 `SetActive(false)`）。见 `LstHandleH` 那条。
            {
                var sb = Node(root, "Scrollbar", box.R - LstSbW, box.T, box.R, panelB);
                Rect(sb, "scroll_bg", box.R - LstSbW, box.T, box.R, panelB, ArtLstSbBg, QScroll);
                var slide = Node(sb, "Sliding Area", box.R - LstSbW + LstSbW * 0.5f, box.T + 10f,
                                 box.R - LstSbW + LstSbW * 0.5f, panelB - 10f);
                Rect(slide, "Handle", box.R - LstSbW, panelB - LstHandleH, box.R, panelB, ArtLstSbHandle, QScroll);
                sb.gameObject.SetActive(false);
            }
            for (int i = 0; i < n; i++) BuildDropdownItem(box, content, vpR, i, withRows, opts);
        }

        /// <summary>列表里的一行（原版 `Content > Item`，`Toggle` + 三个子件）。行顶 = 面板顶 + `LstItemGap/2` + `i × 40.8707`。
        /// 字号 / 内边距 / 色 / 四态图与语言那颗**同一个模板** ⇒ 复用 `Lst*` 常量（⛔ 别各抄一份）。</summary>
        void BuildDropdownItem(DropdownBox box, Transform content, float vpR, int i, bool real, string[] opts)
        {
            float t = box.T + LstItemGap * 0.5f + i * LstItemH, b = t + LstItemH;   // ✅ 已复刻（2026-11-04 · B142-E41 · 首行顶 = `Content` 顶 + `LstItemGap/2 = 0.42595`；`:3937` 的 `Content` 高 `DropdownContentH` 早已含 gap ⇒ 本次只差这一行；判据 `TMP_Dropdown.Show():842-843/964`）
            string label = (real && i < opts.Length) ? opts[i] : "Option A";
            var item = Node(content, real ? ("Item " + i + (label != null ? ": " + label : "")) : "Item",
                            box.L, t, vpR, b);
            var bg = Rect(item, "Item Background", box.L, t, vpR, b, ArtLstItem, QListItem, LstItemTint);
            var chk = Rect(item, "Item Checkmark", box.L, (t + b) * 0.5f - LstChkS * 0.5f,
                           box.L + LstChkS, (t + b) * 0.5f + LstChkS * 0.5f, ArtLstCheck, QListText);
            // 🆕 A1181 口径同语言那颗：`Item Label` = `fs 30` · `min 18` · `max 40` · `base 14` · 折行 1
            var lb = Text(item, "Item Label", label,
                          box.L + LstLblPadL, vpR - LstLblPadR, t + LstLblPadT, b - LstLblPadB,
                          LstLblFontPx, LstLblColor, QListText,
                          null, vpR - LstLblPadR - box.L - LstLblPadL, 18f, 40f, 14f);
            if (lb != null)
                AlignLeft(lb, new PxRect(box.L + LstLblPadL, t + LstLblPadT, vpR - LstLblPadR, b - LstLblPadB));
            if (!real) return;   // 原型那一行：静态样子，不接任何行为
            int idx = i;
            var hit = Hit3(item, "Hit", box.L, t, vpR, b, QListItem, () => ChooseDropdown(box, idx),
                           bg, ArtLstItem, ArtLstItemHi, ArtLstItemPr, ArtLstItemSel);
            box.Rows.Add(new DdRow { Bg = bg, Chk = chk, Lb = lb, Hit = hit, Idx = idx });
        }

        /// <summary>有没有任何一颗通用下拉开着（`ESC` / 关窗 / 切页 / 面板挡板都读它）。</summary>
        public bool AnyDropdownOpen
        {
            get { for (int i = 0; i < _dds.Count; i++) if (_dds[i].Open) return true; return false; }
        }

        /// <summary>点框：开 / 收（原版 `Show()` **不是 toggle**，但框外被 `Blocker` 盖着 ⇒ 真实交互里
        /// 「再点一下框 = 收起」；我们没有 UGUI 射线优先级 ⇒ 显式 toggle。与 `ToggleLangList` 同一条口径）。</summary>
        void ToggleDropdown(DropdownBox box) { if (box.Open) HideDropdown(box); else ShowDropdown(box); }

        /// <summary>开列表（= 原版 `Show()`）：首开时建克隆体，然后 `SetActive(true)` + 亮 `Blocker`。</summary>
        void ShowDropdown(DropdownBox box)
        {
            if (box == null || box.Field == null) return;
            // 同一时刻只允许一颗开着（原版靠 UGUI 射线 + 每颗自己的 Blocker；我们显式收）。
            HideAllDropdowns();
            if (LangListOpen) HideLangList();
            if (box.List == null)
            {
                // 原版 `Show():929-931` 会把 `Dropdown List` 的 rect 一起缩到内容高 ⇒ 容器节点也照缩。
                box.List = Node(box.Field, LangListNodeName, box.L, box.T, box.R, DropdownPanelB(box));
                box.Rows.Clear();
                BuildDropdownSubtree(box, box.List, true);
            }
            box.List.gameObject.SetActive(true);
            EnsureDdBlocker();
            _ddBlocker.gameObject.SetActive(true);
            RefreshDropdownRows(box);
            Debug.Log($"[Settings] 下拉「{box.Name}」**点开**（{box.Rows.Count} 项 —— 原版 `TMP_Dropdown.Show()`："
                    + "`Instantiate(Template)` → `\"Dropdown List\"` → 面板缩到内容高 → 建全屏 `Blocker`）");
        }

        /// <summary>收起（= 原版 `Hide()` + `DestroyBlocker`）。**不销毁克隆体**（原版淡出后销毁；
        /// 我们不做淡出 ⇒ 留着复用，它关着、也不在命中里）。</summary>
        void HideDropdown(DropdownBox box)
        {
            if (box == null) return;
            bool was = box.Open;
            if (box.List != null) box.List.gameObject.SetActive(false);
            if (_ddBlocker != null && !AnyDropdownOpen) _ddBlocker.gameObject.SetActive(false);
            if (was) Debug.Log($"[Settings] 下拉「{box.Name}」**收起**（原版 `Hide()` → `DelayedDestroyDropdownList` → "
                             + "`DestroyBlocker`；本窗不做淡出，见 `A862` 常量段 ③）");
        }

        void HideAllDropdowns()
        {
            for (int i = 0; i < _dds.Count; i++) if (_dds[i].List != null) _dds[i].List.gameObject.SetActive(false);
            if (_ddBlocker != null) _ddBlocker.gameObject.SetActive(false);
        }

        /// <summary>点某一行 ⇒ 选中（= 原版 `OnSelectItem`：定 `value` → **末尾 `Hide()`**）。</summary>
        void ChooseDropdown(DropdownBox box, int i)
        {
            if (box == null) return;
            var labels = box.Labels();
            if (labels == null || i < 0 || i >= labels.Length)
            {
                Debug.LogWarning($"[Settings] 下拉「{box.Name}」：行号 {i} 越界（共 {(labels == null ? 0 : labels.Length)} 项）");
                HideDropdown(box);
                return;
            }
            HideDropdown(box);
            if (box.Choose != null) box.Choose(i);
            RefreshDropdownRows(box);
        }

        /// <summary>全屏透明 `Blocker`（原版 `CreateBlocker:1009`：铺满 rootCanvas、`onClick → Hide`）。
        /// 队列 `QBlocker`(3140)：高于本窗所有内容（`QOverlay` 3135）、低于列表（`QListBg` 3141）；
        /// 也高于「点窗外关窗」那颗（`QShade` 3130）⇒ 列表开着时点窗外只会关**列表**。</summary>
        void EnsureDdBlocker()
        {
            if (_ddBlocker != null) return;
            _ddBlocker = Node(transform, "Blocker", 960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f,
                              960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
            Solid(_ddBlocker, "bg", 960f, 540f, ShadeW, ShadeH, new Color(0f, 0f, 0f, 0f), QBlocker);
            var bs = Screen(960f - ShadeW * 0.5f, 540f - ShadeH * 0.5f,
                            960f + ShadeW * 0.5f, 540f + ShadeH * 0.5f);
            _ddBlockerHit = MenuDraw.Hit(_ddBlocker, "Hit", bs, QBlocker, HideAllDropdowns);
        }

        /// <summary>勾那一层按当前值重挑 + 行内文字按当前语言重算（= 原版 `Toggle.isOn = value == i`；
        /// 语言换了 / 值变了都走这一处）。</summary>
        void RefreshDropdownRows(DropdownBox box)
        {
            if (box == null) return;
            var labels = box.Labels();
            int cur = box.Value != null ? box.Value() : 0;
            for (int i = 0; i < box.Rows.Count; i++)
            {
                var r = box.Rows[i];
                if (r.Chk != null) r.Chk.gameObject.SetActive(r.Idx == cur);
                if (r.Lb != null && labels != null && r.Idx < labels.Length) r.Lb.SetText(labels[r.Idx]);
            }
        }

        // ---- 三颗下拉各自的「选项 / 当前值 / 选中动作」----

        /// <summary>画质选项 = **原版 `EverguildQualitySetting` 的五个枚举值**（`VeryLow/Low/Medium/High/Ultra`），
        /// 文案 = `Settings/Graphics/<枚举名>`（原版 `GraphicsTab__OnSetup.c:44-114` 用 `Enum.GetValues` +
        /// 同一前缀拼词条；那 5 个键在我们的表里**全在**）。
        /// <para>🔴 **2026-10-29（第九十四会话 · 代理 W2）就地改掉一处自设计**（铁律 5 + 2026-10-28 口径「一切照原版」）：
        /// 原来这里列的是 Unity 的 `QualitySettings.names` —— 本工程只有 `Mobile`/`PC` **两档**，而
        /// `资料/普查产出_1007/A170_设置窗滚动视图.md:246` 已查定那两档与原版 `VeryLow…Ultra` **没有对应关系**
        /// ⇒ 列它们等于「自己发明一套画质系统」。现改成原版 5 档，值写进 `GameStaticData.graphicsQuality`(+0x120)
        /// （见 `ChooseQualityOption`）。判据 → `资料/完全复刻/判据/B94_R-G_画质档位映射.md` §二 第 2 跳 / §四.4-2。</para></summary>
        static string[] QualityOptionLabels()
        {
            // ⚠️ 顺序 = 枚举值顺序（原版 `Enum.GetValues` 也是这个序）⇒ **下拉行号 == (int)EverguildQualitySetting**
            return new[]
            {
                QualTerm("Settings/Graphics/VeryLow", "Very low"),
                QualTerm("Settings/Graphics/Low", "Low"),
                QualTerm("Settings/Graphics/Medium", "Medium"),
                QualTerm("Settings/Graphics/High", "High"),
                QualTerm("Settings/Graphics/Ultra", "Ultra"),
            };
        }
        /// <summary>画质词条的出处标注（`UiTerm` 的缺键警告用）。</summary>
        const string QualTermWhere = "设置窗图像页（Quality）";

        /// <summary>画质词条取值 = `Loc.T`（⛔ 不用 <see cref="UiTerm"/>：那一条只看**手写 `Table`**，
        /// 而 `Settings/Graphics/{VeryLow…Ultra}` 这 5 条**在官方全表里、不在手写表里**（`Loc.HasEntry` 会返 false
        /// ⇒ `UiTerm` 会误报「键不在表里」并退英文）。`Loc.T` 的三档兜底（手写表 → bulk → 官方全表）能取到真值。
        /// 取不到（返回键名 / 空）时才退 <paramref name="fallbackEn"/>，并**出声**（红线：不许静默失败）。</summary>
        static string QualTerm(string key, string fallbackEn)
        {
            string v = Loc.T(key);
            if (!string.IsNullOrEmpty(v) && v != key) return v;
            if (!_warnedNoQualityKey)
            {
                _warnedNoQualityKey = true;
                Debug.LogWarning($"[Settings] {QualTermWhere}的词条键 `{key}` **取不到**（`Loc.T` 返回键名本身）⇒ "
                               + $"本格退原版英文原文「{fallbackEn}」—— 去 `Resources/official_loc_13lang.json` 补键。");
            }
            return fallbackEn;
        }
        static bool _warnedNoQualityKey;

        /// <summary>当前值 = 原版 `GameStaticData.graphicsQuality`（`+0x120`）。
        /// 🔴 **2026-10-29（W2）**：原来读 `QualitySettings.GetQualityLevel()`（我们自设计那两档）；
        /// 现在 = 原版 `GraphicsTab__OnSetup` 的 `SetValueWithoutNotify((int)graphicsQuality)` 那一句。</summary>
        static int QualityOptionIndex()
        {
            return Mathf.Clamp((int)GameStaticData.graphicsQuality, 0, 4);
        }

        /// <summary>= 原版 `GraphicsTab.GraphicsQualityDropdownChange(int chosenQuality)`
        /// （`d:/2/tools/decomp_full/GraphicsTab__GraphicsQualityDropdownChange.c` 全文 64 行；R-G §二 第 2 跳逐句）。
        /// <para>原文四句：① **与当前值不同才**置脏位 `SettingsMenu.ApplyGraphicsChangesOnClose`；
        /// ② 写 `GameStaticData.graphicsQuality`(+0x120)；③ 记「玩家手动选过」；④ `LogWarning` + 重算超采样那一行。</para>
        /// <para>🔴 **2026-10-29（W2）就地改掉一处自设计**：原来这里是「`ApplyQuality`（真 `SetQualityLevel`）→
        /// 当场生效」。原版**不当场应用** —— 只写值 + 置脏，真生效在**关设置窗**那一刻（`SettingsMenu.Close()` →
        /// `QualitySettingsManager.ApplyGraphicsQuality()`）。我们的等价物 = `ApplyGraphicsQualityOnClose()`
        /// （`Close()` 里那一跳）。⛔ 别在这里调 `SetQualityLevel`：本工程只有 2 档，写 2 会被 Unity **静默夹取**
        /// （R-G §五①）。</para></summary>
        void ChooseQualityOption(int i)
        {
            if (i < 0 || i > 4)
            {
                Debug.LogWarning($"[Settings] 画质档 {i} 越界（原版 `Enum.Parse` 会抛；本工程出声 + 不变）");
                return;
            }
            var q = (GameStaticData.EverguildQualitySetting)i;
            // ① 原版第一句：**与当前值不同才**置脏位（`GraphicsQualityDropdownChange.c:45`）
            if (GameStaticData.graphicsQuality != q) ApplyGraphicsChangesOnClose = true;
            // ② 写 `+0x120`
            GameStaticData.graphicsQuality = q;
            // ③ 原版 `GameStaticData.graphicsQualityChosenManually = true`（`+0x12C`）——
            //    ⚠️ 我们这一格**没有**（`Shell/GameStaticData.cs` 不在本代理由改范围）⇒ 如实标注、不冒充；
            //    它的消费者是 `LoadPlayerData`（判「读档时用存档还是用默认档」），本仓没有那条链 ⇒ 现在加也只是死格。
            GraphicQuality.Save(q);                       // 🔶 持久化介质（原版写 `LocalPlayerData`；见 `GraphicQuality` 的注释）
            // ④ 状态行 + 重算超采样那一行（原版尾部 `ConfigureSuperSamplingVisibility()`）
            if (_qualityLabel != null) _qualityLabel.SetText(QualityName());
            RebuildGfxRows();
            _flash = string.Format(Loc.T(lkFlashQuality), QualityName());
            Debug.LogWarning("[Settings] Graphics quality changed in settings to " + q
                           + "（原版 `CustomDebug.LogWarning` 同一句；超采样那一行现在"
                           + (SuperSampling.RowVisible ? "在" : "不在")
                           + "；真生效要等**关设置窗** —— `ApplyGraphicsChangesOnClose` = "
                           + ApplyGraphicsChangesOnClose + "）");
        }

        /// <summary>窗口模式选项 —— 原版 `MediaTab__SetupVideoSettings.c:82` 的 `AddOptions` 两条：
        /// `I2 GetTranslation(Settings/Media/WindowMode/Fullscreen)` · `…/Windowed`（顺序 = **0 全屏 / 1 窗口化**，
        /// 由 `MediaTab__OnWindowModeChanged.c:13` 那句 `SetFullScreen(param_2 == 0)` 反证）。</summary>
        static string[] WindowModeOptionLabels()
        {
            return new[]
            {
                UiTerm("Settings/Media/WindowMode/Fullscreen", "Full screen", WinTermWhere),
                UiTerm("Settings/Media/WindowMode/Windowed", "Windowed", WinTermWhere),
            };
        }
        static int WindowModeOptionIndex() { return IsFullScreen() ? 0 : 1; }

        // ---- 🆕 会话450（BUG-4）：窗口模式下拉 caption / 选中项的界面下标 ----
        //   实机 st017：`Screen.SetResolution(…, true)` 返回那一刻 `Screen.fullScreen` 还是旧值（窗口消息泵还没翻），
        //   选完立刻按 `WindowModeOptionIndex()` 重印 caption 会印回「窗口化」；3.2 s 后 OS 状态已经是全屏，却没人再刷。
        //   ⇒ 玩家刚选的下标记在 `_winModeUiIndex`，界面先跟它走；实时值追平后自动清回 -1（之后仍完全跟实时状态）。
        int WindowModeOptionIndexForUi()
        {
            if (_winModeUiIndex >= 0)
            {
                // 读数委托被换掉（自检改注入 / 收尾清 null）= 外部状态已由别人接管 ⇒ 缓存作废，不再盖实时值。
                if (!ReferenceEquals(FullScreenGetter, _winModePendingGetter))
                {
                    _winModeUiIndex = -1; _winModePendingGetter = null;
                }
                else
                {
                    int liveNow = WindowModeOptionIndex();
                    if (liveNow == _winModeUiIndex) { _winModeUiIndex = -1; _winModePendingGetter = null; }   // OS 追平 ⇒ 之后纯跟实时
                    else return _winModeUiIndex;
                }
            }
            return WindowModeOptionIndex();
        }

        PxRect WinCapRect()
        {
            return new PxRect(WinL + GenCapInset, WinT + DdCapTop, WinBoxR - GenCapInset, WinB - DdCapBottom);
        }

        /// <summary>按界面当前下标重印窗口模式 caption，并重新左对齐（Label.SetText 会以旧锚点居中）。</summary>
        void RefreshWindowModeCaption()
        {
            if (_winCap == null) return;
            _winCap.SetText(WindowModeOptionLabels()[Mathf.Clamp(WindowModeOptionIndexForUi(), 0, 1)]);
            AlignLeft(_winCap, WinCapRect());
        }

        /// <summary>自检用：丢掉「刚选过」的界面缓存，回到只读实时窗口模式。</summary>
        public void ResetWindowModeUiCacheForTest() { _winModeUiIndex = -1; _winModePendingGetter = null; RefreshWindowModeCaption(); }

        /// <summary>窗口模式选中 = 原版 `MediaTab__OnWindowModeChanged` → `ResolutionManager.SetFullScreen(v == 0)`。
        /// 我们的等价物 = `UnityEngine.Screen.fullScreen`；两个注入点给自检（真改窗口模式不该由自检干）。</summary>
        public static Func<bool> FullScreenGetter;
        public static Action<bool> FullScreenSetter;
        static bool IsFullScreen() { return FullScreenGetter != null ? FullScreenGetter() : UnityEngine.Screen.fullScreen; }
        static void SetFullScreen(bool on)
        {
            if (FullScreenSetter != null) FullScreenSetter(on);
            else if (!on) UnityEngine.Screen.fullScreen = false;     // = 原版 `ResolutionManager.SetFullScreen(false)`：`Screen.fullScreen = false`
            else
            {
                // = 原版 `ResolutionManager.SetFullScreen(true)`（ILSpy `ResolutionManager.cs:33-38`）：
                //   取 `Screen.currentResolution` 的宽高 → `Screen.SetResolution(width, height, fullscreen: true)`。
                //   旧码只写 `Screen.fullScreen = true`（用的是当前窗口尺寸而非显示器分辨率）⇒ 改成原版那两步。
                UnityEngine.Resolution res = UnityEngine.Screen.currentResolution;
                if (res.width > 0 && res.height > 0) UnityEngine.Screen.SetResolution(res.width, res.height, true);
                else UnityEngine.Screen.fullScreen = true;
            }
            Debug.Log($"[Settings] 窗口模式 → **{(on ? "全屏" : "窗口化")}**"
                    + "（原版 `MediaTab__OnWindowModeChanged` → `ResolutionManager.SetFullScreen(value == 0)`）");
        }
        void ChooseWindowModeOption(int i)
        {
            bool wantFull = i == 0;
            // 🆕 会话450（BUG-4）：先记「界面已选哪一档」——随后 SetFullScreen 的真实切换是异步生效的
            //   （`Screen.fullScreen` 这一拍可能仍是旧值），caption / 下拉勾不能拿旧值回印。
            _winModeUiIndex = wantFull ? 0 : 1;
            _winModePendingGetter = FullScreenGetter;   // 记下「当时是谁报的实时值」——委托换了即视为外部接管
            if (wantFull == IsFullScreen()) { Debug.Log("[Settings] 窗口模式没变 —— 不变"); RefreshWindowModeCaption(); return; }
            SetFullScreen(wantFull);
            // 🆕 2026-12-26（会话447）：原版 `GameStaticData.noFullScreen`（= `LocalPlayerData.noFfullScreen`）跨会话保留。
            //   旧码只调了 `SetFullScreen` ⇒ 进程重开后回到启动参数那一档（「窗口化」选完就丢）。这里落 `PlayerPrefs`
            //   （🔶 介质自定，同 GraphicQuality；`noFfullScreen` 三个 f 是原版落盘名），启动时由
            //   `ApplySavedSettingsAtStartup` 还原。批处理自检不写盘（同 `PersistOverride` 纪律）。
            if (!WindowModePersistOverride && !Application.isBatchMode)
            {
                PlayerPrefs.SetInt(WindowModePrefKey, wantFull ? 0 : 1);
                PlayerPrefs.Save();
                Debug.Log("[Settings] 窗口模式已落盘：" + WindowModePrefKey + " = " + (wantFull ? 0 : 1)
                        + "（0 = 全屏 · 1 = 窗口化；对应原版 `noFfullScreen`）");
            }
            RefreshWindowModeCaption();   // 会话450 BUG-4：caption 跟「刚选的那一档」，不等滞后的 Screen.fullScreen
        }

        /// <summary>手牌文本选项 —— 原版 `CardTextsInHandOptions`（`d:/2/Warpforge_code/.../CardTextsInHandOptions.cs`：
        /// `Default = 0` · `OnlyDescription = 1` · `OnlyName = 2`），文案 = `Settings/CardTextInHand/<枚举名>`
        /// （原版 `GraphicsTab__OnSetup.c:279-301` 用 `Enum.GetValues` + 同一个前缀拼词条）。</summary>
        static string[] TextInHandOptionLabels()
        {
            return new[]
            {
                UiTerm("Settings/CardTextInHand/Default", "Full text", TihTermWhere),
                UiTerm("Settings/CardTextInHand/OnlyDescription", "Only description", TihTermWhere),
                UiTerm("Settings/CardTextInHand/OnlyName", "Only name", TihTermWhere),
            };
        }

        /// <summary>手牌文本选中（= 原版 `GraphicsTab__CardsTextInHandDropdownChange`：写 `GameStaticData.cardsTextInHandFormat`(+0x140)
        /// + `…ChosenManually`(+0x144) 再打一条 LogWarning）。
        /// 🔴 **2026-10-28（`B89-E12b`）就地订正（铁律 5）**：原写「我们工程里**还没有消费者**」——**不成立**：`Core/CardView.cs:5096`
        /// 起 `HandTextFormat` 就是消费者；缺的只是一根线，已接在 <see cref="TextInHand"/> 的 setter / Load 里。</summary>
        void ChooseTextInHandOption(int i)
        {
            TextInHand.Value = i;
            if (_tihCap != null) _tihCap.SetText(TextInHandOptionLabels()[TextInHand.Value]);
            Debug.Log($"[Settings] 手牌文本 → 「{TextInHandOptionLabels()[TextInHand.Value]}」"
                    + "（原版 `GraphicsTab__CardsTextInHandDropdownChange.c` 只写 +0x140/+0x144 并 LogWarning，"
                    + "消费者 = 每次进手牌时 `BasicCardUI.SetCardTextInHand` 读那一格。"
                    + "我们的等价物 = `CardView.HandTextFormat` ⇒ 本格**已经生效**（在场手牌卡立即重刷）。"
                    + "`cardsTextInHandFormatChosenManually`(+0x144) = " + TextInHand.ChosenManually
                    + "（会话450 起与值一起写、一起落总档；重启只有它为真才用手选档。））");
        }

        /// <summary>手牌文本的持久值（原版 = 玩家存档里的 `cardsTextInHandFormat`）。🔴 **接线（2026-10-28 `B89-E12b`）**：读档与写入
        /// **都**转一次 `CardView.SetHandTextFormat` —— 原版没有「应用」那一跳，是因为那一格就在 `GameStaticData` 上、`BasicCardUI.SetCardTextInHand` 每次进手牌时读它；我们的等价物 = `CardView.HandTextFormat`（默认 0）。</summary>
        public static class TextInHand
        {
            public const string PrefKey = "CardsTextInHand";
            /// <summary>自检注入点：true ⇒ 只改内存、不写 `PlayerPrefs`（同 `GeneralFlags` 那一族）。</summary>
            public static bool PersistOverride;
            static bool _loaded;
            static int _value;
            // 🆕 会话450（BUG-3）：原版 `GameStaticData.cardsTextInHandFormatChosenManually`（+0x144）的等价物。
            //   `GraphicsTab__CardsTextInHandDropdownChange.c:38-39`：下拉一改就同时写 +0x140(值) 与 +0x144(手动=1)；
            //   `PlayerDataManager__LoadPlayerData.c:208-221`：只有 +0x144 为真才用存档里的 +0x140，否则 `DefaultCardTextsInHandOptions`。
            //   旧码：Value setter 只写值/镜像（注释还说「我们没有这一位」），LocalPlayerData.Collect 又把它恒写成 false
            //   ⇒ 落盘 format=2 但 chosen=false，重启 Apply 的手动闸不过、Resync 再读回 0 → 回「全文」。
            static bool _chosenManually;
            static void Load()
            {
                if (_loaded) return;
                _loaded = true;
                // 🆕 2026-12-26（会话447）：原版 `BasicCardUI.SetCardTextInHand` 读的是 `GameStaticData.cardsTextInHandFormat`。
                //   本仓真源 = `_value`（PlayerPrefs `CardsTextInHand`），`CardView.HandTextFormat` 是真消费者；
                //   `GameStaticData.cardsTextInHandFormat` 是同名活镜像（旧码从不写它 ⇒ 探针读到出厂 Default）。
                // 🆕 会话450：PlayerPrefs 里**有这个键** = 玩家选过（原版 +0x144 的持久投影；未选过 ⇒ 出厂 0 = 全文）。
                bool hasKey = PlayerPrefs.HasKey(PrefKey);
                _value = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
                _chosenManually = hasKey;
                GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)_value;
                CardView.SetHandTextFormat(_value);
            }
            public static int Value
            {
                get { Load(); return _value; }
                set
                {
                    Load();
                    _value = Mathf.Clamp(value, 0, 2);
                    _chosenManually = true;                  // = 原版 `CardsTextInHandDropdownChange` 的 `+0x144 = 1`
                    if (!PersistOverride) { PlayerPrefs.SetInt(PrefKey, _value); PlayerPrefs.Save(); }
                    GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)_value;
                    CardView.SetHandTextFormat(_value);      // 改设置即改卡面（见类注释）
                }
            }
            /// <summary>= 原版 `GameStaticData.cardsTextInHandFormatChosenManually`（+0x144）：玩家手动选过没有。
            /// 首装未选过 = false（读档走原版默认支 = 全文）。</summary>
            public static bool ChosenManually { get { Load(); return _chosenManually; } }

            /// <summary>🆕 会话450（BUG-3）：从总档 `LocalPlayerData.cardsTextInHandFormat` 还原（原版 `LoadPlayerData` 的手动支）：
            /// 真源 `_value` / `_chosenManually` / `CardView.HandTextFormat` / `GameStaticData` 镜像**一次写齐**，并同步回 PlayerPrefs
            /// （`PersistOverride` 时只改内存）。调用点 = `LocalPlayerDataStore.Apply`（仅当存档 `cardsTextInHandFormatChosenManually=true`）。</summary>
            public static void RestoreFromSaved(int value)
            {
                _loaded = true;
                _value = Mathf.Clamp(value, 0, 2);
                _chosenManually = true;
                GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)_value;
                CardView.SetHandTextFormat(_value);
                if (PersistOverride) return;
                PlayerPrefs.SetInt(PrefKey, _value);
                PlayerPrefs.Save();
            }

            public static void ResetForTest()
            {
                _loaded = true; _value = 0; _chosenManually = false;
                GameStaticData.cardsTextInHandFormat = GameStaticData.CardTextsInHandOptions.Default;
                CardView.SetHandTextFormat(_value);
            }
            /// <summary>自检用：只把值放回内存（不改「手动选过」标记；要连标记一起放回用两参重载）。⛔ 不动 PlayerPrefs。</summary>
            public static void RestoreForTest(int v)
            {
                _loaded = true; _value = Mathf.Clamp(v, 0, 2);
                GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)_value;
            }
            /// <summary>自检用：值 + `ChosenManually` 一起按原值放回（收尾还原用）。⛔ 不动 PlayerPrefs。</summary>
            public static void RestoreForTest(int v, bool chosenManually)
            {
                _loaded = true; _value = Mathf.Clamp(v, 0, 2); _chosenManually = chosenManually;
                GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)_value;
            }
            /// <summary>🆕 会话447：幂等加载 + 应用到 `CardView`（启动还原钩子用；已载过 ⇒ 直接返回，不重复刷）。</summary>
            public static void EnsureLoaded() { Load(); }
        }

        Label _winCap, _tihCap;
        /// <summary>🆕 会话450（BUG-4）：窗口模式下拉**界面已选下标**（0 全屏 / 1 窗口化；-1 = 还没选过，跟实时 `Screen.fullScreen`）。
        /// <para>真 Player 里 `Screen.SetResolution(..., true)` 之后 `Screen.fullScreen` 要等窗口消息泵那一拍才翻成 true
        /// （st017 实机：选择函数返回时它还是 false，3.2 s 后 state 才变 true）⇒ 选完那一刻按实时值重算 caption 会得到旧档
        /// 「窗口化」，之后再没人重刷它。这里记住玩家刚选的那一档，让 caption / 下拉勾先跟选择走；实时值与选择一致后自动清 -1。</para></summary>
        int _winModeUiIndex = -1;
        /// <summary>选那一档时用的窗口模式读数委托（真 Play = null）。委托被换掉（注入点换档 / 自检收尾）= 外部世界已变，
        /// 缓存立刻作废、改跟实时值 —— 不然会把旧的一次选择一直盖在新状态上。</summary>
        Func<bool> _winModePendingGetter;
        /// <summary>三颗通用下拉（画质 / 窗口模式 / 手牌文本）—— `Build()` 每次重建。</summary>
        DropdownBox _ddQuality, _ddWindowMode, _ddTextInHand;

        // ---- 通用下拉的自检只读口（⛔ 别藏：自检拿不到只能瞎猜，同 `LangTemplateNode` 那条）----
        // 🔴 **按【名字】取、⛔ 不按 `_dds` 下标取** —— 建页次序是 `General → Audio → Account → Graphics …`
        //   ⇒ Audio 页那颗（窗口模式）先于 Graphics 页那两颗进 `_dds`，下标**不等于** `DdQuality/DdWindowMode/…`。
        DropdownBox DdBox(int which)
        {
            switch (which)
            {
                case DdQuality: return _ddQuality;
                case DdWindowMode: return _ddWindowMode;
                case DdTextInHand: return _ddTextInHand;
                default: return null;
            }
        }
        public int DropdownCount { get { return _dds.Count; } }
        public Transform DropdownTemplateNode(int which) { var b = DdBox(which); return b != null ? b.Template : null; }
        public Transform DropdownListNode(int which) { var b = DdBox(which); return b != null ? b.List : null; }
        public Transform DropdownFieldNode(int which) { var b = DdBox(which); return b != null ? b.Field : null; }
        public bool DropdownOpen(int which) { var b = DdBox(which); return b != null && b.Open; }
        public int DropdownRowCount(int which) { var b = DdBox(which); return b != null ? b.Rows.Count : 0; }
        public ImageQuad DropdownRowBg(int which, int i)
        { var b = DdBox(which); return (b != null && i >= 0 && i < b.Rows.Count) ? b.Rows[i].Bg : null; }
        public Label DropdownRowLabel(int which, int i)
        { var b = DdBox(which); return (b != null && i >= 0 && i < b.Rows.Count) ? b.Rows[i].Lb : null; }
        public Transform DropdownRowHit(int which, int i)
        { var b = DdBox(which); return (b != null && i >= 0 && i < b.Rows.Count) ? b.Rows[i].Hit : null; }
        /// <summary>三颗共用的那颗全屏透明 `Blocker`（原版 `TMP_Dropdown.CreateBlocker` 的等价物）。
        /// ⚠️ **它和语言下拉那颗同名 `Blocker`**（原版运行时都叫这个名字）⇒ 自检请走本口 / `LangBlockerNode`，
        /// ⛔ 别按名字在窗根下找（会命中哪一颗取决于遍历序）。</summary>
        public Transform DropdownBlockerNode { get { return _ddBlocker; } }


        /// <summary>点「Redeem Code」。原版 = 弹一个兑换码输入框（`PromptContext`）→ `TryRedeemCode` → **发给服务器**。
        /// 输入窗**照原版建**（`#200`，2026-11-02 接上）；只有「提交之后发给服务器」那一跳本仓没有（关服）⇒
        /// 如实出声（用户 2026-09-28 口径「点了没作用就没作用，但不许静默」）。</summary>
        void RedeemCode()
        {
            // = 原版 `GeneralTab.RedeemCode()`（`decomp_full/GeneralTab__RedeemCode.c` 全文 + ILSpy 回读，2026-11-02 B118_W21 现核）：
            //   组一个 `PromptContext`（Title = `Settings/General/RedeemCodePrompt` · Localize = 1 ·
            //   Inputs = [InputData{Name="Code" · Label=`Settings/General/RedeemCodePlaceholder` · ContentType=Standard ·
            //   DefaultValue=null}]）→ `OpenWindow<PromptPopup>(ctx)`；我们 = `PromptPopup.Create(...)` 带同样 `InputData` 再开（类尾 `RedeemCodeInput`）。
            var wm = WindowsManager.Instance;
            if (wm == null) { Debug.LogWarning("[Settings] Redeem Code：场上没有 `WindowsManager` ⇒ 输入窗开不出来（不静默）"); return; }
            RedeemCodeInput(wm);
        }

        /// <summary>点「退出游戏」。= 原版 `SettingsMenu.ExitGamePopup()`（`SettingsMenu__ExitGamePopup.c` 实读）：
        /// **先弹一个确认框**，确认键才真退。
        /// ⚠️ **编辑器里 `Application.Quit()` 无效** ⇒ 那一支**出声**说清（⛔ 不假装退了）。</summary>
        void ExitGame()
        {
            var wm = WindowsManager.Instance;
            if (wm != null)
                // 原版 SettingsMenu.ExitGamePopup：primary(左)=Cancel、second(右)=Exit；Cancel 只关窗，Exit 才退出。
                wm.ShowPopUp(Loc.T(lkExitConfirm), Loc.T(lkExitCancel), null,
                             Loc.T(lkExitOk), () => { Debug.Log("[Settings] 用户确认退出。"); QuitNow(); });
            else { Debug.LogWarning("[Settings] 没有 `WindowsManager` ⇒ 弹不出确认框，直接走退出那一步。"); QuitNow(); }
        }

        static void QuitNow()
        {
#if UNITY_EDITOR
            Debug.LogWarning("[Settings] 在编辑器里 ⇒ **不退出**（`Application.Quit()` 在编辑器里是空操作）。");
#else
            Debug.Log("[Settings] `Application.Quit()`。");
            Application.Quit();
#endif
        }

        // ---- 三颗开关点完的「如实出声」（值都进 `GeneralFlags`；消费者见各自的日志）----
        void ToggleDisableBotsLog()
        {
            Debug.Log("[Settings] Disable Bots → " + (GeneralFlags.DisableBots ? "开" : "关")
                    + "（原版 `GeneralTab.ToggleDisableBots` 只写 `GameStaticData` +0xeb 一位；"
                    + "读它的是**匹配/机器人那条链** —— `Everguild.MatchMakerManager.ChangeToBotBattle` 与 "
                    + "`SearchOpponentManager.GetTimeToWaitForOpponent`（全量反编译里 +0xeb 的读点只有这两处业务代码）。"
                    + "⚠️ **我们这边还没有消费者**：我们的联机是 P2P、没有「搜不到人就把你丢进机器人局」那一跳 ⇒ "
                    + "这一格现在**只把值存下来**（`PlayerPrefs[\"DisableBots\"]`）。**不许让你以为它已经生效。**）");
        }
        void ToggleDisableNotifLog()
        {
            Debug.Log("[Settings] Disable Notifications → " + (GeneralFlags.DisableNotifications ? "开" : "关")
                    + "（原版 `GeneralTab.ToggleDisableNotifications` 写 `GameStaticData` +0xe8，开着时还会调 "
                    + "`PlayerDataManager.SetupFcm()` = **注册推送** ⇒ 整条都在服务器那一侧。"
                    + "⚠️ 我们**没有推送通道** ⇒ 这一格只把值存下来（`PlayerPrefs[\"DisableNotifications\"]`），"
                    + "**不发也不收任何通知**。）");
        }
        void ToggleTouchInputLog()
        {
            Debug.Log("[Settings] Touch input → " + (GeneralFlags.TouchInput ? "开" : "关")
                    + "（原版 `GeneralTab.TouchInputToggle` 写 `GameStaticData` +0x11d 与 +0x12d（手动改过），"
                    + "并在 **Steam Deck** 上顺手 `Cursor.visible = !值`。"
                    + "⚠️ 我们是键鼠版：触屏那条输入路径**没接** ⇒ 只把值存下来（`PlayerPrefs[\"TouchInput\"]`）。）");
        }

        /// <summary>General 页那三颗开关的值（原版是 `GameStaticData` 的三个字节字段）——
        /// 与 `AutoZoom` / `SuperSampling` 同族：静态、唯一一份、`PlayerPrefs` 落盘、`PersistOverride` 给自检。
        /// <para>🔴 **本地没查到的**：那三个字段在 `GameStaticData` 里的**正式字段名**（签名桩不带偏移注释）
        /// ⇒ 落盘键用**它们各自开关的名字**（`DisableBots` / `DisableNotifications` / `TouchInput`），
        /// 这是**我们起的键名**（原版不落 `PlayerPrefs`，它存玩家存档）。</para></summary>
        public static class GeneralFlags
        {
            public const string BotsPrefKey = "DisableBots";              // = 原版 `GameStaticData` +0xeb
            public const string NotifyPrefKey = "DisableNotifications";   // = 原版 `GameStaticData` +0xe8
            public const string TouchPrefKey = "TouchInput";              // = 原版 `GameStaticData` +0x11d / +0x12d

            /// <summary>🔴 **自检注入点**：true ⇒ 只改内存、**不写 `PlayerPrefs`**（本工程规矩：自检不许动玩家的真设置）。</summary>
            public static bool PersistOverride;

            static bool _loaded, _bots, _notif, _touch;

            static void Load()
            {
                if (_loaded) return;
                _loaded = true;
                _bots = PlayerPrefs.GetInt(BotsPrefKey, 0) != 0;
                _notif = PlayerPrefs.GetInt(NotifyPrefKey, 0) != 0;
                _touch = PlayerPrefs.GetInt(TouchPrefKey, 0) != 0;
                // 🆕 2026-12-26（会话447）：原版这三颗写的就是 `GameStaticData` 的同名字段；本仓真源在 PlayerPrefs，
                //   把 `GameStaticData` 的可镜像格同步成**活镜像**（旧码只写 `_bots/_notif/_touch`，镜像停在零值 ⇒
                //   探针/别的模块读 `GameStaticData.touchInput` / `notificationsOn` 会读到旧值）。
                //   ⚠️ 本仓 `GameStaticData` 没有 `noBotsModeOn` 这一格（文件不在本笔白名单）⇒ DisableBots 只有真源 + Prefs，无镜像。
                GameStaticData.notificationsOn = _notif;
                GameStaticData.touchInput = _touch;
            }

            public static bool DisableBots
            {
                get { Load(); return _bots; }
                set { Load(); _bots = value; Save(BotsPrefKey, value); }
            }
            public static bool DisableNotifications
            {
                get { Load(); return _notif; }
                set { Load(); _notif = value; GameStaticData.notificationsOn = value; Save(NotifyPrefKey, value); }
            }
            public static bool TouchInput
            {
                get { Load(); return _touch; }
                set { Load(); _touch = value; GameStaticData.touchInput = value; Save(TouchPrefKey, value); }
            }

            static void Save(string key, bool on)
            {
                if (PersistOverride) return;
                PlayerPrefs.SetInt(key, on ? 1 : 0);
                PlayerPrefs.Save();                         // 同 `WarpforgeAudio`：写完立刻落盘
            }

            /// <summary>自检用：放回**出厂值**（原版 `GameStaticData__cctor` **没有**写这三格 ⇒ 零初始化）。
            /// ⛔ 不动 `PlayerPrefs`。</summary>
            public static void ResetForTest()
            {
                _loaded = true; _bots = _notif = _touch = false;
                GameStaticData.notificationsOn = false; GameStaticData.touchInput = false;
            }

            /// <summary>自检用：**按给定值**放回内存态（`ResetForTest` 放不回玩家的原值）。⛔ 不动 `PlayerPrefs`。</summary>
            public static void RestoreForTest(bool bots, bool notif, bool touch)
            {
                _loaded = true; _bots = bots; _notif = notif; _touch = touch;
                GameStaticData.notificationsOn = notif; GameStaticData.touchInput = touch;
            }
        }

        // ============================================================ 页 1：图像（原版 `Graphics Tab`）

        Transform BuildGraphicsPage(Transform area)
        {
            var page = Node(area, "Graphics Tab", TabsL, TabsT, TabsR, TabsB);
            // 🆕 2026-10-18（波 1b · A1062）：页标题改走语言表 —— 键与页签**同一条**
            //   （先例 = 联机页那条 `OnLangText(PageTitle(page, Loc.T(…)), …)`）。
            //   🔴 **也要挂刷新链**：本页标题是 `Build()` 里只画一次的（换语言只能在 General 页做 ⇒
            //   不登记就**停在旧语言**，见 `_onLabels` 那条「进链的判据只此一条」）。
            OnLangText(PageTitle(page, Loc.T(lkGfxTitle), 4f), () => Loc.T(lkGfxTitle));

            // ① `Quality Selector`：下拉框（左） + 说明字（右）
            var row = Node(page, "Quality Selector", QualL, QualT, QualR, QualB);
            // 🔴 **2026-10-03 就地更正（A17 顺带查出的偏离）**：常态图原来画的是 `40K_button` ——
            // **原版是 `40K_dropdown_field_closed`**（实测 `Main Menu Settings Window>Menu Area>Mask Tabs buttons>
            //  Tab Buttons>Graphics Tab>Quality Selector>Quality DropDown`：**727×102 Simple**；
            //  悬停换成 `40K_dropdown_field_opened`）。普查 §块 4 第 13 行。
            // 会话439 · D3 取证：原版四个下拉根 Image 同为 `40K_dropdown_field_closed` × GenFieldTint，且各有 Arrow；
            // 旧码只在这一颗漏传 tint（发灰暗）也漏画 Arrow（其余三颗：语言/手牌文本/窗口模式均已对）。
            var qualQ = Rect(row, "Quality DropDown", QualL, QualT, QualBoxR, QualB, ArtLangField, QContent, GenFieldTint);
            // 原版 `Quality DropDown/Arrow`：白α遮罩 `40K_dropdown_arrow_closed` × GenArrowTint；20×20、右沿=框右−5、顶=行顶+19.69（与手牌/窗口下拉逐值同）。
            Rect(qualQ.transform, "Arrow", QualBoxR - DdArrowRightInset - DdArrowW, QualT + DdArrowTop,
                 QualBoxR - DdArrowRightInset, QualT + DdArrowTop + DdArrowW,
                 ArtLangArrow, QOverlay, GenArrowTint, true);
            _qualityLabel = Text(row, "Quality Value", QualityName(), QualL + GenCapInset, QualBoxR - GenCapInset,
                                 QualLabelT, QualLabelB, GenCapFontPx, GenCapColor, QText,
                                 null, 0f, 18f, 40f, 14f, 45f, 10f);   // B106_W15：小屏档 45/10（§3·11 画质下拉 caption）
            if (_qualityLabel != null)
                AlignLeft(_qualityLabel, new PxRect(QualL + GenCapInset, QualLabelT, QualBoxR - GenCapInset, QualLabelB));
            // 🆕 2026-12-26（会话447 · 账号界面域）：原版 `GraphicsTab` 换语言时 caption 跟着选项文本重算
            //   （`Quality DropDown > Label` 是选中项 `Settings/Graphics/<档名>` 的本地化译文）。旧码只在
            //   `ChooseQualityOption` 里改这行字，没登记 `_onLabels` ⇒ 开着窗切语言后画质帽字停在旧语言面
            //   （`_tihCap` / `_winCap` 早已登记，只有这一颗漏了）。登记后 `RefreshTexts` 会重新 `QualityName()`。
            OnLangText(_qualityLabel, QualityName);
            // 🔴 **2026-10-10（`A1210①`）就地更正（铁律 5）**：这一颗原来传 `FontLabel`（40）+ **白** +
            //   框 `QualL + 20 … QualBoxR − 40`（= 571.52…912.18，宽 **340.66**）—— **三样都不是原版的**，
            //   而且那三个数**没有出处**（`FontLabel` 自己的注释就写着「判据未定」）。
            //   原版那一颗 = `Quality Selector > Quality DropDown > Label`（`TMP_Dropdown.m_CaptionText`）：
            //   **字号 18 · 基准 14 · 自适应 `18~40` · 折行 0 · `Left/Middle` · 色 `(0.67,0.67,0.67,1)` 灰**、
            //   左右内缩 **10**。框 / 出处 → `QualLabelT` 那条 doc（⛔ 别抄第二份），
            //   判据全文 → `资料/普查产出_第十会话/R4_布局刻度族查实.md` §3·②。
            //   ⚠️ 字号 / 色 / 内缩**复用 `GenCap*`**（同一个 `TMP_Dropdown` 模板 ⇒ 同值），⛔ 别各抄一份。
            //   ⚠️ `Left/Middle` 要显式 `AlignLeft` —— `MenuDraw.Text` 默认把文字块**居中**放在锚点上
            //   （`MenuDraw.AlignLeft` 那条 doc），不调就会与右对齐的件叠字（语言那颗 `_langCap` 同一做法）。
            // ⚠️ **如实记一处「传了但不生效」**：那道共用闸是 `fontPx > autoMinPx`（`MenuDraw.TextCore`），
            //   而这一颗原版 `m_fontSizeMin` **恰等于 `m_fontSize`（18/18）** ⇒ 与语言下拉那颗**逐字同一条**
            //   （见 `_langCap` 那个调用点），传了也**不会**进 `SetAutoFitBox`。参数照原版接上（闸一放宽它就活），
            //   ⛔ **不许为了让这一颗生效而把 `autoMinPx` 往下改**（那是发明一个原版没有的值）。
            // 🆕 2026-10-18（波 1b · A1062）：这一行的字改走语言表（键 `Settings/Graphics/SelectQuality`）。
            //   ⚠️ **节点名 `Quality selector text` 不动**（自检 `FindChild` 靠它）。
            //   🔴 **挂 `_onLabels`**：本页是 `Build()` 里只画一次的（判据 = `_onLabels` 那条
            //   「进链的判据只此一条」）⇒ 不登记的话开着窗换语言会**停在旧语言**。
            var lb = Text(row, "Quality selector text", Loc.T(lkGfxQuality), QualTextL, QualR, QualT, QualB,
                          FontRowLabel, Color.white, QText,
                          null, QualR - QualTextL, 29f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11）
            // 🆕 **2026-10-19（A1181）**：原版 `Quality Selector > Quality selector text` 逐字段实读
            //   `29 / 42 / 36 · 折行 1`（⚠️ 同一台 prefab 里 `Text In Hand Selector` 那颗**也**叫这个名字、
            //   四格**逐值相同** ⇒ 两颗各建一处、都照这四格传；T17 起那颗已建，见下面 ② ）。
            if (lb != null) AlignLeft(lb, new PxRect(QualTextL, QualT, QualR, QualB));
            OnLangText(lb, () => Loc.T(lkGfxQuality));
            // 🆕 **2026-10-17（T17）**：画质那颗从「点一下换下一个」改成**真下拉**
            //   （原版 `Quality DropDown` 是 `Image + TMP_Dropdown`、带一个出厂关着的 `Template`；
            //   判据 = `GraphicsTab__GraphicsQualityDropdownChange` / `GraphicsTab__OnSetup.c:44-114`）。
            _ddQuality = BuildDropdown(qualQ.transform, QualL, QualT, QualBoxR, QualB,
                                       QualityOptionLabels, QualityOptionIndex, ChooseQualityOption,
                                       "Graphics > Quality Selector");
            // 🆕 **2026-10-19（战斗线 `T16`）**：命中区按原版 `m_RaycastPadding` 外扩（见 `QualityPad`）。
            var qualHitR = MenuDraw.PaddedRect(new PxRect(QualL, QualT, QualBoxR, QualB), QualityPad);
            Hit(row, "QualityHit", qualHitR.x1, qualHitR.y1, qualHitR.x2, qualHitR.y2,
                QOverlay, () => ToggleDropdown(_ddQuality),
                qualQ, "40K_dropdown_field_closed", selectedArt: ArtLangFieldSel);

            // ② 🆕 **2026-10-17（T17）**：`Text In Hand  Selector`（原版 `Graphics Tab` 第二行、
            //   VLG spacing 23 ⇒ 行顶 = 画质行底 327.10 + 23.0 = **350.10**）。
            //   原版 `Text in Hand DropDown`（400.666 × 59.3985）+ `Template`；出厂 `m_IsActive = 1`。
            //   🔴 **运行时显示与否（本笔查清）**：`GraphicsTab__OnSetup` 尾部那段链式 `SetActive` 按
            //   **字段偏移**逐条对上号了 —— `GraphicsTab` 序列化字段序 = `0x30 smallScreenToggle` ·
            //   `0x38 hiFPS` · `0x40 superSampling` · `0x48 extendedCompatibility` · `0x50 autoZoom` ·
            //   `0x58 qualityDropdown` · **`0x60 cardsTextInHandDropdown`** · `0x68 vsync` · `0x70 fpsLimit`；
            //   那几处 `SetActive` 只碰 0x38(关) / 0x48(关) / 0x68(开) / 0x70 的父(开)
            //   ⇒ **没有一处碰 0x60 或它的父** ⇒ **运行时是显示的**（不是出厂关）。
            {
                var tihRow = Node(page, "Text In Hand Selector", TihL, TihT, TihR, TihB);
                var tihFld = Node(tihRow, "Text in Hand DropDown", TihL, TihT, TihBoxR, TihB);
                var tihBg = Rect(tihFld, "bg", TihL, TihT, TihBoxR, TihB, ArtLangField, QContent, GenFieldTint);
                // caption = 原版 `Text in Hand DropDown > Label`（fs 18 · base 14 · auto 18~40 · 折行 0 · 灰 (0.67)）
                _tihCap = Text(tihFld, "Label", TextInHandOptionLabels()[TextInHand.Value],
                               TihL + GenCapInset, TihBoxR - GenCapInset, TihT + DdCapTop, TihB - DdCapBottom,
                               GenCapFontPx, GenCapColor, QText, null, 0f, 18f, 40f, 14f, 45f, 10f);   // B106_W15：小屏档 45/10（§3·11 手牌下拉 caption）
                if (_tihCap != null)
                    AlignLeft(_tihCap, new PxRect(TihL + GenCapInset, TihT + DdCapTop,
                                                 TihBoxR - GenCapInset, TihB - DdCapBottom));
                OnLangText(_tihCap, () => TextInHandOptionLabels()[TextInHand.Value]);
                // 箭头：20×20 · 右沿 = 框右 − 5 · 顶 = 行顶 + 19.69（与画质那颗逐值相同）
                Rect(tihFld, "Arrow", TihBoxR - DdArrowRightInset - DdArrowW, TihT + DdArrowTop,
                     TihBoxR - DdArrowRightInset, TihT + DdArrowTop + DdArrowW,
                     ArtLangArrow, QOverlay, GenArrowTint, true);
                // 行右说明字（原版节点名**也叫** `Quality selector text`；fs 42 · base 36 · auto 29~42 · 折行 1）
                Func<string> tihText = () => UiTerm("Settings/Graphics/SelectTextOfCardsInHand",
                                                    "Text for cards in hand", TihTermWhere);
                var tihLb = Text(tihRow, "Quality selector text", tihText(),
                                 TihTextL, TihR, TihT, TihB, FontRowLabel, Color.white, QText,
                                 null, TihR - TihTextL, 29f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11）
                if (tihLb != null) AlignLeft(tihLb, new PxRect(TihTextL, TihT, TihR, TihB));
                OnLangText(tihLb, tihText);
                _ddTextInHand = BuildDropdown(tihFld, TihL, TihT, TihBoxR, TihB,
                                              TextInHandOptionLabels, () => TextInHand.Value, ChooseTextInHandOption,
                                              "Graphics > Text In Hand");
                Hit(tihRow, "TextInHandHit", TihL, TihT, TihBoxR, TihB, QOverlay,
                    () => ToggleDropdown(_ddTextInHand), tihBg, ArtLangField, selectedArt: ArtLangFieldSel);
            }
            Debug.Log("[Settings] 图像页：这一列照原版运行时那**两种**排法 —— "
                    + "`Small Screen UI`(第 0 行) · **`Auto Zoom`(第 1 行, A172 补)** · "
                    + "**`Use super sampling`(第 2 行, A176 补)** · `VSync` / **`FPS limit` 滑块**；"
                    + "后两行的格位号**看那一行在不在**（`SuperSamplingRow` 那条注释）："
                    + "不在 ⇒ `VSync`(2) · `FPS`(3)、内容高 346.923；在 ⇒ `VSync`(3) · `FPS`(4)、内容高 427.564。"
                    + "🔴 旧值（A165/A168/A170）把 `VSync`/`FPS` 摆在**第 5 / 6 行** —— 那是 `menu_dump` 按"
                    + "「7 行全在」排出来的**编辑器快照**；运行时 `Hi FPS` 与 `Android extra compatibility` **都不在**"
                    + "（`GraphicsTab.OnSetup` 尾部链式 `SetActive` 无条件跑，VA 反汇编钉死）⇒ **格位号整体提前 3 格**。"
                    + "⇒ 两支**都塞得进视口**（内容高 ≤ 427.57 < 视口高 521.51）⇒ **不裁切、也没有可停留的滚动范围**"
                    + "（= 原版：`Content.m_SizeDelta.y = 300` + CSF `m_VerticalFit = 0` ⇒ `CalculateOffset` 恒 0；"
                    + "Elastic 下能抖/回弹但停不住）。"
                    + "⛔ **没建的**：`Hi FPS` · `Android extra compatibility`"
                    + "（运行时被 `OnSetup` 的链式 `SetActive` 关掉，原版也不画）。"
                    + "✅ **2026-10-17（T17）`Text In Hand  Selector` 已补建、且运行时是显示的**"
                    + "（那段 `SetActive` 按字段偏移逐条对过：只碰 0x38/0x48/0x68/0x70，**没有一处碰 0x60**）。"
                    + "✅ **A176 起 `Use super sampling` 建了、也真接上了**（原先那份「没建，因为没超采样能力、建了就是假开关」"
                    + "的说明已作废）：它写的是 URP `renderScale` 1.0↔2.0，判据与落地见 `SuperSampling` 那个类。");

            // ② 这一列 = **真的 `Scroll View`**（原版 `ScrollRect` + `Viewport(RectMask2D)` + VLG `Content`）
            //    里面装的是那几行（**0 起**：第 0 行 = Small Screen UI · 第 1 行 = Auto Zoom ·
            //    第 2 行 = Use super sampling（**只在允许超采样的档**）· Vsync · FPS limit
            //    —— 两种排法见 `SmallScreenRow` 那条注释）。
            //    🔴 第 0 行是 **A165** 补的（原版 `GraphicsTab.smallScreenToggle`）、第 1 行是 **A172** 补的
            //    （原版 `GraphicsTab.autoZoom`）、第 2 行是 **A176** 补的（原版 `GraphicsTab.superSampling`）；
            //    ⚠️ **Small Screen UI 的文案是我们写的**：原版那颗 `Label` 的 `m_text` 是**西班牙语**
            //    `'Aumentar tamaño de UI'`（= 把 UI 放大），TMP 上**没挂 I2 词条** ⇒ 英文正式文案本地拿不到
            //    （同文件头 ② 那条口径）。`Auto Zoom` 那颗原版印的就是英文 `'Auto zoom'` ⇒ 照抄；
            //    `Use super sampling` 那颗原版印的是西语 `'Sobremuestreo'` ⇒ 同 ② 的口径写英文（**我们的选择**）。
            //    🆕 **2026-10-06（A170）**：A168 那版把第 5、6 两行**上移 67.34**当临时落法 —— 本件改成
            //    **照原版搭滚动视图**、两行回原位（`GfxRowsShift` 已删）；**A172** 再把格位号整体提前 3 格。
            //    结构 / 每一条字段的出处 → 上面那组 `GfxScroll*` 常量的注释。
            //    · `Viewport` 的矩形就是**裁切边界**（原版挂 `RectMask2D`）⇒ 存进 `_gfxClip`，
            //      画这一列的内容时**每次都带着它**（`MenuDraw` 的 `Rect`/`Nine`/`Text`/`Hit` 都吃 `clip`）。
            //    · `MenuScroll` 是**全壳唯一一份滚动实现**（`Shell/MenuScroll.cs`）—— 接线复用，别自己写偏移/夹取。
            {
                // 🔴 A176：内容高/格位号**看那一行在不在**（判据只此一处 —— `SuperSampling.RowVisible` 与
                //    `RebuildGfxRows` 用的是同一个口，⛔ 别在这儿另推一遍）。
                bool withSS = SuperSampling.RowVisible;
                var sv = Node(page, "Scroll View", GfxScrollL, GfxScrollT, GfxScrollR, GfxScrollB);
                _gfxClip = Screen(GfxViewL, GfxScrollT, GfxViewR, GfxScrollB);
                // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：这颗 `Viewport` 就是**裁切状态的载体**
                //    （= 原版 `Scroll View/Viewport` 那个 `RectMask2D`）—— 参数取原版实读的全 0。
                //    矩形 = `_gfxClip`（**逐字段同值**：本地那个 `Node(…, float×4)` 助手也是 `Screen()` 出来的）
                //    ⇒ 与迁移前「逐件把 `_gfxClip` 当 `clip` 传」逐位同值。
                //    ⚠️ `_gfxClip` 从此**只当滚动区的视口矩形**用（`MenuScroll.TopAligned` /
                //    `GfxScrolledPx`）—— **不再当 `clip` 传**（传了就是显式覆盖 ⇒ 节点白挂，见 `Resolve` 第 1 支）。
                var vp = ViewportClip.Hang(sv, "Viewport", _gfxClip.Value,
                                           Vector4.zero, Vector2Int.zero).transform;
                // 🔴 **重建窗口时先撤掉上一批滚动区**（`Build()` 每次开窗都跑、子节点全删了重建，而
                //    `Owner` 是这个**窗口根**（重建时它不死）⇒ 光靠「宿主销毁」判不出旧条目已经没用）。
                //    判据与那颗地雷 → `Shell/PlayerProfileWindow.cs` 里那条「重建窗口时先撤掉上一批滚动区」注 / `PointerLayer.UnregisterOwnedBy`。
                PointerLayer.UnregisterOwnedBy(gameObject);
                // 内容高（346.923 或 427.564）**都比视口高 521.5072 矮** ⇒ 可滚范围 = **0**（`MaxOffset`/`ClampHi`
                // 都被夹成 0 —— 照原版 `AdjustBounds`，2026-10-09 A269）⇒ 这一列**停不住任何位移**
                // （= 原版 `CalculateOffset` 恒 0）；Elastic 仍能抖/回弹（同原版）。
                // （`MenuScroll` 活在**画布 px** 那一帧里，同本窗其余量测口径 ⇒ 内容高要 × `RootScale`。）
                _gfxScroll = MenuScroll.TopAligned(_gfxClip.Value, GfxContentH(withSS) * RootScale, 1f);   // 原版 `Graphics Tab/Content/Scroll View` = 1.0（D_N29）
                // 原版 `ScrollRect.m_MovementType = 1`（**Elastic**：拖过头有橡皮筋、松手回弹）
                // —— `MenuScroll.Elastic` 默认 `false`（Clamped），这里是**逐处不同**的那一格，必须显式给。
                _gfxScroll.Elastic = true;
                _gfxScroll.Owner = gameObject;      // 切到别的页签 / 关窗 ⇒ 指针层跳过它
                _gfxScroll.OnChanged = RebuildGfxRows;   // ⚠️ 滚轮只改 `Offset`、**画是调用方的事**（不接 = 滚了什么都不动）
                PointerLayer.RegisterScroll(_gfxScroll); // 滚轮才会找到它
                _gfxContent = Node(vp, "Content", GfxViewL, GfxScrollT, GfxViewL + (ChkR - ChkL),
                                   GfxScrollT + GfxContentH(withSS));
                _gfxContentWithSS = withSS;         // 记下这一份滚动区是按哪一支建的（见 `RebuildGfxRows`）
            }
            // ③ 四行内容（**都建在 `Content` 底下**，按 `MenuScroll.Offset` 偏移、由 `_gfxClip` 裁）
            //    ⚠️ 序：先把档位定下来（开窗那一次**只摆值、不写帧率** = 原版 `OnSetup` 的 `SetValueWithoutNotify`），
            //    再建行 —— 建行时按 `_fpsIndex` 摆滑块（`PlaceFps`）。
            //    🔴 **2026-10-31（B109_E1）初值源 = 原版那一格**：`GraphicsTab__OnSetup.c` 那颗 `fpsLimit` Slider 的「只摆值」
            //    读的是 `GameStaticData.FPSLimit`(`+0x128`)（与紧邻的 `vsync.SetIsOnWithoutNotify(GameStaticData.vsync)` 同族；
            //    ILSpy 同处译成 `Indirect call…+438` 未解析）。旧写法读 `Application.targetFrameRate` = **已应用**值（开机还是 −1）
            //    ⇒ 玩家存过的档位（`LocalPlayerData.fpsLimit` → `LoadPlayerData` → `GameStaticData.FPSLimit`）摆不出来。
            SetFpsIndex(GameStaticData.FPSLimit, false);
            RebuildGfxRows();
            return page;
        }

        /// <summary>这一列那一份滚动区（自检读它：档位 / 视口 / 能滚多远 / 直的还是横的）。</summary>
        public MenuScroll GfxRowsScroll { get { return _gfxScroll; } }
        /// <summary>这一列的 `Content` 节点（自检量「四行在不在里头」）。</summary>
        public Transform GfxContent { get { return _gfxContent; } }

        /// <summary>这一列那一份滚动区 / 内容节点 / **视口矩形**（**画布 px**）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）：这个字段的语义变了** —— 它现在**只是滚动区的视口矩形**
        /// （`MenuScroll.TopAligned` / `GfxScrolledPx` 用），**不再是「这一列所有件的 `clip`」**：
        /// 裁切状态已经长在 `Viewport` 那颗 `ViewportClip` 上（`BuildGraphicsPage` 里 `Hang` 的那一句），
        /// 本页**一处都不再把 `_gfxClip` 当 `clip` 传**（传了就是显式覆盖 ⇒ 节点白挂，静默）。
        /// ⚠️ 判据没变：原版那层 `RectMask2D` 对图与文字一视同仁（判据 → `MenuDraw.ClipRect` / `ClipText`）。</summary>
        MenuScroll _gfxScroll;
        Transform _gfxContent;
        PxRect? _gfxClip;
        /// <summary>这一份滚动区是按「超采样那一行**在**」哪一支建的（`null` = 还没建过）。
        /// 🔴 只用来判「行集变了没有」—— `MenuScroll.ContentX2` 是**那一行在不在**的函数，
        /// 而自检有一节会**人为撑高内容**验滚动 ⇒ 不能每次重建都无条件写回去（会把它的临时值冲掉）。</summary>
        bool? _gfxContentWithSS;

        /// <summary>这一列当前的滚动量（**未缩放设计 px**）= `MenuScroll.Offset ÷ RootScale`。
        /// 行顶统一减它 —— `Screen()` 是仿射的，所以设计坐标减 `d` = 画布坐标正好减 `0.9d`。</summary>
        float GfxScrolledPx { get { return _gfxScroll != null ? _gfxScroll.Offset / RootScale : 0f; } }

        /// <summary>重画这一列的那几行（滚轮/拖拽改了偏移、或窗口重建时调）。
        /// ⚠️ 「先清再建」—— `MenuScroll.OnChanged` 会重入（同 `BattleLogTab.RebuildRows` 那条）。
        /// ⚠️ 视口外的整块**由 `MenuDraw` 自己挡掉**（`clip` 全覆盖 ⇒ 图/文字/命中区都不会建出来，
        /// 等价原版 `RectMask2D` 的渲染与射线两面）⇒ 这里**不**另写一份 `Intersects` 判断
        /// （两处写同一条规则 = 迟早不一致，CLAUDE.md §三）。
        /// 🔴 **行集 = 原版运行时那一支**（`SmallScreenRow` 那条注释里的两种排法）——
        /// ⛔ 别改动它们的顺序/序号：序号错一格，整列的 y 就错 80.641。
        /// <para>🆕 **2026-10-10（A176）**：多了一行 `Use super sampling`，它的**在/不在**由
        /// `SuperSampling.RowVisible`（= 当前画质档允不允许）说了算，并且**连带动两件事**：
        /// ① 后面两行的**格位号**（原版 VLG 跳过 inactive 子件 ⇒ 后面两行自己往上挪一格）；
        /// ② `MenuScroll` 的**内容高**（346.923 ↔ 427.564）。判据只此一处。</para></summary>
        public void RebuildGfxRows()
        {
            if (_gfxContent == null) return;

            // 🔴 那一行在不在 —— `Rebuild` / `BuildGraphicsPage` / 自检都读这一个口（⛔ 别各推一遍）
            bool withSS = SuperSampling.RowVisible;
            // 行集真变了才动 `MenuScroll` 的内容高（见 `_gfxContentWithSS` 那条：自检会人为撑高它）
            if (_gfxScroll != null && _gfxContentWithSS != withSS)
            {
                _gfxContentWithSS = withSS;
                _gfxScroll.ContentX2 = _gfxScroll.ContentX1 + GfxContentH(withSS) * RootScale;
            }

            // 🆕 2026-10-18（设置窗未接的标签）：**重建行之前先清那条短链** ——
            //   本方法挂在 `_gfxScroll.OnChanged` 上（**每滚一格都跑**），下面那几行是**整批重建**的
            //   ⇒ 不清就会每次滚动都往链上加几条指向**刚刚被 `ClearChildren` 销毁**的 `Label` 的闭包
            //   （守卫静默跳过 ⇒ 不报错、无界增长）。清完由下面各自的 `OnGfxRowText` 重新登记。
            _gfxRowLabels.Clear();
            MenuDraw.ClearChildren(_gfxContent);
            // 🆕 2026-10-18（波 1b · A1062）：这一行的字改走语言表（键 `Settings/Graphics/IncreaseUISize`）。
            //   🔴 `nodeName` 那个形参**同时当节点名与显示字** ⇒ 用 `labelText` + `takeLabel` 把两个身份**拆开**
            //   （形状照上一行 `Auto Zoom` 的先例）：节点名仍是 `"Small Screen UI"`（⛔ 不动），
            //   画出来那行字走键；登记走 `_gfxRowLabels` 那条**短链**（本列的行每滚一格都被整批重建）。
            Func<string> ssuText = () => Loc.T(lkGfxSmallUI);
            BuildCheckRow(_gfxContent, "Small Screen UI", SmallScreenRow, () => SmallScreenUI.Enabled, ToggleSmallScreenUI,
                          ssuText, l => OnGfxRowText(l, ssuText));
            // 🆕 **2026-10-07（A172）**：`Auto Zoom` —— 原版运行时**一直在**的那一行（`GraphicsTab.autoZoom`）。
            // 原版那颗 `Label` 的 `m_text` 印的就是英文 `'Auto zoom'` ⇒ 照抄（不像另两颗是西语）。
            // 🆕 **2026-10-18（第四会话 · 「设置窗未接的标签」· 调度台已放行）**：文字改走表里的键。
            //   判据 = 键 `Settings/Graphics/AutoZoom`（`Loc.cs`），EN 列逐字 = 原版那颗 TMP 的 `Auto zoom`、
            //   ZH「自动缩放」= `zh_CN.csv:57`（**近邻**：`Auto Zoom` 大写 Z）⇒ **英文档零变化、中文档由英文变中文**
            //   （原来中文档也印英文）。⛔ **节点名仍是上一行的 `"Auto Zoom"`** —— 节点名不进本地化。
            //   ⚠️ 这一行的字样**随 `RebuildGfxRows()` 整批重建**（每滚一格都跑）⇒ 挂 `_gfxRowLabels` 短链，
            //   由本行尾那个 `takeLabel` 把它交回来（⛔ 不在 `BuildCheckRow` 内部登记 —— 见那一行的注释）。
            Func<string> azText = () => Loc.T(lkGfxAutoZoom);
            BuildCheckRow(_gfxContent, "Auto Zoom", AutoZoomRow, () => AutoZoom.Enabled, ToggleAutoZoom,
                          azText, lb => OnGfxRowText(lb, azText));
            // 🆕 **2026-10-10（A176）**：`Use super sampling`（原版 `GraphicsTab.superSampling`）。
            // 🔴 **节点照原版一直建**（原版 prefab 里它一直在，`menu_dump` 那一列排第 4 个；组名 `Use super sampling`
            //   —— 与 dump 的 GO 名逐字一致），**在不在画面上由 `SetActive` 说了算** =
            //   原版 `GraphicsTab__ConfigureSuperSamplingVisibility.c:29` 那一句
            //   `SetActive(toggleGO, !isMobilePlatform & allowSuperSampling)`。
            //   ⇒ 我们的门 = `SuperSampling.RowVisible`（🔴 **2026-10-29（W2）**：直接读原版同一格
            //   `GameStaticData.graphicsQuality == Ultra` ∧ `!isMobilePlatform`；旧的「案 (a)：`PC` 档等价物」已作废）。
            // ⚠️ 文案：原版那颗 `Label` 的 `m_text` 是**西班牙语** `'Sobremuestreo'`（TMP 挂的是 `Localize` 那一套，
            //   本地没有英文正式文案）⇒ 照文件头 ② 的口径写英文 `Use super sampling`（**我们的选择**）。
            // 🆕 2026-10-18（波 1b · A1062）：同上 —— 节点名仍是 `"Use super sampling"`（⛔ 不动），
            //   画出来那行字走键 `Settings/Graphics/EnableSuperSampling`（ZH `超采样` / EN `Use super sampling`
            //   ⇒ **英文档零变化**，同 `Auto Zoom` 那条的处理）。
            Func<string> ssAaText = () => Loc.T(lkGfxSuperSamp);
            var ssRow = BuildCheckRow(_gfxContent, "Use super sampling", SuperSamplingRow,
                                      () => SuperSampling.Enabled, ToggleSuperSampling,
                                      ssAaText, l => OnGfxRowText(l, ssAaText));
            if (ssRow != null) ssRow.gameObject.SetActive(withSS);
            // 🆕 2026-10-18（波 1b · A1062）：同上 —— 节点名仍是 `"VSync"`（⛔ 不动）；
            //   键 `Settings/Graphics/Vsync` 两边**逐字都是 `VSync`**（本包唯一一条原版 TMP 就是英文的）
            //   ⇒ 这一行**中英文档都不变字**，接键的意义是「**换语言时它跟着刷新**」。
            Func<string> vsText = () => Loc.T(lkGfxVsync);
            BuildCheckRow(_gfxContent, "VSync", withSS ? VsyncRowSS : VsyncRowNoSS,
                          () => GameStaticData.vsync, ToggleVsync,   // 原版 `GraphicsTab.OnSetup`：`vsync.SetIsOnWithoutNotify(GameStaticData.vsync)`（⛔ 别读 `QualitySettings.vSyncCount` —— 那是**已应用**值，关窗之前不会变）
                          vsText, l => OnGfxRowText(l, vsText));
            BuildFpsRow(_gfxContent, withSS ? FpsRowSS : FpsRowNoSS);
        }

        Label _qualityLabel;

        /// <summary>这一列里的一行「方框 + 文字 + 整行命中区」。**返回那一行的节点**（A176 起：超采样那一行
        /// 要拿它 `SetActive` —— 见 `RebuildGfxRows`）。
        /// 🔴 行顶 = 原版那一列 VLG 排出来的第 `row` 格（`ChkT + row × ChkRowStep`）**减去当前滚动量**
        /// （`GfxScrolledPx` —— 现在恒 0）⇒ 格位号就是绝对版面。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：三件原来都带 `_gfxClip`（显式 `clip`）——
        /// **现在都不传了**（`clip` 形参缺省 `null`）⇒ `MenuDraw.*` 沿父链解析到 `Viewport` 那颗
        /// `ViewportClip`。⛔ 别再把 `_gfxClip` 当 `clip` 传回来：形参非空 ⇒ `Resolve` 第 1 支 ⇒
        /// **节点白挂**（静默，唯一痕迹 = `ViewportClip.NodeShadowedByParam`）。
        /// <para>🆕 **2026-10-18（第四会话 · 设置窗未接的标签）**：末尾多一颗可选 `takeLabel` ——
        /// **本方法【不】自己登记语言链**（它是 4 行共用的，且这一列的行**每滚一格都被 `RebuildGfxRows()`
        /// 整批重建** ⇒ 谁登记谁就得替那批闭包管生命周期）⇒ 只把刚建出来的那颗 `Label` **交回给调用点**，
        /// 登记与否由调用点决定（波 1b 起 = 4 行 `BuildCheckRow` **全都**要 —— 各把 `labelText` 交回来）。</para></summary>
        Transform BuildCheckRow(Transform content, string nodeName, int row, Func<bool> state, Action onClick,
                                Func<string> labelText = null, Action<Label> takeLabel = null)
        {
            float t = ChkT + row * ChkRowStep - GfxScrolledPx, b = t + ChkRowH;
            var n = Node(content, nodeName, ChkL, t, ChkR, b);
            // 🔴 **2026-10-19（`N70` P0-3）**：方框 = `40K_dropdown_bg` + **绿色 ColorTint**（原版那颗
            //   `m_TargetGraphic`），勾 = `CheckMark`（原版 `graphic`）⇒ 开/关**只切勾**。
            //   判据与改前/改后的对照 → `ToggleGreenNor` 那段 doc（⛔ 别退回 `40K_toggle_on/off` 换图）。
            var box = Rect(n, "Toggle", ChkL, t, ChkL + 119f, b, ArtToggleBox,
                           QContent, null, true);
            var chk = Rect(n, "CheckMark", ChkL, t, ChkL + 119f, b, ArtToggleCheck, QOverlay, null, true);
            if (chk != null) chk.gameObject.SetActive(state());
            var lb = Text(n, "Label", labelText != null ? labelText() : nodeName, ChkL + 130f, ChkR, t, b,
                          FontRowLabel, Color.white, QText,
                          null, ChkR - (ChkL + 130f), 29f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 图像页勾选行）
            // 🆕 **2026-10-19（A1181）**：上面那三格（`29 / 42 / 36` + 折行 1）= 原版这一列**四行**的
            //   `… Toggle > Label` 逐颗实读（`Small Screen Size Toggle` · `Auto Zoom Toggle` ·
            //   `Use super sampling` · `VSync`）—— 四颗**逐值相同**，所以收在这一处（⛔ 别在四个调用点各写一遍）。
            //   ⚠️ 折行宽 = 本格框宽：原版那四颗的宽是 `HorizontalLayoutGroup`（`ctrlW=1`）排出来的，
            //   prefab 里读到的是 `0×0` 模板位 ⇒ **这一格没有字段值可抄**（如实登记，见 `Text` 的注释）。
            if (lb != null) AlignLeft(lb, new PxRect(ChkL + 130f, t, ChkR, b));
            // 🆕 2026-10-18（设置窗未接的标签）：把刚建出来的那颗字**交回调用点**（⛔ 本方法自己不登记语言链
            //   —— 理由见签名上方那段：这一列的行每次滚动都被整批重建）。
            if (takeLabel != null) takeLabel(lb);
            var hitNode = Hit(n, "Hit", ChkL, t, ChkR, b, QOverlay, () =>
            {
                onClick();
                // 切完只换**勾**与字（**别重建 quad** —— 重建会一层层叠上去，旧的那张还在）。
                // 🔴 **2026-10-19（`N70` P0-3）**：原来这里换的是方框贴图（`ArtToggleOn/Off`）——
                //   原版 `changeSpriteOnValueChange = 0`，方框永远是 `40K_dropdown_bg`，变的只有 `CheckMark`。
                if (chk != null) chk.gameObject.SetActive(state());
                if (lb != null && labelText != null) lb.SetText(labelText());
            }, null, null, null, clickCue: WindowSounds.SelectToggleCue);
            // 🔴 **2026-10-19（`N70` P0-3）**：悬停/按下反馈 —— 原版 `m_Transition = 1`，色偏打在**方框**上
            //   （命中区那颗 quad 是透明的，打上去看不见）。三格逐值 = `ToggleGreen*` 那四个常量。
            var wb = hitNode != null ? hitNode.GetComponent<WindowButton>() : null;
            if (wb != null)
            {
                // 🔴 **正确映射**：原版最终色 = 图形 `m_Color`(白) × `m_Colors` 状态色 ⇒ 图形基准色保持白，
                //   四格换成原值（`NormalKey` 那格见 `WindowButton.NormalKey` 的 doc —— 写成基准绿会变成绿×绿）。
                wb.NormalKey     = ToggleGreenNor;
                wb.HighlightKey  = ToggleGreenHl;
                wb.PressedKey    = ToggleGreenPr;
                wb.SelectedKey   = ToggleGreenSel;
                if (box != null) wb.TintOn(box);
                // ⚠️ 构建期没人 Enter/Exit ⇒ 立刻把 Normal 色写上去（原版 `OnEnable` 是 instant 切 Normal）。
                wb.ApplyTintInstant();
            }
            return n;
        }

        /// <summary>画质档的**显示名** = `Settings/Graphics/<枚举名>`（原版那颗下拉的 caption 就是选中项的
        /// 本地化文案 —— `GraphicsTab__OnSetup` 用同一串建选项）。
        /// 🔴 **2026-10-29（W2）**：不再用 `QualitySettings.names`（那是我们自设计的两档 `Mobile`/`PC`）。</summary>
        static string QualityName()
        {
            var q = (GameStaticData.EverguildQualitySetting)QualityOptionIndex();
            return QualTerm("Settings/Graphics/" + q, q.ToString());
        }

        /// <summary>同上，给 `VSync` 那行用（`QualitySettings.vSyncCount` 也会写脏工程设置）。</summary>
        public static Action<int> VSyncSetterOverride;

        static void ApplyVSync(int count)
        {
            if (VSyncSetterOverride != null) { VSyncSetterOverride(count); return; }
            QualitySettings.vSyncCount = count;
        }

        static string FpsText()
        {
            int f = FpsOfIndex(GameStaticData.FPSLimit);   // 🔴 2026-10-31（B108_A10 · AUD05 S2）：读**待应用**值（原版 `GameStaticData.FPSLimit`）；⛔ 别读 `Application.targetFrameRate` —— 关窗之前它还是旧值，弹出来的话会是**上一档**
            // 🆕 2026-10-18（波 1b · A1062）：这两句改走语言表（键 `Settings/Graphics/FpsText/{Unlimited,Value}`）。
            //   键值**逐字 = 原来那两句**（`unlimited` / `{0} fps`）⇒ **英文档零变化**、中文档由英文变中文。
            //   ⚠️ 它是 `static` ⇒ 只能读 `Loc`（静态类）—— 别在这儿碰实例成员。
            return f <= 0 ? Loc.T(lkFpsUnlimited) : string.Format(Loc.T(lkFpsValue), f);
        }

        // 🔴 **2026-10-17（T17）**：`CycleQuality()`（点一下换下一个）**已删** —— 那是旧实现，
        //   原版那颗是 `TMP_Dropdown`（点开列表、点哪项生效哪项）。等价动作搬进 `ChooseQualityOption()`：
        //   写 `GameStaticData.graphicsQuality` + 置脏位 → 重算超采样那一行（= 原版
        //   `GraphicsQualityDropdownChange.c:58` 的 `ConfigureSuperSamplingVisibility()`）→ 状态行出声。
        //   （🔴 2026-10-29 W2：这里原来的 `ApplyQuality(档)` 已删 —— 原版**不当场应用**，见那个方法。⛔ 别复活成循环。）

        void ToggleVsync()
        {
            GameStaticData.vsync = !GameStaticData.vsync;             // 原版 `GameStaticData.vsync`（GameStaticData.cs:248，出厂 true）
            ApplyGraphicsChangesOnClose = true;                       // 原版 `GraphicsTab__VSyncToggleClick.c`：**只写值 + 置脏位**，关窗才应用
            // 🆕 2026-10-18（波 1b · A1046/A1062）：`{0}` = 开/关（键 `MainMenu/General/{On,Off}`）。
            _flash = string.Format(Loc.T(lkFlashVsync), GameStaticData.vsync ? Loc.T(lkOn) : Loc.T(lkOff));
            Debug.Log("[Settings] " + _flash + "（改动在**关设置窗**时应用 —— 原版 `SettingsMenu.Close → ApplyGraphicsQuality`）");
        }

        /// <summary>🆕 **A165**：原版 `GraphicsTab.SmallScreenToggleClick(bool)` —— **同时**写
        /// `GameStaticData.smallScreenUI`(+0x11c) 与 `smallUIChosenManually`(+0x12e)（反编译逐句实读）。
        /// <para>⚠️ **已经开着的窗不会跟着变** —— 原版那一段在 `GameWindow.Open()` 里、只在**开窗那一刻**挂/覆盖缩放器
        /// ⇒ 点完必须说清这一点（红线：不许让玩家以为它没作用）。</para></summary>
        void ToggleSmallScreenUI()
        {
            SmallScreenUI.Set(!SmallScreenUI.Enabled);
            // 🔴 **2026-10-18（卡面侧第二波 `A1549` 的尾巴 · 判据在 `Core/CardView.cs` 的 `RefreshAllCostTiers` doc）**：
            //   费用格那两档（普通 / 大号）**只由 `SmallScreenUI` 决定**，而档位是**建卡时烘死**的
            //   （`CostAt01`）⇒ 切完设置，**已经建出来的卡不会自己变**。
            //   原版每次 `CardTextCountersController.Toggle` 都按当时的 `GameStaticData.smallScreenUI` 重算
            //   （`CardTextCountersController__Toggle.c`）⇒ 这里补同一条刷新链：**设置落盘之后**一次性刷全场。
            //   ⚠️ `SetPose` / `SetData` 那两个口也会自动比档位，但只覆盖「之后重新布局的那些卡」——
            //     已上屏、这帧不重排的卡必须靠这一句（否则「切了没反应」）。返回重做的张数，出个声。
            int costTierRedone = CardView.RefreshAllCostTiers();
            if (costTierRedone > 0)
                Debug.Log("[Settings] 小屏 UI 切档 ⇒ 重做了 " + costTierRedone + " 张卡的费用格"
                        + "（判据 = `Core/CardView.RefreshAllCostTiers`；A1549 尾巴）");
            // 🆕 2026-10-18（波 1b · A1046/A1062）：同上（键 `Settings/Graphics/Flash/SmallScreenUI`）。
            _flash = string.Format(Loc.T(lkFlashSmallUI), SmallScreenUI.Enabled ? Loc.T(lkOn) : Loc.T(lkOff));
            Debug.Log("[Settings] " + _flash + "（原版 `GraphicsTab.SmallScreenToggleClick`：同时置 "
                    + "`GameStaticData.smallScreenUI` 与 `smallUIChosenManually`）—— ⚠️ 只对**之后打开**的窗口生效："
                    + "原版那一段写在 `GameWindow.Open()` 里（→ `Shell/TransformScalerBySmallScreenUI.cs`）。");
        }

        /// <summary>🆕 **A172**：原版 `GraphicsTab.AutoZoomClick(bool)` —— **同时**写
        /// `GameStaticData.useCombatAutoZoom`(+0x125) 与 `autoCombatChosenManually`(+0x12f)（反编译逐句实读，
        /// 与上面那颗同形。🔴 这两个**字段名**是 2026-10-12（A175）订正的：原来写成 `autoZoom` /
        /// `autoZoomChosenManually`，而 `autoZoom` 在原版只是 `GraphicsTab` 上那个**开关组件**的字段名，
        /// `GameStaticData` 里叫 `useCombatAutoZoom` —— 偏移与结论一字未动）。
        /// <para>这一格在原版是**战斗相机的自动缩放**（`CombatAutoZoom`，见 `BattleSettingsWindow__OnAutoZoomChanged`）。
        /// 🆕 **2026-10-12（A175）：消费者做出来了** —— `Battle/CombatAutoZoom.cs`（挂在我们战场
        /// `BattleDriver` 上），它**每次场上人数变化都现读这个值**（原版 `SetZoomLevel` 读的就是那个静态字段）
        /// ⇒ **下一局、或本局下一次有人上场/离场那一刻生效**。</para>
        /// <para>⚠️ **这里为什么还要多打一次 `ForceRefresh`**：原版那条「立刻重算」的路在**战斗内那扇设置窗**
        /// （`BattleSettingsWindow__OnAutoZoomChanged`：写同一个字段 → `FindObjectOfType&lt;CombatAutoZoom&gt;()`
        /// → `ResetCameraZoomUIAction()`），而**我们战斗内那扇窗里没有这一行**（它只有投降 / 难度 / 关闭）。
        /// 我们这扇是**菜单**那扇（= 原版 `GraphicsTab`，它本身**不**重算）⇒ 把战斗内那一跳挂在这里补上，
        /// 用**和原版同一个取法**（`FindObjectByType`）。⛔ 不是另发明一条链路。</para></summary>
        void ToggleAutoZoom()
        {
            AutoZoom.Set(!AutoZoom.Enabled);
            // 🆕 2026-10-18（波 1b · A1046/A1062）：同上（键 `Settings/Graphics/Flash/AutoZoom`）。
            _flash = string.Format(Loc.T(lkFlashAutoZoom), AutoZoom.Enabled ? Loc.T(lkOn) : Loc.T(lkOff));
            // 🔴 原版 `BattleSettingsWindow__OnAutoZoomChanged.c` 那一跳（同一个取法：`FindObjectOfType<CombatAutoZoom>()`）。
            //    场上没有那个组件（不在战斗里）⇒ 什么都不用做 —— **值已经写下了**，下一局开局就读得到。
            var zoom = UnityEngine.Object.FindFirstObjectByType<CombatAutoZoom>();
            if (zoom != null) zoom.ForceRefresh();
            Debug.Log("[Settings] " + _flash + "（原版 `GraphicsTab.AutoZoomClick`：同时置 "
                    + "`GameStaticData.useCombatAutoZoom`(+0x125) 与 `autoCombatChosenManually`(+0x12f)）"
                    + " —— 消费者 = 战场相机的自动缩放 `CombatAutoZoom`（`Battle/CombatAutoZoom.cs`）"
                    + (zoom != null
                       ? "：本局那个组件在，**已经当场重算**（原版战斗内那颗开关的 `ResetCameraZoomUIAction()`）"
                       : "：本局没有那个组件（不在战斗里）⇒ 值已存下，**下一局开局生效**"));
        }

        /// <summary>🆕 **A176**：原版 `GraphicsTab.SuperSamplingToggleClick(bool)` —— **只做两件事**
        /// （2026-10-10 逐句实读 `…__SuperSamplingToggleClick.c:13-22`）：
        /// 写 `GameStaticData.superSampling`(+0x124) 与那个存盘脏位(+0xc0)。⛔ **不当场改分辨率、⛔ 不碰 `m_MSAA`**。
        /// <para>🔴 **点了不会立刻生效**（照原版 —— 这不是我们偷懒）：真正写 `renderScale` 的是
        /// `ChangeResolution()`，它的调用点是 `SettingsMenu.Close()`（脏位在时）与场景切换
        /// —— 见 `SuperSampling` 那个类。⇒ 点完只改 flag 与方框图，**关窗那一刻**才写进 URP 资产。</para></summary>
        void ToggleSuperSampling()
        {
            SuperSampling.Set(!SuperSampling.Enabled);
            // 🆕 2026-10-18（波 1b · A1046/A1062）：同上（键 `Settings/Graphics/Flash/SuperSampling`）。
            _flash = string.Format(Loc.T(lkFlashSS), SuperSampling.Enabled ? Loc.T(lkOn) : Loc.T(lkOff));
            Debug.Log("[Settings] " + _flash + "（原版 `GraphicsTab__SuperSamplingToggleClick.c`：只写 `+0x124` 与脏位；"
                    + "真正写 URP `renderScale` 的是 `ChangeResolution()` —— 关窗 / 换档 / 启动那一刻，"
                    + "见 `SuperSampling` 那个类）。真实现 = `renderScale` 1.0 ↔ 2.0，**不是 MSAA**。");
        }

        // ============================================================ 图像页第 3 行：FPS 上限（原版 `FPS Slider`）
        //
        // 判据（2026-10-06 A168 全部实读）：
        //  ① **原版这一格是滑块，不是勾选行** —— `GraphicsTab.cs`（签名桩）`private Slider fpsLimit` +
        //     `FPSLimitValueChanged(float)`；实例 = 解包 `bundle_menus_assets_all/MonoBehaviour/
        //     MonoBehaviour_5246199328614809510.json` 的 `fpsLimit`（PathID 5646828332852936614），
        //     本体 `MonoBehaviour_5646828332852936614.json` = `m_MinValue 0` · `m_MaxValue 2` ·
        //     `m_WholeNumbers 1` · `m_Value 0` · `m_Direction 0`(LeftToRight) · `m_TargetGraphic` = 手柄那颗 Image。
        //  ② **取值集合 = {0,1,2}**（uGUI `Slider.Set`：`Mathf.Round` 后再 `Clamp(0,2)`）——
        //     刻度就是它子件上印的那三个：`30` / `60` / `Unlimited`。
        //  ③ **值怎么变成帧率**：`GraphicsTab__FPSLimitValueChanged.c` 只做
        //     `GameStaticData.FPSLimit = (int)value`（+ 置存盘脏位）；真正的映射在
        //     `PlayerDataManager__ApplySettingsOptions.c`（与 `__ApplyGraphicsQuality.c` **逐字节同形**）：
        //         iVar = FPSLimit;
        //         if (iVar != 0) { if (iVar != 1 && iVar == 2) → SetTargetFramerate(-1); else → SetTargetFramerate(60); }
        //         else → SetTargetFramerate(30);
        //     ⇒ 0→**30** · 1→**60** · 2→**−1（不限帧）** · 🔴 **其它任何非 0 值都落到 60**（⛔ 不是「非 1 就给无限」）。
        //     `PlayerDataManager__SetTargetFramerate.c` 最后一行就是 `Application.targetFrameRate = 值`。
        //  ④ 几何 / 贴图 / 端帽：全部落在上面那组 `Fps*` 常量里（逐条带出处）。
        //
        // 🔴 **为什么不复用 `Battle/WfSlider`（工程里那份公共滑块）**：
        //    🔴 **2026-10-07 更正（铁律 5 / A169）**：原文给的三条理由（① 队列**硬编码** `QSlider = 3000` ·
        //    ② 手柄边长**硬编码** `22.406` · ③ 手柄**偏移一次都没加** `+12`）**已全部过期** —— A169 把这三处
        //    改成调用方**必传**、并多加了第 4 个 `capScale` ⇒ 音频页那三根**已经改用它**（`BuildAudioPage`
        //    里那处 `WfSlider.Create(...)`，按**符号名**搜、⛔ 别记行号）。原文末句「要合并的话 = 补
        //    `queue / handlePx / handleOffset` **三个**参数」也是旧的 —— 是**四个**。
        //    ⚠️ **本行仍然写专用的一份**，但理由换成下面这三条（2026-10-07 现读核过，`WfSlider` 还接不住）：
        //      ① **取值是离散的** {0,1,2}（原版 `m_WholeNumbers = 1`；`SetFpsFromCanvasX` 里 `Mathf.Round` +
        //         `Clamp`）—— `WfSlider` 是连续值（`SetFromPointer` 里只有 `Mathf.Lerp`，没有取整）；
        //      ② 本行保留原版的 **`m_Offset`**（抓手偏移 = `_fpsGrabPx`）—— `WfSlider.SetFromPointer`
        //         **不认抓手偏移**（值直接跳到指针处）；
        //      ③ 本行的手柄是**常驻 quad 且要按视口裁**（`ClipRect` + `SetUvRect`，见 `PlaceFps`）——
        //         `WfSlider` 的手柄是 `ImageQuad.Create` 出来的**私有字段、没有 `clip` 形参**（外边裁不到它）。
        //    ⇒ 要真合并 = 这三样也得先补进 `WfSlider`。

        Transform _fpsRow, _fpsSliderRoot, _fpsFill;
        ImageQuad _fpsHandle;
        /// <summary>FPS 那根滑块的**命中区**（`MenuDraw.Hit` 建的节点 + 它里面那颗透明 quad）。
        /// 🔴 **2026-10-07（波 8 · A193）**：命中区不再只是轨道那一块 —— 原版 `Background`（轨道）与
        /// `Handle`（手柄）**两颗 Image 都是射线目标** ⇒ 两块都要算命中。
        /// 🔴 **2026-10-17（A1326）**：拆成**两个节点 / 两颗 quad**（`_fpsHit` = **轨道**、`_fpsHitHandle`
        /// = **手柄那颗按 `m_RaycastPadding = −25` 外扩后的框**）—— 两块**纵向带不同**（13 vs 85.406 设计 px），
        /// 外接矩形会在轨道上下多认 ~36 px；而 `PointerLayer` 一颗 `WindowButton` 只认一颗 quad。
        /// 每换一档都由 <see cref="UpdateFpsHit"/> 把两块各挪一次。
        /// 整块在视口外时 `MenuDraw.Hit` 当时返回 null ⇒ 相应字段是 null，`UpdateFpsHit` 直接不做事
        /// （与「视口外不建」的老口径一致）。</summary>
        Transform _fpsHit;
        ImageQuad _fpsHitQuad;
        /// <summary>手柄那一块命中区（见 <see cref="_fpsHit"/> 的 doc）。</summary>
        Transform _fpsHitHandle;
        ImageQuad _fpsHitHandleQuad;

        // ==================================================================
        //  🆕 **2026-10-19（`N70` P0-4 · U3）：FPS 滑块的悬停 / 按下反馈**
        //
        //  判据 = 原版 uGUI `Slider`（`m_Transition = 1 ColorTint`，`m_TargetGraphic` = **手柄**那颗
        //    `Image`，`m_Colors`：NOR 白 · HL `0.9607843` · PR `0.7843137` · `m_FadeDuration = 0.1`）——
        //    与 `Battle/WfSlider.cs` 的 `FbHighlight/FbPressed/FbFadeSeconds` **同一份判据**
        //    （本窗这根 FPS 滑块是**专用实现**，不是 `WfSlider`，见 `BuildFpsRow` 头部三条理由 ⇒
        //    判据的**值**相同、承载件不同）。⛔ 只有手柄变色，轨道/填条不变（UGUI 的 ColorTint 只打 target）。
        //  🔴 色偏是**乘**在图形自己的颜色上（UGUI `CrossFadeColor`）；手柄出厂就是白 ⇒ 乘 = 取状态键。
        //  ⚠️ 批处理没有帧循环 ⇒ `Application.isPlaying == false` 时**直接落到目标色**（自检读目标值），
        //    与 `WindowButton` / `WfSlider.FbSetTarget` 同一条纪律。
        bool _fpsHover;
        Color _fpsFbK = Color.white, _fpsFbTarget = Color.white;
        /// <summary>自检读**目标值**（`Color.white` = Normal；批处理下 = 实际值）。</summary>
        public Color FpsFeedbackKeyForTest { get { return _fpsFbTarget; } }
        /// <summary>自检读**当前实际色偏**（Play 里会落后目标最多 0.1s）。</summary>
        public Color FpsFeedbackCurrentForTest { get { return _fpsFbK; } }
        /// <summary>自检读**手柄图形上真正被写进去的色偏**（= `ImageQuad.Tint`）——
        /// 用它才挡得住「只改了一个字段、没落到画面上」那种假绿。</summary>
        public Color FpsHandleTintForTest { get { return _fpsHandle != null ? _fpsHandle.Tint : new Color(0f, 0f, 0f, 0f); } }

        /// <summary>当前档位 = 原版 `GameStaticData.FPSLimit`（**0/1/2**，不是帧率本身 —— 帧率见 `FpsOfIndex`）。</summary>
        int _fpsIndex = 2;
        bool _fpsDragging;
        /// <summary>按在手柄上时「指针 − 手柄中心」的差（**画布 px**，与 `SetFpsFromCanvasX` 同一个坐标系）
        /// —— 原版 `Slider.m_Offset` 的等价物。按在轨道空白处时恒 0（原版 `OnPointerDown` 的 else 分支
        /// 就是 `m_Offset = Vector2.zero`）。</summary>
        float _fpsGrabPx;
        /// <summary>轨道在**原版坐标系**里的矩形（未缩放设计 px，左上原点）—— 命中 / 摆件都用它。</summary>
        float _fpsL, _fpsR, _fpsT, _fpsB;

        /// <summary>档位 → 归一化值（0 / 0.5 / 1）—— `PlaceFps` 摆件与 `UpdateFpsHit` 摆命中区**共用这一处**
        /// （⛔ 别在两处各写一遍算式：手柄的落点与命中区必须由**同一个** `n` 推出来）。
        /// 🔴 **必须把分母转成 float** —— `FpsMin/FpsMax` 是 `int`，`(idx - FpsMin) / (FpsMax - FpsMin)`
        /// 会走**整数除法**：0/2 = 0 ✓、**1/2 = 0** ✗、2/2 = 1 ✓ ⇒ **只有档 1 是错的**
        /// （Fill 宽 0 = 不画、手柄停在档 0 的位置），而档 0 / 档 2 照样对 ⇒ **一眼看不出**。
        /// 2026-10-06 首次 `SettingsScene.Run` 实测就是这个（3 条红全是档 1），
        /// 自检那条「档 1 的 `Fill` 宽 = 221.03」正是为它准备的。</summary>
        public static float FpsN(int idx) { return (idx - FpsMin) / (float)(FpsMax - FpsMin); }

        /// <summary>手柄中心（**原版设计 px**，相对**轨道左沿**）——
        /// = `m_AnchoredPosition.x`(12) + 值/2 × 滑区宽 481.18（见 `PlaceFps` 的注释）。
        /// `PlaceFps` 与 `UpdateFpsHit` **共用这一处**（两处各推一遍 = 迟早不一致）。</summary>
        public static float FpsHandleCxRel(int idx)
        {
            return FpsHandleOffset + FpsN(idx) * (FpsSliderW - FpsTrackInset);
        }

        /// <summary>这一档的**轨道矩形**（**原版设计 px**，y 向下、左上原点）—— 原版那颗 `Background`
        /// `m_RaycastPadding` = 0 ⇒ 射线框就是它自己（`WfSlider` 的 `HandleHitRect` doc 里同一条判据）。</summary>
        PxRect FpsTrackRectPx()
        {
            return new PxRect(_fpsL, _fpsT, _fpsR, _fpsB);
        }

        /// <summary>这一档的**手柄命中框**（**原版设计 px**）= 手柄那颗 `Image` 的布局框
        /// （`m_SizeDelta` **46.811** × 运行期框高 **35.406** —— 运行期框高 = 滑区高 + 22.406，见
        /// `WfSlider.HandlePx` 那条 doc）× 四边 `m_RaycastPadding = −25` 的**外扩**。
        /// <para>🔴 **算式只此一份**：转发 `WfSlider.HandleHitRect`（它再转 `MenuDraw.PaddedRect`）——
        /// 战斗侧 `WfSlider.HitHandlePadded` 与这里用的是**同一条**。⛔ 别在本文件写 `±25`。</para>
        /// <para>⚠️ 手柄中心 = `_fpsL + FpsHandleCxRel(idx)`、与轨道**同中心线**（见 `PlaceFps` 那条注释）。</para></summary>
        PxRect FpsHandleHitRectPx(int idx)
        {
            float cx = _fpsL + FpsHandleCxRel(idx);
            float cy = (_fpsT + _fpsB) * 0.5f;
            var frame = new PxRect(cx - WfSlider.HandleFrameW * 0.5f, cy - FpsHandleSquare * 0.5f,
                                   cx + WfSlider.HandleFrameW * 0.5f, cy + FpsHandleSquare * 0.5f);
            return WfSlider.HandleHitRect(frame);
        }

        /// <summary>这一档的两块命中区过 `Screen()`（设计 px ⇒ 画布 px）。
        /// 🔴 **判据只此一份（A202① / A1326）**：命中区 quad（<see cref="UpdateFpsHit"/>）与「按下这一下算不算
        /// 落在滑块上」（<see cref="FpsPressAtCanvas"/>）**都走这两个函数 + `WfSlider.InUnion`**
        /// —— ⛔ 别在任何一侧另写一份手算几何（A202① 之前 `UpdateFpsDrag` 里那句 `±(24, 16)` 就是第二份）。</summary>
        void FpsHitRectsCanvasPx(int idx, out PxRect track, out PxRect handle)
        {
            var t = FpsTrackRectPx();
            var h = FpsHandleHitRectPx(idx);
            track = Screen(t.x1, t.y1, t.x2, t.y2);
            handle = Screen(h.x1, h.y1, h.x2, h.y2);
        }

        /// <summary>把**两块**命中区 quad 挪到本档的位置（A193 / A1326）。
        /// 🔴 **为什么是两块**：原版那两颗 `Image`（`Background` 轨道 / `Handle` 手柄）**各自**是射线目标，
        /// 而手柄那颗的 `m_RaycastPadding = −25` 让它的框比轨道**高出一大截**（85.406 vs 13 设计 px）
        /// ⇒ 两块**不是同一个纵向带**，外接矩形会在轨道上下各多认 ~36 px（那两圈原版没有可射线件）。
        /// `PointerLayer` 一颗 `WindowButton` 只认**一颗** quad（`HitQuad` 用 `GetComponentInChildren`）
        /// ⇒ 真并集只能落成**两个节点 / 两个按钮**，两块各自裁切。
        /// 🔴 改法与手柄那一层（`_fpsHandle`）**逐句同形** —— `SetWorldHeight` + `SetAspect` + `MenuDraw.Local`，
        /// 并且照样过视口裁切（原版 `RectMask2D` 连射线一起裁：框外的点判不中，见 `MenuDraw.ClipRect`）。
        /// ⚠️ `ImageQuad` 是**渲染即几何** ⇒ `PointerLayer` 每次事件读的都是它当时的矩形，不用另外登记。</summary>
        void UpdateFpsHit(int idx)
        {
            PxRect track, handle;
            FpsHitRectsCanvasPx(idx, out track, out handle);
            UpdateFpsHitQuad(_fpsHit, _fpsHitQuad, track);
            UpdateFpsHitQuad(_fpsHitHandle, _fpsHitHandleQuad, handle);
        }

        /// <summary><see cref="UpdateFpsHit"/> 的单块版（两块共用这一份裁切 / 摆放算式）。</summary>
        static void UpdateFpsHitQuad(Transform node, ImageQuad quad, PxRect canvasRect)
        {
            if (node == null || quad == null) return;      // 整块在视口外 ⇒ 本来就没建
            PxRect vis;
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：`ClipRect` ⇒ **`ClipRectAbove`**（节点态那一版）。
            //    两个命中节点都在 `_fpsRow` 下 ⇒ 父链上是 `Content → Viewport`（那颗 `ViewportClip`）。
            if (!MenuDraw.ClipRectAbove(node, canvasRect, null, out vis))
            {
                if (quad.gameObject.activeSelf) quad.gameObject.SetActive(false);
                return;
            }
            if (!quad.gameObject.activeSelf) quad.gameObject.SetActive(true);
            quad.SetWorldHeight(LayoutSpace.Px(vis.H));
            quad.SetAspect(vis.W / Mathf.Max(1e-6f, vis.H));
            quad.transform.localPosition = MenuDraw.Local(node, vis.x1, vis.y1, vis.x2, vis.y2);
        }

        /// <summary>档位 → 帧率（= `PlayerDataManager.ApplySettingsOptions` 那段 if 链，逐字节照抄）。
        /// 🔴 **2 才是「不限帧」；其它任何非 0 值都给 60** —— 别写成「不是 1 就给无限」。</summary>
        public static int FpsOfIndex(int index)
        {
            if (index == 0) return 30;          // 原版：`iVar1 == 0` ⇒ `SetTargetFramerate(0x1e)`
            if (index == 2) return -1;          // 原版：`iVar1 != 1 && iVar1 == 2` ⇒ `(0xffffffff)` = −1
            return 60;                          // 原版：`iVar1 != 0` 的其余分支 ⇒ `(0x3c)`
        }

        /// <summary>反向：当前 `Application.targetFrameRate` 落在哪一档（开窗时用它把滑块摆到当前值上）。
        /// ⚠️ 30/60 之外（含 ≤0 = 不限帧、以及我们没设过的默认 0）都归到 **2 Unlimited** ——
        /// 与旧的勾选行「`targetFrameRate &lt;= 0` 就显示 unlimited」同口径。</summary>
        public static int FpsIndexOfTarget(int targetFps)
        {
            if (targetFps == 30) return 0;
            if (targetFps == 60) return 1;
            return 2;
        }

        /// <summary>`FPS Limit`（原版 `GraphicsTab.fpsLimit`，一个 3 档 Slider），落在第 `row` 格。
        /// 🔴 行顶 = 原版 VLG 的第 `row` 格（`ChkT + row × ChkRowStep`）**减去当前滚动量**（`GfxScrolledPx`，现在恒 0）。
        /// 🆕 **2026-10-10（A176）**：`row` 由**调用方**给（= 超采样那一行在不在：3 或 4）——原来这里写死的
        /// 常数 `FpsRow` 已改名成 `FpsRowNoSS/FpsRowSS` 两支（见 `SuperSamplingRow` 那条注释）。
        /// ⚠️ **这两支都在视口里**（4 那支：行顶 755.06 + 滑块底 852.26 &lt; 视口底 954.00）⇒ 打开这一页就看得见滑块；
        /// A168/A170 那版摆在「第 6 格」、整根滑块落在视口下沿之外（要靠滚动才看得见）—— 那是**错的格位号**。
        /// 三件都不再显式传 `clip`（A435·丙 起）⇒ 视口外的东西连 quad / 文字 / 命中区都不建
        /// （= 原版 `RectMask2D` 的两面），裁切来自 `Viewport` 那颗 `ViewportClip`。</summary>
        Transform BuildFpsRow(Transform content, int row)
        {
            float top = ChkT + row * ChkRowStep - GfxScrolledPx;
            _fpsRow = Node(content, "FPS Limit", ChkL, top, ChkR, top + FpsRowH);

            // ① 行标题（原版是 `FPS Slider` **父节点**下那颗 `Title`：框 = 行内 [16,−14]–[325.6,48]）
            //    ⚠️ 原版 TMP 的 `m_text` 是西班牙语 `'Límite de FPS'` 且**没挂 I2 词条** ⇒ 英文正式文案
            //    本地拿不到，照文件头 ② 的口径写英文（与页签 / Small Screen UI 那两处同一处理）。
            float tl = ChkL + FpsTitleL, tt = top + FpsTitleTop;
            // 🆕 2026-10-18（波 1b · A1062）：行标题改走语言表（键 `Settings/Graphics/FrameLimit`，
            //   ZH `帧率上限` / EN `FPS limit` ⇒ 英文档零变化）。⚠️ **节点名 `Title` 不动**。
            //   🔴 **挂 `_gfxRowLabels` 那条短链** —— `BuildFpsRow` 是 `RebuildGfxRows()` 调的，
            //   而后者挂在 `_gfxScroll.OnChanged` 上（**每滚一格整批重建**）⇒ 与 `Auto Zoom` 同一档。
            Func<string> fpsTitleText = () => Loc.T(lkGfxFrameLimit);
            var lb = Text(_fpsRow, "Title", fpsTitleText(), tl, tl + FpsTitleW, tt, tt + FpsTitleH,
                          FpsFont, Color.white, QText,
                          null, FpsTitleW, 18f, 42f, 36f, 50f, 10f);   // 🆕 A1181：原版 `FPS Limit > Title` = `18 / 42 / 36 · 折行 1` · B106_W15 小屏档 50/10
            if (lb != null) AlignLeft(lb, new PxRect(tl, tt, tl + FpsTitleW, tt + FpsTitleH));
            OnGfxRowText(lb, fpsTitleText);

            // ② 滑块本体（原版 `FPS Slider`：行内 [266,84.2]–[757.2,97.2]）
            _fpsL = ChkL + FpsSliderL; _fpsR = _fpsL + FpsSliderW;
            _fpsT = top + FpsSliderTop; _fpsB = _fpsT + FpsSliderH;
            _fpsSliderRoot = Node(_fpsRow, "FPS Slider", _fpsL, _fpsT, _fpsR, _fpsB);

            // ②-a 轨道 `Background`：Sliced · `Volume_bar_inactive` 400×31 · border (184,0,184,0) ÷ ppuMul 2 = 92
            //     🔴 三层的**层序靠队列**（`QContent` &lt; `QText` &lt; `QOverlay` —— 轨道 &lt; 填条 &lt; 手柄），
            //     ⛔ **别靠 z**：三张图在屏幕上位置不同，透明物体按「到相机的距离」排 —— 填条中心偏左时
            //     它离相机**更远**，会被轨道盖住（`CLAUDE.md` §三 那条：分层要用渲染队列、不能用 z）。
            //     ⚠️ 整块在视口外 ⇒ `MenuDraw.Nine` **连节点都不建**（A172 起这一行在视口里 ⇒ 正常建出来；
            //     那条「视口外不建」的机制仍留着，由自检把内容人为撑高来验）。
            NineOut(_fpsSliderRoot, "Background", _fpsL, _fpsT, _fpsR, _fpsB, ArtFpsBar, 400f, 31f,
                    new Vector4(184f, 0f, 184f, 0f),
                    new Vector4(FpsBarCap * RootScale, 0f, FpsBarCap * RootScale, 0f), QContent);

            // ②-b 填条那一层的**父节点**（原版 `Fill`；宽随值变 ⇒ 每次重建它的九宫格，见 `PlaceFps`）
            _fpsFill = Node(_fpsSliderRoot, "Fill", _fpsL, _fpsT, _fpsL + FpsSliderW, _fpsB);

            // ②-c 三个刻度（原版是 `FPS Slider` 的**子件**；字号 42 · 居中 · 灰 (0.745,0.745,0.745,1)）
            //     ⚠️ `FpsTickX` 是**相对行左沿**（`FPS Limit`）的，⛔ 不是相对滑块左沿 —— 原版 dump 里
            //     那三行的 x 是 `163.0 / 403.9 / 640.0`，而滑块自己在行内的 x 是 266.0（两者不同源）。
            for (int i = 0; i < 3; i++)
            {
                float x = ChkL + FpsTickX[i], y = top + FpsTickTop[i];
                // 🆕 2026-10-18（波 1b · A1062）：**第 3 格**那行字改走语言表（键 `Settings/Graphics/UnlimitedFPS`，
                //   ZH `不限帧` / EN `Unlimited` ⇒ **英文档零变化**）。
                //   ⚠️ **前两格 `30` / `60` 是纯数字、不换**（表 A 明写「不建键」）。
                //   ⚠️ **节点名 `FpsTickName[i]`（`30 FPS` / `60 FPS` / `Unlimited`）一格都不动**。
                //   🔴 与前两行同一条短链（本行随 `RebuildGfxRows()` 逐格重建）。
                string tick = i == 2 ? Loc.T(lkGfxUnlimited) : FpsTickText[i];
                var tk = Text(_fpsSliderRoot, FpsTickName[i], tick, x, x + FpsTickW, y, y + FpsTickH,
                              FpsFont, FpsTickColor, QText,
                              null, FpsTickW, 18f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 FPS 三刻度）
                // 🆕 **2026-10-19（A1181）**：三个刻度（`30 FPS` / `60 FPS` / `Unlimited`）的自适应
                //   = 原版逐颗实读 `18 / 42 / 36 · 折行 1`（三颗**逐值相同**，与上面那条 `Title` 也对得上）。
                if (i == 2) OnGfxRowText(tk, () => Loc.T(lkGfxUnlimited));
            }

            // ②-d 手柄 `Handle`：`Volume_button`（110×110 **方图**）+ `preserveAspect` ⇒ 实画 35.406 见方
            //     ⚠️ 它**必须过 `LayoutSpace.Px`**：本窗把根那层 0.9 **烘进矩形**（见 `Screen()` 的注释），
            //       所以传进去的是**屏幕上的**边长 35.406 × 0.9 = 31.87 画布 px。
            _fpsHandle = ImageQuad.Create(_fpsSliderRoot, Tex(ArtFpsHandle), Vector3.zero,
                                          LayoutSpace.Px(FpsHandleSquare * RootScale),
                                          new Vector2(0.5f, 0.5f), "Handle");
            if (_fpsHandle != null) _fpsHandle.SetRenderQueue(QOverlay);   // 三层里的最上层（见 ②-a 那条注）

            // ②-e 命中区 = **轨道 ∪ 手柄**（**两块 quad**，真并集）。原版那条射线是这么来的：
            //     `Background`（轨道）与 `Handle`（手柄）两颗 Image 的 `m_RaycastTarget` 都是 **1**，
            //     点它们都会冒泡到父件的 `Slider`（`OnPointerDown` 的 else 分支 = 跳到点的那个位置，
            //     **不是**只有拖手柄才算）。
            //     🔴 **2026-10-07（波 8 · A193）**：原来只按**轨道**那一块判 ⇒ 手柄比轨道高、值贴两端时
            //     还会**探出轨道**（2 档探出右端 **19.7 设计 px**、0 档探出左端 5.7）那一块**点不到**。
            //     🔴 **2026-10-17（A1326）**：手柄那块还要过原版 `m_RaycastPadding = (−25,−25,−25,−25)`
            //     （**外扩**），而且两块**纵向带不同**（轨道 13、手柄外扩后 85.406 设计 px）
            //     ⇒ 拼成一个外接矩形会在轨道上下各多认 ~36 px ⇒ **拆成两颗 quad**（真并集）：
            //       · `Hit`        = 轨道那一块（原版 `Background`，pad 0）；
            //       · `Handle Hit` = 手柄那一块（原版 `Handle`，pad −25）。
            //     ⚠️ `PointerLayer` 一颗 `WindowButton` 只认**一颗** quad（`HitQuad` 用
            //     `GetComponentInChildren`）⇒ 真并集只能落成**两个节点**，两颗都调到同一个行为。
            //     🔴 `clip`（A435·丙 起不再显式传）：轨道没滚进视口之前**这条命中区根本不存在**
            //     （原版 `RectMask2D` 连射线一起裁；裁切来自 `Viewport` 那颗节点）。
            var trk = FpsTrackRectPx();
            var hnd = FpsHandleHitRectPx(_fpsIndex);
            _fpsHit = Hit(_fpsRow, "Hit", trk.x1, trk.y1, trk.x2, trk.y2, QOverlay, FpsClickAtPointer,
                          null, null, null);
            // `MenuDraw.Hit` 建的是一颗**透明 quad 的节点**（`PointerLayer` 只认 `ImageQuad` ⇒ 裸节点进不了
            // 命中表，A26 那个坑）—— 那颗 quad 就是下面 `UpdateFpsHit` 要挪的那一块。
            _fpsHitQuad = _fpsHit != null ? _fpsHit.GetComponentInChildren<ImageQuad>() : null;
            _fpsHitHandle = Hit(_fpsRow, "Handle Hit", hnd.x1, hnd.y1, hnd.x2, hnd.y2, QOverlay,
                                FpsClickAtPointer, null, null, null);
            _fpsHitHandleQuad = _fpsHitHandle != null ? _fpsHitHandle.GetComponentInChildren<ImageQuad>() : null;

            // ③ 按**当前档位**把滑块摆到对应档 —— ⛔ 这里**不再**从 `Application.targetFrameRate` 反查：
            //    开窗那一次的反查在 `BuildGraphicsPage`（只做一次），滚轮/重建不该把玩家的选择冲掉。
            PlaceFps(_fpsIndex);
            return _fpsRow;
        }

        /// <summary>点一下（= 原版 `Slider.OnPointerDown` 的 else 分支：**跳到点的那个位置**）。
        /// ⚠️ 批处理里 `Mouse.current` 是 null ⇒ 自检走 `SetFpsFromCanvasX`，不走这里。</summary>
        void FpsClickAtPointer()
        {
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：`Mouse.current`/`position` → `Input.mousePresent`/`Input.mousePosition`，1:1
            if (!Input.mousePresent) return;
            SetFpsFromPointer(LayoutSpace.ScreenToWorld(Input.mousePosition, LayoutSpace.Cam));
        }

        /// <summary>按住拖动（= 原版 `Slider.OnDrag` → `UpdateDrag`）。⚠️ 批处理没有帧循环 ⇒ 自检直调。
        /// <para>🔴 **2026-10-18（`A1092` 收尾 · (B) 方案）**：本方法**只剩**「取指针位置 + 左键的两个态」，
        /// 换算体整段搬进 <see cref="UpdateFpsDragAt"/>（两个早退分支按原序留在**这里** —— 见那边的注释）。
        /// **为什么非抽不可**：本方法头两件事之一就是读 `Mouse.current`，而**批处理下它恒 `null`**
        /// ⇒ 原方法体里那一层换算（`MenuDraw.PixelOfDesign`）**没有任何自检看得见** ——
        /// 这正是它从 `A990②` 潜伏到 `A1092` 的原因。两态断言 → `Editor/SettingsScene.cs` 的「`A1092` 站点②」那节。</para></summary>
        void UpdateFpsDrag()
        {
            // 🆕 会话450（BUG-1）：与音频滑条同一道闸 —— 非当前页（`_fpsSliderRoot` 在图形页，父链未激活）或
            //   下拉/语言列表/登录弹窗盖在上面时，这根轮询滑块不接收指针。
            if (_fpsSliderRoot == null || !_fpsSliderRoot.gameObject.activeInHierarchy || RawSliderPointerBlocked())
            { _fpsDragging = false; return; }
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：指针位置 + 左键两态（按下沿/按着）→ 旧输入同名量，1:1
            if (!Input.mousePresent) { _fpsDragging = false; return; }
            UpdateFpsDragAt(LayoutSpace.ScreenToWorld(Input.mousePosition, LayoutSpace.Cam),
                            Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
        }

        /// <summary>拖动那一路的核 —— 吃**世界坐标**与**左键的两个态**（后两个由 `Mouse.current` 取，见调用点
        /// <see cref="UpdateFpsDrag"/>；`_fpsSliderRoot` 那两道早退闸也留在**调用点**、按原序）。
        /// <para>🔴 **2026-10-18（`A1092` 收尾 · (B) 方案）：纯重构** —— 方法体 = <see cref="UpdateFpsDrag"/>
        /// 原来那一段，除「从 `m` 读键态」换成「从入参读」之外**一字未动**
        /// （控制流 / `_fpsDragging` 的三处写 / 末尾 `MenuScroll.Stop` 那一句全在原位）。
        /// ⛔ **别再在这里复读 `Mouse.current`** —— 那会让批处理下恒早退，抽出来的口就成了
        /// 「看着能调、其实什么都没发生」的**假口**（本仓红线：「靠『什么都没发生』的假断言」）。</para>
        /// <para>⚠️ **`public` 是给自检留的**（全仓 **0 个 `.asmdef`** ⇒ `internal` 自检看不见）——
        /// `Editor/SettingsScene.cs` 的「`A1092` 站点②」那节直调它，喂**手柄中心对应的世界坐标**
        /// （两态：16:9 对照 + 4:3 / 21:9；旧实现在非 16:9 下取档的 x 走的是写死 108 的那条斜率）。</para></summary>
        public void UpdateFpsDragAt(Vector3 wp, bool pressedThisFrame, bool held)
        {
            if (pressedThisFrame)
            {
                // 🔴 **判据只此一份（A202①）**：这一下算不算点在滑块上，走 `FpsPressAtCanvas`
                //    —— 命中带 = `WfSlider.InUnion`（**只此一份**，与命中区 quad 同一个函数调出来的）。
                //    ⛔ 原来这里手写的是 `px < s.x1-24 || px > s.x2+24 || py < s.y1-16 || py > s.y2+16`
                //    那份**第二份几何**，别写回来（两套值**并不等价**，自检里那条负例正是拿
                //    「旧带会认、外扩框不认」的那一点去分辨的，见 `Editor/SettingsScene.cs` A202① 那节）。
                //    ⚠️ **N41（2026-10-17）**：`WfSlider.HitBand`（单矩形近似）已删，别再找它。
                // 🔴 **2026-10-18（A1092）**：两个分量都换成**设计 px 那一帧**（原来写的是
                //    `LayoutSpace.PxX(wp.x)` / `LayoutSpace.PxY(wp.y)` —— x 斜率写死 108）。
                //    `FpsPressAtCanvas` 吃的是**画布 px**（= 先过 `Screen()`、把固定的 `RootScale`
                //    烘进设计 px），与 `SetFpsFromPointer` 用的是**同一条读口** ⇒ 本函数必须跟它同帧，
                //    否则「点选」那半已修、「拖动」这半还是 16:9-only（**同一扇窗里两半不一致**）。
                //    ⚠️ y 那一半本来就同值（`ToDesignPixel` 的 y 直接转调 `PxY`）⇒ **只有 x 真的变**。
                Vector2 wpx = MenuDraw.PixelOfDesign(wp);
                FpsPressAtCanvas(wpx.x, wpx.y);
            }
            else if (_fpsDragging)
            {
                // 🔴 同上（`A1092`）：取值这一路也必须是**设计 px 那一帧**，与 `SetFpsFromPointer` 同款。
                if (held) SetFpsFromCanvasX(MenuDraw.PixelOfDesign(wp).x);
                else _fpsDragging = false;
            }
            // 🔴 **拖这根滑块时不滚这一列** —— 原版是 uGUI `Slider` 自己吃掉了拖拽事件（不会冒泡到 `ScrollRect`）。
            //    我们这套里「拖拽归谁」由 `PointerLayer` 判（只看 **5px** 阈值 —— 原版 `m_DragThreshold = 5`，`Intro.unity:5429`；⚠️ 2026-11-04 订正：原写 10，那是 uGUI 默认值、不是原版值；它不认识滑块）⇒ 拖滑块会顺手把整列也滚了。
            //    兜底：拖动期间每帧把这一区停掉（`MenuScroll.Stop` 清 `_dragging`，`PointerLayer` 下一帧再调
            //    `DragTo` 就是空操作，惯性/回弹也一起清掉）。
            //    ⚠️ 正解在**共用件**（让「按钮吃掉拖拽」或给 `MenuScroll` 一个 `NoDrag`）—— 那两件不在本件白名单，
            //    报告 §顺手发现 里记着。
            if (_fpsDragging && _gfxScroll != null) _gfxScroll.Stop();

            // 🆕 **2026-10-19（`N70` P0-4 · U3）：每帧喂一次悬停/按下反馈**（判据见 `_fpsHover` 那一节）。
            //    ⚠️ 放在**最后**：上面两支改的正是 `_fpsDragging`，反馈要读**本帧最终的**那个态
            //    （`Pressed` 在 UGUI 的优先级里高于 `Highlighted`）。
            var cf = MenuDraw.PixelOfDesign(wp);
            FpsFeedbackAtCanvas(cf.x, cf.y);
        }

        /// <summary>按**画布 px**那一点更新 FPS 滑块的悬停/按下色偏（= 原版 `Slider` 的 ColorTint）。
        /// <para>🔴 **判据只此一份**：命中带 = `FpsHitRectsCanvasPx`（轨道 ∪ 手柄外扩框）→ `WfSlider.InUnion`
        /// —— 与 `FpsPressAtCanvas` 用的是**同一次调用**，⛔ 别在这里另写一份几何。</para>
        /// <para>⚠️ `public` 是给自检留的（`Editor/SettingsScene.cs` 那节直调它；批处理里 `Mouse.current == null`、
        /// `Update` 不跑 ⇒ 没有别的口能驱动这一层）。</para></summary>
        public void FpsFeedbackAtCanvas(float px, float py)
        {
            if (_fpsSliderRoot == null) { _fpsHover = false; _fpsFbTarget = Color.white; return; }
            PxRect track, handle;
            FpsHitRectsCanvasPx(_fpsIndex, out track, out handle);
            // 原版 `RectMask2D` 连射线一起裁 ⇒ 滚出视口那一截不算悬停（同 `FpsPressAtCanvas`）。
            // 🆕 会话450（BUG-1）：非图形页 / 被浮层盖住 ⇒ 不算悬停（与 `FpsPressAtCanvas` 同一道闸）。
            _fpsHover = _fpsSliderRoot.gameObject.activeInHierarchy && Current == SettingsTab.Graphics && !RawSliderPointerBlocked()
                     && WfSlider.InUnion(track, handle, px, py)
                     && MenuDraw.VisibleAbove(_fpsSliderRoot,
                            new PxRect(px - 0.5f, py - 0.5f, px + 0.5f, py + 0.5f), null);
            _fpsFbTarget = _fpsDragging ? new Color(WindowButton.PressedK, WindowButton.PressedK, WindowButton.PressedK, 1f)
                         : _fpsHover     ? new Color(WindowButton.HighlightK, WindowButton.HighlightK, WindowButton.HighlightK, 1f)
                         : Color.white;
            if (!Application.isPlaying)
            {
                _fpsFbK = _fpsFbTarget;                          // 批处理：立刻落到目标（自检读它）
            }
            else if (_fpsFbK != _fpsFbTarget)
            {
                float k = Mathf.Clamp01(Time.unscaledDeltaTime / Mathf.Max(0.0001f, WindowButton.FadeSeconds));
                _fpsFbK = Color.Lerp(_fpsFbK, _fpsFbTarget, k);
                if (Mathf.Abs(_fpsFbK.r - _fpsFbTarget.r) < 0.001f && Mathf.Abs(_fpsFbK.g - _fpsFbTarget.g) < 0.001f
                    && Mathf.Abs(_fpsFbK.b - _fpsFbTarget.b) < 0.001f && Mathf.Abs(_fpsFbK.a - _fpsFbTarget.a) < 0.001f)
                    _fpsFbK = _fpsFbTarget;
            }
            if (_fpsHandle != null) _fpsHandle.SetTint(_fpsFbK);
        }

        /// <summary>按下这一点（**画布 px**）算不算落在这根滑块上 —— 算 ⇒ 开始拖（`_fpsDragging = true`）并按这一点取值。
        /// 三种情况都返回 false，并且**照原来的写法把 `_fpsDragging` 清掉**（= 这一下没点在滑块上）：
        /// ① 行没建出来 / 不在激活态 ② 落在**命中带之外** ③ 落在**被视口裁掉的那一截**里
        /// （原版 `RectMask2D` 连射线一起裁，见 `MenuDraw.ClipRect` —— 不加这一句会在「看不见的地方」改帧率）。
        ///
        /// <para>🔴 **判据只此一份（A202① / A1326）**：命中带 = `FpsHitRectsCanvasPx` →
        /// `FpsTrackRectPx` / `FpsHandleHitRectPx`（后者转发 `WfSlider.HandleHitRect`）→
        /// **`WfSlider.InUnion`**（**真并集**）—— 与两块命中区 quad **同一次调用**
        /// （`Battle/WfSlider.cs` 那句「判据只此一份 …… 别在任何一侧另写一份」）。
        /// ⛔ A202① 之前这里手写的是 `±(24, 16)` **画布 px** 的第二份几何，两套**并不等价**。
        /// ⛔ 也别退回「单矩形近似」（`WfSlider.HitBand`，**N41 已删**）：它的纵向半高取「轨道 ∪ 手柄」的 `max`
        /// ⇒ 会把整条轨道宽都按手柄那个高带认下来（A1326 之前的近似），而上/下那两圈原版**没有任何
        /// 可射线件**。现在两块各判各的：轨道 13 高、手柄 `m_SizeDelta 46.811×35.406` 四边外扩 25。</para>
        ///
        /// <para>⚠️ **自检直调这一个**：批处理里 `Mouse.current` 是 null、`Update` 也不跑 —— 同
        /// `SetFpsFromCanvasX` 那条（`Editor/SettingsScene.cs` A202① 那节就是拿探针点打进来的）。</para></summary>
        public bool FpsPressAtCanvas(float px, float py)
        {
            if (_fpsSliderRoot == null || !_fpsSliderRoot.gameObject.activeInHierarchy || Current != SettingsTab.Graphics || RawSliderPointerBlocked())
            { _fpsDragging = false; return false; }
            // 🔴 **必须同时卡 x 和 y**：只卡 x 的话，点画质那一行（x 与轨道重叠）也会改帧率。
            PxRect track, handle;
            FpsHitRectsCanvasPx(_fpsIndex, out track, out handle);
            if (!WfSlider.InUnion(track, handle, px, py))
            { _fpsDragging = false; return false; }
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：`Visible` ⇒ **`VisibleAbove`**（节点态那一版）——
            //    裁切状态在 `Viewport` 那颗 `ViewportClip` 上（`_fpsSliderRoot` 就在它下面）。
            if (!MenuDraw.VisibleAbove(_fpsSliderRoot, new PxRect(px - 0.5f, py - 0.5f, px + 0.5f, py + 0.5f), null))
            { _fpsDragging = false; return false; }
            _fpsDragging = true;
            // 按在**手柄**上 ⇒ 记住那个差（原版 `m_Offset`）；按在轨道空白处 ⇒ 0
            _fpsGrabPx = 0f;
            if (_fpsHandle != null)
            {
                // 🔴 **2026-10-18（`A1092` 收尾）**：`hx` 必须与入参 `px` **同帧**（两者都是**画布 px**）。
                //    原来这里是**内联的 108 帧**（`…position.x * 108f + 960f`）：`A1092` 把 `px` 那一路
                //    换成设计帧之后，**同一个函数里两半不再同帧**（改动前两者同为 108 帧 ⇒ 16:9 下两帧重合
                //    ⇒ **单态断言抓不住它**）。4:3 下偏差 = `|px − hx| = 0.25 × |px − 960|`
                //    （手柄离画布中心 480px 时差 **120px**，远大于 `half` = `HandleFrameW × RootScale ÷ 2`
                //    = **21.065**）⇒「按在手柄上」那条判据**恒假** ⇒ `_fpsGrabPx` 恒 0 ⇒ 抓手偏移丢失
                //    （拖手柄会跳一下）。⛔ **纯重构**：只统一「读数走哪条斜率」，判定式与阈值一字未动。
                float hx = MenuDraw.PixelOfDesign(_fpsHandle.transform.position).x;
                // 🔴 **N40（2026-10-17 收口）**：横向半宽取**原版 `m_HandleRect` 的布局框宽**
                //    `m_SizeDelta.x = 46.811`（现读 `d:/2/新解包资源/assets_full/bundle_menus_assets_all/`
                //    `RectTransform/RectTransform_4475875889173987238.json`），⛔ **不是**手柄**画出来**的
                //    正方 35.406 —— uGUI `Slider.OnPointerDown` 判的是
                //    `RectTransformUtility.RectangleContainsScreenPoint(m_HandleRect, …)` = **布局框**，
                //    而 `preserveAspect` 只缩**画出来**的 quad、不改 rect。
                //    ⇒ 半宽 = 46.811 × 0.9 ÷ 2 = **21.065 画布 px**（旧写法 `FpsHandleSquare` ⇒ 15.93，少了 5.13）。
                //    ⚠️ **按 uGUI 语义推的，没实机验**（`Slider.OnPointerDown` 那条路本机跑不到）。
                //    ⚠️ 行内旧记写的「22.5 设计 px」与 46.811/2 = **23.4055** 不符，以 `m_SizeDelta` 为准。
                float half = WfSlider.HandleFrameW * RootScale * 0.5f;
                if (px >= hx - half && px <= hx + half) _fpsGrabPx = px - hx;
            }
            SetFpsFromCanvasX(px);
            return true;
        }

        /// <summary>按**世界坐标**取值（拖动 / 点击 / 自检共用的入口）。返回值变了没有。
        /// <para>🔴 **2026-10-18（A990②）**：换算从 `LayoutSpace.ToPixel(world)` 换成
        /// `MenuDraw.PixelOfDesign(world)`（= `LayoutSpace.FromPixel` 的逆，x 用**实测** `VisibleWidth`）。
        /// **为什么非得是它**：本窗的矩形全部先过 <see cref="Screen"/>（把固定的 `RootScale` 0.9
        /// **烘进设计 px**、绕画布中心 (960,540) 缩放）⇒ 画在屏上的轨道/手柄对应的设计 px 是
        /// `Screen(p)`；而 `PixelOfDesign(world) = 960 + (p′ − 960)`（`p′` = 建件时喂进去的那个设计 px）
        /// **逐字就是 `Screen` 那一式的形状** ⇒ 两边同一帧、**对任何宽高比都闭合**。
        /// 改前那一份的 x 写死 108px/世界单位 ⇒ **只在 16:9** 与 `Screen()` 同帧，
        /// 4:3 下指针读数被压到 **0.9 × 0.75**、而命中带/滑区还是 `0.9` ⇒ 点手柄取到的档位**系统性偏小**
        /// （越靠边差越多：轨道右端 1284.63 → 偏 **0.75 倍行程** ≈ 判成档 1 而不是档 2）。</para>
        /// <para>⚠️ **同一帧的三处**：本行 · `FpsClickAtPointer`（转调本行 ✔）·
        /// `UpdateFpsDrag`（**2026-10-18 `A1092` 已一并换成 `MenuDraw.PixelOfDesign`** —— 三处现在同一条读口）。
        /// ⚠️ **2026-10-18（E18）就地订正（铁律 5）**：本段原来写的是「…… `UpdateFpsDrag` 里那两个
        /// `LayoutSpace.PxX/PxY` —— 后两处不在本件白名单 …… 但**那一半仍是 16:9-only**」。
        /// **那句已随 `A1092` 作废**（`UpdateFpsDrag` 现在与本节同一帧，见上一行）——
        /// 留此痕是为了别把旧结论再抄回来。</para>
        /// <para>⚠️ 批处理里 `Mouse.current` 是 null ⇒ 自检不经过本行（`FpsClickAtPointer` 早退；
        /// 自检直调 `FpsPressAtCanvas` / `SetFpsFromCanvasX` 那两个**吃画布 px**的口）
        /// ⇒ **12 条自检一条都不受影响**。
        /// 🔴 **2026-10-18（E18 现核）：`UpdateFpsDrag` 那一层换算今天【仍然没有任何口能被批处理驱动】**
        /// —— 它的方法体除 `wp` 之外**还读两次 `Mouse.current.leftButton`**
        /// （`:2420` `wasPressedThisFrame` · `:2439` `isPressed`），而批处理下 `m` 恒 null ⇒ 无论
        /// 怎么抽方法，都**要么方法体不能原样搬、要么抽出来的口照样在 `m == null` 处早退**（= 一个「假口」）。
        /// ⇒ `A1092` 那个「甲」**没做成**，详见 `资料/普查产出_第八会话/E18_A1092收尾.md` §④·1（给了三条修法）；
        /// ⛔ **别以为把口抽出来就等于自检看得见了**（那会变成「靠『什么都没发生』的假断言」）。</para></summary>
        public bool SetFpsFromPointer(Vector3 world) => SetFpsFromCanvasX(MenuDraw.PixelOfDesign(world).x);

        /// <summary>按**画布 px 的 x** 取值 —— 逐句照 uGUI `Slider.UpdateDrag`：
        /// `normalized = clamp01((x − 滑区左) / 滑区宽)` ⇒ `值 = round(normalized × (max−min) + min)`（`m_WholeNumbers`）
        /// ⇒ `Clamp(0,2)`。滑区 = `Handle Slide Area`（左沿 = 轨道左沿、宽 481.18 × 0.9 画布 px）。</summary>
        public bool SetFpsFromCanvasX(float px)
        {
            if (_fpsSliderRoot == null) return false;
            var s = Screen(_fpsL, _fpsT, _fpsR, _fpsB);
            float areaW = (FpsSliderW - FpsTrackInset) * RootScale;
            float x = px - _fpsGrabPx - s.x1;
            float raw = Mathf.Clamp01(x / areaW) * (FpsMax - FpsMin) + FpsMin;
            int idx = Mathf.Clamp((int)Mathf.Round(raw), (int)FpsMin, (int)FpsMax);   // `m_WholeNumbers = 1`
            if (idx == _fpsIndex) return false;
            SetFpsIndex(idx, true);
            return true;
        }

        /// <summary>设档位（0/1/2）。`fire = true` 才真的写 `Application.targetFrameRate` ——
        /// 开窗那一次走 `fire: false`（原版 `GraphicsTab.OnSetup` 结尾那一下也是**只填值不通知**
        /// —— 反编译里是 `fpsLimit` 的一个 vtable 调用，与它旁边 `Toggle.SetIsOnWithoutNotify` /
        /// `Dropdown.SetValueWithoutNotify` 同族；⚠️ 那个调用的**参数**枚举体没解出字段偏移，见报告 §没查清）。</summary>
        public void SetFpsIndex(int idx, bool fire)
        {
            idx = Mathf.Clamp(idx, (int)FpsMin, (int)FpsMax);
            bool changed = idx != _fpsIndex;
            _fpsIndex = idx; GameStaticData.FPSLimit = idx;   // 原版 `GameStaticData.FPSLimit`（GameStaticData.cs:253）
            PlaceFps(idx);
            if (!fire) return;
            ApplyGraphicsChangesOnClose = true;               // 原版 `FPSLimitValueChanged.c`：**只置脏位**，关窗才应用
            int target = FpsOfIndex(idx);                     // 关窗时 `PlayerDataManager.ApplyGraphicsQuality` 落这个值
            // 🆕 2026-10-18（波 1b · A1046/A1062）：同上（键 `Settings/Graphics/Flash/Fps`，`{0}` = `FpsText()`）。
            _flash = string.Format(Loc.T(lkFlashFps), FpsText());
            Debug.Log($"[Settings] {_flash}（原版 `GraphicsTab.FPSLimitValueChanged` 只写 "
                    + $"`GameStaticData.FPSLimit = {idx}` + 脏位；`PlayerDataManager.ApplyGraphicsQuality` 在**关窗**时"
                    + $"才映射成 {target} → `Application.targetFrameRate`）" + (changed ? "" : "（值没变）"));
        }

        /// <summary>当前档位（0/1/2）= 原版 `GameStaticData.FPSLimit`（自检 / 将来接线用）。</summary>
        public int FpsIndex { get { return _fpsIndex; } }
        /// <summary>正按着这根滑块拖（= 原版 `Slider.OnPointerDown` 之后、`OnDrag` 那一段）。
        /// 🔴 **A202① 起自检读它**：批处理里没有指针（`Mouse.current` 是 null）、`Update` 也不跑
        /// ⇒ 自检拿 `FpsPressAtCanvas(画布 px, 画布 px)` 打进来、再读这一个 —— 断的是**状态**，
        /// 不是那个方法的返回值（「一直为真 / 一直为假」两种改坏法都要能分辨，见 A202① 那节的探针对）。</summary>
        public bool FpsDragging { get { return _fpsDragging; } }
        /// <summary>开始拖那一刻记下的**抓手偏移**（画布 px，= 原版 uGUI `Slider.OnPointerDown` 里的
        /// `m_Offset`：「按在手柄上」时 = `按下点 − 手柄中心`；按在轨道空处 = 0）。**只读，给自检。**
        /// <para>🔴 **2026-10-18（`A1092` 收尾 · 调度台裁定加的本口）**：加它的理由 = 本仓点名的三条系统性毛病之一
        /// 「**弱断言分不出两种状态**」—— 抓手偏移的**最大作用范围只有 `half`**
        /// （⚠️ **N40（2026-10-17）起** = `WfSlider.HandleFrameW × RootScale ÷ 2` = **21.065 画布 px**；
        /// 旧写法按手柄**画出来**的正方算 = 15.93）⇒ 它只把「值跟谁走」搬 **0.0973 档**
        /// （21.065 ÷ 一档 0.5 × 481.18 × 0.9 = 216.531）
        /// ⇒ **只从档位上看，这一格必须贴着取整边界才观测得到**（既难看又脆）。
        /// 本口返回**那个字段的原值** —— ⛔ **不是第二份算式**（不在这里按 `px`/`hx` 重算一遍）。
        /// 调用点 → `Editor/SettingsScene.cs` 的「`A1092` 站点②」②-3（直断 `== +15.0`）
        /// 与「`A202①`」⑤（N40：+18 记 18 / +23 记 0 —— 量的是**半宽** 21.065 这个数本身）。</para></summary>
        public float FpsGrabPxForTest { get { return _fpsGrabPx; } }
        /// <summary>滑块那三件的父节点（自检量几何用）。</summary>
        public Transform FpsSliderRoot { get { return _fpsSliderRoot; } }

        /// <summary>按档位摆 `Fill` 与 `Handle` —— 原版 `Slider.UpdateVisuals` 是用**锚点**驱动这两件的：
        /// · `Fill`：父 = 滑块根（宽 491.18）、`anchorMax.x = 值/2` ⇒ **宽 = 值/2 × 491.18**；0 档宽 0 ⇒ 什么都不画
        ///   （原版 uGUI 那条矩形宽 0、也是空的 —— 同族先例 `Shell/AchievementsMenu.cs` 里「没有进度 ⇒ 不画 `Fill`」那一处）。
        /// · `Handle`：父 = `Handle Slide Area`（宽 481.18）、`anchorMin.x = anchorMax.x = 值/2`，
        ///   **再加上它自己那个不变的 `anchoredPosition.x = 12`** ⇒ 中心 = 轨道左 + 12 + 值/2 × 481.18。
        ///   ⚠️ 2 档时手柄中心 = 493.18 ⇒ 会探出轨道右端 19.7 px，**原版就是这样**（别「顺手」夹回来）。
        /// · 两件的**纵向中心都 = 轨道中心**（原版 Handle 的 `anchorMin.y=0 / anchorMax.y=1` ⇒ 被轨道高撑开、
        ///   再对称加高 22.406/2 ⇒ 中心不动）。
        /// 🔴 **2026-10-07（波 8 · A193）**：命中区（`UpdateFpsHit`）也由这里驱动 —— 它同样是「跟着值走」
        /// 的一件，⛔ 别只摆图不摆命中区（那正是原来那条缺口）。</summary>
        void PlaceFps(int idx)
        {
            float n = FpsN(idx);                                     // 0 / 0.5 / 1（整数除法那个坑在 `FpsN` 里）
            float w = n * FpsSliderW;
            if (_fpsFill != null)
            {
                MenuDraw.ClearChildren(_fpsFill);
                if (w > 0.5f)
                    NineOut(_fpsFill, "fill", _fpsL, _fpsT, _fpsL + w, _fpsB, ArtFpsFill, 64f, 31f,
                            new Vector4(30f, 0f, 30f, 0f),
                            new Vector4(FpsFillCap * RootScale, 0f, FpsFillCap * RootScale, 0f), QText);
            }
            // 命中区先摆（⚠️ 必须在手柄那一块**之前** —— 那边有一处「整块在视口外就 return」的早退）
            UpdateFpsHit(idx);
            if (_fpsHandle != null)
            {
                float cx = _fpsL + FpsHandleCxRel(idx);              // 中心与命中区**同一个算式**（`FpsHandleCxRel`）
                float cy = (_fpsT + _fpsB) * 0.5f, half = FpsHandleSquare * 0.5f;
                var s = Screen(cx - half, cy - half, cx + half, cy + half);
                // 🔴 **手柄是常驻的一条 quad**（不随值/滚动重建 —— 重建会把自检先抓住的那个引用打成空）
                //    ⇒ 它的裁切得自己来：整块在视口外就关掉、压在视口边上就缩到可见那一块并**按同一块截 uv**
                //    （`uv` 那两行与 `MenuDraw.Rect` 里的算式**同一条**，⛔ 别自己另发明一套 —— 不截 uv 会把图压扁）。
                //    为什么非做不可：**滚到底时手柄底沿（设计 y ≈ 957.2）仍在视口下沿 954.00 之外** ——
                //    原版那层 `RectMask2D` 会切掉它，不切就探出弹窗内层底（956.39）约 1px。
                var full = new PxRect(s.x1, s.y1, s.x2, s.y2);
                PxRect vis;
                // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：`ClipRect`（纯矩形函数）⇒ **`ClipRectAbove`**
                //    （`_fpsHandle` 挂在 `_fpsSliderRoot` 下 ⇒ 父链上就是 `Viewport` 那颗节点）。
                //    ⛔ 别改回裸 `ClipRect` + `_gfxClip`：那既是「手写第二份状态」、又会让节点白挂。
                if (!MenuDraw.ClipRectAbove(_fpsHandle.transform, full, null, out vis))
                {
                    if (_fpsHandle.gameObject.activeSelf) _fpsHandle.gameObject.SetActive(false);
                    return;
                }
                if (!_fpsHandle.gameObject.activeSelf) _fpsHandle.gameObject.SetActive(true);
                _fpsHandle.SetWorldHeight(LayoutSpace.Px(vis.H));
                _fpsHandle.SetAspect(vis.W / Mathf.Max(1e-6f, vis.H));
                _fpsHandle.SetUvRect(new Rect((vis.x1 - full.x1) / full.W, (full.y2 - vis.y2) / full.H,
                                              vis.W / full.W, vis.H / full.H));
                _fpsHandle.transform.localPosition = MenuDraw.Local(_fpsSliderRoot, vis.x1, vis.y1, vis.x2, vis.y2);
            }
        }

        /// <summary>档位的上下限 = 原版 `FPS Slider` 的 `m_MinValue` / `m_MaxValue`（**0 / 2**，
        /// 且 `m_WholeNumbers = 1` ⇒ 只可能是 0、1、2 三档）。</summary>
        public const int FpsMin = 0, FpsMax = 2;

        // ============================================================ 页 2：音频（原版 `Media Tab`）

        Transform BuildAudioPage(Transform area)
        {
            var page = Node(area, "Media Tab", TabsL, TabsT, TabsR, TabsB);
            // 🆕 **2026-10-19（U3）**：重建这一页 ⇒ 上一批命中节点 / 拖动态全部作废
            //   （`Build()` 会把整棵树清掉重建；旧引用是死节点）。
            _auHit = new Transform[3]; _auHitQuad = new ImageQuad[3];
            _auHitHandle = new Transform[3]; _auHitHandleQuad = new ImageQuad[3];
            _auDragIdx = -1;
            // 🆕 2026-10-18（波 1b · A1062）：页标题改走语言表 —— 键与页签**同一条**（= `Settings/Media/Title`；
            //   ⚠️ 英文档由 `Audio` 变 `Media`、**有意**，同 `BuildTabs` 那条注释）· 同上挂刷新链。
            OnLangText(PageTitle(page, Loc.T(lkMediaTitle), 4f), () => Loc.T(lkMediaTitle));

            var box = Node(page, "Audio Settings", AuL, AuT, AuR, AuB);
            var names = new[] { "Music", "FX", "Voiceovers" };
            // 🆕 **2026-10-18（第四会话 · 「设置窗未接的标签」· 调度台已放行）**：**行标签的文字**改走表里的键。
            //   键**早就在表里**（`lkSetMusic` / `lkSetSoundFx` / `lkSetVoiceOvers` 那三条）、代码画的却是上面那排字面量 ⇒ 中文档一直印英文
            //   （判据 = `交件_换语言刷新链.md` §④·2）。⛔ **`names` 那排仍要留着** —— 它是**节点名**
            //   （下一行的 `name + " Container"`），节点名不进本地化（施工单 §⑦），换了 = 静默改树。
            //   ⚠️ 这两条音量键的中文是 `Loc.cs` 自己标「自拟」的（真值在远端 I2 表）。
            // 🔴 **2026-10-20（`A1202`）就地更正**：`names[1]` / `names[2]` 原来写
            //   `"Sound Effects"` / `"Voice-overs"` —— **那两个是页面上【印的字】，不是原版节点名**
            //   （印的字由 `keys[]` 那一行走表给，见下面）。原版行容器的 `m_Name` 逐字是
            //   **`Music Container` / `FX Container` / `Voiceovers Container`**
            //   （判据 = `python 工具/menu_rect.py bundle_menus_assets_all "Audio Settings" --depth 3 --cs`，
            //   第 1 层的三颗；本文件 4125 那条 A1181 注释里**一直抄的就是这三个原名**
            //   ⇒ 口径早就在注释里、代码没跟上）。⛔ 本笔只动这两颗，其余节点名一个字不改。
            var keys = new[] { lkSetMusic, lkSetSoundFx, lkSetVoiceOvers };
            var get = new Func<float>[] { () => WarpforgeAudio.Music, () => WarpforgeAudio.SoundFx, () => WarpforgeAudio.VoiceOver };
            var set = new Action<float>[] { WarpforgeAudio.SetMusic, WarpforgeAudio.SetSoundFx, WarpforgeAudio.SetVoiceOver };
            _audioSliders = new WfSlider[3];

            for (int i = 0; i < 3; i++)
            {
                // 🔴 **逐行查表** —— 三行行高不相等（105/106/106）、行顶步进还各加 11.2667，
                //    不能再用「`AuT` + 序号 × 一个行高」推（旧值就是这么来的，第 2/3 行偏上 11.26/23.53）。
                float t = AuRowTops[i], b = t + AuRowHs[i];
                var rowN = Node(box, names[i] + " Container", AuL, t, AuR, b);
                // 标签在上、滑块在下（原版那三行就是这个摆法）
                // 🔴 标签：原版 `Label` 锚在**行中心**（`anchoredPosition.y = +35`、pivot `(0,0.5)`、
                //    高 62/63/63）⇒ **标签顶 = 行顶 − 13.5**（三行同值，与行高无关）。
                float lt = t + AuLabelTopOff, lbB = lt + AuLabelHs[i];
                // 🆕 **2026-10-19（A1181）**：三行标签的自适应 = 原版三颗 `… Container > Label`
                //   （`Music Container` / `FX Container` / `Voiceovers Container`）逐颗实读
                //   `fs 42` · `min **18**` · `max **42**` · `base **36**` · `折行 **1**`（三颗逐值相同）。
                // 🔴 **2026-10-20（`A1201`）就地更正原来那句「⚠️ 折行宽……这一格没有字段值可抄」——
                //   那个推论不成立**：三颗的**框宽**（= 折行宽）**就在字段里**，是**横幅锚点**
                //   （`aMin.x` 恒 0、`m_SizeDelta.x` 恒 0 ⇒ 宽 = 行宽 × `aMax.x`；逐字读数 → `AuLabelAnchorWs`）。
                //   · `Music Container > Label` = **半行**（`aMax.x = 0.5`）；另两颗 = 整行（`aMax.x = 1`）。
                //   ⛔ 旧代码三颗一律传 `AuR − AuL`（整行）⇒ **第一行的框宽比原版大一倍**，
                //     而 `CheckAutoFit` 只断「渲出来 ≤ 框」、那一行的字本来就短 ⇒ **全绿**（静默，`A1201` 报的就是它）。
                //     ⚠️ 那个错只有 `A1181`（2026-10-19 接上自适应）之后才存在 —— 在那之前这一格
                //       `wrapPx = 0`（`Text` 压根没收到框宽）⇒ 它是**同一笔改动里带出来的**，不是陈年旧账。
                //   ⚠️ 原句里对的那半句仍成立：**行宽**本身是 `Audio Settings` 的 VLG（`ctrlW=1`）排出来的
                //     （prefab 里 `Music Container` 是 `0×0` 模板位、没有 `sizeDelta` 可抄）。
                //   算式 = **行宽 × `aMax.x`**（行宽 = `AuR − AuL`，与上面 `Node(box, …)` 那一句同源）。
                float boxW = (AuR - AuL) * AuLabelAnchorWs[i];
                // ⚠️ 矩形右沿也跟着收到框宽 —— 原版那一颗的 rect 就是 `[行左, 行左 + 框宽]`
                //   （pivot `(0,0.5)`、`anchoredPosition.x = 0`）；本窗 `Text` 的 `x1..x2` 只用于
                //   「可见性闸 + 建节点时那个中心」，最终横位由下面那句 `AlignLeft` 定（读数不变）。
                var lb = Text(rowN, "Label", Loc.T(keys[i]), AuL, AuL + boxW, lt, lbB, FontRowLabel, Color.white, QText,
                              null, boxW, 18f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 音频三行 Label）
                if (lb != null)
                {
                    AlignLeft(lb, new PxRect(AuL, lt, AuR, lbB));
                    // 🆕 2026-10-18（设置窗未接的标签）：这三行**只在 `BuildAudioPage` 里建一次**、
                    //   本页没有重建链 ⇒ 挂长链 `_onLabels` 就够（图像页那族每滚一格都重建 ⇒ 走短链）。
                    //   ⚠️ `k` 是**拷出来的** —— 闭包捕 `i` 会让三行全指到最后一行。
                    int k = i;
                    OnLangText(lb, () => Loc.T(keys[k]));
                }
                // 🔴 滑块本体：`WfSlider`（**工程里唯一一份**滑块实现，交互/音频接线都在那儿）
                //    ⚠️ 轨道宽与中心都按 **0.9 烘过**的值给（`WfSlider` 也是按世界尺寸画的）
                //    原版 `… Slider` 锚在**行中心**（`anchoredPosition.y = −11.1`）⇒ 中心 = 行顶 + 行高/2 + 11.1
                //    🔴 **2026-10-05（A96）**：轨道高也要一起烘 —— `AuTrackH`（原版 13）**× `RootScale`**
                //       = 11.7 画布 px。⛔ 别传裸 `AuTrackH`（那会大 11%，见 `AuTrackH` 的注释）。
                var rs = Screen(AuL, t, AuR, b);
                float cx = (rs.x1 + rs.x2) * 0.5f;
                float cy = rs.y1 + (AuRowHs[i] * 0.5f + AuSliderCyOff) * RootScale;
                var center = MainMenuSubmenuWindow.Local(rowN, cx, cy);
                int idx = i;
                // 🔴 **2026-10-07（A169）**：`WfSlider` 那三处硬编码（队列 3000 / 手柄 22.406 / 缺
                //   `+m_AnchoredPosition.x`）修掉之后，这四样**必传** —— 判据逐条：
                //   · `queue: QContent`(3133)：本窗的压暗层 3130 / 面板 3131 / 填色 3132 / 内容 **3133**
                //     全在旧值 3000 之上 ⇒ 那三根原来**被压暗一层**（真缺陷）。三层 = 3133 / 3134 / 3135
                //     —— 与 A168 那根 FPS 滑块（`QContent`/`QText`/`QOverlay`）**同一档**。
                //   · `handlePx` / `handleOffset`：**实画边长 35.406** 与 11.99988
                //     （`Handle.m_AnchoredPosition.x`）**各 × RootScale** —— 本窗把根那层 0.9 烘进矩形
                //     （见 `Screen()`），手柄也是按世界尺寸画的（同 `AuTrackH` 那条「别传裸 13」的口径）。
                //     🔴 **2026-10-07 波 8 · A197 改的就是 `handlePx` 那个数**：原来传
                //     `WfSlider.HandlePx` = 22.406 —— 那是手柄**序列化**的 `m_SizeDelta.y`、不是实画边长。
                //     判据 = uGUI `Slider.UpdateVisuals` 把手柄的 `anchorMin.y/anchorMax.y` 写成 **0 / 1**
                //     （本机 `…/com.unity.ugui/Runtime/UGUI/UI/Core/Slider.cs:616-623`）⇒ 运行时框高 =
                //     `Handle Slide Area` 高（= 本窗 13）+ 22.406 = **35.406**；110×110 方图 +
                //     `preserveAspect` 取短边 ⇒ 实画就是它（× 0.9 = **31.87** 画布 px）。
                //     🔑 **同窗自证**：A168 那根 FPS 滑块**已经按同一个 35.406 画**（同一个
                //     `m_SizeDelta`、同一个 13 高的滑区，`FpsHandleSquare`）⇒ 音频这三根现在与它同形；
                //     A197 前它们只有 20.17（**小 37%**），同一扇窗里两族不一致。
                //   · `capScale: RootScale`：端帽 184÷2 = 92、30÷2 = 15 是**设计** px ⇒ 屏上 **82.8 / 13.5**
                //     （与自检里 A168 那条端帽断言**同一个数**）。
                _audioSliders[i] = WfSlider.Create(rowN, "vol" + i, center, get[i](), v => set[idx](v),
                                                   queue: QContent,
                                                   handlePx: 35.406f * RootScale,
                                                   handleOffset: WfSlider.HandleOffsetPx * RootScale,
                                                   capScale: RootScale,
                                                   trackW: AuTrackW * RootScale, trackH: AuTrackH * RootScale);

                // 🆕 **2026-10-19（N70 P0-4 · U3）：两块命中节点**（= 原版那根 `Slider` 的 `Background` /
                //   `Handle` 两颗可射线 `Image`；判据见字段那一节）。
                //   ⚠️ 手柄那块是**动件** —— 值一变就跟着挪，由 `UpdateAudioSliderHits()` 摆（初值也由它给）。
                //   ⚠️ 队列用 `QOverlay`（3135）：必须**高于压暗层 `QShade`(3130)**，否则点滑块会落到
                //      「点窗外关窗」那颗 `BackgroundHit` 上（那正是本笔要修的症状）。
                var auTrk = AudioSliderTrackDesign(i);
                var auHnd = AudioSliderHandleDesign(i);
                _auHit[i] = Hit(rowN, "Hit", auTrk.x1, auTrk.y1, auTrk.x2, auTrk.y2, QOverlay,
                                () => AudioSliderClick(idx), null, null, null);
                _auHitQuad[i] = _auHit[i] != null ? _auHit[i].GetComponentInChildren<ImageQuad>() : null;
                _auHitHandle[i] = Hit(rowN, "Handle Hit", auHnd.x1, auHnd.y1, auHnd.x2, auHnd.y2, QOverlay,
                                      () => AudioSliderClick(idx), null, null, null);
                _auHitHandleQuad[i] = _auHitHandle[i] != null ? _auHitHandle[i].GetComponentInChildren<ImageQuad>() : null;
            }
            UpdateAudioSliderHits();

            // ② 🆕 **2026-10-17（T17）**：原版这一页的下半 = `Visual Settings > WindowMode Selector`
            //   （`Media Tab` 的第二个孩子；组顶 = `Audio Settings` 的底 **630.947**，VLG spacing 0）。
            //   🔴 **PC 档才显示** —— `Media Tab` 根上那颗 `PlatformBasedComponents` 的表逐条实读：
            //   `android(0) → Visual Settings enable 0` · `iOS(10) → 0` · **`PC(20) → 1`**
            //   （枚举 `PlatformBasedComponents.PlatformDisplay`）。我们是 PC ⇒ 建、且常显。
            {
                var visual = Node(page, WinVisualSettingsName, VsL, VsT, VsR, VsB);
                var winRow = Node(visual, "WindowMode Selector", WinL, WinT, WinR, WinB);
                var winFld = Node(winRow, "Dropdown", WinL, WinT, WinBoxR, WinB);
                var winBg = Rect(winFld, "bg", WinL, WinT, WinBoxR, WinB, ArtLangField, QContent, GenFieldTint);
                // caption = 原版 `Dropdown > Label`（fs 18 · base 14 · auto 18~40 · 折行 0）。
                // 🔴 这一颗是**白**的（逐字段实读 `(1,1,1,1)`）；画质 / 手牌那两颗是灰 `(0.67)`
                //   —— 三颗各照各的原版件，⛔ 别归一。
                _winCap = Text(winFld, "Label", WindowModeOptionLabels()[WindowModeOptionIndexForUi()],
                               WinL + GenCapInset, WinBoxR - GenCapInset, WinT + DdCapTop, WinB - DdCapBottom,
                               GenCapFontPx, Color.white, QText, null, 0f, 18f, 40f, 14f, 45f, 10f);   // B106_W15：小屏档 45/10（§3·11）
                if (_winCap != null)
                    AlignLeft(_winCap, WinCapRect());
                // 🆕 会话450（BUG-4）：caption 每次换语言/重刷都走同一处（按「界面已选下标」取词 + 重新左对齐）——
                //   原来只 `SetText` ⇒ ① 选完那一刻按滞后的 Screen.fullScreen 取回旧档；② SetText 后 Label 以旧锚点居中，长译文会偏。
                _onLabels.Add(RefreshWindowModeCaption);
                // 箭头：20×20 · 右沿 = 框右 − 5 · 顶 = 行顶 + 19.69（与画质那颗逐值相同）
                Rect(winFld, "Arrow", WinBoxR - DdArrowRightInset - DdArrowW, WinT + DdArrowTop,
                     WinBoxR - DdArrowRightInset, WinT + DdArrowTop + DdArrowW,
                     ArtLangArrow, QOverlay, GenArrowTint, true);
                // 行右标签：原版 `Label`（TMP `'Modo Ventana'`、`Localize.mTerm = Settings/Media/WindowMode`；
                //   fs 42 · base 36 · auto **1**~42 · 折行 1 —— ⚠️ 下限是 **1**，与画质那行（29）**不同**
                //   ⇒ 逐颗实读，⛔ 别按同页别的行推）。
                Func<string> winText = () => UiTerm("Settings/Media/WindowMode", "Window Mode", WinTermWhere);
                var winLb = Text(winRow, "Label", winText(), WinTextL, WinR, WinT, WinB,
                                 FontRowLabel, Color.white, QText, null, WinR - WinTextL, 1f, 42f, 36f, 50f, 10f);   // B106_W15：小屏档 50/10（§3·11 窗口模式行 Label）
                if (winLb != null) AlignLeft(winLb, new PxRect(WinTextL, WinT, WinR, WinB));
                OnLangText(winLb, winText);
                _ddWindowMode = BuildDropdown(winFld, WinL, WinT, WinBoxR, WinB,
                                              WindowModeOptionLabels, () => WindowModeOptionIndexForUi(), ChooseWindowModeOption,
                                              "Media > WindowMode Selector");
                Hit(winRow, "Hit", WinL, WinT, WinBoxR, WinB, QOverlay, () => ToggleDropdown(_ddWindowMode),
                    winBg, ArtLangField, selectedArt: ArtLangFieldSel);
            }

            // ⛔ **2026-10-22（W62-D4 · 真机审计）删掉了原来这里那一行「音量走 AudioMixer」说明**：
            //  它**是我们自己加的**（自拟键 `Settings/Media/AudioMixerNote` + 自拟文案），原版**没有这个节点**。
            //  判据（逐字段实读，全文 → `资料/普查产出_1022/W62_缺陷诊断.md` §D4）：
            //  `bundle_menus_assets_all/GameObject/Media Tab.json` 的 `RectTransform_5522936096292634534`
            //   只有 **3 个子件**：`Tab Title` · `Audio Settings` · `Visual Settings`；
            //   全库 `assets_full/*/GameObject/*.json` 里名字以 `Note` 开头的 **0 个**。
            //  ⇒ 连 `Loc.cs` 那条键、三处自检引用一并删（别留半条死词条）；`Editor/SettingsScene.cs`
            //    另有一条「子件数 = 3」的断言盯着它别再长回来。
            Debug.Log("[Settings] 音频页：已补建原版下半 `Visual Settings > WindowMode Selector`"
                    + "（`Media Tab` 的 `PlatformBasedComponents`：**PC 档 enable 1**、android/iOS 0）；"
                    + "选项 = 原版 I2 那两条 `Settings/Media/WindowMode/{Fullscreen,Windowed}`，"
                    + "默认值读运行时 `Screen.fullScreen`（= 原版 `GameStaticData.noFullScreen` 的等价物）。");
            return page;
        }

        WfSlider[] _audioSliders;

        // ==================================================================
        //  🆕 **2026-10-19（`N70` P0-4 · U3）：壳侧三根音量滑条的指针路径 + 悬停/按下反馈**
        //
        //  🔴 **为什么要补指针路径（不只是「喂状态」）**：这三根 `WfSlider` 原来**没有任何命中节点** ——
        //    窗里唯一能吃到点击的是 `BackgroundHit`（压暗层，`onClick = Close`）⇒ 真鼠标点轨道
        //    = **把设置窗关掉**，值一点都不会变（自检一直绿：它走 `SetValue` 直调）。
        //    判据/先例 = 同窗那根 FPS 滑块（`_fpsHit` / `_fpsHitHandle` 两个节点、轨道 + 手柄外扩框
        //    的**真并集**）；原版那三根 `… Slider` 的射线目标同样是 `Background`（pad 0）与 `Handle`
        //    （`m_RaycastPadding = −25`）两颗 `Image`。
        //  🔴 **反馈内核在 `Battle/WfSlider.cs`**（`SetHover/SetPressed/SetInteractable/TickFeedback`，
        //    判据 = 原版 `Slider` 的 ColorTint：HL 0.9608 / PR 0.7843 / DIS α0.502 / fade 0.1）——
        //    本文件**只负责每帧喂状态**（⛔ 不改 `Battle/**`，也不在壳侧再写一份色偏算式）。
        Transform[] _auHit, _auHitHandle;          // 轨道 / 手柄命中节点（= 原版 Background / Handle）
        ImageQuad[] _auHitQuad, _auHitHandleQuad;  // 上面两节点里那颗透明 quad（换值时跟着挪）
        int _auDragIdx = -1;                       // 正在拖的那一根（-1 = 没在拖）

        /// <summary>自检读：正在拖第几根（-1 = 没在拖）。</summary>
        public int AudioSliderDraggingForTest { get { return _auDragIdx; } }

        /// <summary>第 i 根滑块的**轨道**矩形（**设计 px**，左上原点）。
        /// 判据 = 原版那三根 `… Slider` 锚 `(0,0.5)→(1,0.5)` ⇒ 撑满行、高 `m_SizeDelta.y = 13`；
        /// 中心 y = 行顶 + 行高/2 + `m_AnchoredPosition.y(−11.1)` 的镜像（本窗 y 向下）—— 见 `AuSliderCyOff`。</summary>
        PxRect AudioSliderTrackDesign(int i)
        {
            float cy = AuRowTops[i] + AuRowHs[i] * 0.5f + AuSliderCyOff;
            return new PxRect(AuL, cy - AuTrackH * 0.5f, AuR, cy + AuTrackH * 0.5f);
        }

        /// <summary>第 i 根滑块的**手柄命中框**（**设计 px**，已含原版 `m_RaycastPadding = −25` 的外扩）。
        /// 中心 x = 轨道左 + `m_AnchoredPosition.x`(11.99988) + 值 × 滑区宽（轨道宽 − 10）；
        /// 布局框 = `m_SizeDelta`(46.811 × 35.406)—— 与 FPS 那根同一组原版字面量（`HandleFrameW/H`）。
        /// ⚠️ ⛔ 别改成读画出来的 quad：那是 `preserveAspect` 缩过的视图，不是原版判射线用的布局框。</summary>
        PxRect AudioSliderHandleDesign(int i)
        {
            var s = _audioSliders != null && i < _audioSliders.Length ? _audioSliders[i] : null;
            float cy = AuRowTops[i] + AuRowHs[i] * 0.5f + AuSliderCyOff;
            float t = s != null ? Mathf.InverseLerp(s.Min, s.Max, Mathf.Clamp(s.Value, s.Min, s.Max)) : 0f;
            float hx = AuL + WfSlider.HandleOffsetPx + t * ((AuR - AuL) - WfSlider.SlideRightInsetPx);
            float hh = AuTrackH + WfSlider.HandleFrameH;        // 13 + 22.406 = 35.406 设计 px（uGUI 运行时框高）
            var frame = new PxRect(hx - WfSlider.HandleFrameW * 0.5f, cy - hh * 0.5f,
                                   hx + WfSlider.HandleFrameW * 0.5f, cy + hh * 0.5f);
            return WfSlider.HandleHitRect(frame);              // 四边外扩 −25（唯一一份算式）
        }

        void AudioHitRectsCanvasPx(int i, out PxRect track, out PxRect handle)
        {
            var t = AudioSliderTrackDesign(i);
            var h = AudioSliderHandleDesign(i);
            track = Screen(t.x1, t.y1, t.x2, t.y2);
            handle = Screen(h.x1, h.y1, h.x2, h.y2);
        }

        /// <summary>把两块命中 quad 挪到当前值对应的位置（手柄是动件；轨道不动但同一处摆，省一条分支）。
        /// 🔴 复用 FPS 那一份 `UpdateFpsHitQuad`（裁切 + 摆位 + 关掉视口外那块的算式**只此一份**）。</summary>
        void UpdateAudioSliderHits()
        {
            if (_audioSliders == null || _auHit == null) return;
            for (int i = 0; i < _audioSliders.Length; i++)
            {
                if (_audioSliders[i] == null) continue;
                PxRect track, handle;
                AudioHitRectsCanvasPx(i, out track, out handle);
                UpdateFpsHitQuad(_auHit[i], _auHitQuad[i], track);
                UpdateFpsHitQuad(_auHitHandle[i], _auHitHandleQuad[i], handle);
            }
        }

        /// <summary>指针是不是落在第 i 根滑块上（= 原版 `Background ∪ Handle` 的可射线范围）。
        /// 🔴 几何判据转发 `WfSlider.Contains`（**唯一一份**：轨道 pad 0 + 手柄 pad −25 的真并集）；
        /// 再套一次视口可见性（原版 `RectMask2D` 连射线一起裁）。</summary>
        /// <summary>🆕 会话450（BUG-1）：模态浮层（任意通用下拉 / 语言列表 / 登录弹窗）开着时，原版有全屏 `Blocker` / 独立弹窗
        /// 盖在内容上，底下的滑条收不到指针。本窗这两根滑块走 `Input` 轮询（不经过 `PointerLayer` 的命中排序），
        /// 必须自己认这道闸，否则点下拉选项/挡板会同时改到选项下面的音量或帧率。</summary>
        bool RawSliderPointerBlocked()
        {
            return AnyDropdownOpen || LangListOpen || LoginWindowOpen;
        }

        bool AudioSliderHoverAt(int i, Vector3 world)
        {
            var s = _audioSliders != null && i >= 0 && i < _audioSliders.Length ? _audioSliders[i] : null;
            // 🆕 会话450（BUG-1 · 根因）：`WfSlider.Visible` 只读 `_root.activeSelf` —— 媒体页整页被 `SetActive(false)`
            //   之后滑条根自己的 activeSelf 仍是 true ⇒ 旧判断放行；而 `VisibleAbove` 只算视口裁切、不看激活链。
            //   这里补上真正的可见性（整条父链激活）＋「当前就是媒体页」。非当前页控件一律不收指针。
            if (s == null || !s.Visible || s.Node == null || !s.Node.gameObject.activeInHierarchy) return false;
            if (Current != SettingsTab.Audio || RawSliderPointerBlocked()) return false;
            if (!s.Contains(world)) return false;
            var px = MenuDraw.PixelOfDesign(world);           // 画布 px —— 与 `Screen()` 同一帧
            return MenuDraw.VisibleAbove(s.Node, new PxRect(px.x - 0.5f, px.y - 0.5f, px.x + 0.5f, px.y + 0.5f), null);
        }

        /// <summary>点一下（= 原版 `Slider.OnPointerDown` 的 else 分支：**值跳到点的位置**）。
        /// ⚠️ 批处理里 `Mouse.current` 是 `null` ⇒ 自检走 <see cref="AudioSliderPointerAt"/>，不走这里。</summary>
        void AudioSliderClick(int i)
        {
            var s = _audioSliders != null && i >= 0 && i < _audioSliders.Length ? _audioSliders[i] : null;
            if (s == null) return;
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：`Mouse.current`/`position` → `Input.mousePresent`/`Input.mousePosition`，1:1
            if (!Input.mousePresent) return;
            Vector3 world = LayoutSpace.ScreenToWorld(Input.mousePosition, LayoutSpace.Cam);
            if (AudioSliderHoverAt(i, world)) s.SetFromPointer(world);
        }

        /// <summary>喂一次指针（**世界坐标** + 左键两态）—— 三根滑块共用的唯一指针路径。
        /// 返回落在第几根上（-1 = 没落在任何一根上）。
        /// <para>🔴 **为什么 `public`**：批处理里 `Mouse.current == null`、`Update` 也不跑 ⇒ 自检
        /// （`Editor/SettingsScene.cs`）只能直调它；它与生产路径 <see cref="UpdateAudioSliders"/> 是**同一个函数**，
        /// 所以断言打的不是「专供自检的假口」。</para>
        /// <para>语义照 uGUI：悬停 = 指针在滑块上（与按不按无关）；按下 = **正在拖这一根**，
        /// 优先级在悬停之上（`WfSlider` 内部已经是这一档，本函数只喂两个布尔值）。</para></summary>
        public int AudioSliderPointerAt(Vector3 world, bool pressedThisFrame, bool held)
        {
            if (_audioSliders == null) return -1;
            // 🆕 会话450（BUG-1）：这一口 = `UpdateAudioSliders` 每帧喂的真实指针路径。不在媒体页 / 被浮层盖住 ⇒
            //   这一拍指针跟滑条无关：悬停/按下全收、拖动态立刻断（切页后绝不能在看不见的地方继续改音量）。
            if (Current != SettingsTab.Audio || RawSliderPointerBlocked())
            {
                _auDragIdx = -1;
                for (int i = 0; i < _audioSliders.Length; i++)
                {
                    var s0 = _audioSliders[i];
                    if (s0 == null) continue;
                    s0.SetHover(false); s0.SetPressed(false); s0.TickFeedback();
                }
                UpdateAudioSliderHits();
                return -1;
            }
            int over = -1;
            for (int i = 0; i < _audioSliders.Length; i++)
                if (AudioSliderHoverAt(i, world)) over = i;

            if (pressedThisFrame) _auDragIdx = over;          // -1 = 点在空白 ⇒ 不开始拖
            // 拖到一半页面被藏起来 / 节点没了 ⇒ 立刻收手（⛔ 别在看不见的地方继续改音量）
            if (_auDragIdx >= 0 && (_audioSliders[_auDragIdx] == null || !_audioSliders[_auDragIdx].Visible
                                    || _audioSliders[_auDragIdx].Node == null || !_audioSliders[_auDragIdx].Node.gameObject.activeInHierarchy))
                _auDragIdx = -1;
            else if (_auDragIdx >= 0 && !held && !pressedThisFrame)
                _auDragIdx = -1;                              // 松手

            for (int i = 0; i < _audioSliders.Length; i++)
            {
                var s = _audioSliders[i];
                if (s == null) continue;
                s.SetHover(i == over);
                s.SetPressed(i == _auDragIdx);
            }
            if (_auDragIdx >= 0 && _audioSliders[_auDragIdx] != null)
                _audioSliders[_auDragIdx].SetFromPointer(world);   // 按下即定位 + 按住拖动
            for (int i = 0; i < _audioSliders.Length; i++)
                if (_audioSliders[i] != null) _audioSliders[i].TickFeedback();   // 0.1s 补间（批处理里即时）
            UpdateAudioSliderHits();                               // 手柄跟着值走 ⇒ 命中块也跟
            return over;
        }

        /// <summary>每帧（**真 Play**）：把指针喂给三根滑块。批处理里 `Update` 不跑 ⇒ 零开销。</summary>
        void UpdateAudioSliders()
        {
            if (_audioSliders == null || !gameObject.activeInHierarchy) return;
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：指针位置 + 左键两态 → 旧输入同名量，1:1
            if (!Input.mousePresent)
            {
                // 🆕 会话450（BUG-1）：松手/鼠标暂不可见时也要把拖动态收掉（否则切页回来还挂着上一根的按下态）。
                if (_auDragIdx >= 0) AudioSliderPointerAt(Vector3.zero, false, false);
                return;
            }
            AudioSliderPointerAt(LayoutSpace.ScreenToWorld(Input.mousePosition, LayoutSpace.Cam),
                                 Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
        }


        // ============================================================ 每帧

        void Update()
        {
            // ⚠️ 批处理下 `Update` 不跑（自检自己 `Pump`）—— 这里只服务真 Play。
            // 🆕 **A168**：FPS 滑块的「按 / 拖」（原版 `Slider.OnPointerDown/OnDrag`）。
            //    ⚠️ 没走 `WindowButton.onClick`：那条路**不带落点**（`Action` 无参），而滑块要的是「点在哪」；
            //      `Hit` 那一条只负责**吃下这一下**（别让射线穿到吸收层）。批处理里自检直调 `SetFpsFromCanvasX`。
            UpdateFpsDrag(); AdvanceCog(Time.deltaTime); TickLoginWait(Time.deltaTime);   // 🆕 B97_W14：`Cog` 那颗齿轮（原版 `SimpleRotation`，-20°/s）· B106_W15：登录等待态
            // 🆕 2026-10-19（N70 P0-4 · U3）：音频页三根滑块的指针路径 + 悬停/按下反馈
            //   （必须排在下面那道「只有联机页才继续」的早退**之前** —— 那三根在 Media 页）。
            UpdateAudioSliders();
        }

        // ============================================================ 绘图小工具（本窗自用）
        //
        // ⚠️ 不复用 `MainMenuSubmenuWindow` 的那套：那套是**子菜单窗**（`Content Area` 在屏幕左上、
        //    左栏 165 宽贴着屏幕边）；本窗是**居中弹窗**、左栏在弹窗里（178.42 宽）。
        //    两套的矩形语义不同 ⇒ 复用得先把两边都参数化，反而更容易错。判据都在这一个文件里。

        static Transform Node(Transform parent, string name, float x1, float y1, float x2, float y2)
        {
            var s = Screen(x1, y1, x2, y2);
            return MenuDraw.Node(parent, name, new PxRect(s.x1, s.y1, s.x2, s.y2));
        }
        ImageQuad Rect(Transform p, string n, float x1, float y1, float x2, float y2, string art, int q,
                       Color? tint = null, bool keepAspect = false, PxRect? clip = null)
        {
            var s = Screen(x1, y1, x2, y2);
            return MenuDraw.Rect(p, Tex(art), new PxRect(s.x1, s.y1, s.x2, s.y2), n, q, tint, keepAspect, clip);
        }
        ImageQuad Nine(Transform p, string n, float x1, float y1, float x2, float y2, string art,
                       float tw, float th, Vector4 border, int q, Color? tint)
        {
            var t = Tex(art);
            if (t == null) return null;
            var s = Screen(x1, y1, x2, y2);
            var go = MenuDraw.Nine(p, t, new PxRect(s.x1, s.y1, s.x2, s.y2), border, tw, th, q, tint, true, n);
            return go != null ? go.GetComponentInChildren<ImageQuad>() : null;
        }
        /// <summary>九宫格（本窗用）—— 比 `Nine` 多一个 `borderOutPx`：**画出来**的端帽尺寸。
        /// 🔴 为什么需要它：原版有些 Image 带 `m_PixelsPerUnitMultiplier`，uGUI 按
        /// `m_Border ÷ ppuMultiplier` 画端帽（`Image.GenerateSlicedSprite`：
        /// `GetAdjustedBorders(border / multipliedPixelsPerUnit, rect)`，`Image.cs:1157`）
        /// —— 本页 FPS 那一行那两张是 **ppuMul 2**（184→**92**、30→**15**），而 `MenuDraw.Nine` 默认按贴图 px 原样画。
        /// ⚠️ 音频页那三根走 `Battle/WfSlider`（没传这个参数 ⇒ 端帽按 184 画）、不在本件白名单 ⇒ 另记在报告里。
        /// 宽 ≤ 0（0 档的 `Fill`，原版那条矩形宽就是 0）⇒ 不建。</summary>
        ImageQuad NineOut(Transform p, string n, float x1, float y1, float x2, float y2, string art,
                          float tw, float th, Vector4 border, Vector4 borderOut, int q, PxRect? clip = null,
                          Color? tint = null)
        {
            var t = Tex(art);
            if (t == null || x2 - x1 <= 0.01f) return null;
            var s = Screen(x1, y1, x2, y2);
            var go = MenuDraw.Nine(p, t, new PxRect(s.x1, s.y1, s.x2, s.y2), border, tw, th, q,
                                   tint, true, n, borderOut, clip);
            return go != null ? go.GetComponentInChildren<ImageQuad>() : null;
        }
        void Tiled(Transform p, string n, float x1, float y1, float x2, float y2, string art, float tile, int q)
        {
            var s = Screen(x1, y1, x2, y2);
            MenuDraw.Tiled(p, Tex(art), new PxRect(s.x1, s.y1, s.x2, s.y2), tile, q, n, null);
        }
        /// <summary>摆一段文字。🆕 `clip` 非空时**照原版 `RectMask2D` 办**（图与文字一视同仁）：
        /// 整块在视口外 ⇒ 不建；压在视口边上 ⇒ 把**渲染网格**裁到框内（`MenuDraw.ClipText` ——
        /// 裁的时机必须在**定完字号之后**，同 `MenuWindowBase.Text` 那条）。
        ///
        /// <para>🔴 **A171（2026-10-07）：字号也要过 `RootScale`，和矩形同一个漏斗里缩。**
        /// `fs` 是**原版未缩放的**设计 px（= 原版那批 TMP 的 `m_fontSize` 原文，如 `Tab Title` 55）。
        /// 而原版窗体根上那层 **`m_LocalScale = 0.9`** 是**烘进坐标**的（见 `Screen()` 的注释）——
        /// 原版屏幕上量到的字号就是 `fs × 0.9`。矩形已经在上面那句 `Screen()` 里缩过、字没缩 ⇒
        /// **全窗文字都比原版大 11%**（55 会画成 55 而不是 49.5）。本窗的文字**只有这一个入口**
        /// （15 处 `Text(...)` + `PageTitle`），所以缩在这里 = 全窗一起缩。
        /// ⛔ **别把 0.9 写进 `MenuDraw.Text`**：那是共用件，别的窗根上没有这层缩放
        /// （8 个宿主窗逐一核过，只有设置窗是 0.9）⇒ 写进去会把它们一起缩小。
        /// ⛔ **也别在 15 个调用点各写一遍 `× RootScale`**：漏一处就又是一块大 11% 的字，
        /// 而且「原版设计值 → 世界」这条规矩会在两个地方各写一份（CLAUDE.md §三：迟早不一致）。
        /// ⚠️ **新加文字必须走这个漏斗**（直接调 `MenuDraw.Text` 会静静少缩 11% —— `MenuInputField`
        /// 就是这么一个入口，它在自己那边缩，见 `InputFontPx`）；`Editor/SettingsScene.cs` 里有一条
        /// **扫全窗**的断言盯着这件事（有 `Label` 不在 `{49.5, 37.8, 36, 31.5, 30.6}` 里就红）。</para>
        ///
        /// <para>📌 判据（原版）：`Tab Title` 的 `m_fontSize = 55`（原版 prefab 实读，见文件头 `PageTitleFontPx`）
        /// × 根 `m_LocalScale 0.9` = **49.5 画布 px**。⛔ 不是 55。</para>
        ///
        /// <para>🆕 **2026-10-19（`A1181`）：补上【自适应字号】那半边 —— 本漏斗原来【没地方传】autosize。**
        /// 它原来只有 `clip` 一个跟布局有关的形参，而 `MenuDraw.Text` 的自适应那一段**写在
        /// `if (wrapPx > 0f)` 里面**（`TextCore`，`Shell/MenuDraw.cs`）⇒ 走本漏斗的 **41 个调用点**
        /// （`Text` 37 + `PageTitle` 4；另 `ActionButton`/`At` 3 处转发）**一处都开不了自适应**
        /// —— 而原版 `Main Menu Settings Window` 里**压倒多数**的 TMP 是 `m_enableAutoSizing = 1`
        /// （逐颗现读见 `资料/普查产出_第十会话/R2_A1126原版autosize真值.md` §3 注⑥）。</para>
        ///
        /// <para>🔴 **四个新形参的量纲 = 原版设计 px**（与 `fs` / `x1..x2` **同一档**，进来的都是**未缩放**的原版值），
        /// 内部**统一 × `RootScale`** 再交给 `MenuDraw.Text` —— 与 `fs * RootScale` 那一句同一条规矩，
        /// ⛔ 别在调用点自己乘（那会把 0.9 写成第二份，迟早不一致）。</para>
        ///
        /// <para>🔴 **`wrapPx` 在这里的语义 = 【原版那一颗的 `m_TextWrappingMode`】**（不是「随手给个宽度」）：
        /// · **原版 `折行 = 1`（`Normal`）⇒ 传这一格的框宽**（`x2 - x1`，= 原版那颗的 `m_SizeDelta.x`，
        ///   本窗逐档核过两者相等）；
        /// · **原版 `折行 = 0`（`NoWrap`）⇒ 传 `0`**（本窗多数行标签就是这一档）。
        /// ⚠️ 但 `MenuDraw.Text` 只要 `wrapPx > 0` 就**顺带把模式开成 `Normal`**
        /// （`TmpFont.SetWrapWidthRect` 无条件写）⇒ **折行 = 0 那一档由本漏斗在它返回后 `SetWrapping(false)` 还原**
        /// （成对写法同 `Shell/CardDetailPopup.cs` 的 A404 / A205 / A34-F4 那一族）。
        /// ⛔ **那一对不能挪到 41 个调用点各写一遍** —— 同一个理由（本文件那条「别在 N 个调用点各写一遍 ×0.9」）。</para>
        ///
        /// <para>🔴 **`autoMinPx <= 0` ⇒ 完全走旧路**（一个字节不变：`wrapPx` 也不传）——
        /// 这是本笔「原版**关着** autosize 的那些点不许动」的机械保证（31 处不接的调用点够不到这一支）。</para>
        /// <para>⚠️ `MenuDraw.Text` 的那道闸是 `wrapPx > 0 ∧ autoMinPx > 0 ∧ fontPx > autoMinPx`
        /// **三条全真**才 `SetAutoFitBox` ⇒ 原版 `m_fontSizeMin == m_fontSize` 的那些站
        /// **传了也不生效**（本窗只有 1 处：`LanguagesDropdown > Label`，18/18 —— 如实记在报告里，
        /// ⛔ 那要改共用件才治得了，不在本件白名单）。</para>
        /// <para>⚠️ **折行 = 0 但仍然开自适应的那些点**，自适应框的宽取的是**本格框宽**
        /// （原版那颗的宽有一批是 `HorizontalLayoutGroup` / `VerticalLayoutGroup` 排出来的 ⇒
        /// prefab 里读到的只是 `0×0` 模板位，**没有字段值可抄**）—— 这一格**不是原版字段值**，
        /// 已逐站登记在报告里。</para>
        /// <para>🔴 **2026-10-11（`A1195` 收口）—— 本条与 `Shell/MenuWindowBase.Text`【故意不同】，⛔ 别把两边改成一个样**：
        /// 本方法把**两个开关拆开**（`wrapPx` = **折行开关** · `autoMinPx` = **自适应开关**），
        /// 而 `MenuWindowBase.Text` / `MenuDraw.TextCore` 那条闸是「**折行与自适应共用 `wrapPx` 一个开关**」。
        /// **⛔ 不能统一** —— 原版**真的有「折行 = 0 且开着 autosize」那一档**（例：社交那五条 `Button Text` =
        /// `auto[12~38]` · **折行 = 0**）；**统一 = 把那档丢掉**。
        /// 🔴 **代价（如实登记）**：`MenuWindowBase.Text` 那一族**表达不出那个组合** ⇒ 谁要用，得直调
        /// `MenuDraw.Text` 或走本方法这条漏斗；⚠️ **反向亦然** —— 本方法**不该**被改成 `TextCore` 那个形状。</para></summary>
        /// <param name="wrapPx">**原版那一颗的折行档**：`> 0` ⇒ 折行开（值 = 折行宽 = 本格框宽）；
        /// `0` ⇒ 原版 `NoWrap`（见上面那三段）。单位 = 原版设计 px。</param>
        /// <param name="autoMinPx">= 原版那一颗的 `m_fontSizeMin`（**设计 px**）；`<= 0` ⇒ **不接自适应**（旧路）。</param>
        /// <param name="autoMaxPx">= 原版那一颗的 `m_fontSizeMax`（设计 px）；`<= 0` ⇒ 退回 `fs`（`MenuDraw` 的既有语义）。</param>
        /// <param name="autoBasePx">= 原版那一颗的 `m_fontSizeBase`（设计 px）；`<= 0` ⇒ 退回调用方那一档。</param>
        /// <param name="ssMaxPx">= 原版那一颗 `EverguildTextController.smallScreenMaxFontSize`（设计 px；
        /// 判据 → `判据/AUD05_state_matrix_设置窗.md` §3·11 那张逐族表）。`<= 0` 且 `ssMinPx <= 0` ⇒ **不接小屏档**（旧路）。
        /// ⚠️ 原版这两格**只在 `EverguildTextController.Awake` 末尾**生效（`Application.isPlaying` 且
        /// `smallScreenUI` 为真）⇒ 编辑器批处理里恒不生效（`Label.SmallScreenSizeAppliedForTest` 会留痕）。</param>
        /// <param name="ssMinPx">= 原版那一颗 `smallScreenMinFontSize`（设计 px）。见上。</param>
        /// <param name="face">= 原版那一颗 TMP 的 `m_FontAsset`（**逐窗的「站点→面」**）。
        /// 🔴 **2026-11-04（`B141-W13` · B138 §4 `4-01`）**：本窗 **102 颗 TMP 全部**指向
        /// `Pragati-Regular SDF`（guid `2548b731a71f84745a1b13c211c923ca`；`Main Menu Settings Window.prefab`
        /// 逐颗实读 + `Settings Menu Tab Toggle.prefab` 同值）⇒ 本漏斗的缺省面 = `Face.LatinCardBody`（= Pragati）。
        /// ⚠️ **汉字照样走 CJK**：`Label.ActualFace` 见 `Loc.HasCjk(文本)` 就翻回 `Cjk`（拉丁面没有汉字字形）。
        /// ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-01` + prefab 102/102 `Pragati-Regular SDF`）</param>
        /// <summary>🆕 **B106_W15（2026-10-31）**：漏斗**收到的**小屏字号两格（`父节点名/本节点名` → `(maxPx, minPx)`，设计 px）。
        /// <para>⚠️ 这是**接线口径**的读口，不是「有没有生效」：原版那两格只在 `Application.isPlaying` 且
        /// `smallScreenUI` 为真时落到 TMP（`Label.ApplySmallScreenTextSize` 头两句）⇒ **编辑器批处理里恒不生效**，
        /// 断言只能断「漏斗传了原版那两格」（真机观感另验）。</para>
        /// <para>由 <see cref="Build"/> 开头清空（每次建树重记一份）。</para></summary>
        public static readonly System.Collections.Generic.Dictionary<string, Vector2> SmallScreenRequestedForTest =
            new System.Collections.Generic.Dictionary<string, Vector2>();

        Label Text(Transform p, string n, string s0, float x1, float x2, float y1, float y2, float fs, Color c, int q,
                   PxRect? clip = null,
                   float wrapPx = 0f, float autoMinPx = 0f, float autoMaxPx = 0f, float autoBasePx = 0f,
                   float ssMaxPx = 0f, float ssMinPx = 0f,
                   TmpFont.Face face = TmpFont.Face.LatinCardBody)
        {
            // 记录接线的两格（在「可见性闸」之前 —— 闸只决定今天建不建，不改变「这一站照原版传了什么」）
            if (ssMaxPx > 0f || ssMinPx > 0f)
                SmallScreenRequestedForTest[(p != null ? p.name : "?") + "/" + n] = new Vector2(ssMaxPx, ssMinPx);
            var s = Screen(x1, y1, x2, y2);
            var r = new PxRect(s.x1, s.y1, s.x2, s.y2);
            // 🔴 **2026-10-13（A435 阶段 2 · 丙）**：两处都改走**节点态**那一版 ——
            //   本窗的调用点现在**一律不传 `clip`**（裁切状态长在 `BuildGraphicsPage` 建的那颗
            //   `Viewport` 的 `ViewportClip` 上）⇒ 沿用裸 `Visible` / `if (clip.HasValue)`
            //   的话这一族文字**整块不吃裁切**（静默）。
            //   ⚠️ `clip` 形参照旧原样传（非空 = 显式覆盖那一档赢）。
            if (!MenuDraw.VisibleAbove(p, r, clip)) return null;
            // 🆕 A1181：**自适应框的宽**。折行开的那一档直接用 `wrapPx`（= 原版 `m_SizeDelta.x`）；
            //   折行 = 0 但原版开了自适应的那一档，`wrapPx` 是 `0`（那是「折行档」的开关）⇒ 这里补本格框宽。
            //   ⛔ 两个都不给（`autoMinPx <= 0`）⇒ `fitW = 0` ⇒ 下游一个分支都不进 = **旧行为逐位不变**。
            float fitW = wrapPx > 0f ? wrapPx : (autoMinPx > 0f ? x2 - x1 : 0f);
            var lb = MenuDraw.Text(p, r, s0, c, n, fs * RootScale, q,          // 🔴 A171：字跟着坐标一起缩
                                   fitW * RootScale, autoMinPx * RootScale,
                                   autoMaxPx * RootScale, autoBasePx * RootScale,
                                   face: face);                                 // 🔴 2026-11-04 B141-W13 · §4 `4-01`
            if (lb == null) return null;
            // 🔴 A1181：**折行 = 0 那一档还原**（`MenuDraw.Text` 顺带把它开成了 `Normal`，见方法头那段）。
            //   必须在 `ClipText` **之前**：`SetWrapping` 内部 `ForceRelayout` 会重排 mesh、把上一刀抹掉。
            if (autoMinPx > 0f && wrapPx <= 0f) lb.SetWrapping(false);
            // 🆕 **2026-10-31（B106_W15）小屏字号档**：原版 `EverguildTextController.Awake` 末尾按
            //   `smallScreenMaxFontSize / smallScreenMinFontSize` 改 TMP 的 `fontSizeMax/Min`。
            //   ⚠️ **必须排在基线字号 / 自适应框之后**（`Label.SetSmallScreenFontSizes` 的 doc 写死）
            //   、又**必须排在 `ClipText` 之前**（它内部会 `ForceMeshUpdate` 重排 mesh，会把裁切那一刀抹掉）。
            //   ⚠️ `Label` 那边收的是**画布 px**（同 `SetAutoFitBox` 的 minPx/maxPx）⇒ 这里与上面同一条 × `RootScale`。
            if (ssMaxPx > 0f || ssMinPx > 0f) lb.SetSmallScreenFontSizes(ssMaxPx * RootScale, ssMinPx * RootScale);
            // 🔴 **裁切必须是最后一步**（`SetGlyphHeight` / `SetAutoFitBox` / `SetWrapWidth` 任何一次重排
            //   都会把 mesh 重算回去 —— 同 `MenuDraw.Text` 那条）。本笔多出来的 `SetWrapping` 也在这之前。
            MenuDraw.ClipText(lb, clip, default(Vector2));
            return lb;
        }
        Transform Hit(Transform p, string n, float x1, float y1, float x2, float y2, int q, Action a,
                      ImageQuad target = null, string art = null, string hoverArt = null, PxRect? clip = null,
                      string clickCue = null, string selectedArt = null)
        {
            var s = Screen(x1, y1, x2, y2);
            // ⚠️ 位置实参：`MenuDraw.Hit` 在 `hoverArt` 与 `clip` 之间还有一颗 `pressedArt`（本窗不用它 ⇒ 显式 null）
            var hit = MenuDraw.Hit(p, n, new PxRect(s.x1, s.y1, s.x2, s.y2), q, a, target, art, hoverArt, null, clip,
                                clickCue: clickCue);
            BindSelected(hit, target, art, hoverArt, null, selectedArt);
            return hit;
        }

        /// <summary>✅ 已复刻（2026-11-04 · B141-W44 · 5-07）：`m_SpriteState.m_SelectedSprite` 那一格。
        /// <para>判据 = `报告/B141_W129_ButtonFx.md` §5-07 的「节点族 → 选中图」表（原版 `bundle_menus_assets_all`
        /// 里 1276 颗 `Selectable` 中 77 颗 `m_SelectedSprite` 非空）。`MenuDraw.Hit` 的形参表**不含**
        /// `selectedArt`（它在本包白名单外），所以这里在 `MenuDraw.Hit` 建完 `WindowButton` 之后
        /// **按同一组常态/悬停/按下图再 `Bind` 一次**，只把第五个实参补上 —— 前四个逐位不变
        /// （`Bind` 是幂等的：重读同一张纹理、同一个长宽比、`tintOnHover` 仍是 false）。</para>
        /// <para>`selectedArt == null` ⇒ 一个像素都不动（= 原版那 1199 颗 `m_SelectedSprite = null`）。</para></summary>
        static void BindSelected(Transform hit, ImageQuad target, string art, string hoverArt, string pressedArt,
                                 string selectedArt)
        {
            if (hit == null || target == null || string.IsNullOrEmpty(selectedArt)) return;
            var wb = hit.GetComponent<WindowButton>();
            if (wb != null) wb.Bind(target, art, hoverArt, pressedArt, selectedArt);
        }
        /// <summary>左对齐到**原版（未缩放）矩形**的左边缘 —— 内部过 `Screen()`。</summary>
        static void AlignLeft(Label lb, PxRect r)
        {
            var s = Screen(r.x1, r.y1, r.x2, r.y2);
            MenuDraw.AlignLeft(lb, new PxRect(s.x1, s.y1, s.x2, s.y2));
        }
        /// <summary>右对齐到**原版（未缩放）矩形**的右边缘（General 页那颗 `VersionText` 原版就是 `Right/Middle`）。
        /// 与 `AlignLeft` 同一条换算（各自的唯一一处）。</summary>
        static void AlignRight(Label lb, PxRect r)
        {
            var s = Screen(r.x1, r.y1, r.x2, r.y2);
            MenuDraw.AlignRight(lb, new PxRect(s.x1, s.y1, s.x2, s.y2));
        }
        void Solid(Transform p, string n, float cx, float cy, float w, float h, Color c, int q)
        {
            var s = Screen(cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f);
            MenuDraw.Rect(p, CardArt.Solid(), new PxRect(s.x1, s.y1, s.x2, s.y2), n, q, c);
        }
        /// <summary>页标题（原版 `Tab Title`：fs 55 · `Left/Capline`）。
        /// 🆕 **2026-10-18（第四会话 · 换语言刷新链）**：**返回那颗 `Label`** —— 联机页那条标题是
        /// `Build()` 里只画一次、而文案跟语言走的（`Settings/Online/Title`）⇒ 调用方要拿它登记进
        /// `_onLabels`。
        /// <para>🆕 **2026-10-18（波 1b · A1062）就地订正**：这里原来写着「另外两页（`Graphics` / `Audio`）
        /// 传的是**写死的英文**、那张表里也没有对应键 ⇒ 它们不登记（保持现状）」—— **该说法已过期**：
        /// `Settings/Graphics/Title` 与 `Settings/Media/Title` **本来就在表里**（页签与页标题**同一条键**，
        /// 见 `Loc.cs` 那两条的注释）⇒ 那两页现在也走词条、也登记。**三页标题一律登记。**</para>
        ///
        /// <para>🆕 **2026-10-19（`A1181`）**：页标题的**自适应**接上了（原版四页的 `Tab Title` 全开
        /// `m_enableAutoSizing`，逐颗现读 `bundle_menus_assets_all`）：
        /// · `min` / `max` / `base` 三格**逐页实读**：General / Media / Graphics / Support 都是
        ///   **`4 / 55 / 55`**，**`Account` 是 `10 / 55 / 55`**（⇒ 下限**必须逐页给**，⛔ 别一刀切）；
        /// · `折行 = 1` ⇒ 折行宽 = 本格框宽（`TitleR - TitleL`，= 原版那颗的 `m_SizeDelta.x`）。
        /// ⚠️ 我们自加的 `Online` 页**原版没有** ⇒ 那一格照同族页标题取值（**这是我们的选择**、不冒充原版）。</para></summary>
        /// <param name="autoMinPx">= 原版那一页 `Tab Title` 的 `m_fontSizeMin`（设计 px；General/Media/Graphics = 4、
        /// Account = 10）。`<= 0` ⇒ 不接自适应（旧路）。</param>
        Label PageTitle(Transform page, string title, float autoMinPx)
        {
            var lb = Text(page, "Tab Title", title, TitleL, TitleR, TitleT, TitleB, PageTitleFontPx, Color.white, QText,
                          null, TitleR - TitleL, autoMinPx, PageTitleFontPx, PageTitleFontPx, 62f, 10f);   // B106_W15：小屏档 62/10（§3·11 各页页标题）
            if (lb != null)
            {
                AlignLeft(lb, new PxRect(TitleL, TitleT, TitleR, TitleB));
                // 🔴 **2026-11-04（`B141-W13` · B138 §4 `4-10`）**：四页（Media/Graphics/Account/Support）
                //   的 `Tab Title` 原版 `m_VerticalAlignment = **8192 (Capline)**`（prefab 逐颗实读）
                //   ⇒ 与本窗 General 那一条**同一条规则**（那一页是内联建的，两处都必须设）。
                //   ✅ 已复刻（2026-11-04 · B141 · 判据 `B141_W129_对账_UI动画.md` §4 `4-10` + prefab `m_VerticalAlignment = 8192`）
                MenuDraw.SetVAlign(lb, Label.VAlign.Capline, new PxRect(TitleL, TitleT, TitleR, TitleB));
            }
            return lb;
        }

        Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t == null && !MissingArt.Contains(name)) { MissingArt.Add(name); Debug.LogWarning($"[Settings] 图缺了：`{name}`"); }
            return t;
        }
    }

    /// <summary>
    /// 「Auto Zoom」那一格 —— 原版 `GameStaticData.useCombatAutoZoom`(+0x125) + `autoCombatChosenManually`(+0x12f) 的等价物。
    /// <para>判据 = `GraphicsTab__AutoZoomClick.c`（**同时**写那两个字段，与 `SmallScreenToggleClick` 同一形状：
    /// 一个存值、一个置「玩家手动动过」）+ `BattleSettingsWindow__OnAutoZoomChanged.c`（同一个值，战斗内那颗开关也写它）。</para>
    /// <para>✅ **消费者 = `Battle/CombatAutoZoom.cs`**（2026-10-12 A175 补上；在那之前这里写的是
    /// 「我们还没做那个组件 ⇒ 值照原版存下来，但目前不产生任何效果」）。它**当场读**这个值
    /// （原版 `SetZoomLevel` 读的就是这个静态字段，不是开窗时缓存）⇒ 关着 = 不缩放、开着 = 按原版
    /// `unitsZoomCurve` 缩放战场相机取景。⛔ 别在别处再存一份。</para>
    /// <para>🔴 **两处如实标注（我们挑的，不冒充原版）**：
    /// ① **持久化** = `PlayerPrefs`（原版存的是**玩家存档**，服务器那一侧；我们没有存档系统）—— 同 `SmallScreenUI`；
    /// ② **出厂默认 = `false`**：`GameStaticData__.cctor` 里**没有**写 `+0x125` / `+0x12f` ⇒ 两者都是零初始化
    /// （对照：同一段 cctor 明写了 `+0x11c = 0`(smallScreenUI) · `+0x127 = 1`(vsync) · `+0x128 = 2`(FPSLimit) ·
    /// `+0x120 = 3`(画质档)）⇒ 我们的默认值 `0` 与原版一致。
    /// ③ **`ChosenManually` 不落盘**：原版从存档读回来，我们只做「点过就置 1」这一半
    /// （**没查清**原版还有谁读它 —— 全反编译只有写入点；同 `SmallScreenUI.ChosenManually` 那条）。</para>
    /// <para>⚠️ **名字**：类名与字段名用原版的真名（`useCombatAutoZoom` / `autoCombatChosenManually`）——
    /// 2026-10-12 订正：本类原来把字段名写成 `autoZoom`，**那名字在原版 `GameStaticData` 里不存在**
    /// （该类 341 个字段逐条核过），只是被 `AutoZoomClick` 写的那一格叫 `useCombatAutoZoom`。</para></summary>
    public static class AutoZoom
    {
        /// <summary>我们的持久化 key（原版走玩家存档 —— 见类注释 ①）。</summary>
        public const string PrefKey = "AutoZoom";

        /// <summary>🔴 **自检注入点**：true ⇒ <see cref="Set"/> 只改内存、**不写 `PlayerPrefs`**
        /// （本工程规矩：自检不许动玩家的真设置 —— 同 `SmallScreenUI.PersistOverride`）。</summary>
        public static bool PersistOverride;

        static bool _enabled;
        static bool _loaded;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _enabled = PlayerPrefs.GetInt(PrefKey, 0) != 0;   // 没设过 ⇒ 0 = 原版 cctor 的出厂值
            // 🆕 2026-12-26（会话447）：原版 `GraphicsTab.AutoZoomClick` 写的是 `GameStaticData.useCombatAutoZoom`，
            //   本仓真源在 `AutoZoom._enabled`，`GameStaticData.useCombatAutoZoom` 是给原版同字段名留的**活镜像**。
            //   旧码只改 `_enabled`，镜像停在出厂 false（`AccountSettingsStateProbe` 读到的就是它）⇒ 这里同步。
            GameStaticData.useCombatAutoZoom = _enabled;
        }

        /// <summary>= 原版 `GameStaticData.useCombatAutoZoom`(+0x125)。</summary>
        public static bool Enabled { get { Load(); return _enabled; } }

        /// <summary>= 原版 `GameStaticData.autoCombatChosenManually`(+0x12f)（由 <see cref="Set"/> 置 1）。
        /// ⚠️ 我们**不落盘**这一半（原版从存档读；见类注释 ③）。</summary>
        public static bool ChosenManually { get; private set; }

        /// <summary>= 原版 `GraphicsTab.AutoZoomClick(bool)`：**同时**写那两个字段（逐句实读）。</summary>
        public static void Set(bool on)
        {
            Load();
            _enabled = on;
            GameStaticData.useCombatAutoZoom = on;   // 镜像（原版写的就是这一格；消费者 CombatAutoZoom 读 `AutoZoom.Enabled`）
            ChosenManually = true;
            if (PersistOverride) return;
            PlayerPrefs.SetInt(PrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>自检用：把内存态放回**出厂值**（`Enabled=false` / `ChosenManually=false`）。
        /// ⛔ **不动 `PlayerPrefs`**（自检跑完玩家真设置照旧）。</summary>
        public static void ResetForTest()
        {
            _loaded = true;
            _enabled = false;
            ChosenManually = false;
            GameStaticData.useCombatAutoZoom = false;
        }

        /// <summary>🆕 自检用：**按给定值**放回内存态（`ResetForTest` 只能放回出厂值，收尾还原不了玩家原值）。
        /// ⛔ 同样**不动 `PlayerPrefs`** —— 收尾要不要写盘由调用方把 <see cref="PersistOverride"/> 放回去之后
        /// 自己决定。**为什么需要它**：`BattleScene.Run` 那一整套自检里，凡是量取景/相机的断言
        /// 都要求这一格是**确定**的（关着），而玩家真设置可能是开着的 ⇒ 自检开头压成 `false`、
        /// 收尾用本方法放回原值（不许把玩家的设置改掉）。</summary>
        public static void RestoreForTest(bool enabled, bool chosenManually)
        {
            _loaded = true;
            _enabled = enabled;
            ChosenManually = chosenManually;
            GameStaticData.useCombatAutoZoom = enabled;
        }
    }

    /// <summary>
    /// 「Use super sampling」那一格 —— 原版 `GameStaticData.superSampling`(+0x124)；
    /// **真实现 = URP `renderScale` 在 1.0 ↔ 2.0 之间切**（⛔ **不是** MSAA）。
    ///
    /// <para>判据（2026-10-10 A176 逐句实读 `d:/2/tools/decomp_full/`）：
    ///  · 点击 = `GraphicsTab__SuperSamplingToggleClick.c:13-22`：**只**写 `+0x124` 与存盘脏位 `+0xc0`；
    ///  · 真正生效 = `QualitySettingsManager.QualityDefinition__ChangeResolution.c:37-55`
    ///    （全库**唯一两个** `set_renderScale` 调用点之一，另一个是零调用者的
    ///    `…__ApplyResolutionScale.c` —— ⚠️ **那条「死代码」是推断、未坐实**，别当成事实引用）：
    ///      `fVar4 = 1.0`；`if (!isMobilePlatform &amp;&amp; 该档 allowSuperSampling(+0x2d) &amp;&amp; 开关(+0x124)) fVar4 = 2.0`；
    ///      然后 `UniversalRenderPipelineAsset.set_renderScale(fVar4)`；
    ///  · 两个常量 = **1.0 / 2.0**（`.rdata` `0x1834b2bb8` / `0x1834b2bbc`，`工具/read_literal.py` 读出来）；
    ///  · 它的调用点 = `…__SceneChanged.c:6`（挂在 `EverguildSceneManager.SceneTransitionEnded` 上，
    ///    `QualitySettingsManager__Initialize.c:27`）· `…__ApplyGraphicsQuality.c:66`
    ///    （← `SettingsMenu__Close.c:21` 的脏位支 + `__Initialize.c:18` 的启动那一跳）。
    ///  · 落点 = `Assets/Settings/PC_RPAsset.asset`（`m_RenderScale: 1`）；URP 允许区间 **[0.1, 3.0]**
    ///    ⇒ 2.0 合法，且 URP **原生**把 `renderScale > 1` 当 `ImageScalingMode.Downscaling` = 真超采样。
    ///    ⛔ `m_MSAA` 是**另一个旋钮**，原版的超采样**不动它**（我们那个 .asset 里它是 1 —— 保持原样）。</para>
    ///
    /// <para>🔴 **2026-10-29（W2）就地订正（铁律 5）**：原来这里写「调度台 2026-10-10 裁的**案 (a)**：
    /// `PC` 档 ≡ 原版「非移动」那档，超采样那一行挂在 `PC` 档」—— **已作废**：画质档现已照原版落成
    /// `GameStaticData.graphicsQuality` 的五个枚举值（`Shell/SettingsWindow.cs` 的画质下拉 +
    /// `Core/MaterialChangerByQuality`），⇒ 两层门**直接按原版**算：`!Application.isMobilePlatform`
    /// ∧ `graphicsQuality == Ultra`（`allowSuperSampling` 五档 = 0/0/0/0/1，判据 → `B94_R-G_画质档位映射.md` §三.2）。
    /// ⚠️ 因此 `QualitySettings` 那 2 档**完全不参与**这一层门了（我们也不再调 `SetQualityLevel`，见 §五①）。</para>
    ///
    /// <para>🔴 **落地时我们挑的那几处（不冒充原版）**：
    /// ① **持久化 = `PlayerPrefs`**（原版存玩家存档 / 服务器那一侧；我们没有存档系统）—— 同 `AutoZoom`；
    /// ② **出厂默认 = 关**（`GameStaticData__.cctor` **没有**写 `+0x124` ⇒ 零初始化；对照同一段 cctor 明写了
    ///    `+0x11c = 0` / `+0x127 = 1` / `+0x128 = 2` / `+0x120 = 3`）；
    /// ③ **原版那个「场景切换」时机我们没有对应物** —— 全仓没有「场景切换结束」事件
    ///    （原版是 `EverguildSceneManager.SceneTransitionEnded`；我们的 `LoadScene` 散在 4 处业务代码里）
    ///    ⇒ **用最近的等价物**：`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`（= **启动那一次**，
    ///    正对原版 `QualitySettingsManager.Initialize` 那一跳）+ **关窗**（`SettingsWindow.Close`）+
    ///    **应用画质**（`SettingsWindow.ApplyGraphicsQualityOnClose`，原 `ApplyQuality(int)` 已删 —— 见那个方法的 doc）。
    ///    **这是我们挑的等价时机，原版是 `SceneChanged()`。**
    /// ④ **写值前比一下现值**（现值 == 目标就不写）—— 原版**无条件写**；这是我们的守卫，专为避免
    ///    「在编辑器里把一个**真实存在的工程资产**标脏」（`PC_RPAsset` 是仓库里的文件）。
    ///    ⚠️ 改完仍会调用 `EditorUtility.ClearDirty` 兜一道（见 `Apply` 里那段 `#if UNITY_EDITOR`）。</para>
    /// </summary>
    public static class SuperSampling
    {
        /// <summary>我们的持久化 key（原版走玩家存档 —— 见类注释 ①）。</summary>
        public const string PrefKey = "SuperSampling";

        /// <summary>**原版字面量**：常态 `1.0`、开超采样 `2.0`（`.rdata` 读出来的那两个常量）。
        /// ⛔ 别从被测实现里读它们当期望值（自检那边写的是**这两个数本身**）。</summary>
        public const float RenderScaleOff = 1f, RenderScaleOn = 2f;

        /// <summary>🔴 **自检注入点**：true ⇒ <see cref="Set"/> 只改内存、**不写 `PlayerPrefs`**
        /// （本工程规矩：自检不许动玩家的真设置 —— 同 `SmallScreenUI.PersistOverride`）。</summary>
        public static bool PersistOverride;

        static bool _enabled, _loaded, _dirty;
        // 🆕 会话450（BUG-2）：原版 `LoadPlayerData` 里超采样与画质档同受 `graphicsQualityChosenManually` 闸管：
        //   手动选过图形档（本仓 = PlayerPrefs 有过 `GraphicsQuality` 或 `SuperSampling` 键 / 本次会话点过这颗开关）
        //   ⇒ 用存档里的 `useSuperSampling`；从未动过 ⇒ 走默认支（本仓出厂 false）。旧码没有这一位、
        //   `LocalPlayerData.Collect` 又只看 Prefs 有无 `GraphicsQuality` ⇒ 只点超采样时手动证据丢失。
        static bool _chosenManually;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _enabled = PlayerPrefs.GetInt(PrefKey, 0) != 0;   // 没设过 ⇒ 0 = 原版 cctor 的出厂值
            _chosenManually = PlayerPrefs.HasKey(PrefKey);     // Prefs 里有这个键 = 玩家手动动过（原版 +0x12c 的投影）
            GameStaticData.useSuperSampling = _enabled;        // 🆕 会话447：原版 +0x124 的活镜像（见 `Set`）
        }

        /// <summary>当前画质档（= 原版 `GameStaticData.graphicsQuality`(+0x120)，我们画质下拉写的就是这一格）。</summary>
        public static int CurrentQualityLevel { get { return (int)GameStaticData.graphicsQuality; } }

        /// <summary>三层门里的**前两层**：原版 = `!Application.isMobilePlatform ∧ 该档 allowSuperSampling(+0x2d)`，
        /// 而 `allowSuperSampling` 五档 = **0/0/0/0/1**（只有 `Ultra` 为真；判据 = `B94_R-G_画质档位映射.md` §三.2 那张表）。
        /// <para>= 那一行**该不该显示**（原版 `ConfigureSuperSamplingVisibility` **只问这两层**，不看开关值本身）。</para>
        /// <para>🔴 **2026-10-29（W2）**：这一格原来读 `QualitySettings.GetQualityLevel() == PC(1)`
        /// （调度台 2026-10-10 裁的「案 (a)：`PC` 档 ≡ 原版非移动那档」）—— 那是**当时的等价物**；
        /// 现在画质档已照原版落成 `GameStaticData.graphicsQuality` 五个枚举值 ⇒ 门**直接读原版同一个字段**，
        /// 不再需要等价物 ⇒ **案 (a) 作废**（`PcQualityIndex` 与 `QualityLevelGetter` 一并删除）。</para></summary>
        public static bool AllowedByQuality
        {
            get
            {
                return !Application.isMobilePlatform
                    && GameStaticData.graphicsQuality == GameStaticData.EverguildQualitySetting.Ultra;
            }
        }

        /// <summary>那一行现在该不该在画面上（= 原版 `GraphicsTab__ConfigureSuperSamplingVisibility.c:29`
        /// 那句 `SetActive(...)` 的实参）。</summary>
        public static bool RowVisible { get { return AllowedByQuality; } }

        /// <summary>= 原版 `GameStaticData.superSampling`(+0x124)。</summary>
        public static bool Enabled { get { Load(); return _enabled; } }

        /// <summary>玩家手动动过图形设置没有（原版 `graphicsQualityChosenManually` 闸在本仓的超采样侧投影；见 `_chosenManually`）。</summary>
        public static bool ChosenManually { get { Load(); return _chosenManually; } }

        /// <summary>= 原版那个存盘脏位（`+0xc0`）：点击置 1、应用之后清 0（`SettingsMenu__Close.c:22`）。
        /// ⚠️ 原版**换画质档**也置同一个位（`GraphicsQualityDropdownChange.c:45`）。</summary>
        public static bool Dirty { get { return _dirty; } }

        /// <summary>= 原版 `GraphicsTab.SuperSamplingToggleClick(bool)`：**只写 flag + 置脏**
        /// （逐句实读；⛔ 不当场改分辨率）。</summary>
        public static void Set(bool on)
        {
            Load();
            _enabled = on;
            _chosenManually = true;              // 会话450 BUG-2：点过这颗开关即「手动选过图形档」⇒ 落总档 graphicsQualityChosenManually=true
            GameStaticData.useSuperSampling = on;   // 镜像：原版 `SuperSamplingToggleClick` 写的就是 `GameStaticData` +0x124
            _dirty = true;                       // = 原版 +0xc0 = 1（真正应用要等 `ApplyIfDirty`）
            if (PersistOverride) return;
            PlayerPrefs.SetInt(PrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>三层门合起来算出来的目标 `renderScale`（纯函数，日志/自检都能读）。</summary>
        public static float TargetRenderScale()
        {
            return (AllowedByQuality && Enabled) ? RenderScaleOn : RenderScaleOff;
        }

        /// <summary>= 原版 `SettingsMenu.Close()` 里那一句 `if (脏位) ApplyGraphicsQuality()`。</summary>
        public static void ApplyIfDirty() { if (_dirty) Apply(); }

        /// <summary>🆕 **2026-11-04（`B141-W33b`）**：原版 `QualityDefinition.enableCardsAntiAliasing`（+0x2c）
        /// 在我们的判据表里的值 —— 五档 = **0 / 0 / 0 / 1 / 1**
        /// （`Assets/Data/Scenes/Intro.unity` 的 `qualityDefinitions` 现读：
        /// quality 0/1/2 = 0 · quality 3 = 1 · quality 4 = 1）⇒ `graphicsQuality >= High`。
        /// <para>⚠️ 与原版 `allowSuperSampling`（+0x2d，五档 0/0/0/0/1）**不是同一个字段**：
        /// 那个管 URP `renderScale`（见 <see cref="AllowedByQuality"/>），这个管 `SUPERSAMPLING_ON` 关键字
        /// （= 卡框 / 卡背的 4-tap RGSS，见 `Core/CardView.cs` 的 `CardAaScale`）。</para></summary>
        public static bool CardsAntiAliasingAllowed
        {
            get { return (int)GameStaticData.graphicsQuality >= (int)GameStaticData.EverguildQualitySetting.High; }
        }

        /// <summary>= 原版 `QualitySettingsManager__ApplyGraphicsQuality.c` 里那两句
        /// `Shader.EnableKeyword / DisableKeyword("SUPERSAMPLING_ON")`（判据 = 该画质档的 `enableCardsAntiAliasing`）。
        /// <para>原版**每次应用画质都无条件重设**（不只在脏位门内）⇒ 我们把它放在 <see cref="Apply"/> 开头，
        /// 启动那一次（`ApplyAtStartup`）与关窗那一次（`ApplyGraphicsQualityOnClose`）都会走到。</para>
        /// <para>⚠️ 这是**全局**关键字（原版也是全局）。本工程只有 `CardPresentation/CardSprite` 声明它，
        /// 而那一支只有 `_AAScale > 0` 的材质（卡框 / 卡背 = 1.25）才真的走 RGSS ⇒ 其它卡面层不受影响。</para></summary>
        public static void ApplyCardAntiAliasingKeyword()
        {
            if (CardsAntiAliasingAllowed) Shader.EnableKeyword("SUPERSAMPLING_ON");
            else Shader.DisableKeyword("SUPERSAMPLING_ON");
        }

        /// <summary>= 原版 `ChangeResolution()` 里 `set_renderScale(...)` 那一句（把三层门算出来的值写进 URP 资产）。
        /// 调用点 = 启动 / 关窗（脏位在时）/ 应用画质 —— 见类注释 ③。</summary>
        public static void Apply()
        {
            _dirty = false;

            // 🆕 **2026-11-04（`B141-W33b`）**：= 原版 `ApplyGraphicsQuality` 里的 `SUPERSAMPLING_ON` 关键字那一跳。
            //   🔴 必须放在下面两个**早退**之前 —— 原版不管 `renderScale` 写不写、URP 资产找不找得到，都会重设关键字。
            ApplyCardAntiAliasingKeyword();

            // 原版 `ApplyGraphicsQuality.c:73-78`：应用到一个**不允许**超采样的档 ⇒ 把玩家那颗开关**强制清 0**
            // （不是「留着等下次」—— 原版就是不让你在允许之外留住这个值）。出声，不静默。
            if (!AllowedByQuality && Enabled)
            {
                _enabled = false;
                GameStaticData.useSuperSampling = false;   // 镜像同步（原版 `ApplyGraphicsQuality.c:73-78` 清的正是 `GameStaticData` +0x124）
                if (!PersistOverride) { PlayerPrefs.SetInt(PrefKey, 0); PlayerPrefs.Save(); }
                Debug.LogWarning("[Settings] 当前画质档不允许超采样 ⇒ 已把 `Use super sampling` 关掉"
                               + "（= 原版 `ApplyGraphicsQuality.c:73-78` 那一句）。");
            }

            float want = TargetRenderScale();
            var rp = CurrentUrpAsset();
            if (rp == null)
            {
                Debug.LogWarning("[Settings] 找不到 URP 资产（`GraphicsSettings.currentRenderPipeline` 不是 "
                               + "`UniversalRenderPipelineAsset`）⇒ 超采样写不进去（不静默）。");
                return;
            }
            // 我们的守卫（原版无条件写）：现值一样就别碰 —— 免得把一个真实工程资产标脏
            if (Mathf.Abs(rp.renderScale - want) < 1e-4f) return;
            rp.renderScale = want;
#if UNITY_EDITOR
            // 只在编辑器里有意义：上一步会把 `Assets/Settings/PC_RPAsset.asset` 标成脏（它就是那个对象），
            // 万一编辑器退出时落盘，仓库里就会多出一条 `m_RenderScale: 2` —— 而这条设置**不该**靠改文件生效。
            // ⇒ 内存值留着（画面立刻生效），脏位清掉（文件永远保持仓库里那份）。
            UnityEditor.EditorUtility.ClearDirty(rp);
#endif
            Debug.Log($"[Settings] 超采样 → URP `renderScale` = **{want}**（原版字面量 1.0/2.0；"
                    + $"资产 = `{rp.name}`，原版那是 `ChangeResolution()` = `set_renderScale(...)`）。");
        }

        /// <summary>原版写的是「**当前画质档自己那份** URP 资产」（`QualityDefinition` 的 `+0x18`）——
        /// 我们的等价物 = `GraphicsSettings.currentRenderPipeline`（它是**当前生效**的那一份，URP 也按它渲染；
        /// `GraphicsSettings.m_CustomRenderPipeline` 与 `PC` 档的 `customRenderPipeline` 都指同一个 guid）。</summary>
        static UniversalRenderPipelineAsset CurrentUrpAsset()
        {
            return GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        }

        /// <summary>🆕 **A176**：= 原版 `QualitySettingsManager.Initialize` → `ApplyGraphicsQuality()`
        /// 那一跳（**启动时一次**）—— 我们**挑的等价时机**：原版的场景切换事件本地没有对应物（见类注释 ③）。
        /// <para>为什么必须有它：我们的值存在 `PlayerPrefs` 里，而这个写入**是内存里的**（build 里改不到文件）
        /// ⇒ 不在这儿补一次，重开游戏后 `renderScale` 会退回资产里的 1.0 —— 那就成了「开关看着开着、其实没生效」
        /// 的**静默失败**（本工程红线）。</para></summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAtStartup() { Apply(); }

        /// <summary>🆕 会话450（BUG-2）：从总档 `LocalPlayerData.useSuperSampling` 还原真源（= 原版 `LoadPlayerData` 读 `+0x78 → GameStaticData +0x124`）。
        /// <para>旧码：`LocalPlayerDataStore.Apply` 只灌了 `GameStaticData.useSuperSampling` 镜像，真源 `_enabled` 仍只认
        /// `PlayerPrefs["SuperSampling"]` / 出厂 0 ⇒ 新进程（隔离档 / Prefs 丢失）里 `ResyncAfterDefaults`、`ApplySavedSettingsAtStartup`
        /// 读回 false，复选框空、URP `renderScale` 回 1；连 `Apply` 末句那次「补 deviceId」重写都会把落盘的 true 冲成 false。
        /// 这里把 `_loaded/_enabled/GameStaticData` 一次写齐、清掉启动时的脏位（磁盘已是真值），并同步 Pref 让运行期单源一致。
        /// ⛔ 不是新持久语义：字段 = 原版 `LocalPlayerData.useSuperSampling`；`PersistOverride` 时只改内存不写 Prefs。</para></summary>
        public static void RestoreFromSaved(bool on)
        {
            _loaded = true;
            _enabled = on;
            _chosenManually = true;
            _dirty = false;
            GameStaticData.useSuperSampling = on;
            if (PersistOverride) return;
            PlayerPrefs.SetInt(PrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>自检用：把内存态放回**出厂值**（`Enabled=false`、脏位清 0、未被手动改过）。
        /// ⛔ **不动 `PlayerPrefs`**（自检跑完玩家真设置照旧）—— 同 `AutoZoom.ResetForTest`。</summary>
        public static void ResetForTest()
        {
            _loaded = true;
            _enabled = false;
            _chosenManually = false;
            _dirty = false;
            GameStaticData.useSuperSampling = false;
        }

        /// <summary>自检用：按给定值放回内存态（值 + 脏位 + 手动标记；⛔ 不动 `PlayerPrefs`），供断言收尾还原。</summary>
        public static void RestoreForTest(bool enabled, bool dirty, bool chosenManually)
        {
            _loaded = true;
            _enabled = enabled;
            _chosenManually = chosenManually;
            _dirty = dirty;
            GameStaticData.useSuperSampling = enabled;
        }
    }

    /// <summary>
    /// 设置窗里的一个**输入框**（原版是 `TMP_InputField`；我们这套没有 uGUI 事件）。
    /// 🔴 **键盘那一层不自己写** —— 走外壳**唯一**那份文本焦点：`PointerLayer.BeginText/TypeChar/EndText`
    ///    （`Shell/PointerLayer.cs`，注释里写明「这份是给外壳/菜单用的」）。两处各写一份 = 迟早不一致。
    /// <para>🔴 **A171（2026-10-07）**：本类**不走 `SettingsWindow.Text` 那个漏斗**（它自己建一棵小树：
    /// 底板 + 一行字 + 命中区）⇒ 本窗那层 `RootScale`（0.9）**要在这里自己过**，见 `InputFontPx`。
    /// ⛔ 新加的文字/尺寸**别写裸设计值**。
    /// 🔴 **A208（2026-10-10）**：**矩形也一样** —— `Create` 收的是**设计 px**，进门先过
    /// `SettingsWindow.Screen()`（原来没过 ⇒ 框比字大 11%、与同页标签错位，见 `Create` 的注释）。</para>
    /// </summary>
    /// <summary>🆕 **2026-10-19（A1175）账号页 / 登录弹窗那四颗输入框** —— **照原版那棵树搭**。
    /// <para>原版形状（逐颗实读）= `InputEmail` 节点**自己带** `Image`〔`40K_dropdown_bg` ·
    /// **`m_Type = 1`(Sliced)** · `m_Color` 那抹绿 · `m_PixelsPerUnitMultiplier` 1.0 / 1.2 ·
    /// `m_RaycastTarget = 1`〕+ 子件 `Text Area`（挂 `RectMask2D`）里再套 `Placeholder` / `Text` 两颗 TMP；
    /// `TMP_InputField` + `EverguildInputField` 都挂在`InputEmail` 那一颗上。</para>
    /// <para>🔴 **为什么不复用本窗现成的 `MenuInputField`**：① 它把底板画成**拉伸**（`MenuDraw.Rect`，
    /// 没有 `m_Type = 1`）② 它**不收 tint**（原版那抹绿在 `Image.m_Color` 上）—— 两点都不对。
    /// 而它服务的是**联机页**（我们自加的那一页）⇒ ⛔ 不动它（那一页的断言盯着它）。
    /// **文本编辑仍走同一个入口** `PointerLayer.BeginText`（`MenuInputField.Focus` 用的就是它）——
    /// 本工程只有这一条路，⛔ 不另发明。</para>
    /// <para>⚠️ **与 `MenuInputField` 的一处有意差异**：内层节点名是 `Text Area` / `Placeholder` / `Text`
    /// （= **原版 GO 名**，照抄），而 `MenuInputField` 的内层叫 `bg` / `Text` / `Hit`。</para></summary>
    public class AcInput
    {
        /// <summary>框里那行字的字号（**画布 px**）—— 原版输入框那两颗 TMP 的 `m_fontSize` 在导出 JSON 里
        /// **没有这个键**（`w4probe` 逐颗实读：`Placeholder` / `Text` 只有 `m_text`）⇒ 取本窗既有的那个口径：
        /// `MenuInputField.InputFontPx` = 原版 **40** × 根上那层 0.9 = **36**（⛔ 不新造一个数）。</summary>
        const float FontPx = 40f * SettingsWindow.RootScale;

        public string Text { get; private set; }
        public Transform Root { get; private set; }
        /// <summary>框里那颗 `Text`（自检要文字时用；空 = 没建出来）。</summary>
        public Label ValueLabel { get { return _value; } }
        public bool Focused { get { return PointerLayer.Instance != null && PointerLayer.Instance.TextEditing && _mine; } }

        Label _value, _placeholderLb;
        string _placeholder;
        bool _mine;
        // 🆕 会话450（BUG-5）：`Text Area` 的矩形（画布 px；左右各内缩 `AcAreaInset`）与当前横向滚动量（世界单位，>0 = 文字整体左移露出尾部）。
        //   旧码只在 Create 里 `AlignLeft` 一次（那一刻文本是空串 ⇒ 只记下待办）；之后每次 `SetText` 都会让 `Label.RefreshBounds`
        //   按**上一次的宽度**把整块重新居中到旧锚点 ⇒ 每多打一个字就多向左溢出一半，左半被 RectMask2D 裁掉，只剩尾部（st019/20/21）。
        PxRect _area;
        float _scrollWorld;
        const float ValuePadX = 0f;   // 预留：原版 `Text Area` 自身无额外左右 margin（内缩已在 `_area` 里）
        /// <summary>🆕 **B106_W15（2026-10-31）**：= 原版 `TMP_InputField`（`Selectable`）的 `interactable`。
        /// 判据 = `AccountTab__Refresh.c` 登录态那一支：`set_interactable(emailInput, 0)` /
        /// `set_interactable(passwordInput, 0)`（`+0x70` / `+0x78` 两颗）。
        /// <para>⚠️ 我们只落**「点不进去 / 编不了」**这一半（与 `WindowButton.Interactable` 同一口径）；
        /// 原版那颗 `Selectable` 的 `ColorBlock.disabledColor` 视觉那一半本工程**没有对应物**
        /// （`AcInput` 不走 uGUI `Selectable`）⇒ **如实登记：禁用时外观不变**。⛔ 别自造一个灰。</para></summary>
        bool _interactable = true;
        /// <summary>🆕 **B106_W15（2026-10-31）**：= 原版 `TMP_InputField.onValueChanged`
        /// （`BasicLoginWithEmailWindow` 用它跑长度闸：`EmailInputChanged` / `PasswordInputChanged`）。
        /// <para>⚠️ 由 <see cref="Refresh"/> 末尾统一触发（= 所有改文本的路径都会经过那里）⇒ 处理器**不许**再回头看
        /// `SetText`/`Refresh`（会绕回来）。</para></summary>
        public Action OnChanged;

        /// <summary>建一个（`r` / `placeholderInset` 都是**设计 px** —— 与同页其余包装函数同一个坐标系，
        /// 那层 `RootScale` 由**本类自己**烘进去，同 `MenuInputField.Create` 的 A208 那条）。
        /// <para>`ppuMul` = 原版那颗 `Image.m_PixelsPerUnitMultiplier`（账号页两颗 1.0、弹窗两颗 1.2）——
        /// uGUI 按 `m_Border ÷ ppuMul` 画角块 ⇒ `borderOutPx` 传 `border × (1/ppuMul)`。</para>
        /// <para>`qBg / qText / qHit` 三档**必须由调用方给**：弹窗那两颗要活在自己那一族队列里
        /// （`QLwContent` / `QLwText` / `QLwHit`），否则会被弹窗底图盖住、或被吸收层抢走命中。</para></summary>
        public static AcInput Create(Transform parent, string name, PxRect r, float ppuMul, string placeholder,
                                     int qBg, int qText, int qHit)
        {
            var f = new AcInput();
            f.Text = "";
            f._placeholder = placeholder ?? "";
            var s = SettingsWindow.Screen(r.x1, r.y1, r.x2, r.y2);   // 设计 px → 画布 px（本窗唯一那一处换算）

            f.Root = MenuDraw.Node(parent, name, s);
            // 底板：`40K_dropdown_bg` · **Sliced** · 绿
            var tex = CardArt.MenuUi(SettingsWindow.AcInArt);
            if (tex == null)
                Debug.LogWarning($"[Settings] 账号页输入框的底板图 `{SettingsWindow.AcInArt}` 取不到 ⇒ 只有命中区、没有底板（不静默）");
            else
            {
                float k = (ppuMul > 0f) ? 1f / ppuMul : 1f;
                var b = SettingsWindow.AcInBorder;
                MenuDraw.Nine(f.Root, tex, s, b, SettingsWindow.AcInTexW, SettingsWindow.AcInTexH, qBg,
                              SettingsWindow.AcInTint, true, "bg",
                              new Vector4(b.x * k, b.y * k, b.z * k, b.w * k));
            }
            // `Text Area`（原版挂 `RectMask2D`）：左右各内缩 20 设计 px、上下居中、高 31 —— 里面两颗 TMP
            float inset = SettingsWindow.AcAreaInset * SettingsWindow.RootScale;
            float cy = (s.y1 + s.y2) * 0.5f;
            var area = new PxRect(s.x1 + inset, cy - SettingsWindow.AcAreaH * 0.5f * SettingsWindow.RootScale,
                                  s.x2 - inset, cy + SettingsWindow.AcAreaH * 0.5f * SettingsWindow.RootScale);
            f._area = area;   // 🆕 会话450（BUG-5）：每次 Refresh 按这块矩形重新左对齐 / 溢出时左滚
            // ✅ 已复刻（2026-11-04 · B141_W68 · 判据 `判据/B141_W129_对账_UI动画.md` W11/4-23 ＋ `GenericPromptWindow.prefab:1337`）：
            //   原版这颗 `Text Area` 上挂 `RectMask2D`（`m_Padding = (−8,−5,−8,−5)` 负=外扩 · `m_Softness = (0,0)`）。
            //   改前它只是 `MenuDraw.Node`（裸节点，两颗字各自吃 `clip: area` = **没按 pad 外扩** ⇒ 比原版内缩 8/5 px）。
            //   ⇒ 节点改走 `ViewportClip.Hang`（= 原版那颗 `RectMask2D` 的等价物），两颗字的 `clip` 传 `null`（由父链解析）。
            //   ⛔ 别退回 `MenuDraw.Node`、也别把 `clip: area` 加回来（形参非空 ⇒ `Resolve` 第 1 支 ⇒ 节点白挂，静默）。
            var areaN = ViewportClip.Hang(f.Root, "Text Area", area, TextInputField.AreaPad, TextInputField.AreaSoftness).transform;
            // 原版那两颗 TMP：`Placeholder` 画占位（空框时）、`Text` 画真值 —— **裁切**由上面的 `Text Area` 掩码给
            f._placeholderLb = MenuDraw.Text(areaN, area, f._placeholder, new Color(1f, 1f, 1f, 0.45f),
                                             "Placeholder", FontPx, qText, face: TmpFont.Face.LatinCardBody); if (f._placeholderLb != null) f._placeholderLb.SetFontStyle(TMPro.FontStyles.Italic);   // ✅ 已复刻（2026-11-04 · B142-E5 · 判据 = `Main Menu Settings Window.prefab` 4 颗 `Placeholder ▸ m_fontStyle = 2`（Italic）：`Account Form` 的 InputEmail/InputPassword + `Login Window` 的 InputEmail/InputPassword —— 本类 `Create` 只被这 4 处调用）
            f._value = MenuDraw.Text(areaN, area, "", Color.white, "Text", FontPx, qText, face: TmpFont.Face.LatinCardBody);
            MenuDraw.AlignLeft(f._value, area);
            if (f._placeholderLb != null) MenuDraw.AlignLeft(f._placeholderLb, area);
            MenuDraw.Hit(f.Root, "Hit", s, qHit, () => f.Focus());
            f.Refresh();
            return f;
        }

        /// <summary>把两颗 TMP 摆对（**原版那两颗的分工**：空框画 `Placeholder`、有字画 `Text`）。
        /// ⚠️ 焦点态在真值后面加一个 `_`（本窗既有形状 —— `MenuInputField.Refresh` 同此）。
        /// ⛔ **不许两颗同时画同一串字**（那会画两遍、看着比别处粗一圈）：空框时 `Text` 必须为空。</summary>
        void Refresh()
        {
            bool empty = string.IsNullOrEmpty(Text);
            bool showPh = empty && !Focused;
            if (_placeholderLb != null)
            {
                _placeholderLb.gameObject.SetActive(showPh);
                if (showPh) _placeholderLb.SetText(_placeholder);
            }
            if (_value != null)
            {
                _value.SetText(Focused ? (Text + "_") : Text);
                _value.SetColor(empty ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
                LayoutValue();   // 🆕 会话450（BUG-5）：每次改字后重新定位（左起可见；聚焦且超框宽才左滚露出光标所在尾部）
            }
            if (OnChanged != null) OnChanged();   // B106_W15：= 原版 `onValueChanged`（长度闸用它）
        }

        /// <summary>🆕 会话450（BUG-5）：把 `Text` 那颗 TMP 重新贴到 `Text Area` 左沿；只有**聚焦中**且实宽超过文本区宽时
        /// 才把整块左移 `(实宽 − 区宽)`，让右端（含光标 `_`）停在区右沿 —— 等价 TMP_InputField 的「caret 入视口」横向滚动。
        /// 未聚焦时一律从首字符起显示（溢出的尾部被 `Text Area` 的 `RectMask2D` 等效件裁掉）。
        /// ⚠️ 不能只在 Create 调一次 `AlignLeft`：`Label.SetText → RefreshBounds` 以节点旧锚点居中，字一变宽就会左右各溢出一半。</summary>
        void LayoutValue()
        {
            if (_value == null) return;
            string shown = Focused ? (Text + "_") : Text;
            if (string.IsNullOrEmpty(shown)) { _scrollWorld = 0f; return; }   // 空串量不出宽：保持原位，占位由 Placeholder 画
            float w = _value.WorldW;
            if (float.IsNaN(w) || float.IsInfinity(w) || w <= 0f || w > 100f) { _scrollWorld = 0f; return; }
            float visibleW = Mathf.Max(0f, (_area.W - 2f * ValuePadX) / LayoutSpace.PxPerWorldX);   // 与 WorldW 同域（世界单位；16:9 下 = px/108）
            float over = w - visibleW;
            _scrollWorld = (Focused && over > 0f) ? over : 0f;
            float leftWorld = LayoutSpace.FromPixel(_area.x1 + ValuePadX, 0f).x - _scrollWorld;
            _value.AlignLeftOn(leftWorld);
        }

        /// <summary>自检读口（会话450 · BUG-5）：文本框 `Text` 的墨迹左沿（画布 px，设计帧）。
        /// 由 `Label` 的实测宽 `WorldW` 与节点世界位置独立换算 —— 断言拿它比 `Text AreaLeftPx` 判「首字符可见」。</summary>
        public float ValueInkLeftPx
        {
            get
            {
                if (_value == null) return float.NaN;
                float cx = MenuDraw.PixelOfDesign(MenuDraw.PosInDesignSpace(_value.transform)).x;
                return cx - _value.WorldW * LayoutSpace.PxPerWorldX * 0.5f;
            }
        }
        /// <summary>自检读口：文本框 `Text` 的墨迹右沿（画布 px）。</summary>
        public float ValueInkRightPx
        {
            get
            {
                if (_value == null) return float.NaN;
                float cx = MenuDraw.PixelOfDesign(MenuDraw.PosInDesignSpace(_value.transform)).x;
                return cx + _value.WorldW * LayoutSpace.PxPerWorldX * 0.5f;
            }
        }
        /// <summary>自检读口：`Text Area` 左 / 右沿（画布 px）与宽。</summary>
        public float TextAreaLeftPx { get { return _area.x1; } }
        public float TextAreaRightPx { get { return _area.x2; } }
        public float TextAreaWidthPx { get { return _area.W - 2f * ValuePadX; } }
        /// <summary>自检读口：当前横向滚动量（画布 px，0 = 从首字符起；>0 = 已左滚这么多以露出尾部光标）。</summary>
        public float ScrollOffsetPx { get { return _scrollWorld * LayoutSpace.PxPerWorldX; } }

        /// <summary>点上去开始编辑（走本工程唯一的那个入口 `PointerLayer.BeginText`）。
        /// <para>🆕 B106_W15：`interactable == false` ⇒ **点不进去**（= 原版 `Selectable.OnPointerClick`
        /// 头一句 `if (!IsActive() || !IsInteractable()) return;`），出声、不静默。</para></summary>
        public void Focus()
        {
            if (!_interactable) { Debug.Log("[Settings] 账号页输入框已禁用（= 原版 `Selectable.interactable = false`）⇒ 不接收点击"); return; }
            var pl = PointerLayer.Instance;
            if (pl == null) { Debug.LogWarning("[Settings] 没有 `PointerLayer` ⇒ 输入框收不到键盘"); return; }
            _mine = true;
            pl.BeginText(Text, 64, s => { Text = s; _mine = false; Refresh(); },
                         () => { _mine = false; Refresh(); },
                         s => { Text = s; Refresh(); });
            Refresh();
            Debug.Log("[Settings] 账号页输入框获得焦点（回车确认 / ESC 取消）");
        }

        /// <summary>程序化改文本（模拟动作 / 自检 / 刷新都用它 —— **批处理里没有键盘**）。</summary>
        public void SetText(string s) { Text = s ?? ""; Refresh(); }

        /// <summary>🆕 B106_W15：= 原版那颗输入框 `Selectable.interactable` 的只读口（自检用）。</summary>
        public bool Interactable { get { return _interactable; } }

        /// <summary>🆕 B106_W15：置假 ⇒ **点不进去 / 编不了**（已聚焦的当场收掉，走 `onCancel` 那一支）。
        /// 判据 = `AccountTab__Refresh.c` 登录态那一支的两句 `set_interactable(0)`。
        /// <para>⚠️ 只挡交互，**不改外观**（原版那半句是 uGUI `ColorBlock.disabledColor`，本工程无对应物 —— 见字段 doc）。</para></summary>
        public void SetInteractable(bool on)
        {
            if (_interactable == on) return;
            _interactable = on;
            if (!on && _mine)
            {
                var pl = PointerLayer.Instance;
                if (pl != null && pl.TextEditing) pl.EndText(false);   // 回调里会把 `_mine` 置假
                _mine = false;
                Refresh();
            }
        }
    }

    public class MenuInputField
    {
        /// <summary>输入框里那行字的字号，**画布 px**。原版设计值是 **40**（= 本窗 `FontLabel`），
        /// 本类不过 `SettingsWindow.Text` 漏斗 ⇒ 这里**自己**乘 `0.9` ⇒ **36**（A171：全窗文字一起缩这 0.9）。
        /// ⚠️ 写在常量里是为了**只有一处**：改字号时不用去 `Create` 里找那个裸数。</summary>
        const float InputFontPx = 40f * SettingsWindow.RootScale;

        public string Text { get; private set; }
        public bool Focused { get { return PointerLayer.Instance != null && PointerLayer.Instance.TextEditing && _mine; } }

        Label _label;
        string _placeholder;
        Transform _root;
        ImageQuad _bg;
        bool _mine;
        PxRect _area;          // 🆕 会话450（BUG-5）：文字区（画布 px）—— 动态改字后重新左对齐 / 溢出左滚
        float _scrollWorld;

        /// <summary>建一个输入框。🔴 **`r` 是「原版/设计 px」**（= 本窗其余件的口径：`Node` / `Rect` / `Text` /
        /// `Hit` 收的都是这个坐标系的值）—— 那层 `RootScale`（0.9）由**本类自己**烘进矩形，
        /// 与字号（`InputFontPx`）**同一个漏斗**。
        /// <para>🔴 **2026-10-10（A208）**：原来这里的 `r` **没过 `Screen()`**（裸设计值直接交给 `MenuDraw`），
        /// 而字号 A171 起已经缩了 ⇒ **本窗内部不自洽**：底板/命中区比字大 **11%**、比同页的标签也偏外。
        /// 现在节点的矩形 / 底板 / 文字框 / 命中区**四个量全用缩过的矩形**。
        /// ⚠️ **联机页是我们自己的设计**（原版设置窗里没有这一页 —— 见文件头 ①）⇒ 「必须过 `Screen()`」
        /// 这条判据**不是原版的**，是本窗的**自洽要求**：同页那几个包装函数（`Node` / `Rect` / `Text` /
        /// `Hit` / `NineOut`）**每一个**都在自己的第一行过 `Screen()`（判据 = 它们的实现本身），
        /// 这两个输入框是**唯一**两个跳出那条换算的件。⛔ **别在调用点各写一遍 `× 0.9`** ——
        /// 同 `Text` 那条（A171）：两处写同一个换算 = 迟早不一致。</para></summary>
        public static MenuInputField Create(Transform parent, string name, PxRect r, string initial,
                                            string placeholder, string art, int q, int qText)
        {
            // 🔴 A208：**唯一的那一处换算**（与同页其余件同一条 —— `SettingsWindow.Screen()`，⛔ 不新写一条）。
            r = SettingsWindow.Screen(r.x1, r.y1, r.x2, r.y2);
            // 文字在框内的左右内缩（**设计 px**，本页的规格值）—— 跟矩形一起缩；它原来是和裸矩形配套的
            // 「16 设计 px」，矩形一过 `Screen()` 之后如果不跟着缩，内缩就会变成 16 **画布** px（= 17.8 设计 px）。
            float pad = 16f * SettingsWindow.RootScale;
            var f = new MenuInputField();
            f.Text = initial ?? "";
            f._placeholder = placeholder;
            f._root = MenuDraw.Node(parent, name, r);
            var tex = CardArt.MenuUi(art);
            // 🔴 **2026-10-24（真机 F15）就地改：底板从「拉伸一整张」改成【九宫格 + 原版那抹深色】。**
            //   症状（截图 `72_settings_net.png`）：两个输入框渲成**纯白圆角长条**、把占位文字盖住。
            //   根因：`InputFieldBackground` 是 **Unity 内置图**（32×32、`m_Border = (10,10,10,10)`、本身**白**）
            //   —— 原版全靠 `Image.m_Color` 染色 + `Sliced` 九宫格画；我们这一路 `MenuDraw.Rect` 是
            //   **整张拉伸 + 不染色** ⇒ 白底铺满、圆角也被拉变形。
            //   判据（同一张图的既有用法，⛔ 不是新挑的值）：`Core/FilterPanelModel.cs` 的
            //   `InputSprite / InputBorder = 10 / InputTint = (0.0627, 0, 0, 1)`（原版 `Image.m_Color` 实读），
            //   落地点见 `Shell/CollectionWindow.cs` 的 `MenuDraw.Nine(… 32f, 32f …)` 两处。
            if (tex == null)
                Debug.LogWarning("[Settings] 输入框底板图 `" + art + "` 取不到 ⇒ 只有文字与命中区、没有底板（不静默）");
            else
                f._bg = NineQuad(f._root, tex, r, q);
            f._area = new PxRect(r.x1 + pad, r.y1, r.x2 - pad, r.y2);   // 🆕 会话450（BUG-5）
            f._label = MenuDraw.Text(f._root, f._area,
                                     f.Show(), Color.white, "Text", InputFontPx, qText, face: TmpFont.Face.LatinCardBody);   // 🔴 A171：本类不走漏斗 ⇒ 字号已过 RootScale（见常量）
            MenuDraw.AlignLeft(f._label, f._area);
            f.LayoutLabel();
            MenuDraw.Hit(f._root, "Hit", r, q + 2, () => f.Focus());
            return f;
        }

        /// <summary>输入框底板 = **九宫格**。参数全部来自原版那张 `InputFieldBackground` 的实读
        /// （Unity 内置 32×32 · `m_Border = (10,10,10,10)` · `m_Color = (0.0627,0,0,1)`）——
        /// 与本工程既有那两处同源（`Core/FilterPanelModel.cs` 的常量 +
        /// `Shell/CollectionWindow.cs` 的两个 `MenuDraw.Nine(… 32f, 32f …)` 调用点）。
        /// ⛔ 别退回 `MenuDraw.Rect`（整张拉伸 + 白底 = 真机 F15 的那个「纯白长条」）。</summary>
        static ImageQuad NineQuad(Transform parent, Texture2D tex, PxRect r, int q)
        {
            var go = MenuDraw.Nine(parent, tex, r, new Vector4(10f, 10f, 10f, 10f), 32f, 32f, q,
                                   new Color(0.0627f, 0f, 0f, 1f), true, "bg");
            return go != null ? go.GetComponentInChildren<ImageQuad>() : null;
        }

        string Show() { return string.IsNullOrEmpty(Text) ? (_placeholder ?? "") : Text; }

        void Refresh()
        {
            if (_label == null) return;
            _label.SetText(Focused ? (Text + "_") : Show());
            _label.SetColor(string.IsNullOrEmpty(Text) ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
            LayoutLabel();   // 🆕 会话450（BUG-5）：同 `AcInput.LayoutValue` —— SetText 后重贴左沿，聚焦溢出才左滚
        }

        /// <summary>🆕 会话450（BUG-5）：重贴左沿；聚焦中且实宽超过文字区宽时左移溢出量露出尾部光标。</summary>
        void LayoutLabel()
        {
            if (_label == null) return;
            string shown = Focused ? (Text + "_") : Show();
            if (string.IsNullOrEmpty(shown)) { _scrollWorld = 0f; return; }
            float w = _label.WorldW;
            if (float.IsNaN(w) || float.IsInfinity(w) || w <= 0f || w > 100f) { _scrollWorld = 0f; return; }
            float visibleW = Mathf.Max(0f, _area.W / LayoutSpace.PxPerWorldX);   // 同 `AcInput.LayoutValue`：世界单位
            float over = w - visibleW;
            _scrollWorld = (Focused && over > 0f) ? over : 0f;
            _label.AlignLeftOn(LayoutSpace.FromPixel(_area.x1, 0f).x - _scrollWorld);
        }

        public void Focus()
        {
            var pl = PointerLayer.Instance;
            if (pl == null) { Debug.LogWarning("[Settings] 没有 `PointerLayer` ⇒ 输入框收不到键盘"); return; }
            _mine = true;
            pl.BeginText(Text, 64, s => { Text = s; _mine = false; Refresh(); },
                         () => { _mine = false; Refresh(); },
                         s => { Text = s; Refresh(); });
            Refresh();
            Debug.Log("[Settings] 输入框获得焦点（回车确认 / ESC 取消）");
        }

        /// <summary>程序化改文本（【刷新】按钮、自检都用它 —— 批处理里没有键盘）。</summary>
        public void SetText(string s) { Text = s ?? ""; Refresh(); }

        /// <summary>🆕 **2026-10-18（第四会话 · 换语言刷新链）**：重设**占位提示**（= `Create` 那一次传进来的那串）。
        /// <para>🔴 **为什么必须有这个口**：占位是 `Build()` 里画一次的，而那颗 `Label` 是本类的**私件**
        /// ⇒ 外面的 `_onLabels` 拿不到它，只能由本类自己重设（原来只有 `Create` 能设它 ⇒ 开着窗换语言时
        /// 它**停在旧语言**，而框里没字时**它就是玩家看得见的那一行**）。
        /// ⚠️ 走 `Refresh()`：它按 `Text` 空不空决定画占位还是画真值，并顺带把灰/白配色摆对
        /// （只改 `_placeholder` 字段、不 `Refresh()` 的话要等下一次输入才现形 = 静默）。</para></summary>
        public void SetPlaceholder(string s) { _placeholder = s ?? ""; Refresh(); }
    }
    // ============================================================ 🆕 2026-10-28（B92-N4 批）
    // 为什么单独一个 partial 块（⛔ 不是随手放）：本文件被账按行号引用，而落在
    // `AutoZoom` / `SuperSampling` 两个后置类里的账行（6218 / 6329 / 6344 / 6513）在 `SettingsWindow` 类**之后**
    // ⇒ 往类中间插一段会让它们整体下移。放在**文件末尾的 partial 块**里 ⇒ 既有行号一个不动。
    public partial class SettingsWindow
    {

        /// <summary>= 原版 `PlayerDataManager.ApplySettingsOptions()`（**逐句**，判据
        /// `decomp_full/PlayerDataManager__ApplySettingsOptions.c` 全文 30 行）。
        /// <para>原版体只有两件事（⛔ **没有**画质档、**没有** VSync —— 那两格在
        /// `QualitySettingsManager.ApplyGraphicsQuality`，另一个类）：
        /// ① `SetMusicAndFxVolumes();`
        /// ② fps 链 —— 读 `GameStaticData` 的 `FPSLimit`（`+0x128`）：
        /// `0 ⇒ SetTargetFramerate(0x1e=30)` · `2 ⇒ (0xffffffff)=−1` · 其余（含 1）`⇒ (0x3c=60)`。</para>
        /// <para>我们的等价：① = 三档音量按**当前存值**各写一遍 mixer
        /// （`WarpforgeAudio.SetMusic/SetSoundFx/SetVoiceOver`；`SetSoundFx` 同写 `VolumeJingles`，
        /// 与 `WarpforgeAudio.ApplyAll` 的四格**逐格一致** —— 那个方法是 private，这里走三个公开 setter 达到同一效果）；
        /// ② = <see cref="FpsOfIndex"/>（**逐字**同一张映射表）＋ `Application.targetFrameRate`
        /// （= 原版 `PlayerDataManager.SetTargetFramerate`）。</para>
        /// <para>⚠️ **零调用者（如实记）**：原版唯一的调用方在读档/登录链（本仓那条链是服务端，P3）⇒
        /// 按账的 A 尺子①。今天开窗仍走各 setter 分别写一次（行为等价、只是没有这个「一次全量」的单一入口）。</para>
        /// <para>⚠️ fps 档位的**存值**今天在 `_fpsIndex`（= 本窗的 `GameStaticData.FPSLimit` 对位）；
        /// 无实例时（`_loaded` 之前的静态调用）退回 <see cref="Application.targetFrameRate"/> 现有值反推，
        /// 两种入口都不猜数（⛔ 不拿 0 当哨兵）。</para></summary>
        public static void ApplySettingsOptions()
        {
            // ① `SetMusicAndFxVolumes()`
            WarpforgeAudio.SetMusic(WarpforgeAudio.Music);
            WarpforgeAudio.SetSoundFx(WarpforgeAudio.SoundFx);
            WarpforgeAudio.SetVoiceOver(WarpforgeAudio.VoiceOver);
            // ② fps 链（`GameStaticData.FPSLimit` ⇒ `SetTargetFramerate`）
            int idx = FpsIndexOfTarget(Application.targetFrameRate);
            Application.targetFrameRate = FpsOfIndex(idx);
            Debug.Log("[Settings] `ApplySettingsOptions`（原版 `PlayerDataManager.ApplySettingsOptions`）⇒ "
                    + "音量三档按存值重写 mixer · `targetFrameRate = " + Application.targetFrameRate
                    + "`（FPSLimit 档 " + idx + "）");
        }

        // ============================================================ 🆕 2026-10-29（第九十四会话 · 代理 W2）：画质档「关窗才生效」
        // 放在**文件末尾这个 partial 块**里（⛔ 不是随手放）—— 理由与上一批同一句：本文件被账按行号引用，
        // 而落在 `AutoZoom` / `SuperSampling` 等后置类里、以及 `SettingsWindow` 类中段的账行都会被
        // 「往中间插一段」整体下移。放在这里 ⇒ 既有行号一个不动。
        //
        // 判据 = 原版 `SettingsMenu` 的 **`ApplyGraphicsChangesOnClose`**（桩
        //   `d:/2/Warpforge_code/Scripts/Assembly-CSharp/SettingsMenu.cs` 里那个 public bool；反编译里是
        //   `[this+0x28]+0xC0`）：
        //   · 写点 = `GraphicsTab__GraphicsQualityDropdownChange.c:45`（**与当前值不同才**置 1）；
        //   · 读点 = `SettingsMenu__Close.c:16-23`（`if (+0xc0 != 0) { ApplyGraphicsQuality(); +0xc0 = 0; }`）。
        // 🔴 **别**把它与 `SuperSampling.Dirty`（`QualitySettingsManager` 链上那个存盘脏位）合成一个字段 ——
        //   原版是**两个**不同的位。R-G §二 第 2/3 跳逐句核过。

        /// <summary>= 原版 `SettingsMenu.ApplyGraphicsChangesOnClose`：画质**下拉**改了值 ⇒ 置 1，
        /// **关设置窗**时由 <see cref="ApplyGraphicsQualityOnClose"/> 读并清 0。
        /// <para>⚠️ 产品路径下没有人直接读它（读点只有 `Close()` 那一处）—— 自检读它是为了断「置上了没有」。</para></summary>
        public static bool ApplyGraphicsChangesOnClose;

        /// <summary>= 原版 `QualitySettingsManager.ApplyGraphicsQuality()` 里**我们能落地的那一半**
        /// （`d:/2/tools/decomp_full/QualitySettingsManager__ApplyGraphicsQuality.c` 全文；R-G §二 第 4 跳逐句）。
        /// <para>🔴 **2026-10-29（W2）**：原来的 `ApplyQuality(int)`（`SetQualityLevel` + `SuperSampling.Apply`）
        /// 已删 —— 原版那条链是「换 URP 资产（`GraphicsSettings.defaultRenderPipeline`）+ `SetQualityLevel(qualityNumber)`
        /// + `ChangeResolution()`（renderScale）+ `SUPERSAMPLING_ON` 关键字 + `useSuperSampling` 闸」，而这几样
        /// **只有 renderScale 在本工程有对应物**：原版那 6 档 `QualitySettings` 与 4 份 URP 资产我们**没有**
        /// （R-G §五①），拿 `SetQualityLevel(2)` 去写会被 Unity **静默夹取**到我们那 2 档上 ⇒ 行为与原版不同
        /// 而且**看不出来**。⇒ 这里只做 ① `ChangeResolution()` 的等价物 = `SuperSampling.Apply()`、② 清脏位、
        /// ③ 把「还差哪几样」**说出来**（红线：不许静默失败）。</para>
        /// <para>调用点只有一处：`Close()` 里（= 原版 `SettingsMenu__Close.c:16-23`「脏位在才应用」）。</para>
        /// <para>🔴 **2026-10-31（B108_A10 · AUD05 S2）**：脏位不再只有画质下拉了 —— VSync / FPS 两颗
        /// 也各自只写值 + 置同一个脏位（`GraphicsTab__VSyncToggleClick.c` / `__FPSLimitValueChanged.c` 逐句实读），
        /// 真正落 `QualitySettings.vSyncCount` 与 `Application.targetFrameRate` 就在本方法
        /// （原版在 `QualitySettingsManager.ApplyGraphicsQuality` 里那两句 `set_vSyncCount` +
        /// `PlayerDataManager.ApplyGraphicsQuality` → `SetTargetFramerate`）。</para>
        /// <para>🆕 <b>2026-12-26（会话447）订正上面那段「只有 renderScale 能落地」</b>：当时直接 `SetQualityLevel(2)` 会被夹到
        /// 本工程两档上、且四份 URP 资产不存在 ⇒ 选择不应用。现在由 `GraphicsQualityRuntime.Apply` 把唯一桌面 URP 资产的
        /// HDR / Depth / 主光阴影 / 阴影图分辨率调到当前档在原版资产里的真值 + 落桌面 `PC` 档号（表与边界见那个类）⇒
        /// 画质下拉不再只是写值/换关键字。批处理自检下 `GraphicsQualityRuntime` 仍跳过共享资产写入。</para></summary>
        public static void ApplyGraphicsQualityOnClose()
        {
            if (!ApplyGraphicsChangesOnClose) return;      // 原版那一句 `if (+0xc0 != 0)`
            ApplyGraphicsChangesOnClose = false;

            // 🆕 2026-12-26（会话447 · 账号界面域）：原版 `QualitySettingsManager.ApplyGraphicsQuality()` 逐句顺序 ——
            //   ① 选档对应的渲染设置（原版换 URP 资产 + `QualitySettings.SetQualityLevel(qualityNumber)`）
            //   ② `ChangeResolution()`（renderScale）③ `SUPERSAMPLING_ON` 关键字 ④ `vSyncCount` ⑤ `targetFrameRate`。
            //   本工程只有一份桌面 URP 资产 `PC_RPAsset`、没有原版那四份 ⇒ ① 的等价物 = 把该资产的**原版逐档差异字段**
            //   调成当前档真值（`GraphicsQualityRuntime.Apply`，表与出处见那个类）；②③ 仍在 `SuperSampling.Apply`。
            GraphicsQualityRuntime.Apply(GameStaticData.graphicsQuality);
            SuperSampling.Apply();                          // = 原版 `d.ChangeResolution()`（写 URP `renderScale`）
            ApplyVSync(GameStaticData.vsync ? 1 : 0);       // = `QualitySettingsManager__ApplyGraphicsQuality.c` 的 `QualitySettings.vSyncCount`
            Application.targetFrameRate = FpsOfIndex(GameStaticData.FPSLimit);   // = `PlayerDataManager__ApplyGraphicsQuality.c` → `SetTargetFramerate`（0→30 · 1→60 · 2→−1）

            Debug.Log("[Settings] `ApplyGraphicsQuality` 已应用：当前档 = " + GameStaticData.graphicsQuality
                    + "；渲染设置 = " + GraphicsQualityRuntime.LastAppliedSummary
                    + "；超采样 renderScale = " + SuperSampling.TargetRenderScale().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                    + "；`SUPERSAMPLING_ON` = " + (SuperSampling.CardsAntiAliasingAllowed ? "开（本档 `enableCardsAntiAliasing = 1`）" : "关（本档 `enableCardsAntiAliasing = 0`）")
                    + "；vSyncCount = " + QualitySettings.vSyncCount + "；targetFrameRate = " + Application.targetFrameRate + "。");
        }

        // ============================================================ 🆕 2026-10-29（第九十七会话 · 代理 B97_W14）：`Cog` 那颗齿轮的驱动
        //
        // 账 `未分类/其他:584`（原版 `SimpleRotation.Update()`）在**本窗**的那一份 —— 那颗 `Cog` 图早就建了
        // （本文件 `BuildLoginWindow` 里 `_lwCog = Rect(load, "Cog", …)`），**缺的只是驱动**。
        //
        // 判据（**逐字段实读**，⛔ 不是按截图估的）：
        //   · 原版 prefab = `bundle_menus_assets_all` 的 `Main Menu Settings Window` —— 具体那一颗是
        //     `Login Window / ErrorMensajeContainer / Animated Loading Image / Cog`
        //     （`GameObject/Cog_-3685809886447435866.json`；父链现解：Cog → Animated Loading Image →
        //      ErrorMensajeContainer → Login Window → … → Menu Area；`Login Window` 那颗 `m_IsActive = 0`）；
        //   · 它的 `SimpleRotation` 实例 = `MonoBehaviour/MonoBehaviour_-2329547480181669978.json`：
        //     **`speed = {x:0, y:0, z:-20}`**（另一颗 `Cog` —— `ChooseNameWindow` 那棵、`…_3738674841765267565` —— 也是 -20）；
        //   · 方法体 = `d:/2/tools/decomp_full/SimpleRotation__Update.c` **全文 26 行**：
        //     `euler = transform.eulerAngles` → 逐轴 `euler[i] += speed[i] * Time.deltaTime` → `set_eulerAngles`
        //     （`speed` 是 `Vector3`，字段偏移 +0x20/+0x24/+0x28）⇒ **按帧连续**转。
        //   · 那颗 `Cog` 的图 = `MonoBehaviour_-7687775932348661850.json`：`m_Color (1,1,1,0.8)` ·
        //     `m_RaycastTarget 0` · `m_PreserveAspect 0`；RectTransform `-1798389768563621978.json` =
        //     anchorMin (0,0) / anchorMax (1,1) / sizeDelta 0 铺满 `Animated Loading Image`
        //     —— 与本文件 `BuildLoginWindow` 那一行建的**完全一致**。
        //
        // 如实说四件事：
        //   ① 原版读写的是**世界** `eulerAngles`；我们的齿轮挂在恒等父链上 ⇒ 用 `localRotation` 做同一件事（同值）。
        //   ② 数学那一半复用 `Shell/LoadingMenu.cs:419` 的 `SimpleRotation.Step`（单轴 + `Repeat` 归一到 0..360 ——
        //      `eulerAngles` 每次读回来本就归一，与它等价，而且避免角度无限增长）。
        //   ③ **批处理下 `Update` 不跑** ⇒ 自检走 `PumpCogForTest`（同 `LoadingController.SetAngleForTest` / `SetFpsFromCanvasX` 的先例）。
        //   ④ 只有**错误框显出来时**才看得见这颗齿轮（`ErrorMensajeContainer` 的 `SetActive(false)` 在 BuildLoginWindow 里）——
        //      这一点不改变驱动：原版 `SimpleRotation` 也是「GameObject 关着 ⇒ `Update` 不跑」。

        /// <summary>原版 `Main Menu Settings Window / … / Cog` 那颗 `SimpleRotation.speed.z`
        /// （判据 = `MonoBehaviour_-2329547480181669978.json` 的 `speed`，**实读 -20**）。
        /// ⛔ 别按「看着太快/太慢」调它。</summary>
        const float CogDegPerSec = -20f;

        /// <summary>齿轮累计角度（度）。原版那一格就是 `transform.eulerAngles` 本身；我们父链恒等 ⇒ 记局部角。
        /// ⚠️ `Build()` 里与 `_lwCog` 一起清 0（新一棵树的 `Cog` 出生时旋转是 identity）。</summary>
        float _cogAngle;

        /// <summary>`Login Window / ErrorMensajeContainer / Animated Loading Image / Cog` 那一颗
        /// （建它的那一行 = `BuildLoginWindow` 里的 `_lwCog = Rect(load, "Cog", …)`）。
        /// 取不到（贴图缺失）⇒ null，<see cref="AdvanceCog"/> 直接不转（`MenuDraw` 自己会报缺图）。</summary>
        ImageQuad _lwCog;

        /// <summary>= 原版 `SimpleRotation.Update()`（`decomp_full/SimpleRotation__Update.c` 全文）：
        /// `euler += speed * dt`，`dt` 必须是**缩放**时间（原版用的就是 `Time.deltaTime`）。
        /// <para>⚠️ 真 Play 下由 <see cref="Update"/> 调；批处理下 `Update` 不跑 ⇒ 自检调 <see cref="PumpCogForTest"/>。</para></summary>
        void AdvanceCog(float dt)
        {
            if (_lwCog == null) return;
            // 🔴 **原版行为照抄**：`SimpleRotation` 挂在 `Cog` 上，而 `Update` **只在物体活着时才被调**
            //   ⇒ `ErrorMensajeContainer` 关着（`BuildLoginWindow` 末尾那句 `SetActive(false)`，也是它唯一的
            //   写点）时，那颗齿轮是**冻住**的、角度不累计。⛔ 别为了「反正看不见」把这道闸去掉。
            if (!_lwCog.gameObject.activeInHierarchy) return;
            _cogAngle = SimpleRotation.Step(_cogAngle, CogDegPerSec, dt);
            // 父链恒等旋转 ⇒ `localRotation` 与 `eulerAngles` 同值（见本节头 ①）
            _lwCog.transform.localRotation = Quaternion.Euler(0f, 0f, _cogAngle);
        }

        /// <summary>自检用：**按帧推进** <paramref name="dt"/> 秒（= 原版跑了这么多秒的 `Update`）。
        /// 期望值来自 <see cref="CogDegPerSec"/> 的**判据出处**（原版 prefab 的 -20），⛔ 别在这里写常量。</summary>
        public void PumpCogForTest(float dt) { AdvanceCog(dt); }

        /// <summary>自检用：齿轮节点（null ⇒ 没建出来 —— 断言要**先断前提再看角度**，⛔ 不静默跳过）。</summary>
        public Transform CogNodeForTest { get { return _lwCog != null ? _lwCog.transform : null; } }

        /// <summary>自检用：累计角度（度，0..360）。</summary>
        public float CogAngleForTest { get { return _cogAngle; } }

        /// <summary>自检用：建一棵**只有 `Login Window` 子树**的最小夹具。
        /// <para>⚠️ 刻意**不调 <see cref="Create"/>**：那条会写静态 `Instance`（别的宿主的断言要读它认「开的是哪一扇」）、
        /// 过去还会在 `Open()` 里建 `NetRuntime`（会话441 B1 已撤除该副作用）。</para>
        /// <para>它走的是**生产那一行** `_lwCog = Rect(load, "Cog", …)`（`BuildLoginWindow` 里），
        /// ⛔ 不是「断言自己拿一颗假节点顶上」（那样就等于自证）。</para></summary>
        public static SettingsWindow BuildCogFixtureForTest(Transform parent)
        {
            var go = new GameObject("SettingsWindow_Cog_Fixture");
            if (parent != null) go.transform.SetParent(parent, false);
            var w = go.AddComponent<SettingsWindow>();
            w.type = WindowType.Popup;      // 与 `Create` 同一档（⛔ 别留哨兵 `UnsetType`：那会让 `HasType` 那条出声路径白响一次）
            // `BuildLoginWindow(page)` 只把 `page` 当父节点用（矩形全是 `Lw*` 绝对坐标）⇒ 随便给一层即可
            var page = Node(w.transform, "Cog Fixture Page", 0f, 0f, 1920f, 1080f);
            w.BuildLoginWindow(page);
            return w;
        }

        // ---- 🆕 2026-10-30（B101_R3）：自检读口 ----
        //   挂在 `SettingsWindow` partial 的**末尾**（本文件被账按行号钉着，最深引用 `:6700` ⇒ 这里加行不漂移）。
        /// <summary>`Tex()` 记账的缺图表（`MissingArt` 是 private，自检读不到）。判据 → `报告/B101_R3_资源接线施工单.md` §A3。</summary>
        public List<string> MissingArtForTest { get { return MissingArt; } }

        // ============================================================ 🆕 2026-10-31（B108_A10 · AUD05 S1）
        // 原版 `AccountTab.Refresh` 登录态那一支的尾部（`out_cpp2il_dev_ilspy/AccountTab.cs:369-380` 实读）：
        //   `if (!demoData.suscriptionPopupShowed && PlayerDataManager.AllTutorialsCompleted()) TrySubscribeNewsletter();`
        // `TrySubscribeNewsletter`（`out_il2csharp/Assembly-CSharp/AccountTab.cs:298-318` 逐句）：
        //   `ShowPopUp("MainMenu/Register/SuscribeNewsletter", localizeTexts:1, closeOnEsc:true, Cancel, OK)`
        //   → `suscriptionPopupShowed = true` → `UploadOnlineDemoData()`。
        // ⚠️ `Suscribe` 是**原版自己的笔误**，官方 I2 表的键就是它 —— ⛔ 别改成 `Subscribe`。
        // 🔶 P3（服务器那半）：`OnSuscribe` 的 `SendAccountConfirmationEmail` 与 `UploadOnlineDemoData` 只出声
        //    （走本窗既有的 `AccountLocalNote` 出口 —— 关服后判据在远端，铁律 18·0 允许自定）。

        void MaybeShowNewsletterPopup(bool on)
        {
            if (!on) return;                                          // 原版那一支只在已登录（自检注入）里有意义
            var demo = DemoDataStore.Current;
            if (demo == null || demo.suscriptionPopupShowed) return;
            if (!MenuTutorialFlow.AllTutorialsCompleted()) return;    // 原版 `PlayerDataManager.AllTutorialsCompleted()`
            TrySubscribeNewsletter();
        }

        /// <summary>= 原版 AccountTab.TrySubscribeNewsletter：弹官方订阅确认窗（Cancel / OK），并置 suscriptionPopupShowed。
        /// 自动弹（登录后首次）与直接点 Subscribe Newsletter 链都走这里。</summary>
        void TrySubscribeNewsletter()
        {
            var demo = DemoDataStore.Current;
            if (demo != null && !demo.suscriptionPopupShowed)
            {
                demo.suscriptionPopupShowed = true;   // 原版也是「弹完即置位」（先置再弹 = 防重入）
                DemoDataStore.Save();
            }
            var wm = WindowsManager.Instance;
            if (wm == null)
            {
                Debug.LogWarning("[Settings] 订阅新闻通讯弹窗该开，但 `WindowsManager.Instance` 为 null（无语境）⇒ 本次不弹");
                return;
            }
            PopUpGameWindow pop = null;
            pop = wm.ShowMessagePopUp(
                "MainMenu/Register/SuscribeNewsletter",               // 官方 I2 表原键（`Suscribe` 是原版笔误）
                "MainMenu/General/Cancel", () => { if (pop != null) pop.Close(); },   // 原版 primary(左) = Cancel，只关窗
                "MainMenu/General/OK",
                NewsletterSubscribeOffline,                            // 原版 second(右) = OK → OnSuscribe
                closeOnEsc: true);                                    // 原版 `closeOnEsc: 1`
        }

        /// <summary>订阅确认窗的 OK（原版 OnSuscribe：全局等待 → SendAccountConfirmationEmail → 藏窗）。
        /// 🔶 离线无服务器：不显示虚假成功，只出原版风格的官方连接失败提示。</summary>
        void NewsletterSubscribeOffline()
        {
            string msg = Loc.T(AcTermPlayfabOffline);
            Debug.LogWarning("[Settings] Subscribe Newsletter：原版 SendAccountConfirmationEmail + UploadOnlineDemoData 需服务器；离线失败态 = " + msg);
            var wm = WindowsManager.Instance;
            if (wm != null) wm.ShowPopUp(msg, Loc.T(lkOk), null);
        }
    }


    /// <summary>画质档的**持久化**（原版 `GameStaticData.graphicsQuality`(+0x120) 由
    /// `PlayerDataManager.SavePlayerData` 写进 `LocalPlayerData.graphicsQuality`，读档时 `LoadPlayerData`
    /// 再灌回来 —— R-G §二 第 1/3 跳）。
    /// <para>🔶 **自己设计（非原版）· 持久化介质**：原版那一格住在**玩家存档 / 服务器侧**
    /// （`LocalPlayerData` + PlayFab），那是 P3 那一层（关服后判据在远端、本地永远拿不到）⇒ 我们落 `PlayerPrefs`。
    /// 依据 = 本窗既有同族先例（`SuperSampling` 类注释 ① / `SmallScreenUI` / `AutoZoom` 全是 `PlayerPrefs`）。
    /// **谁定的**：调度台 2026-10-29 授权（铁律 18·0：只有与服务器有关的那一层才允许自定）。</para>
    /// <para>⚠️ 原版还有一格 `graphicsQualityChosenManually`(+0x12C)（判「读档时用存档还是用默认档」），
    /// 我们**没有**这一位：它的消费者（`PlayerDataManager.LoadPlayerData`）在本仓不存在（那是服务器存档链，P3）
    /// ⇒ 加了也是死格。本类的等价物 = 「`PlayerPrefs` 里**有没有这个键**」。</para></summary>
    public static class GraphicQuality
    {
        /// <summary>我们的持久化 key（原版走玩家存档 —— 见类注释）。</summary>
        public const string PrefKey = "GraphicsQuality";

        /// <summary>🔴 **自检注入点**：true ⇒ <see cref="Save"/> 只改内存、**不写 `PlayerPrefs`**
        /// （本工程规矩：自检不许动玩家的真设置 —— 同 `SuperSampling.PersistOverride`）。</summary>
        public static bool PersistOverride;

        static bool _loaded;
        // 🆕 2026-12-27（会话449 真机残余 g003_restart）：画质档的**已解析真值**（与 `GameStaticData.graphicsQuality` 分开记）。
        //   原因：`MainMenuRuntime.Awake → GameStaticData.LoadSharedDefaultValues()` 会把公共静态格写回出厂 `Ultra`（那是默认值快照语义，
        //   不改它）；而 `GameStaticData.graphicsQuality` 同时又是 `SuperSampling.AllowedByQuality`/材质/探针的**直接读源** ⇒ 光靠它
        //   一旦被 Awake 重置，已加载的 Medium 就丢了（真机 g003：下拉/探针回 Ultra、超采样行多出来，再关窗会写回 Ultra）。
        //   现在本类自己持有解析后的值：`Load` 读 Prefs（无键 = 出厂 Ultra / 当前注入值）、`Save` 记选定值、`LocalPlayerDataStore.Apply`
        //   也经 `Save` 写回；`ResyncAfterDefaults()` 在 Awake 的默认值快照之后把 `GameStaticData.graphicsQuality` 恢复成本值。
        static GameStaticData.EverguildQualitySetting _resolved = GameStaticData.EverguildQualitySetting.Ultra;

        /// <summary>最近一次从持久化/存档解析出的画质档真值（不读被 Awake 重置过的 `GameStaticData` 镜像）。</summary>
        public static GameStaticData.EverguildQualitySetting Resolved { get { return _resolved; } }

        /// <summary>读回玩家的选择（原版 `LoadPlayerData` 第 1 跳）。**没选过 ⇒ 不动** ——
        /// 保持 `GameStaticData` 里的出厂值（= `DefaultQualitySetting` = `Ultra`）。</summary>
        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            if (!PlayerPrefs.HasKey(PrefKey))
            {
                // 原版 = `chosenManually == false` 那一支 ⇒ 用默认档（保持当前出厂/注入值，例如自检的 VeryLow 前提）。
                _resolved = GameStaticData.graphicsQuality;
                return;
            }
            int v = PlayerPrefs.GetInt(PrefKey, (int)GameStaticData.DefaultQualitySetting);
            _resolved = (GameStaticData.EverguildQualitySetting)Mathf.Clamp(v, 0, 4);
            GameStaticData.graphicsQuality = _resolved;
        }

        /// <summary>启动那一次读回来（= 原版 `PlayerDataManager.Awake → LoadPlayerData` 的等价时机；
        /// ⚠️ 原版是「数据先于画质」，我们这里只有一个字段、先后无所谓）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LoadAtStartup() { Load(); }

        /// <summary>= 原版 `SavePlayerData` 里 `localPlayerData.graphicsQuality = GameStaticData.graphicsQuality`
        /// 那一句（`:10237`）。⚠️ 介质是我们的（见类注释）。</summary>
        public static void Save(GameStaticData.EverguildQualitySetting q)
        {
            _loaded = true;                                 // 已经载过/写过 ⇒ 不再让 `Load` 覆盖回去
            _resolved = q;                                  // 解析真值跟着存值走（会话449）
            GameStaticData.graphicsQuality = q;             // 🆕 会话447：镜像恒等于存值（`LocalPlayerDataStore.Apply` 也经这里写回）
            if (PersistOverride) return;
            PlayerPrefs.SetInt(PrefKey, (int)q);
            PlayerPrefs.Save();
        }

        /// <summary>🆕 会话447：幂等加载 `PlayerPrefs["GraphicsQuality"]`（启动还原钩子用；已载过 ⇒ 直接返回）。</summary>
        public static void EnsureLoaded() { Load(); }

        /// <summary>🆕 会话449：`GameStaticData.LoadSharedDefaultValues()`（默认值快照把公共格写回 Ultra）之后，把
        /// `GameStaticData.graphicsQuality` 恢复成**已解析/已保存的真值** <see cref="Resolved"/>。返回是否真的被改回。
        /// ⛔ 不读不写 Prefs、不碰 URP 资产/mixer/存档（纯内存字段恢复；真正渲染由启动 Post 钩子/关窗应用）。</summary>
        public static bool ResyncAfterDefaults()
        {
            _loaded = true;
            bool changed = GameStaticData.graphicsQuality != _resolved;
            GameStaticData.graphicsQuality = _resolved;
            return changed;
        }

        /// <summary>自检用：把内存态放回**出厂值**（`Ultra`）、并且**不**去碰 `PlayerPrefs`。</summary>
        public static void ResetForTest()
        {
            _loaded = true;
            _resolved = GameStaticData.DefaultQualitySetting;
            GameStaticData.graphicsQuality = GameStaticData.DefaultQualitySetting;
        }
    }

    public static class SettingsHitProbe
    {
        // ============================================================ B115_W15（2026-11-01）：`UI-06`「设置窗底部钮点不到」的诊断口
        //
        // 🔴 **落位 = 文件末尾的一个新静态类**（⛔ 不插在既有类/成员之间）：本文件被账按 `文件:行号` 引用，
        //   而 `账/*.tsv` 在本文件上的最大落点是 **7076 行** ⇒ 任何早于 7150 的插入都会让那些落点整体漂移
        //   （`SettingsWindow` 这个类本体在 6376 就收尾了 ⇒ 方法写进去必然漂 ⇒ 才单开这个类）。
        //   ⚠️ 三个调用点都是**同行改写**（行数不变），见 `GenButton` / `GenOnlineEntry` / `ActionButtonAt`。
        //
        // 🔴 **为什么必须重写 2026-10-27 那条探针**：它只在 `Hit()` 返回 `null` 时出声，而
        //   `MenuDraw.Hit` 返回 null **只有一条路** —— `ClipRect(r, PaddedClip(clip, maskPad), out hr)` 判
        //   「整块在框外」，且它前面两句是 `if (IsNoClip(clip)) return true;` / `if (!clip.HasValue) return true;`
        //   ⇒ **`clip` 非空才可能返回 null**，而 `clip` 非空 = 父链上真的挂着一个 `ViewportClip`
        //   （`ViewportClip.Resolve` 第 ② 支；本文件 4 处 `ViewportClip.Hang` 全建在**子件或兄弟**上：
        //   `:1874` 页签遮罩 · `:3657` 语言列表 · `:3901` 音频页 · `:4516` 图像页）⇒ 设置窗 `General` / `Online`
        //   两页的父链上**一个视口都没有** ⇒ 旧探针**永远不会响**，也就永远答不了「钮到底点不点得到」。
        //   ⇒ 本口改成**无条件算一遍**：命中件在不在 / 命中 quad 的矩形 / 钮自己的矩形 / 最近视口 /
        //   该点上的全部候选（含队列与**生产命中口的赢家**）。调用点只在结论不合预期时 `LogError`。
        //
        // ⚠️ **只读**：不建节点、不改任何队列。`PointerLayer.Instance` 在本仓自检里本来就会建一台
        //   （`Editor/SettingsScene.cs` 已有多处用它，例如 FPS 滑块那条「真鼠标点得到」）。
        // ⚠️ **帧**：`ButtonAt` / `ButtonsAtForTest` 吃的是**指针帧**；本窗根 scale 恒 1（原版那层 0.9 烘进矩形，
        //   见 `Screen()`），16:9 出厂态下**指针帧 == 画布帧**（`MenuDraw.PointerFramePxFromDesign` 的恒等式，
        //   `k == 1` 时逐位相等 ⇒ 直接喂画布 px）。

        /// <summary>`UI-06` 的诊断读数（一行说完）。`node` = 钮的节点；`x1..y2` = **该钮的设计矩形**
        /// （未过 `Screen()`，与本文件 `Node(...)` / `Hit(...)` 同一份实参）⇒ 内部自己过 `Screen()` 再比。
        /// <para>返回串的每一格都对应一个「会不会点不到」的成因，按排查顺序排：
        /// ① 节点 null ② 父链最近视口（旧探针只报这一格，而它恒为「&lt;无&gt;」）
        /// ③ 子树里有没有 `WindowButton`（= 命中区建没建）④ 命中 quad 取不取得到（裸节点/停用）
        /// ⑤ 命中区矩形 + 队列 ⑥ 它**盖没盖住**钮自己的矩形 ⑦ 命中区中心那一点上的全部候选与赢家。</para>
        /// <para>⚠️ 调用前**那一页必须在激活态**（`HitQuadForTest` 对停用的按钮返回 null ⇒ 会误报成「没建」）——
        /// 自检里先 `win.OpenTab(SettingsTab.Online)` 再问联机页那两颗。</para></summary>
        public static string Describe(Transform node, float x1, float y1, float x2, float y2)
        {
            if (node == null) return "节点为 **null**（钮根本没建 / 手里是重建前的旧树）";
            var want = SettingsWindow.Screen(x1, y1, x2, y2);                       // 钮自己的矩形（画布 px、y 向下）
            string s = "钮 `" + node.name + "` 期望矩形 " + want;
            var vp = ViewportClip.FindAbove(node);
            s += " · 最近视口 " + (vp == null ? "<无：父链上没有 ViewportClip>" :
                                   (vp.ClipPx.HasValue ? vp.ClipPx.Value.ToString() : "<节点在但给不出框>"));
            var wb = node.GetComponentInChildren<WindowButton>(true);
            if (wb == null)
                return s + " · 🔴 子树里**没有 `WindowButton`** ⇒ 命中区没建（`Hit()` 被 `ClipRect` 丢了）";
            s += " · `WindowButton` 在 `" + wb.name + "`（activeAndEnabled=" + wb.isActiveAndEnabled
               + " · absorbOnly=" + wb.absorbOnly + "）";
            var q = PointerLayer.HitQuadForTest(wb);
            if (q == null)
                return s + " · 🔴 有 `WindowButton` 但**命中 quad 取不到**（停用 / 子树里没有 `ImageQuad`"
                         + " —— 裸节点进不了 `PointerLayer` 的命中表，A26 那个坑）";
            var hr = MenuDraw.QuadRectPx(q);                          // 命中区（画布 px、y 向下）
            s += " · 命中区 " + hr + " 队列 " + q.RenderQueue;
            s += (hr.x1 <= want.x1 + 0.05f && hr.x2 >= want.x2 - 0.05f
               && hr.y1 <= want.y1 + 0.05f && hr.y2 >= want.y2 - 0.05f)
               ? "（**盖住了**期望矩形）"
               : " · 🔴 **没盖住**期望矩形（命中区比钮小 / 摆歪了 ⇒ 边上一圈点不动）";
            var hits = PointerLayer.ButtonsAtForTest(hr.CX, hr.CY);
            s += " · 命中区中心 (" + hr.CX.ToString("F1") + "," + hr.CY.ToString("F1") + ") 上有 "
               + (hits == null ? 0 : hits.Count) + " 个候选：";
            if (hits != null)
                for (int i = 0; i < hits.Count && i < 8; i++)
                {
                    var qq = PointerLayer.HitQuadForTest(hits[i]);
                    s += "[" + hits[i].name + " q=" + (qq != null ? qq.RenderQueue : -1) + "] ";
                }
            var pl = PointerLayer.Instance;
            var winner = pl != null ? pl.ButtonAt(hr.CX, hr.CY) : null;
            s += " ⇒ 生产命中口给的是 "
               + (winner == null ? "**null**（那一点上谁都不吃）" : "`" + winner.name + "`");
            if (winner != null && winner != wb)
                s += " · 🔴 **不是这一颗**（被上层的件吃掉了 —— 按上面候选表的队列自查）";
            return s;
        }

        /// <summary>`Hit()` 建出来的命中区**盖没盖住这颗钮自己的矩形** —— 「点得到」的机器判据。
        /// 两边都过 `Screen()`（同一帧、画布 px、y 向下），容差 0.05 画布 px
        /// （浮点往返量级，与 `MenuDraw.SameRectNear` 同一条口径；⛔ 别拿字号/像素去比精确相等）。
        /// ⚠️ 停用的页里 `HitQuadForTest` 恒 null ⇒ 这条会返回 false —— 只当**建树那一刻**的守卫用。</summary>
        public static bool Covers(Transform node, float x1, float y1, float x2, float y2)
        {
            var wb = node != null ? node.GetComponentInChildren<WindowButton>(true) : null;
            var q = wb != null ? PointerLayer.HitQuadForTest(wb) : null;
            if (q == null) return false;
            var want = SettingsWindow.Screen(x1, y1, x2, y2);
            var hr = MenuDraw.QuadRectPx(q);
            return hr.x1 <= want.x1 + 0.05f && hr.x2 >= want.x2 - 0.05f
                && hr.y1 <= want.y1 + 0.05f && hr.y2 >= want.y2 - 0.05f;
        }

        /// <summary>建树时的**出声口**（三个建钮工厂各调一次；只在 <see cref="Covers"/> 判否时进来）。
        /// <para>🔴 **两档分开说**（⛔ 别把「这一刻判不了」写成缺陷）：
        /// ① 这颗钮**不在激活链上**（整页/整块此刻是关的，例如联机页的客机块）⇒ `Debug.Log`，
        ///    写明「判不了」以及为什么 —— 那种局面下 `HitQuadForTest` 本来就会返 null，不是缺陷；
        /// ② 否则 ⇒ `Debug.LogError`（**真的点不到**）。
        /// ⛔ 两档都**不静默**：这条正是「旧探针永远不响 ⇒ 一年没人知道到底哪里不对」那笔账的反面。</para></summary>
        public static void Report(string tag, Transform node, float x1, float y1, float x2, float y2)
        {
            string why = Describe(node, x1, y1, x2, y2);
            var wb = node != null ? node.GetComponentInChildren<WindowButton>(true) : null;
            if (wb != null && !wb.isActiveAndEnabled)
                Debug.Log("[Settings] 钮 `" + tag + "` 的命中区**这一刻判不了**（它不在激活链上：整页/整块现在是关着的）—— " + why);
            else
                Debug.LogError("[Settings] 钮 `" + tag + "` **点不到**（2026-11-01 B115_W15 重写探针；⛔ 不许静默）：" + why);
        }
    }

    // ============================================================ 🆕 2026-11-02（B118_W21 · 分诊 #200）
    // **`PromptPopup.InstantiateInput` 的第一处生产接线点** —— 原版「兑换码」那一扇。
    // 判据（全文现读）：
    //   · `decomp_full/GeneralTab__RedeemCode.c`：组 `PromptContext`（Title = `Settings/General/RedeemCodePrompt` ·
    //     `Localize = 1` · `OnSubmit = TryRedeemCode` · `Inputs = [InputData{ Label = `…/RedeemCodePlaceholder` ·
    //     Name = "Code" · ContentType = Standard · DefaultValue = null }]`）→ `OpenWindow<PromptPopup>(ctx)`。
    //     ILSpy 回读（`out_cpp2il_dev_ilspy/GeneralTab.cs:169-232`）逐字一致：`action = TryRedeemCode` ·
    //     `obj = "Settings/General/RedeemCodePlaceholder"`（+24 = `Label`）· `obj2 = "Code"`（+16 = `Name`）·
    //     `num = 0`（+32 = `DefaultValue`）· `promptContext.Localize__BackingField = true` ·
    //     `obj6 = "Settings/General/RedeemCodePrompt"`（+16 = `Title`）。
    //   · `GeneralTab__TryRedeemCode.c`：取 `result.Data["Code"]` → `WindowsManager.HidePopUp` / `ShowPopUp(加载态)` →
    //     `PlayfabWrapper.RedeemCode(code, onSuccess, onError)`。成功 = 关提示窗 + 发奖励；失败 =
    //     `PromptPopup.SetError(<前缀> + err, localize: 1)`。
    // 🔶 自己设计（非原版）：**提交之后那一跳**。`PlayfabWrapper.RedeemCode` 在服务器侧，关服后判据在远端
    //    （`§18·0` 允许自设计的那一类）⇒ 我们不伪造「成功/失败」，只把「服务器不可用」如实说出来
    //    （用户 2026-09-28 口径：联网功能点了没作用就没作用，但**不许静默**）。日期 = 2026-11-02 · B118_W21。
    // ⛔ 全部追加在**文件末尾的 partial 块**里 —— 本文件被账按行号引用（`6218`/`6329`/`6344`/`6513` 等），
    //   插进类中间会让下游落点整体漂移。
    public partial class SettingsWindow
    {
        /// <summary>原版 `PromptContext.Title`（官方词条实读：EN `Insert your Promotional Code` / ZH `输入您的促销代码`）。</summary>
        const string lkRedeemPrompt = "Settings/General/RedeemCodePrompt";
        /// <summary>原版 `PromptContext.InputData.Label`（官方词条：EN `Promotional Code` / ZH `促销代码`）。</summary>
        const string lkRedeemPlaceholder = "Settings/General/RedeemCodePlaceholder";
        /// <summary>原版 `InputData.Name`（`.c` 里那个字面量 `"Code"`；`TryRedeemCode` 就是拿它去 `result.Data["Code"]`）。</summary>
        const string RedeemCodeFieldName = "Code";

        // ---- 自检读口（⛔ 不是原版字段；只给 `Editor/B118W21_Assert.cs` 用）----
        /// <summary>最近一次提交出去的兑换码（没提交过 ⇒ `null`）。</summary>
        public static string LastRedeemCodeForTest { get; private set; }
        /// <summary>提交过几次（= `TryRedeemCode` 被调了几次）。</summary>
        public static int RedeemSubmitCount { get; private set; }
        /// <summary>「服务器不可用」那句弹窗弹过没有（= 点提交之后有没有**如实出声**）。</summary>
        public static bool LastRedeemPopupShownForTest { get; private set; }
        /// <summary>上一次开出去的输入窗（没开过 / 已销毁 ⇒ `null`）。</summary>
        public static PromptPopup LastRedeemPromptForTest { get; private set; }

        /// <summary>自检前归零（重复跑时不串上一次的读数）。</summary>
        public static void ResetRedeemProbeForTest()
        {
            LastRedeemCodeForTest = null; RedeemSubmitCount = 0;
            LastRedeemPopupShownForTest = false; LastRedeemPromptForTest = null;
        }

        /// <summary>= 原版 `GeneralTab.RedeemCode()` 开窗那半边（见本节头）。
        /// <para>⚠️ 原版 `OnCancel` 传的是 `0`（没有取消回调）⇒ 我们 `cancelText` 也传 `null`：
        /// 那一档 `PromptPopup` **只画 Ok**（原版 `GenericPromptWindow` 只有 2 按钮版，运行时藏 Cancel 静态查不到，
        /// 判据见 `Shell/PromptPopup.cs` 文件头 ②）。</para></summary>
        void RedeemCodeInput(WindowsManager wm)
        {
            var input = new PromptContext.InputData(RedeemCodeFieldName, lkRedeemPlaceholder,
                                                    TMPro.TMP_InputField.ContentType.Standard, null);
            var win = PromptPopup.Create(wm, Loc.T(lkRedeemPrompt), Loc.T(lkOk), null, null, null, input, TryRedeemCode);
            LastRedeemPromptForTest = win;
            wm.OpenWindow(win);
            Debug.Log("[Settings] 兑换码输入窗已开（原版 `GeneralTab.RedeemCode` → `PromptContext{Title=" + lkRedeemPrompt
                    + ", Inputs=[Code], Localize=1}`）—— 输入行由 `PromptPopup.InstantiateInput` 那条链建（账 541）");
        }

        /// <summary>= 原版 `GeneralTab.TryRedeemCode(PromptResult)` 的**提交那一跳**（离线失败替身）。</summary>
        void TryRedeemCode(string code)
        {
            LastRedeemCodeForTest = code; RedeemSubmitCount++;
            // 🔶 自己设计（非原版）：离线无 PlayFab ⇒ 代替 PlayfabWrapper.RedeemCode 的失败回包。
            // 照原版失败分支：提示窗留在屏上，在它自己的错误行显示官方通用失败词条；不弹成功、不发奖。
            const string errKey = "Settings/RedeemCode/FailedToRedeem";
            string err = Loc.T(errKey);
            var win = LastRedeemPromptForTest;
            if (win != null) win.SetError(err, false);
            Debug.LogWarning("[Settings] 兑换码已提交；离线无 PlayFab ⇒ 原 PromptPopup 错误行 = " + err);
        }
    }

    // ============================================================ 🆕 2026-12-26（会话447 · 账号界面域 · 设置五页「操作 → 生效 → 持久化」收口）
    //
    // 本段补的都是会话446 交接点名的「只有静态外观 / 只写值不落地 / 重开丢」的缺口（⛔ 不动上半已有的几何/状态机）：
    //   ① 画质下拉：原来只在关窗时写 `SUPERSAMPLING_ON` 关键字 + 超采样 renderScale，**渲染档位本身一点没变**
    //      （`ApplyGraphicsQualityOnClose` 的日志自己写着「未应用」）。现在按原版 `QualitySettingsManager.ApplyGraphicsQuality`
    //      的真正落点去调 `QualitySettings` / URP 资产（见 `GraphicsQualityRuntime`）。
    //   ② 窗口模式：`Screen.fullScreen` 只改当前进程，且全屏那半没照原版 `ResolutionManager.SetFullScreen` 走
    //      `Screen.currentResolution → Screen.SetResolution(w, h, true)`；重开游戏回落启动档。现在照原版 + 落盘 + 启动还原。
    //   ③ 启动还原：`Vsync` / `FPS Limit` 只有在总档存在时由 `LocalPlayerDataStore` 还原；新档（无总档）出厂值不生效，
    //      且 `TextInHand`（PlayerPrefs 持久）从没在启动时灌进 `CardView`（要打开过 Graphics 页才生效）。现在统一在启动后第一拍还原。
    //   ④ `GameStaticData` 的同名静态格（`useCombatAutoZoom` / `touchInput` / `cardsTextInHandFormat` / `useSuperSampling` /
    //      `notificationsOn` / 音量三格 / `graphicsQuality`）改为**活镜像**：旧码只写真源，镜像停在出厂值。
    //      （真源仍是 `AutoZoom` / `GeneralFlags` / `TextInHand` / `SuperSampling` / `WarpforgeAudio` / `GraphicQuality`，⛔ 不另存第二份。）
    //   ⑤ General 页画质下拉的帽字（`Quality DropDown > Label`）漏登记 `_onLabels` ⇒ 切语言后帽字停在旧语言（已补）。
    public partial class SettingsWindow
    {
        // ------------------------------------------------------------ 窗口模式（原版 `GameStaticData.noFullScreen` / `LocalPlayerData.noFfullScreen`）
        /// <summary>🔶 持久化键（介质自定：原版进 `LocalPlayerData.noFfullScreen` 总档；本仓总档 `Collect()` 不在本笔白名单，
        /// 故直接落 `PlayerPrefs`）。值语义照原版 `noFullScreen`：**0 = 全屏 · 1 = 窗口化**。</summary>
        public const string WindowModePrefKey = "NoFullScreen";
        /// <summary>自检注入点：true ⇒ `ChooseWindowModeOption` 不写 `PlayerPrefs`。</summary>
        public static bool WindowModePersistOverride;
        public static bool HasSavedWindowMode { get { return PlayerPrefs.HasKey(WindowModePrefKey); } }
        public static int EncodeNoFullScreen(bool fullScreen) { return fullScreen ? 0 : 1; }
        public static bool DecodeNoFullScreen(int noFullScreen) { return noFullScreen == 0; }
        /// <summary>存盘值 → 「是否全屏」。没存过 ⇒ 出厂 = 全屏（原版 `noFullScreen` 零初始化 = false）。</summary>
        public static bool SavedFullScreen { get { return DecodeNoFullScreen(PlayerPrefs.GetInt(WindowModePrefKey, 0)); } }

        /// <summary>启动还原（= 原版 `LoadPlayerData` 灌 `GameStaticData.noFullScreen` 后由 `MediaTab.SetupVideoSettings` 读回）。
        /// 没存过 ⇒ 不动（保持启动参数那一档）。</summary>
        static void RestoreSavedWindowMode()
        {
            if (!HasSavedWindowMode) return;
            ApplySavedWindowMode(SavedFullScreen);
        }

        /// <summary>把「是否全屏」真正写进窗口（原版 `ResolutionManager.SetFullScreen` 的两条分支）。
        /// 自检经 <see cref="ApplySavedWindowModeForTest"/> 走同一段（用 `FullScreenSetter` 注入拦下真实改窗）。</summary>
        static void ApplySavedWindowMode(bool full)
        {
            try
            {
                if (FullScreenSetter != null) FullScreenSetter(full);
                else if (!full) UnityEngine.Screen.fullScreen = false;
                else
                {
                    UnityEngine.Resolution res = UnityEngine.Screen.currentResolution;
                    if (res.width > 0 && res.height > 0) UnityEngine.Screen.SetResolution(res.width, res.height, true);
                    else UnityEngine.Screen.fullScreen = true;
                }
                Debug.Log("[Settings] 还原窗口模式 → " + (full ? "全屏" : "窗口化") + "（`" + WindowModePrefKey + "`）");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] 还原窗口模式时出错（不崩宿主）：" + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>自检口：走启动还原同一条落窗路径（`FullScreenSetter` 注入了就只记参数）。</summary>
        public static void ApplySavedWindowModeForTest(bool full) { ApplySavedWindowMode(full); }

        /// <summary>启动后第一拍把「存了档的显示设置」重新应用出去（原版 `PlayerDataManager.Awake → LoadPlayerData →
        /// QualitySettingsManager.Initialize / ApplyGraphicsQuality` 的等价时机）。
        /// <para>为什么不是直接 `[RuntimeInitializeOnLoadMethod]` 里同步跑：`LocalPlayerDataStore.LoadAtStartup`（总档 → 音量/vsync/FPS）
        /// 与 `SuperSampling.ApplyAtStartup` 都是同一批 `AfterSceneLoad` 钩子，彼此先后没有契约；`AfterSceneLoad` 之后
        /// `Post` 一拍（主线程消息泵）保证三边都跑完，再以最终 `GameStaticData` 为准应用一次。钩子只在真 Play 非批处理跑。</para></summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ScheduleSavedSettingsApply()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            // 每次 Play 开头重新捕获「改之前」的工程资产基线（编辑器关域重载时静态量可能还在，资产却已回到序列化值）。
            GraphicsQualityRuntime.ResetBaselineForTest();
            try
            {
                var sc = System.Threading.SynchronizationContext.Current;
                if (sc != null) { sc.Post(_ => ApplySavedSettingsAtStartup(), null); return; }
            }
            catch (Exception e) { Debug.LogWarning("[Settings] 启动还原调度 Post 失败 ⇒ 同步执行：" + e.Message); }
            ApplySavedSettingsAtStartup();
        }

        static void ApplySavedSettingsAtStartup()
        {
            try
            {
                GraphicQuality.EnsureLoaded();                                // PlayerPrefs["GraphicsQuality"] → GameStaticData.graphicsQuality
                GraphicsQualityRuntime.Apply(GameStaticData.graphicsQuality);  // 档位 → URP 资产字段 + 桌面 QualitySettings 档
                SuperSampling.Apply();                                        // 关键字 + renderScale（含「不允许的档清开关」）
                TextInHand.EnsureLoaded();                                    // PlayerPrefs["CardsTextInHand"] → CardView.SetHandTextFormat
                ApplySavedDisplayStatic();
                Debug.Log("[Settings] 启动还原设置完成：quality=" + GameStaticData.graphicsQuality + "；" + GraphicsQualityRuntime.LastAppliedSummary
                        + "；vsync=" + GameStaticData.vsync + "；fpsLimit=" + GameStaticData.FPSLimit
                        + "；handText=" + TextInHand.Value + "；autoZoom=" + AutoZoom.Enabled + "；smallUI=" + SmallScreenUI.Enabled
                        + "；superSampling=" + SuperSampling.Enabled + "；touchInput=" + GeneralFlags.TouchInput + "；lang=" + Loc.Current);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] 启动还原设置时出错（不崩宿主）：" + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>= 原版 `PlayerDataManager.Awake` 在 `LoadPlayerData` 后那一跳（`vSyncCount` + `targetFrameRate`）+
        /// 窗口模式。`ApplySavedDisplayForTest` 给自检直调（只走内存态，不读盘）。</summary>
        static void ApplySavedDisplayStatic()
        {
            ApplyVSync(GameStaticData.vsync ? 1 : 0);
            Application.targetFrameRate = FpsOfIndex(GameStaticData.FPSLimit);
            RestoreSavedWindowMode();
        }

        public static void ApplySavedDisplayForTest() { ApplySavedDisplayStatic(); }
    }

    /// <summary>画质档 → **运行时渲染设置**的落地面（= 原版 `QualitySettingsManager.ApplyGraphicsQuality` 在本工程的对应物）。
    ///
    /// <para><b>原版真值</b>（`d:/2/tools/assetripper_out/ExportedProject/Assets/Data/Scenes/Intro.unity` `qualityDefinitions` 五档 +
    /// `R-G` §三.2 四份 URP 资产表 + `decomp_full/QualitySettingsManager__ApplyGraphicsQuality.c`）：
    /// `VeryLow→URP Low 资产 / qualityNumber=1`；`Low、Medium→URP Medium 资产 / 2`；`High→URP High / 2`；`Ultra→URP Ultra / 2`。
    /// 四份资产逐字段差异（`m_RenderScale=1`、`m_MSAA=1` 五档同值）：HDR Low0/Medium0/High1/Ultra1 · Depth Low0/Medium0/High1/Ultra1 ·
    /// MainLightShadowsSupported Low0/Medium0/High1/Ultra1 · ShadowmapRes Low1024/Medium512/High2048/Ultra4096 · ShadowDistance 15 全同。</para>
    ///
    /// <para>🔶 <b>本工程的适配（非原版一一对应，如实记）</b>：本工程只有 **一份**桌面 URP 资产 `Assets/Settings/PC_RPAsset.asset`
    /// 与 **两档** Unity QualitySettings（`Mobile`(0) / `PC`(1)，见 R-G §三.3）；原版那四份资产不能直接搬进本工程。
    /// 等价落法 = ① `QualitySettings.SetQualityLevel(1)`（桌面 `PC` 档；原版 `qualityNumber` 的 1 与 Low 同值，2 在只有两档的工程里
    /// 被 Unity 夹到末档 = 同一档 `PC`）② 把 `PC_RPAsset` 的上述差异字段调到该档在原版四份资产里的真值。</para>
    ///
    /// <para>⚠️ <b>Ultra 的 4096</b>：本工程资产序列化基线 shadowmap = 2048（= 原版 High 的值），而原版 Ultra 资产是 4096；
    /// 应用 Ultra 时按原版真值写 4096（内存态 + `EditorUtility.ClearDirty`，不落盘改仓库资产）。自检/换回其它档后可经
    /// <see cref="RestoreBaselineForTest"/> 写回首次捕获的基线。</para>
    ///
    /// <para>⚠️ 批处理（`Application.isBatchMode`，如 Editor 自检）下**不碰**共享工程资产（同 `LocalPlayerDataStore` 对 `vSyncCount`
    /// 的既有纪律）⇒ 返回 false；真 Play（编辑器 Play / 构建版）照常应用。自检要验真写入时临时置 `BatchApplyForTest = true` 并在收尾还原。</para>
    ///
    /// <para>⛔ 没能复刻的：原版 High/Ultra 另换了一份 renderer 资产（`3b341e1b…` vs Low/Medium `11e1fde5…`），本工程只有 `PC_Renderer`
    /// 一份；`MaterialChangerByQuality` 的 5 个场景实例照原版只在 `Initialize()` 读一次档位，运行中改档不重跑（原版行为，未改）。</para></summary>
    public static class GraphicsQualityRuntime
    {
        /// <summary>一档的运行时渲染设置（字段名 ↔ URP 资产公开属性）。</summary>
        public struct Tier
        {
            public bool Hdr;
            public bool DepthTexture;
            public bool MainLightShadows;
            public int ShadowmapResolution;
            public float ShadowDistance;
        }

        /// <summary>`VeryLow` 那档的 ShadowmapResolution（原版 URP **Low** 资产 1024）。</summary>
        public const int VeryLowShadowmap = 1024;
        /// <summary>`Low` / `Medium` 那档（原版 URP **Medium** 资产 512）。</summary>
        public const int MediumShadowmap = 512;
        /// <summary>`High` 那档（原版 URP **High** 资产 2048）。</summary>
        public const int HighShadowmap = 2048;
        /// <summary>`Ultra` 那档（原版 URP **Ultra** 资产 4096）。</summary>
        public const int UltraShadowmap = 4096;
        /// <summary>四份原版资产的 `m_ShadowDistance` 全是 15。</summary>
        public const float TierShadowDistance = 15f;

        /// <summary>原版四份 URP 资产的逐档真值（出处见类注释表）。</summary>
        public static Tier TierOf(GameStaticData.EverguildQualitySetting q)
        {
            switch (q)
            {
                case GameStaticData.EverguildQualitySetting.VeryLow:
                    return new Tier { Hdr = false, DepthTexture = false, MainLightShadows = false, ShadowmapResolution = VeryLowShadowmap, ShadowDistance = TierShadowDistance };
                case GameStaticData.EverguildQualitySetting.Low:
                case GameStaticData.EverguildQualitySetting.Medium:
                    return new Tier { Hdr = false, DepthTexture = false, MainLightShadows = false, ShadowmapResolution = MediumShadowmap, ShadowDistance = TierShadowDistance };
                case GameStaticData.EverguildQualitySetting.High:
                    return new Tier { Hdr = true, DepthTexture = true, MainLightShadows = true, ShadowmapResolution = HighShadowmap, ShadowDistance = TierShadowDistance };
                default:
                    return new Tier { Hdr = true, DepthTexture = true, MainLightShadows = true, ShadowmapResolution = UltraShadowmap, ShadowDistance = TierShadowDistance };
            }
        }

        /// <summary>自检用：true ⇒ 批处理里也真写 URP 资产字段（自检收尾必须 `RestoreBaselineForTest` 还原）。</summary>
        public static bool BatchApplyForTest;

        static bool _baseCaptured;
        static bool _baseHdr, _baseDepth, _baseMainShadows;
        static int _baseShadowRes;
        static float _baseShadowDist;

        /// <summary>最近一次 `Apply` 是否真的写到了运行时对象上（批处理跳过 / 找不到资产 ⇒ false）。</summary>
        public static bool LastAppliedOk { get; private set; }
        /// <summary>最近一次 `Apply` 之后从运行时对象**回读**的摘要（日志 / 自检用）。</summary>
        public static string LastAppliedSummary { get; private set; } = "";
        public static int ApplyCount { get; private set; }
        public static bool BaselineCaptured { get { return _baseCaptured; } }

        static UniversalRenderPipelineAsset CurrentAsset()
        {
            return GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        }

        /// <summary>本工程桌面档在 `QualitySettings.names` 里的下标（名字 `PC`；找不到则取末档）。</summary>
        public static int DesktopQualityLevel()
        {
            string[] names = QualitySettings.names;
            if (names != null)
                for (int i = 0; i < names.Length; i++) if (names[i] == "PC") return i;
            int n = names != null ? names.Length : 0;
            return Mathf.Max(0, n - 1);
        }

        static void CaptureBaseline(UniversalRenderPipelineAsset rp)
        {
            if (_baseCaptured || rp == null) return;
            _baseHdr = rp.supportsHDR;
            _baseDepth = rp.supportsCameraDepthTexture;
            _baseMainShadows = rp.supportsMainLightShadows;
            _baseShadowRes = rp.mainLightShadowmapResolution;
            _baseShadowDist = rp.shadowDistance;
            _baseCaptured = true;
        }

        static void ClearAssetDirty(UniversalRenderPipelineAsset rp)
        {
#if UNITY_EDITOR
            try { UnityEditor.EditorUtility.ClearDirty(rp); } catch { }
#endif
        }

        static readonly System.Reflection.PropertyInfo MainShadowsProp =
            typeof(UniversalRenderPipelineAsset).GetProperty("supportsMainLightShadows",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        /// <summary>URP 17 的 `supportsMainLightShadows` 是 public get + **internal set**（资产编辑器专用的开关）；
        /// 原版换资产时这个位随资产走，我们单资产适配只能经反射调那个 setter（它同时维护编辑器 `m_AnyShadowsSupported`）。
        /// 反射不可用时退回写私有序列化字段并出声，⛔ 不静默假称成功。</summary>
        static bool WriteMainLightShadows(UniversalRenderPipelineAsset rp, bool on)
        {
            if (rp.supportsMainLightShadows == on) return false;
            try
            {
                var setter = MainShadowsProp != null ? MainShadowsProp.GetSetMethod(true) : null;
                if (setter != null) setter.Invoke(rp, new object[] { on });
                else
                {
                    var f = typeof(UniversalRenderPipelineAsset).GetField("m_MainLightShadowsSupported",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (f == null)
                    {
                        Debug.LogWarning("[Settings] URP 资产：找不到 `supportsMainLightShadows` 的 setter / 私有字段 ⇒ 主光阴影开关这一项没写进去。");
                        return false;
                    }
                    f.SetValue(rp, on);
                    var fa = typeof(UniversalRenderPipelineAsset).GetField("m_AnyShadowsSupported",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (fa != null) fa.SetValue(rp, rp.supportsMainLightShadows || rp.supportsAdditionalLightShadows);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] URP 资产：写 `supportsMainLightShadows=" + on + "` 失败（主光阴影开关这一项保持原值）："
                               + e.GetType().Name + ": " + e.Message);
                return false;
            }
            return rp.supportsMainLightShadows == on;
        }

        /// <summary>= 原版 `ApplyGraphicsQuality()` 里「按档选渲染配置」这一跳。返回真 = 真写到了运行时对象上。
        /// <para>`force` = 批处理/编辑态下也强制写（自检用；正常调用一律默认 false）。</para></summary>
        public static bool Apply(GameStaticData.EverguildQualitySetting q, bool force = false)
        {
            var rp = CurrentAsset();
            if (rp == null)
            {
                LastAppliedOk = false;
                LastAppliedSummary = "URP 资产取不到（GraphicsSettings.currentRenderPipeline 不是 UniversalRenderPipelineAsset）";
                Debug.LogWarning("[Settings] 画质档应用失败：" + LastAppliedSummary + "（不静默）");
                return false;
            }
            if (Application.isBatchMode && !force && !BatchApplyForTest)
            {
                LastAppliedOk = false;
                LastAppliedSummary = "batch 跳过（不写共享工程资产）";
                return false;
            }

            Tier t = TierOf(q);
            CaptureBaseline(rp);

            // ① 原版 `QualitySettings.SetQualityLevel(d.qualityNumber)`。本工程两档（Mobile/PC）⇒ 桌面档 `PC`。
            //    ⚠️ 这一步在我们工程里是**幂等落到同一档**（基线已是 PC）——原版的档差由下面 ② 的资产字段表达。
            try
            {
                int lvl = DesktopQualityLevel();
                if (QualitySettings.GetQualityLevel() != lvl) QualitySettings.SetQualityLevel(lvl);
            }
            catch (Exception e) { Debug.LogWarning("[Settings] QualitySettings.SetQualityLevel 失败：" + e.GetType().Name + ": " + e.Message); }

            // ② 原版四份 URP 资产的逐档差异字段 → 本工程唯一桌面资产上按真值写。
            bool changed = false;
            if (rp.supportsHDR != t.Hdr) { rp.supportsHDR = t.Hdr; changed = true; }
            if (rp.supportsCameraDepthTexture != t.DepthTexture) { rp.supportsCameraDepthTexture = t.DepthTexture; changed = true; }
            if (rp.mainLightShadowmapResolution != t.ShadowmapResolution) { rp.mainLightShadowmapResolution = t.ShadowmapResolution; changed = true; }
            if (Mathf.Abs(rp.shadowDistance - t.ShadowDistance) > 0.001f) { rp.shadowDistance = t.ShadowDistance; changed = true; }
            bool shadowWriteOk = WriteMainLightShadows(rp, t.MainLightShadows);
            changed |= shadowWriteOk;
            ClearAssetDirty(rp);

            // 回读（判据只认对象上的真值，不认我们传进去的实参）
            LastAppliedOk = true;
            ApplyCount++;
            LastAppliedSummary = q + " → hdr=" + rp.supportsHDR + " depth=" + rp.supportsCameraDepthTexture
                + " mainShadows=" + rp.supportsMainLightShadows + " shadowmap=" + rp.mainLightShadowmapResolution
                + " shadowDistance=" + rp.shadowDistance.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                + " qualityLevel=" + QualitySettings.GetQualityLevel() + " (desktop=" + DesktopQualityLevel() + ")"
                + (changed ? "" : " [已是该档值，无改动]");
            Debug.Log("[Settings] GraphicsQualityRuntime.Apply ⇒ " + LastAppliedSummary);
            return true;
        }

        /// <summary>把首次 `Apply` 之前捕获的工程资产基线写回去（自检/收尾用）。⛔ 不改 `QualitySettings` 档号、不碰 renderScale。</summary>
        public static bool RestoreBaselineForTest()
        {
            var rp = CurrentAsset();
            if (!_baseCaptured || rp == null) { LastAppliedOk = false; LastAppliedSummary = "no-baseline"; return false; }
            rp.supportsHDR = _baseHdr;
            rp.supportsCameraDepthTexture = _baseDepth;
            rp.mainLightShadowmapResolution = _baseShadowRes;
            rp.shadowDistance = _baseShadowDist;
            WriteMainLightShadows(rp, _baseMainShadows);
            ClearAssetDirty(rp);
            LastAppliedOk = false;
            LastAppliedSummary = "已还原基线：hdr=" + rp.supportsHDR + " depth=" + rp.supportsCameraDepthTexture
                + " mainShadows=" + rp.supportsMainLightShadows + " shadowmap=" + rp.mainLightShadowmapResolution
                + " shadowDistance=" + rp.shadowDistance.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            Debug.Log("[Settings] GraphicsQualityRuntime.RestoreBaseline ⇒ " + LastAppliedSummary);
            return true;
        }

        /// <summary>自检用：忘掉已捕获的基线（下一次 `Apply` 重新捕获当前值）。⛔ 不改资产。</summary>
        public static void ResetBaselineForTest()
        {
            _baseCaptured = false;
            LastAppliedOk = false;
            LastAppliedSummary = "";
        }
    }

    // ============================================================ 🆕 2026-12-27（会话449 真机残余 g003_restart）：Awake 默认值快照之后的统一重对齐
    //
    // 真机证据：选「中」→ 关窗（URP 字段/总档/探针当场全对）→ 新进程重启：启动 Post 钩子一开始应用 Medium（日志确有一条），
    //   但随后 `MainMenuRuntime.Awake → GameStaticData.LoadSharedDefaultValues()` 把公共静态格写回出厂值：
    //   `graphicsQuality = Ultra`、`useCombatAutoZoom = false`、`touchInput = false/isMobile`、`notificationsOn = false`、
    //   `cardsTextInHandFormat = Default`、三格音量 = 1（`vsync/FPSLimit` 不写，Post 钩子对它们的应用不会被这次 reset 覆盖）。
    //   `GameStaticData.graphicsQuality` **不只是镜像** —— `SuperSampling.AllowedByQuality/RowVisible`、`MaterialChangerByQuality`、
    //   探针都直接读它 ⇒ g003 里下拉回「超高」、超采样行多出来、再关窗会把 Medium 写回 Ultra（用户设置静默丢失）。
    // 原版 `LoadSharedDefaultValues` 的「默认值快照」语义保留不动（`GameStaticData.cs` 未改）；改为在它之后紧接调用本方法，
    //   从**各自真源**把公共静态格恢复回来：
    //     graphicsQuality      ← `GraphicQuality.Resolved`（Load 读 Prefs / Save 记选定与存档 Apply；见该类 `_resolved`）
    //     MusicVolume/SoundFx/VoiceOvers ← `WarpforgeAudio._music/_fx/_vo`（`ResyncGameStaticMirrors`）
    //     useCombatAutoZoom    ← `AutoZoom.Enabled`（Prefs `AutoZoom` / 存档 Apply）
    //     touchInput / notificationsOn ← `SettingsWindow.GeneralFlags.TouchInput / DisableNotifications`
    //     cardsTextInHandFormat ← `SettingsWindow.TextInHand.Value`（Prefs `CardsTextInHand`；同时确保 CardView 已应用）
    //     useSuperSampling     ← `SuperSampling.Enabled`（镜像；本就不被 LoadShared 写）
    //   ⛔ 不写任何 PlayerPrefs / 存档；不调 mixer/setter；不改 URP 资产（实际渲染由启动 Post 钩子或关窗的 `ApplyGraphicsQualityOnClose`
    //      按恢复后的 `GameStaticData.graphicsQuality` 应用）。纯内存字段恢复，批处理/编辑态安全。
    public static class SettingsStartup
    {
        /// <summary>最近一次 `ResyncAfterDefaults` 是否把 `GameStaticData.graphicsQuality` 从被重置的值恢复回真值（日志/自检用）。</summary>
        public static bool LastGraphicsRestored { get; private set; }
        /// <summary>最近一次 `ResyncAfterDefaults` 是否把音量镜像从被重置的 1 恢复回真值。</summary>
        public static bool LastAudioRestored { get; private set; }

        /// <summary>在 `GameStaticData.LoadSharedDefaultValues()` 之后调用：把各已持久化设置的真值重新同步回 `GameStaticData` 公共格。
        /// 返回是否发生过任一偏差对齐。见上方长注释的真源表。</summary>
        public static bool ResyncAfterDefaults()
        {
            bool gfxChanged = GraphicQuality.ResyncAfterDefaults();
            bool audioChanged = WarpforgeAudio.ResyncGameStaticMirrors();

            bool autoZoom = AutoZoom.Enabled;
            GameStaticData.useCombatAutoZoom = autoZoom;

            bool touch = SettingsWindow.GeneralFlags.TouchInput;
            bool notif = SettingsWindow.GeneralFlags.DisableNotifications;
            GameStaticData.touchInput = touch;
            GameStaticData.notificationsOn = notif;

            int hand = SettingsWindow.TextInHand.Value;       // getter 幂等 Load（Prefs → CardView.SetHandTextFormat）+ 同步镜像
            GameStaticData.cardsTextInHandFormat = (GameStaticData.CardTextsInHandOptions)Mathf.Clamp(hand, 0, 2);

            bool ss = SuperSampling.Enabled;
            GameStaticData.useSuperSampling = ss;

            LastGraphicsRestored = gfxChanged;
            LastAudioRestored = audioChanged;
            Debug.Log("[Settings] ResyncAfterDefaults（MainMenuRuntime.Awake → LoadSharedDefaultValues 之后）：graphicsQuality="
                    + GameStaticData.graphicsQuality + "（resolved=" + GraphicQuality.Resolved + " restored=" + gfxChanged + "）"
                    + "；audioResynced=" + audioChanged + "（" + WarpforgeAudio.Music.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                    + WarpforgeAudio.SoundFx.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                    + WarpforgeAudio.VoiceOver.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "）"
                    + "；useCombatAutoZoom=" + autoZoom + "；touchInput=" + touch + "；notificationsOn=" + notif
                    + "；cardsTextInHandFormat=" + GameStaticData.cardsTextInHandFormat + "；useSuperSampling=" + ss
                    + "；vsync=" + GameStaticData.vsync + "；FPSLimit=" + GameStaticData.FPSLimit
                    + "（LoadSharedDefaultValues 不写 vsync/FPSLimit，未被覆盖；不写盘/不动 mixer/不改 URP 资产）");
            return gfxChanged || audioChanged;
        }
    }
}
