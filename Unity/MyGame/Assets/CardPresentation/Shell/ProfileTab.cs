// ProfileTab.cs — 玩家档案窗第 1 页：`Profile Tab`（原版类名 `ProfileTab`）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/档案窗_Profile页.md` —— §A 是**层 × 参数**表（工具逐行）·
// §A.1 `activeSelf` 的出现条件（**字段↔节点绑定，权威**）· §A.2 图参数 · §A.3 `ChooseNameWindow`
// · §B 入口/调用/监听 · §C 查不到的（**不猜**）。
// 表 = `python 工具/menu_dump.py bundle_menus_assets_all --rt -8094654694055052750 --depth 8 --md`
//
// ---- 🔴 A406（2026-10-12）：本页每一处 `Text(...)` 的 `m_fontSizeMax` / `m_fontSizeBase` 都是**逐站实读**的 ----
// 判据命令（本件亲跑，读数印在 `字号= … 基准= … auto[…]` 那三个字段里）：
//   `python 工具/menu_dump.py bundle_menus_assets_all "Player Profile Window" --depth 25 --md`
// ⚠️ **逐个节点读、不按页/按族统一**（铁律 5·c）：本页实测就有四处同族不同值 ——
//   两棵 `Player Info` 的 `Player Name`（`m_fontSize` 40.7 / 38.6）· 两张卡的 `DivisionText`（36 / 31.35）·
//   两张卡的 `Global Rating …Individual rating value`（40 / 36.3）· 三格 `Events` 的 `ArmyName` 的 `min`（14/13/23）。
//   而 `m_fontSizeMax` / `m_fontSizeBase` 两侧**恰好逐棵相同**的那几族，也**是读过才知道相同**的。
//
// ---- 🔴 这一页的五条判据（读绑定表/反编译定的，不是照字段猜的）----
// ① **出厂 ON 的是 `Info Section without Alliance`**（with-Alliance 那份 F）：`PlayerInfoDisplay.Initialize`
//    按「被看的人有没有联盟名」二选一（§A.1）。我们没有联盟（无服务器）⇒ 照**运行期那条主导路径**：
//    without-ON / with-OFF / `Invite to alliance` 也**藏**（它只在一条很窄的路上才保持 T，§A.1）。
// ② **`Legendary Display Profile` ↔ `Highest Rank` + `Legendarey Counter` 是互斥两支**
//    （`ProfileRankingSection.Initialize:103-111` 非传奇支 / `:146-154` 传奇支）——
//    **出厂两份都是 T ⇒ 出厂态本身不是任何一个运行态**。我们判不了「玩家是不是传奇」
//    （那一格在服务器）⇒ 走**非传奇支**。
//    🔴 **2026-10-24（`E10`）**：段位**图/名**不再留空 —— 按**演示段位号**画（见 `BuildRanking`）；
//    但「走哪一支」仍与非传奇支一致（传奇卡整棵关着），两件事别混起来。
// ③ **改名是一条四跳链**（`Edit Name Button.OnClick → ProfileNameTitleSection → PlayerInfoDisplay →
//    ProfileTab.OnChangePlayerNameButtonClick → WindowsManager.OpenWindow(ChooseNameWindow)`，§B.3）
//    ⇒ 我们直接把 `Edit Name Button` 的命中接到「开这扇内嵌窗」上（中间那三跳是纯转发，我们没有那三层）。
// ④ **`ChooseNameWindow` 是这一页的直接子节点，却铺满整屏**（1920.25×1080，§A.3）—— 它不是子面板，是一扇窗。
// ⑤ **`ProfileTab.changeNameButton`(0x60) 是「只序列化不读」的遗留字段**（§A.1 末：全类没有任何方法读它）——
//    我们照原版把它接在 **with-Alliance 那一份** `Edit Name Button` 上（那是字段真正指的节点），
//    命中则接在**出厂 ON 的 without-Alliance 那一份**上（否则玩家点不到）。
//
// ---- 🔴 数据：一律空态（用户 2026-09-26 口径「有什么复刻什么，具体的数据和排名这些可以空着」）----
// 逐类规则（**别混起来**，每一类都能复查）：
//   ⓐ 原版预制体自己就写成**空态串**的（`'-'` = `Player Level Text`；`'------'` = Current Rank 的
//      `Individual rating value`）⇒ **照抄那个串**。
//   ⓑ 原版预制体写的是**占位文字**的（`'Player Name'` / `'Player Title'` / `'Avatar name'` / `'Alliance Name'`）
//      ⇒ 有本地数据的用数据，没有的**照抄占位串**。
//   ⓒ 原版预制体写的是**示例数据**的（`'Ultramarines'` / `'312 days'` / `'4879'` / `'Division V'` /
//      `'16'` / `'Level: 0'`）⇒ **留空串**（不编数字，铁律 3）。
//      🔴 **例外（2026-10-24 · `E10`）**：段位**名**与段位**大图**改走**演示段位号**
//      （`RankedDivisionInfo.DemoDivisionNumber` / `DivisionName` / `DivisionArtName`）——
//      理由与逐条出处写在 `BuildRanking` 与 `DrawDivisionArt` 的 doc 里（⛔ 别的格子不受影响）。
//   ⓓ **玩家名是唯一的例外**：我们**有**一个名字源（`ProfileData.PlayerName`，与联机层**同一个**，
//      默认机器名）⇒ 显示它；`ChooseNameWindow` 改的也是它。**原版这个名字来自服务器**（如实标着）。
//   ⓔ 原版预制体里的**静态标题**照抄（含原版自己的拼写 `'Highest Warlod Mastery'`、
//      以及 Forge 那一格**疑似复制粘贴**的 `'Current campaign'`）—— 照抄是唯一可复查的做法；
//      运行期这两格会被服务端事件文案覆盖，**本地拿不到**（§C）。
//
// ---- 🔴 三处「我们挑的 / 没做」（逐条出声，别当原版行为）----
//   · **头像取自同一扇窗的 `Avatar` 页**（`AvatarTab.Selected`）—— 原版是 `PlayerAvatarDataManager`
//     的存档；我们**没有存档** ⇒ 跨页共用一份内存状态（每次 `OnOpen` 重读）。
//   · **`m_PixelsPerUnitMultiplier` 没实现**（输入框 1.2 / `Generic UI Button` 0.01 /
//     六个页签键 0.92）—— 我们这套 `ImageQuad` 没有这个属性（同 `PlayerProfileWindow` 文件头那条）。
//   · **`Mask` / `RectMask2D` 不做真裁切** —— 我们**没有掩码体系**（工程先例：`ImportDeckPopup`
//     / `PromptPopup` / `SettingsWindow` 都只建节点不裁）。
//     ✅ **2026-11-04 就地订正（铁律 5 · `B141_W68`）**：这一条**只对「本页 `Mask` 那一片」成立**；
//     「我们没有掩码体系」那句**已过期** —— 本仓掩码 = `Shell/ViewportClip.cs`。本页 `Text Area`（改名窗那格）
//     本轮已挂上 `(−8,−5,−8,−5)` + soft `(0,0)`（判据 `GenericPromptWindow.prefab:1337` / 38 处扫描）。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `Profile Tab`（`ProfileTab`）。八个原版字段：`changeNameButton, changeNameWindow,
    /// consecutiveLoginCount, eventSection, infoSection, inviteToAllianceButton, playerIdDisplay, rankingSection`。</summary>
    public class ProfileTab : ProfilePage
    {
        public override WindowTabType Type { get { return WindowTabType.ProfileInfo; } }
        protected override int PageIndex { get { return 0; } }
        public override PxRect PageRect
        {
            get { return new PxRect(PlayerProfileWindow.ContentL, PlayerProfileWindow.RedT,
                                    PlayerProfileWindow.ContentR, PlayerProfileWindow.AreaB); }
        }

        // ============================================================ 队列档（页内分层）
        //
        // 🔴 分层用**渲染队列**、不用 z（CLAUDE.md §三）。三条硬规矩：
        //   · **重叠的两层不许同号**（同号时谁盖谁只看「到相机的距离」，不可控 —— 本工程踩过三次）；
        //   · **命中区要三档**：`PointerLayer` 挑赢家是「队列大的先吃」⇒
        //     本页件 < 改名窗压暗层 < 改名窗里的钮。**这条不写清楚，症状就是「点了没反应」**
        //     （命中区是透明的，肉眼与截图都看不出来）。
        //   · 画图层 0–6、命中区 7–9，正好占满本页那 10 个号（`QPageBase + PageIndex*10`）。
        //
        // 重叠对的分配（逐对核过，别随手改）：
        //   头像 `Highlight`(1) < 立绘(2) < 头像框(3)｜`RankTitleBG`(1) < 段位名(4)｜
        //   钮底(3) < 钮上的图标(4) / 钮上的字(6)｜容器底(0) < 标题(4) < 队伍名(5) < 等级(6)｜
        //   输入框底(1) < 占位(4) / 正文(5)｜压暗(0) < 面板(1,2) < 面板上的字(4,5,6)
        const int L_Bg = 0;        // 卡片 / 容器底板 / 压暗
        const int L_Bg2 = 1;       // 第二层底（`RankTitleBG` / `Highlight` / 输入框底）
        const int L_Art = 2;       // 立绘 / 图标 / 平铺底
        const int L_Frame = 3;     // 边框 / 钮底
        /// <summary>**压在头像框之上**那一档（2026-09-27 修）。
        /// 🔴 原版 `Player_Profile_Border` 那张图的**中心是不透明黑**，而原版的兄弟序是
        /// `Highlight → Border → Image`（`Image` **最后 = 画在最上面**，实据 → `菜单全树.md:4888`）
        /// ⇒ **立绘必须排在边框之后**。原来这里给的是 `L_Art`(2) &lt; `L_Frame`(3) ⇒ **立绘被压成黑块**。
        /// ⚠️ 与 `Button Outline`（也是 `L_Frame + 1`）同值，但两者**不同区域、不重叠**；
        /// 自检直接比两张 quad 的 `RenderQueue`（**不比 z** —— 透明物体按到相机的距离排，见 `CLAUDE.md` §三）。</summary>
        const int L_ArtOverFrame = L_Frame + 1;
        const int L_Title = 4;     // 标题字 / 钮上的图标 / 占位字
        const int L_Text = 5;      // 正文（名字 / 数值 / 输入的字）
        const int L_Text2 = 6;     // 次要文字（称号 / 等级 / 钮上的字）
        const int L_Hit = 7;         // 本页的命中区
        const int L_NameBgHit = 8;   // 改名窗的压暗层（点它 = 关）；相对浮层专属基址 QNameOverlayBase 的偏移
        const int L_NameHit = 9;     // 改名窗里的钮（最上）；相对浮层专属基址的偏移
        /// <summary>会话439 · 改名浮层 `ChooseNameWindow` 的专属渲染队列基址（4300–4309；🆕 自己设计（非原版数值）：
        /// 原版是同一 UGUI Canvas 按兄弟序绘制没有手填队列，我们这套渲染队列分层必须给浮层一段严格高于底页的号）。
        /// 旧实现浮层与页共用 `Q=3160` 起 10 个号：底页金/白字（3164–3166）晚于面板(3161–3162)绘制 ⇒ 穿透面板与按钮字叠画。
        /// 选 4300：高于全仓档案/社交/聊天/弹窗/战斗 HUD 已声明的最高队列 4201，且不与任何现有号段重叠；
        /// 相对档沿用原 L_* 阶梯：压暗4300 &lt; 面板4301 &lt; 平铺填充4302 &lt; 输入框/钮底4303 &lt; 图标/提示字4304 &lt; 输入/按钮字4305/4306；
        /// 命中区压暗4308 &lt; 浮层内钮4309（高过底页命中3167，PointerLayer 谁大谁先吃）。</summary>
        public const int QNameOverlayBase = 4300;

        // ============================================================ 1) 顶部三件（§A 三行）
        /// <summary>`PlayerId`：`a=(.5,.5)-(.5,.5) p=(.5,.5) pos=(-416.777,-346.916) sz=(562.382,40)`。</summary>
        const float PidL = 351.03f, PidT = 867.38f, PidR = 913.41f, PidB = 907.38f;
        /// <summary>`PlayerId/Image`（复制图标 `40k_profile_icon_copy` 27×34，**Simple + preserveAspect**）。</summary>
        const float PidIcL = 350.67f, PidIcT = 867.88f, PidIcR = 377.85f, PidIcB = 906.87f;
        const float PidTxL = 387.03f, PidTxR = 906.14f;
        /// <summary>`playerIdText`：fs 32 · auto[10~32] · **Left/Middle** · 折行 0 · 色 (1,1,1,**0.631**)。</summary>
        const float PidPx = 32f, PidAutoMin = 10f;
        /// <summary>两处 `playerIdText` 共用的色（`Consecutive login days` 那份逐位相同）。</summary>
        static readonly Color Faded = new Color(1f, 1f, 1f, 0.631f);

        /// <summary>`Consecutive login days`（**出厂 F** · 全包查不到激活点，§A.1 第 10 条）——
        /// 我们照预制体**保持不显示**（`Initialize` 也只改文本、不改 active）。</summary>
        const float ClL = 1258.04f, ClT = 867.37f, ClR = 1747.96f, ClB = 902.35f;
        const float ClPx = 30f, ClAutoMin = 23f;

        /// <summary>`Invite to alliance`：`a=(1,0)-(1,0) p=(1,0) pos=(0,51) sz=(214.543,45.135)`。
        /// 出厂 T，但 `Initialize:126-131` 末尾那条唯一的显式 `SetActive(false)` 走的就是我们这种情况
        /// （不在联盟 ⇒ 藏）⇒ **建成后立刻关**（§A.1）。</summary>
        const float IvL = 1532.42f, IvT = 865.87f, IvR = 1746.97f, IvB = 911.00f;
        const float IvOutL = 1532.92f, IvOutT = 865.87f, IvOutR = 1746.47f, IvOutB = 911.00f;
        const float IvTxL = 1544.52f, IvTxT = 874.46f, IvTxR = 1734.87f, IvTxB = 902.41f;
        const float IvPx = 29.45f, IvAutoMin = 18f;
        const string ArtBtnBg = "40k_menu_bt_general_bg", ArtBtnOutline = "40k_menu_bt__general_outline";
        const string ArtCopyIcon = "40k_profile_icon_copy";
        /// <summary>通用钮的九宫格（两张图都是 51×52、border 15,15,15,15）。</summary>
        static readonly Vector4 BtnBorder = new Vector4(15f, 15f, 15f, 15f);
        static readonly Color BtnBgTint = new Color(0.212f, 0.0941f, 0.098f, 1f);
        static readonly Color BtnOutlineTint = new Color(0.945f, 0.842f, 0.0314f, 1f);

        // ============================================================ 2) `Player Info`（头像 + 名号 + 等级）
        const float PiL = 351.03f, PiT = 168.16f, PiR = 1186.98f, PiB = 320.54f;
        /// <summary>`Avatar Item Small`（`EverguildButton + AvatarDisplay + ItemDrawerComponents`）。</summary>
        const float AvL = 351.03f, AvT = 168.16f, AvR = 510.19f, AvB = 320.54f;
        /// <summary>`Raycast Target`（**透明命中区** 178.90×214.44，色 (1,1,1,**0**)）—— 我们用一个 `Hit` 表达。</summary>
        const float AvHitL = 341.16f, AvHitT = 128.01f, AvHitR = 520.06f, AvHitB = 342.45f;
        const float AvIcL = 351.03f, AvIcT = 168.16f, AvIcR = 510.19f, AvIcB = 283.18f;
        /// <summary>`Image Container/Highlight`（`Player_Avatar_selected`，出厂 T）。</summary>
        const float AvHlL = 351.03f, AvHlT = 164.63f, AvHlR = 513.52f, AvHlB = 281.50f;
        /// <summary>`Image Container/Border`（`Player Profile Border`）。⚠️ 传**下划线版**文件名。</summary>
        const float AvBdL = 351.03f, AvBdT = 179.66f, AvBdR = 510.19f, AvBdB = 294.68f;
        /// <summary>`Image Container/Image`（**立绘**那一层；预制体里 `m_Sprite = 0`，运行期由 `AvatarDisplay` 喂）。</summary>
        const float AvImL = 351.03f, AvImT = 165.46f, AvImR = 510.19f, AvImB = 280.48f;
        /// <summary>`Avatar Item Small/Avatar Name`（**出厂 F** · 比父件低 41.31 —— 真值）。</summary>
        const float AvNmB = 361.85f;

        /// <summary>`Info Section without Alliance`（**出厂 ON 的那一份**）：`510.18,168.16 → 1405.87,320.54`。</summary>
        const float InsL = 510.18f, InsT = 168.16f, InsR = 1405.87f, InsB = 320.54f;
        /// <summary>`Name and Title Holder`（这一份的 VLG 是 `[ok]`，值可信）+ 它的 `NameHolder`。</summary>
        const float NthT = 168.16f, NthB = 217.99f;
        const float NhL = 510.19f, NhR = 1127.11f;
        const float EnbL = 510.19f, EnbT = 168.16f, EnbR = 563.29f, EnbB = 217.99f;
        const float EnoOutL = 510.69f, EnoOutR = 562.79f;
        const string ArtEditIcon = "40k_general_bt_yellow_edit";
        /// <summary>`Player Name`：fs 38.6 · auto[23~45] · **Left/Midline** · 折行 0 · 色 (0.98,0.686,0.169)。</summary>
        const float PnL = 563.29f, PnT = 170.74f, PnR = 805.71f, PnB = 217.99f;
        const float PnPx = 38.6f, PnAutoMin = 23f;
        static readonly Color NameGold = new Color(0.98f, 0.686f, 0.169f, 1f);
        /// <summary>`Player Title`：fs 35 · auto[20~35] · **Left/Middle** · 折行 0 · 白。</summary>
        const float PtL = 510.19f, PtT = 217.99f, PtR = 1127.10f, PtB = 267.81f;
        const float PtPx = 35f, PtAutoMin = 20f;

        /// <summary>`Player Level`（圆底 `UI_Button_Round_background` 237×237）+ 里面的数字。</summary>
        const float PlL = 453.15f, PlT = 259.19f, PlR = 506.27f, PlB = 312.31f;
        const float PltL = 460.01f, PltT = 266.05f, PltR = 499.41f, PltB = 305.45f;
        const float PltPx = 37.2f, PltAutoMin = 18f;

        /// <summary>`Info Section with Alliance`（**出厂 F**，与上面那份互斥）—— 只建结构 + 关掉。</summary>
        const float IwaL = 510.18f, IwaR = 1405.87f;
        /// <summary>`Alliance Info`（`ProfileAllianceDisplay`）：`510.19,220.54 → 1388.84,286.53`。</summary>
        const float AlL = 510.19f, AlT = 220.54f, AlR = 1388.84f, AlB = 286.53f;
        const float AlNmT = 212.13f, AlNmB = 251.06f;      // Alliance Name（比父还高 —— 真值）
        const float AlRtL = 510.19f, AlRtT = 251.06f, AlRtR = 774.12f, AlRtB = 286.53f;
        const string ArtRankIcon = "40k_UI_icon_ranked_Skirmish";
        const float AlSicT = 251.06f, AlSicB = 310.23f;     // Secondary Icon（44.40×59.17，出厂 F）
        const float AlMicT = 246.94f, AlMicB = 290.64f;     // Main Icon（49.31×43.70）
        const float AlRtPx = 37.4f, AlRtAutoMin = 18f;

        // ============================================================ 3) `Ranking`（Current / Highest / 传奇）
        /// <summary>两张排名卡的标题词条（🆕 2026-10-24 E12 · P0-3）。官方两列 = `Current Rank`/`当前排名` ·
        /// `Highest Rank`/`最高排名`（参考图那两格就是中文）。⛔ 别再写死英文 —— 原来是字面量。
        /// ⚠️ 节点名（`Current Rank` / `Highest Rank`）**仍走英文**（原版 prefab 的节点名），只有**上屏文案**走词条。</summary>
        public const string RankTermCurrent = "PlayerProfile/CurrentRank", RankTermHighest = "PlayerProfile/HighestRank";
        const float RkL = 351.02f, RkT = 327.70f, RkR = 1137.12f, RkB = 857.21f;
        /// <summary>`Current Rank`（`RankingDisplay`）：425.26×529.51 —— `Highest Rank` 与传奇那份同 y。</summary>
        const float CrL = 351.03f, CrT = 327.71f, CrR = 776.28f, CrB = 857.22f;
        const float CrCtL = 375.74f, CrCtT = 339.65f, CrCtR = 748.34f, CrCtB = 829.13f;   // Content
        const float CrTtL = 381.55f, CrTtT = 339.65f, CrTtR = 742.53f, CrTtB = 387.65f;   // Title
        const float CrBgL = 374.42f, CrBgT = 387.65f, CrBgR = 749.67f, CrBgB = 447.65f;   // RankTitleBG
        const float CrDtL = 384.34f, CrDtR = 739.74f;                                     // DivisionText
        /// <summary>`Current Rank/Timer`（**出厂 F**）的原始四值 —— ⚠️ 建的时候**不用它们**：
        /// 那棵子树两份卡逐位相同、只差 `Content` 在哪 ⇒ 按 `Content` 推（见 `BuildRankCard` 里那条注释）。
        /// 这四个数留在这儿只为「表里写的就是这个」可复查。</summary>
        const float CrTmT = 815.13f, CrTmB = 848.13f, CrTmTL = 803.68f, CrTmTB = 859.58f;
        const float CrFtL = 357.04f, CrFtT = 457.65f, CrFtR = 767.04f, CrFtB = 637.65f;   // footer
        const float CrMrL = 368.85f, CrMrT = 457.65f, CrMrR = 755.23f, CrMrB = 517.98f;   // MainRating
        const float CrMsL = 368.85f, CrMsT = 444.56f, CrMsR = 562.04f, CrMsB = 531.07f;   // Mission Milestones
        const float CrGlL = 562.04f, CrGlT = 459.14f, CrGlR = 755.23f, CrGlB = 516.49f;   // Global Rating
        const string ArtRankBg = "40K_main_rank_display";                  // 315×64 · Simple
        const string ArtCardRedSimple = "UI_Deck_Selection_Back_simple";   // 440×656 · border 197,0,199,0
        const string ArtCardRed = "UI_Deck_Selection_Back";                // 439×664 · border 0,325,0,35
        static readonly Vector4 RedSimpleBorder = new Vector4(197f, 0f, 199f, 0f);
        static readonly Vector4 RedBorder = new Vector4(0f, 325f, 0f, 35f);
        /// <summary>卡片标题那行：fs 40 · auto[18~40] · Center/Middle · 色 (0.961,0.914,0.737) · 字距 −2.6。</summary>
        const float RkTitlePx = 40f, RkTitleAutoMin = 18f;
        static readonly Color RankInk = new Color(0.961f, 0.914f, 0.737f, 1f);
        /// <summary>`DivisionText`：fs 36 · auto[18~36]（`Highest Rank` 那份的 fontSize 是 31.35）。</summary>
        const float DvPx = 36f, DvAutoMin = 18f, DvPxHighest = 31.35f;
        /// <summary>`RankTitleBG` 的 `m_Color.a`（两份都是 0.918）。</summary>
        const float RankBgA = 0.918f;
        // （旧 `SealW/SealH/SealStep` = 作者态 48.2967×60.325 已删：封印运行几何改由 `ProfileRankLayout` 的 steps HLG 算，
        //   颗数仍 🔶 复用 `MainMenuRuntime.RankedSealFallbackCount`。）
        /// <summary>`Individual rating value`：fs 40 · auto[18~40] · Left/Middle。</summary>
        const float RvPx = 40f, RvAutoMin = 18f;
        /// <summary>`LeaderboardButton`（出厂 F · 全包无字段引用，§A.1）—— 我们按「键里 40K_button 系列」摆位。</summary>
        const string ArtMulligan = "UI_Button_Mulligan";
        static readonly Vector4 MulliganBorder = new Vector4(333f, 96f, 333f, 96f);

        /// <summary>`Highest Rank`（另一份 `RankingDisplay`）：359.40×529.51。</summary>
        const float HrL = 777.72f, HrR = 1137.12f;
        const float HrCtL = 798.26f, HrCtT = 340.49f, HrCtR = 1113.41f, HrCtB = 806.70f;
        const float HrTtL = 805.84f, HrTtT = 340.49f, HrTtR = 1105.84f, HrTtB = 388.49f;
        /// <summary>⚠️ `Highest Rank/RankTitleBG` **比卡片还宽**（727.24..1184.44 溢出右边界 47.32）—— **真值**。</summary>
        const float HrBgL = 727.24f, HrBgT = 388.49f, HrBgR = 1184.44f, HrBgB = 448.49f;
        const float HrDtL = 778.14f, HrDtR = 1133.53f;
        // ---- `Content/DivisionImage`（段位大图的**槽**）：两张卡的真实矩形 ----------------------------
        // 🔴 **2026-10-24（`E10`）现读**（`资料/普查产出_0927/档案窗_Profile页.md` §A 第 61/92 行）：
        //   `Current Rank/Content/DivisionImage` = 366.58,457.65→757.50,457.65（390.92×**0.00**）
        //   `Highest Rank/Content/DivisionImage` = 760.37,448.49→1151.30,448.49（390.92×**0.00**）
        //   · 两张卡**宽度逐位相同（390.922）**，但**横向溢出 `Content` 的量不同**：
        //     Current 两侧各溢 9.16（ctL 375.74 / ctR 748.34）· Highest 两侧各溢 37.89（798.26 / 1113.41）
        //     ⇒ ⛔ 别再用「ctL−9.19 / ctR+9.18」那一组（那只对 Current 成立，Highest 会窄 57.4）。
        //   · **高度是 0.00** —— 那不是真值，是「布局组 + 图还没喂」的产物（§A.2 明写「别照抄」）：
        //     `Content` 是 `VerticalLayoutGroup`（`ctrlH=1`），`DivisionImage` 的 `LayoutElement` 没给
        //     `preferredHeight`，而 `Image` 自己的 `preferredHeight` 要等运行时 `set_sprite` 之后才有值，
        //     作者态量出来就是 0 ⇒ 宽度是字段真值、**高度得另找依据**（见 `DrawDivisionArt` 的 doc）。
        //   · 两个 y（457.65 / 448.49）**正好是各自 `RankTitleBG` 的下沿**（Current 还多 10 = 中间那颗
        //     `spacing` 槽）⇒ VLG 里 `DivisionImage` 槽的**上沿**就是它。
        // 会话445 · SHELL-D4-011：旧 `CrDivR/HrDivR`（作者态零高槽）、`DivArtSideRatio=0.72`（自定比例）、
        // `HrTm*/HrFt*/HrMr*/HrGl*/CrFt*/CrMr*/CrMs*/CrGl*`（作者态作者坐标）全部删除 ——
        // 两卡的运行期矩形一律由 `Shell/ProfileRankLayout` 按原版 VerticalLayoutGroup 公式现算。
        // 下面只剩 **x 宽度/隐藏结构** 用到的 prefab 真值：
        /// <summary>`Highest Rank/Content/legendary title`：x 818.74..1092.94（宽274.20）；y 取 VLG 运行值 `lay.LegendTitleTop/H`。</summary>
        const float HrLgL = 818.74f, HrLgR = 1092.94f;
        /// <summary>`Legendarey Counter`（⚠️ 原版拼写就是 `Legendarey`）：x 789.43..1122.24（宽332.805）。
        /// y/高取 VLG 运行值 `lay.CounterTop/H`（非传奇 42.706 / 传奇 41.918）；底图 = `40K_main_rank_display`（旧注释称未解出是误判）。
        /// 下面 `HrLcL/R` 也供**隐藏的**独立奖杯卡 `Legendary Display Profile` 复用同一 x。</summary>
        const float HrLcL = 789.43f, HrLcR = 1122.24f;
        /// <summary>counter 的值：fs 32 · 基准 31.38 · auto[18~32] · **Left/Midline** · 折行 1 · 白。</summary>
        const float HrLcValPx = 32f, HrLcValAutoMin = 18f;
        /// <summary>空态值 = `0`。⚠️ prefab 那颗 TMP 的 `m_text` 是**示例** `'32'` ⇒ ⛔ 不用它。
        /// 会话453 · N-07b 起它只是「本地排位账本没有可用正分对局」时的回落值；有本地对局时那一格显示
        /// <see cref="LegendaryPointsTextForTest"/> 的结果（🔶 自己设计（非原版）的本地只读映射，见该方法的 doc）。
        /// 说明：原版这一格是服务器下发的官方传奇点数，本地没有官方公式/线上数据。</summary>
        public const string LegendaryPointsValue = "0";

        /// <summary>🔶 自己设计（非原版）：「传奇点数」格的口径摘要（日志/自检读口）。</summary>
        public const string LegendaryPointsRuleNote =
            "🔶 自己设计（非原版）：本地没有官方传奇点数（服务器数据/公式不可得）⇒ 资料页「传奇点数」格只读映射本地排位账本分：" +
            "复用 LocalLedgerRatingDisplay.Resolve 的同一份结果（classic/fast 里 wins+losses>0 且 rating>0 的最高分，并列取经典）；" +
            "有候选 = 显示该分（与同页 Global Rating 同值）；无候选 = 显示空态 \"0\"。只读，不写账本、不改段位号/封印/PlayerRankDisplay";

        /// <summary>🔶 自己设计（非原版）：资料页 `Highest Rank ▸ Legendarey Counter` 现在应显示的文本（自检/日志读口）。
        /// <para>规则 = <see cref="LegendaryPointsRuleNote"/>：取 <see cref="LocalLedgerRatingDisplay.Resolve"/> 的同一份结果
        /// （caller 写「资料页传奇点数」、purpose 写「传奇点数」只为日志好分辨）；有值 ⇒ 该本地账本分的十进制串（与
        /// Global Rating 同值），无值/读账本失败 ⇒ <see cref="LegendaryPointsValue"/>（`"0"`）。</para>
        /// <para>⚠️ 这不是官方传奇点数公式，也不改变「段位号默认传奇 7」或封印；它是离线本地账本分的只读显示映射。
        /// 只读，不写账本/存档；每次调用会经 `LocalLedgerRatingDisplay` 打一行来源日志。</para></summary>
        public static string LegendaryPointsTextForTest()
        {
            var r = LocalLedgerRatingDisplay.Resolve("资料页传奇点数", "传奇点数");
            return r.HasValue ? r.Rating.ToString(System.Globalization.CultureInfo.InvariantCulture) : LegendaryPointsValue;
        }

        /// <summary>`Legendary Display Profile`（`LegendaryRankAllTrophiesDisplay`）—— **出厂 T，但与 `Highest Rank` 互斥**（判据 ②）⇒ 走非传奇支时**关掉**。</summary>
        const float LgCtL = 798.26f, LgCtT = 340.49f, LgCtR = 1113.41f, LgCtB = 806.70f;
        const float LgDiT = 340.49f, LgDiB = 671.45f;
        const string ArtLegend = "07-Legend";       // 512×512 · **ppu=50（不是 100）** ⇒ 显示尺寸 ×2
        /// <summary>传奇卡里 `DivisionImage` 的色 (1,1,1,**0.306**)，`preserveAspect`。</summary>
        const float LegendArtA = 0.306f;
        const float LgTtT = 683.00f, LgTtB = 717.26f;     // legendary title
        const float LgCnT = 728.81f, LgCnB = 771.71f;     // Legendary Counter
        const float LgRtL = 790.50f, LgRtT = 732.12f, LgRtR = 1121.17f, LgRtB = 768.41f;   // 它里面的 Rating Text
        /// <summary>三档奖杯行（Gold / Silver / Bronze）：313.02×106.88，从 783.26 起步进 118.43。</summary>
        const float TpHT = 106.878f, TpStep = 118.43f, TpL = 799.33f, TpR = 1112.35f;
        static readonly string[] TrophyBgs = { "WF_UI_Ranked_Background_Gold", "WF_UI_Ranked_Background_Silver", "WF_UI_Ranked_Background_Bronze" };
        static readonly string[] TrophyNames = { "Gold", "Silver", "Bronze" };
        const string ArtTrophyIcon = "WF_UI_Trophy_Gold";   // ⚠️ 三档**都用 Gold 那张**（预制体真值）
        static readonly Vector4 TrophyBorder = new Vector4(20f, 20f, 20f, 20f);

        // ============================================================ 4) `Events`（三个事件容器）
        const float EvL = 1047.88f, EvT = 327.71f, EvR = 1730.12f, EvB = 857.22f;
        const float EvX1 = 1175.12f, EvX2 = 1730.12f, EvH = 175f, EvStep = 180f;
        const string ArtSubmenuBack = "UI_Deck_Information_submenu_Back";
        const string ArtForgeBg = "40K_profile_ForgeLevel_bg";      // 631×194 · Simple
        static readonly Vector4 SubmenuBorder = new Vector4(18f, 18f, 18f, 18f);
        /// <summary>三格的标题 = **官方词条**（🆕 2026-10-24（E12 · P0-1）：把「版式 flag」与「标题」拆开）。
        /// <para>🔴 改前：`BuildEvents` 给 `Forge Profile Container` 传的是 `warlord:true`，而 `Text(...)`
        /// 又拿**同一个 flag** 选标题 ⇒ **Forge 那格印的是战将的标题**（实拍 `_tmp_view/menu/09_档案窗_Profile页.png`
        /// 里第 1、2 格同字「Highest Warlod Mastery」）。`warlord` 那个 flag 本来的职责只有**版式**
        /// （y 偏移 / 标题宽 / `Badge` 440 vs 123×104），标题是另一件事。</para>
        /// <para>判据（R2 §② + 原版词条）：`PlayerProfile/HighestWarlordMastery` = `Warlord Mastery` / `战将精通`
        /// （参考图第 1 格就是「战将精通」）· `/HighestForgeLevel` = `Highest Forge Level` / `最高锻造厂等级`
        /// （参考图第 2 格）· `/CurrentCampaign` = `Current Campaign` / `当前战役`（第 3 格）。
        /// ⚠️ 预制体里那三个字面值是 `'Highest Warlod Mastery'`（原版自己的拼写）与两格 `'Current campaign'`
        /// —— 那是**作者态占位**，运行期由服务端事件文案覆盖；本地拿不到那些文案 ⇒ 走上面三条官方词条。</para></summary>
        public const string EvTermWarlord = "PlayerProfile/HighestWarlordMastery";
        public const string EvTermForge = "PlayerProfile/HighestForgeLevel";
        public const string EvTermCampaign = "PlayerProfile/CurrentCampaign";
        /// <summary>`Events/*/Title` 的词条取不到时的英文兜底（= 官方两列的英文那一列，逐字）。</summary>
        const string EvTitleFallbackWarlord = "Warlord Mastery",
                     EvTitleFallbackForge = "Highest Forge Level",
                     EvTitleFallbackCampaign = "Current Campaign";
        /// <summary>`Title` 的 auto 下限**逐格不同**（A406 逐棵读过）：Warlord `auto[12~25]`，Forge / Campaign
        /// `auto[18~25]` —— 上限与 base（25 / 35）三棵相同，**只有下限不同** ⇒ 别一刀切。</summary>
        const float EvTitlePx = 25f, EvTitleAutoMin = 12f, EvTitleAutoMinOther = 18f;
        /// <summary>`ArmyName`：fs 35 · auto[14~35] · **Left/Bottom** · 色 (0.992,0.647,0.188)。
        /// ⚠️ **2026-10-24（E12）起下限由调用点逐格传**（14 / 13 / 23 —— 三棵各不相同），
        /// `EvArmyAutoMin` 保留只为「表里写的就是 14」可复查（战将那一格用的就是它）。</summary>
        const float EvArmyPx = 35f, EvArmyAutoMin = 14f;
        static readonly Color ArmyOrange = new Color(0.992f, 0.647f, 0.188f, 1f);
        /// <summary>`Level`：fs 27 · auto[23~27] · Left/Middle。</summary>
        const float EvLvlPx = 27f, EvLvlAutoMin = 23f;

        // ============================================================ 5) `ChooseNameWindow`（内嵌全屏改名窗）
        const float CnwL = -0.13f, CnwT = 0f, CnwR = 1920.13f, CnwB = 1080f;
        /// <summary>`Dark Background`（`BackgroundCloseButton`）：3161.26×1777.49，色 (0,0,0,**0.694**)。</summary>
        const float DbL = -620.63f, DbT = -213.74f, DbR = 2540.63f, DbB = 1563.74f;
        static readonly Color DarkBg = new Color(0f, 0f, 0f, 0.694f);
        /// <summary>`Generic Popup Background`（`40k_popup` 九宫格 169,160,169,160）。</summary>
        const float PpL = 519.49f, PpT = 395.00f, PpR = 1400.51f, PpB = 696.03f;
        static readonly Vector4 PopupBorder = new Vector4(169f, 160f, 169f, 160f);
        /// <summary>`Mask`/`Background fill`（`40k_popup_texture` 128×128 · **Tiled · ppuMul=2.0** ⇒ 平铺格 64，
        /// 同 `PromptPopup.FillTilePx` 那几处先例）。</summary>
        const float MkL = 529.89f, MkT = 404.44f, MkR = 1390.64f, MkB = 686.22f;
        const string ArtPopupFill = "40k_popup_texture";
        const float FillTilePx = 64f;
        /// <summary>`Choose Name Input Field`（`40K_dropdown_bg` 119×102 · border 23,20,23,20 · 色 (0.286,0.965,0.686)）。</summary>
        const float IfL = 540.13f, IfT = 496.00f, IfR = 1376.29f, IfB = 556.00f;
        const string ArtDropdown = "40K_dropdown_bg";
        static readonly Vector4 DropBorder = new Vector4(23f, 20f, 23f, 20f);
        static readonly Color GreenInk = new Color(0.286f, 0.965f, 0.686f, 1f);
        const float TaL = 550.13f, TaT = 503.00f, TaR = 1366.29f, TaB = 550.00f;    // Text Area
        /// <summary>输入框里的 `Text`：fs 40 · auto[18~40] · **Left/Middle** · **折行 3** · 白。
        /// 🔴 **2026-10-07 就地订正（铁律 5）**：这里原来写「折行 3（**= 不折行**）」—— **那个等号是本仓
        ///   明令不许的等价假设**（普查「没查清的①」原文：`3` 与 `0` 在我们这套排版下**等不等价没有判据**）。
        ///   有判据的只有一半：`NoWrap`/`PreserveWhitespaceNoWrap` 在「**折不折行**」这一件事上同档
        ///   （`TMP_Text.cs:4485` / `:4731` 并列），**空白保留**那一半不同（`:4461`）⇒ 照原版写 `3`。
        ///   判据 = `md "Player Profile Window" --depth 25 --md` 该行 `折行=3`；落地 = `SetWrappingMode(3)`。</summary>
        const float InPx = 40f, InAutoMin = 18f;
        /// <summary>原版 `Text` 的换行模式**原文**（⚠️ 是 **3**，不是 0 —— 见上面那条订正）。
        /// `public`：自检要拿它当期望值（`Editor/MainMenuScene.cs` 那一节），⛔ 别在自检里再写一个字面量 3。</summary>
        public const int InWrapMode = 3;
        /// <summary>`Placeholder`：fs 18 · auto[18~40] · Center/Middle · 色 (0.22,0.22,0.22,**0.5**)。
        /// ⚠️ 预制体里它和 `Text` 的文本**都是空的**（`Text` 里那个是零宽空格）⇒ 我们照原版**不写占位文案**。</summary>
        const float PhPx = 18f, PhAutoMin = 18f;
        static readonly Color PhColor = new Color(0.22f, 0.22f, 0.22f, 0.5f);
        /// <summary>`MessageText`：fs 40 · auto[4~40] · Center/Midline · 白。</summary>
        const float MsgL = 540.13f, MsgT = 426.87f, MsgR = 1376.28f, MsgB = 501.13f;
        const float MsgPx = 40f, MsgAutoMin = 4f;
        /// <summary>`MessageText` 的**出厂原文**（原版 prefab 那颗 TMP 的 `m_text`）。
        /// 🔴 **2026-10-17（`A1756`）起上屏走词条** `MainMenu/Register/PleaseChooseName`
        /// （官方两列 = `Choose your player name` / `选择你的玩家名字`，与出厂串逐字相同）
        /// ⇒ ⛔ 别再把这个常量直接印到界面上。</summary>
        public const string MsgTextFactory = "Choose your player name";
        /// <summary>`Change Name Button`（`PriceDisplayButton`）> `Generic UI Button`（`40K_button` · border 234,46,234,46）。</summary>
        const float CnbL = 822.82f, CnbT = 578.22f, CnbR = 1097.18f, CnbB = 645.78f;
        const float CnbTxL = 835.82f, CnbTxT = 587.84f, CnbTxR = 1084.18f, CnbTxB = 636.16f;
        const string ArtButton = "40K_button";
        static readonly Vector4 ButtonBorder = new Vector4(234f, 46f, 234f, 46f);
        static readonly Color GreenButton = new Color(0.369f, 0.894f, 0.587f, 1f);
        const float CnbPx = 50f, CnbAutoMin = 12f;
        /// <summary>`Button Text` = `'Free'`（**出厂态**）。⚠️ 原版是**两套参数**：`TimesNameChange >= 1` 时
        /// `Price Display` ON / `'Free'` OFF（§A.1）—— 我们没有改名次数（服务器）⇒ 走首次那条。</summary>
        const string FreeLabel = "Free";
        /// <summary>`Price Display`（**出厂 F**）：`251.44×51.47`，里面 icon（无图）+ text（`'300,00'` 是示例价）。
        /// 🔴 **2026-10-07（A77⑫④）`PdTxL/PdTxR` 就地重算**（`PdIcL/PdIcR` 不变）：
        /// 旧值 `938.55 / 1030.77` 是**旧工具**的读数 —— 那版 `rect_of` 的 `scale` 是死参、且 HLG 的
        /// 「前一个子件的 `m_LocalScale`」没进推进量。重算命令（现读，2026-10-07）：
        /// `python 工具/menu_dump.py bundle_menus_assets_all "Player Profile Window" --depth 25 --md`
        /// ⇒ `Price Display > text` = **943.70,586.77→1035.92,638.24**（`icon` 仍是 `887.08→938.55` ✓）。
        /// **为什么变了**：`Price Display` 是 `HorizontalLayoutGroup`，`scaleW=1` 而前一件 `icon` 的
        /// `m_LocalScale = 1.2`（dump 里那行标着 `×1.2 → 视觉 61.77×61.77`）⇒ uGUI 的推进量是
        /// `childSize × scaleFactor`（`51.47×1.2`），而**组内居中**的起始偏移又按**乘过缩放**的 requiredSpace 折半
        /// ⇒ 文字框净位移 = `51.47 × (1.2 − 1) ÷ 2` = **+5.15**（左沿 938.55 → 943.70、右沿同比 +5.15）。</summary>
        const float PdL = 833.20f, PdT = 586.77f, PdR = 1084.64f, PdB = 638.24f;
        const float PdIcL = 887.08f, PdIcR = 938.55f, PdTxL = 943.70f, PdTxR = 1035.92f;
        const float PdPx = 40f, PdAutoMin = 13.46f;
        /// <summary>`Generic Close Button Green`（75×75 圆底）+ `Icon`（`40k_bt_close` 175×174）。</summary>
        const float CbL = 1358.30f, CbT = 362.50f, CbR = 1433.30f, CbB = 437.50f;
        const float CbIcL = 1367.62f, CbIcT = 372.75f, CbIcR = 1423.98f, CbIcB = 427.25f;
        /// <summary>🔴 **2026-10-18（A1053）**：关窗钮那颗 `Icon` 子件**自己的** `m_RaycastPadding`
        /// （原版实读 `(-20)⁴`；L,B,R,T · **负 = 外扩**）⇒ 命中区 = 子件矩形（`CbIcL..CbIcB` = 56.36×54.50）
        /// 外扩 20 = **96.37 × 94.50**（⛔ 不是根矩形 `CbL..CbB` 的 75×75）。
        /// 算式只走 `MenuDraw.PaddedRect`；口径 → `普查_全仓命中区与关闭键族.md` §〇-1。</summary>
        static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);
        const string ArtRoundBtn = "UI_Button_Round_background", ArtCloseIcon = "40k_bt_close";

        /// <summary>改名长度上限 = **25**（原版 `ChangeNameWindow.ValidateInput`：`if (0x18 &lt; len) text =
        /// Substring(0, 0x19)` —— `0x19` = **25** ⇒ 实际最长 25 个字符）。
        /// 🔴 **2026-10-24（E12 · P1-8）就地订正（铁律 5）**：这里原写「**我们挑的 24**（原版在
        /// `TMP_InputField.m_CharacterLimit`，本地没取到）」—— **判据其实一直在**（就是上面那条
        /// `ChangeNameWindow__ValidateInput.c`），24 是我们早先的猜测。`E12` 起按反编译取 25。
        /// ⚠️ **`Net/NetProtocol.cs:324-328` 的名字上限还是 24**（那份不在本批白名单里）⇒ 25 字的名字
        /// 过网时会被截成 24 —— 已记进本批报告，等那份改成 25 才真正一致。</summary>
        public const int MaxNameLen = 25;
        /// <summary>改名最小长度 = **3**（同一条 `ValidateInput`：`if (len &lt; 3) interactable = false`）。</summary>
        public const int MinNameLen = 3;

        // ============================================================ 空态串（逐类见文件头 ⓐ/ⓑ/ⓒ）
        /// <summary>ⓐ 空态串：`'-'`（原版 `Player Level Text` 自己用的；⚠️ **2026-10-26 起我们这一格不再用它** —— 等级改由 `CardTierConfig` 算，见 `PlayerLevelText`）。</summary>
        public const string Dash = "-";
        /// <summary>ⓐ 空态串：`'------'`（原版 `Current Rank` 的 `Individual rating value` 自己用的）。
        /// 其余几格原版写的是示例数字（`'4879'` / `'32'` / `'16'`）⇒ 我们**沿用同一个空态串**（我们的选择）。</summary>
        public const string Dash6 = "------";
        /// <summary>ⓑ 占位串（照抄预制体）。`Player Name` 有本地数据，不用它。</summary>
        public const string PlaceholderName = "Player Name", PlaceholderTitle = "Player Title",
                                   PlaceholderAlliance = "Alliance Name";
        /// <summary>ⓒ **旧口径（已废弃，留着是为了让下一个会话看懂历史）**：段位名原来留空串
        /// （预制体写的是示例 `'Division V'`）。🔴 **2026-10-24（`E10`）已改**：段位名走官方词条
        /// `Ranked/Division/&lt;演示号&gt;`（见 `BuildRanking` 的 `_rankDivisionName` 与 `DivisionText` 那一格的注释）；
        /// 评分/封印/里程碑那些**仍然是服务器数据**，照样留空/不画。</summary>
        // （`DivisionEmpty` 常量随那条旧口径一起删掉了 —— 别再加回来：段位名现在有唯一来源。）
        /// <summary>`PlayerId` 那一行 —— 标签走官方词条 `PlayerProfile/PlayerIdDisplay`（`Player id: {0}` / `玩家ID：{0}`），
        /// 值 = `ProfileData.LocalPlayerId`：🔶 自己设计（非原版）**离线本地 ID**（`LOCAL-` + 12 位 Crockford Base32；
        /// **不是 PlayFabId** —— 原版这一格是服务器下发的那一串，本仓离线没有那条账户域，⛔ 不伪造官方账户 id）。
        /// 🆕 **2026-10-24（E12 · P0-3）**：原来是写死的英文常量 `"Player id: -"` ⇒ 中文档下仍印英文（用户点名）；
        /// ⚠️ 从 `const` 改成 `static` 属性只影响读取点 —— `Editor/MainMenuScene.cs` 那句 `ProfileTab.IdLine` 照样编译，且比的是**同一个动态值**。</summary>
        public static string IdLine { get { return string.Format(Loc.T("PlayerProfile/PlayerIdDisplay"), ProfileData.LocalPlayerId); } }
        /// <summary>`Consecutive login days` 那一行（同上；原版串是 `'Consecutive login days: 312 days'`）。</summary>
        public const string LoginLine = "Consecutive login days: -";
        /// <summary>`Invite to alliance` 的文案（原版由 `HasBeenInvited` 在两句话里二选一，§A.1）。</summary>
        public const string InviteLabel = "Invite to Alliance";
        public const string LeaderboardLabel = "Leaderboard", LegendaryPointsLabel = "Legendary Points";
        /// <summary>「传奇点数」的词条键（🆕 2026-10-24 E12 · P0-3）：官方 `PlayerProfile/LegendaryRank` =
        /// `Legendary Points` / `传奇点数` —— 与 prefab 那颗 TMP 的 `m_text` 逐字相同，故判据成立。
        /// 两处用它：`Highest Rank` 卡里那一行（`BuildLegendaryPointsRow`）与隐藏的传奇卡
        /// （`BuildLegendaryCard`，结构照建、出厂关）。</summary>
        public const string LegendaryRankTerm = "PlayerProfile/LegendaryRank";
        /// <summary>奖杯行底下那行文案（`Victories text`，装的其实是 `Trophies`）的词条键。
        /// 🆕 2026-10-24（E12 · P0-3）：官方 `PlayerProfile/Trophies` = `Trophies` / `奖杯`；原来写死英文。</summary>
        public const string TrophiesTerm = "PlayerProfile/Trophies";
        /// <summary>`Player Level Text` 的值 —— ⚠️ 2026-10-26 订正（铁律 5）：原文「照抄原版预制体自己的空态串 `'-'`」**已过期**（原版 prefab 仍写 `-`，但值由服务器下发；用户当日裁定 (b)「算式照原版、4 个标量自拟」⇒ 改成我们自己算的等级）⇒ 转发 `CardTierConfig`，与顶栏**同一个口**。原文保留以免被误读成「原版也用 `-`」。</summary>
        public static string PlayerLevelText { get { return CardTierConfig.PlayerLevelText; } }

        /// <summary>`Events/*/Level` 那一行的词条 —— **逐格不同**（参考图 `账户-个人资料参考图.png`）：
        /// 战将格印 **胜利数**（`胜利 : 487`）、锻造厂与战役两格印 **等级**（`等级 : 32` / `等级 : 9`）。
        /// 值本地没有（服务器/活动数据）⇒ 按全页既定的空态口径取 `-`（同 `Player id: -`）。</summary>
        public const string EvLevelTermWarlord = "PlayerProfile/VictoriesDisplay";
        public const string EvLevelTermOther = "PlayerProfile/LevelDisplay";

        /// <summary>官方词条 or 英文兜底。⚠️ `Loc.T` 缺键时**返回键名本身**（不是空串）⇒ 直接上屏会印
        /// `PlayerProfile/…` 这种串。3 档顺序 = 手写 `Table` → 数据面 bulk → 官方全表，这里取不到才用兜底。
        /// 同族先例 = `PlayerProfileWindow.TabLabel`。</summary>
        protected static string TermOr(string key, string fallback)
        {
            string v = Loc.T(key);
            return string.IsNullOrEmpty(v) || v == key ? fallback : v;
        }

        // ============================================================ 建的
        Transform _nameWin;      // `ChooseNameWindow`（出厂关）
        Label _nameField;        // 输入框里的字
        Label _playerName;       // `Player Name`（改名后要刷它）
        Label _playerTitle;      // `Player Title`（without-Alliance 那一棵 = 出厂 ON 的那一棵）
        Label _playerTitleWa;    // `Player Title`（with-Alliance 那一棵，出厂 F —— 一并刷，切到那份时才不是旧值）
        ImageQuad _avatarArt;    // `Player Info` 的立绘
        Label _avatarNameLabel;  // （出厂 F 的那行名；留引用备查）
        /// <summary>两张排名卡 `RankTitleBG/DivisionText` 印的段位名（= 官方词条 `Ranked/Division/<演示号>`，
        /// 由 `BuildRanking` 算**一次**、两张卡共用 —— 同一件事不留第二份算法）。</summary>
        string _rankDivisionName;

        // ============================================================ 🆕 会话445 · SHELL-D4-011：排名卡运行期布局读口
        // 原版 `DivisionImageDisplay.Initialize` 只 set_sprite；几何全部来自 Content 的 VerticalLayoutGroup 运行期压缩
        // （取证 `取证/会话440/D4_p2/原版P2静态取证.md` §A.1–A.3）。公式/输入表/出处全部收口在 `Shell/ProfileRankLayout.cs`。
        // 这两个快照 = `BuildRanking` 这一拍真正落进节点的矩形（自检读它 + 量实节点双边核对；⛔ 不再有 `DivArtSideRatio`）。
        public ProfileRankLayout CurrentRankLayout { get; private set; }
        public ProfileRankLayout HighestRankLayout { get; private set; }
        /// <summary>本拍画成功的段位大图名（`null` = 一张都没画成；E10 读口）。</summary>
        public string DivisionArtUsed { get; private set; }
        /// <summary>本拍画成功的段位大图张数（两卡各一次 ⇒ 正常 = 2；E10 读口）。</summary>
        public int DivisionArtDrawn { get; private set; }
        /// <summary>本拍 BuildRanking 实际采用的段位号（= 读 `PlayerRankDisplay.Current`；生产默认 7 传奇；自检经同一 hook 注入）。</summary>
        public int RankDivisionUsed { get; private set; }

        static int? _rankDivisionOverrideForTest;
        /// <summary>🔶 仅 Editor 自检兼容门面：把测试段位号装进统一来源 hook <see cref="PlayerRankDisplay.Provider"/>，
        /// 从而把同一套节点真实重建成非传奇支（例：4 ⇒ 04-Admiral）。生产默认 `null` ⇒ 不安装覆盖、走内置来源恒 7 传奇。
        /// <para>⚠️ 产品路径（<see cref="BuildRanking"/>）只读 `PlayerRankDisplay.Current`，⛔ 不读本字段；
        /// 赋 `null` 会调 `PlayerRankDisplay.UseDefault()` 还原默认 7。测试须在 `finally` 里还原并重 `Setup()`。</para></summary>
        public static int? RankDivisionOverrideForTest
        {
            get { return _rankDivisionOverrideForTest; }
            set
            {
                _rankDivisionOverrideForTest = value;
                if (value.HasValue) { int v = value.Value; PlayerRankDisplay.Provider = () => v; }
                else PlayerRankDisplay.UseDefault();
            }
        }

        /// <summary>改名窗开着没有（自检用）。</summary>
        public bool NameWindowOpen { get { return _nameWin != null && _nameWin.gameObject.activeSelf; } }

        protected override void Build()
        {
            EnsureLocalDefaultTitle();      // 🆕 `U2` V1（见方法 doc）
            BuildTopRow();
            BuildPlayerInfo();
            BuildRanking();
            BuildEvents();
            BuildNameWindow();
            RefreshIdentity();
        }

        // ============================================================ 🆕 2026-10-24（`U2` V1）：头衔空态兜底
        //
        // 🔴 **现象**（`资料/普查产出_1024c/U2_账户窗多余按钮复查.md` §5·2 V1）：没装备称号时
        //    `Title` 页左栏**只剩一颗「选择」钮** —— 上方徽记 + 橙色称号名整片空。
        // 🔴 **原版为什么没有这个空态**：开局那条已装备称号是**服务器**下发的
        //    （`PlayerDataManager.get_PlayerTitle`），所以我们这边是「本地缺数据」造出来的假空态。
        // ⇒ **本地兜底**：没装备过 ⇒ 默认装备**清单第 1 条**（用已有数据、⛔ 不编占位文案）。
        //    `Title.Tab.OnOpen` 本来就用 `PreviewIndex = ProfileData.TitleIndex` ⇒ 数据一到位，左栏自然有东西。
        //
        // ⚠️ **落点说明**：本条最自然的位置是 `Shell/ProfileData.cs`（`_titleIndex` 初值）或
        //    `Shell/TitleTab.cs`（`OnOpen` 那一支）—— **这两个文件都不在本批白名单**（另有代理占着）。
        //    退而求其次放在**本窗第 1 页的 Build** 里：`PlayerProfileWindow.BuildPages` 按 `i` 升序
        //    `Setup()` 六页，本页是 i=0 ⇒ 一定**早于** `TitleTab.Build`（i=2）跑，那一页读到的就是兜底值。
        // ⚠️ ⛔ **不是「为了截图好看」**（`Editor/MainMenuScene.cs` 8144 那条注释担心的是那种）；
        //    这是**复刻原版的开局状态**：原版玩家一进游戏就有已装备称号。
        // ⚠️ 已有装备（`0 ≤ TitleIndex < Count`）⇒ **一个字节都不动**；清单为空 ⇒ **出声**（判据/数据不足）。

        /// <summary>没装备过（`TitleIndex &lt; 0`）且清单非空 ⇒ 默认装备**原版 starterTitleId「招募」**（会话445 D4-006；旧档已有合法下标不动）。
        /// <returns>`true` = 这次真的兜了底；`false` = 已经有装备 / 清单为空（什么都没改）。</returns>
        /// <para>⚠️ 写 `ProfileData.TitleIndex` 会走它的 setter（正常游戏里落 `profile.json`；批处理不写盘 ——
        /// 见 `ProfileData` 的「本地存档」那一节）。</para></summary>
        public static bool EnsureLocalDefaultTitle()
        {
            var list = ProfileData.Titles;
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[Profile] 头衔清单为空 ⇒ **给不出**本地默认装备项（判据/数据不足："
                               + "`Resources/profile_cosmetics.json` 没读进来？）—— 头衔页会停在空态");
                return false;
            }
            int cur = ProfileData.TitleIndex;
            if (cur >= 0 && cur < list.Count) return false;          // 已经装备着（含旧档旧默认）⇒ 不碰
            // 会话445 D4-006 用户拍板：新档默认照原版 starterTitleId「招募」；旧档已有合法下标原样保留
            int defIdx = ProfileData.IndexOfTitleId(ProfileData.StarterTitleId);
            if (defIdx < 0) { Debug.LogWarning("[Profile] 缺原版初始头衔 StarterTitleId ⇒ 回退清单第 1 条（出声，非原版默认）"); defIdx = 0; }
            ProfileData.TitleIndex = defIdx;
            Debug.Log("[Profile] 头衔新档默认（原版 starterTitleId）：没装备过 ⇒ 默认装备「"
                    + list[defIdx].Name + "」（规范下标 " + defIdx + "）；旧档既有下标不覆盖");
            return true;
        }

        /// <summary>每次切到本页时重读「我是谁」（原版 `OnOpen → Initialize`）：名字可能刚被改名窗改过、
        /// 头像可能刚在 `Avatar` 页换过、**称号可能刚在 `Title` 页装备过** ⇒ 三处都要重读。</summary>
        public override void OnOpen() { RefreshIdentity(); }

        // ============================================================ 1) 顶部三件

        void BuildTopRow()
        {
            // `PlayerId`：点它 = 复制 Player ID（原版 `GUIUtility.set_systemCopyBuffer(PlayfabId)` + 一条白档提示，§B.2；🔶 本仓离线改拷离线本地 ID `ProfileData.LocalPlayerId`，不是 PlayFabId）
            var pid = Node("PlayerId", new PxRect(PidL, PidT, PidR, PidB));
            Rect(pid, ArtCopyIcon, new PxRect(PidIcL, PidIcT, PidIcR, PidIcB), "Image", L_Art, null, true);
            // 🔴 **2026-10-07（A62 子表 A · A1）**：原版 `playerIdText` 是 **`折行=0`**
            //   （判据 = `md "Player Profile Window" --depth 25 --md`），而 `SetAutoFitBox` 内部**无条件开折行**
            //   ⇒ 显式关掉。⚠️ 关完会**重排**（`Label.SetWrapping` → `ForceRelayout`，A205）⇒ 左对齐按新宽度再算一次。
            var pidTx = new PxRect(PidTxL, PidT, PidTxR, PidB);
            // 🔴 **A406（2026-10-12）逐站实读**：`Profile Tab/PlayerId/playerIdText` 原版
            //   `m_fontSizeMax = 32.0`（= 标称）· `m_fontSizeBase = 35.0`。判据 =
            //   `python 工具/menu_dump.py bundle_menus_assets_all "Player Profile Window" --depth 25 --md`
            //   那一行的 `字号=32.0 基准=35.0 auto[10.0~32.0]`。
            var pidLb = Text(pid, IdLine, pidTx, Faded, "playerIdText",
                             PidPx, L_Text, autoFit: true, autoMinPx: PidAutoMin, alignLeft: true, wrap: false,
                             autoMaxPx: 32f, basePx: 35f, face: TmpFont.Face.LatinCardBody);
            if (pidLb != null) { pidLb.SetWrapping(false); MenuDraw.AlignLeft(pidLb, pidTx); }
            Hit(pid, "Hit", new PxRect(PidL, PidT, PidR, PidB), L_Hit, OnCopyPlayerId);

            // `Consecutive login days`（出厂 F · 查不到激活点）⇒ 建成后关（判据 §A.1）
            var cl = Node("Consecutive login days", new PxRect(ClL, ClT, ClR, ClB));
            // 🔴 **A406**：`Profile Tab/Consecutive login days/playerIdText` 原版
            //   `m_fontSizeMax = 30.0`（= 标称）· `m_fontSizeBase = 35.0`（同一条 dump 的那一行）。
            var lb = Text(cl, LoginLine, new PxRect(ClL, ClT, ClR, ClB), Faded, "playerIdText",
                          ClPx, L_Text, autoFit: true, autoMinPx: ClAutoMin, alignLeft: false, wrap: true,
                          autoMaxPx: 30f, basePx: 35f, face: TmpFont.Face.LatinCardBody);
            if (lb != null) MenuDraw.AlignRight(lb, new PxRect(ClL, ClT, ClR, ClB));   // 原版 Right/Middle
            cl.gameObject.SetActive(false);

            // `Invite to alliance`（出厂 T，但运行期在我们这种情况是 **F**）⇒ 建成后关（判据 §A.1）
            var iv = Node("Invite to alliance", new PxRect(IvL, IvT, IvR, IvB));
            Nine(iv, ArtBtnBg, new PxRect(IvL, IvT, IvR, IvB), BtnBorder, "Image", L_Frame, BtnBgTint);
            // `Button Outline`：`fillCenter=0`（**只画四边**，中间透空）
            Nine(iv, ArtBtnOutline, new PxRect(IvOutL, IvOutT, IvOutR, IvOutB), BtnBorder,
                 "Button Outline", L_Frame + 1, BtnOutlineTint, fillCenter: false);
            // 🔴 **A406**：`Profile Tab/Invite to alliance/Text` 原版
            //   `auto[18.0~**45.0**] 基准=36.0` ⇒ **上限 45.0**（我们原来把 `fontPx 29.45` 当上限 = 真错）·
            //   **base 36.0**。同一条 dump。
            Text(iv, InviteLabel, new PxRect(IvTxL, IvTxT, IvTxR, IvTxB), Color.white, "Text",
                 IvPx, L_Text2, autoFit: true, autoMinPx: IvAutoMin, alignLeft: false, wrap: true,
                 autoMaxPx: 45f, basePx: 36f, face: TmpFont.Face.LatinCardBody);
            iv.gameObject.SetActive(false);
        }

        // ============================================================ 2) `Player Info`

        void BuildPlayerInfo()
        {
            var info = Node("Player Info", new PxRect(PiL, PiT, PiR, PiB));

            // --- 头像（`Avatar Item Small`）---
            // 🔴 **2026-10-24（E18）**：`Image Container` 是**布局框**，底下三层各自按原版 `m_LocalScale`
            //   **绕布局框中心放大**：头像 ×2.0 · 框 ×1.25 · 高亮 ×1.9（判据与「为什么」→
            //   `Shell/AvatarTab.cs` 的 `ScaleImage` 常量注释；同族先例 `Editor/BattleScene.cs:24532`
            //   对**同一颗** `Avatar Item Small` 也是 `Border 1.25 / Image 2.0`）。
            //   ⚠️ 放大后头像会**溢出** `Image Container` 与 `Avatar Item Small`（原版也溢出；父链无遮罩）。
            var av = Node(info, "Avatar Item Small", new PxRect(AvL, AvT, AvR, AvB));
            var ic = Node(av, "Image Container", new PxRect(AvIcL, AvIcT, AvIcR, AvIcB));
            // `Highlight` 挂在 `Image Container` 下（照原版树）；出厂 T
            Rect(ic, "Player_Avatar_selected",
                 AvatarTab.ScaleAboutCenter(new PxRect(AvHlL, AvHlT, AvHlR, AvHlB), AvatarTab.ScaleHighlight),
                 "Highlight", L_Bg2, null, true);
            _avatarArt = CosmeticRect(ic, CurrentAvatarArt(),
                                      AvatarTab.ScaleAboutCenter(new PxRect(AvImL, AvImT, AvImR, AvImB),
                                                                 AvatarTab.ScaleImage),
                                      "Image", L_ArtOverFrame);
            _avatarBorder = Rect(ic, AvatarTab.BorderArtName(),
                 AvatarTab.ScaleAboutCenter(new PxRect(AvBdL, AvBdT, AvBdR, AvBdB), AvatarTab.ScaleBorder),
                 "Border", L_Frame, null, true);   // 会话447：留住引用 —— 头像页换边框后切回本页要重贴（见 RefreshIdentity）
            // 出厂 F 的那行名（`AvatarDisplay.avatarName` 只 set_text、从不 SetActive，§A.1）⇒ 建成后关
            // 🔴 **2026-10-07（A62 子表 A · A4 / 判据文件 §③「碰巧对」）**：原版 `Avatar Name` 是 **`折行=1`**，
            //   而我们原来**没显式声明**（靠 `SetAutoFitBox` 顺带打开 = 碰巧对）⇒ 补 `wrap: true` 把它钉死
            //   （哪天 `SetAutoFitBox` 不再有那个副作用，这里也不会静默回退成不折行）。
            // 🔴 **A406**：`Player Info/Avatar Item Small/Avatar Name` 原版
            //   `auto[12.0~36.0] 基准=36.0` ⇒ 上限 **36.0**（= 标称）· base **36.0**。
            _avatarNameLabel = Text(av, "", new PxRect(AvL, AvB, AvR, AvNmB), Color.white,
                                    "Avatar Name", 36f, L_Text2, autoFit: true, autoMinPx: 12f, alignLeft: false, wrap: true,
                                    autoMaxPx: 36f, basePx: 36f, face: TmpFont.Face.LatinCardBody);
            if (_avatarNameLabel != null) _avatarNameLabel.gameObject.SetActive(false);
            // `Raycast Target` 是**透明命中区**（色 (1,1,1,0)）⇒ 我们用 Hit 表达同一件事
            // 🆕 2026-10-24（E12 · P0-4）：点它 = 切到 `Avatar` 页（原版 `ProfileTab.<Start>b__9_0`）
            Hit(info, "AvatarHit", new PxRect(AvHitL, AvHitT, AvHitR, AvHitB), L_Hit, GoToAvatarTab);

            BuildInfoSectionWithAlliance(info);
            BuildInfoSectionWithoutAlliance(info);

            // --- `Player Level`（圆底 + 数字）---
            var lv = Node(info, "Player Level", new PxRect(PlL, PlT, PlR, PlB));
            Rect(lv, ArtRoundBtn, new PxRect(PlL, PlT, PlR, PlB), "Image", L_Art);
            // 🔴 **A406**：`Player Info/Player Level/Player Level Text` 原版
            //   `字号=37.2 基准=**36.88999938964844** auto[18.0~37.2]` ⇒ 上限 37.2（= 标称）· base **36.89**。
            // 🆕 2026-10-26（批次 4 · F7 · 任务 ④）：留住这颗字 —— 升级后 `RefreshIdentity` 要重写它。
            _levelLabel = Text(lv, PlayerLevelText, new PxRect(PltL, PltT, PltR, PltB), Color.white, "Player Level Text",
                 PltPx, L_Text2, autoFit: true, autoMinPx: PltAutoMin, alignLeft: false, wrap: true,
                 autoMaxPx: 37.2f, basePx: 36.88999938964844f, face: TmpFont.Face.LatinCardBody);
        }

        /// <summary>`Info Section with Alliance`（**出厂 F**）。原版 `ProfileTab.changeNameButton` 指的**就是**
        /// 这一份的 `Edit Name Button`（§A.1 那条容易踩的②）—— 我们照原版把它建在这里，但**不给它加语义**
        /// （那个字段全类没人读，判据 ⑤）。</summary>
        void BuildInfoSectionWithAlliance(Transform info)
        {
            var sec = Node(info, "Info Section with Alliance", new PxRect(IwaL, InsT, IwaR, InsB));
            var nth = Node(sec, "Name and Title Holder", new PxRect(NhL, NthT, NhR, NthB));
            // ⚠️ 这一份的 `Name and Title Holder` 是 **HorizontalLayoutGroup [unk]**（§A.2 末：主轴算不准）
            //    ⇒ 子件的 x **不照抄**（那张表里 `Player Name` 的宽是 0.00），只用 x 独立可信的这两件。
            var enb = Node(nth, "Edit Name Button", new PxRect(EnbL, EnbT, EnbR, EnbB));
            Nine(enb, ArtBtnBg, new PxRect(EnbL, EnbT, EnbR, EnbB), BtnBorder, "Image", L_Frame, BtnBgTint);
            Nine(enb, ArtBtnOutline, new PxRect(EnoOutL, EnbT, EnoOutR, EnbB), BtnBorder,
                 "Button Outline", L_Frame + 1, BtnOutlineTint, fillCenter: false);
            Rect(enb, ArtEditIcon, new PxRect(EnbL, EnbT, EnbR, EnbB), "Icon", L_Text, null, true);
            // 🔴 **2026-10-07（A62 子表 A · A6/A7）**：原版这两件都是 **`折行=0`**（判据 = `md "Player Profile Window" --depth 25 --md`
            //   · `Profile Tab > Info Section … > Player Name / Player Title`）⇒ `SetAutoFitBox` 之后显式关掉；
            //   关完重排（A205）⇒ 左对齐按新宽度再算一次。
            // 🔴 **A406**：`Info Section with Alliance/Name and Title Holder/Player Name` 原版
            //   `auto[23.0~**45.0**] 基准=35.0` ⇒ 上限 **45.0**（我们原来把 `fontPx 38.6` 当上限）· base 35.0。
            var iwaNameR = new PxRect(PnL, PnT, PnR, PnB);
            // 🔴 **A1024③（2026-10-17）换面**：`Player Profile Window` 里 `Player Name` / `Player Title` /
            //    `Alliance Name` / `ArmyName` / `DivisionText` / `Title`（Current|Highest Rank、Events 小节头）/
            //    `legendary title` 的 `m_fontAsset` = **`Asar-Regular SDF`** ⇒ `LatinUi`；其余（`playerIdText` /
            //    `Player Level Text` / `Individual rating value` / `Victories *` / `Level` / `Timer` / 按钮与输入框）
            //    全是 **Pragati** ⇒ `LatinCardBody`。判据 = `menu_dump … "Player Profile Window" --depth 30`
            //    逐颗现读（⚠️ 同名不同字：`Avatar Name` 在本页 `Avatar Item Small` 下是 **Pragati**，
            //    只有 Avatar/Title 页的**大图**那颗才是 Asar —— 逐站判过，⛔ 别按名统一）。
            var iwaNameLb = Text(nth, PlaceholderName, iwaNameR, NameGold, "Player Name",
                                 PnPx, L_Text, autoFit: true, autoMinPx: PnAutoMin, alignLeft: true, wrap: false,
                                 autoMaxPx: 45f, basePx: 35f, face: TmpFont.Face.LatinUi);
            if (iwaNameLb != null) { iwaNameLb.SetWrapping(false); MenuDraw.AlignLeft(iwaNameLb, iwaNameR); }
            // 🆕 **2026-10-16（A712 阶段 2）**：纵向那一半 —— 原版 `…/Player Name`（fs38.6）
            //   = `对齐=Left/**Midline**`（判据 = 本文件 `本文件` 那一行 + `python 工具/menu_dump.py
            //   bundle_menus_assets_all "Player Profile Window" --depth 12 --md` 实读）。
            MenuDraw.SetVAlign(iwaNameLb, Label.VAlign.Midline, iwaNameR);
            // 🔴 **A406**：同树 `Player Title` 原版 `auto[20.0~35.0] 基准=35.0` ⇒ 上限 35（= 标称）· base 35.0。
            var iwaTitleR = new PxRect(PtL, PtT, PtR, PtB);
            // 🆕 **2026-10-22（P1）**：这一格原来印的是 prefab 的**占位串 `'Player Title'`** ——
            //   参考图（`账户-个人资料参考图.png`）那一行是**已装备的称号**（`复仇的兄弟`，与称号页「正在使用」同一条）。
            //   判据 = `PlayerProfileUIController` 有 `titleText` 字段 + `SetProfileTitle`（空串 ⇒ 整块关）；
            //   数据源 = `ProfileData.TitleName`（全工程唯一一份；称号页装备的就是它）。
            var iwaTitleLb = Text(nth, ProfileData.TitleName, iwaTitleR, Color.white, "Player Title",
                                  PtPx, L_Text2, autoFit: true, autoMinPx: PtAutoMin, alignLeft: true, wrap: false,
                                  autoMaxPx: 35f, basePx: 35f, face: TmpFont.Face.LatinUi);
            if (iwaTitleLb != null) { iwaTitleLb.SetWrapping(false); MenuDraw.AlignLeft(iwaTitleLb, iwaTitleR); }
            _playerTitleWa = iwaTitleLb;

            // `Alliance Info`（`ProfileAllianceDisplay`）—— 我们没有联盟 ⇒ 全部空态（ⓑ/ⓒ）
            var al = Node(sec, "Alliance Info", new PxRect(AlL, AlT, AlR, AlB));
            // 🔴 **A406**：`…/Alliance Info/Alliance Name` 原版
            //   `字号=31.8 基准=36.0 auto[23.0~**37.400001525878906**]` ⇒ 上限 **37.4**（我们原来拿 31.8 当上限）
            //   · base **36.0**。（全库同族两颗同值 —— 本页这一颗 + `Ranking Tab` 那一颗。）
            Text(al, PlaceholderAlliance, new PxRect(AlL, AlNmT, AlR, AlNmB), Color.white, "Alliance Name",
                 31.8f, L_Text, autoFit: true, autoMinPx: 23f, alignLeft: true, wrap: true,
                 autoMaxPx: 37.400001525878906f, basePx: 36f, face: TmpFont.Face.LatinUi);
            var rt = Node(al, "Alliance Rating Display", new PxRect(AlRtL, AlRtT, AlRtR, AlRtB));
            // `Secondary Icon`（出厂 F · 无 ratingIcon 时关）+ `Main Icon` + 数值
            var si = Rect(rt, ArtRankIcon, new PxRect(AlRtL, AlSicT, AlRtL + 44.4f, AlSicB), "Secondary Icon", L_Art, null, true);
            if (si != null) si.gameObject.SetActive(false);
            Rect(rt, ArtRankIcon, new PxRect(AlRtL, AlMicT, AlRtL + 49.31f, AlMicB), "Main Icon", L_Art, null, true);
            // 🔴 **A406**：`…/Alliance Rating Display/Individual rating value` 原版
            //   `字号=37.4 基准=**24.0** auto[18.0~**40.0**]` ⇒ 上限 **40.0**（我们原来拿 37.4 当上限）·
            //   base **24.0**（⚠️ 这一族的 base 不是 36，别按族统一填）。
            var alRt = Text(rt, Dash6, new PxRect(AlRtL + 49.31f, AlRtT, AlRtR, AlRtB), Color.white, "Individual rating value",
                 AlRtPx, L_Text, autoFit: true, autoMinPx: AlRtAutoMin, alignLeft: true, wrap: true,
                 autoMaxPx: 40f, basePx: 24f, face: TmpFont.Face.LatinCardBody); if (alRt != null) alRt.SetSmallScreenFontSizes(45f, 0f);   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：Player Profile Window `Profile Tab ▸ Info Section with Alliance ▸ Alliance Rating Display` = 45/0）
            sec.gameObject.SetActive(false);
        }

        /// <summary>`Info Section without Alliance`（**出厂 ON**）—— `Edit Name Button` 的命中接到改名窗上（判据 ③）。</summary>
        void BuildInfoSectionWithoutAlliance(Transform info)
        {
            var sec = Node(info, "Info Section without Alliance", new PxRect(InsL, InsT, InsR, InsB));
            var nth = Node(sec, "Name and Title Holder", new PxRect(NhL, NthT, NhR, NthB));
            var nh = Node(nth, "NameHolder", new PxRect(NhL, NthT, NhR, NthB));

            var enb = Node(nh, "Edit Name Button", new PxRect(EnbL, EnbT, EnbR, EnbB));
            Nine(enb, ArtBtnBg, new PxRect(EnbL, EnbT, EnbR, EnbB), BtnBorder, "Image", L_Frame, BtnBgTint);
            Nine(enb, ArtBtnOutline, new PxRect(EnoOutL, EnbT, EnoOutR, EnbB), BtnBorder,
                 "Button Outline", L_Frame + 1, BtnOutlineTint, fillCenter: false);
            Rect(enb, ArtEditIcon, new PxRect(EnbL, EnbT, EnbR, EnbB), "Icon", L_Text, null, true);
            Hit(nh, "EditNameHit", new PxRect(EnbL, EnbT, EnbR, EnbB), L_Hit, OpenNameWindow);

            // 🔴 **2026-10-07（A62 子表 A · A10/A11）**：原版 `Ranking Tab` 那份的 `Player Name` / `Player Title`
            //   也是 **`折行=0`**（同一条 dump 命令）⇒ 同上：显式关 + 重排后重做左对齐。
            // 🔴 **A406**：`Info Section without Alliance/Name and Title Holder/NameHolder/Player Name` 原版
            //   `auto[23.0~**45.0**] 基准=35.0` ⇒ 上限 **45.0**（我们原来拿 38.6 当上限）· base 35.0。
            //   ⚠️ 与 with-Alliance 那一份**同为 45/35**（本页两棵同值）；但 `Ranking Tab` 那一棵也同值 —— 逐棵核过。
            var woNameR = new PxRect(PnL, PnT, PnR, PnB);
            _playerName = Text(nh, ProfileData.PlayerName, woNameR, NameGold, "Player Name",
                               PnPx, L_Text, autoFit: true, autoMinPx: PnAutoMin, alignLeft: true, wrap: false,
                               autoMaxPx: 45f, basePx: 35f, face: TmpFont.Face.LatinUi);
            if (_playerName != null) { _playerName.SetWrapping(false); MenuDraw.AlignLeft(_playerName, woNameR); }
            // 🆕 **2026-10-16（A712 阶段 2）**：同上（`without-Alliance` 那一棵的 `Player Name`，同一档）。
            MenuDraw.SetVAlign(_playerName, Label.VAlign.Midline, woNameR);
            // 🔴 **A406**：同树 `Player Title` 原版 `auto[20.0~35.0] 基准=35.0` ⇒ 上限 35 · base 35.0。
            var woTitleR = new PxRect(PtL, PtT, PtR, PtB);
            // 🆕 **2026-10-22（P1）**：同上面 with-Alliance 那一棵 —— 印**已装备的称号**（`ProfileData.TitleName`），
            //   不再印 prefab 占位串 `'Player Title'`（参考图那一行就是称号）。
            var woTitleLb = Text(nth, ProfileData.TitleName, woTitleR, Color.white, "Player Title",
                                 PtPx, L_Text2, autoFit: true, autoMinPx: PtAutoMin, alignLeft: true, wrap: false,
                                 autoMaxPx: 35f, basePx: 35f, face: TmpFont.Face.LatinUi);
            if (woTitleLb != null) { woTitleLb.SetWrapping(false); MenuDraw.AlignLeft(woTitleLb, woTitleR); }
            _playerTitle = woTitleLb;
        }

        // ============================================================ 3) `Ranking`

        void BuildRanking()
        {
            var rk = Node("Ranking", new PxRect(RkL, RkT, RkR, RkB));

            // 会话445 · SHELL-D4-011：两张排名卡改按原版**运行期 VerticalLayoutGroup** 落节点（公式/输入表见 `Shell/ProfileRankLayout.cs`）。
            // 🔴 会话450 · 用户拍板：段位号只读唯一显示来源 `PlayerRankDisplay.Current`（生产默认恒传奇 7；Current/Highest
            //   两卡共用这一个号；以后接真实只换 `PlayerRankDisplay.Provider`）。⛔ 这里不再直接读演示常量或测试字段；
            //   自检的非传奇支也经同一 hook（`RankDivisionOverrideForTest` 只是把测试值装进 hook 的兼容门面）。
            int divNo = PlayerRankDisplay.Current;
            RankDivisionUsed = divNo;
            _rankDivisionName = RankedDivisionInfo.DivisionName(divNo);
            string artName = RankedDivisionInfo.DivisionArtName(divNo);
            // 原版 `RankingDisplay.Initialize`：`division` 是 `RankedDivisionV2` 且 `IsLegendary=true`（7=07-Legend）⇒ 另一支：
            // 两卡 MainRating/Global Rating ON、Mission Milestones 封印 OFF。⛔ 不能再「画传奇图却按非传奇 displaySeals 摆」。
            bool legendary = ProfileRankLayout.IsLegendaryDivision(divNo);
            DivisionArtDrawn = 0; DivisionArtUsed = null;   // 重进 `Build` 时计数从 0 起（自检读口不能累加）
            CurrentRankLayout = ProfileRankLayout.ComputeCurrent(legendary);
            HighestRankLayout = ProfileRankLayout.ComputeHighest(legendary);

            // 🆕 会话453（N-07a · 🔶 自己设计（非原版））：两卡的 `Global Rating` 不再恒留空 —— 本机本地排位账本有正分对局时
            //   显示账本分（资料页与模式无关 ⇒ 规则 = classic/fast 里 wins+losses>0 且 rating>0 的最高分，并列取经典；
            //   口径唯一一份 → `Shell/LocalLedgerRatingDisplay.cs`）。没有对局 ⇒ 仍回原空态串 `Dash6`（逐字不变）。
            //   ⛔ 不动段位名/大图、封印；也不写账本。
            //   🆕 会话453 N-07b：「传奇点数」格同时改成同一份本地账本结果的只读映射（🔶 自己设计（非原版），口径见
            //   `LegendaryPointsRuleNote` / `LegendaryPointsTextForTest`）：有候选 ⇒ 与 Global Rating 同一个分；无候选 ⇒ 空态 `0`。
            var localGlobalRating = LocalLedgerRatingDisplay.Resolve("资料页 ProfileTab");
            string globalRatingText = localGlobalRating.HasValue ? localGlobalRating.Text : Dash6;
            string legendaryPointsText = localGlobalRating.HasValue ? localGlobalRating.Text : LegendaryPointsValue;

            BuildRankCard(rk, true, legendary, CurrentRankLayout, artName, globalRatingText);
            var hrContent = BuildRankCard(rk, false, legendary, HighestRankLayout, artName, globalRatingText);

            // `Highest Rank` 里那两件「传奇点数」（`legendary title` + `Legendarey Counter`）在**两支都 ON**（`ProfileRankingSection`
            // 非传奇支只关独立的奖杯卡 `Legendary Display Profile`）；它们与外层同一轮 VLG 结果一起下移（旧实现钉作者态 ⇒ 压字约120px）。
            BuildLegendaryPointsRow(hrContent, HighestRankLayout, legendaryPointsText);

            // 独立的奖杯卡 `Legendary Display Profile`：只由 `ProfileRankingSection.Initialize` 的 SeasonPositions 分支决定，本地无数据 ⇒ 保持关。
            BuildLegendaryCard(rk);

            Debug.Log("[Profile] `Ranking`：段位号 " + divNo + " ← `PlayerRankDisplay.Current`（来源："
                    + PlayerRankDisplay.SourceLabel + "；" + (_rankDivisionName ?? "") + " · " + (artName ?? "<无图>")
                    + "）⇒ 原版 " + (legendary ? "**传奇支**（两卡 MainRating/Global Rating ON、封印 OFF）" : "**非传奇支**（Current 封印 ON/Global OFF；Highest MainRating OFF）")
                    + "；徽章/文字/footer 全按 Content 的 VLG 运行值落位（非作者态）；Global Rating = "
                    + (localGlobalRating.HasValue
                        ? "本地排位账本分 " + globalRatingText + "（" + localGlobalRating.SourceLabel + "；🔶 自己设计（非原版），非官方线上分）"
                        : "原空态串 `" + Dash6 + "`（本地排位账本没有可用的正分对局）")
                    + "；传奇点数 = " + (localGlobalRating.HasValue
                        ? "本地排位账本分 " + legendaryPointsText + "（" + localGlobalRating.SourceLabel
                          + "；🔶 自己设计（非原版）本地只读映射，与 Global Rating 同值；⚠️ 不是官方传奇点数公式/线上数据）"
                        : "空态串 `" + LegendaryPointsValue + "`（🔶 自己设计（非原版）：本地排位账本没有可用的正分对局 ⇒ 回落 0，不编数字；非官方传奇点数）")
                    + "。");
        }

        /// <summary>点 `Ranking/{Current,Highest} Rank/LeaderboardButton` ⇒ 开**经典榜**
        /// （`RankedClassicLeaderboardPopup Variant`）。
        /// <para>🔴 **判据如实标注**：原版这两颗钮**没有接线** —— `m_OnClick.m_Calls` 空，且全量反编译里
        /// `LeaderboardButton` 只有三处（`RankedEventWindow` / `RankedEventWindowV2` / `AlliancesEventScorePanel`，
        /// 全是**别处**的同名钮）；本页 `ProfileRankingSection.Initialize` 只 SetActive 那三个 display。
        /// ⇒ 动作**是我们按同名钮的用途挑的**（同 `Shell/RankedEventWindow.cs` 那颗 `LeaderboardButton` →
        /// `LeaderboardKindForMode`；本页没有模式上下文 ⇒ 取 **Classic**），⛔ 别写成「原版行为」。</para></summary>
        void OpenLeaderboard()
        {
            var mgr = Win != null ? Win.Manager : null;
            if (mgr == null)
            {
                Debug.LogWarning("[Profile] `LeaderboardButton`：拿不到 `WindowsManager` ⇒ 榜开不出来（不许静默）");
                return;
            }
            // 复用同一扇（同 `RankedEventWindow.OpenLeaderboard` 的口径：`OpenByRef` 命中就复用，⛔ 不叠窗）
            WindowsManager.OpenByRef(LeaderboardWindow.NameOf(LeaderboardKind.Classic),
                                     m => LeaderboardWindow.Create(m, LeaderboardKind.Classic));
            Debug.Log("[Profile] `LeaderboardButton` ⇒ 开 `" + LeaderboardWindow.NameOf(LeaderboardKind.Classic) + "`"
                    + "（⚠️ 动作是我们的判断：原版这两颗无接线，见本方法 doc）");
        }

        /// <summary>一张 `RankingDisplay` 卡（`Current Rank` / `Highest Rank` 同构）—— 会话445 · SHELL-D4-011 改按
        /// **原版运行期布局快照** <paramref name="lay"/> 落节点，不再吃作者态坐标。
        /// <para>分支判据 = 原版 `RankingDisplay.Initialize`（OI `RankingDisplay.cs:24-212` / OG `RankingDisplay__Initialize.c`；
        /// 取证 §A.1.2）：V2 传奇 ⇒ 两卡 `MainRating` ON、`Global Rating` ON、`Mission Milestones Progress` OFF；
        /// V2 非传奇 ⇒ Current `MainRating`/封印 ON、`Global Rating` OFF；Highest `MainRating` OFF、封印 OFF。
        /// 非传奇 Highest 仍会建 `MainRating`/`Global`/`Mission Milestones Progress` 节点（原版 prefab 里也在），只是 `activeSelf=false`。</para>
        /// <para>跑起来的值（1920×1080 design px）：Current 徽章绘方图 347.958 中心(562.041,597.088)、footer y736.271..829.129；
        /// Highest 非传奇徽章 284.480 中心(955.831,559.556)、footer 空高32.620、legendary title y710.710..741.696；
        /// Highest 传奇徽章 249.536 中心(955.831,544.685)、footer y648.658..711.619、legendary title y711.619..742.484。
        /// <see cref="ProfileRankLayout"/> 的「改坏法」列出回退旧 0.72/作者态时哪条断言会红。</para>
        /// <param name="globalRatingText">`Global Rating/Individual rating value` 的上屏文本：本机本地排位账本有正分对局时是账本分
        /// （🔶 自己设计，规则见 `LocalLedgerRatingDisplay`），否则是原空态串 `Dash6`。两卡共用同一份（`BuildRanking` 算一次）。</param>
        /// <returns>`Content` 那棵（给 `Highest Rank` 再挂「传奇点数」两件用）。</returns></summary>
        Transform BuildRankCard(Transform parent, bool isCurrent, bool legendary, ProfileRankLayout lay, string artName, string globalRatingText)
        {
            string name = isCurrent ? "Current Rank" : "Highest Rank";
            float l = isCurrent ? CrL : HrL, t = isCurrent ? CrT : CrT, r = isCurrent ? CrR : HrR, b = CrB;
            string title = isCurrent ? TermOr(RankTermCurrent, "Current Rank") : TermOr(RankTermHighest, "Highest Rank");
            float dvPx = isCurrent ? DvPx : DvPxHighest;
            string cardArt = isCurrent ? ArtCardRedSimple : ArtCardRed;
            Vector4 cardBorder = isCurrent ? RedSimpleBorder : RedBorder;

            var card = Node(parent, name, new PxRect(l, t, r, b));
            Nine(card, cardArt, new PxRect(l, t, r, b), cardBorder, "Generic Window Red Background Small", L_Bg);

            // `LeaderboardButton`（出厂 **F** · 全包反查无字段引用；两棵同 y=189.56..242.79 各自水平居中，保持原样不激活）。
            float lbCx = (l + r) * 0.5f;
            var lbR = new PxRect(lbCx - 290.9464f * 0.5f, 189.56f, lbCx + 290.9464f * 0.5f, 242.79f);
            var lb = Node(card, "LeaderboardButton", lbR);
            var lbBg = Nine(lb, ArtMulligan, lbR, MulliganBorder, "Image", L_Frame);
            // 原版 `…/LeaderboardButton/Button Text`：auto[10~36] 基准12.0 · 折行0 · 白。A406 逐棵实读。
            var lbTxt = Text(lb, LeaderboardLabel, new PxRect(lbR.x1 + 13.33f, lbR.y1 + 5.22f, lbR.x2 - 14.27f, lbR.y2 - 5.21f),
                             Color.white, "Button Text", 36f, L_Text2, autoFit: true, autoMinPx: 10f, alignLeft: false, wrap: false,
                             autoMaxPx: 36f, basePx: 12f, face: TmpFont.Face.LatinCardBody);
            if (lbTxt != null) lbTxt.SetWrapping(false);
            // 原版这两颗按钮 `m_OnClick` 空、`m_IsActive=0`、点击音 `ButtonClick Positive`；命中先接经典榜、保持出厂关。
            var lbQ = lbBg != null ? lbBg.GetComponentInChildren<ImageQuad>() : null;
            Hit(lb, "Hit", lbR, L_Hit, OpenLeaderboard, lbQ, ArtMulligan, clickCue: WindowSounds.PositiveCue);
            lb.gameObject.SetActive(false);

            // `Content`：高 489.4792 / 466.2119（运行期 VLG 的 size）。矩形本身不被压缩，只决定子件怎么排。
            var ct = Node(card, "Content", new PxRect(lay.ContentLeft, lay.ContentTop, lay.ContentRight, lay.ContentBottom));

            // ---- Content/Title：VLG Lerp 后的高（Current 48.256 / Highest 非传奇48.218·传奇48.191），不再是作者态固定48.0 ----
            var ctTitle = Text(ct, title,
                               new PxRect(isCurrent ? CrTtL : HrTtL, lay.TitleTop, isCurrent ? CrTtR : HrTtR, lay.TitleTop + lay.TitleH),
                               RankInk, "Title", RkTitlePx, L_Title, autoFit: true, autoMinPx: RkTitleAutoMin, alignLeft: false, wrap: false,
                               autoMaxPx: 40f, basePx: 23f, face: TmpFont.Face.LatinUi);
            if (ctTitle != null) ctTitle.SetWrapping(false);

            // ---- Content/RankTitleBG：高随 VLG 压缩（Current 仍60；Highest 非传奇52.315 / 传奇52.031）· x 宽照 prefab（Highest 比卡宽）----
            float bgL = isCurrent ? CrBgL : HrBgL, bgR = isCurrent ? CrBgR : HrBgR;
            Rect(ct, ArtRankBg, new PxRect(bgL, lay.RankBgTop, bgR, lay.RankBgTop + lay.RankBgH), "RankTitleBG", L_Bg2,
                 new Color(1f, 1f, 1f, RankBgA));

            // ---- DivisionText：官方段位名；父 `RankTitleBG` 运行高只作居中基准（TMP 自身仍是 prefab 的 60 / 38.4 高）----
            // ⚠️ 结构差异（E10 已登记）：原版它是 `RankTitleBG/DivisionText`，复刻平铺在 `Content` 下（避免动 MainMenuScene 的树量法）。
            float dvW = 355.3932f, dvH = isCurrent ? 60f : 38.4f;
            float dvTop = lay.RankBgTop + (lay.RankBgH - dvH) * 0.5f;
            var ctDiv = Text(ct, _rankDivisionName,
                             new PxRect(lay.ContentCenterX - dvW * 0.5f, dvTop, lay.ContentCenterX + dvW * 0.5f, dvTop + dvH),
                             RankInk, "DivisionText", dvPx, L_Title, autoFit: true, autoMinPx: DvAutoMin, alignLeft: false, wrap: false,
                             autoMaxPx: 36f, basePx: 23f, face: TmpFont.Face.LatinUi);
            if (ctDiv != null) ctDiv.SetWrapping(false);

            // ---- Content/Timer（出厂 F · RankingDisplay.timerDisplay 只填内容、从不 SetActive）—— 结构照旧，整棵关 ----
            var tm = Node(ct, "Timer", new PxRect(lay.ContentLeft, lay.ContentBottom, lay.ContentRight, lay.ContentBottom));
            tm.gameObject.SetActive(false);
            var tmIc = new PxRect(lay.ContentLeft - 103.24f, lay.ContentBottom - 14.00f, lay.ContentLeft - 70.24f, lay.ContentBottom + 19.00f);
            Rect(tm, "WF_icon_clock", tmIc, "Timer Icon", L_Art);
            var tmTx = Text(tm, "", new PxRect(lay.ContentLeft - 64.40f, lay.ContentBottom - 25.45f, lay.ContentLeft + 103.24f, lay.ContentBottom + 30.45f),
                            Color.white, "Timer", 32f, L_Text, autoFit: true, autoMinPx: 18f, alignLeft: false, wrap: false,
                            autoMaxPx: 32f, basePx: 50f, face: TmpFont.Face.LatinCardBody);
            if (tmTx != null) { tmTx.SetWrapping(false); tmTx.SetSmallScreenFontSizes(38f, 10f); }   // B142-E74：Timer/Timer = 38/10

            // ---- Content/DivisionImage：布局框 = 宽390.9218 × VLG 压缩后的高 H（矩形不再零高）；绘制方图由 DrawDivisionArt 按 preserveAspect×scale 画 ----
            var di = Node(ct, "DivisionImage", new PxRect(lay.DivNodeLeft, lay.DivTop, lay.DivNodeRight, lay.DivTop + lay.DivH));
            // `RankImage`（罗马名次图）：原版只在「非传奇 V2 且 RankNumber 的 sprite 非空」时显示；本地名次号在服务器 ⇒ 两分支都关（E10 仍断）。
            var riCur = Node(di, "RankImage", new PxRect(lay.DivCenterX - 39f, lay.DivCenterY - 20f, lay.DivCenterX + 39f, lay.DivCenterY + 8f));
            riCur.gameObject.SetActive(false);
            DrawDivisionArt(di, lay, artName);

            // ---- Content/footer：**运行框**由 VLG 给出（Current h92.858 底829.129 不再越卡底；Highest 非传奇 h32.620 / 传奇 h62.961）----
            var ft = Node(ct, "footer", new PxRect(lay.FooterLeft, lay.FooterTop, lay.FooterRight, lay.FooterTop + lay.FooterH));
            // `Highest Faction Rating`（出厂 F · 全包无字段引用）⇒ 关；内部 Rating Text/value 照旧建（ShellScene 小屏字号表要能找到它）。
            float hfW = 355.4387f;
            var hfR = new PxRect(lay.ContentCenterX - hfW * 0.5f, lay.FooterTop, lay.ContentCenterX + hfW * 0.5f, lay.FooterTop + 39.7997f);
            var hf = Node(ft, "Highest Faction Rating", hfR);
            BuildHighestFactionRatingValue(hf, hfR);
            hf.gameObject.SetActive(false);

            // ---- footer/MainRating：位置由 footer 自己的 VLG 算（Current 顶对齐 footer 顶；Highest 传奇 MiddleCenter）----
            var mr = Node(ft, "MainRating", new PxRect(lay.MainRatingLeft, lay.MainRatingTop, lay.MainRatingRight, lay.MainRatingTop + lay.MainRatingH));

            // `Mission Milestones Progress`（挂在 MainRating 下）⚠️ 不论哪一支都建：原版 prefab 两卡都有它，
            // 可见性按 `displaySeals≠0 且非传奇`（只有非传奇 Current；传奇/Highest 用 SetActive(false) 关，不是不建）。
            var ms = Node(mr, "Mission Milestones Progress", new PxRect(lay.MsLeft, lay.MsTop, lay.MsRight, lay.MsBottom));
            var steps = Node(ms, "steps", new PxRect(lay.StepsLeft, lay.StepsTop, lay.StepsRight, lay.StepsBottom));
            for (int i = 0; i < lay.SealCount; i++)
            {
                // 🔶 自己设计（非原版颗数）：复刻兜底 4 颗 = `MainMenuRuntime.RankedSealFallbackCount`（原版 = 远端 TotalSeals，关服拿不到）。
                // 几何 = 原版 steps HLG 运行值：4×(prefW100) 压进被撑满的 MainRating 宽386.3734 ⇒ 每颗布局宽96.593；
                // 子件 Empty/Fill 铺满 step 局部框后 × RankedSealStep.m_LocalScale 1.3（prefab）⇒ 实绘框见 lay.SealDraw*。
                // 旧实现是作者态 48.2967 宽 + 整体加 dy（④ 无嵌套重排）—— 实拍 orig/09 的封印正是被撑大的大纹章，不是作者态小格。
                var sealR = new PxRect(lay.SealLeft[i], lay.SealTop[i], lay.SealRight[i], lay.SealBottom[i]);
                var seal = Node(steps, i == 0 ? "RankedSealStep" : "RankedSealStep (" + (i + 1) + ")", sealR);
                var dr = new PxRect(lay.SealDrawLeft[i], lay.SealDrawTop[i], lay.SealDrawRight[i], lay.SealDrawBottom[i]);
                // 队列 L_Art+i：原版同级按兄弟序后建者在上；复刻靠渲染队列分层 ⇒ 四颗相互重叠（中心距96.59 < 实绘宽125.57），必须分号且后一颗更大。
                Rect(seal, "Rank_Skull_Empty", dr, "Empty", L_Art + i, null, true);
            }
            ms.gameObject.SetActive(lay.SealsOn);

            // `Global Rating`（同样挂在 MainRating 下；原版父链 footer/MainRating/Global Rating）。非传奇 OFF；传奇 ON。
            var gl = Node(mr, "Global Rating", new PxRect(lay.GlobalLeft, lay.GlobalTop, lay.GlobalRight, lay.GlobalBottom));
            // `Secondary Icon`（出厂 F）+ `Main Icon`（60×57.356 Current / 60×45 Highest）+ 值。原版传奇支若活动带 RankingIcon 会换图，本地无 → 用通用段位图标。
            var gs = Rect(gl, ArtRankIcon, new PxRect(lay.GlobalIconLeft, lay.GlobalBottom, lay.GlobalIconLeft, lay.GlobalBottom), "Secondary Icon", L_Art, null, true);
            if (gs != null) gs.gameObject.SetActive(false);
            Rect(gl, ArtRankIcon, new PxRect(lay.GlobalIconLeft, lay.GlobalIconTop, lay.GlobalIconRight, lay.GlobalIconBottom), "Main Icon", L_Art, null, true);
            // 值：原版 `AllianceRatingDisplay.Initialize(points,…)` → 无活动事件时 `ratingText.text = points.ToString()`。
            // 🔶 会话453（N-07a · 自己设计，非原版）：本机本地排位账本有正分对局 ⇒ 印账本分（`globalRatingText`，规则只此一份 →
            //   `LocalLedgerRatingDisplay`）；没有对局 ⇒ 沿用 prefab 作者空态串 `------`（Dash6），逐字不变；⛔ 不编一个分数。
            //   非传奇支整块 Global Rating 被关 ⇒ 不再多画这行白破折号（可见性仍只由 lay.GlobalRatingOn 决定）。
            // A406：Current fs40 / Highest fs36.3（两卡作者态不同）；auto[18~40] 基准31.38；Left/Midline；两卡都吃小屏 45/0。
            float gvPx = isCurrent ? RvPx : 36.3f;
            var glLb = Text(gl, globalRatingText ?? Dash6, new PxRect(lay.GlobalValueLeft, lay.GlobalTop, lay.GlobalValueRight, lay.GlobalBottom), Color.white,
                            "Individual rating value", gvPx, L_Text, autoFit: true, autoMinPx: RvAutoMin, alignLeft: true, wrap: true,
                            autoMaxPx: 40f, basePx: 31.3799991607666f, face: TmpFont.Face.LatinCardBody);
            if (glLb != null) glLb.SetSmallScreenFontSizes(45f, 0f);   // B142-E74：Global Rating/Individual rating value = 45/0
            gl.gameObject.SetActive(lay.GlobalRatingOn);
            mr.gameObject.SetActive(lay.MainRatingOn);
            return ct;
        }

        /// <summary>把**段位大图**画进 `DivisionImage` 那一格（两张排名卡各调一次）—— 会话445 · SHELL-D4-011。
        /// <para>出处：原版 `DivisionImageDisplay.Initialize`（OI `DivisionImageDisplay.cs:17-56` / OG `.c:24-88`）**只 set_sprite**，
        /// 不写 rect/scale；高度来自 Content 的 VerticalLayoutGroup 压缩（取证 §A.1.3 / §A.3）。原版段位图 512²、PPU=50 ⇒
        /// preferredHeight=1024（取证 §A.2.4，`SP/Sprite/07-Legend.json`）。</para>
        /// <para>几何（全在 <see cref="ProfileRankLayout"/>）：`H = Lerp(0,1024,t)`；`Image preserveAspect` 把方图内接进
        /// `390.9218×H` ⇒ 局部绘方图=min(390.9218,H)（本处恒 H）；`DivisionImage.localScale` Current **1.25** / Highest **1.2**
        /// 绕 pivot(.5,.5) 放大 ⇒ **实绘方图** Current 347.958 · Highest 非传奇284.480 / 传奇249.536；中心=(Content 中线,
        /// DivisionImage 运行框中心)。⛔ 旧 `卡宽×0.72` 已删：那让 Current 306.186 又小又低、Highest 反常大小。</para>
        /// <para>⚠️ **不压暗**：两卡 `m_Color` 字段值 (1,1,1,1)（取证 §A.4 末）；传奇独立奖杯卡的 a=0.306 是那颗节点自己的值，别套来。</para>
        /// <para>⚠️ **队列**：复刻用 `Q + L_Bg2`(1) 自绘分层 —— 压在卡片红底(0)之上、footer 图标/文字(≥2/4)之下；
        /// 原版同一 Canvas 按兄弟序（DivisionImage 在 RankTitleBG 后、footer 前）。分层实现不同，结论（可读间隙）由几何保证，非队列撞号。</para></summary>
        void DrawDivisionArt(Transform di, ProfileRankLayout lay, string artName)
        {
            if (string.IsNullOrEmpty(artName))
            {
                Debug.LogWarning("[Profile] 段位大图**没画** —— `RankedDivisionInfo.DivisionArtName` 返回空（表长 "
                               + RankedDivisionInfo.DivisionArtCount + "）；⛔ 不拿别的段位顶替");
                return;
            }
            var tex = Art(artName);
            if (tex == null)
            {
                Debug.LogWarning("[Profile] 段位大图**没画** —— 图 `" + artName + "` 取不到"
                               + "（`Resources/Art/ui_menu/` 里没有？）；⛔ 不拿别的段位顶替");
                return;
            }
            float side = lay.DrawnSide;
            if (side <= 0f)
            {
                Debug.LogWarning("[Profile] 段位大图**没画** —— 运行期布局给出边长 " + side.ToString("F2") + " ≤ 0（Content 高过小？）");
                return;
            }
            var quadR = new PxRect(lay.DrawnLeft, lay.DrawnTop, lay.DrawnRight, lay.DrawnBottom);
            var q = MenuDraw.Rect(di, tex, quadR, "Image", Q + L_Bg2, null, true);
            if (q == null)
            {
                Debug.LogWarning("[Profile] 段位大图**没画** —— `MenuDraw.Rect` 返回 null（图 `" + artName + "`）");
                return;
            }
            DivisionArtUsed = artName;
            DivisionArtDrawn++;
            Debug.Log("[Profile] 段位大图：`" + artName + "` 按原版 VLG 运行值绘制 —— 布局框 H=" + lay.DivH.ToString("F3")
                    + " · localScale " + lay.DivScale.ToString("F2") + " ⇒ 实绘方图 " + side.ToString("F3")
                    + " · 中心(" + lay.DivCenterX.ToString("F3") + "," + lay.DivCenterY.ToString("F3") + ") · 绘框 ("
                    + quadR.x1.ToString("F2") + "," + quadR.y1.ToString("F2") + ")→(" + quadR.x2.ToString("F2") + "," + quadR.y2.ToString("F2") + ")");
        }

        /// <summary>`Highest Rank` 卡里的「传奇点数」那一行：`legendary title` + `Legendarey Counter`（+ 内含 `Rating Text`）。
        /// 会话445 · SHELL-D4-011：两者都是 Content 的 VLG **直接子件**，必须用同一轮 <paramref name="lay"/> 的运行矩形
        /// （取证 §A.3.3 / §A.3.4）。旧实现把它们钉在作者态 `y590.33..624.59 / 624.59..784.40`，同时徽章画到707.26
        /// ⇒ 「传奇点数」被徽章包住纵叠约120px。现在非传奇支 title y710.710..741.696 / Counter y741.696..784.402；
        /// 传奇支 title y711.619..742.484 / Counter y742.484..784.402（徽章不透明底约585屏，字顶约592屏，恢复间隙）。
        /// <para>⚠️ 原版拼写 `Legendarey`（a 不是 e）照抄节点名。`Rating Text` 的位置由 Counter 的 HLG 居中推出。</para>
        /// <para>🆕 会话453 · N-07b：显示值改由调用方传入 <paramref name="valueText"/>（🔶 自己设计（非原版）的本地只读映射：
        /// 本地排位账本有正分对局 ⇒ 该账本分，没有 ⇒ 空态 `"0"`；口径唯一一份 → <see cref="LegendaryPointsTextForTest"/> /
        /// <see cref="LegendaryPointsRuleNote"/>）。几何与节点名不变；这只是本地显示映射，不是官方传奇点数公式。</para></summary>
        void BuildLegendaryPointsRow(Transform content, ProfileRankLayout lay, string valueText)
        {
            if (content == null)
            {
                Debug.LogWarning("[Profile] `Highest Rank/Content` 没建出来 ⇒ 「传奇点数」那一行也建不了（不许静默）");
                return;
            }
            // 标题：官方词条 `PlayerProfile/LegendaryRank` = `Legendary Points` / `传奇点数`（prefab TMP 作者串逐字同）。
            var lgdR = new PxRect(HrLgL, lay.LegendTitleTop, HrLgL + lay.LegendTitleW, lay.LegendTitleTop + lay.LegendTitleH);
            var lgdLb = Text(content, TermOr(LegendaryRankTerm, LegendaryPointsLabel), lgdR, RankInk, "legendary title",
                             28f, L_Title, autoFit: true, autoMinPx: 18f, alignLeft: false, wrap: false,
                             autoMaxPx: 28f, basePx: 23f, face: TmpFont.Face.LatinUi);
            if (lgdLb != null) lgdLb.SetWrapping(false);

            // `Legendarey Counter`：原版节点自身挂 Image（`40K_main_rank_display`，guid a1a9cdeb…，315×64 PPU100，Simple+拉伸）
            // + HorizontalLayoutGroup(MiddleCenter)。旧注释称 sprite「未解出」是误判（取证 §A.4/A.5.2：d:/2 prefab 实读已解出），现照画底图。
            // 运行高被 VLG 压到 42.706（非传奇）/41.918（传奇），底图随之压扁（Image 拉伸到运行 rect）。
            var cnR = new PxRect(lay.CounterLeft, lay.CounterTop, lay.CounterRight, lay.CounterTop + lay.CounterH);
            ImageQuad cnQ = Rect(content, ArtRankBg, cnR, "Legendarey Counter", L_Art);
            if (cnQ == null)
                Debug.LogWarning("[Profile] `Highest Rank/Legendarey Counter` 的底图 `" + ArtRankBg + "` 取不到 ⇒ 只建容器节点（⛔ 不画白块）");
            Transform cn = cnQ != null ? cnQ.transform : Node(content, "Legendarey Counter", cnR);

            // Counter 的 HLG：MiddleCenter / spacing0 / forceExpand W,H=1 / controlW,H=0 ⇒ 唯一可见子件 Rating Text 在运行高内上下居中。
            var rtR = new PxRect(lay.CounterRatingLeft, lay.CounterRatingTop, lay.CounterRatingLeft + lay.CounterRatingW, lay.CounterRatingTop + lay.CounterRatingH);
            var rt = Node(cn, "Rating Text", rtR);
            // `Secondary Icon`（出厂 F · 无 ratingIcon）+ `Main Icon` + 值。
            var si = Rect(rt, ArtRankIcon, new PxRect(lay.CounterRatingLeft, lay.CounterRatingTop + lay.CounterRatingH, lay.CounterRatingLeft, lay.CounterRatingTop + lay.CounterRatingH), "Secondary Icon", L_Frame, null, true);
            if (si != null) si.gameObject.SetActive(false);
            // Main Icon：Rating Text 内部 HLG(controlW,H=1 / MiddleCenter) 运行位 —— 60×45 居中溢出上下各4.3546；旧实现钉在作者态 682..727。
            Rect(rt, ArtRankIcon,
                 new PxRect(lay.CounterIconLeft, lay.CounterIconTop, lay.CounterIconLeft + lay.CounterIconW, lay.CounterIconTop + lay.CounterIconH),
                 "Main Icon", L_Frame, null, true);
            // 值框左沿=图标右沿，垂直用 Rating Text 运行框（中心与 prefab 值框中心一致 18.1454）。prefab 示例串 '32' 不采用。
            // 会话453 · N-07b：显示值 = 调用方按本地排位账本算好的只读映射（有正分对局 ⇒ 该分；否则空态 "0"；🔶 自己设计（非原版））。
            string shownValue = string.IsNullOrEmpty(valueText) ? LegendaryPointsValue : valueText;
            float iconRight = lay.CounterIconLeft + lay.CounterIconW;
            var valR = new PxRect(iconRight, lay.CounterRatingTop, lay.CounterRatingLeft + lay.CounterRatingW, lay.CounterRatingTop + lay.CounterRatingH);
            var val = Text(rt, shownValue, valR, Color.white, "Individual rating value",
                           HrLcValPx, L_Text, autoFit: true, autoMinPx: HrLcValAutoMin, alignLeft: true, wrap: true,
                           autoMaxPx: 32f, basePx: 31.3799991607666f, face: TmpFont.Face.LatinCardBody);
            // 原版这一格 `Left/**Midline**`（dump 行），纵向另设；小屏 45/0（B142-E74）。
            MenuDraw.SetVAlign(val, Label.VAlign.Midline, valR);
            if (val != null) val.SetSmallScreenFontSizes(45f, 0f);
        }

        /// <summary>`Legendary Display Profile`（传奇支）—— **出厂 T，但与 `Highest Rank` 互斥**（判据 ②）。
        /// 我们没有段位数据 ⇒ 走非传奇支、**整卡关掉**；结构照预制体建（含三档奖杯行），供以后接线。</summary>
        void BuildLegendaryCard(Transform parent)
        {
            var card = Node(parent, "Legendary Display Profile", new PxRect(HrL, CrT, HrR, CrB));
            Nine(card, ArtCardRed, new PxRect(HrL, CrT, HrR, CrB), RedBorder,
                 "Generic Window Red Background Small", L_Bg);

            var ct = Node(card, "Content", new PxRect(LgCtL, LgCtT, LgCtR, LgCtB));
            // 🔴 **2026-10-24（`U2` V6）就地改挂点（铁律 5）**：
            //   改前 = `Node(ct, "DivisionImage", 槽)` + 自造子件 **`Body`** 上再挂那张 quad ——
            //   而原版**全树没有 `Body`** 这个节点：那张 `07-Legend` 的 `Image` **就长在 `DivisionImage`
            //   自己身上**（判据 → `资料/普查产出_0927/档案窗_Profile页.md` §A 第 119 行：
            //   `Legendary Display Profile/Content/DivisionImage` = `760.37,340.49 → 1151.30,671.45`
            //   （390.92×330.96）· 图 `07-Legend 512×512` · `Simple + preserveAspect` · 色 (1,1,1,**0.306**) · ppu=50）。
            //   ⇒ 现在**节点本身就是那颗 quad**（`MenuDraw.Rect` 的返回物直接当节点用 —— 同
            //   `PlayerProfileWindow.BuildCloseButton` 里那颗 `Generic Close Button Orange` 的先例：
            //   原版「图长在根节点自己身上」时，我们就把 quad 节点当那个节点）。
            // ⚠️ **尺寸也跟着归真**：`preserveAspect` 的语义是「**内接进 RectTransform**」，**与 ppu 无关**
            //   ⇒ 512² 方图内接进 390.92×330.96 = **330.96² 居中**（x 790.36..1121.32 · y 340.49..671.45）。
            //   改前画的是 **781.84²**（= `390.92 × 2`，理由是「ppu=50 ⇒ ×2」）—— 那个 ×2 只在
            //   `SetNativeSize` 那一档成立；`preserveAspect` 下**尺寸由框决定** ⇒ 那张图原来大了一倍多、
            //   还以屏心 **960** 居中（槽心其实是 **955.83**）。
            //   ⚠️ 本处**没有原版实拍可对**（传奇支整卡出厂关，见方法头）⇒ 判据 = uGUI
            //   `Image.PreserveSpriteAspectRatio` 的语义 + prefab 自己的 rect，**不是**我们挑的。
            var divR = new PxRect(LgCtL - 37.89f, LgDiT, LgCtR + 37.89f, LgDiB);
            var tex = Art(ArtLegend);
            Transform di;
            if (tex != null)
            {
                var diQ = MenuDraw.Rect(ct, tex, divR, "DivisionImage", Q + L_Art,
                                        new Color(1f, 1f, 1f, LegendArtA), true);
                di = diQ != null ? diQ.transform : Node(ct, "DivisionImage", divR);
            }
            else
            {
                Debug.LogWarning("[Profile] 传奇支的段位大图**没画** —— `" + ArtLegend + "` 取不到"
                               + "（只建 `DivisionImage` 节点；⛔ 不留白块）");
                di = Node(ct, "DivisionImage", divR);
            }
            var ri = Node(di, "RankImage", new PxRect(916.74f, LgDiT + 107.29f, 994.93f, LgDiT + 132.39f));
            ri.gameObject.SetActive(false);      // 出厂 F（那一份的角色图没填）
            // 🔴 **A62 · A17**：`legendary title`（`'Legendary Points'`）原版 `折行=0 auto[18~28]` ⇒ 关掉。
            // 🔴 **A406**：`Ranking/Legendary Display Profile/Content/legendary title` 原版
            //   `auto[18.0~28.0] 基准=23.0` ⇒ 上限 28（= 标称）· base **23.0**。
            var lgdTx = Text(ct, TermOr(LegendaryRankTerm, LegendaryPointsLabel),
                              new PxRect(HrLgL, LgTtT, HrLgR, LgTtB), RankInk, "legendary title",
                             28f, L_Title, autoFit: true, autoMinPx: 18f, alignLeft: false, wrap: false,
                             autoMaxPx: 28f, basePx: 23f, face: TmpFont.Face.LatinUi);
            if (lgdTx != null) lgdTx.SetWrapping(false);

            var cn = Node(ct, "Legendary Counter", new PxRect(HrLcL, LgCnT, HrLcR, LgCnB));
            Rect(cn, ArtRankBg, new PxRect(HrLcL, LgCnT, HrLcR, LgCnB), "Image", L_Bg2);
            var rt = Node(cn, "Rating Text", new PxRect(LgRtL, LgRtT, LgRtR, LgRtB));
            var s2 = Rect(rt, ArtRankIcon, new PxRect(LgRtL, LgRtB, LgRtL, LgRtB), "Secondary Icon", L_Art, null, true);
            if (s2 != null) s2.gameObject.SetActive(false);
            Rect(rt, ArtRankIcon, new PxRect(LgRtL, LgRtT - 22.56f, LgRtL + 60f, LgRtT + 22.44f), "Main Icon", L_Art, null, true);
            // 🔴 **A406**：`Ranking/Legendary Display Profile/Content/Legendary Counter/Rating Text/Individual rating value`
            //   原版 `auto[18.0~32.0] 基准=31.3799991607666` ⇒ 上限 32（= 标称）· base **31.38**
            //   （⚠️ 与同页 `Global Rating` 那颗**上限不同**：它 32、那颗 40 —— 同名不同站，别按名统一）。
            var lgRt = Text(rt, Dash6, new PxRect(LgRtL + 60f, LgRtT, LgRtR, LgRtB), Color.white,
                 "Individual rating value", 32f, L_Text, autoFit: true, autoMinPx: 18f, alignLeft: true, wrap: true,
                 autoMaxPx: 32f, basePx: 31.3799991607666f, face: TmpFont.Face.LatinCardBody); if (lgRt != null) lgRt.SetSmallScreenFontSizes(45f, 0f);   // ✅ 已复刻（2026-11-04 · B142-E74 · 判据 `B90_N2_小屏字号实例.tsv`：Player Profile Window `Ranking/Legendary Display Profile/Content/Legendary Counter/Rating Text` = 45/0）

            // 三档奖杯（Gold / Silver / Bronze）。⚠️ `Victories number` / `Victories text` 这两个**名字**
            //    是原版预制体复制粘贴来的 —— 装的其实是「奖杯数」与 `Trophies` 文案（照原版名字建）。
            for (int i = 0; i < 3; i++)
            {
                float top = 783.26f + TpStep * i, bot = top + TpHT;
                var row = Node(ct, "Player Profile Ranked Trophies " + TrophyNames[i],
                               new PxRect(TpL, top, TpR, bot));
                Nine(row, TrophyBgs[i], new PxRect(824.71f, top + 0.46f, 1106.14f, bot + 0.46f), TrophyBorder,
                     "Background", L_Bg2);
                Rect(row, ArtTrophyIcon, new PxRect(767.37f, top - 3.02f, 881.22f, top + 110.82f), "Icon", L_Art, null, true);
                // 🆕 **2026-10-11（A317）**：这两处**原来没传 `autoFit` / `autoMinPx`**（靠缺省 `false`/`0f`），
                //   而 `ProfilePage.Text` 本批把它们变必填 ⇒ 现读原版补上：dump 里这两行
                //   （`Victories number` `'0'` / `Victories text` `'Trophies'`）**只有 `字号=36.0`、没有 `auto[…]`**
                //   ⇒ 原版 `m_enableAutoSizing = 0`（`工具/menu_dump.py:592` 只在它非 0 时才印 `auto[…]`）
                //   ⇒ `autoFit: false`（`autoMinPx` 在 `autoFit=false` 时是死值，照今天取 `0f`）。
                //   ⚠️ 与原来逐字等价（原来就是吃这两个缺省）；`对齐=Center/Midline|Capline` · `折行=1` 见同一行。
                //   🔴 **A406（2026-10-12）：这一族【不填】`autoMaxPx`/`basePx`** —— 原版那两颗
                //   `m_enableAutoSizing = 0`（dump 那一行**没有** `auto[…]` 段），`m_fontSizeMax` 根本不参与、
                //   而 `m_fontSizeBase` 因为自适应关着**恒等于 `m_fontSize`（36.0）** ⇒ 这两格对本站**不适用**，
                //   填上去反而是编一个原版没有的语义（如实记，⛔ 不是「没读到」）。
                var vicNumR = new PxRect(861.90f, top + 15.53f, 1081.22f, top + 61.07f);
                var lbVicNum = Text(row, "0", vicNumR, Color.white,
                     "Victories number", 36f, L_Text, autoFit: false, autoMinPx: 0f, alignLeft: false, wrap: true,
                     face: TmpFont.Face.LatinCardBody);
                var vicTxtR = new PxRect(861.90f, top + 49.60f, 1081.22f, top + 99.60f);
                var lbVicTxt = Text(row, TermOr(TrophiesTerm, "Trophies"), vicTxtR, Color.white,
                     "Victories text", 36f, L_Text2, autoFit: false, autoMinPx: 0f, alignLeft: false, wrap: true,
                     face: TmpFont.Face.LatinCardBody);
                // 🆕 **2026-10-16（A712 阶段 2）**：上面 本文件 那句「`对齐=Center/Midline|Capline`」的**逐颗真值**
                //   （`menu_dump … "Player Profile Window" --depth 30 --md` 实读，三份实例逐值相同）：
                //   · `Victories number`（`'0'`）= `Center/**Midline**` · `Victories text`（`'Trophies'`）= `Center/**Capline**`
                //   ⇒ **同框两行、档不同**，⛔ 别一刀切。
                MenuDraw.SetVAlign(lbVicNum, Label.VAlign.Midline, vicNumR);
                MenuDraw.SetVAlign(lbVicTxt, Label.VAlign.Capline, vicTxtR);
            }

            card.gameObject.SetActive(false);       // ← 非传奇支（判据 ②）
        }

        // ============================================================ 4) `Events`

        void BuildEvents()
        {
            var ev = Node("Events", new PxRect(EvL, EvT, EvR, EvB));
            // ⚠️ 节点名里的**两个空格**是原版真值（`Warlord  Mastery Container`），别顺手改成一个
            //
            // 🔴 **`warlord` 这个实参只管【版式】**（`Title` 的 y / 宽 · `Badge` 440 vs 123×104 ·
            //    `ArmyName`/`Level` 的 x），**标题另给**（2026-10-24 E12 · P0-1）。
            // 🔴 **`Forge` 那一格原来传的是 `warlord:true` —— 那是错的**：原版 prefab 里它走的是
            //    「小 Badge」那套（`Title` 1194.38,509.48→1677.43,569.48 = 483.05 宽 · `Badge`
            //    1198.59,560.73→1321.65,665.02 = 123.07×104.28 · `ArmyName` x 1330.87）
            //    ⇒ 与 Campaign 同一套版式、只有底图（Simple `40K_profile_ForgeLevel_bg`）不同。
            //    判据 = `资料/普查产出_0927/档案窗_Profile页.md` §A 第 149-154 行（逐件实读）。
            //    改前它不仅标题错，`Title` 宽（280.40 而不是 483.05）与 `Badge`（440 而不是 123×104）
            //    也跟着错 —— 同一个 flag 承担了两件事的连带后果。
            BuildEventContainer(ev, "Warlord  Mastery Container", EvT, ArtSubmenuBack, true, true,
                                TermOr(EvTermWarlord, EvTitleFallbackWarlord), EvLevelTermWarlord, 14f); FillWarlordMasteryContainer(ev);
            BuildEventContainer(ev, "Forge Profile Container", EvT + EvStep, ArtForgeBg, false, false,
                                TermOr(EvTermForge, EvTitleFallbackForge), EvLevelTermOther, 13f); FillForgeContainer(ev);
            // 🔴 **2026-10-24（U2）：「当前战役」格的底图不是通用红底。**
            //   判据链（三条独立来源互证）：
            //   ① prefab 那颗 `Campaign Profile Container/Player Profile Container Base` 是 `UI_Deck_Information_submenu_Back`
            //      （Sliced）= **作者态占位**，而 `CampaignProfileContainer.background` 是**运行期字段**
            //      （`ProfileContainerComponents` 的 `armyIcon/armyName/background/level/title` 五件全是运行期填的）；
            //   ② 用户实拍 `账户-个人资料参考图.png` 的「当前战役」格（太空野狼）与
            //      `Resources/Art/ui_menu/40K_profile_campaign_bg_SW.png` **是同一张图**（蓝行星 + 环 + 网格底纹）；
            //   ③ 该族 **13 张全在本地**，与锻造厂那颗 `40K_profile_ForgeLevel_bg` **同尺寸 631×194（3.253:1）**
            //      —— 同族兄弟（一个 forge、一个 campaign），而锻造厂那格我们早就按它画了。
            //   阵营 → 图 走**已有唯一那份表** `PurchasePremiumWindow.ArmyBackgroundArt(int)`（⛔ 不在这里另建第二张，
            //   铁律「两处写同一条规则 = 迟早不一致」）；string→army id 走 `ArmyIcons.Id`（那是 13 阵营的唯一真值表）。
            string campArmy = CampaignData.Selected;
            int campId = ArmyIcons.Id(campArmy);
            string campBg = campId > 0 ? PurchasePremiumWindow.ArmyBackgroundArt(campId) : null;
            if (string.IsNullOrEmpty(campBg))
                Debug.LogWarning("[Profile] 「当前战役」格的阵营底图查不到（army=" + campArmy + " · id=" + campId
                               + "）⇒ **退回通用红底**（⛔ 不静默留白、也不拿别的阵营的图顶替）");
            BuildEventContainer(ev, "Campaign Profile Container", EvT + EvStep * 2f,
                                string.IsNullOrEmpty(campBg) ? ArtSubmenuBack : campBg,
                                string.IsNullOrEmpty(campBg), false,
                                TermOr(EvTermCampaign, EvTitleFallbackCampaign), EvLevelTermOther, 23f); FillCampaignContainer(ev);
            Debug.Log("[Profile] `Events` 三格：标题走官方词条（战将精通 / 最高锻造厂等级 / 当前战役）；"
                    + "「当前战役」的 `ArmyName` 按 `CampaignData.Selected` 填（`UI-07`），其余文案与等级行仍留空态"
                    + "（`Level` 行印「词条 + `-`」），⛔ 不编数字。");
        }

        /// <summary>一个事件容器（555×175）。`warlord` == true 是 `Warlord  Mastery Container` ——
        /// 它的 `Title` / `ArmyName` / `Level` 的 y 与另外两格**不同**（+13.07 vs +1.77）、
        /// `Badge` 是 440×440（另外两格 123.07×104.28）—— **逐格真值，别统一**。
        /// <para>⚠️ `warlord` **只描述版式**：标题由 `title` 另给、`Level` 行用哪条词条由
        /// `levelFormatKey` 另给（2026-10-24 E12：原来标题复用了这个 flag ⇒ Forge 那格印战将的标题）。</para></summary>
        void BuildEventContainer(Transform parent, string name, float top, string art, bool nine, bool warlord,
                                 string title, string levelFormatKey, float armyAutoMin)
        {
            float l = EvX1, r = EvX2, b = top + EvH;
            var c = Node(parent, name, new PxRect(l, top, r, b));
            if (nine) Nine(c, art, new PxRect(l, top, r, b), SubmenuBorder, "Player Profile Container Base", L_Bg);
            else Rect(c, art, new PxRect(l, top, r, b), "Player Profile Container Base", L_Bg, null, true);

            float tx = warlord ? 1195.12f : 1194.38f;
            float ty = warlord ? top + 13.07f : top + 1.77f;
            // 🔴 **A406**：`Events/{Warlord  Mastery,Forge Profile,Campaign Profile} Container/Title` 三棵
            //   **逐棵读过**：`auto[12.0~25.0]`（Warlord）/ `auto[18.0~25.0]`（Forge · Campaign）· **基准全是 35.0**
            //   ⇒ 上限 **25**（= 标称）· base **35.0**（三棵同 max/base，**min 不同** —— 随 `warlord` 走）。
            Text(c, title,
                 new PxRect(tx, ty, tx + (warlord ? 280.40f : 483.05f), ty + 60f),
                 Color.white, "Title", EvTitlePx, L_Title,
                 autoFit: true, autoMinPx: warlord ? EvTitleAutoMin : EvTitleAutoMinOther,
                 alignLeft: true, wrap: true, autoMaxPx: 25f, basePx: 35f, face: TmpFont.Face.LatinUi);
            // `Badge`：预制体里**没有 sprite**（运行期由活动给图）⇒ 照 `SearchingOpponentWindow` 的先例**只建节点**
            Node(c, "Badge", warlord ? new PxRect(1397.12f, top - 233.32f, 1837.12f, top + 206.68f)
                                     : new PxRect(1198.59f, top + 53.02f, 1321.65f, top + 157.31f));
            // `ArmyName` / `Level`：**数据留空**（ⓒ）—— 只把结构摆出来
            float ax = warlord ? 1195.12f : 1330.87f;
            float ay = warlord ? top + 73.99f : top + 57.93f;
            // 🔴 **A406**：`Events/*/ArmyName` 三棵 `auto[14.0|13.0|23.0~35.0] 基准=35.0` ⇒ 上限 35（= 标称）
            //   · base **35.0**（三棵同 max/base；**min 三棵各不相同**）。
            // 🔴 **2026-10-24（E12）**：`ArmyName` 的**框宽逐族不同**（战将 289.46 / 另两格 240.45，
            //   实读 `…:401.72→1484.58` 与 `…:565.64→1571.32`）—— 原来三格都用 289.46（另两格多 49.01）；
            //   **下限也逐格不同**（14 / 13 / 23）—— 原来三格都吃 `EvArmyAutoMin = 14` ⇒ 改成调用点显式传。
            Text(c, "", new PxRect(ax, ay, ax + (warlord ? 289.46f : 240.45f), top + 119.53f), ArmyOrange, "ArmyName",
                 EvArmyPx, L_Text, autoFit: true, autoMinPx: armyAutoMin, alignLeft: true, wrap: true,
                 autoMaxPx: 35f, basePx: 35f, face: TmpFont.Face.LatinUi);
            // 🔴 **A406**：`Events/*/Level` 三棵 `auto[23.0~27.0] 基准=35.0` ⇒ 上限 27（= 标称）· base **35.0**。
            // 🆕 2026-10-24（E12 · P0-3）：标签走官方词条（战将格 = 胜利数、另两格 = 等级），值取空态 `-`。
            Text(c, string.Format(TermOr(levelFormatKey, ""), Dash),
                 new PxRect(ax, top + 116.36f, ax + 312.27f, top + 148.36f), Color.white, "Level",
                 EvLvlPx, L_Text2, autoFit: true, autoMinPx: EvLvlAutoMin, alignLeft: true, wrap: true,
                 autoMaxPx: 27f, basePx: 35f, face: TmpFont.Face.LatinCardBody);
        }

        // ============================================================ 5) `ChooseNameWindow`

        void BuildNameWindow()
        {
            _nameWin = Node("ChooseNameWindow", new PxRect(CnwL, CnwT, CnwR, CnwB));
            // 会话439（D4 P0根因修复）：整棵改名浮层临时改用专属队列段 4300–4309（见 QNameOverlayBase 注释），
            // 底页仍留在本页 3160–3169。建完在方法末还原。-1 = 恢复本页默认 Q。
            _qOverride = QNameOverlayBase;

            // 压暗（`BackgroundCloseButton`：点它 = 关窗）。⚠️ 它的命中区在**中间那一档**（见队列档注释）
            Rect(_nameWin, null, new PxRect(DbL, DbT, DbR, DbB), "Dark Background", L_Bg, DarkBg);
            // 🔴 **2026-10-07（A77⑧a）：这一处 = 「压暗层命中档」那条规矩的【唯一例外】，⛔ 不许收口到
            //    `MenuDraw.ShadeHit`。** 理由（裁定原文 → `资料/待办判据_阶段二与联机.md` §（一）⑥③ 与
            //    `资料/待办判据_审查发现_1005.md` §⑬②）：
            //      · 那条规矩（档 = **本窗压暗层自己那一档**、且严格低于本窗任何内容命中区档）是给
            //        **整屏模态窗**定的 —— 那种窗打开时底下的窗被 `ToBackground()`，内容不该再被点到；
            //      · 而 `ChooseNameWindow` 在我们这里是**窗内浮层**：它是**本页的直接子节点**（不是
            //        `WindowsManager` 的一扇窗）⇒ 打开时**下层页面仍然 active**（`L_Hit = 7` 那些命中区还在）。
            //        按通例收口 = 把它的档压到 `L_Bg`(0) ⇒ **下层页面那些钮会把这扇窗的压暗层抢走**
            //        （症状：改名窗开着，点窗外却打在本页的钮上），**而改名窗里的钮(9)照样在它上面** ⇒
            //        「收口」在这里是**反效果**；
            //      · ⇒ **有意取 `L_NameBgHit = 8`**：夹在「下层内容(7)」与「浮层内容(9)」之间
            //        （原版的对应物是 `m_RaycastTarget` 的排序，不是某个档号 —— 这一格是**我们的档位分配**）。
            //    ⚠️ **别照原版 prefab 去找这个 8**：它是我们这套「按渲染队列分档」的产物（`CLAUDE.md` §三
            //    那条「分层要用渲染队列、不能用 z」）。判据/自检在 `Editor/ShellScene.cs` ⑤·l。
            Hit(_nameWin, "DarkBgHit", new PxRect(CnwL, CnwT, CnwR, CnwB), L_NameBgHit, CancelNameWindow);

            // 面板 `Generic Popup Background`（九宫格）> `Mask`（**不做真裁切**，见文件头）> `Background fill`（Tiled）
            Nine(_nameWin, "40k_popup", new PxRect(PpL, PpT, PpR, PpB), PopupBorder,
                 "Generic Popup Background", L_Bg2);
            var mk = Node(_nameWin, "Mask", new PxRect(MkL, MkT, MkR, MkB));
            var fill = Art(ArtPopupFill);
            if (fill != null)
                MenuDraw.Tiled(mk, fill, new PxRect(MkL, MkT, MkR, MkB), FillTilePx, Q + L_Art, "Background fill");

            // 输入框（`Choose Name Input Field` > `Text Area` > `Placeholder` / `Text`）
            var fld = Node(_nameWin, "Choose Name Input Field", new PxRect(IfL, IfT, IfR, IfB));
            Nine(fld, ArtDropdown, new PxRect(IfL, IfT, IfR, IfB), DropBorder, "Image", L_Frame, GreenInk);
            // ✅ 已复刻（2026-11-04 · B141_W68 · 判据 `判据/B141_W129_对账_UI动画.md` W11/4-23 ＋ `ChooseNameWindow` / `Player Profile Window` 的 `/Text Area`）：
            //   原版 `Text Area` 上挂 `RectMask2D`（`m_Padding = (−8,−5,−8,−5)` 负=外扩 · `m_Softness = (0,0)`）。
            //   ⚠️ **2026-11-04 就地订正（铁律 5）**：这行原来写「**我们没有掩码体系，只建节点**」——
            //   **已过期**（`Shell/ViewportClip.cs` 就是那一套，2026-10-12 起在生产侧有 54 处站点）⇒ 改为挂掩码。
            var ta = ViewportClip.Hang(fld, "Text Area", new PxRect(TaL, TaT, TaR, TaB),
                                       TextInputField.AreaPad, TextInputField.AreaSoftness).transform;
            // 🔴 **A62 · A22**：`Placeholder` 原版 **`折行=0`**（判据 = `md "Player Profile Window" --depth 25 --md`：
            //   `Choose Name Input Field > Text Area > Placeholder` 那行 `'' 字号=18.0 auto[18.0~40.0] … 折行=0`）⇒ 关掉。
            //   ⚠️ 这一处 `fontPx == autoMinPx` ⇒ 我们**本来就没调** `SetAutoFitBox`（它只在 `fontPx > autoMinPx` 时才调）
            //   ⇒ 今天折行本来就是关的；这一行是**把判据钉在代码里**（别哪天改了那个守卫就静默变成折行）。
            //   🔴 **A406**：`ChooseNameWindow/Choose Name Input Field/Text Area/Placeholder` 原版
            //   `auto[18.0~40.0] 基准=14.0` ⇒ 上限 **40** · base **14.0**。
            //   ⚠️ **本站这两格今天不生效**（`fontPx 18 == autoMinPx 18` ⇒ `ProfilePage.Text` 的守卫
            //   `fontPx > autoMinPx` 为假、`SetAutoFitBox` 一次都不跑）—— 照传是为了「哪天守卫一变也不会静默回退」。
            var phTx = Text(ta, "", new PxRect(TaL, TaT, TaR, TaB), PhColor, "Placeholder",
                            PhPx, L_Title, autoFit: true, autoMinPx: PhAutoMin, alignLeft: false, wrap: false,
                            autoMaxPx: 40f, basePx: 14f, face: TmpFont.Face.LatinCardBody);
            if (phTx != null) phTx.SetWrapping(false);
            // 🔴 **A62 · A23 + A77①（第三档）**：原版 `Text` 是 **`折行=3`（`PreserveWhitespaceNoWrap`）**
            //   —— ⛔ **不能用 `SetWrapping(false)` 顶替**（那是把 `3` 静默降级成 `0`；`3` 与 `0` 「等不等价」
            //   至今没有判据，见 `Label.WrappingMode` 头）。判据 = 同一行 dump 的 `折行=3`。
            //   🆕 **2026-10-11（A317）**：`ProfilePage.Text` 的 `wrap` 已**去掉缺省、形参必填** ⇒ 这里显式传
            //   **`wrap: false`** —— 那是本口对「**不是 `1`**」的唯一表示（这一处**逐字保持今天那条路径**：
            //   先落 `0`、再由下面 `SetWrappingMode(InWrapMode)` 设成 `3`；传 `true` 会多一次
            //   `Normal → 3` 的重排，终态一样但路径不同）。
            //   🔴 **A406**：`…/Text Area/Text` 原版 `auto[18.0~40.0] 基准=14.0` ⇒ 上限 40（= 标称）· base **14.0**。
            _nameField = Text(ta, "", new PxRect(TaL, TaT, TaR, TaB), Color.white, "Text",
                              InPx, L_Text, autoFit: true, autoMinPx: InAutoMin, alignLeft: true, wrap: false,
                              autoMaxPx: 40f, basePx: 14f, face: TmpFont.Face.LatinCardBody);
            if (_nameField != null)
            {
                _nameField.SetWrappingMode(InWrapMode);                       // 3
                MenuDraw.AlignLeft(_nameField, new PxRect(TaL, TaT, TaR, TaB)); // 重排（A205）之后重做左对齐
            }
            Hit(fld, "InputHit", new PxRect(IfL, IfT, IfR, IfB), L_NameHit, BeginNameTyping);

            // 🔴 **A62 · A24 / 判据文件 §③「碰巧对」**：原版 `MessageText` 是 **`折行=1`**，原来没显式声明
            //   ⇒ 补 `wrap: true` 钉死（防「`SetAutoFitBox` 副作用哪天没了就静默回退」）。
            // 🔴 **A406**：`ChooseNameWindow/MessageText` 原版 `auto[4.0~40.0] 基准=36.0` ⇒ 上限 40（= 标称）· base **36.0**。
            var msgR = new PxRect(MsgL, MsgT, MsgR, MsgB);
            var lbMsg = Text(_nameWin, Loc.T("MainMenu/Register/PleaseChooseName"), msgR, Color.white, "MessageText",
                 MsgPx, L_Title, autoFit: true, autoMinPx: MsgAutoMin, alignLeft: false, wrap: true,
                 autoMaxPx: 40f, basePx: 36f, face: TmpFont.Face.LatinCardBody);
            // 🆕 **2026-10-16（A712 阶段 2）**：纵向那一半 —— 同 `:297` 那条（原版 `Center/**Midline**`，
            //   `menu_dump … "Player Profile Window" --depth 12 --md` 实读 `MessageText 字号=40.0 对齐=Center/Midline`）。
            MenuDraw.SetVAlign(lbMsg, Label.VAlign.Midline, msgR);

            // `Change Name Button`（`PriceDisplayButton`）> `Generic UI Button` > `Button Text` / `Price Display`
            var btn = Node(_nameWin, "Change Name Button", new PxRect(CnbL, CnbT, CnbR, CnbB));
            var cnQ = Rect(btn, ArtButton, new PxRect(CnbL, CnbT, CnbR, CnbB), "Generic UI Button", L_Frame, GreenButton, true);
            // 🔴 **A62 · A25**：`Button Text`（`'Free'`）原版 `折行=0 auto[12~50]` ⇒ 关掉。
            // 🔴 **A406**：`…/Change Name Button/Generic UI Button/Button Text` 原版
            //   `auto[12.0~50.0] 基准=12.0` ⇒ 上限 50（= 标称）· base **12.0**。
            // 会话439（D4）：原版 Button Text 挂 I2 词条 `Demo/DraftMode/FreeButton`（en Free / zh 免费），
            //   旧码写死英文 Free ⇒ 中文界面混英文。首次免费态只留这一颗文字（原自拟「确定」并不存在；金色字是底页透上来的传奇点数）。
            string freeText = Loc.T("Demo/DraftMode/FreeButton");
            if (string.IsNullOrEmpty(freeText)) freeText = FreeLabel;
            var freeTx = Text(btn, freeText, new PxRect(CnbTxL, CnbTxT, CnbTxR, CnbTxB), Color.white, "Button Text",
                              CnbPx, L_Text2, autoFit: true, autoMinPx: CnbAutoMin, alignLeft: false, wrap: false,
                              autoMaxPx: 50f, basePx: 12f, face: TmpFont.Face.LatinCardBody);
            if (freeTx != null) freeTx.SetWrapping(false);
            var pd = Node(btn, "Price Display", new PxRect(PdL, PdT, PdR, PdB));
            Rect(pd, null, new PxRect(PdIcL, PdT, PdIcR, PdB), "icon", L_Text2);
            // 🔴 **A62 · A26**：`text`（`'300,00'`）原版 `折行=0 auto[13.46~40]` ⇒ 关掉。
            //   🔴 **A406**：`…/Generic UI Button/Price Display/text` 原版
            //   `auto[13.46~40.0] 基准=**39.0**` ⇒ 上限 40（= 标称）· base **39.0**。
            var pdTx = Text(pd, "", new PxRect(PdTxL, PdT, PdTxR, PdB), Color.white, "text",
                            PdPx, L_Text2, autoFit: true, autoMinPx: PdAutoMin, alignLeft: false, wrap: false,
                            autoMaxPx: 40f, basePx: 39f, face: TmpFont.Face.LatinCardBody);
            if (pdTx != null) pdTx.SetWrapping(false);
            pd.gameObject.SetActive(false);    // 出厂 F（首次改名免费，判据见常量注释）
            // 🆕 A17：原版 `Profile Tab>ChooseNameWindow>Change Name Button>Generic UI Button` 是 SpriteSwap（普查 §块 5 第 6 行）
            // 会话447：留住这颗钮的 WindowButton —— 原版 `ChangeNameWindow.Open` 首句 `changeNameButton.interactable = false`，
            //   之后每次 `ValidateInput` 都按「去标签/并双空格/≤25 字 / 长度>2 / 与当前名不同 / 付得起」重算可交互性。
            var cnHit = Hit(btn, "ChangeNameHit", new PxRect(CnbL, CnbT, CnbR, CnbB), L_NameHit, CommitNameWindow, cnQ, ArtButton);
            _nameCommitBtn = cnHit != null ? cnHit.GetComponent<WindowButton>() : null;
            if (_nameCommitBtn != null) _nameCommitBtn.Interactable = false;

            // `Generic Close Button Green`（75×75 圆底 + `40k_bt_close`）
            // 🔴🔴 **2026-10-18（A1149 第一半）圆底盘【挂点】归真**（本件 = 第九会话 P7）：
            //   改前圆底盘画在一颗**自造子件 `Image`** 上、而 `Generic Close Button Green` 是颗**裸节点**
            //   （原来在这里先 `Node(...)` 建它、下面再 `Rect(cb, …, "Image", …)` 套一层）。
            //   原版那颗 `Image` **就长在根节点自己身上**（无独立子件名）。
            //   判据（逐字段直读）= `python -I d:/tmp/wf_b4probe/pa.py bundle_menus_assets_all
            //   "ChooseNameWindow" 8`：根 `Generic Close Button Green` **自己带 `Image`**
            //   （它下面唯一的子件是 `Icon`）：`UI_Button_Round_background` · `m_Type=0`(Simple) ·
            //   **`m_PreserveAspect=1`** · `m_RaycastTarget=0` · 矩形 **75.00×75.00**；
            //   贴图 `m_Rect` = **237×237 正方** ⇒ 实绘 **75×75**（框本身即正方）。
            //   ⚠️ `cb` 这个局部量**已挪到下面那颗 quad 之后**（`Rect` 取不到图才退回 `Node`）——
            //   中间那段全是注释、没有任何引用。
            // 🆕 **2026-10-18（A1058 · 第六会话批 2）**：换图那一层 = **子件 `Icon`**
            //   （画的是 `ArtCloseIcon` = `40k_bt_close`），⛔ **不是圆底盘 `cbBaseQ`**。
            //   判据（原版 prefab 亲读；原版那颗的父窗是 `ChooseNameWindow`，**独立于
            //   `Player Profile Window/…/Generic Close Button Green` 的第二个实例**、两者 `m_TargetGraphic` 同指一颗）=
            //   `python -I d:/tmp/wf_hit/rcunion.py bundle_menus_assets_all "ChooseNameWindow" --depth 6`：
            //   根 `Generic Close Button Green` 那颗 `EverguildButton` 的
            //   **`m_TargetGraphic` = pid-5517809430966076878**；解该 pid ⇒ **所属 GO 名 = `Icon`**、
            //   贴图 pid `6553861554683527146` → `40k_bt_close`（`d:/4/_tmp_view/sprite_pids_ALL.json`）；
            //   根自己那颗 `UI_Button_Round_background` 带 **`m_RaycastTarget=0`**。
            //   ⚠️ **2026-10-18 更正（铁律 5）**：原注释写「`trans=2` 换的是它自己的 Image」——
            //   **那句是错的**（错因 = 只读 `m_Transition`、没读 `m_TargetGraphic`）。
            //   ⚠️ 同族的 `Deck Info`（`Shell/DeckInfoPopup.cs`）与 `Battle Log` 早就绑对了「按钮脸」——
            //   本处是漏网（`A1058`）。
            var cbBaseQ = Rect(_nameWin, ArtRoundBtn, new PxRect(CbL, CbT, CbR, CbB),
                               "Generic Close Button Green", L_Frame, null, true);
            var cb = cbBaseQ != null ? cbBaseQ.transform
                                     : Node(_nameWin, "Generic Close Button Green", new PxRect(CbL, CbT, CbR, CbB));
            var cbIconQ = Rect(cb, ArtCloseIcon, new PxRect(CbIcL, CbIcT, CbIcR, CbIcB), "Icon", L_Title);
            // 🆕 **2026-10-18（A1053 · 第六会话批 2）**：**命中区**归真值 —— 原版根那颗
            //   `UI_Button_Round_background` 带 `m_RaycastTarget = 0`（不吃射线），吃射线的只有子件 `Icon`
            //   （56.36×54.50）按 `(-20)⁴` 外扩 ⇒ **96.37 × 94.50**；改前传根矩形（75×75）⇒ 每边小 10.7/9.8。
            //   判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "ChooseNameWindow" --depth 6
            //   --substr "Close Button Green" --ignore-active`（出厂 inact ⇒ 要加那个开关；实读 `96.37 x 94.50`）。
            Hit(cb, "Hit", MenuDraw.PaddedRect(new PxRect(CbIcL, CbIcT, CbIcR, CbIcB), ClosePad),
                L_NameHit, CancelNameWindow, cbIconQ, ArtCloseIcon, "40k_bt_close_hover",
                clickCue: WindowSounds.DefaultCloseCue);

            _nameWin.gameObject.SetActive(false);   // 出厂 F（`ProfileTab.Start:19` 显式关它）
            _qOverride = -1;                         // 会话439：浮层建完立刻还原，后续本页任何绘制仍走默认 Q(3160…)
        }

        // ============================================================ 交互
        //
        // 🔴 提交/取消**各只有一条路**（`PointerLayer.BeginText` 的回调）：回车与点钮走同一个 `EndText(true)`、
        //    ESC 与点关闭/背景走同一个 `EndText(false)` —— 两条路各写一份迟早不一致（照 `DeckRuntime.EndTextEdit`）。
        // ⚠️ 批处理里没有 `PointerLayer`、也敲不出键盘 ⇒ 自检走 `UiSetName` / `CommitNameWindow` 这两条。

        /// <summary>`Edit Name Button` ⇒ 开改名窗（原版那条四跳链的终点，判据 ③）。</summary>
        public void OpenNameWindow()
        {
            if (_nameWin == null) return;
            _nameWin.gameObject.SetActive(true);
            _nameWin.SetAsLastSibling();
            // 原版 `Open()`：`changeNameButton.interactable = false`（尚未输入 ⇒ 确定/免费钮不可点）。
            if (_nameCommitBtn != null) _nameCommitBtn.Interactable = false;
            BeginNameTyping();
            Debug.Log("[Profile] 打开 `ChooseNameWindow`（内嵌的全屏改名窗）—— 输入后**回车**确认、**ESC** 取消");
        }

        /// <summary>把焦点交给输入框。会话447 订正：原版 `ChangeNameWindow.Open` **不填当前名** —— prefab `m_Text` 为空、
        /// `Close()` 里还有 `nameInput.text = ""`，且 `Open()` 先把提交钮置灰；第一次打开是空输入框（占位符），
        /// 只有输入了「清洗后长度&gt;2 且与当前名不同」的新名字，钮才可点。旧码把 `ProfileData.PlayerName` 当初始值，
        /// 等于替玩家填好了原名（与 `text != playerName` 的可提交条件互相矛盾）。
        /// ⚠️ **已经在编辑中就不重开** —— 否则点一下输入框会把**改到一半的字丢掉**（`BeginText` 是用初值重来的）。</summary>
        public void BeginNameTyping()
        {
            if (!NameWindowOpen) { OpenNameWindow(); return; }
            var pl = PointerLayer.Instance;
            if (pl != null)
            {
                if (pl.TextEditing) return;
                BeginNameEdit(pl, "");
            }
            RefreshNameField("");
        }

        /// <summary>会话447：把一次焦点的回调接到改名窗上（初始文本由调用方给：首次/点输入框为空；回车撞到无效草稿时
        /// 把已清洗的草稿还回去继续编辑，对应原版 TMP 每次 `onValueChanged` 都把清洗后的串写回输入框）。</summary>
        void BeginNameEdit(PointerLayer pl, string initial)
        {
            if (pl == null) return;
            pl.BeginText(initial ?? "", MaxNameLen,
                         OnNameCommit,     // 回车：先校验，有效才走 ApplyName；无效留在窗内续编
                         CloseNameWindow,  // ESC / 点关闭钮 / 点压暗层
                         OnNameChanged);   // 每次改动 ⇒ 重画清洗后的字 + 重算按钮可交互性
        }

        void OnNameChanged(string s) { RefreshNameField(s); }

        /// <summary>原版 `ChangeNameWindow.Awake` 里 `m_OnValueChanged` 的提交回调（TMP 每次改动后调 `changeNameButton.interactable = ...`）。
        /// 本工程 `PointerLayer` 回车走 `EndText(true)`：有效 → 同一个 `ApplyName`；无效/未改动 → 原版钮是灰的点不到，
        /// 我们等价地不提交、不关窗，并把已清洗的草稿重新交给输入框（原版 `inputField.text = cleaned` 的效果）。</summary>
        void OnNameCommit(string raw)
        {
            string v = NormalizeNameDraft(raw);
            if (!CanSubmitNameDraft(v))
            {
                Debug.Log("[Profile] 改名提交被拒：清洗后「" + v + "」不满足 "
                        + "`len>2 && text != 当前名`（或只有空白，本地替身额外防线）⇒ 窗保持打开、名字不变");
                RefreshNameField(raw);
                var pl = PointerLayer.Instance;
                if (pl != null && !pl.TextEditing && NameWindowOpen) BeginNameEdit(pl, v);
                return;
            }
            ApplyName(raw);
        }

        /// <summary>把输入框那一行字刷出来（编辑中带一个下划线当光标）。未编辑 ⇒ 空串（原版 `Close()` 清空输入框）。</summary>
        public void RefreshNameField()
        {
            var pl = PointerLayer.Instance;
            RefreshNameField((pl != null && pl.TextEditing) ? pl.TextBuffer : "");
        }
        void RefreshNameField(string s)
        {
            var pl = PointerLayer.Instance;
            bool editing = pl != null && pl.TextEditing;
            string normalized = NormalizeNameDraft(s ?? "");
            if (_nameField != null)
            {
                // 🆕 2026-10-24（E12 · P1-8）：**边打边清洗** —— 原版 `ValidateInput` 每次变化都把清洗过的串
                //   `set_text` 回输入框。会话447 补上原版另两步：`Replace("  ", " ")` 并空格 + 25 字上限（见 NormalizeNameDraft）。
                //   ⚠️ `PointerLayer` 自己的缓冲区不动（它没有 setter）⇒ 显示已是清洗后的串；回车/点击提交时按同一函数再洗，
                //   届时 `OnNameCommit` 会把清洗后的草稿写回缓冲区（释放被标签占掉的字符额度）。
                _nameField.SetText(normalized + (editing ? "_" : ""));
            }
            // 原版 `ValidateInput` 末句 `changeNameButton.interactable = len>2 && canChangeNameBecauseOfCost && text != current`。
            if (_nameCommitBtn != null) _nameCommitBtn.Interactable = editing && CanSubmitNameDraft(normalized);
        }

        /// <summary>点 `Change Name Button`：走**同一个提交函数**（`PointerLayer.EndText(true)`）。
        /// 批处理里没有 `PointerLayer` ⇒ 直接落（自检用的就是这一条）。</summary>
        public void CommitNameWindow()
        {
            var pl = PointerLayer.Instance;
            if (pl != null && pl.TextEditing) { pl.EndText(true); return; }
            // 批处理/无 PointerLayer：直接按输入框上屏的串提交（与 PointerLayer 的 onCommit 同一道校验 → ApplyName）。
            ApplyName(_nameField != null ? _nameField.Text.TrimEnd('_') : "");
        }

        /// <summary>点关闭钮 / 点压暗层：取消（原版 `closeButton` + `BackgroundCloseButton`）。</summary>
        public void CancelNameWindow()
        {
            var pl = PointerLayer.Instance;
            if (pl != null && pl.TextEditing) { pl.EndText(false); return; }
            CloseNameWindow();
        }

        /// <summary>提交那一跳 —— **全工程只有这一处写玩家名**（`UiSetName` 自检口也走它）。
        /// <para>🔴 **会话447 按原版 `ChangeNameWindow`（cpp2il dev ilspy 全文 + prefab）重核**：
        /// ① `ValidateInput`：`RemoveRichTextTags` → `Replace("  ", " ")`（并连续双空格，原版 TMP 每次 set_text 回灌后事件链收敛到同一结果）
        ///    → `if (len &gt;= 25) Substring(0, 25)`；`interactable = len &gt; 2 &amp;&amp; canChangeNameBecauseOfCost &amp;&amp; text != currentName`。
        /// ② `Open()`：钮先置 `interactable=false`；`TimesNameChange&gt;0` 才走付费分支，否则 `freeText` 开、`PriceDisplay` 关、`canChangeNameBecauseOfCost=true`。
        /// ③ `ChangeNameButtonClick()` → 服务器 `PlayerDataManager.ChangePlayerName`（CloudScript handle 0x44a / 1098 `{newName}`）；
        ///    回包成功才写 `playerName` + `NameChangeRecord`，并按回包 `price` 扣钱包；失败只 `CustomDebug.LogError` + 关等待窗，**不关改名窗**。</para>
        /// <para>🔶 **自己设计（非原版 · 服务器替身）**：离线无 PlayFab/钱包 ⇒ 本地校验通过后直接把清洗后的名字写进
        /// `ProfileData.PlayerName`（唯一名字源；setter 走 `SaveIfAuto → SaveNow` 落 `profile.json`/中央档；顶栏每帧
        /// `TopBar.RefreshPlayerNameIfChanged` 立即跟）。首次免费档恒成立（本地没有服务器的 `TimesNameChange` 记录、
        /// ItemsConfig 价格与钱包余额）⇒ **不编价格/不扣费/不涨价**；付费档与服务器重名/敏感词拒绝（`CustomErrors/NameNotAvailable` 等）
        /// 留作边界。清洗用本仓 `StripRichText`（按标签形状的超集，既有 E12 断言锁定）而不是原版 18 条前缀表。</para>
        /// <para>⛔ 无效草稿（太短/只有空白/与当前名相同）**不改名、不关窗** —— 原版那时钮是灰的，玩家可以继续改。</para></summary>
        void ApplyName(string s)
        {
            string sanitized = SanitizeNameText(s ?? "");
            if (sanitized.Length > MaxNameLen)
                Debug.Log("[Profile] 名字超长（" + sanitized.Length + " > " + MaxNameLen + "）⇒ 截到前 " + MaxNameLen
                        + " 个字符（原版 `ChangeNameWindow.ValidateInput`：`if (len >= 25) Substring(0, 25)`）");
            string v = sanitized.Length > MaxNameLen ? sanitized.Substring(0, MaxNameLen) : sanitized;
            if (v.Length < MinNameLen)
            {
                Debug.Log("[Profile] 名字至少要 " + MinNameLen + " 个字（现在是「" + v + "」）⇒ 不改、窗保持打开"
                        + "（原版同一处：`len > 2` 才可点；`Change Name Button.interactable = false`）");
                RefreshNameField();
                return;
            }
            if (string.IsNullOrWhiteSpace(v))
            {
                // 🔶 非原版客户端规则：TMP 这扇窗 `CharacterValidation=None`，静态上三个空格也能把钮点亮；
                //   但本地写盘替的是「服务器改名」，留一条纯空白防线（服务器是否拒绝无回包可证，不猜具体错误文案）。
                Debug.Log("[Profile] 名字只有空白 ⇒ 本地替身拒绝（不改名、窗保持打开；原版由服务器裁决）");
                RefreshNameField();
                return;
            }
            if (v == ProfileData.PlayerName)
            {
                Debug.Log("[Profile] 与当前名字相同 ⇒ 不改（原版：`interactable` 还要求 `text != 当前名`）");
                RefreshNameField();
                return;
            }
            ProfileData.PlayerName = v;      // 🔴 唯一写点（联机层的显示名读的是同一个源；setter 自带落盘）
            if (_playerName != null) _playerName.SetText(v);
            CloseNameWindow();
            // 顶栏/其它页即时刷新口径：顶栏由 MainMenuRuntime.Update → TopBar.RefreshTopAvatarIfChanged → RefreshPlayerNameIfChanged 每帧比对名字；
            // 本窗焦点页的 `_playerName` 上面已写；其它页在切回时 OnOpen 重建读取 ProfileData.PlayerName。
            Debug.Log("[Profile] 玩家名改成「" + v + "」（🔶 本地替身：原版这一步是 CloudScript ChangePlayerName + 回包后扣改名费；"
                    + "本仓写 ProfileData.PlayerName → SaveIfAuto 落 `WarpforgeProfile/profile.json` + 中央档）");
        }

        /// <summary>会话447：原版 `ValidateInput` 的清洗前半段 —— `TextMessageValidationTools.RemoveRichTextTags` 后
        /// `text.Replace("  ", " ")`（见 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ChangeNameWindow.cs` 的 `ValidateInput`/lambda）。
        /// 原版一次 `Replace` 只并一对；TMP 把结果 `set_text` 回灌会再触发回调，连续空白最终并到单个空格 ⇒ 这里直接收敛到同一结果。
        /// ⚠️ 不去首尾空格（原版这一跳没有 `Trim`）；不转小写、不做服务器敏感词/重名校验（那在回包里）。</summary>
        public static string SanitizeNameText(string s)
        {
            string raw = s ?? "";
            // 🔶 本地替身防线（非原版显式规则）：名字输入是单行（prefab m_LineType=0）；`PointerLayer.TypeChar` 本就拒控制字符，
            //   但它的 `InsertText`（Ctrl+V，共用口）允许 `\n`（为导入卡组多行设计）⇒ 这里把控制字符全部丢掉，绝不把换行写进名字。
            var clean = new System.Text.StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++) if (!char.IsControl(raw[i])) clean.Append(raw[i]);
            string v = StripRichText(clean.ToString());
            while (v.IndexOf("  ", System.StringComparison.Ordinal) >= 0)
                v = v.Replace("  ", " ");
            return v;
        }

        /// <summary>会话447：清洗 + 上限 25（原版 `len &gt;= 25 ⇒ Substring(0, 25)` 的不动点；合法终值就是清洗后取前 25 字）。
        /// 输入框上屏、提交、按钮可交互性判定三处共用这一份，别各写一套。</summary>
        public static string NormalizeNameDraft(string s)
        {
            string v = SanitizeNameText(s ?? "");
            return v.Length > MaxNameLen ? v.Substring(0, MaxNameLen) : v;
        }

        /// <summary>会话447：原版 `ValidateInput` 末句的可提交条件（输入此串时那颗钮亮不亮）。
        /// `len &gt; 2 &amp;&amp; canChangeNameBecauseOfCost &amp;&amp; text != PlayerDataManager.playerName`。
        /// `canChangeNameBecauseOfCost`：原版首次免费（`TimesNameChange&lt;1`）恒 true；后续付费档读 ItemsConfig 价格 + 钱包余额，
        /// 这两份本地都不可得 ⇒ 恒走首次免费档（见 `ApplyName` 的 🔶 边界）；额外加「非纯空白」本地替身防线。</summary>
        public static bool CanSubmitNameDraft(string draft)
        {
            string v = NormalizeNameDraft(draft);
            return v.Length > 2 && !string.IsNullOrWhiteSpace(v) && v != ProfileData.PlayerName;
        }

        /// <summary>去掉 `&lt;…&gt;` 形状的富文本标签。原版 `TextMessageValidationTools.RemoveRichTextTags`
        /// 用一张 18 项前缀表（`&lt;align= &lt;alpha= &lt;cspace= &lt;font= &lt;indent= &lt;line-height= &lt;line-indent= &lt;link= &lt;margin= &lt;mspace= &lt;nobr&gt; &lt;page&gt; &lt;pos= &lt;size= &lt;sprite= &lt;style= &lt;voffset= &lt;width=`，
        /// 见 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/TextMessageValidationTools.cs` 静态构造）逐条 `StringBuilder.Replace(tag, "")`。
        /// 🔴 会话447 核对：原版表**不含** `&lt;b&gt;` / `&lt;i&gt;` / `&lt;color=…&gt;` 等闭合式标签；本方法按**形状**删是**超集**，
        ///    既有断言 `ProfileWindowAssertE12`（要求 `&lt;b&gt;ab&lt;/b&gt;c → abc`）锁着这一档 ⇒ 保留不改（比原版更积极清洗，如实记边界）。
        /// ⚠️ 两条保守做法：`&lt;` 后面带空白的**不删**（多半是正文里的数学小于号）；没有闭合 `&gt;` 的**不删**。</summary>
        public static string StripRichText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf('<') < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch != '<') { sb.Append(ch); continue; }
                int close = s.IndexOf('>', i + 1);
                if (close < 0) { sb.Append(ch); continue; }        // 没有闭合 ⇒ 当普通字符
                bool isTag = true;
                for (int k = i + 1; k < close; k++)
                    if (char.IsWhiteSpace(s[k])) { isTag = false; break; }
                if (isTag) i = close;                              // 整段丢掉（连 '>' 一起跳过）
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        /// <summary>关掉改名窗（提交与取消都走这里）。</summary>
        public void CloseNameWindow()
        {
            var pl = PointerLayer.Instance;
            if (pl != null && pl.TextEditing) pl.EndText(false);
            if (_nameWin != null) _nameWin.gameObject.SetActive(false);
            RefreshNameField();
        }

        /// <summary>自检入口：**直接提交一个名字**（批处理里敲不出键盘 ⇒ 这是两个入口之一，另一个是 `CommitNameWindow`）。</summary>
        public void UiSetName(string s) { ApplyName(s); }

        void OnCopyPlayerId()
        {
            // 原版（`ProfileTab.__c__DisplayClass11_0___Initialize_b__0.c:20-23`）：写剪贴板 `PlayfabId` + `UIMessageController.ShowMessage("Settings/CopiedToClipboard", 1)`（**白档**横幅）—— 全落在这个口里（类尾）；B89-E16c 2026-10-28
            CopyPlayerIdToClipboard();
        }

        /// <summary>点头像 ⇒ **切到 `Avatar` 页**（🆕 2026-10-24 E12 · P0-4 —— 原来这里只打一行日志）。
        /// <para>判据 = `decomp_full/ProfileTab__&lt;Start&gt;b__9_0.c`：`GameWindowWithTabs.ChangeTab&lt;object&gt;(this,
        /// DAT_1842d1918)`（前面还有一道 `*(ProfileTab+0xa0)+0x10 != 0` 的布尔闸 —— 那一格是哪个字段**还没解出**，
        /// 如实记着）。**目标页签本身是确定的**：`RankedTab__&lt;Initialize&gt;b__10_0.c` 用的是**同一个元数据常量
        /// `DAT_1842d1918`**，而那一处已经定成 `AvatarTab`（`资料/普查产出_0927/档案窗_Profile页.md` §C·1 第 4 条，
        /// 本项目 `RankedTab.OnAvatarClick` 就照它做的）。</para>
        /// <para>⚠️ 走宿主窗的 `tabButtons.Click(i)` 而不是直接 `ChangeTab` —— 否则左栏高亮会停在原来那一键
        /// （同 `MissionRerollPopup` 那条先例；`TabButtons.Click` 内部就是 `window.ChangeTab(CurrentType)`）。</para></summary>
        public void GoToAvatarTab()
        {
            if (Win == null || Win.tabButtons == null)
            {
                Debug.LogWarning("[Profile] 点头像要切 `Avatar` 页，但拿不到宿主窗的 `tabButtons` ⇒ 切不了（不许静默）");
                return;
            }
            for (int i = 0; i < PlayerProfileWindow.Tabs.Length; i++)
                if (PlayerProfileWindow.Tabs[i].Node == "Avatar Button")
                {
                    Win.tabButtons.Click(i);
                    Debug.Log("[Profile] 点 `Profile` 页的头像 ⇒ 切到 `Avatar` 页"
                            + "（原版 `ProfileTab.<Start>b__9_0` → `ChangeTab<AvatarTab>`）");
                    return;
                }
            Debug.LogWarning("[Profile] `PlayerProfileWindow.Tabs` 里找不到 `Avatar Button` ⇒ 切不了页（不许静默）");
        }

        /// <summary>当前该显示哪张头像 —— 🔴 **2026-09-27 收口：读的是全工程唯一那一份**
        /// （`ProfileData.AvatarArt`）。原来这条要**绕到 `Avatar` 页那个实例**上取
        /// （`Win.Page(...) as AvatarTab`）—— 那扇页没建出来 / 档案窗没开过时就取不到，
        /// 而且主菜单**顶栏**那块头像是**另一处在读**，两处各读各的（`PlayerName` 收口那次同一个病）。
        /// ⚠️ 建的时候**必须把真名传进去**：`CosmeticRect(…, null, …)` 会走 `MenuDraw.Rect` 的
        ///    「`tex == null` ⇒ 不建」那条路返回 null，**那一层就根本不存在**（2026-09-27 自检当场抓到）。</summary>
        string CurrentAvatarArt()
        {
            return ProfileData.AvatarArt;
        }

        /// <summary>把「我是谁」刷一遍：玩家名 + **已装备的称号** + 头像（原版 `Initialize` 每次 `OnOpen` 重跑一次）。</summary>
        public void RefreshIdentity()
        {
            if (_playerName != null) _playerName.SetText(ProfileData.PlayerName);
            // 🆕 2026-10-22（P1）：称号页装备完再切回本页要看到新值（`ChangeTab` 会调 `OnOpen`）
            if (_playerTitle != null) _playerTitle.SetText(ProfileData.TitleName);
            if (_playerTitleWa != null) _playerTitleWa.SetText(ProfileData.TitleName);
            string art = CurrentAvatarArt();
            if (_avatarArt != null)
            {
                var tex = string.IsNullOrEmpty(art) ? null : CardArt.Cosmetics(art);
                if (tex != null) { _avatarArt.SetTexture(tex); _avatarArt.gameObject.SetActive(true); }
                else
                {
                    _avatarArt.gameObject.SetActive(false);
                    // 不许静默：立绘没取到就说出来
                    Debug.LogWarning("[Profile] `Player Info` 的立绘取不到（" + (art ?? "清单为空") + "）—— 那一层不画");
                }
            }
            // 会话447：头像边框也跟着已装备那条刷（原版 `AvatarDisplay.ChangeBorder` 每次 Initialize 重设 border.sprite；
            //   本页 `OnOpen → Initialize` 与头像页 `ToggleAvatarBorder → SetCurrentItem → RefreshDisplays` 同一口径）。
            //   旧码只在 Build 时取一次 `AvatarTab.BorderArtName()` ⇒ 换边框后切回「个人资料」仍贴旧框，直到整窗重建。
            if (_avatarBorder != null)
            {
                string bArt = AvatarTab.BorderArtName();
                var bTex = string.IsNullOrEmpty(bArt) ? null : CardArt.MenuUi(bArt);
                if (bTex != null) { _avatarBorder.SetTexture(bTex, true); _avatarBorder.gameObject.SetActive(true); }
                else
                {
                    _avatarBorder.gameObject.SetActive(false);
                    Debug.LogWarning("[Profile] `Player Info/Avatar Item Small` 的头像边框图取不到（" + (bArt ?? "<空>") + "）—— 那一层不画");
                }
            }
            // 🆕 2026-10-26（批次 4 · F7 · 任务 ④）：等级那一格也跟着刷 —— 原版是
            //   `PlayerProfileUIController.OnCollectorLevelUpdate`（升级信号）驱动；我们没信号层 ⇒
            //   **每次开页（`OnOpen`）重读同一个口**，与顶栏 / 排位页一致。
            if (_levelLabel != null) _levelLabel.SetText(PlayerLevelText);
            RefreshNameField();
        }

        /// <summary>🆕 **2026-10-26（批次 4 · F7 · 任务 ④）**：本页 `Player Level Text` 那颗字。
        /// ⚠️ 声明在**类尾**（`CLAUDE.md` §三「新成员追加到类尾」）—— 本页既有成员的行号一个不动。</summary>
        Label _levelLabel;

        // ============================================================ 🆕 2026-10-27（C5 批 · 账 438）
        // 🔴 纪律：这一段**追加在类尾**（本页既有成员的行号一个不动）。

        /// <summary>= 原版 `ProfileAllianceDisplay.Initialize(ProfileAllianceInfo info)` 的**那一支** ——
        /// 🔴 **按真跑的那一份施工**：`ProfileAllianceDisplay.Initialize` 全库**零调用点**，真正在跑的是
        /// `ProfileNameTitleSection` 里那段内联同款（判据 `out_cpp2il_dev_ilspy/ProfileNameTitleSection.cs:126-146`）：
        /// **`AllianceName` 非空** ⇒ `AllianceRatingDisplay.Initialize(Rating, null, disableIfZero: false, …)`
        /// （**零值也显示、不隐藏**）；**空** ⇒ 只把那个 rating 显示件 `SetActive(false)`。
        /// <para>⚠️ 本地没有联盟 ⇒ 出厂走「空」那一支（`Alliance Name` 保持 prefab 占位串 `Alliance Name`）。
        /// 数据源 = `SocialData.AllianceName`（与账 93/95 **同一份**，⛔ 别各写一份）；
        /// 评级文本本地无源 ⇒ 保持 `------`（原版 `RateEmpty`）。</para></summary>
        public void SetAllianceInfo(string name, string ratingText)
        {
            Transform al = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Alliance Info") { al = t; break; }
            if (al == null)
            {
                Debug.LogWarning("[Profile] 找不到 `Alliance Info` 节点 ⇒ `SetAllianceInfo` 什么都没做（⛔ 不静默）");
                return;
            }
            var nm = al.Find("Alliance Name");
            var nmLb = nm != null ? nm.GetComponent<Label>() : null;
            if (nmLb != null) nmLb.SetText(string.IsNullOrEmpty(name) ? PlaceholderAlliance : name);

            var rt = al.Find("Alliance Rating Display");
            bool hasName = !string.IsNullOrEmpty(name);
            if (rt != null && rt.gameObject.activeSelf != hasName) rt.gameObject.SetActive(hasName);
            if (hasName && rt != null && !string.IsNullOrEmpty(ratingText))
            {
                var v = rt.Find("Individual rating value");
                var lb = v != null ? v.GetComponent<Label>() : null;
                if (lb != null) lb.SetText(ratingText);
            }
            Debug.Log("[Profile] `SetAllianceInfo(" + (name ?? "null") + ")` ⇒ "
                    + (hasName ? "联盟名 + 评级段**开**（原版内联版：非空才 `AllianceRatingDisplay.Initialize`）"
                               : "评级段**关**、联盟名回占位串（原版内联版：空 ⇒ `SetActive(false)`）"));
        }

        // ============================================================ 复制 Player ID（🆕 2026-10-28 · B89-E16c，追加在类尾；会话453 N-07b：改拷离线本地 ID）
        // 原版判据 = `decomp_full/ProfileTab.__c__DisplayClass11_0___Initialize_b__0.c:20-23`（🥇 全文现读）：
        //   ① `UnityEngine_GUIUtility__set_systemCopyBuffer(PlayfabId)`（**写系统剪贴板**）；
        //   ② `UIMessageController__ShowMessage("Settings/CopiedToClipboard", localize = 1)` —— **白档**横幅
        //      （`ShowMessage` 走 `messageColor` 白；红档是 `ShowError` → `errorColor`，⛔ 别弄反）。
        //   键字面量判据 = `d:/2/tools/il2cpp_out/stringliteral.json` 的 `0x42448C8`；该键在 `official_loc_13lang.json` 现读**命中**。
        // 🔶 自己设计（非原版）：原版拷服务器下发的 `PlayfabId`；本仓离线没有那条账户域 ⇒ 同一拍改拷 `ProfileData.LocalPlayerId`（离线本地 ID，不是官方账户 id）。
        /// <summary>点 `PlayerId` 那一颗 ⇒ 复制 + 一条白档提示（原版 `ProfileTab.<Initialize>b__11_0` 的交互口径）｜🔶 自己设计（非原版）：拷的是 <see cref="ProfileData.LocalPlayerId"/>（离线本地 ID，不是 PlayFabId）；写剪贴板抛异常（无头环境）⇒ 出声、不弹「已复制」。其余照原版：写系统剪贴板 + 白档横幅。</summary>
        void CopyPlayerIdToClipboard()
        {
            string id = PlayerIdForCopy();
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[Profile] 复制 Player ID：离线本地 ID 取不到 ⇒ 剪贴板**没写**、也**没弹**「已复制」（⛔ 不编假值）");
                return;
            }
            try { GUIUtility.systemCopyBuffer = id; }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Profile] 复制 Player ID：当前环境写不了系统剪贴板（" + e.GetType().Name + "：" + e.Message
                               + "）⇒ 不弹「已复制」（⛔ 不骗玩家）");
                return;
            }
            bool shown = MessageToast.Show("Settings/CopiedToClipboard", true);   // 白档（原版 `ShowMessage`，⛔ 不是 `ShowError`）
            Debug.Log("[Profile] 离线本地 Player ID 已写进系统剪贴板（" + id.Length + " 字符；🔶 自己设计（非原版）：离线本地 ID，不是 PlayfabId）；提示横幅 "
                    + (shown ? "已弹" : "**没弹**（壳里没有 `MessageToast` 宿主 —— 那一步已经出过声）"));
        }

        /// <summary>要复制的 Player ID —— **全仓唯一来源口**（点 `PlayerId` 与将来的账户域都读它）：🔶 自己设计（非原版）= 离线本地 ID
        /// <see cref="ProfileData.LocalPlayerId"/>（`LOCAL-` + 12 位 Crockford Base32），**不是 PlayFabId**；原版这一格是 `PlayerDataManager` 的服务器下发值。</summary>
        static string PlayerIdForCopy()
        {
            return ProfileData.LocalPlayerId;
        }

        /// <summary>自检口（B89-E16d 追加在类尾；⛔ 生产路径别调）：`CopyPlayerIdToClipboard` 的公开转发 —— Editor 是另一个程序集，私有方法调不到。</summary>
        public void CopyPlayerIdForTest() { CopyPlayerIdToClipboard(); }

        // ============================================================ `Forge Profile Container` 的三处数据（2026-10-28 · B90-N1 补）
        //
        // 判据（第一权威，逐句）→ `decomp_full/ForgePlayerContainer__OnInitialize.c:1-150`（2026-10-28 现读）：
        //   ① `title.text = I2("PlayerProfile/HighestForgeLevel")` —— 已在 `BuildEventContainer` 落地（那一格的行 `:1221-1222`）；
        //   ② `army = Forge.GetArmy()`（虚表 `+0x1b8`）→ `ArmyUtilities.GetArmyIcon(army)` → `armyIcon.sprite = 那张图`；
        //   ③ `armyName.text = GameStaticData.CardArmyToString(army)`；
        //   ④ `level.text = string.Format(I2(<等级词条>), forge.<等级>)`（等级读的是 Forge 对象 `plVar5[4]+0x34`）；
        //   ⑤ **三件的 `enabled = (那张阵营图取到没有)`**（`.c` 里 `bVar10 = sprite != null`）——
        //      取不到 ⇒ `set_enabled(false)` 三件、**直接 return**（`armyName`/`level` 都不写）。
        //
        // 我们的等价物（全都是**唯一一份**的表，⛔ 别在这另建第二张）：
        //   `ForgeData.Selected`（本地锻造进度里选中的阵营）· `ForgeData.LevelOf`（那一格的已领等级）·
        //   `ArmyIcons.Texture` / `ArmyIcons.LocalizedName`（13 阵营徽记表 + 官方阵营词条，`Core/ArmyIcons.cs`）。
        // ⚠️ 账 `锻造:73` 已就地订正过落点：这一格是 **Profile Tab › Events** 那一格，**与锻造厂页无关**。
        // ⚠️ 零行数变化接法：调用写在 `BuildEvents` 那条既有调用的**同一行末尾**；本方法追加在**类尾**（下方无账落点）。
        // ⚠️ `Badge` 那颗的 `Image` 在 prefab 里是 `<无图>` + **`preserveAspect`**（实读：
        //   `工具/menu_dump.py bundle_menus_assets_all "Forge Profile Container" --depth 4`，
        //   `1198.59,560.73→1321.65,665.02 = 123.07×104.28`）⇒ 这里 `keepAspect: true` 不是我们挑的。
        void FillForgeContainer(Transform ev)
        {
            if (ev == null) return;
            var c = ev.Find("Forge Profile Container");
            if (c == null)
            {
                Debug.LogWarning("[Profile] `Forge Profile Container` 没建出来 ⇒ 那三处数据（徽记/阵营名/等级）没处填。");
                return;
            }

            float top = EvT + EvStep;                    // 与 `BuildEvents` 里那一格同一个 top（507.71）
            var badgeR = new PxRect(1198.59f, top + 53.02f, 1321.65f, top + 157.31f);
            string army = ForgeData.Selected;
            var iconTex = string.IsNullOrEmpty(army) ? null : ArmyIcons.Texture(ArmyIcons.Id(army));
            bool hasIcon = iconTex != null;              // = 原版 `.c` 的 `bVar10`（「那张图取到没有」）

            var badge = c.Find("Badge");
            var nameT = c.Find("ArmyName");
            var levelT = c.Find("Level");

            if (hasIcon && badge != null)
                MenuDraw.Rect(badge, iconTex, badgeR, "Image", Q + L_Art, null, true);
            else if (hasIcon)
                Debug.LogWarning("[Profile] `Forge Profile Container/Badge` 节点不在 ⇒ 阵营徽记没画（⛔ 不静默）。");
            else
                Debug.LogWarning("[Profile] 「最高锻造厂等级」那一格取不到阵营图（army=`" + army
                               + "` · `ArmyIcons` id=" + ArmyIcons.Id(army) + "）⇒ 照原版把徽记/阵营名/等级**三件一起关**。");

            // 三件显隐 = `bVar10`（原版 `Behaviour.set_enabled`；我们这侧的等价物 = `SetActive` ——
            // `Label` 虽是 MonoBehaviour，但「隐藏一行字」在本工程一律走 GameObject 显隐，别混两套）
            if (badge != null) badge.gameObject.SetActive(hasIcon);
            if (nameT != null)
            {
                nameT.gameObject.SetActive(hasIcon);
                var lb = nameT.GetComponent<Label>();
                if (lb != null) lb.SetText(hasIcon ? (ArmyIcons.LocalizedName(army) ?? "") : "");
            }
            if (levelT != null)
            {
                levelT.gameObject.SetActive(hasIcon);
                // 原版只在 `bVar10` 为真时才写这一行（`.c`：`bVar10 == false` 直接 return）；
                // 为假时保留 `BuildEventContainer` 已经写好的空态（`词条 + '-'`），⛔ 不编一个 0 级
                var lb = levelT.GetComponent<Label>();
                if (lb != null && hasIcon)
                    lb.SetText(string.Format(TermOr(EvLevelTermOther, ""), ForgeData.LevelOf(army)));
            }
        }

        // ============================================================ 账 `个人资料_成就_排行:1367` · `WarlordMasteryContainer.OnInitialize`
        // 判据（会话445 复核：`decomp_full/WarlordMasteryContainer__OnInitialize.c:35-137` ＋
        //       `cpp2il/out_il2csharp/Assembly-CSharp/WarlordMasteryContainer.cs:27-57` ＋
        //       `取证/会话440/D4_p2/原版P2静态取证.md` §B）：
        //   ① `components.title.text = Loc("PlayerProfile/HighestWarlordMastery")`（`BuildEventContainer` 已写，本法不重复）
        //   ② `highestGroup = ListExtensions.GetMax(context.GetVictoryCounters(), kv => kv.Value.totalVictories)`
        //        —— **不是** `OrderByDescending().FirstOrDefault()`：GetMax 的 Aggregate 比较器 `f(i1).CompareTo(f(i2)) > 0 ? i1 : i2`
        //        ⇒ 平手取**后枚举到**的那一项；空字典 ⇒ `default(KeyValuePair)`（或 GetMax 自身先抛）。
        //   ③ 原版随后 `logs.FirstOrDefault(x => … highestGroup.Value.victoriesById.ContainsKey(x.ownHeroName))?.ownHeroName
        //          ?? highestGroup.Value.HighestCardId`（Value 为 null 时谓词/取值直接解引用 null）。
        //   ④ `asset = AssetLocator.GetAsset<RawCardScript>(id); 取不到 ⇒ GetAsset<RawCardScript>("UM47")`
        //        —— `"UM47"` 只兜底「Value 非空但 id 查不到」，**不是零数据兜底**（零数据到不了这一步）。
        //   ⑤ `asset` 非空 ⇒ `armyIcon.sprite = asset.fullHeroSprite` + `armyName.text = asset.GetLocalizedCardName()`
        //   ⑥ `if (highestGroup.Value != null)` 内才写 `level.text = string.Format(Loc("PlayerProfile/VictoriesDisplay"),
        //        Math.Max(totalVictories, 1))` —— `asset == null` 时仍写 level（`LAB_180754cc0`），但 Value 为 null 时早已 NRE。
        //   ⇒ **原版真正零数据（counters 空 / 全 null Value）= NullReferenceException（或 GetMax 更早抛），没有任何空态 UI。**
        //
        // 🔶 自己设计（非原版）：原版空表 NRE、无空态 UI；复刻保留克制降级（仅标题/空）
        //    `counters==null / Count==0 / 全 null Value` 时 `ResolveWarlordMastery` 返回 `default(view)`，`FillWarlordMasteryContainer`
        //    把 Badge/ArmyName/Level 全关，只留 `BuildEventContainer` 的官方标题「战将精通」。**不崩是复刻自选的善意行为，⛔ 不是原版行为**；
        //    不显示 UM47 / 胜利：1 等任何伪造数据（也没有新造「暂无战绩」之类原版不存在的文案）。若产品以后想要可见降级态，须另行标 🔶 并拍板。
        // 🔶 自己设计（非原版）：**数据来源** = 本地 `VictoryCountersStore`（`PlayerDataKey` 第 44 项）+ `BattleLogData`
        //    （原版读的是 `PlayerInfo` —— 那是**服务端下发的玩家对象**，关服后本地永远拿不到）·
        //    为什么必须自定：判据在服务端，本地只有「我们自己累计的」那一份 ·
        //    调度台 2026-10-29 裁定（B94-S4）· 视觉差异：原版 `fullHeroSprite` 我们取 `CardArt.Portrait`（就是同一张立绘）。
        // 🔴 追加在**类尾**（本文件被账按行号引用 ⇒ 既有落点零漂）。

        /// <summary>原版 `AssetLocator.GetAsset&lt;RawCardScript&gt;("UM47")` 那个**字面量兜底**（`.c:85`）。</summary>
        public const string WarlordMasteryFallbackCardId = "UM47";

        /// <summary>`WarlordMasteryContainer.OnInitialize` 的**纯逻辑那一段**（②③④ 三句），与 UI 无关 —— 自检直接喂夹具。
        /// <para>`cardExists` = 原版 `AssetLocator.GetAsset&lt;RawCardScript&gt;(id) != null` 的等价物（注入 ⇒ 不依赖卡池）。</para></summary>
        public struct WarlordMasteryView
        {
            /// <summary>是否得到一组**非空**的最高胜场记录（= 复刻进入原版 ⑤⑥ 展示分支的条件）。
            /// ⚠️ `false` 只表示复刻的 🔶 安全降级（原版空表/全 null 不是「什么都不写」，而是在此之前抛 NRE）；⛔ 别写成原版空态。</summary>
            public bool Has;
            /// <summary>原版 `asset` 解析到的卡 id（= ③ 的结果，④ 的兜底已应用）；没解析出来或 🔶 安全降级 = null。</summary>
            public string CardId;
            /// <summary>`Math.Max(highestGroup.Value.totalVictories, 1)`（原版 ⑥ 的实参）；🔶 安全降级时为 0 且 `Has=false`，调用方不得据此写「胜利：1」。</summary>
            public int Victories;
            /// <summary>`AssetLocator.GetAsset` 取到没有（= 原版 ⑤ 的 `bVar10`）。</summary>
            public bool CardResolved;
        }

        /// <summary>②③④ 三句的等价实现（判据见本节头）。⛔ 期望值一律由调用方/自检给，本函数不读全局态。
        /// <para>🔶 自己设计（非原版）：原版空表 NRE、无空态 UI；复刻保留克制降级（仅标题/空）—— `counters` 为 null/空/全 null Value
        /// 时返回 `default(view)` 而不抛；这不是原版返回 default，只是产品选择不崩宿主且不伪造内容。</para></summary>
        public static WarlordMasteryView ResolveWarlordMastery(
            System.Collections.Generic.Dictionary<string, VictoryCounter> counters,
            System.Collections.Generic.IList<string> logOwnHeroNames,
            System.Func<string, bool> cardExists)
        {
            var view = default(WarlordMasteryView);
            // 🔶 自己设计（非原版）：原版空表 NRE、无空态 UI；复刻保留克制降级（仅标题/空）。
            // 原版：`GetMax` 空序列得 default(null,null)（或自身抛）→ 后段 `highestGroup.Value...` 解引用 null。这里直接回 default(view)。
            if (counters == null || counters.Count == 0 || cardExists == null) return view;

            // ② 原版 `ListExtensions.GetMax(data, kv => kv.Value.totalVictories)`（Aggregate：`f(i1).CompareTo(f(i2)) > 0 ? i1 : i2`）
            //    ⇒ 平手取**后枚举到**的那一项（`>=` 更新）；旧注释写 `OrderByDescending().FirstOrDefault()` + 取先枚举项是误述，已订正。
            //    宽容偏离：原版 selector 对 `kv.Value==null` 直接 NRE，复刻跳过该条并标非原版（不故意复刻崩溃）。
            System.Collections.Generic.KeyValuePair<string, VictoryCounter> best = default(System.Collections.Generic.KeyValuePair<string, VictoryCounter>);
            bool got = false; int bestN = int.MinValue;
            foreach (var kv in counters)
            {
                if (kv.Value == null) continue;                       // 原版这一格会 NRE（`kv.Value.totalVictories`）
                if (!got || kv.Value.totalVictories >= bestN) { best = kv; bestN = kv.Value.totalVictories; got = true; }   // 平手取后枚项 = GetMax 比较器
            }
            if (!got) return view;                                  // 🔶 全 null Value：原版 GetMax selector 已 NRE；复刻安全降级

            // 以下 = 原版 ⑤⑥ 的「Value 非空」分支（`if (*(longlong*)(displayContext+0x18) != 0)` 才进入）。
            view.Has = true;
            view.Victories = Mathf.Max(best.Value.totalVictories, 1);   // ⑥ `Math.Max(totalVictories, 1)`

            // ③ 先看战斗日志（`ownHeroName` 在这位督军的 `victoriesById` 里 ⇒ 用他），否则退回 `HighestCardId`
            string id = null;
            var byId = best.Value.victoriesById;
            if (logOwnHeroNames != null && byId != null)
                for (int i = 0; i < logOwnHeroNames.Count; i++)
                {
                    var n = logOwnHeroNames[i];
                    if (!string.IsNullOrEmpty(n) && byId.ContainsKey(n)) { id = n; break; }
                }
            if (string.IsNullOrEmpty(id)) id = best.Value.HighestCardId;

            // ④ `GetAsset(id) ?? GetAsset("UM47")`
            if (!string.IsNullOrEmpty(id) && cardExists(id)) { view.CardId = id; view.CardResolved = true; }
            else if (cardExists(WarlordMasteryFallbackCardId)) { view.CardId = WarlordMasteryFallbackCardId; view.CardResolved = true; }
            else view.CardId = id;                                    // 两支都取不到 ⇒ 只写 ⑥（原版同形）
            return view;
        }

        /// <summary>把「战将精通」那一格填上（原版 `WarlordMasteryContainer.OnInitialize` 的 UI 那一半）。
        /// <para>⚠️ 零行数变化接法：调用写在 `BuildEvents` 那条既有调用的**同一行末尾**；本方法在**类尾**（下方无账落点）。</para></summary>
        void FillWarlordMasteryContainer(Transform ev)
        {
            if (ev == null) return;
            var c = ev.Find("Warlord  Mastery Container");            // ⚠️ 两个空格是原版真值
            if (c == null)
            {
                Debug.LogWarning("[Profile] `Warlord  Mastery Container` 没建出来 ⇒ 战将精通那三件没处填。");
                return;
            }

            var counters = VictoryCountersStore.Load();
            var cards = RuleEngine.CardDatabase.Load();
            // 原版 `context.Logs` = 服务端战报；我们的等价物 = `BattleLogData`（`DisplayRows()` 会先 `EnsureLoaded`）
            var logs = new System.Collections.Generic.List<string>();
            try
            {
                var rows = BattleLogData.DisplayRows();
                if (rows != null) for (int i = 0; i < rows.Count; i++) if (rows[i] != null) logs.Add(rows[i].OwnHeroName);
            }
            catch (System.Exception ex) { Debug.LogWarning("[Profile] 战将精通：读本地战报失败（" + ex.GetType().Name + "）⇒ 只走 `HighestCardId` 那一支"); }

            var view = ResolveWarlordMastery(counters, logs, id => RuleEngine.CardDatabase.FindById(cards, id) != null);

            float top = EvT;                                          // 与 `BuildEvents` 里那一格同一个 top
            var badgeR = new PxRect(1397.12f, top - 233.32f, 1837.12f, top + 206.68f);   // warlord 那格 Badge = 440×440

            var badge = c.Find("Badge");
            var nameT = c.Find("ArmyName");
            var levelT = c.Find("Level");

            RuleEngine.CardDef def = (view.CardResolved && !string.IsNullOrEmpty(view.CardId)) ? RuleEngine.CardDatabase.FindById(cards, view.CardId) : null;
            Texture2D iconTex = def != null ? CardArt.Portrait(def.Id) : null;
            if (iconTex == null && def != null) iconTex = ArmyIcons.Texture(ArmyIcons.Id(def.Faction));
            bool hasIcon = iconTex != null;                            // = 原版 ⑤ 的 `bVar10`

            if (hasIcon && badge != null)
                MenuDraw.Rect(badge, iconTex, badgeR, "Image", Q + L_Art, null, true);
            else if (hasIcon)
                Debug.LogWarning("[Profile] `Warlord  Mastery Container/Badge` 节点不在 ⇒ 战将立绘没画（⛔ 不静默）。");
            else
                Debug.LogWarning("[Profile] 「战将精通」那一格解析不到卡图（id=`" + (view.CardId ?? "null")
                               + "` / 兜底 `" + WarlordMasteryFallbackCardId + "` 也不在卡池）⇒ 照原版只写胜利数、立绘与名字留空。");

            if (badge != null) badge.gameObject.SetActive(hasIcon);
            if (nameT != null)
            {
                nameT.gameObject.SetActive(hasIcon);
                var lb = nameT.GetComponent<Label>();
                if (lb != null) lb.SetText(hasIcon ? ((def.NameZh ?? def.Name) ?? "") : "");
            }
            // ⑥ 原版在 `Value != null` 分支内写；`asset == null` 那一支也走到（`LAB_180754cc0`），但空表早在 ③ 之前就 NRE，不存在「空表也写1」。
            //    复刻 `view.Has` 只在这条非空分支为 true ⇒ 空表不会显示伪造的「胜利：1」/UM47；这是 🔶 克制降级，不是原版空态。
            if (levelT != null && view.Has)
            {
                levelT.gameObject.SetActive(true);
                var lb = levelT.GetComponent<Label>();
                if (lb != null) lb.SetText(string.Format(TermOr(EvLevelTermWarlord, ""), view.Victories));
            }
            else if (levelT != null)
                levelT.gameObject.SetActive(false);                    // 没有战报档 ⇒ 保留 `BuildEventContainer` 的空态但不显示假的 0
        }

        // ============================================================ 账 `个人资料_成就_排行:91` · `CampaignProfileContainer.OnInitialize`
        // 判据（🥇 `decomp_full/CampaignProfileContainer__OnInitialize.c` 2026-11-01 现读，逐句；`cpp2il/out_il2csharp/…/CampaignProfileContainer.cs` 交叉）：
        //   ① `army = campaign.Data.Army`（虚调用 `+0x1b8`）→ `armyIcon.sprite = ArmyUtilities.GetArmyIcon(army)`（`+0x28`）
        //   ② `armyName.text = GameStaticData.CardArmyToString(army)`（`+0x38`）
        //   ③ `background.sprite = ArmyUtilities.GetArmyMediumBackGround(army)`（`+0x30`）
        //   ④ `level.text = string.Format(Loc("PlayerProfile/LevelDisplay"), <已领节点数>)`（`+0x40`）——
        //      值 = `((List<string>)(campaign.SaveGame(+0x20) + 0x30 /*NodesCollected*/))._size`（列表 `+0x18`）。
        //      链的每一跳都有判据：`LiveOpsEvent.LoadEventData` 写 **Data→+0x18 / SaveGame→+0x20**
        //      （`out_cpp2il_dev_ilspy/Everguild.LiveOps/LiveOpsEvent.cs:701-730` 的 `this+24` / `this+32` 与
        //       `UpdateCachedSave((LiveOpsEventPersistence)obj4)`）· `CampaignPersistence.NodesCollected` 在 **+0x30**
        //      （`CampaignPersistence` ctor 把 `new List<string>()` 写 `this+48`；`Campaign__CollectRewards` 基础档那一支
        //      `Add` 到 `+0x30`、高级档那一支到 `+0x38`）· `List<T>._size` 在 **+0x18**（`_items` 0x10 / `_version` 0x1C）。
        //      ⚠️ **原版数的是【条目】**（可重复节点重复领会再加一条）；我们本地只有 `bool` 表 ⇒ 用 `CampaignData.ClaimedCount`（**去重**格数）。
        //   ⑤ 没有战役时 `Behaviour.set_enabled(armyIcon/armyName/level, false)` —— 三件一起关（`bVar11` = 事件数据带 eventId）
        // 本仓等价物：`CampaignData.Selected`（= 选中的阵营；落盘 `SaveKeys.ActiveCampaign`）·
        //   `ArmyIcons.Texture` / `ArmyIcons.LocalizedName`（= `GetArmyIcon` 那张徽记表 / `CardArmyToString` 那一列官方词条）。
        // 🔶 自己设计（非原版）：**④ 的数据来源** = 本地 `CampaignData.ClaimedCount`（我们自己的战役进度存档）——
        //   原版读的是 `PlayerInfo.MainCampaignPersistence`（**服务端**下发的玩家对象，关服后本地永远拿不到）·
        //   为什么必须自定：判据在服务端，本地唯一等价物就是这份进度表 · 调度台 2026-11-01 派 `B115_W18` 施工 ·
        //   视觉差异：只有「可重复节点被重复领取」时比原版少（原版数条目、我们数格）。
        // ⚠️ ③ 底图已在 `BuildEvents` 里按 `PurchasePremiumWindow.ArmyBackgroundArt` 取（本方法不重复）。
        void FillCampaignContainer(Transform ev)
        {
            if (ev == null) return;
            var c = ev.Find("Campaign Profile Container");
            if (c == null)
            {
                Debug.LogWarning("[Profile] `Campaign Profile Container` 没建出来 ⇒ 「当前战役」的徽记/阵营名/等级没处填。");
                return;
            }

            float top = EvT + EvStep * 2f;                    // 与 `BuildEvents` 里那一格同一个 top
            // `Badge` 的框 = `Player Profile Window.prefab` 的 `Campaign Profile Container/Badge`
            //   （RT 224278792506960236：中心锚 + `anchoredPosition (-192.5,-17.6701)` + `sizeDelta 123.0651×104.2845`；
            //    Image `114174782033829093`：`m_Sprite = 0`（运行期才填）/ `m_Color = (1,1,1,1)` / **`m_PreserveAspect = 1`** / `m_Type = 0`）
            //   ⇒ `keepAspect: true` 不是我们挑的。
            var badgeR = new PxRect(1198.59f, top + 53.02f, 1321.65f, top + 157.31f);
            string army = CampaignData.Selected;
            bool has = !string.IsNullOrEmpty(army);
            string name = has ? (ArmyIcons.LocalizedName(army) ?? "") : "";
            var iconTex = has ? ArmyIcons.Texture(ArmyIcons.Id(army)) : null;
            if (has && name.Length == 0)
                Debug.LogWarning("[Profile] 「当前战役」格的阵营名查不到（army=`" + army + "` · `ArmyIcons` id="
                               + ArmyIcons.Id(army) + "）⇒ 照原版把这一格留空（⛔ 不静默、也不编一个名字）。");
            if (has && iconTex == null)
                Debug.LogWarning("[Profile] 「当前战役」格的阵营徽记图取不到（army=`" + army + "` · `ArmyIcons` id="
                               + ArmyIcons.Id(army) + "）⇒ 那一格不画徽记（⛔ 不静默；原版 `GetArmyIcon` 给 null 时同样什么都不画）。");

            var badge = c.Find("Badge");
            var nameT = c.Find("ArmyName");
            var levelT = c.Find("Level");

            // ① 徽记：原版在 `if (bVar11)` 里无条件 `set_sprite` ⇒ 取不到图时我们**不编**，出声。
            if (iconTex != null && badge != null)
                MenuDraw.Rect(badge, iconTex, badgeR, "Image", Q + L_Art, null, true);
            else if (iconTex != null)
                Debug.LogWarning("[Profile] `Campaign Profile Container/Badge` 节点不在 ⇒ 阵营徽记没画（⛔ 不静默）。");

            // ⑤ 三件的显隐 = `has`（原版 `Behaviour.set_enabled`；我们这一侧的等价物是 `GameObject` 显隐）
            if (badge != null) badge.gameObject.SetActive(has);
            if (nameT != null)
            {
                nameT.gameObject.SetActive(has);
                var lb = nameT.GetComponent<Label>();
                if (lb != null) lb.SetText(name);
            }
            else
                Debug.LogWarning("[Profile] `Campaign Profile Container/ArmyName` 节点不在 ⇒ 「当前战役」的阵营名没画（⛔ 不静默）。");

            // ④ 等级：原版**只在 `if (bVar11)` 里写**（词条 = `PlayerProfile/LevelDisplay`）；没有战役时保留出厂空态并关掉
            if (levelT != null)
            {
                levelT.gameObject.SetActive(has);
                var lb = levelT.GetComponent<Label>();
                if (lb != null && has)
                    lb.SetText(string.Format(TermOr(EvLevelTermOther, ""), CampaignData.ClaimedCount));
            }
            else
                Debug.LogWarning("[Profile] `Campaign Profile Container/Level` 节点不在 ⇒ 「当前战役」的等级没画（⛔ 不静默）。");
        }

        // ============================================================ 类尾追加（B143-W9 · 2026-11-05）
        /// <summary>`Ranking/{Current,Highest} Rank/Content/footer/Highest Faction Rating ▸ Rating Text` 下面那颗
        /// `Individual rating value` —— 以前**整颗没建**（父件只建了空壳）。
        /// ✅ 已复刻（2026-11-05 · B143-W9 · 判据 `判据/B90_N2_小屏字号实例.tsv` = **45.0/0**）。
        /// <para>几何（`Player Profile Window.prefab` 现读，`menu_dump … --depth 12`）：父件 `Highest Faction Rating`
        /// = `179.3,617.8 → 534.8,657.6`；`Rating Text` 左沿 = 父左沿 **+177.7** · 上沿 = 父上沿 **−9.7** · 高 **59.17**；
        /// 值节点左沿 = 父左沿 **+297.7**。⚠️ `Rating Text` 的序列化宽是 **0**（内层 TMP 由自适应撑开）
        /// ⇒ 我们取**右边缘 = 父件右边缘**（宽 57.7；这一档是我们推的，原版静态读不到宽）。</para>
        /// <para>⚠️ 父件出厂 INACT（`RankingDisplay.displayRating` 那一族运行期才点亮）⇒ 这一颗永远不可见；
        /// 占位串照同页兄弟用 <see cref="Dash6"/>。</para></summary>
        void BuildHighestFactionRatingValue(Transform hf, PxRect hfR)
        {
            var rtR = new PxRect(hfR.x1 + 177.70f, hfR.y1 - 9.70f, hfR.x2, hfR.y1 - 9.70f + 59.17f);
            var rt = Node(hf, "Rating Text", rtR);
            var valR = new PxRect(hfR.x1 + 297.70f, rtR.y1, hfR.x2, rtR.y2);
            var lb = Text(rt, Dash6, valR, Color.white, "Individual rating value",
                          40f, L_Text, autoFit: true, autoMinPx: 18f, alignLeft: true, wrap: true,
                          autoMaxPx: 40f, basePx: 31.3799991607666f, face: TmpFont.Face.LatinCardBody);
            if (lb != null) lb.SetSmallScreenFontSizes(45f, 0f);   // 小屏两格 = 45.0/0（TSV 现读）
        }

        // ============================================================ 类尾追加（会话447 · 账户界面域 D4 · ChooseNameWindow 交互补全）
        /// <summary>`ChooseNameWindow/Change Name Button/ChangeNameHit` 上的那颗 `WindowButton`（原版 `changeNameButton`）。
        /// 原版 `ChangeNameWindow.Open` 首句 `changeNameButton.interactable = false`，`Awake` 的 `m_OnValueChanged` 每次按
        /// 「清洗后 len&gt;2 ∧ 付得起 ∧ ≠ 当前名」写它；本字段就是我们的等价物（`Interactable=false` 时 `WindowButton.Click`
        /// 不派发并走既有灰态）。声明在类尾：不挪本文件既有成员的账落点行号。</summary>
        WindowButton _nameCommitBtn;

        /// <summary>本页 `Player Info/Avatar Item Small/Image Container/Border` 的头像边框层（原版 `AvatarDisplay.avatarHolder` 同族）。
        /// 会话447：`RefreshIdentity` 跟 `AvatarTab.BorderArtName()` 重贴（换边框后切回本资料页立即生效）。</summary>
        ImageQuad _avatarBorder;
    }
}
