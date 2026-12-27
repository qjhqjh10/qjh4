// ShopData.cs — 商店的**本地数据源**
//
// ============================ 这一层为什么全是「我们挑的」 ============================
// 原版的商品是**服务端给的三件事**：
//   ① `ShopWindow.SetupTabs` 按**存档里的 store 列表**逐个建页签（`ShopWindow__SetupTabs.c`）；
//   ② 每个 store 有哪些报价、报什么价、拥有几张 —— 全在 PlayFab 的 store / inventory 里；
//   ③ 哪些能买（`Available: 1/5` 那种限购计数）也在服务端。
// 本地能拿到的**只有界面骨架与模板**（三个页签 prefab + `Catalog Item Shop Container` 模板 + 图标）。
// ⇒ 按用户 2026-09-17 的边界②（**不做真实经济**：资源固定 2000（用户 2026-10-24 从 9999 改）、商店与卡包照常能买、全解锁），
//    下面这张表是**我们编的**，逐条标明；**别当成原版数字**。
//
// ⚠️ **价格与「拥有数」都是我们挑的**：原版价格是服务端下发的数值 `CurrencyValue{GameCurrency 枚举, int Amount}`（真钱档另取 IAP 本地化串），
//    由 `PriceDisplay` 按 `N0` 等原版规则格式化；拥有数走 `CatalogItemContainer.ownedCount`。
//    🆕 会话443：我们的自编价格也迁成数值 `ShopPrice`（枚举 + Amount + 来源），清单在 `Shell/OfflineShopManifest.cs`（显式 OfflineFixture）；
//    这里给的是**能让人把界面点通**的一组模拟值，⛔ 别当成原版数字。
//    🆕 会话446（Phase C · `Shell/OfflineShopLedger.cs`）：**真实卡包货架**（`IsRealContainerOffer`）不再走上面的自编模拟价/旧 `Buy` 记账：
//    生产态没有原版 store 报价真源 ⇒ 11 件仍 `--` 硬禁回 `BuyTradeNotWired`；只有带证据报价的容器才走 `OfflineShopLedger`：真实 `Wallet` 扣款 → 真实
//    `Inventories.Containers` +1 → 回读盘确认，写失败退币/撤库存回滚。下方旧 fixture 的「不扣钱」模拟边界保持不动（⛔ 别把两者混成一套）。
using System.Collections.Generic;
using UnityEngine;      // 🆕 2026-10-25：拥有数落盘要用 `JsonUtility` / `Debug`（路径走 `SaveRoot.Path`，🆕 2026-11-03 B128）

namespace CardPresentation
{
    /// <summary>🆕 2026-12-26（会话442 · B2 Phase A2；会话443 扩两档）：商品**种类**（原版由服务端 item 的派生类型决定）。
    /// 只用于**结构闸**（例如传奇重复购买确认只属真实 `RawCardScript`）；`Unspecified` = 尚未归类的占位（现生产清单 12 件已逐件归类，无一件是它）。
    /// 追加于尾：`InAppRM` = 原版 `InAppOfferContainer` 那族真钱商品（离线未接真实支付）；`Wildcard` = 本工程离线对「通配符/野牌包」的归类（🔶 非原版类名，只给自编 fixture 用）。
    /// ⚠️ 将来接真实 RawCard/Cosmetic 目录项时由清单显式给，不再用显示字符串 `Type` 猜；传奇闸仍只认 `Kind == RawCard`。</summary>
    public enum ShopOfferKind { Unspecified = 0, RawCard = 1, Cosmetic = 2, Currency = 3, Ticket = 4, BoosterOffer = 5, InAppRM = 6, Wildcard = 7 }

    /// <summary>商店的一件商品。**字段名照原版 `CatalogItemContainer` 用到的那些概念**
    /// （`availableCount` / `ownedCount` / `priceDisplayButton`），值是我们编的。
    /// 🆕 2026-12-26（会话443 · B2 A4 + 数据模型最小步）：**价格改数值一等公民** `ShopPrice Price`（Amount + 原版 GameCurrency 枚举 + 价格来源/真钱 IAP 本地化串）；
    /// 旧的展示串 `Price` 已删（运行时显示/图标/可购性不再从串反解 —— 旧 `ParsePriceAmount/CurrencyKeyFor/PriceAmountOf` 已撤）。
    /// 自编 12 件整体降为显式 `OfflineFixture` 清单 → `Shell/OfflineShopManifest.cs`；每件带 `Kind / Source / ItemId(+原因) / Price.Source`。</summary>
    public struct ShopOffer
    {
        /// <summary>商品名（原版是本地化词条 `name`）。</summary>
        public string Name;
        /// <summary>副标题 / 类型行（原版 `type` 那行，例：`Booster Pack`）。</summary>
        public string Type;
        /// <summary>**商品主图**的 sprite 名（原版 `background` 槽运行期赋 `40K_shop_offer_bg_*`）。
        /// 传 `null` = 只画 `UI_Deck_Selection_Back_simple` 底板（图没导到时也是这个效果，且会出声）。</summary>
        public string Art;
        /// <summary>🆕 会话443：**数值报价**（原版 `CurrencyValue{GameCurrency,int}` + 来源 + 真钱 IAP 本地化串）。显示/图标/可购性一律从它派生（`ShopPriceRules`）。
        /// **我们挑的**（自编清单里 `Source = OfflineFixtureSimulated`）。⛔ 旧的展示串字段已删。</summary>
        public ShopPrice Price;
        /// <summary>拥有数（`Counter` 上的 `x14`）。**我们挑的**。</summary>
        public int Owned;
        /// <summary>限购计数（`Available Counter` 的 `Available: 1/5`）。0 = 这一件没有限购信息（该件出厂就是有的，我们按数据给）。</summary>
        public int Available, AvailableMax;
        /// <summary>有没有「限时」标（`TimedOffer`：`Limited time offer!!` + 倒计时）。</summary>
        public bool Timed;
        /// <summary>`New` 标上的折扣串（`-30%`）；空 = 不显示。</summary>
        public string NewDiscount;
        /// <summary>🆕 2026-10-03：**稀有度**（原版 `CatalogItemContainer.Item.Rarity`，**4 = legendary**）。
        /// ⚠️ 会话442 B2 A2：卡包不得伪造此值；传奇确认已加 `Kind == RawCard` 结构闸（见 `NeedsLegendaryConfirm`）。
        /// 它驱动那条**传奇重复购买确认框**（判据 → `CatalogItemContainer__TryPurchase.c`：
        /// `Item.Rarity == 4 &amp;&amp; GetOwnedCount(Item) == 1` ⇒ 先弹 `MenuShop/ExtraLegendaryWarning`）。
        /// 🔴 **我们的商品表里本来没有这一档**（原版从服务端的 item 拿）⇒ **这里的值是我们挑的**，
        /// 只为把那条链跑通（0 = 不走确认；自编清单 12 件全 0）。</summary>
        public int Rarity;
        /// <summary>🆕 会话442 B2 A2：商品种类（原版 item 派生类型）。传奇确认只认真实 RawCard；现自编表无任何 RawCard。</summary>
        public ShopOfferKind Kind;
        /// <summary>🆕 会话443：条目**来源**。默认 `OfflineFixture`（= 0）⇒ 忘记标注也不会冒充原版；真实 store 导出条目才显式写 `OriginalStore`。</summary>
        public ShopOfferSource Source;
        /// <summary>🆕 会话443：原版 store item 的 `targetId`（真实条目才有）。自编 fixture 显式留空串 `""`，原因写 <see cref="ItemIdReason"/>；⛔ 不编造。
        /// ⚠️ 与 <see cref="ContainerId"/> 分开：后者是本地真实容器资产的 `uniqueId`（只有 UM/SW 两格映射得上），不是原版 store item id。</summary>
        public string ItemId;
        /// <summary>🆕 会话443：`ItemId` 为什么空（离线 fixture 必填；真实条目有 id 时可空）。</summary>
        public string ItemIdReason;

        // ============================================================ 🆕 2026-12-26（会话444 · B2 Phase B 第一片）：真实卡包货架的溯源 / 显示名证据 / 交易闸
        //  以下字段只在 `Source == OriginalContainerDerived`（= 从 `booster_tables.json` 11 个真实 ShopContainer 建出的货架项）上非默认；
        //  自编 fixture 全为默认值（不冒充原版）。⛔ 字段值一律来自只读表 / 官方词条，见 Shell/BoosterOfferShelf.cs。
        /// <summary>显示名的证据档位：真实货架一律 `OfflineDerived`（🔶 离线派生显示名，远程 store 商品标签本地查不到）。</summary>
        public ShopNameSource NameSource;
        /// <summary>显示名用了哪些官方词条 / 怎么派生（供自检与报告溯源）。</summary>
        public string NameEvidence;
        /// <summary>副标题（type 行）的证据档位。</summary>
        public ShopNameSource TypeSource;
        public string TypeEvidence;
        /// <summary>原版 `ShopOfferContainer.background` 运行期加载的报价底图（`40K_shop_offer_bg_*`）。自编 fixture 为 null。</summary>
        public string BackgroundArt;
        /// <summary>`BackgroundArt` 的证据档位（会话444 真实货架：🔶 按阵营同族底图模拟映射，原版 SO 行没有此字段）。</summary>
        public string BackgroundSource;
        /// <summary>`Art`（foreground 立绘）的证据档位：`container.previewSprite` / `OfflineDerivedFamilyArt`（🔶 同族原版图模拟映射）。</summary>
        public string ArtSource;
        /// <summary>原版容器行 `cardArmy` 原值（`CardArmy` 枚举整数；0 = 该行未标阵营）。</summary>
        public int ContainerArmy;
        /// <summary>原版容器行 `containerType` 原值（0/1）。</summary>
        public int ContainerTypeCode;
        /// <summary>原版容器行 `containerNameKey.mTerm` 原值（通用类型词键或空串）。</summary>
        public string ContainerNameKey;
        /// <summary>原版容器行 `legendaryContainer.targetId` 原值（空串 = 无）。</summary>
        public string LegendaryId;
        /// <summary>原版容器行 `containerPreviewImage.m_SubObjectName` 原值（空串 = 该行没有指定 preview）。</summary>
        public string PreviewSprite;
        /// <summary>原版容器行的 src（`booster_tables.json` 里那条 `src`，指回 `assets_full/.../Booster Pack *.json`）。</summary>
        public string ContainerSrc;
        /// <summary>原版容器行 `dropTableItems[].targetId` 的 5 个卡位掉落表 id（拷贝；自编 fixture 为 null）。</summary>
        public string[] SlotIds;
        /// <summary>可选：`BoosterInfoPopup` 描述用的官方说明词条键（`Item_Description/BoosterPackExplanation*`）；fixture 为 null。</summary>
        public string DescriptionTerm;
        /// <summary>非空 = 这一件**禁止购买**（真钱/无价/无真实价格来源）的原因。
        /// 会话444：真实容器货架全部硬禁（Phase C 离线账本未接线）；自编 fixture 为 null（旧模拟边界不变）。
        /// 🆕 会话446（Phase C）：真实容器只有 `OfflineBoosterPriceBook` 给出**带证据的可付报价**时才为 null（生产表为空 ⇒ 11 件仍全非空）。
        /// 与 <see cref="Price"/> 同源同步：`Price.Source == OriginalStore` ⇔ 这里有价且 `TradeBlockReason == null`。</summary>
        public string TradeBlockReason;
        /// <summary>🆕 会话446：真实容器报价的**来源证据**（`OfflineBoosterPriceBook` 记录的 Evidence：原版导出文件:行；自检合成价会明写非原版）。自编 fixture/无价 = null。</summary>
        public string PriceEvidence;

