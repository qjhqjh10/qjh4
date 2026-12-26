// ShopPhaseBAssert.cs — 会话444 · B2 Phase B 第一片：真实卡包货架 + 原版 Booster Offer Container 独立 builder + 真实 Packs 页 硬断言
//
// 宿主 = `Editor/ShopScene.cs` 的 `RunCore()`（在 `ShopB2Price_Assert.Run()` 之后、合计行之前调 `ShopPhaseBAssert.Run()`；Pass/Fail 计入同一个 sink）。
// 被测 = `Shell/BoosterOfferShelf.cs`（新：真实 11 容器数据）· `Shell/ShopStorefrontManifest.cs`（新：带来源离线 storefront 清单）·
//        `Shell/BoosterOfferCell.cs`（新：原版 ShopOfferContainer 独立 builder）· `Shell/ShopData.cs`（Pages/Offers/OwnedOf/Buy 闸）·
//        `Shell/ShopTabPage.cs`（Packs 页壳/BuildOfferCell/Type/IsFlexible/硬禁/Open）· `Shell/ShopWindow.cs`（ButtonsNow/visualTypes）·
//        `Shell/BoosterInfoPopup.cs`（真实条目详情：官方说明/Title/`--` 价签硬禁）· `Shell/OfflineShopManifest.cs`（未挂载样例）。
//
// ============================ 期望从哪来（⛔ 不从被测实现回读）============================
//  · 画布几何/字号/颜色/对齐：`Unity/资料/完全复刻/取证/会话441/shop/menu_dump_Booster_Offer_Container.txt` 的字面量
//    （根 372.9×427.9 · foreground -11.3,-34→383.9,419.5 · name-bg 2.5,270.2→370.1,428.9 α0.431 · name 13.5,275.6→359.1,329.6 fs42/base46/auto10–42 字距−3 · type 13.5,325.6→359.1,360.6 fs34/base36 灰0.717 · Price Display Button 11.3,364.6→261.2,421.3 `40K_button` 色 0.902,0.637,0.18 · Price Display 20.8,369.9→249.8,416.8 · text fs40/base39/auto13.46–40）。本文件把期望写成**独立字面量**。
//  · Packs 页壳：`menu_dump_Packs_Tab.txt`（根 `BoosterShopTab`/`Packs Tab`；Scroll View 相对 Tabs 163.5,0→1752.8,1009.1 ⇒ 绝对 330.67,70.94→1919.97,1080；Viewport softness (0,0)；Flexible item 372.9×427.9 gap28×32 pad L50/R25/T25/B0 rows2 cols=ceil(n/2)）。
//  · 真实清单：`booster_tables.json`（counts containers=11 / dropTables=34 / 每容器 slots=5）与 `BoosterTables.TryGetContainer/TryGetDropTable` 的直接真值；显示名期望 = 官方 `official_loc_13lang.json` 的 `Armies/*` / `Item_Description/BoosterPackTitleUltramarinesExpansion1` / `MenuShop/ShopItemType/BoosterPack` / `Card_Rarity/Legendary` 拼出的字面量（EN 全 11 条、ZH 抽值）。
//  · 交易边界：`ShopPriceRules`（A4：unavailable ⇒ `--` 硬禁）+ 本轮真实货架专用哨兵 `BuyTradeNotWired`（Phase C 未接线）。
//
// ============================ 鉴别力（改坏哪会红）============================
//  · 把真实数据换回手抄 4 件/漏容器/改 slots/preview/src ⇒ PHB-01/02 条红；把 Source 标回 OfflineFixture/OriginalStore ⇒ 来源条红。
//  · 把 Packs 页切回 Catalog builder 或把真实包塞回第 0 页 Catalog ⇒ PHB-03/06/07 红；把旧假包名/VIP 假卡包挂回生产页 ⇒ PHB-06 红。
//  · builder 退回复用 Catalog 常量（格 335.6×475、fs30 名字、缺 `40K_button`、缺 `name-bg`）⇒ PHB-08… 红；价钮队列不高于整卡 ⇒ 命中分区条红。
//  · 价格图标不随 ShopPriceRules / 硬禁不生效 / 点价钮进旧 Buy ⇒ PHB-10/11 红。
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using CardPresentation;
using UnityEngine;

