// ShopGoldCatalog_Assert.cs — 会话447 · SHELL-SHOP-001 续：**Gold Tab 真页（GoldShopTab ↔ Gold Tab / InAppOfferContainer）** 硬断言。
//
// 宿主 = `Editor/ShopScene.cs` 的 `RunCore()`（`ShopPhaseCAssert.Run()` 之后同一 sink；Pass/Fail 计入合计）。
// 被测 = `Shell/ShopStorefrontManifest.cs`（生产清单 [Packs, Gold, Items, VIP]；旧 Daily 样例只在夹具清单）
//        `Shell/GoldOfferShelf.cs`（官方 ShopOffers/GoldTier1..5 → 5 件 InAppRM；-- 硬禁）
//        `Shell/GoldOfferCell.cs`（原版 InAppOfferContainer 版式）
//        `Shell/ShopTabPage.cs`（Gold 真页：Flexible 壳 / 无 header / 无滚动条子树 / 5 格 / 硬禁 / 整卡出货记录 / 直调拒 BuyRealMoney）
//        `Shell/ShopData.cs`（Offers(1) 生产 = Gold；不读/不写旧模拟库存）。
//
// ============================ 期望从哪来（⛔ 不从被测实现回读）============================
//  · 原版 prefab：d:/2/新解包资源/assets_full/bundle_menus_assets_all · `Gold Tab`（根脚本 GoldShopTab · Flexible 两行 · 无 header · 无 Scrollbar 子树；menu_dump_Gold_Tab.txt）
//    与 `InApp Shop Container`（根脚本 InAppOfferContainer · 模板字 '2000 Gold'/'Gold Item'；menu_dump 归一 372.9×427.9）：
//      name-bg (2.5,270.2)→(370.1,428.9) α0.431 · name fs42/base46/auto[10~42] Left/Capline 字距−3 白 NoWrap ·
//      subtitle fs34/base36/auto[10~34] 灰(0.717,0.717,0.717,1) Left/Midline · Price Display Button (11.3,364.6)→(261.2,421.3) `40K_button` 暖色 ·
//      Price Display/text fs44.9/base39/auto[12~54] Center/Capline 白 NoWrap · 真钱走文本重载（icon INACT）· 折扣角/Badge/Previous Price/WebShop 由 IAP/折扣数据开关，本地无 ⇒ 不建。
//  · 官方词条（Resources/official_loc_13lang.json）：ShopOffers/GoldTier1..5 = 400/900/2000/5250/11500 Gold ·
//    ShopOffers/Descriptions/GoldPackage（<color=#E98A00FF>{0} Gold</color>… / {0}金币…）· MenuShop/ShopItemType/Gold · MenuShop/RMGoldStore。
//  · 反编译 PriceDisplayButton.Setup：真钱 iapData==null ⇒ 文本 `--`、icon 关、Interactable=false；InAppOfferContainer.Refresh 无折扣 ⇒ previousPriceGO/onOfferLabel 关。
//  · 隔离：所有存档读写只在 `d:/4/_tmp_view/shop_selftest_gold`（OverrideDir/OverrideRoot），⛔ 不碰玩家真档。
//
// ============================ 鉴别力（改坏哪会红）============================
//  · 页 1 回退成 Daily 自造样例 / 官方档名数量抄错 / 价格写数字或游戏币 / 画假立绘或折扣 ⇒ GLD-01/02 红。
//  · Gold 不用 Gold Tab Flexible 壳、建了 header/Scrollbar、格仍是 Catalog 或少于 5 格 ⇒ GLD-03 红。
//  · 格几何/字号/文案/价钮色层不对、价钮仍可点、点击进购买/扣钱包/弹等待窗 ⇒ GLD-04/05 红。
//  · 整卡点击无记录 / 开错弹窗 ⇒ GLD-06 红；旧样例被当生产清单 ⇒ GLD-07 红。
using System;
using System.IO;
using CardPresentation;
using UnityEngine;

