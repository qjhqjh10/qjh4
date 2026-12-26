# D 域（社交 + 联机/匹配 + 网络状态）· 运行时动态探针/工具全域覆盖调查

- 调查时间：2026-12-26 约 22:40–23:05（工作树快照，只读）。调查者：只读子代理（未改源码/资料/账本、未跑游戏/Unity/构建/git/测试）。
- 范围：原版游戏 D 域 = 社交（好友/聊天/联盟/对方资料社交入口/邀请/挑战）+ 联机与匹配（在线入口/匹配/房间/好友挑战/2v2/选秀联机/断线重连/离线回退）。调查口径：**最终以运行时新数据为准**，所以本件只回答三件事：D 域到底有哪些部件；每件现在有没有探针/工具能读到运行数据；缺口怎么补。
- 重要时点：本件写作时**通用运行时探针底座正在并行施工中**（见 §1.4），其文件在 22:53–22:54 仍在变；本件按「此刻读到的状态」记，不把在建底座算成任何 D 域条目的现成覆盖。
- ⚠️ 只读核对不等于运行：本件里「已实现」只表示代码在/typecheck 输出为 0 error（读的是别人写出的日志），**没有任何一项 D 域新功能被本轮运行验收**。

## 0. 结论先行

1. **D 域共清点 74 项**：社交 54（SOC 7 / AL 未入盟 7 / AM 已入盟 9 / FR 好友 9 / CH 聊天 17 / DU 好友挑战 5）· 联机与匹配 16（MP）· 网络状态与离线回退 4（NET）。另有 **5 类「原版不存在、离线 mod 或旧 D4 自设计」的扩展**（EXT）单列、不计入 74。
2. **原版/离线侧判定**：✅专用完整 10 · 🟡仅通用树/截图等 34 · ⛔原版线上已关不可采 30 · ❌0 · 🚧0。**10 条 ✅ 全部来自 E:/warpforge 离线 mod + 自建 Photon 兼容服务/HTTP 队列的自设计联机线**（MatchClientProbe / DisconnectPopupProbe / OpponentLeftProbe / ServerErrorPopupProbe 等），**不是 vanilla 线上 golden**。真正的 vanilla 运行观察只有 446 轮留下的 Alliances 未入盟页与 Friends 空态（截图 + 通用树，属 L3 且环境是 mod+fake server）。
3. **复刻侧（D4 `Unity/MyGame` 外壳）判定**：✅0 · 🟡17（全部是旧 Editor 自检/静态断言，没有 Player 运行 trace）· 🚧48（通用底座在建、D 域零适配器、零场景、零运行证据）· ❌9。**两端都有运行数据、可做 L4 对拍的条目 = 0**。
4. **社交施工刚回交（22:36–22:46）**：新增 `SocialOfflineStore.cs`(618行)、`SocialData.AllianceRuntime.cs`(1170行)、`SocialProfile.cs`(44行)、`AllianceGeneralBinding.cs`(201行)，并改 FriendsTab/ChatPanel/AlliancesTab/AllianceSearchTab/AllianceMemberTab/AllianceMemberOptionsPopup/AllianceTrophyModel/ChallengeData/ChallengeManager/SocialData/MainMenuRuntime + 新测试 `SocialAlliance_Assert.cs`(81,833 B)、`SocialChatFriends_Assert.cs`(56,159 B) 等。22:47 `typecheck_all_agents_final.txt` 只说明运行时 0 error、编辑器 0 error；**`s446_accept` 里最近的 Editor/PlayerBuild 日志在 21:00–21:17，早于社交改动；未 Editor 运行、未重建 Player、未实机 → 全部「刚交回未验」**。
5. **社交回交里最容易被误当原版的三处 🔶 自我设计**：① 新档首启自动播种（3 好友 Connected/Away/Disconnected、2 条 Global 聊天、1 条联盟邀请 + 3 个开放联盟）——名字是合成英文名/带「（离线样例）」，不是原版数据；② 联盟的接受/拒绝/加入/创建/编辑/升降/踢人/退盟/转交/徽章全部是本地权威模拟（不扣费、不校验余额、角色/继任/目录回流规则自定）；③ 聊天/禁言/好友均本机模拟，不跨账号。验证报告里必须把这些记为 `🔶 离线模拟`，对拍时先分清「骨架/样式」与「种子数据值」。
6. **复刻侧联机现状比通常印象严重**：`Net/`（NetSession/NetMatchmaking/NetBattle/NetProtocol/NetApply/NetChat，12 文件约 690 KB）是 9–11 月自设计的 P2P 1v1 栈，只被 Editor 测试（NetSelfTest / NetBattleTest / 各 Assert）调用 `StartHost/CheckConnection`；**会话441「设置回 vanilla」把自设计的联机页和 Online Button 整页撤除后，生产 UI 已没有任何入口能建立 P2P 会话**（全仓 `StartHost/NewTcp()/CheckConnection` 的非 Editor 调用 = 0）。于是各模式窗里的 `NetMatchmaking.TryStart` 永远拿不到会话，落回 12 秒等 bot；好友挑战 DuelPopup 的 Skirmish/Classic 仍只 `Debug.Log("…要服务器…本地开不了")`。2v2、房间浏览、混战、选秀真人 PvP 在 D4 复刻里没有产品实现（只在离线 mod 线或旧 Editor 测试里有）。
7. **聊天在离线原版客户端上不可当 vanilla oracle**：`ChatBanProbe` 默认安装并封禁原版 `IsBannedFromChat→true + OpenChat/ChatPanel.Open/ShareDeckOnChat`（446 轮 `chatban.tsv`：`7 hooks; share=kept chat=blocked`）；`ChatProbe` 是 opt-in 的本地模拟（`WF_OFFLINE_CHAT_ALLOW=1` 且 `WF_OFFLINE_CHAT_LOCAL=1`，F8 开窗 + 注入假消息 + 不连 Chat），被用户口径禁止、默认不装；顶部信封是离线 mod 自建收件箱（`12_chat_open_from_original.png` 是 5 封离线邮件不是 ChatPanel）。`NavSocialProbe` 还在游客态隐藏社交入口（446 轮 `navsocial.tsv`：`logged=show initialLogged=1`）。离线 PC 的社交运行数据只能作「原版 UI 壳在 mod/fake-server 数据下」的 L3 观察。

## 1. 口径、五条运行线与判定码

### 1.1 五条运行线（本件所有「运行数据」都标明来自哪条）

| 线 | 是什么 | 能运行吗 | D 域能拿到什么运行数据 | 不能冒充什么 |
| --- | --- | --- | --- | --- |
| L-原版官方线上 | 原版客户端 + PlayFab CloudScript + Photon Realtime + Photon Chat（Exit Games 托管） | ❌ 官方已关服，连不上 | 无新数据；只有关服前的历史资料/官方参考图 | 不能把离线 mod 的行为说成原版线上真值 |
| L-离线PC | `E:/warpforge/game/Warpforge.exe` + `WfOfflineProbe` + 本地 `server.py` 假服务端（可加自建 Photon 兼容服务、LAN 房主、云端 `/__chat` 中转） | ✅ 可运行；本次未跑；446 轮 22:38–22:41 有实跑证据 | 大部分原版 UI 壳的树/截图（通用）；自设计联机探针 TSV（专用） | 被 mod 改过的面（聊天、账户、设置、商店、资料等）不是 vanilla；联机是自设计协议/服务 |
| L-离线安卓 1.5 | `E:/warpforge/10_安卓离线重建/src/*.js`（chat/friends/alliance/duel/reconnect/photon/mmqueue/draft…）+ `wf_android_watch.py` 看门狗 | 设备 A 可测（本子代理没碰） | wf.log 增量、状态文件；同样多为本地/云端自设计 | 同 L-离线PC；不计入 D4 复刻状态 |
| L-D4复刻 | `Unity/MyGame` 的 `CardPresentation`（新 Shell 自绘）→ PlayerBuild `_tmp_view/player/WarpforgePlayer.exe` | 旧构建可跑；**社交新改动未重建**；D 域没有 Player 运行 trace | 仅旧 Editor 断言；通用探针底座刚在建 | Editor 绿 ≠ Player 运行；静态审计「一致」≠ 运行验收 |
| L-旧D4 P2P | `CardPresentation/Net/*` + `BattleDriver` 联机钩子（自设计 TCP P2P） | 生产入口已撤；仅 Editor 自检会调 | Editor 自检输出/静态代码 | 不能记成「复刻已可联机」 |

### 1.2 判定码（用户口径）

- ✅ **专用完整**：有专门为该部件写、能读运行数据的只读探针/工具，且已有该部件动态证据（离线 mod  Enforcement+Fake 的探针也算「离线线专用」，但表内注明非 vanilla）。
- 🟡 **仅通用树/截图或 Editor 自检或服务器日志**：只能靠 `wf_agent tree/press`、`wf_click shot`、Editor batch 断言、`.tsv` 宽日志、或复刻旧 Editor 自检；无该部件专用运行采集。
- 🚧 **在建通用底座**：`ShellRuntimeProbe` / `ShellRuntimeOracleProbe` / `wf_runtime_run.py` 在写但未完成、D 域无适配器/场景/样本；该条没有自己的运行证据（实现可能刚回交或仅有旧 Editor 自检）。
- ❌ **无**：没有探针也没有可采运行路径（或复刻连实现都没有）。
- ⛔ **原版线上已关不可采**：真值只在已关的 PlayFab/Photon 线上；离线 mod 只能自设计替代或干脆封掉，不能作 vanilla 运行对拍。表里若离线 mod 有替代观测，写在「原版/离线侧」格里。

### 1.3 路径缩写

- `AUD` = `d:/4/Unity/资料/完全复刻/取证/会话441/social/社交域原版对照静态审计_1226.md`（条目号 S01/F03/C12/A19… 与 `findings.tsv` 57 条一一对应）
- `SHELL` = `d:/4/Unity/MyGame/Assets/CardPresentation/Shell/`
- `CORE` = `d:/4/Unity/MyGame/Assets/CardPresentation/Core/`
- `PROBE` = `E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/`；`MODMAIN` = `…/WfOfflineProbe/ModMain.cs`
- `IL` = `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/<Class>.cs`；`DFCHAT` = `d:/2/tools/decomp_chat/<Method>.c`；`DF` = `d:/2/tools/decomp_full/`
- `RPT446` = `d:/4/Unity/资料/完全复刻/报告/会话446_运行时探针工具盘点与原版实采_1226.md`；`RUN1` = `d:/4/_tmp_view/s446_oracle/run1/`
- `PHASE0` = `E:/warpforge/07_产物/phase0/`；`MPA` = `E:/warpforge/07_mp/a/phase0/`

### 1.4 此刻「通用底座」在建状态（不属任何 D 条目现成覆盖）

| 件 | 位置/大小/mtime | 此刻能做什么 | D 域现状 |
| --- | --- | --- | --- |
| 复刻通用只读探针 `ShellRuntimeProbe` | `CORE/ShellRuntimeProbe.cs` 142,434 B · 12-26 22:54 | schema `wf-runtime-trace/1` side=replica；`WF_RUNTIME_DIR` 门控、默认休眠；LateUpdate 泵读 `control.jsonl`（marker/snapshot/watch_begin/watch_end/ping/stop）；`RuntimeProbeRegistry` 语义键注册表 + 按 path/name/type 查询 Label/ImageQuad/TMP/Image/CanvasGroup/Button/Renderer；只反射读私有字段避开会实例化材质的 getter | 源码检索 `social/chat/friend/alliance/chatpanel/chatpreview/searching/duel` 命中 **0**；无注册语义键、无社交/联机适配器、无场景、无运行输出 |
| 原版通用只读探针 `ShellRuntimeOracleProbe` | `PROBE/ShellRuntimeOracleProbe.cs` 127,968 B · 22:54；`MODMAIN` 已 `Run("ShellRuntimeOracleProbe", ShellRuntimeOracleProbe.Install)` 与 `LateTick`；`bin/WfOfflineProbe.dll` 22:54 已重编 | 同协议 side=oracle，经 Il2Cpp 读真实 uGUI/TMP/Image；`WF_RUNTIME_DIR` 非空才装 | 源码检索 social/chat/friend/alliance/challenge/searching/duel 命中 **0**；无 D 域语义适配器；**尚未按 RUN1 式流程做任何新采**；`game/Mods` 与 `game_b/Mods` 仍是生产 `ba01b6e9…`（22:54 bin 尚未部署/归档到两端） |
| 剧本运行器 `wf_runtime_run.py` | `d:/4/Unity/工具/wf_runtime_run.py` 68,839 B · 22:53 | `--side oracle/replica/both --scenario … --out-root … --probe-dll … --run-name … --dry-run`；真鼠标/键盘走 `wf_click.py`；原版侧备份/还原 DLL；不写场景 | `Unity/工具/wf_runtime/` 目录尚不存在 → 无场景 JSON；未见运行产出目录 `_tmp_view/runtime_probe/` |
| 对拍/像素工具 | `wf_runtime_diff.py`、`wf_pixdiff.py` | 设计方案 §七要求 | 截至调查时 `Unity/工具/` 只有 `wf_shell_diff.py`（只懂 D2 入场动画）与 `wf_shell_run.py`（只复刻、硬编码收藏卡牌）；**新 diff / pixdiff 尚未出现** |

既有 D2 专用件仍在：`ShellTraceProbe`（只 CollectionWindow 入场）、`ShellOracleProbe`（只 `CollectionCard.AnimateIn`）、`wf_shell_diff.py`——**对 D 域零覆盖**。`wf_agent.py` 命令全表 = ping/state/tree/find/click/press/nav/collection/mode/sig/wait/shot/battle-state/battle-start/battle/battle-choose/battle-result/decks/battle-act/battle-use-skill/battle-end-turn/battle-mulligan/battle-wait-result：**没有**好友/聊天/联盟/挑战/房间/匹配队列/断线注入等专用命令；`mode` 帮助里的「在线对战」是离线 mod 注入卡。

## 2. 社交施工回交快照（只读代码/文件时间，不是验收）

### 2.1 改动面（mtime 12-26 22:36–22:46）

