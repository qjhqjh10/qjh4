# D1 主菜单 / 左导航 / 顶栏 / 模式卡 / A8 通知红点与 Toast · 运行时探针设计

> 会话446（2026-12-26）· D4 复刻工程动态探针施工子代理（主菜单/导航/顶栏/通知域）。
> **状态：只设计并写好了探针与模板，未运行验证。** 没有启动 Unity / Player / 游戏 / 假服务端，没有跑真实 trace，没有生成 golden，没有改产品代码、共享底座、Python 工具或账本；全部场景 `calibrated:false`。
> 用户口径：功能域全部复刻完后再用实机新采的动态数据逐项验证；本件与模板只是把「到时候采什么、怎么采、哪些不能当原版」准备好。

## 一、交付清单

| 文件 | 行数 | 作用 |
| --- | ---: | --- |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/MainMenuProbeMap.cs` | 474 | 复刻语义键注册表：**155 键**（`RuntimeProbeRegistry`，只读、延迟解析、幂等、env 门控） |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/MainMenuRuntimeStateProbe.cs` | 857 | 独立专用状态探针（只读）：`WF_RUNTIME_DIR/domain_state_mainmenu.jsonl`，10 个 section；**仅复刻侧** |
| `Unity/工具/wf_runtime/scenarios/mainmenu/mainmenu.enter.json` | — | 进入主菜单稳定态基线（snapshot + shot） |
| `Unity/工具/wf_runtime/scenarios/mainmenu/mainmenu.nav_hover_selected.json` | — | 已选中 Home 收到 hover 不应变化（负例 watch） |
| `Unity/工具/wf_runtime/scenarios/mainmenu/mainmenu.nav_hover_unselected.json` | — | 未选中 Shop 的 hover 浅蓝 tint 淡入/离开回落（两次 watch） |
| `Unity/工具/wf_runtime/scenarios/mainmenu/mainmenu.modecard_hover.json` | — | Skirmish 卡 hover 仅 tint 变暗（watch；无缩放/位移） |
| `Unity/工具/wf_runtime/scenarios/mainmenu/notifications.badge_toast.json` | — | 徽记基线 + 计数变化 alpha 淡入淡出 watch 模板 |
| `Unity/工具/wf_runtime/scenarios/mainmenu/notifications.message_toast.watch.json` | — | A8.1 瞬时横幅：预热建池 → 触发 → 池条目 scale/active 生命周期 watch（复刻 L2 优先） |
| 本文件 | — | 逐键表、原版/边界、专用状态流 schema、场景清单、缺口、后续校准步骤 |

未新增/未修改：`Core/ShellRuntimeProbe.cs`、`Unity/工具/wf_runtime_run.py`、`wf_runtime_diff.py`、`wf_pixdiff.py`、`wf_runtime/README.md`、`specs/`、其它 `RuntimeProbes/*`（并行子代理的 `SocialProbeMap.cs` 等不是本件写的）、任何产品 `Shell/*` / `Core/*` 源码、既有文档/账本。未建 `.meta`（Unity 下次打开工程会自行生成；正式 PlayerBuild 出包前按项目流程处理）。

**自检（非运行）**
- `TMPDIR=/tmp/wfcheck_probe_mainmenu bash d:/4/Unity/工具/typecheck.sh`：最终一次全量扫描结果 **运行时错误数 0 / 编辑器错误数 0**（本件两文件 0 error；中途曾出现的 10 条运行时错误来自并行子代理当时尚未收口的 `SocialProbeMap.cs` / `GameplayProbeSupport.cs`，对方修正后已归零）。这只是编译类型检查，不等于运行时验证。
- 6 个场景各跑 `wf_runtime_run.py --side both --scenario <file> --out-root d:/4/_tmp_view/runtime_probe/_dryrun --dry-run`：**rc=0**（仅 schema/步骤规划校验；dry-run 明确不探测进程、不写文件、不启动任何东西）。⛔ 这不是运行期证据，也不是 L2/L4。

## 二、口径与结构事实

1. **复刻外壳不是 uGUI 自绘**：主菜单是过程式世界空间 quad + `Label`/`ImageQuad`。`ShellRuntimeProbe.CaptureNode` 只读「解析到的那个 GameObject 自身」上的组件；本映射每个键都指向一个**真实存在或有明确条件才存在的 GameObject/Component**，不返回祖先/替身来冒充。
2. **节点来源全部读自复刻源码**（只读）：`Shell/MainMenuRuntime.cs` 的 `Build` / `BuildNavigationPanel` / `NavButton` / `BuildGameModes` / `BuildModeCard` / `BuildDraftStateBar` / `BuildRankedSealRow` / `BuildEventProgression` / `BuildChatPreview`，`Shell/TopBar.cs` 的 `Build` / `BuildPlayerProfile` / `BuildResourcesBar`，`Shell/BadgeNotifications.cs` 的 `BadgeWiring.Attach`，`Shell/UiBadgeNotification.cs`，`Shell/MessageToast.cs` + `Battle/ErrorMessageBanner.cs`，`Shell/ToastNotifications.cs`，`Shell/EventBadge*.cs`，`Shell/InboxWindow.cs`，`Shell/RankedArmyBonusCard.cs`。
3. **注册门控**：`MainMenuProbeMap.Install()` 只在 `WF_RUNTIME_DIR` 非空时登记（与通用底座启用条件相同）；未启用时零注册、零分配。`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` + `SubsystemRegistration` 复位 `_installed`，幂等。`RuntimeProbeRegistry.RegisterTarget/RegisterNode` 覆盖同键；解析器只做 `Transform.Find`/`GetComponent`/读公开 getter；半销毁对象/异常由 `RuntimeProbeRegistry.TryResolve` 捕获并记 `unresolved`，不外抛。
4. **运行时根定位（只读）**：`MainMenuRuntime.Instance`（Awake 赋值；取不到时 `FindObjectsByType(Include)`）；`MainMenuWindow = MainMenuRuntime.Window`（回退 `rt.transform.Find("MainMenu")`）；左栏/顶栏/聊天预览优先在 `ShellRuntime.Instance.transform.Find("Safe area Only Horizontal")` 下找（独立场景无壳时退回 `rt.transform`）。⚠️ 有意不调用 `ShellRuntime.SafeAreaOnlyHorizontal` 这个 getter——它会 `EnsureSafeZones()` 补建对象，不属只读。
5. **键名稳定语义**：`<域>.<区域>.<元素>.<属性>`；`d1.nav.<home|collection|shop|rewards|social>.*` 对应原版五颗；`d1.nav.event.*` / `a8.badge.nav.event*` 是复刻 🔶 自建第六颗（恒隐，单列）；资源按**币种语义名**而非位置下标（显隐/顺序会漂）；模式卡按 `skirmish/ranked/draft/practice/tutorial` 语义名而非显示标题。

### 2.1 复刻树速查（探针定位依据）

- 运行期根：`MainMenuRuntime` 所在对象（场景根 `MainMenu`）→ 子 `MainMenu`（`MainMenuWindow`，含 `Background/Gradient`、`Safe area All/GameModes/Viewport/Content/...`）。
- 壳常驻：`ShellRuntime` 根 → `Safe area Only Horizontal` → `Navigation Panel`（`Background` / `Panel Shadow` / `Separators Left` / `Separators Right` / `Buttons Container/Main Menu Navigation Button - <Home|Collection|Shop|Rewards|Social>` 与 `Event Navigation Button`）、`Upper bar`、`ChatPreview`、`Toast Notification Controller`；`UI Error Message Controller (MUST BE ENABLED)` 由 `MessageToast.Ensure` 懒建（外层 MessageToast + 内层 ErrorMessageBanner 两层同名 GO）。独立主菜单场景（无壳）时这些直接挂 `rt.transform`。
- 导航钮子件：`Image`（图标 quad，也是 hover tint 目标）、`Text Background`（名牌底 quad）、`Text`（Label）、`Selected highlight`（仅选中/淡出颗存在）、`Badge Highlight`（quad + `UiBadgeNotification`）、`OneText`（计数 Label，与 Badge 同级挂在钮根；⚠️ 原版计数 TMP 位置可能不同）、`Hit`（透明命中区 quad + `WindowButton`，不另注册键）。
- 顶栏 `Upper bar`：`Background`；`SettingsBtn`（`Image` / `Badge Highlight` / `OneText`）；`TopBarButtons/InboxBtn`（`Image` / `Badge Highlight` / `OneText`）；`TopBarButtons/Challenge button`；`TopBarButtons/Feedback Button`（恒隐）；`Player Profile`（`Background` / `Player Name` / `Avatar Item Small/Border`、`Avatar Item Small/Image` / `Player Level/Icon`、`Player Level/Player Level Text`）；`Resources Bar/Resources Container/Resource Counter Item...`（`Resource Bar Background/Resource QuantityText` 与 `Icon/Image`）。`TopBar.LastBuilt` 仅当 `Root == Upper bar` 才算绑定（卡组编辑场合同名组件不串）。
- 模式卡 `Content` 直接子件默认（离线兜底 + 本地运营卡）：`Base Game Mode Container 1x2 - Skirmish`、`Base Game Mode Container 1x2 - Ranked`、`Draft Game Mode Container 1x2`、`Base Game Mode Container 1x1 - Practice`、`Base Game Mode Container 1x1 - Tutorial`、`Reward Event Container 1x1`（🔶 本地模拟奖励活动卡，默认数据有效，位于 col4 屏外但仍建节点）。每卡通用子件：`Background Image`（quad）、`TextDarkening`（quad）、`Event Title`（Label）、`Border`（九宫）、`Hit`（命中 + `WindowButton`）；Ranked 另 `Rating/Mission Milestones Progress/steps/RankedSealStep 0..3` + `Rating/Global Rating`；Draft 另 `State/Victory Counter Icon/{Image,Victories}`；计时行只在数据给到期时刻时建 `Timer Description`、`Clock Icon`、`Timer Text`（原版是 `Timer With Time Description` 容器，复刻是卡下平铺三件，**无容器节点**）。

## 三、逐键表（155 键）

列说明：
- **默认**：`●` 默认主菜单必有；`◐` 条件存在（条件写在中列；不满足时解析器返回 null → 底座记 `unresolved`，属预期）；`○` 仅自建/条件事件/窗打开时。
- **通用可测**：底座 `snapshot` 对该类型的真实读数；`watch` 可用 props 仅列两端交集或注明 replica-only。材质 shader 内部参数、UV、顶点色、旋转不在通用读数内。
- 原版列：给候选选择器/证据；`待校准` = 尚未实机核；`⚠mod` = 离线原版被改写不作 vanilla golden。

### 3.1 主菜单窗口与导航面板（8 键）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `d1.menu.root` | `MainMenuRuntime.Window.gameObject`（回退 `rt/MainMenu`），Transform | ● | activeSelf/activeInHierarchy/childCount；watch `activeSelf,activeInHierarchy` | 原版常驻 `MainMenuWindow`（根含背景+模式卡，开子窗隐藏）；候选 `path=Game UI/Main  Canvas/MainMenu,name=MainMenu,first` 待校准；可作为结构/显隐 L3/L4 基础 |
| `d1.menu.background` | `MainMenu/Background/Gradient`，ImageQuad | ● | tint/alpha/texture/renderQueue；watch `alpha,tintA,tintR` 等 | 原版 `MainMenu/Background`（UIGradient 渐变 188°）；候选待校准；背景本体未被 mod 改，可 L3；渐变色以像素/tint 终值核 |
| `d1.nav.panel` | `Navigation Panel`，Transform | ● | activeSelf/activeInHierarchy/childCount | 原版 `Safe area Only Horizontal/Navigation Panel`（RT1103，191 宽全高）；开全屏窗时收起后 activeSelf=false 或位置收起；候选已由 `agent_nav_social.json` 同族路径佐证，仍待快照校准 |
| `d1.nav.panel.background` | `Navigation Panel/Background`，ImageQuad | ● | Tint/alpha；⚠️ 四角顶点色（BL/BR/TR/TL）**通用读数不采** → 缺口 | 原版 White Square × `UICornersGradient` 四色（D1-NAV-007/008）；通用只比基色/alpha；四角颜色需像素或顶点色专用探针 |
| `d1.nav.panel.shadow` | `Navigation Panel/Panel Shadow`，ImageQuad | ● | tint/alpha/texture；⚠️ `localRotation` −90° 不在通用读数 → 缺口 | 原版 RT 1928.744×69.976 旋转 −90° 竖影；复刻已对齐（L:SHELL-D1-002）。旋转/朝向靠截图/几何探针，不在本键 generic 判据 |
| `d1.nav.panel.separator_left` | `Separators Left`，ImageQuad | ● | tint/alpha | 原版古铜色分隔线 `40k_Separator_Fade_Sides_Vertical`；候选 name 待校准 |
| `d1.nav.panel.separator_right` | `Separators Right`，ImageQuad | ● | tint/alpha | 同上 |
| `d1.nav.panel.buttons` | `Buttons Container`，Transform | ● | activeSelf/childCount | 原版 VLG 容器（164.379×931.66）；子按钮数/集合由状态流 `modeCards`? 否，nav 五颗固定；Event 颗数原版按事件动态 |

