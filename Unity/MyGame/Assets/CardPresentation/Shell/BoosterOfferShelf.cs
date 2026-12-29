// BoosterOfferShelf.cs — 会话444（B2 Phase B 第一片）：**真实卡包货架**的数据源。
//
// ============================ 它是什么 / 不是什么 ============================
//  · 来源（唯一）：`Assets/RuleEngine/Resources/booster_tables.json`（只读；由 `工具/gen_booster_tables.py` 从
//    `d:/2/新解包资源/assets_full` 的 `ShopContainer` / `DropTableItem` 两类 SO 逐字段转写）经 `Shell/BoosterTables.cs` 的口读进来。
//    ⇒ **全部 11 个真实容器**（不是手抄名字；`BoosterTables.Containers` 的数组序先转成可读的家族序，见 `FamilyRank`）。
//  · 每个货架项保留原版容器行的溯源字段：`ContainerId`(= uniqueId / row.id) · `ContainerArmy`(= cardArmy) · `ContainerTypeCode` · `SlotIds`(5 个 dropTableItems) ·
//    `LegendaryId` · `PreviewSprite` · `ContainerNameKey` · `ContainerSrc`（→ 原 `.json` 文件）· `Art` / `BackgroundArt` 及其证据档位。
//  · ⛔ 这不是「原版商店报价记录」：原版每个 store 上哪些包、卖何币种/金额、限购几次、何时上架/下架、Badge/Timer 文案，
//    全在服务器 LiveOps store（`ShopWindow.SetupTabs → CreateStores`；本地唯一真 store 是 `Premium Campaign Store`，属战役高级轨）。
//    ⇒ 本文件只重建「本地有原始资产证据」的部分：真实容器 + 官方词条派生的显示名 + 同族原版图的模拟映射。
//
// ============================ 🔶 自己设计（非原版）逐条 ============================
//  🔶 离线派生显示名：容器 SO 只有通用 `nameKey`（`MenuShop/ShopItemType/BoosterPack`）或空串（传奇变体），
//     远程 store 的具体商品标签本地查不到 ⇒ `Name` 用**官方词条**拼：`Armies/<Faction>`（或 UM 扩展的官方标题
//     `Item_Description/BoosterPackTitleUltramarinesExpansion1`）+ `MenuShop/ShopItemType/BoosterPack`，传奇变体前置 `Card_Rarity/Legendary`。
//     每条的 `NameSource = OfflineDerived`、`NameEvidence` 写明所用键。⛔ 不把自编名冒充原版 store 标签。
//  🔶 报价：原版价格/限购/上架期本地查不到 ⇒ `Price = ShopPrice.Unavailable(OfflineUnavailable)`（只印原版字面 `--`），
//     `AvailableMax=0`（无假 Available Counter）、`Timed=false` / `NewDiscount=null`（无假倒计时/折扣）、无 Badge。
//     🆕 会话446（Phase C）：改问 `OfflineBoosterPriceBook.TryGetTradablePrice`（只认带证据的原版 store 报价）。
//     会话446 全量查证后生产真表 = 空（见 `Shell/OfflineShopLedger.cs` 文件头）⇒ `TradeBlockReason` 仍非空、`Price` 仍 unavailable，
//     `ShopData.Buy` 仍回 `BuyTradeNotWired`（不扣款/不入库/不扣假限购/不进 RollGen）；只有将来补进带证据报价的那件才带价并走真实离线账本。
//     ⛔ 本文件永不写死任何价格数字。
//  🔶 立绘映射（foreground）：优先用容器行自己的 `previewSprite`（去 `Resources/Art/boosterpack|ui_menu` 找同名原版图）。
//     该行为空（或指到未导入的图）时才按**同族原版立绘**模拟映射，并在 `ArtSource` 标明：
//        Ultramarines → `40K_shop_offer_booster_UM`（容器行 previewSprite 实读，存在）
//        Ultramarines Expansion → `40K_shop_offer_booster_UM_Expansion_1`（同族原版立绘名；🔶 证据档位：中·命名同族+扩展 1）
//        Goff → `40K_shop_offer_booster_Ork`（容器行 previewSprite 写的是 `..._Goff`，该图本地未导入；ArmyIcons / BoosterPackAssets 都把 Goff 归 Orks ⇒ 用原版 Ork 立绘，🔶 中·同阵营）
//        Goff Expansion → `40K_shop_offer_booster_Ork_Expansion`（同上 + 扩展立绘，🔶 中·同阵营同扩展）
//        Emperors Children → `40K_shop_offer_booster_Emperors_Children`（🔶 中·同阵营立绘同名）
//        Space Wolves → `40K_shop_offer_booster_Space_Wolves`（🔶 高·同阵营立绘同名）
//  🔶 底图映射（background）：原版 `background` 是运行期 `LoadAsset(offer, BackgroundImage)`，容器 SO 行没有此字段 ⇒ 按阵营同族原版底图模拟：
//        UM / UM 扩展 → `40K_shop_offer_bg_UM` · Goff / Goff 扩展 → `40K_shop_offer_bg_Goff` · EC → `40K_shop_offer_bg_Emperors_Children` · SW → `40K_shop_offer_bg_SW`
//        （都是 `Resources/Art/ui_menu/` 里已导入的原版 `40K_shop_offer_bg_*`；🔶 模拟映射，不称原版该商品的 BackgroundImage）。
//  🔶 展示顺序：原版 store 的排序在服务端 ⇒ 这里按「阵营组 → 普通先于传奇 → 基础先于扩展」排（UM 基础包排第 0）。
//  ⛔ 不修改 `booster_tables.json` / 任何原版提取表；本文件只读。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🆕 会话444：真实卡包货架（原版 11 个 ShopContainer → 可上架的 ShopOffer）。判据/自设计 → 文件头。</summary>
    public static class BoosterOfferShelf
    {
        public const int ExpectedContainers = 11;
        public const int ExpectedDropTables = 34;
        public const int ExpectedSlots = 5;

        /// <summary>🔶 自己设计（非原版）：真实容器在离线版**仍不能购买**的原因（会话446：Phase C 交易引擎已在 `OfflineShopLedger` 接通，
        /// 但**本容器没有带证据的原版 store 报价（币种+金额）** ⇒ 价格闸保留 `--` 硬禁；⛔ 不编价、不扣款、不入库）。</summary>
        public const string TradeBlockReasonText =
            "🔶 Phase C 离线真实交易引擎已就绪（OfflineShopLedger：真实钱包扣款→真实容器入库→回读确认/回滚），但本容器在原版 store 的报价（币种+金额）本地查不到、"
            + "没有带证据的价格真源 ⇒ 价格闸保持 `--` 硬禁：不编造价格、不扣款、不入库、不扣假限购、不谎报买到";

        const string ArtSourcePreview = "container.previewSprite";
        const string ArtSourceDerived = "🔶 OfflineDerivedFamilyArt（同族原版立绘模拟映射）";
        const string BgSourceDerived = "🔶 OfflineDerivedFamilyBackground（同族原版底图模拟映射；容器 SO 行无 BackgroundImage 字段）";

        enum PackFamily { Ultramarines = 0, UltramarinesExpansion = 1, Goff = 2, GoffExpansion = 3, EmperorsChildren = 4, SpaceWolves = 5, Unknown = 6 }

        struct Parsed { public PackFamily Family; public bool Legendary; }
        struct RowInfo { public BoosterContainerRow Row; public Parsed Parsed; public int Group, Legend, Exp; }

        static string TermOr(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key) || !Loc.HasAnyTerm(key)) return fallback;
            string v = Loc.T(key);
            return string.IsNullOrEmpty(v) ? fallback : v.Trim();
        }

        /// <summary>立绘/底图取图（只读）：先 `CardArt.MenuUi`（ui_menu→ui_deck→ui 三级），再 `Resources/Art/boosterpack/`（16 张原版立绘）。
        /// 两处都没有 ⇒ null（调用方出声；⛔ 不拿别的图冒充）。</summary>
        public static Texture2D OfferArtTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var t = CardArt.MenuUi(name);
            if (t != null) return t;
            return Resources.Load<Texture2D>("Art/boosterpack/" + name);
        }

        static Parsed Parse(string id)
        {
            var p = new Parsed { Family = PackFamily.Unknown, Legendary = false };
            if (string.IsNullOrEmpty(id)) return p;
            string core = id.StartsWith("Booster Pack ") ? id.Substring("Booster Pack ".Length) : id;
            if (core.StartsWith("Legendary "))
            {
                p.Legendary = true;
                core = core.Substring("Legendary ".Length);
            }
            switch (core)
            {
                case "Ultramarines": p.Family = PackFamily.Ultramarines; break;
                case "Ultramarines Expansion": p.Family = PackFamily.UltramarinesExpansion; break;
                case "Goff": p.Family = PackFamily.Goff; break;
                case "Goff Expansion": p.Family = PackFamily.GoffExpansion; break;
                case "Emperors Children": p.Family = PackFamily.EmperorsChildren; break;
                case "Space Wolves": p.Family = PackFamily.SpaceWolves; break;
                default: p.Family = PackFamily.Unknown; break;
            }
            return p;
        }

        static int GroupOf(PackFamily f)
        {
            switch (f)
            {
                case PackFamily.Ultramarines:
                case PackFamily.UltramarinesExpansion: return 0;
                case PackFamily.Goff:
                case PackFamily.GoffExpansion: return 1;
                case PackFamily.EmperorsChildren: return 2;
                case PackFamily.SpaceWolves: return 3;
                default: return 9;
            }
        }

        static bool IsExp(PackFamily f)
        {
            return f == PackFamily.UltramarinesExpansion || f == PackFamily.GoffExpansion;
        }

        // ---- 官方词条键（逐个经 official_loc_13lang.json 现读核对；值随 Loc.Current 语档）----
        static string BaseNameKey(PackFamily f)
        {
            switch (f)
            {
                case PackFamily.Ultramarines: return "Armies/Ultramarines";
                case PackFamily.UltramarinesExpansion: return "Item_Description/BoosterPackTitleUltramarinesExpansion1";
                case PackFamily.Goff: return "Armies/Goff";
                case PackFamily.GoffExpansion: return "Armies/BeastSnaggas";
                case PackFamily.EmperorsChildren: return "Armies/EmperorsChildren";
                case PackFamily.SpaceWolves: return "Armies/SpaceWolves";
                default: return null;
            }
        }

        static string BaseNameFallback(PackFamily f)
        {
            switch (f)
            {
                case PackFamily.Ultramarines: return "Ultramarines";
                case PackFamily.UltramarinesExpansion: return "Avenging Son Expansion";
                case PackFamily.Goff: return "Orks";
                case PackFamily.GoffExpansion: return "Beast Snaggas";
                case PackFamily.EmperorsChildren: return "Emperor's Children";
                case PackFamily.SpaceWolves: return "Space Wolves";
                default: return "";
            }
        }

        static string DescriptionKey(PackFamily f)
        {
            switch (f)
            {
                case PackFamily.Ultramarines: return "Item_Description/BoosterPackExplanationUltramarines";
                case PackFamily.UltramarinesExpansion: return "Item_Description/BoosterPackExplanationUltramarinesExpansion1";
                case PackFamily.Goff: return "Item_Description/BoosterPackExplanationGoff";
                case PackFamily.GoffExpansion: return "Item_Description/BoosterPackExplanationGoffExpansion";
                case PackFamily.EmperorsChildren: return "Item_Description/BoosterPackExplanationEmperorsChildren";
                case PackFamily.SpaceWolves: return "Item_Description/BoosterPackExplanationSpaceWolves";
                default: return null;
            }
        }

        /// <summary>🔶 离线派生显示名（官方阵营名/官方标题 + 官方类型词；传奇变体前置官方 `Card_Rarity/Legendary`）。
        /// 返回同时给出证据串（供 `ShopOffer.NameEvidence`）。</summary>
        public static string DerivedName(PackFamilyProxy fam, bool legendary, out string evidence)
        {
            var f = (PackFamily)(int)fam;
            string baseKey = BaseNameKey(f);
            string baseName = TermOr(baseKey, BaseNameFallback(f));
            string typeWord = TermOr("MenuShop/ShopItemType/BoosterPack", "Booster Pack");
            string std = baseName + " " + typeWord;
            if (legendary)
            {
                evidence = "🔶 离线派生显示名 = Card_Rarity/Legendary + " + (baseKey ?? "<raw id>") + " + MenuShop/ShopItemType/BoosterPack";
                return TermOr("Card_Rarity/Legendary", "Legendary") + " " + std;
            }
            evidence = "🔶 离线派生显示名 = " + (baseKey ?? "<raw id>") + " + MenuShop/ShopItemType/BoosterPack";
            return std;
        }

        /// <summary>公开的家族枚举镜像（只给自检构造派生名期望用；与内部 `PackFamily` 同序）。</summary>
        public enum PackFamilyProxy { Ultramarines = 0, UltramarinesExpansion = 1, Goff = 2, GoffExpansion = 3, EmperorsChildren = 4, SpaceWolves = 5, Unknown = 6 }

        static void ForegroundFor(BoosterContainerRow row, PackFamily fam, out string art, out string source)
        {
            string preview = row != null ? row.previewSprite : null;
            if (!string.IsNullOrEmpty(preview) && OfferArtTexture(preview) != null)
            {
                art = preview; source = ArtSourcePreview; return;
            }
            string fallback;
            switch (fam)
            {
                case PackFamily.Ultramarines: fallback = "40K_shop_offer_booster_UM"; break;
                case PackFamily.UltramarinesExpansion: fallback = "40K_shop_offer_booster_UM_Expansion_1"; break;
                case PackFamily.Goff: fallback = "40K_shop_offer_booster_Ork"; break;
                case PackFamily.GoffExpansion: fallback = "40K_shop_offer_booster_Ork_Expansion"; break;
                case PackFamily.EmperorsChildren: fallback = "40K_shop_offer_booster_Emperors_Children"; break;
                case PackFamily.SpaceWolves: fallback = "40K_shop_offer_booster_Space_Wolves"; break;
                default: fallback = null; break;
            }
            if (!string.IsNullOrEmpty(fallback) && OfferArtTexture(fallback) != null)
            {
                art = fallback;
                source = string.IsNullOrEmpty(preview)
                       ? ArtSourceDerived
                       : ArtSourceDerived + "；容器 previewSprite=`" + preview + "` 本地未导入 ⇒ 改同族原版立绘";
                return;
            }
            art = "";
            source = "Missing：容器 previewSprite=`" + (preview ?? "") + "` 无图且无同族原版映射 ⇒ 不画立绘（⛔ 不拿别的图冒充）";
        }

        static string BackgroundFor(PackFamily fam)
        {
            switch (fam)
            {
                case PackFamily.Ultramarines:
                case PackFamily.UltramarinesExpansion: return "40K_shop_offer_bg_UM";
                case PackFamily.Goff:
                case PackFamily.GoffExpansion: return "40K_shop_offer_bg_Goff";
                case PackFamily.EmperorsChildren: return "40K_shop_offer_bg_Emperors_Children";
                case PackFamily.SpaceWolves: return "40K_shop_offer_bg_SW";
                default: return null;
            }
        }

        /// <summary>按**当前语言**构建整份真实卡包货架（11 件）。读只读表；表缺/坏 ⇒ 出声 + 空数组（⛔ 不静默、不编假货）。</summary>
        public static ShopOffer[] Build()
        {
            var rows = BoosterTables.Containers;
            if (rows == null || rows.Length == 0)
            {
                Debug.LogError("[Shop][BoosterOfferShelf] `booster_tables.json` 取不到容器（" + (BoosterTables.LoadError ?? "未知原因")
                               + "）⇒ 真实卡包货架为空（⛔ 不拿自编 fixture 冒充真实货架）");
                return new ShopOffer[0];
            }
            int drops = BoosterTables.DropTables != null ? BoosterTables.DropTables.Length : 0;
            if (rows.Length != ExpectedContainers || drops != ExpectedDropTables)
                Debug.LogWarning("[Shop][BoosterOfferShelf] 只读表计数与契约不符：containers=" + rows.Length + "（期望 " + ExpectedContainers
                                 + "）· dropTables=" + drops + "（期望 " + ExpectedDropTables + "）⇒ 按实际行数上架并如实出声");

            var list = new List<RowInfo>(rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null || string.IsNullOrEmpty(r.id)) { Debug.LogWarning("[Shop][BoosterOfferShelf] 第 " + i + " 行容器无 id ⇒ 跳过"); continue; }
                var p = Parse(r.id);
                if (p.Family == PackFamily.Unknown)
                    Debug.LogWarning("[Shop][BoosterOfferShelf] 容器 `" + r.id + "` 的家族认不出 ⇒ 显示名回落原始 SO 名（🔶 离线派生）");
                if (r.slots == null || r.slots.Length != ExpectedSlots)
                    Debug.LogWarning("[Shop][BoosterOfferShelf] 容器 `" + r.id + "` 的 slots = " + (r.slots != null ? r.slots.Length : 0) + "（期望 5，原版 `dropTableItems` 五槽）");
                list.Add(new RowInfo { Row = r, Parsed = p, Group = GroupOf(p.Family), Legend = p.Legendary ? 1 : 0, Exp = IsExp(p.Family) ? 1 : 0 });
            }
            // 🔶 展示顺序（离线自定；原版 store 排序在服务端）：阵营组 → 普通先于传奇 → 基础先于扩展 → id 字典序稳定。
            list.Sort((a, b) =>
            {
                int c = a.Group.CompareTo(b.Group); if (c != 0) return c;
                c = a.Legend.CompareTo(b.Legend); if (c != 0) return c;
                c = a.Exp.CompareTo(b.Exp); if (c != 0) return c;
                return string.CompareOrdinal(a.Row.id, b.Row.id);
            });

            string typeWord = TermOr("MenuShop/ShopItemType/BoosterPack", "Booster Pack");
            var outp = new ShopOffer[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var ri = list[i]; var row = ri.Row; var fam = ri.Parsed.Family;
                string name, nameEvidence;
                if (fam == PackFamily.Unknown)
                {
                    name = (ri.Parsed.Legendary ? TermOr("Card_Rarity/Legendary", "Legendary") + " " : "") + row.id;
                    nameEvidence = "🔶 离线派生（家族认不出 ⇒ 原样用容器 SO m_Name）";
                }
                else name = DerivedName((PackFamilyProxy)(int)fam, ri.Parsed.Legendary, out nameEvidence);

                string fgArt, fgSource;
                ForegroundFor(row, fam, out fgArt, out fgSource);
                if (string.IsNullOrEmpty(fgArt))
                    Debug.LogWarning("[Shop][BoosterOfferShelf] ⚠️ 真实容器 `" + row.id + "` 没有可用的立绘：" + fgSource);
                string bgArt = BackgroundFor(fam);
                string bgSource = BgSourceDerived;
                if (!string.IsNullOrEmpty(bgArt) && CardArt.MenuUi(bgArt) == null)
                {
                    Debug.LogWarning("[Shop][BoosterOfferShelf] ⚠️ 真实容器 `" + row.id + "` 的底图 `" + bgArt + "` 在 Resources/Art/ui_menu 取不到 ⇒ 只出声，不画灰占位冒充");
                    bgSource = "Missing：`" + bgArt + "` 取不到";
                    bgArt = null;
                }

                // 🆕 会话446（Phase C）：真实报价闸 —— 只认 `OfflineBoosterPriceBook` 的带证据可付报价（生产表为空 ⇒ 两件都保持 no-price）。
                ShopPrice offerPrice; string offerPriceEvidence;
                bool hasVerifiedPrice = OfflineBoosterPriceBook.TryGetTradablePrice(row.id, out offerPrice, out offerPriceEvidence);
                if (!hasVerifiedPrice) { offerPrice = ShopPrice.Unavailable(ShopPriceSource.OfflineUnavailable); offerPriceEvidence = null; }

                var o = new ShopOffer(name, typeWord, fgArt, offerPrice, 0, 0, 0, false, null, ShopOfferKind.BoosterOffer)
                {
                    Source = ShopOfferSource.OriginalContainerDerived,
                    ItemId = "",
                    ItemIdReason = "原版 store item.targetId 在远端 LiveOps store（本地未导出）；本地只有原版 ShopContainer 的 uniqueId，已记在 ContainerId",
                    ContainerId = row.id,
                    NameSource = ShopNameSource.OfflineDerived,
                    NameEvidence = nameEvidence,
                    TypeSource = ShopNameSource.OfficialTerm,
                    TypeEvidence = "MenuShop/ShopItemType/BoosterPack（通用类型词；容器 nameKey 原值保留在 ContainerNameKey）",
                    BackgroundArt = bgArt,
                    BackgroundSource = bgSource,
                    ArtSource = fgSource,
                    ContainerArmy = row.army,
                    ContainerTypeCode = row.containerType,
                    ContainerNameKey = row.nameKey ?? "",
                    LegendaryId = row.legendary ?? "",
                    PreviewSprite = row.previewSprite ?? "",
                    ContainerSrc = row.src ?? "",
                    SlotIds = row.slots != null ? (string[])row.slots.Clone() : new string[0],
                    DescriptionTerm = DescriptionKey(fam),
                    TradeBlockReason = hasVerifiedPrice ? null : TradeBlockReasonText,
                    PriceEvidence = offerPriceEvidence,
                    Rarity = 0,
                    StrikeThrough = false,
                };
                outp[i] = o;
            }
            return outp;
        }

        /// <summary>🆕 会话469（N-05 残留）：旧官方容器行 `cardArmy` 为 0 时（原版 4 个传奇变体 SO 如此），
        /// 用该容器 5 个槽位指向的官方 `DropTableItem.army` 推「这一包装的是哪个阵营」：五槽必须**全部**给出同一个非 0 值才采用，否则返回 0（不猜）。
        /// 实读证据（`booster_tables.json`）：Booster Pack Legendary Ultramarines / Legendary Ultramarines Expansion → 五槽 army 全 10（Ultramarines）；
        /// Legendary Goff / Legendary Goff Expansion → 全 20（Goff）；其余 7 个官方容器 row.army 本就非 0 且与掉落表一致。
        /// ⚠️ 仅供「开包窗展示身份」（卡背/SDF/卡包 prefab/armyText/cue）派生；不改写 <see cref="Build"/> 产出的 `ContainerArmy`（仍是原版行值，`ShopPhaseBAssert` PHB-01 逐行对 row.army）。</summary>
        public static int DerivedCardArmy(string containerId)
        {
            BoosterContainerRow row;
            if (string.IsNullOrEmpty(containerId) || !BoosterTables.TryGetContainer(containerId, out row) || row == null) return 0;
            if (row.army > 0) return row.army;
            if (row.slots == null || row.slots.Length == 0) return 0;
            int army = 0;
            for (int i = 0; i < row.slots.Length; i++)
            {
                BoosterDropTableRow t;
                if (!BoosterTables.TryGetDropTable(row.slots[i], out t) || t == null || t.army <= 0) return 0;
                if (army == 0) army = t.army;
                else if (army != t.army) return 0;       // 五槽阵营不一致 ⇒ 推不出单一阵营，不硬塞
            }
            return army;
        }

        /// <summary>把官方说明词条（含 `<br>`/`<b>` 标签）清成 `BoosterInfoPopup.Descripton` 可排的纯文本（保留换行）。</summary>
        public static string CleanOfficialText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("<br><br>", "\n\n").Replace("<br>", "\n").Replace("<b>", "").Replace("</b>", "").Trim();
        }
    }
}
