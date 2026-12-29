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
using RuleEngine;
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

    /// <summary>读盘上卡牌背包 `cards` 里这张卡的落盘拥有数（独立于产品私有回读函数）。找不到 = int.MinValue。</summary>
    static int DiskCard(string cardId)
    {
        string name = CardProgress.InventoryName;
        string text = SaveCenter.ReadThroughLegacy(SaveKeys.OursInventoryPrefix + name, InventoryStore.StorePath(name));
        if (string.IsNullOrEmpty(text)) return int.MinValue;
        var dto = JsonUtility.FromJson<InventoryStore.StoreDto>(text);
        if (dto == null || dto.rows == null) return int.MinValue;
        for (int i = 0; i < dto.rows.Length; i++) if (dto.rows[i] != null && dto.rows[i].k == cardId) return dto.rows[i].amount;
        return int.MinValue;
    }

    /// <summary>读盘上 `SaveKeys.CrateCounters` 里这一容器的保底计数（独立回读）；没有 = null。</summary>
    static BoosterCrateCounter DiskCounter(string key)
    {
        var dto = SaveCenter.Get<BoosterCrateCountersSave>(BoosterOpenLedger.SaveKey);
        if (dto == null || dto.counters == null) return null;
        for (int i = 0; i < dto.counters.Length; i++)
        {
            var c = dto.counters[i];
            if (c != null && c.key == key) return c.Clone();
        }
        return null;
    }

    static bool SameCounter(BoosterCrateCounter a, BoosterCrateCounter b)
    {
        if (a == null || b == null) return a == b;
        return a.key == b.key && a.cratesOpened == b.cratesOpened && a.cratesOpenedLeg == b.cratesOpenedLeg && a.lastLegCrateIndex == b.lastLegCrateIndex;
    }

    static bool HasLegendary(CardDef[] cards)
    {
        if (cards == null) return false;
        for (int i = 0; i < cards.Length; i++) if (BoosterPackOpenWindow.RarityInt(cards[i]) == 4) return true;   // 会话466：Special=5 不是传奇
        return false;
    }

    static bool IsLegendary(CardDef c) { return BoosterPackOpenWindow.RarityInt(c) == 4; }   // 会话466：Special=5 不是传奇

    /// <summary>把 `_ours_Wallet` 的旧档直接写进隔离目录（独立于被测 `Wallet.Save`，用 `SaveCenter.Set` 落一份合成旧档）。</summary>
    static void WriteLegacyWallet(string dir, params WalletEntry[] entries)
    {
        Directory.CreateDirectory(dir);
        SaveCenter.OverrideRoot = dir;
        var dto = new WalletSave { gold = entries };
        bool ok = SaveCenter.Set(Wallet.SaveKey, dto);
        if (!ok) throw new Exception("夹具写旧钱包档失败：" + SaveCenter.LastWriteError);
    }

    static WalletEntry WE(string k, int v) { return new WalletEntry { key = k, amount = v }; }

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
        string prevCardPath = CardProgress.OverridePath; bool prevCardPersist = CardProgress.PersistOn;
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
            // 🆕 会话447：卡牌进度/卡背包装配也隔离到同一个临时目录（开包真发卡会写这两处；⛔ 不碰玩家真档）
            CardProgress.OverridePath = Path.Combine(TestDir, "WarpforgeCardLevels.json");
            CardProgress.ResetForTest(); CardProgress.SetPersistForTest(true); CardProgress.ReloadFromDiskForTest();
            BoosterOpenLedger.ResetForTest();
            Inventories.EnsureCardsSeededForCardAdd();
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

            // ======================================================== 九、会话447：钱包键统一 + 真实开包发卡 + 30 包保底（SHELL-SHOP-001）
            {
                S("PHC-09 真实开包真发卡（会话447）：PHC-04 的 UI 严格 Open 已把 5 张真发进库存；数据层再开一包逐张 +1 · 重复照常累加 · 卡片/卡背/计数落盘 · 卖多余副本入账顶栏可见");
                string pkCid = cid;
                string[] pkUiIds = BoosterTables.RollPackIds(pkCid, 0, 0);
                var pkUiOut = BoosterOpenLedger.LastOutcome;
                var pkRecUi = BoosterOpenLedger.Snapshot(pkCid);
                Tr(pkUiOut.Success && pkUiOut.ContainerId == pkCid && pkUiOut.GuaranteeApplied == false, "PHC-09 ★ PHC-04 那次 UI `Open (1)` 经 `BoosterOpenLedger` 成功（Success=" + pkUiOut.Success + " · 保底=" + pkUiOut.GuaranteeApplied + "）");
                Tr(pkRecUi != null && pkRecUi.cratesOpened == 1, "PHC-09 ★ UI 开包后保底计数已入库：`crateCounters[\"" + pkCid + "\"].CratesOpened` = " + (pkRecUi != null ? pkRecUi.cratesOpened : -1) + "（期望 1）");
                C(BoosterOpenLedger.SuccessCount, 1, "PHC-09 账本 SuccessCount = 1（只有 PHC-04 那一次真实开包）");
                bool pkUiIdsOk = pkUiOut.CardIds != null && pkUiOut.CardIds.Length == 5 && pkUiIds != null && pkUiIds.Length == 5;
                if (pkUiIdsOk) for (int k = 0; k < 5; k++) if (pkUiOut.CardIds[k] != pkUiIds[k]) pkUiIdsOk = false;
                Tr(pkUiIdsOk, "PHC-09 ★ UI 开出的 5 张 == RollPackIds(\"" + pkCid + "\",0,0) = [" + string.Join(",", pkUiIds ?? new string[0]) + "]");
                int pkUiCardOk = 0;
                if (pkUiOut.CardIds != null && pkUiOut.OwnedAfterExpected != null && pkUiOut.OwnedBefore != null)
                    for (int k = 0; k < pkUiOut.CardIds.Length; k++)
                    {
                        var dc = CollectionData.Card(pkUiOut.CardIds[k]);
                        if (dc == null) continue;
                        int cur = CardProgress.Owned(dc.Id, dc.Rarity);
                        int diskCur = DiskCard(dc.Id);
                        // 本包这张卡一共出现几次（例：UM94 出现 2 次 ⇒ 拥有数必须 = 开包前 +2；不是按不同卡只 +1）
                        int totalOcc = 0; for (int j = 0; j < pkUiOut.CardIds.Length; j++) if (pkUiOut.CardIds[j] == dc.Id) totalOcc++;
                        int wantFinal = pkUiOut.OwnedBefore[k] + totalOcc;
                        // 逐格核：真实 CardProgress.Owned == 盘上 cards.json 行 == 开包前 + 整包出现次数；账本读数 OwnedAfterExpected[k]（该卡开包后最终值）同值
                        if (cur == wantFinal && diskCur == wantFinal && pkUiOut.OwnedAfterExpected[k] == wantFinal) pkUiCardOk++;
                    }
                C(pkUiCardOk, 5, "PHC-09 ★★ 展示的 5 张逐张 == 已入库：`CardProgress.Owned` 与盘上 `cards.json` 行 = 开包前+1（5/5 命中）");

                // —— 数据层再开一包（UM 存货 1 → 0），逐张真 +1 ——
                const int pkSeed2 = 424242;
                string[] pkIds2 = BoosterTables.RollPackIds(pkCid, 0, pkSeed2);
                var pkDefs2 = new CardDef[5]; for (int k = 0; k < 5; k++) pkDefs2[k] = pkIds2 != null && k < pkIds2.Length ? CollectionData.Card(pkIds2[k]) : null;
                var pkPrior2 = new Dictionary<string, int>(); var pkExp2 = new Dictionary<string, int>(); var pkRar2 = new Dictionary<string, string>();
                for (int k = 0; k < 5; k++) { string id = pkIds2[k]; string rr = pkDefs2[k] != null ? pkDefs2[k].Rarity : ""; if (!pkPrior2.ContainsKey(id)) { pkPrior2[id] = CardProgress.Owned(id, rr); pkRar2[id] = rr; pkExp2[id] = pkPrior2[id]; } pkExp2[id] = pkExp2[id] + 1; }
                int pkUiOpened = pkRecUi != null ? pkRecUi.cratesOpened : 0; int pkUiLeg = pkRecUi != null ? pkRecUi.cratesOpenedLeg : 0; int pkUiLast = pkRecUi != null ? pkRecUi.lastLegCrateIndex : 0;
                int pkWallet0 = Wallet.Of(goldKey);
                int pkSucc0 = BoosterOpenLedger.SuccessCount;
                C(BoosterOpenOwned.OwnedCount(pkCid), 1, "PHC-09 前提：UM 真实容器存货仍 1（PHC-08 回滚后）");
                var pkTook = BoosterOpenOwned.TryTakeOwnedCards(pkCid, pkSeed2, out var pkCards2, out var pkWhy2);
                var pkO2 = BoosterOpenLedger.LastOutcome;
                Tr(pkTook && pkCards2 != null && pkCards2.Length == 5, "PHC-09 ★★ 数据层 `TryTakeOwnedCards` 成功（reason=" + (pkWhy2 ?? "null") + "）");
                bool pkIds2Ok = pkCards2 != null && pkCards2.Length == 5;
                if (pkIds2Ok) for (int k = 0; k < 5; k++) if (pkCards2[k] == null || pkCards2[k].Id != pkIds2[k]) pkIds2Ok = false;
                Tr(pkIds2Ok, "PHC-09 返回的 5 张 == RollPackIds(\"" + pkCid + "\",0," + pkSeed2 + ")");
                Tr(pkO2.Success && pkO2.Failure == BoosterOpenFailure.None && pkO2.Persisted, "PHC-09 账本结果 Success · Failure=None · Persisted=true");
                Tr(!pkO2.GuaranteeApplied && pkO2.RolledContainerId == pkCid && pkO2.HasLegendaryLink, "PHC-09 第 " + (pkUiOpened + 1) + " 包未到保底：摇的是普通容器 `" + pkCid + "`（HasLegendaryLink=true 备着）");
                C(BoosterOpenLedger.SuccessCount, pkSucc0 + 1, "PHC-09 账本 SuccessCount +1");
                C(BoosterOpenOwned.OwnedCount(pkCid), 0, "PHC-09 ★ 真实容器存货 1 → 0（内存）");
                C(DiskContainer(pkCid), 0, "PHC-09 ★ 盘上 `containers` 该容器 = 0");
                C(Wallet.Of(goldKey), pkWallet0, "PHC-09 开包不动钱包：gold 仍 " + pkWallet0);
                int pkMemOk = 0, pkDiskOk = 0, pkBeforeOk = 0;
                for (int k = 0; k < 5; k++)
                {
                    string id = pkIds2[k]; string rr = pkRar2[id];
                    if (pkO2.OwnedBefore[k] == pkPrior2[id]) pkBeforeOk++;
                    if (CardProgress.Owned(id, rr) == pkExp2[id]) pkMemOk++;
                    if (DiskCard(id) == pkExp2[id]) pkDiskOk++;
                    if (k < 4) { bool later = false; for (int j = k + 1; j < 5; j++) if (pkIds2[j] == id) later = true; if (later) { /* 中间出现：Owned 应为 prior + 已出现次数；上面 pkMemOk 按最终值判，留给末位 */ } }
                }
                C(pkBeforeOk, 5, "PHC-09 `OwnedBefore[k]` 逐位 == 开包前 CardProgress.Owned");
                C(pkMemOk, 5, "PHC-09 ★★★ 开出的 5 张逐张真进库存：`CardProgress.Owned(id,rarity)` == 开包前 + 出现次数（5/5；重复卡照常累加）");
                C(pkDiskOk, 5, "PHC-09 ★★★ 落盘：盘上 `cards.json` 每张开出卡的行 == 开包后拥有数（5/5）");
                var pkCpSave = SaveCenter.Get<CardProgressSave>(SaveKeys.OursCardProgress);
                int pkProgOk = 0;
                foreach (var kv in pkExp2)
                {
                    if (pkCpSave == null || pkCpSave.owned == null) break;
                    for (int j = 0; j < pkCpSave.owned.Count; j++) if (pkCpSave.owned[j] != null && pkCpSave.owned[j].id == kv.Key && pkCpSave.owned[j].v == kv.Value) { pkProgOk++; break; }
                }
                C(pkProgOk, pkExp2.Count, "PHC-09 …`WarpforgeCardLevels.json`（`_ours_CardProgress`）里这 " + pkExp2.Count + " 张不同卡的 `owned` 也同步为开包后值");
                int pkExpOpened = pkUiOpened + 1; int pkExpLeg = pkUiLeg + (pkO2.LegendaryHit ? 1 : 0); int pkExpLast = pkO2.LegendaryHit ? pkExpOpened : pkUiLast;
                var pkExpRec = new BoosterCrateCounter { key = pkCid, cratesOpened = pkExpOpened, cratesOpenedLeg = pkExpLeg, lastLegCrateIndex = pkExpLast };
                C(pkO2.CratesOpenedBefore, pkUiOpened, "PHC-09 outcome.CratesOpenedBefore = " + pkUiOpened);
                C(pkO2.CratesOpenedAfter, pkExpOpened, "PHC-09 outcome.CratesOpenedAfter = " + pkExpOpened);
                C(pkO2.CratesSinceAfter, pkExpRec.SinceLastLegendary, "PHC-09 outcome.CratesSinceAfter = " + pkExpRec.SinceLastLegendary + "（本次" + (pkO2.LegendaryHit ? "出了" : "没出") + "传奇）");
                Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCid), pkExpRec), "PHC-09 ★ 内存计数 = { opened " + pkExpOpened + " · leg " + pkExpLeg + " · lastLeg " + pkExpLast + " }");
                Tr(SameCounter(DiskCounter(pkCid), pkExpRec), "PHC-09 ★ 盘上 `" + BoosterOpenLedger.SaveKey + "` 回读 = 同一份计数（落盘）");
                // —— 重开进程视角：计数从盘重读仍一致；CardProgress 从盘重读后拥有数仍为开包后值 ——
                BoosterOpenLedger.ResetForTest();
                Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCid), pkExpRec), "PHC-09 ★★ 重载计数（`BoosterOpenLedger.ResetForTest` 后再读）仍 = { opened " + pkExpOpened + " · leg " + pkExpLeg + " · lastLeg " + pkExpLast + " }");
                CardProgress.ReloadFromDiskForTest();
                int pkReloadOk = 0; foreach (var kv in pkExp2) if (CardProgress.Owned(kv.Key, pkRar2[kv.Key]) == kv.Value) pkReloadOk++;
                C(pkReloadOk, pkExp2.Count, "PHC-09 ★★ 重载 `CardProgress` 存档后这些卡拥有数仍 = 开包后值（落盘保持）");

                // —— 卖多余副本 → 入顶栏同一本账 ——
                string pkSellId = pkIds2[0]; string pkSellRar = pkRar2[pkSellId];
                int pkSellOwned0 = CardProgress.Owned(pkSellId, pkSellRar); int pkSpares0 = CardProgress.Spares(pkSellId, pkSellRar);
                Tr(pkSpares0 > 0, "PHC-09 前提：`" + pkSellId + "`（" + pkSellRar + "）有多余副本可卖（Spares=" + pkSpares0 + "；开出的重复张数已计入）");
                int pkGoldBeforeSell = Wallet.Of(goldKey);
                CardSell.SellSpareCardsRecursive(new Dictionary<string, int> { { pkSellId, 1 } });
                int pkSoldGold = CardSell.LastSoldGold;
                C(CardSell.LastSoldCopies, 1, "PHC-09 卖 1 张多余副本");
                Tr(pkSoldGold > 0 && pkSoldGold == CardSell.GoldFor(pkSellRar), "PHC-09 卖价 = CardSell.GoldFor(\"" + pkSellRar + "\") = " + pkSoldGold + "（🔶 自定单价表）");
                C(CardProgress.Owned(pkSellId, pkSellRar), pkSellOwned0 - 1, "PHC-09 卖副本真扣 1 张：" + pkSellOwned0 + " → " + (pkSellOwned0 - 1));
                C(Wallet.Of(goldKey), pkGoldBeforeSell + pkSoldGold, "PHC-09 ★★ 卖副本入账到**顶栏金币权威桶**：gold " + pkGoldBeforeSell + " → " + Wallet.Of(goldKey) + "（+" + pkSoldGold + "）");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurGold), pkGoldBeforeSell + pkSoldGold, "PHC-09 ★★ 顶栏读数 `OwnedOf(CurGold)` = " + (pkGoldBeforeSell + pkSoldGold) + "（与钱包同一格）");
                C(Wallet.Of("gold"), pkGoldBeforeSell + pkSoldGold, "PHC-09 旧孤儿键 `gold` 现在读同一桶 = " + (pkGoldBeforeSell + pkSoldGold));
                C(Wallet.Of("40k_general_icon_currency_gold"), pkGoldBeforeSell + pkSoldGold, "PHC-09 金币大图名别名读同一桶");
                C(DiskWallet(goldKey), pkGoldBeforeSell + pkSoldGold, "PHC-09 盘上 `_ours_Wallet` 的权威金币键 = " + (pkGoldBeforeSell + pkSoldGold));

                // ======================================================== 十、缺货 / 未知容器：前置拒绝，零变化
                S("PHC-10 真实开包前置拒绝：无存货 `NoStock` / 未知容器 `InvalidContainer` ⇒ 不扣、不发卡、不动计数、不写盘");
                int pkSuccA = BoosterOpenLedger.SuccessCount, pkFailA = BoosterOpenLedger.FailureCount;
                int pkGoldA = Wallet.Of(goldKey); int pkOwnedA = BoosterOpenOwned.OwnedCount(pkCid); var pkRecA = BoosterOpenLedger.Snapshot(pkCid);
                int pkCardA = CardProgress.Owned(pkSellId, pkSellRar);
                bool pkNo = BoosterOpenOwned.TryTakeOwnedCards(pkCid, 7, out var pkNoCards, out var pkNoWhy);
                var pkNoOut = BoosterOpenLedger.LastOutcome;
                Tr(!pkNo && pkNoCards == null && !string.IsNullOrEmpty(pkNoWhy), "PHC-10 ★ 存货 0 再开 ⇒ false + 原因非空（" + (pkNoWhy ?? "null") + "）");
                Tr(!pkNoOut.Success && pkNoOut.Failure == BoosterOpenFailure.NoStock && !pkNoOut.RolledBack && !pkNoOut.RollbackIncomplete, "PHC-10 账本 Failure=NoStock · 未动账未回滚");
                int pkFailB = BoosterOpenLedger.FailureCount;
                bool pkBad = BoosterOpenOwned.TryTakeOwnedCards("Booster Pack SaimHann", 7, out var pkBadCards, out var pkBadWhy);
                Tr(!pkBad && pkBadCards == null && !string.IsNullOrEmpty(pkBadWhy) && BoosterOpenLedger.LastOutcome.Failure == BoosterOpenFailure.InvalidContainer, "PHC-10 ★ 未知容器 `Booster Pack SaimHann` ⇒ InvalidContainer（" + BoosterOpenLedger.LastOutcome.Failure + "）");
                C(BoosterOpenLedger.SuccessCount, pkSuccA, "PHC-10 SuccessCount 不增");
                C(BoosterOpenLedger.FailureCount, pkFailB + 1, "PHC-10 FailureCount：NoStock +1、InvalidContainer +1");
                C(Wallet.Of(goldKey), pkGoldA, "PHC-10 钱包不变");
                C(BoosterOpenOwned.OwnedCount(pkCid), pkOwnedA, "PHC-10 容器库存不变");
                C(CardProgress.Owned(pkSellId, pkSellRar), pkCardA, "PHC-10 卡拥有数不变");
                Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCid), pkRecA), "PHC-10 保底计数不变");

                // ======================================================== 十一、30 包保底（官方词条 + CrateInfo 语义）：边界 29→30 强制传奇容器 · 重置 · 落盘重载
                S("PHC-11 30 包保底：`CratesSinceLastLegendary` 28→29 仍普通槽；29→30 本次强制从 `legendaryContainer` 摇出传奇并归 0；自然传奇也归 0；计数落盘重载");
                string pkCidG = "Booster Pack Ultramarines Expansion";
                string pkLegG = "Booster Pack Legendary Ultramarines Expansion";
                BoosterContainerRow pkRowG; Tr(BoosterTables.TryGetContainer(pkCidG, out pkRowG) && pkRowG != null && pkRowG.legendary == pkLegG, "PHC-11 前提：`" + pkCidG + "`.legendary == `" + pkLegG + "`（原版 SO `legendaryContainer.targetId`）");
                BoosterContainerRow pkRowL; Tr(BoosterTables.TryGetContainer(pkLegG, out pkRowL) && pkRowL != null && pkRowL.slots != null && pkRowL.slots.Length == 5 && pkRowL.slots[0].EndsWith(" R4"), "PHC-11 前提：Legendary 容器第一槽是 R4 传奇掉落表（" + (pkRowL != null && pkRowL.slots != null ? pkRowL.slots[0] : "?") + "）");
                C(BoosterInfoPopup.GuaranteeThreshold, 30, "PHC-11 阈值 = 30（原版 `BoosterInfoPopup.ToFocus` 的 `/30`；官方词条 LegendaryTooltip）");
                var pkItemG = new ContainerItem(pkCidG, pkCidG);
                int pkStockG0 = BoosterOpenOwned.OwnedCount(pkCidG);
                Inventories.Containers.Add(pkItemG, 20);
                Tr(BoosterInventoryStore.SaveContainers(), "PHC-11 夹具：给 `" + pkCidG + "` 真入库 20 个并落盘");
                C(BoosterOpenOwned.OwnedCount(pkCidG), pkStockG0 + 20, "PHC-11 夹具后存货 = " + (pkStockG0 + 20));
                var pkSeedDto = new BoosterCrateCountersSave { counters = new[] { new BoosterCrateCounter { key = pkCidG, cratesOpened = 28, cratesOpenedLeg = 0, lastLegCrateIndex = 0 } } };
                Tr(SaveCenter.Set(BoosterOpenLedger.SaveKey, pkSeedDto), "PHC-11 夹具：把 `" + pkCidG + "` 的计数预置为 opened=28 · lastLeg=0（since=28）并落盘");
                BoosterOpenLedger.ResetForTest();
                Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCidG), pkSeedDto.counters[0]), "PHC-11 前提：重载后计数 = opened 28 · lastLeg 0 · since 28");
                int pkNoLegSeed = -1, pkLegSeed = -1;
                for (int sd = 0; sd < 5000 && (pkNoLegSeed < 0 || pkLegSeed < 0); sd++)
                {
                    string[] cand = BoosterTables.RollPackIds(pkCidG, 0, sd);
                    if (cand == null || cand.Length != 5) continue;
                    bool okAll = true, leg = false;
                    for (int k = 0; k < 5; k++) { var dd = CollectionData.Card(cand[k]); if (dd == null) { okAll = false; break; } if (IsLegendary(dd)) leg = true; }
                    if (!okAll) continue;
                    if (!leg && pkNoLegSeed < 0) pkNoLegSeed = sd;
                    if (leg && pkLegSeed < 0) pkLegSeed = sd;
                }
                Tr(pkNoLegSeed >= 0, "PHC-11 夹具：找到普通槽摇不出传奇的 seed = " + pkNoLegSeed);
                Tr(pkLegSeed >= 0, "PHC-11 夹具：找到普通槽自然摇出传奇的 seed = " + pkLegSeed);
                if (pkNoLegSeed < 0 || pkLegSeed < 0) { C("seed-scan", "found", "PHC-11 夹具缺 seed，后续保底断言无法进行"); }
                else
                {
                    // ① since=28：本次不是第 30 包 ⇒ 照普通容器摇，且该 seed 无传奇
                    int pkStock1 = BoosterOpenOwned.OwnedCount(pkCidG);
                    bool pkA = BoosterOpenLedger.TryOpenRealContainer(pkCidG, pkNoLegSeed, out var pkCardsA, out var pkWhyA);
                    var pkOA = BoosterOpenLedger.LastOutcome;
                    Tr(pkA && pkCardsA != null && pkCardsA.Length == 5, "PHC-11 ① since=28 开包成功（" + (pkWhyA ?? "null") + "）");
                    Tr(!pkOA.GuaranteeApplied && pkOA.RolledContainerId == pkCidG && pkOA.CratesSinceBefore == 28 && pkOA.HasLegendaryLink, "PHC-11 ① since=28 < 29 ⇒ 不触发保底，摇普通容器");
                    Tr(!pkOA.LegendaryHit && pkOA.CratesOpenedAfter == 29 && pkOA.CratesSinceAfter == 29, "PHC-11 ① 该 seed 普通槽无传奇 ⇒ opened 28→29 · since 28→29（未提前强制）");
                    var pkRec1 = BoosterOpenLedger.Snapshot(pkCidG);
                    Tr(SameCounter(pkRec1, new BoosterCrateCounter { key = pkCidG, cratesOpened = 29, cratesOpenedLeg = 0, lastLegCrateIndex = 0 }), "PHC-11 ① 计数 = { opened 29 · leg 0 · lastLeg 0 }");
                    Tr(SameCounter(DiskCounter(pkCidG), pkRec1), "PHC-11 ① 盘上计数同值");
                    C(BoosterOpenOwned.OwnedCount(pkCidG), pkStock1 - 1, "PHC-11 ① 容器存货 −1");
                    // ② since=29：本次是自上次传奇起第 30 包 ⇒ 强制用 Legendary 容器槽位
                    int pkStock2 = BoosterOpenOwned.OwnedCount(pkCidG);
                    string[] pkExpForced = BoosterTables.RollPackIds(pkLegG, 0, pkNoLegSeed);
                    bool pkB = BoosterOpenLedger.TryOpenRealContainer(pkCidG, pkNoLegSeed, out var pkCardsB, out var pkWhyB);
                    var pkOB = BoosterOpenLedger.LastOutcome;
                    Tr(pkB && pkCardsB != null && pkCardsB.Length == 5, "PHC-11 ② since=29 开包成功（" + (pkWhyB ?? "null") + "）");
                    Tr(pkOB.GuaranteeApplied && pkOB.RolledContainerId == pkLegG && pkOB.CratesSinceBefore == 29, "PHC-11 ★★ ② since=29 ⇒ 保底触发：本次摇表容器 = `" + pkLegG + "`（不是普通 `" + pkCidG + "`）");
                    bool pkbIds = pkCardsB != null && pkCardsB.Length == 5 && pkExpForced != null && pkExpForced.Length == 5;
                    if (pkbIds) for (int k = 0; k < 5; k++) if (pkCardsB[k] == null || pkCardsB[k].Id != pkExpForced[k]) pkbIds = false;
                    Tr(pkbIds, "PHC-11 ★★ ② 保底包 5 张逐位 == RollPackIds(\"" + pkLegG + "\",0," + pkNoLegSeed + ") = [" + string.Join(",", pkExpForced ?? new string[0]) + "]");
                    Tr(pkOB.LegendaryHit && HasLegendary(pkCardsB) && IsLegendary(pkCardsB[0]), "PHC-11 ★★★ ② 保底包必含传奇：第 1 张 `" + (pkCardsB != null && pkCardsB.Length > 0 && pkCardsB[0] != null ? pkCardsB[0].Id + "`（" + pkCardsB[0].Rarity + "）" : "?") + "`");
                    Tr(pkOB.CratesOpenedAfter == 30 && pkOB.CratesSinceAfter == 0, "PHC-11 ★★ ② 出传奇 ⇒ CratesOpened 29→30 · CratesSinceLastLegendary 29→0");
                    var pkRec2 = BoosterOpenLedger.Snapshot(pkCidG);
                    Tr(SameCounter(pkRec2, new BoosterCrateCounter { key = pkCidG, cratesOpened = 30, cratesOpenedLeg = 1, lastLegCrateIndex = 30 }), "PHC-11 ② 计数 = { opened 30 · leg 1 · lastLeg 30 }（重载后同值：下条前会 Reset）");
                    Tr(SameCounter(DiskCounter(pkCidG), pkRec2), "PHC-11 ② 盘上计数同值");
                    C(BoosterOpenOwned.OwnedCount(pkCidG), pkStock2 - 1, "PHC-11 ② 容器存货 −1");
                    // ②b 落盘重开：Reset 后从盘重读
                    BoosterOpenLedger.ResetForTest();
                    Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCidG), new BoosterCrateCounter { key = pkCidG, cratesOpened = 30, cratesOpenedLeg = 1, lastLegCrateIndex = 30 }), "PHC-11 ★★ ②b 模拟重开后计数仍 = { opened 30 · leg 1 · lastLeg 30 }（`CrateCounters` 落盘有效）");
                    // ③ 保底后下一包：照普通槽，since 0→1；界面上显示 1/30
                    bool pkC = BoosterOpenLedger.TryOpenRealContainer(pkCidG, pkNoLegSeed, out var pkCardsC, out var pkWhyC);
                    var pkOC = BoosterOpenLedger.LastOutcome;
                    Tr(pkC && !pkOC.GuaranteeApplied && pkOC.RolledContainerId == pkCidG && !pkOC.LegendaryHit && pkOC.CratesOpenedAfter == 31 && pkOC.CratesSinceAfter == 1, "PHC-11 ③ 保底后重置生效：下一包回到普通槽（since 0→1 · opened 31 · 未触发）");
                    Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCidG), new BoosterCrateCounter { key = pkCidG, cratesOpened = 31, cratesOpenedLeg = 1, lastLegCrateIndex = 30 }), "PHC-11 ③ 计数 = { opened 31 · leg 1 · lastLeg 30 }");
                    C(BoosterInfoPopup.RealGuaranteeCounter(BoosterOpenLedger.CratesSinceLastLegendary(pkCidG)), "1/30", "PHC-11 ③ 详情窗取数口 `RealGuaranteeCounter(CratesSinceLastLegendary)` 实显 `1/30`");
                    // ④ 自然出传奇（普通槽 seed=pkLegSeed）同样把差值清零
                    bool pkD = BoosterOpenLedger.TryOpenRealContainer(pkCidG, pkLegSeed, out var pkCardsD, out var pkWhyD);
                    var pkOD = BoosterOpenLedger.LastOutcome;
                    Tr(pkD && !pkOD.GuaranteeApplied && pkOD.RolledContainerId == pkCidG && pkOD.LegendaryHit && pkOD.CratesOpenedAfter == 32 && pkOD.CratesSinceAfter == 0, "PHC-11 ★ ④ 自然出传奇（seed=" + pkLegSeed + "）不靠保底也归零：opened 31→32 · since 1→0 · GuaranteeApplied=false");
                    Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCidG), new BoosterCrateCounter { key = pkCidG, cratesOpened = 32, cratesOpenedLeg = 2, lastLegCrateIndex = 32 }), "PHC-11 ④ 计数 = { opened 32 · leg 2 · lastLeg 32 }");
                    Tr(SameCounter(DiskCounter(pkCidG), BoosterOpenLedger.Snapshot(pkCidG)), "PHC-11 ④ 盘上计数同值");
                    Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCid), null), "PHC-11 本次只写 `" + pkCidG + "` 的计数（旧 UM 记录在夹具重写盘后不再出现，不串桶）");
                    C(BoosterOpenOwned.OwnedCount(pkCidG), pkStock1 - 4, "PHC-11 四次开包各扣 1：存货 " + pkStock1 + " → " + BoosterOpenOwned.OwnedCount(pkCidG));
                }

                // ======================================================== 十二、发卡落盘失败 → 逆序回滚（退卡 · 退包 · 计数不动）
                S("PHC-12 发卡写失败（cards 旧档写点被占）：CardProgress 内存退回 · cards 盘回读回到开包前 · 容器退回 · 计数不变 · RollbackIncomplete=0 · 不返回成功");
                string pkCidR = "Booster Pack Goff Expansion";
                const int pkSeedBase = 0, pkSeedFail = 777;
                var pkItemR = new ContainerItem(pkCidR, pkCidR);
                int pkStockR0 = BoosterOpenOwned.OwnedCount(pkCidR);
                Inventories.Containers.Add(pkItemR, 3);
                Tr(BoosterInventoryStore.SaveContainers(), "PHC-12 夹具：给 `" + pkCidR + "` 真入库 3 个并落盘");
                C(BoosterOpenOwned.OwnedCount(pkCidR), pkStockR0 + 3, "PHC-12 夹具后存货 = " + (pkStockR0 + 3));
                bool pkBaseOk = BoosterOpenLedger.TryOpenRealContainer(pkCidR, pkSeedBase, out var pkBaseCards, out var pkBaseWhy);
                Tr(pkBaseOk && pkBaseCards != null && pkBaseCards.Length == 5, "PHC-12 前提：先正常开一包建立计数与卡行（" + (pkBaseWhy ?? "null") + "）");
                var pkBaseRec = BoosterOpenLedger.Snapshot(pkCidR); var pkBaseRecDisk = DiskCounter(pkCidR);
                Tr(pkBaseRec != null && pkBaseRec.cratesOpened == 1 && SameCounter(pkBaseRecDisk, pkBaseRec), "PHC-12 前提：计数记录 { opened 1 · leg " + (pkBaseRec != null ? pkBaseRec.cratesOpenedLeg : -1) + " · lastLeg " + (pkBaseRec != null ? pkBaseRec.lastLegCrateIndex : -1) + " } 内存/盘一致");
                int pkStockBeforeFail = BoosterOpenOwned.OwnedCount(pkCidR);
                C(pkStockBeforeFail, pkStockR0 + 2, "PHC-12 前提：失败前容器存货 = " + (pkStockR0 + 2));
                string[] pkFailIds = BoosterTables.RollPackIds(pkCidR, 0, pkSeedFail);
                var pkFailPrior = new Dictionary<string, int>(); var pkFailRar = new Dictionary<string, string>();
                for (int k = 0; k < 5; k++) { var dd = CollectionData.Card(pkFailIds[k]); if (!pkFailPrior.ContainsKey(dd.Id)) { pkFailPrior[dd.Id] = CardProgress.Owned(dd.Id, dd.Rarity); pkFailRar[dd.Id] = dd.Rarity; } }
                string pkCardsPath = InventoryStore.StorePath(CardProgress.InventoryName);
                int pkGoldF = Wallet.Of(goldKey);
                int pkSuccF = BoosterOpenLedger.SuccessCount, pkFailF = BoosterOpenLedger.FailureCount, pkIncF = BoosterOpenLedger.RollbackIncompleteCount, pkGuarF = BoosterOpenLedger.GuaranteeTriggeredCount;
                bool pkPrevMirror = SaveCenter.LegacyMirrorOn;
                bool pkF; CardDef[] pkCardsF; string pkWhyF;
                try
                {
                    // 夹具：开双写 + 把 `cards.json` 旧档写点用目录顶住 ⇒ `SetRaw` 中央档先写成功、镜像旧档失败 ⇒ `InventoryStore.Save` 返回 false（真实的**部分写**失败档）
                    SaveCenter.LegacyMirrorOn = true;
                    if (File.Exists(pkCardsPath)) File.Delete(pkCardsPath);
                    Directory.CreateDirectory(pkCardsPath);
                    pkF = BoosterOpenOwned.TryTakeOwnedCards(pkCidR, pkSeedFail, out pkCardsF, out pkWhyF);
                }
                catch (Exception ex) { pkF = false; pkCardsF = null; pkWhyF = "夹具异常：" + ex.Message; Tr(false, "PHC-12 夹具：占用 cards 旧档写点失败：" + ex.Message); }
                finally { SaveCenter.LegacyMirrorOn = pkPrevMirror; }
                var pkOF = BoosterOpenLedger.LastOutcome;
                Tr(!pkF && pkCardsF == null && !string.IsNullOrEmpty(pkWhyF), "PHC-12 ★ 发卡写失败 ⇒ TryTakeOwnedCards 回 false、无卡可展示（" + (pkWhyF ?? "null") + "）");
                Tr(!pkOF.Success && pkOF.Failure == BoosterOpenFailure.CardGrantFailed, "PHC-12 ★ 账本 Failure = CardGrantFailed（实得 " + pkOF.Failure + "）");
                Tr(pkOF.RolledBack && !pkOF.RollbackIncomplete, "PHC-12 ★★ 已逆序回滚并回读确认：RolledBack=true · RollbackIncomplete=false");
                int pkMemBack = 0, pkDiskBack = 0;
                foreach (var kv in pkFailPrior)
                {
                    CardProgress.Owned(kv.Key, pkFailRar[kv.Key]);   // 触发（若被清）从盘重读
                    if (CardProgress.Owned(kv.Key, pkFailRar[kv.Key]) == kv.Value) pkMemBack++;
                    if (DiskCard(kv.Key) == kv.Value) pkDiskBack++;
                }
                C(pkMemBack, pkFailPrior.Count, "PHC-12 ★★ 退回内存：这 " + pkFailPrior.Count + " 张卡的 `CardProgress.Owned` 逐张 == 开包前（含半写入的那张）");
                C(pkDiskBack, pkFailPrior.Count, "PHC-12 ★★ 退回盘：`cards`（中央档回读）每张 == 开包前（半写入被重存拉回）");
                var pkCpF = SaveCenter.Get<CardProgressSave>(SaveKeys.OursCardProgress);
                int pkProgBack = 0, pkProgStale = 0; bool pkFirstProgBack = false;
                foreach (var kv in pkFailPrior)
                {
                    if (pkCpF == null || pkCpF.owned == null) break;
                    for (int j = 0; j < pkCpF.owned.Count; j++)
                    {
                        if (pkCpF.owned[j] == null || pkCpF.owned[j].id != kv.Key) continue;
                        if (pkCpF.owned[j].v == kv.Value) { pkProgBack++; if (kv.Key == pkFailIds[0]) pkFirstProgBack = true; }
                        else pkProgStale++;
                        break;
                    }
                }
                // `_owned` 是稀疏缓存：只有被 `AddOwned` 写过的卡才有条目（未被本次失败碰过的卡没有条目 = 正常，其真值在 `cards` 背包，上一组已逐张回读）。
                C(pkProgStale, 0, "PHC-12 …`_ours_CardProgress` 盘上没有任何一张留下开包后的值（陈旧条目 = 0；实际有条目的 " + pkProgBack + " 张全等于开包前）");
                Tr(pkFirstProgBack, "PHC-12 ★★ 半写入的第一张 `" + pkFailIds[0] + "` 在 `_ours_CardProgress` 盘上的 owned 已回滚为开包前值（真回滚，不是只退内存）");
                C(BoosterOpenOwned.OwnedCount(pkCidR), pkStockBeforeFail, "PHC-12 ★★ 容器退回内存 = " + pkStockBeforeFail + "（开包前）");
                C(DiskContainer(pkCidR), pkStockBeforeFail, "PHC-12 ★★ 盘上 `containers` = " + pkStockBeforeFail + "（退包落盘回读）");
                Tr(SameCounter(BoosterOpenLedger.Snapshot(pkCidR), pkBaseRec), "PHC-12 ★★ 保底计数内存不变 = 开包前那份（opened " + pkBaseRec.cratesOpened + "）");
                Tr(SameCounter(DiskCounter(pkCidR), pkBaseRecDisk), "PHC-12 ★★ 盘上 `CrateCounters` 不变");
                C(BoosterOpenLedger.SuccessCount, pkSuccF, "PHC-12 SuccessCount 不增");
                C(BoosterOpenLedger.FailureCount, pkFailF + 1, "PHC-12 FailureCount +1");
                C(BoosterOpenLedger.RollbackIncompleteCount, pkIncF, "PHC-12 RollbackIncompleteCount 不增");
                C(BoosterOpenLedger.GuaranteeTriggeredCount, pkGuarF, "PHC-12 GuaranteeTriggeredCount 不增");
                C(Wallet.Of(goldKey), pkGoldF, "PHC-12 钱包不变（开包不涉及钱包）");
                try
                {
                    if (Directory.Exists(pkCardsPath)) Directory.Delete(pkCardsPath, true);
                    string pkRawCards = SaveCenter.GetRaw(SaveKeys.OursInventoryPrefix + CardProgress.InventoryName);
                    if (!string.IsNullOrEmpty(pkRawCards)) File.WriteAllText(pkCardsPath, pkRawCards);
                }
                catch (Exception) { }
            }

            // ======================================================== 十三/十四、会话447：钱包权威键统一（正负例 + 旧档合并迁移）
            {
                string rootBeforeWallet447 = SaveCenter.OverrideRoot;
                S("PHC-13 钱包键统一（会话447）：七种币各一朵权威桶同顶栏/商店/奖励/卖卡；同币异名（小图/大图/孤儿 gold）归同一账；各币彼此隔离；重载保持");
                MainMenuRuntime.ClearCounterForTest();
                CurrencyCatalogSeed.EnsureSeeded();
                C(Wallet.CanonicalKey("gold"), Wallet.KeyGold, "PHC-13 `gold`（CardSell 旧孤儿键）→ 金币权威键 `" + Wallet.KeyGold + "`");
                C(Wallet.CanonicalKey("40k_general_icon_currency_gold"), Wallet.KeyGold, "PHC-13 金币大图名 → 金币权威键");
                C(Wallet.CanonicalKey("40k_general_icon_currency_crystal"), Wallet.KeyCrystals, "PHC-13 水晶大图键（旧顶栏/AddCurrency）→ 水晶权威键 `" + Wallet.KeyCrystals + "`（小图）");
                C(Wallet.CanonicalKey("40k_general_icon_currency_blackstone"), Wallet.KeyBlackStones, "PHC-13 黑石旧商店大图键（小写 k）→ 黑石权威键 `" + Wallet.KeyBlackStones + "`");
                C(Wallet.CanonicalKey("40K_general_icon_currency_blackstone"), Wallet.KeyBlackStones, "PHC-13 黑石大图真实资源名（大写 K）→ 黑石权威键");
                C(Wallet.CanonicalKey("40k_topmarquee_currency_ticket"), Wallet.KeyGachaTickets, "PHC-13 票券小图 → 票券权威键 `" + Wallet.KeyGachaTickets + "`（大图）");
                C(Wallet.CanonicalKey("40K_genearl_icon_Campaign_points"), Wallet.KeyCampaignPoints, "PHC-13 活动点小图 → 活动点权威键 `" + Wallet.KeyCampaignPoints + "`");
                C(Wallet.CanonicalKey("40k_topmarquee_currency_energy"), Wallet.KeyEnergy, "PHC-13 能量图名 → 能量权威键 `" + Wallet.KeyEnergy + "`");
                C(Wallet.CanonicalKey("raidMedals"), Wallet.KeyRaidMedals, "PHC-13 `raidMedals` → 突袭奖章权威键 `" + Wallet.KeyRaidMedals + "`");
                C(Wallet.CanonicalKey("40k_main_bt_rewards"), "40k_main_bt_rewards", "PHC-13 ★ 非货币奖励计数 `40k_main_bt_rewards` 不并进任何货币（原样返回）");
                C(Wallet.CanonicalKey("40K_missions_icon_Daily_skulls"), "40K_missions_icon_Daily_skulls", "PHC-13 ★ 非货币 `Daily_skulls` 原样返回");
                var pkSpecs = MainMenuRuntime.CounterSpecs;
                int pkMapOk = 0, pkKeyCount = 0;
                for (int i = 0; i < pkSpecs.Length; i++)
                {
                    var sp = pkSpecs[i]; pkKeyCount++;
                    string sw = ShopPriceRules.WalletKeyOf((GameCurrency)sp.Currency);
                    string cw = CurrencyCatalogSeed.WalletKeyOf((GameCurrency)sp.Currency);
                    if (!string.IsNullOrEmpty(sp.WalletKey) && sp.WalletKey == sw && sw == cw && sp.WalletKey == Wallet.CanonicalKey(sp.WalletKey)) pkMapOk++;
                }
                if (MainMenuRuntime.EnergySpec.WalletKey == ShopPriceRules.WalletKeyOf(GameCurrency.energy) && MainMenuRuntime.EnergySpec.WalletKey == CurrencyCatalogSeed.WalletKeyOf(GameCurrency.energy)) pkMapOk++;
                pkKeyCount++;
                C(pkMapOk, pkKeyCount, "PHC-13 ★★ 顶栏 `CounterSpecs`×6 + `EnergySpec` 的 WalletKey 逐项 == `ShopPriceRules.WalletKeyOf` == `CurrencyCatalogSeed.WalletKeyOf` == `Wallet.CanonicalKey`（" + pkKeyCount + "/" + pkKeyCount + "）");

                string pkOkDir = Path.Combine(TestDir, "wallet447_ok");
                try { if (Directory.Exists(pkOkDir)) Directory.Delete(pkOkDir, true); } catch (Exception) { }
                Directory.CreateDirectory(pkOkDir);
                SaveCenter.OverrideRoot = pkOkDir;
                Wallet.ResetForTest();
                GameCurrency[] pkAll = { GameCurrency.gold, GameCurrency.crystals, GameCurrency.blackStones, GameCurrency.gachaTickets, GameCurrency.campaignPoints, GameCurrency.energy, GameCurrency.raidMedals };
                // 🆕 2026-12-29（会话473 · 顶栏多余图标）：按币种开账 —— 旧期望「七种都 2000」是顶栏多出紫票（gachaTickets）与无图标空药丸（raidMedals）的根因。
                //   原版：金/水晶/黑石是固定资源 2000 · 活动点按我们固定资源 2000 · 能量 = `EnergyContext` 缺省 100 · 票券/突袭奖章未发放 = 0。
                //   本块同时锁定：**缺省 0 的两格一旦 Grant 仍从 0 起加、余额/顶栏/GetOwnedCount/落盘/重载全链路一致**（不是上层隐藏）。
                int[] pkFreshWant = { 2000, 2000, 2000, 0, 2000, 100, 0 };   // 对齐 pkAll：gold · crystals · blackStones · gachaTickets · campaignPoints · energy · raidMedals
                int pkFreshOk = 0;
                for (int fi = 0; fi < pkAll.Length; fi++)
                    if (Wallet.Of(ShopPriceRules.WalletKeyOf(pkAll[fi])) == pkFreshWant[fi] && Wallet.Of(Wallet.CanonicalKey(ShopPriceRules.WalletKeyOf(pkAll[fi]))) == pkFreshWant[fi]) pkFreshOk++;
                C(pkFreshOk, 7, "PHC-13 隔离新档（会话473 订正）：按币种开账 —— gold/crystals/blackStones/campaignPoints=2000 · energy=100 · gachaTickets=0 · raidMedals=0");

                // 负例：扣水晶（真钱以外的软币）只动水晶桶
                Wallet.Grant(Wallet.KeyCrystals, -500);
                C(Wallet.Of(Wallet.KeyCrystals), 1500, "PHC-13 扣 crystals 500：2000 → 1500");
                C(Wallet.Of("40k_general_icon_currency_crystal"), 1500, "PHC-13 ★ 旧大图键读到同一桶 1500（以前是另一朵 2000）");
                C(Wallet.Of(Wallet.KeyGold), 2000, "PHC-13 负例：扣水晶不动金币（仍 2000）");
                C(Wallet.Of(Wallet.KeyBlackStones), 2000, "PHC-13 负例：扣水晶不动黑石（仍 2000）");
                C(Wallet.Of(Wallet.KeyGachaTickets), 0, "PHC-13 负例：扣水晶不动票券（会话473：未记账缺省 0，仍 0）");
                C(Wallet.Of(Wallet.KeyCampaignPoints), 2000, "PHC-13 负例：扣水晶不动活动点");
                Wallet.Grant("40k_topmarquee_currency_crystal", -150);          // 连登/报名页用的别名
                C(Wallet.Of(Wallet.KeyCrystals), 1350, "PHC-13 ★ 别名（小图=权威）再扣 150：1500 → 1350");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurCrystals), 1350, "PHC-13 ★★ 顶栏读数 `OwnedOf(CurCrystals)` = 1350（同一桶）");
                C(CurrencyExtensions.GetOwnedCount(GameCurrency.crystals), 1350, "PHC-13 ★ 原版读口 `CurrencyExtensions.GetOwnedCount(crystals)` = 1350");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.crystals, 1350)), true, "PHC-13 商店 `CanAfford(crystals 1350)` = true（余额正好）");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.crystals, 1351)), false, "PHC-13 商店 `CanAfford(crystals 1351)` = false（差 1 买不起）");

                // 入账走旧孤儿键/别名 → 顶栏可见
                Wallet.Grant("gold", 50);                                        // CardSell 旧写法
                C(Wallet.Of(Wallet.KeyGold), 2050, "PHC-13 ★★ 经旧孤儿键 `gold` 入账 +50 ⇒ 金币权威桶 2000 → 2050");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurGold), 2050, "PHC-13 ★★ 顶栏读数 `OwnedOf(CurGold)` = 2050（卖副本到账顶栏可见）");
                C(Wallet.Of("40k_general_icon_currency_gold"), 2050, "PHC-13 金币大图别名 = 2050");
                C(Wallet.Of(Wallet.KeyCrystals), 1350, "PHC-13 负例：入账金币不动水晶（仍 1350）");

                Wallet.Grant(Wallet.KeyBlackStones, 25);
                C(Wallet.Of(Wallet.KeyBlackStones), 2025, "PHC-13 黑石 +25 ⇒ 2025");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurBlackStones), 2025, "PHC-13 ★★ 顶栏黑石读数 = 2025（以前顶栏恒 0：键为空）");
                C(CurrencyExtensions.GetOwnedCount(GameCurrency.blackStones), 2025, "PHC-13 ★ `GetOwnedCount(blackStones)` = 2025（C3 名册 + 同一桶）");
                C(Wallet.Of(Wallet.KeyGold), 2050, "PHC-13 负例：入账黑石不动金币");

                Wallet.Grant("40k_topmarquee_currency_ticket", 10);            // 奖励小图别名
                C(Wallet.Of(Wallet.KeyGachaTickets), 10, "PHC-13 ★ 会话473：票券未记账缺省 0；经小图别名 +10 ⇒ 权威桶 0 → 10（旧错：2000 → 2010）");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurGachaTickets), 10, "PHC-13 ★★ 顶栏票券读数 = 10 > 0 ⇒ 有余额照显");
                C(CurrencyExtensions.GetOwnedCount(GameCurrency.gachaTickets), 10, "PHC-13 ★ `GetOwnedCount(gachaTickets)` = 10（同一账）");

                Wallet.Grant("40K_genearl_icon_Campaign_points", 7);           // 小图别名
                C(Wallet.Of(Wallet.KeyCampaignPoints), 2007, "PHC-13 活动点经小图别名 +7 ⇒ 权威桶（大图）2007");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurCampaignPoints), 2007, "PHC-13 ★ 顶栏活动点读数 = 2007（以前小图入账顶栏不变）");

                Wallet.Grant("40k_topmarquee_currency_energy", -40);          // 会话473：能量缺省 = 100（原版 EnergyContext）⇒ 花 40 剩 60（旧错：从 2000 扣 200 剩 1800）
                C(Wallet.Of(Wallet.KeyEnergy), 60, "PHC-13 能量经图名别名 −40 ⇒ 权威桶（sim 键）100 → 60");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurEnergy), 60, "PHC-13 ★ 顶栏能量读数（EnergySpec）：Wallet 显式记过账 ⇒ 读同一桶 60");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.energy, 60)), true, "PHC-13 商店能量报价按同一桶：60 买得起 60");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.energy, 61)), false, "PHC-13 商店能量报价 61 买不起");

                Wallet.Grant("raidMedals", 5);
                C(Wallet.Of(Wallet.KeyRaidMedals), 5, "PHC-13 ★ 会话473：突袭奖章未记账缺省 0；+5 ⇒ 5（旧错：2000 → 2005）");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurRaidMedals), 5, "PHC-13 ★ 顶栏突袭奖章读数 = 5 > 0 ⇒ 有余额照显（旧错 2005）");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.raidMedals, 5)), true, "PHC-13 商店突袭奖章报价同一桶：5 买得起 5");
                C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.raidMedals, 6)), false, "PHC-13 商店突袭奖章报价 6 买不起（余额 5）");

                Wallet.Grant("40k_main_bt_rewards", 3);
                C(Wallet.Of("40k_main_bt_rewards"), 2003, "PHC-13 非货币奖励计数 `40k_main_bt_rewards` 仍独立记账 = 2003");
                C(Wallet.Of(Wallet.KeyGold), 2050, "PHC-13 ★ 非货币入账不动金币（仍 2050）");

                // 落盘：权威键写盘、无孤儿/旧别名键残留；重载后逐项保持
                var pkWDisk = SaveCenter.Get<WalletSave>(Wallet.SaveKey);
                Func<string, int> pkDiskW = k => { if (pkWDisk == null || pkWDisk.gold == null) return int.MinValue; for (int i = 0; i < pkWDisk.gold.Length; i++) if (pkWDisk.gold[i] != null && pkWDisk.gold[i].key == k) return pkWDisk.gold[i].amount; return int.MinValue; };
                C(pkDiskW(Wallet.KeyGold), 2050, "PHC-13 ★ 盘上 `_ours_Wallet` 金币权威键 = 2050");
                C(pkDiskW(Wallet.KeyCrystals), 1350, "PHC-13 盘上水晶权威键 = 1350");
                C(pkDiskW(Wallet.KeyBlackStones), 2025, "PHC-13 盘上黑石权威键 = 2025");
                C(pkDiskW(Wallet.KeyGachaTickets), 10, "PHC-13 盘上票券权威键 = 10（会话473：缺省 0 + 领 10；旧错 2010）");
                C(pkDiskW(Wallet.KeyCampaignPoints), 2007, "PHC-13 盘上活动点权威键 = 2007");
                C(pkDiskW(Wallet.KeyEnergy), 60, "PHC-13 盘上能量权威键 = 60（会话473：缺省 100 − 40；旧错 1800）");
                C(pkDiskW(Wallet.KeyRaidMedals), 5, "PHC-13 盘上突袭奖章权威键 = 5（会话473：缺省 0 + 5；旧错 2005）");
                C(pkDiskW("40k_main_bt_rewards"), 2003, "PHC-13 盘上非货币键独立 = 2003");
                Tr(pkDiskW("gold") == int.MinValue && pkDiskW("40k_general_icon_currency_crystal") == int.MinValue && pkDiskW("40k_general_icon_currency_blackstone") == int.MinValue && pkDiskW("40k_topmarquee_currency_ticket") == int.MinValue,
                   "PHC-13 ★ 新写入不再产生孤儿/旧别名键（`gold` / 旧大图水晶 / 旧大图黑石 / 票券小图 在盘上都不存在）");
                Wallet.ResetForTest();
                C(Wallet.Of(Wallet.KeyGold), 2050, "PHC-13 ★★ 重载后金币仍 2050");
                C(Wallet.Of(Wallet.KeyCrystals), 1350, "PHC-13 重载后水晶仍 1350");
                C(Wallet.Of(Wallet.KeyBlackStones), 2025, "PHC-13 重载后黑石仍 2025");
                C(Wallet.Of(Wallet.KeyGachaTickets), 10, "PHC-13 重载后票券仍 10（显式余额，不再叠旧 2000 底）");
                C(Wallet.Of(Wallet.KeyCampaignPoints), 2007, "PHC-13 重载后活动点仍 2007");
                C(Wallet.Of(Wallet.KeyEnergy), 60, "PHC-13 重载后能量仍 60");
                C(Wallet.Of(Wallet.KeyRaidMedals), 5, "PHC-13 重载后突袭奖章仍 5");
                C(Wallet.Of("40k_main_bt_rewards"), 2003, "PHC-13 重载后非货币键仍 2003");

                // ---- PHC-14 旧档合并迁移（保守：净额相加、不丢钱、不凭空多出底金；下一次写盘压成权威键） ----
                S("PHC-14 旧档迁移合并（会话447）：同一币多朵旧别名桶 ⇒ `StartAmount + Σ(旧桶−StartAmount)` 净额相加；非货币键原样；下一次落盘压成权威键、重载幂等");
                string pkLegDir = Path.Combine(TestDir, "wallet447_legacy");
                try { if (Directory.Exists(pkLegDir)) Directory.Delete(pkLegDir, true); } catch (Exception) { }
                WriteLegacyWallet(pkLegDir,
                    WE("40k_topmarquee_currency_gold", 2100),          // 顶栏可见 +100
                    WE("gold", 2050),                                  // CardSell 孤儿 +50（顶栏从没显示过）
                    WE("40k_general_icon_currency_crystal", 1950),     // 旧大图桶 −50
                    WE("40k_topmarquee_currency_crystal", 1700),       // 小图桶（报名扣费）−300
                    WE("40k_general_icon_currency_blackstone", 2200),  // 旧商店大图（小写 k）+200
                    WE("40k_topmarquee_currency_blackstone", 1990),    // 小图/顶栏桶 −10
                    WE("40k_topmarquee_currency_ticket", 2005),        // 只有别名桶（小图）+5 ⇒ 归到权威大图键
                    WE("40K_genearl_icon_Campaign_points_big", 2400),  // 只有权威桶 +400
                    WE("40k_Achievements_icon_seal_points", 2020));    // 非货币：原样独立
                Wallet.ResetForTest();
                C(Wallet.Of(Wallet.KeyGold), 2150, "PHC-14 ★★ 金币合并：顶栏桶 2100(+100) + 孤儿 `gold` 2050(+50) ⇒ 2150（+150 净额；不是 2100 丢钱、也不是 4150 重复底金）");
                C(Wallet.Of("gold"), 2150, "PHC-14 合并后 `Of(\"gold\")` 读权威桶 = 2150");
                C(Wallet.Of("40k_general_icon_currency_gold"), 2150, "PHC-14 合并后金币大图别名 = 2150");
                C(Wallet.Of(Wallet.KeyCrystals), 1650, "PHC-14 ★★ 水晶合并：大图桶 1950(−50) + 小图桶 1700(−300) ⇒ 1650（+2000−50−300）");
                C(Wallet.Of("40k_general_icon_currency_crystal"), 1650, "PHC-14 合并后旧大图水晶键读同一桶 = 1650");
                C(Wallet.Of(Wallet.KeyBlackStones), 2190, "PHC-14 ★★ 黑石合并：大图桶 2200(+200) + 小图桶 1990(−10) ⇒ 2190");
                C(Wallet.Of(Wallet.KeyGachaTickets), 2005, "PHC-14 ★ 票券：只有小图别名桶 2005(+5) ⇒ 权威大图键读到 2005（原值不丢、不多加 2000）");
                C(Wallet.Of("40k_topmarquee_currency_ticket"), 2005, "PHC-14 合并后票券小图别名 = 2005");
                C(Wallet.Of(Wallet.KeyCampaignPoints), 2400, "PHC-14 活动点只有权威桶 2400 ⇒ 原样");
                C(Wallet.Of("40K_genearl_icon_Campaign_points"), 2400, "PHC-14 小图别名读活动点桶 = 2400");
                C(Wallet.Of("40k_Achievements_icon_seal_points"), 2020, "PHC-14 非货币 `40k_Achievements_icon_seal_points` 原样独立 = 2020");
                C(Wallet.Of(Wallet.KeyRaidMedals), 0, "PHC-14 旧档里没有出现过的币（突袭奖章，会话473 订正）⇒ 按新档缺省 0（原版未持有不显；旧错 2000）");
                C(Wallet.LegacyMigratedEntryCount, 4, "PHC-14 旧别名条目计数 = 4（gold 孤儿 / 大图水晶 / 大图黑石 / 小图票券；小图水晶与小图黑石本就是权威键、不算旧别名）");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurGold), 2150, "PHC-14 ★ 迁移后顶栏金币读数 = 2150");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurCrystals), 1650, "PHC-14 ★ 迁移后顶栏水晶读数 = 1650");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurBlackStones), 2190, "PHC-14 ★ 迁移后顶栏黑石读数 = 2190");
                C(MainMenuRuntime.OwnedOf(MainMenuRuntime.CurGachaTickets), 2005, "PHC-14 ★ 迁移后顶栏票券读数 = 2005");
                C(CurrencyExtensions.GetOwnedCount(GameCurrency.crystals), 1650, "PHC-14 迁移后 `GetOwnedCount(crystals)` = 1650");
                // 下一次交易（扣 150 金币）触发落盘：盘上压成权威键，旧别名消失
                Wallet.Grant(Wallet.KeyGold, -150);
                C(Wallet.Of(Wallet.KeyGold), 2000, "PHC-14 迁移后扣 150 金币：2150 → 2000");
                C(Wallet.Of(Wallet.KeyCrystals), 1650, "PHC-14 扣金币不动水晶（1650）");
                var pkLegDisk = SaveCenter.Get<WalletSave>(Wallet.SaveKey);
                Func<string, int> pkLegW = k => { if (pkLegDisk == null || pkLegDisk.gold == null) return int.MinValue; for (int i = 0; i < pkLegDisk.gold.Length; i++) if (pkLegDisk.gold[i] != null && pkLegDisk.gold[i].key == k) return pkLegDisk.gold[i].amount; return int.MinValue; };
                C(pkLegW(Wallet.KeyGold), 2000, "PHC-14 ★ 写盘后盘上金币权威键 = 2000");
                C(pkLegW(Wallet.KeyCrystals), 1650, "PHC-14 写盘后盘上水晶权威键 = 1650");
                C(pkLegW(Wallet.KeyBlackStones), 2190, "PHC-14 写盘后盘上黑石权威键 = 2190");
                C(pkLegW(Wallet.KeyGachaTickets), 2005, "PHC-14 写盘后盘上票券权威键 = 2005");
                C(pkLegW("40k_Achievements_icon_seal_points"), 2020, "PHC-14 写盘后非货币键仍在 = 2020");
                Tr(pkLegW("gold") == int.MinValue && pkLegW("40k_general_icon_currency_crystal") == int.MinValue && pkLegW("40k_general_icon_currency_blackstone") == int.MinValue && pkLegW("40k_topmarquee_currency_ticket") == int.MinValue,
                   "PHC-14 ★★ 4 朵旧别名条目已在写盘时并入权威键并移除（`gold` / 大图水晶 / 大图黑石 / 小图票券 在盘上全部消失）");
                Tr(pkLegW("40k_topmarquee_currency_crystal") == 1650 && pkLegW("40k_topmarquee_currency_blackstone") == 2190 && pkLegW("40k_topmarquee_currency_gold") == 2000,
                   "PHC-14 ★ 权威键仍在盘上且为合并后值：小图水晶 1650 · 小图黑石 2190 · 金币 2000（小图水晶/黑石本就是权威键，⛔ 不是要消失的旧别名）");
                Wallet.ResetForTest();
                C(Wallet.LegacyMigratedEntryCount, 0, "PHC-14 ★★ 重载已压缩的新档：不再有旧别名需要迁移（幂等）");
                C(Wallet.Of(Wallet.KeyGold), 2000, "PHC-14 ★★ 重载后金币 = 2000（迁移结果已持久化）");
                C(Wallet.Of(Wallet.KeyCrystals), 1650, "PHC-14 ★★ 重载后水晶 = 1650");
                C(Wallet.Of(Wallet.KeyBlackStones), 2190, "PHC-14 ★★ 重载后黑石 = 2190");
                C(Wallet.Of(Wallet.KeyGachaTickets), 2005, "PHC-14 ★★ 重载后票券 = 2005");
                C(Wallet.Of(Wallet.KeyCampaignPoints), 2400, "PHC-14 ★★ 重载后活动点 = 2400");
                C(Wallet.Of("40k_Achievements_icon_seal_points"), 2020, "PHC-14 ★★ 重载后非货币键 = 2020");
                SaveCenter.OverrideRoot = rootBeforeWallet447;
                Wallet.ResetForTest();
            }

            S("小结：✓ " + _sink.Pass + " · ✗ " + _sink.Fail + "（PHC：Phase C 真实交易 + 会话447 钱包键统一/旧档合并 · 真实开包真发卡/重复副本/落盘重载/卖副本到顶栏 · 30 包保底触发重置 · 发卡失败逆序回滚）");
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
            BoosterOpenLedger.ResetForTest();
            CardProgress.ResetForTest();
            CardProgress.OverridePath = prevCardPath; CardProgress.SetPersistForTest(prevCardPersist); CardProgress.ReloadFromDiskForTest();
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