### 3.2 左导航五颗（25 键；`<id>` 逐个列全）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `d1.nav.home.button` | `Buttons Container/Main Menu Navigation Button - Home`，Transform | ● | activeSelf/childCount；watch `activeSelf,scaleX,scaleY` | 原版 `Main Menu Navigation Button - Home`（EverguildToggle，默认 m_IsOn=1）；未改子件可 L3/L4；复刻另有透明 `Hit/WindowButton` 替代原版 EverguildToggle（结构自建、语义对齐） |
| `d1.nav.home.bg` | 同上钮 `/Text Background`，ImageQuad | ● | tint/alpha/texture | 原版名牌底 `40k_main_bt_nametag`；hover 时不变（只有图标 tint）；候选 name 已对照 D1-NAV-021 |
| `d1.nav.home.icon` | 同上钮 `/Image`，ImageQuad | ● | tint/alpha/texture；watch `tintR,tintG,tintB,tintA,alpha,scaleX,scaleY` | 原版 Home 图标 `40k_main_bt_play` 156.349×137.435（唯一非方图）；hover 浅蓝 `NavHoverKey=(0.7216981,0.8151793,1)`、press 0.7843、fade 0.1s；已选中不吃 hover（D1-NAV-024/025） |
| `d1.nav.home.title` | 同上钮 `/Text`，Label | ● | text/plain/font/mat/color/fontSize/alignment；watch `text,alpha,colorR/G/B/A,fontSize`（`fontPx` 仅 replica） | 原版 TMP 节点候补名 `Text (TMP)`，中文「玩」（官方 zh）；字体 Pragati fs33 base24 auto[18..33] 色 (0.9961,0.9294,0.7098) Capline；离线原版左栏未被 mod 改 |
| `d1.nav.home.overlay` | 同上钮 `/Selected highlight`，ImageQuad（仅当前选中或淡出中存在） | ◐ 仅选中颗；默认 Home 有 | tint/alpha（quad）；watch `alpha,tintR,tintG,tintB,tintA,scaleX,scaleY` | 原版五颗各常驻一颗 `Selected highlight`（红 (1,0.08054,0,1)、Toggle.PlayEffect CrossFadeAlpha 0↔1 线性 0.1s、ignoreTimeScale、五颗里仅 Home 视觉亮）；复刻「建/删」使未选中颗 unresolved 属预期；淡入 0.1s 用 `unscaledDeltaTime` 线性；切页淡出的是**旧节点**，通用 watch 抓不到重建的新节点 → 专用状态流 |
| `d1.nav.collection.button` | `.../Main Menu Navigation Button - Collection`，Transform | ● | 同上 | 原版同名钮；未改子件 |
| `d1.nav.collection.bg` | 钮 `/Text Background` | ● | tint/alpha | 同族 |
| `d1.nav.collection.icon` | 钮 `/Image`（`40k_main_bt_collection`，140²） | ● | tint/alpha | hover 浅蓝；默认未选中故可悬停 |
| `d1.nav.collection.title` | 钮 `/Text`（中文「收藏」） | ● | text/font/mat | 原版 TMP 自适应到 30.45（max33，COLLECTION 较长） |
| `d1.nav.collection.overlay` | 钮 `/Selected highlight` | ◐ 仅 Collection 选中/淡出时 | 同 home.overlay | 未选中默认 unresolved；切换时的淡出曲线走状态流 |
| `d1.nav.shop.button` | `.../Main Menu Navigation Button - Shop`，Transform | ● | 同上 | 未改子件 |
| `d1.nav.shop.bg` | 钮 `/Text Background` | ● | tint/alpha | 同族 |
| `d1.nav.shop.icon` | 钮 `/Image`（`40k_main_bt_shop`） | ● | tint/alpha；watch 同 home.icon | **未选中 hover 主测目标**（`mainmenu.nav_hover_unselected.json`）；原版 EverguildToggle ColorTint 对 targetGraphic=自身 Image；复刻 WindowButton.TintOn(iconQ) |
| `d1.nav.shop.title` | 钮 `/Text`（中文「商店」） | ● | text/font/mat | 同族 |
| `d1.nav.shop.overlay` | 钮 `/Selected highlight` | ◐ 仅选中/淡出 | 同 home.overlay | 默认 unresolved |
| `d1.nav.rewards.button` | `.../Main Menu Navigation Button - Rewards`，Transform | ● | 同上 | 原版带 `GameObjectUniqueIdentifier=RewardsMenuButton`（复刻注册于 MenuTutorialFlow）；未改子件 |
| `d1.nav.rewards.bg` | 钮 `/Text Background` | ● | tint/alpha | 同族 |
| `d1.nav.rewards.icon` | 钮 `/Image`（`40k_main_bt_rewards`） | ● | tint/alpha | 同族 |
| `d1.nav.rewards.title` | 钮 `/Text`（中文「奖励」） | ● | text/font/mat | 同族；红点源 RewardsBadge（见 3.6） |
| `d1.nav.rewards.overlay` | 钮 `/Selected highlight` | ◐ 仅选中/淡出 | 同 home.overlay | 默认 unresolved |
| `d1.nav.social.button` | `.../Main Menu Navigation Button - Social`，Transform | ● | 同上 | 原版受 FeatureChecker{Alliances} 门控（D1-NAV-002）；复刻 `NavItemShown(4)=FeatureChecker.IsEnabled(Alliances)` 默认 true；离线 `NavSocialProbe` 可能按登录态隐藏 → 运行显隐只 L3 |
| `d1.nav.social.bg` | 钮 `/Text Background` | ● | tint/alpha | 同族 |
| `d1.nav.social.icon` | 钮 `/Image`（`40k_main_bt_friends`） | ● | tint/alpha | 同族；若离线游客态隐藏则 unresolved |
| `d1.nav.social.title` | 钮 `/Text`（中文「社交」；原版 mTerm `…/Friends`） | ● | text/font/mat | 原版英文 SOCIAL / mTerm Friends；离线运行值不是 vanilla 文案判据时只 L3 |
| `d1.nav.social.overlay` | 钮 `/Selected highlight` | ◐ 仅选中/淡出 | 同 home.overlay | 默认 unresolved |
| `d1.nav.event.button` | `Buttons Container/Event Navigation Button`，Transform（🔶 自建第六颗，`NavItemShown(5)=false` → SetActive(false)、不建 Hit） | ○ 恒隐自建 | activeSelf/activeInHierarchy（应 false）；watch `activeSelf` | **原版没有永久第六颗**：原版 `NavigationPanelController.BuildEventButtons` 按在期 Parent 事件各建一颗 `Event Navigation Button`（复刻只建一颗总入口，偏离已记）；不作原版对照，只作复刻 L2 负例/缺口记账；不进默认 enter 模板 |

