// SearchingMatchPopup.cs — 四扇「战斗入口」窗**共用的** `Searching Oponent Popup`
//   （原版 `SearchingMatchWindowDemo : GameWindow`；在本版里它是**宿主窗口根下的一个子树**、出厂 `act=0`）
//
// ============================ 出处（逐条实读）============================
// · **几何** = `资料/阶段二_战斗入口_原版规格.md` §二 A 的「`Searching Oponent Popup` 的内部」表
//   ＋ `py 工具/menu_rect.py bundle_menus_assets_all -4201586819119755918 --depth 6`（2026-09-24 复核）。
// · **行为** = `工具/_probe_deckinfo.py … --class SearchingMatchWindowDemo` 解出的**序列化字段**：
//     `timeBetweenSearchingLetters = 0.5` · `timeToShowNoPlayersMessage = 15` · **`useFewPlayerMessage = 0`**
//     · `closeOnESC = 1` · `type = 1 Popup` · `windowsPlacement = 15 Popup` · `extraScaleSmallScreen = 1.0`
// · **`OnEnable`**（`SearchingMatchWindowDemo__OnEnable.c`）：`searchingText.alpha = 0` ·
//   `notEnoughPlayersText` 的 GO `SetActive(false)` · `StopAllCoroutines()` → 起**打字机**协程
//   （`_TypeWriteEffect_d__14`，每字 `timeBetweenSearchingLetters` 秒）→ 注册 `MatchMakerManager.OnSearchCancelled`。
// · **`CancelSearchButtonOnClick` → `CancelSearch`**：找 `MatchMakerManager` 调 `CancelSearch`。
//
// 🔴 **`useFewPlayerMessage = 0`（练习窗与遭遇战窗【都是 0】）⇒「人少」那句【不显示】** ——
//    两份 prefab 里那句话的文案还不一样（短句 / 长句），但既然开关是 0，**照原版就不画**，别自己点亮它。
//    ⚠️ **2026-10-17（B27）补一句更硬的话**：本地**5 份** `SearchingMatchWindowDemo` 实例
//    （四扇战斗入口窗各一份 + 一份变体）**5/5 都是 0**（逐份读过，清单见下面 A925 那一节）
//    ⇒ 那行字**原版一次也没显示过**。
//
// 🆕 **2026-10-17（B27·A925）**：本窗那行 `Main Search message` **同时也是联机层的「提示行」的消费方**
//    （大厅阶段对面掉线 / 离开 / 回来时，`NetMatchmaking.OnHint` 说的那句话落在这一行上）——
//    判据、为什么接在**这一行**而不是别的节点、以及**这条链是我们的口径（不是复刻）**，
//    全部写在下面 `ShowHint` 上面那一节里。
// 🔴 **两处图集不同**：`40k_popup`（九宫格 169,160,169,160 · 359×336）与 `40k_popup_texture`
//    （**Tiled** · 128×128 · `m_PixelsPerUnitMultiplier = 2.0` ⇒ **一格 64px**）——
//    这两个数是**工程里已有的两处先例**（`PromptPopup.FillTilePx` / `Battle/WaitBanner.cs` 的 `FillTilePx`），照抄。
using UnityEngine;
using CardPresentation.Net;      // 🆕 2026-10-17（B27·A925）：提示行那个口在 `NetMatchmaking` 里

namespace CardPresentation
{
    /// <summary>「正在搜索对手」那个弹窗。**挂在宿主窗口根下**（照原版的层级），出厂是关着的。</summary>
    public class SearchingMatchPopup : MonoBehaviour
    {
        // 层：**高于**宿主窗自己的内容（`PracticeModePopup.QPr = 3100` · 活动窗 3120 档），**低于** `PromptPopup`（3140）
        // 🔴 **一层一个队列**（同队列「谁盖谁」不可控 —— 第一版把 6 层塞进一个 3130，
        //    整屏压暗的中心恰好是屏幕中心 ⇒ 一旦它赢，面板整块被压暗盖住、文字还在（2026-09-24 找茬抓到）。
        //    ⚠️ 本窗的**背板命中区必须低于 Cancel**（2026-10-04 起走 `MenuDraw.ShadeHit`，档 = `QSr`）。
        // ✅ **2026-10-11（A252）可见性收窄**：这行原是 2026-10-04（A47 接线批）**整行**放宽成 `public` 的；
        //   留 `public` 的那个有实测引用（脚本扫全工程 301 个 `.cs`、剔注释、剔本文件）：
        //   `QSr` 1 处（`Editor/MainMenuScene.cs` 的 `CheckShadeRule`/`CheckAbsorbRule` 档参）；
        //   `QSr1`/`QSr2`/`QSrText` **外部引用 = 0** ⇒ 回 `const`。
        //   ⚠️ 本类**没有嵌套类型、也没有子类**（`class X : SearchingMatchPopup` 全 0）⇒ 收窄安全。
        public const int QSr = 3130;        // ✅ 留 `public`：`Editor/MainMenuScene.cs` 引用（1 处）
        const int QSr1 = 3131;              // 3131 面板底
        const int QSr2 = 3132;              // 3132 面板上的第二层（齿轮 / 骷髅）
        const int QSrText = 3133;           // 3133 文字层
        /// <summary>窗内命中区那一档（`Cancel` 钮）。🔴 **2026-10-04（A47 接线批）：`QSrHitBackdrop`(3134) 已删** ——
        /// 它原来是「内容档 − 1」的写法，按规矩是错的：压暗层的命中区必须落在**压暗层自己那一档**
        /// （`QSr` = 3130），且严格低于本窗内容命中区最低档（本常量 = 3135）。现在那条路走
        /// `MenuDraw.ShadeHit`（档传 `QSr` / `QSrHit`）。判据 → `MenuDraw.ShadeHit` 与
        /// `资料/待办判据_阶段二与联机.md` §A25·补（一）。</summary>
        public const int QSrHit = 3135;

        // ---- 几何（原版逐节点，1920×1080 · 左上原点 · y 向下）----
        public const float ShadeL = -1327.30f, ShadeT = -746.18f, ShadeR = 3247.30f, ShadeB = 1826.18f;
        public const float WinL = 560f, WinT = 234.07f, WinR = 1360f, WinB = 685.93f;
        public const float MaskL = 570.40f, MaskT = 243.51f, MaskR = 1350.13f, MaskB = 676.13f;
        public const float SkullL = 668.33f, SkullT = 176.33f, SkullR = 1235.67f, SkullB = 743.67f;
        /// <summary>`Cog` 比 `Skull` 高 0.14px（原版两个节点各自摆过）—— 照抄，别对齐。</summary>
        public const float CogT = 176.19f, CogB = 743.81f;
        public const float MsgL = 610f, MsgT = 293.10f, MsgR = 1310f, MsgB = 441.30f;
        /// <summary>`Buttons`（VLG spacing 22.24 align=MiddleCenter）—— 只有一个子件，位置就落在它的中心。</summary>
        public const float BtnL = 720.83f, BtnT = 569.93f, BtnR = 1199.17f, BtnB = 644.93f;
        public const float BtnTxL = 733.52f, BtnTxT = 561.23f, BtnTxR = 1185.87f, BtnTxB = 652.43f;
        /// <summary>「人少」那句（`useFewPlayerMessage = 0` ⇒ **不画**，坐标留着备查）。</summary>
        public const float FewL = 593.05f, FewT = 460f, FewR = 1326.95f, FewB = 560f;

        public const string ArtPopup = "40k_popup";
        public const string ArtFill = "40k_popup_texture";
        public const string ArtSkull = "40K_icon_searching_skull";
        public const string ArtCog = "40K_icon_searching_cog";
        public const string ArtButton = "40K_button";
        /// <summary>`40k_popup_texture` 的平铺格（画布 px）= 128 ÷ `m_PixelsPerUnitMultiplier 2.0`。</summary>
        public const float FillTilePx = 64f;
        public static readonly Vector4 PopupBorder = new Vector4(169f, 160f, 169f, 160f);
        public const float PopupTexW = 359f, PopupTexH = 336f;
        /// <summary>九宫格两条边的贴合尺寸（贴图 489×107）。</summary>
        public const float ButtonTexW = 489f, ButtonTexH = 107f;

