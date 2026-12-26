# C 域（商店 / 经济 / 库存 / 开包）运行时探针设计 · 会话446

> 口径（用户 2026-12-26）：现在只设计/制作只读探针与场景工具，**不急运行验证**；等功能域全部复刻完，再进原版/复刻采**运行期新数据**逐项验。
> 本件描述会话446 新交付的 C 域工具：`ShopProbeMap`（语义键）、`ShopEconomyStateProbe`（经济状态）、`wf_runtime/scenarios/shop/`（未校准模板）。**未实跑 Player/Editor Play/原版**；仅做了静态类型检查与 `wf_runtime_run.py --dry-run` 模板校验，见 §九。

## 〇、一眼结论

| 项 | 状态 |
| --- | --- |
| 复刻语义键 `ShopProbeMap` | 新增 439 个 `shop.*` 键（生产清单、Packs 11 格 / Gold 5 格时）；延迟解析、只读、异常安全、`WF_RUNTIME_DIR` 门控、幂等 |
| 专用经济状态 `ShopEconomyStateProbe` | 新增；写独立 `<WF_RUNTIME_DIR>/domain_state_shop.jsonl`，schema `wf-domain-state-shop/1`；12 个顶层数据段 + `errors` |
| 场景模板 | `scenarios/shop/` 新增 6 份，全部 `calibrated:false`；5 份双端候选（replica 语义键 / oracle 候选选择器）+ 1 份 replica-only（钱包/HUD 跨面） |
| 运行证据 | **0**。本轮没有启动 Unity/Player/游戏；没有生成 `runtime_trace.jsonl` 或 `domain_state_shop.jsonl` 真实样本；不声称任何通过 |
| 覆盖定性 | 仍为「工具已写好、待功能域收口后实跑」；C 域 ✅ 动态覆盖不因本交付增加 |

## 一、交付文件

| 文件 | 行数量级 | 作用 |
| --- | --- | --- |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/ShopProbeMap.cs` | 551 行 | 复刻语义键 → `RuntimeProbeRegistry`；只读节点定位 |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/ShopEconomyStateProbe.cs` | 1433 行 | 独立状态探针；`MonoBehaviour` 类名与文件名一致，自动泵 `~ShopEconomyStateProbe` |
| `Unity/工具/wf_runtime/scenarios/shop/*.json` | 6 份 | 未校准场景模板（见 §七） |
| `Unity/资料/完全复刻/方案/运行时探针分域/Shop_Economy_Probe_设计.md` | 本件 | 设计/字段/边界/缺口 |

没有修改 `ShellRuntimeProbe.cs`、任何 Python 工具、其它 `RuntimeProbes/*`、商店/经济/库存产品代码、账本或状态表。未生成 `.meta`（与其它运行时探针一致，由 Unity 导入时生成）。

## 二、`ShopProbeMap` 语义键表

### 2.1 约定

- 命名空间 `CardPresentation`，静态类 `ShopProbeMap`；`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] Install()` 只在 `WF_RUNTIME_DIR` 非空时调用 `RegisterAll()`；`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 复位安装标记。`RegisterAll()` 幂等（第二次直接返回上次计数）。
- resolver 只走 `Transform.Find` / `GetComponentsInChildren<ImageQuad>` / 公开静态 getter（`WindowsManager.Instance.openWindows`、`ShopWindow.PageOf`、`BoosterInfoPopup.LastOpened`、`BoosterPackOpenWindow.LastOpened`、`TopBar.LastBuilt`）。不缓存 Unity 引用、不调 Show/Open/Close/Buy/Setup、不写任何字段。
- 窗口/格子动态：关窗后对象销毁、离屏格未建、缺图/无价时产品不建对应节点 → resolver 返回 null → 通用底座记 `unresolved` 并写 error 行。这是**真实缺口/预期缺席**，不是探针造替身。
- 九宫格节点（`Highlight`、`Generic Window Red Background Big`、Slider 的 `Background/Image`、`Fill Area/Fill/Image`、`Outline/Image`、`WebShop Button/Highlight/Image`、`VIP.block.shadow` 除外）由 resolver 返回子 `ImageQuad[]`，底座按同 BaseKey 的多 GameObject 输出为 `key`, `key#1`, …（先按 `GetComponentsInChildren` 顺序）。diff 对齐看这些节点集合。
- 注册时的条数只读自产品（探针启用时才执行）：`ShopData.Offers(page).Length`，取不到回落常量 11 / 5 / 3 / 1；Gold 键只在 `ShopData.Pages[1].Builder == GoldInAppOfferCell` 时登记（Player 生产恒真；Editor 旧夹具清单下 Gold 键不注册）。

### 2.2 键表（439 个）

