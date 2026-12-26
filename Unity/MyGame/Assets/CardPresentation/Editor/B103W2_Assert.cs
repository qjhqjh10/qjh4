// B103W2_Assert.cs — 执行代理 `B103_W2`（2026-10-30 · 第一百零三会话）：
//   账 `个人资料/成就/排行:346`（`AllianceMemberTab.SearchInput(string)`）那一行 ——
//   联盟窗里那几处「有命中件、但点了只 `Say("打不了字")`、不真输入」的输入框。
//
// ============================ 🔴 账的落点写错了文件（铁律 5）============================
//   · 账行落点写的是 `Shell/AllianceMemberTab.cs:425 / :924`；`资料/完全复刻/判据/AUD04_interactions.tsv`
//     第 **49 / 50** 行写的是 **`Shell/AllianceSearchTab.cs:425 / :924`** —— **正确的是后者**
//     （`AllianceMemberTab.cs` 今天 `:425` 是 `_onTrophyTab` 的 doc、`:924` 是 `NineSoft` 的 doc，**都不是输入框**）。
//   · 原版 `AllianceMemberTab` 类**根本没有输入框**：字段表只有
//     `{generalButton, trophiesButton, generalView, trophiesView, onTrophyTab}`
//     （`out_cpp2il_dev_ilspy/AllianceMemberTab.cs:8-18`）。三处真输入框在**未入盟支**那两个菜单上：
//     搜索 = `JoinAllianceMenu.searchInput`（`…JoinAllianceMenu.cs:233`）、
//     建盟两格 = `CreateAllianceMenu.{nameInput, descriptionInput}`（`…CreateAllianceMenu.cs:63/65`）。
//   · 那三处 **2026-10-30 已由 `B102_ALLY` 接成真输入**（`Shell/AllianceSearchTab.cs:443` 的 `Bind`、
//     `:997` 的 `Create`、`:950` 的消费点），并已有全量断言 `Editor/B102ALLY_Assert.cs`
//     （**已接线**：`Editor/MainMenuScene.cs:18447`）⇒ ⛔ **本文件不重复那一批**。
//   · 本文件补的是**它没覆盖的两块**：
//       ① `AllianceMemberTab`（已入盟支）那**唯一一格输入** = 改盟描述框
//          （原版 `AllianceView.descriptionText`，`out_cpp2il_dev_ilspy/AllianceView.cs:76`；
//          我们 = `TextInputField`，见 `Shell/AllianceMemberTab.cs:1509`）—— 全仓此前**零断言**；
//       ② 那三处今天**仍然是真输入**（防回退）的结构断。
//
// ============================ 判据（⛔ 不是我挑的）============================
//   · `AllianceView.OnToggleEditClicked`（`out_cpp2il_dev_ilspy/AllianceView.cs:483-519`）⇒ 进编辑态；
//     `OnEditCancel`（`:521-538`）⇒ 退出；`OnEditSave`（`:540-568`）⇒ `descriptionText.m_Text.Trim()` 后发请求。
//   · 原版描述框那一格是 `EverguildInputField`（`TMP_InputField` 子类，`AllianceView.cs:76`）；
//     本仓没有 uGUI `TMP_InputField` ⇒ 等价物 = `Shell/TextInputField.cs`（见那个文件头）。
//   · `descriptionText.interactable = !blockDescriptionChange && !me.blockDescriptionChange`（服务器字段，本地无值）
//     ⇒ 我们按「**编辑态才出现**」等价实现（`EditChrome.Apply`）。
//   · 🆕 会话447 依据（本地权威 `Shell/AllianceGeneralBinding.cs` + `Shell/AllianceMemberTab.cs:1607-1612`）：
//       `Edit` 只在 **有真实当前 Group 且 role ≥ Admin(2)** 时显示（`ApplyGroup` :92-99）；`BeginEdit`（:124-146）先
//       `AllianceCurrentGroupSnapshot()` 为 null 直接 return、`role < 2` 记 `LastEditError` 并 return，进编辑后把
//       `g.Desc.Trim()` 回填描述框；`CancelEdit`（:149-169）退出编辑、`EndEdit(false)` 丢弃未提交输入，再把
//       **当前 group 的 `Desc.Trim()` 回填**描述框（旧实现 Cancel 后 Value 恒 "" 只因旧夹具没有 Group、描述为空）。
//
// ============================ 怎么用（宿主）============================
//   宿主里已经有一扇开着的社交窗（`Editor/MainMenuScene.cs` 的 `sw`）：
//
//       B103W2_Assert.Run(sw);
//       pass += B103W2_Assert.Pass; fail += B103W2_Assert.Fail;
//
//   也可以不传（它自己 `SocialWindow.Create(null)` + `Open()` 建一扇，跑完 `DestroySafe` 拆掉）：
//
//       B103W2_Assert.Run();
//       pass += B103W2_Assert.Pass; fail += B103W2_Assert.Fail;
//
//   🆕 **会话447 迁移（本地权威 · 旧夹具作废）**：旧版直接 `Create/Open` 空状态社交窗、手动 `member.SetActive(true)`、
//      假定无数据时 Edit 也可用、Cancel 后 `Value == ""`。现在联盟是本地权威（`SocialData.AllianceRuntime`）：
//      `Run()` 自建临时 `SaveCenter.OverrideRoot`，装一份「已入盟 · 当前玩家 Leader(3) · 非空描述」的 canonical 状态
//      （`AllianceInstallStateForTest(..., persist:true)`）⇒ `AlliancesTab.Refresh/ApplyMembershipState` 按真实入盟态
//      自动点亮 `AllianceMemberVariant`；收尾先拆自建窗、再还原 `OverrideRoot`/联盟内存态并删临时根（⛔ 不碰玩家真档）。
//      A3b/A5b–A5e 按新口径改为「进编辑回填 `group.Desc` · Cancel 丢弃未提交输入并回填 `group.Desc` · 仓库不变」；
//      A6 新增「非 Admin 角色 Edit 隐藏且 BeginEdit 不收」的反向判据。判据与迁移依据 → `_tmp_view/s447_agents/social/交付说明.md` ⑤。
//
// ============================ 🔴 灭自证（🧨 改坏法写在各条文案里）============================
//   · A1/A3 vs A2b 是一对**结构上互斥**的断言：
//       - 退回 `B102_ALLY` 之前那套「底图 + 只 `Say("打不了字")`」⇒ 没有 `TextInputField` ⇒ **A1 红**；
//       - 把描述框改成**常显**（不进编辑态也 `SetActive(true)`）⇒ **A2b 红**；
//         两者不可能同时绿 ⇒ 「两边一起改回去」也骗不过。
//   · A3：把 `Edit button` 的 `onClick` 里那句 `chrome.Apply(true, true)` 删掉 ⇒ 描述框不亮 ⇒ 红。
//   · A4：把 `TextInputField.Tick` 里吃 `_typed` 那段删掉（= 只收字不回写）⇒ `Value` 停在回填的原描述（不追加新键入的字）⇒ 红。
//   · A5b：`CancelEdit` 不把 `group.Desc` 回填 / `EndEdit(false)` 不丢弃未提交输入 ⇒ 回读值不是原描述（是 "" 或打进去那串）⇒ 红。
//   · A6：把 `ApplyGroup`/`BeginEdit` 的 `role >= 2` 闸去掉（退回旧「无数据也显示 Edit」）⇒ Member(0) 时 Edit 亮 / Editing 变 true ⇒ 红。
using System;
using CardPresentation;
using UnityEngine;

