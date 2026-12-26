# 会话444 · 商店 B2 Phase B 第一片（真实卡包货架＋原版 Booster Offer Container＋Packs 页）· GOF8 中文档与旧断言清理（D4 复刻 · 2026-12-26）

> 重心 D4 复刻外壳 `D:/4/Unity/MyGame`；离线版 `E:/warpforge`、云端、APK、设备全未动（`d:/2` 只读引用）。方式：两个施工子代理并行（商店 Phase B／卡文 GOF8＋测试债务）→ 主代理独立实跑验收；商店首交旧断言未迁移，主代理实跑打回后由同一子代理两轮迁移收口，始终由主代理复跑定绿。**未 commit/push**（用户本会话只说「继续」，未说收尾）。
> 「代理验收」= 按 G1–G4 口径主代理实跑验收，非用户亲验；用户保留反馈。B2 **仍是部分修复**：本轮只完成 Phase B 第一片，Phase B 其余与 Phase C 全部仍未做。

## 一、本轮结论

| 项 | 结论 |
| --- | --- |
| 商店 Phase B 第一片：真实卡包货架／原版 Booster Offer Container／Packs Tab | **已落地·代理验收**（结构/外观/硬禁/测试迁移）。生产页现为 4 真实页签＋1 隐藏母版：`Packs` 页为真实 11 容器货架；旧假卡包（Cards 4 件、重复 crates 页、VIP 假卡包）已下线不再挂载 |
| 真实卡包交易 | **有意未接**：真实 11 容器价格 `--`、灰、硬禁；点击/直调均 `BuyTradeNotWired` 不记账、不扣库存、不扣假限购、不进 RollPack。已拥有真实容器显示官方 `Open (n)` 仍硬禁，待 Phase C 修 `BoosterPackOpenWindow` 双 Build 顺序后放行 |
| `SHELL-CARDTEXT-004` GOF8 中文档 | **已修·代理验收**：中文档可见纯文本 `潮汐 2`、英文档仍 `Tide 2`；全池静态复算仅此 1 实例变化，官方有键 2250/2250 一致 |
| `SHELL-TEST-001` IconSetup `⑭②` | **已修·代理验收（只改过期测试期望）**：`IconSetup.Run` rc0，90 OK，全部通过 |
| 新发现/留账 | `SHELL-SHOP-003`（真实已拥有容器 Open 路径硬禁，未修，Phase C 项）、`SHELL-TEST-002`（BattleScene 重跑两次出现既有 VFX/选牌栈异常、第三次完整通过，观察留账）；上轮 `SHELL-SHOP-002` 价签图标遮挡仍开放 |

## 二、商店 Phase B 第一片

### 2.1 原版真值与数据来源

- `Packs Tab`／脚本 `BoosterShopTab : ShopTab`：Flexible 横滚两行，itemSize 372.9×427.9、gap (28,32)、padding L50/R25/T25/B0、rows2、cols=ceil(n/2)、小屏乘数 1.05、无 header 计时；`Packs Scroll View` 相对 (163.5,0)→(1752.8,1009.1)、绝对 (330.67,70.94)→(1920,1080)、Viewport softness (0,0)。证据 `取证/会话441/shop/menu_dump_Packs_Tab.txt`、审计 §1.6。
- `Booster Offer Container`（`ShopOfferContainer`）：根 372.9×427.9；`foreground` (-11.3,-34)→(383.9,419.5)；`name-bg` (2.5,270.2)→(370.1,428.9) 黑底 α0.431；`name` (13.5,275.6)→(359.1,329.6) 白 fs42/base46 auto10–42 字距−3 Left/Capline；`type` (13.5,325.6)→(359.1,360.6) 灰 (0.717,0.717,0.717,1) fs34/base36 Left/Midline；`Price Display Button` (11.3,364.6)→(261.2,421.3) `40K_button` 暖色 (0.902,0.637,0.18)。整卡点击→详情，价钮独立购买；Available 仅有限购数据时显示；Timer/Badge/New 仅真实数据才画。证据 `menu_dump_Booster_Offer_Container.txt`、审计 §1.7B。
- 真实卡包：`Assets/RuleEngine/Resources/booster_tables.json`（只读、未改）`counts.containers=11`、`dropTables=34`，每容器 `slots` 5；11 个 id：Booster Pack Emperors Children / Goff Expansion / Legendary Emperors Children / Legendary Goff / Legendary Goff Expansion / Legendary Space Wolves / Legendary Ultramarines / Legendary Ultramarines Expansion / Space Wolves / Ultramarines / Ultramarines Expansion。

