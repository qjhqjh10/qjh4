// AllianceMemberOptionsPopup.cs — **联盟成员操作面板**（原版 `AllianceMemberOptionsPopup : GameWindow`）
//
// ============================ 出处（唯一正本）============================
// prefab：`d:/2/新解包资源/assets_full/bundle_menus_assets_all/` 根 GO `Member Options Panel`
//   · 窗口参数 MB = `MonoBehaviour_2699463439353286802` 的**兄弟件**（本扇那一颗由 pid 反查，
//     见下面「窗参」—— 与 `GenericOptionsPanel` 同一个骨架、**没有 `Template`**）；
//   · 逐节点几何 = `python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "Member Options Panel" --depth 12 --md`
//     （绝对框与 `--relative` 框两份都核过）；
// 行为 = 反编译 `d:/2/tools/decomp_full/AllianceMemberOptionsPopup__{Awake,Open,Close,ShowConfirmation}.c`
//   ＋ 字段偏移表 `dump.cs`（`TypeDefIndex 2543`；`GroupMember` = 2526 / `GroupRole` = 2527）。
//
// ============================ 窗参（MB 逐字段实读）============================
// `type = 1`(Popup) · `windowsPlacement = 15`(Popup) · `closeOnESC = 1` · `updateNavPanel = 0` ·
// `extraScaleSmallScreen = 1.0`（= **不覆盖**；烤着的是 `menuScale = 1.35`，同 `GenericOptionsPanel`）·
// `openSound/closeSound = null`、`useDefaultCloseSoundIfNull = 1`。
// 八个字段各指哪个节点（`dump.cs` 的偏移表 + prefab 的 pid 反查，8/8 逐个对上）：
//   `playerName(+0x70) → Name` · `addAsFriendButton(+0x78) → Add as a friend` · `viewProfileButton(+0x80) → Profile`
//   `promoteButton(+0x88) → Promote` · `demoteButton(+0x90) → Demote` · `kickPlayerButton(+0x98) → Kick`
//   `quitButton(+0xA0) → Quit` · `challengeButton(+0xA8) → Challenge` · `DEBUG_ADDSKULLS(+0xB0) → Debug Add Skulls`
//   ⚠️ **字段顺序 ≠ 兄弟序**（`Challenge` 是**第一颗**子件，却挂在 `+0xA8` 上）⇒ 建树按 `m_Children`，
//   映射按字段表，两件事分开读（同 `TrophyInfoPopup` 那条「七字段各指哪个节点」的口径）。
//
// ============================ 🔴 原版的显隐模型（`Open()` 逐句读出来的）============================
// 设 `me` = 本机玩家的 `GroupMember`、`m` = 被选中的那一员：
//   · `sameGroup  = String.Equals(me.groupId, m.groupId)`      （两个 `+0x20`）
//   · `outrank    = sameGroup && m.role < me.role`             （`role` = `GroupMember.+0x48`，枚举 `GroupRole`）
//   · `isSelf     = myPlayfabId == m.id`                       （`+0x10`；`myPlayfabId` = 单例的 `+0x328`）
//   · `isFriend   = FriendsData.IsFriend(m.id)`
// 于是（**每条四个字段的来源都写在同一行**）：
//   `Challenge`        = `!isSelf`
//   `Add as a friend`  = `!isSelf && !isFriend`
//   `Profile`          = `!isSelf`
//   `Promote`          = `outrank && role < 3 (Leader)`
//   `Demote`           = `outrank && role > 0 (Member)`
//   `Kick`             = `outrank`
//   `Quit`             = `isSelf`
//   `Debug Add Skulls` = **永远关**（`Awake()` 第一句：`DEBUG_ADDSKULLS.gameObject.SetActive(false)`）
// 另外 `Open()` 还会把 `Promote` 那颗的**文字**按 role 换掉：
//   `role == 2 (Admin)` ⇒ I2 词条 **`SocialMenu/Alliances/TransferLeadership`** · 否则 ⇒ **`SocialMenu/Alliances/Promote`**
//   （两个 term key 从二进制字面量表实读：`stringliteral.json` 的 `0x184253cb0` / `0x184253ab0`）。
//   🆕 **2026-12-27（会话454）订正**：官方词条表早已在本地 `Resources/official_loc_13lang.json`（10,862 键 × 13 语）。
//   运行期全部七颗可见钮都走 `Loc.T(官方键)`（`BtnTerm` / `BtnLabel` / `Apply`）；prefab 出厂 TMP 原文
//   （`Retar` / `Perfil` / `Añadir como amigo` … 西语占位串）只在 `Buttons[].Label` 留档，⛔ 不再上屏。
//
// ============================ 🔴 三处「照原版自己的分支」 ============================
// ① **`Debug Add Skulls` 运行期恒关**（`Awake()`）—— prefab 出厂 `act = T`、字段 `m_Enabled = 1`，
//    **它是靠代码关的**。我们照运行期那一档建（关），并在断言里两态都钉。
// ② **`Template` 这一扇根本没有**（根的直接子件只有 5 个：`Menu Dark Background` / `bg shadow` / `bg` /
//    `Name` / `Buttons`）—— ⛔ 别照 `GenericOptionsPanel` 顺手补一颗。
// ③ 🔴 **地板的 `Menu Dark Background` 的 `Image.m_Color` 是 `(0,0,0,0)` —— `a = 0`，整块透明**
//    （与 `GenericOptionsPanel` 逐值相同；同族别的窗是 `(0,0,0,0.773)`）。它只**吃点击**
//    （uGUI 的 `Graphic.Raycast` 不看 alpha，`m_RaycastTarget = 1` 就够）。⛔ 别顺手改成 0.773。
//    ⚠️ **两扇唯一的差**：本扇的 `BackgroundOverDrawController` 是**启用**的（`GenericOptionsPanel` 那颗被禁）
//    —— 它是一条**全局栈**（`OnEnable` 把栈顶那颗 `Image` 置 `enabled = false`、自己入栈；
//    `OnDisable` 出栈并恢复），管的只是「同一时刻只画最上面那一个整屏底」。
//    **它不写 `m_Color`**（`BackgroundOverDrawController__{OnEnable,OnDisable}.c` 里只 `Behaviour.set_enabled`）
//    ⇒ 透明仍然是透明。🔴 **2026-10-27（B88-E7c）就地订正**：原写「我们**没有**那条栈 ⇒ 如实记，不实现」——
//    **已实现**：`Shell/BackgroundOverDrawController.cs`（显式 `Push`/`Pop` 版，见那里文件头的「为什么不是 OnEnable」）
//    ⇒ 本扇在 `Build()` 里 `Push`、`Close()` 里 `Pop`。可见差仍 **0**（本仓窗与窗不叠整屏底），接上它是把规则落成代码。
//    ⇒ **布局上的差**：`GenericOptionsPanel` 靠 `Start()` 关掉 `Template` ⇒ 根高 61.6；本扇**没有那一件**
//      ⇒ 根高 = `10 + 36.6 + 5 + 515 + 10 = 576.6`（dump 实测 576.6 ✓，**两档同值** —— 这扇没有那个歧义）。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `AllianceMemberOptionsPopup`（`GameWindow` 子类）—— 联盟成员列表里点某一员弹出的操作菜单。
    /// <para>🔴 **它不在任何一页的层带里**：自成一档 **3340–3347**（`GenericOptionsPanel` 3330–3337 之上、
    /// 聊天窗 3300 / 挑战弹窗 3400 之间 —— 层带不许重叠）。</para>
    /// <para>⚠️ **本地走不到这条路**：八个按钮的显隐**全要服务器**（`GroupMember` / `FriendsData` 都在
    /// PlayFab 那侧）⇒ 这扇窗在正常路径上开不出来（`Open()` 里数据为空时原版直接抛）。
    /// 详见 `Shell/AllianceMemberTab.cs` 那条记账。</para></summary>
    public class AllianceMemberOptionsPopup : GameWindow
    {
        // ============================================================ 队列档（本窗自成一档 · 3340–3347）
        public const int QShade = 3340,        // 压暗/吃点击的整屏底（`Menu Dark Background`，**a = 0**）
                         QShadeHit = 3341,     // 上面那件的命中区
                         QBgShadow = 3342,     // `bg shadow`
                         QBg = 3343,           // `bg`（面板底，不透明）
                         QName = 3344,         // `Name`（成员名）
                         QBtnBg = 3345,        // 八颗按钮的底
                         QBtnText = 3346;      // 八颗 `Button Text`
        /// <summary>本窗**内容命中区**那一档。</summary>
        public const int QHit = 3347;

        // ============================================================ 冻结值（全部 dump / MB 实读 · 画布 px）
        public const float W = 387.30f;                       // 根 `sizeDelta.x`
        public const float PadTop = 10f, PadBottom = 10f;     // 根 VLG 的 `m_Padding.m_Top/.m_Bottom`
        public const float Spacing = 5f;                      // 根 VLG 的 `m_Spacing`
        public const float NameH = 36.60f;                    // `Name` 的 `LayoutElement.m_PreferredHeight`
        public const float NameW = 355f;                      // `Name` 的 `m_SizeDelta.x`
        public const float BtnW = 357.30f;                    // 每颗按钮的 `m_SizeDelta.x`
        public const float BtnH = 60f;                        // 每颗按钮的 `LayoutElement.m_PreferredHeight`
        public const float BtnStep = 65f;                     // 60 + `Buttons` 的 `m_Spacing` 5
        public const float BtnTextW = 330.77f, BtnTextH = 86.17f;   // `AspectRatioFitter(3.8386404514312744)` 跑完
        public const float BtnTextDx = 12.6881f;              // 357.3 × 0.0355112
        /// <summary>根在画布 y 向下坐标里的 pivot 点 y = `540 − anchoredPosition.y` = 540 − (−223.3)。
        /// ⚠️ 本扇 pivot 是 **`(0.5, 0)`（底）** —— 与 `GenericOptionsPanel` 的 `(0.5,1)`（顶）**反着**，
        /// 所以「高度变了往哪边长」也反着：这一扇是**往上长**（底沿恒在 763.30）。逐份实读。</summary>
        public const float DefPivotBottomY = 540f - (-223.3f);
        public const float ShadowHalfW = 31.58625f, ShadowHalfH = 39.49215f;
        /// <summary>`bg shadow` 的 `anchoredPosition.x` —— ⚠️ **本扇是 −0.8670044**，而 `GenericOptionsPanel`
        /// 是 −0.8671875（同一个设计值、两份 float 落盘不同）⇒ **逐份实读、别互抄**（铁律 5·c）。</summary>
        public const float ShadowDx = -0.8670044f;
        public const float ShadeW = 4574.60f, ShadeH = 2572.36f;      // 以**面板中心**为中心
        public const float CharWidth = 355f;                          // 未用（留档：`Name` 的框宽见 `NameW`）
        /// <summary>八颗按钮的**竖直步进**下的 `Buttons` 高度 = `60×8 + 5×7 = 515`（dump 实测 515.00 ✓）。</summary>
        public const float ButtonsH8 = 515f;

        public const string ArtShadow = "OctagonUI_Filled_SDF";                  // 128×128 · 九宫 52,52,52,52 · **Sliced**（图在 `Resources/Art/ui_menu/`）
        // ⚠️ **2026-10-18（W3）就地订正（铁律 5）**：本行原来接着写「工程里没有 ⇒ 出声、不画」——
        //   **该图早已在盘上**（`Resources/Art/ui_menu/OctagonUI_Filled_SDF.png`，同 `Editor/ShopScene.cs` 的 `OctagonUI_Filled_SDF` 的订正），
        //   `Tex()` 取得到 ⇒ 这一件**会画**（判据 → `资料/普查产出_1018/P2_弹窗排版_通用活动奖励.md` §16）。
        public const string ArtBg = "40k_topmarquee_currency_display_BW";
        public const string ArtBtn = "UI_Button_Mulligan",
                            ArtBtnHover = "UI_Button_Mulligan_hover",
                            ArtBtnPressed = "UI_Button_Mulligan_Pressed";
        public const float BtnTextFont = 35f, BtnTextFontBase = 12f,
                           BtnTextFontMin = 10f, BtnTextFontMax = 35f;
        /// <summary>八条文字各自的 `m_fontSize`（**只有最后一条不同** —— 逐颗实读，别拿一个顶一片）。</summary>
        public const float DebugTextFont = 26.3f;
        public const float NameFont = 38.6f, NameFontBase = 36f, NameFontMin = 18f, NameFontMax = 72f;
        public static readonly Color ShadowTint = new Color(0f, 0f, 0f, 0.44705883f);
        public static readonly Color BgTint = new Color(0.31132078f, 0.20118371f, 0.20118371f, 1f);
        /// <summary>整屏底：**`a = 0`**（见文件头③）。</summary>
        public static readonly Color ShadeTint = new Color(0f, 0f, 0f, 0f);
        /// <summary>烤在 prefab 里的 `menuScale`（同 `GenericOptionsPanel.MenuScale`，逐值实读）。</summary>
        public const float MenuScale = 1.35f;

        // ============================================================ 八颗按钮的冻结点表
        /// <summary>一颗按钮的**静态事实**（名字 / 标签 / tint / 字号 / 指向哪个 `[SerializeField]` 字段）。
        /// ⚠️ `Label` 是 **prefab 出厂 TMP 原文**（西语占位串 / 英文混合），**只留档**；原版靠 `Localize` 在运行期换掉，
        /// 会话454 起我们走 `BtnLabel` → `Loc.T(官方键)`，`En` = 官方英文列（缺键时的英文兜底，⛔ 不回退西语占位串）。
        /// ⚠️ `Tint` 是那颗 `Image.m_Color` 的**序列化值**（逐颗实读）—— `Promote` 绿 / `Demote`·`Kick`·`Quit` 红 /
        /// `Debug` 品红，是**原版设计者按语义打的色**（`EverguildButtonMaterialModifier` 是 `IMaterialModifier`、
        /// **不写 `graphic.color`** ⇒ 这些 tint 真的会画出来）。⛔ 别「统一成白的」。</summary>
        public struct Btn
        {
            public string Node, Label, Field;
            /// <summary>会话454：缺官方词条时的**英文兜底**（= 官方 `en` 列；`Label` 是 prefab 出厂原文，可能为西语）。</summary>
            public string En;
            public Color Tint;
            public float Font;
        }

        /// <summary>**兄弟序**逐字照 `m_Children`（`Challenge` 第一 —— 它的字段偏移 `+0xA8` 是最后第二个，
        /// 两件事不是一回事）。`Label` = prefab 出厂 TMP 原文（只留档）；`En` = 官方英文列兜底。</summary>
        public static readonly Btn[] Buttons =
        {
            new Btn { Node = "Challenge",         Label = "Retar",                        En = "Challenge",                    Field = "challengeButton",    Tint = new Color(1f, 1f, 1f, 1f),                                    Font = BtnTextFont },
            new Btn { Node = "Add as a friend",   Label = "Añadir como amigo",            En = "Add as a friend",              Field = "addAsFriendButton",  Tint = new Color(1f, 1f, 1f, 1f),                                    Font = BtnTextFont },
            new Btn { Node = "Profile",           Label = "Perfil",                       En = "Profile",                      Field = "viewProfileButton",  Tint = new Color(1f, 1f, 1f, 1f),                                    Font = BtnTextFont },
            new Btn { Node = "Promote",           Label = "Promote",                      En = "Promote",                      Field = "promoteButton",      Tint = new Color(0.007393122f, 1f, 0f, 1f),                          Font = BtnTextFont },
            new Btn { Node = "Demote",            Label = "Degradar",                     En = "Demote",                       Field = "demoteButton",       Tint = new Color(0.8018868f, 0.02647741f, 0.02647741f, 1f),          Font = BtnTextFont },
            new Btn { Node = "Kick",              Label = "Expulsar Jugador",             En = "Kick Player",                  Field = "kickPlayerButton",   Tint = new Color(0.8f, 0.02745098f, 0.02745098f, 1f),                Font = BtnTextFont },
            new Btn { Node = "Quit",              Label = "Abandonar Alianza",            En = "Quit Alliance",                Field = "quitButton",         Tint = new Color(0.8f, 0.02745098f, 0.02745098f, 1f),                Font = BtnTextFont },
            new Btn { Node = "Debug Add Skulls",  Label = "ADD SKULLS TO CURRENT EVENT",  En = "ADD SKULLS TO CURRENT EVENT",  Field = "DEBUG_ADDSKULLS",    Tint = new Color(0.9234619f, 0f, 1f, 1f),                            Font = DebugTextFont },
        };

        /// <summary>节点表里的下标（**自检与 `Apply` 共用这一份，⛔ 别在别处再写一遍名字**）。</summary>
        public const int IChallenge = 0, IAddFriend = 1, IProfile = 2, IPromote = 3,
                         IDemote = 4, IKick = 5, IQuit = 6, IDebug = 7;

        /// <summary>`Promote` 那颗运行期会换字的两个 I2 词条键（二进制字面量表实读）。
        /// ⚠️ 2026-11-06 更正：原来写「本地没有词条表 ⇒ 只用作出声与断言，不换字」—— 实际官方 I2 全表 **10,862 键 / 13 语言早在本地**（`CardPresentation/Resources/official_loc_13lang.json`，2026-10-18 并入；`SocialMenu/Alliances/Promote` 现读**在表里**）⇒ 「不换字」是**还没接**，不是拿不到。</summary>
        public const string TermPromote = "SocialMenu/Alliances/Promote";
        public const string TermTransferLeadership = "SocialMenu/Alliances/TransferLeadership";

        // ============================================================ 七颗可见钮的文案走官方词条（会话454 订正）

        /// <summary>一颗钮的节点名 → 它在 `Loc` 表里的**键**（= 原版那颗 `Button Text` 的 `Localize.mTerm` 原文）。
        /// 🔴 **2026-12-27（会话454）订正**：旧注释说「其余四颗没有词条」是**只按 `SocialMenu/Alliances/*` 前缀找**得出的误判。
        /// 逐颗读 `bundle_menus_assets_all/MonoBehaviour` 的 `Localize.mTerm` 原文（按 `m_GameObject` 认人）：
        ///   · `Challenge`（TMP `Retar`）→ **`MainMenu/Chat/Challenge`**（`MonoBehaviour_3763904238397984536`，Localize enabled=1）
        ///   · `Add as a friend`（`Añadir como amigo`）→ **`MainMenu/Chat/Add`**（`MonoBehaviour_6817989097162706712`）
        ///   · `Profile`（`Perfil`）→ **`PlayerProfile/Profile`**（`MonoBehaviour_-7637143939535761640`）
        ///   · `Promote` → `SocialMenu/Alliances/Promote`（`MonoBehaviour_8837514596079341336`，prefab 里 enabled=0；`Open()` 运行期强制换字）
        ///   · `Demote` → `SocialMenu/Alliances/Demote` · `Kick` → `…/KickPlayer` · `Quit` → `…/Quit`（三颗 Localize enabled=1）
        /// 值都在 `Resources/official_loc_13lang.json`：`zh` 列 = 挑战 / 添加为朋友 / 个人资料 / 提升 / 降级 / 赶走玩家 / 退出联盟
        /// （`en` = Challenge / Add as a friend / Profile / Promote / Demote / Kick Player / Quit Alliance）。
        /// **`null` = 原版这颗没有 `Localize`**：只有 `Debug Add Skulls`（出厂英文、`Awake()` 恒关）。</summary>
        public static string BtnTerm(string node)
        {
            switch (node)
            {
                case "Challenge":       return "MainMenu/Chat/Challenge";
                case "Add as a friend": return "MainMenu/Chat/Add";
                case "Profile":         return "PlayerProfile/Profile";
                case "Promote":         return "SocialMenu/Alliances/Promote";
                case "Demote":          return "SocialMenu/Alliances/Demote";
                case "Kick":            return "SocialMenu/Alliances/KickPlayer";   // ⚠️ 节点名 `Kick` / 词条名 `KickPlayer`
                case "Quit":            return "SocialMenu/Alliances/Quit";
                default:                return null;
            }
        }

        static readonly System.Collections.Generic.HashSet<string> _warnedMissingLabel = new System.Collections.Generic.HashSet<string>();

        /// <summary>🔴 **为什么要在【建窗时】过一手、而不是改 `Buttons` 那张表**：`Buttons` 是
        /// **`static readonly`** ⇒ 它的初始化式里调 `Loc.T` 只在**类首次加载**时求值一次
        /// （早于任何语言设置、之后换语言也不会变）—— 同 `SocialWindow.Buttons` 那个坑。
        /// ⇒ 表里那一列**保持 prefab 出厂原文**（只留档），本方法按当前语档取官方词条。
        /// 🔶 自己设计（仅兜底）：词条缺失时 `Loc.T` 返回键名本身；这里**不回退西语占位串**，改回官方英文 `b.En` 并如实告警。</summary>
        public static string BtnLabel(Btn b)
        {
            var term = BtnTerm(b.Node);
            if (string.IsNullOrEmpty(term)) return b.Label;        // `Debug Add Skulls`：原版无 Localize、出厂英文、恒隐藏
            string v = Loc.T(term);
            if (!string.IsNullOrEmpty(v) && v != term) return v;
            if (_warnedMissingLabel.Add(term))
                Debug.LogWarning("[MemberOptions] 官方词条缺失 `" + term + "`（按钮 `" + b.Node + "`）⇒ 用英文兜底「"
                                 + b.En + "」（⛔ 不回退 prefab 出厂西语占位串）");
            return string.IsNullOrEmpty(b.En) ? b.Label : b.En;
        }

        // ============================================================ 数据（= 原版从 `GroupMember` / `FriendsData` 读的那几个）
        /// <summary>被选中的那一员 + 本机玩家的相对关系（原版是由 `get_Member()` 与两个单例现算的，
        /// 我们收成一份只读入参 —— 那四个来源本地都没有）。
        /// <para>⚠️ **本地没有任何数据源**（`GroupMember` / `FriendsData` 全在 PlayFab 侧）
        /// ⇒ 出厂值 = <see cref="None"/>：所有 `[SerializeField]` 节点都照 **prefab 出厂态**摆
        /// （八颗全开），**只有 `Debug Add Skulls` 是关的**（`Awake()` 那条是无条件的两态之一，不依赖数据）。</para></summary>
        public struct MemberView
        {
            public string Name;
            /// <summary>🆕 2026-12-26（会话446 · S2.6）：被点成员的原版 `GroupMember.id`。本地权威仓库按 id（缺省回退名字）
            /// 找目标成员 —— 同名玩家不能靠名字区分 ⇒ `AllianceMemberRow.OpenMemberOptions` 必须传 `Member.Id`。</summary>
            public string Id;
            /// <summary>`GroupRole`：`Member = 0 / Moderator = 1 / Admin = 2 / Leader = 3`（枚举实读）。</summary>
            public int Role;
            public bool IsSelf;
            public bool IsFriend;
            /// <summary>`sameGroup`（`me.groupId == m.groupId`）。</summary>
            public bool SameGroup;
            /// <summary>本机玩家的 `GroupRole`（拿来算 `outrank`）。</summary>
            public int MyRole;

            /// <summary>`outrank = sameGroup &amp;&amp; role &lt; myRole`（`Open()` 里那个 `bVar12`）。</summary>
            public bool Outrank { get { return SameGroup && Role < MyRole; } }
            /// <summary>没有任何数据 ⇒ **prefab 出厂态**（八颗全开 + 名字空 + debug 关）。</summary>
            public static MemberView None
            {
                get { return new MemberView { Name = "", Role = 0, IsSelf = false, IsFriend = false, SameGroup = false, MyRole = 0 }; }
            }
        }

        MemberView _view = MemberView.None;
        /// <summary>当前铺的那一份（自检读口）。</summary>
        public MemberView View { get { return _view; } }
        /// <summary>**真的按数据算过显隐**了吗（`false` = 走的是「没数据 ⇒ 照 prefab 出厂态」那一支）。
        /// 自检靠它把「两态」分开断。</summary>
        public bool HasData { get; private set; }

        /// <summary>最近一次开出来的那一扇（自检用）。</summary>
        public static AllianceMemberOptionsPopup LastOpened { get; private set; }

        Label _name;
        Transform _buttons;
        readonly Transform[] _btnNodes = new Transform[8];
        readonly Label[] _btnTexts = new Label[8];
        readonly ImageQuad[] _btnBgs = new ImageQuad[8];
        readonly WindowButton[] _btnWb = new WindowButton[8];   // 🔶 会话453：自有云在途写命令时把这些钮置灰（仅云在线且已发出时）

        // ============================================================ 🔶 会话453：自有云联盟桥配合（Pending 期间禁用写钮；结算后恢复/成功关窗；离线默认不触发）
        bool _cloudSettledSubscribed;

        static bool IsCloudWriteButton(int i) { return i == IPromote || i == IDemote || i == IKick || i == IQuit; }

        void SetCloudPendingButtons(bool busy)
        {
            for (int i = 0; i < _btnWb.Length; i++)
            {
                if (!IsCloudWriteButton(i) || _btnWb[i] == null) continue;
                _btnWb[i].Interactable = !busy;
            }
        }

        void OnCloudAllianceSettled()
        {
            if (this == null)
            {
                SocialData.AllianceChanged -= OnCloudAllianceSettled;
                _cloudSettledSubscribed = false;
                return;
            }
            if (SocialCloudAllianceBridge.HasPendingOp) return;      // 仍在等待确认
            _cloudSettledSubscribed = false;
            SocialData.AllianceChanged -= OnCloudAllianceSettled;
            SetCloudPendingButtons(false);
            // 只有收到服务器 ack 成功才按原版成功路径关窗；语义拒绝/未确认保持打开（桥已弹错误横幅，成员表已由 AlliancesTab 按最新快照重铺）。
            if (SocialCloudAllianceBridge.LastOpSucceeded) CloseAfterSuccess();
        }

        // ============================================================ 开

        /// <summary>建一扇（原版 `WindowsManager.OpenWindow(allianceMemberOptionsPopup, 那一员)` 的等价物）。</summary>
        public static AllianceMemberOptionsPopup Create(WindowsManager mgr, MemberView? view = null)
        {
            var go = new GameObject("Member Options Panel");     // 节点名照原版（`WindowsManager` 复用的键同源）
            var win = go.AddComponent<AllianceMemberOptionsPopup>();
            win.type = WindowType.Popup;                  // 实读 `type = 1`
            win.placement = WindowsPlacement.Popup;       // 实读 `windowsPlacement = 15`
            win.closeOnEsc = true;                        // 实读 `closeOnESC = 1`
            win.extraScaleSmallScreen = 1f;               // 实读 1.0（= 不覆盖）
            var sc = go.AddComponent<TransformScalerBySmallScreenUI>();
            sc.menuScale = MenuScale;
            sc.Initialize();
            win.Manager = mgr;
            win._view = view ?? MemberView.None;
            win.HasData = view.HasValue;
            WindowsManager.AttachToAnchor(win);
            if (mgr != null) mgr.OpenWindow(win);
            else { Debug.LogWarning("[MemberOptions] 没有 `WindowsManager` ⇒ 只建出来、没进窗口管理器。"); win.Open(); }
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            Build();
            Debug.Log("[MemberOptions] 开了 `Member Options Panel`（原版 `AllianceMemberOptionsPopup`）。"
                    + "⚠️ **本地走不到**：八颗按钮的显隐全要服务器（`GroupMember` / `FriendsData` 都在 PlayFab 侧）；"
                    + "`Open()` 在数据为空时原版直接抛 ⇒ 没有「没数据」那一支可照。"
                    + "我们出厂按 **prefab 出厂态**摆（八颗全开）—— 唯一例外 = `Debug Add Skulls`，"
                    + "`Awake()` 里**无条件** `SetActive(false)`。"
                    + "· 标题 = prefab 出厂原文（原版是 `Member.Name`）。");
        }

        /// <summary>整屏底那颗 quad（栈里那一颗；`Build()` 每次重建都换新的）。</summary>
        ImageQuad _shade;

        /// <summary>关窗 ⇒ 把整屏底出栈（= 原版 `OnDisable` 那一路，判据见 `BackgroundOverDrawController` 文件头）。
        /// ⚠️ 必须在 `base.Close()` **之前** Pop：基类会把窗 `SetActive(false)`。</summary>
        public override void Close()
        {
            BackgroundOverDrawController.Pop(_shade);
            _shade = null;
            base.Close();
        }

        /// <summary>铺一份数据（**自检用**，也是数据路唯一的入口；产品路径上那份数据来自服务器）。</summary>
        public void SetMember(MemberView v) { _view = v; HasData = true; Apply(); }

        // ============================================================ 几何（**唯一一份算式**）

        /// <summary>面板高度 = `PadTop + NameH + Spacing + 515 + PadBottom` = **576.6**（dump 实测 ✓）。
        /// ✅ **这一扇没有 `GenericOptionsPanel` 那个「`Template` 关掉之后高度会不会重算」的歧义** ——
        /// 它根的直接子件里**没有 `Template`**，5 件全是布局件，两档同值。</summary>
        public const float RootHeight = 576.6f;      // = 10 + 36.6 + 5 + 515 + 10（写成常量，自检直接比）

        /// <summary>根的**水平中线** —— `Name` / `Buttons` / 每颗钮都以它居中。⛔ 旧代码在这里写死 `960`（画布中心）：
        /// 没有锚点时碰巧对；一旦给了锚点，只有 `bg`/`bg shadow` 跟着动了 ⇒ 会话454 的「底图在右、字在中间」。</summary>
        public static float CenterX(PxRect root) { return (root.x1 + root.x2) * 0.5f; }

        /// <summary>面板矩形。`pivot = (0.5,0)`（**底**）⇒ 高度恒**向上**长：
        /// · `anchor == null`：prefab 出厂位，底沿固定在 763.30、水平居中（dump 实测 766.35,186.70→1153.65,763.30）。
        /// · `anchor != null`：原版 `OnMemberClicked` 落点 —— 根 pivot（底边中点）**落在 anchor 上**，
        ///   即 x ∈ [anchor.x − W/2, anchor.x + W/2]、y ∈ [anchor.y − H, anchor.y]。
        ///   （行锚点用 <see cref="AnchorForRow"/>；旧实现把 anchor 当窗中心，竖直方向也错了一半窗高。）</summary>
        public PxRect RootRect(Vector2? anchor = null)
        {
            float h = RootHeight;
            if (anchor.HasValue)
                return new PxRect(anchor.Value.x - W * 0.5f, anchor.Value.y - h,
                                  anchor.Value.x + W * 0.5f, anchor.Value.y);
            float y2 = DefPivotBottomY;
            return new PxRect(960f - W * 0.5f, y2 - h, 960f + W * 0.5f, y2);
        }

        /// <summary>整屏底：**以面板中心为中心**的 4574.60×2572.36（逐份实读；不是铺满屏那个矩形）。</summary>
        public static PxRect ShadeRect(PxRect root)
        {
            float cx = CenterX(root), cy = (root.y1 + root.y2) * 0.5f;
            return new PxRect(cx - ShadeW * 0.5f, cy - ShadeH * 0.5f, cx + ShadeW * 0.5f, cy + ShadeH * 0.5f);
        }

        /// <summary>`bg shadow`：面板框向外各撑半量、再平移 `ShadowDx`。</summary>
        public static PxRect ShadowRect(PxRect root)
        {
            return new PxRect(root.x1 - ShadowHalfW + ShadowDx, root.y1 - ShadowHalfH,
                              root.x2 + ShadowHalfW + ShadowDx, root.y2 + ShadowHalfH);
        }

        /// <summary>`Name`：在**根**里水平居中（`CenterX(root)`，⛔ 不是画布中心 960）、`sizeDelta = (355, 36.6)`、
        /// 顶沿 = 面板顶 + 10（出厂位 dump 实测 782.50,196.70→1137.50,233.30 ✓）。</summary>
        public static PxRect NameRect(PxRect root)
        {
            float cx = CenterX(root), y1 = root.y1 + PadTop;
            return new PxRect(cx - NameW * 0.5f, y1, cx + NameW * 0.5f, y1 + NameH);
        }

        /// <summary>`Buttons` 容器：零宽、竖直中线 = `CenterX(root)`、顶沿 = 面板顶 + 51.6、高 515
        /// （出厂位 dump 实测 960.00,238.30→960.00,753.30 ✓）。</summary>
        public static PxRect ButtonsRect(PxRect root)
        {
            float cx = CenterX(root), top = root.y1 + PadTop + NameH + Spacing;
            return new PxRect(cx, top, cx, top + ButtonsH8);
        }

        /// <summary>第 `slot` 个**可见槽位**的按钮：在**根**里水平居中（`CenterX(root)`）；顶沿 = 面板顶 + 51.6 + 65·slot、高 60。
        /// 出厂八颗全开时 `slot == 兄弟下标`（dump 实测：`Challenge` 781.35,238.30→1138.65,298.30 ✓）。
        /// ⚠️ 有数据时按原版 `Buttons` 上的 `VerticalLayoutGroup`（只排 active 子件、spacing 5、prefH 60）**只给可见的重新占槽**
        /// ⇒ 例：自己那行只剩 `Quit` 时它排到 slot 0（紧贴标题下），⛔ 不是留在下标 6 的原位。见 `LayoutVisibleButtons`。</summary>
        public static PxRect BtnRect(PxRect root, int slot)
        {
            float cx = CenterX(root), top = root.y1 + PadTop + NameH + Spacing + BtnStep * slot;
            return new PxRect(cx - BtnW * 0.5f, top, cx + BtnW * 0.5f, top + BtnH);
        }

        /// <summary>`Button Text`（`AspectRatioFitter` 跑完：330.77 × 86.17，**竖直居中**在按钮上；
        /// dump 实测 794.04,238.30→1124.81,311.32 —— 即按钮中心 268.30 ± 43.085 ✓）。</summary>
        public static PxRect BtnTextRect(PxRect btn)
        {
            float x1 = btn.x1 + BtnTextDx, cy = (btn.y1 + btn.y2) * 0.5f;
            return new PxRect(x1, cy - BtnTextH * 0.5f, x1 + BtnTextW, cy + BtnTextH * 0.5f);
        }

        // ============================================================ 建

        public void Build()
        {
            var root = transform;
            MenuDraw.ClearChildren(root);
            MissingArt.Clear();
            _name = null; _buttons = null;

            var R = RootRect(_anchor);
            var S = ShadeRect(R);

            // ---- 1) `Menu Dark Background`（**a = 0** 的整屏底，只吃点击）----
            _shade = MenuDraw.Rect(root, CardArt.Solid(), S, "Menu Dark Background", QShade, ShadeTint);
            // 🔴 **2026-10-27（B88-E7c）**：本扇的 `BackgroundOverDrawController` 在原版里是**启用**的
            //   （同族 `GenericOptionsPanel` 那颗被禁 —— 判据见文件头 ③）⇒ 把整屏底送进那条**全局栈**：
            //   同一时刻只画最上面那一个整屏底。等价实现与「为什么不照 `OnEnable` 写」→
            //   `Shell/BackgroundOverDrawController.cs` 的文件头。
            BackgroundOverDrawController.Push(_shade);
            MenuDraw.ShadeHit(root, S, QShade, QHit, () => Close(), "BackgroundHit");

            // ---- 2) `bg shadow` → 3) `bg` ----
            // 🔴 **2026-10-18（W3）就地订正（铁律 5）**：`bg shadow` 原版是 **`m_Type = Sliced` · 九宫 (52,52,52,52) · 贴图 128×128**
            //   （dump 实读：`OctagonUI Filled SDF 128×128 九宫52,52,52,52 | Sliced`）——
            //   我们原来走 `MenuDraw.Rect`（Simple 拉伸到 450×656）⇒ 八角投影的角块被放大 ~3.5×。
            //   判据 → `资料/普查产出_1018/P2_弹窗排版_通用活动奖励.md` §16（P2-5）。
            var shadowTex = Tex(ArtShadow, "`bg shadow` 的八边形投影");
            if (shadowTex != null)
                MenuDraw.Nine(root, shadowTex, ShadowRect(R), new Vector4(52f, 52f, 52f, 52f), 128f, 128f,
                              QBgShadow, ShadowTint, true, "bg shadow");
            else
                MenuDraw.Node(root, "bg shadow", ShadowRect(R));
            var bgTex = Tex(ArtBg, "面板底 `bg`");
            if (bgTex != null)
                MenuDraw.Nine(root, bgTex, R, new Vector4(15f, 15f, 15f, 15f), 44f, 39f, QBg, BgTint, true, "bg");
            else
                MenuDraw.Node(root, "bg", R);

            // ---- 4) `Name`（成员名；原版 `playerName.SetText(Member.Name)`）----
            var nameR = NameRect(R);
            _name = MenuDraw.TextBox(root, nameR, _view.Name ?? "", Color.white, "Name",
                                     NameFont, NameFontMin, QName, NameFontMax, NameFontBase, face: TmpFont.Face.LatinCardBody);
            // 🔴 **2026-10-18（W3）补垂直档（铁律 5）**：原版 `Name` 那颗 TMP 是 **`Center/Top`**
            //   （dump 实读 `对齐=Center/Top`；`m_VerticalAlignment = 256`）——
            //   我们原来没设 ⇒ 落到 `Label` 默认 `Middle`（差 ~1.8px）。
            //   判据 → `资料/普查产出_1018/P2_弹窗排版_通用活动奖励.md` §16（P2-9）。
            MenuDraw.SetVAlign(_name, Label.VAlign.Top, nameR);

            // ---- 5) `Buttons`：**八颗写死的子件**（不是模板 —— 这一扇没有 `Template`）----
            _buttons = MenuDraw.Node(root, "Buttons", ButtonsRect(R));
            for (int i = 0; i < Buttons.Length; i++)
            {
                var br = BtnRect(R, i);
                var bt = Buttons[i];
                var bn = MenuDraw.Node(_buttons, bt.Node, br);
                var art = Tex(ArtBtn, "`" + bt.Node + "` 的按钮底");
                // 🔴 **原版那颗 `Image` 是 `m_Type = 1 (Sliced)`** ＋ `m_PixelsPerUnitMultiplier = 3.0`
                //    ⇒ 走九宫格、角块按 `border ÷ 3` 缩（同 `BoosterInfoPopup` / `TrophyInfoPopup` 那条口径）。
                //    ⛔ 别图省事用 `MenuDraw.Rect`（那是 Simple 拉伸）—— 一张 410×124 带 333/96 大边的图
                //    直接拉到 357.3×60 会把四个角挤变形。
                GameObject bgo = null;
                if (art != null)
                    bgo = MenuDraw.Nine(bn, art, br, new Vector4(333f, 96f, 333f, 96f), 410f, 124f, QBtnBg, bt.Tint,
                                        true, "Image",
                                        new Vector4(333f / 3f, 96f / 3f, 333f / 3f, 96f / 3f));
                var bq = bgo != null ? bgo.GetComponentInChildren<ImageQuad>() : null;
                // 🆕 2026-11-01（`B111_S4` · 账 `B-20`）：原版**只有这一颗**挂 #7 `UI Additive`
                //   （判据：`Debug Add Skulls` 的 Image `m_Material.m_PathID = -8464978790139598553`、
                //   `m_PixelsPerUnitMultiplier = 3`、`m_Color = (0.9235,0,1,1)` = 本处 `bt.Tint`；
                //   同面板另外七颗**都不是**这份材质 ⇒ ⛔ 别整排换）。
                if (i == IDebug) MenuFxMaterials.ApplyAll(bgo, MenuFxMaterials.Additive);
                // 🔴 文案从 `bt.Label`（prefab 出厂原文，含西语占位串）换成 `BtnLabel(bt)`：七颗可见钮全部走官方词条
                //    （会话454 补齐 Challenge / Add as a friend / Profile），缺键才英文兜底并告警 —— 节点名/字体/色/矩形都没动。
                var tx = MenuDraw.TextBox(bn, BtnTextRect(br), BtnLabel(bt), Color.white, "Button Text",
                                          bt.Font, BtnTextFontMin, QBtnText, BtnTextFontMax, BtnTextFontBase, face: TmpFont.Face.LatinCardBody);
                // 🔴 **2026-10-18（W3）补垂直档（铁律 5）**：原版 `Button Text` 是 **`Center/Capline`**
                //   （dump 实读 `对齐=Center/Capline`；`m_VerticalAlignment = 8192`）——
                //   我们原来没设 ⇒ 默认 `Middle`（差 ~1.8px）。框 = ARF 跑完的 **330.77×86.17**。
                MenuDraw.SetVAlign(tx, Label.VAlign.Capline, BtnTextRect(br));
                int idx = i;
                // ⚠️ 换图那一跳**不在 `Hit` 里传 `target`** —— 九宫格被切成 9 张小 quad，只换中心那格
                //    = 边框不跟着亮（`WindowButton.BindNine` 的注释就是为这件事写的）⇒ 命中区先建、
                //    再自己 `BindNine`。
                // 🆕 **2026-10-18（A1053）**：**命中区 = 可射线件的并集** —— 原版这颗钮的子树里
                //    底 `UI_Button_Mulligan`（357.30×**60**）与 **`Button Text`（330.77×**86.17**，`RT=1`）
                //    两颗都吃射线**，文字**上下各凸 13.1**（`AspectRatioFitter(1, 3.83864)` 把它撑到
                //    330.77/3.83864 = 86.17、**竖直居中**在钮上）⇒ 并集 = **357.30 × 86.17**
                //    （⛔ 不是按钮那 60 高）。判据（原版 prefab 亲读，`Button Text` 那两颗节点的
                //    `m_SizeDelta` 静态是 0、由 `AspectRatioFitter` 运行期定 ⇒ 高度按那条算式取）=
                //    `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "Member Options Panel" --depth 8`。
                //    ⚠️ 我们画的文字本来就是按 `BtnTextRect(br)`（330.77×86.17 居中）画的 ⇒ 并集就是
                //    「按钮的 x 两边 + 文字矩形那两条 y 边」。
                var txR = BtnTextRect(br);
                var hit = MenuDraw.Hit(bn, "Hit", new PxRect(br.x1, txR.y1, br.x2, txR.y2),
                                       QHit, () => OnClicked(idx), clickCue: WindowSounds.PositiveCue);
                if (hit != null && bgo != null)
                {
                    var wb = hit.GetComponent<WindowButton>();
                    if (wb != null) wb.BindNine(bgo, ArtBtn, ArtBtnHover, ArtBtnPressed);
                    else Debug.LogWarning("[MemberOptions] `" + bt.Node + "` 的命中区上没有 `WindowButton`"
                                        + " ⇒ 悬停/按下**不换图**。");
                    _btnWb[i] = wb;   // 🔶 会话453：留给自有云在途态置灰（仅云在线写命令时用）
                }
                _btnNodes[i] = bn; _btnTexts[i] = tx; _btnBgs[i] = bq;
            }

            Apply(); _built = true;   // 同写一行 = 零行数变化（下面的账落点按行号钉着，⛔ 别拆成两行）
        }

        /// <summary>有数据时按原版 `Buttons` 的 `VerticalLayoutGroup` 重排可见按钮：只取 active 子件、从槽 0 起每颗步进 65。
        /// 每颗按钮的 `Button Text` / `Image` / `Hit` 都是它的子件，跟着父节点一起走（命中区不会留在旧槽）。
        /// ⚠️ 只动 `_btnNodes[i]` 的位置（`localPosition`/尺寸）；显隐、权限、tint、字体、词条都不在这里改。
        /// 无数据那一档（`HasData == false`，仅自检夹具）保持 prefab 出厂八槽原位，供 `Recon`/旧断言逐槽对账。</summary>
        void LayoutVisibleButtons()
        {
            if (_buttons == null) return;
            var R = RootRect(_anchor);
            int slot = 0;
            for (int i = 0; i < Buttons.Length; i++)
            {
                var n = _btnNodes[i];
                if (n == null || !n.gameObject.activeSelf) continue;
                MenuDraw.ApplyPxRect(n, _buttons, BtnRect(R, slot));
                slot++;
            }
        }

        /// <summary>把 `_view` 铺上去（= 原版 `Open()` 那一大段 `SetActive` 梯子 + `playerName.SetText`）。
        /// <para>🔴 **没数据时（`HasData == false`）走的是「照 prefab 出厂态」那一支**：八颗全开
        /// （`Debug Add Skulls` 除外 —— 它由 `Awake()` 无条件关掉）。**两态都能断**（见 `Editor/ShopScene.cs`）。</para></summary>
        public void Apply()
        {
            if (_name != null) _name.SetText(_view.Name ?? "");
            bool self = _view.IsSelf, friend = _view.IsFriend, outrank = _view.Outrank;
            int role = _view.Role;
            for (int i = 0; i < Buttons.Length; i++)
            {
                bool on;
                if (!HasData)
                {
                    on = i != IDebug;          // 出厂态：八颗全开，`Debug Add Skulls` 恒关（`Awake()`）
                }
                else
                {
                    switch (i)
                    {
                        case IChallenge: on = !self; break;                              // `!isSelf`
                        case IAddFriend: on = !self && !friend; break;                    // `!isSelf && !isFriend`
                        case IProfile:   on = !self; break;                              // `!isSelf`
                        case IPromote:   on = outrank && role < 3; break;                // `outrank && role < Leader`
                        case IDemote:    on = outrank && role > 0; break;                // `outrank && role > Member`
                        case IKick:      on = outrank; break;                            // `outrank`
                        case IQuit:      on = self; break;                               // `isSelf`
                        default:         on = false; break;                              // `Debug Add Skulls`
                    }
                }
                if (_btnNodes[i] != null) _btnNodes[i].gameObject.SetActive(on);
            }
            // 🆕 会话454：原版 `Open()` 的 `SetActive` 之后由 `Buttons` 的 VLG 自动把可见子件重新连续排布（隐藏项不占位）。
            if (HasData) LayoutVisibleButtons();
            // `Promote` 那颗的运行期换字（原版 `AllianceMemberOptionsPopup.Open`：role == Admin(2) ⇒
            // `SocialMenu/Alliances/TransferLeadership`；其余 ⇒ `SocialMenu/Alliances/Promote`）。
            // 🆕 2026-12-26（会话446 · 审计 A18）：以前这里只打日志不改字（旧注释「本地没有词条表」已过期，官方全表在本地）。
            if (HasData && _btnTexts[IPromote] != null)
                _btnTexts[IPromote].SetText(Loc.T(role == 2 ? TermTransferLeadership : TermPromote));
            if (SocialCloudAllianceBridge.HasPendingOp) SetCloudPendingButtons(true);   // 🔶 会话453：在途写命令期间重铺时保持写钮置灰
        }

        /// <summary>最近一次 `ShowConfirmation` 的正文（自检读口）。</summary>
        public string LastConfirmationText { get; private set; }

        /// <summary>点了某一颗。原版判据（`out_cpp2il_dev_ilspy/AllianceMemberOptionsPopup.cs:452-460,535-648,728-790`）：
        /// · 只有 **Promote 且目标 role == Admin(2)**（= 把 Admin 提为 Leader / 转交领导权）先弹官方
        ///   `SocialMenu/Alliances/ConfirmTransferLeadership` 确认；Kick / Demote / Quit **没有**确认框（旧版三条英文自造确认已删）；
        /// · 其余动作直接发请求（原版成功后 `HidePopUp(forceHide:true)` + 关窗）。
        /// 🆕 2026-12-26（会话446 · S2.6）：写操作全部走本地权威仓库 `SocialData.Alliance*`（落盘 + 投影 + 系统事件 + 徽章/UI 刷新）。</summary>
        void OnClicked(int i)
        {
            switch (i)
            {
                case IChallenge: DoChallenge(); return;
                case IAddFriend: DoAddFriend(); return;
                case IProfile: DoProfile(); return;
                case IPromote:
                    if (HasData && _view.Role == 2)
                    {
                        string fmt = Loc.T("SocialMenu/Alliances/ConfirmTransferLeadership");
                        string text = string.Format(fmt, _view.Name ?? "");
                        ShowConfirmation(text, DoTransferLeadership);
                        return;
                    }
                    DoRoleChange(true); return;
                case IDemote: DoRoleChange(false); return;
                case IKick: DoKick(); return;
                case IQuit: DoQuit(); return;
                default: LogServerOnly(i); return;
            }
        }

        /// <summary>确认之后那一步（DEBUG 等非业务钮）—— 只出声，不改状态。</summary>
        void LogServerOnly(int i)
        {
            var bt = Buttons[i];
            Debug.Log("[MemberOptions] 点了 `" + bt.Node + "`（原版字段 `" + bt.Field + "`）—— 离线无对应本地动作 ⇒ 只出声、状态没有变。");
        }

        AllianceMemberOptionsPopup Live { get { return this != null && gameObject != null && gameObject.activeSelf ? this : (LastOpened != null && LastOpened.gameObject != null && LastOpened.gameObject.activeSelf ? LastOpened : this); } }

        string TargetKey { get { return !string.IsNullOrEmpty(_view.Id) ? _view.Id : _view.Name; } }

        void ReportAllianceResult(SocialData.AllianceOpResult r, string what)
        {
            if (r.Pending)
            {
                // 🔶 会话453：自有云在线 ⇒ 请求已发出、等待服务器确认（⛔ 不是错误、更不是成功）：保持面板打开、写钮置灰，回包后由 AllianceChanged 收口。
                Debug.Log("[MemberOptions] 自有云操作已发出，等待确认：" + what + " opId=" + (r.OpId ?? ""));
                SetCloudPendingButtons(true);
                if (!_cloudSettledSubscribed)
                {
                    _cloudSettledSubscribed = true;
                    SocialData.AllianceChanged += OnCloudAllianceSettled;
                }
                return;
            }
            if (r.Ok) return;
            string msg = r.Error ?? "操作失败。";
            Debug.LogWarning("[MemberOptions] `" + what + "` 失败：" + msg);
            try { if (!MessageToast.Show(msg, false)) Debug.LogWarning("[MemberOptions] 提示横幅不可用：" + msg); } catch (System.Exception) { }
        }

        /// <summary>成功 → 原版 `HidePopUp(forceHide:true)` + 关窗。</summary>
        void CloseAfterSuccess()
        {
            try { if (Manager != null) Manager.HidePopUp(true); } catch (System.Exception) { }
            try { if (this != null && gameObject != null && gameObject.activeSelf) Close(); } catch (System.Exception) { }
        }

        /// <summary>只关选项面板本身（Challenge / Profile 刚开了另一个窗，不能 HidePopUp 误关它）。</summary>
        void CloseOptionsOnly()
        {
            try { if (this != null && gameObject != null && gameObject.activeSelf) Close(); } catch (System.Exception) { }
        }

        void DoRoleChange(bool promote)
        {
            if (!HasData) { ReportAllianceResult(SocialData.AllianceOpResult.Fail("没有成员数据。"), promote ? "Promote" : "Demote"); return; }
            var r = promote ? SocialData.AlliancePromote(TargetKey) : SocialData.AllianceDemote(TargetKey);
            if (!r.Ok) { ReportAllianceResult(r, promote ? "Promote" : "Demote"); return; }
            CloseAfterSuccess();
        }

        void DoTransferLeadership()
        {
            if (!HasData) return;
            var r = SocialData.AllianceTransferLeadership(TargetKey);
            if (!r.Ok) { ReportAllianceResult(r, "TransferLeadership"); return; }
            CloseAfterSuccess();
        }

        void DoKick()
        {
            if (!HasData) { ReportAllianceResult(SocialData.AllianceOpResult.Fail("没有成员数据。"), "Kick"); return; }
            var r = SocialData.AllianceKick(TargetKey);
            if (!r.Ok) { ReportAllianceResult(r, "Kick"); return; }
            CloseAfterSuccess();
        }

        void DoQuit()
        {
            if (!HasData) { ReportAllianceResult(SocialData.AllianceOpResult.Fail("没有成员数据。"), "Quit"); return; }
            var r = SocialData.AllianceLeave();
            if (!r.Ok) { ReportAllianceResult(r, "Quit"); return; }
            CloseAfterSuccess();
        }

        WindowsManager ResolveManager()
        {
            if (Manager != null) return Manager;
            if (WindowsManager.Instance != null) return WindowsManager.Instance;
            try { return WindowsManager.Get(); } catch (System.Exception) { return null; }
        }

        /// <summary>Challenge：原版用成员名 + id 开 `MessagePopupWindowDuel`（`DuelPopupWindow`）后关选项面板。
        /// 会话447：和好友行/聊天选项统一走 `ChallengeManager.OpenStartChallengeWindow`（它会给弹窗接上离线边界口）。</summary>
        void DoChallenge()
        {
            var wm = ResolveManager();
            if (wm == null) { Debug.LogWarning("[MemberOptions] Challenge：取不到 WindowsManager ⇒ 决斗窗开不了"); return; }
            var duel = ChallengeManager.OpenStartChallengeWindow(_view.Name ?? "", wm, HasData ? _view.Id : null);
            if (duel == null) { Debug.LogWarning("[MemberOptions] Challenge：挑战弹窗没开成（ChallengeManager 返回 null）；选项面板保持打开"); return; }
            CloseOptionsOnly();   // 只关选项面板，别把刚开的决斗窗关掉
        }

        /// <summary>Profile：原版开对方资料窗（`viewProfileButton` → 对方 id 的 `PlayerProfileMenu`）。会话447：三处入口统一走
        /// `SocialProfile.Open`（真实 PlayerProfileWindow + 离线资料快照/联盟邀请按钮）；带成员 id。</summary>
        void DoProfile()
        {
            var wm = ResolveManager();
            if (wm == null) { Debug.LogWarning("[MemberOptions] Profile：取不到 WindowsManager ⇒ 资料窗开不了"); return; }
            SocialProfile.Open(wm, _view.Name ?? "", HasData ? _view.Id : null);
            CloseOptionsOnly();   // 只关选项面板，资料窗保持打开
        }

        /// <summary>Add as a friend：原版 `AddFriendToList(member.id)` 成功后按钮置灰（不关窗）。
        /// 🆕 本地：优先走核心社交仓库挂上的钩子 `SocialData.AllianceAddFriendHandler(name, id)`；没挂钩子时退回直接写
        /// `SocialData.Friends`（仅内存，不落盘 —— 持久化归核心代理的 `SocialOfflineStore`）。成功后 `_view.IsFriend = true; Apply();`。</summary>
        void DoAddFriend()
        {
            if (!HasData) return;
            string id = _view.Id ?? "", nm = _view.Name ?? "";
            // 🔶 会话453（自建云好友桥）：云在线 ⇒ 用成员行的真实服务器 pid 走自有云 `friends.add`（异步）。
            //   ⛔ 不写本地离线表、⛔ 不调 `AllianceAddFriendHandler` / 不落回离线假装成功；合成/缺失 id、自己、已是好友由桥立即收口并 toast。
            //   只有服务器 `ok:true`（done 回调 r.Success）才把按钮置灰（_view.IsFriend = true; Apply()）；回包前不改任何好友/按钮状态。
            //   云未启用 / 离线 / 降级 ⇒ CloudOnlineNow=false ⇒ 下面的旧本地路径逐字不变。
            if (SocialCloudFriendsBridge.CloudOnlineNow)
            {
                bool started;
                try
                {
                    started = SocialCloudFriendsBridge.TryBeginAddFriendByPid(id, nm, delegate (SocialCloudFriendsBridge.SocialCloudFriendOpResult r)
                    {
                        if (r == null || !r.Success)
                        {
                            Debug.LogWarning("[MemberOptions] Add as a friend（自有云）未成功：code=" + (r != null ? r.Code : "null") + " name=\"" + nm + "\" ⇒ " + (r != null ? r.Message : ""));
                            return;
                        }
                        if (this == null || gameObject == null)
                        {
                            Debug.Log("[MemberOptions] Add as a friend（自有云）已确认，但选项面板已关闭 ⇒ 不刷新按钮");
                            return;
                        }
                        _view.IsFriend = true;
                        Apply();
                        Debug.Log("[MemberOptions] Add as a friend ⇒ 自有云 friends.add 已确认：「" + (r.TargetName ?? nm) + "」already=" + r.Already + " ⇒ Add 钮置灰");
                    });
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[MemberOptions] Add as a friend 自有云派发异常：" + e.GetType().Name);
                    started = false;
                }
                if (started) return;
                // 检查后瞬间降级/离线：如实提示，⛔ 不落回离线本地表假装成功（toast 由这里弹，桥未接管）。
                const string cloudGone = "自有云连接不可用，添加好友请求未发送（已切回离线好友视图）。";
                Debug.LogWarning("[MemberOptions] Add as a friend：自有云在线态刚结束（未发送）⇒ " + cloudGone);
                try { MessageToast.ShowError(cloudGone, false); } catch (System.Exception) { }
                return;
            }
            bool ok = false;
            try
            {
                if (SocialData.AllianceAddFriendHandler != null) ok = SocialData.AllianceAddFriendHandler(nm, id);
                else if (!SocialData.IsFriend(id) && !string.IsNullOrEmpty(nm))
                {
                    SocialData.Friends.Add(new SocialData.Friend { Name = nm, Id = id, Online = true, Status = 3 });
                    ok = true;
                    Debug.LogWarning("[MemberOptions] Add as a friend：核心仓库未挂 `SocialData.AllianceAddFriendHandler` ⇒ 只写入内存 "
                                   + "`SocialData.Friends`（未落盘）。请核心代理设钩子或改接其 AddFriend。");
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[MemberOptions] Add as a friend 抛异常：" + e.Message); }
            if (!ok) { try { MessageToast.Show("添加好友失败。", false); } catch (System.Exception) { } return; }
            _view.IsFriend = true;
            Apply();
        }

        /// <summary>确认弹窗（等价实现 = ShowConfirmation，原版判据 `AllianceMemberOptionsPopup.cs:463-515`）：
        /// OK ⇒ **先跑回调再关窗**；Cancel ⇒ 只关窗；`localizeTexts:false` + `closeOnEsc:false`。
        /// <para>⚠️ 原版两颗钮的词条（`confirmationPopupButtonString` / `cancelPopupButtonString`）
        /// 是**运行时从 I2 填**的（`资料/普查产出_1013/WL2_四扇小窗.md:297`）⇒ 本机读不到；这里取本仓通用那一对
        /// `MainMenu/General/OK` / `MainMenu/General/Cancel`（`Shell/CardDetailPopup.cs:2102-2103` 逐字段实读过同一对）
        /// —— **这是我们的选择，不是原版判据**。</para></summary>
        public void ShowConfirmation(string confirmationText, System.Action onConfirm)
        {
            LastConfirmationText = confirmationText;
            var wm = Manager != null ? Manager : WindowsManager.Instance;
            if (wm == null)
            {
                Debug.LogWarning("[MemberOptions] 没有 `WindowsManager` ⇒ 确认弹窗开不了（原版 `ShowConfirmation` 这一跳）");
                return;
            }
            wm.ShowPopUp(confirmationText, Loc.T("MainMenu/General/OK"),
                         onConfirm != null ? onConfirm : (System.Action)(() => { }),
                         Loc.T("MainMenu/General/Cancel"), null);
        }

        // ============================================================ 取图（取不到必须出声）
        readonly System.Collections.Generic.List<string> _missArt = new System.Collections.Generic.List<string>();
        /// <summary>本窗**取不到的图**（自检读口）。</summary>
        public System.Collections.Generic.List<string> MissingArt { get { return _missArt; } }

        Texture2D Tex(string art, string what)
        {
            var t = CardArt.MenuUi(art);
            if (t == null && !_missArt.Contains(art))
            {
                _missArt.Add(art);
                Debug.LogWarning("[MemberOptions] 图取不到：`" + art + "`（" + what + "）⇒ **这一件没画**"
                               + "（`MenuDraw.Rect/Nine` 对 `tex == null` 是静默返回 null）。"
                               + "导入器：`工具/import_original_art.py` 的 `MENU_IMAGES`");
            }
            return t;
        }

        // ============================================================ 读口（自检专用）
        /// <summary>`Name` 那颗（自检读口）。</summary>
        public Label NameLabel { get { return _name; } }
        /// <summary>`Buttons` 容器（自检读口）。</summary>
        public Transform ButtonsNode { get { return _buttons; } }
        /// <summary>`Buttons` 的**直系子件名**（**兄弟序** —— 自检按它断层级，⛔ 不用 `FindChild`：
        /// 那条路走整棵子树、层级错了照样捞得到）。</summary>
        public System.Collections.Generic.List<string> ButtonNames()
        {
            var l = new System.Collections.Generic.List<string>();
            if (_buttons != null)
                foreach (Transform c in _buttons) l.Add(c.name);
            return l;
        }
        /// <summary>第 `i` 颗按钮的节点（自检读口；`null` = 没建）。</summary>
        public Transform BtnNode(int i) { return (i >= 0 && i < 8) ? _btnNodes[i] : null; }
        /// <summary>第 `i` 颗按钮的文字（自检读口）。</summary>
        public Label BtnText(int i) { return (i >= 0 && i < 8) ? _btnTexts[i] : null; }
        /// <summary>第 `i` 颗按钮的底（自检读口）。</summary>
        public ImageQuad BtnBg(int i) { return (i >= 0 && i < 8) ? _btnBgs[i] : null; }

        /// <summary>自检用：把当前状态摊开。</summary>
        public string DebugDump()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("name=\"").Append(_name != null ? _name.Text : "-").Append("\" hasData=").Append(HasData).Append(" vis=[");
            for (int i = 0; i < 8; i++)
            {
                if (i > 0) sb.Append(',');
                var n = _btnNodes[i];
                sb.Append(Buttons[i].Node).Append('=').Append(n != null && n.gameObject.activeSelf);
            }
            sb.Append("] missingArt=").Append(_missArt.Count);
            return sb.ToString();
        }

        // ============================================================ 对账表（**纯数据 · 不参与渲染**）
        /// <summary>一个节点的**冻结事实**（路径 / **相对根左上角的框** / 出厂 `activeSelf`）——
        /// 逐格对着 `python 工具/menu_dump.py bundle_menus_assets_all "Member Options Panel" --depth 12 --relative --md`
        /// 的现读值抄，供 `_tmp_view/wl2/check_table.py` 逐格对账（不符必须是 0）。</summary>
        public struct ReconRow
        {
            public string Path;
            public PxRect R;
            public bool On;
            public ReconRow(string p, PxRect r, bool on = true) { Path = p; R = r; On = on; }
        }

        /// <summary>逐节点对账表（**22 条 = 原版 22 个节点**）。
        /// 八颗钮：`y1 = 51.60 + 65i`、高 60、x `15.00→372.30`（`Buttons` 的 VLG 跑完那一档）；
        /// 每颗的 `Button Text` = `(27.69, btn.y1 − 13.14) → (358.46, btn.y1 + 73.02)`
        /// （`AspectRatioFitter` 跑完的 330.77×86.17 **竖直居中**在钮上）。</summary>
        public static readonly ReconRow[] Recon = BuildRecon();

        static ReconRow[] BuildRecon()
        {
            var l = new System.Collections.Generic.List<ReconRow>();
            l.Add(new ReconRow("Member Options Panel", new PxRect(0f, 0f, 387.30f, 576.60f)));
            l.Add(new ReconRow("Menu Dark Background", new PxRect(-2093.65f, -997.88f, 2480.95f, 1574.48f)));
            l.Add(new ReconRow("bg shadow",            new PxRect(-32.45f, -39.49f, 418.02f, 616.09f)));
            l.Add(new ReconRow("bg",                   new PxRect(0f, 0f, 387.30f, 576.60f)));
            l.Add(new ReconRow("Name",                 new PxRect(16.15f, 10.00f, 371.15f, 46.60f)));
            l.Add(new ReconRow("Buttons",              new PxRect(193.65f, 51.60f, 193.65f, 566.60f)));
            for (int i = 0; i < Buttons.Length; i++)
            {
                float y1 = 51.60f + 65f * i;
                l.Add(new ReconRow("Buttons/" + Buttons[i].Node,
                                   new PxRect(15.00f, y1, 372.30f, y1 + 60f)));
                l.Add(new ReconRow("Buttons/" + Buttons[i].Node + "/Button Text",
                                   new PxRect(27.69f, y1 - 13.14f, 358.46f, y1 + 73.02f)));
            }
            return l.ToArray();
        }

        // ============================================================ 锚点（原版 `AllianceView.OnMemberClicked` 那次「摆到成员行」）
        //  判据：`decomp_full/AllianceView__OnMemberClicked.c` + 原版 `GameAssembly.dll` RVA 0x7AFD20 反汇编逐条：
        //   ① `gameWindow = WindowsManager.OpenWindow(memberOptionsPopup, member)`
        //   ② `popup.transform.position = memberTransform.position`   （`memberTransform` = 被点的 `AllianceMemberEntry` 根，
        //      `AllianceMemberEntry.<Initialize>b__0` 传的是 `this.transform`；prefab 根 rect 750×100、pivot (0.5,0.5) ⇒ 位置 = 行中心）
        //   ③ `ap = popupRect.anchoredPosition` → 读 `memberRect`（`get_rect` 返回到栈上，`[rax+0xc]` = `m_Height` = 100）
        //      → `anchoredPosition = (ap.x, ap.y − memberRect.height × 0.5f)`（常量 .rdata 0x34B2BB4 = 0.5f）
        //  ⇒ 本窗 pivot = (0.5,0)（底）⇒ 最终**整窗底边中点 = 被点成员行底边中点**，整窗从该点向上长、水平以行中心居中。
        //  原版这条路径**没有任何屏幕夹取**（无 Screen.width/height、无 Clamp；只有上面一次 y 位移）。
        //  ⚠️ 我们这个口只能**在窗已建好之后**调（`Create`/`Open` 里先跑 `Build`）⇒ 直接重建一次：
        //     `Build()` 用的是同一份 `RootRect(anchor)`，⛔ 不在这里另写一套平移算式（两处写同一条规则 = 迟早不一致）。
        //     重建前先把上一颗整屏底**出栈**（`Build` 每次都会 `ClearChildren` 换新的那一颗，见 `Pop` 的注释）。

        /// <summary>被点成员行 → 原版落点（窗 pivot 要落到的画布点，左上原点、y 向下）= **行底边中点**。
        /// `row` = 该行在画布上的矩形（已含滚动偏移）。⛔ 别再传行中心（旧 `OpenMemberOptions` 传的就是中心）。</summary>
        public static Vector2 AnchorForRow(PxRect row)
        {
            return new Vector2(CenterX(row), row.y2);
        }

        /// <summary>把窗的 **pivot（底边中点）** 摆到某个画布点（左上原点、y 向下）；行锚点请用 <see cref="AnchorForRow"/>。
        /// `null` = 回 prefab 出厂位（底沿 763.30、水平居中）。</summary>
        public void SetAnchor(Vector2? anchor)
        {
            if (_anchor.Equals(anchor)) return;
            _anchor = anchor;
            if (!_built) return;
            BackgroundOverDrawController.Pop(_shade);
            _shade = null;
            Build();
        }

        /// <summary>当前锚点（自检读口）。</summary>
        public Vector2? Anchor { get { return _anchor; } }

        Vector2? _anchor;
        bool _built;
    }
}