        // ---- 行为（原版序列化字段）----
        /// <summary>`timeBetweenSearchingLetters = 0.5`（每个字母之间的等待）。</summary>
        public const float LetterInterval = 0.5f;
        /// <summary>`timeToShowNoPlayersMessage = 15`（配合 `useFewPlayerMessage`，我们的 prefab 里是 0 ⇒ 不用）。</summary>
        public const float NoPlayersMessageDelay = 15f;
        /// <summary>**等多久没人就换 bot** —— 原版是
        /// `SearchOpponentManager.GetTimeToWaitForOpponent`：不能匹配真人时返回一个常量，
        /// 用 `工具/read_literal.py` 读出 `DAT_1834b3160` = **12.0**（能匹配真人那一支走远端配置，本地没有）。
        /// 轮询间隔 = `DAT_1834b2bb8` = **1.0 秒**。</summary>
        public const float WaitForOpponentSeconds = 12f;
        /// <summary>🆕 会话447（Disable Bots 消费链）：原版 `SearchOpponentManager._WaitForHumanOpponent_d__35.MoveNext`
        /// 等满且 `noBotsModeOn`（禁用转人机生效）时传给 `OnError` 的 I2 键
        /// (`LocalizationManager.GetTranslation("MainMenu/MatchMaking/noPlayers")`)；
        /// `MatchMakerManager.MatchMakingError(errorText)` 把它原样交给 `WindowsManager.ShowPopUp`。
        /// 文案**不在这里抄**：`Loc.T(本键)` 走官方 13 语言表（`Resources/official_loc_13lang.json`）——
        /// 英文 `Matchmaking Failed.\nYou can turn "Disable Bots" off on the settings to match against a bot.` · 官方中文 `匹配失败。`。</summary>
        public const string NoPlayersTerm = "MainMenu/MatchMaking/noPlayers";
        /// <summary>原版 `MatchMakerManager` 序列化字段 `SubmitButton` 的 `mTerm`（`Intro.unity` MonoBehaviour &amp;385 =
        /// `MainMenu/General/OK`；同一实例 `MatchFound`/`SearchingMatch`/`CancelButton` 是另几条）。`MatchMakingError` 的单钮就是它。</summary>
        public const string SubmitTerm = "MainMenu/General/OK";
        /// <summary>被逐字打出来的那句话 —— 🔴 **带三个点：`Searching...`**。
        ///
        /// <para>**判据（三条，逐条实读）**：
        /// ① 原版五份窗 prefab 的 `SearchingMatchWindowDemo` 都写着
        ///   `searchTextKey = {"mTerm": "Demo/DeckSelectionDemo/Searching"}` ——
        ///   `d:/2/新解包资源/assets_full/bundle_menus_assets_all/MonoBehaviour/`
        ///   的 `MonoBehaviour_-4104094843614359207` / `_-7876346491111824683` / `_2027333971220400048` /
        ///   `_3238362926157418300` / `_6077665188785245554`（5/5 同值）；
        /// ② 官方本地化表 `Unity/数据/游戏数据/官方本地化_en+zh-CN.json` 的
        ///   `Demo/DeckSelectionDemo/Searching` = **`["Searching...", "搜索中..."]`**（2026-10-18 `K07` 并入的那一份）；
        /// ③ 那颗 TMP（`MonoBehaviour_-6561808484806384939`）里的 `m_text = "Searching"` **是序列化占位值** ——
        ///   运行时由 `searchTextKey` 的本地化结果覆盖它 ⇒ **不是运行时文案**，⛔ 别拿它当判据。
        /// </para>
        ///
        /// <para>🔴 **少了那三个点 = 打字机会吃掉三个真字母**（2026-10-21 第五十九会话真机缺陷的根因）：
        /// 原版 `_TypeWriteEffect_d__14__MoveNext.c` 是 **`maxVisibleCharacters`** 的循环 ——
        /// 起手 **`cur = len-3`**、每 `timeBetweenSearchingLetters = 0.5s` 进一格、`cur > len` 绕回 `len-3`。
        /// ⇒ 只有 `len = 12`（`"Searching..."`）时起点 **9** 才正好是**完整的 "Searching"**，四档是
        /// `Searching` / `Searching.` / `Searching..` / `Searching...`（三点在原地循环）；
        /// 写成 9 个字母时起点 = **6** ⇒ 四档是 `Search` / `Searchi` / `Searchin` / `Searching`
        /// —— **词本身被一格一格吃掉**，真机上截到的那一帧就是 `Searchin`
        /// （截图 `_tmp_view/shots/2026-10-21_第五十九会话/21_battle_1.png`）。
        /// `TypedChars` 的公式与 4 档节奏**一个字没动**（原版公式对任何 `len` 都成立），改的只是这个常量。
        /// </para></summary>
        public const string SearchingText = "Searching...";

        // ---- 🆕 2026-10-03：`Cog` 的**自转**（原版那条 legacy `Animation` + clip `SearchingOpponentCog`）----
        //
        // 判据（**逐键照抄，不是近似**）：
        //   `d:/2/新解包资源/assets_full/bundle_menus_assets_all/AnimationClip/AnimationClip_-6716633893720174568.json`
        //   —— `m_EulerCurves[0].path = **"Cog"**` · `m_SampleRate 60` · `m_WrapMode 2(Loop)` ·
        //   **37 个键、Z 从 0 → 360°、总长 10.0166667s**（帧量化后 = 每档 +20°，补间 ≈25 帧 + 保持 ≈8 帧）。
        // ⚠️ 原来这里写着「没实现旋转（`ImageQuad` 没有『转自身』的口子）」—— **那句是错的**：
        //    `ImageQuad` 确实没有自转 API，但**宿主 Transform 有**（`CampaignTab.BuildLine` 早就在用
        //    `q.transform.localRotation`）⇒ 这一条一直是**能做的**，只是没做。
        static readonly float[] CogKeyT =
        {
            0f, 0.41666666f, 0.55f, 0.96666664f, 1.1166667f, 1.5333333f, 1.6666666f, 2.0833333f,
            2.2333333f, 2.65f, 2.7833333f, 3.2f, 3.3333333f, 3.75f, 3.9f, 4.3166666f, 4.45f, 4.8666667f,
            5f, 5.4333334f, 5.5666666f, 5.983333f, 6.1166666f, 6.5333333f, 6.6833334f, 7.1f, 7.233333f,
            7.65f, 7.7833333f, 8.2f, 8.35f, 8.766666f, 8.9f, 9.316666f, 9.466666f, 9.883333f, 10.016666f,
        };
        static readonly float[] CogKeyZ =
        {
            0f, 20f, 20f, 40f, 40f, 60f, 60f, 80f, 80f, 100f, 100f, 120f, 120f, 140f, 140f, 160f, 160f,
            180f, 180f, 200f, 200f, 220f, 220f, 240f, 240f, 260f, 260f, 280f, 280f, 300f, 300f, 320f,
            320f, 340f, 340f, 360f, 360f,
        };
        /// <summary>一圈的时长（`m_StopTime`；`m_WrapMode = 2` ⇒ 到点回绕）。</summary>
        public const float CogLoop = 10.016666f;

        float _cogTime;   /// <summary>Cog 自转的播放头（秒，0..CogLoop）。</summary>

        /// <summary>`Cog` 此刻该转到的角度（度）。**自检用** —— 它比的就是那条 clip 的键。
        /// 曲线是**逐段线性**的（原版是 60fps 采样的 legacy 曲线，`m_UseHighQualityCurve = 1` 但键之间仍是直线段）。</summary>
        public static float CogAngleAt(float t)
        {
            t = Mathf.Repeat(t, CogLoop);
            for (int i = CogKeyT.Length - 2; i >= 0; i--)
            {
                if (t < CogKeyT[i]) continue;
                float span = CogKeyT[i + 1] - CogKeyT[i];
                float f = span <= 0f ? 1f : Mathf.Clamp01((t - CogKeyT[i]) / span);
                return Mathf.Lerp(CogKeyZ[i], CogKeyZ[i + 1], f);
            }
            return CogKeyZ[0];
        }


        /// <summary>点取消 / 点背板时回调（宿主窗口用来把状态复位）。</summary>
        public System.Action OnCancel;
        /// <summary>**匹配等满了**（= 该去打 bot 了）。宿主窗口在这里接「开战」。
        /// ⚠️ 🆕 会话447：带策略的搜索（`BeginSearch(..., matchmakingPlayMode:)`，即原版 `FindMatch` 这一族）在
        /// **Disable Bots 拦下 bot 回落**时**不会**调它 —— 改调 <see cref="OnSearchNoPlayers"/>。</summary>
        public System.Action OnSearchDone;
        /// <summary>🆕 会话447：原版 `SearchOpponentManager` 等满 → `OnError(LocalizationManager.GetTranslation("MainMenu/MatchMaking/noPlayers"))`
        /// → `MatchMakerManager.MatchMakingError` 的等价回调（只给带策略的搜索用）。宿主在这里收掉搜索态 + 弹原版单钮提示，
        /// **不许**去 `StartBotBattle`。没接回调时 `Tick` 只出声、不转 bot（⛔ 不静默走 `OnSearchDone`）。</summary>
        public System.Action OnSearchNoPlayers;

        Transform _root, _skull, _cog;
        Label _msg;
        float _typed;

        /// <summary>这一份正在「等对手」（`BeginSearch` / `BeginNetWait` → `Cancel` / 等满 / `AbortSearch`）。
        /// 🔴 **只由 <see cref="SyncTicker"/> 读** —— 它是「要不要注册到常驻 ticker」的唯一判据。</summary>
        bool _waiting;
        /// <summary>这一次倒计时的**起点秒数**（`BeginSearch(seconds:)` 传进来的那个值；只给日志用 ——
        /// `SecondsLeft` 归零之后就看不出「本来等了几秒」了）。默认 = 原版 12 秒那一档。</summary>
        float _startSeconds = WaitForOpponentSeconds;
        /// <summary>🆕 会话447：这一次搜索是不是原版 `FindMatch → WaitForHumanOpponent → ChangeToBotBattle` 那一族
        /// （只有 `LiveOpsEventWindow.StartMatch` 传 `matchmakingPlayMode` ⇒ true）。false = 练习窗等「不读 noBotsModeOn」的既有流程。</summary>
        bool _policySearch;
        /// <summary>原版 `MatchData.playMode`：小冲突 = `Skirmish(13)`；排位/经典窗 = `Classic(0)`。只在 `_policySearch` 时有意义。</summary>
        PlayModes _policyPlayMode;

