# -*- coding: utf-8 -*-
# 审计产物生成：只写 social/ 目录。来源均为 2026-12-26 静态读取。
import os
H = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
O = "d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/"
P = "d:/2/tools/assetripper_out/ExportedProject/Assets/"
R = "Unity/MyGame/Assets/CardPresentation/Shell/"
rows = []
def add(i, dom, feat, orig, oref, rep, rref, status, offline, pri, rec):
    rows.append(dict(id=i, dom=dom, feat=feat, orig=orig, oref=oref, rep=rep, rref=rref, status=status, offline=offline, pri=pri, rec=rec))

# ---------------- 外壳与通知 ----------------
add("S01","外壳","主菜单第五颗「社交」入口",
    "左竖导航 SOCIAL 开 SocialMenuWindow；受 FeatureChecker.Alliances 门控。复刻会话438已改回五颗。",
    P+"Social Submenu Variant.prefab；旧普查 资料/普查产出_0927/社交_联盟与好友页.md §B16",
    "OnlyPlayAndCollection=false；idx0..4显示，idx4读 FeatureChecker.IsEnabled(Alliances)；OpenSocial→OpenByRef(closeAll:true)。",
    R+"MainMenuRuntime.cs:859-871,1865；Shell/FeatureChecker.cs:76-110",
    "一致","已可用","P0","保留；回归 FeatureChecker=false 时导航隐藏且旧窗口不残留。")
add("S02","外壳","社交窗壳、两页签、默认页、关闭与复用",
    "Social Submenu Variant：1920×1080 全屏；Alliances→Friends；Font 36、BadgeDy +47.9；无关闭钮、closeOnESC=1、仅 Alliances 有 FeatureChecker。",
    P+"Social Submenu Variant.prefab；"+O+"SocialMenuWindow.cs:1-3（空壳，靠 prefab 字段）",
    "继承 MainMenuSubmenuWindow；两键图标/InstId/BadgeDy 照原值；Alliances 关闭时隐藏首键并落 Friends；OpenByRef 复用。",
    R+"SocialWindow.cs:64-120,141-209；WindowsManager.cs:763-775",
    "一致","已可用","P1","静态对齐充分；验收加真实鼠标开窗、连点两次只一实例、ESC 后重开。")

add("S05","外壳","社交红点即时刷新",
    "UiBadgeNotificationManager 随通知源更新；FriendsBadge 由待处理练习挑战驱动，AlliancesNotificationBadge由邀请驱动，组件收到 OnNotify 后重算。",
    O+"UiBadgeNotificationManager.cs；UiBadgeNotification.cs；ChatGlobalManager.cs:3101-3109；AlliancesManager.cs:1755-1788",
    "provider 已注册且定义对（Friends键/FriendsBadge、Alliances键/AlliancesNotificationBadge、主菜单SOCIAL/SocialBadge）；打开社交窗 Recount 会全量重算。但 ChallengeData.AddPending/RemovePending/ClearPending 仅 Refresh(typeof(ChallengeMatch))；FriendsBadge与ChallengeMatch均直接继承BadgeNotification，IsRelated为假，所以待处理挑战变化不即时更新Friends键。",
    R+"AllianceMemberTab.cs:2885-2935；BadgeNotifications.cs:198-274,604；ChallengeData.cs:84-110；SocialWindow.cs:248-262",
    "偏离","可纯本地","P1","ChallengeData 三个变更口补 Refresh(typeof(FriendsBadge))；本地邀请/入退盟写成功后 Refresh(typeof(AlliancesNotificationBadge))；实机等补间结束核对alpha/计数。")

# ---------------- 好友 ----------------
add("F01","好友","搜索区与列表标题的文案和几何",
    "标题 Search player、Your friends:；占位 Enter player name；Find players panel、search field、两枚 80×68.41 纯图标钮；列表网格 721.3×84.82，pad L16/T20，gap 11.2/12.7。",
    P+"Social Submenu Variant.prefab；"+O+"FriendsTab.cs:87-160；资料/普查产出_0927/社交_联盟与好友页.md §B9/B12",
    "PlaceholderTerm=Demo/FriendsMenu/EnterPlayerName；SearchPlayer/YourFriends 用官方词条；常量与网格照原值，含 Add/InstantDuel 命中与图标。",
    R+"FriendsTab.cs:62-140,161-266；Resources/official_loc_13lang.json",
    "一致","已可用","P2","保留；中文实拍确认占位、标题、三枚行内图标的字体与位置。")
add("F02","好友","加好友前的名字校验",
    "ClickAddFriend：输入 Trim；SupportMethods.IsValidFriendName 判空、本人（忽略大小写）、已在好友表（忽略大小写）；无效弹 Demo/FriendsMenu/InvalidName。",
    O+"FriendsTab.cs:161-210；SupportMethods.cs:1368-1405；官方词条 Demo/FriendsMenu/InvalidName=The name is not valid／名字无效",
    "Trim 后 IsValidFriendName；无效 ShowPopUp(Loc.T(InvalidName))；为空的日志与行为一致。",
    R+"FriendsTab.cs:622-636,675-692",
    "一致","已可用","P2","保留；补断言重复名、本人名大小写变体、纯空白三种都弹官方 InvalidName。")
add("F03","好友","添加真实存在的玩家",
    "有效名→PlayfabWrapper.GetPlayerIdByName；成功→AddFriendToList→CloudHandle.AddFriend→成功回调 FillInFriendsContainer；查不到或失败弹 Demo/FriendsMenu/CantFind，列表不变。",
    O+"FriendsTab.cs:18-54,161-210；PlayerDataManager.cs:12094-12125；decomp_full/PlayerDataManager__AddFriendToList.c；CloudHandle.cs:78",
    "有效名只写 LastAddFriendNotice 并 Debug.Log(下一跳要服务器)；无任何用户可见反馈、不写列表、不落盘、不弹 CantFind。",
    R+"FriendsTab.cs:637-640",
    "缺失","需本地模拟","P1","新增 SocialOfflineStore.AddFriend：🔶任意合法非本人非重复名视为本地可加（或查离线名册），追加 Friend+稳定Id+状态，SaveCenter 落盘并刷新；失败/未知走官方 CantFind。")
add("F04","好友","好友表数据来源与持久化",
    "PlayerDataManager.friendsData.friendList 来自 PlayFab 在线玩家数据；FriendsData.SetFriendList 整体替换；删好友后 UploadOnlineUserData 上传 FriendsData。",
    O+"PlayerDataManager.cs:11502-11507,12094-12156；FriendsData.cs:13-47",
    "SocialData._friends 是进程内 static List；生产 Shell 无任何写入者；SaveKeys.FriendsData 已预留但零引用，重启恒空。",
    R+"SocialData.cs:34-49,67-68,90-91,129-130,182-183；SaveKeys.cs:98-99,264；全 Shell grep 仅测试/Editor 写入",
    "缺失","需本地模拟","P1","用 SaveCenter(FriendsData) 或新局部键持久化 Friend[]；启动载入在徽章登记前；提供 ResetLocalAll 测试口并标 🔶。")
