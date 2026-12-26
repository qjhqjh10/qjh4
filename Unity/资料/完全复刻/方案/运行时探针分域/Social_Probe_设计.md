# 社交域（好友 / 聊天 / 联盟 / 挑战弹窗）运行时探针与场景设计

> 会话446 · 分域施工（只新增探针/场景/设计，不改产品行为、不改通用底座、不跑 Unity/Player/游戏）。
> 状态：**代码与模板已写；仅做 Roslyn 类型检查与 runner `--dry-run` 纯规划自证，未启动任何游戏进程，未采到任何运行数据，不声称运行通过。**
> 口径：现在只备好量具；等社交域全部复刻完成后，再让复刻 PlayerBuild（以及原版可采的部分）跑新场景、采新数据逐项验。合成种子（3 好友 / 2 条 Global / 1 邀请 / 3 开放联盟）只是 🔶 离线模拟数据，⛔ 不当原版数据 golden。

## 一、交付物与边界

| 文件 | 性质 | 内容 |
| --- | --- | --- |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/SocialProbeMap.cs` | 复刻侧语义键适配器（只注册委托） | `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` 幂等注册 **417** 个 `social.*` 键到 `RuntimeProbeRegistry`；延迟解析、只读、异常吞成 null |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/SocialRuntimeStateProbe.cs` | 复刻侧专用逻辑态探针（独立泵/独立文件） | 仅 `WF_RUNTIME_DIR` 非空启用；轮询 `control.jsonl` 旁听 + 周期 + `state_request.txt`；写 `domain_state_social.jsonl`（`wf-domain-state/1`） |
| `Unity/工具/wf_runtime/scenarios/social/*.json` | 6 份未校准场景模板 | 5 份任务点名模板 + 1 份 oracle-only 的「原版聊天被收件箱替代」不可采留证模板；全部 `calibrated:false` |
| `Unity/资料/完全复刻/方案/运行时探针分域/Social_Probe_设计.md` | 本件 | 键表、状态 schema、可采性、场景、隔离、边界 |

没有改：`ShellRuntimeProbe.cs`、任何 Python 工具、`RuntimeProbes/` 下其他域的件、`Shell/Social*.cs / Chat*.cs / FriendsTab.cs / Alliances*.cs / DuelPopupWindow.cs / PopUpGameWindow.cs` 等产品代码、账本/交接/活状态表。未跑 git、未跑 Unity、未启动游戏或假服务端。

## 二、专用状态探针与通用 snapshot/watch 的分工

| 问题 | 用哪件 | 说明 |
| --- | --- | --- |
| 某节点在不在、active/alpha/rect/文字字体字号/描边/材质/tint/sprite、某属性随时间怎么变 | `ShellRuntimeProbe` + `SocialProbeMap`（snapshot/watch） | 417 个语义键只是把复刻真实节点交给通用底座；watch 的 props 仍是通用底座白名单（alpha、y、tint、fontPx、text、fill、activeSelf…） |
| 好友仓库载入/落盘结果、好友列表与在线状态、屏蔽名单、待处理挑战数、徽章计数 | `SocialRuntimeStateProbe` 的 `state.data.friends / blocked / challenge / badges` | 逻辑值来自真实静态字段/纯 getter；不是从截图或文字反推 |
| 聊天频道、消息表、可发/禁言、输入框内容、选项面板、预览两行 | `state.data.chat / previews` | 消息原始字段 + ChatPanel/Preview 实际运行态 |
| 联盟成员/角色/邀请/目录/奖杯模型/当前预览/正在编辑与否 | `state.data.alliance / social_window / alliances_search / alliance_member` | 原始 DTO 反射读，另附 UI 实际读的三张静态表 |
| 窗口栈、Duel 名字/两模式闸、成员选项弹窗、确认/提示框实际文案 | `state.data.windows / duel / member_options / popup` | 只读实际打开的实例；按钮显隐/Interactable/SoftDisabled 是实测值 |
| 按钮按下瞬间的缩放曲线、弹窗压暗 alpha 过渡、行入场动画 | 只能通用 `watch`（本域未附 watch 模板） | 状态探针只给 marker/snapshot 锚点状态，不做逐帧曲线；要曲线在场景里另加 `watch_begin/watch_end` + `props` |

两者可同时启用：共用同一 `WF_RUNTIME_DIR`、同一 `control.jsonl`；状态探针不写 control、不抢 ack，各写各的输出（通用写 `runtime_trace.jsonl`，本件写 `domain_state_social.jsonl`）。

## 三、`SocialProbeMap` 语义键表（417 个）

约定：
- 键名全部 `social.*`。单节点键解析为一个 Transform（探针读该 GameObject 上全部可视组件）；找不到（窗口没开 / 该分支未构建 / 0 行 / 资源缺节点）→ null → 通用底座记 `registry_null` / unresolved，**不猜不补建**。
- 行族键（下表标「行族」）解析为 `Component[]`：按当前 UI 行顺序返回每行的同名节点；通用探针发 `key`、`key#1`、`key#2`…（与查询多条 UniqueKey 规则一致）。行数变化直接表现为节点数变化；0 行时 unresolved。
- 花括号 `{a,b}` 表示同前缀展开。带「仅…」的键是有条件存在的真实节点，别在不存在该条件的场景里要求它 resolved。

### 3.1 社交窗壳与主菜单预览（26）

| 键 / 模式 | 数 | 真实节点与备注 |
| --- | ---: | --- |
| `social.window.root` `content_area` `tab_buttons` `tabs_holder` `page.alliances` `page.friends` | 6 | `SocialWindow.LastOpened.transform`；`Content Area`；`Content Area/Tab Buttons`；`Content Area/Tabs`；`Alliances Tab`；`Friends Tab` |
| `social.window.tab.alliances.{btn,highlight,icon,text_bg,text,badge,hit}` | 7 | `Content Area/Tab Buttons/Buttons/SocialTabButton_0` 及子节点 `Highlight`（整棵九宫格根）`Icon` `Text Background` `Text` `Badge Highlight` `Hit` |
| `social.window.tab.friends.{同上 7 个}` | 7 | `…/SocialTabButton_1` 及同名子节点 |
| `social.mainmenu.chatpreview.{root,container,row0,row1,icon,hit}` | 6 | `MainMenuRuntime.BuildChatPreview` 私有字段 `_chatPreview` 指向的节点（挂在壳 SafeAreaOnlyHorizontal 下，不是 MainMenuRuntime.transform 直子）；子节点 `Container`（Filled ImageQuad）`Message Preview` `Message Preview (1)` `Button` `ChatHit` |

### 3.2 Alliances 未入盟 · `social.alliances.*`（102）