### 3.3 顶栏（31 键）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `d1.topbar.root` | `Upper bar`，Transform | ● | activeSelf/childCount | 原版 `Safe area Only Horizontal/Upper bar`（RT1092，1920×100）；未改子件可 L3/L4 |
| `d1.topbar.background` | `Upper bar/Background`，ImageQuad（`UI_Main_Upper_bar`） | ● | tint/alpha/texture | 原版带 `UIAnchorAvoidSafeArea`（安全区适配在父级 Safe area）；候选 name Background |
| `d1.topbar.settings.button` | `Upper bar/SettingsBtn`，Transform | ● | activeSelf/childCount | 原版 `SettingsBtn`（87.78×61.73，OpenWindowButton→设置窗）；未改子件 |
| `d1.topbar.settings.icon` | `Upper bar/SettingsBtn/Image`，ImageQuad（`UI_Settings_Icon`） | ● | tint/alpha/texture；watch `tintR,tintG,tintB,tintA,alpha` | 原版 EverguildButton ColorTint：Normal 白、HL/SEL 0.9607843、PR 0.7843 fade0.1 target=自身 Image；复刻 TopBar.Wire 直接把 WindowButton 挂这颗 quad（含 pad 命中） |
| `d1.topbar.inbox.button` | `Upper bar/TopBarButtons/InboxBtn`，Transform | ● | activeSelf/childCount | 原版 `InboxBtn`（55×40，OpenWindowButton→`Inbox Menu`）；⚠mod 离线内容被换成自建收件箱，按钮结构未改；聊天入口被 ChatBanProbe 禁，复刻以收件箱为入口 |
| `d1.topbar.inbox.icon` | `TopBarButtons/InboxBtn/Image`，ImageQuad（`40K_notification`） | ● | tint/alpha/texture | 原版白图 PA1；点开走真实输入，探针不代点 |
| `d1.topbar.challenge.button` | `TopBarButtons/Challenge button`，GO/ImageQuad（`40K_icon_duel`，默认 inactive） | ● 节点存在恒 inactive（无待处理挑战） | activeSelf/activeInHierarchy（默认 false）；snapshot tint/alpha | 原版 `ChallengeButton`（priority2）按 `PendingPracticeMatches.Count>0` 显隐；离线无挑战 ⇒ 隐藏；复刻 TopBar.WireChallengeButton/ChallengeEngine 同向。有挑战时的弹出/显隐需专用夹具 |
| `d1.topbar.feedback.button` | `TopBarButtons/Feedback Button`，GO/ImageQuad（`40K_icon_feedback`，恒 inactive） | ● 节点存在 inactive | activeSelf/activeInHierarchy（默认 false） | 原版 prefab `m_IsActive=false`、不接持久化动作（死引用）；复刻留盒不接线；只作恒隐结构对照 |
| `d1.topbar.profile.root` | `Upper bar/Player Profile`，Transform | ● | activeSelf/childCount | 原版 `Player Profile`（528.65×211.07，组件 PlayerProfileUIController）；⚠mod ProfileFixProbe 每秒补写名字/头像/等级 |
| `d1.topbar.profile.background` | `Player Profile/Background`，ImageQuad（`40k_main_player_frame`） | ● | tint/alpha/texture | 原版名牌底板 388×124；离线 ProfileFixProbe 可能补写外观但底板结构未改；候选待校准 |
| `d1.topbar.profile.name` | `Player Profile/Player Name`，Label（Asar fs32 auto[10..32] 色 .9686/.9137/.7137 不折行） | ● | text/font/mat/fontSize/alignment；watch `text,alpha,colorR/G/B/A,fontSize`（`fontPx` 仅 replica） | 原版 TMP Asar-Regular SDF fs32；离线 ProfileFixProbe 写 `name=deviceb`（⚠mod 数据源）；文字样式可对静态，文本内容只 L3/复刻 L2 |
| `d1.topbar.profile.avatar_border` | `Avatar Item Small/Border`，ImageQuad（`Player_Profile_Border`，PA1 内接） | ● | tint/alpha/texture | 原版盾框 `Player_Profile_Border`（Border 镜像/Image Container 层级见 TopBar 注释）；运行 sprite 由离线 ProfileFix 写入部分；结构/尺寸可 L3，头像映射为历史 P1 留观 |
| `d1.topbar.profile.avatar` | `Avatar Item Small/Image`，ImageQuad（运行期灌头像精灵，放大 2.0、PA1 内接实绘 204.4²） | ◐ 一张头像图都取不到时不建（`TopAvatar=null` 只剩盾） | tint/alpha/texture | 原版 `Avatar Item Small/Image` 运行时 sprite（离线 ProfileFixProbe 补写）；纹理名/颜色可对，具体头像资源依赖存档/离线补写 ⇒ 不做 vanilla golden，只 L2/L3 |
| `d1.topbar.profile.level.icon` | `Player Level/Icon`，ImageQuad（`UI_Button_Round_background`，53.12²） | ● | tint/alpha/texture | 原版等级圆牌 `UI_Button_Round_background`（A1637 订正不是金砖）；挂 Collector Level Tooltip（复刻未建该 tooltip → 缺口）；图标本体未改可 L3 |
| `d1.topbar.profile.level.text` | `Player Level/Player Level Text`，Label（Pragati fs37.2 auto[18..37.2] base36.89 白） | ● | text/font/mat/fontSize/alignment | 原版值来自 `PlayerDataManager.CurrentLevel`（服务器）；复刻 `CardTierConfig.PlayerLevelText`（🔶 4 标量自拟、玩家等级口径 1 级）⇒ 文本值只复刻 L2，样式可静态对照 |
| `d1.topbar.resources.root` | `Upper bar/Resources Bar`，Transform | ● | activeSelf/childCount | 原版 `Resources Bar`（671.05×71.165 右对齐 HLG spacing44）；⚠mod CurrencyFixProbe 改绘制但容器结构可观察 |
| `d1.topbar.resources.container` | `Resources Bar/Resources Container`，Transform | ● | activeSelf/childCount（= 已建资源格数） | 原版 `Resources Container`（布局组）；离线实拍 5 资源含 energy（mod 注入）vs 复刻默认 4 格（campaign_points/crystals/black_stones/gold）⇒ 数量差非缺陷，按状态记录 |
| `d1.topbar.resources.campaign_points.qty` | `CounterRef(Currency=71).Label` → `…/Resource Bar Background/Resource QuantityText`，Label | ●（Wallet.Of 默认 2000>0） | text/font/color；watch `text,alpha,fontPx`（fontPx replica-only）/ oracle `text,alpha` | 原版通用机制上限 `CampaignPoints.MaxAmount=2000` ⇒ 文案 `qty/max`；离线 CurrencyFixProbe 改绘制数据、离线实拍含活动点；只 L2/L3 |
| `d1.topbar.resources.campaign_points.icon` | 该格 `Resource Counter Item/Icon/Image`，ImageQuad（`40K_genearl_icon_Campaign_points`） | ● | tint/alpha/texture | 原版资源图标 60×59 左溢 −8.5px（LayoutElement 忽略布局）；本地图已导入；离线 CurrencyFix 大量改绘制 → 外观只 L3 |
| `d1.topbar.resources.gacha_tickets.qty` | CounterRef(70).Label | ◐ `WalletKey=null → Owned=0` 且非默认币 ⇒ **默认不建** | 条件同 campaign_points | 原版 owned>0 才显示；无离线/复刻数据触发 → 默认 unresolved 属预期 |
| `d1.topbar.resources.gacha_tickets.icon` | 该格 `Icon/Image`（`40k_topmarquee_currency_ticket`） | ◐ 同上 | — | 同上 |
| `d1.topbar.resources.raid_medals.qty` | CounterRef(60).Label | ◐ WalletKey=null 恒不建 | 同族 | 原版图标本地未查到（`Icon=null`）→ 即使有数也无图标；默认 unresolved |
| `d1.topbar.resources.raid_medals.icon` | 该格 `Icon/Image` | ◐ 不存在（Icon=null 且默认不显示） | — | 缺口如实：默认恒 unresolved |
| `d1.topbar.resources.crystals.qty` | CounterRef(10).Label | ●（DefaultCurrencies 恒显） | text/font/color；watch `text,alpha` | 原版默认三币之一；数字滚动 `SetQuantity(animated:true)` 0.5s `ceil` 写文本；离线 CurrencyFixProbe 改绘制/数值 ⇒ 只 L2/L3；滚动可 watch `text` 逐帧截断值 |
| `d1.topbar.resources.crystals.icon` | 该格 `Icon/Image`，ImageQuad（`40k_topmarquee_currency_crystal`） | ● | tint/alpha/texture | 原版圆图标；离线改绘制 → 只 L3 |
| `d1.topbar.resources.black_stones.qty` | CounterRef(20).Label | ●（恒显） | 同 crystals.qty | 同上 |
| `d1.topbar.resources.black_stones.icon` | 该格 `Icon/Image`（`40k_topmarquee_currency_blackstone`） | ● | tint/alpha/texture | 同上 |
| `d1.topbar.resources.gold.qty` | CounterRef(0).Label | ●（恒显） | 同 crystals.qty | 原版默认三币之一；只 L2/L3 |
| `d1.topbar.resources.gold.icon` | 该格 `Icon/Image`（`40k_topmarquee_currency_gold`） | ● | tint/alpha/texture | 原版金砖图标；只 L3 |
| `d1.topbar.resources.energy.qty` | CounterRef(72).Label | ○ 仅 `MainMenuRuntime.EnergyInResourcesBar=true`（离线 liveops 条件，本地默认 false） | — | 原版 `GeneralMenuController.Initialize` 条件插到 index0；离线实拍含 energy 属 mod/夹具态；默认 unresolved |
| `d1.topbar.resources.energy.icon` | 该格 `Icon/Image`（`40k_topmarquee_currency_energy`） | ○ 同上 | — | 同上 |

> 资源键的「已建出」判据：`TopBar.LastBuilt.Root == Upper bar` 且 `Counters` 里有该 `Currency` 的 `CounterRef`；`qty` 返回 `CounterRef.Label`，`icon` 沿 `Label.transform.parent`(九宫格 Resource Bar Background)`.parent`(Resource Counter Item)`/Icon/Image` 取真实 `ImageQuad`。不按位置猜币种。

### 3.4 聊天预览 ChatPreview（5 键，右上；出厂 activeSelf=false）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `d1.chatpreview.root` | `Safe area Only Horizontal/ChatPreview`（含子件 Container/Message Preview/Message Preview (1)/Button/ChatHit），Transform | ● 节点存在但 `SetChatPreviewVisible(false)` → activeSelf=false（无消息源恒关） | activeSelf/activeInHierarchy/childCount；watch `activeSelf` | 原版 `ChatPreview` 节点 GO activeSelf=true 但出厂 `icon.localScale=0`+`container.fillAmount=0`+文本组件 disabled（不可见）；复刻改用 activeSelf=false（实现差已记）。⚠mod ChatBanProbe 默认禁聊且隐藏分享，原版离线看不到正常展开态 → 只 L3 空态 |
| `d1.chatpreview.container` | `ChatPreview/Container`，ImageQuad（`Closed-Chat_background`，初始 fillAmount=0） | ●（inactive 子树内仍可解析） | tint/alpha/texture/fill；watch `fill,alpha,tintA` | 原版 Image Type=Filled fillAmount0→1；离线禁聊不展开；内容来源 = 在线聊天历史（已关服不可采）→ 只复刻 L2 / 静态 |
| `d1.chatpreview.icon` | `ChatPreview/Button`，ImageQuad（`40K_icon_menu_chat`，原版 icon 初始 scale0） | ●（inactive 子树） | tint/alpha/texture/scaleXY；watch `activeSelf,scaleX,scaleY` | 原版 `ChatPreview/icon` 出厂 scale(0,0,0)，Show → DOScale1.From(0)；复刻整块 activeSelf 开关；离线禁聊 → 不可 L4，复刻 L2/静态 |
| `d1.chatpreview.message0` | `ChatPreview/Message Preview`，Label（富文本 `<color=#00FF20>Player Name:</color> Message`，Pragati fs18 不折行 Ellipsis） | ●（inactive 子树） | text/plain/charCount/font/mat/overflow | 原版消息预览行有消息才展开；离线无真实聊天数据；复刻占位富文本 ≠ 线上内容 → 只结构/样式静态，内容 N/A |
| `d1.chatpreview.message1` | `ChatPreview/Message Preview (1)`，Label | ●（inactive 子树） | 同上 | 同上 |