| 组 | 键模式 | 数量 | 解析的真实节点（产品源码出处） | 备注/预期 unresolved |
| --- | --- | ---: | --- | --- |
| 窗壳 | `shop.window.root`、`shop.window.background`、`shop.window.tabbar`、`shop.window.tabs` | 4 | `ShopWindow.transform`；`Content Area/Background`；`Content Area/Tab Buttons`；`.../Buttons` | root 捕获 GameWindow 组件（active/state 等） |
| 左栏页签 | `shop.tab[i].root`、`.highlight`、`.icon`、`.nametag`、`.label`，i=0..4 | 25 | `Content Area/Tab Buttons/Buttons/ShopTabButton_i` 及子 `Highlight`（九宫）、`Icon`、`Text Background`、`Text` | i=4 是隐藏母版 `Booster Packs`，`activeInHierarchy=false`；当前选中页由 `.highlight` 的 active 区分 |
| 页面结构 | `shop.page[p].root`、`.scroll`、`.viewport`、`.content`，p=0..3 | 16 | `ShopTabPage.transform`；`Packs Scroll View`；`.../Viewport`；`.../Content` | 当前页 activeInHierarchy=true；其它页对象隐藏。Packs/Gold 为 Flexible 横向，Items/VIP 为纵向 |
| 页头/计时（样例页） | `shop.page[2].header`、`.timecounter`、`.timecounter.clock`、`.timecounter.time`；`shop.page[3].header`、`.timecounter`、`.timecounter.refreshtext`、`.timecounter.time` | 8 | Items：`daily shop header/TimeCounter/Clock Icon/Icon`、`.../Time`；VIP：`.../TimeCounter/RefreshText`、`.../Time` | 仅非 Flexible 页；`PageShowsTimer=false` 时整块 TimeCounter 被 SetActive(false) 但仍存在。Flexible 页（Packs/Gold）不建 header → 不注册 |
| Packs 滚动条 | `shop.packs.scrollbar` | 1 | `Packs Scroll View/Scrollbar Horizontal` | 产品建完整子树后整颗 `SetActive(false)`（原版 m_IsActive:0）；子 Handle/箭头未逐键注册 |
| Packs 格 | `shop.packs.cell[i].root`、`.wholehit`、`.bg`、`.fg`、`.namebg`、`.name`、`.type`、`.available`、`.price.root`、`.price.btn`、`.price.hit`、`.price.icon`、`.price.text`，i=0..10 | 143 | `Content/BoosterOfferContainer_i`；子 `raycast target`、`background`、`foreground`、`name-bg`、`name-bg/name`、`name-bg/type`、`name-bg/Available Counter`、`name-bg/Price Display Button` → `Generic UI Button` → `Price Display` → `icon`/`text`、`Price Display Button/Hit` | `.available` 仅 `o.AvailableMax>0` 建（生产真实条 0 → unresolved）；`.bg/.fg` 缺图不建；`.price.icon` 仅币种价且小图存在才建（生产 `--` → unresolved）；`.price.btn` 是 `40K_button` 的 ImageQuad（tint/grey）；`.price.hit`/`.wholehit` 只是命中节点（WindowButton 状态见 state probe） |
| Gold 格 | `shop.gold.cell[i].root`、`.wholehit`、`.bg`、`.fg`、`.namebg`、`.title`、`.subtitle`、`.price.root`、`.price.btn`、`.price.hit`、`.price.text`，i=0..4 | 55 | `Content/InAppShopContainer_i`；子 `raycast target`、`background`、`foreground`、`name-bg/name`、`name-bg/subtitle`、`name-bg/Price Display Button/...` | `.title` 对应产品节点 `name`（官方 GoldTier 标题），`.subtitle` 对应 `subtitle`。真钱走文本重载不建 icon → 无 `.price.icon` 键。金包 bg/fg 本地无艺术 ⇒ 产品不建 → 预期 unresolved（缺口） |
| 样例页壳（Items/VIP） | `shop.sample.page[2].root`、`.content`、`.emptywarn`；`shop.sample.page[3].root`、`.content`、`.emptywarn` | 6 | 页根、`.../Content`、`Empty Collection Warning` | `shop.sample.*` 前缀明示 🔶 离线样例；`emptywarn` 恒 SetActive(false) |
| 样例 Catalog 格 | `shop.sample.page[p].cell[i].root`、`.bg`、`.art`、`.artplaceholder`、`.placeholder.name`、`.name`、`.type`、`.available`、`.count`、`.count.text`、`.price.btn`、`.price.icon`、`.price.text`、`.price.hit`；Items p=2 i=0..2，VIP p=3 i=0 | 56 | `CatalogItemShopContainer_i`；子 `background`、`Art`、`ArtPlaceholder`、`PlaceholderName`、`Name`、`Type`、`Available Counter`、`Counter`、`Text (TMP)`、`Generic UI Button`、`Price Icon`、`Button Text`、`Hit` | 走 ItemDrawer 时无 `Art`/`ArtPlaceholder`（两条都 unresolved，缺口）；无价/无小图时 `.price.icon` 不建；`.available` 仅限购>0；BuildCell 无整卡命中钮 |
| VIP 壳（页 3） | `shop.vip.status`、`.yes`、`.icon`、`.timer`、`.timer.icon`、`.timer.text`；`shop.vip.block`、`.input`、`.inputhit`、`.shadow`、`.text`、`.tipicon`、`.tiphit` | 13 | `daily shop header/VIP Status` → `Yes VIP`/`VIP Icon`/`VIP Timer`（`Icon/Icon`、`Timer Text`）；`Packs Scroll View/No VIP` → `Block Input`、`BlockInputHit`、`Shadow drop`、`No VIP`（Label 孩子）、`tooltip trigger`、`Hit` | VIP Status 仅 `IsVip=true` 建、No VIP 仅非 VIP 建 → 两者必有一组 unresolved；生产 `RequiredItemId=""` ⇒ IsVip=true。`Shadow drop` 是九宫根（GameObject），子块未逐键 |
| BoosterInfoPopup | `shop.info.root`、`.shade`、`.closehit`、`.window`、`.window.bg`、`.close`、`.close.face`、`.close.icon`、`.close.hit`、`.art`、`.art.bg`、`.art.fg`、`.text.title`、`.text.category`、`.text.desc`、`.text.cratecounter`、`.guarantee.root`、`.guarantee.bg`、`.guarantee.fill.area`、`.guarantee.fill`、`.guarantee.fill.image`、`.guarantee.end`、`.guarantee.counter`、`.guarantee.outline`、`.guarantee.tooltip.root`、`.guarantee.tooltip.icon`、`.guarantee.tooltip.hit`、`.buyrow`、`.price.root`、`.price.btn`、`.price.text`、`.price.hit`、`.webshop.root`、`.webshop.glow`、`.webshop.bg`、`.webshop.icon`、`.webshop.text`、`.webshop.hit` | 38 | 逐条来自 `BoosterInfoPopup.Build/BuildTexts/BuildGuaranteeBar/BuildButtons`；根 `Booster Info Popup`；`window/Artwork/background/Image`、`Artwork/foreground/Image`；`window/Text/Title`、`Category`、`Descripton`（产品拼写）、`CrateCounter`；`Booster pack guarantee Slider/...`；`Purchase buttons/Price Display/...`、`WebShop Button/...` | `.art.bg` 上绑 Blink tint；`.art.fg` 仅真实条且 Art 取到图；真实条 0/30 ⇒ `.guarantee.fill.image` 与 `.guarantee.end` 不建 → 预期 unresolved；`.guarantee.fill` 是 Transform（宽=SliderFillW），始终在 |
| BoosterPackOpenWindow | `shop.open.root`、`.bg`、`.anchor`、`.cards`、`.discover.root`、`.discover.text`、`.close.root`、`.close.text`、`.close.collider`；`shop.open.slot[i].root`、`.content`、`.back.container`、`.back.sdf`、`.back.cardback`、`.face`、`.up`、`.new`、`.ban`、`.hit`，i=0..4 | 59 | 根 `Booster Pack Open Window`；`Booster pack Background`；`Booster Animation Parent/Cards/CardInBoosterPack UI (i+1)`；`Content/Cardback Container/Cardback Shadow SDF`、`Cardback`、`Content/2DCard`、`Card Ready for level up`、`New Card Badge`、`Ban Icon`；槽位 `Hit`；`Tap to discover/Text`、`Tap to close/Text`、`Tap to close/Collider` | `.up/.new/.ban` 默认 inactive；`.face` 只是 2DCard 容器节点（CardView 子树不注册）；`.back.cardback` 每槽独立 ImageQuad（tint/alpha 等由底座采样） |
| 顶栏 HUD（可选） | `shop.hud.root`；`shop.hud.currency.<gold/crystals/blackStones/gachaTickets/raidMedals/campaignPoints/energy>.qty`、`.icon` | 15 | `TopBar.LastBuilt.Root`（`Upper bar`）→ `Resources Bar`；`Parts.Counters[]` 按 `Spec.Currency` 找 `Label`；图标 `Resource Counter Item/Icon/Image` | 仅表达当前**已建出**的计数件。顶栏被 `MainMenuRuntime.ShouldShow` 隐藏的币种 / 无图标币种 → unresolved 属预期，以 state probe `ui_hud.counters` 为准。与 `MainMenuProbeMap` 的 `d1.topbar.*` 互不依赖、不改其文件 |

合计：4 + 25 + 16 + 8 + 1 + 143 + 55 + 6 + 56 + 13 + 38 + 59 + 15 = **439**（Player 生产清单、`ShopData.Offers` 返回 11/5/3/1 时）。若在 Editor 旧夹具清单（页 1 非 Gold）注册，Gold 55 个不登记 → 384。