### 2.2 生产实现（新文件在 `Assets/CardPresentation/Shell/`）

- **`BoosterOfferShelf.cs`（新 326 行）**：只读 `BoosterTables.Containers` 构造 11 个 `ShopOffer`，逐项带 `ContainerId(=uniqueId)`、`ContainerArmy`、`ContainerTypeCode`、`SlotIds[5]`、`LegendaryId`、`PreviewSprite`、`ContainerNameKey`、`ContainerSrc`、Art/BackgroundArt、证据档位。显示名全部标 `OfflineDerived`（🔶 离线派生显示名）：官方 `Armies/*` 等词条＋官方 `MenuShop/ShopItemType/BoosterPack`，传奇前置官方 `Card_Rarity/Legendary`（如 极限战士 增强群体／传奇 极限战士 增强群体／复仇之子扩展包 增强群体／豢兽师 增强群体／传奇 欧克蛮人 增强群体／帝皇的孩子们 增强群体）；**具体远程 store 标签本地查不到，不称原名**。展示序为离线策略（UM 基础第 0 件）。立绘：容器行有 `previewSprite` 的直接采用（UM 基础/传奇 UM=`40K_shop_offer_booster_UM`）；其余无图的按 🔶 同族原版立绘模拟映射（UM 扩展→`…_UM_Expansion_1`、Goff→`…_Ork`、Goff 扩展→`…_Ork_Expansion`、EC→`…_Emperors_Children`、SW→`…_Space_Wolves`）；注意容器行 Goff 的 previewSprite 原名 `…_Goff` 本地未导入，模拟映射如实标模拟。底图为 🔶 `OfflineDerivedFamilyBackground`（`40K_shop_offer_bg_UM/Goff/Emperors_Children/SW`）；容器 SO 行本无背景真值，不冒充原版该商品真底图。
- **`BoosterOfferCell.cs`（新 260 行）**：独立 builder，按 §2.1 dump 字面量绘卡包报价格，小屏 ×1.05 随格等比。整格透明 `raycast target` 队列 3031；价钮独立 hit 队列 3032；整卡点击 `OpenBoosterInfo(idx)`，价钮 `ClickOfferPrice(idx)`。价格文本/图标走 `ShopPriceRules`（复用一个实现）。Available 仅在 `AvailableMax>0` 建在 name-bg 下，文案 `Loc(MenuShop/Available)+": "+…`；真实 11 件无任何限购/角标数据 ⇒ 不建 Timer/Badge/New/TimedOffer/WebShop/Available/icon。⚠️ 本地 prefab 的 `availableCount` PPtr 为空（dump 无该节点）⇒ 其矩形只能 🔶 自定，注明且真实生产恒不建。缺图只出声该块不画，不画灰占位冒充。
- **`ShopStorefrontManifest.cs`（新 137 行）**：离线 storefront 清单 4 条，带 StableId/Kind/Prefab/Tab/Term/Icon/Enabled/InstId/Flexible/TimerAsText/Builder/Source/Note；`ShopData.Pages`、`ShopWindow.ButtonsNow()`/`visualTypes`、`ShopTabPage.Type/IsFlexiblePage/是否建 header` 全由清单派生。左栏现在 4 可见页签＋隐藏母版（共 5 键，母版 index4）。