| 子组 | 键 / 模式 | 数 | 说明 |
| --- | --- | ---: | --- |
| 根/头/列表 | `.search.root` `.header` | 2 | `AllianceNotMemberVariant`；`Alliance Header Buttons` |
| Join/Create 页签 | `.header.join_tab.{btn,image,text}` `.header.create_tab.{btn,image,text}` `.header.join_hit` `.header.create_hit` | 8 | `Generic Tab UI Button Search`、`Generic Tab UI Button Create`（按钮节点底图是动态重建的子节点 `Image`）；命中区是 header 下 `JoinHit`/`CreateHit` |
| 列表壳 | `.list_view` | 1 | `List View` |
| 搜索 | `.search.field` `.search.bg` `.search.placeholder` `.search.text` `.search.hit` `.search.go_btn` `.search.go_bg` `.search.go_icon` `.search.go_hit` | 9 | Search Field；`Background`；`Text Area/Placeholder`、`Text Area/Text`；`SearchHit`；`Generic Round Button Variant` 及 `Bg` `Image` `GoHit` |
| 列表区 | `.list_area` `.invitations` `.invitations.title` `.invitations.list` `.open` `.open.title` `.open.viewport` `.open.list` | 8 | `Invitations` 与 `Open Alliances` 两段及标题/视口/列表 |
| 邀请行（行族） | `.invitations.row.{root,bg,badge_drawer,name,region,members_header,member_count,ranking_header,ranking_icon,ranking_value,join_btn,join_btn.bg,join_btn.text,join_btn.hit,reject_btn,reject_btn.bg,reject_btn.text,reject_btn.hit,info_hit}` | 19 | root=`Invitation List Entry`；字段 `Title` `Region` `Members Header` `Member Count` `Ranking Header` `Icon` `Ranking Value`；按钮节点名 `Join`（确认加入/接受邀请）、`Reject`（文案 Dismiss）；各带 `Bg` `Button Text` `Hit` |
| 开放联盟行（行族） | `.open.row.{root,bg,badge_drawer,name,region,members_header,member_count,ranking_header,ranking_icon,ranking_value,join_btn,join_btn.bg,join_btn.text,join_btn.hit,info_hit}` | 15 | root=`Entry`；按钮节点名 `Generic UI Button`（Open/未满→Join 可点；Private→文案 Private 且禁用；Open 满员→Join 禁用由 state 探针记录实际 Interactable） |
| 未入盟详情（只读） | `.details.{root,content,badge_drawer,name,alliance_rating.row,alliance_rating.icon,alliance_rating.value,draft_rating.row,draft_rating.icon,draft_rating.value,config_fields,extra_info,description,divisor_members,members_label,member_list,member_scroll_view,member_content}` | 18 | 搜索态 `GeneralDetails`（`Variant.Search`）；评分行 `Alliance Rating Display`/`Draft Rating Display`，子节点 `Main Icon`、`Individual rating value/Text`；`extra_info` 为隐藏时的 Label（仍建） |
| Create 表单 | `.create.{root,title_name,name_input,name_input.placeholder,name_input.text,name_input.hit,title_desc,desc_input,desc_input.placeholder,desc_input.text,desc_input.hit,price_label,price_btn,price_btn.icon,price_btn.text,price_btn.hit,language_title,language_dropdown,language_dropdown.label,privacy_title,privacy_dropdown,privacy_dropdown.label}` | 22 | `Create Alliance View`；输入框为 `Name Input`/`Desc Input` 下 `template/Text Area/{Placeholder,Text}`、`template/Hit`（TextInputField.Create 根名恒 `template`）；`price_btn` 的 `icon` `text` `Hit`；下拉为 `LanguagesDropdown` / `Privacy Dropdown` 及 `Label` |

### 3.3 Alliances 已入盟 · `social.alliance.member.*`（90）

| 子组 | 键 / 模式 | 数 | 说明 |
| --- | --- | ---: | --- |
| 根/头 | `.root` `.header` `.header.divisor` `.header.tab_buttons` | 4 | `AllianceMemberVariant`；`Alliance Header Buttons (1)`；`Divisor line`；`Tab buttons` |
| Info/Trophies 二级页签 | `.tab.info.{btn,image,text}` `.tab.trophies.{btn,image,text}` `.tab.info.hit` `.tab.trophies.hit` | 8 | `Generic Tab UI Button Info` / `Generic Tab UI Button Trophies`（动态 `Image` 子节点 + `Button Text`）；命中区 `InfoHit`/`TrophiesHit` |
| General 只读字段 | `.general.{root,content,badge_drawer,name,alliance_rating.row,alliance_rating.icon,alliance_rating.value,draft_rating.row,draft_rating.icon,draft_rating.value,config_fields,extra_info,description,divisor_members,member_list,members_label,member_scroll_view,member_content}` | 19 | `GeneralDetails/Content` 下；`description` 是静态 Label `Description input text/description text/Text`；`member_content` 是成员行容器 `MemberList/Scroll View/Viewport/Content` |
| Edit 控件 | `.edit.{btn,image,hit,confirm_btn,confirm_image,confirm_hit,cancel_btn,cancel_image,cancel_hit,language_dropdown,language_dropdown.label,privacy_dropdown,privacy_dropdown.label,description_input,description_input.placeholder,description_input.text,description_input.hit}` | 17 | `Edit button`/`Confirm button`/`Cancel button` 各含 `Image` `Hit`；下拉在 `Config fields`；正在编辑的描述输入是 `GeneralDetails/Content/template`（TextInputField.Create 直接挂 Content 的根）及 `Text Area/{Placeholder,Text}` `Hit`。显隐故意**不由键过滤**：隐藏时仍可采 activeSelf/alpha；是否应显示看 state 探针 `edit_chrome` |
| 成员行（行族） | `.row.{root,bg,index,avatar,avatar.highlight,avatar.image_container,avatar.border,status,name,role,draft_icon,draft_value,ranked_icon,ranked_value,hit}` | 15 | root=`Alliance Member Entry`；`background`；`member index`（唯一 Asar）；`Avatar Item Small` 下 `Highlight` `Image Container` `Player_Profile_Border`；`connection status`（40K_icon_status_online 染三色）；`member name` `member role`；评分节点名含字面斜杠：`Draft Rating/Main Icon`、`Draft Rating/Individual rating value`、`Ranked Rating/Main Icon`、`Ranked Rating/Individual rating value`（值为 0 时整对 SetActive(false)，节点仍在）；`Hit` |
| 奖杯页（含格行族） | `.trophies.{root,name,count,badge,divisor,scroll_rect,item_drawer,cell.root,cell.highlight,cell.bg,cell.badge_drawer,cell.title,cell.progress,cell.progress.bar,cell.progress.counter,cell.progress.outline,cell.progress.fill,cell.hit}` | 18 | `TrophiesWindow`；`CurrentActiveBadge Name/Text`、`CurrentActiveBadge Count/Text`、`CurrentActiveBadge`；`Divisor line Trophies`；`Scroll Rect`、`Item Drawer`；行族 root=`TrophyDisplay`，子 `Collectable Highlight` `bg` `BadgeDrawer` `title` `Progress/ProgressBar/{counter,Outline,Background/Fill Area/Fill}` `Hit`。`Progress` 可整颗隐藏；`Fill` 节点在缺少软边纹理时是纯 Node |
| 联盟聊天预览 | `.chatpreview.{root,container,container.image,row0,row0.text,row1,row1.text,button,button.icon,button.hit}` | 10 | `AllianceMemberVariant/ChatPreview`（`channelType=1`）；`Container/Image`（Closed-Chat_background）；`Message Preview/text` 与 `Message Preview (1)/text`；`Button/Icon`、`Button/Hit`。整块仅已入盟且有 Alliance 频道消息时 active |

### 3.4 Friends · `social.friends.*`（38）

| 子组 | 键 / 模式 | 数 | 说明 |
| --- | --- | ---: | --- |
| 页根/头 | `.root` `.header` `.find_panel` | 3 | `Friends Tab`、`Header`、`Find players panel` |
| 搜索框 | `.search.{field,bg,placeholder,text,hit,title}` | 6 | `Search Field/{Background,Text Area/Placeholder,Text Area/Text,SearchFieldHit}`；`Search Player` 标题 |
| Add/Duel 图标钮 | `.add_btn.{image,icon,hit}`（另有 `.add_btn` 本身） `.duel_btn.{image,icon,hit}`（另有 `.duel_btn`） | 8 | `Add Friend Button`、`Instant duel Button`；各 `Image`（九宫底）`Icon`（40K_bt_addFriend / 40K_bt_challenge1）`Hit` |
| 列表壳 | `.list.{root,title,divisor,container,viewport,content}` | 6 | `Friends List`、`Friends Title`、`Divisor line`、`Friends Container/Viewport/Content` |
| 好友行（行族） | `.row.{root,bg,status_container,status_connected,status_disconnected,name,profile_btn,profile_btn.image,profile_btn.hit,challenge_btn,challenge_btn.image,challenge_btn.hit,delete_btn,delete_btn.image,delete_btn.hit}` | 15 | root=`Friend Info Item`；`background/Bg`；`Connection Status`；`Connected Image`（Status 3 亮绿、Status 2 Away 改橙黄，靠 tint 区分）与 `Disconnected`（灰/红棕 tint，二者互斥 active）；`Friend name`；`Show Profile Button`、`Challenge button`、`Delete friend button` 各 `Image` `Hit` |

（页根/头 3 + 搜索 6 + 按钮 8 + 列表 6 + 行 15 = 38。）

### 3.5 ChatPanel · `social.chat.*`（74）

