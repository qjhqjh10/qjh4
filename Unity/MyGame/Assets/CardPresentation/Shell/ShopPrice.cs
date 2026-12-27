// ShopPrice.cs — 商店报价的**数值模型**（Amount + 原版 GameCurrency 枚举）与原版显示/可购性规则
//
// ============================ 原版真值（2026-12-26 现读，⛔ 不是估的）============================
//  · 数据形状：`CurrencyValue`（d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/CurrencyValue.cs:5-16 ·
//    out_il2csharp/Assembly-CSharp/CurrencyValue.cs:13-16）= `{ GameCurrency Currency; int Amount; }`；
//    枚举数值 → 本工程既有 `CardPresentation.GameCurrency`（Shell/Inventory.cs:1653-1657，原版 dump TypeDefIndex 957 逐值照抄）：
//      gold=0 · crystals=10 · blackStones=20 · realMoney=30 · free=40 · unavailable=50 ·
//      raidMedals=60 · gachaTickets=70 · campaignPoints=71 · energy=72。
//  · 文本：`CurrencyValue.ToString()`（CurrencyValue.cs:22-33 / il2csharp 同名）：
//      realMoney 以外的币种 = `Amount.ToString("N0", LocalizationManager.mCurrentCulture)`；
//      realMoney = `(Amount / 100.0f).ToString("F2", culture)` —— 但**报价格不走这一支**（见下一条）。
//  · 报价格 `PriceDisplayButton.Setup(IShopOffer)`（out_cpp2il_dev_ilspy/PriceDisplayButton.cs:52-145）：
//      · `GetOwnedCount(shopElement) > 0` ⇒ `Interactable = true` + `Setup(string.Format(Loc("MenuShop/ShopContainer/OpenButton"), n))`（已拥有档在 ShopTabPage，不在本格式器）；
//      · 否则 `flag = !(availability>0 && 已购>=availability) && price.HasEnoughCurrency()`；
//      · `price.Currency != realMoney` ⇒ `priceDisplay.Setup(price)`、`Interactable = flag`；
//      · `price.Currency == realMoney` ⇒ `iapData = shopElement.GetIapData()`；
//        `buttonText = (iapData != null && iapData.Price != null) ? iapData.Price : "--"`；`Interactable = flag && iapData != null`。
//    ⇒ 真钱报价显示的是 **IAP 明细里的本地化价格串**（如商店区域价），不是 `Amount/100`、也绝不套金币图标；没有就印 `--`。
//  · `PriceDisplay.Setup(CurrencyValue)`（out_il2csharp/Assembly-CSharp/PriceDisplay.cs:64-80 ·
//    decomp_full/PriceDisplay__Setup.c:21-43）：`value == null` 或 `ToCurrency(value.Currency) == null` 或 `Currency == free`
//    ⇒ `SetupFree()`；否则 `Setup(value.ToString(), currency.GetIcon(IconSize.Small))` —— **价格图标取小图标档 `IconSize.Small`**。
//  · `PriceDisplay.SetupFree()`（out_cpp2il_dev_ilspy/PriceDisplay.cs:70-78）：`GetTranslation("MainMenu/Free")` ⇒ `Setup(translation)`（icon = null ⇒ icon 件 SetActive(false)）。
//    官方词条（Resources/official_loc_13lang.json 现读）：`MainMenu/Free` EN `Free` / ZH `免费`。
//  · `PriceDisplay.Setup(string buttonText, Sprite iconSprite = null)`（out_cpp2il_dev_ilspy/PriceDisplay.cs:20-54）：
//      `text = buttonText ?? "--"`；`if (useStrikeThrough) text = text.Insert(0, "<s>")`（**只插开头、不闭合**；TMP `<s>` 是开关式）；
//      `icon.gameObject.SetActive(iconSprite != null); icon.sprite = iconSprite;` ⇒ 文本重载（含 Free / Owned / Open / 真钱串）**不画图标**。
//  · `CurrencyValue.HasEnoughCurrency()`（CurrencyValue.cs:45-60）：realMoney / free 恒 true；其余查 `InventoryManager.HasEnough(ToCurrency(Currency), Amount)`（原版扣款在 `InventoryManager.Add(currency, -price)`）。
//    🆕 会话446（Phase C）：真实容器离线交易在 `Shell/OfflineShopLedger.cs` 做**真扣款/真入库/回退/回读**（真实 `Wallet` + `Inventories.Containers`）；`ShopPriceRules.CanAfford` 仍只判不扣。
//
// ============================ 图标（价格图标 = Currency.GetIcon(IconSize.Small)）============================
//  本地 `Currency` SO 只有三份（grep `"smallIcon"` assets_full 全库 3 命中），smallIcon 逐字段实读：
//    · Crystals     （type 10）smallIcon `40k_topmarquee_currency_crystal`     （GUID 1eaee2ed6b7e34146a92a2d886660889 → 该 sprite；见 Shell/CurrencyNames.cs:34-43）
//    · Blackstone   （type 20）smallIcon `40k_topmarquee_currency_blackstone`  （GUID e7af3237ed78b3c44a4ad914a7bafc8d）
//    · Gacha tickets（type 70）smallIcon `40k_topmarquee_currency_ticket`     （GUID a6372675b606846798904ab2a1b63a13）
//  其余币种本地**没有** Currency SO 可读字段，按现有证据分档（⛔ 别把 bigIcon 那族 `40k_general_icon_currency_*` 拿来当价格图标）：
//    · gold(0)：`40k_topmarquee_currency_gold` —— 原版 `Catalog Item Shop Container` 的 `Price Display > icon` 出厂图就是它
//      （R6_A544商品图标判据.md §二：90×90 小族）；SO 本地缺。
//    · energy(72)：`40k_topmarquee_currency_energy` —— 同族命名 + 资源已在 `Resources/Art/ui_menu/`；既有 `MainMenuRuntime.EnergySpec` 同用此名；SO 本地缺。
//    · campaignPoints(71)：`40K_genearl_icon_Campaign_points` —— 既有 `MainMenuRuntime.CounterSpecs` 给顶栏 `CurCampaignPoints` 的小图标就是它
//      （原版 `CampaignPoints` 类有 smallIcon/bigIcon 字段，但导出的 Points SO 没带图，⛔ 不能称 SO 直读）。
//    · raidMedals(60)：**本地查不到小图标**（MainMenuRuntime.cs:2135-2140 记录：全 assets_full 搜 medal/raid/league/rank 无该币种图）
//      ⇒ `IconArtFor` 返回 null ⇒ `IconArtForDisplay` **出声一次 + 记录 + 不画图标**（显式兜底；⛔ 不拿金图标顶替）。
//    · realMoney / free / unavailable：原版那几条 `PriceDisplay.Setup(string)` 重载 icon 传 null ⇒ **本来就不画图标**（不是缺图）。
//
// ============================ 🔶 自己设计（非原版）============================
//  · `ShopPrice` / `ShopPriceStatus` / `ShopPriceSource` 这张离线结构：原版只有 `CurrencyValue` + 运行期 IAP 明细；我们把「来源」与
//    「IAP 本地化串」显式带上，好让自编 fixture 与将来真实 store 条目分得开（不冒充原版）。
//  · **离线钱包**：原版 `HasEnoughCurrency` 查 `InventoryManager` 真实库存（已关服，无来源）；本工程既有口径 = `Wallet`（`Shell/DailyData.cs`：
//    每键未记账都给 `StartAmount = 2000`，用户 2026-09-17 / 2026-10-24 边界②；已记账/发放会经 `SaveCenter` 落 `_ours_Wallet` 持久）。
//    🆕 会话446：`Wallet` 同时是 Phase C 真实交易的扣款/退款对象；`OfflineShopLedger` 严格用 `Wallet.Grant(key, -Amount)` + `+Amount` 回退并回读盘。
//    旧 `ShopTabPage.CurrencyKeyFor` 已废；本文件按枚举决定钱包键 `WalletKeyOf` = `Wallet.Key*`（会话447 起与 `MainMenuRuntime.CounterSpecs.WalletKey` 同一权威表、逐字相同）。
//    ⚠️ 历史（会话446 及以前）：gold / crystals / campaignPoints 用顶栏键，blackStones / gachaTickets 另用大图键（顶栏读不到 ⇒ 扣了顶栏不变），
//    energy / raidMedals 用 `shop_currency_sim_<名>` 且顶栏无键。会话447 已统一：旧大图键/孤儿键全部作为 `Wallet.CanonicalKey` 的别名并入同一桶，旧档按净额保守合并。
//    `ShopPriceRules.CanAfford` 只判不扣；旧 fixture 购买仍不扣款，真实容器由账本扣。
//  · **真钱离线边界**：原版有 IAP 明细时可点并走真实支付 SDK；离线版**没有真实支付通道** ⇒ 任何 realMoney 报价一律不可购：
//    未知 IAP 串 ⇒ 印 `--` + 硬禁；已知本地化串 ⇒ 只按原版显示该串，仍硬禁、`Buy`/`DoBuy` 在数据层拒绝，⛔ 绝不调用真实支付。

