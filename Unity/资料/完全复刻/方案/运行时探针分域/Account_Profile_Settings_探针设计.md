# 运行时探针分域 · 账号界面组（D3 设置 · A6 账户/登录 · D4 个人资料）设计说明

> 会话446 · 账号界面组施工子代理 · 2026-12-26。范围：只设计/制作探针、语义键、未校准场景模板与只读状态探针；**本轮不运行验证**（未启动 Unity / Player / 游戏 / 假服务端 / 原版 mod；未动 git、产品源码、共享底座、其他代理目录、账本报告）。以下凡写「已登记键」均指代码里注册到 `RuntimeProbeRegistry` 的语义 key，「已校准/已通过」一律没有。

## 一、交付清单与状态

| 产物 | 路径 | 状态 |
| --- | --- | --- |
| 复刻侧语义键表 | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/AccountProfileProbeMap.cs` | 新增；运行时程序集 typecheck 0 error（见 §十） |
| 复刻侧只读领域状态探针（可选） | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/AccountSettingsStateProbe.cs` | 新增；typecheck 0 error；**未实跑**，输出 `domain_state_account.jsonl`（仅 `WF_RUNTIME_DIR` 非空时启用） |
| 场景模板 ×8 | `Unity/工具/wf_runtime/scenarios/account/account.*.json` | 新增；全部 `calibrated:false`；JSON 可解析且 `wf_runtime_run.py --dry-run` 均 rc0；**未实跑** |
| 本设计说明 | `Unity/资料/完全复刻/方案/运行时探针分域/Account_Profile_Settings_探针设计.md` | 新增 |

**未改动**：`Core/ShellRuntimeProbe.cs`、`wf_runtime_run.py`、`wf_runtime_diff.py`、`wf_pixdiff.py`、产品 `Shell/*.cs` / `Battle/WfSlider.cs`、其他代理的 `RuntimeProbes/*`、`scenarios/d3`、`scenarios/d4`、账本/报告/既有模板。

**覆盖数字**：`AccountProfileProbeMap` 实际登记 **1016 个去重语义键**（下表和复算一致）；场景 **8** 份；专用状态探针 **1** 份（只读，未运行）。按大类：D3 设置外壳/五页 `201`（含 Support 27）· A6 账户页+登录窗 `105` · D4 资料窗外壳/页签/页根 `44` · Profile 主页（身份头+排名两卡+传奇占位卡+三块精通）`93` · 头像页 `108` · 头衔页 `120` · 成就页 `136` · 战斗记录页 `186` · 改名浮层 `23`。

## 二、实现口径（为什么这样登记）

1. **启动门控**：`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] AutoRegister()` 里先看 `ShellRuntimeProbe.Enabled`（即 `WF_RUNTIME_DIR` 非空）；未启用直接返回，不登记任何 lambda、不建对象、不写文件。`RegisterAll()` 幂等（`_registered` + 锁），重复调用返回累计键数。注意：`RuntimeProbeRegistry.Clear()` 后需自行再调 `RegisterAll()`（此时 `_registered` 仍 true，若需要清后重注册可重进进程或另议，不在本轮改底座）。
2. **延迟解析、绝不缓存 Transform**：`SettingsWindow.Open()` 每次 `Build()` 清子重建；`PlayerProfileWindow.Open()` 每次 `Build/BuildPages/Setup` 重建；头像/头衔滚动会 `RebuildRows`；成就切分类 `RebuildCells`；战斗记录滚动 `RebuildRows`；行/格/下拉 `Dropdown List` 都是运行时新建。每个 resolver 每次调用重新取 `SettingsWindow.Instance` / `PlayerProfileWindow.LastOpened`（Unity 假 null 安全），都为 null 时再在场景根（含 inactive）按窗口名找。找不到 → 返回 null → `ShellRuntimeProbe` 记 `unresolved`，不造替身。
3. **Node 与 Vis 两类目标**：`AddNode/AddNodeGo` 返回 Transform（快照看 `activeSelf/activeInHierarchy/RectTransform`）；`AddVis/AddVisGo` 在该 GO 自身或后代取第一颗 `Label → ImageQuad → TMP_Text → Image → RawImage → Graphic → Renderer`（快照看文本/字体/材质/tint/grey/renderQueue/字效）。只调用 `Transform.Find`、`GetComponent*`、产品静态句柄；不调 setter、不调用会实例化材质的属性、不 ForceMeshUpdate。异常被 resolver 捕获 → null。
4. **键名稳定、路径照产品**：键名是语义层（`d3.tab.<general|media|account|graphics|support>`、`d4.rank.current.*`…），路径是复刻源码里的真实节点名。产品里的拼写/空格原样保留：`Tab  Area`（两空格）、`Warlord  Mastery Container`（两空格）、`Login Button `（尾随空格）、`Backgroun filler`、`ErrorMensajeContainer`、`Legendarey Counter`、`Toggle borde`、`BordeHit`。改名会同时改路径与探针，所以键表在这几处特意注释。
5. **快照只含直接组件**：`ShellRuntimeProbe.CaptureNode` 只读节点自身组件；Nine 切片根/纯容器节点的视觉在子件里，因此「视觉键」用 `Vis` 归一到真正有 Label/ImageQuad 的 GO，而「根/命中/显隐键」用 `Node`。同一语义键不会返回多颗（行/格用 0-based 语义键区分）。
6. **动态同名子节点**：战斗记录每行都叫 `Match Log`、成就每格都叫 `Achievement Container`；`NthChild(parent, expectedName, ordinal)` 按同名出现序取第 ordinal 个。名字/数量变化 → null（unresolved），不静默错位。
7. **watch 兼容面**：`ShellRuntimeProbe` 的 watch 在 `watch_begin` 时解析并持有目标 GO，期间不重解析；本映射对已存在节点直接可用。两端 props 白名单不同：复刻有 `tintA/tintR/tintG/tintB/alpha/scaleX/scaleY/activeSelf/activeInHierarchy/grey/fill/fontPx/color*/x/y/size*`；原版 `ShellRuntimeOracleProbe` 有 `x/y/localX/localY/alpha/tint/tintR/tintG/tintB/scaleX/scaleY/active/tintA...`。场景只用交集/场景级 `props_by_side`。

## 三、D3 设置语义键表（`d3.*`，共 201 键）

根句柄：`SettingsWindow.Instance.transform`，节点名 `Main Menu Settings Window`（根 scale 0.9；探针输出的是运行期世界/屏幕几何，不乘回设计值）。

### 3.1 外壳 / 页签 / 页根（45 键）

| 语义键 | 复刻真实路径（相对根） | 目标类型/看什么 |
| --- | --- | --- |
| `d3.window.root` / `.shade` / `.area` / `.mask` / `.fill` | 根自身 / `Menu Dark Background` / `Menu Area` / `Menu Area/Mask` / `Menu Area/Background fill` | 根显隐；压暗 ImageQuad 色 α≈0.7725；Menu Area；Mask；Tiled 填充 |
| `d3.window.close` / `.close.icon` / `.close.hit` | `Menu Area/Generic Close Button` / `…/Icon` / `…/Hit` | 圆底、关闭图标、命中区（−20 外扩） |
| `d3.window.tabs.mask` / `.tabs.bar` | `Menu Area/Mask Tabs buttons` / `…/Tab Buttons` | 页签列遮罩/栏 |
| `d3.tab.<g>.root` `.bg` `.icon` `.title` `.hit`（`g`=general/media/account/graphics/support） | `…/Tab Buttons/<General∣Audio∣Account∣Graphics∣Support>`；子件 `button_bg` / `Icon` / `Tab Toggle Title` / `Hit` | `bg` 选中换贴图（off `40K_settings_button` ↔ on `_hover`）与绿 tint；`icon` α≈0.862745 白；`title` Label 色 #C4CFAD；root 显隐/矩形；hit 命中区 |
| `d3.content.<p>.root` `.title`（`p`=general/media/account/graphics/support） | `Menu Area/<General Tab∣Media Tab∣Account Tab∣Graphics Tab∣Support Tab>`；子件 `Tab Title` | 五页根显隐；页标题 Label 白 fs55 左对齐（Tab Title 在每页根下，名字重复靠父路径区分） |

**注意原版/复刻页签节点名不同**：原版 prefab 第二个键是 `Media`，复刻产品节点名是 `Audio`（标签/词条仍 Media）；语义键统一 `d3.tab.media.*`、`d3.content.media.*`。原版候选选择器用 `Media`/`Media Tab`。

### 3.2 General 页（39 键）