        public bool IsShowing { get { return _root != null && _root.gameObject.activeSelf; } }
        /// <summary>正在匹配中（自检用）。</summary>
        public bool Searching { get; private set; }
        /// <summary>这一份**还在等**（含联机等待那一档 —— 那一档 `Searching == false` 但仍在等）。
        /// 🔴 与 `Searching` 不是一回事：`Searching` 只管那 12 秒 bot 倒计时。自检 / ticker 用这个判「还在不在跑」。</summary>
        public bool IsWaiting { get { return _waiting; } }
        /// <summary>还剩几秒（自检用）。</summary>
        public float SecondsLeft { get; private set; }

        /// <summary>🔴 **宿主窗口自己每帧推进这一份**（`PracticeModePopup` 那种：它 `Update → TickSearch`）
        /// ⇒ **不注册**到常驻 <see cref="SearchOpponentManager"/>（否则一帧推两次，12 秒会变成 6 秒）。
        /// `false` = 交给常驻 ticker（排位 / 遭遇战那种：宿主可能被全屏窗的 `HideAllWindows()` 整棵藏起来，
        /// Unity 就不再给它派 `Update` —— 那正是 2026-10-22 真机「冻在 12 秒」的根因）。
        /// 由 <see cref="Attach"/> 的第三个实参定（默认 `true` = 老行为，不动练习窗）。</summary>
        public bool HostDrivesItself { get; private set; }
        /// <summary>🔴 **原版是 `maxVisibleCharacters` 的【循环】，不是「打一遍就停」**：
        /// `_TypeWriteEffect_d__14__MoveNext.c` —— 起手 `cur = len-3`，每 0.5s `cur++`，
        /// `cur > len` 就绕回 `len-3`，**无限循环**（4 档、周期 2.0s）。我们靠**改文字**等价复现
        /// （`Label` 没有 `maxVisibleCharacters` 接口）。</summary>
        public int TypedChars
        {
            get
            {
                int len = SearchingText.Length;
                int n = Mathf.Max(0, Mathf.FloorToInt(_typed / LetterInterval));
                return Mathf.Clamp(len - 3 + (n % 4), 0, len);
            }
        }

        /// <summary>在宿主窗口根下建一个（出厂关着 —— 照原版 `act=0`）。`nodeName` 用原版的节点名。</summary>
        /// <param name="hostDrivesItself">宿主窗口**自己每帧推进**它（`PracticeModePopup.Update → TickSearch`）⇒ 传 `true`
        /// （**默认值**，老调用点行为不变）—— 这一份**不注册**到常驻 ticker。
        /// 宿主可能被全屏窗藏起来（排位 / 遭遇战）⇒ 传 `false`，由常驻 `SearchOpponentManager` 推。
        /// 🔴 传错方向的后果：`true` 而宿主会被藏 ⇒ 12 秒冻住（2026-10-22 真机）；
        /// `false` 而宿主自己也推 ⇒ 一帧推两次、12 秒变 6 秒。下面那行日志把每一份的归属说出来（不静默）。</param>
        public static SearchingMatchPopup Attach(Transform hostRoot, string nodeName, bool hostDrivesItself = true)
        {
            var go = new GameObject(nodeName);
            go.transform.SetParent(hostRoot, false);
            var p = go.AddComponent<SearchingMatchPopup>();
            p.HostDrivesItself = hostDrivesItself;
            p.Build();
            go.SetActive(false);
            Debug.Log("[Searching] `" + nodeName + "` 的推进归属 = "
                    + (hostDrivesItself
                       ? "**宿主窗口自己**（`Update → TickSearch`；不注册常驻 ticker）"
                       : "**常驻 `SearchOpponentManager`**（窗只显示 —— 照原版：`SearchingOpponentWindow` 没有 `Update`）"));
            return p;
        }

        void Build()
        {
            _root = transform;
            _root.localPosition = MenuDraw.Local(_root, 0.50f, 0.50f, 1919.50f, 1079.50f);

            // 1) 整屏压暗（原版 `Menu Dark Background`，rect 比屏幕大是为了盖住任何画幅）+ 点它 = 取消搜索
            //    （原版这个 GO 上挂的就是 `BackgroundCloseButton`）
            MenuDraw.Rect(_root, CardArt.Solid(),
                          new PxRect(ShadeL, ShadeT, ShadeR, ShadeB), "Menu Dark Background", QSr,
                          new Color(0f, 0f, 0f, 0.7725490f));
            // 🔴 **2026-10-04（A47 接线批）订正档号 + 收口公共件**：`QSrHitBackdrop`(3134) 是
            //   「内容档 − 1」的写法；规矩是**压暗层的命中区落在压暗层自己那一档**（`QSr` = 3130），
            //   且严格低于本窗内容命中区最低档（`QSrHit` = 3135）⇒ 改走 `MenuDraw.ShadeHit`
            //   （判据 → 它的注释 · `资料/待办判据_阶段二与联机.md` §A25·补（一））。
            MenuDraw.ShadeHit(_root, new PxRect(0f, 0f, 1920f, 1080f), QSr, QSrHit, () => Cancel(), "BackdropHit");

            // 2) `Window` —— 🔴 **原版挂 `RectMask2D`**，而且 `Skull`/`Main Search message`/`Buttons`/「人少」那句
            //    全是**它的子件**（2026-09-24 找茬按 `m_Children` 真读出来的；原来挂在了弹窗根上）
            var win = MenuDraw.Node(_root, "Window", new PxRect(WinL, WinT, WinR, WinB));
            //    → `Generic Popup Background`（`40k_popup` 九宫格；**名字是原版的**，别让它落在默认的 `"Nine"`）
            MenuDraw.Nine(win, CardArt.MenuUi(ArtPopup), new PxRect(WinL, WinT, WinR, WinB),
                          PopupBorder, PopupTexW, PopupTexH, QSr, null, true, "Generic Popup Background");
            // 🆕 **2026-10-06（A94）：弹窗面板底图吸收点击**。判据 = 原版 prefab
            //   `Searching Oponent Popup > Window > Generic Popup Background` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读）—— 射线打到它自己、
            //   父链上没有点击处理器（取消搜索那颗挂在压暗层 `Menu Dark Background` 上）⇒ 原版**什么都不做**。
            //   ⚠️ 原版这一层还有 `RectMask2D`（`Skull` 超出上下边被裁）—— 命中那一面它等价于截到 `Window` 框内，
            //   本矩形本来就是 `Window` 框，同值。
            MenuDraw.Absorb(_root, "AbsorbHit", new PxRect(WinL, WinT, WinR, WinB), QSr, QSrHit);
            //       → `Mask`（原版 `showGraphic = 0`）→ `Background fill`（`40k_popup_texture` Tiled）
            var mask = MenuDraw.Node(win, "Mask", new PxRect(MaskL, MaskT, MaskR, MaskB));
            MenuDraw.Tiled(mask, CardArt.MenuUi(ArtFill), new PxRect(MaskL, MaskT, MaskR, MaskB),
                           FillTilePx, QSr1, "Background fill");

            // 3) `Skull` + `Cog`（都染 col(1,1,1,0.176) —— 原版就是这么淡）
            //    ⚠️ `Skull` 的 rect（567.34²）**上下各超出 `Window` 约 58px**，原版靠 `Window` 的 `RectMask2D` 裁掉。
            //    🔴 **2026-10-03：现在真裁得住了** —— `MenuDraw.Rect` 补了**纵向 uv 裁剪**（原来只裁 x），
            //       这里把 `Window` 的矩形当 `clip` 传下去即可（原来只能出声说「露着」）。
            var dim = new Color(1f, 1f, 1f, 0.176f);
            var winClip = new PxRect(WinL, WinT, WinR, WinB);        // = 原版 `Window` 上那个 `RectMask2D`
            _skull = MenuDraw.Node(win, "Skull", new PxRect(SkullL, SkullT, SkullR, SkullB));
            MenuDraw.Rect(_skull, CardArt.MenuUi(ArtSkull), new PxRect(SkullL, SkullT, SkullR, SkullB),
                          "Skull", QSr2, dim, true, winClip);
            _cog = MenuDraw.Node(_skull, "Cog", new PxRect(SkullL, CogT, SkullR, CogB));
            MenuDraw.Rect(_cog, CardArt.MenuUi(ArtCog), new PxRect(SkullL, CogT, SkullR, CogB),
                          "Cog", QSr2, dim, true, winClip);

            // 4) `Main Search message`（原版 hAlign = **Center**）—— 打字机的目标
            //    🆕 **2026-10-17（B27·A925）**：这一行**同时也是联机提示行**（见 `ShowHint` 上面那一节）
            //    ⇒ 参数补全成**原版那一颗 TMP 自己的**（`bundle_menus_assets_all/MonoBehaviour/
            //    MonoBehaviour_-6561808484806384939.json`，就是本窗 `searchingText` 指的那个 PathID）：
            //      `m_fontSize 50` · `m_enableAutoSizing 1` · `m_fontSizeMin 4` · `m_fontSizeMax 50`
            //      · `m_fontSizeBase 36` · `m_TextWrappingMode 1`（折行开）· `m_margin (0,0,0,0)`
            //      · `m_HorizontalAlignment 2`（Center）· `m_VerticalAlignment 512`（Middle）。
            //    ⇒ 折行宽 = 本框宽 **700**（`MsgR - MsgL` = 1310 − 610；margin 全 0 ⇒ 框宽就是折行宽）、
            //      自适应 **4~50**、base **36**。
            //    ⚠️ 原来只传了 `50f` ⇒ **既没折行、也没自适应**（`Searching...` 这十几个字符看不出来，
            //      可一旦往这一行放一句人话就会溢出框外）。
            //    ⚠️ 对原来那台打字机**行为不变**：`Searching...` 在 50px 下按拉丁字宽 ≈ 0.5em 估
            //      约 **300px** 宽（< 700），一行高 50（< 148）⇒ 自适应收敛到上限 = **还是 50px**
            //      （`SetAutoFitBox` 的搜索起点是 base、收敛结果是「装得下的最大号」，上限就是原来那个 50）。
            //      🔴 2026-10-21：这句话**是估计、不是读数**（本批不跑 Unity）—— 真读数由自检
            //      `Editor/MainMenuScene.cs` 那条「最长那档渲出来宽 ≤ 700px」当场量。
            _msg = MenuDraw.Text(win, new PxRect(MsgL, MsgT, MsgR, MsgB), "", Color.white,
                                 "Main Search message", 50f, QSrText,
                                 wrapPx: MsgR - MsgL, autoMinPx: 4f, autoMaxPx: 50f, autoBasePx: 36f, face: TmpFont.Face.LatinCardBody);

            // 5) `Buttons`（VLG）→ `Generic UI Button`（`40K_button` col(.369,.894,.587,1)）+ `Button Text` "Cancel"
            var btn = MenuDraw.Node(win, "Buttons", new PxRect(BtnL, BtnT, BtnR, BtnB));
            var gub = MenuDraw.Node(btn, "Generic UI Button", new PxRect(BtnL, BtnT, BtnR, BtnB));
            var bgQ = MenuDraw.Rect(gub, CardArt.MenuUi(ArtButton), new PxRect(BtnL, BtnT, BtnR, BtnB),
                          "Bg", QSr2, new Color(0.369f, 0.894f, 0.587f, 1f), true);
            // 原版 Button Text hAlign = **Center** ⇒ 不调 `Align*`（原来右对齐了）
            MenuDraw.Text(gub, new PxRect(BtnTxL, BtnTxT, BtnTxR, BtnTxB), "Cancel", Color.white,
                          "Button Text", 45f, QSrText, face: TmpFont.Face.LatinCardBody);
            // 🆕 A17：原版 `Searching Oponent Popup>Window>Buttons>Generic UI Button` 是 SpriteSwap（普查 §块 5 第 26 行）
            // 🆕 **2026-10-18（A1053）**：**命中区 = 可射线件的并集** —— 这颗钮的子树里底 `40K_button`（478.34×75）
            //   与 **`Button Text`（452.34×91.20，`RT=1`）两颗都吃射线**，文字**上下各凸 8.1**、左右内缩
            //   ⇒ 并集 = **478.34 × 91.20**（⛔ 不是按钮那 75 高）。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "Searching Oponent Popup"
            //   --depth 8 --substr "Generic UI Button"`（实读 `478.34 x 91.20`）；
            //   ⚠️ 我们画的那两颗（`BtnL..BtnB` / `BtnTxL..BtnTxB`）与它**逐位同矩形同偏移**
            //   ⇒ 并集 = 「按钮的 x 两边 + 文字的 y 两边」（文字比按钮窄 ⇒ 左右两边由按钮定）。
            MenuDraw.Hit(gub, "CancelHit", new PxRect(BtnL, BtnTxT, BtnR, BtnTxB), QSrHit, () => Cancel(),
                         bgQ, ArtButton);

            // 6) `Few players online message` —— **原版 `useFewPlayerMessage = 0` ⇒ 不画**（见文件头）
            Debug.Log("[Searching] `Few players online message` **没画** —— 原版 `useFewPlayerMessage` 两份 prefab 都是 **0**");
        }

