// DuelPopupWindow.cs — 多人界面那一批 第 4 件之三：**好友挑战弹窗**
//   （原版节点名 `MessagePopupWindowDuel`，**类名 `DuelPopupWindow`**，`GameWindow`）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/聊天窗与挑战弹窗.md` §B（层 × 参数表，15 个 RT）· §B·1（`MessageText` 全文）·
// §C·1（带 Button 的节点 = 要接的交互点）· §D·2/§D·3（谁写文案 / 谁开它）；
// 入口链路 → `资料/普查产出_0927/多人界面_入口与调用.md` §③「好友挑战」那一条。
//
// ---- 🔴 五条判据（读原始 JSON 定的）----
// ① **窗口属性**：`type = 1`(**Popup**) · **`windowsPlacement = 15`(Popup)** · `extraScaleSmallScreen = 1.15` ·
//    `closeOnESC = 1` · `updateNavPanel = 0`。`DuelPopupWindow : GameWindow`（**不是** `GameWindowWithTabs`）。
//    ⚠️ **`extraScaleSmallScreen = 1.15`** —— 逐窗实测，别拿练习窗那个 1.075 或公用的 1.0。
// ② **三个钮挂到哪**（`OnEnable` 里挂，普查 §D）：`skirmishButton` → `OnSkirmishButtonPressed` ·
//    `classicButton` → `OnClassicButtonPressed` · `closeButton` / `closeButtonBackground` → `OnCloseButtonPressed`(= `Close()`)。
// ③ 🔴 **`Button Classic` 的序列化 m_text 是 `Continue`，但运行期显示的是 I2 词条 `MainMenu/GameMode/Classic`**
//    （节点名 `Button Classic`）。原版 prefab 实读（`d:/2/tools/assetripper_out/ExportedProject/Assets/MessagePopupWindowDuel.prefab`）：
//    · `Button Skirmish/Button Text`（GO 1587765826080250）：TMP `m_text: Skirmish` **＋ 同 GO 挂 `I2.Loc.Localize`**
//      `mTerm: MainMenu/GameMode/Skirmish`、`LocalizeOnAwake: 1`、`mLocalizeTargetName: I2.Loc.LocalizeTarget_TextMeshPro_UGUI`；
//    · `Button Classic/Button Text`（GO 1589667821646929）：TMP `m_text: Continue` **＋ 同 GO 挂 `I2.Loc.Localize`**
//      `mTerm: MainMenu/GameMode/Classic`、`LocalizeOnAwake: 1`、同一 TMP_UGUI 目标。
//    原版 `DuelPopupWindow.Open()`/`OnEnable()`（ILSpy `DuelPopupWindow.cs`）只设 MessageText 与按钮可用性，
//    **从不改写两颗 Button Text** ⇒ 激活时由 Localize 把 m_text 换成词条译文。官方 13 语表
//    （`Resources/official_loc_13lang.json`）：Skirmish = Skirmish…/zh「小冲突」；Classic = Classic…/zh「经典」。
//    ⇒ 复刻必须走 `Loc.T("MainMenu/GameMode/Skirmish" | "MainMenu/GameMode/Classic")`；
//      旧口径「原档写 Continue，别改对」只看了 prefab 字面量、漏了同一 GO 上的 Localize，**已作废**（会话453 · N-08c）。
// ④ **`MessageText` 的全文**（原档没被截断，是索引截的）：
//      `Do you want to challenge <b><color=#FCDEBB>Everrookie2</b></color>?`
//    字号 **52.5**、`m_enableAutoSizing = 0`（min18/max72 是**死值**）；⚠️ **闭合标签顺序是反的**
//    （`</b></color>`），原档如此、TMP 容错 —— 照抄。
//    运行期走 `I2.Loc` 的 term **`MainMenu/Chat/ChallengeConfirmation`** + `String.Format(译文, PlayerName)`
//    ⇒ **译文里带 `{0}`**。那句中译文**本地没有**（词条在远端 CCD）⇒ 我们用英文那句当模板，
//    把 `Everrookie2` 换成真的名字 —— **这是我们的选择**，在下面标着。
// ⑤ **`Button Skirmish/Skirmish image` 溢出了按钮框**（按钮高 76、图标 100）—— **原档就是这样**，
//    别把它「夹」回框里。
//
// ---- 三个钮各自要什么 ----
// `Skirmish` / `Classic` 都是**开一局好友对决**（原版 `ChallengeManager` → 各自那个 `IPlayEvent`）——
// 要**对手在线 + 服务器** ⇒ 我们**出声**，不静默。
// 🆕 会话451：两模式钮的点击不再止于一句日志 —— `OnMode` 过 `CanPlay` 后走 `ChallengeManager.HandleDuelModePressed`
//   （原版 `StartChallengeWithUser → OpenDuel → SendPracticeInvitation` 的离线边界口：记录尝试 + `MessageToast` 明示
//   未发出、`State` 保持 `Idle`，不伪造 `InviteSent`）。离线可见性适配 `ApplyOfflineModeButtons` 也在本窗内（见 `Build`）。
using UnityEngine;
using RuleEngine;          // 🆕 2026-10-27（第四批）：`CanPlay` 要 `GameMode`（`RuleEngine/Core/GameplayVariables.cs:32`）

