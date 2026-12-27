// ShopOfflineModStore_Assert.cs — 会话451 · SHELL-SHOP-001/002/003；会话451续；🆕 会话452 用户最高优先裁定：**生产商店 = 原版离线自设店外观 + 复刻内嵌离线开包模拟器（开包价 0=免费体验，不是经济系统；本地离线模拟，不联网）** 硬断言。
//
// 宿主 = `Editor/ShopScene.cs` 的 `RunCore()`（排在 ShopGoldCatalog_Assert 之后、同一 sink；Pass/Fail 计入合计）。
// 被测 = `Shell/ShopStorefrontManifest.cs`（生产清单只 1 条 store.packs；Gold/Items/VIP/Daily 全退出生产，只在夹具）
//        `Shell/ShopOfflineModShelf.cs`（13 件：官方词条名/类型 + 原版透明立绘 + 价来自内嵌 `Resources/shop_economy.json`）
//        `Shell/ShopEconomyConfig.cs` + `Resources/shop_economy.json`（🆕 会话452：可手改内嵌开包模拟器配置；🔶 自己设计非官方价/不是经济系统；正本 13 包统一 **0 gold=免费体验开包**；负数/缺行/坏配置仍 `--` 灰禁）
//        `Shell/BoosterTables.cs` + `Resources/offline_mod_booster_tables.json`（🔶 自设计 overlay：26 容器/88 掉落表，命名空间 offline_mod::）
//        `Shell/OfflineShopLedger.cs`（官方 VerifiedProduction 仍 0；模拟器价 13 条含合法0；0→needsDebit=false 不碰钱包→入库→落盘回读；注入正价时仍真扣款/不足硬禁）
//        `Shell/ShopTabPage.cs`（免费模拟器真 UI：0价+金币条亮色可点/不扣钱包/买即自动开真五槽/可无限重复开/遗留手动打开(n)/底部横向滚动条/右半可达）
//        `Shell/ShopLegacyBoosterMigration.cs`（🆕 旧官方普通容器库存→等价 overlay 容器幂等迁移；未映射旧容器保留）
//
// ============================ 期望从哪来（⛔ 不从被测实现回读文档值；价格=本套件独立字面量）============================
//  · 原版实拍 `_tmp_view/s450_orig_capture/01_orig_after_nav_shop.png` + 原版回包 `live-20261227-094237/0003_ExecuteCloudScript.resp.json`：
//    只有「增强包」一颗页签；13 个 OfflineOfferBooster_* 顺序 UM,Goff,SaimHann,Sautekh,BlackLegion,Leviathan,TauEmpire,Sororitas,Genestealers,AstraMilitarum,DarkAngels,EmperorsChildren,SpaceWolves；
//    Title=Armies/<Army>、SubTitle=MenuShop/ShopItemType/BoosterPack、仅 key2 ForegroundImage（无底图）；官方词条 zh 增强包/增强群体。该外观来自原版离线 mod 自设数据（非官方选品）。
//  · 会话451续：能装入游戏内部的就内嵌；购买/发卡/开包/落盘全部**本地离线模拟，不联网**；只有社交跨账号联机才用云。
//  · 🆕 会话452 用户最高优先裁定：「商店开包价格改为0吧，他就是个开包模拟器，用来体验开包的。」⇒ 内嵌 `Resources/shop_economy.json`（🔶 自设计非官方价、不是经济系统）正本 13 包全部 **0 gold=合法免费体验价**（ExpectedPrice=0）。
//    price==0 显示 `0`+金币条小图/亮色可点，不扣钱包（新档仍2000），可无限重复买→自动开→库存回0。负数/缺行/坏配置/非gold 才 `--` 灰硬禁。正价扣款/不足能力仍保留给测试内存注入正价与 PHC 合成价。
//  · 🔶 overlay 掉落/保底来自离线 mod `shop_offers.json`（非官方概率）；旧官方 11 容器夹具仍 `--`/不降价，不被自设计价污染。
//  · 隔离：写盘只在 `d:/4/_tmp_view/shop_selftest_offlinemod`（经济/开包）与 `..._mig`（迁移）；⛔ 不碰玩家真档。
//
// ============================ 鉴别力（改坏哪会红）============================
//  · 生产又挂回 Gold/Items/VIP/Daily、页签写死 4、配置缺失/坏/负价/缺行仍可买、正本价不是0、或写成真钱/正价 ⇒ OFFM-01/02/05 红。
//  · 名字带类型/顺序错/立绘错/又画底图/官方旧容器被污染/overlay 混入官方计数或摇不出 ⇒ OFFM-02 红。
//  · 真实 UI 不是 Packs Tab/8格/价0+金币条+可点/滚动条不显/右半5件滚不到/整卡弹窗错 ⇒ OFFM-03 红。
//  · 免费买包却扣了金币/不入真实库存/不落盘/重载丢/不能连续重复开/开出的5张不是overlay真表/买后不自动开/手动打开(n)坏 ⇒ OFFM-04 红；注入正价不能真扣/不足仍买得成 ⇒ OFFM-05 红。
//  · 改内嵌配置注入正价不生效/不扣款、负价/缺行/非金币配置没变 `--` 硬禁、把显式0误判无价 ⇒ OFFM-05 红。
//  · 旧官方正常容器库存不迁移/重复迁移重复入/未映射旧传奇扩展包被删 ⇒ OFFM-06 红。
//  · 🆕 2026-12-27 用户中途裁定（最高优先 · 覆盖会话454 N-05 的可见入口口径）：原版商店没有「旧版已购卡包」区块 ⇒ 会话453 的 🔶 自设计折叠条/面板已从生产撤除。
//    OFFM-07 新口径：`ProductionMountEnabled=false`（Attach 恒 null）+ `ShopTabPage.cs` 活代码无 Attach 调用；旧库存 >0 时生产 Setup 后整扇商店树无 `Legacy Booster*` 节点/自设计文案/旧命中件；
//    旧库存数据原样保留（内存与重载均仍 ×1×1：不删/不清零/不改写/不迁移、不扣钱）；正常商店仍只原版 13 件货架 0 价开包。开包链/数据层（BoosterOpenLedger 等）未改。
using System;
using System.IO;
using CardPresentation;
using UnityEngine;