| 新页序 | StableId | 壳 prefab / 类型 | 数据与 Builder | 状态 |
| --- | --- | --- | --- | --- |
| 0 | `store.packs` | `Packs Tab` → `ShopCrates`（BoosterShopTab） | 真实 11 容器／`BoosterOfferCell`／Flexible 两行、无 header | **原版结构真实货架**（名称/立绘/底图部分离线派生） |
| 1 | `fixture.daily` | `Daily Shop Tab` → `ShopDaily` | `OfflineShopManifest.Daily()` 3 件／旧 Catalog builder | 🔶 OfflineFixtureSample，仍是旧自创 Daily 壳，**不是原版 Gold Tab** |
| 2 | `fixture.items` | `Item Shop Tab` → `ShopItems` | `Items()` 3 件／旧 Catalog builder | 🔶 OfflineFixtureSample |
| 3 | `fixture.vip` | `Card Shop VIP Tab Variant` → `ShopVip` | `VipMounted()` 仅 `VIP Wildcard Bundle` 1 件／旧 Catalog builder | 🔶 样例；自编假卡包 `VIP Booster Cache` 已下线 |

- **旧假货下线**：旧 `Cards` 页 4 个自编英文包（`Ultramarines/Sautekh/Space Wolves/Leviathan Booster`）不再挂任何页；旧第 4 页 `crates` 重复页删除；`OfflineShopManifest.All()` 仍保留 12 条作为**未挂载**显式离线样例（夹具仍可用）。生产页上已无任何 `Kind=BoosterOffer`／`Type=Booster Pack` 的自编货走 Catalog builder；VIP 假卡包也下架。`OfflineShopManifest.VipMounted()` 只返回 Wildcard。
- **真实页 Scroll/布局**：`Setup` 对真实 Packs 不建 header/TimeCounter/Refresh；`BuildGrid` 用原版 Flexible 参数；初始只建视口内 8 格（滚动后建其余，PHB-07 滚到最右看到第 11 件）；Content 宽 2452.40、MaxOffset 863.10；`TryOpenContainerArmy` 对真实条按 `ContainerArmy` 匹配。
- **真实条状态与闸**：`ShopData.Offers(0)`＝真实 11；`OwnedOf` 真实条读 `BoosterOpenOwned.OwnedCount`（真实容器库存，不读旧自编计数）；`Buy` 对真实页一律回 `BuyTradeNotWired`；`ShopTabPage.ClickOfferPrice/Buy/DoBuy` 与 `BoosterInfoPopup.Buy` 同样拒绝；`PriceButtonBlocked` 真实页恒真；新计数 `TradeRefusals/RealOpenRefusals`。真实条价格 `ShopPrice.Unavailable(OfflineUnavailable)`：屏上 `--`、无图标、灰材质、`Interactable=false`，点价钮不派发/不弹窗/不计数。
- **已拥有真实容器**：若 `BoosterOpenOwned.OwnedCount>0`，屏上按原版显示官方 `Open (n)`／`打开 (n)`，无图标；但价钮仍灰＋硬禁，直调仍 `BuyTradeNotWired`/`RealOpenRefusals++`、不扣库存不开窗。原因：现成 `ShopTabPage.OpenBoosterPack(idx)` → `OpenWindow` 先 `Open→Build`（`Page/Index` 还 0/0）会先被 `TryTakeOwnedCards` 扣一次，随后 `Show` 再 Build 时库存已 0 回退自拟 `RollPack`，最终 5 张不是该真实容器结果。**本轮不改 `BoosterPackOpenWindow`，故有意不放行会出假结果的路径**；落账 `SHELL-SHOP-003`，留 Phase C 修双 Build 顺序后接真五槽。
- **整卡详情**：真实条整卡点击→现有 `BoosterInfoPopup`：标题=离线派生名、Category=官方类型词、主图走立绘回退、描述走官方 `BoosterPackExplanation*` 说明、价签 `--` 且弹窗价钮硬禁、直调不记账。实拍弹窗仍保留既有促销进度条/绿色按钮外观（模板既有），本轮只验上述字段/硬禁，**不声称弹窗全部观感/行为已逐参对齐原版**。
- **Storefront 标题**：Packs 用官方店面词 `MenuShop/BoosterPackStore`（EN Boosters / ZH 增强包），图标 `40K_shop_bt_boosters`；fixture 页保留显式样例。同名重复增强包已消除（生产页标题只一处命中的断言在列）。