| 文件（SHELL/Editor） | 行数/大小 | 本轮可见变化（代码与注释） |
| --- | --- | --- |
| `SocialOfflineStore.cs` 🆕 | 618 | 🔶本地社交仓库：`FriendsData`、`_ours_SocialChat`、`_ours_SocialLocalState` 三键 + 既有 `BlockedPlayers`；EnsureLoaded/BeginTestIsolation/ResetForTest/ReloadForTest；AddFriend(name/id)/RemoveFriend/SetFriendStatus/IsChannelMuted/SetChannelMuted/IsAllianceChannelActive/TryPost/BlockPlayer；样例种子；事件 ChatUpdated/FriendsUpdated |
| `SocialData.AllianceRuntime.cs` 🆕 | 1170 | 🔶联盟本地权威：DTO/`AllianceState` 新键/EnsureAllianceLoaded/Reload/Reset…ForTest/Snapshot/Export/Import；AllianceAcceptInvitation/RejectInvitation/JoinOpen/CreateGroup/Leave/Promote/Demote/TransferLeadership/Kick/UpdateCurrentGroup/UpdateCurrentBadge；AllianceChanged 事件；演示种子；默认奖杯种子；系统消息写联盟频道 |
| `SocialProfile.cs` 🆕 | 44 | 对方资料唯一共用口：`PlayerProfileWindow.CreateFor` + OpenWindow；如实走「别人的资料本地没有」空态分支，不伪造数据 |
| `AllianceGeneralBinding.cs` 🆕/改 | 201 | General 面板字段活句柄绑定（Group 快照→UI） |
| `SocialData.cs` | 649 | 与新 partial 对接（静态表仍为 UI 读源） |
| `FriendsTab.cs` | 773 | Add Friend→`SocialOfflineStore.AddFriendByName`；行 Challenge→`OpenStartChallengeWindow(Name, wm, Id)`；行 Profile→`SocialProfile.Open`；行 Delete→官方确认→`RemoveFriend` |
| `ChatPanel.cs` | 1461 | 活动频道按 `IsAllianceChannelActive()`；发送走 `SocialOfflineStore.TryPost`；Block→`SocialOfflineStore.BlockPlayer`；Add friend→`SocialOfflineStore.AddFriend`；Challenge 用 `m.Sender/m.PlayerId`（去掉 Everrookie2）；Profile→`SocialProfile.Open`；确认文案改官方三键带发送者名；禁言读本地 `IsChannelMuted(ch)`（测试注入 `ChatBanProvider` 优先）；官方 `ChatBanned` 文案 |
| `ChallengeData.cs` | 230 | AddPending/RemovePending/ClearPending 补 `Refresh(typeof(FriendsBadge))`，Social(Friends)红点即时刷新 |
| `ChallengeManager.cs` | 374 | `OpenStartChallengeWindow(opponentName, mgr, playerId)` 带 pid；其余邀约/接受链仍为本地进程事件，未接传输 |
| `AlliancesTab.cs` | 216 | Setup 载入并订阅；`ApplyMembershipState()` 按 `SocialData.AllianceIsMember` 启 Search/Member；订阅 Ensure 全量 |
| `AllianceSearchTab.cs` | 1244 | 打开/接受/拒绝/加入/建盟走 `SocialData.Alliance*`；排序/过滤/详情绑定；错误提示 |
| `AllianceMemberTab.cs` | 3102 | General 绑定刷新、Edit 真回填/保存/取消、权限修为 `role>=2`、成员选项/操作走本地权威、奖杯页头/预览刷新 |
| `AllianceMemberOptionsPopup.cs` | 784 | 选项数值写操作调本地权威；修 Promote/TransferLeadership 文案；成员 id 透传 |
| `AllianceTrophyModel.cs` | 314 | `EnsureAllianceTrophyDefaults` 装原版 `Default_Trophy.asset` 默认定义 |
| `MainMenuRuntime.cs` | 5919 | 行403 `SocialOfflineStore.EnsureLoaded()` 提前到建主菜单前（新档播种 Global 样例→ChatPreview 自然点亮）；ChatPreview 刷新订阅 |
| `Editor/SocialAlliance_Assert.cs` 🆕 | 81,833 B | 计划覆盖：种子/未入盟、Dismiss、接受邀请→Member、Quit、公开加入闸、创建、Edit、五人联盟、升降踢/转交/继任、奖杯；**未见运行日志** |
| `Editor/SocialChatFriends_Assert.cs` 🆕 | 56,159 B | 计划覆盖：仓库种子、主菜单预览与开窗、发送/去重/落盘、选项/Block、禁言、好友与徽章、终态持久化；**未见运行日志** |
| 改测试 | — | `B102ALLY_Assert.cs` 22:42、`B102CHAT_Assert.cs` 22:41、`B102FRIEND_Assert.cs` 22:37、`MainMenuScene.cs` 22:38 同步改动 |

### 2.2 新档默认值（验证对拍前必须知道）

- `SocialOfflineStore.SeedFriends()`：`Vesper（离线样例）` Status=3 Connected、`Kestrel（离线样例）` Status=2 Away、`Bram（离线样例）` Status=1 Disconnected；id = `offline-sample-*`。
- `SeedGlobalChat()`：2 条 `Type=Message, Channel=Global`，发信人 `Vesper（离线样例）`/`Orin（离线样例）`，正文以「【离线样例】」开头；落盘 `_ours_SocialChat`。
- `SeedAllianceDemoState()`：1 条邀请 `Iron Tide`（Private，5 名合成成员，评分 820，徽章 SOR_Forge_Badge tier2）；开放目录 3 条 `Dawn Sentinels`（Open 未满）/ `Crimson…`（Open 满员 20 人）/ `Silent…`（Private 只读）等合成条目，成员名如 Canoness Verity / Captain Aurelian / Warsmith Dravok / Shas'o Kael。玩家初始**未入盟**。
- 归档键（`SaveCenter`，真 Player 根 = `C:\warpforgesave\WarpforgeSave`）：`FriendsData`（既有原版名、payload 自定 `{schema,friends[]}`）、`_ours_SocialChat`、`_ours_SocialLocalState`（muteGlobal/muteAlliance）、`BlockedPlayers`（既有）、`AllianceState`（🔶新键）。**真 Player 运行会写入用户真档**；`SaveCenter.OverrideRoot` 目前只在 Editor 注入，`PlayerBoot` 无可用的存档根环境变量/命令行开关 → 状态变更场景前必须备份恢复真档或先补一个隔离开关（见 §6.6）。

### 2.3 只读代码就能看出的「仍未接上」（动态验收时要预期失败的点）

- `DuelPopupWindow.cs` mtime 11-05 未动：`OnMode` 过 `CanPlay` 闸后只 `Debug.Log("…要服务器…本地开不了")`，**不调用** `ChallengeManager.SendPracticeInvitation`/`OpenDuel`/`NetMatchmaking`。
- `ChallengeManager.SendPracticeInvitation/CancelPracticeInvitation` 只置状态 + 发本进程事件 `InvitationSent/InvitationCancelled`；`AcceptedFriendDuelNotification` 只本地 RemovePending；生产无任何生产者往 `PendingPracticeMatches` 投递 → 收到挑战 UI 只能测试注入。
- 聊天行点击翻译仍是 `Debug.LogWarning(... 远端 TranslationService ...)`，三态视觉只在测试口进入；`Report message` 确认后只本地日志（诚实不冒充上报成功）。
- `DeckShare` 已能解析并开 Import 态 `DeckInfoPopup`，但未传原版「导入后关聊天 + 切收藏」回调；`DeckInfoPopup.ShareDeck`（剪贴板）已实现，`ShareDeckOnChat` 仅日志/toast。
- `SocialProfile.Open` 打开的是真实对方资料窗，但对方六页真实数据无源 → 既有空态；`AllianceMemberOptionsPopup.AddAsFriend` 等是否复用好友仓库、是否即时刷新好友表/徽章需动态核对（代码声称走本地权威）。
- 所有新 Editor 断言尚未运行；旧日志 `_tmp_view/s446_accept/ShellScene.log` 21:06、`MainMenuScene_final.log` 21:14 等早于社交改动，不能记到新社交头上。

## 3. D 域全量层级清单（ID · 部件/交互 · 原版证据 · 复刻状态）

### 3.1 社交跨页 SOC-01..07

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态（D4；22:47 快照） |
| --- | --- | --- | --- |
| SOC-01 | 左导航「社交」入口：FeatureChecker.Alliances 门控、选中态、打开 SocialMenuWindow | AUD S01；`d:/2/…/ExportedProject/Assets/Social Submenu Variant.prefab`；`MainMenuRuntime.cs:859-871,1865` | 会话438 已恢复五颗导航、旧审计「一致」；446 改 MainMenuRuntime:403 接 SocialOfflineStore.EnsureLoaded。**未 Player 运行** |
| SOC-02 | SocialMenuWindow 全屏壳、Alliances/Friends 两页签（165×180、角标 Dy+47.9）、无关闭钮、ESC、单实例复用 | AUD S02；同 prefab；`SocialWindow.cs` | 旧审计一致；SocialWindow.cs 本轮未改；仅旧 Editor 断言 |
| SOC-03 | 社交红点三件：主菜单 SOCIAL(SocialBadge)、Friends 键(FriendsBadge=待处理挑战数)、Alliances 键(AlliancesNotificationBadge=邀请数)、UiBadgeNotificationManager 聚合 | AUD S05、S16 等；`IL/UiBadgeNotificationManager.cs`、`ChatGlobalManager.cs:3101-3109`、`AlliancesManager.cs:1755-1788`；`BadgeNotifications.cs` | 446 补 ChallengeData 三处 Refresh(FriendsBadge)；入退盟/邀请变更接 AllianceChanged；**未运行；角标 alpha/数字无动态读数** |
| SOC-04 | 主菜单右上 ChatPreview（Global=channelType 0）：两行预览、首条消息 Show 动画、点击开 ChatPanel、读后收起 | AUD C01/C02；`IL/ChatPreview.cs:76-84,193-330`；`ChatPreviewMessage.cs`；RUN1 `tree_social_alliance_tab.json` | 446 载入种子 2 条 Global → 预览应自然点亮；发送/入站后订阅刷新。**新档首屏从此不再空；未运行验证动画/点击** |
| SOC-05 | 联盟页 ChatPreview（Alliance=channelType 1）：仅已入盟 MemberVariant 内、两行、点击以 startingChannel=Alliance 开窗 | AUD C03；`IL/ChatPreview.cs:99-140,314-336`；`AllianceMemberTab.cs` | 446 让 MemberVariant 可达并按联盟频道消息更新预览/显隐；未运行 |
| SOC-06 | 通用确认/提示：官方两钮 PopUp（删除好友、Block/Add/Report、TransferLeadership）与错误横幅 MessageToast（缺卡组等） | AUD F10/C12-C14/A19/DU；`IL/WindowsManager.ShowPopUp`、`UIMessageController.ShowError` | 部分确认文案改官方键+填名字；全局样式/压暗/cue 属共享层，未在 D 域运行采集 |
| SOC-07 | 「看对方资料」共用口：好友行 Show Profile / 聊天选项 Profile / 成员选项 Profile → PlayerProfileMenu → 复刻 PlayerProfileWindow.CreateFor(ViewedPlayer) | AUD F08/C15/A19/A22；`IL/FriendUIElementWarpforge.ClickProfile`、`ChatPlayerOptionsPanel.ShowProfile`、`AllianceMemberOptionsPopup.OnViewProfileClicked` | 446 新增 SocialProfile.Open；真实窗体可见但六页为既有空态（对方数据仅在已关 PlayFab）；**无可视/文字验收** |

### 3.2 Alliances · 未入盟分支 AL-01..07

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| AL-01 | Join / Create 双页签切换（高亮底图、面板显隐、详情态 Join→Back） | AUD A02；`IL/AlliancesTab.cs`、`JoinAllianceMenu.cs:440-530`、`CreateAllianceMenu.cs:149-197`；prefab | 旧审计一致；新种子让未入盟首屏有 1 邀请 + 3 目录行；未运行 |
| AL-02 | 搜索框（占位 MenuDeck/HUD/SearchFilter=搜索）+ 搜索钮；按名称 Contains 忽略大小写过滤，空/无效行过滤 | AUD A03；`IL/JoinAllianceMenu.cs:783-875` | 本地过滤；446 后仍无服务端搜索；未运行 |
| AL-03 | Invitations：仅非空显示；行含 badge/name/region/Members x/y/Ranking+图标/评分/Join/Dismiss/Info 命中；满员禁 Join | AUD A05/A06/A07；`IL/AllianceInvitationEntry.cs:289-416` | 446：Join→AllianceAcceptInvitation、Dismiss→AllianceRejectInvitation（官方译名「解散」）；种子有 Iron Tide 一条；未运行 |
| AL-04 | Open Alliances：标题、列表、行字段（badge/name/region/Members/Ranking/rating/Join 或 Private）、Open 且未满才可 Join；排序 IsFull→lastActivity 日期降序→rating 降序→memberCount 降序 | AUD A04/A05/A08；`IL/AllianceListEntry.cs:206-311`、`AlliancesController.cs:424-515,565-655` | 446 按原版四段排序（lastActivity 仅取日期）；Join→AllianceJoinOpen 再验 Open/未满/非当前；未运行 |
| AL-05 | 点行 Info → 未入盟 GeneralDetails（AllianceView 搜索态）：徽章/名/双评分/语言隐私/描述/成员/底栏 Back | AUD A09；`IL/AllianceSearchTab`、`AllianceView.cs:274-480`；prefab 两套 GeneralDetails | 446 由 AllianceGeneralDetails(Variant.Search) 绑定本地组快照（原为占位空/破折号）；未运行 |
| AL-06 | Create 表单：联盟名称、描述、Create Alliance 文本、价格钮（crystal 图标+数字，prefab 样例 1000、真实值在 AlliancesConfig.createAlliancePrice 服务端）、语言下拉 14 项、隐私 Open/Private | AUD A10/A11；`IL/CreateAllianceMenu.cs:149-197`、`GameStaticData.cs:2477-2504`、`GroupPrivacy.cs` | 表单旧已建；446 提交读 name/desc/language/privacy；**不扣费、不校验余额**（🔶明示）；初始下拉回填/呈现未验 |
| AL-07 | 写路径：接受邀请(1076)/拒绝(1077)/加入 Open(1069)/创建(1068) 的等待态、成功入盟、失败回滚、落盘 | AUD A06-A08/A12；`IL/AlliancesManager.cs`、`AlliancesController.cs`、`CloudHandle.cs:103-128` | 全走 🔶 本地权威（角色/继任/目录规则自定）；落盘 `AllianceState`；**未 Editor 运行/未 Player 运行** |