using System.Collections.Generic;
using System.Globalization;

namespace CardPresentation
{
    /// <summary>价格来源：离线自编 fixture 的模拟价 / 原版 store 报价 / 🔶 离线查不到任何原版报价（只印 `--`，不是模拟价）。
    /// 默认 0 = 离线模拟（⛔ 忘记标注时不会冒充原版）。</summary>
    public enum ShopPriceSource
    {
        OfflineFixtureSimulated = 0,
        OriginalStore = 1,
        /// <summary>🆕 会话444（B2 Phase B 第一片）：真实卡包容器的原版 store 报价（价格/限购/上架期）本地查不到 ⇒
        /// **没有价格数据**，`ShopPrice.Unavailable` 只负责印原版字面 `--` 并硬禁；⛔ 这不是原版价，也不是模拟币价。</summary>
        OfflineUnavailable = 2,
        /// <summary>🆕 会话451（新口径）：🔶 自己设计（非原版）· 原版离线 mod + 假服务器自设店的免费占位价（gold 0）。
        /// 出处 = `E:/warpforge/05_工具/server/data/shop_offers.json` 的 `priceGold: 0`（生成脚本注明 `PRICE = 0` 是「免费」自设计）与
        /// `ExecuteCloudScript.InitializeLiveOps.json` → `HandlerData.Shops.RawEvents[OfflineStorePacks].items[].price = {Currency:0(gold),Amount:0}`；
        /// 原版离线客户端由它把价钮画成金色 `0`+金币条。**⛔ 不是官方价**、不得当官方报价引用；只为对齐「原版 + 假服务器」实际所见与可玩的离线交易。</summary>
        OfflineModSelfDesigned = 3,
        /// <summary>🆕 会话451续，会话452 改口径：🔶 自己设计（非原版）· 复刻内嵌 `Resources/shop_economy.json`（离线开包模拟器配置，非官方价、不是经济系统）。
        /// 当前用户裁定正本 13 包全部 **0 金币 = 合法免费体验价**（显示 `0`＋金币条、亮色可点、不扣钱包、可无限开）；正整数仅测试内存注入正价时出现。
        /// 生产 13 个增强包唯一价源；`OfflineModSelfDesigned(3)` 是会话451上半的旧 gold0 占位枚举，生产已不用（仅留兼容旧引用）。</summary>
        OfflineSelfDesignedEconomy = 4,
    }

