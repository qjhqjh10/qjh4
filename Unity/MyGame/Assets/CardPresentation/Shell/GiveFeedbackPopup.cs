// GiveFeedbackPopup.cs — 原版 **`GiveFeedbackMenuDemo`**
// （prefab 根 `Give Feedback Popup menu` · 反馈问卷整窗：标题 + 副标题 + 4 段问卷（长滚动）+ 自由文本框 + 提交/关闭）
//
// ============================ 出处（唯一判据，全部本地现读）============================
// · prefab 树 / 矩形 / 组件 / 文字档位（2026-10-17 现读，可复跑）：
//     `python -I -X utf8 d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "Give Feedback Popup menu" --depth 8`
//   根 = `bundle_menus_assets_all/GameObject/Give Feedback Popup menu.json`，
//   根 MB = `MonoBehaviour_5403621168596701646.json`（窗参逐字段实读）：
//     `type = 1`(Popup) · `windowsPlacement = 15`(Popup) · `closeOnESC = 1` · `updateNavPanel = 0` ·
//     `extraScaleSmallScreen = 1.0` · `openSound` / `closeSound` = 空 PPtr · `useDefaultCloseSoundIfNull = 1`
//   字段实读：`submitButton` / `closeButton` 两个 PPtr · `thanksForFeedbackKey = Demo/FeedbackSurvey/OnSubmitMessage`
//   · `thanksPopupButtonKey = Demo/Feedback/CloseThanksPopup` · `onCloseKey = Demo/FeedbackSurvey/BeforeClose`。
//   `Menu Dark Background/BackgroundCloseButton.window = 0` ⇒ **点暗底不关窗**。
// · 行为（第一权威 = 反编译 `d:/2/tools/decomp_full/GiveFeedbackMenuDemo__*.c`）：
//   · `Awake`：`GetComponentsInChildren<...>(true)`，把全部问卷题组件收进数组（`+0xC8`）。
//   · `Start`：`submitButton.onClick += Submit` · `closeButton.onClick += Close` · **出厂 `submit.interactable = 0`**。
//   · `Open`：**先看 `PlayerDataManager` 的「已提交过」标记（`+0x39`）⇒ 真则直接 `Close()`**；否则
//     `GameWindow.Open()` → 逐题 `Reset()`（虚表 `0x188`）并挂 `OnAnswer` → 首次进来置「已展示」标记。
//   · `OnAnswer`：`submitButton.interactable = 所有题都答了`（`Enumerable.All`）。
//   · `Submit`：`submit.interactable = 0` → 收答案 → 组装 payload → `ShowPopUp(thanksForFeedbackKey,
//     thanksPopupButtonKey)` → `GameAnalytics.SendFeedbackEvent` → 置「已提交」标记 → `UploadOnlineDemoData`
//     → `GameWindow.Close()`。
//   · `Close`：若**还有必答题没答** ⇒ `ShowPopUp(onCloseKey, …)` 询问（我们这一档没有两颗钮的确认回调，
//     如实标注）；否则 `GameWindow.Close()`。
// · 本地数据缺口（🔴 **2026-10-19（本批 · 铁律 5）就地订正 —— 原文说「整族缺失」，已过期**）：
//   原文（保留痕迹）：「`Demo/FeedbackSurvey/*` 那 24+ 条词条**不在**
//   `Resources/official_loc_13lang.json`（9447 键，`grep FeedbackSurvey` = **0**）……
//   ⇒ 问卷正文只有题干的英文 `m_text` + 答案的 mTerm 键名；中文/英文答案文案本地都没有。」
//   **现核（2026-10-19）**：当前官方 13 语言表（10,862 键）里 `Demo/FeedbackSurvey/*` **67 条**
//   （题干 + 选项，zh/en 两列都非空；例 `S1Q1` = `Your age group:` / `你的年龄段：`）。
//   本窗引用的 **74 条** `Demo/*` / `MenuDeck/*` 词条 **74/74 全部命中**（脚本逐条核对过）。
//   ⇒ 问卷正文**一律走 `Loc.T`**（`Loc.T` 在 zh/en 两档的最后一级就是这张官方全表，见 `Core/Loc.cs`）；
//   取不到时才显示**键名** + `LogWarning`（⛔ 不自译、不编文案 —— 本窗 `Term()` 是唯一入口）。
//
// ============================ 我们侧的对位（逐件写清，不冒充原版）============================
// · **入口**：原版有代码调用点（`FeedbackButton__OpenFeedbackMenu.c`），但主菜单 `Feedback Button`
//   出厂 `m_IsActive = false`、`feedbackMenu` 字段全库 0 命中 ⇒ **这个 build 里没有活入口**。
//   ⇒ 本窗**建好并注册**（`WindowsManager.OpenGiveFeedback`），**不伪造入口**（与 `TutorialMessagePopup` 同口径）。
// · **问卷结构**：4 个 `Section` / 16 道题（7 道多选 + 9 道 1–5 评分）/ **41 颗多选钮 + 9×5 = 45 颗评分钮**；
//   `Questions container` 高 **6426.93**（`Scroll Rect` 视口只有 673.64 高 ⇒ 必须滚动）。
//   滚动走全壳唯一一份 `MenuScroll`（纵向 · `m_MovementType = 1 Elastic` · `m_Inertia = 1` ·
//   `m_Elasticity = 0.1` · `m_DecelerationRate = 0.135`，prefab 实读）。
// · **文字输入**：🔴 **2026-10-17（第四十八会话 · `N48③`）就地订正（铁律 5）** —— 原文写
//   「工程没有 IME/键盘输入层」**已过期**：`Shell/PointerLayer.cs` 早有壳级输入
//   （`BeginText / TypeChar / Backspace / EndText`，卡名筛选 / `Import Deck Popup` / 改名都在用）。
//   ⇒ 两处文本框（`Free feedback/Input field` 与三道开放题）**已接**；开放题**参与必答判定**。
//   ⚠️ 能力边界（如实标）：`PointerLayer` 是**纯字符流**（`onTextInput` + Backspace + Enter/Esc），
//   **没有**光标 / 选区 / 拖选 / 多行编辑 —— 原版是 `TMP_InputField`。⛔ 别宣称「和原版一样能编辑」。
// · **`Free feedback`**：prefab 出厂 `m_IsActive = false`（旧版单行反馈面板），照建、整颗关着。
// · **提交**：`Submit()` 做完整的本地校验与交互；原版 `UploadOnlineDemoData` → PlayFab **上报仍未实现**
//   （本地没有后端，⛔ 不发送、不假装已上报官方）。
//   🔶 自己设计（非原版）：本地校验通过后把本次作答落到 SaveCenter `_ours_FeedbackSubmissions`
//   （只留最近 20 次，`uploaded=false` / `status="local_only_not_uploaded"`，见文件末尾 `FeedbackLocalStore`）。
//   落盘不可用或失败 ⇒ 只留在本进程内存并出声，⛔ 不抛进 UI；随后照原版弹「感谢」消息窗 + `Close()`（UI 流程不变）。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `GiveFeedbackMenuDemo`（`GameWindow` 子类）—— **反馈问卷整窗**。
    /// <para>🆕 **2026-10-19（本批 · `N48②`）**：问卷词条（题干 + 选项）**一律走 `Loc.T`** ——
    /// 官方 13 语言表里 `Demo/FeedbackSurvey/*` **67 条全在**（本窗引用的 74 条 74/74 命中）；
    /// 取不到 ⇒ 显示**键名** + 出声一次（⛔ 不自译、不编文案）。</para>
    /// <para>🔴 **入口缺口**：原版这个 build 里 `Feedback Button` 出厂关着、`feedbackMenu` 字段 0 命中
    /// ⇒ 本窗只提供「怎么开」，不伪造调用点。</para></summary>
    public class GiveFeedbackPopup : GameWindow
    {
        // ============================================================ 队列档（自成一档 · 3440–3449）
        // ⚠️ 层带不许与别的窗重叠（现扫 `Shell/*.cs` 的 `const int Q*`；相邻带 = 3430–3439 / 3458）。
        public const int QShade = 3440,      // `Menu Dark Background`
                         QPanel = 3441,      // `Generic Popup Background`
                         QFill = 3442,       // `Generic Popup Background/Mask/Background fill`
                         QText = 3443,       // 标题 / 副标题 / 框内文案
                         QRow = 3444,        // 问卷行（复选框 / 评分钮）
                         QButton = 3445;     // 提交 / 关闭
        public const int QHit = 3449;

        // ============================================================ 几何（dump 现读 · 1920×1080 画布 px）
        public const string RootName = "Give Feedback Popup menu";

        public static readonly PxRect DarkR = new PxRect(-1327.30f, -778.50f, 3247.30f, 1793.80f);
        public static readonly PxRect WindowR = new PxRect(-155.50f, 38.60f, 2075.50f, 975.70f);
        public static readonly PxRect PanelR = new PxRect(38.00f, 38.60f, 1863.00f, 1035.50f);     // 1824.95×996.86
        public static readonly PxRect MaskR = new PxRect(48.40f, 48.00f, 1853.10f, 1025.70f);      // 1804.68×977.62
        public static readonly PxRect TitleR = new PxRect(105.10f, 75.20f, 1710.90f, 153.10f);
        public static readonly PxRect SubtitleR = new PxRect(105.10f, 153.10f, 1710.90f, 193.30f);
        public static readonly PxRect SubmitR = new PxRect(720.60f, 909.20f, 1198.90f, 984.20f);
        public static readonly PxRect SubmitTextR = new PxRect(733.30f, 908.60f, 1185.60f, 983.60f);
        public static readonly PxRect CloseR = new PxRect(1816.50f, 10.70f, 1891.50f, 85.70f);
        public static readonly PxRect CloseIconR = new PxRect(1825.80f, 21.00f, 1882.20f, 75.50f);
        /// <summary>`Free feedback`：**出厂 `m_IsActive = false`**（整颗关着）。</summary>
        public static readonly PxRect FreeR = new PxRect(293.80f, 640.60f, 1626.20f, 870.60f);
        public static readonly PxRect InputR = new PxRect(400.50f, 640.60f, 1519.50f, 893.30f);
        public static readonly PxRect InputTextR = new PxRect(410.50f, 647.60f, 1509.50f, 887.30f);
        public static readonly PxRect InputTitleR = new PxRect(400.50f, 579.70f, 1519.50f, 640.60f);
        public static readonly PxRect CounterR = new PxRect(1407.90f, 603.20f, 1519.50f, 640.60f);
        public static readonly PxRect ScrollR = new PxRect(70.90f, 211.60f, 1836.40f, 885.30f);    // 1765.5×673.64
        public static readonly PxRect ContentR = new PxRect(86.40f, 211.60f, 1831.40f, 6638.60f);  // 1745×6426.93

        public static readonly Color ShadeTint = new Color(0f, 0f, 0f, 0.7725490f);
        /// <summary>`Submit button` 的 `Image.m_Color` 实读 `(0.369, 0.894, 0.587, 1)`。</summary>
        public static readonly Color SubmitTint = new Color(0.369f, 0.894f, 0.587f, 1f);
        /// <summary>`Input field` 的 `Image.m_Color` 实读 alpha `0.5725490`。</summary>
        public static readonly Color InputTint = new Color(1f, 1f, 1f, 0.5725490f);
        /// <summary>开放题 `Text Area` 的 `Image.m_Color` 实读 `(0.286, 0.965, 0.686, 1)`。</summary>
        public static readonly Color OpenAreaTint = new Color(0.286f, 0.965f, 0.686f, 1f);

        // 图（prefab 实读 / 已导入 `Resources/Art/ui_menu|ui|ui_deck`）
        public const string ArtPanel = "40k_popup";
        public const float PanelTexW = 359f, PanelTexH = 336f;
        public static readonly Vector4 PanelBorder = new Vector4(169f, 160f, 169f, 160f);
        public const string ArtFill = "40k_popup_texture";
        public const string ArtButton = "40K_button";
        public const float BtnTexW = 489f, BtnTexH = 107f;
        public static readonly Vector4 BtnBorder = new Vector4(234f, 46f, 234f, 46f);
        public const string ArtCloseRound = "UI_Button_Round_background";
        public const string ArtCloseIcon = "40k_bt_close";
        public const string ArtInputBg = "InputFieldBackground";
        public const string ArtDropdownBg = "40K_dropdown_bg";
        public const string ArtCheck = "40K_settings_icon_checkmark";
        public const string ArtScore = "Feedback_Scoring_Button";

        // ✅ 已复刻（2026-11-04 · B141-W34 · 5-03 · 判据 = `Assets/Give Feedback Popup menu.prefab` 的
        //   `Checkbox`/`Checkbox (n)` 41 颗 `EverguildToggle` 逐颗实读：`m_Transition = 1`(ColorTint) ·
        //   `m_TargetGraphic` = 子件 `Toggle` 的 Image（`40K_dropdown_bg`，`m_Color = 白`）· `toggle.graphic` = `CheckMark`。
        //   ⚠️ **`CheckMark` 不在色偏名单里**（原版只染 `m_TargetGraphic` 那一颗）⇒ 我们只染 `Toggle` 底、不染勾。
        //   ⚠️ 41 颗**逐值相同**（四态 + 禁用色逐字一致，一次扫全）。
        //   🔴 禁用色那一格：prefab 存的是 `m_DisabledColor.a = 0.5019608`，但这 41 颗 **`colorTintGreyOnDisable = 1`
        //   + `colorTintGreyOnDisableAlpha = 1.0`** ⇒ 原版 `EverguildButton.Awake` / `SetUpButtonColors` 会把
        //   `m_DisabledColor.a` **重写成 1.0** 再 `set_colors`（判据 → `WindowButton.DisabledKeyNow`）⇒ 这里直接写**成品值 a=1**。
        public static readonly Color CheckNormal = new Color(0.28627452f, 0.9647059f, 0.6862745f, 1f);
        public static readonly Color CheckHover = new Color(0.29214135f, 0.9528302f, 0.6816804f, 1f);
        public static readonly Color CheckPressed = new Color(0.30584726f, 0.8207547f, 0.61052626f, 1f);
        public static readonly Color CheckSelected = new Color(0.2901961f, 0.9529412f, 0.68235296f, 1f);
        public static readonly Color CheckDisabled = new Color(0.78431374f, 0.78431374f, 0.78431374f, 1f);

        // 文字档位（prefab 逐颗实读）
        public const float TitleFont = 50f, TitleFontMin = 4f, TitleFontMax = 50f, TitleFontBase = 36f;
        public const float SubtitleFont = 42.45f, SubtitleFontMin = 4f, SubtitleFontMax = 50f, SubtitleFontBase = 36f;
        public const float SubmitFont = 45f, SubmitFontMin = 12f, SubmitFontMax = 45f, SubmitFontBase = 12f;
        public const float QTitleFont = 50f, QTitleFontMin = 4f, QTitleFontMax = 50f, QTitleFontBase = 36f;
        public const float QSubFont = 36f, QSubFontMin = 4f, QSubFontMax = 40f, QSubFontBase = 36f;
        public const float CheckLabelFont = 42f, CheckLabelMin = 29f, CheckLabelMax = 42f, CheckLabelBase = 36f;
        public const float NumTitleFont = 38f, NumTitleMin = 4f, NumTitleMax = 38f, NumTitleBase = 36f;
        public const float ScoreFont = 46.4f;
        public const float PlaceholderFont = 33f;

        // 官方词条（prefab `Localize.mTerm` 实读）
        public const string TitleTerm = "Demo/Feedback/Title";
        public const string SubtitleTerm = "Demo/FeedbackSurvey/SubTitle";
        public const string SubmitTerm = "Demo/Feedback/Submit";
        public const string PlaceholderTerm = "Demo/Feedback/TextHere";
        public const string InputTitleTerm = "Demo/Feedback/Question/InputFieldTitle";
        public const string OtherTerm = "MenuDeck/HUD/DeckDescription/Other";
        /// <summary>根 MB 上那三条（`thanksForFeedbackKey` / `thanksPopupButtonKey` / `onCloseKey`）。</summary>
        public const string ThanksTerm = "Demo/FeedbackSurvey/OnSubmitMessage";
        public const string ThanksButtonTerm = "Demo/Feedback/CloseThanksPopup";
        public const string OnCloseTerm = "Demo/FeedbackSurvey/BeforeClose";

        // 🔴 **2026-10-19（本批 · `N48②` · 铁律 5）**：这里原来还有三条「官方表取不到时的兜底原文」
        //   （`SubtitleEn` / `ThanksEn` / `OnCloseEn`）—— **已删**：官方 13 语言表现读把对应三条键
        //   （`Subtitle` / `OnSubmitMessage` / `BeforeClose`）全给了，且中英两列都非空 ⇒ 一律走 `Loc.T`，
        //   留着兜底常量就是「两处写同一条文案」（迟早不一致）。⛔ 别再把它们加回来。

        // ============================================================ 问卷数据（prefab 实读）
        public enum ItemKind { Header, Choice, Numeric, Open }

        public struct Opt { public string Id, Term; }
        static Opt O(string id, string term) { return new Opt { Id = id, Term = term }; }

        public struct Item
        {
            public ItemKind Kind;
            public string Name;
            public float X1, Top, X2, Height;      // 块矩形（画布 px · 绝对）
            public float HdrH;                     // 表头高（Choice/Open）
            public float TitleX2, SubX1, SubX2;    // 表头里 Title / Subtitle 的横向切分
            public float Inset;                    // 表头文字上下内缩（= prefab `m_Padding` 15 那一档）
            public string TitleNode;               // `Title (1)` 或 `Question`
            public string TitleTerm, TitleEn, SubTerm, SubEn;
            public int ToggleCount, Max;
            public bool Required;
            public Opt[] Opts;
            /// <summary>评分题的题干（1–5 那 9 道是**题面在左、按钮在右**；S2Q1/S2Q2 的题干出厂关着）。</summary>
            public bool NumTitleActive;
            public float NumTitleX2;
        }

        public struct Sec
        {
            public string Name;
            public PxRect R;
            public Item[] Items;
        }

        public static readonly float RowH = 75.64f, RowGap = 10f;   // `Checkbox` 行高 / 间距（dump 实读）
        public const float ToggleW = 119f;                          // `Toggle` 的宽（dump 实读）
        public const float ScoreW = 65.09f, ScoreH = 51.78f, ScoreGap = 25.7f;

        static Item Hdr(string name, float x1, float top, float x2, float h,
                        float titleX2, float subX1, float subX2, string titleNode,
                        string term, string en, string subTerm, string subEn)
        {
            return new Item
            {
                Kind = ItemKind.Header, Name = name, X1 = x1, Top = top, X2 = x2, Height = h,
                HdrH = h, TitleX2 = titleX2, SubX1 = subX1, SubX2 = subX2, Inset = 0f,
                TitleNode = titleNode, TitleTerm = term, TitleEn = en, SubTerm = subTerm, SubEn = subEn,
            };
        }

        static Item Choice(string name, float x1, float top, float x2, float h, float hdrH,
                           float titleX2, float subX1, float subX2, float inset,
                           string term, string en, string subTerm, string subEn,
                           int max, bool required, Opt[] opts)
        {
            return new Item
            {
                Kind = ItemKind.Choice, Name = name, X1 = x1, Top = top, X2 = x2, Height = h,
                HdrH = hdrH, TitleX2 = titleX2, SubX1 = subX1, SubX2 = subX2, Inset = inset,
                TitleNode = "Title (1)", TitleTerm = term, TitleEn = en, SubTerm = subTerm, SubEn = subEn,
                Max = max, Required = required, Opts = opts,
            };
        }

        static Item Num(string name, float x1, float top, float x2, float h,
                        bool titleActive, float titleX2, string term, string en, int count, bool required)
        {
            return new Item
            {
                Kind = ItemKind.Numeric, Name = name, X1 = x1, Top = top, X2 = x2, Height = h,
                TitleNode = "Question title", NumTitleActive = titleActive, NumTitleX2 = titleX2,
                TitleTerm = term, TitleEn = en, ToggleCount = count, Required = required,
            };
        }

        static Item Open(string name, float x1, float top, float x2, float h, float hdrH,
                         float titleX2, float subX1, float subX2, float inset,
                         string term, string en, string subTerm, string subEn, bool required)
        {
            return new Item
            {
                Kind = ItemKind.Open, Name = name, X1 = x1, Top = top, X2 = x2, Height = h,
                HdrH = hdrH, TitleX2 = titleX2, SubX1 = subX1, SubX2 = subX2, Inset = inset,
                TitleNode = "Title (1)", TitleTerm = term, TitleEn = en, SubTerm = subTerm, SubEn = subEn,
                Required = required,
            };
        }

        /// <summary>4 段 / 16 题（prefab 逐节点实读：`Questions container` 下 `Section 1..4`）。</summary>
        public static readonly Sec[] Sections =
        {
            new Sec
            {
                Name = "Section 1",
                R = new PxRect(86.40f, 219.60f, 1831.40f, 754.20f),
                Items = new[]
                {
                    Choice("S1Q1", 121.40f, 219.60f, 1796.40f, 534.60f, 80f,
                           958.90f, 958.90f, 1796.40f, 0f,
                           "Demo/FeedbackSurvey/S1Q1", "Your age group:", "", "", 1, true,
                           new[] { O("-18", "Demo/FeedbackSurvey/S1A1"), O("18-24", "Demo/FeedbackSurvey/S1A2"),
                                   O("25-34", "Demo/FeedbackSurvey/S1A3"), O("35-44", "Demo/FeedbackSurvey/S1A4"),
                                   O("45+", "Demo/FeedbackSurvey/S1A5") }),
                },
            },
            new Sec
            {
                Name = "Section 2",
                R = new PxRect(86.40f, 770.20f, 1831.40f, 2484.80f),
                Items = new[]
                {
                    Hdr("S2Q1 Header", 121.40f, 770.20f, 1796.40f, 70f,
                        943.90f, 973.90f, 1796.40f, "Question",
                        "Demo/FeedbackSurvey/S2Q1", "How easy was it to get into Warpforge when you started?",
                        "Demo/FeedbackSurvey/S2Q1ST", "(1 = Very easy, 5 = Very difficult)"),
                    Num("S2Q1", 121.40f, 850.20f, 1796.40f, 62.28f, false, 0f, "", "", 5, true),
                    Hdr("S2Q2 Header", 121.40f, 922.50f, 1796.40f, 96.04f,
                        1247.10f, 1257.10f, 1745.30f, "Title (1)",
                        "Demo/FeedbackSurvey/S2Q2", "How familiar are you with Warhammer 40,000 lore and universe?",
                        "Demo/FeedbackSurvey/S2Q2ST", "(1 = Not familiar at all, 5 = Extremely familiar)"),
                    Num("S2Q2", 121.40f, 1028.50f, 1796.40f, 62.28f, false, 0f, "", "", 5, true),
                    Choice("S2Q3", 121.40f, 1100.80f, 1796.40f, 1046.80f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S2Q3", "What games genre are you currently playing? (Select up to 3)",
                           "", "", 3, true,
                           new[] { O("CCG", "Demo/FeedbackSurvey/S2Q3A1"), O("Strategy", "Demo/FeedbackSurvey/S2Q3A2"),
                                   O("Shooter", "Demo/FeedbackSurvey/S2Q3A3"), O("Action", "Demo/FeedbackSurvey/S2Q3A4"),
                                   O("RPG", "Demo/FeedbackSurvey/S2Q3A5"), O("Racing", "Demo/FeedbackSurvey/S2Q3A6"),
                                   O("Simulation", "Demo/FeedbackSurvey/S2Q3A7"), O("Puzzle", "Demo/FeedbackSurvey/S2Q3A8"),
                                   O("Sport", "Demo/FeedbackSurvey/S2Q3A9"), O("Tabletop", "Demo/FeedbackSurvey/S2Q3A10"),
                                   O("Casino", "Demo/FeedbackSurvey/S2Q3A11") }),
                    Open("S2Q4", 121.40f, 2157.60f, 1796.40f, 327.16f, 80f,
                         958.90f, 958.90f, 1796.40f, 15f,
                         "Demo/FeedbackSurvey/S2Q4",
                         "What do you like and dislike about Warpforge, as compared to the other card games?", "", "", true),
                },
            },
            new Sec
            {
                Name = "Section 3",
                R = new PxRect(86.40f, 2500.80f, 1831.40f, 3700.10f),
                Items = new[]
                {
                    Hdr("S3 Header", 121.40f, 2500.80f, 1796.40f, 70f,
                        933.90f, 983.90f, 1796.40f, "Title (1)",
                        "Demo/FeedbackSurvey/S3T1", "When I am playing Warpforge, I'm looking for...",
                        "Demo/FeedbackSurvey/S3ST", "(1 = Strongly disagree, 5 = Strongly agree)"),
                    Num("S3Q1", 121.40f, 2580.80f, 1796.40f, 62.28f, true, 737.90f,
                        "Demo/FeedbackSurvey/S3Q1",
                        "...a sense of relatedness (spending time with the community and friends)", 5, true),
                    Num("S3Q2", 121.40f, 2653.10f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q2", "...a sense of excitement (adrenaline rush)", 5, true),
                    Num("S3Q3", 121.40f, 2725.30f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q3", "...a sense of competition (climbing the leaderboard)", 5, true),
                    Num("S3Q4", 121.40f, 2797.60f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q4", "...a sense of achievement (getting all collectibles, earning rewards)", 5, true),
                    Num("S3Q5", 121.40f, 2869.90f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q5", "...a sense of progression (optimizing the deck)", 5, true),
                    Num("S3Q6", 121.40f, 2942.20f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q6", "...a sense of mastery (seeking difficult challenges)", 5, true),
                    Num("S3Q7", 121.40f, 3014.50f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q7", "...a sense of escapism (relaxing while playing)", 5, true),
                    Num("S3Q8", 121.40f, 3086.70f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q8", "...a sense of immersion (learning about the lore)", 5, true),
                    Num("S3Q9", 121.40f, 3159.00f, 1796.40f, 62.28f, true, 703.90f,
                        "Demo/FeedbackSurvey/S3Q9", "...a sense of freedom (choosing what and how to play)", 5, true),
                    Choice("S3Q10", 121.40f, 3231.30f, 1796.40f, 468.80f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S3Q10", "Do you consider Warpforge more of a:", "", "", 1, true,
                           new[] { O("Hardcore", "Demo/FeedbackSurvey/S3Q10A1"), O("Midcore", "Demo/FeedbackSurvey/S3Q10A2"),
                                   O("Casual", "Demo/FeedbackSurvey/S3Q10A3"), O("Lore", "Demo/FeedbackSurvey/S3Q10A4") }),
                },
            },
            new Sec
            {
                Name = "Section 4",
                R = new PxRect(86.40f, 3716.10f, 1831.40f, 6638.60f),
                Items = new[]
                {
                    Choice("S4Q1", 121.40f, 3716.10f, 1796.40f, 268.14f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S4Q1",
                           "Have you ever stopped playing Warpforge (for more than just a short break)?", "", "", 1, true,
                           new[] { O("Yes", "Demo/FeedbackSurvey/S4Q1A1"), O("No", "Demo/FeedbackSurvey/S4Q1A2") }),
                    Choice("S4Q2", 121.40f, 3994.30f, 1796.40f, 601.25f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S4Q2", "What made you stop playing? (Select all that apply)", "", "", 99, true,
                           new[] { O("NotEnoughTime", "Demo/FeedbackSurvey/S4Q2A1"), O("PlayingAnotherGame", "Demo/FeedbackSurvey/S4Q2A2"),
                                   O("NotEnoughContent", "Demo/FeedbackSurvey/S4Q2A3"), O("LostInterest", "Demo/FeedbackSurvey/S4Q2A4"),
                                   O("FriendsStopPlaying", "Demo/FeedbackSurvey/S4Q2A5"), O("Other", "Demo/FeedbackSurvey/S4Q2A6") }),
                    Open("S4Q2_Extra", 121.40f, 4605.50f, 1796.40f, 327.16f, 80f,
                         958.90f, 958.90f, 1796.40f, 15f,
                         OtherTerm, "Other", "", "", false),
                    Choice("S4Q3", 121.40f, 4942.70f, 1796.40f, 614.06f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S4Q3", "What made you return? (Select all that apply)", "", "", 99, true,
                           new[] { O("MissedTheGame", "Demo/FeedbackSurvey/S4Q3A1"), O("Friends/Community", "Demo/FeedbackSurvey/S4Q3A2"),
                                   O("NewGameContent", "Demo/FeedbackSurvey/S4Q3A3"), O("PreferWarpforge", "Demo/FeedbackSurvey/S4Q3A4"),
                                   O("SpecialEventOrRewards", "Demo/FeedbackSurvey/S4Q3A5"), O("Other", "Demo/FeedbackSurvey/S4Q3A6") }),
                    Open("S4Q3_Extra", 121.40f, 5566.70f, 1796.40f, 327.16f, 80f,
                         958.90f, 958.90f, 1796.40f, 15f,
                         OtherTerm, "Other", "", "", false),
                    Choice("S4Q4", 121.40f, 5903.90f, 1796.40f, 734.68f, 80f,
                           958.90f, 958.90f, 1796.40f, 15f,
                           "Demo/FeedbackSurvey/S4Q4",
                           "What would you like to receive when returning to the game after a long break? (Select up to 3)",
                           "", "", 3, true,
                           new[] { O("BoosterPacks", "Demo/FeedbackSurvey/S4Q4A1"), O("PrebuiltDecks", "Demo/FeedbackSurvey/S4Q4A2"),
                                   O("HardCurrency", "Demo/FeedbackSurvey/S4Q4A3"), O("PremiumCosmetics", "Demo/FeedbackSurvey/S4Q4A4"),
                                   O("PremiumCampaings", "Demo/FeedbackSurvey/S4Q4A5"), O("Wildcards", "Demo/FeedbackSurvey/S4Q4A6"),
                                   O("OtherCurrencies", "Demo/FeedbackSurvey/S4Q4A7") }),
                },
            },
        };

        // ============================================================ 数据
        public struct Context
        {
            /// <summary>true ⇒ 原版 `Open()` 开头那一支「已经提交过 ⇒ 直接关掉」。</summary>
            public bool AlreadySubmitted;
        }
        public static Context DefContext() { return new Context { AlreadySubmitted = false }; }
        static Context FillDef(Context? src) { return src.HasValue ? src.Value : DefContext(); }

        public static GiveFeedbackPopup LastOpened { get; private set; }

        Context _ctx = DefContext();
        public Context Ctx { get { return _ctx; } }

        Transform _dark, _window, _panel, _mask, _fill, _title, _subtitle, _submit, _close, _free, _scrollNode, _content;
        Label _titleLabel, _subtitleLabel, _submitLabel;
        Label _freeTextLabel, _freeCounterLabel;     // 🆕 `N48③`：旧版单行反馈框（出厂关着）
        string _freeText = "";
        MenuScroll _scroll;
        ViewportClip _clip;
        readonly Dictionary<string, HashSet<int>> _selected = new Dictionary<string, HashSet<int>>();
        readonly Dictionary<string, int> _score = new Dictionary<string, int>();
        // 🆕 **2026-10-17（`N48③`）**：开放题的作答文本（键 = `Item.Name`）。
        readonly Dictionary<string, string> _text = new Dictionary<string, string>();
        public bool SubmitInteractable { get; private set; }
        public readonly List<string> MissingArt = new List<string>();

        // ============================================================ 建窗
        public static GiveFeedbackPopup Create(WindowsManager mgr, Context? ctx = null)
        {
            var go = new GameObject(RootName);
            var win = go.AddComponent<GiveFeedbackPopup>();
            win.type = WindowType.Popup;                  // 实读 type = 1
            win.placement = WindowsPlacement.Popup;       // 实读 windowsPlacement = 15
            win.closeOnEsc = true;                        // 实读 closeOnESC = 1
            win.updateNavPanel = false;                   // 实读 updateNavPanel = 0
            win.extraScaleSmallScreen = 1f;               // 实读 1.0（= 不覆盖）
            win.Manager = mgr;
            win._ctx = FillDef(ctx);
            WindowsManager.AttachToAnchor(win);
            if (mgr != null) mgr.OpenWindow(win);
            else { Debug.LogWarning("[GiveFeedback] 没有 `WindowsManager` ⇒ 只建出来、没进窗口管理器。"); win.Open(); }
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            // 原版 `Open()` 首句：`PlayerDataManager` 的「已提交过」标记为真 ⇒ **直接 Close()**
            if (_ctx.AlreadySubmitted)
            {
                Debug.Log("[GiveFeedback] 原版 `Open()` 首句：`PlayerDataManager` 的「已提交过」标记为真 ⇒ **直接关窗**"
                          + "（`GiveFeedbackMenuDemo__Open.c`）。");
                Close();
                return;
            }
            Build();
        }

        public void Show(Context? ctx = null)
        {
            _ctx = FillDef(ctx);
            // 原版 `Open()` 首句那条「已提交过 ⇒ 直接关窗」在 `Show` 这一支同样成立
            // （否则复用已关的窗会把问卷又建出来，与原版相反）
            if (_ctx.AlreadySubmitted) { Close(); return; }
            Build();
        }

        // ============================================================ 建整棵树（顺序 = 原版兄弟序）
        public void Build()
        {
            PointerLayer.UnregisterOwnedBy(gameObject);
            MenuDraw.ClearChildren(transform);
            MissingArt.Clear();
            _selected.Clear();
            _score.Clear();
            _text.Clear();
            _dark = _window = _panel = _mask = _fill = _title = _subtitle = _submit = _close = _free = _scrollNode = _content = null;
            _titleLabel = _subtitleLabel = _submitLabel = null;
            _freeTextLabel = _freeCounterLabel = null;
            _scroll = null;
            _clip = null;
            SubmitInteractable = false;

            // ---- 1) `Menu Dark Background`（`BackgroundCloseButton.window = 0` ⇒ 点暗底**不**关窗）----
            _dark = MenuDraw.Node(transform, "Menu Dark Background", DarkR);
            MenuDraw.Rect(_dark, CardArt.Solid(), DarkR, "Image", QShade, ShadeTint);

            // ---- 2) `Window`（容器；prefab 2231×937.09）----
            _window = MenuDraw.Node(transform, "Window", WindowR);

            // ---- 3) `Generic Popup Background`（九宫 `40k_popup`，border 169/160/169/160）----
            _panel = MenuDraw.Node(_window, "Generic Popup Background", PanelR);
            MenuDraw.Nine(_panel, Tex(ArtPanel, "`Generic Popup Background` 的九宫底"),
                          PanelR, PanelBorder, PanelTexW, PanelTexH, QPanel, null, true, "Image");

            // ---- 4) `Mask`（`Image + Mask`，`showGraphic = 0` ⇒ 自己**不画**；`Background fill` 是它的子件）----
            _mask = MenuDraw.Node(_panel, "Mask", MaskR);
            //   `Background fill`：`40k_popup_texture` · `Image.Type = Tiled` · `m_PixelsPerUnitMultiplier = 2`
            //   （sprite 128² ÷ 2 ⇒ 每块 **64px**；判据 = UGUI 里 ppuMul 是除，同 `MenuDraw.Nine` 的 borderOutPx 那条口径）
            _fill = MenuDraw.Node(_mask, "Background fill", MaskR);
            MenuDraw.Tiled(_fill, Tex(ArtFill, "`Background fill` 的平铺底纹"), MaskR, 64f, QFill, "Image");

            // ---- 5) `Title` / `Subtitle`（Left/Middle）----
            _title = MenuDraw.Node(_window, "Title", TitleR);
            _titleLabel = Text(_title, TitleR, Term(TitleTerm),
                               Color.white, "TextMeshProUGUI", TitleFont, QText, TitleFontMin, TitleFontMax, TitleFontBase, 1,
                               face: TmpFont.Face.LatinCardBody);
            _subtitle = MenuDraw.Node(_window, "Subtitle", SubtitleR);
            _subtitleLabel = Text(_subtitle, SubtitleR, Term(SubtitleTerm),
                                  Color.white, "TextMeshProUGUI", SubtitleFont, QText,
                                  SubtitleFontMin, SubtitleFontMax, SubtitleFontBase, 1,
                                  face: TmpFont.Face.LatinCardBody);

            // ---- 6) `Submit button`（`40K_button` 九宫 + 绿染 + 居中 `Submit`）----
            _submit = MenuDraw.Node(_window, "Submit button", SubmitR);
            var subNine = MenuDraw.Nine(_submit, Tex(ArtButton, "`Submit button` 的按钮底"), SubmitR, BtnBorder,
                          BtnTexW, BtnTexH, QButton, SubmitTint, true, "Image");
            _submitLabel = Text(_submit, SubmitTextR, Term(SubmitTerm),
                                Color.white, "Button Text", SubmitFont, QText,
                                SubmitFontMin, SubmitFontMax, SubmitFontBase, 0,
                                face: TmpFont.Face.LatinCardBody);
            MenuDraw.SetVAlign(_submitLabel, Label.VAlign.Midline, SubmitTextR);
            var subHit = MenuDraw.Hit(_submit, "Hit", SubmitR, QHit, Submit);
            // 🆕 **2026-10-19（`N70` P1-6）**：原版这颗是 **`m_Transition = 2`(SpriteSwap)** ——
            //   `40K_button` ↔ `40K_button_hover` / `40K_button_pressed`（该 prefab 根 46 颗 t=2 的同族值）。
            //   它是**九宫**（`MenuDraw.Nine` 一棵树 9 块）⇒ 走 `BindNine`（⛔ 不是 `Bind` 单块）。
            var subWb = subHit != null ? subHit.GetComponent<WindowButton>() : null;
            if (subWb != null && subNine != null)
                subWb.BindNine(subNine.gameObject, ArtButton, "40K_button_hover", "40K_button_pressed");

            // ---- 7) `Generic Close Button`（圆底 + `40k_bt_close`）----
            _close = MenuDraw.Node(_window, "Generic Close Button", CloseR);
            var closeQ = MenuDraw.Rect(_close, Tex(ArtCloseRound, "`Generic Close Button` 的圆底"), CloseR, "Image",
                          QButton, null, true);
            var closeIcon = MenuDraw.Node(_close, "Icon", CloseIconR);
            MenuDraw.Rect(closeIcon, Tex(ArtCloseIcon, "关闭钮的叉"), CloseIconR, "Image", QButton + 1, null, false);
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B3）**：原版
            //   `Give Feedback Popup menu/Window/Generic Close Button` → `ButtonClick Back`
            //   （pid 8084683923307806969）⇒ 显式传关窗 cue（同 `WindowSounds.DefaultCloseCue`）。
            // 🆕 **2026-10-19（`N70` P1-6）**：原版该 prefab 根 **46 颗 `m_Transition = 2`(SpriteSwap)** ——
            //   关窗钮的圆底 `UI_Button_Round_background` ↔ **`40k_general_bt_yellow_hover`**
            //   （橙色关闭钮一族的值；判据 → `资料/普查产出_1018/R_按钮交互反馈对账.md` §1·2 #6）。
            //   ⚠️ `m_PressedSprite` 那一格报告里没记 ⇒ 走 `WindowButton.TexOf` 的既有兜底（按下 = 悬停图）。
            MenuDraw.Hit(_close, "Hit", CloseR, QHit, RequestClose, closeQ, ArtCloseRound,
                         hoverArt: "40k_general_bt_yellow_hover", clickCue: WindowSounds.DefaultCloseCue);

            // ---- 8) `Free feedback`（prefab 出厂 `m_IsActive = false`；旧版单行反馈面板）----
            _free = MenuDraw.Node(_window, "Free feedback", FreeR);
            var inputNode = MenuDraw.Node(_free, "Input field", InputR);
            MenuDraw.Nine(inputNode, Tex(ArtInputBg, "`Input field` 的输入框底"), InputR,
                          new Vector4(10f, 10f, 10f, 10f), 32f, 32f, QText, InputTint, true, "Image");
            // ✅ 已复刻（2026-11-04 · B141_W68 · 判据 `判据/B141_W129_对账_UI动画.md` W11/4-23 ＋ `Give Feedback Popup menu.prefab`）：
            //   原版 `Input field/Text Area` 上挂 `RectMask2D`（`m_Padding = (−8,−5,−8,−5)` 负=外扩 · `m_Softness = (0,0)`）。
            //   改前是裸节点（两颗字都不裁）⇒ 改走 `ViewportClip.Hang`（= 那颗 `RectMask2D` 的等价物）。
            var inputArea = ViewportClip.Hang(inputNode, "Text Area", InputTextR,
                                              TextInputField.AreaPad, TextInputField.AreaSoftness).transform;
            Text(inputArea, InputTextR,
                 Term(PlaceholderTerm),
                 new Color(0.196f, 0.196f, 0.196f, 0.5f), "Placeholder", PlaceholderFont, QText, 0f, 0f, 0f, 1,
                 face: TmpFont.Face.LatinCardBody);
            _freeTextLabel = Text(inputArea, InputTextR, "\u200b", new Color(0.196f, 0.196f, 0.196f, 1f),
                 "Text", PlaceholderFont, QText, 0f, 0f, 0f, 1, face: TmpFont.Face.LatinCardBody);
            Text(inputNode, InputTitleR,
                 Term(InputTitleTerm),
                 Color.white, "Input Field title", 38f, QText, 4f, 38f, 36f, 1, face: TmpFont.Face.LatinCardBody);
            _freeCounterLabel = Text(inputNode, CounterR, "280/500", new Color(0.642f, 0.642f, 0.642f, 1f),
                 "Character Counter", 24.7f, QText, 0f, 0f, 0f, 2, face: TmpFont.Face.LatinCardBody);
            // 🆕 `N48③`：旧版单行反馈框也接外壳文本输入（本窗出厂整块关着 ⇒ 只有将来启用才用得上）。
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C6）**：原版 `Free feedback/Input field` 是
            //   `Image + TMP_InputField + EverguildInputField`（**没有 EverguildButton**）⇒ 点它 = 聚焦，
            //   **不该有按钮音** ⇒ 关掉。
            var freeHit = MenuDraw.Hit(inputNode, "Hit", InputR, QHit, BeginEditFree);
            var freeWb = freeHit != null ? freeHit.GetComponent<WindowButton>() : null;
            if (freeWb != null) freeWb.playClickSound = false;
            _free.gameObject.SetActive(false);           // = prefab 出厂 `m_IsActive = false`

            // ---- 9) `Scroll Rect`（`ScrollRect + RectMask2D`，`h=0 v=1 mode=1` ⇒ 纵向 Elastic）----
            //   🔴 裁切状态**长在节点上**（`ViewportClip.Hang`，A435 阶段 2 口径）——
            //   mask 参数实读：`m_Padding = (0,0,0,0)` · `m_Softness = (0,50)`。
            _clip = ViewportClip.Hang(_window, "Scroll Rect", ScrollR, Vector4.zero, new Vector2Int(0, 50));
            _scrollNode = _clip.transform;
            MenuDraw.Rect(_scrollNode, CardArt.Solid(), ScrollR, "Image", QFill, new Color(1f, 1f, 1f, 0f));
            // 🔴 **2026-10-17（`N29` / `N46①`）**：原版 `Give Feedback Popup menu/Window/Scroll Rect`
            //   `m_ScrollSensitivity = **50**`（`bundle_menus_assets_all` 现读）⇒ 每格 50 px。
            _scroll = MenuScroll.TopAligned(ScrollR, ContentR.H, 50f);
            _scroll.Owner = gameObject;
            _scroll.ClipNode = _clip;
            _scroll.Elastic = true;                       // `m_MovementType = 1`（UGUI: Elastic = 1）
            _scroll.Inertia = true;                       // `m_Inertia = 1`
            _scroll.OnChanged = BuildSurvey;
            PointerLayer.RegisterScroll(_scroll);
            _content = MenuDraw.Node(_scrollNode, "Questions container", ContentR);

            BuildSurvey();

            if (MissingArt.Count > 0)
                Debug.LogWarning("[GiveFeedback] ⚠️ 有 " + MissingArt.Count + " 张图取不到："
                                 + string.Join("、", MissingArt.ToArray()));
        }

        // ============================================================ 问卷内容（滚动重建）
        void BuildSurvey()
        {
            if (_content == null) return;
            MenuDraw.ClearChildren(_content);
            foreach (var sec in Sections)
            {
                // 段节点：整段在视口外也照建（它只是空容器，成本可忽略；行才是按可见性裁的）
                var secNode = MenuDraw.Node(_content, sec.Name, sec.R);
                foreach (var it in sec.Items)
                {
                    switch (it.Kind)
                    {
                        case ItemKind.Header: BuildHeader(secNode, it, false); break;
                        case ItemKind.Choice: BuildChoice(secNode, it); break;
                        case ItemKind.Numeric: BuildNumeric(secNode, it); break;
                        case ItemKind.Open: BuildOpen(secNode, it); break;
                    }
                }
            }
            RefreshSubmitState();
        }

        void BuildHeader(Transform parent, Item it, bool insideBlock)
        {
            var hdrTop = it.Top + it.Inset;
            var hdrH = insideBlock ? it.HdrH - it.Inset * 2f : it.HdrH;
            var hdrR = _scroll.Shift(new PxRect(it.X1, hdrTop, it.X2, hdrTop + hdrH));
            if (!_scroll.Intersects(hdrR)) return;
            var node = MenuDraw.Node(parent, insideBlock ? "Header" : it.Name, hdrR);
            var titleR = new PxRect(it.X1, hdrR.y1, it.TitleX2, hdrR.y2);
            var subR = new PxRect(it.SubX1, hdrR.y1, it.SubX2, hdrR.y2);
            if (!string.IsNullOrEmpty(it.TitleTerm) || !string.IsNullOrEmpty(it.TitleEn))
                Text(node, titleR, Term(it.TitleTerm, it.TitleEn),
                     Color.white, it.TitleNode, QTitleFont, QText, QTitleFontMin, QTitleFontMax, QTitleFontBase, 1,
                     face: TmpFont.Face.LatinCardBody);
            if (!string.IsNullOrEmpty(it.SubTerm) || !string.IsNullOrEmpty(it.SubEn))
                Text(node, subR, Term(it.SubTerm, it.SubEn),
                     new Color(1f, 1f, 1f, 0.765f), "Subtitle", QSubFont, QText,
                     QSubFontMin, QSubFontMax, QSubFontBase, 1, face: TmpFont.Face.LatinCardBody);
        }

        void BuildChoice(Transform parent, Item it)
        {
            var blk = _scroll.Shift(new PxRect(it.X1, it.Top, it.X2, it.Top + it.Height));
            if (!_scroll.Intersects(blk)) return;
            var q = MenuDraw.Node(parent, it.Name, blk);
            // 表头
            BuildHeader(q, it, true);
            // 选项列表：每行 75.64 · 间隔 10（dump 实读）
            if (!_selected.ContainsKey(it.Name)) _selected[it.Name] = new HashSet<int>();
            var sel = _selected[it.Name];
            float rowTop = it.Top + it.HdrH;
            for (int i = 0; i < it.Opts.Length; i++)
            {
                var o = it.Opts[i];
                var raw = new PxRect(it.X1, rowTop, it.X2, rowTop + RowH);
                rowTop += RowH + RowGap;
                var rowR = _scroll.Shift(raw);
                if (!_scroll.Intersects(rowR)) continue;
                var row = MenuDraw.Node(q, i == 0 ? "Checkbox" : "Checkbox (" + i + ")", rowR);
                var togR = new PxRect(rowR.x1, rowR.y1, rowR.x1 + ToggleW, rowR.y2);
                var tog = MenuDraw.Node(row, "Toggle", togR);
                // 🔴 **2026-10-18（W3）就地订正（铁律 5）**：原版这颗 `Toggle` 是
                //   **`m_Type = Simple` + `m_PreserveAspect = 1`**（贴图 `40K_dropdown_bg` 119×102）
                //   ⇒ 按比例内接画成 **88.2×75.64**，**不是**九宫拉满 119×75.64（宽 31px）。
                //   判据 = dump 原文 `40K_dropdown_bg 119×102 九宫23,20,23,20 | Simple (1,1,1,1) preserveAspect`
                //   → `资料/普查产出_1018/P2_弹窗排版_通用活动奖励.md` §9。
                var togQ = MenuDraw.Rect(tog, Tex(ArtDropdownBg, "复选框底"), togR, "Image", QRow, null, true);
                var chkR = new PxRect(rowR.x1, rowR.y1, rowR.x1 + ToggleW, rowR.y2);
                var chk = MenuDraw.Node(tog, "CheckMark", chkR);
                MenuDraw.Rect(chk, Tex(ArtCheck, "复选框勾"), chkR, "Image", QRow + 1, null, true);
                chk.gameObject.SetActive(sel.Contains(i));
                var lblR = new PxRect(rowR.x1 + ToggleW, rowR.y1, rowR.x2, rowR.y2);
                var lbl = Text(row, lblR, OptionText(o), Color.white, "Label", CheckLabelFont, QRow,
                               CheckLabelMin, CheckLabelMax, CheckLabelBase, 1, face: TmpFont.Face.LatinCardBody);
                int idx = i;
                // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B4）**：原版 41 颗复选框
                //（`…/Questions container/Section */S*Q*/Questions List/Checkbox*`）全部
                // `m_onClickSound = 8881786964274599484` = **`Select Toggle`** ⇒ 显式传。
                var hit = MenuDraw.Hit(row, "Hit", rowR, QHit, () => ToggleChoice(it, idx, chk),
                                       clickCue: WindowSounds.SelectToggleCue);
                // ✅ 已复刻（2026-11-04 · B141-W34 · 5-03）：四态绿 + 禁用色（判据见上面那组 `CheckNormal` 常量）。
                //   色偏目标 = `Toggle` 底那一颗（原版 `m_TargetGraphic`），勾 `CheckMark` **不染**；
                //   命中区是整行（原版 `Checkbox` 根就是那颗 `EverguildToggle`）⇒ 用 `TintOn` 把可见件接进来。
                var cbWb = hit != null ? hit.GetComponent<WindowButton>() : null;
                if (cbWb != null)
                {
                    cbWb.NormalKey = CheckNormal;
                    cbWb.HighlightKey = CheckHover;
                    cbWb.PressedKey = CheckPressed;
                    cbWb.SelectedKey = CheckSelected;
                    cbWb.DisabledKey = CheckDisabled;
                    if (togQ != null) cbWb.TintOn(togQ);   // 取不到那颗底 ⇒ 不调（`TintOn(null)` 会塞一个空槽）
                }
                if (hit == null) { /* 视口外 ⇒ 不建（框已判过；这里只是兜底） */ }
            }
        }

        void BuildNumeric(Transform parent, Item it)
        {
            var blk = _scroll.Shift(new PxRect(it.X1, it.Top, it.X2, it.Top + it.Height));
            if (!_scroll.Intersects(blk)) return;
            var row = MenuDraw.Node(parent, it.Name, blk);
            if (it.NumTitleActive)
            {
                var tR = new PxRect(blk.x1, blk.y1, it.NumTitleX2, blk.y2);
                Text(row, tR, Term(it.TitleTerm, it.TitleEn),
                     Color.white, "Question title", NumTitleFont, QText, NumTitleMin, NumTitleMax, NumTitleBase, 1,
                     face: TmpFont.Face.LatinCardBody);
            }
            // `Button Container`：分段 2 = 整行居中；分段 3 = 右对齐（dump 的 `m_ChildAlignment = 4 / 5`）
            float totalW = it.ToggleCount * ScoreW + (it.ToggleCount - 1) * ScoreGap;
            float startX = it.NumTitleActive ? (blk.x2 - totalW) : (blk.x1 + (blk.W - totalW) * 0.5f);
            float by = blk.y1 + (blk.H - ScoreH) * 0.5f;
            if (!_score.ContainsKey(it.Name)) _score[it.Name] = 0;
            int cur = _score[it.Name];
            for (int i = 0; i < it.ToggleCount; i++)
            {
                var r = new PxRect(startX + i * (ScoreW + ScoreGap), by,
                                   startX + i * (ScoreW + ScoreGap) + ScoreW, by + ScoreH);
                var btn = MenuDraw.Node(row, "Button (" + i + ")", r);
                MenuDraw.Rect(btn, Tex(ArtScore, "评分钮底"), r, "Image", QRow, null, true);
                Text(btn, r, (i + 1).ToString(), Color.white, "Scoring", ScoreFont, QRow + 2, 0f, 0f, 0f, 0,
                     face: TmpFont.Face.LatinCardBody);
                int idx = i;
                // 🆕 **2026-10-18（主对话裁定 · 按原版订正）**：原版 `Feedback Scoring Button` 是
                //   **`allowClickWhenAlreadySelected = 0`** ⇒ 已选中再点 = **什么都不做**
                //   （不播音、不改分、不取消）。改前它是普通按钮（每次都派发）⇒ 我们自设计的
                //   「再点一次 = 取消」由 `SetScore` 实现 —— 那条语义**已删**。
                var scoreHit = MenuDraw.Hit(btn, "Hit", r, QHit, () => SetScore(it.Name, idx));
                var scoreWb = scoreHit != null ? scoreHit.GetComponent<WindowButton>() : null;
                if (scoreWb != null)
                {
                    scoreWb.allowClickWhenAlreadySelected = false;
                    scoreWb.isOn = () => _score.TryGetValue(it.Name, out int s) && s == idx + 1;
                    // ✅ 已复刻（2026-11-04 · B141-W34 · 5-06）：原版 `Assets/Feedback Scoring Button.prefab`
                    //   根 `Feedback Scoring Button` 的 `m_Colors.m_ColorMultiplier = 2.0`。
                    //   ⚠️ 那颗 `m_Transition = 0`(None) ⇒ 原版**四态一个像素都不变**；我们这里乘 2 后
                    //   四态键（1.0 / 0.9608 / 0.7843 / 0.9608）**逐通道都 ≥ 1 被 Clamp01 夹成 1**
                    //   ⇒ 悬停/按下同样零变化 = 与 `trans=0` 等价（这条正是 5-06 在本站点上的落地方式）。
                    scoreWb.ColorMultiplier = 2f;
                }
                // 选中态：原版靠 `Highlight` 子件（出厂关着）；我们按同一颗子件名建，答了才亮
                var hl = MenuDraw.Node(btn, "Highlight", r);
                MenuDraw.Rect(hl, Tex(ArtScore, "评分钮高亮"), r, "Image", QRow + 1,
                              new Color(0.9137255f, 0.4971045f, 0.03921568f, 1f), true);
                hl.gameObject.SetActive(cur == i + 1);
            }
        }

        void BuildOpen(Transform parent, Item it)
        {
            var blk = _scroll.Shift(new PxRect(it.X1, it.Top, it.X2, it.Top + it.Height));
            if (!_scroll.Intersects(blk)) return;
            var node = MenuDraw.Node(parent, it.Name, blk);
            BuildHeader(node, it, true);
            var areaR = new PxRect(blk.x1, blk.y1 + it.HdrH, blk.x2, blk.y1 + it.HdrH + 220f);
            var box = MenuDraw.Node(node, "Text Area", areaR);
            // 🔴 **2026-10-18（W3）就地订正（铁律 5）**：原版这颗 `Text Area` 的 `Image` 是
            //   **`Sliced` + `m_PixelsPerUnitMultiplier = 2.0`** ⇒ 画出来的角块 = 九宫 ÷ 2
            //   （L/R 23→**11.5**、B/T 20→**10**）。我们原来没传 `borderOutPx` ⇒ 角块是 23/20（大一倍）。
            //   判据 = dump 原文 `40K_dropdown_bg 119×102 九宫23,20,23,20 | Sliced … ppuMul=2.0`
            //   → `资料/普查产出_1018/P2_弹窗排版_通用活动奖励.md` §9（P2-8）。
            MenuDraw.Nine(box, Tex(ArtDropdownBg, "开放题输入框底"), areaR, new Vector4(23f, 20f, 23f, 20f),
                          119f, 102f, QRow, OpenAreaTint, true, "Image",
                          new Vector4(11.5f, 10f, 11.5f, 10f));
            var inner = new PxRect(areaR.x1 + 10f, areaR.y1 + 7f, areaR.x2 - 10f, areaR.y2 - 7f);
            // ✅ 已复刻（2026-11-04 · B141_W68 · 判据同上 ＋ 原版 `S2Q4/S4Q2_Extra/S4Q3_Extra > Text Area > Text Area`）：
            //   掩码挂在**内层**那颗 `Text Area`（外层那颗带 `Image` 底图、原版**没**挂 `RectMask2D`）。
            var area = ViewportClip.Hang(box, "Text Area", inner,
                                         TextInputField.AreaPad, TextInputField.AreaSoftness).transform;
            var ph = Text(area, inner,
                          Term(PlaceholderTerm),
                          new Color(1f, 1f, 1f, 0.5f), "Placeholder", 29f, QText, 0f, 0f, 0f, 1,
                          face: TmpFont.Face.LatinCardBody);
            if (ph != null) ph.gameObject.SetActive(false);
            // \ud83c\udd95 **2026-10-17\uff08`N48\u2462`\uff09**\uff1a\u5f00\u653e\u9898\u63a5\u5916\u58f3\u6587\u672c\u8f93\u5165\uff08`PointerLayer.BeginText`\uff09\u3002
            //   \u6709\u4f5c\u7b54\u5c31\u663e\u793a\u4f5c\u7b54\u3001\u5360\u4f4d\u5b57\u85cf\u8d77\u6765\uff1b\u70b9\u6846\u5f00\u59cb\u7f16\u8f91\uff08\u56de\u8f66\u63d0\u4ea4 / ESC \u53d6\u6d88\uff09\u3002
            string curTxt = _text.TryGetValue(it.Name, out var t0) ? t0 : "";
            if (ph != null) ph.gameObject.SetActive(string.IsNullOrEmpty(curTxt));
            Text(area, inner, string.IsNullOrEmpty(curTxt) ? "\n\u200b" : curTxt, Color.white,
                 "description text", 38f, QText, 0f, 0f, 0f, 1, face: TmpFont.Face.LatinCardBody);
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C7）**：原版 `…/Text Area` 是
            //   `Image + EverguildInputField`（**没有 EverguildButton**）⇒ 点它 = 聚焦，**不该有按钮音**。
            var openHit = MenuDraw.Hit(box, "Hit", areaR, QHit, () => BeginEditOpen(it));
            var openWb = openHit != null ? openHit.GetComponent<WindowButton>() : null;
            if (openWb != null) openWb.playClickSound = false;
        }

        /// <summary>\u65e7\u7248\u5355\u884c\u53cd\u9988\u6846\u7684\u8f93\u5165\u5165\u53e3\uff08\u672c\u7a97\u51fa\u5382\u6574\u5757\u5173\u7740\uff1b\u540c `BeginEditOpen` \u7684\u80fd\u529b\u8fb9\u754c\uff09\u3002</summary>
        void BeginEditFree()
        {
            var pl = PointerLayer.Instance;
            if (pl == null)
            {
                Debug.LogWarning("[GiveFeedback] `PointerLayer` \u53d6\u4e0d\u5230 \u21d2 \u8fd9\u4e2a\u8f93\u5165\u6846**\u8fd9\u6b21\u6539\u4e0d\u4e86**\uff08\u26d4 \u4e0d\u9759\u9ed8\uff09\u3002");
                return;
            }
            pl.BeginText(_freeText, 500,
                s => { _freeText = (s ?? "").Trim(); RefreshFreeText(); },
                RefreshFreeText,
                s => { if (_freeTextLabel != null) _freeTextLabel.SetText(s);
                       if (_freeCounterLabel != null) _freeCounterLabel.SetText(s.Length + "/500"); });
        }

        void RefreshFreeText()
        {
            if (_freeTextLabel != null) _freeTextLabel.SetText(_freeText);
            if (_freeCounterLabel != null) _freeCounterLabel.SetText(_freeText.Length + "/500");
        }

        /// <summary>\u5f00\u653e\u9898\u7684\u8f93\u5165\u5165\u53e3\uff08\u5916\u58f3\u7eaf\u5b57\u7b26\u6d41\uff1a\u65e0\u5149\u6807/\u9009\u533a/\u591a\u884c\uff0c\u89c1\u6587\u4ef6\u5934\uff09\u3002</summary>
        void BeginEditOpen(Item it)
        {
            var pl = PointerLayer.Instance;
            if (pl == null)
            {
                Debug.LogWarning("[GiveFeedback] `PointerLayer` \u53d6\u4e0d\u5230 \u21d2 \u8fd9\u9053\u5f00\u653e\u9898**\u8fd9\u6b21\u6539\u4e0d\u4e86**\uff08\u26d4 \u4e0d\u9759\u9ed8\uff09\u3002");
                return;
            }
            string started = _text.TryGetValue(it.Name, out var s0) ? s0 : "";
            pl.BeginText(started, 500,
                s => { _text[it.Name] = (s ?? "").Trim(); BuildSurvey(); RefreshSubmitState(); },
                () => BuildSurvey(),
                s => { var lb = FindChildDeep(FindChildDeep(_content, it.Name), "description text");
                       var l = lb != null ? lb.GetComponent<Label>() : null; if (l != null) l.SetText(s + "_"); });
            Debug.Log("[GiveFeedback] \u300c" + it.Name + "\u300d\u5f00\u653e\u9898\uff1a\u8f93\u5165\u540e**\u56de\u8f66**\u786e\u8ba4\u3001**ESC** \u53d6\u6d88"
                    + "\uff08\u5916\u58f3\u8f93\u5165\u5c42\u662f\u7eaf\u5b57\u7b26\u6d41\uff0c\u6ca1\u6709\u5149\u6807/\u9009\u533a/\u591a\u884c \u2014\u2014 \u539f\u7248\u662f `TMP_InputField`\uff09\u3002");
        }

        // ============================================================ 交互
        public void ToggleChoice(Item it, int idx, Transform checkMark)
        {
            var sel = _selected[it.Name];
            if (it.Max <= 1)
            {
                bool was = sel.Contains(idx);
                sel.Clear();
                if (!was) sel.Add(idx);
                // 同一题的所有勾一起重刷（单选）
                var q = FindChildDeep(_content, it.Name);
                if (q != null)
                    for (int i = 0; i < q.childCount; i++)
                    {
                        var row = q.GetChild(i);
                        if (!row.name.StartsWith("Checkbox")) continue;
                        var chk = row.Find("Toggle/CheckMark");
                        if (chk != null) chk.gameObject.SetActive(false);
                        int n = row.name == "Checkbox" ? 0 : ParseSuffix(row.name);
                        if (n >= 0 && sel.Contains(n) && chk != null) chk.gameObject.SetActive(true);
                    }
            }
            else
            {
                if (sel.Contains(idx)) { sel.Remove(idx); ForgetSelected(it, idx); }
                else
                {
                    // 原版满了是「踢掉**最早选的那个**」不是拒绝（`MultipleChoiceQuestionItem.Initialize` 的 b__0：
                    // `if (selectedOptions.Count >= maxSelectedOptions) { first = First(); first.toggle.isOn = false; Remove(first); }`）
                    if (sel.Count >= it.Max) DropFirstSelected(it, sel);
                    sel.Add(idx); RememberSelected(it, idx);
                }
                if (checkMark != null) checkMark.gameObject.SetActive(sel.Contains(idx));
            }
            RefreshSubmitState();
        }

        public void SetScore(string qid, int idx)
        {
            // 🔴 **2026-10-18（主对话裁定 · 按原版 `allowClickWhenAlreadySelected = 0` 订正）**：
            //   原版评分钮**已选中再点 = 什么都不做**（不播音、不改分、**不取消**）。
            //   改前这里是 `_score[qid] == idx + 1 ? 0 : idx + 1`（「再点一次 = 取消」）——
            //   那是**我们自设计的语义**，已删。现在写入是幂等的；同分再点由
            //   `WindowButton.allowClickWhenAlreadySelected = false` 的守卫挡在派发之前（连声音一起）。
            //   ⚠️ 改分（点**别的**分值）照旧——那条路 `isOn` 为假、守卫不收。
            _score[qid] = idx + 1;
            BuildSurvey();                                        // 重画这一题（Highlight 只有一个亮）
        }

        /// <summary>`AllRequiredAnswered`：原版 `OnAnswer` 的 `Enumerable.All(...)` 等价物。
        /// ✅ **2026-10-17（`N48③`）**：开放题**已参与**（文本输入已接；非空才算答）。
        /// ⚠️ 输入能力是纯字符流（无光标/选区/多行），但「答没答」这条判据与原版同义。</summary>
        bool AllRequiredAnswered()
        {
            foreach (var sec in Sections)
                foreach (var it in sec.Items)
                {
                    if (!IsRequiredQuestion(it.Name)) continue;
                    if (it.Kind == ItemKind.Choice)
                    {
                        HashSet<int> s;
                        if (!_selected.TryGetValue(it.Name, out s) || s.Count == 0) return false;
                    }
                    else if (it.Kind == ItemKind.Numeric)
                    {
                        int v;
                        if (!_score.TryGetValue(it.Name, out v) || v == 0) return false;
                    }
                    else if (it.Kind == ItemKind.Open)
                    {
                        string t;
                        if (!_text.TryGetValue(it.Name, out t) || string.IsNullOrEmpty(t)) return false;
                    }
                }
            return true;
        }

        void RefreshSubmitState()
        {
            ApplyVisibility();                                    // 原版每次答案变化 ⇒ 每条 `OnQuestionAnswered.OnAnswered` 重算一遍显隐（2026-10-28 B93_D4）
            SubmitInteractable = AllRequiredAnswered();
            // 原版：`Start` 里出厂 `interactable = 0`，`OnAnswer` 里 `= All(...)`。
            // 我们这一层用「提交钮的按钮底染暗」当视觉态（没有 uGUI 的 `ColorBlock.m_DisabledColor`）。
        }

        /// <summary>原版 `Submit`：本地校验 → 收答案 → 弹「感谢」→ 关窗。
        /// 🔴 **上报仍未实现**（原版 `UploadOnlineDemoData` → PlayFab，本地没有后端）⇒ ⛔ 不发送、不假装已上报官方。
        /// <para>🔶 自己设计（非原版）：本地校验通过后先把本次作答落到本机 SaveCenter `_ours_FeedbackSubmissions`
        /// （只留最近 20 次，状态恒为 `local_only_not_uploaded`）。落盘不可用 / 失败 ⇒ 只留在本进程内存并如实出声；
        /// 无论落盘结果如何，随后照原版弹「感谢」+ `Close()`（UI 流程不变，⛔ 保存失败不打断玩家）。</para></summary>
        public void Submit()
        {
            if (!AllRequiredAnswered())
            {
                Debug.LogWarning("[GiveFeedback] 还有必答题没答 ⇒ 原版这一刻 `submitButton.interactable = false`，"
                               + "点它不会有反应。**本窗照此不提交**。");
                return;
            }

            // 🔶 自己设计（非原版）：本地留存。整段吞异常（只出声）—— 保存失败绝不抛进 UI、不影响其后的「感谢」窗。
            FeedbackSubmissionRecord record = null;
            string captureError = null;
            try { record = CaptureSubmission(); }
            catch (System.Exception e) { captureError = e.GetType().Name + ": " + e.Message; }

            if (record != null)
            {
                bool kept = false;
                bool saved = false;
                string detail = null;
                try { saved = FeedbackLocalStore.Record(record, out kept, out detail); }
                catch (System.Exception e)
                {
                    detail = "FeedbackLocalStore.Record 抛异常：" + e.GetType().Name + ": " + e.Message;
                }
                try
                {
                    if (saved)
                        Debug.Log("[GiveFeedback] 问卷已保存到本机（🔶 离线自设计，未上报官方/云）：本次 " + record.answers.Count + " 道题作答 · "
                                + detail + "。原版 `UploadOnlineDemoData` → PlayFab 没有实现，**没有发送任何数据**。");
                    else if (kept)
                        Debug.LogWarning("[GiveFeedback] 问卷**没能保存到本机磁盘**：" + detail + " ⇒ 本次 " + record.answers.Count
                                       + " 道题作答只保留在本进程内存里（重启会丢；未上报官方/云）。");
                    else
                        Debug.LogWarning("[GiveFeedback] 问卷**未能保存到本机**：" + detail + " ⇒ 本次 " + record.answers.Count
                                       + " 道题作答没有留存（未上报官方/云）。");
                }
                catch (System.Exception) { /* 只读诊断属性出问题也不影响 UI 流程 */ }
            }
            else
            {
                Debug.LogWarning("[GiveFeedback] 问卷**未能保存到本机**：收答案时出错（" + (captureError ?? "未知") + "）⇒ 本次作答没有留存（未上报官方/云）。");
            }
            // 原版 `UploadOnlineDemoData` / `GameAnalytics.SendFeedbackEvent` 仍未实现：上面只写本机，不发送任何东西。

            // 🔴 **2026-10-19（本批 · `N48②` · 铁律 5 就地订正）**：这里原来有一条兜底
            //   「`Demo/FeedbackSurvey/OnSubmitMessage` 本地没有官方译文 ⇒ 回 `Demo/Feedback/Thanks`」——
            //   **已过期**：官方 13 语言表现读有该键（en `Thank you for your time!` / zh `感谢您的时间！`）
            //   ⇒ 直接走 `Loc.T`（`Term()`），⛔ 不再拿另一条键顶替原版那一条。
            var thanks = Term(ThanksTerm);
            var ok = Term(ThanksButtonTerm);
            var mgr = Manager;
            if (mgr != null) mgr.ShowPopUp(thanks, ok);
            Close();
        }

        // ============================================================ 小工具
        Label Text(Transform parent, PxRect r, string s, Color color, string name, float fontPx, int q,
                   float minPx, float maxPx, float basePx, int align,
                   TmpFont.Face face = TmpFont.Face.LatinCardBody)   // ✅ 已复刻（2026-11-05 · B148-W6）：缺省面 Cjk→Pragati（判据 `B144` §1·1；中文仍由 `Label.ActualFace` 翻回 CJK）
        {
            // 🔴 **2026-10-17（A1024③）**：可选字体面 —— 默认 `Cjk` ⇒ 旧调用点零行为变化。
            var lb = MenuDraw.Text(parent, r, s, color, name, fontPx, q, r.W, minPx, maxPx, basePx, face: face);
            if (lb != null)
            {
                if (align == 1) MenuDraw.AlignLeft(lb, r);
                else if (align == 2) MenuDraw.AlignRight(lb, r);
            }
            return lb;
        }

        /// <summary>🆕 **2026-10-19（本批 · `N48②`）**：本窗**唯一**的词条取值口 —— 走 `Loc.T`。
        /// <para>判据：官方 13 语言表（`Resources/official_loc_13lang.json`，10,862 键）里
        /// `Demo/FeedbackSurvey/*` **67 条全在**；本窗引用的 74 条 `Demo/*` / `MenuDeck/*` 键 **74/74 命中**。
        /// `Loc.T` 在 zh/en 两档的最后一级就是这张表（`Core/Loc.cs` 的 `OfficialCurrent` ⇒ `OfficialCurrent`）。</para>
        /// <para>⚠️ 取不到（`Loc.T` 原样返回键名）⇒ **显示键名** + 出声一次/键（⛔ 不自译、不编文案；
        /// `fallback` 只在「键为空串」那种非法输入时用，正常路径**永远轮不到**）。</para></summary>
        static string Term(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            var v = Loc.T(key);
            if (!string.IsNullOrEmpty(v) && !string.Equals(v, key, System.StringComparison.Ordinal)) return v;
            if (_termWarned.Add(key))
                Debug.LogWarning("[GiveFeedback] 词条 `" + key + "` 在 `Loc.T` 里取不到（官方 13 语言表也没有）"
                               + " ⇒ **界面上显示键名**（⛔ 不自译、不编文案）。");
            return key;
        }
        static readonly HashSet<string> _termWarned = new HashSet<string>();

        string OptionText(Opt o)
        {
            // 🔴 **2026-10-19（本批 · `N48②` · 铁律 5）就地订正**：原文写「答案文案 `Demo/FeedbackSurvey/S*Ax`
            //   本地没有 ⇒ 显示 **option id**」—— **已过期**：官方表里那 41 条答案键全在（中英齐全）。
            //   ⇒ 一律 `Loc.T`；取不到才显示**键名** + 出声（⛔ 不再印 option id）。
            return Term(o.Term, o.Id);
        }

        Transform FindChildDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static int ParseSuffix(string n)
        {
            int a = n.IndexOf('('), b = n.IndexOf(')');
            if (a < 0 || b < a) return -1;
            int v;
            return int.TryParse(n.Substring(a + 1, b - a - 1), out v) ? v : -1;
        }

        // ============================================================ 取图 / 出声（不静默）
        Texture2D Tex(string name, string what)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t == null && !MissingArt.Contains(name))
            {
                MissingArt.Add(name);
                Debug.LogWarning("[GiveFeedback] 图取不到：`" + name + "`（" + what + "）⇒ **这一件没画**"
                               + "（`MenuDraw.Rect/Nine/Tiled` 对 `tex == null` 是静默返回 null）。"
                               + "导入器：`工具/import_original_art.py` 的 `MENU_IMAGES`");
            }
            return t;
        }

        // ============================================================ 自检读口
        public Transform DarkNode { get { return _dark; } }
        public Transform WindowNode { get { return _window; } }
        public Transform PanelNode { get { return _panel; } }
        public Transform MaskNode { get { return _mask; } }
        public Transform FillNode { get { return _fill; } }
        public Transform TitleNode { get { return _title; } }
        public Transform SubtitleNode { get { return _subtitle; } }
        public Transform SubmitNode { get { return _submit; } }
        public Transform CloseNode { get { return _close; } }
        public Transform FreeFeedbackNode { get { return _free; } }
        public Transform ScrollNode { get { return _scrollNode; } }
        public Transform ContentNode { get { return _content; } }
        public Label TitleLabel { get { return _titleLabel; } }
        public Label SubtitleLabel { get { return _subtitleLabel; } }
        public Label SubmitLabel { get { return _submitLabel; } }
        public MenuScroll Scroll { get { return _scroll; } }
        public int AnswerCount { get { int n = 0; foreach (var kv in _selected) n += kv.Value.Count; return n + _score.Count; } }

        public string DebugDump()
        {
            return "title=\"" + (_titleLabel != null ? _titleLabel.Text : "-") + "\""
                 + " sections=" + Sections.Length
                 + " choiceRows=" + CountChoiceRows()
                 + " submit=" + SubmitInteractable
                 + " answers=" + AnswerCount
                 + " scroll=" + (_scroll != null ? _scroll.Offset.ToString("F1") : "-")
                 + " missingArt=" + MissingArt.Count;
        }

        public static int CountChoiceRows()
        {
            int n = 0;
            foreach (var s in Sections) foreach (var it in s.Items) if (it.Kind == ItemKind.Choice) n += it.Opts.Length;
            return n;
        }

        // ============================================================ 追加区 · 2026-10-28（B93_D4 · 账 280 / 535 / 538 / 539 / 541 / 543）
        //
        //  原版这一族是**对象模型**：`FeedbackQuestionItem`（抽象基类，持 `Answer` + 两条事件 + `Answered`）
        //  ＋ 三个子类（`MultipleChoiceQuestionItem` / `NumericFeedbackQuestion` / `OpenEndedQuestionItem`）
        //  ＋ `OnQuestionAnswered`（跨题条件显隐）＋ `GiveFeedbackMenuDemo`（宿主：Initialize/订阅/OnAnswer/Submit/Close）。
        //  本窗把问卷**数据化**（`Sections[].Items[]`）⇒ 这里把原版那几层的**行为**补上，宿主对象仍是本窗。
        //  判据（逐条现读）：`cpp2il/out_cpp2il_dev_ilspy/FeedbackQuestionItem.cs`（`Answered` getter + `SetAnswer`）、
        //  `decomp_full/FeedbackQuestionItem__SetAnswer.c`、`MultipleChoiceQuestionItem.cs:180-330`、
        //  `NumericFeedbackQuestion.cs:51-171`、`OpenEndedQuestionItem.cs:8-14`、
        //  `decomp_full/OnQuestionAnswered__{Start,OnAnswered,OnDestroy}.c`、`decomp_full/GiveFeedbackMenuDemo__{Open,Close}.c`。
        //
        //  ⚠️ 为什么不把 `isRequiredIfEnabled` 塞进 `Item` 结构：`Item` / `Sections` 定义在本文件上半段，
        //     加字段会让下面所有账落点（558/599/643/689/843）整体位移（铁律 18·b 的同一条纪律）⇒ 这里用**旁挂表**。

        /// <summary>原版 `FeedbackQuestionItem.isRequiredIfEnabled`（`+0x29`）**为真的那 5 道** ——
        /// prefab 逐份实读（`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_*.json` 的 `isRequired` / `isRequiredIfEnabled` 两列）：
        /// <code>
        /// S4Q2 (0/1) · S4Q2_Extra (0/1) · S4Q3 (0/1) · S4Q3_extra (0/1) · S4Q4 (0/1)
        /// 其余 16 道全部 (1/0)  —— S1Q1 S2Q1..S2Q4 S3Q1..S3Q10 S4Q1
        /// </code>
        /// ⇒ 「必答」这件事**不是**看我们数据里的 `Required` 一格：那 5 道是**看得见才必答**。</summary>
        static readonly HashSet<string> _requiredIfEnabled = new HashSet<string>(System.StringComparer.Ordinal)
        { "S4Q2", "S4Q2_Extra", "S4Q3", "S4Q3_Extra", "S4Q4" };

        /// <summary>原版 `OnQuestionAnswered` 的**依赖表** —— 5 份 prefab 实例逐字段实读
        /// （2026-10-28 由 `m_Script → m_ClassName` 反查 `questionItem`，由 RT 的 `m_GameObject` 反查 `objectToEnable`）：
        /// <code>
        /// 实例 MB pid               questionItem（组件的 questionId）  objectToEnable        enableIfAnswered  questionFilter
        /// -4634440272722734642      S4Q3                             S4Q3_Extra            1                 "Other"
        ///  3452005510164369870      S4Q1                             S4Q4                  1                 "Yes"
        ///  5543340576972919246      S4Q1                             S4Q2                  1                 "Yes"
        ///  6452858811180306894      S4Q1                             S4Q3                  1                 "Yes"
        ///  7419885581804622286      S4Q2                             S4Q2_Extra            1                 "Other"
        /// </code></summary>
        public struct VisibilityRule { public string Question, Target, Filter; public bool EnableIfAnswered; }

        /// <summary>见上表的注释（顺序照 prefab 的 `MonoBehaviour_*` 文件序遍历）。</summary>
        public static readonly VisibilityRule[] VisibilityRules =
        {
            new VisibilityRule { Question = "S4Q3", Target = "S4Q3_Extra", Filter = "Other", EnableIfAnswered = true },
            new VisibilityRule { Question = "S4Q1", Target = "S4Q4",       Filter = "Yes",   EnableIfAnswered = true },
            new VisibilityRule { Question = "S4Q1", Target = "S4Q2",       Filter = "Yes",   EnableIfAnswered = true },
            new VisibilityRule { Question = "S4Q1", Target = "S4Q3",       Filter = "Yes",   EnableIfAnswered = true },
            new VisibilityRule { Question = "S4Q2", Target = "S4Q2_Extra", Filter = "Other", EnableIfAnswered = true },
        };

        /// <summary>被 `OnQuestionAnswered` 规则**关掉**的题（原版那件 GameObject 的 `activeSelf == false`）。</summary>
        readonly HashSet<string> _hidden = new HashSet<string>(System.StringComparer.Ordinal);

        /// <summary>原版 `FeedbackQuestionItem.m_OnAnswer`（`+0x38`）/ `m_AfterAnswer`（`+0x40`）两条事件。
        /// ⚠️ 原版**确实是两条**：`OnQuestionAnswered.Start` 订阅前者、`GiveFeedbackMenuDemo.Open` 订阅后者
        /// （判据 = `OnQuestionAnswered__Start.c` 里 `Delegate.Combine(lVar1+0x38, …)` 与
        ///  `GiveFeedbackMenuDemo.Open` 里 `obj7 = array[obj5] + 64` ⇒ `+0x40`）。
        /// 🔴 **本窗不建这两条事件**：我们的答案是**从 `_selected/_score/_text` 现算**的（`AnswerOf`），
        /// 每次变化都汇到 `RefreshSubmitState` ⇒ 在那里**整表重算显隐**（`ApplyVisibility`）就等价于原版
        /// 「`m_OnAnswer` → `OnQuestionAnswered.OnAnswered`」＋「`m_AfterAnswer` → `GiveFeedbackMenuDemo.OnAnswer`」两条订阅。
        /// ⛔ 别为了「看起来像」再加一对没人订阅的事件（死 API）。</summary>

        /// <summary>选中序（原版 `selectedOptions` 是 `List`，`First()` 取的是**最早选的那个**）。
        /// `_selected` 是 `HashSet` ⇒ 没有序 ⇒ 这里旁挂一份。</summary>
        readonly Dictionary<string, List<int>> _order = new Dictionary<string, List<int>>();

        void RememberSelected(Item it, int idx)
        {
            List<int> l;
            if (!_order.TryGetValue(it.Name, out l)) { l = new List<int>(); _order[it.Name] = l; }
            if (!l.Contains(idx)) l.Add(idx);
        }

        void ForgetSelected(Item it, int idx)
        {
            List<int> l;
            if (_order.TryGetValue(it.Name, out l)) l.Remove(idx);
        }

        /// <summary>原版 `MultipleChoiceQuestionItem.Initialize` 的 b__0 里那一段：满了 ⇒ 把**最早选的**那个取消掉。
        /// 序取 `_order`（插入序）；`_order` 不可用（单选清空过 / 老状态）⇒ 退回「序最小的那个」并出声一次。</summary>
        void DropFirstSelected(Item it, HashSet<int> sel)
        {
            List<int> l;
            if (_order.TryGetValue(it.Name, out l))
                for (int i = 0; i < l.Count; i++)
                    if (sel.Contains(l[i])) { sel.Remove(l[i]); l.RemoveAt(i); return; }
            int min = int.MaxValue;
            foreach (int v in sel) if (v < min) min = v;
            if (min != int.MaxValue)
            {
                sel.Remove(min);
                if (_warnedDropOrder.Add(it.Name))
                    Debug.LogWarning("[GiveFeedback] `" + it.Name + "` 选满时找不到「最早选的那个」（`_order` 已被单选清过）"
                                   + " ⇒ 按**序最小的选项**踢掉；原版踢的是 `selectedOptions.First()` = 插入序第一个。");
            }
        }
        static readonly HashSet<string> _warnedDropOrder = new HashSet<string>();

        /// <summary>原版 `FeedbackQuestionItem.Answer`（`+0x30`）。三类语义逐条照抄赋值点：
        /// Choice = `string.Join(";", selectedOptions.Select(x =&gt; x.id)).Trim()`；
        /// Numeric = `(toggleNumber).ToString()`；Open = 输入框原文。空串 = 未答。</summary>
        public string AnswerOf(string qid)
        {
            var it = FindItem(qid);
            if (!it.HasValue) return "";
            switch (it.Value.Kind)
            {
                case ItemKind.Choice:
                    HashSet<int> sel;
                    if (!_selected.TryGetValue(qid, out sel) || sel.Count == 0) return "";
                    var ids = new List<string>();
                    for (int i = 0; i < it.Value.Opts.Length; i++)
                        if (sel.Contains(i)) ids.Add(it.Value.Opts[i].Id);
                    return string.Join(";", ids.ToArray()).Trim();
                case ItemKind.Numeric:
                    int v;
                    return _score.TryGetValue(qid, out v) && v > 0 ? v.ToString() : "";
                case ItemKind.Open:
                    string t;
                    return _text.TryGetValue(qid, out t) ? (t ?? "") : "";
                default:
                    return "";
            }
        }

        /// <summary>现在看得见吗（= 原版那件 GameObject 的 `activeSelf`）。</summary>
        public bool Visible(string qid) { return !_hidden.Contains(qid); }

        /// <summary>原版 `FeedbackQuestionItem.Answered` 三段（`cpp2il/.../FeedbackQuestionItem.cs` 的 getter）：
        /// `isRequired` ⇒ `!IsNullOrEmpty(Answer)`；否则 `isRequiredIfEnabled` ⇒ **只有自身 active 才要求**，关着恒真；其余恒真。
        /// <para>本例这两档互斥（prefab 里那 5 道是 0/1、其余 16 道是 1/0）⇒ 先判 `isRequiredIfEnabled` 等价。</para></summary>
        public bool Answered(string qid)
        {
            if (!IsRequiredQuestion(qid)) return true;
            return !string.IsNullOrEmpty(AnswerOf(qid));
        }

        /// <summary>「这道题现在算不算必答」—— 两个必答档 + **关着就不要求**（`isRequiredIfEnabled` 与 `activeSelf` 那一格）。</summary>
        public bool IsRequiredQuestion(string qid)
        {
            if (_requiredIfEnabled.Contains(qid)) return Visible(qid);
            var it = FindItem(qid);
            return it.HasValue && it.Value.Required;
        }

        /// <summary>按 `Name` 找题（16 + 5 道，含 Header）。</summary>
        public Item? FindItem(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int s = 0; s < Sections.Length; s++)
                for (int i = 0; i < Sections[s].Items.Length; i++)
                    if (string.Equals(Sections[s].Items[i].Name, name, System.StringComparison.Ordinal))
                        return Sections[s].Items[i];
            return null;
        }

        /// <summary>原版 `OnQuestionAnswered.OnAnswered` / `Start` 里**同一个式子**（两处方法体逐句相同）：
        /// `objectToEnable.SetActive(Answered(questionItem) == enableIfAnswered
        ///                          &amp;&amp; (IsNullOrEmpty(questionFilter) || Answer(questionItem).Contains(questionFilter)))`。
        /// <para>`Start` 另做「订阅 + 初始算一次」、`OnDestroy` 退订 —— 我们由本窗每次答案变化后**整表重算**
        /// （等价：原版那 5 条各自独立，不级联；一轮即可）。</para></summary>
        public void ApplyVisibility()
        {
            for (int i = 0; i < VisibilityRules.Length; i++)
            {
                var r = VisibilityRules[i];
                bool filterOk = string.IsNullOrEmpty(r.Filter) || AnswerOf(r.Question).Contains(r.Filter);
                bool show = Answered(r.Question) == r.EnableIfAnswered && filterOk;
                if (show) _hidden.Remove(r.Target); else _hidden.Add(r.Target);
                ApplyVisible(r.Target, show);
            }
        }

        /// <summary>把某道题的节点按显隐设置。视口外没建出来的题**跳过**（滚到那儿时 `BuildSurvey` 会重建并重算）。</summary>
        void ApplyVisible(string qid, bool show)
        {
            var node = FindChildDeep(_content, qid);
            if (node == null) return;
            if (node.gameObject.activeSelf != show) node.gameObject.SetActive(show);
        }

        /// <summary>原版 `GiveFeedbackMenuDemo.Close()`：
        /// `if (!questionsItems.Any(Answered)) base.Close();` ——「还有必答题没答」才弹询问；
        /// 否则 `ShowPopUp(onCloseKey, localizeTexts:true, closeOnEsc:true,
        ///                primaryButton("MainMenu/General/OK", null), secondButton("Demo/Feedback/CloseThanksPopup", () =&gt; { HidePopUp(); base.Close(); }))`。
        /// <para>🔴 我们**没有** override `Close()`：`WindowsManager.CloseAll` 会调 `w.Close()`
        /// （`WindowsManager.cs:377/671`）⇒ override 会让「关全部窗」弹出确认框。⇒ 关窗钮改走本方法
        /// （`MenuDraw.Hit(... RequestClose ...)`），ESC 仍直落 `Close()`。**这是实现上的一处偏离，如实记**。</para></summary>
        public void RequestClose()
        {
            if (AllRequiredAnswered()) { Close(); return; }
            var mgr = Manager;
            if (mgr == null)
            {
                Debug.LogWarning("[GiveFeedback] 原版 `Close` 这一档要弹「还有必答题没答」的确认框，但没有 `WindowsManager` ⇒ 直接关");
                Close();
                return;
            }
            mgr.ShowPopUp(Term(OnCloseTerm), Term("MainMenu/General/OK"), null,
                          Term(ThanksButtonTerm), Close);
        }

        /// <summary>自检读口：当前被规则关掉的题（原版 = 那些 `objectToEnable.activeSelf == false` 的件）。</summary>
        public int HiddenCount { get { return _hidden.Count; } }

        /// <summary>自检口：把作答态清成「刚建窗」那一档，**不建任何节点**（`Build()` 需要 `MenuScroll/PointerLayer`，
        /// 编辑器自检宿主里不一定齐）。等价于 `BuildChoice/BuildNumeric` 第一次跑时那两句
        /// `if (!_selected.ContainsKey(...)) _selected[...] = new HashSet&lt;int&gt;();`。
        /// ⚠️ 只给自检用；生产路径仍由 `Build()` / `BuildChoice()` 建。</summary>
        public void ResetAnswersForTest()
        {
            _selected.Clear(); _score.Clear(); _text.Clear(); _order.Clear(); _hidden.Clear();
            for (int s = 0; s < Sections.Length; s++)
                for (int i = 0; i < Sections[s].Items.Length; i++)
                {
                    var it = Sections[s].Items[i];
                    if (it.Kind == ItemKind.Choice) _selected[it.Name] = new HashSet<int>();
                    else if (it.Kind == ItemKind.Numeric) _score[it.Name] = 0;
                }
            ApplyVisibility();
            RefreshSubmitState();
        }

        /// <summary>自检口：直接给某道开放题写作答（生产路径 = `BeginEditOpen` 的 `PointerLayer.BeginText` 回调）。</summary>
        public void SetOpenAnswerForTest(string qid, string text)
        {
            _text[qid] = text ?? "";
            RefreshSubmitState();
        }

        // ============================================================ 追加区 · 会话453 · 本地留存（🔶 自己设计，非原版）
        //   原版 `Submit` 收齐答案后只走 PlayFab 上报；关服后没有后端。这里**只把自己收齐的问卷作答落到本机**，
        //   ⛔ 不上报、不声称已提交给官方。持久化 / 上界 / 诊断在文件末尾 `FeedbackLocalStore`。

        /// <summary>🔶 自己设计（非原版）：把当前作答采成一条本地记录。只收**已答**的题：选项按题面顺序记 id + 当档显示文案，
        /// 评分记 1–5 数值，开放题记输入原文（生产路径已 trim）。不夹带账号名 / 令牌 / 密码。</summary>
        FeedbackSubmissionRecord CaptureSubmission()
        {
            var rec = new FeedbackSubmissionRecord
            {
                submittedAtUtcMs = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                appVersion = Application.version ?? "",
                status = FeedbackLocalStore.StatusLocalOnly,
                uploaded = false,
                freeFeedback = _freeText ?? "",
            };
            foreach (var sec in Sections)
                foreach (var it in sec.Items)
                {
                    switch (it.Kind)
                    {
                        case ItemKind.Choice:
                            {
                                HashSet<int> sel;
                                if (!_selected.TryGetValue(it.Name, out sel) || sel == null || sel.Count == 0) break;
                                var a = new FeedbackAnswerRecord
                                {
                                    questionId = it.Name,
                                    questionText = QuestionText(it),
                                    kind = "choice",
                                };
                                if (it.Opts != null)
                                    for (int i = 0; i < it.Opts.Length; i++)
                                        if (sel.Contains(i))
                                            a.selected.Add(new FeedbackOptionRecord
                                            { id = it.Opts[i].Id ?? "", text = Term(it.Opts[i].Term, it.Opts[i].Id) });
                                if (a.selected.Count > 0) rec.answers.Add(a);
                                break;
                            }
                        case ItemKind.Numeric:
                            {
                                int v;
                                if (!_score.TryGetValue(it.Name, out v) || v <= 0) break;
                                rec.answers.Add(new FeedbackAnswerRecord
                                {
                                    questionId = it.Name,
                                    questionText = QuestionText(it),
                                    kind = "score",
                                    score = v,
                                });
                                break;
                            }
                        case ItemKind.Open:
                            {
                                string t;
                                if (!_text.TryGetValue(it.Name, out t) || string.IsNullOrEmpty(t)) break;
                                rec.answers.Add(new FeedbackAnswerRecord
                                {
                                    questionId = it.Name,
                                    questionText = QuestionText(it),
                                    kind = "open",
                                    text = t,
                                });
                                break;
                            }
                    }
                }
            return rec;
        }

        /// <summary>🔶 自己设计（非原版）：题干显示文案 —— 普通题取自己的 `TitleTerm`；评分题 S2Q1/S2Q2 在 prefab 里
        /// 题干挂在相邻的 `&lt;题号&gt; Header` 上（本窗 `Num` 项自身 `TitleTerm` 为空）⇒ 回查同段 Header。
        /// 取不到才退回题号。</summary>
        static string QuestionText(Item it)
        {
            if (!string.IsNullOrEmpty(it.TitleTerm) || !string.IsNullOrEmpty(it.TitleEn))
                return Term(it.TitleTerm, it.TitleEn);
            string headerName = it.Name + " Header";
            foreach (var sec in Sections)
                foreach (var h in sec.Items)
                    if (h.Kind == ItemKind.Header && string.Equals(h.Name, headerName, System.StringComparison.Ordinal))
                        return Term(h.TitleTerm, h.TitleEn);
            return it.Name ?? "";
        }

        /// <summary>只读诊断：最近一次本地留存尝试是否真的写盘成功（🔶 离线自设计；初值 false = 本进程还没成功写过）。</summary>
        public bool LastLocalSaveOk { get { return FeedbackLocalStore.LastLocalSaveOk; } }
        /// <summary>只读诊断：当前历史里已确认落盘的条数（≤ 20）。</summary>
        public int LocalSavedCount { get { return FeedbackLocalStore.LocalSavedCount; } }
        /// <summary>只读诊断：当前本进程内存历史条数（含未落盘的）。</summary>
        public int LocalMemoryCount { get { return FeedbackLocalStore.MemoryCount; } }
    }

    // ============================================================ 反馈问卷 · 本地留存 DTO / 仓库
    //  🔶 自己设计（非原版）：原版 `GiveFeedbackMenuDemo.Submit` 只把答案送 PlayFab（`UploadOnlineDemoData`）+ GameAnalytics，
    //  本地不存问卷历史。官方后端已不在 ⇒ 本机留存一份**只写本机、绝不上报**的历史。
    //  · key = `_ours_FeedbackSubmissions`（`_ours_` 前缀由 SaveKeys.IsKnown 放行，不改 51 条原版键表）
    //  · 形状 = FeedbackSubmissionsFile { schema, submissions: [FeedbackSubmissionRecord] }，由 SaveCenter.Set 套 `_v` 信封原子写盘
    //  · 上限 = 最近 MaxHistory=20 条；每条 ≤ MaxAnswersPerRecord 道题；每题 ≤ MaxSelectedOptionsPerAnswer 个选项；字符串按 Max*Len 截断
    //  · 状态恒为 `local_only_not_uploaded` / `uploaded=false` —— 没有上传代码，也不声称已提交官方
    //  · 落盘不可用 / 失败 ⇒ 记录留在本进程内存并出声，**不抛进 UI**；`LastLocalSaveOk=false` 如实反映
    //  ⚠️ DTO 放文件级（不嵌进 MonoBehaviour / 静态类）：JsonUtility 对嵌套类型支持各版本不一，全部是普通 [Serializable] 类。

    /// <summary>🔶 离线自设计：问卷某道选择题里被勾选的一个选项（原版 option id + 当档显示文案）。</summary>
    [System.Serializable]
    public class FeedbackOptionRecord
    {
        public string id = "";
        public string text = "";
    }

    /// <summary>🔶 离线自设计：问卷一道已答题的作答。`kind` = "choice"（看 `selected`）/ "score"（看 `score`）/ "open"（看 `text`）。</summary>
    [System.Serializable]
    public class FeedbackAnswerRecord
    {
        public string questionId = "";       // Item.Name（prefab 题号，如 S2Q3 / S4Q2_Extra）
        public string questionText = "";     // 当档显示题干（Loc.T）
        public string kind = "choice";       // choice | score | open
        public List<FeedbackOptionRecord> selected = new List<FeedbackOptionRecord>();
        public int score;                    // 评分题 1–5；非评分为 0
        public string text = "";             // 开放题输入原文（生产路径已 trim）；非开放题为空
    }

    /// <summary>🔶 离线自设计：一次本地留存的问卷作答（⛔ 不是已上报记录：`uploaded` 恒 false，`status` 恒 `local_only_not_uploaded`）。</summary>
    [System.Serializable]
    public class FeedbackSubmissionRecord
    {
        public long submittedAtUtcMs;        // 本地校验通过 / 收答案那一刻的 UTC 毫秒
        public string appVersion = "";       // Application.version（复刻客户端版本；取不到为空串）
        public string status = FeedbackLocalStore.StatusLocalOnly;
        public bool uploaded;                // 恒 false —— 没有上传
        public string freeFeedback = "";     // 旧版 `Free feedback` 隐藏框的文本（出厂关着，通常为空）
        public List<FeedbackAnswerRecord> answers = new List<FeedbackAnswerRecord>();
    }

    /// <summary>🔶 离线自设计：SaveCenter `_ours_FeedbackSubmissions` 的 payload（外面由 SaveCenter 套 `_v` 信封）。</summary>
    [System.Serializable]
    public class FeedbackSubmissionsFile
    {
        public int schema = FeedbackLocalStore.Schema;
        public List<FeedbackSubmissionRecord> submissions = new List<FeedbackSubmissionRecord>();
    }

    /// <summary>🔶 自己设计（非原版）：反馈问卷的**本机留存仓库**（只写 SaveCenter `_ours_FeedbackSubmissions`，不联网）。
    /// <para>原版 `GiveFeedbackMenuDemo.Submit` 不落盘；官方后台已不在 ⇒ 离线复刻把作答留在本机，⛔ 不冒充已上报官方。</para>
    /// <para>只读诊断：<see cref="MemoryCount"/>（内存历史条数）· <see cref="LocalSavedCount"/>（其中已确认落盘的条数）·
    /// <see cref="UnsavedMemoryCount"/>（只在内存、未落盘的条数）· <see cref="LastLocalSaveOk"/> / <see cref="LastLocalSaveError"/>。</para>
    /// <para>落盘门沿用 <see cref="SaveCenter.StoreOn"/>：Editor 批处理 / 没设 `OverrideRoot` 的进程 ⇒ 不读不写玩家真档，只留内存并出声。</para></summary>
    public static class FeedbackLocalStore
    {
        /// <summary>🔶 离线新增的存档键（`_ours_` 前缀由 `SaveKeys.IsKnown` 放行，不改 51 条原版键表）。</summary>
        public const string Key = SaveKeys.OursPrefix + "FeedbackSubmissions";   // "_ours_FeedbackSubmissions"
        public const int Schema = 1;
        public const int MaxHistory = 20;
        public const int MaxAnswersPerRecord = 32;
        public const int MaxSelectedOptionsPerAnswer = 16;
        public const int MaxAppVersionLen = 64;
        public const int MaxQuestionIdLen = 64;
        public const int MaxQuestionTextLen = 320;
        public const int MaxOptionIdLen = 64;
        public const int MaxOptionTextLen = 200;
        public const int MaxTextLen = 500;       // 与 PointerLayer.BeginText 的开放题 / 旧自由反馈框上限一致
        public const int MaxKindLen = 16;
        /// <summary>记录状态：只在本机、未上报官方或云。⛔ 本仓库没有任何上传路径。</summary>
        public const string StatusLocalOnly = "local_only_not_uploaded";

        static readonly List<FeedbackSubmissionRecord> _records = new List<FeedbackSubmissionRecord>();
        static bool _diskLoaded;                  // 本进程是否已从盘载入（StoreOn=false 时不算尝试，等真允许写盘再读）
        static int _confirmedCount;               // `_records` 最旧前缀里已确认落盘的条数（0.._records.Count）
        static bool _lastLocalSaveOk;             // 本进程还没成功写过 ⇒ 初值 false
        static string _lastLocalSaveError;

        /// <summary>本进程内存里保留的历史条数（≤ <see cref="MaxHistory"/>；含还没落盘的）。</summary>
        public static int MemoryCount { get { return _records.Count; } }
        /// <summary>内存历史里已确认落盘的条数（从盘载入成功 / 本次 SaveCenter.Set 成功）。恒 ≤ <see cref="MemoryCount"/>。</summary>
        public static int LocalSavedCount { get { return _confirmedCount; } }
        /// <summary>内存历史里**尚未落盘**的条数（落盘关着 / 写失败时 &gt; 0）。</summary>
        public static int UnsavedMemoryCount { get { return _records.Count - _confirmedCount; } }
        /// <summary>最近一次留存尝试是否真的写盘成功（初值 false = 本进程还没成功写过；写失败 / 落盘关着 ⇒ false）。</summary>
        public static bool LastLocalSaveOk { get { return _lastLocalSaveOk; } }
        /// <summary>最近一次没写成的原因（成功时为 null）。</summary>
        public static string LastLocalSaveError { get { return _lastLocalSaveError; } }
        /// <summary>历史档完整路径（只读诊断；不碰盘）。</summary>
        public static string FilePath { get { try { return SaveCenter.PathOf(Key); } catch (System.Exception) { return "?"; } } }

        /// <summary>记下一条问卷作答并尝试落盘。返回 true **仅当** `SaveCenter.Set` 确认写成功；
        /// `keptInMemory` = 这条记录此刻在本进程内存历史里（落盘关着 / 写失败 ⇒ true、返回 false）。
        /// 任何异常都在本层收住并转成 false + <paramref name="detail"/>，⛔ 不抛给 UI。</summary>
        public static bool Record(FeedbackSubmissionRecord record, out bool keptInMemory, out string detail)
        {
            keptInMemory = false;
            detail = null;
            if (record == null) { detail = "记录是 null"; return false; }
            try
            {
                record.status = StatusLocalOnly;   // 本仓库只收「只在本机、未上报」的记录
                record.uploaded = false;
                if (record.submittedAtUtcMs <= 0) record.submittedAtUtcMs = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                Normalize(record);
            }
            catch (System.Exception e)
            {
                _lastLocalSaveOk = false;
                _lastLocalSaveError = "整理待存记录失败：" + e.GetType().Name + ": " + e.Message;
                detail = _lastLocalSaveError;
                Debug.LogWarning("[FeedbackLocalStore] 问卷作答**未能留存**：" + detail + "（未上报官方/云）");
                return false;
            }

            try { EnsureDiskLoaded(); }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FeedbackLocalStore] 载入本机问卷历史出错（按空历史继续）：" + e.GetType().Name + ": " + e.Message);
            }

            _records.Add(record);
            TrimToCap();
            keptInMemory = _records.Count > 0 && ReferenceEquals(_records[_records.Count - 1], record);
            if (!keptInMemory)
            {
                _lastLocalSaveOk = false;
                _lastLocalSaveError = "记录未进入内存历史（上限 " + MaxHistory + "）";
                detail = _lastLocalSaveError;
                return false;
            }

            if (!SaveCenter.StoreOn)
            {
                _lastLocalSaveOk = false;
                _lastLocalSaveError = "SaveCenter.StoreOn=false（批处理 / 未设 OverrideRoot：本次不写盘，只保留在本进程内存）";
                detail = _lastLocalSaveError;
                Debug.LogWarning("[FeedbackLocalStore] 问卷作答未落盘：" + _lastLocalSaveError + " · 内存历史 " + MemoryCount
                               + " 条 · 已确认落盘 " + LocalSavedCount + " 条 · 未上报官方/云");
                return false;
            }

            try
            {
                var dto = new FeedbackSubmissionsFile { schema = Schema, submissions = new List<FeedbackSubmissionRecord>(_records) };
                if (SaveCenter.Set(Key, dto))
                {
                    _confirmedCount = _records.Count;
                    _lastLocalSaveOk = true;
                    _lastLocalSaveError = null;
                    detail = "key=" + Key + " · 本机历史 " + _records.Count + "/" + MaxHistory + " 条 · `" + FilePath + "`";
                    return true;
                }
                _lastLocalSaveOk = false;
                _lastLocalSaveError = SaveCenter.LastWriteError ?? "SaveCenter.Set 返回 false（原因见上一条 [SaveCenter] 日志）";
            }
            catch (System.Exception e)
            {
                _lastLocalSaveOk = false;
                _lastLocalSaveError = "SaveCenter.Set 抛异常：" + e.GetType().Name + ": " + e.Message;
            }
            detail = _lastLocalSaveError;
            Debug.LogWarning("[FeedbackLocalStore] 问卷作答**没能落盘**：" + detail + " ⇒ 只保留在本进程内存（未落盘 "
                           + UnsavedMemoryCount + " 条）· 未上报官方/云");
            return false;
        }

        /// <summary>自检用：清空本进程内存历史与「最近一次落盘」状态（⛔ 不碰盘；盘上档要清自己删或走 SaveCenter.Delete）。</summary>
        public static void ResetForTest()
        {
            _records.Clear();
            _confirmedCount = 0;
            _diskLoaded = false;
            _lastLocalSaveOk = false;
            _lastLocalSaveError = null;
        }

        // ------------------------------------------------------------ 内部

        /// <summary>懒载入盘上历史（只在 StoreOn=true 时读；批处理 / 编辑器不碰玩家真档）。
        /// 盘上记录比本进程「落盘不可用期间」暂存的待落盘记录旧 ⇒ 放前面；只保留最近 MaxHistory 条。</summary>
        static void EnsureDiskLoaded()
        {
            if (_diskLoaded) return;
            if (!SaveCenter.StoreOn) return;
            _diskLoaded = true;
            try
            {
                if (!SaveCenter.Exists(Key)) return;
                FeedbackSubmissionsFile dto = SaveCenter.Get<FeedbackSubmissionsFile>(Key);
                if (dto == null || dto.submissions == null)
                {
                    Debug.LogWarning("[FeedbackLocalStore] 本机问卷历史档存在但读不出来 ⇒ 本进程按空历史起步（原文件由 SaveCenter 处理，"
                                   + "下次成功保存时以内存历史为准）");
                    return;
                }
                var loaded = new List<FeedbackSubmissionRecord>();
                for (int i = 0; i < dto.submissions.Count; i++)
                {
                    var r = dto.submissions[i];
                    if (r == null) continue;
                    try { Normalize(r); } catch (System.Exception) { continue; }
                    loaded.Add(r);
                }
                int skip = System.Math.Max(0, loaded.Count - MaxHistory);
                int take = loaded.Count - skip;
                if (take > 0)
                {
                    _records.InsertRange(0, loaded.GetRange(skip, take));
                    _confirmedCount += take;
                    TrimToCap();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FeedbackLocalStore] 读本机问卷历史出错（按空历史继续）：" + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>只留最近 <see cref="MaxHistory"/> 条（从最旧的开始丢）；已确认落盘的是最旧前缀 ⇒ 同步扣减。</summary>
        static void TrimToCap()
        {
            while (_records.Count > MaxHistory)
            {
                _records.RemoveAt(0);
                if (_confirmedCount > 0) _confirmedCount--;
            }
            if (_confirmedCount > _records.Count) _confirmedCount = _records.Count;
            if (_confirmedCount < 0) _confirmedCount = 0;
        }

        /// <summary>🔶 离线自设计：入库 / 读回时统一按上界裁剪（字符串截断、列表裁短、null 列表补空），坏数据不抛。</summary>
        static void Normalize(FeedbackSubmissionRecord r)
        {
            if (r == null) return;
            r.appVersion = Clip(r.appVersion, MaxAppVersionLen);
            r.freeFeedback = Clip(r.freeFeedback, MaxTextLen);
            if (r.answers == null) r.answers = new List<FeedbackAnswerRecord>();
            for (int i = r.answers.Count - 1; i >= 0; i--)
                if (r.answers[i] == null) r.answers.RemoveAt(i);
            if (r.answers.Count > MaxAnswersPerRecord)
                r.answers.RemoveRange(MaxAnswersPerRecord, r.answers.Count - MaxAnswersPerRecord);
            for (int i = 0; i < r.answers.Count; i++)
            {
                var a = r.answers[i];
                a.questionId = Clip(a.questionId, MaxQuestionIdLen);
                a.questionText = Clip(a.questionText, MaxQuestionTextLen);
                a.kind = Clip(a.kind, MaxKindLen);
                a.text = Clip(a.text, MaxTextLen);
                if (a.score < 0) a.score = 0;
                if (a.selected == null) a.selected = new List<FeedbackOptionRecord>();
                for (int k = a.selected.Count - 1; k >= 0; k--)
                    if (a.selected[k] == null) a.selected.RemoveAt(k);
                if (a.selected.Count > MaxSelectedOptionsPerAnswer)
                    a.selected.RemoveRange(MaxSelectedOptionsPerAnswer, a.selected.Count - MaxSelectedOptionsPerAnswer);
                for (int k = 0; k < a.selected.Count; k++)
                {
                    var o = a.selected[k];
                    o.id = Clip(o.id, MaxOptionIdLen);
                    o.text = Clip(o.text, MaxOptionTextLen);
                }
            }
        }

        /// <summary>null → ""；超过 max 个 UTF-16 码元就截断（不把代理对切成半个）。</summary>
        static string Clip(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (max <= 0) return "";
            if (s.Length <= max) return s;
            int n = max;
            if (char.IsHighSurrogate(s[n - 1])) n--;
            return s.Substring(0, n);
        }
    }
}
