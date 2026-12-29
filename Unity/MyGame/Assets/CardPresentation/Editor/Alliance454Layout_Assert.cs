// Alliance454Layout_Assert.cs — 会话454：真实 Player UI E2E 暴露的联盟「加入」页 P0 缺陷回归锁。
//
// ============================ 锁的是哪两件事 ============================
//  ① **排版**（`Shell/AllianceSearchTab.cs` 的 `ApplyJoinLayout`）：待处理邀请显示时，`Open Alliances`（Title + Viewport + 行）
//     必须整体排在邀请列表下方（原版 `List Area` VLG spacing 25 / 邀请行高 110 / 行距 10 / Title 45 / 邀请区 VLG spacing 15 的推导，见生产注释）；
//     无邀请时逐值回到现行位置（Title 顶 277.29 · Viewport 337.29→1079.77）。
//     🆕 第二轮：Title 是普通子节点（父根底固定 ⇒ 根中心只走 d/2），必须单独断言 **Title 节点实际 y + 实测渲染墨迹框**，
//        不能只断言 Open 根矩形 —— 否则「根对了、标题只走一半」会漏过（第一轮真机就是这样）。
//     🆕 第二轮：行尾三颗按钮按原版 RectTransform 真值锁矩形（含位置/宽高/命中区），并锁 Image tint、TMP 字号档、表头/数值/评级图标
//        实测矩形与按钮矩形不相交。
//     🧨 改坏法：把 `FillInvitations` 里的 `ApplyJoinLayout` 调用删掉 / 让公开区顶边恒 277.29 ⇒ S1/S2 红（两区相交）。
//  ② **命中优先级**（`PointerLayer.HitButton`：同渲染队列同 z ⇒ 后兄弟在上）：
//     行尾 `Join` / `Reject` / `Generic UI Button` 的 `Hit` 必须赢过整行 `InfoHit`；点行内非按钮区仍由 `InfoHit` 打开详情。
//     🧨 改坏法：把 `BuildInvitationRow` / `BuildAllianceListRow` 的 `Hit(row,"InfoHit",…)` 挪回函数末尾 ⇒ 按钮中心的赢家变 `InfoHit` ⇒ S0/S1/S2 红。
//  ③ S3 是 🔶 自设计的溢出兜底（n ≥ 5）：邀请列封顶 470 高（4 整行）+ 视口 807.29 起公开区；只锁「不越界 / 不裁掉整行」，不冒充原版。
//
// 口径：自建 `SocialWindow.Create(null)` 自拆，写盘只落 `SaveCenter.OverrideRoot` 临时根；只读静态投影/节点几何，**不调用**生产写操作
// （占位点击临时换 `WindowButton.onClick` 计数后还原；只有 InfoHit 那一下用真回调打开详情，再 `ShowJoin()` 退回列表）。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEngine;

public static class Alliance454Layout_Assert
{
    static readonly CheckSink _sink = new CheckSink("[ALLY454] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void Near(float got, float want, float tol, string msg) { MenuCheck.Near(_sink, got, want, tol, msg); }

    // 原版 prefab 真值（期望值写死在这儿，⛔ 不读实现私有常量 = 不自证）
    const float TitleTop0 = 277.29f, VpTop0 = 337.29f, VpBot = 1079.77f, ListTop = 312.29f;
    const float VpDx = 360.99f, VpX2 = 1874.90f, VpDy = 60f, TitleH = 45f;
    const float Tol = 0.08f;

    // ---- 🆕 会话454 第二轮：行尾三颗按钮的原版 RectTransform / Image / Button Text 真值 ----
    // 判据 = `d:/2/tools/assetripper_out/ExportedProject/Assets/Social Submenu Variant.prefab` 实读：
    //   邀请 Join   GO1833703512093738：anchor(0.5,0.5) pivot(0.5,0.5) anchoredPosition(393.8, 2.0380583) sizeDelta(200,57)
    //   邀请 Reject GO1719342369648492：同锚枢 … anchoredPosition(603.8, 2.8) sizeDelta(200,57)
    //   公开 Generic GO1208575754630950：同锚枢 … anchoredPosition(558, 0) sizeDelta(245,67.6421)
    //   Image：Join/公开 m_Color(1,.4739555,.0990566,1)；Reject m_Color(1,.18341334,.09803921,1)；
    //          Join/Reject m_Type=1(Sliced, 40K_button 九宫234,46,234,46)；公开 m_Type=0(Simple)+m_PreserveAspect=1。
    //   Button Text：三颗 TMP m_fontSizeMin12/m_fontSizeMax44/m_fontSizeBase12，折行0，Center/Midline；m_fontSize=邀请36.65 / 公开44。
    static readonly Color TintOrange = new Color(1f, 0.4739555f, 0.0990566f, 1f);
    static readonly Color TintReject = new Color(1f, 0.18341334f, 0.09803921f, 1f);
    const float JoinDx = 393.8f, JoinDyUp = 2.0380583f, JoinW = 200f, JoinH = 57f;
    const float RejectDx = 603.8f, RejectDyUp = 2.8f, RejectW = 200f, RejectH = 57f;
    const float OpenJoinDx = 558f, OpenJoinDyUp = 0f, OpenJoinW = 245f, OpenJoinH = 67.6421f;

    // ============================================================ 入口

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "会话454 · 联盟加入页：邀请区显示时公开区整体下移 + 行尾按钮 Hit 压过 InfoHit");