### 3.3 Alliances · 已入盟分支 AM-01..09

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| AM-01 | 已入盟状态机：未入盟↔已入盟双向切换；Info(General/通用) / Trophies(奖杯) 二级页签 | AUD A01；`IL/AlliancesTab.ToFocus/Refresh`；prefab AllianceMemberVariant | 446 新增 ApplyMembershipState + AllianceChanged 订阅；旧「MemberVariant 恒隐藏」已改；未运行 |
| AM-02 | General 头图：FeaturedTrophy 徽章/档、联盟名、Alliance Rating、Draft Rating、语言/隐私摘要、描述（只读态） | AUD A13；`IL/AllianceView.cs:301-480`、`AllianceMemberList.cs:135-255` | 446 AllianceGeneralBinding 从 Group 快照铺字段（原占位 ------- / English/Private / 空描述）；双评分/徽章取值未验 |
| AM-03 | Edit：仅 Admin/Leader 可见；进入回填 privacy/language/描述（blockDescriptionChange 约束）；Cancel 还原；Confirm Trim 后 UpdateGroupInfo(1079) 并刷新 | AUD A14/A15；`IL/AllianceView.cs:448-594` | 446 权限修为 role>=2、Edit 真回填/保存/取消；descriptions 可编辑性约束是否完全实现需验；未运行 |
| AM-04 | 成员列表：标题 Members: N/20、按 Rating 降序、行（序号/头像框/在线点/名字/角色本地化/Draft 与 Ranked 评分/自己高亮）、点击开选项 | AUD A16/A17；`IL/AllianceMemberList.cs:135-255`、`AllianceMemberEntry.cs:159-315` | 行渲染旧已较全；现在由本地成员 DTO 供数（ID/角色/评分/状态）；排序/高亮/在线点未运行验收 |
| AM-05 | 成员选项面板：Challenge/Add as a friend/Profile/Promote(或 TransferLeadership)/Demote/Kick/Quit 的显隐矩阵、文案、锚定 | AUD A18；`IL/AllianceMemberOptionsPopup.cs:330-450` | 446 修 TransferLeadership 文案、传成员 id；显隐矩阵旧实现 + 旧 Editor 断言；未运行 |
| AM-06 | 成员写操作：Add friend、Promote/Demote、Kick、Quit、Admin→Leader 转交（仅此项有官方 ConfirmTransferLeadership）、Leader 退出继任/解散 | AUD A19；`IL/AllianceMemberOptionsPopup.cs:452-460,535-648,728-790` | 446 全部改走 🔶 本地权威；删自造确认、保留转交确认；继任规则自定；未运行 |
| AM-07 | Trophies 页：CurrentActiveBadge(Frame/Badge)/名/已达成计数、TrophyDisplay 列表（高亮/底图/title/进度/计数）、hideIfNotAchieved、featured 自动选中 | AUD A20；`IL/AlliancesTrophyController.cs:308-404`、`AllianceTrophiesView.cs:25-285`；`Default_Trophy.asset` | 446 装 Default_Trophy 默认定义（仅 1 个默认 SO；其余 15 个缺完整数据不编）；进度/显隐规则未运行 |
| AM-08 | 点奖杯格 → TrophyInfoPopup；联盟事件系统消息（Join/Leave/KickPlayer/Promoted/Demoted）写入 Alliance 频道并更新徽章/预览 | AUD A21、C08（官方 SocialMenu/Alliances/Messages/*） | 446 本地操作成功时追加系统消息到 `ChatMessages`（Alliance 频道）、更新徽章；TrophyInfoPopup 旧实现；未运行 |
| AM-09 | 在对方资料页按联盟上下文显示 InvitePlayer / CancelInvitation（1078/1080），由 AlliancesManager.InvitePlayer/CancelInvitation 处理 | AUD A22；`IL/ProfileTab.cs:168-301,336-356`；`AlliancesManager.cs:1625-1725`；官方词条 InvitePlayer/CancelInvitation | ❌ 代码零调用（旧审计缺失，446 未提；SocialProfile 只开通用对方资料窗）。界面与写路径都没有 |

### 3.4 Friends 页 FR-01..09

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| FR-01 | Friends 页壳：Search player 标题、Find players panel、输入框（占位 Enter player name）、两枚 80×68 图标钮（Add Friend、Instant duel）、Your friends:、网格 721.3×84.82、空态留白（无空态文案/无好友申请页） | AUD F01/F11；`IL/FriendsTab.cs:87-160,223-342`；`Friend Info Item.prefab` | 旧审计一致；FriendsTab 本轮改写入路径；未见运行验收 |
| FR-02 | Add Friend 校验：输入 Trim；空/本人/已在好友表（忽略大小写）→ 官方 InvalidName | AUD F02；`IL/FriendsTab.cs:161-210`、`SupportMethods.cs:1368-1405` | 旧实现保留；446 后仍走同一校验；未运行 |
| FR-03 | Add Friend 生效：合法可解析名→本地可加（🔶任意 1..32 字符、字母数字汉字空白与 `_-. ' · ( ) （ ）`）；已是好友/解析不了→官方 CantFind；失败列表不变；成功落盘刷新 | AUD F03；原版 `GetPlayerIdByName→AddFriendToList→CloudHandle.AddFriend`（⛔远端） | 446：`AddFriendByName`→`AddFriendCore`；返回 Added/AlreadyFriend/InvalidName/CannotResolve；落 `FriendsData`；未运行 |
| FR-04 | Instant duel 图标钮：读输入框（**不 Trim、不校验**）→ 带名字开 DuelPopup（PlayerId=null） | AUD（f10/§1.3 ClickDuelPractice）；`IL/FriendsTab.cs:80-85` | 旧实现保留；446 后 OpenStartChallengeWindow 仍接 pid=null；未运行 |
| FR-05 | 好友行 Friend Info Item：40K_dropdown_bg、状态点（Connected 亮绿/Away 另一色/Disconnected 灰图）、名字、Show Profile/Challenge/Delete 三枚图标钮 | AUD F05/F07；`IL/FriendUIElementWarpforge.cs:54-146` | 行模板旧实现；新种子 3 好友覆盖三种状态；行按钮 446 接线；未运行 |
| FR-06 | 排序 + 状态数据：名称降序 OrdinalIgnoreCase，再稳定 Connected 优先；状态来自本地（种子/SetFriendStatus），不再只 Online 二值 | AUD F06/F07；`IL/FriendsTab.cs:223-342` | 排序旧实现；446 本地状态与种子；在线状态不会自动变化（无服务）；未运行 |
| FR-07 | 行内 Challenge：带好友真实 Name + Id 开 DuelPopup（原版 StartChallengeWithUser(friend.name, friend.id)→PlayerDuelPopUpData） | AUD F09；`IL/FriendUIElementWarpforge.cs:98-103`、`ChallengeManager.cs:62-67` | 446 改为 `ChallengeManager.OpenStartChallengeWindow(friend.Name, wm, friend.Id)`；弹窗之后仍止于日志（见 DU-03）；未运行 |
| FR-08 | 行内 Delete：官方 DeleteFriendConfirmation{name}、确认钮 DeleteFriendButton、取消 CancelButton；确认后移除+刷新+上传，取消不变 | AUD F10；`IL/FriendsTab.cs:446-497`、`FriendUIElementWarpforge.cs:104-108` | 446 确认回调 `SocialOfflineStore.RemoveFriend(id,name)`；落盘；未运行 |
| FR-09 | 行内 Show Profile → 对方资料窗；好友表持久化/重载/删光后不再播种 | AUD F04/F08；`IL/PlayerDataManager.cs:11502-11507,12094-12156` | 446 Show Profile→SocialProfile.Open；`FriendsData` 落盘；重置测试口；未运行 |

### 3.5 聊天 CH-01..17

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| CH-01 | ChatPanel 壳：Popup、压暗 518‰ 点外关、关闭图标/ESC、切频道收起选项面板、5 行选项面板默认隐藏 | AUD C05；`ChatPanel.prefab`；旧调查 §A | 旧审计一致；本轮改内部频道/选项逻辑；未运行 |
| CH-02 | 频道与页签：Global 总订阅；Alliance 仅 IsInGroup 且 FeatureChecker.Alliances；每频道一键一 ChatTab（标签=ChannelId、图标按类型）、最多 2 键；起始频道按上下文 | AUD C04；`IL/ChatGlobalManager.cs:1029-1062`、`ChatPanel.cs:566-650` | 446：`_activeChannels` 动态（Global 恒在 + Alliance 条件），不再未入盟也可发；`IsAllianceChannelActive()=FeatureChecker && AllianceName 非空`；未运行 |
| CH-03 | 消息行：ChatTab 虚拟列表、己方绿名右对齐/对方镜像、18px 名字/时间、22px 正文、头像/边框、暗底圆角、新消息 0.3 s 上滑 10px、相对时间每 15 s | AUD C07；`ChatMessageRow.prefab`；旧调查 §A·2 | 旧实现；新种子产生两条对方消息可采；气泡两色原版运行常量未定论；未运行 |
| CH-04 | 消息类型 17 种：Message/Announcement、Join/Leave/KickPlayer/Promoted/Demoted 模板、DeckShare 名称、ReplayShare 等； | AUD C08；`IL/ChatMessageType.cs`、`ChatMessageData.cs:138-270` | 旧 `SocialData.Text` 实现；446 由联盟操作产生系统事件；未运行 |
| CH-05 | 输入：单行 200 上限、占位 TypeMessage、富文本标签清理、空白不发、Enter 发/Shift+Enter 不发、发后清空、发送钮 40×40 | AUD C06；`IL/ChatPanel.cs:184-216,651-715` | 旧实现；未运行；富文本清理是自维护黑名单非原版工具（旧审计） |
| CH-06 | 发送/回显/统一入站：去重(IsMessageRepeated)、屏蔽过滤、TryCacheMessage、本机回显、落盘、通知 UI/预览 | AUD C09/C10/C11；`IL/ChatGlobalManager.cs:1540-1707` | 446：`ChatSend.Send→SocialOfflineStore.TryPost`（global/Alliance）；`ChatPostResult{Posted,Duplicate,Filtered,Saved}`；仍只本机；未运行 |
| CH-07 | 历史/缓存/种子：按频道 100 条上限、屏蔽过滤、重启加载、无档播种 2 条 Global、档坏不覆盖 | AUD C10；`IL/ChatGlobalManager.cs:2734-2883` | 446 新 `_ours_SocialChat` 持久化/载入/种子；联盟频道历史随入盟产生系统行；未运行 |
| CH-08 | 选项面板：仅非本人头像点击显示、随行定位、Name、切页收起；按钮文案本地化 | AUD（§1.4 玩家选项）；`IL/ChatPlayerOptionsPanel.cs:74-112,223-305` | 旧面板；446 修 Profile 文案；未运行 |
| CH-09 | 选项 Add as a friend：官方 AddConfirmation{name} → 成功加本地好友并置灰；已是好友禁点；失败 toast | AUD C13；`IL/ChatPlayerOptionsPanel.cs:271-297,327-399` | 446：`SocialOfflineStore.AddFriend(m.PlayerId,m.Sender)`；成功禁 Add；失败 ErrorCloudscript/CantFind；未运行 |
| CH-10 | 选项 Challenge：用消息 Sender + PlayerId 开 DuelPopup（原版无硬编码） | AUD C16；`IL/ChatPlayerOptionsPanel.cs:299-305` | 446：`OpenStartChallengeWindow(m.Sender, wm, m.PlayerId)`；旧 Everrookie2 已去；后续同 DU-03；未运行 |
| CH-11 | 选项 Report message：官方 ReportConfirmation{name} → 原版上报分析后台（无本地可见状态改变） | AUD C14；`IL/ChatPlayerOptionsPanel.cs:250-269,363-370` | 446：文案官方、确认后只日志明确不冒充上报；真实上报 ❌仅远端；未运行 |
| CH-12 | 选项 Block player + 屏蔽名单：官方 BlockConfirmation{name}→BlockPlayer；重启保留；入站/历史/预览均过滤 | AUD C12；`IL/ChatPlayerOptionsPanel.cs:232-248,356-360`；`ChatGlobalManager.cs:1661-1707` | 446：`SocialOfflineStore.BlockPlayer` + 入站过滤 + LoadChatHistory 过滤；落 `BlockedPlayers`；未运行 |
| CH-13 | 选项 Profile：词条 PlayerProfile/Profile；用消息玩家开对方资料窗 | AUD C15；prefab GO 1587397909062814 | 446：按钮 Loc 修正 + `SocialProfile.Open(wm,m)`；对方页空态；未运行 |
| CH-14 | 点消息行翻译（仅 Message/Announcement）：Normal→Translating→Translated、尾部 `(MainMenu/Messages/Translating)`、字体材质绿/米、失败回 Normal | AUD C18；`IL/ChatMessageUI.cs:280-385`、`ChatMessageData.cs:271-322`、`TranslationService` | ❌ 行为未实现：OnRowClicked 仅 WarnOnce；三态常量/测试口在，但无真实翻译服务；保持原文是诚实降级 |
| CH-15 | 点 DeckShare 行：取 LocData 末行卡组串→解析→以 Import 态开 DeckInfoPopup；原版回调关聊天并切收藏 | AUD C19；`IL/ChatMessageUI.cs:280-312`、`ChatMessageData.cs:138-174` | 部分：能解析并开 Import 态窗；**回调未传**（不关聊天/不切收藏）；无生产 DeckShare 消息（仅夹具）；未运行 |
| CH-16 | 按频道禁言：IsBannedFromChat(room)；输入框与发送钮同时不可交互、显示官方 ChatBanned；切频道重查；发送前再验 | AUD C17；`IL/PlayerDataManager.cs:7423-7454`、`ChatPanel.cs:184-216,464-497,687-715` | 446：Provider 优先否则本地 `IsChannelMuted(Global/Alliance)`，落 `_ours_SocialLocalState` 默认全 false；`SetChannelMuted` 后若 ChatPanel 开着调 CheckChatBan；官方文案；未运行 |
| CH-17 | 卡组分享入口：DeckInfoPopup.ShareDeck（纯本地剪贴板+toast）/ ShareDeckOnChat（发到聊天频道）；ImportDeckPopup 导入 | `DeckInfoPopup.cs:959-969,1168`；`ChatBanProbe` 口径（旧）；`DeckInfoPopup.cs` 头注 | ShareDeck 旧已实现（剪贴板）；ShareDeckOnChat 仅日志/toast，不发布；离线原版 ChatBanProbe 默认封禁分享到聊天但保留导出；未运行 |

### 3.6 好友挑战/挑战弹窗 DU-01..05

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| DU-01 | DuelPopupWindow = MessagePopupWindowDuel：压暗弹窗、标题/正文、两模式钮（Skirmish 词条；Classic 节点文案固定 Continue）、关闭；内容填对手名与模式可用性 | AUD（§1.1、§F）；`IL/DuelPopupWindow.cs`；旧调查 §F；`DuelPopupWindow.cs` | 旧实现（mtime 11-05）：标题 `MainMenu/Chat/ChallengeConfirmation` 用 OpponentName；按钮按活动/卡组可用性置态；未运行 |
| DU-02 | 模式闸 ConfigureModeButton + CanPlay：当前活动事件可用 + 有该模式可用卡组；不可用禁用；缺卡组→官方 DontHaveDeckForGameMode（MessageToast 红条） | `IL/DuelPopupWindow.cs:163,187-204`；`DuelPopupWindow.cs:295-321` | 旧实现 + 旧 Editor（B89-E16c/E16d）；无运行证据 |
| DU-03 | 点 Skirmish/Classic 发起挑战：原版对端在线检查→发私聊邀约 PrivateMessageData(Practice=1,名字,playFirst,isClassic)→等对手→FindMatch 开局 | AUD（§1.1、§1.3）；`IL/ChallengeManager.cs:62-67`、`ChatGlobalManager.SendPrivateMessage`；旧调查 §F | ❌ 功能未接：OnMode 过 CanPlay 后只日志「要服务器/本地开不了」；不发邀约、不开局 |
| DU-04 | 邀约状态机：发出后 Waiting opponent…、取消邀约/对方撤回/被拒通知、DuelCancelled、撤搜索 | `IL/ChallengeManager.cs`（Start/Send/CancelPracticeInvitation/CancelDueling）；`Loc.T("Demo/FriendsMenu/WaitingOpponent")` | 部分旧代码：ChallengeManager.State/Target*/事件在；按钮不调用、无等待窗运行证据；CancelDueling 调 NetMatchmaking.Cancel（无会话）；未运行 |
| DU-05 | 收到挑战：顶栏挑战钮（待处理即显、点后隐）→ 官方 ReceiveChallenge 两钮（左 Cancel=撤回 / 右 OK=接受）→ 接受后组局 | AUD（§1.3/§1.5、F11）；`IL/ChallengeManager.cs:160-240,337+`；`IL/ChatGlobalManager.cs:3101-3109` | 部分旧代码 + 446 补 FriendsBadge；`PendingPracticeMatches` 无生产投递（只能测试/P2P 将来）；接受→`TryChallengeMatchStart→NetMatchmaking.TryStart` 无会话失败；未运行 |