add("F05","好友","好友卡片行模板",
    "Friend Info Item：40K_dropdown_bg 九宫(23,20,23,20) tint(0.981,0.469,0.356)；状态点、名字、Show Profile/Challenge/Delete 三个图标钮 dx=-224.771/-133.8/-42.829。",
    P+"GameObject/Friend Info Item.prefab；"+O+"FriendUIElementWarpforge.cs:9-116",
    "按相同按钮位置、图标、底色、45px 名字、状态点建节点；列数=floor((内容宽-pad+gap)/(cell+gap))。",
    R+"FriendsTab.cs:301-425",
    "一致","已可用（需先有数据）","P2","保留；注入两条好友后用截图并排核对行高、图标、头像缺失时的布局。")
add("F06","好友","好友排序",
    "FillInFriendsContainer 先按 name 降序 OrdinalIgnoreCase，再稳定按 Connected 优先（其余保持相对序）。",
    O+"FriendsTab.cs:223-262,263-342",
    "副本上 SortByName(降序忽略大小写) 再稳定 SortByConnected(在线优先)；不改源表。",
    R+"FriendsTab.cs:427-454",
    "一致","已可用（需先有数据）","P2","保留；补断言在线/离线混排、同名大小写、同状态相对序。")
add("F07","好友","好友在线状态来源",
    "每一行调 ChatGlobalManager.GetPlayerStatus(friend.id)；Connected 亮绿、Away 另一色、Disconnected 切 offline 图；状态来自远端在线服务。",
    O+"FriendUIElementWarpforge.cs:54-96,117-146；FriendsTab.cs:234-261,405；ChatGlobalManager.cs:1020",
    "Friend.Status/Online 本地字段驱动，ConnectedColor/AwayColor 已实现；生产无状态更新者、无种子。",
    R+"FriendsTab.cs:495-540；SocialData.cs:34-49",
    "自设计占位","需本地模拟","P2","保留数据驱动 UI；新增 🔶本地在线状态表（脚本化 Connected/Away/Disconnected 或离线规则），状态变化重建/刷新行并同步好友红点。")
add("F08","好友","行内查看资料",
    "FriendUIElementWarpforge.ClickProfile→PlayerProfileMenuContext(friend.id)→OpenWindow<PlayerProfileMenu>，看的是对方资料。",
    O+"FriendUIElementWarpforge.cs:109-116",
    "按钮只有 Say：本地没有好友数据所以记录日志；不打开任何窗。注：复刻已有 PlayerProfileWindow.CreateFor，可开对方的窗但六页仅提示无数据；CreateForBot 可显示本地机器人资料。",
    R+"FriendsTab.cs:416-417；PlayerProfileWindow.cs:274-280,598+",
    "缺失","需本地模拟","P1","改为打开真实 PlayerProfileWindow：先接 CreateFor(mgr, friend.Name)；为演示补 🔶SocialProfile 快照（名字/头像/标题/常用战将/段位）给六页供数，不再用日志代替。")
add("F09","好友","行内挑战",
    "ClickChallenge→FriendsTab.StartChallengeWithUser(friend.name, friend.id)→PlayerDuelPopUpData 保真姓名与 PlayFabId→OpenStartChallengeWindow。",
    O+"FriendsTab.cs:80-85；FriendUIElementWarpforge.cs:98-103；ChallengeManager.cs:62-67",
    "行内 Challenge button 只有 Say；根本没调 ChallengeManager；只有搜索框右侧 Instant duel 才开弹窗且 PlayerId 为 null。",
    R+"FriendsTab.cs:418-420,647-667；ChallengeManager.cs:271-285",
    "缺失","需本地模拟","P1","行钮调用同一个 ChallengeManager.OpenStartChallengeWindow，并传入 friend.Name 与 friend.Id；弹窗层再按 S3 的挑战策略处理。")
add("F10","好友","删除好友",
    "ClickDelete→DeleteFriendOpenPopup：文案用 Demo/FriendsMenu/DeleteFriendConfirmation 填入名字，确认钮 Demo/FriendsMenu/DeleteFriendButton，取消 Demo/MainMenu/CancelButton；确认后 DeleteFriendFromList 移除、刷新列表并上传 FriendsData。",
    O+"FriendsTab.cs:446-497；FriendUIElementWarpforge.cs:104-108",
    "行内 Delete 只有 Say 要服务器；不弹确认、不移表、不落盘。",
    R+"FriendsTab.cs:421-423",
    "缺失","需本地模拟","P1","弹官方确认（三键照原版），确认后 SocialOfflineStore.RemoveFriend→移除+保存+刷新+badge；取消不变。")
add("F11","好友","空列表与好友请求界面边界",
    "好友 Content 静态 0 子节点；无空态文案、无独立「收到的好友申请」列表或接受/拒绝钮。添加成功由 AddFriendToList 直接回填 Friend 列表；好友挑战挂起由顶栏挑战钮另走确认。",
    P+"Social Submenu Variant.prefab Friends Container；"+O+"FriendsTab.cs:263-342；ChatGlobalManager.cs:3101-3109；ChallengeManager.cs:160-240,337+",
    "无好友时 ClearList 后留白、不编空态；无好友申请页签；PendingPracticeMatches 驱动顶栏挑战确认。",
    R+"FriendsTab.cs:301-324,456-474；ChallengeManager.cs:337+",
    "一致","已可用","P2","不要凭空加「申请列表」；若要本地模拟收到请求，用原版已有的 PendingPracticeMatches + 顶栏挑战确认流程。")

# ---------------- 聊天 ----------------
add("C01","聊天","聊天窗的首次可达性",
    "主菜单 ChatPreview(channelType=0 Global) 与已入盟联盟页 ChatPreview(channelType=1) 是入口；预览只有在订阅频道收到至少 1 条消息后 Show；正常有服务端的 Global 列表会推消息。",
    O+"ChatPreview.cs:76-84,193-330；"+P+"MainMenu Warpforge.unity / Social Submenu Variant.prefab 的 ChatPreview；旧调查 普查产出_0927/聊天窗与挑战弹窗.md §D·2/D·3",
    "主菜单预览 Build 末尾 SetChatPreviewVisible(false)+UpdateChatPreviews；生产 SocialData.ChatMessages 初始为空且无种子/推送，MainMenuRuntime.UpdateChatPreviews 只在该 Build 和显式调用，ChatSend.Send 不调用。MemberVariant 恒隐藏。⇒ 正常新档 UI 无可见聊天入口，只能测试/代码直开。",
    R+"MainMenuRuntime.cs:2328,2373,2381-2388,3814-3824；ChatPanel.cs:1133-1139；AlliancesTab.cs:149",
    "偏离","需本地模拟","P0","离线启动时载入 🔶本地模拟 Global 历史（至少 1 条且明确标为离线样例），使原版预览机制自然亮起；本机发送后调用 MainMenuRuntime.UpdateChatPreviews；联盟入盟后同理点亮联盟预览。不要简单改成永久常显图标。")
add("C02","聊天","主菜单预览内容与刷新",
    "ChatPreview.UpdatePreviews：仅本实例 channelType 对应频道、messages>0；取最后两条按 PlayerName+Message 填两行；首次收消息先 Show 再补播动画。预览条目文字为绿色名字+正文。",
    O+"ChatPreview.cs:193-330；ChatPreviewMessage.cs:16-60",
    "UpdateChatPreviews 取 SocialData.ChatMessages 最后两条 Global，SetPreviewRow，ShowChatPreview；但发送本地回显后无人调用；构建初无消息保持隐藏。静态位置/颜色/动画参数已有大量原版取证。",
    R+"MainMenuRuntime.cs:2373,3759-3824；ChatPanel.cs:1133-1139",
    "偏离","需本地模拟","P0","SocialOfflineStore/ChatSend 每次入站或本机发送后发 ChatUpdated(channel)，MainMenuRuntime 与联盟页订阅并刷新；空历史保持原版隐藏。")