        string prevRoot = SaveCenter.OverrideRoot;
        string tmpRoot = Path.Combine(Path.GetTempPath(), "wf_s454_ally_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(tmpRoot);
        bool hadLoaded = SocialData.AllianceLoaded;
        string backupState = hadLoaded ? SocialData.AllianceExportStateForTest() : null;
        bool hadCoreLoaded = SocialOfflineStore.Loaded;
        var priorChat = new List<SocialData.ChatMessage>(SocialData.ChatMessages);
        SocialWindow own = null;
        AllianceSearchTab view = null;
        try
        {
            SaveCenter.OverrideRoot = tmpRoot;

            // ------------------------------------------------ S0 无邀请 + 目录有行：基线与「公开行按钮/整行」命中
            MenuCheck.Section(_sink, "S0 无邀请：回到现行位置（0 邀请界面不回退）· 公开行 Generic UI Button 赢过 InfoHit");
            var st0 = new SocialData.AllianceStateDto();
            st0.Current = null;
            st0.Catalog.Add(Group("wf-s454-open-a", "Open Alpha", 0, 5));
            st0.Catalog.Add(Group("wf-s454-open-b", "Open Beta", 0, 7));
            SocialData.AllianceInstallStateForTest(st0, persist: true);
            view = OpenWindow(out own, "S0 ");
            if (view != null)
            {
                view.ShowJoin();
                view.RebuildForTest();
                var invNode = Find(view.transform, "Invitations");
                var openNode = Find(view.transform, "Open Alliances");
                var vp = openNode != null ? openNode.Find("Viewport") : null;
                Tr(invNode != null && !invNode.gameObject.activeSelf, "S0① 无邀请 ⇒ `Invitations` 整颗关（原版 `SetActive(count != 0)`）");
                C(view.VisibleInvitationCountForTest, 0, "S0② 可见邀请数 = 0");
                Tr(view.InvitationListScroll == null, "S0③ 无溢出 ⇒ 不创建 🔶 邀请滚动件（`InvitationListScroll == null`；原版这一列不是滚动区）");
                Near(view.OpenTopForTest, TitleTop0, Tol, "S0④ `OpenTopForTest` = 277.29（无邀请基线）");
                float x1, y1, x2, y2;
                Tr(Box(openNode, out x1, out y1, out x2, out y2), "S0⑤ `Open Alliances` 节点量得到");
                Near(y1, TitleTop0, Tol, "S0⑤ 公开区根顶 = 277.29（未下移）");
                Near(y2, VpBot, Tol, "S0⑤ 公开区根底 = 1079.77");
                Tr(Box(vp, out x1, out y1, out x2, out y2), "S0⑥ `Open Alliances>Viewport` 量得到");
                Near(y1, VpTop0, Tol, "S0⑥ Viewport 顶 = 337.29（现行 0 邀请界面）");
                Near(y2, VpBot, Tol, "S0⑥ Viewport 底 = 1079.77");
                float s0ty1, s0ty2;
                bool s0TitleOk = CheckOpenTitle(openNode, TitleTop0, "S0⑥b", out s0ty1, out s0ty2);
                Tr(s0TitleOk && s0ty2 < VpTop0 - 1f, $"S0⑥b 无邀请基线：标题墨迹底 {s0ty2:F2} < 公开视口顶/首行顶 {VpTop0:F2}（标题独立在行上方，不压首行）");
                var oaList = vp != null ? vp.Find("List") : null;
                var entries = Direct(oaList, "Entry");
                Tr(entries.Count >= 1, "S0⑦ 公开目录有行（前提：夹具 2 个开放盟至少建出 1 行）");
                if (entries.Count >= 1)
                {
                    Tr(Box(entries[0], out x1, out y1, out x2, out y2), "S0⑦ 第一行 `Entry` 量得到");
                    Near(y1, VpTop0, Tol, "S0⑦ 首行顶 = 视口顶 337.29（Offset=0）");
                    Near(y2, VpTop0 + 110f, Tol, "S0⑦ 首行底 = 447.29（行高 110）");
                    CheckOpenRowHit(view, entries[0], "S0");
                }
            }
            DestroyOwn(ref own, ref view);

            // ------------------------------------------------ S1 1 条邀请（且同盟同时在公开目录 = 真机重叠现场）→ 动态加到 2 条 → 退回 0 条
            MenuCheck.Section(_sink, "S1 1 条待处理邀请（同桌还挂在开放目录）：两区不相交 · 邀请 Join/Reject 与公开加入都能被真实指针命中 · 点空白仍开详情");
            var st1 = new SocialData.AllianceStateDto();
            st1.Current = null;
            st1.Invited.Add(Group("wf-s454-inv-1", "ally45486127e", 1, 1));
            st1.Catalog.Add(Group("wf-s454-open-same", "ally45486127e", 0, 1));
            st1.Catalog.Add(Group("wf-s454-open-other", "Other Open", 0, 4));
            SocialData.AllianceInstallStateForTest(st1, persist: true);
            view = OpenWindow(out own, "S1 ");
            if (view != null)
            {
                view.ShowJoin();
                C(view.VisibleInvitationCountForTest, 1, "S1① 可见邀请数 = 1（`Members > 0` 过滤后）");
                var invNode = Find(view.transform, "Invitations");
                var invList = invNode != null ? invNode.Find("List") : null;
                var invRows = Direct(invList, "Invitation List Entry");
                C(invRows.Count, 1, "S1② 邀请行 = 1");
                Tr(invNode != null && invNode.gameObject.activeSelf, "S1② `Invitations` 亮着");
                var openNode = Find(view.transform, "Open Alliances");
                var vp = openNode != null ? openNode.Find("Viewport") : null;
                var oaList = vp != null ? vp.Find("List") : null;
                var entries = Direct(oaList, "Entry");
                C(entries.Count, 2, "S1③ 公开目录 = 2 行（同桌 `ally45486127e` + `Other Open`；两区不再画在同一矩形）");

                float ix1 = 0f, iy1 = 0f, ix2 = 0f, iy2 = 0f, ox1 = 0f, oy1 = 0f, ox2 = 0f, oy2 = 0f, vx1 = 0f, vy1 = 0f, vx2 = 0f, vy2 = 0f;
                if (invRows.Count == 1)
                {
                    Tr(Box(invRows[0], out ix1, out iy1, out ix2, out iy2), "S1④ 邀请行量得到");
                    Near(iy1, ListTop, Tol, "S1④ 邀请行顶 = 312.29（`InvListR.y1`，原版不变）");
                    Near(iy2, 422.29f, Tol, "S1④ 邀请行底 = 422.29（行高 110）");
                    Near(ix1, VpDx, Tol, "S1④ 邀请行左 = 360.99");
                    Near(ix2, 1865.99f, Tol, "S1④ 邀请行右 = 1865.99");
                }
                Tr(Box(openNode, out ox1, out oy1, out ox2, out oy2), "S1⑤ `Open Alliances` 根量得到");
                Near(oy1, 447.29f, Tol, "S1⑤ ★ 公开区根顶 = 邀请列表底 422.29 + 原版 VLG spacing 25 = **447.29**（旧实现恒 277.29 ⇒ 与邀请行重叠）");
                Near(oy2, VpBot, Tol, "S1⑤ 公开区根底仍 = 1079.77（被父级压到底边，不出界）");
                float ty1 = 0f, ty2 = 0f;
                bool titleOk = CheckOpenTitle(openNode, 447.29f, "S1⑥", out ty1, out ty2);
                Tr(Box(vp, out vx1, out vy1, out vx2, out vy2), "S1⑦ 公开区 `Viewport` 量得到");
                Near(vx1, VpDx, Tol, "S1⑦ Viewport 左 = 360.99");
                Near(vx2, VpX2, Tol, "S1⑦ Viewport 右 = 1874.90");
                Near(vy1, 507.29f, Tol, "S1⑦ ★ Viewport 顶 = 公开区根顶 + 60 = **507.29**");
                Near(vy2, VpBot, Tol, "S1⑦ Viewport 底 = 1079.77（高度由 742.48 压到 572.48）");
                Tr(view.OpenListScroll != null, "S1⑧ 公开列滚动区在");
                if (view.OpenListScroll != null)
                {
                    Near(view.OpenListScroll.Viewport.y1, 507.29f, Tol, "S1⑧ 滚动区自己的 Viewport 同步到 507.29（滚轮命中/夹取与画出来的视口同一份）");
                    Near(view.OpenListScroll.Viewport.y2, VpBot, Tol, "S1⑧ 滚动区视口底 = 1079.77");
                }
                if (entries.Count >= 1)
                {
                    // ⛔ 这里量的是【公开首行】，必须写进独立局部量：`ox1/oy1/ox2/oy2` 此刻还装着 S1⑤ 量到的
                    //    `Open Alliances` 根（447.29→1079.77），下面 S1⑩「区间距 25」、S1⑪「两区都在屏内（公开区 …）」读的是根。
                    //    旧写法复用 `out oy1/oy2` ⇒ 根顶被首行顶 507.29 顶掉 ⇒ S1⑩ 算成 507.29−422.29=85.00 假红、
                    //    S1⑪ 把首行底 617.29 当成公开区底（恒 ≤1079.77 的假绿）。夹具/根几何本来就对（S1⑤ 447.29 已 ✓）。
                    float fx1, fy1, fx2, fy2;
                    Tr(Box(entries[0], out fx1, out fy1, out fx2, out fy2), "S1⑨ 公开行量得到");
                    Near(fy1, 507.29f, Tol, "S1⑨ 公开首行顶 = 新视口顶 507.29（行跟着视口走，没留在 337.29）");
                    Near(fy2, 507.29f + 110f, Tol, "S1⑨ 公开首行底 = 617.29");
                }
                // 两区不相交 + 不出界（硬不变量，按量到的框算）
                Tr(iy2 < oy1 - Tol, $"S1⑩ ★ 邀请区底 {iy2:F2} < 公开区顶 {oy1:F2} ⇒ 两区不相交");
                Near(oy1 - iy2, 25f, Tol, "S1⑩ ★ 区间距 = 原版 `List Area` VLG spacing **25**");
                Tr(ix2 <= 1875f && oy2 <= VpBot + Tol && iy1 >= 0f && iy2 <= VpBot + Tol,
                   $"S1⑪ 两区都在屏内（邀请行 {iy1:F2}→{iy2:F2} · 公开区 {oy1:F2}→{oy2:F2} · 屏底 1080）");
                // 🆕 第二轮（第一轮真机漏掉的根因）：标题自己的实际 y 与实测墨迹框 —— 父根中心只走 d/2，旧实现标题只到中心 384.79。
                Tr(titleOk && ty1 > iy2 + 1f, $"S1⑪a ★ 「开放联盟：」实测墨迹顶 {ty1:F2} 在邀请行底 {iy2:F2} 之下（旧实现只随根中心下移 85px ⇒ 墨迹仍压进邀请行徽章/「全球」）");
                Tr(titleOk && ty2 < vy1 - 1f, $"S1⑪b ★ 「开放联盟：」实测墨迹底 {ty2:F2} < 公开视口顶/公开首行顶 {vy1:F2}（标题独立一行，不压公开首行）");

                if (invRows.Count == 1) CheckInvitationRowHit(view, invRows[0], "S1");
                if (entries.Count >= 1) CheckOpenRowHit(view, entries[0], "S1");

                // 点行内非按钮区（标题徽章那半）仍开详情 ⇒ `InfoHit` 没被弄丢；`ShowJoin` 退回列表
                if (invRows.Count == 1)
                {
                    var info = Wb(invRows[0].Find("InfoHit"));
                    Tr(info != null && info.onClick != null, "S1⑫ 邀请行 `InfoHit` 在、且仍接着打开详情");
                    PointClick(info, new Vector2(620f, ListTop + 55f), "S1⑫ 点邀请行非按钮区（620, 367.29）", true);
                    Tr(view.ShowingDetails, "S1⑫ 点邀请行空白处 ⇒ 真的进了只读详情（原版 HandleDisplayAlliance 那条路）");
                    view.ShowJoin();
                    Tr(!view.ShowingDetails && view.JoinAllianceView != null && view.JoinAllianceView.activeSelf, "S1⑫ `ShowJoin()` ⇒ 退回列表（后续检查仍在列表态）");
                }
                if (entries.Count >= 1)
                {
                    var e0 = Direct(Find(Find(Find(view.transform, "Open Alliances"), "Viewport"), "List"), "Entry");
                    Tr(e0.Count >= 1, "S1⑬ 回到列表后公开行仍在");
                    if (e0.Count >= 1)
                    {
                        float ex1, ey1, ex2, ey2; Box(e0[0], out ex1, out ey1, out ex2, out ey2);
                        var info = Wb(e0[0].Find("InfoHit"));
                        Tr(info != null && info.onClick != null, "S1⑬ 公开行 `InfoHit` 在、且仍接着打开详情");
                        PointClick(info, new Vector2(620f, ey1 + 55f), "S1⑬ 点公开行非按钮区（620, 行中心）", true);
                        Tr(view.ShowingDetails, "S1⑬ 点公开行空白处 ⇒ 真的进了只读详情");
                        view.ShowJoin();
                        Tr(!view.ShowingDetails, "S1⑬ `ShowJoin()` 退回列表");
                    }
                }

                // ---- 动态 1 → 2 条邀请：多个邀请同样正确（同一条生产刷新路 `RefreshFromSocialData`）
                SocialData.Invitations.Add(new SocialData.Invitation { Name = "Second Invite", Region = "English", Members = 4, MemberMax = 20, Rating = "37" });
                view.ShowJoin(); view.RefreshFromSocialData();
                invNode = Find(view.transform, "Invitations"); invList = invNode != null ? invNode.Find("List") : null;
                invRows = Direct(invList, "Invitation List Entry");
                openNode = Find(view.transform, "Open Alliances"); vp = openNode != null ? openNode.Find("Viewport") : null;
                oaList = vp != null ? vp.Find("List") : null; entries = Direct(oaList, "Entry");
                C(view.VisibleInvitationCountForTest, 2, "S1⑭ 动态追加第 2 条邀请 ⇒ 可见邀请数 = 2");
                C(invRows.Count, 2, "S1⑭ 邀请行 = 2（旧实现从不给第 2 行让位）");
                if (invRows.Count == 2)
                {
                    float a1, b1, a2, b2;
                    Tr(Box(invRows[0], out ix1, out iy1, out ix2, out iy2), "S1⑮ 邀请行[0] 量得到");
                    Tr(Box(invRows[1], out a1, out b1, out a2, out b2), "S1⑮ 邀请行[1] 量得到");
                    Near(iy1, ListTop, Tol, "S1⑮ 邀请行[0] 顶 = 312.29");
                    Near(b1, 432.29f, Tol, "S1⑮ 邀请行[1] 顶 = 432.29（步进 110 + 10 = 120，原版 `Invitations/List` VLG spacing 10）");
                    Near(iy2, 422.29f, Tol, "S1⑮ 邀请行[0] 底 = 422.29");
                    Near(b2, 542.29f, Tol, "S1⑮ 邀请行[1] 底 = 542.29");
                    Tr(iy2 < b1 - Tol, $"S1⑮ 两条邀请行自身不重叠（行0底 {iy2:F2} < 行1顶 {b1:F2}）");
                    Tr(Box(openNode, out ox1, out oy1, out ox2, out oy2), "S1⑯ 2 邀请时公开区根量得到");
                    Near(oy1, 567.29f, Tol, "S1⑯ ★ 2 条邀请 ⇒ 公开区根顶 = 542.29 + 25 = **567.29**（按 n 推导，不是写死 +170）");
                    Near(oy2, VpBot, Tol, "S1⑯ 公开区根底仍 = 1079.77");
                    float nt1 = 0f, nt2 = 0f;
                    bool nTitleOk = CheckOpenTitle(openNode, 567.29f, "S1⑯", out nt1, out nt2);
                    Tr(nTitleOk && nt1 > b2 + 1f, $"S1⑯ ★ 2 条邀请时标题墨迹顶 {nt1:F2} 在第 2 条邀请行底 {b2:F2} 之下（两条都不被标题盖住）");
                    Tr(Box(vp, out vx1, out vy1, out vx2, out vy2), "S1⑰ 2 邀请时 Viewport 量得到");
                    Near(vy1, 627.29f, Tol, "S1⑰ Viewport 顶 = 567.29 + 60 = 627.29");
                    Near(vy2, VpBot, Tol, "S1⑰ Viewport 底 = 1079.77（高度 452.48）");
                    Tr(b2 < oy1 - Tol && Mathf.Abs((oy1 - b2) - 25f) <= Tol, $"S1⑱ ★ 两区不相交且间距 25（邀请区底 {b2:F2} → 公开区顶 {oy1:F2}）");
                    if (entries.Count >= 1)
                    {
                        Tr(Box(entries[0], out ox1, out oy1, out ox2, out oy2), "S1⑱ 2 邀请时公开首行量得到");
                        Near(oy1, 627.29f, Tol, "S1⑱ 公开首行顶跟着到 627.29");
                        CheckOpenRowHit(view, entries[0], "S1·n2");
                    }
                    CheckInvitationRowHit(view, invRows[0], "S1·n2·行0");
                    CheckInvitationRowHit(view, invRows[1], "S1·n2·行1");
                }

                // ---- 动态 2 → 1 → 0：退回时恢复原位（不回退现行 0 邀请界面）
                SocialData.Invitations.RemoveAt(SocialData.Invitations.Count - 1);
                view.RefreshFromSocialData();
                Near(view.OpenTopForTest, 447.29f, Tol, "S1⑲ 2→1 条邀请 ⇒ 公开区根顶回到 447.29");
                if (Find(view.transform, "Open Alliances") is Transform o1)
                {
                    float a1, b1, a2, b2; Box(o1, out a1, out b1, out a2, out b2);
                    Near(b1, 447.29f, Tol, "S1⑲ 2→1 公开区节点实际 y1 = 447.29");
                    var v1 = o1.Find("Viewport");
                    Box(v1, out a1, out b1, out a2, out b2);
                    Near(b1, 507.29f, Tol, "S1⑲ 2→1 Viewport 顶 = 507.29；底 = 1079.77");
                    Near(b2, VpBot, Tol, "S1⑲ 2→1 Viewport 底 = 1079.77");
                }
                SocialData.Invitations.Clear();
                view.RefreshFromSocialData();
                C(view.VisibleInvitationCountForTest, 0, "S1⑳ 邀请清空 ⇒ 可见邀请数 0");
                Near(view.OpenTopForTest, TitleTop0, Tol, "S1⑳ 1→0 ⇒ 公开区根顶恢复现行基线 277.29");
                var invOff = Find(view.transform, "Invitations");
                Tr(invOff != null && !invOff.gameObject.activeSelf, "S1⑳ 邀请清空 ⇒ `Invitations` 重新关掉");
                Tr(Direct(invOff != null ? invOff.Find("List") : null, "Invitation List Entry").Count == 0, "S1⑳ 邀请清空 ⇒ 邀请行节点 0 个");
                var oBack = Find(view.transform, "Open Alliances");
                var vBack = oBack != null ? oBack.Find("Viewport") : null;
                float bx1, by1, bx2, by2;
                Tr(Box(oBack, out bx1, out by1, out bx2, out by2), "S1⑳ 恢复后公开区根量得到");
                Near(by1, TitleTop0, Tol, "S1⑳ 恢复后公开区根顶 = 277.29");
                Near(by2, VpBot, Tol, "S1⑳ 恢复后公开区根底 = 1079.77");
                Tr(Box(vBack, out bx1, out by1, out bx2, out by2), "S1⑳ 恢复后 Viewport 量得到");
                Near(by1, VpTop0, Tol, "S1⑳ ★ 恢复后 Viewport 顶 = 337.29（0 邀请现行界面逐值回来）");
                Near(by2, VpBot, Tol, "S1⑳ 恢复后 Viewport 底 = 1079.77（高度 742.48 完整回来）");
                float rt1, rt2;
                bool rTitleOk = CheckOpenTitle(oBack, TitleTop0, "S1⑳", out rt1, out rt2);
                Tr(rTitleOk && rt2 < VpTop0 - 1f, $"S1⑳ 恢复后标题墨迹底 {rt2:F2} < 公开首行顶 {VpTop0:F2}（d 回 0 ⇒ local y 回到记下的基准，不残留半程偏移）");
                if (view.OpenListScroll != null)
                {
                    Near(view.OpenListScroll.Viewport.y1, VpTop0, Tol, "S1⑳ 滚动区 Viewport 同步恢复 337.29");
                    Near(view.OpenListScroll.Offset, 0f, Tol, "S1⑳ 邀请清空后公开列偏移夹回 0");
                }
                var bEntries = Direct(vBack != null ? vBack.Find("List") : null, "Entry");
                if (bEntries.Count >= 1 && Box(bEntries[0], out bx1, out by1, out bx2, out by2))
                    Near(by1, VpTop0, Tol, "S1⑳ 恢复后公开首行顶 = 337.29（行也回来了）");
                Tr(view.InvitationListScroll == null || !view.InvitationListScroll.Enabled, "S1⑳ n≤4 未溢出的这条窗口没有启用 🔶 邀请滚动");
            }
            DestroyOwn(ref own, ref view);

            // ------------------------------------------------ S2 多条邀请（3 条）仍走原版推导；S3（7 条）只验 🔶 溢出兜底不越界
            MenuCheck.Section(_sink, "S2 3 条邀请：原版 VLG 推导逐条对表（顶 687.29 · Viewport 747.29→1079.77）");
            var st2 = new SocialData.AllianceStateDto();
            st2.Current = null;
            st2.Invited.Add(Group("wf-s454-m1", "Multi One", 1, 2));
            st2.Invited.Add(Group("wf-s454-m2", "Multi Two", 1, 3));
            st2.Invited.Add(Group("wf-s454-m3", "Multi Three", 1, 4));
            st2.Catalog.Add(Group("wf-s454-m-open", "Multi Open", 0, 6));
            SocialData.AllianceInstallStateForTest(st2, persist: true);
            view = OpenWindow(out own, "S2 ");
            if (view != null)
            {
                view.ShowJoin();
                C(view.VisibleInvitationCountForTest, 3, "S2① 可见邀请数 = 3");
                var invList = Find(Find(view.transform, "Invitations"), "List");
                var invRows = Direct(invList, "Invitation List Entry");
                C(invRows.Count, 3, "S2② 邀请行 = 3");
                float[] wantTop = { 312.29f, 432.29f, 552.29f }, wantBot = { 422.29f, 542.29f, 662.29f };
                float lastBot = 0f; bool rowsOk = invRows.Count == 3;
                for (int i = 0; i < invRows.Count && i < 3; i++)
                {
                    float x1, y1, x2, y2;
                    if (!Box(invRows[i], out x1, out y1, out x2, out y2)) { rowsOk = false; break; }
                    Near(y1, wantTop[i], Tol, $"S2③ 邀请行[{i}] 顶 = {wantTop[i]:F2}（312.29 + {i}×120）");
                    Near(y2, wantBot[i], Tol, $"S2③ 邀请行[{i}] 底 = {wantBot[i]:F2}");
                    CheckInvitationButtonGeometry(invRows[i], $"S2③b·行[{i}]");
                    if (i == 2) lastBot = y2;
                }
                if (!rowsOk) Tr(false, "S2③ 邀请行节点/矩形不齐 ⇒ 后面的公开区几何无法按 3 行核对");
                var openNode = Find(view.transform, "Open Alliances");
                var vp = openNode != null ? openNode.Find("Viewport") : null;
                float ox1, oy1, ox2, oy2, vx1, vy1, vx2, vy2;
                Tr(Box(openNode, out ox1, out oy1, out ox2, out oy2), "S2④ 3 邀请时公开区根量得到");
                Near(oy1, 687.29f, Tol, "S2④ ★ 3 条邀请 ⇒ 公开区根顶 = 662.29 + 25 = **687.29**");
                Near(oy2, VpBot, Tol, "S2④ 公开区根底 = 1079.77");
                Tr(Box(vp, out vx1, out vy1, out vx2, out vy2), "S2⑤ 3 邀请时 Viewport 量得到");
                Near(vy1, 747.29f, Tol, "S2⑤ ★ Viewport 顶 = 687.29 + 60 = **747.29**");
                Near(vy2, VpBot, Tol, "S2⑤ Viewport 底 = 1079.77（高度 332.48）");
                float s2ty1 = 0f, s2ty2 = 0f;
                bool s2TitleOk = CheckOpenTitle(openNode, 687.29f, "S2⑤b", out s2ty1, out s2ty2);
                Tr(s2TitleOk && rowsOk && s2ty1 > lastBot + Tol, $"S2⑤b ★ 3 条邀请：标题墨迹顶 {s2ty1:F2} > 第 3 条邀请行底 {lastBot:F2}（标题在三行之下）");
                Tr(s2TitleOk && s2ty2 < vy1 - 1f, $"S2⑤b ★ 标题墨迹底 {s2ty2:F2} < 公开视口顶/首行顶 {vy1:F2}");
                Tr(rowsOk && lastBot < oy1 - Tol, $"S2⑥ 三行邀请与公开区不相交（邀请区底 {lastBot:F2} < 公开区顶 {oy1:F2}）");
                Near(oy1 - lastBot, 25f, Tol, "S2⑥ 区间距 = 25");
                Tr(oy2 <= VpBot + Tol && vy1 < vy2, "S2⑥ 无越界、视口高度为正");
                var entries = Direct(vp != null ? vp.Find("List") : null, "Entry");
                Tr(entries.Count >= 1, "S2⑦ 公开目录行在新视口内建出来了");
                if (entries.Count >= 1)
                {
                    Tr(Box(entries[0], out ox1, out oy1, out ox2, out oy2), "S2⑦ 首行公开行量得到");
                    Near(oy1, 747.29f, Tol, "S2⑦ 公开首行顶 = 747.29");
                    CheckOpenRowHit(view, entries[0], "S2");
                }
                Tr(view.InvitationListScroll == null || !view.InvitationListScroll.Enabled, "S2⑧ n=3 未溢出 ⇒ 🔶 邀请滚动未启用");
            }
            DestroyOwn(ref own, ref view);

            MenuCheck.Section(_sink, "S3 🔶 溢出兜底（自设计，非原版；7 条邀请）：邀请列 4 整行 + 滚动可达 · 公开区仍完整可用 · 全部在屏内");
            var st3 = new SocialData.AllianceStateDto();
            st3.Current = null;
            st3.Catalog.Add(Group("wf-s454-of-open", "Overflow Open", 0, 3));
            SocialData.AllianceInstallStateForTest(st3, persist: true);
            view = OpenWindow(out own, "S3 ");
            if (view != null)
            {
                // 走「已在屏上的窗户收到 7 条邀请」这条动态路：故意**不**走 `ShowJoin()`，由 `RefreshFromSocialData` → `FillInvitations` 自己排版。
                // 🔴 会话469（SHELL-TEST-003）：`Rating` 不能再留空串 —— 生产投影 `SocialData.AllianceRuntime.ProjectAllianceStateToSocialData`
                //    恒写 `Rating = g.Rating.ToString()`（int 0 ⇒ "0"，非空）；空串会让 `RowTexts` 的 `Ranking Value` Label 文案为空 ⇒
                //    TMP 对空串/未生成网格的 `textBounds` 是未初始化哨兵 `k_LargePositive/NegativeVector2 = ±2.1474836e9`（局部单位），
                //    × `PxPerWorld` 108 ⇒ `NodeRectPx` 照实带出 ±231,928,200,000 px 的假矩形 ⇒ 旧断言拿它和按钮求交必「相交」= 6 条假红
                //    （S3④b·行[0..3] + S3·行0/行1），且「实测渲染矩形非退化 463856500000×463856500000」是假绿。
                //    这里给真实非空分值（137…959，三位数）：Ranking Value 真的排出墨迹，六条不相交检查才测的是东西。
                for (int i = 0; i < 7; i++)
                    SocialData.Invitations.Add(new SocialData.Invitation { Name = "Bulk Invite " + (i + 1), Region = "Global", Members = i + 1, MemberMax = 20, Rating = (137 * (i + 1)).ToString() });
                view.RefreshFromSocialData();
                C(view.VisibleInvitationCountForTest, 7, "S3① 可见邀请数 = 7");
                var invNode = Find(view.transform, "Invitations");
                var invList = invNode != null ? invNode.Find("List") : null;
                float lx1, ly1, lx2, ly2;
                Tr(Box(invList, out lx1, out ly1, out lx2, out ly2), "S3② 邀请列 `List` 量得到");
                Near(ly1, ListTop, Tol, "S3② 邀请列视口顶 = 312.29");
                Near(ly2, 782.29f, Tol, "S3② 🔶 邀请列视口底 = 782.29（封顶正好 4 整行：470 高）");
                Near(ly2 - ly1, 470f, Tol, "S3② 🔶 视口高 = 4×110 + 3×10 = 470");
                var isc = view.InvitationListScroll;
                Tr(isc != null && isc.Enabled, "S3③ 🔶 7 条邀请启用邀请列滚动件");
                if (isc != null)
                {
                    Near(isc.MaxOffset, 360f, Tol, "S3③ 可滚范围 = 内容高 830 − 视口 470 = 360（后 3 条可滚到）");
                    Near(isc.Offset, 0f, Tol, "S3③ 初次进入 Offset=0（最上面几条优先）");
                }
                var invRows = Direct(invList, "Invitation List Entry");
                C(invRows.Count, 4, "S3④ 🔶 Offset=0 时恰好建 4 条完整可见邀请行（其余在视口下方不建）");
                bool allIn = true;
                for (int i = 0; i < invRows.Count; i++)
                {
                    float x1, y1, x2, y2;
                    if (!Box(invRows[i], out x1, out y1, out x2, out y2)) { allIn = false; break; }
                    Near(y1, wantTopFor(i), Tol, $"S3④ 可见邀请行[{i}] 顶 = {wantTopFor(i):F2}");
                    Near(y2, wantBotFor(i), Tol, $"S3④ 可见邀请行[{i}] 底 = {wantBotFor(i):F2}");
                    CheckInvitationButtonGeometry(invRows[i], $"S3④b·行[{i}]");
                    if (y2 > 782.29f + Tol || y1 < ListTop - Tol) allIn = false;
                }
                Tr(allIn, "S3④ 静息态这 4 条邀请行全部落在邀请视口内（不半截裁切、不越界）");

                var openNode = Find(view.transform, "Open Alliances");
                var vp = openNode != null ? openNode.Find("Viewport") : null;
                float ox1, oy1, ox2, oy2, vx1, vy1, vx2, vy2;
                Tr(Box(openNode, out ox1, out oy1, out ox2, out oy2), "S3⑤ 溢出时公开区根量得到");
                Near(oy1, 807.29f, Tol, "S3⑤ 🔶 公开区根顶 = 782.29 + 25 = 807.29（与 n=4 的自然位置连续）");
                Near(oy2, VpBot, Tol, "S3⑤ 公开区根底 = 1079.77");
                float s3ty1 = 0f, s3ty2 = 0f;
                bool s3TitleOk = CheckOpenTitle(openNode, 807.29f, "S3⑤", out s3ty1, out s3ty2);
                Tr(Box(vp, out vx1, out vy1, out vx2, out vy2), "S3⑥ 溢出时 Viewport 量得到");
                Near(vy1, 867.29f, Tol, "S3⑥ 🔶 Viewport 顶 = 807.29 + 60 = 867.29");
                Near(vy2, VpBot, Tol, "S3⑥ Viewport 底 = 1079.77（高度 212.48）");
                Tr(s3TitleOk && s3ty1 > ly2 + 1f, $"S3⑥ 标题墨迹顶 {s3ty1:F2} 在邀请视口底 {ly2:F2} 之下（7 条邀请也不压标题）");
                Tr(s3TitleOk && s3ty2 < vy1 - 1f, $"S3⑥ 标题墨迹底 {s3ty2:F2} < 公开视口顶/首行顶 {vy1:F2}（标题独立一行，不压公开首行）");
                Tr(ly2 < oy1 - Tol && oy2 <= VpBot + Tol && vy2 <= VpBot + Tol && oy1 < vy1 && vy1 < vy2, "S3⑦ 邀请视口、公开区均在屏内且互不重叠（邀请视口底 < 公开区顶 < 公开视口顶 < 视口底）");
                var entries = Direct(vp != null ? vp.Find("List") : null, "Entry");
                Tr(entries.Count >= 1, "S3⑧ 公开目录在新视口里建出了行");
                if (entries.Count >= 1)
                {
                    Tr(Box(entries[0], out ox1, out oy1, out ox2, out oy2), "S3⑧ 公开首行量得到");
                    Near(oy1, 867.29f, Tol, "S3⑧ 公开首行顶 = 867.29");
                    Near(oy2, 867.29f + 110f, Tol, "S3⑧ 公开首行底 = 977.29（视口底 1079.77，第一行完整可见）");
                    CheckOpenRowHit(view, entries[0], "S3");
                }
                if (invRows.Count >= 1) CheckInvitationRowHit(view, invRows[0], "S3·行0");
                if (invRows.Count >= 2) CheckInvitationRowHit(view, invRows[1], "S3·行1");
            }
            DestroyOwn(ref own, ref view);
        }
        catch (Exception e)
        {
            Tr(false, "断言段抛异常（后面的条目没跑完）：" + e);
        }
        finally
        {
            try { DestroyOwn(ref own, ref view); } catch (Exception) { }
            try
            {
                if (!hadCoreLoaded) SocialOfflineStore.ResetForTest();
                else { SocialData.ChatMessages.Clear(); SocialData.ChatMessages.AddRange(priorChat); }
            }
            catch (Exception) { }
            try
            {
                if (hadLoaded) SocialData.AllianceImportStateForTest(backupState);
                else SocialData.ResetAllianceOfflineForTest();
            }
            catch (Exception) { }
            SaveCenter.OverrideRoot = prevRoot;
            try { if (Directory.Exists(tmpRoot)) Directory.Delete(tmpRoot, true); } catch (Exception) { }
            Debug.Log(_sink.P + "=== ALLY454 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败 ===");
        }
    }