### 2.3 通用快照读不到、必须由 `ShopEconomyStateProbe` 补的字段

- `WindowButton.Interactable / SoftDisabled / GrayedForTest / Hovered / Pressed`：产品自定义属性，底座 `CaptureNode` 只认 TMP/Label/Image/ImageQuad/RawImage/CanvasGroup/Selectable/Renderer/GameWindow。因此价钮「硬禁 / 软灰」不能只看 `shop.packs.cell[i].price.hit` 是否存在；看 state probe `ui_shop.pages[].cells[].price_button{}` 与 `.price_btn_grey`。
- 卡面（CardView）内部文字/贴图、3D 包体动画参数、粒子/音频 cue：不在通用 DOM 快照；state probe 提供 `ui_open_window` 标量与 `cards[]`，逐帧时序另见 §八。
- 红点 / Toast / 真实滚动惯性曲线：本域未接或归别的域；state probe 只给 `scroll.offset/velocity/dragging` 的采样点。

## 三、`ShopEconomyStateProbe` 专用状态探针

### 3.1 协议与生命周期

- **门控**：仅 `WF_RUNTIME_DIR` 非空才 `Install()`：建 `~ShopEconomyStateProbe`（`DontDestroyOnLoad`），以 UTF-8 无 BOM、LF、覆盖方式打开 `<WF_RUNTIME_DIR>/domain_state_shop.jsonl`。未设置环境变量 ⇒ 不建对象、不开文件、零每帧开销（与 `ShellRuntimeProbe` 同一门）。
- `WF_SHOP_STATE_INTERVAL_MS`：可选；周期采样毫秒，默认 `1000`；`0` = 不做周期采样，只在 marker/snapshot/stop/quit 写。非法/负值回落默认。周期行 `why="periodic"`；首帧 `why="boot"`；退出 `why="quit"`。
- **控制**：只读 `<WF_RUNTIME_DIR>/control.jsonl`（与底座共读同一文件，各自维护偏移；支持截断复位、CRLF、行硬上限 1 MiB）。不新增/不改通用控制命令：
  - `{"cmd":"marker","name":N}` → 立即写一行 `why="marker", marker=N, ctl_seq=seq`
  - `{"cmd":"snapshot","name":N}` → 立即写一行 `why="snapshot", marker=N, ctl_seq=seq`
  - `{"cmd":"stop"}` → 写 `why="stop"` 后停写；`watch_begin/watch_end/ping` 忽略（归底座）。
  - 坏控制行写 `{kind:"error", where:"control_parse", ...}`；不抛进游戏。
- **错误隔离**：12 个数据段各自 `try/catch`；失败段写 `null`，`errors[]` 追加 `{section,type,msg}`，`error_count` 同步；整行组装失败写 `kind:"error"` 行。异常不外抛。全段成功时 `errors=[]`、`error_count=0`。
- **只读**：不调用 `Wallet.Grant/Save`、`OfflineShopLedger.TryBuyBooster`、`BoosterInfoPopup.Buy`、`ShopTabPage.Buy/ClickOfferPrice/OpenOwnedOffer/OpenBoosterPack`、`BoosterOpenOwned.TryOpen*`、`Inventory.Add/Save/Delete`、`ShopData.Buy/ResetForTest`、任何 `*ForTest` 复位。涉及的公开读口及其惰性副作用见文件头注释（等价于任意 UI 读一次）。
- **盘上读数**用 `File.ReadAllText` + `JsonUtility.FromJson` 读原始 DTO（`_v` 信封由 JsonUtility 忽略），**不经** `SaveCenter.GetRaw/Get`（坏档时它们可能隔离/迁移/出声）；读失败写 `read_error/parse_error`。

### 3.2 一行 state 的顶层字段

| 字段 | 含义 |
| --- | --- |
| `schema` | 固定 `wf-domain-state-shop/1` |
| `kind` | `state`（错误行 `error`） |
| `seq` | 本探针每条输出行（含 error 行）单调递增序号 |
| `why` | `boot` / `periodic` / `marker` / `snapshot` / `stop` / `quit` |
| `marker` | 触发本行的 marker/snapshot 名；定时行为 `null` |
| `ctl_seq` | 控制行里的 `seq`；定时/退出 `-1` |
| `t_ms` | `Time.realtimeSinceStartup*1000`（进程单调墙钟，毫秒） |
| `app_time_s` | `Time.time`（受 timeScale 影响） |
| `frame` | `Time.frameCount` |
| `utc` / `utc_ms` | 墙钟 UTC ISO-8601 / Unix 毫秒 |
| `probe` / `unity` / `is_editor` / `interval_ms` | 探针版本 `ShopEconomyStateProbe/1`、Unity 版本、是否 Editor、生效周期 |
| `error_count` / `errors[]` | 本行失败段数量；每项 `{section,type,msg}` |
| `wallet` `shop_pages` `shop_vip` `shop_price_book` `ledger` `inventory` `counters` `ui_windows` `ui_shop` `ui_hud` `ui_info_popup` `ui_open_window` | 12 个数据段；失败为 `null` |

错误行：`{schema, kind:"error", seq, where, type, msg, t_ms, frame, utc_ms}`。

### 3.3 各段字段与语义/来源

#### `wallet`（真实 `Wallet` + 顶栏规划 + 商店价键 + 盘上 `_ours_Wallet`）

| 字段 | 语义 / 来源 |
| --- | --- |
| `start_amount` / `save_key` / `rules` | `Wallet.StartAmount`(2000) / `Wallet.SaveKey`(`_ours_Wallet`) / 说明文字 |
| `topbar_specs[]` | `MainMenuRuntime.CounterSpecs` 逐项：`order, currency, currency_name, icon, wallet_key, default_visible, max_amount, should_show, owned_via_topbar(=MainMenuRuntime.OwnedOf), counter_text(=CounterText(owned,max)), wallet_amount_at_topbar_key(=key==null?null:Wallet.Of(key))` |
| `energy_spec` | `MainMenuRuntime.EnergySpec`：同上字段 + `listed_in_resources_bar`(= EnergyInResourcesBar，默认 false)；`wallet_key=null` |
| `shop_price_keys[]` | 对 `GameCurrency` 十值（gold 0 / crystals 10 / blackStones 20 / realMoney 30 / free 40 / unavailable 50 / raidMedals 60 / gachaTickets 70 / campaignPoints 71 / energy 72）：`currency, currency_name, wallet_currency, shop_wallet_key(=ShopPriceRules.WalletKeyOf), shop_amount_for_key, topbar_listed, topbar_wallet_key, topbar_owned, topbar_displays_zero_when_unlisted, alignment` |
| `memory_raw` | `Wallet.Gold` 内存记账快照：`booked_key_count`、`booked[{key,amount}]`（按 key 序数排序）。只含有记账的键；未记账键不在内、`Of` 返回 2000 |
| `candidate_keys[]` | 候选键并集（顶栏表非空键 ∪ 商店价键 ∪ 遗留 `gold`）：`key, amount(=Wallet.Of), booked_in_memory, is_unbooked_default, used_by_topbar_specs, used_by_shop_price_rules, orphan_card_sell_key` |
| `disk` | `SaveCenter.PathOf("_ours_Wallet")` 原文件：`path, exists, bytes, read_ok, read_error, parsed, v, parse_error, row_count, rows[{key,amount}]` |
| `memory_vs_disk` | `consistent, disk_absent, in_memory_not_on_disk[], on_disk_not_in_memory[], amount_mismatch_keys[]`。内存记账键必须在盘上同值；盘多出的键单独列；盘缺失时内存有记账 → `in_memory_not_on_disk` 全列、`consistent=false` |

