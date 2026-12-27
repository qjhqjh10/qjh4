// TopBarBorder_Assert.cs — 会话447 · 资料域收尾：顶栏「本人头像边框」跟随已装备边框（原版 `PlayerProfileUIController` ↔ `AvatarDisplay.ChangeBorder`）
//
// ============================ 它盯的是什么 ============================
// 原版（只读反编译，`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/` + `d:/2/tools/decomp_full/`）：
//   · 顶栏 `Upper bar/Player Profile` 上的 `PlayerProfileUIController` 持有 `AvatarDisplay avatar`（`PlayerProfileUIController.cs:6`）；
//   · `Initialize` 读 `PlayerAvatarDataManager.PlayerAvatarBorder` 非空 ⇒ `avatar.ChangeBorder(playerAvatarBorder)`
//     （`PlayerProfileUIController.cs:73-78`；`PlayerProfileUIController__Initialize.c:79-98`），并订阅
//     `PlayerAvatarDataManager.OnAvatarBorderChanged += SetProfileAvatarBorder`（同 ILSpy `:87-90` / `.c:113-118`）；
//   · `SetProfileAvatarBorder(newBorder)`：非空 ⇒ `avatar.ChangeBorder(newBorder)`（ILSpy `:170-176`；`.c:14-26`）；
//   · `SaveAvatarBorder` 在服务器回执成功后 `m_OnAvatarBorderChanged?.Invoke(border)`（`PlayerAvatarDataManager.cs:1743-1753`）；
//   · `AvatarDisplay.ChangeBorder` 只做 `avatarHolder.sprite = border.Image; avatarHolder.enabled = (sprite != null)`（`AvatarDisplay.cs:262-282`）。
//   ⇒ 顶栏盾框 = 已装备边框的图（Default ↔ 活动边框），首建与换装两拍都要对。
//
// 旧缺口（本断言锁住它不再回来）：`Shell/TopBar.cs` 原来 `Rect(av, "Player_Profile_Border", …)` 写死 Default，
//   之后没有任何刷新 ⇒ 换边框后顶栏永远停在旧框，直到整壳重建。
//
// 覆盖（全用**生产同一个入口** `TopBar.Build` / `TopBar.RefreshTopAvatarIfChanged`，真 `ImageQuad.Texture` 读回）：
//   A 前提：两张原版边框图（`Player_Profile_Border` / `Player_Profile_Border_Gold`，均 256×286）走 `CardArt.MenuUi` 真取到。
//   B 首建（下标 0 = Default）：`Parts.TopAvatarBorder.Texture` == Default 贴图引用、快照 == `Player_Profile_Border`。
//   C 换装活动边框（金框）：把 `ECReleaseScoring` 等限时边框的父活动期窗**临时挪到含今天**（同 B94B10_Assert G2 的夹具口径；
//     不跳过原版的过期扫描），走唯一写口 `ProfileData.SetEquippedBorder(k)` ⇒ 调 `RefreshTopAvatarIfChanged` ⇒
//     同一颗 ImageQuad 的 `Texture` 换成 Gold 贴图引用、`BorderArtShown` 推进；几何/队列/命中钮对象不变；名牌/头像缓存不受影响。
//   D 切回 Default（`SetEquippedBorder(0)`）⇒ 刷新 ⇒ 贴图引用还原为 Default。
//   E 既有边界：已装备的活动边框父活动过期 ⇒ 读口 `RefreshExpiredBorders` 卸回下标 0 ⇒ 刷新后贴图回 Default（不显示过期金框）。
//   F 「重启读档首建」：活动期内装备金框 → `SaveNowForTest` 写**临时档** → 内存下标清零 → `ReloadSaveForTest` 读回 k →
//     重新 `TopBar.Build` 一棵新顶栏（不调任何刷新）⇒ 首建贴图已是 Gold。
//
// 宿主（独立入口；⛔ 不改 MainMenuScene / ShellScene / D4ProfileFixes_Assert 等大宿主）：
//   `-executeMethod TopBarBorder_Assert.Run`
//   · 自建临时 GameObject 根（原点）+ `TopBar.Build`，收尾 `DestroyImmediate` 并还原 `TopBar.LastBuilt`。
//   · 存档全程改道：`ProfileData.SavePathOverrideForTest` → 临时 `profile.json`，`SaveCenter.OverrideRoot` → 临时目录；`finally` 还原并删临时目录。
//   · 父活动期窗（`LiveOpsLocalEvent.EndMs/ExpireMs`）是 `LiveOpsLocalCatalog` 静态共享数据：`finally` 逐值还原。
//   · 失败时 `throw` ⇒ `-executeMethod` 批处理能拿到非 0 退出码（⛔ 不静默假绿）。
//   ⚠️ 本文件只是 Editor 侧操作→状态断言；**像素观感 / 真机手感 / 真实点击链需主对话实跑**（见交付.md）。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEngine;