    // ============================================================ 命中与点击

    /// <summary>邀请行：`Join` 与 `Reject` 两颗都必须赢过整行 `InfoHit`，真实指针点下去派发到各自按钮（探针替换 onClick，不触发云端写操作）。</summary>
    static void CheckInvitationRowHit(AllianceSearchTab view, Transform row, string tag)
    {
        Tr(row != null, tag + "：邀请行在");
        if (row == null) return;
        CheckInvitationButtonGeometry(row, tag);          // 🆕 第二轮：先锁原版矩形/tint/字号/表头不相交（在指针探针之前，Tint 未被悬停/按压态干扰）
        var joinNode = row.Find("Join");
        var rejectNode = row.Find("Reject");
        var joinHit = joinNode != null ? joinNode.Find("Hit") : null;
        var rejectHit = rejectNode != null ? rejectNode.Find("Hit") : null;
        var joinWb = Wb(joinHit); var rejectWb = Wb(rejectHit); var infoWb = Wb(row.Find("InfoHit"));
        Tr(joinWb != null && joinWb.onClick != null, tag + "：邀请行 `Join/Hit` 挂着 WindowButton + onClick");
        Tr(rejectWb != null && rejectWb.onClick != null, tag + "：邀请行 `Reject/Hit`（文案 Dismiss）挂着 WindowButton + onClick");
        Tr(infoWb != null, tag + "：邀请行整行 `InfoHit` 在");
        Tr(joinWb != null && joinWb.Interactable, tag + "：邀请行 `Join` 可交互（成员 5<20 / 未满员）");
        Tr(rejectWb != null && rejectWb.Interactable, tag + "：邀请行 `Reject` 可交互");

        Vector2 p;
        if (WinnerIs(joinWb, out p)) ProbeClick(joinWb, p, tag + "·邀请Join");
        else Tr(false, tag + "·邀请Join：按钮中心命中的不是 `Join/Hit` ⇒ 真鼠标点下去不会派发接受邀请");
        Tr(!view.ShowingDetails, tag + "·邀请了 Join 命中区中心被按钮自己吃掉 ⇒ 没有误开详情（ShowingDetails=false）");

        if (WinnerIs(rejectWb, out p)) ProbeClick(rejectWb, p, tag + "·邀请Reject");
        else Tr(false, tag + "·邀请Reject：按钮中心命中的不是 `Reject/Hit` ⇒ 真鼠标点下去不会派发拒绝邀请");
        Tr(!view.ShowingDetails, tag + "·邀请了 Reject 命中区中心被按钮自己吃掉 ⇒ 没有误开详情");

        Tr(joinWb != null && rejectWb != null && joinWb != rejectWb && joinWb != infoWb && rejectWb != infoWb, tag + "：Join / Reject / InfoHit 是三颗不同的按钮（没有共用同一个 WindowButton）");
    }