| 子组 | 键 / 模式 | 数 | 说明 |
| --- | --- | ---: | --- |
| 根/遮罩/面板 | `.root` `.holder` `.close_background` `.close_background.image` `.close_background.hit` `.absorb_hit` `.panel` `.panel.background` `.tab_buttons` `.tab_buttons.buttons` | 10 | 根 `ChatPanel`；`Holder/CloseBackground/{Image,CloseHit}`；根 `AbsorbHit`；`Holder/Chat`；`ChatBackground`；`Tab Buttons`、`Tab Buttons/Buttons` |
| 频道页签（槽位） | `.tabbtn.global.{bg,icon,label,hit}` `.tabbtn.alliance.{bg,icon,label,hit}` | 8 | 节点名按槽位 `Orange Tab Toggle 0/1`（Global 恒 0 槽；Alliance 仅激活时存在第 1 槽）。`button_bg`（sprite 随选中换 on/off）`Icon` `Label` `Hit` |
| 页内容 | `.tabs_holder` `.tab.global.root` `.tab.global.content` `.tab.alliance.root` `.tab.alliance.content` | 5 | `Holder/Chat/Tabs`；`Chat Tab Global` / `Chat Tab Alliance` 及各自 `Viewport/Content`（行在此下） |
| 消息行（行族） | `.row.{root,bg,friend_header,player_header,sender,time,avatar_frame,avatar_content,avatar_profile_border,avatar_profile_hit,message,message_hit}` | 12 | 仅「当前活动 ChatTab」的 Content 下 `ChatMessageRow`。`RowBackground`；`Friend Header`（他人）/`Player Header`（本人）；`Sender`、`Time` 两侧都有（对齐不同）；`Profile border/{Border,Profile content}`；`Profile border/Hit` 仅他人行有；`Message`、`MessageHit`。`avatar_content` 在消息 AvatarArt 为空时可能不建，模板默认不请求它 |
| 输入与发送 | `.enter_text` `.enter_text.background` `.input` `.input.placeholder` `.input.text` `.input.hit` `.send_btn` `.send_btn.image` `.send_btn.hit` | 9 | `Enter Text/Background`；`InputField (TMP)`、`Text Area/{Placeholder,Text}`、`InputHit`；`Button/{Image,Hit}` |
| 关闭钮 | `.close_btn` `.close_btn.background` `.close_btn.icon` `.close_btn.hit` | 4 | `Holder/Chat/Generic Close Button Orange/{Background,Icon,Hit}` |
| 玩家选项面板（默认隐藏） | `.options.{panel,background,name,buttons}` 加 `.options.{add_friend,challenge,report,block,profile}.{image,text,hit}`（每钮另有节点本身 `.options.<名>`） | 24 | `Player Options Panel/{Background,Name,Buttons}`；五钮节点真实名 `Add as a friend`、`Challenge`、`Report`、`Block`、`Profile`（注意 Report/Block 不是 Report message/Block player），各 `Image` `Button Text` `Hit`。`Name` 为被点消息 Sender；`add_friend` 钮可点性由 state 探针读 WindowButton.Interactable |

### 3.6 好友挑战弹窗 DuelPopupWindow · `social.duel.*`（23）

| 键 / 模式 | 数 | 真实节点 |
| --- | ---: | --- |
| `.root` `.dark` `.dark.hit` `.absorb_hit` `.window` `.background` `.mask` `.mask.fill` `.message` `.buttons` | 10 | `MessagePopupWindowDuel`；`Menu Dark Background/Image`（压暗 0.772549）；其下 `CloseHit`；根 `AbsorbHit`；`Window`；`Window/Generic Popup Background/Image`；`Window/Generic Popup Background/Mask`、`Background fill`；`Window/MessageText`（Label，正文=格式化 ChallengeConfirmation）；`Window/Buttons` |
| `.skirmish.{btn,image,icon,text,hit}` | 5 | `Window/Buttons/Button Skirmish`；子 `Image`（40K_button 九宫）`Skirmish image` `Button Text`（Skirmish 词条）`Hit` |
| `.classic.{btn,image,icon,text,hit}` | 5 | `Window/Buttons/Button Classic`；子 `Image` `Classic Image` `Button Text`（节点文案硬编码 Continue）`Hit` |
| `.close_btn` `.close_btn.icon` `.close_btn.hit` | 3 | `Window/Generic Rounded Button Green/{Icon,Hit}` |

### 3.7 联盟成员选项弹窗 · `social.alliance.options.*`（38）

| 键 / 模式 | 数 | 说明 |
| --- | ---: | --- |
| `.root` `.dark` `.background_hit` `.background` `.name` `.buttons` | 6 | `AllianceMemberOptionsPopup.LastOpened.transform`（`Member Options Panel`）；`Menu Dark Background`；`BackgroundHit`；`bg`（九宫）；`Name`（Label）；`Buttons` |
| `.btn.{challenge,add_friend,profile,promote,demote,kick,quit,debug_add_skulls}` 及各自 `.image` `.text` `.hit` | 32 | 节点名逐字 `Challenge`、`Add as a friend`、`Profile`、`Promote`、`Demote`、`Kick`、`Quit`、`Debug Add Skulls`（最后这颗产品无条件隐藏）。显隐/文案由 `Apply()` 按 Role/IsSelf/IsFriend/Outrank 设 active；本表不替它过滤 |

### 3.8 通用确认/提示弹窗 · `social.popup.*`（26）

| 键 / 模式 | 数 | 说明 |
| --- | ---: | --- |
| `.confirm.{root,dark,absorb_hit,window,background,mask,mask.fill,message,message_hit,buttons,primary.btn,primary.image,primary.text,secondary.btn,secondary.image,secondary.text}` | 16 | 当前打开的两钮 `PopUpGameWindow`（GO 名 `MessagePopupWindow2Buttons`）。`ButtonLeft`=主回调 primary（删除确认里是 DeleteFriendButton；Chat ShowConfirmation 里是 OK）；`ButtonRight`=次回调 secondary（Cancel）。`MessageText` 是实际已格式化正文，含对方名 |
| `.message.{root,dark,absorb_hit,window,background,message,buttons,primary.btn,primary.image,primary.text}` | 10 | 当前打开的单钮 `PopUpGameWindow`（GO 名 `MessagePopupWindow`）：Add Friend 空/本人/已有好友 → 官方 InvalidName；不可解析/已好友 → CantFind。`Buttons/Generic UI Button` |

> 若 `PopUpGameWindow` 同时存在多扇，resolver 取 `WindowsManager.Instance.openWindows` 里最后打开的 active 且 `CurrentState==Open` 的那扇；取不到再用 `FindObjectsByType` 兜底。它不调 `WindowsManager.Get()`（可能会 EnsureHost 建对象）。

## 四、专用状态探针 `SocialRuntimeStateProbe`

### 4.1 门控与环境变量

| 环境变量 | 作用 |
| --- | --- |
| `WF_RUNTIME_DIR` | **唯一总开关**：未设置/空 ⇒ `Install()` 立即 false：不建 GameObject、不建目录、不写一行、不反射读取任何游戏字段。设置后输出目录 = 该目录（runner 已为 replica 设为 `<run>/`） |
| `WF_RUNTIME_STATE_INTERVAL` | 周期采样毫秒；缺省/非法 ⇒ 1000；`<=0` ⇒ 关周期只留触发；正数最小钳到 50。场景模板传 250 以便在写操作附近多留几拍状态 |

`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` 自动 `Install`；装一个 `DontDestroyOnLoad("~SocialRuntimeStatePump")`，`LateUpdate` 里 `Tick()`；`OnApplicationQuit`/`OnDestroy` flush 关闭。初始化失败只 `Debug.LogWarning` 并关掉探针，不影响游戏。

### 4.2 输出文件与触发

