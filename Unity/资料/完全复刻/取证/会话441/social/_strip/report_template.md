# 会话441 · 社交域原版对照静态审计与恢复施工单

- 日期：2026-12-26。范围：D4 复刻外壳的社交域（好友、聊天、联盟、社交红点，以及相邻的联盟评分/资料入口）。
- 性质：**只读静态审计**。未跑游戏、Unity、构建、测试或 git；未改正本源码/数据。工作树含会话440未提交改动，原样未动。以下「一致」均指**静态代码/资产对齐**，不是实机 PASS。
- 判据优先级：原版 prefab / ilspy 反编译 / 官方13语言词条为硬判据；复刻源码为被审对象。`E:/warpforge` 的离线 mod 社交实现**未采用**，因为它不是 vanilla。
- 关联证据：`findings.tsv`（57 条，可筛选）、`loc_SocialMenu.tsv`、`loc_Social_details.tsv`、`loc_FriendsMenu.tsv`、`loc_MainMenu_Chat.tsv`、`loc_AlliancePanel.tsv`、`_strip/*.cs.txt`（仅去注释的只读派生物，行号与正本不同，引用一律回正本或原版）。

## 0. 结论先行

**不是「社交整体没做」，而是「视觉外壳复刻得很多，真实交互/数据层大多没接上」。** 本轮 57 条中：一致 16、偏离 16、缺失 13、自设计占位 7、仅静态壳 5。数量不加权；外壳壳体的「一致」占比高，不代表功能完整度同样高。

1. **最严重的是可达性**：新档 `SocialData.ChatMessages` 为空 → 主菜单 `ChatPreview` 按原版隐藏 → 唯一正常的预览点击入口不存在；联盟 `ChatPreview` 所在 MemberVariant 又永不激活。结果正常玩家从 UI 无法第一次打开聊天。原版靠线上 Global 消息把预览亮起来，离线必须补本地模拟消息源或明确改入口。
2. **联盟已入盟视图生产不可达**：`AlliancesTab.Setup()` 无条件 `Member.gameObject.SetActive(false)`，即使往 `SocialData` 注入联盟/成员也不切换。General、成员列表、编辑、成员菜单、奖杯整条家族因此只是被 Editor 断言直接实例化的静态壳。
3. **好友页三个行内按钮全是日志**；Add Friend 合法名也只写日志，无成功、无失败反馈。生产 Shell 无任何好友写入者，`SaveKeys.FriendsData` 预留却零引用。
4. **聊天本地回显可用，但只管本进程内存**：发送不清缓存/不落盘/不触发主菜单预览；屏蔽名单是少数真正落盘的状态；禁言 Provider 从未赋值，禁言文案还硬编码英文。聊天玩家菜单的 Challenge 把发送者替换成了 prefab 调试名 **`Everrookie2`**，是可复现的明确错误。
5. **联盟按钮全部止于日志或离线拒绝 Toast**：接受/忽略邀请、加入、建盟、改盟、角色升降、踢人、退出均不改状态。多处自行发明的英文确认框（降级/踢人/退出）并非原版；原版只有 Admin→Leader 的转交领导权确认。
6. **文案/权限级硬伤**可纯本地先修：聊天 `Profile` 实际有原版 Localize `PlayerProfile/Profile`，复刻注释判断错并固定印英文；Duel 的 `Skirmish`/`Classic` 原版走词条，复刻固定英文 `Skirmish`/`Continue`；General 的 Edit 权限判错 Member/Moderator；Practice 入站只刷新 `ChallengeMatch`，不刷新 `FriendsBadge`。
7. 会话440绿灯只证明旧断言过：如 `B102FRIEND_Assert.cs` 自己临时 `SocialData.Friends.Add(...)` 再还原，`MainMenuScene` 也大量注数据后测壳；它们没有证明生产可达、持久化或按钮结果。

---

## 1. 原版社交全景（vanilla）

### 1.1 入口与窗口关系

```text
主菜单左竖导航 SOCIAL（FeatureChecker: Alliances）
└─ SocialMenuWindow = prefab "Social Submenu Variant"（全屏、无关闭钮、ESC 关）
   ├─ Alliances（默认，受 FeatureChecker.Alliances 控；另一键 Friends 不受控）
   │  ├─ 未入盟 AllianceNotMemberVariant
   │  │  ├─ Alliance Header Buttons：Join / Create
   │  │  ├─ JoinAllianceMenu（列表 + 邀请，RecyclableScrollRect）
   │  │  └─ CreateAllianceMenu（名称/描述/价格/语言/隐私）
   │  └─ 已入盟 AllianceMemberVariant
   │     ├─ Info（实际词条 Settings/General/Title）→ AllianceView + AllianceMemberList
   │     ├─ Trophies（SocialMenu/Alliances/Trophies）→ AllianceTrophiesView
   │     └─ ChatPreview(channelType=1 Alliance) ──┐
   ├─ Friends → FriendsTab（搜索添加 / 即时对战 / 好友网格） │
   └─ 行内 Challenge / Instant duel ───────────────┤
主菜单右上 ChatPreview(channelType=0 Global) ─────┤→ ChatPanel（Global；已入盟另加联盟频道）
聊天/成员头像弹出的玩家菜单 Challenge ─────────────┘→ DuelPopupWindow = MessagePopupWindowDuel
好友行 Show Profile / 聊天选项 Profile / 成员选项 Profile → PlayerProfileMenu（对方资料）
成员行单击 → AllianceMemberOptionsPopup（Challenge/Add/Profile/Promote/Demote/Kick/Quit）
```

| 窗口/组件 | 原版类型/关键字段 | 数据来源（vanilla） |
|---|---|---|
| `Social Submenu Variant` / `SocialMenuWindow` | 全屏、Canvas、closeOnESC=1、updateNavPanel=1、extraScaleSmallScreen=1；左键列宽165、每键165×180、padTop120；角标中心相对键心 −47.9px（像素 y 向下） | `PlayerDataManager.friendsData`、`AlliancesManager/AlliancesController`、`ChatGlobalManager`。prefab 为 `d:/2/tools/assetripper_out/ExportedProject/Assets/Social Submenu Variant.prefab`；旧结构证据 `Unity/资料/普查产出_0927/社交_联盟与好友页.md` §A–§B。 |
| `ChatPanel` | Popup、Canvas、closeOnESC=1；压暗 alpha .518 点外关；`Tab Buttons` 为 VerticalLayoutGroup+ToggleGroup，模板 `Orange Tab Toggle` inactive，运行时 `SetupTabs` 每订阅频道克隆一键/一 ChatTab | `SingletonInitializableBehaviour<ChatGlobalManager>`：Photon Chat。证据 `ChatPanel.cs`、`ChatGlobalManager.cs`、`ChatPreview.cs`、旧调查 `普查产出_0927/聊天窗与挑战弹窗.md`。 |
| `MessagePopupWindowDuel` | Popup；文案 `MainMenu/Chat/ChallengeConfirmation` 填对手名；两模式按钮按当前 LiveOps 活动显示，缺对应卡组则软禁用；点后 `ChallengeManager.StartChallengeWithUser(name,id,playFirst:true,event)` | `LiveOpsManager.GetHandler<GameModes>().GetActiveEvent<IFastModeEvent>()` / `RankedV3Event`；PlayFab 在线检查、私聊邀约、匹配。 |
| `AllianceMemberOptionsPopup` | 7 个业务钮+仅调试 DEBUG_ADDSKULLS；按角色/本人/好友决定显隐；锚到被点成员行 | PlayFab Groups 的 GroupMember、好友表、`AlliancesManager`、`ChallengeManager`。 |
| `PlayerProfileMenu` | 对方公开档案（由 id 拉取）；社交三处入口都传对方 id | PlayFab 在线玩家数据/档案；原版 `FriendUIElementWarpforge.ClickProfile`、`ChatPlayerOptionsPanel.ShowProfile`、`AllianceMemberOptionsPopup.OnViewProfileClicked`。 |