#### `shop_pages`（真实 `ShopData`）

- 顶层：`pages_count, legacy_fixture_pages(=ShopStorefrontManifest.LegacyFixturePagesForTest), gold_page_mounted, summary{total_offers, currency_priced, free, real_money_unknown, real_money_priced, unavailable, other_status, purchasable_offline, owned_positive, sold_out, real_container_offers, real_gold_offers, with_grants, trade_blocked}`。
- `pages[]`：`index, stable_id, key, label, prefab, tab, term, term_text, icon, kind, builder, flexible, enabled, timer_as_text, source, note, is_real_shelf_page, offers_count, offers[], summary{offers_count, currency_priced, free, real_money_unknown, real_money_priced, unavailable, other_status, purchasable_offline, owned_positive, sold_out, trade_blocked}`。
- `offers[]` 每项：
  - 身份/来源：`index, name, type, kind, source, name_source, type_source, rarity, strike_through, timed, new_discount, grants_count`。
  - 数量：`owned(=ShopData.OwnedOf), available(=AvailableOf), available_max(=o.AvailableMax), available_state_raw(=o.Available), sold_out(=ShopData.SoldOut)`。
  - `price{}`：`currency, currency_name, amount, iap_localized_price, source, status, plain_text(=ShopPriceRules.PlainText), text(=ShopPriceRules.Text(price,o.StrikeThrough)), is_real_money, has_iap_price, purchasable_offline(=IsPurchasable), can_afford(=CanAfford：普通币种 Wallet.Of(ShopPriceRules.WalletKeyOf)>=Amount；free=true；真钱/unavailable=false), has_icon_slot_by_rule, icon_art(=IconArtFor), wallet_key_for_currency(=WalletKeyOf)`。`status` ∈ `CurrencyPriced/Free/RealMoneyUnknown/RealMoneyPriced/Unavailable`。
  - 溯源/闸：`container_id, is_real_container_offer, is_real_gold_offer, gold_tier, gold_amount, trade_block_reason, price_evidence, background_art, art, background_source, art_source, description_term, item_id, item_id_reason, container_army, container_type_code, container_name_key, legendary_id, preview_sprite, container_src, name_evidence, type_evidence, slot_ids[]`。
- 判读：生产 Packs 11 件预期 `status=Unavailable`、`plain_text="--"`、`purchasable_offline=false`、`can_afford=false`、`source=OriginalContainerDerived`、`price.source=OfflineUnavailable`、`trade_block_reason` 非空、`owned` 来自 `Inventories.Containers`；Gold 5 件 `RealMoneyUnknown`（真钱无本地 IAP 串）、`source=OriginalTermDerived`、`kind=InAppRM`；Items/VIP 样例为 `OfflineFixtureSimulated`（金额/币种等均为 🔶 自编，不宣称原版）。

#### `shop_vip`

`is_vip(=ShopData.IsVip), can_purchase_formula(=ShopData.CanPurchase()), required_item_id, vip_expires_known(=VipExpiresAt.HasValue), vip_page_index(=ShopTabPage.VipPage=3), vip_status_items_source`。生产 `required_item_id=""` ⇒ 公式 true；无真实资格/到期输入，不编造。

#### `shop_price_book`

- `price_book{production_verified_count, synthetic_count_for_test}`（`OfflineBoosterPriceBook`；生产 0/0）。
- `tables{booster_tables_loaded, container_count, droptable_count, load_error, expected_containers(11), expected_droptables(34), expected_slots(5)}`。
- `guarantee{threshold(=30), counter_storage_supported=false, real_counter_fn_at_zero("0/30"), last_popup_shown_counter, last_popup_slider_fill_w, note}`：静态核对产品只有 `BoosterInfoPopup.GuaranteeThreshold` 与展示函数；**未找到卡包保底计数的内存/落盘字段**（`GachaEventWindow.CratesSinceLastLegendary` 属 Gacha 活动本地 mock，不是商店卡包），故如实 `false/null`，不推断、不写入。

#### `ledger`（`OfflineShopLedger`）

`success_count, failure_count, rollback_incomplete_count, last_outcome{has_outcome, success, failure(ShopTradeFailure 名), reason, container_id, currency, currency_name, price_amount, price_evidence, wallet_key, wallet_before, wallet_after, owned_before, owned_after, wallet_debited, rolled_back, rollback_incomplete, persisted}`。均公开只读；`last_outcome` 只反映最近一次尝试，失败原因全文含是否退款/回滚确认。

#### `inventory`（真实 `Inventories` + 盘上原文件）

- 文件门/路径：`inventory_store_on, save_center_store_on, inventory_override_dir, save_center_override_root, inventory_last_store_path, inventory_last_store_error, containers_save_name("containers"), droptables_save_name("droptables"), ensure_loaded_ok, ensure_load_error`。
- `containers`：`kind, store_name, entry_count, nonzero_count, total_units, rows[{id, amount, nonzero}], owned[{id, amount}], disk{legacy{...}, central{...}}`。`rows` 列出 `Inventories.Containers` 全部 id（来自 `BoosterTables.Containers` 的 11 个真实容器，含 0 数量）；`owned` 仅正数。这是「已拥有容器列表」的唯一口径（`ShopData.OwnedOf` 对真实条走 `BoosterOpenOwned.OwnedCount`）。
- `droptables`：同结构，`Inventories.DropTables` 全部 34 个未展开掉落表；`owned` 正数列表。
- `shop_fixture`：`Inventories.Shop`（旧 fixture 拥有数 + 限购余数寄存在 `extra`）：同结构；盘上行含 `extra,has_extra`。与 Containers 是两份账，不混。
- `altarts`：`AlternateArtInventory` 内存快照（含 `rows`）；是否播种取决于收藏入口是否走过（不主动播种）。
- `wildcards`：`WildcardInventory` 内存快照（条目表，数量正本另在 CardProgress）。
- `cards_summary`：`CardInventory`（全解锁播种）只给 `entry_count, nonzero_count, total_units`，不逐卡铺行（每行上千条会拖累采样）。
- `owned_counts[]`：按 `BoosterTables.Containers` 每行 `{id, owned, slots}`（`BoosterOpenOwned.OwnedCount` 口径，与 UI Open(n) 一致）。
- `inventory_manager_raw`：`raw_inventory_count(=RawInventory.Count), finished_unpack, pending_expiry_count, virtual_currencies_count`（复刻未走 PlayFab 解包时预期 0/false/0/-1 或 0，仅作健康读数）。
- `disk.legacy` = `InventoryStore.StorePath(name)`（`WarpforgeInventory/<name>.json`，无 `_v`）；`disk.central` = `SaveCenter.PathOf("_ours_Inventory."+name)`（带 `_v` 信封）。每个文件对象：`path, exists, bytes, read_ok, read_error, parsed, v, version, parse_error, row_count, rows[{k,amount,extra,has_extra}], mismatches[{id,memory,disk,in_memory,on_disk}], memory_vs_disk_consistent`。内存非零键与盘上任一文件不一致都列 `mismatches`；两文件均不存在且内存全 0 → `consistent=true`（首次运行正常）。