| 触发源 | 行为 |
| --- | --- |
| 安装 | 写 `meta`，随后立即写一份 `state reason="boot"`（此时 UI 可能还没建，字段多为 exists=false，正常） |
| 周期 | 每 `interval` ms 写 `state reason="periodic"`（无论是否变化；含 `changed_sections` 便于只看变化节） |
| `control.jsonl` 旁听 | 只读增量 tail 与 `ShellRuntimeProbe` 同一份控制文件。`marker name` ⇒ 写 `marker` 行 + 立即写 `state reason="marker:name"`；`snapshot name` ⇒ 立即 `state reason="snapshot:name"`；`watch_begin name` ⇒ `state reason="watch_begin:name"`；`watch_end [name]` ⇒ `state reason="watch_end[:name]"`；`ping` ⇒ `ack`；`stop` ⇒ `ack` 后 flush 并休眠。未知 cmd 忽略（由通用探针报 error）。**不写 control.jsonl、不改它的 seq/ack** |
| `state_request.txt` | 同目录可选文件；UTF-8 文本；每次内容与上次不同 ⇒ 每个非空行（trim、截 120 字）触发一次 `state reason="request:<行>"`。文件清空可复位；重复同一内容不再触发，需改动。适合人手动/外部脚本发「拍一张」 |
| 异常 | 读某节抛异常 ⇒ 该节写 `{"_error":"类型: 消息"}`、state 行带 `errors[]`，并写一条 `kind:"error"`（同 section+type+message 只写一次避免刷屏）；Tick 整体异常同样写 `error`。默认全静默时不会走到这里 |

输出文件每次 Install 以新建/截断方式打开，UTF-8 无 BOM、LF、`AutoFlush=true`。**独立于 `runtime_trace.jsonl`**：`wf_runtime_diff.py` 现在不读它，后续主代理可在 runner/diff 侧加适配读取（见 §八）。

### 4.3 行 schema（`wf-domain-state/1`）

示意（⛔ 合成样例，不是实测数据；实际行是单行 JSON）：

```json
{"kind":"meta","schema":"wf-domain-state/1","domain":"social","side":"replica","probe":"SocialRuntimeStateProbe/1","probe_version":1,"unity":"…","platform":"…","is_editor":false,"interval_ms":250,"control_file":"control.jsonl","request_file":"state_request.txt","output_file":"domain_state_social.jsonl","state_request_rule":"…","utc":"…","utc_ms":0,"started_t_ms":0.0,"started_app_time_s":0.0,"frame":0}
{"kind":"marker","schema":"wf-domain-state/1","domain":"social","probe":"SocialRuntimeStateProbe/1","seq":1,"name":"friends_after_add","t_ms":1234.5,"app_time_s":1.234,"frame":80,"utc_ms":0}
{"kind":"state","schema":"wf-domain-state/1","domain":"social","side":"replica","probe":"SocialRuntimeStateProbe/1","seq":2,"reason":"marker:friends_after_add","t_ms":1234.5,"app_time_s":1.234,"frame":80,"utc_ms":0,"state_hash":"0123456789abcdef","changed_sections":["friends","friends_tab"],"data":{"storage":{},"friends":{},"…":{},"popup":{"exists":false}}}
{"kind":"ack","schema":"wf-domain-state/1","domain":"social","probe":"SocialRuntimeStateProbe/1","cmd":"ping","seq":3,"t_ms":1300.0,"frame":82,"utc_ms":0}
{"kind":"error","schema":"wf-domain-state/1","domain":"social","probe":"SocialRuntimeStateProbe/1","section":"friends","error_type":"MissingReferenceException","message":"…","t_ms":1400.0,"frame":88,"utc_ms":0}
```

- `state.state_hash`：对 `Json(data)` 的 UTF-8 做 FNV-1a 64（初始偏移 14695981039346656037、素数 1099511628211），16 位小写 hex。`data` 为确定性有序对象（本节所有字典都按固定插入序或键序输出），稳定态重复采样 hash 应不变。**`t_ms`/`frame`/`utc_ms` 等时钟在 data 之外**，不参与 hash。
- `changed_sections`：与上一份已写出的 state 比，各顶层节的序列化哈希变化列表；首份 state 为全部节。
- `errors`：仅当本次有节失败时出现（数组）；`error` 行已单独落盘，同错只一条。
- `reason` 取值：`boot`、`periodic`、`marker:<name>`、`snapshot:<name>`、`watch_begin:<name>`、`watch_end`、`watch_end:<name>`、`request:<line>`。
- 字段命名统一 snake_case；可空值写 JSON null；枚举写字符串名；浮点有限值 `R` 格式，NaN/Inf 写 null。

### 4.4 `data` 字段字典（16 个顶层节，按输出顺序）

#### 1) `storage`
- `save_center{override_root_set, root_dir, store_on, last_write_ok, last_write_error}`（均纯 getter）
- `social_store{loaded, last_save_ok, last_save_error, seed_enabled, mute_global, mute_alliance}`（后三反射私有静态字段）
- `alliance_store{loaded, last_persist_ok, disk_state_dto_present}`
- `disk_probe_note`：说明磁盘文件存在性/字节数/mtime/hash 由 runner 读盘（探针不读业务文件）

#### 2) `friends`
`loaded, last_save_ok, last_save_error, count, list[{name,id,status,online}]`
- `status`：原版 `ChatPlayerStatus` 0 Default / 1 Disconnected / 2 Away / 3 Connected；种子三档 3/2/1 + `online` bool。
- `list` 顺序 = `SocialData.Friends` 原表顺序（未排序；UI 行顺序是名称降序再 Connected 优先）。

#### 3) `blocked`
`loaded（_blockedLoaded）, count, player_ids[]`（反射 `ChatCache._blocked`，不触发懒加载）

#### 4) `challenge`
`pending_count, pending[{player_name,mode_key,player_first}], manager_state, target_player_name, target_mode_key, target_player_first`
- `manager_state` = DuelState 枚举名 Idle/ReceivedInvite/ReceivedInviteAlt/InviteSent/InviteSentAlt；`pending_count` 是 FriendsBadge 的真实数据源。

#### 5) `badges`
`provider_count, manager_notifications{TypeName:条目数}, friends_badge_count, alliances_badge_count, social_badge_count, challenge_match_count, live[]`
- `manager_notifications`：`UiBadgeNotificationManager.Notifications` 当前快照按 Type 名排序计数（未调 Refresh/Recount；这是运行时真实缓存值，可能落后于数据源直到产品自己 Refresh——`ChallengeData.AddPending` 等已接 Refresh）。
- `friends_badge_count`=键可赋给 FriendsBadge 的条目数；`alliances_badge_count`=AlliancesNotificationBadge；`social_badge_count`=SocialBadge 及其派生；`challenge_match_count`=ChallengeMatch。
- `live[]`：场景里全部 `UiBadgeNotification`（含 inactive）按路径排序：`path, active_self, active_in_hierarchy, current_count, current_alpha, target_fade, fading, show_counter, definitions[类型名]`。
- 「未读消息数」：Shell 社交没有这个字段（只可能有角标）；见 `chat.unread{available:false,reason}`，不编造。

#### 6) `chat`
`store_loaded, last_save_ok, last_save_error, messages{total, by_channel{}, by_type{}, list[]}, ban{...}, unread{available,reason}, panel{...}`
- `messages.list[i]`：`type, type_name, channel, sender, text, timestamp_ms, time_text, mine, player_id, translation_status, translated_text, loc_data, target_player, avatar_art, height`。`text` 为原始存储正文；`type_name` 是 17 个 ChatMessageType 名称（Message=50、Join=20、Leave=30、KickPlayer=60、Promoted=80、Demoted=90、Announcement=100、DeckShare=150…）。`time_text` 是存储的旧 Time 串（相对时间显示要按 TimestampMs 现算，显示文本以通用 snapshot 的 `Time` Label 为准）。
- `ban{local_muted_global, local_muted_alliance, chat_ban_provider_present, note}`：前两项反射 `SocialOfflineStore._muteGlobal/_muteAlliance`；第三项只报 `ChatPanel.ChatBanProvider` 是否被测试注入；**不调用该委托**。
- `panel`：见下节。
- `unread{available:false,reason}`。

#### 7) `previews`
- `main_menu{available, visible, tweening, container{exists, active_self, active_in_hierarchy, fill_amount, tint_alpha}, row0{exists, active_self, active_in_hierarchy, text}, row1{…}, icon{exists, active_self, scale_x, scale_y}}`
  - 来自 `MainMenuRuntime.InstanceOrFind()` 的公开 `ChatPreviewVisible/ChatPreviewTweening` + 私有字段 `_chatPreviewContainer/_chatPreviewRow1/_chatPreviewRow2/_chatPreviewIcon` 的只读值。`row.text` 是 Label.Text 原始富文本（形如 `<color=#00FF20>Sender:</color> Message`）。`fill_amount` 即原版 Image.fillAmount 对应物；`tweening` 为真时数值在过渡中，稳定态采对照。