### 1.2 Alliances 页：控件树、数据与每个动作

**未入盟分支**（prefab 默认激活，根矩形约 332.17,70.90→1919.50,1080.02）：

```text
AllianceNotMemberVariant
├─ Alliance Header Buttons
│  ├─ Divisor line（40k_Separator_Fade_Sides_Horizontal，tint .875/.552/.286）
│  ├─ Generic Tab UI Button Search：Button Text "Join" → SocialMenu/Alliances/Join；On=40K_tab_button/tint(1,.631,0)
│  └─ Generic Tab UI Button Create："Create" → SocialMenu/Alliances/Create；Off=40K_tab_button_overwindow
├─ List View（JoinAllianceMenu）
│  ├─ Search Field：40k InputFieldBackground tint(.0627,0,0)、Placeholder=MenuDeck/HUD/SearchFilter（Search/搜索）
│  ├─ Generic Round Button Variant（40k_general_bt_yellow + 40k_icon_search）
│  └─ List Area
│     ├─ Invitations（Title="Alliances invitations:" → SocialMenu/Alliances/Invitations；List 内运行期行 Invitation List Entry）
│     │   └─ BadgeDrawer / Title / Region / Members: / x/y / Ranking: / 图标 / Ranking Value / Join / Reject(Dismiss) / Info 命中
│     └─ Open Alliances（Title="Open alliances:"；Viewport→List 虚拟化行 Entry）
│         └─ BadgeDrawer / Title / Region / Members: / x/y / Ranking: / 图标 / Rating / Generic UI Button(Join或Private) / Info 命中
├─ Create Alliance View（CreateAllianceMenu）
│  ├─ Name input title / Name Input（TextInputField）
│  ├─ Desc input title / Desc Input
│  ├─ Create Alliance Text + Price Display Button（crystal 图标 + 数字；prefab 样例 1000；底部实际来自 AlliancesConfig.createAlliancePrice）
│  └─ Select Language / LanguagesDropdown；Select Privacy / Privacy Dropdown（运行期 TMP_Dropdown）
└─ GeneralDetails（未入盟时的 AllianceView 搜索态；默认关，点行后显示；底栏 Join 变 Back）
```

- 原版 `AlliancesTab.ToFocus/Refresh` 以 `controller.CurrentPlayerCache != null` 二选一激活分支；`Start` 订阅 `AllianceSearchTab.OnRefreshWindow → Refresh`。已入盟时关 Search、开 Member 并 `Initialize`。
- `JoinAllianceMenu.Initialize/FillOpenAlliances`：先 `FetchGroupInvitations`；邀请列表仅在非空时显示，过滤到有效成员>0；点搜索调 `AlliancesManager.GetGroupList(filter)`；回调过滤 MemberCount>0，有查询串时再按 `a.name.Contains(q, OrdinalIgnoreCase)`。空列表没有自造空态文案，只有标题/留白。
- 控制器全量排序：`OrderBy(IsFull)`（未满在前）→ `ThenByDescending(lastActivity 的日期)` → `ThenByDescending(rating)` → `ThenBy(memberCount)`。`lastActivity` 在排序键里转成 **日期**，不是完整时刻。见 `AlliancesController.cs:424-515,565-655` 及 lambda `:105-218`。
- 行：`AllianceListEntry.Initialize` 填 name、`Language/{region}`、`members/max`（AlliancesConfig.maxMemberCount）、评分、`GroupBadge`；按钮只在 `privacy==Open && memberCount<max` 可点，`privacy==Private` 时字面换 `Privacy/Private`。邀请行类似，满员禁 Join；`HandleJoin→AcceptInvitation`，`TryJoin→JoinGroup`（控制器再拒非 Open），`HandleDismiss→RejectInvitation`，`Info` 回调显示详情。见 `AllianceListEntry.cs:206-311`、`AllianceInvitationEntry.cs:289-416`。
- `AlliancesConfig`：`maxMemberCount` 默认 20、`createAlliancePrice`、`trophies`。`CreateAllianceMenu.Initialize` 用配置初始化价格按钮、用 `GameStaticData.GroupLanguages` 填语言、用 `GroupPrivacy` 枚举填隐私；提交把 name/desc/privacy/region/badge/minElo 交 `CreateGroup`→CloudHandle.CreateGroup(1068)，成功控制器 `SetCurrentGroupCached(newGroup)` 并回调。**实际配置价格、扣款细则服务端侧，本轮未取到数值。**
- 原版网络动作枚举：CreateGroup 1068、JoinGroup 1069、FetchGroups 1070、KickGroupMember 1072、ExitCurrentGroup 1073、ChangeGroupMemberRole 1074、FetchGroupInvitations 1075、AcceptGroupInvitation 1076、RejectGroupInvitation 1077、InvitePlayerToGroup 1078、UpdateGroupInfo 1079、CancelPlayerInvitationToGroup 1080、SetCurrentGroupBadge 1081、FetchGroupById 1087；邀请文字/踢人/升降由 Photon Chat 的公会频道事件传播。证据 `CloudHandle.cs:103-128`、`ChatGlobalManager.cs:1477-1539,1649-1660`、decompiled C 的 `GenericCloudScriptHandler(0x42c…0x437)`。

**已入盟分支**：

```text
AllianceMemberVariant
├─ Alliance Header Buttons (1)
│  ├─ Divisor line
│  ├─ Tab buttons：Generic Tab UI Button Info（Settings/General/Title → General/通用）
│  │                 Generic Tab UI Button Trophies（SocialMenu/Alliances/Trophies → Trophies/奖杯）
│  └─ ChatPreview（右上；Container两行预览 + 40k_alliances_icon_chat；channelType=1）
├─ GeneralDetails（AllianceView，成员态）
│  ├─ Content：BadgeDrawer(Frame/Badge)、Alliance name text、Alliance Rating Display、Draft Rating Display、
│  │  Config fields：LanguagesDropdown + Privacy Dropdown + Edit（图标钮）；编辑态同位置改显 Confirm/Cancel
│  ├─ Description input text（平时只读 descriptionText，编辑时可输入）
│  └─ MemberList：members label "Members: N/Max"；Scroll View→Viewport→Content
│     └─ Alliance Member Entry ×N：序号 / Avatar Item Small(Highlight,Image,Border,connection status) /
│        member name / member role / Draft Rating(骷髅) / Ranked Rating(ranked_Skirmish)
└─ TrophiesWindow（AllianceTrophiesView，默认关）
   ├─ CurrentActiveBadge(Frame/Badge) + CurrentActiveBadge Name（Displayed Trophy: {0}）+ CurrentActiveBadge Count（You have achieved…）
   ├─ Divisor
   └─ Scroll Rect→Viewport→Item Drawer→TrophyDisplay ×N：高亮SDF、底图、BadgeDrawer(Frame/Badge)、title、Progress(Bar/填充/末梢/描边/计数)
```

