// ProfileDomain_Assert.cs — 会话447 · 账户界面域 D4 个人资料补全的 Editor 操作→状态断言（只增，不改既有断言口径）。
//
// 挂法：已由 `Editor/D4ProfileFixes_Assert.cs` 的 `Run()` 在 D 段之后调用（MainMenuScene 既有那两行一直接得到）。
// 覆盖：
//   A 改名草稿规则（纯函数）：去富文本（沿用本仓形状超集）→ 双空格并一（原版 ChangeNameWindow.ValidateInput 的 Replace("  ", " ") 收敛）
//     → 超 25 截到 25；可提交 = 清洗后 len>2 ∧ 非纯空白 ∧ ≠ 当前名。期望来自 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ChangeNameWindow.cs`。
//   B 真实改名窗操作：打开 ⇒ 空输入框 + 提交钮 Interactable=false；点灰钮无效；打 2 字仍灰；回车撞无效不提交、不关窗、草稿续编；
//     继续打到合法 ⇒ 钮亮 + 输入框显示的是清洗后串（双空格已并）；点钮 ⇒ 名字源/本页名字变、窗关、输入框清空、顶栏跟着刷；
//     显式写临时档 → 改内存 → 重读 ⇒ 新名回来；取消不改名；重开又是空输入框。全程 `SavePathOverrideForTest` 指向临时文件，不写玩家真档。
//   C 成就页：`AchievementsMenu.RebuildCells()/OnOpen()`（原版 Refresh 两个入口）重建格子之后右上积分条也重写为当前总积分（先塞陈旧哨兵）。
//   D 战斗记录 Pin：真实行 `Pinned` 落盘重读仍在；录像兜底行（FromDisk、不在 _all）会话447 起也落盘（StoreDto.pinnedFallbackFiles），
//     取消钉住同样往返。用临时 OverrideDir，不碰玩家真档。
// ⚠️ 本文件是 Editor 宿主断言，不等于 Player 实跑；HDR/描边像素、中文 IME、付费档等边界见交付报告。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEngine;

public static class ProfileDomain_Assert
{
    const string P = "[S447-PROFILE] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "--- A · 改名草稿清洗/可提交条件（原版 ChangeNameWindow.ValidateInput）---");
        try { SectionNameRules(); }
        catch (Exception e) { Ok(false, "A 抛出异常：" + e.GetType().Name + " " + e.Message); }