namespace CardPresentation
{
    /// <summary>原版 `DuelPopupWindow`（`MessagePopupWindowDuel`）。</summary>
    public class DuelPopupWindow : GameWindow
    {
        // 队列档：**弹窗必须比页高一档**（`RewardsScene` 有一条断言钉着「弹窗 > 页 > 窗」）——
        // 本窗 3400 段，比社交窗的页（3200+）与聊天窗（3300+）都高。
        public const int QBase = 3400;
        // ⚠️ `public`（2026-10-04 A47 接线批）：自检宿主要拿这两个档核「压暗命中区档 = 压暗层那一档
        //    且严格 < 本窗内容命中区最低档」这条不变量（`MenuDraw.ShadeRuleOk`）。
        // 🔴 **2026-10-08（A220）收窄**：脚本逐常量扫全工程 `.cs` 的**外部代码引用**（限定名
        //    `DuelPopupWindow.<档>`，已剔注释）—— `QPanel` **1 处** · `QHit` **2 处**
        //    （都在 `Editor/MainMenuScene.cs`「好友挑战弹窗」那一段：`MenuDraw.CheckShadeRule` 一条 +
        //    `CheckAbsorbRule` 一条）⇒ 这两个留 `public`；同批一起放宽的 `QBg`/`QContent`/`QText`
        //    **外部 0 处** ⇒ 回 `const`（只有本类自用）。整段理由见 `Shell/BoosterPackOpenWindow.cs` 里那段常量收窄的理由注。
        public const int QPanel = QBase;     // 3400 压暗层（`Menu Dark Background`）自己那一档
        public const int QHit = QBase + 5;   // 3405 窗内命中区的档（关窗钮 + 两颗模式钮；**严格 > `QPanel`**）
        const int QBg = QBase + 1;           // 3401 窗底九宫（`40k_popup`）与钮的底
        const int QContent = QBase + 2;      // 3402 窗内那几件（`Background fill` 平铺 · 钮上的图标）
        const int QText = QBase + 3;         // 3403 文案（`MessageText`、钮上的字）

        public static DuelPopupWindow LastOpened { get; private set; }

        // ---- 真值（§B 那张表，绝对画布像素）----
        // 🔴 **2026-10-05 重取（A88）**：`工具/menu_dump.py` 的 `_child_sizes` 补成**完整 uGUI**之后
        //   （`flexible` + 主轴 `childSize` + `offsetInCell`，判据 = 本地 uGUI 源码
        //   `HorizontalOrVerticalLayoutGroup.cs:186-216`），下面 `Buttons` 那六颗的「跑后值」变了 ——
        //   组内两格各从 350 撑到 **387.70**（`fmul = (775.40−700)/2 = 37.70`），`align=4`(MiddleCenter)
        //   再给每颗 **+18.85** 的 `offsetInCell`（`= (387.70−350)×0.5`）⇒ **组左沿 572.30 + 18.85 = 591.15**。
        //   重取命令：`python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "MessagePopupWindowDuel" --depth 12 --md`
        //   （⚠️ 旧值 610.00… 是 W1/W2 那两版的输出，**已作废**）。
        static readonly PxRect DarkBgR = new PxRect(-1327.30f, -746.18f, 3247.30f, 1826.18f);
        static readonly Color DarkBgTint = new Color(0f, 0f, 0f, 0.7725490f);
        static readonly PxRect WindowR = new PxRect(535f, 245f, 1385f, 675f);
        static readonly PxRect MaskR = new PxRect(545.40f, 254.44f, 1375.13f, 665.20f);
        static readonly PxRect MsgR = new PxRect(575.00f, 363.08f, 1345.00f, 489.81f);
        static readonly PxRect BtnsR = new PxRect(572.30f, 560.00f, 1347.70f, 650.00f);
        static readonly PxRect SkirmishR = new PxRect(591.15f, 567.00f, 941.15f, 643.00f);
        static readonly PxRect SkirmishTxR = new PxRect(693.54f, 573.49f, 928.15f, 636.51f);
        static readonly PxRect SkirmishIcR = new PxRect(599.80f, 553.20f, 699.80f, 653.20f);
        static readonly PxRect ClassicR = new PxRect(978.85f, 567.00f, 1328.85f, 643.00f);
        static readonly PxRect ClassicTxR = new PxRect(1086.95f, 573.49f, 1315.85f, 636.51f);
        static readonly PxRect ClassicIcR = new PxRect(994.50f, 554.10f, 1094.50f, 654.10f);
        static readonly PxRect CloseR = new PxRect(1341.80f, 212.10f, 1416.80f, 287.10f);
        static readonly PxRect CloseIcR = new PxRect(1351.12f, 222.35f, 1407.48f, 276.85f);
        /// <summary>🔴 **2026-10-18（A1053）**：关窗钮那颗 `Icon` 子件（`40k_bt_close`）**自己的**
        /// `m_RaycastPadding`（原版实读 `(-20)⁴`；L,B,R,T · **负 = 外扩**）⇒ 命中区 = 子件矩形外扩 20
        /// = **96.37 × 94.50**（⛔ 不是根矩形 `CloseR` 的 75×75）。
        /// 算式只走 `MenuDraw.PaddedRect`；口径 → `普查_全仓命中区与关闭键族.md` §〇-1。</summary>
        static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);
        /// <summary>两个钮的底图染色：**(0.369,0.894,0.587,1)**（绿）。</summary>
        static readonly Color BtnTint = new Color(0.369f, 0.894f, 0.587f, 1f);
        static readonly Vector4 BtnBorder = new Vector4(234f, 46f, 234f, 46f);

