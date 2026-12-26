# C 域只读调查：商店 / 经济与货币 / 库存与物品 / 卡包开包 / 付费交易

> 调查时点：2026-12-26 22:58（UTC+8）。角色：只读调查子代理；未改源码/账本/资料正本，未跑游戏、Unity、构建或 git。只新建本报告。  
> 口径：用户要「运行时动态新数据为主」。本报告把**原版静态真值、离线 mod 运行、复刻 Editor 自检、复刻 Player 截图、正在写的通用探针**严格分开，不把任一旧截图或 Editor 绿灯冒充动态运行 trace。

## 〇、结论先行

1. **C 域目前没有一条像 D2「收藏→张牌入场动画」那样双端齐全的专用只读动态探针链。** 原版 PC 离线 mod 的现有商店/货币探针是历史调试/修补件：有的会改写词条、补对象、改奖励行为，有的只按 F10 打一次布局；没有价格、钱包、库存、开包帧时序的统一 trace。复刻只有 D2 专用的 `ShellTraceProbe`，C 域靠 Editor 断言与少量 Player 截图。
2. **会话 446 的新原版运行样本没有进入商店**：`d:/4/_tmp_view/s446_oracle/run1/` 只有主菜单/收藏/社交截图与 D2 trace；没有 C 域 golden。原版离线客户端的商店本身被离线 mod 重写（OFF170：13 个显示/自造包、免费体验、开包不入库等），**不能把它的商品、价格、扣币、保底当原版线上真值**；未改的原版控件/动画 prefab 至多作 L3 结构/表现参考。
3. **复刻真动态证据只到旧 PlayerBuild**：`s443_accept/shots`、`s444_accept/shots` 是复刻 PlayerBuild 真鼠标截图+player.log，不是原版；前者已被后者的真实 Packs 页取代，后者仍是会话 444 的真实 Packs+fixture Items/VIP，尚未含 Phase C 交易接线后的新实跑、更不含 22:40 才交回的 Gold Tab 真页。`s445_accept`、`s446_accept` 只有 Editor 宿主日志；`s446_accept` 的 PlayerBuild 成功不等于 Player 运行验收。
4. **会话 447 刚交回的 Gold Tab/真实卡包详情改动是「已施工待验」**：`GoldOfferShelf.cs`、`GoldOfferCell.cs`、`ShopGoldCatalog_Assert.cs` 均在 22:39–22:44 出现且无 `.meta`，`ShopStorefrontManifest/ShopData/ShopTabPage/BoosterInfoPopup/OfflineShopManifest/ShopPrice/ShopScene` 同期修改；`s446_shop2/typecheck_final.log` 仅 22:45 的运行时 0/编辑器 0，`_tmp_view/shop_selftest_gold` 不存在，无新 Editor 结果、无报告/账本更新、无 Player 重打包实跑。
5. **通用底座在 22:55–22:58 已经落文件，但仍施工中、未验收**：`Core/ShellRuntimeProbe.cs`、`Probes/ShellRuntimeOracleProbe.cs`、`wf_runtime_run.py`、`wf_runtime_diff.py`、`wf_pixdiff.py` 已出现；本调查时没有 `Unity/工具/wf_runtime/scenarios`，没有 C 场景或 C 状态适配器，没有新 trace。它是通用节点采样器（snapshot/watch），不是钱包/库存逻辑探针。故 C 域只能记「🚧 通用底座潜在可采、尚无 C 实据」，不能记已覆盖。
6. **静态对照已发现需动态证伪的高风险点**：① 复刻钱包跨面键不一致（尤其黑石/票券：顶栏走 `WalletKey=null` 显示 0，商店报价却用另两把键默认 2000，可能「扣了但顶栏没变」）；② 真实容器开包只在 UI 展示五张，只扣卡包，不入卡、不加保底/副本；③ 保底仅详情显示 `0/30`，摇奖没有 30 抽强制传奇；④ Phase C 购买成功只入库并刷 `Open(n)`，而原版 `ShopContainer.OnAfterPurchase` 是购买后直接 `ContainerService.OpenContainer`；⑤ 所有真实未拥有商品仍 `--` 灰禁，真钱 Gold 全 `--`，生产无法用真鼠标触发购买成功/真开包，Phase C 全凭 Editor 合成价。
7. 本报告共 **85 个 ID**（核心商店/钱包/库存/开包/付费 77 条，其中 C-W-09 是跨面一致性的覆盖审计项；周边经济出口 8 条）。按探针覆盖主判定：**✅ 0 · 🟡 45 · 🚧 7 · ❌ 33**（见 §四逐行；同一项常同时有 Editor 自检与 Player 截图，🟡只表示现有最高档局部证据，不升格为专用动态）。

## 一、范围与证据等级

- **C 核心**：从主菜单进商店，到店壳/页签/货架/详情/购买/开包，以及它们直接读写的钱包、库存、报价/支付对象。  
- **C 周边**：原版确有、会直接改变钱包/物品库存或收费的出口（RewardWindow、每日/连胜、锻造、野牌合成、重复卡出售、Gacha 活动、兑换码）。它们各有自己的大域审计，本文只到「经济状态 + 界面出口」粒度，不逐控件展开战役/任务全页。
- **L0 静态**：`d:/2/新解包资源/assets_full/**` prefab/MonoBehaviour、`out_cpp2il_dev_ilspy`、`decomp_full`、官方本地化。只证明原版结构与代码路径。
- **L1 Editor 自检**：复刻 Unity Editor 批处理宿主；可造夹具、直调方法、推进时钟。**不是运行期 Player 数据，更不是原版 oracle**。
- **L2 复刻 Player**：`_tmp_view/player/WarpforgePlayer.exe` 进程的真输入/截图/日志。现有 C 证据仅静态截图和日志，没有专用遥测。
- **L3 原版离线运行**：`E:/warpforge/game` 原版引擎 + 离线假服务端 + mod。商店/钱包/库存部分被 mod 改，标 `modded`。
- **L4 双端动态对拍**：C 域 **0 条**。

## 二、原版全貌与离线 mod 的边界

### 2.1 原版不是固定五页，而是一个 LiveOps 商店框架

- `ShopWindow : GameWindowWithTabs` 从服务端 `Shops.GetAllStores(Main)` 动态建页签，prefab 只有母版键；每店有 `ShopTab`/主题/prefab/标题/图标/角标/是否启用；报价由远端 `ShopConfig`、`ShopOfferDataV2`、`FixedStoreData`/`DailyStore` 等注入。**本地没有当期 store 快照，也没有真实卡包价格、sku、限时、限购、排序、上下架数据；IAP 区域价更在平台侧。**
- 原版静态确有页族（`storefront audit §1.2`）：`Packs Tab`（`BoosterShopTab`，Flexible 两行横滚）、`Gold Tab`（`GoldShopTab`，同类 Flexible）、`Generic Shop Tab`（`ShopTab`）、`Card Shop Tab`（`CardShopTab`，Catalog Grid）、`Item Shop Tab`（`ItemShopTab`，可自动按稀有度排序）、`Item Shop Tab No Automatic Ordering`（同壳 order=0）、`Card Shop VIP Tab Variant`（`VIPCardShopTab`）、`Daily Shop Tab`（根脚本未识别，不能当原版每日店控制器）、`Shop Tab`（母版）。`CosmeticsShopTab` 类存在但未找到对应页 prefab 实例。
- 官方店名键：`MenuShop/RMGoldStore`→EN Currency/ZH 货币；`DailyCardStore`→Cards/张牌；`DailyCosmeticStore`→Cosmetics/美容品；`BoosterPackStore`→Boosters/增强包；`OffersStore`→Offers/优惠；`VIPCardStore/Title`→VIP store。键与类的配对是强证据，**当期到底上哪几个店、顺序、同时性未知**。

### 2.2 原版组件族不可混为一谈

| 族 | 原版事实 | 复刻接触面 |
| --- | --- | --- |
| `CatalogItemContainer` | 单卡/外观等可拥有目录物；DrawerHolder 运行期画真实 Card/Cosmetic Drawer；`Owned`/`xN`; 传奇 RawCard 且已拥 1 才弹 ExtraLegendaryWarning | `ShopTabPage` 旧 Catalog builder；现在主要给 fixture Items/VIP/旧 Daily |
| `ShopOfferContainer` | 卡包/服务端报价；整卡彩底+前景立绘+名称/类型+独立价钮；已拥有>0 显示可点 `Open(n)`；有限购/徽章/逐卡计时/WebShop | `BoosterOfferCell` 真 Packs；`BoosterInfoPopup` 为其详情 |
| `InAppOfferContainer` | 真钱 SKU 卡；模板示例 2000 Gold/Gold Item/$19.99；名称/副标题/图/价钮来自 IAP；折扣角、On Offer徽、WebShop 方钮由数据开关 | `GoldOfferCell` 假定 Gold 用此族；属高置信推断，非远程快照 |
| `BaseOfferPopup`/`General Basic Offer Popup` | 1 母版+20 变体，弹窗式礼包（卡/包/资源/头像/头衔/卡背等组合）；ProcessPurchase→PurchasesManager | `BaseOfferPopup`/`OfferContainer` 有重建，仅 API/Editor 层 |
| `General Basic Offer Container` | 19 个组合容器变体，用于活动/礼包；不是主商店固定格 | `OfferContainer` 共用骨架，未接主商店或购买 |
| `RewardWindow`、`DailyRewardPopup`、`ForgeTab`、`GachaEventWindow` | 发奖/预览/成长/抽卡等独立经济出口 | 复刻已有旧批次实现，但数据多为离线模拟 |

### 2.3 离线原版运行（`E:/warpforge`）实际被 mod 成什么样

- 依据 `报告/OFF170_商店P0_实现与实机_1111.md`、`OFF177_商店残留项_方案_1111.md`、`OFF190_商店卡包跨阵营与离线可玩_1115.md`、`OFF194_阶段F2_商店下沉Java_1124.md` 与现读 `05_工具/server/server.py`、`data/shop_offers.json`：
  - `shop_offers.json` 自述由 `gen_shop_data.py` 生成；现有 **26 容器（13 普通+13 传奇）、13 offer、88 掉落表**，其中 4 族原版表+9 族自造/扩展；`priceGold` 全 0，`currency=gold`；与复刻真 `booster_tables.json` 的 **11 容器/34 表**不是同一套。
  - `server.py::PurchaseItem` 在 `SHOP_FREE_PURCHASES` 下显示价但**不扣款不拦余额**；非免费分支才扣 `state.currency`；`UnlockCrateContainer` 两段式：先回卡包，再回 5 卡；第二段带 `ephemeralState` 但实机反证客户端恒 new 非空，最终靠 `BoosterNoInventoryProbe` Harmony 跳过入库；离线假服务端有自设计保底 `_roll_with_pity`。
  - `OFF177`：卡包只在服务端原生预置表与离线自造价格上跑；开出的卡不写 `UserInventory`、不计数、不做重复补偿（用户当时口径）；这与原版线上真经济不同。