/// <summary>会话447：顶栏头像边框跟随已装备边框（Default ↔ 活动金框 · 过期回落 · 重启首建）的独立断言入口。</summary>
public static class TopBarBorder_Assert
{
    const string P = "[S447-TOPBAR] ";
    const string DefaultArt = "Player_Profile_Border";          // = AvatarTab.ArtBorder（原版 Default 边框 art，空格归一）
    const string GoldArt = "Player_Profile_Border_Gold";        // 原版 4 条限时活动边框共用的 art（"Player Profile Border Gold"）
    const long DayMs = 86400000L;

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    static readonly List<string> _failures = new List<string>();

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "✓ " + msg); }
        else { Fail++; _failures.Add(msg); Debug.LogError(P + "✗ " + msg); }
    }

    static long NowMs()
    {
        // 与读口同一个钟：`ProfileData.EquippedBorder` → `RefreshExpiredBorders(LiveOpsLocalCatalog.NowUtc)`（后者委托 LiveOpsClock）。
        return (long)(LiveOpsLocalCatalog.NowUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
    }

    /// <summary>入口：`-executeMethod TopBarBorder_Assert.Run`。有失败 ⇒ 抛异常（批处理非 0 退出）。</summary>
    public static void Run()
    {
        Pass = 0; Fail = 0; _failures.Clear();
        Debug.Log(P + "--- 顶栏本人头像边框：已装备边框（Default ↔ 活动金框）→ ImageQuad 贴图 / 过期回落 / 重启首建 ---");
        try { RunCore(); }
        catch (Exception e) { Ok(false, "未捕获异常：" + e.GetType().Name + "：" + e.Message + "\n" + e.StackTrace); }
        Debug.Log(P + "=== TopBarBorder 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
        if (Fail > 0) throw new Exception(P + Fail + " 条失败：" + string.Join(" ｜ ", _failures.ToArray()));
    }

    static void RunCore()
    {
        // ---------- 现场快照（finally 逐项还原） ----------
        int oldIndex = ProfileData.EquippedBorderIndex;
        string oldPath = ProfileData.SavePathOverrideForTest;
        string oldRoot = SaveCenter.OverrideRoot;
        string oldMirror = SaveCenter.LegacyMirrorPathOf(SaveKeys.CosmeticData);   // `SaveThroughLegacy` 会登记双写目标（= 临时档）；收尾改回原值/撤销
        TopBar.Parts keepLastBuilt = TopBar.LastBuilt;
        string tag = "wf_s447_topbar_border_" + Guid.NewGuid().ToString("N");
        string tmpDir = Path.Combine(Path.GetTempPath(), tag);
        string tmpProfile = Path.Combine(Application.temporaryCachePath, tag + "_profile.json");
        GameObject root1 = null, root2 = null;
        LiveOpsLocalEvent ev = null;
        long oldEndMs = 0, oldExpireMs = 0, oldStartMs = 0;
        bool evMoved = false;
        // 🆕 会话451：本宿主验的是原版限时边框口径（父活动过期 ⇒ 读口卸回 Default）。默认的离线「四条限时边框全可选」策略（用户 2026-12-27 裁定，🔶 自设计 ⇒ `ProfileData.OfflineAllBordersSelectable == true`）下读口不再卸下；这里临时关掉开关跑原版语义（覆盖 E3/E4），finally 还原。
        bool oldAllSelectable = ProfileData.OfflineAllBordersSelectable;

        try
        {
            ProfileData.OfflineAllBordersSelectable = false;
            Directory.CreateDirectory(tmpDir);
            ProfileData.SavePathOverrideForTest = tmpProfile;
            SaveCenter.OverrideRoot = tmpDir;

            // ---------- A 前提 ----------
            var list = ProfileData.Borders;
            Ok(list != null && list.Count >= 2, "A0 前提：`ProfileData.Borders` ≥ 2 条（实测 " + (list == null ? -1 : list.Count) + "）");
            if (list == null || list.Count < 2) return;
            Ok(AvatarTab.ArtBorder == DefaultArt, "A1 前提：`AvatarTab.ArtBorder` == `" + DefaultArt + "`（实测 `" + AvatarTab.ArtBorder + "`）");

            int k = -1;
            for (int i = 1; i < list.Count; i++)
            {
                string ai = list[i] != null && list[i].art != null ? list[i].art.Replace(' ', '_') : "";
                if (ai != GoldArt) continue;
                if (string.IsNullOrEmpty(list[i].pe)) continue;
                if (LiveOpsLocalCatalog.Find(list[i].pe) == null) continue;
                k = i; break;
            }
            Ok(k >= 0, "A2 前提：清单里有一条 art=`" + GoldArt + "` 且父活动在本地目录里的边框（实测下标 " + k + "）");
            if (k < 0) return;
            var bi = list[k];
            ev = LiveOpsLocalCatalog.Find(bi.pe);
            oldStartMs = ev.StartMs; oldEndMs = ev.EndMs; oldExpireMs = ev.ExpireMs;

            Texture texDefault = CardArt.MenuUi(DefaultArt);
            Texture texGold = CardArt.MenuUi(GoldArt);
            Ok(texDefault != null, "A3 前提：`CardArt.MenuUi(\"" + DefaultArt + "\")` 取到原版 Default 边框图（" + (texDefault != null ? texDefault.width + "×" + texDefault.height : "null") + "）");
            Ok(texGold != null, "A4 前提：`CardArt.MenuUi(\"" + GoldArt + "\")` 取到原版活动金框贴图（" + (texGold != null ? texGold.width + "×" + texGold.height : "null") + "）");
            Ok(texDefault != null && texGold != null && !ReferenceEquals(texDefault, texGold),
               "A5 前提：两张是不同的贴图对象（否则「换图」不可观测）");
            if (texDefault == null || texGold == null) return;

            Ok(ProfileData.SetEquippedBorder(0), "A6 前提：`SetEquippedBorder(0)` 写入成功（清单非空）");
            Ok(ProfileData.EquippedBorderIndex == 0 && AvatarTab.BorderArtName() == DefaultArt,
               "A7 前提：起点已装备 Default ⇒ `BorderArtName()` == `" + DefaultArt + "`（实测 `" + AvatarTab.BorderArtName() + "`）");

            // ---------- B 首建（Default） ----------
            var missing1 = new List<string>();
            root1 = new GameObject("WfTopBarBorderAssert_Default");
            TopBar.Parts parts = TopBar.Build(root1.transform, delegate(string n) { missing1.Add(n); });
            Ok(parts != null && parts.Root != null, "B0 顶栏夹具 `TopBar.Build` 建出来了（临时根，原点）");
            if (parts == null || parts.Root == null) return;
            Ok(parts.TopAvatarBorder != null, "B1 顶栏 `Avatar Item Small/Border` 的 ImageQuad 建出来了（`Parts.TopAvatarBorder`；缺图上报=[" + string.Join(",", missing1.ToArray()) + "]）");
            if (parts.TopAvatarBorder == null) return;

            var quad0 = parts.TopAvatarBorder;
            var hit0 = parts.ProfileHit;
            float w0 = quad0.WorldW, h0 = quad0.WorldH;
            int q0 = quad0.RenderQueue;
            Ok(ReferenceEquals(quad0.Texture, texDefault) && parts.BorderArtShown == DefaultArt,
               "B2 ★ 首建（下标 0=Default）：顶栏 Border 贴图 == `CardArt.MenuUi(\"" + DefaultArt + "\")` 同一对象，快照=`" + (parts.BorderArtShown ?? "<null>") + "`");
            Ok(quad0.gameObject.name == "Border" && quad0.gameObject.activeSelf && q0 == TopBar.QBarAvatarFrame,
               "B3 首建：节点名 `Border`、active、渲染队列 == QBarAvatarFrame(" + TopBar.QBarAvatarFrame + "，实测 " + q0 + ")");
            Ok(Mathf.Abs(w0 / h0 - 256f / 286f) < 0.01f && w0 > 0f && h0 > 0f,
               "B4 首建：盾框保宽高比（WorldW/WorldH=" + (h0 > 0f ? (w0 / h0).ToString("F4") : "NaN") + "，原版贴图 256/286=" + (256f / 286f).ToString("F4") + "）");
            Ok(hit0 != null && ReferenceEquals(hit0.gameObject, quad0.gameObject),
               "B5 首建：`Parts.ProfileHit` 挂在同一颗 Border quad 上（换图不得换掉命中钮）");
            if (hit0 == null) return;

            // 头像 / 名牌缓存基线（本断言只动边框，这两样刷新一拍后必须原样）
            var avQuad = parts.TopAvatar;
            var avTexBefore = avQuad != null ? avQuad.Texture : null;
            int avIdxBefore = parts.AvatarIndex;
            string nameBefore = parts.PlayerName != null ? parts.PlayerName.Text : null;

            // ---------- C 换装活动边框（金框）→ 刷新 ----------
            ev.StartMs = oldStartMs > 0 && oldStartMs < NowMs() ? oldStartMs : Math.Min(oldStartMs == 0 ? NowMs() - DayMs : oldStartMs, NowMs() - DayMs);
            ev.EndMs = NowMs() + DayMs;
            ev.ExpireMs = NowMs() + DayMs; evMoved = true;
            string why0;
            Ok(ProfileData.IsBorderUsable(bi, LiveOpsLocalCatalog.NowUtc, out why0),
               "C0 前提（夹具）：把 `" + bi.pe + "` 的期窗临时挪到含今天 ⇒ 该边框此刻可用（" + (why0 ?? "可用") + "）");

            bool setK = ProfileData.SetEquippedBorder(k);
            Ok(setK && ProfileData.EquippedBorderIndex == k, "C1 ★ 走唯一写口 `SetEquippedBorder(" + k + ")` 成功，下标实得 " + ProfileData.EquippedBorderIndex);
            Ok(ProfileData.EquippedBorderArtName == GoldArt && AvatarTab.BorderArtName() == GoldArt,
               "C2 ★ 已装备图名 == `" + GoldArt + "`（`EquippedBorderArtName`=`" + (ProfileData.EquippedBorderArtName ?? "<null>") + "`；`BorderArtName`=`" + AvatarTab.BorderArtName() + "`）");

            int missingBefore = missing1.Count;
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });

            Ok(ReferenceEquals(quad0.Texture, texGold) && !ReferenceEquals(quad0.Texture, texDefault),
               "C3 ★ 刷新后顶栏 Border 的 `ImageQuad.Texture` 已切到金框贴图对象（实得 `" + (quad0.Texture != null ? quad0.Texture.name : "null") + "`；🧨 仍写死 Default / 不刷新 ⇒ 红）");
            Ok(parts.BorderArtShown == GoldArt, "C4 快照 `BorderArtShown` 推进到 `" + GoldArt + "`（实得 `" + (parts.BorderArtShown ?? "<null>") + "`）");
            Ok(ReferenceEquals(parts.TopAvatarBorder, quad0) && ReferenceEquals(parts.ProfileHit, hit0) && quad0.gameObject.activeSelf,
               "C5 就地换图：同一颗 ImageQuad、同一颗命中钮、仍 active（⛔ 不是销毁重建）");
            Ok(quad0.RenderQueue == q0 && q0 == TopBar.QBarAvatarFrame, "C6 渲染队列不被换图改动（仍 " + quad0.RenderQueue + "）");
            Ok(Mathf.Abs(quad0.WorldW - w0) < 0.01f && Mathf.Abs(quad0.WorldH - h0) < 0.01f
               && Mathf.Abs(quad0.WorldW / quad0.WorldH - 256f / 286f) < 0.01f,
               "C7 几何不变（WorldW " + w0.ToString("F3") + "→" + quad0.WorldW.ToString("F3") + " · WorldH " + h0.ToString("F3") + "→" + quad0.WorldH.ToString("F3") + "；keepAspect=true 只换贴图）");
            Ok(missing1.Count == missingBefore, "C8 换金框这张图走 `CardArt.MenuUi` 真取到、无缺图上报（新增缺图 " + (missing1.Count - missingBefore) + " 条）");
            Ok(parts.PlayerName != null && parts.PlayerName.Text == nameBefore && nameBefore == ProfileData.PlayerName,
               "C9 名牌刷新不受影响（仍是「" + (nameBefore ?? "<null>") + "」）");
            if (avQuad != null)
                Ok(ReferenceEquals(avQuad.Texture, avTexBefore) && parts.AvatarIndex == avIdxBefore && parts.TopAvatar == avQuad,
                   "C10 立绘缓存不受影响（同一 quad/同一贴图/同一 AvatarIndex=" + avIdxBefore + "）");
            else
                Debug.Log(P + "· C10 立绘 quad 本环境未建（缺立绘贴图，与本断言无关）⇒ 只验了名牌/边框两路共存");

            // C11 幂等：没有新变化时再刷一拍不换对象、不产生缺图
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });
            Ok(ReferenceEquals(quad0.Texture, texGold) && parts.BorderArtShown == GoldArt && missing1.Count == missingBefore,
               "C11 再刷一拍（无变化）：贴图/快照不变、无缺图上报（每帧只比一个字符串）");

            // ---------- D 切回 Default → 刷新 → 复原 ----------
            bool back0 = ProfileData.SetEquippedBorder(0);
            Ok(back0 && ProfileData.EquippedBorderIndex == 0 && ProfileData.EquippedBorderArtName == DefaultArt,
               "D0 `SetEquippedBorder(0)` 成功 ⇒ 下标 0、图名 `" + DefaultArt + "`");
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });
            Ok(ReferenceEquals(quad0.Texture, texDefault) && !ReferenceEquals(quad0.Texture, texGold),
               "D1 ★ 再刷一拍：顶栏 Border 贴图还原为 Default 的贴图对象（实得 `" + (quad0.Texture != null ? quad0.Texture.name : "null") + "`）");
            Ok(parts.BorderArtShown == DefaultArt && ReferenceEquals(parts.TopAvatarBorder, quad0) && ReferenceEquals(parts.ProfileHit, hit0) && quad0.RenderQueue == q0,
               "D2 快照回 `" + DefaultArt + "`；仍是同一 quad / 同一命中钮 / 同一队列");
            Ok(missing1.Count == missingBefore, "D3 退回 Default 无缺图上报");

            // ---------- E 既有边界：活动边框父活动过期 ⇒ 读口卸回 Default ⇒ 顶栏显示 Default ----------
            Ok(ProfileData.SetEquippedBorder(k) && ProfileData.EquippedBorderIndex == k, "E0 先重新装上金框（活动仍在期，实测下标 " + ProfileData.EquippedBorderIndex + "）");
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });
            Ok(ReferenceEquals(quad0.Texture, texGold), "E1 装上后顶栏为金框（前置态）");
            long past = NowMs() - 2 * DayMs;
            ev.EndMs = past; ev.ExpireMs = past;       // 过期（EndMs/ExpireMs 都拨到过去；GetState → Expired）
            string whyExpired;
            Ok(!ProfileData.IsBorderUsable(bi, LiveOpsLocalCatalog.NowUtc, out whyExpired),
               "E2 前提（夹具）：把父活动 `" + bi.pe + "` 期窗拨到过去 ⇒ `IsBorderUsable` == false（" + (whyExpired ?? "仍可用?!") + "）");
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });
            Ok(ProfileData.EquippedBorderIndex == 0,
               "E3 ★ 读过即卸：`RefreshExpiredBorders` 把已过期的已装备边框卸回下标 0（实得 " + ProfileData.EquippedBorderIndex + "，原版 `RefreshExpiredBorders → SetCurrentItem(Default)`）");
            Ok(ReferenceEquals(quad0.Texture, texDefault) && parts.BorderArtShown == DefaultArt,
               "E4 ★ 同一拍顶栏贴图回 Default（⛔ 不显示已过期的金框）｜快照=`" + (parts.BorderArtShown ?? "<null>") + "`");

            // ---------- F 「重启读档首建」：临时档写→读回 k→新 Build 不刷新即金框 ----------
            ev.EndMs = NowMs() + DayMs; ev.ExpireMs = NowMs() + DayMs;   // 重新在期
            string why1;
            Ok(ProfileData.IsBorderUsable(bi, LiveOpsLocalCatalog.NowUtc, out why1) && ProfileData.SetEquippedBorder(k) && ProfileData.EquippedBorderIndex == k,
               "F0 活动重新在期 ⇒ `SetEquippedBorder(" + k + ")` 成功（实测下标 " + ProfileData.EquippedBorderIndex + "）");
            TopBar.RefreshTopAvatarIfChanged(parts, delegate(string n) { missing1.Add(n); });

            ProfileData.SaveNowForTest();
            // 产品语义（`SaveNowForTest → SaveNow → SaveCenter.SaveThroughLegacy → SetRaw`）：
            //   · `StoreOn` 为真（本断言设了 `SaveCenter.OverrideRoot = 临时目录`）⇒ **必写中央档** `SaveCenter.PathOf(key)`；
            //   · `profile.json` 旧档镜像**只在** `SaveCenter.LegacyMirrorOn`（env `WF_LEGACY_MIRROR` 非空）打开时才双写；
            //     `SavePathOverrideForTest` 只是给那条镜像/读回用的旧档路径，不代表每趟都会落出 `profile.json`。
            //   ⇒ 这里检查**实际持久产物**：中央档存在；双写开关开着时旧档镜像也必须存在。读回走 `LoadFromDisk → ReadThroughLegacy`（中央档优先），见 F3。
            //   （首版断言误把「临时 `profile.json` 存在」当判据 ⇒ 2026-12-27 实跑 42✓/1✗ 的 F1 即此；属断言夹具期望不对，不是产品缺陷。）
            string centralPath = SaveCenter.PathOf(SaveKeys.CosmeticData);
            string mirrorPath = SaveCenter.LegacyMirrorPathOf(SaveKeys.CosmeticData);
            bool centralOk = File.Exists(centralPath);
            bool mirrorOn = SaveCenter.LegacyMirrorOn;
            bool mirrorOk = !mirrorOn || (!string.IsNullOrEmpty(mirrorPath) && File.Exists(mirrorPath));
            Ok(centralOk && mirrorOk,
               "F1 `SaveNowForTest` 把已装备下标落进**临时存档目录**：中央档 `CosmeticData.json` 存在=" + centralOk
               + "（`" + centralPath + "`）；LegacyMirrorOn=" + mirrorOn
               + (mirrorOn ? " ⇒ 旧档镜像存在=" + File.Exists(mirrorPath ?? "") + "（`" + (mirrorPath ?? "<未登记>") + "`）"
                           : "（未开双写 ⇒ 不要求旧档 `profile.json` 镜像；读回走中央档，见 F3）")
               + "；不碰玩家真档");
            ProfileData.EquippedBorderIndex = 0;          // 只清内存（直接写静态字段：⛔ 不触发 SaveIfAuto，避免非批处理宿主把临时档覆盖成 0）
            Ok(ProfileData.EquippedBorderIndex == 0, "F2 模拟重启前：只清内存下标为 0");
            ProfileData.ReloadSaveForTest();
            Ok(ProfileData.EquippedBorderIndex == k && ProfileData.EquippedBorderArtName == GoldArt,
               "F3 ★ 读回临时持久档：已装备下标回到 " + k + "、图名 `" + (ProfileData.EquippedBorderArtName ?? "<null>") + "`（实测下标 " + ProfileData.EquippedBorderIndex + "）");

            var missing2 = new List<string>();
            root2 = new GameObject("WfTopBarBorderAssert_Restart");
            TopBar.Parts parts2 = TopBar.Build(root2.transform, delegate(string n) { missing2.Add(n); });
            Ok(parts2 != null && parts2.TopAvatarBorder != null, "F4 重启首建：新 `TopBar.Build` 出 `Parts.TopAvatarBorder`（缺图=[" + string.Join(",", missing2.ToArray()) + "]）");
            if (parts2 != null && parts2.TopAvatarBorder != null)
            {
                Ok(ReferenceEquals(parts2.TopAvatarBorder.Texture, texGold) && parts2.BorderArtShown == GoldArt,
                   "F5 ★ 重启读档后**首建**（未调任何刷新）：顶栏 Border 贴图直接是金框对象 `" + (parts2.TopAvatarBorder.Texture != null ? parts2.TopAvatarBorder.Texture.name : "null") + "`、快照=`" + (parts2.BorderArtShown ?? "<null>") + "`（🧨 首建仍写死 Default ⇒ 红）");
                Ok(parts2.TopAvatarBorder.RenderQueue == TopBar.QBarAvatarFrame && parts2.ProfileHit != null
                   && Mathf.Abs(parts2.TopAvatarBorder.WorldW / parts2.TopAvatarBorder.WorldH - 256f / 286f) < 0.01f,
                   "F6 重启首建：队列 " + parts2.TopAvatarBorder.RenderQueue + "、命中钮在位、仍保宽高比");
            }
            Ok(!missing2.Contains(DefaultArt) && !missing2.Contains(GoldArt), "F7 重启首建无边框缺图上报");
        }
        finally
        {
            ProfileData.OfflineAllBordersSelectable = oldAllSelectable;   // 🆕 会话451：还原离线全可选开关
            // 1) 期窗原值（静态共享数据）
            if (evMoved && ev != null) { ev.StartMs = oldStartMs; ev.EndMs = oldEndMs; ev.ExpireMs = oldExpireMs; }
            // 2) 临时候选顶栏（先退订静态挑战信号，再销毁根；还回 LastBuilt）
            try { TopBar.DetachChallengeButton(); } catch { }
            if (root2 != null) UnityEngine.Object.DestroyImmediate(root2);
            if (root1 != null) UnityEngine.Object.DestroyImmediate(root1);
            TopBar.LastBuilt = keepLastBuilt;
            // 3) 装备下标 / 存档改道 / 临时文件
            ProfileData.EquippedBorderIndex = oldIndex;
            ProfileData.SavePathOverrideForTest = oldPath;
            SaveCenter.OverrideRoot = oldRoot;
            try
            {
                string nowMirror = SaveCenter.LegacyMirrorPathOf(SaveKeys.CosmeticData);
                if (!string.Equals(nowMirror, oldMirror, StringComparison.OrdinalIgnoreCase))
                {
                    SaveCenter.UnregisterLegacyMirror(SaveKeys.CosmeticData);
                    if (!string.IsNullOrEmpty(oldMirror)) SaveCenter.RegisterLegacyMirror(SaveKeys.CosmeticData, oldMirror);
                }
            }
            catch { }
            try { if (File.Exists(tmpProfile)) File.Delete(tmpProfile); } catch { }
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }
}