        /// <summary>原档那句的模板（`{0}` = 对手名）。
        /// 🔴 **2026-10-17（`A1756`）起走词条** `MainMenu/Chat/ChallengeConfirmation`
        /// （官方两列 = `Do you want to challenge {0:0}?` / `你想挑战{0:0}吗？`）。
        /// ⚠️ **官方串不带 HTML** ⇒ 以前那层 `<b><color=#FCDEBB>` 已去掉（原版走 I2 词条渲染，本就没有富文本）；
        /// `{0:0}` 里那个 `:0` 对字符串实参**不生效**（`string` 不实现 `IFormattable`，`string.Format` 直接用 `ToString()`）。
        /// 改成**属性**不是 `const`：自检（`Editor/MainMenuScene.cs`）要用**当前语档**的值去拼期望串。</summary>
        public static string MessageFormat { get { return Loc.T("MainMenu/Chat/ChallengeConfirmation"); } }
        /// <summary>原版 `Button Skirmish/Button Text` 的 I2 `mTerm`（运行时译文；en=Skirmish / zh=小冲突）。不是 prefab 出厂字面量本身。</summary>
        public static string SkirmishButtonText { get { return Loc.T("MainMenu/GameMode/Skirmish"); } }
        /// <summary>原版 `Button Classic/Button Text` 的 I2 `mTerm`（运行时译文；en=Classic / zh=经典）。prefab 序列化的 `Continue` 在激活时被 Localize 覆盖。</summary>
        public static string ClassicButtonText { get { return Loc.T("MainMenu/GameMode/Classic"); } }

        public readonly System.Collections.Generic.List<string> MissingArt =
            new System.Collections.Generic.List<string>();

        public string OpponentName { get; private set; }
        public Label MessageLabel { get; private set; }
        public Transform SkirmishHit { get; private set; }
        public Transform ClassicHit { get; private set; }

        Texture2D Art(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            var t = CardArt.MenuUi(n);
            if (t == null && !MissingArt.Contains(n)) MissingArt.Add(n);
            return t;
        }
        static Transform Node(Transform p, string n, PxRect r) { return MenuDraw.Node(p, n, r); }
        ImageQuad Rect(Transform p, string art, PxRect r, string n, int q, Color? tint = null, bool keepAspect = false)
        { return MenuDraw.Rect(p, art == null ? CardArt.Solid() : Art(art), r, n, q, tint, keepAspect); }
        GameObject Nine(Transform p, string art, PxRect r, Vector4 b, string n, int q, Color? tint = null)
        { var t = Art(art); return t == null ? null : MenuDraw.Nine(p, t, r, b, t.width, t.height, q, tint, true, n); }

        // ---------------------------------------------------------- 建

        /// <summary>`opponent` = 被挑战者的名字（原版 `playerDuelData.PlayerName`）。</summary>
        public static DuelPopupWindow Create(WindowsManager mgr, string opponent)
        {
            var go = new GameObject("MessagePopupWindowDuel");
            var win = go.AddComponent<DuelPopupWindow>();
            win.type = WindowType.Popup;                       // 实证 type = 1
            win.placement = WindowsPlacement.Popup;            // 实证 windowsPlacement = 15
            win.closeOnEsc = true;                             // 实证 closeOnESC = 1
            win.extraScaleSmallScreen = 1.15f;                 // 实证 1.15（逐窗不同！）
            win.Manager = mgr;
            win.OpponentName = opponent;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            Build();
        }