add("C03","聊天","联盟页 ChatPreview 按钮",
    "只在 AllianceMemberVariant 内，channelType=1；订阅联盟频道收到消息后可见；点击开 ChatPanel 且 startingChannel=Alliance。",
    P+"Social Submenu Variant.prefab ChatPreview；"+O+"ChatPreview.cs:99-140,314-336",
    "AllianceMemberTab.BuildChatPreview 建节点、MsgRow 占位，SetChatPreviewVisible(false)；全 Shell 无调用 true；即使按钮可见，其 Hit 调 Win.OpenChat→固定 Alliance。Member variant 本身生产不可达。",
    R+"AllianceMemberTab.cs:994-1045；SocialWindow.cs:273-300",
    "仅静态壳","需本地模拟","P1","入盟并显示 MemberVariant 后，由联盟频道消息更新两行并在非空时显示；持久化 channelType=1 传入 ChatPanel；空频道仍隐藏。")
add("C04","聊天","频道集合、页签生成与可见条件",
    "ChatGlobalManager.Initialize 总订阅 Global(id='Global')；仅 IsInGroup 时再订阅 Alliance(id=CurrentGroupId)。ChatPanel.SetupTabs 遍历 subscribedChannels，Alliances 功能关时跳过 ChatRoom.Alliance；标签名=ChannelId、图标按 Global/Alliance，最多 2 键。",
    O+"ChatGlobalManager.cs:1029-1062；ChatPanel.cs:566-650；旧调查 §D·1/D·4",
    "ChatPanel.Channels 固定 {\"Global\",\"Alliance\"}，无论是否入盟、FeatureChecker 是否关都建两键；标签硬印 Channels[i]；未入盟也能在 Alliance 频道本地发送。",
    R+"ChatPanel.cs:115,129-144,175-214,513-531",
    "偏离","需本地模拟","P0","改 Channel 模型为 {channelId, ChatRoom type, label}；Global 恒在；Alliance 仅 IsInGroup 且 FeatureChecker.Alliances 为真时订阅/建页/可发；入退盟重建页签，起始频道无效时回 Global。")
add("C05","聊天","聊天窗外观与关闭",
    "ChatPanel Popup、Canvas、closeOnESC；压暗 alpha 0.518 点击外关；右侧 Chat背景、左侧两橙色页签 165×157.684；输入条、发送40×40、关闭钮 74.386×75.605、5 行选项面板静态全建、出厂隐藏。",
    P+"ChatPanel.prefab；旧调查 §A；"+O+"ChatPanel.cs:224-463,499-565",
    "按同一坐标/九宫/tint/命中建窗；点背景、关闭图标、ESC 关闭；选项面板默认关、切页收起。",
    R+"ChatPanel.cs:61-228,229-345",
    "一致","已可用（需入口）","P2","保留；聊天可达后做 1600×900 与 1920×1080 实拍，核对文字本地化、层级、关闭后重开重建。")
add("C06","聊天","输入盒、长度、空白与快捷键",
    "InputField 单行 CharacterLimit=200，占位 MainMenu/Chat/TypeMessage；TMP 富文本清理；空白不发；原版 Update/发送支持 Enter 提交、Shift+Enter 不提交；发送后清空。",
    P+"ChatPanel.prefab；"+O+"ChatPanel.cs:184-216,651-655,687-715；ChatGlobalManager.cs:1540-1587",
    "TextInputField 限 ChatSend.CharLimit=200；StripRichTextTags 黑名单18种标签；IsNullOrWhiteSpace 不发；Shift+Enter 不发；EndEdit+Clear。",
    R+"ChatPanel.cs:265-287,1040-1145",
    "一致","已可用（需入口）","P2","保留；补 Enter、Shift+Enter、200/201字、纯空白、富文本标签实测断言。富文本清理是自维护黑名单而非原版工具，后续可做逐字符对拍。")
add("C07","聊天","消息行模板",
    "ChatMessageRow 自适配高度；己方绿名右对齐/时间左，对方镜像；左右内边距相差35px；WF_9Sliced 圆角背景；头像+边框；名字/时间18px，正文22px；新消息0.3s上滑10px；15s刷新相对时间。",
    P+"GameObject/ChatMessageRow.prefab；旧调查 §A·2；"+O+"ChatMessageUI.cs:116-256,257-269",
    "ChatMessageRow.Build 用 Player/Friend Header，Sender/Time/Profile border/Message；己方蓝暗底、对方红暗底；ChatTab 自建动态行高度、新消息SlideDuration0.3/Offset10、TimerRefreshSeconds15。",
    R+"ChatPanel.cs:802-930；ChatTab.cs:137-415",
    "一致","已可用（需入口/数据）","P2","结构/行为已落地；气泡两色的原版运行期常量未在本次静态反编译中取到，列为观感待实拍，不凭印象判错。")
add("C08","聊天","消息类型与文本生成",
    "ChatMessageType 0..160 共17种；Message/Announcement 取 msg 或译文；Join/Leave/Kick/Promoted/Demoted 用 SocialMenu/Alliances/Messages/{Type} 占位符；DeckShare 解析卡组名；其余类型无显示文本分支。",
    O+"ChatMessageType.cs；ChatMessageData.cs:138-270；官方词条 SocialMenu/Alliances/Messages/*",
    "常量17种齐；SocialData.Text 对 Message/Announcement、Join/Leave/Kick/Promoted/Demoted、DeckShare 有分支，其余空串；中文占位符替换与 RoleText 已实现。无生产事件生成者。",
    R+"SocialData.cs:140-183,285-384",
    "一致","可纯本地（函数）；事件需本地模拟","P2","函数层保留；本地联盟动作成功后由 Store 追加 Join/Leave/Kick/Promoted/Demoted 事件消息，走现有格式化，让联盟聊天有原版系统行。")
add("C09","聊天","发送、广播与对端接收",
    "TrySendMessage→ChatGlobalManager.SendChatMessage：长度≤200、IsMessageRepeated 去重、ChatClient.PublishMessage(channel,json) 广播；发布后本机也 ProcessReceivedChatMessage，入缓存、更新界面与预览；另可 ShareDeck 发送 DeckShare。",
    O+"ChatPanel.cs:687-715；ChatGlobalManager.cs:1540-1648,1800-1870,3112+",
    "ChatSend.Send 直接 new ChatMessage{Mine=true,Sender=ProfileData.PlayerName,Text,Channel}→SocialData.ChatMessages.Add→RefreshMessages；只本进程本页回显，不发布、不加 ChatCache、不落盘、不触发主菜单预览；Static 列表重启丢失。",
    R+"ChatPanel.cs:1094-1145；SocialData.cs:140-183；ChatCache.cs:218-241",
    "自设计占位","需本地模拟","P1","保留本机回显；改走 SocialOfflineStore.Send(channel,msg)：去重/屏蔽/上限后持久化并广播 ChatUpdated。真实跨端投递属 Photon 远端，不改口为已实现；若做联机需单列协议。")