- `AllianceView.Draw`：徽章取 `group.badge.featuredTrophy`；名称/描述取 group；分数含 Alliance Rating 与 Draft Rating（活跃 TimedDraftEvent 对应值或默认状态）；摘要为本地化 `Language/{region}` + "/" + `Privacy/{privacy}`；成员由 `AllianceMemberList.Initialize(group,members)` 填，内部 `OrderByDescending(m => m.Rating)`；自己的行用高亮底色。`AllianceView.cs:301-480`、`AllianceMemberList.cs:135-255`。
- 编辑：仅查看当前盟且自己角色 Admin(2) 或 Leader(3) 时显示 Edit（`AllianceView.cs:466-478` 位判据）。进入时把 `group.privacy`、`group.region` 回填下拉；描述是否可编辑还受 group/成员 `blockDescriptionChange` 约束；保存先 Trim 再 `UpdateCurrentGroup`→CloudHandle.UpdateGroupInfo(1079)，成功回写并刷新；取消恢复显隐。见 `:483-594`。
- 成员行点击→`AllianceMemberOptionsPopup.Initialize`：Challenge 非本人；Add as a friend 非本人且非好友；Profile 非本人；Promote 可管辖且 target<Leader；Demote 可管辖且 target>Member；Kick 可管辖；Quit 仅本人。Admin 的 Promote 文字用 `TransferLeadership`，其余 `Promote`。DEBUG_ADDSKULLS 生产不显示。见 `AllianceMemberOptionsPopup.cs:330-450`。
- 动作：Challenge 用成员名+id开决斗窗后关选项；Profile 开对方资料后关；AddAsFriend 调 AddFriendToList 成功后置灰；Promote/Demote 调 `SetMemberRole(role±1)`，Kick 调 `KickMember`，Quit 调 `ExitCurrentGroup`，都先置灰按钮并显 `MainMenu/GenericWait`，成功 `HidePopUp(forceHide:true)`+关窗。**只有 promoteButton 对 Admin 角色时先显 `ConfirmTransferLeadership` 官方确认**（OK/Cancel）；`ShowConfirmation` 在本文件里并无其它业务调用，复刻给降级/踢出/退出发明的确认不是原版。证据 `AllianceMemberOptionsPopup.cs:452-460,535-648,728-790`。
- 奖杯：`AlliancesTrophyController.Initialize(groupPoints,playerPoints)` 从 `AssetLocator.GetAssets<AllianceTrophyData>()` 遍历，以 `groupPoints[id]`/`playerPoints[id]` 生成 `AllianceTrophySave{tier,groupScore,playerScore}`，默认奖杯兜底；`AllianceTrophiesView.Draw` 造 `AllianceTrophyEntry`，跳过 `hideIfNotAchieved && tier/score 未达` 的项，自动选中 featured，写 `CurrentFeatured` 与 `Count`/`Count/Singular`。见 `AlliancesTrophyController.cs:308-404`、`AllianceTrophy.cs`、`AllianceTrophiesView.cs:25-285`。官方 `Default_Trophy.asset` 的 title=`SocialMenu/Alliances/Trophy/Default_Trophy`、description=`…/Trophies/Default_Trophy/Description`、reward target=`Default_Badge`。
- 邀请对方入盟的 UI **不在联盟页或成员菜单**：原版在查看其他玩家时的 `ProfileTab`（`ProfileTab.cs:168-301,336-356`）按当前盟关系显示 `InvitePlayer`/`CancelInvitation`，转 `AlliancesManager.InvitePlayer/CancelInvitation`（CloudHandle 1078/1080）。

### 1.3 Friends 页

```text
Friends Tab（Alliances Tab 同级，静态出厂关；无 FeatureChecker）
├─ Header
│  ├─ Find players panel：Search Field（InputFieldBackground、Text Area、Placeholder "Enter player name"、Text）
│  ├─ Add Friend Button（80×68 图标钮，40K_bt_addFriend；无文字）
│  ├─ Instant duel Button（80×68 图标钮，40K_bt_challenge1；无文字）
│  └─ Search Player 标题 / 折行
└─ Friends List：Your friends: 标题 + 渐变分隔线 + Friends Container(Viewport→Content，网格)
   └─ Friend Info Item ×N（运行期生成，静态0行）
      ├─ background 40K_dropdown_bg；Connection Status(Connected Image / Disconnected)
      ├─ Friend name
      └─ Show Profile Button / Challenge button / Delete friend button（三枚 68.64px 图标）
```

- 数据：`PlayerDataManager.friendsData.friendList`（PlayFab 在线数据 FriendsData）；状态逐个 `ChatGlobalManager.GetPlayerStatus(friend.id)`，枚举 `Default, Disconnected, Away, Connected`；`CreateEntry` 分配 userLabel 与状态图/色。`SortByName` 降序忽略大小写后再稳定按 Connected 优先。证据 `FriendsTab.cs:223-342,405`、`FriendUIElementWarpforge.cs:54-146`、`ChatPlayerStatus.cs`。
- 输入：`ClickDuelPractice` 对 `inputFieldUserName.m_Text` **不 Trim、不校验**；`ClickAddFriend` 会 Trim 后 `IsValidFriendName`。无效弹官方 `InvalidName`；有效查 id 失败/加好友失败弹 `CantFind`；成功回填列表。见 `FriendsTab.cs:161-222`。
- 行动作：Challenge→`StartChallengeWithUser(friend.name,friend.id)` 开 DuelPopup；Delete→官方确认（带名字）→`DeleteFriendFromList`（本地移除、若有登录则上传 FriendsData）→重画；Profile→按 friend.id 开 `PlayerProfileMenu`。见 `FriendUIElementWarpforge.cs:98-116`、`FriendsTab.cs:446-497`、`PlayerDataManager.cs:12127-12156`。
- 空态：静态好友列表 0 子项、无空列表文字；**原版没有独立好友申请收件箱**。好友挑战待处理则在顶栏挑战钮弹出 `Demo/FriendsMenu/ReceiveChallenge` 确认。

### 1.4 聊天窗与玩家选项

```text
ChatPanel（Popup，压暗 518‰，点外/图标/ESC关）
└─ Holder
   ├─ CloseBackground（遮罩命中）
   └─ Chat
      ├─ Tab Buttons/Buttons：运行时 Orange Tab Toggle ×订阅频道（模板 inactive；设置风格橙键+图标+35px标题）
      ├─ ChatBackground（Chat_background）
      ├─ Tabs：运行时 ChatTab ×N（各自 Viewport RectMask2D softness(0,22)→Content）
      ├─ Enter Text：Chat_text_background、InputField(TMP)（单行/上限200/占位）、发送图标钮、关闭钮
      └─ Player Options Panel（出厂隐藏，点他人头像出现并随行定位）
         ├─ Name
         └─ Add as a friend / Challenge / Report message / Block player / Profile
```

