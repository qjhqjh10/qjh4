// OfflineShopManifest.cs — 🔶 自己设计（非原版）：离线商店【自编货架】的唯一数据定义处（显式 OfflineFixture 清单）
//
// ============================ 这是什么、不是什么 ============================
//  🔶 本文件 4 + 3 + 3 + 2 = **12 件商品全部是离线模拟 fixture**，不是原版商店数据。
//     原版每个 store 的报价（item.targetId / sku / GameCurrency + Amount / availability / 上架起止 / 标签 / 角标）由服务端
//     LiveOps store 下发（`ShopWindow.SetupTabs → CreateStoreTab`；形状见 `Premium Campaign Store.json` 的 items[]：
//     `{ item.targetId, price{Currency,Amount}, availability, sku }` · 审计 `商店域静态审计_会话441.md` §1.8）。本地唯一真 store
//     实例 `Premium Campaign Store` 属战役高级轨（13 条，真钱 1999），**不是**这五页的价表；其余 store SO 本地没导出。
//     ⇒ 这里的名字 / 类型 / 主图 / 价格 / 拥有数 / 限购 / 折扣 / 奖励**都是我们挑的**（用户边界②：不做真实经济、资源固定 2000）。
//     ⛔ 别把它们改成「原版」口径；原版商店恢复见审计 Phase B（结构）/ Phase C（账本），本文件只是把自编部分**显式降级**为离线清单。
//
//  每个生产条目都能回答四问（`Editor/ShopB2Price_Assert.cs` 全量硬断言）：
//    · Kind   = `ShopOfferKind`（结构闸：只有真实 `Kind == RawCard && Rarity == 4 && Owned == 1` 才弹传奇重复确认）；
//    · Source = `ShopOfferSource.OfflineFixture`（⛔ 不冒充 `OriginalStore`）；
//    · ItemId = 显式空串 `""` + `ItemIdReason`（原版 item.targetId 本地没有 ⇒ 不编造；UM/SW 两件的本地真实**容器** id 另记在
//              既有字段 `ContainerId`，它与「原版 store item id」不是一回事，别混）；
//    · Price  = `ShopPrice{ Currency = 原版 GameCurrency 枚举值, Amount = int, Source = OfflineFixtureSimulated }`
//              （数值与显示规则见 Shell/ShopPrice.cs；⛔ 不再存展示串）。
//  将来真实条目（拿到原始 store 导出后才接）：`Source = OriginalStore`、`ItemId = 原版 targetId`、`Price.Source = OriginalStore`、
//  `Kind` 可为 `RawCard / Cosmetic / BoosterOffer / InAppRM / Currency / Ticket / Wildcard…`；它们**不进本文件**。
//  ⛔ 不改 `Resources/booster_tables.json` 或任何原版提取表；`ContainerId` 只是照那张只读表的事实标注有/无。
//
// ============================ 🆕 会话444（B2 Phase B 第一片）/ 会话447 后这些条目挂在哪 ============================
//  · 🆕 会话447：**生产清单只有 [0] Packs 真实 + [1] Gold 真实 + [2] Items 样例 + [3] VIP 样例**（`ShopStorefrontManifest.ProductionEntries`）。
//    生产第 1 页 = 原版 `Gold Tab`（GoldShopTab / Flexible 两行 / InAppOfferContainer），数据 = `GoldOfferShelf`（官方 `ShopOffers/GoldTier1..5`）。
//  · `Items()` 3 件 → 生产 fixture 页 index 2（`Item Shop Tab` 壳）· `VipMounted()` 1 件（`VIP Wildcard Bundle`）→ index 3（`Card Shop VIP Tab Variant` 壳）；
//    `Vip()` 里的自编假卡包 `VIP Booster Cache` 已下线（未挂载样例）。两页在**生产清单**里仍由 `ShopStorefrontManifest` 标 `OfflineFixtureSample`，⛔ 不冒充原版货架。
//  · `Daily()` 3 件 → 🆕 会话447 起**退出生产清单**（原版没有 DailyShopTab）；只在显式旧样例夹具清单
//    （`ShopStorefrontManifest.LegacyFixtureEntries`，Editor 批处理旧断言用）里挂 index 1；生产货架上不再出现 Daily Gold Cache / Daily Wildcard / Daily Skulls。
//  · `Cards()` 的 4 个自编卡包 → **已从生产页表下线（不再挂载到任何页）**，只保留为本文件的显式离线样例供历史断言 `All()==12` 与对照；
//    生产第 0 页（原版 `Packs Tab` / BoosterShopTab）改由 `BoosterOfferShelf` 的 **11 个真实原版 ShopContainer** 驱动。
//    ⛔ 旧四个自编英文名（Ultramarines/Sautekh/Space Wolves/Leviathan Booster）不得再出现在任何生产可见页。
//
// ============================ 旧展示串 → 数值（保持原数值含义；2026-12-26）============================
//  旧 `ShopData` 的 `ShopOffer.Price` 是展示串；旧 `ShopTabPage.ParsePriceAmount` 从串里抠数字、`CurrencyKeyFor` 按 Type/Name 猜币种。
//  现在金额/币种逐条搬成数值，**含义不变**：
//    "1 800" → gold 1800   · "2 000" → gold 2000   · "2 000" → gold 2000   · "2 200" → gold 2200
//    "1 200" → gold 1200   · "800"   → gold 800    · "600"   → gold 600
//    "300,00" → blackStones 300（旧解析遇逗号截断 ⇒ 300；**不是** 30000，也不是 300.00 的其它币种）
//    "1 000" → gachaTickets 1000 · "600" → gold 600 · "2 400" → gold 2400 · "1 600" → gold 1600
//  旧 `CurrencyKeyFor` 口径：Type=="Ticket" ⇒ 票券（gachaTickets）；Type=="Currency" 且名字含 "Blackstone" ⇒ 黑石（blackStones）；其余 ⇒ gold。
//  ⚠️ 显示格式随之回到原版 `CurrencyValue.ToString()` 的 `N0`（当前文化）：gold 1800 → en/zh "1,800"、gachaTickets 1000 → "1,000"；
//     旧硬编码的空格千分位 "1 800"、葡式 "300,00" 不是原版非真钱格式 ⇒ **属预期的显示变化**。商品名 / Owned / 限购 / 折扣均未动。
//  ⚠️ 自编货架没有一件有证据是真实 IAP 真钱报价（全是软币模拟价）⇒ 全部 `Currency != realMoney`；真钱未知 `--` 只由自检夹具临时注入验证。

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：离线商店自编货架清单（4+3+3+2 = 12 件 OfflineFixture）。判据、旧串→数值映射 → 文件头。</summary>
    public static class OfflineShopManifest
    {
        /// <summary>数据定义处醒目标记（界面不显示它；只作数据/自检口径）。</summary>
        public const string DesignTag = "🔶 自己设计（非原版）· OfflineFixture 离线自编货架";

        const string NoItemReasonBase = "自编离线 fixture：原版报价由服务端 store 下发，本地未导出对应 store SO ⇒ 无原版 item.targetId，显式留空不编造";
        const string NoItemReasonReward = NoItemReasonBase + "；Grants[0].Id 只是奖励发放用的图名/奖励 id，不是商品 itemId";
        const string NoItemReasonVip = "自编离线 VIP fixture：原版 VIPCardShopTab 的 DailyStore SO 未导出 ⇒ 无原版 item.targetId / requiredItem，显式留空不编造";

        static ShopPrice Gold(int amount) { return ShopPrice.Of(GameCurrency.gold, amount, ShopPriceSource.OfflineFixtureSimulated); }
        static ShopPrice BlackStones(int amount) { return ShopPrice.Of(GameCurrency.blackStones, amount, ShopPriceSource.OfflineFixtureSimulated); }
        static ShopPrice GachaTickets(int amount) { return ShopPrice.Of(GameCurrency.gachaTickets, amount, ShopPriceSource.OfflineFixtureSimulated); }

        /// <summary>造一条离线 fixture：强制 `Source = OfflineFixture`、`ItemId = ""` + 必填原因；Kind/Price 都由调用方显式给。
        /// ⛔ `Rarity` 一律 0（卡包不得伪造传奇稀有度；A2 结构闸）。</summary>
        static ShopOffer Fixture(ShopOfferKind kind, string name, string type, string art, ShopPrice price,
                                 int owned, int avail, int availMax, string itemIdReason,
                                 bool timed = false, string newDiscount = null, string containerId = null,
                                 CampaignData.RewardSpec[] grants = null)
        {
            return new ShopOffer(name, type, art, price, owned, avail, availMax, timed, newDiscount, kind)
            {
                Source = ShopOfferSource.OfflineFixture,
                ItemId = "",
                ItemIdReason = itemIdReason,
                ContainerId = containerId,
                Grants = grants,
                Rarity = 0,
            };
        }

        // ============================================================ 第 0 页 / 第 4 页共用：4 个自编卡包（🔶 全部自编）
        //  旧 A439：卡包四件故意不填 `Grants`（容器档 `ContainerOfferData.ShowRewardOnPurchase` 恒 false ⇒ 买完走开包窗，不开领奖窗）。
        //  `Art` 是导入后的菜单图名（`CardArt.MenuUi` 不做空格转换）；原版这两个槽运行期由服务端给，这里借同族里查得到的
        //  `40K_shop_offer_booster_*` 立绘（A439 注）。
        //  `ContainerId` = 容器 `uniqueId`（B143-R4）；Sautekh / Leviathan / VIP 本地没有对应容器 SO ⇒ null 并出声，⛔ 不编 id。
        //  旧 R6/A544 的 `Grants` 图标考证不适用于卡包（它们没有 Grants），保留在下面商品档各条。
        public static ShopOffer[] Cards()
        {
            return new[]
            {
                Fixture(ShopOfferKind.BoosterOffer, "Ultramarines Booster", "Booster Pack", "40K_shop_offer_booster_UM", Gold(1800), 3, 1, 5,
                        NoItemReasonBase + "；本地真实容器 uniqueId 另记 ContainerId=Booster Pack Ultramarines（Resources/booster_tables.json）",
                        newDiscount: "-30%", containerId: "Booster Pack Ultramarines"),
                Fixture(ShopOfferKind.BoosterOffer, "Sautekh Booster", "Booster Pack", "40K_shop_offer_booster_Sautekh", Gold(2000), 0, 2, 5,
                        NoItemReasonBase + "；本地 booster_tables.json 无 Sautekh 族容器 SO ⇒ ContainerId 显式 null",
                        timed: true),
                // 会话442 B2 A2：撤掉此前硬塞的 Rarity=4（卡包不是 RawCardScript 传奇，不得触发卡牌传奇确认）；Fixture 恒 Rarity=0。
                Fixture(ShopOfferKind.BoosterOffer, "Space Wolves Booster", "Booster Pack", "40K_shop_offer_booster_Space_Wolves", Gold(2000), 1, 0, 0,
                        NoItemReasonBase + "；本地真实容器 uniqueId 另记 ContainerId=Booster Pack Space Wolves（Resources/booster_tables.json）",
                        containerId: "Booster Pack Space Wolves"),
                Fixture(ShopOfferKind.BoosterOffer, "Leviathan Booster", "Booster Pack", "40K_shop_offer_booster_leviathan", Gold(2200), 0, 0, 0,
                        NoItemReasonBase + "；本地 booster_tables.json 无 Leviathan 族容器 SO ⇒ ContainerId 显式 null"),
            };
        }

        // ============================================================ 第 1 页：自编 Daily 三件（🔶 全是自编；页壳本身也是自设计，Phase B 再复轨）
        //  `Grants` 的值是我们挑的（形状对位 `ShopOfferDataV2.offerItems`；id 出处 = R6/A544 商品图标判据）：
        //   · `40k_general_icon_currency_gold`：金币 **bigIcon 族**（`CurrencyDrawer.Draw` 主图取 `GetIcon(Large)`；A544 统一到 big 族；数量 150 自编）
        //   · `WildcardUltramarines2`：真 SO 里出现过的 item id（战役奖励表同用；数量 1 / 2 自编）
        //   · `40K_missions_icon_Daily_skulls`：菜单图名（日常任务线同用；数量 5 自编；它不是 `GameCurrency` 币种，价格仍是 gold）
        public static ShopOffer[] Daily()
        {
            return new[]
            {
                Fixture(ShopOfferKind.Currency, "Daily Gold Cache", "Gold Item", null, Gold(1200), 0, 1, 1, NoItemReasonReward, timed: true,
                        grants: new[] { new CampaignData.RewardSpec("40k_general_icon_currency_gold", 150, CampaignData.TierBasic) }),
                Fixture(ShopOfferKind.Wildcard, "Daily Wildcard", "Wildcard", null, Gold(800), 2, 1, 3, NoItemReasonReward,
                        newDiscount: "-50%",
                        grants: new[] { new CampaignData.RewardSpec("WildcardUltramarines2", 1, CampaignData.TierBasic) }),
                Fixture(ShopOfferKind.Currency, "Daily Skulls", "Currency", null, Gold(600), 0, 0, 0, NoItemReasonReward,
                        grants: new[] { new CampaignData.RewardSpec("40K_missions_icon_Daily_skulls", 5, CampaignData.TierBasic) }),
            };
        }

        // ============================================================ 第 2 页：自编 Items 三件（🔶 全是自编）
        //  A544/R6：奖励图标（`RewardWindow.ArtOf` 按 id 取菜单图；与**价签图标**是两回事——价签图标另由 Shell/ShopPrice.cs 按 GameCurrency 币种给）：
        //   · Blackstone Bundle 的 Grants id = `40K_general_icon_currency_blackstone`（原版 `Blackstone` SO 的 bigIcon 原名带空格，导入时归一下划线；数量 100 自编）
        //   · War Chest Ticket 的 Grants id = `40K_icon_ticket_bundle`（原版 `Gacha tickets` SO 的 bigIcon；数量 1 自编）
        //   · Avatar Border: Servo 的 Grants id = `40k_square_border`（菜单图名；数量 1 自编）
        //  价格币种固定：黑石件 = blackStones 300；票券件 = gachaTickets 1000（旧 Type=="Ticket" 那支）；外观件 = gold 600（旧"其余 ⇒ 金"那支）。
        public static ShopOffer[] Items()
        {
            return new[]
            {
                Fixture(ShopOfferKind.Currency, "Blackstone Bundle", "Currency", null, BlackStones(300), 1, 0, 0, NoItemReasonReward,
                        grants: new[] { new CampaignData.RewardSpec("40K_general_icon_currency_blackstone", 100, CampaignData.TierBasic) }),
                Fixture(ShopOfferKind.Ticket, "War Chest Ticket", "Ticket", null, GachaTickets(1000), 0, 0, 0, NoItemReasonReward,
                        grants: new[] { new CampaignData.RewardSpec("40K_icon_ticket_bundle", 1, CampaignData.TierBasic) }),
                Fixture(ShopOfferKind.Cosmetic, "Avatar Border: Servo", "Cosmetic", null, Gold(600), 0, 0, 0, NoItemReasonReward,
                        grants: new[] { new CampaignData.RewardSpec("40k_square_border", 1, CampaignData.TierBasic) }),
            };
        }

        // ============================================================ 第 3 页：自编 VIP 两件（🔶 全是自编；VIP 资格另见 ShopData.CanPurchase，Phase C4 未做）
        //  第 1 件是容器档（BoosterOffer，主图借同族 `40K_shop_offer_booster_generic`；本地无 VIP 容器 SO ⇒ ContainerId null）；
        //  第 2 件是商品档（Wildcard，奖励 `WildcardUltramarines2` × 2 自编）。红包 Price 2400 / 1600 均为 gold 模拟价。
        public static ShopOffer[] Vip()
        {
            return new[]
            {
                Fixture(ShopOfferKind.BoosterOffer, "VIP Booster Cache", "Booster Pack", "40K_shop_offer_booster_generic", Gold(2400), 0, 1, 3,
                        NoItemReasonVip + "；本地无 VIP 容器 SO ⇒ ContainerId 显式 null", timed: true),
                Fixture(ShopOfferKind.Wildcard, "VIP Wildcard Bundle", "Wildcard", null, Gold(1600), 0, 0, 0, NoItemReasonReward,
                        grants: new[] { new CampaignData.RewardSpec("WildcardUltramarines2", 2, CampaignData.TierBasic) }),
            };
        }

        /// <summary>🆕 会话444：VIP 页**实际挂载**的离线样例 —— 只保留 `VIP Wildcard Bundle`（商品档）。
        /// 旧 `Vip()` 第 1 件 `VIP Booster Cache` 是自编「Booster Pack」假卡包（`Kind=BoosterOffer`）且靠 Catalog 格绘制；
        /// 为满足「生产可见页不再用 CatalogBuilder 画任何卡包」，它随旧假卡包页一并**下线**（`Vip()`/`All()` 仍保留作未挂载样例）。
        /// ⚠️ VIP 页因此只剩 1 件（Phase B 其余未完成的如实边界；VIP 资格/真实货架 Phase C）。</summary>
        public static ShopOffer[] VipMounted()
        {
            var all = Vip();
            var keep = new System.Collections.Generic.List<ShopOffer>(all.Length);
            for (int i = 0; i < all.Length; i++) if (all[i].Kind != ShopOfferKind.BoosterOffer) keep.Add(all[i]);
            return keep.ToArray();
        }

        /// <summary>整份清单的新副本（4+3+3+2 = 12 条，按 Cards/Daily/Items/Vip 序）。每次返回全新数组/结构体 ⇒ 自检夹具改运行期表也污染不到清单正本。</summary>
        public static ShopOffer[] All()
        {
            ShopOffer[] a = Cards(), b = Daily(), c = Items(), d = Vip();
            var all = new ShopOffer[a.Length + b.Length + c.Length + d.Length];
            int k = 0;
            for (int i = 0; i < a.Length; i++) all[k++] = a[i];
            for (int i = 0; i < b.Length; i++) all[k++] = b[i];
            for (int i = 0; i < c.Length; i++) all[k++] = c[i];
            for (int i = 0; i < d.Length; i++) all[k++] = d[i];
            return all;
        }
    }
}