/// <summary>会话444 · B2 Phase B 第一片硬断言（范围/期望/鉴别力 → 文件头）。</summary>
public static class ShopPhaseBAssert
{
    static readonly CheckSink _sink = new CheckSink("[BPB] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void N(float got, float want, float tol, string msg) { MenuCheck.Near(_sink, got, want, tol, msg); }
    static void S(string t) { MenuCheck.Section(_sink, t); }

    static bool Eq(float a, float b, float tol) { return Mathf.Abs(a - b) <= tol; }

    static Transform Cell(ShopTabPage page, int idx)
    {
        var content = page != null ? page.transform.Find("Packs Scroll View/Viewport/Content") : null;
        return content != null ? content.Find("BoosterOfferContainer_" + idx) : null;
    }

    /// <summary>节点的设计 px 外框（RectTransform 用 rect×108；ImageQuad 用 WorldW/H×108；Label 用 TMP 渲出来那块）。</summary>
    static bool TryRect(Transform t, out PxRect r)
    {
        r = new PxRect(0f, 0f, 0f, 0f);
        if (t == null) return false;
        // ① Label（自带 RectTransform，但 rect 是零尺寸锚点；必须走 TMP 渲染框）
        if (t.GetComponent<Label>() != null)
        {
            float x1, y1, x2, y2;
            if (MenuCheck.NodeRectPx(t, MenuCheck.RectCenterMode.LabelNode, out x1, out y1, out x2, out y2, designSize: true))
            { r = new PxRect(x1, y1, x2, y2); return true; }
            return false;
        }
        // ② ImageQuad（裸 Transform；WorldW/H 是材质的真测量）
        var q = t.GetComponent<ImageQuad>();
        if (q != null)
        {
            var c = MenuCheck.DesignPx(t);
            float w = q.WorldW * 108f, h = q.WorldH * 108f;
            r = new PxRect(c.x - w * 0.5f, c.y - h * 0.5f, c.x + w * 0.5f, c.y + h * 0.5f);
            return w > 0.01f && h > 0.01f;
        }
        // ③ 布局容器（RectTransform，由 MainMenuSubmenuWindow.Node 摆好）
        var rt = t as RectTransform;
        if (rt != null)
        {
            var c = MenuCheck.DesignPx(t);
            float w = rt.rect.width * 108f, h = rt.rect.height * 108f;
            r = new PxRect(c.x - w * 0.5f, c.y - h * 0.5f, c.x + w * 0.5f, c.y + h * 0.5f);
            return w > 0.01f && h > 0.01f;
        }
        return false;
    }

    static bool RectIs(Transform t, float x1, float y1, float x2, float y2, float tol, string what, string why = null)
    {
        PxRect r;
        if (!TryRect(t, out r)) { Tr(false, what + "：节点不在/量不到矩形 ⇒ 本条无法成立（如实红）" + (why != null ? "｜" + why : "")); return false; }
        bool ok = Eq(r.x1, x1, tol) && Eq(r.y1, y1, tol) && Eq(r.x2, x2, tol) && Eq(r.y2, y2, tol);
        Tr(ok, what + $"：实得 ({r.x1:F2},{r.y1:F2})→({r.x2:F2},{r.y2:F2}) · 期望 ({x1:F2},{y1:F2})→({x2:F2},{y2:F2})（容差 {tol}px）" + (why != null ? "｜" + why : ""));
        return ok;
    }

    static string TextureName(Transform t)
    {
        var q = t != null ? t.GetComponent<ImageQuad>() : null;
        return q != null && q.Texture != null ? q.Texture.name : null;
    }

    static float Px(Label lb, float tmpFontSize)
    {
        return lb != null ? lb.FontSizeToPxNow(tmpFontSize, lb.ActualFace) : -1f;
    }

    // ============================================================ 期望字面量（原版词条派生；EN）
    static readonly string[] ExpectedEnNames =
    {
        "Ultramarines Booster Pack",
        "Avenging Son Expansion Booster Pack",
        "Legendary Ultramarines Booster Pack",
        "Legendary Avenging Son Expansion Booster Pack",
        "Beast Snaggas Booster Pack",
        "Legendary Orks Booster Pack",
        "Legendary Beast Snaggas Booster Pack",
        "Emperor's Children Booster Pack",
        "Legendary Emperor's Children Booster Pack",
        "Space Wolves Booster Pack",
        "Legendary Space Wolves Booster Pack",
    };
    static readonly string[] ExpectedIds =
    {
        "Booster Pack Ultramarines",
        "Booster Pack Ultramarines Expansion",
        "Booster Pack Legendary Ultramarines",
        "Booster Pack Legendary Ultramarines Expansion",
        "Booster Pack Goff Expansion",
        "Booster Pack Legendary Goff",
        "Booster Pack Legendary Goff Expansion",
        "Booster Pack Emperors Children",
        "Booster Pack Legendary Emperors Children",
        "Booster Pack Space Wolves",
        "Booster Pack Legendary Space Wolves",
    };
    static readonly string[] OldFakeNames = { "Ultramarines Booster", "Sautekh Booster", "Space Wolves Booster", "Leviathan Booster" };

    // ============================================================ 入口
    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0; _sink.Failures.Clear();
        S("B2 Phase B 第一片（会话444）：真实卡包货架 · 原版 Booster Offer Container builder · 真实 Packs 页 · 交易硬禁");

        var prevLang = Loc.Current; bool prevPersist = Loc.PersistOverride;
        var prevCulture = Thread.CurrentThread.CurrentCulture;
        Loc.PersistOverride = true;
        Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US", false);   // N0 期望用 en-US（独立字面量 `1,800`）
        ShopWindow host = null;
        var prevWaitRef = ShopTabPage.LastWaitingPopup; bool prevWaitHad = ShopTabPage.LastWaitingPopupHadNoButton;
        try
        {
            // ======================================================== 一、数据真值（不建窗）
            S("PHB-01/02 真实卡包清单：只读 booster_tables 的 11 容器 / 34 表 / 每容器 5 槽 + 来源/显示名证据");

            var docContainers = BoosterTables.Containers;
            var docDrops = BoosterTables.DropTables;
            C(docContainers != null ? docContainers.Length : -1, 11, "PHB-01 前提：只读表 `BoosterTables.Containers` = **11** 个原版 ShopContainer");
            C(docDrops != null ? docDrops.Length : -1, 34, "PHB-01 前提：只读表 `BoosterTables.DropTables` = **34** 张原版 DropTableItem");
            Tr(BoosterTables.LoadError == null, "PHB-01 只读表加载无错：" + (BoosterTables.LoadError ?? "<null>中>"));

            Loc.SetLanguage(AvailableLanguages.English);
            var shelfEn = BoosterOfferShelf.Build();
            C(shelfEn.Length, 11, "PHB-01 `BoosterOfferShelf.Build()` = **11 件**真实容器货架（EN）");
            C(shelfEn.Length, ExpectedEnNames.Length, "PHB-01 （前提）期望表 EN 白写 11 行");
            var idSet = new HashSet<string>();
            if (docContainers != null) for (int i = 0; i < docContainers.Length; i++) if (docContainers[i] != null) idSet.Add(docContainers[i].id);
            var gotIds = new HashSet<string>();
            for (int i = 0; i < shelfEn.Length; i++)
            {
                var o = shelfEn[i]; var row = docContainers != null && i < docContainers.Length ? docContainers[i] : null; string tag = "PHB-01 [" + (i + 1) + "] `" + o.Name + "`：";
                Tr(o.IsRealContainerOffer, tag + "`IsRealContainerOffer` = true（真实容器货架条目）");
                Tr(o.Source == ShopOfferSource.OriginalContainerDerived, tag + "来源 = `OriginalContainerDerived`（原版本地 ShopContainer；⛔ 不冒充 OriginalStore/OfflineFixture）");
                Tr(o.Kind == ShopOfferKind.BoosterOffer, tag + "Kind = `BoosterOffer`");
                Tr(!string.IsNullOrEmpty(o.ContainerId) && gotIds.Add(o.ContainerId), tag + "ContainerId 非空且唯一 = `" + o.ContainerId + "`");
                Tr(BoosterTables.TryGetContainer(o.ContainerId, out row), tag + "ContainerId 在只读表里真存在（`TryGetContainer`）");
                if (row != null)
                {
                    Tr(o.ContainerId == row.id, tag + "ContainerId == 原版容器 uniqueId `" + row.id + "`");
                    C(o.ContainerArmy, row.army, tag + "ContainerArmy == 原版 cardArmy " + row.army);
                    C(o.ContainerTypeCode, row.containerType, tag + "ContainerTypeCode == 原版 containerType " + row.containerType);
                    C(o.ContainerNameKey ?? "", row.nameKey ?? "", tag + "ContainerNameKey 原值保留 = `" + (row.nameKey ?? "") + "`");
                    C(o.LegendaryId ?? "", row.legendary ?? "", tag + "LegendaryId == 原版 legendaryContainer.targetId `" + (row.legendary ?? "") + "`");
                    C(o.PreviewSprite ?? "", row.previewSprite ?? "", tag + "PreviewSprite 原值保留 = `" + (row.previewSprite ?? "") + "`");
                    C(o.ContainerSrc ?? "", row.src ?? "", tag + "ContainerSrc == 原版 src `" + (row.src ?? "") + "`");
                    Tr(!string.IsNullOrEmpty(o.ContainerSrc) && o.ContainerSrc.IndexOf("assets_full", System.StringComparison.Ordinal) < 0 && o.ContainerSrc.Contains("bundle_") && o.ContainerSrc.EndsWith(".json", System.StringComparison.Ordinal),
                       tag + "ContainerSrc 指回原版 assets_full 的 bundle JSON 相对路径（可溯源）");
                    Tr(row.slots != null && row.slots.Length == 5, tag + "原版容器行 slots = **5** 个卡位");
                    Tr(o.SlotIds != null && o.SlotIds.Length == 5, tag + "货架条目保留 5 个槽位 id（SlotIds）");
                    if (row.slots != null && o.SlotIds != null && row.slots.Length == 5 && o.SlotIds.Length == 5)
                    {
                        bool sameSlots = true; for (int k = 0; k < 5; k++) if (o.SlotIds[k] != row.slots[k]) sameSlots = false;
                        Tr(sameSlots, tag + "SlotIds 与只读表 5 槽逐位相同");
                        for (int k = 0; k < 5; k++) if (!BoosterTables.TryGetDropTable(row.slots[k], out _)) { Tr(false, tag + "槽位 `" + row.slots[k] + "` 在 dropTables 里找不到"); break; }
                    }
                    Tr(row.slots != null && row.slots.Length == 5 && !ReferenceEquals(o.SlotIds, row.slots), tag + "SlotIds 是拷贝（改货架条目污染不到只读表）");
                }
                Tr(i < ExpectedEnNames.Length && o.Name == ExpectedEnNames[i], tag + "EN 显示名 = 官方词条派生字面量 `" + (i < ExpectedEnNames.Length ? ExpectedEnNames[i] : "?") + "`（实得 `" + o.Name + "`）");
                Tr(i < ExpectedIds.Length && o.ContainerId == ExpectedIds[i], tag + "展示序第 " + (i + 1) + " 位 = `" + (i < ExpectedIds.Length ? ExpectedIds[i] : "?") + "`（🔶 离线展示序）");
                Tr(o.NameSource == ShopNameSource.OfflineDerived, tag + "NameSource = `OfflineDerived`（🔶 离线派生显示名；⛔ 不冒充远程 store 标签）");
                Tr(!string.IsNullOrWhiteSpace(o.NameEvidence) && o.NameEvidence.Contains("MenuShop/ShopItemType/BoosterPack"), tag + "NameEvidence 写明官方词条派生（" + (o.NameEvidence ?? "") + "）");
                Tr(o.TypeSource == ShopNameSource.OfficialTerm && o.Type == "Booster Pack", tag + "Type = 官方 `MenuShop/ShopItemType/BoosterPack` EN `Booster Pack`（实得 `" + o.Type + "`; " + o.TypeEvidence + "）");
                Tr(o.Kind != ShopOfferKind.RawCard && o.Rarity == 0, tag + "Kind≠RawCard / Rarity=0（⛔ 不触发卡牌传奇重复确认）");
                Tr(o.Grants == null, tag + "Grants = null（真实容器不走假领奖窗）");
                Tr(o.AvailableMax == 0 && o.Available == 0, tag + "无原版限购数据 ⇒ Available/AvailableMax = 0（不编限购、不出假 Available Counter）");
                Tr(!o.Timed && string.IsNullOrEmpty(o.NewDiscount), tag + "Timed=false / NewDiscount=null（⛔ 不编倒计时/折扣）");
                // 报价：原版未知 ⇒ OfflineUnavailable + 原版 `--`，硬禁
                C(o.Price.Status, ShopPriceStatus.Unavailable, tag + "报价状态 = `Unavailable`（原版 store 价本地查不到 ⇒ 不编数字）");
                C(o.Price.Source, ShopPriceSource.OfflineUnavailable, tag + "Price.Source = `OfflineUnavailable`（⛔ 不是 OriginalStore，也不是模拟币价）");
                C((int)o.Price.Currency, 50, tag + "Price.Currency = 原版 GameCurrency.unavailable(50)");
                C(ShopPriceRules.PlainText(o.Price), "--", tag + "价签文本 = 原版字面 `--`");
                Tr(!ShopPriceRules.IsPurchasable(o.Price), tag + "`ShopPriceRules.IsPurchasable` = false");
                Tr(!ShopPriceRules.CanAfford(o.Price), tag + "`ShopPriceRules.CanAfford` = false");
                Tr(ShopPriceRules.IconArtForDisplay(o.Price) == null, tag + "`--` 报价不画货币图标（ShopPriceRules）");
                Tr(!string.IsNullOrEmpty(o.TradeBlockReason) && o.TradeBlockReason.Contains("Phase C"), tag + "TradeBlockReason 非空且点名 Phase C（离线交易未接线）");
                // 立绘/底图：全部可解析为 Resources 里真实存在的原版图；证据档位非空
                Tr(!string.IsNullOrEmpty(o.Art) && BoosterOfferShelf.OfferArtTexture(o.Art) != null, tag + "foreground 立绘 `" + o.Art + "` 在 Resources 真取得到（" + o.ArtSource + "）");
                Tr(!string.IsNullOrEmpty(o.ArtSource), tag + "ArtSource 证据档位非空");
                Tr(!string.IsNullOrEmpty(o.BackgroundArt) && CardArt.MenuUi(o.BackgroundArt) != null, tag + "background 底图 `" + o.BackgroundArt + "` 在 Resources/Art/ui_menu 真取得到（" + o.BackgroundSource + "）");
                Tr(!string.IsNullOrEmpty(o.DescriptionTerm) && Loc.HasAnyTerm(o.DescriptionTerm), tag + "官方说明词条 `" + o.DescriptionTerm + "` 在官方表里命中");
                C(o.Owned, 0, tag + "静态 Owned=0（拥有数另从真实 BoosterInventory 读）");
            }
            C(gotIds.Count, 11, "PHB-01 11 个 ContainerId 互不重复");
            Tr(docContainers != null && idSet.SetEquals(gotIds), "PHB-01 货架 = 只读表的**全部** 11 个容器（一一对应，无多无漏）");
            // 逐条映射证据档位（期望字面量）
            Tr(shelfEn.Length > 0 && shelfEn[0].PreviewSprite == "40K_shop_offer_booster_UM" && shelfEn[0].Art == "40K_shop_offer_booster_UM" && shelfEn[0].ArtSource == "container.previewSprite",
               "PHB-02 第 0 件 `Booster Pack Ultramarines` 的 previewSprite 原值 = `40K_shop_offer_booster_UM` 且入库存图 ⇒ 直接采用（档位 container.previewSprite）");
            Tr(shelfEn.Length > 10 && shelfEn[2].PreviewSprite == "40K_shop_offer_booster_UM" && shelfEn[2].Art == "40K_shop_offer_booster_UM", "PHB-02 第 2 件 Legendary Ultramarines 容器 previewSprite 原值 `…_UM` ⇒ 直接采用");
            Tr(shelfEn.Length > 10 && shelfEn[1].PreviewSprite == "" && shelfEn[1].Art == "40K_shop_offer_booster_UM_Expansion_1" && shelfEn[1].ArtSource.StartsWith("🔶 OfflineDerivedFamilyArt"), "PHB-02 第 1 件 UM Expansion：容器 previewSprite 为空 ⇒ 🔶 同族原版立绘 `…_UM_Expansion_1`（证据档位写明）");
            Tr(shelfEn.Length > 10 && shelfEn[4].Art == "40K_shop_offer_booster_Ork_Expansion" && shelfEn[4].ArtSource.StartsWith("🔶 OfflineDerivedFamilyArt"), "PHB-02 第 4 件 Goff Expansion：preview 空 ⇒ 🔶 同族原版立绘 `…_Ork_Expansion`");
            Tr(shelfEn.Length > 10 && shelfEn[5].PreviewSprite == "40K_shop_offer_booster_Goff" && shelfEn[5].Art == "40K_shop_offer_booster_Ork" && shelfEn[5].ArtSource.Contains("Goff") && shelfEn[5].ArtSource.Contains("未导入"),
               "PHB-02 第 5 件 Legendary Goff：容器 previewSprite `…_Goff` 本地未导入 ⇒ 出声档位写明 + 🔶 同族 `…_Ork`（⛔ 不悄称原图）");
            Tr(shelfEn.Length > 10 && shelfEn[7].Art == "40K_shop_offer_booster_Emperors_Children" && shelfEn[7].ArtSource.StartsWith("🔶 OfflineDerivedFamilyArt"), "PHB-02 第 7 件 Emperors Children ⇒ 🔶 同族 `…_Emperors_Children`");
            Tr(shelfEn.Length > 10 && shelfEn[9].Art == "40K_shop_offer_booster_Space_Wolves" && shelfEn[9].ArtSource.StartsWith("🔶 OfflineDerivedFamilyArt"), "PHB-02 第 9 件 Space Wolves ⇒ 🔶 同族 `…_Space_Wolves`");
            Tr(shelfEn.Length > 10 && shelfEn[0].BackgroundArt == "40K_shop_offer_bg_UM" && shelfEn[4].BackgroundArt == "40K_shop_offer_bg_Goff" && shelfEn[7].BackgroundArt == "40K_shop_offer_bg_Emperors_Children" && shelfEn[9].BackgroundArt == "40K_shop_offer_bg_SW",
               "PHB-02 底图按家族 🔶 同族原版映射：UM→bg_UM · Goff→bg_Goff · EC→bg_Emperors_Children · SW→bg_SW（来源档位均写明模拟）");
            bool allBgDerived = true; for (int i = 0; i < shelfEn.Length; i++) if (shelfEn[i].BackgroundSource == null || !shelfEn[i].BackgroundSource.StartsWith("🔶 OfflineDerivedFamilyBackground")) allBgDerived = false;
            Tr(shelfEn.Length == 11 && allBgDerived, "PHB-02 11 件底图全部标 🔶 模拟映射（容器 SO 行没有 BackgroundImage 字段；⛔ 不称原版该商品真底图）");

            // 中英切换：名字随语档重取（官方词条派生），不是写死英文
            Loc.SetLanguage(AvailableLanguages.Chinese);
            var shelfZh = BoosterOfferShelf.Build();
            C(shelfZh.Length, 11, "PHB-02 中文档同样 11 件");
            Tr(shelfZh.Length > 10 && shelfZh[0].Name == "极限战士 增强群体", "PHB-02 中文档第 0 件 = `极限战士 增强群体`（Armies/Ultramarines 极限战士 + ShopItemType/BoosterPack 增强群体）实得 `" + (shelfZh.Length > 0 ? shelfZh[0].Name : "?") + "`");
            Tr(shelfZh.Length > 10 && shelfZh[1].Name == "复仇之子扩展包 增强群体", "PHB-02 中文档第 1 件 = `复仇之子扩展包 增强群体`（BoosterPackTitleUltramarinesExpansion1 + 类型词）实得 `" + (shelfZh.Length > 1 ? shelfZh[1].Name : "?") + "`");
            Tr(shelfZh.Length > 10 && shelfZh[2].Name == "传奇 极限战士 增强群体", "PHB-02 中文档第 2 件传奇变体 = `传奇 极限战士 增强群体`（Card_Rarity/Legendary 传奇 前置）实得 `" + (shelfZh.Length > 2 ? shelfZh[2].Name : "?") + "`");
            Tr(shelfZh.Length > 10 && shelfZh[4].Name == "豢兽师 增强群体" && shelfZh[5].Name == "传奇 欧克蛮人 增强群体", "PHB-02 中文档 Goff 家族用官方阵营名：Beast Snaggas→豢兽师 · Goff→欧克蛮人（官方 `Armies/BeastSnaggas` / `Armies/Goff`）");
            Tr(shelfZh.Length > 10 && shelfZh[7].Name == "帝皇的孩子们 增强群体" && shelfZh[9].Name == "太空野狼 增强群体", "PHB-02 中文档 EC→帝皇的孩子们 · SW→太空野狼");
            bool namesDiffer = shelfZh.Length == shelfEn.Length; for (int i = 0; namesDiffer && i < shelfEn.Length; i++) if (shelfZh[i].Name == shelfEn[i].Name) namesDiffer = false;
            Tr(namesDiffer, "PHB-02 11 件显示名随语档切换（EN→ZH 全不同；⛔ 静态缓存冻在旧语）");
            bool noOld = true, noOldZh = true;
            for (int i = 0; i < shelfZh.Length; i++) for (int k = 0; k < OldFakeNames.Length; k++) { if (shelfZh[i].Name == OldFakeNames[k]) noOldZh = false; }
            for (int i = 0; i < shelfEn.Length; i++) for (int k = 0; k < OldFakeNames.Length; k++) { if (shelfEn[i].Name == OldFakeNames[k]) noOld = false; }
            Tr(noOld && noOldZh, "PHB-02 真实货架 11 件不含旧 4 个自编英文名（Ultramarines/Sautekh/Space Wolves/Leviathan Booster）");

            Loc.SetLanguage(AvailableLanguages.English);
            ShopData.ResetRealShelfCacheForTest();
            var prod = ShopData.Offers(0);
            Tr(ShopData.IsRealShelfPage(0) && ShopShow(prod), "PHB-02 `ShopData.Offers(0)` = 真实货架且全部 `IsRealContainerOffer`");
            C(prod.Length, 11, "PHB-02 生产第 0 页 `Offers(0)` = 11 件");

            // ======================================================== 二、离线 storefront 清单（纯数据）
            S("PHB-03 storefront 清单：stable id / kind / prefab / term / icon / enabled"+"" + " / builder / 来源");
            var entries = ShopStorefrontManifest.Entries;
            C(entries.Length, 4, "PHB-03 清单 = **4** 条生产页（无旧 Cards 假卡包页、无重复 Boosters 页）");
            C(ShopData.Pages.Length, 4, "PHB-03 `ShopData.Pages` 由清单派生 = 4 页");
            var stable = new HashSet<string>(); var terms = new HashSet<string>(); var tabs = new HashSet<WindowTabType>();
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i]; string tg = "PHB-03 [" + i + "] " + e.StableId + "：";
                Tr(!string.IsNullOrEmpty(e.StableId) && stable.Add(e.StableId), tg + "stable id 非空且唯一");
                Tr(!string.IsNullOrEmpty(e.Prefab), tg + "prefab = `" + e.Prefab + "`");
                Tr(!string.IsNullOrEmpty(e.Term) && Loc.HasAnyTerm(e.Term), tg + "term = `" + e.Term + "`（官方表有键）且非空");
                Tr(terms.Add(e.Term), tg + "term 互不重复（同名重复页签消除）");
                Tr(!string.IsNullOrEmpty(e.Icon), tg + "icon = `" + e.Icon + "`");
                Tr(tabs.Add(e.Tab), tg + "Tab 枚举 = `" + e.Tab + "` 唯一");
                Tr(!string.IsNullOrEmpty(e.Source), tg + "来源标注非空：" + e.Source);
                Tr(!string.IsNullOrEmpty(e.InstId), tg + "页签实例 id = `" + e.InstId + "`");
                var p = ShopData.Pages[i];
                Tr(p.StableId == e.StableId && p.Kind == e.Kind && p.Prefab == e.Prefab && p.Tab == e.Tab && p.Term == e.Term && p.Icon == e.Icon && p.Enabled == e.Enabled && p.Builder == e.Builder && p.Flexible == e.Flexible,
                   tg + "`ShopData.Pages[i]` 与清单逐字段一致（Pages 真由清单驱动）");
            }
            Tr(entries.Length > 0 && entries[0].Kind == ShopStoreKind.OriginalPrefabRealShelf && entries[0].Builder == ShopCellBuilder.BoosterOfferCell && entries[0].Flexible && entries[0].Enabled, "PHB-03 [0] = 真实货架：OriginalPrefabRealShelf · BoosterOfferCell · Flexible · enabled");
            Tr(entries.Length > 0 && entries[0].Prefab == "Packs Tab" && entries[0].Tab == WindowTabType.ShopCrates && entries[0].Term == "MenuShop/BoosterPackStore" && entries[0].Icon == "40K_shop_bt_boosters", "PHB-03 [0] 真实页 = prefab `Packs Tab` · tab `ShopCrates` · 官方店面词条 `MenuShop/BoosterPackStore` · 图标 `40K_shop_bt_boosters`");
            Tr(entries.Length > 0 && entries[0].Source == ShopStorefrontManifest.SourceReal && entries[0].Source.Contains("11"), "PHB-03 [0] 来源注明原版 prefab + 本地原版 11 容器");
            for (int i = 1; i < entries.Length; i++)
            {
                var e = entries[i]; string tg = "PHB-03 [" + i + "] " + e.StableId + "：";
                Tr(e.Kind == ShopStoreKind.OfflineFixtureSample, tg + "Kind = OfflineFixtureSample（醒目标注 🔶 离线样例）");
                Tr(e.Builder == ShopCellBuilder.LegacyCatalog, tg + "Builder = LegacyCatalog（fixture 页照旧 Catalog）");
                Tr(e.Source != null && e.Source.Contains("OfflineFixture"), tg + "来源含 `OfflineFixture` / 🔶 标记");
                Tr(e.Term != "MenuShop/BoosterPackStore" && e.Term != "MenuShop/ShopItemType/Boosters" && e.Term != "MenuShop/ShopItemType/BoosterPacks", tg + "fixture 页不叫 Boosters/增强包（无重复同名）");
            }
            Tr(ShopData.PageLabel(0) == "Boosters" && ShopData.PageLabel(1) == "Daily" && ShopData.PageLabel(2) == "Items" && ShopData.PageLabel(3) == "VIP", "PHB-03 生产页序 = Boosters(真实) · Daily · Items · VIP(后三页离线样例)");