- **频道模型**：`ChatRoom{Global=0,Alliance=1}`；`ChatGlobalManager.Initialize` 总订 Global；仅 `AlliancesManager.IsInGroup` 时订联盟频道，`ChannelId=CurrentGroupId`、`ChannelType=Alliance`；`ChatPanel.SetupTabs` 遍历 `subscribedChannels`，Alliances 功能关时跳过 Alliance；标签名直接用频道 ChannelId，图标按类型选。默认起始频道来自 `ChatPanelContext.startingChannel`（主菜单预览 0；联盟预览 1）。本地无公会时原版只有 Global 一键，不会出现可发送的 Alliance 页。
- **行**：`ChatTab` 用 OSA 虚拟列表；`ChatMessageUI.Set` 按是否本人选 Player Header（己方绿名右对齐、时间左）或 Friend Header（名字左、时间右），头像/边框来自消息的 playerAvatar/playerAvatarBorder，名字/时间 18px、正文 22px、时间每帧 UpdateTimer 用相对时间。`OnMessageClicked`：Message/Announcement→远端 `TranslationService.Translate`，状态0→1→2、尾部 `(MainMenu/Messages/Translating)`、字体材质变绿/米色，失败回0；DeckShare→取 data 末行 `DeserializeDeckString`，以 Import 态开 DeckInfoPopup（原版点击后回调还关聊天并切到 Collection 导航）。其它类型不处理。证据 `ChatMessageUI.cs:116-385`、`ChatMessageData.cs:138-322`。
- **发送**：输入框 200 上限；`ValidateInput` 用 `TextMessageValidationTools.RemoveRichTextTags`；`TrySendMessage`/Update Enter 都检查当前频道非禁言、非空白；Update 在按住左右 Shift 时不发；发后清空。`SendChatMessage` 再检长度≤200、`IsMessageRepeated` 去重，然后 `ChatClient.PublishMessage(channelId,json)` 并 `ProcessReceivedChatMessage` 记本机缓存/刷新预览。历史由 `DownloadChatHistory(channel)` 从远端拉。证据 `ChatPanel.cs:184-216,472-497,651-715`、`ChatGlobalManager.cs:1540-1648,2734-2883`。
- **玩家选项**：仅非本人头像点击显示；`ShowOptionsFor` 标 playerName，若好友表按 id 命中则 Add 钮不可点。Block：官方 `BlockConfirmation` 填名字→确认→`BlockPlayer(id)`（把 id 加 blockedPlayers、写在线数据、记分析；收消息经 CheckBlockedList 过滤）。AddAsFriend：官方 `AddConfirmation` 填名字→确认→AddFriendToList(id)；成功置灰，失败 `CustomErrors/ErrorCloudscript`。Report：官方 `ReportConfirmation`→分析 `SendReportMessage(id,msg+data)`。Challenge：开 DuelPopup，保真 name+id。Profile：开对方档案。证据 `ChatPlayerOptionsPanel.cs:74-112,223-305,327-399`。
- **禁言**：`PlayerDataManager.IsBannedFromChat(ChatRoom)` 分频道；`CheckChatBan` 禁言时把输入框与发送钮都置不可交互，呈现官方 `MainMenu/Chat/ChatBanned`（「由于遭到…账户已被禁言」），切换频道重查；发送入口再校验。
- **可见性**：`ChatPreview.Initialize` 注册 `ChatGlobalManager.OnChatUpdate`；`UpdatePreviews(channel,messages)` 只接受与自身 `channelType` 对应、已订阅、非空的消息，取最后两条写 `ChatPreviewMessage`；首次有效消息后 `Show()`，含图标缩放/容器填充/淡入。故「无历史的新档不应显示预览」；原版 Global 有线上消息而亮，离线空档没有替代数据源就会死入口。

### 1.5 通知红点

- 原版 `UiBadgeNotification`/`UiBadgeNotificationManager`：provider 聚合。主菜单 SOCIAL 导航定义 `SocialBadge`；社交窗 Friends 键定义 `FriendsBadge`、Alliances 键定义 `AlliancesNotificationBadge`。原始类型：`FriendsBadge : Notification`、`SocialBadge : Notification`、`AlliancesNotificationBadge : SocialBadge`。
- `ChatGlobalManager.CheckNotification` 返回与 `PendingPracticeMatches.Count` 等量的 FriendsBadge（仅待处理挑战，不是好友请求数）。`AlliancesManager.CheckNotification` 在 Alliances 解锁且未入盟时按邀请缓存数量返回 AlliancesNotificationBadge。好友图标行内状态是即时 presence，不是红点。
- 复刻已建 provider 与组件，但数据仅测试注入；`ChallengeData.AddPending/RemovePending/ClearPending` 只 `Refresh(typeof(ChallengeMatch))`，它与 `FriendsBadge` 是兄弟类，`IsRelated` 为假，Friends 键不会即时重算，要等下次开社交窗 `Recount()`。

### 1.6 官方文案（节选；完整见 TSV，执行 `Loc.T(key)`，不手译）

| key | 官方英文 | 官方中文 |
|---|---|---|
| `SocialMenu/Alliances` / `SocialMenu/Friends` | Alliances / Friends | 联盟 / 朋友 |
| `SocialMenu/Alliances/Invitations` / `OpenAlliances` | Alliances invitations: / Open alliances: | 联盟邀请： / 开放联盟： |
| `SocialMenu/Alliances/Join` / `Dismiss` | Join / Dismiss | 加入 / 解散（官方如此，勿按语感改写） |
| `SocialMenu/Alliances/Create` / `CreateAlliance` | Create / Create alliance | 创建 / 创建联盟 |
| `SocialMenu/Alliances/Members` / `Ranking` | Members: / Ranking: | 成员： / 排名： |
| `SocialMenu/Alliances/Privacy/Open` / `Private` | Open / Private | 开放 / 私人 |
| `SocialMenu/Alliances/NameInput` / `DescriptionInput` | Alliance Name / Alliance Description | 联盟名称 / 联盟描述 |
| `SocialMenu/Alliances/SelectLanguage` / `SelectPrivacy` | Select language / Select privacy | 选择语言 / 选择隐私 |
| `SocialMenu/Alliances/Promote` / `Demote` / `TransferLeadership` | Promote / Demote / Transfer Leadership | 提升 / 降级 / 转移领导权 |
| `SocialMenu/Alliances/ConfirmTransferLeadership` | Are you sure you want to transfer the leadership of the Alliance to {0}? You will lose your Leader status. | 你确定要将联盟的领导权转移给{0}吗？你将失去你的领导者身份。 |
| `SocialMenu/Alliances/KickPlayer` / `Quit` | Kick Player / Quit Alliance | 赶走玩家 / 退出联盟 |
| `SocialMenu/Alliances/InvitePlayer` / `CancelInvitation` | Invite to Alliance / Cancel Invitation | 邀请到联盟 / 取消邀请 |
| `SocialMenu/Alliances/Members` role | Member / Moderator / Admin / Leader | 成员 / 版主 / 管理员 / 领袖 |
| `Demo/FriendsMenu/EnterPlayerName` / `SearchPlayer` / `YourFriends` | Enter player name / Search player / Your friends: | 输入玩家名字 / 搜索玩家 / 你的朋友： |
| `Demo/FriendsMenu/InvalidName` / `CantFind` | The name is not valid / There isn't any player with that name. | 名字无效 / 没有这个名字的玩家。 |
| `Demo/FriendsMenu/DeleteFriendConfirmation` | Are you sure you want to eliminate {0} from your friend list? | 你确定要从你的朋友列表中删除{0}吗？ |
| `Demo/FriendsMenu/DeleteFriendButton` / `Demo/MainMenu/CancelButton` | Delete / Cancel | 删除 / 取消 |
| `Demo/FriendsMenu/ReceiveChallenge` / `WaitingOpponent` | {0} has challenged you in {1} mode! \nPlay friendly match? / Waiting opponent... | {0} 在 {1} 模式下向你发起了挑战！\n玩友谊赛吗？ / 等待对手... |
| `MainMenu/Chat/TypeMessage` / `ChatBanned` | Type message / Account muted due to reports of violations of the Code of Conduct | 输入消息 / 由于遭到违反《行为准则》的投诉，账户已被禁言 |
| `MainMenu/Chat/Add` / `Challenge` / `Report` / `Block` | Add as a friend / Challenge / Report message / Block player | 添加为朋友 / 挑战 / 举报信息 / 屏蔽玩家 |
| `MainMenu/Chat/AddConfirmation` / `ChallengeConfirmation` / `BlockConfirmation` / `ReportConfirmation` | 见 TSV；均带 {0} 名字（Challenge 还含粗体/颜色标签） | 见 TSV |
| `PlayerProfile/Profile` | Profile | 个人资料 |
| `MainMenu/GameMode/Skirmish` / `Classic` | Skirmish / Classic | 小冲突 / 经典 |
| `MainMenu/General/DontHaveDeckForGameMode` | You don't have a deck for this game mode. | 你没有这个游戏模式的卡组。 |
| `MainMenu/GenericWait` | Please Wait... | 官方 zh 值误配为禁用机器人提示（原样记录，是否绕过由主代理另裁） |