#### `counters`（购买回执/拒绝/开包统计，进程级单调累计；对拍取 marker 前后差）

- `shop_actions{purchase_failed_calls, last_purchase_fail_result, last_purchase_fail_page, last_purchase_fail_index, sold_out_refusals, last_sold_out_page, last_sold_out_index, owned_refusals, last_owned_page, last_owned_index, afford_refusals, last_afford_page, last_afford_index, owned_opens, last_owned_open_page, last_owned_open_index, price_refusals, last_price_refused_page, last_price_refused_index, trade_refusals, last_trade_refused_page, last_trade_refused_index, real_container_opens, real_open_refusals, offer_missing_art_warnings, gold_info_requests, last_gold_info_page, last_gold_info_index, last_waiting_popup_present, last_waiting_popup_had_no_button}`（均 `ShopTabPage` 公开静态 getter）。
- `booster_open_owned{unmapped_note_count, rollback_save_fail_count}`（`BoosterOpenOwned`；后者 >0 表示回滚落盘也失败、内存盘不一致风险）。
- `note`。

#### `ui_windows`

`manager_present, open_windows[{name,class,state,active_self,active_in_hierarchy,is_open}], current_window, popup_window, base_menu`（`WindowsManager.Instance`；可能含 `enumeration_error` 字符串字段，若枚举中出现异常）。

#### `ui_shop`（运行中已打开商店窗；未开则仅 `found=false`）

- `found, active_self, active_in_hierarchy, class, current_tab, tabs_initialized`。
- `tab_buttons{present, current_type, current_visual_index, options_count, master_prefab_present, master_prefab_active_self}`。
- `tabs[]{index, present, class, go_name, active_self, active_in_hierarchy, tab_type}`。
- `pages[]{index, go_name, active_self, active_in_hierarchy, tab_type, is_flexible_page, is_real_offer_page, is_real_gold_page, offer_cells, gold_cells, drawer_cells, fallback_cells, no_art_offers_count, vip_status_shown, vip_block_shown, last_auto_opened_offer, scroll{present, offset, min_offset, max_offset, view_size, vertical, velocity, dragging, elastic, locked, focus_animating}, cells[]}`。
- `cells[]` 只列当前 Content 下真实存在的子格（离屏未建不在内），按 `node_name` 前缀区分：
  - `kind="packs"`：`index, node_name, active_self, active_in_hierarchy, name_text, type_text, price_text, ready_text(=Available Counter 或 null), icon_present, bg_present, fg_present, price_btn_grey(=ImageQuad.Grey), price_btn_tint_alpha, price_button{...}, whole_button{...}`。
  - `kind="gold"`：`index, node_name, active_*, title_text, subtitle_text, price_text, icon_present(false), bg_present, fg_present, price_btn_grey, price_btn_tint_alpha, price_button{...}, whole_button{...}`。
  - `kind="catalog_sample"`：`index, node_name, active_*, name_text, type_text, count_text, ready_text, price_text, icon_present, bg_present, art_present, art_placeholder_present, price_btn_grey, price_btn_tint_alpha, price_button{...}, whole_button(null)`。
- 按钮对象 `{present, interactable(=WindowButton.Interactable), soft_disabled(=SoftDisabled), grayed(=GrayedForTest), hovered, pressed}`；缺失 `present=false`。这是判断「价钮硬禁 + 软灰材质」的动态依据（配合 map 的 `price.btn` ImageQuad `grey`/`tint`）。

#### `ui_hud`（`TopBar.LastBuilt` 实际建出的资源条）

`built, energy_in_resources_bar, root_name, root_active_in_hierarchy, resources_bar_present, resources_bar_active_self, counters[{order, currency, currency_name, icon, wallet_key, shown, value, target, from, t, animating, label_text(=Label.Text), label_active_in_hierarchy, label_active_self}]`。`shown` 是顶栏当前文字（含 `/max`），`value` 可能是滚动补间中间值、`target` 是终值；静态读数应取 `animating=false` 的行或结合 `label_text`。未建 → 仅 `built=false`。

#### `ui_info_popup`（`BoosterInfoPopup`）

`alive, active_self, active_in_hierarchy, is_open, page, index, shown_title, shown_category, shown_price, shown_counter, slider_fill_w, buy_calls(=BuyCallsForTest), missing_art_count, tip_hovers, loading_private(反射 _loading bool，读不到 null), buy_button{...}, host_present`。

#### `ui_open_window`（`BoosterPackOpenWindow`）

- 标量：`alive, active_self, active_in_hierarchy, is_open, page, index, army, opened_from_real_container, opened_container_id, opened_seed, open_failure_reason, cards_left, time_alive, helper_hidden, window_open_done, protection_delay, quick_opens, open_anim_starts, open_timeline_requested, open_t, played_fx_count, missing_art_count, visual_item_present, visual_item_prefab`。
- `background{present, tint[4]}`（`BgQuad.Tint`：普通白 / 有传奇的底色）。
- `discover{present, active_self, active_in_hierarchy, label_text}`；`close{present, active_self, active_in_hierarchy, label_text, collider_present}`；`close_surface_button{...}`。
- `cards[]{slot, card_present, id, name, rarity, rarity_int(=RarityInt), type, faction}`（真实摇出的牌；`cards_left` 初值=张数）。
- `slots[]{slot, state(0..5), state_name(None/Back/Ready/Opening/Shaking/Open), opened, slot_node_present, content_node_present, local_scale[3], local_position[3], back_container_active, back_cardback_active, back_sdf_active, face_active, up_badge_active, new_badge_active, ban_icon_active, hit_button{...}}`。

## 四、钱包键一致性检查建议（探针只读列出对照，不改产品）

### 4.1 静态核到的键表（待运行期用 `wallet.shop_price_keys[]` / `ui_hud.counters[]` 证实或证伪）

| GameCurrency | code | 顶栏 `CounterSpecs.WalletKey`（`OwnedOf` 读它；null ⇒ 显示 0） | `ShopPriceRules.WalletKeyOf`（`CanAfford` / 账本扣退款用） | alignment 预期 | 风险 |
| --- | ---: | --- | --- | --- | --- |
| gold | 0 | `40k_topmarquee_currency_gold` | `40k_topmarquee_currency_gold` | `same_key` | 一致 |
| crystals | 10 | `40k_general_icon_currency_crystal` | `40k_general_icon_currency_crystal` | `same_key` | 一致 |
| blackStones | 20 | null | `40k_general_icon_currency_blackstone` | `shop_key_not_read_by_topbar` | 顶栏恒 0；商店按未记账默认 2000 判可购/扣款，扣另一把键顶栏不变 |
| gachaTickets | 70 | null | `40K_icon_ticket_bundle` | `shop_key_not_read_by_topbar` | 同上 |
| energy | 72 | null（`EnergySpec`，且 `EnergyInResourcesBar=false` 不显示） | `shop_currency_sim_energy` | `shop_key_not_read_by_topbar` | 同上；顶栏本来就隐藏 |
| raidMedals | 60 | null | `shop_currency_sim_raidMedals` | `shop_key_not_read_by_topbar` | 同上 |
| campaignPoints | 71 | `40K_genearl_icon_Campaign_points_big`（max 2000） | `40K_genearl_icon_Campaign_points_big` | `same_key` | 一致 |
| realMoney / free / unavailable | 30 / 40 / 50 | —（非钱包币种） | null | `not_a_wallet_currency` | 不适用；离线真钱硬禁 |
| （孤儿/遗留键） | — | 顶栏不读 `gold` | `ShopPriceRules` 不产出 `gold` | — | `CardDetailPopup.SellSpareCards` 写 `Wallet.Grant("gold", …)`；顶栏读 `40k_topmarquee_currency_gold` ⇒ 卖副本金币不入顶栏。state probe：`wallet.candidate_keys[] orphan_card_sell_key=true` |