        public void Build()
        {
            MenuDraw.ClearChildren(transform);
            MissingArt.Clear();

            // `Menu Dark Background`（纯色 (0,0,0,0.773) + 点外关闭 —— 原版是 `BackgroundCloseButton`，没有 Button 组件）
            var dark = Node(transform, "Menu Dark Background", DarkBgR);
            Rect(dark, null, DarkBgR, "Image", QPanel, DarkBgTint);
            // 🔴 **2026-10-04（A47 接线批）**：收口到公共件 `MenuDraw.ShadeHit`（档 = 压暗层自己那一档
            //   `QPanel` = 3400 < 内容命中区最低档 `QHit` = 3405）。原编码本来就合规矩。
            MenuDraw.ShadeHit(dark, DarkBgR, QPanel, QHit, () => Close(), "CloseHit");

            var win = Node(transform, "Window", WindowR);
            var bg = Node(win, "Generic Popup Background", WindowR);
            Nine(bg, "40k_popup", WindowR, new Vector4(169f, 160f, 169f, 160f), "Image", QBg);
            // 🆕 **2026-10-06（A94）：弹窗面板底图吸收点击**。判据 = 原版 prefab
            //   `MessagePopupWindowDuel > Window > Generic Popup Background` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读）—— 射线打到它自己、
            //   父链上没有点击处理器（关窗那颗 `BackgroundCloseButton` 在压暗层上）⇒ 原版**什么都不做**。
            MenuDraw.Absorb(transform, "AbsorbHit", WindowR, QPanel, QHit);
            // `Mask`（`m_ShowMaskGraphic = 0`）+ `Background fill`（`40k_popup_texture`，原版 **Tiled**）
            var mask = Node(bg, "Mask", MaskR);
            var fillTex = Art("40k_popup_texture");
            if (fillTex != null)
            {
                // 原版 `ppuMul = 2.0`；贴图 128×128（`Sprite/40k_popup_texture.json`：`m_PixelsToUnits = 100`）
                // ⇒ 一格 = **128 ÷ 2 = 64 画布像素**（UGUI `tileWidth = m_Rect.width ÷ (ppu ÷ refPPU × ppuMul)`，
                //    refPPU 默认 100 ⇒ 除数就是 ppuMul）。与另外 5 处同一张图的 `FillTilePx = 64` 同值。
                // 🔴 **2026-10-03 订正**：这里原来传 `69.12f`，注释算的是「128/(100×2) = 0.64 世界单位 ×108」
                //    —— 那 0.64 是把 UGUI 的 `pixelsPerUnit`（= ppu ÷ refPPU = 100/100 = **1**）当成了 100
                //    （1 画布单位 = 1 设计像素，不该再折一道）⇒ 偏大 8%；而 `ImageQuad.PixelsPerUnit`
                //    当时也错写成 100 ⇒ 再偏大 8%。两个 8% **叠**在一起，渲出来是 **74.65 px**（= 64 × 1.08²）。
                //    现在两处都归位。⚠️ 这条与 `ImageQuad.PixelsPerUnit` 的改动是**同一次**：
                //    只改常量、留着 69.12 ⇒ 这一格**仍偏大 8%**（判据值是 64）。
                MenuDraw.Tiled(mask, fillTex, MaskR, 64f, QContent, "Background fill");
            }

            // `MessageText`：52.5px · Center/Middle · 折行 1（min18/max72 是死值 ⇒ 不传 autoMin）
            MessageLabel = MenuDraw.TextBox(win, MsgR, string.Format(MessageFormat, OpponentName ?? ""),
                                            Color.white, "MessageText", 52.5f, 0f, QText, face: TmpFont.Face.LatinCardBody);

            var btns = Node(win, "Buttons", BtnsR);
            DuelButton(btns, "Button Skirmish", "Skirmish image", "40k_gamemode_icon_skirmish",
                       SkirmishR, SkirmishTxR, SkirmishIcR, SkirmishButtonText, () => OnMode("Skirmish"),
                       null);   // 原版空 cue + `useDefault=1` ⇒ 默认 `ButtonClick`（`AUD` §三 B13）
            SkirmishHit = btns.Find("Button Skirmish/Hit");
            DuelButton(btns, "Button Classic", "Classic Image", "40k_gamemode_icon_classic",
                       ClassicR, ClassicTxR, ClassicIcR, ClassicButtonText, () => OnMode("Classic"),
                       WindowSounds.PositiveCue);
            ClassicHit = btns.Find("Button Classic/Hit");

            // ---- 🆕 2026-10-25（`N5`）：**模式钮的可用性闸** = 原版 `ConfigureButtonEvent` ----
            //   判据（逐句）：`EverguildButton buttonToConfigure, IPlayEvent playEvent` ⇒
            //     `go.SetActive(playEvent.IsActive());` + `button.SoftDisable(playEvent.GetEventDeck() == null);`
            //   （`out_il2csharp/Assembly-CSharp/DuelPopupWindow.cs:108-116`；调用点 = 同文件 `Open():104-105`）
            //   ⇒ **不在活动期的模式钮整颗藏起来**（连图标带文字），活动期但**没有活动卡组**的钮**变灰但仍可点**
            //   （`SoftDisable` 的语义 —— 我们 `WindowButton.SetSoftDisabled` 同款）。
            //   ⚠️ 原版这里**没有 null 判据**（`playEvent.IsActive()` 直接调）⇒ 取不到活动时原版会 NPE；
            //   我们按「取不到 ⇒ 藏」兜底（不崩，且与原版「不在期就藏」的观感一致），并出声。
            //   数据源 = 我们的本地活动目录（`SkirmishEventWindow.HasActiveSkirmishEvent` 是**真判据**：
            //   扫 `LiveOpsLocalCatalog` 的 FastMode 表 + `IsInPeriod`）—— 现读本机 **FastMode 表 = 0 条、
            //   13 份活动 SO 只有 Parent/Scoring/Premium 三类** ⇒ 判据为 false ⇒ **两颗都藏**。
            //   `Classic` 那一侧：原版取的是 `gameModes.GetActiveEvent()`（排位事件）；本地**没有排位事件表**
            //   ⇒ 恒 false（⛔ 不是写死：数据侧一旦有排位事件，把这里换成同一条 `HasActive…` 判据即可）。
            bool skirmishActive = SkirmishEventWindow.HasActiveSkirmishEvent;
            const bool classicActive = false;      // 见上：本地无排位事件表
            ConfigureModeButton(btns.Find("Button Skirmish"), skirmishActive);
            ConfigureModeButton(btns.Find("Button Classic"), classicActive);
            Debug.Log("[Duel] 模式钮可用性闸（原版 `ConfigureButtonEvent`）：Skirmish = " + skirmishActive
                    + "（`SkirmishEventWindow.HasActiveSkirmishEvent`）· Classic = " + classicActive
                    + "（本地无排位事件表）⇒ **不在活动期的钮整颗藏起来**；"
                    + "两钮另按「没有活动卡组」走 `SoftDisabled`（原版 `GetEventDeck() == null`）——"
                    + "**离线两颗都藏是原版口径，不是 bug**。");
            // 🔶 自己设计（非原版 · 仅离线入口适配，会话451）：上面是原版口径 ⇒ 本机无在期活动表时两钮都藏、都灰，
            //   好友/聊天/成员三个入口点进来的「好友挑战」窗就永远没有可点的模式钮。离线没有活动目录也没有传输层，
            //   所以在本窗内（不是某个调用方私下重绑）把两钮显式放开为可点入口；点击仍先过原版 `CanPlay` 闸，
            //   过了只给 `ChallengeManager.HandleDuelModePressed` 的离线边界（不假装发出邀约）。
            ApplyOfflineModeButtons();

            // 右上那颗绿圆钮 = **关闭钮**（节点名没写 Close，图标是关闭 ⇒ 普查 §B 判为 closeButton）
            // 🔴🔴 **2026-10-18（A1149 第一半）圆底盘【挂点】归真**（本件 = 第九会话 P7）：
            //   改前圆底盘画在一颗**自造子件 `Image`** 上、而 `Generic Rounded Button Green` 是颗**裸节点**；
            //   原版那颗 `Image` **就长在根节点自己身上**（无独立子件名）。
            //   判据（逐字段直读）= `python -I d:/tmp/wf_b4probe/pa.py bundle_menus_assets_all
            //   "MessagePopupWindowDuel" 8`：根 `Generic Rounded Button Green` **自己带 `Image`**
            //   （下面只列了它一行、子件只有 `Icon`）：`UI_Button_Round_background` · `m_Type=0`(Simple) ·
            //   **`m_PreserveAspect=1`** · `m_RaycastTarget=0` · 矩形 **75.00×75.00**；
            //   贴图 `m_Rect` = **237×237 正方** ⇒ 实绘 **75×75**（框本身即正方）。
            //   ⇒ 照兄弟窗先例 `Shell/InboxWindow.cs` / `Shell/ChatPanel.cs` 的形状
            //   （`Rect` 画在根节点上、图取不到才退回 `Node`）。矩形与 `keepAspect` **改前就是对的**。
            var closeBase = Rect(win, "UI_Button_Round_background", CloseR,
                                 "Generic Rounded Button Green", QBg, null, true);
            var close = closeBase != null ? closeBase.transform
                                          : Node(win, "Generic Rounded Button Green", CloseR);
            var closeIconQ = Rect(close, "40k_bt_close", CloseIcR, "Icon", QContent, null, true);
            // 🆕 **2026-10-18（A1058 · 第六会话批 2）**：**原来这一颗根本没传 `target`**
            //   ⇒ `WindowButton.Bind` 从不被调用 ⇒ **悬停/按下零反馈**（原版是 `SpriteSwap`）。
            //   原版那层 = **子件 `Icon`**（`40k_bt_close`），⛔ 不是圆底盘
            //   （改前它挂在一颗自造子件 `Image` 上，本件已归真到根节点 `Generic Rounded Button Green` 自己）。
            //   判据（原版 prefab 亲读）=
            //   `python -I d:/tmp/wf_hit/rcunion.py bundle_menus_assets_all "MessagePopupWindowDuel" --depth 6`：
            //   根 `Generic Rounded Button Green` 那颗 `EverguildButton` 的
            //   **`m_TargetGraphic` = pid-3860365021630950560**；解该 pid ⇒ **所属 GO 名 = `Icon`**、
            //   贴图 pid `6553861554683527146` → `40k_bt_close`（`d:/4/_tmp_view/sprite_pids_ALL.json`）；
            //   根自己那颗 `UI_Button_Round_background` 带 **`m_RaycastTarget=0`**。
            //   ⚠️ `art` 传**常态图名** ⇒ `Bind` 自己推高亮 `40k_bt_close_hover`（原版 `m_SpriteState.m_HighlightedSprite`）
            //   与按下 `40k_bt_close_pressed`（`PressedNames` 表）。
            // 🆕 **2026-10-18（A1053 · 第六会话批 2）**：**命中区**归真值 —— 原版根那颗
            //   `UI_Button_Round_background` 带 `m_RaycastTarget = 0`（不吃射线），吃射线的只有子件 `Icon`
            //   （56.37×54.50）按 `(-20)⁴` 外扩 ⇒ **96.37 × 94.50**；改前传根矩形（75×75）⇒ 每边小 10.7/9.8。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "MessagePopupWindowDuel"
            //   --depth 6 --substr "Rounded Button Green"`（实读 `96.37 x 94.50`）。
            MenuDraw.Hit(close, "Hit", MenuDraw.PaddedRect(CloseIcR, ClosePad),
                         QHit, () => Close(), closeIconQ, "40k_bt_close",
                         clickCue: WindowSounds.DefaultCloseCue);

            if (MissingArt.Count > 0)
                Debug.LogWarning("[Duel] ⚠️ 有 " + MissingArt.Count + " 张图取不到（**这些件没画**）："
                                 + string.Join("、", MissingArt.ToArray()));
        }