        /// <summary>打开：照原版 `OnEnable` —— 文字清空（alpha 0 等价物）、从头开始打字。</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            _typed = 0f;
            // 🆕 2026-10-17（B27·A925）：**新的一次搜索 ⇒ 上一局那句提示作废**（否则台面上会挂着
            //   上一次掉线那句「对面掉线了…」——说错话）。⚠️ 只清**本窗**这一份；
            //   `NetMatchmaking` 那一份由它的 `Reset()` 清（`TryStart` 会调）。
            _hint = null;
            // 🆕 2026-10-03：`Cog` 的播放头也归零（原版 `OnEnable` → `Play()` ⇒ 那条 `Animation` 从头放）
            _cogTime = 0f;
            if (_cog != null) _cog.localRotation = Quaternion.Euler(0f, 0f, CogAngleAt(0f));
            // 原版**不清空文字**：起手把可见字数设成 `len-3`（我们是把文字截到那一截）
            if (_msg != null) _msg.SetText(SearchingText.Substring(0, Mathf.Max(0, SearchingText.Length - 3)));
            // 重新显示 ⇒ 这一份还在等的话，把注册补回来（`Hide()` 会摘掉；见 `SyncTicker`）
            SyncTicker();
            Debug.Log("[Searching] 开始搜索对手（`maxVisibleCharacters` 循环 · 每 " + LetterInterval + "s 进一格；"
                      + "原版 `OnEnable` → `_TypeWriteEffect`）");
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            // 藏起来 ⇒ 不再推它（原版没有「藏着的窗还在跑协程」这回事；`Show()` 会把注册补回来）。
            // ⚠️ 这里**不看 `_waiting`** —— `Hide` 就是「现在别推」，与「还在不在等」是两件事。
            if (!HostDrivesItself) SearchOpponentManager.End(this);
        }

        /// <summary>点 `Cancel` / 点背板 —— 原版取消钮只转调 `ChallengeManager.CancelSearch`（见本类尾 `CancelSearch`）。</summary>
        public void Cancel()
        {
            CancelSearch();                    // 原版那三句（Log → 找 `SearchOpponentManager` → `CancelBattleSearch` + `duelState`=0）
            // ⛔ 原版没有这一跳：`OnCancel` 是**我们宿主**的回调口（收窗 / 记账），不是原版 `CancelSearch` 的一部分
            if (OnCancel != null) OnCancel();
        }

        /// <summary>**停掉这一次搜索**：清 `Searching` / `SecondsLeft` + 收起 + 从常驻 ticker 注销，
        /// **不**回调 `OnCancel`。
        /// 🔴 **为什么要有它**：宿主在「取消」那条链上收尾时**不能**调 `Cancel()` ——
        /// 那会经 `OnCancel` 回调回宿主、宿主再转回来（`LiveOpsEventWindow.CancelSearch` → `AbortSearch`）
        /// ⇒ 绕成一圈。`Cancel()` 本身就是「`AbortSearch()` + 回调」。
        /// 🔴 不清状态 = 常驻 ticker 会接着推 ⇒ **12 秒后「取消之后又开一局」**（原来靠「关全屏窗必重建宿主」
        /// 侥幸没露，那是脆的）。</summary>
        public void AbortSearch()
        {
            _waiting = false;
            Searching = false;
            _policySearch = false;
            SecondsLeft = 0f;
            Hide();                       // 内含 `SearchOpponentManager.End`
        }

        /// <summary>把「要不要由常驻 ticker 推」与当前状态对齐 —— **单一驱动**的唯一一处判据。
        /// 生产调用点：`BeginSearch` / `BeginNetWait` / `Show`。⛔ 别在别处再注册一次（两份注册 = 一帧推两次）。</summary>
        void SyncTicker()
        {
            if (HostDrivesItself) return;     // 宿主自己 `Update → TickSearch` 推（练习窗）⇒ 绝不注册
            if (_waiting) SearchOpponentManager.Begin(this);
            else SearchOpponentManager.End(this);
        }

