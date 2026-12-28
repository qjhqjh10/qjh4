// AccountGuestPolicy.cs — 会话462 · 账号/离线游客产品口径的单一判定口（UI 门控 + 安卓红字短句常量）
//
// 🔶 用户口径（会话462 拍板）：
//   · 产品状态只有两种：离线游客（Guest）/ 已登录账号（Account）。默认游客；登录切账号档；登出回游客档。
//   · 常驻提示照**安卓离线版**：红字短句「已连接服务器」/「未连接服务器」（不是 PC 的白色长说明）。
//   · 主菜单 Social、聊天入口：仅账号态可见可用；游客隐藏不可点不可用；账号态聊天图标零未读也常驻、关窗后仍在（用户新口径）。
//   · 这些是「原版离线版自设计」的产品规则移植；D4 只在真实 Player 启用（Editor 自检宿主除非显式 ForceProductProfilesForTest，
//     仍走旧行为，避免把既有 Editor 断言全部打断；真机 Player 必然启用）。
using System;
using UnityEngine;

namespace CardPresentation
{
    public static class AccountGuestPolicy
    {
        public const string HintOnline = "已连接服务器";
        public const string HintOffline = "未连接服务器";

        /// <summary>安卓离线 accounts.js:158 RGB(0.92,0.22,0.18) α1（约 #EB382E）。</summary>
        public static readonly Color HintRed = new Color(0.92f, 0.22f, 0.18f, 1f);

        /// <summary>产品账号/游客规则是否生效：真实 Player 恒 true；Editor 宿主默认 false（仅新自检显式打开）。</summary>
        public static bool Active { get { return SaveRoot.ProfileModeActive; } }

        /// <summary>产品身份是否已登录账号（只看落盘身份，不看瞬态云在线/令牌）。</summary>
        public static bool LoggedIn { get { return AccountIdentityStore.IsLoggedIn; } }

        /// <summary>主菜单左竖 Social 是否可见可用（Editor 旧行为恒 true，Player 游客 false / 账号 true）。</summary>
        public static bool SocialVisible { get { return !Active || AccountIdentityStore.IsLoggedIn; } }

        /// <summary>聊天入口（气泡/圆图标）是否允许显示与点击；发送/打开各入口同用这一条。</summary>
        public static bool ChatAllowed { get { return !Active || AccountIdentityStore.IsLoggedIn; } }

        /// <summary>聊天图标在账号态是否常驻（零未读也露圆图标，关窗后恢复）。</summary>
        public static bool ChatAlwaysVisibleForAccount { get { return Active && AccountIdentityStore.IsLoggedIn; } }

        /// <summary>账户页常驻连接提示：仅账号态「已连接服务器」，其余（游客）「未连接服务器」。</summary>
        public static string ConnectionHint
        {
            get { return AccountIdentityStore.IsLoggedIn ? HintOnline : HintOffline; }
        }
    }
}