| 语义键 | 复刻真实路径（`Menu Area/General Tab/…`） | 看什么 |
| --- | --- | --- |
| `d3.general.version` | `VersionText` | 版本文本/Label 字体色 |
| `d3.general.lang.root` / `.field` | `Language Selector` / `…/LanguagesDropdown` | 整行根 / 字段根 |
| `d3.general.lang.bg` / `.caption` / `.arrow` | `LanguagesDropdown/bg` / `…/Label` / `…/Arrow` | 底图绿 tint、当前语言 caption（auto 18..40 等）、箭头深绿 |
| `d3.general.lang.template` | `LanguagesDropdown/Template` | 出厂 inactive 原型（常显 false） |
| `d3.general.lang.list` / `.list.bg` / `.list.viewport` / `.list.content` | `LanguagesDropdown/Dropdown List`（首开克隆）及 `/bg`、`/Viewport`、`/Viewport/Content` | 只有点开过语言下拉才存在；闭合基线请求会 unresolved |
| `d3.general.lang.label` / `.hit` | `Language Selector/SelectLanguageText` / `…/LanguageHit` | 右侧说明 Label；整行命中区 |
| `d3.general.{bots,notifications,touch}.root` `.toggle` `.check` `.label` `.hit_box` `.hit_label` | `<Disable Bots∣Disable Notifications∣Touch Input>` 及 `/Toggle`、`/CheckMark`、`/Label`、`/HitBox`、`/HitLabel` | 方框底 ImageQuad、勾（仅 on 时 active）、标签 Label、两个命中点。`notifications` 复刻 PC 恒 inactive（键保留用于证明没画） |
| `d3.general.{redeem,exit}.root` `.bg` `.label` `.hit` | `Redeem Code` / `Close Game Button` 及 `/bg`、`/Button Text`、`/Hit` | 兑换码钮、退出游戏钮；点后弹窗/确认框未接入键表（见 §八） |

### 3.3 Media（原版 Media Tab）页（36 键）

| 语义键 | 复刻真实路径（`Menu Area/Media Tab/…`） | 看什么 |
| --- | --- | --- |
| `d3.media.{music,fx,voice}.root` / `.label` | `Audio Settings/<Music Container∣FX Container∣Voiceovers Container>`；子件 `Label` | 行根 / 行标签（官方词条本地化文本/字体） |
| `d3.media.<same>.slider` | `…/<container>/slider_vol0`（music）· `slider_vol1`（fx）· `slider_vol2`（voice） | WfSlider 根（自绘，非 uGUI Slider）；矩形变化看拖动结果 |
| `d3.media.<same>.bg` / `.fill` / `.handle` | `slider_volN/slider_bg` / `slider_fill` / `slider_handle` | 轨道/填条/手柄 ImageQuad：贴图、tint、grey、rect、renderQueue。`slider_fill` 下另有九宫格三片（`slider_fill_01/_11/_21`）未逐片登记 |
| `d3.media.<same>.hit` / `.handle_hit` | `…/<container>/Hit` / `…/Handle Hit` | 命中矩形（轨道/手柄−25 外扩） |
| `d3.media.window_mode.root` / `.rowlabel` | `Visual Settings/WindowMode Selector`；子件 `Label` | 行根与说明文字（复刻 PC 平台可见） |
| `d3.media.window_mode.field` / `.bg` / `.caption` / `.arrow` / `.template` / `.hit` | `Visual Settings/WindowMode Selector/Dropdown`；子件 `bg`、`Label`、`Arrow`、`Template`；命中在行上 `WindowMode Selector/Hit` | 窗口模式下拉四件；caption 白；Template 恒关 |
| `d3.media.window_mode.list` / `.list.bg` / `.list.viewport` / `.list.content` | `…/Dropdown/Dropdown List`（首开克隆）及子件 | 首开前不存在 |

### 3.4 Graphics 页（54 键）

| 语义键 | 复刻真实路径（`Menu Area/Graphics Tab/…`） | 看什么 |
| --- | --- | --- |
| `d3.graphics.quality.root` / `.bg` / `.arrow` / `.caption` / `.rowlabel` / `.hit` | `Quality Selector/Quality DropDown`（root 与 bg 同节点，ImageQuad 自带底图+绿 tint）；`…/Arrow`；行子件 `Quality Value`（caption）、`Quality selector text`；行 `QualityHit` | 画质下拉根/底图、箭头、当前档名、说明 Label、命中矩形 |
| `d3.graphics.quality.template` / `.list` / `.list.bg` / `.list.viewport` / `.list.content` | `Quality DropDown/Template`；`Quality DropDown/Dropdown List`（首开克隆）及 `/bg`、`/Viewport`、`/Viewport/Content` | Template 恒关；列表首开前 unresolved；每个选项 Item 文案/选中勾未逐项登记（§九） |
| `d3.graphics.text_in_hand.root` / `.field` / `.bg` / `.arrow` / `.caption` / `.rowlabel` / `.template` / `.hit` | `Text In Hand Selector`；`Text in Hand DropDown` 及 `/bg`、`/Arrow`、`/Label`；行 `Quality selector text`（产品沿用名）；`TextInHandHit` | 手牌文本下拉根、字段、底图、箭头、caption、说明、原型、命中区 |
| `d3.graphics.text_in_hand.list` | `Text in Hand DropDown/Dropdown List`（首开克隆） | 未开 unresolved |
| `d3.graphics.scroll.root` / `.viewport` / `.content` | `Scroll View` / `…/Viewport` / `…/Viewport/Content` | 滚动区（实际内容高≤427.6 设计px，无持久滚动范围） |
| `d3.graphics.{small_screen,auto_zoom,super_sampling,vsync}.root` `.toggle` `.check` `.label` `.hit` | `Scroll View/Viewport/Content/<Small Screen UI∣Auto Zoom∣Use super sampling∣VSync>`；子件 `Toggle`、`CheckMark`、`Label`、`Hit` | RebuildGfxRows 整批重建；勾 active 反映 on/off；toggle 为绿 tint；hit 命中区。PC 下 small_screen 行是否出现由产品 `SmallScreenRow` 决定（见 §九） |
| `d3.graphics.fps.root` / `.title` / `.slider` / `.bg` / `.fill` / `.handle` / `.tick30` / `.tick60` / `.tick_unlimited` / `.hit` / `.handle_hit` | `…/Content/FPS Limit`；`Title`、`FPS Slider`、`FPS Slider/Background`、`FPS Slider/Fill`、`FPS Slider/Handle`、`FPS Slider/30 FPS`、`FPS Slider/60 FPS`、`FPS Slider/Unlimited`、`Hit`、`Handle Hit` | 三档刻度文字/颜色；填条与手柄 rect 反映档位；手柄 ImageQuad；轨道/手柄命中区 |

### 3.5 Support 页（27 键）

`d3.support.faq_text`、`contact_text`、`email_text`、`faq_mobile`、`email_mobile`（Label）；`faq_button`/`contact_button`/`support_button` 各 `.root/.bg/.label/.hit/.icon`（root、bg、Button Text、Hit、External Link Icon）；`d3.support.bottom_links` 节点；`terms.root/.text/.icon`、`privacy.root/.icon/.label`。

复刻按 PC 平台档：`Support Button`、`Faq Text Mobile`、`Email Text Mobile`、`Terms of Service` 恒 inactive（键仍登记，快照应显示 activeInHierarchy=false）；`Privacy Policy` 可见。原版离线此页被 `LanSettingsProbe` 替换为 LAN 工具 ⇒ **只参考原版 prefab 静态，不能对离线运行值报 L4**。

## 四、A6 账户与登录窗语义键（都在设置窗 Account Tab 下，共 105 键）

> 原版离线账户页由 `ServerLinkProbe` 整体改写（玩家名+密码+注册/切换本地账号），`BasicLoginWithEmailWindow` 被拦截不弹 ⇒ 原版离线运行值绝非 vanilla。复刻按会话441 B1 回 vanilla 本机表单：合法/空输入只落官方失败词条，不注册/不登录/不写账号态。本节探针只准备复刻 L2 量具 + 原版静态 prefab 对照目标；原版能否取到未改账户页取决于未改客户端（线上已关，本机不可得）。

### 4.1 Account Tab（`Menu Area/Account Tab/…`，74 键）