### 3.5 模式卡区、变体专属与运营/事件卡（49 键）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `d1.mode.gamemodes` | `MainMenu/Safe area All/GameModes`，Transform | ● | activeSelf/activeInHierarchy/childCount | 原版 `GameModes`（ScrollRect 水平 Elastic，1752.96×1008.67）；⚠mod MenuLayoutProbe 改 sizeY/重排 ⇒ 运行几何/尺寸只 L3 |
| `d1.mode.viewport` | `GameModes/Viewport`，Transform | ● | activeSelf/childCount；clip 状态不在 generic 读数 | 原版 Viewport 挂 RectMask2D；复刻按显式 clip 形参裁切（无 ViewportClip 节点）→ 裁剪边界需像素/专用检测 |
| `d1.mode.content` | `GameModes/Viewport/Content`，Transform | ● | activeSelf/childCount（= 已建卡数含屏外汇总卡） | 原版 FlexibleGridLayout rows2 cols20 item535×414.4、出厂 0 子靠 liveop 实例化；⚠mod 后 7 张 412×319；卡集合由状态流 `modeCards.cards[]` 完整列出 |
| `d1.mode.skirmish.root` | `Content/Base Game Mode Container 1x2 - Skirmish`，Transform（col0，1×2 848.8 高） | ● 离线兜底手挑卡 | activeSelf/childCount/x/y；状态流另给 children[] | 原版无活动无卡；离线原版是 mod 注入 7 卡（小冲突/经典/2v2/选秀/在线对战/练习/播放教程）不是 vanilla；复刻兜底 5 张为 🔶 自选映射（卡图按名对）；只可作 L3 观察，整卡不 L4 |
| `d1.mode.skirmish.art` | Skirmish `/Background Image`，ImageQuad（`40k_main_GameMode_Skirmish`，UV 裁窗+烘入视差） | ● | tint/alpha/texture；watch `tintR,tintG,tintB,tintA,alpha,scaleX,scaleY` | 原版 `Background Image`（UIParallaxImage，材质 `Main Menu Container Parallax`，UV 视差每帧随 _ScreenPosition）；复刻建卡时把 du 烘进 UV 一次 → UV/shader 视差数值不在 generic 读数，gap；hover tint 可测 |
| `d1.mode.skirmish.title` | Skirmish `/Event Title`，Label（Pragati fs58.8 auto[18..72] 白左对齐） | ● | text/plain/font/mat/fontSize/alignment | 原版 `Event Title`（D1-MODE-010，`Pragati-Regular SDF` fs58.8 base36 auto[18..72] 左对齐）离线标题由事件注入非 vanilla；字体样式可对静态/原版未改子件，文案只 L3/复刻 L2 |
| `d1.mode.skirmish.border` | Skirmish `/Border`，GO（九宫 `40k_square_border` 13px/ppuMul5 灰 .33962 UI Additive） | ● | activeSelf/childCount；根组件读数（九宫子块集合不在 generic） | 原版 Border（D1-MODE-011，fillCenter0、无 Border Glow）；复刻已去掉误画的 Border Glow（L:SHELL-D1-001）；边框子块逐块需专门节点集合或像素 |
| `d1.mode.ranked.root` | `Content/Base Game Mode Container 1x2 - Ranked`，Transform | ● | 同 skirmish.root | 同卡族 mod 边界；原版 Ranked 变体 prefab `Ranked Game Mode Container 1x2` |
| `d1.mode.ranked.art` | Ranked `/Background Image`，ImageQuad（`Container_Image_Ranked`） | ● | 同 skirmish.art | 同上；离线卡图/名字被 mod 重排 |
| `d1.mode.ranked.title` | Ranked `/Event Title`，Label | ● | 同 skirmish.title | 同上 |
| `d1.mode.ranked.border` | Ranked `/Border`，GO | ● | 同上 | 同上 |
| `d1.mode.draft.root` | `Content/Draft Game Mode Container 1x2`，Transform | ● | 同 skirmish.root | 原版 `Draft Game Mode Container 1x2`（DraftMenuContainer）；离线注入卡非 vanilla |
| `d1.mode.draft.art` | Draft `/Background Image`，ImageQuad（`Container_Image_Draft`） | ● | 同 skirmish.art | 同上 |
| `d1.mode.draft.title` | Draft `/Event Title`，Label | ● | 同 skirmish.title | 同上 |
| `d1.mode.draft.border` | Draft `/Border`，GO | ● | 同上 | 同上 |
| `d1.mode.practice.root` | `Content/Base Game Mode Container 1x1 - Practice`，Transform（col3 row0，高 414.4） | ● | 同 skirmish.root | 原版 1×1 `Container Image Practice 1x1` 对应卡图；映射为复刻 🔶 自选；离线注入卡不 vanilla |
| `d1.mode.practice.art` | Practice `/Background Image`，ImageQuad（`Container_Image_Practice_1x1`） | ● | 同 skirmish.art | 同上 |
| `d1.mode.practice.title` | Practice `/Event Title`，Label | ● | 同 skirmish.title | 同上 |
| `d1.mode.practice.border` | Practice `/Border`，GO | ● | 同上 | 同上 |
| `d1.mode.tutorial.root` | `Content/Base Game Mode Container 1x1 - Tutorial`，Transform（col3 row1） | ● | 同 skirmish.root | 原版教程事件数据离线被 TipSkip/Stubs 压制；反馈兜底手挑卡；只 L3/复刻 L2 |
| `d1.mode.tutorial.art` | Tutorial `/Background Image`，ImageQuad（`Container_Image_Tutorial`） | ● | 同 skirmish.art | 同上；原版 oracle 候选未映射（名字不确定）→ 缺口 |
| `d1.mode.tutorial.title` | Tutorial `/Event Title`，Label | ● | 同 skirmish.title | 同上 |
| `d1.mode.tutorial.border` | Tutorial `/Border`，GO | ● | 同上 | 同上 |
| `d1.mode.skirmish.timer.description` | Skirmish `/Timer Description`，Label（Pragati fs42.95 auto[18..44] 白） | ◐ 仅 `hasTimerRow`（liveop 归属事件带未来到期时刻）才建；默认兜底卡无 | text/font/mat/fontSize | 原版 Timer With Time Description/Timer Description（fs42.95；三档前缀 Starts in/Ends in/Finished 由事件状态）；⚠mod EventDateProbe 把该行改写成「结束于：2027年2月28日」绝对日期 ⇒ 运行文案非 vanilla；默认 unresolved 属预期 |
| `d1.mode.skirmish.timer.icon` | Skirmish `/Clock Icon`，ImageQuad（`WF_icon_clock_for_shader` + UI Clock 材质 4s 呼吸/秒针） | ◐ 同上 | tint/alpha/texture；shader 参数不在 generic | 原版 Clock Icon `WF_icon_clock for shader` + `UI Clock` shader（`_Pulse/_MinMaxScale/_Rotation_Speed_Seconds`）D1-MODE-023；复刻 `MenuFxMaterials.Clock`；材质内部参数缺口 |
| `d1.mode.skirmish.timer.text` | Skirmish `/Timer Text`，Label | ◐ 同上 | text/font/mat/fontSize | 原版每约 1s 刷 `d h m`、最后 5 分钟 EndsSoon、到期隐藏；离线 mod 改写日期 ⇒ 只 L3；复刻到期数据源在 liveop（本地无在期活动）——将来夹具化后测 |
| `d1.mode.ranked.timer.description` | Ranked `/Timer Description`，Label | ◐ hasTimerRow | 同 skirmish.timer.description | 同族；Ranked/Skirmish 的 Timer Text 原版 fs32 差异为潜伏项（复刻当前建行 fs40）→ 数据接通后重点核 |
| `d1.mode.ranked.timer.icon` | Ranked `/Clock Icon`，ImageQuad | ◐ hasTimerRow | 同上 | 同族 |
| `d1.mode.ranked.timer.text` | Ranked `/Timer Text`，Label | ◐ hasTimerRow | 同上 | 同族 |
| `d1.mode.practice.timer.description` | Practice `/Timer Description`，Label | ◐ hasTimerRow | 同 skirmish | 1×1 Base 原版有 Timer 行；默认无数据 |
| `d1.mode.practice.timer.icon` | Practice `/Clock Icon`，ImageQuad | ◐ hasTimerRow | 同上 | 同上 |
| `d1.mode.practice.timer.text` | Practice `/Timer Text`，Label | ◐ hasTimerRow | 同上 | 同上 |
| `d1.mode.tutorial.timer.description` | Tutorial `/Timer Description`，Label | ◐ hasTimerRow | 同 skirmish | 同上 |
| `d1.mode.tutorial.timer.icon` | Tutorial `/Clock Icon`，ImageQuad | ◐ hasTimerRow | 同上 | 同上 |
| `d1.mode.tutorial.timer.text` | Tutorial `/Timer Text`，Label | ◐ hasTimerRow | 同上 | 同上（Draft 原版无 Timer 行 → 不注册 draft.timer.*） |
| `d1.mode.draft.state` | Draft `/State`，Transform（`Victory Counter Icon`+`Victories`；无进行中选秀时 `SetActive(false)`） | ● 节点存在（默认 activeSelf=false） | activeSelf/activeInHierarchy/childCount；状态流 children[] 可见 | 原版 Draft 专属 State 条（D1-MODE-024，535×109.52、RankSkull、Victories）；`DraftStateBarVisible` 只看静态存档；默认隐藏属预期；只 L3/复刻 L2 |
| `d1.mode.draft.victories` | `State/Victory Counter Icon/Victories`，Label（fs99.69 auto[18..99.69] 左对齐） | ●（inactive 子树） | text/font/mat/fontSize/color | 原版 `String.Format("{0}/{1}", CurrentStage, draftRounds)`（样例 2/12，当前 0/12? 复刻显示 wins/rounds）；离线 mod 选秀数据非 vanilla；复刻 L2 夹具 |
| `d1.mode.ranked.rating` | Ranked `/Rating`，Transform（仅该卡完整在视口内时建） | ● 默认偏移 0 有；滚动出视口可能无/重建 | activeSelf/childCount；状态流 children[] | 原版 `Rating ▸ Mission Milestones Progress ▸ steps`（D1-MODE-025）；离线 mod 卡子树待校准 |
| `d1.mode.ranked.seals` | `Ranked/Rating/Mission Milestones Progress/steps`，Transform（含 `RankedSealStep 0..3` 各 `Empty/Fill`） | ● 随 rating | activeSelf/childCount；逐颗 Fill/Empty 需 key 或 children[] 下钻 | 原版印玺颗数/点亮来自远端配置（RankedDivisionV2.TotalSeals/SealCount）；复刻兜底 4 颗/点亮数自定 → 运行状态只复刻 L2，原版离线值非 vanilla |
| `d1.mode.ranked.global_rating` | `Ranked/Rating/Global Rating`，Transform（节点常建，branch 决定启停） | ● 随 rating | activeSelf/activeInHierarchy/childCount | 原版 AllianceRatingDisplay 大段位图+名次；复刻 Branch 选择依赖本地存档/段位，文本占位；只复刻 L2/静态 |
| `d1.mode.ops.reward_event.root` | `Content/Reward Event Container 1x1`（`RankedArmyBonusCard`，位于 col4 屏外），Transform | ◐ 本地模拟表 `Resources/Art/ranked_army_bonus.json` 有效才建（默认有效） | activeSelf/childCount；状态流 modeCards.cards[] 标 source=replica-ops-local-sim | 原版 prefab `Reward Event Container 1x1`（RankedArmyBonusContainer）数据全来自 liveop 服务端；复刻 🔶 自设计本地模拟表（标题 RANKED ARMY BONUS / 剩余秒 / 加成阵营 [10,50,110]）⇒ **不作原版数值对照**，只复刻 L2/结构 |
| `d1.mode.ops.reward_event.title` | 运营卡 `/Event Title`，Label | ◐ 同上 | text/font/mat/fontSize | 同上；标题来自本地模拟 ⇒ 非 vanilla |
| `d1.mode.ops.reward_event.timer.text` | 运营卡 `/Timer With Time Description/Timer Text`，Label（默认 `--` 本卡专属占位） | ◐ 同上 | text/font/mat/fontSize | 同上；原版由事件剩余时间计算，复刻本地 FormatRemaining；只 L2 |
| `d1.mode.ops.reward_event.timer.clock` | 运营卡 `/Timer With Time Description/Clock Icon`，ImageQuad（`WF_icon_clock`） | ◐ 同上 | tint/alpha/texture | 同上 |
| `d1.mode.ops.reward_event.border` | 运营卡 `/Border`，GO（九宫 `40k_square_border` 灰 .3396 Additive） | ◐ 同上 | activeSelf/childCount | 同上；结构对原版 prefab 参考，运行值只 L2 |
| `d1.mode.ops.reward_event.badge` | 运营卡 `/Feature Badge`，ImageQuad（`UI_Army_Selection_Featured`） | ◐ 同上（图缺失时不建） | tint/alpha/texture | 同上 |
| `d1.mode.event.root` | `Content/Base Game Mode Container 1x2 Raid or Army Release`（liveop 事件驱动容器），Transform | ○ 本地目录无在期活动 → 默认不存在 | activeSelf/childCount | 原版真实活动容器；当前服务已关、离线仅 mod 注入，**默认 unresolved 属预期**；将来本地 liveop 夹具可作复刻 L2 |
| `d1.mode.event.title` | 事件容器 `/Event Title`，Label | ○ 同上 | text/font/mat | 同上 |
| `d1.mode.event.progression` | 事件容器 `/Event Progression`，Transform（进度条/里程碑子树） | ○ 仅事件归属 + Raid/Army Release 变体 + 高卡时建 | activeSelf/childCount；子件失败/数值为空属服务端缺数据 | 原版 Event Progression（`ProgressBar/Background/Fill Area/Fill/end/counter/Outline/Scoring Icon Holder/Over Image/Level/Current Milestone Level text`）；评分事件类型/进度在服务端，本地不画填充 → 默认不存在；缺口 |