### 3.7 联机与匹配 MP-01..16

| ID | 部件 / 交互 | 原版证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| MP-01 | 在线模式入口/模式卡与模式选择：原版主菜单 LiveOps 模式卡由服务器下发；点卡开对应活动窗 | `d:/4/Unity/资料/阶段二_战斗入口_原版规格.md` §〇（四窗无本地入口）；`IL/MainMenuWindow.cs:405-661`、`LiveopMenuContainer.cs:149-157` | 复刻模式卡为本地 LiveOpsLocalCatalog 静态活动（小冲突/排位/选秀等），**无在线入口**；旧自设计「联机」页/Online Button 已随会话441 B1 撤除 |
| MP-02 | 各模式窗「战斗！」→ 匹配队列/搜索；原版 `MatchMakerManager.FindMatch/StartMatch`、`SearchOpponentManager` | `阶段二_战斗入口_原版规格.md` §三；`IL/SearchOpponentManager.cs`；`IL/MatchMakerManager.cs` | 四窗旧已建；`NetMatchmaking.TryStart` 只在有活会话时接管，否则 12 s bot 链（PracticeModePopup/LiveOpsEventWindow/DraftModeWindow）；**无生产方式建会话 → 永远 bot 回退** |
| MP-03 | SearchingMatchPopup（窗内 `Searching Oponent Popup`）：打字机 0.5 s/字、Cancel 钮、OnEnable alpha0、（不显示）notEnoughPlayersText、timeToShowNoPlayersMessage=15、useFewPlayerMessage=0 | `IL/SearchingMatchWindowDemo`；`阶段二_多人界面_原版规格.md` §6；旧调查；`SearchingMatchPopup.cs` | 旧已实现（含 12 s 倒计时/取消/联机等待 BeginNetWait 提示行）；仅旧 Editor 断言；无 Player 运行 |
| MP-04 | SearchingOpponentWindow 全屏找对手：我方 Found/Not Found、敌方 Not Found（OpponentFound 原版 0 调用点死代码）、Cancel Match、盖左栏；复刻另有对手督军立绘 uv 镜像+真名+提示行(自建A932) | `阶段二_战斗入口_原版规格.md` §二D；`阶段二_多人界面_原版规格.md` §6·0–6·5；`SearchingOpponentWindow.cs` | 旧已实现 ShowOpponent/HoldForPresentation/GoNow；**只有 Net 接管才走到** → 生产不可达；仅旧 Editor |
| MP-05 | 匹配成功→握手→StartBattleWithDelay(waitLoadTime=1s)→加载战场；轮转/选秀的房属性 | `IL/MatchMakerManager._StartBattleWithDelay`、`SearchOpponentManager__StartBattle`；`NetMatchmaking.cs`、`NetBattle.cs` | 自设计 P2P 握手/交牌/MSgStart 代码在；仅 Editor；无运行证据、无生产入口 |
| MP-06 | 开战前闸：模式卡组校验 `DeckUtility.ValidateDeck/HasValidDeckWithValidationMessage`、缺战将提示、防御卡两钮 gate、两端模式一致 ModeMismatch（原版 PUNReceiveWrongPlayMode） | `IL/SkirmishEventWindow`/`DeckUtility`；`NetMatchmaking.HostStartMatch/RevokeForModeMismatch` | 复刻旧已实现前述校验（LiveOpsEventWindow/PracticeModePopup）；ModeMismatch 自设计撤局；仅旧 Editor |
| MP-07 | 开局交牌：两端各交卡组/模式/阵营/名；主机定种子、两副牌、先手、战场、房属性；绝对座位 0/1 | `IL/BattleCommsManager.SendMulliganCards/RemoteSendPlayerAction` 等；`NetProtocol.cs`(Deck/Start)、`NetPendingBattle`、`NetMatchmaking.cs:826-1046` | 旧自设计实现完整度较高；Editor NetBattleTest/NetSelfTest；无生产入口/无运行 trace |
| MP-08 | 换牌同步：SendMulliganCards/PUNReceiveEnemyMulligan/PUNReceiveMulliganAck/ConfirmMulliganReceived/RequestMulliganResend；两端口径一致 | `DFCHAT/BattleCommsManager__SendMulliganCards.c`、`…PUNReceiveEnemyMulligan.c`、`…PUNReceiveMulliganAck.c`、`…ConfirmMulliganReceived.c`、`…RequestMulliganResend.c` | `NetProtocol.Mulligan="mulligan"`、`MulliganSync`；`NetBattle.OnLocalMulligan/CaptureLocalAnswers`；仅 Editor；无运行 trace |
| MP-09 | 对局动作流/回合同步：RemoteSendPlayerAction/PUNReceivePlayerAction/ResendLostActions；出牌/攻击/技能/结束回合逐条 seq；每回合状态指纹 | `DFCHAT/BattleCommsManager__RemoteSendPlayerAction.c`、`…PUNReceivePlayerAction.c`、`…ResendLostActions.c`；`NetProtocol.Action/Applied/Reject/Hash`、`NetBattle.OnLocalAction/OnLocalRawAction`、`NetApply.Apply` | 旧自设计 P2P 核心（BattleDriver 钩子 + NetBattle）；Editor NetBattleTest 用裸引擎；生产不可达；无运行 trace |
| MP-10 | 卡牌查看/重排同步：SendCardSeen→PUNReceiveCardSeen；SendCardReorder→PUNReceiveCardReorder | `DFCHAT/BattleCommsManager__SendCardSeen.c`、`…PUNReceiveCardSeen.c`、`…SendCardReorder.c`、`…PUNReceiveCardReorder.c`；`NetBattle.SendCardSeen/SendCardReorder`、`NetProtocol.CardSeen/CardReorder` | 旧自设计代码在；仅 Editor（覆盖弱）；无运行 trace |
| MP-11 | 认输/对手弃权/结算/离房：SendForfeit/PUNReceiveEnemyForfeit/SendMatchFinished/PUNReceiveMatchFinished；离房不捎告别；对手掉线自动判负路径 | `DFCHAT/BattleCommsManager__SendForfeit.c`、`…PUNReceiveEnemyForfeit.c`、`…SendMatchFinished.c`、`…PUNReceiveMatchFinished.c`；`NetBattle.OnLocalResign/SendMatchFinished/LeaveWithoutResult/BeginFinishWait`、`NetRoomExit` | 旧自设计代码在；仅 Editor（B118W6 等断言 bye 帧）；生产不可达；无运行 trace |
| MP-12 | 异常对账：SendDesync/PUNReceiveEnemyDesync、SendWrongRoomMessage/PUNReceiveWrongRoom、重发丢失动作/重请换牌；引擎拒动作红本中止 | `DFCHAT/BattleCommsManager__SendDesync.c`、`…PUNReceiveEnemyDesync.c`、`…SendWrongRoomMessage.c`、`…PUNReceiveWrongRoom.c`；`NetProtocol.Desync/Reject/Hash`、`NetBattle.Reject/Desync` | 旧自设计代码在；仅 Editor；无运行 trace |
| MP-13 | 对局内对手督军台词（唯一原版对局内聊天形态）：SendChatMessage/PUNReceiveChatMessage→VoiceLinesController.DisplayWarlordChatMessage(chatId,isLocal)；仅联机且 chatId≠0/1；AI 台词不进联机；chatMuted 静音闸；前 5 条他人消息后弹一次 Battle/Tips/MuteEnemyChat；记录 PlayerAction 0x37（回放/chatId 0/4 不记） | `DFCHAT/BattleCommsManager__SendChatMessage.c`、`…PUNReceiveChatMessage.c`；`IL/VoiceLinesController.cs`；`NetChat.cs` 全注释逐句判据 | 旧自设计 `Net/NetChat.cs` + `NetBattle.OnLocalChat/SpeakChat/NoteEnemyWarlordChat`；仅 Editor；离线原版侧 `Battle4Probe` 有 `b4:chat` 钩子观测 DisplayWarlordChatMessage；未做动态验证 |
| MP-14 | 我方断线：ShowDisconnectionPopup(true)→AttemptReconnect：secLeft=max(10, maxSecToReconnect 30 − 3×断线次数)；>5 次或 ≤0 → FailedToReconnectAfterDisconnect→AddResignAction(true)+DeadHero(…,Disconnect) 判负；原版无按钮无倒计时窗 | `df完整/ BattleManager.ShowDisconnectionPopup/_AttemptReconnect_d__320__MoveNext`（见 `DisconnectPopupProbe.cs` 头）；`VarsGlobal.maxSecToReconnect=30`；`NetBattle.ReconnectSecondsFor/PausesClockWhileDisconnected` | 复刻旧 NetSession 心跳/重连退避/NetBattle 倒计时/重连弹窗口径在；仅 Editor；生产不可达。离线 mod 有自设计 60 s+两钮窗（见矩阵） |
| MP-15 | 对手掉线：ShowDisconnectionPopup(false)→ForfeitDisconnectedEnemy→AddResignAction(false)+DeadHero(false,Disconnect) 判对方负；换牌期不能 DeadHero；双方都显示胜利的仲裁 | `BattleManager.ForfeitDisconnectedEnemy`（见 `OpponentLeftProbe.cs`/`DuelArbiterProbe.cs` 头注）；`NetBattle` peer lost/paused clock/Score | 复刻 NetBattle 有对端掉线暂停/重连计时/续跑代码；仅 Editor（B118W6 等）；生产不可达；无动态 trace |
| MP-16 | 匹配取消/等待超时：CancelMatchMatchmaking→MatchMakerManager.CancelSearch→CancelBattleSearch；离线 mod RoomWaitCo 120 s；联机等待不跑 12 s | `阶段二_多人界面_原版规格.md` §6；`NetMatchmaking.Cancel/BeginNetWait`、`ChallengeManager.CancelDueling`；`SearchingMatchPopup.cs` | 旧自设计取消/等待在；仅 Editor；生产不可达；无运行 trace |

### 3.8 网络状态 / 离线回退 NET-01..04

| ID | 部件 / 交互 | 原版/离线证据出处 | 复刻状态 |
| --- | --- | --- | --- |
| NET-01 | 连接服务器出错弹窗/宽限/重试/关闭；联网健康检查 `/__health` | 原版错误弹窗见 `ServerErrorPopupProbe.cs` 头；离线 mod 自设计 10 s 宽限+重试/关闭（🔶）；`ServerLinkProbe`、`DisconnectPopupProbe` 健康探测 | ❌ D4 复刻无真实联网/健康检查；旧 `ServerErrorPopupProbe`/`DisconnectPopupProbe` 是离线 mod 的，不在 D4 工程；D4 旧 Net notices 仅本地自检 |
| NET-02 | 登录态/游客门控与社交入口：原版 FeatureChecker 常开；离线 mod `NavSocialProbe` 游客隐藏 SOCIAL、登录显示；`SocialCloudProbe`/`AllianceCloudProbe` 走云端 `/__chat` | `PROBE/NavSocialProbe.cs`（🔶自己设计）；`PROBE/SocialCloudProbe.cs`、`AllianceCloudProbe.cs`；phase0 `navsocial.tsv`/`socialcloud.tsv` | D4：仅 `FeatureChecker.Alliances` 静态门控 + 旧 Editor 断言；无登录/游客状态机（账户只落失败词条）。❗离线原版运行社交必须登录态，否则入口被 mod 隐藏 |
| NET-03 | 在线状态/presence/心跳：好友在线点、成员在线点、对手是否在线；离线 mod `op=beat/fr_list`、`CheckUserOnline` 接管 | `PROBE/SocialCloudProbe.cs`（30 s beat/60 s fr_list）、`DuelRelayProbe.cs`（op=online）；server.py `/__chat` | D4 无在线服务；`Friend.Status/Online`、成员 `Status` 只由本地种子或 `SetFriendStatus` 改；无自动心跳/状态变化 |
| NET-04 | 离线回退/无人转 AI：匹配等不到真人 → ChangeToBotBattle/StartBotBattle；离线 mod 强制 IsHuman、等待窗倒计时、选秀「人机」按钮；复刻回退 12 s bot | `阶段二_战斗入口_原版规格.md` §三；`PROBE/MatchClientProbe.cs`、`DraftBotButtonProbe.cs`；`SearchingMatchPopup`/`SearchOpponentManager`；D4 `PracticeModePopup.cs:2994-3030` | D4：无联机会话时照旧「等 12 s 打 bot」（旧自动测试）；选秀/活动窗同；仅 Editor 断言；无 Player 运行数据 |

### 3.9 EXT · 原版不存在 / 离线 mod 或旧 D4 自设计的扩展（不计入 74，不得写成原版对齐）

| ID | 名称/交互 | 性质与出处 | 动态探针/证据现状 |
| --- | --- | --- | --- |
| EXT-01 | 「线上游戏」模式卡（主菜单 priority 25）→ 查看房间/创建房间 → 真实 Photon 房列表/建房/进房 | 🔶自己设计；`PROBE/OnlineGameProbe.cs` 头注明说房间列表/建房原版无面向玩家 UI；OFF-128/153/180 | 离线 PC 专用探针 `onlinegame.tsv`（446 轮 89 行，多为启动 CLICK-BIND/HOOK；旧全量 MPA 8 KB）→ ✅离线线；D4 无 |
| EXT-02 | 2v2 四人房：旧本地 2v2（OFF-180/183/191 克隆 P3/P4 座位、四座轮转/手牌/天赋/结算）与 新 PC 2v2（OFF-236 `Offline2v2`，Team2v2Probe + `/__mm4` 四席队列、四真人四窗） | 🔶自己设计；原版 vanilla 无 2v2 模式卡（离线里那张是注入）；`PROBE/Team2v2Probe.cs`、`Team2v2Probe`/`Battle4Probe`、server `/__mm4` | `team2v2.tsv`（446 轮仅启动 12 行 PATCH；历史有实机报告）；旧 2v2 用 `battle4.tsv`/`alerts.tsv`/`perf.tsv`；D4 无 2v2 产品实现 |
| EXT-03 | 混战模式 `OfflineMelee`（PlayModes=15，主 20+副 10、双战将、双卡池、天赋窗） | 🔶自己设计；OFF-193；`PROBE/MeleeProbe.cs`、`MeleeDeckRules.cs`、`MeleeEditor.cs` | 离线 mod 专用日志/`melee_cmd.txt`（07_mp/a）；D4 无 |
| EXT-04 | 好友挑战云端中转：PC `DuelRelayProbe` 接管 `CheckUserOnline/SendPrivateMessage`→`/__chat op=online/send/poll`→主线程回灌原版 `OnPrivateMessage`；`DuelArbiterProbe` 断线仲裁；安卓 `duel.js`/`friends.js`/`alliance.js`/`reconnect.js` 同协议；`/__duel` 先到先得 | 🔶自己设计（服务器相关）；`PROBE/DuelRelayProbe.cs`、`DuelArbiterProbe.cs`、`SocialCloudProbe.cs`、`AllianceCloudProbe.cs`；server.py `/__chat /__duel` | 专用 `duelrelay.tsv`/`duel_arbiter.tsv`/`socialcloud.tsv`/`alliancecloud.tsv`（MPA 12-12：duelrelay 334 B、socialcloud 83 B 等）；属离线线替代，不是原版 Photon Chat 私聊 |
| EXT-05 | D4 旧自设计 P2P 设施：设置窗「联机」页（主机/客机、IP/密码/端口/刷新/检查连接/保存）、`WarpforgeNet.json`、`NetRuntime.Notice`/重连弹窗/提示行、`NetMatchmaking` 接管各模式 | `CardPresentation/Net/*`、`Shell/SettingsWindow.cs` 头注「Online 整页、General 页 Online Button、开窗时 NetRuntime 耦合已全部撤除」(会话441 B1) | 现仅 Editor NetSelfTest/NetBattleTest 直接调 StartHost/CheckConnection；`WarpforgePlayer` 里无入口 → 不算 D 域产品能力 |