| 语义键 | 复刻真实路径 | 看什么 |
| --- | --- | --- |
| `d3.account.pid.root/.label/.icon` | `Player Id`；`Label`、`External Link Icon` | 整块出厂 inactive；Player ID 文本/外链图标 |
| `d3.account.form` | `Account Form` | 表单容器 |
| `d3.account.email.label`；`.email.input/.bg/.placeholder/.text/.hit` | `Account Form/EmailText`；`Account Form/InputEmail` 及 `bg`、`Text Area/Placeholder`、`Text Area/Text`、`Hit` | 标签、AcInput 底图/占位（复刻空串）/实时文本（聚焦带 `_` 光标）/命中 |
| `d3.account.password.label`；`.password.input/.bg/.placeholder/.text/.hit` | `Account Form/PasswordText`；`Account Form/InputPassword` 同构 | 密码标签/输入（复刻该控件是明文 Text，不是圆点掩码——如实看文本） |
| `d3.account.reset.root/.label/.hit`；`.forgot.root/.label/.hit` | `Account Form/Reset Password`、`Forgot Password`；子件 `Text`、`Hit` | 下划线链接色/字体、命中区 |
| `d3.account.error` | `Account Form/Error Message` | 红字错误（官方词条文本、颜色、显隐；空态可能为空串/不可见） |
| `d3.account.newsletter.root/.label/.hit` | `Subscribe Newsletter`；`Label`、`Hit` | 订阅行下划线文案 |
| `d3.account.social.root`；`d3.account.social.<discord∣instagram∣facebook∣twitter∣youtube>.root/.image/.text/.hit` | `Social Media Links/<Discord Button∣IG Button∣Facebook Button∣Twitter Button∣Youtube Button>`；子件 `Image`、`Button Text`（产品恒关）、`Hit` | 五社媒图标、出厂关闭的文本（仍可读文本/颜色）、命中区 |
| `d3.account.buttons/.unregistered/.registered` | `Buttons`、`Buttons/Unregistered Buttons`、`Buttons/Registered Buttons` | 分组根显隐 |
| `d3.account.btn.{register,login_disabled,twitch,delete,switch,logout}.root/.bg/.label/.hit` | `Buttons/Unregistered Buttons/Register Button`、`…/Login Button `（尾随空格）；`Buttons/Twitch Button`、`Buttons/Delete Button`；`Buttons/Registered Buttons/Switch Account Button`、`…/Logout Button`；子件 `bg`、`Button Text`、`Hit` | 六大钮底图绿 tint/文字/命中/显隐。复刻：`login_disabled` 出厂关；`twitch` 恒关；`delete` 仅 mobile 可见（PC 关）；`logout` 出厂关。**可见性按产品真实状态记录，不按原版应然猜** |

### 4.2 Login Window（`Menu Area/Account Tab/Login Window`，31 键）

| 语义键 | 复刻真实路径（相对 `Login Window/…`） | 看什么 |
| --- | --- | --- |
| `d3.login.root` | 窗根（出厂 inactive） | 整个登录层显隐 |
| `d3.login.filler/.panel/.mask/.fill` | `Backgroun filler`、`Generic Popup Background`、`Mask`、`Mask/Background fill` | 纯黑压暗/弹窗九宫底/平铺填充 |
| `d3.login.email.label`；`.email.input/.bg/.placeholder/.text/.hit` | `EmailText`；`InputEmail` 及 `bg`、`Text Area/Placeholder`、`Text Area/Text`、`Hit` | 登录邮箱 |
| `d3.login.password.label`；`.password.input/.bg/.placeholder/.text/.hit` | `PasswordText`；`InputPassword` 及同构子件 | 登录密码 |
| `d3.login.forgot.root/.label/.hit` | `Forgot Password`；`Text`、`Hit` | 忘记密码链接 |
| `d3.login.errorbox/.loading/.cog/.error` | `ErrorMensajeContainer`；`Animated Loading Image`、`…/Cog`、`Error Message` | 错误/等待容器显隐、搜索骷髅/齿轮显隐与旋转不可由静态快照得角度（rotZ 可看）、错误红字 |
| `d3.login.submit.root/.bg/.label/.hit` | `Login Button`；`bg`、`Button Text`、`Hit` | 登录主钮；空输入时应不可点/无等待态 |
| `d3.login.close` `.icon` `.hit` | `Generic Close Button Green`；`Icon`、`Hit` | 圆底关闭钮 |

## 五、D4 个人资料语义键表（`d4.*`，共 710 键）

根句柄：`PlayerProfileWindow.LastOpened.transform`，节点名 `Player Profile Window`。

### 5.1 外壳 / 页签 / 页根（44 键）

| 语义键 | 复刻真实路径（相对根） | 看什么 |
| --- | --- | --- |
| `d4.profile.window` / `.shade` / `.menu_area` / `.tabarea` / `.content` / `.tabbar` | 根自身 / `Menu Dark Background` / `Menu Area` / `Menu Area/Tab  Area` / `Menu Area/Tab  Area/Tab Content` / `Menu Area/Tab Buttons` | 窗根显隐；压暗；全屏区；页内容区；页签栏 |
| `d4.profile.close` / `.close.hit` | `Menu Area/Tab  Area/Generic Close Button Orange`；`…/Hit` | 橙色圆底关闭钮、命中区 |
| `d4.profile.tab.<t>.root/.bg/.icon/.title/.hit`（`t`=profile/avatar/title/battlelog/achievements/ranked） | `Menu Area/Tab Buttons/<Profile Button∣Avatar Button∣Title Button∣Battle Log Button∣Trophies∣Ranked>`；子件 `button_bg`、`Icon`、`Tab Toggle Title`、`Hit` | 六颗（复刻结构有 Ranked，但产品对它 `SetActive(false)`）；背景选中换图+tint α；标题 Label；`achievements` 对应原版 Trophies 页签 |
| `d4.profile.page.<t>.root` | `Menu Area/Tab  Area/Tab Content/<Profile Tab∣Avatar Tab∣Title Tab∣Battle Log Tab∣Trophies Tab∣Ranking Tab>` | 六个页根显隐（前五为 UI 页；Ranking Tab 是复刻 RankedTab 占位，本组不深入其内容） |

### 5.2 Profile 主页：身份头 / 排名两卡 / 三块精通（93 键）

**身份头（16 键）**

| 语义键 | 复刻真实路径（`…/Tab Content/Profile Tab/…`） | 看什么 |
| --- | --- | --- |
| `d4.profile.head.avatar_art/.avatar_border/.avatar_highlight/.avatar_hit/.avatar_name` | `Player Info/Avatar Item Small/Image Container/<Image∣Border∣Highlight>`；`Player Info/AvatarHit`；`Player Info/Avatar Item Small/Avatar Name`（恒关） | 大头像立绘、边框贴图、高亮、命中、名字（关） |
| `d4.profile.head.player_id` | `PlayerId/playerIdText` | 淡色 Player ID 文本 |
| `d4.profile.head.player_name/.player_title/.edit_name.icon/.edit_name.hit` | `Player Info/Info Section without Alliance/Name and Title Holder/NameHolder/Player Name`；`…/Name and Title Holder/Player Title`；`…/NameHolder/Edit Name Button/Icon`；`…/NameHolder/EditNameHit` | 无联盟档（新本地档）名字金色/头衔白/铅笔图标/命中 |
| `d4.profile.head_with_alliance.player_name/.player_title/.edit_name.icon/.alliance_name/.alliance_rating` | `Player Info/Info Section with Alliance/Name and Title Holder/…`；`Alliance Info/Alliance Name`；`Alliance Info/Alliance Rating Display/Individual rating value` | 有联盟档对应节点（与无联盟档两棵都在树里，产品按实际状态显隐；哪棵可见本身是证据） |
| `d4.profile.head.level` | `Player Info/Player Level/Player Level Text` | 玩家等级圆牌文字（用户口径等级恒 1，仍以运行值为准） |

**排名两卡（Ranking 子树，58 键）**

| 语义键 | 复刻真实路径（`Profile Tab/Ranking/…`） | 看什么 |
| --- | --- | --- |
| `d4.rank.root` | `Ranking` | 两卡+传奇占位卡容器 |
| `d4.rank.{current,highest}.card/.bg/.content/.title/.title_bg/.division_text/.division_image/.division_image.rank_image/.leaderboard_button/.timer` | `<Current Rank∣Highest Rank>`；`Generic Window Red Background Small`；`Content`；`Content/Title`（Label 当前/最高排名标题）；`Content/RankTitleBG`；`Content/DivisionText`；`Content/DivisionImage`（Vis 取其中绘制的 `Image`）；`…/DivisionImage/RankImage`（出厂关）；`LeaderboardButton`（出厂关）；`Content/Timer`（出厂关） | 卡底材质/九宫、内容 VLG 运行期 rect、标题/段位名 Label 字体字色、段位大图贴图/材质/矩形。`division_image` 路径命中容器节点 `DivisionImage`，`PickVisual` 取其后代第一颗视觉 → 实际绘制 `Image` 几何/材质在快照节点 |
| `d4.rank.current.footer/.main_rating/.global_rating/.global_rating.value` | `Current Rank/Content/footer`；`…/footer/MainRating`；`…/MainRating/Global Rating`；`…/Global Rating/Individual rating value` | 传奇支 MainRating/Global Rating 可见并显示点数/占位；非传奇 Global 关 |
| `d4.rank.current.highest_faction_rating` | `Current Rank/Content/footer/Highest Faction Rating/Rating Text/Individual rating value`（父 `Highest Faction Rating` 出厂关） | 最高阵营分（出厂关；若父节点隐藏，子 Label 存在但 activeInHierarchy=false） |
| `d4.rank.current.seals.root/.steps/.step0…step3/.stepN.empty` | `Current Rank/Content/footer/MainRating/Mission Milestones Progress`；`…/steps`；`…/steps/RankedSealStep`（i=0）、`RankedSealStep (2)`、`(3)`、`(4)`；子件 `Empty` | 仅非传奇档 Current 画封印；颗数 4 是复刻自定演示颗数（`MainMenuRuntime.RankedSealFallbackCount=4`，全部未点亮占位）⇒ 只记录不冒称原版真值 |
| `d4.rank.highest.main_rating` | `Highest Rank/Content/footer/MainRating` | 最高卡评分区 |
| `d4.rank.highest.legendary_title/.legendary_counter/.legendary_counter.icon/.legendary_counter.value` | `Highest Rank/Content/legendary title`；`…/Content/Legendarey Counter`；`…/Rating Text/Main Icon`；`…/Rating Text/Individual rating value` | **仅传奇档**由 `BuildLegendaryPointsRow` 建；非传奇档以上四键必然 unresolved（预期，不代表探针漏） |
| `d4.rank.legendary_display.root/.bg/.division_image/.legendary_title/.counter.value/.trophy_{gold,silver,bronze}.{root,num,text,icon}` | `Legendary Display Profile`；`Generic Window Red Background Small`；`Content/DivisionImage`；`Content/legendary title`；`Content/Legendary Counter/Rating Text/Individual rating value`；`Content/Player Profile Ranked Trophies <Gold∣Silver∣Bronze>` 及子件 `Victories number`、`Victories text`、`Icon` | 传奇专用另一张卡：复刻结构照 prefab 全建但本地无段位数据，整卡出厂关（activeSelf=false），与 Highest Rank 互斥；三行奖杯为占位 |