        /// <summary>一个模式钮：底 `40K_button`（绿）+ 文案 + **溢出的**模式图标（判据 ⑤）。</summary>
        /// <summary>= 原版 `DuelPopupWindow.ConfigureButtonEvent(EverguildButton buttonToConfigure, IPlayEvent playEvent)`：
        /// `go.SetActive(playEvent.IsActive())` + `button.SoftDisable(playEvent.GetEventDeck() == null)`
        /// （`out_il2csharp/Assembly-CSharp/DuelPopupWindow.cs:108-116`；调用点 = 同文件 `Open():104-105`）。
        /// <para>⚠️ 我们的数据侧**没有「活动卡组」**这一层（原版 `GetEventDeck()` 返回 `CardDeck`）⇒ 恒按 null 处理
        /// ⇒ 两钮都 `SoftDisabled`（变灰但仍可点 —— 与原版「活动在期、但活动卡组还没配好」那一档同观感）。</para>
        /// <para>⚠️ 原版 `ConfigureButtonEvent` **没有 null 判据**（`playEvent.IsActive()` 直接调）⇒ 取不到活动时原版会 NPE；
        /// 我们由调用方先把「取不到」折成 `active = false`（= 藏），⛔ 不崩也不静默（`Build()` 里有出声）。</para></summary>
        void ConfigureModeButton(Transform node, bool active)
        {
            if (node == null)
            {
                Debug.LogWarning("[Duel] 取不到模式钮节点 ⇒ 可用性闸作用不到它身上（如实出声）。");
                return;
            }
            node.gameObject.SetActive(active);              // = 原版 `go.SetActive(playEvent.IsActive())`
            // `WindowButton` 挂在**命中区那颗子件**上（`Button X/Hit`，见 `DuelButton` 的命中区注释）⇒ 子树里找。
            var wb = node.GetComponentInChildren<WindowButton>(true);
            if (wb != null) wb.SetSoftDisabled(true);      // = 原版 `GetEventDeck() == null`
            else Debug.LogWarning("[Duel] 模式钮上没挂 `WindowButton` ⇒ `SoftDisable` 那一步落空（如实出声）。");
        }