            // 官方标题：真实页签只出现一次「增强包」
            Loc.SetLanguage(AvailableLanguages.Chinese);
            string packsZh = Loc.T("MenuShop/BoosterPackStore");
            int packsZhCount = 0; for (int i = 0; i < entries.Length; i++) if (Loc.T(entries[i].Term) == packsZh) packsZhCount++;
            C(packsZh, "增强包", "PHB-03 官方 `MenuShop/BoosterPackStore` 中文 = `增强包`");
            C(packsZhCount, 1, "PHB-03 中文档生产页签里叫「增强包」的**恰好 1 个**（旧第 0/4 页双「增强包」已消除）");
            Loc.SetLanguage(AvailableLanguages.English);
            C(Loc.T("MenuShop/BoosterPackStore"), "Boosters", "PHB-03 官方 `MenuShop/BoosterPackStore` 英文 = `Boosters`");

            // 真实 11 件只在真实页；生产可见页无旧假包
            S("PHB-06 生产页货源分账：真实 11 件只在 [0]；fixture 页无真实货、无旧 4 假包、无自编卡包进 Catalog");
            int realTotal = 0; string oldFound = null; string packOnCatalog = null;
            for (int p = 0; p < ShopData.Pages.Length; p++)
            {
                var offs = ShopData.Offers(p);
                Tr(!ReferenceEquals(offs, null) && offs.Length > 0, "PHB-06 页 " + p + " (`" + ShopData.Pages[p].Label + "`) 有货 " + (offs != null ? offs.Length : 0) + " 件");
                for (int j = 0; j < offs.Length; j++)
                {
                    var o = offs[j];
                    if (o.IsRealContainerOffer) realTotal++;
                    if (p != 0 && o.IsRealContainerOffer) Tr(false, "PHB-06 真实容器 `" + o.ContainerId + "` 出现在非真实页 " + p + "（⛔ 真实 11 件只应在真实 Packs 页）");
                    for (int k = 0; k < OldFakeNames.Length; k++) if (o.Name == OldFakeNames[k]) oldFound = o.Name + "@p" + p;
                    if (p != 0 && (o.Kind == ShopOfferKind.BoosterOffer || o.Type == "Booster Pack")) packOnCatalog = o.Name + "@p" + p;
                }
            }
            C(realTotal, 11, "PHB-06 全部生产页里真实容器货架条合计 = **11**（只在 [0]）");
            Tr(oldFound == null, "PHB-06 生产页不再出现旧 4 自编假包名（Ultramarines/Sautekh/Space Wolves/Leviathan Booster）" + (oldFound != null ? "｜实得 " + oldFound : ""));
            Tr(packOnCatalog == null, "PHB-06 没有任何 `Kind=BoosterOffer`/`Type=Booster Pack` 的假卡包挂在 Catalog fixture 页（VIP Booster Cache 已下线）" + (packOnCatalog != null ? "｜实得 " + packOnCatalog : ""));
            C(ShopData.Offers(1).Length, 3, "PHB-06 fixture Daily 页仍 3 件离线样例");
            C(ShopData.Offers(2).Length, 3, "PHB-06 fixture Items 页仍 3 件离线样例");
            C(ShopData.Offers(3).Length, 1, "PHB-06 fixture VIP 页只挂 1 件商品档样例（自编假卡包 VIP Booster Cache 已下线）");
            Tr(ShopData.Offers(3).Length == 1 && ShopData.Offers(3)[0].Name == "VIP Wildcard Bundle" && ShopData.Offers(3)[0].Kind == ShopOfferKind.Wildcard, "PHB-06 VIP 页挂载项 = `VIP Wildcard Bundle`（Wildcard；非卡包）");
            Tr(ShopData.Offers(1)[0].Source == ShopOfferSource.OfflineFixture && ShopData.Offers(2)[0].Source == ShopOfferSource.OfflineFixture && ShopData.Offers(3)[0].Source == ShopOfferSource.OfflineFixture, "PHB-06 三页 fixture 条目 Source 仍 = OfflineFixture（⛔ 不冒充原版）");
            Tr(ShopData.Offers(1)[0].Price.Source == ShopPriceSource.OfflineFixtureSimulated && ShopData.Offers(2)[0].Price.Source == ShopPriceSource.OfflineFixtureSimulated && ShopData.Offers(3)[0].Price.Source == ShopPriceSource.OfflineFixtureSimulated, "PHB-06 fixture 价格来源仍 OfflineFixtureSimulated（旧模拟边界不变）");
            Tr(ShopData.Offers(0)[0].Source == ShopOfferSource.OriginalContainerDerived, "PHB-06 页 0 是唯一真实货架来源 OriginalContainerDerived");
            Tr(!ReferenceEquals(ShopData.Offers(0), ShopData.Offers(1)) && !ReferenceEquals(ShopData.Offers(0), ShopData.Offers(3)), "PHB-06 页 0 不再与任何页共用同一数组（旧 0/4 共用 `_cards` 已废）");
            // 未挂载样例仍在（显式离线样例，不是生产页）：All() 12 条
            C(OfflineShopManifest.All().Length, 12, "PHB-06 `OfflineShopManifest.All()` 12 条仍保留为**未挂载**显式离线样例（4 假包 + VIP 假卡包均不在生产页）");
            Tr(OfflineShopManifest.Cards()[0].Name == "Ultramarines Booster" && OfflineShopManifest.Cards()[0].Source == ShopOfferSource.OfflineFixture, "PHB-06 旧 `Cards()` 样例仍显式 OfflineFixture 且仅留档（⛔ 不挂载）");

            // ======================================================== 三、UI 实显（自建一扇干净生产商店窗）
            S("PHB-04/05 生产商店窗：Packs Tab 壳 / 左栏清单驱动 / 无 header 计时 / Flexible 两行");
            ShopData.ResetForTest();
            var mgr = WindowsManager.EnsureHost();
            Tr(mgr != null, "PHB-04 前提：`WindowsManager.EnsureHost()` 拿得到");
            if (mgr == null) return;
            host = ShopWindow.Create(mgr);
            mgr.OpenWindow(host);
            var page = host.PageOf(ShopTabPage.PacksPage);
            Tr(page != null, "PHB-04 前提：真实 Packs 页 `host.PageOf(PacksPage=0)` 拿得到");
            if (page == null) return;
            C(ShopTabPage.CratesPage, 0, "PHB-04 `ShopTabPage.CratesPage` = 0（真实 Packs 页移到 index 0）");
            C(host.CurrentTab, WindowTabType.ShopCrates, "PHB-04 生产商店窗默认落 `ShopCrates`（真实 Packs 页）");
            Tr(host.PageOf(4) == null, "PHB-04 旧第 5 页（index 4）不存在（重复 Boosters 页已撤）");
            var root = host.transform;
            var packsRoot = MenuCheck.FindChild(root, "Packs Tab");
            Tr(packsRoot != null && packsRoot.gameObject.activeSelf, "PHB-04 页 prefab 根名 = `Packs Tab`（原版 BoosterShopTab 的 prefab），激活");
            Tr(MenuCheck.FindChild(root, "Card Shop Tab") == null, "PHB-04 旧 `Card Shop Tab` 假卡包页不再建");
            Tr(MenuCheck.FindChild(root, "Booster Shop Tab") == null, "PHB-04 旧误名 `Booster Shop Tab` 不再建");
            Tr(host.PageOf(1) != null && MenuCheck.FindChild(root, "Daily Shop Tab") != null, "PHB-04 fixture Daily 页仍在（`Daily Shop Tab`）");
            Tr(host.PageOf(2) != null && MenuCheck.FindChild(root, "Item Shop Tab") != null, "PHB-04 fixture Items 页仍在（`Item Shop Tab`）");
            Tr(host.PageOf(3) != null && MenuCheck.FindChild(root, "Card Shop VIP Tab Variant") != null, "PHB-04 fixture VIP 页仍在（`Card Shop VIP Tab Variant`）");
            C(page.Type, WindowTabType.ShopCrates, "PHB-04 真实页 `Type` = ShopCrates（清单 Tab）");
            Tr(page.IsRealOfferPage && page.IsFlexiblePage && page.IsOfferFamily, "PHB-04 真实页标记：IsRealOfferPage · IsFlexiblePage · IsOfferFamily 全真");
            Tr(!host.PageOf(1).IsRealOfferPage && !host.PageOf(1).IsFlexiblePage, "PHB-04 反向：fixture Daily 页不是真实货架页/非 Flexible");
            Tr(!host.PageOf(2).IsRealOfferPage && !host.PageOf(2).IsFlexiblePage, "PHB-04 反向：fixture Items 页不是真实货架页/非 Flexible");
            Tr(!host.PageOf(3).IsRealOfferPage && !host.PageOf(3).IsFlexiblePage, "PHB-04 反向：fixture VIP 页不是真实货架页/非 Flexible");

            // 左栏：manifest 驱动、4 可见 + 1 隐藏母版、无重复标题
            var bar = MenuCheck.FindChild(root, "Tab Buttons"); // 可能嵌套在 Buttons 下，下面递归找键
            Transform btnHost = null;
            if (bar != null) { btnHost = bar.Find("Buttons"); if (btnHost == null) btnHost = bar; }
            int keyCount = 0, keyVisible = 0; string keyTexts = "";
            if (btnHost != null)
            {
                for (int i = 0; i < btnHost.childCount; i++)
                {
                    var k = btnHost.GetChild(i); if (!k.name.StartsWith("ShopTabButton_", System.StringComparison.Ordinal)) continue;
                    keyCount++; if (k.gameObject.activeSelf) { keyVisible++; var lb = k.GetComponentInChildren<Label>(true); keyTexts += (lb != null ? lb.Text : "?") + "|"; }
                }
            }
            C(keyCount, 5, "PHB-05 左栏键 = **5**（4 个生产页 + 1 个母版）");
            C(keyVisible, 4, "PHB-05 可见页签 = **4**（母版照原版关着）");
            var bn = ShopWindow.ButtonsNow();
            C(bn.Length, 5, "PHB-05 `ButtonsNow()` = 5（4 真实页签 + 母版）");
            for (int i = 0; i < bn.Length && i < 4; i++)
            {
                var p = ShopData.Pages[i];
                Tr(bn[i].Art == p.Icon && bn[i].Label == p.Label && bn[i].InstId == p.InstId && bn[i].Term == p.Term, "PHB-05 第 " + (i + 1) + " 键规格逐字段 = 清单 [" + p.StableId + "]（" + p.Icon + "/" + p.InstId + "/" + p.Term + "）");
                N(bn[i].BadgeDy, 47.9f, 1e-3f, "PHB-05 第 " + (i + 1) + " 键 badgeDy = +47.9（原版键心 −47.9px）");
                var kb = MenuCheck.FindChild(root, "ShopTabButton_" + i);
                var klb = kb != null ? kb.GetComponentInChildren<Label>() : null;
                string wantTxt = Loc.HasAnyTerm(p.Term) ? Loc.T(p.Term).ToUpperInvariant() : p.Label.ToUpperInvariant();
                Tr(klb != null && klb.Text == wantTxt, "PHB-05 第 " + (i + 1) + " 键屏上文案 = `" + wantTxt + "`（清单 term 的当前语档大写）实得 `" + (klb != null ? klb.Text : "<null>") + "`");
            }
            var master = MenuCheck.FindChild(root, "ShopTabButton_4");
            Tr(bn.Length == 5 && string.IsNullOrEmpty(bn[4].InstId) && bn[4].Art == ShopData.MasterKeyIcon, "PHB-05 第 5 键 = 母版（InstId 空 · 图 `" + ShopData.MasterKeyIcon + "`）");
            Tr(master != null && !master.gameObject.activeSelf, "PHB-05 母版 `ShopTabButton_4` 建了但关着");
            string upBoost = Loc.T("MenuShop/BoosterPackStore").ToUpperInvariant();
            int boostCount = 0; foreach (var part in keyTexts.Split('|')) if (part == upBoost) boostCount++;
            C(boostCount, 1, "PHB-05 屏上（左栏）标题 `" + upBoost + "` 只出现 1 次（可见文本 `" + keyTexts + "`）");
            Tr(keyTexts.IndexOf("Packs Tab", System.StringComparison.Ordinal) < 0 && keyTexts.IndexOf("Daily Shop Tab", System.StringComparison.Ordinal) < 0, "PHB-05 左栏显示的是本地化标题，不是 prefab 诊断名");

            // 页头/计时：真实 Packs 页不建 header / TimeCounter / 计时器
            Tr(MenuCheck.FindChild(page.transform, "daily shop header") == null, "PHB-05 真实 Packs 页**无 `daily shop header`**（原版 Header 出厂 INACT + 无计时数据 ⇒ 不建）");
            Tr(MenuCheck.FindChild(page.transform, "TimeCounter") == null && MenuCheck.FindChild(page.transform, "RefreshText") == null && MenuCheck.FindChild(page.transform, "Time") == null, "PHB-05 真实 Packs 页无 TimeCounter / RefreshText / Time（无 header 计时）");
            Tr(!page.PageShowsTimer(out _), "PHB-05 `PageShowsTimer` = false（原版 BoosterShopTab 不 override CheckTimer ⇒ 基类 false）");
            Tr(MenuCheck.FindChild(host.PageOf(3).transform, "daily shop header") != null, "PHB-05 反向：VIP fixture 页仍建头（旧 Grid 壳未受影响）");

            // 视口/滚动
            var sv = MenuCheck.FindChild(page.transform, "Packs Scroll View");
            Tr(sv != null, "PHB-05 `Packs Scroll View` 节点在");
            RectIs(sv, 330.67f, 70.94f, 1919.97f, 1080.00f, 0.6f, "PHB-05 `Packs Scroll View` 绝对矩形 = 330.67,70.94→1919.97,1080（原版 Packs Tab：相对 Tabs 163.5,0→1752.8,1009.1）");
            var vp = sv != null ? sv.Find("Viewport") : null;
            Tr(vp != null, "PHB-05 `Viewport` 在");
            var vc = vp != null ? vp.GetComponent<ViewportClip>() : null;
            Tr(vc != null, "PHB-05 `Viewport` 挂 `ViewportClip`（RectMask2D 等价物）");
            if (vc != null) Tr(vc.softness.x == 0 && vc.softness.y == 0, "PHB-05 真实 Packs 页 Viewport softness = **(0,0)**（原版 Packs Tab；⛔ 不是 Grid 的 (0,25)）实得 (" + vc.softness.x + "," + vc.softness.y + ")");
            var content = sv != null ? sv.Find("Viewport/Content") : null;
            Tr(content != null, "PHB-05 `Content` 在");
            var gs = host.GridScrollOf(ShopTabPage.PacksPage);
            Tr(gs != null, "PHB-05 Packs 页滚动区建了");
            if (gs != null)
            {
                Tr(!gs.Vertical, "PHB-05 横向滚动（原版 Packs Tab `h=1 v=0`）");
                Tr(gs.Elastic, "PHB-05 Elastic（原版 `m_MovementType = 1`）");
                N(gs.NotchPx, 1f, 0.001f, "PHB-05 滚轮灵敏度 = 1.0 px/格（原版 `Packs Scroll View`）");
                N(gs.ContentX2 - gs.ContentX1, 2452.40f, 0.6f, "PHB-05 Content 宽 = (372.9+28)×ceil(11/2) − 28 + 50 + 25 = **2452.40**（cols=ceil(n/2)=6，两行横滚）");
                N(gs.MaxOffset, 863.10f, 0.8f, "PHB-05 可滚范围 = 2452.40 − 1589.30 = **863.10**（内容宽 − 视口宽；原版 Packs Tab 视口 1589.31）");
                N(gs.Offset, 0f, 0.01f, "PHB-05 初始偏移 = 0");
            }
            N(page.PageCellW, 372.9f, 0.01f, "PHB-05 桌面档有效格宽 = 原版 Flexible itemSize.x **372.9**");
            N(page.PageCellH, 427.9f, 0.01f, "PHB-05 桌面档有效格高 = 原版 Flexible itemSize.y **427.9**");

