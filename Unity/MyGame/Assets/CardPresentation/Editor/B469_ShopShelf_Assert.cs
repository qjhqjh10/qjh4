// B469_ShopShelf_Assert.cs — 会话469 · 非战斗缺陷「商店货架/旧包开包」独立断言（只读 / 内存；不写存档、不点按钮、不开包、不跑游戏）
//
// 覆盖（对应账本 SHELL-SHOP-001 残留 · 454 观察）：
//   A. 货架价钮诊断（454 N05 日志 49 条 `BoosterOfferCell … 40K_button 取不到` / 价钮命中区未建）：
//      横滚扫过 31 个偏移（含旧日志出假告警的 4 类几何状态：价钮布局框在视口外 / 命中框仍在视口内但 preserveAspect 绘制框已裁掉 /
//      左缘滚出后命中框仍可见 / 命中框也被裁掉）。逐格断言：
//        · `BoosterOfferCell` 警告日志 0 条；`PriceArtMissingWarnings` / `PriceHitBrokenWarnings` = 0；
//        · 裁切跳过计数 `PriceBgClippedOutSkips` / `PriceHitClippedOutSkips` > 0（证明扫到了旧码会误报的那条支）；
//        · 建出的格 = 与视口有交集的格（含只露一条边的边缘列）；
//        · 价钮命中框存在 ⇔ 原版布局框 `PriceButtonRect`（按格缩放）∩ 视口 非空；存在时 Interactable=true、不灰、队列=3033 > 整卡 3032；
//        · 真命中路 `PointerLayer.ButtonAt`：价钮可见命中框内 5 点（中心 + 四角内缩）全部命中该格价钮；格上部非价钮区命中整卡按钮；
//          即便 preserveAspect 底图 quad 被裁掉、命中框仍在视口内时（旧码报「命中区没建/点不动」那一档）价钮照样命中；
//        · 整卡/价钮之外没有任何额外 WindowButton（name-bg / Generic UI Button / Price Display 等父级只是普通 ImageQuad/Label，不是挡板）；
//        · 每格至少一次「底图 40K_button quad 在、队列 3029、未裁切时宽高比=贴图比」（13/13）。
//   B. 0 价包开包 cue（SHELL-SHOP-006 静态补强）：13 件 offer → `ArmyOfOffer` → `WindowSounds.BoosterOpenCue` 逐件等于原版 prefab 实读 cue；
//      每条 cue 在 `WFSoundBank`（animfx_sounds）里查得到、clips 非空、每条 clip 经 `WFSoundBank.Clip`（Resources 真加载）都取得到。
//      ⛔ 听感（扬声器里实际听到的那一声）不归本断言，留主对话/用户真机。
//   C. 旧 7 变体已购容器 → 开包窗阵营（N-05 残留）：原版 4 个传奇变体行 `cardArmy=0`；其中 Legendary UM Expansion / Legendary Goff Expansion
//      的同族扩展立绘不在 `ArmyOfArt` 表 ⇒ 旧码开窗 Army=null ⇒ `CardBack(null)/CardBackSdf(null)`。断言 `ResolveOpenOffer` 只给副本补
//      DropTableItem.army 一致值（10/20/120/130），7/7 得到正确阵营、卡背/SDF/卡包 prefab/cue 全部取得到；原始 `BoosterOfferShelf.Build()` 的
//      `ContainerArmy` 仍 == row.army（不污染官方行 / PHB-01）。
//
// 独立单跑（主对话）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B469_ShopShelf_Assert.Run -logFile "D:\4\_tmp_view\s469_runs\B469_ShopShelf.log"
// 判读：`[B469] === 合计：N 通过 / 0 失败 ===` 且 `[B469] 小结 ✓…` 行。
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using CardPresentation;
using WarpforgeVFX;