### 2.3 旧断言迁移（两轮打回后收口；不是删红旗凑绿）

主代理首跑 `ShopScene.Run` 实测 3404/231 红且 `RunCore` 在 `B97W15_Assert.cs:125` NRE；打回后子代理迁移旧测试；主代理再跑 `ShellScene.Run` 实测 7245/12 红（`B98A5` 9 条旧 Leviathan 页0假包夹具、`B104_P3` 3 条旧 `Buy(0,0)` 落盘夹具），二次打回迁移后三宿主全绿。**首轮交付后产品 `Shell/*` 与 `ShopPhaseBAssert` 零改动，两轮均为测试期望/夹具迁移。**

| 测试文件（`Editor/`） | 迁移要点 | 为何不是放水 |
| --- | --- | --- |
| `ShopScene.cs` | 键数 6→5（4 真页＋母版 `_4`）；页 0 改真实 Packs 结构断言（新 `RealPacksTabAssertions`：根/Type/Flexible/无 header/视口/8 格/无 Catalog 格/首格真底图立绘/name-bg/name/type/40K_button/`--`/灰硬禁/整卡整格命中/无假 Available·Timer·Badge/横滚 Content 与 MaxOffset 等）；旧 Grid/Catalog 几何、软边、倒计时、裁剪、抽屉、售罄/灰化/买一件/持久化/传奇确认/Reward 等改挂仍挂载的 Daily/Items/VIP fixture 继续实跑；真实包交易段改断拒绝不记账不入 RollPack；A7 开包窗夹具改公开 `OpenBoosterPack(0)` 直接驱动，仍断 5 卡位/翻牌/粒子/QuickOpenAll 等原断言；Dump `7/18`。**旧 442 条 B2P：A4 行为断言保留，B2P-08 按 4 页新结构重写、UI 迁 Daily fixture，实跑 427✓** | 被撤的只是「页0卖自编假包、第4页重复」的错误旧期望；真实 Packs 由更强 dump 级新断言覆盖，通用机制仍由 fixture 实跑，没有整段删除 |
| `ShopB2Price_Assert.cs`（443 新） | B2P-08 新结构（页0=11 真实、挂载样例 7、去重 18）；UI 组页/槽重定向到 Daily `Daily Gold Cache`，基线价 `N0(1200)`；枚举/N0/Free/Strike/真钱未知硬禁/已知 IAP 只显示/图标/钱包/弹窗断言全保留 | 规则覆盖不减；实跑 427✓0✗ |
| `ShopPhaseBAssert.cs`（本轮新 945 行，ShopScene.Run 同 sink） | PHB-01..13：真实 11 容器/34 表/5 槽/溯源字段/来源/派生名证据/不含旧 4 名；storefront 4 条/唯一标题；Packs 壳/Flexible 参数/无 header/左栏；真实只在页0、fixture 无真货；builder 全量几何字体对齐颜色（首格全量+其余贴图名）；初始 8 格+滚到最右第 11 件；整卡/价钮命中分区；硬禁/不记账/不进 RollPack；整卡弹窗；已拥有 `Open(1)` 仍硬禁；builder 夹具限购 EN/ZH/0 余/无限制不建/软币价图标文本/缺图标出声。 | 348 个检查调用点，实跑 **836 ✓ / 0 ✗**；全从原版 dump/数据真值作期望 |
| `B97_SHOP2_Assert.cs` | 限购售罄闸夹具从下线 `_cards[0]` 1/5 → Daily `Daily Gold Cache` 1/1，`Daily Skulls` max0 对照；断言原意保留 | 实跑 59✓ |
| `B97W15_Assert.cs` | 修首跑 NRE（null 单元格先前提红+return）；灰化整链改 Daily fixture，原断言/计数保留 | 实跑 27✓ |
| `B103F4_Assert.cs` | B 段 `InfoHit` → 真实 `BoosterOfferContainer_0/raycast target`、CurrentTab 期望 ShopCards→ShopCrates；A/C/D 其余原样 | 实跑在 Shell 套件 |
| `B116W4_Assert.cs` | B 段 Catalog Counter 改挂 fixture Daily(1)；C/D 段 `CratesPage=0` 真实 Packs 滚动条/箭头原样过 | 实跑 112✓ |
| `B141_W5_Assert.cs` | 键数 6→5、真实 dy 循环 4 真页、母版 index4；缺省/S2/S3/源码 5 处 badgeDy 原样 | 实跑 20✓（原 22；两条为母版/键循环减少，已列） |
| `B102PACK_Assert.cs` | `Show(0,3)` 旧假 Leviathan → `Show(0,0)` 真实 Ultramarines，Army 期望改官方 `Armies/Ultramarines` | 实跑 26✓ |
| `ShopFamilyAssertB94S1.cs` | B1 旧「页0 CardShopTab 9点 true」→真实 Packs 是 BoosterShopTab 基类 false 不建 header；9 点规则由 VIP fixture 继续覆盖；新增 B1b Daily false | 实跑 45✓ |
| `B98A5_Assert.cs` | 9 红：真实 11 容器无 Leviathan/Tyranid 条目；在测试内存 `try/finally` 临时把页0第4件夹具换为旧 Leviathan 立绘/id 槽驱动公开 `Show(0,3)`，原 75 条断言（Leviathan prefab/`Armies/Leviathan`/armyTexts/`Booster Open Tyranid` cue）**字面量一条未改**；finally 还原真实第4件 | 实跑 75✓；产品不伪造 Leviathan 容器 |
| `B104_P3_Assert.cs` | 3 红：`CheckShop` 购买/落盘夹具 `(0,0)`→`(1,0)` Daily `Daily Gold Cache`；写盘失败→`BuyPersistFailed` 回滚、成功→拥有+1 两方向原样 | 实跑 P3-4 全✓ |
| `CollectionScene.cs`（仅商店柔边段） | `Click(0)/Pages[0]` → Daily fixture `Click(1)/Pages[1]` 承接 Grid (0,25) 软边与四格色/切线原断言；另加 1 条真实 Packs 对照（首屏 8 格、softness(0,0)、横纵软切 0） | Daily 3 件使切线由 4→3，总条数 3553→3552；新增对照后最终 3552/3553 全过＋未验1，非删断言 |

