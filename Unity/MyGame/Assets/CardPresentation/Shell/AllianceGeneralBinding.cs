// AllianceGeneralBinding.cs — `GeneralDetails`（原版 `AllianceView`）的数据绑定层（会话446 · 联盟离线 S2）
//
// 原版 `AllianceView.Draw(Group)` / `OnToggleEditClicked` / `OnEditSave` / `OnEditCancel` 是运行期把 Group
// 写进预制体那些 TMP / 徽章 / 下拉的地方（判据：`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AllianceView.cs:301-593`）：
//   · 盟名 ← group.name；描述 ← group.description.Trim()（null ⇒ ""）；
//   · `Alliance Rating Display` → `Initialize(rating, null, disableIfZero: false, …)` ⇒ **0 也显示 "0"、不隐藏**；
//   · `Draft Rating Display` → `Initialize(draft, null, disableIfZero: true, …)` ⇒ **值为 0 时整块 SetActive(false)**；
//   · `extra_info`（= regionText）= `Loc(Language/{region}) + "/" + Loc(Privacy/{privacy})`（原版就是直接拼、无空格）；
//   · `members label` = 官方 `Members:` + " " + 成员数/上限；
//   · 徽章 = `BadgeDrawer.Draw(group.badge)`：档位框 `Alliance_Trophies_TIER{tier}`（tier≥1）+ 徽记 `BadgeId`；
//   · `Edit` 只在 **currentGroup && role >= Admin(2)** 时显示（`AllianceView.cs:462-478`）；
//   · 进编辑：privacyDropdown.value = (int)privacy；languageDropdown.value = IndexOf(GroupLanguages, region)；
//     描述框可输入；保存：desc = m_Text.Trim()、privacy = dropdown.value、language = GroupLanguages[languageDropdown.value]
//     → UpdateGroupInfo → `SetCurrentGroupCached(updated)`；取消：还原显隐、不提交。
// 本地：Group 来自 `SocialData.AllianceCurrentGroupSnapshot()`（Member 变体）或 `AllianceFindGroupSnapshot(key)`
// （Search 变体 · 看别的盟，只读无 Edit）。服务端不可知处（blockDescriptionChange 默认 false 等）见 social 审计 S2.5。
using System;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>`AllianceGeneralDetails.Build` 交出来的活句柄：查数据 → 写控件；并承载 Edit / Confirm / Cancel。</summary>
    public sealed class AllianceGeneralBinding
    {
        public SocialView View;
        public AllianceGeneralDetails.Variant Variant;
        public Transform Root, Content;

        public Label NameLabel, AllianceRatingLabel, DraftRatingLabel, RegionLabel, DescLabel, MembersLabel;
        public Transform AllianceRatingRow, DraftRatingRow, BadgeDrawer;
        public PxRect BadgeRect, AllianceRatingRect, DraftRatingRect;
        public AllianceGeneralDetails.EditChrome Chrome;

        /// <summary>Search 变体现在正在看哪个盟（= `AllianceSearchTab.HandleDisplayAlliance` 的那个名字/Id）。</summary>
        public string ViewingKey;
        /// <summary>是否处于编辑态（自检读口 / 防重入）。</summary>
        public bool Editing { get; private set; }
        /// <summary>最近一次 Confirm 的结果（失败原因；成功清空；自检读口）。</summary>
        public string LastEditError { get; private set; }
        /// <summary>当前显示的 Group 快照（自检读口；未显示任何真实数据时为 null）。</summary>
        public SocialData.AllianceGroupDto Shown { get; private set; }
        /// <summary>🔶 会话453：自有云 updateInfo 在途（Confirm 已发出、等服务器确认；期间保持编辑态）。离线恒 false。</summary>
        bool _cloudEditPending;

        // ---------------------------------------------------------- 读数据 → 写控件
        /// <summary>Member 变体：从当前联盟刷新；未入盟（且无旧静态夹具）⇒ 保持出厂占位（Member 整支此时隐藏）。</summary>
        public void RefreshFromSocialData()
        {
            if (Variant == AllianceGeneralDetails.Variant.Member)
            {
                var g = SocialData.AllianceCurrentGroupSnapshot();
                if (g == null)
                {
                    Editing = false; Shown = null;
                    if (Chrome != null) Chrome.Apply(false, false);
                    return;
                }
                ApplyGroup(g, true);
            }
            else
            {
                if (string.IsNullOrEmpty(ViewingKey)) return;
                var g = SocialData.AllianceFindGroupSnapshot(ViewingKey);
                if (g == null) return;
                ApplyGroup(g, false);
            }
        }

        /// <summary>把一份 Group 快照铺到控件上（Search 详情 = <paramref name="allowEdit"/> false）。</summary>
        public void ApplyGroup(SocialData.AllianceGroupDto g, bool allowEdit)
        {
            if (g == null) return;
            Shown = g;
            if (NameLabel != null) NameLabel.SetText(g.Name ?? "");

            // 两个评分：Alliance 恒显示（disableIfZero:false）；Draft 为 0 时整行隐藏（disableIfZero:true）。
            if (AllianceRatingRow != null) AllianceRatingRow.gameObject.SetActive(true);
            if (AllianceRatingLabel != null) AllianceRatingLabel.SetText(g.Rating.ToString());
            if (DraftRatingRow != null) DraftRatingRow.gameObject.SetActive(g.DraftRating != 0);
            if (DraftRatingLabel != null) DraftRatingLabel.SetText(g.DraftRating.ToString());

            string regionText = SafeTerm("SocialMenu/Alliances/Language/" + (g.Region ?? "Global"));
            string privacyText = SafeTerm("SocialMenu/Alliances/Privacy/" + SocialData.AlliancePrivacyNameOf(g.Privacy));
            if (RegionLabel != null) RegionLabel.SetText(regionText + "/" + privacyText);

            if (DescLabel != null) DescLabel.SetText((g.Desc ?? "").Trim());

            int count = g.Members != null ? g.Members.Count : 0;
            int max = g.MemberMax > 0 ? g.MemberMax : (SocialData.MemberCap > 0 ? SocialData.MemberCap : 20);
            if (MembersLabel != null) MembersLabel.SetText(Loc.T("SocialMenu/Alliances/Members") + " " + count + "/" + max);

            RedrawBadge(g.BadgeId, g.BadgeTier);

            if (Variant == AllianceGeneralDetails.Variant.Member && Chrome != null)
            {
                // 🔶 会话453：自有云 updateInfo 在途 ⇒ 保持编辑态与用户输入（旧快照只刷新摘要标签），等回包广播收口。
                if (_cloudEditPending)
                {
                    if (SocialCloudAllianceBridge.HasPendingOp) return;
                    _cloudEditPending = false;
                    if (!SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.CloudOnlineNow)
                    {
                        // 语义拒绝 / 结果未确认但仍在线：留在编辑态、保留输入，桥已弹错误横幅。
                        LastEditError = SocialCloudAllianceBridge.LastErrorMessage;
                        return;
                    }
                    // ack 成功（或已离线回退到本地离线视图）⇒ 走下面的正常收口：退出编辑态并按最新快照重铺。
                }
                Editing = false;
                int role = SocialData.SelfRoleId();
                bool showEdit = allowEdit && role >= 2;   // 原版：仅 Admin(2)/Leader(3) 显示 Edit
                Chrome.Apply(false, showEdit);
                if (Chrome.DescInput != null) { Chrome.DescInput.EndEdit(false); Chrome.DescInput.SetValue((g.Desc ?? "").Trim()); }
            }
        }

        static string SafeTerm(string key)
        {
            string s = Loc.T(key);
            return s ?? "";
        }

        void RedrawBadge(string badgeId, int tier)
        {
            if (BadgeDrawer == null) return;
            for (int i = BadgeDrawer.childCount - 1; i >= 0; i--) SocialWindow.DestroySafe(BadgeDrawer.GetChild(i).gameObject);
            int qBase = 0;
            if (View != null && View.Page != null)
                qBase = View.Page.Q + (View is AllianceSearchTab ? AlliancesTab.QBandSearch : AlliancesTab.QBandMember);
            int t = tier > 0 ? tier : 1;
            if (AllianceBadgeArt.DrawTierFrame(BadgeDrawer, BadgeRect, t, "Frame", qBase + 2) == null)
                MenuDraw.Node(BadgeDrawer, "Frame", BadgeRect);
            if (AllianceBadgeArt.Draw(BadgeDrawer, BadgeRect, badgeId, "Badge", qBase + 3) == null)
                MenuDraw.Node(BadgeDrawer, "Badge", BadgeRect);
        }

        // ---------------------------------------------------------- Edit 三按钮（原版 OnToggleEditClicked / OnEditSave / OnEditCancel）
        /// <summary>`Edit button`：回填当前 group 的隐私/语言/描述并进入编辑态。</summary>
        public void BeginEdit()
        {
            if (Chrome == null || Editing) return;
            var g = SocialData.AllianceCurrentGroupSnapshot();
            if (g == null) return;
            int role = SocialData.SelfRoleId();
            if (role < 2) { LastEditError = "只有管理员或领袖可以修改联盟设置。"; return; }
            LastEditError = null;
            _cloudEditPending = false;
            Editing = true;
            if (Chrome.LangBox != null)
            {
                Chrome.LangBox.Close();
                int li = Array.IndexOf(SocialData.GroupLanguages, g.Region);
                Chrome.LangBox.SetValue(li);   // IndexOf：region 不在 14 项里时为 -1（原版同式）
            }
            if (Chrome.PrivBox != null)
            {
                Chrome.PrivBox.Close();
                Chrome.PrivBox.SetValue(g.Privacy == 1 ? 1 : 0);
            }
            Chrome.Apply(true, true);
            if (Chrome.DescInput != null) { Chrome.DescInput.EndEdit(false); Chrome.DescInput.SetValue((g.Desc ?? "").Trim()); }
        }

        /// <summary>`Cancel button`：退出编辑态、丢弃未提交改动（不写仓库、不落盘）。</summary>
        public void CancelEdit()
        {
            if (Chrome == null) return;
            bool wasEditing = Editing;
            Editing = false;
            _cloudEditPending = false;
            LastEditError = null;
            if (Chrome.LangBox != null) Chrome.LangBox.Close();
            if (Chrome.PrivBox != null) Chrome.PrivBox.Close();
            if (Chrome.DescInput != null) Chrome.DescInput.EndEdit(false);
            var g = SocialData.AllianceCurrentGroupSnapshot();
            if (g != null)
            {
                // 还原成当前 group 的真实值（下拉/描述下次进入编辑时也会重新回填）。
                if (Chrome.LangBox != null) Chrome.LangBox.SetValue(Array.IndexOf(SocialData.GroupLanguages, g.Region));
                if (Chrome.PrivBox != null) Chrome.PrivBox.SetValue(g.Privacy == 1 ? 1 : 0);
                if (Chrome.DescInput != null) Chrome.DescInput.SetValue((g.Desc ?? "").Trim());
                Chrome.Apply(false, SocialData.SelfRoleId() >= 2);
            }
            else Chrome.Apply(false, false);
            if (wasEditing) Debug.Log("[Alliance] `Cancel button`：退出改盟态并还原（原版 `AllianceView.OnEditCancel`）—— 未提交、未落盘。");
        }

        /// <summary>`Confirm button`：读 desc(Trim)/privacy/GroupLanguages[langIdx] → 本地权威 `UpdateCurrentGroup`。
        /// 成功：快照/摘要/落盘全部刷新、退出编辑态；失败：留在编辑态并给出原因。</summary>
        public void ConfirmEdit()
        {
            if (Chrome == null || !Editing) return;
            var g = SocialData.AllianceCurrentGroupSnapshot();
            if (g == null) { CancelEdit(); return; }
            string typed = Chrome.DescInput != null ? (Chrome.DescInput.Value ?? "").Trim() : (g.Desc ?? "");
            int privacy = g.Privacy;
            if (Chrome.PrivBox != null && Chrome.PrivBox.Value >= 0) privacy = Chrome.PrivBox.Value == 1 ? 1 : 0;
            string language = g.Region;
            if (Chrome.LangBox != null && Chrome.LangBox.Value >= 0 && Chrome.LangBox.Value < SocialData.GroupLanguages.Length)
                language = SocialData.GroupLanguages[Chrome.LangBox.Value];
            var res = SocialData.AllianceUpdateCurrentGroup(typed, privacy, language);
            if (res.Pending)
            {
                // 🔶 会话453：自有云在线 ⇒ alliance.op updateInfo 已发出、等待服务器确认（⛔ 不是成功、不是错误）：
                // 保持编辑态/现有文案，直到回包；ack 成功 ⇒ 桥投影并广播 ⇒ AlliancesTab.Refresh → ApplyGroup 退出编辑态并显示服务器真值；
                // 语义拒绝/未确认 ⇒ 桥弹错误横幅，这里仍停在编辑态（不丢输入），用户可重试或取消。
                LastEditError = null;
                _cloudEditPending = true;
                Debug.Log("[Alliance] 改盟设置已发给自有云，等待确认（opId=" + res.OpId + "）");
                return;
            }
            if (!res.Ok)
            {
                LastEditError = res.Error ?? "保存失败。";
                Debug.LogWarning("[Alliance] `Confirm button` 保存失败：" + LastEditError + "（留在编辑态，未落盘）");
                try { MessageToast.Show(LastEditError, false); } catch (Exception) { }
                return;
            }
            LastEditError = null;
            Editing = false;
            if (Chrome.LangBox != null) Chrome.LangBox.Close();
            if (Chrome.PrivBox != null) Chrome.PrivBox.Close();
            if (Chrome.DescInput != null) Chrome.DescInput.EndEdit(false);
            // 仓库的 AllianceChanged 已同步触发 ApplyGroup（重画摘要/描述/徽章并退编辑态）；这里再兜一次显隐。
            Chrome.Apply(false, SocialData.SelfRoleId() >= 2);
        }
    }
}