### 4.2 动态检查怎么读（工具只列，不裁决/不修）

1. **同刻对照**：在 `marker`（如 `wallet_hud_in_shop`）后读同一行 state：`wallet.topbar_specs[]` 计划值、`ui_hud.counters[]` 实际显示文本/`value`/`target`、`wallet.shop_price_keys[].shop_amount_for_key` 与 `topbar_owned`。正常应满足同一币种三处一致。
2. **购买/扣款前后**：对每个可付币种（若未来有带证据报价走 `OfflineShopLedger`，或 Editor 合成夹具由测试接缝注入），比较 marker 前后 `wallet.memory_raw.booked`、`wallet.disk.rows`、`inventory.containers`、`ui_hud.counters[].shown`。若 `price.wallet_key_for_currency` 与 `topbar_wallet_key` 不同，预期出现「账本扣款成功但顶栏数字不变」——由 `wallet.shop_price_keys[].alignment` + 前后读数直接证明，不靠推断。
3. **卖副本/发奖入账**：`wallet.memory_raw.booked` 出现 `gold` 或其它键而 `ui_hud.counters` 不变 ⇒ 分层账实锤；`orphan_card_sell_key` 与 `on_disk_not_in_memory` 等字段留痕。
4. **盘/内存一致**：`wallet.memory_vs_disk`、`inventory.*.disk.*.mismatches` 给写入持久化健康度；失败类回滚用 `ledger.last_outcome.rolled_back/rollback_incomplete` + 前后快照佐证。
5. **建议**（仅建议，未施工）：先在静态层由主代理决定是否把顶栏 `CounterSpecs` 的黑石/票券键与 `ShopPriceRules` 对齐（或统一走一个读口），卖卡键统一；在未修前，动态报告只记录为「已知键分歧（探针实测）」。探针不改产品、不把不一致静默忽略。

## 五、开包 / 购买状态机需要哪些字段

> 复刻真实交易目前仅 `OfflineShopLedger.TryBuyBooster`（🔶 自设计：先扣钱包→回读→入 Containers→落盘回读；失败补偿）；生产报价表为空 ⇒ 正常生产 Packs 只能观察到「硬禁 `--`」；带证据报价路径需隔离夹具/未来真实数据。

### 5.1 虚拟币购买（`OfflineShopLedger.TryBuyBooster`）

| 阶段 | 产品判断 | 探针要采的字段 |
| --- | --- | --- |
| S0 前置/空闲 | 报价 `OfflineBoosterPriceBook.TryGetTradablePrice`、容器 5 槽校验、`SaveCenter/InventoryStore.StoreOn` | `shop_price_book.price_book.*`、`shop_pages.pages[0].offers[i].price.* / trade_block_reason / price_evidence`、`inventory.inventory_store_on/save_center_store_on` |
| S1 前置拒绝 | `PriceUnavailable / UnknownContainer / UnsupportedCurrency / PersistenceUnavailable / InsufficientFunds` | 前后行 `ledger.failure_count`、`ledger.last_outcome.failure/reason`、`counters.shop_actions`（`trade_refusals/afford_refusals` 等）、钱包/库存无差 |
| S2 扣款 | `Wallet.Grant(key,-Amount)` 后 `SaveCenter.LastWriteOk` + 盘回读 | `ledger.last_outcome.wallet_key/wallet_before/wallet_after/wallet_debited`、`wallet.memory_raw`、`wallet.disk.rows`、`wallet.memory_vs_disk` |
| S3 扣款失败回滚 | `WalletWriteFailed`；退币 `+Amount`，确认内存与盘 | `last_outcome.rolled_back / rollback_incomplete / failure=WalletWriteFailed`、`ledger.rollback_incomplete_count`、`wallet.*`、`inventory.containers` 未变 |
| S4 入库 | `Inventories.Containers.Add(+1)` → `SaveContainers` → 回读 | `ledger.last_outcome.owned_before/owned_after/persisted`、`inventory.containers.memory/disk.legacy/central/mismatches`、`inventory.owned_counts[]` |
| S5 入库失败回滚 | `ContainerWriteFailed`；撤库存 + 若已扣款则退款 | `last_outcome.rolled_back / rollback_incomplete / failure=ContainerWriteFailed`、`ledger.rollback_incomplete_count`、`wallet.*`、`inventory.containers.*` |
| S6 成功 | `Success=true, Persisted=true, SuccessCount++` | `ledger.success_count`、`last_outcome.*`、`ui_shop` 货架刷新后的 `price_text`（真实条购买成功产品不自动开包，文档记录该路径差异：原版 `ShopContainer.OnAfterPurchase → OpenContainer`，复刻为 `Open(n)` 等玩家点） |

注：购买在单次同步调用内完成，外部真鼠标 marker 只能看到调用前/后；函数内部中间态（例如已扣款尚未写库存）无只读采样点，需产品已有回执字段或未来故障注入工具补充，探针不注入。

### 5.2 已拥有卡包打开（`BoosterPackOpenWindow.ShowOwnedContainer → Build → BoosterOpenOwned.TryTakeOwnedCards`）