- `alliance_tab{available, member_variant_active, visible, preview_count, row0{…}, row1{…}}`
  - 来自 `SocialWindow.LastOpened.PageAlliances.Member` 的 `ChatPreviewVisible`、`AllianceChannelPreviewCount` 与私有 `_previewRow1/_previewRow2`。`preview_count` 为参与预览的联盟消息数（0/1/2）；只有 Alliance 频道消息会进这两行。

#### 8) `chat.panel`（`chat.panel` 内层）
`exists, name, state, is_open, active_self, active_in_hierarchy, active_channels[], current_channel, current_channel_type, starting_channel_pending, built_messages, current_tab, current_tab_view, current_tab_view_name, tab_buttons{current_type, current_visual_index, option_count, options[{index, type, button_present, interactable, selected_by_visual_index}]}, tabs[{class, name, channel, type, active_self, active_in_hierarchy, built_rows, built_time_labels, content_bottom, is_sliding, slide_progress}], send_button_present, send_button_interactable, input_hint_text, ban_provider_present, effective_banned_current, input{exists, active_in_hierarchy, value, editing, text_label_text, placeholder_label_text}, options_panel_active, options_for, options_add_friend_interactable, options_add_friend_present`
- `active_channels`：`_activeChannels`（Global 恒在；Alliance 仅 `FeatureChecker.Alliances && !string.IsNullOrEmpty(SocialData.AllianceName)`）。
- `tab_buttons.current_visual_index`：当前高亮槽位（-1 无）；`options[].interactable` 是 WindowButton.Interactable。
- `tabs[]`：当前窗建出的 ChatTab 列表（未入盟 1 个，已入盟 2 个），`built_rows/built_time_labels/content_bottom` 从 ChatTab 公开值读；`is_sliding/slide_progress` 可观察新消息上滑补间是否在跑（如需逐帧曲线用通用 watch）。
- `send_button_interactable`：`_sendBtn.Interactable` 实际值；`input_hint_text`：`_inputHint.Text` 实际显示（未禁言=官方 TypeMessage；禁言=ChatBanned 官方文案）；`ban_provider_present`；`effective_banned_current`：仅当没有注入 provider 时按当前频道返回本地 mute bool，有 provider 时为 null（原因：不调用任意委托；看上面实际按钮/提示/editing 就够）。
- `input`：当前 win 的 `TextInputField`（路径 `Holder/Chat/Enter Text/InputField (TMP)`）的 `Value/Editing/TextLabel.Text/PlaceholderLabel.Text`。
- `options_panel_active`：`OptionsPanel.activeInHierarchy`；`options_for`：`OptionsFor` 消息的 `sender/player_id/text/type/channel` 或 null；`options_add_friend_interactable`：`_optAddFriend.Interactable`（已是好友会置灰）。

#### 9) `alliance`
`loaded, last_persist_ok, is_member, name, my_role_id, self_role_id, self_role, alliance_trophies_header_count, member_cap, current_season, channel_message_count, snapshot, ui_backing{invitations[], open_alliances[], members[]}, trophies{has_defs, default_defs_auto_installed, count, list[]}`
- `snapshot`：反射私有静态 `SocialData._allianceStateDto` 的原始状态（未载入则 null）：`{schema, current:Group|null, catalog:[Group], invited:[Group]}`。
  - `Group`：`id, name, desc, region, privacy, rating, draft_rating, badge_id, badge_tier, member_max, season, last_activity_ms, member_count, members[{id, name, role, role_id, online, status, is_player, avatar_art, rating, season, draft_rating, ranked_rating}]`。
- `ui_backing`：UI 实际读的 `SocialData.Invitations / OpenAlliances / Members` 三张表的原始顺序：
  - `invitations[{name, region, members, member_max, rating, badge_id, badge_tier}]`
  - `open_alliances[{id, name, region, rating, members, member_max, privacy, badge_id, badge_tier, description, draft_rating, last_activity_ms}]`
  - `members[{index, id, name, role, role_id, online, status, is_player, rating, season, draft_rating, ranked_rating, avatar_art}]`
  - 注意：UI 显示成员时按 Rating 降序重排并重编行号；本字段保留数据表原顺序与原始 `index`。可见行顺序请用通用 snapshot 的 `row.name` 行族。
- `trophies.list[i]`：`id, title_term, desc_term, milestone_targets[], reward_badge_id, keep_points_on_leave, hide_if_not_achieved, dont_show_progress, is_featured, state{group_score, saved_tier, player_score}, current_tier, visible`。`visible` 用公开纯函数 `IsVisible` 计算，未使用会写 `_warnedDefs` 的 `VisibleCountOrMinusOne`。默认新档入盟后应安装 1 份 `Default_Trophy`（`has_defs=true,default_defs_auto_installed=true`）。

#### 10) `windows`
`available, current_window, popup_window, open_count, open_windows[]`；窗口简报 `{class, name, state, active_self, active_in_hierarchy, window_type}`。`WindowsManager.Instance` 为 null ⇒ `{available:false}`（不 Get() 造宿主）。

#### 11) `social_window`
`exists, name, state, is_open, active_self, active_in_hierarchy, tab_buttons{…同 chat}, current_tab, current_tab_view, tabs[{class,name,type,active_self,active_in_hierarchy}], page_alliances_exists, page_alliances_active, page_friends_exists, page_friends_active, alliances_branch, page_badges[{index, active_self, tint_alpha, notification_present, notification_count, notification_alpha, notification_target}]`
- `alliances_branch`：`none / search / member`（由两子分支实际 activeInHierarchy 判定）。
- `page_badges`：`SocialWindow.Badges` 两枚 `Badge Highlight` 的 ImageQuad tint alpha 与挂载的 UiBadgeNotification 实时 CurrentCount/CurrentAlpha/TargetFade（Alliances 键邀请角标、Friends 键待处理挑战角标）。

#### 12) `alliances_search`
`exists, active_self, active_in_hierarchy, on_create_tab, showing_details, join_view_active, create_view_active, details_view_active, search_input, create_name_input, create_desc_input, create_language_dropdown, create_privacy_dropdown, last_create_name, last_create_desc, last_create_language, last_create_privacy, join_refusals, last_join_alliance, last_join_source, server_refusals, last_server_action, last_server_subject, last_server_source, detail_binding`
- `*_input` = `{exists, active_in_hierarchy, value, editing, text_label_text, placeholder_label_text}`；`*_dropdown` = `{exists, value, is_open, node_active, check_shown_row}`。
- `detail_binding`（搜索态只读详情）：`{variant, viewing_key, editing, shown_present, name_text, alliance_rating_text, draft_rating_text, region_text, desc_text, members_text}` 或 null。

#### 13) `alliance_member`
`exists, active_self, active_in_hierarchy, on_trophy_tab, selected_trophy, general_view_active, trophies_view_active, chat_preview_visible, alliance_channel_preview_count, trophy_header_text, trophy_count_text, general_binding`
- `general_binding`：`variant, viewing_key, editing, last_edit_error, shown(Group|null), name_text, alliance_rating_text, draft_rating_text, region_text, desc_text, members_text, edit_chrome`
- `edit_chrome`：`languages_active, privacy_active, edit_active, confirm_active, cancel_active, region_active, desc_input{…}, language_dropdown{…}, privacy_dropdown{…}`（active 是 Transform.gameObject.activeSelf 实际值；`edit_active` 仅 role>=2 且非编辑态为真；进入编辑后 languages/privacy/confirm/cancel/desc_input 显示、region/edit 隐藏）。
- `shown` 是绑定层实际展示的 Group 克隆（与原始 snapshot 可比对）；`_trophyNameLabel/_trophyCountLabel` 实际文本。