### 2.4 主代理验收实跑（最终树，独立日志在 `_tmp_view/s444_accept/`）

| 宿主 | 结果 | 说明 |
| --- | --- | --- |
| typecheck | 运行时 0 · 编辑器 0 | 最终跑多次均 0/0 |
| `ShopScene.Run` | rc=0 · **4630 通过 / 0 失败** | `ShopScene.log`；`[BPB]` 836✓/0✗；`[B2P]` 427✓/0✗；无 `RunCore 抛异常`、无兜底独立跑 |
| `ShellScene.Run` | rc=0 · **7257 通过 / 0 失败**（未验 1 条不计） | `ShellScene.log`；迁移 B98A5/P3 后主代理重跑 |
| `CollectionScene.Run` | rc=0 · **3552/3553 全过**（另有未验 1 条单列不计） | `CollectionScene.log`（主代理自己 303 s 实跑） |
| `MainMenuScene.Run` | rc=0 · **7116 通过 / 0 失败** | `MainMenuScene.log` |
| `DeckScene.Run` | rc=0 · **2717/2717 全过** | `DeckScene.log` |
| `SettingsScene.Run` | rc=0 · **2057 通过 / 0 失败** | `SettingsScene.log` |
| `IconSetup.Run` | rc=0 · **90 OK · 全部通过** | `IconSetup.log`（见 §三） |
| `RuleEngineTest.Run` | 本轮未重跑 | 上轮 17181/17183 两条既有场景/光照失败仍开放；本轮规则源码/数据零改动 |

### 2.5 最终 player 真鼠标实拍（辅助证据；`_tmp_view/s444_accept/shots/`）