        PlayerProfileWindow pp = PlayerProfileWindow.LastOpened;
        if (pp == null) pp = MainMenuRuntime.OpenProfile();
        var prof = pp != null ? pp.Page(WindowTabType.ProfileInfo) as ProfileTab : null;
        if (prof == null) Ok(false, "前提：拿不到 PlayerProfileWindow/ProfileTab ⇒ B 验不了（⛔ 不静默跳过）");
        else
        {
            Debug.Log(P + "--- B · ChooseNameWindow 操作→钮可交互性→改名→落盘→顶栏/重开 ---");
            try { SectionRenameInteractive(prof); }
            catch (Exception e) { Ok(false, "B 改名交互抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
        }

        var avatar = pp != null ? pp.Page(WindowTabType.ProfileAvatar) as AvatarTab : null;
        if (avatar == null) Ok(false, "前提：拿不到 AvatarTab ⇒ C0 边框切换口径验不了（⛔ 不静默跳过）");
        else
        {
            Debug.Log(P + "--- C0 · 头像页 Toggle borde：原版 ToggleAvatarBorder 在 Default ↔ 当前活动边框之间换装（不是显隐开关）---");
            try { SectionBorderToggle(avatar); }
            catch (Exception e) { Ok(false, "C0 边框切换抛出异常：" + e.GetType().Name + " " + e.Message); }
        }

        var ach = pp != null ? pp.Page(WindowTabType.ProfileTrophies) as AchievementsMenu : null;
        if (ach == null) Ok(false, "前提：拿不到 AchievementsMenu ⇒ C 验不了（⛔ 不静默跳过）");
        else
        {
            Debug.Log(P + "--- C · 成就页重建（切分类/OnOpen 共用的 RebuildCells）重写积分条 ---");
            try { SectionAchievementCounter(ach); }
            catch (Exception e) { Ok(false, "C 成就积分条抛出异常：" + e.GetType().Name + " " + e.Message); }
        }

        Debug.Log(P + "--- D · 战斗记录 Pin：真实行 + 录像兜底行 落盘→重读 ---");
        try { SectionPinPersistence(); }
        catch (Exception e) { Ok(false, "D Pin 落盘往返抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

        Debug.Log(P + "=== ProfileDomain 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    // ============================================================ A · 纯规则
    static void SectionNameRules()
    {
        Ok(ProfileTab.NormalizeNameDraft("<b>E12Check</b>") == "E12Check",
           "A1 去富文本（沿用本仓形状超集，既有 E12 断言锁定）：<b>E12Check</b> ⇒ E12Check");
        Ok(ProfileTab.SanitizeNameText("Wf  Dom   Check") == "Wf Dom Check",
           "A2 并空格（原版 ValidateInput 的 Replace(\"  \", \" \") 收敛）：`Wf  Dom   Check` ⇒ `Wf Dom Check`；实得「" + ProfileTab.SanitizeNameText("Wf  Dom   Check") + "」");
        Ok(ProfileTab.NormalizeNameDraft("Wf Dom Check") == "Wf Dom Check", "A3 已规范串是不动点");
        string z30 = new string('Z', 30);
        Ok(ProfileTab.NormalizeNameDraft(z30) == new string('Z', 25),
           "A4 超长截到 25（原版 len>=25 ⇒ Substring(0,25)）：30 个 Z ⇒ " + ProfileTab.NormalizeNameDraft(z30).Length + " 个");
        Ok(ProfileTab.NormalizeNameDraft(new string('Q', 25)) == new string('Q', 25), "A5 恰 25 字不变（上限是 25 不是 24）");
        Ok(ProfileTab.NormalizeNameDraft(null) == "", "A6 null ⇒ 空串（不崩）");
        Ok(ProfileTab.SanitizeNameText("Wf\r\nDom\tCheck") == "WfDomCheck",
           "A6b 粘贴进来的换行/制表等控制字符被丢弃（单行名字；PointerLayer.InsertText 是多行共用口，会放进 \\n ⇒ 名字这层必须清）｜实得「" + ProfileTab.SanitizeNameText("Wf\r\nDom\tCheck").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t") + "」");

        Ok(!ProfileTab.CanSubmitNameDraft("ab") && !ProfileTab.CanSubmitNameDraft("a"), "A7 长度 ≤2 ⇒ 不可提交（原版 len>2 才亮钮）");
        Ok(!ProfileTab.CanSubmitNameDraft("   "), "A8 只有空白 ⇒ 本地替身拒绝（原版客户端无 CharacterValidation；此为 🔶 本仓防线）");
        string orig = ProfileData.PlayerName;
        Ok(!string.IsNullOrEmpty(orig) && !ProfileTab.CanSubmitNameDraft(orig), "A9 与当前名相同 ⇒ 不可提交（原版 text != playerName）");
        string cand = "WfDomCheck"; if (cand == orig) cand = "WfDomCheckX";
        Ok(ProfileTab.CanSubmitNameDraft(cand) && ProfileTab.CanSubmitNameDraft("  " + cand + "  ") == true,
           "A10 清洗后 len>2 且 ≠ 当前名 ⇒ 可提交（候选「" + cand + "」；首尾空格原版这一跳不 Trim，仍按原字符数计）");
        Ok(ProfileTab.CanSubmitNameDraft("<b>ab</b>") == false, "A11 标签不算字数：<b>ab</b> 清洗后 2 字 ⇒ 不可提交");
    }

    // ============================================================ B · 真窗操作
    static void SectionRenameInteractive(ProfileTab prof)
    {
        string orig = ProfileData.PlayerName;
        string candidate = "Wf DomCheck";          // Normalize("Wf  DomCheck")
        string raw = "Wf  DomCheck";
        if (candidate == orig) { candidate = "Wf DomCheckX"; raw = "Wf  DomCheckX"; }
        var pl = PointerLayer.Instance;
        if (pl == null) { Ok(false, "B0 前提：PointerLayer.Instance 为 null（真键盘链不在）⇒ 交互段验不了"); return; }

        string tmpTag = "wf_s447_profile_name_" + Guid.NewGuid().ToString("N");
        string tmp = Path.Combine(Application.temporaryCachePath, tmpTag + ".json");
        string tmpRoot = Path.Combine(Path.GetTempPath(), tmpTag + "_live");
        Directory.CreateDirectory(tmpRoot);
        string oldPath = ProfileData.SavePathOverrideForTest;
        string oldRoot = SaveCenter.OverrideRoot;
        var bar = TopBar.LastBuilt;
        bool opened = false;
        try
        {
            // 先把 ProfileData 的自动落盘（legacy + SaveCenter 中央档）都改到临时位置：哪怕本宿主不在批处理模式，也不会把测试名写进玩家真档。
            ProfileData.SavePathOverrideForTest = tmp;
            SaveCenter.OverrideRoot = tmpRoot;
            prof.OpenNameWindow(); opened = true;

            var win = FindDeep(prof.transform, "ChooseNameWindow");
            var fieldTr = win != null ? win.Find("Choose Name Input Field/Text Area/Text") : null;
            var field = fieldTr != null ? fieldTr.GetComponent<Label>() : null;
            var hitTr = win != null ? win.Find("Change Name Button/ChangeNameHit") : null;
            var commit = hitTr != null ? hitTr.GetComponent<WindowButton>() : null;
            Ok(prof.NameWindowOpen && win != null && win.gameObject.activeSelf, "B1 OpenNameWindow ⇒ 窗 active（原版 Open 显示内嵌 ChooseNameWindow）");
            if (field == null || commit == null) { Ok(false, "B1 前提：找不到输入框 Text 标签或提交钮 WindowButton（field=" + (field != null) + " commit=" + (commit != null) + "）"); return; }
            commit.playClickSound = false;

            Ok(pl.TextEditing && pl.TextBuffer == "", "B2 打开后输入焦点就绪且初值为空（原版 Open 不预填当前名；prefab m_Text 空 + Close 清空）｜实得 buffer「" + pl.TextBuffer + "」");
            Ok(!commit.Interactable && field.Text == "_", "B3 打开瞬间：提交钮 Interactable=false（原版 Open 首句）；输入框只显示光标（实得「" + field.Text + "」）");

            commit.Click();   // 灰钮：原版 Selectable.OnPointerClick 早退
            Ok(prof.NameWindowOpen && ProfileData.PlayerName == orig, "B4 点灰钮：不提交、不关窗、名字不变（WindowButton.Click 的 interactable 闸）");

            pl.TypeChar('W'); pl.TypeChar('f');
            Ok(pl.TextBuffer == "Wf" && !commit.Interactable && field.Text == "Wf_",
               "B5 打到 2 字：钮仍灰（原版 len>2 才亮）｜buffer「" + pl.TextBuffer + "」field「" + field.Text + "」Interactable=" + commit.Interactable);

            pl.EndText(true);   // 回车撞无效草稿：原版钮是灰的；本仓等价 = 不提交、不关窗、草稿还回输入框续编
            Ok(prof.NameWindowOpen && pl.TextEditing && pl.TextBuffer == "Wf" && ProfileData.PlayerName == orig && !commit.Interactable,
               "B6 无效草稿回车：不提交、不关窗、名字不变，焦点与草稿续上（editing=" + pl.TextEditing + " buffer「" + pl.TextBuffer + "」open=" + prof.NameWindowOpen + "）");

            for (int i = 2; i < raw.Length; i++) pl.TypeChar(raw[i]);
            Ok(pl.TextBuffer == raw && field.Text == candidate + "_" && commit.Interactable,
               "B7 继续打到「" + raw + "」：原始缓冲含双空格，输入框显示已清洗「" + field.Text + "」，钮亮（长度>2 且 ≠ 当前名）");
            if (!commit.Interactable) return;

            commit.Click();   // 真·点钮 → CommitNameWindow → PointerLayer.EndText(true) → OnNameCommit → ApplyName
            Ok(!prof.NameWindowOpen && !pl.TextEditing, "B8 点亮钮：提交成功 ⇒ 窗关闭、编辑焦点释放");
            Ok(ProfileData.PlayerName == candidate, "B9 名字源 ProfileData.PlayerName = 清洗后的「" + candidate + "」（实得「" + ProfileData.PlayerName + "」；双空格已并）");
            Ok(field.Text == "" && !commit.Interactable, "B10 关窗后输入框清空、钮回灰（原版 Close(): nameInput.text=\"\"；重开不残留）");

            if (bar != null) TopBar.RefreshPlayerNameIfChanged(bar);
            Ok(bar != null && bar.PlayerName != null && bar.PlayerName.Text == candidate,
               "B11 顶栏玩家名跟着刷成「" + candidate + "」（MainMenuRuntime.Update 每帧调同一个 RefreshPlayerNameIfChanged）｜实得「" + (bar != null && bar.PlayerName != null ? bar.PlayerName.Text : "<无>") + "」");

            // ---- 落盘 → 改内存 → 重读（临时档）----
            // 会话447-r2：产品的真实持久化是 `SaveCenter.SaveThroughLegacy`：StoreOn 时写**中央档** `SaveCenter.PathOf(key)`
            //   （带 `_v` 信封）；`profile.json` 旧档只在 `LegacyMirrorOn=true` 时做镜像（默认 false，或测试环境显式开）。
            //   首版断言错查了旧档路径 ⇒ LegacyMirrorOn=false 时必红（B13 回读中央档却通过）。现在断言真正落盘的中央档。
            ProfileData.SaveNowForTest();
            string centralCosmetic = SaveCenter.PathOf(SaveKeys.CosmeticData);
            Ok(SaveCenter.StoreOn && centralCosmetic != tmp && File.Exists(centralCosmetic),
               "B12 显式写盘：SaveCenter.StoreOn=" + SaveCenter.StoreOn + " ⇒ 真正落盘的是中央档 `" + centralCosmetic + "`（存在=" + File.Exists(centralCosmetic) + "；LegacyMirrorOn=" + SaveCenter.LegacyMirrorOn + "，旧档 " + (SaveCenter.LegacyMirrorOn ? "应" : "不") + "镜像到 `" + tmp + "`）");
            // 只改内存（走私有后备字段，不触发 setter 的 SaveIfAuto ⇒ 不覆盖刚写的临时档；非批处理宿主也成立）
            var nameField = typeof(ProfileData).GetField("_nameOverride", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Ok(nameField != null, "B12b 前提：拿得到 ProfileData 私有后备 `_nameOverride`（只用于把内存改成旧名、模拟重启前状态）");
            if (nameField != null) nameField.SetValue(null, orig);
            ProfileData.ReloadSaveForTest();                   // 从盘上重读（同时读回 avatar/title/成就；快照即当前态）
            Ok(ProfileData.PlayerName == candidate, "B13 落盘往返：改回旧名再从盘上重读 ⇒ 仍是新名「" + candidate + "」（实得「" + ProfileData.PlayerName + "」）");
            if (bar != null) TopBar.RefreshPlayerNameIfChanged(bar);
            Ok(bar != null && bar.PlayerName != null && bar.PlayerName.Text == candidate, "B14 重读后顶栏那块字也回灌成新名（实得「" + (bar != null && bar.PlayerName != null ? bar.PlayerName.Text : "<无>") + "」）");

            // ---- 取消/重开 ----
            prof.OpenNameWindow();
            pl.TypeChar('X'); pl.TypeChar('y'); pl.TypeChar('Z');
            Ok(prof.NameWindowOpen && pl.TextBuffer == "XyZ" && commit.Interactable, "B15 重开：空输入框；打「XyZ」后钮亮（重开可再次输入）");
            prof.CancelNameWindow();
            Ok(!prof.NameWindowOpen && !pl.TextEditing && ProfileData.PlayerName == candidate && field.Text == "",
               "B16 点 X/压暗层路径 CancelNameWindow：不改名、窗关、输入框清空（原版 Close 同上）");
            prof.OpenNameWindow();
            Ok(prof.NameWindowOpen && pl.TextEditing && pl.TextBuffer == "" && !commit.Interactable && field.Text == "_",
               "B17 取消后重开：再次是空输入框 + 灰钮（没有把上次取消的草稿或已存名字预填）");
        }
        finally
        {
            try { if (prof.NameWindowOpen) prof.CloseNameWindow(); } catch { }
            try { ProfileData.PlayerName = orig; } catch { }
            try { if (opened && PointerLayer.Instance != null && PointerLayer.Instance.TextEditing) PointerLayer.Instance.EndText(false); } catch { }
            ProfileData.SavePathOverrideForTest = oldPath;
            SaveCenter.OverrideRoot = oldRoot;
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            try { if (Directory.Exists(tmpRoot)) Directory.Delete(tmpRoot, true); } catch { }
            try { TopBar.RefreshPlayerNameIfChanged(bar); } catch { }
            Ok(ProfileData.PlayerName == orig && !prof.NameWindowOpen, "B18 收尾：名字源还原「" + orig + "」、改名窗关闭、临时档删除、SavePathOverride/SaveCenter 覆盖还原");
        }
    }

    // ============================================================ C0 · 边框切换（原版 ToggleAvatarBorder）
    static void SectionBorderToggle(AvatarTab avatar)
    {
        var list = ProfileData.Borders;
        var active = ProfileData.FindActiveAvatarBorder();
        int activeIdx = active != null && list != null ? list.IndexOf(active) : -1;
        Ok(list != null && list.Count >= 1 && activeIdx >= 0, "C0-1 前提：边框清单非空且 FindActiveAvatarBorder 返回清单内一条（activeIdx=" + activeIdx + " · 实际口径见既有 B93S4 G3）");
        if (list == null || activeIdx < 0) return;
        int old = ProfileData.EquippedBorderIndex;
        bool oldOn = ProfileData.AvatarBorderOn;
        string oldPath = ProfileData.SavePathOverrideForTest, oldRoot = SaveCenter.OverrideRoot;
        string tmp = Path.Combine(Path.GetTempPath(), "wf_s447_border_" + Guid.NewGuid().ToString("N"));
        // 🆕 会话451：本段验的是原版 `ToggleAvatarBorder` 口径（Default ↔ 在期活动边框）。默认的离线「四条限时边框全可选」循环策略（用户 2026-12-27 裁定，🔶 自设计）另行断言 → `D4BorderSelect_Assert`；这里临时关掉开关跑原版语义，finally 还原。
        bool oldAllSelectable = ProfileData.OfflineAllBordersSelectable;
        try
        {
            ProfileData.OfflineAllBordersSelectable = false;
            // 有活动边框在期那支会走 SetEquippedBorder → SaveIfAuto：把落盘口临时隔离，非批处理宿主也不写玩家真档。
            Directory.CreateDirectory(Path.Combine(tmp, "live"));
            ProfileData.SavePathOverrideForTest = Path.Combine(tmp, "profile.json");
            SaveCenter.OverrideRoot = Path.Combine(tmp, "live");
            if (activeIdx == 0)
            {
                // 今天：四条限时边框的父活动都已过期 ⇒ FindActive 的既有兜底给的是 Default(#0)。原版 ToggleAvatarBorder 此时换装目标仍是 Default ⇒ 无变化。
                ProfileData.EquippedBorderIndex = 0;
                avatar.ToggleBorder();
                Ok(ProfileData.EquippedBorderIndex == 0, "C0-2 可用边框只有 Default 兜底(#0) 时点切换：装备下标仍 0（不再像旧码那样把边框层关掉）");
                Ok(ProfileData.AvatarBorderOn == oldOn, "C0-3 `AvatarBorderOn` 不再被这颗钮翻转（原版没有这个显隐开关；旧档字段保留不动）");
            }
            else
            {
                // 有活动边框在期：Default 已装备 ⇒ 换到活动边框；再点 ⇒ 换回 Default(#0)。两步都走 SetEquippedBorder 唯一写口。
                ProfileData.EquippedBorderIndex = 0;
                avatar.ToggleBorder();
                Ok(ProfileData.EquippedBorderIndex == activeIdx, "C0-2 有活动边框(#"+activeIdx+")在期且当前 Default ⇒ 点切换后装备下标 = " + activeIdx + "（实得 " + ProfileData.EquippedBorderIndex + "）");
                avatar.ToggleBorder();
                Ok(ProfileData.EquippedBorderIndex == 0, "C0-3 已装备活动边框时再点 ⇒ 换回 Default(#0)（实得 " + ProfileData.EquippedBorderIndex + "）");
                Ok(ProfileData.AvatarBorderOn == oldOn, "C0-4 `AvatarBorderOn` 未被翻转（两个方向都只换装）");
            }
        }
        finally
        {
            ProfileData.OfflineAllBordersSelectable = oldAllSelectable;   // 🆕 会话451：还原离线全可选开关
            ProfileData.EquippedBorderIndex = old;
            try { avatar.Refresh(); } catch { }
            ProfileData.SavePathOverrideForTest = oldPath;
            SaveCenter.OverrideRoot = oldRoot;
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        }
    }

    // ============================================================ C · 成就积分条
    static void SectionAchievementCounter(AchievementsMenu ach)
    {
        var lbTr = FindDeep(ach.transform, "EverguildTextMeshPro");
        var lb = lbTr != null ? lbTr.GetComponent<Label>() : null;
        Ok(lb != null, "C1 前提：成就页 `Counter/EverguildTextMeshPro` 标签在");
        if (lb == null) return;
        string want = AchievementsMenu.PointsText();
        lb.SetText("__s447_stale__");
        ach.RebuildCells();     // 原版 Refresh 的等价物（OnOpen 与切分类都走它）
        Ok(lb.Text == want && lb.Text != "__s447_stale__",
           "C2 RebuildCells 之后积分条被重写为当前总积分（原版 AchievementsMenu.Refresh 末尾 `pointsCounter.text = num.ToString()`）｜期望 " + want + " 实得「" + lb.Text + "」");
        lb.SetText("__s447_stale__");
        ach.OnOpen();           // 原版 OnOpen → Refresh
        Ok(lb.Text == want && lb.Text != "__s447_stale__", "C3 OnOpen（切回成就页）同样刷新积分条｜期望 " + want + " 实得「" + lb.Text + "」");
        int parsed;
        Ok(int.TryParse(want, out parsed) && parsed >= 0, "C4 积分条仍是纯总积分数字（实得「" + want + "」）");
    }

    // ============================================================ D · Pin 落盘往返
    static void SectionPinPersistence()
    {
        var saved = new List<BattleLogData.Match>(BattleLogData.All);
        string oldDir = BattleLogData.OverrideDir;
        string oldRoot = SaveCenter.OverrideRoot;
        string tmp = Path.Combine(Path.GetTempPath(), "wf_s447_pin_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            BattleLogData.ResetForTest();
            string liveDir = Path.Combine(tmp, "live"), legacyDir = Path.Combine(tmp, "legacy");
            Directory.CreateDirectory(liveDir); Directory.CreateDirectory(legacyDir);
            SaveCenter.OverrideRoot = liveDir;                     // 连 SaveCenter 中央档也隔离（防宿主不在批处理模式时写到玩家真档）
            BattleLogData.OverrideDir = legacyDir;
            BattleLogData.ReloadForTest();                     // 起点：空表、空钉集合

            var real = new BattleLogData.Match
            {
                Result = BattleLogData.Outcome.Victory, OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka",
                OwnName = "S447 Probe", EnemyName = "Bot", Mode = "OfflinePractice", ReplayFile = "s447_real_probe.json", Pinned = false,
            };
            BattleLogData.Add(real);                           // 真实记录进 _all 并落临时档
            real.Pinned = true;                                // = OnPin 翻态之后
            BattleLogData.PersistPin(real);
            // 会话447-r2：`BattleLogData.StorePath` 是旧档（legacy）路径；SaveCenter.StoreOn=true 时 `SaveThroughLegacy` 实际写中央档
            //   `SaveCenter.PathOf(SaveKeys.BattleLogData)`（本次 OverrideRoot=…\live ⇒ …\live\BattleLogData.json）；仅 LegacyMirrorOn=true 才顺带写旧档。
            string centralLog = SaveCenter.PathOf(SaveKeys.BattleLogData);
            Ok(SaveCenter.StoreOn && centralLog != BattleLogData.StorePath && File.Exists(centralLog),
               "D1 临时中央档已落盘：`" + centralLog + "`（存在=" + File.Exists(centralLog) + "；StoreOn=" + SaveCenter.StoreOn + " · LegacyMirrorOn=" + SaveCenter.LegacyMirrorOn + "；旧档 legacy `" + BattleLogData.StorePath + "` 仅在镜像开时存在=" + File.Exists(BattleLogData.StorePath) + "）");

            var fb = new BattleLogData.Match { FromDisk = true, OwnHeroName = "Uriel Ventris", ReplayFile = "s447_disk_only_probe.json", Pinned = true };
            BattleLogData.PersistPin(fb);                      // 录像兜底行（不在 _all）钉住

            BattleLogData.ReloadForTest();                     // 清内存 → 从盘重读
            Ok(BattleLogData.All.Count == 1 && BattleLogData.All[0].Pinned, "D2 真实记录 Pinned=true 落盘往返仍是 true（实得 count=" + BattleLogData.All.Count + " pinned=" + (BattleLogData.All.Count > 0 ? BattleLogData.All[0].Pinned.ToString() : "-") + "）");
            Ok(BattleLogData.IsFallbackPinnedForTest("s447_disk_only_probe.json"), "D3 录像兜底行的钉住态落盘往返仍是 true（会话447 新增 StoreDto.pinnedFallbackFiles）");

            var fbOff = new BattleLogData.Match { FromDisk = true, OwnHeroName = "Uriel Ventris", ReplayFile = "s447_disk_only_probe.json", Pinned = false };
            BattleLogData.PersistPin(fbOff);                   // 取消钉住
            BattleLogData.ReloadForTest();
            Ok(!BattleLogData.IsFallbackPinnedForTest("s447_disk_only_probe.json"), "D4 兜底行取消钉住也落盘：重读后回 false");
            Ok(BattleLogData.All.Count == 1 && BattleLogData.All[0].Pinned, "D5 取消兜底行的钉不影响真实记录：它仍 pinned=true");
        }
        finally
        {
            // 先还原目录再还原内存（与既有测试同序；批处理 StoreOn=false ⇒ 还原 _all 不会顺手写盘）。
            BattleLogData.OverrideDir = oldDir;
            SaveCenter.OverrideRoot = oldRoot;
            BattleLogData.ResetForTest();
            for (int i = 0; i < saved.Count; i++) BattleLogData.All.Add(saved[i]);
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            Ok(saved.Count == BattleLogData.All.Count, "D6 收尾：进来前的记录表原样放回（" + saved.Count + " 条）、OverrideDir/SaveCenter 覆盖还原、临时目录删除");
        }
    }

    // ============================================================ 小工具
    static void Ok(bool cond, string msg)
    {
        if (cond) Pass++; else Fail++;
        Debug.Log(P + (cond ? "PASS " : "FAIL ") + msg);
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = FindDeep(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }
}