词条来源 `Unity/MyGame/Assets/CardPresentation/Resources/official_loc_13lang.json`（`keys/en/zh` 对齐数组）。另见 `loc_Social_details.tsv` 的奖杯标题/说明、联盟事件消息模板（Join/Leave/KickPlayer/Promoted/Demoted/DeckShare）。

---

## 2. 复刻逐项对照表

列说明：状态只用五档；「离线可用性」分已可用／可纯本地／需本地模拟（🔶，因原版靠服务器）／仅远端。出处代码根：复刻 `Unity/MyGame/Assets/CardPresentation/Shell/`；原版 ilspy `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/`。机器可读版 `findings.tsv`。

### 2.1 外壳与通知

{{TABLE_EN}}

### 2.2 好友

{{TABLE_FR}}

### 2.3 聊天

{{TABLE_CH}}

### 2.4 联盟（含交叉项）

{{TABLE_AL}}

---

## 3. 标记、硬编码、空回调专项清单

全量 grep 了 `Shell/Social* Friends* Chat* Alliance* Duel* Challenge*` 的 `自己设计/🔶/TODO/FIXME/隐藏/停用/简化/本地模拟/占位/返回空`。**无生产 TODO/FIXME**；大量说明性注释把「恒空/走不到」写明，但用户可见结果仍然是不可用。

| 位置（复刻正本） | 代码事实 | 原版对应 | 用户可见？ |
|---|---|---|---|
| `SocialData.cs:558`、`:622` | `BuildCurrentMember`: Online=true、Status=3；`ResolveStatus`: 无状态时 Online?Connected:Disconnected，带🔶说明 | GetPlayerStatus(id) 真在线；枚举同四档 | 成员视图可达后可见。自设计降级已标注，可接受但需更丰富本地状态。 |
| `SocialWindow.cs:163,201` | FeatureChecker.Alliances 隐藏首键、默认落 Friends，标🔶 | featureKey 在 Alliances 页签上，受同一 gate | 是；基本对齐，不是坏占位。 |
| `SocialWindow.cs:248-262` | 红点只 Recount，不压色 | UiBadgeNotification 通知驱动 | 是；壳正确，数据/刷新链见 S05/Chat。 |
| `SocialData.cs:18-98` | Friends/Invitations/OpenAlliances/Members/ChatMessages 均 static List 空集合；`ResetForTest` 才清 | 在线好友/公会/聊天缓存 | 生产 UI 恒空（聊天只己方回显可长出来）。 |
| `FriendsTab.cs:416-423` | 三行钮只 `Say(...)` | Open Profile/DuelPopup/Delete confirm | 是：点行内图标没反应（只有日志）。 |
| `FriendsTab.cs:637-640` | 合法 Add 名只记 `LastAddFriendNotice` | GetPlayerId→AddFriend，成功刷新或 CantFind | 是：无任何反馈，像按钮坏了。 |
| `ChatPanel.cs:115` | Channels 常量 `{"Global","Alliance"}` | subscribedChannels 动态，Alliance 仅入盟 | 是：未入盟也见联盟频道并可本机发。 |
| `ChatPanel.cs:355-374` | `actTerms[4]=null`，Profile 印英文；注释误称 prefab 无 Localize | prefab 同 GO TMP+Localize `PlayerProfile/Profile` | 是：中文界面残留英文「Profile」。 |
| `ChatPanel.cs:561` | `DuelPopupWindow.Create(wm,"Everrookie2")` | 当前 message 的 playerName/playerId | 是：挑战任何聊天对象都显示 Everrookie2。 |
| `ChatPanel.cs:593-598,717` | 三段确认与禁言提示硬编码英文；Prompt 还是 `Block this player?`，禁言文案自写 | 官方 Chat 四确认、`MainMenu/Chat/ChatBanned` | 是：中文界面弹英文；提示内容与官方不同。 |
| `ChatPanel.cs:574,589-604` | 举报/加好友确认后仅日志；Block 真落盘；Profile 仅日志 | 各自真实后端/资料窗 | Block 局部可用；其余无结果。 |
| `ChatPanel.cs:714`、`SaveKeys.cs:46-49` | ChatBanProvider 从无生产赋值；禁言键零引用 | PlayerDataManager.IsBannedFromChat | 禁言永不生效；注入测试才走英文路径。 |
| `ChatPanel.cs:1133-1139` | 本地 `ChatMessages.Add`，不查重、不入 ChatCache、不保存、不通知预览 | Publish+缓存+预览+远端广播 | 是：发完只见己方；重启消失；主菜单预览不亮。 |
| `ChatCache.cs:218+` | TryCache*、IsMessageRepeated、CheckIfOlderLogin 等生产零调用 | 入站缓存/去重/过滤 | 否（只有测试用）；是空转接口，不是已有真实历史。 |
| `AllianceMemberTab.cs:287-298` | Member 节点建后 `SetActive(false)`；无状态读取 | CurrentPlayerCache 二选一 | 是：入盟能力/状态不会显示已入盟页。 |
| `AllianceSearchTab.cs:293-300,1133-1155` | Create 页只 Say；建盟/加入只 RefuseServerAction→MessageToast「需要服务器…没有后端」 | 服务器动作→成功入盟 | 是：橙色按钮只弹离线拒绝，不改变状态。 |
| `AllianceSearchTab.cs:715-718` | 邀请 Join 也走 Refuse；Dismiss 只 Say | Accept/Reject 后端 | 是：邀请点不掉也加不了。 |
| `AllianceSearchTab.cs:367-380` | 详情只填盟名，其他留白；注释说不是漏做 | GetAlliance 完整 Group→AllianceView.Draw | 是：点行只见标题、空字段。 |
| `AllianceSearchTab.cs:937-939` | 价格固定 "1000"；只外观，不消费配置 | createAlliancePrice | 是；数值可能是样例，不能当真值。 |
| `AllianceSearchTab.cs:949-965` | Create 按后只存 LastCreateName/Desc 再拒绝；语言/隐私未读 | TryCreateAlliance→CreateGroup | 是：填完整表点提交无结果。 |
| `AllianceMemberTab.cs:1264-1266,1412-1445` | 评分 `-------`、摘要 `"English / Private"`、描述空 | group.rating/draft、region/privacy、description | 是（Member 视图可见时）。 |
| `AllianceMemberTab.cs:1511-1512` | `chrome.Apply(false, role <= 0 或 role >= 2)` | 只在 role>=2 显示 Edit | 是：Member 看到无效编辑钮，Moderator 看不到本应可见；Admin/Leader 可点但确认不保存。 |
| `AllianceMemberTab.cs:1464-1503` | 编辑进入不回填 group 值；Confirm 不写状态只退出 | 回填 privacy/region；UpdateCurrentGroup | 是。 |
| `AllianceMemberOptionsPopup.cs:493-500` | role==2 只 Log 应换 TransferLeadership，未改文本 | `term = role != Admin ? Promote : TransferLeadership` | 是：对 Admin 仍显示 Promote/提升。 |
| `AllianceMemberOptionsPopup.cs:505-539` | 仅自己发明的降/踢/退英文确认；所有动作最终 LogServerOnly | 原版直接后端等待+关闭；仅 Admin 转交确认 | 是：确认后一切不变；文案英文。 |
| `AllianceTrophyModel.cs:35-70,115-150`、`AllianceMemberTab.cs:1113+` | `_defs` 恒空，`FeaturedTrophyText` fallback `"Featured: Trophy Name"`，0 格 | AssetLocator 全部 AllianceTrophyData + 默认奖杯 | Member/Trophies 可达后可见调试串、空奖品展。 |
| `AllianceEventScorePanel.cs:167`、`DraftModeWindow.cs:4243` | Draft 永远无联盟态+空榜；Search 文本用于入盟钮 | IsInGroup 分叉、eventScore、thresholds、leaderboardId | Draft 联盟页可见；相邻域。 |
| `Battle/BattleDriver.cs:6014` | 战斗面板只传名字/头像，其他空/负 | 对手公开档案+联盟 | 相邻域；人机空态合理，联机数据未接。 |