## 4. 探针/工具覆盖矩阵（每 ID：原版/离线侧能读什么、复刻侧有什么、缺口）

说明：原版侧「通用」= `wf_agent.py`（AgentBridgeProbe HTTP 8767）+ `wf_click.py` 截图/真鼠标。`wf_agent tree` 实测节点字段仅 `{id,path,name,depth,active,rect}`（RUN1 tree 1042/1046 节点）：**有 active/rect/节点名，无 TMP 文本、无 alpha/颜色/材质/sprite**；且 `ChatPreview` 节点在收件箱遮住时仍 `active=True`、其 Button rect 为 0 → active≠可见。需要文本/材质/真可见必须等 `ShellRuntimeOracleProbe` 读 uGUI/TMP。

### 4.1 社交（SOC / AL / AM / FR）

| ID | 原版/离线侧可读运行数据与现有探针工具 | 原版已有动态证据 | 复刻侧探针/工具与已有动态证据 | 判定 原→复 | 缺口 / 最小补法 |
| --- | --- | --- | --- | --- | --- |
| SOC-01 | 通用：`wf_agent nav 社交`/`press`、tree、截图；NavSocialProbe 决定游客是否可见 | RUN1 `10_social_open.png`、`tree_social_alliance_tab.json`(1042节点)；phase0 `navsocial.tsv` | 无专用；仅旧 Editor 断言（MainMenuScene/MainMenuRuntime） | 🟡→🚧 | 需 Player trace：五颗导航 rect/图标/选中高亮 sprite/tint；社交入口打开后 currentNode |
| SOC-02 | 通用 tree/截图/ESC 点击；无窗口栈专用 | RUN1 同屏；无 ESC/复用样本 | 无专用；旧 Editor | 🟡→🚧 | snapshot：Window 根 rect/CanvasGroup alpha、两页签 selected sprite；ESC 关→重开单实例 |
| SOC-03 | 通用 tree 能读 Badge 节点 active/rect（RUN1 树见 `Badge Highlight` 多枚，无 alpha/数字文本） | RUN1 树仅静态；无变化时序样本 | 无专用；旧 Editor 注入；446 改 ChallengeData | 🟡→🚧 | 需动态事件：AddPending→FriendsBadge alpha/OneText 秒变；入盟→主菜单 SocialBadge；退盟/拒绝→AllianceBadge |
| SOC-04 | ⛔ vanilla 聊天被离线收件箱替换；`ChatProbe`(opt-in本地模拟，F8/注入假消息/不连Chat) 可在 mod 下读原版 ChatPreview/ChatPanel 类行为但非 vanilla | RUN1 `12_chat_open_from_original.png` 是 Inbox；树里 ChatPreview 节点 active 但不可见；`chat.tsv` 旧模拟记录非当轮 | 无专用；446 新种子+订阅未运行 | ⛔→🚧 | 原版不可 L4；复刻 Player：主菜单稳定态 snapshot（Container fillAmount、Message Preview 两 Label 文本/颜色、icon scale）+ 点击→ChatPanel 开 |
| SOC-05 | ⛔ 同盟频道预览需已入盟+收到联盟消息；离线无法 vanilla 采 | 无 | 无专用；446 新代码未运行 | ⛔→🚧 | 复刻 L2：入盟后回社交窗截图/探针读两行预览与可见；发联盟系统事件触发刷新 |
| SOC-06 | 通用：弹窗出现时 tree/截图；文案真值在官方词条 | RUN1 无确认框样本 | 无专用；旧 Editor 文案断言 | 🟡→🚧 | 复刻动态：删除好友确认、Block/Add/Report 确认、TransferLeadership 确认的标题/正文/两钮文本/压暗 alpha |
| SOC-07 | ⛔ 对方公开档案依赖 PlayFab 在线；离线好友来自本地/云端 relay，无真实对方资料 | 无 | 无专用；SocialProfile 新未运行 | ⛔→🚧 | 原版只能静态；复刻 Player：三入口点开同一窗，读 ViewedPlayer/空态；是否该给 🔶快照由主代理拍板 |

| ID | 原版/离线侧 | 原版已有动态证据 | 复刻侧探针/已有证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| AL-01 | 通用 tree/截图/点击；离线 run1 可见 Join/Create 两页签（文本不在树，靠截图） | RUN1 `10_social_open.png` + tree（Alliance Header Buttons/Generic Tab UI Button Search+Create active） | 无专用；旧 Editor | 🟡→🚧 | 复刻 Player：点 Create/Join 看 tab 底图 sprite/tint、List View/Create View active、GeneralDetails |
| AL-02 | 通用：输入框在 tree（Search Field）；文本/颜色靠截图 | RUN1 树有 Alliances 未入盟；未做搜索交互 | 无专用；旧实现 | 🟡→🚧 | 复刻：输入不存在/大小写串→行数变化；snapshot 行容器 rect |
| AL-03 | 通用 tree/截图；离线邀请列表数据来自 fake server/云端 relay，未在 run1 出现 | RUN1 未观察到邀请行 | 无专用；446 未运行 | 🟡→🚧 | 需先让复刻 Item 出现并验证 Dismiss/Accept；原版邀请行数据 vanilla 不可得（⛔数据） |
| AL-04 | 通用：RUN1 见一行 `qwe 全球 9/20 排名 0 加入`（fake 数据）；tree 可读行节点/按钮 rect | RUN1 截图+tree（Alliances 未入盟一行） | 无专用；446 排序/Join 未运行 | 🟡→🚧 | 复刻 Player 种子 3 行+假夹具排序；动态点 Private/Full 禁 Join、Open 加入后切 Member；原版样式对拍只对「单行骨架」不对数据 |
| AL-05 | 通用：点行后 tree/截图；离线可试但未采 | 无 | 无专用；446 绑定未运行 | 🟡→🚧 | 复刻：点 Info→GeneralDetails active、Back 文案、绑定的徽章/评分/描述文本 |
| AL-06 | 通用：点 Create 后 tree/截图（纯本地表单可达）；下拉展开需真点 | 无 | 无专用；旧建表单+446 提交 | 🟡→🚧 | 复刻 Player：点 Create→snapshot 各输入/价格/两下拉初始值；填非法/合法提交；原版表单可见部分可补 L3 |
| AL-07 | ⛔ PlayFab 1068/1069/1076/1077 回包在原版线上；离线 mod 的云联盟是自设计替代 | 仅离线自设计 tsv（非 vanilla） | 无专用；446 本地权威未运行 | ⛔→🚧 | 复刻 L2 隔离档：结果/落盘/重启；原版只能静态 PlayFab 调用链；不得记 L4 |
| AM-01 | 潜在通用 tree/截图：成员分支需离线客户端处于已入盟态；RUN1 只见未入盟（与 RPT446「deviceb 存档 1 联盟」文字叙述不一致，需复采核对） | **未采到 MemberVariant** | 无专用；446 未运行 | 🟡→🚧 | 先解数据矛盾：让离线运行真的进 MemberVariant（fake server 状态/日志）再谈 L3；复刻 Player 接受邀请后切分支 |
| AM-02 | 同上；成员态 General 字段取决于本地/云端联盟数据 | 未采 | 无专用；446 绑定未运行 | 🟡→🚧 | 复刻 snapshot：badge 纹理/名称/两评分/语言隐私文本/描述；对照静态 prefab 布局 |
| AM-03 | ⛔ UpdateGroupInfo 远端；离线 mod 本地权威非 vanilla | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻 L2：按角色矩阵 Edit 显隐、回填、Cancel 还原、Confirm 后 General/磁盘/DOM更新 |
| AM-04 | 潜在通用 tree/截图（成员行）；未采 | 未采 | 无专用；446 未运行 | 🟡→🚧 | 复刻 Player 5 人种子的排序/行文本/高亮/在线点 |
| AM-05 | 潜在通用：点成员行弹窗 tree/截图；离线成员数据非 vanilla | 未采 | 无专用；旧 Editor | 🟡→🚧 | 复刻：各角色×自/他×好友矩阵 逐项可见/文案 |
| AM-06 | ⛔ SetMemberRole/Kick/Exit 远端；离线 mod/复刻本地权威为 🔶 | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻 L2 七个操作各自前后成员表/角色/系统消息/磁盘；原版仅静态 |
| AM-07 | 潜在通用：成员态点 Trophies；资产 Default_Trophy 静态可查；进度在服务器 | 未采 | 无专用；446 种子未运行 | 🟡→🚧 | 复刻：入盟→Trophies tab→1 默认奖杯可见/标题/进度文本/点开弹窗 |
| AM-08 | ⛔ 奖杯进度/服务器事件为远端；离线 mod 无对应 | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：做一次 Kick/Promote→Alliance 频道行、ChatPreview 刷新、徽章数变；TrophyInfoPopup |
| AM-09 | ⛔ 对方资料页需在线查看他人档案+当前盟关系 | 无 | 无实现、无断言 | ⛔→❌ | 产品缺口：需在对方资料窗加 Invite/Cancel 按钮与本地邀请写路径，再谈探针 |

| ID | 原版/离线侧 | 原版已有动态证据 | 复刻侧探针/已有证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| FR-01 | 通用 tree/截图：RUN1 已采 Friends 页 | RUN1 `11_social_friends_tab.png`、`tree_social_friends_tab.json`(1046节点，无好友行) | 无专用；旧 Editor | 🟡→🚧 | 复刻 Player 空态与有 3 好友态 snapshot：标题/占位/输入框/两图标钮/行网格 rect 与文本 |
| FR-02 | 通用：点 Add 触发 toast 后 tree/截图（纯客户端校验；离线应可复现） | 未采 | 无专用；旧 + 新断言未运行 | 🟡→🚧 | 复刻动态：空/本人/已有/纯空白四例→toast 官方键；可补原版 L3 |
| FR-03 | ⛔ GetPlayerIdByName 查线上；离线 mod SocialCloudProbe 云端 relay 是自设计 | 离线自设计 `socialcloud.tsv`（仅 INIT 本轮） | 无专用；446 未运行 | ⛔→🚧 | 复刻 L2：可解析名加入→行出现/落盘/重启；非法符号/已好友/超长→CantFind/InvalidName |
| FR-04 | 通用：输入名字点 Instant duel → DuelPopup 出现，可 tree/截图 | 未采 | 无专用；旧 Editor | 🟡→🚧 | 复刻：含首尾空格名字看弹窗正文是否原样不 Trim；pid=null 行为 |
| FR-05 | 通用：设备无好友行；离线 mod 云端 relay 可合入云端好友后出现行（非 vanilla 数据） | RUN1 空列表；MPA socialcloud 仅 INIT | 无专用；446 未运行 | 🟡→🚧 | 复刻 Player 3 好友：状态图/颜色/三按钮 rect/名字；对拍原版行模板用静态 prefab + Editor 旧断言，运行原版缺好友行 |
| FR-06 | 通用 tree 只读行顺序；状态由离线 mod 自设计 presence 提供 | 无 | 无专用；旧 Editor 排序断言 | 🟡→🚧 | 复刻：SetFriendStatus 或种子三态顺序截图；无真实在线变化（无服务） |
| FR-07 | 通用：开出的 DuelPopup 可读树/截图；邀约运输 ⛔ | 未采 | 无专用；446 未运行 | 🟡→🚧 | 复刻动态：行 Challenge→弹窗正文含好友真名；随后点模式目前仅日志（期望已知失败/缺口） |
| FR-08 | 通用：确认框/列表变化可 tree/截图；上传 ⛔（本地移除可发生） | 未采 | 无专用；446 未运行 | 🟡→🚧 | 复刻：点删除→官方确认框→取消不变→确认后行消失/磁盘移除/重启仍无 |
| FR-09 | ⛔ 对方公开资料；离线假好友无公开档案 | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：点 Profile 出现真实窗空态；持久化 `FriendsData` 跨进程；种子仅首启 |

### 4.2 社交 · 聊天 CH

> 整组总注：离线原版客户端里 vanilla 聊天**被 mod 封禁/替换**，所以原版侧全部落 ⛔；唯一可跑的是 `ChatProbe`（`WF_OFFLINE_CHAT_ALLOW=1` 关掉 ChatBanProbe + `WF_OFFLINE_CHAT_LOCAL=1`；F8 调 `WindowsManager.OpenWindow<ChatPanel>(ChatRoom.Global)`、反射补 PlayerId、注入假发送者 `OFFLINE0000000002` 走原版 `OnGetMessages`、拦 `ConnectToChatServer` 返回 false），它写 `phase0/chat.tsv`，能在**mod 模拟环境**里读原版 ChatPanel/ChatPreview 类的行为，但发信/收信/身份都被探针改写，**不是 vanilla 运行 golden**，且被用户「禁止世界聊天」口径默认禁用；本调查未见允许再启用它的口径。