    /// <summary>条目来源：离线自编 fixture / 原版 store 数据 / 原版本地容器 SO（只读 `booster_tables.json` 的真实 ShopContainer 行）。
    /// 默认 0 = 离线模拟（⛔ 不冒充原版）。</summary>
    public enum ShopOfferSource
    {
        OfflineFixture = 0,
        OriginalStore = 1,
        /// <summary>🆕 会话444：条目取自本地原版 `ShopContainer` SO（`booster_tables.json` 的 11 容器之一，带 uniqueId/army/slots/src）。
        /// ⚠️ 它**不是**原版 store 报价记录（没有远程价格/限购/上架期/商品标签）；展示名是 `ShopNameSource.OfflineDerived`，交易硬禁。</summary>
        OriginalContainerDerived = 2,
        /// <summary>🆕 会话447：由原版 prefab + 官方词条派生的真货架（Gold Tab 的 `ShopOffers/GoldTier1..5`）；不是远程 store 导出记录，⛔ 不当作有原版报价。</summary>
        OriginalTermDerived = 3,
        /// <summary>🆕 会话451（新口径）：🔶 离线自设计货架条目 —— 取自「原版离线 mod + 假服务器」自设的 `OfflineStorePacks` 13 个 `ShopOfferDataV2`（OfflineOfferBooster_&lt;Army&gt;）；
        /// 容器/掉落表来自离线 mod 数据（`BoosterTables.OfflineMod*`）。⚠️ 不是官方商店报价，也不是官方选品；只为对齐原版客户端在该数据下的实际露出。</summary>
        OfflineModStoreDerived = 4,
    }