**Events：战将精通 / 最高锻造厂等级 / 当前战役（19 键）**

`d4.profile.events.root`（`Profile Tab/Events`）。每块同构 6 键：`d4.profile.events.<warlord|forge|campaign>.root/.base/.title/.badge/.army_name/.level`。
- warlord 节点 `Events/Warlord  Mastery Container`（两个空格；产品用 `ev.Find("Warlord  Mastery Container")` 找）；forge `Events/Forge Profile Container`；campaign `Events/Campaign Profile Container`。
- 子件：`Player Profile Container Base`（底图）、`Title`（标题 Label）、`Badge`（Vis 后代取运行时挂的阵营徽/立绘 ImageQuad）、`ArmyName`（Label，战将名/空态）、`Level`（Label，`等级` 等格式）。战将精通的数据依赖存档 `VictoryCounters`；空表复刻走自定克制降级（不伪造 UM47）。三块在空数据时文本可能为占位/空（非错误）。

### 5.3 头像页 Avatar（`…/Tab Content/Avatar Tab/…`，108 键）

| 语义键 | 复刻真实路径 | 看什么 |
| --- | --- | --- |
| `d4.avatar.panel/.panel.background/.scroll.root/.scroll.title/.grid` | `Item Display Panel`；`…/Background`；`…/Scroll Rect`；`…/Select Item`；`…/Scroll Rect/Item Drawer` | 右侧列表面板、标题、滚动根/网格 |
| `d4.avatar.cell[i].root`（i=0..14） | `Item Display Panel/Scroll Rect/Item Drawer/Avatar Item Small_<i>` | 第 i 个视图格根（产品按当前排序/解锁生成，序号为视图序不是规范下标） |
| `d4.avatar.cell[i].image/.border/.highlight/.name/.hit` | 同格 `/Image Container/<Image∣Border∣Highlight>`、`/Avatar Name`（恒关）、`/Hit` | **锁态灰化**：`Image`/`Border`/`Highlight` 的 ImageQuad `grey`/`_GreyScale`/material.shader（被 `ImageQuadMaterialModifier.SetGreyScale(true)` 成 Everguild/UI/Greyscale）；`.name` Label 不灰但恒关；`.hit` 命中区。`highlight` 仅选中格 active |
| `d4.avatar.preview.panel/.item/.highlight/.image/.border/.name` | `Selected Item Panel`；`…/Avatar Menu Item`；`…/Image Container/<Highlight∣Image∣Border>`；`…/Avatar Name` | 左侧大预览（随点选换；锁态时三个 ImageQuad 同样 SetGreyScale，名字不灰） |
| `d4.avatar.select.root/.image/.label/.hit` | `Selected Item Panel/Select Avatar Button`；`/Image`；`/Button Text`；`Selected Item Panel/SelectHit` | 主按钮「选择/正在使用/不可用」三态文案、底图 tint、命中区 |
| `d4.avatar.toggle_border.root/.label/.hit` | `Selected Item Panel/Toggle borde`；`…/Button Text`；`Selected Item Panel/BordeHit` | 「切换边框」按钮（产品节点拼写 borde 保留）；点开 Border Drawer 未登记（见 §八/九） |

### 5.4 头衔页 Title（`…/Tab Content/Title Tab/…`，120 键）

| 语义键 | 复刻真实路径 | 看什么 |
| --- | --- | --- |
| `d4.title.panel/.panel.background/.scroll.root/.scroll.title/.grid` | `Item Display Panel`；`…/Background`；`…/Scroll Rect`；`…/Select Item`；`…/Scroll Rect/Item Drawer` | 左列表面板、标题、滚动根 |
| `d4.title.cell[i].root/.content`（i=0..11） | `Item Display Panel/Scroll Rect/Item Drawer/TitleDrawer_<i>`；`/Content` | 第 i 个视图格；**TitleTab 只建与视口相交的格**，首屏约 3 列×4 行；越界/未滚到的键 unresolved 属预期 |
| `d4.title.cell[i].highlight/.background/.faction/.faction_top/.title/.lock/.hit` | `/Content/highlight`、`/Content/Background`、`/Content/Image`、`/Content/Image/Image Top`、`/Content/Title`、`/Content/Lock`、`/Hit` | 选中高亮（仅当格 canonical==PreviewIndex 时 active）、灰石纹底、阵营徽底图/上层（`UI Greyscale Add` 材质）、称号名 Label（白/金按选中态）、**锁定标志 `Lock` ImageQuad active=true 即锁**（原版不改名/不灰）、命中区 |

### 5.5 成就页 Achievements（`…/Tab Content/Trophies Tab/…`，136 键）

| 语义键 | 复刻真实路径 | 看什么 |
| --- | --- | --- |
| `d4.achv.background` | `Trophies Tab/bg/Image` | 右侧底面板 |
| `d4.achv.tabs.root`；`d4.achv.tab[i].root/.bg/.title/.hit`（i=0..3） | `Trophies Tab/buttons`；`…/Achievement Type Toggle`（i=0）、`Achievement Type Toggle (1)`、`(2)`、`(3)`；子件 `button_bg`、`Tab Toggle Title`、`Hit` | 左侧四分类（产品 `ProfileData.TypeOrder` = 战斗/收藏/胜利/账户顺序；索引与分类名的对应以运行文本为准）；选中底图/tint/标题 |
| `d4.achv.scroll.root/.viewport/.holder` | `Trophies Tab/Scroll`；`…/Scroll/Viewport`；`…/Viewport/ContainerHolder` | 右侧条目滚动区/容器 |
| `d4.achv.counter.root/.icon/.label` | `Trophies Tab/Counter`；`…/Counter/Image`；`…/Counter/EverguildTextMeshPro` | 右上总积分奖章与数字 Label |
| `d4.achv.cell[i].root/.background`（i=0..7） | `…/ContainerHolder` 下第 i 个同名 `Achievement Container`；子件 `Background` | 2 列×4 行首屏格（切分类整批重建，序=当前分类视图序） |
| `d4.achv.cell[i].title/.description/.rewards/.reward_icon/.medal` | 同格 `title`、`description`、`rewards`（Label，含参数文本/关键词图标由 SocketKeywordSprites 注入）、`rewardIcon`（奖励封蜡）、`Image`（档位奖章） | 官方带 `{0}` 模板文本、字体材质、关键词 sprite 贴图/尺寸、奖励点数、奖章贴图 |
| `d4.achv.cell[i].progress.root/.slider/.background/.fill/.fill_end/.outline/.counter` | 同格 `Progress`、`Progress/Slider`、`…/Slider/Background`、`…/Slider/Background/Fill Area/Fill`、`…/Fill/end`、`…/Slider/Outline`、`…/Slider/counter` | 进度条底/填/端帽/描边材质与运行期矩形、`Current/NextTarget` 计数 Label。**Fill 仅 frac>0.0005 才建**；0 进度时 `.progress.fill`/`.fill_end` unresolved 属预期（不是探针错）。复刻产品注释自陈进度填充区间口径静态仍有差异待修 ⇒ 先采当前运行真值 |

### 5.6 战斗记录 Battle Log（`…/Tab Content/Battle Log Tab/…`，186 键）

固定键 6：`d4.battlelog.root`（页根）、`.matches`（`Matches`）、`.viewport`（`Matches/Viewport`）、`.content`（`Matches/Viewport/Content`）、`.open_popup.root`（`Open Log Popup Button`）、`.open_popup.image`（`…/Image`）。

动态行 `d4.battlelog.row[r].*`，`r=0..5`；行根 = `Content` 下第 r 个同名 `Match Log`（产品只给与视口相交的行建节点，首屏典型 3 行；r≥实际可见数时全组 unresolved 属预期；滚动后这一组指向新可见行）。每行 30 键：

