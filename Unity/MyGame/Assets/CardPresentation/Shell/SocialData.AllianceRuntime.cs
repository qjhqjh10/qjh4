// SocialData.AllianceRuntime.cs — 联盟（Alliances）**离线本地权威模拟**（会话446 · 社交域恢复 S0.3 / S2）
//
// ============================ 这是什么 ============================
// 原版联盟全在 PlayFab Groups（`CreateGroup 1068` / `JoinGroup 1069` / `ExitCurrentGroup 1073` /
// `ChangeGroupMemberRole 1074` / `AcceptGroupInvitation 1076` / `RejectGroupInvitation 1077` /
// `UpdateGroupInfo 1079` …，判据见 `资料/完全复刻/取证/会话441/social/社交域原版对照静态审计_1226.md` §1.2）。
// 关服后这些回包一条都取不到 ⇒ 本文件是 **🔶 自己设计（非原版）：离线联盟的本地权威后端**。
// 只在「服务器不可达」处自设计，形状照原版：
//   · 当前联盟 = `AlliancesController.CurrentGroupCached`（本仓既有静态 `SocialData.AllianceName` + `Members` 的投影）；
//   · 邀请缓存 = `SocialData.Invitations`；公开目录 = `SocialData.OpenAlliances`（原 `GetGroupList` 的缓存）；
//   · 角色枚举 = `GroupRole`：0 Member / 1 Moderator / 2 Admin / 3 Leader（`SocialData.RoleText` 映射官方词条）。
//
// ============================ 与核心社交仓库的边界 ============================
// ⛔ 本文件**不碰**好友 `_friends`、聊天 `_chat`、屏蔽名单、禁言键，也不写 `Shell/SocialData.cs` 本体。
//   · 持久化走**独立新键** `_ours_AllianceState`（🔶 离线新增键，非原版 `PlayerDataKey`；`_ours_` 前缀是 `SaveCenter` 的硬门槛，
//     会话447 订正：旧值 `"AllianceState"` 不在键表 ⇒ 读写全被拒）—— 不覆盖好友/聊天数据；
//   · 唯一写 `ChatMessages` 的地方是联盟系统事件（Join / Leave / KickPlayer / Promoted / Demoted），
//     追加进既有 `_chat` 列表（与 `SocialData.Text(m)` 的官方模板对齐）；不新建聊天仓库。
//   · 自己那份状态全部带 `Alliance` 前缀（`_allianceStateDto` / `_allianceLoaded` / `AllianceChanged`…），
//     与其它 partial 文件不撞名。
//
// ============================ 服务端不可知处（全部 🔶 自己设计）============================
//   · 接受邀请后的自身角色 = Member(0)（新受邀成员按普通成员入盟）；创建者 = Leader(3)；
//   · Admin(2) 被 Leader 提升 ⇒ 原 Leader 降为 Admin(2)、目标 Leader(3)（`ConfirmTransferLeadership` 词条：
//     "You will lose your Leader status" ⇒ 不再是 Leader；具体降到哪一档服务端不可知 ⇒ 固定 Admin）；
//   · Leader 退出且还有成员 ⇒ 最高角色（同级取最早入盟）者继任 Leader；无人则联盟解散；
//   · 退盟后若联盟仍有人且为 Open ⇒ 放回本地公开目录（Private 不再列出）；退盟者本人看不到后续；
//   · 建盟校验：名称非空/≤32 字符、同名（忽略大小写）拒绝、描述 ≤200 字符、语言 ∈ `GroupLanguages`、隐私 ∈ {0,1}；
//   · 建盟价格（🆕 会话451 已收口）：原版按 `AlliancesConfig.createAlliancePrice` 显示（`PriceDisplay.Setup`）并在建盟成功后扣
//     `InventoryManager.Add(currency, -amount)`。官方运行值查不到 ⇒ 离线默认照假服务器自设计的占位 `{C1(free,type=40), amount:0}`
//     （🔶 非官方原价）：运行期显示 `MainMenu/Free`、成功扣 0（真实钱包不动）、不显示 prefab 样例 1000；模型与机制见 `AllianceCreationPrice.cs`；
//   · 在线状态：自己恒 Connected(3)；其他成员由种子/状态按 `Member.Status/Online` 给值；
//   · 成员评分：本地组 `Rating`/`DraftRating` 只用于展示与排序，不是真实段位。
//
// ============================ 写路径（全部经这里）============================
//   AllianceCreateGroup / AllianceAcceptInvitation / AllianceRejectInvitation / AllianceJoinOpen /
//   AllianceLeave / AlliancePromote / AllianceDemote / AllianceTransferLeadership / AllianceKick /
//   AllianceUpdateCurrentGroup / AllianceUpdateCurrentBadge。
//   每次成功：克隆 → 改 → `CommitAllianceState`（`SaveCenter.Set` → 回读 → 归一化 → 投影到
//   `AllianceName / MyRoleId / Members / Invitations / OpenAlliances`）→（可选）追联盟系统消息 → 广播。
// ============================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    public static partial class SocialData
    {
        // ============================================================ 常量 / 键
        /// <summary>🔶 离线新增存档键（非原版 `PlayerDataKey`）：联盟当前快照 + 本地目录 + 本地邀请 + 已发出的入盟邀请。只存联盟。
        /// <para>🔴 会话447 修：键**必须**带 `SaveKeys.OursPrefix`（`_ours_AllianceState`）。`SaveCenter.ValidateKey` 只放行
        /// 原版 51 键与 `_ours_` 前缀；旧值 `"AllianceState"` 会被 `Get/Set/Delete` 全部拒绝 ⇒ 联盟状态从来没有真正落过盘、
        /// 重开也永远读不回（typecheck 看不出来的接缝缺陷）。</para></summary>
        public const string AllianceStateKey = SaveKeys.OursPrefix + "AllianceState";
        /// <summary>联盟频道的 `Channel` 串（与 `ChatPanel.Channels[1]` = `"Alliance"` 同一值；原版是 `ChatRoom.Alliance`）。</summary>
        public const string AllianceChatChannel = "Alliance";
        /// <summary>🔶 离线本机玩家在联盟成员里的稳定 id（原版 `GroupMember.id` 来自 PlayFab 玩家数据）。</summary>
        public const string AllianceSelfPlayerId = "local-player";
        /// <summary>🔶 离线建盟的本地校验上限（服务端真值不可知）。</summary>
        public const int AllianceNameMaxLength = 32, AllianceDescMaxLength = 200;

        // ============================================================ DTO（JsonUtility 可序列化）
        [Serializable]
        public class AllianceMemberDto
        {
            public string Id;
            public string Name;
            public string Role;          // 枚举名 Member / Moderator / Admin / Leader（= SocialData.RoleText 的键尾）
            public int RoleId;           // GroupRole：0..3
            public bool Online = true;
            public int Status = 3;       // ChatPlayerStatus：0 Default / 1 Disconnected / 2 Away / 3 Connected
            public bool IsPlayer;
            public string AvatarArt;
            public int Rating;
            public int Season;
            public string DraftRating = "";
            public string RankedRating = "";
        }

        [Serializable]
        public class AllianceGroupDto
        {
            public string Id;
            public string Name;
            public string Desc;
            public string Region = "Global";     // GroupLanguages 枚举名
            public int Privacy;                  // GroupPrivacy：0 Open / 1 Private
            public int Rating;
            public int DraftRating;
            public string BadgeId;
            public int BadgeTier = 1;
            public int MemberMax = 20;           // AlliancesConfig.maxMemberCount（默认 20；实际配置未取到）
            public int Season;
            public long LastActivityMs;
            public List<AllianceMemberDto> Members = new List<AllianceMemberDto>();
        }

        /// <summary>会话447 · 原版 `GroupMember.HasBeenInvited` / `AlliancesManager.InvitePlayer·CancelInvitation`（1078/1080）
        /// 的 🔶 本地等价：**当前联盟已向哪些玩家发出过邀请**（只记目标标识/名字；对方收没收到不在离线范围）。</summary>
        [Serializable]
        public class AllianceSentInviteDto
        {
            public string TargetId;
            public string TargetName;
        }

        [Serializable]
        public class AllianceStateDto
        {
            public int Schema = 1;
            public AllianceGroupDto Current;                 // 非 null = 当前玩家已入盟（CurrentGroupCached）
            /// <summary>🆕 会话447（接缝必修）：**当前是否真的在盟**的显式布尔量。🔴 `JsonUtility.FromJson` 会把缺失/`null` 的
            /// `[Serializable]` 类字段物化成非 null 的空子树（工程老坑：JsonUtility 把 null 物化成整棵子树）⇒ 只看 `Current != null`
            /// 在读档后恒为真：退盟/解散写盘后重开又被当成「在盟（空集团）」。所以持久化/归一化一律以本字段 + 名字非空双判；
            /// `ToJson` 不写 null 字段 ⇒ 不在盟时 payload 没有 `Current` 键，这里显式写 `"HasCurrent": false`。</summary>
            public bool HasCurrent;
            public List<AllianceGroupDto> Catalog = new List<AllianceGroupDto>();   // 本地公开目录（Open 与 Private 都列；Private 行只展示不可加入）
            public List<AllianceGroupDto> Invited = new List<AllianceGroupDto>();   // 本地收到的入盟邀请（带目标 Group 快照）
            /// <summary>🆕 会话447：当前联盟已发出、尚未取消的入盟邀请（旧档没有这一格 ⇒ 反序列化后为 null，由 Normalize 补空表）。</summary>
            public List<AllianceSentInviteDto> SentInvites = new List<AllianceSentInviteDto>();
        }

        /// <summary>写命令的结果（不抛异常；失败带原因，UI 用它出提示）。
        /// <para>🆕 会话453（🔶 自有云联盟桥 `SocialCloudAllianceBridge`）：新增 <see cref="Pending"/> / <see cref="OpId"/>。
        /// <see cref="Pending"/> = 请求已发给自有云、**尚未收到服务器确认**（⛔ 不等于成功：此时 Ok 恒 false、Error 为空串）。
        /// 完成/失败由桥在回包后经既有 `AllianceChanged` 广播刷新；离线（默认）路径永远只回 Success / Fail，Pending 恒 false。</para></summary>
        public struct AllianceOpResult
        {
            public bool Ok;
            public string Error;
            /// <summary>🔶 会话453：自有云在线时「已发出、等待确认」（⛔ 不是成功）。</summary>
            public bool Pending;
            /// <summary>🔶 会话453：本次写命令的客户端幂等键 opId（仅 Pending 时非空；离线为空）。</summary>
            public string OpId;
            public static AllianceOpResult Success { get { return new AllianceOpResult { Ok = true }; } }
            public static AllianceOpResult Fail(string error) { return new AllianceOpResult { Ok = false, Error = error ?? "" }; }
            /// <summary>🔶 会话453：已发给自有云、等待服务器确认（⛔ 不置 Ok）。</summary>
            public static AllianceOpResult Waiting(string opId) { return new AllianceOpResult { Ok = false, Pending = true, Error = "", OpId = opId ?? "" }; }
        }

        // ============================================================ 状态（全部带 Alliance 前缀）
        static AllianceStateDto _allianceStateDto;
        static bool _allianceLoaded;
        /// <summary>联盟状态每次经仓库成功变更 / 重载后触发（UI 订阅它刷新同窗视图）。</summary>
        public static event Action AllianceChanged;
        /// <summary>上一次 `SaveCenter.Set` 联盟键是否成功（自检读口；批处理未设 OverrideRoot 时恒 false）。</summary>
        public static bool AllianceLastPersistOk { get; private set; }

        /// <summary>🤝 集成钩子（核心社交域接管）：`Add as a friend(name, id) → 是否成功`。`AllianceMemberOptionsPopup.DoAddFriend`
        /// 优先调它（由核心仓库/好友域负责人把 `SocialOfflineStore.AddFriend` 这类持久化入口挂上来）；为 null 时退回直接写
        /// 内存 `SocialData.Friends`（不落盘）。本文件不实现好友持久化。</summary>
        public static Func<string, string, bool> AllianceAddFriendHandler;
        /// <summary>离线仓库是否已从盘/种子载入过（自检读口）。</summary>
        public static bool AllianceLoaded { get { return _allianceLoaded; } }

        // ============================================================ 🔶 会话453：自有云联盟桥叠加态（只读投影；⛔ 不写 _ours_AllianceState）
        // 自有云在线（SocialCloudRuntime.Status.IsCloudOnline）时由 SocialCloudAllianceBridge 通过下面三个 internal 钩子维护一份**内存里的**
        // AllianceStateDto（由服务器 alliance.state / alliance.list 映射而来）。只读投影改读叠加态；本地离线存档 `_allianceStateDto`
        // 原样保留、绝不被云数据覆盖，也绝不把本地演示种子当云数据上传。云离线/降级/登出/换号 ⇒ 钩子清叠加态并重新投影离线存档。
        static AllianceStateDto _allianceCloudOverlay;
        static bool _allianceCloudOverlayActive;

        /// <summary>当前是否正在用自有云叠加态投影（false ⇒ 一切读路径逐字沿用离线 `_allianceStateDto`，默认态）。</summary>
        public static bool AllianceCloudOverlayActive { get { return _allianceCloudOverlayActive && _allianceCloudOverlay != null; } }

        /// <summary>只读投影的源：云叠加生效 ⇒ 叠加态；否则 ⇒ 离线权威态。</summary>
        static AllianceStateDto AllianceViewState { get { return AllianceCloudOverlayActive ? _allianceCloudOverlay : _allianceStateDto; } }

        /// <summary>🔶 会话453：用云叠加态投影到既有静态表（`AllianceName / Members / Invitations / OpenAlliances / MyRoleId…`）并广播。
        /// ⛔ 不写盘、不动 `_allianceStateDto`。由 <see cref="SocialCloudAllianceBridge"/> 调用。</summary>
        internal static void AllianceCloudApplyOverlay(AllianceStateDto overlay)
        {
            if (overlay == null) return;
            if (!_allianceLoaded) EnsureAllianceLoaded();      // 保证离线基线已载入（登出/降级可原样恢复）；不播种额外内容
            _allianceCloudOverlay = NormalizeAllianceState(overlay);
            _allianceCloudOverlayActive = true;
            ProjectAllianceStateToSocialData();
            RaiseAllianceChanged();
        }

        /// <summary>🔶 会话453：撤掉云叠加，按本地离线存档重新投影（不读盘、不写盘；离线存档在云会话期间从未被改动）。
        /// `forceRaise` = 即使此前没有叠加态也广播一次（用于清掉『等待确认』按钮禁用态）。</summary>
        internal static void AllianceCloudClearOverlay(bool forceRaise = false)
        {
            bool wasActive = _allianceCloudOverlayActive || _allianceCloudOverlay != null;
            _allianceCloudOverlay = null;
            _allianceCloudOverlayActive = false;
            if (!wasActive)
            {
                if (forceRaise) RaiseAllianceChanged();
                return;
            }
            if (_allianceLoaded)
            {
                ProjectAllianceStateToSocialData();
                if (_allianceStateDto != null && _allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
            }
            RaiseAllianceChanged();
        }

        /// <summary>🔶 会话453：只广播（在途写命令开始/失败结束时让既有 UI 重画禁用/恢复态；不改数据）。</summary>
        internal static void AllianceCloudNotifyUi() { RaiseAllianceChanged(); }

        /// <summary>🔶 会话453：给桥用的当前云叠加快照（深拷贝 + 归一化）；叠加未生效 ⇒ null。</summary>
        internal static AllianceStateDto AllianceCloudOverlaySnapshot()
        {
            if (!AllianceCloudOverlayActive) return null;
            return NormalizeAllianceState(AllianceCloneState(_allianceCloudOverlay));
        }

        static bool AllianceDiskUsable
        {
            get
            {
                // 🔴 会话447 订正：与 `SaveCenter.StoreOn` 同口径（= ② 注入了 OverrideRoot 临时根，或 ② 真在跑的一局 Player）。
                // 旧写法 `!isBatchMode || OverrideRoot` 在「Editor 非批处理 EditMode」下为真 ⇒ 会往玩家真档写；
                // 且 Seed 判断与 SaveCenter.Set 的 StoreOn 闸不一致。统一到 StoreOn：自检无根不读写真档、有临时根照常落盘。
                return SaveCenter.StoreOn;
            }
        }

        static long AllianceNowMs()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        // ============================================================ 小工具
        static AllianceMemberDto AllianceCloneMember(AllianceMemberDto m)
        {
            if (m == null) return null;
            return new AllianceMemberDto
            {
                Id = m.Id, Name = m.Name, Role = m.Role, RoleId = m.RoleId, Online = m.Online, Status = m.Status,
                IsPlayer = m.IsPlayer, AvatarArt = m.AvatarArt, Rating = m.Rating, Season = m.Season,
                DraftRating = m.DraftRating, RankedRating = m.RankedRating,
            };
        }

        static AllianceGroupDto AllianceCloneGroupRaw(AllianceGroupDto g)
        {
            if (g == null) return null;
            var c = new AllianceGroupDto
            {
                Id = g.Id, Name = g.Name, Desc = g.Desc, Region = g.Region, Privacy = g.Privacy, Rating = g.Rating,
                DraftRating = g.DraftRating, BadgeId = g.BadgeId, BadgeTier = g.BadgeTier, MemberMax = g.MemberMax,
                Season = g.Season, LastActivityMs = g.LastActivityMs,
                Members = new List<AllianceMemberDto>(),
            };
            if (g.Members != null)
                for (int i = 0; i < g.Members.Count; i++)
                    if (g.Members[i] != null) c.Members.Add(AllianceCloneMember(g.Members[i]));
            return c;
        }

        static AllianceStateDto AllianceCloneState(AllianceStateDto s)
        {
            var c = new AllianceStateDto { Schema = s != null ? s.Schema : 1 };
            if (s == null) return c;
            c.Current = AllianceCloneGroupRaw(s.Current);
            if (s.Catalog != null) for (int i = 0; i < s.Catalog.Count; i++) if (s.Catalog[i] != null) c.Catalog.Add(AllianceCloneGroupRaw(s.Catalog[i]));
            if (s.Invited != null) for (int i = 0; i < s.Invited.Count; i++) if (s.Invited[i] != null) c.Invited.Add(AllianceCloneGroupRaw(s.Invited[i]));
            if (s.SentInvites != null) for (int i = 0; i < s.SentInvites.Count; i++)
            {
                var inv = s.SentInvites[i]; if (inv == null) continue;
                c.SentInvites.Add(new AllianceSentInviteDto { TargetId = inv.TargetId, TargetName = inv.TargetName });
            }
            return c;
        }

        static string AlliancePrivacyName(int privacy) { return privacy == 1 ? "Private" : "Open"; }
        /// <summary>`GroupPrivacy` 枚举名（`Open` / `Private`）→ `SocialMenu/Alliances/Privacy/{名}` 词条键的末段。</summary>
        public static string AlliancePrivacyNameOf(int privacy) { return AlliancePrivacyName(privacy); }

        static string AllianceRoleNameOf(int roleId)
        {
            switch (roleId)
            {
                case 3: return "Leader";
                case 2: return "Admin";
                case 1: return "Moderator";
                default: return "Member";
            }
        }

        static string AllianceNewGroupId(AllianceStateDto st)
        {
            for (int t = 0; t < 32; t++)
            {
                string id = "wf-alliance-" + Guid.NewGuid().ToString("N").Substring(0, 10);
                if (FindAllianceById(st, id) == null) return id;
            }
            return "wf-alliance-" + AllianceNowMs();
        }

        static AllianceGroupDto NormalizeAllianceGroup(AllianceGroupDto g, AllianceStateDto owner = null)
        {
            if (g == null) return null;
            if (string.IsNullOrEmpty(g.Id)) g.Id = owner != null ? AllianceNewGroupId(owner) : ("wf-alliance-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            if (g.Name == null) g.Name = "";
            if (g.Desc == null) g.Desc = "";
            if (string.IsNullOrEmpty(g.Region)) g.Region = "Global";
            if (g.Privacy != 0 && g.Privacy != 1) g.Privacy = 0;
            if (g.MemberMax <= 0) g.MemberMax = MemberCap > 0 ? MemberCap : 20;
            if (g.BadgeTier <= 0) g.BadgeTier = 1;
            if (string.IsNullOrEmpty(g.BadgeId)) g.BadgeId = AllianceBadgeArt.DefaultBadgeId;
            if (g.Season < 0) g.Season = 0;
            if (g.LastActivityMs < 0) g.LastActivityMs = 0;
            if (g.Members == null) g.Members = new List<AllianceMemberDto>();
            for (int i = g.Members.Count - 1; i >= 0; i--) if (g.Members[i] == null) g.Members.RemoveAt(i);
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i];
                if (m.RoleId < 0) m.RoleId = 0;
                if (m.RoleId > 3) m.RoleId = 3;
                m.Role = AllianceRoleNameOf(m.RoleId);
                if (m.Name == null) m.Name = "";
                if (m.Id == null) m.Id = "";
                if (m.Status <= 0) m.Status = m.Online ? 3 : 1;
                if (m.DraftRating == null) m.DraftRating = "";
                if (m.RankedRating == null) m.RankedRating = "";
            }
            return g;
        }

        static AllianceStateDto NormalizeAllianceState(AllianceStateDto s)
        {
            if (s == null) return new AllianceStateDto();
            if (s.Schema <= 0) s.Schema = 1;
            if (s.Catalog == null) s.Catalog = new List<AllianceGroupDto>();
            if (s.Invited == null) s.Invited = new List<AllianceGroupDto>();
            if (s.SentInvites == null) s.SentInvites = new List<AllianceSentInviteDto>();
            for (int i = s.SentInvites.Count - 1; i >= 0; i--)
            {
                var inv = s.SentInvites[i];
                if (inv == null || (string.IsNullOrEmpty(inv.TargetId) && string.IsNullOrEmpty(inv.TargetName))) { s.SentInvites.RemoveAt(i); continue; }
                if (inv.TargetId == null) inv.TargetId = "";
                if (inv.TargetName == null) inv.TargetName = "";
            }
            // 🔴 会话447：`JsonUtility` 读档会把缺失的 Current 物化成一个空对象（Name=null）⇒ 这里以「HasCurrent 且 Name 非空」为准，
            // 否则把物化出来的空子树丢掉，回到真正的「未入盟」。自己构造/克隆后落盘的空对象同样按此归一。
            bool realCurrent = s.Current != null && !string.IsNullOrEmpty(s.Current.Name);
            if (!realCurrent) s.Current = null;
            s.HasCurrent = realCurrent;
            if (s.Current == null) s.SentInvites.Clear();      // 不在盟 ⇒ 不存在「本盟发出的邀请」
            for (int i = s.Catalog.Count - 1; i >= 0; i--) if (s.Catalog[i] == null) s.Catalog.RemoveAt(i);
            for (int i = s.Invited.Count - 1; i >= 0; i--) if (s.Invited[i] == null) s.Invited.RemoveAt(i);
            for (int i = 0; i < s.Catalog.Count; i++) NormalizeAllianceGroup(s.Catalog[i], s);
            for (int i = 0; i < s.Invited.Count; i++) NormalizeAllianceGroup(s.Invited[i], s);
            if (s.Current != null) NormalizeAllianceGroup(s.Current, s);
            return s;
        }

        // ============================================================ 载入（懒加载，幂等）
        /// <summary>首次触达时载入本地联盟状态：有档读档；无档则“沿用核心仓库已播种的静态表”或播 🔶 演示种子。</summary>
        public static void EnsureAllianceLoaded()
        {
            if (_allianceLoaded) return;
            _allianceLoaded = true;
            SocialOfflineStore.EnsureAllianceFriendHookInstalled();   // 会话447：成员选项 Add as a friend 的钩子与载入顺序无关（幂等）
            AllianceStateDto dto = null;
            if (AllianceDiskUsable)
            {
                try { dto = SaveCenter.Get<AllianceStateDto>(AllianceStateKey); }
                catch (Exception e) { Debug.LogWarning("[Alliance] 读取 `" + AllianceStateKey + "` 失败：" + e.Message); }
            }
            if (dto != null)
            {
                _allianceStateDto = NormalizeAllianceState(dto);
                ProjectAllianceStateToSocialData();
                if (_allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
                RaiseAllianceChanged();     // 会话447：读档完成即广播一次 ⇒ 主菜单 SOCIAL / 联盟键红点按盘上邀请数重算
                return;
            }
            // 无档（新档）：先看核心社交仓库是否已经往静态表里播过料（沿用，不覆盖）。
            _allianceStateDto = new AllianceStateDto();
            bool hasLegacySeed = _invitations.Count > 0 || _openAlliances.Count > 0 || !string.IsNullOrEmpty(AllianceName);
            if (hasLegacySeed) AdoptAllianceLegacyStatics(_allianceStateDto);
            // 🔶 演示种子只在「真玩」或「自检已注入 SaveCenter.OverrideRoot 临时根」时播；
            //    批处理 + 没注入根（旧自检直接 New 一扇窗）= 保持空表/未入盟，与改前一致，不扰动旧断言。
            //    🆕 会话451：同时尊重种子隔离开关 `WF_REPLICA_SOCIAL_SEEDS=0`（`SocialOfflineStore.SampleSeedsEnabled`）⇒ 不播、不写档。
            else if (AllianceDiskUsable && SocialOfflineStore.SampleSeedsEnabled) SeedAllianceDemoState(_allianceStateDto);
            NormalizeAllianceState(_allianceStateDto);
            ProjectAllianceStateToSocialData();
            if (_allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
            // 种子也落一次（批处理/未注入 OverrideRoot 时不会走到这里写盘）。
            if (AllianceDiskUsable && (hasLegacySeed || _allianceStateDto.Invited.Count + _allianceStateDto.Catalog.Count + (_allianceStateDto.Current != null ? 1 : 0) + _allianceStateDto.SentInvites.Count > 0))
            {
                bool ok = SaveCenter.Set(AllianceStateKey, _allianceStateDto); AllianceLastPersistOk = ok;
            }
            RaiseAllianceChanged();         // 会话447：新档种子 / 沿用旧静态表后同样广播一次（供红点及后续订阅者）
        }

        /// <summary>自检 / 换号：丢弃内存态并从盘重读（无档则重新播种）。</summary>
        public static void ReloadAllianceFromDiskForTest()
        {
            _allianceLoaded = false;
            _allianceStateDto = null;
            _members.Clear(); _invitations.Clear(); _openAlliances.Clear();
            AllianceName = null; MyRoleId = 0; AllianceTrophies = 0; CachedAt = default(DateTime); InvitationsCachedAt = default(DateTime);
            AllianceTrophyModel.RemoveDefaultDefsIfAutoInstalled();
            EnsureAllianceLoaded();     // 内部已 RaiseAllianceChanged 一次（会话447：原来这里再调一次 ⇒ 双广播）
        }

        /// <summary>测试复位：内存回到「未入盟 · 空目录 · 空邀请」，**不删盘**；之后不会自动重读/重播种子。
        /// 核心代理的 `SocialData.ResetForTest` 应调用本方法。</summary>
        public static void ResetAllianceOfflineForTest()
        {
            _allianceLoaded = true;
            _allianceStateDto = new AllianceStateDto();
            AllianceTrophyModel.RemoveDefaultDefsIfAutoInstalled();
            ProjectAllianceStateToSocialData();
        }

        /// <summary>自检：删除本地联盟存档（只删 `AllianceState` 这一个键）。</summary>
        public static bool AllianceDeleteSavedForTest()
        {
            if (!AllianceDiskUsable) return false;
            return SaveCenter.Delete(AllianceStateKey);
        }

        /// <summary>自检：把内存态序列化成 JSON（备份用；配套 <see cref="AllianceImportStateForTest"/>）。</summary>
        public static string AllianceExportStateForTest()
        {
            if (_allianceStateDto == null) return "";
            return JsonUtility.ToJson(_allianceStateDto);
        }

        /// <summary>自检：从 <see cref="AllianceExportStateForTest"/> 的串恢复内存态（不写盘），并刷新 UI。</summary>
        public static void AllianceImportStateForTest(string json)
        {
            _allianceLoaded = true;
            AllianceStateDto s = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { s = JsonUtility.FromJson<AllianceStateDto>(json); } catch (Exception) { s = null; }
            }
            _allianceStateDto = NormalizeAllianceState(s ?? new AllianceStateDto());
            AllianceTrophyModel.RemoveDefaultDefsIfAutoInstalled();
            ProjectAllianceStateToSocialData();
            if (_allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
            RaiseAllianceChanged();
        }

        /// <summary>自检：直接装一份状态（深拷贝；<paramref name="persist"/> = 同时写到当前 SaveCenter 根）。
        /// 用于构造指定角色 / 评分 / 徽章的成员断言。</summary>
        public static void AllianceInstallStateForTest(AllianceStateDto state, bool persist = false)
        {
            _allianceLoaded = true;
            _allianceStateDto = NormalizeAllianceState(AllianceCloneState(state));
            AllianceTrophyModel.RemoveDefaultDefsIfAutoInstalled();
            ProjectAllianceStateToSocialData();
            if (_allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
            if (persist)
            {
                bool ok = PersistAllianceStateOnly();
                if (ok) ReadBackAllianceStateIntoMemory();
            }
            RaiseAllianceChanged();
        }

        /// <summary>自检：取当前内存态的快照（深拷贝）。</summary>
        public static AllianceStateDto AllianceSnapshotForTest()
        {
            EnsureAllianceLoaded();
            return NormalizeAllianceState(AllianceCloneState(_allianceStateDto));
        }

        // ============================================================ 旧静态表 → DTO（核心仓库已播种 / 旧夹具）
        static List<AllianceMemberDto> AllianceSyntheticMembers(int count, int leaderRoleId, string namePrefix, long seed)
        {
            var list = new List<AllianceMemberDto>();
            int n = Mathf.Max(0, count);
            for (int i = 0; i < n; i++)
            {
                int role = i == 0 ? leaderRoleId : (i == 1 && n >= 6 ? 1 : 0);
                var m = new AllianceMemberDto
                {
                    Id = "seed-" + seed + "-" + i, Name = namePrefix + " " + (i + 1), RoleId = role, Role = AllianceRoleNameOf(role),
                    Online = (i % 3) != 1, Status = (i % 3) == 1 ? 1 : ((i % 3) == 2 ? 2 : 3), IsPlayer = false,
                    AvatarArt = null, Rating = 0, Season = CurrentSeason, DraftRating = "", RankedRating = "",
                };
                list.Add(m);
            }
            return list;
        }

        static AllianceGroupDto AllianceGroupFromListing(AllianceListing l, long nowMs, int index)
        {
            int rating = 0; if (l.Rating != null) int.TryParse(l.Rating.Trim(), out rating);
            int count = l.Members > 0 ? l.Members : 1;
            int max = l.MemberMax > 0 ? l.MemberMax : (MemberCap > 0 ? MemberCap : 20);
            var g = new AllianceGroupDto
            {
                Id = string.IsNullOrEmpty(l.Id) ? "legacy-open-" + index + "-" + (l.Name ?? "") : l.Id,
                Name = l.Name ?? "", Desc = l.Description ?? "", Region = string.IsNullOrEmpty(l.Region) ? "Global" : l.Region,
                Privacy = l.Privacy, Rating = rating, DraftRating = l.DraftRating, BadgeId = l.BadgeId, BadgeTier = l.BadgeTier > 0 ? l.BadgeTier : 1,
                MemberMax = max, Season = CurrentSeason, LastActivityMs = l.LastActivityMs,
                Members = AllianceSyntheticMembers(count, 3, (l.Name ?? "Alliance") + " Member", (long)index + 1),
            };
            if (g.Members.Count > max) g.Members.RemoveRange(max, g.Members.Count - max);
            if (g.Members.Count == 0) g.Members.Add(new AllianceMemberDto { Id = "legacy-leader-" + index, Name = (l.Name ?? "Alliance") + " Leader", RoleId = 3, Role = "Leader", Status = 3 });
            return g;
        }

        static AllianceGroupDto AllianceGroupFromInvitationVm(Invitation inv, long nowMs, int index)
        {
            int rating = 0; if (inv.Rating != null) int.TryParse(inv.Rating.Trim(), out rating);
            int count = inv.Members > 0 ? inv.Members : 1;
            int max = inv.MemberMax > 0 ? inv.MemberMax : (MemberCap > 0 ? MemberCap : 20);
            return new AllianceGroupDto
            {
                Id = "legacy-inv-" + index + "-" + (inv.Name ?? ""), Name = inv.Name ?? "", Desc = "", Region = string.IsNullOrEmpty(inv.Region) ? "Global" : inv.Region,
                Privacy = 0, Rating = rating, DraftRating = 0, BadgeId = inv.BadgeId, BadgeTier = inv.BadgeTier > 0 ? inv.BadgeTier : 1,
                MemberMax = max, Season = CurrentSeason, LastActivityMs = nowMs - 3600000L,
                Members = AllianceSyntheticMembers(count, 3, (inv.Name ?? "Alliance") + " Member", 1000L + index),
            };
        }

        static void AdoptAllianceLegacyStatics(AllianceStateDto st)
        {
            long now = AllianceNowMs();
            if (!string.IsNullOrEmpty(AllianceName))
            {
                var cur = new AllianceGroupDto
                {
                    Id = "legacy-current", Name = AllianceName, Desc = "", Region = "Global", Privacy = 0, Rating = 0, DraftRating = 0,
                    BadgeId = AllianceBadgeArt.DefaultBadgeId, BadgeTier = 1, MemberMax = MemberCap > 0 ? MemberCap : 20, Season = CurrentSeason,
                    LastActivityMs = now,
                };
                for (int i = 0; i < _members.Count; i++)
                {
                    var m = _members[i]; if (m == null) continue;
                    cur.Members.Add(new AllianceMemberDto
                    {
                        Id = m.Id ?? (m.IsPlayer ? AllianceSelfPlayerId : "legacy-member-" + i), Name = m.Name ?? "", RoleId = m.RoleId, Role = AllianceRoleNameOf(m.RoleId),
                        Online = m.Online, Status = m.Status > 0 ? m.Status : (m.Online ? 3 : 1), IsPlayer = m.IsPlayer, AvatarArt = m.AvatarArt, Rating = m.Rating,
                        Season = m.Season, DraftRating = m.DraftRating ?? "", RankedRating = m.RankedRating ?? "",
                    });
                }
                NormalizeAllianceGroup(cur, st);
                st.Current = cur;
            }
            for (int i = 0; i < _openAlliances.Count; i++)
            {
                var l = _openAlliances[i]; if (l == null) continue;
                st.Catalog.Add(AllianceGroupFromListing(l, now, i));
            }
            for (int i = 0; i < _invitations.Count; i++)
            {
                var inv = _invitations[i]; if (inv == null) continue;
                st.Invited.Add(AllianceGroupFromInvitationVm(inv, now, i));
            }
        }

        // ============================================================ 🔶 首次离线演示种子（全部合成，不是真实玩家/真实联盟）
        /// <summary>🔶 自己设计（非原版）：新档没有任何服务器下发的联盟/邀请时的最小演示目录：
        /// 1 条邀请（Iron Tide）+ 3 条开放列表行（Open 未满 / Open 满员 / Private 只读）—— 让未入盟页每一态都点得到。
        /// 名字/简介/评分/成员全是本仓合成的样例，不代表线上任何真实联盟。</summary>
        static void SeedAllianceDemoState(AllianceStateDto st)
        {
            long now = AllianceNowMs();
            int season = CurrentSeason;
            // ---- 邀请：Iron Tide（Private，5 名既有成员，评分 820，徽章 SOR_Forge_Badge · TIER2）
            {
                var g = new AllianceGroupDto
                {
                    Id = "wf-seed-iron-tide", Name = "Iron Tide", Desc = "A steadfast company that answers every call to war. Offline sample alliance.",
                    Region = "English", Privacy = 1, Rating = 820, DraftRating = 45, BadgeId = "SOR_Forge_Badge", BadgeTier = 2, MemberMax = 20,
                    Season = season, LastActivityMs = now - 2L * 3600000L,
                };
                g.Members.Add(SeedMember("wf-seed-iron-1", "Canoness Verity", 3, 820, 45, 3, season));
                g.Members.Add(SeedMember("wf-seed-iron-2", "Sister Aurelia", 2, 640, 30, 3, season));
                g.Members.Add(SeedMember("wf-seed-iron-3", "Sister Miren", 1, 410, 12, 2, season));
                g.Members.Add(SeedMember("wf-seed-iron-4", "Sister Halcyon", 0, 260, 9, 1, season));
                g.Members.Add(SeedMember("wf-seed-iron-5", "Sister Theodora", 0, 180, 4, 3, season));
                st.Invited.Add(g);
            }
            // ---- 目录 ①：Dawn Sentinels（Open · 7/20 · 评分 1040 · 昨天活跃）
            {
                var g = new AllianceGroupDto
                {
                    Id = "wf-seed-dawn-sentinels", Name = "Dawn Sentinels", Desc = "First light, first line. A disciplined brotherhood of Ultramarines. Offline sample alliance.",
                    Region = "English", Privacy = 0, Rating = 1040, DraftRating = 120, BadgeId = "UM_Forge_Badge", BadgeTier = 2, MemberMax = 20,
                    Season = season, LastActivityMs = now - 26L * 3600000L,
                };
                g.Members.Add(SeedMember("wf-seed-dawn-1", "Captain Aurelian", 3, 1040, 120, 3, season));
                g.Members.Add(SeedMember("wf-seed-dawn-2", "Sergeant Cassius", 2, 760, 80, 3, season));
                g.Members.Add(SeedMember("wf-seed-dawn-3", "Brother Lucan", 1, 520, 60, 2, season));
                for (int i = 4; i <= 7; i++) g.Members.Add(SeedMember("wf-seed-dawn-" + i, "Brother " + (i == 4 ? "Tullio" : i == 5 ? "Varro" : i == 6 ? "Nero" : "Quintus"), 0, 380 - (i - 4) * 30, 40 - (i - 4) * 5, i % 2 == 0 ? 3 : 1, season));
                st.Catalog.Add(g);
            }
            // ---- 目录 ②：Crimson Legion（Open · 20/20 满员 · 评分 1500 · 三天前活跃）
            {
                var g = new AllianceGroupDto
                {
                    Id = "wf-seed-crimson-legion", Name = "Crimson Legion", Desc = "The long war never ends. Offline sample alliance.",
                    Region = "German", Privacy = 0, Rating = 1500, DraftRating = 0, BadgeId = "BL_Forge_Badge", BadgeTier = 3, MemberMax = 20,
                    Season = season, LastActivityMs = now - 3L * 86400000L,
                };
                g.Members.Add(SeedMember("wf-seed-crimson-1", "Warsmith Dravok", 3, 1500, 0, 3, season));
                for (int i = 2; i <= 20; i++) g.Members.Add(SeedMember("wf-seed-crimson-" + i, "Legionary " + i, i == 2 ? 2 : (i <= 4 ? 1 : 0), 900 - i * 20, 0, i % 3 == 0 ? 1 : 3, season));
                st.Catalog.Add(g);
            }
            // ---- 目录 ③：Silent Watchers（Private · 4/20 · 评分 300 · 五天前活跃 · 只读行）
            {
                var g = new AllianceGroupDto
                {
                    Id = "wf-seed-silent-watchers", Name = "Silent Watchers", Desc = "We observe. We endure. Offline sample alliance.",
                    Region = "Japanese", Privacy = 1, Rating = 300, DraftRating = 30, BadgeId = "TAU_Forge_Badge", BadgeTier = 1, MemberMax = 20,
                    Season = season, LastActivityMs = now - 5L * 86400000L,
                };
                g.Members.Add(SeedMember("wf-seed-silent-1", "Shas'o Kael", 3, 300, 30, 2, season));
                g.Members.Add(SeedMember("wf-seed-silent-2", "Shas'el Mira", 1, 210, 18, 3, season));
                g.Members.Add(SeedMember("wf-seed-silent-3", "Shas'ui Taro", 0, 150, 10, 1, season));
                g.Members.Add(SeedMember("wf-seed-silent-4", "Shas'ui Ren", 0, 90, 5, 3, season));
                st.Catalog.Add(g);
            }
        }

        static AllianceMemberDto SeedMember(string id, string name, int roleId, int rating, int draft, int status, int season)
        {
            return new AllianceMemberDto
            {
                Id = id, Name = name, RoleId = roleId, Role = AllianceRoleNameOf(roleId), Online = status != 1, Status = status,
                IsPlayer = false, AvatarArt = null, Rating = rating, Season = season, DraftRating = draft.ToString(), RankedRating = rating.ToString(),
            };
        }

        // ============================================================ 投影（DTO → 既有静态表：UI 直接读它们）
        static void ProjectAllianceStateToSocialData()
        {
            var st = AllianceViewState;      // 🔶 会话453：云叠加生效 ⇒ 投影服务器快照；否则 = 离线 `_allianceStateDto`（逐字不变）
            var cur = st != null ? st.Current : null;
            AllianceName = cur != null ? cur.Name : null;
            MyRoleId = 0;
            _members.Clear();
            if (cur != null)
            {
                CachedAt = DateTime.UtcNow;
                if (cur.Season > 0) CurrentSeason = cur.Season;
                for (int i = 0; i < cur.Members.Count; i++)
                {
                    var m = cur.Members[i]; if (m == null) continue;
                    _members.Add(ToMemberVm(m, i + 1, cur.Season));
                    if (m.IsPlayer) MyRoleId = m.RoleId;
                }
            }
            else CachedAt = default(DateTime);
            _invitations.Clear();
            if (st != null && st.Invited != null)
                for (int i = 0; i < st.Invited.Count; i++)
                {
                    var g = st.Invited[i]; if (g == null) continue;
                    _invitations.Add(new Invitation
                    {
                        Name = g.Name, Region = g.Region, Members = g.Members != null ? g.Members.Count : 0,
                        MemberMax = g.MemberMax > 0 ? g.MemberMax : (MemberCap > 0 ? MemberCap : 20), Rating = g.Rating.ToString(),
                        BadgeId = g.BadgeId, BadgeTier = g.BadgeTier > 0 ? g.BadgeTier : 1,
                    });
                }
            InvitationsCachedAt = DateTime.UtcNow;
            _openAlliances.Clear();
            if (st != null && st.Catalog != null)
                for (int i = 0; i < st.Catalog.Count; i++)
                {
                    var g = st.Catalog[i]; if (g == null) continue;
                    _openAlliances.Add(new AllianceListing
                    {
                        Id = g.Id, Name = g.Name, Region = g.Region, Rating = g.Rating.ToString(),
                        Members = g.Members != null ? g.Members.Count : 0, MemberMax = g.MemberMax > 0 ? g.MemberMax : (MemberCap > 0 ? MemberCap : 20),
                        Privacy = g.Privacy, BadgeId = g.BadgeId, BadgeTier = g.BadgeTier > 0 ? g.BadgeTier : 1,
                        Description = g.Desc, DraftRating = g.DraftRating, LastActivityMs = g.LastActivityMs,
                    });
                }
            RefreshAllianceTrophyCount();
        }

        static Member ToMemberVm(AllianceMemberDto m, int index, int season)
        {
            var vm = new Member
            {
                Index = index, Id = m.Id, Name = m.Name, Role = AllianceRoleNameOf(m.RoleId), RoleId = m.RoleId,
                Online = m.Online, Status = m.Status > 0 ? m.Status : (m.Online ? 3 : 1), AvatarArt = m.AvatarArt,
                DraftRating = m.DraftRating ?? "", RankedRating = m.RankedRating ?? "", IsPlayer = m.IsPlayer, Rating = m.Rating,
                Season = m.Season != 0 ? m.Season : season,
            };
            return vm;
        }

        static void RefreshAllianceTrophyCount()
        {
            var vs = AllianceViewState;
            var cur = vs != null ? vs.Current : null;
            if (cur == null) { AllianceTrophies = 0; return; }
            if (!AllianceTrophyModel.HasDefs) { AllianceTrophies = 0; return; }
            int n = 0;
            var defs = AllianceTrophyModel.Defs;
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i]; if (d == null) continue;
                var s = AllianceTrophyModel.StateOf(d);
                if (AllianceTrophyModel.IsVisible(d, s) && AllianceTrophyModel.CurrentTier(d, s) > 0) n++;
            }
            AllianceTrophies = n;
        }

        /// <summary>装自动奖杯定义集：原版 SO `Default_Trophy` + 13 条离线占位 `Trophy_1..13`（🔶 照假服务器 `AlliancesConfig.trophies`
        /// 的自设计占位投影，非官方真值；见 `AllianceTrophyModel` 文件头）。仅当定义表为空时装；已有（自检注入）不覆盖。</summary>
        public static void EnsureAllianceTrophyDefaults()
        {
            AllianceTrophyModel.EnsureDefaultDefs();
            RefreshAllianceTrophyCount();
        }

        // ============================================================ 持久化（写 → 回读 → 归一化 → 投影）
        static bool PersistAllianceStateOnly()
        {
            if (_allianceStateDto == null) return false;
            if (!AllianceDiskUsable)
            {
                AllianceLastPersistOk = false;
                return false;
            }
            bool ok;
            try { ok = SaveCenter.Set(AllianceStateKey, _allianceStateDto); }
            catch (Exception e) { Debug.LogWarning("[Alliance] 写 `" + AllianceStateKey + "` 抛异常：" + e.Message); ok = false; }
            AllianceLastPersistOk = ok;
            if (!ok)
                Debug.LogWarning("[Alliance] 🔶 本地联盟状态**落盘失败**（`SaveCenter.Set(\"" + AllianceStateKey + "\")` 返回 false）"
                               + " —— 内存态照常生效，但重启后不保留（见 SaveCenter 自己的日志）。");
            return ok;
        }

        static void ReadBackAllianceStateIntoMemory()
        {
            // 「写盘 → 回读」：盘上那份才是权威（也顺带验证序列化 round-trip 没丢字段）。
            if (!AllianceDiskUsable) return;
            AllianceStateDto back = null;
            try { back = SaveCenter.Get<AllianceStateDto>(AllianceStateKey); } catch (Exception) { back = null; }
            if (back != null) _allianceStateDto = NormalizeAllianceState(back);
        }

        static void CommitAllianceState(AllianceStateDto next, bool raise)
        {
            _allianceLoaded = true;
            _allianceStateDto = NormalizeAllianceState(next);
            bool ok = PersistAllianceStateOnly();
            if (ok) ReadBackAllianceStateIntoMemory();
            AllianceTrophyModel.RemoveDefaultDefsIfAutoInstalled();
            ProjectAllianceStateToSocialData();
            if (_allianceStateDto.Current != null) EnsureAllianceTrophyDefaults();
            if (raise) RaiseAllianceChanged();
        }

        static void RaiseAllianceChanged()
        {
            try { UiBadgeNotificationManager.Refresh(typeof(AlliancesNotificationBadge)); }
            catch (Exception e) { Debug.LogWarning("[Alliance] 徽章刷新失败：" + e.Message); }
            var h = AllianceChanged;
            if (h == null) return;
            var list = h.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try { ((Action)list[i])(); }
                catch (Exception e) { Debug.LogError("[Alliance] AllianceChanged 订阅者抛异常：" + e); }
            }
        }

        // ============================================================ 系统事件（联盟频道）
        /// <summary>把联盟系统事件（Join / Leave / KickPlayer / Promoted / Demoted）写进联盟频道。
        /// 优先走核心社交仓库的统一写口 `SocialOfflineStore.TryPost("Alliance", msg)`（落盘到聊天历史 + 刷新聊天窗/主预览）；
        /// 若该频道此刻不可写（例如退盟后 `IsChannelWritable("Alliance") == false`）或核心仓库尚未接入，则退回直接追加
        /// `SocialData.ChatMessages`（至少让本次会话的联盟预览可见）。⛔ 不新建聊天仓库、不改 `Chat*.cs`。</summary>
        static void AppendAllianceEvent(int type, string actorName, string targetName, string locData)
        {
            var msg = new ChatMessage
            {
                Type = type, Channel = AllianceChatChannel, Sender = actorName ?? "", TargetPlayer = targetName ?? "",
                LocData = locData ?? "", TimestampMs = AllianceNowMs(), Time = "", Mine = false,
            };
            bool posted = false;
            try
            {
                var res = SocialOfflineStore.TryPost(AllianceChatChannel, msg);
                posted = res != null && res.Posted;
            }
            catch (Exception e) { Debug.LogWarning("[Alliance] 联盟系统事件经核心聊天仓库写入失败（退回直接追加）：" + e.Message); }
            if (!posted) _chat.Add(msg);
        }

        /// <summary>联盟频道里属于当前本地联盟的系统/聊天消息（自检读口：最后一条的下标等）。</summary>
        public static int AllianceChannelMessageCount()
        {
            int n = 0;
            for (int i = 0; i < _chat.Count; i++) if (_chat[i] != null && _chat[i].Channel == AllianceChatChannel) n++;
            return n;
        }

        // ============================================================ 查询（给 UI / 测试用）
        /// <summary>= 当前玩家是否已入盟（原版 `CurrentGroupCached != null`）。认当前 Group 缓存，不按盟名猜目录。</summary>
        public static bool AllianceIsMember
        {
            get
            {
                if (!_allianceLoaded) EnsureAllianceLoaded();
                var vs = AllianceViewState;      // 🔶 会话453：云在线时看服务器叠加态的当前联盟
                return (vs != null && vs.Current != null) || !string.IsNullOrEmpty(AllianceName);
            }
        }

        /// <summary>规范化后的当前联盟视图（DTO 拷贝）。已入盟但只有旧静态夹具（无 canonical 当前组）时按静态表合成一份只读快照。
        /// 未入盟 ⇒ null。</summary>
        public static AllianceGroupDto AllianceCurrentGroupSnapshot()
        {
            if (!_allianceLoaded) EnsureAllianceLoaded();
            var vs = AllianceViewState;      // 🔶 会话453：云叠加生效读服务器快照；离线时即 `_allianceStateDto`
            if (vs != null && vs.Current != null)
                return NormalizeAllianceGroup(AllianceCloneGroupRaw(vs.Current));
            if (string.IsNullOrEmpty(AllianceName)) return null;
            var st = new AllianceStateDto();
            AdoptAllianceLegacyStatics(st);
            return st.Current;
        }

        /// <summary>🆕 会话451：本地权威联盟「世界」的只读快照（当前联盟 + 目录 + 收到的邀请；按 id/名字去重，全部是深拷贝）。
        /// 供战斗内联盟面板给人机对手挑一个**与本地联盟页同源**的模拟联盟身份（见 `AllianceBattlePanelData`）。
        /// ⚠️ 只读、不写盘、不改投影；未载入时会先 `EnsureAllianceLoaded()`（生产里主菜单 Build 已载入；无临时根的批处理保持空表）。</summary>
        public static List<AllianceGroupDto> AllianceAllGroupsSnapshot()
        {
            EnsureAllianceLoaded();
            var result = new List<AllianceGroupDto>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var st = AllianceViewState;      // 🔶 会话453：云叠加生效时只用服务器快照（不混入离线种子）
            if (st != null)
            {
                AddAllianceSnapshotOne(result, seen, st.Current);
                if (st.Catalog != null) for (int i = 0; i < st.Catalog.Count; i++) AddAllianceSnapshotOne(result, seen, st.Catalog[i]);
                if (st.Invited != null) for (int i = 0; i < st.Invited.Count; i++) AddAllianceSnapshotOne(result, seen, st.Invited[i]);
            }
            return result;
        }

        static void AddAllianceSnapshotOne(List<AllianceGroupDto> result, HashSet<string> seen, AllianceGroupDto g)
        {
            if (g == null || string.IsNullOrEmpty(g.Name)) return;
            string key = !string.IsNullOrEmpty(g.Id) ? g.Id : g.Name.Trim();
            if (!seen.Add(key)) return;
            if (!string.IsNullOrEmpty(g.Id) && seen.Contains("name:" + g.Name.Trim())) return;   // 同名的另一 id 不重复列
            seen.Add("name:" + g.Name.Trim());
            result.Add(NormalizeAllianceGroup(AllianceCloneGroupRaw(g)));
        }

        /// <summary>按 id 或名字（先精确、再忽略大小写）找组：当前 → 目录 → 邀请；找不到去旧静态 `OpenAlliances` 找（详情用）。</summary>
        public static AllianceGroupDto AllianceFindGroupSnapshot(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureAllianceLoaded();
            var vs = AllianceViewState;      // 🔶 会话453：云叠加生效时查服务器快照
            var cur = vs != null ? vs.Current : null;
            var g = FindAllianceInGroupOrList(cur, key) ?? FindAllianceInList(vs != null ? vs.Catalog : null, key)
                    ?? FindAllianceInList(vs != null ? vs.Invited : null, key);
            if (g != null) return NormalizeAllianceGroup(AllianceCloneGroupRaw(g));
            if (AllianceCloudOverlayActive) return null;      // 🔶 会话453：云模式不从投影列表反造合成成员（离线支逐字不变）
            // 旧夹具（直接塞进 SocialData.OpenAlliances / Invitations，尚未进 canonical）
            for (int i = 0; i < _openAlliances.Count; i++)
            {
                var l = _openAlliances[i]; if (l == null) continue;
                if (SameAllianceKey(l.Id, l.Name, key)) return NormalizeAllianceGroup(AllianceGroupFromListing(l, AllianceNowMs(), i));
            }
            for (int i = 0; i < _invitations.Count; i++)
            {
                var inv = _invitations[i]; if (inv == null) continue;
                if (SameAllianceKey(null, inv.Name, key)) return NormalizeAllianceGroup(AllianceGroupFromInvitationVm(inv, AllianceNowMs(), i));
            }
            return null;
        }

        static bool SameAllianceKey(string id, string name, string key)
        {
            if (key == null) return false;
            if (!string.IsNullOrEmpty(id) && string.Equals(id, key, StringComparison.Ordinal)) return true;
            if (!string.IsNullOrEmpty(name))
            {
                if (string.Equals(name, key, StringComparison.Ordinal)) return true;
                if (string.Equals(name, key, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        static AllianceGroupDto FindAllianceInGroupOrList(AllianceGroupDto g, string key)
        {
            if (g == null) return null;
            return SameAllianceKey(g.Id, g.Name, key) ? g : null;
        }

        static AllianceGroupDto FindAllianceInList(List<AllianceGroupDto> list, string key)
        {
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i];
                if (g != null && SameAllianceKey(g.Id, g.Name, key)) return g;
            }
            return null;
        }

        static AllianceGroupDto FindAllianceById(AllianceStateDto st, string id)
        {
            if (st == null || string.IsNullOrEmpty(id)) return null;
            if (st.Current != null && st.Current.Id == id) return st.Current;
            var c = FindAllianceInList(st.Catalog, id);
            if (c != null && c.Id == id) return c;
            return null;
        }

        static AllianceMemberDto FindAllianceMember(AllianceGroupDto g, string key)
        {
            if (g == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i]; if (m == null) continue;
                if (!string.IsNullOrEmpty(m.Id) && string.Equals(m.Id, key, StringComparison.Ordinal)) return m;
            }
            for (int i = 0; i < g.Members.Count; i++)
            {
                var m = g.Members[i]; if (m == null) continue;
                if (string.Equals(m.Name, key, StringComparison.Ordinal)) return m;
            }
            return null;
        }

        static AllianceMemberDto FindAllianceSelf(AllianceGroupDto g)
        {
            if (g == null) return null;
            for (int i = 0; i < g.Members.Count; i++)
                if (g.Members[i] != null && g.Members[i].IsPlayer) return g.Members[i];
            return null;
        }

        static string AllianceSelfDisplayName()
        {
            string n = null;
            try { n = ProfileData.PlayerName; } catch (Exception) { n = null; }
            if (string.IsNullOrEmpty(n)) n = "Warpforge Player";
            return n;
        }

        static string AllianceSelfAvatar()
        {
            try { return ProfileData.AvatarArt; } catch (Exception) { return null; }
        }

        static AllianceMemberDto BuildAllianceSelfMember(int roleId, int rating, int draftRating, int season)
        {
            return new AllianceMemberDto
            {
                Id = AllianceSelfPlayerId, Name = AllianceSelfDisplayName(), RoleId = roleId, Role = AllianceRoleNameOf(roleId),
                Online = true, Status = 3, IsPlayer = true, AvatarArt = AllianceSelfAvatar(), Rating = Mathf.Max(0, rating),
                Season = season, DraftRating = Mathf.Max(0, draftRating).ToString(), RankedRating = Mathf.Max(0, rating).ToString(),
            };
        }

        static bool AllianceNameExists(AllianceStateDto st, string name)
        {
            if (st == null || string.IsNullOrEmpty(name)) return false;
            if (st.Current != null && string.Equals((st.Current.Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase)) return true;
            return AllianceListHasName(st.Catalog, name) || AllianceListHasName(st.Invited, name);
        }

        static bool AllianceListHasName(List<AllianceGroupDto> list, string name)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && string.Equals((list[i].Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static void AllianceUpsertCatalog(AllianceStateDto st, AllianceGroupDto g)
        {
            for (int i = st.Catalog.Count - 1; i >= 0; i--)
                if (st.Catalog[i] != null && (st.Catalog[i].Id == g.Id || string.Equals(st.Catalog[i].Name, g.Name, StringComparison.OrdinalIgnoreCase)))
                    st.Catalog.RemoveAt(i);
            st.Catalog.Insert(0, g);
        }

        static void FinishAllianceMutation(AllianceStateDto st, int eventType, string actor, string target, string locData)
        {
            CommitAllianceState(st, raise: false);
            if (eventType >= 0) AppendAllianceEvent(eventType, actor, target, locData);
            RaiseAllianceChanged();
        }

        // ============================================================ 写命令：邀请 / 加入 / 创建 / 退出
        /// <summary>= 原版 `AllianceInvitationEntry.HandleJoin → AlliancesManager.AcceptInvitation`（CloudHandle 1076）。
        /// 🔶 本地：移出邀请 → 目标存在且未满 → 成为当前联盟（自己角色 = Member(0)）→ 落盘 → 联盟频道 Join 事件。</summary>
        public static AllianceOpResult AllianceAcceptInvitation(string nameOrId)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudAcceptInvitation(nameOrId);   // 🔶 会话453：自有云在线 ⇒ 只走服务器（⛔ 不先造本地成功）
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            if (st.Current != null) return AllianceOpResult.Fail("你已在一个联盟中。");
            var inv = FindAllianceInList(st.Invited, nameOrId);
            if (inv == null)
            {
                // 旧夹具：直接塞进 `SocialData.Invitations` 的邀请（未进 canonical）也能被本地权威接住。
                for (int i = 0; i < _invitations.Count; i++)
                {
                    var vm = _invitations[i]; if (vm == null || !SameAllianceKey(null, vm.Name, nameOrId)) continue;
                    inv = AllianceGroupFromInvitationVm(vm, AllianceNowMs(), i);
                    st.Invited.Add(inv);
                    break;
                }
            }
            if (inv == null) return AllianceOpResult.Fail("该联盟邀请不存在或已被撤回。");
            NormalizeAllianceGroup(inv, st);
            if (inv.Members.Count >= inv.MemberMax) return AllianceOpResult.Fail("该联盟已满员，暂时无法加入。");
            st.Invited.Remove(inv);
            var g = AllianceCloneGroupRaw(inv);
            long now = AllianceNowMs();
            var self = BuildAllianceSelfMember(0, 0, 0, g.Season);
            g.Members.Add(self);
            g.LastActivityMs = now;
            st.Current = NormalizeAllianceGroup(g, st);
            FinishAllianceMutation(st, ChatMessage.TypeJoin, self.Name, "", "");
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `AllianceInvitationEntry.HandleDismiss → RejectInvitation`（1077）：只移出该邀请，不动当前联盟。</summary>
        public static AllianceOpResult AllianceRejectInvitation(string nameOrId)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudRejectInvitation(nameOrId);   // 🔶 会话453：自有云在线 ⇒ alliance.rejectInvite
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var inv = FindAllianceInList(st.Invited, nameOrId);
            if (inv == null)
            {
                // 旧夹具兜底：只存在于静态 `SocialData.Invitations` 的邀请 ⇒ 直接移出静态表并广播（canonical 无此条）。
                for (int i = _invitations.Count - 1; i >= 0; i--)
                {
                    var vm = _invitations[i];
                    if (vm == null || !SameAllianceKey(null, vm.Name, nameOrId)) continue;
                    _invitations.RemoveAt(i);
                    RaiseAllianceChanged();
                    return AllianceOpResult.Success;
                }
                return AllianceOpResult.Fail("该联盟邀请不存在或已被撤回。");
            }
            st.Invited.Remove(inv);
            CommitAllianceState(st, raise: false);
            RaiseAllianceChanged();
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `AllianceListEntry.TryJoin → AlliancesManager.JoinGroup`（1069）：只允许 Open 且未满。
        /// 🔶 本地：成功后成为当前联盟，自己角色 = Member(0)，联盟频道 Join 事件；任何校验失败都不做部分修改。</summary>
        public static AllianceOpResult AllianceJoinOpen(string nameOrId)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudJoinOpen(nameOrId);   // 🔶 会话453：自有云在线 ⇒ alliance.join
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            if (st.Current != null) return AllianceOpResult.Fail("你已在一个联盟中。");
            long now = AllianceNowMs();
            var g = FindAllianceInList(st.Catalog, nameOrId);
            if (g == null)
            {
                // 旧夹具：直接塞在 `SocialData.OpenAlliances` 里的行（未进 canonical 目录）也能被本地权威接住。
                for (int i = 0; i < _openAlliances.Count; i++)
                {
                    var l = _openAlliances[i]; if (l == null || !SameAllianceKey(l.Id, l.Name, nameOrId)) continue;
                    g = AllianceGroupFromListing(l, now, i);
                    break;
                }
                if (g != null) st.Catalog.Add(g);
            }
            if (g == null) return AllianceOpResult.Fail("该联盟不存在或已解散。");
            NormalizeAllianceGroup(g, st);
            if (g.Privacy != 0) return AllianceOpResult.Fail("该联盟不开放加入。");
            if (g.Members.Count >= g.MemberMax) return AllianceOpResult.Fail("该联盟已满员，暂时无法加入。");
            st.Catalog.Remove(g);
            var self = BuildAllianceSelfMember(0, 0, 0, g.Season);
            g.Members.Add(self);
            g.LastActivityMs = now;
            st.Current = g;
            FinishAllianceMutation(st, ChatMessage.TypeJoin, self.Name, "", "");
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `CreateAllianceMenu.TryCreateAlliance → AlliancesManager.CreateGroup`（1068）。
        /// 🔶 本地：校验（见文件头）→ 新 Group（创建者 Leader(3)）→ 成为当前联盟 → 落盘 → 联盟频道 Join 事件。
        /// <para>🆕 会话451 · 建盟费用机制照原版：原版 `AlliancesManager.CreateGroup` 的成功回调
        /// （`d:/2/tools/decomp_full/AlliancesManager.__c__DisplayClass41_0___CreateGroup_b__0.c`）按
        /// `AlliancesConfig.createAlliancePrice` 调 `InventoryManager.Add(price.currency.Reference, -price.amount)`。
        /// 该配置是服务端下发、官方运行值查不到；**离线默认值照假服务器自设计的占位** `{currency:"C1"(free,type=40), amount:0}`
        /// （`E:/warpforge/05_工具/server/tools/add_all_configs.py:743-812`，🔶 非官方原价）⇒ 见 <see cref="AllianceCreationPrice"/>：
        /// 显示运行期走 `MainMenu/Free`（不是 prefab 样例 1000），建盟成功扣 `-0`（真实钱包不动）。
        /// 本地提交前按同一价格复核余额并在成功后落账（非零测试价时真扣 `Wallet`；不足 ⇒ 失败且**不改任何状态**）。</para></summary>
        public static AllianceOpResult AllianceCreateGroup(string name, string desc, string language, int privacy)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudCreateGroup(name, desc, language, privacy);   // 🔶 会话453：自有云在线 ⇒ alliance.create
            EnsureAllianceLoaded();
            string nm = (name ?? "").Trim();
            string ds = (desc ?? "").Trim();
            if (nm.Length == 0) return AllianceOpResult.Fail("请输入联盟名称。");
            if (nm.Length > AllianceNameMaxLength) return AllianceOpResult.Fail("联盟名称不能超过 " + AllianceNameMaxLength + " 个字符。");
            if (ds.Length > AllianceDescMaxLength) return AllianceOpResult.Fail("联盟描述不能超过 " + AllianceDescMaxLength + " 个字符。");
            if (privacy != 0 && privacy != 1) return AllianceOpResult.Fail("请选择隐私设置。");
            if (string.IsNullOrEmpty(language)) language = GroupLanguages[0];
            if (Array.IndexOf(GroupLanguages, language) < 0) return AllianceOpResult.Fail("请选择语言。");
            var st = AllianceCloneState(_allianceStateDto);
            if (st.Current != null) return AllianceOpResult.Fail("你已在一个联盟中。");
            if (AllianceNameExists(st, nm)) return AllianceOpResult.Fail("已存在同名的联盟：" + nm);
            // 🆕 会话451：建盟费用（原版 `AlliancesManager.CreateGroup` 成功回调扣 `createAlliancePrice`）。
            //   🔶 离线把「余额复核 + 扣款」收到提交前：余额不足 ⇒ 直接失败、不建盟、不扣款（不留半截状态）。
            //   默认离线占位 `{C1 free, 0}` 免费 ⇒ 这里不碰钱包；自检注入非零测试价时真扣同一本 `Wallet`。
            string feeError;
            if (!AllianceCreationPrice.HasEnoughCurrency())
            {
                return AllianceOpResult.Fail("货币不足，无法支付建盟费用（需要 " + AllianceCreationPrice.Amount + "，现有 "
                                           + AllianceCreationPrice.OwnedCountForFee() + "）。");
            }
            if (!AllianceCreationPrice.TryCharge(out feeError))
                return AllianceOpResult.Fail(string.IsNullOrEmpty(feeError) ? "无法支付建盟费用。" : feeError);
            long now = AllianceNowMs();
            var g = new AllianceGroupDto
            {
                Id = AllianceNewGroupId(st), Name = nm, Desc = ds, Region = language, Privacy = privacy, Rating = 0, DraftRating = 0,
                BadgeId = AllianceBadgeArt.DefaultBadgeId, BadgeTier = 1, MemberMax = MemberCap > 0 ? MemberCap : 20, Season = CurrentSeason, LastActivityMs = now,
            };
            var self = BuildAllianceSelfMember(3, 0, 0, g.Season);
            g.Members.Add(self);
            st.Current = NormalizeAllianceGroup(g, st);
            FinishAllianceMutation(st, ChatMessage.TypeJoin, self.Name, "", "");
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `AllianceMemberOptionsPopup.Quit → ExitCurrentGroup`（1073）。
        /// 🔶 本地：自己移出成员并清空当前联盟；若还有成员 → 最高角色（同级取最早）继任 Leader，Open 的放回目录；无人 → 解散。
        /// 联盟频道追加 Leave 事件（{playerName} = 退出者）。</summary>
        public static AllianceOpResult AllianceLeave()
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudLeave();   // 🔶 会话453：自有云在线 ⇒ alliance.leave
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            if (st.Current == null)
            {
                if (string.IsNullOrEmpty(AllianceName)) return AllianceOpResult.Fail("你不在任何联盟中。");
                // 旧静态夹具（只写了 AllianceName/Members）：按同一口径清空静态表。
                _members.Clear(); AllianceName = null; MyRoleId = 0; CachedAt = default(DateTime); AllianceTrophies = 0;
                RaiseAllianceChanged();
                return AllianceOpResult.Success;
            }
            var g = st.Current;
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            string actor = self.Name ?? "";
            g.Members.Remove(self);
            st.Current = null;
            long now = AllianceNowMs();
            if (g.Members.Count > 0)
            {
                AllianceMemberDto heir = g.Members[0];
                for (int i = 1; i < g.Members.Count; i++)
                    if (g.Members[i] != null && g.Members[i].RoleId > heir.RoleId) heir = g.Members[i];
                heir.RoleId = 3; heir.Role = AllianceRoleNameOf(3); heir.IsPlayer = false;
                for (int i = 0; i < g.Members.Count; i++) if (g.Members[i] != null) g.Members[i].IsPlayer = false;
                g.LastActivityMs = now;
                NormalizeAllianceGroup(g, st);
                if (g.Privacy == 0) AllianceUpsertCatalog(st, g);   // 🔶 Open 的仍在本地目录可见（已退出的成员不再列出）
            }
            // Leave 事件要在「当前联盟还没被清空」时写（核心聊天仓库的 Alliance 频道可写条件 = 仍在盟）；
            // 先写事件（落盘到聊天历史）→ 再提交新状态（Current=null）→ 再广播。
            AppendAllianceEvent(ChatMessage.TypeLeave, actor, "", "");
            CommitAllianceState(st, raise: false);
            RaiseAllianceChanged();
            return AllianceOpResult.Success;
        }

        // ============================================================ 写命令：邀请他人入盟 / 取消邀请（会话447 · AM-09/A22）
        // 原版静态真值：`ProfileTab.Initialize`（d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ProfileTab.cs:131-188）只在
        //   ① 对方没有联盟（`AllianceInfo.AllianceName` 为空）② 自己在盟 ③ 自己角色 >= `GroupRole.Moderator(1)`
        //   ④ 对方不在本盟成员表 ⑤ 本盟人数 < `AlliancesConfig.maxMemberCount` 时显示 `inviteToAllianceButton`；
        //   文案 = 未邀请过 ⇒ 官方 `SocialMenu/Alliances/InvitePlayer`，已邀请 ⇒ `SocialMenu/Alliances/CancelInvitation`；
        //   点击 `HandleInviteToAlliance` → `AlliancesManager.InvitePlayer` / `CancelInvitation`（CloudHandle 1078/1080），
        //   成功回调把按钮字改成另一条并 `HidePopUp(forceHide:true)`。
        // 🔶 离线替身（服务器端不可知）：① 对方是否「已在别的联盟」公开档案不提供 ⇒ 只把**确知在本盟成员表里**的视为已在盟，
        //   其余按「无联盟资料」；② 被邀请名单/取消只写本地 `AllianceState.SentInvites`，不会真的通知到任何账号；
        //   ③ 角色门槛/满员校验沿用上面静态真值；未知目标 id 时以显示名定位。

        /// <summary>把「目标」在成员表里找出来（id 优先；没有 id 时按名字忽略大小写）。</summary>
        static AllianceMemberDto FindAllianceMemberByTarget(AllianceGroupDto g, string targetId, string targetName)
        {
            if (g == null || g.Members == null) return null;
            if (!string.IsNullOrEmpty(targetId))
            {
                for (int i = 0; i < g.Members.Count; i++)
                    if (g.Members[i] != null && string.Equals(g.Members[i].Id, targetId, StringComparison.Ordinal)) return g.Members[i];
                return null;      // 有 id 就只认 id（同名不同 id 不能误判）
            }
            if (string.IsNullOrEmpty(targetName)) return null;
            for (int i = 0; i < g.Members.Count; i++)
                if (g.Members[i] != null && string.Equals((g.Members[i].Name ?? "").Trim(), targetName.Trim(), StringComparison.OrdinalIgnoreCase)) return g.Members[i];
            return null;
        }

        static bool AllianceTargetIsSelf(AllianceMemberDto self, string targetId, string targetName)
        {
            if (!string.IsNullOrEmpty(targetId) && (targetId == AllianceSelfPlayerId || (self != null && self.Id == targetId))) return true;
            string selfName = self != null ? (self.Name ?? "").Trim() : AllianceSelfDisplayName();
            if (!string.IsNullOrEmpty(targetName) && string.Equals(selfName, targetName.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static AllianceSentInviteDto FindAllianceSentInvite(AllianceStateDto st, string targetId, string targetName)
        {
            if (st == null || st.SentInvites == null) return null;
            for (int i = 0; i < st.SentInvites.Count; i++)
            {
                var inv = st.SentInvites[i];
                if (inv == null) continue;
                if (!string.IsNullOrEmpty(targetId)) { if (string.Equals(inv.TargetId, targetId, StringComparison.Ordinal)) return inv; }
                else if (!string.IsNullOrEmpty(targetName) && string.Equals((inv.TargetName ?? "").Trim(), targetName.Trim(), StringComparison.OrdinalIgnoreCase)) return inv;
            }
            return null;
        }

        /// <summary>当前联盟是否已经邀请过该玩家（原版 `GroupMember.HasBeenInvited` 的本地投影；决定按钮文案 Invite/Cancel）。</summary>
        public static bool AllianceHasInvitedPlayer(string targetId, string targetName)
        {
            EnsureAllianceLoaded();
            var st = AllianceViewState;      // 🔶 会话453：云叠加生效时读服务器侧已发出邀请的本地跟踪表（仅本会话）
            if (st == null || st.Current == null) return false;
            return FindAllianceSentInvite(st, targetId, targetName) != null;
        }

        /// <summary>当前本地联盟已发出、未取消的邀请数（自检读口）。</summary>
        public static int AllianceSentInviteCount
        {
            get
            {
                EnsureAllianceLoaded();
                var st = AllianceViewState;      // 🔶 会话453：同上
                return st != null && st.Current != null && st.SentInvites != null ? st.SentInvites.Count : 0;
            }
        }

        /// <summary>= 原版 `ProfileTab.Initialize` 里让 `inviteToAllianceButton` 保持可见的全部条件（见上）。
        /// 返回空串 = 可邀请；否则为不显示的原因（给日志/断言）。</summary>
        public static string AllianceInviteEligibility(string targetId, string targetName)
        {
            EnsureAllianceLoaded();
            var st = AllianceViewState;      // 🔶 会话453：云叠加生效时按服务器成员/角色/自有 pid 判定
            var g = st != null ? st.Current : null;
            if (g == null) return "viewer_not_in_alliance";
            var self = FindAllianceSelf(g);
            if (self == null) return "viewer_member_missing";
            if (self.RoleId < 1) return "viewer_role_below_moderator";
            if (AllianceTargetIsSelf(self, targetId, targetName)) return "target_is_self";
            if (string.IsNullOrEmpty(targetId) && string.IsNullOrEmpty((targetName ?? "").Trim())) return "target_unknown";
            // 🔶 会话453（云模式专有）：自有云邀请必须带真实目标 pid；离线样例子玩家/无 id 的进入者不能当云目标（⛔ 不按名字猜 pid）。
            if (AllianceCloudOverlayActive && !SocialCloudAllianceBridge.IsCloudPlayerPid(targetId)) return "target_not_cloud_pid";
            int max = g.MemberMax > 0 ? g.MemberMax : (MemberCap > 0 ? MemberCap : 20);
            if (g.Members.Count >= max) return "alliance_full";
            if (FindAllianceMemberByTarget(g, targetId, targetName) != null) return "target_is_member";
            return "";
        }

        /// <summary>原版 `ProfileTab` 的邀请按钮此刻是否该显示（= 上面五个静态条件全过）。</summary>
        public static bool AllianceCanInvitePlayer(string targetId, string targetName)
        {
            return string.IsNullOrEmpty(AllianceInviteEligibility(targetId, targetName));
        }

        /// <summary>= 原版 `ProfileTab.HandleInviteToAlliance → AlliancesManager.InvitePlayer(playerId, cb)`（CloudHandle 1078）的
        /// 🔶 本地权威替身：把目标记进 `AllianceState.SentInvites` → 落盘 → 回读 → 广播（按钮重画为 CancelInvitation）。</summary>
        public static AllianceOpResult AllianceInvitePlayer(string targetId, string targetName)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudInvitePlayer(targetId, targetName);   // 🔶 会话453：自有云在线 ⇒ alliance.invite（⛔ 不写本地 SentInvites）
            string why = AllianceInviteEligibility(targetId, targetName);
            if (!string.IsNullOrEmpty(why))
            {
                string msg;
                switch (why)
                {
                    case "viewer_not_in_alliance": msg = "你不在任何联盟中，不能邀请玩家。"; break;
                    case "viewer_role_below_moderator": msg = "只有版主、管理员或领袖可以邀请玩家。"; break;
                    case "target_is_self": msg = "不能邀请自己。"; break;
                    case "target_is_member": msg = "该玩家已经在本联盟中。"; break;
                    case "alliance_full": msg = "联盟已满员，无法继续邀请。"; break;
                    case "target_unknown": msg = "找不到要邀请的玩家。"; break;
                    case "target_not_cloud_pid": msg = "该玩家没有自有云账号标识（离线模拟玩家），无法通过自有云发送邀请。"; break;   // 🔶 会话453：仅云叠加时由资格判定给出
                    default: msg = "暂时无法邀请该玩家。"; break;
                }
                return AllianceOpResult.Fail(msg);
            }
            var st = AllianceCloneState(_allianceStateDto);
            if (FindAllianceSentInvite(st, targetId, targetName) != null) return AllianceOpResult.Fail("已经向该玩家发出过邀请。");
            st.SentInvites.Add(new AllianceSentInviteDto { TargetId = targetId ?? "", TargetName = (targetName ?? "").Trim() });
            CommitAllianceState(st, raise: true);
            Debug.Log("[Alliance] 🔶 本地邀请已发出（未跨账号投递）：" + (targetName ?? "") + " → 「" + (AllianceName ?? "") + "」");
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `ProfileTab.HandleInviteToAlliance → AlliancesManager.CancelInvitation(playerId, cb)`（CloudHandle 1080）的
        /// 🔶 本地权威替身：撤掉 `SentInvites` 里的那一条 → 落盘 → 广播（按钮重画为 InvitePlayer）。</summary>
        public static AllianceOpResult AllianceCancelInvitation(string targetId, string targetName)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudCancelInvitation(targetId, targetName);   // 🔶 会话453：自有云在线 ⇒ alliance.cancelInvite（按服务器邀请 id）
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var g = st != null ? st.Current : null;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 1) return AllianceOpResult.Fail("只有版主、管理员或领袖可以取消邀请。");
            var inv = FindAllianceSentInvite(st, targetId, targetName);
            if (inv == null) return AllianceOpResult.Fail("没有找到可以取消的邀请。");
            st.SentInvites.Remove(inv);
            CommitAllianceState(st, raise: true);
            Debug.Log("[Alliance] 🔶 本地邀请已取消（未跨账号投递）：" + (targetName ?? "") + " → 「" + (AllianceName ?? "") + "」");
            return AllianceOpResult.Success;
        }

        // ============================================================ 写命令：角色 / 踢出 / 转交 / 改盟
        static AllianceOpResult AllianceChangeRoleCore(bool promote, string targetKey)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return promote ? SocialCloudAllianceBridge.CloudPromote(targetKey) : SocialCloudAllianceBridge.CloudDemote(targetKey);   // 🔶 会话453：自有云在线 ⇒ alliance.op promote/demote(→transfer)
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var g = st.Current;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            var tgt = FindAllianceMember(g, targetKey);
            if (tgt == null) return AllianceOpResult.Fail("找不到该成员。");
            if (ReferenceEquals(tgt, self) || tgt.IsPlayer) return AllianceOpResult.Fail("不能对自己执行此操作。");
            if (!(self.RoleId > tgt.RoleId)) return AllianceOpResult.Fail("你的角色不足以管理该成员。");
            long now = AllianceNowMs();
            if (promote)
            {
                if (tgt.RoleId >= 3) return AllianceOpResult.Fail("对方已经是领袖。");
                int newRole = tgt.RoleId + 1;
                string actorName = self.Name ?? "";
                string targetName = tgt.Name ?? "";
                tgt.RoleId = newRole; tgt.Role = AllianceRoleNameOf(newRole);
                if (newRole == 3)
                {
                    // 🔶 Admin(2) → Leader：原 Leader 失去领袖身份，固定降为 Admin(2)。
                    self.RoleId = 2; self.Role = AllianceRoleNameOf(2);
                }
                g.LastActivityMs = now;
                FinishAllianceMutation(st, ChatMessage.TypePromoted, actorName, targetName, newRole.ToString());
                return AllianceOpResult.Success;
            }
            else
            {
                if (tgt.RoleId <= 0) return AllianceOpResult.Fail("对方已是最低角色，无法降级。");
                int newRole = tgt.RoleId - 1;
                string actorName = self.Name ?? "";
                string targetName = tgt.Name ?? "";
                tgt.RoleId = newRole; tgt.Role = AllianceRoleNameOf(newRole);
                g.LastActivityMs = now;
                FinishAllianceMutation(st, ChatMessage.TypeDemoted, actorName, targetName, newRole.ToString());
                return AllianceOpResult.Success;
            }
        }

        /// <summary>= `AllianceMemberOptionsPopup → AlliancesManager.SetMemberRole(role + 1)`（1074）。
        /// 目标为 Admin(2) 且自己是 Leader(3) 时即「转交领导权」：目标 → Leader(3)，自己 → Admin(2)（🔶）。</summary>
        public static AllianceOpResult AlliancePromote(string targetKey) { return AllianceChangeRoleCore(true, targetKey); }

        /// <summary>= `AlliancesManager.SetMemberRole(role - 1)`（1074）：只能管比自己角色低的成员，且目标角色 &gt; Member。</summary>
        public static AllianceOpResult AllianceDemote(string targetKey) { return AllianceChangeRoleCore(false, targetKey); }

        /// <summary>= 原版由 Admin 目标的 Promote 触发的 `ConfirmTransferLeadership` 之后的转交（CloudHandle 1074）。
        /// 只允许当前 Leader 对非自己成员调用；🔶 自己降为 Admin(2)。</summary>
        public static AllianceOpResult AllianceTransferLeadership(string targetKey)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudTransferLeadership(targetKey);   // 🔶 会话453：自有云在线 ⇒ alliance.op transfer
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var g = st.Current;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            var tgt = FindAllianceMember(g, targetKey);
            if (tgt == null) return AllianceOpResult.Fail("找不到该成员。");
            if (ReferenceEquals(tgt, self) || tgt.IsPlayer) return AllianceOpResult.Fail("不能把领导权转交给自己。");
            if (self.RoleId != 3) return AllianceOpResult.Fail("只有领袖可以转交领导权。");
            if (tgt.RoleId >= 3) return AllianceOpResult.Fail("对方已经是领袖。");
            string actorName = self.Name ?? "";
            string targetName = tgt.Name ?? "";
            tgt.RoleId = 3; tgt.Role = AllianceRoleNameOf(3);
            self.RoleId = 2; self.Role = AllianceRoleNameOf(2);
            g.LastActivityMs = AllianceNowMs();
            FinishAllianceMutation(st, ChatMessage.TypePromoted, actorName, targetName, "3");
            return AllianceOpResult.Success;
        }

        /// <summary>= `AllianceMemberOptionsPopup.Kick → KickMember`（1072）：只能踢角色比自己低的成员。
        /// 🔶 联盟频道 KickPlayer 事件：{playerName} = 操作者，{targetPlayer} = 被踢者。</summary>
        public static AllianceOpResult AllianceKick(string targetKey)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudKick(targetKey);   // 🔶 会话453：自有云在线 ⇒ alliance.op kick
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var g = st.Current;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            var tgt = FindAllianceMember(g, targetKey);
            if (tgt == null) return AllianceOpResult.Fail("找不到该成员。");
            if (ReferenceEquals(tgt, self) || tgt.IsPlayer) return AllianceOpResult.Fail("不能踢出自己。");
            if (!(self.RoleId > tgt.RoleId)) return AllianceOpResult.Fail("你的角色不足以管理该成员。");
            string actorName = self.Name ?? "";
            string targetName = tgt.Name ?? "";
            g.Members.Remove(tgt);
            g.LastActivityMs = AllianceNowMs();
            FinishAllianceMutation(st, ChatMessage.TypeKickPlayer, actorName, targetName, "");
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `AllianceView.OnEditSave → UpdateCurrentGroup → UpdateGroupInfo`（1079）：
        /// 只有 Admin(2)/Leader(3) 可改；描述先 Trim；写 desc / privacy / region 三格 → 落盘 → 刷新摘要。</summary>
        public static AllianceOpResult AllianceUpdateCurrentGroup(string description, int privacy, string language)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudUpdateCurrentGroup(description, privacy, language);   // 🔶 会话453：自有云在线 ⇒ alliance.op updateInfo
            EnsureAllianceLoaded();
            if (privacy != 0 && privacy != 1) return AllianceOpResult.Fail("请选择隐私设置。");
            string ds = (description ?? "").Trim();
            if (ds.Length > AllianceDescMaxLength) return AllianceOpResult.Fail("联盟描述不能超过 " + AllianceDescMaxLength + " 个字符。");
            var st = AllianceCloneState(_allianceStateDto);
            var g = st.Current;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 2) return AllianceOpResult.Fail("只有管理员或领袖可以修改联盟设置。");
            string lang = language;
            if (string.IsNullOrEmpty(lang)) lang = g.Region;
            if (Array.IndexOf(GroupLanguages, lang) < 0) return AllianceOpResult.Fail("请选择语言。");
            g.Desc = ds; g.Privacy = privacy; g.Region = lang;
            g.LastActivityMs = AllianceNowMs();
            CommitAllianceState(st, raise: false);
            RaiseAllianceChanged();
            return AllianceOpResult.Success;
        }

        /// <summary>= 原版 `SetCurrentGroupBadge`（1081）的本地等价（🔶）：Admin/Leader 可改当前徽章 id 与档位（1..4）。</summary>
        public static AllianceOpResult AllianceUpdateCurrentBadge(string badgeId, int tier)
        {
            if (SocialCloudAllianceBridge.CloudOnlineNow) return SocialCloudAllianceBridge.CloudUpdateCurrentBadge(badgeId, tier);   // 🔶 会话453：自有云在线 ⇒ alliance.op setBadge
            EnsureAllianceLoaded();
            var st = AllianceCloneState(_allianceStateDto);
            var g = st.Current;
            if (g == null) return AllianceOpResult.Fail("你不在任何联盟中。");
            var self = FindAllianceSelf(g);
            if (self == null) return AllianceOpResult.Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 2) return AllianceOpResult.Fail("只有管理员或领袖可以更换联盟徽章。");
            string sprite;
            if (string.IsNullOrEmpty(badgeId)) badgeId = AllianceBadgeArt.DefaultBadgeId;
            if (!AllianceBadgeArt.TryGetSpriteName(badgeId, out sprite) && badgeId != AllianceBadgeArt.DefaultBadgeId)
                return AllianceOpResult.Fail("未知的徽章：" + badgeId);
            g.BadgeId = badgeId; g.BadgeTier = Mathf.Clamp(tier <= 0 ? 1 : tier, 1, 4);
            g.LastActivityMs = AllianceNowMs();
            CommitAllianceState(st, raise: false);
            RaiseAllianceChanged();
            return AllianceOpResult.Success;
        }
    }

    // 公开目录行的扩展格（`SocialData.AllianceListing` 在 `SocialData.cs` 已是 partial）：
    // 只给本地权威目录/详情用；旧夹具不写它们 ⇒ 默认值不改变既有可见行为。
    public static partial class SocialData
    {
        public partial class AllianceListing
        {
            /// <summary>🔶 离线新增：联盟简介（原版 `Group.description`；列表行不显示，详情 GeneralDetails 显示）。</summary>
            public string Description;
            /// <summary>🔶 离线新增：轮抽评分（原版 `AllianceView.Draw` 里取 TimedDraftEvent 对应的联盟分；本地目录快照）。</summary>
            public int DraftRating;
            /// <summary>🔶 离线新增：最近活跃时刻（Unix 毫秒；原版排序取它的**日期**）。</summary>
            public long LastActivityMs;
        }
    }
}