/// <summary>执行代理 `B103_W2`：联盟窗输入框 —— 已入盟支描述框（真输入 + 编辑态门）+ 未入盟支三格防回退。</summary>
public static class B103W2_Assert
{
    static readonly CheckSink _sink = new CheckSink("[B103W2] ") { Near = MenuNearStyle.Compact2 };

    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }

    // ---- 会话447 迁移：canonical 联盟夹具（🔶 全部为自检自拟的合成样例，不冒充真实联盟/玩家） ----
    /// <summary>夹具联盟的描述（非空 · 无首尾空白 ⇒ `Desc.Trim()` 即此字面量；旧断言 A5b 的 `""` 在新口径下不再成立）。</summary>
    const string OrigDesc = "S447 迁移夹具：守到最后（未提交的改动不得落库）。";

    /// <summary>装一份「已入盟」的本地权威状态：当前 Group 用固定夹具名/描述；自己在成员表里角色 = <paramref name="selfRoleId"/>。</summary>
    static SocialData.AllianceStateDto MakeCurrentGroupState(int selfRoleId)
    {
        string roleName = selfRoleId == 3 ? "Leader" : selfRoleId == 2 ? "Admin" : selfRoleId == 1 ? "Moderator" : "Member";
        var g = new SocialData.AllianceGroupDto
        {
            Id = "wf-s447-b103w2", Name = "S447 守夜人", Desc = OrigDesc, Region = "Global", Privacy = 0,
            Rating = 120, DraftRating = 30, BadgeTier = 1, MemberMax = 20, Season = 0, LastActivityMs = 1000L,
            Members = new System.Collections.Generic.List<SocialData.AllianceMemberDto>(),
        };
        g.Members.Add(new SocialData.AllianceMemberDto
        {
            Id = SocialData.AllianceSelfPlayerId, Name = "W2 自检玩家", RoleId = selfRoleId, Role = roleName,
            Online = true, Status = 3, IsPlayer = true, Rating = 120, Season = 0, DraftRating = "30", RankedRating = "120",
        });
        g.Members.Add(new SocialData.AllianceMemberDto
        {
            Id = "wf-s447-b103w2-m2", Name = "W2 管理员", RoleId = 2, Role = "Admin",
            Online = true, Status = 3, IsPlayer = false, Rating = 100, Season = 0, DraftRating = "20", RankedRating = "100",
        });
        g.Members.Add(new SocialData.AllianceMemberDto
        {
            Id = "wf-s447-b103w2-m3", Name = "W2 成员", RoleId = 0, Role = "Member",
            Online = true, Status = 3, IsPlayer = false, Rating = 50, Season = 0, DraftRating = "10", RankedRating = "50",
        });
        var st = new SocialData.AllianceStateDto();
        st.Current = g;
        return st;
    }

    // ============================================================ 入口

    /// <summary>跑 A / B 两段。<paramref name="sw"/> 可传宿主**已经开着**的那扇社交窗；传 null 就自己建一扇。
    /// 🆕 会话447：进入时装本地权威夹具（已入盟 · Leader），收尾还原宿主原有联盟状态与存档根。</summary>
    public static void Run(SocialWindow sw = null)
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "B103_W2 · 联盟窗的输入框（账 个人资料/成就/排行:346）· 会话447 迁移到本地权威夹具");

        // ---- 隔离（会话447 迁移）：旧版声明「不动 SocialData 任何表（无夹具）」；现在必须装真实当前 Group 才能进编辑态 ⇒
        //      写盘只落自建临时根，内存态收尾还原（同 SocialAlliance_Assert.Run 的做法）。 ----
        string prevRoot = SaveCenter.OverrideRoot;
        string tmpRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wf_s447_b103w2_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        System.IO.Directory.CreateDirectory(tmpRoot);
        bool hadLoaded = SocialData.AllianceLoaded;
        string backupState = hadLoaded ? SocialData.AllianceExportStateForTest() : null;
        SocialWindow own = null;
        AllianceMemberTab member = null;
        try
        {
            SaveCenter.OverrideRoot = tmpRoot;
            SocialData.AllianceInstallStateForTest(MakeCurrentGroupState(3), persist: true);
            var cur0 = SocialData.AllianceCurrentGroupSnapshot();
            Tr(SocialData.AllianceIsMember && SocialData.SelfRoleId() == 3 && cur0 != null && cur0.Desc == OrigDesc,
               "（前提·会话447 迁移）本地权威夹具已装入：已入盟 · `SelfRoleId()`=3（Leader ≥ Admin(2)）· 当前 Group 描述 = 非空夹具字面量"
             + "（实得 member=" + SocialData.AllianceIsMember + " · role=" + SocialData.SelfRoleId() + " · desc=\"" + (cur0 != null ? cur0.Desc : "<null>") + "\"）");

            if (sw == null)
            {
                own = SocialWindow.Create(null);
                Tr(own != null, "（前提）SocialWindow 建得出来（`Create(null)`，自检同款）");
                if (own != null) own.Open();        // = 生产那条路（`Build` + 页 `Setup`）
                sw = own;
            }
            Tr(sw != null, "（前提）社交窗在");
            if (sw == null) return;

            var page = sw.PageAlliances;
            Tr(page != null, "（前提）`Alliances` 页在（`sw.PageAlliances`）");
            if (page == null) return;

            member = page.Member;
            var search = page.Search;
            Tr(member != null && search != null,
               "（前提）两支子视图都在：`Member`（已入盟支）/ `Search`（未入盟支）");
            if (member == null || search == null) return;

            // 🆕 会话447 迁移：**删掉旧法 `member.gameObject.SetActive(true)`**（那是「本地恒走不到这一支」年代的强撑）。
            //   现在夹具是真入盟状态 ⇒ `AlliancesTab.Refresh → ApplyMembershipState`（`Shell/AlliancesTab.cs:171-206`）自己点亮
            //   Member 并收起 Search。把「真的自动二选一」也断成前提（手动 SetActive 会把这一条盖住）。
            Tr(member.gameObject.activeSelf && !search.gameObject.activeSelf,
               "（前提·会话447 迁移）夹具已入盟 ⇒ `AlliancesTab` **自动**点亮 `Member` 变体并收起 `Search`（⛔ 不再手动 `SetActive(true)` 强撑）"
             + "（实得 Member.activeSelf=" + member.gameObject.activeSelf + " · Search.activeSelf=" + search.gameObject.activeSelf + "）");

            SectionA(member);
            SectionB(search);
        }
        catch (Exception e)
        {
            Tr(false, "断言段抛异常（后面的条目没跑完）：" + e);
        }
        finally
        {
            try { if (own != null) { SocialWindow.DestroySafe(own.gameObject); own = null; } }
            catch (Exception e) { Debug.LogWarning("[B103W2] 拆除自建社交窗失败：" + e.Message); }
            try
            {
                if (hadLoaded) SocialData.AllianceImportStateForTest(backupState);
                else SocialData.ResetAllianceOfflineForTest();
            }
            catch (Exception e) { Debug.LogWarning("[B103W2] 还原联盟内存态失败：" + e.Message); }
            SaveCenter.OverrideRoot = prevRoot;
            try { if (System.IO.Directory.Exists(tmpRoot)) System.IO.Directory.Delete(tmpRoot, true); } catch (Exception) { }
            Debug.Log(_sink.P + "=== B103W2 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败 ===");
        }
    }

    // ============================================================ A 已入盟支那一格输入（改盟描述框）

    static void SectionA(AllianceMemberTab m)
    {
        MenuCheck.Section(_sink, "A · 已入盟支那一格真输入（改盟描述框 = 原版 `AllianceView.descriptionText`；会话447：真实 Leader 夹具）");

        var gd = FindChild(m.transform, "GeneralDetails");
        Tr(gd != null, "A0 前提：`GeneralDetails` 在（这一支那一棵，act T 那份几何）");
        if (gd == null) return;

        // ---- A1：那一格是不是**真输入件**
        //   ⚠️ 这里只认「组件在不在」，不认「底图在不在」—— 旧的写法**底图和命中区都有**，缺的正是这一件。
        var fields = m.GetComponentsInChildren<TextInputField>(true);
        int n = fields != null ? fields.Length : 0;
        Tr(n >= 1, "A1 ★ `AllianceMemberTab` 底下有真输入件 `TextInputField`（找到 " + n + " 颗）"
                 + "｜🧨 退回「底图 + 只 `Say(\"打不了字\")`」那套 ⇒ 0 颗 ⇒ 红");
        if (n == 0) return;

        var f = fields[0];
        C(n, 1, "A1b 这一支**恰好一格**输入（描述框；⛔ 建盟那两格在另一支 `AllianceSearchTab` 上）");
        Tr(f.TextLabel != null && f.PlaceholderLabel != null,
           "A1c 正文 / 占位两颗字都在（" + (f.TextLabel != null) + "/" + (f.PlaceholderLabel != null) + "）"
         + "⇒ 打进去的字**看得见**（旧缺口的一半就是「打进去没地方显示」）");
        Tr(f.Hit != null && f.Hit.onClick != null,
           "A1d 命中区在、且接了点击（`WindowButton.onClick` 非空）⇒ 点它 = `BeginEdit`"
         + "｜🧨 命中区改回只 `Say` ⇒ `onClick` 仍非空、但 A3 会红 ⇒ 两条一起才挡得住");

        // ---- A2：编辑态的开门/关门
        //   🔴 **2026-10-30（`B103_F2`）就地订正（铁律 5）**：原写法 `FindChild(gd, "Edit button")` 走的是
        //      **直接子件**查找，而这两颗钮挂在 `GeneralDetails/Content/Config fields/` 下
        //      （`Shell/AllianceMemberTab.cs` 里 `var cf = Node(content, "Config fields", g.Cfg);` +
        //      同文件 `YellowBtn(v, cf, "Edit button", …)` / `YellowBtn(v, cf, "Cancel button", …)`）⇒
        //      原写法恒 null、A2 前提恒假（实测 `_tmp_view/menu.log`「A2 前提 … 实得 [False]」）。
        //      **错因**：把「钮建在 `Config fields` 那一行里」当成了「建在 `GeneralDetails` 的直接子件」。
        //   ⇒ 改走**显式路径**（仍然只走固定几层，⛔ 不用递归全树 —— 递归会撞同名件，见 `FindChild` 的 doc）。
        //   ⚠️ 会话447：出厂那一档由 `role >= Admin(2)` 决定（`AllianceGeneralBinding.ApplyGroup` :95-97 →
        //      `Chrome.Apply(false, showEdit)`）；本段夹具是 Leader(3) ⇒ 静止态 `Edit` **亮** / `Cancel` **灭**。
        //      `FindChild` 用 `GetChild` ⇒ 不活动子件也找得到，所以命中区句柄不受显隐影响。
        var cfNode = FindChild(FindChild(gd, "Content"), "Config fields");
        Tr(cfNode != null, "A2 前提①：`GeneralDetails/Content/Config fields` 在（两颗钮的父节点）");
        var editHit = HitOf(FindChild(cfNode, "Edit button"));
        var cancelHit = HitOf(FindChild(cfNode, "Cancel button"));
        Tr(editHit != null && cancelHit != null, "A2 前提：`Edit` / `Cancel` 两颗钮的命中区都在（改盟态的开关）"
                                                + "｜🧨 删掉 `Hit` 子件 / 断掉 `onClick` ⇒ 红");
        if (editHit == null || cancelHit == null) return;

        // 宿主前一批断言可能把这一支留在编辑态 ⇒ 先回到静止态（⛔ 别在别人的状态上断言）
        if (!editHit.gameObject.activeInHierarchy) cancelHit.Click();
        Tr(!f.gameObject.activeSelf,
           "A2b 静止态：描述框**收起**（原版只切 `interactable`；我们这一格是另一个控件 ⇒ 按「编辑态才出现」等价实现）"
         + "｜🧨 改成常显 ⇒ 红");
        Tr(editHit.gameObject.activeInHierarchy,
           "A2c ★（会话447 迁移前提）夹具角色 Leader(3) ≥ Admin(2) 且当前 Group 真实存在 ⇒ 静止态 `Edit` 按钮**亮着**"
         + "（`ApplyGroup` → `Chrome.Apply(false, role >= 2)`；旧法无数据时这里是灭的）");

        editHit.Click();
        Tr(f.gameObject.activeSelf,
           "A3 ★ 点 `Edit button` ⇒ 描述框**亮起来**（= 原版 `OnToggleEditClicked` 进编辑态那一档）"
         + "｜🧨 `onClick` 里不调 `chrome.Apply(true, …)` ⇒ 红；或 `BeginEdit` 拿不到真实 Current / role<2 早退 ⇒ 红");
        // 🆕 会话447 迁移（加强）：真进编辑态后先把当前 Group 的 `Desc.Trim()` 回填进描述框
        //   （`Shell/AllianceGeneralBinding.cs:145`）。旧夹具没有 Group ⇒ 回填段从未被走到过。
        C(f.Value, OrigDesc,
           "A3b ★（会话447 迁移新增）点 `Edit` ⇒ 描述框回填当前 Group 的 `Desc.Trim()`（期望夹具字面量；旧法无数据时恒空）");

        // ---- A4：真键盘那条路（`onTextInput` 收字 + 每帧泵回写）
        //   🆕 会话447 迁移：旧 `TypeInto` 先 `EndEdit(false)` 想回到空串；但旧夹具进编辑时值是空的，那句其实没起作用。
        //   新口径下点 `Edit` 已把 `group.Desc` 回填进框（A3b），而 `BeginEdit`（= 点输入框命中区 `Hit`）**保留**框里
        //   现有的字 ⇒ `Tick` 把新字符**接在回填的原描述后面**（`TextInputField.cs:209-221 / 273-280`）。
        //   ⇒ 期望值从 `"we fight at dawn"` 改成 `OrigDesc + "we fight at dawn"`（仍是「真输入那条路」的加字判据，未放宽）。
        const string TypedTail = "we fight at dawn";
        bool typed = TypeInto(f, TypedTail);
        Tr(typed, "A4 ★ 走真输入那条路（`BeginEdit` + `FeedText` + `Tick`）⇒ `Value` == 回填的原描述 + 打进去的字"
                + "（`" + OrigDesc + TypedTail + "`）"
                + "｜🧨 `Tick` 里不吃 `_typed` ⇒ `Value` 停在原描述 ⇒ 红");
        C(f.Value, OrigDesc + TypedTail, "A4b 读回的值 = 回填的原描述 + 新键入的 `" + TypedTail + "`（会话447 迁移：旧期望 `== 打进去那一串` 只因旧框起初是空串）");

        // ---- A5：退出编辑 ⇒ 收起 + 丢弃未提交的输入 + 回填当前 Group 的真实描述
        cancelHit.Click();
        Tr(!f.gameObject.activeSelf, "A5 ★ 点 `Cancel button` ⇒ 描述框**收起**（= 原版 `OnEditCancel`）");
        // 🆕 会话447 迁移（旧期望 `f.Value == ""`）：新 `CancelEdit`（`Shell/AllianceGeneralBinding.cs:149-169`）先
        //   `DescInput.EndEdit(false)` 丢弃未提交输入，再 `SetValue((g.Desc ?? "").Trim())` 回填当前 Group 的描述。
        //   夹具描述非空 ⇒ 旧字面量 `""` 必红，按新真实语义改断「== 原描述」且「!= 打进去那串」。
        C(f.Value, OrigDesc,
           "A5b ★★（**会话447 迁移**；旧期望文字面量 `\"\"`）点 `Cancel` ⇒ 丢弃未提交的 \"" + TypedTail + "\" 并**回填当前 Group 的 `Desc.Trim()`**"
         + "｜🧨 `CancelEdit` 不回填 ⇒ 得 \"\" ⇒ 红；不回 EndEdit(false) 丢弃 ⇒ 得「原描述 + 打进去的字」⇒ 红");
        Tr(f.Value != OrigDesc + TypedTail && f.Value != TypedTail,
           "A5c ★ Cancel 后描述框里**不是**未提交的输入（既不是「原描述 + 新键入」也不是裸的新键入串；未提交内容被丢弃；实得 \"" + (f.Value ?? "<null>") + "\"）");
        var afterCancel = SocialData.AllianceCurrentGroupSnapshot();
        C(afterCancel != null ? afterCancel.Desc : "<无当前联盟>", OrigDesc,
           "A5d ★ Cancel **不写仓库**：当前 Group 的 `Desc` 仍是原值（未提交、未落盘；`Shell/AllianceGeneralBinding.cs:149-169` 只读快照）");
        Tr(m.GeneralBinding != null && !m.GeneralBinding.Editing,
           "A5e ★ Cancel 后 `GeneralBinding.Editing == false`（退出编辑态；`GeneralBinding` " + (m.GeneralBinding != null ? "在" : "为 null") + "）");

        // ---- A6（🆕 会话447 迁移新增 · 反向判据）：真实 Group 但角色不够 ⇒ `Edit` 隐藏、`BeginEdit` 不受理
        //   依据：`Shell/AllianceGeneralBinding.cs:95-97`（showEdit = allowEdit && role >= 2）、`:129-130`（role<2 ⇒ 记 LastEditError 早退、不置 Editing）。
        //   这条正对旧 B103W2 的红因（旧夹具没数据/默认 role 0 却期望 Edit 可用）；旧「手动点亮 + 无数据编辑」写法在这里必红。
        SocialData.AllianceInstallStateForTest(MakeCurrentGroupState(0), persist: true);
        var gdNow = FindChild(m.transform, "GeneralDetails");
        var cfNow = FindChild(FindChild(gdNow, "Content"), "Config fields");
        var editNow = HitOf(FindChild(cfNow, "Edit button"));
        Tr(editNow != null && !editNow.gameObject.activeInHierarchy,
           "A6 ★（会话447 新增）真实 Group 但 `SelfRoleId()` = Member(0) < Admin(2) ⇒ `Edit` 按钮**隐藏**"
         + "（`ApplyGroup` → `Chrome.Apply(false, false)`；实得 role=" + SocialData.SelfRoleId()
         + " · Edit.activeInHierarchy=" + (editNow != null && editNow.gameObject.activeInHierarchy) + "）");
        Tr(!f.gameObject.activeSelf,
           "A6b …Member(0) 身份下描述框仍收起（ApplyGroup 的 `Chrome.Apply(false, showEdit)` 顺带收起编辑态）");
        if (m.GeneralBinding != null) m.GeneralBinding.BeginEdit();   // 越权直调（= 有人绕过按钮显隐硬点）
        Tr(m.GeneralBinding != null && !m.GeneralBinding.Editing,
           "A6c ★ …Member(0) 直接调 `BeginEdit` 也不进编辑态（`Editing == false`；旧实现不设防）");
        Tr(!string.IsNullOrEmpty(m.GeneralBinding != null ? m.GeneralBinding.LastEditError : null),
           "A6d …而且给出失败原因（`LastEditError` 非空；实得 \"" + (m.GeneralBinding != null ? m.GeneralBinding.LastEditError : "<无 GeneralBinding>") + "\"）");
        Tr(!f.gameObject.activeSelf, "A6e …描述框没被越权调用点亮（仍收起）");
        var afterDenied = SocialData.AllianceCurrentGroupSnapshot();
        C(afterDenied != null ? afterDenied.Desc : "<无当前联盟>", OrigDesc, "A6f …越权调用不改仓库：当前 Group 描述仍是原值");
    }

    // ============================================================ B 账上真正的落点（防回退，⛔ 不重复 B102ALLY）

    static void SectionB(AllianceSearchTab s)
    {
        MenuCheck.Section(_sink, "B · 未入盟支那三格（账 `AUD04:49/50` 的真落点；`B102_ALLY` 已接，这里只防回退）");

        Tr(s.SearchInput is TextInputField,
           "B1 搜索框 `List View/Search Field` = 真输入件（原版 `JoinAllianceMenu.searchInput`）");
        Tr(s.NameInput is TextInputField,
           "B2 建盟 `Name Input` = 真输入件（原版 `CreateAllianceMenu.nameInput`）");
        Tr(s.DescInput is TextInputField,
           "B3 建盟 `Desc Input` = 真输入件（原版 `CreateAllianceMenu.descriptionInput`）");

        var sf = FindChild(FindChild(s.transform, "List View"), "Search Field");
        var sfHit = FindChild(sf, "SearchHit");
        var wb = sfHit != null ? sfHit.GetComponent<WindowButton>() : null;
        Tr(wb != null && wb.onClick != null,
           "B4 搜索框命中区 `SearchHit` 在、且接了点击（原版 `TMP_InputField` 自己吃 `IPointerClickHandler`）");
        // ⚠️ 本文件**刻意不点**这三格：「点一下 ⇒ 进编辑态」与「搜索串真的过滤列表」那两条在
        //    `Editor/B102ALLY_Assert.cs` 的 A1/A3（已接线 `MainMenuScene.cs:18447`）—— 这里再点一次只会抢宿主的页签态。
        //    ⛔ 别把上面四条当成「行为已验证」：它们断的是**形状**（组件在、命中区接了），行为看 B102ALLY。
        //    🆕 会话447：夹具是已入盟态 ⇒ `Search` 整支被 `AlliancesTab` 收起（`!s.gameObject.activeSelf`），但节点/组件仍在，
        //       上面这些形状读口（字段 + `FindChild` + `GetComponent`）不依赖 activeInHierarchy ⇒ 判据仍成立、原样保留。
    }

    // ============================================================ 小工具

    /// <summary>把 <paramref name="s"/> 通过**真输入那条路**打进输入框，并回读核对。
    /// 走 `BeginEdit()`（= 点中命中区 `Hit`）→ `FeedText()`（= 键盘 `onTextInput` 收字）→ `Tick()`（= 每帧泵回写），
    /// 同 `B102ALLY_Assert.TypeInto` 的键盘路径。
    /// 🆕 会话447 迁移：**去掉了旧版开头那句 `f.EndEdit(false)`** —— 旧夹具框里起初是 `""`，那句因 `_editing == false`
    /// 是空操作；现在 `Edit` 已把 `group.Desc` 回填进框（A3b），`EndEdit(false)` 只在编辑中才生效、会把值退回控件默认值，
    /// 那是「取消编辑」而不是「敲字」。真实键入 = 在现有值后面追加（`TextInputField.Tick` 的 `_value += c`）。
    /// 返回 = `Value == 期待值`；期待值由调用方按「回填原描述 + s」给出。</summary>
    static bool TypeInto(TextInputField f, string s)
    {
        if (f == null) return false;
        f.BeginEdit();
        f.FeedText(s);
        f.Tick();
        return f.Value != null && f.Value.EndsWith(s, StringComparison.Ordinal) && f.Value.Length > s.Length;
    }

    /// <summary>按名找**直接子件**（本文件只走固定几层，⛔ 不用递归全树 —— 递归会撞同名件）。</summary>
    static Transform FindChild(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c.name == name) return c;
        }
        return null;
    }

    /// <summary>取一颗钮下面那颗 `Hit` 的 `WindowButton`（三颗黄钮都是 `v.Hit(n, "Hit", …)` 建的）。</summary>
    static WindowButton HitOf(Transform btnNode)
    {
        var h = FindChild(btnNode, "Hit");
        return h != null ? h.GetComponent<WindowButton>() : null;
    }
}