        /// <summary>🆕 会话444：这一件是不是「真实容器货架」条目（原版本地 ShopContainer 驱动，交易硬禁）。
        /// 🆕 会话451（新口径）：生产货架换成了原版离线 mod + 假服务器的自设店条目（`OfflineModStoreDerived`；容器 id 带 `offline_mod::` 命名空间），
        /// 它们同样有真实可掷的 5 槽容器/掉落表（BoosterTables overlay）⇒ 一并归入「真实容器条」，走同一套 BoosterInfoPopup / Open(n) 真开包 / 账本交易路径。
        /// 旧 `OriginalContainerDerived`（官方 11 SO）只在显式夹具模式见，仍为 true。</summary>
        public bool IsRealContainerOffer
        {
            get
            {
                return (Source == ShopOfferSource.OriginalContainerDerived || Source == ShopOfferSource.OfflineModStoreDerived)
                       && !string.IsNullOrEmpty(ContainerId);
            }
        }

        /// <summary>🆕 会话451：这一件是不是原版离线 mod 自设店条目（🔶 非官方报价/选品，见 ShopOfflineModShelf）。</summary>
        public bool IsOfflineModStoreOffer { get { return Source == ShopOfferSource.OfflineModStoreDerived; } }

        /// <summary>🆕 会话447（Gold Tab 真页）：官方档位 1..5（`ShopOffers/GoldTierN`）；非 Gold 条目 = 0。</summary>
        public int GoldTier;
        /// <summary>🆕 会话447：官方词条写明的金币数量（400/900/2000/5250/11500）；非 Gold 条目 = 0。⛔ 不是法币价格。</summary>
        public int GoldAmount;
        /// <summary>🆕 会话447：Gold Tab 的官方词条派生真货架条目（`OriginalTermDerived` + `InAppRM` + GoldTier&gt;0）。真钱 IAP 无本地价 ⇒ 永远 `--` 硬禁。</summary>
        public bool IsRealGoldOffer { get { return Source == ShopOfferSource.OriginalTermDerived && Kind == ShopOfferKind.InAppRM && GoldTier > 0; } }

        /// <summary>🆕 **2026-10-12（A439）：买到手之后画进【领奖窗】的那几条奖励**
        /// （对位 = 原版 `ShopOfferDataV2.offerItems` 那个 `RewardInfo[]`；我们的类型 = `CampaignData.RewardSpec`）。
        /// <para>**形状**照原版 —— 本地有 4 份 `ShopOfferDataV2` SO 可作模板
        /// （`d:/2/新解包资源/assets_full/bundle_cosmeticsso_assets_all/MonoBehaviour/`
        /// `{Expansion Orks1,Expansion UM1,Release Emperors Children,Release Space Wolves} Premium Item Offer.json`
        /// —— 逐张实读 `showRewardOnPurchase: 1` + `offerItems[]{item.targetId, quantity}`；
        /// ⚠️ 那四份全是**过期活动**，只当**形状判据**）。**值是我们挑的**（本店三页的 store/offer SO
        /// 本地一个都没导出 —— 见文件头 §九，别再重查），逐条的 id 来源写在 `_daily` / `_items` 那两段。</para>
        /// <para>⚠️ **只有「商品档」才有意义**：容器档（`Type == "Booster Pack"`，卡包那四件）原版就
        /// **不开**领奖窗（`ContainerOfferData.ShowRewardOnPurchase` 反编译出来是**常量 false**）⇒ 那四件
        /// **故意留 `null`**（填了没有任何消费点 = 死数据）。`null` 的另一个来源 = **越界下标**。</para>
        /// <para>读它的**唯一**入口 = `ShopData.GrantsOf`（⛔ 别在这儿用 cref 交叉引用 —— `Grants` 在 `ShopOffer` 里、那个口在 `ShopData` 上，跨类的 cref 解不出来、只会多一条 CS1574）；**开窗不在这一层**（在 `Shell/ShopWindow.DoBuy`）。</para></summary>
        public CampaignData.RewardSpec[] Grants;   public string ContainerId;   // 🆕 2026-11-05（B143-R4）：这一格卖的**容器**的 `uniqueId`（`null` = 本地没有对应容器 SO）。🔶 自己设计（非原版）：见 `_cards` 数组上方那段标；判据 → `资料/完全复刻/判据/B143_奖励背包与待裁四项.md` §6·9

        /// <summary>🆕 会话443（B2 A4 + 数据模型）：**数值价格**构造（生产清单 `OfflineShopManifest` 与未来真实条目共用）。
        /// `price` = `ShopPrice{GameCurrency, Amount, Source[, IapLocalizedPrice]}`；`kind` 必填（不再默认 Unspecified）；`rarity` 默认 0。
        /// `Source` 默认 `OfflineFixture`（诚实默认）；真实条目用对象初始值显式改 `OriginalStore` 并填 `ItemId`/`ItemIdReason`。</summary>
        public ShopOffer(string name, string type, string art, ShopPrice price, int owned,
                         int avail, int availMax, bool timed, string newDiscount, ShopOfferKind kind, int rarity = 0)
        {
            Name = name; Type = type; Art = art; Price = price; Owned = owned;
            Available = avail; AvailableMax = availMax; Timed = timed; NewDiscount = newDiscount;
            Rarity = rarity; Grants = null;      // struct 的 ctor 必须把**每个**字段都赋上
            StrikeThrough = false; ContainerId = null; Kind = kind;
            GoldTier = 0; GoldAmount = 0;
            Source = ShopOfferSource.OfflineFixture; ItemId = null; ItemIdReason = null;
            // 会话444 新字段：fixture 构造全默认（真实货架由 BoosterOfferShelf 对象初始化器显式填）。
            NameSource = ShopNameSource.None; NameEvidence = null; TypeSource = ShopNameSource.None; TypeEvidence = null;
            BackgroundArt = null; BackgroundSource = null; ArtSource = null;
            ContainerArmy = 0; ContainerTypeCode = 0; ContainerNameKey = null; LegendaryId = null;
            PreviewSprite = null; ContainerSrc = null; SlotIds = null; DescriptionTerm = null; TradeBlockReason = null; PriceEvidence = null;
        }

        /// <summary>⚠️ 兼容旧**自检夹具**的 9/10 参构造（唯一外部调用 = `Editor/ShopFamilyAssertB93S1.cs:191-192` 的两条哑报价，只拿去测
        /// `ShopData.PruneFinished` 摘除，不读价）。旧的展示串形参**不再进入价格模型**（无数值币种的串无法诚实换算成 `ShopPrice`；⛔ 不在这里留反解/猜币种），
        /// 价格置 `ShopPrice.Unavailable()`；生产代码 ⛔ 不许用这个重载（生产走 `OfflineShopManifest` 的数值构造）。</summary>
        public ShopOffer(string name, string type, string art, string legacyPriceText, int owned,
                         int avail, int availMax, bool timed, string newDiscount, int rarity = 0)
        {
            Name = name; Type = type; Art = art; Price = ShopPrice.Unavailable(ShopPriceSource.OfflineFixtureSimulated); Owned = owned;
            Available = avail; AvailableMax = availMax; Timed = timed; NewDiscount = newDiscount;
            Rarity = rarity; Grants = null;
            StrikeThrough = false; ContainerId = null; Kind = ShopOfferKind.Unspecified;
            GoldTier = 0; GoldAmount = 0;
            Source = ShopOfferSource.OfflineFixture; ItemId = null; ItemIdReason = "旧夹具兼容构造（无 itemId）";
            NameSource = ShopNameSource.None; NameEvidence = null; TypeSource = ShopNameSource.None; TypeEvidence = null;
            BackgroundArt = null; BackgroundSource = null; ArtSource = null;
            ContainerArmy = 0; ContainerTypeCode = 0; ContainerNameKey = null; LegendaryId = null;
            PreviewSprite = null; ContainerSrc = null; SlotIds = null; DescriptionTerm = null; TradeBlockReason = null; PriceEvidence = null;
        }

        /// <summary>🆕 **2026-10-25（`C` 商店域）**：价格文本要不要打**删除线**
        /// （原版 `PriceDisplay.useStrikeThrough` 那个**序列化 bool**：为真时 `Setup(string)` 会
        /// `text.Insert(0, "<s>")` —— 判据 `PriceDisplay.cs:20-50,88-100`，TMP 的 `<s>` 是**开关式**、
        /// 原版**只插开头那一个标签**、没有闭合标签 ⇒ 我们照抄）。
        /// <para>⚠️ **今天的商品表里没有一件设它**（我们没有「原价 + 折扣价」两行那种展示）——
        /// 这一档是**组件补齐**（铁律 11：差异都要做，只有先后），数据侧谁能用上就打开它。</para>
        /// <para>🆕 会话443：格式化改由 `ShopPriceRules.Text(Price, StrikeThrough)` 统一做（原版 `Setup(string)` 对 Free / `--` / 已拥有等所有文本档都插）。</para></summary>
        public bool StrikeThrough;

        // 🆕 会话443：旧的 `public bool Free;` 已删 —— 「免费」不再是独立布尔，改由数值价格 `Price.Currency == GameCurrency.free(40)`
        // 唯一决定（原版 `PriceDisplay.Setup(CurrencyValue)` 就是按枚举 `free` / `ToCurrency==null` 走 `SetupFree`）。
        // 两处布尔 + 枚举会分叉；全仓旧 `.Free` 只有 `ShopTabPage` 自己读，已同批改掉。
    }

    /// <summary>商店的**本地**状态。纯内存 + 可复现。</summary>
    public static class ShopData
    {
        // ============================================================ 三个页签
        //
        // 🔴 **页签表是我们定的** —— 2026-09-23 已把「本地到底有没有」查到底（**正本 §九**，别再重查）：
        //    · 原版的 tab 列表由**服务端 store 列表**驱动：`ShopWindow.SetupTabs` 遍历
        //      `LiveOpsManager.GetHandler<Shops>().GetAllStores()`，逐个 `CreateStoreTab(store)`
        //      （标签取 `store.drawData.EventLabels[key = 0].mTerm`、图标取 `LiveOpsAssetUtility.LoadAsset(store, 0)`）。
        //    · **本地一共 16 个 LiveOps SO，其中真 store 只有 1 个**：`Premium Campaign Store`
        //      （`grep -rl "extraNotificationsToWatch\|transactionLocation"` 全库只命中它）。
        //      其余 15 个是 `Expansion */Release *` 那些**过期活动**（用户裁决 #2：不做）。
        //    · ⇒ **我们三个页（Cards/Daily/Items）对应的 store SO 一个都没导出** —— 页签名与图标的配对**判不出来**。
        //    · prefab 里**只序列化了一个母版键**（GO 名 `Shop Icon`，label TMP `Pacotes`（葡语占位），
        //      图标 `40K_shop_bt_boosters`）—— 那是**运行期克隆的母版**，不是「第 1 个页签」。
        // ⇒ 我们**按本地有的三个页 prefab** 建三个键，**图标从那 7 张 `*_shop_bt_*` 里挑**（逐条标明「配图是我们挑的」）。