    /// <summary>🆕 会话444：显示名的证据档位。`None` = 自编 fixture 旧名；`OfficialTerm` = 直接取官方本地化词条；
    /// `OfflineDerived` = 🔶 离线派生显示名（用官方阵营名/官方类型词拼出，⛔ 不冒充远程 store 的具体商品标签）。</summary>
    public enum ShopNameSource
    {
        None = 0,
        OfficialTerm = 1,
        OfflineDerived = 2,
    }

    /// <summary>价格状态（由 <see cref="ShopPrice"/> 的 Currency + IapLocalizedPrice 派生，⛔ 不另存一份免得两处不一致）。
    /// 对应原版 `PriceDisplayButton.Setup(IShopOffer)` 的几条输出支。</summary>
    public enum ShopPriceStatus
    {
        /// <summary>普通币种：印 `Amount.ToString("N0", 当前文化)` + 该币种小图标。</summary>
        CurrencyPriced = 0,
        /// <summary>免费：印官方 `MainMenu/Free`，不画图标（`PriceDisplay.SetupFree`）。</summary>
        Free = 1,
        /// <summary>真钱但无可用本地化 IAP 串：印 `--`，不画图标，硬禁。</summary>
        RealMoneyUnknown = 2,
        /// <summary>真钱且有本地化 IAP 串：按原版印该串，不画图标；离线仍无支付通道。</summary>
        RealMoneyPriced = 3,
        /// <summary>`unavailable` 或未定义币种：印 `--`，不画图标，不可购。</summary>
        Unavailable = 4,
    }

    /// <summary>商店的一笔报价值。数值字段对位原版 `CurrencyValue{GameCurrency Currency, int Amount}`；
    /// ⛔ 不再存展示串，显示/图标/可购性都从这里的数值与枚举派生（判据 → 本文件头）。</summary>
    public struct ShopPrice
    {
        /// <summary>原版 `GameCurrency` 枚举（数值照原版，见 Shell/Inventory.cs:1653）。</summary>
        public GameCurrency Currency;
        /// <summary>原版 `CurrencyValue.Amount`（最小单位整数；普通币种直接是枚数）。</summary>
        public int Amount;
        /// <summary>原版 `InAppProductDetail.Price` 那种**本地化价格串**（例 `"$19.99"` / `"¥30.00"`）；仅 realMoney 用，null/空白 = 无可用串。</summary>
        public string IapLocalizedPrice;
        /// <summary>这个价是哪来的：离线模拟 / 原版 store。默认 0 = 离线模拟。</summary>
        public ShopPriceSource Source;

        /// <summary>普通币种价（或显式传 `GameCurrency.free` / `unavailable`）。</summary>
        public static ShopPrice Of(GameCurrency currency, int amount, ShopPriceSource source = ShopPriceSource.OfflineFixtureSimulated)
        {
            ShopPrice p;
            p.Currency = currency; p.Amount = amount; p.IapLocalizedPrice = null; p.Source = source;
            return p;
        }

        /// <summary>免费报价（`GameCurrency.free = 40`；原版 `CurrencyValue.HasEnoughCurrency` 对它恒真）。</summary>
        public static ShopPrice Free(ShopPriceSource source = ShopPriceSource.OfflineFixtureSimulated)
        {
            return Of(GameCurrency.free, 0, source);
        }

        /// <summary>不可用价（`GameCurrency.unavailable = 50`）⇒ `--`。</summary>
        public static ShopPrice Unavailable(ShopPriceSource source = ShopPriceSource.OfflineFixtureSimulated)
        {
            return Of(GameCurrency.unavailable, 0, source);
        }