        /// <summary>**开始匹配** —— 照原版 `MatchMakerManager.StartMatch`：显示这扇窗、起打字机、等 12 秒。
        /// 🔴 **等待秒数与轮询间隔都是原版值**（见 `WaitForOpponentSeconds` 的注释）——
        ///    「等不到真人就打 bot」正是原版**离线时**自己的走法，不是我们编的。
        /// <para>🆕 **会话447（Disable Bots 消费链）**：多一个可选的 `matchmakingPlayMode`（原版 `MatchData.playMode`）。
        /// 传了它 = 这次走的是原版 `FindMatch → SearchOpponentManager.WaitForHumanOpponent` 那一族（`LiveOpsEventWindow`：
        /// 小冲突 `Skirmish(13)` / 排位 `Classic(0)`）⇒ 起手照 `SearchFallbackPolicy` 判 `noBotsModeOn`：被拦时把等待改成
        /// 原版的 **100000 秒**（`WaitForHumanOpponent.MoveNext` 的 `real2 = 1e+05f`），到点不转 bot 而走 `OnSearchNoPlayers`。
        /// ⛔ 不传（练习窗 `BeginSearch()` / `BeginSearch(seconds:1f)`）= 原来的流程一字不动 —— 原版 `PracticeModePopup`
        /// 的 `StartMatch(PlayModes.OfflinePractice, …)` 是直连 bot，根本不读 `noBotsModeOn`。</para></summary>
        /// <param name="show">要不要把这扇弹窗**显示出来**。排位那条路走的是
        /// **全屏** `SearchingOpponentWindow`（本地入口是我们定的）⇒ 那边传 `false`：
        /// 倒计时还是这一份（**别写两遍**），只是画面由全屏那扇负责。</param>
        /// <param name="seconds">复刻原本的等待秒数（小冲突/排位 = 12；练习带指定对手 = 1）。策略只在「被 Disable Bots 拦下」时覆盖它。</param>
        /// <param name="matchmakingPlayMode">原版 `MatchData.playMode`；`null` = 不套 `SearchFallbackPolicy`（练习窗）。</param>
        public void BeginSearch(bool show = true, float seconds = WaitForOpponentSeconds, PlayModes? matchmakingPlayMode = null)
        {
            if (show) Show();
            Searching = true;
            float want = seconds > 0f ? seconds : WaitForOpponentSeconds;
            _policySearch = matchmakingPlayMode.HasValue;
            _policyPlayMode = matchmakingPlayMode ?? PlayModes.Classic;
            bool blocked = false;
            if (_policySearch)
            {
                // 🆕 原版 `_WaitForHumanOpponent_d__35.MoveNext` 起手那一段：被拦 ⇒ 100000 秒；否则保持原等待（复刻 = 12）。
                blocked = SearchFallbackPolicy.RuntimeIsBotFallbackBlocked(_policyPlayMode);
                if (blocked)
                {
                    want = SearchFallbackPolicy.NoBotsWaitSeconds;
                    Debug.Log("[Searching] Disable Bots 开 ⇒ 原版 `WaitForHumanOpponent` 走 `noBotsModeOn` 支："
                              + "`CanMatchWithHumans`(" + _policyPlayMode + ") = true ⇒ 等待 " + want + "s（原版 100000f），"
                              + "到点不转 bot 而走 `OnError(MainMenu/MatchMaking/noPlayers)`（`ChangeToBotBattle` 会打 NO BOTS MODE ON 并 return）");
                }
                else if (SettingsWindow.GeneralFlags.DisableBots)
                {
                    Debug.Log("[Searching] Disable Bots 开，但原版 `CanMatchWithHumans`(" + _policyPlayMode + ") = false"
                              + "（Classic 且 `GameModes.IsHuman` = false）⇒ 仍等 " + want + "s 后转 bot"
                              + "（原版 `ChangeToBotBattle` / `WaitForHumanOpponent` 的 Classic 非人支仍放行 bot）");
                }
            }
            SecondsLeft = want;
            _startSeconds = SecondsLeft;
            _waiting = true;
            // 🔴 **注册**（= 原版 `StartCoroutine(WaitForHumanOpponent)`）。⚠️ `show == false`（排位那条：
            //    画面由全屏窗负责）也**必须**注册 —— 否则这一份没有 `Update` 可依，12 秒一条都不推。
            SyncTicker();
            if (blocked)
                Debug.Log("[Searching] 匹配开始：最多等 " + SecondsLeft + "s（原版 `GetTimeToWaitForOpponent` / `WaitForHumanOpponent`："
                          + "`noBotsModeOn` 且 `CanMatchWithHumans` ⇒ 100000f；到点 OnError(noPlayers)）；轮询间隔原版 1s；推进方 = "
                          + (HostDrivesItself ? "宿主窗口自己 (`Update`)" : "常驻 `SearchOpponentManager`"));
            else
                Debug.Log("[Searching] 匹配开始：最多等 " + SecondsLeft + "s（原版 `GetTimeToWaitForOpponent` 的"
                          + "「不能匹配真人」分支 = 12；⚠️ `1` 那一档 = 原版 `MatchMakerManager.StartMatch` 带 `enemyDeck` 时"
                          + "的 `StartBattleWithDelay(waitLoadTime = 1)`，见联机账 79）；轮询间隔原版 1s；推进方 = "
                          + (HostDrivesItself ? "宿主窗口自己 (`Update`)" : "常驻 `SearchOpponentManager`"));
        }

        /// <summary>🆕 **2026-10-03：联机等待态** —— 只显示这扇窗（含打字机），**不跑那 12 秒 bot 倒计时**
        /// （等的是**真人**，等到为止；「等不到就换 bot」那一支只给单机）。
        /// 判据 → `项目任务.md` §三 第 29 条 **A2**（原来 P2P 那条路上三扇模式窗**屏幕上什么都没有**）。
        /// ⚠️ 原版匹配真人时走的是**远端配置**的等待时长，本地没有那个值 ⇒ **「一直等」是我们的落地**。</summary>
        public void BeginNetWait(bool show = true)
        {
            if (show) Show();
            Searching = false;                    // ⚠️ false ⇒ `Tick` 那一支不跑倒计时
            SecondsLeft = 0f;
            _waiting = true;                      // 但**仍在等** ⇒ 常驻 ticker 照推（打字机 / Cog 要动）
            SyncTicker();
            Debug.Log("[Searching] **联机等待对手**：不跑 12 秒 bot 链（那一支只给单机）—— 一直等到对面也点 `Battle!`"
                      + "（推进方 = " + (HostDrivesItself ? "宿主窗口自己 (`Update`)" : "常驻 `SearchOpponentManager`") + "）");
        }

