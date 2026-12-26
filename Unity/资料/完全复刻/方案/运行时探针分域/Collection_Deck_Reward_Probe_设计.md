# B 域（收藏 / 卡牌详情 / 卡组编辑 / 奖励养成）运行时探针与对拍工具设计 · 会话446

> 范围：`B-COL` 收藏窗、`B-CARD` 卡牌详情/外观/养成、`B-DECK` 卡组列表/编辑、`B-REW` 奖励/任务/锻造/战役/每日。  
> 口径：**本轮只新增只读探针/键表/场景模板/设计，不跑 Unity、Editor、Player 或原版游戏，不做动态验证**；等该域全部复刻完后再按本文用新采运行数据逐项验。  
> 依据：`方案/原版全域运行时探针覆盖总表_1226.md`、`取证/会话446/运行时探针调查/B_collection_decks_rewards.md`、`方案/运行时动态探针与对拍工具_设计方案_1226.md`，以及复刻产品源码只读核对（节点名/公开只读口逐条对过，见各文件头注）。

---

## 一、交付物一览

| 交付 | 路径 | 行数 | 作用 |
| --- | --- | ---: | --- |
| 公共小件 | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/CollectionRuntimeProbeCommon.cs` | 307 | JSON 输出（invariant、NaN/Inf→null）、env/只读文件 FNV 指纹、只读反射助手 |
| 语义键注册表 | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/CollectionProbeMap.cs` | 741 | `CollectionProbeMap`：`[RuntimeInitializeOnLoadMethod]` 幂等注册 **542** 个 `b.col.* / b.card.* / b.deck.* / b.reward.*` 语义键到 `RuntimeProbeRegistry` |
| 交互轨迹探针 | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/CollectionRuntimeProbeInteraction.cs` | 541 | `CollectionInteractionTraceProbe`（即 InteractionTraceProbe 的 B 域实现）：只读逐帧记指针/命中/拖拽位姿/滚动 → `interaction_trace.jsonl` |
| 领域状态探针 | `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/CollectionRuntimeProbeState.cs` | 985 | `CollectionDeckPersistenceStateProbe`（即 DeckPersistenceStateProbe 的复刻实现）：只读采集窗口/卡组/存档结果/CardProgress/钱包/每日/锻造/战役/落盘指纹 → `domain_state_collection.jsonl` |
| 场景模板 | `Unity/工具/wf_runtime/scenarios/collection/*.json` | 8 个文件 | 全部 `calibrated:false`；坐标系占位 `[0,0]`，原版候选标注 L3/TODO；只允许 `--dry-run` |
| 本设计 | `Unity/资料/完全复刻/方案/运行时探针分域/Collection_Deck_Reward_Probe_设计.md` | — | 键表、schema、交互/跨重启设计、数据边界、缺口与校准顺序 |

**未改**：`ShellRuntimeProbe.cs`、`ShellTraceProbe.cs`、任何 Python 工具、`RuntimeProbes/` 下其他域文件、产品 `Shell/Deck/Core` 代码、存档、账本、git。仅新增以上白名单文件；未新增 `.meta`（与通用底座一致，由 Unity 首次导入生成）。

**自检读数（非动态验证）**：
- `TMPDIR=/tmp/wfcheck_probe_collection bash d:/4/Unity/工具/typecheck.sh` ⇒ **运行时程序集 0 error、编辑器程序集 0 error**（Roslyn 全工程类型检查，不是 Unity 编译，更不是运行）。
- 8 个模板逐个 `wf_runtime_run.py --side both --dry-run` ⇒ 全部退出码 0、未创建输出目录、未启动任何进程（只做场景 schema/步骤校验与规划）。

---

## 二、现状与目标（为什么需要这两只专用探针）

B 调查报告：71 项里唯一有双边专用动态数据的是 `B-COL-03 收藏→张牌入场动画`（D2：`ShellOracleProbe` + `ShellTraceProbe`/`wf_shell_diff.py`，`wf-shell-trace/1`）。其余 70 项目前只有复刻 Editor 自检（L1）、旧截图/离线 mod 日志（L3/ET）或通用底座草稿。通用底座 `ShellRuntimeProbe`（`wf-runtime-trace/1`）能给 `RuntimeProbeRegistry` 的语义键做 snapshot/watch；但它：

1. 不认识 PointerLayer / DeckRuntime 的拖拽状态（ghost、跟手父节点、`_dragPieces`、右键加牌、行拖出删牌）；
2. 不读「非节点」的领域状态（当前页签、VisibleCards 集合、卡组副本/脏标记/保存提示、CardProgress 字典、自建钱包/每日/锻造/战役）；
3. 不产出持久化证据（文件路径/大小/mtime/FNV 指纹），也不能表达「跨进程重启回读」。

因此本轮三件配套：**语义键注册表（给底座读 UI 运行值）＋ 交互轨迹探针（读真实输入对 UI 的作用）＋ 领域状态/持久化探针（读模型与落盘）**。三者互相独立、默认休眠、只读；后两者写自己的 JSONL，不污染 `runtime_trace.jsonl`，不改 diff。

### 证据边界（沿用总表口径）

| 级 | 本域含义 | 本轮是否产生 |
| --- | --- | --- |
| L0 | 原版 prefab/反编译/官方词条（只作真值） | 否 |
| L1 | 复刻 Editor 宿主断言 | 否（本轮没跑） |
| L2 | 复刻 PlayerBuild 真运行新数据（trace/screenshot/state） | **否（探针未实跑，只有类型检查+dry-run）** |
| L3 | 原版离线客户端运行观察（`E:/warpforge/game` 带 mod + 假服务端） | 否（原版侧未采） |
| L4 | 原版运行新 golden 与复刻运行新数据按阈值对拍一致 | 否 |

原版离线客户端是重度 mod 化原版（机械教等自加阵营、卡文/升级/日期/商店/开包入库被改等，见 B 报告 §1.2）。模板里原版候选路径是**校准起点**，不是已证实的 vanilla 路径。

---

## 三、语义键表（复刻侧 `CollectionProbeMap`，共 542 键）

约定：键名两端逐字相同，diff 用它对齐；resolver **延迟解析**，窗口没开/页未建/槽为空/资产缺图不建节点 ⇒ 返回 `null` → 底座记 `unresolved`（不造、不猜）。全部键只在 `WF_RUNTIME_DIR` 非空时注册；`SubsystemRegistration` 复位、`AfterSceneLoad` 只注册一次。

> ⚠️ 使用注意：`snapshot` 省略 targets 会解析**全部 542 键**——B 域跨四扇窗/多个页签，必然大量 `unresolved`（底座会逐条写 `error`，diff 记为未决）。**B 域场景必须显式给 targets**（本轮的模板每个 snapshot/watch 步骤都带 `targets_by_side`，只列该时刻应存在的键）。`unresolved` 在夹具不适用时也要在报告里说明原因，不能当通过。

### 3.1 `b.col.*` 收藏窗 —— 107 键

| 键模式 | 数量 | 指向的真实节点/组件（复刻产品只读核对） | 说明 / 边界 |
| --- | ---: | --- | --- |
| `b.col.root` / `b.col.content` | 2 | `CollectionWindow` 根 Transform；`Content Area` | `GetOpenWindow<CollectionWindow>()`，窗口需 active |
| `b.col.tab.{decks,cards,cosmetics,styles}` + `.highlight/.label/.badge/.icon` | 4×5=20 | `Content Area/Tab Buttons/Buttons/CollectionTabButton_<0..3>`；Highlight 取子树首块 `ImageQuad`；`Text` Label；`Badge Highlight` ImageQuad；`Icon` ImageQuad | 左栏四真页签（无母版）；高亮是九宫合体，只取首块作代表值 |
| `b.col.page.{decks,cards,cosmetics,styles}` | 4 | `tabHolder` 下 `Select Deck Tab`/`CardsTab`/`Cardback Tab`/`Alternate Art Tab` | **不调 `PageRoot(p)`**（它会 `SetupOnce()` 懒建页）——直接找已存在的页节点；未访问页仍存在但可能未建内容 |
| `b.col.cards.scroll.holder` / `.viewport` / `.refpointer` / `.empty_warning` | 4 | `CardsTab/Scroll View`；`…/Viewport`；`Reference Card Pointer`；`Empty Collection Warning` | 滚动 Offset/Velocity/Dragging 等非节点量由 state/interaction 读 `MenuScroll` |
| `b.col.cards.cell[0..23]` | 24 | `CollectionWindow.CardsCells[i]`（`CardView` 根 `CollectionCard_i`） | 桌面首屏池闭式=24；运行时取实际列表，越界/未建 ⇒ null |
| `b.col.cards.header.root` | 1 | `Header Filters` | 页头容器 |
| `b.col.cards.filter.toggle(+.label)` / `.clear.label` / `.clear.hit` | 5 | `Filters Button` ImageQuad / `Filters Label` Label；`Clear filters Text` Label；`ClearFiltersHit` | Clear 组按筛选态显隐；hit 是自绘接收器 |
| `b.col.cards.filter.drawer` / `.drawer.panel` / `.viewport` / `.search.input` / `.cell.owned` / `.cell.upgradable` | 6 | `Card Filters`（根 Transform） / 其 `Panel` ImageQuad / `Viewport` / `Name Filter/Input Text` Label / `Cell_owned` / `Cell_upgradable` | 抽屉根无 Graphic/CG ⇒ alpha 不适用；滑入看根 x 位移。搜索文字由 state.filter.name + 节点文本读 |
| `b.col.cards.wildcard.root` / `.common/.rare/.epic/.legendary` / `.army_icon` | 6 | `WIldcard Display`；`Counters/{Common,Rare,Epic,Legendary}/Counter` Label；`Army Icon` ImageQuad | 万能卡四档计数 + 当前聚焦阵营徽记（扫光 uv/材质参数底座未采，列缺口） |
| `b.col.cosmetics.scroll.holder` / `.viewport` / `.filter.drawer` / `.filter.toggle` | 4 | `Cardback Tab/Scroll View/Viewport`；`Cosmetic FIlter`（照产品拼写）；`Filters Button` | 卡背筛选抽屉无 alpha 采样 |
| `b.col.cosmetics.cell[0..11]` | 12 | `CollectionWindow.CosmoCells[i]`（`CollectionCosmetic_i` 根） | 视口内实际建出的格；子件 `Cardback`/`Cardback Shadow SDF` 未单列 |
| `b.col.styles.arrow.left/.right` / `.logo` / `.scroll.holder` / `.viewport` / `.filter.toggle` | 6 | `ArrowHit Left/Right`；`Art Style Logo`；`Scroll View`/`Viewport`；`Filters Button` | 箭头可能随风格档数×本地 7 张异画而稀疏 |
| `b.col.styles.cell[0..5]` | 6 | `CollectionWindow.StyleCells[i]`（CardView 根） | 首屏视口内 |
| `b.col.decks.mode.page` / `.scroll.owner` / `.cell[0..5]` | 8 | `DeckModePageRoot`；`DeckScroll.Owner.transform`；`CollectionWindow.DeckCells[i]`（`CollectionDeck_*`） | 空档可能先显示模式选择页 ⇒ `decks.cell[*]` 未建属夹具态 |

**不注册/缺口**：卡面逐层 TMP/材质（`CardView` 子树；由 D2/卡面线负责）；万能卡扫光 uv1/材质滚动；Shiny/悬停描边 SDF 参数（底座只读 `_GreyScale` 与基本材质字段）；特定 army/rarity/cost/type 筛选格只注册了 Owned/Upgradable，其他需按 `Cell_<key>` 命名校准后补；收藏红点 CollectionBadge 无 provider 恒隐（产品口径，非探针缺口）。

### 3.2 `b.card.*` 菜单版卡片详情 —— 30 键

| 键模式 | 数量 | 指向 | 说明 |
| --- | ---: | --- | --- |
| `b.card.detail.root` / `.shade` / `.display` / `.options_panel` / `.counter` | 5 | 详情窗根；`Menu Dark Background` ImageQuad；`Card Display`；`Card Options Panel`；`Card Counter` | 窗口取 `GetOpenWindow<CardDetailPopup>()`，回落 `LastOpened`（须 active 且 `IsOpen()`） |
| `b.card.detail.lore` / `.voice_button` / `.text_button` | 3 | `LoreText` Label；`Voice Over Button`；`Show Card Text` | 显隐/文本由 snapshot；hover/点击由 interaction |
| `b.card.slot[0..4]` / `b.card.slot[i].hit` | 10 | `CardDetailPopup.SlotView(i).transform`；`CardHit i` | 1 主 + 至多 4 相关；空槽不建 ⇒ null。原版离线 mod 会扩扇 5→8，原版只认 5 |
| `b.card.craft.panel` / `.button` / `.label` | 3 | `Crafting Panel`；`CraftHit`；`Craft Label` | 不可制作稀有度整块不建 |
| `b.card.upgrade.panel` / `.button` / `.label` / `b.card.downgrade.button` / `.no_warning` | 5 | `Upgrade Panel`；`UpgradeHit`；`Upgrade Text`；`DowngradeHit`；`No Upgrade Warning` | 满级时警告显、升级钮交互态由 state/卡片进度读；`WindowButton.Interactable` 底座不采 |
| `b.card.altart.panel` / `.arrow.left` / `.arrow.right` / `.current_style` | 4 | `Alternate Art Panel`；`ArrowHit Left/Right`；`Current Style`（有 logo 贴图时 ImageQuad，缺图回落 Label） | 无本地异画风格的卡整块不建；本地仅 7 张战将异画 |

**缺口**：制作确认二钮弹窗 `CraftConfirmPopup` 内部节点、升级动画 `CardDisplayLevelUp` 逐帧参数（state 只记 `UpgradeAnimLocked`/`LevelUpEffect` 是否存在）、Craft VFX/粒子/逐 cue 音效、tooltip 真实 hover（`Tooltip` 自绘层未注册）、`WhereToGetCardsPopup`、`ItemDisplayWindow`（卡背点开）、AvatarTab/TitleTab/Border（调查归 B-CARD-12..14，属资料页域，由账号/资料探针线负责更合适）。

### 3.3 `b.deck.*` 卡组编辑器（DeckRuntime）—— 174 键

| 键模式 | 数量 | 指向 | 说明 / 边界 |
| --- | ---: | --- | --- |
| `b.deck.editor.root` | 1 | `DeckRuntime.Instance.Root` | 只在 active 时解析 |
| `b.deck.tab.{cards,info,cosmetics}` + `.highlight/.label/.icon` | 3×4=12 | `tab_0..2` ImageQuad；`tab_hi<i>` 九宫根；`tab_tx<i>` Label；`tab_ic<i>` ImageQuad | 三页签 |
| `b.deck.header.back(+.label)` / `.filter_toggle(+.label)` / `.clear_filters(+.label)` | 6 | `hdr_back` ImageQuad / `hdr_back_t` Label；`hdr_fltbtn` 九宫根 / `hdr_fltlbl` Label；`hdr_clear` ImageQuad / `hdr_clear_t` Label | 页头按钮 |
| `b.deck.name.text/.hint/.box` | 3 | `name_t` Label / `name_h` Label / `name_box` | 卡组名编辑；键盘逐键在 state `name_editing/name_buffer` 或 interaction keys |
| `b.deck.drag.ghost` / `b.deck.drag.cosmetic_preview` | 2 | `UiCardGhostGo` / `UiCosmeticPreviewGo` 的 Transform | 给通用 watch 看 x/y/scale；**逐帧 ghost/父节点/_dragPieces/alpha 由 interaction 探针读** |
| `b.deck.pool.card[0..23]` / `b.deck.pool.counter[0..23]` | 48 | `pool_<vi>`（CardView）；`poolcnt_<vi>` Label（「组内张数/拥有且上限」） | vi 是视图槽，不是卡号；滚动/增删后槽位绑定的卡变，需 state 对照 |
| `b.deck.filter.drawer` / `.background` / `.search.icon` / `.search.text` / `.cell.owned(+.label)` / `.cell.upgradable(+.label)` | 8 | `flt_drawer`；`flt_bg` ImageQuad；`flt_input_i` ImageQuad；`flt_input_t` Label；私有 `_fltCellQuads["$owned"]` / `_fltCellQuads["$upgradable"]` / `_fltCellLabels[...]` | 只读反射两个私有只读字典；其他筛选格 key（`$fac:*`/`$rar:*`/`$cost:*`/`$type:*`）未逐一注册 |
| `b.deck.curve.bg` | 1 | `curve_bg` ImageQuad | 费用曲线底板（Deck info 页） |
| `b.deck.curve.fill[0..8]` / `.cost_label[0..8]` / `.count_label[0..8]` | 27 | 反射只读 `_curveFill[c]` GameObject.transform；`_curveLabel[2c]`/`[2c+1]` Label | 0..8+ 行；柱高/填充九宫逐片未拆；文本「费用」「张数」实际值在 Label |
| `b.deck.count.troops` / `.stratagems` / `.total` | 3 | `typecnt_troops` / `typecnt_strat` / `foot_cnt` Label | 类型计数、页脚总张数 |
| `b.deck.done.button` / `.label` / `.highlight` | 3 | `foot_done` ImageQuad；`foot_done_t` Label；`foot_hl` 九宫根 | **同一个按钮**兼 Done/Discard（合法时文案 Done/扫光；非法时 Discard），不存在独立 Discard 钮 |
| `b.deck.row[0..11]` + `.name/.cost_icon/.cost_text/.copies` | 12×5=60 | `row_<i>` 槽根；`row_n<i>` Label；`row_c<i>` ImageQuad；`row_cnt<i>` Label；`row_x<i>` Label | RowVisible=12；`row_x` 为份数（英雄/防御不显），`row_cnt` 是费用数；行根为九宫容器 |

**明确不存在 / 不注册（缺口，不编）**：
- **Import / Export（导入/分享）按钮不在卡组编辑器**：产品注释记 `BuildInfoActions()` 已按 D35 删除（`info_share`/`info_import` 生产不建）。导入在 Collection 的 `ImportDeckPopup`，分享在 `DeckInfoPopup`/`DeckRuntime.CopyDeckToClipboard`——本轮均未建键，列 P1/P2 缺口。
- **默认卡组按钮不在 DeckEditor / DeckInfoPopup**：`SetDefaultDeck` 在活动窗 `PlayEvent`/`LiveOpsEventWindow` 调用，非本窗；不要照旧 Android/旧工程造这个键。
- **混战主副卡池 tabs / 副栏卡格 / 副战将槽**：D4 的 `DeckRuntime` 没有这些节点（离线 `MeleeEditor` 是另一条线的 mod），本表不注册；若将来 D4 做混战编辑再立域。
- 卡背页（Cosmetics 页签）格子 `cosm_cell`/`cosm_ghost`、拖拽卡背预览子件、编辑器内卡背筛选格：暂未注册（P2）。
- 卡池 ban 徽标 `poolban_*`/`poolbantxt_*`、空提示 `empty_warn(_l)`、行槽空底 `row_sf*`/`row_sft*`/`row_ban*`、卡片放大详情 `_cardWindow`：暂未注册。

### 3.4 `b.reward.*` 奖励 / 养成 —— 231 键

| 键模式 | 数量 | 指向 | 说明 / 边界 |
| --- | ---: | --- | --- |
| `b.reward.root` | 1 | `RewardsWindow` 根 | `GetOpenWindow<RewardsWindow>()` |
| `b.reward.tab.{missions,campaign,forge,dailystreak,master_hidden}` + `.highlight/.label/.badge` | 5×4=20 | `RewardsTabButton_<0..4>`；highlight 首块 ImageQuad；`Text` Label；`Badge Highlight` ImageQuad | 视觉顺序 Missions/Campaign/Forge/DailyStreak(第4自建)；第5是隐藏母版（`master_hidden`，alpha/active 应证关）。原版只有前三 |
| `b.reward.tab.{missions,forge,campaign,dailystreak}.page` | 4 | `tabHolder` 下 `Missions Tab`/`Forge Tab`/`Campaign Tab`/`Daily Streak Tab` | DailyStreak 页🔶自建 |
| `b.reward.missions.daily.root/.holder` + `row[0..2]` 及 `.background/.description/.timer/.progress/.collect/.collect.label` | 2+21=23 | `Daily Missions`、`Daily Missions Holder`、`Daily Mission Container (i)`、`Background`/`description`/`timer`/`Progress Bar`/`Generic UI Button`/`Generic UI Button Text` | Collect 钮只在未领时建；progress 是纯容器（填充九宫未拆）；三行任务 |
| `b.reward.missions.login.root/.timer/.collect/.collect.label` | 4 | `Daily Login Container` 下 `Timer`/`Generic UI Button`/`… Text` | 登录奖励卡 |
| `b.reward.missions.skulls.root/.timer/.collect/.collect.label` | 4 | `Daily Skulls Mission Container` 下同名子件 | 骷髅卡 |
| `b.reward.missions.weekly.holder/.card/.timer/.collect/.collect.label` | 5 | `Weekly Mission Holder`、`Weekly Mission`、`Timer`、`Generic UI Button`、`… Text` | 周常卡（可能多张，取首张） |
| `b.reward.forge.background/.ready_effect/.track.root/.track.content/.army.selector/.army.content/.selected_info` | 7 | `Forge Tab` 下同名节点（`Rewards Scroll View`、`Rewards Content` 等） | 烘焙/粒子宿主：Ready 节点存在；粒子本身缺口 |
| `b.reward.forge.army[0..12]` / `.army.selected` / `.army.selected.highlight_bg` | 15 | `ForgeArmyItem_<i>`；动态选 `ForgeData.Selected` 那项；其 `HighlightBG` | 13 阵营 |
| `b.reward.forge.cell[0..49]` | 50 | `Rewards Content/ForgeCell_<i>` 根 | 50 档格根都注册；内部逐格子件只对「当前等级格/可领格」动态语义键提供 |
| `b.reward.forge.current.{cell,level_bg,level_label,progress_bg,progress_fill,points_label}` | 6 | `ForgeCell_<LevelOf(Selected)>` 下 `LevelBg` ImageQuad/`LevelLabel` Label/`ProgressionBG`/`ProgressionBar`/`PointsLabel` | 动态键；Locked 时进度/点数整段不建 ⇒ unresolved |
| `b.reward.forge.claim.{cell,button,label,hit,reward_transform,glow}` | 6 | 第一格 `StateAt==ToCollect` 的 ForgeCell 下 `Generic UI Button`/`Button Text`/`ClaimHit`/`RewardTransform`/`Collect Highlight Effect` | 仅存在可领格时解析；无则全部 unresolved（不是通过）。glow 逐帧 alpha 底座只读静态值 |
| `b.reward.campaign.background/.header/.header.{title,points,point_bg,army_icon,info}/.army.{selector,content,selected}/.track/.track.content` | 14 | `Campaign Tab` 下 `Campaign Background`/`Campaign Header`(+`Title`/`Points`/`Campaign Point Background`/`Army Icon`/`Info Button`)/`Campaign Army Selector`/`Army Content`/`Campaign Track`/`Content` | header 文本/图标；track 滚动偏移由 interaction 的 MenuScroll 读 |
| `b.reward.campaign.army[0..12]` | 13 | `CampaignArmyItem_<i>` | 13 阵营选择项（高亮子件未单列，selected 根可读 active） |
| `b.reward.campaign.node[0..46]` | 47 | `CampaignNode_<i>` | 47 节点根；横向滚动只建与视口相交的节点（离屏未建 ⇒ null）；节点 6 态色未直接读材质 |
| `b.reward.campaign.claim.{node,bg,highlight,item,hit,premium_mark}` | 6 | 第一个 `CampaignData.Claimable(i)` 节点；`Generic Round Button Variant`/`Collectable Highlight`/`Item Holder`/`Hit`/`Premium Mark` | 动态键；无 claimable ⇒ unresolved；无 premium 的节点 `premium_mark` null |
| `b.reward.campaign.premium.{panel,points,button,timer}` | 4 | `Premium Panel` 下 `Points`/`Generic Simplified UI Button`/`Timer` | 面板打开后才建 |
| `b.reward.dailystreak.{title,label,value,info}` | 4 | `Daily Streak Tab` 下 `Daily Streak Title`/`Label`/`Value`/`Info` Label | **🔶 自己设计（非原版）**，仅复刻 L2，无原版对照 |

**缺口**：`CampaignRewardWindow`（战役高级/基础领奖弹窗）、`RewardWindow`/`RewardInfo`/`ItemDrawer` 通用领奖窗、`DailyRewardPopup`/`DailyStreakPopup`/`DraftModeWindow`/`BoosterPackOpenWindow`/`Campaign Node` 状态色材质/任务格逐件 Punch/粒子/音效、`RewardProgressBarPanel` 填充比例材质。本轮不注册。

---

## 四、专用探针一：`CollectionInteractionTraceProbe`（只读交互轨迹）

文件 `CollectionRuntimeProbeInteraction.cs`；`[DefaultExecutionOrder(32000)]`；`RuntimeInitializeOnLoadMethod(AfterSceneLoad)` 自动挂 `~CollectionInteractionTraceProbe`（`DontDestroyOnLoad`）。

### 4.1 门控与输出

- `WF_RUNTIME_DIR` 非空 且 `WF_RUNTIME_INTERACTION != "0"`（默认开）；否则不建对象/不开文件/不读 `Input`。
- `WF_RUNTIME_INTERACTION_IDLE_MS`（默认 500，≥50）空闲心跳周期；`WF_RUNTIME_INTERACTION_TAIL_MS`（默认 350）松手/停滚后的热态尾随。
- 输出 `<dir>/interaction_trace.jsonl`，`schema = wf-interaction-trace/1`，UTF-8 无 BOM、LF、invariant；事件立即 flush，样本每 0.25s 或 30 行 flush，退出 flush。
- 独立于 `runtime_trace.jsonl`，**`wf_runtime_diff.py` 尚不消费**（后续可加适配器，或按报告里的时间戳对齐）。

### 4.2 行 schema

| kind | 何时 | 字段 |
| --- | --- | --- |
| `meta` | 启动首行 | schema、side=`replica`、probe、domain、scenario、utc/t_ms/app_time_s/frame、screen、idle_ms/tail_ms、`pointer_source`、`design_est_basis`、`read_only_sources[]`、notes |
| `pointer_event` | 任一按键态变化 / 滚轮非零 / 悬停对象变化 | `type=down` / `up` / `wheel` / `hover_enter` / `hover_leave` / `hover_change` / `hover_from`、`button`、`mouse_px[x,y]`（Unity 屏幕左下原点）、`design_est[x,y]`（估算 1920×1080 左上）、`wheel[x,y]`、`hovered_name/path`、`from_*/to_*` |
| `interaction_sample` | 热态逐帧；冷却尾随；空闲心跳 | 时间/帧（t_ms、app_time_s、frame、utc_ms、scaled_dt_ms、unscaled_dt_ms、time_scale、hot、scenario）；`pointer{x,y,z,design_est_x/y,buttons{left,right,middle},wheel[x,y],keys{esc,enter}}`；`pointer_layer`；`collection`；`deck_editor`；`card_detail`；`scrolls[]`；`scroll_active` |
| `error` | 采样异常首条（连续 >30 帧自动停写） | msg/t_ms |

**热态判定**：任一鼠标键按下、PointerLayer 的 itemDragging/itemPress/draggingScroll/textEditing、CollectionWindow.DeckDragActive、DeckRuntime 任意拖拽标志（row drag/ghost/cosmetic preview/_dragPieces/detached row/armed）、滚动偏移变化或速度非零、滚轮非零、悬停变化；命中后热态持续到下一次活跃+350ms。

### 4.3 各段读什么（全只读）

| 段 | 来源 | 字段（摘要） |
| --- | --- | --- |
| `pointer` | `UnityEngine.Input` 只读查询 | `mousePosition`；`GetMouseButton(0/1/2)`；`mouseScrollDelta`；`GetKey(Escape/Return)`。工程 `activeInputHandler: 2`（旧+新并存），产品 `BattleDriver` 等也用旧 `Input` ⇒ 类型检查通过。**不写输入/不 Simulate** |
| `pointer_layer` | 私有静态 `PointerLayer._inst`（只读反射；**不调会 `new GameObject("Pointer Layer")` 的懒建 `Instance` getter**）的公开 getter | `hovered`（name/path/component/active）；`item_press_active`；`item_dragging`；`dragging_item_button`；`dragging_scroll`（Owner 名）；`text_editing`；`text_len`（只记长度，不落文本）；`selected`；`input_enabled` |
| `collection` | `CollectionWindow` 公开只读字段 | `window_state`、`tab`、`deck_list_drag_active`、`deck_list_drag_from_pos`；拖拽时 `deck_cells[]`（每格 local/world pos、local scale/euler、alpha 源） |
| `deck_editor` | `DeckRuntime.Instance` 公开只读 getter + 2 个只读反射引用（`_cardDragNode`、`_dragPieces`） | `tab`、`root_active`、`row_drag_active/drag_slot_view/drag_row/row_drag_armed/row_drag_detached_id`；`card_ghost_active`、`card_ghost{...}`（`UiCardGhostGo`）、`card_drag_node{...}`（私 `_cardDragNode` 跟手父节点）；`dragged_pool_card{...}`（拖动时按 `pool_<UiDragSlotViewForTest>` 找当前池卡）；`cosmetic_dragging`、`cosmetic_preview_active`、`cosmetic_preview{...}`；`drag_pieces_count`、`drag_pieces[]`（私 `_dragPieces` 每项 `{transform{...},offset,queue}`）；`drag_auto_scroll_delta`；滚动 px（pool/deck/cosmo/filter + max）；抽屉 slide；filters_open 等；`hover_keys[]`（`UiHoverKeys()`）；`last_notice` |
| `card_detail` | `CardDetailPopup.LastOpened` 公开只读 | `card_id`、`slot_count`、`is_swapping`、`slots[]`（每槽 `CardView.transform` 的 local/world pos、scale、euler、alpha 估值来源） |
| `scrolls[]` | `MenuScroll` 公开字段/getter | 名称、`offset`、`velocity`、`dragging`、`vertical`、`min_offset`/`max_offset`、view 矩形、`owner`。采集：`pointer_layer.dragging`、`col.cards/decks/cosmo/styles/filter/deck_mode`、`reward.forge.track/army`、`reward.campaign.track/army` |

**Transform 采样 `alpha` 规则**：优先同节点 `CanvasGroup.alpha`；否则取自身或子树首块 `ImageQuad.Tint.a`；再否则首枚 `Label.color.a`；都没有 ⇒ null + `alpha_source:null`（不猜）。注意：ghost 的 alpha 可能取自子树首块 quad，整卡多块不一定同 alpha；逐块观感仍以截图/卡面线为准。

**拖拽期间可回答什么**：目标卡/残影在每一帧的局部/世界位置、缩放、旋转、alpha（估）、是否 active；跟手父节点 + `_dragPieces` 数量/每条 offset/queue；真实鼠标屏幕坐标→估算设计坐标；按键 down/up 时刻与悬停对象变化；滚动 Offset/Velocity/Dragging 逐帧位移；拖到边缘时 `drag_auto_scroll_delta` 与滚动 px；拖拽结束后 ghost 是否消失、计数/行是否刷新（配合 snapshot/state）。

### 4.4 可靠/不可靠与未实现边界

- ✅ 可靠：指针按键状态、滚轮、鼠标坐标（`UnityEngine.Input` 旧后端，工程已用）；PointerLayer 公开命中对象；DeckRuntime 公开拖拽标量/对象引用；`MenuScroll` 数值；Transform 数值。
- ⚠️ 估算：`design_est_*` 仅按 Screen 比例线性换算，**不是**产品 `LayoutSpace`/aspect clamp 的正式换算；用于日志定位，命中以 PointerLayer 读数为准。
- ⚠️ 不覆盖：原生 uGUI/新输入系统路由的 hover（复刻外壳自绘走 PointerLayer，已覆盖；原版 uGUI 是另一套 oracle 实现，本文件只给复刻侧）；WindowButton hover/press 的 tint/材质切换逐帧值（底座只读节点静态 tint，交互导致换图/着色未单列）；粒子/VFX/SFX 逐 cue；文本输入 IME 逐键（只记 TextEditing 与长度）；剪贴板；触屏/Android；多指。hover 改变时同时发 `hover_change` 与 `hover_from` 两行（后者带 from/to 字段），下游按需取一行。
- 读取 `_dragPieces`/`_cardDragNode` 依赖当前私有字段名；产品改名 ⇒ 对应段为 null，不崩、不影响其他段；设计文档登记为校准时要复核项（本轮只新增，不改产品）。
- 性能：空闲每 500ms 一行；热态每帧一行含 ghost/_dragPieces/scrolls（几十个小对象），只在 `WF_RUNTIME_DIR` 开启时发生，正常发布无探针对象。

---

## 五、专用探针二：`CollectionDeckPersistenceStateProbe`（领域状态/持久化）

文件 `CollectionRuntimeProbeState.cs`；`[DefaultExecutionOrder(32100)]`；挂 `~CollectionDeckPersistenceStateProbe`；同样仅 `WF_RUNTIME_DIR` 门控。

### 5.1 触发与输出

- `<dir>/domain_state_collection.jsonl`，`schema=wf-domain-state/1`，`side=replica`，`domain=collection_deck_reward`，`probe=CollectionDeckPersistenceStateProbe/1`。
- 两种触发：
  1. 自动：首条 `reason=startup`；之后每 `WF_RUNTIME_STATE_MS`（默认 500ms，≥50）一条 `periodic`；逐帧 `FastWatch` 发现状态跳变（编辑窗附加/拆离、dirty、页签、notice、窗口栈/集合页签/详情卡变化）置 `forceSnapshot` ⇒ 当帧写 `transition` 并追加轻量 `deck_event`。
  2. 旁路控制 `<dir>/collection_control.jsonl`（可选，独立于共享 `control.jsonl`，`wf_runtime_run.py` 目前不写它）：追加 `{"seq":N,"cmd":"state","name":"checkpoint名"}` ⇒ 立即写一条 `name` 标记的 `state`；`ping` ⇒ `ack`；`stop` ⇒ flush+关闭；未知 ⇒ `error`。未来 runner 在关键 marker 后追加同 seq 行即可对齐检查点，不要求和 `runtime_trace` 同拍。
- `WF_RUNTIME_STATE_LOGS=0` 可关日志旁听（默认开）。

### 5.2 行类型

| kind | 说明 |
| --- | --- |
| `meta` | schema/side/probe/probeVersion/domain/scenario/utc/unity/platform/interval/output/control/origins[]（每个子域的数据来源与持久化口径）/read_only_sources[]/notes |
| `state` | 全量只读快照：windows、collection、card_detail、deck_editor、card_progress、wallet、daily、forge、campaign、storage、probe。无该对象时为 `null`（如收藏窗未开） |
| `deck_event` | `editor_attached`/`editor_detached`/`dirty_changed{from,to,notice}`/`tab_changed{from,to}`/`notice_changed{from,to}`；`notice` 来自每帧读 `DeckRuntime.UiLastSay` |
| `log` | 旁听 `Application.logMessageReceived` 中前缀 `[Deck]/[DeckLibrary]/[DeckStore]/[Collection]/[CardDetail]/[CardProgress]/[Rewards]/[Forge]/[Campaign]/[Daily]/[Wallet]/[SaveCenter]` 的行（≤600 字/行；只读，不拦不改）。`[Deck] …` 同时记入 `probe.last_deck_log / last_deck_notice_from_log` —— **保存结果「已保存 / 保存失败：… / 卡组不合法，没有保存：…」与关闭窗同帧转瞬即逝也能由日志旁听保留** |
| `ack`/`error` | 旁路控制回执/坏行/异常 |

### 5.3 `state` 各段 schema（只读字段）

**windows**：`available`、`open_count`、`open[]`/`current`/`popUp`/`baseMenu`，每个 `{class, name, state, open, active_in_hierarchy, [tab, visual_tab_index, tab_count]}`（`GameWindowWithTabs` 才有 tab 字段）。

**collection**（`GetOpenWindow<CollectionWindow>()` 非空时）：
- 壳：`origin="original_structure_replica_local_data"`、`window_state`、`open`、`active_in_hierarchy`、`current_tab`、`visual_tab_index`、`pages{Select Deck Tab,CardsTab,Cardback Tab,Alternate Art Tab:{exists,active_self,active_in_hierarchy}}`。
- `cards`：`built`、`state_loaded`、`visible{count,head_ids[≤24],ids_fnv1a64}`、`filter{name,faction,rarity,type,cost,cost_max,owned,upgradable,factions[],rarities[],types[],costs[]}`、`cell_count`、`cell_created_last_refresh`、`created_last_refresh_for_style`、`scroll_offset/velocity/dragging/max_offset/scroll_view_h`、`filters_open/filter_cell_count/filter_scroll_offset/drawer_slide/drawer_settled`、`wildcard_counters[4]`。模型来自反射只读的私有静态 `CollectionWindow._cardsState`（只在 Cards 页已建时存在）；`ids_fnv1a64` 给筛选前后可见集合与顺序的硬对比（比逐条 ids 更省字节）。
- `cosmetics`：`cell_count`、`state_loaded`、`scroll_offset/velocity`、`filters_open/filter_cell_count`、`filter`、`visible`（反射只读 `_cosmoState`）。
- `styles`：`cell_count`、`state_loaded`、`style_index`、`scroll_offset/velocity`、`filters_open`、`drawer_slide/drawer_settled`、`filter`、`visible`（反射只读 `_stylesState`）。
- `decks`：`mode_page_shown`、`mode_filter`、`cell_count`、`scroll_offset/velocity`、`filters_open`、`fac_filter`、`name_filter`、`drag_active/drag_from_pos`、`drawer_slide/drawer_settled`。

**card_detail**（`GetOpenWindow<CardDetailPopup>()` 或 active 的 `LastOpened`）：`origin`、`state`、`open`、`has_card`、`card_id/card_name/rarity/faction/card_type/cost`、`slot_count`、`slots[{slot,id,name,rarity}]`、`front_id`、`is_swapping`、`lore_visible`、`shown_lore_len`、`alt_style_index/count`、`owned`、`level`、`can_upgrade`、`craft_confirm_open`、`upgrade_anim_locked`、`level_up_effect_present`、`voice_last_file`。

**deck_editor**（`DeckRuntime.Instance != null && Root != null` 时）：
- 生命期/宿主：`active_in_hierarchy`、`host_window_state`、`active_tab`、`new_deck_unsaved`（反射只读 `_newDeck != null`）、`edit_kind`、`name_editing`、`name_buffer`。
- 当前卡组：`deck{name, deck_id, warlord_id, defensive_id, cardback_id, game_mode, is_skirmish, card_ids[], card_entries[{id,count}]}`；`deck_count`、`deck_count_with_hero`、`max_deck_count`、`slots_left`、`validation`（`DeckEditorState.Validate().ToString()` 纯计算）。
- 脏/提示：`dirty`（`DeckRuntime.DeckDirty`）、`notice`（`UiLastSay`）、`modal_popup_open`、`leave_count`。
- 卡池/筛选：`pool_count`、`pool_visible{count,head_ids,hash}`、`filter{…}`、`cost_curve[9]`、`cost_curve_visible`、`filters_open/filter_drawer_slide/filter_drawer_interactive`、`cosmo_filters_open/cosmo_filter_drawer_slide`、`row_visible`、`pool_slot_count`、`pool_created_last_refresh`、`equipped_cardback`。
- 滚动/拖拽：`scroll_pool_px/max`、`scroll_deck_px/max`、`scroll_filter_px`、`scroll_cosmo_px/max`、`row_drag_active`、`card_ghost_active`、`cosmetic_dragging`。
- 库：`library{count,current_index,last_error,last_load_issue,last_load_code}`、`library_decks[{index,name,deck_id,warlord_id,defensive_id,cardback_id,game_mode,count}]`。
- 最近保存结果：`notice`、`probe.last_notice_observed`（已见到的非空提示）、`probe.last_deck_log` / `last_deck_notice_from_log`（旁听日志含「已保存/保存失败/不合法」）、`dirty`、`library.last_error`、`library_decks` 是否更新、`storage.deck_file` 指纹变化、窗口是否关闭；`deck_event.notice_changed/dirty_changed/editor_detached` 给时序。**探针不判定“保存成功/失败”，只给原始文本+布尔+指纹**；报告按这些证据判。

**card_progress**：`origin="replica_adaptation_of_server_inventory"`、`persist_on`、`override_path`、`save_path`、`loaded`（私 `_loaded` 原值，不催懒加载）、`owned{count,fnv1a64,omitted,entries?}`（≤256 条才带全表）、`levels{id:level}`、`wildcards{key:n}`、`save_file` 指纹。私有字典 `_owned/_lvl/_wild` 只读反射复制；`Owned` 等公开方法不在状态里全量调用，当前详情卡的 `owned/level/can_upgrade` 由 `card_detail` 给。

**wallet**：`origin="self_designed_local_ledger"`、`ledger_loaded`（私 `_loaded`）、`ledger_entries{key:amount}`（`Wallet.Gold` 原表，不触发懒加载）、`resolved_known_keys`（仅已加载时对 `gold` + `MainMenuRuntime.CounterSpecs[].WalletKey` 调 `Wallet.Of`）、`topbar{available,overlay_on}`、`topbar_counters[{index,currency,wallet_key,icon,max_amount,shown,value,target,from,animating}]`（`TopBar.LastBuilt.Counters` 显示真值：含滚数动画 From/Value/Target）。

**daily**（`origin="self_designed_local_data"`）：`daily_tasks[{index,state,claimed,can_collect,progress_value,progress01,counter,counter_text,reward_text,desc}]`、`login{claimed,can_collect,reward_cells}`、`skulls{claimed,can_collect,count,counter,steps[{index,target,done}]}`、`weekly{claimed,can_collect,progress,counter,progress01,steps[]}`、`streak{logged_days,total_login_days,streak_days,claimable_day,current_label,has_collectable,failed,last_reward_clickable}`、`popup{schedule_count,open_count}`、`next_reset_at/last_reset_message/daily_reset_count/daily_reset_checks`、`store_path/last_store_path/last_store_bytes/override_dir/store_file`。全部走 DailyData 公开 getter；`Steps` 逐档 try 到越界为止。

**forge**（`origin="self_designed_memory_only"`, `persist_supported:false`）：`selected`、`level`、`points`、`has_to_collect`、`max_level`、`level_text`、`armies[{index,army,level,points,has_to_collect,level_text}]`。

**campaign**（`origin = selected=="Ultramarines" ? original_ultramarines_table_progress_adapted : self_designed_nodes_progress_adapted`）：`selected`、`is_official_original_table`、`available_points`、`claimed_count`、`node_count`、`all_nodes_claimed`、`nodes[{index,id,x,y,cost,repeatable,has_premium,next[],state,claimable,base_claimed,premium_claimed}]`。UM=原版 47 节点真表+本地进度；其余 12 家节点/点数规则是复刻自选。

**storage**（只读）：`save_center_store_on`、`root`、`override_root`、`last_write_ok`、`last_write_error`、`wallet_key_exists`、`wallet_key_version`、`deck_store_override_path`、`deck_store_path`、`deck_file{available,path,exists,bytes,mtime_utc,fnv1a64,error?}`、`daily_store_file`、`card_progress_file`。文件指纹用只读 `FileStream` 流式 FNV-1a 64，按 (length, mtime) 缓存；不创建/不写盘。

**probe**：`state_interval_ms`、`state_count`、`last_notice_polled/observed/observed_ms`、`last_deck_log/ms`、`last_deck_notice_from_log`、`logs_hooked`。

### 5.4 只读安全边界

- 从不调 setter、`MarkDeckDirty`、`UiAddCard/UiScroll*/UiPressDone/UiCommitName`、`Save*/Commit*`、`Claim*/Collect*/ClaimAll/AddPoints`、`TrySchedulePopup`、`PurchasePremiumLocal`、`TryDailyReset` 等写/驱动方法。
- `DeckEditorState.Validate()/VisibleCards()/CostCurve()` 为只读计算；`Wallet.Of` 只在 `_loaded==true` 时读；`DailyData.NextResetAt` 等是公开只读属性，可能做一次内部时间初始化，不改玩家资源。
- ⚠️ **不调会懒建/植入状态的公开 getter**：`CollectionWindow.CardsState/CosmoState/StylesState`（首次访问会 new DeckEditorState，CardsState 还会 SeedCardsAllUnlocked + Load inventory）、`CollectionWindow.CardsVisibleCount/StyleVisibleCount/ShownAltArts/CosmoTotal`（会间接触发上述懒建或 Resources 扫描）。State 探针改为只读私有静态 `_cardsState/_cosmoState/_stylesState`：未建 ⇒ `state_loaded:false`、filter/visible=null；`CosmoTotal` 已从 state 删除。同理 interaction 不调 `PointerLayer.Instance`，只读私有静态 `_inst`；未创建 ⇒ `pointer_layer:null`。
- `DailyData` 的公开 getter 首次访问会触发它自己的静态构造函数做一次**只读**存档载入（`EnsureLoaded`，产品在其静态 ctor 里设计）；`TryDailyReset`/各领取/购买/弹窗调度一律不调。
- 反射只读私有字段名：`DeckRuntime._newDeck`、`CardProgress._owned/_lvl/_wild/_loaded/SavePath`、`Wallet._loaded`。产品改名 ⇒ 对应字段 null/omitted，不崩不猜；校准时要复核。
- 若读文件失败/被锁：`FileDigest.error` 记录，不重试写、不创建目录（除探针自己的 `WF_RUNTIME_DIR`）。

---

## 六、交互轨迹设计（真实输入 → 可观察影响）

### 6.1 输入注入仍归 runner，探针不写输入

真实鼠标/键盘/滚轮/拖拽由 `wf_runtime_run.py`（`move/click/down/up/drag/wheel/key`）外部注入；探针只读 `UnityEngine.Input` 与产品只读 getter。`inputs.jsonl`（runner 写）给「注入了什么」；`interaction_trace.jsonl` 给「游戏内看到的指针状态/命中/位姿」；`domain_state_collection.jsonl` 给模型前后与持久化；`runtime_trace.jsonl`/snapshots 给注册节点稳定属性；截图/`wf_pixdiff` 给观感。四类按时间戳/marker 对齐。

### 6.2 拖拽（卡组编辑 P0）

- **拖卡入组**：runner `drag` 从池格到卡组栏。interaction 热态逐帧输出：`deck_editor.card_ghost`（ghost 根）、`card_drag_node`（跟手父节点 `_cardDragNode`）、`drag_pieces[]`（`_dragPieces` 每条 t 的位姿/offset/queue）、`dragged_pool_card`（池卡是否仍 active/位姿）、`drag_pieces_count`、`drag_auto_scroll_delta`、`scroll_pool_px/deck_px`、`pointer_layer`、`pointer`；底座 watch 同时采 `poolcnt_*`、`row_*`、`foot_cnt`、`foot_done_t` 的 alpha/x/y/scale；state 采 `deck_editor.deck.card_entries`、`row_visible`、`dirty`、`notice`。预期判据（校准后写阈值）：起拖阈值后 ghost 出现并跟手；松手后 ghost 消失、计数/行/费用曲线变化、dirty=true；边缘拖拽时自动滚动 px 增长；不合规则不增卡且有错误提示/横幅（notice/日志）。
- **拖出删牌**：同上，从卡组行到卡池/栏外；观察 `_dragPieces` 起始、行副本数变化、`card_entries` 减一、dirty/notice。
- **拖动卡组行重排**：`UiDraggingForTest/drag_slot_view/drag_row/row_drag_armed/row_drag_detached_id`；`UiRowDragTo` 是产品自检驱动方法，探针不调用；真拖由 runner 注入。
- **点击/右键**：`pointer_event.down/up` 带 button（left/right/middle）、坐标、当时 hovered 对象；`interaction_sample.pointer.buttons.right` 可见右键态；右键加牌结果看 snapshot/state（本探针不拦不记产品内部「右键识别」分支，只给输入+结果）。
- **拖动卡背（Cosmetics 页）**：`cosmetic_dragging`、`cosmetic_preview_active`、`cosmetic_preview`、`card_ghost`/`_dragPieces`（若有）逐帧；本轮场景未包含拖卡背（P2）。

### 6.3 hover / 点击

`PointerLayer.HoveredButton` 变化发 `pointer_event`；sample 的 `pointer_layer.hovered` 给当前对象（自绘命中节点名，如 `CardHit_3`/`CardHit 1`/`Generic UI Button`/`ArrowHit Right`），配合 `DeckRuntime.UiHoverKeys()` 看编辑器悬停键集合。悬停引起的视觉（描边/着色/换图）由稳定 snapshot 的 ImageQuad sprite/tint/材质或交互期间的截图看；逐帧 tint 不在本探针范围（底座 watch 可对已注册节点取 tintA，但卡片子树未逐一注册）。

### 6.4 滚动

- 通用底座 watch 可在指定时长内采注册节点（如 `b.col.cards.cell[0..5]`）的 x/y/scale/alpha 曲线（注意滚动重建可能销毁/换父旧引用）。
- interaction 的 `scrolls[]` 逐帧给 MenuScroll Offset/Velocity/Dragging/owner；点击/滚轮/拖滚动条均体现在 Offset 变化；滚动中 `scroll_active=true` 保持热态尾随。
- state 的 `collection.cards.scroll_offset/velocity/max_offset`、`visible{count,head_ids,ids_fnv1a64}`、`cell_count/created_last_refresh` 给滚动后可见集合/重排/复用证据。原版 RecyclableScrollRect 的惯性参数不同源，对拍时按各自模型解释（D4 `MenuScroll` 非 UGUI RecyclableScrollRect）。

### 6.5 右键/键盘/跨重启

- 右键：见 6.2；真实注入 `button=right`。
- 键盘：interaction 只读 esc/enter 按下态；state 读 `name_editing/name_buffer/edit_kind`；具体字符/IME/剪贴板需 `wf_type.py`/`wf_key` 真实注入 + state 文本/节点 Label 验证（本轮不写输入脚本，只留边界）。
- **跨重启回载协议**（持久化 P0）：必须**两次新进程**、同一隔离存档根：
  1. Pass A（`deck.save_discard_reload.json`）：启动新进程 → 记录 `meta/state(startup)` 的 `storage.deck_file` 指纹与 `deck_editor`；编辑→保存/丢弃→验证 `deck_event(dirty/notice)`、`log([Deck] 已保存…)`、`storage.deck_file.fnv1a64` 变化、`library_decks` 中目标 DeckId 的 `card_ids/card_entries`；结束时 runner 杀进程。
  2. Pass B（`deck.reload_after_restart.json`）：再起新进程 → 打开收藏/卡组/编辑 → 对比 `state.deck_editor.deck`（逐张 `card_ids/card_entries`、`name`、`deck_id`、`cardback_id`、`warlord_id`）、`library_decks` 与 UI 行快照；`storage.deck_file.fnv1a64` 应与 Pass A 保存后的值一致。
  3. 奖励领取：同进程用 state 前后（wallet/ledger、daily/campaign 落盘字段、forge 内存字段、`storage.*` 指纹）；跨重启验证 Forge 归零（纯内存现状）、Campaign/Daily/Wallet 是否回载。
- **隔离档前提（当前阻断）**：产品 `SaveCenter.OverrideRoot`、`DeckStore.OverridePath`、`CardProgress.OverridePath`、`DailyData.OverrideDir` 是静态字段；`wf_runtime_run.py` 的 `env` 只能传环境变量，且本轮检索 `RuntimeProbes`/产品没有这些 override 的 Player 环境变量入口。**任何状态变更场景（deck.save_discard_reload、rewards.tabs_claim、deck.editor 的编辑）在补上隔离档启动方式或手动备份恢复+hash 核对之前只允许 dry-run**；这属于后续工具/启动入口准备工作，不在本白名单内改动。

---

## 七、数据来源边界（哪些能对原版、哪些只算复刻 L2）

| 区域 | 原版真值可采性（判断） | 复刻数据来源 | 可写的结论 |
| --- | --- | --- | --- |
| 收藏窗/卡片详情/奖励前三页的 UI 结构、文本、几何、材质 | 原版离线客户端可作 L3；被离线 mod 改的面不作 vanilla；卡片/卡组动态实例路径需校准 | 复刻自绘 UI；键表读真实节点 | L3 观察 / L4 仅对未改且校准成功子件；复刻可 L2 |
| D2 入场动画（张牌已采，风格未采） | `ShellOracleProbe` 只读原版运行（mod 化环境）；张牌已有 L4，风格待新采 | `ShellTraceProbe`/`wf_shell_diff.py` | 张牌：已有 L4；风格：仅登记过、未采，不算覆盖 |
| 拖拽/右键/hover/滚动/抽屉滑动 | 原版 uGUI 侧需独立只读 oracle（本轮没写）；离线 mod 的 ScrollTuningProbe/DeckPerfProbe 等会改行为 | 本文件 interaction + 底座 watch | 复刻 L2 运行证据；原版对照待补 |
| 卡牌拥有/等级/万能卡/异画制作 | 原版在服务端 Inventory/CardTier；数值表多在远端不可得 | `CardProgress` 本地适配；NeedCopies/NeedGold/Points/XpAward/万能卡 99 等为复刻口径 | 只做复刻 L2 功能/持久化；不与原版数值 L4 |
| 卡组名/卡牌列表/保存/校验/上传 | 原版服务器 UploadDeck 不可复现；离线 `DeckSaveProbe` 可观测 TrySave/Validate/Upload 但本轮无新数据 | `DeckLibrary`/`DeckRuntime` 本地 `WarpforgeDecks.json` | 保存/丢弃/回载=复刻 L2；原版结构只能 L0/L3 参考 |
| 金币/水晶等钱包 | 原版货币在服务端；离线有修改器不纯 | `Wallet` 🔶 自建本地账本（SaveCenter `_ours_Wallet`，起始 2000） | 仅复刻 L2；不与原版余额对拍 |
| Missions/登录/骷髅/周常/每日奖励/连登 | 原版任务/奖励配置在远端 Title Data，离线为假服务端自造 | `DailyData` 🔶 自建数据；部分写 `DailyData.StorePath`，周常/连登等部分纯内存 | UI 结构可 L3/L4 参考；数值/进度/领取只复刻 L2；连登页/DailyStreak 自建无原版对照 |
| Forge 锻造 | 原版 ForgeHandler 全在远端；离线 OFF-212 满级是注入，不是 vanilla | `ForgeData` 🔶 自建 **纯内存**；50 档曲线/奖励/初值自选；已知无 SaveCenter 落盘 | 仅复刻 L2 会话内；重启归零属产品现状/风险，不是通过的持久化 |
| Campaign 战役 | 原版只 UM 47 节点表（SO）本地可得；进度/领取在服务器 | `CampaignData`：UM 47 节点原版表+本地进度；其余 12 阵营节点/点数规则 🔶 自选；进度本地落盘 | UM 表/静态可 L0；运行进度只复刻 L2；其他阵营只复刻 L2 |
| 奖励 Common RewardWindow/红点 | 原版 RewardService/RedDot 在服务端；离线多处被 mod 改（CurrencyDrawer/BoosterNoInventory 等） | 复刻 `RewardWindow`/`BadgeWiring` 等；本轮未注册 | 暂记缺口；将来只 L2 或 L3 观察 |
| 开包/选秀/头像/头衔 | 原版线上/离线 mod 改；选秀奖励按用户裁定不做 | 按产品现状 | 超出本轮注册；B-REW-15 记 N/A by user ruling |

---

## 八、场景模板（`Unity/工具/wf_runtime/scenarios/collection/`，8 个，全部 `calibrated:false`）

所有 `xy`/`xy2` 占位 `[0,0]`；每个 `click/wheel/drag` 带 `_calibrate` 说明目标控件；每个 snapshot/watch 步骤带按端 `targets_by_side`（replica 直接列语义键；oracle 为同键候选选择器）。顶部 `_calibration_notes` 写夹具/隔离/限制。**未校准前 runner 拒绝非 dry-run**。

| 文件 | 覆盖 ID（B 调查） | 模板内容（稳定快照 / watch / 输入） | 优先级 |
| --- | --- | --- | --- |
| `collection.open_tabs.json` | B-COL-01/02/03/11/13 | 5 次 snapshot（打开壳/张牌/美容品/风格/卡组），1 次切页 watch（decks→cards 高亮/标签 alpha/x/scale），4 次点击切页 | P0 |
| `collection.cards.scroll_filter.json` | B-COL-02/04/05/06/07/08/09 | 5 次 snapshot；2 次 watch（前 6 卡格滚动 x/y/scale；Card Filters 抽屉 x/y/activeSelf）；1 滚轮、开关筛选、点 Owned、Clear filters（含右键无） | P0 |
| `collection.styles.enter.json` | B-COL-13/14 | 1 次风格页稳定快照（17 键）；动画字段 `_d2_animation_capture` 指 D2 `wf-shell-trace/1`（未采，需先证实原版同走 `CollectionCard.AnimateIn` 与格数/参数） | P0（D2 低成本下一步） |
| `card.detail.open_art_switch.json` | B-CARD-01/02/04/05/08/09 | 8 次 snapshot（打开前/详情稳定/换位后/右箭头两次/左箭头/文字隐/文字显）；1 次 watch（5 槽 x/y/scale）；真点卡、相关卡、异画左右箭头、眼睛钮 | P1 |
| `deck.editor.open_add_remove_drag.json` | B-DECK-08/09/10/12/13/14/16/20 | 6 次 snapshot（卡组页/列表/打开编辑器/右击后/拖入后/拖出后）；3 次 watch（右击计数/行；ghost+计数；ghost+计数+行+池计数）；真右键、两次真 drag；131 键覆盖 | P0 |
| `deck.save_discard_reload.json` | B-DECK-19/20/21/23 | 7 次 snapshot（编辑前/加一张后/Done 后回收藏/重开/拖出后/Back 确认窗取消/确认丢弃）；无 watch（时序看 state 的 deck_event/log/notice + 文件指纹）；真右键、drag、Done、Back、确认窗两键 | P0（需隔离档） |
| `deck.reload_after_restart.json` | B-DECK-20/21 | 新进程只读回载核对：2 次 snapshot（收藏卡组页、编辑窗回开后的卡名/张数/行/费用曲线/池计数），无 watch；与上一文件组成 pass A/B | P0（需隔离档） |
| `rewards.tabs_claim.json` | B-REW-01..11 | 6 次 snapshot（Missions/Campaign/点节点后/Forge/Claim 后/DailyStreak）；2 次 watch（切 Campaign、切 Forge 的页签高亮/标签/红点 alpha/x/scale）；点战役可领节点、锻造 Claim、切四页签；160 键覆盖 | P1（需隔离档） |

**场景目标键核对（静态）**：对 8 个模板里所有 `replica` 目标键逐一比对 `CollectionProbeMap` 注册清单 ⇒ **0 个未注册键**；每个 watch 步骤 oracle/replica 键逐字一致（同键对齐）。模板步骤数：35 / 40 / 10 / 55 / 50 / 65 / 21 / 44。

**oracle 侧候选说明**：`targets_by_side.oracle` 由 `KNOWN`（B 调查/原版 prefab 实证名：`Collection Menu Variant`、`Content Area`、`CardsTab`、`Card Filters`、`Cosmetic FIlter`、`Card Displayer Menu For Menu`、`Card Display`、`Deck Editing Menu`、`Rewards Base Submenu Variant`、`Missions Tab`/`Forge Tab`/`Campaign Tab`、`Daily Missions Holder`）+ 其余 `TODO_oracle/<slug>` 占位组成，每条附 `_note` 标 **L3 候选**。原版离线为 mod 化客户端；pooled/克隆节点（卡格、行、节点、按钮 clone）需要运行时树校准，可能要给 `ShellRuntimeOracleProbe` 增加按索引/子序选择或专门适配器（不在本文件白名单）。错误/找不到的 oracle 目标在 diff 里应记 unresolved/missing，不算通过。

---

## 九、缺口与未实现边界（诚实清单）

### 9.1 语义键未覆盖（真实存在但本轮不注册）
1. `DeckInfoPopup`（卡组详情：内容/五颗圆钮/费用曲线抽屉/卡背抽屉）、`DeckSelectionPopup`、`ImportDeckPopup`、`DeckPractice`/练习入口、`SplitDeck` 等——B-DECK-04/05/06/23/24/25。它们挡在「从卡组格进编辑器」的导航步骤上，模板用真鼠标占位坐标穿过；屏幕读值需后续补键或通用 tree 探针。
2. `DeckRuntime` 的卡背页格子/拖卡背预览子件/编辑器卡背筛选格、ban 徽标/空槽/空提示、卡池逐层卡面（CardView 子树）、`_cardWindow` 放大详情。
3. `CardDetailPopup` 的 `CraftConfirmPopup` 内部两钮、`CardDisplayLevelUp` 动画节点、`EffectList` 子元素当前未注册；升级/制作/Craft VFX 粒子/音效。
4. 通用 `RewardWindow`/`RewardInfo`/`ItemDrawer`、`CampaignRewardWindow`、`DailyRewardPopup`、`DailyStreakPopup`、任务/奖励格各态 sprite、`RewardProgressBarPanel` 填充。
5. `DraftModeWindow`、`BoosterPackOpenWindow`、开包/选秀状态、`ItemDisplayWindow`（卡背大图）、`WhereToGetCardsPopup`、AvatarTab/TitleTab/Border。
6. 红点 `UiBadgeNotification` 的逐帧 alpha/计数补间：注册了 `.badge` 节点，但本轮没有 watch 模板针对红点；产品源缺陷（CollectionBadge 无 provider 恒隐等）仍是产品口径问题。

### 9.2 专用探针未实现/限制
- 原版侧等价只读专用探针（oracle 的交互轨迹/状态适配器）**未编写**（不在复刻白名单）；原版 UI 是 UGUI，机制不同，将来应另写 oracle 侧或在 B 调查推荐只读探针（`DeckSaveProbe`/`AltArtProbe`/`CampaignIconProbe` 等只读部分）上扩展；离线 mod 改过的行为不算 vanilla。
- `wf_runtime_diff.py` 不读 `wf-interaction-trace/1`、`wf-domain-state/1`、`deck_event`、`log`；后续需要专用适配器/断言器（按 marker/检查点对齐 state，按同一组规则判集合/阶段）。本轮没改 Python 工具。
- 搜索框真实键盘/IME 输入、ESC 保存/确认窗 ESC 无效、粘贴导入：runner 只有 `key` token（`wf_click.py key`），没有通用逐字 Unicode/IME；需要校准后写真实键盘脚本（`wf_type.py`）或扩 op；本轮仅留占位/边界，不在模板里硬编。
- 写失败注入（只读/磁盘满/权限拒绝）、杀进程强制退出中途写、损坏存档恢复：探针能读 `SaveCenter.LastWriteOk/LastWriteError`/`library.last_error`/日志，但本轮不写注入工具/不改产品。
- 隔离存档根：`SaveCenter.OverrideRoot` 等是静态字段、无 Player env 入口 ⇒ 状态变更场景实跑前必须先补隔离入口或备份恢复流程（工具/启动层，不在本白名单）。
- 逐帧 alpha 取子树首块 quad（非所有层）；逐帧 tint/材质/粒子/音频 / 截图扰帧不在 interaction 中做；工具提示 hover 未接。
- 卡面 T4 为用户口径偏离（全卡显示最高档）；即使原版卡框运行参数将来采到，也不应把框档差异当 bug；升级后可见框不变属现状，升级动画/文本/进度才是观察对象。
- 没有 Android 真机探针；`[RuntimeInitializeOnLoadMethod]` 在 Player/Editor Play 生效，Editor 批处理不触发（与底座同口径）。

### 9.3 运行验证未做（再次声明）
本轮没有任何游戏/Player/Editor 运行；以上键/节点目标均来自源码静态核对（头注列了文件与节点名）；真实运行可能出现：私有字段改名导致反射读 null、原版路径不匹配、`alpha` 不适用导致 watch error、存档夹具下键 unresolved、`wf_runtime_diff` 对新 JSONL 不支持等——都按「未决」报告并现场校准，不能以 typecheck/dry-run 当运行通过。

---

## 十、后续校准与验证顺序（等域复刻完成后）

1. **前置准备**：补 Player 隔离档启动入口/备份恢复脚本（真实档 hash 记录）；确认 `_cardsState/_cosmoState/_stylesState/_fltCellQuads/_fltCellLabels/_curveFill/_curveLabel/_newDeck/_dragPieces/_cardDragNode/_inst` 等私有反射字段名仍存在；确认真实 Player 里 `CollectionProbeMap.Installed && RegisteredCount==542`（可写只读 ping/诊断或在首次 snapshot 的 meta/控制台），`ShellRuntimeProbe` 与两专用探针按 env 开/关零影响对比。
2. **P0-a 收藏张牌页**：用 `collection.open_tabs` 校准主菜单导航/四页签坐标与复刻键真实解析；复刻先跑 L2 snapshot 看键命中率（预期 deck 页取决夹具）；然后 D2 补风格入场（改 `wf_shell_run` 或独立跑 `ShellTraceProbe`）+ `wf_shell_diff`；再跑 `collection.cards.scroll_filter` 采滚动/抽屉/筛选（复刻 L2）；原版侧另写/校准 oracle 目标或适配器后，同场景新采两边 → `wf_runtime_diff` + `wf_pixdiff`。
3. **P0-b 卡组编辑器**：隔离档下 `deck.editor.open_add_remove_drag`：先复刻 L2 看真右键/真拖的 interaction ghost/_dragPieces/计数/行/dirty 变化；校准右键目标卡（可加入、同名上限、费用分布可观察的一格）、拖入目标栏、拖出行；再 `deck.save_discard_reload`（pass A 保存→状态/日志/文件指纹→重开；再脏→Back Cancel/Discard；补 ESC 步骤）→ 新进程 `deck.reload_after_restart`（pass B）逐张比对；失败注入另做隔离夹具。原版侧可借 `DeckSaveProbe` 只读钩子/真鼠标校准，但原版保存是服务器 Upload，本地只能证状态机/UI，不冒称 L4 持久化。
4. **P1 卡牌详情**：`card.detail.open_art_switch` 选有异画且有相关卡的可制作卡；复刻 L2 读稳定窗/换位逐帧/箭头换画/文字显隐；原版候选 `Card Displayer Menu For Menu` 校准（注意离线 `CardWindowProbe` 会扩扇、`CardDetailDumpProbe` 有调试支，非纯 vanilla）；tooltip 真 hover、制作/升级确认与数值/VFX 另立场景和键。
5. **P1 奖励**：隔离档 `rewards.tabs_claim`：先复刻 L2 采 Missions/Campaign/Forge 结构、页签 watch、点可领节点/Claim 前后 state（wallet/wallet ledger、daily、forge、campaign、storage 指纹）；对 Campaign 只 UM 表做原版结构 L3 参考，自建数值不与原版线上对拍；红点/提示 3/s 补间与每日弹窗另补。
6. **P2/P3**：DeckInfoPopup/DeckSelection/Import/Export、卡背页与 ItemDisplayWindow、RewardWindow/CampaignRewardWindow、开包/选秀（奖励按用户裁定 N/A）、头像/头衔/边框归资料域；按需补键和场景。
7. **报告口径**：每轮新采、每轮写证据级别（复刻 L2 / 原版 L3 / 对齐 L4）、run 目录与 trace md5、键命中/unresolved 原因、私有反射字段存在性、探针关闭/开启零影响对照；永久不改 `外壳复刻账.tsv` 除非用户收尾授权（本轮未改）。

---

## 十一、命令与文件定位

```bash
# 类型检查（本轮结果：运行时 0 / 编辑器 0）
TMPDIR=/tmp/wfcheck_probe_collection bash d:/4/Unity/工具/typecheck.sh