add("C10","聊天","聊天记录、历史下载与内存缓存",
    "ChatGlobalManager.DownloadChatHistory(channel) 连远端拉历史；TryCacheMessage/Messages 按频道去重、屏蔽过滤；有订阅推送与缓存同步。",
    O+"ChatGlobalManager.cs:2734-2883,2800-2883,199-?；旧调查 §A/D",
    "ChatCache 以 SocialData.ChatMessages 为后备，MaxCachedPerChannel=100、TryCacheMessage 检查屏蔽并裁旧、LoginTime 比较、去重函数均在；但生产接收路径不存在，Shell 中 TryCache* 零调用；列表仅内存。",
    R+"ChatCache.cs:153-335；全 Shell grep TryCache 零生产调用",
    "缺失","需本地模拟","P1","新增按频道持久化的本地模拟历史（SaveCenter 新键），启动加载；入站与发送统一走 TryCacheMessage；保留100条上限若已对原版核实，否则标明沿用旧实现。")
add("C11","聊天","重复消息闸",
    "SendChatMessage(ChatMessageData) 若 IsMessageRepeated(channel,msg) 则不 Publish，也不 Process 自身。",
    O+"ChatGlobalManager.cs:1589-1648",
    "ChatCache.IsMessageRepeated 已实现（比 LocData/Text/PlayerId/Sender/Type），但 ChatSend.Send 直接 Add 完全绕过；连发两条相同文本会都显示。",
    R+"ChatPanel.cs:1133；ChatCache.cs:190-215",
    "偏离","可纯本地","P2","Send 改调统一入站口并先判重；补「连续两次相同文本只留一条、插入表情/不同类型可过」断言。")
add("C12","聊天","屏蔽玩家",
    "ChatPlayerOptionsPanel.Block：官方 MainMenu/Chat/BlockConfirmation 填发送者名→确认→ChatGlobalManager.BlockPlayer(id) 加 blockedPlayers、上传在线数据、记录分析；收消息 CheckBlockedList 过滤。",
    O+"ChatPlayerOptionsPanel.cs:232-248,356-360；ChatGlobalManager.cs:1661-1707；官方词条 BlockConfirmation",
    "确认框文字硬编码英文 Block this player?；确认后 ChatCache.BlockPlayer(PlayerId) 忽略空ID、去重、SaveCenter(BlockedPlayers) 落盘；CheckBlockedList 只在 TryCacheMessage 里被调用，而生产无 TryCache。",
    R+"ChatPanel.cs:570-577,589-600；ChatCache.cs:15-142,218-233",
    "偏离","需本地模拟","P1","保留本地落盘；确认改 Loc.T(BlockConfirmation) 并填 m.Sender；接入统一入站过滤后，屏蔽立即从本地历史/预览消失且重启仍屏蔽。")
add("C13","聊天","聊天选项：添加为朋友",
    "AddAsFriend：官方 AddConfirmation 填对方名→确认→AddFriendToList(message.playerId)；成功 Add 钮置灰；失败 ErrorCloudscript；已是好友时按钮不可点。",
    O+"ChatPlayerOptionsPanel.cs:74-102,271-297,327-399；官方词条 MainMenu/Chat/AddConfirmation",
    "值为空/已是好友时禁用（依赖 Friend.Id 非空）；确认文字硬编码 Send a friend request?，OK 后只 LogServerOnly，无添加、无成功/失败反馈。",
    R+"ChatPanel.cs:573-577,589-604,649-673",
    "缺失","需本地模拟","P1","复用 F03 的本地 AddFriend(playerId,Sender)；使用官方 AddConfirmation 填名；成功后置灰并刷新好友列表/徽章，失败走原版错误路径或离线明示。")
add("C14","聊天","聊天选项：举报消息",
    "Report：官方 ReportConfirmation 填名字→确认→gameAnalytics.SendReportMessage(playerId,msg+data)。原版这条主要是向分析/后台上报，无本地可见状态改变。",
    O+"ChatPlayerOptionsPanel.cs:250-269,363-370；官方词条 MainMenu/Chat/ReportConfirmation",
    "确认文字硬编码 Report this message?；OK 后 LogServerOnly，不提交任何数据。",
    R+"ChatPanel.cs:573-577,589-604",
    "偏离","仅远端","P3","确认文字改官方键并带名字；确认后的本地日志可保留为🔶离线替代（真实举报提交不可离线还原，不伪造已上报成功）。")
add("C15","聊天","聊天选项：查看资料",
    "ChatPlayerOptionsPanel.Challenge旁的 ShowProfile 由 infoButton 绑定：用 message.playerId 开 PlayerProfileMenu。Prefab 的 Profile 文本挂 Localize mTerm=PlayerProfile/Profile。",
    O+"ChatPlayerOptionsPanel.cs:74-112,223-230,299-305；"+P+"ChatPanel.prefab:4283,4354-4366（同一 GO 1587397909062814）",
    "onOption 收到 act=Profile 走 LogServerOnly；按钮也不本地化：actTerms[4]=null，固定显示英文 Profile。代码注释称 prefab 无 Localize 与实档不符。",
    R+"ChatPanel.cs:355-374,570-581",
    "缺失","需本地模拟","P1","按钮文字 Loc.T(\"PlayerProfile/Profile\")；点击用 OptionsFor.Sender/PlayerId/AvatarArt 打开对方资料快照窗（与 F08 共用）；不得只写日志。")
add("C16","聊天","聊天选项：挑战",
    "Challenge 用当前消息的 playerName 与 playerId 组 PlayerDuelPopUpData→ChallengeManager.OpenStartChallengeWindow(data)。",
    O+"ChatPlayerOptionsPanel.cs:299-305；decomp_full/ChatPlayerOptionsPanel__Challenge.c",
    "硬编码 DuelPopupWindow.Create(wm, \"Everrookie2\")：显示 prefab 调试名而不是消息发送者，丢弃 PlayerId，且绕开 ChallengeManager。",
    R+"ChatPanel.cs:553-567",
    "偏离","需本地模拟","P1","必须改为 ChallengeManager.OpenStartChallengeWindow(OptionsFor.Sender,wm,OptionsFor.PlayerId)（给旧重载加 pid 参数或直调 DuelPopup.OpenStartChallengeWindow）；断言弹窗 MessageText 含真实发送者、PlayerId 传入。")
add("C17","聊天","对每个频道的禁言闸",
    "PlayerDataManager.IsBannedFromChat(ChatRoom) 按频道判；原版 ChatPanel.CheckChatBan：禁言时发送键与输入框都不可交互、呈现官方 ChatBanned 文案；切换频道重查；TrySendMessage/Begin 前再次校验。",
    O+"ChatPanel.cs:184-216,464-497,687-715；PlayerDataManager.cs:7423-7454；官方词条 MainMenu/Chat/ChatBanned",
    "代码有 ChatBanProvider 钩子但全 Shell 无赋值⇒恒不解禁；禁言时只置灰发送钮与改 hint，仍用硬编码英文 You are banned from this chat channel.；Begin/Send 有防御但非原版文案/输入禁用；SaveKeys.ChatBanned/GlobalChatBanned 零引用。",
    R+"ChatPanel.cs:701-717,1040-1070,1094-1125；SaveKeys.cs:46-49",
    "偏离","需本地模拟","P1","把 Provider 接到 🔶本地模拟的频道禁言标志（可用既有 SaveKeys 或明确新键），默认关闭不误伤；View 读官方 Loc.T(ChatBanned)，同时禁输入和发送，切频道刷新。")