        /// <summary>一页（🆕 会话444：改为由 <see cref="ShopStorefrontManifest"/> 的带来源离线 storefront 清单生成）。
        /// `Icon` 是 `bundle_liveopsicons_assets_all` / `Resources/Art/ui_menu` 里的一张。</summary>
        public struct PageSpec
        {
            // ---- 既有字段（诊断 / 旧断言读口，名字不动）----
            public string Key, Label, Icon;
            /// <summary>`daily shop header/TimeCounter` 的**第一个子件**：`true` = 文字（`Refreshes in:`）、
            /// `false` = 时钟图标（`WF_icon_clock`）。</summary>
            public bool TimerAsText;
            /// <summary>页签 prefab 的原名（Packs 真实页 = `Packs Tab`）。</summary>
            public string Prefab;
            // ---- 🆕 会话444：来源透明的 storefront 字段 ----
            /// <summary>稳定 id（离线 manifest 的键；非原版远程 store id）。</summary>
            public string StableId;
            /// <summary>这一页的商品来源类型（真实容器货架 / 离线 fixture 样例）。</summary>
            public ShopStoreKind Kind;
            /// <summary>对应原版页签枚举（`WindowTabType`）。</summary>
            public WindowTabType Tab;
            /// <summary>页签名官方词条键（manifest 显式给；⛔ 不再由固定索引猜）。</summary>
            public string Term;
            /// <summary>页签按钮实例 ID（诊断/红点接线用）。</summary>
            public string InstId;
            /// <summary>原版 store `enabled` 对应位（离线 manifest 值；`ShopWindow.PageEnabled[]` 只是自检覆盖）。</summary>
            public bool Enabled;
            /// <summary>是否 Flexible 两行横滚页（原版 `Packs Tab`/`Gold Tab`）。</summary>
            public bool Flexible;
            /// <summary>格子的绘制族（真实卡包 = `BoosterOfferCell`；其余 fixture 暂留 `LegacyCatalog`）。</summary>
            public ShopCellBuilder Builder;
            /// <summary>来源标注（真实 prefab / 离线自编 fixture）与备注。</summary>
            public string Source, Note;
        }

        /// <summary>页表 = 离线 storefront 清单（🆕 会话444；会话447 起 Gold 真页进入生产清单）。
        /// 🆕 会话451（新口径 · 用户 2026-12-27）：**生产清单只剩 1 条** = 原版「离线 mod + 假服务器」实际露出的唯一页签「增强包」
        /// （`ShopOfflineModShelf` 的 13 件免费卡包）。Gold / Items / VIP / Daily 全部退出生产，只在显式夹具清单/测试接缝里保留。
        /// ⚠️ 会话451 起本字段不再 `readonly`：`SetLegacyFixturePagesForTest` / `SetGoldFixturePagesForTest` 换清单时**整份替换**
        /// （生产 1 条 / 夹具 4 条长度不同，旧实现只原地覆盖前 4 格会留旧页尾巴）。Player 构建恒为生产清单。</summary>
        public static PageSpec[] Pages = ShopStorefrontManifest.BuildPages();

        /// <summary>母版键那张图（`TabButtons.tabButtonPrefab` 的 `Shop Icon` = `40K_shop_bt_boosters`）。</summary>
        public const string MasterKeyIcon = "40K_shop_bt_boosters";

        // ============================================================ 三个页各有什么（🔴 **全是我们编的**）
        //
        // **原版的商品数据长什么样**（2026-09-23 从本地唯一那个真 store 读出来的，正本 §九·一）：
        //   `Premium Campaign Store.json` 的 `items[]`（13 条）每条 =
        //       { "item": { "targetId": "premium_campaign_um" },
        //         "price": { "Currency": 30, "Amount": 1999 },
        //         "availability": -1,
        //         "sku": "premium_campaign" }
        //   ⇒ 真形状是 **{物品 id, 价格(币种枚举 + 数额), 可购次数, sku}**；
        //     **商品名 / 类型行 / 主图 都不在数据里** —— 它们由 `CatalogItemContainer.OnInitialize`
        //     按 `Item` 去 `ItemDrawer` 那套画出来。
        //     🔴 **2026-10-03 就地更正（铁律 5 · A86）**：本行原来接着写「（我们还没有那套，见 §六 第 4 条）」
        //     —— **假的**：抽屉库 `Shell/ItemDrawer.cs` 已建、A8 把商店格里那条链**接上了**
        //     （`ItemDrawer.Draw(..., DrawerOverride.Shop, ...)`，见 `ShopWindow.BuildCell`）；
        //     连「那套」背后的判据也不缺 —— 「类型 → 抽屉 prefab」那张表 **2026-10-04 已整张解出**
        //     （`资料/普查产出_1004/ItemDrawerConfig_映射表.md` + `ItemDrawer.ItemTypeSets`）。
        //     **真正的原因**是：我们编的商品表里只有一个**显示名**（`ShopOffer.Name`）⇒ 类型判据空
        //     ⇒ 名字/类型那两行只能自己画（见 `ShopWindow.BuildCell` 的注释）。
        //   ⚠️ 那个 store 属于 `PremiumCampaignStore`（战役高级轨），**与我们这三个页无关**；
        //      其余 15 个 LiveOps SO 全是**过期活动** ⇒ **我们三个页的商品只能自己编**。
        //
        // 🔶 自己设计（非原版）：商店商品表（名字 / 类型 / 价格 / 拥有数 / 限购数） · 原版商品数据在服务端，本地唯一 store 属战役高级轨 · TODO(谁定的)｜原注：⇒ 下面这些名字 / 类型 / 价格 / 拥有数 / 限购数**都是我们挑的**，只为「把界面点通」。｜🆕 2026-11-05（B143-R4）：**卡包报价 → 容器 `uniqueId` 的映射（`ShopOffer.ContainerId` 列）同样是自设计** —— 原版商店目录来自 PlayFab Title Data（本地 `ShopConfig`/`ShopStoreData`/`Shops` 只有类名、零实例；4 份 `ShopOfferDataV2` 全是 Premium、无卡包报价）⇒ 关服后判据在远端；UM/SW 两格取同名容器 SO，Sautekh/Leviathan/VIP **本地没有容器 SO ⇒ null 并出声**（⛔ 不编 id）。调度台 2026-11-05 裁定；判据 → `资料/完全复刻/判据/B143_奖励背包与待裁四项.md` §6·9。

        // 🔶 自己设计（非原版）：自编货架唯一数据源 → `Shell/OfflineShopManifest.cs`（12 条显式 OfflineFixture 样例）。
        //   · 生产清单只挂 `Items()` 3 件（index 2）与 `VipMounted()` 1 件（index 3）两页显式样例；`Daily()` 3 件只在旧样例夹具清单（Editor 批处理旧断言）。
        //   · `Cards()` 四件假卡包、`Vip()` 的假卡包只保留为**未挂载**样例 —— 不在任何生产槽位。
        // ⛔ 不再在本文件手写自编数组；`OfflineShopManifest.*()` 每次返回全新数组（运行期夹具改表污染不到清单正本）。
        // 🆕 会话444（B2 Phase B 第一片）：第 0 页 = **真实卡包货架**（`BoosterOfferShelf`：只读 `BoosterTables` 的 11 个原版 ShopContainer）。
        //    每次按当前语言惰性重建显示名（官方词条派生）；真实条目的价格/限购/交易全部硬禁（见 BoosterOfferShelf / Buy）。
        // 🆕 会话447：第 1 页生产 = **Gold Tab 真页**（`GoldOfferShelf`：官方 GoldTier1..5；真钱 IAP 无本地价 ⇒ `--` 灰硬禁）。`_daily` 只在夹具清单模式被读取。
        // 🆕 会话451（新口径）：
        //  · **生产清单**（Player / `SetLegacyFixturePagesForTest(false)` / `SetGoldFixturePagesForTest(false)`）→ `ShopOfflineModShelf`
        //    = 原版离线 mod + 假服务器自设店 OfflineStorePacks 的 13 件（官方词条名/类型 + 原版透明立绘 + gold 0 自设计占位价，🔶 非官方价）。
        //  · **显式夹具**（Editor 批处理默认旧清单 / Gold 真页夹具）→ 旧 `BoosterOfferShelf` 的官方 11 个 ShopContainer（`--` 硬禁）与 Gold/Items/VIP/Daily 样例。
        //    ‖ 旧 PHB/PHC/B143 等断言继续在这一支上覆盖既有引擎能力，一条没放宽；新口径生产支由 `Editor/ShopOfflineModStore_Assert.cs` 专项验收。
        static ShopOffer[] _packs;
        static string _packsLang;
        static ShopOffer[] _modPacks;
        static string _modPacksLang;
        static readonly ShopOffer[] _noRealOffers = new ShopOffer[0];
        static ShopOffer[] RealPacks()
        {
            string lang = Loc.Current.ToString();
            if (ShopStorefrontManifest.ProductionPacksActive)
            {
                // 🆕 会话451续：进生产店时幂等把旧官方普通容器库存迁到等价 overlay 容器（🔶 自设计兼容；仅在真实持久目录生效，Editor 无注入不碰档）。
                try { ShopLegacyBoosterMigration.EnsureMigrated(); } catch (System.Exception e) { Debug.LogWarning("[ShopMigration] 迁移异常（不影响进店/原库存保留）：" + e.GetType().Name + "：" + e.Message); }
                if (_modPacks == null || _modPacksLang != lang)
                {
                    _modPacks = ShopOfflineModShelf.Build();
                    _modPacksLang = lang;
                }
                return _modPacks ?? _noRealOffers;
            }
            if (_packs == null || _packsLang != lang)
            {
                _packs = BoosterOfferShelf.Build();
                _packsLang = lang;
            }
            return _packs ?? _noRealOffers;
        }
        // 🆕 会话447（Gold Tab 真页）：页 1 的官方词条派生真货架（按当前语言惰性重建；⛔ 不读存档/不写状态）。
        static ShopOffer[] _gold;
        static string _goldLang;
        static ShopOffer[] RealGold()
        {
            string lang = Loc.Current.ToString();
            if (_gold == null || _goldLang != lang)
            {
                _gold = GoldOfferShelf.Build();
                _goldLang = lang;
            }
            return _gold ?? _noRealOffers;
        }
        /// <summary>🆕 会话447：当前生效清单的页 1 是不是 Gold 真页（生产 true；旧样例夹具模式 false → `_daily`）。</summary>
        public static bool GoldPageMounted { get { return Pages != null && Pages.Length > 1 && Pages[1].Builder == ShopCellBuilder.GoldInAppOfferCell; } }
        static ShopOffer[] _daily = OfflineShopManifest.Daily();
        static ShopOffer[] _items = OfflineShopManifest.Items();