| ID | 原版/离线侧 | 原版已有动态证据 | 复刻侧探针/已有证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| CH-01 | ⛔（ChatProbe 仅 mod 本地模拟可代偿读 UI） | RUN1 `12_chat_open_from_original.png`=收件箱；`07_chat_test/phase0` 旧模拟，无当轮 vanilla | 无专用；446 未运行 | ⛔→🚧 | 复刻 Player：开窗 snapshot 壳/压暗/两钮/ESC/点外关；原版只能静态 prefab |
| CH-02 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：未入盟仅 1 键 Global；入盟后 2 键（图标/文本/tab 选中）；退盟回 1 键 |
| CH-03 | ⛔ | 无 | 无专用；旧 Editor 几何断言 | ⛔→🚧 | 复刻：己方/对方两行对比 Label 字体/色/对齐/rect、头像框 sprite、Slide 0.3 s watch；气泡色需原版静态或等允许 ChatProbe 模拟观察，不可标 vanilla |
| CH-04 | ⛔ | 无 | 无专用；旧函数级断言 | ⛔→🚧 | 复刻：联盟 Join/Kick/Promote 生成系统行文本；DeckShare 行；其余类型无生产者无法动态触发（需夹具注入但标测试） |
| CH-05 | ⛔ | 无 | 无专用；旧Editor | ⛔→🚧 | 复刻：输入/Enter/Shift+Enter/空白/超长截断/发送后 hint 占位；原版仅静态 |
| CH-06 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻 L2：发 A→行数+1/预览刷新/磁盘；再发 A→Duplicate 无新行；Block 后→Filtered |
| CH-07 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：杀进程重开→历史仍在且屏幕行序一致；删档→重新播种 2 条；坏 JSON 不覆盖 |
| CH-08 | ⛔ | 无 | 无专用；旧Editor | ⛔→🚧 | 复刻：点非本人头像→面板出现 rect 跟行；点本人不弹；切频道收起 |
| CH-09 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：Block→Add flow→好友表+行出现/Add 置灰/已是好友时禁 |
| CH-10 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：弹窗文本含消息 Sender 真名、pid 传入；后续开局见 DU-03 |
| CH-11 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 只能验确认文案/本地日志；真实上报 ⛔仅远端 |
| CH-12 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：确认 Block→消息/预览/历史消失、`BlockedPlayers` 落盘；重启仍过滤；原版静态判据 |
| CH-13 | ⛔ | 无 | 无专用；446 未运行 | ⛔→🚧 | 复刻：点 Profile→对方资料窗空态；按钮中文词条正确（原英文 Profile 已修） |
| CH-14 | ⛔ 远端 TranslationService 已关 | 无 | 无实现（仅旧三态自检口） | ⛔→❌ | 真实翻译不可离线还原；若要验「不翻译保持原文」可采一条静态 snapshot，功能本身保留 ❌ |
| CH-15 | ⛔ | 无 | 部分；旧 Editor 解析断言 | ⛔→🚧 | 复刻：夹具注入 DeckShare→点行→DeckInfoPopup Import 态；缺回调（关聊天/切收藏）计差异 |
| CH-16 | ⛔（原版禁言标志远端；离线 ChatBanProbe 全局强制是 mod 口径） | `chatban.tsv` 仅记录封锁安装（mod 行为非 vanilla） | 无专用；446 未运行 | ⛔→🚧 | 复刻：SetChannelMuted(0)→Global 输入/发送禁用+官方 ChatBanned；Alliance 仍可用；切频道刷新；重启保持 |
| CH-17 | 🟡：离线 mod 保留 ShareDeck/Import（本地剪贴板，ChatBanProbe `share=kept`），分享到聊天被封 | `chatban.tsv` INSTALL 行；无当轮剪贴板内容 | 无专用；旧 ShareDeck 自检 | 🟡→❌ | 复刻：ShareDeck 可补运行检查；ShareDeckOnChat 无实现/仅日志，标功能缺口 |

### 4.3 好友挑战 DU

| ID | 原版/离线侧 | 原版已有动态证据 | 复刻侧探针/已有证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| DU-01 | 通用：能打开时 tree/截图；离线 mod 有云端好友 relay 时可弹（非 vanilla 到达） | 未采 | 无专用；旧 Editor | 🟡→🚧 | 复刻 Player：Instant duel/好友行/聊天选项三入口→弹窗 snapshot（正文/两钮/压暗/位置） |
| DU-02 | 通用：读按钮灰态/点后 toast；需有/无卡组夹具 | 未采 | 无专用；旧 Editor B89 | 🟡→🚧 | 复刻：缺卡组模式→禁用或红条官方键；可双端静态对照 |
| DU-03 | ⛔ Photon Chat 私聊+在线检查在原版线上；离线 `DuelRelayProbe` 是 🔶自设计中转 | MPA `duelrelay.tsv` 仅 INIT/ConnectToChatServer 已拦，旧报告有 E2E 但本轮未复验 | 无专用；DuelPopup OnMode 仅日志（已知缺口） | ⛔→❌ | 复刻要真发挑战需先定协议（可复用旧 P2P/自设计）；探针需记录发送事件/等待窗 |
| DU-04 | ⛔ 私聊邀约/撤回/在线状态远端 | 无 | 无专用；ChallengeManager 本地事件未接按钮 | ⛔→❌ | 产品未接；若接，需 watch 等待窗显隐/文案/取消结果 |
| DU-05 | ⛔ 接收远端私聊触发 OnPrivateMessage；离线 relay 自设计 | 无 | 无专用；Pending 无生产投递 | ⛔→❌ | 产品缺口：无真实「收到挑战」投递；探针需读 Pending 数/确认框/接受结果 |

### 4.4 联机与匹配 MP（原版侧多为离线自建线；复刻侧仅旧 Editor）

| ID | 原版/离线侧可读运行数据与现有探针工具 | 原版/离线已有动态证据 | 复刻侧探针/工具与已有动态证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| MP-01 | ⛔ vanilla 在线模式卡由服务器下发；离线 `OnlineGameProbe` 注入自设计卡属 EXT-01 | RUN1 `onlinegame.tsv` 22:38 仅启动绑定 89 行；MPA 旧全量 8 KB | 无；本地 LiveOpsLocalCatalog | ⛔→❌ | 原版在线入口不可采；复刻无在线入口；若只是模式卡样式属 D1 不属联机 |
| MP-02 | ✅离线线 `MatchClientProbe`：`/__mm` 队列 MM-INIT/STATE/HEARTBEAT/MM-MATCHED/ROOM-JOIN/ROOM-MM/ROOM-OK、Photon peer 状态/事件/操作响应；`MatchClientProbe` 只在 `WF_OFFLINE_MP=1` 生效，强制 IsHuman、固定/随机房、等待 60(可覆盖)/300 s、不连 Chat | MPA `matchclient.tsv` 283 行（12-12 11:06–11:33）：13 OP-RESPONSE、42 PEER-EVENT、MM-MATCHED 等；PHASE0 446 轮 107 行仅加载期（未开 MP，见 INIT-WARN） | 无专用；旧 Editor NetSelfTest/NetBattleTest；生产回退 bot | ✅(离线线)→🟡 | 原版官方匹配 ⛔；复刻若要运行态需先恢复入口/协议；探针要读队列状态、按钮态、12 s/bot分支 |
| MP-03 | 通用 tree/截图；离线 mod 匹配时 SearchingMatchWindowDemo 可出现（单机12s也会出） | 无专门 D 域样本（历史截图可能） | 无专用；旧 Editor | 🟡→🟡 | 复刻 Player：点战斗→popup alpha/文本打字机时序/Cancel；watch 0.5 s/字 |
| MP-04 | 通用 tree/截图（需排位/真人对局才出现） | 未采 | 无专用；旧 Editor（ShowOpponent 等） | 🟡→🟡 | 复刻不可达；若恢复入口，需 snapshot Found/Not Found/uv/名字/提示行 |
| MP-05 | ✅离线线：MatchClientProbe 事件流记录握手→开房→交牌→开局；PhotonRedirectProbe 记录连接/握手 | MPA `matchclient.tsv` 含 ROOM-MM/MM-MATCHED/NCM.OnJoinedRoom；`photonredirect.tsv` CONNECTED/PROTOCOL/SETTINGS；`07_lan`、`07_mp` 双开历史 | 无专用；旧 Editor NetSelfTest/NetBattleTest（裸引擎+假传输）；无生产入口 | ✅(离线线)→🟡 | 复刻无运行证据；原版官方 Photon 握手 ⛔ |
| MP-06 | 🟡/✅离线线：MatchClientProbe 记 `SO.ValidateDeck`、`MM-VERIFY`、`MMM.CanMatchWithHumans` 等；模式不一致撤局主要自设计 | MPA matchclient：SO.ValidateDeck×2、MM-VERIFY×2、CanMatchWithHumans×6 | 无专用；旧 Editor | ✅(离线线)→🟡 | 复刻需 Player 动态记录缺卡组/防御卡弹窗/ModeMismatch 文案 |
| MP-07 | ✅离线线：MatchClientProbe PEER-EVENT/OP-RESPONSE 记交牌/开局包；DraftWinSync/Flow 读选秀事件；具体字段只在宽日志 | 同上（无独立 NetBattle 专用 TSV 名） | 无专用；Editor NetBattleTest/NetSelfTest；`NetPendingBattle` | ✅(离线线)→🟡 | 复刻无动态；需要只读事件流记录 seed/first/arena/deck hash（现在没有） |
| MP-08 | 🟡离线线：Battle4Probe/DraftFlow 等可间接读；无专门换牌同步 TSV | 历史双开对局报告，非本轮；无直接新样本 | 无专用；Editor（NetBattleTest 等） | 🟡→🟡 | 需要两端只读事件流（mulligan/mulligan.sync/applied）与断言两端口径一致；生产不可达 |
| MP-09 | 🟡离线线：Battle4Probe `b4:net:recvAction` 钩 BattleCommsManager；MatchClientProbe PEER-EVENT 记 RPC 帧 | MPA `battle4.tsv` 存在；具体帧未在本次统计 | 无专用；Editor NetBattleTest 裸引擎双端；`NetApply` | 🟡→🟡 | 同上；且复刻无运行数据 |
| MP-10 | 🟡离线线：仅宽日志/历史报告 | 未核到 | 无专用；Editor 覆盖弱 | 🟡→🟡 | 同 MP-08 |
| MP-11 | 🟡离线线：宽日志 MatchClientProbe/Battle4Probe；离线官方 Photon 服务自建 | 历史 OFF 报告；MPA disconnect/opponent 等 | 无专用；Editor B118W6 等 | 🟡→🟡 | 同 MP-08 |
| MP-12 | 🟡离线线：宽日志；原版 Desync 反向栈不可见 | 未核到 | 无专用；Editor | 🟡→🟡 | 同 MP-08；异常注入需测试夹具 |
| MP-13 | 🟡/✅离线线：`Battle4Probe` 钩 `VoiceLinesController.DisplayWarlordChatMessage(3参)` 写 `b4:chat`（只读观测）；输入侧 AI 台词也走同函数 ≠ 联机对方台词 | 未见当轮 chat 行；历史 battle4 | 无专用；NetChat/NetBattle.OnLocalChat 仅 Editor；UI 侧无读数 | 🟡→🟡 | 复刻需 Player 双端实测台词气泡/语音/静音闸；原版线上对方台词 ⛔；可补原版 L3（vs AI 台词同函数） |
| MP-14 | ✅离线线 `DisconnectPopupProbe`：断线检测 `/__health` 连续2次失败→弹自设计倒计时窗（60 s起每次−3最低10、重试/取消），写 `disconnect.tsv`；Photon 状态/REJOIN/GIVEUP/PROBE-FAIL 等；注意是 🔶改行为不是只读 | MPA `disconnect.tsv` 2,726 B：31 PROBE-FAIL、11 PROBE-PHOTON、TIMEOUT/REJOIN/POPUP-SHOW/CLAIM/GIVEUP-DONE | 无专用；NetSession/NetBattle 旧 Editor；无生产入口 | ✅(离线线)→🟡 | 原版 vanilla 30 s自动/无按钮 ⛔ 运行不可采；复刻动态需先恢复入口，再注入断线（当前做不到） |
| MP-15 | ✅离线线 `OpponentLeftProbe`（对手离开看门狗 20 s/60 s+换牌期 CancelMatchWithVictory+`/__duel` 仲裁）写 `opponentleft.tsv`；`DuelArbiterProbe` 写 `duel_arbiter.tsv`；均默认开、改行为 🔶 | PHASE0 446 轮仅 INSTALL 2 行（无人离开）；MPA 12-12 有 `duel_arbiter.tsv` 16 B（几乎空）与 disconnect 大量记录；历史有 2v2 换牌超时报告 | 无专用；NetBattle peer lost/暂停时钟仅 Editor | ✅(离线线)→🟡 | 对手掉线/仲裁动态证据在本轮也不存在；需原版侧（离线mod线）补真实双开断线采集；复刻不可达 |
| MP-16 | 🟡离线线：MatchClientProbe MM-STATE/ROOM*/disconnect TIMEOUT；RoomWaitCo 120 s 等历史；无专门取消探针 | MPA matchclient 有 MM-STATE/ROOM-WARN 等；无本轮 | 无专用；旧 Editor | 🟡→🟡 | 复刻需先有加载队列的入口；探针读搜索窗显隐/倒计时/取消后状态 |

### 4.5 网络状态 / 离线回退 NET

| ID | 原版/离线侧 | 原版已有动态证据 | 复刻侧探针/已有证据 | 判定 原→复 | 缺口 |
| --- | --- | --- | --- | --- | --- |
| NET-01 | ✅离线线（🔶自设计行为）`ServerErrorPopupProbe` 写 `popup_suppressed.tsv`（`.deferred/.popup/retry.*`）、`ServerLinkProbe` 健康检查/重连；`DisconnectPopupProbe` PROBE-PHOTON | PHASE0 `popup_suppressed.tsv` 当轮仅表头；MPA `disconnect.tsv` 有真实 PROBE-FAIL/POPUP-SHOW 证据（属断线窗）；`popup_suppressed.tsv` 旧样本 MPA 24 B | 无联网/无该窗；旧 Net notices 不可达 | ✅(离线线)→❌ | 原版线上错误弹窗 vanilla 文案/时序 ⛔；复刻若无联网功能则本项不适用，但若保留「离线回退」提示需实测 |
| NET-02 | ✅离线线 `NavSocialProbe` 写 `navsocial.tsv`（INIT/GUEST/SHOW 等，改行为🔶）；`SocialCloudProbe`/`AllianceCloudProbe` 写各自 tsv（INIT base=<云端 token URL>）；`ServerLinkProbe` 登录/账户态 | PHASE0 `navsocial.tsv` 22:38：INIT initialLogged=1；三云探针本轮仅 INIT、无心跳/推送行（离线本地假服务未走云端）；MPA 12-12 旧同 | 无专用；仅 FeatureChecker 静态门控 + 旧 Editor；无账户登录态 | ✅(离线线)→🟡 | D4 无游客/登录态与云 relay；社交入口永远按 FeatureChecker=true 显示。若复刻要模拟账户态，需先设计并加可读状态 |
| NET-03 | ✅离线线 `SocialCloudProbe`（beat/fr_list/fr_add 推送）、`AllianceCloudProbe`（al_list/al_get/al_*）、`DuelRelayProbe`（op=online/poll）均写 TSV；server `/__chat` 有日志 | 本轮仅 INIT；MPA 旧 socialcloud/alliancecloud 仅小量 INIT 行；旧报告有 E2E | 无在线服务；本地三态静态种子；无探针 | ✅(离线线)→❌ | 原版 presence（Photon/Chat）⛔；复刻要验「好友在线点变化/成员在线变化」需本地状态变化入口（现仅 SetFriendStatus/种子，非 UI 可达） |
| NET-04 | ✅离线线 `MatchClientProbe` 等机器人等待/回退路径；`DraftBotButtonProbe`（🔶改行为：选秀窗加人机按钮，原版无）写 `draftbot.tsv`；文档 `OFF189_人机按钮` | MPA `draftbot.tsv` 3,555 B、draftflow 1,420 B（12-12 旧）；PHASE0 446 轮 draftbot 无行、draftflow 仅 UpdateState 1 行 | 无专用；旧 Editor（SearchOpponentManager ticker 等） | ✅(离线线)→🟡 | 复刻 Player：某模式点战斗→等 12 s→bot开局 的搜索窗时序/文案/取消；无 Player 动态数据 |