- **因此原版离线可作**：原版引擎/prefab/动画控件在 mod 注入数据下的运行时表现（L3），尤其 Packs 货架、BoosterInfoPopup、BoosterPackOpenWindow 的时间线/粒子/声音等结构可参考，但必须标 mod，且商品集合/价格/掉落期望不可写入对齐判据。**不可作**：真实原版价格、真实扣款、真实库存增长、真实限购/折扣/VIP/IAP 的 golden。
- Android 离线版 `_tmp_view/wf10/f2shop/shop_*.png` + `wf.log` 也是原版引擎+离线自写商店（Java/JS 下沉），是历史 mod 证据，不是纯 vanilla，也不是复刻。

## 三、C 域部分层级清单（ID / 交互 / 原版出处 / 复刻状态）

> 状态缩写：A=已有代理验收证据；P=部分/仅 Editor；G=已施工待验；M=缺失/仅离线样例/自设计；S=处于施工中的通用工具（非功能状态）。账本仅 3 条：`SHELL-SHOP-001/002/003`（会话 446 账本尚未计入 Gold 施工树）。

| ID | 部分 / 用户交互 | 原版证据出处 | 复刻现状（至 22:58） |
| --- | --- | --- | --- |
| C-SH-01 | 左导航 SHOP 进入，选中态切换 | 审计§1.1；Main Menu Navigation Button - Shop；ShopWindow.Open | A：ShopWindow 可开；s443/s444 Player 真鼠标进入；MainMenu 有导航相关断言 |
| C-SH-02 | 排位选卡组「去获取卡牌」带 army 进店并定位/提示卡包 | 审计§1.1；RankedDeckSelector.cs:526-545；BoosterShopTab.TryOpenContainerArmy | 已实现：ShopWindow.StartVisualIndex 非 Neutral→ShopCrates；ShopTabPage.TryOpenContainerArmy 匹配真实 ContainerArmy 后打开详情并消费 ctx；未见本轮 Player 实测 |
| C-SH-03 | 整窗框架：全屏、Tab 栏/背景、关窗回导航 | 审计§1.1/1.4；Shop Menu Variant；ShopWindow | A：窗壳与左栏多处 Editor 断言；s443/s444 Player 实际开合切页 |
| C-SH-04 | 本期上哪些店、排序、enabled 动态生成 | ShopWindow.SetupTabs/CreateStoreTab；LiveOps TitleData 远端 | M：`ShopStorefrontManifest` 固定 4 生产条目+母版；真实当期 store 表不可得，无动态 oracle |
| C-SH-05 | 页签标题/图标配对、当前高亮、禁用态 | 审计§1.3/1.4；6 个官方店名键；TabButtons | P/G：当前 Player s444 仍四页旧清单；Gold 首键改 `MenuShop/RMGoldStore`+`40k_shop_bt_gold` 已施工待验，其余 fixtures |
| C-SH-06 | 导航/页签红点与数字 | UiBadgeNotification、ShopBadge、InventoryBadge、OfferBadge、BoosterPackBadge；审计§1.4/1.7 | P：复刻有定义/组件/0.33s 淡入；Shop/Inventory/Offer 无真实 provider；`BoosterInventory.Containers` 非旧 `ShopContainerInventory`，红点源未实接 |
| C-SH-07 | 开窗刷新、切页 ToFocus、买后重建、到期刷新、语言切换 | ShopTab.RefreshOffers/CreateOffers/OnOpen/ToFocus；ShopWindow 事件 | P：手工 Setup/OnOpen/RefreshLanguageTexts；本机时钟/未知到期/商品事件无真实数据；仅 Editor/静态 |
| C-PK-01 | Packs 页壳与货架布局（真实卡包） | `Packs Tab`/BoosterShopTab；审计§1.6；menu_dump_Packs_Tab | A：s444 Player `10_packs_real_zh.png`；PHB-04… 几何/软边/两行 |
| C-PK-02 | 两行横滚：拖动/滚轮、惯性、裁切、横滑条/箭头显隐 | Packs Scroll View h=1 v=0 Elastic、Viewport softness(0,0)、Scrollbar Horizontal 出厂隐藏/自动隐藏 | P：Editor PHB-07 滚至最右见第11件；Player 静态首屏截图；没有真实输入惯性/滑条淡出/重绘时序轨迹 |
| C-PK-03 | 11 个真实卡包身份、显示序、名称/立绘/底图来源 | `booster_tables.json` 11 容器/34 表/5槽；各 Booster SO previewSprite/NameKey | A：PHB-01…03/05；11 件全部上架；名称均标 OfflineDerived、部分立绘同族模拟、底图为派生；展示序离线策略 |
| C-PK-04 | Booster Offer Container 逐参：彩底/前景/名称黑底条/白名/灰类型/价钮 | 审计§1.7B；menu_dump_Booster_Offer_Container | A：s444 Player 实显；PHB-06 等；价钮暖色40K_button、字号42/34/40，名称长文本/多语未全实拍 |
| C-PK-05 | 价格文本/数字格式/折扣划线/免费/真钱/不可用/币种小图 | PriceDisplay.Setup；PriceDisplayButton.Setup；GameCurrency；N0；审计§1.7 | P：真实 11 件生产只有 `--`+无图标+灰；数值/Frees/Strike/IAP 串仅 Editor 软币夹具，s444 仅证实 `--` |
| C-PK-06 | Available限购、逐卡 Timer、Badge、New/TimedOffer、原价折扣角、WebShop方钮 | ShopOfferContainer.OnInitialize/Refresh；审计§1.7B | P/M：真实货架无数据一律不建；这些只在 Editor fixture/模拟数据验证过；真实限购/限时/VIP角标未现 |
| C-PK-07 | 整卡 vs 价钮命中分区；硬禁后点击无派发 | ShopOfferContainer 整格 EverguildButton、独立 PriceDisplayButton；Interactable=false | A：s444 Player 整卡弹详情、点灰价钮前后截图 md5 相同 `c20e2354…`；Editor 命中/拒绝计数 |
| C-PK-08 | 已拥有真实容器显示官方 `Open(n)`、点击开包、开后 n−1/售罄 | PriceDisplayButton.Setup 已拥有>0；ShopOfferContainer.OpenContainer | P（A 仅 Editor）：s445 PHB-12 隔离库 2→1→0、真五槽；无 Player 实拍/遥测；未拥有生产不可买 |
| C-GL-01 | Gold Tab 真页：原版 Gold Tab/GoldShopTab，Flexible 两行、无 header/timer/滚动条子树 | Gold Tab prefab/MB；GoldShopTab.cs；审计§1.2/1.3/1.6 | G：`ShopTabPage` 新 Builder 生产页1；`ShopGoldCatalog_Assert` GLD-01/03；无 `.meta`、无运行结果；旧 Player 无此页 |
| C-GL-02 | 金币包五档：400/900/2000/5250/11500；官方标题/类型/描述模板 | 官方 ShopOffers/GoldTier1..5、Descriptions/GoldPackage；审计§1.8 | G：`GoldOfferShelf.Build` 从官方词条派生5项，InAppRM、realMoney、SKU空；仅 typecheck，未实测 |
| C-GL-03 | InApp 格逐参：前景/名称/副标题/价钮/真钱价文字44.9 Center | InApp Shop Container/InAppOfferContainer；s446_shop2/dump_InApp_Shop_Container(_normalized).txt | G：`GoldOfferCell.Build` 逐参重建，GLD-04；当前为静态代码+typecheck；无 Player/Editor 实跑 |
| C-GL-04 | 真钱区域价、原价折扣角/On Offer!/Badge/Timer/WebShop方钮；金包立绘底图 | InAppOfferContainer.Refresh、GetIapData；官方只有档位文案无真实 SKU/价格/艺术 | M：全部真实价 `--` 灰硬禁；SKU/法币价/金包艺术无源，不造折扣/角标/图；仅测试断言待跑 |
| C-GL-05 | Gold 整卡点击→原版 offer Popup | InAppOfferContainer.OnClick→GetComponentReference(Popup) | M/G：`RequestGoldInfo` 只计数+出声，不扣款不开窗；GLD-06 反而是断言「不误开 BoosterInfoPopup」；真实详情逐参未做 |
| C-GL-06 | 金包前景立绘/底图、价格/折扣角等艺术资源槽 | InAppOfferContainer.Initialize/Refresh 运行期 LoadAsset(ForegroundImage/BackgroundImage)；本地无金包艺术名/图 | M/G：`GoldOfferShelf` Art/BackgroundArt=null；`GoldOfferCell` 不建 background/foreground，不拿卡包图/金币图冒充；缺图出声与不建分支仅源码+typecheck待验 |
| C-CAT-01 | 每日单卡店 Cards：Card Shop Tab/CardShopTab/Catalog Card Drawer | 审计§1.2/1.3/1.7A；DailyStoreData/CardShopTab | M：生产 Cards/旧四假包已下线；无真实每日选卡/卡面抽屉；卡店计时逻辑仅静态/夹具 |
| C-CAT-02 | Item Shop Tab（固定/自动排序）与 No Automatic Ordering 变体 | ItemShopTab.DoOfferReordering itemOrder 10/0；审计§1.2 | M/P：生产 `fixture.items` 沿用 Item Shop Tab 壳+3个 OfflineFixture 样例；仅旧 Catalog，非真实 Item 商品；No Ordering 未接 |
| C-CAT-03 | Cosmetics 外观店/CosmeticsShopTab/Cosmetic Item Shop Container | CosmeticsShopTab.cs；Cosmetic/误拼 Comsetic container；审计§1.2/1.7C | M：`fixture.items` 只是离线样例；真实 Cosmetic 上架/美术框未接；原版对应 prefab 实例查不到 |
| C-CAT-04 | 「Daily」页/旧 Daily Shop Tab | 审计§1.2：根脚本未识别；无 DailyShopTab 类；Gold 才是原版明确店 | M：`fixture.daily` 已退出生产，只 Editor 批处理旧夹具保留；s443/s444 的 Daily 截图均旧/离线样例，不算原版恢复 |
| C-CAT-05 | Generic Shop/Offers 综合优惠页 | Generic Shop Tab/ShopTab；OffersStore 官方键；审计§1.2/1.3 | M：未接；实际是否/何时上架无远程 store 数据 |
| C-CAT-06 | Catalog 目录格几何/背景/价格底/计数条/整格按钮 | 审计§1.7A；menu_dump_Catalog_Item_Shop_Container | A（仅通用机制/夹具）：Editor 多处几何命中；Player fixture Items/VIP 截图可见；真货架无人 |
| C-CAT-07 | Catalog 运行期画真实 Card/Cosmetic Drawer，不另叠假名 | CatalogItemContainer.OnInitialize→ItemDrawer.Draw；审计§1.7A | M：真实每日选品无源；生产 fixture 仍旧 Catalog builder 的派生/占位图，真实卡面抽屉 B6 未完成 |
| C-CAT-08 | Catalog 价格钮/各币种小图/可购禁态；价签图标不被底图遮 | PriceDisplayButton/CatalogItemContainer；审计§1.7A；SHELL-SHOP-002 | P：s443 Player 曾拍到被遮；s445 修队列/HLG后仅 Editor PHB-14，无复拍；Catalog 图标33.06² vs 原版装饰1.2倍39.68²记录偏离 |
| C-CAT-09 | VIP 页壳：Yes VIP/倒计时/非VIP遮罩/说明 tooltip/9点规则 | Card Shop VIP Tab Variant/VIPCardShopTab.CheckVIPState/VipTimer；审计§1.2 §二#12 | P：旧已验收壳+Editor 两态；s444 Player `22_vip_fixture_zh.png` 仅样例；新生产仍 fixture.vip，Gold 后页序待验 |
| C-CAT-10 | VIP 真资格 requiredItem/持有或到期/真实 VIP 货架 | DailyStoreData.requiredItem、InventoryManager.GetExpirationDate；审计§二#35 | M：RequiredItemId="" 按条件①默认视为可进；VipExpiresAt 恒 null→计时 `--`；唯一挂载 VIP Wildcard Bundle 仍自编；真实资格/到期未做 |
| C-CAT-11 | 其他静态已确认容器/页：Daily Bonus、旧 Offer Container、大号 Offer、InApp Disabled、Webshop Offer 等 | 审计§1.7C、§1.8；prefab 清单 | M：不应当凑主商店固定页；复刻没有按服务端引用动态选容器；仅 ItemDrawer 若干表现骨架 |
| C-BI-01 | Booster Info Popup 壳：全屏压暗、关闭、左图右文、HLG/字体/层级 | Booster Info Popup prefab/BoosterInfoPopup；审计§五·二；复刻文件头 | P/A旧：s444 Player 真点真实整卡打开截图；旧 Editor PHB/布局断言；真实条逐参 22:44 又改，待验 |
| C-BI-02 | 真实容器详情：派生名/官方类型/官方说明/编辑族底图挂 Blink/立绘前景 | BoosterInfoPopup.ToFocus/Open；GET 词条 Item_Description/BoosterPackExplanation* | G/P：真实条改映射已写；Title/Desc仍离线派生而非远程标签；foreground/Highlight辉光动画未做；无新断言/实跑 |
| C-BI-03 | 保底条：CratesSinceLastLegendary/30、填充、Tooltip | BoosterInfoPopup.ToFocus；CrateInfo.CratesSinceLastLegendary；OFF177§二 | G/P：真实条改显 `0/30`、比列0/填充0、说明 tooltip；旧 fixture 仍100/200仅夹具；新改动未跑；动态计数见 C-BO-10 缺失 |
| C-BI-04 | 弹窗价签/买、WebShop只出声、Tooltip、加载期防重入、成功不关窗仅Refresh | BoosterInfoPopup.ProcessPurchase；复刻 Buy/_loading | P：旧结构/点击测试；真报价分支不走软禁用仅硬禁；成功走 Host→phase C；有真价 UI 成功及不关窗无独立运行时断言；WebShop无外跳 |
| C-BO-01 | Booster Pack Open Window 全屏 Canvas 模态进入/关闭，左导航阻断 | BoosterPackOpenWindow prefab/MB；复刻 QBase/BlocksLeftNav | P：旧 Editor 断言；PHB-12/PHC-04 经 API 开窗；无 Player 真鼠标开包点击/关闭录像 |
| C-BO-02 | 原版 BoosterPackVisualItem 独立3D包体：17种 prefab、爆炸/膨胀/粒子/阵营字/拆包声/震屏，2.0s AnimationEvent | bundle_boosterpacks；BoosterPackVisualItem.Initialize；复刻 B98_A5 | P：Source 称已接入17 prefab与事件转调；旧 Editor 检查；世界z=-0.25为自选量值；未确认当前Player新跑 |
| C-BO-03 | 开包入场：0.6167s、五卡 x=−730/−360/0/360/730、scale 157.5815→151 | Booster Window Open clip；复刻文件头/BoosterPackAnim | P：纯函数/Editor 直接 Tick/StartOpenAnimations 验证；无逐帧原版-oracle或replica Player watch trace |
| C-BO-04 | 翻牌三档：Normal 0.6667s(R0/1/2)、Rare 1.1667s(R3/5)、Legendary 1.5s(R4)，镜像/压扁/旋转/8s Idle | 7条 AnimationClip；CardInBoosterPack.ChangeState | P：采样表30Hz+线性插值（原60Hz Hermite，自述近似）；Editor直调；无动态遥测 |
| C-BO-05 | 悬停卡背放大1.1/0.3s、SDF _Outline.a0→1/0.2s；Tap discover停10s淡入、Tap close五张全开出现+Blink、全屏Collider关闭 | CardInBoosterPack.TryHighlightCardback/UiCollider；BoosterPackOpenWindow.Update/CardOpened；复刻 BoosterInfo | P：旧 Editor 有阈值/blink/几何断言；无真实鼠标悬停/等待/淡入时序新数据 |
| C-BO-06 | 卡面角落：NEW首张徽、可升级箭头、Ban Icon | BasicCardUI.SetRawCardData/ToggleNewCardBadge/ToggleCarCardUpgrade；CardInBoosterPack | P/M：层建好；全解锁 Owned给足→NEW恒假；Level默认Max→升级箭头恒假；Ban恒隐藏；文案仍英文自定非远程俄语占位；Editor静态 |
| C-BO-07 | 稀有度粒子、四档音效、点击声、NEW声、震动/相机抖动 | CardInBoosterPack contentByRarities shakes/particles/audio；复刻 BoosterPackAnim/WindowSounds | P：旧 Editor 见 PlayedFx≥1/常量；粒子挂点缩放推导，抖容器代相机，0.5s/8Hz/包络自选，preset缺省未知第一条不抖，防连开抖动1~5px为自选量纲；非参数级动态实测 |
| C-BO-08 | 快速连开保护（60s内>4次每次+0.15s上限2s）；QuickOpenAll内部API；翻开点卡看大图 | BoosterPackOpenWindow.CalculateCalcReOpenProtectionDelay/CardClicked；复刻 | P：旧 Editor 步进保护/QuickOpenAll/详情点击；原版无 skip/open-all UI；无 Player 动态 |
| C-BO-09 | 真容器按 SO 五槽权重掷5张、结果可复现；空/坏库存不出假卡 | BoosterTables 11容器34表；ShopContainer/ContainerService；复刻 RollPackIds/ShowOwnedContainer | P（A仅Editor）：PHB-12 UM基础 seed0 → UM112/94/94/92/24；PHC-04 真购买后Open走同；无 Player；随机数序列自定，无原版在线掉落日志 |
| C-BO-10 | 30抽保底计数跨开包增长、到阈值强制传奇/替换容器、跨重载持久 | UnlockContainerResult.crateCounters；CrateInfo；ShopOfferEventV2/PlayfabWrapper；OFF177§二 | M：仅 BoosterInfoPopup 文本 `n/30` 与阈值常量；没有 CrateCounters 写入/加一/强制传奇逻辑，BoosterTables.RollPackIds 纯按槽；真实开包不入库不更新计数的代码链仍缺 |
| C-BO-11 | 扣包→发卡/重复转 spares→库存/钱包持久化；幂等、失败回滚；购买后是否即开 | RewardService.Collect/CollectSingleReward；ShopContainer.OnAfterPurchase；BoosterOpenOwned；OfflineShopLedger | P/M：owned open 只 `Inventories.Containers.Add(-1)+Save` 后展示卡，未见给 Cards/spares/保底；PHC购买只入 Containers+1 并刷新 Open(n)，不自动开，与原版购买回调直接 OpenContainer 存在路径差；仅Editor |
| C-W-01 | GameCurrency 十值、CurrencyValue.ToString N0/真钱金额分、PriceDisplay Free/--/strike/不闭合 | CurrencyValue.cs、GameCurrency.cs、PriceDisplay*.cs；SHELL-SHOP-001/442/443 | P/A规则：ShopPrice数值模型+ShopPriceRules；Editor B2P 覆盖 en-US/de-DE/N0/Free/真钱；Player s443/s444 仅普通软币旧样例及`--`真实条；缺动态跨文化实跑 |
| C-W-02 | 顶栏资源条：campaignPoints/票据/raidMedals/水晶/黑石/金，条件 energy，数字/上限 | ResourcesBarController.GeneralMenuController；MainMenuRuntime.CounterSpecs/TopBar | P/A旧：Editor主界面布局多轮；Player s443/s444截图有顶栏；真实余额变动对 UI 的刷新未用动态探针测 |
| C-W-03 | Currency SO 名册、名称、大小图标、CurrencyDrawer、各币种显示 | Crystals(C2)/Blackstone(C3)/Gacha tickets(C5) SO；Currency.GetIcon；CurrencyNames；ItemDrawer | P：名册仅三份本地SO；金/energy/campaign按旁证图，raidMedals无图；价签用 icon 名与顶栏部分不同 key；旧 Editor 抽屉/Fix 回归，无动态 |
| C-W-04 | 持久钱包 `_ours_Wallet`：未记键默认2000、按图名键记账、SaveCenter落盘 | 原版 InventoryManager虚拟币由服务端灌；复刻 Wallet(DailyData.cs) 明确🔶自设计 | P：代码+Editor多套件；s446 PHC临时档可真写读；无 Player 真档证据；语义不是原版固定资源规则 |
| C-W-05 | 加币来源：奖励领取、战役/每日/连胜/锻造/邮件/重复卖卡、发奖动画 | CurrencyExtensions.AddCurrency；RewardService.CollectCurrencyReward；各活动 | P/M：多条 Wallet.Grant/AddCurrency；部分走旧 mock、键名不统一（如 CardSell 用 `gold`）；仅Editor/静态 |
| C-W-06 | 普通扣币：Catalog/Offer/卡包购买、买不起禁、限购扣款 | CurrencyValue.HasEnoughCurrency；InventoryManager.Add(currency,-amount)；PurchasesManager.BuyWithGameCurrency | P：旧fixture Buy不扣；真实容器只 OfflineShopLedger.TryBuyBooster 对带Evidence软币报价走 Wallet.Grant(-Amount)；生产价空；仅Editor合成 |
| C-W-07 | 余额不足/售罄/已拥有/不可付的按钮灰化、提示、拒绝直调；等待窗 | PriceDisplayButton.Setup；PurchasesManager错误回调；MenuShop/WaitingPopup | P：PHC-05 Editor 999,999金灰硬禁不扣不入；旧Editor soldout/insufficient多套件；Player s444仅不可用`--`；无真 Player 余额不足画面/等待可视时长 |
| C-W-08 | 扣款/入库失败回滚、Incomplete暴露、重载回读 | 原版远端事务；复刻 OfflineShopLedger🔶先扣后入+补偿 | P：PHC-07扣款写失败退币；PHC-08入库写失败撤库退币；极端退款也失败 RollbackIncomplete=true 未注入；无断电/WAL；全Editor隔离 |
| C-W-09 | 顶栏/商店/奖励/卖卡读同一余额、扣款可见、符号颜色正确 | 原版货币读口统一 InventoryManager；复刻 CounterSpecs/ShopPriceRules/CardSell | ❌疑点：TopBar黑石/票券 WalletKey=null→0，而ShopPriceRules用 big-icon keys 默认2000，可购买/扣账落在顶栏不读的账户；crystals/gold键一致，campaignPoints一致；CardSell用`gold`而顶栏用`40k_topmarquee_currency_gold`；无跨面探针 |
| C-I-01 | InventoryManager 多类库存注册、Deserialize/EphExpiration/通知 | InventoryManager.cs 构造/反序列化；原版运行 InventoryProbe 21:xx–22:38 `inventory.tsv` | P原版/无复刻探针：最新`DESC-IN items=-2 currencies=6`、`DESC-OUT inventories=count=61`、切场景后 Manager 重建为 no-InventoryManager 等；只数量/类型列表，不含各库存数量/物品；复刻仅子集静态注册 |
| C-I-02 | RawCardScript 卡牌库存、数量、重复副本、Tier/Upgrade | CardInventory/UpdateItemCollection/CardTier；原版InventoryManager | M/P：复刻 `Inventories.Cards` 播种全解锁按CardProgress给足，D2收藏入口另测；经济口径不还原原版真实库存，无专用动态探针 |
| C-I-03 | AlternateArtCard 异画拥有/合成 | AlternateArtInventory/AlternateArtCard；复刻 AltArtUnlock | M/P：复刻按全解锁播7条；消费仍多走CollectionWindow静态表；Editor旧断言，无运行trace |
| C-I-04 | Wildcard 四档×阵营库存、发放/消耗 | Wildcard/WildcardInventory；Currency?；CardProgressPartial_B142E54/GrantWildcards | P/M：正本在CardProgress，默认可给99/档全解锁；Inventories.Wildcards只条目+信号；发/扣并落盘有旧Editor测试；非原版真实余额 |
| C-I-05 | ShopContainerBase/已购卡包容器与DropTableItem未展开库存 | ShopContainerInventory/DropTable InventoryManager映射；复刻BoosterInventory | P：Containers 11、DropTables34键，Profile JSON `containers.json/droptables.json`；PHC-03/04/07/08 Editor 真写读；无 Player trace |
| C-I-06 | ShopOfferData 已购/拥有计数与旧 ShopItem限购 | Shop OfferInventory/ShopItemPersistence/DailyStoreState；复刻 Inventories.Shop/ShopData | P/M：旧 `_ours`/Shop计数器只fixture有效，真实Packs改读Containers，Gold恒0；不应当作原版购买历史记账 |
| C-I-07 | 头像/头衔/边框等 PlayerCosmetic 拥有与装备 | PlayerItem.IsUnlocked/HasItem；ProfileData；审计D4-004/005/007 | P/M：ProfileData正常全解锁兜底，测试支持锁定夹具；装备下标/边框保存有旧Editor测试；不等于原版 PlayerInventory 经济账 |
| C-I-08 | 存档原子写、版本迁移、跨进程重载、损坏回滚 | PlayFab UserInventory 远端；复刻 InventoryStore/SaveCenter/OfflineShopLedger | P：Editor使用OverrideDir/OverrideRoot隔离真写读，PHC-03重载仍1750/1；无Player新进程采集；各库存文件分账 |
| C-I-09 | ItemDrawer/ItemDisplayWindow：卡/货币/卡包/野牌/头像/头衔/折扣/宝箱/稀有度奖励展示 | ItemDrawerConfig/Drawer族；复刻 ItemDrawer*.cs/ItemDisplayWindow，RewardWindow/Forge/Offer共用 | P：大量旧Editor规格/布局自检；Player C域暂只见商店/旧s443商品图标；新金币包无图；通用探针可读最终纹理但无C场景 |
| C-I-10 | RewardService 按RewardInfo类型派发到卡/币/容器/野牌/预组并通知徽章 | RewardService.Collect/CollectSingleReward/InventoryManager.Add；复刻Inventory.cs/BoosterRewards/RewardServicePartial | P：多旧Editor自检；bundle货币/野牌/容器/预组均有本地分支；同样本完整动态发奖前后库存未采 |
| C-P-01 | 虚拟币购买：PlayFab PurchaseItem/商店事务扣发 | PurchasesManager.PurchaseItem/Purchase/BuyWithGameCurrency；PlayFab Store | M差异：离线无PlayFab经济；原版mod免费/自造；复刻只本地OfflineShopLedger Editor合成价，不是原版购买，真实生产不可购 |
| C-P-02 | 真钱 IAP：Steam/平台商品表、sku、区域价、收据验证、到账 | PurchasesManager.SetupProducts/GetIapProductData/BuyWithRealMoney/ValidatePurchase；InAppPurchaseProxy/Steam/Fake | M：无商品表；Gold/真钱全 `--`；无真实 SDK 调用；已知价串只显示仍硬禁；Editor合成夹具仅覆盖证明 |
| C-P-03 | 购买状态机：loading防重入、成功/失败回调、等待窗可见、按钮恢复 | PurchasesManager 回调；MenuShop/WaitingPopup；复刻 ShopTabPage.Buy/DoRealBuy/SettleFailure | P：旧 wait窗Editor；PHC-04 Editor同步购买成功刷Open(n)，PHC-05失败；真实异步/延迟自设计未做，无Player计时 |
| C-P-04 | 未完成IAP恢复/去重/本地pending/Validate/ExchangeSku | IapPurchase/PurchasesManager.RecoverPendingPurchases/TryRecover…/SaveIapLocalPurchase | M：复刻无真实IAP恢复链；仅离线账本普通写失败回滚，不覆盖重启中事务/WAL |
| C-P-05 | WebShop 外链/按钮（Booster/InApp/BaseOffer/OfferContainer等） | WebShopOpenButton.ShouldEnable/OfferAllowsShow；外部真钱页 | M：复刻按钮外观保留但只Debug.Log；不跳转不开支付；UI可通用截图，动作无经济验证 |
| C-P-06 | Featured/礼包：19 General Basic Offer Container×21 Popup变体，组合卡/包/资源；优惠WebShop/购买 | 审计§1.7C/§1.8；原版 prefab清单、BaseOfferPopup/OfferContainer | P/M：复刻BaseOfferPopup/OfferContainer旧批骨架+Editor；WindowsManager说明无生产入口；ProcessPurchase/WebShop只出声；出厂占位 `300,00`/`$19.99` 非有效报价 |
| C-P-07 | 主菜单/活动里报价格容器与 Featured 卡（MainMenuOfferContainer） | MainMenuOfferContainer/LiveopMenuContainer；offer容器族；复刻MainMenuOfferContainer/OfferArt | P/M：旧批实现/Editor；真实Offer实例无源，未挂真实主菜单报价格；不冒充当前已运营 |
| C-P-08 | 高级轨购买窗 Purchase Premium Window / PremiumOfferData / 通关奖励 | PurchasePremiumWindow/PurchasePremiumClick；审计§1.8；原始Premium Campaign Store | P/M：复刻窗/弹窗有旧Editor；ExpansionPassPremiumOffers为🔶本地模拟报价表非原版价；购买只出声不改状态；真实入口依赖活动数据 |
| C-P-09 | Premium Campaign Store / Premium礼包套：真实钱、sku、内容、资格 | 原版唯一非过期主界面 store：Premium Campaign Store，items13、realMoney1999、sku premium_campaign、showInMainMenu0；ShopOfferDataV2 4模板 | M：该真实 store 的13项/1999/premium_campaign 未接复刻商店；不可拿其1999当金币包价 |
| C-P-10 | 设置→通用→Redeem Code 输入与提交、错误/奖励 | GeneralTab.RedeemCode/TryRedeemCode→PromptPopup→PlayfabWrapper.RedeemCode；Redeem Code prefab | P/M：SettingsWindow已有原版提示窗/字段/失败提示；提交只报服务器不可用，不发奖；属D3交叉入口，旧自检，无动态 |
| C-P-11 | 购买后奖励领取/预览 Reward Window（非卡包，发图标/资源） | RewardWindow.Open/ConfigureIsPreviewState/OnCollect；ContainerService/RewardService | P/A旧Editor：复刻RewardWindow齐全且被多活动/旧fixture购买调用；真实交易不产生购买奖励（生产无价、合成价只卡包→Open）；无Player新实拍 |
| C-ADJ-01 | 奖励窗已领取/预览态、逐个奖励揭示/音效/粒子/领取回调 | RewardWindow/RewardWindowContext；复刻RewardWindow 1590+行 | P：旧Editor丰富断言并在活动/邮件/旧商店fixture实际接线；无本轮新运行trace；像素/动画未对拍 |
| C-ADJ-02 | 每日奖励窗：天数轨道、普通/高级奖、领取入钱包、自动弹窗 | DailyRewardPopup/DailyRewardTrack；复刻DailyRewardPopup/DailyData | P/M：旧Editor；AutoPopupEnabled=false（用户不要自动弹，入口保留）；进度/奖励多mock且部分不落盘；不是原版线上每日数据 |
| C-ADJ-03 | 每日连胜/断签/累计登录/免费与高级奖励弹出 | DailyStreakWindow/Streak；复刻DailyStreakPopup/DailyData | P/M：有持久化部分与旧Editor；奖励多为mock/部分钱包发放入账键不统一；未动态验证 |
| C-ADJ-04 | 锻造厂：13阵营50级轨道、锻造点/等级/可领格/ClaimAll/红点/野牌奖励 | ForgeWindowTab/ForgeHandler/Forge.cs/UpgradeForgeLevel；复刻ForgeTab/ForgeData | P/M：UI旧Editor丰富；ForgeData声明纯内存+固定初值+自选奖励轮换，不落盘，非原版服务端进度；AddPoints为测试/局部路线；无动态 |
| C-ADJ-05 | 野牌消耗：创建卡牌副本/CraftingPanel、合成异画 | CraftingPanel.TryCraftingInternal/DoVFX；CardServices.CheckForCardCrafting/CraftAlternateArt；复刻CardDetailPopup | P：复刻在卡牌详情实现CraftHit/确认/扣野牌/加拥有/异画；旧Editor；全解锁默认野牌99使经济压力不代表真实；无运行trace |
| C-ADJ-06 | 卡牌升级：金币/副本消耗、普通与异画、层级帧 | UpgradePanel/UpgradeCard/UpgradeForgeLevel；复刻CardDetailPopup/UpgradeFix旧套件 | P/M：旧Editor修复与断言；用户默认全卡最高级/给足使真实升级经济不运行；非C主购买链；无动态 |
| C-ADJ-07 | 多余副本自动卖/批量卖换金币，水晶<1601触发 | PlayerDataManager.SellSpareCards/SellSpareCardsRecursive/GetFilteredSpareCardsToSell；复刻CardSell/GoldFor | P/M：CardSell数据层+旧Editor；单价5/10/25/50为🔶自定；只卖调用方指定表；Wallet键用`gold`与顶栏不同；仅定义/测试，未见生产UI调用接线 |
| C-ADJ-08 | Gacha 活动：票券开箱/保底计数进度/全收集状态/奖励与购买票券 | GachaEventTab/CratePanel/RewardsPanel/CrateInfo/CratesSinceLastLegendary；复刻GachaEventWindow | P/M：旧Editor/结构重建；开箱奖励取LocalCrateRewards🔶本地模拟；无真实票券扣费/保底动态；通用C红点/购买未接 |