#### 14) `friends_tab`
`exists, active_self, active_in_hierarchy, built_rows, search_input{…}, last_add_friend_name, last_add_friend_notice, last_duel_name`
- `built_rows` 是实际建出的可见行数；`last_add_friend_name` 是最近一次 Add 点击 Trim 后的名字；`last_add_friend_notice` 是上次校验/成功说明；`last_duel_name` 是 Instant duel 读到的原值（不 Trim）。

#### 15) `duel`
`exists, name, state, is_open, active_self, active_in_hierarchy, opponent_name, player_id, message_text, skirmish{node_exists, active_self, active_in_hierarchy, interactable, soft_disabled, text, icon_active_self}, classic{同上}`
- `message_text` = MessageLabel.Text 实际正文；`skirmish/classic` 从 LastOpened.SkirmishHit/ClassicHit 的 parent 取节点 active 与 WindowButton.Interactable/SoftDisabled，按钮文案取子 Label.Text。Classic 节点可能 activeSelf=false（产品 const）；Skirmish 看活动闸。观察不判功能对错。

#### 16) `member_options`
`exists, name, state, is_open, active_self, active_in_hierarchy, has_data, view{name, id, role, role_name, is_self, is_friend, same_group, my_role, outrank}, buttons[{key, node_name, node_exists, visible, active_in_hierarchy, text}], last_confirmation_text, name_label_text, anchor_present`
- `view` 即 `LastOpened.View`（MemberView）；`buttons` 8 颗按产品顺序，`visible` 是节点 activeSelf 实际值；`text` 是 BtnText(i).Text 实际本地化文案。

#### 17) `popup`（实际打开的 `PopUpGameWindow`，含两钮确认与单钮提示）
`exists, name, prefab_name, two_buttons, has_secondary, state, active_self, active_in_hierarchy, message_key, primary_key, secondary_key, message_text, primary_text, secondary_text, primary_visible, secondary_visible`
- `message_text/primary_text/secondary_text` 为实际显示的本地化文本；`*_key` 为传入词条/格式化文本（ChatPanel.ShowConfirmation 传的是已格式化正文，可能是长文本而非词条键——以 `*_text` 实际显示为准）。`primary_visible/secondary_visible` 节点 active 实际值。无弹窗时 `{exists:false}`。

### 4.5 只读红线（实现里刻意绕开的「看起来只读其实会写」）

| 风险 API | 实际副作用 | 探针做法 |
| --- | --- | --- |
| `SocialOfflineStore.IsChannelMuted(ch)` | 内部 `EnsureLoaded()`；未载入会播种并 Persist 落盘 | 反射 `_muteGlobal/_muteAlliance` |
| `SocialData.AllianceSnapshotForTest()` / `AllianceIsMember` / `AllianceCurrentGroupSnapshot()` | 未载入会 `EnsureAllianceLoaded()`；可能播种并写 `AllianceState` | 仅当 `AllianceLoaded` 读原始私有 DTO；`is_member` 由 DTO.Current 与 AllianceName 推导 |
| `ChatCache.BlockedPlayers` / `CheckBlockedList` | `EnsureBlockedLoaded()` 读盘并置标记 | 反射 `_blocked/_blockedLoaded` |
| `AllianceTrophyModel.VisibleCountOrMinusOne` | 无定义时写 `_warnedDefs` 并发日志 | 只读 `Defs/StateOf/CurrentTier/IsVisible` 自己算 |
| `SocialData.Text(msg)` | DeckShare 会解析卡组串、缺键会告警 | 只输出原始 `Text/LocData/...`，显示文本用通用 snapshot 读 Label |
| `ChatBanProvider(ch)` | 任意注入委托可能有副作用 | 只报存在与否，不调用 |
| `WindowsManager.Get()` / `EnsureHost` | 没有时新建管理器对象 | 只读 `WindowsManager.Instance` 字段，null 即 available:false |
| `Label.WorldW/CharacterCount/FontMaterialNow`、TMP getter | 可能触发布局/实例化材质 | `Label.Text`（纯返回 `_text`）与少量已缓存的纯属性；不调 ForceMeshUpdate |
| `MainMenuRuntime.InstanceOrFind()` | 仅当静态 Instance 为 null 时 FindFirstObjectByType，不建对象 | 可用于读预览状态 |
| 各种 `*ForTest` 写口/Reset/Reload/Ensure/Refresh/Recount/TryPost/AddFriend/BlockPlayer/RemoveFriend… | 改内存或落盘 | 探针零调用；只读普通字段/纯 getter |

反射字段清单（私有）：`SocialOfflineStore._muteGlobal/_muteAlliance/_seedEnabled`、`ChatCache._blocked/_blockedLoaded`、`SocialData._allianceStateDto`、`MainMenuRuntime._chatPreviewRow1/_chatPreviewRow2/_chatPreviewContainer/_chatPreviewIcon`、`AllianceMemberTab._previewRow1/_previewRow2/_trophyNameLabel/_trophyCountLabel`、`ChatPanel._sendBtn/_inputHint/_optAddFriend`、`PopUpGameWindow._primaryNode/_secondaryNode`。字段改名时对应节会 `_error` + `error` 行暴露，不会静默假值。

## 五、原版可采 / 不可采清单（据取证 D 报告，未重新实跑）

| 面 | 原版离线客户端（mod+fake） | 复刻 | 允许结论 |
| --- | --- | --- | --- |
| 主菜单/社交窗壳、Alliances 未入盟静态页、Friends 空/静态壳、Create 表单、Duel 弹窗静态外观（不点模式钮） | 🟡可新采只读（未改 UI 壳；数据 fake；游客态入口被 NavSocialProbe 隐藏，需登录档） | L2 Player 待以后跑 | oracle L3；样式/骨架可参考，数据内容不可当 vanilla；非 L4 |
| 原版好友行多状态/邀请行/开放目录多行 | 需 fake server/云端 relay 注入，非 vanilla 数据；RUN1 只有一行 `qwe`、好友空 | L2 合成种子 | 至多 oracle L3(mod)；⛔ 不比对数据值 |
| 已入盟 MemberVariant / General / Edit / 成员选项 / 奖杯页 | 原版运行未采到且数据矛盾；状态在服务器/fake 夹具 | L2 本地权威 | oracle 缺；复刻 L2 + 原版静态规范 |
| vanilla 聊天（ChatPreview/ChatPanel/频道/消息行/未读/禁言/翻译/DeckShare） | ⛔ ChatBanProbe 默认封 `IsBannedFromChat/OpenChat/…`；顶部信封被离线收件箱替代；ChatProbe 是被禁的 mod 模拟非 vanilla | L2 本地模拟 | ⛔ 不得写「原版聊天运行通过」；只静态规范 + 复刻 L2；`social.chat.oracle_entry_unavailable.json` 仅留证不可采 |
| 好友 Add/Remove 远端、按名查人 GetPlayerIdByName、他人资料 | ⛔ PlayFab 已关（空态或本地 relay 自设计） | L2 | 复刻 L2；原版仅静态/官方词条 |
| 邀请接受/拒绝、加入 Open、建盟、改盟、升降踢转交退盟、奖杯进度/系统消息 | ⛔ PlayFab Groups/CloudScript 已关；离线 mod 的云端联盟是自设计 | L2 本地权威 | 复刻 L2；规则里 🔶 自定部分单列，不称原版一致 |
| 挑战发邀约/等待/撤回/收到远端挑战/接受开局 | ⛔ Photon 私聊/在线状态已关；复刻 DuelPopup.OnMode 目前只日志（DU-03 产品缺口） | 仅能观察静态弹窗/本地状态 | 探针只读事实；不修功能、不把只日志记通过 |
| 真实在线 presence（好友/成员在线点变化） | ⛔ 无服务 | 本地三态种子/测试口 | 仅记录值；原版不可对拍 |

## 六、场景模板 `wf_runtime/scenarios/social/`

全部 `version:1`、`domain:"D-social"`、`locale:"zh"`、`calibrated:false`；runner 对未校准模板非 `--dry-run` 会拒绝。所有 `click_xy.xy=[0,0]` 是**占位**，每个点击带 `_calibrate` 说明要校准的目标；真键盘输入已写逐字符 `op:"key"`。`env` 统一传 `WF_RUNTIME_STATE_INTERVAL=250`。写操作快照步骤每个都带 `targets_by_side.replica`（`SocialProbeMap` 语义键字符串）；原版可采快照带 `targets_by_side.oracle` 候选对象（`key/path/name/mode`，部分用 `textContains/nameContains`，全为待校准候选）。

