// ShopStorefrontManifest.cs — 会话444（B2 Phase B 第一片）：商店**页签 / 页面**的带来源离线 storefront 清单。
//
// ============================ 原版 vs 离线 ============================
//  · 原版：`ShopWindow.SetupTabs` 遍历 `Shops.GetAllStores(Main)`（服务端 LiveOps store）动态建页签；prefab 只序列化一颗母版键。
//    本地拿不到当期 store 快照（见 取证/会话441/shop/商店域静态审计_会话441.md §1.3 / §五）。
//  · 离线（🔶 自己设计（非原版））：这份清单逐页写明 stable id / kind / prefab / term / icon / enabled / 是否 Flexible / 格子 builder / 来源。
//    `ShopData.Pages`、`ShopWindow.ButtonsNow()`、`ShopTabPage` 的 Type / Flexible / 是否画 header 都从它派生（⛔ 不再固定索引瞎配）。
//
// ============================ 当前生产页（4 个真实页签 + 1 颗隐藏母版）============================
//   [0] store.packs   —— 真实卡包货架：原版 `Packs Tab`（根脚本 `BoosterShopTab`，Flexible 两行横滚，无 header 计时）。
//                        数据 = `BoosterOfferShelf`（只读 `booster_tables.json` 的 11 个原版 ShopContainer）。格子 = `BoosterOfferCell`（原版 ShopOfferContainer 版式）。
//                        页签：官方店面标题 `MenuShop/BoosterPackStore`（EN Boosters / ZH 增强包）· 图标 `40K_shop_bt_boosters`（原版母版键同名图）。
//   [1] fixture.daily —— 🔶 离线自编样例（旧 `Daily Shop Tab` 壳 + 自编三件）；原版**没有** `DailyShopTab` 类，真正的 `Gold Tab` 未恢复。
//   [2] fixture.items —— 🔶 离线自编样例（`Item Shop Tab` 壳 + 自编三件）；真实 Cosmetics/Items 目录未恢复。
//   [3] fixture.vip   —— 🔶 离线自编样例（`Card Shop VIP Tab Variant` 壳对齐原版 + 自编两件）；VIP 资格/真实货架 Phase C 未做。
//   母版：`TabButtons.tabButtonPrefab` 克隆的那一颗，照建但关着（不在本清单里；`ShopWindow` 追加）。
//
//   已下线：旧 `cards`（第 0 页 `Card Shop Tab` 的 Catalog 格卖 4 个自编卡包）与旧 `crates`（第 5 页重复 Boosters，共用同一 `_cards` 数组）。
//     `OfflineShopManifest.Cards()` 的 4 件只作未挂载的显式离线样例留档，⛔ 不出现在任何生产可见页。
//   真实 11 件只在 [0] 出现；fixture 页绝不混充原版。
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>🆕 会话444：一页的货源类型。`OriginalPrefabRealShelf` = 原版 prefab + 本地原版数据驱动的真实货架；`OfflineFixtureSample` = 🔶 离线自编样例。</summary>
    public enum ShopStoreKind
    {
        OriginalPrefabRealShelf = 0,
        OfflineFixtureSample = 1,
    }

    /// <summary>🆕 会话444：这一页的格子用哪个 builder 绘制。</summary>
    public enum ShopCellBuilder
    {
        LegacyCatalog = 0,
        BoosterOfferCell = 1,
    }

    /// <summary>🆕 会话444：离线 storefront 清单的一条（每项自带来源与启用位）。</summary>
    public sealed class ShopStorefrontEntry
    {
        /// <summary>稳定 id（离线清单自己的键；⛔ 不是原版远程 store id）。</summary>
        public string StableId;
        /// <summary>诊断用短名（英文）。</summary>
        public string Label;
        public ShopStoreKind Kind;
        /// <summary>原版页 prefab 的根名（`Packs Tab` / `Daily Shop Tab` / `Item Shop Tab` / `Card Shop VIP Tab Variant`）。</summary>
        public string Prefab;
        /// <summary>原版脚本类的等价页签枚举（`WindowTabType`）。</summary>
        public WindowTabType Tab;
        /// <summary>页签标题的官方词条键（`Loc.T` 现取；manifest 显式给，⛔ 不再由固定索引猜）。</summary>
        public string Term;
        /// <summary>页签图标（`Resources/Art/ui_menu/<Icon>`）。</summary>
        public string Icon;
        /// <summary>原版 `LiveOpsEventData.enabled` 对应的离线位。</summary>
        public bool Enabled;
        public string InstId;
        /// <summary>是否 Flexible 两行横滚页（原版 `Packs Tab` 参数）。</summary>
        public bool Flexible;
        /// <summary>Grid 页 `TimeCounter` 第一子件是否文字（仅 fixture 页沿用旧壳参数）。</summary>
        public bool TimerAsText;
        public ShopCellBuilder Builder;
        /// <summary>来源标注：真实（原版 prefab / 本地 SO）或 🔶 离线自编样例。</summary>
        public string Source;
        public string Note;
    }

    public static class ShopStorefrontManifest
    {
        public const string SourceReal = "原版 prefab `Packs Tab`/`BoosterShopTab` + 只读 booster_tables.json 的 11 个原版 ShopContainer";
        public const string SourceFixture = "🔶 自己设计（非原版）· OfflineFixture 离线自编样例（Phase B 未恢复）";

        public static readonly ShopStorefrontEntry[] Entries =
        {
            new ShopStorefrontEntry
            {
                StableId = "store.packs", Label = "Boosters", Kind = ShopStoreKind.OriginalPrefabRealShelf,
                Prefab = "Packs Tab", Tab = WindowTabType.ShopCrates,
                Term = "MenuShop/BoosterPackStore", Icon = "40K_shop_bt_boosters", Enabled = true,
                InstId = "ShopMenu_BoostersButton", Flexible = true, TimerAsText = false,
                Builder = ShopCellBuilder.BoosterOfferCell, Source = SourceReal,
                Note = "真实卡包货架：11 个原版容器（BoosterOfferShelf）· 原版 Booster Offer Container 版式（BoosterOfferCell）· 无 header 计时 · 交易硬禁（Phase C）",
            },
            new ShopStorefrontEntry
            {
                StableId = "fixture.daily", Label = "Daily", Kind = ShopStoreKind.OfflineFixtureSample,
                Prefab = "Daily Shop Tab", Tab = WindowTabType.ShopDaily,
                Term = "MenuShop/ShopItemType/Gold", Icon = "40k_shop_bt_gold", Enabled = true,
                InstId = "ShopMenu_DailyButton", Flexible = false, TimerAsText = true,
                Builder = ShopCellBuilder.LegacyCatalog, Source = SourceFixture,
                Note = "🔶 离线自编样例（3 件）—— 原版没有 DailyShopTab；真正的 Gold Tab（GoldShopTab/Flexible 两行）未恢复",
            },
            new ShopStorefrontEntry
            {
                StableId = "fixture.items", Label = "Items", Kind = ShopStoreKind.OfflineFixtureSample,
                Prefab = "Item Shop Tab", Tab = WindowTabType.ShopItems,
                Term = "MenuShop/ShopItemType/Cosmetics", Icon = "40k_shop_bt_ticket", Enabled = true,
                InstId = "ShopMenu_ItemsButton", Flexible = false, TimerAsText = false,
                Builder = ShopCellBuilder.LegacyCatalog, Source = SourceFixture,
                Note = "🔶 离线自编样例（3 件）—— 真实 Items/Cosmetics 目录与 Card Drawer 未恢复",
            },
            new ShopStorefrontEntry
            {
                StableId = "fixture.vip", Label = "VIP", Kind = ShopStoreKind.OfflineFixtureSample,
                Prefab = "Card Shop VIP Tab Variant", Tab = WindowTabType.ShopVip,
                Term = "MenuShop/VIPCardStore/Title", Icon = "40K_shop_bt_cards_vip", Enabled = true,
                InstId = "ShopMenu_VipButton", Flexible = false, TimerAsText = true,
                Builder = ShopCellBuilder.LegacyCatalog, Source = SourceFixture + "；壳/页头/遮罩按原版 prefab `Card Shop VIP Tab Variant`",
                Note = "🔶 离线自编样例（仅 1 件商品档 VIP Wildcard Bundle；自编假卡包 VIP Booster Cache 已下线未挂载）—— VIP 资格 known/unknown 与真实货架 Phase C 未做",
            },
        };

        /// <summary>把清单转成 `ShopData.Pages`（值拷贝；测试改 `Pages[i].TimerAsText` 不会污染清单正本）。</summary>
        public static ShopData.PageSpec[] BuildPages()
        {
            var arr = new ShopData.PageSpec[Entries.Length];
            for (int i = 0; i < Entries.Length; i++)
            {
                var e = Entries[i];
                ShopData.PageSpec p;
                p.Key = e.Label.ToLowerInvariant();
                p.Label = e.Label; p.Icon = e.Icon; p.TimerAsText = e.TimerAsText; p.Prefab = e.Prefab;
                p.StableId = e.StableId; p.Kind = e.Kind; p.Tab = e.Tab; p.Term = e.Term; p.InstId = e.InstId;
                p.Enabled = e.Enabled; p.Flexible = e.Flexible; p.Builder = e.Builder; p.Source = e.Source; p.Note = e.Note;
                arr[i] = p;
            }
            return arr;
        }

        /// <summary>按稳定 id 找一条清单（找不到 ⇒ null）。</summary>
        public static ShopStorefrontEntry Find(string stableId)
        {
            for (int i = 0; i < Entries.Length; i++) if (Entries[i].StableId == stableId) return Entries[i];
            return null;
        }
    }
}