        /// <summary>真钱报价（`GameCurrency.realMoney = 30`）。`iapLocalizedPrice` = 原版 `shopElement.GetIapData().Price`；
        /// 不传 / 空白 = 离线拿不到本地化 IAP 明细 ⇒ 状态 `RealMoneyUnknown` ⇒ 显示 `--` 且硬禁。
        /// `amount` 只作数据留档（原版真钱报价格不拿它格式化，⛔ 别拿它印数字）。</summary>
        public static ShopPrice RealMoney(int amount, string iapLocalizedPrice = null, ShopPriceSource source = ShopPriceSource.OfflineFixtureSimulated)
        {
            ShopPrice p;
            p.Currency = GameCurrency.realMoney; p.Amount = amount; p.IapLocalizedPrice = iapLocalizedPrice; p.Source = source;
            return p;
        }

        /// <summary>真钱报价是否带**可用**的本地化 IAP 价格串（非 null 且非空白；比原版只判 null 略严——空白串不能当价签）。</summary>
        public bool HasIapPrice { get { return Currency == GameCurrency.realMoney && !string.IsNullOrWhiteSpace(IapLocalizedPrice); } }

        public bool IsRealMoney { get { return Currency == GameCurrency.realMoney; } }

        /// <summary>价格状态（派生）。</summary>
        public ShopPriceStatus Status
        {
            get
            {
                switch (Currency)
                {
                    case GameCurrency.realMoney: return HasIapPrice ? ShopPriceStatus.RealMoneyPriced : ShopPriceStatus.RealMoneyUnknown;
                    case GameCurrency.free: return ShopPriceStatus.Free;
                    case GameCurrency.gold:
                    case GameCurrency.crystals:
                    case GameCurrency.blackStones:
                    case GameCurrency.gachaTickets:
                    case GameCurrency.campaignPoints:
                    case GameCurrency.energy:
                    case GameCurrency.raidMedals:
                        return ShopPriceStatus.CurrencyPriced;
                    default:
                        return ShopPriceStatus.Unavailable;   // 含 unavailable(50) 与任何未定义数值
                }
            }
        }
    }

    /// <summary>价格的原版格式 / 图标 / 可购性规则（唯一实现；<see cref="ShopTabPage"/> 与 <see cref="BoosterInfoPopup"/> 都走这里）。</summary>
    public static class ShopPriceRules
    {
        /// <summary>原版 `PriceDisplay.Setup(string)` 的 `buttonText == null ⇒ "--"` 字面（PriceDisplay.cs:24-30）。</summary>
        public const string Dash = "--";
        /// <summary>原版 `PriceDisplay.PRICE_FREE`（PriceDisplay.cs:18）。</summary>
        public const string FreeTerm = "MainMenu/Free";
        /// <summary>原版 `useStrikeThrough` 时 `text.Insert(0, "<s>")` 的前缀（PriceDisplay.cs:36-41；只插开头、不闭合）。</summary>
        public const string StrikePrefix = "<s>";

        // ---- 价格小图标（= Currency.GetIcon(IconSize.Small)；出处与证据档位见文件头）----
        public const string GoldSmallIcon = "40k_topmarquee_currency_gold";
        public const string CrystalsSmallIcon = "40k_topmarquee_currency_crystal";
        public const string BlackStonesSmallIcon = "40k_topmarquee_currency_blackstone";
        public const string GachaTicketsSmallIcon = "40k_topmarquee_currency_ticket";
        public const string EnergySmallIcon = "40k_topmarquee_currency_energy";
        public const string CampaignPointsSmallIcon = "40K_genearl_icon_Campaign_points";

        // ---- 🔶 离线钱包键（非原版；原版查 InventoryManager 真实库存）----
        // 🆕 会话447（SHELL-SHOP-001 钱包键统一）：**唯一权威表 = `Wallet.Key*`（`Shell/DailyData.cs`）**；这里只转引，⛔ 不再各自写字面量。
        // 原版真值：币种身份 = `GameCurrency` / `ICurrency`（`CurrencyExtensions.GetOwnedCount` / `CurrencyValue.HasEnoughCurrency`），
        // 图标名只是表现 ⇒ 同币异名（小图/大图/旧孤儿键）全部经 `Wallet.CanonicalKey` 归到同一桶；各 `GameCurrency` 彼此独立。
        public const string WalletKeyGold = Wallet.KeyGold;                           // 40k_topmarquee_currency_gold
        public const string WalletKeyCrystals = Wallet.KeyCrystals;                   // 40k_topmarquee_currency_crystal（旧大图键 40k_general_icon_currency_crystal 是别名）
        public const string WalletKeyCampaignPoints = Wallet.KeyCampaignPoints;       // 40K_genearl_icon_Campaign_points_big（小图 …_Campaign_points 是别名）
        public const string WalletKeyBlackStones = Wallet.KeyBlackStones;             // 40k_topmarquee_currency_blackstone（旧大图键/真实资源名是别名）
        public const string WalletKeyGachaTickets = Wallet.KeyGachaTickets;           // 40K_icon_ticket_bundle（小图 40k_topmarquee_currency_ticket 是别名）
        public const string OfflineWalletKeyPrefix = "shop_currency_sim_";            // 本地无既有记账路的币种（未记账 ⇒ Wallet.Of 给 StartAmount）