        /// <summary>🆕 会话444：第 0 页（真实 Packs 页）的下标；也是旧 `CratesPage` 常量的新值。</summary>
        public const int RealPacksPage = 0;

        /// <summary>这一页是不是真实容器货架页（原版 `Packs Tab` / `BoosterShopTab`）。</summary>
        public static bool IsRealShelfPage(int pageIndex) { return pageIndex == RealPacksPage; }

        /// <summary>这一件是不是真实容器货架条目（原版本地 `ShopContainer`；交易硬禁）。</summary>
        public static bool IsRealShelfOffer(ShopOffer o) { return o.IsRealContainerOffer; }

        /// <summary>这一页有没有离线自编 fixture（Daily/Items/VIP）；真实 Packs 页没有。</summary>
        public static bool IsOfflineFixturePage(int pageIndex) { return pageIndex >= 0 && pageIndex < Pages.Length && Pages[pageIndex].Kind == ShopStoreKind.OfflineFixtureSample; }

        public static ShopOffer[] Offers(int pageIndex)
        {
            switch (pageIndex)
            {
                case 0: return RealPacks();        // 真实 Packs 页（原版本地 11 个 ShopContainer；只读 BoosterTables）
                case 1: return GoldPageMounted ? RealGold() : _daily;   // 🆕 会话447：生产 = Gold Tab 真页（官方 GoldTier1..5）；仅夹具模式回落旧 Daily 样例
                case 2: return _items;             // 🔶 离线 fixture（旧 Items 页）
                case 3: return _vip;               // 🔶 离线 fixture（VIP 壳对齐原版 prefab，货架自编）
                default: return _items;            // 越界页：沿用旧回落（`Buy`/`GrantsOf` 的越界判据仍在）
            }
        }

        /// <summary>🆕 会话444：自检用 —— 丢掉按语言缓存的真实卡包货架数组（下一次 `Offers(0)` 重新从只读表构建）。
        /// 🆕 会话451：离线 mod 生产货架缓存（`_modPacks`）一并清。</summary>
        public static void ResetRealShelfCacheForTest() { _packs = null; _packsLang = null; _modPacks = null; _modPacksLang = null; _gold = null; _goldLang = null; }

        public static string PageLabel(int pageIndex)
        {
            return (pageIndex >= 0 && pageIndex < Pages.Length) ? Pages[pageIndex].Label : "?";
        }

        /// <summary>页签头那句「刷新倒计时」。**我们挑的**（原版是 `TimerDisplay` + 服务端到期时间 +
        /// `MenuShop/RefreshCounter` 词条；`CardShopTab.CheckTimer` 里那个「9 点」分支的常量没解出）。</summary>
        public static string RefreshText { get { return "Refreshes in:"; } }
        /// <summary>刷新倒计时的值。🆕 **2026-10-17（W_A_TimerDisplay）：不再是死串** ——
        /// 走全工程唯一的倒计时件 <see cref="TimerDisplay.ShopRefreshText"/>：
        /// 目标时刻 = `CardShopTab.CheckTimer` 的 **9 点规则**（`< 9 点取当天、否则次日`，再 `+9h`；
        /// 判据 `decomp_full/CardShopTab__CheckTimer.c:20-35`），格式化 = `SupportMethods.GetTimeString`。
        /// ⚠️ **本机时钟**（原版是 `PlayerDataManager.CurrentServerDateTime`；我们没有服务器 —— 本项目允许的偏离）。
        /// <para>⚠️ 这里返回的是**调用那一刻**的文本；`ShopTabPage` 的 `Time` 那一格另挂了
        /// <see cref="TimerDisplay"/> 组件，运行期每秒自己重算（批处理里没有帧循环 ⇒ 取这一刻的值就够）。</para></summary>
        public static string RefreshTime { get { return TimerDisplay.ShopRefreshText(); } }

