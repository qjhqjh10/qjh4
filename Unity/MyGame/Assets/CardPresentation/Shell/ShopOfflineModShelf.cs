// ShopOfflineModShelf.cs — 会话451（SHELL-SHOP-001/002/003 · 用户 2026-12-27 新口径）：**生产「增强包」页的货架数据 = 原版离线客户端在假服务器驱动下实际露出的那一份**。
//
// ============================ 为什么不是 BoosterOfferShelf（11 个官方 ShopContainer）============================
//  · 会话444 的 `BoosterOfferShelf` 把 d:/2 解包出的 11 份官方 `ShopContainer` SO 直接摆上货架：含传奇变体/扩展包，显示名是离线拼接
//    （`Armies/<X>` + 类型词，如「极限战士 增强群体」），价格源为空 ⇒ `--` 灰硬禁。那是「官方 SO 有什么」的复原，不是「原版客户端实际露出什么」。
//  · 用户新口径（2026-12-27）：完成线 = **假服务器驱动下的原版游戏在商店里实际露出什么、怎么显示、怎么交互，复刻就对齐到什么**；
//    官方运营数值假服务器也没有的不编造；**原版离线 mod 自己设计的部分照它设计并标 🔶**。
//
// ============================ 原版（假服务器 + WfOfflineProbe）实况 ============================
//  · 实拍：`d:/4/_tmp_view/s450_orig_capture/01_orig_after_nav_shop.png`（原版 1600×900，假服务器 strict，nav 商店后零新请求，seq 停在 15）：
//      · 左侧页签**只有一颗**「增强包」（无 Gold/货币、无 Daily、无 Items、无 VIP）。
//      · 内容区 Flexible 两行横滚：可见 8 件 = 上排 极限战士 / 萨姆-罕 / 黑色军团 / 钛帝国，下排 欧克蛮人 / 索泰克王朝 / 利维坦虫巢舰队 / 修女会；
//        底部可见金色横向滚动条（内容溢出）；每件只有透明底立绘直接画在暗红页底上（**没有**彩色矩形底图）。
//      · 每件：白字商品名（左对齐，仅阵营名）、灰字类型「增强群体」、金色 `40K_button` 价钮上**金币条小图 + 白字 `0`**（亮色可点外观，不是 `--` 灰）。
//  · 数据（原版该次启动收到的回包，只读）：`E:/warpforge/05_工具/server/logs/live-20261227-094237/0003_ExecuteCloudScript.resp.json`
//    = `responses/ExecuteCloudScript.InitializeLiveOps.json`：
//      · `FunctionResult.HandlerData.Shops.RawEvents` 17 条 = 3 个 FixedStoreData + 14 个 ShopOfferDataV2。
//        3 个 store 中 OfflineStoreDaily/OfflineStoreFixed 的 `items=[]`（`offers.Count==0` ⇒ 原版 `ShopWindow._Open_b__9_0` 过滤掉，不建页签）；
//        **只有 `OfflineStorePacks` 有 13 个 items**（顺序见下表）→ 原版 `SetupTabs` 只为它建一颗页签，title 标签 = `MenuShop/ShopItemType/BoosterPacks`（zh 增强包）。
//        `ShopWindow.cs`（out_il2csharp：SetupTabs/CreateStoreTab/_Open_b__9_0/_Open_b__9_1）· `ShopTab.CreateOffers` 按 `store.Offers` 原序逐个 MakeContainer（Packs 页 itemOrder=None 不重排）。
//        原版 FlexibleGridLayout 先往下填满 rows=2 再换列（D4 同款已验）⇒ 逻辑序 [UM,Goff,SaimHann,Sautekh,BlackLegion,Leviathan,Tau,Sororitas,...]
//        在屏幕上是上排 UM/SaimHann/BlackLegion/Tau、下排 Goff/Sautekh/Leviathan/Sororitas，与实拍逐格吻合；故模板 13 项全部露出（后 5 项在横滚右侧：Genestealers/AstraMilitarum/DarkAngels/EmperorsChildren/SpaceWolves）。
//      · 每项 `price = {Currency:0, Amount:0}`：GameCurrency 0 = gold ⇒ 原版 `PriceDisplayButton.Setup(IShopOffer)`（非真钱）→ `PriceDisplay.Setup(Price)` → 金币条小图 `GetIcon(Small)` + `CurrencyValue.ToString()` = `"0"`。
//        价钮可点：`HasEnoughCurrency()`（gold 0 恒够）∧ `Store.CanPurchase`；实拍亮金按钮亦证非禁用灰。
//      · 每件对应的 `ShopOfferDataV2`（eventId=OfflineOfferBooster_<Army>）drawData：
//          EventLabels[key0 Title]=`Armies/<Army>` · [key2 SubTitle]=`MenuShop/ShopItemType/BoosterPack` · [key1 Description]=`ShopBooster/Description/<Army>`；
//          EventAssets **只有 key2 = ForegroundImage**（GUID 见下表），**没有 key1=BackgroundImage** ⇒ 原版 `PurchaseableOfferContainer.OnInitialize` / `BoosterInfoPopup.Open`
//          里 `background.sprite=null → background.enabled=false`，只画 foreground 立绘（与实拍无彩色底块一致）；EventComponents key12=Popup → 整卡 `OpenContainer` 打开 BoosterInfoPopup。
//  · 🔶🔶 **数据出处分级**：以上回包/渲染是原版客户端真实行为（可作对齐目标），但**内容是离线 mod 为离线可玩自设的**，不是官方商店：
//      · `E:/warpforge/05_工具/mod/WfOfflineProbe/Server/ShopData.cs` 文件头自注「🔶 自己设计（非原版）：价格、掉落表、30 抽保底全在服务端」；
//      · `E:/warpforge/05_工具/server/data/shop_offers.json`：`priceGold: 0`（生成脚本 `PRICE=0` = 免费自设计）、13 个 offers、26 个 boosters（13 普通 + 13 传奇）、88 张 dropTables；
//        `selfMade` 标出只有 UM/Goff/EmperorsChildren/SpaceWolves 的容器来自官方 SO，其余 9 族 + 自造子表是离线 mod 自造。
//      ⇒ 因此本文件每一条都标 `ShopOfferSource.OfflineModStoreDerived`；**会话451续起价格不再用原版离线 mod 的 gold0 免费占位**，
//        改由复刻内嵌 `Resources/shop_economy.json`（`ShopEconomyConfig`，`ShopPriceSource.OfflineSelfDesignedEconomy`）给出价目；**会话452 用户裁定：开包价 0 = 免费开包模拟器**（不是经济系统、不是官方价），`PriceEvidence` 明写非官方价+配置出处。
//      ⛔ 不写任何官方价；`OfflineBoosterPriceBook.VerifiedProduction` 仍为 0（没有任何带官方出处的卡包价）。
//
// ============================ 与复刻的取舍（如实标）============================
//  · 立绘：原版 ForegroundImage 资产 GUID → 本工程已导入的原版透明立绘 `Resources/Art/boosterpack/40K_shop_offer_booster_*.png`（逐族见下表；13 张都在）。
//    底图：原版该 offer 没有 BackgroundImage ⇒ 本货架 `BackgroundArt=null`（BoosterOfferCell/BoosterInfoPopup 不画底图，不拿 `40K_shop_offer_bg_*` 硬填）。
//  · 显示名/类型：直接取原版 drawData 的两个官方词条（`Armies/<Army>`、`MenuShop/ShopItemType/BoosterPack`）；不像旧 BoosterOfferShelf 那样把类型词拼进名字。
//  · 详情说明：原版模板的 Description 键 `ShopBooster/Description/<Army>` 在本工程官方本地化表 `official_loc_13lang.json` 里**查不到**（0 命中）；
//    原版离线弹窗实拍未采。本工程沿用现有 BoosterInfoPopup 的官方说明词条 `Item_Description/BoosterPackExplanation<Army>`（13 条俱全）作为说明文案 ——
//    ⚠️ 这是待主对话用原版实拍确认的差异点（原版 I2 若回显键名/其它文本，以实拍为准）。
//  · 可玩机制（🆕 会话452 用户裁定：**商店就是个开包模拟器，用来体验开包的，开包价改为 0**；仍是**本地离线模拟，不联网**）：
//    价签＝`Resources/shop_economy.json`，正本 13 包全部 `price:0`（🔶 自设计离线模拟器配置，非官方价、不是经济系统；可手改，但负数/缺行/坏配置会 `--` 灰禁绝不当免费）。
//    `price==0` 合法免费：价签 `0`＋金币条小图、亮色可点；点价钮 → `OfflineShopLedger`：金额0 ⇒ `needsDebit=false` **不碰钱包**→对应 overlay 容器 +1 入真实 `Inventories.Containers`→落盘→
//    生产自有离线店买成功后**立即自动** `OpenRealOwnedContainer`（对齐原版静态「买即开」）：`BoosterOpenLedger` 扣库存1→内嵌 overlay 五槽+30保底摇5张→本地发卡入库→库存回0→货架回价 `0` 可无限重复点价钮开包；
//    开包窗没开成则保留库存1回退手动官方「打开(n)」。手动打开路径继续服务先买后开/重启遗留。全流程不调用 PlayFab/云/真钱支付，金币永远不变（新档仍2000）。
//    账本对注入正整数价（测试内存改价/PHC合成价）的扣款/余额不足/回滚能力保留，但生产默认不走收费。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 离线自设计（非原版）· 原版「离线 mod + 假服务器」自设店的 13 个增强包货架（生产页唯一数据源）。判据/取舍 → 文件头。</summary>
    public static class ShopOfflineModShelf
    {
        public const int ExpectedOffers = 13;
        /// <summary>原版 OfflineStorePacks 的标签键（zh 增强包 / en Booster Packs）。</summary>
        public const string TabTerm = "MenuShop/ShopItemType/BoosterPacks";
        public const string TypeTerm = "MenuShop/ShopItemType/BoosterPack";

        // 🆕 会话452：价目与 Evidence 统一由 `ShopEconomyConfig` 从内嵌 `Resources/shop_economy.json` 逐件读取并生成（Source=`OfflineSelfDesignedEconomy`）；
        //   正本 13 包全为 0 金币合法免费价（用户裁定：开包模拟器）。旧 `PriceEvidenceText` 已撤，不再有硬编码价格字面量。

        public const string NoBackgroundEvidence =
            "原版离线自设店 Offer drawData.EventAssets 只有 key2=ForegroundImage，无 key1=BackgroundImage ⇒ 原版 background.enabled=false，不画底图";

        /// <summary>原版离线自设店一件（字段逐个来自 OfflineStorePacks.items / OfflineOfferBooster_* drawData）。</summary>
        sealed class Row
        {
            public string ArmyKey;          // Armies/<ArmyKey>；也是 OfflineOfferBooster_<ArmyKey> 的后缀
            public string FallbackName;     // 官方 EN 名（词条缺省兜底）
            public string OriginalContainerId; // 原版离线 mod 的容器 uniqueId（不带命名空间）
            public string Art;              // 本工程已导入的原版 ForegroundImage 立绘名
            public string PreviewGuid;      // 原版 drawData EventAssets[key2].m_AssetGUID
            public int Army;                // 原版 shop_offers.json army 枚举值
        }

        // 顺序 = OfflineStorePacks.items 原序（= RawEvents 中 13 个 OfflineOfferBooster_* 的序；Flexible 两行按列竖填）。
        static readonly Row[] Rows =
        {
            new Row { ArmyKey = "Ultramarines",     FallbackName = "Ultramarines",     OriginalContainerId = "Booster Pack Ultramarines",     Art = "40K_shop_offer_booster_UM",                PreviewGuid = "547d4488f68171249a2488b97224bacd", Army = 10 },
            new Row { ArmyKey = "Goff",             FallbackName = "Orks",             OriginalContainerId = "Booster Pack Goff",             Art = "40K_shop_offer_booster_Ork",               PreviewGuid = "2f2365f2056be914f9017ec8c099c53a", Army = 20 },
            new Row { ArmyKey = "SaimHann",         FallbackName = "Saim-Hann",        OriginalContainerId = "Booster Pack SaimHann",         Art = "40K_shop_offer_booster_SaimHann",          PreviewGuid = "e281fc85c39b2f14ea230014a38f4e1f", Army = 30 },
            new Row { ArmyKey = "Sautekh",          FallbackName = "Sautekh Dynasty",  OriginalContainerId = "Booster Pack Sautekh",          Art = "40K_shop_offer_booster_Sautekh",           PreviewGuid = "a24a2a420b8c646418a411c1f730c678", Army = 40 },
            new Row { ArmyKey = "BlackLegion",      FallbackName = "Black Legion",     OriginalContainerId = "Booster Pack BlackLegion",      Art = "40K_shop_offer_booster_BL",                PreviewGuid = "d8c9d44fae738cb4f9a61db871c42eb9", Army = 50 },
            new Row { ArmyKey = "Leviathan",        FallbackName = "Hive Fleet Leviathan", OriginalContainerId = "Booster Pack Leviathan",    Art = "40K_shop_offer_booster_leviathan",         PreviewGuid = "e2565cdd40c1cfc4bafe5f4747e1f613", Army = 60 },
            new Row { ArmyKey = "TauEmpire",        FallbackName = "T'au Empire",      OriginalContainerId = "Booster Pack TauEmpire",        Art = "40K_shop_offer_booster_Tau",               PreviewGuid = "630dfc19383a6554e99dc2d0843e3ef6", Army = 70 },
            new Row { ArmyKey = "Sororitas",        FallbackName = "Adepta Sororitas", OriginalContainerId = "Booster Pack Sororitas",        Art = "40K_shop_offer_booster_Sororitas",         PreviewGuid = "b1503c1d493a74e3a96031aa954d2181", Army = 80 },
            new Row { ArmyKey = "Genestealers",     FallbackName = "Genestealer Cults", OriginalContainerId = "Booster Pack Genestealers",    Art = "40K_shop_offer_booster_Genestealers",      PreviewGuid = "84ad171ed80af4270857351afb41175b", Army = 90 },
            new Row { ArmyKey = "AstraMilitarum",   FallbackName = "Astra Militarum",  OriginalContainerId = "Booster Pack AstraMilitarum",   Art = "40K_shop_offer_booster_AM",                PreviewGuid = "a528dd799ef78438b87ef6d4e6a5306b", Army = 100 },
            new Row { ArmyKey = "DarkAngels",       FallbackName = "Dark Angels",      OriginalContainerId = "Booster Pack DarkAngels",       Art = "40K_shop_offer_booster_Dark_Angels",       PreviewGuid = "df2ed09ae147e408d8198dcef05a9ae8", Army = 110 },
            new Row { ArmyKey = "EmperorsChildren", FallbackName = "Emperor's Children", OriginalContainerId = "Booster Pack EmperorsChildren", Art = "40K_shop_offer_booster_Emperors_Children", PreviewGuid = "678e9f52a1d3d4780b03c2db95721dd8", Army = 120 },
            new Row { ArmyKey = "SpaceWolves",      FallbackName = "Space Wolves",     OriginalContainerId = "Booster Pack SpaceWolves",      Art = "40K_shop_offer_booster_Space_Wolves",      PreviewGuid = "952d547300e28497db021dc7f1ba0c18", Army = 130 },
        };

        static string TermOr(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key) || !Loc.HasAnyTerm(key)) return fallback;
            string v = Loc.T(key);
            return string.IsNullOrEmpty(v) ? fallback : v.Trim();
        }

        /// <summary>这一行在复刻里使用的容器 id（带 `offline_mod::` 命名空间；对应 BoosterTables overlay）。</summary>
        public static string ContainerIdOf(int index)
        {
            return index >= 0 && index < Rows.Length ? BoosterTables.OfflineModId(Rows[index].OriginalContainerId) : null;
        }

        /// <summary>这一行原版离线 mod 的商店 offer id（OfflineOfferBooster_&lt;Army&gt;；仅溯源/诊断，不代表官方 SKU）。</summary>
        public static string OfferIdOf(int index)
        {
            return index >= 0 && index < Rows.Length ? "OfflineOfferBooster_" + Rows[index].ArmyKey : null;
        }

        public static int Count { get { return Rows.Length; } }

        /// <summary>按**当前语言**构建整份原版离线自设店货架（13 件）。缺 overlay/缺图只出声、如实降级（⛔ 不编假数据）。</summary>
        public static ShopOffer[] Build()
        {
            string typeWord = TermOr(TypeTerm, "Booster Pack");
            var outp = new ShopOffer[Rows.Length];
            for (int i = 0; i < Rows.Length; i++)
            {
                var r = Rows[i];
                string name = TermOr("Armies/" + r.ArmyKey, r.FallbackName);
                string cid = BoosterTables.OfflineModId(r.OriginalContainerId);
                BoosterContainerRow crow;
                bool hasTable = BoosterTables.TryGetContainer(cid, out crow) && crow != null;
                if (!hasTable)
                    Debug.LogWarning("[Shop][OfflineModShelf] 第 " + (i + 1) + " 件 `" + cid + "` 在离线 mod overlay 里查不到（OfflineModLoadError="
                                     + (BoosterTables.OfflineModLoadError ?? "null") + "）⇒ 这一件进店但开不出真容器，按实出声");
                string artOk = BoosterOfferShelf.OfferArtTexture(r.Art) != null ? "" : "；⚠️ 本工程 Resources/Art/boosterpack 里没取到该立绘（只出声，不拿别的图冒充）";
                if (artOk.Length > 0) Debug.LogWarning("[Shop][OfflineModShelf] 第 " + (i + 1) + " 件立绘 `" + r.Art + "` 缺图");

                // 🆕 会话452（用户裁定：开包模拟器）：价格唯一来源 = `Resources/shop_economy.json`；正本 price=0 合法免费（显示0+金币条可点）。
                //   负数/显式行缺失/配置坏 ⇒ 无价 `Unavailable` → `--` 灰硬禁（⛔ 不当免费、不用默认兜底、不猜价）。
                ShopPrice price; string priceEvidence, priceWhy;
                bool hasEconomyPrice = ShopEconomyConfig.TryGetBoosterPrice(cid, out price, out priceEvidence, out priceWhy);
                if (!hasEconomyPrice) price = ShopPrice.Unavailable(ShopPriceSource.OfflineUnavailable);   // ⛔ out 默认 struct 是 gold0 会被格式器当 0 价；无价必须显式置 unavailable ⇒ `--`
                string priceBlock = hasEconomyPrice ? null
                    : "🔶 内嵌开包模拟器配置该件无有效价目（" + (priceWhy ?? "未知原因") + "）⇒ 按无价 `--` 灰硬禁：不当免费、不扣款、不入库";
                if (!hasEconomyPrice)
                    Debug.LogWarning("[Shop][OfflineModShelf] 第 " + (i + 1) + " 件 `" + cid + "` 无有效配置价：" + (priceWhy ?? "未知") + " ⇒ `--` 硬禁");
                var o = new ShopOffer(name, typeWord, r.Art, price, 0, 0, 0, false, null, ShopOfferKind.BoosterOffer)
                {
                    Source = ShopOfferSource.OfflineModStoreDerived,
                    // 🔴 会话451 就地修正（主对话实跑抓到的真因）：`ShopOffer` 构造器把 `ContainerId` 置 null；货架条必须显式写命名空间容器 id，
                    //   否则 `IsRealContainerOffer` 恒 false ⇒ 价钮被 PriceButtonBlocked 判灰、报价簿按空 id 查不到、overlay 库存/开包全对不上（显示字段却都对）。
                    ContainerId = cid,
                    ItemId = "OfflineOfferBooster_" + r.ArmyKey,
                    ItemIdReason = null,
                    NameSource = ShopNameSource.OfficialTerm,
                    NameEvidence = "原版离线自设店 Offer drawData.EventLabels[key0 Title] = Armies/" + r.ArmyKey + " → 官方词条直取",
                    TypeSource = ShopNameSource.OfficialTerm,
                    TypeEvidence = "原版离线自设店 Offer drawData.EventLabels[key2 SubTitle] = " + TypeTerm,
                    BackgroundArt = null,
                    BackgroundSource = NoBackgroundEvidence,
                    ArtSource = "原版离线自设店 Offer drawData.EventAssets[key2 ForegroundImage] GUID " + r.PreviewGuid + " → 原版透明立绘 Resources/Art/boosterpack/" + r.Art + artOk,
                    ContainerArmy = r.Army,
                    ContainerTypeCode = 1,
                    ContainerNameKey = "Armies/" + r.ArmyKey,
                    LegendaryId = hasTable ? (crow.legendary ?? "") : "",
                    PreviewSprite = r.Art,
                    ContainerSrc = hasTable ? (crow.src ?? "") : "",
                    SlotIds = hasTable && crow.slots != null ? (string[])crow.slots.Clone() : new string[0],
                    // 说明文案：原版模板键 ShopBooster/Description/<Army> 不在本工程官方词条表；先沿用现有官方 BoosterPackExplanation 词条（见文件头「取舍」）。
                    DescriptionTerm = "Item_Description/BoosterPackExplanation" + r.ArmyKey,
                    TradeBlockReason = priceBlock,
                    PriceEvidence = priceEvidence,
                    Rarity = 0,
                    StrikeThrough = false,
                };
                outp[i] = o;
            }
            return outp;
        }

        /// <summary>供报价簿/自检用：生产离线自设店的全部容器 id（13 个，带命名空间）。</summary>
        public static string[] ContainerIds()
        {
            var a = new string[Rows.Length];
            for (int i = 0; i < Rows.Length; i++) a[i] = BoosterTables.OfflineModId(Rows[i].OriginalContainerId);
            return a;
        }
    }
}