add("C18","聊天","点击消息行翻译",
    "Message/Announcement 点击→TranslationService.Translate(msg) 远端；状态 Normal→Translating→Translated，消息尾部显示 (MainMenu/Messages/Translating)，字体材质切绿/米色；失败恢复 Normal。",
    O+"ChatMessageUI.cs:280-385；ChatMessageData.cs:271-322,138+；官方 MainMenu/Messages/Translating",
    "三态常量、BodyText 尾注与字体材质选择已写；OnRowClicked 对 Message/Announcement 只 WarnOnce 不翻译、不置状态。",
    R+"ChatPanel.cs:802-930,1287-1358",
    "缺失","仅远端","P3","真实翻译不可离线还原；保留原文是诚实降级。UI 可预留明确「离线不翻译」提示或可配置本地词典🔶，但不得假装已翻译。")
add("C19","聊天","DeckShare 行",
    "OnMessageClicked 对 DeckShare 解析 locData 末行卡组串→DeckInfoContext(Import)→OpenWindow<DeckInfoPopup>；回调里关 ChatPanel 并点亮/切到 Collection 导航。",
    O+"ChatMessageUI.cs:280-312；ChatMessageData.cs:138-174；旧调查 §D",
    "SocialData.Text 解析卡组名；ChatMessageRow.OnRowClicked 对 DeckShare 导入并打开 DeckInfoPopup(Import)，已真实现；未传原版导入后回调，不替它关聊天/切收藏。",
    R+"SocialData.cs:285-338；ChatPanel.cs:919-995",
    "偏离","已可用","P3","保留本地解析导入；确认并补原版导入成功后的回调（关聊天、切收藏）；无 DeckShare 生产消息时用测试夹具覆盖。")

# ---------------- 联盟 ----------------
add("A01","联盟","未入盟/已入盟两支状态机",
    "AlliancesTab.ToFocus/Refresh：CurrentPlayerCache<=0→只开 AllianceNotMemberVariant 并 Initialize；否则只开 AllianceMemberVariant 并 Initialize。已入盟才有 General/Trophies/ChatPreview。",
    O+"AlliancesTab.cs:11-98；"+P+"Social Submenu Variant.prefab 两分支 m_IsActive",
    "Setup 同时建 Search 与 Member，但随后无条件 Member.gameObject.SetActive(false)；没有按 CurrentPlayerCache/当前联盟判断，也没有入退盟后的刷新入口。即使注入 SocialData.AllianceName/Members 仍只显示未入盟搜索页。",
    R+"AlliancesTab.cs:135-155；SocialWindow.cs:212-233",
    "缺失","需本地模拟","P0","恢复 ApplyMembershipState()：SocialData.GetCurrentPlayerAllianceName 成功→停 Search、启 Member、Initialize 到 General/保留当前页；否则反向；SocialWindow.OnOpen、SocialUpdated 事件均调用。断言入盟/退盟/重启两向切换。")
add("A02","联盟","未入盟页头 Join/Create 双切页",
    "Alliance Header Buttons 两颗 Generic Tab UI Button Search=Join(fs60)、Create=Create(fs60)；Join 页显示 List View，Create 页显示 Create Alliance View；原版只换激活态/页签底图。",
    O+"AlliancesTab.cs；JoinAllianceMenu.cs:440-530；CreateAllianceMenu.cs:149-197；"+P+"Social Submenu Variant.prefab",
    "BuildHeader 建 Join/Create 两键，ShowJoin/ShowCreate 切 _listView/_createView/_detail；标题用 SocialMenu/Alliances/Join、Create；颜色/字号照取证。",
    R+"AllianceSearchTab.cs:11-34,68-180,265-318",
    "一致","已可用","P2","保留；实机点两键确认高亮底图、列表可见性与详情返回（详情态 Join 文案可变 Back）与调研对齐。")
add("A03","联盟","未入盟页：搜索框与名称筛选",
    "List View 右上有 Search Field，占位 MenuDeck/HUD/SearchFilter；searchButton 调 AlliancesManager.GetGroupList(searchText)；回调过滤空/null、MemberCount>0，非空串再按 name.Contains(searchText, OrdinalIgnoreCase)。",
    O+"JoinAllianceMenu.cs:783-875；AlliancesManager.cs:787-798；官方词条 MenuDeck/HUD/SearchFilter=Search／搜索",
    "Search Field 输入回调与 GoHit 都调 RebuildOpenAlliances；OpenAllianceRows 过滤 null、Members<=0、名字不含查询串(OrdinalIgnoreCase)；本地过滤替代远端搜索，行为等价。",
    R+"AllianceSearchTab.cs:385-420,597-627",
    "一致","已可用（需本地数据）","P2","保留；用中英大小写/空/仅空格夹具验证；若原版把搜索词传到服务端做后端搜索，本地等价只覆盖已加载的本地列表，备注为🔶模拟边界。")
add("A04","联盟","开放联盟列表排序与上限",
    "AlliancesController.FetchGroupList/Filtered：先非满员在前(OrderBy IsFull)，再按 lastActivity 的日期降序、rating 降序、成员数降序（成员列表非空取 members.Count，否则 memberCount）。",
    O+"AlliancesController.cs:424-515,565-655（lambda 55-240）",
    "OpenAllianceRows 只按 SocialData.OpenAlliances 插入序收集，无排序；额外自设 MaxOpen=200 截断。成员数直接显示 m.Members/MemberMax。",
    R+"AllianceSearchTab.cs:606-627",
    "偏离","可纯本地","P2","在 OpenAllianceRows 内按原版四段稳定排序（⚠️lastActivity 原版取日期不取时刻）；200 上限标🔶并最好去掉或做成配置。补乱序夹具断言。")
add("A05","联盟","开放联盟行与邀请行（壳、字段、按钮态）",
    "Alliance List Entry：badge、name、region=Language/{region}、Members:、count/max、Ranking 图标+rating、Join 钮；非 Open 或已满禁用，Private 时按钮字改 Privacy/Private。Invitation Entry：Join/Dismiss；成员满时 Join 禁用。两行按钮色/位置取自 prefab，模板均运行时实例化。",
    O+"AllianceListEntry.cs:206-311；AllianceInvitationEntry.cs:289-415；"+P+"GameObject/Alliance List Entry.prefab、Invitation List Entry 根；旧调查 §A·2",
    "BuildAllianceListRow/BuildInvitationRow：同一套 badge tier frame、字段、评分图标、Open且未满才可加入、Private 改字禁用；邀请 Members<MemberMax 才可 Join；行底 40K_dropdown_bg 等几何照原版。",
    R+"AllianceSearchTab.cs:691-890",
    "一致","已可用（需本地数据）","P2","保留；注入开放/私人/满员三行+满员邀请，核对禁用与文案/徽记样式、滚动裁剪。")
add("A06","联盟","接受邀请加入（Invitation Join）",
    "AllianceInvitationEntry.HandleJoin：显 GenericWait 不显可关；AlliancesManager.AcceptInvitation(groupId,cb)→控制器 CloudHandle.AcceptGroupInvitation(1076)→成功后缓存当前公会；按钮回查刷新。",
    O+"AllianceInvitationEntry.cs:375-395；AlliancesManager.cs:1033-1082；AlliancesController.cs:2395-2420；CloudHandle.cs:112",
    "Invitation Join 调 RefuseServerAction，只弹 MessageToast 需要服务器，列表与状态不变。",
    R+"AllianceSearchTab.cs:715-716,1133-1155",
    "自设计占位","需本地模拟","P1","用原版等待→成功刷新流程的 🔶本地权威：移除该邀请、加入目标 Group（若满/已撤则失败）、置当前联盟与成员身份、保存、通知→A01切 Member。")