| 键后缀 | 复刻行内路径（相对 `Match Log/…`） | 看什么 |
| --- | --- | --- |
| `root` / `background` | 行根 / `Background` | 行显隐/命中矩形；九宫底贴图/tint |
| `result` | `Result`（Label） | 胜负平文本、字色、字体/材质（胜绿/负红/平奶油及 outline/underlay 等字效真值） |
| `mode` | `Mode`（Label） | 经典/小冲突等模式文案，Pragati 顶对齐 |
| `pin.root/.bg/.icon` | `PinButton`；`/Image`；`/pinicon` | Pin 钮命中区；**Pin 态看 `.bg` 的 ImageQuad tint 白↔绿**，图标 `.pin.icon` 不变色；`.bg` 是 `MenuDraw.Rect` 的 ImageQuad 节点 |
| `replay.root/.bg/.icon` | `ReplayButton`；`/Image`；`/replayicon` | 回放入口；仅 ReplayAvailable 才挂 Hit 监听（节点都在）；实际回放流程不在本组 |
| `details.root/.sword` | `Details`；`Details/Sword` | 中央交叉剑徽容器/图像 |
| `hero` / `hero_enemy` | `Player Info/Hero Name` / `Enemy Info/Hero Name` | 双方督军名 Label（奶油字体字效） |
| `player` / `player_enemy` | `Player Info/Player Name` / `Enemy Info/Player Name` | 双方玩家名：Asar 奶油描边 + 下划线（fontStyle/mat/faceColor/outline 参数级） |
| `alliance` / `alliance_enemy` | `Player Info/Alliance Name` / `Enemy Info/Alliance Name` | 双方联盟名（我方有左边距处理，敌方左对齐；描边字体） |
| `score` / `score_enemy` | `Player Info/Score` / `Enemy Info/Score` | 双方得分文本（可能空串/占位——复刻真实 Score 仍缺服务器数据，如实记录） |
| `scoreicon` / `scoreicon_enemy` | `Player Info/Score Icon` / `Enemy Info/Score Icon` | 段位/军团徽底图 `40k_UI_icon_ranked_Skirmish` 的 ImageQuad 贴图/tint/几何 |
| `scoreicon_alt` / `scoreicon_alt_enemy` | `Player Info/Score Icon (1)` / `Enemy Info/Score Icon (1)` | 仅现代排位分支且能解析阵营时建；否则 unresolved |
| `skull` / `skull_enemy` | `Player Info/Skulls` / `Enemy Info/Skulls` | 金骷髅 ImageQuad；仅 Skulls>0 才建；**敌方 uvRect 水平镜像**（探针快照的 uvRect 可读） |
| `skullcounter` / `skullcounter_enemy` | `Player Info/skullCounter` / `Enemy Info/skullCounter` | `xN` 文本（仅对应 Skulls>0 才建）Pragati 奶油字效 |
| `enemy_click_hit` / `enemy_catcher` | `Enemy Info/EnemyClickHit` / `Enemy Info/GameObject` | 敌方资料点击热区 / 其下透明命中子节点（仅敌方） |

### 5.7 改名浮层 ChooseNameWindow（`…/Tab Content/Profile Tab/ChooseNameWindow/…`，23 键）

> 真实路径 `Menu Area/Tab  Area/Tab Content/Profile Tab/ChooseNameWindow`；随 ProfileTab.Build 建好但出厂 `SetActive(false)`，所以「窗口未打开」时这些键也能解析（快照应显示 root activeSelf=false / activeInHierarchy=false），关闭后同理。

| 语义键 | 复刻真实路径（相对 `Profile Tab/ChooseNameWindow/…`） | 看什么 |
| --- | --- | --- |
| `d4.rename.root` | 根节点 | 出厂/关闭态 inactive；打开态 active；浮层画序队列由子件 renderQueue 看 |
| `d4.rename.dark_bg/.dark_bg_hit` | `Dark Background`（ImageQuad）；`DarkBgHit` | 纯黑 α（约 0.6941 量级）压暗；点背景取消命中区 |
| `d4.rename.panel/.mask/.fill` | `Generic Popup Background`（Nine 根，Vis 取 ImageQuad）；`Mask`；`Mask/Background fill` | 弹窗面板九宫材质/矩形；平铺填充 |
| `d4.rename.input.root/.bg/.text_area/.placeholder/.text/.hit` | `Choose Name Input Field`；`/Image`；`/Text Area`；`/Text Area/Placeholder`；`/Text Area/Text`；`/InputHit` | 输入框根/绿底九宫/裁切区/占位文本（空态显示）/实时输入文本（聚焦时带 `_`）/命中区 |
| `d4.rename.message` | `MessageText` | 校验提示/提示语 Label（空输入打开时产品文本） |
| `d4.rename.confirm.root/.bg/.label/.hit` | `Change Name Button`；`/Generic UI Button`；`/Button Text`；`/ChangeNameHit` | 确认钮底/文案（首次免费档走官方 FreeButton 词条；字体 auto 上限 50）/命中区 |
| `d4.rename.confirm.price_root/.price_icon/.price_text` | `Change Name Button/Price Display`（出厂 inactive）；`/icon`；`/text` | 非免费档价格区显隐、货币图标、价格文本（当前默认非免费档时这段 unresolved 属预期） |
| `d4.rename.close.root/.icon/.hit` | `Generic Close Button Green`；`/Icon`；`/Hit` | 绿色圆底关闭钮/图标/命中（点=取消） |

## 六、原版 / 复刻字段对照与可对拍口径

| 子域 | 复刻动态能直接读到（通用 snapshot/watch 够） | 原版侧可采边界与候选 | 需要专用探针/状态的部分 |
| --- | --- | --- | --- |
| D3 设置外壳/页签 | 窗根/压暗/栏/五页签 root、选中换贴图、tint、Label 字体材质、内容页显隐 | 设置窗 prefab 未被离线 mod 改；页签/内容根/颜色可争取 L4；原版子件名（Label vs 复刻 `Tab Toggle Title`、Media vs Audio）先校准 | 点击后选中状态机/悬停按下曲线：watch tint/alpha 可观测；当前复刻页签是即时换图，无补间；未单独登记 hover 伪状态 |
| General | 版本文字、语言下拉闭合/模板/展开列表、三复选（含恒关通知行）、两钮 | 语言/复选框原版可采；版本文字被 `GameVersionProbe` 改中文标签 ⇒ 只 L3；语言切换需远程语言资源，离线未必可 | 语言实际切换后的 Loc.Current/资源字体生效：状态探针仅读 Loc.Current；更深的 Translation 资源需另域 |
| Media | 三行标签、滑条根/轨/填/柄矩形材质、WindowMode 下拉；拖动前后 snapshot；手柄动画 watch | 原版离线带 `AudioVolumeFixProbe` 改增益，默认音量档不同 ⇒ 数值状态不作绝对对拍；结构/颜色可 L3/L4 | **Audio**：复刻 `AccountSettingsStateProbe.audio` 读 WarpforgeAudio 私有真值 + AudioMixer exposed params；原版既有 `AudioDiagProbe` 仅启动后一次快照且非只读序列 ⇒ 真正双端音频生效需专用音频探针（未做） |
| Graphics | 画质/手牌下拉根箭 caption、四复选、FPS 三档刻度/填/柄、展开 Template/List | Graphics 页主体未被 mod；展开动态原版 TMP_Dropdown 可采但待校准；低层实际 URP 档不属节点 | **Quality**：复刻状态探针读 GameStaticData.graphicsQuality/vsync/FPSLimit/useSuperSampling + QualitySettings.vSyncCount/qualityLevel/targetFrameRate/Screen + SuperSampling 需求/待应用标记；真实 URP renderScale/AA 切换生效未直接读；原版运行画质无等价只读序列 |
| A6 账户/登录 | 账户表单全部节点、社媒、六钮显隐、登录窗填/错误/齿轮/关闭 | **原版离线被 mod 改写 ⇒ 不改客户端才能 vanilla；本机不可得**；只能静态 G1 + 复刻 L2 | **AccountForm/RenameOverlay**：真实键入（邮箱/密码/改名边界/IME/焦点）、校验时机、等待齿轮旋转曲线、提交→服务器错误→落盘跨进程均超出本轮只读空输入模板；`AccountState` 仅反射读 `_loaded/_registered/_email/_id` 缓存，不主动 Load |
| D4 资料主页/排名/精通 | 身份头、排名两卡全材质/几何/显隐、封印、传奇点数行/占位卡、三块精通 | 资料窗未被整体替换但数据来自本地档/服务器；ProfileFixProbe 补写顶栏名字；段位/分数/胜利数依赖夹具；几何/配色/显隐可争取 L3/L4，业务文本值慎重 | 段位切换夹具（传奇/非传奇/不同 DivisionArt）需存档夹具或测试 override；复刻演示段位非服务器真值。资料「他人」页 StrangerProfilePage 未纳入本轮键表 |
| D4 头像/头衔 | 各首屏格 root/Title/Lock/材质 grey、预览、按钮三态文本/底图、边框钮 | 原版真实运行档排序/解锁集合与复刻新档不同 ⇒ 可视化为夹具状态；灰色 shader/锁图/标题不灰可参数级对拍 | 滚动回收（RebuildRows 后格序换批）可加 wheel 场景；切换头像边框 Drawer 未登记；真实装备写盘/回载需隔离档状态探针（ProfileData Save/Load）未做 |
| D4 成就 | 四分类底/标题、总积分、8 格标题/描述/奖励/奖章/进度条填/计数文本与材质 | 进度依赖存档；原版真实档数值不同；模板/关键词图标/字效/显隐可对拍；原版页面 prefab 名待校准 | 切分类→条目重建 watch 可补；进度填充口径差异已由代码注释揭示，待修后对拍；真实下一里程碑/奖励领取不属展示探针 |
| D4 战斗记录 | 行结果三态字效、Hero/Player/Alliance/Mode/Score/ScoreIcon/Skull/Pin/Replay/Details 全参数，动态行池 | 原版真实历史行才可作 golden；离线 `BattleLogProbe` 本轮仅表头；需要原版有可读记录并用 tree 校准同名行取序；分数/骷髅/现代徽/录像可用性依赖夹具 | 记录数据来自 `BattleLogData`/录像，不是 UI 节点；行数、文本值属存档状态。真实 Pin 点击写盘/排序、Replay 重演一致性属后续交互/回放域 |
| D4 改名浮层 | 出厂关闭/打开显隐、压暗 α、面板九宫、输入框/占位/实时文本、确认钮文案/免费 vs 价格区显隐、关闭钮、renderQueue | 原版 prefab 有 ChooseNameWindow 但确认走服务器；离线改名可能被 ServerLink 拦；结构/画序可 L3/L4 候选，提交不可 | **RenameOverlay**：真实输入长度<3禁用、>24截断到25、去富文本、免费次数 TimesNameChange、余额不足、提交等待/错误/成功后资料头更新与落盘；本轮仅只读打开/聚焦/取消模板，未做专用输入探针 |