| 阶段 | 产品判断 | 探针要采的字段 |
| --- | --- | --- |
| O0 选择 | `ShopData.OwnedOf(page,idx)>0`；`PriceTextOf`=`Open (n)`；`PriceButtonBlocked=false` | `ui_shop.pages[].cells[].price_text/ready/price_button.interactable/soft_disabled/grayed`；`shop_pages.pages[0].offers[i].owned`；`inventory.containers.rows/owned` |
| O1 摇牌+扣减 | `TryRollOwned` → `TryConsumeOwned`（Containers −1、落盘）；失败回滚；`RollbackSaveFailCount` | `counters.booster_open_owned.rollback_save_fail_count`；`inventory.containers.*`；`inventory.containers.disk.*.mismatches`；`ui_open_window.open_failure_reason`；`counters.shop_actions.real_open_refusals/real_container_opens` |
| O2 窗口建立 | `Build`：`OpenedFromRealContainer=true, OpenedContainerId, OpenedSeed, Cards[], CardsLeft, ProtectionDelay, BgQuad.Tint` | `ui_open_window.alive/opened_from_real_container/opened_container_id/opened_seed/cards[]/cards_left/background.tint/protection_delay`；`ui_windows.open_windows[]` 出现 `BoosterPackOpenWindow` |
| O3 入场/提示 | `WindowOpenDone, TimeAlive, HelperHidden, OpenAnimStarts, OpenT` | `ui_open_window.window_open_done/helper_hidden/time_alive/open_anim_starts/open_t/played_fx_count`；槽位 `local_scale/local_position`；`ui_shop.pages[0].cells[]` 刷新（n−1） |
| O4 揭示/翻牌 | `CardStates[i]: Back→Ready→Opening→Shaking?→Open`，`Opened[i]`，`CardsLeft` | `ui_open_window.slots[].state/state_name/opened/back_*_active/face_active/up_badge_active/new_badge_active/ban_icon_active`；`quick_opens`（仅测试 API，原版无入口） |
| O5 完成/关闭 | 五张 Open，出现 `Tap to close`/`Collider`；关闭后货架刷新 | `ui_open_window.close.root.active*/close.collider_present/close_surface_button`；`discover.active*`；`ui_windows` 不再列该窗；`ui_shop` 格价签 `Open (n−1)` 或 `--` |
| O6 经济缺口 | 真实开包只扣 Containers + 展示 5 张；未观察到加卡/副本/保底计数增加 | `inventory.cards_summary` 前后、`shop_price_book.guarantee.counter_storage_supported=false`；`inventory.containers` 仅 −1；不推断「已发卡」 |

### 5.3 详情窗购买（`BoosterInfoPopup.Buy`）

| 状态 | 探针字段 |
| --- | --- |
| 打开/展示 | `ui_info_popup.alive/shown_title/category/price/counter/slider_fill_w/missing_art_count`；`ui_windows.popup_window`；map `shop.info.*` |
| 硬禁按钮 | `ui_info_popup.buy_button.interactable=false, soft_disabled=true, grayed=true`；`counters.shop_actions.price_refusals/trade_refusals`；`buy_calls` 是否增加（真鼠标点硬禁命中通常不派发；校准后以实测为准） |
| 加载防重入 | `ui_info_popup.loading_private`（反射 `_loading`）、`buy_calls`、`buy_button.soft_disabled` |
| 失败结算 | `counters.shop_actions.purchase_failed_calls/last_purchase_fail_result`；`ledger.last_outcome.failure/rolled_back/rollback_incomplete`；`ui_shop` 格价签不变 |
| 成功（未来带证据价） | `ledger.last_outcome.success/persisted`、`shop_pages` owned 变化、`ui_info_popup` 仅 Refresh 不关窗（`alive=true`、`buy_button` 状态复位）——产品未接真实成功路径前只列字段 |

## 六、原版 L3 / L4 边界

| 层 | C 域可得性 |
| --- | --- |
| L0 静态 | 原版 prefab/反编译/官方词条已由 C 调查报告成账；给出本探针节点名与结构依据 |
| L1 复刻 Editor 断言 | 已有大量旧自检（本次未跑）；不算运行期证据 |
| L2 复刻 Player | 本工具链（map + state + 模板）为以后 L2 准备；**本轮 0 实跑**。以后可采：Packs/Gold/样例壳稳定快照、弹窗、开包窗、隔离档状态机前后钱包/库存/回执 |
| L3 原版离线运行 | 离线 PC 客户端是重度 mod 化原版：假服务端 `shop_offers.json` 自造 26 容器/13 offer/88 掉落表、`priceGold=0` 免费、`PurchaseItem` 免费分支、`_roll_with_pity` 自设计保底、开包 `BoosterNoInventoryProbe` 跳入库；真实店表/价格/限购/折扣/倒计时/SKU/VIP 资格/钱包/库存不可得。因此原版离线只可作**结构/控件表现观察（L3，注明 mod）**；模板里的 oracle 候选 path/name 全部未校准，可能 no_match 或命中 mod 自造节点。 |
| L4 双端动态对拍 | C 域可诚实 L4 的面很少：被离线 mod 改写的商店页整体不能当 vanilla golden；交易/钱包/库存/保底数值永不可 L4。以后如原版侧某个未改子控件稳定可采，可做局部 L4；否则「复刻 L2 + 复刻自设计规范 + 静态 L0」并明确标缺（参照用户「只有服务器相关许可自己设计」，离线账本已标 🔶） |

## 七、场景清单（`Unity/工具/wf_runtime/scenarios/shop/`，全部 `calibrated:false`，坐标占位 `[0,0]`）

| 文件 | 步骤数 | 快照（replica 键数 / oracle 候选数） | 目的与状态探针用法 |
| --- | ---: | --- | --- |
| `shop.packs.open_scroll.json` | 13 | `packs_open_first_screen`（124/124）、`packs_scrolled_end`（60/60） | 开商店默认 Packs 首屏（页签高亮/结构/首屏 cell0..7 全要素含 name/type/价钮/icon/art）→ 真拖拽横滚到最右 → 末屏 cell4..10。markers：`packs_open`→`packs_scrolled_end`→`packs_scroll_done`；state 看 `ui_shop.pages[0].scroll.offset` 变化、cells 重建、钱包/库存不变 |
| `shop.offer.popup_price_disabled.json` | 18 | `pack_price_btn_before_popup`（9/9）、`offer_popup_stable`（38/38）、`offer_popup_after_price_click`（38/38） | 点第一格整卡 → BoosterInfoPopup 真实条全量（bg/fg/counter/guarantee/price/button/WebShop）→ 点灰价钮 → 再拍对比不变。state 看 `ui_info_popup.buy_button=false 硬禁+灰`、`shown_price="--"`、`shown_counter="0/30"`、点击前后钱包/库存/回执无变化 |
| `shop.owned_open_pack.json` | 21 | `owned_shelf_open_n`（13/13）、`owned_open_window_early`（59/59）、`owned_open_window_settled`（59/59）、`owned_shelf_after_close`（13/13） | ⚠️ 隔离档写操作：点 `Open(n)` → 开包窗全部槽/卡背/2DCard容器/徽标/命中/提示/关闭节点两态 → 关窗刷新。state 看 containers N→N−1、cards[] 五张、CardStates、opened_from_real_container、real_container_opens |
| `shop.gold_tab.json` | 19 | `gold_tab_stable`（77/77）、`gold_price_after_clicks`（6/6） | 切 Gold（货币）页签 → 5 个 InAppShopContainer title/subtitle/price `--`/命中与页签高亮 → 真点整卡（只计 `gold_info_requests`、无弹窗）→ 真点灰价钮（无扣款/支付）。含施工待验页面，模板只规划不声称通过 |
| `shop.catalog_items.json` | 15 | `items_sample_stable`（67/67）、`vip_sample_stable`（52/52） | 🔶 离线样例页：Items 页 3 个 Catalog 样例格全伴生节点 + 页头时钟/Time；VIP 页 1 个样例格 + VIP Status/No VIP 两态节点。state 看 `is_vip/vip_status_shown/vip_block_shown`、fixture 来源 |
| `shop.replica.wallet_hud.json` | 10 | `hud_before_shop`（16/0）、`hud_in_shop`（16/0） | **replica-only**（`--side replica`）：顶栏 `shop.hud.*` 7 币种 qty/icon + 钱包/价键对照；验证 §四键分歧。无原版 oracle 目标（原版钱包/顶栏为服务端+mod） |