add("A07","联盟","忽略/拒绝邀请（Dismiss）",
    "HandleDismiss→AlliancesManager.RejectInvitation(groupId)→CloudHandle.RejectGroupInvitation(1077)→从邀请缓存移除并刷新；官方文案 SocialMenu/Alliances/Dismiss。",
    O+"AllianceInvitationEntry.cs:396-416；AlliancesManager.cs:1083-1144；AlliancesController.cs:2421-2459；CloudHandle.cs:113",
    "Reject 钮仅 Say 要服务器；行不消失、徽章不减、不保存。官方中文把 Dismiss 译为「解散」，仍应照用官方词条。",
    R+"AllianceSearchTab.cs:717-718",
    "缺失","需本地模拟","P1","Dismiss→Store.RejectInvitation 移出邀请并保存→刷新 FillInvitations/AlliancesNotificationBadge；不清空其他邀请，不改当前联盟。")
add("A08","联盟","公开联盟加入（Open Alliances Join）",
    "AllianceListEntry.TryJoin：显等待→AlliancesManager.JoinGroup(allianceData,cb)→控制器再拒 privacy>Open 的加入→CloudHandle.JoinGroup(1069)→成功置当前公会、刷新。",
    O+"AllianceListEntry.cs:292-311；AlliancesManager.cs:1258-1329；AlliancesController.cs:2289-2356；CloudHandle.cs:105",
    "Join 钮调 RefuseServerAction；即使 Open 且未满也只弹离线拒绝 Toast，不加入。",
    R+"AllianceSearchTab.cs:751-760,1133-1155",
    "自设计占位","需本地模拟","P1","本地 Join 再验 Open、未满、非当前公会；成功把 BuildCurrentMember 加入成员、置当前公会、保存并切 Member；失败保留原版 Private/满员闸。")
add("A09","联盟","看联盟详情（GeneralDetails）",
    "点行 Info→AlliancesController.GetGroupById(id) 拉完整 Group；AllianceView.Draw 填徽章、名字、Alliance Rating、Draft rating、region/privacy、描述、成员列；详情态底栏 Join 文案变 Back 返回列表。",
    O+"AllianceSearchTab.cs；AllianceView.cs:274-480；AlliancesController.cs:1376-1460；AllianceMemberTab.cs 对应 GeneralDetails；旧调查 §B5",
    "HandleDisplayAlliance 只隐藏列表/显示 GeneralDetails、标题填所选盟名，ShowTabArtNone/JoinLabel变Back；AllianceGeneralDetails.Build 其余字段为占位空/破折号，无描述/评分/成员。",
    R+"AllianceSearchTab.cs:347-380；AllianceMemberTab.cs:1364-1585",
    "仅静态壳","需本地模拟","P1","从本地 Listing/Group 取完整快照填：徽章ID+档、Rating、Draft评分、语言/隐私摘要、描述、成员（按Rating降序）。退回仍走 JoinLabel=Back。")
add("A10","联盟","创建联盟表单（控件、词条、选项）",
    "CreateAllianceMenu：Name input title、Desc input title、Create Alliance Text、价格钮(图标 crystal + 数字)、Select language、Select privacy。语言=GameStaticData.GroupLanguages 14项顺序 Global,English,Chinese,Czech,French,German,Italian,Japanese,Korean,Polish,Portuguese,Russian,Spanish,Turkish；隐私=GroupPrivacy枚举 Open,Private。下拉项分别取词条。",
    O+"CreateAllianceMenu.cs:149-197；GameStaticData.cs:2477-2504；GroupPrivacy.cs；官方 SocialMenu/Alliances/* 词条",
    "BuildCreateView 建齐两输入、价格钮、两标题与 AllianceDropdownBox；SocialData.GroupLanguages 14项顺序一致；PrivacyNames Open/Private；占位/标题用官方键。下拉初始为空白 value=-1。",
    R+"AllianceSearchTab.cs:896-1000；SocialData.cs:422-432；AllianceMemberTab.cs:2293-2460",
    "一致","已可用（表单输入）","P2","几何/选项基本对齐；建议将两个 Create 下拉按 TMP_Dropdown 默认 value=0 显首项并保存选中索引（并在 A12 真正消费）。")
add("A11","联盟","建盟价格显示",
    "createButton.Setup(ConfigManager.GetConfig<AlliancesConfig>().createAlliancePrice)；AlliancesConfig.maxMemberCount 默认20，createAlliancePrice 为 Price 配置；prefab 静态只给图标+数字样例。",
    O+"CreateAllianceMenu.cs:149-157；AlliancesConfig.cs:5-28；"+P+"Social Submenu Variant.prefab Price Display",
    "BuildCreateView 固定文本 \"1000\"+水晶图，不读任何本地配置/价格对象；MemberCap 固定20。",
    R+"AllianceSearchTab.cs:922-940；SocialData.cs:207",
    "偏离","需本地模拟","P2","若取不到原版 AlliancesConfig 实值，UI 的1000须标为 prefab 样例/🔶离线设定；不要声称是真实价格。能从原版配置还原则读配置；本地建盟扣费规则单独列🔶。")
add("A12","联盟","建盟提交、校验、扣费与成功入盟",
    "tryCreate→等待→AlliancesManager.CreateGroup(name,desc,privacy,region,badgeId,minElo,cb)→CloudHandle.CreateGroup(1068)；成功后 SetCurrentGroupCached(newGroup) 并回调，界面进入已入盟状态。具体校验/扣款在服务端。",
    O+"CreateAllianceMenu.cs:199-223；AlliancesManager.cs:1330-1404；AlliancesController.cs:2108-2136；decomp_full/AlliancesController__CreateGroup.c",
    "价格钮回调只把 Name/Description 抄到 LastCreateName/Desc 并 RefuseServerAction；语言/隐私选中值完全不读取、无校验、无创建、无扣费、无入盟。",
    R+"AllianceSearchTab.cs:943-966,1133-1155",
    "仅静态壳","需本地模拟","P1","收集 name/desc/language/privacy及默认徽章，做离线校验（非空/重名等规则若原版查不到须标🔶）；本地钱包能镜像原版价格才扣，否则明示模拟；成功创建 Group、当前用户 Leader、保存、切 Member。")
add("A13","联盟","已入盟 General 面板头图/名称/双评分/摘要/描述",
    "AllianceView.Draw：badge 按 group.badge featuredTrophy；名称；Alliance Rating 用 ratingText.Initialize(group.rating…)；Draft Rating 取 TimedDraftEvent 或默认；摘要 region/privacy 本地化拼接；descriptionText=group.description.Trim()；成员列表由 AllianceMemberList 填。",
    O+"AllianceView.cs:301-480；AllianceMemberList.cs:135-255",
    "GeneralDetails.Build 从 SocialData 只取盟名；评分固定 '-------' 两个占位；摘要固定英文 'English / Private'；描述固定空串；无徽章图/档；成员标题 Count/MemberCap（Cap固定20），成员行能读 SocialData.Members。",
    R+"AllianceMemberTab.cs:1264-1266,1364-1585",
    "偏离","需本地模拟","P1","本地 Group 快照驱动所有字段：rating/draft、region枚举→Language词条、privacy→Privacy词条、desc、badgeId/tier；保持已有颜色/位置。补断言字段变→界面变。")