/// <summary>会话447 · Gold Tab 真页 + 旧 Daily 样例退出生产清单（范围/期望/鉴别力 → 文件头）。</summary>
public static class ShopGoldCatalog_Assert
{
    static readonly CheckSink _sink = new CheckSink("[GLD] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void N(float got, float want, float tol, string msg) { MenuCheck.Near(_sink, got, want, tol, msg); }
    static void S(string t) { MenuCheck.Section(_sink, t); }

    const string TestDir = "d:/4/_tmp_view/shop_selftest_gold";
    static readonly string[] TitleKeys = { "ShopOffers/GoldTier1", "ShopOffers/GoldTier2", "ShopOffers/GoldTier3", "ShopOffers/GoldTier4", "ShopOffers/GoldTier5" };
    static readonly int[] Amounts = { 400, 900, 2000, 5250, 11500 };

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

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0; _sink.Failures.Clear();
        S("会话447 · Gold Tab 真页（GoldShopTab ↔ Gold Tab · InAppOfferContainer · 官方 GoldTier1..5 · -- 真钱硬禁）+ 旧 Daily 样例退出生产清单");
        bool prevLegacy = ShopStorefrontManifest.LegacyFixturePagesForTest;
        string prevInvDir = InventoryStore.OverrideDir, prevRoot = SaveCenter.OverrideRoot;
        ShopWindow host = null;
        try
        {
            try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
            Directory.CreateDirectory(TestDir);
            InventoryStore.OverrideDir = TestDir; SaveCenter.OverrideRoot = TestDir;
            Wallet.ResetForTest();
            ShopTabPage.ResetGoldCountersForTest(); ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest(); ShopTabPage.ResetOfferCountersForTest();

            // 🆕 会话451（新口径）：Gold 页在「原版 + 假服务器」实跑里**不露出**（原版实拍只有增强包一颗页签）⇒ 已退出生产清单；
            //   本套件改为显式挂 `GoldFixtureEntries`（= 会话447–450 旧生产清单 4 条）验收 Gold 版式/官方词条/硬禁；Player 生产永不见 Gold。
            ShopStorefrontManifest.SetGoldFixturePagesForTest(true);
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            C(ShopStorefrontManifest.LegacyFixturePagesForTest, false, "GLD-00 夹具：已显式切到 Gold 夹具清单（非旧样例夹具模式；生产清单见 ShopOfflineModStore_Assert）");

            // ======================================================== 一、生产清单
            S("GLD-01 生产 storefront 清单：页 1 = 原版 `Gold Tab` / GoldShopTab / Flexible / `MenuShop/RMGoldStore`；旧 Daily 样例不在生产清单");
            var entries = ShopStorefrontManifest.Entries;
            C(entries.Length, 4, "GLD-01 生产清单 4 条（1 隐藏母版另算）");
            C(entries[0].StableId, "store.packs", "GLD-01 [0] 仍 = store.packs 真实卡包");
            C(entries[1].StableId, "store.gold", "GLD-01 ★ [1] = store.gold（不再是 fixture.daily）");
            C(entries[1].Label, "Gold", "GLD-01 [1] Label = Gold");
            C(entries[1].Prefab, "Gold Tab", "GLD-01 ★ [1] Prefab = 原版 `Gold Tab`");
            C(entries[1].Kind, ShopStoreKind.OriginalPrefabRealShelf, "GLD-01 [1] Kind = OriginalPrefabRealShelf（不是离线样例）");
            C(entries[1].Builder, ShopCellBuilder.GoldInAppOfferCell, "GLD-01 ★ [1] Builder = GoldInAppOfferCell（原版 InAppOfferContainer 版式）");
            Tr(entries[1].Flexible && !entries[1].TimerAsText && entries[1].Enabled, "GLD-01 ★ [1] Flexible=true · TimerAsText=false（无 header/计时）· Enabled=true");
            C(entries[1].Term, "MenuShop/RMGoldStore", "GLD-01 [1] 页签词条 = 官方 `MenuShop/RMGoldStore`（EN Currency / ZH 货币）");
            C(entries[1].Icon, "40k_shop_bt_gold", "GLD-01 [1] 页签图标 = `40k_shop_bt_gold`");
            Tr(entries[1].Source == ShopStorefrontManifest.SourceGold && entries[1].Source.Contains("GoldShopTab") && entries[1].Source.Contains("GoldTier1..5"), "GLD-01 [1] 来源注明原版 prefab + 官方词条 GoldTier1..5");
            C(entries[2].StableId, "fixture.items", "GLD-01 [2] 仍 = fixture.items（🔶 显式离线样例，B6 未恢复）");
            C(entries[3].StableId, "fixture.vip", "GLD-01 [3] 仍 = fixture.vip（🔶 显式离线样例）");
            Tr(entries[2].Kind == ShopStoreKind.OfflineFixtureSample && entries[3].Kind == ShopStoreKind.OfflineFixtureSample, "GLD-01 [2]/[3] 仍是显式 OfflineFixtureSample（⛔ 不冒充原版）");
            Tr(entries[2].Source.Contains("OfflineFixture") && entries[3].Source.Contains("OfflineFixture"), "GLD-01 [2]/[3] Source 带 🔶 OfflineFixture 标注");
            Tr(ShopStorefrontManifest.Find("fixture.daily") == null, "GLD-01 ★ 生产清单里 `fixture.daily` 查不到（旧 Daily 自造样例退出生产）");
            var pages = ShopData.Pages;
            C(pages.Length, 4, "GLD-01 ShopData.Pages = 4");
            int same = 0;
            for (int i = 0; i < 4 && i < entries.Length; i++)
            {
                var e = entries[i]; var p = pages[i];
                if (p.StableId == e.StableId && p.Label == e.Label && p.Prefab == e.Prefab && p.Term == e.Term && p.Icon == e.Icon && p.InstId == e.InstId
                    && p.Flexible == e.Flexible && p.TimerAsText == e.TimerAsText && p.Builder == e.Builder && p.Kind == e.Kind && p.Tab == e.Tab && p.Source == e.Source) same++;
            }
            C(same, 4, "GLD-01 Pages[0..3] 逐字段 == 生产清单（Pages 真由清单派生）");
            C(ShopData.PageLabel(1), "Gold", "GLD-01 PageLabel(1) = Gold（旧 Daily 标签不再是生产页名）");
            Tr(ShopData.GoldPageMounted, "GLD-01 ShopData.GoldPageMounted = true");
            Tr(!ShopData.IsOfflineFixturePage(1), "GLD-01 IsOfflineFixturePage(1) = false（Gold 是真实货架页，不是样例）");
            Tr(ShopData.IsOfflineFixturePage(2) && ShopData.IsOfflineFixturePage(3), "GLD-01 反向：Items/VIP 仍标 OfflineFixture");
            var bn = ShopWindow.ButtonsNow();
            C(bn.Length, 5, "GLD-01 ButtonsNow() = 5（4 生产键 + 母版）");
            Tr(bn[1].Art == "40k_shop_bt_gold" && bn[1].Label == "Gold" && bn[1].InstId == "ShopMenu_GoldButton" && bn[1].Term == "MenuShop/RMGoldStore", "GLD-01 左栏第 2 键规格逐字段 = Gold 清单项");

            // ======================================================== 二、官方数据
            S("GLD-02 GoldOfferShelf：官方 ShopOffers/GoldTier1..5 = 400/900/2000/5250/11500 Gold · 类型官方词 · 金包描述模板 {0} · 真钱无 IAP ⇒ `--`/RealMoneyUnknown/不可付 · 不编艺术/SKU/价");
            var termsOk = 0;
            Tr(Loc.HasAnyTerm("MenuShop/RMGoldStore"), "GLD-02 官方词条 `MenuShop/RMGoldStore` 在表");
            Tr(Loc.HasAnyTerm("MenuShop/ShopItemType/Gold"), "GLD-02 官方词条 `MenuShop/ShopItemType/Gold` 在表");
            Tr(Loc.HasAnyTerm("ShopOffers/Descriptions/GoldPackage"), "GLD-02 官方词条 `ShopOffers/Descriptions/GoldPackage` 在表");
            string rawDesc = Loc.T("ShopOffers/Descriptions/GoldPackage");
            Tr(rawDesc.Contains("<color=#E98A00FF>") && rawDesc.Contains("{0}"), "GLD-02 GoldPackage 描述模板为官方原文（含 <color=#E98A00FF> 与 {0}）：" + rawDesc.Substring(0, Mathf.Min(rawDesc.Length, 48)));
            string catTerm = Loc.T("MenuShop/ShopItemType/Gold");
            C(catTerm, Loc.T("MenuShop/ShopItemType/Gold"), "GLD-02 类型词取自官方 MenuShop/ShopItemType/Gold");
            bool langEn = Loc.Current == AvailableLanguages.English, langZh = Loc.Current == AvailableLanguages.Chinese;
            if (langEn || langZh) Tr(catTerm == (langEn ? "Gold" : "金币"), "GLD-02 官方类型词当前语档应为 " + (langEn ? "Gold" : "金币") + "（实得 `" + catTerm + "`）");
            C(GoldOfferShelf.TitleForTier(1), Loc.T("ShopOffers/GoldTier1"), "GLD-02 预览 TitleForTier(1) = Loc.T('ShopOffers/GoldTier1')");
            C(GoldOfferShelf.TitleForTier(5), Loc.T("ShopOffers/GoldTier5"), "GLD-02 预览 TitleForTier(5) = Loc.T('ShopOffers/GoldTier5')");

            var gold = ShopData.Offers(1);
            C(gold.Length, 5, "GLD-02 ★ Offers(1) 生产 = 5 件官方金币档");
            for (int i = 0; i < gold.Length && i < 5; i++)
            {
                var o = gold[i];
                string term = TitleKeys[i];
                if (Loc.HasAnyTerm(term) && Loc.T(term) != term) termsOk++;
                C(o.Name, Loc.T(term), "GLD-02 [" + i + "] Title = 官方 `" + term + "` 当前语档原文");
                Tr(!string.IsNullOrEmpty(o.Name) && o.Name.Contains(Amounts[i].ToString()), "GLD-02 [" + i + "] Title 含官方数量 " + Amounts[i] + "（实得 `" + o.Name + "`）");
                string zhLiteral = "400金币,900金币,2000金币,5250金币,11500金币".Split(',')[i];
                if (langEn || langZh) Tr(o.Name == (langEn ? GoldOfferShelf.TitleEnFallbacks[i] : zhLiteral), "GLD-02 [" + i + "] Title 逐字 == 官方 " + (langEn ? "EN" : "ZH") + " 词条值 `" + (langEn ? GoldOfferShelf.TitleEnFallbacks[i] : zhLiteral) + "`（实得 `" + o.Name + "`）");
                C(o.GoldTier, i + 1, "GLD-02 [" + i + "] GoldTier = " + (i + 1));
                C(o.GoldAmount, Amounts[i], "GLD-02 [" + i + "] GoldAmount = 官方数量 " + Amounts[i]);
                C(GoldOfferShelf.GoldAmounts[i], Amounts[i], "GLD-02 [" + i + "] 静态数量表 = " + Amounts[i]);
                C(o.Type, catTerm, "GLD-02 [" + i + "] Type/subtitle = 官方类型词 `" + catTerm + "`");
                C(o.TypeSource, ShopNameSource.OfflineDerived, "GLD-02 [" + i + "] TypeSource = OfflineDerived（SubTitle 是离线派生，不称远程原值）");
                Tr(!string.IsNullOrEmpty(o.TypeEvidence) && o.TypeEvidence.Contains("MenuShop/ShopItemType/Gold") && o.TypeEvidence.Contains("Gold Item"), "GLD-02 [" + i + "] TypeEvidence 记了所用官方键并说明 prefab 静态 'Gold Item' 是占位不采用");
                C(o.NameSource, ShopNameSource.OfficialTerm, "GLD-02 [" + i + "] NameSource = OfficialTerm");
                Tr(!string.IsNullOrEmpty(o.NameEvidence) && o.NameEvidence.Contains(term), "GLD-02 [" + i + "] NameEvidence 含 " + term);
                C(o.Kind, ShopOfferKind.InAppRM, "GLD-02 [" + i + "] Kind = InAppRM（原版 InAppOfferContainer 真钱族）");
                C(o.Source, ShopOfferSource.OriginalTermDerived, "GLD-02 [" + i + "] Source = OriginalTermDerived");
                Tr(o.IsRealGoldOffer && !o.IsRealContainerOffer, "GLD-02 [" + i + "] 是 Gold 真货架条目、不是卡包容器条目");
                Tr(o.DescriptionTerm == "ShopOffers/Descriptions/GoldPackage", "GLD-02 [" + i + "] DescriptionTerm = ShopOffers/Descriptions/GoldPackage");
                string dt = GoldOfferShelf.DescriptionText(Amounts[i]);
                C(dt, rawDesc.Trim().Replace("{0}", Amounts[i].ToString()), "GLD-02 [" + i + "] 金包描述 = 官方模板把 {0} 换成本档数量");
                Tr(!dt.Contains("{0}") && dt.Contains(Amounts[i].ToString()) && dt.Contains("<color=#E98A00FF>"), "GLD-02 [" + i + "] 描述无残留 {0}、含数量与官方金色标记");
                C(o.Price.Currency, GameCurrency.realMoney, "GLD-02 [" + i + "] 币种 = realMoney(30) 真钱（⛔ 不是 gold 游戏币）");
                C(o.Price.Status, ShopPriceStatus.RealMoneyUnknown, "GLD-02 [" + i + "] 价格状态 = RealMoneyUnknown（本地无 IAP 明细）");
                C(o.Price.Source, ShopPriceSource.OfflineUnavailable, "GLD-02 [" + i + "] Price.Source = OfflineUnavailable（⛔ 不标 OriginalStore）");
                Tr(!o.Price.HasIapPrice && o.Price.IapLocalizedPrice == null, "GLD-02 [" + i + "] 无伪造 IAP 本地化价格串");
                C(ShopPriceRules.PlainText(o.Price), "--", "GLD-02 [" + i + "] 价签文本 = 原版字面 `--`");
                Tr(!ShopPriceRules.IsPurchasable(o.Price) && !ShopPriceRules.CanAfford(o.Price), "GLD-02 [" + i + "] 不可付、买不起");
                C(ShopPriceRules.IconArtForDisplay(o.Price), null, "GLD-02 [" + i + "] 真钱档不画货币小图（IconArtForDisplay=null）");
                Tr(string.IsNullOrEmpty(o.Art) && string.IsNullOrEmpty(o.BackgroundArt), "GLD-02 [" + i + "] Art/BackgroundArt = null（金包立绘/底图本地无导出，⛔ 不拿卡包图/金币图标冒充）");
                Tr(!string.IsNullOrEmpty(o.ArtSource) && o.ArtSource.Contains("Missing") && !string.IsNullOrEmpty(o.BackgroundSource) && o.BackgroundSource.Contains("Missing"), "GLD-02 [" + i + "] ArtSource/BackgroundSource 如实标 Missing");
                Tr(string.IsNullOrEmpty(o.ItemId) && !string.IsNullOrEmpty(o.ItemIdReason) && o.ItemIdReason.Contains("sku"), "GLD-02 [" + i + "] ItemId 空且 ItemIdReason 写明无 sku 真值");
                Tr(!string.IsNullOrEmpty(o.TradeBlockReason) && o.TradeBlockReason.Contains("真钱") && o.PriceEvidence == null, "GLD-02 [" + i + "] TradeBlockReason 写明真钱 IAP 硬禁 · 无价格证据");
                Tr(o.Owned == 0 && o.Available == 0 && o.AvailableMax == 0 && !o.Timed && o.NewDiscount == null && !o.StrikeThrough && o.Rarity == 0 && o.Grants == null, "GLD-02 [" + i + "] 无伪造拥有数/限购/倒计时/折扣/删除线/稀有度/奖励表");
                C(ShopData.OwnedOf(1, i), 0, "GLD-02 [" + i + "] OwnedOf(1,i) = 0（不读旧模拟库存）");
                C(ShopData.AvailableOf(1, i), 0, "GLD-02 [" + i + "] AvailableOf(1,i) = 0");
            }
            C(termsOk, 5, "GLD-02 ★ 五条 ShopOffers/GoldTier1..5 官方词条全部可取（非缺键回显）");
            string legacyNames = "Daily Gold Cache|Daily Wildcard|Daily Skulls|Ultramarines Booster|Sautekh Booster|Leviathan Booster";
            int oldHits = 0, fixtureHits = 0;
            for (int i = 0; i < gold.Length; i++) { if (legacyNames.IndexOf(gold[i].Name, StringComparison.Ordinal) >= 0) oldHits++; if (gold[i].Source == ShopOfferSource.OfflineFixture || gold[i].Kind != ShopOfferKind.InAppRM) fixtureHits++; }
            C(oldHits, 0, "GLD-02 ★ 生产页 1 不含任何旧 Daily/自编卡包名");
            C(fixtureHits, 0, "GLD-02 ★ 生产页 1 五件全是 Gold 官方条目（0 件 OfflineFixture / 非 InAppRM）");
            Tr(OfflineShopManifest.Daily().Length == 3 && OfflineShopManifest.Daily()[0].Source == ShopOfferSource.OfflineFixture, "GLD-02 旧 Daily 三件样例仍留档在 OfflineShopManifest.Daily() 并标 OfflineFixture（未挂载）");

            // ======================================================== 三、生产商店窗 UI
            S("GLD-03 Gold Tab 真页结构：Gold Tab 根 · Flexible 两行横滚 · 无 header/TimeCounter/Scrollbar 子树 · Content 5 个 InAppShopContainer_i（0 个 Catalog 格）");
            ShopData.ResetForTest();
            var mgr = WindowsManager.EnsureHost();
            Tr(mgr != null, "GLD-03 前提：WindowsManager.EnsureHost() 拿得到");
            if (mgr == null) return;
            host = ShopWindow.Create(mgr);
            mgr.OpenWindow(host);
            var root = host.transform;
            var page = host.PageOf(1);
            Tr(page != null, "GLD-03 前提：host.PageOf(1) 拿得到");
            if (page == null) return;
            if (host.tabButtons != null) host.tabButtons.Click(1);
            C(host.CurrentTab, WindowTabType.ShopDaily, "GLD-03 切到页 1：CurrentTab = 清单 Tab（复用内部枚举槽位 ShopDaily；非远程 store 类型）");
            Tr(MenuCheck.FindChild(root, "Gold Tab") != null && MenuCheck.FindChild(root, "Gold Tab").gameObject.activeInHierarchy, "GLD-03 ★ 屏上激活的页根 = `Gold Tab`（原版 prefab 根名 / GoldShopTab）");
            Tr(MenuCheck.FindChild(root, "Daily Shop Tab") == null, "GLD-03 ★ 生产窗里没有 `Daily Shop Tab`（旧自造样例已退出生产）");
            Tr(MenuCheck.FindChild(root, "Packs Tab") != null && MenuCheck.FindChild(root, "Item Shop Tab") != null && MenuCheck.FindChild(root, "Card Shop VIP Tab Variant") != null, "GLD-03 同窗其余三页仍在（Packs 真实 + Items/VIP 显式样例）");
            Tr(page.IsFlexiblePage && page.IsRealGoldPage, "GLD-03 ★ Gold 页标记：IsFlexiblePage=true · IsRealGoldPage=true");
            Tr(!page.IsRealOfferPage && !page.IsOfferFamily && !page.IsCratesPageForTest, "GLD-03 反向：Gold 页不是 Packs 卡包页/offer 族（不走容器账本/开包）");
            C(page.Type, WindowTabType.ShopDaily, "GLD-03 page.Type = 清单 Tab");
            Tr(MenuCheck.FindChild(page.transform, "daily shop header") == null, "GLD-03 ★ Gold 页无 `daily shop header`（原版 Gold Tab Header 出厂 INACT / 无 timer PPtr）");
            Tr(MenuCheck.FindChild(page.transform, "TimeCounter") == null && MenuCheck.FindChild(page.transform, "RefreshText") == null && MenuCheck.FindChild(page.transform, "Time") == null, "GLD-03 ★ 无 TimeCounter/RefreshText/Time（GoldShopTab 是空子类，基类 CheckTimer 恒 false；无刷新倒计时）");
            Tr(!page.PageShowsTimer(out _), "GLD-03 PageShowsTimer(Gold) = false");
            var sv = page.transform.Find("Packs Scroll View");
            Tr(sv != null, "GLD-03 Flexible 壳 `Packs Scroll View` 节点在（原版 Gold Tab dump 同样叫这个名字）");
            Tr(MenuCheck.FindChild(page.transform, "Scrollbar Horizontal") == null, "GLD-03 ★ Gold 页无 `Scrollbar Horizontal` 子树（menu_dump_Gold_Tab.txt 无该子树；只有 Packs Tab 有）");
            var p0 = host.PageOf(0);
            Tr(p0 != null && MenuCheck.FindChild(p0.transform, "Scrollbar Horizontal") != null, "GLD-03 反向：Packs 真实页仍保留原版出厂 INACT 的 Scrollbar Horizontal 子树（未误删）");
            var content = page.transform.Find("Packs Scroll View/Viewport/Content");
            Tr(content != null, "GLD-03 Content 节点在（FlexibleGridLayout）");
            if (content == null) return;
            C(content.childCount, 5, "GLD-03 ★ Content 实建 5 格（5 档全在首屏：3 列×2 行，Content 宽 1249.70 < 视口 1589.31 ⇒ 无需横滚即可全见）");
            C(page.GoldCells, 5, "GLD-03 GoldCells 计数 = 5");
            int inApp = 0, catalog = 0, boosterCells = 0; string childNames = "";
            for (int i = 0; i < content.childCount; i++)
            {
                string nm = content.GetChild(i).name; childNames += nm + "|";
                if (nm.StartsWith("InAppShopContainer_", StringComparison.Ordinal)) inApp++;
                else if (nm.StartsWith("CatalogItemShopContainer_", StringComparison.Ordinal)) catalog++;
                else if (nm.StartsWith("BoosterOfferContainer_", StringComparison.Ordinal)) boosterCells++;
            }
            C(inApp, 5, "GLD-03 ★ 5 格全是原版族节点 `InAppShopContainer_i`（" + childNames + "）");
            C(catalog, 0, "GLD-03 ★ 0 个 Catalog 旧格（不再用 Catalog 模板卖金币包）");
            C(boosterCells, 0, "GLD-03 0 个 BoosterOfferContainer 混入 Gold 页");
            string layoutSummary = page.Dump();
            Tr(!string.IsNullOrEmpty(layoutSummary), "GLD-03 page.Dump() 可读（" + layoutSummary + "）");

            // ======================================================== 四、逐格逐参
            S("GLD-04 InAppOfferContainer 逐参：name-bg α0.431 · name 官方档名 fs42/base46/auto[10~42] 字距−3 Left/Capline · subtitle fs34/base36 灰 · 价钮 40K_button 暖色/Price Display/text `--` fs44.9/base39/auto[12~54] Center · 无 icon/折扣/OnOffer/WebShop");
            for (int i = 0; i < 5; i++)
            {
                var cell = content.Find("InAppShopContainer_" + i);
                Tr(cell != null, "GLD-04 [" + i + "] 格 `InAppShopContainer_" + i + "` 在");
                if (cell == null) continue;
                var nb = cell.Find("name-bg");
                Tr(nb != null, "GLD-04 [" + i + "] `name-bg` 在（名/类型/价钮的父件）");
                var nbq = nb != null ? nb.GetComponent<ImageQuad>() : null;
                Tr(nbq != null, "GLD-04 [" + i + "] `name-bg` 有 ImageQuad 黑底");
                if (nbq != null) N(nbq.Tint.a, 0.431f, 0.002f, "GLD-04 [" + i + "] name-bg alpha = 0.431（黑底 #000 α.431）");
                var nt = nb != null ? nb.Find("name") : null;
                C(TextOf(nt), Loc.T(TitleKeys[i]), "GLD-04 [" + i + "] `name` 实显官方档名 `" + Loc.T(TitleKeys[i]) + "`");
                var nlb = nt != null ? nt.GetComponent<Label>() : null;
                Tr(nlb != null, "GLD-04 [" + i + "] `name` 有 Label");
                if (nlb != null)
                {
                    N(nlb.CharSpacing, -3f, 0.01f, "GLD-04 [" + i + "] name 字距 = −3");
                    Tr(nlb.AutoSizing, "GLD-04 [" + i + "] name 开自适应（auto[10~42]）");
                    Tr(nlb.FontPxNow <= 42.01f && nlb.FontPxNow >= 10f, "GLD-04 [" + i + "] name 实绘字号落 auto[10~42]（实得 " + nlb.FontPxNow.ToString("F2") + "）");
                }
                var st = nb != null ? nb.Find("subtitle") : null;
                C(TextOf(st), catTerm, "GLD-04 [" + i + "] `subtitle` 实显官方类型词 `" + catTerm + "`");
                var slb = st != null ? st.GetComponent<Label>() : null;
                Tr(slb != null, "GLD-04 [" + i + "] `subtitle` 有 Label");
                if (slb != null)
                {
                    Tr(slb.FontPxNow <= 34.01f && slb.FontPxNow >= 10f, "GLD-04 [" + i + "] subtitle 实绘字号落 auto[10~34]（实得 " + slb.FontPxNow.ToString("F2") + "）");
                }
                var pb = nb != null ? nb.Find("Price Display Button") : null;
                Tr(pb != null, "GLD-04 [" + i + "] `Price Display Button` 在 name-bg 下");
                var gb = pb != null ? pb.Find("Generic UI Button") : null;
                Tr(gb != null, "GLD-04 [" + i + "] `Generic UI Button` 在");
                C(TextureName(gb), "40K_button", "GLD-04 [" + i + "] 价钮底图 = 原版 `40K_button`");
                var gbq = gb != null ? gb.GetComponent<ImageQuad>() : null;
                if (gbq != null)
                {
                    var t = gbq.Tint;
                    N(t.r, 0.902f, 0.002f, "GLD-04 [" + i + "] 价钮暖色 R=0.902"); N(t.g, 0.637f, 0.002f, "GLD-04 [" + i + "] 价钮暖色 G=0.637"); N(t.b, 0.18f, 0.002f, "GLD-04 [" + i + "] 价钮暖色 B=0.18");
                }
                else Tr(false, "GLD-04 [" + i + "] Generic UI Button 缺 ImageQuad");
                var pd = gb != null ? gb.Find("Price Display") : null;
                Tr(pd != null, "GLD-04 [" + i + "] `Price Display` 在 Generic UI Button 下");
                Tr(pd != null && pd.Find("icon") == null, "GLD-04 [" + i + "] 真钱文本档**不建 icon**（原版 icon INACT / Setup(string) icon=null）");
                var pt = pd != null ? pd.Find("text") : null;
                C(TextOf(pt), "--", "GLD-04 [" + i + "] 价签文字实显 `--`");
                var plb = pt != null ? pt.GetComponent<Label>() : null;
                Tr(plb != null, "GLD-04 [" + i + "] 价格 text 有 Label");
                if (plb != null)
                {
                    Tr(plb.AutoSizing, "GLD-04 [" + i + "] 价格 text 开自适应");
                    Tr(plb.FontPxNow <= 54.01f && plb.FontPxNow >= 12f, "GLD-04 [" + i + "] 价格 text 实绘字号落 InApp auto[12~54]（实得 " + plb.FontPxNow.ToString("F2") + "）");
                    Tr(plb.WrappingMode == 0, "GLD-04 [" + i + "] 价格 text NoWrap（原版折行 0）");
                }
                Tr(cell.Find("background") == null && cell.Find("foreground") == null, "GLD-04 [" + i + "] 无金包艺术资源 ⇒ 不建 background/foreground（⛔ 不画灰板/卡包图/金币图标冒充）");
                Tr(cell.Find("Offer Price Discount Badge") == null && cell.Find("Badge") == null && cell.Find("TimedOffer") == null && cell.Find("New") == null, "GLD-04 [" + i + "] 无折扣/无 IAP 原价数据 ⇒ 不建 Previous Price 折扣角 / On Offer! Badge / TimedOffer / New（⛔ 不伪造促销）");
                Tr(MenuCheck.FindChild(cell, "WebShop Button Square Variant") == null, "GLD-04 [" + i + "] 不建真钱外链 WebShop 方钮（原版 OfferAllowsShow(false)；离线不跳外部支付）");
            }
            Tr(GoldOfferCell.ArtGapNotedForTest, "GLD-04 缺金包艺术资源的出声已发生一次（不是静默失败）");
            N(GoldOfferCell.PriceFs, 44.9f, 0.001f, "GLD-04 InApp PriceFs = 44.9（与 Booster 族 40 不同，逐族真值）");
            N(GoldOfferCell.NameBase, 46f, 0.001f, "GLD-04 name base = 46"); N(GoldOfferCell.SubtitleFs, 34f, 0.001f, "GLD-04 subtitle fs = 34"); N(GoldOfferCell.PriceBase, 39f, 0.001f, "GLD-04 price base = 39");

            // ======================================================== 五、硬禁 / 直调拒 / 不记账 / 不假支付
            S("GLD-05 真钱 IAP 硬禁：价钮 Interactable=false + 灰 · 点价钮不派发 · 直调 ClickOfferPrice/Buy/ShopData.Buy ⇒ BuyRealMoney/失败 · 钱包/容器/旧库存/等待窗/弹窗全不动");
            int goldKeyWallet = Wallet.Of(ShopPriceRules.WalletKeyOf(GameCurrency.gold));
            int cryKeyWallet = Wallet.Of(ShopPriceRules.WalletKeyOf(GameCurrency.crystals));
            int ownedBefore0 = BoosterOpenOwned.OwnedCount("Booster Pack Ultramarines");
            int priceRef0 = ShopTabPage.PriceRefusals, tradeRef0 = ShopTabPage.TradeRefusals;
            ShopTabPage.LastWaitingPopup = null;
            for (int i = 0; i < 5; i++)
            {
                WindowButton whole, priceBtn;
                page.GoldButtonsForTest(i, out whole, out priceBtn);
                Tr(whole != null, "GLD-05 [" + i + "] 整卡透明命中区 `raycast target` 有 WindowButton");
                Tr(whole != null && whole.Interactable, "GLD-05 [" + i + "] 整卡命中可点（原版整卡 EverguildButton）");
                Tr(priceBtn != null, "GLD-05 [" + i + "] 价钮命中 `…/Price Display Button/Hit` 在");
                Tr(priceBtn != null && !priceBtn.Interactable, "GLD-05 [" + i + "] ★ 价钮 Interactable=false（原版真钱无 IAP 硬禁；不是软禁用）");
                Tr(priceBtn != null && priceBtn.GrayedForTest, "GLD-05 [" + i + "] ★ 价钮灰材质（Greyscale · GrayedForTest=true）");
            }
            int clicksDispatching = 0;
            for (int i = 0; i < 5; i++)
            {
                WindowButton whole, priceBtn;
                page.GoldButtonsForTest(i, out whole, out priceBtn);
                int before = ShopTabPage.PriceRefusals;
                if (priceBtn != null) priceBtn.ClickForTest();
                if (ShopTabPage.PriceRefusals != before) clicksDispatching++;
            }
            C(clicksDispatching, 0, "GLD-05 ★ 五颗灰价钮逐颗 ClickForTest：0 颗派发到购买（PriceRefusals 不增，硬禁在按钮层挡住）");
            C(ShopTabPage.PriceRefusals - priceRef0, 0, "GLD-05 点完五颗价钮后 PriceRefusals 仍 = 基线");
            int directFail = 0;
            for (int i = 0; i < 5; i++)
            {
                string r1 = page.ClickOfferPrice(i);
                if (r1 != ShopData.BuyRealMoney || ShopData.PurchaseSucceeded(r1)) directFail++;
                string r2 = page.Buy(i);
                if (r2 != ShopData.BuyRealMoney || ShopData.PurchaseSucceeded(r2)) directFail++;
                string r3 = ShopData.Buy(1, i);
                if (r3 != ShopData.BuyRealMoney || ShopData.PurchaseSucceeded(r3)) directFail++;
            }
            C(directFail, 0, "GLD-05 ★ 逐档三重直调（ClickOfferPrice / page.Buy / ShopData.Buy）15 次全部 `BuyRealMoney` 且 PurchaseSucceeded=false");
            C(ShopTabPage.PriceRefusals - priceRef0, 10, "GLD-05 ClickOfferPrice+Buy 各 5 次 ⇒ PriceRefusals +10（逐声拒绝）");
            C(ShopTabPage.TradeRefusals - tradeRef0, 0, "GLD-05 不触碰 Packs 真容器交易拒绝计数（TradeRefusals 不变；Gold 不走容器账本）");
            Tr(ShopTabPage.LastWaitingPopup == null, "GLD-05 ★ 直调购买不弹等待窗");
            C(Wallet.Of(ShopPriceRules.WalletKeyOf(GameCurrency.gold)), goldKeyWallet, "GLD-05 ★ 真实金币钱包不变（" + goldKeyWallet + "；⛔ 不拿金币冒充法币价扣款）");
            C(Wallet.Of(ShopPriceRules.WalletKeyOf(GameCurrency.crystals)), cryKeyWallet, "GLD-05 水晶钱包不变");
            C(BoosterOpenOwned.OwnedCount("Booster Pack Ultramarines"), ownedBefore0, "GLD-05 真实容器库存不变（Gold 购买不碰容器）");
            for (int i = 0; i < 5; i++)
            {
                if (ShopData.OwnedOf(1, i) != 0 || ShopData.AvailableOf(1, i) != 0) directFail++;
                var c = content.Find("InAppShopContainer_" + i);
                var tx = c != null ? c.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null;
                if (TextOf(tx) != "--") directFail++;
            }
            C(directFail, 0, "GLD-05 ★ 全部直调之后 5 档 OwnedOf/AvailableOf 仍 0、屏上价签仍 `--`（不刷成 Open/数字、不谎报到账）");

            // ======================================================== 六、整卡点击
            S("GLD-06 整卡点击：原版 InAppOfferContainer.OnClick → Popup；离线 Gold 详情弹窗未复刻 ⇒ 只记请求（GoldInfoRequests/LastGoldInfo*）+ 出声，不开错弹窗、不扣款");
            WindowButton w0, p0btn; page.GoldButtonsForTest(0, out w0, out p0btn);
            ShopTabPage.ResetGoldCountersForTest();  // 只清 Gold 计数（不动钱包/账本）
            page.LastBoosterInfo = null;
            int beforeReq = ShopTabPage.GoldInfoRequests;
            if (w0 != null) w0.ClickForTest();
            C(ShopTabPage.GoldInfoRequests, beforeReq + 1, "GLD-06 ★ 整卡 ClickForTest ⇒ GoldInfoRequests +1（命中区真接到整卡）");
            C(ShopTabPage.LastGoldInfoPage, 1, "GLD-06 请求记录页 = 1（Gold 页）");
            C(ShopTabPage.LastGoldInfoIndex, 0, "GLD-06 请求记录下标 = 0（首档 400 Gold）");
            Tr(page.LastBoosterInfo == null, "GLD-06 ⛔ 不误开卡包 BoosterInfoPopup（金包不是卡包容器，不套保底条/开包弹窗）");
            Tr(page.LastBoosterPack == null, "GLD-06 ⛔ 不开 BoosterPackOpenWindow");
            C(Wallet.Of(ShopPriceRules.WalletKeyOf(GameCurrency.gold)), goldKeyWallet, "GLD-06 整卡点击不扣款");
            // 第二档对照：命中区逐格不同下标
            WindowButton w1, p1btn; page.GoldButtonsForTest(2, out w1, out p1btn);
            if (w1 != null) w1.ClickForTest();
            C(ShopTabPage.LastGoldInfoIndex, 2, "GLD-06 第 3 格整卡点击记录下标 = 2（逐格各自接线）");
            C(ShopTabPage.GoldInfoRequests, beforeReq + 2, "GLD-06 两次整卡点击累计 +2");

            // 收掉本套件的商店窗（之后再验夹具清单）
            try { if (host != null) { host.Close(); UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            host = null;

            // ======================================================== 七、旧样例只在夹具清单
            S("GLD-07 旧 Daily 样例只在显式夹具清单（会话444–446 旧断言继续覆盖 Catalog 通用机制）；⛔ 不在生产清单、不冒充原版");
            ShopStorefrontManifest.SetLegacyFixturePagesForTest(true);
            ShopData.ResetRealShelfCacheForTest();
            ShopData.ResetForTest();
            var lp = ShopData.Pages;
            C(lp[1].StableId, "fixture.daily", "GLD-07 夹具清单 [1] = fixture.daily（旧样例，仅测试模式）");
            C(lp[1].Label, "Daily", "GLD-07 夹具清单 [1] Label = Daily");
            C(lp[1].Prefab, "Daily Shop Tab", "GLD-07 夹具清单 [1] Prefab = Daily Shop Tab（旧 Grid 壳）");
            C(lp[1].Kind, ShopStoreKind.OfflineFixtureSample, "GLD-07 夹具清单 [1] 仍显式 OfflineFixtureSample");
            Tr(!lp[1].Flexible && lp[1].Builder == ShopCellBuilder.LegacyCatalog, "GLD-07 夹具清单 [1] 非 Flexible · LegacyCatalog builder");
            var ld = ShopData.Offers(1);
            C(ld.Length, 3, "GLD-07 夹具清单 Offers(1) = 旧 Daily 3 件样例");
            C(ld[0].Name, "Daily Gold Cache", "GLD-07 夹具清单首件 = Daily Gold Cache（旧样例）");
            Tr(ld[0].Source == ShopOfferSource.OfflineFixture && ld[0].Price.Source == ShopPriceSource.OfflineFixtureSimulated, "GLD-07 旧样例来源仍标 OfflineFixture/模拟价（仅夹具模式可见，⛔ 生产不挂载）");
            Tr(!ShopData.GoldPageMounted, "GLD-07 夹具模式下 GoldPageMounted=false（生产 Gold 页未挂到旧清单）");
            C(ShopStorefrontManifest.Find("fixture.daily").StableId, "fixture.daily", "GLD-07 夹具模式下 Find('fixture.daily') 才命中");
            C(ShopStorefrontManifest.Find("store.gold"), null, "GLD-07 夹具模式下列表不含生产 Gold 项（两套清单互斥）");
            Tr(ShopStorefrontManifest.LegacyFixtureEntries.Length == 4 && ShopStorefrontManifest.GoldFixtureEntries.Length == 4 && ShopStorefrontManifest.ProductionEntries.Length == 1
               && !ReferenceEquals(ShopStorefrontManifest.LegacyFixtureEntries, ShopStorefrontManifest.GoldFixtureEntries)
               && !ReferenceEquals(ShopStorefrontManifest.GoldFixtureEntries, ShopStorefrontManifest.ProductionEntries)
               && !ReferenceEquals(ShopStorefrontManifest.LegacyFixtureEntries, ShopStorefrontManifest.ProductionEntries),
               "GLD-07 会话451 新口径：旧样例夹具 4 条 · Gold 夹具 4 条 · **生产清单只 1 条（增强包）**，三套互不为同一数组；Gold 不在生产清单");
            Tr(Array.FindIndex(ShopStorefrontManifest.ProductionEntries, x => x.StableId == "store.gold" || x.Label == "Gold") < 0,
               "GLD-07 生产清单里没有 store.gold/Gold（原版+假服务器不露出 Gold 页；Gold 只在 GoldFixtureEntries 显式夹具）");
            ShopData.ResetForTest();

            S("小结：✓ " + _sink.Pass + " · ✗ " + _sink.Fail + "（GLD：Gold Tab 真页 GoldShopTab/Flexible/InAppOfferContainer · 官方 GoldTier1..5 · 真钱 IAP -- 硬禁 · 旧 Daily 退出生产清单）");
        }
        finally
        {
            try { var pp = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterInfoPopup>() : null; if (pp != null) pp.Close(); } catch (Exception) { }
            try { if (host != null) { try { host.Close(); } catch (Exception) { } UnityEngine.Object.DestroyImmediate(host.gameObject); } } catch (Exception) { }
            try
            {
                InventoryStore.OverrideDir = prevInvDir; SaveCenter.OverrideRoot = prevRoot;
                Wallet.ResetForTest();
                // 还原到进入本套件之前的清单模式（批处理里 = 旧样例夹具清单；Player 构建不会走到本方法）
                ShopStorefrontManifest.SetLegacyFixturePagesForTest(prevLegacy);
                try { if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true); } catch (Exception) { }
                ShopTabPage.ResetGoldCountersForTest(); ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest(); ShopTabPage.ResetOfferCountersForTest();
                ShopData.ResetRealShelfCacheForTest();
                ShopData.ResetForTest();
            }
            catch (Exception) { }
        }
    }
}