        /// <summary>打字机 + 匹配倒计时。**`dt` 由调用方给**（批处理下没有帧循环 ⇒ 自检可以一次推进）。
        /// 🔴 **2026-09-24 订正**：原来这里写「转盘速度**没读**」——**是错的**，数据就在本地包里：
        /// `Skull` 上挂着一个 legacy `Animation`（`m_PlayAutomatically = 1`）+ clip
        /// **`SearchingOpponentCog`**（`AnimationClip_-6716633893720174568.json` · `m_Legacy=true` · `m_SampleRate=60`）——
        /// euler **Z 每档 +20°、共 37 个键、0 → 10.01667 秒走满 360°**、循环。
        /// ⚠️ 我们**没实现旋转**（`ImageQuad` 没有「转自身」的口子，得另做一个；**这一条是缺口，不是"查不到"**）。
        /// 🔴 **2026-10-17 就地订正（铁律 5 · `U4` 现核）：上一句【已过期】** —— 旋转**已经实现了**
        /// （`Tick` 里 `_cog.localRotation` 按 clip 的 37 个键推；见紧跟着的实现与 `U4` §二 D「打字机…」那一行）。
        /// 错因 = 只保留了「没实现」那一版记录、实现落地后没回来改这一行。⛔ 别再按它去补一个旋转。</summary>
        public void Tick(float dt)
        {
            // 🔴 **2026-10-22（W64）：看不见就不做「画面」那两件**（`Cog` 自转 / 打字机）——
            //    排位那条路这一份**从头到尾没 `Show()` 过**（画面由全屏 `SearchingOpponentWindow` 负责），
            //    而 TMP 在**从未激活**的对象上 `ForceMeshUpdate` 量出来的尺寸不可信（本工程踩过：
            //    `textBounds` 垃圾，见 `Label.ForceRelayout` / `TryApplyPendingWrap` 那一族的注释）。
            //    那 24 次/12 秒的「算完就丢」没意义，还可能把这一份的版面写成垃圾。
            //    ⚠️ **倒计时不受这条闸影响**（它在下面、与可见性无关）—— 它才是这条链的命脉。
            //    ⚠️ `Show()` 会把 `_typed` / `_cogTime` 归零 ⇒ 藏起来这段时间「没往前走」不会在重新显示时跳格。
            bool visible = gameObject.activeInHierarchy;
            if (visible)
            {
                // 🆕 2026-10-03：**`Cog` 自转**（原版 `Skull` 上那条 legacy `Animation` + clip `SearchingOpponentCog`
                //   —— `m_PlayAutomatically = 1`、循环）。⚠️ 它**独立于打字机与倒计时**（那两条各有各的 `if`）。
                _cogTime += dt;
                if (_cog != null) _cog.localRotation = Quaternion.Euler(0f, 0f, CogAngleAt(_cogTime));

                if (_msg != null && _hint == null)
                {
                    int before = TypedChars;
                    _typed += dt;                   // ⚠️ 不封顶：原版是**无限循环**，不是打完就停
                    int now = TypedChars;
                    if (now != before) _msg.SetText(SearchingText.Substring(0, now));
                }
            }
            // 🆕 2026-10-17（B27·A925）：**提示还在那行字上 ⇒ 打字机歇着**
            //   （不然每 0.5 秒就把玩家正要读的那句话顶回「Sear…」—— 见 `ShowHint` 那一节）。
            //   ⚠️ 连着 `_typed` 一起停（播放头**冻在**提示出现那一刻），收回提示之后**从原处接着打** ——
            //   不是「提示期间偷偷往前跑、收回来时跳一格」。
            //   ⚠️ `Cog` 自转**不受这条闸影响**（它在上面，与打字机/倒计时各走各的 `if`）。
            if (!Searching) return;
            SecondsLeft -= dt;
            if (SecondsLeft > 0f) return;
            // 🔴 先清 `_waiting` 再 `Hide()`：`Hide()` 里的注销是**无条件**的，而这一支之后
            //    `OnSearchDone` 会重入宿主（排位 ⇒ `OnSearchFinished` 关全屏窗 ⇒ `ShowPreviousWindow` ⇒ 重建宿主窗），
            //    重建时旧的本份被销毁 ⇒ `OnDestroy` 里那句 `End` 撞上「已经不是它」不会误伤新的那一份。
            _waiting = false;
            Searching = false;
            SecondsLeft = 0f;
            // 🆕 会话447（Disable Bots 消费链）：带策略的搜索（原版 FindMatch 一族）到点那一刻**实时再判一次**
            //   —— 照原版 `_WaitForHumanOpponent_d__35.MoveNext` 末段：`noBotsModeOn` 且 `CanMatchWithHumans` 为真 ⇒
            //   `OnError(MainMenu/MatchMaking/noPlayers)`，**不调** `ChangeToBotBattle` / `FinishedLeavingBattleSearchRoom`；
            //   其余组合（含 Classic 且 `!IsHuman`、或开关已关）⇒ 照旧 `ChangeToBotBattle → StartBotBattle`。
            bool policy = _policySearch;
            PlayModes policyMode = _policyPlayMode;
            _policySearch = false;
            if (policy && SearchFallbackPolicy.RuntimeActionWhenWaitExpires(policyMode) == SearchFallbackPolicy.WaitExpiryAction.NoPlayersError)
            {
                var onNoPlayers = OnSearchNoPlayers;
                Debug.Log("[Searching] 等满了 " + _startSeconds + "s，没等到真人；Disable Bots 开且 `CanMatchWithHumans`(" + policyMode + ") = true ⇒ **不转 bot**"
                          + "（原版 `_WaitForHumanOpponent_d__35.MoveNext`: \"Finished waiting for human opponent\" → "
                          + "\"Couldn't find a human opponent and no bots mode is on\" → `OnError(MainMenu/MatchMaking/noPlayers)`"
                          + " → `MatchMakerManager.MatchMakingError` 单钮弹窗；`ChangeToBotBattle` 那条\"Trying to change to bot battle but NO BOTS MODE ON\"不会被执行）");
                Hide();
                if (onNoPlayers != null) onNoPlayers();
                else Debug.LogWarning("[Searching] 没等到真人且 Disable Bots 拦下 bot 回落，但宿主**没有接 `OnSearchNoPlayers`** ⇒ 停在已收起的结束态，⛔ 不转 bot（不是静默去开 bot 局）");
                return;
            }
            Debug.Log("[Searching] 等满了 " + _startSeconds + "s，没等到真人 ⇒ 转 bot 对局"
                      + "（原版 `_WaitForHumanOpponent → ChangeToBotBattle → StartBotBattle`）");
            Hide();
            if (OnSearchDone != null) OnSearchDone();
        }

        /// <summary>当前打出来的那截字（自检用）。</summary>
        public string TypedText { get { return SearchingText.Substring(0, TypedChars); } }

        // ==================================================================
        //  🆕 2026-10-17（B27·A925）：**联机「提示行」在这一扇窗上的消费方**
        //
        //  账 `A925`：`NetMatchmaking.LastHint` / `OnHint` 是**留好的口**（B23·A902 加的），
        //  但**一个消费方都没有** ⇒ 大厅阶段那几句人话（对面掉线 / 离开 / 回来）只活在日志与自检里，
        //  玩家看得到的**只有弹窗**（`NetRuntime.Notice`）+ 设置窗联机页那行 `StatusText`。
        //
        //  🔴 **原版判据（2026-10-17 现读，逐条；这就是「那行字」的答案）**：
        //   · 本窗 = 原版 `SearchingMatchWindowDemo`，全量反编译里它**只有两个** TMP 文本节点
        //     （字段表 `d:/2/tools/il2cpp_out/dump.cs:108646-108695`：`searchingText`(0x90) /
        //      `notEnoughPlayersText`(0xA0)）：
        //       ① **`Main Search message`** = `searchingText`：prefab 里 `m_text = "Searching"` **是占位值**，
        //          **运行时文案 = `searchTextKey`（`Demo/DeckSelectionDemo/Searching`）的本地化值
        //          `Searching...`**（三个点！判据见 `SearchingText` 的 doc）。
        //          🔴 **2026-10-21 就地订正（铁律 5）**：本行原写「本地无词条表 ⇒ 用英文原文，同 B13 先例」
        //          —— **两个错**：① 少记了那三个点（真机缺陷的根因）；②「本地无词条表」**已过期**：
        //          官方本地化表已于 **2026-10-18（`K07`）** 并入 `Unity/数据/游戏数据/官方本地化_en+zh-CN.json`
        //          （10,854 条），本键在其中 = `["Searching...", "搜索中..."]`。本窗仍用英文原文
        //          （同窗其余文案 `Cancel` 等也都是英文硬编码）；**要不要改走 `Loc` 是另一条账**，见本文件的报告。
        //          由 `SearchingMatchWindowDemo._TypeWriteEffect_d__14__MoveNext.c` **无限循环**打字
        //          （起手 `len-3`，每 `timeBetweenSearchingLetters = 0.5s` 进一格，`cur > len` 绕回）
        //          —— **原版从头到尾不改这行字**。
        //       ② **`Few players online message`** = `notEnoughPlayersText`：由
        //          `_ShowPlayersMessage_d__15__MoveNext.c` 等 `timeToShowNoPlayersMessage`（= **15**）秒
        //          后 `SetActive(true)` + `DOFade` 淡入 —— 但它**被 `useFewPlayerMessage` 挡着**：
        //          本地 5 份实例（`d:/2/新解包资源/assets_full/bundle_menus_assets_all/MonoBehaviour/`
        //          的 `MonoBehaviour_-7876346491111824683` /
        //          `MonoBehaviour_-4104094843614359207` / `MonoBehaviour_2027333971220400048` /
        //          `MonoBehaviour_3238362926157418300` / `MonoBehaviour_6077665188785245554`）
        //          **5/5 都是 `useFewPlayerMessage = 0`** ⇒ **原版一次也没显示过那行字**。
        //   · ⇒ **原版没有「一条会变的搜索状态行」**。它报这类事（匹配出错 / 连接断）用的是**弹窗**：
        //     `Everguild.MatchMakerManager__MatchMakingError.c` → `WindowsManager.ShowPopUp(文案, …, 按钮)`
        //     （键走 `I2_Loc_LocalizedString`，本地无词条表），按钮回调
        //     `MatchMakerManager__OnMatchMakingErrorScreenCloseButtonPress.c` = `HidePopUp` + `ShowLoading`；
        //     搜索阶段连接断那一条更早查过（B23 报告 §①：`SearchOpponentManager.CancelSearchForDisconnect`
        //     = 弹窗 + 撤搜索）—— **那一条我们早就有**（`NetRuntime.Notice`）。
        //
        //  ⇒ 🔴 **接在 `Main Search message` 上 —— 这是【我们的口径】、不是复刻**（铁律 3，如实标）：
        //     · **why this line**：搜索一旦被撤（对面掉线/离开），这行还在打「Searching」就是**说假话**
        //       （红线：不许静默 / 不许说错话）⇒ 这行字正是该改口的那一行；
        //     · **why not `Few players online message`**：那一个原版 5/5 都关着，点亮它 = 把原版**关着**
        //       的功能打开（而且它说的是「人少」，语义也对不上「对面掉线了」）。
        //  ⚠️ 那一行字的**几何 / 字体参数全部照原版 prefab 读**（`Build()` 里那颗 TMP：
        //     `MonoBehaviour_-6561808484806384939.json`），**没有一个是猜的**。
        //  ⛔ **排位那条路（全屏 `Shell/SearchingOpponentWindow.cs`）没接** —— 那扇窗只有 `Title`
        //     （437.76×50 · **无 auto**）、两个 `Player Name` 与一颗 `Cancel Match`，
        //     **没有任何一行放得下一句状态话**（`阶段二_多人界面_原版规格.md` §6 的逐节点表）
        //     ⇒ 如实留在报告里，**不硬塞一行假的进去**。
        // ==================================================================

        /// <summary>此刻那行字显示的是不是「提示」（`null` = 走原版那台打字机）。自检读它。</summary>
        public string HintText { get { return _hint; } }
        string _hint;

