// D4BorderSelect_Assert.cs — 会话451 施工子代理：头像边框「四条限时活动边框全部可选」（用户 2026-12-27 裁定 · 离线偏离原版）的 Editor 断言宿主。
//
// ============================ 它盯的是什么 ============================
// 🔶 自己设计（非原版）：用户 2026-12-27 裁定头像页四条限时活动边框全部可选（Default + EC Release + Expansion pass +
//    Expansion pass UM Guilliman + SW Release 共 5 条）。原版在限时活动过期后会把已装备的那条卸回 `Default`
//    （`PlayerAvatarDataManager.RefreshExpiredBorders`），`Toggle borde` 也只在 `Default` ↔ 当前在期活动边框之间换装。
//    离线版用 `ProfileData.OfflineAllBordersSelectable`（默认 `true`）分流：打开 = 5 条循环可选；关掉 = 原版语义。
//    四个父活动在本地目录里的期窗（`LiveOpsLocalCatalog`）均已过期 ⇒ 今天不改任何期窗就能验「过期限时边框仍可装备/不被卸下」。
//
// 被测（产品）：
//   · `ProfileData.OfflineAllBordersSelectable`（默认 true）· `ProfileData.NextSelectableBorderIndex(int)`（纯函数）
//   · `ProfileData.SetEquippedBorder(int)`（唯一落盘写口）· `ProfileData.EquippedBorder` / `EquippedBorderArtName`（读口）
//   · 原版口径纯函数 `ProfileData.IsBorderUsable` / `RefreshExpiredBorders` / `UsableBorderCountForTest`（应保持原语义：不受开关影响）
//   · `AvatarTab.ToggleBorder()`（开 = 5 条循环；关 = 原版两态换装）· `AvatarTab.Refresh()` → `ChangeBorder` / `ApplyBorderLayer`
//
// 覆盖：
//   A 数据：`borders[]` 恰好 5 条、名字/父活动 id/`pe` 对齐；1–4 `art` 归一 = `Player_Profile_Border_Gold`、`pe` 非空、父活动在目录里且今天已过期；
//      0 = Default（`pe` 空、`art` 归一 `Player_Profile_Border`）。两张原版贴图 `CardArt.MenuUi` 真取到（256×286，两张不同对象）。
//   B 开关开（默认）：`NextSelectableBorderIndex` 从 0 连走 1→2→3→4→0（今天 1–4 全过期仍循环）；全表 (i+1)%5；纯函数不改下标；
//      越界输入（-1 / 5 / 99）夹回 0（视同 Default）再取下一拍 ⇒ 1。
//   C 开关开：逐个 `SetEquippedBorder(0..4)` ⇒ 下标 / `EquippedBorder.id` / `EquippedBorderArtName` / `AvatarTab.BorderArtName()` 对；
//      连读 `EquippedBorder` getter ×3 不被重置（1–4 仍停在所装那条）；`SaveNowForTest()` 写临时中央档含 `equippedBorderIndex=k`
//      → 改内存为别的哨兵 → `ReloadSaveForTest()` ⇒ 下标 / id / 图名回到所装那条。全程临时存档改道，不碰玩家真档。
//   D 真实 `AvatarTab`（宿主已建好档案窗）：开关开 → `Refresh` 后 `Toggle borde` 节点可见（`ApplyBorderLayer`），大图边框层 Default 贴图；
//      连调 5 次 `ToggleBorder()`：下标 / 显示名走 0→1→2→3→4→0，每次 `Debug.Log` 捕获到旧/新边框名与下标，
//      `Refresh()` 后 `ImageQuad.Texture` 真换成 `Player_Profile_Border_Gold`（1–4）或 `Player_Profile_Border`（0）且层开着。
//   E 开关关（finally 还原 true）：`UsableBorderCountForTest(今天) == 1`；活动期内时刻 2025-04-15 UTC 变大；`RefreshExpiredBorders(今天)`
//      计 4 条过期并把已装备 #1 卸回 Default(0)；读 `EquippedBorder` getter 也把过期 #2 卸回 0；`NextSelectableBorderIndex` 走原版规则；
//      真实 `ToggleBorder()` 今天不动、把 ExpansionOrks1Scoring 期窗临时拨到含今天后 Default ↔ 该活动边框（#2）两态换装；期窗 finally 还原。
//
// 鉴别力（改坏哪里会红）：
//   · 改回旧代码「`EquippedBorder` getter 总扫描到期」⇒ C2/C3/C4（1–4）/ C6 红（一读就被卸回 Default：id/图名不对、下标变 0）；
//     D4/D6 红（循环装到 1 后被 getter 打回 Default，大图贴回 Default）、E4 反而绿（它验的就是原版关开关语义）。
//   · 改回旧代码「`ToggleBorder` 只在 Default ↔ 在期活动边框间切」（开关开时仍走旧路径）⇒ D4.1 起红（今天 activeIdx=0 ⇒ 点后停在 #0 不前进），D7 红。
//   · 开关开也照跑到期扫描（getter 不按开关分流）⇒ C3/C4/C6 红；开关关时也被循环逻辑劫持 ⇒ E4/E6/E9~E11 红。
//   · `ApplyBorderLayer` 仍无条件读 `FindActiveAvatarBorder()!=null`：今天有 Default 兜底两条都显示 —— D2 单靠今天分不出，故它只锁「开关开时可见」；
//     关开关路径由 E 段原版规则与既有 B93S4 G3 覆盖（如实记，不夸大）。
//
// 入口：`D4BorderSelect_Assert.Run();`（`public static void Run()`；结果读 `Pass` / `Fail`，由宿主累加进 `_sink`）。
//   建议宿主接线（主对话统一做，本文件不改宿主）：
//       D4BorderSelect_Assert.Run(); Pass += D4BorderSelect_Assert.Pass; Fail += D4BorderSelect_Assert.Fail;
//   ⚠️ 本文件是 Editor 断言，不是 Player 实跑：真实鼠标点 `BordeHit`、逐帧顶栏/资料页红框像素、真机日志与磁盘档仍需主对话实跑验收。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CardPresentation;
using UnityEngine;