- 最终播放器 `_tmp_view/player/WarpforgePlayer.exe`（`-wfscene Shell -wfwatch`），脚本 `_tmp_view/s444_accept/shots_accept.py`，玩家 PID 4592 已 finally `taskkill /PID … /T /F`，验收后 `tasklist` 无 `WarpforgePlayer`/`Unity.exe`。
- `10_packs_real_zh.png`：点左导航商店默认落真实 Packs 页：两行横滚、彩色底、卡包立绘、左对齐白名、灰色类型行、价钮灰且只显 `--`；首屏可见前 8 件真实容器（UM 基础/传奇 UM、豢兽师、传奇豢兽师、复仇之子扩展包、传奇复仇之子扩展包、传奇欧克蛮人、帝皇的孩子们；第 4 列右缘被视口自然裁剪，横滚可看其余 3 件由 PHB-07 实跑）。无旧「Daily」/旧 4 假英文包名。
- `11_packs_first_card_click_popup.png`：真鼠标点第一格名称/立绘区→打开既有 `BoosterInfoPopup`：标题「极限战士 增强群体」、类型「增强群体」、官方说明文本、价签 `--`。弹窗保留既有促销进度条/绿色按钮外观，见 §2.2 边界。
- `12_after_popup_close.png`：真鼠标点弹窗右上红圈关闭后仍在真实 Packs 页。`13_after_price_click_disabled.png`：真鼠标点第一格价钮（设计坐标换算屏幕约 432,438）后截图，与 `12_after_popup_close.png` **逐字节 md5 相同 `c20e23548d3f32a18f00823bb5adfb8f`**——硬禁不解灰、不弹窗、不进开包窗。
- `20_daily_fixture_zh.png`／`21_items_fixture_zh.png`／`22_vip_fixture_zh.png`／`23_packs_again_zh.png`：切 Daily/Items/VIP 样例页与切回真实 Packs 正常；VIP 仅剩 `VIP Wildcard Bundle 1,600`。样例页仍为显式离线内容/旧观感，不是原版恢复。
- `player.log`：`Exception/NullReference` 0 条；无商店落盘/缺图/不可购告警错误输出；最终构建后无进程残留。

### 2.6 Phase B 未做／边界（B2 仍远未完成）

- **Gold Tab 真页仍缺**：第 1 页仍是旧自创 Daily fixture 壳（Grid），不是原版 `Gold Tab`/`GoldShopTab` Flexible；Gold 资源包名称/数量/价格未接。
- **Catalog 真卡面抽屉（B6）未做**：Items/Daily/VIP 样例仍走旧 Catalog 占位；真实单卡/外观每日选品本地无数据，仍为离线样例而非原版目录。
- 真实 11 容器的价格/限购/限时/上架期/角标均无源：全部按离线不可购 `--` 硬禁（未编造模拟价）；`Available Counter` 几何仅 🔶 自定因 prefab PPtr 空，真实生产不建。
- 显示名全为离线派生；展示序为离线策略；立绘/底图部分为同族模拟映射并逐条标记，不称远程 store 原样。
- 交易 Phase C 全部未做：扣款/入库/回滚/持久化/真实开包五槽/VIP 资格/等待窗延时/逐卡 Timer·Badge·排序。`SHELL-SHOP-003` 真实已拥有 Open 路径硬禁待修。
- 上轮 `SHELL-SHOP-002` 价签图标被价钮底图遮挡只在左缘露一小截：本轮未修；新真实 Packs 页价签为 `--` 无图标，不涉及；旧 fixture Catalog 页图标问题仍在。

## 三、GOF8 中文档语言闸（`SHELL-CARDTEXT-004`）与 IconSetup 旧断言（`SHELL-TEST-001`）

### 3.1 GOF8 根因与改法