- runner 兼容：6 份均通过 `wf_runtime_run.py --dry-run`（rc=0，未做进程/端口预检、未启任何东西、未写 run 目录）。`calibrated:false` 时 runner 非 dry-run 直接拒绝（退出 2）。
- 每份场景内嵌 `_oracle_boundary`、`_calibration_notes`、`_state_probe{file,schema,markers,expect,...}`；`env` 仅设 `WF_SHOP_STATE_INTERVAL_MS=0`（只要 marker 触发状态行；改 `1000` 即周期采样）。
- oracle 侧：每份（除 replica-only）`targets_by_side.oracle` 与 replica 同 key 一一对应，选择器为 path/name（部分规则含 textContains 字段能力但未写死文本）候选；全部未在离线客户端校准。离线商店是 mod 自造 ⇒ 真实报价/免扣/不入库不可作 golden，diff 结果中原版 unresolved/missing 属预期，待实跑时用 `wf_agent` 树重标。
- `shop.owned_open_pack.json` 额外含 `_isolation_required`：写操作必须在隔离 replica 档（既有 override 测试接缝由 runner `env_by_side` 注入、夹具预置 `containers` ≥2 个真实容器）；模板未填未核实的 env 名、未写任何种子脚本，⛔ 不碰真实玩家档。

## 八、未实现项 / 已知边界 / 后续建议

1. **未运行**：两份 C# 未在 Unity/Player 实跑；没有真实 `runtime_trace.jsonl` 或 `domain_state_shop.jsonl` 样本；typecheck 仅证编译通过（官方 `typecheck.sh` 整包最终 运行时 0 / 编辑器 0；期间曾因并行写手的 `RuntimeProbes/Collection*.cs` 尚未写完而暂时阻断，待其完成后复跑通过；另做排除该两文件的私有 rsp 隔离编译同为 rc=0 / 0 error，我的两文件 0 诊断，详见 §九）。
2. **未接 diff**：`domain_state_shop.jsonl` 不进 `wf-runtime-trace/1`，`wf_runtime_diff.py` 不会自动比它；后续需域适配器或人工对照（本文 §四/§五给了期望字段）。schema 版本 `wf-domain-state-shop/1`。
3. **通用快照读不到按钮自定义态**：已由 state probe `ui_*` 补；若未来底座直接支持 `WindowButton`，两处可合并（本域未改底座）。
4. **未注册的视觉节点**：CardView 卡面子树（只到 2DCard 容器）；3D 包体 `VisualItem`/粒子/动画曲线/音频 cue（state 只给 `open_anim_starts/open_t/played_fx_count/visual_item_present/prefab` 等标量，逐帧需未来专用时序探针）；九宫子块只经 root slices 暴露；`VIP.block.shadow`、`New Card Badge` 内部九宫未逐键；Packs 滚动条子件（Handle/箭头）未逐键（state 给 scroll offset/velocity）；ItemDrawer 动态子节点未注册（Catalog 样例 `.art/.artplaceholder` 走抽屉时 unresolved）；WebShop 外链调用计数未做（仅节点）。
5. **时序未做**：入场 0.6167s、翻牌三档、悬停 1.1/0.3s、10s 提示淡入、开包保护 60s 内 >4 次等是未来 watch/events 的事；state probe 周期默认 1000ms 只能采状态点，不充帧级时序证据。建议后续为开包窗加专用高频（每帧）只读 watch/事件轨，或扩展 state probe 的 `WF_SHOP_STATE_INTERVAL_MS` 到 16–33ms 做粗轨迹。
6. **交易中间态**：购买同步函数内部阶段无采样点（见 §五）；无故障注入/无 WAL/pending IAP 恢复，探针不制造失败也不改产品。`wallet.last_outcome` 只在尝试后可见。
7. **产品缺口被如实暴露、未修**：Packs 生产全 `--` 硬禁（11/11 无价）；Gold 全 `--` 硬禁且无详情弹窗（整卡只计数）；金包 bg/fg 无艺术；真实开包只减 Containers 不加卡/副本/不更新保底计数；保底只有展示常量 0/30；顶栏/商店/卖卡钱包键分歧（§四）；Items/VIP 是显式样例；Gold 页施工待验。本探针只观测，不修功能。
8. **场景未校准**：全部坐标 `[0,0]` 占位；oracle 候选未验证；`shop.owned_open_pack.json` 需隔离档夹具与 env；`shop.replica.wallet_hud.json` 只能 `--side replica`。
9. **版本/路径依赖**：键名依赖当前产品节点名（如 `ShopTabButton_i`、`BoosterOfferContainer_i`、`InAppShopContainer_i`、`CatalogItemShopContainer_i`、`Descripton` 等）；产品重构节点命名后须同步 `ShopProbeMap`/`ShopEconomyStateProbe` 的路径表（两文件顶部注释列出来源方法）。
10. **采样开销**：仅 `WF_RUNTIME_DIR` 设置后才运行；state 每行约十几 KB 文本（20 条 offer 全字段 + 库存行）；默认 1 行/秒，模板用 `WF_SHOP_STATE_INTERVAL_MS=0` 只在 marker 写。每行 12 段全量快照，未做增量/去重。注意 `JsonUtility.FromJson` 读盘与 `File.ReadAllText` 在每行执行，文件大时可能毫秒级开销；后续可改为仅变化写或降频。
11. **只读 API 的惰性副作用**：`Wallet.Of` 首次会读 `_ours_Wallet`；`ShopData.OwnedOf/AvailableOf/Offers` 首次会按产品原逻辑播种 `Inventories.Shop`/缓存真实货架；`BoosterInventoryStore.EnsureLoaded` 会登记 inventory 并读盘。均等价 UI 首次读取，不改数量、不写盘；真正写档口（Grant/Add/Save）一个未调。

## 九、本轮自检（仅静态；非运行验证）

| 检查 | 结果 |
| --- | --- |
| 官方 `TMPDIR=/tmp/wfcheck_probe_shop bash Unity/工具/typecheck.sh` | **最终：运行时错误数 0、编辑器错误数 0**。中间某次曾撞上并行写手未完成的 `RuntimeProbes/CollectionRuntimeProbeCommon.cs`（缺 `using System.IO`）与依赖它的 `CollectionRuntimeProbeInteraction.cs`，当时整包被其阻断、**我的两文件在这些输出里 0 条诊断**；未改他人文件，待其完成后复跑即 0/0。 |
| 隔离编译（私有 rsp 副本仅排除上述两个当时进行中的 Collection 文件，输出到私有临时目录，不写仓库） | `csc` 运行时 rc=0 / 0 error；编辑器 rc=0 / 0 error；日志中无 `ShopProbeMap`/`ShopEconomyStateProbe` 诊断（前者初版有 3 处 nullable JSON 写入重载错误，已修为 `PI` 后清零）。正式交付以官方 typecheck 最终 0/0 为准。 |
| `wf_runtime_run.py --dry-run` | 5 份 `--side both` + 1 份 `--side replica` 全部 rc=0、`dry_run=true`；未创建 run 目录、未写文件、未探测/启动任何进程。 |
| Unity / Editor Play / Player / 原版 / 模拟对拍 | **均未运行**。不声称任何 L2/L3/L4 证据。 |