    /// <summary>公开目录行：行尾 `Generic UI Button/Hit` 必须赢过整行 `InfoHit`。</summary>
    static void CheckOpenRowHit(AllianceSearchTab view, Transform row, string tag)
    {
        Tr(row != null, tag + "：公开行在");
        if (row == null) return;
        CheckOpenRowButtonGeometry(row, tag);             // 🆕 第二轮：公开 Generic 原版 245×67.6421 Simple+preserveAspect · tint/字号 · 表头不相交
        var btn = row.Find("Generic UI Button");
        var hit = btn != null ? btn.Find("Hit") : null;
        var wb = Wb(hit); var infoWb = Wb(row.Find("InfoHit"));
        Tr(wb != null && wb.onClick != null, tag + "：公开行 `Generic UI Button/Hit` 挂着 WindowButton + onClick（→ AllianceJoinOpen）");
        Tr(infoWb != null, tag + "：公开行整行 `InfoHit` 在");
        Tr(wb != null && wb.Interactable, tag + "：公开行 `Generic UI Button` 可交互（Privacy=Open · 未满员）");
        Vector2 p;
        if (WinnerIs(wb, out p)) ProbeClick(wb, p, tag + "·公开加入");
        else Tr(false, tag + "·公开加入：按钮中心命中的不是 `Generic UI Button/Hit`（多半又被整行 InfoHit 抢走）⇒ 真鼠标点下去不会派发 alliance.join");
        Tr(!view.ShowingDetails, tag + "·公开行 Generic UI Button 中心被按钮自己吃掉 ⇒ 没有误开详情");
        Tr(wb != null && infoWb != null && wb != infoWb, tag + "：公开行的按钮与整行 InfoHit 是两颗不同的按钮");
    }

