// SocialProfile.cs — 会话446 · 社交三处「看对方资料」共用的开窗口（好友行 Show Profile / 聊天选项 Profile / 成员选项 Profile）。
// 会话453（N-07a）：第四处入口 = 排行榜行的玩家行（`LeaderboardRow.OnRowClicked` → `OpenReusing`：同一人仍复用同一扇，
//   开好后同样走 `BuildSnapshot` + `Augment` 铺离线资料卡；其余三处仍走下面的 `Open` 新开一扇，签名/行为不变）。
// 会话447：他人资料窗不再只有空态 —— 在**真实** `PlayerProfileWindow`（原版 `PlayerProfileMenu`：同样的六页签外壳/压暗/关闭）
// 之上，用本机离线存档里**确实有**的对方资料铺一张离线资料卡；离线拿不到的字段逐页如实标注边界（不拿本机玩家数据冒充、
// 不伪造在线拉取/段位/战绩）。原版该页六页的数据来自 PlayFab 在线公开档案，关服后本地可得的只有我们自己仓库里存的那些。
//
// 判据（只读原版）：
//   · `FriendUIElementWarpforge.ClickProfile` → 用 friend.id 开 `PlayerProfileMenu`；
//   · `ChatPlayerOptionsPanel.ShowProfile` → 用 message.playerId 开同一扇窗；
//   · `AllianceMemberOptionsPopup.OnViewProfileClicked` → 用成员 id/名字开同一扇窗后关选项面板；
//   · `ProfileTab.Initialize`（ilspy `ProfileTab.cs:131-188`）：六页签中 Profile 页显示对方名字/称号/联盟等；查看他人且
//     自己已入盟、角色 >= Moderator、对方不在本盟、本盟未满 ⇒ 显示 `inviteToAllianceButton`：文案按 `HasBeenInvited`
//     二选一 `SocialMenu/Alliances/InvitePlayer` / `CancelInvitation`，点击走 `InvitePlayer` / `CancelInvitation`，
//     成功回调改文案并关等待弹窗（`HandleInviteToAlliance`，同文件 :190-306）。离线替身见 `SocialData.AllianceInvitePlayer`。
//
// 🔶 自己设计（非原版，全部仅用于离线替身/边界呈现）：
//   · `OfflineProfileSnapshot`：从本机 `SocialData.Friends`（离线好友仓库）与本地当前联盟成员表（`SocialData.Members`）汇总
//     能确定的对方信息；查不到的字段一律 null/未知；
//   · 铺在六页根节点下的 `OfflineProfileCard` 节点（渲染队列 = 原版该页的 Q+3…Q+7，不抢窗壳/压暗层）：原版 `StrangerProfilePage`
//     在 `PlayerProfileWindow.cs`/`StrangerProfilePage.cs` 里只画了标题 + 一句空态；那两个文件本轮不在社交域白名单，
//     所以资料卡由本文件在真窗建好之后追加，不改窗壳/页签/关闭逻辑；
//   · 邀请按钮的离线可见性/写入规则、离线边界提示文案（`OfflineBoundaryNote` 等）是本仓自拟；位置/底图沿用仓内既有
//     `40k_general_bt_yellow` 按钮族，不是原版 `ProfileTab` prefab 的几何（原版他人页那一版 prefab 无运行样本可量）。
using System;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>对方资料的「离线可得」快照（由本机离线仓库汇总；没有的字段保持默认值，表示离线未知）。</summary>
    public sealed class OfflineProfileSnapshot
    {
        public string Name = "";
        public string PlayerId = "";
        /// <summary>本机离线好友表里查到这个人了吗。</summary>
        public bool HasFriendRecord;
        /// <summary>ChatPlayerStatus：1 Disconnected / 2 Away / 3 Connected（离线好友仓库存的本地状态）。</summary>
        public int FriendStatus;
        /// <summary>这个名字/id 是否来自 🔶 合成样例（种子好友/样例联盟成员）。</summary>
        public bool IsOfflineSample;
        /// <summary>这个人是不是本机当前所入联盟的成员（只认本地成员表，不猜别人在哪个联盟）。</summary>
        public bool IsSameAllianceMember;
        public string AllianceName = "";
        /// <summary>已本地化的官方角色名（`SocialData.RoleText`：成员/版主/管理员/领袖）。</summary>
        public string AllianceRole = "";
        public int AllianceRoleId;
        public string AvatarArt = "";
        /// <summary>原版 `ProfileTab.inviteToAllianceButton` 此刻该不该显示（离线条件见 `AllianceInviteEligibility`）。</summary>
        public bool ShowInviteButton;
        public bool HasBeenInvited;

        // ---- 会话469：自有云好友快照（🔶 自设计公开资料：只来自自有云 `friends.list` 下发的 profile 四字段；离线/云未启用时恒 false/空）----
        /// <summary>本次快照是否取到了自有云好友公开档案（= 云在线 ∧ 好友叠加生效 ∧ 该 pid 在云好友列表里且有下发的 profile）。</summary>
        public bool CloudProfileAvailable;
        public string CloudName = "";
        public string CloudAvatarId = "";
        public string CloudTitleId = "";
        public string CloudBorderId = "";
        public bool CloudOnline;
        public bool CloudGuest;
        public string CloudLastSeenAt = "";

        public string FriendStatusText
        {
            get
            {
                if (!HasFriendRecord) return "无本机好友记录";
                switch (FriendStatus)
                {
                    case 3: return "Connected（在线）";
                    case 2: return "Away（离开）";
                    case 1: return "Disconnected（离线）";
                    default: return "Default（未知）";
                }
            }
        }
    }

    /// <summary>社交入口 → 对方资料窗（唯一共用口）。🔶 离线模拟边界见文件头。</summary>
    public static class SocialProfile
    {
        /// <summary>🔶 自拟边界文案：替换 `StrangerProfilePage` 原先那句「本地版只有你自己那一份」——现在好友/聊天/成员三处
        /// 与排行榜行（会话453 起 `OpenReusing`）都会带上本机实际保存的对方资料；其余仍由服务器提供的字段如实标注不可得。</summary>
        public const string OfflineBoundaryNote = "离线资料：这里只显示本机存档里实际保存的对方信息；原版其余资料由服务器下发，离线不可得、不伪造。";
        public const string OfflineUnavailableText = "离线不可得（原版由服务器提供）";
        /// <summary>会话469（🔶 自拟边界文案）：云好友快照存在时替代离线边界说明 —— 只声明服务器确实下发的四字段，其余页仍如实标缺。</summary>
        public const string CloudBoundaryNote = "公开资料：来自自有云好友列表下发的公开档案快照（名字/头像/称号/边框）；其余资料由服务器提供，本窗不伪造。";
        public const string CloudUnavailableText = "自有云快照未包含此字段（原版由服务器提供）";

        /// <summary>会话469：好友公开档案一行摘要（只呈现服务器实际下发的 id；空 = 未设置，不猜显示名）。</summary>
        public static string CloudIdentitySummary(OfflineProfileSnapshot s)
        {
            if (s == null || !s.CloudProfileAvailable) return "";
            return "头像：" + (string.IsNullOrEmpty(s.CloudAvatarId) ? "未设置" : s.CloudAvatarId)
                 + " · 称号：" + (string.IsNullOrEmpty(s.CloudTitleId) ? "未设置" : s.CloudTitleId)
                 + " · 边框：" + (string.IsNullOrEmpty(s.CloudBorderId) ? "未设置" : s.CloudBorderId);
        }

        /// <summary>最近一次由本口开出的资料窗与其快照（自检/探针读口）。</summary>
        public static PlayerProfileWindow LastOpenedWindow { get; private set; }
        public static OfflineProfileSnapshot LastOpenedSnapshot { get; private set; }

        // ---------------------------------------------------------- 快照（只读本机离线数据，绝不触发播种）
        public static OfflineProfileSnapshot BuildSnapshot(string playerName, string playerId = null)
        {
            string name = playerName ?? "";
            string pid = string.IsNullOrEmpty(playerId) ? "" : playerId.Trim();
            var s = new OfflineProfileSnapshot { Name = name, PlayerId = pid };

            // ① 本机离线好友表（不 EnsureLoaded：旧自检手工喂夹具时不能因为「看一眼资料」被灌种子）
            SocialData.Friend fr = null;
            var friends = SocialData.Friends;
            if (!string.IsNullOrEmpty(pid))
                for (int i = 0; i < friends.Count; i++)
                    if (friends[i] != null && friends[i].Id == pid) { fr = friends[i]; break; }
            if (fr == null && !string.IsNullOrEmpty(name))
                for (int i = 0; i < friends.Count; i++)
                    if (friends[i] != null && string.Equals(friends[i].Name, name, StringComparison.OrdinalIgnoreCase)) { fr = friends[i]; break; }
            if (fr != null)
            {
                s.HasFriendRecord = true;
                s.FriendStatus = fr.Status > 0 ? fr.Status : (fr.Online ? 3 : 1);
                if (string.IsNullOrEmpty(s.PlayerId)) s.PlayerId = fr.Id ?? "";
            }

            // ② 本地当前联盟成员表（只在联盟仓库已载入时读；不去懒加载，避免旧自检的无关入口被播种）
            if (SocialData.AllianceLoaded)
            {
                var g = SocialData.AllianceCurrentGroupSnapshot();
                if (g != null && g.Members != null)
                {
                    for (int i = 0; i < g.Members.Count; i++)
                    {
                        var m = g.Members[i]; if (m == null) continue;
                        bool hit = !string.IsNullOrEmpty(pid) && !string.IsNullOrEmpty(m.Id) && m.Id == pid;
                        if (!hit && !string.IsNullOrEmpty(name) && string.Equals((m.Name ?? "").Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)) hit = true;
                        if (!hit) continue;
                        s.IsSameAllianceMember = true;
                        s.AllianceName = g.Name ?? "";
                        s.AllianceRoleId = m.RoleId;
                        s.AllianceRole = SocialData.RoleText(m.RoleId);
                        if (string.IsNullOrEmpty(s.PlayerId)) s.PlayerId = m.Id ?? "";
                        s.AvatarArt = m.AvatarArt ?? "";
                        break;
                    }
                }
            }

            // ②-b 会话469：自有云好友公开档案快照（仅云在线 ∧ 好友叠加生效；⛔ 离线/默认关 ReadCloudFriend 恒 false ⇒ 以下字段不变、旧行为零变化）
            try
            {
                string lookupPid = s.PlayerId ?? "";
                if (lookupPid.Length == 0 && !string.IsNullOrEmpty(name))
                {
                    string resolved;
                    if (SocialCloudFriendsBridge.TryResolveCloudPidByName(name, out resolved)) lookupPid = resolved ?? "";
                }
                SocialCloudFriendsBridge.CloudFriendInfo ci;
                if (lookupPid.Length > 0 && SocialCloudFriendsBridge.TryGetCloudFriend(lookupPid, out ci) && ci != null)
                {
                    s.CloudProfileAvailable = true;
                    s.CloudName = ci.ProfileName ?? "";
                    s.CloudAvatarId = ci.AvatarId ?? "";
                    s.CloudTitleId = ci.TitleId ?? "";
                    s.CloudBorderId = ci.BorderId ?? "";
                    s.CloudOnline = ci.Online;
                    s.CloudGuest = ci.Guest;
                    s.CloudLastSeenAt = ci.LastSeenAt ?? "";
                    if (string.IsNullOrEmpty(s.PlayerId)) s.PlayerId = ci.Pid ?? lookupPid;
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialProfile] 读取自有云好友快照失败：" + e.GetType().Name); }

            // ③ 合成样例识别（种子好友/种子联盟成员一律明示；用户自己本地加的好友也属本地模拟来源）
            string id = s.PlayerId ?? "";
            s.IsOfflineSample = name.EndsWith(SocialOfflineStore.SampleMark, StringComparison.Ordinal)
                                || id.StartsWith("offline-sample-", StringComparison.Ordinal)
                                || id.StartsWith("wf-seed-", StringComparison.Ordinal)
                                || id.StartsWith("seed-", StringComparison.Ordinal)
                                || id.StartsWith("legacy-", StringComparison.Ordinal);

            // ④ 原版 `inviteToAllianceButton` 的离线可见条件 + 是否已邀请（HasBeenInvited）
            s.ShowInviteButton = SocialData.AllianceCanInvitePlayer(s.PlayerId, name);
            s.HasBeenInvited = s.ShowInviteButton && SocialData.AllianceHasInvitedPlayer(s.PlayerId, name);
            return s;
        }

        // ---------------------------------------------------------- 开窗
        public static PlayerProfileWindow Open(WindowsManager mgr, string playerName, string playerId = null)
        {
            if (mgr == null) mgr = WindowsManager.Instance;
            if (mgr == null) mgr = WindowsManager.Get();
            if (mgr == null)
            {
                Debug.LogWarning("[SocialProfile] 取不到 WindowsManager ⇒ 对方资料窗开不了（对方 = " + (playerName ?? "<空>") + "）");
                return null;
            }
            string who = playerName ?? "";
            var w = PlayerProfileWindow.CreateFor(mgr, who);
            mgr.OpenWindow(w);
            return Attach(w, who, playerId, "新建");
        }

        // ---------------------------------------------------------- 🆕 会话453（N-07a）：排行榜行点开他人档案
        /// <summary>排行榜行（`LeaderboardRow.OnRowClicked`）点开他人档案的入口 —— 与 <see cref="Open(WindowsManager,string,string)"/>
        /// 走同一套离线资料快照（`BuildSnapshot` + `Augment`），只多保留排行榜行原有的**按引用复用**行为：
        /// 仍经 `WindowsManager.OpenByRef`（键 = `PrefabRefProfile + "|" + 玩家名`：同一个人已开着 ⇒ 复用同一扇，
        /// 换一个人 ⇒ 另开一扇；A177 / B89-E22 的既有行为不变）。manager 由 `OpenByRef` 自己 `EnsureHost()` 取，调用方不用传。
        /// <para>🔶 离线口径与好友/聊天/成员入口完全相同：本机好友表 / 当前联盟成员表里查得到的人 ⇒ 与那三处同一张离线资料卡；
        /// 查不到的人（含 `LeaderboardLocalSimulation` 的本地模拟行）⇒ 如实边界（无好友记录 / 离线未记录 / 不伪造服务器数据）。
        /// ⛔ 不造数据：名字 = 行上显示的那个（`LeaderboardRow.EffectiveName`），本地没有 playerId 这一格 ⇒ 不传。</para></summary>
        public static PlayerProfileWindow OpenReusing(string playerName, string playerId = null)
        {
            string who = playerName ?? "";
            var w = WindowsManager.OpenByRef(WindowsManager.PrefabRefProfile + "|" + who,
                                             m => PlayerProfileWindow.CreateFor(m, who));
            if (w == null)
            {
                Debug.LogWarning("[SocialProfile] 排行榜行开对方资料窗失败（WindowsManager.OpenByRef 返回 null；对方 = "
                                 + (playerName ?? "<空>") + "）");
                return null;
            }
            return Attach(w, who, playerId, "排行榜行 · OpenByRef 复用口径");
        }

        /// <summary>开好窗之后共同的那一半：算离线快照 → 铺离线资料卡（同一份 `Augment`）→ 记读口 → 出声。`via` 只进日志。</summary>
        static PlayerProfileWindow Attach(PlayerProfileWindow w, string who, string playerId, string via)
        {
            if (w == null) return null;
            var snap = BuildSnapshot(who, playerId);
            Augment(w, snap);
            LastOpenedWindow = w; LastOpenedSnapshot = snap;
            Debug.Log("[SocialProfile] 开对方资料窗（" + via + "）：name=" + who + " id=" + (snap.PlayerId ?? "<无>")
                    + "（原版 PlayerProfileMenu；真实对方在线档案在服务器 ⇒ 本窗 = 真窗体 + 🔶 离线资料卡："
                    + "好友记录=" + snap.HasFriendRecord + " 好友状态=" + snap.FriendStatusText + " 同盟=" + snap.IsSameAllianceMember
                    + " 可邀请=" + snap.ShowInviteButton + " 样例=" + snap.IsOfflineSample + "）");
            return w;
        }

        public static PlayerProfileWindow Open(WindowsManager mgr, SocialData.Friend f)
        {
            return f == null ? null : Open(mgr, f.Name, f.Id);
        }

        public static PlayerProfileWindow Open(WindowsManager mgr, SocialData.ChatMessage m)
        {
            return m == null ? null : Open(mgr, m.Sender, m.PlayerId);
        }

        // ---------------------------------------------------------- 追加离线资料卡（到真窗六个页根下）
        /// <summary>把离线资料卡铺进已打开的 `PlayerProfileWindow` 六个页根。可重复调用（先清掉旧的 `OfflineProfileCard`）。</summary>
        public static void Augment(PlayerProfileWindow w, OfflineProfileSnapshot s)
        {
            if (w == null) return;
            if (s == null) s = BuildSnapshot(w.ViewedPlayer);
            var roots = w.PageRoots;
            if (roots == null) { Debug.LogWarning("[SocialProfile] 资料窗没有页根（PageRoots 为 null）⇒ 离线资料卡画不了"); return; }
            for (int i = 0; i < roots.Length && i < 6; i++)
            {
                var page = roots[i]; if (page == null) continue;
                for (int k = page.childCount - 1; k >= 0; k--)
                {
                    var ch = page.GetChild(k);
                    if (ch != null && (ch.name == "OfflineProfileCard" || ch.name == "InviteToAllianceButton")) SocialWindow.DestroySafe(ch.gameObject);
                }
                var noteT = page.Find("Stranger Note");
                if (noteT != null)
                {
                    var noteLb = noteT.GetComponent<Label>();
                    if (noteLb != null) noteLb.SetText(s.CloudProfileAvailable ? CloudBoundaryNote : OfflineBoundaryNote);
                }
                int q = PlayerProfileWindow.QPageBase + i * 10 + 3;
                if (i == 0) BuildProfilePage(page, s, q);
                else BuildUnknownPage(page, i, s, q);
            }
        }

        static PxRect PageRectOf(int idx)
        {
            float l = (idx == 1 || idx == 2) ? PlayerProfileWindow.WideL : PlayerProfileWindow.ContentL;
            return new PxRect(l, PlayerProfileWindow.RedT, PlayerProfileWindow.ContentR, PlayerProfileWindow.AreaB);
        }

        static readonly Color Gold = new Color(0.98f, 0.686f, 0.169f, 1f);

        static Label Line(Transform parent, PxRect r, string text, Color color, string name, float fontPx, int q, bool left)
        {
            var lb = MenuDraw.Text(parent, r, text, color, name, fontPx, q, wrapPx: r.W, autoMinPx: 16f);
            if (lb != null && left) { MenuDraw.AlignLeft(lb, r); MenuDraw.SetVAlign(lb, Label.VAlign.Midline, r); }
            return lb;
        }

        /// <summary>第 1 页（Profile）：本机确实保存的对方信息 + 原版邀请入盟按钮（条件满足时）。</summary>
        static void BuildProfilePage(Transform page, OfflineProfileSnapshot s, int q)
        {
            var r = PageRectOf(0);
            float cx = r.CX, cy = r.CY;
            float x1 = cx - 630f, x2 = cx + 630f, top = cy + 150f, w = x2 - x1;
            bool cloud = s.CloudProfileAvailable;     // 会话469：云好友公开档案快照（离线/默认关恒 false ⇒ 以下走原离线卡逐字不变）
            var card = MenuDraw.Node(page, "OfflineProfileCard", new PxRect(x1, top, x2, top + (cloud ? 212f : 170f)));
            var head = Line(card, new PxRect(x1, top, x2, top + 40f),
                            cloud ? "公开资料（自有云好友快照）" : ("离线可用资料（本机存档" + (s.IsOfflineSample ? " · 离线样例" : " · 本地模拟") + "）"), Gold,
                            "OfflineProfileHeading", 34f, q, true);
            if (head != null) head.SetRenderQueue(q);

            string idText = string.Format(Loc.T("PlayerProfile/PlayerIdDisplay"), string.IsNullOrEmpty(s.PlayerId) ? "—" : s.PlayerId);
            Line(card, new PxRect(x1, top + 46f, x2, top + 84f), idText, Color.white, "OfflineProfilePlayerId", 32f, q + 1, true);
            if (cloud)
            {
                string cloudStatus = s.CloudOnline ? "Connected（在线）" : "Disconnected（离线）";
                if (s.CloudGuest) cloudStatus += " · 访客账号";
                Line(card, new PxRect(x1, top + 86f, x2, top + 124f), "云端好友状态：" + cloudStatus, Color.white, "OfflineProfileFriendStatus", 32f, q + 1, true);
                Line(card, new PxRect(x1, top + 126f, x2, top + 164f), CloudIdentitySummary(s), Color.white, "CloudProfileIdentity", 32f, q + 1, true);
                string cloudAlliance = s.IsSameAllianceMember
                    ? "所在联盟：" + (s.AllianceName ?? "") + " · " + (s.AllianceRole ?? "")
                    : "所在联盟：自有云好友快照未包含";
                Line(card, new PxRect(x1, top + 166f, x2, top + 204f), cloudAlliance, Color.white, "OfflineProfileAlliance", 32f, q + 1, true);
            }
            else
            {
                Line(card, new PxRect(x1, top + 86f, x2, top + 124f), "本机好友状态：" + s.FriendStatusText, Color.white, "OfflineProfileFriendStatus", 32f, q + 1, true);
                string allianceText = s.IsSameAllianceMember
                    ? "所在联盟：" + (s.AllianceName ?? "") + " · " + (s.AllianceRole ?? "")
                    : "所在联盟：离线未记录（原版由服务器公开）";
                Line(card, new PxRect(x1, top + 126f, x2, top + 164f), allianceText, Color.white, "OfflineProfileAlliance", 32f, q + 1, true);
            }

            if (!s.ShowInviteButton) return;
            // ---- 原版 `ProfileTab.inviteToAllianceButton`：文字随 HasBeenInvited 在官方两条词条间切换 ----
            float bw = 460f, bh = 68f, bx1 = cx - bw * 0.5f, bx2 = cx + bw * 0.5f, by1 = top + (cloud ? 226f : 184f), by2 = by1 + bh;
            var br = new PxRect(bx1, by1, bx2, by2);
            var btn = MenuDraw.Node(page, "InviteToAllianceButton", br);
            Texture2D faceTex = CardArt.MenuUi("40k_general_bt_yellow");
            var face = MenuDraw.Rect(btn, faceTex != null ? faceTex : CardArt.Solid(), br, "Image", q + 3, Color.white, false);
            var textR = new PxRect(bx1 + 10f, by1 + 4f, bx2 - 10f, by2 - 4f);
            string initialTerm = s.HasBeenInvited ? "SocialMenu/Alliances/CancelInvitation" : "SocialMenu/Alliances/InvitePlayer";
            var label = MenuDraw.Text(btn, textR, Loc.T(initialTerm), new Color(0.13f, 0.08f, 0.02f, 1f), "Button Text", 36f, q + 4, wrapPx: textR.W, autoMinPx: 18f);
            string targetId = s.PlayerId, targetName = s.Name;
            WindowButton inviteBtn = null;
            System.Action onAllianceChanged = null;
            var inviteHit = MenuDraw.Hit(btn, "Hit", br, q + 6, () =>
            {
                bool invited = SocialData.AllianceHasInvitedPlayer(targetId, targetName);
                var res = invited ? SocialData.AllianceCancelInvitation(targetId, targetName)
                                  : SocialData.AllianceInvitePlayer(targetId, targetName);
                if (res.Pending)
                {
                    // 🔶 会话453：自有云在线 ⇒ 已发出、等待服务器确认（⛔ 不在这里切换文案、不当作成功）。回包后由 onAllianceChanged 按服务器真值重画。
                    Debug.Log("[SocialProfile] 自有云邀请/取消已发出，等待确认（opId=" + res.OpId + "，目标 " + (targetName ?? "") + "）");
                    if (inviteBtn != null) inviteBtn.Interactable = false;
                    return;
                }
                if (res.Ok)
                {
                    bool after = SocialData.AllianceHasInvitedPlayer(targetId, targetName);
                    string term = after ? "SocialMenu/Alliances/CancelInvitation" : "SocialMenu/Alliances/InvitePlayer";
                    if (label != null) label.SetText(Loc.T(term));
                    if (LastOpenedSnapshot != null && LastOpenedSnapshot.Name == targetName) LastOpenedSnapshot.HasBeenInvited = after;
                    Debug.Log("[SocialProfile] 🔶 本地邀请状态已切换：" + targetName + " ⇒ " + (after ? "已邀请（CancelInvitation）" : "未邀请（InvitePlayer）"));
                }
                else
                {
                    string err = res.Error ?? "操作失败。";
                    Debug.LogWarning("[SocialProfile] 邀请/取消邀请失败：" + err);
                    try { MessageToast.Show(err, false); } catch (Exception) { }
                }
            }, face, "40k_general_bt_yellow", "40k_general_bt_yellow_hover", "40k_general_bt_yellow_pressed");
            inviteBtn = inviteHit != null ? inviteHit.GetComponent<WindowButton>() : null;
            if (SocialCloudRuntime.Enabled)
            {
                // 🔶 会话453：仅开启自有云开关时订阅 —— ack 成功/语义拒绝/结果未确认/离线回退都会广播 AllianceChanged：
                // 这里恢复按钮并按最新投影重写「邀请/取消」文案 + 快照标记。离线默认（Env 关）不订阅、零变化。
                onAllianceChanged = () =>
                {
                    if (inviteHit == null || inviteBtn == null) { SocialData.AllianceChanged -= onAllianceChanged; return; }   // 资料窗已销毁 ⇒ 自退订
                    bool busy = SocialCloudAllianceBridge.HasPendingOp;
                    inviteBtn.Interactable = !busy;
                    bool invitedNow = SocialData.AllianceHasInvitedPlayer(targetId, targetName);
                    string termNow = invitedNow ? "SocialMenu/Alliances/CancelInvitation" : "SocialMenu/Alliances/InvitePlayer";
                    if (label != null) label.SetText(Loc.T(termNow));
                    if (LastOpenedSnapshot != null && LastOpenedSnapshot.Name == targetName) LastOpenedSnapshot.HasBeenInvited = invitedNow;
                };
                SocialData.AllianceChanged += onAllianceChanged;
            }
            s.HasBeenInvited = SocialData.AllianceHasInvitedPlayer(targetId, targetName);
        }

        /// <summary>其余五页（Avatar/Title/Battle Log/Trophies/Ranking）：离线没有对方的这些数据 ⇒ 逐页用官方字段名 + 边界说明，不编内容。</summary>
        static void BuildUnknownPage(Transform page, int pageIdx, OfflineProfileSnapshot s, int q)
        {
            var r = PageRectOf(pageIdx);
            float cx = r.CX, cy = r.CY;
            float x1 = cx - 630f, x2 = cx + 630f, top = cy + 150f;
            string term, what;
            bool cloud = s.CloudProfileAvailable;
            bool cloudHasValue = false;
            switch (pageIdx)
            {
                case 1:
                    term = "PlayerProfile/Avatar";
                    if (cloud) { cloudHasValue = true; what = "自有云快照记录的头像：" + (string.IsNullOrEmpty(s.CloudAvatarId) ? "未设置" : s.CloudAvatarId); }
                    else what = s.AvatarArt != null && s.AvatarArt.Length > 0 ? ("本机存档记录的对方头像资源名：" + s.AvatarArt + "（离线样例数据）") : "对方已装备的头像与头像框保存在服务器，本机没有记录。";
                    break;
                case 2:
                    term = "PlayerProfile/Title";
                    if (cloud) { cloudHasValue = true; what = "自有云快照记录的称号：" + (string.IsNullOrEmpty(s.CloudTitleId) ? "未设置" : s.CloudTitleId) + " · 边框：" + (string.IsNullOrEmpty(s.CloudBorderId) ? "未设置" : s.CloudBorderId); }
                    else what = "对方已装备的称号保存在服务器，本机没有记录。";
                    break;
                case 3: term = "PlayerProfile/BattleLog"; what = "对方的战斗记录保存在服务器，本机没有记录（不伪造战绩）。"; break;
                case 4: term = "PlayerProfile/Trophies"; what = "对方的成就/奖杯进度保存在服务器，本机没有记录。"; break;
                default: term = "PlayerProfile/CurrentRank"; what = "对方的段位与评级保存在服务器，本机没有记录（不伪造数值）。"; break;
            }
            var card = MenuDraw.Node(page, "OfflineProfileCard", new PxRect(x1, top, x2, top + 130f));
            var head = Line(card, new PxRect(x1, top, x2, top + 44f), Loc.T(term), Gold, "OfflineProfileHeading", 36f, q, true);
            if (head != null) head.SetRenderQueue(q);
            string prefix = cloudHasValue ? "自有云快照：" : (cloud ? "自有云快照边界：" : "离线边界：");
            Line(card, new PxRect(x1, top + 50f, x2, top + 96f), prefix + what, Color.white, "OfflineProfileBoundary", 32f, q + 1, true);
            if (!cloudHasValue)
                Line(card, new PxRect(x1, top + 96f, x2, top + 128f), "（" + (cloud ? CloudUnavailableText : OfflineUnavailableText) + "）", new Color(0.78f, 0.78f, 0.78f, 1f), "OfflineProfileUnavailable", 28f, q + 1, true);
        }
    }
}