            // ======================================================== 四、真实 builder：结构与几何
            S("PHB-07/08 真实货架渲染路径：首屏可见格 = BoosterOfferContainer_i（新 builder），无任何 Catalog 格");
            Tr(content != null && MenuCheck.FindChild(content, "CatalogItemShopContainer_0") == null && MenuCheck.FindChild(page.transform, "CatalogItemShopContainer_0") == null, "PHB-07 真实 Packs 页**没有** `CatalogItemShopContainer_*` 节点（⛔ 卡包不再走 Catalog BuildCell）");
            // 视口相交才建：offset 0 时可见 col0..3 = 8 格（col4 起 x≥1984.27 在视口右沿 1919.97 之外）
            int built = 0; for (int i = 0; i < 11; i++) { var cc = content != null ? content.Find("BoosterOfferContainer_" + i) : null; if (cc != null) built++; }
            C(built, 8, "PHB-07 初始偏移 0 时视口内建了 **8** 格（col0..3 × 2 行；col4/5 在视口外不建 —— 原版视口裁剪语义）");
            C(page.OfferCells, 8, "PHB-07 页面读口 `OfferCells` = 8（真实 builder 实建格数）");
            int catalogKids = 0; if (content != null) for (int i = 0; i < content.childCount; i++) if (content.GetChild(i).name.StartsWith("CatalogItemShopContainer_", System.StringComparison.Ordinal)) catalogKids++;
            C(catalogKids, 0, "PHB-07 `Content` 下 Catalog 格数 = 0");
            for (int i = 0; i < built && i < prod.Length; i++)
            {
                var cc = content.Find("BoosterOfferContainer_" + i);
                Tr(cc != null, "PHB-07 第 " + (i + 1) + " 格节点名 `BoosterOfferContainer_" + i + "` 在");
                Tr(cc != null && DrawerNameIn(CatalogItemNamesNo, cc) == null, "PHB-07 第 " + (i + 1) + " 格没有 `ArtPlaceholder` / `Counter` / `InfoHit` 等 Catalog 派件");
            }

            // ---- 首格 idx0 全量：角色/几何/文字样式 ----
            float cx1 = 330.67f + 50f, cy1 = 70.94f + 25f, cw = 372.9f, ch = 427.9f;
            var cell0 = Cell(page, 0);
            Tr(cell0 != null, "PHB-08 前提：首格 `BoosterOfferContainer_0` 在");
            if (cell0 != null)
            {
                var o0 = prod[0];
                RectIs(cell0, cx1, cy1, cx1 + cw, cy1 + ch, 0.4f, "PHB-08 根格 = itemSize **372.9×427.9**（col0,row0：x=330.67+50=380.67 · y=70.94+25=95.94）");
                // background
                var bg = cell0.Find("background");
                Tr(TextureName(bg) == "40K_shop_offer_bg_UM", "PHB-08 `background` 图 = `40K_shop_offer_bg_UM`（🔶 同族原版彩底；实得 `" + TextureName(bg) + "`）");
                RectIs(bg, cx1, cy1, cx1 + cw, cy1 + ch, 1.2f, "PHB-08 `background` 铺满整格 (0,0)→(372.9,427.9)·Simple 拉伸");
                // foreground
                var fg = cell0.Find("foreground");
                Tr(TextureName(fg) == "40K_shop_offer_booster_UM", "PHB-08 `foreground` 图 = 容器 previewSprite `40K_shop_offer_booster_UM`（实得 `" + TextureName(fg) + "`）");
                PxRect rr;
                if (TryRect(fg, out rr))
                {
                    // preserveAspect：1024² 贴图内接布局框 -11.3,-34→383.9,419.5(395.2×453.5) ⇒ 395.2² 竖向居中
                    N(rr.W, cw + 22.6f, 1.5f, "PHB-08 `foreground` 画出来宽 = 布局框宽 395.2（-11.3→383.9，越出根格左右各 11.3 —— 原版如此）");
                    N(rr.H, 395.2f, 1.5f, "PHB-08 `foreground` 正方形立绘 preserveAspect 内接 395.2×453.5 布局框 ⇒ 画高 395.2（居中）");
                    var fgLayout = new PxRect(cx1 + BoosterOfferCell.ForegroundRect.x1, cy1 + BoosterOfferCell.ForegroundRect.y1, cx1 + BoosterOfferCell.ForegroundRect.x2, cy1 + BoosterOfferCell.ForegroundRect.y2);
                    N(rr.CX, fgLayout.CX, 1.0f, "PHB-08 `foreground` 水平中心 = 布局框中心（" + fgLayout.CX.ToString("F2") + "）");
                    N(rr.CY, fgLayout.CY, 1.0f, "PHB-08 `foreground` 垂直中心 = 布局框中心（" + fgLayout.CY.ToString("F2") + "）");
                    N(rr.x1, fgLayout.x1, 1.2f, "PHB-08 `foreground` 左沿 = 布局框左沿 -11.3（相对根格）");
                    N(rr.x2, fgLayout.x2, 1.2f, "PHB-08 `foreground` 右沿 = 布局框右沿 383.9（相对根格）");
                }
                else Tr(false, "PHB-08 `foreground` 量不到渲染矩形（缺图/未建 ⇒ 如实红）");
                Tr(BoosterOfferCell.ForegroundRect.x1 == -11.3f && BoosterOfferCell.ForegroundRect.y1 == -34f && BoosterOfferCell.ForegroundRect.x2 == 383.9f && BoosterOfferCell.ForegroundRect.y2 == 419.5f,
                   "PHB-08 foreground 布局框（入参/契约常量）= 原版 dump (-11.3,-34)→(383.9,419.5)");
                // name-bg
                var nb = cell0.Find("name-bg");
                Tr(nb != null, "PHB-08 `name-bg` 在");
                RectIs(nb, cx1 + 2.5f, cy1 + 270.2f, cx1 + 370.1f, cy1 + 428.9f, 1.2f, "PHB-08 `name-bg` = (2.5,270.2)→(370.1,428.9)（相对根格；高 158.68）");
                var nbq = nb != null ? nb.GetComponent<ImageQuad>() : null;
                Tr(nbq != null && Mathf.Abs(nbq.Tint.a - 0.431f) < 0.012f && Mathf.Abs(nbq.Tint.r) < 0.01f && Mathf.Abs(nbq.Tint.g) < 0.01f && Mathf.Abs(nbq.Tint.b) < 0.01f,
                   "PHB-08 `name-bg` = 无图黑底 alpha **0.431**（实得 rgba " + (nbq != null ? nbq.Tint.r.ToString("F3") + "," + nbq.Tint.g.ToString("F3") + "," + nbq.Tint.b.ToString("F3") + "," + nbq.Tint.a.ToString("F3") : "<null>") + "）");

                // name（父件 = name-bg）
                var nameT = nb != null ? nb.Find("name") : null;
                var nlb = nameT != null ? nameT.GetComponent<Label>() : null;
                Tr(nlb != null, "PHB-08 `name` Label 在（name-bg 子件）");
                if (nlb != null)
                {
                    Tr(nameT.parent == nb, "PHB-08 `name` 的父节点 = `name-bg`（原版层级）");
                    C(nlb.Text, "Ultramarines Booster Pack", "PHB-08 `name` 文本 = 真实派生名 `Ultramarines Booster Pack`");
                    N(Px(nlb, nlb.FontSizeMax), 42f, 0.08f, "PHB-08 `name` fsMax = **42**（原版 auto[10~42]）");
                    N(Px(nlb, nlb.FontSizeMin), 10f, 0.08f, "PHB-08 `name` fsMin = **10**");
                    N(Px(nlb, nlb.FontSizeBase), 46f, 0.12f, "PHB-08 `name` fsBase = **46**");
                    N(nlb.CharSpacing, -3f, 0.02f, "PHB-08 `name` 字距 = **−3**");
                    C(nlb.WrappingMode, 0, "PHB-08 `name` 折行 = **0 (NoWrap)**");
                    C(nlb.VAlignTier, Label.VAlign.Capline, "PHB-08 `name` 垂直档 = **Capline**");
                    Tr(Mathf.Abs(nlb.color.r - 1f) < 0.01f && Mathf.Abs(nlb.color.g - 1f) < 0.01f && Mathf.Abs(nlb.color.b - 1f) < 0.01f && nlb.color.a > 0.99f, "PHB-08 `name` 色 = 白 (1,1,1,1)");
                    PxRect nr;
                    if (TryRect(nameT, out nr))
                    {
                        float wantX1 = cx1 + 13.5f, wantX2 = cx1 + 359.1f, wantY1 = cy1 + 275.6f, wantY2 = cy1 + 329.6f;
                        Tr(nr.x1 >= wantX1 - 4f && nr.x2 <= wantX2 + 4f, "PHB-08 `name` 渲出来横向落在布局框 13.5..359.1 内（实得 " + nr.x1.ToString("F1") + ".." + nr.x2.ToString("F1") + " abs）");
                        Tr(Mathf.Abs(nr.x1 - wantX1) <= 8f, "PHB-08 `name` **Left 对齐**：渲染左沿贴布局框左沿 13.5（实际差 " + Mathf.Abs(nr.x1 - wantX1).ToString("F2") + "px）");
                        Tr(nr.y1 >= cy1 + 270.2f - 6f && nr.y2 <= cy1 + 332f, "PHB-08 `name` 竖向落在 name-bg 上段 270.2..329.6 附近（实得 " + nr.y1.ToString("F1") + ".." + nr.y2.ToString("F1") + " abs）");
                    }
                }
                // type
                var typeT = nb != null ? nb.Find("type") : null;
                var tlb = typeT != null ? typeT.GetComponent<Label>() : null;
                Tr(tlb != null, "PHB-08 `type` Label 在（name-bg 子件）");
                if (tlb != null)
                {
                    Tr(typeT.parent == nb, "PHB-08 `type` 的父节点 = `name-bg`");
                    C(tlb.Text, "Booster Pack", "PHB-08 `type` 文本 = 官方类型词 EN `Booster Pack`");
                    N(Px(tlb, tlb.FontSizeMax), 34f, 0.08f, "PHB-08 `type` fsMax = **34**（原版 auto[10~34]）");
                    N(Px(tlb, tlb.FontSizeMin), 10f, 0.08f, "PHB-08 `type` fsMin = **10**");
                    N(Px(tlb, tlb.FontSizeBase), 36f, 0.12f, "PHB-08 `type` fsBase = **36**");
                    C(tlb.VAlignTier, Label.VAlign.Midline, "PHB-08 `type` 垂直档 = **Midline**");
                    Tr(tlb.WrappingMode != 0, "PHB-08 `type` 折行 = 1（原版 dump 折行=1；实得 mode " + tlb.WrappingMode + "）");
                    Tr(Mathf.Abs(tlb.color.r - 0.717f) < 0.012f && Mathf.Abs(tlb.color.g - 0.717f) < 0.012f && Mathf.Abs(tlb.color.b - 0.717f) < 0.012f && tlb.color.a > 0.99f,
                       "PHB-08 `type` 色 = 灰 (0.717,0.717,0.717,1)（实得 " + tlb.color.r.ToString("F3") + "," + tlb.color.g.ToString("F3") + "," + tlb.color.b.ToString("F3") + "," + tlb.color.a.ToString("F3") + "）");
                    PxRect trr;
                    if (TryRect(typeT, out trr))
                    {
                        float wx1 = cx1 + 13.5f;
                        Tr(trr.x1 >= wx1 - 5f && trr.x2 <= cx1 + 359.1f + 5f, "PHB-08 `type` 横向落在布局框 13.5..359.1 内（实得 " + trr.x1.ToString("F1") + ".." + trr.x2.ToString("F1") + " abs）");
                        Tr(Mathf.Abs(trr.x1 - wx1) <= 8f, "PHB-08 `type` **Left 对齐**：渲染左沿贴布局框左沿 13.5（实际差 " + Mathf.Abs(trr.x1 - wx1).ToString("F2") + "px）");
                        Tr(trr.CY >= cy1 + 320f && trr.CY <= cy1 + 366f, "PHB-08 `type` 竖向位于 325.6..360.6 那一行（Midline；实得中心 " + trr.CY.ToString("F1") + " abs）");
                    }
                }

                // Available Counter（真实无数据 ⇒ 不建）
                Tr(nb != null && nb.Find("Available Counter") == null && MenuCheck.FindChild(cell0, "Available Counter") == null, "PHB-08 真实条目 AvailableMax=0 ⇒ **不建 `Available Counter`**（无假限购）");

                // Price Display Button / Generic UI Button / Price Display / icon / text
                var pb = nb != null ? nb.Find("Price Display Button") : null;
                Tr(pb != null, "PHB-08 `Price Display Button` 在（name-bg 子件）");
                if (pb != null) RectIs(pb, cx1 + 11.3f, cy1 + 364.6f, cx1 + 261.2f, cy1 + 421.3f, 0.8f, "PHB-08 `Price Display Button` 布局框 = (11.3,364.6)→(261.2,421.3)（249.9×56.7，原版 dump 249.88×56.66）");
                var gen = pb != null ? pb.Find("Generic UI Button") : null;
                Tr(gen != null, "PHB-08 `Price Display Button/Generic UI Button` 在");
                Tr(TextureName(gen) == "40K_button", "PHB-08 `Generic UI Button` 底图 = **`40K_button`**（原版 dump；实得 `" + TextureName(gen) + "`）");
                var gq = gen != null ? gen.GetComponent<ImageQuad>() : null;
                Tr(gq != null && Mathf.Abs(gq.Tint.r - 0.902f) < 0.012f && Mathf.Abs(gq.Tint.g - 0.637f) < 0.012f && Mathf.Abs(gq.Tint.b - 0.18f) < 0.012f && gq.Tint.a > 0.98f,
                   "PHB-08 `40K_button` 色 = (0.902,0.637,0.18,1)（原版 m_Color；实得 " + (gq != null ? gq.Tint.r.ToString("F3") + "," + gq.Tint.g.ToString("F3") + "," + gq.Tint.b.ToString("F3") + "," + gq.Tint.a.ToString("F3") : "<null>") + "）");
                PxRect grr;
                if (TryRect(gen, out grr))
                {
                    float btnCx = cx1 + (11.3f + 261.2f) * 0.5f, btnCy = cy1 + (364.6f + 421.3f) * 0.5f;
                    N(grr.CX, btnCx, 1.2f, "PHB-08 `Generic UI Button` 水平中心 = 按钮布局框中心（" + btnCx.ToString("F2") + "）");
                    N(grr.CY, btnCy, 1.2f, "PHB-08 `Generic UI Button` 垂直中心 = 按钮布局框中心（" + btnCy.ToString("F2") + "）");
                    N(grr.W, 489f / 107f * grr.H, 0.6f, "PHB-08 `Generic UI Button` **preserveAspect**：画宽/画高 ≈ 贴图 489/107（" + (grr.W / Mathf.Max(0.01f, grr.H)).ToString("F3") + "）");
                    Tr(grr.W <= 249.9f + 1.2f && grr.H <= 56.7f + 1.2f, "PHB-08 `Generic UI Button` 画心内接于布局框 249.9×56.7（实得 " + grr.W.ToString("F1") + "×" + grr.H.ToString("F1") + "）");
                }
                else Tr(false, "PHB-08 `Generic UI Button` 量不到渲染矩形（底图缺失 ⇒ 如实红）");
                var pd = gen != null ? gen.Find("Price Display") : null;
                Tr(pd != null, "PHB-08 `Price Display` 在（Generic UI Button 子件）");
                if (pd != null) RectIs(pd, cx1 + 20.8f, cy1 + 369.9f, cx1 + 249.8f, cy1 + 416.8f, 0.8f, "PHB-08 `Price Display` 布局框 = (20.8,369.9)→(249.8,416.8)（229.00×46.88 HLG 内容框）");
                var ptxt = pd != null ? pd.Find("text") : null;
                var plb = ptxt != null ? ptxt.GetComponent<Label>() : null;
                Tr(plb != null, "PHB-08 `Price Display/text` Label 在");
                if (plb != null)
                {
                    C(plb.Text, "--", "PHB-08 真实无价报价 ⇒ `text` 实显原版字面 **`--`**（ShopPriceRules.Text）");
                    N(Px(plb, plb.FontSizeMax), 40f, 0.08f, "PHB-08 价签 `text` fsMax = **40**（原版 auto[13.46~40]）");
                    N(Px(plb, plb.FontSizeMin), 13.46f, 0.08f, "PHB-08 价签 `text` fsMin = **13.46**");
                    N(Px(plb, plb.FontSizeBase), 39f, 0.12f, "PHB-08 价签 `text` fsBase = **39**");
                    C(plb.WrappingMode, 0, "PHB-08 价签 `text` NoWrap（折行=0）");
                    C(plb.VAlignTier, Label.VAlign.Capline, "PHB-08 价签 `text` 垂直档 = Capline（原版 Center/Capline）");
                    Tr(Mathf.Abs(plb.color.r - 1f) < 0.01f && Mathf.Abs(plb.color.g - 1f) < 0.01f && Mathf.Abs(plb.color.b - 1f) < 0.01f, "PHB-08 价签 `text` 色 = 白 (1,1,1,1)（原版 dump）");
                    PxRect trr2;
                    if (TryRect(ptxt, out trr2))
                    {
                        float pdCx = cx1 + (20.8f + 249.8f) * 0.5f;
                        N(trr2.CX, pdCx, 3.0f, "PHB-08 无图标（`--`）时价签文字**水平居中**于 Price Display（Center；实得中心 " + trr2.CX.ToString("F1") + " vs " + pdCx.ToString("F1") + "）");
                    }
                }
                Tr(pd != null && pd.Find("icon") == null, "PHB-08 `--` / 无货币 ⇒ **不建 `icon`**（原版 PriceDisplay 文本重载 icon=null；ShopPriceRules 唯一判据）");
                // 原版模板里没有真实数据的件：一律不存在
                string[] absent = { "Timer", "Badge", "New", "TimedOffer", "WebShop Button Square Variant", "Price Icon", "Counter", "ArtPlaceholder", "InfoHit" };
                for (int k = 0; k < absent.Length; k++)
                    Tr(MenuCheck.FindChild(cell0, absent[k]) == null, "PHB-08 真实条目无 `" + absent[k] + "` 节点（原版模板件但无真实数据/非本族 ⇒ 不画/不编）");

                // 其余可见格（1..7）：同一 builder、图从各自报价来、没有缺图占位
                for (int i = 1; i < built && i < prod.Length; i++)
                {
                    var ci = Cell(page, i);
                    var oi = prod[i]; string tg = "PHB-08 可见格 " + (i + 1) + " `" + oi.Name + "`：";
                    Tr(ci != null && ci.childCount > 0, tg + "节点在（BoosterOfferContainer_" + i + "）");
                    if (ci == null) continue;
                    Tr(TextureName(ci.Find("background")) == oi.BackgroundArt, tg + "`background` 贴图 = 报价映射 `" + oi.BackgroundArt + "`（实得 `" + TextureName(ci.Find("background")) + "`）");
                    Tr(TextureName(ci.Find("foreground")) == oi.Art, tg + "`foreground` 贴图 = 报价映射 `" + oi.Art + "`（实得 `" + TextureName(ci.Find("foreground")) + "`）");
                    var ni = ci.Find("name-bg/name"); var nl = ni != null ? ni.GetComponent<Label>() : null;
                    Tr(nl != null && nl.Text == oi.Name, tg + "`name` 显示该真实容器的派生名");
                    var pi = ci.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text"); var pl = pi != null ? pi.GetComponent<Label>() : null;
                    Tr(pl != null && pl.Text == "--", tg + "价签 = `--`");
                    Tr(ci.Find("name-bg/Available Counter") == null, tg + "无假 Available Counter");
                    Tr(ci.Find("foreground") != null && ci.Find("background") != null, tg + "底图/立绘都在（无灰占位）");
                }
                Tr(OfferTempNamesAllAbsent(page), "PHB-08 整页可见格均无 `ArtPlaceholder` 灰占位（真实货架缺图只出声、不冒充）");
            }