public static class D4BorderSelect_Assert
{
    const string P = "[D4-BORDER451] ";
    const string DefaultArt = "Player_Profile_Border";          // = AvatarTab.ArtBorder（原版 Default 边框 art 归一）
    const string GoldArt = "Player_Profile_Border_Gold";        // 原版 4 条限时活动边框共用的 art 归一
    const long DayMs = 86400000L;

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话451 · 头像边框：四条限时活动边框全部可选（🔶 离线偏离原版 · 用户 2026-12-27 裁定；Default + 4 条限时 = 5 条）===");

        bool savedSwitch = ProfileData.OfflineAllBordersSelectable;
        int savedIndex = ProfileData.EquippedBorderIndex;
        string oldPath = ProfileData.SavePathOverrideForTest, oldRoot = SaveCenter.OverrideRoot;
        string oldMirror = SaveCenter.LegacyMirrorPathOf(SaveKeys.CosmeticData);
        string tmp = Path.Combine(Path.GetTempPath(), "wf_s451_bordersel_" + Guid.NewGuid().ToString("N"));
        AvatarTab tab = null;
        try
        {
            // 存档改道：批处理本来不写盘；非批处理宿主（菜单里点跑）下 SetEquippedBorder → SaveIfAuto 也只写这个临时目录，绝不碰玩家真档。
            Directory.CreateDirectory(Path.Combine(tmp, "live"));
            ProfileData.SavePathOverrideForTest = Path.Combine(tmp, "profile.json");
            SaveCenter.OverrideRoot = Path.Combine(tmp, "live");

            Ok(savedSwitch, "0 前提：`ProfileData.OfflineAllBordersSelectable` 出厂默认 = true（实得 " + savedSwitch + "）");

            Debug.Log(P + "--- A · 数据：borders[] 5 条（Default + 4 条限时）；1–4 pe 非空、art 归一 Gold、父活动今天均已过期；两张原版贴图 ---");
            try { SectionData(); }
            catch (Exception e) { Ok(false, "A(数据) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

            Debug.Log(P + "--- B · 开关开（默认）· 纯函数 NextSelectableBorderIndex：今天 0→1→2→3→4→0 · 越界夹回 0 ---");
            try { ProfileData.OfflineAllBordersSelectable = true; SectionNextOn(); }
            catch (Exception e) { Ok(false, "B(NextSelectableBorderIndex) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

            Debug.Log(P + "--- C · 开关开 · SetEquippedBorder(0..4) ⇒ 下标/id/图名；getter 不卸下过期边框；SaveNowForTest→改内存→ReloadSaveForTest 往返 ---");
            try { ProfileData.OfflineAllBordersSelectable = true; SectionEquipAndPersist(); }
            catch (Exception e) { Ok(false, "C(装备 + 落盘往返) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

            Debug.Log(P + "--- D · 真实 AvatarTab：Toggle borde 循环 0→1→2→3→4→0 + 大图边框贴图 + 钮可见 + 日志 ---");
            try { tab = AcquireAvatarTab(); }
            catch (Exception e) { Ok(false, "D0 前提：取 AvatarTab 抛出异常：" + e.GetType().Name + " " + e.Message); }
            try { ProfileData.OfflineAllBordersSelectable = true; SectionUi(tab, savedIndex); }
            catch (Exception e) { Ok(false, "D(UI 交互/渲染) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

            Debug.Log(P + "--- E · 开关关 · 原版语义：UsableBorderCountForTest / RefreshExpiredBorders / getter 卸下 / ToggleBorder 两态 ---");
            try { SectionLegacyOff(tab, savedIndex); }
            catch (Exception e) { Ok(false, "E(开关关 · 原版语义) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
        }
        catch (Exception e)
        {
            Ok(false, "宿主抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            // 逐项还原：开关 = 出厂默认 true；装备下标回进宿主前的值；页面刷新回原图；存档改道与临时档清掉；双写登记恢复原值。
            ProfileData.OfflineAllBordersSelectable = true;
            ProfileData.EquippedBorderIndex = savedIndex;
            try { if (tab != null) tab.Refresh(); } catch { }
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
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        }

        string mirrorAfter = null;
        try { mirrorAfter = SaveCenter.LegacyMirrorPathOf(SaveKeys.CosmeticData); } catch { }
        Ok(savedSwitch && ProfileData.OfflineAllBordersSelectable && ProfileData.EquippedBorderIndex == savedIndex
           && ProfileData.SavePathOverrideForTest == oldPath && SaveCenter.OverrideRoot == oldRoot
           && string.Equals(mirrorAfter, oldMirror, StringComparison.OrdinalIgnoreCase) && !Directory.Exists(tmp),
           "Z 收尾：开关=" + ProfileData.OfflineAllBordersSelectable + "（出厂 true，finally 还原）· EquippedBorderIndex=" + ProfileData.EquippedBorderIndex
           + "（进宿主前 " + savedIndex + "）· SavePathOverride/SaveCenter.OverrideRoot/双写登记已还原（" + (oldMirror ?? "<未登记>") + "）· 临时档已删=" + !Directory.Exists(tmp));
        Debug.Log(P + "=== D4BorderSelect 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    // ============================================================ A · 数据（borders[] 5 条 + 资源可取）
    static void SectionData()
    {
        var list = ProfileData.Borders;
        if (!Ok(list != null && list.Count == 5, "A1 `ProfileData.Borders.Count == 5`（实得 " + (list != null ? list.Count : -1) + "）"))
        {
            if (list == null || list.Count == 0) return;
        }
        DateTime now = LiveOpsLocalCatalog.NowUtc;
        string[] wantNames = { "Default", "EC Release", "Expansion pass", "Expansion pass UM Guilliman", "SW Release" };
        string[] wantPe = { "", "ECReleaseScoring", "ExpansionOrks1Scoring", "ExpansionUM1Scoring", "SWReleaseScoring" };
        var ids = new HashSet<string>();
        int n = Mathf.Min(list.Count, 5);
        for (int i = 0; i < n; i++)
        {
            var b = list[i];
            if (b == null) { Ok(false, "A2." + i + " 第 " + i + " 条边框是 null"); continue; }
            string id = b.id ?? "";
            bool fresh = ids.Add(id);
            string art = (b.art ?? "").Replace(' ', '_');
            string pe = b.pe ?? "";
            if (i == 0)
            {
                bool usable; string why;
                usable = ProfileData.IsBorderUsable(b, now, out why);
                Ok(b.n == wantNames[0] && pe == "" && art == DefaultArt && id.Length > 0 && fresh && usable,
                   "A2.0 #0「" + b.n + "」= Default：n 对=" + (b.n == wantNames[0]) + " · pe 空=" + (pe == "") + " · art 归一 `" + art + "`（期望 `" + DefaultArt + "`）· id 非空且唯一=" + (id.Length > 0 && fresh) + " · 今天可用=" + usable);
            }
            else
            {
                var ev = pe.Length > 0 ? LiveOpsLocalCatalog.Find(pe) : null;
                string why; bool usable = ProfileData.IsBorderUsable(b, now, out why);
                Ok(b.n == wantNames[i] && pe.Length > 0 && pe == wantPe[i] && art == GoldArt && id.Length > 0 && fresh,
                   "A2." + i + " #" + i + "「" + b.n + "」：n 对=" + (b.n == wantNames[i]) + " · pe=`" + pe + "`（期望 `" + wantPe[i] + "`，非空=" + (pe.Length > 0) + "）· art 归一 `" + art + "`（期望 `" + GoldArt + "`）· id 唯一=" + (id.Length > 0 && fresh));
                Ok(ev != null && !usable,
                   "A3." + i + " #" + i + "「" + b.n + "」父活动 `" + pe + "` 在本地活动目录里=" + (ev != null) + " · 今天（" + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC）IsBorderUsable=" + usable + "（期望 false = 已过期：" + (why ?? "可用") + "）");
            }
        }
        int usableToday = ProfileData.UsableBorderCountForTest(now);
        Ok(usableToday == 1, "A4 原版口径 `UsableBorderCountForTest(今天)` == " + usableToday + "（期望 1：只有 Default 可用；四个限时父活动今天全部过期）");

        var texDef = CardArt.MenuUi(DefaultArt);
        var texGold = CardArt.MenuUi(GoldArt);
        Ok(AvatarTab.ArtBorder == DefaultArt && texDef != null && texDef.width == 256 && texDef.height == 286 && texGold != null && texGold.width == 256 && texGold.height == 286 && !ReferenceEquals(texDef, texGold),
           "A5 贴图可取：`AvatarTab.ArtBorder`=`" + AvatarTab.ArtBorder + "` · `CardArt.MenuUi(\"" + DefaultArt + "\")`=" + (texDef != null ? texDef.name + " " + texDef.width + "×" + texDef.height : "<null>")
           + " · `CardArt.MenuUi(\"" + GoldArt + "\")`=" + (texGold != null ? texGold.name + " " + texGold.width + "×" + texGold.height : "<null>") + " · 两张不同对象=" + !ReferenceEquals(texDef, texGold));
    }

    // ============================================================ B · 开关开 · NextSelectableBorderIndex 纯函数
    static void SectionNextOn()
    {
        var list = ProfileData.Borders;
        if (!Ok(list != null && list.Count == 5, "B0 前提：Borders.Count == 5（实得 " + (list != null ? list.Count : -1) + "）")) return;
        Ok(ProfileData.OfflineAllBordersSelectable, "B0b 开关开（OfflineAllBordersSelectable=" + ProfileData.OfflineAllBordersSelectable + "）");
        DateTime now = LiveOpsLocalCatalog.NowUtc;
        int[] want = { 1, 2, 3, 4, 0 };
        int cur = 0;
        for (int s = 0; s < want.Length; s++)
        {
            int got = ProfileData.NextSelectableBorderIndex(cur);
            Ok(got == want[s], "B1." + s + " 今天（" + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC，1–4 父活动均已过期）NextSelectableBorderIndex(" + cur + ") == " + want[s]
               + "（实得 " + got + "；第 " + (s + 1) + " 拍 ⇒ 装入「" + (got >= 0 && got < list.Count && list[got] != null ? list[got].n : "?") + "」）");
            cur = got;
        }
        int idxBefore = ProfileData.EquippedBorderIndex;
        int probe = ProfileData.NextSelectableBorderIndex(2);
        Ok(probe == 3 && ProfileData.EquippedBorderIndex == idxBefore, "B2 纯计算：NextSelectableBorderIndex(2)=" + probe + "（期望 3）且不改 EquippedBorderIndex（调用前后 " + idxBefore + " → " + ProfileData.EquippedBorderIndex + "）");
        bool all = true; string detail = "";
        for (int i = 0; i < list.Count; i++)
        {
            int g = ProfileData.NextSelectableBorderIndex(i);
            detail += i + "→" + g + " ";
            if (g != (i + 1) % list.Count) all = false;
        }
        Ok(all, "B3 开关开全表 (i+1)%5：" + detail);
        int m1 = ProfileData.NextSelectableBorderIndex(-1), m2 = ProfileData.NextSelectableBorderIndex(5), m3 = ProfileData.NextSelectableBorderIndex(99);
        Ok(m1 == 1 && m2 == 1 && m3 == 1, "B4 越界输入夹回 0（视同 Default #0）再取下一拍 ⇒ Next(-1)=" + m1 + " · Next(5)=" + m2 + " · Next(99)=" + m3 + "（期望都 1）");
    }

    // ============================================================ C · 开关开 · 装备 + 不卸下 + 落盘往返
    static void SectionEquipAndPersist()
    {
        var list = ProfileData.Borders;
        if (!Ok(list != null && list.Count == 5, "C0 前提：Borders.Count == 5（实得 " + (list != null ? list.Count : -1) + "）")) return;
        string central = null;
        try { central = SaveCenter.PathOf(SaveKeys.CosmeticData); } catch { }
        for (int k = 0; k < list.Count; k++)
        {
            string wantArt = k == 0 ? DefaultArt : GoldArt;
            var item = list[k];
            string bid = item != null ? item.id : null;
            string bname = item != null ? item.n : "<null>";
            bool set = ProfileData.SetEquippedBorder(k);
            Ok(set && ProfileData.EquippedBorderIndex == k, "C1." + k + " `SetEquippedBorder(" + k + ")` 返回 " + set + " · EquippedBorderIndex=" + ProfileData.EquippedBorderIndex + "（期望 " + k + " · " + bname + "）");

            var b = ProfileData.EquippedBorder;
            string bNow = b != null ? b.n : "<null>";
            Ok(b != null && b.id == bid && ProfileData.EquippedBorderIndex == k,
               "C2." + k + " 读 EquippedBorder getter ⇒ 返回第 " + k + " 条「" + bNow + "」（id 对上=" + (b != null && b.id == bid) + "）· 下标仍 " + ProfileData.EquippedBorderIndex + "（期望 " + k + "）");

            bool stays = true; string seen = "";
            for (int r = 0; r < 3; r++)
            {
                var rd = ProfileData.EquippedBorder;
                seen = rd != null ? rd.n : "<null>";
                if (rd == null || rd.id != bid || ProfileData.EquippedBorderIndex != k) stays = false;
            }
            Ok(stays && ProfileData.EquippedBorderIndex == k && seen == bname,
               "C3." + k + " 连读 `EquippedBorder` getter ×3 不被到期扫描卸下" + (k == 0 ? "（#0 Default 恒可用）" : "（#" + k + " 父活动今天已过期；旧代码这里会被重置回 Default）")
               + "：下标仍 " + ProfileData.EquippedBorderIndex + " · 每次返回「" + seen + "」");

            string art = ProfileData.EquippedBorderArtName;
            string tabArt = AvatarTab.BorderArtName();
            Ok(art == wantArt && tabArt == wantArt && ProfileData.EquippedBorderIndex == k,
               "C4." + k + " `EquippedBorderArtName`=`" + (art ?? "<null>") + "` · `AvatarTab.BorderArtName()`=`" + (tabArt ?? "<null>") + "`（期望都 `" + wantArt + "`）· 下标仍 " + ProfileData.EquippedBorderIndex);

            // ---- 落盘往返：SaveNowForTest → 临时中央档；改内存成哨兵 → ReloadSaveForTest → 所装那条回来 ----
            ProfileData.SaveNowForTest();
            string raw = null; bool exists = false;
            try { exists = !string.IsNullOrEmpty(central) && File.Exists(central); if (exists) raw = File.ReadAllText(central); } catch { }
            string compact = raw != null ? raw.Replace(" ", "").Replace("\r", "").Replace("\n", "").Replace("\t", "") : "";
            bool hasKey = compact.Contains("\"equippedBorderIndex\":" + k);
            Ok(exists && hasKey, "C5." + k + " `SaveNowForTest()` 写临时中央档 `" + SaveKeys.CosmeticData + "`（存在=" + exists + "）· payload 含 `equippedBorderIndex`=" + k + "（" + hasKey + "）· 路径 " + (central ?? "<null>"));

            int sentinel = (k + 1) % list.Count;                 // 与 k 不同的哨兵（直接写静态字段 = 只改内存，不触发写盘）
            ProfileData.EquippedBorderIndex = sentinel;
            ProfileData.ReloadSaveForTest();
            var rb = ProfileData.EquippedBorder;
            string rArt = ProfileData.EquippedBorderArtName;
            Ok(ProfileData.EquippedBorderIndex == k && rb != null && rb.id == bid && rArt == wantArt,
               "C6." + k + " 落盘往返：内存先改成哨兵 #" + sentinel + " → `ReloadSaveForTest()` ⇒ 下标回 " + ProfileData.EquippedBorderIndex + "（期望 " + k + "）· 读回「" + (rb != null ? rb.n : "<null>") + "」· 图名 `" + (rArt ?? "<null>") + "`（期望 `" + wantArt + "`）");
        }
    }

    // ============================================================ D · 真实 AvatarTab · 开关开循环切换 + 画面
    static AvatarTab AcquireAvatarTab()
    {
        PlayerProfileWindow pp = PlayerProfileWindow.LastOpened;
        if (pp == null) pp = MainMenuRuntime.OpenProfile();
        return pp != null ? pp.Page(WindowTabType.ProfileAvatar) as AvatarTab : null;
    }

    static void SectionUi(AvatarTab tab, int restoreIndex)
    {
        if (tab == null)
        {
            Ok(false, "D0 前提：拿不到已建好的 AvatarTab（`PlayerProfileWindow.LastOpened` / `MainMenuRuntime.OpenProfile()`）⇒ Toggle borde 交互与画面断言验不了（⛔ 不静默跳过）");
            return;
        }
        var list = ProfileData.Borders;
        if (list == null || list.Count != 5) { Ok(false, "D0b 前提：Borders.Count != 5（实得 " + (list != null ? list.Count : -1) + "）"); return; }
        var fi = typeof(AvatarTab).GetField("_toggleBorderNode", BindingFlags.Instance | BindingFlags.NonPublic);
        Transform node = fi != null ? fi.GetValue(tab) as Transform : null;
        Ok(node != null, "D1 前提：AvatarTab 的 `Toggle borde` 节点（私有字段 `_toggleBorderNode`）反射拿得到（字段在位=" + (fi != null) + " · 节点=" + (node != null) + "）");

        bool prevSwitch = ProfileData.OfflineAllBordersSelectable;
        Application.LogCallback cb = delegate(string m, string st, LogType tp)
        {
            if (tp == LogType.Log && m != null && m.IndexOf("[Profile][BORDERSEL]", StringComparison.Ordinal) >= 0) _lastBorderLog = m;
        };
        try
        {
            ProfileData.OfflineAllBordersSelectable = true;
            ProfileData.EquippedBorderIndex = 0;      // 起点 Default（直接写字段：只改内存，不落盘）
            tab.Refresh();                             // 产品 Refresh → ChangeBorder + ApplyBorderLayer
            bool nodeOn = node != null && node.gameObject.activeSelf;
            Ok(nodeOn, "D2 开关开 + Refresh：`Toggle borde` 节点可见（ApplyBorderLayer：Borders 5 条可选 ⇒ activeSelf=true；实得 " + (node != null ? node.gameObject.activeSelf.ToString() : "无节点") + "）");
            var tex0 = tab.BigBorderTextureForTest;
            Ok(tex0 != null && tex0.name == DefaultArt && tab.BigBorderActiveForTest && AvatarTab.BorderArtName() == DefaultArt,
               "D3.0 起点 #0 Default：Refresh 后大图边框层贴 `" + (tex0 != null ? tex0.name : "<null>") + "`（期望 `" + DefaultArt + "`）· 层开=" + tab.BigBorderActiveForTest + " · 画名=" + AvatarTab.BorderArtName());

            for (int step = 0; step < 5; step++)
            {
                int oldIdx = ProfileData.EquippedBorderIndex;
                string oldName = oldIdx >= 0 && oldIdx < list.Count && list[oldIdx] != null ? list[oldIdx].n : "<空>";
                int wantNext = (oldIdx + 1) % list.Count;
                var wantItem = list[wantNext];
                string wantName = wantItem != null ? wantItem.n : "<空>";
                string wantId = wantItem != null ? wantItem.id : null;
                string wantArt = wantNext == 0 ? DefaultArt : GoldArt;

                _lastBorderLog = null;
                Application.logMessageReceived += cb;
                try { tab.ToggleBorder(); }               // 产品入口（`BordeHit` 的点击回调就是它）
                finally { Application.logMessageReceived -= cb; }

                var nowItem = ProfileData.EquippedBorder;
                string nowName = nowItem != null ? nowItem.n : "<null>";
                string nowArt = ProfileData.EquippedBorderArtName;
                Ok(oldIdx == step && ProfileData.EquippedBorderIndex == wantNext && nowItem != null && nowItem.id == wantId && nowArt == wantArt,
                   "D4." + step + " 调 `ToggleBorder()`：旧「" + oldName + "」#(" + oldIdx + ") → 新「" + nowName + "」#(" + ProfileData.EquippedBorderIndex + ")（期望「" + wantName + "」#(" + wantNext + ")，id 对上=" + (nowItem != null && nowItem.id == wantId) + "）· 图名 `" + (nowArt ?? "<null>") + "`（期望 `" + wantArt + "`）");
                bool logOk = _lastBorderLog != null && _lastBorderLog.Contains("[BORDERSEL]") && _lastBorderLog.Contains(oldName) && _lastBorderLog.Contains(wantName)
                             && _lastBorderLog.Contains("#(" + oldIdx + ")") && _lastBorderLog.Contains("#(" + wantNext + ")");
                Ok(logOk, "D5." + step + " `Debug.Log` 带旧/新边框名与下标（实得：" + (_lastBorderLog != null ? "「" + _lastBorderLog + "」" : "<未捕获到 [Profile][BORDERSEL] 日志>") + "）");

                tab.Refresh();                             // 批处理无帧循环 / 本页此刻未必在前台：显式跑一次产品 Refresh 读回真实大图边框层
                var tex = tab.BigBorderTextureForTest;
                bool texOk = tex != null && tex.name == wantArt && tab.BigBorderActiveForTest;
                bool nodeStill = node == null || node.gameObject.activeSelf;
                Ok(texOk && AvatarTab.BorderArtName() == wantArt && nodeStill,
                   "D6." + step + " Refresh 后大图边框层贴 `" + wantArt + "`（实得 `" + (tex != null ? tex.name : "<null>") + "` · 层开=" + tab.BigBorderActiveForTest + " · 期望 256×286 金/默认框可画）· 画名=" + AvatarTab.BorderArtName() + " · 钮仍可见=" + nodeStill);
            }
            Ok(ProfileData.EquippedBorderIndex == 0 && ProfileData.EquippedBorderArtName == DefaultArt,
               "D7 循环闭合：5 次点击后回到 #0 Default（实得下标 " + ProfileData.EquippedBorderIndex + " · 图名 `" + (ProfileData.EquippedBorderArtName ?? "<null>") + "`）");
        }
        finally
        {
            Application.logMessageReceived -= cb;
            ProfileData.OfflineAllBordersSelectable = prevSwitch;
            ProfileData.EquippedBorderIndex = restoreIndex;
            try { tab.Refresh(); } catch { }
        }
    }
    static string _lastBorderLog;

    // ============================================================ E · 开关关 · 原版语义（到期扫描/卸下/两态换装）
    static void SectionLegacyOff(AvatarTab tab, int restoreIndex)
    {
        var list = ProfileData.Borders;
        if (list == null || list.Count != 5) { Ok(false, "E 前提：Borders.Count != 5（实得 " + (list != null ? list.Count : -1) + "）"); return; }
        DateTime now = LiveOpsLocalCatalog.NowUtc;
        LiveOpsLocalEvent ev = null;
        long oldStart = 0, oldEnd = 0, oldExpire = 0;
        try
        {
            ProfileData.OfflineAllBordersSelectable = false;
            Ok(!ProfileData.OfflineAllBordersSelectable, "E0 夹具：`OfflineAllBordersSelectable = false`（本段验原版到期语义；finally 还原 true）");

            // ---- E1/E2：原版纯口径函数不受离线开关影响（今天 1；活动期内时刻变大）----
            int today = ProfileData.UsableBorderCountForTest(now);
            Ok(today == 1, "E1 开关关：`UsableBorderCountForTest(今天 " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC)` == 1（实得 " + today + "；原版到期语义未动）");
            DateTime inPeriod = new DateTime(2025, 4, 15, 0, 0, 0, DateTimeKind.Utc);
            int activeCount = ProfileData.UsableBorderCountForTest(inPeriod);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                string w; if (!ProfileData.IsBorderUsable(list[i], inPeriod, out w)) continue;
                if (sb.Length > 0) sb.Append(" / ");
                sb.Append(list[i] != null ? list[i].n : "<null>");
            }
            Ok(activeCount > today, "E2 活动期内时刻 2025-04-15 00:00 UTC（ExpansionOrks1Scoring 在期）：`UsableBorderCountForTest` = " + activeCount + " > 今天 " + today + "（该时刻可用：" + sb + "）⇒ 不是恒 1 的假扫描");

            // ---- E3：原版 RefreshExpiredBorders 照旧计过期条数并把过期装备卸回 0 ----
            ProfileData.EquippedBorderIndex = 1;
            int expired = ProfileData.RefreshExpiredBorders(now);
            Ok(expired == 4 && ProfileData.EquippedBorderIndex == 0 && ProfileData.EquippedBorderArtName == DefaultArt,
               "E3 开关关 + `RefreshExpiredBorders(今天)`：计过期 " + expired + " 条（期望 4）· 已装备的 #1 被卸回下标 " + ProfileData.EquippedBorderIndex + "（期望 0 = Default）· 图名 `" + (ProfileData.EquippedBorderArtName ?? "<null>") + "`（期望 `" + DefaultArt + "`）");

            // ---- E4：开关关时读口 EquippedBorder 仍会跑到期扫描并卸下 ----
            ProfileData.EquippedBorderIndex = 2;
            var eb = ProfileData.EquippedBorder;
            Ok(ProfileData.EquippedBorderIndex == 0 && eb != null && eb.id == list[0].id && ProfileData.EquippedBorderArtName == DefaultArt,
               "E4 开关关：直接把过期的 #2 写进下标 → 读 `EquippedBorder` getter ⇒ 到期扫描把它卸回下标 " + ProfileData.EquippedBorderIndex + "（期望 0）· 返回「" + (eb != null ? eb.n : "<null>") + "」· 图名 `" + (ProfileData.EquippedBorderArtName ?? "<null>") + "`");

            // ---- E5：开关关 + 今天只有 Default 兜底 ⇒ 纯函数按原版规则无变化（0）----
            int p0 = ProfileData.NextSelectableBorderIndex(0), p2 = ProfileData.NextSelectableBorderIndex(2);
            Ok(p0 == 0 && p2 == 0, "E5 开关关 + 今天（在期边框只有 Default 兜底 #0）：`NextSelectableBorderIndex(0)`=" + p0 + " · `Next(2)`=" + p2 + "（期望都 0 = 原版此时点了停在 Default，不循环）");

            // ---- E6：开关关 + 真实 ToggleBorder 今天仍是原版（不循环；索引不前进；AvatarBorderOn 不翻转）----
            if (tab != null)
            {
                bool oldOn = ProfileData.AvatarBorderOn;
                ProfileData.EquippedBorderIndex = 0;
                tab.ToggleBorder();
                Ok(ProfileData.EquippedBorderIndex == 0 && ProfileData.AvatarBorderOn == oldOn,
                   "E6 开关关 + 真实 `ToggleBorder()`（今天只有 Default 兜底）：点后下标仍 " + ProfileData.EquippedBorderIndex + "（期望 0；原版无操作，⛔ 不循环到 1）· `AvatarBorderOn` 未被翻转（" + oldOn + " → " + ProfileData.AvatarBorderOn + "）");
            }
            else Ok(false, "E6 开关关 + 真实 `ToggleBorder()`：前提 AvatarTab 拿不到 ⇒ 验不了（⛔ 不静默跳过；D0 已报同因）");

            // ---- E7~E11：临时把 ExpansionOrks1Scoring 的期窗拨到含今天（同 TopBarBorder_Assert / B94B10 G 的夹具口径；finally 逐值还原）----
            int bIdx = -1;
            for (int i = 1; i < list.Count; i++)
                if (list[i] != null && list[i].pe == "ExpansionOrks1Scoring") { bIdx = i; break; }
            if (!Ok(bIdx >= 0, "E7 前提：清单里有父活动 = `ExpansionOrks1Scoring` 的边框（实得下标 " + bIdx + "）")) return;
            ev = LiveOpsLocalCatalog.Find("ExpansionOrks1Scoring");
            if (!Ok(ev != null, "E8 前提：`LiveOpsLocalCatalog.Find(\"ExpansionOrks1Scoring\")` 在位")) return;
            oldStart = ev.StartMs; oldEnd = ev.EndMs; oldExpire = ev.ExpireMs;
            long nowMs = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            ev.EndMs = nowMs + DayMs; ev.ExpireMs = nowMs + DayMs;      // StartMs（2025-04）本来就在过去；Expirable ⇒ GetState 看 ExpireMs
            string whyActive;
            bool usableNow = ProfileData.IsBorderUsable(list[bIdx], now, out whyActive);
            var active = ProfileData.FindActiveAvatarBorder();
            int activeIdx = active != null ? list.IndexOf(active) : -1;
            Ok(usableNow && activeIdx == bIdx,
               "E9 夹具：把 `ExpansionOrks1Scoring` 期窗临时拨到含今天 ⇒ 边框 #" + bIdx + "「" + list[bIdx].n + "」`IsBorderUsable`=" + usableNow + "（" + (whyActive ?? "可用") + "）· `FindActiveAvatarBorder()` 返回 #" + activeIdx + "（期望 #" + bIdx + "）");

            // 纯函数 · 开关关 · 有活动边框在期：按原版 Default ↔ 在期活动边框
            int a0 = ProfileData.NextSelectableBorderIndex(0), aActive = ProfileData.NextSelectableBorderIndex(bIdx), aStale = ProfileData.NextSelectableBorderIndex(1), aBad = ProfileData.NextSelectableBorderIndex(99);
            Ok(a0 == bIdx && aActive == 0 && aStale == bIdx && aBad == bIdx,
               "E10 开关关 + 有活动边框在期（#" + bIdx + "）：`Next(Default #0)`=" + a0 + "（期望 " + bIdx + "）· `Next(在期 #" + bIdx + ")`=" + aActive + "（期望 0）· `Next(过期 #1)`=" + aStale + "（过期的按 Default 视同，期望 " + bIdx + "）· `Next(越界 99)`=" + aBad + "（夹回 0 后同 #0，期望 " + bIdx + "）");

            if (tab != null)
            {
                ProfileData.EquippedBorderIndex = 0;
                tab.ToggleBorder();
                int after1 = ProfileData.EquippedBorderIndex;
                tab.ToggleBorder();
                int after2 = ProfileData.EquippedBorderIndex;
                tab.ToggleBorder();
                int after3 = ProfileData.EquippedBorderIndex;
                Ok(after1 == bIdx && after2 == 0 && after3 == bIdx,
                   "E11 开关关 + 真实 `ToggleBorder()`（活动边框 #" + bIdx + " 在期）：三次点击 #0 → #" + after1 + " → #" + after2 + " → #" + after3 + "（期望 #0 → #" + bIdx + " → #0 → #" + bIdx + " = 原版 Default ↔ 在期活动边框 两态换装，⛔ 不是离线 5 条循环）");
            }
            else Ok(false, "E11 开关关 + 真实 `ToggleBorder()` 活动夹具：前提 AvatarTab 拿不到 ⇒ 验不了（⛔ 不静默跳过；D0 已报同因）");
        }
        finally
        {
            if (ev != null) { ev.StartMs = oldStart; ev.EndMs = oldEnd; ev.ExpireMs = oldExpire; }
            ProfileData.OfflineAllBordersSelectable = true;      // 还原默认 true
            ProfileData.EquippedBorderIndex = restoreIndex;
            try { if (tab != null) tab.Refresh(); } catch { }
        }
    }

    // ============================================================ 小工具
    static bool Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); return true; }
        Fail++; Debug.LogError(P + "FAIL " + msg); return false;
    }
}