- 旧 `BattleDriver.FaceTextFull`：`bool zh = CardText.Zh && !string.IsNullOrEmpty(c.DescZh)` 一个变量同时管旧 OCR 回退正文、官方取列、记号渲染语言。GOF8 `Hornhelmz' Boy` 是原版池内卡但 `cards_engine.desc/descZh` 双空、`keywords=["Tide 2"]`；中文档因 `DescZh` 空得 `zh=false`，官方 `[[tide]] 2` 按英文渲成 `Tide 2`。原版 `BasicCardUI__SetCardTextsExcludingStats.c:15-25` 正文只取当前语档 `GetLocalizedCardDescWithLineBreak`，`ModifyLocalization.c:440-456` 的 `[[枚举名]]→Card_Trait/<枚举>` 同按当前语档取词；官方 `Card_Description/GOF8` en=zh=`[[tide]] 2`，`Card_Trait/tide` zh=潮汐 / en=Tide。
- 改法（只 `BattleDriver.FaceTextFull` 局部拆闸）：`zh = CardText.Zh` 纯玩家渲染语档；`zhDesc = zh && !string.IsNullOrEmpty(c.DescZh)` 只管旧 OCR 中文回退；官方取词按 `zh`；`zhRender = officialHit ? zh : zhDesc`，渲染记号/`RewriteMarks`/FaceBody.field 用 `zhRender`。官方缺键回退旧路仍按 `zhDesc`，与改前同值；不动官方表、`cards_engine.desc/descZh`、规则 `EffectText.Parse`、443 的 `officialHit`/无合成段/BL1/SAU57 逻辑、Tooltip/Badges。

### 3.2 静态复算与验收

静态证据 `_tmp_view/s444_gof8/out/summary_444.json`（md5 `b7f322dd02931418d293bfdd449f9181`）、`face_before_after.tsv`、`empty_descZh_inventory.tsv`、`gof8_markup.txt`；端口 old443 六项聚合与 s443 summary 逐项相等（保真）。

| 域（1129 卡×zh/en） | 改前 old443 | 改后 new444 |
| --- | --- | --- |
| 官方有键正文实例逐字一致 | 2249/2250（zh 1124、en 1125） | **2250/2250（zh 1125、en 1125）** |
| 实际变化实例 | — | **仅 1 个：GOF8 zh**（其余 2257 逐字相同） |
| GOF8 zh / en | zh `Tide 2`；en `Tide 2` | zh `<link=tide>…<b>潮汐</b>…</link> 2` 可见纯文本 **`潮汐 2`**；en 仍 `Tide 2` |
| 官方缺键回落旧 OCR | 14 实例（zh7/en7） | 14/14 old==new 不变（含缺键 8＋官方空串 6） |
| DESCzh 空的 8 张盘点 | GOF8 唯一错语档；ASH61/TL61/两隐藏附魔缺键、BL2/BL26/UM6 官方双列空 | 除 GOF8 zh 外全不变；中文档字体缺失时仍沿既有回退英文列 |
| 443 五项去合成段 | 5 个变化 | 仍 5 个逐字保留；AM72/GOF76/GOF27/BL1 正文/SAU57 不回退 |
| Tooltip links（静态 markup） | distinct66 / 出现4072 | **66 / 4072，零增减**；`tide` zh/en 各24 不变，仅 visible 词本地化 |
| 自建 13 `TRANSFORM_*`／`Z_PROBE_*` 3 夹具 | — | 两语档 old==new 全部不变 |

- **`BattleScene.Run` 主代理最终干净实跑**：rc=1 · **13121 通过 / 1 失败**（`_tmp_view/s444_accept/BattleScene.log`，最终一次 314 s，`compile_err_lines=0`）；比 s443 的 13112/1 恰多 **9 条 ③·c 全过**（GOF8 ZH 可见纯文本/不含可见 Tide/markup 保留 link 与数值 2；GOF8 EN 仍 Tide 2；全池中文含 `[[tide]]` 卡的可见文本全 `潮汐` 无 `Tide`；全池英文对称）。既有 `A1945 ⑤ 英文档全池 1122/1122`、`⑥ 中文档全池 1122/1122`（旧码跳 GOF8 为 1121，现纳入）皆 ✓。唯一失败仍是既有环境前提 `B141_W47_Assert` B1 `DissolveSupported`（16✓/1✗），与本轮无关；其余 443 的 ③·b 16 条保持全✓。
- ⚠️ **重跑稳定性观察（落账 `SHELL-TEST-002`，未修）**：同一最终树 `BattleScene.Run` 先两次在既有用例 `BattleScene.cs:30397`（三选一后 `SimulateChooseDone` → VFX `WarpforgeEffectPlayer.Play/Instantiate` 栈太深）抛 `System.InsufficientExecutionStackException`，154 s/176 s 中途止；第三次 314 s 完整跑完 13121/1。历史旧日志 `_tmp_view/t67_sync/battle4.log` 亦见同类异常字样（旧码/旧测试场景）。本轮改动不触达该 VFX/选牌路径；不把它说成稳定无碍，也不计作 GOF8 功能失败，留观察。

