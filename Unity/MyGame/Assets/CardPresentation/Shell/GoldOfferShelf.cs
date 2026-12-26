// GoldOfferShelf.cs — 会话447（SHELL-SHOP-001 续）：商店页 1 **原版 `Gold Tab`（`GoldShopTab`）金币包货架**的数据源。
//
// ============================ 原版判据（逐条带出处）============================
//  · 壳：`d:/2/新解包资源/assets_full/bundle_menus_assets_all/GameObject/Gold Tab.json` → 根脚本 `GoldShopTab`（空子类 : ShopTab）；
//    `menu_dump_Gold_Tab.txt`：根 0,0→1752.83×1009.06；子件只有一颗 `Packs Scroll View`（h=1 v=0 Elastic）+ `Viewport`(softness 0,0) + `Content`(FlexibleGridLayout)
//    + 出厂 INACT 的 `Header` / `Empty Collection Warning`；**没有** `Scrollbar Horizontal` 子树、没有 timer PPtr。参数与 Packs 同：itemSize 372.9×427.9 · gap(28,32) ·
//    pad L50/R25/T25/B0 · rows 2 · cols=ceil(n/2) · 小屏 ×1.05。→ `ShopTabPage` 的 Flexible 分支直接复用（`IsFlexiblePage`）。
//  · 格：`Gold Tab` 的报价在运行期由 `ShopTab.CreateOffers` 用 `ContainerBuilder<ShopItemContainer>.MakeContainer(offer, mountPoint)` 建；具体用哪颗 prefab 由
//    offer 数据的 `EventComponentReferenceType.Container` 引用给（服务端 store 配置）。金币包是**真钱 IAP**（审计 §1.3：`MenuShop/RMGoldStore` EN Currency / ZH 货币 ↔ `GoldShopTab` 真钱资源包店），
//    而 `bundle_menus_assets_all` 里唯一专管真钱报价的格 prefab = `InApp Shop Container`（根脚本 `InAppOfferContainer : ShopItemContainer`）：
//      · 它的 prefab 模板字面量就是 `'2000 Gold'`（name）· `'Gold Item'`（subtitle）· `'$19.99'`（Previous Price 折扣角）· `'On Offer!'`，
//        且 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/InAppOfferContainer.cs`：`nameText.text = offer name` · `categoryText.text = GetLabel(SubTitle)` ·
//        `foreground/background = LoadAsset(ForegroundImage/BackgroundImage)` · `priceDisplayButton.Setup(offer)` · 读 `GetIapData()` 决定是否显示原价/折扣角。
//      · ⇒ 本页格子 = `GoldOfferCell`（按 `InApp Shop Container` 372.9×427.9 归一 dump 重建）。🔶 自设计边界：远程 store 实际把哪颗 prefab 填进 Container 引用本地看不到；
//        「Gold Tab 的格就是 InAppOfferContainer」是按 prefab 模板示例字 + 真钱语义 + 审计映射的高置信判定，不是远程快照。
//  · 官方词条（`Resources/official_loc_13lang.json`；`Loc.T` 现取当前语档）：
//      ShopOffers/GoldTier1  EN '400 Gold'     ZH '400金币'
//      ShopOffers/GoldTier2  EN '900 Gold'     ZH '900金币'
//      ShopOffers/GoldTier3  EN '2000 Gold'    ZH '2000金币'
//      ShopOffers/GoldTier4  EN '5250 Gold'    ZH '5250金币'
//      ShopOffers/GoldTier5  EN '11500 Gold'   ZH '11500金币'
//      ShopOffers/Descriptions/GoldPackage EN 'Fuel your progress with <color=#E98A00FF>{0} Gold</color>! …' / ZH '利用<color=#E98A00FF>{0}金币</color>推动你的进步！…'
//      MenuShop/ShopItemType/Gold EN 'Gold' / ZH '金币' · MenuShop/RMGoldStore EN 'Currency' / ZH '货币'
//
// ============================ 🔶 自己设计 / 本地查不到（如实列，⛔ 不编）============================
//  🔶 档位 → 数量的对应：官方同族词条 `GoldTier1..5` 逐条写着 400/900/2000/5250/11500 Gold；本货架按 Tier1→Tier5 上 5 件。
//     原版远程 store 实际同时上几档、顺序、折扣/限时/角标一概查不到 ⇒ 只上这 5 档静态真值；不造折扣/倒计时/Badge/On Offer/Previous Price。
//  🔶 类型行（`InAppOfferContainer.categoryText`）：原版取远程 offer 的 `SubTitle` 标签；金包的 SubTitle 文本本地没有。
//     取官方物品类型词 `MenuShop/ShopItemType/Gold`（Gold/金币）作派生类型行（`TypeSource = OfflineDerived`，证据写 `TypeEvidence`）。
//     prefab 静态模板 `'Gold Item'` 是未本地化占位（官方 13 语言表无此值）⇒ 不采用。
//  🔶 价格：真钱 `GameCurrency.realMoney(30)`。原版按钮文本来自 `InAppProductDetail.Price`（`PurchasesManager.GetIapProductData(sku)`，真机 IAP 商店/区域价）；
//     本地没有 IAP 商品表（`InAppPurchaseFake` 只是 dev 桩），sku/Amount/本地化价格串全部查不到 ⇒
//     `ShopPrice.RealMoney(0, null, OfflineUnavailable)` → `Status=RealMoneyUnknown`，`ShopPriceRules.PlainText` 印原版字面 `--`（`PriceDisplayButton.Setup` 的
//     `iapData == null ⇒ "--"` 且 `Interactable = flag && iapData != null = false`）⇒ 灰材质 + 硬禁。⛔ 不拿金币余额/游戏币冒充法币价、不伪造支付成功。
//  🔶 艺术：原版 `InAppOfferContainer` 运行期 `LoadAsset(ForegroundImage / BackgroundImage)`；金包的 Foreground/Background 资源名本地未导出、
//     `Resources/Art` 里也没有任何 gold 包立绘/底图（只有阵营卡包 `40K_shop_offer_booster_*` / `40K_shop_offer_bg_*`）⇒ `Art = null` / `BackgroundArt = null`，
//     `GoldOfferCell` 不画立绘/底图，⛔ 不拿卡包图或金币图标冒充金包主视觉。name-bg + 名字 + 类型 + 价钮照原版几何画。
//  🔶 SKU / itemId：远程 IAP 商品 id 本地没有 ⇒ `ItemId = ""` + `ItemIdReason`。
//  🔶 拥有数/限购：IAP 资源包是消耗品、无 `GetOwnedCount` 语义可查 ⇒ Owned=0、Available=0/AvailableMax=0（不建 Available Counter / 折扣角）。
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🆕 会话447：原版 `Gold Tab` 金币包货架（官方 GoldTier1..5 → 5 件 `InAppRM` 展示数据；真钱无本地价 ⇒ `--` 硬禁）。判据/自设计 → 文件头。</summary>
    public static class GoldOfferShelf
    {
        public const int ExpectedTiers = 5;

        /// <summary>官方 `ShopOffers/GoldTier1..5` 标题词条键（下标 0..4 = Tier1..5）。</summary>
        public static readonly string[] TitleTerms =
        {
            "ShopOffers/GoldTier1", "ShopOffers/GoldTier2", "ShopOffers/GoldTier3", "ShopOffers/GoldTier4", "ShopOffers/GoldTier5",
        };

        /// <summary>官方词条逐条写明的金币数量（`ShopOffers/GoldTierN`：EN '400 Gold' / ZH '400金币' …）。</summary>
        public static readonly int[] GoldAmounts = { 400, 900, 2000, 5250, 11500 };

        /// <summary>官方 EN 兜底（词条表缺键时也⛔不印键名；与 official_loc_13lang.json EN 列逐字相同）。</summary>
        public static readonly string[] TitleEnFallbacks = { "400 Gold", "900 Gold", "2000 Gold", "5250 Gold", "11500 Gold" };

        public const string CategoryTerm = "MenuShop/ShopItemType/Gold";
        public const string CategoryFallback = "Gold";
        public const string DescriptionTerm = "ShopOffers/Descriptions/GoldPackage";
        public const string TabTerm = "MenuShop/RMGoldStore";
        public const string TabIcon = "40k_shop_bt_gold";

        public const string RealMoneyBlockReasonText =
            "🔶 原版 Gold 包是真钱 IAP（InAppOfferContainer / PurchasesManager.GetIapProductData(sku)）；本地没有 IAP 商品表/区域价/sku 真值 ⇒ 价格按原版缺 IAP 明细档印 `--`、"
            + "灰材质 + Interactable=false 硬禁；直调购买一律 BuyRealMoney 拒绝：⛔ 不编法币价、不扣游戏币、不调用真实支付、不伪造到账";

        static string TermOr(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key) || !Loc.HasAnyTerm(key)) return fallback;
            string v = Loc.T(key);
            return string.IsNullOrEmpty(v) ? fallback : v.Trim();
        }

        /// <summary>当前语档的官方档名（EN `400 Gold` / ZH `400金币`）。tier = 1..5；越界返回空串。</summary>
        public static string TitleForTier(int tier)
        {
            int i = tier - 1;
            if (i < 0 || i >= ExpectedTiers) return "";
            return TermOr(TitleTerms[i], TitleEnFallbacks[i]);
        }

        /// <summary>当前语档的官方类型词 `MenuShop/ShopItemType/Gold`（EN Gold / ZH 金币）。</summary>
        public static string CategoryText { get { return TermOr(CategoryTerm, CategoryFallback); } }

        /// <summary>官方 `ShopOffers/Descriptions/GoldPackage` 模板原文（含 `<color=#E98A00FF>` 与 `{0}`）。</summary>
        public static string DescriptionTemplate { get { return TermOr(DescriptionTerm, ""); } }

        /// <summary>把官方 GoldPackage 模板的 `{0}` 填成该档金币数（EN `…{0} Gold…` / ZH `…{0}金币…`；原版 I2 参数化同一模板）。</summary>
        public static string DescriptionText(int goldAmount)
        {
            string t = DescriptionTemplate;
            if (string.IsNullOrEmpty(t)) return "";
            return t.Replace("{0}", goldAmount.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>这一件是不是 Gold Tab 的官方词条派生真货架条目。</summary>
        public static bool IsGoldOffer(ShopOffer o) { return o.IsRealGoldOffer; }

        /// <summary>按当前语言构建整份 Gold 货架（5 件：Tier1..5）。⛔ 不读钱包、不读存档、不写任何状态。</summary>
        public static ShopOffer[] Build()
        {
            string category = CategoryText;
            string descTerm = DescriptionTerm;
            var outp = new ShopOffer[ExpectedTiers];
            for (int i = 0; i < ExpectedTiers; i++)
            {
                int tier = i + 1;
                int amount = GoldAmounts[i];
                string term = TitleTerms[i];
                string title = TitleForTier(tier);

                // 真钱、无 IAP 明细：Status=RealMoneyUnknown → 文本 `--`、不可付、买不起（原版 PriceDisplayButton.Setup 的 iapData==null 支）。
                ShopPrice price = ShopPrice.RealMoney(0, null, ShopPriceSource.OfflineUnavailable);

                var o = new ShopOffer(title, category, null, price, 0, 0, 0, false, null, ShopOfferKind.InAppRM)
                {
                    Source = ShopOfferSource.OriginalTermDerived,
                    ItemId = "",
                    ItemIdReason = "原版真钱 IAP 的 sku/商品 id 在远端 IAP 商品表（PurchasesManager）；本地无 IAP catalog 导出 ⇒ 无真值，不编 sku",
                    GoldTier = tier,
                    GoldAmount = amount,
                    NameSource = ShopNameSource.OfficialTerm,
                    NameEvidence = "官方词条 " + term + "（EN '" + TitleEnFallbacks[i] + "' / ZH '" + TitleForTierEn(i) + "'）；远程 store 的 Title 标签本地看不到，按官方同档词条取",
                    TypeSource = ShopNameSource.OfflineDerived,
                    TypeEvidence = "🔶 官方类型词 " + CategoryTerm + "（'" + category + "'）作派生类型行；原版 categoryText 取远程 offer SubTitle 标签（金包 SubTitle 本地查不到；prefab 静态 'Gold Item' 是未本地化占位不采用）",
                    BackgroundArt = null,
                    BackgroundSource = "Missing：原版 InAppOfferContainer.background ← LoadAsset(offer, BackgroundImage)；金包底图资源本地未导出/未导入（Resources 只有阵营卡包底图）⇒ 不画，⛔ 不拿别的图冒充",
                    ArtSource = "Missing：原版 InAppOfferContainer.foreground ← LoadAsset(offer, ForegroundImage)；金包立绘资源本地未导出/未导入（Resources 只有阵营卡包立绘）⇒ 不画，⛔ 不拿金币图标/卡包图冒充",
                    DescriptionTerm = descTerm,
                    TradeBlockReason = RealMoneyBlockReasonText,
                    PriceEvidence = null,
                    Rarity = 0,
                    StrikeThrough = false,
                };
                outp[i] = o;
            }
            return outp;
        }

        /// <summary>官方 ZH 档名（只给 NameEvidence 文字用；不进屏）。</summary>
        static string TitleForTierEn(int i)
        {
            switch (i)
            {
                case 0: return "400金币";
                case 1: return "900金币";
                case 2: return "2000金币";
                case 3: return "5250金币";
                case 4: return "11500金币";
                default: return "";
            }
        }
    }
}