**runner 现状**：不支持顶层 `steps_by_side`（`resolved_scenario` 会用原始 `steps` 覆盖），所以每份文件只有一份 `steps`。写场景标 `_allowed_sides:["replica"]`，是给人/后续 runner 的纪律，当前 runner 不读该字段；**不要对写场景用 `--side oracle` 或 `--side both`**。原版可采的只读模板为 S1、S5、S6（`_allowed_sides` 含 oracle）。S2/S4 的只读首次快照仍保留 oracle 候选选择器供校准参考。

| 文件 | 只读? | 允许侧 | steps 数 | markers / snapshots | 证据计划 |
| --- | --- | --- | ---: | --- | --- |
| `social.alliances.unmember_or_member.json` | 只读 | oracle、replica | 18 | 3 markers：`menu_ready` `alliances_state` `friends_state`；3 snapshots 同名 | oracle L3（壳/候选）/ replica L2；合成种子只作功能观察 |
| `social.friends.add_delete.json` | 写（隔离档） | replica | 61 | 8 markers：`friends_before` `friends_invalid_name` `friends_name_typed` `friends_after_add` `friends_delete_confirm` `friends_delete_cancelled` `friends_delete_confirm_again` `friends_after_delete`；6 snapshots：`friends_before` `friends_invalid_name` `friends_after_add` `friends_delete_confirm` `friends_delete_cancelled` `friends_after_delete` | replica L2 🔶本地模拟；oracle 写路径 ⛔ |
| `social.chat.send_block_mute.json` | 写（隔离档；末段需夹具） | replica | 64 | 10 markers：`menu_before_chat` `chat_open_global` `chat_input_typed` `chat_after_send` `chat_options_open` `chat_block_confirm` `chat_after_block` `chat_closed_after_block` `chat_before_mute` `chat_mute_injected_marker_only`；9 snapshots：`menu_chatpreview_before` `chat_open_global` `chat_after_send` `chat_options_open` `chat_block_confirm` `chat_after_block` `menu_chatpreview_after_block` `chat_before_mute` `chat_mute_global` | replica L2 🔶本地模拟；vanilla 聊天 ⛔ 不可采 |
| `social.alliance.join_members.json` | 写（隔离档） | replica | 32 | 5 markers：`alliances_unmember_before` `alliance_joined_open` `member_options_open` `member_options_closed` `alliance_trophies_tab`；5 snapshots：`alliances_unmember_before` `alliance_member_general_after_join` `member_options_open` `after_member_options_closed` `alliance_trophies_tab` | replica L2 🔶本地权威；oracle ⛔ |
| `social.challenge_popup.json` | 只读（仅键入名字进内存/开静态弹窗/关闭） | oracle、replica | 34 | 4 markers：`friends_before_duel` `friends_duel_name_typed` `duel_popup_open` `duel_popup_closed`；4 snapshots | oracle L3（不点模式钮）/ replica L2 |
| `social.chat.oracle_entry_unavailable.json` | 只读 | oracle | 12 | 2 markers：`chat_oracle_probe` `chat_entry_clicked_oracle_expect_inbox`；2 snapshots oracle-only | oracle-only L3(mod) 留证 `unavailable_modded`，⛔ 不入 golden、不 L4 |

### 6.1 各场景要点

1. **S1 `social.alliances.unmember_or_member.json`**：主菜单稳定 → snapshot `menu_chatpreview`（6 个 preview 键，看种子后两行是否显示、Container fill、行文本）→ 点 SOCIAL → `alliances_state`（全部 `social.window.*` 20 键 + 全部 `social.alliances.*` 102 键 + 6 个 member 分支键，共 128 键；新档为未入盟 Search 分支，Member 节点存在但 inactive）→ 点 Friends → `friends_state`（`social.window.*` Friends 相关 + 全部 `social.friends.*` 38 键，共 44 键）。虽名 `unmember_or_member`，只读不改成员态；若在已入盟档跑，同一批键会读到 Member 分支 active（但 `social.alliances.*` 隐藏分支仍在、值可能停在旧态），未入盟数据以隔离新档为准。oracle 候选只覆盖壳/未入盟静态部分。
2. **S2 `social.friends.add_delete.json`**：打开 Friends → `friends_before`（fresh：3 行 Vesper/Kestrel/Bram）→ 聚焦搜索框 → 空输入点 Add Friend → `friends_invalid_name`（单钮 popup message_text=官方 InvalidName；好友仍 3）→ 点单钮 OK 关闭 → 重新聚焦输入框 → 真键逐字符敲 `probeone` → `friends_name_typed` → 点 Add Friend（本地权威 AddFriendByName）→ `friends_after_add`（4 行；新好友 Status=1 Off、id `offline-local-<hash>`、落盘 FriendsData）→ 点第 1 行 Vesper 的 Delete → `friends_delete_confirm`（两钮 popup：正文含 Vesper；左确认/右取消）→ 点 ButtonRight 取消 → `friends_delete_cancelled`（仍 4 行）→ 再点 Vesper Delete → 点 ButtonLeft 确认 → `friends_after_delete`（3 行，Vesper 消失，probeone 留存）。`expectations_after` 写在 JSON 里仅作以后观测对照草案，不是运行结果。
3. **S3 `social.chat.send_block_mute.json`**：主菜单 `menu_chatpreview_before`（合成 2 条 Global 应点亮预览）→ 点 ChatPreview 的 ChatHit 开 ChatPanel(Global) → `chat_open_global`（67 个 `social.chat.*` 键中除 Alliance 专属 7 键与 2 个条件节点外的全部节点）→ 点输入框 → 敲 `ping` → `chat_input_typed`（state.input.value=ping、hint=TypeMessage、send 可点）→ Enter → `chat_after_send`（messages.total 3；末条 mine=true Sender=本机名 text=ping；built_messages 3；最后行 Player Header；预览刷新）→ 点 Vesper 行头像 `Profile border/Hit` → `chat_options_open`（OptionsPanel active；Name=Vesper；Add friend 可点）→ 点 `Block` → `chat_block_confirm`（两钮 popup：正文含 Vesper，左 OK/右 Cancel）→ 点 ButtonLeft → `chat_after_block`（BlockedPlayers 含 offline-sample-vesper；Vesper 消息被移除并过滤；Global 条数下降；OptionsPanel 收起、OptionsFor null）→ ESC 关窗 → `menu_chatpreview_after_block`（预览只剩未被屏蔽的最后两条）→ 再点 ChatPreview 开窗 → `chat_before_mute` →（**条件段**：`chat_mute_injected_marker_only` 只是 marker，不执行注入）→ `chat_mute_global`。禁言段说明：产品只有 Editor 自检调用 `SocialOfflineStore.SetChannelMuted(0,true)`，Player 无 UI 入口、runner 不能调 C#；需主代理以后提供隔离档夹具/开关，在 `chat_before_mute` 之后注入再继续；若没注入，`chat_mute_global` 只能当「未禁言基线」，不得记禁言 PASS/FAIL。新档未入盟只有 Global 一个频道，所以「禁 Global 后 Alliance 仍可发」不在本模板内（需已入盟隔离档另跑）。屏蔽/加好友/禁言的跨进程重启持久化不在同一场景内（另起进程同一隔离档再采对比）。
4. **S4 `social.alliance.join_members.json`**：打开 Alliances（fresh 未入盟）→ `alliances_unmember_before`（20 window 键 + 全部 102 `social.alliances.*` = 122 键）→ 点开放目录行 Dawn Sentinels 的 Join（`Generic UI Button` 命中）→ `alliance_joined_open`（全部 90 `social.alliance.member.*` 键；预期 name=Dawn Sentinels、role Member(0)、成员含自己、Edit 隐藏、Alliance 频道多一条 Join 系统消息、ChatPreview 可能出现）→ 点成员行 0 → `member_options_open`（全部 38 `social.alliance.options.*` 键；MemberView 随所点行；新入盟为 Member 角色，对他人应只见 Challenge/Add as a friend/Profile，对自己见 Quit；Promote/Demote/Kick/TransferLeadership 隐藏）→ 点背景关闭 → `after_member_options_closed` → 点 Trophies 页签 → `alliance_trophies_tab`（全部 90 member 键；on_trophy_tab=true，至少 Default_Trophy 一格）。Admin/Leader 的 Edit 回填/Cancel/Confirm、Promote/Demote/Kick/TransferLeadership 的正向显隐需 Create 自建盟（Leader）或提升角色夹具，本模板未执行；键与状态字段已备好。
5. **S5 `social.challenge_popup.json`**：Social→Friends → `friends_before_duel`（静态 Friends 壳 + 输入/两图标钮 + 列表标题；不含行族）→ 点搜索框敲 `ghost` → `friends_duel_name_typed`（输入框 Text 显示；Instant duel 读原值不 Trim）→ 点 Instant duel Button 的 Hit → `duel_popup_open`（全部 23 `social.duel.*` 键 + state.duel：OpponentName=ghost、PlayerId=null、MessageText=ChallengeConfirmation 格式化含 ghost、两模式钮 active/interactable/soft_disabled/text 实际值）→ 点关闭钮 → `duel_after_close`（duel 节点 inactive；输入框仍 ghost）。不点 Skirmish/Classic（复刻只日志；原版走远端私聊）。
6. **S6 `social.chat.oracle_entry_unavailable.json`**（额外，oracle-only）：只读主菜单 ChatPreview 候选 + 点离线信封，记录「原版离线聊天入口被收件箱替代」的不可采处境，供以后报告写 ⛔ 而非假装 L3/L4。