add("A14","联盟","General 的 Edit 按钮可见权限",
    "Draw 中 Edit 仅在查看当前集团且当前玩家角色>=Admin：位运算判等 Admin(2) 或 Leader(3) 时为真；Member/Moderator 不显示。",
    O+"AllianceView.cs:448-482（role 判据 466-478）",
    "`role = SocialData.SelfRoleId(); chrome.Apply(false, role <= 0 || role >= 2);` → role0/2/3 显示，role1 隐藏：Member 错显、Moderator 错隐。",
    R+"AllianceMemberTab.cs:1511-1512,640-656",
    "偏离","可纯本地","P1","改为 `role >= 2`（Admin/Leader）；补四角色断言 Member无、Moderator无、Admin有、Leader有。")
add("A15","联盟","Edit 进入、取消与保存改动",
    "OnToggleEditClicked：描述可编辑性受 group.blockDescriptionChange/成员权限影响；privacyDropdown.value=group.privacy；languageDropdown.value=IndexOf(GroupLanguages,group.region)；只切换控件。OnEditCancel 复原显隐。OnEditSave：trim 描述→AlliancesManager.UpdateCurrentGroup→CloudHandle.UpdateGroupInfo(1079)，成功回调写回 group/描述并刷新。",
    O+"AllianceView.cs:483-594；AlliancesManager.cs:1526-1555；AlliancesController.cs:2461-2489；CloudHandle.cs:115",
    "进入编辑态仅切控件显隐，下拉不回填当前值；描述 TextInputField 可输入；Confirm 只读取/日志后立即 chrome.Apply(false,true)，不写 SocialData、不改快照、不落盘；Cancel 退编辑可用。",
    R+"AllianceMemberTab.cs:1462-1503,640-656",
    "缺失","需本地模拟","P1","Edit 进入用当前 group 回填两下拉和描述；Confirm 校验后更新本地 Group.desc/privacy/region(按原版实际字段)+保存+刷新摘要；Cancel还原旧值；blockDescriptionChange 权限做原版可测子集或标未取到。")
add("A16","联盟","成员列表头、排序、行字段",
    "AllianceMemberList.Initialize 显示 SocialMenu/Alliances/Members + 成员数/配置上限；按 GroupMember.Rating 降序；行含序号、头像/框、在线点、名字、Role 本地化、Draft Rating、Ranked/Skirmish Rating；自己的行高亮色；点行回调。",
    O+"AllianceMemberList.cs:135-255,351-355；AllianceMemberEntry.cs:159-315；AlliancesConfig.cs:5-28",
    "GeneralDetails 成员列标题官方 Members + Count/20；AllianceMemberRow.BuildAll 两列网格 750×100 gap10/7.22，SortedMembers 按 Rating降序、同分原序；行渲染序号/头像/状态/名字/Role词条/两评分(0或空隐藏)，自己行绿色高亮，点行开选项。",
    R+"AllianceMemberTab.cs:1568-1584,672-780,1753-2210",
    "一致","已可用（需本地数据）","P2","实现已较完整；注意生产填充须同时给 RoleId 与 Role（或统一由 RoleId 推导显示），MemberCap从本地配置取。")
add("A17","联盟","成员行的在线状态",
    "AllianceMemberEntry.RefreshStatus 读远端在线状态（ChatGlobalManager.GetPlayerStatus），并随刷新更新。",
    O+"AllianceMemberEntry.cs:159-315；ChatGlobalManager.cs:1020",
    "AllianceMemberRow.StatusOf：先查测试/注入的 _presence[id]，再 SocialData.ResolveStatus(m)：Status>0直接用，否则 Online→Connected(3) 否则 Disconnected(1)；颜色自设 Green/Away黄。",
    R+"SocialData.cs:600-627；AllianceMemberTab.cs:2160-2195",
    "自设计占位","需本地模拟","P2","已明确标🔶可接受；本地状态表应替代纯Online二值，支持 Away 并随好友/成员/对话状态统一；默认成员 Unknown不冒充在线。")
add("A18","联盟","点成员行的选项面板（可见性、文案、位置）",
    "AllianceMemberOptionsPopup.Initialize 按成员/自己/好友/同公会角色差设定：Challenge!=self；AddFriend!=self且非好友；Profile!=self；Promote=outrank且role<Leader；Demote=outrank且role>Member；Kick=outrank；Quit=self；DEBUG仅调试构建。Admin 的 Promote 文字改 TransferLeadership。面板锚在成员行。",
    O+"AllianceMemberOptionsPopup.cs:330-450；MemberEntry/List 点击接线；官方 SocialMenu/Alliances/{Promote,Demote,KickPlayer,Quit,TransferLeadership}",
    "OpenMemberOptions 传 Name/RoleId/IsSelf/IsFriend/SameGroup=true/MyRole；Apply 规则同左；窗口按行中心锚定。缺陷：HasData且role==2只打日志说该换TransferLeadership，未实际改写 Promo 文本。",
    R+"AllianceMemberTab.cs:1975-2003,2122-2210；AllianceMemberOptionsPopup.cs:463-502",
    "偏离","可纯本地","P2","补 `_btnTexts[IPromote].SetText(Loc.T(role==2?TransferLeadership:Promote))` 在 HasData 分支；RoleId缺省由Role推导；补四角色×自/他×好友矩阵断言。")
add("A19","联盟","选项面板：挑战/资料/加好友/提升/降级/踢出/退出",
    "Challenge→带成员名+id开Duel；Profile→对方资料窗后关面板；AddAsFriend→AddFriendToList(member.id)，成功后按钮灰；Promote/Demote/Kick/Quit→置灰相应钮+GenericWait→AlliancesManager.SetMemberRole(newRole=role±1)/KickMember/ExitCurrentGroup→成功 HidePopUp(force)+Close。仅 Promote 到 Admin(Leader位) 先弹 ConfirmTransferLeadership 官方确认（OK/Cancel）；其余不弹自定义确认。",
    O+"AllianceMemberOptionsPopup.cs:452-460,535-648,728-790；AlliancesManager.cs:918-1257,1405-1525；官方词条 ConfirmTransferLeadership/MainMenu/GenericWait/OK/Cancel",
    "OnClicked：Kick/Demote/Quit 先弹硬编码英文确认（Kick this member…/Demote this member?/Leave this alliance?），且这些确认并非原版；OK 后全部 LogServerOnly，不改角色/不踢/不退/不加好友/不开资料/不开挑战。",
    R+"AllianceMemberOptionsPopup.cs:505-539；全方法无任何状态写入",
    "自设计占位","需本地模拟","P1","删除杜撰的降/踢/退确认；复用原版官方确认仅用于 Admin→Leader 转移；所有动作调用 🔶SocialOfflineStore 的本地权威方法，成功刷新 Members/AllianceName/角色/徽章并关窗；真实跨账号不同步须注明。")