## 四、探针 / 工具覆盖矩阵与缺口

### 4.1 判定规则

- **✅专用完整**：已有只读专用探针/工具在两端或单端采到该经济路径的充分运行数据。C 域 0 条。
- **🟡仅有局部证据**：旧 Editor 自检、旧 Player 截图/日志、或原版历史专用探针只读到了部分。不能称动态验收，更不是 L4。
- **🚧通用底座潜在可采、尚无 C 实据**：只对稳定可见的文本/图/矩形/材质可能由新通用 snapshot/watch 覆盖；场景/适配器未写、探针未在 C 实跑，纯逻辑不可由它证明。
- **❌无（需专用或暂时不可得）**：逻辑状态、事务、逐帧时序、不可达原版服务/真实支付/缺失页；通用稳定截图不够。

> 新底座现状补记：`wf_runtime_run.py` 头部及 `wf_runtime_diff.py` 只列 snapshot/watch 节点字段与节点时序；未见 `state` 命令或 shop/wallet/inventory 适配器。原版 oracle 支持 uGUI/TMP/Image/Button/Toggle/Selectable/Renderer 属性；复刻读自有 Label/ImageQuad/Image/RawImage/CanvasGroup/UGUI Selectable，**没看到读取自定义 `WindowButton.Interactable/GrayedForTest` 的代码**。因此「价钮是否真硬禁」「自绘灰度是否到位」需要 C 专用适配器，不能假定通用字段自动等价。