## 七、场景模板清单（`Unity/工具/wf_runtime/scenarios/account/`，8 份，全 `calibrated:false`）

所有坐标 `xy_by_side`/`xy_by_side` 均为占位 `[0,0]`（1600×900 客户区相对像素），不是实测坐标。所有 `oracle` 选择器只是 A 调查报告/prefab 静态对象名候选，本轮未在原版 tree 上校准，不引用为运行值。所有 `replica` 目标均为第一方语义键字符串（runner 解析为 `{"key": ...}` → registry）。`--dry-run` 8/8 rc0 仅证明 JSON/步骤形状被 runner 接受。

| 文件 / id | domain | 读什么、做什么（建议真输入预算） | 写状态? | 证据目标/备注 |
| --- | --- | --- | --- | --- |
| `account.settings.tabs.json` | D3 | 开窗默认 General 快照 → Media → Account → Graphics → Support → 回 General；每页稳定快照+截图；General→Media 与 Account→Graphics 切页瞬间 watch 两页签 bg 的 alpha/tint（6 clicks） | 只读导航（不点内容控件） | D3 页壳/页签 L4 候选；Support 原版离线为 LAN 页仅 L3 |
| `account.settings.general.json` | D3 | 开窗 General 快照 → 展开语言下拉 watch+打开态快照（含 Dropdown List）→ 再点收起 watch/快照 → 点 Disable Bots → 点 Touch Input（5 clicks） | 后半段写 PlayerPrefs（bots/touch）；只读版可停在 `general_after_lang_close` | 语言下拉/版本/复选/两钮；版本原版 mod L3；列表键仅打开后请求 |
| `account.settings.media.json` | D3 | 开窗→Media 快照 → watch 下拖 Music 手柄 → 快照回读 → 点 FX 轨 → 点 Voice 轨 → 快照 → 展开 WindowMode 下拉快照（含 Dropdown List）→ 再点收起（4 clicks + 1 drag, hold 80ms step 14ms） | 写运行时音量与 MusicVolume 偏好；隔离档 | 三滑条结构/颜色/手柄矩形；实际 dB 见状态探针（仅复刻） |
| `account.settings.graphics.json` | D3 | 开窗→Graphics 快照 → watch 点画质下拉展开 → 打开态快照追加 List 字段+截图 → 点某档 → 快照 → watch 点 Vsync → 快照 → watch 拖 FPS 手柄 → 快照（5 clicks + 1 drag） | 选档/Vsync/FPS 写设置并改运行时画质；只读版停在 `graphics_quality_open` | 画质/手牌下拉四件与 List、四复选、FPS 三档；原版路径双空格已在 oracle 侧保留 |
| `account.settings.account_login.json` | A6 | 开窗→Account 初始快照 → 点 Register（空输入红字）→ 快照 → 点 Switch Account 开登录窗 → watch 空提交/快照 → 点关闭钮回账户页（7 clicks） | 复刻 B1 只改 UI/失败态不注册；**建议仅 `--side replica` L2** | 原版离线账户/登录被 mod 改写 ⇒ oracle 候选仅静态对照，不作 L4 |
| `account.profile.tabs.json` | D4 | 点头像开资料窗 → Profile 主页大快照（外壳/六页签/各页根/身份头/排名两卡/三块精通）→ watch 切 Avatar → 15 格头像页快照 → 切 Title → 前 12 格头衔页快照 → 切 Trophies → 成就页 4 分类+总积分+8 格快照 → watch 切回 Profile（6 clicks） | 只读导航（点格/选择均不点） | 各页按需分组 targets 防 500 节点截断；头像/头衔/成就依赖当前档 |
| `account.profile.rank_battlelog.json` | D4 | 开资料窗 Profile 主页快照（Current/Highest 卡、封印、传奇点数、Legendary 占位卡）→ watch 切 Battle Log → 首屏全行快照（row0 全字段，row1..5 代表字段）→ wheel 向下 3 格 → 滚动后快照（3 clicks + 3 wheel notches） | 只读导航；不点 Pin/Replay | 行池动态；row≥可见数/可选件 unresolved 属预期；oracle 仅 row0 候选 |
| `account.rename.json` | D4 | 开资料窗前快照（浮层出厂 inactive）→ watch 点铅笔开 ChooseNameWindow → 浮层全键快照+截图 → 点输入框聚焦 → 快照 → 点关闭钮取消 → 快照（4 clicks） | 只读；不输入/不点确认 | 压暗/面板/输入框/按钮文案/价格区/renderQueue；提交/校验未覆盖 |

通用 runner 语义：`snapshot`/`watch_begin` 带顶层 `targets_by_side`（解析成该侧 `targets`）；带步骤级 `targets_by_side` 的覆盖顶层；`watch_begin` 可带 `props_by_side`。模板遵守该行为；`_calibrate`、下划线开头注释与 `_mouse_budget` 是给校准人的元数据，不参与执行。

## 八、专用状态探针 `AccountSettingsStateProbe`（只读，未实跑）

### 8.1 启用与旁路控制

- 仅 `WF_RUNTIME_DIR` 非空：`AutoBoot` 建 `~AccountSettingsStatePump`（DontDestroyOnLoad），打开 `<WF_RUNTIME_DIR>/domain_state_account.jsonl`（首次截断，之后追加），写一行 `kind:"meta"`。未设环境变量零对象零文件零反射。
- 触发不占用共享 `control.jsonl`（避免与 `wf_runtime_run.py` 争写）。约定旁路文件 `<WF_RUNTIME_DIR>/account_control.jsonl`，每行 JSON：`{"seq":N,"cmd":"state","name":"settings_open"}` → 立刻写一条状态；`{"seq":N,"cmd":"ping"}` → 仅 ack；`{"seq":N,"cmd":"stop"}` → flush 并停（进程退出/OnDestroy 也会收尾）。`LateUpdate` 增量读文件字节、逐行处理，未知 cmd/无 cmd 写 kind:"error"，异常不外抛。
- 后续接入方式（不要求现在改共享工具）：runner 跑完某个 marker 后向旁路文件追加同序号检查点；或独立小工具在场景运行时按时间表写。name 由调用方决定，用于与场景检查点对齐。

### 8.2 输出 schema（`wf-domain-state/1`）

```json
{"schema":"wf-domain-state/1","kind":"state","domain":"account","side":"replica","probe":"AccountSettingsStateProbe/1","seq":1,"name":"settings_open","scenario":"...","t_ms":...,"app_time_s":...,"frame":...,"scaled_dt_ms":"...","unscaled_dt_ms":"...","time_scale":...,"utc_ms":...,"utc":"...","state":{...},"unavailable":{...}}
```