---

## 4. 分阶段恢复清单（可施工）

原则：**能纯 UI/纯本地的先照原版直接修；只有原版确实依赖 PlayFab/Photon 的数据与写入，才做本地权威模拟，并在代码标 `🔶 自己设计（非原版）：离线社交的本地模拟后端…`。** 不要把这些本地状态说成真实跨账号同步。一个文件同一时刻一个写手；下列文件仅定位建议，本审计没有修改。

### S0 · P0 可达性与数据地基（先做，否则后面做完仍看不到）

**S0.1 新增离线社交仓库（🔶，单写手）**
- 建议落点：新 `Shell/SocialOfflineStore.cs`（或 `partial SocialData` 新文件，避免继续膨胀）；只由它写 Friends/Invitations/CurrentAlliance/Members/聊天历史。模型用可序列化 DTO，经 `SaveCenter`（已有原子写/版本习惯）。沿用 `SaveKeys.BlockedPlayers` 的模式；`SaveKeys.FriendsData` 已存在可直接存好友；聊天历史、联盟快照用**新键**并注明🔶离线新增，不要把远端 PlayFab 专有形状硬套成真。
- 状态：Friends 含稳定 Id、显示名、角色外资料；CurrentAlliance 含 Id/Name/Desc/Region/Privacy/Rating/DraftRating/BadgeId/BadgeTier/Creator/成员；Invitations、OpenAlliances 为本地目录/持久快照；Chat 按频道持久化消息。启动最先加载，再登记 provider/建主菜单，确保计数与预览一次到位。
- 事件：`Changed(SocialChangeKind)`（好友/公会/邀请/聊天/禁言）。UI 打开时刷新，本地写成功后广播；所有 badge `Refresh(false)` 或定向刷新。
- 验收：纯 Editor 断言优先：新档 → 仓库加载；本地增删改 → SaveCenter 回读一致；新进程/重载后仍在；测试口可复位且不残留。调用点不得只改 static List 绕过仓库。

**S0.2 入门数据种子（🔶明确标注）**
- 没有数据就无法验证，也不能让原版「有消息才显示预览」自然点亮。建议离线首次启动播种最少一组**合成演示记录**：Global 至少 1–2 条（明确为离线样例，不冒充真人）；好友建议至少覆盖 Connected/Away/Disconnected 各一；邀请建议至少一条（用官方语言/隐私、真实存在的徽章 ID）；开放联盟至少覆盖 Open未满、Open满员、Private 未满；可选已有联盟场景供二档切换测试。种子必须集中可配置、可清空、测试可禁用。
- 验收：清数据新档主菜单出现 Global 预览→点开有种子消息；好友页三状态；联盟邀请有行且 Alliances 红点可亮；接受邀请后 Member 可见。种子绝不能变成硬编码在绘制函数的假字符串。

**S0.3 AlliancesTab 状态机恢复**
- 文件 `AlliancesTab.cs`、`SocialWindow.cs`。最小改法：新增 `ApplyMembershipState()`，用 `SocialData.GetCurrentPlayerAllianceName(out name)`（仓库载入后为真）决定激活 `Search` 或 `Member`；首次未入盟 Search.Initialize 默认 Join；已入盟 Member.Initialize 默认 General 或保留其当前子页（照原版 `Initialize` 的 `_onTrophyTab` 保留）。`SocialWindow.Open→BuildTabContents→tabs.Setup` 后再调，另订阅仓库 Changed。把 Setup 尾部无条件隐藏删掉/替换。
- 原版常量：两分支根矩形与 `AlliancesTab.ToFocus`；初始化目标只看当前 Group 缓存，不按盟名猜。
- 验收断言：无盟时 Search active、Member inactive；设置本地 CurrentAlliance 后 Refresh：Member active、Search inactive、General 可见、成员数>0；清除后退回。实拍点：五导航→社交→接受邀请→同窗不重开直接变已入盟。

**S0.4 恢复通知即时性**
- `ChallengeData.AddPending/RemovePending/ClearPending`：除了 `Refresh(typeof(ChallengeMatch))` 再 `Refresh(typeof(FriendsBadge))`；如主菜单 SOCIAL 需计好友挑战，另由原版定义决定，不私自把 FriendsBadge 升为 SocialBadge（原版二者兄弟）。
- 仓库所有邀约/入退盟写成功后 `UiBadgeNotificationManager.Refresh(typeof(AlliancesNotificationBadge))`；好友相关刷新 FriendsBadge；聊天更新后调用 `MainMenuRuntime.InstanceOrFind()?.UpdateChatPreviews()`。
- 验收：菜单开着时 AddPending→顶栏挑战钮显且 Friends 键红点目标 alpha=1/计数正确；Remove→归零；开/关社交窗后计数不重复；入盟后 Alliances 徽章清；离盟收到邀请后恢复。批处理可调用 `SnapToTargetForTest`，实机需等0.33s补间。

**S0.5 打通两个预览入口**
- 主菜单：仓库加载 Global 种子后，`BuildChatPreview` 末尾已有 `UpdateChatPreviews()` 即会显示；本地发消息后由 S3.1 通知再调。保持「无消息则隐藏」。
- 联盟：`AllianceMemberTab` 订阅/打开时从仓库取联盟频道末两条，仿 `SetPreviewRow` 填 `Message Preview`/`(1)`（当前 MsgRow 是固定 `<color=#00FF20>Player Name:</color> Message`，须在显示时覆盖）；非空且 Member 激活才 `SetChatPreviewVisible(true)`；空则 false。点击照原路径开 Alliance 初始页。
- 验收：种子历史新档主菜单预览可见、两行是末两条、点开起始 Global；无种子时仍隐藏；入盟有联盟消息显示联盟预览且点开起始 Alliance；退盟后预览不可见且起始频道回 Global。

### S1 · 好友与资料（纯本地/本地模拟为主）

