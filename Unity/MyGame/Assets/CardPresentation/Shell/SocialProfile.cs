// SocialProfile.cs — 会话446 · 社交三处「看对方资料」共用的开窗口（好友行 Show Profile / 聊天选项 Profile）。
//
// 原版：`FriendUIElementWarpforge.ClickProfile` 用 friend.id 开 `PlayerProfileMenu`；
//       `ChatPlayerOptionsPanel.ShowProfile` 用 message.playerId 开同一扇窗。
// 复刻：走既有的真实 `PlayerProfileWindow.CreateFor(mgr, playerName)`（ViewedPlayer = 对方名，六个页签都在），
//       再用 `WindowsManager.OpenWindow` 打开（= MainMenuScene / 原版入口那条路）。
// ⚠️ 如实边界：对方六页的真实资料（头像/头衔/战绩/成就/段位）全在已关服的 PlayFab；`PlayerProfileWindow.cs`
//    本轮不在写手白名单、未改。这里打开的是真实窗体 + 原版「别人的资料本地没有」的既有空态分支，
//    不拿本机玩家数据冒充对方，也不伪造快照数字。离线样例好友名字带「（离线样例）」后缀。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>社交入口 → 对方资料窗（唯一共用口）。🔶 离线模拟边界见文件头。</summary>
    public static class SocialProfile
    {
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
            Debug.Log("[SocialProfile] 开对方资料窗：name=" + who + " id=" + (playerId ?? "<无>")
                    + "（原版 PlayerProfileMenu；真实对方页数据在服务器 ⇒ 走既有空态分支，不冒充本人数据）");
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
    }
}