### 3.6 通知红点红点徽记 A8.4（16 键；quad + 计数 Label 各一）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `a8.badge.nav.home` | Home 钮 `/Badge Highlight`，ImageQuad + `UiBadgeNotification`（defs=[]） | ● 节点常存；alpha=0 恒不亮 | tint/alpha（quad）；watch `alpha,tintA`（oracle 侧 alpha 可能来自 CanvasGroup）；计数/目标/补间不在 generic → 状态流 | 原版导航钮右上 35×35 `40K_notification_number` 灰图×BadgeTint；Home notificationDefinitions 空 → 恒隐藏；未改子件可对照 |
| `a8.badge.nav.home.text` | Home 钮 `/OneText`，Label（fs34 auto[18..34] 白） | ●（空串/alpha0） | text/plain/color/font/mat；watch `text,alpha,colorA` | 原版 `OneText` TMP 空串；复刻由 SetCountText 写，hide 空串；位置载体差异需注意（复刻与 Badge 同级在钮根；原版候选在 Badge 子树） |
| `a8.badge.nav.collection` | Collection 钮 `/Badge Highlight`（defs=CollectionBadge） | ● | 同 home；状态流读 count/targetAlpha/alpha/fading | 原版 Collection→CollectionBadge；离线/复刻计数来自各自数据（新卡/收藏通知）非直接 vanilla；淡入速率 3/s、ε0.01 来自原版反编译（D1-NAV-030） |
| `a8.badge.nav.collection.text` | Collection 钮 `/OneText` | ● | 同上 | 同上 |
| `a8.badge.nav.shop` | Shop 钮 `/Badge Highlight`（defs=ShopBadge+InventoryBadge） | ● | 同 home；状态流 | 原版 Shop→ShopBadge+InventoryBadge；计数来源离线/复刻各自提供；只 L3/复刻 L2 |
| `a8.badge.nav.shop.text` | Shop 钮 `/OneText` | ● | 同上 | 同上 |
| `a8.badge.nav.rewards` | Rewards 钮 `/Badge Highlight`（defs=RewardsBadge，useFilter） | ● | 同 home；状态流 | 原版由 Missions.CheckNotification 驱动；离线活动/任务数据被 mod 影响 ⇒ 运行计数只 L3；淡入曲线可对设计常量 |
| `a8.badge.nav.rewards.text` | Rewards 钮 `/OneText` | ● | 同上 | 同上 |
| `a8.badge.nav.social` | Social 钮 `/Badge Highlight`（defs=SocialBadge） | ●（若 Social 钮被 FeatureChecker/离线游客隐藏则父 inactive） | 同 home；状态流 | 原版 Social→SocialBadge（好友/联盟通知）；离线社交被 mod/云替代；只 L3/复刻 L2 |
| `a8.badge.nav.social.text` | Social 钮 `/OneText` | ● | 同上 | 同上 |
| `a8.badge.nav.event` | 🔶 自建第六颗 `/Badge Highlight`（`EventNavBadge`，隐藏颗） | ○ 自建；父恒 inactive | tint/alpha | 原版无永久第六颗；自建事件角标类型/源=本地 liveops 目录（今日恒 0）→ 不作原版对照；不进默认 enter |
| `a8.badge.nav.event.text` | 第六颗 `/OneText` | ○ 同 | 同上 | 同上 |
| `a8.badge.topbar.settings` | `Upper bar/SettingsBtn/Badge Highlight`（defs=[]） | ● alpha=0 恒不亮 | tint/alpha；状态流 | 原版 SettingsBtn definitions=[] 恒不亮（D1-TOP-004）；候选路径待校准 |
| `a8.badge.topbar.settings.text` | `Upper bar/SettingsBtn/OneText` | ● | text/alpha | 同上 |
| `a8.badge.topbar.inbox` | `Upper bar/TopBarButtons/InboxBtn/Badge Highlight`（defs=InboxBadge） | ● | tint/alpha；状态流 | 原版未读>0 显示计数；⚠mod InboxProbe 在 CheckNotification 先标已读再计数（run1 unread2→0），离线数据自建 5 封 ⇒ 计数规则/值只 L3；复刻 InboxData.UnreadCount 驱动，可作复刻 L2 |
| `a8.badge.topbar.inbox.text` | `Upper bar/TopBarButtons/InboxBtn/OneText` | ● | text/alpha | 同上 |

### 3.7 A8.1 壳侧瞬时横幅 MessageToast（12 键；懒建 → 全新主菜单首次 Show 前全部 unresolved 属预期）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `a8.toast.message.root` | `MessageToast.Instance.transform`（外层 `Safe area Only Horizontal/UI Error Message Controller (MUST BE ENABLED)`，含 MessageToast 组件），Transform | ◐ 首次 `MessageToast.Show/ShowError/Ensure` 才创建；仅当之前无任何提示时不存在 | activeSelf/childCount；状态流 present | 原版 `UIMessageController` 根 GO 同名（主菜单场景 parent=Safe area Only Horizontal，RT 存档 m_IsActive=false 但运行时 Instance 必活）；MessageToast.cs 复用 `Battle/ErrorMessageBanner` 实现，非 uGUI 同构 → 结构 L3/复刻 L2；离线 run1 未触发横幅无运行样本 |
| `a8.toast.message.banner` | `MessageToast.Instance.Banner.transform`（内层**同名** GO，`ErrorMessageBanner`），Transform | ◐ 同 root | activeSelf/activeInHierarchy/childCount；状态流 bannerPresent | 复刻实现细节（原版只有一层控制器）；无原版对应键 → 不作 L4 |
| `a8.toast.message.item0` | 内层 `Container/Error Mensage_Ref(Clone)` 第 0 个，Transform（池位 0；池内 5 条常驻，active 显示切换） | ◐ 池建后常驻（inactive）；池未建 unresolved | activeSelf/activeInHierarchy/scaleX/scaleY；watch `scaleX,scaleY,activeSelf`（oracle 若解析到 Image 则 alpha/tint 也可） | 原版 UIMessageController 5 条一池轮转；原版条目名/层级候选 `Error Mensage_Ref(Clone)` 待校准且 oracle 无 ordinal；复刻池位 0 首次被用（currentIndex 0→1） |
| `a8.toast.message.item0.text` | 池位 0 `/ErrorMesage Text`，Label（Pragati fs36 菜单档，颜色白/红随色档，alpha 终值动画） | ◐ 两级懒建：池先建；该 Label 只在槽位 0 首次 ShowItem 时 `Label.Create` 才存在（预热一条后通常已存在） | text/color/font/mat/alpha；watch `text,alpha,colorA,colorR,colorG,colorB` | 原版 `ErrorMesage Text`（菜单 fs36；战斗 fs60）；原版 TMP 子节点名/池位 ordinal 待校准；离线 run1 无触发数据 → 不能 L4；复刻 L2 |
| `a8.toast.message.item1` | 池位 1 `Error Mensage_Ref(Clone)`，Transform | ◐ 同 item0 | 同 item0 | 复刻池位 1 第二次使用（CurrentIndex 1）；原版 5 条轮转语义同；oracle ordinal 缺 |
| `a8.toast.message.item1.text` | 池位 1 `/ErrorMesage Text`，Label | ◐ 池建后仍须槽位 1 首次被 Show 才创建 Label（第二次触发）；之前 unresolved 属预期 | 同上 | 同上 |
| `a8.toast.message.item2` | 池位 2 | ◐ | 同 item0 | 同上 |
| `a8.toast.message.item2.text` | 池位 2 文本 Label | ◐ 槽位 2 首次被 Show 后才创建 Label；之前 unresolved 属预期 | 同上 | 同上 |
| `a8.toast.message.item3` | 池位 3 | ◐ | 同 item0 | 同上 |
| `a8.toast.message.item3.text` | 池位 3 文本 Label | ◐ 槽位 3 首次被 Show 后才创建 Label；之前 unresolved 属预期 | 同上 | 同上 |
| `a8.toast.message.item4` | 池位 4 | ◐ | 同 item0 | 同上；复刻第 5 条后 _currentIndex 回 0 |
| `a8.toast.message.item4.text` | 池位 4 文本 Label | ◐ 槽位 4 首次被 Show 后才创建 Label；之前 unresolved 属预期 | 同上 | 同上 |

> 读不到集合/队列：MessageToast.Instance.Banner 的 `ItemCount/CurrentIndex/VisibleCount/ShowCount/LastRawText/LastShownText` 与每条 `ActiveOf(i)/TimeOf(i)/ScaleOf(i)/TextOf(i)/BarTintOf(i)/TextColorOf(i)/BarBuiltOf(i)` 只在状态流 `messageToast` 输出；底座 generic snapshot 不读这些业务字段。

### 3.8 A8.2 任务/经验/等级飘窗 ToastNotificationController（3 键）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `a8.toast.notification.root` | `ToastNotifications.Instance.gameObject`（`Safe area Only Horizontal/Toast Notification Controller`，MainMenuRuntime.Build 调 ToastNotifications.Build 建），Transform | ●（建场即建，活跃条目 0 条） | activeSelf/childCount | 原版场景 `Safe area Only Horizontal/Toast Notification Controller`（RT1096，Canvas sortingOrder900 override sorting）；复刻为世界空间 quad+队列，层级同挂安全区；未触发样本（ORIG/OR1 无 toast 运行数据）→ 结构 L3/复刻 L2 |
| `a8.toast.notification.holder` | 根下 `Holder`，Transform（live 飘窗直接子件；默认 0 子） | ● | activeSelf/childCount（= live 条数）；逐条名字/位置/active 走状态流 `toastNotifications.holderChildren[]` | 原版 `Holder`（RT1100，a(1,0) pivot(1,0) apos(-21.42,0) 634.49×752.61）；复刻几何/挂点常量同源；live 条目动态创建无固定注册键 |
| `a8.toast.notification.templates` | 根下 `Templates`（复刻自建常关模板容器：Toast / Toast Collection Get XP / Toast Collection Level Up / Mission Toast Notification），Transform | ● inactive | activeSelf/childCount（4） | **复刻自建容器**（原版四份是独立 prefab 资产、场景 Holder 出厂 0 子）；原版无对应场景节点 → oracle 侧缺此键属预期，不作 L4；模板内容/四类类型由状态流 templates[] 记录 |

> ToastNotification 的 live 条目（如 `Toast Collection Get XP(Clone)` 等）是 `ShowInternal` 时动态创建并销毁的，通用 watch_begin 只能解析当时已存在的对象 → 捕获单条生命周期/停留 3s/出场 1s 需要状态流逐帧 `holderChildren[]` 或后续专用事件探针；不注册会频繁失效的键。

### 3.9 A9 收件箱窗（5 键，仅窗存在时解析；⛔ 离线两端内容均自建，不作 vanilla 内容对照）

| 键 | 复刻真实节点 / 组件 | 默认 | 通用 snapshot / watch | 原版对照、证据级别、mod 边界 |
| --- | --- | --- | --- | --- |
| `a9.inbox.window.root` | 场景中 `InboxWindow` 实例的 GO `Inbox Menu`（优先 activeInHierarchy；窗未创建/已销毁 → null） | ○ 默认主菜单无收件箱窗（懒开）；unresolved 属预期 | activeSelf/activeInHierarchy/childCount；状态流 inbox.windowPresent | 原版 `Inbox Menu`（BaseInboxWindow，type Popup placement15）；复刻 InboxWindow 实现；⚠mod 离线信封打开的是自建 5 封收件箱、原版在线邮件不同 → 结构 L3，内容只复刻 L2 |
| `a9.inbox.window.title` | `Inbox Menu/Content/Title`，Label（中文标题取 DailyData.InboxTitle） | ○ 窗开时有 | text/font/color；`fontPx` replica-only | 原版 Content/Title TMP fs48 base36 auto[18..48] 左对齐；本地化词条官方；内容非 vanilla 数据 |
| `a9.inbox.window.message_list` | `Inbox Menu/Content/Message List`，Transform（下挂 Viewport/Content 行列表） | ○ 窗开时有 | activeSelf/childCount；行数走状态流 inbox.messageRowCount；行集合不注册逐个键（按 idx 动态） | 原版 Message List（ScrollRect 垂直，Message Container 行）；离线 mod 5 封 vs 复刻本地种子信（数量/标题不同是各自自建）→ 只复刻 L2 |
| `a9.inbox.window.message_display` | `Inbox Menu/Content/Message Display`，Transform | ○ 窗开时有（空态可能整块关） | activeSelf/activeInHierarchy/childCount | 原版 Message Display（正文/标题/日期/Claim）；离线内容自建；只复刻 L2 |
| `a9.inbox.window.no_news` | `Inbox Menu/Content/No News Warning`，Label | ○ 节点常建（空态显示） | text/font/activeSelf | 原版 `No News Warning` 空态文案；离线/复刻数据不同步；只复刻 L2 |

> 未注册：Inbox 行内每封的标题/日期/New 标记/Claim 按钮状态（行是动态 prefab/本地种子，数量不固定；需要时用 `Message List/Viewport/Content` 下钻或后续专用 InboxStateProbe）；A9.4 公告/新闻、A9.6 WelcomePopup、A9.7 Rate/GameSunset/LaunchWishlist/LiveOpsFinalPopUp 在复刻未实现或离线无事件 → **无键可注册，列缺口**。

## 四、专用运行状态探针 `MainMenuRuntimeStateProbe`

### 4.1 启用、文件、时序