| ID | 原版侧已有探针/工具读到什么 | 复刻侧已有探针/工具/证据 | 现有动态证据路径（端/性质） | 判定 | 主要缺口 |
| --- | --- | --- | --- | --- | --- |
| C-SH-01 | wf_agent树/点击可驱；s446原版新run未点商店；旧OFF报告mod截图 | Player真鼠标截图/player.log；Editor | `s443_accept/shots/{00,01…}`、`s444_accept/shots/00,10` 复刻Player L2截图 | 🟡 | 无两端同场景点击→选中态/内容切换watch trace；原版旧截图非当前新raw |
| C-SH-02 | 静态 RankedDeckSelector；mod可点但无专项探针 | Editor/代码；无本轮实跑 | 无 | 🚧 | 通用runner需坐标或入口；要验证带army自动开详情与ctx清0，无trace |
| C-SH-03 | 原版窗可由wf_agent/截图看，仅mod L3能力 | Editor几何大量+Player截图 | 复刻 s443 `00_home/01_shop_p0`、s444 `10_packs_real_zh` 等 | 🟡 | 无窗栈/renderQueue/alpha逐帧与双端对拍 |
| C-SH-04 | 离线假服务端 `shop_offers.json`/InitializeLiveOps改写；无真实原版store列表 | Editor manifest断言；无state探针 | 无（原版输出仅mod合成，不能作golden） | ❌ | 真原版远程TitleData永久缺失；只能复刻L2静态规范验证，不能L4 |
| C-SH-05 | 原版mod页可树读标签；新候选店名静态 | Editor GLD-01未跑；旧Player s444旧标题 | 无新Gold图 | 🚧 | 待Gold验证/重打包后snapshot tabs文字/icon/选中sprite；旧Player截图不作当前 |
| C-SH-06 | 原版UiBadgeNotification可截图/树，事件驱动需等可领状态 | Editor Badge组件旧测；无动态provider读数 | 无C红点运行证据 | ❌ | 需代码接线后专用badge计数/alpha/位置/显示时序探针；当前复刻源缺 |
| C-SH-07 | ShopDiag F10可看旧Tab/FGrid参数；无事件/计时探针 | Editor各套；无Player | 无 | ❌ | 需事件/刷新/到期语义trace；真实数据缺 |
| C-PK-01 | ShopDiag F10 `GRID/SCROLL/FGRID/TAB`只读布局；旧离线截图报告记录（PC raw图目前不在原路径） | Editor PHB全量几何；Player截图 | 复刻 `s444_accept/shots/10_packs_real_zh.png`+`player.log`；原版无本轮截图 | 🟡 | 缺同分辨率双端稳定帧/节点trace对拍；原版mod数据不可比名称价格 |
| C-PK-02 | ShopDiag hNormalized/m_ContentBounds可F10读；未在本轮开 | Editor PHB-07；Player仅初始截图 | `s444_accept/ShopScene.log`等Editor；无实际滚动录像/采样 | 🟡 | 专用动态场景：真拖拽/滚轮/惯性曲线、viewport裁剪、尾部11件、箭头淡隐时间；不以Editor调用充数 |
| C-PK-03 | ShopDiag TAB/mountKids仅结构；无物品身份价格探针 | Editor PHB-01…03/05；静态数据 | Editor日志；真Packs截图可见8件 | 🟡 | 需读动态ShopOffer字段（ContainerId/源/序）适配器；原版真实上架/顺序不可得 |
| C-PK-04 | ShopDiag树仅前缀；无材质/TMP逐值 | Editor PHB-06/14；Player截图 | 复刻 s444 `10_packs_real_zh.png`、旧`ShopScene.log` | 🟡 | 需C适配器采样text/font/tint/rect/material/grey/renderQueue；原版mod结构L3可参 |
| C-PK-05 | 原版离线mod PriceDisplay运行，但价/币自造；无只读数值日志 | Editor B2P-01…10/UI；截图 | Editor `s443_accept/ShopScene.log`等；s444仅`--`截图 | 🟡 | 真价/真钱缺oracle；需可见文本/图标/tint动态采样；数字文化/币种切换只Editor |
| C-PK-06 | 原版模板可mod实显部分计时/折扣，非当前真数据 | Editor PHB夹具；生产不建 | Editor only | 🟡 | 未来有数据须专用visible/selector/到期倒计时watch；当前仅能用Editor夹具证明分支 |
| C-PK-07 | 通用wf_agent可点，离线mod不等价；无只读click结果trace | Editor PHB命中/refusal；Player截图 | 复刻 s444 `11…popup`、`12/13`同md5；player.log | 🟡 | 需补自定义WindowButton Interactable/grey采样与键鼠事件时间；不能只靠截图md5 |
| C-PK-08 | mod可开包；真实已拥有Open动效未采 | Editor PHB-12；Player无真实库存 | `s445_accept/ShopScene.log`（21:03之前同型）；无截图 | 🟡 | 与C-BO联合：隔离档备1~2真容器，Player点Open看n递减/售罄/五槽；顶栏/背包同步 |
| C-GL-01 | 静态Gold Tab dump；原版离线mod当期页未验证有Gold | 仅新代码+typecheck；旧Player无Gold | `s446_shop2/typecheck_final.log` 非运行 | 🚧 | 重新编译/Editor跑GLD-03后重打包，snapshot页根/Flexible/格数；原版若可进只能L3 |
| C-GL-02 | 官方词条静态；真实SKU/价无 | GLD-02未跑 | 无 | 🚧 | 可见5行Label可通用采；来源/真钱Status需Editor或C状态适配器 |
| C-GL-03 | InApp prefab静态dump | GLD-04未跑 | 无 | 🚧 | 需逐格name/subtitle/价钮/文字几何颜色/队列；缺meta意味全新未载入过 |
| C-GL-04 | 原版IAP链静态，离线无真实商品/支付 | GLD-05未跑；代码强制硬禁 | 无 | ❌ | 真实法币价/艺术无源；需动态证明不调用支付且不扣钱包/库存；通用文本只能看`--` |
| C-GL-05 | InApp OnClick原版开Popup；原版离线未采 | GLD-06只计请求，无窗 | 无 | ❌ | 实际详情窗未实现；需实现后再做专用弹窗trace，不能把计数冒充UI |
| C-GL-06 | 原版InApp运行期LoadAsset；金包艺术资源名/图本地未知，无离现金包真图 | GLD-02/04仅源码+typecheck；缺图出声/节点不建未跑 | 无 | ❌ | 原版资源不可得，不能L4像素；运行时只能确认「有声地缺资源且未画替代图」，不能当金包美术还原 |
| C-CAT-01 | DailyStore静态；原版离线mod清空无此真货 | 无真实实现，仅旧分支/测试 | 无 | ❌ | 无目标可采；等数据模型/真drawer实现 |
| C-CAT-02 | Item Shop原版可截图能力/mod树；生产fixture非原版 | Editor旧断言；Player扫描 | s444 `21_items_fixture_zh.png`复刻Player，明确fixture | 🟡 | 仅证旧Catalog渲染；真实商品未恢复，不能当原版Items |
| C-CAT-03 | Cosmetics类/prefab静态 | 无真实货架 | 无 | ❌ | 未实现真实外观看板/抽屉 |
| C-CAT-04 | Daily prefab根脚本未识别 | Editor夹具旧逻辑；Player旧截图 | s443 `03_shop_daily_zh.png` 旧P0、s444 `20_daily_fixture_zh.png`；均复刻旧样例 | 🟡 | 不是可恢复原版页；保留仅作通用Catalog测试，不算C域对齐 |
| C-CAT-05 | Generic/Offers静态 | 未接 | 无 | ❌ | 无远程实例/复刻页面 |
| C-CAT-06 | Catalog prefab dump/ShopDiag可静态量 | Editor旧断言多；Player截图 | s443/s444 Items/VIP截图；Editor日志 | 🟡 | 仅fixture几何/可见；无动态逐格trace；不能证明真实目录 |
| C-CAT-07 | 原版Catalog真实Drawer静态 | 无真实实现 | 无 | ❌ | B6未做，无真正卡面可选 |
| C-CAT-08 | Catalog PriceDisplay可mod看，但非真价；无遮挡检测工具 | Editor PHB-14几何/队列；旧Player bug图 | `s443_accept/shots/02_shop_items_zh.png`及crop显示修前残片；`s445_accept`无shots | 🟡 | 修后无Player复拍；需wf_pixdiff同场景裁图或C适配器读最终quad/gray/order；原版HLG精确视觉未量完 |
| C-CAT-09 | VIP prefab/树可mod；真资格无 | Editor两态；s444 Player旧fixture | `s444_accept/shots/22_vip_fixture_zh.png`复刻，仅旧壳样例 | 🟡 | 无真实VIP态动态；Gold换页后需重解旧图是否仍对应 |
| C-CAT-10 | requiredItem输入远端缺；静态CanPurchase | 代码未实接；仅Editor强制拨盘 | 无 | ❌ | 不能从本机造真原版VIP态；复刻需显式已知/未知模型与隔离到期夹具动态 |
| C-CAT-11 | prefab列举静态 | 仅ItemDrawer部分 | 无 | ❌ | 未按远端offer选择容器；无动态 |
| C-BI-01 | 原版mod可点整卡但无只读窗口dump；静态dump | Editor旧；Player截图旧真实条 | 复刻 s444 `11_packs_first_card_click_popup.png`；改动后G | 🟡 | 需真实条新快照逐节点/材质，与旧fixture值区分 |
| C-BI-02 | 静态ToFocus；离线mod标题描述可能自造 | 仅源码+typecheck | 无新trace/断言 | 🚧 | 可见Title/Category/Description/图通用可采；动态Blink需watch tint/alpha；远程标签不可得 |
| C-BI-03 | 静态字段；原版离线mod可能0/30或自造 | 仅源码；旧Editor断言的是旧值 | 无新 | 🚧 | 可见`0/30`可通用；真实n变化、Slider.fillAmount、toggle阈值需专用语义/时序；见C-BO-10 |
| C-BI-04 | ProcessPurchase静态；WebShop外链不可离线验 | Editor旧点击/geiger；新真实分支无独立断言 | Editor旧；PHC没单独验此成功分支 | ❌ | 需拦截/计数确认无支付外链、loading回调、硬禁与真报价差异；仅通用快照不足 |
| C-BO-01 | 通用wf_agent能点卡；无开包逐帧；离线mod可进 | Editor旧；无本轮Player开包证据 | Editor `ShopScene.log`含旧A7/PHB-12/PHC-04；非Player | 🟡 | 需真鼠标从Open(n)进窗并采样open/close/alpha/BG/模态阻断；不能仅Editor API |
| C-BO-02 | 原版mod开包时真实3D包体播放；无专用数据 | Editor旧结构；无动态 | Editor only（本调查未找到独立旧截图当前可复查） | 🟡 | 专用：Animation状态/归一化时间、材质_ExplodeRange/_InflateDistance、Renderer/粒子、音频cue；原版离线可L3但mod数据 |
| C-BO-03 | 同上，wf_record可录屏但非参数遥测 | Editor直接Tick；纯函数采样 | Editor only | 🟡 | 高优先：watch五槽localScale/rotation/pos/alpha与事件时刻；原版端需只读hook AnimationEvent/StartOpenAnimations |
| C-BO-04 | 原版三档真实clip；离线mod可采 | Editor直接Tick Reveal/Advance；测试近似采样 | Editor only | 🟡 | 高优先：逐档稀有度独立样本、翻转镜像时刻、时长、曲线/残差；现无原版vs复刻新trace |
| C-BO-05 | 原版真实悬停/等待10s可录制，无探针 | Editor旧断言推进时钟 | Editor only | 🟡 | 真鼠标hover进入退出、_Outline.a、缩放、Blink颜色、提示首帧/淡入时长；截图会扰帧 |
| C-BO-06 | 原版NEW取决于库存，离线mod不入库可能NEW不同 | Editor静态；逻辑恒假/恒隐 | Editor only | 🟡 | 当前全解锁无法采真NEW/升级箭头；若验证需受控库存夹具两端；英文自定文案非原版 |
| C-BO-07 | 原版粒子/音效/相机抖真实存在；无参数探针 | Editor静态/PlayedFx；多为自选近似 | Editor only | 🟡 | 需只读粒子实例名/数量、音频cue、容器位移曲线；相机preset缺省不可复得，只能标近似 |
| C-BO-08 | 原版保护延迟算法静态/可实测手速 | Editor步进/QuickOpenAll/详情 | Editor only | 🟡 | 需快速连点真实输入壁钟/游戏时钟序列；卡详情打开后材质动态；QuickOpenAll无原版UI不冒充实机入口 |
| C-BO-09 | 原版离线mod服务端自造掉落有日志，不是11容器真值 | Editor PHB-12/PHC-04隔离真RollPackIds | Editor日志；无Player | 🟡 | 需专用状态采Cards[]/slotId/RNG seed/可复现；原版线上掉落永久缺oracle，不能L4 |
| C-BO-10 | 原版mod自设计_roll_with_pity有服务端日志；真实原版服务无 | 仅显示常量；无更新逻辑可采 | 无 | ❌ | 缺口最大：实现计数持久/保底后再专用监测crates counters first..30；当前连Editor真计数也无 |
| C-BO-11 | 原版离线mod跳入库探针会改行为；非vanilla | PHC/PHB Editor；无Player | `s446_accept/ShopScene.log`Editor隔离档；旧原版`booster_noinv`历史报告 | ❌ | 需前后Cards/containers/wallet/spares/counters/inbox状态与写盘回读；核对购买后自动开窗行为差 |
| C-W-01 | 原版PriceDisplay/CurrencyValue静态；mod探针改词条不是只读oracle | Editor B2P；Player软币截图 | `s443_accept/ShopScene.log`Editor；s443/s444 Player旧页/真实`--` | 🟡 | 无动态文本/字体/色采样；真实各币种/IAP/Free无生产实例 |
| C-W-02 | 原版CurrencyFix/UpgradeFix/UpgradePanel探针运行输出，但含修补 | Editor布局旧；Player截图 | `E:/warpforge/07_产物/phase0/currencyfix.tsv`最新22:38（mod修补）；`upgradepanel.tsv` TOPBAR顺序；复刻s443/s444截图 | 🟡 | 原版读数非clean；需读顶栏最终数字/图标/显隐及变动响应；复刻无日常Player trace |
| C-W-03 | CurrencyReference/DrawerFix会在null时补对象绘制，非纯观测 | Editor CurrencyNames/ItemDrawer旧断言 | `currency_ref.tsv`最新为空；`upgradepanel`仅顺序；无复刻动态 | 🟡 | 源币SO仅3；需通用snapshot核对最终sprite/tint/布局；防把自选图当原版 |
| C-W-04 | Wallet原版在库存；离线mod state.currency诊断服务日志可外部读 | Editor多套+PHC；无专用遥测 | Editor日志；原版 `07_产物/phase0/inventory.tsv`/server state（mod） | ❌ | 专用C状态适配器读Gold字典/开始值/加载写盘；确认Player真档隔离；跨面键一致性 |
| C-W-05 | 原版RewardService静态；mod免费/发奖日志改行为 | 旧Editor各活动/钱包；无Player | 仅Editor历史日志 | ❌ | 每条来源→余额差异动态审计；钱包键/奖励mock/重复发放；需状态前后 |
| C-W-06 | 原版mod PurchaseItem日志/state外部可读但免费或自造 | PHC Editor合成价 | `s446_accept/ShopScene.log`Editor；无Player扣款截图 | ❌ | 需隔离Player真实购买状态trace；生产价空导致UI不可达；differ从PlayFab |
| C-W-07 | mod余额不足返回InsufficientFunds历史报告，非真原版 | Editor PHC-05/旧B97售罄 | Editor only | 🟡 | 需Player可见灰态/点击不变/提示/等待时序；当前只Editor断言 |
| C-W-08 | 原版远端原子；mod回滚探针改实现，无真oracle | Editor PHC-07/08 | Editor only | 🟡 | 需注入I/O失败并采内存+盘+UI+回执；极端Incomplete路径未测；非Player |
| C-W-09 | 原版统一Inventory读口静态；无跨面比较工具 | 无；静态源码已示键不一致 | 无 | ❌ | 最高优先专用：买前后topbar文字/商店可购/钱包/卖卡入账对比；当前可能假通过单面断言 |
| C-I-01 | InventoryProbe只读hook反序列化，最新有新输出；只名表count、不能读各量 | InventoryManager纯C#静态注册；无专用运行时探针 | `E:/warpforge/07_产物/phase0/inventory.tsv`22:38原版mod运行：DESC-IN items=-2 currencies=6；DESC-OUT count=61；TICK Intro count61→MainMenu no-InventoryManager | ❌ | 有原版专用但只覆盖初始注册健康；需复刻InventoryManager真实Player已注册类型/数量快照并与原版61类对；不跑玩家真档 |
| C-I-02 | InventoryProbe只类型数，不读每张卡数量；原版离线存档另列 | D2收藏动画探针不等于库存；旧Editor CardProgress | 无C经济动态；原版inventory.tsv仅注册；D2 trace不含库存数 | ❌ | 专用状态采CardProgress/Cards.Keys数量/tier/与UI收藏xN；当前全解锁有意mock |
| C-I-03 | 同上，无按类数量 | Editor旧测试 | 无 | ❌ | 同上；异画解锁默认全开无真实经济 |
| C-I-04 | 同上；原版mod probe不读Wildcard数量 | Editor发放/扣减旧断言，非动态 | 无 | ❌ | 需读CardProgress._wild与盘、野牌消耗后余额/UI |
| C-I-05 | 同上；离线mod `purchases`/InventoryUser可见但改写 | Editor PHB/PHC真写临时档 | `s446_accept/ShopScene.log` Editor；`_tmp_view/shop_selftest_*`历史Editor产物 | ❌ | 需真实Player containers.json/droptables 与UI n对照；开包后减1及发卡明细 |
| C-I-06 | InventoryProbe不读值；原版ShopStore持久化在服务端 | Editor旧fixture购买 | Editor only旧 | ❌ | 与真实Containers分清；避免探针只读旧Shop计数器误判已购买 |
| C-I-07 | 原版背包通用；无PII/经济专用复刻读口 | Editor D4锁态/装备断言；Player资料截图非C探针 | 历史D4编辑/截图，不属C资金库存trace | ❌ | 头像/头衔/边框拥有量动态未采；全解锁默认与OnlyIfOwned夹具混 |
| C-I-08 | 原版存档服务端；离线state文件可外部hash | Editor多隔离根真写读 | `s446_accept/ShopScene.log`及残留temp目录（Editor），无Player新进程 | ❌ | 专用Player两进程/重启前后状态采集；损坏/中断/权限失败；别动用户真档 |
| C-I-09 | 原版ItemDrawer实际绘制可由截图/树，无材质参数专用探针 | Editor旧规格断言；通用可读最终texture待测 | 历史Editor；Player s443/s444价签图标出现 | 🟡 | C通用snapshot可用但无场景；稀有物品/新Gold缺图分支需动态 |
| C-I-10 | 原版RewardService静态；mod BoosterNoInventory改奖励不入账非观测 | Editor旧套件；PHC仅容器/钱包账本 | Editor only | ❌ | 需完整奖励包发放状态差量；Bulk/Prebuilt/Forge/Card 等派发真实Player待验 |
| C-P-01 | 原版离线mod自设计免费购买/自造表；无真实PlayFab商店 | PHC Editor合成价本地账本 | `s446_accept/ShopScene.log` Editor；原版OFF170报告历史 | ❌ | 真原版不可得；复刻需明确L2自设计验证而非L4；生产不可达 |
| C-P-02 | InAppPurchaseFake/Steam静态；离线无真实SKU价 | Editor A4显示硬禁；Gold GLD-05未跑 | Editor旧/仅typecheck；无Player真实支付 | ❌ | 无收据/价格/商店SDK可对；只能验证永不被调用/不扣款；需要专门guard探针 |
| C-P-03 | PurchasesManager异步回调静态；原版离线mod同步改写 | Editor PHC-04成功/05失败/旧等待窗 | Editor only | 🟡 | Player可见等待窗出现时长/禁用/成功失败刷新未采；同步立即隐藏偏离需动态证明 |
| C-P-04 | 原版pending恢复代码静态，无本地运行态 | 无实现 | 无 | ❌ | 复刻无pending IAP；若做需故障注入/重启trace |
| C-P-05 | WebShopOpenButton Show条件静态；外链不能离线验 | Editor外观/只出声日志 | 旧Editor日志；无Player点击日志抓取 | ❌ | 只能作为禁外链guard验证，不是支付成功覆盖；需hook window open/external URL调用计数 |
| C-P-06 | 原版19容器/21弹窗静态，离线mod不实营这些 | Editor旧批 | 旧Editor日志（历史） | 🟡 | 无生产入口/有效报价；通用可采UI但非经济；经测试入口开窗需明确自设计 |
| C-P-07 | MainMenuOfferContainer静态；无真实offer | Editor旧批 | 旧Editor | 🟡 | 无真实featured数据，无动态 |
| C-P-08 | PremiumOfferData远端缺；本地报价表自定 | Editor旧批；真实入口靠活动 | 旧Editor | 🟡 | 不能当真实价格/购买；弹窗动效虽静态，购买只出声；无动态 |
| C-P-09 | 唯一真store本地静态1999/13items；不能运行充值 | 未接 | 无 | ❌ | 真钱/内容/上架永久缺运行oracle；不要误用为卡包报价 |
| C-P-10 | 原版GeneralTab/PlayfabWrapper静态；原版离线不一定有真入口 | Editor旧自检；失败提示自设计 | 旧Editor日志 | 🟡 | 仅提示UI/失败明确；不能验证真实兑换成功；提交/奖励无动态 |
| C-P-11 | RewardWindow原版静态与离线mod可见 | Editor旧批+多处调用 | 旧Editor；复刻Player历史截图未以本轮C新采 | 🟡 | 需动态时序与音效/粒子/领取后钱包变化；真实购买奖励不产生 |
| C-ADJ-01 | 原版RewardWindow真实运行可读树/截图能力；无专用trace | Editor大量旧断言；多处Player历史可能 | 旧Editor；本轮无新 | 🟡 | 动画/音效/粒子/领取时机无逐帧遥测；奖励值多为mock |
| C-ADJ-02 | DailyRewardPopup/Track原版静态，真服务器进度无 | Editor旧批；自动弹窗关 | 旧Editor | 🟡 | mock进度不落盘；需隔离动态领取/入账/跨天若恢复 |
| C-ADJ-03 | DailyStreak原版静态；离线假数据 | Editor旧批/部分持久 | 旧Editor | 🟡 | 与钱包键一致性/日程时钟/奖励到账无动态 |
| C-ADJ-04 | ForgeHandler/Forge原版服务端进度；原版离线未必实运 | Editor旧批；ForgeData纯内存mock | 旧Editor；无运行trace | 🟡 | 奖励/等级并非真实；无进度持久/发放入账动态；红点只组件测 |
| C-ADJ-05 | CraftingPanel卡面真实按钮/特效；离线服务不可用 | Editor旧批，真实在CardDetailPopup | 旧Editor；非本轮C新数据 | 🟡 | 野牌真实余额99默认假经济；扣牌→卡+1→重启/异画无动态trace |
| C-ADJ-06 | UpgradeCard/UpgradePanel静态及旧原版mod诊断（改HasEnough） | Editor旧UpgradeFix；默认全满级 | 原版`upgrade*.tsv`多为mod探测/修补；复刻旧Editor | 🟡 | 用户定默认满级使经济路径不活跃；若验证需专门夹具动态，不能由旧绿推当前 |
| C-ADJ-07 | SellSpareCards原版远端静态/服务端未录；无专用观测 | Editor少量数据层；生产无调用点 | 旧Editor仅 | 🟡 | 自定单价与错钱包键；无UI/动态；需先厘清与全解锁冲突 |
| C-ADJ-08 | GachaEventTab/CratePanel原版静态；真实服务器奖励无 | Editor/结构旧批，LocalCrateRewards自拟 | 旧Editor；无动态 | 🟡 | 票券/保底/奖励模拟；无专用gacha状态探针 |