| state 节 | 字段（实测时以实际输出为准） | 来源（只读） |
| --- | --- | --- |
| `audio` | `music`,`soundFx`,`voiceOver`；`mixerLoaded`；`mixerParams.{VolumeMusic,VolumeFX,VolumeVoices,VolumeJingles}`（dB，exposed param 缺失/null 并记 unavailable）；`gameStaticData.{musicVolumeMirror,soundFxVolumeMirror,voiceOversVolumeMirror}`；`prefsRaw.MusicVolume`（仅音乐落盘） | `WarpforgeAudio` 私有 `_music/_fx/_vo/_mixer` 反射（不调 Ensure）；`AudioMixer.GetFloat`；`GameStaticData` 公有静态字段；`PlayerPrefs.HasKey/GetFloat` |
| `general` | 原始偏好 `DisableBots`,`DisableNotifications`,`TouchInput`,`SmallScreenUI`,`AutoZoom`,`SuperSampling`,`CardsTextInHand`（0/1/缺失=null）；`gameStaticData.{touchInputMirror,useCombatAutoZoomMirror,cardsTextInHandFormatMirror,smallScreenUIEnabled,autoZoomEnabled}` | `PlayerPrefs.GetInt` 原键；`GameStaticData` 字段；`SmallScreenUI/AutoZoom.Enabled` 为静态缓存只读 getter（不写盘） |
| `graphics` | `graphicsQuality`(枚举名)+`graphicsQualityInt`；`vsync`；`fpsLimitIndex`；`useSuperSampling`；`hiFps`；运行时 `qualitySettingsLevel`,`vSyncCount`,`targetFrameRate`,`screenWidth`,`screenHeight`,`fullScreen`,`fullScreenMode`；`superSamplingAllowedByQuality`,`superSamplingRequestedByPref`,`superSamplingTargetRenderScale`（1/2）,`superSamplingDirtyPendingApply` | `GameStaticData`；`QualitySettings`/`Application`/`Screen`；偏好键 `SuperSampling`；`SuperSampling.Dirty` 纯 getter |
| `locale` | `current`,`currentRaw`,`effective`,`systemLanguage` | `Loc.Current`/`Loc.Effective`（既有只读 getter，可能懒读 PlayerPrefs）、`Application.systemLanguage` |
| `account` | `stateLoaded`,`registered`,`email`,`playerId` | `SettingsWindow.AccountState` 私有 `_loaded/_registered/_email/_id` 反射；未加载写 false/空，不调 getter 避免懒初始化 |
| `profile` | `saveStateLoaded`,`cosmeticsLoaded`,`nameOverride`（裸覆盖值；null 表示未存过、产品 getter 会回退默认名，探针不代算）；`avatarIndex`,`avatarId`,`avatarName`；`titleIndex`,`titleId`,`titleName` | `ProfileData` 私有 `_saveTried/_nameOverride/_avatarIndex/_titleIndex/_loaded/_avatars/_titles` 反射；不调 EnsureSave/EnsureLoad，未加载写 null 并记 unavailable |
| `system` | `appVersion`,`unityVersion`,`platform`,`isEditor`,`isMobilePlatform`,`timeScale`,`targetFrameRateMirror` | `Application`/`Time` |

`unavailable` 是扁平 `{"路径":"原因"}`：字段名改了/未加载/取不到都进这里，不崩不猜。`kind:"ack"` 回执含 cmd/seq/ok；`kind:"error"` 含 code/msg。数值用 invariant，浮点 `0.########`，NaN/Inf → null；JSON 字符串自转义（含非 ASCII 原样 UTF-8）。

### 8.3 如何由后续 diff 接入（本轮不改通用 diff）

- `wf_runtime_diff.py` 当前只认 `wf-runtime-trace/1` 的 snapshot/watch；**不直接读本文件**。后续新增独立适配（或 diff 的 domain-state 扩展）时：按 `(scenario, name)` 对齐检查点 → 逐个叶子：
  - `audio.music/soundFx/voiceOver`、`audio.mixerParams.*`：数值容差建议 1e-3（dB/线性分档）；`prefsRaw.MusicVolume` 同。
  - `general.*` 0/1、`graphics.graphicsQualityInt/vsync/fpsLimitIndex/useSuperSampling`、运行时 `vSyncCount/qualitySettingsLevel/targetFrameRate/fullScreen/fullScreenMode/screenWidth/screenHeight`：严格相等（帧率类若原版未实现对应读取则标 N/A，不冒通过）。
  - `locale.current/effective`、`profile.*Id/*Name/nameOverride`、`account.registered/email/playerId`：逐字；`email/playerId` 若涉隐私可只比 hash 或脱敏（后续定）。
  - `unavailable` 键不吞：一端有值一端 unavailable 记 UNRESOLVED/N-A 并列原因。
- 原版侧目前**没有**等价只读状态探针；原版既有 `AudioDiagProbe` 只在启动后打一次 `audiodiag.tsv` 且离线带增益修正不纯 vanilla。建议原版 `audiodiag.tsv`/静态反编译只作 L3 参照；`domain_state_account.jsonl` 先作复刻 L2 证据。真正 UI 视觉一致仍以 snapshot/watch/pixdiff 的 L4 为准。

### 8.4 仍缺的专用探针/事件（本轮未实现，留待后续）

| 名称（建议） | 为什么通用 snapshot/watch/本状态探针不够 | 建议采集 |
| --- | --- | --- |
| `SettingsPersistProbe`（跨进程回读） | 本状态探针只读「当前进程内存+当前 PlayerPrefs」；不能证明改音量/画质/语言后退出重开仍保留、或被 SaveCenter/Profile 总档覆盖 | 隔离档 A：改动前 state → 真输入改 → state → 正常关窗/退进程 → 新进程 state；比对持久键与运行时生效值。原版写盘格式不同，不能直接对拍键名 |
| `AudioEffectProbe`（实际发声/混音） | 本状态探针读 exposed dB 与 WarpforgeAudio 值，不证明实际音频输出电平/滑条静音行为；原版离线带 `AudioVolumeFixProbe` 修正 | 复刻侧可在现有音频链只读采 `AudioListener.volume`/mixer 输出电平/cue；原版用既有 AudioDiag/Sfx 探针新采但注明 mod；audible 结论需录波/人耳佐证 |
| `QualityEffectProbe`（渲染生效） | 状态探针记录 GameStaticData 与 QualitySettings 部分值、SuperSampling 需求；未读 URP asset 实际 renderScale/AA/阴影等级/材质替换是否应用完毕 | 复刻只读反射当前 `UniversalRenderPipelineAsset.renderScale`/MSAA 等 + frame timing；等 `SuperSampling.ApplyIfDirty` 后 state 回读 |
| `AccountFormProbe`（输入/校验状态机） | 快照只能看当前文本/红字/显隐；真实键入、焦点切换、IME、Tab 顺序、邮箱正则/密码长度边界、等待计时、按钮禁用原因需事件流 | 可在状态探针加 `account.form` 节（字段文本/焦点/按钮 interactable/错误词条键）或独立只读探针；runner 需先有文本键入/快捷键能力；原版账户被 mod 改只能复刻 L2+静态 |
| `RenameOverlayProbe` | 改名输入边界（<3 禁用、>24 截断25、富文本剥离）、免费次数 `TimesNameChange<1`、付费态 `Price Display` 与余额闸、确认等待/失败/成功、成功后资料头刷新与落盘都是状态机；本模板只读打开/聚焦/取消 | 建议复刻只读探针记录输入长度/清洗后值/按钮可点/价格区/等待态/结果词条 + state 检查点；原版提交不可采；隔离档测写盘/回载 |
| `NotificationCenterProbe`（A8，不属本组范围） | 顶栏/页签红点（Support Badge、Trophies 等）计数来自通知定义与 alpha 淡入；本轮 Support 的 `Badge Highlight` 未逐节点登记，Toasts/横幅/红点时序未做 | 后续 A8 域专用：事件队列/计数/淡入曲线；与 D4 成就解锁 toast 交界 |

## 九、未解析键 / 边界 / 已知限制

1. **出厂状态导致的预期 unresolved（不是探针错，验证时要按状态解释）**：
   - `d3.general.lang.list*`、`d3.media.window_mode.list*`、`d3.graphics.quality.list*`、`d3.graphics.text_in_hand.list`：首次打开下拉前节点不存在；闭合后节点inactive仍在（List 保留，activeSelf=false）。
   - `d4.rank.highest.legendary_*`、`d4.rank.legendary_display.*` 内容是否建/显：`legendary_title/counter` 只在传奇分支建（非传奇 unresolved）；`legendary_display` 结构恒建但出厂关。
   - `d4.rank.current.seals.*`：仅非传奇档 Current 建（`SealsOn=!legendary&&isCurrent`）；传奇档这些键可能 unresolved。
   - `d4.rank.*.highest_faction_rating`：父块 Hidden，子 Label 仍在但 activeInHierarchy=false。
   - `d4.avatar.cell[i].*` i=0..14：若当前可见集合少于 15 或产品改为部分池化，超出部分 unresolved；`.name` 恒 inactive。
   - `d4.title.cell[i].*` i=0..11：TitleTab 只建与视口相交的格（3 列×约 4 行），且滚动前后同序号指向不同 canonical 项；超出首屏 unresolved。
   - `d4.achv.cell[i].*` i=0..7：若当前分类条目少于 8 或 BuildCells 只建可见格，超出 unresolved；`.progress.fill/.fill_end` 0 进度或隔离度极小时不存在。
   - `d4.battlelog.row[r].*` r=0..5：典型首屏 3 行，r≥可见数整组 unresolved；`scoreicon_alt*` 仅现代排位、`skull*/skullcounter*` 仅对应 Skulls>0、`enemy_*` 仅敌方侧才建；空战绩页 `Content` 下无行（所有 row unresolved），与产品「无空态文案」一致。
   - `d4.rename.confirm.price_*`：免费档 Price Display inactive（节点存在仍可解析）；若产品未来不建则 unresolved。