- **启用**：`WF_RUNTIME_DIR` 非空（与通用底座同目录）；`WF_RUNTIME_MAINMENU_STATE=0` 可单独关闭本探针。未启用时 `Install()` 直接返回 false：不建 GameObject、不进 LateUpdate、不建目录、不写文件。
- **自动安装**：`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] AutoBoot → Install`；`SubsystemRegistration` 复位静态状态。自己建 `DontDestroyOnLoad("~MainMenuStatePump")` 挂 `MainMenuRuntimeStatePump.LateUpdate → Tick()`；不依赖、不修改 `ShellRuntimeProbe`/`ShellRuntimePump`，两者可同时在同一个 `WF_RUNTIME_DIR` 输出（各自文件）。
- **输出**：`<WF_RUNTIME_DIR>/domain_state_mainmenu.jsonl`（UTF-8 无 BOM、LF；`StreamWriter` AutoFlush；每进程新建覆盖写；与 `runtime_trace.jsonl` 独立，**不进 diff 工具**）。
- **节奏**：每个 LateUpdate 构造 10 个 section 的紧凑 JSON 文本并比较；任一 section 变化 → 写一行 `state`（`changed=[变化 section 名]`）；完全无变化时每 1000 ms 写一行心跳（`heartbeat:true, changed:[]`）；过渡动画期间 tint/alpha 每帧变 → 逐帧一行，可还原曲线。`seq` 从 1 递增。异常只在 section 内折叠为 `{"_error":"Type: msg"}`（首见 warnings.log 一行）；`Sample` 外层异常按 1 s 节流写 `kind:"error"`。
- **只读保证**：只读公开状态 getter/字段、Transform 子节点、Label `.Text/.color`、ImageQuad `.Tint`；不调用任何会改状态的方法（不 `Recount/Refresh/Ensure/Step/Tick/Show/SelectNav`、不触发 `onClick`、不实例化材质）。`MessageToast.Instance`/`ToastNotifications.Instance` 等静态 getter 只读引用；不存在只记 present:false，不代 Ensure。

### 4.2 行 schema `wf-runtime-domain-state/1`

首行 `meta`：

```json
{"kind":"meta","schema":"wf-runtime-domain-state/1","domain":"mainmenu","side":"replica","probe":"MainMenuRuntimeStateProbe/1","probeVersion":1,"unity":"…","platform":"…","isEditor":false,"screenWidth":1600,"screenHeight":900,"scenario":"<WF_RUNTIME_SCENARIO>","scenarioDomain":"<WF_RUNTIME_DOMAIN>","systemLanguage":"…","utc":"ISO8601","utc_ms":0,"startedAppTime":0,"appTime":0,"frame":0,"file":"domain_state_mainmenu.jsonl","clockRule":"…","cadence":"…","sections":["mainMenu","windows","nav","topBar","modeCards","badges","messageToast","toastNotifications","eventBadges","inbox"],"side_rule":"…"}
```

后续每行 `state`：

```json
{"kind":"state","schema":"wf-runtime-domain-state/1","side":"replica","seq":1,"t_ms":12345.6,"utc_ms":0,"app_time_s":12.3,"frame":700,"scaled_dt_ms":16.6,"unscaled_dt_ms":16.6,"time_scale":1,"heartbeat":false,"changed":["nav","badges"],"state":{"mainMenu":{…},"windows":{…},"nav":{…},"topBar":{…},"modeCards":{…},"badges":{…},"messageToast":{…},"toastNotifications":{…},"eventBadges":{…},"inbox":{…}}}
```

时钟口径：`t_ms = Time.realtimeSinceStartup*1000`（进程单调墙钟，与 `runtime_trace.sample.t_ms` 同源）；`app_time_s=Time.time`；`scaled_dt_ms=Time.deltaTime*1000`；`unscaled_dt_ms=Time.unscaledDeltaTime*1000`；`time_scale=Time.timeScale`。数值 invariant、float `0.########`、NaN/Inf→null；字符串转义仅 JSON 必需字符；颜色统一 `[r,g,b,a]`。

### 4.3 各 section 字段表

| section | 字段（全部只读观测） | 主要源对象（复刻） |
| --- | --- | --- |
| `mainMenu` | `runtimePresent, runtimeEnabled, windowPresent, windowActiveSelf, windowActiveInHierarchy, windowState, selectedNav, selectedNavId, navPanelActiveSelf, navPanelActiveInHierarchy, chatPreviewVisible, navHighlightFades, scroll{present,enabled,offsetPx,velocity,dragging}` | `MainMenuRuntime.Instance`：`SelectedNav`、`ChatPreviewVisible`、`NavHighlightFadesForTest`、`ModeScroll.Enabled/Offset/Velocity/Dragging`；`MainMenuRuntime.Window.CurrentState` |
| `windows` | `available, openCount, open[{name,class,state,activeSelf,activeInHierarchy,hasType,type,hasPlacement,placement,isBaseMenu,closeOnEsc,updateNavPanel}], current, popUp, baseMenu, top` | `WindowsManager.Instance.openWindows/currentWindow/popUpWindow/BaseMenu/TopWindow`；`GameWindow` 公开字段 |
| `nav` | `present, items[5]{id,index,selfDesigned,selected,present,activeSelf,activeInHierarchy,iconTint[4],overlay{present,alpha,tint[4]},windowButton{present,hovered,pressed,state,interactable,isSelected,softDisabled},badge{…同 badges},titleText}, selfDesignedEvent{…同结构, index:5}` | 五颗钮 `GameObject`、`ImageQuad.Tint`、`WindowButton.Hovered/Pressed/State/Interactable/IsSelected/SoftDisabled`、`Label.Text` |
| `topBar` | `present, partsBound, activeSelf, activeInHierarchy, playerName, levelText, avatarPresent, avatarTint[4], counters[{id,currency,text,shown,value,target,from,t,animating,iconPresent,textColor[4]}], overlayOn, buttons{settings,inbox,profile,challenge→windowButton 字段}, challengeRootPresent, challengeRootActive` | `TopBar.LastBuilt`（仅 `Root==Upper bar` 时用）：`PlayerName.Text`、`Counters[].{Spec.Currency,Label.Text,Shown,Value,Target,From,T,Animating}`、`SettingsHit/InboxHit/ProfileHit/ChallengeHit`、`OverlayOn`、`ChallengeRoot`；名牌/等级 Label 直读 |
| `modeCards` | `present, contentActiveSelf, contentActiveInHierarchy, cardCount, cards[]{index,name,source,activeSelf,activeInHierarchy,x,y,childCount,titleText,artTint[4],windowButton{…},children[]{name,activeSelf,activeInHierarchy,childCount}}`；`source` ∈ `replica-fallback / replica-ops-local-sim / liveop-event-driven / other` | `Safe area All/GameModes/Viewport/Content` 每个直接子件（含 inactive）、子件 `Label.Text`/`ImageQuad.Tint`/`GetComponentInChildren<WindowButton>(true)`、直接子节点集合 |
| `badges` | `instances[8]{key,present,quadTint[4],ownerRootActive,componentPresent,count,targetAlpha,alpha,fading,showCounter,definitions[类名],shownText}, providerCount, managerNotifications[]{type,count}`；keys=`nav.home/collection/shop/rewards/social`, `nav.event_selfdesigned`, `topbar.settings`, `topbar.inbox` | 各处 `Badge Highlight` 的 `ImageQuad.Tint`、`UiBadgeNotification.{CurrentCount,TargetFade,CurrentAlpha,Fading,showCounter,notificationDefinitions}`、`OneText.Text`、`UiBadgeNotificationManager.{ProviderCount,Notifications}`（只读聚合表，不 Refresh） |
| `messageToast` | `present, built, bannerPresent, bannerActiveSelf, bannerActiveInHierarchy, itemCount, currentIndex, visibleCount, showCount, lastRawText, lastShownText, items[]{i,active,t,scaleX,text,barBuilt,textColor[4],barTint[4]}` | `MessageToast.Instance.{Built,Banner}`；`ErrorMessageBanner.{ItemCount,CurrentIndex,VisibleCount,ShowCount,LastRawText,LastShownText,ActiveOf,TimeOf,ScaleOf,TextOf,BarBuiltOf,TextColorOf,BarTintOf}` |
| `toastNotifications` | `present, built, liveCount, scheduledCount, freeSpot, showCount, lastShownType, lastShownText, holderPresent, holderChildren[]{name,activeSelf,activeInHierarchy,localY,childCount}, templates[4]{type,present,activeSelf}` | `ToastNotifications.Instance` 公开属性 + `Holder` 子节点；`TemplateOf(type)`；`LastShownType/Text`；不读私有 `_live/_scheduled`（数量经公开 `LiveCount/ScheduledCount`） |
| `eventBadges` | `controllerPresent, lastBuilt, instances[]{name,activeSelf,holderBound,textBound,playing,text}` | `EventBadgeController.InstanceOrNull.LastBuiltForTest`；`FindObjectsByType<EventBadge>(Include)` 的 `IsPlayingForTest/notificationHolder/notificationText.Text`（复刻只有逻辑壳 → holderBound/textBound 应 false） |
| `inbox` | `windowPresent, activeSelf, activeInHierarchy, windowState, titleText, messageRowCount, noNewsPresent` | `FindObjectsByType<InboxWindow>(Include)` 优先 active；`CurrentState`、`Content/Title`、`Content/Message List/Viewport/Content.childCount`、`No News Warning`；不读邮件正文/已读/奖励等业务数据（避免越权） |

### 4.4 接入说明（后续专用对拍/分析；本轮未写工具）

1. 本轮**没有**改 `wf_runtime_diff.py`，通用 diff 不读 `domain_state_mainmenu.jsonl`。后续若要自动判定，建议新增独立 `wf_runtime_state_diff.py`（不在本白名单）消费 `wf-runtime-domain-state/1`：按 `seq` 对齐、按 `app_time_s` 归一时间轴、对 `nav.items[].icon/overlay`、`modeCards[].artTint/windowButton`、`badges.instances[].alpha`、`messageToast.items[]` 做曲线/事件断言；不要混进通用 numeric-watch 路径。
2. 与 `runtime_trace.jsonl` 对齐：同一 run 目录两份文件；用 `t_ms`/`app_time_s`/`frame` 关联 marker（runner 写入的 control seq 在 trace 有 ack；状态流不写 control ack，只用时钟/帧对齐）。两文件时钟起点一致（`Time.realtimeSinceStartup`）。
3. 建议离线校验：逐行 `json.loads`；断言首行 `kind=meta.schema`；后续 `schema` 相同、`seq` 严格递增；`state.changed` ⊆ sections；默认 `meta.sections` 10 项；无 `error` 行（若某 section `_error` 说明产品对象读取异常，须先修探针/定位，不当通过）。
4. 原版对应状态流：本轮**未写** oracle 侧专用状态探针（原版 `ShellRuntimeOracleProbe` 已能读 Toggle/Selectable/CanvasGroup 的通用字段，但无 `domain_state_mainmenu.jsonl` 等价物）。原版对照先用通用 snapshot/watch + 候选选择器；需要逐帧「原版通知队列/Toast 停留」时另立 oracle 专用适配器（白名单外，须另行施工/编译 DLL），本件只给复刻侧 schema 与语义口径。
5. 开销：默认关；开启后每 LateUpdate 约几十次 Transform.Find/小字符串分配（只在启用时）；首轮实跑仍应量一次帧时间影响并记入 run 报告。

## 五、通用 snapshot/watch 直接可测 vs 需专用事件/状态探针