### 6.2 预期对照草案（不是实测）

每个写场景 JSON 里 `expectations_after` 列了各 marker 处 state 探针应看到的逻辑值（例如 `friends.count 3→4→3`、`messages.total 2→3`、被 block 后 sender 消失、入盟后 `is_member=true / members +自己 / role=0`）。这些只是以后验收时的对照清单；校准坐标/等待时长后，实际以新采的 `domain_state_social.jsonl` 值为准，预期不符先分辨是探针读法、产品 bug、还是预期草案写错。

## 七、隔离档与运行安全

- 复刻真实 Player 的存档根是 `C:/warpforgesave/WarpforgeSave`（`SaveCenter.RootDir`）。`SaveCenter.OverrideRoot` 目前只被 Editor 注入；`PlayerBoot` 没有可用的存档根环境变量/命令行开关（取证 D 报告 §6.6）。本轮不允许改产品，所以**没有新增隔离开关**。
- 新档首启会播种并落盘：`FriendsData`（3 合成好友）、`_ours_SocialChat`（2 条合成 Global）、`_ours_SocialLocalState`、`BlockedPlayers`（既有键）、`AllianceState`（1 邀请 + 3 目录）。写场景会在真 Player 档根写这些键。
- 因此写场景（S2/S3/S4）运行前必须：① 备份整个存档根并记 hash；② 尽量用专门的隔离 Windows 用户/虚拟机/独立存档根（若主代理以后加 `WF_RUNTIME_SAVE_ROOT` 或别的隔离闸，优先用）；③ 结束后逐字节恢复并核 hash；④ 绝不在用户主力真档上直接跑。只读场景（S1/S5/S6）不改业务状态，但也建议记存档 hash 作为环境元数据；main menu 读档不写。
- 清档/重启持久化验证需另起进程再读同一隔离档；不在模板 steps 内自动做。S3 屏蔽后重启仍过滤、S2 删除后重启仍无 Vesper、S4 入盟后重启仍 Member、禁言重启保留，均属后续同一隔离档的跨进程阶段。
- runner 对未校准模板拒绝实跑；`--dry-run` 只读规划不启动进程、不写 run 目录（本轮仅用了 dry-run）。

## 八、未实现边界与后续接入

1. **未运行验证**：两 C# 文件只做 Roslyn 类型检查（最终 0/0 error）；场景只做 JSON/键集合静态核对与 `wf_runtime_run.py --side … --dry-run` 规划（允许侧共 9 次 dry-run 全部 rc0：S1/S5 各 oracle+replica、S2/S3/S4 各 replica、S6 oracle）。未重建 Player、未启动 Unity/Player/原版/假服务端，未采过任何真实 trace/state；所有预期都是草案。
2. **Typecheck 结果**：最终一次 `TMPDIR=/tmp/wfcheck_probe_social bash d:/4/Unity/工具/typecheck.sh` 输出「运行时错误数: 0」「编辑器错误数: 0」，`WFCheck.dll` 与 `WFCheckEditor.dll` 均已产出；本分域两文件无 error（中途并行施工的其他域文件曾短暂报错致 CS0006，收口后整体复跑已清零）。这只是 Roslyn 编译，不是 Editor 断言/Player 运行。无 `.meta`（未跑 Unity 导入，属正常）。
3. **语义键未经实采校准**：417 键按社交施工源码的真实节点名写，但运行时是否全部 resolved 未验证；条件节点（`extra_info`、评分零值隐藏但存在、`avatar_content` 空头像可能不建、`avatar_profile_hit` 仅他人行、`Debug Add Skulls` 恒隐、Trophies 格数仅 Default_Trophy 一格）可能 unresolved，这本身就是观测信号。`ui_backing.members` 原表序 vs UI 排序后的行族 `#n` 序不同，别混。
4. **原版候选选择器未校准**：oracle path/name/textContains 来自取证报告候选与原版 prefab 注释对象名，未在 ShellRuntimeOracleProbe 新采树上验证；写场景不能跑 oracle，原版可采仅 S1/S5/S6。
5. **S3 禁言段依赖夹具**：Player 无 UI 禁言入口；需以后提供隔离档夹具/开关。Provider 注入时 `effective_banned_current` 为 null（不调用委托），只能看实际 send 按钮 Interactable/hint/input editing。Alliance 频道在入盟后的非禁言可发、重启保持未在本模板执行。
6. **角色高阶路径无模板**：建盟成为 Leader 后的 Edit 回填/Cancel/Confirm、Promote/Demote/Kick/TransferLeadership、Leader 退出继任/解散、Admin/Leader 权限矩阵、真实成员多角色种子，探针键/状态字段已覆盖，但场景只做了「Open 未满行加入 → Member → 选项弹窗 → 奖杯页」。需要时可加 `social.alliance.create_edit_roles.json`。
7. **未覆盖的社交 UI 状态**：MessageToast 红条（缺卡组等）与 Toast 队列、对方资料窗空态 `PlayerProfileWindow.ViewedPlayer`、DeckShare 导入态、TrophyInfoPopup、Ack 调色等未做专用 state 字段；Chat Message 行 15 秒相对时间刷新/上滑 0.3s 曲线只可用通用 watch。`unread` 无数据源；聊天翻译三态、Report 上报、ShareDeckOnChat 都是产品缺口/不可达，探针不补。
8. **状态探针与 diff 尚未接线**：`domain_state_social.jsonl` 是独立 `wf-domain-state/1`，`wf_runtime_diff.py` 目前只认 `wf-runtime-trace/1`。后续主代理可让 runner 保留该文件并写一个轻薄适配/对比器：按 marker `reason=marker:<name>` 对齐双方 state，精确比 `data`（或选节）并单列 `errors`/null/缺失。oracle 侧没有同名状态探针（原版对象多在 mod/远端或结构不同），所以状态对拍实际主要用在 replica L2 的前后自证；双边样式仍靠通用 snapshot/watch 的 L3/L2。
9. **不承担的功能验证**：本件不验证也不修复好友挑战 DU-03/04/05、资料邀请入盟 AM-09、聊天翻译/上报/DeckShare 回调、离线的在线 presence 等已回交摘要里列出的缺口；以后动态验收若在这些点红，是产品缺口证据而非探针改行为。
10. **性能**：默认关闭零影响；开启后 `interval=250ms` 会每拍反射读列表/枚举全部 UiBadgeNotification 并写完整 state（消息最多数十字节到几十 KB）；只应在短场景采集时开启，验证完恢复环境。未实测开销；若追曲线/长期跑可把 `WF_RUNTIME_STATE_INTERVAL=0` 只用 marker/snapshot/request 触发。
