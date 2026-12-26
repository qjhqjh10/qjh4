// ShopPhaseCAssert.cs — 会话446 · SHELL-SHOP-001 Phase C：真实卡包离线交易闭环硬断言（在隔离临时存档里真写盘/真重载）
//
// 宿主 = `Editor/ShopScene.cs` 的 `RunCore()`（`ShopPhaseBAssert.Run()` 之后同一 sink；Pass/Fail 计入合计）。
// 被测 = `Shell/OfflineShopLedger.cs`（新：报价闸 `OfflineBoosterPriceBook` + 交易账本 `OfflineShopLedger`）·
//        `Shell/BoosterOfferShelf.cs`（价格/价格证据/交易闸由报价表派生）· `Shell/ShopData.cs`（真实条 Buy → 账本 / 新失败哨兵）·
//        `Shell/ShopTabPage.cs`（真实价钮可付可点 → DoRealBuy → Setup 刷 Open(n)；买不起/无价硬禁）·
//        `Shell/BoosterInfoPopup.cs`（真实条价签：无价/买不起硬禁，有真报价才走同一购买链）·
//        真实模型只读/直接用：`Shell/DailyData.cs` 的 `Wallet`（`_ours_Wallet`）· `Shell/BoosterInventory.cs` 的 `Inventories.Containers`（`containers`）· `SaveCenter`。
//
// ============================ 期望从哪来（⛔ 不从被测实现回读）============================
//  · 生产价格：会话446 全量查证（见 `OfflineShopLedger.cs` 文件头）⇒ 没有任何原版卡包 store 报价 ⇒ 生产表 0 条；11 件全部 unavailable/`--`/BuyTradeNotWired。
//  · 扣款期望：独立字面量 StartAmount=2000（`Wallet.StartAmount`，用户 2026-10-24 口径）· 合成夹具价 250 gold ⇒ 2000−250=1750；再买一次 ⇒ 1500。
//    合成价只活在本断言的内存里（Evidence 明写「自检合成价，非原版」），⛔ 不进生产表、不落盘、不是原版价。
//  · 入库期望：真实容器 `Inventories.Containers` 数量精确 +1；⛔ 不碰旧自编 `Inventories.Shop` 真实条计数/假限购；`AvailableOf` 恒 0。
//  · 持久期望：真写到 `SaveCenter.OverrideRoot` / `InventoryStore.OverrideDir` 下的 `_ours_Wallet` 与 `_ours_Inventory.containers`（读盘回读）；
//    再把 Wallet.ResetForTest + BoosterInventoryStore.ResetForTest 模拟「重开进程」后仍读回 1750 / 库存 1。
//  · 开包期望：买入后官方 `Open (1)` → 点它 → `BoosterPackOpenWindow.OpenedFromRealContainer=true`、5 张逐位 == `BoosterTables.RollPackIds("Booster Pack Ultramarines",0,0)`、库存 1→0、钱包不变。
//  · 失败期望：不足 / 未知容器 = 原样不动、不调写盘；钱包写失败或入库写失败 = 退币/撤库存并把内存与盘上状态回读确认恢复，Success=false、哨兵属失败档、计数如实。
//
// ============================ 鉴别力（改坏哪会红）============================
//  · 给生产表塞编造价 ⇒ PHC-01 红；把 ShopPriceRules 的金额/币种改错或扣错钱包键 ⇒ PHC-03 差值/持久条红。
//  · 入库写成假 Owned/假 Available/旧 Shop 计数而不进 Inventories.Containers ⇒ PHC-03/04 红；不落盘 ⇒ 重载条红；先返成功再回滚 ⇒ 回执/哨兵红。
//  · 余额不足仍扣款/入库 ⇒ PHC-05 红；写失败不退币/不撤库存/不恢复盘 ⇒ PHC-07/08 红。
//  · UI 仍把无价条画成可买、或买了不刷新成 Open(n)、或 Open 走自拟 RollPack ⇒ PHC-04 红。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using UnityEngine;