/// <summary>会话451/451续 · 新口径生产商店 + 内嵌本地离线经济断言（OFFM-00..08；OFFM-07 自 2026-12-27 起 = 旧版已购卡包自设计可见入口已撤除 / 旧库存原样保留；🆕 会话455 OFFM-08 = 官方在售 13 件 0 价包开窗阵营/卡背/卡包实物映射）。</summary>
public static class ShopOfflineModStore_Assert
{
    static readonly CheckSink _sink = new CheckSink("[OFFM] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void S(string t) { MenuCheck.Section(_sink, t); }

    const string TestDir = "d:/4/_tmp_view/shop_selftest_offlinemod";
    const string TestDirMig = "d:/4/_tmp_view/shop_selftest_offlinemod_mig";
    const string TestDirLegacy = "d:/4/_tmp_view/shop_selftest_offlinemod_legacy";   // 会话454 · N-05：旧版已购卡包入口 PointerLayer 命中/开包回归（隔离目录）
    const int ExpectedPrice = 0;     // 🔶 会话452 用户裁定：开包模拟器 13 包全 0 金币=免费体验（与 shop_economy.json 正本独立字面量）
    const int StartGold = 2000;

    // 独立字面量（⛔ 不从被测 Rows 回读）：原版 OfflineStorePacks.items 顺序 + 原版 drawData Title 键 + ForegroundImage 导入名。
    static readonly string[] ArmyKeys =
    {
        "Ultramarines", "Goff", "SaimHann", "Sautekh", "BlackLegion", "Leviathan", "TauEmpire",
        "Sororitas", "Genestealers", "AstraMilitarum", "DarkAngels", "EmperorsChildren", "SpaceWolves"
    };
    static readonly string[] ArtNames =
    {
        "40K_shop_offer_booster_UM", "40K_shop_offer_booster_Ork", "40K_shop_offer_booster_SaimHann", "40K_shop_offer_booster_Sautekh",
        "40K_shop_offer_booster_BL", "40K_shop_offer_booster_leviathan", "40K_shop_offer_booster_Tau", "40K_shop_offer_booster_Sororitas",
        "40K_shop_offer_booster_Genestealers", "40K_shop_offer_booster_AM", "40K_shop_offer_booster_Dark_Angels",
        "40K_shop_offer_booster_Emperors_Children", "40K_shop_offer_booster_Space_Wolves"
    };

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

    static Transform Cell(ShopTabPage page, int idx)
    {
        if (page == null) return null;
        var content = page.transform.Find("Packs Scroll View/Viewport/Content");
        return content != null ? content.Find("BoosterOfferContainer_" + idx) : null;
    }

    static void ReopenShop(ShopWindow host)
    {
        if (host == null) return;
        try
        {
            if (host.CurrentState == WindowState.Background) host.TryOpen();
            else if (host.CurrentState == WindowState.Closed && host.Manager != null) host.Manager.OpenWindow(host);
        }
        catch (Exception) { }
    }

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0; _sink.Failures.Clear();
        S("会话452 · 生产商店 = 原版离线自设店外观（1 页签·13 件） + 复刻内嵌离线开包模拟器（🔶 非官方价/不是经济系统 · 13 包统一 0 gold=免费体验开包 · 本地离线模拟不联网）");
        bool prevLegacy = ShopStorefrontManifest.LegacyFixturePagesForTest;
        string prevInvDir = InventoryStore.OverrideDir, prevRoot = SaveCenter.OverrideRoot;
        ShopWindow host = null;
        try
        {
            try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
            try { if (Directory.Exists(TestDirMig)) Directory.Delete(TestDirMig, true); } catch (Exception) { }
            ShopEconomyConfig.ResetForTest();
            ShopLegacyBoosterMigration.ResetForTest();
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            OfflineShopLedger.ResetCountersForTest();
            ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetGoldCountersForTest(); ShopTabPage.ResetOfferCountersForTest();

            // ======================================================== 一、生产清单只 1 条
            ShopStorefrontManifest.SetLegacyFixturePagesForTest(false);
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            Tr(ShopStorefrontManifest.ProductionPacksActive, "OFFM-00 夹具：已显式切到生产清单（ProductionPacksActive=true）");

            S("OFFM-01 生产 storefront 清单：唯一页签「增强包」；Gold / Items / VIP / Daily 全部退出生产（只在显式夹具）");
            var entries = ShopStorefrontManifest.Entries;
            C(entries.Length, 1, "OFFM-01 ★ 生产清单只 1 条");
            C(entries[0].StableId, "store.packs", "OFFM-01 [0] StableId = store.packs");
            C(entries[0].Label, "Boosters", "OFFM-01 [0] Label = Boosters");
            C(entries[0].Prefab, "Packs Tab", "OFFM-01 [0] Prefab = 原版 Packs Tab");
            C(entries[0].Term, "MenuShop/ShopItemType/BoosterPacks", "OFFM-01 [0] 页签词条 = 原版离线店 drawData 标签键 MenuShop/ShopItemType/BoosterPacks");
            Tr(Loc.HasAnyTerm("MenuShop/ShopItemType/BoosterPacks") && !string.IsNullOrEmpty(Loc.T(entries[0].Term)), "OFFM-01 页签词条可本地化：`" + Loc.T(entries[0].Term) + "`");
            C(entries[0].Builder, ShopCellBuilder.BoosterOfferCell, "OFFM-01 [0] Builder = 原版 BoosterOfferContainer 版式");
            Tr(entries[0].Flexible && entries[0].Enabled && !entries[0].TimerAsText, "OFFM-01 [0] Flexible 两行横滚 · Enabled · 无 header 计时");
            Tr(entries[0].Source.Contains("离线自设计") && entries[0].Source.Contains("OfflineStorePacks"), "OFFM-01 [0] Source 明标 🔶 离线自设计/OfflineStorePacks（非官方选品/报价）");
            Tr(ShopStorefrontManifest.Find("store.gold") == null && ShopStorefrontManifest.Find("fixture.items") == null
               && ShopStorefrontManifest.Find("fixture.vip") == null && ShopStorefrontManifest.Find("fixture.daily") == null,
               "OFFM-01 ★ 生产清单里找不到 store.gold / fixture.items / fixture.vip / fixture.daily");
            var pages = ShopData.Pages;
            C(pages.Length, 1, "OFFM-01 ★ ShopData.Pages 只 1 页");
            Tr(pages[0].StableId == entries[0].StableId && pages[0].Term == entries[0].Term && pages[0].Icon == entries[0].Icon && pages[0].Builder == entries[0].Builder
               && pages[0].Flexible == entries[0].Flexible && pages[0].Kind == entries[0].Kind && pages[0].Source == entries[0].Source, "OFFM-01 Pages[0] 逐字段 == 生产清单");
            var bn = ShopWindow.ButtonsNow();
            C(bn.Length, 2, "OFFM-01 ★ ButtonsNow() = 2（1 颗生产键「增强包」+ 1 颗隐藏母版）");
            Tr(bn[0].Label == "Boosters" && bn[0].Term == entries[0].Term && bn[0].InstId == entries[0].InstId && bn[0].Art == entries[0].Icon, "OFFM-01 左栏第 1 键 = 增强包（清单字段逐项）");
            Tr(bn[1].InstId == "" && bn[1].Art == ShopData.MasterKeyIcon, "OFFM-01 第 2 键 = 隐藏母版（InstId 空 · 母版图 40K_shop_bt_boosters）");
            Tr(Math.Abs(bn[0].BadgeDy - 47.9f) < 1e-3f && Math.Abs(bn[1].BadgeDy - 47.9f) < 1e-3f, "OFFM-01 生产动态清单：唯一真实键与母版 BadgeDy 均显式 +47.9（B141W5 新动态口径，实得 " + bn[0].BadgeDy.ToString("F1") + " / " + bn[1].BadgeDy.ToString("F1") + "）");
            Tr(ShopStorefrontManifest.GoldFixtureEntries.Length == 4 && ShopStorefrontManifest.LegacyFixtureEntries.Length == 4
               && Array.Exists(ShopStorefrontManifest.GoldFixtureEntries, x => x.StableId == "store.gold")
               && Array.Exists(ShopStorefrontManifest.LegacyFixtureEntries, x => x.StableId == "fixture.daily"),
               "OFFM-01 反向：Gold 真页仍在显式 Gold 夹具 4 条、旧 Daily 仍在旧样例夹具 4 条（只为既有断言，Player 不挂）");

            // ======================================================== 二、货架数据 + 内嵌经济
            S("OFFM-02 ShopOfflineModShelf：13 件 · 顺序/名/类型/原版立绘/无底图不变 · 价读内嵌 `Resources/shop_economy.json`：正本 13 包全 " + ExpectedPrice + " gold = 免费开包模拟器（🔶 自设计非官方价、不是经济系统）");
            Tr(Loc.HasAnyTerm("MenuShop/ShopItemType/BoosterPack"), "OFFM-02 官方词条 MenuShop/ShopItemType/BoosterPack 在表（zh 增强群体）");
            C(ShopEconomyConfig.LoadError, null, "OFFM-02 ★ 内嵌经济配置 Resources/shop_economy.json 加载无错");
            Tr(ShopEconomyConfig.Loaded, "OFFM-02 内嵌经济配置 Loaded=true");
            var ed = ShopEconomyConfig.Data;
            Tr(ed != null && ed.currency == "gold" && ed.defaultBoosterPrice == ExpectedPrice, "OFFM-02 ★ 配置 currency=gold · defaultBoosterPrice=" + ExpectedPrice + "（实得 " + (ed != null ? (ed.currency + "/" + ed.defaultBoosterPrice) : "<null>") + "）");
            C(ShopEconomyConfig.EntryCount, 13, "OFFM-02 配置逐族价目 13 行");
            var offers = ShopData.Offers(0);
            C(offers.Length, 13, "OFFM-02 ★ 生产货架 13 件（= OfflineStorePacks.items 13 项；不是旧 11 个官方容器）");
            string typeWord = Loc.T("MenuShop/ShopItemType/BoosterPack");
            int okName = 0, okType = 0, okArt = 0, okNoBg = 0, okPrice = 0, okOverlay = 0, okRoll = 0, okLegRoll = 0, okEvid = 0, zeroPrice = 0;
            for (int i = 0; i < offers.Length && i < ArmyKeys.Length; i++)
            {
                var o = offers[i];
                string wantName = Loc.T("Armies/" + ArmyKeys[i]);
                string tag = "OFFM-02 [" + i + " " + ArmyKeys[i] + "] ";
                if (o.Name == wantName) okName++;
                if (o.Type == typeWord) okType++;
                Tr(o.IsOfflineModStoreOffer && o.IsRealContainerOffer, tag + "来源 = OfflineModStoreDerived 且按真实容器条走弹窗/开包/账本");
                C(o.Kind, ShopOfferKind.BoosterOffer, tag + "Kind = BoosterOffer");
                C(o.ItemId, "OfflineOfferBooster_" + ArmyKeys[i], tag + "ItemId = 原版离线店 offer id（非官方 SKU）");
                C(o.Price.Currency, GameCurrency.gold, tag + "价币种 = gold(0)");
                C(o.Price.Amount, ExpectedPrice, tag + "★ 价金额 = 内嵌模拟器配置 " + ExpectedPrice + " gold（0=用户裁定的合法免费价）");
                if (o.Price.Amount < 0) zeroPrice++;
                C(o.Price.Source, ShopPriceSource.OfflineSelfDesignedEconomy, tag + "价来源 = OfflineSelfDesignedEconomy（🔶 自设计开包模拟器价，非 OriginalStore/非经济系统）");
                if (ShopPriceRules.PlainText(o.Price) == ExpectedPrice.ToString() && ShopPriceRules.IconArtForDisplay(o.Price) == ShopPriceRules.GoldSmallIcon && ShopPriceRules.IsPurchasable(o.Price) && ShopPriceRules.CanAfford(o.Price)) okPrice++;
                if (!string.IsNullOrEmpty(o.PriceEvidence) && o.PriceEvidence.Contains("非官方价") && o.PriceEvidence.Contains("shop_economy.json") && o.PriceEvidence.Contains(ExpectedPrice.ToString())) okEvid++;
                Tr(o.TradeBlockReason == null, tag + "有有效内嵌配置价（0合法）⇒ 无交易封锁（可走离线账本免费开包）");
                Tr(o.Owned == 0 && o.Available == 0 && o.AvailableMax == 0 && !o.Timed && o.NewDiscount == null && !o.StrikeThrough && o.Rarity == 0 && o.Grants == null, tag + "无伪造拥有数/限购/倒计时/折扣/删除线/稀有度/奖励表");
                if (o.Art == ArtNames[i] && o.IsRealContainerOffer && o.NameSource == ShopNameSource.OfficialTerm && o.TypeSource == ShopNameSource.OfficialTerm) okArt++;
                if (o.BackgroundArt == null && !string.IsNullOrEmpty(o.BackgroundSource) && o.BackgroundSource.Contains("enabled=false")) okNoBg++;
                if (o.ContainerId == BoosterTables.OfflineModId("Booster Pack " + ArmyKeys[i]) && o.ContainerArmy > 0 && o.SlotIds != null && o.SlotIds.Length == 5) okOverlay++;
                Tr(o.DescriptionTerm == "Item_Description/BoosterPackExplanation" + ArmyKeys[i] && Loc.HasAnyTerm(o.DescriptionTerm), tag + "说明词条在表：" + o.DescriptionTerm);
                if (BoosterOfferShelf.OfferArtTexture(o.Art) != null) okArt++;
                // 开包数据（纯读）
                string[] rolled = BoosterTables.RollPackIds(o.ContainerId, 0, 0);
                bool rollOk = rolled != null && rolled.Length == 5;
                if (rollOk) for (int k = 0; k < rolled.Length; k++) if (string.IsNullOrEmpty(rolled[k])) rollOk = false;
                if (rollOk) okRoll++;
                string[] legRolled = BoosterTables.RollPackIds(o.LegendaryId, 0, 0);
                bool legOk = legRolled != null && legRolled.Length == 5;
                if (legOk) for (int k = 0; k < legRolled.Length; k++) if (string.IsNullOrEmpty(legRolled[k])) legOk = false;
                if (legOk) okLegRoll++;
            }
            C(okName, 13, "OFFM-02 ★ 13 件显示名逐个 == 官方词条 Armies/<Army>（与实拍可见 8 件中文名逐字一致；不再拼类型词）");
            C(okType, 13, "OFFM-02 ★ 13 件类型行 == 官方 MenuShop/ShopItemType/BoosterPack（" + typeWord + "）");
            C(okPrice, 13, "OFFM-02 ★ 13 件价：文本 `" + ExpectedPrice + "` · 图标 40k_topmarquee_currency_gold · 可付 · 新档2000买得起");
            C(zeroPrice, 0, "OFFM-02 ★ 生产 13 件没有任何负价（全为合法0价免费模拟器）；价格=0时仍 CurrencyPriced/可付");
            C(okEvid, 13, "OFFM-02 ★ 13 件 PriceEvidence 明写「非官方价」+ shop_economy.json + 价目 " + ExpectedPrice + "（0=免费开包模拟器）");
            C(okArt, 26, "OFFM-02 ★ 13 件 Art 名逐个 == 原版 ForegroundImage 导入名且 Resources 取得到（名+立绘合计 26 项全中）");
            C(okNoBg, 13, "OFFM-02 ★ 13 件 BackgroundArt=null（原版无 BackgroundImage ⇒ enabled=false）");
            C(okOverlay, 13, "OFFM-02 ★ 13 件 ContainerId=offline_mod::Booster Pack <Army> · army>0 · 5 槽");
            C(okRoll, 13, "OFFM-02 ★ 13 件各按 5 槽实摇出 5 张非空卡 id（overlay 表可开）");
            C(okLegRoll, 13, "OFFM-02 ★ 13 条保底传奇容器同样摇得出 5 张（30 抽保底可用）");
            C(BoosterTables.ContainerCount, 11, "OFFM-02 官方 BoosterTables.ContainerCount 仍 = 11（overlay 未混入官方计数）");
            C(BoosterTables.DropTableCount, 34, "OFFM-02 官方 BoosterTables.DropTableCount 仍 = 34");
            C(BoosterTables.OfflineModContainerCount, 26, "OFFM-02 overlay 容器 = 26（离线 mod shop_offers.json boosters 全集）");
            C(BoosterTables.OfflineModDropTableCount, 88, "OFFM-02 overlay 掉落表 = 88（离线 mod shop_offers.json dropTables 全集）");
            Tr(BoosterTables.LoadError == null && BoosterTables.OfflineModLoadError == null, "OFFM-02 两份表加载无错（LoadError=" + (BoosterTables.LoadError ?? "null") + " · OfflineModLoadError=" + (BoosterTables.OfflineModLoadError ?? "null") + "）");

            // 官方价与自设计内嵌经济价的数据隔离
            C(OfflineBoosterPriceBook.ProductionVerifiedCount, 0, "OFFM-02 ★ 官方带出处报价仍 0 条（⛔ 没把自设计经济价写成官方价）");
            C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 13, "OFFM-02 ★ 内嵌开包模拟器配置生效报价 13 条（含合法0价；仅 offline_mod:: 容器）");
            ShopPrice p0; string ev0;
            Tr(OfflineBoosterPriceBook.TryGetTradablePrice(offers[0].ContainerId, out p0, out ev0) && p0.Currency == GameCurrency.gold && p0.Amount == ExpectedPrice && p0.Source == ShopPriceSource.OfflineSelfDesignedEconomy && !string.IsNullOrEmpty(ev0) && ev0.Contains("非官方价") && ev0.Contains("shop_economy.json"),
               "OFFM-02 ★ 报价簿对新生产容器返回 gold " + ExpectedPrice + "（0合法免费）· Source=OfflineSelfDesignedEconomy · Evidence 非官方+内嵌配置");
            int priced200 = 0, badPrice = 0;
            for (int i = 0; i < 13; i++) { ShopPrice pi; string ei; if (OfflineBoosterPriceBook.TryGetTradablePrice(offers[i].ContainerId, out pi, out ei) && pi.Amount == ExpectedPrice && pi.Currency == GameCurrency.gold) priced200++; else badPrice++; }
            C(priced200, 13, "OFFM-02 ★ 13 个生产容器逐个在报价簿 = gold " + ExpectedPrice + "（未把0误判无价）");
            C(badPrice, 0, "OFFM-02 13 个生产容器无一例外价/无价");
            Tr(!OfflineBoosterPriceBook.HasTradablePrice("Booster Pack Ultramarines"), "OFFM-02 ★ 官方旧容器 id `Booster Pack Ultramarines` 不被自设计经济价污染（仍无带出处可核价）");
            var oldShelf = BoosterOfferShelf.Build();
            C(oldShelf.Length, 11, "OFFM-02 反向：旧 BoosterOfferShelf 仍 11 个官方容器（现为显式夹具）");
            int oldUnavailable = 0;
            for (int i = 0; i < oldShelf.Length; i++)
                if (oldShelf[i].Price.Status == ShopPriceStatus.Unavailable && ShopPriceRules.PlainText(oldShelf[i].Price) == "--" && !string.IsNullOrEmpty(oldShelf[i].TradeBlockReason) && !OfflineBoosterPriceBook.HasTradablePrice(oldShelf[i].ContainerId)) oldUnavailable++;
            C(oldUnavailable, 11, "OFFM-02 反向：旧 11 件官方容器仍 unavailable / `--` / 有封锁原因 / 无自设计价（旧 PHB/PHC 夹具不回退）");

            // ======================================================== 三、真实生产商店窗 UI（干净新档）
            S("OFFM-03 生产商店窗（干净新档·Player 同款清单）：只建 Packs Tab 一页 · 首屏 8 格名/类型/原版立绘/无底图/金底 `" + ExpectedPrice + "`+金币条 亮色可点 · 弹窗同价可点 · 底部滚动条可见/可拖 · 可滚到右半 5 件");
            var mgr = WindowsManager.EnsureHost();
            Tr(mgr != null, "OFFM-03 前提：WindowsManager.EnsureHost() 拿得到");
            if (mgr != null)
            {
                host = ShopWindow.Create(mgr);
                mgr.OpenWindow(host);
                var root = host.transform;
                var page = host.PageOf(0);
                Tr(page != null, "OFFM-03 前提：host.PageOf(0) 拿得到");
                Tr(host.PageOf(1) == null, "OFFM-03 ★ 没有第 2 页（Gold/Items/VIP 全不在生产）");
                if (page != null)
                {
                    Tr(MenuCheck.FindChild(root, "Packs Tab") != null && MenuCheck.FindChild(root, "Packs Tab").gameObject.activeInHierarchy, "OFFM-03 ★ 屏上激活的页根 = 原版 `Packs Tab`");
                    Tr(MenuCheck.FindChild(root, "Gold Tab") == null && MenuCheck.FindChild(root, "Daily Shop Tab") == null
                       && MenuCheck.FindChild(root, "Item Shop Tab") == null && MenuCheck.FindChild(root, "Card Shop VIP Tab Variant") == null,
                       "OFFM-03 ★ 生产窗里没有 Gold Tab / Daily Shop Tab / Item Shop Tab / Card Shop VIP Tab Variant");
                    Tr(page.IsRealOfferPage && page.IsFlexiblePage && page.IsOfferFamily && !page.IsRealGoldPage, "OFFM-03 page 标记：IsRealOfferPage · IsFlexiblePage · IsOfferFamily · 非 Gold");
                    var sbH = page.transform.Find("Packs Scroll View/Scrollbar Horizontal");
                    Tr(sbH != null && sbH.gameObject.activeInHierarchy, "OFFM-03 ★ 生产增强包页底部 `Scrollbar Horizontal` 真显示（activeInHierarchy=true；原版实拍可见）");
                    var handleT = sbH != null ? sbH.Find("Sliding Area/Handle") : null;
                    float hScaleX = handleT != null ? handleT.localScale.x : -1f;
                    Tr(handleT != null && hScaleX > 0.35f && hScaleX < 0.75f, "OFFM-03 ★ 滚动条滑块按 视口/内容 缩到轨道的一部分（localScale.x=" + hScaleX.ToString("F3") + "；不是满轨死滑块，也不为 0）");
                    Tr(hScaleX > 0f && Mathf.Abs(hScaleX - (ShopTabPage.FlexScrollView.W / (ShopTabPage.FlexPadL + 7f * ShopTabPage.FlexItemW + 6f * ShopTabPage.FlexGapX + ShopTabPage.FlexPadR))) < 0.001f,
                       "OFFM-03 滑块比例 == 视口宽1589.30 / 内容宽3054.53 = 0.5203（13 件=7 列 · 会话453 N-06 运行期校正后的 Flexible 内容宽；旧 prefab 档曾是 2853.30 / 0.557）");
                    C(page.PackScrollbarDragPiecesForTest, 9, "OFFM-03 生产九宫格滑块 9 块均挂可拖件（原版 Scrollbar Handle 可拖；直接拖动走 SetOffset 同步内容）");
                    var content = page.transform.Find("Packs Scroll View/Viewport/Content");
                    Tr(content != null, "OFFM-03 Content 节点在");
                    if (content != null)
                    {
                        C(content.childCount, 8, "OFFM-03 ★ 首屏实建 8 格（视口内 4 列×2 行；其余 5 件在右侧横滚范围）");
                        C(page.OfferCells, 8, "OFFM-03 OfferCells = 8");
                        int cellsOk = 0;
                        for (int i = 0; i < 8; i++)
                        {
                            var cell = content.Find("BoosterOfferContainer_" + i);
                            if (cell == null) continue;
                            string nm = TextOf(cell.Find("name-bg/name"));
                            string ty = TextOf(cell.Find("name-bg/type"));
                            string ptx = TextOf(cell.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text"));
                            string ico = TextureName(cell.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon"));
                            string fg = TextureName(cell.Find("foreground"));
                            bool noBg = cell.Find("background") == null;
                            WindowButton whole, priceBtn; page.OfferButtonsForTest(i, out whole, out priceBtn);
                            bool ok = nm == Loc.T("Armies/" + ArmyKeys[i]) && ty == typeWord && ptx == ExpectedPrice.ToString() && ico == ShopPriceRules.GoldSmallIcon
                                      && fg == ArtNames[i] && noBg && whole != null && whole.Interactable && priceBtn != null && priceBtn.Interactable && !priceBtn.GrayedForTest
                                      && !page.PriceButtonBlocked(i) && page.PriceTextForTest(i) == ExpectedPrice.ToString();
                            if (ok) cellsOk++;
                            else Debug.LogWarning("[OFFM] 格" + i + " 不符：name=" + (nm ?? "<null>") + " type=" + (ty ?? "<null>") + " price=" + (ptx ?? "<null>") + " icon=" + (ico ?? "<null>")
                                                 + " fg=" + (fg ?? "<null>") + " noBg=" + noBg + " whole=" + (whole != null ? whole.Interactable.ToString() : "null") + " priceBtn=" + (priceBtn != null ? (priceBtn.Interactable + "/gray=" + priceBtn.GrayedForTest) : "null"));
                        }
                        C(cellsOk, 8, "OFFM-03 ★ 首屏 8 格逐个：官方阵营名 · 增强群体 · 免费模拟器价 `" + ExpectedPrice + "` · 金币条小图 · 原版透明立绘 · 无底图 · 整卡/价钮都亮色可点");
                    }
                    // 整卡 → 原版 BoosterInfoPopup（标题/类型/实际价格/金币条 icon/可点）
                    page.LastBoosterInfo = null;
                    WindowButton whole0, price0; page.OfferButtonsForTest(0, out whole0, out price0);
                    if (whole0 != null) whole0.ClickForTest();
                    var popup = page.LastBoosterInfo;
                    Tr(popup != null, "OFFM-03 ★ 点首格整卡 ⇒ 打开 BoosterInfoPopup（原版 ShopOfferContainer.OnClick→OpenContainer）");
                    if (popup != null)
                    {
                        C(popup.ShownTitle, Loc.T("Armies/Ultramarines"), "OFFM-03 弹窗 Title = 官方阵营名（不是「… 增强群体」）");
                        C(popup.ShownCategory, typeWord, "OFFM-03 弹窗 Category = 增强群体");
                        C(popup.ShownPrice, ExpectedPrice.ToString(), "OFFM-03 弹窗价签 = 内嵌模拟器免费价 `" + ExpectedPrice + "`（合法0，不是 --）");
                        C(popup.ShownCounter, "0/30", "OFFM-03 弹窗保底计数 = 0/30（无开包记录）");
                        Tr(popup.BuyButtonForTest != null && popup.BuyButtonForTest.Interactable && !popup.BuyButtonForTest.GrayedForTest, "OFFM-03 ★ 弹窗价钮可点、不灰（0价合法免费）");
                        string popIcon = TextureName(MenuCheck.FindChild(popup.transform, "icon"));
                        Tr(popIcon == ShopPriceRules.GoldSmallIcon, "OFFM-03 弹窗价钮内画了金币条小图（实得 `" + (popIcon ?? "<null>") + "`）");
                        try { popup.Close(); } catch (Exception) { }
                    }
                    // 🆕 会话451续：自动化验证横滚右半 5 件可达（滚到 MaxOffset 后重建可见格；不依赖手拖）。
                    var gs = page.GridScroll;
                    Tr(gs != null && gs.MaxOffset > 100f, "OFFM-03 前提：横向可滚 MaxOffset>100（实得 " + (gs != null ? gs.MaxOffset.ToString("F1") : "null") + "）");
                    if (gs != null)
                    {
                        gs.SetOffset(gs.MaxOffset);
                        var contentR = page.transform.Find("Packs Scroll View/Viewport/Content");
                        string rightNames = "";
                        int rightOk = 0;
                        for (int i = 8; i < 13; i++)
                        {
                            var cR = contentR != null ? contentR.Find("BoosterOfferContainer_" + i) : null;
                            if (cR == null) continue;
                            string nmR = TextOf(cR.Find("name-bg/name"));
                            string artR = TextureName(cR.Find("foreground"));
                            rightNames += nmR + "|";
                            if (nmR == Loc.T("Armies/" + ArmyKeys[i]) && artR == ArtNames[i]) rightOk++;
                        }
                        C(rightOk, 5, "OFFM-03 ★ 滚到最右后右半 5 件全部可达且名/立绘正确（实得 " + rightNames + "）");
                        C(contentR != null ? contentR.childCount : -1, 7, "OFFM-03 滚到最右时视口内重建 7 格（原首列 i0/i1 等滚出视口不再建；右半 5 件 + 边缘 i6/i7）");
                    }
                }
            }

            // ======================================================== 四、免费开包模拟器闭环（隔离临时目录；本地离线模拟，不联网）
            S("OFFM-04 免费开包模拟器闭环（用户裁定0价 · 本地离线模拟不联网）：点价钮→0 gold 不碰钱包（仍2000）→真实库存0→1→自动开overlay真五槽5张入库→库存回0→回架仍价0可点；同格连续再买再开仍5张/钱包2000；免费买其余12族各1包钱包仍2000；重载余额/库存仍在；手动打开(n)可用");
            try { if (host != null) { host.Close(); UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            host = null;
            Directory.CreateDirectory(TestDir);
            InventoryStore.OverrideDir = TestDir; SaveCenter.OverrideRoot = TestDir;
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            OfflineShopLedger.ResetCountersForTest();
            ShopTabPage.ResetTradeStateForTest();
            ShopLegacyBoosterMigration.ResetForTest();
            ShopEconomyConfig.ResetForTest();
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            string goldKey = ShopPriceRules.WalletKeyOf(GameCurrency.gold);
            offers = ShopData.Offers(0);
            string cid0 = offers[0].ContainerId;
            C(Wallet.Of(goldKey), StartGold, "OFFM-04 前提：隔离新档钱包 gold = " + StartGold);
            C(BoosterOpenOwned.OwnedCount(cid0), 0, "OFFM-04 前提：真实容器背包 overlay UM = 0");
            string open1 = Loc.T("MenuShop/ShopContainer/OpenButton").Replace("{0}", "1");
            if (mgr != null)
            {
                host = ShopWindow.Create(mgr);
                mgr.OpenWindow(host);
                var page = host.PageOf(0);
                Tr(page != null && page.IsRealOfferPage, "OFFM-04 前提：隔离目录生产商店窗打开");
                if (page != null)
                {
                    // ---------- 第一次：点价钮免费买 → 0金币账本入库存 → 自动开真五槽 → 回0 ----------
                    WindowButton wholeA, priceA; page.OfferButtonsForTest(0, out wholeA, out priceA);
                    Tr(priceA != null && priceA.Interactable && !priceA.GrayedForTest && !page.PriceButtonBlocked(0), "OFFM-04 前提：新档首格 0 价合法可点（不灰、不因0被禁）");
                    if (priceA != null) priceA.ClickForTest();
                    var ocAuto = OfflineShopLedger.LastOutcome;
                    Tr(ocAuto.Success && ocAuto.Persisted && ocAuto.Failure == ShopTradeFailure.None, "OFFM-04 ★ 点价钮免费购买成功并落盘（" + ocAuto.Failure + "）");
                    C(ocAuto.Currency, GameCurrency.gold, "OFFM-04 成交币种 gold");
                    C(ocAuto.PriceAmount, ExpectedPrice, "OFFM-04 ★ 成交金额 = 内嵌模拟器价 " + ExpectedPrice + " gold（合法0免费）");
                    Tr(!ocAuto.WalletDebited, "OFFM-04 ★ 0 金币不触发扣款 WalletDebited=false");
                    C(ocAuto.WalletBefore, StartGold, "OFFM-04 WalletBefore = " + StartGold);
                    C(ocAuto.WalletAfter, StartGold, "OFFM-04 ★ WalletAfter 仍 " + StartGold + "（不扣）");
                    C(ocAuto.OwnedBefore, 0, "OFFM-04 OwnedBefore = 0");
                    C(ocAuto.OwnedAfter, 1, "OFFM-04 ★ 账本先入真实库存 OwnedAfter=1");
                    C(Wallet.Of(goldKey), StartGold, "OFFM-04 ★ 真实钱包内存 gold 仍 = " + StartGold + "（金币永远不变）");
                    C(Wallet.Of(ShopPriceRules.WalletKeyCrystals), StartGold, "OFFM-04 对照：水晶未动仍 " + StartGold);
                    Tr(!string.IsNullOrEmpty(ocAuto.PriceEvidence) && ocAuto.PriceEvidence.Contains("非官方价") && ocAuto.PriceEvidence.Contains("shop_economy.json") && ocAuto.PriceEvidence.Contains("免费"), "OFFM-04 outcome.PriceEvidence 明标非官方价+内嵌模拟器配置+0=免费");
                    Tr(SaveCenter.Exists(SaveKeys.OursInventoryPrefix + BoosterInventoryStore.ContainersName), "OFFM-04 真实容器背包存档 key 已落盘");
                    var packWin = page.LastBoosterPack;
                    Tr(packWin != null, "OFFM-04 ★★ 买成功即自动开包：LastBoosterPack != null（对齐原版静态「买即开」；本地离线模拟）");
                    string[] expIds = BoosterTables.RollPackIds(cid0, 0, 0);
                    bool sameAuto = expIds != null && expIds.Length == 5;
                    if (packWin != null)
                    {
                        Tr(packWin.OpenedFromRealContainer, "OFFM-04 ★ 自动开包走严格真实容器入口 OpenedFromRealContainer=true");
                        C(packWin.OpenedContainerId, cid0, "OFFM-04 自动开包容器 id = " + cid0);
                        C(packWin.Cards != null ? packWin.Cards.Length : -1, 5, "OFFM-04 ★ 自动开出 5 张（overlay 五槽）");
                        sameAuto = sameAuto && packWin.Cards != null && packWin.Cards.Length == 5;
                        if (sameAuto) for (int k = 0; k < 5; k++) if (packWin.Cards[k] == null || packWin.Cards[k].Id != expIds[k]) sameAuto = false;
                        Tr(sameAuto, "OFFM-04 ★★ 自动开出的 5 张逐位 == overlay RollPackIds(UM,0,0) = [" + string.Join(",", expIds ?? new string[0]) + "]（不是自拟 RollPack）");
                        try { packWin.Close(); } catch (Exception) { }
                    }
                    C(BoosterOpenOwned.OwnedCount(cid0), 0, "OFFM-04 ★★ 自动开包扣真实库存：入1 → 开完回 0（不留假库存）");
                    C(ShopTabPage.RealContainerOpens, 1, "OFFM-04 RealContainerOpens = 1（自动开真五槽计入）");
                    C(OfflineShopLedger.SuccessCount, 1, "OFFM-04 开包不算再买一次：账本 SuccessCount 仍 1");
                    C(Wallet.Of(goldKey), StartGold, "OFFM-04 开包后金币仍 " + StartGold);
                    ReopenShop(host);
                    page = host.PageOf(0);
                    Tr(page != null, "OFFM-04 （编排）关开包窗回商店后取到 Packs 页");
                    if (page != null)
                    {
                        var cellAfter = Cell(page, 0);
                        string ptx = TextOf(cellAfter != null ? cellAfter.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null);
                        string ico = TextureName(cellAfter != null ? cellAfter.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") : null);
                        WindowButton wA, pA; page.OfferButtonsForTest(0, out wA, out pA);
                        C(ptx, ExpectedPrice.ToString(), "OFFM-04 ★ 自动开完回架：同格价签仍 `" + ExpectedPrice + "`（库存回0，可再次免费开）");
                        C(ico, ShopPriceRules.GoldSmallIcon, "OFFM-04 回架价签重新带金币条小图");
                        Tr(pA != null && pA.Interactable && !pA.GrayedForTest && !page.PriceButtonBlocked(0), "OFFM-04 ★ 回架价钮亮色可点（余额仍2000；可无限重复开包）");
                        // ---------- 第二次：同一格连续再买再开 → 仍5张/钱包2000/库存回0 ----------
                        if (pA != null) pA.ClickForTest();
                        var oc2 = OfflineShopLedger.LastOutcome;
                        Tr(oc2.Success && oc2.Persisted && !oc2.WalletDebited && oc2.PriceAmount == ExpectedPrice && oc2.WalletBefore == StartGold && oc2.WalletAfter == StartGold && oc2.OwnedBefore == 0 && oc2.OwnedAfter == 1,
                           "OFFM-04 ★★ 同格连续第二次点价钮：再次免费成功（0 gold · 不扣 · 2000→2000 · 库存0→1入账）");
                        var packWin2 = page.LastBoosterPack;
                        Tr(packWin2 != null && packWin2.OpenedFromRealContainer && packWin2.OpenedContainerId == cid0, "OFFM-04 ★★ 第二次仍自动开同一个真容器");
                        bool sameAuto2 = packWin2 != null && packWin2.Cards != null && packWin2.Cards.Length == 5 && expIds != null && expIds.Length == 5;
                        if (sameAuto2) for (int k = 0; k < 5; k++) if (packWin2.Cards[k] == null || packWin2.Cards[k].Id != expIds[k]) sameAuto2 = false;
                        Tr(sameAuto2, "OFFM-04 ★★ 第二次自动开出 5 张逐位 == overlay RollPackIds(UM,0,0)（同seed0可复现）");
                        if (packWin2 != null) { try { packWin2.Close(); } catch (Exception) { } }
                        C(BoosterOpenOwned.OwnedCount(cid0), 0, "OFFM-04 ★★ 第二次自动开完库存再回0");
                        C(Wallet.Of(goldKey), StartGold, "OFFM-04 ★★ 连续两次开包后钱包仍 " + StartGold + "（金币永远不变）");
                        C(OfflineShopLedger.SuccessCount, 2, "OFFM-04 账本成功计数 = 2（两次免费购买）");
                        C(ShopTabPage.RealContainerOpens, 2, "OFFM-04 RealContainerOpens = 2（两次自动真开）");
                        C(OfflineShopLedger.FailureCount, 0, "OFFM-04 ★ 0价购买从未触发余额不足/失败：FailureCount=0");
                    }
                }
            }
            try { if (host != null) { host.Close(); UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            host = null;

            // 免费买其余 12 个不同阵营各 1 包（数据层 ShopData.Buy→0金币账本入库存，不自动开留作遗留）；钱包始终 2000。
            int freeLoopOk = 0;
            for (int i = 1; i < 13; i++)
            {
                int walletPre = Wallet.Of(goldKey);
                string got = ShopData.Buy(0, i);
                var oc = OfflineShopLedger.LastOutcome;
                if (ShopData.PurchaseSucceeded(got) && got == offers[i].Name + " ×1" && oc.Success && oc.Persisted && !oc.WalletDebited
                    && oc.PriceAmount == ExpectedPrice && oc.WalletBefore == walletPre && oc.WalletAfter == walletPre
                    && oc.OwnedBefore == 0 && oc.OwnedAfter == 1 && Wallet.Of(goldKey) == StartGold) freeLoopOk++;
                else Debug.LogWarning("[OFFM] 第 " + i + " 族免费购买不符：got=" + got + " ok=" + oc.Success + " wallet " + oc.WalletBefore + "→" + oc.WalletAfter + " owned " + oc.OwnedBefore + "→" + oc.OwnedAfter + " now=" + Wallet.Of(goldKey));
            }
            C(freeLoopOk, 12, "OFFM-04 ★ 其余 12 个不同阵营包逐个免费成功：价0 · 不扣款 · 钱包始终2000 · 真实库存各0→1 · 全部落盘");
            C(Wallet.Of(goldKey), StartGold, "OFFM-04 ★ 共 14 次购买（UM×2 自动开 + 其余12族）后金币仍 " + StartGold);
            C(Wallet.Of(ShopPriceRules.WalletKeyCrystals), StartGold, "OFFM-04 对照：水晶仍 " + StartGold + "（只做0金币，不动任何货币）");
            C(OfflineShopLedger.SuccessCount, 14, "OFFM-04 账本成功计数 = 14（2次自动开 + 12次入背包）");
            C(OfflineShopLedger.FailureCount, 0, "OFFM-04 ★ 全程零失败（无余额不足，0价不触发不足路径）");
            int invOk = 0;
            C(ShopData.OwnedOf(0, 0), 0, "OFFM-04 首族已自动开掉两包：OwnedOf(0,0)=0");
            for (int i = 1; i < 13; i++) if (BoosterOpenOwned.OwnedCount(offers[i].ContainerId) == 1 && ShopData.OwnedOf(0, i) == 1) invOk++;
            C(invOk, 12, "OFFM-04 ★ 第 2–13 族真实 Inventories.Containers 各 +1、OwnedOf 各=1（12个免费包已入账可手开）");

            // 跨重启/重载：清内存钱包与背包，再从隔离目录读回。
            BoosterInventoryStore.ResetForTest();
            Wallet.ResetForTest();
            C(Wallet.Of(goldKey), StartGold, "OFFM-04 ★★ 清内存重载后钱包 gold 仍 = " + StartGold + "（写回的2000已落盘；金币不变）");
            C(Wallet.Of(ShopPriceRules.WalletKeyCrystals), StartGold, "OFFM-04 ★★ 重载后水晶仍 = " + StartGold);
            int reloadOk = 0;
            for (int i = 1; i < 13; i++) if (BoosterOpenOwned.OwnedCount(offers[i].ContainerId) == 1) reloadOk++;
            C(reloadOk, 12, "OFFM-04 ★★ 清内存重载后已免费购未开的 12 个 overlay 容器库存各仍 = 1（重启不丢）");
            C(BoosterOpenOwned.OwnedCount(cid0), 0, "OFFM-04 重载后已自动开掉的 UM 库存仍 0（消耗已落盘）");
            C(ShopData.OwnedOf(0, 1), 1, "OFFM-04 重载后 ShopData.OwnedOf(0,1)=1");
            C(OfflineShopLedger.SuccessCount, 14, "OFFM-04 重载不清账本成功计数（仍14）");

            // 手动「打开(n)」路径：对重启遗留的已购包点 Open(1)，走真五槽消耗库存；不扣金币。
            if (mgr != null)
            {
                host = ShopWindow.Create(mgr);
                mgr.OpenWindow(host);
                var page3 = host.PageOf(0);
                Tr(page3 != null, "OFFM-04c 前提：重载后开窗");
                if (page3 != null)
                {
                    string cid1 = offers[1].ContainerId;
                    var cellOwned = Cell(page3, 1);
                    C(TextOf(cellOwned != null ? cellOwned.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null), open1, "OFFM-04c ★ 重启遗留已购格实显官方「" + open1 + "」");
                    WindowButton w1, p1; page3.OfferButtonsForTest(1, out w1, out p1);
                    Tr(p1 != null && p1.Interactable && !p1.GrayedForTest, "OFFM-04c 前提：第 2 格遗留「打开(1)」价钮可点、不灰");
                    int opensBefore = ShopTabPage.RealContainerOpens;
                    if (p1 != null) p1.ClickForTest();
                    var pw2 = page3.LastBoosterPack;
                    Tr(pw2 != null && pw2.OpenedFromRealContainer, "OFFM-04c ★★ 手动「打开(1)」⇒ BoosterPackOpenWindow 严格真容器入口");
                    if (pw2 != null)
                    {
                        C(pw2.OpenedContainerId, cid1, "OFFM-04c 容器 id = " + cid1);
                        C(pw2.Cards != null ? pw2.Cards.Length : -1, 5, "OFFM-04c ★ 手动打开开出 5 张（Goff overlay 五槽）");
                        try { pw2.Close(); } catch (Exception) { }
                    }
                    C(BoosterOpenOwned.OwnedCount(cid1), 0, "OFFM-04c 手动开包扣真实库存 1→0");
                    C(ShopTabPage.RealContainerOpens, opensBefore + 1, "OFFM-04c RealContainerOpens +1");
                    C(Wallet.Of(goldKey), StartGold, "OFFM-04c 手动开包不扣金币：仍 " + StartGold);
                    C(OfflineShopLedger.SuccessCount, 14, "OFFM-04c 开包不计购买：SuccessCount 仍 14");
                    C(BoosterOpenOwned.OwnedCount(offers[2].ContainerId), 1, "OFFM-04c 对照：未点的第 3 族仍留库存1");
                }
            }
            // ======================================================== 五、内嵌配置可改 + 正价注入 + 失效安全（纯内存替换，不写盘；之后 Reset 回正本全0）
            S("OFFM-05 内嵌模拟器配置可改/正价注入/失效安全（ShopEconomyConfig.ReloadForTest 纯内存）：注入正价 UM275/Goff150、显式0合法免费；账本仍能按正价真扣275→1725；负价/缺行/非金币 ⇒ 该件或全部 `--` 灰禁不进账本，绝不当免费；Reset 回正本全0");
            try
            {
                // 正本全0之外的内存改配：13 行均显式；UM注入正价275、Goff注入150、SaimHann显式0仍合法免费、其余0。
                string altJson = "{\"version\":1,\"currency\":\"gold\",\"defaultBoosterPrice\":0,\"boosterPrices\":["
                    + "{\"containerId\":\"Booster Pack Ultramarines\",\"price\":275},"
                    + "{\"containerId\":\"Booster Pack Goff\",\"price\":150},"
                    + "{\"containerId\":\"Booster Pack SaimHann\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack Sautekh\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack BlackLegion\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack Leviathan\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack TauEmpire\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack Sororitas\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack Genestealers\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack AstraMilitarum\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack DarkAngels\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack EmperorsChildren\",\"price\":0},"
                    + "{\"containerId\":\"Booster Pack SpaceWolves\",\"price\":0}]}";
                Tr(ShopEconomyConfig.ReloadForTest(altJson), "OFFM-05 夹具：内存载入注入正价配置（UM275/Goff150/SaimHann显式0/其余显式0）");
                C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 13, "OFFM-05 ★ 正价注入配置下 13 行全部有效（含显式0，不再把0剔除）");
                ShopData.ResetRealShelfCacheForTest();
                var alt = ShopData.Offers(0);
                C(alt.Length, 13, "OFFM-05 改价后仍 13 件");
                C(alt[0].Price.Amount, 275, "OFFM-05 ★ UM 注入价 275 即生效（Source Economy）");
                C(alt[0].Price.Source, ShopPriceSource.OfflineSelfDesignedEconomy, "OFFM-05 UM Source=OfflineSelfDesignedEconomy");
                C(ShopPriceRules.PlainText(alt[0].Price), "275", "OFFM-05 UM 价签文本 `275`");
                Tr(alt[0].PriceEvidence.Contains("boosterPrices[0].price=275") && alt[0].PriceEvidence.Contains("非官方价"), "OFFM-05 UM Evidence 记显式行 275 + 非官方");
                C(alt[1].Price.Amount, 150, "OFFM-05 ★ Goff 注入价 150 生效");
                C(alt[1].DescriptionTerm, "Item_Description/BoosterPackExplanationGoff", "OFFM-05 改价不影响外观/说明（Goff 仍官方说明词条）");
                Tr(alt[2].Price.Amount == 0 && alt[2].Price.Currency == GameCurrency.gold && alt[2].Price.Status == ShopPriceStatus.CurrencyPriced && ShopPriceRules.PlainText(alt[2].Price) == "0"
                   && ShopPriceRules.IconArtForDisplay(alt[2].Price) == ShopPriceRules.GoldSmallIcon && ShopPriceRules.IsPurchasable(alt[2].Price) && ShopPriceRules.CanAfford(alt[2].Price) && alt[2].TradeBlockReason == null,
                   "OFFM-05 ★ 显式 price=0 是合法免费价：CurrencyPriced/gold · 文本`0` · 金币条小图 · 可付 · 买得起 · 无封锁");
                Tr(alt[2].PriceEvidence.Contains("price=0") && alt[2].PriceEvidence.Contains("免费"), "OFFM-05 显式0 Evidence 记 price=0（0=免费开包模拟器）");
                ShopPrice ep0; string ee0;
                Tr(OfflineBoosterPriceBook.TryGetTradablePrice(alt[2].ContainerId, out ep0, out ee0) && ep0.Amount == 0 && ep0.Source == ShopPriceSource.OfflineSelfDesignedEconomy, "OFFM-05 ★ 报价簿接受显式0价 SaimHann（合法可付）");
                ShopPrice ep; string ee;
                Tr(OfflineBoosterPriceBook.TryGetTradablePrice(alt[0].ContainerId, out ep, out ee) && ep.Amount == 275 && ep.Source == ShopPriceSource.OfflineSelfDesignedEconomy, "OFFM-05 ★ 报价簿同读注入价 UM=275");
                // 账本正价能力保留：只在这份测试内存注入配置下按 275 真扣；不是生产默认。
                int walletBeforeInject = Wallet.Of(goldKey);
                C(walletBeforeInject, StartGold, "OFFM-05 正价注入前钱包仍 " + StartGold + "（来自上一节全免费消费）");
                string gotPaid = ShopData.Buy(0, 0);
                var ocPaid = OfflineShopLedger.LastOutcome;
                Tr(ShopData.PurchaseSucceeded(gotPaid) && gotPaid == offers[0].Name + " ×1", "OFFM-05 ★ 注入正价后 ShopData.Buy(0,0) 仍走真扣款账本成功：" + gotPaid);
                Tr(ocPaid.Success && ocPaid.Persisted && ocPaid.WalletDebited && ocPaid.PriceAmount == 275 && ocPaid.WalletBefore == StartGold && ocPaid.WalletAfter == StartGold - 275 && ocPaid.OwnedAfter == 1,
                   "OFFM-05 ★ 注入价275：真扣 2000→1725 · WalletDebited=true · 真实库存+1 · 落盘（正价能力未删）");
                C(Wallet.Of(goldKey), StartGold - 275, "OFFM-05 ★ 注入正价购买后钱包1725（只扣注入价，非生产默认）");
                Tr(!string.IsNullOrEmpty(ocPaid.PriceEvidence) && ocPaid.PriceEvidence.Contains("boosterPrices[0].price=275"), "OFFM-05 正价购买 outcome.Evidence 记注入行275");

                // 负价：逐件非法 ⇒ 仅该件 `--`，其它件仍按配置（0合法/正价）。
                string negJson = altJson.Replace("\"price\":275", "\"price\":-1");
                Tr(ShopEconomyConfig.ReloadForTest(negJson), "OFFM-05 负价配置 JSON 可读（逐件校验）");
                ShopData.ResetRealShelfCacheForTest();
                var neg = ShopData.Offers(0);
                Tr(neg[0].Price.Status == ShopPriceStatus.Unavailable && ShopPriceRules.PlainText(neg[0].Price) == "--" && !ShopPriceRules.IsPurchasable(neg[0].Price) && !ShopPriceRules.CanAfford(neg[0].Price) && !string.IsNullOrEmpty(neg[0].TradeBlockReason) && neg[0].PriceEvidence == null,
                   "OFFM-05 ★ UM price=-1 ⇒ Unavailable/`--`/不可付/买不起/有封锁原因/无证据（⛔ 负数不当免费）");
                Tr(!OfflineBoosterPriceBook.HasTradablePrice(neg[0].ContainerId), "OFFM-05 ★ 报价簿拒绝负价 UM");
                Tr(neg[1].Price.Amount == 150 && neg[2].Price.Amount == 0 && neg[2].Price.Status == ShopPriceStatus.CurrencyPriced, "OFFM-05 负价只影响该件：Goff仍150、SaimHann显式0仍合法免费");
                C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 12, "OFFM-05 负价配置有效报价 12 条（13−1 负价剔除）");

                // 缺行：不拿 defaultBoosterPrice 兜底 ⇒ 缺失行 `--` 灰禁（即使 default=0）。
                string missingJson = altJson.Replace("{\"containerId\":\"Booster Pack Ultramarines\",\"price\":275},", "");
                Tr(ShopEconomyConfig.ReloadForTest(missingJson), "OFFM-05 缺行配置 JSON 可读（逐件校验）");
                ShopData.ResetRealShelfCacheForTest();
                var miss = ShopData.Offers(0);
                Tr(miss[0].Price.Status == ShopPriceStatus.Unavailable && ShopPriceRules.PlainText(miss[0].Price) == "--" && !ShopPriceRules.IsPurchasable(miss[0].Price) && !OfflineBoosterPriceBook.HasTradablePrice(miss[0].ContainerId) && !string.IsNullOrEmpty(miss[0].TradeBlockReason),
                   "OFFM-05 ★ UM 缺行（default=0 也不兜底）⇒ `--` 灰禁/不进报价簿（缺失不当免费）");
                Tr(miss[1].Price.Amount == 150 && miss[2].Price.Amount == 0, "OFFM-05 缺行只影响该件：Goff150/SaimHann 0合法照常");
                C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 12, "OFFM-05 缺行配置有效报价 12 条（13−1 缺失剔除）");

                // 非金币/坏格式/负默认：整份不可用 → 全 13 件 `--` 灰禁，无报价。
                Tr(!ShopEconomyConfig.ReloadForTest("{\"version\":1,\"currency\":\"realMoney\",\"defaultBoosterPrice\":999,\"boosterPrices\":[]}"), "OFFM-05 ★ currency=realMoney 配置被拒收（LoadError 非空）");
                ShopData.ResetRealShelfCacheForTest();
                var bad = ShopData.Offers(0);
                int badOk = 0;
                for (int i = 0; i < bad.Length; i++)
                    if (bad[i].Price.Status == ShopPriceStatus.Unavailable && ShopPriceRules.PlainText(bad[i].Price) == "--" && !ShopPriceRules.IsPurchasable(bad[i].Price) && !ShopPriceRules.CanAfford(bad[i].Price) && !string.IsNullOrEmpty(bad[i].TradeBlockReason) && bad[i].PriceEvidence == null) badOk++;
                C(badOk, 13, "OFFM-05 ★ 配置币种非法 ⇒ 13 件全部 `--` 灰禁、无 Evidence/无价（⛔ 不把 realMoney 当可付、不当免费）");
                C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 0, "OFFM-05 非法配置 ⇒ 模拟器配置报价 0 条");
                Tr(!OfflineBoosterPriceBook.HasTradablePrice(bad[0].ContainerId), "OFFM-05 非法配置 ⇒ 报价簿无任何可付价");
                Tr(!ShopEconomyConfig.ReloadForTest("{ broken json"), "OFFM-05 ★ JSON 损坏被拒收（LoadError 非空）");
                ShopData.ResetRealShelfCacheForTest();
                var badFmt = ShopData.Offers(0);
                int fmtOk = 0; for (int i = 0; i < badFmt.Length; i++) if (ShopPriceRules.PlainText(badFmt[i].Price) == "--" && badFmt[i].Price.Status == ShopPriceStatus.Unavailable) fmtOk++;
                C(fmtOk, 13, "OFFM-05 ★ 格式损坏 ⇒ 13 件全部 `--` 灰禁");
                Tr(!ShopEconomyConfig.ReloadForTest("{\"version\":1,\"currency\":\"gold\",\"defaultBoosterPrice\":-5,\"boosterPrices\":[]}"), "OFFM-05 defaultBoosterPrice 为负数被拒收");
                C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 0, "OFFM-05 负默认非法配置 ⇒ 报价 0 条");
            }
            finally
            {
                ShopEconomyConfig.ResetForTest();
                ShopData.ResetRealShelfCacheForTest();
            }
            var restored = ShopData.Offers(0);
            C(ShopEconomyConfig.LoadError, null, "OFFM-05 收尾：ResetForTest 后正本配置重新加载无错");
            int restoredZero = 0, restoredSrc = 0;
            for (int i = 0; i < restored.Length; i++) { if (restored[i].Price.Amount == ExpectedPrice && ShopPriceRules.PlainText(restored[i].Price) == "0") restoredZero++; if (restored[i].Price.Source == ShopPriceSource.OfflineSelfDesignedEconomy && restored[i].TradeBlockReason == null) restoredSrc++; }
            C(restoredZero, 13, "OFFM-05 ★ 收尾：ResetForTest 回读 Resources 正本，13 包价全回 " + ExpectedPrice + "（免费开包模拟器）");
            C(restoredSrc, 13, "OFFM-05 收尾：13 件 Source=OfflineSelfDesignedEconomy、无封锁、可点");
            C(OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount, 13, "OFFM-05 收尾：正本有效报价回 13 条（0价全部合法计入）");
            C(ShopEconomyConfig.Data != null ? ShopEconomyConfig.Data.defaultBoosterPrice : -1, 0, "OFFM-05 收尾：正本 defaultBoosterPrice=0");
            // ======================================================== 六、旧官方库存兼容迁移（隔离目录 _mig）
            S("OFFM-06 旧官方 11 容器已购库存兼容（🔶 决策）：4 个等价普通容器幂等迁到 overlay（数量守恒、落盘、重载不重复）· 未映射的旧传奇/扩展容器原样保留不删");
            try { if (host != null) { host.Close(); UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            host = null;
            Directory.CreateDirectory(TestDirMig);
            InventoryStore.OverrideDir = TestDirMig; SaveCenter.OverrideRoot = TestDirMig;
            Wallet.ResetForTest();
            BoosterInventoryStore.ResetForTest();
            ShopLegacyBoosterMigration.ResetForTest();
            BoosterInventoryStore.EnsureLoaded();
            // 旧版已购未开：4 个可映射普通容器 + 2 个未映射变体（传奇/扩展）
            Inventories.Containers.Add(new ContainerItem("Booster Pack Ultramarines", "Booster Pack Ultramarines"), 2);
            Inventories.Containers.Add(new ContainerItem("Booster Pack Emperors Children", "Booster Pack Emperors Children"), 1);
            Inventories.Containers.Add(new ContainerItem("Booster Pack Space Wolves", "Booster Pack Space Wolves"), 3);
            Inventories.Containers.Add(new ContainerItem("Booster Pack Goff Expansion", "Booster Pack Goff Expansion"), 2);
            Inventories.Containers.Add(new ContainerItem("Booster Pack Legendary Ultramarines", "Booster Pack Legendary Ultramarines"), 1);
            Inventories.Containers.Add(new ContainerItem("Booster Pack Ultramarines Expansion", "Booster Pack Ultramarines Expansion"), 2);
            Tr(BoosterInventoryStore.SaveContainers(), "OFFM-06 前提：旧版官方容器库存写入隔离档");
            C(ShopLegacyBoosterMigration.Mappings.Length, 4, "OFFM-06 映射表固定 4 条等价普通容器");
            int moved = ShopLegacyBoosterMigration.EnsureMigrated();
            C(moved, 8, "OFFM-06 ★ 首次迁移共 8 包（UM2+EC1+SW3+Goff2）");
            string cidUm = BoosterTables.OfflineModId("Booster Pack Ultramarines");
            string cidGoff = BoosterTables.OfflineModId("Booster Pack Goff");
            string cidEc = BoosterTables.OfflineModId("Booster Pack EmperorsChildren");
            string cidSw = BoosterTables.OfflineModId("Booster Pack SpaceWolves");
            C(BoosterOpenOwned.OwnedCount(cidUm), 2, "OFFM-06 ★ 旧 UM×2 → offline_mod::Booster Pack Ultramarines×2");
            C(BoosterOpenOwned.OwnedCount(cidGoff), 2, "OFFM-06 ★ 旧 Goff Expansion×2 → overlay 普通 Goff×2");
            C(BoosterOpenOwned.OwnedCount(cidEc), 1, "OFFM-06 ★ 旧 EC×1 → overlay EmperorsChildren×1");
            C(BoosterOpenOwned.OwnedCount(cidSw), 3, "OFFM-06 ★ 旧 SW×3 → overlay SpaceWolves×3");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Ultramarines"), 0, "OFFM-06 已迁移的旧 UM 库存清零（不重复占两份）");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Emperors Children"), 0, "OFFM-06 已迁移的旧 EC 清零");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Space Wolves"), 0, "OFFM-06 已迁移的旧 SW 清零");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Goff Expansion"), 0, "OFFM-06 已迁移的旧 Goff Expansion 清零");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Legendary Ultramarines"), 1, "OFFM-06 ★ 未映射旧传奇容器原样保留 ×1（不删不耗）");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Ultramarines Expansion"), 2, "OFFM-06 ★ 未映射旧扩展容器原样保留 ×2（不删不耗）");
            // 新货架直接显示旧购包为可开（对应下标 UM0/Goff1/EC11/SW12）
            C(ShopData.OwnedOf(0, 0), 2, "OFFM-06 ★ 新货架 Offer[0] UM OwnedOf=2（旧购包不消失）");
            C(ShopData.OwnedOf(0, 1), 2, "OFFM-06 新货架 Offer[1] Goff OwnedOf=2");
            C(ShopData.OwnedOf(0, 11), 1, "OFFM-06 新货架 Offer[11] EmperorsChildren OwnedOf=1");
            C(ShopData.OwnedOf(0, 12), 3, "OFFM-06 新货架 Offer[12] SpaceWolves OwnedOf=3");
            C(ShopLegacyBoosterMigration.EnsureMigrated(), 0, "OFFM-06 ★ 幂等：同进程再调返回 0，不重复加库存");
            C(BoosterOpenOwned.OwnedCount(cidUm), 2, "OFFM-06 幂等后 UM 仍 2");
            // 重启视角：清内存再读盘；迁移器未完成标记也复位，旧 id 已为 0 ⇒ 再跑仍 0，不重复迁移。
            BoosterInventoryStore.ResetForTest();
            ShopLegacyBoosterMigration.ResetForTest();
            C(ShopLegacyBoosterMigration.EnsureMigrated(), 0, "OFFM-06 ★ 重启后再迁移返回 0（旧 id 已空，不重复入账）");
            int persistOk = 0;
            if (BoosterOpenOwned.OwnedCount(cidUm) == 2 && BoosterOpenOwned.OwnedCount(cidGoff) == 2 && BoosterOpenOwned.OwnedCount(cidEc) == 1 && BoosterOpenOwned.OwnedCount(cidSw) == 3) persistOk++;
            C(persistOk, 1, "OFFM-06 ★ 重载后 overlay 库存 UM2/Goff2/EC1/SW3 仍在（迁移已落盘）");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Legendary Ultramarines") + BoosterOpenOwned.OwnedCount("Booster Pack Ultramarines Expansion"), 3, "OFFM-06 重载后未映射旧容器仍保留合计3（1+2）");

            // ======================================================== 七、旧版已购卡包自设计入口已从生产撤除（🆕 2026-12-27 用户中途裁定，最高优先 · 覆盖会话454 N-05 的可见入口口径）
            //   用户指出「原版没有这个东西」（原版客户端实拍确认原版商店没有该区块）⇒ 会话453 加的 🔶 自设计折叠条/面板必须从正常可见 UI 整个撤掉。
            //   新口径：旧 7 变体库存 >0 时生产 Setup 也一个入口节点/命中区/文本/红点都不建；旧库存原样留在存档（不删/不清零/不改写/不迁移），不扣钱；
            //   正常商店只保留原版 13 件货架 0 价开包。`ShopLegacyInventoryEntry` 只作不挂载的存档兼容代码保留（`ProductionMountEnabled=false` ⇒ Attach 恒 null）。
            S("OFFM-07 旧版已购卡包自设计入口已从生产撤除（2026-12-27 用户裁定）：生产门控恒关 + ShopTabPage 无活的 Attach 调用；旧库存 >0 时生产 Setup 后整扇商店树也找不到 `" + ShopLegacyInventoryEntry.RootName + "` 前缀节点/折叠条/面板/命中件/自设计文案；旧库存内存与重载仍原样保留（×1×1 · 不删/不清零/不改写/不迁移）；官方 13 件货架照常");
            {
                const string legacyExpId = "Booster Pack Ultramarines Expansion", legacyLegId = "Booster Pack Legendary Ultramarines";
                string goldKeyL = ShopPriceRules.WalletKeyOf(GameCurrency.gold);
                // ---- ① 静态结构：编译常量门恒关 + ShopTabPage 活代码里已无 Attach 调用（只有注释提到撤除记录不算）
                C(ShopLegacyInventoryEntry.ProductionMountEnabled, false, "OFFM-07 ★ 生产门控 `ShopLegacyInventoryEntry.ProductionMountEnabled` 恒 false ⇒ Attach 恒 null、恒不挂载");
                string srcPath = Path.Combine(Application.dataPath, "CardPresentation/Shell/ShopTabPage.cs");
                string srcText = File.Exists(srcPath) ? File.ReadAllText(srcPath) : null;
                Tr(srcText != null, "OFFM-07 前提：读得到生产页源码 ShopTabPage.cs（" + srcPath + "）");
                int liveAttachCalls = 0;
                if (srcText != null)
                {
                    string[] srcLines = srcText.Split('\n');
                    for (int si = 0; si < srcLines.Length; si++)
                    {
                        string code = srcLines[si] ?? "";
                        int ci = code.IndexOf("//", StringComparison.Ordinal);
                        if (ci >= 0) code = code.Substring(0, ci);
                        if (code.Contains("ShopLegacyInventoryEntry.Attach(")) liveAttachCalls++;
                    }
                }
                C(liveAttachCalls, 0, "OFFM-07 ★ 源码结构：ShopTabPage.cs 活代码里 `ShopLegacyInventoryEntry.Attach(` 出现 0 次（生产 Setup 不再挂载自设计旧版已购卡包入口）");

                // ---- ② 隔离档：种入两行未映射旧官方容器（同真机 N-05 档）：Expansion×1 + Legendary UM×1 ⇒ 旧库存 >0
                try { if (host != null) { host.Close(); UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
                host = null;
                try { if (Directory.Exists(TestDirLegacy)) Directory.Delete(TestDirLegacy, true); } catch (Exception) { }
                Directory.CreateDirectory(TestDirLegacy);
                InventoryStore.OverrideDir = TestDirLegacy; SaveCenter.OverrideRoot = TestDirLegacy;
                ShopStorefrontManifest.SetLegacyFixturePagesForTest(false);
                ShopLegacyBoosterMigration.ResetForTest(); ShopEconomyConfig.ResetForTest(); Wallet.ResetForTest();
                BoosterInventoryStore.ResetForTest(); BoosterOpenLedger.ResetForTest(); OfflineShopLedger.ResetCountersForTest();
                ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOfferCountersForTest(); ShopTabPage.ResetGoldCountersForTest();
                ShopData.ResetRealShelfCacheForTest(); ShopData.ResetForTest();
                BoosterInventoryStore.EnsureLoaded();
                Inventories.Containers.Add(new ContainerItem(legacyExpId, legacyExpId), 1);
                Inventories.Containers.Add(new ContainerItem(legacyLegId, legacyLegId), 1);
                Tr(BoosterInventoryStore.SaveContainers(), "OFFM-07 夹具：旧版两行库存（Expansion×1 · Legendary UM×1）写入隔离档");
                ShopLegacyBoosterMigration.ResetForTest();
                ShopData.ResetRealShelfCacheForTest(); ShopData.ResetForTest();
                Wallet.ResetForTest(); OfflineShopLedger.ResetCountersForTest(); ShopTabPage.ResetTradeStateForTest();
                BoosterOpenLedger.ResetForTest();

                if (mgr != null)
                {
                    host = ShopWindow.Create(mgr);
                    mgr.OpenWindow(host);
                    var pageL = host.PageOf(0);
                    Tr(pageL != null && pageL.IsRealOfferPage, "OFFM-07 前提：隔离档（旧库存 >0）生产增强包页打开");
                    C(ShopLegacyInventoryEntry.OwnedLegacyKindCount(), 2, "OFFM-07 前提：旧变体有库存种类 = 2（Expansion×1 · Legendary UM×1，旧库存确实 >0）");
                    C(ShopLegacyInventoryEntry.TotalLegacyOwned(), 2, "OFFM-07 前提：旧变体库存总包数 = 2");
                    if (pageL != null)
                    {
                        // ---- ③ 有旧库存也不挂载：组件/节点/文本/命中区全 0
                        Tr(pageL.LegacyInventoryEntryForTest == null && !pageL.LegacyInventoryEntryVisible && !pageL.LegacyInventoryExpanded, "OFFM-07 ★ 有旧库存也不挂载：入口组件 Find=null · Visible=false · Expanded=false");
                        Tr(ShopLegacyInventoryEntry.Find(pageL.transform) == null, "OFFM-07 ★ `ShopLegacyInventoryEntry.Find(pageRoot)` == null（页根没有入口组件）");
                        Tr(pageL.transform.Find(ShopLegacyInventoryEntry.RootName) == null, "OFFM-07 ★ 页根下没有 `" + ShopLegacyInventoryEntry.RootName + "` 节点");
                        string firstNode = null, firstText = null;
                        int legacyNodes = CountLegacyEntryNodes(host.transform, out firstNode);
                        C(legacyNodes, 0, "OFFM-07 ★★ 旧库存 >0 生产 Setup 后：整扇商店窗树里找不到 `Legacy Booster Inventory` / `Legacy Booster Offer` 前缀节点（折叠条/面板/行/命中件/红点 0 个；含 inactive；首命中=" + (firstNode ?? "<无>") + "）");
                        int legacyTexts = CountLegacyEntryTexts(host.transform, out firstText);
                        C(legacyTexts, 0, "OFFM-07 ★★ 旧库存 >0 生产 Setup 后：整扇商店窗里没有任何自设计入口文案（`" + ShopLegacyInventoryEntry.TitleZh + "` / `" + ShopLegacyInventoryEntry.TitleEn + "` / 副标题 / 旧存档说明 0 条；含 inactive；首命中=" + (firstText ?? "<无>") + "）");
                        Tr(pageL.LegacyInventoryToggleButtonForTest == null && pageL.LegacyInventoryOpenButtonForTest(legacyExpId) == null && pageL.LegacyInventoryOpenButtonForTest(legacyLegId) == null,
                           "OFFM-07 ★ 折叠条/各行「打开」命中件读口全 null（没有可被 PointerLayer.ButtonAt 命中的旧入口 WindowButton）");
                        var pl = PointerLayer.Instance;
                        Tr(pl != null && pageL.transform.childCount > 0, "OFFM-07 前提：PointerLayer.Instance 与页根子件在（用于旧位置命中区探针）");
                        if (pl != null && pageL.transform.childCount > 0)
                        {
                            var tr = ShopLegacyInventoryEntry.ToggleRectNow();
                            float tcx = (tr.x1 + tr.x2) * 0.5f, tcy = (tr.y1 + tr.y2) * 0.5f;
                            Vector2[] oldToggleDesign = new Vector2[]
                            {
                                new Vector2(tcx, tcy), new Vector2(tr.x1 + 4f, tcy), new Vector2(tr.x2 - 4f, tcy),
                                new Vector2(tcx, tr.y1 + 4f), new Vector2(tcx, tr.y2 - 4f), new Vector2(tr.x2 - 58f, tcy)
                            };
                            Transform refT = pageL.transform.GetChild(0);   // 与旧折叠条同一父级（页根）⇒ 设计 px 换算逐位同口径
                            int probed = 0, legacyHits = 0; string firstHitName = null;
                            for (int pi = 0; pi < oldToggleDesign.Length; pi++)
                            {
                                Vector2 ptr = MenuCheck.PointerFramePxFromDesign(oldToggleDesign[pi], refT);
                                var got = pl.ButtonAt(ptr.x, ptr.y);
                                probed++;
                                if (got != null && IsLegacyEntryNamed(got.transform)) { legacyHits++; if (firstHitName == null) firstHitName = got.name; }
                            }
                            C(probed, oldToggleDesign.Length, "OFFM-07 旧折叠条原位置（中心/四边内缩/原右侧文字区）探测点全部经 PointerLayer.ButtonAt 查过");
                            C(legacyHits, 0, "OFFM-07 ★ 旧折叠条原位置 ButtonAt 命中旧入口命中件 = 0（没有隐藏命中区/红点/吃点击层残留；首命中=" + (firstHitName ?? "<无>") + "）");
                        }
                        // ---- ④ 即使别处误调 Attach：生产门控直接返回 null、零新增节点/零日志/零库存改动
                        int nodesBefore = host.GetComponentsInChildren<Transform>(true).Length;
                        var direct = ShopLegacyInventoryEntry.Attach(host, pageL.transform, id => { });
                        Tr(direct == null, "OFFM-07 ★ 旧库存 >0 时直接调 `ShopLegacyInventoryEntry.Attach(...)` 也被生产门控拒绝：返回 null");
                        C(host.GetComponentsInChildren<Transform>(true).Length, nodesBefore, "OFFM-07 ★ 直接调 Attach 前后商店窗节点总数逐位不变（零新增节点）");
                        C(CountLegacyEntryNodes(host.transform, out firstNode), 0, "OFFM-07 ★ 直接调 Attach 后仍零 `Legacy Booster*` 节点（首命中=" + (firstNode ?? "<无>") + "）");
                        C(CountLegacyEntryTexts(host.transform, out firstText), 0, "OFFM-07 ★ 直接调 Attach 后仍零自设计入口文案（首命中=" + (firstText ?? "<无>") + "）");
                        Tr(ShopLegacyInventoryEntry.Find(pageL.transform) == null && pageL.LegacyInventoryEntryForTest == null && !pageL.LegacyInventoryEntryVisible, "OFFM-07 直接调 Attach 后页根仍无入口组件（Find=null · Visible=false）");

                        // ---- ⑤ 正常商店只剩原版 13 件货架：官方在售条目/格子照建，未自动开任何包
                        var offersAfter = ShopData.Offers(0);
                        Tr(offersAfter != null && offersAfter.Length == 13, "OFFM-07 ★ 正常商店货架仍为原版 13 件（旧库存不是在售货架条目、不混入货架）");
                        Tr(pageL.IsRealOfferPage && pageL.OfferCells > 0 && pageL.transform.Find("Packs Scroll View/Viewport/Content") != null,
                           "OFFM-07 ★ 官方增强包页照常：真实 Packs 页 · `Packs Scroll View/Viewport/Content` 在 · 格子照建（OfferCells=" + pageL.OfferCells + "）");
                        Tr(pageL.LastBoosterPack == null, "OFFM-07 ★ 打开生产商店没有自动开任何包（LastBoosterPack=null）");

                        // ---- ⑥ 旧库存数据原样保留：不删/不清零/不改写/不迁移、不扣钱
                        C(BoosterOpenOwned.OwnedCount(legacyExpId), 1, "OFFM-07 ★ 生产 Setup 后旧库存 Expansion 仍 = 1（内存原样保留，不删不清零）");
                        C(BoosterOpenOwned.OwnedCount(legacyLegId), 1, "OFFM-07 ★ 生产 Setup 后旧库存 Legendary UM 仍 = 1（内存原样保留，不删不清零）");
                        C(ShopTabPage.LegacyContainerOpens, 0, "OFFM-07 旧版入口开包计数 LegacyContainerOpens 仍 0（没有任何可见/隐藏入口触发开包）");
                        C(ShopTabPage.LegacyOpenRefusals, 0, "OFFM-07 旧版入口拒绝计数 LegacyOpenRefusals 仍 0");
                        Tr(ShopTabPage.LastLegacyOpenedId == null, "OFFM-07 LastLegacyOpenedId 仍 null（未开旧容器）");
                        C(ShopTabPage.RealContainerOpens, 0, "OFFM-07 打开商店页本身不冒充官方真实容器开包：RealContainerOpens 仍 0");
                        C(OfflineShopLedger.SuccessCount, 0, "OFFM-07 未发生在售购买：OfflineShopLedger.SuccessCount 仍 0");
                        C(Wallet.Of(goldKeyL), StartGold, "OFFM-07 ★ 旧库存保留不是扣款：钱包 gold 仍 " + StartGold + "（不扣钱）");
                        BoosterInventoryStore.ResetForTest();   // 清内存后从隔离档重载（真值以盘为准）
                        C(BoosterOpenOwned.OwnedCount(legacyExpId), 1, "OFFM-07 ★★ 重载盘后 Expansion 旧库存仍 = 1（未被改写/清零/迁移）");
                        C(BoosterOpenOwned.OwnedCount(legacyLegId), 1, "OFFM-07 ★★ 重载盘后 Legendary UM 旧库存仍 = 1（未被改写/清零/迁移）");
                        C(ShopLegacyInventoryEntry.OwnedLegacyKindCount(), 2, "OFFM-07 重载后旧变体有库存种类仍 = 2");
                        C(ShopLegacyInventoryEntry.TotalLegacyOwned(), 2, "OFFM-07 重载后旧变体库存总包数仍 = 2");
                    }
                }
            }

            // ======================================================== 八、🆕 会话455（2026-12-27）：官方在售 13 件 0 价包开窗 —— 阵营识别 / 卡背 / 卡包实物
            //   真机缺陷（Player DLL 59b98d55… · `_tmp_view/s455_run/SHOPCHK.log`）：官方货架点「基因窃取者教团」0 价 → 开包窗整屏白底只剩 toast/等级条；
            //   日志 `CardArt.CardBack(null)` / `CardArt.CardBackSdf(null)` 5 格全缺、卡包实物退回 `Booster Pack Standard`（armyText=所有军队）。
            //   根因 = `BoosterPackOpenWindow.ArmyOfArt` 只认 4 个主图名；修复后 OFFM-08 对官方 13 件逐件断：offer/主图 → 阵营 → 默认卡背键/实体图/SDF/原版 prefab/armyText 词条。
            S("OFFM-08 官方在售 13 件卡包 → 开包窗阵营/卡背（会话455：原 ArmyOfArt 只认 4 主图 ⇒ 基因窃取者教团等 9 件落 null ⇒ CardBack(null)/白底无卡背）");
            {
                var shelf8 = ShopOfflineModShelf.Build();
                C(shelf8.Length, 13, "OFFM-08 前提：ShopOfflineModShelf.Build() 仍 13 件");
                // 独立字面量（⛔ 不从被测实现回读）：原版每阵营那棵 prefab 名（`BoosterPackAssets.PrefabNames` 实读）
                // + 该 prefab 根 MB 的 `boosterName`（`d:/2/新解包资源/assets_full/bundle_boosterpacks_assets_all` 逐份实读）。
                string[] wantPrefab8 =
                {
                    "Booster Pack Standard Space Marines Ultramarines", "Booster Pack Standard Orks Goff", "Booster Pack Standard Aeldari SaimHann",
                    "Booster Pack Standard Necrons Sautekh", "Booster Pack Standard Chaos SM Black Legion", "Booster Pack Standard Tyranids Leviathan",
                    "Booster Pack Standard TauEmpire", "Booster Pack Standard Sororitas", "Booster Pack Standard Genestealers",
                    "Booster Pack Standard Astra Militarum", "Booster Pack Standard Space Marines Dark Angels", "Booster Pack Standard Emperors Children",
                    "Booster Pack Standard Space Marines Space Wolves"
                };
                string[] wantTerm8 =
                {
                    "Armies/Ultramarines", "Armies/Goff_short", "Armies/SaimHann", "Armies/Sautekh_short", "Armies/BlackLegion", "Armies/Leviathan",
                    "Armies/TauEmpire", "Armies/Sororitas", "Armies/Genestealers", "Armies/AstraMilitarum", "Armies/DarkAngels",
                    "Armies/Ultramarines",   // ⚠️ 原版数据如此：`Booster Pack Standard Emperors Children` 的 MB 7447211790840611573 boosterName=Armies/Ultramarines（照原版）
                    "Armies/SpaceWolves"
                };
                // 独立字面量（⛔ 不从被测实现回读）：原版 13 棵在售 prefab 的 `openBoosterPack` → cue 名（assetripper guid 解析实读，会话457）。
                string[] wantCue8 =
                {
                    "Booster Open Ultramarines", "Booster Open Orks", "Booster Open SaimHann", "Booster Open Sautekh",
                    "Booster Open BlackLegion", "Booster Open Tyranid", "Booster Open Tau", "Booster Open Sororitas",
                    "Booster Open Tyranid", "Booster Open AstraMilitarum", "Booster Open Ultramarines",
                    "Booster Open Emperors Children", "Booster Open Space Wolves"
                };
                int artArmy8 = 0, offerArmy8 = 0, cbKey8 = 0, cbTex8 = 0, cbSdf8 = 0, prefab8 = 0, term8 = 0, termLoc8 = 0, cue8 = 0;
                for (int i = 0; i < shelf8.Length && i < ArmyKeys.Length; i++)
                {
                    var o = shelf8[i];
                    string tag = "OFFM-08 [" + i + " " + ArmyKeys[i] + "] ";
                    string byArt = BoosterPackOpenWindow.ArmyOfArt(o.Art);
                    string byOffer = BoosterPackOpenWindow.ArmyOfOffer(o);
                    if (byArt == ArmyKeys[i]) artArmy8++;
                    if (byOffer == ArmyKeys[i]) offerArmy8++;
                    C(byArt, ArmyKeys[i], tag + "ArmyOfArt(`" + o.Art + "`) = 官方该件阵营");
                    C(byOffer, ArmyKeys[i], tag + "ArmyOfOffer(offer) = ContainerArmy(CardArmy " + o.ContainerArmy + ") 权威枚举名");
                    string cbKey = CardbackTable.DefaultFor(ArmyKeys[i]);
                    bool cbKeyOk = !string.IsNullOrEmpty(cbKey) && CardbackTable.Find(cbKey) != null;
                    if (cbKeyOk) cbKey8++;
                    Tr(cbKeyOk, tag + "CardbackTable.DefaultFor = `" + (cbKey ?? "<null>") + "`（Cardbacks.json defaults 命中）");
                    var cbTex = CardArt.CardBack(ArmyKeys[i]);       // 正式查图口；原 bug 走的是 CardBack(null) ⇒ null
                    var cbSdf = CardArt.CardBackSdf(ArmyKeys[i]);    // 原 bug 走的是 CardBackSdf(null) ⇒ null
                    if (cbTex != null) cbTex8++;
                    if (cbSdf != null) cbSdf8++;
                    Tr(cbTex != null, tag + "CardArt.CardBack(\"" + ArmyKeys[i] + "\") 非空（实得 " + (cbTex != null ? cbTex.name : "<null>") + "）");
                    Tr(cbSdf != null, tag + "CardArt.CardBackSdf(\"" + ArmyKeys[i] + "\") 非空（实得 " + (cbSdf != null ? cbSdf.name : "<null>") + "）");
                    string pf; bool hasPf = BoosterPackAssets.TryGetPrefabForArmy(byOffer, out pf) && pf == wantPrefab8[i];
                    if (hasPf) prefab8++;
                    Tr(hasPf, tag + "卡包实物 prefab = `" + wantPrefab8[i] + "`（实得 `" + (pf ?? "<null>") + "`）");
                    string term = BoosterPackOpenWindow.BoosterTermOf(byOffer);
                    if (term == wantTerm8[i]) term8++;
                    C(term, wantTerm8[i], tag + "armyText 词条键 = 该原版 prefab MB 的 boosterName");
                    bool locOk = Loc.HasAnyTerm(term) && !string.IsNullOrEmpty(Loc.T(term));
                    if (locOk) termLoc8++;
                    Tr(locOk, tag + "armyText 词条在官方表命中且非空：`" + term + "` → `" + Loc.T(term) + "`");
                    // 拆包 cue（会话457 补齐）：独立字面量 = 原版各 prefab `openBoosterPack` 实读的 cue 名（逐条见 WindowSounds.BoosterOpenCue 注释）；
                    // Genestealers 与 Leviathan 共用 `Booster Open Tyranid`；DarkAngels 共用 `Booster Open Ultramarines`；TauEmpire 走 `Booster Open Tau`（不是通用档 Standard）。
                    string cue = WindowSounds.BoosterOpenCue(byOffer);
                    if (cue == wantCue8[i]) cue8++;
                    Tr(cue == wantCue8[i], tag + "拆包 cue = `" + wantCue8[i] + "`（实得 `" + (cue ?? "<null>") + "`）");
                }
                C(artArmy8, 13, "OFFM-08 ★ 13/13 官方在售主图 → ArmyOfArt 非空且 = 该件原版 Armies/<Army> 键尾");
                C(offerArmy8, 13, "OFFM-08 ★ 13/13 offer → ArmyOfOffer = 原版 CardArmy 枚举名（ContainerArmy 10..130）");
                C(cbKey8, 13, "OFFM-08 ★ 13/13 Cardbacks.json defaults 有该阵营默认卡背键");
                C(cbTex8, 13, "OFFM-08 ★ 13/13 CardArt.CardBack(army) 取到实体图（不再出现 CardBack(null)）");
                C(cbSdf8, 13, "OFFM-08 ★ 13/13 CardArt.CardBackSdf(army) 取到掩码图（不再出现 CardBackSdf(null)）");
                C(prefab8, 13, "OFFM-08 ★ 13/13 卡包实物落到该阵营原版 prefab");
                C(term8, 13, "OFFM-08 ★ 13/13 armyText 词条键 = 该 prefab MB 的 boosterName（Goff/Sautekh 用 _short；EmperorsChildren 原版 prefab 实读 Armies/Ultramarines）");
                C(termLoc8, 13, "OFFM-08 ★ 13/13 armyText 词条在官方 13 语表命中且非空（不再回落「所有军队」）");
                C(cue8, 13, "OFFM-08 ★ 13/13 拆包 cue = 原版各 prefab `openBoosterPack` 实读名（会话457 补齐；Goff→Orks · Genestealers→Tyranid · DarkAngels→Ultramarines · TauEmpire→Tau · EmperorsChildren→自己）");
                C(WindowSounds.BoosterOpenCue(null), "Booster Open Standard", "OFFM-08 反向：阵营 null（全卡池）⇒ 拆包 cue 仍回落 Booster Open Standard");
                C(WindowSounds.BoosterOpenCue(""), "Booster Open Standard", "OFFM-08 反向：阵营空串 ⇒ Booster Open Standard");
                C(WindowSounds.BoosterOpenCue("UnknownArmy"), "Booster Open Standard", "OFFM-08 反向：未知阵营 ⇒ Booster Open Standard");
                C(BoosterPackOpenWindow.ArmyOfArt("40K_shop_offer_booster_generic"), null, "OFFM-08 反向：`_generic` 主图仍无阵营（null ⇒ 全卡池，不硬塞某个阵营）");
                C(BoosterPackOpenWindow.ArmyOfOffer(default(ShopOffer)), null, "OFFM-08 反向：default(ShopOffer)（ContainerArmy=0 · Art=null）⇒ Army=null（不抛、不硬塞阵营）");
                // 兼容 B98A5 的「槽 3 临时换 Leviathan 立绘 + ContainerId=null」非真实夹具：残留的 ContainerArmy 不得压过主图名。
                var fx8 = shelf8.Length > 3 ? shelf8[3] : default(ShopOffer);
                fx8.Art = "40K_shop_offer_booster_leviathan"; fx8.ContainerId = null;
                C(BoosterPackOpenWindow.ArmyOfOffer(fx8), "Leviathan", "OFFM-08 夹具兼容：ContainerId=null（非真实条）+ 残留 ContainerArmy=" + fx8.ContainerArmy + " + Art=_leviathan ⇒ 回落主图名 = Leviathan（B98A5 不被改红）");
            }

            S("小结：✓ " + _sink.Pass + " · ✗ " + _sink.Fail + "（OFFM：生产只1页签增强包 · 13件原版离线自设店外观 · 内嵌 shop_economy.json 开包模拟器价 " + ExpectedPrice + "/包=免费体验[🔶非官方/非经济] · 本地离线模拟不联网 不扣钱包/入库/买即开真五槽可无限重复/手动Open(n)/重载 · 可改配置注入正价与失效安全 · 旧购库存迁移 · 旧版已购卡包自设计可见入口已撤除[旧库存>0 亦零节点/零文案/零命中区 · 旧库存原样保留 · 生产门控恒关/无 Attach 调用]）");
        }
        finally
        {
            try { var pp = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterInfoPopup>() : null; if (pp != null) pp.Close(); } catch (Exception) { }
            try
            {
                if (host != null)
                {
                    try { var pk = host.Manager != null ? host.Manager.GetOpenWindow<BoosterPackOpenWindow>() : null; if (pk != null) pk.Close(); } catch (Exception) { }
                    try { host.Close(); } catch (Exception) { }
                    UnityEngine.Object.DestroyImmediate(host.gameObject);
                }
            }
            catch (Exception) { }
            try
            {
                InventoryStore.OverrideDir = prevInvDir; SaveCenter.OverrideRoot = prevRoot;
                try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
                try { if (Directory.Exists(TestDirMig)) Directory.Delete(TestDirMig, true); } catch (Exception) { }
                try { if (Directory.Exists(TestDirLegacy)) Directory.Delete(TestDirLegacy, true); } catch (Exception) { }
                BoosterInventoryStore.ResetForTest();
                OfflineShopLedger.ResetCountersForTest();
                ShopEconomyConfig.ResetForTest();
                ShopLegacyBoosterMigration.ResetForTest();
                ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOfferCountersForTest();
                Wallet.ResetForTest();
                // 还原进入本套件前的清单模式（批处理 = 旧样例夹具 4 条；Player 构建不会走到本方法）
                ShopStorefrontManifest.SetLegacyFixturePagesForTest(prevLegacy);
                ShopData.ResetRealShelfCacheForTest();
                ShopData.ResetForTest();
            }
            catch (Exception) { }
        }
    }

    // ============================================================ 🆕 2026-12-27 OFFM-07（用户裁定：旧版已购卡包自设计可见入口已从生产撤除）的只读树扫描
    //   判据只看「节点名 / Label 文本」，不改任何对象；含 inactive（折叠条/面板哪怕只是隐藏着也算残留）。
    //   节点名前缀：RootName `Legacy Booster Inventory` / Toggle / Overlay / RowNodePrefix `Legacy Booster Offer ` ⇒ 统一以 `Legacy Booster` 打头。
    static bool IsLegacyEntryNamed(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            string nm = p.name ?? "";
            if (nm.StartsWith("Legacy Booster", StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>整棵子树里名字带 `Legacy Booster` 前缀的节点数（含 inactive）；`firstHit` = 首个命中节点名。</summary>
    static int CountLegacyEntryNodes(Transform root, out string firstHit)
    {
        firstHit = null;
        if (root == null) return 0;
        int n = 0;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            if (t == null) continue;
            if (IsLegacyEntryNamed(t)) { if (n == 0) firstHit = t.name; n++; }
        }
        return n;
    }

    /// <summary>整棵子树里文本命中自设计入口文案（折叠条标题 / 面板标题 / 副标题 / 「旧存档中的已购物品」说明）的 Label 数（含 inactive）。</summary>
    static int CountLegacyEntryTexts(Transform root, out string firstHit)
    {
        firstHit = null;
        if (root == null) return 0;
        int n = 0;
        var labels = root.GetComponentsInChildren<Label>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            string s = labels[i] != null ? labels[i].Text : null;
            if (string.IsNullOrEmpty(s)) continue;
            bool hit = s.IndexOf(ShopLegacyInventoryEntry.TitleZh, StringComparison.Ordinal) >= 0
                    || s.IndexOf(ShopLegacyInventoryEntry.TitleEn, StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("旧存档中的已购物品", StringComparison.Ordinal) >= 0
                    || s.IndexOf("Owned in an older save", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("点击条目逐包打开", StringComparison.Ordinal) >= 0
                    || s.IndexOf("select a pack to open it", StringComparison.OrdinalIgnoreCase) >= 0;
            if (hit) { if (n == 0) firstHit = s; n++; }
        }
        return n;
    }
}
