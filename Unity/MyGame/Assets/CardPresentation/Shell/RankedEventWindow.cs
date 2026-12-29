// RankedEventWindow.cs — 阶段二第 3 层第 6 件：**`RankedEventWindowV2`（排位）**
//   （原版 `RankedEventWindowV2 : LiveOpsEventWindow<IRankedEvent>`）
//
// ============================ 出处（唯一正本）============================
// `资料/阶段二_战斗入口_原版规格.md` **§一 + §二 C + §三**；几何**2026-09-24 从根实读复核**
// （`工具/menu_rect.py`/`menu_dump.py`）。**共用部分在 `LiveOpsEventWindow`**，这里只写排位独有的：
//   · `General Red Background`（**一个容器**，`UIAnchorAvoidSafeArea`，本身没有图）+ 它的四个子层
//     —— ⚠️ **四个背景层的 rect 与遭遇战那一套【不一样】**（多一层 `Noise`，其余三个也各偏一点）
//   · 左列 `Ranked Division Info`（`RankingDisplay`：`Rank Title` + `LeaderboardButton` + `ChangeRankedToggle`）
//
// 🔴 **窗口参数**：`type=1 Popup` · `windowsPlacement=5 Canvas` · `closeOnESC=1` · `extraScaleSmallScreen=1.0`。
// 🔴 **`TrophyIcon` 与遭遇战不同**：这一窗是 `40k_ranking_icon_trophy Plus`（§二 C 原文）。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>`RankedEventWindowV2` —— 排位活动窗。</summary>
    public class RankedEventWindow : LiveOpsEventWindow
    {
        // ---- `General Red Background`（容器本身没有图，四个子层才是画面）----
        const float GenL = 0f, GenT = 634.34f, GenR = 1920f, GenB = 445.66f;   // ⚠️ 原版高就是负的（−188.68）
        const float ShadeL = -1327.30f, ShadeT = -773.63f, ShadeR = 3247.30f, ShadeB = 1798.73f;
        const float RedL = -960f, RedT = 93.57f, RedR = 2880f, RedB = 986.43f;
        const float VigL = -960f, VigT = -28.23f, VigR = 2880f, VigB = 1053.32f;
        static readonly Vector4 RedBorder = new Vector4(0f, 26f, 0f, 26f);     // 21×81 · border(0,26,0,26)
        const float RedTexW = 21f, RedTexH = 81f;
        /// <summary>`Noise` 的 Tiled 格 = 贴图原始尺寸 ÷ `m_PixelsPerUnitMultiplier 1.0`。</summary>
        const float NoiseTilePx = 1024f;

        // ---- 左列 `Ranked Division Info` ----
        const float RDL = 0f, RDT = 146.93f, RDR = 638f, RDB = 959.07f;
        const float RankTitleL = 58f, RankTitleT = 161.33f, RankTitleR = 580f, RankTitleB = 216.02f;
        const float LeaderL = 140.46f, LeaderT = 965.97f, LeaderR = 497.54f, LeaderB = 1040.82f;
        const float LeaderTxL = 156.14f, LeaderTxT = 973.30f, LeaderTxR = 480.71f, LeaderTxB = 1033.48f;
        // `ChangeRankedToggle`（`ToggleDisplay`）—— **【Unranked 文字】【开关】【Ranked 文字】** 三个并排
        const float TgL = 191.45f, TgT = 868.12f, TgR = 446.55f, TgB = 921.97f;
        const float TgRankedL = 415.10f, TgRankedT = 868.12f, TgRankedR = 671.50f, TgRankedB = 920.52f;
        const float TgUnrankedL = 12.30f, TgUnrankedT = 868.12f, TgUnrankedR = 268.70f, TgUnrankedB = 920.52f;
        const float TgKnobL = 296.30f, TgKnobT = 875.04f, TgKnobR = 385.30f, TgKnobB = 915.04f;

        // ---- `Ranked Division Info/Content/Timer`（= `RankingDisplay.timerDisplay` 那一支）----
        // 🔴 **2026-10-22（M1）：这一行原来【整支不建】**（`RankedDivisionInfo.cs` 判据⑥「赛季倒计时不做」），
        //   而参考图 `C:/Users/qjh36/Desktop/warpforge参考图/经典模式参考图.png` 上它就在
        //   「1600」与「未排名/排名」之间（`结束于：2天5小时`）⇒ 用户点名「排版混乱」的那一块。
        // 判据 = **原版 prefab 跑过布局之后的真值**（`python 工具/menu_dump.py bundle_menus_assets_all
        //   -5324570929900320848 --depth 6 --md` 的 `Ranked Division Info ▸ Content ▸ Timer` 那一行）：
        //   `Timer`（HLG · spacing 0 · align 4 MiddleCenter · pad (0,0,5,0)）= **7.33,785.75 → 630.67,846.65**；
        //   子件 `Timer Icon`（`WF_icon_clock` 64×64）= **172.83,796.75 → 216.73,840.65（43.91²）**；
        //   子件 `Timer`（TMP · fs38 · auto[10~38] · base 38 · 折行 0 · Center/**Capline**）
        //   = **216.73,790.75 → 465.17,846.65（248.44×55.90）**（出厂占位串 `Termina en: 23d 5h`）。
        // ⚠️ 这两颗是 **HLG 排完之后的落点**，⛔ 别拿 `menu_rect` 的模板位（`-290.52…` / `-37.22…`）——
        //   那是布局跑之前的值（`Content` 是 VLG）。
        const float TmrL = 7.33f, TmrT = 785.75f, TmrR = 630.67f, TmrB = 846.65f;
        const float TmrIcL = 172.83f, TmrIcT = 796.75f, TmrIcR = 216.73f, TmrIcB = 840.65f;
        const float TmrTxL = 216.73f, TmrTxT = 790.75f, TmrTxR = 465.17f, TmrTxB = 846.65f;

        /// <summary>现在是「排位」还是「非排位」。
        /// <para>🔴 **2026-10-25（代理 G 执行）：真值搬到 `RankedData.IsRanked`**（= 原版 `RankedEventBase.IsRanked`，
        /// 带本地存档）—— 原来这里是个恒 false 的自动属性。⚠️ **MMR 与每局增减仍在服务器**
        /// （见 `RankedData.WhyNoPointDelta`）⇒ 切模式只切旗标，不产生分。</para></summary>
        public bool RankedMode { get { return RankedData.IsRanked; } }

        // 两行文字（`UnrankedText` / `RankedText`）—— 切模式后要重刷颜色，见 `RefreshToggleState`
        Label _unrankedLbl, _rankedLbl;

        public static RankedEventWindow Create(WindowsManager mgr)
        {
            var go = new GameObject("RankedEventWindowV2");
            return Init(go.AddComponent<RankedEventWindow>(), mgr);
        }

        /// <summary>🔴 **2026-10-17（界面线 `T12`）：打开/关闭时收起、放回左竖导航。**
        /// 判据 = `RankedEventWindow__OnEnable.c:72`（`NavigationPanelController.Toggle(0,1,0)` 收起）；
        /// 放回走同族的关窗径（与 `DeckEditingWindow.Close` 一样，原版关窗时 `Toggle(true,true)`）。
        /// ⚠️ 没有 `MainMenuRuntime`（非壳宿主）时 `SetNavPanelVisible` 自己会静默跳过。</summary>
        public override void Open()
        {
            MainMenuRuntime.SetNavPanelVisible(false, true);
            base.Open();
        }

        public override void Close()
        {
            MainMenuRuntime.SetNavPanelVisible(true, true);
            base.Close();
        }

        // ============================================================ 背景
        protected override void BuildBackdrop(Transform root)
        {
            // `General Red Background`（`UIAnchorAvoidSafeArea`，**没有图**；原版它是这四个层的父）
            var gen = MenuDraw.Node(root, "General Red Background", new PxRect(GenL, GenT, GenR, GenB));

            MenuDraw.Rect(gen, CardArt.Solid(), new PxRect(ShadeL, ShadeT, ShadeR, ShadeB),
                          "Menu Dark Background", QBg, new Color(0f, 0f, 0f, 0.7725490f));
            // 🔴 **2026-10-04（A47 接线批）订正档号 + 收口公共件**：原来用 `QHitBackdrop`(3115)，
            //   那是「内容档再往上留一档」的写法；规矩是**压暗层的命中区落在压暗层自己那一档**
            //   （`QBg` = 3104，见 `LiveOpsEventWindow.QBg` 的注释），且严格低于本窗内容命中区最低档
            //   （`QHit` = 3116）⇒ 改走 `MenuDraw.ShadeHit`。判据 → `MenuDraw.ShadeHit` ·
            //   `资料/待办判据_阶段二与联机.md` §A25·补（一）。
            MenuDraw.ShadeHit(gen, new PxRect(0f, 0f, 1920f, 1080f), QBg, QHit, () => CloseButtonClick(), "BackdropHit");
            MenuDraw.Nine(gen, Tex(ArtPopupRed), new PxRect(RedL, RedT, RedR, RedB),
                          RedBorder, RedTexW, RedTexH, QBg1, null, true, "Reward Background Get Reward");
            // 🆕 **2026-10-06（A94）：红底那块整幅底图吸收点击**。判据 = 原版 prefab
            //   `RankedEventWindowV2 > General Red Background > Reward Background Get Reward` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读，rect = −960,93.57→2880,986.43）
            //   —— 射线打到它自己、父链上没有点击处理器（关窗那颗 `BackgroundCloseButton` 在压暗层上）
            //   ⇒ 原版点红底那一带**什么都不做**（只有红底**之外**的上下两条窄边才是「点外面关窗」）。
            MenuDraw.Absorb(gen, "AbsorbHit", new PxRect(RedL, RedT, RedR, RedB), QBg, QHit);
            // `Noise`（`UI Dirt And Noise skratches` **Tiled** · col(0.311,0.127,0,0.718)）
            // ⚠️ `Noise` 原版是 **col(0.311,0.127,0,0.718)** —— 不染就是全白全不透明（`Tiled` 现在收 tint 了）
            MenuDraw.Tiled(gen, Tex("UI_Dirt_And_Noise_skratches"), new PxRect(RedL, RedT, RedR, RedB),
                           NoiseTilePx, QBg2, "Noise", new Color(0.311f, 0.127f, 0f, 0.718f));
            MenuDraw.Rect(gen, CardArt.Solid(), new PxRect(VigL, VigT, VigR, VigB),
                          "Menu Vignette", QBg3, new Color(0f, 0f, 0f, 0.58f));
        }

        // ============================================================ 左列
        protected override void BuildLeftColumn(Transform root)
        {
            var col = MenuDraw.Node(root, "Ranked Division Info", new PxRect(RDL, RDT, RDR, RDB));
            // 原版 hAlign = **Center** ⇒ 不调 `Align*`（原来右对齐了）
            // 🔴 **2026-10-22（M1 · 文案）**：原来写死英文 `"Rank"`。原版这颗 TMP 挂 `Localize`
            //   （`mTerm = PlayerProfile/Rank`，`MonoBehaviour_-2754111045383518288` 下的
            //    `MonoBehaviour_5930028326761236400.json` 现读；官方表 en `Rank` / zh `排名`）
            //   ⇒ 改走词条。参考图上这一格就是 **「排名」**。
            MenuDraw.Text(col, new PxRect(RankTitleL, RankTitleT, RankTitleR, RankTitleB),
                          Loc.T("PlayerProfile/Rank"),
                          Color.white, "Rank Title", 57.7f, QText, face: TmpFont.Face.LatinCardBody);

            // `info`（原版出厂 **act=0**）⇒ 照纪律**不建**

            // `LeaderboardButton`（`UI_Button_Mulligan` + "Leaderboard" fs36）
            // ⚠️ 文字要挂在**按钮节点底下**（别直接挂 `col` —— 那样 `FindChild(按钮,"Button Text")` 找不到，
            //    原版那棵树里它也是按钮的子件）
            var lbn = MenuDraw.Node(col, "LeaderboardButton", new PxRect(LeaderL, LeaderT, LeaderR, LeaderB));
            // ⚠️ 原版 `LeaderboardButton` 的 Image **没有 preserveAspect**（`type=Simple`）⇒ 拉伸铺满
            //    （原来加了 keepAspect，底板只铺 247.5 / 357.09 宽 —— 找茬抓到的）
            var lbQ = MenuDraw.Rect(lbn, Tex(ArtMulligan), new PxRect(LeaderL, LeaderT, LeaderR, LeaderB),
                          "Bg", QArt);
            // 原版 Button Text hAlign = Center ⇒ 不调 `Align*`
            // 🔴 **2026-10-22（M1 · 文案）**：原版挂 `Localize`（`mTerm = MainMenu/RankedWindow/Leaderboard`，
            //   `MonoBehaviour_8195088166858885040.json` 现读；官方表 en `Leaderboard` / zh `排行榜`，
            //   `Core/Loc.cs` 手写表里已有同值一条）⇒ 改走词条；参考图上就是「排行榜」。
            MenuDraw.Text(lbn, new PxRect(LeaderTxL, LeaderTxT, LeaderTxR, LeaderTxB),
                          Loc.T("MainMenu/RankedWindow/Leaderboard"),
                          Color.white, "Button Text", 36f, QText, face: TmpFont.Face.LatinCardBody);
            // 🆕 A17：原版 `Ranked Division Info` 的 `LeaderboardButton` 是 SpriteSwap（普查 §块 5 第 24 行）
            MenuDraw.Hit(lbn, "Hit", new PxRect(LeaderL, LeaderT, LeaderR, LeaderB), QHit,
                         LeaderboardButtonClick, lbQ, ArtMulligan, clickCue: WindowSounds.PositiveCue);

            // `Ranked Division Info/Content`（**段位信息块**）—— 2026-09-27 建；唯一正本 =
            // `资料/普查产出_0927/段位块_RankedDivisionInfo.md`（表 + 字段→节点对照 + 查不到的）。
            // ⚠️ 它建在 `col` 下（原版层级：`Ranked Division Info` 的直接子节点），
            //    节点名与 rect 全在 `RankedDivisionInfo` 那个文件里（**别在这儿再抄一份**）。
            RankedDivisionInfo.Build(col, Tex, QArt, QText, QArt1, preferLocalLedger: true, fastLedger: DeckGameMode == (int)RuleEngine.GameMode.Skirmish);   // 🆕 会话452：模式窗内填本地账本实际分/名次（段位名仍默认传奇7）

            // 🆕 **2026-10-22（M1）**：`Content/Timer`（段位块里那行「结束于：…」）—— 见上面 `TmrL…` 那段判据。
            // ⚠️ 它建在 `RankedDivisionInfo.Build` **之后**、挂到它建出来的 `Content` 底下（原版父链 =
            //   `Ranked Division Info ▸ Content ▸ Timer`；`Content` 是那棵树里的 VLG 容器）。
            //   ⛔ 别改成挂在 `col` 下 —— 原版 `RankingDisplay.timerDisplay` 指的就是 `Content/Timer`。
            BuildRankTimer(col);   // 🔴 2026-11-05（`B150` 裁定①）就地订正：原写「无截止时刻 ⇒ `Content/Timer` **整棵不建**」**已过期** —— 与 `SkirmishEventWindow.cs:370` 同口径「**建节点 + 整棵藏**」（同一份 `RankedDivisionInfo.Build`、同一个 `RankingDisplay.Initialize` / `TimerDisplay.UpdateTimer` 判据：节点在 prefab 里永远在，原版只 `SetActive(false)`）。判据全文 → `判据/B150_失败归类_外壳.md` §三·组 A。   // ⛔ 一个字都不印（§2·4「留开关，不硬删」：将来接上 liveop 截止时刻只改类尾 `RankTimerDeadline`）

            // `ChangeRankedToggle`（排位 / 非排位）
            var tg = MenuDraw.Node(col, "ChangeRankedToggle", new PxRect(TgL, TgT, TgR, TgB));
            MenuDraw.Nine(tg, Tex("40k_menu_bt"), new PxRect(TgL, TgT, TgR, TgB),
                          MenuBtBorder, MenuBtTexW, MenuBtTexH, QBg3, new Color(1f, 1f, 1f, 0f), true, "Bg");  // col a=0 ⇒ 透明
            // 原版 hAlign：`UnrankedText` = **Right** · `RankedText` = **Left**（两行各自贴中间那个开关）
            // 🆕 **2026-10-03 补上了字距**：原版这两行 TMP `charSpacing = -4`
            //    （原来写「`Label` 没有字距接口」—— 那只是**没加**，`Label.SetCharSpacing` 现在有了）。
            //    ⚠️ 字距会改文字宽度 ⇒ 放在 `Align*` **之前**（与 `SetAutoFitBox` 那条顺序纪律同源）。
            var un = MenuDraw.Text(tg, new PxRect(TgUnrankedL, TgUnrankedT, TgUnrankedR, TgUnrankedB),
                                   Loc.T("MainMenu/RankedWindow/Unranked"),
                                   Color.white, "UnrankedText", 45f, QText, face: TmpFont.Face.LatinCardBody);
            if (un != null) un.SetCharSpacing(-4f);
            MenuDraw.AlignRight(un, new PxRect(TgUnrankedL, TgUnrankedT, TgUnrankedR, TgUnrankedB));
            var rk = MenuDraw.Text(tg, new PxRect(TgRankedL, TgRankedT, TgRankedR, TgRankedB),
                                   Loc.T("MainMenu/RankedWindow/Ranked"),
                                   Color.white, "RankedText", 45f, QText, face: TmpFont.Face.LatinCardBody);
            if (rk != null) rk.SetCharSpacing(-4f);
            MenuDraw.AlignLeft(rk, new PxRect(TgRankedL, TgRankedT, TgRankedR, TgRankedB));
            _unrankedLbl = un; _rankedLbl = rk;      // 🆕 切模式后要重刷（见 RefreshToggleState）
            _tgKnob = MenuDraw.Rect(tg, Tex(ToggleKnobArt(false)),
                          new PxRect(TgKnobL, TgKnobT, TgKnobR, TgKnobB), "Image", QArt1, null, true);
            // 🆕 **2026-10-19（战斗线 `T16` · 命中区全仓普查）**：命中区 = **底图 ∪ 两颗 TMP 文字**。
            //   原版 `ChangeRankedToggle` 的可射线件 = 底图 `Image`（`40k_menu_bt`，`m_RaycastTarget=1`、
            //   pad `(0,0,0,0)`）＋ 子件 `UnrankedText` / `RankedText`（两颗 TMP，`m_RaycastTarget=1`、pad 0）
            //   ⇒ 并集外接盒 = **x `12.30…671.50` × y `868.12…921.97` = 659.20×53.84**
            //   （判据 = `bundle_menus_assets_all` 的 `ChangeRankedToggle` 子树直读；旧口径只传底图
            //    `TgL…TgR` = 255.10 宽 ⇒ **左右分别漏 179.15 / 224.95**，点在两行字上不出反应）。
            //   ⚠️ 两行字**本来就是这颗 toggle 的子件**（下面 `Text(tg, …)`），这里只改命中的矩形，
            //   ⛔ 不动任何视觉 rect。
            MenuDraw.Hit(tg, "Hit", MenuDraw.Union(
                             new PxRect(TgL, TgT, TgR, TgB),
                             new PxRect(TgRankedL, TgRankedT, TgRankedR, TgRankedB),
                             new PxRect(TgUnrankedL, TgUnrankedT, TgUnrankedR, TgUnrankedB)),
                         QHit, ChangeRankedButtonClick,
                         clickCue: WindowSounds.SelectToggleCue);
            SetRankedToggle();          // 出厂就按 `RankedData.IsRanked` 摆一次（原版 `Open` 里那一次 `Setup`）
        }

        /// <summary>`Ranked Division Info/Content/Timer` —— 段位信息块里那行「结束于：…」（= `RankingDisplay.timerDisplay`）。
        /// 几何/判据见上面 `TmrL…` 那三个常量的注释（原版 prefab **跑过布局之后的真值**）。
        /// <para>⚠️ **文案**：原版那颗 TMP 自己**没有** `Localize`（出厂占位 = 西语 `Termina en: 23d 5h`），
        /// 运行期由 `TimerDisplay` 覆盖；它的 `extraText` 词条 = `Event_Description/General/EndsInPlusOrangeTime`
        /// （官方 en `Ends in:  <color=#E98A00FF>{0}</color>` / zh `结束于：<color=#E98A00FF>{0}</color>`）——
        /// 与遭遇战窗那颗 `Timer` **同一个词条**（`Shell/SkirmishEventWindow.cs` 的 `BuildTimer`，
        /// 那边已实读 `MonoBehaviour_-800057299095106190.json`）。⛔ 别自己拼「结束于：」四个字。
        /// 截止时刻是**服务端活动数据**（本地没有）⇒ 无值态 = 🔴 **建节点 + 整棵藏**（`B150` 裁定① 就地订正：原写「根节点整棵不建」**已过期**）—— 与 `SkirmishEventWindow.BuildClassicTimer` 同口径，原版 `TimerDisplay.UpdateTimer` 取不到目标时刻是 `return;`（静默）、`SetTimer` 无值是 `SetActive(false)`；节点在 prefab 里**永远在**，⛔ 不印 `--`、⛔ 不编日期。
        /// <para>⚠️ 本方法**恒被调用**（`BuildLeftColumn` 2026-11-05 起不再有 `RankTimerDeadline.HasValue` 闸）；有没有值只决定「露」还是「藏」，⛔ 不再决定「建不建」。</para></summary>
        void BuildRankTimer(Transform col)
        {
            var content = col.Find("Content");
            if (content == null)
            {
                Debug.LogWarning("[Event] 段位块的 `Timer` **没建** —— 找不到 `Ranked Division Info/Content`"
                                 + "（`RankedDivisionInfo.Build` 的产出变了？）；⛔ 不静默跳过");
                return;
            }
            var tm = MenuDraw.Node(content, "Timer", new PxRect(TmrL, TmrT, TmrR, TmrB));
            MenuDraw.Rect(tm, Tex("WF_icon_clock"), new PxRect(TmrIcL, TmrIcT, TmrIcR, TmrIcB), "Timer Icon", QArt);

            string prefix = Loc.T("Event_Description/General/EndsInPlusOrangeTime");
            var txR = new PxRect(TmrTxL, TmrTxT, TmrTxR, TmrTxB);
            // 🆕 会话469（SHELL-COLL-002 · A-01 动态对拍）：原版经典窗左下是**钟图标 + 明文赛季截止日期**「2027年2月28日」，
            //   不是「结束于：xx天」倒计时。原版动态 `_tmp_view/s455_orig/golden/20_orig_classic_window.png`（s452 同）逐像素可见。
            //   本地已有正式赛季截止 `LocalRankedLedger.SeasonEndMs`（=2027-03-01T00:00Z）与既有官方日期格式
            //   `MainMenuRuntime.GoldenDateText`（模式卡同一口径：UTC零点显示前一天 ⇒ 2027年2月28日 / en 2027-02-28）。
            //   `RankTimerDeadline` 仍只作「真·活动倒计时」覆盖口：有值才走 TimerDisplay.Attach；无值显示赛季截止日期（不再整行藏）。
            string seasonDate = MainMenuRuntime.GoldenDateText(LocalRankedLedger.SeasonEndMs);
            var tx = MenuDraw.Text(tm, txR, RankTimerDeadline.HasValue ? TimerDisplay.Compose(prefix, "") : seasonDate, Color.white, "Timer", 38f, QText,
                                   face: TmpFont.Face.LatinCardBody);
            if (tx == null) { if (!RankTimerDeadline.HasValue) tm.gameObject.SetActive(false); return; }   // 建不出来 ⇒ `Attach` 会自己出声，这里不再补一句（节点仍按原版建出来并藏）
            // 字号四格 = 原版 `38 / 10 / 38 / 38`（`menu_dump … --depth 6` 现读）。
            // ⚠️ `SetAutoFitBox` 内部会 `SetWrapWidth` ⇒ 紧跟一句把**原版折行 0** 还原（同 `SkirmishEventWindow.BuildTimer`）。
            tx.SetAutoFitBox(LayoutSpace.Px(txR.W), LayoutSpace.Px(txR.H), 10f, 38f, 38f);
            tx.SetWrapping(false); tx.SetSmallScreenFontSizes(38f, 10f);   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：`{RankedEventWindow,RankedEventWindowV2} ▸ Ranked Division Info ▸ Content ▸ Timer/Timer` = 38/10）
            if (RankTimerDeadline.HasValue) TimerDisplay.Attach(tx, () => RankTimerDeadline, prefix, "排位窗段位块 Timer",
                                "赛季结束时刻由服务端 LiveOps 事件下发，本地没有");
            else tm.gameObject.SetActive(true);   // 会话469：无活动倒计时 ⇒ 明文赛季日期（原版动态长相）
        }

        /// <summary>`40k_menu_bt`：**47×47 · border (10,10,10,10)**（`Sprite/*.json` 实测）。</summary>
        static readonly Vector4 MenuBtBorder = new Vector4(10f, 10f, 10f, 10f);
        const float MenuBtTexW = 47f, MenuBtTexH = 47f;

        // ============================================================ 排行榜（本窗那颗 `LeaderboardButton`）
        //
        // 🔴 **入口链（照原版，不是我们挑的）** —— 判据全文 → `资料/普查产出_0927/排行榜_入口与调用.md` §1：
        //    `RankedEventWindowV2.LeaderboardButtonClick` 手上有**两颗** prefab 字段：
        //    `rankingPrefab`（= `RankedSkirmishLeaderboardPopup`，0xA8）与
        //    `rankingPrefabClassic`（= `RankedClassicLeaderboardPopup Variant`，0xD8）；
        //    选哪颗由 `RankedEventWindowV2__SetDivision.c` 传进 `RankingDisplay.Initialize(…, playMode)` 的
        //    **`playMode`** 决定：`Classic(0)` ⇒ 经典榜，否则（如 `Skirmish=13`）⇒ 遭遇战榜。
        // ⚠️ **2026-10-15（A383）订正**：原来这里写「我们本地的 `playMode` 就是本窗的 `DeckGameMode`」
        //    —— 现在本窗**有真正的模式号了**（`OnSearchFinished` 里声明 `Classic 0`，判据
        //    `RankedV2Event.get_EventPlayMode` VA 0x1804BD440），它与 `DeckGameMode` 的默认值**恰好同值**
        //    （都是经典）⇒ 这一处的判据**不用改**（两处取到同一档，且与「排位窗按经典走」那条
        //    已有口径同一处源，`项目任务.md` §〇 第 1 条 ②）。⛔ 别在这里另造一个判据。

        /// <summary>原版 `rankingPrefabClassic` / `rankingPrefab` 二选一的那条规则。</summary>
        public LeaderboardKind LeaderboardKindForMode
        {
            get
            {
                return DeckGameMode == (int)RuleEngine.GameMode.Classic
                     ? LeaderboardKind.Classic : LeaderboardKind.Skirmish;
            }
        }

        /// <summary>`LeaderboardButton` 的点击 —— = 原版 `RankedEventWindowV2.LeaderboardButtonClick`
        /// （`LeaderboardButtonClick.c`：`playMode` 二选一 ⇒ `rankingPrefab` / `rankingPrefabClassic` ⇒ `OpenWindow`）。</summary>
        public void LeaderboardButtonClick()
        {
            if (!FeatureChecker.IsEnabled(FeatureChecker.PlayerLeaderboard)) { LeaderboardBlockedForTest++; Debug.Log("[Event] `LeaderboardButton` 不可点：`FeatureChecker(PlayerLeaderboard)` 关（原版 `RankedEventWindowV2/.../LeaderboardButton` 上那颗 `FeatureChecker(PlayerLeaderboard)` 调 `set_interactable(false)`）"); return; } var kind = LeaderboardKindForMode;   // 🔶 B94_Y2 2026-10-29：原版该钮由 `FeatureChecker(PlayerLeaderboard)` 控 `interactable`（判据 → 报告 B94_Y2 §判据证据 1）
            // 🆕 **2026-10-11（A177）**：改走 `WindowsManager.OpenByRef`（= 原版 `automaticallyLoadedWindows`
            // 命中就复用）—— 原来直调 `LeaderboardWindow.Create` ⇒ **连点两次叠出两扇榜**。
            // 🔑 键 = `LeaderboardWindow.NameOf(kind)`：**遭遇榜 / 经典榜是两棵 prefab**，名字本身就是键
            // （那是「kind → prefab 根名」的唯一来源，`Create` 建 GO 用的也是它）⇒ 切模式再点会开另一扇，正确。
            // ⚠️ 它内部走 `EnsureHost()`（真的没有 `WindowsManager` 时会现建一台并出声）⇒ 这里不再自己判 null。
            WindowsManager.OpenByRef(LeaderboardWindow.NameOf(kind), m => LeaderboardWindow.Create(m, kind));
            Debug.Log("[Event] `LeaderboardButton` ⇒ 开 `" + LeaderboardWindow.NameOf(kind) + "`"
                      + "（原版按 `playMode` 二选一：经典 ⇒ `rankingPrefabClassic`，其余 ⇒ `rankingPrefab`；"
                      + "本窗模式 = " + DeckGameModeName + "）");
        }

        /// <summary>`ChangeRankedToggle` 的点击 —— = 原版 `RankedEventWindow.ChangeRankedButtonClick`
        /// / `ChangeRankedModeToggle.Clicked`（`ChangeRankedModeToggle__Clicked.c`：读 `IsRanked` ⇒
        /// `set_IsRanked(!v)` ⇒ **再读一次**并 `Setup(state, "MainMenu/RankedWindow/Ranked", sprite)`）。
        /// <para>🆕 会话452：**照原版只切状态、不弹任何说明窗**。原版这条链（`Clicked` → `IRankedEvent.ToggleRankedMode`
        /// → `ToggleDisplay.Setup`）没有任何 `ShowPopUp`；我们过去在切完之后自造了一扇 `MainMenu/Ranked/OfflineNote`
        /// 提示窗（「本地版没有联机，只能看看界面」）—— 用户 2026-12-27 口径改为本地离线用本地数据/模拟补缺，
        /// 这段自造文案已撤。真的切：旗标 + 本地存档 `RankedData.ToggleRankedMode`；实战结算走会话451 的本地排位账本
        /// （`LocalRankedLedger`，经 `BattleLogScore` 消费）。</para></summary>
        public void ChangeRankedButtonClick()
        {
            // 原版 `ChangeRankedModeToggle` 切的是「打排位还是非排位」（`RankedEventBase.ToggleRankedMode`：
            // `IsRanked = isRanked;` + `GameStaticData.unrankedMultiplayer = !isRanked`）。
            RankedData.ToggleRankedMode(!RankedData.IsRanked);
            SetRankedToggle();          // 原版写完旗标**再读一次**并 `ToggleDisplay.Setup(state, term, sprite)`
            Debug.Log("[Event] `ChangeRankedToggle` ⇒ RankedMode = " + RankedMode
                      + "（`RankedData.IsRanked`，本地存档；原版 `ToggleDisplay.Setup` 同样不弹窗）");
        }

        /// <summary>按 `RankedData.IsRanked` 重刷两行文字的明暗（= 原版「亮的那一个就是当前模式」）。
        /// 与 `BuildLeftColumn` 末尾那次调用**同一份实现**（⛔ 别各写一份颜色规则）。</summary>
        void RefreshToggleState() { ApplyToggleState(_unrankedLbl, _rankedLbl); }

        /// <summary>`ChangeRankedToggle` 的**视觉**那一步 = 原版 `ToggleDisplay.Setup(state, term, sprite)`
        /// （`RankedEventWindowV2__Open.c` 与 `ChangeRankedModeToggle__SetState.c` 都是这一句：
        /// `sprite = state ? toggleOnSprite(+0x30) : toggleOffSprite(+0x38)`）。
        /// <para>🔴 **2026-10-28（`B93_D1` · 账 `B93_Q2 :651`）真缺陷**：改前这里**恒挂 `…_toggle_on`**
        /// —— 而 prefab 出厂 `Image.m_Sprite` 也是 on、`ToggleDisplay.toggled = 1`，**运行时第一帧就被 `Setup`
        /// 换成 off**（`IsRanked` 默认 false）⇒ 原版屏上是**关**（金球在左、轨暗），我们是**开**（金球在右、轨亮）。
        /// 两颗 sprite 都是 89×40、与本窗 `TgKnob*` 那颗 `Image` 的框**逐位同尺寸** ⇒ 只换图、不动框。</para>
        /// <para>⚠️ 同一个 prefab 实例里 `ToggleDisplay.xOffset = 0`、`toggleText = null` ⇒ `Setup` 的另两半
        /// （按状态平移开关、改文字词条）在这一处**没有可见效果**，⛔ 别自己加平移。</para></summary>
        public void SetRankedToggle()
        {
            if (_tgKnob != null)
            {
                var art = ToggleKnobArt(RankedMode);
                var tex = Tex(art);
                if (tex != null) _tgKnob.SetTexture(tex);
                else Debug.LogWarning("[Event] `ChangeRankedToggle` 的开关图 `" + art + "` **取不到** ⇒ 开关停在旧状态（⛔ 不静默）");
            }
            RefreshToggleState();       // 两行文字的明暗（原版 `ToggleDisplay.Setup` 只动 sprite/位移，文字明暗是我们这一层的等价物）
        }

        /// <summary>状态 → 开关图。判据 = `ChangeRankedModeToggle` prefab 实例的两个 sprite 字段
        /// （`bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-3197939917699577936.json`：
        /// `toggleOnSprite` = `40_main_bt_toggle_on` · `toggleOffSprite` = `40_main_bt_toggle_off`，各 89×40）。
        /// ⚠️ `SkirmishEventWindow` 的经典式左列有**同一颗**开关 ⇒ 那边也必须走同一条映射（值抄自本处，见那边注释）。</summary>
        public static string ToggleKnobArt(bool ranked) { return ranked ? "40_main_bt_toggle_on" : "40_main_bt_toggle_off"; }

        void ApplyToggleState(Label unranked, Label ranked)
        {
            // 🔴 会话469（SHELL-COLL-002 · A-01 动态）：原版动态 `s455_orig/golden/20_orig_classic_window.png`、
            //    `21_orig_skirmish_window.png` 两字「未排名」「排名」**都是白色**；原版 `ToggleDisplay.Setup` 只换 sprite/位移，
            //    从不改 TMP 颜色。旧实现自设 off α0.45 把未选中项压暗（s456 复刻「排名」暗灰）⇒ 已删，两字恒白。
            if (unranked != null) unranked.SetColor(Color.white);
            if (ranked != null) ranked.SetColor(Color.white);
        }

        protected override string TrophyIconArt { get { return "40k_ranking_icon_trophy_Plus"; } }

        /// <summary>🆕 2026-10-03：`Header/Game Mode Icon` 用哪张。
        /// 原版由 `LiveopUIDrawer_GameModeIcon` 按 **`playMode`** 喂图，本地只有
        /// `40k_gamemode_icon_classic` / `_skirmish` 两张（全盘搜过，没有排位专用的那一张）。
        /// 🔴 **排位走的就是经典模式**（本窗 `DeckGameMode` 默认经典、`playMode = Classic(0)` ——
        /// 这条口径早就在，见 `LeaderboardWindow` 那段注释与 `资料/阶段二_多人界面_原版规格.md` §4·1）
        /// ⇒ 取 **classic** 那张。⚠️ **这是「按 playMode 映射」推出来的、不是本地读到的**，如实标。</summary>
        protected override string GameModeIconArt { get { return "40k_gamemode_icon_classic"; } }

        // ============================================================ 🆕 会话452：帮助按钮的官方文案
        //
        // 原版 `RankedEventWindowV2.HelpButtonClick`（ILSpy `RankedEventWindowV2.cs:280-298`）：
        //   `HasComponent(liveOps, HelpPopup)` ⇒ `OpenWindow(GetComponentReference(liveOps, HelpPopup), liveOps)`。
        // 排位窗按 `playMode` 服务两种赛制（`LeaderboardKindForMode` 同一判据：经典 ⇒ 经典榜、其余 ⇒ 遭遇榜），
        // 官方本地化表（`Resources/official_names.json` 的 bulk 表 · 官方 13 语言表同键）对两种赛制各有一对帮助词条：
        //   `Event_Description/Classic/HelpTitle`  = 「Welcome to Classic mode!」/「欢迎来到经典模式！」
        //   `Event_Description/Classic/Help`       = 经典规则全文（30-card decks / +10 Health / …）
        //   `Event_Description/Skirmish/HelpTitle` = 「Welcome to the Skirmish!」/「欢迎来到小规模战斗！」
        //   `Event_Description/Skirmish/Help`      = 小冲突规则全文（12-card decks / +2 Energy / …）
        // 🔴 改前：`RankedEventWindow` 没覆写这两个属性 ⇒ `LocalLiveOpsEventId == null` ⇒ 词条 null ⇒ 帮助弹窗
        //   **标题/正文全空**（`BaseEventPopup.ResolveTerm` 留空 + 出声）。现在按本窗模式取官方那一对。
        // 两条正文都没有 `{0}` 实参（`Help` 里只有 `<b>` / `<br>` 富文本标签）。
        public const string HelpTitleTermClassic = "Event_Description/Classic/HelpTitle";
        public const string HelpBodyTermClassic = "Event_Description/Classic/Help";
        public const string HelpTitleTermSkirmish = "Event_Description/Skirmish/HelpTitle";
        public const string HelpBodyTermSkirmish = "Event_Description/Skirmish/Help";

        /// <summary>按本窗 `DeckGameMode` 取帮助标题词条（纯函数，自检口；`Skirmish(13)` ⇒ 小冲突那对，其余 ⇒ 经典那对）。</summary>
        public static string HelpTitleTermFor(int deckGameMode)
        {
            return deckGameMode == (int)RuleEngine.GameMode.Skirmish ? HelpTitleTermSkirmish : HelpTitleTermClassic;
        }

        /// <summary>按本窗 `DeckGameMode` 取帮助正文词条（纯函数，自检口）。</summary>
        public static string HelpBodyTermFor(int deckGameMode)
        {
            return deckGameMode == (int)RuleEngine.GameMode.Skirmish ? HelpBodyTermSkirmish : HelpBodyTermClassic;
        }

        protected override string EventHelpTitleTerm { get { return HelpTitleTermFor(DeckGameMode); } }

        protected override string EventHelpDescriptionTerm { get { return HelpBodyTermFor(DeckGameMode); } }

        protected override string[] EventHelpDescriptionArgs { get { return null; } }   // 官方正文无 `{n}` 占位符

        // ============================================================ 全屏「找对手」那一步（**入口是我们定的**）
        //
        // 🔴 原版**谁开 `SearchingOpponentWindow` 本地查不到**（全量反编译里没有开它的调用点，与那四扇窗的
        //    入口同一个原因）。按 §五 那条口径：**入口由我们定并如实标出来** —— 挂在**排位窗**的 `Battle!` 上
        //    （排位本来就是「等真人」那个模式）；另外三扇窗继续用窗口内的 `Searching Oponent Popup`。
        //    **这一条映射不是复刻。**
        // 🔴 **2026-10-22（W64）就地订正（铁律 5）**：本行原来写「本窗是弹窗、不在 `currentWindow` 那个位上
        //    ⇒ **本窗不会被关**，倒计时照走（`Update` 还在跑）。这条实测过（2026-09-24）」—— **三段全错**，
        //    而且**正是那处真机缺陷的成因**：
        //      ① `WindowsManager.OpenWindow` 的全屏支不是「关 `currentWindow`」，是 `HideAllWindows()`
        //         （逐句照 `WindowsManager__OpenWindowCO.c:32-37`；`Shell/WindowsManager.cs` 的 `OpenWindow`）；
        //      ② 那个 predicate 只排除 `state == Closed` ⇒ 本窗（弹窗）**也在被藏的名单里**；
        //      ③ `Hide()` 是 `SetActive(false)` ⇒ Unity **不再给本窗派 `Update`** ⇒ 原来那句
        //         `LiveOpsEventWindow.Update → TickSearch` 一停，`SecondsLeft` 就冻在 12（真机 30s+ 不动）。
        //    ⇒ 修法不是「让本窗别被藏」（改 `OpenWindow` 与反编译相反），而是**把推进搬到常驻 manager**：
        //      `Shell/SearchOpponentManager.cs`（判据 = 原版 `SearchingOpponentWindow` 没有 `Update`，
        //      倒计时在 `SearchOpponentManager._WaitForHumanOpponent` 的协程上）。
        //      诊断全文 → `资料/普查产出_1022/W64_排位匹配卡死诊断.md`。
        SearchingOpponentWindow _searchWin;

        /// <summary>排位走全屏那扇 ⇒ **不显示**窗口内的弹窗（两扇叠在一起过，实拍抓到的）。</summary>
        protected override bool ShowInlineSearchPopup { get { return false; } }

        public override void StartMatch()
        {
            base.StartMatch();
            // 🆕 2026-10-03：**联机那一支已经在 `OnNetSearchStarted()` 里开过全屏窗了**
            //    （`base.StartMatch()` 内部调它）—— 这里**别再开一次**（会开出两扇）。
            if (NetTookOver) return;
            if (!_searchSearching()) return;              // 卡组没有督军 ⇒ `base` 已经拦下并出声了
            OpenSearchWindow(false);
        }

        /// <summary>🆕 2026-10-03（A2）：排位窗走**全屏**那扇 `SearchingOpponentWindow`。
        /// 🔴 **2026-10-22（W64）就地订正（铁律 5）**：原来这里写「本窗是弹窗 ⇒ **本窗不会被关**」——
        /// **不成立**：`OpenWindow` 的全屏支是 `HideAllWindows()`，它把**所有** `state != Closed` 的窗
        /// （含弹窗）都 `Hide()` 成 `SetActive(false)`；那正是「12 秒冻住」的成因与修法见上面 `_searchWin` 的注释。
        /// 现在 12 秒由常驻 `SearchOpponentManager` 推 ⇒ **本窗被藏着也照跑**。</summary>
        protected override void OnNetSearchStarted() { OpenSearchWindow(true); }

        /// <summary>`netWatch = true` ⇒ 这扇窗盯着联机配对结果（配到人时把敌方那格翻成 `Found`，
        /// 并且**替联机层把切场景那一口气接过来**，展示完再走）。</summary>
        void OpenSearchWindow(bool netWatch)
        {
            _searchWin = SearchingOpponentWindow.Create(Manager, DeckIndex);
            _searchWin.OnCancel = CancelSearch;
            _searchWin.NetWatch = netWatch;
            if (Manager != null) Manager.OpenWindow(_searchWin);
            if (netWatch)
                Debug.Log("[Event] 排位：这一局走**联机** ⇒ 开全屏 `SearchingOpponentWindow` 盯配对结果"
                          + "（配到人后展示「找到对手」再切战场 —— **这一态原版是死代码，时机是我们定的**）");
            else
                Debug.Log("[Event] 排位：匹配那一步开**全屏** `SearchingOpponentWindow`（**本地入口是我们定的** —— 原版查不到）");
        }

        /// <summary>`base.StartMatch` 有没有真的把匹配起起来（没起 = 卡组不合格）。</summary>
        bool _searchSearching() { return _search != null && _search.Searching; }

        /// <summary>匹配那一步收尾（排位那扇全屏搜索窗）—— 🆕 **2026-10-15（A383）顺带把本窗的模式号交给对局**。
        ///
        /// <para>本窗的 **`PlayModes`** = **`Classic 0`** —— 判据 = 原版 `RankedV2Event.get_EventPlayMode`
        /// （VA **0x1804BD440**，机器码 **`33 C0 C3`** = `xor eax,eax; ret` ⇒ 常量返回 `0`）；
        /// `RankedV3Event` 与它**同址**。⚠️ `RankedFastMode`（另一支 ranked 事件）= `13 Skirmish`，
        /// **不是本窗**；`changeRankedToggle` 切的那个 `IsRanked` **不产生任何模式号**。
        /// 读数全文 → `资料/普查产出_1014/RO_战场与窗口判据三件.md` §二。
        /// 🔴 也**不是** `RankedFriendly 11`（那一档派生 `MatchType.Unranked 170`）—— 别混。</para>
        ///
        /// <para>🔴 挂在这个钩子上的理由同 `SkirmishEventWindow`：基类紧接着就调
        /// `StartBotBattle`（`_search.OnSearchDone = () => { OnSearchFinished(); StartBotBattle(); }`），
        /// 而真正切场景的那一步不在本轮能碰的文件里。
        /// ⚠️ 联机那一支**不走这里**（模式号随开局包走，见 `NetPendingBattle.PlayMode`）。</para></summary>
        protected override void OnSearchFinished()
        {
            if (_searchWin != null) { _searchWin.Close(); _searchWin = null; }
            BattleDriver.SetPendingPlayMode(RuleEngine.GameMode.Classic);
            Debug.Log("[Event] 本局模式号 = **Classic(0)** ⇒ 已放进 `BattleDriver.SetPendingPlayMode` 通道"
                      + "（原版 `RankedV2Event.get_EventPlayMode` VA 0x1804BD440 = `33 C0 C3`）");
        }

        public override void CancelSearch()
        {
            // 🆕 **2026-10-03（A1）：联机那一支在 `base` 里【真拆局】** ——
            //    `LiveOpsEventWindow.CancelSearch` 会发 `match.cancel`，对面也退回大厅。
            //    ⚠️ 原来这里那条「取消的只是这扇窗、对面照样开局、『取消联机匹配』还没做」的警告**已作废**。
            base.CancelSearch();
            if (_searchWin != null)
            {
                _searchWin.Close();
                _searchWin = null;
            }
            Debug.Log("[Event] 排位：取消匹配 ⇒ 回到本窗（全屏那扇收掉）");
        }

        /// <summary>排位窗**没有** `Timer`、**没有** `Banned card in deck`（树里实测）—— 独有的只有上面那个
        /// `ChangeRankedToggle`，它已经在 `BuildLeftColumn` 里建完了 ⇒ 这里没有额外件。</summary>
        protected override void BuildExtras(Transform root)
        {
            // 同遭遇战窗：原版还有一层 `DEBUG`（`DebugAutoDisabler`），**不建**（方法体本地读不到）
            Debug.Log("[Event] `DEBUG` 那一层**没建** —— 原版挂 `DebugAutoDisabler`（方法体本地读不到），"
                      + "我们按「不建调试件」办");

            WireHeaderComponent(root);   // 🔴 2026-10-28（B89-E29）窗头组件接线（方法在类尾）
        }

        // ============================================================ 窗头组件接线（B89-E29 · 追加于类尾）
        /// <summary>表头建在**基类** `LiveOpsEventWindow.Build()` 里（`BuildHeader` 是 private，子类够不着返回值）
        /// ⇒ 在本子类的 `BuildExtras`（同一 `Build()` 里、排在 `BuildHeader` 之后）按路径补线。
        /// 原版 `RankedEventWindowV2.header` 就是那颗组件（`RankedEventWindowV2__Open.c:85` 调
        /// `WindowHeaderWithBackButton.Initialize(header, ev, onBack)`）；标题 = 本模式名（经典）。
        /// <para>⚠️ 放在类尾是照「新成员追加类尾」的纪律（⛔ 插进已有成员之间会让账的行号整体漂移）。</para></summary>
        void WireHeaderComponent(Transform root)
        {
            ParentEventWindow.EnsureHeaderTitleResolver();
            WindowHeaderWithBackButton.WireByPath(root, WindowHeader.RootNameGameMode, () => CloseButtonClick(),
                                                  Loc.T("MainMenu/GameMode/Classic"), null, HeaderDrawers());
        }

        // ================================================================================================
        //  🆕 2026-10-28（`B93_D1` · 账 `B93_Q2 :651`）—— `ChangeRankedToggle` 那颗开关粒的图，按状态换。
        //  **追加在类尾**（⛔ 中段加行会让账按 `文件:行号` 的落点整体漂移）。
        // ================================================================================================
        /// <summary>`ChangeRankedToggle/Image`（= 原版 `ToggleDisplay.toggleImage`；prefab 里那颗 `Image`
        /// `m_Sprite` 出厂 `40_main_bt_toggle_on`）。建在 `BuildLeftColumn`，由 <see cref="SetRankedToggle"/> 换图。</summary>
        ImageQuad _tgKnob;

        // ============================================================ 类尾追加（B94_Y2 2026-10-29）
        /// <summary>自检读口：`LeaderboardButtonClick()` 因 `FeatureChecker(PlayerLeaderboard)` 关闭而**早退**的次数。
        /// <para>⚠️ 追加在**类尾**（⛔ 别插中段 —— 会让账按 `文件:行号` 的落点整体漂移）。</para></summary>
        public int LeaderboardBlockedForTest { get; private set; }

        // ============================================================ 类尾追加（B99_A4 2026-10-30）
        /// <summary>`Ranked Division Info/Content/Timer` 那一行的**截止时刻**（= 原版 `RankingDisplay.timerDisplay`
        /// 由 `RankingDisplay.Initialize` 灌进去的那一格）。
        /// <para>🔴 **本地恒 `null`（判据）**：赛季结束时刻 = 服务端 LiveOps 的 `IRankedEvent` 数据
        /// （`decomp_full/RankingDisplay__Initialize.c` 尾部：`if (this+0x30 != null &amp;&amp; dateTime.HasValue) TimerDisplay.Initialize(...)`）
        /// —— 本地 13 份活动 SO 全过期、没有在期实例。</para>
        /// <para>🔴 **为什么 `null` ⇒ 整棵不建**：原版 `TimerDisplay__UpdateTimer.c` 第一条
        /// `if (*(char *)(this+0x78) == '\0') return;` = **静默返回**（不写字、不动 GameObject）
        /// ⇒ 建了也只会把 prefab 占位（西语 `Termina en: 23d 5h`）留在屏幕上 = **假倒计时**
        /// ⇒ 按 §18·0「照抄原版」+ §2·4「留开关，不硬删」，这里做成**一个开关**：有值才建那一行。</para>
        /// <para>⚠️ 追加在**类尾**（⛔ 别插中段 —— 会让账按 `文件:行号` 的落点整体漂移，铁律 18·b）。</para></summary>
        public static System.DateTime? RankTimerDeadline;
    }
}