/// <summary>会话446 · Phase C 真实离线交易断言（范围/期望/鉴别力 → 文件头）。</summary>
public static class ShopPhaseCAssert
{
    static readonly CheckSink _sink = new CheckSink("[BPC] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void S(string t) { MenuCheck.Section(_sink, t); }

    const string GoldKey = "40k_topmarquee_currency_gold";
    const string TestDir = "d:/4/_tmp_view/shop_selftest_phc";
    const string SyntheticEvidence = "🔶 自检合成价（非原版；仅 Editor 隔离断言用，不进生产报价表）";

    static Transform Cell(ShopTabPage page, int idx)
    {
        if (page == null) return null;
        var c = page.transform.Find("Packs Scroll View/Viewport/Content");
        return c != null ? c.Find("BoosterOfferContainer_" + idx) : null;
    }

    static string TextOf(Transform t)
    {
        var lb = t != null ? t.GetComponent<Label>() : null;
        return lb != null ? lb.Text : null;
    }

    static string TextureName(Transform t)
    {
        var q = t != null ? t.GetComponent<ImageQuad>() : null;
        return q != null && q.Texture != null ? q.Texture.name : null;
    }

    static void TryReopenShopForPhaseC(ShopWindow host)
    {
        if (host == null) return;
        try
        {
            if (host.CurrentState == WindowState.Background) host.TryOpen();
            else if (host.CurrentState == WindowState.Closed && host.Manager != null) host.Manager.OpenWindow(host);
        }
        catch (Exception) { }
    }

    static int FindContainerIndex(ShopOffer[] arr, string cid)
    {
        if (arr == null) return -1;
        for (int i = 0; i < arr.Length; i++) if (arr[i].IsRealContainerOffer && string.Equals(arr[i].ContainerId, cid, StringComparison.Ordinal)) return i;
        return -1;
    }

    /// <summary>读盘上 `_ours_Wallet` 的该键金额（独立于产品私有回读函数，直接 SaveCenter.Get）。找不到 = int.MinValue。</summary>
    static int DiskWallet(string key)
    {
        var dto = SaveCenter.Get<WalletSave>(Wallet.SaveKey);
        if (dto == null || dto.gold == null) return int.MinValue;
        for (int i = 0; i < dto.gold.Length; i++) if (dto.gold[i] != null && dto.gold[i].key == key) return dto.gold[i].amount;
        return int.MinValue;
    }

    /// <summary>读盘上真实容器背包的落盘数量（中央档优先/旧档兜底）。找不到 = int.MinValue。</summary>
    static int DiskContainer(string cid)
    {
        string name = BoosterInventoryStore.ContainersName;
        string text = SaveCenter.ReadThroughLegacy(SaveKeys.OursInventoryPrefix + name, InventoryStore.StorePath(name));
        if (string.IsNullOrEmpty(text)) return int.MinValue;
        var dto = JsonUtility.FromJson<InventoryStore.StoreDto>(text);
        if (dto == null || dto.rows == null) return int.MinValue;
        for (int i = 0; i < dto.rows.Length; i++) if (dto.rows[i] != null && dto.rows[i].k == cid) return dto.rows[i].amount;
        return int.MinValue;
    }

    static int[] SnapshotAllContainers()
    {
        var rows = BoosterTables.Containers;
        var a = new int[rows != null ? rows.Length : 0];
        for (int i = 0; i < a.Length; i++) a[i] = BoosterOpenOwned.OwnedCount(rows[i].id);
        return a;
    }

    static bool SameInts(int[] a, int[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0; _sink.Failures.Clear();
        S("B2 Phase C（会话446）：真实卡包离线交易（真实报价闸 · 扣真实钱包 · 入真实容器 · 重载 · Open(n) 真五槽 · 不足/未知/写失败回滚）");

        string prevInvDir = InventoryStore.OverrideDir;
        string prevRoot = SaveCenter.OverrideRoot;
        var prevWaitRef = ShopTabPage.LastWaitingPopup; bool prevWaitHad = ShopTabPage.LastWaitingPopupHadNoButton;
        ShopWindow host = null;
        string goldKey = ShopPriceRules.WalletKeyOf(GameCurrency.gold);
        try
        {
            // ---- 隔离存档根：只写 TestDir；先清上次残留 ----
            try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
            Directory.CreateDirectory(TestDir);
            InventoryStore.OverrideDir = TestDir;
            SaveCenter.OverrideRoot = TestDir;
            OfflineBoosterPriceBook.ClearSyntheticPricesForTest();
            OfflineShopLedger.ResetCountersForTest();
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            BoosterInventoryStore.EnsureLoaded();
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            C(goldKey, GoldKey, "PHC-00 前提：gold 的钱包记账键 = MainMenuRuntime 顶栏同款 `" + GoldKey + "`");

            // ======================================================== 一、生产态：没有原版价格真源 ⇒ 一件都不开卖
            S("PHC-01 生产报价闸：原版 store 价格本地查不到 ⇒ 登记表 0 条 · 11 件仍 `--` unavailable 灰硬禁 · 非法/真钱合成记录一律拒收（⛔ 不编价）");
            C(OfflineBoosterPriceBook.ProductionVerifiedCount, 0, "PHC-01 ★ 生产 `VerifiedProduction` = 0 条（没有任何原版卡包 store 报价真源；⛔ 不编造价格）");
            C(OfflineBoosterPriceBook.SyntheticCountForTest, 0, "PHC-01 生产态无自检合成价覆盖");
            var prodShelf = ShopData.Offers(0);
            C(prodShelf.Length, 11, "PHC-01 真实货架仍 11 件");
            int pricedProd = 0, unavailableOk = 0, blockedUi = 0;
            for (int i = 0; i < prodShelf.Length; i++)
            {
                var o = prodShelf[i];
                if (OfflineBoosterPriceBook.HasTradablePrice(o.ContainerId)) pricedProd++;
                if (o.Price.Status == ShopPriceStatus.Unavailable && o.Price.Source == ShopPriceSource.OfflineUnavailable && (int)o.Price.Currency == 50
                    && ShopPriceRules.PlainText(o.Price) == "--" && !ShopPriceRules.IsPurchasable(o.Price) && !ShopPriceRules.CanAfford(o.Price)
                    && !string.IsNullOrEmpty(o.TradeBlockReason) && o.TradeBlockReason.Contains("Phase C") && o.PriceEvidence == null) unavailableOk++;
                bool noPrice = !OfflineBoosterPriceBook.HasTradablePrice(o.ContainerId) || !ShopPriceRules.IsPurchasable(o.Price);
                if (noPrice) blockedUi++;
            }
            C(pricedProd, 0, "PHC-01 ★ 11 件生产报价无一有带证据的可付价");
            C(unavailableOk, 11, "PHC-01 ★ 11 件生产报价全部 Unavailable / OfflineUnavailable / currency=50 / 文本 `--` / 不可付 / 买不起 / TradeBlockReason 非空 / 无价格证据");
            C(blockedUi, 11, "PHC-01 11 件生产条目全部落「无真报价」闸");
            if (prodShelf.Length > 0)
            {
                var ocNo = OfflineShopLedger.TryBuyBooster(prodShelf[0].ContainerId);
                Tr(!ocNo.Success && ocNo.Failure == ShopTradeFailure.PriceUnavailable, "PHC-01 ★ 直调账本买无价真实容器 ⇒ 失败 PriceUnavailable（实得 " + ocNo.Failure + "）");
                C(Wallet.Of(goldKey), 2000, "PHC-01 …钱包仍 2000（一分未扣）");
                C(BoosterOpenOwned.OwnedCount(prodShelf[0].ContainerId), 0, "PHC-01 …真实容器库存仍 0（未入库）");
                Tr(!ocNo.WalletDebited && !ocNo.RolledBack && !ocNo.RollbackIncomplete, "PHC-01 …前置拒绝：没动账/没写盘（不是写失败）");
            }
            int acceptedBad = OfflineBoosterPriceBook.InstallSyntheticPricesForTest(
                new BoosterPriceRecord { ContainerId = "Booster Pack SaimHann", Currency = GameCurrency.gold, Amount = 100, Evidence = SyntheticEvidence },
                new BoosterPriceRecord { ContainerId = "Booster Pack Ultramarines", Currency = GameCurrency.realMoney, Amount = 1999, Evidence = SyntheticEvidence },
                new BoosterPriceRecord { ContainerId = "Booster Pack Ultramarines", Currency = GameCurrency.gold, Amount = -1, Evidence = SyntheticEvidence },
                new BoosterPriceRecord { ContainerId = "Booster Pack Ultramarines", Currency = GameCurrency.unavailable, Amount = 0, Evidence = SyntheticEvidence },
                new BoosterPriceRecord { ContainerId = "Booster Pack Ultramarines", Currency = GameCurrency.gold, Amount = 100, Evidence = "" },
                new BoosterPriceRecord { ContainerId = "Booster Pack Ultramarines", Currency = GameCurrency.gold, Amount = 100, Evidence = null });
            C(acceptedBad, 0, "PHC-01 ★ 非真实容器(自造 SaimHann) / realMoney / 负价 / unavailable / 空证据 ⇒ 全部拒收（0 条进表）");
            C(OfflineBoosterPriceBook.SyntheticCountForTest, 0, "PHC-01 …拒收后覆盖表仍 0 条");
            OfflineBoosterPriceBook.ClearSyntheticPricesForTest();

            // ======================================================== 二、夹具：只给一个真实容器一个合成价
            const string cid = "Booster Pack Ultramarines";
            const string cidHigh = "Booster Pack Ultramarines Expansion";
            const int syntheticPrice = 250;
            const string evidence = SyntheticEvidence + "：Booster Pack Ultramarines = 250 gold";
            int acc = OfflineBoosterPriceBook.InstallSyntheticPricesForTest(new BoosterPriceRecord { ContainerId = cid, Currency = GameCurrency.gold, Amount = syntheticPrice, Evidence = evidence });
            C(acc, 1, "PHC-02 夹具：只在内存装 1 条合成价（UM 基础 250 gold · 明标非原版）");
            S("PHC-02 报价闸按容器生效：只有带证据报价的那件从 `--` 变 `250`+金币小图 · 其余 10 件仍 `--`");
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            var priced = ShopData.Offers(0);
            int idx = FindContainerIndex(priced, cid);
            C(idx, 0, "PHC-02 合成报价落在真实货架首格（UM 基础）");
            int highIdx0 = FindContainerIndex(priced, cidHigh);
            Tr(highIdx0 > 0, "PHC-02 对照容器 UM Expansion 在货架上（idx=" + highIdx0 + "）");
            if (idx < 0) return;
            var po = priced[idx];
            C(po.Price.Currency, GameCurrency.gold, "PHC-02 有证据报价 ⇒ Currency=gold(0)");
            C(po.Price.Amount, 250, "PHC-02 …Amount=250（来自登记表）");
            C(po.Price.Source, ShopPriceSource.OriginalStore, "PHC-02 …Price.Source=OriginalStore");
            C(ShopPriceRules.PlainText(po.Price), "250", "PHC-02 …价签文本 = `250`");
            C(po.PriceEvidence, evidence, "PHC-02 …PriceEvidence 逐字带出证据");
            Tr(string.IsNullOrEmpty(po.TradeBlockReason), "PHC-02 …有真报价 ⇒ TradeBlockReason=null（价格闸放行）");
            Tr(OfflineBoosterPriceBook.HasTradablePrice(cid) && !OfflineBoosterPriceBook.HasTradablePrice(cidHigh), "PHC-02 只有登记的容器有报价；未登记对照容器无");
            int othersUnavailable = 0, othersPriced = 0;
            for (int i = 0; i < priced.Length; i++)
            {
                if (i == idx) continue;
                var oo = priced[i];
                if (oo.Price.Status == ShopPriceStatus.Unavailable && ShopPriceRules.PlainText(oo.Price) == "--" && !string.IsNullOrEmpty(oo.TradeBlockReason) && oo.PriceEvidence == null) othersUnavailable++;
                if (OfflineBoosterPriceBook.HasTradablePrice(oo.ContainerId)) othersPriced++;
            }
            C(othersPriced, 0, "PHC-02 其余 10 件没有任何一件被连带定价");
            C(othersUnavailable, 10, "PHC-02 ★ 其余 10 件仍全部 unavailable / `--` / TradeBlockReason 非空（只开有真源的）");
            Wallet.ResetForTest();
            C(Wallet.Of(goldKey), 2000, "PHC-03 前提：隔离新档真实钱包 gold = 2000（Wallet.StartAmount）");
            C(BoosterOpenOwned.OwnedCount(cid), 0, "PHC-03 前提：真实容器背包 UM 基础 = 0");
            C(DiskWallet(goldKey), int.MinValue, "PHC-03 前提：隔离目录尚无 `_ours_Wallet` 落盘");

            // ======================================================== 三、数据层真实交易：扣款 → 入库 → 落盘 → 重载
            S("PHC-03 真实交易成功（数据层 `ShopData.Buy`）：2000−250=1750 精确扣款 · 真实 Inventories.Containers 0→1 · 两份盘回读 · 重载仍在");
            string receipt = ShopData.Buy(0, idx);
            var o1 = OfflineShopLedger.LastOutcome;
            Tr(ShopData.PurchaseSucceeded(receipt), "PHC-03 ★ `ShopData.Buy(0," + idx + ")` 回执属成功档：`" + receipt + "`");
            C(receipt, po.Name + " ×1", "PHC-03 回执 = 商品名 × 新拥有数 1（不是旧自拟哨兵）");
            Tr(o1.Success && o1.Failure == ShopTradeFailure.None && o1.Persisted, "PHC-03 ★ 账本结果 Success=true · Persisted=true（内存/盘都确认）");
            C(o1.Currency, GameCurrency.gold, "PHC-03 成交币种 = gold");
            C(o1.PriceAmount, 250, "PHC-03 成交金额 = 250");
            C(o1.WalletKey, GoldKey, "PHC-03 钱包键 = 顶栏 gold 键");
            C(o1.WalletBefore, 2000, "PHC-03 …WalletBefore = 2000");
            C(o1.WalletAfter, 1750, "PHC-03 …WalletAfter = 1750");
            C(o1.OwnedBefore, 0, "PHC-03 …OwnedBefore = 0");
            C(o1.OwnedAfter, 1, "PHC-03 …OwnedAfter = 1");
            Tr(o1.WalletDebited && !o1.RolledBack && !o1.RollbackIncomplete, "PHC-03 …WalletDebited=true · 未回滚");
            C(Wallet.Of(goldKey), 1750, "PHC-03 ★ 真实钱包在内存 = 1750（精确 −250）");
            C(Wallet.Of(ShopPriceRules.WalletKeyCrystals), 2000, "PHC-03 对照：其它币种(crystals)未被扣，仍 2000");
            var invInfo = Inventories.Containers.Get(cid);
            Tr(invInfo != null && invInfo.Amount == 1, "PHC-03 ★ 真实 `Inventories.Containers` 该容器条目 Amount = 1（不是假 Owned）");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-03 `BoosterOpenOwned.OwnedCount` = 1");
            C(ShopData.OwnedOf(0, idx), 1, "PHC-03 `ShopData.OwnedOf(0,idx)` = 1（读真实容器背包）");
            C(ShopData.AvailableOf(0, idx), 0, "PHC-03 `AvailableOf` 仍 0（无假限购可扣）");
            int otherContainers = 0;
            var allRows = BoosterTables.Containers;
            for (int i = 0; i < allRows.Length; i++) if (allRows[i].id != cid && BoosterOpenOwned.OwnedCount(allRows[i].id) != 0) otherContainers++;
            C(otherContainers, 0, "PHC-03 其余 10 个真实容器库存仍 0");
            C(DiskWallet(goldKey), 1750, "PHC-03 ★ 盘上 `_ours_Wallet` 的 gold 键 = 1750（SaveCenter.Get 回读）");
            C(DiskContainer(cid), 1, "PHC-03 ★ 盘上真实容器背包该 id = 1（读盘回读）");
            C(DiskContainer(cidHigh), 0, "PHC-03 盘上对照容器 = 0");
            Tr(SaveCenter.Exists(Wallet.SaveKey), "PHC-03 `_ours_Wallet` 存档 key 存在");
            Tr(SaveCenter.Exists(SaveKeys.OursInventoryPrefix + BoosterInventoryStore.ContainersName), "PHC-03 `_ours_Inventory.containers` 存档 key 存在");
            C(OfflineShopLedger.SuccessCount, 1, "PHC-03 账本 SuccessCount = 1");
            C(OfflineShopLedger.FailureCount, 1, "PHC-03 账本 FailureCount 仍 1（只有 PHC-01 的无价拒绝）");
            // —— 模拟重开进程：清内存、复位懒加载闩（不删盘）→ 从盘重读 ——
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            C(Wallet.Of(goldKey), 1750, "PHC-03 ★★ 重载后真实钱包 = 1750（Persist 落盘有效，非仅内存）");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-03 ★★ 重载后真实容器库存 = 1（落盘有效）");
            C(ShopData.OwnedOf(0, idx), 1, "PHC-03 重载后 `OwnedOf(0,idx)` = 1");
            C(ShopData.OwnedOf(0, highIdx0), 0, "PHC-03 重载后未购买对照容器仍 0");

            // ======================================================== 四、UI：已购 Open(n) 真五槽 → 回货架点真价再买一次
            S("PHC-04 真实 UI：已购 ⇒ `Open (1)` 可点 → 开包窗严格真容器五槽（==RollPackIds，库存−1，钱包不变）→ 回货架实显 `250`+金币小图可点 → 真鼠标路径再购 ⇒ Open(1)/1500");
            ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest(); ShopTabPage.ResetOfferCountersForTest();
            var mgr = WindowsManager.EnsureHost();
            Tr(mgr != null, "PHC-04 前提：WindowsManager.EnsureHost 拿得到");
            if (mgr == null) return;
            host = ShopWindow.Create(mgr);
            mgr.OpenWindow(host);
            var page = host.PageOf(0);
            Tr(page != null && page.IsRealOfferPage, "PHC-04 前提：真实 Packs 页在");
            if (page == null) return;
            string open1 = Loc.T("MenuShop/ShopContainer/OpenButton").Replace("{0}", "1");
            C(page.PriceTextForTest(idx), open1, "PHC-04 ★ 买后数据价签 = 官方 OpenButton `" + open1 + "`（n=1）");
            var cellOwned = Cell(page, idx);
            Tr(TextOf(cellOwned != null ? cellOwned.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null) == open1,
               "PHC-04 ★ 屏上实显 `" + open1 + "`（实得 `" + TextOf(cellOwned != null ? cellOwned.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null) + "`）");
            Tr(cellOwned != null && cellOwned.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") == null, "PHC-04 已拥有档不画货币小图（原版文本重载 icon=null）");
            WindowButton wholeOwned, priceOwned;
            page.OfferButtonsForTest(idx, out wholeOwned, out priceOwned);
            Tr(priceOwned != null && priceOwned.Interactable && !priceOwned.GrayedForTest, "PHC-04 ★ 已购 `Open (1)` 价钮可点、不灰");
            if (priceOwned != null) priceOwned.ClickForTest();
            var packWin = page.LastBoosterPack;
            Tr(packWin != null, "PHC-04 ★★ 点 `Open (1)` ⇒ 开出 BoosterPackOpenWindow");
            if (packWin != null)
            {
                Tr(packWin.OpenedFromRealContainer, "PHC-04 ★ 走严格真实容器入口 `OpenedFromRealContainer=true`");
                C(packWin.OpenedContainerId, cid, "PHC-04 …容器 id = " + cid);
                C(packWin.Cards != null ? packWin.Cards.Length : -1, 5, "PHC-04 ★ 开出 5 张（真实容器五槽）");
                string[] expIds = BoosterTables.RollPackIds(cid, 0, 0);
                bool same = expIds != null && expIds.Length == 5 && packWin.Cards != null && packWin.Cards.Length == 5;
                if (same) for (int k = 0; k < 5; k++) if (packWin.Cards[k] == null || packWin.Cards[k].Id != expIds[k]) same = false;
                Tr(same, "PHC-04 ★★ 五张 id 逐位 == RollPackIds(\"" + cid + "\",0,0) = [" + string.Join(",", expIds ?? new string[0]) + "]（购买入库后开的正是真容器，不是旧自拟 RollPack）");
                C(Wallet.Of(goldKey), 1750, "PHC-04 …开包不扣钱：钱包仍 1750");
                C(BoosterOpenOwned.OwnedCount(cid), 0, "PHC-04 ★★ 开包扣真实库存 1：1 → 0");
                C(DiskContainer(cid), 0, "PHC-04 …盘上库存同步为 0");
                C(ShopTabPage.RealContainerOpens, 1, "PHC-04 …`RealContainerOpens` = 1");
                C(OfflineShopLedger.SuccessCount, 1, "PHC-04 …开包不算一次购买：账本 SuccessCount 仍 1");
                try { packWin.Close(); } catch (Exception) { }
            }
            TryReopenShopForPhaseC(host);
            page = host.PageOf(0);
            Tr(page != null, "PHC-04 （编排）关开包窗回商店后取到当前 Packs 页");
            if (page == null) return;
            C(page.PriceTextForTest(idx), "250", "PHC-04 ★ 库存归零后又未拥有 ⇒ 带证据价回显数据价签 `250`");
            Tr(!page.PriceButtonBlocked(idx), "PHC-04 ★ `PriceButtonBlocked(idx)` = false（有真报价 + 余额 1750 ≥ 250 ⇒ 原版可点）");
            var cellPriced = Cell(page, idx);
            var priceTextNode = cellPriced != null ? cellPriced.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null;
            var iconNode = cellPriced != null ? cellPriced.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") : null;
            C(TextOf(priceTextNode), "250", "PHC-04 ★ 屏上价签实显 `250`");
            C(TextureName(iconNode), "40k_topmarquee_currency_gold", "PHC-04 ★ 屏上价签旁实画金币小图 `40k_topmarquee_currency_gold`");
            WindowButton whole2, price2;
            page.OfferButtonsForTest(idx, out whole2, out price2);
            Tr(price2 != null && price2.Interactable && !price2.GrayedForTest, "PHC-04 ★★ 带真报价且买得起：价钮 Interactable=true 且不灰");
            bool priceMissingOld = Cell(page, highIdx0) != null && TextOf(Cell(page, highIdx0).Find("name-bg/Price Display Button/Generic UI Button/Price Display/text")) == "--";
            Tr(priceMissingOld, "PHC-04 同页未登记的对照容器仍实显 `--`（只开有真源的）");
            ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetTradeStateForTest();
            if (price2 != null) price2.ClickForTest();
            var o2 = OfflineShopLedger.LastOutcome;
            Tr(o2.Success && o2.Failure == ShopTradeFailure.None, "PHC-04 ★★★ 点真实价钮 `250` ⇒ 走 ClickOfferPrice→Buy→DoBuy→DoRealBuy→账本 成功（实得 failure=" + o2.Failure + "）");
            C(Wallet.Of(goldKey), 1500, "PHC-04 ★★ 第二次购买后真实钱包 1750 → 1500（精确再 −250）");
            C(o2.WalletBefore, 1750, "PHC-04 …WalletBefore = 1750");
            C(o2.WalletAfter, 1500, "PHC-04 …WalletAfter = 1500");
            C(o2.OwnedBefore, 0, "PHC-04 …OwnedBefore = 0");
            C(o2.OwnedAfter, 1, "PHC-04 …OwnedAfter = 1");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-04 ★★ 真实容器库存 0 → 1");
            C(DiskWallet(goldKey), 1500, "PHC-04 ★ 盘上钱包 = 1500");
            C(DiskContainer(cid), 1, "PHC-04 ★ 盘上容器库存 = 1");
            C(OfflineShopLedger.SuccessCount, 2, "PHC-04 账本 SuccessCount = 2");
            C(page.PriceTextForTest(idx), open1, "PHC-04 ★ 买后数据价签立刻刷新为官方 `" + open1 + "`");
            var cellAfterBuy = Cell(page, idx);
            Tr(TextOf(cellAfterBuy != null ? cellAfterBuy.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null) == open1,
               "PHC-04 ★★ 买后重建屏上实显 `" + open1 + "`（不是仍显示 250 的旧态）");
            Tr(cellAfterBuy != null && cellAfterBuy.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") == null, "PHC-04 买后变 Open(n) 档：货币小图撤掉（原版文本重载 icon=null）");
            Tr(ShopTabPage.LastWaitingPopup == null || ShopTabPage.LastWaitingPopup.CurrentState == WindowState.Closed, "PHC-04 原版等待框已收（同步开合；不留残窗）");
            C(ShopTabPage.LastWaitingPopupHadNoButton, true, "PHC-04 …等待框弹出时 0 钮（原版 MenuShop/WaitingPopup 形状）");

            // ======================================================== 五、余额不足：数据层/UI 双路都拒、零变化
            S("PHC-05 余额不足（对照容器 UM Expansion 合成价 999,999 gold > 余额 1500）：价签带灰硬禁 · 点/直调全拒 · 不扣币不入库 · 不谎报");
            int acc2 = OfflineBoosterPriceBook.InstallSyntheticPricesForTest(
                new BoosterPriceRecord { ContainerId = cid, Currency = GameCurrency.gold, Amount = syntheticPrice, Evidence = evidence },
                new BoosterPriceRecord { ContainerId = cidHigh, Currency = GameCurrency.gold, Amount = 999999, Evidence = SyntheticEvidence + "：UM Expansion = 999999 gold（买不起夹具）" });
            C(acc2, 2, "PHC-05 夹具：覆盖表 2 条合成价（UM 250 / UM Expansion 999999）");
            ShopData.ResetRealShelfCacheForTest();
            page.Setup();
            var priced2 = ShopData.Offers(0);
            int highIdx = FindContainerIndex(priced2, cidHigh);
            Tr(highIdx > 0, "PHC-05 对照容器 UM Expansion 在货架上（idx=" + highIdx + "）");
            if (highIdx <= 0) return;
            C(page.PriceTextForTest(highIdx), "999,999", "PHC-05 高价件数据价签 = N0 `999,999`（价已知才显数字）");
            Tr(page.PriceButtonBlocked(highIdx), "PHC-05 ★ `PriceButtonBlocked(highIdx)` = true（余额 1500 < 999999 ⇒ 原版 HasEnoughCurrency=false 硬禁）");
            var cellHigh = Cell(page, highIdx);
            Tr(TextOf(cellHigh != null ? cellHigh.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null) == "999,999",
               "PHC-05 屏上实显高价 `999,999`（灰但数字仍可见，实得 `" + TextOf(cellHigh != null ? cellHigh.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null) + "`）");
            WindowButton wholeHigh, priceHigh;
            page.OfferButtonsForTest(highIdx, out wholeHigh, out priceHigh);
            Tr(priceHigh != null && !priceHigh.Interactable && priceHigh.GrayedForTest, "PHC-05 ★ 买不起价钮 = 灰材质 + `Interactable=false`（硬禁，不派发）");
            Wallet.ResetForTest();   // 从盘重读 1500（确认走持久余额而非内存残留）
            C(Wallet.Of(goldKey), 1500, "PHC-05 前提：真实钱包（盘上重读）= 1500");
            int tradeBefore = ShopTabPage.TradeRefusals;
            ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetTradeStateForTest();
            if (priceHigh != null) priceHigh.ClickForTest();
            C(ShopTabPage.TradeRefusals, tradeBefore, "PHC-05 ★ 点硬禁价钮 ⇒ 不派发 onClick（TradeRefusals 不增）");
            C(ShopTabPage.AffordRefusals, 0, "PHC-05 …不派发 ⇒ 还没进买不起拒绝支");
            C(Wallet.Of(goldKey), 1500, "PHC-05 …钱包仍 1500");
            C(BoosterOpenOwned.OwnedCount(cidHigh), 0, "PHC-05 …对照容器库存仍 0");
            int successBefore = OfflineShopLedger.SuccessCount, failBefore = OfflineShopLedger.FailureCount;
            string gotPoor = ShopData.Buy(0, highIdx);
            var op = OfflineShopLedger.LastOutcome;
            C(gotPoor, ShopData.BuyInsufficientFunds, "PHC-05 ★★ 直调 `ShopData.Buy(0,highIdx)` ⇒ `BuyInsufficientFunds`（新失败哨兵）");
            Tr(!ShopData.PurchaseSucceeded(gotPoor), "PHC-05 …买不起哨兵 `PurchaseSucceeded` = false（不谎报买到）");
            Tr(!op.Success && op.Failure == ShopTradeFailure.InsufficientFunds && !op.WalletDebited && !op.RolledBack && !op.RollbackIncomplete,
               "PHC-05 ★ 账本结果 InsufficientFunds · 未尝试扣款/回滚（前置只读校验就拒）");
            C(op.WalletBefore, 1500, "PHC-05 …outcome.WalletBefore = 1500");
            C(op.WalletAfter, 1500, "PHC-05 …outcome.WalletAfter = 1500");
            C(op.OwnedBefore, 0, "PHC-05 …outcome.OwnedBefore = 0");
            C(op.OwnedAfter, 0, "PHC-05 …outcome.OwnedAfter = 0");
            C(Wallet.Of(goldKey), 1500, "PHC-05 ★ 余额不足后真实钱包仍 1500");
            C(DiskWallet(goldKey), 1500, "PHC-05 ★ 盘上钱包仍 1500（未写坏）");
            C(BoosterOpenOwned.OwnedCount(cidHigh), 0, "PHC-05 ★ 对照容器真实库存仍 0");
            C(DiskContainer(cidHigh), 0, "PHC-05 ★ 盘上对照容器仍 0");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-05 原本已买的 UM 基础库存仍 1（未误伤）");
            C(OfflineShopLedger.SuccessCount, successBefore, "PHC-05 账本 SuccessCount 不增");
            C(OfflineShopLedger.FailureCount, failBefore + 1, "PHC-05 账本 FailureCount +1（如实记失败）");
            string gotPoorUi = page.Buy(highIdx);
            C(gotPoorUi, ShopTabPage.BuyCannotAfford, "PHC-05 ★ UI `page.Buy(highIdx)` 前置余额闸 ⇒ `BuyCannotAfford`");
            C(ShopTabPage.AffordRefusals, 1, "PHC-05 …UI `AffordRefusals` +1");
            Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null) || ShopTabPage.LastWaitingPopup.CurrentState == WindowState.Closed, "PHC-05 买不起不进入真实交易/不留等待窗");
            C(Wallet.Of(goldKey), 1500, "PHC-05 UI 拒绝后钱包仍 1500");
            C(BoosterOpenOwned.OwnedCount(cidHigh), 0, "PHC-05 UI 拒绝后对照库存仍 0");
            string gotPoorClick = page.ClickOfferPrice(highIdx);
            C(gotPoorClick, ShopTabPage.BuyCannotAfford, "PHC-05 价钮/UI 入口直调同样回 `BuyCannotAfford`（既有 UI 哨兵；真实数据层哨兵 `BuyInsufficientFunds` 已判失败）");

            // ======================================================== 六、未知容器 / 新哨兵档位
            S("PHC-06 未知容器（自造 id/null/空/掉落表 id）：账本前置拒绝 UnknownContainer · 钱包与 11 件真实库存全不变 · 新失败哨兵都判失败");
            int[] snapBeforeUnknown = SnapshotAllContainers();
            int[] walletsBeforeUnknown = { Wallet.Of(goldKey), Wallet.Of(ShopPriceRules.WalletKeyCrystals), Wallet.Of(ShopPriceRules.WalletKeyBlackStones), Wallet.Of(ShopPriceRules.WalletKeyGachaTickets) };
            successBefore = OfflineShopLedger.SuccessCount; failBefore = OfflineShopLedger.FailureCount;
            string[] badIds = { "Booster Pack SaimHann", "Booster Pack Ultramarines Booster", "DT Ultramarines All", null, "", "   " };
            for (int bi = 0; bi < badIds.Length; bi++)
            {
                var ou = OfflineShopLedger.TryBuyBooster(badIds[bi]);
                Tr(!ou.Success && ou.Failure == ShopTradeFailure.UnknownContainer && !ou.WalletDebited && !ou.RolledBack && !ou.RollbackIncomplete,
                   "PHC-06 未知容器 [" + (badIds[bi] ?? "<null>") + "] ⇒ UnknownContainer，未动账未写盘（实得 " + ou.Failure + "）");
            }
            C(OfflineShopLedger.SuccessCount, successBefore, "PHC-06 6 次未知容器后 SuccessCount 不增");
            C(OfflineShopLedger.FailureCount, failBefore + badIds.Length, "PHC-06 FailureCount +6");
            C(Wallet.Of(goldKey), walletsBeforeUnknown[0], "PHC-06 钱包 gold 仍 1500");
            C(Wallet.Of(ShopPriceRules.WalletKeyCrystals), walletsBeforeUnknown[1], "PHC-06 钱包 crystals 不变");
            C(DiskWallet(goldKey), 1500, "PHC-06 盘上钱包仍 1500");
            Tr(SameInts(SnapshotAllContainers(), snapBeforeUnknown), "PHC-06 ★ 11 个真实容器库存快照逐个不变（[] 未入库）");
            Tr(ShopData.PurchaseSucceeded(ShopData.BuyInsufficientFunds) == false && ShopData.PurchaseSucceeded(ShopData.BuyUnknownContainer) == false
               && ShopData.PurchaseSucceeded(ShopData.BuyTradePersistFailed) == false && ShopData.PurchaseSucceeded(ShopData.BuyTradeRollbackIncomplete) == false,
               "PHC-06 ★ 新哨兵 BuyInsufficientFunds / BuyUnknownContainer / BuyTradePersistFailed / BuyTradeRollbackIncomplete 全部 `PurchaseSucceeded=false`");
            Tr(ShopData.BuyInsufficientFunds != ShopData.BuyTradeNotWired && ShopData.BuyTradePersistFailed != ShopData.BuyTradeNotWired && ShopData.BuyTradeRollbackIncomplete != ShopData.BuyTradePersistFailed,
               "PHC-06 各失败档哨兵互不复用（不足/写失败回滚/回滚未完成/无价 可区分）");

            // ======================================================== 七、写失败 → 原子回滚（真固定内存 + 真写失败：用文件顶住目录）
            S("PHC-07 扣款落盘失败（Wallet 写到不可写根）：真实 Grant 失败 → 内存退币回到本次基线 · 容器不入库 · 盘上前一笔 1500/1 原封不动 · 不返回成功");
            Wallet.ResetForTest();
            C(Wallet.Of(goldKey), 1500, "PHC-07 前提：从好目录重读真实钱包 = 1500");
            int ownedBaseBefore = BoosterOpenOwned.OwnedCount(cid);
            C(ownedBaseBefore, 1, "PHC-07 前提：UM 基础真实库存 = 1（上一笔 UI 真买）");
            string goodRoot = SaveCenter.OverrideRoot;
            string blockerWallet = Path.Combine(TestDir, "blocker_wallet_root");
            File.WriteAllText(blockerWallet, "x");
            string badRoot = Path.Combine(blockerWallet, "child");
            SaveCenter.OverrideRoot = badRoot;
            Wallet.ResetForTest();                      // 在新(root坏)进程视角重新懒加载 ⇒ 内存默认 2000
            successBefore = OfflineShopLedger.SuccessCount; failBefore = OfflineShopLedger.FailureCount;
            int incompleteBefore = OfflineShopLedger.RollbackIncompleteCount;
            string gotW = ShopData.Buy(0, idx);         // 数据层也覆盖：已拥有 1 仍可再买一包（账本不按拥有数拦；UI 才走 Open）
            var ow = OfflineShopLedger.LastOutcome;
            C(gotW, ShopData.BuyTradePersistFailed, "PHC-07 ★★ 扣款写失败 ⇒ `ShopData.Buy` 回 `BuyTradePersistFailed`（⛔ 不谎报成功）");
            Tr(!ShopData.PurchaseSucceeded(gotW), "PHC-07 …回执 `PurchaseSucceeded=false`");
            Tr(!ow.Success && ow.Failure == ShopTradeFailure.WalletWriteFailed, "PHC-07 ★ 账本 Failure = WalletWriteFailed（实得 " + ow.Failure + "）");
            Tr(ow.RolledBack && !ow.RollbackIncomplete, "PHC-07 ★ 已走回滚并确认内存恢复：RolledBack=true · RollbackIncomplete=false");
            Tr(!ow.Persisted && !ow.WalletDebited, "PHC-07 …未持久、最终未净扣款（WalletDebited=false）");
            C(ow.WalletBefore, 2000, "PHC-07 本次坏根基线 WalletBefore = 2000（默认档）");
            C(ow.WalletAfter, 2000, "PHC-07 ★ 回滚后 outcome.WalletAfter = 2000（等于本次基线）");
            C(Wallet.Of(goldKey), 2000, "PHC-07 ★★ 真实 Wallet 内存已退币回 2000（不是停在 1750）");
            C(ow.OwnedBefore, 1, "PHC-07 …OwnedBefore = 1");
            C(ow.OwnedAfter, 1, "PHC-07 ★ 容器库存仍 1（扣款失败 ⇒ 不入库）");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-07 ★★ 真实 Inventories.Containers 仍 1（内存未加）");
            C(OfflineShopLedger.SuccessCount, successBefore, "PHC-07 SuccessCount 不增");
            C(OfflineShopLedger.FailureCount, failBefore + 1, "PHC-07 FailureCount +1");
            C(OfflineShopLedger.RollbackIncompleteCount, incompleteBefore, "PHC-07 RollbackIncompleteCount 不增（回滚完整）");
            SaveCenter.OverrideRoot = goodRoot;
            Wallet.ResetForTest();
            C(Wallet.Of(goldKey), 1500, "PHC-07 ★★ 回到好目录重读盘：上一笔真实余额仍 1500（本次失败交易一个字节没改盘）");
            C(DiskWallet(goldKey), 1500, "PHC-07 …盘上值独立回读 = 1500");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-07 …真实库存仍 1");
            C(DiskContainer(cid), 1, "PHC-07 ★ 盘上容器库存仍 1（没有半成功）");

            S("PHC-08 入库落盘失败（库存写到不可写目录，钱包先扣成功）：真退币 1500→1250→1500 · 库存内存 1→2→1 · 盘上余额/库存仍是 1500/1 · 不返回成功");
            string goodInvDir = InventoryStore.OverrideDir;
            string blockerInv = Path.Combine(TestDir, "blocker_inventory_dir");
            File.WriteAllText(blockerInv, "x");
            InventoryStore.OverrideDir = Path.Combine(blockerInv, "sub");   // StoreOn=true（非空）但创建目录必失败
            Wallet.ResetForTest();
            C(Wallet.Of(goldKey), 1500, "PHC-08 前提：好钱包根重读 = 1500");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-08 前提：真实库存（内存已装）= 1");
            successBefore = OfflineShopLedger.SuccessCount; failBefore = OfflineShopLedger.FailureCount;
            incompleteBefore = OfflineShopLedger.RollbackIncompleteCount;
            string gotI = ShopData.Buy(0, idx);
            var oi = OfflineShopLedger.LastOutcome;
            C(gotI, ShopData.BuyTradePersistFailed, "PHC-08 ★★ 入库写失败 ⇒ 回 `BuyTradePersistFailed`（已退币回滚，不谎报成功）");
            Tr(!ShopData.PurchaseSucceeded(gotI), "PHC-08 …回执 `PurchaseSucceeded=false`");
            Tr(!oi.Success && oi.Failure == ShopTradeFailure.ContainerWriteFailed, "PHC-08 ★ 账本 Failure = ContainerWriteFailed（实得 " + oi.Failure + "）");
            Tr(oi.RolledBack && !oi.RollbackIncomplete && !oi.WalletDebited && !oi.Persisted, "PHC-08 ★ 回滚完整：RolledBack=true · RollbackIncomplete=false · 最终 WalletDebited=false · Persisted=false");
            C(oi.WalletBefore, 1500, "PHC-08 扣款前 WalletBefore = 1500");
            C(oi.WalletAfter, 1500, "PHC-08 ★ 退币后 outcome.WalletAfter = 1500（等于扣款前）");
            C(oi.OwnedBefore, 1, "PHC-08 入库前 OwnedBefore = 1");
            C(oi.OwnedAfter, 1, "PHC-08 ★ 撤库存后 outcome.OwnedAfter = 1（没多出半包）");
            C(Wallet.Of(goldKey), 1500, "PHC-08 ★★ 真实钱包最终 = 1500（先扣到 1250，回滚退回 1500）");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-08 ★★ 真实容器库存最终 = 1（内存加了又撤）");
            C(OfflineShopLedger.SuccessCount, successBefore, "PHC-08 SuccessCount 不增");
            C(OfflineShopLedger.FailureCount, failBefore + 1, "PHC-08 FailureCount +1");
            C(OfflineShopLedger.RollbackIncompleteCount, incompleteBefore, "PHC-08 RollbackIncompleteCount 不增（退币已回读确认）");
            C(DiskWallet(goldKey), 1500, "PHC-08 ★★ 盘上 `_ours_Wallet` 回读到 1500（扣款已退回盘上）");
            C(DiskContainer(cid), 1, "PHC-08 ★★ 盘上真实容器库存仍 1（InventoryStore.StorePath 坏目录下中央档真值未变）");
            InventoryStore.OverrideDir = goodInvDir;
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            C(Wallet.Of(goldKey), 1500, "PHC-08 ★ 重载（好目录）：真实钱包仍 1500");
            C(BoosterOpenOwned.OwnedCount(cid), 1, "PHC-08 ★ 重载（好目录）：真实容器库存仍 1（失败交易无半成功、无丢库存）");
            C(ShopData.OwnedOf(0, idx), 1, "PHC-08 重载后 OwnedOf(0,idx) = 1");
            C(DiskWallet(goldKey), 1500, "PHC-08 收尾：盘上钱包 1500");
            C(DiskContainer(cid), 1, "PHC-08 收尾：盘上容器 1");

            S("小结：✓ " + _sink.Pass + " · ✗ " + _sink.Fail + "（PHC：Phase C 真实交易 · 价格真源为空保持 -- · 扣款/入库/重载/Open真五槽/不足/未知/写失败回滚）");
        }
        finally
        {
            try { var pp = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterInfoPopup>() : null; if (pp != null) pp.Close(); } catch (Exception) { }
            try { var opw = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterPackOpenWindow>() : null; if (opw != null) opw.Close(); } catch (Exception) { }
            try { if (host != null) { try { host.Close(); } catch (Exception) { } UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            OfflineBoosterPriceBook.ClearSyntheticPricesForTest();
            OfflineShopLedger.ResetCountersForTest();
            try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            InventoryStore.OverrideDir = prevInvDir;
            SaveCenter.OverrideRoot = prevRoot;
            ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest(); ShopTabPage.ResetOfferCountersForTest();
            ShopTabPage.LastWaitingPopup = prevWaitRef; ShopTabPage.LastWaitingPopupHadNoButton = prevWaitHad;
            try
            {
                ShopData.ResetRealShelfCacheForTest();
                ShopData.DeleteStoreForTest();
                ShopData.ResetForTest();
                ShopData.DeleteStoreForTest();
                OfflineBoosterPriceBook.ClearSyntheticPricesForTest();
                ShopData.ResetRealShelfCacheForTest();
            }
            catch (Exception) { }
        }
    }
}