public static class B469_ShopShelf_Assert
{
    const string Tag = "[B469] ";
    static int _pass, _fail;

    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string what)
    {
        if (ok) { _pass++; Debug.Log(Tag + "✓ " + what); }
        else { _fail++; Debug.LogError(Tag + "✗ " + what); }
    }
    static void Sec(string s) { Debug.Log(Tag + "--- " + s + " ---"); }

    // 独立字面量（⛔ 不从被测实现回读）：生产 13 件顺序 = 原版 OfflineStorePacks.items 序；ArmyKey；原版 prefab openBoosterPack cue。
    static readonly string[] ArmyKeys =
    {
        "Ultramarines", "Goff", "SaimHann", "Sautekh", "BlackLegion", "Leviathan", "TauEmpire",
        "Sororitas", "Genestealers", "AstraMilitarum", "DarkAngels", "EmperorsChildren", "SpaceWolves"
    };
    static readonly string[] WantCues =
    {
        "Booster Open Ultramarines", "Booster Open Orks", "Booster Open SaimHann", "Booster Open Sautekh",
        "Booster Open BlackLegion", "Booster Open Tyranid", "Booster Open Tau", "Booster Open Sororitas",
        "Booster Open Tyranid", "Booster Open AstraMilitarum", "Booster Open Ultramarines",
        "Booster Open Emperors Children", "Booster Open Space Wolves"
    };
    // 旧 7 变体（ShopLegacyInventoryEntry.LegacyContainerIds 原序）→ 五槽 DropTableItem.army 一致值 / 阵营 / cue / 卡包 prefab。
    static readonly int[] LegacyWantArmy = { 10, 10, 10, 20, 20, 120, 130 };
    static readonly string[] LegacyWantFaction = { "Ultramarines", "Ultramarines", "Ultramarines", "Goff", "Goff", "EmperorsChildren", "SpaceWolves" };
    static readonly string[] LegacyWantCue = { "Booster Open Ultramarines", "Booster Open Ultramarines", "Booster Open Ultramarines", "Booster Open Orks", "Booster Open Orks", "Booster Open Emperors Children", "Booster Open Space Wolves" };

    public static void Run()
    {
        _pass = _fail = 0;
        Debug.Log(Tag + "=== B469 商店货架/旧包开包（价钮假告警与命中区 · 13 件 cue→clip 静态 · 旧 7 变体开包窗阵营派生）===");
        bool prevLegacy = ShopStorefrontManifest.LegacyFixturePagesForTest;
        string prevInvDir = InventoryStore.OverrideDir, prevRoot = SaveCenter.OverrideRoot;
        ShopWindow host = null;
        try
        {
            ShopEconomyConfig.ResetForTest();
            ShopLegacyBoosterMigration.ResetForTest();
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            OfflineShopLedger.ResetCountersForTest();
            ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetGoldCountersForTest(); ShopTabPage.ResetOfferCountersForTest();
            ShopStorefrontManifest.SetLegacyFixturePagesForTest(false);
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();

            RunCueStatic();
            RunLegacyOpenOffer();
            host = RunShelfUi();
        }
        catch (Exception e)
        {
            Check(false, "未捕获异常：" + e.GetType().Name + "：" + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                if (host != null)
                {
                    try { if (host.CurrentState != WindowState.Closed) host.Close(); } catch (Exception) { }
                    UnityEngine.Object.DestroyImmediate(host.gameObject);
                }
            }
            catch (Exception) { }
            try
            {
                InventoryStore.OverrideDir = prevInvDir; SaveCenter.OverrideRoot = prevRoot;
                BoosterInventoryStore.ResetForTest();
                OfflineShopLedger.ResetCountersForTest();
                ShopEconomyConfig.ResetForTest();
                ShopLegacyBoosterMigration.ResetForTest();
                ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOfferCountersForTest(); ShopTabPage.ResetGoldCountersForTest();
                Wallet.ResetForTest();
                ShopStorefrontManifest.SetLegacyFixturePagesForTest(prevLegacy);
                ShopData.ResetRealShelfCacheForTest();
                ShopData.ResetForTest();
                BoosterOfferCell.ResetDiagnosticsForTest();
            }
            catch (Exception) { }
        }
        Debug.Log(Tag + "=== 合计：" + _pass + " 通过 / " + _fail + " 失败 ===");
    }

    // ============================================================ B · 13 件 cue → cue 表 → clip（静态）
    static void RunCueStatic()
    {
        Sec("B · SHELL-SHOP-006 静态补强：13 件增强包 → 原版 prefab openBoosterPack cue → WFSoundBank cue/clips → Resources AudioClip");
        var shelf = ShopOfflineModShelf.Build();
        Check(shelf != null && shelf.Length == 13, "前提：ShopOfflineModShelf.Build() = 13 件（实得 " + (shelf != null ? shelf.Length : -1) + "）");
        if (shelf == null) return;
        int mapOk = 0, bankOk = 0, clipNameOk = 0, clipLoadOk = 0;
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        var bad = new StringBuilder();
        for (int i = 0; i < shelf.Length && i < ArmyKeys.Length; i++)
        {
            var o = shelf[i];
            string army = BoosterPackOpenWindow.ArmyOfOffer(o);
            string cue = WindowSounds.BoosterOpenCue(army);
            string tag = "[" + i + " " + ArmyKeys[i] + "] ";
            if (army == ArmyKeys[i] && cue == WantCues[i]) mapOk++;
            else bad.Append(tag).Append("army=").Append(army ?? "<null>").Append(" cue=").Append(cue ?? "<null>").Append(" 期望 ").Append(WantCues[i]).Append("；");
            WFSoundCue c;
            bool has = WFSoundBank.TryGetCue(cue, out c) && c != null && c.clips != null && c.clips.Length > 0;
            if (has) bankOk++;
            else bad.Append(tag).Append("WFSoundBank 查不到 cue `").Append(cue).Append("` 或 clips 空；");
            if (c != null && c.clips != null)
            {
                bool allNames = true, allLoad = true;
                for (int k = 0; k < c.clips.Length; k++)
                {
                    string cn = c.clips[k];
                    if (string.IsNullOrEmpty(cn)) { allNames = false; continue; }
                    // `WFSoundBank.Clip` 真的走 `Resources.Load<AudioClip>("Art/audio/sfx/" + name)`（取不到会返回 null 并出声）
                    if (WFSoundBank.Clip(cn) == null) allLoad = false;
                }
                if (allNames) clipNameOk++;
                if (allNames && allLoad) clipLoadOk++;
                else bad.Append(tag).Append("cue `").Append(cue).Append("` clips=[").Append(string.Join(",", c.clips)).Append("] 有 clip 名空或 Resources 取不到；");
            }
            distinct.Add(cue ?? "");
        }
        Check(mapOk == 13, "★ 13/13 offer.ArmyOfOffer → WindowSounds.BoosterOpenCue == 原版各 Booster Pack Standard* prefab 的 openBoosterPack（独立字面量；Goff→Orks · Genestealers→Tyranid · DarkAngels→Ultramarines · EmperorsChildren→自己）" + (bad.Length > 0 ? "｜" + bad : ""));
        Check(bankOk == 13, "★ 13/13 cue 在 WFSoundBank（animfx_sounds）查得到且 clips 非空（实得 " + bankOk + "/13）");
        Check(clipNameOk == 13, "13/13 cue 的 clips[] 每条都有非空 clip 名（实得 " + clipNameOk + "/13）");
        Check(clipLoadOk == 13, "★ 13/13 cue 的全部 clip 经 WFSoundBank.Clip → Resources.Load<AudioClip> 真取到（实得 " + clipLoadOk + "/13；只证数据/资源就位，⛔ 不等于听感通过）");
        Check(distinct.Count == 11, "13 件共落 11 条不同 cue（Ultramarines 2 件、Tyranid 2 件、Orks/SaimHann/Sautekh/BlackLegion/Tau/Sororitas/AstraMilitarum/EmperorsChildren/SpaceWolves 各 1；实得 " + distinct.Count + " 条）");
        Check(WindowSounds.BoosterOpenCue(null) == "Booster Open Standard" && WindowSounds.BoosterOpenCue("UnknownArmy") == "Booster Open Standard",
              "反向：army=null / 未知阵营 → 回落 `Booster Open Standard`（全卡池通用档）");
        WFSoundCue std;
        Check(WFSoundBank.TryGetCue("Booster Open Standard", out std) && std != null && std.clips != null && std.clips.Length > 0 && WFSoundBank.Clip(std.clips[0]) != null,
              "反向路径的 `Booster Open Standard` 也在表内且首条 clip 取得到（给旧包/未知阵营兜底用）");
    }

    // ============================================================ C · 旧 7 变体 → 开包窗阵营派生
    static void RunLegacyOpenOffer()
    {
        Sec("C · N-05 残留：旧 7 变体已购容器 → 开包窗 Army（2026 原版 4 个传奇变体 cardArmy=0 的展示身份派生）");
        Check(ShopLegacyInventoryEntry.ProductionMountEnabled == false, "前提：旧版已购可见入口生产门控仍恒 false（本段只验存档兼容/开包数据路径，不挂 UI）");
        Check(ShopLegacyInventoryEntry.ExpectedLegacyVariants == 7 && ShopLegacyInventoryEntry.LegacyContainerIds.Length == 7, "旧变体清单 = 7");
        var shelf = BoosterOfferShelf.Build();
        Check(shelf != null && shelf.Length == 11, "前提：BoosterOfferShelf.Build() = 官方 11 容器（实得 " + (shelf != null ? shelf.Length : -1) + "）");
        if (shelf == null) return;
        int rawFound = 0, rawKept = 0, derivedOk = 0, resolveOk = 0, armyOk = 0, cbOk = 0, sdfOk = 0, pfOk = 0, cueOk = 0, cueClipOk = 0;
        var bad = new StringBuilder();
        for (int i = 0; i < 7; i++)
        {
            string id = ShopLegacyInventoryEntry.LegacyContainerIds[i];
            ShopOffer raw = default(ShopOffer); bool found = false;
            for (int j = 0; j < shelf.Length; j++) if (shelf[j].ContainerId == id) { raw = shelf[j]; found = true; break; }
            BoosterContainerRow row;
            BoosterTables.TryGetContainer(id, out row);
            if (found && raw.IsRealContainerOffer && row != null) rawFound++;
            // 原始官方行：ContainerArmy 仍是原版 cardArmy（0 就是 0，不被派生值污染）
            if (found && row != null && raw.ContainerArmy == row.army) rawKept++;
            else bad.Append(id).Append(" raw.ContainerArmy=").Append(raw.ContainerArmy).Append(" row.army=").Append(row != null ? row.army : -999).Append("；");
            int der = BoosterOfferShelf.DerivedCardArmy(id);
            if (der == LegacyWantArmy[i]) derivedOk++;
            else bad.Append(id).Append(" DerivedCardArmy=").Append(der).Append(" 期望 ").Append(LegacyWantArmy[i]).Append("；");
            var open = ShopLegacyInventoryEntry.ResolveOpenOffer(raw);
            bool keptIdentity = open.ContainerId == raw.ContainerId && open.Source == raw.Source && open.ItemId == raw.ItemId
                                && open.SlotIds != null && raw.SlotIds != null && open.SlotIds.Length == raw.SlotIds.Length;
            if (keptIdentity && open.ContainerArmy == LegacyWantArmy[i]) resolveOk++;
            else bad.Append(id).Append(" open.ContainerArmy=").Append(open.ContainerArmy).Append(" identity=").Append(keptIdentity).Append("；");
            string army = BoosterPackOpenWindow.ArmyOfOffer(open);
            if (army == LegacyWantFaction[i]) armyOk++;
            else bad.Append(id).Append(" ArmyOfOffer(open)=").Append(army ?? "<null>").Append(" 期望 ").Append(LegacyWantFaction[i]).Append("；");
            var cb = CardArt.CardBack(LegacyWantFaction[i]);
            var sdf = CardArt.CardBackSdf(LegacyWantFaction[i]);
            if (cb != null) cbOk++; else bad.Append(id).Append(" CardBack(").Append(LegacyWantFaction[i]).Append(")=null；");
            if (sdf != null) sdfOk++; else bad.Append(id).Append(" CardBackSdf(").Append(LegacyWantFaction[i]).Append(")=null；");
            string pf; bool hasPf = BoosterPackAssets.TryGetPrefabForArmy(army, out pf) && !string.IsNullOrEmpty(pf);
            if (hasPf) pfOk++; else bad.Append(id).Append(" TryGetPrefabForArmy(").Append(army ?? "<null>").Append(") 取不到；");
            string cue = WindowSounds.BoosterOpenCue(army);
            if (cue == LegacyWantCue[i]) cueOk++; else bad.Append(id).Append(" cue=").Append(cue ?? "<null>").Append(" 期望 ").Append(LegacyWantCue[i]).Append("；");
            WFSoundCue wc;
            if (WFSoundBank.TryGetCue(cue, out wc) && wc != null && wc.clips != null && wc.clips.Length > 0 && WFSoundBank.Clip(wc.clips[0]) != null) cueClipOk++;
        }
        Check(rawFound == 7, "前提：旧 7 变体 id 都从 BoosterOfferShelf.Build() 找到真实容器条（实得 " + rawFound + "/7）");
        Check(rawKept == 7, "★ 原始官方行走廊不变：7/7 raw.ContainerArmy == booster_tables row.army（4 个传奇行原版 cardArmy=0 仍为 0，不改官方数据；PHB-01 口径不破）");
        Check(derivedOk == 7, "★ DerivedCardArmy（五槽官方 DropTableItem.army 一致值）7/7 = 10/10/10/20/20/120/130（实得 " + derivedOk + "/7）" + (bad.Length > 0 ? "｜" + bad : ""));
        Check(resolveOk == 7, "★ ResolveOpenOffer 只填副本 ContainerArmy；ContainerId/Source/ItemId/SlotIds 原样（7/7）");
        Check(armyOk == 7, "★ 7/7 旧变体喂给 BoosterPackOpenWindow.ArmyOfOffer 得到正确阵营（不再 null ⇒ 不再 CardArt.CardBack(null)）");
        Check(cbOk == 7 && sdfOk == 7, "★ 7/7 阵营默认卡背图与 SDF 掩码都取得到（CardBack " + cbOk + "/7 · CardBackSdf " + sdfOk + "/7）");
        Check(pfOk == 7, "★ 7/7 卡包实物 prefab 按阵营取得到（TryGetPrefabForArmy；不再落通用 Standard）");
        Check(cueOk == 7 && cueClipOk == 7, "★ 7/7 拆包 cue 正确且 cue→clip 可取（cue " + cueOk + "/7 · clip " + cueClipOk + "/7）");
        // 454 首行复现件：普通 UM Expansion 原版 row.army=10 —— 会话455 的 ArmyOfOffer 权威枚举已修，这里直接钉住「不派生也认得」。
        ShopOffer rawFirst = default(ShopOffer);
        for (int j = 0; j < shelf.Length; j++) if (shelf[j].ContainerId == "Booster Pack Ultramarines Expansion") { rawFirst = shelf[j]; break; }
        Check(rawFirst.ContainerArmy == 10 && BoosterPackOpenWindow.ArmyOfOffer(rawFirst) == "Ultramarines",
              "★ 454 首行 `Booster Pack Ultramarines Expansion`：raw.ContainerArmy=10 → ArmyOfOffer(raw)=Ultramarines（会话455 已修；本次复核仍在）");
        // 纯性：default / 非真实条原样返回
        ShopOffer def = default(ShopOffer);
        Check(ShopLegacyInventoryEntry.ResolveOpenOffer(def).ContainerArmy == 0 && BoosterPackOpenWindow.ArmyOfOffer(ShopLegacyInventoryEntry.ResolveOpenOffer(def)) == null,
              "反向：default(ShopOffer) 经 ResolveOpenOffer 仍原样（ContainerArmy=0 · 不抛、不硬塞阵营）");
    }

    // ============================================================ A · 生产增强包 13 件：横滚重建的价钮告警 / 命中区 / 探针
    static bool Intersects(PxRect r, PxRect c)
    {
        return r.x1 < c.x2 && r.x2 > c.x1 && r.y1 < c.y2 && r.y2 > c.y1 && r.W > 0.01f && r.H > 0.01f;
    }
    static bool TryClipRect(PxRect r, PxRect c, out PxRect o)
    {
        float x1 = Mathf.Max(r.x1, c.x1), x2 = Mathf.Min(r.x2, c.x2), y1 = Mathf.Max(r.y1, c.y1), y2 = Mathf.Min(r.y2, c.y2);
        if (x2 - x1 <= 0.01f || y2 - y1 <= 0.01f) { o = default(PxRect); return false; }
        o = new PxRect(x1, y1, x2, y2); return true;
    }
    static PxRect PriceRectOf(PxRect cell)
    {
        float sx = cell.W / BoosterOfferCell.RootW, sy = cell.H / BoosterOfferCell.RootH;
        var b = BoosterOfferCell.PriceButtonRect;
        return new PxRect(cell.x1 + b.x1 * sx, cell.y1 + b.y1 * sy, cell.x1 + b.x2 * sx, cell.y1 + b.y2 * sy);
    }
    static Vector2 Ptr(Vector2 designPx, Transform owner) { return MenuCheck.PointerFramePxFromDesign(designPx, owner); }

    static ShopWindow RunShelfUi()
    {
        Sec("A · 生产增强包货架（1 页签 · 13 件）：横滚 31 个偏移逐格重建 → 价钮假告警归零、命中区/队列/真 PointerLayer 命中");
        var mgr = WindowsManager.EnsureHost();
        Check(mgr != null, "前提：WindowsManager.EnsureHost() 拿得到");
        if (mgr == null) return null;
        BoosterOfferCell.ResetDiagnosticsForTest();
        var captured = new List<string>();
        Application.LogCallback cb = (cond, stack, type) =>
        {
            if (string.IsNullOrEmpty(cond)) return;
            if (type != LogType.Warning && type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (cond.Contains("[Shop][BoosterOfferCell]") || (cond.Contains("[CardArt]") && cond.Contains("40K_button"))) captured.Add(cond);
        };
        Application.logMessageReceived += cb;
        var host = ShopWindow.Create(mgr);
        try
        {
            mgr.OpenWindow(host);
            var page = host.PageOf(0);
            Check(page != null, "前提：生产商店 host.PageOf(0) 拿得到（唯一页签「增强包」）");
            if (page == null) return host;
            Check(page.IsRealOfferPage && page.IsFlexiblePage && page.RuntimeFlexLayoutActive, "前提：生产 Packs 页（IsRealOfferPage · Flexible · 运行时校正几何 RuntimeFlexLayoutActive）");
            var gs = page.GridScroll;
            Check(gs != null && gs.MaxOffset > 1000f, "前提：横滚区在、MaxOffset>1000（实得 " + (gs != null ? gs.MaxOffset.ToString("F1") : "null") + "）");
            if (gs == null) return host;
            var pl = PointerLayer.Instance;
            Check(pl != null, "前提：PointerLayer.Instance 在（真命中路 ButtonAt 可用）");
            if (pl == null) return host;
            Check(ShopStorefrontManifest.ProductionPacksActive && ShopData.Offers(0).Length == 13, "前提：生产货架 13 件（ShopOfflineModShelf → ShopData.Offers(0)）");

            PxRect vp = ShopTabPage.FlexScrollView;
            float cw = page.PageCellW, ch = page.PageCellH;
            float gapX = page.FlexGapXNow, gapY = page.FlexGapYNow, padL = page.FlexPadLNow, padT = page.FlexPadTNow;
            Check(Mathf.Abs(cw - ShopTabPage.FlexItemW) < 0.01f && Mathf.Abs(ch - ShopTabPage.FlexItemH) < 0.01f, "前提：设计 1920×1080 未触发小屏 ×1.05（cell " + cw.ToString("F1") + "×" + ch.ToString("F1") + "）");

            // 偏移表：0 / 满右 + 旧日志四类几何的定点（右缘：命中框还没进视口→命中框在而 preserveAspect 底图被裁→底图回归；左缘同理）
            float maxO = gs.MaxOffset;
            float[] offs = { 0f, 100f, 145f, 170f, 200f, 250f, 290f, 340f, 370f, 420f, 500f, 571f, 598f, 640f, 715f, 750f, 800f, 850f, 900f, 950f, 997f, 1024f, 1060f, 1140f, 1170f, 1226f, 1260f, 1300f, 1350f, 1400f, maxO };

            int offsetsChecked = 0, builtTotal = 0, expectedSetMismatch = 0, wholeOk = 0, wholeProbeOk = 0, priceExpected = 0, priceBuilt = 0, priceReady = 0, priceAbsentOk = 0,
                priceProbeOk = 0, queueOk = 0, noExtraBtnOk = 0, bgRequired = 0, bgRequiredOk = 0, bgAspectOk = 0;
            var seenBuilt = new bool[13]; var seenWholeProbe = new bool[13]; var seenPriceProbe = new bool[13]; var seenBg = new bool[13];
            var issues = new List<string>();

            for (int oi = 0; oi < offs.Length; oi++)
            {
                gs.SetOffset(offs[oi]);
                float o = gs.Offset;
                offsetsChecked++;
                int warnBefore = captured.Count;

                var content = page.transform.Find("Packs Scroll View/Viewport/Content");
                if (content == null) { issues.Add("o=" + o.ToString("F1") + " Content 节点不在"); continue; }
                var actual = new HashSet<int>();
                for (int k = 0; k < content.childCount; k++)
                {
                    string nm = content.GetChild(k).name;
                    const string pre = "BoosterOfferContainer_";
                    int n;
                    if (nm.StartsWith(pre, StringComparison.Ordinal) && int.TryParse(nm.Substring(pre.Length), out n)) actual.Add(n);
                }
                var expect = new HashSet<int>();
                var rcs = new PxRect[13];
                for (int i = 0; i < 13; i++)
                {
                    int col = i / 2, row = i % 2;
                    float x1 = vp.x1 + padL + col * (cw + gapX) - o;
                    float y1 = vp.y1 + padT + row * (ch + gapY);
                    rcs[i] = new PxRect(x1, y1, x1 + cw, y1 + ch);
                    if (Intersects(rcs[i], vp)) expect.Add(i);
                }
                bool sameSet = actual.Count == expect.Count && actual.SetEquals(expect);
                if (!sameSet)
                {
                    expectedSetMismatch++;
                    issues.Add("o=" + o.ToString("F1") + " 实建格[" + string.Join(",", actual) + "] ≠ 与视口相交格[" + string.Join(",", expect) + "]");
                }
                if (actual.Count != page.OfferCells) issues.Add("o=" + o.ToString("F1") + " OfferCells=" + page.OfferCells + " ≠ Content 子格数 " + actual.Count);

                foreach (int i in actual)
                {
                    builtTotal++; seenBuilt[i] = true;
                    var cell = content.Find("BoosterOfferContainer_" + i);
                    var rc = rcs[i];
                    string tag = "o=" + o.ToString("F1") + " 格" + (i + 1) + " ";
                    WindowButton whole, price;
                    page.OfferButtonsForTest(i, out whole, out price);
                    if (whole == null) { issues.Add(tag + "整卡 raycast target 命中件没建出来"); continue; }
                    var wq = PointerLayer.HitQuadForTest(whole);
                    var wholeR = rc;   // Map(cellRect, (0,0,RootW,RootH)) = cellRect
                    bool wholeHitOk = whole.Interactable && wq != null && wq.RenderQueue == BoosterOfferCell.QOfferHitWhole;
                    if (wholeHitOk) wholeOk++; else issues.Add(tag + "整卡命中件异常（Interactable=" + whole.Interactable + " quad=" + (wq != null) + " q=" + (wq != null ? wq.RenderQueue.ToString() : "-") + "）");
                    // 整卡命中框 = cellRect ∩ 视口（原版 raycast target 整格；MenuDraw.Hit 裁到视口）
                    PxRect whr;
                    if (TryClipRect(wholeR, vp, out whr))
                    {
                        float tx = Mathf.Clamp(rc.CX, whr.x1 + Mathf.Min(2f, whr.W * 0.25f), whr.x2 - Mathf.Min(2f, whr.W * 0.25f));
                        float ty = Mathf.Clamp(rc.y1 + rc.H * 0.15f, whr.y1 + 2f, whr.y2 - 2f);
                        var tp = Ptr(new Vector2(tx, ty), cell);
                        var got = pl.ButtonAt(tp.x, tp.y);
                        if (got == whole) { wholeProbeOk++; seenWholeProbe[i] = true; }
                        else issues.Add(tag + "整卡探针(格上部 " + tx.ToString("F1") + "," + ty.ToString("F1") + ") 命中 `" + (got != null ? got.name : "<null>") + "` ≠ 本格整卡钮（期望 " + whole.name + " on " + whole.transform.parent.name + "）");
                    }

                    PxRect pr = PriceRectOf(rc);
                    PxRect er;
                    bool priceExpectedHere = TryClipRect(pr, vp, out er);
                    Transform gNode = cell.Find("name-bg/Price Display Button/Generic UI Button");
                    var gQuad = gNode != null ? gNode.GetComponent<ImageQuad>() : null;
                    var btns = cell.GetComponentsInChildren<WindowButton>(true);
                    int wantBtnCount = priceExpectedHere ? 2 : 1;

                    if (priceExpectedHere)
                    {
                        priceExpected++;
                        if (price == null)
                        {
                            issues.Add(tag + "价钮布局框∩视口非空（[" + er.x1.ToString("F1") + "," + er.y1.ToString("F1") + "→" + er.x2.ToString("F1") + "," + er.y2.ToString("F1") + "]）但价钮命中件没建出来");
                        }
                        else
                        {
                            priceBuilt++;
                            var pq = PointerLayer.HitQuadForTest(price);
                            bool qOk = wq != null && pq != null && wq.RenderQueue == BoosterOfferCell.QOfferHitWhole && pq.RenderQueue == BoosterOfferCell.QOfferPriceHit && wq.RenderQueue < pq.RenderQueue;
                            if (qOk) queueOk++; else issues.Add(tag + "渲染队列 整卡/价钮 = " + (wq != null ? wq.RenderQueue.ToString() : "-") + "/" + (pq != null ? pq.RenderQueue.ToString() : "-") + " 期望 3032/3033");
                            bool ready = price.Interactable && !price.GrayedForTest && pq != null;
                            if (ready) priceReady++; else issues.Add(tag + "价钮未就绪（Interactable=" + price.Interactable + " gray=" + price.GrayedForTest + " quad=" + (pq != null) + "）");
                            bool blockersOk = btns.Length == wantBtnCount && btns != null && Array.IndexOf(btns, whole) >= 0 && Array.IndexOf(btns, price) >= 0
                                               && cell.Find("name-bg") != null && cell.Find("name-bg").GetComponent<WindowButton>() == null
                                               && gNode != null && gNode.GetComponent<WindowButton>() == null;
                            Transform pd = cell.Find("name-bg/Price Display Button/Generic UI Button/Price Display");
                            if (blockersOk && pd != null && pd.GetComponent<WindowButton>() == null) noExtraBtnOk++;
                            else issues.Add(tag + "命中件/挡板异常：cell 下 WindowButton=" + btns.Length + "（期望 " + wantBtnCount + "）");
                            // 真命中路：价钮「可见命中框」内 5 点全中该格价钮（含 preserveAspect 底图被裁、只剩命中框可见的那一档）
                            float ix = Mathf.Min(2f, er.W * 0.25f), iy = Mathf.Min(2f, er.H * 0.25f);
                            Vector2[] pts =
                            {
                                new Vector2(er.CX, er.CY), new Vector2(er.x1 + ix, er.CY), new Vector2(er.x2 - ix, er.CY),
                                new Vector2(er.CX, er.y1 + iy), new Vector2(er.CX, er.y2 - iy)
                            };
                            int hits = 0; string firstMiss = null;
                            for (int k = 0; k < pts.Length; k++)
                            {
                                var pp = Ptr(pts[k], cell);
                                var got = pl.ButtonAt(pp.x, pp.y);
                                if (got == price) hits++;
                                else if (firstMiss == null) firstMiss = "点" + k + "(" + pts[k].x.ToString("F1") + "," + pts[k].y.ToString("F1") + ")→" + (got != null ? got.name + "@" + got.transform.parent.name : "<null>");
                            }
                            if (hits == pts.Length) { priceProbeOk++; seenPriceProbe[i] = true; }
                            else issues.Add(tag + "价钮命中框 5 点探针只中 " + hits + "/5（" + firstMiss + "；命中框 [" + er.x1.ToString("F1") + "," + er.y1.ToString("F1") + "→" + er.x2.ToString("F1") + "," + er.y2.ToString("F1") + "]）");
                            // 价钮框内 `ButtonAt` 返回的就是价钮 ⇒ 价钮赢整卡（队列 3033 > 3032；上面 5 点全 == price 即证）
                        }
                        // 底图 quad：价钮布局框中心落在视口内 ⇒ preserveAspect 绘制框必含中心 ⇒ 必有 40K_button quad
                        bool centerInside = pr.CX >= vp.x1 + 1f && pr.CX <= vp.x2 - 1f && pr.CY >= vp.y1 + 1f && pr.CY <= vp.y2 - 1f;
                        if (centerInside)
                        {
                            bgRequired++;
                            bool bgOk = gQuad != null && gQuad.Texture != null && gQuad.Texture.name == BoosterOfferCell.PriceButtonArt && gQuad.RenderQueue == BoosterOfferCell.QOfferPriceBg;
                            if (bgOk) { bgRequiredOk++; seenBg[i] = true; }
                            else issues.Add(tag + "价钮中心在视口内但底图 quad 缺/错（quad=" + (gQuad != null) + " tex=" + (gQuad != null && gQuad.Texture != null ? gQuad.Texture.name : "<null>") + " q=" + (gQuad != null ? gQuad.RenderQueue.ToString() : "-") + "）");
                            if (bgOk && price != null && price.Interactable && !price.GrayedForTest)
                            {
                                bool fullInside = pr.x1 >= vp.x1 - 0.01f && pr.x2 <= vp.x2 + 0.01f && pr.y1 >= vp.y1 - 0.01f && pr.y2 <= vp.y2 + 0.01f;
                                if (fullInside)
                                {
                                    var tex = gQuad.Texture;
                                    float wantAsp = tex.width / (float)tex.height;
                                    float gotAsp = gQuad.WorldW / Mathf.Max(1e-6f, gQuad.WorldH);
                                    if (Mathf.Abs(gotAsp - wantAsp) < 0.01f) bgAspectOk++;
                                    else issues.Add(tag + "价钮底图 preserveAspect 宽高比 " + gotAsp.ToString("F3") + " ≠ 贴图 " + wantAsp.ToString("F3"));
                                }
                            }
                        }
                    }
                    else
                    {
                        // 价钮布局框整块在视口外 ⇒ 原版 RectMask2D 下既画不到也点不到：命中件/底图都不建 = 正确
                        bool absentOk = price == null && gQuad == null && btns.Length == 1;
                        if (absentOk) priceAbsentOk++; else issues.Add(tag + "价钮布局框整块在视口外，但仍有残留（price=" + (price != null) + " bgQuad=" + (gQuad != null) + " btnCount=" + btns.Length + "）");
                    }
                }

                int newWarn = captured.Count - warnBefore;
                if (newWarn > 0) issues.Add("o=" + o.ToString("F1") + " 重建冒出 " + newWarn + " 条 BoosterOfferCell/40K_button 告警（首条：" + captured[warnBefore] + "）");
            }
            Application.logMessageReceived -= cb; cb = null;

            int seenCount = 0, seenWholeCount = 0, seenPriceCount = 0, seenBgCount = 0;
            for (int i = 0; i < 13; i++) { if (seenBuilt[i]) seenCount++; if (seenWholeProbe[i]) seenWholeCount++; if (seenPriceProbe[i]) seenPriceCount++; if (seenBg[i]) seenBgCount++; }

            Check(offsetsChecked == 31, "A0 扫过 " + offsetsChecked + " 个横滚偏移（0…MaxOffset=" + maxO.ToString("F1") + "，含旧日志假告警的定点）");
            Check(seenCount == 13 && seenWholeCount == 13, "A0 13/13 格都至少出现过且整卡上部真探针命中过本格整卡钮（出现 " + seenCount + "/13 · 整卡探针 " + seenWholeCount + "/13）");
            Check(seenBgCount == 13 && seenPriceCount == 13, "A0 13/13 格都至少一次画出了 `40K_button` 底图 quad 且价钮命中框真探针命中过（底图 " + seenBgCount + "/13 · 价钮探针 " + seenPriceCount + "/13）");
            Check(expectedSetMismatch == 0, "A1 每个偏移实建格集合 == 与视口相交的格集合（含只露一条边的边缘列；31/31 · 不匹配 " + expectedSetMismatch + "）");
            Check(BoosterOfferCell.PriceArtMissingWarnings == 0 && captured.Count == 0,
                  "★ A2 横滚全程 `[Shop][BoosterOfferCell]` 告警 = 0 条（旧码：N05 日志 49 条 `40K_button 取不到`；实得 告警 " + captured.Count + " 条 · PriceArtMissingWarnings=" + BoosterOfferCell.PriceArtMissingWarnings + "）");
            Check(BoosterOfferCell.PriceHitBrokenWarnings == 0, "★ A2 价钮命中节点真损坏计数 PriceHitBrokenWarnings = 0（旧码把裁切也报成「价钮命中区没建出来」）");
            Check(BoosterOfferCell.PriceBgClippedOutSkips > 0 && BoosterOfferCell.PriceHitClippedOutSkips > 0,
                  "★ A2 反证夹具真踩到旧码误报的两档裁切：底图 preserveAspect 绘制框被视口裁掉而贴图在 " + BoosterOfferCell.PriceBgClippedOutSkips + " 次 · 价钮布局框整块出视口命中件正常跳过 " + BoosterOfferCell.PriceHitClippedOutSkips + " 次（均静默、非缺图/非坏节点）");
            Check(BoosterOfferCell.PriceBgBuilt > 0 && BoosterOfferCell.PriceHitBuilt > 0, "A2 对照：价钮底图真建出 " + BoosterOfferCell.PriceBgBuilt + " 次 · 价钮命中件真建出 " + BoosterOfferCell.PriceHitBuilt + " 次（不是全跳过）");
            Check(builtTotal > 0 && wholeOk == builtTotal, "★ A3 整卡 `raycast target`：建出格 " + builtTotal + " 格次全部有 WindowButton · Interactable=true · 透明 quad 队列=QOfferHitWhole(" + BoosterOfferCell.QOfferHitWhole + ")（实得 " + wholeOk + "/" + builtTotal + "）");
            Check(priceExpected == priceBuilt && priceBuilt > 0 && priceReady == priceBuilt,
                  "★ A4 价钮命中件：布局框∩视口非空 " + priceExpected + " 格次 ⇔ 建出 " + priceBuilt + " 个价钮 Hit（一一对应）· 全部 Interactable=true 且不灰（灰/禁 " + (priceBuilt - priceReady) + "）");
            Check(priceExpected + priceAbsentOk == builtTotal && priceAbsentOk > 0, "A4 反向：价钮布局框整块在视口外的 " + priceAbsentOk + " 格次 · 命中件与底图都不建（原版 RectMask2D 同样点不到；不是缺陷）");
            Check(queueOk == priceBuilt && priceBuilt > 0, "★ A5 队列分层：整卡命中 quad " + BoosterOfferCell.QOfferHitWhole + " < 价钮命中 quad " + BoosterOfferCell.QOfferPriceHit + "（" + queueOk + "/" + priceBuilt + "）");
            Check(noExtraBtnOk == priceBuilt && priceBuilt > 0, "★ A6 无额外挡板：价钮在的格每格 WindowButton 恰 2 颗（整卡 + 价钮）；name-bg / Generic UI Button / Price Display 都是普通件不带 WindowButton（" + noExtraBtnOk + "/" + priceBuilt + "）");
            Check(priceProbeOk == priceBuilt && priceBuilt > 0,
                  "★ A7 真命中路 `PointerLayer.ButtonAt`：每个在视口的价钮命中框内 5 个设计点（中心+四边内缩）全部命中该格价钮（" + priceProbeOk + "/" + priceBuilt + " 个价钮框 · 共 " + (priceProbeOk * 5) + " 次探针；含 preserveAspect 底图被裁但命中框仍在视口内的边缘格）");
            Check(wholeProbeOk > 0 && wholeProbeOk == builtTotal, "★ A7 真命中路：每个建出格上部非价钮区 1 点命中本格整卡按钮（" + wholeProbeOk + "/" + builtTotal + "）");
            Check(bgRequired > 0 && bgRequiredOk == bgRequired, "★ A8 价钮底图：布局框中心在视口内的 " + bgRequired + " 格次全部有 `40K_button` ImageQuad · 队列=QOfferPriceBg(" + BoosterOfferCell.QOfferPriceBg + ")（" + bgRequiredOk + "/" + bgRequired + "）");
            Check(bgAspectOk > 0, "A8 preserveAspect：价钮布局框完整在视口内的格，底图 quad 宽高比 == `40K_button` 贴图宽高比（" + bgAspectOk + " 格次" + "）");
            if (issues.Count > 0)
            {
                int show = Math.Min(issues.Count, 24);
                var sb = new StringBuilder();
                for (int i = 0; i < show; i++) sb.Append("\n    · ").Append(issues[i]);
                Check(false, "A 段问题明细（" + issues.Count + " 条，列前 " + show + "）：" + sb);
            }
            else Debug.Log(Tag + "A 段逐偏移/逐格明细：0 条问题（" + builtTotal + " 格次 · 价钮命中 " + priceBuilt + " · 整卡探针 " + wholeProbeOk + " · 价钮5点探针 " + (priceProbeOk * 5) + "）");
            Debug.Log(Tag + "小结 A：" + builtTotal + " 格次 · 整卡 " + wholeOk + " · 价钮命中 " + priceBuilt + " · 价钮缺(合法裁切) " + priceAbsentOk + " · 底图建出 " + BoosterOfferCell.PriceBgBuilt + " / 裁切跳过 " + BoosterOfferCell.PriceBgClippedOutSkips + " · 命中裁切跳过 " + BoosterOfferCell.PriceHitClippedOutSkips + " · 告警 " + captured.Count);
        }
        finally
        {
            if (cb != null) Application.logMessageReceived -= cb;
        }
        return host;
    }
}
