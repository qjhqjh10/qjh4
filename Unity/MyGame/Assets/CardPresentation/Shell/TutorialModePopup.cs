// TutorialModePopup.cs — 主菜单「TUTORIAL」模式卡点开的那扇窗
//   （原版 prefab **`Tutorial Mode Menu`** · 类 **`TutorialModePopup : GameWindow`**）
//
// ============================ 出处（唯一正本）============================
// ① 原版 prefab：`d:/2/新解包资源/assets_full/bundle_menus_assets_all/` 里那个 `Tutorial Mode Menu`
//    （脚本实例 = `MonoBehaviour/MonoBehaviour_-6844287500407552138.json`）。
//    本文件**每一个矩形/字号/图名**都是 2026-10-17 现读出来的，逐条写在各自那一行；
//    取数命令 = `python 工具/menu_dump.py bundle_menus_assets_all "Tutorial Mode Menu" --depth 4 --md`
//    + 同一条命令换成 `"Tutorial Army Select Button"`（名单那一格的模板）。
// ② 原版方法体：`d:/2/tools/decomp_full/TutorialModePopup__{Open,Close,BattleButtonOnClick,
//    ConfigureArmyFilterButtons,SetArmyButtons,ChangeSelectedArmy}.c` ·
//    `TutorialSpecificInfo__Setup.c` · `TutorialArmySelectionButton__Initialize.c` ·
//    `WindowHeaderWithBackButton__Initialize.c`；签名桩在 `d:/2/Warpforge_code/Scripts/Assembly-CSharp/`。
// ③ 关卡数据：6 个 `Demo DeckInfo {UM,Orks,Sautekh,BlackLegion,Aeldari,Leviathan} Tutorial`
//    （4 个在 `bundle_menus_assets_all/MonoBehaviour/`、2 个在 `bundle_duplicateassetisolationso_assets_all/`）
//    + 12 副 `bundle_prebuiltdecks_assets_all/MonoBehaviour/*_Deck0_Tutorial{1..6}_*.json`。
//
// ============================ 窗口参数（逐字段实读）============================
// `type = 1 (Popup)` · `windowsPlacement = 15 (Popup)` · `closeOnESC = 1` · `extraScaleSmallScreen = 1.0`。
// 判据 = `资料/普查产出_1006/A154_A155_窗口档位与缩放.md:361`（那一行就是本窗：`93 | Tutorial Mode Menu |
// TutorialModePopup | 1 | 15 | 1 | 0 | 1 | 1`）。⚠️ 与练习窗不同 —— **那是 1.07，本窗是 1.0**。
//
// ============================ 链路 ============================
// 原版：主菜单那张模式卡的根上挂 `LiveopMenuContainer` + `EverguildButton` → 按 **liveop 事件数据**
//   里的 `drawData.EventComponents[MainWindow]` 开这扇窗（全游戏**唯一**消费 `TutorialEvent` 的窗就是它）。
//   窗里那颗 `Play` 钮才 `MatchMakerManager.StartMatch(…, PlayModes.Tutorial = 4, …)` 进战斗。
// 我们：`Shell/MainMenuRuntime.cs` 的 `OpenMode("tutorial")` 直接建本窗（那张映射在服务端，本地没有
//   ⇒ 入口是**我们接的**，同 A789 的 `draft` 先例）。
// ⚠️ **教程事件那份数据本地任何形态都没有**（随 PlayFab userInfo 下发）⇒ 原版关服时这张卡根本不存在。
//   受影响的**只剩一处**：① 标题栏的字（`WindowHeaderWithBackButton.Initialize` 从事件数据取标签）。
//   🔴 **2026-10-27（B88-E7 · 铁律 5）就地订正**：原来这里还列了「② 各关的副标题/描述（远端词条表）」——
//   **已不成立**：6 关的 `loreLocalizationKey` 与 `…Title` 两条**全在本地官方 13 语言表**里
//   （6/6 命中），现在由 `SubOf`/`DescOf` 逐关查表。
//
// ============================================================ 进教程战斗那一条
// ✅ **2026-10-17（B29）起 `Play` 钮真开局** —— 原版 `TutorialModePopup.BattleButtonOnClick` →
//    `MatchMakerManager.StartMatch(…, playMode: 4 /* PlayModes.Tutorial */, playerDeck: 选中那关的预组牌,
//     enemyDeck: null, …)`。我们这条链**跨场景** ⇒ 走两条静态通道（读一次就清）：
//      `BattleDriver.SetPendingTutorialStage(i)` + `SetPendingPlayMode(GameMode.Tutorial)` → `LoadScene`。
//      ⚠️ 本窗口**只负责「第几关」**；关卡数据 / 两副牌 / 执行器全在 `BattleDriver.BeginTutorial` 里现取。
//
// 🔴 **原文记的「三件缺口」现在是这个状态**（留痕，⛔ 别再照旧话去「补」）：
//   ① **教程关卡执行器** —— ✅ **引擎侧已落地**（`RuleEngine/Core/TutorialScript.cs`：单指针状态机 +
//      玩家动作白名单闸门 + `playerAlwaysWins`/`preventPlayerResign`）；数据源是
//      `Resources/tutorial_stages.json`（6 关 / 79 回合 / 462 动作，全量版）。
//      🔴 **2026-10-18 更正（原来写「动作只接了 `DrawCard`（+ `PlayerChoice` 的空转）、`PlayCard`/`Attack`/
//      `ActiveAbility`/`ChangeToX` 四族还没接」—— 那句**已过期**，铁律 5）**：
//      ① 真正的病根不是「接得少」，是 **执行器在真局里一次都没被驱动**（`PlayScriptedTurn` /
//         `UpdateTurn` / `PermitsPlayerAction` 在 `CardPresentation/` 生产代码里**零调用点**、
//         `Ctx.Tutorial` 从没被读过）⇒ 当时实际是 **0 条**在执行，不是「只接了 DrawCard」；
//         **2026-10-18 已接线**（AI 回合脚本接管 · 玩家回合每帧推一步 · 四个 `BeginTurn` 后跟
//         `SyncTutorialTurn` · 新增 `ContinueTutorialScript()` = 原版「玩家做完 ⇒ 指针 +1」那个口）。
//      ② 六档**已实现**：`PlayCard` / `Attack` / `AttackFreeMode` / `ChangeToRanged` / `ChangeToMelee`；
//         **`ActiveAbility` 教程数据 0 条** ⇒ 只留**桩 + 出声**（原版 `ExecuteAction` 里有它，6 关不用）。
//      ③ 认不出的动作**不执行 + 出声**并记进 `TutorialScript.Unhandled`；⚠️ 「**原版本来就没有**的档」
//         （如 `EndTurn` 73 条 —— 原版 `ExecuteAction` 里根本没有分支 = no-op）另记 `StageActions`
//         ⇒ ⛔ **别把这两本账混读成同一件事**（一本是「我们没做」，一本是「原版就没有」）。
//      🔴 **仍没做的**：教程**表现层**（小提示 / 左右箭头 / 高亮 / 指点光标 / 教学标注 / 跳过钮 /
//         聊天**五档**含 `RadioChat` / 音效 / 督军两拍落场 / 五个 `hide*`）与 **`A939` 胜利脚本 13 条**。
//         🔴 **2026-10-18（A971 第 11 处 · 铁律 5）**：原文写「聊天**三档**」—— **是错的**。
//         判据 = 原版聊天档共 **五** 个：`50 PlayerChat` · `55 PlayerChatBig` · `60 AiChat` ·
//         `65 AiChatBig` · `90 RadioMessage`。同族其余 10 处（`Battle/BattleDriver.cs` 9 +
//         `Battle/UnitChatPanel.cs` 1）已在别的批次改完，本处是全仓最后一处。
//   ② **教程对局规则** —— ✅ **已进引擎**：不洗牌 / 先手照关卡 / 不起换牌阶段 / 起手卡插牌库顶 /
//      起始单位落场 / 初始法力（6 关全 0）/ `playerAlwaysWins`（6 关全 false）逐条照做；
//      参数收在 `GameplayVariables.Tutorial`（`For(GameMode.Tutorial)` 唯一入口）。
//      ⚠️ **还没接的**：`hideCemetery` / `hideCardsLeftInDeck` / `hideLargeCardDisplay` / `hideChat`
//      四条**只到引擎字段**（`ctx.Tutorial.Stage.*`），BattleHud 那一侧还没读它们。
//   ③ **教程那 12 副牌** —— ✅ **数据早就有了**（`tutorial_decks.json`，B9 那批落地的），
//      `BattleDriver.BeginTutorial` 按 `tutorialIndex` 取「那一关的 player/ai 两副」。
//      ⚠️ 那 12 副里有**已知的洞**（原版 id 表没覆盖到的卡号，本地无 id→名 表可补）⇒ 逐条出声、不补不猜。
//
// ============================ 建窗纪律（同族六份逐句对过）============================
// `Create()` 建 `RectTransform` 根 + 写 `sizeDelta`（A218）· 六条窗参逐条赋 · `Open()` 里 `Build()` 打头
// （`PurchasePremiumWindow` 就是漏了 `Build()` ⇒ 窗参六条全绿、树却是空的）· 压暗层走 `MenuDraw.ShadeHit`
// · 窗底走 `MenuDraw.Absorb` · 命中区档严格高于压暗层档。
using System.Collections.Generic;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>`TutorialModePopup : GameWindow` —— **`Tutorial Mode Menu`**（教程模式窗）。
    /// 6 关各一行（左列），右列是选中那一关的说明 + 开战钮。表 = `Rows`。</summary>
    public class TutorialModePopup : GameWindow
    {
        // ============================================================ 队列
        // 🔴 **一条梯子，每层 +1**（同队列「谁盖谁」不可控 —— 透明物按到相机的 3D 距离排，见
        //    `CLAUDE.md` §三 那两条）。本段 **3420–3430 全库未占**（2026-10-17 现扫：全工程 `const int Q*`
        //    取值为 3400–3405 = `DuelPopupWindow` · 3450–3458 = `BattleLogPopup` · 3460–3478 =
        //    `RankedRewardEventWindow` · 其他都在 3420 之外）⇒ 本窗独占这一段，不与既有任何一扇撞档。
        public const int QShade = 3420;   // `Menu Dark Background`（视觉压暗层）——**它的命中区也用这一档**
        const int QBg = 3421;             // `Generic Window Red Background Big`（窗底红板）+ 它的吸收层
        const int QDeck = 3422;           // `Warlod Image`（督军立绘）
        const int QDeck2 = 3423;          // `Warlord Darkening`（压立绘那层）
        const int QArt = 3424;            // `Header Background` · 名单格的横幅底 `Background (1)` · 钮底
        const int QArt1 = 3425;           // `Header Background (1)`（往左伸的尖角）· 名单格的圆底 `Background`
        const int QArt2 = 3426;           // `Header Back Button` · 名单格的 `Highlight`
        const int QArt3 = 3427;           // 名单格的 `BackgroundComplete`
        const int QArt4 = 3428;           // 名单格的 `Icon`（最上一件）
        const int QText = 3429;           // 全部文案
        /// <summary>窗内**命中区**那一档 —— 必须**严格高于** `QShade`（判据 → `MenuDraw.ShadeHit`）。</summary>
        public const int QHit = 3430;

        // ============================================================ 几何（全部照 `menu_dump` 实读，绝对画布 px）
        // ① 压暗层：`Menu Dark Background`（原版 4574.60×2572.36 —— 比屏幕大，四周都溢出）
        const float ShadeL = -1327.30f, ShadeT = -746.18f, ShadeR = 3247.30f, ShadeB = 1826.18f;
        /// <summary>压暗的色 —— 原版 `Image.m_Color = (0,0,0,**0.773**)`（同族窗逐值相同）。</summary>
        public static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.7725490f);

        // ② 窗底红板：`Generic Window Red Background Big`（sprite `UI_Deck_Information_Back` 1100×701 ·
        //    九宫 **(42,363,655,81)** · `Sliced` · `m_PixelsPerUnitMultiplier 0.62`）
        //    实读矩形 -601.28,105.84→2521.28,1028.32（3122.56×922.49）。
        public const float BgL = -601.28f, BgT = 105.84f, BgR = 2521.28f, BgB = 1028.32f;
        public const string ArtPaneBg = "UI_Deck_Information_Back";
        public static readonly Vector4 BgBorder = new Vector4(42f, 363f, 655f, 81f);
        public const float BgTexW = 1100f, BgTexH = 701f;

        // ③ 标题栏：`Header With Back Button`（0,40.87→550,150.42）
        //    🔴 **这是原版那个共用件 `WindowHeaderWithBackButton`**（`TutorialModePopup.header` 字段指的就是它），
        //       同族的 `SkirmishModeEventWindow` / `RankedEventWindowV2` / `Daily Streak Popup` 用的是**同一个 prefab**
        //       ⇒ 三个 plate/返回钮的矩形**逐值相同**。这里**直接复用 `LiveOpsEventWindow` 的公开常量**
        //       （⛔ 不抄第二份数字：CLAUDE.md §三「两处写同一条规则 = 迟早不一致」）。
        //       ⚠️ 唯一的差别 = 本窗的节点叫 `Header With Back Button`，**没有** `Game Mode Icon` 那一件
        //       （实读：它下面只有 `Header Background` / `Header Background (1)` / `Header Back Button`）。
        const float HdrL = LiveOpsEventWindow.HdrL, HdrT = LiveOpsEventWindow.HdrT;
        /// <summary>`Header With Back Button` **自己那一格**（实读 0,40.87→550,150.42 = 550×109.55）。
        /// ⚠️ 它比下面那颗 `Header Background`（到 156.23）**矮** —— 原版就这样（子件可以探出父件的矩形），
        /// ⛔ 别「顺手对齐」成父宽高。</summary>
        const float HdrR = 550f, HdrB = 150.42f;
        const float HdrBgT = LiveOpsEventWindow.HdrBg1T, HdrBgB = LiveOpsEventWindow.HdrBg1B;
        const float HdrBg1L = LiveOpsEventWindow.HdrBg1L, HdrBg1R = LiveOpsEventWindow.HdrBg1R;
        const float HdrBackL = LiveOpsEventWindow.HdrBackL, HdrBackT = LiveOpsEventWindow.HdrBackT;
        const float HdrBackR = LiveOpsEventWindow.HdrBackR, HdrBackB = LiveOpsEventWindow.HdrBackB;
        /// <summary>`Header Background` 的**布局后**宽度 = **550**（原版挂 `ContentSizeFitterMinMax`
        /// `widthMin 550 / widthMax 1250`，内容只有 **491.12** ⇒ **clamp 到下限 550**）。
        /// 判据 = `menu_dump` 那一行 `Header Background 0.00,40.87→550.00,156.23`。
        /// 🔴 **它随标题变长会撑开**（同族遭遇战窗的标题更长 ⇒ 那边是 690.86）——
        /// 我们这行字 = prefab 出厂原文 `Game mode`，与实读那一份同字 ⇒ **550 就是这一态的值**，
        /// ⛔ 别把它当成常量去套别的标题。</summary>
        const float HdrBgR = 550f;
        /// <summary>`Window Title`（实读 155,57.22→430.12,139.87 · 275.12 宽 = `ContentSizeFitter`
        /// 按这行字算出来的）。文案 **`Game mode`** = prefab 出厂 `m_text`
        /// （`MonoBehaviour_-1926919290004399602.json` 那一族同值）。`fontSize 67.55` · `base 36` ·
        /// `auto[18, 67.55]` · `characterSpacing 5` · `hAlign Left`。
        /// 🔴 **原版运行时它会被换掉**：`WindowHeaderWithBackButton.Initialize` 末尾
        /// `titleText.text = LiveOpsAssetUtility.GetLabel(事件数据)` —— **那是教程事件里的标签，
        /// 本地任何形态都没有**（见文件头）⇒ 我们照 prefab 出厂原文印 `Game mode`，并出声一次。</summary>
        const float TitleL = 155f, TitleT = 57.22f, TitleR = 430.12f, TitleB = 139.87f;
        public const string TitleText = "Game mode";

        // ④ `Warlod Image`（410.93,-9.07→1509.07,1089.07，1098.14² · 原版 `sprite = 0` ⇒ 运行时喂）
        //    + 它下面那层 `Warlord Darkening`（489.97,627.87→1430.03,947.80 = 940.05×319.93 ·
        //      `Smooth background square` 32² 九宫 (12,2,12,12) · `Sliced` · `m_Color (0,0,0,0.816)`)
        //    🔴 **两件的矩形与同族遭遇战窗【不同】**（那边是 450.93,-95.07→1549.07,1003.07 /
        //       529.97,418.18→1470.03,975.82）—— 铁律 5·c：一个值 ≠ 全部情况，⛔ 别互推。
        public const float WlL = 410.93f, WlT = -9.07f, WlR = 1509.07f, WlB = 1089.07f;
        public const float WlDarkL = 489.97f, WlDarkT = 627.87f, WlDarkR = 1430.03f, WlDarkB = 947.80f;
        public static readonly Color WlDarkTint = new Color(0f, 0f, 0f, 0.816f);

        // ⑤ `PlayTutorialButton`（1387.83,902.70→1828.17,1023.30 = 440.33×120.60 ·
        //    `UI_Button_Mulligan` 410×124 · **`Simple` + `preserveAspect = 1`**）
        //    + `Button Text`（1403.28,909.70→1812.05,1016.18 · `Play Tutorial` · fs 74.25 · base 12 · auto[10,74.25]）
        public const float PlayL = 1387.83f, PlayT = 902.70f, PlayR = 1828.17f, PlayB = 1023.30f;
        public const float PlayTxL = 1403.28f, PlayTxT = 909.70f, PlayTxR = 1812.05f, PlayTxB = 1016.18f;
        public const string PlayText = "Play Tutorial";

        // ⑥ `TutorialInfo`（1344.25,244.88→1866.17,831.10）+ 里面四行
        //    四条的字号/自适应窗口/对齐**逐条实读**（`Left/Capline` 三条 + `Left/Top` 折行一条）。
        public const float InfoL = 1344.25f, InfoT = 244.88f, InfoR = 1866.17f, InfoB = 831.10f;
        public const float ITiL = 1344.25f, ITiT = 265.04f, ITiR = 1847.20f, ITiB = 370.73f;   // `TutorialTitle`   fs 74.25
        public const float ISuL = 1343.67f, ISuT = 326.52f, ISuR = 1847.77f, ISuB = 457.85f;   // `TutorialSubTitle` fs 54.30
        public const float IWlL = 1344.25f, IWlT = 475.89f, IWlR = 1847.20f, IWlB = 552.94f;   // `TutorialWarlordTitle` fs 54.30
        public const float IDsL = 1344.25f, IDsT = 576.53f, IDsR = 1866.17f, IDsB = 831.10f;   // `TutorialDescription`  fs 40.00

        // ⑦ `Army Selector`（60,244.89→649.68,902.69 = 589.68×657.80 · `ScrollRect` 纵向）
        //      └ `Viewport`（**与父件同矩形** · 挂 `RectMask2D`）
        //          └ `Filters`（`VerticalLayoutGroup` **spacing 7.31** · `align 0`/UpperLeft · pad 全 0 ·
        //                      出厂 **0 高 0 子** —— 6 格全是运行时 `Instantiate` 出来的）
        public const float ArmL = 60f, ArmT = 244.89f, ArmR = 649.68f, ArmB = 902.69f;
        /// <summary>`Filters` 的 `m_Spacing = 7.31`（实读）。**纵向**。</summary>
        public const float ArmGap = 7.31f;
        /// <summary>`Completed Text`（-0.01,129.52→658.33,301.02 · fs 54 · base 12 · auto[10,54] · 居中）。
        /// 原版文案 = `String.Format(词条 "Demo/Tutorial", 已完成数, 总数)`（`TutorialModePopup__Open.c`：
        /// `GetTranslation(…)` → `Concat(完成数, "/", 总关数)` → `Format`）⇒ 词条名在远端，
        /// **我们印的就是那个格式本身**：`Completed: n/6`。</summary>
        public const float CompL = -0.01f, CompT = 129.52f, CompR = 658.33f, CompB = 301.02f;

        // ---- 名单那一格（`Tutorial Army Select Button`，独立 prefab · 根 **589.75×200**）----
        // 几何 = 把实读的**绝对矩形减掉模板根左上角 `(-294.88, 980.00)`**（模板根 pivot(0.5,0.5)、
        // 尺寸 589.75×200，工具把它摆在画布中央 ⇒ 减完就是「相对格左上角」）。
        public const float ItemW = 589.75f, ItemH = 200f;
        /// <summary>格内五层 + 三行字（相对格左上角；括号里是实读的绝对矩形）。
        /// 兄弟序（= 画序，**照原版**）：`Background (1)` → `Background` → `Highlight` →
        /// `BackgroundComplete` → `Icon`。⛔ 别按「谁是底图」的直觉重排。</summary>
        public static readonly PxRect ItemBanner = new PxRect(7.50f, 16.31f, 589.75f, 189.93f);   // `Background (1)`  582.26×173.62
        public static readonly PxRect ItemBack = new PxRect(-5.00f, 5.09f, 191.93f, 202.01f);    // `Background`      196.93×196.92
        public static readonly PxRect ItemHL = new PxRect(-5.00f, 5.09f, 191.93f, 202.01f);      // `Highlight`（与上一件同矩形）
        public static readonly PxRect ItemBar = new PxRect(0.00f, 170.80f, 187.36f, 197.01f);    // `BackgroundComplete` 187.36×26.21
        public static readonly PxRect ItemIcon = new PxRect(-5.00f, 5.09f, 180.41f, 190.51f);    // `Icon`            185.41×185.41
        public static readonly PxRect ItemTi = new PxRect(234.15f, 20.72f, 581.20f, 67.28f);     // `TutorialTitle`   347.05×46.55
        public static readonly PxRect ItemSu = new PxRect(234.16f, 67.28f, 581.20f, 114.91f);    // `TutorialSubTitle` 347.04×47.63
        public static readonly PxRect ItemDone = new PxRect(234.15f, 130.66f, 584.00f, 186.74f); // `TutorialComplete` 349.85×56.08
        /// <summary>格内横幅的色 —— 原版 `Background (1)` 的 `m_Color = (0.423, 0.348, 0.547, 1)`。</summary>
        public static readonly Color ItemBannerTint = new Color(0.423f, 0.348f, 0.547f, 1f);
        /// <summary>进度条的色 —— 原版 `BackgroundComplete` 的 `m_Color = (0, 1, 0.078, 1)`。</summary>
        public static readonly Color ItemBarTint = new Color(0f, 1f, 0.078f, 1f);
        public const string ArtItemBanner = "Tutorial_Background";        // 512×144（下划线：见下方 `Tex` 那一跳的口径）
        public const string ArtItemBack = "UI_Army_Selection_Back";       // 172×172
        /// <summary>🔴 **2026-10-18（A1053）**：这一格里**三颗吃射线的件**（`Background (1)` / `Background` /
        /// `BackgroundComplete`）**自己的** `m_RaycastPadding` —— 原版逐颗实读都是 `(-15,-10,-15,-10)`
        /// （分量序 L,B,R,T · **负 = 外扩**）。另三颗（`TutorialTitle` / `TutorialSubTitle` /
        /// `TutorialComplete`）的 pad 是 `(0,0,0,0)`；`Icon` 与 `Highlight` 不吃射线。
        /// 算式只走公共件 `MenuDraw.PaddedRect`（⛔ 别在这儿再写一遍）；
        /// 口径 → `资料/普查产出_第四会话/普查_全仓命中区与关闭键族.md` §〇-1。</summary>
        static readonly Vector4 ItemPiecePad = new Vector4(-15f, -10f, -15f, -10f);

        /// <summary>`A1053` 用：几颗**已经各自按 `m_RaycastPadding` 修正过**的矩形取并集
        /// （原版「可点区域」就是这个并集 —— 见 `ItemPiecePad` 的注释）。
        /// <para>🆕 **2026-10-19（战斗线 `T16`）**：算法收口到 `MenuDraw.Union`（全工程唯一一份）
        /// —— 本类原来自己抄了一份并集算式，`ChatPanel` / `RankedEventWindow` 也要用同一条规则
        /// ⇒ 按「两处写同一条规则 = 迟早不一致」改成转发。⛔ 别把算式搬回来。</para></summary>
        static PxRect Union(params PxRect[] rs) { return MenuDraw.Union(rs); }
        public const string ArtItemHL = "UI_Army_Selection_Back_Pressed"; // 172×172（出厂 act **F**，选中才开）
        public const string ArtItemBar = "UI_Army_Selection_Back_Progression"; // 48×18 九宫 (20,0,20,0)
        public static readonly Vector4 ItemBarBorder = new Vector4(20f, 0f, 20f, 0f);
        /// <summary>`TutorialComplete` 的文案 —— 原版 prefab 出厂 `m_text = 'Complete!'`，而
        /// `TutorialArmySelectionButton.Initialize` 运行时把它换成**词条** `MainMenu/Tutorial/CompletedItem`
        /// （🔴 **2026-10-27（B88-E7）就地订正**：原文写「那一行是词条，本地没有 ⇒ 照出厂原文印」——
        /// **不成立**：官方 13 语言表里这条**在**：en = `Completed!` / zh = `已完成!`）⇒ 走 <see cref="ItemDoneLabel"/>。
        /// ⚠️ 出厂原文与 en 词条**只差一个字母**（`Complete!` vs `Completed!`）—— 肉眼几乎分不出，
        /// 所以这条**必须由词条取**，⛔ 别再把出厂串当运行时文案。</summary>
        public const string ItemDoneText = "Complete!";   // 仅作出厂原文留痕；运行时文案见 `ItemDoneLabel()`

        // ============================================================ 6 关的表
        /// <summary>6 关 —— **一行一关**，四列都有出处：
        /// <para>· `So` = 原版 `Demo DeckInfo * Tutorial` 的资产名（`TutorialModePopup.decks[6]` 那 6 个）。</para>
        /// <para>· `Idx` = 该 SO 的 `tutorialIndex` 字段（实读：UM 0 · Orks 1 · Sautekh 2 · BlackLegion 3 ·
        ///   Aeldari 4 · Leviathan 5）。⚠️ 它**不是**数组下标 —— 本表已按 `tutorialIndex` 升序排好。</para>
        /// <para>· `Deck` = 该 SO 的 `classicDeck` 指过去的那副预组牌（原版资产名，
        ///   `bundle_prebuiltdecks_assets_all/MonoBehaviour/&lt;Deck&gt;.json`）。</para>
        /// <para>· `Hero` = **督军卡 id**。推导链 = 原版资产名里那个督军短名 → 我们卡表里同阵营的**唯一**一个
        ///   名字含该短名的 `hero` 卡。🟢 **独立交叉验证**：第 0 关推出来是 `UM3 Uriel Ventris`，
        ///   而 prefab 出厂原文写的就是 `Warlord: &lt;color=orange&gt;Uriel Ventris&lt;/color&gt;` —— **逐字吻合**。
        ///   （原版取名的判据 = `DemoDeckInfoSO__GetWarlordName.c` → `classicDeck.DeckHero.GetLocalizedCardName()`，
        ///    即「督军卡自己的名字」——本表这一列就是照这条链取的。）</para>
        /// <para>· `Fac` = 阵营（喂 `Warlord Image` 的立绘 + 名单格的徽记）；取的是**督军卡自己的阵营**
        ///   （= `DeckRuntime.FactionIcon` 的键）。</para>
        /// <para>⚠️ **原版还读两列 `loreLocalizationKey`**（`Demo/UMTutorial` · `Demo/GoffDeckTutorial` ·
        ///   `Demo/SautekhDeckTutorial` · **`Demo/BLTutorial`** · `Demo/AeldariDeckTutorial` ·
        ///   `Demo/LeviathanDeckTutorial`；逐份 SO 的 `loreLocalizationKey` 字段**实读**，见 <see cref="LoreKeys"/>）。
        ///   🔴 **2026-10-27（B88-E7 · 铁律 5）就地订正**：本文原来写「正文在远端 CCD 的词条表里，本地取不到
        ///   ⇒ 只有第 0 关有出厂原文，其余 5 关查不到」——**不成立**：6 关的 `…TutorialTitle` / `…Tutorial`
        ///   **两条全在**本地官方 13 语言表（`Resources/official_loc_13lang.json`，6/6 命中）⇒ `SubOf`/`DescOf`
        ///   现在**逐关查表**（键 = `loreLocalizationKey` 与 `loreLocalizationKey + "Title"`）。</para></summary>
        public struct StageRow
        {
            public string So, Deck, Hero, Fac;
            public int Idx;
        }

        public static readonly StageRow[] Rows =
        {
            new StageRow { So = "Demo DeckInfo UM Tutorial",          Idx = 0, Deck = "Ultramarines_Deck0_Tutorial1_Uriel",     Hero = "UM47",  Fac = "Ultramarines" },
            new StageRow { So = "Demo DeckInfo Orks Tutorial",        Idx = 1, Deck = "Orks_Deck0_Tutorial2_Ghazghkull",         Hero = "GOF28", Fac = "Goff" },
            new StageRow { So = "Demo DeckInfo Sautekh Tutorial",     Idx = 2, Deck = "Sautekh_Deck0_Tutorial3_Zahndrekh",       Hero = "SAU36", Fac = "Sautekh" },
            new StageRow { So = "Demo DeckInfo BlackLegion Tutorial", Idx = 3, Deck = "BlackLegion_Deck0_Tutorial4_Sylar",       Hero = "BL36",  Fac = "BlackLegion" },
            new StageRow { So = "Demo DeckInfo Aeldari Tutorial",     Idx = 4, Deck = "Aeldari_Deck0_Tutorial5_Ghaelyn",         Hero = "ASH3", Fac = "SaimHann" },
            new StageRow { So = "Demo DeckInfo Leviathan Tutorial",   Idx = 5, Deck = "Leviathan_Deck0_Tutorial6_Tervigon",      Hero = "TL34",  Fac = "Leviathan" },
        };

        /// <summary>第 0 关（Ultramarines）的副标题 —— **prefab 出厂原文**（`TutorialSubTitle.m_text`）。
        /// 🔴 **2026-10-27（B88-E7）起它只是「出厂留痕」**：运行时文案走 `SubOf()` → 官方词条
        /// `Demo/UMTutorialTitle`（en 与这条逐字相同），⛔ 别再当唯一来源。</summary>
        public const string Stage1Subtitle = "The Basics";
        /// <summary>第 0 关的描述 —— 同上，prefab 出厂原文（`TutorialDescription.m_text`）；
        /// 运行时走 `DescOf()` → `Demo/UMTutorial`。</summary>
        public const string Stage1Description =
            "Start here! Spar with your Chapter Master to learn the teachings of the Codex before heading out into battle.";
        /// <summary>本地没有那两行字时印什么。🔴 **不许编文案**（铁律 11 第 ① 种：判据是空的）——
        /// 印一个**明确的**占位，不是空格（空格 = 静默失败）。</summary>
        public const string TextMissing = "—";

        // ============================================================ 状态
        /// <summary>选中的关卡（0..5）。原版 `TutorialModePopup._selectedArmy`（+0xc0）——
        /// `Open()` 里调的是 `ChangeSelectedArmy(10)`，而 `10 = CardArmy.Ultramarines`（同
        /// `PurchasePremiumWindow` 那条「`data` 为空时取 10」）⇒ **出厂选中第 0 关**。
        /// `Close()` 里原版把它归 0（`(param_1 + 0xc0) = 0`）—— 那**不是**「选中第 0 关」，
        /// 是 `CardArmy` 的 0 档（无）；我们这支没有那个语义，只把下标复位到 0。</summary>
        public int StageIndex;

        /// <summary>本窗 6 个格节点（自检用）。</summary>
        public readonly List<Transform> StageCells = new List<Transform>();
        /// <summary>取不到的图（一声不吭地少一层是红线 ⇒ 逐张记账，自检那条「图一张都不能少」会带上它）。</summary>
        public readonly List<string> MissingArt = new List<string>();

        /// <summary>最近一次开出来的那扇（自检用）。</summary>
        public static TutorialModePopup LastOpened;

        // ============================================================ 建
        public static TutorialModePopup Create(WindowsManager mgr)
        {
            // 窗口根 = `RectTransform` + `sizeDelta`（A218）。判据 = 原版 prefab 的根 RT：
            // `anchor (0,0)-(1,1)` · `sizeDelta (0,0)` ⇒ **绝对矩形 (0,0)-(1920,1080)**（整屏）。
            // ⚠️ 原版 stretch 拿父（Canvas）尺寸；我们用「重合锚点 + 屏尺寸」表达同一个矩形（锚点不复刻，
            //    见 `MenuDraw.SetPxSize` 那条）。⚠️ 本窗 `extraScaleSmallScreen = 1.0` 且
            //    `WindowsManager.AttachToAnchor` 把窗根写成 `localScale = one` ⇒ 今天是**单位缩放**。
            var go = new GameObject("Tutorial Mode Menu", typeof(RectTransform));
            MenuDraw.SetPxSize(go.transform, LayoutSpace.DesignPxW, LayoutSpace.DesignPxH);
            var win = go.AddComponent<TutorialModePopup>();
            win.type = WindowType.Popup;                 // 实证 type = 1
            win.placement = WindowsPlacement.Popup;      // 实证 windowsPlacement = 15
            win.closeOnEsc = true;                       // 实证 closeOnESC = 1
            win.extraScaleSmallScreen = 1f;              // 实证 1.0（**别抄练习窗那个 1.07**）
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            StageIndex = 0;                 // 原版 `Open()` 末尾 `ChangeSelectedArmy(10)` = Ultramarines = 第 0 关
            Build();
        }

        /// <summary>原版 `Close()` = `GameWindow.Close()` + 把选中项复位（`TutorialModePopup__Close.c`）。
        /// ⚠️ 原版复位的那个 `0` 是 `CardArmy` 的 0 档、**不是**「第 0 关」；照我们的语义只复位下标。</summary>
        public override void Close()
        {
            StageIndex = 0;
            base.Close();
        }

        // ============================================================ 建整棵树
        void Build()
        {
            // 🔴 **2026-10-18（A867 · S1）**：**首句**就把本窗名下的旧滚动区撤掉 —— 下面 `ClearChildren(root)`
            //   把整棵树清掉，而 `BuildArmySelector` 会登记一颗**新**的 `MenuScroll`（`_scroll.Owner = gameObject`）。
            //   ⛔ **兜不住**，所以非补不可（`PointerLayer` 的两道自动清理**都判不出这里已死**）：
            //     · `PruneScrolls` 的 `s == null` —— `MenuScroll` 是**普通 C# 类**（`Shell/MenuScroll.cs`）
            //       ⇒ 节点被销毁**不会**让它变 null ⇒ **恒假**；
            //     · `s.Owner == null` —— `Owner` 指的是**活下来的窗根**（本方法只删**子件**，`transform` 本身还在，
            //       而且我们关窗是 `SetActive(false)`、**不销毁**）⇒ 也**恒假**（`Shell/PointerLayer.cs` 的 `SetActive(false)`）。
            //   ⇒ 少了这一句 = **每重建一次净涨 1 条**，而且旧条目**还能被滚轮命中**（`OnChanged` 指向已销毁的节点）。
            //   ⚠️ **本条与 A867 账上那两扇同形、但不是同一扇**：`Build()` 只有 `Open()` 一个调用者
            //   （`TutorialModePopup.cs`），所以够得着它的**只有「同一实例被再开一次」**这一条路
            //   （`TryOpen` 从 `Closed` 支 ⇒ `Open()`，`Shell/WindowsManager.cs`；生产侧到达它的是
            //    `ShowPreviousWindow` ⑥ 那句 `prev.TryOpen()`，`CardPresentation/Shell/WindowsManager.cs`）—— 判据同 `PracticeModePopup`，未经实跑。
            //   ✅ 形状照抄 `Shell/InboxWindow.cs`。
            PointerLayer.UnregisterOwnedBy(gameObject);
            var root = transform;
            MissingArt.Clear();
            StageCells.Clear();
            MenuDraw.ClearChildren(root);

            BuildBackdrop(root);
            BuildPane(root);
            BuildHeader(root);
            BuildWarlordImage(root);
            BuildInfo(root);
            BuildArmySelector(root);
            BuildCompleted(root);
            BuildPlayButton(root);

            // 🔴 **标题栏那一行字是事件数据喂的**，本地没有（见文件头）⇒ 出声一次，不静默。
            Debug.Log("[Tutorial] `Window Title` 印的是 **prefab 出厂原文** `" + TitleText + "` —— 原版运行时"
                    + "由 `WindowHeaderWithBackButton.Initialize` 按**教程事件数据**里的标签换掉，"
                    + "而那份数据本地任何形态都没有（随 PlayFab userInfo 下发）⇒ 照出厂值印，不编一个标题。");
        }

        void BuildBackdrop(Transform root)
        {
            // ① 整屏压暗（原版 `Menu Dark Background`，rect 比屏大 + `m_Color (0,0,0,0.773)`）
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(ShadeL, ShadeT, ShadeR, ShadeB),
                          "Menu Dark Background", QShade, ShadeColor);
            // ② 点压暗层 = 关窗（原版那颗 `BackgroundCloseButton` 的 `onClick`）。
            //    🔴 档 = **压暗层自己那一档**（`QShade`），且严格 < 窗内命中区档 `QHit` ——
            //      同档时 `ImageQuad` 的世界 z 恒 0，点「Play Tutorial」会被判成点背景直接关窗。
            //      判据 → `MenuDraw.ShadeHit` 的注释 · `LiveOpsEventWindow.BuildBackdrop` 那两句。
            MenuDraw.ShadeHit(root, new PxRect(0f, 0f, 1920f, 1080f), QShade, QHit, () => Close(), "BackdropHit");
        }

        void BuildPane(Transform root)
        {
            // `Generic Window Red Background Big` —— 九宫底板（原版 `Sliced`）。
            // ⚠️ `m_PixelsPerUnitMultiplier = 0.62`：本工程的口径（`MenuDraw.Nine` 的 `borderOutPx`）
            //    在**同族同图**的既有调用点上一律**不传**（`Shell/BoosterInfoPopup.cs` 与
            //    `Shell/BaseOfferPopup.cs` 都是同一张 `UI_Deck_Information_Back` + 同一个九宫 (42,363,655,81)、
            //    都只传 `border`）⇒ 本处照那一份办，保持全工程同一处理。**不是**「算过 ppuMul」。
            MenuDraw.Nine(root, Tex(ArtPaneBg), new PxRect(BgL, BgT, BgR, BgB),
                          BgBorder, BgTexW, BgTexH, QBg, null, true, "Generic Window Red Background Big");
            // 原版那块 `Image` 的 `m_RaycastTarget = 1`、父链上没有点击处理器
            // ⇒ 射线打到窗底**什么都不做**（同族先例 = `PracticeModePopup.Build` 的 `AbsorbHit`、
            //   `BoosterInfoPopup` 的那一条）。⛔ 不加这一层，点窗底会穿到压暗层去**把窗关掉**。
            MenuDraw.Absorb(root, "AbsorbHit", new PxRect(BgL, BgT, BgR, BgB), QShade, QHit);
        }

        /// <summary>`Header With Back Button`（原版共用件 `WindowHeaderWithBackButton` 的一态）。
        /// 三层，**从下到上照原版的兄弟序**：`Header Background` → `Header Background (1)` → `Header Back Button`。
        /// ⚠️ 本窗**没有** `Game Mode Icon` 那一件（遭遇战/排位窗才有）。
        /// 返回钮的链：原版 `WindowHeaderWithBackButton.BackButtonPressed` → 那个 `UnityEvent` 回调
        /// （本窗注册的是 `TutorialModePopup.Close`）⇒ 我们直接 `Close()`。</summary>
        /// <remarks>🔴 **2026-10-17（A866）：四层建法已收口到 `WindowHeader.WithBackButton`**
        /// （全工程 4 扇窗各抄一遍 ⇒ 收成一份）。本窗这一档的**差异**（逐格对照见
        /// `资料/普查产出_1018/S5_A866窗头收口.md` §2）：
        /// · 根名用缺省 `Header With Back Button`；· 标题**走 `FitAfterSpacing`**（字距 → 自适应 → 左对齐）；
        /// · 🔴 **2026-10-18（三扇标题垂直档漏网）起 `TitleVAlign = Capline`**（原文这里写着「**没有 `TitleVAlign`
        ///   那一档**」—— 那句**已过期**，铁律 5）；· 返回钮 = `QuadOnHeader` + **无换图**（`BackSwapArt` 空）；
        /// · 底板 / 尖角 / 返回钮的图都走本窗的 `Tex`（带 `MissingArt` 记账）。</remarks>
        void BuildHeader(Transform root)
        {
            WindowHeader.WithBackButton(root, new WindowHeader.Spec
            {
                RootRect = new PxRect(HdrL, HdrT, HdrR, HdrB),
                PlateRect = new PxRect(HdrL, HdrBgT, HdrBgR, HdrBgB),
                TitleRect = new PxRect(TitleL, TitleT, TitleR, TitleB),
                TitleText = HeaderTitleLabel(),
                TitleMode = WindowHeader.TitleFit.FitAfterSpacing,
                // 自适应那两个量**照本窗原来的写法**（`TitleR - TitleL` / `TitleB - TitleT`）——
                // 别改成 `TitleRect.W/H`：两种写法可能差 1 ulp，而它会静默改自适应结果。
                TitleFitW = TitleR - TitleL, TitleFitH = TitleB - TitleT,
                // 🔴 **2026-10-18（三扇标题垂直档漏网）**：补这一档 —— 原版 `Window Title` 那颗 TMP 是
                //   **`m_VerticalAlignment = 8192`（`Capline`）**（判据：亲读 `bundle_menus_assets_all` 里
                //   **8 颗 `Window Title` 逐颗现读、逐值相同**）；本窗此前没传 ⇒ 落到 `Label` 出厂的
                //   `Middle`，是**真差异**（铁律 11：要做）。写法照 `DailyStreakPopup` 那一处。
                //   ⚠️ `WindowHeader.WithBackButton` 里 `SetVAlign` **排在 `AlignLeft` 之后**（两件事互不
                //   干涉：一个只动横向、一个只动纵向）—— 与 `DailyStreakPopup` 原来的次序逐句相同。
                TitleVAlign = Label.VAlign.Capline,
                WingRect = new PxRect(HdrBg1L, HdrBgT, HdrBg1R, HdrBgB),
                BackRect = new PxRect(HdrBackL, HdrBackT, HdrBackR, HdrBackB),
                BackButtonStyle = WindowHeader.BackStyle.QuadOnHeader,
                BackKeepAspect = true,
                PlateTex = Tex(LiveOpsEventWindow.ArtHeaderBg),
                BackTex = Tex(LiveOpsEventWindow.ArtHeaderBack),
                QPlate = QArt, QWing = QArt1, QTitle = QText, QBack = QArt2, QHit = QHit,
                OnBack = () => Close(),
            });
        }

        /// <summary>`Warlod Image` + `Warlord Darkening`。
        /// 原版那层 `Image` 出厂 **`sprite = 0`**，运行时由 `TutorialModePopup.SetArmyButtons` 喂
        /// `deck.classicDeck.DeckHero.fullHeroSprite`，且 **`Behaviour.set_enabled(图, sprite != null)`**
        /// —— 没有立绘时**整层关掉**（不是留一张空图）。我们照这一条办。</summary>
        void BuildWarlordImage(Transform root)
        {
            var holder = MenuDraw.Node(root, "Warlod Image", new PxRect(WlL, WlT, WlR, WlB));
            var hero = HeroDef(StageIndex);
            var tex = hero != null ? CardArt.Portrait(hero.Id) : null;
            if (tex != null)
            {
                // ⚠️ **原版那件 `m_PreserveAspect = 0`（直接拉满 1098.14²）**，而喂给它的是一张**方形**
                //    立绘；我们手上只有**卡面插图**（竖构图）⇒ 拉满会把人拉变形。
                //    这里 `keepAspect = true`（等比放进框、居中）**是我们挑的**，不是复刻 ——
                //    与同族 `LiveOpsEventWindow.BuildDeckSelection` 那条**逐字同一条处置**。
                MenuDraw.Rect(holder, tex, new PxRect(WlL, WlT, WlR, WlB), "Warlord", QDeck, null, true);
            }
            else
            {
                Debug.Log("[Tutorial] 第 " + (StageIndex + 1) + " 关的督军立绘取不到（"
                        + (hero != null ? hero.Name + " / " + hero.Id : "卡表里没有这张卡")
                        + "）—— `Warlod Image` 那一层**不画**（原版这一档就是 `set_enabled(false)`）");
            }
            MenuDraw.Nine(holder, Tex("Smooth_background_square"),
                          new PxRect(WlDarkL, WlDarkT, WlDarkR, WlDarkB),
                          new Vector4(12f, 2f, 12f, 12f), 32f, 32f,
                          QDeck2, WlDarkTint, true, "Warlord Darkening");
        }

        /// <summary>`TutorialInfo` 那四行。空实现 = 四行字全在。
        /// 判据（谁喂谁）：`TutorialSpecificInfo.Setup(tutorialNumber, deck)`——
        ///   `TutorialTitle` = `ToUpper(词条) + 关号` · `TutorialSubTitle` = `Loc(deck.loreKey + 后缀)` ·
        ///   `TutorialWarlordTitle` = `Format(词条, deck.GetWarlordName())` ·
        ///   `TutorialDescription` = `Loc(deck.loreKey)`（`TutorialSpecificInfo__Setup.c`）。
        /// 🔴 **能算的照原版算式算**（关号那行、督军名那行）· 词条那两行**本地没有** ⇒ 只有第 0 关有
        ///    prefab 出厂原文，其余给占位 + 出声。</summary>
        void BuildInfo(Transform root)
        {
            var info = MenuDraw.Node(root, "TutorialInfo", new PxRect(InfoL, InfoT, InfoR, InfoB));
            // 四条都是 `Left/Capline`（描述那条是 `Left/Top` + 折行）—— 逐条实读
            var t1 = MenuDraw.Text(info, new PxRect(ITiL, ITiT, ITiR, ITiB), StageTitle(StageIndex),
                                   Color.white, "TutorialTitle", 74.25f, QText, face: TmpFont.Face.LatinUi);
            if (t1 != null) { t1.SetAutoFitBox(LayoutSpace.Px(ITiR - ITiL), LayoutSpace.Px(ITiB - ITiT), 10f, 74.25f, 12f); MenuDraw.AlignLeft(t1, new PxRect(ITiL, ITiT, ITiR, ITiB)); }
            var t2 = MenuDraw.Text(info, new PxRect(ISuL, ISuT, ISuR, ISuB), SubOf(StageIndex),
                                   Color.white, "TutorialSubTitle", 54.30f, QText, face: TmpFont.Face.LatinCardBody);
            if (t2 != null) { t2.SetAutoFitBox(LayoutSpace.Px(ISuR - ISuL), LayoutSpace.Px(ISuB - ISuT), 10f, 54.30f, 12f); MenuDraw.AlignLeft(t2, new PxRect(ISuL, ISuT, ISuR, ISuB)); }
            var t3 = MenuDraw.Text(info, new PxRect(IWlL, IWlT, IWlR, IWlB), WarlordLine(StageIndex),
                                   Color.white, "TutorialWarlordTitle", 54.30f, QText, face: TmpFont.Face.LatinCardBody);
            if (t3 != null) { t3.SetAutoFitBox(LayoutSpace.Px(IWlR - IWlL), LayoutSpace.Px(IWlB - IWlT), 10f, 54.30f, 12f); MenuDraw.AlignLeft(t3, new PxRect(IWlL, IWlT, IWlR, IWlB)); }
            // 描述那条：原版 `折行=1` + `Left/Top` ⇒ 给折行宽 + 顶对齐（其余三条都是单行 Capline）
            var t4 = MenuDraw.Text(info, new PxRect(IDsL, IDsT, IDsR, IDsB), DescOf(StageIndex),
                                   Color.white, "TutorialDescription", 40f, QText,
                                   LayoutSpace.Px(IDsR - IDsL), face: TmpFont.Face.LatinCardBody);
            if (t4 != null)
            {
                t4.SetAutoFitBox(LayoutSpace.Px(IDsR - IDsL), LayoutSpace.Px(IDsB - IDsT), 10f, 40f, 12f);
                MenuDraw.SetVAlign(t4, Label.VAlign.Top, new PxRect(IDsL, IDsT, IDsR, IDsB));   // 原版 `Left/Top`
                MenuDraw.AlignLeft(t4, new PxRect(IDsL, IDsT, IDsR, IDsB));
            }
        }

        // ------------------------------------------------------------ 左列：6 关名单（可纵向滚）
        /// <summary>`Army Selector` → `Viewport`(RectMask2D) → `Filters`(VLG)。
        /// ⚠️ 原版 `Filters` 出厂 **0 高 0 子** —— 6 格全是 `ConfigureArmyFilterButtons` 里
        ///    `Instantiate(armySelectionButton, selectArmyAnchor)` 出来的（`TutorialModePopup__ConfigureArmyFilterButtons.c`）；
        ///    模板 = 独立 prefab `Tutorial Army Select Button`（根 589.75×200）。
        ///    我们照同一结构：容器按「6 格 + 5 个 spacing」长开，格逐个建（数量少，不做池化）。</summary>
        Transform _stageContent;
        MenuScroll _scroll;

        void BuildArmySelector(Transform root)
        {
            var sel = MenuDraw.Node(root, "Army Selector", new PxRect(ArmL, ArmT, ArmR, ArmB));
            // 原版 `Viewport` 与父件 **同矩形**（实读 `anchor (0,0)-(1,1)` + `sizeDelta (0,0)`）
            var vp = MenuDraw.Node(sel, "Viewport", new PxRect(ArmL, ArmT, ArmR, ArmB));
            // 🔴 **裁切状态挂在 `Viewport` 这一颗上**（= 原版那个 `RectMask2D`；形状照 A435 阶段 2 的迁移表：
            //    `ChatPanel.ChatTab/Viewport` / `LiveOpsEventWindow` 的 `Army Selector/Viewport` 同款）。
            //    ⚠️ **本窗的 `m_Padding` / `m_Softness` 没读到**（`menu_dump` 只打出字段名、不打值；
            //       本轮两次尝试（按组件 pid 反查宿主 GO）都没拿到）⇒ 按 **0 / 0（硬边）** 处理，
            //       并在报告里挂着待核。⛔ 别当成「读过、确认是 0」。
            var vc = vp.gameObject.AddComponent<ViewportClip>();
            vc.padding = Vector4.zero;
            vc.softness = Vector2Int.zero;
            // 🔴 **2026-10-18（A840 · S1）**：补一句 `CaptureNow()` —— 把**刚写进这个节点的那个矩形**记成基准
            //   （= 框的中心那一帧，口径 → `ViewportClip` 文件头 §①）。🔴 **本处是 RS 清单漏掉的第 7 处**
            //   （`Shell/ViewportClip.cs` 的 `grep -rn "AddComponent<ViewportClip>"` 那份文件头只列了 6 处）⇒ 靠 `grep -rn "AddComponent<ViewportClip>"`
            //   现扫才看得见。⛔ 少了它，这颗视口**逐位回落到旧写法**（实时反推 + `LiveDerivations`）。
            //   ⚠️ **必须在这里调**（`AddComponent` 之后、`RebuildStageCells` 之前）：`MenuDraw.ApplyPxRect` 写矩形时
            //   组件还不存在（那一句的穿透写在 `ApplyPxRect` 尾）—— 同 `ViewportClip.Hang` 里那句
            //   `vc.SetBaseRect(r)` 的位置理由（`CardPresentation/Shell/ViewportClip.cs`）。⛔ 别改成 `OnEnable` 里自动抓（文件头 `CardPresentation/Shell/ViewportClip.cs` 明令）。
            vc.CaptureNow();

            float contentH = Rows.Length * ItemH + (Rows.Length - 1) * ArmGap;   // 6×200 + 5×7.31 = 1236.55
            _scroll = MenuScroll.TopAligned(new PxRect(ArmL, ArmT, ArmR, ArmB), contentH, 50f);   // 原版 `Tutorial Mode Menu/Army Selector` = 50（D_N29）
            _scroll.Owner = gameObject;
            _stageContent = MenuDraw.Node(vp, "Filters", new PxRect(ArmL, ArmT, ArmR, ArmT + contentH));
            _scroll.OnChanged = () => RebuildStageCells(_stageContent);
            PointerLayer.RegisterScroll(_scroll);
            RebuildStageCells(_stageContent);
        }

        void RebuildStageCells(Transform holder)
        {
            StageCells.Clear();
            for (int i = holder.childCount - 1; i >= 0; i--) RewardsWindow.DestroySafe(holder.GetChild(i).gameObject);
            // VLG `align = 0`(UpperLeft) + pad 全 0 ⇒ 第 i 格顶 = 容器顶 + i×(200 + 7.31)
            for (int i = 0; i < Rows.Length; i++)
            {
                float y1 = ArmT + i * (ItemH + ArmGap);
                var rr = _scroll.Shift(new PxRect(ArmL, y1, ArmL + ItemW, y1 + ItemH));
                if (!MenuDraw.VisibleAbove(holder, rr, null)) continue;   // 整格在视口外 ⇒ 连节点一起不建
                StageCells.Add(BuildStageCell(holder, i, rr));
            }
        }

        /// <summary>一格 = 原版 `Tutorial Army Select Button` 的全树（五层图 + 三行字），
        /// 几何 = 模板的绝对矩形减模板根左上角（见 `Item*` 那组常量）。
        /// 🔴 点它 = 原版 `TutorialArmySelectionButton.OnArmySelected` → `selectionMenu.ChangeSelectedArmy(army)`
        ///    ⇒ 换选中关 + 重建名单 + 换右列那一整块。我们照同一件事：`SelectStage(i)`。</summary>
        Transform BuildStageCell(Transform holder, int i, PxRect cell)
        {
            var row = Rows[i];
            bool sel = (i == StageIndex);
            var node = MenuDraw.Node(holder, "Tutorial Army Select Button " + i, cell);

            // ① `Background (1)` —— 那条带阵营色的横幅（现读：**只有第 0 关有出厂原文的图**，见下）
            //    ✅ **2026-10-18 补图（`A865`）**：sprite `Tutorial Background` 512×144 已进
            //       `Resources/Art/ui_menu/Tutorial_Background.png`（由 `工具/import_original_art.py` 的
            //       `MENU_IMAGES` 导入；md5 与解包源 `Art/原版/0_mainmenu/` 那份逐字节同）。
            //    🔴 **常量必须填【落盘名】**：`CardArt.MenuUi(name)` **不做「空格→下划线」转换**
            //       ⇒ 原来写 `"Tutorial Background"`（带空格）会去找盘上不存在的名字、这一层**永远不画**
            //       （同族先例 = `ShopData` 那批，口径见 `import_original_art.py` 的 A544 注）。
            //       ⇒ 已改成 `"Tutorial_Background"`（**这一行才是真正让图出现的改动**）。
            //    ⚠️ 同族另两条老账（未收）：`BaseOfferPopup` 的 `40k_OfferBadge` ·
            //       `RankedRewardEventWindow` 的 `40k_UI_Banner BW`。
            var banner = Tex(ArtItemBanner);
            if (banner != null)
                MenuDraw.Rect(node, banner, InCell(cell, ItemBanner), "Background (1)", QArt, ItemBannerTint);
            else
                MenuDraw.Node(node, "Background (1)", InCell(cell, ItemBanner));

            // ② `Background` —— 圆形阵营底（选中与否都画，常态图）
            MenuDraw.Rect(node, Tex(ArtItemBack), InCell(cell, ItemBack), "Background", QArt1);
            // ③ `Highlight` —— 选中态那一圈（原版 **出厂 `m_IsActive = false`**，选中才 `SetActive(true)`）
            MenuDraw.Rect(node, Tex(ArtItemHL), InCell(cell, ItemHL), "Highlight", QArt2);
            var hl = node.Find("Highlight");
            if (hl != null) hl.gameObject.SetActive(sel);
            // ④ `BackgroundComplete` —— 完成高亮（原版脚本里那个 `completeHighlight` 字段 = 本件**推导**：
            //    它是这棵树上**唯一一件**「完成才亮」形的节点；⚠️ 字段指向的 pid 没读出来 ⇒ 这一条是**按形状认的**，
            //    与下面 `TutorialComplete` **成对** —— `Initialize` 里是**同一句 `SetActive(uVar3)` 关掉两颗**
            //    （`TutorialArmySelectionButton__Initialize.c`：`0x30`(completeHighlight) 与 `0x48`(complete)）。
            //    进度读口 = `CompletedCount` / `DemoData.IsTutorialCompleted`（2026-10-31 `B106_W2` 起有写入方 `BattleDriver.NotifyTutorialStageCompleted`）⇒ 两件按该关**是否已完成**开关。
            //    ⚠️ `Sliced` 九宫 (20,0,20,0)，`m_Color (0,1,0.078,1)`
            MenuDraw.Nine(node, Tex(ArtItemBar), InCell(cell, ItemBar), ItemBarBorder, 48f, 18f,
                          QArt3, ItemBarTint, true, "BackgroundComplete");
            var bar = node.Find("BackgroundComplete");
            if (bar != null) bar.gameObject.SetActive(DemoDataStore.Current.IsTutorialCompleted(i));   // 🆕 2026-10-31（B106_W2 · AUD10 §二 #5）：完成高亮跟着完成位走（原版 `Initialize` 的 `SetActive(uVar3)`）
            // ⑤ `Icon` —— 阵营徽记（原版 `sprite = 0`，运行时喂 `ArmyUtilities.GetArmyIcon(army)`；
            //    我们喂同一批阵营徽记 —— 与 `LiveOpsEventWindow.BuildArmySelector` 同一条处置）
            MenuDraw.Rect(node, Tex(DeckRuntime.FactionIcon(row.Fac)), InCell(cell, ItemIcon), "Icon", QArt4, null, true);

            // 三行字（fs 36 · auto[18,36] · hAlign Left）—— 文案见表头那两条说明
            var a = MenuDraw.Text(node, InCell(cell, ItemTi), StageCellTitle(i), Color.white, "TutorialTitle", 36f, QText, face: TmpFont.Face.LatinUi);
            if (a != null) { a.SetAutoFitBox(LayoutSpace.Px(ItemTi.W), LayoutSpace.Px(ItemTi.H), 18f, 36f, 36f); MenuDraw.AlignLeft(a, InCell(cell, ItemTi)); }
            var b = MenuDraw.Text(node, InCell(cell, ItemSu), SubOf(i), Color.white, "TutorialSubTitle", 36f, QText, face: TmpFont.Face.LatinCardBody);
            if (b != null) { b.SetAutoFitBox(LayoutSpace.Px(ItemSu.W), LayoutSpace.Px(ItemSu.H), 18f, 36f, 36f); MenuDraw.AlignLeft(b, InCell(cell, ItemSu)); }
            var c = MenuDraw.Text(node, InCell(cell, ItemDone), ItemDoneLabel(), Color.white, "TutorialComplete", 36f, QText, face: TmpFont.Face.LatinUi);
            if (c != null)
            {
                c.SetAutoFitBox(LayoutSpace.Px(ItemDone.W), LayoutSpace.Px(ItemDone.H), 18f, 36f, 36f);
                MenuDraw.AlignLeft(c, InCell(cell, ItemDone));
                // 🔴 **`Complete!` 与上面 `BackgroundComplete` 成对**：原版 `Initialize` 里是**同一句
                //    `SetActive(uVar3)`**（`uVar3` = 该关是否已完成）关掉两颗 —— 只关一件就是**偏离**。
                //    进度读口同上一颗（`DemoDataStore`）⇒ 两件**同一判据**开关。
                c.gameObject.SetActive(DemoDataStore.Current.IsTutorialCompleted(i));
            }

            // 命中区：**不换图**（原版那颗 `EverguildButton` 是 `trans = 1` + `target = 0` ⇒ ColorTint 没有目标，
            // 悬停/按下**不改任何贴图**；选中态是上面那颗 `Highlight` 的 `SetActive`）⇒ `target`/`art` 全不传。
            // 🆕 **2026-10-18（A1053）**：**命中区 = 可射线件的并集** —— 原来传的是**整格** `cell`（589.75×200），
            //   而原版那一格吃射线的是 6 颗（三颗带 `(-15,-10,-15,-10)` 外扩的底件 + 三行字，字严格在框内）
            //   ⇒ 并集 = **624.75 × 216.92**（比整格**左右各宽 17.5 / 上下各高 8.46**，因为
            //   `Background` 那件（196.93×196.92）在左边凸出框外 20、`Background (1)` 在右边凸出 15）。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "Tutorial Army Select Button" --depth 4`
            //   （逐颗实读 `pad=(-15,-10,-15,-10)`；**并集(含 pad) = 624.76 × 216.92**）。
            //   ⚠️ 我们画的那 6 件的**尺寸/相对位置与原版逐位相同**（`ItemBanner` 582.26×173.62 ·
            //   `ItemBack` 196.93×196.92 · `ItemBar` 187.36×26.21 · 三行字 347.05×46.55 / 347.04×47.63 /
            //   349.85×56.08 逐个对上）⇒ **直接对这几件取并集**就是原版那个数（⛔ 不写死 624.75 那个字面量）。
            // 🔴🔴 **2026-10-09 就地修（真缺陷，收口自检抓到的 6 条红；铁律 5）**：
            //   下面这一串原来**漏了 `InCell(cell, …)`** —— 那几个 `ItemXxx` 是**格内局部**矩形
            //   （见 `:199-201` 与上面 `本文件`：**画图每一处都套了 `InCell`**），只有命中区没套
            //   ⇒ `hitR` 落在**画布左上角**、与本格毫无交集 ⇒ `MenuDraw.Hit` 连节点都不建
            //   ⇒ **6 关在真游戏里【全部点不动】**（不只是自检红：`SelectStage` 从不被调 ⇒
            //     `SetPendingTutorialStage(StageIndex)` 放进通道的恒是 0）。
            //   ⚠️ 是 `d6c4111`（第六会话收尾那次 `A1053`「命中区 = 可射线件的并集」）改出来的 ——
            //     改前传的是**整格** `cell`（本来就是画布坐标）所以没露。
            //   ✅ 修法 = 逐项套 `InCell`（`InCell` 是平移、`PaddedRect` 是按边扩，**先后不影响结果**）。
            //   📌 上面那段注释里的 **624.76 × 216.92** 是**尺寸**、平移不变 ⇒ 修完照样对。
            var hitR = Union(InCell(cell, MenuDraw.PaddedRect(ItemBanner, ItemPiecePad)),
                             InCell(cell, MenuDraw.PaddedRect(ItemBack, ItemPiecePad)),
                             InCell(cell, MenuDraw.PaddedRect(ItemBar, ItemPiecePad)),
                             InCell(cell, ItemTi), InCell(cell, ItemSu), InCell(cell, ItemDone));
            int idx = i;
            MenuDraw.Hit(node, "Hit", hitR, QHit, () => SelectStage(idx));
            return node;
        }

        /// <summary>`Completed Text`：原版 = `Format(词条, 已完成, 总数)`（`TutorialModePopup__Open.c`）。
        /// 🔴 **2026-10-31（`B106_W2` · `AUD10` §二 #5）就地订正**：原来这里写着「我们数不出已完成、
        /// 一律按 0 印」—— **已不成立**：完成位现在由 `BattleDriver.NotifyTutorialStageCompleted` 写进
        /// `DemoDataStore`（原版写入口是云脚本 `CloudHandle.SetTutorialState` ⇒ P3，本地模拟），读口 = `CompletedCount()`。
        /// 文本仍保持原版格式 `Completed: n/6`（`TutorialModePopup__Open.c` 的 `Format(词条, 已完成, 总数)`）。</summary>
        void BuildCompleted(Transform root)
        {
            // 🔴 **2026-10-09（A1126 · A2 档）**：这一处原来**没传 autosize 实参** ⇒ 固定 54px。
            //   判据 = 原版 `menus ▸ Tutorial Mode Menu ▸ Completed Text`：**`m_enableAutoSizing = 1`** ·
            //   `m_fontSizeMin = **10**` · `m_fontSizeMax = **54**` · `m_fontSizeBase = **12**` · **折行 = 0**。
            //   ⚠️ 本窗刻度 = 原版刻度（同窗 `PlayTutorialButton/Button Text` 那颗传的就是原版原值
            //   `74.25` / `auto[10~74.25]` / `base 12`）⇒ 四格照抄、不换算。
            //   ⚠️ 折行 0 ⇒ `SetAutoFitBox` 内部 `SetWrapWidth` 会**无条件**开成 `Normal` ⇒ 紧跟一句关掉
            //   （同窗 `BuildPlayButton` 那一处同款写法）。
            // 🆕 会话452：文案改走官方词条 `MainMenu/Tutorial/Completed`（en `Completed: {0}` / zh `已完成：{0}`），
            //   实参 = `"{完成数}/{总关数}"`（原版 `TutorialModePopup__Open`：`Format(词条, 已完成 + "/" + 总数)`）。
            //   改前写死英文 `"Completed: " + n + "/6"` ⇒ 中文档里混英文。
            var compLb = MenuDraw.Text(root, new PxRect(CompL, CompT, CompR, CompB),
                          CompletedLabel(CompletedCount(), Rows.Length), Color.white,
                          "Completed Text", 54f, QText, CompR - CompL, 10f, 54f, 12f, face: TmpFont.Face.LatinCardBody);
            if (compLb != null) compLb.SetWrapping(false);          // 原版折行=0（A205：关这一下顺带推版面）
        }

        /// <summary>打过的关数 = `DemoDataStore` 里**已完成**的关数（键口径 = 关号下标 `0..5`，读口 = `DemoData.IsTutorialCompleted`；写入方 = `BattleDriver.NotifyTutorialStageCompleted`）。🔶 自己设计（非原版）：原版进度写云脚本 `CloudHandle.SetTutorialState`，关服后本地模拟 · 调度台 2026-10-31 裁定</summary>
        public static int CompletedCount() { int n = 0; for (int i = 0; i < Rows.Length; i++) if (DemoDataStore.Current.IsTutorialCompleted(i)) n++; return n; }

        /// <summary>`PlayTutorialButton` + `Button Text`。
        /// 原版链：`TutorialModePopup.BattleButtonOnClick` →
        ///   `MatchMakerManager.StartMatch(…, playMode: 4 /* PlayModes.Tutorial */, PlayerBattleData,
        ///    playerDeck: 选中那关的预组牌, enemyDeck: 0 (null), …, 5, …)`（`(iVar1>>0x1f &amp; 2)+4`，
        ///   实参 `iVar1 ≥ 0` ⇒ **恒为 4**）。
        /// 🔴 **我们打不了**（缺口逐条 → 文件头那一节）⇒ 点了**如实出声**，⛔ 不静默、⛔ 不拿普通局冒充。</summary>
        void BuildPlayButton(Transform root)
        {
            var btn = MenuDraw.Node(root, "PlayTutorialButton", new PxRect(PlayL, PlayT, PlayR, PlayB));
            // `UI_Button_Mulligan` 410×124 —— 原版这一格是 **`Simple` + `preserveAspect = 1`** ⇒ `keepAspect`
            MenuDraw.Rect(btn, Tex("UI_Button_Mulligan"), new PxRect(PlayL, PlayT, PlayR, PlayB),
                          "Bg", QArt, null, true);
            // 原版 hAlign = **Center** ⇒ 不调 `Align*`
            // 🔴 **2026-10-18（A1126 · A1 档）**：这一处原来**没传 autosize 实参** ⇒ 固定 74.25px。
            //   判据 = 逐颗现读原版那一颗（`工具/menu_dump.py bundle_menus_assets_all "Tutorial Mode Menu" --depth 8 --md`）：
            //   `PlayTutorialButton/Button Text` = `'Play Tutorial'` · 字号 **74.25** · 基准 **12.0** ·
            //   **`auto[10.0~74.25]`**（`m_enableAutoSizing = 1` · min 10 · max 74.25）· 对齐 `Center/Capline` ·
            //   **折行 = 0**（`m_TextWrappingMode = 0`）· 框 **408.77 × 106.49**（与本文件 `PlayTx*` 四个常量逐位同值）。
            //   ⚠️ 传 `wrapPx` 会**顺带把折行模式开成 `Normal(1)`**（`SetWrapWidth` 无条件写）⇒ 原版这颗是 `0`
            //   ⇒ 紧跟一句 `SetWrapping(false)` 还原自己那一档（成对写法同 A404 / A205 / A34-F4 那一族）。
            //   ⚠️ 顺序：`SetWrapping` 会把版面推下去 ⇒ **在 `Align*` / 量宽之前**（本处不调 `Align*`）。
            // 🆕 会话452：文案改走官方词条 `MainMenu/Tutorial/PlayTutorial`（en `Play Tutorial` / zh `播放教程`）。
            //   改前直接印 prefab 出厂英文 `PlayText` ⇒ 中文档里按钮是英文。
            var playLb = MenuDraw.Text(btn, new PxRect(PlayTxL, PlayTxT, PlayTxR, PlayTxB), PlayLabel(), Color.white,
                                       "Button Text", 74.25f, QText, PlayTxR - PlayTxL, 10f, 74.25f, 12f, face: TmpFont.Face.LatinCardBody);
            if (playLb != null) playLb.SetWrapping(false);
            MenuDraw.Hit(btn, "PlayHit", new PxRect(PlayL, PlayT, PlayR, PlayB), QHit, () => PlayTutorial(),
                         clickCue: WindowSounds.PositiveCue);
        }

        // ============================================================ 交互
        /// <summary>换选中关 —— 原版 `ChangeSelectedArmy(army)`：**只做两件事**
        /// （① 逐格 `Highlight.SetActive(是否是这一档)` ② 把右列那一整块重建）⇒ 我们照做。</summary>
        public void SelectStage(int i)
        {
            if (i < 0 || i >= Rows.Length) { Debug.LogWarning("[Tutorial] 关号越界：" + i); return; }
            if (i == StageIndex) return;                 // 原版 `if (param_2 != _selectedArmy)` 那一句
            StageIndex = i;
            if (_stageContent != null) RebuildStageCells(_stageContent);
            // 右列那两块**重建而不是原地改**（同 `LiveOpsEventWindow.RefreshDeckColumn` 的理由：
            // 立绘 / 关号 / 副标题 / 描述四样都可能整块变）
            var wl = transform.Find("Warlod Image");
            if (wl != null) RewardsWindow.DestroySafe(wl.gameObject);
            BuildWarlordImage(transform);
            var info = transform.Find("TutorialInfo");
            if (info != null) RewardsWindow.DestroySafe(info.gameObject);
            BuildInfo(transform);
            Debug.Log("[Tutorial] 选中第 " + (i + 1) + " 关：" + Rows[i].So + " / " + Rows[i].Deck);
        }

        /// <summary>点 `Play Tutorial` —— **原版这一步真开一局**
        /// （`TutorialModePopup.BattleButtonOnClick` → `MatchMakerManager.StartMatch(…, playMode: 4
        ///  /* PlayModes.Tutorial */, playerDeck: **选中那关的预组牌**, enemyDeck: null, …)`，
        ///  那个 `(iVar1 &gt;&gt; 0x1f &amp; 2) + 4` 在 `iVar1 ≥ 0` 时**恒为 4**）。
        ///
        /// ✅ **2026-10-17（B29）起真的开**：两条静态通道（**读一次就清**）+ 切战场场景。
        /// 触发者只传「**第几关**」——关卡数据 / 两副牌 / 执行器全在 `BattleDriver.BeginTutorial` 里现取。
        ///
        /// 🔴 **取不到数据时那条链会停在原地并出声**（`BeginTutorial` 三处 `LogError` + `return`）——
        ///    ⛔ **它不会退化成「一场普通 bot 局」**：那样玩家会拿到一局「没有教程的教程」。
        /// </summary>
        public void PlayTutorial()
        {
            var row = Rows[StageIndex];
            // 🔴 本窗**只负责「第几关」**（`tutorialIndex`，0..5 —— 原版 `DemoDeckInfoSO.TutorialIndex`）。
            //    两条通道都照 `_pendingPlayMode` / `PrebuiltDecks._pending` 的先例：跨场景、读一次就清。
            BattleDriver.SetPendingTutorialStage(StageIndex);
            BattleDriver.SetPendingPlayMode(GameMode.Tutorial);
            // 战场那一份照原版 `GetBattleArena(army)` 查表（§27 起 `BattleSceneNameFor` 恒为 `Battle`，
            // 「哪一场」由运行时按 `ArenaByArmy.SceneFor(faction)` 取 prefab）。
            var hero = HeroDef(StageIndex);
            string faction = hero != null ? hero.Faction : null;
            var scene = ArenaByArmy.BattleSceneNameFor(faction);
            Debug.Log("[Tutorial] 点 `Play Tutorial`（第 " + (StageIndex + 1) + " 关 `" + row.So + "` / `" + row.Deck
                    + "`）⇒ **真开局**：`tutorialIndex = " + StageIndex + "` 与 `GameMode.Tutorial(4)`"
                    + " 已放进静态通道 ⇒ 切 `" + scene + ".unity`"
                    + "（原版 `TutorialModePopup.BattleButtonOnClick` → `MatchMakerManager.StartMatch(…, 4, …)`）");
            if (Application.isBatchMode) { Debug.Log("[Tutorial] （批处理：不切场景，只记账）"); return; }
            if (!ArenaByArmy.CanLoadScene(scene)) { Debug.LogError("[Tutorial] 战场场景 `" + scene + "` 不在 Build Settings 里（跑一次 `BattleScene.BuildAndSaveScene` 就会登记）⇒ **这一关打不开**；已清掉两条静态通道（`tutorialIndex` / `GameMode.Tutorial`）并弹错误框 —— ⛔ 不把玩家留在窗里毫无提示，也⛔ 不让残留的教程模式号串到下一局"); BattleDriver.ClearPendingBattleChannels(); ErrorPopupWindowController.ShowErrorMessage(CustomError.CantLoadMainMenuObjects); return; } ShellRuntime.LoadSceneWithFade(scene);   // 🆕 2026-10-31（B106_W2 · AUD10 §二 #7）：原来是**裸 `SceneManager.LoadScene`**（场景不在 Build Settings ⇒ 抛异常后玩家停在窗里、无任何提示）⇒ 改走壳的统一入口（`ShellRuntime.cs:205-220`：try/catch + 兜底淡回），与练习 / 遭遇 / 排位同一条口径｜🆕 2026-10-31（`B108_A2` · #7 的**残余**）：载不入 ⇒ **清通道 + 可见错误框**（两条静态通道在上一行已经写进去了，读一次就清 ⇒ 没人读就没人清）
        }

        // ============================================================ 文案
        /// <summary>右列 `TutorialTitle`（关号那一行）—— 原版 = `ToUpper(词条 "Demo/Tutorial") + " 0" + n`，
        /// 出厂原文 `TUTORIAL 01`。**这一档确实带 `ToUpper`**（`TutorialSpecificInfo.Setup` 的算式）；
        /// ⚠️ 名单**格子里**那一行**不带**（不同算式）⇒ 见 `StageCellTitle`。</summary>
        public static string StageTitle(int i) { return Upper(LocOr("Demo/Tutorial", "Tutorial")) + " 0" + (i + 1); }

        /// <summary>名单格里的 `TutorialTitle` —— 原版 = `Loc("Demo/Tutorial") + " 0" + n`（**无 ToUpper**）
        /// ⇒ en 印 `Tutorial 01`、zh 印 `教程 01`（`TutorialArmySelectionButton.Initialize` 那一句）。
        /// 🔴 **2026-10-27（B88-E7）**：原来这一格直接复用 `StageTitle`（= 右列那一档，带 `ToUpper`）
        /// ⇒ 格子上印成 `TUTORIAL 01`，与原版**逐字不同**。</summary>
        public static string StageCellTitle(int i) { return LocOr("Demo/Tutorial", "Tutorial") + " 0" + (i + 1); }

        /// <summary>每关的 `loreLocalizationKey`（**逐份 SO 字段实读**，2026-10-27 B88-E7）：
        /// `bundle_menus_assets_all`（Aeldari / BlackLegion / Leviathan / Sautekh）+
        /// `bundle_duplicateassetisolationso_assets_all`（UM / Orks）里 6 份 `Demo DeckInfo * Tutorial` 的
        /// `loreLocalizationKey` 原值。顺序 = `Rows` 的下标序。
        /// ⚠️ 黑军团那条**不叫** `BlackLegionDeckTutorial`（那份键官方表里没有），真值是 **`Demo/BLTutorial`**。</summary>
        public static readonly string[] LoreKeys =
        {
            "Demo/UMTutorial", "Demo/GoffDeckTutorial", "Demo/SautekhDeckTutorial",
            "Demo/BLTutorial", "Demo/AeldariDeckTutorial", "Demo/LeviathanDeckTutorial",
        };

        /// <summary>`TutorialComplete` 的运行时文案 —— 词条 `MainMenu/Tutorial/CompletedItem`
        /// （en `Completed!` / zh `已完成!`；判据 = `TutorialArmySelectionButton.Initialize`）。</summary>
        public static string ItemDoneLabel() { return LocOr("MainMenu/Tutorial/CompletedItem", "Completed!"); }

        /// <summary>🆕 会话452：`PlayTutorialButton/Button Text` 的运行时文案 —— 官方词条 `MainMenu/Tutorial/PlayTutorial`
        /// （en `Play Tutorial` / zh `播放教程`；prefab 出厂英文 `PlayText` 仅作缺键兜底）。判据 = 原版 prefab 那颗 TMP
        /// 挂的 I2 `Localize` 词条 + 官方 13 语言表同键。</summary>
        public static string PlayLabel() { return LocOr("MainMenu/Tutorial/PlayTutorial", PlayText); }

        /// <summary>🆕 会话452：`Completed Text` 的运行时文案 —— 官方词条 `MainMenu/Tutorial/Completed`
        /// （en `Completed: {0}` / zh `已完成：{0}`），实参 = `完成数 + "/" + 总关数`（原版 `TutorialModePopup__Open`
        /// 的 `string.Format(LocalizationManager.GetTranslation("MainMenu/Tutorial/Completed"), arg)`）。
        /// 缺键/格式串没有 `{0}` ⇒ 回落 prefab 出厂英文格式并出声（同 `WarlordLine` 的写法）。</summary>
        public static string CompletedLabel(int done, int total)
        {
            string fmt = LocOr("MainMenu/Tutorial/Completed", "Completed: {0}");
            string arg = done + "/" + total;
            try { return string.Format(fmt, arg); }
            catch (System.FormatException)
            {
                const string missKey = "fmt:MainMenu/Tutorial/Completed";
                if (!_missingText.Contains(missKey)) { _missingText.Add(missKey); Debug.LogWarning("[Tutorial] 词条 `MainMenu/Tutorial/Completed` 的格式串不合法（" + fmt + "）⇒ 用出厂格式兜底"); }
                return "Completed: " + arg;
            }
        }

        /// <summary>🆕 会话452：`Window Title` 的运行时文案。原版 `header.Initialize(tutorialEvent, …)` 按教程事件词条换标题；
        /// 事件数据离线拿不到，取官方通用词条 `Event_Description/Generic/GameMode`（en `Game mode` 与出厂原文逐字相同 /
        /// zh `游戏模式`）—— 改前中文档里标题恒英文 `Game mode`。</summary>
        public static string HeaderTitleLabel() { return LocOr("Event_Description/Generic/GameMode", TitleText); }

        /// <summary>取一条官方词条；取不到（表里没有）⇒ 用调用方给的**出厂原文**兜底并出声一次。
        /// ⚠️ `Loc.T` 对缺键**返回键名本身** ⇒ 判据是「返回值 == 键」。</summary>
        static string LocOr(string key, string fallback)
        {
            string v = Loc.T(key);
            if (!string.IsNullOrEmpty(v) && v != key) return v;
            MissingKeyOnce(key);
            return fallback;
        }

        static void MissingKeyOnce(string key)
        {
            if (_missingText.Contains(key)) return;
            _missingText.Add(key);
            Debug.LogWarning("[Tutorial] 词条 `" + key + "` **本地取不到** ⇒ 用 prefab 出厂原文兜底（⛔ 不编文案）。");
        }

        /// <summary>`ToUpper` 的等价物 —— 只对**拉丁**串生效（汉字没有大小写，`string.ToUpper` 不改变它，
        /// 但会走一次分配；这里按「有没有 ASCII 小写字母」判，保持与可见结果一致）。</summary>
        static string Upper(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            for (int i = 0; i < s.Length; i++) if (s[i] >= 'a' && s[i] <= 'z') return s.ToUpperInvariant();
            return s;
        }

        /// <summary>副标题。原版 = `Loc(deck.loreLocalizationKey + "Title")`
        /// （`TutorialSpecificInfo__Setup.c` 那一句）—— 🔴 **6 关全在**本地官方表里
        /// （`Demo/UMTutorialTitle` `The Basics` / `Demo/GoffDeckTutorialTitle` `Tides &amp; Mobs` /
        /// `Demo/SautekhDeckTutorialTitle` / `Demo/BLTutorialTitle` / `Demo/AeldariDeckTutorialTitle` /
        /// `Demo/LeviathanDeckTutorialTitle`），查不到才印占位 + 出声。</summary>
        public static string SubOf(int i)
        {
            string key = LoreKeyOf(i);
            if (key == null) { MissingTextOnce(i, "副标题"); return TextMissing; }
            string v = Loc.T(key + "Title");
            if (!string.IsNullOrEmpty(v) && v != key + "Title") return v;
            if (i == 0) return Stage1Subtitle;      // 出厂原文兜底（en 与词条逐字相同）
            MissingTextOnce(i, "副标题");
            return TextMissing;
        }

        /// <summary>描述。原版 = `Loc(deck.loreLocalizationKey)` —— 同上，6 关全在本地官方表里。</summary>
        public static string DescOf(int i)
        {
            string key = LoreKeyOf(i);
            if (key == null) { MissingTextOnce(i, "描述"); return TextMissing; }
            string v = Loc.T(key);
            if (!string.IsNullOrEmpty(v) && v != key) return v;
            if (i == 0) return Stage1Description;   // 出厂原文兜底
            MissingTextOnce(i, "描述");
            return TextMissing;
        }

        /// <summary>第 `i` 关的 `loreLocalizationKey`（越界 ⇒ null）。</summary>
        public static string LoreKeyOf(int i) { return (i >= 0 && i < LoreKeys.Length) ? LoreKeys[i] : null; }

        /// <summary>督军那一行 —— 原版 = `String.Format(Loc("MainMenu/Tutorial/Warlord"), GetWarlordName())`
        /// （`TutorialSpecificInfo__Setup.c`）；词条值 **en = `Warlord: &lt;color=orange&gt;{0}&lt;/color&gt;` ·
        /// zh = `战将：&lt;color=orange&gt;{0}&lt;/color&gt;`**（官方表实读）。
        /// 🔴 **2026-10-27（B88-E7）**：原来在代码里写死英文格式串 ⇒ 中文档下仍印 `Warlord:`（真差异）。
        /// 名字取 `DemoDeckInfoSO.GetWarlordName()` = 督军卡自己的名字（见 `Rows` 那段的推导）。</summary>
        public static string WarlordLine(int i)
        {
            var d = HeroDef(i);
            string nm = d != null ? d.Name : "?";
            string fmt = LocOr("MainMenu/Tutorial/Warlord", "Warlord: <color=orange>{0}</color>");
            try { return string.Format(fmt, nm); }
            catch (System.FormatException)
            {
                // 词条里没有 `{0}` ⇒ 原版那一刻会抛；我们退回出厂格式并出声（⛔ 不静默印半句）。
                Debug.LogWarning("[Tutorial] 词条 `MainMenu/Tutorial/Warlord` 里没有 `{0}` 占位符 ⇒ 用出厂格式兜底");
                return "Warlord: <color=orange>" + nm + "</color>";
            }
        }

        /// <summary>督军卡（`CollectionData.Card` = 引擎卡表）。取不到时出声（红线：不许静默）。</summary>
        public static CardDef HeroDef(int i)
        {
            if (i < 0 || i >= Rows.Length) return null;
            var d = CollectionData.Card(Rows[i].Hero);
            if (d == null && !_missingHero.Contains(Rows[i].Hero))
            {
                _missingHero.Add(Rows[i].Hero);
                Debug.LogWarning("[Tutorial] 卡表里找不到督军 " + Rows[i].Hero + "（第 " + (i + 1) + " 关 "
                               + Rows[i].So + "）—— 立绘与 `Warlord:` 那行会缺");
            }
            return d;
        }
        static readonly List<string> _missingHero = new List<string>();
        static readonly List<string> _missingText = new List<string>();

        static void MissingTextOnce(int i, string what)
        {
            if (_missingText.Contains(i + what)) return;
            _missingText.Add(i + what);
            // 🔴 **2026-10-27（B88-E7 · 铁律 5）**：这条告警原来写「原版客户端连 TextAsset 目录都没有」——
            //   **已过期**：官方 13 语言表早就在本地（`Resources/official_loc_13lang.json`），6 关的
            //   `…TutorialTitle` / `…Tutorial` 六条**全在**。⇒ 现在走到这里只能说明**取表失败**（不是「没有」）。
            Debug.LogWarning("[Tutorial] 第 " + (i + 1) + " 关的**" + what + "文案取不到** —— 词条键 = `"
                    + LoreKeyOf(i) + "`（原版 `TutorialSpecificInfo.Setup` 的 `Loc(...)`）；"
                    + "官方 13 语言表 6/6 命中 ⇒ 走到这里说明**取表失败**，不是「本地没有」"
                    + "⇒ 印占位 `" + TextMissing + "`（⛔ 不编文案）。");
        }

        // ============================================================ 工具
        /// <summary>取图 + **记账**（`MenuDraw.Rect/Nine` 取不到图就 `return null`、一声不吭 ⇒ 整层静默消失）。
        /// 走 `CardArt.MenuUi`（`Resources/Art/{ui_menu,ui_deck,ui}/`）。</summary>
        Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t == null && !MissingArt.Contains(name)) MissingArt.Add(name);
            return t;
        }

        /// <summary>「相对格左上角」的偏移矩形 → 画布坐标。</summary>
        static PxRect InCell(PxRect cell, PxRect off)
        { return new PxRect(cell.x1 + off.x1, cell.y1 + off.y1, cell.x1 + off.x2, cell.y1 + off.y2); }
    }
}
