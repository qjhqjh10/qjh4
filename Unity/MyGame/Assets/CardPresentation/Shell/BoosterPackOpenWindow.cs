// BoosterPackOpenWindow.cs — §三 第 29 条 **A7**：商店的「Booster Pack Open Window」（**开包窗**）
//
// ============================ 出处（唯一正本） ============================
// **几何/结构**：`资料/阶段二_商店_原版规格.md` **§五·三**（+ 本节下面那张「层 × 场景 × 出现条件」表）。
//   复核命令：`python 工具/menu_dump.py bundle_menus_assets_all "Booster Pack Open Window" --depth 9 --relative`
//             （绝对矩形 1920×1080 · 左上原点 · y 向下）
// **窗口字段**：MB `assets_full/bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_9012570135841684515.json`
//   —— 原样抄进 `Create()`：`type = 0 (Fullscreen)` · `windowsPlacement = 5 (Canvas)` ·
//   `closeOnESC = 0` · `updateNavPanel = 0` · `extraScaleSmallScreen = 1.0` ·
//   `timeToShowHelpText = 10.0` · `useQuickOpenProtection = 1` · `closeAnimation = "Booster Window Close"`。
//   ⚠️ **这一扇是 `Canvas(5)` 不是弹窗 `Popup(15)`** —— 与 `BoosterInfoPopup` 的 `World(10)` 也不同，三扇各自实测、别互推。
// **行为**：**原版反编译方法体**（第一权威，`d:/2/tools/decomp_full/`）：
//   `BoosterPackOpenWindow__{Initialize,OnEnable,BoosterPackOpen,CardOpened,ToggleTextHelper,Update,CloseButtonClick}.c` ·
//   `CardInBoosterPack__{Initialize,ChangeState,UiColliderOnClick,TryHighlightCardback}.c` ·
//   `CardInBoosterPack._WaitForSpinAnimationEnd_d__26__MoveNext.c` · `BasicCardUI__{SetRawCardData,ToggleNewCardBadge,ToggleCarUpgradeIfNeeded}.c` ·
//   `BoosterPackBackground__Initialize.c`。逐条落地见下面每个方法的注释。
//
// ============================ 🔴 5 张卡的位姿：**从原版 clip 里读出来的** ============================
// `Booster Window Open`（0.617 s，`menus_assets_all` 的 `AnimationClip_5911697182262325120`）**末帧**：
//   · 5 张 `Booster Animation Parent/Cards/CardInBoosterPack UI n` 的 **localScale = 151**
//     （`m_ScaleCurves`，t=0.217 时是 157.5815、t=0.617 收到 151）；
//   · 它们的 **x = −730 / −360 / 0 / +360 / +730**、**y = 0**、**z = 129**（`m_FloatCurves`，t=0.617 那批单键）。
// `Booster Window Close` 里同样 5 条 scale=151（起手就是停住的位姿）⇒ **两处互证**。
// 🔴 **2026-12-27 会话457 就地订正**：上面那组 `m_LocalPosition` 单键（−730/−360/0/360/730, 0, 129）在 Open 与 Close 里都恒定，
//   是**死曲线**；运行期有效的是 `m_AnchoredPosition`（Close 的**起始键** = Open 的**末帧**，逐值相同）：
//   UI1..UI5 末帧 = (−425,210) (0,318) (425,210) (−212.5,−338) (212.5,−326)，并叠成高低错落的扇形（视觉从左到右 UI1上/UI4下/UI2上/UI5下/UI3上）。
//   Open 曲线表与插值 → `BoosterPackAnim.WindowOpenAnchor`；`Advance` 按它写 slot.localPosition。Build 当下仍铺旧平铺位（既有 Editor 几何断言 B98A5/B98A8/ShopScene 在 Build 后立刻量），
//   第一次 `Advance`（真实运行时首帧 Update，早于渲染）才落到原版 prefab 静止态/开播曲线。
// 换算到画布 px：`Booster Animation Parent` 的 `m_LocalScale = **0.876259982585907**`（RT 实测）
//   ⇒ 卡心 x = 960 + {−730,−360,0,360,730} × 0.87626 = **320.33 / 644.55 / 960.00 / 1275.45 / 1599.67**，
//     卡心 y = **540**（`Booster Animation Parent` 矩形 910,490→1010,590 的中心）。
//   ⇒ 卡单位 → px 的系数 `CardK = 151 × 0.87626 = **132.3153**`。
// 🔴 **原版那 5 张卡的 `m_SizeDelta` 是 2.5437×3.3686**（模板位、**动画驱动**）；卡本体是它子节点 `2DCard` 的
//   **2.0927×3.3313** —— 与 `CardView.Width/Height` **逐位相同**（那也正是工程里 `CardView` 的尺寸来源）。
//   ⇒ 画出来 **276.90 × 440.77 px**。**不要**拿 2.5437 去算（那是容器，不是卡）。
//
// ============================ 层 × 场景 × 出现条件（**每一格都有出处**） ============================
// | # | 层（原版节点名） | 矩形（根 1920×1080 · 左上原点） | 什么时候出现 |
// |---|---|---|---|
// | ① | `Booster pack Background` | −100,−100 → 2020,1180（**2120×1280**，四周出血 100） | 恒。`Image.m_Sprite = **0**`（运行期赋图）⇒ 原版画出来就是**一块纯色**（`m_Color` = 白）。有传奇 ⇒ `BoosterPackBackground.Initialize(true)` 把颜色换成 `thereIsALegendaryCardbackgroundColor` = **(1.51358,0.45948,0,1)** |
// | ② | `Booster Animation Parent` | 910,490 → 1010,590（100×100） | 恒（`scl 0.87626` · `z −202`） |
// | ③ | `Cards` | 同 ② | 恒（自有 `Canvas`：`m_OverrideSorting = 1` · `m_SortingOrder = 2` ⇒ **画在背景之上**） |
// | ④ | `CardInBoosterPack UI 1..5` | 动画末帧见上 | 恒 |
// | ④a | `Cardback Shadow SDF` | 2.92×3.81 卡单位 | `ChangeState(1)` ⇒ **翻之前** |
// | ④b | `Cardback` | 2.17×3.14 卡单位 | 同上（`ToggleCardBack(true)`） |
// | ④c | `2DCard`（卡面） | 2.0927×3.3313 卡单位 | **翻开之后** |
// | ④d | `Card Ready for level up` | 1.78×2.74 @ (0,+0.02)（父 = `CardUI`） | 出厂 **INACT**；翻开后 = `BasicCardUI.ToggleCarUpgradeIfNeeded` → `CardServices.CheckForCardUpgrade(card)` |
// | ④e | `New Card Badge`（+ 子 `Text`） | 1.21×0.39 @ (0.32,1.14)、锚 (0,0.5) | 出厂 active **但 `SetRawCardData` 一进来就关**；翻开后 = `ToggleNewCardBadge(GetOwnedCount(card) **== 1**)` |
// | ④f | `Ban Icon`（+ 子 `Banned Text`） | 锚 (.1,.5)-(.9,.5)、`sd (0,2.23)`、`preserveAspect` | **恒不显示**：`BasicCardUI.SetRawCardData` 末尾 `SetActive(bannedIcon, **false**)`，而翻牌链**从不** `ToggleBanned` |
// | ⑤ | `Tap to discover` | 1156.67,977 → 1865,1080 | **开窗先关**；停手 **10 s** 后淡入（`Update`） |
// | ⑥ | `Tap to close` | 同 ⑤ | **5 张全翻开**后出现（`CardOpened` 里 `cardsLeftToOpen` 归零 ⇒ `SetActive(true)` + `DOScale ×1.1` 0.4 s OutBack） |
// | ⑥b | `Tap to close/Collider` | −534.74,−204.55 → 3318.35,2027.98（**盖满整屏**） | 跟 ⑥ 一起 ⇒ **点哪儿都关** |
//
// ============================ 🔴 我们挑的 / 缺口（逐条出声，红线：不许静默失败） ============================
//   · **卡包内容是我们编的**：原版是服务端 drop table（`Booster Pack Ultramarines` SO 的 `dropTableItems` 指着 `DT Ultramarines All R2+` / `DT Ultramarines All`；原写「两张**没导出来**的掉落表」）
//     ⚠️ 2026-10-28 订正（B93_Q8 现核）：**不成立** —— 34 份 `DT *` + 11 个 Booster 容器都在 `assets_full`（`bundle_menus_assets_all` / `bundle_cosmeticsso_assets_all` / `bundle_duplicateassetisolationso_assets_all`），之前因**文件名带空格**漏检；判别字段 = `cantBeRandomlyCreated`（过滤已接进 `RollPack`）。
//     我们按**同一份 SO 的出厂文案**定规则：「Contains 5 cards for the Sautekh army.」
//     + 「At least one of the cards is guaranteed to be Rare or better」
//     ⇒ **5 张 + 至少 1 张 rare/epic/legendary**，阵营按商品主图对（见 `ArmyOfArt`）。
//     🔴 **哪 5 张是我们挑的**（用 `System.Random(seed)` 定种子可复现；原版 `Initialize` 里那句 `ListExtensions.Shuffle` 是**无种子**的）。
//   · ✅ **翻牌动画已做（2026-10-17 · 界面线 T19）** —— 🔴 **就地订正（铁律 5）**：本行原来写
//     「**翻牌动画没做**：原版是 `Content` 上播 `Booster Opening - Card *` …… 我们直接换层」—— **不成立**。
//     现在按原版三份 clip 的**关键帧**用代码补间（`Shell/BoosterPackAnim.cs`）：翻牌旋转（含 ±40° 反向蓄力）、
//     `0.95` 压扁、`Content` 起手抖（±0.025 卡单位）、`EnableCardBackAnimEvent` 那一拍换层 + `localScale.x → -1`、
//     收尾 `ResetContentAnimation` 回 `Card Idle`（8 s 循环）。
//     ⚠️ **等价物**：原版是 legacy `Animation` 组件播 clip，我们**不能**直接播那 7 份 `.anim`
//     （路径/缩放/锚点都按原版 prefab 烤死，与我们的绝对 px 坐标系对不上）⇒ 采样表 + 代码补间，逐条标注在
//     `BoosterPackAnim.cs` 文件头。**没有 0.2 s 的 `CrossFade` 交叉淡入**（我们只播一条、没有混合层）。
//   · ✅ **稀有度相机抖已做（等价物）**：`contentByRarities[i].shakes`（rarity 2 延迟 0.65 幅度 5 ·
//     rarity 3 延迟 1.0 幅度 40 · rarity 4 两条：延迟 0 频率 0.25 + 延迟 1.15 幅度 20 方向 z 10 衰减 0.5）。
//     菜单层**没有相机** ⇒ 抖的是**卡容器**（`Booster Animation Parent`）。⚠️ preset SO 本地没有
//     （`bundle_menus_assets_all/MonoBehaviour/` 搜 `"amplitude"` 只命中 5 份 `CardInBoosterPack`）
//     ⇒ `sustain/attack/decay` 的**缺省值拿不到**；时长 0.5 s / 8 Hz / 包络是**我们挑的**。
//     传奇第一条的幅度取 preset 缺省值 ⇒ **不抖**（不猜）。缺口与判据 → `BoosterPackAnim.cs` 文件头。
//   · ✅ **音效已接（2026-10-17 · 音效线 `W_G`）** —— 🔴 **就地订正（铁律 5）**：本行原来写
//     「`clickSound` / `newCardSound` / `openSound` / `closeSound` / 两段音频 cue **全在远端音频表里，本地没有** ⇒ 不播」
//     —— **不成立**。那几条 cue 全在 `bundle_soundcollection_assets_all` 里，逐个解出来了：
//     `CardClick 2`→`UI Click Card 2` · `New Card`→`New Card` · `Booster Pack Window Close`→`Cardshuffle out` ·
//     `Booster Pack Open Card Rarity 1..4`→`Cardflip_{Common,Rare,Epic,Legendary}` ·
//     `Booster Open *`→`Open_Cardpack_*`。表与播放口 → `Shell/WindowSounds.cs`（唯一一张表）。
//     落点：**拆包声**在 `Build()`（原版在 `BoosterPackVisualItem.Initialize`，那件东西我们没建 ⇒ 落点是我们挑的）·
//     **点卡声 + 稀有度声**在 `Reveal()`（原版 `UiColliderOnClick` + `ChangeState(3)`）·
//     **`newCardSound`** 跟 `IsNewCard`（= 角标那条，**当前恒假**，见下）·
//     **关闭声**在 `CloseFromTap()`（原版 `CloseButtonClick`，之后基类 `Close()` 还会再响一声默认关窗音）。
//     ⚠️ `BoosterPackVisualItem.openBoosterPack` 是我们**用 `Army` 反查**的（原版是那条 prefab 上的字段）；
//     映射表与判据 → `WindowSounds.BoosterOpenCue`。
//   · ✅ **`useQuickOpenProtection` 已做（2026-10-17 · T19）** —— 🔴 **就地订正（铁律 5）**：本行原来写
//     「没做 —— 时间源在批处理里不可靠」—— **不成立**。按 `BoosterPackOpenWindow__CalculateReOpenProtectionDelay.c`
//     逐句复刻（60 s 窗口 · 连开超过 4 次后每次 +0.15 s · 上限 2.0 · `<= 0.15` 按 0）：
//     `BoosterPackAnim.StepProtection`，时间源可注入（`Now`，批处理里换掉即可）。
//     它触发的就是 `CardInBoosterPack.ChangeState(4)` 的**卡抖动**（抖完才翻）。
//   · **快速开包 = 只有内部 API**（`QuickOpenAll()`）：原版 prefab 的整棵树**没有任何 skip / open-all 件**
//     （`menu_dump --depth 6` 实读；MB 字段里也只有 `useQuickOpenProtection`）⇒ **入口判据未定**，⛔ 不造按钮。
//   · ✅ **翻开之后再点卡 → 卡详情窗（原版 `CardInBoosterPack.CardClicked`）【已接】（2026-10-17 · T19 收尾）** —— 🔴 就地订正（铁律 5）：
//     本行原来写「**没接**（缺口）：我们的卡翻开后把命中区关掉了（`SlotHits` 失效）」—— **不成立**：现在 `Reveal` / `QuickOpenAll` 都**不再关** `SlotHits[i]`（那两句 `SetActive(false)` 已删）。
//     `OnSlotClick` 按状态分流：`Ready(2)` → `Reveal`、`Open(5)` → `OpenCardDetail`（原版 `CardClicked`）。
//     `OpenCardDetail` 走 `CardDetailPopup.Create(Manager)` + `ShowCard(Cards[i])`（= 菜单场景里那扇 `CardDisplayWindow`）；判据 → `判据/B117-WCARDTIER_开包卡档与点击.md`。
//   · ✅ **`OpenCardbacks` 那条 clip 不接是【对的】** —— 已查清（2026-10-27 `B9_W34FEED` 订正「用途未查清」）= `DeckGeneralInfoDemo.cardbacksAnimation`（0.25 s · Once · 卡背两层入场），消费者 = `Shell/PracticeModePopup.BuildCardbacks`（⛔ 与开包窗无关）。
//   · ✅ **背景 `Booster Window - Background Shake On Open`（0.9167 s）已接（2026-10-27 `B9_W20WIRE`）** —— 🔴 就地订正（铁律 5）：
//     原写「只动 `floatProperty1/2`、原版 shader 逻辑本地没有 ⇒ 没有等价物可依」**不成立**（`B8_AS` 已解出 `Shader Graphs/Nebula` 的 `_Distort_*`）。
//   · ✅ **垂直对齐已落（2026-10-16 · A712 阶段 2）**：`Tap to discover` / `Tap to close` 两条 TMP 原版是
//     `m_VerticalAlignment = **8192 (Capline)**` + `m_HorizontalAlignment = 4 (Right)`
//     ⇒ 两条都调 `MenuDraw.SetVAlign(…, Label.VAlign.Capline, HintR)`（横向那半走 `AlignRight`，本来就有）。
//     🔴 **就地订正（铁律 5）**：这段原来写着「我们统一按**框内居中**画（全工程口径）。差约四分之一行高，
//     **没实拍可对** ⇒ 标成近似」—— 那在 `Battle/Label.cs` 有 `SetVAlign` 之前是对的，**现在过期了**
//     （阶段 1 于 2026-10-15 落了逐档算式）⇒ 本笔落成真调用，**不再标「近似」**。
//     **字号 49.82 · 颜色 (0.5566,0.5566,0.5566,1) 是原版值**。
//   · **`New Card Badge` / `Banned Text` 的文案**：原版 prefab 里是**俄语占位**（`Новинка!` / `Запрещено`），
//     运行期由远端 I2 词条覆盖。按 `Daily Shop Tab` 的先例（葡语 `Atualiza em:` → 英文 `Refreshes in:`）
//     我们用英文并**记在这里**（`NewBadgeText` / `BannedText`）。
//   · **`Card Ready for level up` 的判据是我们的替身**：原版 `CardServices.CheckForCardUpgrade` 是服务端数据
//     ⇒ 用工程既有的 `CardProgress.CanUpgrade`（与「卡片详情窗」同一份）。⚠️ 我们的拥有数口径是**「给足」**
//     ⇒ **单看拥有数这一条，它本来是恒真的**（5 张卡都亮那对箭头；原版由服务端决定）。**如实标**。
//     🔴 **2026-10-12 就地订正（铁律 5）**：本行原来只说到「**恒真**」就完了 —— **已经变了**：
//     用户当天裁定「**默认最高级**」⇒ `CardProgress.Level` 的缺省 **1 → `MaxLevel`**，
//     而 `CanUpgrade` 的第一句就是 `l < MaxLevel` ⇒ **本作所有卡都判成满级、这一条现在【恒假】**
//     （那对箭头**本版永远不亮**）。⇒ 「恒真 → 恒假」是**同一裁定的必然后果，不是新缺陷**
//     （「默认最高级」的答案本来就是「没有卡能升级」）。⚠️ 层照建（`UpBadges[i]` 仍在），
//     只 `SetActive(false)` —— 将来口径若回到「可升级」，这一条自己就活了，⛔ 别删层。
//   · **`New Card Badge` 恒不显示**：判据 `GetOwnedCount(card) == 1`（这是你**第一张**）。我们的
//     `CardProgress.Owned` 默认就给足（≥ 卡组上限 + 9）⇒ 这一条**恒假**。层照建、如实说，**不是忘了做**。
//   · **粒子的位置/缩放是按推导来的**：原版把 `contentByRarities[i].particles` 实例化成 **卡的子物体**
//     （继承卡节点 `151 × 0.87626` 那个缩放）⇒ 我们给一个同比例的 `VfxAnchor`（`CardK / 108`）。
using System.Collections.Generic;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>原版 `BoosterPackOpenWindow`（商店买完卡包弹的那扇**开包窗**）。</summary>
    public class BoosterPackOpenWindow : GameWindow
    {
        // 队列档：**整带落在档案窗（`PlayerProfileWindow`，3150–3299）之下、顶栏（2986–2998）之上**。
        // 🔴 **2026-11-04（`B141-W28` · `B138 §4` 的 4-17 / 队列表三 #15）：整带 3170–3197 → 3122–3149** ——
        //    旧档 3170 落在**档案窗页带**里（`QPageBase = 3160`：Avatar 页 `Q` = 3170 · 格子带 3180–3299）⇒ 同号互压。
        // 🔴 **原版判据（2026-11-04 现读 Export 工程；⛔ 不是审计写的「同画布兄弟序」）**：两扇**不同画布**：
        //    · 本窗 = `5 (Canvas)` ⇒ `2 - Canvas Holder Above upper bar`（场景 `placement: 5` 锚点；合成它的根画布
        //      `Canvas_1077`／`Game UI` = `ovr 0` + `Default` 层，该 holder **自己不带 Canvas**）；档案窗 = `15 (Popup)`
        //      ⇒ `3 - PopUp Holder`（`placement: 15`），其 `Canvas_1075` = `m_OverrideSorting: 1` + `m_SortingLayerID
        //      1054366423` = `PopUps`（`TagManager` 第 8 条 / 索引 7 > `Default` 索引 0）⇒ **排序层索引压过 order**
        //      ⇒ 档案窗整棵**永远**画在本窗之上（同向：`m_Children` 里 1109 第 6、1121 第 7）。
        //    ⇒ 梯子要表达同一个先后：**本窗整带 < 档案窗最低一层 `QShade`(3150)**；落点写成表达式
        //      `PlayerProfileWindow.QShade − BandSize`（3122）—— 档案带一动本带自动跟，⛔ 别写死字面量。
        //    ⚠️ ① 3122 仍 **> 顶栏 2986–2998**（原版「在顶栏之上」那条不受影响；`A283`／`A307` 的旧号已过期）。
        //    ⚠️ ② 本带与 3120–3149 那一族**别的窗**（DeckInfo／Settings／Reward／Prompt…）共用号段 —— 它们与本窗
        //      **不可能同屏**（本窗 `type = 0 Fullscreen` ⇒ `OpenWindow` 走「全藏其余窗」那一支），与既有
        //      「互斥的窗共用号段」同一条前提（先例 = `AvatarTab.QCellOrderBase` 那段）。
        //    ⚠️ `Tooltip`（4077–4079）仍在之上，结论不变（`3199`／`3605–3607` 是历史留痕，⛔ 别当现状）。
        // 🔴 **本带 < `MainMenuRuntime.QNavHit`(3156)** ⇒ 不能再靠「压暗层档更高」吃左栏点击；改由类尾
        //    `BlocksLeftNav` 覆写成 `true` 显式声明模态（行为与改档前逐字相同，判据见那一处注释）。
        // ⚠️ `public`（A47 接线批）：自检宿主要拿这两个档核「压暗命中区档 = 压暗层那一档且严格 < 本窗内容命中区最低档」（`MenuDraw.ShadeRuleOk`）；`QCloseSurface = QBase − 1` 那号已删（压暗层命中区必须落在自己那一档）。
        public const int QBase = PlayerProfileWindow.QShade - BandSize;   // 3122（= 3150 − 28）
        const int BandSize = 1 + 5 * CardStride + 2;                     // QShade + 5 张卡 + QHint/QHintHit = 28
        public const int QShade = QBase;          // 3122 整屏背景（纯色）—— **「点哪儿都关」那一层也用它**
        public const int QCard = QBase + 1;       // 3123 起，**每张卡 5 档**（见 CardStride）
        const int CardStride = 5;                 //   +0 卡影SDF · +1 卡背 · +2 卡面 · +3 角标 · +4 命中区
        public const int QHint = QCard + 5 * CardStride;   // 3148 两段提示字
        public const int QHintHit = QHint + 1;             // 3149 `Tap to close` 那个节点自己的命中区

        // ============================================================ 真值（MB / RT / clip）

        /// <summary>`Booster pack Background`（四周出血 100px）。</summary>
        static readonly PxRect BgR = new PxRect(-100f, -100f, 2020f, 1180f);
        /// <summary>常态背景色 = 那张 `Image` 的 `m_Color`（实读 `(1,1,1,1)`）。</summary>
        static readonly Color BgNormal = new Color(1f, 1f, 1f, 1f);
        /// <summary>有传奇时的背景色 = `BoosterPackBackground.thereIsALegendaryCardbackgroundColor`。
        /// ⚠️ 红分量 **&gt;1**（原版就是 HDR 值，不是抄错）。</summary>
        static readonly Color BgLegendary = new Color(1.513579f, 0.459480f, 0f, 1f);
        /// <summary>🆕 会话469（SHELL-SHOP-012 余项）：Nebula 材质**取不到 / shader 不支持**时的纯色回退色。
        /// 出处 = 原版实拍 idle 底幕左区 (20,250)-(280,800) 均值 RGB(45.5,5.3,55.2)/255（`报告/会话461` §8.5，Gamma 显示口径）。
        /// 只在原版 Nebula 挂不上时生效（正常 Player 走不到）；替代此前保留的出厂白底（`BgNormal` 白），不伪装成 Nebula、不改任何 Nebula 参数。</summary>
        public static readonly Color NebulaFallbackColor = new Color(45.5f / 255f, 5.3f / 255f, 55.2f / 255f, 1f);

        /// <summary>`Booster Animation Parent`（100×100，中心 = 屏心）。</summary>
        static readonly PxRect AnchorR = new PxRect(910f, 490f, 1010f, 590f);
        /// <summary>`m_LocalScale` 实测。</summary>
        const float AnchorScale = 0.876259982585907f;

        /// <summary>`Booster Window Open` 末帧：5 张卡的 x（父级局部单位）。</summary>
        static readonly float[] CardX = { -730f, -360f, 0f, 360f, 730f };
        /// <summary>`Booster Window Open` 末帧：5 张卡的统一 `localScale`。</summary>
        const float CardScale = 151f;
        /// <summary>卡单位 → 画布 px（= `CardScale × AnchorScale`）。**别在别处再乘**。</summary>
        public static float CardK { get { return CardScale * AnchorScale; } }     // 132.3153

        /// <summary>卡本体（`2DCard`）—— 与 `CardView.Width/Height` 逐位相同。</summary>
        const float CardW = 2.0927f, CardH = 3.3313f;
        /// <summary>`CardUI` 那个容器（**不是卡本体**，别拿它算卡面）。</summary>
        const float ContainerW = 2.5437f, ContainerH = 3.3686f;
        /// <summary>`Cardback` / `Cardback Shadow SDF` 的尺寸（卡单位）。</summary>
        const float BackW = 2.17f, BackH = 3.14f, BackSdfW = 2.92f, BackSdfH = 3.81f;
        /// <summary>`Card Ready for level up`：1.78×2.74 @ (0, +0.02)（父 = `CardUI`）。</summary>
        const float UpW = 1.78f, UpH = 2.74f, UpDy = 0.02f;
        /// <summary>`New Card Badge`：1.21×0.39 · 锚 (0,0.5) · `anchoredPosition (0.32, 1.14)`（父 = `CardUI`）。</summary>
        const float BadgeW = 1.21f, BadgeH = 0.39f, BadgeAx = 0.32f, BadgeAy = 1.14f;
        /// <summary>`Ban Icon`：锚 (.1,.5)-(.9,.5) ⇒ 宽 = 父宽 × 0.8；`sd (0, 2.23)`；`preserveAspect`。</summary>
        const float BanW = ContainerW * 0.8f, BanH = 2.23f;

        /// <summary>两段提示字的矩形与字号/颜色（原版 TMP 实测）。</summary>
        static readonly PxRect HintR = new PxRect(1156.67f, 977f, 1865f, 1080f);
        const float HintPx = 49.81999969f;
        static readonly Color HintColor = new Color(0.5566f, 0.5566f, 0.5566f, 1f);
        /// <summary>`Tap to discover/Text` 的**出厂原文**（原版 prefab 那颗 TMP 的 `m_text`）。
        /// 🔴 **2026-10-17（`A1756`）起上屏走词条** `MenuShop/BoosterPackOpening/TapToDiscover`
        /// （官方两列 = `Tap on the cards to discover` / `点击卡片进行探索`）。
        /// ⚠️ 这里是**属性**不是 `const`：自检（`Editor/ShopScene.cs`）读到的也要是**当前语档**的值
        /// （`const` 只能写死英文，中文档下那条断言会假红）。</summary>
        public static string DiscoverText { get { return Loc.T("MenuShop/BoosterPackOpening/TapToDiscover"); } }
        /// <summary>`Tap to close` 的**出厂原文**；词条 = `MenuShop/BoosterPackOpening/TapToClose`
        /// （官方两列 = `Tap to close` / `点击关闭`），规格同 <see cref="DiscoverText"/>。</summary>
        public static string CloseText { get { return Loc.T("MenuShop/BoosterPackOpening/TapToClose"); } }
        /// <summary>`Tap to close/Collider`：盖满整屏那块（`NonDrawingGraphic`）的矩形。</summary>
        static readonly PxRect CloseSurfaceR = new PxRect(-534.74f, -204.55f, 3318.35f, 2027.98f);

        /// <summary>`timeToShowHelpText`（MB 原文 **10.0**）：静止这么久 ⇒ `Tap to discover` 淡入。</summary>
        public const float HelpDelay = 10f;
        /// <summary>悬停放大系数（`CardInBoosterPack.TryHighlightCardback` 里的 `x1.1` 常量，
        /// 从 `GameAssembly.dll` 的 `_DAT_1834b31f8` 读出 = **1.1**）。</summary>
        public const float HoverScale = 1.1f;
        /// <summary>悬停补间时长（同族常量 `_DAT_1834b2dc8` = **0.3 s**）。</summary>
        public const float HoverTime = 0.3f;

        // ---- 角标文案（**原版出厂是俄语占位**，见文件头）----
        /// <summary>`New Card Badge/Text` 的出厂原文 = `Новинка!`（俄语「新品」）。</summary>
        public const string NewBadgeFactoryText = "Новинка!";
        /// <summary>我们显示的（英文）。</summary>
        public const string NewBadgeText = "NEW";
        /// <summary>`Ban Icon/Banned Text` 的出厂原文 = `Запрещено`（俄语「禁止」）。</summary>
        public const string BannedFactoryText = "Запрещено";
        /// <summary>我们显示的（英文；**这一层恒不显示**，见文件头）。</summary>
        public const string BannedText = "BANNED";

        // ============================================================ 状态

        public int Page { get; private set; }
        public int Index { get; private set; }
        /// <summary>这一包装的是哪个阵营（`CardDef.Faction` / `CardArmy` 枚举名 = `Resources/Cardbacks.json` 的 `defaults[].army` 键；空 = 全卡池）。
        /// 判据 → `ArmyOfOffer`（报价自带的 `ContainerArmy` 枚举整数优先，回落主图名表 `ArmyOfArt`）。</summary>
        public string Army { get; private set; }

        // ============================================================ 🆕 会话445（SHELL-SHOP-003）：真实已拥有容器的严格开包
        //   · 原 bug：`Create→Manager.OpenWindow(w)` 先触发 `Open→Build()`（Page/Index 还是 0/0），随后 `w.Show(page,idx)` 再 Build；
        //     真实容器在第一次 Build 被 `TryTakeOwnedCards` 扣掉、第二次 Build 库存 0 ⇒ 回退自拟 `RollPack`。
        //   · 修法：`Create` 出来的窗带 `_awaitingInitialShow`，`Open()` 只记成就/登记不 Build；`Show`/`ShowOwnedContainer` 设好真实 Page/Index 后**只 Build 一次**。
        //   · `ShowOwnedContainer` = 真实已拥有 Open 的专用严格入口：**只接受** `BoosterOpenOwned.TryTakeOwnedCards`（真实 `Inventories.Containers` 扣 1 + `BoosterTables.RollPackIds` 真容器五槽）；
        //     失败时该函数内部已保证不扣库存；本窗不生成任何自拟卡、不进入正常展示，并由调用方关闭 → 不谎报、不扣了又回退假包。
        //   · 既有自检/旧样例的 `AddComponent→Show(page,index)` 与无库存的 `Show` 仍走原行为（`_strictOwnedOnly=false`），不影响 B109_E2/B102PACK/B117 等。
        bool _awaitingInitialShow;
        bool _strictOwnedOnly;
        // 🆕 会话462 · 原版开包原生宿主最小 PoC（默认关）：只有 env `WF_BOOSTER_NATIVE_POC=1` 且宿主成功建立才为 true。
        // 为 true 时现役窗只保留业务 facade（选卡/真实库存/账/成就/Close/回商店），旧自建节点不建、旧 Update 不跑。
        bool _nativePocActive;
        /// <summary>只读诊断：本窗当前由原生开包 PoC 宿主呈现（实验）。默认 false。</summary>
        public bool NativePocActive { get { return _nativePocActive; } }
        // 🆕 会话453（N-05 · 🔶 自设计）：旧版已购容器专用严格入口直接注入的货架条 + 显式种子。
        //   只给 `ShowOwnedLegacyContainer` 用；普通 `Show` / `ShowOwnedContainer` 一进来就清空 ⇒ 既有路径逐位不变。
        bool _hasOwnedOfferOverride;
        ShopOffer _ownedOfferOverride;
        bool _hasOwnedSeedOverride;
        int _ownedSeedOverride;
        /// <summary>自检读口：本次 Build 是否经 `ShowOwnedContainer` 成功从**真实原版容器库存**开出。</summary>
        public bool OpenedFromRealContainer { get; private set; }
        /// <summary>自检读口：本次严格 Open 的目标原版容器 uniqueId（仅 `ShowOwnedContainer`；否则 null）。</summary>
        public string OpenedContainerId { get; private set; }
        /// <summary>自检读口：本次严格 Open 用的随机种子（普通/官方严格条 = `unchecked(Page*1000+Index)`，与 `BoosterOpenOwned.TryTakeOwnedCards` 一致；旧版已购注入条 = 调用方给的稳定种子）。</summary>
        public int OpenedSeed { get; private set; }
        /// <summary>自检读口：严格 Open 失败原因（成功/非严格 = null）。</summary>
        public string OpenFailureReason { get; private set; }

        /// <summary>最近一次开出来的那一扇（自检用）。</summary>
        public static BoosterPackOpenWindow LastOpened { get; private set; }

        /// <summary>取不到的图（出声用 —— 红线：不许静默失败）。</summary>
        public readonly List<string> MissingArt = new List<string>();

        /// <summary>这一包的 5 张卡（**我们摇的**，见文件头）。</summary>
        public CardDef[] Cards { get; private set; }
        /// <summary>哪几张已经翻开。</summary>
        public readonly bool[] Opened = new bool[5];
        /// <summary>还没翻开的张数（原版 `cardsLeftToOpen`，`CardOpened` 里自减）。</summary>
        public int CardsLeft { get; private set; }
        /// <summary>开窗到现在过了多少秒（原版 `Update` 里那个累加器）。</summary>
        public float TimeAlive { get; private set; }
        /// <summary>提示文字现在藏着吗（原版 `_helperTextHidden`）。</summary>
        public bool HelperHidden { get; private set; }

        /// <summary>自检用：每一格的节点 / 卡背 / 卡面 / 三个角标 / 命中区。</summary>
        public readonly Transform[] SlotNodes = new Transform[5];
        public readonly GameObject[] BackNodes = new GameObject[5];
        public readonly GameObject[] FaceNodes = new GameObject[5];
        /// <summary>🆕 会话469：每格 `2DCard` 里的 `CardView`（翻开激活后立刻 `RestampAfterActivationNow`，消掉 TMP 子网格退回队列 3000 的那一帧）。</summary>
        public readonly CardView[] FaceViews = new CardView[5];
        public readonly GameObject[] UpBadges = new GameObject[5];
        public readonly GameObject[] NewBadges = new GameObject[5];
        public readonly GameObject[] BanIcons = new GameObject[5];
        public readonly WindowButton[] SlotHits = new WindowButton[5];
        /// <summary>每格的粒子挂点（带 `CardK / 108` 的缩放，见 `BuildSlot` ④g）。</summary>
        public readonly Transform[] VfxAnchors = new Transform[5];
        /// <summary>自检用：翻牌时真正播出去的那 4 个粒子 prefab 名（按稀有度）。</summary>
        public readonly List<string> PlayedFx = new List<string>();
        /// <summary>自检用：`Tap to discover` / `Tap to close` 两个节点。</summary>
        public Transform DiscoverNode { get; private set; }
        public Transform CloseNode { get; private set; }
        /// <summary>自检用：整屏那块「点哪儿都关」的命中区。</summary>
        public WindowButton CloseSurfaceHit { get; private set; }
        /// <summary>自检用：背景那张 quad（量颜色用）。</summary>
        public ImageQuad BgQuad { get; private set; }

        // ============================================================ 🆕 T19：动画状态机（翻牌 / 抖动 / 快速开包）
        //
        // 判据与逐条出处 → `Shell/BoosterPackAnim.cs` 文件头（clip 采样表 + 反编译方法体）。
        // 原版那一套是 **legacy `Animation` 组件**播 clip；我们**不能**直接播那 7 份 `.anim`
        //   （路径/缩放/锚点都按原版 prefab 烤死：`Cards` 节点带 0.8763、卡节点 scale 151、
        //   而我们的坐标系是绝对 px、scale 1）⇒ **按同一份关键帧用代码补间**（等价物，逐条标注）。
        //
        // 状态号**照抄原版 `CardInBoosterPack.state`**（`CardInBoosterPack__ChangeState.c`）：
        //   0 = 无 · 1 = 卡背态（交互关）· 2 = 可交互 · 3 = 翻牌中 · 4 = 防连开抖动 ·
        // 🔶 自己设计（非原版）：自加状态号 `5 = 翻完了` · 原版翻完停在 3；5 只给我们自检读，⛔ 不是原版状态号（原版判据拿不到） · TODO(谁定的)｜原注：5 = **我们自己加的「翻完了」**（原版翻完之后 `state` **停在 3** —— `_WaitForSpinAnimationEnd`
        //       只把交互重新打开、不再改 state，再点走的是它后来加上的 `CardClicked` 监听）
        //       ⇒ 5 只表示「这一张已经收尾」（自检好读），⛔ 别把它当原版状态号。
        public enum CardState { None = 0, Back = 1, Ready = 2, Opening = 3, Shaking = 4, Open = 5 }

        /// <summary>每张卡的当前状态（原版那套号 + 我们加的 5）。</summary>
        public readonly int[] CardStates = new int[5];
        /// <summary>每张卡的 `Content` 节点（原版 `CardInBoosterPack > Content` —— 翻的就是它）。</summary>
        public readonly Transform[] ContentNodes = new Transform[5];
        /// <summary>开包 clip（`Booster Window Open`）播完了吗 —— 播完之前**点卡无效**（原版 state 1）。</summary>
        public bool WindowOpenDone { get; private set; }
        /// <summary>这一包的防连开延迟（`CalculateReOpenProtectionDelay` 的返回值；0 = 不抖）。
        /// 🆕 这一格**此前一直是缺口**（文件头旧注释写「时间源在批处理里不可靠」）——
        /// 现在按原版公式实现了，时间源可注入（<see cref="Now"/>）。</summary>
        public float ProtectionDelay { get; private set; }
        /// <summary>快速开包被调用过几次（内部 API —— 原版**没有**这个入口，见 `QuickOpenAll`）。</summary>
        public int QuickOpens { get; private set; }

        /// <summary>防连开的时间源（**可注入**：批处理里 `Time.unscaledTime` 可能不动）。
        /// ⚠️ 静态字段 —— 自检用完记得 `ResetReOpenProtectionForTest()`。</summary>
        public static System.Func<float> Now = () => Time.unscaledTime;
        static float _protLastOpen = float.NegativeInfinity;
        static float _protDelayState;
        static int _protCount;

        /// <summary>清掉防连开的跨窗口状态（自检用 —— 静态字段会跨 `Build()` 活）。</summary>
        public static void ResetReOpenProtectionForTest()
        {
            _protLastOpen = float.NegativeInfinity;
            _protDelayState = 0f;
            _protCount = 0;
        }

        // 每个窗口自己的时钟与逐卡状态
        float _openT;
        // 🆕 会话458：原版 `Booster Window Close`（0.56667 s 五卡依次下坠）——关闭请求后先播完再真正 Close()。
        bool _closing;
        float _closeT;
        /// <summary>自检/诊断：关包 clip 正在播（已经点了关闭但窗口尚未 Hide）。</summary>
        public bool WindowClosing { get { return _closing; } }
        /// <summary>自检/诊断：关包 clip 已播秒数。</summary>
        public float WindowCloseTime { get { return _closeT; } }
        readonly float[] _flipT = new float[5];
        readonly int[] _flipKind = new int[5];
        readonly bool[] _swapped = new bool[5];
        readonly float[] _idleT = new float[5];
        readonly float[] _shakeT = new float[5];
        readonly float[] _shakeDur = new float[5];
        readonly Vector3[] _slotBase = new Vector3[5];
        Transform _anchorNode;
        Vector3 _anchorBase;
        /// <summary>🆕 会话457：`Booster Animation Parent/Cards` 那一层（原版 `m_IsActive` 曲线在开包前 1/60 s 把它整层关掉）。</summary>
        Transform _cardsNode;

        // 稀有度相机抖（原版 `OverwriteCameraShakePreset.Play()`）—— 菜单层没有相机 ⇒ 抖**卡容器**（等价物）
        struct ShakeBurst { public float At, Amp, Decay, Z; }
        readonly List<ShakeBurst> _bursts = new List<ShakeBurst>();
        float _fxClock;

        // ============================================================ `Tap to close` 的闪烁（A426）
        //
        // 判据（原版）：`Booster Pack Open Window / Tap to close` 的组件表 = **`TextMeshProUGUI,Localize,
        // UIGenericEventCatcher,BlinkGraphic`**（`python 工具/menu_dump.py bundle_menus_assets_all
        // "Booster Pack Open Window" --depth 4` 实读）—— 那颗 `BlinkGraphic` 挂在该节点**自己**身上，
        // `graphic` 指向**同一个 GameObject 上那颗 `Graphic`**（= 那段字本身；36/36 个实例都是这个形状）。
        // ⚠️ `Tap to discover`（同一 rect 的兄弟件）**没有**这颗件 —— 别顺手给它也接一颗。
        // `(blinkSpeed, colorVariation) = (1.0, 0.5)` = 原版 `.ctor` 的两个立即数（36 个实例没人覆盖过）。
        // 公共件 = `Shell/BlinkGraphic.cs`（A315 建）—— ⛔ 别在这里再写一份公式。

        /// <summary>`Tap to close` 那段字上的 `BlinkGraphic`。`null` = 还没建过 ⇒ **没接**。**自检读它**。</summary>
        public BlinkGraphic Blink { get { return _blink; } }
        BlinkGraphic _blink;

        /// <summary>自检用：`Tap to close` 那颗字（闪烁写的就是它的 `color`）。</summary>
        public Label CloseLabel { get { return _closeLabel; } }
        Label _closeLabel;

        /// <summary>推一拍闪烁（由 `Update` 与 `AddTime` 同一拍调；批处理下没有帧循环 ⇒ 自检**直调**）。
        /// 🔴 **本窗就这一条时钟** —— ⛔ 别在别处再推一次（两处推 = 走两倍速）。
        /// <para>⚠️ **`Tap to close` 关着时不推**：原版那颗件挂在该节点自己身上，5 张没翻完时它不激活
        /// ⇒ `Update()` 根本不跑、**时钟冻住**，全翻开那一拍才从第 0 拍开始闪。我们挂窗根
        /// （理由见 `BlinkGraphic.cs` 文件头 ①）⇒ 这里**把这个可见后果收窄回原语义**。</para></summary>
        public void Tick(float dt)
        {
            if (_blink == null) return;
            if (_closeLabel != null && !_closeLabel.gameObject.activeInHierarchy) return;   // = 原版关着那一支
            _blink.Tick(dt);
        }

        /// <summary>接线（`Build()` 里调一次 ⇒ 重开一包 = 时钟归零）。
        /// `lb == null` ⇒ **解绑 + 静音**：那段字没建出来时上面刚报过一条，这里再报只是刷屏
        /// （⛔ 不是静默失败 —— 那种情况本来就没有东西可闪）。</summary>
        void BindBlink(Label lb)
        {
            if (_blink == null) _blink = GetComponent<BlinkGraphic>();
            if (_blink == null) _blink = gameObject.AddComponent<BlinkGraphic>();
            _blink.LogTag = "[BoosterPack]";
            _blink.blinkSpeed = BlinkGraphic.DefaultSpeed;          // 36/36 实例都是这一对
            _blink.colorVariation = BlinkGraphic.DefaultVariation;
            if (lb == null) { _blink.Silent = true; _blink.Bind(null, null, null); return; }
            var l = lb;                                             // ⛔ 别直接捕形参（两个委托要活到下一次 `Build()`）
            _blink.Silent = false;
            _blink.Bind(l.gameObject, () => l.color, c => l.SetColor(c));
            _blink.Restart();                                       // = 原版 `Start()`：取原色 + 时钟归零、**当帧不写色**
        }

        Texture2D Art(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            var t = CardArt.MenuUi(n);
            if (t == null && !MissingArt.Contains(n)) MissingArt.Add(n);
            return t;
        }

        // ============================================================ 开

        public static BoosterPackOpenWindow Create(WindowsManager mgr)
        {
            var go = new GameObject("Booster Pack Open Window");
            var win = go.AddComponent<BoosterPackOpenWindow>();
            win.type = WindowType.Fullscreen;                  // 实证 type = 0
            win.placement = WindowsPlacement.Canvas;           // 实证 windowsPlacement = 5（**不是 10 / 15**）
            win.closeOnEsc = false;                            // 实证 closeOnESC = **0**
            win.extraScaleSmallScreen = 1f;                    // 实证 1.0
            win.Manager = mgr;
            win._awaitingInitialShow = true;   // 🆕 会话445：Create 后必须由 Show/ShowOwnedContainer 先给真实 Page/Index，再唯一一次 Build（OpenWindow 的默认 Build 让路）
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open()
        {
            LastOpened = this;
            // 🆕 **2026-10-25（执行代理 `X18`）**：成就 `Ach_15`（`ContainersOpen`）——
            //   判据 §B-3 #7「开包窗 `Open()` +1」。**一扇窗 = 开了一个包**：
            //   唯一生产入口 `ShopTabPage.OpenBoosterPack` 每次 `Create` 一扇新窗再 `OpenWindow`
            //   （⇒ 每次购买各进一次这里）；`Show()` 只换内容、不再 `Open`（⛔ 别挪到 `Show`，
            //   那样一包换页/重建会重复计数）。
            //   ⚠️ 原版 `containerType = 1`（只数卡包）—— 本窗**只用来开卡包**（文件头），
            //   所以「进了这扇窗」就等于「开了一个卡包」，不再多一道容器类型判据。
            //   ⚠️ 对局外动作 ⇒ `GainAchievementOutsideMatch`（没有模式闸；`tut=1` 与它无关）。
            ProfileData.GainAchievementOutsideMatch(ProfileData.IdAchContainersOpen, 1);
            // 🆕 会话445：Create 而来且尚未 Show ⇒ 不在这里用默认 0/0 Build（否则真实容器先扣一次、Show 再 Build 落 RollPack）。
            if (_awaitingInitialShow) return;
            Build();
        }

        /// <summary>开哪一件（照 `BoosterInfoPopup.Show` 那条先例：先 `OpenWindow` 再喂数据）。
        /// 🆕 会话445：先设 Page/Index 再 Build；配合 `Open()` 的延迟 ⇒ 经 `Create→OpenWindow→Show` 也只 Build **一次**。</summary>
        public void Show(int page, int index)
        {
            Page = page; Index = index;
            _awaitingInitialShow = false;
            _strictOwnedOnly = false;
            _hasOwnedOfferOverride = false; _ownedOfferOverride = default(ShopOffer); _hasOwnedSeedOverride = false; _ownedSeedOverride = 0;
            Build();
        }

        /// <summary>🆕 会话445（SHELL-SHOP-003）：真实已拥有容器的严格开包入口。
        /// 先设真实 Page/Index，再只 Build 一次；卡只来自 `BoosterOpenOwned.TryTakeOwnedCards`（真实库存扣 1 + 原版容器五槽权重）。
        /// 返回 true = 成功开出来自真实容器的 5 张；false = 无库存/非真实条/摇表/扣减落盘任一步失败（`OpenFailureReason` 非空，内部不扣或已回滚，不生成自拟卡）。</summary>
        public bool ShowOwnedContainer(int page, int index)
        {
            Page = page; Index = index;
            _awaitingInitialShow = false;
            _strictOwnedOnly = true;
            _hasOwnedOfferOverride = false; _ownedOfferOverride = default(ShopOffer); _hasOwnedSeedOverride = false; _ownedSeedOverride = 0;
            Build();
            return OpenedFromRealContainer;
        }

        /// <summary>🆕 会话453（N-05 · 🔶 自己设计，非原版）：**旧版已购容器**的严格开包入口。
        /// 旧 7 个变体（传奇/扩展）不在新生产货架 13 件里 ⇒ 不能按 Page/Index 取条；这里把 `BoosterOfferShelf.Build()` 里同 id 的真实容器条直接喂进来。
        /// 与 <see cref="ShowOwnedContainer"/> **同一条严格消费链**（`_strictOwnedOnly=true` ⇒ `BoosterOpenOwned.TryTakeOwnedCards` → `BoosterOpenLedger.TryOpenRealContainer`，
        /// 扣真实库存 1 + 官方 `booster_tables.json` 原容器五槽权重 + 发卡入库）；失败不扣/已回滚、不回退自拟 RollPack。
        /// <paramref name="legacyOffer"/> 必须是 `IsRealContainerOffer` 且 `ContainerId` 为旧官方 id；<paramref name="seed"/> 由调用方给稳定种子（旧库存条没有货架下标）。</summary>
        public bool ShowOwnedLegacyContainer(ShopOffer legacyOffer, int seed)
        {
            Page = -1; Index = -1;                       // 不指向任何在售货架页/下标
            _awaitingInitialShow = false;
            _strictOwnedOnly = true;
            _hasOwnedOfferOverride = true;
            _ownedOfferOverride = legacyOffer;
            _hasOwnedSeedOverride = true;
            _ownedSeedOverride = seed;
            Build();
            return OpenedFromRealContainer;
        }

        /// <summary>🆕 **2026-10-17（音效线 `W_G`）**：`Tap to close` / 整屏 `Collider` 那一下。
        /// <para>判据 = `BoosterPackOpenWindow__CloseButtonClick.c`：**先**播 `soundOnClose`
        /// （字段 `+0x80`，cue `Booster Pack Window Close` → clip `Cardshuffle out`，`MixerType.FX`），
        /// **再**起 `WaitAnimationForClose` 协程；协程末尾才调虚表 `0x1b8`（= `GameWindow.Close()`）
        /// ⇒ 关窗那一刻**还会再响一声默认关窗音**（`ButtonClick Back`）。两声是**原版就有的**，⛔ 别去重。</para>
        /// <para>🆕 会话458：已接原版 `Booster Window Close`（0.56667 s · 五卡依次落出屏底）。真运行时（`Application.isPlaying` 且本窗已 Build 出卡）
        ///   两声响**不再同一拍**：`soundOnClose` 现在立刻响，起动画，`Advance` 播完 0.56667 s 后才调 `Close()`（基类那里再响默认关窗音）。
        ///   Editor 批处理自检（非 Play）仍同步 Close，保持既有断言时序。</para></summary>
        public void CloseFromTap()
        {
            if (_closing) return;
            WindowSounds.PlayFx(WindowSounds.BoosterCloseCue, "开包窗 `Tap to close`");
            if (Application.isPlaying && Cards != null && Cards.Length > 0 && WindowOpenDone)
            {
                _closing = true; _closeT = 0f;
                Debug.Log("[BoosterPack] 关包 clip 开始（原版 `Booster Window Close` " + BoosterPackAnim.WindowCloseDuration.ToString("F3") + " s：UI5→UI4→UI3→UI2→UI1 依次落出屏底）");
                return;
            }
            Close();
        }

        /// <summary>🆕 会话458：`Booster Window Close` 逐帧 —— 只写 slot.localPosition（原版有效曲线是 anchoredPosition，× AnchorScale → 本窗 px）。
        /// 整条 0.56667 s 走完才真的 `Close()`。Content 的翻牌/待机由 StepCard 照常推进（关包 clip 不碰 Content）。</summary>
        void StepWindowClose(float dt)
        {
            _closeT += dt;
            float z;
            // 🆕 会话459：直接采样原版 `Booster Window Close.anim`；失败才用 WindowCloseAnchor 抄录表。
            bool direct = BoosterOriginalClips.SampleWindowClose(_closeT);
            for (int i = 0; i < 5; i++)
            {
                var slot = SlotNodes[i];
                if (slot == null) continue;
                float ax, ay;
                if (direct) { Vector2 ap = BoosterOriginalClips.CloseSlotAnchored(i); ax = ap.x; ay = ap.y; }
                else BoosterPackAnim.WindowCloseAnchor(i, _closeT, out ax, out ay);
                z = _slotBase[i].z;
                slot.localPosition = new Vector3(LayoutSpace.Px(ax * AnchorScale), LayoutSpace.Px(ay * AnchorScale), z);
            }
            if (_closeT >= BoosterPackAnim.WindowCloseDuration)
            {
                _closeT = BoosterPackAnim.WindowCloseDuration;
                _closing = false;
                Debug.Log("[BoosterPack] 关包 clip 播完（" + BoosterPackAnim.WindowCloseDuration.ToString("F3") + " s）⇒ 调 Close() 隐藏开包窗");
                Close();
            }
        }

        // ============================================================ 建

        public void Build()
        {
            MenuDraw.ClearChildren(transform); ResetFlickerProbe();
            OpenedFromRealContainer = false; OpenedContainerId = null; OpenedSeed = 0; OpenFailureReason = null;   // 🆕 会话445：每次重建归零严格开包读口
            MissingArt.Clear();
            PlayedFx.Clear();
            TimeAlive = 0f;
            HelperHidden = true;                 // `OnEnable`：一进来把 `Tap to discover` 关掉
            for (int i = 0; i < 5; i++) { Opened[i] = false; SlotNodes[i] = null; BackNodes[i] = null;
                                          FaceNodes[i] = null; FaceViews[i] = null; UpBadges[i] = null; NewBadges[i] = null;
                                          BanIcons[i] = null; SlotHits[i] = null; VfxAnchors[i] = null; }
            DiscoverNode = null; CloseNode = null; CloseSurfaceHit = null; BgQuad = null;
            BackgroundNebulaActive = false;
            _closeLabel = null;                  // 🆕 A426：上一轮那颗字已经被上面清掉了 ⇒ 别留悬引用
            // 🆕 T19：动画状态机归零（重开一包 = 时钟从 0 开始）
            WindowOpenDone = false; _openRequested = false; _openFallbackLogged = false;   // 🆕 B109_E2：重开一包要**重新等** t=2.0 那一拍
            ProtectionDelay = 0f;
            QuickOpens = 0;
            _openT = 0f; _bgShakeT = 0f;
            _closing = false; _closeT = 0f;
            _fxClock = 0f;
            _bursts.Clear();
            _anchorNode = null;
            _cardsNode = null;
            for (int i = 0; i < 5; i++)
            {
                CardStates[i] = (int)CardState.None;
                ContentNodes[i] = null;
                _flipT[i] = 0f; _flipKind[i] = 0; _swapped[i] = false;
                _idleT[i] = 0f; _shakeT[i] = 0f; _shakeDur[i] = 0f;
            }

            ShopOffer o;
            int openSeed;
            if (_hasOwnedOfferOverride)
            {
                // 🆕 会话453（N-05）：旧版已购容器注入条（非货架下标）；种子显式给，其余流程与货架严格条完全同一份。
                o = _ownedOfferOverride;
                openSeed = _hasOwnedSeedOverride ? _ownedSeedOverride : unchecked(Page * 1000 + Index);
            }
            else
            {
                var offers = ShopData.Offers(Page);
                if (offers == null || Index < 0 || Index >= offers.Length)
                {
                    Debug.LogWarning("[BoosterPack] 商品下标越界（page=" + Page + " idx=" + Index + "）⇒ 不铺内容");
                    BindBlink(null);                 // 🆕 A426：这一轮**连字都没建** ⇒ 解绑 + 静音（上面刚报过一条）
                    return;
                }
                o = offers[Index];
                openSeed = unchecked(Page * 1000 + Index);
            }
            Army = ArmyOfOffer(o);   // 会话455：官方在售 13 件全部认得出阵营（原为 `ArmyOfArt(o.Art)` 只认 4 个主图名 ⇒ GSC 等 9 件落 null）
            if (_strictOwnedOnly)
            {
                // 🆕 会话445（SHELL-SHOP-003）：真实已拥有容器 Open —— 只认真库存 + 原版五槽，失败不回退 RollPack。
                OpenedContainerId = o.ContainerId; OpenedSeed = openSeed;
                if (!o.IsRealContainerOffer || string.IsNullOrEmpty(o.ContainerId))
                {
                    OpenFailureReason = "严格 Open 只能用于真实容器货架条（该件非 OriginalContainerDerived 或 ContainerId 空）";
                    Debug.LogError("[BoosterPack] " + OpenFailureReason + "：`" + o.Name + "` ⇒ 不生成任何卡、不扣库存");
                    Cards = new RuleEngine.CardDef[0]; CardsLeft = 0; BindBlink(null); return;
                }
                RuleEngine.CardDef[] ownedCards; string ownedWhy;
                if (!BoosterOpenOwned.TryTakeOwnedCards(o.ContainerId, openSeed, out ownedCards, out ownedWhy) || ownedCards == null || ownedCards.Length == 0)
                {
                    OpenFailureReason = ownedWhy ?? "TryTakeOwnedCards 返回空卡组";
                    Debug.LogError("[BoosterPack] 真实容器 `" + o.ContainerId + "` 严格 Open 失败：" + OpenFailureReason
                                   + " ⇒ 不生成自拟 RollPack、不谎报开包（TryTakeOwnedCards 失败时未扣或已回滚库存）");
                    Cards = new RuleEngine.CardDef[0]; CardsLeft = 0; BindBlink(null); return;
                }
                Cards = ownedCards;
                OpenedFromRealContainer = true;
                Debug.Log("[BoosterPack] 真实容器 Open `" + o.ContainerId + "`（页 " + Page + " 件 " + Index + " · seed " + openSeed
                          + "）⇒ 真实库存扣 1，五槽来自 BoosterTables：" + string.Join(",", System.Array.ConvertAll(Cards, c => c != null ? c.Id : "<null>")));
            }
            else
            {
                // 既有路径（旧样例/直接 Show 的窗口本体测试/无库存自拟兜底）原样保留：
                // `TryTakeOwnedCards` 有真库存则同样走真实五槽；无库存或非真实映射才 RollPack（B109_E2/B102PACK/B117 等既有测试依赖）。
                Cards = BoosterOpenOwned.TryTakeOwnedCards(o.ContainerId, openSeed, out var _ownedCards, out var _ownedWhy) ? _ownedCards : RollPack(Army, openSeed);   // 🆕 2026-11-05（B143-R4 · 调度台授权本文件）：**已拥有 ⇒ 开背包里的那一包**（原版 `ShopOfferContainer.OpenContainer` 那条「有实例就开、没有才买」的等价物；本工程没有 instanceId 概念 ⇒ 判据 = `ShopOffer.ContainerId` + `Inventories.Containers`，全文 → `资料/完全复刻/判据/B143_奖励背包与待裁四项.md` §6·9）。没有存货 / 没映射 ⇒ 返 false ⇒ 走原来的 `RollPack`（= 原版「买完即开」那条，⛔ 未删）
            }
            CardsLeft = Cards.Length;

            // 🆕 **T19：防连开延迟**（原版 `BoosterPackOpenWindow.Initialize` 里那句
            //   `CardInBoosterPack.Initialize(..., fVar9)`，fVar9 就是 `CalculateReOpenProtectionDelay()`
            //   的返回值 —— 它**在 Initialize 里**算、`lastOpenTime` 也在那里更新）。
            //   公式与常量 → `BoosterPackAnim.StepProtection`；时间源可注入（`Now`）。
            {
                float now = Now();
                ProtectionDelay = BoosterPackAnim.StepProtection(now - _protLastOpen, ref _protDelayState, ref _protCount);
                _protLastOpen = now;
            }

            // 🆕 会话462 · 原版开包原生宿主最小 PoC（实验，默认关）：选好真实五张卡/防连开计时之后、任何旧呈现节点之前分叉。
            // 开关关 ⇒ 本 if 不成立，下面旧实现逐字未改；宿主失败/非 Player ⇒ 出声并继续旧实现；成功后旧 Update 整体不跑。
            _nativePocActive = false;
            if (BoosterNativePocRuntime.Enabled)
            {
                if (BoosterNativePocRuntime.TryInstall(this)) { _nativePocActive = true; return; }
                Debug.LogWarning("[BoosterPack] 原生开包 PoC 启用但宿主建立失败 ⇒ 回退旧自建开包实现（开关 WF_BOOSTER_NATIVE_POC=0 可静默走旧路）");
            }

            // ✅ **2026-10-29（`B98_A5` · 账 `锻造:23`）：拆包那一声【已回到原版的位置】。**
            //   原版它在 `BoosterPackVisualItem.Initialize` 末段（`SoundManager.Play2D(openBoosterPack, Jingles)`），
            //   而卡包实物现在按原版建出来了（`BuildVisualItemLayer`，本方法的下面那一句）⇒ 这一声由那里播。
            //   🔴 原来这里那句 `WindowSounds.PlayJingles(WindowSounds.BoosterOpenCue(Army), …)` **已删**：
            //   留着就是**两声**（同一个包拆两次），而原版只有 `Initialize` 那一跳。
            //   ⚠️ 取不到包面那件东西（bundle 不在 / 阵营认不出）时这一声也不响 —— 与原版「没有那件东西」一致，
            //   且那条路会**出声**（`BoosterPackAssets` 与 `BuildVisualItemLayer` 各有一条 `LogWarning`）。
            //   阵营 → cue 的映射判据 → `WindowSounds.BoosterOpenCue`（唯一一张表）。

            // ① 背景：**纯色块**（原版 `backgroundImage` 的 `m_Sprite = 0`）——
            //    有传奇就换成 `thereIsALegendaryCardbackgroundColor`。
            var hasLegendary = false;
            for (int i = 0; i < Cards.Length; i++) if (RarityInt(Cards[i]) == 4) hasLegendary = true;
            BgQuad = MenuDraw.Rect(transform, CardArt.Solid(), BgR, "Booster pack Background", QShade,
                                   hasLegendary ? BgLegendary : BgNormal);
            if (BgQuad == null)
                Debug.LogError("[BoosterPack] 背景没建出来（`CardArt.Solid()` 取不到？）—— 这一扇会没有底色");

            // ② `Booster Animation Parent`（`m_LocalScale = 0.87626`）+ ③ `Cards`
            // 🔴 **不要在节点上真的设那个 0.87626** —— 我们的摆放全走「绝对像素矩形」，
            //    而 `MenuDraw.Local` 是「世界坐标 − 父节点位置」（**没除父级缩放**）⇒ 父级一带缩放，
            //    子件的 localPosition 就不再等于那个差值，整排卡会一起错位。
            //    ⇒ 0.87626 **已经折进 `CardK`**（`CardX[i] * AnchorScale` 那一处），节点保持 scale 1。
            AttachBgDistort(); var anchor = MenuDraw.Node(transform, "Booster Animation Parent", AnchorR);
            var cards = MenuDraw.Node(anchor, "Cards", AnchorR);
            _anchorNode = anchor;
            _anchorBase = anchor != null ? anchor.localPosition : Vector3.zero;
            _cardsNode = cards;

            for (int i = 0; i < 5; i++) BuildSlot(cards, i); BuildVisualItemLayer(anchor, cards);   // ← 账 `锻造:23`（同一行：⛔ 不在这里加行，见报告「行号纪律」）

            // ⑤ `Tap to discover`（原版**开窗是关着的**）
            DiscoverNode = MenuDraw.Node(transform, "Tap to discover", HintR);
            var dl = MenuDraw.Text(DiscoverNode, HintR, DiscoverText, HintColor, "Text", HintPx, QHint, face: TmpFont.Face.LatinCardBody);
            if (dl != null) MenuDraw.AlignRight(dl, HintR);
            // 🆕 **2026-10-16（A712 阶段 2）**：纵向档 = 原版 `m_VerticalAlignment = 8192 (Capline)`
            //   （判据 = 文件头那两条读数；横向 `m_HorizontalAlignment = 4 (Right)` 已经在上一句里）。
            MenuDraw.SetVAlign(dl, Label.VAlign.Capline, HintR);
            DiscoverNode.gameObject.SetActive(false);

            // ⑥ `Tap to close`（+ 子 `Collider` 盖满整屏）—— 同样先关着
            CloseNode = MenuDraw.Node(transform, "Tap to close", HintR);
            var cl = MenuDraw.Text(CloseNode, HintR, CloseText, HintColor, "Text", HintPx, QHint, face: TmpFont.Face.LatinCardBody);
            if (cl != null) MenuDraw.AlignRight(cl, HintR);
            // 🆕 **2026-10-16（A712 阶段 2）**：同上（两条同档 `Capline`）。⚠️ `BindBlink(cl)` 排在后面 ——
            //   `SetVAlign` 会 `RefreshBounds()` 重排一次（**不改颜色**），`BlinkGraphic.Restart()` 读的是出厂色
            //   ⇒ 先后无所谓；这里照「先摆好、再接件」排。
            MenuDraw.SetVAlign(cl, Label.VAlign.Capline, HintR);
            _closeLabel = cl;
            // 🆕 A426：这段字在原版**是会呼吸的**（`Tap to close` 节点上挂着 `BlinkGraphic`）
            //   —— 此前我们一直画成静止的。接线放在这里：新建完那颗字、**在它被关掉之前**
            //   （`Restart()` 在这里读到的就是出厂色 `HintColor`）。
            BindBlink(cl);
            // 整屏那块（原版 `Collider` 的 `NonDrawingGraphic`）：**必须是带 `ImageQuad` 的**，
            // 否则 `PointerLayer` 收不到（`Shell/MenuDraw.DeckCell` 那颗裸节点就是栽在这上面，已记账）。
            // 🔴 **2026-10-04（A47 接线批）**：这一段原来是**手写** `ImageQuad.Create` + `WindowButton`
            //   （不经过 `MenuDraw.Hit`），档用的是**当时那个** `QCloseSurface`（= `QBase − 1` = 3169）。
            //   ⚠️ **2026-10-12（A408 现读订正，铁律 5）**：**那一号 2026-10-04 同日（A47）就删了**、
            //   本文件里**已无此名**（同口径见 `QShade` / `QCard` 声明上方那一整段）——
            //   **本行只是复述改前**，⛔ 别照它去找那个常量。
            //   按规矩收口到公共件 `MenuDraw.ShadeHit`，档改成**压暗层自己那一档** `QShade`(3122)
            //   —— 仍**严格低于**卡命中区的最低档 `QCard`(3123) ⇒ 卡照样能点（规矩 → `MenuDraw.ShadeHit`）。
            //   ⚠️ 摆法随之改变（**这是 `MenuDraw.Hit` 的既有摆法，别改**）：节点摆在父原点、
            //      quad 摆在矩形中心 —— 自检里原先那条量**节点位置**的断言因此改成量 quad（见 `ShopScene`）。
            var surf = MenuDraw.ShadeHit(CloseNode, CloseSurfaceR, QShade, QCard, CloseFromTap, "Collider");
            if (surf == null)
                Debug.LogWarning("[BoosterPack] 整屏那块 `Collider` 的命中区**没建起来**（`CardArt.Solid()` 取不到？）"
                                 + " —— 「点哪儿都关」这一路会失效（红线：不许静默失败）");
            else
                CloseSurfaceHit = surf.GetComponent<WindowButton>();
            CloseNode.gameObject.SetActive(false);

            if (MissingArt.Count > 0)
                Debug.LogWarning("[BoosterPack] ⚠️ 有 " + MissingArt.Count + " 张图取不到（**这些件没画**）："
                                 + string.Join("、", MissingArt.ToArray())
                                 + " —— 导入器：`工具/import_original_art.py` 的 `MENU_IMAGES`");
            Debug.Log("[BoosterPack] 开了「" + o.Name + "」的开包窗：5 张卡 · 阵营 `"
                      + (string.IsNullOrEmpty(Army) ? "<全卡池>" : Army) + "` · 有传奇 " + hasLegendary
                      + " · 背景色 " + (hasLegendary ? "thereIsALegendaryCardbackgroundColor" : "常态 (1,1,1,1)"));
            HintGaps();
        }

        /// <summary>一格 `CardInBoosterPack UI n`。
        /// 🔴 层序照原版 `CardUI` 的**兄弟序**：`2DCard`（卡背) → `Card Ready for level up` → `New Card Badge` → `Ban Icon`。</summary>
        void BuildSlot(Transform parent, int i)
        {
            float cx = 960f + CardX[i] * AnchorScale;
            float cy = 540f;
            float w = CardW * CardK, h = CardH * CardK;                 // 卡本体 276.90 × 440.77
            float bx = ContainerW * CardK * 0.5f;                        // 容器半宽（角标锚点用）

            var slot = MenuDraw.Node(parent, "CardInBoosterPack UI " + (i + 1),
                                     new PxRect(cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f));
            SlotNodes[i] = slot;
            _slotBase[i] = slot != null ? slot.localPosition : Vector3.zero;
            int q0 = QCard + i * CardStride;

            // 🆕 **T19：`Content`**（原版 `CardInBoosterPack > Content`，矩形 = 容器 2.5437×3.3686 卡单位）。
            //   🔴 **翻牌翻的就是这一层**：三条 `Card Open *` clip 的 `m_RotationCurves` / `m_ScaleCurves` /
            //   `m_AnchoredPosition` 全部挂在 `path = Content` 上（`CardInBoosterPack.cardAnimation` 字段实读）。
            //   ⚠️ 粒子挂点（`VfxAnchors`）**留在 slot 上**：原版 `Instantiate(particles, card.transform)`
            //   挂在卡节点、**不在** Content 里 ⇒ 粒子不跟着翻。
            var content = MenuDraw.Node(slot, "Content",
                                        new PxRect(cx - ContainerW * CardK * 0.5f, cy - ContainerH * CardK * 0.5f,
                                                   cx + ContainerW * CardK * 0.5f, cy + ContainerH * CardK * 0.5f));
            ContentNodes[i] = content;
            CardStates[i] = (int)CardState.Back;          // 原版 `Initialize` 末尾 `ChangeState(1)`

            // ④a/④b 卡背（原版 `2DCard/Cardback Container` 的两件；`ChangeState(1)` 时开着）
            var backGo = new GameObject("Cardback Container");
            backGo.transform.SetParent(content, false);
            BackNodes[i] = backGo;
            var sdf = MenuDraw.Rect(backGo.transform, CardArt.CardBackSdf(Army),
                                    new PxRect(cx - BackSdfW * CardK * 0.5f, cy - BackSdfH * CardK * 0.5f,
                                               cx + BackSdfW * CardK * 0.5f, cy + BackSdfH * CardK * 0.5f),
                                    "Cardback Shadow SDF", q0);
            if (sdf == null) Debug.Log("[BoosterPack] 第 " + (i + 1) + " 格的 `Cardback Shadow SDF` 没画" +
                                       "（`CardArt.CardBackSdf(" + (Army ?? "null") + ")` 取不到 —— 那份 `_SDF` 掩码图没导）");
            else SdfMat(sdf, q0);   // 换原版 SDF shader（`_Outline` 悬停高亮要用它，见 `OutlineCardback`）
            var back = MenuDraw.Rect(backGo.transform, CardArt.CardBack(Army),
                                     new PxRect(cx - BackW * CardK * 0.5f, cy - BackH * CardK * 0.5f,
                                                cx + BackW * CardK * 0.5f, cy + BackH * CardK * 0.5f),
                                     "Cardback", q0 + 1);
            if (back == null)
                Debug.LogWarning("[BoosterPack] ⚠️ 第 " + (i + 1) + " 格的**卡背图取不到**（`CardArt.CardBack("
                                 + (Army ?? "null") + ")`）⇒ 那一格翻之前是**空的**。阵营 `" + (Army ?? "<空>")
                                 + "` 的默认卡背在 `Resources/Cardbacks.json` 里对不上，或图没跑 `import_original_art.py --apply`");

            // ④c 卡面：`2DCard`（= `CardView`）。**先关着**，翻开才开（`ChangeState(1)` 是 ToggleCardBack(true)）。
            var faceGo = new GameObject("2DCard");
            faceGo.transform.SetParent(content, false);
            FaceNodes[i] = faceGo;
            if (Cards != null && i < Cards.Length)
            {
                var cd = BattleDriver.ToCardData(Cards[i], Cards[i].Faction);
                var v = CardView.Create(faceGo.transform, cd, "CardUI");
                if (v != null)
                {
                    FaceViews[i] = v;   // 🆕 会话469：SwapToFace 激活后立刻重盖（见 CardView.RestampAfterActivationNow）
                    v.gameObject.SetActive(true);
                    v.SetPose(MenuDraw.Local(faceGo.transform, cx - w * 0.5f, cy - h * 0.5f,
                                             cx + w * 0.5f, cy + h * 0.5f),
                              0f, h / (CardView.Height * 108f));
                    v.SetData(cd);
                    v.SetFace(CardFace.Full);
                    // 🔴 队列要**覆盖 CardView 内部那些写死的 3000**（它照原版材质来的）
                    //    —— 收口到 `CardFan.SetCardQueue`（和卡片详情窗同一份，别各写一遍）。
                    CardFan.SetCardQueue(v, q0 + 2);
                    v.EnableLayerSortingOrders();   // 🆕 会话461：旋转中卡面各层不再靠距离抢序（修数值/图标闪现）
                    // ✅ 已复刻（2026-11-04 · B141-W34 · 5-18）：原版 `CardInBoosterPack.Initialize` 在**翻牌之前**
                    //   就把这张卡的 `Card Highlight And Shadow` 的 `_Outline` 染成稀有度色
                    //   （判据链见 `BoosterRarityColors` 那段头注）⇒ 翻开后那张卡自带一圈稀有度色的软光/影。
                    //   🆕 会话466（SHELL-COLL-009）：颜色必须走 `BoosterRarityOutlineColor` —— 原版翻牌开始那一拍
                    //   `ToggleHighlight(on:1, face, instant:1)` 把 `_Outline.a` 直接写成 **1.0**；稀有度枚举由修正后的
                    //   `RarityInt` 给出（common=1 → Common 暗蓝、special=5 → Special 红橙，旧码两者都错落 None 白）。
                    //   ⚠️ 原版那两跳都是 `instant = 1`（`ChangeHighlightColor(..., 0, 1, 0)` 后由 ChangeState(3) 的
                    //   ToggleHighlight 点亮），我们走 `CardView.SetOutline` 的 **0.2 s 补间**（= `CardHighlight.OutlineAnimTime`）。
                    //   本调用发生在建卡时（卡面还隐藏），补间在点牌之前早跑完 ⇒ 翻开时已是终值；如实保留为工程既有口径。
                    v.SetOutline(BoosterRarityOutlineColor(RarityInt(Cards[i])));
                }
                else Debug.LogError("[BoosterPack] 第 " + (i + 1) + " 格的 `CardView` 建不出来");
            }
            faceGo.SetActive(false);

            // ④d `Card Ready for level up`（1.78×2.74 @ (0,+0.02)，父 = `CardUI`）
            float uw = UpW * CardK, uh = UpH * CardK, uy = cy - UpDy * CardK;
            var upR = new PxRect(cx - uw * 0.5f, uy - uh * 0.5f, cx + uw * 0.5f, uy + uh * 0.5f);
            var up = MenuDraw.Node(content, "Card Ready for level up", upR);
            // ⚠️ 图名用**导入后的文件名**（`CardArt.MenuUi` 不做「空格 → 下划线」转换）
            MenuDraw.Rect(up, Art("Card_Ready_For_Level_Up"), upR, "Image", q0 + 3);
            UpBadges[i] = up.gameObject;
            up.gameObject.SetActive(false);

            // ④e `New Card Badge`：锚 (0,.5)、pos (0.32,1.14) ⇒ 中心 = (容器左边 + 0.32, 容器中线 + 1.14)
            float bcx = cx - bx + BadgeAx * CardK, bcy = cy - BadgeAy * CardK;
            float bw = BadgeW * CardK, bh = BadgeH * CardK;
            var badgeR = new PxRect(bcx - bw * 0.5f, bcy - bh * 0.5f, bcx + bw * 0.5f, bcy + bh * 0.5f);
            var badge = MenuDraw.Node(content, "New Card Badge", badgeR);
            // `WF_Special offer_Value` 324×87 · 九宫 162,0,162,0 · Sliced · 色 (0.547,0.0876,0.0542,1)
            var badgeTex = Art("WF_Special_offer_Value");
            if (badgeTex != null)
            {
                // ⚠️ `MenuDraw.Nine` 的 `borderOutPx` 传**画布 px**（`ImageQuad.PixelsPerUnit` 已经是 108，别自己乘除）
                var nb = MenuDraw.Nine(badge, badgeTex, badgeR, new Vector4(162f, 0f, 162f, 0f),
                                       badgeTex.width, badgeTex.height, q0 + 3,
                                       new Color(0.547f, 0.0876f, 0.0542f, 1f));
                if (nb == null) Debug.LogWarning("[BoosterPack] `New Card Badge` 的九宫格没建出来");
            }
            // 子 `Text`：`sizeDelta 115.15×21.43` × **`localScale 0.01`**、`m_fontSize 27.7`（同样是缩放前的字号）
            // ⇒ 画出来的字高 = `27.7 × 0.01 × CardK` ≈ **36.65 px**（**别直接把 27.7 当画布 px 传**）
            float btw = 1.1515f * CardK, bth = 0.2143f * CardK;
            var btR = new PxRect(bcx - btw * 0.5f, bcy - bth * 0.5f, bcx + btw * 0.5f, bcy + bth * 0.5f);
            var bt = MenuDraw.Text(badge, btR, NewBadgeText, new Color(1f, 0.78f, 0f, 1f), "Text",
                                   27.7f * 0.01f * CardK, q0 + 3, face: TmpFont.Face.LatinCardBody);
            if (bt != null) MenuDraw.AlignLeft(bt, btR);          // 原版 `m_HorizontalAlignment = 1 (Left)`
            NewBadges[i] = badge.gameObject;
            badge.gameObject.SetActive(false);   // `SetRawCardData` 一进来就关（见文件头那张表）

            // ④f `Ban Icon`（**恒不显示**：`SetRawCardData` 末尾 SetActive(false)，翻牌链从不 ToggleBanned）
            //     锚 (.1,.5)-(.9,.5) ⇒ 宽 = 容器宽 × 0.8；`preserveAspect` ⇒ 实际画成正方形。
            //     `m_fontSize` 实读 **0.25**（`auto[0.25~72]`），节点**没有**缩放 ⇒ 画布 px = 0.25 × CardK ≈ 33.08。
            float banW = BanW * CardK, banSide = Mathf.Min(banW, BanH * CardK);
            var banR = new PxRect(cx - banSide * 0.5f, cy - banSide * 0.5f,
                                  cx + banSide * 0.5f, cy + banSide * 0.5f);
            var ban = MenuDraw.Node(content, "Ban Icon", banR);
            MenuDraw.Rect(ban, Art("40k_Cross_icon_cross_big_Banned_card"), banR, "Image", q0 + 3);
            var bt2 = MenuDraw.Text(ban, banR, BannedText, Color.white, "Banned Text", 0.25f * CardK, q0 + 3, face: TmpFont.Face.LatinCardBody);
            // 🔴 **2026-10-11（A305①）**：第 5 个实参 = 原版这一颗的 `m_fontSizeBase` **原文**。
            //    判据（原版实读）：`/Booster Pack Open Window/…/Ban Icon/Banned Text`
            //    `m_fontSize 0.25` · `auto[0.25~72]` · **`m_fontSizeBase 36.0`**（逐站表 §二·3 #12；
            //    同节 #4 那颗 `Campaign Tab` 的 `Quantity` `base 61.23` 就是「原版也有真设过的」对照）。
            //    ⚠️ 量纲：本窗的 px 带 `CardK` 缩放（卡节点 `×0.87626`，见 本文件 的注释）
            //    ⇒ 这一格与上面 `min/max` 一样**也要乘 `CardK`**（否则差 1/0.876 ≈ 1.14 倍）。
            if (bt2 != null) bt2.SetAutoFitBox(LayoutSpace.Px(banSide), LayoutSpace.Px(banR.H),
                                               0.25f * CardK, 72f * CardK, 36f * CardK);
            BanIcons[i] = ban.gameObject;
            ban.gameObject.SetActive(false);

            // ④g 粒子挂点：原版把 `contentByRarities[i].particles` 实例化成**卡的子物体**，
            //     于是继承卡节点 `151 × 0.87626` 那个缩放 ⇒ 这里给一个同比例的挂点
            //     （`CardK / 108`：我们的世界是 108 px/单位，而卡那边是 `CardK` px/单位）。
            var vfx = new GameObject("EffectAnchor");
            vfx.transform.SetParent(slot, false);
            vfx.transform.localPosition = Vector3.zero;
            vfx.transform.localScale = Vector3.one * (CardK / (LayoutSpace.DesignPxH / LayoutSpace.DesignHeight));
            VfxAnchors[i] = vfx.transform;

            // 命中区：**必须有 `ImageQuad`**（`PointerLayer.CollectHits` 取的是「按钮下第一个 ImageQuad」）
            // ⚠️ **两轴各一个比例**（原版那两个 `m_SizeDelta` 分量是绝对卡单位 ⇒ x 比 ≠ y 比，见 `HitRatioX/Y`）
            float hitW = w * HitRatioX, hitH = h * HitRatioY;
            var hit = MenuDraw.Hit(slot, "Hit",
                                   new PxRect(cx - hitW * 0.5f, cy - hitH * 0.5f, cx + hitW * 0.5f, cy + hitH * 0.5f),
                                   q0 + 4, null);
            if (hit != null)
            {
                int captured = i;
                var wb = hit.GetComponent<WindowButton>();
                SlotHits[i] = wb;
                if (wb != null)
                {
                    // 🆕 2026-10-17（W_G）：原版这颗 `2DCard/UI Collider` 是 `UIGenericEventCatcher`
                    //   （`CardInBoosterPack.uiCollider`）—— **它自己不播默认按钮音**；
                    //   那一下的声是 `CardInBoosterPack.clickSound`（cue `CardClick 2`，在 `Reveal` 里播）。
                    //   ⇒ 关掉通用按钮音，免得「一声变两声」。
                    wb.playClickSound = false;
                    // 🔴 **2026-10-17（T19 收尾）**：翻牌前后是**两个 handler**（原版同形）——
                    //   `UiColliderOnClick`（state 2 才生效）→ `CardInBoosterPack.CardClicked`（翻完才挂上）。
                    //   ⇒ 这里走同一个派发口，按当前状态分流。
                    wb.onClick = () => OnSlotClick(captured);
                    wb.onEnter = () => { if (CardStates[captured] == (int)CardState.Ready) Hover(captured, true); };    // ✅ 已复刻（2026-11-04 · B142-E67 · 原版 `CardInBoosterPack__TryHighlightCardback.c:21` = `state(+0x70) == 2` 才放大；⛔ 别退回 `!Opened[i]` —— 那是「已开」不是「已就绪」，开窗头 0.6 s 会误放大）
                    wb.onExit = () => { if (CardStates[captured] == (int)CardState.Ready) Hover(captured, false); };    // ⚠️ 同一条闸（原版 `TryHighlightCardback(0)` 也判 state==2）；高亮那半边归 `锻造.tsv:40`，本轮不动
                }
            }
        }

        /// <summary>卡的点击接收器比卡面**小一圈** —— 原版 `2DCard/UI Collider` 是拉伸锚 + `sd (−0.2,−0.44)`。
        ///
        /// <para>🔴 **判据 = 解包原件字段**（第一权威 · 2026-10-10 现读现核）：本窗名下共 **5 颗** `UI Collider`
        /// （五张卡各一颗），**5 颗逐字段相同**，且与 A156 核过的战斗/菜单侧那颗**逐位一致**：
        /// · `bundle_menus_assets_all/RectTransform/RectTransform_-8719435385506612189.json`
        ///   （其余四颗 pid：`6429976486133054499` / `876504314555284515` / `-2166550367152489437` / `1600754383137618979`）
        ///   `m_AnchorMin (0,0)` · `m_AnchorMax (1,1)`（**拉伸锚**）· `m_Pivot (0.5,0.5)`
        ///   · `m_AnchoredPosition (0, −0.02)` · `m_SizeDelta (−0.2, −0.44)`
        /// · 父件 `2DCard`（`RectTransform_1205956342134619171.json`）：**`m_SizeDelta = 2.0927 × 3.3313`**（卡单位）。
        /// ⇒ 点击区 = **(2.0927−0.2) × (3.3313−0.44)** = **1.8927 × 2.8913** 卡单位 —— 原版那两个分量是
        ///   **绝对卡单位、不是百分比** ⇒ **x 比 ≠ y 比**：`1.8927/2.0927` / `2.8913/3.3313`。</para>
        ///
        /// <para>🔴 **2026-10-10（A183）就地订正**：这里原来只有一只 `const float HitRatio = 0.8679f`
        /// （那正是 **y** 那个比）**双轴同用** ⇒ x 两沿各多内缩 `276.8961 × (0.90443 − 0.8679) / 2` ≈ **5.06 px**
        /// （卡体 276.8961 宽）。⛔ **别再退回「一个比例双轴同用」**（同族先例 → `Core/CardFan.cs`）。</para>
        ///
        /// <para>⚠️ **没查清的（如实留白）**：原版那颗还有 `m_AnchoredPosition (0, −0.02)` 的**卡单位中心下移**
        /// （战斗侧折算 = 5px @ scale 250）—— **本窗折算成几 px 静态读不出**：本窗卡的渲染尺度是
        /// `Card2DController.cardScales` / `bigSizeMultiplier` 在**运行期**喂的（prefab 里只有 2.09×3.33 的设计值）
        /// ⇒ 见 `资料/普查产出_1009/查证V1_原版prefab四件.md` §五·1。**故此处仍按卡心居中，那个偏置没动**。</para>
        ///
        /// <para>⛔ 别与 `Tap to close/Collider`（`NonDrawingGraphic`，3853.09 × 2232.53 的**全窗吸收层**）混为一谈。</para></summary>
        const float HitRatioX = 0.90443f;   // (2.0927 − 0.2) / 2.0927 = 1.8927 / 2.0927
        const float HitRatioY = 0.86792f;   // (3.3313 − 0.44) / 3.3313 = 2.8913 / 3.3313

        // ============================================================ 交互

        /// <summary>卡上那一下点击的**分派**（🔴 2026-10-17 T19 收尾）：
        /// · `state == 2 Ready` ⇒ 走 <see cref="Reveal"/>（原版 `UiColliderOnClick`，翻牌）；
        /// · `state == 5 Open` ⇒ 走 <see cref="OpenCardDetail"/>（原版 `CardClicked`，翻开的卡再点开详情窗）；
        /// · 其余状态（1 开包中 / 3 翻牌中 / 4 抖动）⇒ **什么都不做**（原版那两个 handler 各自有状态守卫）。</summary>
        public void OnSlotClick(int i)
        {
            if (i < 0 || i >= 5) return;
            if (CardStates[i] == (int)CardState.Ready) { Reveal(i); return; }
            if (CardStates[i] == (int)CardState.Open) { OpenCardDetail(i); return; }
        }

        /// <summary>翻开的卡再点 ⇒ 开卡片详情窗。判据 = 原版 `CardInBoosterPack.CardClicked.c`：
        /// `CardDisplayWindow.Instance.ShowCard(card, …, true, …)` —— 菜单场景里的
        /// `CardDisplayWindow` 就是我们的 **`Shell/CardDetailPopup`**（见它的文件头：两扇同源、卡体同尺寸）。
        /// ⚠️ 原版还会在详情窗关闭时做 `ToggleCarUpgradeIfNeeded` / `ToggleNewCardBadge` 收尾
        /// （`CardDisplayWindowOnCloseWindow.c`）；那两件由 `CardDetailPopup` 自己的升级/新卡逻辑承担，
        /// 本窗**不再写第二份**。</summary>
        void OpenCardDetail(int i)
        {
            if (Cards == null || i < 0 || i >= Cards.Length) return;
            if (Manager == null)
            {
                Debug.LogWarning("[BoosterPack] 没有 `WindowsManager` ⇒ 开不了卡片详情窗（点的是第 " + (i + 1) + " 张）");
                return;
            }
            var w = CardDetailPopup.Create(Manager);
            Manager.OpenWindow(w);
            w.ShowCard(Cards[i]);                 // 同 `CollectionWindow.OpenCardDetail` 那条正路
            Debug.Log("[BoosterPack] 翻开后点第 " + (i + 1) + " 张 ⇒ 开卡片详情窗：" + Cards[i].Name);
        }

        /// <summary>点一张卡（原版 `CardInBoosterPack.UiColliderOnClick`）：
        /// **只有 `state == 2`（可交互）才生效**；先播 `clickSound`；有防连开延迟 ⇒ 先抖（state 4）再翻，
        /// 否则直接进入翻牌（state 3）。丑条判据 → `BoosterPackAnim.cs` 文件头。
        /// ⚠️ 开包 clip（0.6167 s）播完之前所有卡都是 state 1 ⇒ **点了没反应**（原版就是这样）。</summary>
        public void Reveal(int i)
        {
            if (i < 0 || i >= 5) return;
            if (CardStates[i] != (int)CardState.Ready) return;      // 原版：`state != 2` 直接 return
            if (Cards == null || i >= Cards.Length || CardsLeft <= 0) return;

            // 原版 `UiColliderOnClick` 第一句 = `clickSound.Play2D(MixerType.FX)`（cue `CardClick 2`）。
            // 稀有度音 + 粒子在 `ChangeState(3)` 里（有防连开时那是**抖完之后**才响）。
            WindowSounds.PlayFx(WindowSounds.BoosterCardClickCue, "开包窗点开第 " + (i + 1) + " 张");

            if (ProtectionDelay > 0f)
            {
                // 原版 `ChangeState(4)`：`DOShakePosition(duration = +0x98, ...)`，`OnComplete → ChangeState(3)`
                CardStates[i] = (int)CardState.Shaking;
                _shakeT[i] = 0f;
                _shakeDur[i] = ProtectionDelay;
                Debug.Log("[BoosterPack] 第 " + (i + 1) + " 张：防连开延迟 " + ProtectionDelay.ToString("F2")
                          + " s ⇒ 先抖（原版 `ChangeState(4)`）");
                return;
            }
            BeginFlip(i);
        }

        /// <summary>`ChangeState(3)`：开始翻这张（原版先 `window.CardOpened(this)` 记数、再播 clip/音/粒子）。
        /// <para>⚠️ `Opened[i]` 在**这一刻**就置真（原版 `cardsLeftToOpen` 在 `CardOpened` 里自减，
        /// 不等动画播完）—— 所以「`Tap to close` 出现」也发生在最后一张**开始翻**的那一拍。</para></summary>
        void BeginFlip(int i)
        {
            var kind = BoosterPackAnim.KindForRarity(RarityInt(Cards[i]));
            CardStates[i] = (int)CardState.Opening;
            _flipT[i] = 0f;
            _flipKind[i] = (int)kind;
            _swapped[i] = false;
            Opened[i] = true;
            // 原版 `ChangeState(3)` 里那句 `DOScale(记下的 scale, 0.2 s)` —— 把悬停的 1.1 倍收回去
            // （悬停时点卡，命中区随即关掉 ⇒ `onExit` 不一定会来，必须显式复位）。
            Hover(i, false);
            // 🔴 **2026-10-17（T19 收尾）**：命中区**不再关掉** —— 原版翻完之后这颗
            //   `2DCard/UI Collider` 会重新挂上 `CardClicked`（翻开的卡可以再点开详情窗）。
            //   翻牌进行中（state 3/4）由 `OnSlotClick` 直接忽略，等价于原来的「点不到」。
            // （原来这里有一句 `SlotHits[i].gameObject.SetActive(false)`，已删）

            // `CardOpened`（原版 `ChangeState(3)` **第一句**）：`Tap to discover` 淡出（我们直接关）+ 计数自减
            if (DiscoverNode != null) DiscoverNode.gameObject.SetActive(false);
            CardsLeft--;
            if (CardsLeft <= 0 && CloseNode != null)
            {
                CloseNode.gameObject.SetActive(true);      // 原版还会 DOScale ×1.1 / 0.4s OutBack（我们直接设值）
                Debug.Log("[BoosterPack] 5 张全翻开 ⇒ `Tap to close` 出现（原版 `CardOpened` 里 `cardsLeftToOpen` 归零那条）");
            }

            // 原版 `ChangeState(3)`：按稀有度取 `audioCue` → `Play2D(cue, 3 = Jingles)`
            WindowSounds.PlayJingles(WindowSounds.BoosterRarityCue(RarityInt(Cards[i])),
                                     "开包窗第 " + (i + 1) + " 张的稀有度音");
            // 原版 `Instantiate(contentByRarities[rarity].particles, card.transform)`
            PlayCardFx(i);
            StartShakes(RarityInt(Cards[i]));

            Debug.Log("[BoosterPack] 翻开第 " + (i + 1) + " 张：" + Cards[i].Name
                      + "（稀有度档 " + RarityInt(Cards[i]) + " · clip `" + kind + "` "
                      + BoosterPackAnim.FlipDuration(kind).ToString("F3") + " s · 还剩 " + CardsLeft + " 张）");
        }

        /// <summary>`EnableCardBackAnimEvent`：翻到 90° ⇒ 关卡背、露卡面（clip 的 `localScale.x → -1` 同一拍）。</summary>
        void SwapToFace(int i)
        {
            _swapped[i] = true;
            if (BackNodes[i] != null) BackNodes[i].SetActive(false);
            if (FaceNodes[i] != null) FaceNodes[i].SetActive(true);
            // 🆕 会话469（SHELL-SHOP-015）：`SetActive(true)` 返回时子件 TMP 的 OnEnable 已跑完；当场重盖，
            //   否则带 `<sprite>` 子网格的文字（关键词图标）会在**可见的第一帧**退回材质队列 3000（trace s111），
            //   下一帧才被 Update 的挂起重盖拉回整卡队列（s112）。只重建 + 盖队列/层号，不改显示逻辑。
            var fv = FaceViews[i];
            if (fv != null) fv.RestampAfterActivationNow();
        }

        /// <summary>`FinishedOpeningAnimEvent` + `ResetContentAnimation`：旋转/缩放/位移归零、补角标、
        /// 之后回 `Card Idle` 待机（原版 `CrossFade` 回当前 clip，那条 clip 是 8 s 循环的 `Card Idle`）。</summary>
        void FinishFlip(int i)
        {
            CardStates[i] = (int)CardState.Open;
            _idleT[i] = 0f;
            ResetContent(i);
            ApplyCardBadges(i);
            // 🆕 ③ `newCardSound`（原版 `_WaitForSpinAnimationEnd`：**拥有数 == 1** 才播 ——
            //   「这是你第一张」）。⚠️ 我们的 `CardProgress.Owned` 默认给足 ⇒ **这条恒假**
            //   （与 `New Card Badge 恒不显示` 是同一裁定，见文件头）。接线照判据留着 —— 口径一变它就自己响。
            if (Cards != null && i < Cards.Length && IsNewCard(Cards[i]))
                WindowSounds.PlayFx(WindowSounds.BoosterNewCardCue, "开包窗第 " + (i + 1) + " 张（第一张）");
        }

        /// <summary>把 `Content` 的旋转/缩放/位移归零（原版 `CardInBoosterPack.ResetContentAnimation`
        /// 是把 `contentAnimation` 那两跳写回「出厂 scale / rotation」——出厂都是恒等）。</summary>
        void ResetContent(int i)
        {
            var c = ContentNodes[i];
            if (c == null) return;
            c.localRotation = Quaternion.identity;
            c.localScale = Vector3.one;
            c.localPosition = Vector3.zero;
        }

        /// <summary>稀有度相机抖 —— 原版 `contentByRarities[rarity].shakes` 里每条 `OverwriteCameraShakePreset.Play()`。
        /// ⚠️ **等价物**：菜单层没有相机 ⇒ 抖**卡容器**（`Booster Animation Parent`）；包络/时长是我们挑的，
        /// 依据/缺口 → `BoosterPackAnim.cs` 文件头。</summary>
        void StartShakes(int rarity)
        {
            var list = BoosterPackAnim.ShakesFor(rarity);
            for (int k = 0; k < list.Length; k++)
            {
                if (list[k].Amplitude <= 0f) continue;       // 幅度取 preset 缺省值的那条：本地查不到 ⇒ 不猜
                _bursts.Add(new ShakeBurst { At = _fxClock + list[k].Delay, Amp = list[k].Amplitude, Decay = list[k].DecayTime, Z = 0f });
            }
        }

        /// <summary>推进动画时钟（由 `Update` 每帧调；**批处理没有帧循环 ⇒ 自检直调**，
        /// 与 `AddTime` / `Tick` 同一条口径）。
        /// 🔴 **本窗就这一条动画时钟** —— ⛔ 别在别处再推一次（两处推 = 走两倍速）。</summary>
        public void Advance(float dt)
        {
            if (dt <= 0f || Cards == null) return;
            _fxClock += dt; if (_openRequested) StepBgShake(dt);   // 🔴 会话460：原版运行期两槽实测恒 0；这里仅钉回 0（不再把曲线值写进 Nebula 材质）

            // ---- ① 开包 clip（`Booster Window Open`，0.6167 s）：原版有效的 anchoredPosition 位移 + `m_IsActive` + 根缩放 157.58151 → 151 ---- 🆕 B109_E2：事件到之前整段不跑（判据见 `OpenTimelineGate`）
            // 🆕 会话457：曲线判据 = `BoosterPackAnim.WindowOpenAnchor`（Open.anim 的 `m_AnchoredPosition` 逐键 + Close.anim 起始键互证）。
            bool requestedBefore = _openRequested;
            bool running = OpenTimelineGate();
            if (!running && !requestedBefore && !WindowOpenDone)
            {
                // 事件（t=2.0）之前 = 原版 prefab 静止态：五卡都叠在中心 `anchoredPosition (0,0)`、根 `localScale = 1`
                // （原版动画档是 151 ⇒ 折算到本窗「最终档 = slot.localScale 1」= Content 的 1/151，只有约 1.8×2.9 px，几乎不可见，绝不遮包）。
                // ⚠️ slot.localScale 本身保持 1（`B109_E2` B2/B4 断的就是它）；缩小放在 Content 上，开播时由 ResetContent 归 1。
                SeatWaitingCardsPose();
            }
            else if (running)
            {
                _openT += dt;
                ApplyWindowOpenPose(_openT);
                if (_openT >= BoosterPackAnim.WindowOpenDuration)
                {
                    _openT = BoosterPackAnim.WindowOpenDuration;
                    WindowOpenDone = true;
                    // 原版 `AnimationEndEvent`：5 张卡 `ChangeState(2)`；位姿停在 Open.anim 末帧（= Close.anim 起始键）
                    for (int i = 0; i < 5; i++)
                    {
                        if (SlotNodes[i] != null)
                        {
                            Vector3 rest = RestSlotLocal(i, _slotBase[i].z);
                            _slotBase[i] = rest;
                            SlotNodes[i].localPosition = rest;
                            SlotNodes[i].localScale = Vector3.one;
                        }
                        ResetContent(i);
                        if (CardStates[i] == (int)CardState.Back) CardStates[i] = (int)CardState.Ready;
                    }
                    if (_cardsNode != null && !_cardsNode.gameObject.activeSelf) _cardsNode.gameObject.SetActive(true);
                    Debug.Log("[BoosterPack] 开包 clip 播完（" + BoosterPackAnim.WindowOpenDuration.ToString("F3")
                              + " s）⇒ 5 张卡可点（原版 `AnimationEndEvent` 把每张 `ChangeState(2)`）");
                }
            }

            // ---- ①b 🆕 会话458：关包 clip（点了 Tap to close / 整屏 Collider 之后；播完在 StepWindowClose 里 Close()）----
            if (_closing) { StepWindowClose(dt); if (Cards == null || !_closing && !gameObject.activeSelf) return; }

            // ---- ② 逐卡：抖动 / 翻牌 / 待机 ----
            for (int i = 0; i < 5; i++) StepCard(i, dt);

            // ---- ③ 稀有度相机抖（等价物：抖卡容器）----
            StepBursts();
        }

        /// <summary>🆕 会话457：Open.anim 末帧（= 静止位）某格在本窗 `cards` 父局部坐标里的位置。
        /// 原版 `anchoredPosition`（父局部单位）× `Booster Animation Parent.m_LocalScale`（0.87626）= 相对屏心 (960,540) 的画布 px；
        /// 本窗 `cards` 节点与父同心、不真带缩放（0.87626 折进系数）⇒ `LayoutSpace.Px(px)` 就是它的 localPosition。</summary>
        Vector3 RestSlotLocal(int i, float z)
        {
            float ax, ay;
            BoosterPackAnim.WindowOpenRestAnchor(i, out ax, out ay);
            return new Vector3(LayoutSpace.Px(ax * AnchorScale), LayoutSpace.Px(ay * AnchorScale), z);
        }

        /// <summary>🆕 会话457：事件前的等待段（包炸开 0–2 s）。原版 prefab 静止态：Cards 激活、五卡 anchoredPosition (0,0)、根 localScale 1。
        /// 本窗用 `Content.localScale = 1/151` 表达「根 scale 1 相对动画末帧 151」；slot 自身 scale 保持 1（既有断言 B109_E2 B2/B4）。</summary>
        void SeatWaitingCardsPose()
        {
            if (_cardsNode != null && !_cardsNode.gameObject.activeSelf) _cardsNode.gameObject.SetActive(true);
            for (int i = 0; i < 5; i++)
            {
                var s = SlotNodes[i];
                if (s == null) continue;
                s.localPosition = new Vector3(0f, 0f, _slotBase[i].z);
                s.localScale = Vector3.one;
                var c = ContentNodes[i];
                if (c != null && CardStates[i] == (int)CardState.Back)
                {
                    c.localPosition = Vector3.zero;
                    c.localRotation = Quaternion.identity;
                    c.localScale = Vector3.one * (1f / BoosterPackOpenWindow.CardScale);    // 原版静止根 scale 1 ÷ 末帧 151
                }
            }
        }

        /// <summary>🆕 会话457：把 `Booster Window Open` 在时刻 <paramref name="t"/> 的有效曲线写到五格：
        /// `CardInBoosterPack UI n.anchoredPosition`（→ 本窗 slot.localPosition）+ 根 `localScale`（→ 本窗 slot.localScale 倍率，Content 归 1）
        /// + `Cards.m_IsActive`（前 1/60 s 整层隐藏）。`t` 超过 0.6166667 时各曲线自然停在末键。</summary>
        void ApplyWindowOpenPose(float t)
        {
            // 🆕 会话459：优先让 Unity 直接按原版 `Booster Window Open.anim` 采样（代理骨架）；取不到/异常才回退手抄键表。
            bool direct = BoosterOriginalClips.SampleWindowOpen(t);
            if (_cardsNode != null)
            {
                bool on = direct ? BoosterOriginalClips.OpenCardsActive : BoosterPackAnim.WindowOpenCardsActive(t);
                if (_cardsNode.gameObject.activeSelf != on) _cardsNode.gameObject.SetActive(on);
            }
            float s = direct ? 1f : BoosterPackAnim.WindowOpenScale(t);
            for (int i = 0; i < 5; i++)
            {
                var slot = SlotNodes[i];
                if (slot == null) continue;
                float ax, ay; Vector3 rot = Vector3.zero; Vector3 rawScale = Vector3.one * s;
                if (direct)
                {
                    Vector2 ap = BoosterOriginalClips.OpenSlotAnchored(i);
                    ax = ap.x; ay = ap.y;
                    rawScale = BoosterOriginalClips.OpenSlotScale(i) / CardScale;      // 原 clip 151 档 → 本窗归一化档（静止 = 1）
                    rot = BoosterOriginalClips.OpenSlotRotation(i).eulerAngles;
                }
                else BoosterPackAnim.WindowOpenAnchor(i, t, out ax, out ay);
                slot.localPosition = new Vector3(LayoutSpace.Px(ax * AnchorScale), LayoutSpace.Px(ay * AnchorScale), _slotBase[i].z);
                slot.localScale = rawScale;
                slot.localRotation = Quaternion.Euler(rot);
                var c = ContentNodes[i];
                if (c != null && CardStates[i] == (int)CardState.Back)
                {
                    c.localPosition = Vector3.zero;
                    c.localRotation = Quaternion.identity;
                    c.localScale = Vector3.one;
                }
            }
        }

        void StepCard(int i, float dt)
        {
            var c = ContentNodes[i];
            if (c == null) return;
            int st = CardStates[i];

            if (st == (int)CardState.Shaking)
            {
                _shakeT[i] += dt;
                float d = Mathf.Max(1e-4f, _shakeDur[i]);
                float amp = BoosterPackAnim.ProtectionShakePx(_shakeDur[i]);     // px（我们的量纲，见 BoosterPackAnim）
                float u = Mathf.Clamp01(_shakeT[i] / d);
                float ph = _shakeT[i] / d * Mathf.PI * 2f * BoosterPackAnim.ProtectionVibrato;
                float ox = Mathf.Sin(ph) * amp;
                float oy = Mathf.Cos(ph * 1.37f + 0.6f) * amp * 0.5f;
                if (SlotNodes[i] != null)
                    SlotNodes[i].localPosition = _slotBase[i] + new Vector3(LayoutSpace.Px(ox), LayoutSpace.Px(oy), 0f);
                if (u >= 1f)
                {
                    if (SlotNodes[i] != null) SlotNodes[i].localPosition = _slotBase[i];
                    BeginFlip(i);                                                // 原版 `OnComplete → ChangeState(3)`
                }
                return;
            }

            if (st == (int)CardState.Opening)
            {
                _flipT[i] += dt;
                var kind = (BoosterFlipKind)_flipKind[i];
                float dur = BoosterPackAnim.FlipDuration(kind);
                float t = Mathf.Min(_flipT[i], dur);
                // 🆕 会话459：优先直接采样原版 `Card Open Normal/Rare/Legendary.anim`（Unity 自己求四元数旋转/缩放/位移）；
                //   取不到/异常才回退旧的手抄表（30 Hz yaw + 近似 squash/jitter）。
                Vector2 dap; Quaternion drot; Vector3 dscale;
                if (BoosterOriginalClips.SampleFlip(kind, t, out dap, out drot, out dscale))
                {
                    c.localRotation = drot;
                    c.localScale = dscale;                                         // 原 clip 自带过 90° 后的 localScale.x 镜像
                    c.localPosition = new Vector3(LayoutSpace.Px(dap.x * CardK), LayoutSpace.Px(dap.y * CardK), 0f);
                }
                else
                {
                    float yaw = BoosterPackAnim.FlipYaw(kind, t);
                    float squash = BoosterPackAnim.FlipSquash(kind, t);
                    float mx = BoosterPackAnim.FlipMirrorX(kind, t);
                    float jx, jy;
                    BoosterPackAnim.FlipJitter(kind, t, out jx, out jy);
                    c.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    c.localScale = new Vector3(mx * squash, squash, squash);        // 镜像纠正（末帧 x = -1）
                    c.localPosition = new Vector3(LayoutSpace.Px(jx * CardK), LayoutSpace.Px(jy * CardK), 0f);
                }
                if (!_swapped[i] && _flipT[i] >= BoosterPackAnim.FlipRevealTime(kind)) SwapToFace(i);
                if (_flipT[i] >= dur) FinishFlip(i);
                return;
            }

            if (st == (int)CardState.Open)
            {
                // 翻开之后回 `Card Idle`（8 s 循环的旋转摆动 + anchoredPosition 漂移）。
                // 🆕 会话459：优先直接采样原版 `Booster Opening - Card Idle.anim`；失败才用手抄旋转表 + 会话458 的 IdleAnchor。
                _idleT[i] += dt;
                Vector2 iap; Quaternion irot; Vector3 iscale;
                if (BoosterOriginalClips.SampleIdle(_idleT[i], out iap, out irot, out iscale))
                {
                    c.localRotation = irot;
                    c.localScale = Vector3.one;                                     // Idle 只动旋转/位移；保持本窗归一化 scale
                    c.localPosition = new Vector3(LayoutSpace.Px(iap.x * CardK), LayoutSpace.Px(iap.y * CardK), 0f);
                }
                else
                {
                    c.localRotation = Quaternion.Euler(0f, BoosterPackAnim.IdleYaw(_idleT[i]), 0f);
                    float ix, iy;
                    BoosterPackAnim.IdleAnchor(_idleT[i], out ix, out iy);
                    c.localPosition = new Vector3(LayoutSpace.Px(ix * CardK), LayoutSpace.Px(iy * CardK), 0f);
                }
            }
        }

        void StepBursts()
        {
            if (_anchorNode == null) return;
            if (_bursts.Count == 0) return;
            float ox = 0f, oy = 0f;
            bool any = false;
            for (int k = 0; k < _bursts.Count; k++)
            {
                var b = _bursts[k];
                float local = _fxClock - b.At;
                if (local < 0f || local > BoosterPackAnim.CameraShakeDuration) continue;
                any = true;
                float u = local / BoosterPackAnim.CameraShakeDuration;
                float env = b.Decay > 0f ? Mathf.Clamp01(1f - u / b.Decay) : 1f;
                float w = Mathf.Sin(local * Mathf.PI * 2f * BoosterPackAnim.CameraShakeHz);
                ox += b.Amp * env * w;
                oy += b.Amp * env * Mathf.Cos(local * Mathf.PI * 2f * BoosterPackAnim.CameraShakeHz * 1.3f) * 0.35f;
            }
            _anchorNode.localPosition = any
                ? _anchorBase + new Vector3(LayoutSpace.Px(ox), LayoutSpace.Px(oy), 0f)
                : _anchorBase;
        }

        /// <summary>**快速开包（内部 API）**：跳过所有动画、把这一包一次性全翻开。
        /// <para>🔴 **入口判据未定 —— 原版 prefab 里【没有】这个按钮**：`Booster Pack Open Window` 的整棵树
        /// （`python 工具/menu_dump.py bundle_menus_assets_all "Booster Pack Open Window" --depth 6`）只有
        /// `Booster pack Background` / `Booster Animation Parent` / `Cards` / 5×`CardInBoosterPack` /
        /// `Tap to discover` / `Tap to close` / `Collider` —— **没有任何 skip / open-all 件**；
        /// MB 的字段表里也只有 `useQuickOpenProtection`（那是**防连开**、不是快速开包）。
        /// ⇒ 本方法**只做内部 API**（自检与将来的入口用），⛔ 不造按钮。</para>
        /// <para>语义（我们定的）：已翻的不动；没翻的直接置 `Open`（关卡背、开卡面、补角标、内容归零）；
        /// **不补播**点卡音/稀有度音/粒子（跳过动画的同一条语义），也不闪 `Tap to close` 的缩放。</para></summary>
        public void QuickOpenAll()
        {
            if (Cards == null) return;
            QuickOpens++;
            if (!WindowOpenDone)
            {
                WindowOpenDone = true;
                _openRequested = true;                       // 会话457：跳过开包 clip ⇒ 不再回事件前的等待位姿
                _openT = BoosterPackAnim.WindowOpenDuration;
                if (_cardsNode != null && !_cardsNode.gameObject.activeSelf) _cardsNode.gameObject.SetActive(true);
                for (int i = 0; i < 5; i++)
                    if (SlotNodes[i] != null)
                    {
                        // 会话457：终态 = 原版 Open.anim 末帧（anchoredPosition 静止位），不是旧的平铺位
                        Vector3 rest = RestSlotLocal(i, _slotBase[i].z);
                        _slotBase[i] = rest;
                        SlotNodes[i].localScale = Vector3.one;
                        SlotNodes[i].localPosition = rest;
                    }
            }
            for (int i = 0; i < 5; i++)
            {
                if (i >= Cards.Length) break;
                if (CardStates[i] == (int)CardState.Open) continue;
                if (!Opened[i])
                {
                    Opened[i] = true;
                    if (CardsLeft > 0) CardsLeft--;
                }
                if (SlotNodes[i] != null) SlotNodes[i].localPosition = _slotBase[i];
                // 🔴 2026-10-17（T19 收尾）：命中区**保持开着** —— 翻开的卡可以再点开详情窗（原版 `CardClicked`）。
                // （原来这里有一句 `SlotHits[i].gameObject.SetActive(false);`，已删）
                SwapToFace(i);
                ResetContent(i);
                ApplyCardBadges(i);
                CardStates[i] = (int)CardState.Open;
                _idleT[i] = 0f;
            }
            if (DiscoverNode != null) DiscoverNode.gameObject.SetActive(false);
            if (CloseNode != null) CloseNode.gameObject.SetActive(true);
            Debug.Log("[BoosterPack] 快速开包（内部 API）：5 张直接全翻（原版无此入口 —— 见 `QuickOpenAll` 注释）");
        }

        /// <summary>翻开之后那两个角标（判据逐条见文件头那张表）。</summary>
        void ApplyCardBadges(int i)
        {
            if (Cards == null || i >= Cards.Length) return;
            var c = Cards[i];
            bool canUp = ReadyForLevelUp(c);
            if (UpBadges[i] != null) UpBadges[i].SetActive(canUp);
            bool isNew = IsNewCard(c);
            if (NewBadges[i] != null) NewBadges[i].SetActive(isNew);
        }

        /// <summary>`BasicCardUI.ToggleCarUpgradeIfNeeded` 的判据是 `CardServices.CheckForCardUpgrade(card)`
        /// —— **服务端数据，本地没有** ⇒ 用工程既有的 `CardProgress.CanUpgrade`（与卡片详情窗同一份）。
        /// ⚠️ 拥有数那一半是「给足」⇒ 单看它**恒真**；
        /// 🔴 **但 2026-10-12 起整条【恒假】**：用户裁定「默认最高级」⇒ `CardProgress.Level` 缺省 = `MaxLevel`
        /// ⇒ `CanUpgrade` 的第一句 `l &lt; MaxLevel` 就返回 false（**这不是新缺陷，是那一裁定的必然后果**）。
        /// ⚠️ **改这一条之前先读文件头那一格**（含「层别删」那条）。</summary>
        public static bool ReadyForLevelUp(CardDef c)
        {
            return c != null && CardProgress.CanUpgrade(c.Id, c.Rarity, c.Type);
        }

        /// <summary>`BasicCardUI.ToggleNewCardBadge(GetOwnedCount(card) == 1)` —— 这是你**第一张**。
        /// ⚠️ 我们的 `CardProgress.Owned` 默认就给足（≥ 卡组上限 + 9）⇒ 这一条**恒假**（见文件头）。</summary>
        public static bool IsNewCard(CardDef c)
        {
            return c != null && CardProgress.Owned(c.Id, c.Rarity) == 1;
        }

        /// <summary>`CardInBoosterPack.TryHighlightCardback(bool)`：悬停 ⇒ 整卡 ×**1.1**，补间 **0.3 s**。
        /// ⚠️ 批处理里没有帧循环（DOTween 补间跑不完）⇒ **直接设值**，把原版的补间时长记在这。
        /// ⚠️ 缩的是**卡那一层**（`2DCard` 及三个角标 + 卡背），**不缩命中区**（缩了指针一抖就掉出去）。</summary>
        public void Hover(int i, bool on)
        {
            if (i < 0 || i >= 5) return;
            float s = on ? HoverScale : 1f;
            var one = Vector3.one * s;
            ScaleCardLayers(BackNodes[i] != null ? BackNodes[i].transform : null, one);
            ScaleCardLayers(FaceNodes[i] != null ? FaceNodes[i].transform : null, one);
            ScaleCardLayers(UpBadges[i] != null ? UpBadges[i].transform : null, one);
            ScaleCardLayers(NewBadges[i] != null ? NewBadges[i].transform : null, one);
            ScaleCardLayers(BanIcons[i] != null ? BanIcons[i].transform : null, one); OutlineCardback(i, on);
        }

        /// <summary>把一层卡件补到 <paramref name="to"/>（原版 `TryHighlightCardback` 的
        /// `DOTween.Kill(gameObject)` + `DOScale(transform, …, **0.3 s**)`；常量 = <see cref="HoverTime"/>，
        /// `_DAT_1834b2dc8` 实读 0.3 · 倍率 `_DAT_1834b31f8` 实读 **1.1** ⇒ 与 <see cref="HoverScale"/> 一致）。
        /// <para>⚠️ 批处理 / 非播放态**直接设值**（DOTween 补间跑不完，同 `DraftModeWindow` 那五条动画的口径）。</para>
        /// <para>🔴 原版打的是**整个 `CardInBoosterPack` 根**；我们逐层打（⛔ 不缩命中区 —— 缩了指针一抖就掉出去，
        /// 这条差异见 <see cref="Hover"/> 的注释，不是这一笔改出来的）。</para></summary>
        static void ScaleCardLayers(Transform t, Vector3 to)
        {
            if (t == null) return;
            if (!Application.isPlaying) { t.localScale = to; return; }
            var go = t.gameObject;
            DG.Tweening.DOTween.Kill(go);
            DG.Tweening.ShortcutExtensions.DOScale(t, to, HoverTime);
        }

        /// <summary>播这一档的粒子（原版 `ChangeState(3)` 里 `Instantiate(contentByRarities[i].particles, card.transform)`）。
        /// 🔴 **只出声、不静默**：效果库没生成 / 里没有这一条时打警告并**记下来**（自检也看这个列表）。</summary>
        // 🆕 会话478（SHELL-SHOP-013/014 残余）：翻牌粒子必须活在窗口的整个生命周期里。
        //   原版 `Instantiate(contentByRarities[rarity].particles, card.transform)` 没有 AnimFXController，
        //   从不按 clip 时长自毁；Rarity3/4 的 `Glow lingering`（loop=true）翻完仍亮，直到开包窗/卡被销毁。
        //   旧码传 -1 让 `WarpforgeEffectPlayer.AutoLifetime()` 按 RarityFxLifetime（= 翻牌 clip 0.667/1.167s）
        //   到点 Destroy —— 实测 trace：Rarity2 特效 4 颗粒子在点后 ≈0.685s 整个消失，常亮描边从未存在。
        //   这里给一个远超窗口寿命的显式寿命：非循环粒子照自己的 duration/lifetime 自然结束，循环的留到关窗随父件销毁。
        const float FlipFxKeepAliveSeconds = 3600f;
        void PlayCardFx(int i)
        {
            if (Cards == null || i >= Cards.Length) return;
            string fx = CardFxFor(RarityInt(Cards[i]));
            var player = WarpforgeVFX.WarpforgeEffectPlayer.Play(fx, VfxAnchors[i], Vector3.zero, 1f, FlipFxKeepAliveSeconds);
            if (player == null)
            {
                Debug.LogWarning("[BoosterPack] 第 " + (i + 1) + " 张的翻牌粒子 `" + fx + "` **没播出来**"
                                 + " —— 要么效果库没生成（`-executeMethod EffectLibraryBuilder.Run`），"
                                 + "要么 `BoosterPackExporter.Run` 还没跑过。这一格会**只有卡、没有粒子**。");
                return;
            }
            // 🔶 自己设计（非原版队列号）：原版粒子走 UI 透明管线；本工程所有自建层共用一条透明队列，
            //   背景 = QShade(3122)、第 i 格卡面 = QCard+i*CardStride+2。粒子 prefab 自带 queue=3000 ⇒ 画在
            //   背景**之前**被整块盖住（实测 trace：4 颗 Rarity2 粒子 playing=true/count>0/visible=true 却屏上无光，
            //   只剩 SDF 硬描边）。与 `LiftPackParticles` 同一手法：每颗渲染器换实例材质、把队列提到**本格卡面
            //   之上、下一格之下**（q0+3，与角标同档；≤ 3146 < QHint 3148）。不新造全局档位、不碰资产原件。
            int fxQueue = QCard + i * CardStride + 3;
            int fxLifted = LiftFlipFx(player.transform, fxQueue);
            Debug.Log("[BoosterPack] 翻牌粒子 `" + fx + "` 队列提到 " + fxQueue + "（本格卡面 " + (fxQueue - 1)
                      + " 之上 · 下一格之下）renderers=" + fxLifted + " · 显式寿命 " + FlipFxKeepAliveSeconds.ToString("F0") + " s（随窗销毁）");
            PlayedFx.Add(fx);
        }

        /// <summary>把一次翻牌特效子树里的粒子渲染器提到指定透明队列（见 <see cref="PlayCardFx"/>）。
        /// 与 <see cref="LiftPackParticles"/> 同口径：必须 `new Material(...)`，不改共享资产。</summary>
        static int LiftFlipFx(Transform root, int queue)
        {
            if (root == null) return 0;
            int n = 0;
            var rs = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            for (int k = 0; k < rs.Length; k++)
            {
                var r = rs[k];
                if (r == null || r.sharedMaterial == null) continue;
                var m = new Material(r.sharedMaterial);
                m.renderQueue = queue;
                r.sharedMaterial = m;
                n++;
            }
            return n;
        }

        /// <summary>4 个开卡包粒子 prefab 的名字。**判据 = `CardInBoosterPack.contentByRarities[]` 逐条实读**
        /// （`0/1 → Rarity 1` · `2 → Rarity 2` · `3 → Rarity 3` · `4/5 → Rarity 4`），名字本身出自
        /// `boosterpacks_assets_all` 里那 4 个 GameObject。
        /// 🔴 **表只此一份**：`WarpforgeArena1/Editor/BoosterPackExporter.cs` 的根表**转调这里**
        /// （编辑期程序集引用运行期程序集是允许的、反过来不行 ⇒ 表必须放在这一侧）。
        /// ⚠️ `工具/extract_missing_shaders.py` 的 `BOOSTER_GROUPS.roots` 里也有同 4 个名字 —— 那是 python，
        ///    只能各写一份（重打包要用），两处的注释互相指认。</summary>
        public static readonly string[] CardFxNames =
        {
            "Boosterpack Open Card Rarity 1",
            "Boosterpack Open Card Rarity 2",
            "Boosterpack Open Card Rarity 3",
            "Boosterpack Open Card Rarity 4",
        };

        /// <summary>稀有度档 → 粒子 prefab 名（分组见 `CardFxNames`）。</summary>
        public static string CardFxFor(int rarity)
        {
            if (rarity <= 1) return CardFxNames[0];
            if (rarity == 2) return CardFxNames[1];
            if (rarity == 3) return CardFxNames[2];
            return CardFxNames[3];
        }

        // ============================================================ 时间

        /// <summary>原版 `BoosterPackOpenWindow.Update`：累加 `timeAlive`；到 `timeToShowHelpText`（**10 s**）
        /// 且提示还藏着 ⇒ 把 `Tap to discover` 打开并淡入（我们直接开）。
        /// ⚠️ 批处理里没有帧循环 ⇒ 自检**直调本方法**（和 `WindowButton.Enter/Exit` 同一条口径）。</summary>
        public void AddTime(float dt)
        {
            if (dt <= 0f) return;
            if (TimeAlive >= HelpDelay) return;
            TimeAlive += dt;
            if (TimeAlive < HelpDelay || !HelperHidden) return;
            HelperHidden = false;
            if (DiscoverNode != null) DiscoverNode.gameObject.SetActive(true);
            Debug.Log("[BoosterPack] 静止 " + HelpDelay.ToString("F0") + " s ⇒ `Tap to discover` 出现"
                      + "（原版 `Update` 里 `timeToShowHelpText` 那条）");
        }

        /// <summary>三条时钟各走各的（⛔ 别合并）：`AddTime` = `timeToShowHelpText` 的累加器、
        /// `Tick` = `Tap to close` 的闪烁、`Advance` = 开包/翻牌/抖动。</summary>
        void Update()
        {
            if (_nativePocActive) return;   // 会话462：原生 PoC 宿主自走原版 AnimationEvent/计时；旧自建时钟（含兜底日志）整条不跑。默认 false 时等价于原单行。
            if (_nebulaRtCam != null && _nebulaRT != null) { try { _nebulaRtCam.Render(); } catch { } }
            AddTime(Time.deltaTime); Tick(Time.deltaTime); Advance(Time.deltaTime); FlickerProbeTick();
        }

        // ============================================================ 数据：这一包是哪 5 张

        /// <summary>商品主图 → 阵营（`CardDef.Faction` / `CardArmy` 枚举名 = `Resources/Cardbacks.json` 的 `defaults[].army` 键）。
        /// **判据 = 原版 SO 自己的字段**：`Booster Pack Ultramarines.json` 的
        /// `containerPreviewImage.m_SubObjectName = "40K_shop_offer_booster_UM"` ⇒ **那张图就是那个阵营的**。
        /// 🆕 会话455（2026-12-27）：补全为**官方在售「增强包」13 件**（`ShopOfflineModShelf.Rows[]` 的 `Art` ↔ `ArmyKey`，逐件见
        /// `Editor/ShopOfflineModStore_Assert.cs` OFFM-02/08）。原来只认 4 个主图名 ⇒ 「基因窃取者教团」等 9 件的官方主图落到 null
        /// ⇒ `CardArt.CardBack(null)` / `CardBackSdf(null)` 返 null ⇒ 开包窗 5 格卡背/SDF 全缺（白底上只剩 toast/等级条）。
        /// ⚠️ 名字对不上时不算错、但要**出声**（`ArmyOfArt` 返回 null ⇒ 全卡池）。
        /// </summary>
        public const string ArtUM = "40K_shop_offer_booster_UM";
        public const string ArtSautekh = "40K_shop_offer_booster_Sautekh";
        public const string ArtSpaceWolves = "40K_shop_offer_booster_Space_Wolves";
        public const string ArtLeviathan = "40K_shop_offer_booster_leviathan";
        public const string ArtGeneric = "40K_shop_offer_booster_generic";
        // 🆕 会话455：官方在售 13 件里其余 9 件的 ForegroundImage 导入名（逐字 = `Resources/Art/boosterpack/` 的 PNG 名 = `ShopOfflineModShelf.Rows[].Art`）。
        public const string ArtGoff = "40K_shop_offer_booster_Ork";
        public const string ArtSaimHann = "40K_shop_offer_booster_SaimHann";
        public const string ArtBlackLegion = "40K_shop_offer_booster_BL";
        public const string ArtTauEmpire = "40K_shop_offer_booster_Tau";
        public const string ArtSororitas = "40K_shop_offer_booster_Sororitas";
        public const string ArtGenestealers = "40K_shop_offer_booster_Genestealers";
        public const string ArtAstraMilitarum = "40K_shop_offer_booster_AM";
        public const string ArtDarkAngels = "40K_shop_offer_booster_Dark_Angels";
        public const string ArtEmperorsChildren = "40K_shop_offer_booster_Emperors_Children";

        /// <summary>主图名 → 阵营（13 件官方在售主图全覆盖；返回值直接喂 `CardArt.CardBack(army)` / `CardBackSdf(army)` /
        /// `BoosterPackAssets.TryGetPrefabForArmy(army)` / `BoosterTermOf(army)`）。
        /// 值 = 各 offer 的原版 `Armies/&lt;ArmyKey&gt;` 键尾（= `ShopOfflineModShelf.Rows[i].ArmyKey` = `CardArmy` 枚举名）；
        /// 图名带历史拼写（`Ork` / `BL` / `Tau` / `AM` / `Dark_Angels` / `Emperors_Children` / `leviathan` 小写）⇒ **逐字**匹配，不改大小写。
        /// `_generic` = 原版「全卡池」通用图，**没有阵营** ⇒ null。</summary>
        public static string ArmyOfArt(string art)
        {
            switch (art)
            {
                case ArtUM: return "Ultramarines";
                case ArtGoff: return "Goff";                    // 主图是 Orks；阵营 id / 卡背 defaults 键 = Goff（CardArmy 20）
                case ArtSaimHann: return "SaimHann";
                case ArtSautekh: return "Sautekh";
                case ArtBlackLegion: return "BlackLegion";
                case ArtLeviathan: return "Leviathan";
                case ArtTauEmpire: return "TauEmpire";
                case ArtSororitas: return "Sororitas";
                case ArtGenestealers: return "Genestealers";
                case ArtAstraMilitarum: return "AstraMilitarum";
                case ArtDarkAngels: return "DarkAngels";
                case ArtEmperorsChildren: return "EmperorsChildren";
                case ArtSpaceWolves: return "SpaceWolves";
                default: return null;                    // 含 `_generic`：**没有阵营** ⇒ 全卡池；认不出的图名也不猜
            }
        }

        /// <summary>🆕 会话455：**报价 → 阵营**（`Build` 的唯一入口）。对**真实容器条**（`IsRealContainerOffer`：Source = 官方容器派生/离线自设店 且 ContainerId 非空）
        /// 优先用权威字段 `ShopOffer.ContainerArmy` —— 原版 `CardArmy` 枚举整数（`ArmyIcons.Table`：10 Ultramarines … 130 SpaceWolves），
        /// 生产 13 件来自 `ShopOfflineModShelf.Rows[].Army`（原始 `shop_offers.json` 的 army 枚举），真实容器行来自原版 SO 的 `cardArmy`。
        /// ⚠️ 被自检夹具改写成**非真实条**（如 `B98A5_Assert` 把槽 3 临时换成 Leviathan 立绘：`ContainerId = null`、`Art = …_leviathan`，其它字段原样留着）
        ///    时**不许**再信残留的 `ContainerArmy`，回落主图名反查 `ArmyOfArt`（那里唯一输入就是 Art）。
        /// 0/认不出/主图不认识 ⇒ null（全卡池；调用方照旧出声）。</summary>
        public static string ArmyOfOffer(ShopOffer o)
        {
            // ⚠️ `ShopOffer` 是 struct ⇒ 没有 null 档；空报价 = default（ContainerArmy=0 · Art=null）⇒ 落到 `ArmyOfArt(null)` = null。
            if (o.IsRealContainerOffer && o.ContainerArmy > 0)
            {
                string fac = ArmyIcons.Faction(o.ContainerArmy);
                if (!string.IsNullOrEmpty(fac)) return fac;
            }
            return ArmyOfArt(o.Art);
        }

        /// <summary>稀有度串 → 原版 `CardRarity` 枚举整数（= `card.rarity` = `contentByRarities[].rarity`）。
        /// 判据（一手）：`d:/2/tools/decomp_full/SupportMethods__GetCardRarityFromInt.c` =
        /// `Enum.TryParse&lt;CardRarity&gt;(card.rarity.ToString())`；`dump.cs` 的
        /// `enum CardRarity { None=0, Common=1, Rare=2, Epic=3, Legendary=4, Special=5 }`；
        /// `CardInBoosterPack__Initialize.c:63` 把 `GetCardRarityFromInt` 的结果同时喂给
        /// `CardRarityColorsSO.GetColor`、`contentByRarities` 查表与音频/粒子分组（`0/1 → Rarity 1` 等）。
        /// 🔴 会话466 订正（SHELL-COLL-009）：旧实现把 common / special 都落到 **0 (None)** ⇒
        ///   ① `BoosterRarityColor(0)` = None 白 α1：普通卡会把 SDF `_Outline` 染成**不透明白**（原版 Common 是暗蓝）；
        ///   ② Special 卡拿不到 colors[5]（红橙），且粒子 / 音效 / 翻牌 clip 被错分到 Rarity1 / Normal。
        /// ⚠️ 下游逐处核过：`CardFxFor` / `WindowSounds.BoosterRarityCue` 的 `&lt;=1`、`BoosterPackAnim.KindForRarity`
        ///   的 `3 || 5` 已按原版分组写好；「有传奇」判定统一收成 `== 4`（Special=5 不再冒充传奇 ——
        ///   `BoosterOpenLedger.AnyLegendary` 与既有 `ShopPhaseCAssert` 同步改）。</summary>
        public static int RarityInt(CardDef c)
        {
            if (c == null) return 0;
            switch (c.Rarity)
            {
                case "common": return 1;
                case "rare": return 2;
                case "epic": return 3;
                case "legendary": return 4;
                case "special": return 5;
                default: return 0;                       // None / 认不出 ⇒ 枚举 0
            }
        }

        // ============================================================ ✅ 已复刻（2026-11-04 · B141-W34 · 5-18）
        //  原版 `CardRarityColorsSO`（`bundle_menus_assets_all/MonoBehaviour/CardRarityColorsSO.json`，
        //  pid `764426219195092032`，本包只被 5 份 `CardInBoosterPack.cardRarityColors` 引用）的 `colors[0..5]` 逐字现读。
        //  ⚠️ **⛔ 别和 `Core/RarityColors.cs` 那张表混**：那份服务的是**卡牌行**（`CardUIDisplayColorsSO`，
        //  pid -2272266055686004801），与本表**两个用途**（判据见 `RarityColors.cs` 文件头注）。
        //  ✅ 已复刻（2026-11-04 · B141-W34 · 5-18）：原版 `CardInBoosterPack.Initialize` 在**翻牌之前**
        //  就把这张卡的 `Card Highlight And Shadow` 的 `_Outline` 染成稀有度色（判据链见 `BoosterRarityColors` 那段头注）。
        //  用法（`d:/2/tools/decomp_full/CardInBoosterPack__Initialize.c:63`）：`SupportMethods.GetCardRarityFromInt(card.rarity)`
        //  → `CardRarityColorsSO.GetColor(so, rarity)` → **`Card2DController.ChangeHighlightColor(color, 0, instant:1, 0)`**
        //  ⇒ `param_3 == 0` 那一支取 `+0x48` = 字段 `highlightAndShadowColorChanger` = 节点 **`Card Highlight And Shadow`**
        //  的 `UIImageMaterialColorChanger`，`DoColorChange(..., propId = *(this+0x84), ...)`；而 `Card2DController..ctor`
        //  里 `+0x84 = Shader.PropertyToID(<_Outline>)`（`__ChangeShadowColor` / `ToggleCardShadow` 用的是 `+0x80`）
        //  ⇒ **落点 = 那张 SDF 层的 `_Outline`**，我们的等价物 = `CardView.SetOutline(color)`。
        //  ⚠️ **原样保留两个异常值**（`B131` B11：Common/rarity1 的 **α = 0**、Legendary/rarity4 的 **r = 1.282 > 1**）——
        //  不 clamp、不改写（铁律 18·0：需要拍板的一律照原版）。
        //  🆕 会话466（SHELL-COLL-009 · `CardInBoosterPack__ChangeState.c` + `Card2DController__ToggleHighlight.c` 实读）：
        //  上面那一步**不是终态**。`Initialize` 末尾 `ChangeState(1)`（`:52/:55`）对正面与卡背各调一次
        //  `ToggleHighlight(on:0, …, instant:1)` ⇒ 把两面 `_Outline.a` 都写成 **0**（RGB 保留稀有度色）；
        //  玩家点牌进入 `ChangeState(3)`（`:149/:152`）时：卡背 `ToggleHighlight(0, isCardback:1, instant:0)` 淡出到 0，
        //  **正面 `ToggleHighlight(1, isCardback:0, instant:1)`** —— `ToggleHighlight.c` 里新色的高 32 位是
        //  `CONCAT44((float)param_2, (int)puVar3[1])`，即 **RGB 取材质当前值、α 直接取 `on`（= 1.0）**，`instant=1`
        //  `DoColorChange` 走 `Material.SetColor` 立即落值 ⇒ **翻开后正面 SDF 描边的真值 = 稀有度 RGB + α 1.0**
        //  （不是 SO 里给初始化用的 α .667/.639；HDR r=1.282 仍原样）。
        //  所以 ① `RarityInt` 必须按枚举给 1..5（旧码 common/special→0 会拿错表项：白/白），
        //       ② 真正写进正面的颜色走 `BoosterRarityOutlineColor`（α=1），不直接拿 `CardRarityColorsSO` 的 α。
        public static readonly Color[] BoosterRarityColors =
        {
            /* 0 None      */ new Color(1f, 1f, 1f, 1f),
            /* 1 Common    */ new Color(0.03671235218644142f, 0.26070666313171387f, 0.31132078170776367f, 0f),
            /* 2 Rare      */ new Color(0.07176104187965393f, 0.5660377740859985f, 0.05606977641582489f, 0.6666666865348816f),
            /* 3 Epic      */ new Color(0.5647059082984924f, 0.054901957511901855f, 0.525894820690155f, 0.6666666865348816f),
            /* 4 Legendary */ new Color(1.282163381576538f, 0.470490038394928f, 0f, 0.6666666865348816f),
            /* 5 Special   */ new Color(0.8235294222831726f, 0.16078431904315948f, 0f, 0.6392157077789307f),
        };

        /// <summary>原版 `CardRarityColorsSO.GetColor(rarity)` 的等价物（越界/认不出 ⇒ 第 0 档，同
        /// `Core/RarityColors` 那条 fallback 口径）。</summary>
        public static Color BoosterRarityColor(int rarity)
        {
            if (rarity < 0 || rarity >= BoosterRarityColors.Length) rarity = 0;
            return BoosterRarityColors[rarity];
        }

        /// <summary>翻开后正面 `Card Highlight And Shadow` 的 `_Outline` 最终色（🆕 会话466 · SHELL-COLL-009）。
        /// <para>**不是**直接返回 `BoosterRarityColor`：原版 `CardInBoosterPack__ChangeState.c:152` 在翻牌开始那一拍调
        /// `ToggleHighlight(on:1, isCardback:0, instant:1)`；`Card2DController__ToggleHighlight.c` 取材质当前 `_Outline`
        /// 的 RGB，把 α 写成 `(float)on` = **1.0**，`UIImageMaterialColorChanger__DoColorChange` 在 instant 时不走补间、
        /// 直接 `Material.SetColor` ⇒ 翻开后正面描边 = **稀有度 RGB + α 1.0**（SO 里的 α .667/.639 只用于 Initialize 的初始写入，
        /// 随后被 `ChangeState(1)` 归零，翻开时又被 `on` 覆盖）。</para>
        /// <para>⚠️ RGB 原样（含 Legendary r=1.282163&gt;1 不 clamp）；索引必须是 `CardRarity` 枚举值
        /// （1 Common / 2 Rare / 3 Epic / 4 Legendary / 5 Special / 0 None），由 <see cref="RarityInt"/> 给出。</para></summary>
        public static Color BoosterRarityOutlineColor(int rarity)
        {
            var c = BoosterRarityColor(rarity);
            c.a = 1f;                                     // 原版 ToggleHighlight(on:1) 的直接取值
            return c;
        }

        /// <summary>摇这一包。规则来自**原版自己的出厂文案**（`Booster Pack Ultramarines` SO 的
        /// `itemDescriptionKey = Item_Description/BoosterPackExplanationUltramarines`，文案原文见
        /// `BoosterInfoPopup.DescSample`）：
        ///   · 「Contains **5** cards for the … army.」（与 prefab 里正好 **5** 个 `CardInBoosterPack` 互证）
        ///   · 「At least one of the cards is guaranteed to be **Rare or better**」
        /// 🔴 **哪 5 张是我们摇的**（原版走服务端 drop table，那两张 `DT *` 本地没导出来）。
        /// ⚠️ 用 `System.Random(seed)` **可复现**（原版 `Initialize` 里那句 `ListExtensions.Shuffle` 是无种子的）。
        /// 阵营池不够 5 张 / 没有 rare+ 时**出声**并退让，不静默。</summary>
        public static CardDef[] RollPack(string army, int seed)
        {
            // 会话462：这是旧的自拟兜底随机（真实商店/开包走 `BoosterTables` 原版权重，那条表本身已干净且不改概率）。
            // 兜底池也只收玩家可见的官方卡：`IsOfficialVisible` 同时剔掉 13 张自设 `TRANSFORM_*`（它们 `cbrc=0`，
            // 旧池确实可能抽中）与 `show=0` 隐藏行；保留原版 `cantBeRandomlyCreated==0` 判据。
            var raw = CardDatabase.Load();
            var pool = new List<CardDef>(raw.Count);
            for (int i = 0; i < raw.Count; i++) if (CardDatabase.IsOfficialVisible(raw[i])) pool.Add(raw[i]);
            var list = string.IsNullOrEmpty(army) ? pool : CardDatabase.OfFaction(pool, army);
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[BoosterPack] ⚠️ 阵营 `" + army + "` 在官方可见卡池里一张都没有 ⇒ 退回官方可见全池");
                list = pool;
            }
            // 🔴 **2026-10-28（B93_Q8）：原版卡包池的判据 = `cantBeRandomlyCreated == 0`** —— 见
            //   `资料/完全复刻/判据/B93_Q8_开包过滤判定.md`。硬证据：原版 drop table 的 **329 条白名单**里
            //   `show=0` / `inv=10 / 5` / `cbrc=1` 一条都没有；而 4 个本地有掉落表的阵营，卡池 − 白名单
            //   **逐张 == 卡池里 `cbrc=1` 的那批**（22/18/12/10）。
            //   ⚠️ 官方可见池仍保留 `show=5` 的战场环境卡（`defence`·`inv=5`），再由下一条 `cbrc=1` 排除；
            //   不按 `inventoryOptions` 筛（否则会把 `show=5` 的合法卡整类误删）。
            {
                var filtered = new List<CardDef>(list.Count);
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && !list[i].CantBeRandomlyCreated) filtered.Add(list[i]);
                if (filtered.Count == 0)
                    Debug.LogWarning("[BoosterPack] ⚠️ 阵营 `" + army + "` 剔掉 `cantBeRandomlyCreated` 之后一张不剩 ⇒ "
                                     + "退回本阵营官方可见池（仍不含自设/隐藏卡；会开出原版不会出的卡，如实出声）");
                else list = filtered;
            }
            var rare = new List<CardDef>();
            var rest = new List<CardDef>();
            for (int i = 0; i < list.Count; i++)
                (RarityInt(list[i]) >= 2 ? rare : rest).Add(list[i]);
            if (rare.Count == 0)
                Debug.LogWarning("[BoosterPack] ⚠️ 阵营 `" + army + "` 里**没有 rare 及以上的卡** ⇒ "
                                 + "「至少一张 Rare or better」这条**这一包满足不了**（如实说，不换别的卡凑）");

            var rnd = new System.Random(seed);
            var pick = new List<CardDef>();
            if (rare.Count > 0) pick.Add(rare[rnd.Next(rare.Count)]);
            // 剩下 4 张从「除了已选那张以外的全部」里抽
            var others = new List<CardDef>();
            // 🔴 2026-10-28（B93_Q8 顺手发现 #1）：原来无条件读 `pick[0]` —— `rare.Count == 0` 时 `pick` 为空
            //   ⇒ `ArgumentOutOfRangeException`（而上面那条告警恰好写着"这种情况会发生"）。
            if (pick.Count > 0) { for (int i = 0; i < list.Count; i++) if (list[i] != pick[0]) others.Add(list[i]); }
            else others.AddRange(list);
            for (int k = 0; pick.Count < 5 && others.Count > 0; k++)
            {
                int j = rnd.Next(others.Count);
                pick.Add(others[j]);
                others.RemoveAt(j);
            }
            while (pick.Count < 5) pick.Add(list[rnd.Next(list.Count)]);   // 池子太小才会走到这（上面已出声）
            // 原版 `Initialize` 里那句 `Shuffle` ⇒ 顺序也打乱
            for (int i = pick.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                var t = pick[i]; pick[i] = pick[j]; pick[j] = t;
            }
            return pick.ToArray();
        }

        /// <summary>把「原版有、我们没做 / 只能做等价物」的几处**当场出声**（红线：不许静默失败）。</summary>
        void HintGaps()
        {
            Debug.Log("[BoosterPack] 如实标注：① **卡包内容是我们摇的**（原版走服务端 drop table，"
                      + "`DT Ultramarines All(R2+)` —— ⚠️ 2026-10-28 订正（B93_Q8 现核）：原写「本地没导出来」**不成立**，34 份 `DT *` + 11 个 Booster 容器都在 `assets_full`（以前因**文件名带空格**漏检）；判别字段 = `cantBeRandomlyCreated`）；"
                      + "② **翻牌动画是代码补间**（判据 = 原版 7 条 clip 的关键帧，采样表在 `BoosterPackAnim`）"
                      + " —— 原版是 legacy `Animation` 播 clip，我们**不能**直接播（坐标系/缩放/锚点都对不上）；"
                      + "③ **相机抖是等价物**（菜单层没有相机 ⇒ 抖卡容器；包络/时长我们挑的；"
                      + "传奇第一条的幅度取 preset 缺省值、本地查不到 ⇒ 不抖）；"
                      + "④ **防连开（60 s 内连开）已实现**（`BoosterPackAnim.StepProtection`）；"
                      + "⑤ **快速开包只有内部 API `QuickOpenAll()`** —— 原版 prefab 里没有这个入口；"
                      + "⑥ `OpenCardbacks` clip 不接（已查清 = `DeckGeneralInfoDemo.cardbacksAnimation`，0.25 s · Once · 消费者 `PracticeModePopup.BuildCardbacks`，与开包窗无关）；"
                      + "⑦ 底幕 = 原版 `Shader Graphs/Nebula` 材质（wf_menus_nebula.bundle），贴图 `_MainTex=Noise Combined` / `_DistortTex=RippleSubtle`；原版运行期实测 `_Distort_Scale/_Distort_Strength` 全程保持0，D4 现同样钉0（会话460 订正，不再写 Background Shake 曲线值）；底幕 shader 实测 = `" + BackgroundShaderName + "`。"
                      + "✅ 音效已接（2026-10-17 `W_G`；cue 本地都有）。详见 `Shell/BoosterPackOpenWindow.cs` 文件头"
                      + " 与 `Shell/BoosterPackAnim.cs` 文件头");
        }

        public string Dump()
        {
            int open = 0;
            for (int i = 0; i < 5; i++) if (CardStates[i] == (int)CardState.Open) open++;
            return "BoosterPack[" + Page + "/" + Index + "] 阵营 " + (string.IsNullOrEmpty(Army) ? "<全池>" : Army)
                   + " · 5 张 · 已翻 " + (5 - CardsLeft) + " · 收尾 " + open + "/5"
                   + " · 开包 clip " + (WindowOpenDone ? "播完" : (_openRequested ? _openT.ToString("F3") + "s" : "等包炸完 (t=2.0)"))
                   + " · 防连开 " + ProtectionDelay.ToString("F2") + "s"
                   + " · 快速开包 " + QuickOpens + " 次"
                   + " · 粒子 " + PlayedFx.Count + " 次"
                   + " · 取不到的图 " + MissingArt.Count + " 张";
        }

        // ═══════════ 2026-10-27（B9_W20WIRE）：背景 `AnimateUIMaterialProperty` 接线 ═══════════
        // 判据：原版 `Booster pack Background` 上挂 `AnimateUIMaterialProperty`
        //   （`floatProperty1 = _Distort_Scale 0` · `floatProperty2 = _Distort_Strength 0`，两个属性都在
        //    `Shader Graphs/Nebula` 的 `m_Floats` 里 —— `B8_AS_特效侧施工单.md` §3·3 表 #2）。
        // 驱动 = `Booster Window - Background Shake On Open`（0.9167 s · `m_Legacy: 1` · 60 fps）的两条
        //   `floatProperty1.value` / `floatProperty2.value` 曲线，键值**现读**自
        //   `WarpforgeVFX/Animations/Booster Window - Background Shake On Open.anim`（逐键含 in/outSlope，见 `BgCurve1/2`）。
        // 🔴 为什么不是「挂 `Animation` 组件播那条 clip」：那份 `.anim` **不在任何 `Resources/` 下** ⇒ 运行期
        //   `Resources.Load<AnimationClip>` 取不到；而 legacy clip 里的 MonoBehaviour 曲线又只有 `Animation`
        //   组件推得动（本工程的 `AnimationClip` 运行期重建口 `BuildClip` 只绑 Transform/GameObject 两族）。
        //   ⇒ 走本工程既有做法（同 `BoosterPackAnim` 的「采样表 + 代码补间」）逐帧写 `floatPropertyX.value`。
        WarpforgeVFX.AnimateUIMaterialProperty _bgAnim;
        float _bgShakeT;
        static AnimationCurve _bgC1, _bgC2;
        static bool _nebulaWarned;

        /// <summary>🆕 会话457：底幕是否已换成原版 Nebula 材质（自检/诊断读口；false = 未用 Nebula，见 <see cref="BackgroundNebulaFallbackActive"/>）。</summary>
        public bool BackgroundNebulaActive { get; private set; }
        /// <summary>🆕 会话469：Nebula 不可用、已走 <see cref="NebulaFallbackColor"/> 纯色回退（诊断读口；正常 Player=false）。</summary>
        public bool BackgroundNebulaFallbackActive { get; private set; }
        bool _nebulaFallbackLogged;

        /// <summary>🆕 会话469（SHELL-SHOP-012 余项）：Nebula 挂不上时的**纯色回退**（不是 Nebula 的替代品，只是不再用出厂白底）。
        /// · 常态（白 tint）：把 Sprites/Default 的 `_Color` 设为 <see cref="NebulaFallbackColor"/>（原版 idle 实拍左区均值）。
        /// · 传奇橙 tint（`BgLegendary`，HDR）不是白 ⇒ 原样保留原版配置色，不编造未采过的传奇底幕均值。
        /// · 只写 BgQuad 自己的材质颜色，不碰 Nebula 材质/参数；一行日志出声。</summary>
        void ApplyNebulaSolidFallback(string why)
        {
            if (BgQuad == null) return;
            Color tint = BgQuad.Tint;
            bool plain = tint.r > 0.999f && tint.g > 0.999f && tint.b > 0.999f && tint.a > 0.999f;
            if (plain) BgQuad.SetTint(NebulaFallbackColor);
            BackgroundNebulaFallbackActive = true;
            if (!_nebulaFallbackLogged)
            {
                _nebulaFallbackLogged = true;
                Debug.LogWarning("[BoosterPack][NEB] 回退：原版 Nebula 不可用（" + why + "）⇒ 底幕纯色 "
                    + (plain ? "NebulaFallbackColor=" + NebulaFallbackColor + "（原版 idle 实拍均值 45.5,5.3,55.2）" : "保留传奇 tint=" + tint)
                    + "；不是 Nebula 渲染，仅避免白底。");
            }
        }
        /// <summary>🆕 会话457：当前底幕材质 shader 名（诊断读口；未换成 Nebula 时是 `Sprites/Default`）。</summary>
        public string BackgroundShaderName
        {
            get
            {
                var mr = BgQuad != null ? BgQuad.GetComponent<MeshRenderer>() : null;
                var m = mr != null ? mr.sharedMaterial : null;
                return m != null && m.shader != null ? m.shader.name : "<none>";
            }
        }

        /// <summary>🆕 会话457：把底幕 quad 的材质换成**原版** `Booster Pack Open Menu Background`（`Shader Graphs/Nebula`）
        /// 的运行期克隆（来自 `wf_menus_extra.bundle`，`BoosterPackAssets.TryCloneBoosterBackgroundMaterial`）。
        /// · 贴图（🔴 会话460 订正）：原版材质引用的两张外部 CAB 是 **`_MainTex` = `Noise Combined`（guid 49e6466e…）**、
        ///   **`_DistortTex` = `RippleSubtle`（guid a3bfc6a2…）** —— 按 `orig_ui_proj/Assets/Material/Booster Pack Open Menu Background.mat`
        ///   的 m_TexEnvs GUID 逐条反查到同名 PNG，且与 D4 `WarpforgeVFX/ArenaOriginalPrefabs/_shared/` 原件 md5 一致。
        ///   会话457/458 误配成 `Nebula Content` / `Nebula Shape`（两张无光照预乘暗色图，GUID 8a2691…/b2e936…，材质根本不引用）
        ///   ⇒ 运行时采到错图：底幕变成过饱和电紫/蓝+橙斑。现改为 `Resources/BoosterBg/Noise Combined` 与 `RippleSubtle`
        ///   （字节 = assetripper 原件，meta 沿用导出设置 sRGBTexture:0 线性数据、Noise mip0 / Ripple mip1，GUID 另发避免与 _shared 冲突）。
        /// · 染色：Nebula 没有 `_Color` ⇒ 切到 ImageQuad 顶点色通道（`SetVertexTintChannel(true)`），`TintOf` 读回仍是该色；
        ///   常态白不改变，传奇橙由顶点色乘进原版 shader（原版就是 Image.color → 顶点色）。
        /// · 任何一步取不到 / shader 不支持 ⇒ `ApplyNebulaSolidFallback` 改用实测均值纯色回退并出声一次（⛔ 不崩溃、不出粉红屏；不再保留出厂白底）。
        /// · 后续 `AnimateUIMaterialProperty.Attach` 克隆的就是这份 Nebula 材质 ⇒ `_Distort_Scale/_Distort_Strength` 由 no-op 变生效。</summary>
        void TryUseOriginalNebula()
        {
            BackgroundNebulaActive = false; BackgroundNebulaFallbackActive = false;
            if (BgQuad == null) return;
            Material mat;
            if (!BoosterPackAssets.TryCloneBoosterBackgroundMaterial(out mat) || mat == null) { ApplyNebulaSolidFallback("材质克隆失败"); return; }
            var sh = mat.shader;
            if (sh == null || !sh.isSupported)
            {
                if (!_nebulaWarned)
                {
                    _nebulaWarned = true;
                    Debug.LogWarning("[BoosterPack] 原版 Nebula shader 在本平台不可用（"
                                     + (sh != null ? sh.name : "<null>") + "）⇒ 底幕改用实测均值色回退（见 ApplyNebulaSolidFallback）。");
                }
                ApplyNebulaSolidFallback("shader 不可用");
                return;
            }
            // 🔴 会话460：按原版材质 m_TexEnvs GUID 反查出的真贴图（不是 Nebula Content / Nebula Shape）。
            var mainTex = Resources.Load<Texture2D>("BoosterBg/Noise Combined");
            var distortTex = Resources.Load<Texture2D>("BoosterBg/RippleSubtle");
            if (mainTex != null) mat.SetTexture("_MainTex", mainTex);
            if (distortTex != null) mat.SetTexture("_DistortTex", distortTex);
            if (mainTex == null || distortTex == null)
            {
                if (!_nebulaWarned)
                {
                    _nebulaWarned = true;
                    Debug.LogWarning("[BoosterPack] Nebula 贴图副本缺件：_MainTex(Noise Combined)=" + (mainTex != null)
                                     + " `_DistortTex`(RippleSubtle)=" + (distortTex != null) + "（`Resources/BoosterBg/`）⇒ 仍挂原版材质，缺的那张按原材质默认。");
                }
            }
            var mr = BgQuad.GetComponent<MeshRenderer>();
            if (mr == null)
            {
                Debug.LogWarning("[BoosterPack] 背景 quad 上没有 `MeshRenderer` ⇒ 原版 Nebula 材质挂不上（改用实测均值色回退）。");
                ApplyNebulaSolidFallback("背景缺 MeshRenderer");
                return;
            }
            Color tint = BgQuad.Tint;                       // 先读旧材质上的色（白 / 传奇橙）
            int q = BgQuad.RenderQueue;
            if (q < 0) q = QShade;
            BgQuad.SetVertexTintChannel(true);              // 原版 shader 没有 `_Color` ⇒ 染色走顶点色
            // 🔴 会话461 订正会话460：原版 `Image.color=白`、CanvasRenderer.GetColor()=白**不等于顶点色是白**。
            //   原版探针新增 `CanvasRenderer.GetMesh().colors` 实读：Nebula 底幕 uGUI 网格 7 顶点，6 颗 RGB=0.1569(40/255)、
            //   1 颗=0.7647(195/255)，均值 0.2437、α全1 —— 这是 `UnityEngine.UI.Extensions.Gradient2` 烘进顶点的灰度乘色。
            //   会话460 的 D4 世界 quad 顶点一直是白 ⇒ 同样的材质/参数被放大成约 2–3.6× 亮（MeshRenderer 渲染路径差异之外的真因）。
            //   D4 ImageQuad 只有 4 顶点且没有 Gradient2 的 7 顶点拓扑；用**等效灰度** 0.30 乘进现有顶点色（白→0.30）：
            //   live 实测同区均值 (44.0,5.3,58.1) vs 原版静置 (45.5,5.3,55.2)。传奇橙 tint 同样乘这个灰度（原版 Image.color×顶点色）。
            const float NebulaVertexGray = 0.30f;
            Color nebTint = new Color(tint.r * NebulaVertexGray, tint.g * NebulaVertexGray, tint.b * NebulaVertexGray, tint.a);
            BgQuad.SetTint(nebTint);
            mat.renderQueue = q;
            // 🔶 会话460 诊断旋钮（默认不改=原版值5）：D4 的 MeshRenderer/URP-HDR 路径比原版 uGUI Canvas 叠加更亮，先做强度标定实验。
            try { string ev = System.Environment.GetEnvironmentVariable("WF_NEBULA_INTENSITY"); float evf; if (!string.IsNullOrEmpty(ev) && float.TryParse(ev, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out evf)) mat.SetFloat("_Intensity_Multiplier", evf); } catch { }
            mr.sharedMaterial = mat;                        // 不走 ImageQuad.SetMaterial（那会把 _MainTex 覆成白图）
            // 🆕 会话461（D4 原生探针 + 同条件实拍）：原版底幕是 uGUI Image/CanvasRenderer 画 `Shader Graphs/Nebula`；
            //   D4 过去挂世界空间 MeshRenderer quad，材质数值逐项相同、相机 allowHDR/MSAA=false、Gamma 也相同，但同区均值
            //   红蓝仍约 2–3.6× 过亮。Player 里改用与原版同一条渲染路径：独立 ScreenSpaceCamera Canvas + Image(material)。
            //   旧 BgQuad 仍保留材质/节点给自检读（BackgroundShaderName 等），只把它的 MeshRenderer.enabled=false，避免双画。
            //   Canvas 在相机前 planeDistance=19（世界 z=-1，位于卡包 z=-.25 / 卡 z=-.5 之后）；失败则保留旧 MeshRenderer。
            // ⚠️ 会话461：离屏 uGUI RT 试验默认关闭（实测 RT 内容几乎透明/黑，需继续查 URP 相机/Canvas 输出），仅用 WF_NEBULA_UI_RT=1 复现实验；默认保留 MeshRenderer。
            if (Application.isPlaying && System.Environment.GetEnvironmentVariable("WF_NEBULA_UI_RT") == "1") AttachNebulaOverlayCanvas(mat, tint, mr);
            BackgroundNebulaActive = true;
            try
            {
                // 🔶 会话460 只读诊断：与 `booster.bgprobe` 原版运行期值逐项对照（每次开窗一行）。
                Debug.Log("[BoosterPack][NEB] props: IM=" + mat.GetFloat("_Intensity_Multiplier") + " SI=" + mat.GetFloat("_StarsIntensity") + " SS=" + mat.GetFloat("_StarScale")
                    + " SM=" + mat.GetFloat("_Stars_Movement") + " SQ=" + mat.GetFloat("_Stars_Quantity") + " ST=" + mat.GetFloat("_Stars_Twirl")
                    + " Tf=" + mat.GetFloat("_Twirl_Force_UV_1") + "," + mat.GetFloat("_Twirl_Force_UV_2") + "," + mat.GetFloat("_Twirl_Force_UV_3")
                    + " DS=" + mat.GetFloat("_Distort_Scale") + " DSt=" + mat.GetFloat("_Distort_Strength")
                    + " cUV1=" + mat.GetColor("_Color_UV1_Top") + " cUV2=" + mat.GetColor("_Color_UV2_Top") + " cUV3=" + mat.GetColor("_Color_UV3_Top")
                    + " mask=" + mat.GetColor("_Stars_Mask_SmoothStep") + " uv1=" + mat.GetColor("_UV1_Scale_XY_Speed_ZW") + " kw=" + mat.shaderKeywords.Length + " queue=" + mat.renderQueue);
            }
            catch (System.Exception e) { Debug.LogWarning("[BoosterPack][NEB] props log ex: " + e.GetType().Name); }
            Debug.Log("[BoosterPack] 底幕已换原版 Nebula 材质（shader=" + sh.name + " · queue=" + q
                      + " · _MainTex=" + (mainTex != null ? mainTex.name + " " + mainTex.width + "x" + mainTex.height + " " + mainTex.format : "<null>")
                      + " · _DistortTex=" + (distortTex != null ? distortTex.name + " " + distortTex.width + "x" + distortTex.height + " " + distortTex.format : "<null>") + " · tint=" + tint + "）");
        }

        /// <summary>🆕 会话461：底幕的原版 uGUI 路径（ScreenSpaceCamera Canvas + Image + 原版 Nebula 材质，CanvasRenderer 绘制）。
        /// ⛔ 不是另一种 shader/调参：材质就是上面那份 RuntimeClone；只是把绘制后端从 MeshRenderer 换回原版的 CanvasRenderer。
        /// 失败（异常/相机空）⇒ 不关旧 MeshRenderer，原路保留并出 warning。</summary>
        UnityEngine.GameObject _nebulaOverlay;
        RenderTexture _nebulaRT;
        Camera _nebulaRtCam;
        void AttachNebulaOverlayCanvas(Material mat, Color tint, MeshRenderer legacyMr)
        {
            // 第一次尝试（会话461 · 直接挂主相机 ScreenSpaceCamera Canvas）被商店/卡包盖住或透出底层 ⇒ 改为「离屏 uGUI」：
            //   独立正交相机只拍 layer31 的原版 ScreenSpaceCamera Canvas+Image(原版 Nebula 材质) → RenderTexture；
            //   再把 RT 贴回本窗原有的世界空间 BgQuad（Sprites/Default）。色彩/合成由原版 uGUI CanvasRenderer 路径完成，
            //   世界空间只负责显示一张已经算好的图，层序仍是 D4 原来的 QShade(3122) 在包/卡之后。
            try
            {
                int w = Mathf.Max(16, Screen.width), h = Mathf.Max(16, Screen.height);
                var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                rt.name = "WfNebulaUI_RT"; rt.filterMode = FilterMode.Bilinear; rt.wrapMode = TextureWrapMode.Clamp; rt.Create();
                var rig = new GameObject("WfNebulaUIRig(layer31)"); rig.layer = 31; rig.transform.SetParent(transform, false);
                var camGo = new GameObject("WfNebulaUICamera"); camGo.layer = 31; camGo.transform.SetParent(rig.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 5f; cam.transform.position = new Vector3(0f, 0f, -10f); cam.transform.rotation = Quaternion.identity;
                cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 1f);
                cam.cullingMask = 1 << 31; cam.depth = -50f; cam.allowHDR = false; cam.allowMSAA = false; cam.targetTexture = rt; cam.enabled = true;
                var canGo = new GameObject("WfNebulaCanvasRenderer"); canGo.layer = 31; canGo.transform.SetParent(rig.transform, false);
                var canvas = canGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 5f; canvas.sortingOrder = 0; canvas.pixelPerfect = false;
                var img = canGo.AddComponent<UnityEngine.UI.Image>(); img.sprite = null; img.raycastTarget = false; img.color = tint; img.material = mat;
                var crt = (RectTransform)canGo.transform; crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                _nebulaOverlay = rig; _nebulaRT = rt; _nebulaRtCam = cam;
                if (legacyMr != null)
                {
                    var disp = new Material(Shader.Find("Sprites/Default"));
                    disp.name = "WfNebulaUI_RT_Display"; disp.mainTexture = rt; disp.color = Color.white; disp.renderQueue = mat.renderQueue;
                    legacyMr.sharedMaterial = disp; legacyMr.enabled = true;
                }
                cam.Render();
                Debug.Log("[BoosterPack][NEB-UI] 底幕离屏 uGUI→RT→BgQuad：rt=" + w + "x" + h + " fmt=" + rt.format + " camLayer=" + cam.cullingMask + " canvas=" + canvas.renderMode + " imageMaterial=" + (img.material != null ? img.material.name : "<null>") + " display=" + (legacyMr != null ? legacyMr.sharedMaterial.name : "<null>") + " q=" + (legacyMr != null ? legacyMr.sharedMaterial.renderQueue : -1));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BoosterPack][NEB-UI] 建离屏 uGUI 底幕失败：" + e.GetType().Name + " " + e.Message + " ⇒ 保留旧 MeshRenderer");
                CleanupNebulaRig(); if (legacyMr != null) legacyMr.enabled = true;
            }
        }

        void CleanupNebulaRig()
        {
            try { if (_nebulaOverlay != null) Destroy(_nebulaOverlay); } catch { }
            try { if (_nebulaRtCam != null) { _nebulaRtCam.targetTexture = null; Destroy(_nebulaRtCam); } } catch { }
            try { if (_nebulaRT != null) { _nebulaRT.Release(); Destroy(_nebulaRT); } } catch { }
            _nebulaOverlay = null; _nebulaRtCam = null; _nebulaRT = null;
        }

        void OnDestroy() { CleanupNebulaRig(); }

        /// <summary>把背景那张图挂上 `AnimateUIMaterialProperty`（两槽 = 原版那两个属性）。</summary>
        void AttachBgDistort()
        {
            if (BgQuad == null) return;
            TryUseOriginalNebula();                          // 会话457：先换原版底幕，再挂扭曲曲线（克隆源 = Nebula）
            var mr = BgQuad.GetComponent<MeshRenderer>();
            if (mr == null)
            {
                Debug.LogWarning("[BoosterPack] 背景 quad 上没有 `MeshRenderer` ⇒ `AnimateUIMaterialProperty` **挂不上**"
                                 + "（`_Distort_*` 那条曲线不会走；⛔ 不静默）");
                return;
            }
            _bgAnim = WarpforgeVFX.AnimateUIMaterialProperty.Attach(mr,
                WarpforgeVFX.AnimateUIMaterialProperty.Slot("_Distort_Scale", 0f),
                WarpforgeVFX.AnimateUIMaterialProperty.Slot("_Distort_Strength", 0f));
        }

        /// <summary>`floatProperty1.value`（`_Distort_Scale`）的那条曲线 —— 键与切线逐字现读自那份 `.anim`。
        /// 🔴 切线必须逐键写回（端点相同、中段斜率不同 ⇒ 只比端点抓不到）。</summary>
        static AnimationCurve BgCurve1()
        {
            if (_bgC1 != null) return _bgC1;
            _bgC1 = new AnimationCurve(
                new Keyframe(0f, -2f, 0f, 0f),
                new Keyframe(0.5833333f, 0.2f, 0.8727274f, 0.8727274f),
                new Keyframe(0.9166667f, 0.4f, 0f, 0f));
            return _bgC1;
        }

        /// <summary>`floatProperty2.value`（`_Distort_Strength`）的那条曲线（同上，逐键现读）。</summary>
        static AnimationCurve BgCurve2()
        {
            if (_bgC2 != null) return _bgC2;
            _bgC2 = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(0.2166667f, 0.35f, 0f, 0f),
                new Keyframe(0.5833333f, 0.35f, 0f, 0f),
                new Keyframe(0.9166667f, 0f, 0f, 0f));
            return _bgC2;
        }

        /// <summary>🔴 会话460 订正：原版运行期实测（`booster.bgprobe`，PI 原版开包全程 219 次采样 + 落定后复查）
        /// 原版 `Booster pack Background.material = Booster Pack Open Menu Background(Instanced)` 的
        /// `_Distort_Scale` / `_Distort_Strength` **始终 = 0**（截图里的流星/爆发光是原版其它 VFX，不是底幕材质变形）。
        /// 此前 D4 在 t=2.0 后按 `Background Shake On Open.anim` 把材质推到 -2→0.4 / 0→0.35，直接把底幕做成过曝电紫粉白；
        /// 现按原版运行期真值保持两槽为 0。曲线读数保留在 BgCurve1/2 仅作史料，⛔ 不再写入渲染材质。</summary>
        void StepBgShake(float dt)
        {
            if (_bgAnim == null) return;
            _bgShakeT = 0f;
            var s1 = _bgAnim.floatProperty1; if (s1.value != 0f) { s1.value = 0f; _bgAnim.floatProperty1 = s1; }
            var s2 = _bgAnim.floatProperty2; if (s2.value != 0f) { s2.value = 0f; _bgAnim.floatProperty2 = s2; }
        }

        // ══════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-10-28（B88_B2 · 账 `锻造:40` 的卡背那半）：`Cardback Shadow SDF` 走原版 SDF shader**
        //
        //  判据（第一权威 = `d:/2/tools/decomp_full/CardInBoosterPack__TryHighlightCardback.c` ＋
        //        `Card2DController__ToggleHighlight.c`，2026-10-28 实读）：
        //   · `TryHighlightCardback(option)` 在 `currentState == ReadyToOpen` 时调
        //     **`card2DController.ToggleHighlight(option, isCardback: true, instant: false)`**；
        //   · `Card2DController.ToggleHighlight` 里 `isCardback == true` 走的是 **`cardBackShadow.material`**
        //     + `cardBackHighlightAndShadowColorChanger`（= 那颗 **`Cardback Shadow SDF`**，⛔ 不是 `Cardback` 本体），
        //     把 `cardHighlightMaterialID`（= `Shader.PropertyToID("_Outline")`，`Card2DController.cs:185`）那个
        //     颜色的 **alpha 写成 `option ? 1 : 0`**，再 `DoColorChange(…, 0.2f, instant)`。
        //   ⇒ 我们要有 `_Outline` 可写，这一层就必须是**原版 SDF shader**（`CardView.CardbackSdfMaterialBase`
        //     逐值抄过 `Card Backs SDF`），⛔ 不是 `Sprites/Default`。
        //   ⚠️ 做法照 `Delegate`/`CollectionWindow` 那一族：**每格一份 clone**（共享会让五格抢同一张掩码）。
        // ══════════════════════════════════════════════════════════════════════════════════

        /// <summary>把一格的 `Cardback Shadow SDF` quad 换成原版 SDF 材质（`_Outline.a` 平时 0）。
        /// ⚠️ 队列要在 `SetMaterial` **之后**再设一次 —— `ImageQuad.SetMaterial` 会把旧材质的 renderQueue
        /// 搬过来（同 `CollectionWindow` 那条注释记的坑）。</summary>
        static void SdfMat(ImageQuad q, int q0)
        {
            if (q == null) return;
            var baseMat = CardView.CardbackSdfMaterialBase();
            if (baseMat == null)
            {
                // `CardbackSdfMaterialBase` 自己已经报过「解析不到原版 shader」的警告 —— 这里只说明后果
                Debug.LogWarning("[BoosterPack] 卡背 SDF 材质取不到 ⇒ 悬停时**不会有**那圈描边"
                                 + "（原版 `ToggleHighlight(isCardback:true)` 打的就是这颗材质）。");
                return;
            }
            var m = new Material(baseMat);       // ⚠️ 每格一份：共享会让五格共用最后一张掩码
            m.mainTexture = q.Texture;           // SDF 掩码本身
            q.SetMaterial(m);
            q.SetRenderQueue(q0);                // `SetMaterial` 搬过来的是旧材质那份队列 ⇒ 显式设回本层
        }

        /// <summary>`CardInBoosterPack.TryHighlightCardback` 的**卡背描边那半**（缩放那半见 <see cref="Hover"/>）：
        /// 把该格 `Cardback Shadow SDF` 材质的 `_Outline.a` 补到 **1（悬停）/ 0（离开）**，时长
        /// **0.2 s**（= 原版 `Card2DController.HIGHLIGHT_COLOR_CHANGE_TIME` ＝ `CardHighlight.OutlineAnimTime`）。
        /// ⚠️ 批处理 / 非播放态**直接设值**（DOTween 补间跑不完 —— 同 <see cref="ScaleCardLayers"/> 的口径）。
        /// ⚠️ 目标节点**按名字在 `Cardback Container` 下找**（`transform.Find` 只找直接子件，而它正是直接子件）
        /// —— 这样**不必新增字段/数组**，也就不会挪动本文件里那些 `文件:行号` 账落点。</summary>
        void OutlineCardback(int i, bool on)
        {
            if (i < 0 || i >= 5 || BackNodes[i] == null) return;
            var t = BackNodes[i].transform.Find("Cardback Shadow SDF");
            if (t == null) return;                                   // 那一格没建 SDF（已出声）
            var mr = t.GetComponent<MeshRenderer>();
            var m = mr != null ? mr.sharedMaterial : null;
            if (m == null || !m.HasProperty("_Outline")) return;      // 材质没换成 SDF（`SdfMat` 已出声）

            var cur = m.GetColor("_Outline");
            float to = on ? 1f : 0f;
            if (!Application.isPlaying) { cur.a = to; m.SetColor("_Outline", cur); return; }

            DG.Tweening.DOTween.Kill(m);                              // 同一颗材质只留一条补间（快进快出不会打架）
            float from = cur.a;
            var tw = DG.Tweening.DOTween.To(() => from, v =>
            {
                if (m == null) return;
                var c = m.GetColor("_Outline"); c.a = v; m.SetColor("_Outline", c);
            }, to, CardHighlight.OutlineAnimTime);
            DG.Tweening.TweenSettingsExtensions.SetTarget(tw, m);
            DG.Tweening.TweenSettingsExtensions.SetEase(tw, DG.Tweening.Ease.Linear);
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-10-29（`B98_A5` · 账 `锻造:23`）：卡包实物 `BoosterPackVisualItem`（原版那件独立 3D prefab）**
        //
        //  原版：`BoosterPackOpenWindow.Initialize` 里
        //        `Instantiate(prefab, boosterPackAnchor)` → `BoosterPackVisualItem.Initialize(inst, **null**, this)`；
        //        判据 = `d:/2/tools/decomp_full/BoosterPackOpenWindow__Initialize.c`
        //               （`Object__Instantiate(param_3, +0xa8)` → 存 `+0xd0` → `BoosterPackVisualItem__Initialize(inst, 0, this, 0)`）。
        //  锚点：`boosterPackAnchor` = RectTransform `-3486917825874871261` = 节点 **`Booster Animation Parent`**
        //        （窗口 MB `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_9012570135841684515.json` 逐字实读）
        //        ⇒ 就是本窗 `Build()` 里那颗 `anchor`。
        //  取件：`CardPresentation/BoosterPackAssets.cs` —— 17 棵原版 prefab 连同材质/贴图/shader 全在
        //        `StreamingAssets/WarpforgeVFX/wf_boosters_extra.bundle` 里，**零属性拷贝**直接实例化。
        //  🔴 **它自己那条 2 s clip 一起带进来**（`Booster Open <阵营>`，legacy、`m_PlayAutomatically = true`）：
        //        炸开（`material._ExplodeRange` / `_InflateDistance`）+ 粒子 + 阵营字淡出，**t = 2.0 的
        //        AnimationEvent = `StartCardAnimationEvent`** ⇒ 转调本窗 <see cref="StartOpenAnimations"/>。
        //  ⛔ 不做：自己拿 quad 拼一个包面（那是自设计，账里已写死不许）。
        // ═══════════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>原版 prefab 根的 `m_LocalScale = **150**`（画布单位）⇒ ÷108 = 我们的世界单位（108 px/单位）。
        /// 判据 = `bundle_boosterpacks_assets_all` 的 17 棵 prefab **根 `Transform` 逐棵实读**（17/17 都是 150）。</summary>
        public const float VisualItemScale = 150f / 108f;

        /// <summary>原版 prefab 根的 `m_LocalPosition = (7.547150, 8.989313, −14.145021)`（画布单位 · 17/17 相同）。
        /// x / y **÷108 照搬**；**z 不照搬** —— 见 <see cref="VisualItemZ"/> 那一段。</summary>
        public static readonly Vector3 VisualItemOffsetPx = new Vector3(7.5471497f, 8.989313f, -14.145021f);

        /// <summary>🔶 自己设计（非原版·**仅量值**）：卡包实物的 z = **−0.25**（世界单位）· 5 张卡所在 `Cards` 那层 = **−0.5**。
        /// <para>🔴 **方向判据已查实（`B98_A8` 2026-10-29 · 铁律 5 就地订正 A5 那句「本机拿不到判据」）**：相机
        /// `Camera_602`（主菜单场景）`m_LocalRotation` = 恒等 ⇒ 视线沿 **+z**；原版全部画布 `Canvas/*` 的
        /// `m_LocalRotation` **也是恒等**，而 `ScreenSpaceCamera` 根画布 `Canvas_1077` 由 Unity 摆在「相机前方
        /// `planeDistance`(=100)」且旋转 = 相机旋转 ⇒ 画布 local **+z 恒 = 相机 forward** ⇒ **local −z 恒 = 朝相机 = 更近**。
        /// 故 `Booster pack Background`(z=0) 最远、包实物(`anchor −202` ⇒ 更负)更近 ⇒ **包在背景前是确定的**（不是读反）。
        /// ⚠️ 仍属我们选的只有**量值**：原版在画布像素单位、且 `Canvas_1077` 的 `m_LocalScale` 序列化为 (0,0,0)
        /// （运行时由 Unity 定）⇒ 绝对深度不可搬；本工程相机正交（`LayoutSpace.Apply`）⇒ z 不改尺寸、只决定「谁压谁」。
        /// ⚠️ 不这么摆会怎样：包面是不透明网格（Geometry 队列、写深度），本窗背景是一张铺满屏的**透明** quad
        /// （`Sprites/Default`、队列 3170、后画）⇒ 两者同在 z = 0 时**背景会把包面整块盖住** ⇒ 包必须更近。
        /// ⚠️ 5 张卡那层的前后**另有机制**（原版走画布排序，⛔ 不是 z）—— 见 `CardsFrontZ` 的整段。
        /// 判据 → `Camera_602`(rot 恒等·perspective fov40) · `Canvas_1077`(rm=1·plane 100) ·
        /// `RectTransform_-3486917825874871261.json`(anchor z=−202)。方向判据 `B98_A8` 2026-10-29；量值 `B98_A5` 2026-10-29。</para></summary>
        public const float VisualItemZ = -0.25f;

        /// <summary>🔶 自己设计（非原版·**机制等价**）：`Cards` 那一层的 z。**原版不靠 z 放卡** —— `Cards` 是一颗
        /// **嵌套 WorldSpace `Canvas`（`m_OverrideSorting=1 · m_SortingOrder=2`，`Canvas_938644307404471331.json`）**，卡按画布排序批次叠在最上；我们 UI 走深度测试、没有这条排序罐 ⇒ 只能用「比包面更近」(= `VisualItemZ − 0.25`) 复现「卡在最前」。幅度是我们的。</summary>
        public const float CardsFrontZ = -0.5f;

        /// <summary>这一包装的卡包实物（`null` = 没建出来，原因由 `BuildVisualItemLayer` 出声）。</summary>
        public BoosterPackVisualItem VisualItem { get { return _visualItem; } }
        BoosterPackVisualItem _visualItem;

        /// <summary>这一包用的是哪一棵 prefab（自检读口；`null` = 没取到）。</summary>
        public string VisualItemPrefab { get { return _visualItemPrefab; } }
        string _visualItemPrefab;

        /// <summary>`Booster Animation Parent`（= 原版 `boosterPackAnchor`）那一颗 —— 自检读口。
        /// ⚠️ 抖卡容器抖的就是它，所以「抖没抖」也只能量它（`StepBursts` 写它的 `localPosition`）。</summary>
        public Transform AnchorNode { get { return _anchorNode; } }

        /// <summary><see cref="StartOpenAnimations"/> 真正**重开**过几次（自检读口：原版每一拍 `Animation.Play()`
        /// 都算一次；「时间线已跑完 ⇒ 不重播」那一档**不计**）。</summary>
        public int OpenAnimStarts { get; private set; }

        /// <summary>建卡包实物（原版 `Instantiate(prefab, boosterPackAnchor)` + `Initialize(null, this)`）。
        /// ⚠️ 调用点在 `Build()` 里那句 `for (… BuildSlot …)` 的**同一行末尾** —— 🔴 **刻意不加行**：
        /// 本文件有 20+ 条账的 `文件:行号` 落点，往上插一行就会让它们全部漂移（见报告「行号纪律」）。</summary>
        void BuildVisualItemLayer(Transform anchor, Transform cards)
        {
            _visualItem = null;
            _visualItemPrefab = null;

            // ① 5 张卡那一层挪到包面**前面**（理由 = `VisualItemZ` 那一整段）。
            //    ⚠️ 必须在 5 个 slot 建完之后改：slot 的 localPosition.z 是「建的时候父节点 z = 0」算出来的 0
            //    （`MenuDraw.Local` 会减父节点的设计空间位置）⇒ 之后再挪 `Cards` 的 z，整叠卡一起跟着走，相对关系不变。
            if (cards != null)
            {
                var cp = cards.localPosition;
                cards.localPosition = new Vector3(cp.x, cp.y, CardsFrontZ);
            }

            if (anchor == null)
            {
                Debug.LogWarning("[BoosterPack] 找不到 `Booster Animation Parent`（= 原版 `boosterPackAnchor`）"
                                 + " ⇒ 卡包实物**挂不上**（原版是 `Instantiate(prefab, boosterPackAnchor)`）");
                return;
            }

            string prefabName;
            if (!BoosterPackAssets.TryGetPrefabForArmy(Army, out prefabName)) return;   // 它自己已经出过声
            GameObject prefab;
            if (!BoosterPackAssets.TryGetPrefab(prefabName, out prefab) || prefab == null) return;   // 同上

            // 🆕 会话461（D4 原生探针实测根因）：原版 `Booster Open *` 这条 legacy clip 直接往 prefab 根写**画布单位量纲**的
            //   localScale（0.1 → … → 159.4）。D4 没有原版的 CanvasScaler，过去把 prefab 根直接挂在世界坐标 anchor 下，
            //   Animation 一开播就把 1.389 覆盖成 raw 159.4 ⇒ 包 mesh 世界包围盒实测涨到 700×711×518 世界单位（几十个屏幕大），
            //   巨型三角被近裁面切开 = 用户看到的白/黑/粉对角大三角+整屏过曝。修法：加一层单位换算 rig（localScale=1/108，
            //   与 `LayoutSpace` 1 世界单位=108 设计px 同源），让 raw clip 的 150→159.4 落成世界 1.389→1.4759；子节点留在 rig 原点、
            //   用 raw 画布坐标 (7.547,8.989, −27) ⇒ anchor 局部世界位姿与旧值 (offset/108, VisualItemZ) 完全一致。
            //   ⛔ 不改原 clip / 原 prefab 资产；只改我们实例化时挂在哪一层。
            var packRigGo = new GameObject("BoosterPackScaleRig");
            packRigGo.transform.SetParent(anchor, false);
            packRigGo.transform.localPosition = Vector3.zero;
            packRigGo.transform.localRotation = Quaternion.identity;
            packRigGo.transform.localScale = Vector3.one / 108f;
            var go = Instantiate(prefab, packRigGo.transform);      // 原版 prefab 原样实例化，外面套量纲换算 rig
            go.name = "BoosterPackVisualItem";
            go.transform.localPosition = new Vector3(VisualItemOffsetPx.x, VisualItemOffsetPx.y, VisualItemZ * 108f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 150f;           // = prefab 根序列化初值（画布单位；随后由原版 clip 驱动）

            var item = go.GetComponent<BoosterPackVisualItem>();
            if (item == null) item = go.AddComponent<BoosterPackVisualItem>();

            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.GetComponentInChildren<MeshRenderer>(true);
            if (mr == null)
                Debug.LogWarning("[BoosterPack] 卡包实物上找不到 `MeshRenderer`（原版 `myRenderer`）⇒ 包面画不出来"
                                 + "（判据：17 棵 prefab 的根上都有 `MeshFilter` + `MeshRenderer`）");

            item.Bind(mr, EnsureArmyTexts(go.transform), WindowSounds.BoosterOpenCue(Army), BoosterTermOf(Army),
                      OriginalShakePresets());
            LiftPackParticles(go.transform);

            item.Initialize(null, this);               // 原版：`BoosterPackVisualItem__Initialize(inst, **0**, this, 0)`
            _visualItem = item;
            _visualItemPrefab = prefabName;
            Debug.Log("[BoosterPack] 卡包实物已建（prefab `" + prefabName + "`）：" + item.Dump());
        }

        /// <summary>原版 `armyTexts[2]` = prefab 里那两颗**世界空间** TMP（节点名 `Army Text` / `Army Text 2`）。
        /// 先按名字取（名字来自 prefab 实读）；名字对不上就退回「子树里全部 `TextMeshPro`」（⛔ 不是
        /// `TextMeshProUGUI` —— 原版那两颗 `m_isOrthographic = 0`）。</summary>
        static TMPro.TextMeshPro[] FindArmyTexts(Transform root)
        {
            if (root == null) return new TMPro.TextMeshPro[0];
            var all = root.GetComponentsInChildren<TMPro.TextMeshPro>(true);
            var named = new System.Collections.Generic.List<TMPro.TextMeshPro>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.name.StartsWith("Army Text", System.StringComparison.Ordinal))
                    named.Add(all[i]);
            return named.Count > 0 ? named.ToArray() : all;
        }

        /// <summary>🔶 自己设计（非原版）：把包面自带的粒子提到「背景之上、卡之下」那一档。
        /// <para>**为什么必须自己定**：原版粒子与 UI 是两条队列（3D 在 UI 之前画），而本工程的**背景 quad 是
        /// 透明队列 `QShade`（= 3122；2026-11-05 `B143-W8` 订正旧号 3170）、后于默认 3000 画** ⇒ 不动它们的话，炸包粒子会被那块白底整个盖住。
        /// 落点用本窗既有的档位（背景 = `QShade` 3122、卡从 `QCard` 3123 起）⇒ 粒子落 **`QCard`**，
        /// ⛔ 不新造数字。谁定的：执行代理 `B98_A5` 2026-10-29（未跑 Unity 验收）。
        /// ⚠️ 必须 `new Material(...)`：`sharedMaterial` 是**包里的资产**，直接改会污染整个进程里那份。</para></summary>
        void LiftPackParticles(Transform root)
        {
            if (root == null) return;
            var rs = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null || r.sharedMaterial == null) continue;
                var m = new Material(r.sharedMaterial);
                m.renderQueue = QCard;
                r.sharedMaterial = m;
            }
        }

        /// <summary>本窗的 `Army` → 原版 prefab 上那个 `boosterName` I2 词条键。
        /// **对照不是挑的**：17 份 MB（`d:/2/新解包资源/assets_full/bundle_boosterpacks_assets_all/MonoBehaviour`，
        /// 导出副本 `Unity/素材/Warpforge原版/游戏数据/卡包/`）的 `boosterName` 逐条实读，并按每棵 prefab 根 `m_Component`
        /// 找到它自己那份 MB（`BoosterPackAssets.TryGetPrefabForArmy` 把 `Army` 分到哪棵，就取那棵的值）。13 个阵营全有值；
        /// 其中只有 `Goff` / `Sautekh` 两棵的 prefab 用 `_short` 键；其余是全名；全卡池（null）→ `MenuShop/Alpha/AllArmies`。
        /// 14 个键在 `Resources/official_loc_13lang.json` 里**逐条命中**（2026-12-27 现核；zh 例：欧克蛮人 / 索泰克 / 萨姆-罕 …）。
        /// 🆕 会话455：从 4 个阵营补齐到 13 个 —— 原来 Goff/黑军团/修女会… 落到 default ⇒ 卡包实物显示「所有军队」。</summary>
        public static string BoosterTermOf(string army)
        {
            switch (army)
            {
                case "Ultramarines": return "Armies/Ultramarines";
                case "Goff": return "Armies/Goff_short";                 // prefab `Booster Pack Standard Orks Goff` MB -4399432470332505228 实读
                case "SaimHann": return "Armies/SaimHann";               // `…Aeldari SaimHann` MB 2838348833812501641
                case "Sautekh": return "Armies/Sautekh_short";
                case "BlackLegion": return "Armies/BlackLegion";         // `…Chaos SM Black Legion` MB -8708045609642406981
                case "Leviathan": return "Armies/Leviathan";
                case "TauEmpire": return "Armies/TauEmpire";             // `…TauEmpire` MB 5327108168978282914
                case "Sororitas": return "Armies/Sororitas";             // `…Sororitas` MB -199845338154595060
                case "Genestealers": return "Armies/Genestealers";       // `…Genestealers` MB 3280911166905193645
                case "AstraMilitarum": return "Armies/AstraMilitarum";   // `…Astra Militarum` MB 8730811079386332749
                case "DarkAngels": return "Armies/DarkAngels";           // `…Space Marines Dark Angels` MB 3147064826037851809
                // ⚠️ 原版数据如此（照原版，不擅改）：`Booster Pack Standard Emperors Children` 的 MB 7447211790840611573
                //    `boosterName` 实读 = `Armies/Ultramarines`（它的 openBoosterPack 却指向 `Booster Open Emperors Children`）。
                //    原版 `BoosterPackOpenWindow.Initialize` 调 `BoosterPackVisualItem.Initialize(null, this)` ⇒ 字取 prefab 上这个键。
                case "EmperorsChildren": return "Armies/Ultramarines";
                case "SpaceWolves": return "Armies/SpaceWolves";
                default: return "MenuShop/Alpha/AllArmies";      // 全卡池（`Booster Pack All Armies Variant`）
            }
        }

        /// <summary>原版 prefab 上那两条 `shakePresets` —— **17 份 MB 逐字节相同**（2026-10-29 现核：
        /// `json.dumps(sort_keys=True)` 只有 1 种），判据 →
        /// `bundle_boosterpacks_assets_all/MonoBehaviour/MonoBehaviour_-1083784694647810962.json` 的 `shakePresets[]`。
        /// <para>⚠️ 原版还有一格 `presetSO`（`CameraShakePreset`，pid −4069090446645055156，在**别的包**里、本机取不到）
        /// ⇒ `overwrite* = 0` 的那两格（`attackTime` · `direction`）用的是 SO 的缺省值、**查不到** ——
        /// 这里原样留 0 / 零向量，⛔ 不猜（与 `BoosterPackAnim` 对稀有度抖动那条口径一致）。</para></summary>
        public static BoosterShakePreset[] OriginalShakePresets()
        {
            return new[]
            {
                new BoosterShakePreset
                {
                    delay = 1.0f,
                    overwriteSustainTime = true, sustainTime = 1.0f,
                    overwriteAmplitude = true, amplitude = 10.0f,
                    overwriteFrequency = true, frequency = 10.0f,
                    overwriteDirection = false, direction = Vector3.zero,
                    overwriteAttackTime = false, attackTime = 0.0f,
                    overwriteDecayTime = false, decayTime = 0.0f,
                },
                new BoosterShakePreset
                {
                    delay = 2.0f,
                    overwriteSustainTime = true, sustainTime = 0.25f,
                    overwriteAmplitude = true, amplitude = 100.0f,
                    overwriteFrequency = true, frequency = 1.0f,
                    overwriteDirection = false, direction = Vector3.zero,
                    overwriteAttackTime = false, attackTime = 0.0f,
                    overwriteDecayTime = true, decayTime = 0.5f,
                },
            };
        }

        /// <summary>原版 `OverwriteCameraShakePreset.Play()`（卡包实物那两条预设）。
        /// ⚠️ **等价物**：菜单层没有可抖的相机 ⇒ 走本窗**既有**的「抖卡容器」那一条（`_bursts` + `StepBursts`），
        /// ⛔ 这里不另写一套公式（包络与时长是 `BoosterPackAnim` 里我们挑的，见那份文件头）。
        /// 幅度与原版**同量纲**（与 `contentByRarities[].shakes` 那张表同一档）。</summary>
        public void PlayCameraShake(float amplitude, float delay, float decay)
        {
            if (amplitude <= 0f) return;      // 幅度取 preset 缺省值那档：本地查不到 ⇒ 不猜（同 `StartShakes`）
            _bursts.Add(new ShakeBurst
            {
                At = _fxClock + Mathf.Max(0f, delay),
                Amp = amplitude,
                Decay = decay,
                Z = 0f,
            });
        }

        /// <summary>原版 `BoosterPackOpen()`（`BoosterPackOpenWindow__BoosterPackOpen.c`）= `windowAnimation.Play()` +
        /// `backgroundAnimation.Play("Booster Window - Background Shake On Open")`。
        /// 唯一调用方 = 卡包实物那条 2 s clip 在 **t = 2.0** 打的 AnimationEvent `StartCardAnimationEvent`。
        /// <para>🔴 **2026-10-31（`B109_E2`）：时间线的起点就是这里**（此前是 `Build()` 后第一拍就起 = 比原版**早 2 s**）。
        /// `Build()` 之后什么都不播；`Advance` 在事件到之前只推抖动/待机时钟，不开包（`OpenTimelineGate`）。
        /// 已经跑完再打进来只记日志、⛔ **不重播** —— 原版那条 clip 只播一次、事件只来一次，这一格在原版不可观测。</para></summary>
        public void StartOpenAnimations()
        {
            if (WindowOpenDone)
            {
                Debug.Log("[BoosterPack] `StartCardAnimationEvent`（原版 2.0 s 那一拍）打进来，但本窗开包时间线"
                          + "**已经跑完**了 ⇒ 不重播（原版那条 clip 只播一次、事件只来一次）。见 `StartOpenAnimations` 的注释");
                return;
            }
            _openRequested = true; _openT = 0f;
            _bgShakeT = 0f;
            OpenAnimStarts++;
            // 🆕 会话457：`windowAnimation.Play()` 第 0 帧就按曲线落位 —— t=0 时 `Cards.m_IsActive = 0`（整层先关，1/60 s 后才亮）。
            ApplyWindowOpenPose(0f);
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════
        //  `Army Text` / `Army Text 2`：节点在、TMP 缺 ⇒ **当场自己建一颗**（账 `商店:345`）
        // ═══════════════════════════════════════════════════════════════════════════════════════
        //  判据 → `资料/完全复刻/报告/B102_D2_ShellScene红分诊.md` §二·①：
        //    卡包 17 棵 prefab 上那 34 颗 `Army Text*` 的 TMP 组件 `m_Script` 指向**外部 CAB `CAB-17b1b5f8…`**，
        //    而全部 StreamingAssets bundle 里**都没有那个 CAB** ⇒ 运行时是 **missing script** ⇒
        //    `GetComponentsInChildren<TextMeshPro>()` = 0（日志 `[BoosterPack] … texts=0` 即此）。
        //  原版值**逐格实读**（⛔ 不是我们挑的）：`d:/2/tools/assetripper_out/ExportedProject/Assets/
        //    Booster Pack Standard *.prefab` 的 17 棵逐棵一致 —— `m_fontSize 9.75` · `m_fontSizeBase 8.6` ·
        //    `m_enableAutoSizing 1` · `m_fontSizeMax 10` · `m_fontStyle 16 (UpperCase)` ·
        //    `Horizontal=2 / Vertical=512 (Center)` · 白 `(1,1,1,1)` · `m_isOrthographic 0`（世界空间）；
        //    **两颗只差两格**：`Army Text` = `fontSizeMin 2` + `TextWrappingMode 0 (NoWrap)`，
        //    `Army Text 2` = `fontSizeMin 8` + `1 (Normal)`。字体资产 = `Pragati-Regular SDF`
        //    （原版 `m_fontAsset` 就是它；本工程那份在 `Resources/Fonts/`，材质 `Pragati-Regular Atlas Material`）。
        //  ⚠️ 原版两颗节点出厂 **`m_IsActive: 0`**（17 棵全是），动画 clip 只驱动 `m_fontColor.a` 淡出
        //    ⇒ 我们**不**替它打开（打开 = 造一段原版没有的显示）。

        /// <summary>取那两颗 `Army Text` 上的 TMP；**节点在、TMP 缺就当场建一颗**（见上面那整段）。
        /// <para>🔶 自己设计（非原版）：原版这两颗 TMP 的脚本在**外部 CAB**、离线包体里没有（运行时 missing script），
        /// 所以只能按上面实读出来的原版序列化值**自己建**。谁定的 + 日期：调度台 2026-10-30 裁定。</para>
        /// <para>名字取法沿用旧实现：先按名字（`Army Text` 前缀），名字对不上退回子树里全部 `TextMeshPro`。</para></summary>
        public static TMPro.TextMeshPro[] EnsureArmyTexts(Transform root)
        {
            if (root == null) return new TMPro.TextMeshPro[0];

            // ① 按名字找节点（**含 inactive** —— 原版出厂 `m_IsActive: 0`）
            var nodes = new System.Collections.Generic.List<Transform>();
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var tr = all[i];
                if (tr != null && tr.name.StartsWith("Army Text", System.StringComparison.Ordinal))
                    nodes.Add(tr);
            }

            // ② 缺 TMP 的当场补建（原版脚本在外部 CAB ⇒ 运行时 missing script ⇒ 这里原本是 0 颗）
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].GetComponent<TMPro.TextMeshPro>() == null)
                    BuildArmyText(nodes[i]);

            return EnsureArmyWarps(FindArmyTexts(root));
        }

        /// <summary>🔶 自己设计（非原版 · 见 <see cref="EnsureArmyTexts"/> 上方那整段）：按原版 prefab 的
        /// **序列化值**在节点上建一颗世界空间 TMP。两颗只差 `fontSizeMin` / `textWrappingMode`（实读 17/17 一致）。</summary>
        static TMPro.TextMeshPro BuildArmyText(Transform node)
        {
            var fa = TmpFont.FaceAsset(TmpFont.Face.LatinCardBody);      // = `Resources/Fonts/Pragati-Regular SDF`
            if (fa == null)
            {
                Debug.LogWarning("[BoosterPack] `" + node.name + "` 要补建一颗 TMP，但 `Pragati-Regular SDF` 取不到"
                                 + " ⇒ 这一颗阵营字仍然不会出现（⛔ 退回别的字体 = 字形/版面与原版不同）");
                return null;
            }

            var t = node.gameObject.AddComponent<TMPro.TextMeshPro>();
            t.font = fa;
            // ⚠️ 先关 autoSizing 再写 `fontSize` —— `fontSize` 的 setter 只在 `!m_enableAutoSizing` 时才同步 `m_fontSizeBase`。
            t.enableAutoSizing = false;
            t.fontSize = 8.6f;                                             // prefab `m_fontSizeBase`
            t.enableAutoSizing = true;                                     // prefab `m_enableAutoSizing = 1`
            t.fontSizeMax = 10f;                                           // prefab `m_fontSizeMax`
            t.fontSizeMin = node.name == "Army Text" ? 2f : 8f;            // prefab 实读：Army Text=2 / Army Text 2=8
            t.color = Color.white;                                         // prefab `m_fontColor` / `m_Color` = (1,1,1,1)
            t.alignment = TMPro.TextAlignmentOptions.Center;               // prefab Horizontal=2 / Vertical=512
            t.fontStyle = TMPro.FontStyles.UpperCase;                      // prefab `m_fontStyle = 16`
            t.textWrappingMode = node.name == "Army Text"
                ? TMPro.TextWrappingModes.NoWrap                           // prefab Army Text   = 0
                : TMPro.TextWrappingModes.Normal;                          // prefab Army Text 2 = 1
            t.isOrthographic = false;                                      // prefab `m_isOrthographic = 0`（世界空间）
            return t;
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-10-31（`B109_E2` · 账 `锻造:24`）：开包时间线的**起点**必须由包实物那条 clip 的事件触发
        //
        //  原版时间线（全部可反编译/数据表复读）：
        //   ① `BoosterPackOpenWindow__Initialize.c`：`Instantiate(prefab, boosterPackAnchor)` →
        //      `BoosterPackVisualItem__Initialize(inst, 0, this, 0)` —— 包实物 prefab 根上的 `Animation`
        //      是 `m_PlayAutomatically = 1` ⇒ **实例化即开播** `Booster Open <阵营>`。
        //   ② 那条 clip 在 **t = 2.0** 打 `m_Events = [{t: 2.0, function: "StartCardAnimationEvent"}]`
        //      （`Resources/misc_clips.json`：`Booster Open Standard`（2.3667 s）/ `Booster Open Sororitas`（2.0 s）。
        //      ⚠️ **2.0 是事件自己的时间，不是 clip 长度** —— Standard 的末帧是 2.3667，事件仍在 2.0）。
        //   ③ `BoosterPackVisualItem__StartCardAnimationEvent.c` ⇒ 转调宿主窗 `BoosterPackOpen()`
        //      = `windowAnimation.Play()` + `backgroundAnimation.Play("Booster Window - Background Shake On Open")`。
        //   ④ `windowAnimation` 那条 `Booster Window Open`（0.6167 s）播完打 `AnimationEndEvent`
        //      → `BoosterPackOpenWindow__AnimationEndEvent.c`：5 张卡逐个 `CardInBoosterPack.ChangeState(2)`（可点）。
        //  ⇒ **`Build` 到 `StartCardAnimationEvent` 之间，开包时间线一秒都不该走**。
        //    🔴 我们原来是「`Build()` 后第一拍就起播」⇒ 比原版**早 2 s**（本批修的就是这一条）。
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>`StartCardAnimationEvent`（= 原版 `BoosterPackOpen()`）打进来过吗。
        /// `false` = 开包时间线**还没开始**（原版默认：要等包实物那条 clip 播到 t=2.0）。自检读口。</summary>
        public bool OpenTimelineRequested { get { return _openRequested; } }

        /// <summary>开包 clip（`Booster Window Open`）走了多少秒。事件到之前恒 0。自检读口。</summary>
        public float OpenT { get { return _openT; } }

        /// <summary>`StartCardAnimationEvent` / `Advance` 共用的那格状态（见上面那整段时间线）。</summary>
        bool _openRequested;
        /// <summary>兜底那条告警只打一次（每帧都会过闸，⛔ 不刷屏）。</summary>
        bool _openFallbackLogged;

        /// <summary>这一拍开包时间线该不该走；**返回 false = 原版那一段「等包炸完」**。
        /// <para>🔶 自己设计（非原版）：**只覆盖原版不可能出现的状态** —— 包实物 / 它自带的那条 clip 取不到时，
        /// 原版那个 `StartCardAnimationEvent` 永远不会来（原版的 prefab 与 clip 是序列化引用，这条链断不掉）。
        /// 若照原版只等不播，本窗会**永久卡死**：5 张卡永远停在 state 1（点不动）、`Tap to close` 永远不出现。
        /// 所以这里**出声 + 立刻起播**（= 修前那行为），⛔ 不是静默失败。
        /// 为什么必须自己定：取件失败（bundle 缺 / 重打包丢 clip）是本工程独有的失败面，原版没有对应分支、判据拿不到。
        /// 谁定的 + 日期：执行代理 `B109_E2` 2026-10-31（**未跑 Unity 验收**）。</para></summary>
        bool OpenTimelineGate()
        {
            if (_openRequested) return !WindowOpenDone;
            if (_visualItem != null && PackClipPlayable(_visualItem)) return false;   // 原版常态：等 t=2.0 那一拍

            if (!_openFallbackLogged)
            {
                _openFallbackLogged = true;
                Debug.LogWarning("[BoosterPack] 包实物或它自带的 `Booster Open <阵营>` clip **取不到** ⇒ 原版那条"
                                 + " `StartCardAnimationEvent` 永远不会来。为了不让本窗永久卡死（5 张卡永远点不动），"
                                 + "这里**立刻起播**开包时间线 —— ⚠️ 这是原版走不到的状态（prefab/clip 都是序列化引用）。"
                                 + " 取不到的原因见本窗 `BuildVisualItemLayer` / `BoosterPackAssets` 那几条告警");
            }
            _openRequested = true;
            return true;
        }

        /// <summary>包实物根上那颗 `Animation` 有可播的 clip 吗（原版 prefab 实读：`m_PlayAutomatically = 1` +
        /// `m_Animations[0]` = `Booster Open <阵营>`；`B98A5_Assert` §4 也核同一格）。
        /// ⚠️ 它是 `UnityEngine.Animation`（**legacy**），不是 `Animator`。</summary>
        static bool PackClipPlayable(BoosterPackVisualItem item)
        {
            if (item == null) return false;
            var a = item.GetComponent<UnityEngine.Animation>();
            return a != null && a.clip != null;
        }

        // ✅ 已复刻（2026-11-04 · B141-W28 · 判据 = 场景 `MainMenu Warpforge.unity` 的 `m_Children` 兄弟序
        //    （Navigation Panel 1103 第 1 · `2 - Canvas Holder Above upper bar` 1109 第 6）⇒ 本窗的整屏压暗层
        //    画在左栏**之上**；`B138 §4` 4-17 同批把本窗整带降到 3122–3149）
        /// <summary>🔴 **2026-11-04（`B141-W28`）**：本窗**吃左栏点击**（= 模态的那一半）。
        /// <para>**为什么必须覆写（行为与改档前逐字相同）**：改档前本窗压暗层 `QShade = 3170` **高于**
        /// `MainMenuRuntime.QNavHit`(3156) ⇒ 左栏那一片的点击本来就落在本窗的「点哪儿都关」整屏块上；
        /// 4-17 把整带降到 **3122–3149**（必须 < 档案窗 `QShade` 3150，见 `QBase` 那段）之后，
        /// `QNavHit`(3156) 会反过来盖住它 ⇒ **左栏会变成能点**（点到一个被整屏压暗层挡住、看不见的按钮）。
        /// 基类那条判据（`type==Popup || placement==Popup`）在本窗上是 **`0/5` 两条都不成立**，
        /// 所以只能显式覆写 —— **先例 = `SearchingOpponentWindow`**（同一形状：`QSr = 3120` &lt; `QNavHit`，
        /// 同样是「整屏背板盖住左栏」⇒ 那里也覆写成 `true`）。
        /// **判据**：原版本窗的压暗层与本窗同属 `Default` 排序层、而左栏 `Navigation Panel` 是
        /// `Safe area Only Horizontal` 的**第 1 个**兄弟、`2 - Canvas Holder Above upper bar` 是**第 6 个**
        /// ⇒ 压暗层画在左栏之上 ⇒ 左栏点击落到压暗层（「点哪儿都关」），**与原版一致**。</para></summary>
        public override bool BlocksLeftNav { get { return true; } }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════
        //  ✅ 已复刻（2026-11-04 · B142-E55 · 账 `菜单_外壳` L660 / L661 / L664）：
        //    `Core/TMProWarpText` 原来**零消费者** ⇒ 卡包 prefab 那两颗 `Army Text` / `Army Text 2` 上没有弯字。
        //  判据（全部现读，⛔ 不是 `Reset()` 默认值）：`d:/2/tools/assetripper_out/ExportedProject/Assets/
        //    Booster Pack Standard*.prefab` —— **17 棵全扫，逐棵逐颗完全一致**（`Booster Pack All Armies Variant`
        //    同值），共 **34 颗** `Army Text*` 上的 `TMProWarpText`
        //    （`m_Script guid 4f2ffa17c2971d847634f2152c118a82`）：
        //      · `m_Enabled = 1` · `axis = 1 (Z)` · `yCurveScaling = -0.09` ·
        //        `m_PreInfinity = m_PostInfinity = 2 (WrapMode.Loop)` · `m_RotationOrder = 4`（非四元数曲线，不参与）
        //      · 曲线两种、各 17 颗：`Army Text` = 3 键 / `Army Text 2` = 5 键（逐键见 `ArmyWarpCurve`）。
        //  🔴 与 `TMProWarpText.Reset()` 的默认值（`axis = Y` · `yCurveScaling = 100` · 单峰 0.25 · `WrapMode.Once`）
        //    **差 1000 倍** —— ⛔ 别用默认值建实例（那会把字弯成一个与原版无关的形状）。
        //  ⚠️ 原版这两颗节点出厂 **`m_IsActive: 0`**（17 棵全关），它自带那条 clip 只驱动 `m_fontColor.a`、
        //    **不碰** `m_IsActive`（`Resources/misc_clips.json` 的 13 条 curve 现读）⇒ 原版这条弯字在自己的
        //    运行时**也不上屏**。我们照抄（只挂组件 + 写值，⛔ 不替它打开；`Editor/B102PACK_Assert.cs:106-107`
        //    仍在守这一格），所以**行为与原版一致**、没有多出一段原版没有的显示。
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>原版 34 颗 `Army Text*` 的 `yCurveScaling`（prefab 实读 17/17；`Reset()` 默认是 `100f`）。</summary>
        public const float ArmyWarpYCurveScaling = -0.09f;

        /// <summary>原版 prefab 上那两条曲线的**出货值**（逐键实读；`second = true` ⇒ `Army Text 2` 的 5 键那条）。
        /// <para>每键四元组 = `(time, value, inSlope, outSlope)`；prefab 里 `inSlope == outSlope` 且
        /// `weightedMode = 0 (None)` ⇒ 权重不参与（`Keyframe` 四参构造默认即 1/3 · None）。</para></summary>
        public static AnimationCurve ArmyWarpCurve(bool second)
        {
            AnimationCurve c;
            if (second)
                c = new AnimationCurve(                                       // `Army Text 2`（17 颗）
                    new Keyframe(0f, -0.38427663f, 9.052766f, 9.052766f),
                    new Keyframe(0.06346582f, 0.14532295f, 6.603082f, 6.603082f),
                    new Keyframe(0.12377016f, 0.52559114f, 3.949648f, 3.949648f),
                    new Keyframe(0.5f, 1f, -0.00016099952f, -0.00016099952f),
                    new Keyframe(1f, 0f, -5.9425073f, -5.9425073f));
            else
                c = new AnimationCurve(                                       // `Army Text`（17 颗）
                    new Keyframe(0f, 0.028443113f, 5.8882236f, 5.8882236f),
                    new Keyframe(0.5f, 1f, -0.00016099952f, -0.00016099952f),
                    new Keyframe(1f, 0f, -9.286593f, -9.286593f));
            c.preWrapMode = WrapMode.Loop;      // prefab `m_PreInfinity: 2`
            c.postWrapMode = WrapMode.Loop;     // prefab `m_PostInfinity: 2`
            return c;
        }

        /// <summary>给 <see cref="EnsureArmyTexts"/> 找到的那两颗 TMP 挂上 `TMProWarpText`（原版同节点同组件：
        /// prefab 里 `TMProWarpText.m_GameObject` == 该 TMP 的 `m_GameObject`）。
        /// <para>⚠️ `Configure()` 只是**显式接线**（编辑模式下 `AddComponent` 不触发 `Awake/OnEnable`，工程已知坑）。
        /// 两颗节点出厂是关着的 ⇒ `WarpText()` 此刻会因 `characterCount == 0` 提前返回；**等激活时由 `OnEnable`
        /// 再弯一次** —— 与原版时序一致（原版 `OnEnable` 也是「先弯一次」）。</para></summary>
        static TMPro.TextMeshPro[] EnsureArmyWarps(TMPro.TextMeshPro[] texts)
        {
            if (texts == null) return texts;
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                var w = t.GetComponent<TMProWarpText>();
                if (w == null) w = t.gameObject.AddComponent<TMProWarpText>();
                bool second = t.gameObject.name != "Army Text";     // 17 棵里只有 `Army Text` / `Army Text 2`
                w.Configure(t, TMProWarpText.Axis.Z, ArmyWarpCurve(second), ArmyWarpYCurveScaling);
            }
            return texts;
        }

        /// <summary>自检读口（`Editor/B142_E55_Assert.cs` 用）：把 <see cref="EnsureArmyTexts"/> 的产出交出去。
        /// ⛔ 生产路径不走它（生产 = `BuildVisualItemLayer` 里那一句 `EnsureArmyTexts(go.transform)`）。</summary>
        public static TMPro.TextMeshPro[] EnsureArmyTextsForTest(Transform root) { return EnsureArmyTexts(root); }

        // ══════════════════════════════════════════════════════════════════════════════
        //  🆕 会话469（SHELL-SHOP-015）· 翻牌/待机期间卡面渲染器的**只读**闪烁诊断（默认关：env `WF_BOOSTER_FLICKER_PROBE=1`）
        //
        //  用途：用户复验「翻开后数值/图标还在闪」，归档帧未复现 ⇒ 下一次真 Player 裸跑时逐帧回答：
        //    · 有没有哪颗卡面渲染器的 enabled/层级激活、sortingOrder、sharedMaterial.renderQueue、
        //      sharedMaterial 实例 ID 在翻开后**变过**（CHANGE / APPEAR 行，带卡格 + 层路径 + 前后值）；
        //    · 有没有哪颗 FaceViews[i] 下的启用渲染器，其材质队列 ≠ 本格卡面队列 `q0+2`（QUEUE-MISMATCH 行）；
        //      （真机证据：trace_flip3 s111 关键词 `<sprite>` 子网格退回 3000、s112 才被重盖 ⇒ 本探针应抓得到同类回退）
        //    · 同队列同 sortingOrder 的可见层有哪些（TIES 行，仅在集合变化时打一行；TMP 主网格/子网格同号属预期，列出来供排除）。
        //  ⛔ 全程只读 `sharedMaterial` / `renderer.enabled` / `sortingOrder` / 层级 active，不读 `.material`、
        //     不写材质/层号/文本、不建对象；开关关时 `FlickerProbeTick` 第一行就 return。
        //  一行口径：`[BoosterFlicker] CHANGE|APPEAR|QUEUE-MISMATCH|TIES|ARMED ...`；正常稳定时只有 ARMED 一行。
        // ══════════════════════════════════════════════════════════════════════════════
        struct FlickerSnap { public bool on; public int sort, queue, matId; public string mat; }
        static int _flickerProbeEnv = -1;
        public static bool FlickerProbeEnabled()
        {
            if (_flickerProbeEnv < 0)
                _flickerProbeEnv = System.Environment.GetEnvironmentVariable("WF_BOOSTER_FLICKER_PROBE") == "1" ? 1 : 0;
            return _flickerProbeEnv == 1;
        }
        public static void ResetFlickerProbeEnvForTest() { _flickerProbeEnv = -1; }
        Dictionary<MeshRenderer, FlickerSnap> _flickerPrev;
        bool _flickerArmed;
        string _flickerTieSig;
        int _flickerFrame, _flickerChanges, _flickerAppear, _flickerMismatchLogs;

        void ResetFlickerProbe()
        {
            _flickerPrev = null; _flickerArmed = false; _flickerTieSig = null;
            _flickerFrame = 0; _flickerChanges = 0; _flickerAppear = 0; _flickerMismatchLogs = 0;
        }

        static string FlickerLayerPath(Transform t, Transform slot)
        {
            var parts = new List<string>(10);
            var cur = t; int guard = 0;
            while (cur != null && cur != slot && guard++ < 24) { parts.Add(cur.name); cur = cur.parent; }
            parts.Reverse();
            return parts.Count == 0 ? (t != null ? t.name : "?") : string.Join("/", parts.ToArray());
        }

        int FlickerSlotOf(Transform t)
        {
            if (t == null) return -1;
            for (int k = 0; k < 5; k++) if (SlotNodes[k] != null && (t == SlotNodes[k] || t.IsChildOf(SlotNodes[k]))) return k;
            return -1;
        }

        /// <summary>只读逐帧诊断主体（`Update` 末尾调；默认关）。判定与输出格式见上方块注释。</summary>
        void FlickerProbeTick()
        {
            if (!FlickerProbeEnabled()) return;
            if (_nativePocActive || _cardsNode == null || Cards == null) return;
            var list = _cardsNode.GetComponentsInChildren<MeshRenderer>(true);
            if (list == null || list.Length == 0) return;
            if (_flickerPrev == null) { _flickerPrev = new Dictionary<MeshRenderer, FlickerSnap>(Mathf.Max(64, list.Length * 2)); _flickerArmed = false; _flickerTieSig = null; }
            _flickerFrame++;
            float now = Time.unscaledTime;
            int onCount = 0;
            for (int i = 0; i < list.Length; i++)
            {
                var mr = list[i];
                if (mr == null) continue;
                var sm = mr.sharedMaterial;
                var cur = new FlickerSnap
                {
                    on = mr.enabled && mr.gameObject.activeInHierarchy,
                    sort = mr.sortingOrder,
                    queue = sm != null ? sm.renderQueue : -1,
                    matId = sm != null ? sm.GetInstanceID() : 0,
                    mat = sm != null ? sm.name : "<null>",
                };
                if (cur.on) onCount++;
                FlickerSnap prev;
                if (_flickerPrev.TryGetValue(mr, out prev))
                {
                    if (prev.on != cur.on || prev.sort != cur.sort || prev.queue != cur.queue || prev.matId != cur.matId)
                    {
                        _flickerChanges++;
                        if (_flickerChanges <= 600)
                        {
                            int slot = FlickerSlotOf(mr.transform);
                            Debug.Log("[BoosterFlicker] CHANGE f=" + _flickerFrame + " t=" + now.ToString("F3") + " UI" + (slot + 1) + " "
                                + FlickerLayerPath(mr.transform, slot >= 0 ? SlotNodes[slot] : null)
                                + " on " + (prev.on ? 1 : 0) + "→" + (cur.on ? 1 : 0) + " sort " + prev.sort + "→" + cur.sort
                                + " queue " + prev.queue + "→" + cur.queue + " mat '" + prev.mat + "'#" + prev.matId + "→'" + cur.mat + "'#" + cur.matId);
                        }
                    }
                }
                else if (_flickerArmed)
                {
                    _flickerAppear++;
                    if (_flickerAppear <= 200)
                    {
                        int slot = FlickerSlotOf(mr.transform);
                        Debug.Log("[BoosterFlicker] APPEAR f=" + _flickerFrame + " t=" + now.ToString("F3") + " UI" + (slot + 1) + " "
                            + FlickerLayerPath(mr.transform, slot >= 0 ? SlotNodes[slot] : null)
                            + " on=" + (cur.on ? 1 : 0) + " sort=" + cur.sort + " queue=" + cur.queue + " mat='" + cur.mat + "'#" + cur.matId);
                    }
                }
                _flickerPrev[mr] = cur;
            }

            // ① 翻开的卡面：启用渲染器的材质队列必须 = 本格整卡队列（`CardFan.SetCardQueue(v, q0 + 2)`）。
            for (int i = 0; i < 5; i++)
            {
                var fv = FaceViews[i]; if (fv == null) continue;
                int expect = QCard + i * CardStride + 2;
                foreach (var mr in fv.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    var sm = mr.sharedMaterial; int q = sm != null ? sm.renderQueue : -1;
                    if (q == expect) continue;
                    _flickerMismatchLogs++;
                    if (_flickerMismatchLogs <= 600)
                        Debug.Log("[BoosterFlicker] QUEUE-MISMATCH f=" + _flickerFrame + " t=" + now.ToString("F3") + " UI" + (i + 1) + " "
                            + FlickerLayerPath(mr.transform, SlotNodes[i]) + " queue=" + q + " expected=" + expect + " sort=" + mr.sortingOrder
                            + " mat='" + (sm != null ? sm.name : "<null>") + "'");
                }
            }

            // ② 同队列同 sortingOrder 的可见层（透明排序平局组）。
            var groups = new SortedDictionary<string, List<string>>(System.StringComparer.Ordinal);
            for (int i = 0; i < list.Length; i++)
            {
                var mr = list[i]; if (mr == null) continue;
                FlickerSnap sn; if (!_flickerPrev.TryGetValue(mr, out sn) || !sn.on) continue;
                string key = sn.queue + "/" + sn.sort;
                List<string> g; if (!groups.TryGetValue(key, out g)) { g = new List<string>(4); groups[key] = g; }
                int slot = FlickerSlotOf(mr.transform);
                g.Add("UI" + (slot + 1) + ":" + FlickerLayerPath(mr.transform, slot >= 0 ? SlotNodes[slot] : null));
            }
            var sig = new System.Text.StringBuilder();
            foreach (var kv in groups)
            {
                if (kv.Value.Count < 2) continue;
                sig.Append('[').Append(kv.Key).Append(" = ").Append(string.Join(" + ", kv.Value.ToArray())).Append("] ");
            }
            string tieSig = sig.ToString();
            if (tieSig != _flickerTieSig)
            {
                _flickerTieSig = tieSig;
                Debug.Log("[BoosterFlicker] TIES f=" + _flickerFrame + " t=" + now.ToString("F3") + " " + (tieSig.Length == 0 ? "<none>" : tieSig));
            }

            if (!_flickerArmed)
            {
                _flickerArmed = true;
                Debug.Log("[BoosterFlicker] ARMED f=" + _flickerFrame + " t=" + now.ToString("F3") + " renderers=" + list.Length + " on=" + onCount
                    + " cards=" + Cards.Length + " (read-only; poll every Update; env WF_BOOSTER_FLICKER_PROBE=1)");
            }
        }
    }
}