    // ============================================================ 🆕 会话454 第二轮：行尾按钮原版几何 / tint / 字号 / 与表头不相交

    /// <summary>邀请行尾 `Join` / `Reject`：按原版 `RectTransform` 真值锁矩形 + 命中区 + tint + 字号档，并锁右半文字不被按钮压住。</summary>
    static void CheckInvitationButtonGeometry(Transform row, string tag)
    {
        float rx1, ry1, rx2, ry2;
        if (!Box(row, out rx1, out ry1, out rx2, out ry2)) { Tr(false, tag + "：邀请行矩形量不到，无法核对行尾按钮"); return; }
        float rcx = (rx1 + rx2) * 0.5f, rcy = (ry1 + ry2) * 0.5f;
        var join = row.Find("Join");
        var reject = row.Find("Reject");
        Tr(join != null, tag + "：邀请行 `Join` 节点在");
        Tr(reject != null, tag + "：邀请行 `Reject`（Dismiss）节点在");
        float jx1 = 0f, jy1 = 0f, jx2 = 0f, jy2 = 0f, kx1 = 0f, ky1 = 0f, kx2 = 0f, ky2 = 0f;
        bool jok = join != null && Box(join, out jx1, out jy1, out jx2, out jy2);
        bool kok = reject != null && Box(reject, out kx1, out ky1, out kx2, out ky2);
        Tr(jok, tag + "：`Join` 矩形量得到");
        Tr(kok, tag + "：`Reject` 矩形量得到");
        if (jok)
        {
            float ecx = rcx + JoinDx, ecy = rcy - JoinDyUp;
            float ex1 = ecx - JoinW * 0.5f, ex2 = ecx + JoinW * 0.5f, ey1 = ecy - JoinH * 0.5f, ey2 = ecy + JoinH * 0.5f;
            Near(jx1, ex1, Tol, $"{tag}·Join 左 = 行心 {rcx:F2} + 原版 anchoredPosition.x 393.8 − 100 = {ex1:F2}（原版绝对 1407.29；旧实现画在 1046.30 压住 Members）");
            Near(jx2, ex2, Tol, $"{tag}·Join 右 = {ex2:F2}（原版绝对 1607.29）");
            Near(jy1, ey1, Tol, $"{tag}·Join 顶 = 行心 {rcy:F2} − anchoredPosition.y 2.0380583 − 28.5 = {ey1:F2}（原版绝对 336.75 + 行步进）");
            Near(jy2, ey2, Tol, $"{tag}·Join 底 = {ey2:F2}");
            Near(jx2 - jx1, JoinW, Tol, tag + "·Join 宽 = 原版 sizeDelta.x 200");
            Near(jy2 - jy1, JoinH, Tol, tag + "·Join 高 = 原版 sizeDelta.y 57");
            CheckHitQuadMatches(join, ex1, ey1, ex2, ey2, tag + "·Join");
            CheckButtonTint(join, tag + "·Join", TintOrange, true);
            CheckButtonText(join, tag + "·Join");
        }
        if (kok)
        {
            float ecx = rcx + RejectDx, ecy = rcy - RejectDyUp;
            float ex1 = ecx - RejectW * 0.5f, ex2 = ecx + RejectW * 0.5f, ey1 = ecy - RejectH * 0.5f, ey2 = ecy + RejectH * 0.5f;
            Near(kx1, ex1, Tol, $"{tag}·Reject 左 = 行心 {rcx:F2} + 原版 anchoredPosition.x 603.8 − 100 = {ex1:F2}（原版绝对 1617.29；旧实现画在 1256.30 压住 Ranking）");
            Near(kx2, ex2, Tol, $"{tag}·Reject 右 = {ex2:F2}（原版绝对 1817.29）");
            Near(ky1, ey1, Tol, $"{tag}·Reject 顶 = 行心 {rcy:F2} − anchoredPosition.y 2.8 − 28.5 = {ey1:F2}（原版绝对 335.99 + 行步进）");
            Near(ky2, ey2, Tol, $"{tag}·Reject 底 = {ey2:F2}");
            Near(kx2 - kx1, RejectW, Tol, tag + "·Reject 宽 = 原版 sizeDelta.x 200");
            Near(ky2 - ky1, RejectH, Tol, tag + "·Reject 高 = 原版 sizeDelta.y 57");
            CheckHitQuadMatches(reject, ex1, ey1, ex2, ey2, tag + "·Reject");
            CheckButtonTint(reject, tag + "·Reject", TintReject, true);
            CheckButtonText(reject, tag + "·Reject");
        }
        if (jok && kok)
        {
            Tr(jx2 < kx1 - 9f, $"{tag}：Join 右沿 {jx2:F2} < Reject 左沿 {kx1:F2}（原版两颗相隔 10px，互不重叠）");
            Tr(jy1 < ry2 && jy2 > ry1 && jx1 > rx1 && jx2 < rx2 && ky1 < ry2 && ky2 > ry1 && kx1 > rx1 && kx2 < rx2,
               $"{tag}：两颗按钮都在行矩形 {rx1:F0}..{rx2:F0}×{ry1:F2}..{ry2:F2} 内");
            CheckTextsClearOfButton(row, jx1, jy1, jx2, jy2, tag);   // Join 是最左的按钮；Reject 比它更右 ⇒ 与 Join 不相交即与两颗都不相交
        }
    }