        static readonly HashSet<GameCurrency> _missingIconNoted = new HashSet<GameCurrency>();

        /// <summary>普通币种的数字文本 = 原版 `Amount.ToString("N0", LocalizationManager.mCurrentCulture)`；
        /// 本工程 Loc 不切线程文化 ⇒ 用 `CultureInfo.CurrentCulture`（当前文化；en-US/zh-CN 千分位 `1,800`，de-DE `1.800`）。</summary>
        public static string NumberText(int amount) { return amount.ToString("N0", CultureInfo.CurrentCulture); }

        /// <summary>价签纯文本（不含删除线；未拥有档）：原版 `PriceDisplayButton.Setup(IShopOffer)` + `PriceDisplay.Setup(CurrencyValue/String)` 的文本支。</summary>
        public static string PlainText(ShopPrice price)
        {
            switch (price.Status)
            {
                case ShopPriceStatus.CurrencyPriced: return NumberText(price.Amount);
                case ShopPriceStatus.Free: return Loc.T(FreeTerm);
                case ShopPriceStatus.RealMoneyPriced: return price.IapLocalizedPrice;
                default: return Dash;   // 真钱未知 IAP / unavailable / 未定义币种 ⇒ 原版字面 `--`
            }
        }

        /// <summary>价签最终文本：<paramref name="strikeThrough"/> ⇒ 开头插原版 `<s>`（不闭合）。
        /// 原版 `PriceDisplay.Setup(string, Sprite)` 对所有文本分支（含 Free / `--` / 已拥有）都做这一句 ⇒ 这里统一处理。</summary>
        public static string Text(ShopPrice price, bool strikeThrough = false)
        {
            string t = PlainText(price);
            return strikeThrough ? t.Insert(0, StrikePrefix) : t;
        }

        /// <summary>这一笔报价在**离线版**能不能付：普通币种 / 免费可以；真钱（无论 IAP 串有无）与 unavailable / 未定义一律不行。
        /// ⚠️ 真钱未知 IAP 只是其中一档；已知 IAP 串原版可点，但离线没有真实支付通道 ⇒ 同样拒绝（边界，见文件头）。</summary>
        public static bool IsPurchasable(ShopPrice price)
        {
            ShopPriceStatus s = price.Status;
            return s == ShopPriceStatus.CurrencyPriced || s == ShopPriceStatus.Free;
        }

        /// <summary>真钱未知 IAP 明细（显示 `--` + 硬禁的那一档）。</summary>
        public static bool IsRealMoneyUnknown(ShopPrice price) { return price.Status == ShopPriceStatus.RealMoneyUnknown; }

        /// <summary>原版该不该给这一笔报价画货币小图标：只有普通币种档（`PriceDisplay.Setup(CurrencyValue)` → `GetIcon(Small)`）。
        /// realMoney（`Setup(string)`）/ free（`SetupFree`）/ unavailable（`--`）都不画 —— 这是原版行为，不是缺图。</summary>
        public static bool HasPriceIconSlot(ShopPrice price) { return price.Status == ShopPriceStatus.CurrencyPriced; }