## 5. 覆盖统计

### 5.1 原版/离线侧（oracle 可得性）

| 组 | 条数 | ✅专用完整（均为离线自建线探针） | 🟡通用树/截图/宽日志 | ⛔线上已关/被mod替换不可采vanilla | ❌ |
| --- | ---: | ---: | ---: | ---: | ---: |
| 社交 SOC | 7 | 0 | 4 (01,02,03,06) | 3 (04,05,07) | 0 |
| Alliances 未入盟 AL | 7 | 0 | 6 (01–06) | 1 (07) | 0 |
| Alliances 已入盟 AM | 9 | 0 | 5 (01,02,04,05,07) | 4 (03,06,08,09) | 0 |
| Friends FR | 9 | 0 | 7 (01,02,04,05,06,07,08) | 2 (03,09) | 0 |
| Chat CH | 17 | 0 | 1 (17) | 16 (01–16) | 0 |
| 挑战 DU | 5 | 0 | 2 (01,02) | 3 (03,04,05) | 0 |
| **社交小计** | **54** | **0** | **25** | **29** | **0** |
| 联机匹配 MP | 16 | 6 (02,05,06,07,14,15) | 9 (03,04,08,09,10,11,12,13,16) | 1 (01) | 0 |
| 网络状态 NET | 4 | 4 (01–04) | 0 | 0 | 0 |
| **D 域合计** | **74** | **10** | **34** | **30** | **0** |

- ✅10 条全部是 E:/warpforge 离线 PC mod 自设计联机/网络线的专用观测（很多同时是改行为的 enforcement+fake，不是纯只读）：只能写「离线 mod 线运行观测」，不能升格为 vanilla 对拍 golden。
- vanilla 线上真值（官方 PlayFab/Photon Chat）能拿到的运行数据：**0 条**；只有关服前静态资料。

### 5.2 复刻侧（D4 `Unity/MyGame` 外壳，此刻）

| 组 | 条数 | ✅专用完整 | 🟡仅旧Editor自检/静态断言（无Player动态） | 🚧在建通用底座（无该域适配器/证据） | ❌无 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 社交 SOC | 7 | 0 | 0 | 7 | 0 |
| AL | 7 | 0 | 0 | 7 | 0 |
| AM | 9 | 0 | 0 | 8 | 1 (AM-09) |
| FR | 9 | 0 | 0 | 9 | 0 |
| CH | 17 | 0 | 0 | 15 | 2 (CH-14, CH-17) |
| DU | 5 | 0 | 0 | 2 (DU-01,02) | 3 (DU-03,04,05) |
| **社交小计** | **54** | **0** | **0** | **48** | **6** |
| MP | 16 | 0 | 15 (MP-02..16) | 0 | 1 (MP-01) |
| NET | 4 | 0 | 2 (NET-02,04) | 0 | 2 (NET-01,03) |
| **D 域合计** | **74** | **0** | **17** | **48** | **9** |

- 两端都具备可比运行数据的条目：**0 / 74** → D 域目前 **L4 = 0**；原版 L3 仅 Alliances 未入盟 + Friends 空态两项（通用树+截图）；复刻 L2 = 0；复刻 L1（Editor 断言）= 旧脚本有历史绿，新社交断言未跑、旧断言不能证明新功能。

## 6. 优先级与设计建议（只读运行时探针该怎么做）

### 6.1 P0-A · 原版离线端可立刻新采的只读场景（vanilla 未被 mod 改的 UI 壳，L3；只需通用探针+真鼠标）

前提：按 RPT446 流程起本地 `server.py --strict` + 诊断 DLL（含在建 `ShellRuntimeOracleProbe`，归档并记 md5）+ `WF_RUNTIME_DIR` + 登录档（`initialLogged=1`，否则 NavSocialProbe 藏入口）；不改任何游戏数据，点击若会写状态的一律不点。

| 场景 id | 操作（真鼠标/键盘） | 读什么（语义目标/snapshot 字段） | 可写结论 |
| --- | --- | --- | --- |
| `social.alliances.unmember` | 主菜单→社交（默认 Alliances/未入盟）稳定后 snapshot+shot | SocialWindow 根 rect/alpha；Alliances/Friends 两键 selected 底图 sprite/tint/rect；`Alliance Header Buttons` Join/Create 两键底图/tint/文字样式（截图辅）；Search Field placeholder/font/rect；Open Alliances 标题/单行 qwe 的 badge/name/region/Members/Ranking/Join 按钮几何与 tint；ChatPreview 节点真实可见性（应不可见） | 原版运行时观察 L3（数据行 qwe 为 fake server 值，不比对数据内容，只比对骨架/样式/数据槽位） |
| `social.friends.empty`（可复用同一轮第二次打开） | 真鼠标点 Friends 键稳定后 snapshot+shot | 标题/占位/输入框 rect+font+color；Add Friend、Instant duel 图标钮 rect/sprite；Your friends 标题/分隔线；Friends Container 空；顶部聊天预览是否仍不可见或收件箱 | L3 |
| `social.alliances.create_form` | 社交→Alliances→点 Create 键 | Create Alliance View active；两输入框 placeholder/标题文本；价格钮文本「1000」与 crystal 图标 sprite；两下拉初始显示值与 rect；Join 页内容隐藏 | L3（价格是 prefab/配置未知，数值只记录不判对错） |
| `social.friends.invalid_name` | Friends→输入空/本人名→点 Add Friend（纯本地校验，无写） | toast 文本是否等于官方 InvalidName；列表仍 0；输入框焦点/内容 | L3（若离线 mod 弹窗路径行为正常） |
| `duel.popup.open` | Friends→输入任意串→点 Instant duel（不点模式钮，不产生远端写） | DuelPopupWindow 根 rect/alpha/压暗；正文含输入名（原样不 Trim）；Skirmish 钮文本/图标/可用态；Classic 钮文本「Continue」/可用态；关闭钮 | L3；点模式钮才是 ⛔ 远端 |
| `chat.preview_unavailable_probe` | 点顶部信封 | 记录被离线 mod 替换成 Inbox；适配器返回 `unavailable_modded`，不写入 golden | 仅登记不可采 |

不建议现在做：任何离线 PC 的「加好友成功/接受邀请/发送聊天/点挑战模式/开始匹配」等写动作——要么是 ⛔ 远端，要么是 mod/自设计替代，会改 deviceb 本地状态且不能作 vanilla golden。

### 6.2 P0-B · 复刻社交「刚回交」逐项动态验证（L2；PlayerBuild 隔离档）

先做两件基础：① 用最新代码重建 PlayerBuild（`_tmp_view/player/WarpforgePlayer.exe`，旧 MD5 `08edf9f7…` 是 20:19 不含社交）；② 用 `WF_RUNTIME_DIR` 启 `ShellRuntimeProbe`（它已能按 path/name/type snapshot Label/ImageQuad/TMP 等实际绘制属性）+ 真鼠标/键盘；若需读逻辑状态，给通用探针补一个只读 `state` 适配（仅读字段，不调测试写口）。状态变更前备份/恢复 `C:\warpforgesave`（见 §6.6）。

| 场景 id | 操作链（真实输入） | 必须从运行态读到的 state / UI 字段 | 预期（含已知未接） |
| --- | --- | --- | --- |
| `social.first_boot_seed` | 清隔离档→进主菜单稳定 | `SocialOfflineStore.Loaded=true`、`LastSaveOk`、`LastSaveError`；Friends=3（Name含「（离线样例）」、Status 3/2/1）；ChatMessages Global=2（Type/Sender/Text/Mine=false）；AllianceName 空；AllianceSnapshot：Invitations=1、Catalog=3；磁盘 `_ours_SocialChat.json`、`FriendsData`、`AllianceState` 出现且 md5 记录 | 验证种子生效且落盘；**截图/文本是合成样例，不拿来与原版比内容** |
| `social.chatpreview.show` | 同上去截图+snapshot | ChatPreview 容器真实可见（alpha/fillAmount/scale 终值）、Message Preview 两 Label 的文本/字体/颜色/选中态；ChatPreview 图标 visible；与 mainmenu 无种子旧档对比「空则隐藏」 | 两行显示最后两条（Orin、Vesper 顺序）；若仍隐藏即 P0 缺陷 |
| `social.chat.open_from_preview` | 点 ChatPreview（真实点击命中区） | WindowsManager currentWindow=ChatPanel；ChatPanel root alpha/rect；页签数=1（只有 Global，未入盟）；输入框 placeholder 官方「输入消息」；消息行数=2、Sender/正文/对齐（对方左）；选项面板隐藏 | 报 Chat 可达；Alliance 页签不应存在（旧审计 C04 偏离点） |
| `social.chat.send_dedupe_persist` | 点输入框→键入「测试A」→Enter→再键入「测试A」→Enter→正常发一条不同文本 | 每次 ChatMessages 总数/最后条（Type Message, Channel Global, Mine=true, Sender=本地 ProfileData.PlayerName, Text）；TryPost 返回（首次 Posted；相同文本 Duplicate）；屏幕行数；主菜单预览两行文本；`_ours_SocialChat` 落盘；杀进程重开→历史/预览仍在 | 第二次相同应被去重不新增；重启保留；Messages 不重复播种子（有档不播） |
| `social.chat.options_block` | 点非本人头像/行→选项面板出现→点 Block→确认→关闭再开 | 选项面板 rect/alpha/Name 文本/五钮文案；确认框正文含发送者名；BlockedPlayers 数组+落盘；Global 消息被过滤后行数/预览是否还可见；重启后仍过滤；再点另一玩家 Profile/Add 见下 | 屏蔽立即生效且持久；不再出现「发送后不刷新预览」 |
| `social.chat.options_add_profile_challenge` | 重置档→点对方头像→Add as a friend→确认；另一条点 Challenge；再点 Profile | Friends 由 3→4、新好友 Id/Name/Status、落盘；选项 Add 钮 Interactable=false；DuelPopup currentWindow、MessageText 含真实 Sender（不是 Everrookie2）、PlayerId 字段=消息 playerId；Profile 窗类/ViewedPlayer=消息 Sender/空态节点 | Add/Profile 可达；Challenge 只开弹窗，不发送 |
| `social.chat.mute` | 注入/本地设置 SetChannelMuted(0,true) 或经测试口→重开 ChatPanel（或 UI 可达的禁言入口若将来加） | `_ours_SocialLocalState` muteGlobal=true；Global 页输入框/发送钮可交互性=false；hint 文本=官方 ChatBanned；切 Alliance 页（入盟后）恢复可用；重启保持 | 文案中文官方值、Input与Send 都禁；注意旧硬编码英文已去 |
| `social.friends.add_flows` | Friends 页：空→点 Add（InvalidName toast）；输入本人名/已有好友名→同；输入含 ! 的名字→CantFind；输入合法新名→成功；再输入它→InvalidName | toast 文本；Friends 数 3→4→…；新 Friend Id=`offline-local-`+hash（同名字稳定）；落盘 `FriendsData`；列表行数/首行排序位置 | 四个分支各自反馈正确；成功写盘重启保留 |
| `social.friends.row_actions` | 点某好友 Delete→确认框→先 Cancel→再 Delete→确认；点另一好友 Show Profile；点第三好友 Challenge | 确认框文本含该好友名、两钮文本；取消 Friends 数不变/磁盘不变；确认后数量−1、行消失、磁盘 friends 不含它、重启仍无；Profile 窗/ViewedPlayer；DuelPopup 文本/pid | Delete 落盘；Profile 空态；Challenge 弹窗名真 |
| `social.friends.sort_status` | 重置档看三行顺序；可用测试口改某状态后再看 | 行顺序与 (Name desc ignorecase → Connected 优先) 一致；状态图 sprite/Color 对应 Status 3/2/1；自己 SetFriendStatus 后行重建 | 三态种子能驱动三套视觉 |
| `social.alliance.invite_accept` | 重置档→社交（未入盟，应1邀请 Iron Tide + 3目录）→点邀请行 Join（接受） | 之前：AllianceName null、IsMember false、Preview隐藏、Chat 无 Alliance 页签；之后：AllianceName=`Iron Tide`、MyRoleId=0(Member)、Members=6（含自己）、AllianceIsMember true；Current tab General；Edit 隐藏；右下 ChatPreview 出现（联盟频道有 Join 系统消息后）；再开 ChatPanel：Alliance 页签出现、频道内系统行文本官方模板；`AllianceState` 落盘；杀进程重开仍 MemberVariant | A06+AM 可达关键路径；验证 A01 修复 |
| `social.alliance.invitations_dismiss` | 重置档→点 Iron Tide 邀请行 Dismiss | Invitations 1→0；仍非成员；主菜单/Alliance 键红点计数减；落盘重启邀请仍空 | 只移出该邀请 |
| `social.alliance.open_catalog_join` | 重置档→目录三行：Private/满员行按钮禁用文本「私人」；点 Open 未满行 Join | 三行文本/禁用；加入后成员=该行既有成员+自己、AllianceName 变；Catalog 中 Private 行仍禁 | A08/A04 |
| `social.alliance.create_edit` | →Create：空名/重名/超32/描述超200/非法隐私逐个提交；再合法建；Leader 态进 Edit→改描述/隐私/语言→Cancel 一次看还原→再改→Confirm | 每次失败 toast/不落盘；成功后 AllianceName=输入、MyRoleId=3 Leader、Members=1 含自己、Alliance header 加入目录；Edit 进入时两下拉/描述回填旧值；Cancel 还原且磁盘不变；Confirm 后 General 摘要/描述更新、落盘；余额不变（不扣费） | A10-A15；初始下拉值观察 |
| `social.alliance.member_ops_matrix` | 造五人盟（Leader/Admin/Moderator/Member…）逐角色看成员选项；执行 Promote/Demote/Kick/TransferLeadership/Quit；Admin 对 Leader Promote 触发官方确认 | 选项可见矩阵/文案（Admin 看 Admin→「转移领导权」）；仅转交前弹 ConfirmTransferLeadership{目标名}；操作后角色/成员数/AllianceName、系统消息类型/文本、徽章与预览；每步 `AllianceState` 落盘；Leader 退位继任/最后一人解散 | A18/A19；任何自造「Kick this member?」「Leave this alliance?」确认若仍出现即差异 |
| `social.alliance.trophies` | 入盟后点 Trophies tab；点默认奖杯格 | TrophiesWindow alpha/active；CurrentActiveBadge 名/计数文本；TrophyDisplay 格数、title/description、进度条 fillAmount/计数；点格后 TrophyInfoPopup 文本/显隐；返回 General | A20/A21 默认 1 枚定义可用 |
| `social.alliance.badge_preview` | 入盟后回主菜单/社交窗稳定快照 | 主菜单 SOCIAL 角标、Alliances 键角标 alpha/OneText；Alliance 页 ChatPreview 容器可见性/两行 Label | 补 SOC-03/05 |
| `social.duel.popup_static` | Instant duel 输入「  测试名  」→点；关闭；好友行 Challenge；聊天 Challenge | DuelPopup 文本是否保留空格（不 Trim）；Skirmish/Classic 钮文本（Continue）与可用态；点 Skirmish（有卡组）只产生日志，不开局、不弹等待窗；无卡组模式时横幅文本 | 预期抓到 DU-03/04 产品缺口；不把「只日志」记通过 |
| `social.challenge.pending_button`（需测试注入→标夹具） | 仅动态验证红点/确认框时由既有测试口 AddPending（非真实输入路径，不作验收通过） | FriendsBadge 即时出现；ChallengeButton active；点它→确认框 ReceiveChallenge 文本/左 Cancel 右 OK；点 OK 后 Pending 减、TryStart 失败日志 | 只能用来说明 UI 反应；不能证明「收到真实好友挑战」 |