    /// <summary>公开目录行尾 `Generic UI Button`：原版 245×67.6421 · anchoredPosition(558,0) · Simple+preserveAspect · 橙色 · 字号44档。</summary>
    static void CheckOpenRowButtonGeometry(Transform row, string tag)
    {
        float rx1, ry1, rx2, ry2;
        if (!Box(row, out rx1, out ry1, out rx2, out ry2)) { Tr(false, tag + "：公开行矩形量不到，无法核对行尾按钮"); return; }
        float rcx = (rx1 + rx2) * 0.5f, rcy = (ry1 + ry2) * 0.5f;
        var btn = row.Find("Generic UI Button");
        Tr(btn != null, tag + "：公开行 `Generic UI Button` 节点在");
        float bx1 = 0f, by1 = 0f, bx2 = 0f, by2 = 0f;
        bool bok = btn != null && Box(btn, out bx1, out by1, out bx2, out by2);
        Tr(bok, tag + "：公开行 `Generic UI Button` 矩形量得到");
        if (!bok) return;
        float ecx = rcx + OpenJoinDx, ecy = rcy - OpenJoinDyUp;
        float ex1 = ecx - OpenJoinW * 0.5f, ex2 = ecx + OpenJoinW * 0.5f, ey1 = ecy - OpenJoinH * 0.5f, ey2 = ecy + OpenJoinH * 0.5f;
        Near(bx1, ex1, Tol, $"{tag}·公开 Generic 左 = 行心 {rcx:F2} + 原版 anchoredPosition.x 558 − 122.5 = {ex1:F2}（原版绝对 1548.99；旧实现画在 1188 压住 Ranking）");
        Near(bx2, ex2, Tol, $"{tag}·公开 Generic 右 = {ex2:F2}（原版绝对 1793.99）");
        Near(by1, ey1, Tol, $"{tag}·公开 Generic 顶 = 行心 {rcy:F2} − 原版 anchoredPosition.y 0 − 33.82105 = {ey1:F2}（基线行绝对 358.47）");
        Near(by2, ey2, Tol, $"{tag}·公开 Generic 底 = {ey2:F2}（基线行绝对 426.11）");
        Near(bx2 - bx1, OpenJoinW, Tol, tag + "·公开 Generic 宽 = 原版 sizeDelta.x 245");
        Near(by2 - by1, OpenJoinH, Tol, tag + "·公开 Generic 高 = 原版 sizeDelta.y 67.6421");
        CheckHitQuadMatches(btn, ex1, ey1, ex2, ey2, tag + "·公开 Generic");
        CheckButtonTint(btn, tag + "·公开 Generic", TintOrange, false);
        CheckButtonText(btn, tag + "·公开 Generic");
        Tr(bx1 > rx1 && bx2 < rx2 && by1 > ry1 && by2 < ry2, $"{tag}：公开 Generic 在行矩形 {rx1:F0}..{rx2:F0}×{ry1:F2}..{ry2:F2} 内（按钮靠右）");
        CheckTextsClearOfButton(row, bx1, by1, bx2, by2, tag);
    }