## 五、已有动态证据逐目录定性（防混用）

| 路径 | 产生者与环境 | 能证明什么 / 不能证明什么 |
| --- | --- | --- |
| `d:/4/_tmp_view/s443_accept/shots/00_home.png…06_shop_p0_again_zh.png`、crops、`shots_meta.json`、`player.log` | 复刻 Player，PID18648，2026-12-26 15:41；PlayerBuild 15:40 DLL `e906a000…` | 旧页面的价格格式/旧fixture显示；`02_shop_items` 等裁片记录修前图标被遮；已被后续真实Packs替代部分；不是原版、不是当前Gold/PhaseC树 |
| `s443_accept/ShopScene.log`等 | 复刻 Editor 批处理 | 当时 B2P等自检；不是Player运行数据 |
| `d:/4/_tmp_view/s444_accept/shots/10_packs_real_zh.png` | 复刻 Player，PID4592，19:21后；DLL `048efea3…` | 当时真实Packs两行首屏8件、派生文字/底图/立绘、`--`灰价钮；是L2截图，不是遥测trace |
| `s444_accept/shots/11_packs_first_card_click_popup.png`、`12_after_popup_close.png`、`13_after_price_click_disabled.png` | 同上，真鼠标点击 | 整卡开旧真实条详情；关闭恢复；灰价钮点击前后md5同 `c20e23548d3f32a18f00823bb5adfb8f`（硬禁无变化）。无新详情逐参断言 |
| `s444_accept/shots/20_daily_fixture_zh.png`、`21_items_fixture_zh.png`、`22_vip_fixture_zh.png`、`23_packs_again_zh.png` | 同上复刻Player | 仅显式离线fixture样例+切回，不是原版恢复；Daily现已退生产 |
| `s444_accept/ShopScene.log`、`ShellScene.log`等 | 复刻 Editor | [BPB]836/0等旧验收；产物DLL仅当时；不替代Player |
| `d:/4/_tmp_view/s445_accept/ShopScene.log`、`ShellScene.log`、`PlayerBuild.log` | 复刻 Editor，19:54–20:19；无`shots/` | PHB-12/14等Editor真对象+隔离档；Build成功DLL `08edf9f7…`；未Player复拍放大图标/未实拍Open(n) |
| `d:/4/_tmp_view/s446_accept/ShopScene.log`（113MB）等 | 复刻 Editor，21:05左右；DLL构建21:17 `49274167…` | `[Shop] 4965/0`、`[BPC]182/0`、旧BPB989/0；PHC合成价、隔离盘、数据层交易；无`shots/`、无GLD、不证明Player实跑/真实购买 |
| `d:/4/_tmp_view/s446_accept/PlayerBuild.log`、`_tmp_view/player/.../Assembly-CSharp.dll` | 复刻构建21:17，DLL `49274167815146c649a0b80b9f1ac466` | 该Build含Phase C但不含22:40+Gold/新详情/通用探针；Build成功≠运行验收 |
| `d:/4/_tmp_view/s446_accept/MainMenuScene_final.log`、`BattleScene_final_after_sor1.log`、`RuleEngineTest.log`等 | 复刻 Editor | D4/规则等旁证；不属C交易动态；RuleEngine有2条旧红未计通过 |
| `d:/4/_tmp_view/s446_oracle/run1/*` | **原版离线 PC** + 离线假服务端+归档只读ShellOracle诊断DLL，22:38–22:41；真实进程/新数据 | D2 trace与主菜单/收藏/社交树截图；`00_mainmenu`是原版离线mod画面；**无C域商店/钱包/开包操作、无C trace** |
| `E:/warpforge/07_产物/phase0/inventory.tsv`、`currencyfix.tsv`、`currency_ref.tsv`、`upgradepanel.tsv`、`upgradefix.tsv`、`shopdesc.tsv`（最新22:38） | 原版离线 PC 当轮运行，但由历史 mod 探针写出；有些是修补/加词条 | inventory提供新DESC/TICK注册健康读数；currencyfix是合成Currency兜底；shopdesc主动加13条自造描述词；upgradefix改HasEnough等。**非纯只读vanilla golden**。`shopdiag.tsv`本轮不存在，原商店布局专探没启用 |
| `E:/warpforge/_tmp_view/wf10/f2shop/shop_*.png`、`wf.log` | 原版离线 Android mod（Java/JS 商店）历史截图 | 仅原版引擎+离线自造经济的mod观感；非PC原版线上、非复刻 |
| `E:/warpforge/资料/离线原版/报告/OFF170…`所记 `shots/s161_1111_shop/…` | 历史原版离线mod PC截图路径；本调查在现磁盘未找到该目录/文件 | 有历史报告文本证据，当前raw图不可直接复查；不能算本轮新数据 |
| `E:/warpforge/05_工具/server/data/shop_offers.json`、`state/*`、服务端日志 | 离线自设计 mod 经济权威，不是原版 | 可作mod行为观察/回归，不作vanilla价格/库存数值 |