### 6.3 社交新功能动态验证必需的只读 state 字段（建议给通用探针加 `state` 只读适配，默认关）

- 存储层：`SocialOfflineStore.Loaded`、`LastSaveOk`、`LastSaveError`；`SaveCenter.RootDir`（确认隔离）、`SaveCenter.LastWriteOk`；各键文件存在性/字节数/mtime/hash（runner 侧读盘，不经探针）。
- 好友：`SocialData.Friends` 每项 `{Name, Id, Online, Status}`、数量、`SocialOfflineStore.IsFriendName(...)`；`PendingPracticeMatches` 每项 `{PlayerName, PlayerId?, ModeKey, PlayerFirst}`、`FriendsBadge` 当前值、`ChallengeButton` active/alpha。
- 聊天：`ChatMessages` 每项 `{Type, Channel, Sender, PlayerId, Mine, Text, LocData, TimestampMs, TranslationStatus}`；`ChatCache.BlockedPlayers`；`IsChannelMuted(0/1)`、`IsAllianceChannelActive()`；`ChatPanel.LastOpened` 的 `_activeChannels`/当前 tab/行数/输入框 hint/按钮可交互/OptionsFor；主菜单 ChatPreview 容器 fillAmount/scale、两条 Message Preview 文本与可见性。
- 联盟：`AllianceSnapshotForTest()` 或等价的只读投影：`{AllianceName, MyRoleId, IsMember, Members[{Id,Name,RoleId,Role,Online,Status,Rating,DraftRating,IsPlayer}], Invitations, OpenAlliances/Catalog, Current{Desc,Region,Privacy,Rating,DraftRating,BadgeId,BadgeTier}}`、`AllianceChannelMessageCount()`、`AllianceLastPersistOk`、`AllianceTrophyModel.Defs/States/VisibleCount`。
- 弹窗/窗栈：`WindowsManager` currentWindow 类型、openWindows、`DuelPopupWindow` 是否打开/OpponentName/PlayerId/两钮 interactable/文本、`PlayerProfileWindow.ViewedPlayer`、`ChatPanel` 是否打开、toast 当前文本/队列、`SocialWindow` 当前页签/当前子页（General/Trophies/Edit）。
- UI 采样（直接走 `ShellRuntimeProbe` 的 snapshot/watch 按 path/name/type）：Label 文本/ActualFace/字号/对齐/颜色/可见；ImageQuad sprite/tint/alpha/rect；行容器子节点数量；角标 alpha；确认框压暗 alpha。注意复刻自绘不是 uGUI，要按 `Label/ImageQuad/GameWindow` 适配，而非原版 TMP/Image。

### 6.4 原版侧只读探针的设计路线

1. **通用协议已够「读参数」**：`ShellRuntimeOracleProbe`（oracle 侧）与 `ShellRuntimeProbe`（replica 侧）共用 `wf-runtime-trace/1`；在 scenario JSON 的 targets 里先用 `type/path/name` 查询即可对 6.1 的页面采 Label/TMP/Image/CanvasGroup/RectTransform，不必等各域适配器。建议为社交加逻辑键（`social.tabs.alliance.bg`、`social.tabs.friends.bg`、`social.alliances.join.btn.bg`、`social.alliances.create.btn.bg`、`social.friends.add.btn.icon`、`social.friends.duel.btn.icon`、`social.chatpreview.container/row0/row1`、`duel.popup.root/skirmish/classic`…）只是为了可读与对齐两端键名。
2. **不要尝试用原版离线客户端直接采 vanilla 聊天/挑战/匹配业务数据**：默认 `ChatBanProbe` 已封、`ChatProbe` 被禁；`DuelRelayProbe/SocialCloudProbe/AllianceCloudProbe/MatchClientProbe/NavSocialProbe` 会改行为或走云端自设计，属于「离线 mod 线观测」，报告里必须标 `environment_tags: offline_mod, fake_server, modded_*`，不得写 L4。
3. **原版运行 L3 只扩展在未改的静态壳上**：Alliances 未入盟各只读页、Friends 空态/本地校验 toast、DuelPopup 打开后静态外观；如果要采「已入盟 Member/General/成员选项/奖杯页」，需 fake server 状态夹具或云端 relay 注入本地联盟（mod 数据），只能 L3(mod) 且先核对 RPT446 的「deviceb 有 1 联盟」与 RUN1 实际未入盟的矛盾。
4. **原版侧专用只读探针（如果要更细）**：可在 `ShellRuntimeOracleProbe` 的社交适配器里只读 `PlayerDataManager.friendsData.friendList`、`AlliancesController.CurrentGroupCached/Members`、`ChatGlobalManager.subscribedChannels/Messages` 等（若离线 mod 仍有这些对象）→ 输出 `state`；但凡被 mod 接管的（聊天被禁/被 Inbox、好友来自云端 relay）结果要标 `modded` 不可作 vanilla。

### 6.5 只能「复刻运行态 + 静态原版」的条目（原版线上已关，接受不做 L4）

AM-03/06/07/08/09（联盟远端写、奖杯进度、邀请入盟）、FR-03/FR-09（按名查人真实加好友、他人公开资料）、CH-01..16（整个 vanilla 聊天：频道订阅推送、真实广播与对端接收、历史下载、在线禁言、翻译、上报；离线 mod 替换）、DU-03/04/05（好友挑战在线检查、私聊邀约/撤回/收挑战）、MP-01（原版服务器下发在线入口）、全部对局中官方 Photon 同步（MP-07..12）、对局内对方台词真实网络到达、原版官方匹配/重连服务器行为。
这些只能：① 静态真值（AUD / prefab / 反编译官方词条）；② 复刻 Player 隔离档上的 L2 功能验证（对 🔶 本地模拟后端断言行为、落盘、重启、UI 状态）；③ 报告里明确写「无原版运行对拍（原版线上已关/被 mod 替换）」。不得把复刻 L2 冒充原版 L4。

### 6.6 复刻侧联机的现实与优先级建议

- **P2（阻塞性事实）**：D4 复刻当前没有任何可达的联机建立入口；在此状态做「联机探针」只能测 Editor 测试或死代码。若用户要 D4 复刻的联机体验，需要单独立项决策：恢复一个自设计入口（原 Online 页是 🔶，不是原版 UI）或改用其他联机方案；探针只能等有真实运行路径后再验。不要把它记成「原版对齐」——原版在线对战是服务器匹配，我们的是自设计 P2P。
- **若恢复**：最小动态验证需要双实例（两目录、两套存档/端口）或 Editor 假传输双端；只读事件流应记录 `NetSession.State/Role/PeerName/LastError`、`NetRuntime.LobbyHandled`、`NetMatchmaking.HasOpponent/FoeName/ModeMismatchCloses/LastHint`、`NetBattle` 的 seq/action kinds/state hash/reconnect deadline/finish wait；输入注入仍走真实 UI/真鼠标；「对手掉线」要有可控断线手段（杀一端/停服务），场景标 `state_mutating/隔离`。
- **原版对局内台词（MP-13）**可先在离线 PC vs AI 战斗里用 `Battle4Probe` 的 `b4:chat` 钩子采真实气泡/语音触发数据（L3，注明 AI 对手而非远端玩家），复刻侧在 D4 战斗里 PlayerBuild 实测同一 `DisplayWarlordChatMessage` 等价路径；原版远端 `PUNReceiveChatMessage` 仍 ⛔。
- **存档隔离**：`SaveCenter.OverrideRoot` 是 C# 静态只读注入，`PlayerBoot` 无 env/arg 可设 → 建议通用底座加一个仅诊断环境的存档根覆盖（如 `WF_RUNTIME_SAVE_ROOT` 或 `SaveCenter.OverrideRoot` 初始化），否则每个写场景必须 `robocopy` 备份 `C:\warpforgesave` 并在结束后逐字节恢复+核对 hash；`WarpforgeNet.json` 等旧 Net 配置在真档根，也一并保护。

## 7. 最关键 10 条空白（按影响排序）

1. **复刻侧 D 域零 Player 运行动态数据**：新社交全部只有代码/（未跑的）Editor 断言；没有一项 L2。通用 `ShellRuntimeProbe` 至今没有任何 social/mp 语义适配/场景/run 输出；`wf_runtime_diff.py`、`wf_pixdiff.py` 尚未落地，D 域无对拍器可用。→ 下一步先重建 Player + 首个竖切 `social.first_boot_seed` / `social.chat.open_from_preview`。
2. **社交新代码未跑过任何测试**：22:47 仅 typecheck 0/0；`SocialAlliance_Assert.cs`、`SocialChatFriends_Assert.cs` 与改过的 B102* 断言无执行日志。种子/落盘/成员操作/系统消息/预览等实际是否绿完全未知。
3. **vanilla 聊天运行态不可得且离线 mod 默认封禁**：`ChatBanProbe` 默认装；`ChatProbe` 本地模拟默认不装且非 vanilla；顶部是收件箱。CH-01..16 原版侧全 ⛔ → 只能静态原版 + 复刻 L2。任何声称「原版聊天运行验证」的说法都不成立。
4. **好友挑战整条发送/接受链没有产品实现**：DuelPopup 点 Skirmish/Classic 只打日志；`SendPracticeInvitation` 未被调用、无传输；收到挑战无生产者；`ChallengeManager.TryChallengeMatchStart` 依赖的 P2P 无会话 → 好友挑战仅到「弹窗+本地状态」，DU-03/04/05 全 ❌。
5. **D4 复刻联机无生产入口**：设置回 vanilla 后 `StartHost/CheckConnection` 仅 Editor 调用；全仓旧 P2P 栈（16 个 MP 条目）只有 Editor 自检，无一条 Player 运行 trace；原版侧对应又多 ⛔ 或仅离线 mod 自设计观测，所以联机是「复刻不可用 + 无动态证据」的双空白。
6. **离线 mod 联机探针不能当原版 golden，且不少专用日志本轮只有启动行**：`team2v2.tsv` 仅 PATCH、`opponentleft.tsv` 仅 INSTALL、`duel_arbiter/disconnect/popup_suppressed` 当轮空；`socialcloud/alliancecloud/duelrelay` 仅 INIT；MPA 的 12-12 `duel_arbiter.tsv` 也仅 16 B。原版线上全部 ⛔；离线线虽写出 6 个 ✅ 专属工具，但「真的对到人/掉线/好友挑战」的本轮动态证据大多不存在，需要主代理新跑受控双开场景。
7. **截图/通用树不足以承载社交对拍**：`wf_agent tree` 无 TMP 文本/颜色/alpha/材质，且 active≠可见（ChatPreview 在 Inbox 打开时仍 active、Button rect=0）；D 域每行需要的文字/字体/色调/选中底图/角标时序只能靠通用运行时探针 snapshot/watch。原版侧通用探针虽已写但 D 域无适配器、未按社交场景实采。
8. **联盟已入盟整族没被原版运行采过且数据自相矛盾**：RPT446 写「deviceb 存档 1 联盟」，RUN1 画面/树却是未入盟分支；AM-01..08 的 General/Edit/成员选项/奖杯全部无 L3 样本。现在只能靠复刻种子进 MemberVariant，原版侧的视觉对照是空白（⛔ 真实多人数据，fae server 夹具也只 L3-mod）。
9. **新档默认被合成种子改写且会落盘**：3 好友、2 条 Global、1 邀请、3 个开放联盟（还含满员/Private 行）全是 🔶 自设计；旧口径「默认恒空、不塞假数据」被取代。若这并非产品/用户明确要的默认体验，需要主代理/用户拍板；验证时这些值绝不能当原版数据对拍，且种子落盘会改变新老档行为（已删光好友后不重播）。
10. **未实现/仅远端的明确功能缺口未在回交摘要中消失**：对方资料窗六页只有空态（无 🔶快照）；资料页邀请入盟/取消邀请（AM-09）零实现；聊天翻译（CH-14）、Report 上报、ShareDeckOnChat（CH-17）、DeckShare 导入后回调（CH-15）缺失；成员编辑权限/继任等规则为自定；`SaveCenter.OverrideRoot` 无 Player 入口使任何写场景都有污染真档风险，需要隔离闸先落地。

## 8. 调查边界与未验证项

- 本子代理严格只读：没运行游戏/Editor/Unity/构建/测试/git；所有「已有动态证据」是对已有文件/TSV/报告/目录时间戳的读取，未复验其真伪。typecheck 0/0 来自 `_tmp_view/s446_accept/typecheck_all_agents_final.txt`（22:47）的文本读取。
- 调查期间有并行施工在写 `CORE/ShellRuntimeProbe.cs`、`PROBE/ShellRuntimeOracleProbe.cs`、`ModMain.cs`、`wf_runtime_run.py` 等（22:53–22:54）；§1.4 是那一刻的状态，可能很快变化。本件没有把这些在建工具算入任何条目覆盖。
- 离线原版客户端运行的是 mod+fake server；本次未新跑，故「可采」多写 🟡 潜在/已有通用树；`RUN1` 仅证明 Alliances 未入盟 + Friends 空态两项可观察。TSV `PHASE0`/`MPA` 的 mtime/内容为文件读取，不代表本轮重新取证。
- 原版 prefab/反编译证据主要转引 `AUD`（会话441 静态审计，57 条）、`阶段二_*_原版规格.md`、`旧调查 §A–§G` 以及本次源码 grep 的原始类名；未逐条重读全部 Ghidra C。`Tournament` 在 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy` 仅 1 文件命中（OnlinePendingReward.cs 的奖励字段），无赛事类/界面证据 → 未列赛事条目；观战原版不存在见 `联机P2P_设计与交接.md §9·1`。
- 离线安卓线与旧报告（OFF-xxx）只作背景引用，未审计其 JS/日志；不计入 D4 统计。EXT-04 里「旧报告有 E2E」等为历史文字，不是本轮动态证据。
- 记分板/排行榜/活动积分面板（AllianceEventScorePanel）、战斗内 Alliance Panel 属相邻域未纳入 74（AUD 标相邻 A23/A24；属 D4 资料/奖励/战斗外壳另有归属）。
