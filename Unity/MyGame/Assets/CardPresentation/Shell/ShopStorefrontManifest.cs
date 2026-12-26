// ShopStorefrontManifest.cs — 会话444（B2 Phase B 第一片）：商店**页签 / 页面**的带来源离线 storefront 清单。
// 🆕 会话447（SHELL-SHOP-001 续）：页 1 换成原版 `Gold Tab`（`GoldShopTab`，Flexible 两行）+ 官方 `ShopOffers/GoldTier1..5`；
//    旧 Daily 自造样例退出生产清单，只在显式「旧样例夹具」模式里保留给既有断言（见下 LegacyFixtureEntries）。
//
// ============================ 原版 vs 离线 ============================
//  · 原版：`ShopWindow.SetupTabs` 遍历 `Shops.GetAllStores(Main)`（服务端 LiveOps store）动态建页签；prefab 只序列化一颗母版键。
//    本地拿不到当期 store 快照（见 取证/会话441/shop/商店域静态审计_会话441.md §1.3 / §五）。
//  · 离线（🔶 自己设计（非原版））：这份清单逐页写明 stable id / kind / prefab / term / icon / enabled / 是否 Flexible / 格子 builder / 来源。
//    `ShopData.Pages`、`ShopWindow.ButtonsNow()`、`ShopTabPage` 的 Type / Flexible / 是否画 header 都从它派生（⛔ 不再固定索引瞎配）。
//
// ============================ 生产页（4 个页签 + 1 颗隐藏母版；`ProductionEntries`）============================
//   [0] store.packs —— 真实卡包货架：原版 `Packs Tab`（根脚本 `BoosterShopTab`，Flexible 两行横滚，无 header 计时）。
//                        数据 = `BoosterOfferShelf`（只读 `booster_tables.json` 的 11 个原版 ShopContainer）。格子 = `BoosterOfferCell`（原版 ShopOfferContainer 版式）。
//                        页签：官方店面标题 `MenuShop/BoosterPackStore`（EN Boosters / ZH 增强包）· 图标 `40K_shop_bt_boosters`（原版母版键同名图）。
//   [1] store.gold  —— 🆕 会话447 真实金币包页：原版 `Gold Tab`（根脚本 `GoldShopTab`，Flexible 两行横滚，无 header / 无 timer PPtr；
//                        取证 `menu_dump_Gold_Tab.txt`）。数据 = `GoldOfferShelf`（官方 `ShopOffers/GoldTier1..5` = 400/900/2000/5250/11500 Gold +
//                        官方 `ShopOffers/Descriptions/GoldPackage`）。格子 = `GoldOfferCell`（原版 `InApp Shop Container` / `InAppOfferContainer` 版式——
//                        该 prefab 的模板名/示例字就是 '2000 Gold' / 'Gold Item'）。真钱 IAP：本地无 IAP 商品表 ⇒ 价签 `--`、灰、硬禁，⛔ 不伪造支付。
//                        页签标题用官方 `MenuShop/RMGoldStore`（EN Currency / ZH 货币；审计 §1.3 与 GoldShopTab 的高置信配对，非远程 store 快照）· 图标 `40k_shop_bt_gold`。
//   [2] fixture.items —— 🔶 显式离线样例（`Item Shop Tab` 壳 + 自编三件）；真实每日选品 / Card Drawer 目录未恢复（B6 仍开放）。
//   [3] fixture.vip   —— 🔶 显式离线样例（`Card Shop VIP Tab Variant` 壳对齐原版 + 自编 1 件）；VIP 资格/真实货架未做。
//   母版：`TabButtons.tabButtonPrefab` 克隆的那一颗，照建但关着（不在本清单里；`ShopWindow` 追加）。
//
// ============================ 旧样例（仅夹具；`LegacyFixtureEntries`）============================
//   `fixture.daily`（旧 `Daily Shop Tab` 壳 + 自编三件）曾是生产页 1 —— 🆕 会话447 起**不再挂生产清单**：原版没有 `DailyShopTab` 类，
//   生产页 1 是真正的 `Gold Tab`。旧自造 Daily/Items/VIP 样例仍保留在 `OfflineShopManifest` 里作显式离线样例数据；
//   旧断言（会话 444/445/446 迁移后的 Catalog 通用机制：Grid/滚动/软边/倒计时/限购/传奇确认/购买落盘/图标遮挡…）继续在
//   **显式夹具模式**下实跑：`SetLegacyFixturePagesForTest(true)` 把 Pages 换回旧的 4 条清单（与改前逐字段相同）。
//
//   🔶 自己设计（非原版 · 仅测试接缝）：Editor **批处理**（会话447 热修起：`#if UNITY_EDITOR` 下按进程命令行 `-batchmode` 纯托管判定，⛔ 不在静态初始化期调 `Application.isBatchMode`）默认用旧样例夹具清单，使既有 Editor 批处理断言（ShopScene/ShellScene/CollectionScene…）
//   在未改动的情况下继续覆盖通用机制；**构建出的 Player / Editor 非批处理运行一律是生产清单**。新断言 `ShopGoldCatalog_Assert`
//   显式 `SetLegacyFixturePagesForTest(false)` 切到生产清单并验收 Gold 真页，结束时 `finally` 还原。
//   ⛔ 生产清单里没有 Daily 自造样例；Items/VIP 仍是显式 `OfflineFixtureSample`，不冒充原版。
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>一页的货源类型。`OriginalPrefabRealShelf` = 原版 prefab + 本地原版数据/官方词条驱动的真实货架；`OfflineFixtureSample` = 🔶 离线自编样例。</summary>
    public enum ShopStoreKind
    {
        OriginalPrefabRealShelf = 0,
        OfflineFixtureSample = 1,
    }

    /// <summary>这一页的格子用哪个 builder 绘制。</summary>
    public enum ShopCellBuilder
    {
        LegacyCatalog = 0,
        BoosterOfferCell = 1,
        /// <summary>🆕 会话447：原版 `InApp Shop Container`（`InAppOfferContainer`）版式 —— Gold Tab 真页。</summary>
        GoldInAppOfferCell = 2,
    }

    /// <summary>离线 storefront 清单的一条（每项自带来源与启用位）。</summary>
    public sealed class ShopStorefrontEntry
    {
        /// <summary>稳定 id（离线清单自己的键；⛔ 不是原版远程 store id）。</summary>
        public string StableId;
        /// <summary>诊断用短名（英文）。</summary>
        public string Label;
        public ShopStoreKind Kind;
        /// <summary>原版页 prefab 的根名（`Packs Tab` / `Gold Tab` / `Item Shop Tab` / `Card Shop VIP Tab Variant`）。</summary>
        public string Prefab;
        /// <summary>原版脚本类的等价页签枚举（`WindowTabType`；Gold 复用既有槽位值——枚举本体不在本域白名单）。</summary>
        public WindowTabType Tab;
        /// <summary>页签标题的官方词条键（`Loc.T` 现取；manifest 显式给，⛔ 不再由固定索引猜）。</summary>
        public string Term;
        /// <summary>页签图标（`Resources/Art/ui_menu/<Icon>`）。</summary>
        public string Icon;
        /// <summary>原版 `LiveOpsEventData.enabled` 对应的离线位。</summary>
        public bool Enabled;
        public string InstId;
        /// <summary>是否 Flexible 两行横滚页（原版 `Packs Tab` / `Gold Tab` 参数）。</summary>
        public bool Flexible;
        /// <summary>Grid 页 `TimeCounter` 第一子件是否文字（仅 fixture 页沿用旧壳参数）。</summary>
        public bool TimerAsText;
        public ShopCellBuilder Builder;
        /// <summary>来源标注：真实（原版 prefab / 本地 SO / 官方词条）或 🔶 离线自编样例。</summary>
        public string Source;
        public string Note;
    }

    public static class ShopStorefrontManifest
    {
        public const string SourceReal = "原版 prefab `Packs Tab`/`BoosterShopTab` + 只读 booster_tables.json 的 11 个原版 ShopContainer";
        public const string SourceGold = "原版 prefab `Gold Tab`/`GoldShopTab` + 官方词条 ShopOffers/GoldTier1..5 · ShopOffers/Descriptions/GoldPackage · MenuShop/ShopItemType/Gold；价格/艺术资源无本地真值（🔶 不编）";
        public const string SourceFixture = "🔶 自己设计（非原版）· OfflineFixture 离线自编样例（B6 Catalog 真卡面未恢复）";

        /// <summary>旧 `fixture.daily` 页的 Note（只出现在夹具模式）。</summary>
        const string NoteLegacyDaily = "🔶 离线自编样例（3 件）—— 原版没有 DailyShopTab；仅夹具模式挂载，生产页 1 已是原版 Gold Tab（GoldShopTab/Flexible 两行）";

        /// <summary>🆕 会话447：生产清单（4 条）。[0] Packs 真实卡包 · [1] Gold 真实金币包 · [2]/[3] 显式离线样例。</summary>
        public static readonly ShopStorefrontEntry[] ProductionEntries =
        {
            new ShopStorefrontEntry
            {
                StableId = "store.packs", Label = "Boosters", Kind = ShopStoreKind.OriginalPrefabRealShelf,
                Prefab = "Packs Tab", Tab = WindowTabType.ShopCrates,
                Term = "MenuShop/BoosterPackStore", Icon = "40K_shop_bt_boosters", Enabled = true,
                InstId = "ShopMenu_BoostersButton", Flexible = true, TimerAsText = false,
                Builder = ShopCellBuilder.BoosterOfferCell, Source = SourceReal,
                Note = "真实卡包货架：11 个原版容器（BoosterOfferShelf）· 原版 Booster Offer Container 版式（BoosterOfferCell）· 无 header 计时 · 无价 -- 硬禁（Phase C 账本已接，生产报价 0/11）",
            },
            new ShopStorefrontEntry
            {
                StableId = "store.gold", Label = "Gold", Kind = ShopStoreKind.OriginalPrefabRealShelf,
                Prefab = "Gold Tab", Tab = WindowTabType.ShopDaily,
                Term = "MenuShop/RMGoldStore", Icon = "40k_shop_bt_gold", Enabled = true,
                InstId = "ShopMenu_GoldButton", Flexible = true, TimerAsText = false,
                Builder = ShopCellBuilder.GoldInAppOfferCell, Source = SourceGold,
                Note = "真实金币包页（GoldShopTab ↔ Gold Tab）：官方 GoldTier1..5 = 400/900/2000/5250/11500 Gold · 原版 InAppOfferContainer 版式（GoldOfferCell）· 无 header/计时 · 真钱 IAP 无本地价 ⇒ -- 灰硬禁（不假支付）",
            },
            new ShopStorefrontEntry
            {
                StableId = "fixture.items", Label = "Items", Kind = ShopStoreKind.OfflineFixtureSample,
                Prefab = "Item Shop Tab", Tab = WindowTabType.ShopItems,
                Term = "MenuShop/ShopItemType/Cosmetics", Icon = "40k_shop_bt_ticket", Enabled = true,
                InstId = "ShopMenu_ItemsButton", Flexible = false, TimerAsText = false,
                Builder = ShopCellBuilder.LegacyCatalog, Source = SourceFixture,
                Note = "🔶 离线自编样例（3 件）—— 真实每日选品/Cosmetics 目录与原版 Card Drawer 卡面仍未恢复（B6 开放）",
            },
            new ShopStorefrontEntry
            {
                StableId = "fixture.vip", Label = "VIP", Kind = ShopStoreKind.OfflineFixtureSample,
                Prefab = "Card Shop VIP Tab Variant", Tab = WindowTabType.ShopVip,
                Term = "MenuShop/VIPCardStore/Title", Icon = "40K_shop_bt_cards_vip", Enabled = true,
                InstId = "ShopMenu_VipButton", Flexible = false, TimerAsText = true,
                Builder = ShopCellBuilder.LegacyCatalog, Source = SourceFixture + "；壳/页头/遮罩按原版 prefab `Card Shop VIP Tab Variant`",
                Note = "🔶 离线自编样例（仅 1 件商品档 VIP Wildcard Bundle；自编假卡包 VIP Booster Cache 已下线未挂载）—— VIP 资格 known/unknown 与真实货架未做",
            },
        };

        /// <summary>🆕 会话447：旧 4 条夹具清单（= 会话 444–446 的生产清单，逐字段相同）。只在 `SetLegacyFixturePagesForTest(true)` 时生效。</summary>
        public static readonly ShopStorefrontEntry[] LegacyFixtureEntries =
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
                Note = NoteLegacyDaily,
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

        // 默认：Editor 批处理（旧断言宿主）走显式夹具清单；Player / Editor 非批处理 = 生产清单。理由/边界见文件头。
        // 🆕 会话447 热修（MainMenuScene.Run 实跑抓到）：**⛔ 绝不能在静态字段初始化器 / .cctor 里调 `Application.isBatchMode`** ——
        //   `ShopData` 的静态字段 `Pages = ShopStorefrontManifest.BuildPages()` 首次被触碰是在 `ShopWindow` 的 MonoBehaviour 构造函数里
        //   （`AddComponent<ShopWindow>()` → `new ShopWindow()` → `ShopData.Pages`）⇒ Unity 抛
        //   `UnityException: get_isBatchMode is not allowed to be called from a MonoBehaviour constructor` → `ShopStorefrontManifest..cctor` 失败
        //   → `ShopData..cctor` TypeInitializationException → 商店窗没有 Tab，随后切页 NRE。ShopScene 宿主先碰 ShopData 于非构造路径所以没炸。
        //   修法：字段只给托管默认值（零 Unity API）；**首次读属性时**才判定，且判定本身也**不碰任何 UnityEngine.Application 实例 API**：
        //   · `#if UNITY_EDITOR`（仅编辑器编译；Player 构建里整段不编入 ⇒ 真 Player 永远走生产清单，含 headless/-batchmode）：
        //     读 `System.Environment.GetCommandLineArgs()` 里的 `-batchmode`（Unity Editor 批处理宿主 `Unity.exe -batchmode -quit -executeMethod …`
        //     的实际启动参数；纯托管，静态初始化 / MonoBehaviour 构造期调用合法）。等价于旧 `Application.isBatchMode` 的 Editor 批处理语义：
        //     Editor 批处理 ⇒ true（旧样例夹具清单）；Editor 非批处理 ⇒ false（生产清单）。
        //   · 显式测试接缝 `SetLegacyFixturePagesForTest` 仍可强制切换（先写值并置已解析，不再探测）。
        static bool _legacyFixturePages;        // 解析后的值（字段初始化器 = 托管默认 false，⛔ 不调 Unity API）
        static bool _legacyFixtureResolved;     // 是否已解析 / 已被测试接缝显式赋值

        /// <summary>Editor 批处理默认判定（纯托管，懒解析一次）。⛔ 别改回 `UnityEngine.Application.isBatchMode` 的字段初始化器/cctor 调用。</summary>
        static bool ResolveLegacyFixtureDefault()
        {
#if UNITY_EDITOR
            try
            {
                string[] args = System.Environment.GetCommandLineArgs();
                if (args != null)
                    for (int i = 0; i < args.Length; i++)
                    {
                        string a = args[i];
                        if (!string.IsNullOrEmpty(a) && string.Equals(a, "-batchmode", System.StringComparison.OrdinalIgnoreCase)) return true;
                    }
            }
            catch (System.Exception) { }
            return false;
#else
            return false;   // Player 构建（含正常启动 / headless / -batchmode）恒生产清单；旧样例夹具只由 Editor 批处理或显式测试接缝启用
#endif
        }

        /// <summary>当前生效的是不是旧样例夹具清单（仅 Editor 批处理默认 true；Player 恒 false；测试接缝可显式覆盖）。</summary>
        public static bool LegacyFixturePagesForTest
        {
            get
            {
                if (!_legacyFixtureResolved) { _legacyFixturePages = ResolveLegacyFixtureDefault(); _legacyFixtureResolved = true; }
                return _legacyFixturePages;
            }
        }

        /// <summary>当前生效清单（生产 4 条 / 夹具 4 条）。既有读口名字保持不变。</summary>
        public static ShopStorefrontEntry[] Entries { get { return LegacyFixturePagesForTest ? LegacyFixtureEntries : ProductionEntries; } }

        /// <summary>🆕 会话447（🔶 仅测试接缝）：切换 Pages 用生产清单还是旧样例夹具清单，并原地重写 `ShopData.Pages`。
        /// 只应在自建商店窗之前调用；新 Gold/Catalog 断言在 try/finally 里切生产再还原。Player 构建永不走这里。</summary>
        public static void SetLegacyFixturePagesForTest(bool legacy)
        {
            _legacyFixturePages = legacy;
            _legacyFixtureResolved = true;     // 会话447：显式接缝优先级最高，不再做批处理默认探测
            var built = BuildPages();
            var pages = ShopData.Pages;
            if (pages == null) return;
            for (int i = 0; i < pages.Length && i < built.Length; i++) pages[i] = built[i];
        }

        /// <summary>把当前生效清单转成 `ShopData.Pages`（值拷贝；测试改 `Pages[i].TimerAsText` 不会污染清单正本）。</summary>
        public static ShopData.PageSpec[] BuildPages()
        {
            var entries = Entries;
            var arr = new ShopData.PageSpec[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                ShopData.PageSpec p;
                p.Key = e.Label.ToLowerInvariant();
                p.Label = e.Label; p.Icon = e.Icon; p.TimerAsText = e.TimerAsText; p.Prefab = e.Prefab;
                p.StableId = e.StableId; p.Kind = e.Kind; p.Tab = e.Tab; p.Term = e.Term; p.InstId = e.InstId;
                p.Enabled = e.Enabled; p.Flexible = e.Flexible; p.Builder = e.Builder; p.Source = e.Source; p.Note = e.Note;
                arr[i] = p;
            }
            return arr;
        }

        /// <summary>按稳定 id 找一条当前生效清单（找不到 ⇒ null）。</summary>
        public static ShopStorefrontEntry Find(string stableId)
        {
            var entries = Entries;
            for (int i = 0; i < entries.Length; i++) if (entries[i].StableId == stableId) return entries[i];
            return null;
        }
    }
}