2. **未登记为语义键的节点/子域**（明确不做，不在代码里编）：
   - 设置：下拉逐个选项 Item 的文案/选中勾（`Viewport/Content/Item N: …` 名称含动态语言名，未逐项登记；只登记 list/content 根）；FPS 刻度仅 30/60/Unlimited 三颗；滑条填充九宫三片 `slider_fill_01/_11/_21` 未逐片；悬停伪状态无独立材质节点；Redeem Code 的 PromptPopup、退出确认两钮、弃用/未实现的离线自设控件未登记。Support 的 `Badge Highlight` 红点未登记（归 A8）。Graphics `Hi FPS toggl`/`Android extra compatibility` 产品未建（PC prefab 隐藏），无键。
   - 账户：账户/登录真实后端、云同步、删除账户确认/等待弹窗（复刻 PC 删号钮隐藏且走 `SettingsDeleteAccountFlow` 官方失败提示，弹窗未登记）、Twitch 外链、社媒浏览器跳转、Newsletter Mailchimp 实际流程、`AccountState` 写盘均不在只读 UI 键内。
   - 资料：TopRow 的 `Consecutive login days`（产品恒关）、`Invite to alliance`（恒关，他人页会不同）未登记；`Player Level` 圆底图未单独登记（仅文字）；`Alliance Rating Display` 图标未单独；Rank 内 `Highest Faction Rating` 子值登记了但 `Highest Faction Rating` 容器本身未、`Global Rating/Main Icon` 未；Ranked 页 `Ranking Tab` 只登记页根，其内部排行榜/RankedTab 内容未登记；头像边框 Drawer、头像/头衔滚动后的动态更多格（仅首屏 15/12）未登记；成就分类切换后的其它分类条目需重新快照（索引复用）；战斗记录的 `Open Log Popup Button/Button Text` 未单独登记（仅 root/image）；回放/弹窗 `BattleLogPopup`、Replay 播放控制未登记；改名浮层输入焦点/IME/提交状态机未做；StrangerProfilePage 他人资料全部未做；通知/红点/Toasts（A8）未做。
   - 状态探针：不改通用 diff；`account.profile`/`account.account` 反射私有字段名若产品改名会落 unavailable；`nameOverride` 只给裸覆盖不代算默认名；不读 URP asset 实际 renderScale/AA、不读持久化文件正文、不核实真音频输出。
3. **原版 mod 不可采边界（A_shell_system.md §1.1）**：
   - 账户页/登录窗/切号：`ServerLinkProbe` 改写并拦截 ⇒ 不作 vanilla golden；登录成功/失败/注册/删号/重置/云同步离线均不可作原版真值。
   - Support 页：`LanSettingsProbe` 换整页 LAN 工具 ⇒ 不 vanilla；版本文字 `GameVersionProbe` 覆盖 ⇒ 只 L3。
   - 设置/资料：网页枚举里设置主体（General/Media/Graphics 与 Account 外壳）未被列改写；但 `AudioVolumeFixProbe` 改 Music/FX 增益、`ProfileFixProbe` 补写顶栏/资料名字、`MenuLayoutProbe` 等影响主菜单入口；战斗记录依赖真实历史行（`BattleLogProbe` 本轮只表头）；原版真实的服务器段位分、他人资料不可得。
   - 离线账户页/聊天/收件箱/运营弹窗等非本组或 A8 项不在本轮。
4. **场景是模板未校准**：原始坐标全 0、oracle path/name 全候选（含 TMP_Dropdown/Slider 子件惯例名、Profile 页签子件名、成就页原版节点名 `Trophies Tab` 等未证实）；`--dry-run` 通过只说明 schema 被接受。
5. **若干产物代码自陈的状态差异/风险（只记录不修）**：复刻排名卡用演示段位、分数/骷髅可为空；战将精通空表为自定降级；成就进度填充口径注释待修；头像名/头衔显示依赖 `ProfileData` 默认新档；`Legendarey Counter`/`Toggle borde` 等产品历史拼写不校正；本组未改任何产品行为。

## 十、后续校准与验证步骤（等对应功能域全部复刻完成后才做）

1. **静态自查（不跑游戏）**：改 C# 后跑独立 typecheck；其他代理并行新增 `RuntimeProbes/*.cs` 期间整包曾短暂出现它们的报错，均与本组无关。本组最终交付状态：收尾复跑 `TMPDIR=/tmp/wfcheck_probe_account bash Unity/工具/typecheck.sh`，**运行时错误数 0 · 编辑器错误数 0**（rsp 含 `AccountProfileProbeMap.cs` 与 `AccountSettingsStateProbe.cs`）。这只是类型检查，不是运行验证；**本组未跑 Unity/Player/游戏/假服务端/原版 mod**。
2. **复刻 Player 只读首采（先不跑会写状态的步骤）**：
   - 设 `WF_RUNTIME_DIR=<隔离输出目录>`、`WF_RUNTIME_SCENARIO=<id>`，用可行 runner/启动方式起复刻 Player（真实存档先备份/或隔离档；探针未启用不产生文件）。建议顺序：`account.settings.tabs`→ `account.profile.tabs` → `account.rename` → `account.settings.account_login`（复刻-only 空输入）→ rank_battlelog；先只验证语义键在真实树里的命中情况。
   - 每个 `snapshots/<name>.json` 看 `nodes[].path` 是否落在预期源码节点（对照 §三–五）；对 `unresolved` 按 §九.1 判定「预期状态缺失」还是「路径写错」。重点先查我们不确定的 `TitleDrawer_i/highlight`、`Badge`(Vis)、`Progress/Slider/Background/Fill Area/Fill`、`Login Button ` 尾随空格、`slider_fill/slider_handle` 子件名是否如 WfSlider.Create 所建、各按钮 `Button Text` 是否被 `PickVisual` 正确取到。
   - 若 snapshots 在只读场景就显示错误目标：只改 `AccountProfileProbeMap` 路径/选择器或文档，不改产品。
3. **原版只读 tree/候选校准**：原版 run 仅在非 mod 改面采（设置 General/Media/Graphics 页壳与控件；资料页可见结构）；先只 ping/snapshot tabs 或 Graphics 候选，读其真实节点路径/子件名，把 §七 oracle 候选换成实测 path/name/textContains（保留原版 Media 与复刻 Audio 的键映射）。凡账户页/Support/版本/聊天等 mod 面标 `L3 only` 或不做 oracle run，绝不把 mod 值写进 vanilla golden。
4. **坐标校准**：用两端真实 1600×900 客户区截图/`wf_click.py box` 与探针返回的 screenRect 互证各按钮中心（设置齿轮、五页签、下拉/选项、滑条手柄轨道、头像、Profile 六页签、头像/头衔格、成就分类、战斗记录页签、改名铅笔/输入框/关闭钮、Register/Switch/Login/Close）；替换 `xy_by_side` 占位并把 `calibrated` 改 true。仅校准过的场景才允许非 dry-run。
5. **状态探针校准**：对只读场景在关键 marker 后向 `<run>/account_control.jsonl` 追加 `{"seq":1,"cmd":"state","name":"settings_open"}`，确认 `domain_state_account.jsonl` 出 meta/state/ack；核对 unavailable 列表与真实私有字段；对「打开设置前/改音量后/关窗后」分点看 `audio.*` 与 `general.*`/`graphics.*` 是否随交互变化。先只证明只读观测，再做隔离档写状态。
6. **L4/L2 对拍**：两端各自新 run → `wf_runtime_diff.py compare`（snapshot 按 key；watch 只比 alpha/tint/scale 等共同量纲，不比 local x/y 直接值；rect 由 diff 按各自 screen.height 换算顶左）→ `wf_pixdiff.py` 对稳定截图（文字/光标/加载动画等动态区域 mask，阈值先取默认再按噪声定，不临场放宽）。`domain_state_account.jsonl` 单独汇总为复刻 L2（或后续扩展 diff 后按 §8.3 比对）。
7. **状态变更场景后置**：General toggles、Media 拖拽、Graphics 选档/Vsync/FPS 等需隔离档且跑前备份、跑后还原；改名真实输入/提交、头像/头衔装备写盘、战斗记录 Pin 等需先补专用探针/交互脚本并另立隔离档流程，不在本轮范围。
8. **落账**：每轮报告写 run 目录 + trace/snapshot/截图 md5、UTC、两端 probe/schema、阈值、diff 计数、unresolved 逐条归因（预期状态 vs 缺陷）、原版 mod 边界；证据级按 L2/L3/L4 标，未跑不写「通过」。