        // ==================================================================
        //  🔴 **2026-10-19（`A1083`）：这一行的字数预算重算 —— 按【字形宽度】算，不再按【字符数】一刀切**
        //
        //  **改前**：`text.Length > 40`。那 40 是这么算出来的（原注释）：「框 700×148（原版
        //    `Main Search message` 的 rect）· 自适应 4~50 ⇒ **50px 时一行约 14 字 × 约 3 行 ≈ 41 字**，
        //    留余量取 40」。⚠️ 那个「14 字」= 700 ÷ 50 ⇒ 它量的是**中文（全宽）**的进位数
        //    ⇒ **这条账只对中文档成立**（原注释末尾那句「拉丁字更窄 ⇒ 实际更多」当时没落成数）。
        //
        //  🔴 **为什么今天必须把它算准**：第六会话 `P6d` 把走线文案改成「**收侧先钳、再取词**」之后，
        //    走到这一行的整句**变成了我们自己的文案**（`Core/Loc.cs` 的 EN 列），而 EN 列比 ZH 列长得多
        //    ⇒ 英文档下**每一条**都 `LogWarning`。一个「只会喊、且喊得不准」的告警 = 谁都开始忽略它
        //    （与「静默」是同一个病的两面）。
        //
        //  **重算 = 与那 40 用【同一套算法】，只把「中文字宽」换成「拉丁字宽」**（⛔ 没有另立一套）：
        //    · 中文字宽 = **1 em**（全宽）⇒ 50px 时 700 ÷ 50 = **14 字/行** × 3 行 = 42 ⇒ 取 **40**（留约 5%）；
        //    · 拉丁字宽 ≈ **0.5 em**（`Label` 用的是 `NotoSerifCJK-Regular SDF`；⚠️ `m_fontSize` **就是 em**，
        //      ⛔ 别按 0.72 折 —— 那是本工程踩过的坑）⇒ 50px 时 700 ÷ 25 = **28 字/行** × 3 行 = **84**
        //      ⇒ 按同一比例（42 → 40，约 5%）留余量 ⇒ **80**。
        //    ⇒ 预算统一成「**半宽字位**」：中文/日文/全角标点一个字 = **2 位**，拉丁/数字/半角标点 = **1 位**，
        //      上限 **80 位**。**中文档的上界与改前等价**（40 个全宽字 = 80 位）；含半角字符的串
        //      （空格 / `Battle!` / 反引号 / `—`）会**略微宽松** —— 但方向是单向的：
        //      `位 ≤ 2 × 字符数` ⇒ **「新判据会喊」必然推出「旧判据也会喊」** ⇒ **中文档一条新告警都不会多**，
        //      只有 41~42 字那种**擦边**的串可能从「喊」变成「不喊」（= 少喊一句，是**选定的方向**）。
        //      ⇒ `Editor/NetSelfTest.cs` 那条按 `HintLineMaxChars`（= 40）断中文档的检查**一字不用改**。
        //    ⛔ **为什么不「按当前语档」分支**（`Loc.Current == Chinese ? 40 : 80`）：词条表**只有中、英两列**
        //      （其余 10 档一律**回退英文**，见 `Loc` 文件头）⇒ 「是不是中文档」分不出字形宽度；
        //      而且一句话里可以**中英混排**（`{0}` 里塞的就是对端转述的那一段）⇒ **只有看字本身才准**。
        //      顺带也是躲开「别按语档写死」那条纪律。
        //    ⛔ **为什么选「改预算」而不是「改截断」**：这一行的整句本来就是「告诉玩家刚才发生了什么」，
        //      截了 = **把该玩家看的话吃掉**；而「超限」只是个**诊断阈值** ⇒ 正确的修法是**把阈值算准 + 照旧出声**。
        //
        //  🔴 **英文档下最长那条：改前实测 140 字**（2026-10-19 `A1083` 逐条算过；`SetHint` 是私有的 ⇒ 全仓
        //    **唯一**写口就是 `NetMatchmaking` 那三处，下面这张表就是全部能走到本行的句子）：
        //    ⚠️ **2026-10-11 就地订正（`A1315`，铁律 5）**：下面这张表原来的「EN 字符数」那一栏是
        //      `A1085`（同日改的 `Core/Loc.cs`）**之前**的读数 —— 那 5 条 EN 列压短之后**每一个数都变小了**，
        //      而且紧跟的那句「**改完英文档仍然超 / 一条都不止 80 位**」**也不再成立**。
        //      下表现在给的是**改后**的数；「中文档字符数」那一栏**原样没动**（`A1085` 一个 ZH 列都没碰）。
        //      | 路径（`NetMatchmaking`）                          | EN 改前 | EN 改后 | 中文档字符数 |
        //      | `_started` 时掉线 `DeferToBattle{PeerLostFrag}`    |   106   | **65** ✅ |    29       |
        //      | `_started` 时离开 `DeferToBattle{PeerLeftFrag+body}`| **140 ← 改前最长** | **59**（`body`=0）· **79**（`body`=20） | 42 ~ 70 |
        //      | 未开局掉线 `PeerLostHint{tail}`                    | 110 ~ 124 | **70**（`MatchRevoked`）· **76**（`NotMatchingThisGame`）✅ | 36 ~ **40** |
        //      | 未开局离开 `PeerLeftHint{body, tail}`              |   105   | **41**（`body`=0）✅ | 35 ~ 63     |
        //      | `Reset` 后对面回来 `LobbyRestored`                 |    91   | **77** ✅ |    39       |
        //      （`body` = 对端转述那一段，收侧先 `NetSession.ClampPeerText` **钳到 40** 再取词 ⇒ 上界 40；
        //        `tail` = `Lobby/MatchRevoked`（EN 35→**19** / ZH 10 字）或
        //        `Lobby/NotMatchingThisGame`（EN 49→**25** / ZH 14 字）—— 这两个尾巴也吃过 `A1085`。）
        //  ⇒ ✅ **改完「英文档那几条」只剩两格会超** —— 就是**夹着对端原样文本 `body` 的那两条**：
        //    `body` 真报满 40 个 ASCII 时 `DeferToBattle{PeerLeftFrag+body}` = **99** ·
        //    `PeerLeftHint{body, tail}` = **81**（阈值 **80**）—— **这是如实结论、不是没改完**：
        //    阈值算准之后这条告警的含义才明确 =「**这一行在满字号（50px）下装不下它**」，
        //    而不是原来那个「拿中文算法去量英文文本」的假告警。**照旧出声 + 照旧照画**（⛔ 不截断、⛔ 不静默）。
        //    🔴 **而那一格跟语档无关**：`body` 满 40 个**汉字**时中文档同样超（`DeferToBattle{…+body}` = **136 位** ·
        //    `PeerLeftHint{body, tail}` = **122 位**）⇒ 要真收口只能改 `NetProtocol.MaxPeerTextChars` 或改框，
        //    **两样都不在这扇窗的白名单里**（判据全文 = `Core/Loc.cs` 里 `A1085` 那一块的账）。
        //    ✅ **2026-10-17（`A1317` 已裁）：两条都不改，就这样收口** ——
        //      ① **协议钳不动**：线上发的是 `NetWireText.Pack(键,参数)`，键本身 **32 字符**、带参数常到 40；
        //         压到 80 位以内（≈10 个汉字）会把键截断 ⇒ `Unpack` 认不出、把键名原样印给玩家（静默错）。
        //      ② **本行不截断**：超 80 位只是**诊断阈值**，字会自动缩小、3 行框里照画；
        //         截了 = 把玩家该看的那句话吃掉（本条门口那条口径）。
        //      ⇒ 这两条夹 `body` 的路径**照旧可能 `LogWarning`**，那是**如实结论**，不是没做完。
        //      📄 裁定与两侧理由 → `Net/NetProtocol.cs` 的 `MaxPeerTextChars` 注释。
        //    ⚠️ **没查清的一条**（不许跑 Unity ⇒ 量不到，如实记着）：改后最长的**静态句** 77 位
        //    （`LobbyRestored`）在这个 700×148 里究竟被压到多少 px、那个字号还看不看得清
        //    —— **没有渲染就没有读数**。
        // ==================================================================

        /// <summary>那一行字**放得下多少【半宽字位】**：中文 / 日文 / 全角标点一个字 = **2 位**，
        /// 拉丁 / 数字 / 半角标点 = **1 位**。**80 位** ≈ 中文 **40 字** ≈ 英文 **80 字**。
        /// 推导（与改前那 40 同一套算法、只换字宽）与「改后 EN 最长静态句 77 位（夹 `body` 的两条上界 99 / 81）」
        /// 见上面那一节。</summary>
        public const int HintLineMaxWidth = HintLineMaxChars * 2;

        /// <summary>那一行字**放得下多少【汉字】**（= `HintLineMaxWidth ÷ 2`，**中文档**的上限）。
        /// 🔴 **名字与取值都保留**（`Editor/NetSelfTest.cs` 拿它当中文档的上限读；`SearchingOpponentWindow`
        /// 原来也读它）—— ⛔ 别改成别的语义。**判断「这一行会不会被压小」请用
        /// `HintLineWidth(text) > HintLineMaxWidth`**，⛔ 别再用 `text.Length > 40`（那只对中文档成立）。</summary>
        public const int HintLineMaxChars = 40;

