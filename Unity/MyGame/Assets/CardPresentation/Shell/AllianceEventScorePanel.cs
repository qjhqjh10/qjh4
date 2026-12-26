// AllianceEventScorePanel.cs — A103：原版 prefab **`Alliance Event Score Panel`**（根组件类 `AlliancesEventScorePanel`）
//
// ============================ 出处（判据一律现读）============================
//   python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "Alliance Event Score Panel" \
//          --depth 14 --relative --md          # **38 个节点**（根 + 37）
//   · 根组件字段（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/AlliancesEventScorePanel.cs`，字段偏移逐条核过）：
//       `+0x20 scoreBar` · `+0x28 leaderboardButton` · `+0x30 leaderboardButtonNotInAlliance` ·
//       `+0x38 allianceNameText` · `+0x40 inAllianceGO` · `+0x48 notInAllianceGO` ·
//       `+0x50 joindAllianceButton` · `+0x58 leaderboardPopup`(ComponentReference<GameWindow>) ·
//       `+0x60 leaderboardToOpen`(string)
//   · 方法体：`AlliancesEventScorePanel__Initialize.c` · `…__JoinAllianceButtonClick.c` ·
//             `…__LeaderboardButtonClick.c`   —— 两态就是那两支 `SetActive`：
//       `AlliancesManager.IsInGroup == false` ⇒ `inAllianceGO.SetActive(false)` + `notInAllianceGO.SetActive(true)`；
//       反之 ⇒ `inAllianceGO` 开、`notInAllianceGO` 关，再 `allianceNameText.SetText(...)` + `scoreBar.Initialize(...)`。
//
// ⚠️ **这是「面板」不是窗**：根组件是 `MonoBehaviour`（`AlliancesEventScorePanel`）、**不是 `GameWindow`**
//    ⇒ **没有 `type` / `placement` / `closeOnESC` 可填、也**⛔**不注册进 `WindowsManager`**（如实记，
//    别为了「凑一条注册」给它编一个窗身份）。它的父件是 **`Alliance Detail View`**（现读 prefab 父链）。
//
// ============================ 🔴 6 处「自己 active、祖先 inactive」============================
//   现读 `No Alliance` 自己 **act = F**，而它下面 6 颗**自己 act = T**：
//     `Background` · `Join Alliance text` · `Join Alliances Button`(+它的 `Button Text`) ·
//     `Leaderboard Button`(+它的 `Button Text`)
//   uGUI 与渲染判的都是 **`activeInHierarchy`（整条父链）** ⇒ **原版出厂根本不画这 6 件**
//   （判据：`LayoutGroup.cs:60-79` 只收 `activeInHierarchy` 的子件）。
//   ⇒ 本件的做法 = **照 prefab 的兄弟序把那 6 颗建在 `No Alliance` 底下**、`No Alliance` 自己关着，
//     ⛔ **不照 `activeSelf` 把它们提到根上**（提到根上 = 出厂就画 6 件原版不画的东西），
//     ⛔ **也不逐颗 `SetActive(false)`**（那会把「自己 act = T」这条字段改掉、与 prefab 不一致）。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 prefab `Alliance Event Score Panel`（`AlliancesEventScorePanel`）：联盟活动记分面板。</summary>
    public class AllianceEventScorePanel : MonoBehaviour
    {
        // 分层（渲染队列，⛔ 不是 z）—— 本件占 **3960–3968**
        //  ⚠️ 与 `EnergySinglePlayerOnlyEventWindow`（3935–3945）· `AllianceEventScoreInfo`（3975–3981）不重叠。
        public const int QBg = 3960;     // `No Alliance/Background`
        public const int QArt = 3961;    // 按钮底 / 进度条底
        public const int QArt1 = 3962;   // 压在底上的那一层
        public const int QText = 3963;
        public const int QHit = 3968;

        /// <summary>🔴 **2026-10-14（A812）**：「联盟名」那一格的**出厂占位串**（原版 prefab 的原文）。
        /// **两处共用这一份**（⛔ 别在别处再写一遍字面量 —— CLAUDE.md §三：两处写同一条规则 = 迟早不一致）：
        /// ① `Build()` 建那颗 TMP 时的初值 ② `SetAllianceName("")` 的**回写值**（见那个方法头）。</summary>
        public const string PlaceholderName = "Alliance Name";

        // ============================================================ 几何（现读 `--relative`，根在 0,0）
        const float RootW = 383.59f, RootH = 511.52f;
        static readonly PxRect InAllianceR = new PxRect(0f, -9.56f, 383.59f, 501.96f);   // act = T
        static readonly PxRect NameR       = new PxRect(8.28f, -9.56f, 375.31f, 38.23f);
        static readonly PxRect ViewLbR     = new PxRect(74.71f, 58.97f, 308.88f, 123.62f);
        static readonly PxRect ViewLbTxR   = new PxRect(85.89f, 63.80f, 296.94f, 118.78f);
        static readonly PxRect ScoreInfoR  = new PxRect(54.84f, 144.36f, 328.75f, 502.25f);  // 嵌套子 prefab
        static readonly PxRect NoAllianceR = new PxRect(8.47f, 11.30f, 375.11f, 500.22f);   // act = **F**
        static readonly PxRect NoBgR       = new PxRect(25.51f, 11.30f, 358.08f, 500.22f);
        static readonly PxRect JoinTxR     = new PxRect(8.47f, 11.30f, 375.50f, 242.05f);
        static readonly PxRect JoinBtnR    = new PxRect(74.71f, 252.34f, 308.88f, 316.99f);
        static readonly PxRect JoinBtnTxR  = new PxRect(85.89f, 257.16f, 296.94f, 312.15f);
        static readonly PxRect NoLbR       = new PxRect(74.90f, 324.02f, 309.08f, 388.67f);
        static readonly PxRect NoLbTxR     = new PxRect(86.09f, 328.85f, 297.14f, 383.83f);

        const string ArtMulligan = "UI_Button_Mulligan";                          // 410×124 · 九宫 (333,96,333,96)
        const string ArtNoBg     = "UI_Deck_Information_submenu_Back_opaque";     // 69×63 · 九宫 (18,18,18,18)
        static readonly Vector4 MullBorder = new Vector4(333f, 96f, 333f, 96f);
        static readonly Vector4 NoBgBorder = new Vector4(18f, 18f, 18f, 18f);
        static readonly Color NoBgTint = new Color(0f, 0f, 0f, 0.204f);           // 实读 (0,0,0,0.204)

        // ============================================================ 建出来的东西
        readonly List<string> _missArt = new List<string>();
        Transform _root, _inAlliance, _noAlliance, _name, _viewLb, _joinBtn, _noLb;
        AllianceEventScoreInfo _scoreInfo;
        bool _inAllianceState = true;      // = prefab 出厂那一档（`In Alliance` act T / `No Alliance` act F）

        public GameObject InAllianceGo { get { return _inAlliance != null ? _inAlliance.gameObject : null; } }
        public GameObject NoAllianceGo { get { return _noAlliance != null ? _noAlliance.gameObject : null; } }
        public Transform Root { get { return _root; } }
        public Transform AllianceName { get { return _name; } }
        public Transform ViewLeaderboardButton { get { return _viewLb; } }
        public Transform JoinAlliancesButton { get { return _joinBtn; } }
        public Transform NoAllianceLeaderboardButton { get { return _noLb; } }
        /// <summary>嵌在 `In Alliance` 里那一棵 `Alliance Event Score Info`（原版是**嵌套子 prefab**）。</summary>
        public AllianceEventScoreInfo ScoreInfo { get { return _scoreInfo; } }
        /// <summary>当前这一态（`true` = 已入盟那一支）。</summary>
        public bool IsInAlliance { get { return _inAllianceState; } }
        public List<string> MissingArt { get { return _missArt; } }

        // ============================================================ 建
        /// <summary>在 <paramref name="parent"/> 下建出这一棵，**根框原点** = (<paramref name="x1"/>, <paramref name="y1"/>)。
        /// ⚠️ 根框尺寸恒为原版的 **383.59 × 511.52**（所有子件坐标都是按它算的）。</summary>
        public static AllianceEventScorePanel Create(Transform parent, float x1, float y1,
                                                     string name = "Alliance Event Score Panel")
        {
            var go = new GameObject(name, typeof(RectTransform));   // 🔴 2026-10-28（B91）原来不带 RectTransform ⇒ 裸 `Transform` 没有 rect ⇒ `SetPxSize` 早退、根框恒 0（[D3] ⑦ 量出 −1×−1）。写法见 `MenuDraw.cs:154`
            var c = go.AddComponent<AllianceEventScorePanel>();
            c._root = go.transform;
            go.transform.SetParent(parent, false);
            // 根自己也带矩形（原版根框 **383.59 × 511.52**；子件坐标都是「面板帧 + (x1,y1)」的绝对 px）
            MenuDraw.ApplyPxRect(go.transform, parent, new PxRect(x1, y1, x1 + RootW, y1 + RootH));
            c.Build(x1, y1);
            // 🆕 会话447（离线接线）：真实运行（Player / PlayMode）里 `Create` 的宿主只有 `DraftModeWindow.BuildAlliancePage` ——
            // 它建完会固定调 `SetInAlliance(false)`（旧口径「本地不在盟」）。这里在运行态自动按本地离线联盟绑定，
            // 并让之后的显式 `SetInAlliance` 跟随本地权威（见下），于是 Draft 联盟页在已入盟时显示真实盟名、未入盟走 No Alliance，
            // 无需改 `DraftModeWindow.cs`。⚠️ Editor 批处理（isPlaying=false）不自动绑 ⇒ 旧 A103 自检的「出厂 In Alliance」原样保留。
            if (Application.isPlaying) c.RefreshFromLocalAlliance();
            return c;
        }

        void Build(float x1, float y1)
        {
            _missArt.Clear();

            // `In Alliance`（VLG · 出厂 act = T）
            _inAlliance = MenuDraw.Node(_root, "In Alliance", Off(InAllianceR, x1, y1));
            //   ① `Alliance Name`（TMP fs 40.85 · 基准 36 · auto[18~72] · Center/Midline · **折行=0**）
            var nmR = Off(NameR, x1, y1);
            var nm = MenuDraw.Text(_inAlliance, nmR, PlaceholderName, Color.white, "Alliance Name",
                                   40.85f, QText, face: TmpFont.Face.LatinUi);
            // 折行=0 ⇒ 不走 `TextBox` 那条（`SetWrapWidth`）；自适应用的框仍然要给（原版 `m_enableAutoSizing`）。
            if (nm != null) nm.SetAutoFitBox(LayoutSpace.Px(nmR.W), LayoutSpace.Px(nmR.H), 18f, 72f, 36f);
            _name = nm != null ? nm.transform : null;

            //   ② `View Leaderboard Button`（`UI_Button_Mulligan` 九宫 · `EverguildButton` trans=2 ColorTint）
            var vr = Off(ViewLbR, x1, y1);
            _viewLb = MenuDraw.Node(_inAlliance, "View Leaderboard Button", vr);
            var vbg = MenuDraw.Rect(_viewLb, Art(ArtMulligan), vr, "Bg", QArt);
            var vtx = Off(ViewLbTxR, x1, y1);
            // 🔴 **2026-10-18（第六轮）：这颗钮的字走词条** —— 键 = 原版那颗 `Button Text` 的
            //   `Localize.mTerm` 原文 **`MainMenu/RankedWindow/Leaderboard`**（本批按 pid 亲读；那颗的父链 =
            //   `Button Text < View Leaderboard Button < In Alliance < Alliance Event Score Panel < …`
            //   ⇒ **与我们这颗逐节同名**）。
            //   ⚠️🔴 **这是一条【跨窗共用】的键，不是排位窗专属**：全库 6 颗，横跨排位窗
            //   （`Ranked Division Info/RankedEventWindow[*]` 的 `LeaderboardButton`）· **本面板**（这一颗 +
            //   下面那颗 `Leaderboard Button`）· 头像页（`Profile Tab > Ranking > Current Rank/Highest Rank`）。
            //   英文列 = TMP 原文 `Leaderboard`；中文列 = `zh_CN.csv:119`「排行榜」。
            MenuDraw.Text(_viewLb, vtx, Loc.T("MainMenu/RankedWindow/Leaderboard"), Color.white, "Button Text", 40f, QText, face: TmpFont.Face.LatinCardBody);
            MenuDraw.Hit(_viewLb, "ButtonHit", vr, QHit, OnLeaderboardClick, vbg, ArtMulligan,
                         ArtMulligan + "_hover", ArtMulligan + "_Pressed",
                         clickCue: WindowSounds.PositiveCue);

            //   ③ `Alliance Event Score Info`（**嵌套子 prefab**，框与本件 standalone 那一份逐位相同，
            //      只是原点偏到 (54.84,144.36) —— 现读两处的子件坐标差**恰好**是这个偏移）
            _scoreInfo = AllianceEventScoreInfo.Create(_inAlliance, Off(ScoreInfoR, x1, y1));

            // `No Alliance`（出厂 **act = F**）—— 下面 6 颗**照 prefab 建在它底下**，⛔ 别提到根上
            _noAlliance = MenuDraw.Node(_root, "No Alliance", Off(NoAllianceR, x1, y1));
            MenuDraw.Nine(_noAlliance, Art(ArtNoBg), Off(NoBgR, x1, y1), NoBgBorder, 69f, 63f, QBg,
                          NoBgTint, true, "Background");
            var jtR = Off(JoinTxR, x1, y1);
            // 🔴 **2026-10-18（第六轮）：这句字走词条** —— 键 = 原版那颗 `Join Alliance text` 的
            //   `Localize.mTerm` 原文 `SocialMenu/Alliances/JointToEarnRewards`（2 颗；父链 =
            //   `Join Alliance text < No Alliance < Alliance Event Score Panel < …` ⇒ **节点名与我们这颗逐字相同**）。
            //   英文列 = TMP 原文 `Join an alliance to gain additional rewards`；中文列取 `zh_CN.csv:263` 的**近邻**
            //   （⚠️ 那条的英文串是 `Join an Alliance for extra Rewards`，与我们这串**不同** ⇒ 属最近邻、不是精确命中）。
            //   ⛔ 节点名 `"Join Alliance text"` 与那串字号/基准实参没动。
            var jt = MenuDraw.TextBox(_noAlliance, jtR, Loc.T("SocialMenu/Alliances/JointToEarnRewards"),
                                      Color.white, "Join Alliance text", 41.4f, 18f, QText, 41.4f, 36f, face: TmpFont.Face.LatinCardBody);
            if (jt != null) { /* hAlign = Center/Middle ⇒ 不调 Align* */ jt.SetSmallScreenFontSizes(40f, 15f); }   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：`Draft Mode Timed Mode Window ▸ Draft Mode Pay State ▸ Alliance Scoring Panel ▸ No Alliance ▸ Join Alliance text` = 40/15）
            var jbR = Off(JoinBtnR, x1, y1);
            _joinBtn = MenuDraw.Node(_noAlliance, "Join Alliances Button", jbR);
            var jbg = MenuDraw.Rect(_joinBtn, Art(ArtMulligan), jbR, "Bg", QArt);
            // 🔴 **2026-10-18（第五轮）：这颗钮的字走词条** —— 键 = 原版那颗 `Button Text` 的
            //   `Localize.mTerm` 原文 **`MenuDeck/HUD/SearchFilter`**（**与卡组线那几颗、以及
            //   `Shell/AlliancesTab.cs` 的搜索框占位符**同一条 mTerm！本批按 pid 亲读：该 mTerm 全库 11 颗，
            //   6 颗在 `SocialMenu/` / `Draft Mode` 族 —— 本颗 = `No Alliance > Join Alliances Button >
            //   Button Text`，其父链里还有 `Alliance Event Score Panel`）。
            //   ⚠️ 同一条 mTerm 跨族 ⇒ 见 `Shell/AlliancesTab.cs` 那条注释里的就地订正。
            //   英文列 = 那颗 TMP 的 `m_text` 原文 `Search`；中文列 = 「搜索」(`zh_CN.csv:10`)。
            //   ⛔ 节点名 `"Button Text"` 不动（`Editor/MainMenuScene.cs` 的 §A103 那一节按名找它）。
            MenuDraw.Text(_joinBtn, Off(JoinBtnTxR, x1, y1), Loc.T("MenuDeck/HUD/SearchFilter"),
                          Color.white, "Button Text", 36f, QText, face: TmpFont.Face.LatinCardBody);
            MenuDraw.Hit(_joinBtn, "ButtonHit", jbR, QHit, OnJoinAllianceClick, jbg, ArtMulligan,
                         ArtMulligan + "_hover", ArtMulligan + "_Pressed",
                         clickCue: WindowSounds.PositiveCue);
            var lbR = Off(NoLbR, x1, y1);
            _noLb = MenuDraw.Node(_noAlliance, "Leaderboard Button", lbR);
            var lbg = MenuDraw.Rect(_noLb, Art(ArtMulligan), lbR, "Bg", QArt);
            // 🔴 **2026-10-18（第六轮）**：同一条键（`MainMenu/RankedWindow/Leaderboard`，**跨窗共用**，
            //   见上面 `View Leaderboard Button` 那颗的注释）。本颗的父链实测 =
            //   `Button Text < Leaderboard Button < No Alliance < Alliance Event Score Panel < …` ⇒ 与我们的逐节同名。
            MenuDraw.Text(_noLb, Off(NoLbTxR, x1, y1), Loc.T("MainMenu/RankedWindow/Leaderboard"),
                          Color.white, "Button Text", 36f, QText, face: TmpFont.Face.LatinCardBody);
            MenuDraw.Hit(_noLb, "ButtonHit", lbR, QHit, OnLeaderboardClick, lbg, ArtMulligan,
                         ArtMulligan + "_hover", ArtMulligan + "_Pressed",
                         clickCue: WindowSounds.PositiveCue);

            // 出厂那一档 = `In Alliance` 开 / `No Alliance` 关（= prefab 实测值）
            SetInAlliance(true); SetLeaderboardId(null);
        }

        // ============================================================ 状态 → 参数（两态）
        /// <summary>两态开关 —— **原版那两条 `SetActive` 的等价物**
        /// （判据：`AlliancesEventScorePanel__Initialize.c`，条件来自 `AlliancesManager.IsInGroup`）。
        /// <para>`true` ⇒ `In Alliance` 开 / `No Alliance` 关（并给记分条喂名字与分数）；
        /// `false` ⇒ 反过来。⚠️ 原版 `IsInGroup` 要服务器；本仓没有 ⇒ 这是**显式状态口**
        /// （出厂 = `true`，照 prefab 实测值），⛔ 不假装我们从服务器读到了它。</para></summary>
        public void SetInAlliance(bool inAlliance)
        {
            // 会话447：运行态一旦由 `RefreshFromLocalAlliance` 绑定（`Create` 自动 / 调用方显式），联盟内/外只认本地权威仓库 ——
            // 旧调用点 `DraftModeWindow` 写死的 `SetInAlliance(false)` 不再能把已入盟玩家压成 No Alliance 空态（带一次日志）。
            if (_allianceWatch && Application.isPlaying)
            {
                bool actual = SocialData.AllianceIsMember;
                if (inAlliance != actual)
                {
                    if (!_warnedOverride) { _warnedOverride = true; Debug.Log("[Alliance] `Alliance Event Score Panel.SetInAlliance(" + inAlliance + ")`：面板已绑定本地联盟状态（实际在盟=" + actual + "）⇒ 以本地权威为准。"); }
                    inAlliance = actual;
                }
            }
            _inAllianceState = inAlliance;
            if (_inAlliance != null) _inAlliance.gameObject.SetActive(inAlliance);
            if (_noAlliance != null) _noAlliance.gameObject.SetActive(!inAlliance);
        }
        bool _warnedOverride;

        /// <summary>联盟名那一格（原版 `allianceNameText`；`Initialize(string allianceName, …)` 里灌）。
        /// 出厂态 = **prefab 原文 `PlaceholderName`**（本地没有联盟名 ⇒ ⛔ 不编一个名字）。
        /// 🔴 **2026-10-14（A812）用户拍板**：**空串 ⇒ 回写占位串**（不是「什么都不做」）——
        /// 这条以前是**三方打架**：实现「不动」· 日志说「保持出厂原文」（= 与实现不符）· 断言
        /// （`Editor/MainMenuScene.cs`）说「回到出厂原文」。⚖️ **裁的是「回写」那一边**：它同时满足
        /// 日志文案与断言，且不需要给「空串」编一个新语义。⚠️ 原版语义**本地读不到**
        /// （`Initialize(string,…)` 直接灌串；空串怎么处置只有**远端 group service** 有真值）
        /// ⇒ **这是我们的口径、不是原版判据**。</summary>
        public void SetAllianceName(string name)
        {
            var lb = _name != null ? _name.GetComponent<Label>() : null;
            if (lb == null) return;
            if (string.IsNullOrEmpty(name))
            {
                Debug.Log("[Alliance] `SetAllianceName` 收到空串 ⇒ **回写 prefab 出厂原文 `'" + PlaceholderName
                        + "'`**（⛔ 不编一个名字）—— A812 的口径，见本方法头。");
                lb.SetText(PlaceholderName);
                return;
            }
            lb.SetText(name);
        }

        /// <summary>把分数与阈值转给嵌在里面的那条记分条（原版 `Initialize(…)` 的尾段就是
        /// `scoreBar.Initialize(currentScore, scoringThresholds)`）。</summary>
        public void SetScore(int currentScore, int[] thresholds)
        {
            if (_scoreInfo != null) _scoreInfo.SetMilestones(currentScore, thresholds);
        }

        // ============================================================ 两颗钮点什么
        // 原版（`AlliancesEventScorePanel__JoinAllianceButtonClick.c` / `…__LeaderboardButtonClick.c`，
        //   逐条现读）：
        //   · `JoinAllianceButtonClick()` = `WindowsManager.CloseAllWindows()` +
        //     `NavigationPanelController.GetToggle(NavigationPanelToggleType.Social).toggle.isOn = true`
        //     ⇒ **切到 Social 页（找联盟那一页）**，不是「什么都做不了」。
        //   · `LeaderboardButtonClick()` = `ResourcesBarController.ToggleOverlay(false)` +
        //     `WindowsManager.OpenWindow(leaderboardPopup)`（窗 id = `leaderboardToOpen`）。
        //
        // 🔴 **2026-10-25（N9 · 账 129/130）**：这两条原来**只弹一句自拟的「暂无服务器」**。
        //   查证结论：这两跳**都是纯客户端导航**（关窗 + 点导航钮 / 开一扇本地窗），
        //   数据才需要服务器 ⇒ 原版这条链**本地可复刻**，没有理由停在「点了没反应」。
        //   · 129 的等价件本仓全在：`WindowsManager.CloseAllWindows()` · `MainMenuRuntime.OpenSocial()` ·
        //     `MainMenuRuntime.SetNavToggle(NavigationPanelToggleType.Social)`。
        //   · 130 的等价件 = `MainMenuRuntime.OpenLeaderboard(LeaderboardKind.Draft)` ——
        //     ⚠️ **选 Draft 这一档是照原版入口链推的**：我们这一族面板的父件是轮抽/联盟活动那一支
        //     （`Alliance Detail View`），原版那颗 `leaderboardPopup` 就是**轮抽榜**；
        //     `ResourcesBarController.ToggleOverlay(false)` 在我们这边**没有对应物**（本仓没有资源栏的
        //     展开遮罩这一层）⇒ 如实记着，**不假装关过**。
        void OnJoinAllianceClick()
        {
            Debug.Log("[Alliance] `Join Alliances Button` ⇒ 关掉所有窗 + 切到 Social 页"
                    + "（原版 `JoinAllianceButtonClick()` = `CloseAllWindows()` + 点亮 Social 那颗导航钮）。");
            var wm = WindowsManager.Instance;
            if (wm != null) wm.CloseAllWindows();
            var rt = MainMenuRuntime.InstanceOrFind();
            if (rt != null) rt.OpenSocial();
            else Debug.LogWarning("[Alliance] 没有 `MainMenuRuntime` ⇒ Social 页开不了（不在主菜单场景）");
            // 原版那一句是 `GetToggle(Social).toggle.isOn = true`；本仓 = 点亮左竖导航第 4 颗。
            // ⚠️ 用户 2026-10-24 的口径下 Social 那颗**是隐藏的**（节点照建、`SetActive(false)`）——
            //   这里点不亮它，但**社交窗本身照开**（`OpenSocial()` 与导航钮可见性无关）。
            MainMenuRuntime.SetNavToggle(MainMenuRuntime.NavigationPanelToggleType.Social);
        }

        void OnLeaderboardClick()
        {
            Debug.Log("[Alliance] `Leaderboard Button` ⇒ 开**轮抽榜**"
                    + "（原版 `LeaderboardButtonClick()` = `OpenWindow(leaderboardPopup)`，"
                    + "窗 id = `leaderboardToOpen` = `" + (_leaderboardToOpen ?? "null") + "`"
                    + " ⇒ ⚠️ 本仓没有「id → 榜窗」的映射表（那份表在 LiveOps 下发数据里）"
                    + "⇒ 只按本仓已有的**轮抽榜**开（如实记，⛔ 不凭空造映射）。");
            var rt = MainMenuRuntime.InstanceOrFind();
            if (rt == null)
            {
                Debug.LogWarning("[Alliance] 没有 `MainMenuRuntime` ⇒ 排行榜开不了（不在主菜单场景）");
                return;
            }
            // ⚠️ 原版这一步之前还有 `ResourcesBarController.ToggleOverlay(false)`；
            //   本仓没有「资源栏展开遮罩」这一层 ⇒ 没有可关的东西（如实记，⛔ 不假装关过）。
            rt.OpenLeaderboard(LeaderboardKind.Draft);
        }

        // ============================================================ 🆕 2026-10-27（C5 批 · 账 128）
        // 🔴 纪律：这一段**追加在类尾**（本文件被账按行号引用 ⇒ 只允许末尾追加）。

        /// <summary>原版 `AlliancesEventScorePanel.leaderboardToOpen`（字段 `+0x60`）：**要开哪张榜**的 id 串。
        /// 空 = 原版 `Initialize` 里那条「两颗榜钮都 `SetActive(false)`」。**出厂 = null（= 两钮关）**。</summary>
        public string LeaderboardToOpen { get { return _leaderboardToOpen; } }
        string _leaderboardToOpen;

        /// <summary>= 原版 `AlliancesEventScorePanel.Initialize(…, string leaderBoardID)` 的**那一支**
        /// （逐句，判据 `decomp_full/AlliancesEventScorePanel__Initialize.c:103-140`）：
        /// `leaderBoardID` **空** ⇒ `Leaderboard Button` 与 `View Leaderboard Button` **两颗都 `SetActive(false)`**；
        /// **非空** ⇒ 两颗开 + 把串存进 `leaderboardToOpen` + 点击时用它开榜窗。
        /// <para>⚠️ 原版空/非空两支都**先 `RemoveAllListeners`**（监听是运行时挂的）；我们两颗钮是
        /// `MenuDraw.Hit` 建死的同一条回调，只按 id 判显隐与目标 ⇒ 不需要摘挂。
        /// ⚠️ **出厂 `null`**：本地没有活动数据（`leaderboardId` 由 LiveOps 下发）⇒ **两钮关**
        /// （改前是「恒亮」，与原版相反 —— 断言已在 `Editor/MainMenuScene.cs` 按目标态改好）。</para></summary>
        public void SetLeaderboardId(string leaderboardId)
        {
            _leaderboardToOpen = string.IsNullOrEmpty(leaderboardId) ? null : leaderboardId;
            bool on = _leaderboardToOpen != null;
            if (_viewLb != null && _viewLb.gameObject.activeSelf != on) _viewLb.gameObject.SetActive(on);
            if (_noLb != null && _noLb.gameObject.activeSelf != on) _noLb.gameObject.SetActive(on);
            Debug.Log("[Alliance] `SetLeaderboardId(" + (leaderboardId ?? "null") + ")` ⇒ 两颗 `Leaderboard Button` "
                    + (on ? "**开**（点击开 id = " + _leaderboardToOpen + " 那张榜）" : "**都关**（原版：id 空 ⇒ 两钮 SetActive(false)）"));
        }

        // ============================================================ 🆕 会话447：按本地离线联盟状态绑定（原版 `Initialize` 的 `IsInGroup` 分叉）
        // 原版 `AlliancesEventScorePanel.Initialize`（`decomp_full/AlliancesEventScorePanel__Initialize.c` /
        // ilspy `AlliancesEventScorePanel.cs:56-162`）：`AlliancesManager.IsInGroup` 真 ⇒ 开 `In Alliance`、关 `No Alliance`、
        // `allianceNameText = allianceName`、`scoreBar.Initialize(currentScore, scoringThresholds)`；假 ⇒ 反之。
        //   · `IsInGroup` / `allianceName` 的离线等价有据可做：`SocialData.AllianceIsMember` / 当前 Group 快照的盟名；
        //   · `currentScore = AlliancesManager.GetEventScore(draftData.eventId)`、`scoringThresholds = draftData.milestones` 是
        //     **活动下发数据 + 服务器记分**：本地活动目录里没有联盟轮抽的实时分数/里程碑 ⇒ **不编数字、不调 `SetScore`**
        //     （记分条保持出厂占位值，并出声）；`leaderboardId` 同样无源 ⇒ `SetLeaderboardId(null)` 两钮隐藏。
        // 调用方 = 轮抽结算/联盟页的宿主（`DraftModeWindow.BuildAlliancePage`）。该文件本轮不在白名单 ⇒ 见交付回报的接线点；
        // 老宿主（MainMenuScene / B109_E12）继续走显式 `SetInAlliance` 原语义，不受影响。
        bool _allianceWatch;

        /// <summary>按本机离线联盟仓库铺 `In Alliance / No Alliance`（之后随 `SocialData.AllianceChanged` 自动重铺）。</summary>
        public void RefreshFromLocalAlliance()
        {
            if (!_allianceWatch) { _allianceWatch = true; SocialData.AllianceChanged += OnLocalAllianceChanged; }
            ApplyLocalAllianceState();
        }

        void OnLocalAllianceChanged()
        {
            if (this == null) { SocialData.AllianceChanged -= OnLocalAllianceChanged; return; }
            ApplyLocalAllianceState();
        }

        void OnDestroy()
        {
            if (_allianceWatch) { SocialData.AllianceChanged -= OnLocalAllianceChanged; _allianceWatch = false; }
        }

        void ApplyLocalAllianceState()
        {
            try { SocialData.EnsureAllianceLoaded(); }
            catch (System.Exception e) { Debug.LogWarning("[Alliance] Alliance Event Score Panel：离线联盟仓库读取异常：" + e.Message); }
            bool inAlliance = SocialData.AllianceIsMember;
            if (inAlliance)
            {
                var g = SocialData.AllianceCurrentGroupSnapshot();
                string name = g != null ? (g.Name ?? "") : (SocialData.AllianceName ?? "");
                SetAllianceName(name);
                SetInAlliance(true);
            }
            else SetInAlliance(false);
            SetLeaderboardId(null);     // 原版 id 来自活动下发；离线无源 ⇒ 两钮关（不是漏接）
            Debug.Log("[Alliance] `Alliance Event Score Panel` 按本地离线联盟绑定：InAlliance=" + inAlliance
                    + (inAlliance ? " · 盟名=" + (SocialData.AllianceName ?? "") : "")
                    + "。⚠️ 活动分数/里程碑/榜 id 在服务器与活动下发数据里，离线无源 ⇒ 记分条保持 prefab 出厂占位、不上编数字。");
        }

        // ============================================================ 助手
        static PxRect Off(PxRect r, float x1, float y1)
            => new PxRect(r.x1 + x1, r.y1 + y1, r.x2 + x1, r.y2 + y1);

        /// <summary>取图 + 记账（`MenuDraw.Rect/Nine` 取不到图会**静默 return null** ⇒ 整层消失）。</summary>
        public Texture2D Art(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t == null && !_missArt.Contains(name)) _missArt.Add(name);
            return t;
        }
    }
}