| 面 | 通用 snapshot 直接测 | 通用 watch 直接测 | 需专用状态/事件探针或其它手段 |
| --- | --- | --- | --- |
| 导航五颗静态外观（图标/名牌底/标题/徽章 alpha） | ✅ 亮色材质、tint、alpha、文字、字体、字号 | ✅ 静态值可 watch（无变化即水平线） | 计数值/目标 alpha/fading 只有状态流 |
| 未选中 hover 浅蓝淡入/移出回落 | — | ✅ 只要目标 `d1.nav.shop.icon` 稳定存在：watch `tintR,G,B,A,alpha,scaleX,scaleY`；首次两端机制不同（uGUI 按通道补间 vs 复刻每帧 Lerp），阈值待首轮实跑定 | 状态流补充 `windowButton.hovered/state`；若原版 hover 实际不是线性，以原版新采曲线为准 |
| 已选中不响应 hover 负例 | ✅ hover 前后 snapshot 对比 | ✅ watch 目标稳定存在（home icon + home overlay），预期全程常数 | 状态流证 `hovered:false`；窗口若初始不是 Home 则目标 null → 未决 |
| 选页切换时旧高亮淡出 + 新选中高亮淡入 0.1s | ❌ 旧节点淡出后销毁、新节点新建，静态 snapshot 抓不到过程（终态只能看当前 overlay） | ❌ watch_begin 解析时新 overlay 尚不存在；旧节点淡出结束即销毁 → `target_lost`，且同刻只允许一组 | **状态流 `nav.items[].overlay` 每帧（选中/淡出中所有按钮）+ `navHighlightFades` + `selectedNav`**；原版需要 oracle 等价事件探针（五颗常驻 alpha）另写 |
| 资源数字滚动 0.5s `ceil`/文本终值 | ✅ qty Label text/color/font；终态字符串 | ◐ watch `d1.topbar.resources.<id>.qty` 的 `text(textHash)` 可看截断值步进（两端 `text` 支持；`fontPx` 仅 replica）；需真实触发钱包变动 | 状态流 `counters[].value/target/from/t/animating` 给内部数值与段；触发动作需真实 UI（领奖/购买）或隔离档夹具，探针不代改钱包 |
| 模式卡 hover 色偏淡入（0.9608） | ✅ 前后 tint 终值 | ✅ `d1.mode.skirmish.art` 持久存在；watch tint/alpha/scale（无缩放位移应保持 1） | 状态流补 `windowButton.hovered/state` + `artTint`；视差 UV 烘焙/原版 shader 不在通用读数 → 像素/专用 |
| 模式卡子节点集合 / 卡片集合随滚动重建 | ◐ 单卡 root childCount；逐子件需逐个键 | ❌ 滚动会销毁重建卡节点（watch 目标失效） | **状态流 `modeCards.cards[].children[]`** + `scroll`；卡卡数量/名字/显隐变化逐帧 |
| 徽记 alpha 3.0/s 淡入淡出 | ✅ 终态 quad tint.a / Label alpha | ◐ 可 watch `a8.badge.*` 四元 `alpha,tintA`；但需真实触发计数变化且目标节点常驻（满足） | 状态流 `badges.instances[].{count,targetAlpha,alpha,fading,shownText}` 与聚合表是判定主数据；**通知队列/计数变化事件**只有状态流；原版需要 oracle 等价状态探针 |
| 徽记计数文本 OneText | ✅ text/plain/color/alpha | ✅ 可 watch `text`（目标常驻） | 计数来源（definitions 聚合）由状态流 + 各自业务数据前态/后态确认；`InboxBadge` 离线规则被 mod 改，不作 vanilla |
| UIMessageController / MessageToast 池/入场/停留/淡出 | ◐ 池已建后 snapshot 读各 item active/scale/tint/text 终态；池未建时 unresolved | ✅ 先预热建池、等首条结束；watch `item0..4` 的 `scaleX,scaleY,activeSelf` 可逐帧看 0.3→1（0.15s OutQuad）、2.0s 后 alpha 淡出到 2.25s inactive（scale 在 fade 不变；alpha 需 watch `.text` 的 `alpha,colorA` 或状态流 `textColor/barTint`）；⛔ 同一时刻只允许一组 watch | 队列轮转 `CurrentIndex/ShowCount/VisibleCount/LastShownText`、每池位 `t/active/scale/text` 与逐帧颜色只有状态流 `messageToast`；原版池位 ordinal/TMP 子节点待校准；触发必须真实 UI，探针不代 Show |
| ToastNotificationController 任务/经验/等级飘窗（A8.2） | ◐ 仅能读 Holder childCount/根/模板；live 条目动态 | ❌ live 条目在触发后才 Instantiate、3s+1s+1s 后销毁；watch_begin 抓不到未建对象 | **状态流 `toastNotifications.{liveCount,scheduledCount,freeSpot,showCount,lastShownType,lastShownText,holderChildren[]}`** 逐帧；或后续 oracle/replica 专用 Toast 生命周期事件探针；触发需真实进度/升级事件与隔离档 |
| EventBadge（活动角标 A8.3） | ❌ 复刻无视觉节点（prefab 本机拿不到，仅逻辑壳）→ 无键 | ❌ | 状态流 `eventBadges.{controllerPresent,lastBuilt,instances[].{playing,text,holderBound}}`；视觉缺口如实保留；原版离线目录无 Components[25] → 运行不可采，只能静态/复刻 L2 夹具 |
| 窗口栈/当前窗/弹窗/常驻主菜单 | ◐ snapshot 的 `windows` 由底座自带（开窗后各窗节点仍需各自键） | ❌ 窗对象新建/销毁频繁 | **状态流 `windows.*`** 每帧变化（开/关/背景切换顺序）+ `mainMenu.windowState/windowActiveSelf`；原版 `WindowProbe` P0:windows.tsv 仅调用日志，不是栈曲线 |
| 资源条 overlay（卡片详情抬高队列） | ◐ snapshot 读 renderQueue 可看到抬高后的值 | — | 状态流 `topBar.overlayOn` + 触发前/后 renderQueue snapshot；原版 ResourcesBarController.ToggleOverlay 行为不同机制（Canvas overrideSorting）→ 只能语义对照 |
| 运营卡 RankedArmyBonusCard 计时/标题/阵营图标轮播 | ✅ 静态 title/timer/根/边框/徽章 | 计时文本/轮播由 `RankedArmyBonusCard.Tick` 推进；状态流给 titleText/text；逐帧需 watch `timer.text`（replica Label text 支持，oracle 此卡不存在） | 本地模拟数据 → 只复刻 L2；原版无运行对应 |
| 四角渐变/旋转阴影/UV 视差/UI Clock shader 呼吸/模式卡遮罩逐块 | ❌ generic 不读顶点色、localRotation、UV、shader 参数 | ❌ | 像素对拍（`wf_pixdiff.py`）+ 后续专用参数探针/截图；本件列缺口不编造 |
| A9 收件箱窗/行/已读/Claim | ◐ 窗开后的根/标题/列表/显示区/空态文本终态，需先真实打开 | ◐ 常驻节点可 watch active/text；行集合动态 | 状态流 inbox 轻量字段；已读/Claim/奖励/行列表需后续 InboxStateProbe（本轮只做探针入口，不改功能、不声称已完成） |

## 六、离线原版 mod 改写面与证据级别边界（A 域调查摘录，针对本域）

| 面 | 离线原版实际状态 | 证据 | 本件处理 |
| --- | --- | --- | --- |
| 主菜单模式卡整屏/卡集合/尺寸/位置 | `MenuLayoutProbe` 改 `FlexibleGridLayout.sizeY` 重排，实拍 7 张卡（小冲突/经典/2v2/选秀/在线对战/练习/播放教程）item≈412×319；vanilla 序列化 item 535×414.4，出厂 0 子由 liveop 事件实例化；离线事件注入 2v2/在线对战等非 vanilla 卡 | 调查 A §1.1/A4；P0:menulayout.tsv；ORIG:01 | 模式卡整卡/数量/布局/文案不作 vanilla golden；候选选择器全标待校准；只可 L3 观察未改子件/机制或按静态 prefab G1；复刻默认 5 兜底+本地模拟运营卡为 🔶 自选 ⇒ L2 |
| 模式卡 Timer 行 | `EventDateProbe` 把倒计时文本改写成「结束于：2027年2月28日」绝对日期；离线运行日期非 vanilla | P0:event_date.tsv；调查 A4.4/A11.6 | timer.* 键默认 unresolved（复刻无数据不建行）；将来实机激活后也只作复刻 L2/静态公式；原版离线 Timer 文本不可作 L4 正据 |
| 顶栏玩家名/头像/等级/资源 | `ProfileFixProbe` 每秒补写名字/头像/等级（P0 FILLED count=1180 name=deviceb level=1）；`CurrencyFixProbe` 大量改币种绘制；离线实拍 5 资源含 energy | P0:profilefix.tsv/currencyfix.tsv/ORIG:01 | 顶栏数值/外观只 L3；资源明细键 oracle 未映射（无 ordinal + mod 注入 energy）→ 先只复刻 L2；样式静态可对照原版 prefab G1 |
| 聊天入口/ChatPreview | `ChatBanProbe` 默认禁聊：封 OpenChat/OpenPanel、隐藏分享、`IsBannedFromChat→true`；`NavSocialProbe` 游客隐藏社交钮 | P0:chatban.tsv/navsocial.tsv | ChatPreview 原版离线只有「节点 active 但不可见」空态可 L3；Show 展开/消息文案无 vanilla 运行样本 → 复刻 L2 + 静态 |
| 邮件/收件箱/未读红点 | 离线信封打开自建 5 封收件箱；`InboxProbe` 先标已读再计数（run1 unread2→0）；复刻 `local_welcome` 自拟种子 | P0:inbox*.tsv；调查 A3.3/A3.4/A9 | a8.badge.topbar.inbox 运行计数/淡出规则只 L3（且非 vanilla）；a9.inbox.window.* 内容只复刻 L2；InboxBadge 淡入 3/s 常量可静态对照 |
| 活动/奖励类红点与活动角标 | 离线活动页通知数据受 mod 影响；`EventBadgeController` 本机 13 份 SO 无 Components[25] → 恒 0 角标；EventBadge prefab 本机拿不到 | 调查 A8.3；EventBadgeController.cs 文件头 | a8.badge.nav.rewards/social/shop 等运行计数只 L3；复刻 EventBadge 无视觉节点 → 不注册假键，状态流只报逻辑状态 |
| A8.1/A8.2 两类 Toast | 原版 `UIMessageController` 主菜单实例存档 inactive、运行时激活；离线 run1 无横幅/飘窗触发记录；`ToastNotificationController` 数据/触发需任务/经验/等级事件 | MessageToast.cs 文件头；调查 A8.1/A8.2 | 复刻侧可 L2 单条生命周期；原版首轮先校准触发与选择器，原版新采读数前不写 L3/L4 结论 |
| 账户/登录/模式/设置/资料 | 账户页/支持页/版本号/教程被 `ServerLinkProbe/LanSettingsProbe/GameVersionProbe/Stubs/TipSkip` 改；不在本域键范围 | 调查 A §1.1 | 仅交界说明（顶栏齿轮/头像入口只登记按钮外观/active，不替其它域判窗内容） |

## 七、缺口与未实现边界（如实）

