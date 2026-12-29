// SettingsWindow.AccountGuestUi.cs — 会话462 · 账号/离线游客产品 UI 的附加 partial（不往 7720 行主文件塞大段新代码）
//
// 内容：
//   · 安卓离线版式常驻红字短句：写入账号页原版 errorMessage 行（#EB382E = RGBA 0.92,0.22,0.18,1）：
//       账号态「已连接服务器」/ 游客「未连接服务器」。主文件 RefreshAccount 里原来无条件清空红行那一步改调本类 ApplyAccountConnectionHint。
//   · 登录窗「游客模式」按钮：原版离线 PC 在登录钮正上方克隆一颗（同宽同高、上移 1.55×行高）；D4 代码自绘窗照同一几何/文案新建，
//     仅账号态可退出回本地游客档；游客点击只提示「当前已是游客模式」，保持游客。
//   · 仅在 AccountGuestPolicy.Active（真实 Player；或新自检显式 ForceProductProfilesForTest）生效；Editor 旧宿主保持旧版式不被连带打断。
//
// 🔶 自己设计（非原版）：按钮在 D4 的自绘设置窗里的节点实现；几何/文案/语义照 E:/warpforge ServerLinkProbe.EnsureGuestButton。
using System;
using UnityEngine;

namespace CardPresentation
{
    public partial class SettingsWindow
    {
        public const string GuestModeButtonName = "WFGuestModeBtn";
        public const string GuestModeButtonText = "游客模式";
        Transform _wfGuestModeBtn;

        /// <summary>真实 Player（或强制测试）下：两态常驻红字短句写入原版红 errorMessage 行（清错后立即写状态）。</summary>
        void ApplyAccountConnectionHint()
        {
            if (_acError == null) return;
            _acError.SetColor(AccountGuestPolicy.HintRed);
            // 会话469：正常两态仍是原版红字短句；仅云会话失效/重连中换成更明确的状态（登录过期需重登 / 网络不稳定重连中）。
            ShowAccountErrorText(AccountSessionController.UiConnectionHint);
        }

        /// <summary>供探针/自检读当前账号页常驻/临时行文本。</summary>
        public string AccountStatusLineText { get { return _acError != null ? _acError.Text : null; } }

        /// <summary>登录窗游客模式钮（Editor 旧行为未建 ⇒ null）。</summary>
        public Transform GuestModeButtonNode { get { return _wfGuestModeBtn; } }

        /// <summary>在 BuildLoginWindow 建完 Login Button 后调用：登录钮正上方 1.55×行高、同宽同高、文字「游客模式」。</summary>
        void BuildAccountGuestModeButton(Transform lw)
        {
            _wfGuestModeBtn = null;
            if (lw == null || !AccountGuestPolicy.Active) return;
            try
            {
                float h = LwBtnB - LwBtnT;
                float dy = h * 1.55f;
                float x1 = LwBtnL, x2 = LwBtnR, y1 = LwBtnT - dy, y2 = LwBtnB - dy;
                var n = Node(lw, GuestModeButtonName, x1, y1, x2, y2);
                var bg = Rect(n, "bg", x1, y1, x2, y2, ArtButton, QLwContent, BtnGreen, true);
                var lb = Text(n, "Button Text", GuestModeButtonText, AcBtnText[6].x1, AcBtnText[6].x2,
                              AcBtnText[6].y1 - dy, AcBtnText[6].y2 - dy, LwBtnFontPx, Color.white, QLwText,
                              null, 0f, 12f, 40f, 12f);
                Hit(n, "Hit", x1, y1, x2, y2, QLwHit, AccountGuestModeClicked, bg, ArtButton);
                _wfGuestModeBtn = n;
                Debug.Log("[Settings][Account] 登录窗已建「游客模式」钮：" + GuestModeButtonName + " 同登录钮宽高、上移 " + dy.ToString("0.##") + "px（几何照原版离线 PC）");
            }
            catch (Exception e)
            {
                _wfGuestModeBtn = null;
                Debug.LogWarning("[Settings][Account] 建「游客模式」钮异常：" + e.GetType().Name + " " + e.Message);
            }
        }

        /// <summary>游客模式钮点击：账号态 = 退出登录回游客档（提交身份+受控重启）；已是游客只提示不操作。</summary>
        void AccountGuestModeClicked()
        {
            if (!AccountIdentityStore.IsLoggedIn)
            {
                try { MessageToast.Show("当前已是游客模式", false); } catch { }
                Debug.Log("[Settings][Account] 游客模式钮：当前已是游客模式（不切档）");
                return;
            }
            Debug.Log("[Settings][Account] 游客模式钮：退出账号 → 回离线游客档");
            AccountLogout();
        }
    }
}