1. **加好友**（`FriendsTab.cs` + Store）：保留现有验证/提示；有效名查离线目录或按推荐规则任意合法新名，成功后 `Store.AddFriend` → 保存 → `BuildRows()` → badge 刷新；若明确策略查名册未命中，弹官方 `CantFind`（现在完全没失败反馈）。建议为演示和可用性，任意合法非本人非重复名都视为可加，标🔶。
2. **删好友**：三处现有官方键（`DeleteFriendConfirmation` 填名字、`DeleteFriendButton`、`Demo/MainMenu/CancelButton`），确认后移除保存刷新。不要使用自造文案/自动直接删。
3. **资料**（`FriendsTab.cs`、`ChatPanel.cs`、`AllianceMemberOptionsPopup.cs`、`AllianceMemberTab.cs`、`PlayerProfileWindow.cs`）：抽统一 `SocialProfile.Open(mgr, playerId/snapshot)`。最薄可用：调用已有 `PlayerProfileWindow.CreateFor(mgr, name)`，验证真窗打开；要恢复内容则给 PlayerProfileWindow 增加只读 `SocialProfileSnapshot` 供数（名字/头像/头衔/常用战将/段位），好友列表、聊天消息、成员对象三处同源。真实其他账号全量资料仍远端，离线展示样例必须标🔶；不要拿本机玩家资料冒充对方。
4. **行内 Challenge**：把三枚日志钮改真调用；Instant duel 与聊天 Challenge 统一 `OpenStartChallengeWindow(name,pid,mgr)`，保留 `PlayerId`。Duel 文案改 `Loc.T("MainMenu/GameMode/Skirmish")` / `Loc.T("MainMenu/GameMode/Classic")`（原版 prefab TMP 带 Localize mTerm，虽 Classic 静态 `m_text=Continue` 运行期仍按词条），确认句已用官方 key 填名字。
5. **挑战模式闸与动作**（`DuelPopupWindow.cs`、`ChallengeManager.cs`）：Skirmish 应查当前 FastMode 活动（现状 `HasActiveSkirmishEvent` 本地目录通常无活动），Classic 不应硬 `const false`，改查本地 RankedV3Event/活动目录；没活动/没完整卡组保持原版隐藏/软禁。若要离线演示，把启用策略做成显式🔶模拟开关/模拟活动，不直接常显。`OnMode` 现在只日志：真实好友挑战依赖在线检查+私聊邀约+服务端匹配，现有 `InvitationSent` 事件无生产订阅、`SendPracticeInvitation` 无生产调用、`NetMatchmaking.TryStart` 未接此流程。最小诚实降级是正确目标名 + 等待窗/取消；要做单机闭环须另列🔶脚本化对手接受（复用 PendingPracticeMatches→顶栏确认→本地人机/已配对的P2P）。不要宣称真实好友跨端已通。
- **S1 验收**：好友加→行出现→重启仍在→badge更新；非法/重复/本人提示官方文字；删→确认→行消失重启不返；点三行钮分别得到真窗/真资料/挑战弹窗含正确名与id；中文界面 Duel 两键与提示为中文官方词条；聊天的错误 Everrookie2 永不出现；模式按钮显隐由活动/卡组条件断言。

### S2 · 联盟全流程本地权威模拟（🔶）

1. **Group 模型/种子**：给 `AllianceListing` 补 `Description,LastActivityMs,DraftRating,BadgeTier` 等需要字段（其中 Listing 已具 Id/Name/Region/Rating/Members/MemberMax/Privacy/BadgeId/BadgeTier 可复用）；Member 已具 Id/Name/Role/RoleId/Avatar/Rating/Season。将 `OpenAlliances` 与当前 Group 分开存；避免当前 Group 与列表重复对象漂移。
2. **Search 列表**：`OpenAllianceRows` 加原版四段排序；`MaxOpen=200` 标🔶或去掉；行按钮文案/权限保留。接受邀请：移邀请→若存在目标且未满→当前 Group=目标，自己角色按原版服务端不可知处标🔶（建议新受邀成员 Member；创建者 Leader）；保存广播。忽略只移除邀请。公开加入再验 Open/未满，成功后 Member。加失败不可部分修改状态。
3. **Create**：读取 name/desc/语言/隐私实际选中值；按原版能查到的规则校验（查不到标🔶基本非空/长度）；价格显示与扣费：查原版配置实值，查不到时维持占位并标样例，不随口承诺经济规则；成功后生成稳定本地 Group Id、创建者为 Leader(3)、成员只有自己、Rating/Draft 默认0、徽章默认 `Default_Badge`、加入列表并切当前 Group；保存通知→S0.3变 Member。实际扣费若接本地钱包须单测余额不足分支，否则标🔶不扣费仅演示。
4. **Detail**：抽出 `FillGeneralView(group, viewingMember)` 供 Search 详情和 Member General 共用；评分/摘要/描述/徽章/成员/计数全来自 Group；Search 只读不显示 Edit。评分数字为0时照原版相应显示规则（Alliance/Draft 原版 `disableIfZero` 细节应按两处原版调用分别对齐，别一律破折号）。成员倒序 Rating 已对。
5. **Edit**：权限改 `role >= 2`；进入时加载当前 group 的 privacy 与 region 索引；真实绑定选值；Confirm 更新本地 group 描述（Trim）与隐私/语言并保存，广播刷新摘要；Cancel 还原旧值。若原版 `blockDescriptionChange` 本地模拟权限无法可靠复刻，默认 false 并标🔶。
6. **成员选项**：Apply 补 Admin 的 `TransferLeadership` 文本。动作全部走 Store：Promote：role<2 → role+1；target Admin(2) 即转交：弹官方 `ConfirmTransferLeadership` 填成员名，成功后目标 Leader(3)，原 Leader 如何降级原版服务端未取到，须标🔶并固定规则（建议原 Leader→Admin）；Demote role-1；Kick 移除目标+成员数-1；Quit 自己退出并清空 CurrentAlliance/成员缓存（Leader 退出后继承规则服务端未知，标🔶）；AddAsFriend 复用 S1；Profile/Challenge 复用 S1。成功关闭面板并刷新 General/Trophies/徽章；失败显示错误不静默。移除自行发明的确认框。
7. **事件行**：成功加入/退出/踢出/升降后向联盟频道追加对应 ChatMessage.Type 事件（发送者/目标/角色 locData 按现有 SocialData.Text 约定），保存并刷新预览/聊天页；可验证 `SocialMenu/Alliances/Messages/*` 实际显示。
8. **邀请他人/取消**：在 S1 的对方资料快照中，若查看者本地角色为 Leader/Admin（具体原版权限枚举以 ProfileTab 复核为准）且对方不在本盟，显示 `InvitePlayer`；已邀请显示 `CancelInvitation`；写入本地被邀名单。该项 P2，可和资料快照一起做。
- **S2 验收**：Editor 集成断言覆盖初始未入盟→Join public成功→Member General字段变→Edit Admin可见并保存→Demote/Promote/Kick/Quit状态与日志文本；Invitation Accept/Dismiss；创建成功为Leader；重载状态保持。权限矩阵四角色。实拍点：未入盟页→接受邀请→General→Trophies→成员菜单→退出回未入盟；不要只截静态初始页。

### S3 · 聊天本地模拟与文案/安全闸