        /// <summary>币种枚举 ⇒ 价格小图标贴图名（`Currency.GetIcon(IconSize.Small)`）；本地查不到的（raidMedals）返回 null。</summary>
        public static string IconArtFor(GameCurrency currency)
        {
            switch (currency)
            {
                case GameCurrency.gold: return GoldSmallIcon;
                case GameCurrency.crystals: return CrystalsSmallIcon;
                case GameCurrency.blackStones: return BlackStonesSmallIcon;
                case GameCurrency.gachaTickets: return GachaTicketsSmallIcon;
                case GameCurrency.energy: return EnergySmallIcon;
                case GameCurrency.campaignPoints: return CampaignPointsSmallIcon;
                default: return null;
            }
        }

        /// <summary>这一笔报价实际该画的图标贴图名；null = 不画（原版不画那一档，或缺失已出声 + 记录的显式兜底）。
        /// 缺图时**出声一次并记录**（<see cref="MissingIconNoted"/>），⛔ 不返回金图标冒充。</summary>
        public static string IconArtForDisplay(ShopPrice price)
        {
            if (!HasPriceIconSlot(price)) return null;
            string art = IconArtFor(price.Currency);
            if (string.IsNullOrEmpty(art))
            {
                NoteMissingIcon(price.Currency, "本地查不到该币种的小图标资产（Currency.GetIcon(IconSize.Small) 对应名未核实）");
                return null;
            }
            if (CardArt.MenuUi(art) == null)
            {
                NoteMissingIcon(price.Currency, "小图标资产 `" + art + "` 在 Resources/Art/ui_menu 取不到");
                return null;
            }
            return art;
        }

        static void NoteMissingIcon(GameCurrency currency, string why)
        {
            if (!_missingIconNoted.Add(currency)) return;   // 每种币种只出一次声（避免每次重建刷屏）；记录本身永久留着供自检读
            UnityEngine.Debug.LogWarning("[Shop] 价格图标缺失：币种 " + currency + "（" + (int)currency + "）—— " + why
                                       + " ⇒ **显式兜底：这一格不画货币图标**（⛔ 不拿金币图标顶替，也不拿别的币种图冒充）");
        }

        /// <summary>自检读口：这一币种是否已经因为缺图走过显式兜底。</summary>
        public static bool MissingIconNoted(GameCurrency currency) { return _missingIconNoted.Contains(currency); }

        /// <summary>自检用：清掉缺图记录（让下一次缺图重新出声一次，供日志硬断言）。生产不调用。</summary>
        public static void ResetMissingIconNoticesForTest() { _missingIconNoted.Clear(); }

        /// <summary>🔶 自己设计（非原版）：币种枚举 ⇒ `Wallet` **权威记账键**（原版 `InventoryManager.HasEnough` 的离线等价物；未记账键默认 2000，已发/已扣则读持久账）。
        /// 🆕 会话447：七种软币全部映射到 `Wallet.Key*`，与 `MainMenuRuntime.CounterSpecs.WalletKey` **逐字相同**（顶栏/商店/奖励/卖卡同一账）。
        /// 不属于「可付币种」的（realMoney/free/unavailable/未定义）返回 null。</summary>
        public static string WalletKeyOf(GameCurrency currency)
        {
            switch (currency)
            {
                case GameCurrency.gold: return Wallet.KeyGold;
                case GameCurrency.crystals: return Wallet.KeyCrystals;
                case GameCurrency.campaignPoints: return Wallet.KeyCampaignPoints;
                case GameCurrency.blackStones: return Wallet.KeyBlackStones;
                case GameCurrency.gachaTickets: return Wallet.KeyGachaTickets;
                case GameCurrency.energy: return Wallet.KeyEnergy;
                case GameCurrency.raidMedals: return Wallet.KeyRaidMedals;
                default: return null;
            }
        }

        /// <summary>这一笔报价在离线固定钱包下买得起吗（原版 `CurrencyValue.HasEnoughCurrency()` 的对位）。
        /// 免费 ⇒ true（原版恒真）；真钱 / unavailable / 未定义 ⇒ false（不可购）；普通币种 ⇒ `Wallet.Of(枚举决定的键) &gt;= Amount`。只判不扣。</summary>
        public static bool CanAfford(ShopPrice price)
        {
            ShopPriceStatus s = price.Status;
            if (s == ShopPriceStatus.Free) return true;
            if (s != ShopPriceStatus.CurrencyPriced) return false;
            string key = WalletKeyOf(price.Currency);
            if (string.IsNullOrEmpty(key)) return false;
            return Wallet.Of(key) >= price.Amount;
        }
    }
}