add("A20","联盟","奖杯定义/进度数据源与默认内容",
    "界面读取 AssetLocator.GetAssets<AllianceTrophyData>()（title/description/reward badge/hideIfNotAchieved/dontShowProgress/challenge milestones）；AlliancesTrophyController.Initialize(groupPoints,playerPoints) 建状态；默认 Default_Trophy.asset：标题 SocialMenu/Alliances/Trophy/Default_Trophy，描述 …/Default_Trophy/Description，reward Default_Badge，challenge targetValue=0 等；已达成数/展示徽章来自数据。",
    O+"AlliancesTrophyController.cs:308-404；AllianceTrophy.cs:30-170,207-307；AllianceTrophiesView.cs:25-285；"+P+"MonoBehaviour/Default_Trophy.asset；官方词条 Trophy/*、Trophies/*",
    "AllianceTrophyModel._defs 出厂 Array.Empty，_states 空，只由 Test 口注入；BuildTrophyRows n=-1→AllianceTrophies(恒0)→0 格；标题回退硬编码 'Featured: Trophy Name'；TrophyCountText 回退 0；徽记映射/框图/格子布局代码齐全但生产无内容。",
    R+"AllianceTrophyModel.cs:35-70,115-150；AllianceMemberTab.cs:499-600,1098-1125",
    "仅静态壳","需本地模拟","P2","至少从原版 Default_Trophy.asset 填 Defs（id Default_Trophy、官方标题/描述键、reward Default_Badge、hide=0、dontShowProgress=0、IsFeatured=true当默认），状态 groupScore/tier 按原路径；其余15个 Trophy_* 缺完整 SO，查不到不得编数值；用🔶演示进度时明确标注。")
add("A21","联盟","奖杯格弹窗/选中",
    "点格 HandleTrophyClick→打开 TrophyInfoPopup，参数为当前 AllianceTrophy；格子有选中高亮，featured 自动选中。",
    O+"AllianceTrophiesView.cs:285-303；AllianceTrophyEntry.cs:127-197；TrophyInfoPopup 原类",
    "OpenTrophyPopup 用 def/st 组 TrophyView 调 TrophyInfoPopup.Open；def null 时仍开空壳；高亮/选中/进度条已写。但生产 n=0 无格可点，TrophyInfoPopup 文件注释亦承认本地走不到。",
    R+"AllianceMemberTab.cs:683-900；TrophyInfoPopup.cs:54,277",
    "仅静态壳","需本地模拟","P2","随 A20 注入默认/模拟奖杯后可达；验收点格开窗、名称/描述/进度与当前格一致，未达成隐藏规则生效。")
add("A22","联盟","通过对方资料页邀请入盟/取消邀请",
    "原版另有一个玩家资料页的 ProfileAllianceTab/ProfileTab：若查看者有权限，按对方与当前盟关系显示 InvitePlayer／CancelInvitation（SocialMenu/Alliances/InvitePlayer、CancelInvitation），点击 AlliancesManager.InvitePlayer/CancelInvitation→CloudHandle 1078/1080。",
    O+"ProfileTab.cs:168-301,336-356；AlliancesManager.cs:1625-1725；AlliancesController.cs:2490-2537；CloudHandle.cs:114,116；官方 SocialMenu/Alliances/{InvitePlayer,CancelInvitation}",
    "复刻 Shell 对 InvitePlayer/CancelInvitation 零调用；仅有 SocialData.ChatMessage.TypeInvitePlayer 常量；其他玩家资料页也打不开（F08/C15）。",
    R+"SocialData.cs:140-168；全 Shell grep InvitePlayer/CancelInvitation 无生产实现",
    "缺失","需本地模拟","P2","在 F08 的对方资料快照窗/联盟上下文补邀请与取消按钮与官方键；本地写 InvitePlayerToGroup 模拟邀请/取消状态；无权限或不在盟不显示。")
add("A23","联盟","轮抽联盟活动分面板（相邻域）",
    "AlliancesEventScorePanel.Initialize 取 IsInGroup、allianceName、eventScore、milestone thresholds、leaderboardId：在盟显示盟名+进度条+排行榜钮；不在盟显示 JoinAlliance text/Join Alliances Button/Leaderboard Button；Join 钮关窗并点亮 Social。",
    O+"AlliancesEventScorePanel.cs:56-198；AllianceScoreBar.cs；AllianceEventScoreInfo 原类",
    "DraftModeWindow 调 AllianceEventScorePanel.Create 后固定 SetInAlliance(false) 且 SetLeaderboardId(null)；Create 末尾默认 SetInAlliance(true)、SetLeaderboardId(null)；分数/阈值生产未喂；Join 按钮文字用 MenuDeck/HUD/SearchFilter(Search)，原版 prefab 该按钮真值未在本轮复核。",
    R+"DraftModeWindow.cs:4237-4246；AllianceEventScorePanel.cs:185-321",
    "偏离","需本地模拟","P2","把 DraftMode 的固定 false 改读本地联盟状态；在盟填 Group.Name、eventScore、thresholds、leaderboardId（取不到就不要伪造榜ID，保留隐藏）；Join 跳转已实现。此项属轮抽/联盟交叉，不列社交窗主验收。")
add("A24","联盟","战斗内 Alliance Panel（相邻域）",
    "点战场对手名牌弹 Alliance Panel：名字、称号、联盟徽章/名称、个人与联盟评分；无联盟时显示 NotInAnAlliance；数据来自对手 PlayerProfile/BattleAlliancePanel.Open。",
    O+"BattleAlliancePanel.cs（原版）；decomp_full/BattleAlliancePanel__Open.c（复刻注释引）；"+O+"AlliancePanelWindow? 原类为 BattleAlliancePanel",
    "BattleDriver.ClickAllianceHud 已接线，但只传 AlliancePanelName、title空、alliance空、badge null、playerScore/allianceScore=-1；敌人名对机器人取 FoePlateText，人机天然无联盟资料。U35 面板自身支持完整 Apply；非空数据时能显示评分。",
    R+"Battle/BattleDriver.cs:6014,6680-6690；Shell/AlliancePanelWindow.cs:884-900,1081-1172",
    "自设计占位","需本地模拟","P2（相邻）","人机显示空联盟/空评级是离线简化；联机若取得对手资料/联盟快照，应把 title/alliance/badge/评级传入 Open。此窗不在社交入口内，建议单独验收，不与 A01-A19 混计。")

cols = ["id","dom","feat","orig","oref","rep","rref","status","offline","pri","rec"]
with open(os.path.join(H,"findings.tsv"),"w",encoding="utf-8",newline="\n") as f:
    f.write("\t".join(cols)+"\n")
    for r in rows:
        for k in cols:
            assert "\t" not in r[k] and "\n" not in r[k]
        f.write("\t".join(r[k] for k in cols)+"\n")

def esc(s): return s.replace("|","／")
def table(ids):
    out=["| ID | 功能/元素 | 原版值·行为（出处） | 复刻现值（出处） | 状态 | 离线可用性 | 优先级 | 建议改法 |","|---|---|---|---|---|---|---|---|"]
    for r in rows:
        if r["id"] in ids:
            out.append("| "+" | ".join([r["id"],esc(r["feat"]),esc(r["orig"])+"<br>`"+r["oref"]+"`",esc(r["rep"])+"<br>`"+r["rref"]+"`",r["status"],r["offline"],r["pri"],esc(r["rec"])])+" |")
    return "\n".join(out)
groups=[("en",[r["id"] for r in rows if r["dom"]=="外壳"]),("fr",[r["id"] for r in rows if r["dom"]=="好友"]),("ch",[r["id"] for r in rows if r["dom"]=="聊天"]),("al",[r["id"] for r in rows if r["dom"]=="联盟"])]
for name,ids in groups:
    open(os.path.join(H,"table_"+name+".md"),"w",encoding="utf-8",newline="\n").write(table(ids))
from collections import Counter
print("rows",len(rows)); print(Counter(r["status"] for r in rows)); print(Counter(r["pri"] for r in rows)); print([(n,len(ids)) for n,ids in groups])