1. **Channel 模型**：`ChatPanel.Channels` 改动态来源（Store/BuildChannels）：Global 恒有；联盟仅入盟且 FeatureChecker.Alliances；标签名用 channelId（Global；联盟用本地 Group.Id/可读稳定标识并在文档注明原版是 CurrentGroupId）。`StartTabIndex` 按类型/Id 映射；入退盟重建页；如果当前 Alliance 页失效回 Global。禁止在未入盟时向 Alliance 发。
2. **统一入站**：`TryPost(msg)`：长度/空白→去重→屏蔽过滤→`TryCacheMessage`（上限100沿用或核实）→落盘→`ChatUpdated`。ChatSend 本地己方也走此路（Mine=true），再清框更新预览。角色/头像边框：消息现只 AvatarArt，若需要他人头像框字段可扩 DTO。历史载入后 `RefreshMessages`，新消息时间戳用现有相对时间定时器。
3. **文案**：Chat 确认使用官方四键且填名/保留富文本标签；Profile 改 `Loc.T("PlayerProfile/Profile")`；禁言 `Loc.T("MainMenu/Chat/ChatBanned")`；Duel 两模式词条。确认框 OK/Cancel 已用通用键；不要用自写提示替代。
4. **选项**：Challenge 用真实 Sender/PlayerId 进统一挑战；Profile走S1；Add符合S1本地加好友并置灰；Block确认官方文字后仍本地保存，经TryPost过滤后刷新当前两条预览/列表；Report保持文字修正+离线日志边界。点击屏蔽/`TryPost`后被屏蔽者历史是否立即清除按原版「收消息过滤」通常只影响后续；离线演示若要立即隐藏须列🔶并可测。
5. **禁言本地模拟**：Provider 接本地可配置 per-channel 禁言（默认全 false）；View 按官方文字、禁输入、禁发，切页重查。提供测试口设/清；不要恢复成真实服务器封禁。
6. **翻译/分享**：真实翻译保持离线不假装；DeckShare 可保留。若补原版切换收藏回调，先做小探针/断言确认点击后实际时序，再动。
- **S3 验收**：冷启有预览→点开 Global 种子显示；切换无联盟时只1键，入盟后2键；发送→行/预览更新→重启历史保留；同文重复按原版去重；屏蔽后重启仍不回显；禁言中文提示且不能键入提交；选项 Challenge 对任意发送者名字/id正确；Profile中文且真开窗；中英语言切换所有上述 key 无英文残留（原版固有英文 Fulanito 样例不得漏出）。

### S4 · 奖杯/相邻域与观感回归（后做）

1. **Trophies 默认真实定义**：将原版 `Default_Trophy.asset` 映射成 `AllianceTrophyDef`（Id/TitleTerm/DescTerm/RewardBadgeId/开关字段；挑战 milestones 映射要核原版数组语义），默认状态与 IsFeatured 按「当前 Group 未选徽章→默认奖杯」还原。其他 Trophy_*：目前只取到官方名称/描述与徽章图，查不到完整数值/奖励条件⇒不得编；若演示进度，用明显🔶模拟值并在 UI/报告标注。验收入盟切 Trophies：至少1格默认奖杯、标题不再调试串，点开 TrophyInfoPopup，截图与 Art 对齐。
2. **分数/评分显示**：General 的 Alliance Rating 与 Draft Rating 分别核 `AllianceRatingDisplay.disableIfZero` 行为，使用本地模拟 group rating；不要一律 `-------`。AlliancesEventScorePanel 读本地在盟状态，DraftModeWindow 别固定 false；排行榜真实内容仍远端空。
3. **Battle Panel**：若联机有对手联盟快照再填；人机空态可保留并标🔶。不属于社交窗主验收。
4. **视觉回归**：在 S0–S3 数据驱动后按原版实拍/ prefab逐页做：中文词条、长名字截断/滚动、滚动条/滚轮、禁用态、按钮高亮、成员菜单锚点、Trophies滚动。气泡颜色、部分小字排版目前无反编译常量硬对拍，只能列观感待验，不写「完全一致」。

---

## 5. 查不到 / 未验证边界

- **AlliancesConfig 实际运行值**：反编译只给字段、默认 maxMemberCount=20；prefab 价格静态样例 1000。未在原版资产/反编译中定位到最终下发的 createAlliancePrice、真实 MaxMemberCount、扣费细节。搜过 `AlliancesConfig/AllianceTrophyData` in ExportedProject Assets、assets_full 文件名/JSON等；全量下发数据若在远端不在本地。报告不把1000宣称为真实价格。
- **完整奖杯定义**：`ExportedProject/Assets/MonoBehaviour/Default_Trophy.asset` 可得；`assets_full` 找到 `bundle_alliancesbadgesimages_assets_all` 的 `Alliance_Trophies_*` 徽章/档框图及官方词条标题/部分描述，未找到其余15套 AllianceTrophyData SO/里程碑/奖励配置。故仅能无条件恢复 Default_Trophy；其余需另找原版下发包或标🔶。
- **原版其他玩家档案/在线状态/真实聊天投递/翻译/举报上报**：反编译能证明调用路径，但线上服务已关；本地无法验证真实多人效果。复刻只能本地模拟或保留远端边界，不得把模拟写成线上已通。
- **P2P 好友挑战**：复刻确实存在 `ChallengeManager` 本地事件/挂起队列与 `NetMatchmaking.TryStart`，但静态搜不到生产 `InvitationSent` 订阅者、`AddPending` 调用者或聊天/行内挑战到真实 P2P的桥。不能假设「已有现成真好友挑战」；需单独设计信令与接受流程。
- **气泡精确颜色/字体渲染、部分逐像素**：ilspy 的 `ChatMessageUI.SetLayout/Set` 把一次性 Color 常量省略，复刻蓝/红暗底无法仅凭本材料断言与运行期原版一致；本轮判结构/状态，颜色列观感待实拍。原版 prefab ChatPanel 与 Duel 的关键 Localize 已按 fileID 确认。
- **原版账号系统好友申请语义**：PlayFab AddFriend 的请求/即时接受取决于服务端配置；本地只看到 `AddFriendToList→CloudHandle.AddFriend→回填 friendList`，没有独立申请收件 UI。不要发明原版不存在的「好友申请列表」。
- **实机**：本轮完全未运行，无可报实机 PASS；以上验收判据供实现后逐条取证。会话438截图仅是外壳背景，社交细节以源码/prefab硬对拍为主。

## 6. 文件清单与最优先三件

- 主报告：`Unity/资料/完全复刻/取证/会话441/social/社交域原版对照静态审计_1226.md`（本文件）
- 数据：`findings.tsv`（57条）、`loc_SocialMenu.tsv`、`loc_Social_details.tsv`、`loc_FriendsMenu.tsv`、`loc_MainMenu_Chat.tsv`、`loc_AlliancePanel.tsv`、`loc_Demo_MainMenu.tsv`
- 辅助：`table_en/fr/ch/al.md`、`_strip/*.cs.txt`、`_strip/strip_comments.py`、`_strip/build_findings.py`、`_strip/report_template.md`（均在审计目录内，不是正本）。
- **立即做①**：S0.3 `AlliancesTab` 按当前盟状态切换 Search/Member（一个函数+刷新订阅即可打开整条已入盟功能验收面）。
- **立即做②**：S0.1/S0.2/S0.5 本地模拟 Store + 最小种子 + 预览刷新，让好友/聊天/联盟从「测试注数据才看得到」变成正常可点、可持久化；同时修聊天 Challenge 的 `Everrookie2`、Profile 本地化与官方确认文字。
- **立即做③**：S1/S2 写路径落地——好友加/删、接受/忽略邀请、加入/创建、成员升降踢退全部统一走本地权威 Store，而非 `Say/Refuse/LogServerOnly`；每项按上节判据给断言+实拍，逐条核销时不要以旧绿灯冒充。
