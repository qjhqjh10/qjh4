// SocialData.cs — 社交那一批（联盟 / 成员 / 邀请 / 好友）的**本地数据源**
//
// ============================ 这是什么、不是什么 ============================
// 🔴 **原版这些全在服务器**（`AlliancesManager` / `FriendsManager` / `ChatGlobalManager`，
//    已关服）⇒ 本地**一条都取不到**（判据 → `资料/普查产出_0927/多人界面_入口与调用.md` §③
//    与 `社交_联盟与好友页.md` §C·4）。
// ⇒ 照「日常 / 锻造厂 / 战役 / 对局历史」那几层的先例：**表由我们自建**，默认**恒空**。
//    用户 2026-09-26 定的口径：「有什么复刻什么，**具体的数据和排名这些可以空着**」
//    —— 所以**别为了「好看」塞假数据**；页面留白就是原版没有数据时的样子（原版也没有 `Empty*` 节点）。
//
// ⚠️ **表是可写的**（不是只读的空表）：四款行模板（`AllianceInvitationEntry` /
//    `AllianceListEntry` / `AllianceMemberEntry` / `FriendInfoElement`）都照原版建好了，
//    自检要喂样本、或将来真有源，往这里 `Add` 就行 —— 同 `Shell/BattleLogData.cs` 那条先例。
// ⚠️ **字段名照原版**（`AllianceInvitationEntry` 的 `nameText/regionText/memberCountText/ratingText` 那些），
//    这样行 builder 与反编译能逐字段对上。
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>社交那一批的本地数据（**默认全空**）。</summary>
    public static partial class SocialData
    {
        // ============================================================ 我所在的联盟（`AllianceMemberTab` / `GeneralDetails`）

        /// <summary>本盟的名字（`GeneralDetails>Alliance name text`）。**空 = 没有盟** ——
        /// 原版 `AlliancesManager.CurrentGroupCached` 就是这个语义（空 ⇒ 走「未入盟」那一支）。
        /// 🔴 **本地恒空** ⇒ `AlliancesTab` 永远停在未入盟支（如实记着，不是漏做）。</summary>
        public static string AllianceName;
        /// <summary>`TrophiesWindow` 那行「已达成 N 个」的 N（原版样例 `45 Trophies Achieved!`）。</summary>
        public static int AllianceTrophies;

        // ============================================================ 好友（`FriendUIElementWarpforge`）

        /// <summary>一个好友。原版 `FriendInfo`：名字 + 在不在线（决定两个状态点哪个亮）。</summary>
        public class Friend
        {
            public string Name;
            /// <summary>🆕 **2026-10-25（E4 · 账 330②）**：好友的玩家 id —— `ChatPlayerOptionsPanel.ShowOptionsFor`
            /// 里 `AddButton.interactable = 好友表里查不到该 playerId` 的**必要输入**（原版 `FriendInfo.playFabId`）。
            /// ⚠️ 本地没有写入方（好友表恒空）⇒ 填上真数据之前这条判据恒为「查不到 ⇒ 可点」。</summary>
            public string Id;
            /// <summary>在线 ⇒ 建 `Connected Image`（原版 act F，运行时才开）；离线 ⇒ `Disconnected`。
            /// 🆕 **2026-10-27（C5 · 账 369）**：四档另有 <see cref="Status"/>（原版 `ChatPlayerStatus`：0 Default /
            /// 1 Disconnected / 2 Away / 3 Connected）。**`Status &gt; 0` 时以它为准**，否则回落到 `Online`。</summary>
            public bool Online; public int Status;
        }

        static readonly List<Friend> _friends = new List<Friend>();
        /// <summary>🆕 会话453（🔶 自有云好友桥）：本地离线好友表**本体**（只给 SocialOfflineStore 的落盘/读盘与旧自检夹具用；不随云叠加切换）。</summary>
        internal static List<Friend> LocalFriends { get { return _friends; } }
        /// <summary>好友表的读口：🔶 会话453 · 自有云在线且好友叠加态生效时返回 SocialCloudFriendsBridge 的内存云投影（只读视图；只来自服务器 friends.*，不含本地离线样例）；默认关 / 离线 / 降级 / 登出 / 401 ⇒ 恒返回本地离线表（逐字旧行为）。⛔ 云数据不写进 `_friends`。</summary>
        public static List<Friend> Friends { get { var overlay = SocialCloudFriendsBridge.ActiveOverlayOrNull; return overlay != null ? overlay : _friends; } }

        // ============================================================ 联盟邀请（`AllianceInvitationEntry`）

        /// <summary>一条入盟邀请（原版 `AllianceInvitationEntry` 的字段）。
        /// ⚠️ 原版行里那两个钮的文案是 **`Join` + `Dismiss`**（节点名却叫 `Reject`）。</summary>
        public class Invitation
        {
            public string Name;          // `nameText`
            public string Region;        // `regionText`（原版静态样例是 `Global`）
            public int Members, MemberMax;   // `memberCountText`（显示成 `17/20`）
            public string Rating;        // `ratingText`（段位图标旁的数字，本地没有段位系统 ⇒ 空串）
            /// <summary>🆕 2026-10-28（B88-B7 · 账 14①）：原版 `Group.badge`（`GroupBadge` → `featuredTrophy.reward`）拆成的两格 ——
            /// `BadgeId` = `AllianceBadge.uniqueId`（映射见 `AllianceBadgeArt`）· `BadgeTier` = `GroupBadge.tierLevel`
            /// （画档位框 `Max(0,tier-1)`）。默认 null/0 ⇒ 默认徽章 + TIER1（= 原版 `DefaultTrophy` 回落支）。⚠️ 本地无写入方。</summary>
            public string BadgeId; public int BadgeTier;
        }

        static readonly List<Invitation> _invitations = new List<Invitation>();
        public static List<Invitation> Invitations { get { return _invitations; } }

        // ============================================================ 公开联盟（`AllianceListEntry`）

        /// <summary>公开列表里的一行（原版 `AllianceListEntry`；尾部只有一个 `Join`）。</summary>
        public partial class AllianceListing
        {
            public string Name, Region, Rating;
            public int Members, MemberMax;
            /// <summary>🆕 **2026-10-27（E9 · 账 21）**：原版 `Group.privacy`（`GroupPrivacy`：**0 = Open / 1 = Private**，
            /// 判据 = `out_cpp2il_dev_ilspy/GroupPrivacy.cs` 的枚举序）。两个消费者都在
            /// `AllianceListEntry.Initialize`（`GroupPrivacy.cs` 同批实读）：
            /// ① `joinButton.interactable = privacy == Open &amp;&amp; MemberCount &lt; maxMemberCount`；
            /// ② `privacy == Private` ⇒ `joinButton.text` 换成词条 `SocialMenu/Alliances/Privacy/Private`。
            /// 默认 0（Open）= 「公开」是这一列的本义，也保住既有夹具（不写这个字段）的可见态不变。</summary>
            public int Privacy;
            /// <summary>🆕 2026-10-28（B88-B7 · 账 21①）：同 `Invitation.BadgeId / BadgeTier` —— 原版
            /// `AllianceListEntry.Initialize` 里 `badgeDrawer.Draw(Group__get_Badge(group))`（`AllianceListEntry__Initialize.c:80-81`）
            /// 要的那两格。默认 null/0 ⇒ 默认徽章 + TIER1（原版 `DefaultTrophy` 回落支）。⚠️ 本地无写入方。</summary>
            public string BadgeId; public int BadgeTier;
        }

        static readonly List<AllianceListing> _openAlliances = new List<AllianceListing>();
        public static List<AllianceListing> OpenAlliances { get { return _openAlliances; } }

        // ============================================================ 联盟成员（`AllianceMemberEntry`）

        /// <summary>一个成员（原版 `AllianceMemberEntry`）。⚠️ 行里两处评分圆：
        /// `Draft Rating` 的图标是**骷髅**（`40k_battle_Win Skull`）、`Ranked Rating` 的是**段位图标**
        /// （`40k_UI_icon_ranked_Skirmish`）—— 两处**不是同一张图**，别弄混（§A·2·3 第 474/478 行）。</summary>
        public partial class Member
        {
            public int Index;            // `indexText`（行首那个名次数字）
            public string Name;          // `playerName`
            public string Role;          // `playerRole`（原版样例 `Alliance Master`）
            public bool Online;          // `status`（在线点）
            public string AvatarArt;     // `playerAvatar` 的立绘（`Resources/Art/avatars/` 那批的名字）
            public string DraftRating, RankedRating;
            /// <summary>是不是「我」自己 —— 原版 `isPlayerEntryColor` 会给这一行的几件**换色**
            /// （`graphicsToChangeColorIfIsPlayer`）。✅ **2026-10-31（B107_W13 · N94）就地订正（铁律 5）**：原句「颜色值**本地读不到**（§C）⇒ 不换色」**已过期** —— 颜色值是 prefab 序列化实读、已在 `AllianceMemberRow.IsPlayerEntryColor`（`Shell/AllianceMemberTab.cs`）落地，并在建行时覆盖 `background`/`Image` 两颗。</summary>
            public bool IsPlayer;
            /// <summary>🆕 **2026-10-25（N9 · 账 31）**：数值评分（原版 `GroupMember.Rating`，**int**）。
            /// 原版 `AllianceMemberList.Initialize` 用 `OrderByDescending(m =&gt; m.Rating)` 排序、
            /// 行号取**排序后序号**（判据 → `AllianceMemberList.cs` 的两个排序 lambda `b__6_0` / `b__6_1`）。
            /// ⚠️ 与 `DraftRating` / `RankedRating`（**显示串**）不是一回事：那两个只是行里印出来的字。</summary>
            public int Rating;
            /// <summary>🆕 **2026-10-27（C5 · 账 373④ / 123）**：成员的原版 id（`GroupMember.id`）。
            /// 两个消费者：`SetCurrentGroupCached` 的**按 id 去重**，以及 `AllianceMemberOptionsPopup` 的
            /// `IsFriend`（那一半归账 30）。⚠️ 本地没有写入方（联盟成员表恒空）。</summary>
            public string Id;
            /// <summary>🆕 **2026-10-27（E9 · 账 30①）**：成员角色的**数值**（原版 `GroupMember.role`，
            /// `GroupRole`：`0 Member / 1 Moderator / 2 Admin / 3 Leader`，判据 = `out_cpp2il_dev_ilspy/GroupRole.cs`
            /// ＋ `AllianceMemberEntry.Initialize` 把 `((Enum)role).ToString()` 拼成词条键 `SocialMenu/Alliances/Role/{名}`）。
            /// <para>🔴 **与 <see cref="Role"/> 不是一回事**：那个是**显示串**（原版样例 `Alliance Master`），
            /// 只用于行里的字；这一格才是 `AllianceMemberOptionsPopup.MemberView.Role` 要的 **int**
            /// （`outrank = SameGroup &amp;&amp; Role &lt; MyRole` ⇒ Promote/Demote/Kick 三颗的显隐判据）。</para>
            /// <para>⚠️ 本地没有写入方（联盟成员表恒空）⇒ 默认 0；填真数据时**两格要一起填**
            /// （`RoleText(RoleId)` 能直接算出 <see cref="Role"/>，见 `SocialData.RoleText`）。</para></summary>
            public int RoleId;
        }

        static readonly List<Member> _members = new List<Member>();
        public static List<Member> Members { get { return _members; } }

        // ============================================================ 聊天（`ChatMessageUI` / `ChatTab`）

        /// <summary>一条聊天消息（原版 `ChatEntryView` / `ChatMessageUI` 的那几个字段）。
        /// ⚠️ 频道只有两个值：`Global` / `Alliance`（`ChatRoom` 枚举）—— **字符串就是它俩**。</summary>
        public class ChatMessage
        {
            // 原版 `ChatMessageType` 的 17 个值（判据 = `out_cpp2il_dev_ilspy/ChatMessageType.cs`，逐个照抄）。
            // ⚠️ 只有下面标了「有模板」的 6 个会在 `Text()` 里出正文；其余原版一律 `return ""`。
            public const int TypePractice = 0, TypeDeletePractice = 10, TypeJoin = 20, TypeLeave = 30,
                             TypeAskLeadership = 40, TypeMessage = 50, TypeKickPlayer = 60, TypeInvitePlayer = 70,
                             TypePromoted = 80, TypeDemoted = 90, TypeAnnouncement = 100,
                             TypePracticeMatchStarted = 110, TypePracticeMatchEnd = 120, TypeRally = 130,
                             TypeReplayShare = 140, TypeDeckShare = 150, TypeRewardShare = 160;
            /// <summary>原版 `ChatMessageType` 的数值（判据 = `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ChatMessageType.cs`，
            /// 17 个值逐个照抄）。🆕 **2026-10-27（C5 · 账 291/302）**：`GetMessage()` 就是按它分支的。
            /// <para>🔴 **默认 = `Message(50)`（字段初始化器）**：本仓既有的聊天夹具（`Editor/MainMenuScene.cs`
            /// 那一条 `ChatMessages.Add(new …{ Channel, Sender, Time, Text … })`）不写 `Type`
            /// ⇒ 若默认是 0（`Practice`）那一档 `GetMessage()` 返回空串，**既有断言会一夜变红**。
            /// 原版没有「缺省类型」这一说（服务端每条都带类型）⇒ 这个缺省是**我们的**、只服务本地夹具。</para>
            public int Type = 50;        // ChatMessageType.Message
            /// <summary>🔴 **2026-10-27 恢复（调度台）**：C5 重写本类时把这格删了，而 `ChatTab.cs:156/176`
            /// 与 `MainMenuRuntime.cs:3700` 都在读它 ⇒ 全仓 CS1061。原语义不变：频道名（<c>"Global"</c> / <c>"Alliance"</c>）。</summary>
            public string Channel;
            public string Sender;
            public string Time;          // 原版样例 `1d 6h`（相对时间，服务器给；**没有 TimestampMs 时用它**）
            /// <summary>🆕 **2026-10-27（C5 · 账 305）**：原版 `ChatMessageData.timestamp`（Unix 毫秒）。
            /// 原版 `ChatMessageUI.UpdateTimer` = `FromUnixTimeMilliseconds(timestamp)` 与 `UtcNow` 求差
            /// ⇒ `GetTimeStringWithSingleDigit(ts, eventTimer:true)`。**&gt;0 才现算**，否则回落到 <see cref="Time"/>。</summary>
            public long TimestampMs;
            /// <summary>原版 `ChatMessageData.data`：Join/Leave/KickPlayer 时是**词条键**；
            /// Promoted/Demoted 时是**角色**（int 或 `a/b/Role` 这种串）；DeckShare 时是**多行文本，末行才是卡组串**。</summary>
            public string LocData;
            /// <summary>原版 `ChatMessageData.targetPlayerName`（`{targetPlayer}` 那个占位符）。</summary>
            public string TargetPlayer;
            /// <summary>原版 `ChatMessageTranslation`：0 Normal / 1 Translating / 2 Translated。
            /// 本地**没有翻译服务**（`TranslationService` 走远端）⇒ 恒 0（见 `ChatMessageRow` 正文那一段）。</summary>
            public int TranslationStatus;
            public string Text;
            /// <summary>自己发的 ⇒ 走 `Player Header`（头像靠右）；别人的 ⇒ `Friend Header`（头像靠左）。</summary>
            public bool Mine;
            /// <summary>🆕 **2026-10-25（E4 · 账 303/314/330）**：发信人的玩家 id ——
            /// 选项面板那两件（`Add as a friend.interactable` = 好友表里查不到该 id · `Block`/`Report`/`Profile`
            /// 的目标）都要它（原版 `ChatMessageData.playerPlayfabId`）。
            /// ⚠️ 本地**没有写入方**（聊天表由自检填）⇒ 默认 null；判据链已通，真数据到了自己生效。</summary>
            public string PlayerId;
            public string AvatarArt;
            /// <summary>行高。&lt;= 0 就用原版 `_DefaultItemSize` = 60。</summary>
            public float Height; public string TranslatedText;   // TranslatedText = 原版 `ChatMessageData.translatedMessage`（译好的正文；**非空** ⇒ `GetMessage()` 用它，见 `Text()`）。写方 = 远端 `TranslationService` 成功回调（P3/关服）⇒ 本地恒 null。🆕 2026-10-31 `B109_E21`（追加在同物理行 ⇒ 本文件零行号漂移）
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453 自建云聊天桥，SocialCloudChatBridge）：下面两格只服务自建云频道（Global / Alliance），离线本地消息默认 0 / null（旧行为不变）。
            /// <summary>🔶 服务端消息 id（`chat.send.message.id` / `chat.history.messages[].id`）；0 = 纯本地消息（无服务端身份，不参与云端举报/历史去重）。</summary>
            public long ServerId;
            /// <summary>🔶 云端发送的客户端幂等键 `opId`（`chat.send.opId`）；不确定失败后的本地回退行也保留它，供历史轮询把己方回声就地升级（见 SocialCloudChatBridge）；null/"" = 非云端发送。</summary>
            public string ClientOpId;
            // 🔶 自己设计（非原版 · 服务器相关 · 会话454）：来源 + 联盟云消息所属盟。只用于「自有云在线接管某频道时只画云来源行」的显示过滤；
            //   离线/降级/登出根本不读这两格（原表照画，旧行为零变化）。旧档缺这两格 ⇒ Source=0 / AllianceId=null（本地来源）。
            /// <summary>🔶 0 = 本地离线/合成样例或离线模拟发送 · 1 = 自有云回执/历史 · 2 = 自有云发送未获确认时的本机回退回显（仍是本机行，不是服务端消息）。</summary>
            public int Source;
            /// <summary>🔶 仅 Channel=Alliance 且来自自有云时非空：服务端 `allianceId`（服务器按盟分桶；换盟后旧盟消息不混进新盟频道）。</summary>
            public string AllianceId;
            public const int SourceLocal = 0, SourceCloud = 1, SourceCloudFallback = 2;
        }

        static readonly List<ChatMessage> _chat = new List<ChatMessage>();
        public static List<ChatMessage> ChatMessages { get { return _chat; } }

        // ============================================================ 自检用

        /// <summary>清空全部表（与 `ForgeData.ResetForTest` / `BattleLogData.ResetForTest` 同族）。
        /// 🆕 **2026-10-04（A55④）**：两个**静态标量**（`AllianceName` / `AllianceTrophies`）也一起清 ——
        /// 它们原来**不在**清理范围内：自检喂完数据忘了手动清，值就会**漏到后面的断言里**
        /// （上一批那一段正是手动清的 —— `Editor/MainMenuScene.cs` 那两句「⚠️ 手动清（`ResetForTest`
        /// 不管这个字段）」，本批一并订正）。
        /// 判据 = 本文件表头那条语义「**默认全空**」：`AllianceName` 空 = 没有盟（原版
        /// `AlliancesManager.CurrentGroupCached` 恒空 ⇒ 恒走未入盟支）；`AllianceTrophies` 0 = 一个没达成。</summary>
        public static void ResetForTest()
        {
            _friends.Clear(); _invitations.Clear(); _openAlliances.Clear(); _members.Clear(); _chat.Clear();
            AllianceName = null;
            AllianceTrophies = 0;
            MyRoleId = 0;                 // 🆕 2026-10-27（E9 · 账 30）：静态标量，同上面两颗一起清
            ResetAllianceOfflineForTest();   // 会话446：联盟离线权威仓库（SocialData.AllianceRuntime.cs，联盟代理提供）的测试复位钩子 —— 清回「未入盟 · 空目录 · 空邀请」且不删盘
        }

        /// <summary>联盟人数上限（原版 `AlliancesConfig.maxMemberCount`，`Members: {n}/{cap}` 的那个 `cap`）。
        /// 🔴 **2026-10-25（N9 · 账 31）**：原版读的是 `ConfigManager.GetConfig&lt;AlliancesConfig&gt;()`，
        /// **本仓没有那份配置资产** ⇒ 取 **20**：它就是 prefab 出厂样例串 `Members: --/20`
        /// （`MonoBehaviour_5317387791711264931.json` / `…_6451041557333008547.json` 的 `m_text` 实读）
        /// 里印的那个数。⚠️ **这是「prefab 样例值」，不是从配置读到的真值**（本地无该配置）。</summary>
        public static int MemberCap = 20;

        // ============================================================ 🆕 2026-10-27（C5 批）
        // 🔴 纪律：这一整段**追加在类尾**（本文件被账按行号引用 —— 行号只在上面的 `Member.Id`
        //    那一处 +1，其余改动全是「末尾追加」）。

        /// <summary>本盟缓存的写入时刻（原版 `AlliancesManager.currentGroupCachedAt`；原版存的是
        /// **服务器时间** `ServerDateTime`，本地没有服务器时钟 ⇒ 用 `DateTime.UtcNow`）。
        /// 判据 = `AlliancesController__SetCurrentGroupCached.c` 与 `…__InvalidateLocalGroup.c`。</summary>
        public static System.DateTime CachedAt;

        /// <summary>= 原版 `AlliancesController.InvalidateLocalGroup()`（**逐句**，判据
        /// `d:/2/tools/decomp_full/AlliancesController__InvalidateLocalGroup.c`）：
        /// ① `currentGroupCached = null` ⇒ 本仓 = <see cref="AllianceName"/> 置空
        /// ② 成员表清空 ③ `currentGroupCachedAt = default` ⇒ <see cref="CachedAt"/> 归零。
        /// <para>⚠️ **调用点**：原版谁调它本代理**没查到**（`grep InvalidateLocalGroup` 在 ILSpy 全树只有
        /// 定义本身 —— 与「ILSpy 会丢异步状态机体 / 会内联」同族，**没查到 ≠ 不存在**）⇒ 本仓**不接线**，
        /// 只提供 API 并出声（⛔ 不自己发明触发源）。</para></summary>
        public static void InvalidateLocalGroup()
        {
            AllianceName = null;
            _members.Clear();
            CachedAt = default(System.DateTime);
            UnityEngine.Debug.Log("[SocialData] `InvalidateLocalGroup()` ⇒ 盟名清空 / 成员表清空 / 缓存时刻归零"
                                + "（原版 `AlliancesController.InvalidateLocalGroup`；本地没有触发源，只留 API）");
        }

        /// <summary>= 原版 `AlliancesController.SetCurrentGroupCached(Group g)`（**逐句**，判据
        /// `AlliancesController__SetCurrentGroupCached.c`）：写盟名 + 把 `g.members` 并入成员表 + 记缓存时刻。
        /// <para>① **按 id 去重替换**（原版是整表替换语义：先从 `members` 里删掉同 id 的旧条目、再追加）；
        /// ② **同名不同 id 都保留**（判据只看 id）；③ `CachedAt = DateTime.UtcNow`（原版是 ServerDateTime）。</para></summary>
        public static void SetCurrentGroupCached(string name, IList<Member> members)
        {
            AllianceName = name;
            if (members != null)
            {
                for (int i = 0; i < members.Count; i++)
                {
                    var m = members[i];
                    if (m == null) continue;
                    int at = -1;
                    if (!string.IsNullOrEmpty(m.Id))
                        for (int k = 0; k < _members.Count; k++)
                            if (_members[k] != null && _members[k].Id == m.Id) { at = k; break; }
                    if (at >= 0) _members[at] = m; else _members.Add(m);
                }
            }
            CachedAt = System.DateTime.UtcNow;
        }

        /// <summary>= 原版 `FriendsData.IsFriend(string playerId)`（判据 `FriendsData.cs:40`）：
        /// 好友表里有没有这个 id。**✅ 全仓唯一一份** —— `ChatPanel.IsFriend` 转调这里
        /// （两处写同一规则 = 迟早不一致）。空 id 一律 false（原版没有 id 的 `Friend` 也匹配不上）。</summary>
        public static bool IsFriend(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return false;
            // 🔶 会话453：走 `Friends` 读口 ⇒ 自有云叠加生效时按云端好友 pid 判断（云在线）；否则仍是本地离线表。
            var list = Friends;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Id == playerId) return true;
            return false;
        }

        // ============================================================ 聊天气泡正文（账 291 / 302）
        /// <summary>= 原版 `ChatMessageData.GetMessage()`（**逐句**，判据 `decomp_full/ChatMessageData__GetMessage.c`
        /// ＋ `out_cpp2il_dev_ilspy/ChatMessageData.cs:138-266`）。
        /// <para>**原版只有 6 条模板 + 2 条直通**（′15 种′ 那个旧口径是错的，见 `B9_社交C_派活包.md` §0·2③）：</para>
        /// <list type="bullet">
        /// <item>`Message(50)` / `Announcement(100)` ⇒ `translatedMessage ?? msg`（= 本仓 `TranslatedText` 非空就用它；本地无翻译服务 ⇒ 恒 `Text`）。</item>
        /// <item>`Join(20)` / `Leave(30)` / `KickPlayer(60)` ⇒ 键 `SocialMenu/Alliances/Messages/{类型名}`，
        ///       替换 `{playerName}` `{targetPlayer}`，再替换 `{locData}` = `GetTranslation(data)`。</item>
        /// <item>`Promoted(80)` / `Demoted(90)` ⇒ 同上，但 `{locData}` = **角色词条**
        ///       （`data` 先 TryParse 成 int、否则按 `'/'` 切末段 Enum.TryParse；解析失败 ⇒ 空串）。</item>
        /// <item>`DeckShare(150)` ⇒ 键 `…/Message/DeckShare`，`string.Format(键, playerName, deck.deckName)`；
        ///       卡组串 = `data.Split('\n')` 的**最后一行**（原版走 `CardDeck.DeserializeDeckString`）。</item>
        /// <item>其余（0/10/40/70/110/120/130/140/160）⇒ **空串**（原版就是 `return ""`）。</item>
        /// </list>
        /// <para>⚠️ **两处与原版的差异（如实记）**：① 原版 `data == null` / 卡组串解析不出时**抛 NRE**
        /// （`LAB_18065509f` 是 noreturn；服务端不会发坏数据）⇒ 我们回空串 + 出声一次，**不复刻崩溃**；
        /// ② 原版 `GetTranslation` 拿不到键时回空、我们走 `Loc.T` —— 这 6 条键**官方表全有**（已逐条现读）。</para></summary>
        public static string Text(ChatMessage m)
        {
            if (m == null) return "";
            string sender = m.Sender ?? "";
            switch (m.Type)
            {
                case ChatMessage.TypeMessage:
                case ChatMessage.TypeAnnouncement:
                    return string.IsNullOrEmpty(m.TranslatedText) ? (m.Text ?? "") : m.TranslatedText;   // 原版 `translatedMessage ?? msg`（2026-10-31 B109_E21）
                case ChatMessage.TypeJoin:
                case ChatMessage.TypeLeave:
                case ChatMessage.TypeKickPlayer:
                {
                    string t = Loc.T("SocialMenu/Alliances/Messages/" + TypeName(m.Type));
                    t = t.Replace("{playerName}", sender).Replace("{targetPlayer}", m.TargetPlayer ?? "");
                    return t.Replace("{locData}", string.IsNullOrEmpty(m.LocData) ? "" : Loc.T(m.LocData));
                }
                case ChatMessage.TypePromoted:
                case ChatMessage.TypeDemoted:
                {
                    string t = Loc.T("SocialMenu/Alliances/Messages/" + TypeName(m.Type));
                    t = t.Replace("{playerName}", sender).Replace("{targetPlayer}", m.TargetPlayer ?? "");
                    return t.Replace("{locData}", RoleText(ParseRole(m.LocData)));
                }
                case ChatMessage.TypeDeckShare:
                {
                    string data = m.LocData;
                    if (!string.IsNullOrEmpty(data))
                    {
                        int cut = data.LastIndexOf('\n');
                        string deckString = cut >= 0 ? data.Substring(cut + 1) : data;
                        var deck = RuleEngine.DeckLibrary.ImportString(deckString, CollectionData.Card);
                        if (deck != null)
                            return string.Format(Loc.T("SocialMenu/Alliances/Messages/DeckShare"), sender, deck.Name ?? "");
                    }
                    WarnOnce("deckshare", "[SocialData] `DeckShare` 消息的卡组串**解析不出来**"
                                       + "（原版这里会因空引用崩；我们回空串、不崩）");
                    return "";
                }
                default:
                    return "";       // 原版：其余类型一律 `return ""`
            }
        }

        /// <summary>= 原版 `ChatMessageUI.UpdateTimer()` 那一跳的**文本**：`DateTimeOffset.FromUnixTimeMilliseconds(timestamp)`
        /// 与 `UtcNow` 求差 ⇒ `SupportMethods.GetTimeStringWithSingleDigit(ts, eventTimer: true)`。
        /// <para>🆕 **2026-10-27（C5 · 账 305 / 298）**：`TimestampMs &gt; 0` 才现算；否则回落 <see cref="ChatMessage.Time"/>
        /// （预置串 —— 既有的夹具不写 timestamp，删了它会把自检打光）。</para>
        /// <para>判据（逐句） = `decomp_full/SupportMethods__GetTimeStringWithSingleDigit.c` +
        /// `out_cpp2il_dev_ilspy/SupportMethods.cs:1897-1945`：<b>Days &gt; 0 且 eventTimer</b> ⇒
        /// `MainMenu/Time/D`；否则 Hours ≥ 1 ⇒ `MainMenu/Time/H`；否则 Minutes &lt; 1 ⇒
        /// `MainMenu/Time/FewSeconds`（**无参**）；否则 `MainMenu/Time/M`。
        /// ⚠️ 用的是 `TimeSpan.Days/Hours/Minutes`（**分量**、不是 `TotalX`）—— 与 `TimerDisplay.FormatTimeString`
        /// 那条「严格大于 1 天」的口径**不是同一个函数**，⛔ 别互相顶替。</para></summary>
        public static string TimeText(ChatMessage m)
        {
            if (m == null) return "";
            if (m.TimestampMs <= 0) return m.Time ?? "";
            var then = System.DateTimeOffset.FromUnixTimeMilliseconds(m.TimestampMs).UtcDateTime;
            var ts = System.DateTime.UtcNow - then;
            if (ts < System.TimeSpan.Zero) ts = System.TimeSpan.Zero;      // 原版没有 clamp；本地时钟偏差保底
            if (ts.Days > 0) return string.Format(Loc.T("MainMenu/Time/D"), ts.Days);
            if (ts.Hours >= 1) return string.Format(Loc.T("MainMenu/Time/H"), ts.Hours);
            if (ts.Minutes < 1) return Loc.T("MainMenu/Time/FewSeconds");
            return string.Format(Loc.T("MainMenu/Time/M"), ts.Minutes);
        }

        /// <summary>原版 `ChatMessageType` 的枚举名（拼模板键用；只有 5 个值会用到）。</summary>
        static string TypeName(int t)
        {
            switch (t)
            {
                case ChatMessage.TypeJoin: return "Join";
                case ChatMessage.TypeLeave: return "Leave";
                case ChatMessage.TypeKickPlayer: return "KickPlayer";
                case ChatMessage.TypePromoted: return "Promoted";
                case ChatMessage.TypeDemoted: return "Demoted";
                default: return "";
            }
        }

        /// <summary>原版 `GroupRole`（0..3 = Member/Moderator/Admin/Leader）→ 词条
        /// `SocialMenu/Alliances/Role/{枚举名}`（官方表 4 条全有）。-1 = 解析失败 ⇒ 空串。</summary>
        public static string RoleText(int role)
        {
            if (role < 0 || role > 3) return "";
            return Loc.T("SocialMenu/Alliances/Role/" + RoleName(role));
        }

        static string RoleName(int role)
        {
            switch (role)
            {
                case 0: return "Member";
                case 1: return "Moderator";
                case 2: return "Admin";
                case 3: return "Leader";
                default: return "Member";
            }
        }

        /// <summary>原版 `GetMessage` 里 Promoted/Demoted 的 `data` → `GroupRole`：先 `int.TryParse`，
        /// 否则按 `'/'` 切**末段** `Enum.TryParse`。两者都失败 ⇒ -1（原版那一步会落进
        /// `GetTranslation("")`，等价于「角色一格是空」）。</summary>
        static int ParseRole(string data)
        {
            if (string.IsNullOrEmpty(data)) return -1;
            int v;
            if (int.TryParse(data, out v)) return v;
            int cut = data.LastIndexOf('/');
            string tail = cut >= 0 ? data.Substring(cut + 1) : data;
            for (int i = 0; i < 4; i++) if (RoleName(i) == tail) return i;
            return -1;
        }

        static readonly HashSet<string> _warned = new HashSet<string>();
        /// <summary>出声一次（按 key 去重；红线 = 不许静默失败、也不许每行刷屏）。</summary>
        static void WarnOnce(string key, string msg)
        {
            if (_warned.Add(key)) UnityEngine.Debug.LogWarning(msg);
        }

        // ============================================================ 🆕 2026-10-27（E9 批）
        // 🔴 纪律：这一整段**追加在类尾**（本文件被账按行号引用）。

        /// <summary>= 原版 `GameStaticData.GroupLanguages`（**两个下拉的选项表之一**，账 101）。
        /// <para>判据（**实读，不是我们编的**）= `out_cpp2il_dev_ilspy/GameStaticData.cs:2476-2507` 的静态构造：
        /// `GroupLanguages = new string[14] { "Global", "English", "Chinese", "Czech", "French", "German",
        /// "Italian", "Japanese", "Korean", "Polish", "Portuguese", "Russian", "Spanish", "Turkish" }`
        /// （原版那一段是逐槽逐字面量赋值，槽序即此序）。</para>
        /// <para>消费者 = 原版 `AllianceView.OnToggleEditClicked`：
        /// `languageDropdown.value = Array.IndexOf(GroupLanguages, alliance.region)` ——
        /// 那一跳是 `AllianceInvitationEntry` / `AllianceListEntry` 里
        /// `regionText = GetTranslation("SocialMenu/Alliances/Language/" + region)` 的**同一份词根**。</para>
        /// <para>⚠️ **我们建不出来的是「展开后的那一面」**：原版 `TMP_Dropdown` 的 `Template` 是
        /// **Unity 内置模板**（`Item Label = 'Option A'`，普查 §B·13 口径「不建」）⇒ 本表目前只用两处：
        /// ① 算「选中第几项」② 行里 `region` 的**词条键**（`Language/{region}`）。⛔ 别为了「看着能用」自造模板。</para></summary>
        public static readonly string[] GroupLanguages =
        {
            "Global", "English", "Chinese", "Czech", "French", "German", "Italian",
            "Japanese", "Korean", "Polish", "Portuguese", "Russian", "Spanish", "Turkish",
        };

        /// <summary>= 原版 `GroupPrivacy` 枚举的**选项表**（第二个下拉，账 101）：
        /// 判据 = `out_cpp2il_dev_ilspy/GroupPrivacy.cs`（`Open = 0 / Private = 1`，只有两个值）。
        /// <para>消费者 = 原版 `AllianceView.OnToggleEditClicked` 的 `privacyDropdown.value = (int)alliance.privacy`。
        /// ⚠️ 与 <see cref="GroupLanguages"/> 同一条边界：展开模板是 Unity 内置 ⇒ 不建。</para></summary>
        public static readonly string[] GroupPrivacyNames = { "Open", "Private" };

        /// <summary>本机玩家自己在当前盟里的 `GroupRole` 数值（原版
        /// `AlliancesManager.controller.CurrentPlayerCache.role`，`AllianceView.OnToggleEditClicked`
        /// 与 `AllianceMemberOptionsPopup.MemberView.MyRole` 都用它算 `outrank`）。
        /// <para>⚠️ 本地没有写入方（联盟成员表恒空）⇒ 默认 0；那一格决定
        /// `outrank = SameGroup &amp;&amp; Role &lt; MyRole` ⇒ 默认态下 Promote/Demote/Kick 恒不出（如实，不编）。</para></summary>
        public static int MyRoleId;

        /// <summary>`outrank` 要的「我的角色」：先取 <see cref="MyRoleId"/>（真数据来了就生效），
        /// 没设过就退到**成员表里标了 `IsPlayer` 那一行**的 <see cref="Member.RoleId"/>
        /// （原版这两个是同一个量：`CurrentPlayerCache.role` 就是「我」在 `g.members` 里的那一项的 role）。
        /// 两处都没有 ⇒ 0（= 最低档，与原版「无数据」等价）。</summary>
        public static int SelfRoleId()
        {
            if (MyRoleId > 0) return MyRoleId;
            for (int i = 0; i < _members.Count; i++)
                if (_members[i] != null && _members[i].IsPlayer) return _members[i].RoleId;
            return 0;
        }

        /// <summary>🆕 **2026-10-28（B89-E22 · 账 139）**：原版
        /// `AlliancesManager.GetCurrentPlayerAllianceName(out string allianceName)` —— **纯本地缓存读取**，
        /// 方法体里**没有任何后端调用**（判据 = `decomp_full/AlliancesManager__GetCurrentPlayerAllianceName.c`：
        /// 先把 out 清成 `""`，再看 `controller.CurrentPlayerCache` 在不在；在 ⇒ `out = cache.groupName; return true`，
        /// 不在 ⇒ `return false`）。
        /// <para>等价物 = 本类的 <see cref="AllianceName"/> 静态（原版那一格就是 `CurrentPlayerCache.groupName` 的缓存）
        /// ⇒ 这里只做「一条方法级的口」，**没有第二份数据**。返回 `false` ⇔ 名字从没写进来过。</para></summary>
        public static bool GetCurrentPlayerAllianceName(out string allianceName)
        {
            allianceName = AllianceName ?? "";
            return AllianceName != null;
        }

        // ============================================================ 🆕 两个下拉**喂给盒子的**选项字（账 101）

        /// <summary>🆕 **2026-10-28（`B90-N5` · 账 101）**：下拉选项的**显示字**。原版 `AllianceView.Start` 把
        /// `GroupLanguages` 映射成 `GetTermTranslation("SocialMenu/Alliances/Language/" + lang)` 再 `AddOptions`
        /// （隐私同理 `"SocialMenu/Alliances/Privacy/" + Enum.GetNames(typeof(GroupPrivacy))`）——
        /// 判据 = `out_cpp2il_dev_ilspy/AllianceView.cs:104-175` ⇒ **下拉里印的是词条译文，不是英文原名**。
        /// （14 + 2 条键在官方 13 语表 `数据/游戏数据/官方本地化_13lang.json` 里 **16/16 全在**，`B90-N5` 现核。）
        /// <para>🔴 **⛔ 别改 <see cref="GroupLanguages"/> / <see cref="GroupPrivacyNames"/> 本身**：那两张表同时是
        /// `AllianceView.OnToggleEditClicked` 里 `IndexOf(GroupLanguages, alliance.region)` 的输入 ——
        /// 换成译文会让 `.value` 恒 −1。**只在这一层映射**（喂盒子那一刻）。</para>
        /// <para>缺键 ⇒ 退回英文原名 + **出声**（红线：⛔ 不许把键名印到屏幕上）。</para></summary>
        public static string[] LanguageOptionLabels() { return MapOptionLabels(GroupLanguages, "SocialMenu/Alliances/Language/"); }

        /// <summary>隐私那两条（`Open` / `Private`），映射与出处同 <see cref="LanguageOptionLabels"/>。</summary>
        public static string[] PrivacyOptionLabels() { return MapOptionLabels(GroupPrivacyNames, "SocialMenu/Alliances/Privacy/"); }

        static string[] MapOptionLabels(string[] names, string keyPrefix)
        {
            var outp = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string key = keyPrefix + names[i];
                string s = Loc.T(key);
                if (string.IsNullOrEmpty(s) || s == key)
                {
                    UnityEngine.Debug.LogWarning("[SocialData] 下拉选项词条缺键 `" + key + "` ⇒ 该条退回英文原名 `"
                                               + names[i] + "`（⛔ 不印键名）");
                    s = names[i];
                }
                outp[i] = s;
            }
            return outp;
        }

        // ============================================================ 🆕 2026-10-28（B91-R3 批）
        // 🔴 纪律：追加在类尾（本文件被账按行号引用 —— 既有落点最高到 `:477`，本段全在其后 ⇒ 零漂）。

        /// <summary>邀请缓存的写入时刻（原版 `AlliancesController.invitationsCachedAt(+0x98)`；
        /// 原版存**服务器时间** `ServerDateTime`，本地没有服务器时钟 ⇒ 用 `DateTime.UtcNow`，与
        /// `SetCurrentGroupCached` 那一格同一口径）。</summary>
        public static System.DateTime InvitationsCachedAt;

        /// <summary>= 原版 `AlliancesController.SetInvitationsCached(IEnumerable&lt;GroupInvitation&gt; g)`（**逐句**，
        /// 判据 `decomp_full/AlliancesController__SetInvitationsCached.c` + `out_cpp2il_dev_ilspy/AlliancesController.cs:1529`）：
        /// 把传入集合**整表替换**进邀请缓存（`g == null` ⇒ 空表；非空 ⇒ `ToList()` 语义），并记缓存时刻。
        /// <para>原版那串 `Where(...).Concat(...).ToList()` 是编译器缓存的 identity 委托 —— 语义 = `g==null` 走空表支、
        /// 否则 `ToList`；末尾 `this.groupInvitationsCache(+0x90) = 列表` · `invitationsCachedAt(+0x98) = ServerDateTime`
        /// ⇒ 本仓 <see cref="_invitations"/> 整表替换 + <see cref="InvitationsCachedAt"/>（本地用 `DateTime.UtcNow`）。</para>
        /// <para>⚠️ 原版是 private、只被 `FetchGroupInvitations` 那类服务端拉取链调用（P3，本仓没有那条链）⇒ 离线
        /// **没有调用者**；这里是「**方法级等价口**」，方法体本身已闭环（零调用者也判 A：按铁律「静默失败」红线
        /// 只要求「不假装有数据源」，不要求造一个假服务端）。真数据到位时由拉取链的本地替身调它即可。</para></summary>
        public static void SetInvitations(IEnumerable<Invitation> g)
        {
            _invitations.Clear();
            if (g != null)
                foreach (var it in g)
                    if (it != null) _invitations.Add(it);
            InvitationsCachedAt = System.DateTime.UtcNow;
        }

        // ============================================================ 🆕 2026-10-28（B92-N4 批）
        // 🔴 纪律：追加在类尾（本文件被账按行号引用 —— 既有落点最高到 `:517`，本段全在其后 ⇒ 零漂）。

        /// <summary>= 原版 `AlliancesManager.BuildCurrentMember()`（**逐句**，判据
        /// `decomp_full/AlliancesManager__BuildCurrentMember.c` 全文 ＋ `Warpforge_code/…/GroupMember.cs` 的字段序）。
        /// <para>原版逐跳：① `EntityObjectsManager.GetObject&lt;GroupMember&gt;(…)` 取那个「我」的 JObject，
        /// 取不到 ⇒ **直接 return**（不建）；② `jobj["id"] = &lt;本地玩家数据&gt;`；
        /// ③ 若玩家档案那一层在 ⇒ `jobj[&lt;第二个键&gt;] = &lt;档案里那一格&gt;`，再
        /// `jobj[...] = PlayerAvatarDataManager.PlayerAvatarID` 与 `…PlayerAvatarBorderID`；
        /// ④ `JsonWrapper.DeserializeObject(jobj, typeof(GroupMember))` 把这几格灌回强类型
        /// ⇒ 效果 = **用本地玩家数据组装出「我」这一条成员**（`GroupMember` 的 `id` / `name` / `avatarId` /
        /// `avatarBorderId` 都是 `[SerializeField]` 私有字段，方法体里那四个字面量键就是它们）。</para>
        /// <para>我们的等价：本仓没有 `EntityObjectsManager`／`JObject` 那一层（Newtonsoft 只在原版），
        /// 成员行就是 <see cref="Member"/> ⇒ **直接组装一条**（等价于 ②③④ 三步的结果）：
        /// `Name` ← <see cref="ProfileData.PlayerName"/>（全工程唯一一份玩家名）·
        /// `AvatarArt` ← <see cref="ProfileData.AvatarArt"/>（= `PlayerAvatarID` 的图名口径）·
        /// `IsPlayer` ← 真（这一条按定义就是「我」，原版 `GroupMember.IsPlayer` 同义）·
        /// `RoleId`/`Role` ← <see cref="SelfRoleId"/> + <see cref="RoleText"/>。</para>
        /// <para>⚠️ **残差一格（如实记）**：原版 `id` 取自**服务端下发的玩家数据**（`+0x328`），
        /// 本地**没有玩家 id 数据源**（`Member.Id` 的 doc 早记着「本地没有写入方」）⇒ 这里留 `null`。
        /// id 到账时**只改这一行**（⛔ 别在别处另造一个 id）。</para>
        /// <para>⚠️ **零调用者**：原始调用方在 `AlliancesManager` 的服务端链里（本仓没有那条链）⇒
        /// 按账的 A 尺子①「零调用者、上游在 B/C ⇒ A」。上游 = 联盟成员表（服务器，P3）。</para></summary>
        public static Member BuildCurrentMember()
        {
            var m = new Member();
            m.Id = null;                                  // ← 本地无玩家 id 源，见上「残差一格」
            m.Name = ProfileData.PlayerName;              // = 原版 `jobj[<name 键>]`
            m.AvatarArt = ProfileData.AvatarArt;          // = `PlayerAvatarDataManager.PlayerAvatarID`
            m.RoleId = SelfRoleId();                      // = `GroupMember.role`
            m.Role = RoleText(m.RoleId);                  // 显示串（原版由 `AllianceMemberEntry` 现算）
            m.IsPlayer = true;                            // 这一条按定义就是「我」
            m.Online = true; m.Status = 3;                // 🔶 自己设计（非原版）：在线状态来自服务器，关服后本地无数据 ⇒ 「我」按恒在线填 Connected(3) · 调度台 2026-10-31 裁定
            return m;
        }

        // ================================================================================================
        //  🆕 2026-10-28（B92_N9）· 原版 `AlliancesController.GetCachedGroupById(string id)`
        //  **追加在文件尾的第二段 partial 里**（零行号漂移 —— `AllianceListing` 被 11 条账按行号钉着）。
        //
        //  判据（`d:/2/tools/decomp_full/AlliancesController__GetCachedGroupById.c` 全文 26 行，本笔现读）：
        //      new DisplayClass23_0 { id = id };
        //      Predicate<Group> match = x => x.groupId == id;
        //      if (groupListCache == null) throw;                 // 缓存没建 ⇒ NRE（原版就这形状）
        //      return groupListCache.Find(match);                 // ★ **纯本地缓存读，一次后端调用都没有**
        //  ⇒ 语义 = 「在**已经拉到的那张联盟列表**里按 id 找，找不到给 null」。
        //  ⚠️ 上游：`AlliancesManager.GetGroupById(id)` 是它的同步转发口（`AlliancesManager.cs:758`）。
        //  ⚠️ 我们这一格**恒 null**：`AllianceListing.Id` 的写入方是**服务端 `Group.id`**
        //     （账 142/143 判 D：`Group` 本体由 `AlliancesManager.GetGroupById` 取）⇒ 本地没有来源，
        //     与 `Member.Id` / `BuildCurrentMember().Id` 同一口径（⛔ 别拿 `Name` 冒充 id）。
        // ================================================================================================
        public partial class AllianceListing
        {
            /// <summary>原版 `Group.id` —— 缓存里按它找（判据 → 本节头部）。⚠️ 本地**没有写入方**（服务端字段）
            /// ⇒ 恒 null；`GroupById` 因此恒返回 null（= 原版离线时的形状），⛔ 别拿 `Name` 冒充。</summary>
            public string Id;
        }

        /// <summary>= 原版 `AlliancesController.GetCachedGroupById(id)`：在**已拉到的联盟缓存**里按 id 找。
        /// 找不到 ⇒ `null`（原版 `List.Find` 的默认返回）。⛔ 不回落、不查后端。</summary>
        public static AllianceListing GroupById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _openAlliances.Find(g => g != null && g.Id == id);
        }

        // ============================================================ 🆕 2026-10-31（B106_W25 批）
        // 🔴 纪律：追加在类尾（本文件被账按行号引用 —— 既有落点最高到 `:586` 的 `GroupById`，本段全在其后 ⇒ 零漂）。
        //    上面 `Member` 的声明行是就地加 `partial`（零行数变化），才好在**这里**补字段而不推动它下面所有行号。

        public partial class Member
        {
            /// <summary>成员这一行的在线状态（原版 `ChatGlobalManager.GetPlayerStatus(member.id)` 的返回，
            /// `ChatPlayerStatus`：**0 `Default` / 1 `Disconnected` / 2 `Away` / 3 `Connected`**；判据 =
            /// `out_cpp2il_dev_ilspy/ChatPlayerStatus.cs` 的枚举序 ＋ `AllianceMemberEntry__Initialize.c:166-192`）。
            /// <para>🔴 **0 = 「数据侧没有这一格」**：原版服务端每条成员都带状态，本地没有在线服务
            /// （解析口 = `SocialData.ResolveStatus`）。⚠️ 本地**没有生产写入方**（成员表恒空；自检夹具只写
            /// <see cref="Online"/>）—— 生产侧唯一写点是 `BuildCurrentMember()` 的「我」那一行（🔶 自己设计，见那一行注释）。</para>
            /// <para>⚠️ **与 <see cref="Online"/> 的分工**：那个 bool 是**本地兜底的二分**（在线/离线），
            /// 这一格是**原版的四档**；两者都要看时**以本格为准**（唯一口径 = `SocialData.ResolveStatus`）。</para></summary>
            public int Status;
        }

        /// <summary>🆕 **2026-10-31（B106_W25）**：把一行的 <see cref="Member.Status"/> 解析成原版 `ChatPlayerStatus`（0..3）
        /// = 原版 `ChatGlobalManager.GetPlayerStatus(member.id)` 在**本地数据侧的落点**。
        /// <para>🔶 自己设计（非原版）：在线状态来自服务器，关服后本地无数据 · 调度台 2026-10-31 裁定 ——
        /// 形状照原版：`Status &gt; 0` 就直接用它；否则**兜底读 <see cref="Member.Online"/>**
        /// （`true` ⇒ `Connected(3)` / `false` ⇒ `Disconnected(1)`）**并出声一次**（⛔ 不静默假装有状态源）。</para>
        /// <para>🔴 **「状态 → 颜色」那一段不在这里**（原版是 `AllianceMemberEntry.Initialize` 里紧跟着的三档色）：
        /// `AllianceMemberRow.StatusColorOf` 是**唯一一份**映射，⛔ 别在这边再写一遍。</para>
        /// <para>✅ **已接线 —— 2026-10-31（B106_W33）就地订正（铁律 5）**：原句「**零调用者**：消费方 `AllianceMemberRow.StatusOf` 今天自己写着等价规则（`_presence` → `<see cref="Member.Online"/>`）⇒ 它应当收敛到这里」**已过期**。
        /// 现读调用点 = `Shell/AllianceMemberTab.cs:2165` 的 `return SocialData.ResolveStatus(m);`（`_presence` 只作自检钩子、生产无调用方）。</para></summary>
        public static int ResolveStatus(Member m)
        {
            if (m == null) return 0;
            if (m.Status > 0) return m.Status;
            WarnOnce("member.status", "🔶 [SocialData] 成员的在线状态（原版 `ChatGlobalManager.GetPlayerStatus`）来自远端在线服务，"
                                    + "关服后本地没有数据 ⇒ 退回 `Member.Online`（true ⇒ Connected(3) / false ⇒ Disconnected(1)）");
            return m.Online ? 3 : 1;      // Connected / Disconnected —— 常量名见 `AllianceMemberRow.StatusConnected/StatusDisconnected`
        }

        // ============================================================ 🆕 2026-10-31（B107_W13 批 · N93）
        // 🔴 纪律：追加在类尾（本文件被账按行号引用 —— 既有落点最高到 `:586` 的 `GroupById`，本段全在其后 ⇒ 零漂）。

        /// <summary>当前赛季号 = 原版 `Group.currentSeason`（`out_cpp2il_dev_ilspy/Group.cs:33` 的私有字段 ·
        /// `:186` 的 `CurrentSeason` 属性）。
        /// <para>唯一消费者 = <see cref="AllianceMemberRow.RankedRatingText"/>：原版 `AllianceMemberEntry.Initialize`
        /// 里 `if (member.season == group.currentSeason) value = member.Rating; else value = 0;`
        /// （判据 = `out_cpp2il_dev_ilspy/AllianceMemberEntry.cs:196-207` ·
        /// `decomp_full/AllianceMemberEntry__Initialize.c:118-125`）。</para>
        /// <para>⚠️ **本地没有写入方**（`Group` 由服务端下发，P3）⇒ 默认 0；与 `Member.Season` 的默认 0 相等 ⇒
        /// 默认态 = 「同赛季、照常显示」，既有夹具（只写 `RankedRating`、不写 season）的可见态**不变**。</para></summary>
        public static int CurrentSeason;

        public partial class Member
        {
            /// <summary>成员自己的赛季号 = 原版 `GroupMember.season`（`GroupMember.cs:30` 的私有字段 · `:167` 的
            /// `Season` 属性）。默认 0；⚠️ 本地**没有生产写入方**（成员表恒空，`AllianceMemberList` 由服务端下发）。
            /// <para>消费者见 <see cref="SocialData.CurrentSeason"/> 的 doc（不等 ⇒ 评级显示 0/隐藏）。</para></summary>
            public int Season;
        }
    }
}