### 3.3 IconSetup 旧断言（只改测试期望）

- `Editor/IconSetup.cs:1930-1937`：旧期望 `title.Contains("盔甲") && title.Contains("Armour")` 钉的是 441 之前的自加英文括注；按原版 `TextTooltipController.GetTraitTooltip` 只取 I2 本地化名、官方 `Card_Trait/armour` zh=盔甲 / en=Armour，改为中文档 `title == "盔甲"` 且无 `Armour`/无 `<sprite>`/无全半角括注。产品 `Tooltip.cs`/`TipText.Trait` 未动。主代理实跑 `IconSetup.Run` rc0，**90 OK，`ICONSETUP 全部通过`**（`_tmp_view/s444_accept/IconSetup.log`）；原 ⑦/⑰ 补印等继续过。

## 四、构建、证据、清理

- 最终 typecheck 运行时 0／编辑器 0；`PlayerBuild.Run` rc0 **Succeeded**（53 s，`_tmp_view/s444_accept/PlayerBuild.log`）；最终 `Assembly-CSharp.dll` 7,306,240 B · 2026-12-26 19:21:49 · md5 **`048efea3e1bf14adf248f73e1bf24478`**（上轮 `e906a000…` 已被取代）。
- 日志/脚本/截图 `_tmp_view/s444_accept/`、`_tmp_view/s444_gof8/`、`_tmp_view/s443_cardtext/`（前轮证据只读复用）；`_tmp_view` 不入库。
- Editor/批处理自动副作用已 `git checkout --` 还原、不入库：`ProjectSettings/GraphicsSettings.asset`、`Resources/Fonts/NotoSerifCJK-Regular SDF.asset`、`Resources/Fonts/Warpforge Trait TextSprites.asset`、`Scenes/DeckEditor.unity`；最终 `git status` 无这些资产、无运行中进程。
- 本会话**未出 APK、未动 `E:/warpforge`、未核销离线任务**。

## 五、账本与下一步

- `外壳复刻账.tsv`：`SHELL-SHOP-001` 更新为「部分修复·代理验收（用户保留反馈）· B2 Phase A(A1–A4)＋Phase B 第一片真实卡包页；Phase B 其余与 Phase C 未施工」；`SHELL-CARDTEXT-004` → 已修·代理验收；`SHELL-TEST-001` → 已修（测试期望，代理验收）；`SHELL-CARDTEXT-003` 证据补 GOF8 由 004 修复后正文官方有键 2250/2250；新增 `SHELL-SHOP-003`（真实已拥有容器 Open 仍硬禁，待 Phase C 修 `BoosterPackOpenWindow` 双 Build 顺序）、`SHELL-TEST-002`（BattleScene 重跑偶发既有栈异常观察）。`SHELL-SHOP-002` 仍开放。
- 下一步优先级建议：① **Phase C 离线交易**（C2 扣款/入库/回滚＋真实容器进 `Inventories.Containers`、修 `BoosterPackOpenWindow` 首次 Build 先扣后退 RollPack 的顺序，使真实 11 容器可从货架正常购买/打开真五槽；同步解 `SHELL-SHOP-003`）；② Phase B 余项：Gold Tab 真页 Flexible（替旧 Daily fixture）、Catalog 真卡面抽屉、真实详情弹窗逐参、样例页清理/标注；③ B3 社交施工；④ 旧账 D4-006 待用户拍板等与 `SHELL-SHOP-002` 图标遮挡修复。模式卡＋卡组编辑仍排在 B 批之后；安卓冒烟未开工。未 commit/push，等用户收尾口令。