    /// <summary>命中的那块透明 quad = 原版 `RectTransform` 整框（位置/宽高），真机点击坐标就由它决定。</summary>
    static void CheckHitQuadMatches(Transform btn, float ex1, float ey1, float ex2, float ey2, string tag)
    {
        var hit = btn != null ? btn.Find("Hit") : null;
        var wb = Wb(hit);
        Tr(wb != null, tag + "：`Hit` 挂着 WindowButton");
        var q = PointerLayer.HitQuadForTest(wb);
        float x1 = 0f, y1 = 0f, x2 = 0f, y2 = 0f;
        bool ok = q != null && MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2);
        Tr(ok, tag + "：命中 quad 量得到");
        if (!ok) return;
        Near(x1, ex1, Tol, tag + " 命中区左 = " + ex1.ToString("F2"));
        Near(y1, ey1, Tol, tag + " 命中区顶 = " + ey1.ToString("F2"));
        Near(x2, ex2, Tol, tag + " 命中区右 = " + ex2.ToString("F2"));
        Near(y2, ey2, Tol, tag + " 命中区底 = " + ey2.ToString("F2"));
    }

    /// <summary>Image tint：原版 `Image.m_Color`；邀请 Join/Reject 是九宫（≥2 块），公开 Generic 是 Simple 单块 + preserveAspect。</summary>
    static void CheckButtonTint(Transform btn, string tag, Color want, bool expectNine)
    {
        var bg = btn != null ? btn.Find("Bg") : null;
        Tr(bg != null, tag + "：底图 `Bg` 在");
        if (bg == null) return;
        var qs = bg.GetComponentsInChildren<ImageQuad>(true);
        Tr(qs != null && qs.Length > 0, tag + "：底图 ImageQuad 在");
        if (qs == null || qs.Length == 0) return;
        if (expectNine)
        {
            Tr(qs.Length >= 2, tag + "：原版 `m_Type=Sliced` ⇒ 九宫底图（实得 " + qs.Length + " 块）");
        }
        else
        {
            Tr(qs.Length == 1, tag + "：原版 `m_Type=Simple` ⇒ 单块底图（不是九宫；实得 " + qs.Length + " 块）");
            float bx1, by1, bx2, by2, qx1, qy1, qx2, qy2;
            if (Box(btn, out bx1, out by1, out bx2, out by2) && qs[0] != null && MenuDraw.QuadRectPx(qs[0], out qx1, out qy1, out qx2, out qy2))
            {
                Tr(qx1 >= bx1 - 0.15f && qx2 <= bx2 + 0.15f && qy1 >= by1 - 0.15f && qy2 <= by2 + 0.15f,
                   $"{tag}：preserveAspect 画出来的画面 ({qx1:F2},{qy1:F2})-({qx2:F2},{qy2:F2}) 完整内接于布局框 ({bx1:F2},{by1:F2})-({bx2:F2},{by2:F2})");
                var tex = qs[0].Texture;
                if (tex != null && qy2 > qy1 + 0.01f)
                    Near((qx2 - qx1) / (qy2 - qy1), (float)tex.width / Mathf.Max(1, tex.height), 0.03f,
                         tag + "：绘制宽高比 = 贴图 40K_button 原比（preserveAspect 保比例，不拉扁）");
            }
            else Tr(false, tag + "：Simple 底图的实际绘制矩形量不到");
        }
        bool all = true; Color got = Color.clear;
        for (int i = 0; i < qs.Length; i++)
        {
            if (qs[i] == null) { all = false; continue; }
            got = qs[i].Tint;
            if (!ColorNear(got, want, 0.004f)) all = false;
        }
        Tr(all, $"{tag}：Image tint = 原版 m_Color ({want.r:F4},{want.g:F4},{want.b:F4},{want.a:F2})（实得 {got.r:F4},{got.g:F4},{got.b:F4},{got.a:F2}；Reject 旧代码漏 tint ⇒ 落灰）");
    }

    /// <summary>Button Text 的原版 TMP 自适应档：min 12 / max 44 / base 12（画布 px；邀请 36.65 与公开 44 都落这一档）。
    /// <para>🔴 **读口口径（会话469 · SHELL-TEST-003 定性）**：`Label.FontSizeMin/Max/Base` 回的是 D4 世界档 TMP 的
    /// **内部 fontSize 单位**（`TmpFont.EmPerFontSize = 0.1` em/fontSize × `PxPerWorld = 108` px/世界单位 ⇒ ×10.8 才是设计 px），
    /// 不是原版 prefab 的 `m_fontSizeMin/Max/Base` 那个画布 px。实测原始 1.11 / 4.07 / 1.11 折回 = 12.0 / 44.0 / 12.0 px，
    /// 与 `RowButton(..., fontPx, autoMaxPx: 44f, autoBasePx: 12f)` → `Label.SetAutoFitBox(minPx 12, maxPx 44, basePx 12)`
    /// 写进去的原版真值一致（`SetAutoFitBox` 的 max = cur×maxPx/nomPx、nomPx = cur×0.1×108）。</para>
    /// <para>⛔ 不把期望改成 1.11/4.07：那会把实现内部尺子写进判据、真改坏字号也未必察觉；用实例口
    /// `FontSizeToPxNow(x, ActualFace)` 折回设计 px 再与原版 12/44/12 比（同既有断言 B108 `FontSizeToPxNow(…FontSizeMin…)`、
    /// B121 `FontSizeToPxNow(FontSizeBase…)` 的口径）。语义与容差 0.05 px 一个字没放宽。</para></summary>
    static void CheckButtonText(Transform btn, string tag)
    {
        var t = btn != null ? btn.Find("Button Text") : null;
        Tr(t != null, tag + "：`Button Text` 在");
        var lb = t != null ? t.GetComponent<Label>() : null;
        Tr(lb != null, tag + "：`Button Text` 挂着 Label");
        if (lb == null) return;
        float rawMin = lb.FontSizeMin, rawMax = lb.FontSizeMax, rawBase = lb.FontSizeBase;
        float minPx = lb.FontSizeToPxNow(rawMin, lb.ActualFace);
        float maxPx = lb.FontSizeToPxNow(rawMax, lb.ActualFace);
        float basePx = lb.FontSizeToPxNow(rawBase, lb.ActualFace);
        Near(minPx, 12f, 0.05f, tag + "：TMP `m_fontSizeMin` = 12 px（内部 fontSize " + rawMin.ToString("R") + " 单位折设计 px = " + minPx.ToString("F2") + "）");
        Near(maxPx, 44f, 0.05f, tag + "：TMP `m_fontSizeMax` = 44 px（内部 fontSize " + rawMax.ToString("R") + " 单位折设计 px = " + maxPx.ToString("F2") + "）");
        Near(basePx, 12f, 0.05f, tag + "：TMP `m_fontSizeBase` = 12 px（自适应二分起点；内部 fontSize " + rawBase.ToString("R") + " 单位折设计 px = " + basePx.ToString("F2") + "）");
    }

    static bool ColorNear(Color a, Color b, float eps)
    {
        return Mathf.Abs(a.r - b.r) <= eps && Mathf.Abs(a.g - b.g) <= eps && Mathf.Abs(a.b - b.b) <= eps && Mathf.Abs(a.a - b.a) <= eps;
    }

    /// <summary>量到的「真实墨迹框」与 TMP 未初始化哨兵的坐标量级分界（画布 px）。
    /// TMP 对空串/未生成网格给 `k_LargePositive/NegativeVector2 = ±2.1474836e9`（局部单位）；
    /// `NodeRectPx` 的 TMP 路径乘 `PxPerWorld = 108` ⇒ 实测 ±231,928,200,000 px（2.319282e11）。
    /// 画布只有 1920×1080，合法墨迹到不了 1e8 px ⇒ 只用来识别哨兵，⛔ 不把哨兵当真实矩形去求交。</summary>
    const float InkSentinelPx = 1e8f;

    static bool InkIsSentinel(float x1, float y1, float x2, float y2)
    {
        return Mathf.Max(Mathf.Max(Mathf.Abs(x1), Mathf.Abs(y1)), Mathf.Max(Mathf.Abs(x2), Mathf.Abs(y2))) > InkSentinelPx;
    }

    /// <summary>🆕 第二轮核心回归：行里的文字/图标**实测渲染矩形**（`MenuCheck.NodeRectPx` · LabelNode 口径）不得与按钮矩形相交。
    /// 调用的按钮必须是该行最左的按钮（邀请行 Join / 公开行 Generic）；其余按钮在它右边且互不重叠 ⇒ 一并覆盖。
    /// <para>🔴 会话469（SHELL-TEST-003）：空串 Label 没有字形墨迹，TMP 对它给未初始化 `textBounds` 哨兵 ±2.147e9 局部单位
    /// （×108 ⇒ ±231,928,200,000 px）。`SelfCheckTextMetrics.RenderedRect` / `NodeRectPx` 的契约是照实带出、哨兵由调用方自理
    /// （见其文件头「空串时 textBounds 是 TMP 的哨兵 ⇒ 那是量法没生效」）。旧断言把哨兵框当真实墨迹：
    /// 「非退化 463856500000×463856500000」是假绿、随后与按钮求交必相交 ⇒ 6 条假红。现在分三档：
    /// ① 空文案（生产 `RowTexts` 对空 rating 就画一个空 Label，与原版 TMP 空串一样什么都不画）⇒ 无墨迹，不参与几何相交；
    /// ② 非空文案却量到哨兵 ⇒ 真·没排出来，显式报红（不静默放过）；
    /// ③ 正常墨迹 ⇒ 仍要求非退化 + 不与按钮相交，语义/阈一个字不放宽。</para></summary>
    static void CheckTextsClearOfButton(Transform row, float bx1, float by1, float bx2, float by2, string tag)
    {
        string[] names = { "Members Header", "Member Count", "Ranking Header", "Ranking Value", "Icon", "Title", "Region" };
        int measured = 0;
        for (int i = 0; i < names.Length; i++)
        {
            var t = row != null ? row.Find(names[i]) : null;
            Tr(t != null, tag + "：行内 `" + names[i] + "` 节点在");
            if (t == null) continue;
            float x1 = 0f, y1 = 0f, x2 = 0f, y2 = 0f;
            bool ok = MenuCheck.NodeRectPx(t, MenuCheck.RectCenterMode.LabelNode, out x1, out y1, out x2, out y2);
            Tr(ok, $"{tag}：`{names[i]}` 实测渲染矩形量得到");
            if (!ok) continue;
            var lb = t.GetComponentInChildren<Label>(true);
            if (lb != null && string.IsNullOrEmpty(lb.Text))
            {
                // 空串 = 没有可画的字形 ⇒ 不可能压住按钮。不把它算作「量到真实墨迹」，也不拿哨兵去判非退化/相交。
                Tr(true, $"{tag}：`{names[i]}` 文案为空串 ⇒ 无字形墨迹（空 Label 的 TMP textBounds 是未初始化哨兵，不是墨迹），不与按钮相交");
                measured++;
                continue;
            }
            if (InkIsSentinel(x1, y1, x2, y2))
            {
                Tr(false, $"{tag}：`{names[i]}` 文案非空（\"{lb.Text}\"）却量到 TMP 未初始化哨兵框 ({x1:F1},{y1:F1})-({x2:F1},{y2:F1}) ⇒ 文字没有排出来，不能算通过");
                continue;
            }
            Tr(x2 > x1 + 0.01f && y2 > y1 + 0.01f, $"{tag}：`{names[i]}` 实测渲染矩形非退化（{x2 - x1:F2}×{y2 - y1:F2}）");
            measured++;
            bool hit = x1 < bx2 - 0.05f && x2 > bx1 + 0.05f && y1 < by2 - 0.05f && y2 > by1 + 0.05f;
            Tr(!hit, $"{tag}：`{names[i]}` ({x1:F1},{y1:F1})-({x2:F1},{y2:F1}) 不与按钮 ({bx1:F1},{by1:F1})-({bx2:F1},{by2:F1}) 相交（旧实现按钮画在 1046..1456/1188..1388 盖住 Members/Ranking/评级）");
        }
        C(measured, names.Length, tag + "：七项文字/图标全部量到并参与不相交检查");
    }

    static void ProbeClick(WindowButton target, Vector2 ptr, string what)
    {
        if (target == null) { Tr(false, what + "：target 为空，无法点击"); return; }
        var pl = PointerLayer.Instance;
        var saved = target.onClick; int hits = 0;
        target.onClick = () => { hits++; };
        bool clicked = false;
        try { clicked = pl != null && pl.ClickAt(ptr.x, ptr.y); }
        finally { target.onClick = saved; }
        Tr(clicked, what + "：`PointerLayer.ClickAt(" + ptr.x.ToString("F1") + "," + ptr.y.ToString("F1") + ")` 点到了按钮");
        C(hits, 1, what + "：真实指针命中把这一次点击派发给了**这颗按钮自己的 onClick**（1 次）");
    }

    /// <summary>整行空白处：赢家必须是该行的 `InfoHit`；先探针确认派发，再用它真正的回调确认能进只读详情。</summary>
    static void PointClick(WindowButton info, Vector2 designPx, string what, bool expectOpensDetail)
    {
        if (info == null) { Tr(false, what + "：该行 `InfoHit` 为空"); return; }
        var pl = PointerLayer.Instance;
        if (pl == null) { Tr(false, what + "：`PointerLayer.Instance` 取不到"); return; }
        var anchor = info.transform.parent != null ? info.transform.parent : info.transform;
        var ptr = MenuCheck.PointerFramePxFromDesign(designPx, anchor);
        var got = pl.ButtonAt(ptr.x, ptr.y);
        Tr(got == info, what + "：该点命中的是整行 `InfoHit`（实得 " + Who(got) + "；期望 " + Who(info) + "，设计点 " + designPx.x.ToString("F1") + "," + designPx.y.ToString("F1") + "）");
        if (got != info) return;
        ProbeClick(info, ptr, what + "（探针）");
        if (!expectOpensDetail) return;
        // 探针已还原真回调；再点一次，由生产 `HandleDisplayAlliance` 打开详情
        bool clicked = pl.ClickAt(ptr.x, ptr.y);
        Tr(clicked, what + "：还原真回调后再点一次仍然点到按钮");
    }

    /// <summary>取按钮命中四元中点（设计 px）→ 指针帧 px，再问 `PointerLayer.ButtonAt` 谁赢。</summary>
    static bool WinnerIs(WindowButton expect, out Vector2 ptr)
    {
        ptr = Vector2.zero;
        if (expect == null) return false;
        var q = PointerLayer.HitQuadForTest(expect);
        float x1, y1, x2, y2;
        if (q == null || !MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2)) return false;
        var design = new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
        ptr = MenuCheck.PointerFramePxFromDesign(design, q.transform);
        var pl = PointerLayer.Instance;
        var got = pl != null ? pl.ButtonAt(ptr.x, ptr.y) : null;
        if (got != expect)
        {
            Debug.LogWarning("[ALLY454] 按钮中心命中不是期望那颗：期望 " + Who(expect) + " @设计(" + design.x.ToString("F1") + "," + design.y.ToString("F1") + ")；实得 " + Who(got) + "；全部候选=" + CandidatesAt(ptr.x, ptr.y));
            return false;
        }
        return true;
    }

    static string CandidatesAt(float px, float py)
    {
        var list = PointerLayer.ButtonsAtForTest(px, py);
        if (list == null || list.Count == 0) return "<无>";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < list.Count; i++) { if (i > 0) sb.Append(" / "); sb.Append(Who(list[i])); }
        return sb.ToString();
    }

    static string Who(WindowButton b)
    {
        if (b == null) return "<null>";
        string p1 = b.transform.parent != null ? b.transform.parent.name : "?";
        string p2 = b.transform.parent != null && b.transform.parent.parent != null ? b.transform.parent.parent.name : "?";
        return p2 + "/" + p1 + "/" + b.name;
    }

    static WindowButton Wb(Transform hitNode) { return hitNode != null ? hitNode.GetComponent<WindowButton>() : null; }

    // ============================================================ 夹具 / 几何读口

    static float wantTopFor(int i) { return ListTop + i * 120f; }
    static float wantBotFor(int i) { return wantTopFor(i) + 110f; }

    static AllianceSearchTab OpenWindow(out SocialWindow own, string what)
    {
        own = SocialWindow.Create(null);
        Tr(own != null, what + "（前提）`SocialWindow.Create(null)` 建得出来");
        if (own == null) return null;
        own.Open();
        var view = own.PageAlliances != null ? own.PageAlliances.Search : null;
        Tr(view != null, what + "（前提）`Alliances` 页的 `AllianceSearchTab` 取得到");
        if (view != null)
            Tr(view.JoinAllianceView != null && view.JoinAllianceView.activeSelf,
               what + "（前提）加入列表变体 `List View` 亮着（未入盟 · 没被踢到 Member 变体）");
        return view;
    }

    static void DestroyOwn(ref SocialWindow own, ref AllianceSearchTab view)
    {
        view = null;
        if (own != null) { SocialWindow.DestroySafe(own.gameObject); own = null; }
    }

    static Transform Find(Transform parent, string name) { return parent != null ? MenuCheck.FindChild(parent, name) : null; }

    /// <summary>直接子件里名字等于 name 的全部节点（保持兄弟序）。⛔ 不用递归 `FindChild` —— 那只会拿到第一个。</summary>
    static List<Transform> Direct(Transform parent, string name)
    {
        var list = new List<Transform>();
        if (parent == null) return list;
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c != null && c.name == name) list.Add(c);
        }
        return list;
    }

    /// <summary>🆕 会话454 第二轮：公开区标题「开放联盟：」的**实际位置**（不是只量 Open 根）。
    /// ① `Title` 节点（`Label.transform`）实际设计 y 中心必须 = 原版 `wantTop + 22.5`；
    /// ② `MenuCheck.NodeRectPx(LabelNode)` 量出的**渲染墨迹框**必须落在原版 Title 框 `wantTop..wantTop+45` 内且左对齐保持。
    /// 旧病（第一轮真机）：根底固定 1079.77 ⇒ 根顶下移 d 时根中心只走 d/2，普通子节点 Title 只跟 d/2（d=170 时中心停在 384.79，
    /// 应 469.79）⇒ 这里 Near 差 85px 立刻红。</summary>
    static bool CheckOpenTitle(Transform openNode, float wantTop, string tag, out float inkY1, out float inkY2)
    {
        inkY1 = inkY2 = 0f;
        var title = openNode != null ? openNode.Find("Title") : null;
        Tr(title != null, tag + "：公开区 `Title` 节点在");
        if (title == null) return false;
        var lb = title.GetComponent<Label>();
        Tr(lb != null, tag + "：`Title` 挂着 Label");
        float wantCy = wantTop + TitleH * 0.5f;
        Vector2 c = MenuCheck.DesignPx(title);
        Near(c.y, wantCy, Tol, $"{tag} ★ 公开区 `Title` 节点实际 y 中心 = {wantTop:F2} + 22.5 = {wantCy:F2}（旧病：只随父根中心走 d/2，d=170 时停在 384.79；不是只挪 Viewport 就算完）");
        float x1 = 0f, y1 = 0f, x2 = 0f, y2 = 0f;
        bool ok = MenuCheck.NodeRectPx(title, MenuCheck.RectCenterMode.LabelNode, out x1, out y1, out x2, out y2);
        Tr(ok, tag + "：`Title` 实际渲出来的文字矩形量得到");
        if (!ok) return false;
        Tr(x2 > x1 + 1f && y2 > y1 + 1f, $"{tag}：`Title` 实测渲染矩形非退化（{x2 - x1:F2}×{y2 - y1:F2}）");
        inkY1 = y1; inkY2 = y2;
        Tr(y1 >= wantTop - 1f && y2 <= wantTop + TitleH + 1f,
           $"{tag} ★ 「开放联盟：」实测墨迹 y {y1:F2}..{y2:F2} 完整落在原版 Title 框 {wantTop:F2}..{wantTop + TitleH:F2} 内（±1px）");
        Tr(Mathf.Abs(x1 - VpDx) <= 3f, $"{tag}：`Title` 仍保持原版左对齐（墨迹左 {x1:F2} ≈ 360.99；调 y 没冲掉 AlignLeft 的 x）");
        return true;
    }

    /// <summary>节点自己的设计矩形（画布 px · 左上原点 · y 向下）= `DesignPx(节点中心)` ± `rect.width/height × 108`。
    /// 读的是节点实际 RectTransform（`ApplyPxRect` 写进去的），不是实现私有字段。</summary>
    static bool Box(Transform t, out float x1, out float y1, out float x2, out float y2)
    {
        x1 = y1 = x2 = y2 = 0f;
        if (t == null) return false;
        var rt = t as RectTransform;
        if (rt == null) return false;
        const float K = LayoutSpace.DesignPxH / LayoutSpace.DesignHeight;
        float w = rt.rect.width * K, h = rt.rect.height * K;
        if (float.IsNaN(w) || float.IsNaN(h) || w <= 0f || h <= 0f) return false;
        var c = MenuCheck.DesignPx(t);
        if (c.x < -90000f || c.y < -90000f) return false;
        x1 = c.x - w * 0.5f; x2 = c.x + w * 0.5f;
        y1 = c.y - h * 0.5f; y2 = c.y + h * 0.5f;
        return true;
    }

    static SocialData.AllianceMemberDto Member(string id, string name, int roleId)
    {
        return new SocialData.AllianceMemberDto
        {
            Id = id, Name = name, RoleId = roleId,
            Role = roleId == 3 ? "Leader" : roleId == 2 ? "Admin" : roleId == 1 ? "Moderator" : "Member",
            Online = true, Status = 3, IsPlayer = false, Rating = 0, Season = 0, DraftRating = "0", RankedRating = "0",
        };
    }

    /// <summary>合成夹具联盟（不冒充任何真实联盟/玩家）：首名 Leader(3)，人数 = memberCount。</summary>
    static SocialData.AllianceGroupDto Group(string id, string name, int privacy, int memberCount)
    {
        var g = new SocialData.AllianceGroupDto
        {
            Id = id, Name = name, Desc = "", Region = "Global", Privacy = privacy, Rating = 0, DraftRating = 0,
            BadgeTier = 1, MemberMax = 20, Season = 0, LastActivityMs = 1000L,
            Members = new List<SocialData.AllianceMemberDto>(),
        };
        for (int i = 0; i < memberCount; i++)
            g.Members.Add(Member(id + "-m" + (i + 1), name + " 成员" + (i + 1), i == 0 ? 3 : 0));
        return g;
    }
}