        /// <summary>这句话在那一行上占**多少个半宽字位**（判据 / 推导见上面那一节）。
        /// **纯函数**（⛔ 不读 `Loc.Current` —— 看字本身，中英混排才算得对）。
        /// ⚠️ 「歧义宽度」的标点（`—` `–` `…` `·`、弯引号…）**按半宽（1 位）算** —— 这是**故意的**：
        ///    它们在中文字体里其实按全宽画，算 1 位会让阈值**略微宽松**（宁可少喊一句，
        ///    也不把中文档那条「40 字」的账推翻）。
        /// 🔴 代理对（`surrogate pair`，emoji 之类）**按一个全宽字算**，⛔ 别把低位当半宽再数一遍。</summary>
        public static int HintLineWidth(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int w = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    w += 2; i++;
                }
                else w += WideGlyph(c) ? 2 : 1;
            }
            return w;
        }

        /// <summary>这个字符是不是**全宽**字形（东亚宽 / 全角区）—— `HintLineWidth` 用。
        /// 范围照 `Unicode East Asian Width = W/F` 那几段抄（含谚文、假名、汉字、全角 ASCII）。</summary>
        static bool WideGlyph(char c)
        {
            return (c >= 'ᄀ' && c <= 'ᅟ')     // 谚文字母
                || (c >= '⺀' && c <= '〾')     // 部首扩展 ~ 中日韩符号（含全角逗号句号）
                || (c >= 'ぁ' && c <= '㏿')     // 假名 ~ 中日韩兼容（含全角方括号式符号）
                || (c >= '㐀' && c <= '䶿')     // 扩展 A
                || (c >= '一' && c <= '鿿')     // 基本汉字
                || (c >= 'ꀀ' && c <= '꓏')     // 彝文
                || (c >= '가' && c <= '힣')     // 谚文音节
                || (c >= '豈' && c <= '﫿')     // 兼容汉字
                || (c >= '︰' && c <= '﹏')     // 中日韩兼容形式
                || (c >= '＀' && c <= '｠')     // 全角 ASCII
                || (c >= '￠' && c <= '￦');    // 全角符号
        }

        /// <summary>联机层要对玩家说一句（大厅阶段的掉线 / 离开 / 回来）⇒ **在那行字上说**，并**顶掉打字机**
        /// （理由与判据全文见本节头部那一段）。传空的 = 收回提示。
        /// 🔴 **只由 `NetMatchmaking.OnHint` 推**（`OnEnable` 订、`OnDisable` 摘）—— ⛔ 别在这儿自己判状态。
        /// 🔴 **超限只出声、⛔ 不截断**（`A1083`）：截了就是把该玩家看的话吃掉，而超限只是个诊断阈值。</summary>
        public void ShowHint(string text)
        {
            if (string.IsNullOrEmpty(text)) { ClearHint(); return; }
            int width = HintLineWidth(text);
            if (width > HintLineMaxWidth)
                Debug.LogWarning($"[Searching] 提示行那句话占 {width} 个半宽字位（{text.Length} 个字符），"
                               + $"超过这一行放得下的 {HintLineMaxWidth} 位（= 中文 {HintLineMaxChars} 字 / "
                               + "英文约 80 字；框 700×148 · 自适应 4~50px，与同族那颗 `Main Search message` 同一档）"
                               + "—— 会被压到比 50px 更小的字号，请把这一句写短"
                               + "（详细的那半句留给弹窗，两处本来就是两个口）：「" + text + "」");
            _hint = text;
            if (_msg != null) _msg.SetText(text);
            Debug.Log("[Searching] 提示行改口（顶掉打字机）：「" + text + "」");
        }

        /// <summary>收回提示 ⇒ **打字机接着打**（从当前进度继续，不从头来）。</summary>
        public void ClearHint()
        {
            if (_hint == null) return;
            _hint = null;
            Debug.Log("[Searching] 提示行收回 ⇒ 打字机接着打（原版 `_TypeWriteEffect` 那条无限循环）");
        }

        // ---- 订/摘 `NetMatchmaking.OnHint`（**只在真的显示着的时候**订）----
        //  🔴 为什么挂在 `OnEnable`/`OnDisable` 而不是 `Show()`/`Hide()`：`Show()` 可以**重复调**
        //     （实测 `Editor/MainMenuScene.cs` 的 `BeginNetWait()` 就是 `BeginNetWait()` 之后再 `Show()` 一次），
        //     挂在 `Show()` 上会**订两次**（`OnHint` 是多播委托 ⇒ 同一条提示画两遍、还要摘两次）。
        //     ⛔ `OnDestroy` 也必须摘（不摘的话，窗销毁之后提示一来就 `MissingReferenceException`）。
        //
        //  🆕 **2026-10-25（执行代理 `E4` · 账 162）**：`NetMatchmaking.OnMatchAborted` 同一个订法 ——
        //     联机层**自己撤掉这一局**时（两端模式不一致），这扇窗必须跟着收。改前它**不知道**，
        //     会话都撤了还一直在打「Searching…」= 对玩家说假话（与 `OnHint` 那条同源）。
        //     ⚠️ **玩家点取消那条路不走它**（那条 `Cancel → AbortSearch` 自己就收了），
        //        见 `NetMatchmaking.OnMatchAborted` 的 doc。
        void OnEnable() { NetMatchmaking.OnHint += ShowHint; NetMatchmaking.OnMatchAborted += AbortFromNet; }
        void OnDisable() { NetMatchmaking.OnHint -= ShowHint; NetMatchmaking.OnMatchAborted -= AbortFromNet; }
        void OnDestroy()
        {
            // 🔴 销毁 ⇒ **必须**从常驻 ticker 摘掉：`LiveOpsEventWindow.Build()` 每次开窗都把根下子件整棵销毁重建
            //    （⇒ 每一次「关全屏窗 / 重开排位窗」都会换一份新的本份）。不摘的话 ticker 会指着一份死对象
            //    （虽有 Unity 假 null 兜底，但那是一帧之后的事），而且「注册表里到底是谁」说不清。
            _waiting = false;
            SearchOpponentManager.End(this);      // 「不是它就不动」 ⇒ 不会误伤重建出来的那份新的
            NetMatchmaking.OnHint -= ShowHint;
            NetMatchmaking.OnMatchAborted -= AbortFromNet;
        }

        /// <summary>联机层撤了这一局 ⇒ 收起这扇窗（**不**回调宿主 `OnCancel`：宿主那条路会再转回
        /// `NetMatchmaking.Cancel`，而这一局已经被撤掉了 ⇒ 会多弹一句「这一局还没进入联机匹配」）。
        /// 🔴 与 `AbortSearch` 的唯一区别 = **没有** `OnCancel` 回调；其余（清状态 + 摘 ticker + 收起）逐条相同。</summary>
        void AbortFromNet()
        {
            if (!_waiting && !IsShowing) return;      // 没在等也没在显示 ⇒ 什么都不做（不制造日志噪声）
            Debug.Log("[Searching] 联机层撤了这一局（两端模式不一致）⇒ 收起搜索窗");
            AbortSearch();
        }

        /// <summary>原版 `ChallengeManager.CancelSearch`（private）的等价物 —— 取消钮那条链**真正做事**的方法。
        /// 判据 = `decomp_full/ChallengeManager__CancelSearch.c`（全文 4 句，2026-10-28 现读）：
        /// ① `CustomDebug.Log("Cancel Search")`（字面量由 metadata token 解出 = `0xA00029F7 → idx 5371`）；
        /// ② `var m = UnityEngine.Object.FindObjectOfType&lt;SearchOpponentManager&gt;();`
        /// ③ `if (m != null) { m.CancelBattleSearch(); this.duelState(+0x28) = 0; return; }`
        /// ④ 否则抛 NRE（`FUN_1803f47a0`）。
        /// 我们：管理器是静态单例（`SearchOpponentManager.Instance`，不走 `FindObjectOfType` 的场景查找）；
        /// `CancelBattleSearch` 的等价物 = `AbortSearch()`（其中 `Hide()` 内含 `SearchOpponentManager.End` = 原版的
        /// `StopCoroutine`）；原版 `duelState = 0` 那一格（`ChallengeManager` 的 `PracticeState`）= 本窗的 `_waiting`
        /// （「还在等」）⇒ 由 `AbortSearch` 归零。
        /// ⚠️ 两处偏离都出声、⛔ 不静默：① 管理器不在时原版抛 NRE，我们 `LogWarning` 后继续收尾；
        /// ② 本仓没有 `ChallengeManager` 那个类，`duelState` 取语义等价的 `_waiting`。</summary>
        public void CancelSearch()
        {
            Debug.Log("[Searching] Cancel Search");      // 原版 `CustomDebug.Log("Cancel Search")`
            if (SearchOpponentManager.Instance == null)
                Debug.LogWarning("[Searching] 取消搜索时没有 `SearchOpponentManager`（原版此处抛 NRE）—— 仍按本地状态收尾");
            AbortSearch();                               // = `m.CancelBattleSearch()`（StopCoroutine）+ `duelState = 0`
        }
    }
}