        /// <summary>🔶 自己设计（非原版 · 仅离线入口适配，会话451）：把被原版「不在活动期 ⇒ 整颗藏 / 无活动卡组 ⇒ 灰」
        /// 藏掉的两颗模式钮在离线重新放开为**可点入口** —— 节点置活 + `WindowButton.SetSoftDisabled(false)`。
        /// <para>⛔ 不重绑 `onClick`：两钮自己的回调（`DuelButton` 里 `() =&gt; OnMode("Skirmish"|"Classic")`）就是唯一路径，
        /// 谁开这扇窗（`ChallengeManager.OpenStartChallengeWindow`、`Create + Open`、真鼠标、自检）都走同一条
        /// `OnMode → CanPlay → ChallengeManager.HandleDuelModePressed`。幂等；`Build` 末尾自动调一次。</para></summary>
        public void ApplyOfflineModeButtons()
        {
            var btns = transform.Find("Window/Buttons");
            if (btns == null)
            {
                Debug.LogWarning("[Duel] 离线适配：找不到 `Window/Buttons` ⇒ 两模式钮保持原版闸（离线会都藏）。");
                return;
            }
            OfflineReachable(btns.Find("Button Skirmish"), "Button Skirmish");
            OfflineReachable(btns.Find("Button Classic"), "Button Classic");
        }