1. **全部未实跑**：无 Player/原版真实 trace；全部场景 `calibrated:false`，oracle 候选 path/name 未经运行树核对（部分来自 D1 静态取证/agent_nav_social 实证，其余是候选）。dry-run 只证明 schema 可解析。
2. **条件键默认 unresolved 属预期**（不进默认 enter targets）：四张计时卡的 `*.timer.description/.icon/.text`（仅 liveop 归属事件带未来 EndUtc 才建）；`d1.mode.event.{root,title,progression}`（本地目录无在期活动）；`d1.topbar.resources.{gacha_tickets,raid_medals,energy}.{qty,icon}`；未选中/淡出外的 `d1.nav.<id>.overlay`；`d1.nav.event.button`/`a8.badge.nav.event*`（自建恒隐）；`d1.topbar.profile.avatar`（头像图全缺时不建）；`d1.mode.ops.reward_event.*`（本地模拟表缺失/无效/被毁卡时不建）；`a8.toast.message.*`（首次 Show/Ensure 前整池懒建不存在；各槽 `.text` Label 还须该槽位首次被 Show 才创建）；`a9.inbox.window.*`（窗未开）；`d1.topbar.challenge.button` 节点总有但 active 取决于待处理挑战。
3. **EventBadge 无视觉键**：复刻只逻辑壳无绑节点；原版 prefab 本机不可得 → 无 snapshot 键，不编造。状态流只读逻辑状态。
4. **事件驱动的 Offer/特惠/轮播/Claim/Reward Event Faction Bonus/Raid or Army Release 进度子树**：默认数据路径不会实例化；本件只给 `d1.mode.event.{root,title,progression}` 三个条件键，未逐键注册 `Offer Drawer`、ProgressBar 子件、Claim 按钮等（本地无在期 liveop 数据可校；列后续缺口）。
5. **模式卡未单独注册的通用子件**：`TextDarkening`、`Foreground Image`（复刻未建该层；原版部分变体有）、`Hit`、`Day`；`State` 下 `Victory Counter Icon/Image` 等可由状态流 `modeCards.cards[].children[]` 看名字/active；不额外造键。Timer 行在复刻无 `Timer With Time Description` 容器节点 → 没有 `timer.row` 键（原版有容器；结构差记录）。
6. **通用读数读不到的视觉量**：导航 Background 的四角顶点色渐变、Panel Shadow 的 −90° 旋转、模式卡 parallax 的 UV 窗/原版 shader `_Parallax/_ScreenPosition`、`UI Clock` 材质 `_Pulse/_MinMaxScale/_Rotation_Speed_Seconds`、九宫各子块、裁剪/遮罩/Overdraw 视觉结果 → 不入 generic 键判据；需 `wf_pixdiff.py` 截图对拍或后续专用参数探针。`fontPx` 只有 replica watch 支持；oracle 侧用 `fontSize`/snapshot font 字段，双边 watch 不用 fontPx。
7. **原版候选选择器覆盖缺口**：
   - `d1.topbar.resources.<币种>.{qty,icon}` 8 个默认资源键只在 replica targets：oracle 资源格是运行时克隆实例，当前 oracle 选择器无 ordinal，按币种对齐需先校准实例序号/加探针；
   - `d1.mode.tutorial.{root,art,title,border}` oracle 未映射（离线教程卡名不确定）；其余模式卡候选为猜测 prefab 根名待校准；
   - `d1.mode.ops.reward_event.*` 为复刻本地模拟运营卡，无原版运行对应；
   - `a8.toast.notification.templates` 复刻自建容器，原版无场景节点；
   - `a8.toast.message.banner` 复刻嵌套实现细节；`a8.toast.message.item1..4` 及 `.text` oracle 无 ordinal 候选（仅 item0 候选）；
   - `a8.badge.nav.event*` 自建第六颗无原版对应。
8. **状态探针只有复刻侧**，没有 oracle 等价 state 文件；不消费/不修改通用 diff；未写专用 diff 工具或回放/解析校验器；真实 Player 是否按预期编译/挂载/输出/开销未验证（需首轮实机）。
9. **A9 只做入口/窗级轻量键**：未做邮件行逐项、已读/未读状态、Claim 奖励、公告/新闻/欢迎/运营弹窗（A9.4/6/7 未实现或离线无事件）。
10. **范围外**：设置/账户/资料（D3/D4）、商店、收藏/卡组、社交好友/联盟/聊天正文、战斗 HUD、音频/性能/画质、Android/联机，均由其它域探针负责；本件不涉及。

## 八、场景模板清单（全部 `calibrated:false`，本轮仅 dry-run）

| 文件（`Unity/工具/wf_runtime/scenarios/mainmenu/`） | id / domain | targets 统计 | watch props | 步骤要点 / 用途 | 原版侧边界 |
| --- | --- | --- | --- | --- | --- |
| `mainmenu.enter.json` | `mainmenu.enter` / D1 | replica 93 键；oracle 75 候选 | 无（snapshot + 2 次 shot） | wait_window→冷静 300ms→marker→snapshot `mainmenu_enter`→shot→250ms→snapshot `mainmenu_enter_settled`；覆盖菜单根/背景、导航面板+五颗四件+home overlay、顶栏全部、默认 4 资源数值与图标、ChatPreview 5 键、五卡 root/art/title/border、Draft State/Victories、Ranked Rating/Seals/GlobalRating、运营卡 6 键 | 仅未改子件可 L3/L4；模式卡/计时/顶栏数值为 ⚠mod；资源明细/运营卡/教程 oracle 未映射会在 diff 显示预期缺口 |
| `mainmenu.nav_hover_unselected.json` | `mainmenu.nav_hover_unselected` / D1 | snapshot oracle 5 / replica 5；两次 watch 各 1 target | `tintR,tintG,tintB,tintA,alpha,scaleX,scaleY` | 先 move 背景 [800,875]→marker→snapshot pre→shot→watch `nav_shop_hover_enter`(max_ms1500)→move Shop [69,435]→900ms→watch_end→group_done→snapshot hovered→shot→watch `nav_shop_hover_leave`(max_ms1200)→move 背景→600ms→watch_end→snapshot after_leave→shot。测未选中 hover 浅蓝淡入/回落 | 左栏未改可 L3/L4；曲线机制 uGUI vs 复刻 Lerp 首轮定阈值 |
| `mainmenu.nav_hover_selected.json` | `mainmenu.nav_hover_selected` / D1 | snapshot oracle 2 / replica 2；watch 2 targets 同 | `alpha,tintR,tintG,tintB,tintA,scaleX,scaleY` | move 背景→marker→snapshot pre→shot→watch `nav_home_hover_selected`(1500)→move Home [69,179]→900ms→watch_end→snapshot hovered→shot→move 背景。预期全程不变（负例） | 左栏未改可 L3/L4；overlay 复刻只存在当前选中颗，若初始选中≠Home 则 unresolved |
| `mainmenu.modecard_hover.json` | `mainmenu.modecard_hover` / D1 | snapshot oracle 4 / replica 4；watch 1 target 各 | `tintR,tintG,tintB,tintA,alpha,scaleX,scaleY` | move 背景→marker→snapshot pre→shot→watch `modecard_skirmish_hover`(1500)→move Skirmish 卡中心 [394,506]→900ms→watch_end→snapshot hovered→shot→move 背景。预期仅 tint→0.9608、无缩放/位移 | 离线模式卡被 mod 重排/注入；只 L3 观察或按未改子件；oracle 候选路径待校准；parallax 不在 generic |
| `notifications.badge_toast.json` | `notifications.badge_toast` / A8 | snapshot oracle 16 / replica 17（7 徽记 quad+text=14，ToastNotificationController root/holder；replica 多 templates） | badge_change：`alpha,tintA`（5 个徽记 quad：collection/shop/rewards/social/inbox） | move 背景→marker→snapshot baseline→shot→watch `badge_change`(3500)→click_xy 占位 [0,0] 触发计数变化→2200ms→watch_end→snapshot after_action→shot。若计数前后不变则 inconclusive | 离线 Inbox 未读规则被 mod；奖励/活动红点数据被 mod；只 L3；淡入常量 3/s 静态可对 |
| `notifications.message_toast.watch.json` | `notifications.message_toast` / A8 | snapshot oracle 2（root/item0 候选）/ replica 8（root、banner、item0..4 roots、item0.text——预热后已存在；item1..4.text 按槽位首次 Show 懒建，不入预热快照）；watch oracle 1（item0 候选）/ replica 5（item0..4 roots） | `scaleX,scaleY,activeSelf`（root 池位；文本 alpha/colorA 走状态流或另起组） | move 背景→marker→click T1 预热→2750ms→marker/snapshot `message_toast_pool_ready`→shot→watch `message_toast_lifecycle`(4000)→click T2 再触发→2800ms→watch_end→snapshot after→shot | 复刻 L2 优先；原版 UIMessageController 根存档 inactive、离线未触发过、条目 ordinal/TMP 子节点名待校准；oracle item1..4/text 缺口 |

所有 `xy` 仅候选（复刻源码设计坐标 ×0.8333 推 1600×900 客户区）；两处 `click_xy [0,0]`（badge_change、message_toast 预热/第二次）及 notify watch 的触发动作是显式占位，必须由后续校准替换为真实 UI 入口，探针绝不代调游戏 API。

## 九、后续校准与验证步骤（等本域复刻完成再执行）

1. **先收口功能与构建**：确认主菜单/导航/顶栏/通知产品功能全部复刻完；其他并行探针文件编译通过；把新两 `.cs` 纳入 PlayerBuild（Unity 首次导入会生成 `.meta`，由主代理走正常构建流程；本代理未跑 Unity）。重跑 `typecheck.sh` 确认两侧 0 error。
2. **复刻侧语义键自证（新 run，L2 前置）**：起复刻 Player `-wfscene Shell`（真实 1600×900），设 `WF_RUNTIME_DIR=<新run目录>`、`WF_RUNTIME_SCENARIO=mainmenu.enter`。先用探针控制文件发 `snapshot` 指定全量语义键（或 `targets` 省略取注册表全部）→ 核对：默认应有键全部解析、`unresolved` 恰为条件键列表；检查各节点 `path` 与第 2.1 节/逐键表一致；确认 `domain_state_mainmenu.jsonl` 首行 meta、默认 state 行各 section 非 `_error`。若产品节点名/层级漂移导致键 unresolved，按源码更新 resolver 与本表；不拿替身硬填。
3. **原版侧候选选择器校准（仅只读；用现有 oracle 运行环境）**：用 `ShellRuntimeOracleProbe` 新诊断 DLL（本轮未编译）或 AgentBridge 运行树+D1 静态证据，逐条核对 oracle 候选：`Text (TMP)` 实际名、模式卡真实实例名/层/数量、Avatar Image Container 子名、Player Level 子名、ChatPreview 子名、MessageToast 池条目名与层级、ToastNotificationController 路径。同步在模板 `_cand` 字段注明已校准；**任何被 mod 改写的面只标 L3 或从 L4 判据剔除**（见 §六）。资源按币种需校准实例序号或扩展 oracle 选择器；MessageToast 每池位 ordinal 同理。
4. **坐标校准**：以真实 1600×900 客户区截图 + oracle/replica 探针 rect（NAV 五颗图标中心、Skirmish 卡面安全点、背景 neutral 等）替换模板所有候选 `xy`；确认 neutral 确实不在任何可悬停控件上（避免误触 hover）。校准完成后才把 `calibrated` 改 true 或删除；坐标是易变项，产品布局再改要重校。
5. **阈值/噪声定标**：至少跑 2–3 次原版新采（不同时段）看 hover/fade 曲线噪声、帧率影响；按 `wf_runtime_diff.py` 默认容差（alpha ±0.002、颜色 ±1/255、font ±0.05px、watch crossing 16.7ms）起步，根据实测噪声在专用 `--spec` 留痕调整；⛔ 不先放宽阈值掩盖未知差异。原版 uGUI ColorTint 补间 vs 复刻每帧 Lerp 的曲线形状差若真实存在 → 记差异，不擅自改产品（本轮只探针）。
6. **通知/Toast 触发夹具**：为 badge_change 选真实可重复入口（打开未读收件箱 / 领奖 / 获得新卡等），保证前态能读出目标徽记 count>0 或能发生 0↔1；为 message_toast 选可重复触发横幅的入口（例如牌组分享/校验失败）并预热建池；若业务入口一次性或需要隔离档，先备份/隔离存档并真实 UI 操作，记环境标签与状态 hash 到报告；不直接调游戏 API 造状态。若当前夹具无法让某徽记变化/某 Toast 触发 → 该段记 inconclusive/未验，不写 PASS。
7. **正式新采与对拍**：先原版新 golden（新 run 目录、诊断 DLL md5/清理核对），再复刻新 run；`wf_runtime_diff.py compare` 做状态/watch 对拍、`wf_pixdiff.py diff` 做关键稳定帧像素对拍；同时人工/脚本校验 `domain_state_mainmenu.jsonl`（seq/schema/时钟/曲线）并与各自 `runtime_trace.jsonl` 用 t_ms/app_time_s/frame 对齐；输出报告写清 L2/L3/L4、缺失/未决计数、被 mod 改面的 L3 边界、原始 run 路径/哈希与容差。
8. **缺口收口次序建议**：先 `mainmenu.enter`（稳定态基线，验证全部默认键）→ `nav_hover_unselected` + `nav_hover_selected`（短、可逆、只读，适合作本域首个通用 watch 竖切）→ `modecard_hover` → `notifications.message_toast.watch`（复刻 L2 夹具）→ `notifications.badge_toast`（依赖业务计数变化夹具）→ 条件键（Timer/事件容器/资源显能/gacha/energy/Inbox 窗）在对应数据夹具或功能完成后另起隔离场景。原版对应状态流/ordinal 选择器作为后续工具债另立任务。

—— 完 ——