## 六、专用动态探针优先级（不是现在就实现）

### P0：先补最影响「真实运行数据」的五类

1. **S1 Packs 主页稳定快照+材质/命中适配（L2先）**  
   目标：重建Player后真进入商店，marker取 Packs 首屏/滚到最右两态；节点键 `shop.tab[i]`、`shop.packs.root/viewport/content`、`offer[i].bg/fg/namebg/name/type/pricebg/icon/text/wholehit/pricehit`；记录rect、world corners、裁切、TMP raw/plain/font/style/margin、ImageQuad sprite/texture/tint/material/renderQueue/grey、按钮自定义Interactable。配 `wf_pixdiff` 同分辨率裁区热图。厂商原版离线可做L3结构样本，但数据标签需标mod且不用于真报价。
2. **S2 开包五槽动态场景（C域最像D2、最该专用）**  
   复刻隔离档预置真实容器（仅测试目录，不碰真档），Player点击 `Open(n)`；镜头/节点采样窗口打开0.6167s、五槽位置/scale/rotation/face显示、三档翻牌内部状态、粒子/音效/震屏、10s提示/全开Blink/关闭。verdict必须来自逐帧trace+时钟，不靠截图中段；Editor Tick只能当预检。原版离线mod可提供真实原版动画L3，但抽到哪些卡/是否NEW受mod影响。  
   需专用读取：原版只读hook `BoosterPackOpenWindow.Initialize/AnimationEndEvent/CardOpened/StartCardAnimationEvent` 与 `CardInBoosterPack.ChangeState`（记录from/to/app_time）；复刻读`CardStates/ContentNodes/WindowOpenDone/CardsLeft/BgQuad/Blink/PlayedFx/ProtectionDelay`等已有只读属性，经C适配器写统一事件/采样。不要用会改行为的`BoosterNoInventoryProbe`当量具。