            // ======================================================== 五、滚动：真实 11 件都能被建出来（末件在视口外，滚到最右才建）
            S("PHB-07b Flexible 横滚：滚到最右 ⇒ 末件 `BoosterOfferContainer_10` 建出（11 件真实货架）");
            if (gs != null && content != null)
            {
                gs.SetOffset(gs.MaxOffset);
                var last = content.Find("BoosterOfferContainer_10");
                Tr(last != null, "PHB-07b 滚到最右 ⇒ `BoosterOfferContainer_10` 在（第 11 件 = `" + prod[10].Name + "`；col = 10/2 = 5 · row = 10%2 = 0）");
                if (last != null)
                {
                    float ex1 = 330.67f + 50f + 5f * (372.9f + 28f) - gs.MaxOffset;
                    float ey1 = 70.94f + 25f + 0f * (427.9f + 32f);
                    RectIs(last, ex1, ey1, ex1 + 372.9f, ey1 + 427.9f, 0.8f, "PHB-07b 末件在滚后视口内的位置 = 内容坐标 col5,row0 减去偏移 " + gs.MaxOffset.ToString("F2"));
                    var nl = last.Find("name-bg/name"); var nlb2 = nl != null ? nl.GetComponent<Label>() : null;
                    Tr(nlb2 != null && nlb2.Text == prod[10].Name, "PHB-07b 末件 `name` = `" + prod[10].Name + "`（实得 `" + (nlb2 != null ? nlb2.Text : "<null>") + "`）");
                    Tr(TextureName(last.Find("foreground")) == prod[10].Art, "PHB-07b 末件 `foreground` 图 = `" + prod[10].Art + "`（实得 `" + TextureName(last.Find("foreground")) + "`）");
                }
                int builtRight = 0; for (int i = 0; i < 11; i++) if (content.Find("BoosterOfferContainer_" + i) != null) builtRight++;
                Tr(builtRight >= 3 && builtRight < 11, "PHB-07b 最右端只建视口内若干格（实得 " + builtRight + " 格 < 11 ⇒ 真裁剪、不是一次全建）");
                gs.SetOffset(0f);
                N(gs.Offset, 0f, 0.01f, "PHB-07b 回滚到 0");
                Tr(content.Find("BoosterOfferContainer_0") != null && content.Find("BoosterOfferContainer_10") == null || gs.MaxOffset <= 0f, "PHB-07b 回滚后首格回来、末件重新出视口不建");
            }

            // ======================================================== 六、命中分区 + 点击行为（整卡详情 / 价钮硬禁）
            S("PHB-09/10/11 命中分区（整卡 vs 价钮）+ 交易硬禁（点击不买、不记账、不 Waiting、不进 RollPack）+ 整卡开详情");
            var cellHit = Cell(page, 0);
            if (cellHit != null)
            {
                var rtHit = cellHit.Find("raycast target");
                var priceBtnNode = cellHit.Find("name-bg/Price Display Button");
                var priceHitNode = priceBtnNode != null ? priceBtnNode.Find("Hit") : null;
                var wholeWb = rtHit != null ? rtHit.GetComponent<WindowButton>() : null;
                var priceWb = priceHitNode != null ? priceHitNode.GetComponent<WindowButton>() : null;
                Tr(wholeWb != null, "PHB-09 整卡 `raycast target` 上有 `WindowButton`");
                Tr(priceWb != null, "PHB-09 价钮 `Price Display Button/Hit` 上有 `WindowButton`");
                Tr(wholeWb != null && priceWb != null && !ReferenceEquals(wholeWb, priceWb), "PHB-09 整卡与价钮是**两颗独立** WindowButton（互不吞）");
                var wholeQ = rtHit != null ? rtHit.GetComponentInChildren<ImageQuad>(true) : null;
                var priceQ = priceHitNode != null ? priceHitNode.GetComponentInChildren<ImageQuad>(true) : null;
                Tr(wholeQ != null && wholeQ.Tint.a < 0.001f, "PHB-09 整卡命中 quad 透明（原版 Image (1,1,1,0)）");
                Tr(priceQ != null && priceQ.Tint.a < 0.001f, "PHB-09 价钮命中 quad 透明");
                Tr(wholeQ != null && priceQ != null && (priceQ.RenderQueue > wholeQ.RenderQueue), "PHB-09 ★ 价钮命中队列 (" + (priceQ != null ? priceQ.RenderQueue : -1) + ") **严格大于** 整卡 (" + (wholeQ != null ? wholeQ.RenderQueue : -1) + ") ⇒ 价钮区价钮赢");
                PxRect wr;
                RectIs(rtHit, cx1, cy1, cx1 + cw, cy1 + ch, 0.8f, "PHB-09 整卡命中区 = 整格 372.9×427.9（0,0→372.9,427.9）");
                RectIs(priceHitNode, cx1 + 11.3f, cy1 + 364.6f, cx1 + 261.2f, cy1 + 421.3f, 0.8f, "PHB-09 价钮命中区 = Price Display Button 框 (11.3,364.6)→(261.2,421.3)");
                var pl = PointerLayer.Instance;
                Tr(pl != null, "PHB-09 前提：`PointerLayer.Instance` 在");
                if (pl != null)
                {
                    Vector2 wholePt = new Vector2(cx1 + 320f, cy1 + 150f);      // 立绘右下区域：整卡框内、价钮框外
                    var wp = MenuCheck.PointerFramePxFromDesign(wholePt, cellHit);
                    var winWhole = pl.ButtonAt(wp.x, wp.y);
                    Tr(winWhole != null && ReferenceEquals(winWhole, wholeWb), "PHB-09 ★ 点整卡非价钮区 (" + wholePt.x.ToString("F0") + "," + wholePt.y.ToString("F0") + ") ⇒ 命中整卡 `raycast target`（实得 " + (winWhole != null ? winWhole.gameObject.name : "<null>") + "）");
                    Vector2 pricePt = new Vector2(cx1 + (11.3f + 261.2f) * 0.5f, cy1 + (364.6f + 421.3f) * 0.5f);
                    var pp = MenuCheck.PointerFramePxFromDesign(pricePt, cellHit);
                    var winPrice = pl.ButtonAt(pp.x, pp.y);
                    Tr(winPrice != null && ReferenceEquals(winPrice, priceWb), "PHB-09 ★ 点价钮中心 (" + pricePt.x.ToString("F0") + "," + pricePt.y.ToString("F0") + ") ⇒ 命中价钮（不是整卡；实得 " + (winPrice != null ? winPrice.gameObject.name : "<null>") + "）");
                    Vector2 edgePt = new Vector2(cx1 + 262.5f, cy1 + 392f);   // 价钮右沿外 1px 多：回到整卡
                    var ep = MenuCheck.PointerFramePxFromDesign(edgePt, cellHit);
                    var winEdge = pl.ButtonAt(ep.x, ep.y);
                    Tr(winEdge != null && ReferenceEquals(winEdge, wholeWb), "PHB-09 价钮右沿外一点 (" + edgePt.x.ToString("F0") + "," + edgePt.y.ToString("F0") + ") ⇒ 归整卡（两区在价钮框边正确换手）");
                }

                // 硬禁态：Interactable=false + 灰材质；点它什么都不发生
                Tr(priceWb != null && !priceWb.Interactable, "PHB-10 ★ 价钮硬禁用 `Interactable=false`（A4/原版 Selectable.interactable=false）");
                Tr(priceWb != null && priceWb.GrayedForTest, "PHB-10 ★ 价钮套原版灰材质（GrayedForTest=true）");
                Tr(priceWb != null && wholeWb != null && wholeWb.Interactable, "PHB-10 整卡仍可交互（Interactable=true）—— 价格禁掉不影响看详情");
                // ---- 页面读口与数据层：价格/拥有/可付 ----
                C(page.PriceTextForTest(0), "--", "PHB-10 `PriceTextForTest(0)` = `--`（与屏上同一份 PriceTextOf）");
                C(page.PriceTextForTest(1), "--", "PHB-10 `PriceTextForTest(1)` = `--`");
                Tr(page.PriceButtonBlocked(0), "PHB-10 `PriceButtonBlocked(0)` = true");
                Tr(!page.IsOwnedCell(0), "PHB-10 真实容器初始未拥有 ⇒ `IsOwnedCell(0)` = false");
                C(ShopData.OwnedOf(0, 0), 0, "PHB-10 `ShopData.OwnedOf(0,0)` = 0（来自真实 BoosterInventory；不播 `_cards` 假 Owned）");
                C(ShopData.AvailableOf(0, 0), 0, "PHB-10 `ShopData.AvailableOf(0,0)` = 0（无假限购）");
                Tr(!ShopTabPage.CanAfford(0, 0), "PHB-10 `CanAfford(0,0)` = false（unavailable 不能拿固定钱包抵）");
                Tr(!ShopData.SoldOut(0, 0), "PHB-10 `SoldOut(0,0)` = false（无假限购 ⇒ 不是售罄档；是专门的离线未接线档）");
                Tr(!ShopData.NeedsLegendaryConfirm(0, 0), "PHB-10 `NeedsLegendaryConfirm(0,0)` = false（真实卡包不弹卡牌传奇警告）");

                // ---- 点硬禁价钮：什么都不发生 ----
                ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest();
                ShopTabPage.LastWaitingPopup = null; ShopTabPage.LastWaitingPopupHadNoButton = false;
                int trade0 = ShopTabPage.TradeRefusals, priceRef0 = ShopTabPage.PriceRefusals, affordRef0 = ShopTabPage.AffordRefusals, ownRef0 = ShopTabPage.OwnedRefusals;
                int owned0 = ShopData.OwnedOf(0, 0), avail0 = ShopData.AvailableOf(0, 0);
                int invBefore = BoosterOpenOwned.OwnedCount(prod[0].ContainerId);
                page.LastBoosterInfo = null; page.LastBoosterPack = null;
                if (priceWb != null) priceWb.ClickForTest();
                C(ShopTabPage.TradeRefusals - trade0, 0, "PHB-10 ★ 点硬禁价钮 ⇒ 不派发 onClick（TradeRefusals 不增）");
                C(ShopTabPage.PriceRefusals - priceRef0, 0, "PHB-10 没进真钱/不可付拒绝支（根本没派发）");
                C(ShopTabPage.AffordRefusals - affordRef0, 0, "PHB-10 没进买不起拒绝支");
                C(ShopTabPage.OwnedRefusals - ownRef0, 0, "PHB-10 没进已拥有拒绝支");
                Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "PHB-10 ★ …不弹等待窗");
                Tr(page.LastBoosterPack == null && page.LastBoosterInfo == null, "PHB-10 ★ …不开包窗/不开详情窗（价钮被吞在硬禁上）");
                C(ShopData.OwnedOf(0, 0), owned0, "PHB-10 …拥有数不变");
                C(ShopData.AvailableOf(0, 0), avail0, "PHB-10 …Available 不变（⛔ 不扣假限购）");
                C(BoosterOpenOwned.OwnedCount(prod[0].ContainerId), invBefore, "PHB-10 …真实容器库存不变");