        static void OfflineReachable(Transform node, string nodeName)
        {
            if (node == null) { Debug.LogWarning("[Duel] 离线适配：缺模式钮节点 `" + nodeName + "` ⇒ 接不上入口。"); return; }
            if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);
            var wb = node.GetComponentInChildren<WindowButton>(true);
            if (wb != null) wb.SetSoftDisabled(false);
            else Debug.LogWarning("[Duel] 离线适配：`" + nodeName + "` 上没有 `WindowButton` ⇒ 点不动（真鼠标仍到不了离线边界口）。");
        }

        void DuelButton(Transform parent, string name, string iconName, string icon, PxRect r, PxRect txR,
                        PxRect icR, string text, System.Action onClick, string clickCue)
        {
            var b = Node(parent, name, r);
            Nine(b, "40K_button", r, BtnBorder, "Image", QBg, BtnTint);
            // 🆕 **2026-10-12（A336③）**：`…/Buttons/Generic UI Button/Button Text` 实读
            //    = `fs 38.0 · auto[12~38] · base **12.0**`（判据 = 全库 `'Skirmish'`/`'Continue'` 里
            //    与 `12~38` 这个窗口配对的 4 颗 —— `fs=38 auto[12~38] base=12` ×4；另一族
            //    `fs=38 auto[18~38] base=36` ×8 **不是本窗**）。上限 = 标称 ⇒ A333 本来就对。
            MenuDraw.TextBox(b, txR, text, Color.white, "Button Text", 38f, 12f, QText, 38f, 12f, face: TmpFont.Face.LatinCardBody);
            Rect(b, icon, icR, iconName, QContent, null, true);
            // 🆕 **2026-10-18（A1053）**：**命中区 = 可射线件的并集** —— 原版这颗钮的子树里
            //   底 `40K_button`（350×76）与**溢出的模式图标**（100×100）**两颗都 `RT=1`**：
            //   图标比按钮上下各凸 13.8 ⇒ 并集 = **350 × 100**（⛔ 不是按钮那 76 高）。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "MessagePopupWindowDuel"
            //   --depth 8 --substr "Button Skirmish"`（实读 `350.00 x 100.00`）；
            //   ⚠️ 我们画的那两颗与它**逐位同矩形**（`SkirmishR` 350×76 · `SkirmishIcR` 100×100 且相对偏移 −13.8 相同）
            //   ⇒ 直接取「按钮的 x 两边 + 图标的 y 两边」就是并集。
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B13）**：原版
            //   `MessagePopupWindowDuel/Window/Buttons/Button Skirmish` = 空 cue + `useDefault=1` ⇒ **默认**；
            //   `Button Classic` = **`ButtonClick Positive`**。改前两颗都传了 Positive（Skirmish 响错）。
            MenuDraw.Hit(b, "Hit", new PxRect(r.x1, icR.y1, r.x2, icR.y2), QHit, onClick,
                         clickCue: clickCue);
        }

        /// <summary>= 原版 `DuelPopupWindow.CanPlay(IPlayEvent playEvent)`（**逐句**，判据
        /// `out_cpp2il_dev_ilspy/DuelPopupWindow.cs:187-204`）：
        /// ① `playEvent == null` ⇒ 走不到「能打」那一支；② 取**该模式的卡组**（`GetDeckForGameMode(playEvent)`），
        /// 拿得到 ⇒ `true`；③ 拿不到 ⇒ `UIMessageController.ShowError("MainMenu/General/DontHaveDeckForGameMode", true)`
        /// 并 `false`（原版这一句的文本就是我们那句「没有这个模式的卡组」词条，官方表现读命中）。
        /// <para>⚠️ **本地等价物**：原版那个 `GetDeckForGameMode` 读的是**服务器上的玩家卡组**（P3）；
        /// 我们这边「某模式有没有卡组」= **预组卡组表**（`PrebuiltDecks.All` 里 `gameMode` 匹配且 `complete` 的）
        /// —— 本仓的模式卡组本来就只从预组数据来（见 `Shell/PrebuiltDecks.cs` 文件头）。</para>
        /// <para>🔴 **2026-10-28（B89-E16c）就地订正（铁律 5）**：本段原文写「原版错误那一步是内联错误条，**我们没有那套组件** ⇒ 交给 `ErrorPopupWindowController.ShowError`」——**两句都错**：① 我们有那套组件（`Shell/MessageToast.cs` = `UIMessageController` 的宿主，判据 → 该文件头 ②③，`DeckRuntime.SayError` 早在用）；
        /// ② 模态消息弹窗（`WindowsManager.ShowPopUp`，**必须点一下**）**不是** `UIMessageController` 的等价物 —— 原版那条横幅**自己消失** ⇒ 现在走 `MessageToast.ShowError`（红档、5 条轮转）。</para></summary>
        static bool CanPlay(GameMode mode)
        {
            var all = PrebuiltDecks.All;
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i];
                if (d != null && d.complete && d.gameMode == (int)mode) return true;
            }
            MessageToast.ShowError("MainMenu/General/DontHaveDeckForGameMode", true);   // B89-E16c：通道 = `UIMessageController` 横幅（原版 `DuelPopupWindow__CanPlay.c:24`；⛔ 不是模态弹窗）
            return false;
        }

        /// <summary>原版 `OnSkirmishButtonPressed` / `OnClassicButtonPressed` —— 两个方法**逐行同构**，
        /// 只差取的那个 `IPlayEvent`（普查 §③「好友挑战」那一条）。它们要的是**对手在线 + 服务器**。
        /// <para>🔴 **2026-10-27（第四批 · E9d · 账 134）**：两个方法的第一句都是 `if (CanPlay(activeEvent))`
        /// （`DuelPopupWindow.cs:163` / `:177`）—— 我们原来**没有这道闸** ⇒ 没卡组也照弹「要服务器」。
        /// 现在补上：`CanPlay` 为假 ⇒ 只弹「没有这个模式的卡组」、不再往下走。</para>
        /// <para>🆕 **会话451（收口「点了只打日志」）**：过闸之后原版走
        /// `ChallengeManager.StartChallengeWithUser → OpenDuel → SendPracticeInvitation`（要求对手在线 + PlayFab 私聊 + 服务器匹配）。
        /// 离线没有传输层 ⇒ 唯一的落点 = <see cref="ChallengeManager.HandleDuelModePressed"/>（🔶 离线边界口）：
        /// 记下 `LastDuelBoundary/Mode/Opponent/PlayerId` → `MessageToast` 明示未发出 → 返回 false；**不改 `State`**（不置假 `InviteSent`）。
        /// 两模式钮的 `onClick` 就是 `DuelButton` 绑定的本方法 ⇒ 这里才是生产路径；`ChallengeManager` 不再从外面重绑按钮。</para></summary>
        void OnMode(string mode)
        {
            var gm = mode == "Skirmish" ? GameMode.Skirmish : GameMode.Classic;
            if (!CanPlay(gm)) return;          // 原版两条 `OnXxxButtonPressed` 的第一句：缺卡组 ⇒ 官方横幅 DontHaveDeckForGameMode
            ChallengeManager.HandleDuelModePressed(mode, OpponentName, PlayerId);   // 🔶 离线边界（见上）；原版在线 = StartChallengeWithUser
        }

        // ============================================================ 自检口（B89-E16d 追加在类尾；⛔ 生产路径别调）
        /// <summary>`CanPlay` 的公开转发 —— 让 Editor 宿主能**造出**「没这个模式的卡组」那一支（传一个没有卡组的模式值）。
        /// <para>为什么要有这一口：`CanPlay` 是 private static，而 Editor 是**另一个程序集**
        /// （`Assembly-CSharp-Editor`）⇒ 不加这一口就**断不了**「错误走的是横幅、不是模态窗」这条 ——
        /// 那正是 B89-E16c 修的那个通道误用（原版 `DuelPopupWindow__CanPlay.c:24` = `UIMessageController.ShowError`）。</para></summary>
        public static bool CanPlayForTest(RuleEngine.GameMode mode) { return CanPlay(mode); }

        // ============================================================ 原版 `ChallengeManager.OpenStartChallengeWindow(PlayerDuelPopUpData)`
        //  🆕 2026-10-28（`B93_N6` · 账 `日常_奖励:51`）—— **追加在类尾**（⛔ 不插进已有成员之间：
        //  `Create` 在 :118、`Build` 在 :150 一带，账按行号引用它们）。
        //
        //  判据（🥇 三源同读，2026-10-28）：
        //   · `decomp_full/ChallengeManager__OpenStartChallengeWindow.c:1-18` 全文 =
        //     ① `SingletonBehaviour<WindowsManager>.Instance`（为 0 ⇒ 走 `FUN_1803f47a0` = **抛 NRE**）；
        //     ② `WindowsManager.OpenWindow(instance, *(this+0x20) /*duelPopup*/, data, 0, 0, 0)`
        //        —— 后三个实参 = 编译期默认值 `closeAll: false` / `options: default`；
        //   · `cpp2il/out_cpp2il_dev_ilspy/ChallengeManager.cs:62-67` 同体（两个局部变量 + 一句调用）；
        //   · 参数类型 `PlayerDuelPopUpData`（`il2cpp_out/dump.cs:78639`）**只有两个只读字段**
        //     `PlayerName(+0x10)` / `PlayerId(+0x18)`，构造 `(string playerName, string playerId)`。
        //
        //  🔴 **为什么落到本文件而不是 `Shell/ChallengeManager.cs`**：原版这个方法在 `ChallengeManager` 上，
        //     但它的**全部内容**就是「把这扇窗开出来」；本仓那扇窗的建法（`Create` + 尺寸/放置属性）在
        //     本文件里 ⇒ 同名同流程的落点放这里，`ChallengeManager` 那一份（`Shell/ChallengeManager.cs:243`
        //     的 `OpenStartChallengeWindow(string, WindowsManager)`）**是旧路径**：
        //     ⚠️ 它走 `Create` + `win.Open()`，**绕过了 `WindowsManager.OpenWindow`** ⇒ 那扇窗不进
        //     `openWindows`、不成为 `currentWindow`（`WindowsManager.cs:290-355`）⇒ `GetOpenWindow<DuelPopupWindow>()`
        //     取不到它、`closeAll` 也关不掉它。**接线建议**（那份文件不归本代理）：
        //     让 `ChallengeManager.OpenStartChallengeWindow` 转调本方法。

        /// <summary>原版 `PlayerDuelPopUpData`（`dump.cs:78639`，**只有两个只读字段**）。
        /// <para>⛔ 本仓**没有**这个类型（`grep PlayerDuelPopUpData` 在 `Assets/` 里 0 命中）⇒ 按原版字段名落一个
        /// 只读等价物；字段名与构造实参顺序**逐字照抄**（`(playerName, playerId)`）。</para></summary>
        public struct DuelPopUpData
        {
            /// <summary>原版 `<PlayerName>k__BackingField`（`+0x10`）—— 那扇窗**唯一真正吃**的一格
            /// （`MessageText` 的 `{0}`）。</summary>
            public string PlayerName;
            /// <summary>原版 `<PlayerId>k__BackingField`（`+0x18`）。今天**零消费者**（我们的开局面走
            /// `Net.NetMatchmaking`，那是 P2P、按地址连，不按 PlayFab id）⇒ **照原版留着这一格**，
            /// ⛔ 别因为「用不上」删掉（铁律 11：只有先后、不分做不做）。</summary>
            public string PlayerId;

            public DuelPopUpData(string playerName, string playerId) { PlayerName = playerName; PlayerId = playerId; }
        }

        /// <summary>那扇窗带进来的 `PlayerId`（原版 `PlayerDuelPopUpData.PlayerId`；`null` = 调用方没给）。
        /// ⚠️ 追加在类尾（同上面那条理由）。</summary>
        public string PlayerId { get; private set; }

        /// <summary>≡ 原版 **`ChallengeManager.OpenStartChallengeWindow(PlayerDuelPopUpData playerDuelPopUpData)`**。
        /// <para>逐句：① 取 `WindowsManager` 单例（原版为 null ⇒ NRE；我们**出声 + 返回 null**，不崩）；
        /// ② `WindowsManager.OpenWindow(win, data, closeAll: false)` —— **必须走这一口**
        /// （它才登记 `openWindows` / `currentWindow` 并调 `TryOpen(data)`；见上面那段）。</para>
        /// <para>@return 开出来的那扇窗；`null` = 没开成（已出声）。</para></summary>
        public static DuelPopupWindow OpenStartChallengeWindow(WindowsManager mgr, DuelPopUpData data)
        {
            var wm = mgr != null ? mgr : WindowsManager.Get();
            if (wm == null)
            {
                Debug.LogError("[Duel] `OpenStartChallengeWindow`：取不到 `WindowsManager` 单例"
                             + "（原版这一跳走 `FUN_1803f47a0` = **抛 NRE**）⇒ 不开窗");
                return null;
            }
            var win = Create(wm, data.PlayerName);
            if (win == null)
            {
                Debug.LogError("[Duel] `OpenStartChallengeWindow`：`DuelPopupWindow.Create` 返回 null ⇒ 不开窗");
                return null;
            }
            win.PlayerId = data.PlayerId;
            // = 原版那一句 `WindowsManager.OpenWindow(instance, duelPopup, playerDuelPopUpData, 0, 0, 0)`
            //   （`closeAll: false` 是编译期默认值 ⇒ 显式写出来，⛔ 别照「开窗就关全场」猜成 true）
            wm.OpenWindow(win, data, false);
            Debug.Log("[Duel] 开出「好友挑战」弹窗（对手 = " + (data.PlayerName ?? "<空>") + " · id = "
                    + (data.PlayerId ?? "<空>") + "）= 原版 `ChallengeManager.OpenStartChallengeWindow` 那两句");
            return win;
        }
    }
}