3. **S3 钱包/账本/库存事务状态探针（专用 state，通用DOM只能看结果文字）**  
   隔离Player存档根，controller外部经测试接缝装合成报价（production空）；marker before/buy/open/restart取 `Wallet` 全部键（含未记默认）、`OfflineBoosterPriceBook`候选/证据、`OfflineShopLedger` outcome/rollback counters、`Inventories.Containers/DropTables/Cards/Wildcards`数量、盘文件hash/回读、顶栏与货架可见Label。至少跑：充足、余额不足、重复点击、写钱包失败、写库存失败、退款也失败、杀进程重启。当前只有Editor PHC，单端L2都未达。
4. **S4 价格图标/层级/金币页视觉参数**  
   Packs/Catalog/Gold三族分开。P0先复刻：s443证明过Player曾错，s445只Editor；重建Player后拍Items fixture价格裁片并用热图或逐quad renderQueue/重叠检测。Gold先用GLD断言过Editor再Player。原版可用静态HLG真值+离线mod L3截图参考；真实价/金包艺术不可得，不要因`--`/空白判完全对齐。
5. **S5 详情弹窗+保底**  
   真实Packs点整卡后逐节点title/category/description/price/counter/fill/Slider/图/Blink/tooltip；另做受控库存30抽计数夹具，逐次开包前后计数与阈值触发。目前新真实条源码未验，0/30更新逻辑未实现；必须先实现或明确仅L2展示验收，不能冒充原版保底完整。