                // ---- 绕过按钮直调（脚本/旧入口/弹窗）：数据层仍硬拒、出声、不记账、不进 RollPack ----
                string rClick = page.ClickOfferPrice(0);
                C(rClick, ShopData.BuyTradeNotWired, "PHB-10 ★ 直调 `ClickOfferPrice(0)`（绕过硬禁）⇒ `ShopData.BuyTradeNotWired`");
                C(ShopData.PurchaseSucceeded(rClick), false, "PHB-10 …该哨兵 `PurchaseSucceeded=false`（⛔ 不谎报买到）");
                C(ShopTabPage.TradeRefusals - trade0, 1, "PHB-10 …`TradeRefusals` +1（逐声拒绝）");
                string rBuy = page.Buy(0);
                C(rBuy, ShopData.BuyTradeNotWired, "PHB-10 ★ 直调 `ShopTabPage.Buy(0)` ⇒ 同样 `BuyTradeNotWired`（先于一切旧自拟购买闸）");
                C(ShopTabPage.TradeRefusals - trade0, 2, "PHB-10 …再 +1 = 2");
                C(ShopTabPage.LastTradeRefusedPage, 0, "PHB-10 …拒绝读口 页=0");
                C(ShopTabPage.LastTradeRefusedIndex, 0, "PHB-10 …拒绝读口 件=0");
                Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "PHB-10 …直调也**不开等待窗**（拒绝发生在 DoBuy 等待框之前）");
                Tr(page.LastBoosterPack == null && page.LastBoosterInfo == null, "PHB-10 …直调也不开任何包窗/详情窗（⛔ 不进旧自拟 RollPack）");
                int allOk = 1;
                for (int i = 0; i < prod.Length; i++)
                {
                    string got = ShopData.Buy(0, i);
                    if (got != ShopData.BuyTradeNotWired || ShopData.PurchaseSucceeded(got)) { allOk = 0; Tr(false, "PHB-10 `ShopData.Buy(0," + i + ")` 未返回 BuyTradeNotWired（实得 `" + got + "`）"); }
                }
                C(allOk, 1, "PHB-10 ★ 数据层 `ShopData.Buy(0,i)` 对全部 11 个真实容器一律 `BuyTradeNotWired` 且判失败（⛔ 不扣款/不入库/不进 RollPack）");
                Tr(ShopData.PurchaseSucceeded(ShopData.BuyRealMoney) == false && ShopData.PurchaseSucceeded(ShopData.BuyPriceUnavailable) == false && ShopData.PurchaseSucceeded(ShopData.BuyTradeNotWired) == false,
                   "PHB-10 `BuyTradeNotWired` 与旧真钱/不可用哨兵同属失败档且互不复用");
                for (int i = 0; i < prod.Length; i++)
                {
                    if (ShopData.OwnedOf(0, i) != 0) { Tr(false, "PHB-10 直调后真实容器 #" + i + " 拥有数 ≠ 0"); allOk = 0; }
                    if (ShopData.AvailableOf(0, i) != 0) { Tr(false, "PHB-10 直调后真实容器 #" + i + " Available ≠ 0"); allOk = 0; }
                    if (BoosterOpenOwned.OwnedCount(prod[i].ContainerId) != 0) { Tr(false, "PHB-10 直调后真实库存 `" + prod[i].ContainerId + "` ≠ 0（被扣了！）"); allOk = 0; }
                }
                C(allOk, 1, "PHB-10 ★ 全部直调之后：11 件的 OwnedOf / AvailableOf / 真实 BoosterInventory 库存都仍为 0（无任何记账）");
                Tr(ShopTabPage.LastWaitingPopup == null, "PHB-10 所有直调之后仍无等待窗");

                // ---- 整卡点击 → 现有 BoosterInfoPopup（真实条目详情）----
                if (wholeWb != null)
                {
                    wholeWb.ClickForTest();
                    var pop = page.LastBoosterInfo;
                    Tr(pop != null, "PHB-11 ★ 整卡 `raycast target` 点击 ⇒ 开出 `BoosterInfoPopup`（原版整卡 OnClick→OpenContainer 的复刻入口）");
                    if (pop != null)
                    {
                        C(pop.Page, 0, "PHB-11 弹窗 Page = 0（真实 Packs 页）");
                        C(pop.Index, 0, "PHB-11 弹窗 Index = 0（被点的那一件）");
                        C(pop.ShownTitle, "Ultramarines Booster Pack", "PHB-11 弹窗 Title = 真实派生名（不是旧自编名）");
                        C(pop.ShownPrice, "--", "PHB-11 弹窗价签 = 原版 `--`");
                        C(pop.ShownCategory, "Booster Pack", "PHB-11 弹窗 Category = 官方类型词 `Booster Pack`");
                        var pb2 = pop.BuyButtonForTest;
                        Tr(pb2 != null && !pb2.Interactable && pb2.GrayedForTest, "PHB-11 弹窗价签同样**硬禁 + 灰**（A4 链路在弹窗侧保持）");
                        int popOwned = ShopData.OwnedOf(0, 0), popTrade = ShopTabPage.TradeRefusals, popInv = BoosterOpenOwned.OwnedCount(prod[0].ContainerId);
                        ShopTabPage.LastWaitingPopup = null;
                        int calls0 = pop.BuyCallsForTest;
                        if (pb2 != null) pb2.ClickForTest();
                        C(pop.BuyCallsForTest, calls0, "PHB-11 点弹窗硬禁价签 ⇒ 不派发、不进 `BoosterInfoPopup.Buy`");
                        pop.Buy();
                        C(pop.BuyCallsForTest, calls0 + 1, "PHB-11 直调 `pop.Buy()` ⇒ 进入口计数（随后被真实货架闸挡）");
                        C(ShopData.OwnedOf(0, 0), popOwned, "PHB-11 ★ 直调弹窗 Buy 后拥有数不变");
                        C(BoosterOpenOwned.OwnedCount(prod[0].ContainerId), popInv, "PHB-11 ★ …真实容器库存不变");
                        Tr(ShopTabPage.LastWaitingPopup == null, "PHB-11 …不弹等待窗/不开包窗");
                        C(pop.MissingArt.Count, 0, "PHB-11 弹窗主图（Art/boosterpack 回退）取得到：缺图 0 张");
                        string desc = BoosterInfoPopup.DescFor(prod[0]);
                        Tr(!string.IsNullOrEmpty(desc) && desc.IndexOf("Sautekh", System.StringComparison.Ordinal) < 0 && desc.IndexOf("Ultramarines booster pack", System.StringComparison.OrdinalIgnoreCase) >= 0,
                           "PHB-11 真实条目描述 = 官方说明词条（含 `Ultramarines booster pack`；⛔ 不再套点名 Sautekh 的出厂占位文案）：" + (desc != null ? desc.Substring(0, Mathf.Min(desc.Length, 60)) : "<null>"));
                        pop.Close();
                    }
                }
            }

            // ======================================================== 七、🆕 会话445（SHELL-SHOP-003）：真实已拥有容器 Open(n) → 真开包（单次 Build + 真库存扣1 + 原版五槽）
            S("PHB-12 真实容器已拥有档：官方 `Open (n)` 可点 → 严格真开包（库存 n→n−1，5 槽=BoosterTables.RollPackIds 同 seed，逐次消耗，不落 RollPack）");
            var own0 = ShopData.OwnedOf(0, 0);
            Tr(own0 == 0, "PHB-12 前提：首件真实容器当前未拥有（BoosterInventory 无库存）");
            Tr(page.PriceButtonBlocked(0), "PHB-12 未拥有时价钮硬禁（再确认一次）");
            string phbPrevDir = ShopData.OverrideDir; string phbPrevRoot = SaveCenter.OverrideRoot;
            string phbTmp = "d:/4/_tmp_view/shop_selftest_phb12";
            string phbCid = prod[0].ContainerId; const int phbSeed = 0;   // Page0*1000+Index0
            var phbInvItem = new ContainerItem(phbCid, phbCid);
            BoosterPackOpenWindow phbW1 = null, phbW2 = null;
            try
            {
                // ---- 隔离临时存档：真实容器背包只放本夹具的 2 个 UM 容器，⛔ 不碰玩家真档 ----
                ShopData.OverrideDir = phbTmp; SaveCenter.OverrideRoot = phbTmp;
                InventoryStore.Delete(BoosterInventoryStore.ContainersName); InventoryStore.Delete(BoosterInventoryStore.DropTablesName);
                BoosterInventoryStore.ResetForTest();
                BoosterInventoryStore.EnsureLoaded();
                C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 隔离库存初值：真实容器 `" + phbCid + "` = 0（临时目录 " + phbTmp + "）");
                Inventories.Containers.Add(phbInvItem, 2);
                C(BoosterOpenOwned.OwnedCount(phbCid), 2, "PHB-12 夹具：真实 `Inventories.Containers` 注入 2 个 `" + phbCid + "`（OwnedCount=2）");
                C(ShopData.OwnedOf(0, 0), 2, "PHB-12 ★ `ShopData.OwnedOf(0,0)` = 2（读真实容器背包）");
                Tr(page.IsOwnedCell(0), "PHB-12 `IsOwnedCell(0)` = true（offer 族 GetOwnedCount>0）");
                Tr(!page.PriceButtonBlocked(0), "PHB-12 ★★ 已拥有真实容器 ⇒ `PriceButtonBlocked(0)` = **false**（原版 PriceDisplayButton.Setup 已拥有强可点；不再一律硬禁）");
                C(page.PriceTextForTest(0), Loc.T("MenuShop/ShopContainer/OpenButton").Replace("{0}", "2"), "PHB-12 ★ 价签文本 = 官方 `MenuShop/ShopContainer/OpenButton` 的 `Open (2)`（当前库存 n=2）");
                ShopTabPage.ResetTradeStateForTest();
                page.Setup();
                WindowButton whole0, price0; page.OfferButtonsForTest(0, out whole0, out price0);
                Tr(price0 != null && price0.Interactable && !price0.GrayedForTest, "PHB-12 ★★ 已拥有档重建后：价钮 `WindowButton.Interactable=true` 且**不灰**（原版已拥有档强制可点）");
                Tr(whole0 != null && whole0.Interactable, "PHB-12 整卡命中仍可交互（看详情不受影响）");
                var ownCell0 = Cell(page, 0);
                var otext0 = ownCell0 != null ? ownCell0.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null;
                var olb0 = otext0 != null ? otext0.GetComponent<Label>() : null;
                Tr(olb0 != null && olb0.Text == "Open (2)", "PHB-12 ★ 屏上价签实显 `Open (2)`（实得 `" + (olb0 != null ? olb0.Text : "<null>") + "`）");
                Tr(ownCell0 != null && ownCell0.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") == null, "PHB-12 已拥有档无货币图标（原版文本重载 icon=null）");
                Tr(ownCell0 != null && MenuCheck.FindChild(ownCell0, "Available Counter") == null, "PHB-12 已拥有真实档仍无 Available Counter（无假限购）");

                // ---- 第一次 Open：模拟玩家点已拥有的价钮（真 WindowButton.Click，不直调方法）----
                if (price0 != null) price0.ClickForTest();
                phbW1 = page.LastBoosterPack;
                Tr(phbW1 != null, "PHB-12 ★★★ 已拥有真实容器点 `Open (2)` 价钮 ⇒ `ShopTabPage` 真实 Open 路径开出 `BoosterPackOpenWindow`（`LastBoosterPack` 非空）");
                if (phbW1 != null)
                {
                    Tr(phbW1.OpenedFromRealContainer, "PHB-12 ★★ 开包窗走**严格真容器入口** `OpenedFromRealContainer=true`（不是旧自拟 RollPack 兜底）");
                    C(phbW1.OpenedContainerId, phbCid, "PHB-12 …真实容器 id = `" + phbCid + "`（报价自身 ContainerId）");
                    C(phbW1.Page, 0, "PHB-12 ★ 开包窗 Page=0（真实 Packs）");
                    C(phbW1.Index, 0, "PHB-12 ★ 开包窗 Index=0（被点真实条）—— 单次 Build 用真实下标，不再先默认 0/0 双建");
                    C(phbW1.OpenedSeed, phbSeed, "PHB-12 …开包 seed = Page*1000+Index = 0");
                    C(phbW1.Army, "Ultramarines", "PHB-12 开包窗阵营 = Ultramarines（真实货架首件立绘 UM）");
                    C(phbW1.Cards != null ? phbW1.Cards.Length : -1, 5, "PHB-12 ★★ 开出**5 张**（原版容器 5 槽 dropTableItems）");
                    C(BoosterOpenOwned.OwnedCount(phbCid), 1, "PHB-12 ★★★ 真实库存恰好扣 **1**：2 → 1（只扣一次，无双 Build 重复消费）");
                    C(ShopData.OwnedOf(0, 0), 1, "PHB-12 ★ 扣减后 `OwnedOf(0,0)` = 1（与真实库存一致）");
                    string[] expIds = BoosterTables.RollPackIds(phbCid, 0, phbSeed);
                    bool sameIds = expIds != null && expIds.Length == 5 && phbW1.Cards != null && phbW1.Cards.Length == 5;
                    if (sameIds) for (int k = 0; k < 5; k++) if (phbW1.Cards[k] == null || phbW1.Cards[k].Id != expIds[k]) sameIds = false;
                    Tr(sameIds, "PHB-12 ★★★ 开出的 5 张 id 逐位 == `BoosterTables.RollPackIds(\"" + phbCid + "\",0,seed=0)`（原版 `booster_tables.json` 该容器 5 槽/权重/候选的唯一复算）：期望 [" + string.Join(",", expIds ?? new string[0]) + "] 实得 [" + (phbW1.Cards != null ? string.Join(",", System.Array.ConvertAll(phbW1.Cards, c => c != null ? c.Id : "<null>")) : "<null>") + "]");
                    var legacyIds = System.Array.ConvertAll(BoosterPackOpenWindow.RollPack("Ultramarines", phbSeed), c => c != null ? c.Id : "<null>");
                    bool sameAsLegacy = legacyIds != null && expIds != null && legacyIds.Length == expIds.Length;
                    if (sameAsLegacy) for (int k = 0; k < expIds.Length; k++) if (legacyIds[k] != expIds[k]) sameAsLegacy = false;
                    Tr(!sameAsLegacy, "PHB-12 ★★ 鉴别力：同 seed 旧自拟 `RollPack(\"Ultramarines\",0)` 结果 [" + string.Join(",", legacyIds ?? new string[0]) + "] ≠ 真容器五槽结果（证明不是 RollPack 冒名）");
                    C(ShopTabPage.RealContainerOpens, 1, "PHB-12 读口 `RealContainerOpens` = 1");
                    C(ShopTabPage.RealOpenRefusals, 0, "PHB-12 …`RealOpenRefusals` = 0");
                    C(ShopTabPage.TradeRefusals, 0, "PHB-12 …没走拒绝支 TradeRefusals=0");
                    Tr(ShopTabPage.LastWaitingPopup == null || ShopTabPage.LastWaitingPopup.CurrentState == WindowState.Closed, "PHB-12 …Open 不是购买：不弹等待窗");
                }
                // 首次开包后页面已由 OpenRealOwnedContainer → Setup 刷新：n 2→1 文本应 `Open (1)`，按钮仍可点
                C(page.PriceTextForTest(0), "Open (1)", "PHB-12 ★ 扣减后价签数据读口 = `Open (1)`（n−1 一致）");
                var ownCell1 = Cell(page, 0);
                var otext1 = ownCell1 != null ? ownCell1.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null;
                Tr(otext1 != null && otext1.GetComponent<Label>() != null && otext1.GetComponent<Label>().Text == "Open (1)", "PHB-12 ★ 开包后重建的屏上价签实显 `Open (1)`");
                WindowButton whole1, price1; page.OfferButtonsForTest(0, out whole1, out price1);
                Tr(price1 != null && price1.Interactable && !price1.GrayedForTest, "PHB-12 ★ 扣减后 n=1>0 ⇒ 价钮仍可点、不灰");

                // 关闭开包窗回商店（= 玩家关窗），再点第二次：库存 1→0
                if (phbW1 != null) { try { phbW1.Close(); } catch (System.Exception) { } }
                TryReopenShopForPhaseB(host);
                page = host.PageOf(0);   // 🆕 会话445：全屏开包窗关闭后商店可能经 `Open()` 重建页面实例 ⇒ 重新取当前页（旧引用是已销毁组件）
                Tr(page != null && ReferenceEquals(page, host.PageOf(0)), "PHB-12 （编排）关窗后重新取到当前 Packs 页对象");
                WindowButton whole2, price2; page.OfferButtonsForTest(0, out whole2, out price2);
                Tr(price2 != null && price2.Interactable, "PHB-12 第一次开包窗关闭回商店后：`Open (1)` 价钮仍可交互");
                if (price2 != null) price2.ClickForTest();
                phbW2 = page.LastBoosterPack;
                Tr(phbW2 != null && !ReferenceEquals(phbW2, phbW1), "PHB-12 ★★★ 第二次点 `Open (1)` ⇒ 开出**新的一扇**开包窗（不是旧引用）");
                if (phbW2 != null)
                {
                    Tr(phbW2.OpenedFromRealContainer, "PHB-12 第二次同样走严格真实容器入口");
                    C(phbW2.Cards != null ? phbW2.Cards.Length : -1, 5, "PHB-12 第二次仍 5 张真实容器卡");
                    string[] expIds2 = BoosterTables.RollPackIds(phbCid, 0, phbSeed);
                    bool same2 = expIds2 != null && expIds2.Length == 5 && phbW2.Cards != null && phbW2.Cards.Length == 5;
                    if (same2) for (int k = 0; k < 5; k++) if (phbW2.Cards[k] == null || phbW2.Cards[k].Id != expIds2[k]) same2 = false;
                    Tr(same2, "PHB-12 ★★ 第二次五张 id 逐位 == `RollPackIds(\"" + phbCid + "\",0,0)`（同一真实容器同 seed 可复现）");
                }
                C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 ★★★ 第二次真实库存 1 → 0（共扣 2 = 开两包）");
                C(ShopData.OwnedOf(0, 0), 0, "PHB-12 `OwnedOf(0,0)` = 0（与真实库存一致）");
                C(ShopTabPage.RealContainerOpens, 2, "PHB-12 `RealContainerOpens` = 2");
                C(ShopTabPage.RealOpenRefusals, 0, "PHB-12 `RealOpenRefusals` = 0");
                C(page.PriceTextForTest(0), "--", "PHB-12 ★ 库存归零后价签数据读口回 `--`（非已拥有）");
                Tr(page.PriceButtonBlocked(0), "PHB-12 ★ 库存归零后 `PriceButtonBlocked(0)` = true（回到未拥有硬禁）");
                var ownCellZ = Cell(page, 0);
                var otextZ = ownCellZ != null ? ownCellZ.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text") : null;
                Tr(otextZ != null && otextZ.GetComponent<Label>() != null && otextZ.GetComponent<Label>().Text == "--", "PHB-12 ★ 第二次开包后重建的屏上价签实显 `--`");
                WindowButton wholeZ, priceZ; page.OfferButtonsForTest(0, out wholeZ, out priceZ);
                Tr(priceZ != null && !priceZ.Interactable && priceZ.GrayedForTest, "PHB-12 ★ 库存归零后价钮灰材质 + `Interactable=false`（与未拥有生产态一致）");

                // 无库存第三次：硬禁点击不派发；直调也拒绝，不扣库存、不开窗、不谎报
                if (phbW2 != null) { try { phbW2.Close(); } catch (System.Exception) { } }
                TryReopenShopForPhaseB(host);
                page = host.PageOf(0);   // 同理：第二次关窗重建后重新取当前页
                // 不重置静态计数：保留前两次成功 Open 的 RealContainerOpens=2，用来证明第三次硬禁点击/直调拒绝都没多算成功；TradeRefusals 仍为0。
                page.LastBoosterPack = null;
                WindowButton wholeZ2, priceZ2; page.OfferButtonsForTest(0, out wholeZ2, out priceZ2);
                if (priceZ2 != null) priceZ2.ClickForTest();
                C(ShopTabPage.TradeRefusals, 0, "PHB-12 第三次：硬禁价钮不派发 onClick（TradeRefusals 不增）");
                Tr(page.LastBoosterPack == null, "PHB-12 第三次：没开任何开包窗");
                C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 第三次：真实库存仍 0（不扣成负数）");
                string thirdClick = page.ClickOfferPrice(0);
                C(thirdClick, ShopData.BuyTradeNotWired, "PHB-12 ★ 无库存直调 `ClickOfferPrice(0)` ⇒ `BuyTradeNotWired`（明确拒绝）");
                C(ShopTabPage.TradeRefusals, 1, "PHB-12 …拒绝出声计数 TradeRefusals=1");
                C(ShopTabPage.RealContainerOpens, 2, "PHB-12 …成功开包计数仍 2（没有第三次假开）");
                Tr(page.LastBoosterPack == null, "PHB-12 …仍无开包窗（不谎报）");
                C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 …库存仍 0");
                C(page.Buy(0), ShopData.BuyTradeNotWired, "PHB-12 无库存 `page.Buy(0)` ⇒ `BuyTradeNotWired`（真实条不走旧购买/RollPack）");
                C(ShopData.Buy(0, 0), ShopData.BuyTradeNotWired, "PHB-12 `ShopData.Buy(0,0)` 仍恒拒（Phase C 购买/扣币/入库未接；Open 不是 Buy）");
                C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 数据层 Buy 拒绝后库存仍 0");

                // ---- 失败诚实性：无库存时严格入口直接拒、不生成任何假卡/不扣；非真实条严格入口也拒 ----
                var failWin = BoosterPackOpenWindow.Create(host.Manager);
                try
                {
                    bool ok0 = failWin.ShowOwnedContainer(0, 0);
                    Tr(!ok0 && !failWin.OpenedFromRealContainer && failWin.Cards != null && failWin.Cards.Length == 0,
                       "PHB-12 ★★ 严格入口在真实库存=0 时：返回 false · `OpenedFromRealContainer=false` · `Cards` 为空（⛔ 不生成 RollPack 5 张假卡）");
                    Tr(!string.IsNullOrEmpty(failWin.OpenFailureReason), "PHB-12 …失败原因可观测非空：" + (failWin.OpenFailureReason ?? "<null>"));
                    C(BoosterOpenOwned.OwnedCount(phbCid), 0, "PHB-12 …失败不扣库存（仍 0）");
                }
                finally { try { Object.DestroyImmediate(failWin.gameObject); } catch (System.Exception) { } }
            }
            finally
            {
                try { var op = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterPackOpenWindow>() : null; if (op != null) op.Close(); } catch (System.Exception) { }
                try { TryReopenShopForPhaseB(host); } catch (System.Exception) { }
                try { InventoryStore.Delete(BoosterInventoryStore.ContainersName); InventoryStore.Delete(BoosterInventoryStore.DropTablesName); } catch (System.Exception) { }
                try { BoosterInventoryStore.ResetForTest(); } catch (System.Exception) { }
                SaveCenter.OverrideRoot = phbPrevRoot; ShopData.OverrideDir = phbPrevDir;
                ShopTabPage.ResetTradeStateForTest();
                try { ShopData.ResetForTest(); if (page != null) page.Setup(); } catch (System.Exception) { }
            }

            // ======================================================== 八、夹具验证 builder 的通用规则：限购文案（仅 hasLimit 才画）+ 价格图标随 ShopPriceRules
            S("PHB-13 builder 夹具：`Available Counter` 仅 hasLimit 才建（官方文案 EN/ZH）+ 软币夹具价走 ShopPriceRules（图标/文本/硬禁仍成立）");
            Loc.SetLanguage(AvailableLanguages.English);
            var probeGo = new GameObject("ShopPhaseB_ProbeCell", typeof(RectTransform));
            try
            {
                var probeRoot = probeGo.transform;
                var baseOffer = prod[0];
                var withLimit = baseOffer; withLimit.Available = 3; withLimit.AvailableMax = 5;
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, withLimit, "--", true, false, null, null);
                var availEn = probeRoot.Find("name-bg/Available Counter");
                var albEn = availEn != null ? availEn.GetComponent<Label>() : null;
                Tr(availEn != null && availEn.parent != null && availEn.parent.name == "name-bg", "PHB-13 夹具报价有上限(5)/余量(3) ⇒ 建 `Available Counter`，父节点 = `name-bg`（原版 SetAvailableText 只在 hasLimit 时开）");
                Tr(albEn != null && albEn.Text == "Available: 3/5", "PHB-13 EN 文案 = 官方 `MenuShop/Available` + `: 3/5` ⇒ `Available: 3/5`（实得 `" + (albEn != null ? albEn.Text : "<null>") + "`）");
                // 中英切换重建
                Loc.SetLanguage(AvailableLanguages.Chinese);
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, withLimit, "--", true, false, null, null);
                var availZh = probeRoot.Find("name-bg/Available Counter"); var albZh = availZh != null ? availZh.GetComponent<Label>() : null;
                Tr(albZh != null && albZh.Text == "已拥有的: 3/5", "PHB-13 ZH 文案 = 官方 `MenuShop/Available`（已拥有的）+ `: 3/5`（实得 `" + (albZh != null ? albZh.Text : "<null>") + "`）");
                Tr(albZh != null && albZh.Text.IndexOf("Available", System.StringComparison.Ordinal) < 0, "PHB-13 中文档不再中英混排英文 Available");
                Loc.SetLanguage(AvailableLanguages.English);
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                var zero = baseOffer; zero.Available = 0; zero.AvailableMax = 5;
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, zero, "--", true, false, null, null);
                var albZero = probeRoot.Find("name-bg/Available Counter") != null ? probeRoot.Find("name-bg/Available Counter").GetComponent<Label>() : null;
                Tr(albZero != null && albZero.Text == "Available: 0/5", "PHB-13 余量 0/上限 5 ⇒ `Available: 0/5`（max(0,上限−已购) 不为负；实得 `" + (albZero != null ? albZero.Text : "<null>") + "`）");
                // 无限购（真实条目）不画
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, baseOffer, "--", true, false, null, null);
                Tr(probeRoot.Find("name-bg/Available Counter") == null, "PHB-13 真实报价 AvailableMax=0 ⇒ 夹具重建也不建 Available Counter");

                // 软币夹具：gold 1800（即使这是离线模拟注入）⇒ 文本 N0 `1,800` + 官方小图 gold；但价钮仍硬禁（真实货架规则 ⇒ priceBlocked=true）
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                var priced = baseOffer; priced.Price = ShopPrice.Of(GameCurrency.gold, 1800, ShopPriceSource.OfflineFixtureSimulated);
                string txt = ShopPriceRules.Text(priced.Price);
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, priced, txt, true, false, null, null);
                var pIcon = probeRoot.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon");
                var pText = probeRoot.Find("name-bg/Price Display Button/Generic UI Button/Price Display/text");
                var pLb = pText != null ? pText.GetComponent<Label>() : null;
                C(txt, "1,800", "PHB-13 夹具软币 gold 1800 ⇒ `ShopPriceRules.Text` = N0 `1,800`");
                Tr(pLb != null && pLb.Text == "1,800", "PHB-13 builder 价签文字走 ShopPriceRules（实显 `" + (pLb != null ? pLb.Text : "<null>") + "`）");
                Tr(pIcon != null && TextureName(pIcon) == "40k_topmarquee_currency_gold", "PHB-13 夹具金币价 ⇒ 重建 `icon`，贴图 = `40k_topmarquee_currency_gold`（ShopPriceRules 小图；实得 `" + TextureName(pIcon) + "`）");
                var pWb = probeRoot.Find("name-bg/Price Display Button/Hit") != null ? probeRoot.Find("name-bg/Price Display Button/Hit").GetComponent<WindowButton>() : null;
                Tr(pWb != null && !pWb.Interactable && pWb.GrayedForTest, "PHB-13 ★ 即使夹具给软币价，`priceBlocked=true` 时价钮仍硬禁+灰（真实货架 Phase C 未接线，⛔ 不因注入价变可买）");
                var pIconQ = pIcon != null ? pIcon.GetComponent<ImageQuad>() : null;
                Tr(pIconQ != null, "PHB-13 夹具价格图标 quad 在");
                // 🆕 会话445（SHELL-SHOP-002 同族检查）：BoosterOfferCell 的软币夹具 icon 也必须在底图之上、文字之下（旧码 icon/text 同档 3030；非被遮但层次不严）。
                var pBgQ = probeRoot.Find("name-bg/Price Display Button/Generic UI Button") != null ? probeRoot.Find("name-bg/Price Display Button/Generic UI Button").GetComponent<ImageQuad>() : null;
                Tr(pIconQ != null && pBgQ != null && pLb != null && pIconQ.RenderQueue > pBgQ.RenderQueue && pLb.RenderQueue > pIconQ.RenderQueue,
                   "PHB-13b ★ OfferCell 软币价格图层次：`icon` 队列(" + (pIconQ != null ? pIconQ.RenderQueue : -1) + ") > 价钮底图(" + (pBgQ != null ? pBgQ.RenderQueue : -1) + ") 且 < `text` 队列(" + (pLb != null ? pLb.RenderQueue : -1) + ")（严格三层，不再被底图压住）");
                PxRect pIconR13, pBgR13;
                if (TryRect(pIcon, out pIconR13) && TryRect(probeRoot.Find("name-bg/Price Display Button/Generic UI Button"), out pBgR13))
                {
                    N(pIconR13.CX, 380f + 20.8f + BoosterOfferCell.PriceIconLayoutSide * 0.5f, 1.2f, "PHB-13b OfferCell 软币 icon 中心 x = Price Display 左沿+布局半宽（原版 HLG 左件锚点；×1.2 绕布局中心）");
                    N(pIconR13.CY, 100f + (369.9f + 416.8f) * 0.5f, 1.2f, "PHB-13b OfferCell 软币 icon 中心 y = Price Display 中心（原版 369.9..416.8）");
                    N(pIconR13.W, BoosterOfferCell.PriceIconLayoutSide * BoosterOfferCell.PriceIconVisualScale, 1.5f, "PHB-13b OfferCell icon 视觉边长 = 布局46.88×1.2 = 56.256（原版 dump ×1.2）");
                    Tr(pIconR13.x1 >= pBgR13.x1 - 1.5f && pIconR13.x2 <= pBgR13.x2 + 1.5f, "PHB-13b OfferCell icon 横向完整落在价钮底图面内（x " + pIconR13.x1.ToString("F1") + ".." + pIconR13.x2.ToString("F1") + " vs 底图 " + pBgR13.x1.ToString("F1") + ".." + pBgR13.x2.ToString("F1") + "；纵向原版 ×1.2 溢出约3px但层次在上，完整可见）");
                }
                else Tr(false, "PHB-13b OfferCell 软币 icon/底图 渲染矩形量不到");
                // 已拥有夹具 ⇒ 不画 icon（原版文本重载 icon=null），由真实 Open 路径另测
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, priced, "Open (1)", false, true, null, null);
                Tr(probeRoot.Find("name-bg/Price Display Button/Generic UI Button/Price Display/icon") == null, "PHB-13 已拥有（owned=true）⇒ 即使 Price 可付也不画货币图标（Setup(string) icon=null）");
                // 缺图显式：把立绘/底图名改成不存在 ⇒ 不建 background/foreground 节点 + 出声（不画灰占位）
                for (int k = probeRoot.childCount - 1; k >= 0; k--) Object.DestroyImmediate(probeRoot.GetChild(k).gameObject);
                var broken = baseOffer; broken.Art = "__no_such_art__"; broken.BackgroundArt = "__no_such_bg__";
                int warns = 0; Application.LogCallback hW = (cond, st, type) => { if (type == LogType.Warning && cond != null && cond.Contains("[Shop][BoosterOfferCell]") && cond.Contains("取不到")) warns++; };
                Application.logMessageReceived += hW;
                try { BoosterOfferCell.Build(host, probeRoot, new PxRect(380f, 100f, 752.9f, 527.9f), 0, broken, "--", true, false, null, null); }
                finally { Application.logMessageReceived -= hW; }
                Tr(probeRoot.Find("background") == null && probeRoot.Find("foreground") == null, "PHB-13 缺底图/立绘 ⇒ 该两块**不建**（⛔ 不画灰占位/别的图冒充）");
                Tr(warns >= 2, "PHB-13 缺图显式出声（[Shop][BoosterOfferCell] 取不到 ×" + warns + "，底图+立绘各一条）");
                Tr(probeRoot.Find("name-bg/name") != null && probeRoot.Find("name-bg/Price Display Button") != null, "PHB-13 缺图只影响那两块，名字/价钮等仍建（不整格作废）");
            }
            finally
            {
                Object.DestroyImmediate(probeGo);
                Loc.SetLanguage(AvailableLanguages.English);
                ShopTabPage.ResetOfferCountersForTest();
            }

            // ======================================================== 九、🆕 会话445（SHELL-SHOP-002）：Catalog 价签币种小图完整可见（遮挡回归硬门）
            S("PHB-14 Catalog 价签图标遮挡回归（真实壳 ShopTabPage.BuildCell · fixture Daily Wildcard）：渲染矩形完整落在价钮底图面内 · 底图<icon<文字三层 · 无更高不透明层重叠");
            {
                Loc.SetLanguage(AvailableLanguages.English);
                host.tabButtons.Click(1);
                var pgIcon = host.PageOf(1);
                Tr(pgIcon != null && !pgIcon.IsRealOfferPage, "PHB-14 前提：fixture Daily 页（index1，Catalog BuildCell）拿得到");
                if (pgIcon != null)
                {
                    var offsIcon = ShopData.Offers(1);
                    const int iconSlot = 1;   // Daily Wildcard：非外观件、Owned2、原 gold800；每轮临时改 Price（finally 还原）
                    var savedIconOffer = offsIcon[iconSlot];
                    // 期望字面量独立写死（币种枚举→小图名/当前文化 N0 文本；⛔ 不读 ShopPriceRules.IconArtForDisplay 回显当期望）
                    var iconCases = new[]
                    {
                        new { Cur = GameCurrency.gold,          Amount = 800,  Text = "800",   Art = "40k_topmarquee_currency_gold",       Name = "gold（生产 fixture 原价）" },
                        new { Cur = GameCurrency.blackStones,   Amount = 300,  Text = "300",   Art = "40k_topmarquee_currency_blackstone", Name = "blackStones（夹具注入）" },
                        new { Cur = GameCurrency.gachaTickets,  Amount = 1000, Text = "1,000", Art = "40k_topmarquee_currency_ticket",     Name = "gachaTickets（夹具注入）" },
                        new { Cur = GameCurrency.crystals,      Amount = 250,  Text = "250",   Art = "40k_topmarquee_currency_crystal",    Name = "crystals（夹具注入）" },
                        new { Cur = GameCurrency.energy,        Amount = 45,   Text = "45",    Art = "40k_topmarquee_currency_energy",     Name = "energy（夹具注入）" },
                        new { Cur = GameCurrency.campaignPoints,Amount = 777,  Text = "777",   Art = "40K_genearl_icon_Campaign_points",   Name = "campaignPoints（夹具注入）" },
                    };
                    float cellAbsX = 329.76f + iconSlot * ShopTabPage.CellW;   // Grid col1 row0（桌面档 ×1）
                    float cellAbsY = 127.62f + ShopTabPage.GridPadT;
                    try
                    {
                        bool goldProductionShapeChecked = false;
                        foreach (var ic in iconCases)
                        {
                            bool isGold = ic.Cur == GameCurrency.gold && ic.Amount == 800;
                            if (!isGold)
                            {
                                var patch = offsIcon[iconSlot]; patch.Price = ShopPrice.Of(ic.Cur, ic.Amount, ShopPriceSource.OfflineFixtureSimulated); patch.StrikeThrough = false; offsIcon[iconSlot] = patch;
                                pgIcon.Setup();
                            }
                            string tag = "PHB-14 [" + ic.Name + "]：";
                            var ccat = pgIcon.transform.Find("Packs Scroll View/Viewport/Content/CatalogItemShopContainer_" + iconSlot);
                            Tr(ccat != null, tag + "Catalog 格 `CatalogItemShopContainer_" + iconSlot + "` 在");
                            if (ccat == null) continue;
                            var bgT = ccat.Find("Generic UI Button"); var icT = ccat.Find("Price Icon"); var txT = ccat.Find("Button Text");
                            var bgQ = bgT != null ? bgT.GetComponent<ImageQuad>() : null;
                            var icQ = icT != null ? icT.GetComponent<ImageQuad>() : null;
                            var txL = txT != null ? txT.GetComponent<Label>() : null;
                            Tr(bgQ != null, tag + "前提：价钮底图 `Generic UI Button` quad 在");
                            Tr(icQ != null, tag + "★ `Price Icon` quad 建出来了（由 `ShopPriceRules.IconArtForDisplay` 选的币种小图）");
                            Tr(txL != null, tag + "前提：价格文字 `Button Text` Label 在");
                            if (bgQ == null || icQ == null || txL == null) continue;
                            C(icQ.Texture != null ? icQ.Texture.name : null, ic.Art, tag + "★ 图标贴图 = `" + ic.Art + "`（币种小图）");
                            C(txL.Text, ic.Text, tag + "★ 价格文字 = `" + ic.Text + "`（N0 当前文化 en-US）");
                            PxRect bgR, icR, txR; bool gb = TryRect(bgT, out bgR), gi = TryRect(icT, out icR), gt = TryRect(txT, out txR);
                            Tr(gb && gi && gt, tag + "三类渲染矩形（底图/图标/文字）都量得到");
                            if (!(gb && gi && gt)) continue;
                            // ---- ① 原版锚点/尺寸（dump：icon 104.5,413.2→137.5,446.2 相对 Catalog 格；→ 绝对加格位）----
                            N(icR.x1, cellAbsX + 104.5f, 0.9f, tag + "★ 图标渲染左沿 = 格左 + 原版 dump 104.5（旧错位 86.36 已废）");
                            N(icR.x2, cellAbsX + 137.5f, 0.9f, tag + "★ …右沿 = 格左 + 137.5（布局 33.06²，完整绘制不溢出）");
                            N(icR.y1, cellAbsY + 413.2f, 0.9f, tag + "★ …上沿 = 格顶 + 413.2");
                            N(icR.y2, cellAbsY + 446.2f, 0.9f, tag + "★ …下沿 = 格顶 + 446.2（高 33.06 = Price Display 全高）");
                            // ---- ② 完整落在价钮可见区：价钮底图实际 drawn face（preserveAspect 内接）与 Price Display Button 布局框 ----
                            float btnX1 = cellAbsX + ShopTabPage.CellPrice.x1, btnX2 = cellAbsX + ShopTabPage.CellPrice.x2;
                            float btnY1 = cellAbsY + ShopTabPage.CellPrice.y1, btnY2 = cellAbsY + ShopTabPage.CellPrice.y2;
                            Tr(bgR.W > 100f && bgR.W < (btnX2 - btnX1) && bgR.H > 30f && bgR.H <= (btnY2 - btnY1) + 0.5f, tag + "前提：`40K_button` preserveAspect 实际橙面 " + bgR.W.ToString("F1") + "×" + bgR.H.ToString("F1") + " 内接于布局框 " + (btnX2 - btnX1).ToString("F1") + "×" + (btnY2 - btnY1).ToString("F1"));
                            bool inFace = icR.x1 >= bgR.x1 - 0.6f && icR.x2 <= bgR.x2 + 0.6f && icR.y1 >= bgR.y1 - 0.6f && icR.y2 <= bgR.y2 + 0.6f;
                            Tr(inFace, tag + "★★★ 最终 icon 渲染矩形完整落在**价钮底图橙面**内（icon " + icR.x1.ToString("F1") + "," + icR.y1.ToString("F1") + "→" + icR.x2.ToString("F1") + "," + icR.y2.ToString("F1") + " · 橙面 " + bgR.x1.ToString("F1") + "," + bgR.y1.ToString("F1") + "→" + bgR.x2.ToString("F1") + "," + bgR.y2.ToString("F1") + "；容忍0.6px 取整）｜🧨 旧码 icon 左沿86.36在橙面左沿91.4之外且被底图盖住 ⇒ 红");
                            Tr(icR.x1 >= btnX1 - 0.6f && icR.x2 <= btnX2 + 0.6f && icR.y1 >= btnY1 - 0.6f && icR.y2 <= btnY2 + 0.6f, tag + "★★ …也完整落在 `Price Display Button` 布局框（79.69..255.91 / 412.73..446.17 相对格）内");
                            // ---- ③ 绘制序严格：底图 < 图标 < 文字（原版 GetGraphicsInChildren 顺序：底→icon→text）----
                            Tr(icQ.RenderQueue > bgQ.RenderQueue, tag + "★★★ 图标绘制序(" + icQ.RenderQueue + ") **严格高于**价钮底图(" + bgQ.RenderQueue + ") ⇒ 不再被底图遮挡");
                            Tr(txL.RenderQueue > icQ.RenderQueue, tag + "★★ 价格文字绘制序(" + txL.RenderQueue + ") **严格高于**图标(" + icQ.RenderQueue + ")");
                            // ---- ④ 文字在图标右侧且不相叠（原版 HLG：icon 104.5..137.5 → text 140.8..233.1）----
                            Tr(txR.x1 >= icR.x2 - 0.8f, tag + "★ 价格文字渲染区在图标右侧（icon 右沿 " + icR.x2.ToString("F1") + " ≤ text 左沿 " + txR.x1.ToString("F1") + "；原版 gap≈3.3）");
                            Tr(txR.x1 >= cellAbsX + 140.0f && txR.x2 <= cellAbsX + 233.9f, tag + "★ 文字渲染区落在原版 dump text 布局框 140.8..233.1 内（实得 " + txR.x1.ToString("F1") + ".." + txR.x2.ToString("F1") + " abs）");
                            // ---- ⑤ 遮挡扫描：同格内任何比 icon 高/同队列且不透明的 ImageQuad 都不得与 icon 矩形相交 ----
                            bool blocked = false; string blocker = null;
                            var quads = ccat.GetComponentsInChildren<ImageQuad>(true);
                            for (int qi = 0; qi < quads.Length; qi++)
                            {
                                var q = quads[qi]; if (q == null || q == icQ || !q.gameObject.activeInHierarchy) continue;
                                if (q.RenderQueue < icQ.RenderQueue) continue;
                                if (q.Tint.a <= 0.05f) continue;
                                PxRect qr; if (!TryRect(q.transform, out qr)) continue;
                                bool ov = acrOverlap(qr, icR);
                                if (ov) { blocked = true; blocker = q.name + "@q" + q.RenderQueue; break; }
                            }
                            Tr(!blocked, tag + "★★★ 像素遮挡扫描：无同/更高绘制序的不透明 ImageQuad 与 icon 相交（" + (blocked ? "遮挡物 " + blocker : "零遮挡") + "）");
                            if (isGold) goldProductionShapeChecked = true;
                        }
                        Tr(goldProductionShapeChecked, "PHB-14 生产 fixture `Daily Wildcard`（gold 800 · 未改价首轮）实跑遮挡回归");
                    }
                    finally
                    {
                        offsIcon[iconSlot] = savedIconOffer;
                        pgIcon.Setup();
                    }
                    // ---- 复原后：Daily Wildcard 回到生产 gold800，小图仍完整可见 ----
                    var cFinal = pgIcon.transform.Find("Packs Scroll View/Viewport/Content/CatalogItemShopContainer_" + iconSlot);
                    var icFinal = cFinal != null ? cFinal.Find("Price Icon") : null;
                    C(TextureName(icFinal), "40k_topmarquee_currency_gold", "PHB-14 收尾：夹具全部还原，Daily Wildcard 回到生产 gold800 小图 `40k_topmarquee_currency_gold`");
                    C(TextOf(cFinal != null ? cFinal.Find("Button Text") : null), "800", "PHB-14 收尾：价格文字回到 `800`（夹具零残留）");
                }
                host.tabButtons.Click(0);   // 切回真实 Packs 页供后续收尾
            }

            S("小结：✓ " + _sink.Pass + " · ✗ " + _sink.Fail + "（PHB：真实 11 容器 / Booster Offer Container builder / Packs 页 / 硬禁）");
        }
        finally
        {
            try { var p = host != null && host.Manager != null ? host.Manager.GetOpenWindow<BoosterInfoPopup>() : null; if (p != null) p.Close(); } catch (System.Exception) { }
            try { if (host != null) { try { host.Close(); } catch (System.Exception) { } Object.DestroyImmediate(host.gameObject); } } catch (System.Exception) { }
            ShopTabPage.LastWaitingPopup = prevWaitRef; ShopTabPage.LastWaitingPopupHadNoButton = prevWaitHad;
            ShopTabPage.ResetTradeStateForTest(); ShopTabPage.ResetOwnedAffordForTest(); ShopTabPage.ResetSoldOutForTest();
            ShopData.ResetRealShelfCacheForTest();
            ShopData.DeleteStoreForTest();
            ShopData.ResetForTest();
            ShopData.DeleteStoreForTest();
            Loc.SetLanguage(prevLang); Loc.PersistOverride = prevPersist;
            Thread.CurrentThread.CurrentCulture = prevCulture;
        }
    }

    static readonly string[] CatalogItemNamesNo = { "ArtPlaceholder", "Counter", "InfoHit", "Art", "Name", "Type", "PlaceholderName", "Price Icon" };

    static string DrawerNameIn(string[] names, Transform cell)
    {
        if (cell == null || names == null) return null;
        for (int i = 0; i < names.Length; i++)
        {
            if (cell.Find(names[i]) != null) return names[i];
            if (MenuCheck.FindChild(cell, names[i]) != null) return names[i];
        }
        return null;
    }

    static bool OfferTempNamesAllAbsent(ShopTabPage page)
    {
        var content = page != null ? page.transform.Find("Packs Scroll View/Viewport/Content") : null;
        if (content == null) return false;
        for (int i = 0; i < content.childCount; i++)
        {
            var c = content.GetChild(i);
            if (!c.name.StartsWith("BoosterOfferContainer_", System.StringComparison.Ordinal)) continue;
            if (MenuCheck.FindChild(c, "ArtPlaceholder") != null) return false;
        }
        return true;
    }

    /// <summary>会话445 PHB-12：关掉全屏开包窗后把商店带回前台（= ShopScene.ClosePackAndReopenShop 的只读最小版，不在此处用其私有 Check）。</summary>
    static void TryReopenShopForPhaseB(ShopWindow host)
    {
        if (host == null) return;
        try
        {
            if (host.CurrentState == WindowState.Background) host.TryOpen();
            else if (host.CurrentState == WindowState.Closed && host.Manager != null) host.Manager.OpenWindow(host);
        }
        catch (System.Exception) { }
    }

    static string TextOf(Transform t) { var lb = t != null ? t.GetComponentInChildren<Label>(true) : null; return lb != null ? lb.Text : null; }

    /// <summary>两个设计像素矩形的 AABB 是否有正面积重叠（PHB-14 像素遮挡扫描用）。</summary>
    static bool acrOverlap(PxRect a, PxRect b)
    {
        return a.x1 < b.x2 - 0.05f && b.x1 < a.x2 - 0.05f && a.y1 < b.y2 - 0.05f && b.y1 < a.y2 - 0.05f;
    }

    static bool ShopShow(ShopOffer[] a)
    {
        if (a == null || a.Length == 0) return false;
        for (int i = 0; i < a.Length; i++) if (!a[i].IsRealContainerOffer) return false;
        return true;
    }
}