# 模板仅规划（本轮 8/8 rc=0，不写盘不启动）
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both \
  --scenario D:/4/Unity/工具/wf_runtime/scenarios/collection/collection.open_tabs.json \
  --out-root D:/4/_tmp_view/runtime_probe/_dryrun_collection --dry-run
```

关键行号定位（本轮写入时）：`CollectionProbeMap.cs` 常量 L46-58；注册入口 L77-88；收藏 `RegisterCollection` L211-327；卡片详情 L333-376；卡组 L381-450；奖励 L613-739。`CollectionRuntimeProbeCommon.cs` JSON `CollectionProbeJson` L19；IO `CollectionProbeIo` L116-237；反射 `CollectionProbeReflect` L243-306。`CollectionRuntimeProbeInteraction.cs` 头部说明 L1-28；AutoBoot L67；Awake L81-150；`SampleTransform` L164；`Sample` L257-520。`CollectionRuntimeProbeState.cs` 头部边界 L1-28；`WriteMeta` L148；日志旁听 `OnLog` L185；`Update` L327；`FastWatch` L363；`WriteState` L420；`CaptureCollection` L537；`CaptureWallet` L792；`CaptureCampaign` L924；其余 Capture 至 L985。所有路径绝对根 `d:/4/`。

*本文只读设计 + 新增探针/模板；未启动任何游戏进程，未声称运行通过。*