### P1：交易守卫、跨面一致性与状态机

6. **S6 钱包跨面一致性**：同时采顶栏六币、商店价格文本/图标、可购判定、奖励/锻造/卖卡入账后的同一余额；重点黑石、票券、`gold`键、campaignPoints、未显示energy。先修键分歧再验证，否则静态推断会直接导致「账本扣款成功但顶栏无变化」。
7. **S7 真钱/外链禁止与等待弹窗**：在隔离Player读价钮自定义Interactable/Grey和C# static拒绝计数；hook外部打开URL/Steam overlay/支付接口调用计数应0；钱包/库存hash不变。等待窗需真输入到可见/消失时间曲线（同步立即Hide问题），原版真实付款流程不可离线L3。 
8. **S8 VIP/店铺可见状态夹具**：只复刻Player可动态L2（VIP true/false、假到期时间、非VIP遮罩拦截点击、tooltip）；原版仅静态规范，因requiredItem输入不存在不可宣称L4。等真实资格模型落后再做。
9. **S9 红点/导航反馈**：原版离线可看正常红点能力但商店由mod驱动；复刻现无Shop/Inventory provider，先接线后专用采数量/alpha淡入/内容购买后出现与消失。通用snapshot静态看不出事件驱动。
10. **S10 Catalogs/VIP/礼包等未恢复面**：先完成真正商品源/Drawer（若无法拿真实选品则明确停用或显式样例），再做动态；不要为假fixture做大量专用探针，Editor旧套件足够守通用机制。

### P2：已有实现的周边经济出口

11. **S11 RewardWindow/每日/锻造/合成/Gacha**：做复刻隔离Profile动态「奖励前→领取→钱包/野牌/卡+1→重开回载」并核对动画（揭示/粒子/音效）。这些当前多为mock；先以L2自设计验证，不能标原版线上L4。Forge/Gacha每日真服务端数据不可得。 
12. **通用底座直接可复用的边界**：稳定态DOM、TMP/材质截图类优先写JSON scenario接`wf_runtime_run/diff/pixdiff`；不要把逐帧翻牌/支付回调/存档事务强塞进通用snapshot，否则会得到「节点在=流程跑通」的假绿。

## 七、最关键的 10 条空白（按影响排序）

1. **双端C域动态基线为0**：原版新run没进商店；复刻最后Player截图停在会话444，不含Phase C/Gold新树；没有任何C域runtime_trace或L4。
2. **交易/库存状态无探针**：Wallet、OfflineShopLedger、Containers/DropTables/Cards/Wildcards、盘回读均只能靠Editor反射断言；真实Player购买成功路径因生产无价根本点不到。
3. **跨面钱包可能不一致（静态实锤风险）**：黑石/票券在顶栏映射为null显示0，商店却用另一键默认2000；卖卡入账用`gold`，顶栏读图标名键。缺跨面动态验证；这是比缺截图更应先处理的资金正确性。
4. **真实开包只做「展示+扣包」**：五张揭示后不入卡、不增加副本/保底、不处理重复；购买成功不自动开，和原版购买回调路径不一致。没有动态前后状态证据。
5. **30抽保底只有文案/阈值**：详情能显`0/30`，但无计数累加、无到30强制传奇、无持久化；PHB-12开两包库存变而计数机制不在；不可宣称保底完成。
6. **五槽/3D包体/翻牌/粒子/音效全是Editor直调证据**，没有真实输入下逐帧遥测；近似（30Hz线性、相机/防连开幅度自定、NEW/升级恒假、英文文案）也未做动态误差评估。
7. **Gold Tab + 真实详情逐参刚施工未验**：无.meta、无Editor结果、无Player构建/截图；Gold真实价、艺术、SKU缺，整卡点击只计数没有详情窗，真钱硬禁只有源码/未跑断言。
8. **价格图标层级修复未Player复拍**：s443实拍确有遮挡，s445仅Editor PHB-14；Gold空艺术、`--`不画图标是正常缺数据而非视觉还原完成。
9. **原版真实商业数据不可运行复现**：真实价格/限购/计时/当期店表/VIP资格/真钱sku/平台收据在关服后缺失；离线原版是13假包免费体验，不能拿来打L4。所有这类只能静态规范+复刻L2自设计并明确标缺。
10. **VIP、礼包、Catalogs、红点仍是样例/骨架或未接**：VIP默认放行且永久计时`--`；Items/VIP生产为OfflineFixture；General Offer/Premium仅旧Editor且购买只出声/占位；Shop/Inventory红点无实际provider。看似有界面，没有可当真实经济验收的运行数据。

## 八、交付核对与局限

- **部分数量**：85 个ID（核心77 + 周边8）。层级覆盖商店壳7、Packs8、Gold6、Catalogs11、BoosterInfo4、开包11、钱包9、库存10、支付11、周边8。C-W-09是跨面一致性的覆盖审计项，不是原版独立功能。
- **覆盖统计**：✅0；🟡52；🚧9；❌24。🟡中许多只有Editor自检或旧静态截图，不能折算成动态完成率。这里的判定是「探针覆盖」不是「功能完成度」；功能完成度请按各行复刻状态。
- **已穷尽到什么程度**：核心商店枚举到prefab/类/格族/收据支付链和复刻现源码；周边只到经济出口模块粒度。没有逐一展开：全部90+ Offer/Popup变体的各节点美术、每日任务全页、锻造厂每格、Gacha每动画、全部13语本地化、APK侧Java/JS商店各控件；这些不改变C域「目前无专用动态探针」结论。
- **未执行**：没有运行新通用探针/Editor/Player/原版，没有验证刚交回Gold代码正确性；本报告只能记「已施工待验」。通用工具在22:55–22:58可能仍被并行写手修改，引用的是该时点文件快照与md5。
- **主要复核文件**：`d:/4/Unity/资料/完全复刻/方案/运行时动态探针与对拍工具_设计方案_1226.md`、`报告/会话446_运行时探针工具盘点与原版实采_1226.md`、`报告/会话446_战斗记录字效_商店PhaseC引擎_1226.md`、`报告/会话445_未修项修复_离线改文_图标_Open_资料页_1226.md`、`报告/会话444_商店PhaseB真实卡包页与GOF8_1226.md`、`报告/会话443_商店数值价格与卡文余项_1226.md`、`取证/会话441/shop/商店域静态审计_会话441.md`、`外壳复刻账.tsv`；源码 `Shell/{ShopWindow,ShopData,ShopTabPage,ShopPrice,OfflineShopLedger,ShopStorefrontManifest,OfflineShopManifest,GoldOfferShelf,GoldOfferCell,BoosterOfferShelf,BoosterOfferCell,BoosterInfoPopup,BoosterOpenOwned,BoosterTables,BoosterInventory,BoosterPackOpenWindow,BoosterPackAnim,Inventory,MainMenuRuntime,DailyData,BadgeNotifications,BaseOfferPopup,OfferContainer,PurchasePremiumWindow,ExpansionPassPremiumOffers,GachaEventWindow,ForgeData,ForgeTab,CardDetailPopup,RewardWindow}.cs`；原版 `d:/2/新解包资源/assets_full/bundle_menus_assets_all`、`bundle_cosmeticsso_assets_all`、`bundle_boosterpacks_assets_all`；`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy` 中 Shop/Purchases/Currency/Inventory/Booster/Craft/Forge 各件及 `d:/2/tools/decomp_full`；离线 `E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/{ShopDiagProbe,ShopDescProbe,BoosterNoInventoryProbe,InventoryProbe,CurrencyFixProbe,CurrencyDrawerFixProbe,CurrencyReferenceFixProbe,ShellRuntimeOracleProbe}.cs`、`ModMain.cs`、`05_工具/server/{server.py,data/shop_offers.json}`。