        /// <summary>商品名的**短名**（没有主图时写在占位板上；太长的折成两行）。
        /// ⚠️ 这是我们为了「占位板别太空」加的，**原版没有这一层**。</summary>
        public static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name.Length <= 14) return name;
            int sp = name.IndexOf(' ');
            return sp > 0 ? name.Substring(0, sp) + "\n" + name.Substring(sp + 1) : name;
        }

        // ============================================================ 拥有 / 购买
        //
        // 🔴 **2026-10-25：拥有数已迁进背包框架层**（`Shell/Inventory.cs` 的 `Inventory<T>` / `ItemInfo<T>`；
        //    判据 = `资料/完全复刻/判据/泛型与启动链.md` §三 #3）。**这里不再自己存一份字典** ——
        //    拥有数的**正本 = `Inventories.Shop`**，落盘 = `InventoryStore`（`WarpforgeInventory/shop.json`）。
        //
        //    原版对位：拥有数在 `PlayerDataManager` 的**每活动一份 `TSave`** 里，读走
        //    `InventoryManager.GetOwnedCount(Item)`（`ILiveOpsHandler.cs:71` 的
        //    `SetupEvents(events, blockedEvents, sharedData)` + `LiveOpsEvent<TSave,TData>` 的每事件存档；
        //    见 `判据/泛型与启动链.md` §二）。
        //    ⚠️ **`InventoryStore` 是「`PlayerDataManager` 落地之前的临时本地等价物」** —— 与
        //    `DailyData` / `DraftRunSave` / `CardProgress` 那几份**同一套路**；将来一起并进 `PlayerDataManager`，
        //    迁移路径写在 `InventoryStore` 的类注释里。⛔ 别把它当成原版做法。
        //
        //    ⚠️ **限购 `Available` 不在背包里**（原版它在 store 的 `TSave`、不在 `ItemInfo`）——
        //    我们暂时**寄存在同一份文件**的 `extra` 那一格（`InventoryStore.Save(..., extras)`），
        //    等 store 的存档落地时搬回去。⛔ 别把 `Available` 塞进 `ItemInfo`（那会污染框架层）。

        /// <summary>每个商品一个**稳定实例**（背包按 id 认条目 ⇒ 同一个 key 必须恒给同一个 `ShopItem`）。🔴 2026-10-27（B1UI）：**这本字典不承担顺序职责** —— 全仓只有 `TryGetValue`/`Add`/`Clear` 三处用法、**没有一处 `foreach`**；货架画出来的顺序 = `Offers(pageIndex)` 那三个**定长数组的字面量次序**（⇒ 账上「字典 ⇒ 丢顺序」那条**前提不成立**）。⚠️ 但原版 `FixedStoreData.get_Items`「`items` 在前 + `offerLists` 按列表序展开」那一层我们本来就没有（那三份 store SO **没导出**）⇒ **数组次序本身的对错仍无判据**，⛔ 别把这条当「顺序已验证」。</summary>
        static readonly Dictionary<string, ShopItem> _shopItems = new Dictionary<string, ShopItem>();

        static string KeyOf(int pageIndex, string name) { return pageIndex + "/" + name; }

        static ShopItem ItemFor(int pageIndex, int i)
        {
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return null;
            string k = KeyOf(pageIndex, o[i].Name);
            ShopItem it;
            if (_shopItems.TryGetValue(k, out it) && it != null) return it;
            it = new ShopItem(k, o[i].Name);
            _shopItems[k] = it;
            return it;
        }

        /// <summary>背包存档名（`WarpforgeInventory/shop.json`）。</summary>
        public const string InventoryName = "shop";

        static bool _seeded;

        /// <summary>建条目 + 用出厂值播种 + 读盘覆盖。**读口/写口都会先走它**（幂等）。</summary>
        static void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            var inv = Inventories.Shop;
            for (int p = 0; p < Pages.Length; p++)
            {
                var arr = Offers(p);
                for (int j = 0; j < arr.Length; j++)
                {
                    // 🆕 会话444：真实容器货架的「已拥有」只认 BoosterInventory（Inventories.Containers），
                    // ⛔ 不在自编 `Inventories.Shop` 里给它播假拥有数/假限购。
                    if (arr[j].IsRealContainerOffer) continue;
                    // 🆕 会话447：Gold Tab 真钱 IAP 资源包同上 —— 不播种、不落盘、无旧模拟拥有数。
                    if (arr[j].IsRealGoldOffer) continue;
                    var it = ItemFor(p, j);
                    if (it == null) continue;
                    // 出厂值 = 表里的 `Owned`（那件出厂是不是已经攥着几张）
                    if (inv.Get(it) == null) inv.Add(it, arr[j].Owned);
                }
            }
            var extras = InventoryStore.Load(InventoryName, inv);
            // 限购：盘上有就盖回静态表（`Available` 是结构体数组里的字段 ⇒ 改的就是那一格）
            if (extras != null && extras.Count > 0)
            {
                for (int p = 0; p < Pages.Length; p++)
                {
                    var arr = Offers(p);
                    for (int j = 0; j < arr.Length; j++)
                    {
                        if (arr[j].IsRealContainerOffer || arr[j].IsRealGoldOffer) continue;   // 🆕 会话447
                        int av;
                        if (extras.TryGetValue(KeyOf(p, arr[j].Name), out av)) arr[j].Available = av;
                    }
                }
            }
        }

        /// <summary>把「拥有数（背包）+ 限购（extra）」一起落盘。</summary>
        /// <returns>🆕 **2026-10-31（`B104_P3`）**：这次算不算成功 —— 落盘门**关着**（批处理 / 自检）⇒ 设计上的空操作
        /// ⇒ `true`；门**开着却写失败** ⇒ `false`（`InventoryStore` 已出声，这里再补一条带后果的 LogError）。
        /// ⚠️ 原来返回值被丢掉 ⇒ **买到了却重启清零**，而 `Buy` 照样回「名字 ×N」（= 谎报买到）。</returns>
        static bool PersistShop()
        {
            var extras = new Dictionary<string, int>();
            for (int p = 0; p < Pages.Length; p++)
            {
                var arr = Offers(p);
                for (int j = 0; j < arr.Length; j++) { if (arr[j].IsRealContainerOffer || arr[j].IsRealGoldOffer) continue; extras[KeyOf(p, arr[j].Name)] = arr[j].Available; }
            }
            bool ok = InventoryStore.Save(InventoryName, Inventories.Shop, extras);
            if (ok || !InventoryStore.StoreOn) return true;
            Debug.LogError("[Shop] 商店存档**没能落盘**（" + (InventoryStore.LastStoreError ?? "没给出原因")
                         + "）⇒ 这次购买**不算数**（重启会清零，⛔ 不假装买到了）");
            return false;
        }

        /// <summary>自检用的目录改写口（转给 <see cref="InventoryStore.OverrideDir"/>）。</summary>
        public static string OverrideDir
        {
            get { return InventoryStore.OverrideDir; }
            set { InventoryStore.OverrideDir = value; }
        }
        /// <summary>最近一次落盘去的文件（自检读它做「真写下去了」的判据）。</summary>
        public static string LastStorePath { get { return InventoryStore.LastStorePath; } }
        /// <summary>最近一次落盘失败的原因（成功时 `null`）。</summary>
        public static string LastStoreError { get { return InventoryStore.LastStoreError; } }
        /// <summary>存档完整路径（日志/自检用）。</summary>
        public static string StorePath { get { return InventoryStore.StorePath(InventoryName); } }

        /// <summary>自检用：删掉存档文件（**自检必须调它**，否则会读到上一趟的残留）。</summary>
        public static void DeleteStoreForTest() { InventoryStore.Delete(InventoryName); }

        /// <summary>自检用：重读盘（先清背包 → 重新播种 → 读盘）。</summary>
        public static void ReloadForTest()
        {
            Inventories.Shop.ClearForTest();
            _seeded = false;
            EnsureSeeded();
        }

        /// <summary>这一件现在拥有几张。**正本 = 背包**（`Inventories.Shop`）；条目还没有时回表里的出厂值。
        /// ⚠️ **「全解锁」边界**：这里只管**显示**，不参与任何解锁判定（卡池本来就全解锁）。</summary>
        public static int OwnedOf(int pageIndex, int i)
        {
            EnsureSeeded();
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return 0;
            // 🆕 会话444：真实容器货架的拥有数 = 真实容器背包 `Inventories.Containers`（经 BoosterOpenOwned.OwnedCount）。
            // ⛔ 不读自编 `_cards` 的 Owned（那些假数已随旧页下线）；真实容器没有库存 ⇒ 0。
            if (o[i].IsRealContainerOffer) return BoosterOpenOwned.OwnedCount(o[i].ContainerId);
            if (o[i].IsRealGoldOffer) return 0;   // 🆕 会话447：Gold Tab 真钱 IAP 资源包 —— 本地无购买/拥有真源，恒 0（不读旧模拟库存）
            var it = ItemFor(pageIndex, i);
            var info = it != null ? Inventories.Shop.Get(it) : null;
            return info != null ? info.Amount : o[i].Owned;
        }

        /// <summary>限购还剩几次（`Available Counter` 的 `1/5`）。0/0 = 这一件没有限购信息 ⇒ **不画那个件**。</summary>
        public static int AvailableOf(int pageIndex, int i)
        {
            EnsureSeeded();
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return 0;
            if (o[i].IsRealContainerOffer) return 0;   // 🆕 会话444：原版限购余数本地查不到 ⇒ 0（不编）
            if (o[i].IsRealGoldOffer) return 0;        // 🆕 会话447：IAP 资源包无本地限购真值 ⇒ 0（不编）
            return o[i].Available;
        }

        /// <summary>🆕 2026-10-03：**要不要先弹「传奇重复购买」确认框**。
        /// 判据 = `d:/2/tools/decomp_full/CatalogItemContainer__TryPurchase.c`：
        /// `Item != null &amp;&amp; Item.Rarity == 4 &amp;&amp; InventoryManager.GetOwnedCount(Item) == 1`
        /// ⇒ `WindowsManager.ShowPopUp(`**`MenuShop/ExtraLegendaryWarning`**`, 取消=`MainMenu/General/Cancel`,
        /// 确认=`MainMenu/General/OK`)`，**确认回调（`&lt;TryPurchase>b__8_0`）才走真正的购买**；
        /// 其余情况**直接买**（那一段的 `LAB_18078d9f8`）。
        /// 🔴 **`Rarity` 的值是我们挑的**（商品表本来就是我们的，原版从服务端 item 拿）——
        /// 见 `ShopOffer.Rarity` 的注释。⚠️ `AvailableMax &gt; 0` 且 `Available == 0` 时**原版也拦**
        /// （那是限购售罄，另一条），我们这里**只做稀有度这一条**（限购由 `ShopData.Buy` 自己如实记）。</summary>
        public static bool NeedsLegendaryConfirm(int pageIndex, int i)
        {
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return false;
            // 🆕 2026-12-26（会话442 · B2 A2）：原版这条只在 `CatalogItemContainer` 里对 `RawCardScript` 传奇卡执行。
            // 之前只判 Rarity+Owned，自编卡包 SW 被硬塞 Rarity=4 ⇒ 对卡包误弹「卡组只能带一张传奇」。
            // 现在必须同时是真实 RawCard 种类；现自编货架没有 RawCard ⇒ 恒 false；将来真卡目录项带 Kind=RawCard 才会弹。
            return o[i].Kind == ShopOfferKind.RawCard && o[i].Rarity == 4 && OwnedOf(pageIndex, i) == 1;
        }

        /// <summary>`MenuShop/ExtraLegendaryWarning` 那句的**文案**（**每次现查** `Loc` —— `Loc` 不发事件，
        /// 取词条一律走这里，换语言之后同一次开窗能拿到新的一行）。
        /// 🔴 **2026-10-24（`A11` · 铁律 5 就地订正）：原来这里写「本地没有英文原文 ⇒ 表里那两列是我们写的」——
        /// 【错，且与事实相反】**：**官方本地化表两列都有**，且与 `Core/Loc.cs` 那条 Entry **逐字相同**
        /// （`数据/游戏数据/官方本地化_en+zh-CN.json` 的 `terms["MenuShop/ExtraLegendaryWarning"]`，现读）。
        /// 错因 = 「本地全库扫这个键 0 命中」被读成「原版没有」—— 它其实由**远端 Addressables 的本地化包**
        /// 下发、不在客户端安装目录里（同族教训 → `CLAUDE.md` 铁律 2 的 2026-10-14 更正）。
        /// 键名有出处 = 原版 `CatalogItemContainer__TryPurchase` 的 `0x42D24E0`（地址表实读）。
        /// 🆕 **2026-10-18（波 1 · P3）**：原来这里是 `public const string` 写死的中文 ⇒ **英文档也印中文**；
        /// 改成读词条之后中文列与改前那句**逐字相同** ⇒ 中文档零变化。
        /// ⚠️ **`const` → 属性** ⇒ 不能再当编译期常量用（`case` 标签 / 特性实参 / 别的 `const` 初值）；
        /// 全仓消费点只有 `Shell/ShopWindow.cs` 一个普通实参（现读 `grep`）⇒ 安全。</summary>
        public static string LegendaryWarnText { get { return Loc.T("MenuShop/ExtraLegendaryWarning"); } }

        /// <summary>🆕 **2026-10-12（A439）：这一件买到手要画进【领奖窗】的那几条奖励**
        /// （对位 = 原版 `ShopOfferBase.Items` / `ShopOfferDataV2.offerItems`）。
        /// <para>⚠️ **`null` 有两个来源，调用方必须**分开**处理**：① **越界**（`pageIndex` / `i` 不在表里）；
        /// ② **这一件本来就没有奖励表** —— 今天**只有卡包那四件**（容器档 ⇒ 走开包窗，见 `_cards` 的注释）。
        /// `Shell/ShopWindow.DoBuy` 那两路正是**先按 `Type == "Booster Pack"` 分档、再读本口**
        /// （⛔ 别拿 `null` 当分档判据 —— 那样「越界」与「容器档」两件事会混在一起）。</para>
        /// <para>⛔ **别在窗那边再写一份奖励表**（判据只此一处 —— 同仓「两处写同一条规则 = 迟早不一致」）。</para></summary>
        public static CampaignData.RewardSpec[] GrantsOf(int pageIndex, int i)
        {
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return null;
            return o[i].Grants;
        }

        /// <summary>买一件。**旧离线 fixture 模拟边界**：不扣钱、不判定余额，只做三件事：**拥有数 +1、限购 -1（有的话）、打一条日志**。
        /// 🆕 会话446（Phase C）：真实容器条（`IsRealContainerOffer`）先在此分叉 —— 无带证据报价 ⇒ `BuyTradeNotWired`；有 ⇒ `OfflineShopLedger.TryBuyBooster`
        /// （真实 Wallet 扣款 + 真实 Inventories.Containers 入库 + 回读/回滚），成功回 `名字 ×新拥有数`，失败回 `ShopSentinelOf(outcome)` 且 `PurchaseSucceeded=false`。
        /// 返回一句「买到了什么」给自检/日志用。
        /// <para>🆕 **2026-10-12（A439）**：本函数**只记账**（到手的那几条奖励读
        /// <see cref="GrantsOf"/>，**开窗在 `Shell/ShopWindow.DoBuy`** —— 两件事分家，同原版：
        /// 原版是服务端回包之后才 `RewardService.Collect(...)`）。</para>
        /// <para>⚠️ **本件没往 `Wallet` 记一笔**（商品档买了不会让 HUD 上的资源数变多）：我们这一侧的「到手」
        /// 就是 `Owned + 1` + 限购 −1（用户 2026-09-17 边界②：**不做真实经济**）；
        /// 真去调 `Wallet.Grant` 会让 `Shell/DailyData.cs` 那句「全工程唯一发奖口、6 个调用点全在本文件」
        /// **当场变错**（而那个文件不在本件白名单）⇒ **要不要把商店也接成 `Wallet.Grant` 的调用方，
        /// 留给调度台裁**（接的话得同批改那句注释）。</para>
        /// <para>⚠️ **2026-10-12 顺手订正**：本段原来（错误地）挂在 `NeedsLegendaryConfirm` 头上
        /// —— 它写的却是 `Buy` 的事（`Buy` 挪到下面之后文档没跟着走）。现在挪回它该在的地方。</para></summary>
        public static string Buy(int pageIndex, int i)
        {
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return BuyNotFound;
            // 🆕 2026-12-26（会话444 · B2 Phase B 第一片）：**真实容器货架一律不走旧自拟购买链**（不扣假 Available、不进旧 RollPack）。
            // 🆕 会话446（Phase C）：真实容器改走 `OfflineShopLedger` 的**真实离线交易**：真实 Wallet 扣款 → 真实 Inventories.Containers +1 → 回读确认，失败回滚。
            //   但价格只认 `OfflineBoosterPriceBook` 的带证据报价；生产表为空（无原版价格真源）⇒ 11 件在这里仍返回 `BuyTradeNotWired`，不扣款、不入库。
            if (o[i].IsRealContainerOffer)
            {
                if (!OfflineBoosterPriceBook.HasTradablePrice(o[i].ContainerId)) return BuyTradeNotWired;
                if (!ShopPriceRules.IsPurchasable(o[i].Price)) return o[i].Price.IsRealMoney ? BuyRealMoney : BuyPriceUnavailable;
                ShopTradeOutcome oc = OfflineShopLedger.TryBuyBooster(o[i].ContainerId);
                if (oc.Success) return o[i].Name + " ×" + oc.OwnedAfter;
                return ShopSentinelOf(oc);
            }
            // 🆕 2026-12-26（会话443 · B2 A4）：**数据层也拒绝不可付的报价**（真钱任何档：离线没有真实支付通道、绝不发起支付；unavailable / 未定义币种：原版即 `--`）。
            // 原版 `PriceDisplayButton.Setup(IShopOffer)` 把这一档做在 `Interactable = false` / IAP 明细上；这里再挡一次 ⇒ 绕过按钮直调 `Buy` / `DoBuy` 也买不走、不动拥有数/限购、不弹等待窗。
            if (!ShopPriceRules.IsPurchasable(o[i].Price)) return o[i].Price.IsRealMoney ? BuyRealMoney : BuyPriceUnavailable;
            if (SoldOut(pageIndex, i)) return BuySoldOut;   // 🔴 原版「限购售罄」闸（判据 → `SoldOut`）
            string k = pageIndex + "/" + o[i].Name;
            // 🆕 2026-10-25：**拥有数的正本 = 背包**（`Inventories.Shop`）—— 不再自己记字典
            var it = ItemFor(pageIndex, i);
            if (it != null) Inventories.Shop.Add(it, 1);
            bool cutAvailable = o[i].Available > 0;
            if (cutAvailable) o[i].Available--;            // struct 存在数组里 ⇒ 改的是数组那一格（`Offers` 返回的就是它）
            // 🆕 **2026-10-31（`B104_P3`）**：原来 `PersistShop()` 的返回值被丢掉 ⇒ 写盘失败也回「名字 ×N」（谎报买到）。
            //   现在：真写失败 ⇒ **把内存改动撤回去**（盘上那份没变，内存也回到盘上的样子）+ 回失败哨兵
            //   （调用方 `Shell/ShopTabPage.cs` 走原版 `OnPurchasedFailed` 那一支）。
            if (!PersistShop())
            {
                if (it != null) Inventories.Shop.Add(it, -1);
                if (cutAvailable) o[i].Available++;
                return BuyPersistFailed;
            }
            return o[i].Name + " ×" + OwnedOf(pageIndex, i);
        }

        /// <summary>自检用：把拥有数（背包）与限购推回初值 —— **限购按出厂快照逐件还原**（全部页/件，不再只写死第 1 页那两件）。🔴 **2026-11-01（`B111_R3W` · 账 N137）**：**不再删默认目录的存档**（只在**自检注入的临时目录** `OverrideDir` 上删 —— 不注入 ⇒ 一个字节都不碰玩家真存档）。
        /// <para>⚠️ **改前**它会删**默认目录**的存档文件（`DeleteStoreForTest` → `InventoryStore.Delete`）；**2026-11-01（`B111_R3W` · 账 N137）已改成：只在 `OverrideDir` 被注入时删**（批处理无注入 ⇒ `InventoryStore.StoreOn == false` 本来就删不到；**真 Play 无注入时现在也不再删**）。</para><para>⚠️ `ShopTabPage.OwnedRefusals` / `AffordRefusals` 是**单调递增的全局计数**、本函数**不**重置它们（`ResetOwnedAffordForTest` 全仓 0 调用点）⇒ 断言只能写「前后差」，⛔ 写绝对值会跨节污染。</para></summary>
        public static void ResetForTest()
        {
            Inventories.Shop.ClearForTest();
            _shopItems.Clear();
            _seeded = false;                                 // 下次读口重新播种（出厂值）
            RestoreAvailableFromFactory();                   // 按出厂快照逐件还原（原为写死 `_cards[0].Available = 1; _cards[1].Available = 2;` ⇒ 其余页/件的 `Available` 从不还原）
            if (!string.IsNullOrEmpty(OverrideDir)) DeleteStoreForTest();   // 🔴 2026-11-01（B111_R3W · 账 N137）：只在**自检注入的临时目录**上删档；没有注入 ⇒ 不碰默认目录（玩家真存档）
        }

        // ============================================================ 诊断

        public static string Dump()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("Shop：");
            for (int p = 0; p < Pages.Length; p++)
            {
                if (p > 0) sb.Append(" · ");
                sb.Append(Pages[p].Label).Append(" ").Append(Offers(p).Length).Append(" 件");
            }
            // 🆕 **2026-10-12（A439）**：把奖励表那一列摆成**可观测口径**（⛔ 不是静默数据）——
            //   ⚠️ **2026-10-27（B88_E12）就地订正**：原来这里写「今天 = `6/10`」与「`Editor/ShopScene.cs` 只是 `Log` 它、**没有断言**」—— **两句都过期**：加了 VIP 页那 2 件（1 件有 `Grants`）之后是 **`7/12`**；而 `Editor/ShopScene.cs:2077` 那条 **`CheckTrue(dump.Contains("有奖励表 6/10 件"))` 是有断言的**（本批加页后它会红，已写进交接）。每页件数变了这一格要跟着变。
            int withGrants = 0, total = 0;
            for (int p = 0; p < Pages.Length; p++)
            {
                var o = Offers(p);
                total += o.Length;
                for (int i = 0; i < o.Length; i++) if (o[i].Grants != null) withGrants++;
            }
            sb.Append(" · 有奖励表 ").Append(withGrants).Append("/").Append(total).Append(" 件");
            return sb.ToString();
        }

        // ============================================================ 🆕 VIP 页（第 4 页 · 原版 `VIPCardShopTab : CardShopTab`）
        //
        // ---- 这一页我们有什么、缺什么（判据全在反编译里，别再重查）----
        // · **有**：页 prefab（`Card Shop VIP Tab Variant` —— 几何 / 字段 / 词条键全部实读得出）、
        //   生命周期（`VIPCardShopTab__{OnOpen,OnClose,ToFocus,VipTimerOnOnRunOutOfTime,CheckVIPState}.c`）；
        // · **两个「以为要服务端」的其实是本地逻辑**：`Store.CanPurchase` = `DailyStore.get_CanPurchase`
        //   （RVA `0x8CC740`：`requiredItem == null` ⇒ true；否则背包里有它）·
        //   `InventoryManager.GetExpirationDate(RequiredItem)` = 背包里那条实例的 `EphemeralState.EphemeralEndTime`。
        //   🔴 **2026-10-28（B88_B5 · 铁律 5 就地订正）**：这两句原来写的是「都在**服务端**」—— **错**。
        //   真正缺的只有**一格输入** `DailyStoreData.requiredItem`（那份 store SO 未导出）⇒ 见 `CanPurchase()`。
        // ⇒ 输入为空时按原版**条件①**返回「可买」并**出声**，⛔ 不许编一个真值冒充原版。

        /// <summary>本机 VIP 态 = 原版 `DailyStore.CanPurchase` 那一条（**本地逻辑**，见 <see cref="CanPurchase"/>）。
        /// <para>取值：① 自检 override 过 ⇒ 用它（<see cref="SetVipForTest"/>）；② 否则**按原版公式算**。</para>
        /// <para>🔴 **2026-10-28（B88_B5 · 铁律 5 就地订正）**：原来这里写「原版 = **服务端** `Store.CanPurchase`」——
        /// **那是错的**（旧记录把「输入取不到」写成了「语义在服务端」）。判据 → `判据/B88_R6_ShopStore购买链_VA判定.md` §三。</para>
        /// <para>两态都要能走一遍（原版 `CheckVIPState` 本来就是两条分支）⇒ 自检用 <see cref="SetVipForTest"/>。</para></summary>
        public static bool IsVip { get { return _vipForTest ?? CanPurchase(); } set { _vipForTest = value; } }

        /// <summary>VIP 到期时刻 = 原版 `InventoryManager.GetExpirationDate(Store.RequiredItem)` ——
        /// **本地可算**（背包里那条实例的 `EphemeralState.EphemeralEndTime`），缺的只是输入 `RequiredItem`
        /// （`DailyStoreData.requiredItem`，那份 store SO 未导出）⇒ 输入为空时给 <c>null</c>
        /// ⇒ 页头那颗倒计时显示 `--` 并由 `TimerDisplay` **出声一次**（⛔ 不编日期）。
        /// <para>🔴 **2026-10-28（B88_B5 · 铁律 5 就地订正）**：原来这里写「**服务端值**，本机取不到」——
        /// **错**，机制是本地（判据 = `InventoryManager__GetExpirationDate_object_.c` 逐句，见 R6 §3·3）。</para></summary>
        public static System.DateTime? VipExpiresAt { get { return null; } }

        /// <summary>`TimerDisplay` 在「目标取不到」时要打出来的那句原因（按 `what` 去重，只响一次）。</summary>
        public const string VipExpiryUnknownReason =
            "原版 VIP 到期时刻 = InventoryManager.GetExpirationDate(Store.RequiredItem)（LiveOps store 的 RequiredItem，本地没有那份 SO）";

        /// <summary>自检用：切 VIP 态（`true` = 原版 `Store.CanPurchase` 为真那一条分支）。⚠️ 切完要**重跑 `ShopTabPage.Setup()`**（或切一次页签 = `OnOpen`）才会重判——原版也是 `CheckVIPState()` 那一刻才切节点。</summary>
        public static void SetVipForTest(bool vip) { IsVip = vip; }

        /// <summary>🔴 **VIP 页的货架 —— 也是我们编的**（原版这一页是 `VIPCardShopTab` 自己那份 `DailyStore` 的报价，
        /// 与另外三页一样在服务端；那份 store SO 本地没导出）。
        /// <para>只为把界面与<b>两条购买路</b>点通：第 1 件是**容器档**（`Type == "Booster Pack"` ⇒ 买完开包窗，
        /// 见 `ShopTabPage.DoBuy`），第 2 件是**商品档**（有 `Grants` ⇒ 买完开领奖窗）。主图用同族里查得到的那张
        /// `40K_shop_offer_booster_generic`（原版这两个槽的图在运行期由服务端给，prefab 里 `m_Sprite` 是 0）。</para>
        /// <para>🔶 自己设计（非原版）：VIP 页商品表 · 原版报价在服务端（`VIPCardShopTab` 的 `DailyStore`，SO 未导出）·
        /// 调度台 2026-10-27 裁定（与另外三页同一处置：本文件文件头那句「下面这张表是**我们编的**」一并覆盖本表）。</para></summary>
        // 🔶 自己设计（非原版）：VIP 两件同样降为 `OfflineShopManifest.Vip()`（显式 OfflineFixture；条目注记见清单）。
        // 🆕 会话444：生产 VIP fixture 页只挂 `VipMounted()`（1 件商品档；自编假卡包 `VIP Booster Cache` 已下线，不再由 Catalog builder 画卡包）。
        static ShopOffer[] _vip = OfflineShopManifest.VipMounted();

        // ============================================================ 原版 `DailyStore.CanPurchase`（类尾 · 新成员一律追加在这里）
        /// <summary>VIP 页那份 store 的 `requiredItem` id（= 原版 `DailyStoreData.requiredItem` 那个
        /// `LoadableReference<ObtainableItem>` 解出来的 id）。
        /// <para>🔴 **本地取不到**（那份 store SO 由远端 LiveOps 下发）。本批已逐处搜空：
        /// ① `d:/2/新解包资源/assets_full/**/*.json` —— `requiredItem` / `DailyStore` 全 **0 命中**；
        /// ② 安卓 1.35.0 `UnityDataAssetPack.apk`（`D:/2/tools/xapk_remote/`，186 条目 / 85 个 Addressables 束）——
        ///    **束清单里没有 store / liveops 这一类**（最接近的 `specialofferscontentlocal` 也 0 命中），
        ///    并对 `menus` / `boosterpacks` / `duplicateassetisolationso` / `specialofferscontentlocal` /
        ///    `Waprforge_monoscripts` 五个候选束逐字节搜 `requiredItem` / `DailyStore` —— 全 0；
        /// ③ `D:/2/关服前存档/…/Everguild_Warpforge_Unity_Cache` 那 3 个缓存包（allcards / I2Languages / 两张贴图）。
        /// ⇒ 保持空串；**空串 = 原版条件①**（`requiredItem == null` ⇒ `CanPurchase` 为真）。</para></summary>
        public static string RequiredItemId = "";

        /// <summary>自检 override 位（`null` = 没 override，按 <see cref="CanPurchase"/> 算）。</summary>
        static bool? _vipForTest;

        /// <summary>= 原版 `DailyStore.get_CanPurchase`（**纯本地逻辑**，⛔ 不是服务端语义）：
        /// ① `RequiredItem == null` ⇒ **true**（谁都算可买）；② 否则 = 背包里持有该 id 且**数量 &gt; 0**。
        /// <para>判据（VA 级逐指令，2026-10-27 `R6`）：`0x1808CC740` —— `mov rcx,[rbx+0x70]`（`requiredItem`）
        /// → `get_Reference` → `op_Equality(x, null)` 为真则 `mov al,1; ret`；否则
        /// `InventoryManager.Instance.HasItem(x)`（`0xCF7F30` → `HasItemByID` → `0: x.Amount`）。
        /// ⛔ 这一格**没有**货币够不够 / 等级 / 限购 / VIP 档位（逐条排除过）。
        /// 全文 → `资料/完全复刻/判据/B88_R6_ShopStore购买链_VA判定.md` §3·2。</para>
        /// <para>🔶 自己设计（非原版）：**查哪一份背包** —— 原版查 `InventoryManager` 里 `ObtainableItem`
        /// 那一份（远端物品目录）；本仓没有 `ObtainableItem` 这个类型，「按 id 记持有数」的正本是
        /// `Inventories.Shop`（`Inventory&lt;ShopItem&gt;`，`Id = pageIndex + "/" + 名字`，由 `ShopData.Buy` 写）。
        /// 为什么只能这样：`requiredItem` 指向的是远端物品 id，本地既没有那份物品目录、也没有对应背包类型 ·
        /// 调度台 2026-10-28 裁定（该分支今天走不到：`RequiredItemId` 为空 ⇒ 条件① 直接返回 true）。</para></summary>
        public static bool CanPurchase()
        {
            if (string.IsNullOrEmpty(RequiredItemId)) return true;     // 条件① = 原版 `requiredItem == null`
            var inv = InventoryManager.GetInventory<ShopItem>();       // 条件②
            if (inv == null)
            {
                // 红线「不许静默失败」：原版这里是 `InventoryManager.Instance` 单例（为 null 会 NRE）
                Debug.LogWarning("[Shop] `CanPurchase`：`ShopItem` 那份背包没登记 ⇒ 按「买不了」返回"
                               + "（原版走 `InventoryManager.Instance.HasItem`，单例为 null 会 NRE）");
                return false;
            }
            var info = inv.Get(RequiredItemId);
            return info != null && info.Amount > 0;
        }

        // ============================================================ 原版 `ShopStore.RemoveFinishedOffer()`（类尾 · 新成员一律追加在这里）
        /// <summary>= 原版 `ShopStore&lt;TSave,TData&gt;.RemoveFinishedOffer()`（判据
        /// `out_cpp2il_dev_ilspy/Everguild.LiveOps/ShopStore.cs:589-640` 现读）：**倒序遍历**页内报价表，
        /// `!offer.IsActive()` 的**摘掉**（`List.RemoveAt(i)`），遍历到表头为止。
        /// <para>🔴 **`IsActive()` 的语义** = `LiveOpsEventData.IsActive(now, includePlanned: false)`，
        /// 即「`now` 落在 `[start, end]` 内」。我们这一侧**没有报价的起止时刻**（`ShopStore`/`LiveOps
        /// store` SO 本地一份都没导出，同 <see cref="RequiredItemId"/> 那段），⇒ 活跃性判据**由调用方注入**
        /// （`Func&lt;ShopOffer,bool&gt;`）。</para>
        /// <para>⚠️ 今天**没有任何调用方**（同原版：这个方法由 LiveOps 刷新链在拿到新 store 之后调）。
        /// 形状先补齐，判据一旦有了数据就能一条语句接上（铁律 11：差异要做，只有先后）。</para>
        /// <param name="isActive">`null` = 全部算活跃（= 今天：静态表没有结束态）⇒ **一个都不摘**。</param>
        /// <returns>被摘掉的条数。</returns></summary>
        public static int RemoveFinishedOffer(System.Func<ShopOffer, bool> isActive)
        {
            if (isActive == null) return 0;
            int removed = 0;
            for (int p = 0; p < Pages.Length + 1; p++)   // Pages 之外的越界页在 `Offers` 里回落到 `_items`
            {
                var page = PageArray(p);
                if (page == null) continue;
                var keep = new System.Collections.Generic.List<ShopOffer>(page.Length);
                // 原版**倒序**遍历（`for (i = Count-1; i >= 0; i--)`），保留顺序不变 ⇒ 正序筛出的结果与之一致
                for (int i = page.Length - 1; i >= 0; i--)
                {
                    if (isActive(page[i])) keep.Add(page[i]);
                    else removed++;
                }
                if (keep.Count == page.Length) continue;            // 一条没摘 ⇒ 不动这一页
                keep.Reverse();                                     // 倒序收集 ⇒ 翻回原顺序
                SetPageArray(p, keep.ToArray());
            }
            return removed;
        }

        /// <summary>纯函数版（原版那个循环的「筛」那一半）：返回筛完的新数组，`removed` = 摘掉几条。
        /// <para>🆕 2026-10-28（B93_S1）：给自检用 —— 它不碰静态表，所以断言可以随便造两件报价来试。</para></summary>
        public static ShopOffer[] PruneFinished(ShopOffer[] page, System.Func<ShopOffer, bool> isActive, out int removed)
        {
            removed = 0;
            if (page == null) return null;
            if (isActive == null) return page;
            var keep = new System.Collections.Generic.List<ShopOffer>(page.Length);
            for (int i = 0; i < page.Length; i++)
            {
                if (isActive(page[i])) keep.Add(page[i]);
                else removed++;
            }
            return keep.ToArray();
        }

        /// <summary>页号 → 那一页的数组（**越界页**照 `Offers` 的回落规则 = `_items`；`Pages.Length` 本身不存在 ⇒ null）。</summary>
        static ShopOffer[] PageArray(int pageIndex)
        {
            switch (pageIndex)
            {
                case 0: return RealPacks();
                case 1: return _daily;
                case 2: return _items;
                case 3: return _vip;
                default: return pageIndex == Pages.Length ? null : _items;
            }
        }

        /// <summary>把筛完的数组写回那一页（`Offers` 的回落规则同样适用于越界页）。</summary>
        static void SetPageArray(int pageIndex, ShopOffer[] page)
        {
            switch (pageIndex)
            {
                case 0: _packs = page; break;
                case 1: _daily = page; break;
                case 2: _items = page; break;
                case 3: _vip = page; break;
                default: if (pageIndex != Pages.Length) _items = page; break;
            }
        }

        // ============================================================ 🆕 2026-10-29（执行代理 `B97_REMOTE1`）
        //   账 `商店:203` —— 原版 `PurchasePremiumWindow.PremiumArmyPurchaseData.TryPurchase(onPurchase, onFailPurchase)`
        //   的**失败支**（`onFailPurchase`）在本地原本恒不触发（服务端回包本地没有）。
        //
        //   判据（第一权威 = 反编译方法体）：
        //     · `decomp_full/PurchasePremiumWindow.PremiumArmyPurchaseData__TryPurchase.c` = 一句
        //       `PurchasesManager.Instance.Purchase(storeItem, onSuccess, onFailPurchase)` —— 失败支的**来源是服务端**。
        //     · `decomp_full/PurchasePremiumWindow__OnPurchasedFailed.c` = ① `ErrorPopupWindowController.ShowErrorMessage(10)`
        //       （10 = `CustomError.InternetUnreachable`，`Shell/ErrorPopupWindowController.cs:30` 现读）
        //       ② 收掉「正在处理您的购买…」等待框 ③ 清掉 `itemBeingPurchased`。
        //   ⇒ 本地**唯一能真的失败**的一支 = 「这一件在本地取不到」（`pageIndex` / 下标不在表里）——
        //     那本来就是「点了没反应」的静默失败，现在如实走原版失败支（出声 + 错误弹窗）。
        //   ⛔ **不另加余额闸**（用户 2026-09-17 边界②：不做真实经济；原版那一支恒成功）。
        //   ✅ **2026-10-29（执行代理 `B97_SHOP2` · 铁律 5 就地订正）**：原版「限购售罄」（`AvailableMax > 0 && Available == 0`）
        //      **现在【已拦】** —— 调度台 2026-10-29 裁定「要做」，落点 = `SoldOut()` + `Buy` 里那道闸 + `ShopTabPage.Buy/DoBuy` 两处拒绝。

        /// <summary>`Buy` 在「这一件本地不存在」时返回的哨兵。**唯一判据** —— 调用方请用
        /// <see cref="PurchaseSucceeded"/> 判成败，⛔ 别自己拿字符串比（两处写同一条 = 迟早不一致）。</summary>
        public const string BuyNotFound = "越界";

        /// <summary>`Buy` 的那句返回值是不是**成功**（= 原版 `onPurchase` 那一支走不走）。
        /// `false` ⇒ 调用方走原版 `OnPurchasedFailed` 那一支（错误弹窗 + 出声）。
        /// <para>⚠️ **2026-10-29（`B97_SHOP2`）**：`BuySoldOut`（限购售罄）也算**失败**，但调用方要**分开走**——
        /// 原版售罄那一档**没有任何弹窗**（按钮不可点），错误窗只属于服务端回包失败。见 `ShopTabPage.RefuseSoldOut`。</para></summary>
        /// <para>🆕 会话443（B2 A4）：`BuyRealMoney`（真钱离线不可付）/ `BuyPriceUnavailable`（`--`/未定义币种）同样算**失败**。</para></summary>
        public static bool PurchaseSucceeded(string buyResult)
        {
            return buyResult != BuyNotFound && buyResult != BuySoldOut && buyResult != BuyPersistFailed && buyResult != BuyRealMoney && buyResult != BuyPriceUnavailable
                && buyResult != BuyTradeNotWired && buyResult != BuyInsufficientFunds && buyResult != BuyUnknownContainer
                && buyResult != BuyTradePersistFailed && buyResult != BuyTradeRollbackIncomplete;
        }

        // ============================================================ 🆕 2026-10-29（执行代理 `B97_SHOP2`）
        //   账 `商店:297` —— 原版「限购售罄」那一道闸（调度台 2026-10-29 裁定「要做」）。
        //   判据（第一权威 = 反编译方法体）`decomp_full/CatalogItemContainer__Refresh.c:45-51`（限购判定）
        //   与 `:65-77`（合成 `interactable` 并落地）现读：
        //     `iVar5 = CollectionExtensions.GetValueOrDefault(<已购数表>, key)`   ← 已购次数
        //     `if (*(int*)(lVar7 + 0x20) < 1) bVar12 = true; else bVar12 = iVar5 < *(int*)(lVar7 + 0x20);`
        //       （`+0x20` = 限购上限 = 我们的 `AvailableMax`；`max < 1` ⇒ 无限制）
        //     `bVar3 = CurrencyValue.HasEnoughCurrency()` · `cVar2 = 已拥有`
        //     `if (((bVar12 & bVar3) == 0) || (cVar2 != '\0')) uVar4 = 0;`
        //     `Selectable.set_interactable(uVar4)` · `PriceDisplayButton.set_Interactable(uVar4)`
        //   ⇒ **售罄（已购 >= 上限，且上限 > 0）时原版把整格的按钮设成不可点** —— 连 `MenuShop/WaitingPopup` 都不弹。
        //   我们这一侧 `Available` 记的是**剩余**（`Buy` 每买一次 `--`）⇒ 售罄 = `AvailableMax > 0 && Available <= 0`。
        //   ⚠️ 原版那格 `bVar3`（货币够不够）与 `cVar2`（已拥有）本轮**不加**：前者与用户 2026-09-17 边界②
        //      （不做真实经济，原版那一支恒成功）冲突，后者是「可重复购买」的商品表口径。见 `商店:297` 差异列。

        /// <summary>「这一件已售罄」= 原版 `interactable = false` 里**限购**那一格（另两格是货币 / 已拥有）。
        /// <para>判据 `CatalogItemContainer__Refresh.c`：`max < 1 ⇒ 可买`；否则 `已购数 >= max ⇒ 不可买`。
        /// → 本地口径 = `AvailableMax > 0 && Available <= 0`（我们存的是**剩余**次数，见 <see cref="Buy"/>）。</para>
        /// <para>⚠️ 越界下标 ⇒ **false**（那是 <see cref="BuyNotFound"/> 那一档，⛔ 别和售罄混成一句）。</para></summary>
        public static bool SoldOut(int pageIndex, int i)
        {
            EnsureSeeded();
            var o = Offers(pageIndex);
            if (i < 0 || i >= o.Length) return false;
            return o[i].AvailableMax > 0 && o[i].Available <= 0;
        }

        /// <summary>`Buy` 在「这一件已售罄」时返回的哨兵。
        /// <para>⚠️ 与 <see cref="BuyNotFound"/> **必须分开**：越界 ⇒ 原版 `OnPurchasedFailed`（错误弹窗 10 =
        /// `InternetUnreachable`）；售罄 ⇒ 原版**没有任何弹窗**（按钮根本不可点）。判据见本节头。</para></summary>
        public const string BuySoldOut = "售罄";

        /// <summary>🆕 **2026-10-31（`B104_P3`）**：`Buy` 在「买到手了但**没能落盘**」时返回的哨兵。
        /// <para>和另外两个哨兵一样算**失败**（<see cref="PurchaseSucceeded"/> 为 false ⇒ 调用方走原版 `OnPurchasedFailed`
        /// 那一支：错误弹窗 + 出声）。差别在**成因**：越界 / 售罄都是本地闸，这一个是真的写盘不进去
        /// （此时 `Buy` 已把内存改动**撤回**，盘上那份没变）。</para></summary>
        public const string BuyPersistFailed = "落盘失败";

        /// <summary>🆕 2026-12-26（会话443 · B2 A4）：`Buy` 在「报价是真钱（`GameCurrency.realMoney`）」时返回的哨兵 ——
        /// 真钱未知 IAP 串（显示 `--`）与已知 IAP 本地化串两档**离线都不能付**（没有真实支付通道；⛔ 绝不调用真实支付 SDK / IAP）。
        /// `PurchaseSucceeded` 判 false。调用方 `ShopTabPage.Buy/DoBuy` 在进等待窗之前就拒绝（见 `RefusePriceNotPayable`）。</summary>
        public const string BuyRealMoney = "真钱报价离线不可购";

        /// <summary>🆕 同上：`Buy` 在「价格不可用」——`GameCurrency.unavailable` 或未定义币种（原版字面 `--`）——时返回的哨兵。`PurchaseSucceeded` 判 false。</summary>
        public const string BuyPriceUnavailable = "价格不可用";

        /// <summary>🆕 2026-12-26（会话444 · B2 Phase B 第一片）：`Buy` 在「这是真实容器货架条目、离线交易账本/入库/开包（Phase C）尚未接线」时返回的哨兵。
        /// 与越界/售罄/落盘失败/真钱/不可用各档**分开**：调用方 `ShopTabPage.Buy/DoBuy` 与 `BoosterInfoPopup.Buy` 一律拒绝并出声，
        /// 不弹等待窗、不改拥有数/限购、不进自拟 `RollPack`、不谎报买到。`PurchaseSucceeded` 判 false。</summary>
        public const string BuyTradeNotWired = "真实卡包货架：离线交易未接线（Phase C），未购买";

        // ============================================================ 🆕 会话446（Phase C · `Shell/OfflineShopLedger.cs`）
        //   真实容器走离线账本后的失败哨兵（全部属失败档，`PurchaseSucceeded` 判 false；调用方 ⛔ 不得谎报成功）。
        //   生产态因没有原版价格真源 ⇒ 根本到不了这里（仍回 `BuyTradeNotWired`）；这些只在「带证据报价存在」时由账本结果映射。
        /// <summary>真实容器交易：钱包余额不足（前置拒绝，未扣款、未入库）。</summary>
        public const string BuyInsufficientFunds = "真实容器：余额不足（未扣款、未入库）";
        /// <summary>真实容器交易：容器 id 不在 `booster_tables.json` 的 11 个真实 ShopContainer 里（未扣款、未入库）。</summary>
        public const string BuyUnknownContainer = "真实容器：未知容器（未扣款、未入库）";
        /// <summary>真实容器交易：钱包或容器库存写盘失败 ⇒ 已退币/撤库存并回读确认（不谎报成功）。</summary>
        public const string BuyTradePersistFailed = "真实容器：交易落盘失败（已回滚，不扣款不入库）";
        /// <summary>真实容器交易：写失败**且回滚也没能确认**（最严重；`OfflineShopLedger.RollbackIncompleteCount` 同步 +1，⛔ 绝不能当已回滚）。</summary>
        public const string BuyTradeRollbackIncomplete = "真实容器：交易失败且回滚未完成（见日志，需人工核对）";

        /// <summary>真实账本失败 → 商店哨兵（唯一映射；成功由调用方直接拼回执，不走这里）。</summary>
        public static string ShopSentinelOf(ShopTradeOutcome oc)
        {
            if (oc.RollbackIncomplete) return BuyTradeRollbackIncomplete;
            switch (oc.Failure)
            {
                case ShopTradeFailure.UnknownContainer: return BuyUnknownContainer;
                case ShopTradeFailure.PriceUnavailable: return BuyTradeNotWired;
                case ShopTradeFailure.UnsupportedCurrency: return BuyPriceUnavailable;
                case ShopTradeFailure.InsufficientFunds: return BuyInsufficientFunds;
                case ShopTradeFailure.PersistenceUnavailable: return BuyTradePersistFailed;
                case ShopTradeFailure.WalletWriteFailed:
                case ShopTradeFailure.ContainerWriteFailed: return BuyTradePersistFailed;
                default: return BuyTradePersistFailed;
            }
        }

        // ============================================================ 🆕 2026-10-31（执行代理 `B106_W65` · 类尾）
        //   `ResetForTest()` 原来只还原 `_cards[0]` / `_cards[1]` 两件的限购，其余页/件的 `Available`
        //   一旦被 `Buy` 扣掉就永远停在那个值（`B106_W63` 报告 §⑤·2 实测：`A439 ③` 买走 `_daily[0]`
        //   从 1 压到 0，并一直留到整个宿主收尾）⇒ 改成**按出厂快照逐件还原**。
        //   ⚠️ 快照**必须在本类静态构造里取**（本字段声明在类尾是刻意的）：C# 静态字段初始化按**声明序**执行，
        //   而 `_cards` / `_daily` / `_items` / `_vip` 都声明在本字段之前 ⇒ 本字段拿到的就是**字面量出厂值**，
        //   不可能被 `EnsureSeeded` 读盘、被 `Buy` 扣减、被自检临时代码改表污染（那些都发生在类型初始化**之后**）。

        /// <summary>出厂限购快照（`KeyOf(页, 商品名)` → 字面量 `Available`）。类型初始化时取一次、此后只读。</summary>
        static readonly Dictionary<string, int> _factoryAvailable = CaptureFactoryAvailable();

        static Dictionary<string, int> CaptureFactoryAvailable()
        {
            var snap = new Dictionary<string, int>();
            for (int p = 0; p < Pages.Length; p++)
            {
                if (IsRealShelfPage(p)) continue;   // 真实货架不参与旧限购快照（也避免 ShopData 静态初始化期就触发 Loc 载入）
                if (Pages[p].Builder == ShopCellBuilder.GoldInAppOfferCell) continue;   // 🆕 会话447：Gold 真页同理（不触发 Loc、不进退款快照）
                var arr = Offers(p);
                for (int j = 0; j < arr.Length; j++) { if (arr[j].IsRealContainerOffer || arr[j].IsRealGoldOffer) continue; snap[KeyOf(p, arr[j].Name)] = arr[j].Available; }
            }
            return snap;
        }

        /// <summary>`ResetForTest` 用：把每一页每一件的 `Available` 按出厂快照写回。
        /// <para>按**名字**查快照而不是按下标：第 5 页与第 1 页共用 `_cards`（写两次同值、幂等），
        /// 且 `RemoveFinishedOffer` 换过数组之后下标会变、名字不变。</para></summary>
        static void RestoreAvailableFromFactory()
        {
            for (int p = 0; p < Pages.Length; p++)
            {
                var arr = Offers(p);
                for (int j = 0; j < arr.Length; j++)
                {
                    if (arr[j].IsRealContainerOffer || arr[j].IsRealGoldOffer) continue;
                    int av;
                    if (_factoryAvailable.TryGetValue(KeyOf(p, arr[j].Name), out av)) arr[j].Available = av;
                }
            }
        }
    }
}
