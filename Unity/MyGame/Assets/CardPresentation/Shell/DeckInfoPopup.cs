// DeckInfoPopup.cs — 卡组线 `Deck info Popup`（原版 **`DeckInfoPopup`**）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0923/A1_外壳与弹窗.md` **§2**（逐节点表：路径 / sprite / rect / 锚点五元组 / 字号 / act / 组件）。
// 窗口参数（同表表头）：`type=1 Popup` · `windowsPlacement=15` · `closeOnESC=1`。
//
// 🔴 **它接上了一个原本用「再点一下」顶着的缺口**：收藏窗 Deck 页里，点一格卡组 = 选中，
//    原版是「选中 ⇒ 开这扇窗 ⇒ 窗里点 `Edit Deck` 才进编辑」。我们上一轮没建这扇窗，
//    在 `CollectionWindow.SelectDeck` 里**用「再点一下同一格 = 进编辑」顶着**（当时就出声了）。
//    ⇒ 现在这扇窗建起来了；那条顶替路径**保留**（自检还断它），但玩家有了原版的那条路。
//
// ============================ 结构（照 A1 §2 抄，逐条有出处）============================
//   · `Menu Dark Background` 色 **(0,0,0,.773)**（原版 rect 比屏幕大，是为了盖住任何画幅）
//   · `Generic Window Red Background Big` = **`UI_Deck_Information_Back`**（Sliced，border 42/363/655/81）
//   · `Warlord Image`（**原版 sprite=0、运行时喂**）⇒ 我们用督军立绘
//   · `Deck Details` → `Game Mode Separator`（`40k_Generic Smooth line`，色 (.42,.157,.137,1)）
//     + `Army Icon` + `Deck Name`（fs44.5 居中）+ `Warlord Name`（fs40 居中）
//   · `Buttons`（HLG spacing **36** align **MiddleRight**）→ 三个 `UI_Button_Mulligan` **324.5×80.1**
//   · `Deck Options`（HLG spacing **−50** align MiddleRight **reverse**）→ 五个圆钮 **74.386×75.605**
//   · `Info Panel` = `UI_Deck_Information_submenu_Back`（Sliced，border 18）→ `Deck List`
//     （GridLayoutGroup **cell 360×58 · spacing 11/4.5 · pad 15/0/15/0**）
//   · `Generic Close Button Orange` = 圆钮 + `40k_general_bt_yellow_close`
//
// ---- 没建的（出声，不静默）----
//   ✅ **2026-10-03（§三第29条 A10）四件都补上了** —— 原来这四条里**两条的记录本身就是过期的**：
//   · `Game Mode Icon` —— ✅ **画上了**（两张图 `40k_gamemode_icon_{classic,skirmish}` **本来就在工程里**，
//     原来记的「本地没有那两张图」是**过期**的；按卡组的 `gameMode`（0 经典 / 13 遭遇）选图）
//   · `Deck Info` 抽屉（费用曲线 / 卡背）—— ✅ **建了**（`Switch Deck Info` 真的切两个抽屉；
//     逐值 → 本文件 `BuildDeckInfoDrawer` 的注释）。⚠️ `Lore Text` **仍不建**：原版出厂 `act=N` +
//     我们引擎**没有 lore 字段**（同 `CardDetailPopup` 那条老账）
//   · `Share` / `Share On Chat` —— ✅ **接了**（`A1040` 2026-10-08 收口）。🔴 **这是两件不同的事**：
//     · `Share` = **写系统剪贴板 + 弹一条提示**（原版 `DeckInfoPopup__ShareDeck.c` 三句：造串 →
//       `UnityEngine.GUIUtility.set_systemCopyBuffer(串)` → `UIMessageController.ShowMessage`）；
//       🔴 **2026-10-09（`A1050`）：第 ③ 句现在与原版【同形】** —— 走 `Shell/MessageToast`（宿主 = 原版
//       `UIMessageController`）。**改前**它是 `Manager.ShowPopUp(…)` = **要玩家点 OK 的模态弹窗**（那句
//       「我们是模态弹窗」的标注就是它），**已按铁律 5 就地改掉**（改前/改后与全部判据 → `ShareDeck` 的 doc）；
//       写剪贴板那份实现**全库只有一处** = `Deck/DeckRuntime.CopyDeckToClipboard`（卡组编辑那颗 `Share` 也走它）
//       ⚠️ ~~**卡组编辑那一侧仍没接上**（`DeckRuntime.ShareDeckString()` 走 `Say()`，屏幕上什么都不画）~~
//       🔴 **2026-10-23（W65 · 1c）就地订正（铁律 5）**：那个方法**已整段删掉**（全仓 0 调用点，
//       死代码；留痕在 `DeckRuntime.cs` 那一处）⇒ **今天分享这条路只有本窗这一条**，不再有「另一处宿主是旧形」。
//     · `Share On Chat` = 原版**开一扇两键面板（群组 / 全局）→ 发一条聊天消息**、**不写剪贴板**；
//       ✅ **2026-10-12（`A1045`）接了**：真开那扇 `Generic Options Panel`（`WindowsManager.OpenGenericOptionsPanel`），
//       **三道门一颗不少**（判据 = 原版那两个 `interactable` 表达式）+ 两颗钮的文案走 `Loc`；
//       ⚠️ 三门的**值**走**显式状态口**（`SetChatState`，本仓没有 `AlliancesManager` / 服务器）；
//       **唯一还缺的一跳 = 原版 `ChatGlobalManager.ShareDeck(串, 频道)`**（本仓没有聊天服务器、也没有
//       `CreateChatEvent`/`SendChatMessage` 那条链）⇒ 点两颗钮都**如实出声**「**面板在、发送口不在**」
//       （日志 + toast），⛔ **不写剪贴板**。判据与五跳 → `ShareOnChat` / `ShareDeckToChat`。
//     🔴 **订正（铁律 5）**：本条原文写「原版走平台/服务端，我们**给卡组串**」—— **两半都不对**：
//       原版既不上服务端、也没做平台分享（就是本地 `GUIUtility.systemCopyBuffer`，`DeckInfoPopup__ShareDeck.c:16`），
//       而「把卡组串印出来给玩家自己抄」**已于 2026-10-12 取消** —— 那是面板没建时的权宜兜底、原版没有
//       （原版那一下进的是聊天频道）；串现在只进**日志**，界面上给一句人话（见 `ShareDeckToChat`）。
//   · `Practice Deck` —— ✅ **接了**（选中/开练习窗）。🔴 **但有一层没复刻**：原版是
//     `SelectPracticeOpponentDeck` ⇒ 这一副当**【对手】**卡组（`enemyDeck = 刚选中的那副`，判据 →
//     `资料/预组卡组_原版规格.md` §五之二 第 4 行）；我们的练习窗只认**玩家自己**的卡组
//     ⇒ **已记进待办**（`项目任务.md` §三第29条 A10 的尾巴），别当已复刻。
//
// 🔴 **2026-10-03 就地订正（铁律 5）—— 上面那一整条「这一副是【对手】卡组」是【读反了】**：
//   · **原文**：「`SelectPracticeOpponentDeck` ⇒ 这一副当【对手】卡组（`enemyDeck = 刚选中的那副`）」——
//     这句话**自己跟自己矛盾**：若「刚选中的那副」是 `enemyDeck`，那这一副就只能是 `playerDeck`。
//   · **实况**：`MatchMakerManager.StartMatch(PlayModes, PlayerBattleData, CardDeck playerDeck, CardDeck enemyDeck, …)`
//     （形参名 = 签名桩 `d:/2/Warpforge_code/Scripts/Assembly-CSharp/Everguild/MatchMakerManager.cs:136`）。
//     `DeckInfoPopup__StartPracticeMatch.c`：第 4 个实参 = **本窗 `context.Deck`**（= 这一副）⇒ **`playerDeck`**；
//     第 5 个实参 = **选卡组窗回调回来的那一副**（`param_2`）⇒ **`enemyDeck`**。
//     三条旁证同向：`CreatePlayerBattleData(这一副)` · `CheckHiddenCardsInDeck(这一副)` ·
//     模式号 `0xc = PlayModes.OwnDeckTraining`「**用自己**的卡组训练」。
//   · **正确语义**：点 `Practice Deck` ⇒ **这一副是【我】的卡组** ⇒ 开选卡组窗挑**对手**那一副
//     （所以那扇窗默认落在「预组卡组」页 —— 对手多半是预组）⇒ 选定即开打。
//   · **错因**：把方法名 `SelectPracticeOpponentDeck`（= 「挑**练习对手**的卡组」）读成了「把这一副当对手」，
//     而没去核 `StartMatch` 的形参名。**本轮已按正确语义实现**（见 `SelectPracticeOpponentDeck` / `StartPracticeMatch`）。
//   · 让上一版以为「做不到」的那层理由（「我们的练习窗只认玩家自己的卡组，没有『指定对手卡组』这个入口」）
//     **仍然成立**，只是**方向相反**：缺的入口是「指定**对手**」，补在 `PracticeModePopup.OpponentDeck` +
//     「本局对手」通道上；✅ **2026-10-04 收口**：**通道的读点已经写上了** —— 在 `Battle/BattleDriver.cs` 的
//     `BeginFromDeckLibrary()`（`foeDeck: PracticeModePopup.TakePendingOpponentDeck()`）。
//     ⚠️ **原来这句写的是「读点还没写 ⇒ 那条缺口照旧开着」—— 已过期**（审查 2026-10-04 抓到的），留着更正痕。
//
// ---- 🆕 2026-10-03 顺手查出、2026-10-04（A31）**已实现**：这扇窗是「按 state 显示不同按钮」的 ----
//   ✅ **判据表已落成代码**：`DeckInfoPopup.State`（`DeckInfoState{Edit0,Import1,View2,Practice3}`）+
//     `SelectButtonProvided` + `IsPlayerDeck`，逐颗显隐在 `ApplyStateVisibility()`（**只有这一份实现**）。
//     逐颗规则与出处 → 下面那张表（`DeckInfoControls__Initialize.c` 的 SetActive :60-112）。
//   🔴 **2026-10-04 补查实的两条（表里原来没有）**：
//     · **`isPlayerDeck` = `InventoryManager.HasItem(context.Deck)`**（「这副是我的库存里那副」）——
//       判据原文 `DeckInfoPopup__Open.c:43-48`（`HasItem(Instance, *(context+0x10)=Deck, …)` 之后原样传进
//       `DeckInfoControls__Initialize(…, uVar4, 0)`）。**我们恒 true**（三处调用点拿的都是玩家自己的卡组，
//       我们没有库存/拥有度系统）—— 这条**从「查不到」变成「查到了」**，记一笔。
//     · **`Select Deck` 在原版 6 个调用点【全都传 null】** ——
//       逐处实读 `DeckInfoContext__ctor(this, deck, state, selectButton, checkOwnership, editButtonAction)`
//       的第 3 个实参（`DeckCollectionTab` / `DeckDrawer` / `DeckGeneralInfoDemo` / `RankedEventWindow` /
//       `RankedDeckSelector` / `ChatMessageUI` 六处**全是 0**），且 `DeckInfoContext__set_SelectButton`
//       **全库无调用者**。⇒ 我们原来**恒画**它 = 真偏离，现已按判据默认关（`SelectButtonProvided = false`）。
//       🔴 **2026-10-17（T24）就地订正（铁律 5）**：本行原来接着写的「**⇒ 本 build 里这颗钮从不出现**」
//       **不成立** —— 那张 6 行的表**漏了第 7 个构造点** `DeckSelectionPopup.UpdateInfo`，而它**传的是非空**
//       `SelectButton`（内联构造的 `+0x20`；文案 = 选卡组窗的 `selectString`、动作 = 关窗 + 回调），
//       `EditButtonAction`(`+0x30`) 才是 0。⇒ 「选卡组弹窗点一行」那条路上这颗钮**真的会露**，
//       我们已按原版接上（`CreateForPicked` / `OnSelectDeck`）。别的 6 处仍然全传 null。
//   ✅ **2026-10-05（A65②）做完了**：`SoftDisable(!CanImportDeck(popup, context.Deck))` 的
//      「**变灰但点得动**」观感接上了 —— 唯一实现在 `ApplyControlStates()` 的第 ④ 条，判据与核验见
//      那里 + `CanImportDeck` 的注释。⚠️ **这条观感是真·照抄，但后果要说清**：
//      原版那句 `SoftDisable` **没有 state 守卫**（`DeckInfoControls__Initialize.c:79-83` 在 `SetActive` 之后
//      无条件调）——
//      🔴 **2026-10-18 就地订正（铁律 5）**：本行原来接着写「而我们 `CanImportDeck` **恒 false** ⇒
//      **state 0/1 下这颗钮一直是灰的**（原版在「该 deck 的 game mode 没有正在跑的活动」时**也是**这样）」，
//      并叮嘱「⛔ 别为了『让钮亮着』把 `CanImportDeck` 改成 `true`」—— **那两句都已被真机实况推翻**：
//      原版参照图（`桌面\warpforge参考图\选择卡组出现的界面参考.png`）里 `编辑卡组` 与 `练习` **同为橙金**。
//      错因 = 把「我们这个工程没有 LiveOps」当成了「原版当时没有活动」（详情与两道闸的归位见 `CanImportDeck`）。
//      ⇒ 现在 `CanImportDeck` 恒 **true**（原版实况那一档），这颗钮**不灰**。

//     🔴 **原来这里是那句「仍欠一件…`WindowButton` 没有 disabled 态 ⇒ 如实记着」** —— 留着更正痕（铁律 5）。
//     ✅ **2026-10-04 就地订正**：这里原来还写着「⚠️ 仍欠两件 …① `PracticeModePopup.ShowDeckContent()`
//        还没把它那一态（View/2）传进来」—— **那一行已经接上了**（**A65①**：
//        `Shell/PracticeModePopup.cs` 的 `ShowDeckContent()` 现在传 `DeckInfoState.View`）。
//        错因：那一轮那是**白名单外**的文件，只记不写；本批拿到那个文件就顺手接完了。**留着更正痕。**
//   · 入口对照（原版 6 个走 `DeckInfoContext` **构造函数**的调用点 + 第 7 个**内联构造**的
//      `DeckSelectionPopup.UpdateInfo`、我们 4 个）：`DeckCollectionTab`→0 ·
//      `DeckDrawer`→2 · `DeckGeneralInfoDemo.CardInDeckInfoButtonOnClick`→2 ·
//      `RankedEventWindow.ViewDeckButtonClick`→0 · `RankedDeckSelector.OnViewDeckButtonClick`→0 ·
//      `ChatMessageUI.OnMessageClicked`→1；**这 6 处没有一处用 `Practice = 3`**。
//      🔴 **2026-10-17（T24）补第 7 处 = `DeckSelectionPopup.UpdateInfo`**（它不走 ctor、是内联构造）：
//      **state = 那扇窗的 `deckInfoMode`（玩家点得到行时 = 3）** ⇒ 「`Practice = 3` 是死档」那句**已不成立**。
//      **我们的**：`CollectionWindow.OpenDeckInfo`→0 · `LiveOpsEventWindow.OpenDeckInfo`→0 ·
//      `PracticeModePopup.ShowDeckContent`→**2**（✅ **2026-10-04 A65① 已接** —— 不再是「该给」）·
//      🆕 `DeckSelectionPopup.UpdateInfo`→**3**（`DeckInfoPopup.CreateForPicked`，T24）。
//   · 🆕 同批**顺手实读到**的三条（原版 `Initialize` 里接线那一段，都不属于「显隐」）——
//     ✅ **2026-10-04（A65④）三条都接上了**，实现只有一处：`ApplyControlStates()`。
//     ① `Practice Deck` 的 `interactable = DeckUtility.ValidateDeck(context.Deck)`（`:201-207`）；
//     ② `Switch Deck Info` 建好即 `Toggle.SetIsOnWithoutNotify(true)`（`:210-211`）；
//     ③ `deleteButton.interactable = (卡组数 > 1)` · `duplicateButton.interactable = (卡组数 < 上限)`
//        （`:229-243`，两处 `Selectable.set_interactable`），而 `selectButton` 的**文案**是从
//        `context.SelectButton.Text` 那颗钮上**抄过来的**（`:213-224`：`*(context+0x20)` 的 `+0x10` → TMP 文本）。
//        🔴 **「上限」= `GameStaticData.totalCustomDecks` = 114**（查法见 `MaxCustomDecks` 那段注释）。
//   —— 下面这段是**怎么把偏移对上节点名的**（A31 的判据来源，留着省得再查一遍）——
//   ✅ **2026-10-04 调度台把「哪个 offset 是哪颗钮」查清了**：
//      宿主节点 = **`Deck Options`**（挂 `DeckInfoControls`）。
//      字段序 = 签名桩 `DeckInfoControls.cs` 的 8 个 `[SerializeField]` **按声明序** ⇒ 偏移 `+0x20…+0x58`，
//      紧跟其后 `context`=`+0x60`、`popup`=`+0x68` —— 与反编译里那两句赋值（`param_1+0x60 = param_3` /
//      `+0x68 = param_2`）**逐一对上**；`DeckInfoContext` 那边同理（`Deck`=`+0x10` · **`State`=`+0x18`** ·
//      **`SelectButton`=`+0x20`** · `CheckOwnership`=`+0x28` · `EditButtonAction`=`+0x30`，出处 `DeckInfoContext.cs`）。
//      节点名 = `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-2318415566341371480.json` 的 8 个 PPtr
//      **按 pid 反查 GameObject**（不是猜的）：
//        | 偏移 | 字段 | 原版节点名 | 显示规则（`Initialize(popup, context, isPlayerDeck)`） |
//        |---|---|---|---|
//        | +0x20 | `editButton`         | **`Edit Deck`**               | `state < 2`；`SoftDisable(!CanImportDeck(popup, context.Deck))`；文本 `state==1` 换一条本地化键 |
//        ⚠️ **2026-10-21（真缺陷 · 如实记）**：上表那一格是**原版**判据（只看 `state`）。我们这一侧
//        多了一个合取项 `OverrideDeck == null` —— `OverrideDeck != null` 的卡组（预组 / 选卡组弹窗送进来的）
//        在库里**没有下标**，而我们的编辑器入口 `CollectionWindow.GoEdit(int)` 只认下标 ⇒ 原版
//        `DeckInfoPopup__EditDeck.c` 那一跳「`OpenWindow(context.Deck)`」我们接不上。
//        判据与偏离理由集中写在 **`EditDeckShown()`** 那一处（⛔ 别在两处各写一份）。
//        | +0x28 | `selectButton`       | **`Select Deck`**             | `context.SelectButton != null` |
//        | +0x30 | `shareButton`        | **`Share Button`**            | `state == 0 && isPlayerDeck` |
//        | +0x38 | `shareOnChatButton`  | **`Share On Chat`**           | 同上 |
//        | +0x40 | `deleteButton`       | **`Delete Button`**           | 同上 |
//        | +0x48 | `duplicateButton`    | **`Duplicate Button`**        | 同上 |
//        | +0x50 | `practiceButton`     | **`Practice Deck`**           | `isPlayerDeck && (state == 0 ‖ state == 2)`（`state==3` 时监听目标换成自己） |
//        | +0x58 | `toggleDrawerButton` | **`Switch Deck Info Button`** | `EverguildToggle`（`onValueChanged` 接监听；**没看到 SetActive ⇒ 常显**） |
//      出处：`DeckInfoControls__Initialize.c`（SetActive :60-112 · 事件接线 :120-200）。
//      ⚠️ 表里那个 `isPlayerDeck`（签名桩 `DeckInfoControls.cs` 的 `Initialize(DeckInfoPopup, DeckInfoContext, bool)`
//      第 3 个形参）== 上面那条 `InventoryManager.HasItem(context.Deck)` 的返回值 —— **同一个布尔**，别当成两个条件。
//   · 🆕 同批补的：`Warlord Image` 那层的 `EverguildButton` 点击（原版开卡详情窗）—— 详情窗 09-24 就建好了，
//     原来那句「那扇窗还没建」也是过期的。
//   · 🆕 同批**就地订正两处真缺陷**（fresh dump 抓出来的，见常量那段）：`Deck Details` 整块原来用的是
//     **布局组跑之前的模板位**（`Army Icon` 画到容器外）· `Deck Options` 五颗的**左右顺序反了**。
//
// ---- 🔴 一处**原版数据本身就重叠**（照画，但出声）----
//   `Deck Details` 那两个文本的 rect **伸进 `Info Panel` 里**：
//   `Deck Name` y 170.05→224.55、`Warlord Name` y 222.30→272.30（x 468.10→955.10），
//   而 `Info Panel` 是 **(659,218.10)→(1799,868.10)**，`Deck List` 的第 1 行就从面板顶边起排。
//   ⇒ 重叠区 x∈[659,955]、y∈[218,272]，**两段字与第一行卡名压在一起**（截图 `05_收藏_DeckInfo弹窗.png`）。
//   · 我们**照 rect 画**（没挪），但把面板画在文本**下面**（原版兄弟序是 `Deck Details` 在前、
//     `Info Panel` 在后 ⇒ 面板会**盖掉**督军名右半）—— 盖掉更难解释，所以反过来。
//   ⚠️ **没跑实况核过**（原版这时长什么样，要么联网跑客户端、要么等 P2P 那条线，见 `项目任务.md` §三 第 15 条）。
using System.Collections.Generic;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>`DeckInfoPopup : GameWindow` —— 收藏窗 Deck 页点一格卡组开的那扇窗。</summary>
    public class DeckInfoPopup : GameWindow
    {
        // 层：**必须高于收藏窗那一整片**（它最高到 `CollectionWindow.QFltHit = 3043`）。
        // ⚠️ 但**低于** `PromptPopup`（3140+）—— 提示窗要能压在这扇窗之上。
        //
        // 🔴🔴 **2026-10-18（P1 · 判据 = `资料/普查产出_1018/R_底纹红黑_根因.md` §五·1）—— 队列【一档一层】。**
        //   改前 `QDI`/`QDIRow`/`QDIText`/`QDIHit` 只有四档，而**压暗层 / 红底 / Info Panel 三层全挤在 `QDI`(3120)、z 又都是 0**
        //   ⇒ 同队列同 z 时 Unity 按「每个 quad 到相机的距离」排序（**不是**按树序）⇒ 四张同窗实拍出现**四种次序**：
        //   `Info Panel` 被红底盖住 / 黑压暗层反盖红底 / 中段右段穿插 / 正确 —— 用户看到的「该红的地方发黑」就是它。
        //   同一根因还解释了「五颗圆钮只剩金环」「关窗钮没有脸」：`Bg`(74.4²) / `Face`(56.9²) / `Icon`(56.9²)
        //   **三层也全在 `QDIRow`**，谁盖谁是随机的。
        //   ⇒ 现在**每一层一个号**（下面的号只准加、不准再合并）：
        //
        //     `QDI`(3120)      压暗 `Menu Dark Background`（+ 点窗外关窗的命中区）
        //     `QDIBg`(3121)    红底 `UI_Deck_Information_Back`（**不透明** α254）
        //     `QDIWarlord`(3122) 督军立绘 —— 🔴 **必须夹在红底与面板之间**：
        //                       · 高于红底：红底是**不透明**的，立绘在它下面会被整块吃掉
        //                         （2026-10-18 真机「立绘只剩左下角一条」= 立绘排到了红底之下）；
        //                       · 低于面板：原版根子件序 = `Menu Dark → Red Bg → **Warlord** → Deck Details →
        //                         Buttons → Deck Options → Info Panel → Close`（`R_DeckInfoPopup_对账.md`「兄弟序」行）；
        //                         面板贴图 `UI_Deck_Information_submenu_Back` **自带 α≈0.52**（中心 `(27,3,5,133)`，
        //                         2026-10-18 直接读 PNG 像素核过，我们这侧**没有**任何 `ApplyTint`/`SetAlpha` 去改它
        //                         ⇒ alpha 原样保留）⇒ 立绘在面板下**看得见、被压暗一半**，正是原版的样子。
        //                         ⚠️ 账 `N100`（`任务总表.md:283`）那次「把立绘抬到面板之上」是**当时面板不透明的权宜**，
        //                         不是原版层序；本条按透明确认后的原版层序改回。
        //     `QDIPanel`(3123) `Info Panel`（**半透明** α0.52）
        //     `QDIRow`(3124)    行底 / 大钮底 / 圆钮底 / 三颗徽记（Game Mode / Army / Separator）
        //     `QDIRowArt`(3125) 行 `Rarity Gradient` / 圆钮 `Face`（黄盘）
        //     `QDIRowEdge`(3126) 行 `Background Border` / 圆钮 `Icon`（黄盘上的字形）
        //     `QDIRowIcon`(3127) 行费用圈（**压在行边框与行底之上**）
        //     `QDIText`(3128)   全部文字
        //     `QDIHit`(3129)    全部命中区（+ 吸收层 = `QDIHit − 1`）
        //
        //   🔴 **与施工单给的那组号（QDIText=3124 / QDIHit=3125）差两档的原因**：那一组把「行内那三张图 + 费用圈」
        //   当成同一层了，而它们**互相重叠**（渐变压行底、边框压渐变、费用圈压在行底左端并上下探出）
        //   ⇒ 同号仍然是「谁盖谁随机」，只是把撞档从面板搬到了行内。这里按**实际层数**顺延，
        //   整条梯子仍落在 **3120–3129**（`QBase + 9` = 3139 < `PromptPopup` 3140+，也 < `QDIOver + 10`）。
        public const int QDI = 3120, QDIBg = 3121, QDIWarlord = 3122, QDIPanel = 3123,
                         QDIRow = 3124, QDIRowArt = 3125, QDIRowEdge = 3126, QDIRowIcon = 3127,
                         QDIText = 3128, QDIHit = 3129;

        // ============================================================ 🆕 2026-10-17（T24）：本窗的**队列基档**
        // 原版 `DeckSelectionPopup.UpdateInfo` 会把**这扇窗开在选卡组弹窗之上**（`WindowsManager.OpenWindow`，
        // 判据 → `decomp_full/DeckSelectionPopup__UpdateInfo.c` 末尾那一句）。而我们的 `DeckSelectionPopup`
        // 整片内容在 **3122–3127**（压暗 3122 / 金环 3124 / 行 3125 / 字 3126 / 命中 3127），
        // 其 Ban 档 = `qOverlay + 1` = **3128**、`Banned Text` = 3129（🔴 2026-11-03 `B124_W36` 整梯 −2 后的现读；
        // 本窗若还用默认的 3120–3129，会被它**整块盖死**（那块红底板 134..1839 × 82..1032 把本窗完全遮住）。
        // ⇒ 「从选卡组弹窗里开出来」这一支把基档抬到 **`QDIOver`**；其余调用点（收藏窗 / 练习窗 / 自检）
        //   仍然用 `QDI`，**行为逐位不变**。
        // 🔴 3170 / 3140 那两档都在上面（`PromptPopup` 3140+ 必须仍能压住本窗）⇒ 抬档**只抬到 3130**，
        //    不碰 3140 以上的号。⚠️ 2026-10-18 拆档后本窗有 **10 档** ⇒ 抬档那支占 **3130–3139**
        //    （`QBase + (QDIHit − QDI)` = 3130 + 9），仍严格低于 3140。
        // ⚠️ **数值撞档（如实记）**：3130–3139 与 `ImportDeckPopup.QImp..QImpHit`(3130–3133) **同号** ——
        //    **两窗不同屏**（那扇在卡组编辑场景、这条抬档只发生在主菜单的选卡组弹窗里）⇒ **今天无影响**；
        //    但这与 `N14` 记的是同一类坑（同一工程两扇窗各用一套号）：将来谁把 3130 挪作他用、或把这两扇
        //    窗同时开出来，就是「同档时谁盖谁不可控」—— 下一个动这两个文件的人先看这一行。
        public const int QDIOver = 3130;
        /// <summary>本扇的**队列基档**（默认 `QDI`）。只由 `CreateForPicked()` 在「从选卡组弹窗打开」那一支设成 `QDIOver`。</summary>
        public int QBase = QDI;
        /// <summary>「Game Mode Icon 按 classic 无图标隐藏」那条出声**只说一次**（别每次 `Build()` 都刷屏）。
        /// 判据与它为什么是「推的、不是查到的」→ `Build()` 第 4) 段那段注释。</summary>
        static bool _gmIconHiddenLogged;
        /// <summary>把本文件里那十个固定档（`QDI`…`QDIHit`）换算成本扇实际用的档。
        /// ⚠️ **只做整体平移**（`QBase − QDI`）⇒ 一档一层的相对次序在任何基档下都保持不变。</summary>
        int Q(int q) { return QBase + (q - QDI); }

        // ---- 几何（A1 §2 逐条）----
        public static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.7725490f);
        /// <summary>压暗层 `Menu Dark Background` 的**原版矩形** —— **超画幅 4574.60 × 2572.36**
        /// （中心恰好还是 (960,540)，所以 `Solid` 那两个尺寸实参 = `ShadeW/ShadeH`）。
        /// <para>判据 = `menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 7`
        /// （`-1327.3,-746.2 → 3247.3,1826.2` · 色 (0,0,0,.773)）。</para>
        /// <para>🔴 **视觉层与点击区共用这一份**：原版「点窗外关窗」那颗 `BackgroundCloseButton`
        /// **就挂在压暗层自己身上**（`DeckInfoPopup__Open.c:135-146` 挂 · `OnDisable.c:32-42` 摘），
        /// 它的 `Graphic` 就是那张超画幅 `Image` ⇒ 可点区 = 整块。
        /// 我们原来两处都写死 `1920×1080` ⇒ **超宽屏两侧既没压暗、也点不到**（21:9 可见宽 = 2520 设计 px，
        /// 两侧各 300px）。判据 → 报告 `P1_弹窗排版_卡组卡牌.md` §2·2 与 §七 S1。</para></summary>
        public const float ShadeL = -1327.30f, ShadeT = -746.18f, ShadeR = 3247.30f, ShadeB = 1826.18f;
        public const float ShadeW = ShadeR - ShadeL, ShadeH = ShadeB - ShadeT;      // 4574.60 × 2572.36
        public static readonly PxRect ShadeRect = new PxRect(ShadeL, ShadeT, ShadeR, ShadeB);
        public const float RedL = 134.50f, RedT = 82f, RedR = 1839.50f, RedB = 1032f;
        public const float WarlordL = -108.98f, WarlordT = -33.99f, WarlordR = 999.02f, WarlordB = 1074f;
        /// <summary>`Warlord Image` 那颗 `Image` 的 **`m_RaycastPadding`**（UGUI 序 **L,B,R,T**）。
        /// 出处 = 解包 `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-7131536541767857752.json`
        /// （`m_GameObject` 指回 `GameObject/Warlord Image_-6735770576364533336.json` —— 就是本窗子节点
        /// `Deck info Popup > Warlord Image`，`m_RaycastTarget = 1`）。
        /// 🔴 **它是全 `bundle_menus_assets_all` 里唯一一条「四个分量全正」的 `m_RaycastPadding`**
        /// （非零 208 条里 207 条是负的）⇒ 当年被记成「反例、符号存疑」。
        /// ✅ **2026-10-06（FIX-1）符号已坐实**（判据见 `WarlordHit` 那条注释），**正 = 把命中区往里缩**。
        /// ⚠️ **立绘本身照旧画满 1108²** —— padding **只改命中区**，不改渲染。</summary>
        public static readonly Vector4 WarlordPad = new Vector4(246.8f, 84.44f, 338.6f, 132.38f);
        public const float SepL = 759.0f, SepT = 106.7f, SepR = 767.9f, SepB = 216.7f;
        /// <summary>`Game Mode Separator` 的**自带 z 旋转**（原版 `m_LocalRotation` · `↻ -10.60°`）。
        /// 判据 = `menu_dump … "Deck info Popup" --depth 12` 的 `↻-10.60°` 标记与表尾
        /// 「3 处带 `m_LocalRotation`」那张清单（另两处 = `Cardback` **+1.60°** 与它的子件 `Cardback Front` −3.43°）。</summary>
        public const float GmSepRotDeg = -10.60f;
        /// <summary>`Cardback` 的**自带 z 旋转**（原版 `m_LocalRotation` · `↻ +1.60°`）。判据同 `GmSepRotDeg`。
        /// ⚠️ 原版它下面还有一层 `Cardback Front`（`↻ -3.43°`），我们**本来就只画一层**（见 `DiCbW` 的 doc）
        /// —— 本处只补**父层**那 1.60°。</summary>
        public const float CardbackRotDeg = 1.60f;
        public const float DdIconL = 767.9f, DdIconT = 106.7f, DdIconR = 867.9f, DdIconB = 216.7f;
        public const float DdNameL = 872.9f, DdNameT = 114.4f, DdNameR = 1358.5f, DdNameB = 168.9f;
        public const float DdWlL = 872.9f, DdWlT = 166.7f, DdWlR = 1359.9f, DdWlB = 216.7f;
        // 🔴 **2026-10-03 就地订正（A10）**：上面四个常量原来抄的是 `A1 §2` 那张表的值
        //   （`SepL=659 / DdIconL=363.10 / DdNameL=468.10 / DdWlL=468.10`）—— **那是布局组跑【之前】的模板位**。
        //   实据：`python 工具/menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 4` 末尾那行
        //   「⚠️ 布局组（子节点位置**由布局算**，上面已是**布局跑之后**的值）：Deck Details → HorizontalLayoutGroup [ok]」，
        //   跑后 `Game Mode Icon` **659.0,106.7→759.0,216.7** · `Separator` **759.0..767.9** ·
        //   `Army Icon` **767.9..867.9** · `Deck Name` **872.9,114.4→1358.5,168.9** · `Warlord Name` **872.9,166.7→1359.9,216.7**
        //   （三者首尾相接 = 布局真的跑过）。**旧值把整块画到了容器左边之外**（`Army Icon` 363.10 落在 `Deck Details` 659..1329.8 之外）。
        //   ⚠️ 同批订正的还有两处**对齐**：`Deck Name` 是 **Left/Bottom**、`Warlord Name` 是 **Left/Middle**（原来都按 Center 画）。
        /// <summary>`Buttons` 行：三个 **324.5×80.1**、spacing **36**、右对齐到 **1770.70**、y **885.81**。</summary>
        public const float BtnL = 725.20f, BtnT = 885.81f, BtnW = 324.5f, BtnH = 80.1f, BtnGap = 36f;
        /// <summary>`Deck Options` 行：五个圆钮、HLG spacing **−50** · align **MiddleRight** · **`reverse=1`**、
        /// 右对齐到 **1783.62**、y **130.20**。
        /// 🔴 **2026-10-05 更正**：`OptStep` 原来写 `OptW − 50f`（= **24.386**）—— 那是「总 flexible = 0 ⇒
        /// 整排按 `align` 平移」的**旧模型**；真值 **93.976** —— 原版 `m_ChildForceExpandWidth = 1`
        /// ⇒ 每格被撑到 `childSize 143.976`，步进 = `143.976 + spacing(−50)`。算式 → 本文件第 7) 节注释；
        /// 判据 = uGUI `HorizontalOrVerticalLayoutGroup.cs:186-216`。</summary>
        public const float OptR = 1783.62f, OptT = 130.20f, OptW = 74.386f, OptH = 75.605f, OptStep = 93.976f;
        /// <summary>圆钮里 `Background`/`Icon` 那两层的上下边（A1 §2：1790.96,71.18→1847.82,129.30）。</summary>
        public const float OptIconT = 71.18f, OptIconH = 58.12f, OptIconW = 56.86f;

        /// <summary>🆕 **2026-10-11（A308）**：圆钮里那两层的**四个内缩** —— 原版的子件矩形**不居中于按钮矩形**。
        ///
        /// <para>判据 = **逐字段实读**（`d:/2/新解包资源/assets_full/bundle_menus_assets_all`，
        /// 2026-10-11 沿 `m_Children` 走完整棵 `Deck Options`）：五颗按钮的 `Background` / `Icon`
        /// **十个节点逐值相同**（**铁律 5·c 逐颗核过，不是取一个代表**）——
        /// `m_SizeDelta = 0.3774` · `m_AnchorMin = (0.114, 0.12429)` ·
        /// `m_AnchorMax = (0.8733663, 0.88814)` · `m_AnchoredPosition = (−0.14, 0.29)` · `m_Pivot = (0.5, 0.5)`
        /// （按钮自身 `74.386 × 75.605`）。</para>
        ///
        /// <para>算式（uGUI：`子件边 = 父边 × 锚点 + anchoredPosition`，`sizeDelta` 加在锚点跨度上）：
        /// `w = 0.3774 + 0.7593663 × 74.386 = 56.8636` · `h = 0.3774 + 0.7638499 × 75.605 = 58.1283`；
        /// 左 = `74.386 × 0.4936832 − 0.14 − w/2 = 8.1513` ⇒ 右 = `74.386 − 8.1513 − 56.8636 = 9.3711`；
        /// 上（`T` 那一侧）= `75.605 − (75.605 × 0.5062151 + 0.29 + h/2) = 7.9785` ⇒ 下 = `9.4983`。
        /// ✅ **两条独立复核**：① 原版 dump 的子件绝对矩形 `138.2 → 196.3`（按钮 `130.20 → 205.805`）
        /// ⇒ 两侧内缩 `7.98 / 9.51`，与算式同量级；② **关窗钮那颗同模型**的子件 T 边 = `71.18`
        /// = `CloseT 63.20 + 7.98` —— 与本表 `OptIconT` 常量逐位自洽。</para>
        ///
        /// <para>🔴 **原来按「居中」画**（`(OptW − OptIconW)/2 = 8.763` · `(OptH − OptIconH)/2 = 8.7425`）
        /// ⇒ `Face` / `Icon` / 命中区**整块**偏 **+0.612(x) / +0.764(y)**（左侧与上侧各少一截、
        /// 右侧与下侧各多一截）。⚠️ 「取中」的代价就在这里：它**看着有依据**（居中是直觉默认），
        /// 而原版是**锚点算出来的**，本来就不居中（铁律 10 第 2 条：判据是**表**、不是截图）。
        /// ✅ **2026-10-12（A329）更正**：原文写「**关窗钮（第 8) 节）不在本件范围**：它的 y 早就是实读绝对值
        /// （`fy1 = OptIconT`，与 `OptInT` 自洽），但 x 仍是居中的 `+8.763`（差 0.612px…）—— ⛔ 本件没动它」。
        /// 那是 2026-10-11（A308）**当时**的状态；现在第 8) 节那颗的 `fx1` **也走 `OptInL`** 了
        /// （原版两侧子件矩形**逐值相同**，pid → `资料/普查产出_1011/W7_子5.md` §五·1）⇒
        /// **同一个文件里只剩这一套口诀**（`y` 侧那颗一开头就是实读绝对值，本来就没这毛病）。</para>
        ///
        /// <para>⛔ **别写回 `(OptW − OptIconW) * 0.5f`** —— 那就是 A308 本身
        /// （`Editor/CollectionScene.cs` 里「子件矩形中心 vs `Bg` 中心」那两条会红）。</para></summary>
        const float OptInL = 8.151f, OptInR = 9.371f, OptInT = 7.978f, OptInB = 9.498f;
        public const float PanelL = 659f, PanelT = 218.10f, PanelR = 1799f, PanelB = 868.10f;
        /// <summary>`Deck List/Content` 那个 `GridLayoutGroup` 的四条内边距 —— **原版序列化字段**，
        /// 出处 = `工具/_probe_deckinfo.py bundle_menus_assets_all "Deck List"`（2026-10-12 亲读）
        /// ⇒ `m_Padding = {m_Left:15, m_Right:0, m_Top:15, m_Bottom:0}`。
        ///
        /// <para>🔴 **2026-10-12（A1531⑥）：`RowT` 原来写 `PanelT`（= 漏了 `m_Top`）。**
        /// uGUI `LayoutGroup.GetStartOffset`（本机 `LayoutGroup.cs:193-202`）= `padding.left/top + surplus×align`，
        /// 而本组 `m_ChildAlignment = 0(UpperLeft)` ⇒ `GetAlignmentOnAxis = 0` ⇒ 起点 =
        /// **`Content` 左上 + `(15, 15)`**；`GridLayoutGroup.cs:350-351` 再把
        /// `SetChildAlongAxis(child, 1, startOffset.y + …, cellH)` 落到**子件顶边**。
        /// ⇒ 第一格顶边 = `218.10 + 15 = **233.1**`（原来 218.10 ⇒ **整块偏上 15px**、行心 247.1 → 262.1）。
        /// ⚠️ **x 那一侧原来就是对的**（`RowL` 本来就 `+15`）—— 只有 y 漏了；
        ///   同族 `Shell/PracticeModePopup.cs` 的 `DlPadL = 22 / DlPadT = 4` **两侧都加了**（那边的正确写法）。</para></summary>
        public const float RowPadL = 15f, RowPadR = 0f, RowPadT = 15f, RowPadB = 0f;
        public const float RowL = PanelL + RowPadL, RowT = PanelT + RowPadT, RowW = 360f, RowH = 58f,
                           RowGapX = 11f, RowGapY = 4.5f;
        public const float CloseL = 1782.81f, CloseT = 63.20f, CloseR = 1857.19f, CloseB = 138.80f;

        /// <summary>🆕 **2026-10-11（A180）**：关窗钮的 **`Graphic.m_RaycastPadding`** —— 原版那颗按钮
        /// **自己的 `Image` 不吃射线**（`m_RaycastTarget = 0`），吃射线的是**两个子件**
        /// `Background` / `Icon`（`m_RaycastTarget = 1`），而这两颗都带
        /// **`m_RaycastPadding = (−20, −20, −20, −20)`**（**负 = 外扩**，符号口径见 `MenuDraw.PaddedHitRect`）。
        ///
        /// <para>判据 = 解包实读（本包 `bundle_menus_assets_all`）：
        /// `Generic Close Button Orange_4868612507233777240` 那一棵 —— 关窗钮**自己的** `Image`
        /// `MonoBehaviour_3635446896823339432.json`（`m_RaycastTarget = 0` · pad 全 0）·
        /// 子件 `Background` `MonoBehaviour_-583606675015890520.json` 与 `Icon` `MonoBehaviour_7496897533368830376.json`
        /// （**两颗都 `m_RaycastTarget = 1` · `m_RaycastPadding = (−20,−20,−20,−20)`**）。
        /// 子件 rect（`menu_dump … "Deck info Popup"`）= **`1791.0, 71.2 → 1847.8, 129.3`**
        /// ⇒ 外扩 20 之后 = **`1771.0, 51.2 → 1867.8, 149.3`（96.8 × 98.1）**。</para>
        ///
        /// <para>🔴 **加在【子件】那一份 rect 上、不是加在按钮自己的 `CloseL/T/R/B` 上** ——
        /// 原版带 pad 的就是子件（`1791.0,71.2`）那一颗；加到按钮矩形上会算出 114.386×115.605，
        /// 比原版**每边多 ≈9px**（= `(74.386 − 56.86)/2` 那两个内缩）。
        /// ✅ **2026-10-12（A329）**：我们那两个子件层（`Close Face` / `Close Icon`）现在画在
        /// `CloseL + OptInL = 1790.961` ⇒ 复算出来 **`1770.961, 51.18 → 1867.821, 149.30`**，
        /// 与原版（`1771.0 / 51.2 / 1867.8 / 149.3`）**四边都差 ≤0.039px**（左 0.039 / 上 0.020 / 右 0.021 / 下 0.000）。
        /// 🔴 原文写的「画在 `CloseL + (CloseW − OptIconW)/2 = 1791.573` ⇒ 差 **0.57px**（那条亚像素差早已记账）」
        /// 是 **A329 之前**的状态；2026-10-12（A329）已把那一行改成 `OptInL`（详见第 8) 节那段与
        /// `OptInL` 的注释）。⚠️ 现在**四边只剩 ≤0.039px 的取整残差**（`CloseL` 取整与 `OptIconW/H`
        /// 少 0.0036/0.0082 那点 —— 见 `OptIconW` 那条「差 0.0036/0.0082」的记账），**不再是 0.57px 的亚像素差**。
        /// 🔴 **2026-10-11（A308）补一条指针**：这一颗的 y 侧**没有**那个毛病（`fy1 = OptIconT` 是**实读绝对值**
        /// `71.18`，与 A308 解出的「上内缩 7.978」自洽），**x 的 0.61px 已于 2026-10-12（A329）收掉** ——
        /// 根因与 A308 同一处（原版子件矩形不居中、左内缩 **8.151** 而非 `(W − w)/2 = 8.763`）。</para>
        ///
        /// <para>⚠️ 邻居 `Switch Deck Info Button` **实测同一套模型**（自己的 `Image` `m_RaycastTarget = 0`、
        /// 两个子件 `= 1` 且 pad 同值）⇒ 那条窄带里**两颗都吃得到**，谁赢看**深度**：解包实读窗根
        /// `Deck info Popup` 的 `m_Children` 顺序 = `… Deck Options(5) → Info Panel(6) → Generic Close Button Orange(7)`
        /// ⇒ **关窗钮是最后一个子件（最深）**，原版在那条窄带里点下去**应当关窗**。
        /// ✅ **2026-10-11（A299）**：那 5 颗 `Deck Options` 的同类外扩**已经做完**（见下面 `OptPad`）——
        /// 那条窄带因此从「我们这侧 12×19」回到**原版的 ≈24×30**（= 两侧子件都外扩）。</para>
        ///
        /// <para>⛔ **别写 `Vector4.zero`**（那就退回 74.386×75.605 = 比原版每边小 ≈20px，就是 A180 本身）。</para></summary>
        public static readonly Vector4 ClosePad = new Vector4(-20f, -20f, -20f, -20f);

        /// <summary>🆕 **2026-10-11（A299）**：`Deck Options` **五颗圆钮**的 `Graphic.m_RaycastPadding`
        /// —— 与上面关窗钮**完全同源**（同一套 prefab 模型、同一个值、同一处踩过的坑）。
        ///
        /// <para>判据 = 解包实读（本包 `bundle_menus_assets_all`，2026-10-11 逐节点走 `m_Children` 核过一整棵）：
        /// `Deck info Popup > Deck Options` 的五个子件 —— `Switch Deck Info Button` · `Duplicate Button` ·
        /// `Share Button` · `Share On Chat` · `Delete Button` —— **每一颗自己的 `Image` 都是
        /// `m_RaycastTarget = 0` · pad 全 0**；吃射线的是它的**两个子件** `Background` / `Icon`
        /// （**两颗都 `m_RaycastTarget = 1` · `m_RaycastPadding = (−20,−20,−20,−20)`**）。
        /// 子件矩形（`python 工具/menu_dump.py bundle_menus_assets_all "Deck Options" --depth 3`）
        /// = **`56.86 × 58.13`**（按钮自身 `74.386 × 75.605`）⇒ **外扩 20 后 = 96.86 × 98.13**。</para>
        ///
        /// <para>🔴 **底取【子件】那一份矩形** —— 实现里就是 `face`/`oicon` 那两个 `Img`
        /// 用的 `fx1, fy1, fx1+OptIconW, fy1+OptIconH`（第 7) 节），⛔ **不是**按钮矩形 `r`：
        /// 加到 `r` 上会算出 `114.386 × 115.605`，比原版**每边多 ≈8.76px**
        /// （= `(74.386 − 56.86)/2` 那道内缩，**与 A180 关窗钮是同一个坑**）。
        /// 🔴 **2026-10-11（A308）**：那两颗子件的 `fx1/fy1` **不是**「按钮矩形里居中」——
        /// 逐字段实读的四个内缩见 `OptInL/R/T/B` 段（左 8.151 / 上 7.978，都不等于居中的 8.763 / 8.7425）。</para>
        ///
        /// <para>⚠️ **外扩后相邻两颗的命中区重叠**（**原版如此**：`96.865 − 93.976` ≈ **2.888px**；
        /// 我们这侧 2.884）⇒ 那条窄带里谁赢 **只能靠兄弟序**（我们这侧靠 z，见第 7) 节那两句）。
        /// ⚠️ **2026-10-11（A308）就地订正**：这句原来把 2.884 归给「子件矩形那 0.6px 的亚像素差」——
        /// 那个**位置**差 A308 已经收掉了（`fx1` 现在与原版同在 `+8.151`）；剩下这 0.004px 是
        /// **`OptIconW` 的四舍五入**（原版解出 `56.8636`，我们常量 `56.86`；
        /// `96.86 − 93.976 = 2.884` vs `96.8636 − 93.976 = 2.8876`）。</para>
        ///
        /// <para>⛔ **别写 `Vector4.zero`**：命中区会退回按钮矩形 `74.386×75.605`（比原版左小 11.8px /
        /// 右小 10.6px / 上下小 ≈10.6px —— 「小 ≈20/边」是**相对子件矩形**说的），正是 A299 本身。</para></summary>
        public static readonly Vector4 OptPad = new Vector4(-20f, -20f, -20f, -20f);

        /// <summary>🆕 **2026-10-11（A180）**：关窗钮命中区**往前挪的 z**（相对量，见 `Build()` 第 8) 节那两句）。
        /// <para>它**不是渲染分层**（那张 quad 全透明、本来就在本窗最上面）—— 它是**命中优先级**的那把尺子：
        /// `Shell/PointerLayer.cs` 的 `HitButton` = **队列大的先**，**同队列再比 z、越小越靠前**。
        /// 本窗 9 颗命中区全在 `QDIHit`(3129)，**必须**有一个 z 才能分出「原版里谁是最深那个子件」。</para>
        /// ⚠️ 只在**同窗同队列**内比较 ⇒ 任何值都行，取一个远小于相邻层的量（不碰渲染、不碰别的窗）。
        /// <para>🆕 **2026-10-11（A299）**：那 **5 颗 `Deck Options`** 用的是**同一把尺子**、但**往后**挪
        /// （`+ HitZFront × (n−1−i)`，i = 原版树序下标）—— 因为原版里关窗钮是窗根**最后一个**子件、
        /// 比**整组** `Deck Options` 都深 ⇒ 这五颗**一律不许往前挪**（往前就会盖过关窗钮、把 A180 那条弄红）。
        /// 语义（原版靠兄弟序）与算式 → `Build()` 第 7) 节那两句。</para></summary>
        const float HitZFront = 0.01f;

        static readonly Vector4 RedBorder = new Vector4(42f, 363f, 655f, 81f);
        const float RedTexW = 1100f, RedTexH = 701f;
        static readonly Vector4 PanelBorder = new Vector4(18f, 18f, 18f, 18f);
        const float PanelTexW = 69f, PanelTexH = 63f;

        // ============================================================ 🆕 2026-10-03（§三第29条 A10）
        // 补齐的四件（**逐值来自 2026-10-03 的 fresh dump**）：
        //   `python 工具/menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 8`
        // 🔴 **A1 §2 那张表里 `Game Mode Icon` 等几个给的是【布局组跑之前的模板位】**（y 差 55.6px）
        //    —— 那正是铁律 5·c 说的「一个值 ≠ 全部情况」；下面这几个一律按 **fresh dump 的跑后值**。

        /// <summary>`Deck Details/Game Mode Icon`：跑后 **659.0,106.7 → 759.0,216.7**（100×110 · `preserveAspect`）。
        /// 原版 `sprite = 0`，运行期按 `gameModeDeckIcon` 喂 —— 图在工程里（`40k_gamemode_icon_{classic,skirmish}`）。</summary>
        public const float DdGmL = 659.0f, DdGmT = 106.7f, DdGmR = 759.0f, DdGmB = 216.7f;
        /// <summary>`Deck Info/Deck Information Cost/balance text`：440 宽那条标题（原版是**葡语占位** `Cartas / Coste`）。</summary>
        public const float DiHeadL = 740.0f, DiHeadT = 305.6f, DiHeadR = 1213.8f, DiHeadB = 365.6f;
        /// <summary>`Deck Information cost drawer`：rect **160×200** 但 **`localScale = 1.8`** ⇒ 真画出来 **288×360**，
        /// 中心 **(969.40, 558.80)**。里面 `Content` 是 VLG（spacing 3.43）、**9 行**（费用 0..8）。</summary>
        public const float DiDrawerCX = 969.40f, DiDrawerCY = 558.80f, DiDrawerScl = 1.8f;
        public const float DiRowW = 223.59f, DiRowH = 18.91f, DiRowStep = 22.295f;
        public const int DiRowCount = 9;
        /// <summary>`Cardback`：rect **210×305** 但 **`localScale = 1.85`** ⇒ 真画 **388.5 × 564.25**，中心 **(1466, 552.6)**。
        /// ⚠️ 原版是**两层**（`Cardback` + 子 `Cardback Front` 209.56×302.33，子件中心比父**偏 (+11.2, −4.9)**、
        /// 再乘 1.85）—— 我们只画父那一块（同一张图，画两层只是重一遍）。</summary>
        public const float DiCbCX = 1466f, DiCbCY = 552.6f, DiCbScl = 1.85f;
        public const float DiCbW = 210f, DiCbH = 305f;

        /// <summary>现在展示的是哪个抽屉：`false` = `Deck List`（出厂）· `true` = `Deck Info`。</summary>
        public bool InfoDrawerShown { get; private set; }
        /// <summary>`Deck Info` 抽屉那 9 行的读数（自检用）。</summary>
        public readonly List<int> CostRowCounts = new List<int>();

        /// <summary>卡组列表列数 = `floor((1140 − 15 − 15 + 11) ÷ (360 + 11))` = **3**（照 GridLayoutGroup 那套算）。
        /// <para>🔴 **2026-10-12（A1531）钉一句**：这三个数 = uGUI `GridLayoutGroup` 的
        /// **`cellCountX`**（`GridLayoutGroup.cs:262` 的 `Flexible` 档）—— 它只决定 `Content` 的
        /// **preferred 宽**，**不决定填充**：原版 `m_StartAxis = 1(Vertical)` ⇒ 主力轴是**行容量**
        /// （见 <see cref="ListRowCap"/>）。⛔ 别拿它当「每行几格」去摆位（那正是 A1531 的偏离③）。</para>
        /// <para>⚠️ 那两句 `− 15 − 15` 是**取巧**：原版 `m_Padding` 是 `(L15, R0, T15, B0)`
        /// （见 <see cref="RowPadL"/>），uGUI 要的是 `padding.horizontal = 15 + 0`。
        /// 两种写法今天**同为 3**（`floor(1121/371)` = `floor(1136/371)` = 3）⇒ 没动它，
        /// ⛔ 但别把这句当「padding 是 30」的证据。</para></summary>
        public static int ListCols
        {
            get { return Mathf.Max(1, Mathf.FloorToInt((PanelR - PanelL - 30f + RowGapX) / (RowW + RowGapX))); }
        }

        /// <summary>🆕 **2026-10-12（A1531）**：一列放得下几行 —— 这**才是**原版卡组列表的填充单位。
        ///
        /// <para>判据 = 解包实读 `bundle_menus_assets_all ◂ Deck info Popup ◂ Info Panel ◂ Deck List ◂ Content`
        /// 的 `GridLayoutGroup`（`工具/_probe_deckinfo.py bundle_menus_assets_all "Deck List"` 亲读）：
        /// `m_CellSize 360×58` · `m_Spacing (11, 4.5)` · `m_Padding = {L15, R0, **T15**, B0}` ·
        /// `m_ChildAlignment = 0(UpperLeft)` · `m_StartCorner = 0(UpperLeft)` ·
        /// **`m_StartAxis = 1(Vertical)`** · `m_Constraint = 0(Flexible)`；
        /// `Content` 框 = **1140 × 650**（`659, 218.1 → 1799, 868.1`，与 `Info Panel` 同框）。</para>
        ///
        /// <para>uGUI 那一档（`Library/PackageCache/.../GridLayoutGroup.cs:265-267`）：
        /// `Flexible` + `Vertical` ⇒ `cellCountY = floor((height − padV + spacing.y + 0.001) ÷ (cellSize.y + spacing.y))`
        /// = `floor((650 − 15 + 4.5 + 0.001) ÷ 62.5)` = **10**；位置算式在 `:350-351`
        /// （`positionX = i / cellCountY` · `positionY = i % cellCountY`）⇒ **先往下填满一列再换列**。
        /// ⇒ 列数 = `ceil(张数 ÷ 10)`：**30 张才恰好 3 列**，≤10 张时是 **1 列**。</para>
        /// <para>⚠️ **只覆盖这一种情况**（铁律 5·c）：这三个字段是 prefab 常量、本窗的 `DeckListOptions`
        /// 只有三个 bool（不含布局），运行时没人改它们。</para></summary>
        public static int ListRowCap
        {
            get
            {
                // `padV = m_Top + m_Bottom` = `RowPadT + RowPadB`（原版字段，见 `RowPadL` 那条）
                return Mathf.Max(1, Mathf.FloorToInt((PanelB - PanelT - (RowPadT + RowPadB) + RowGapY + 0.001f)
                                                     / (RowH + RowGapY)));
            }
        }

        /// <summary>🆕 **2026-10-05（A81）**：压暗层的**命中区**节点（「点窗外关窗」）—— 自检用
        /// （`MenuDraw.ShadeRuleOk(darkHit, darkVisual, qContentMin, out why)` 的 `darkHit`；断言入口 =
        /// `MenuDraw.CheckShadeRule`。⚠️ **2026-10-08（A221③）签名订正**：原写第二参 `qShade`（调用方传的常量），
        /// A77⑬③ 起已换成**视觉压暗层** `darkVisual` —— 量的是那颗 quad 的 `RenderQueue`，不是传进来的常量）。
        /// ⚠️ 它是 `BackgroundHit`、**不是** `CloseHit` —— 后者是 **`本文件`** 那颗带按钮脸的关窗钮。
        /// 🔴 **2026-10-07（波 4 件① A126）行号订正**：这里原来引的是**两轮之前的旧行号**
        /// （旧号 `701` → `780` → 现 **`:847`**）；那颗节点被同批别的改动推下去过两次，注释没跟着走。
        /// 订正当天实读确认过（`grep -n '"CloseHit"' Shell/DeckInfoPopup.cs`）⇒ ⛔ 别再照抄旧号。</summary>
        public Transform ShadeHit { get { return transform.Find("BackgroundHit"); } }

        // ============================================================ 🆕 2026-10-04（§三第29条 A31）
        // **按 state 显隐**（原文/判据 → 文件头那张表；这里只落实现）。
        //
        // 逐颗（判据 = `DeckInfoControls__Initialize.c` 的 SetActive :60-112）：
        //   `Edit Deck`            ← `state < 2`
        //   `Select Deck`          ← `context.SelectButton != null`
        //   `Share`/`Share On Chat`/`Delete`/`Duplicate` ← `state == 0 && isPlayerDeck`（**四颗同一条**）
        //   `Practice Deck`        ← `isPlayerDeck && (state == 0 ‖ state == 2)`
        //   `Switch Deck Info`     ← 常显（原版那件是 `EverguildToggle`，没看到 SetActive）
        //
        // 🔴 **`isPlayerDeck` 到底是什么**（2026-10-04 查实 —— 文件头那张表原来只写了「第 4 个实参」）：
        //   原版 = **`InventoryManager.HasItem(context.Deck)`**，判据原文 `DeckInfoPopup__Open.c:43-48`：
        //     `lVar6 = SingletonBehaviour<InventoryManager>.get_Instance();`
        //     `uVar4 = InventoryManager__HasItem(lVar6, *(context + 0x10) /* = context.Deck */, …);`
        //     `DeckInfoControls__Initialize(popup[0x19], popup, context, uVar4, 0);`
        //   ⇒ 语义 = 「**这副卡组在我的库存里**」（自己的 vs 别人的 —— 聊天里别人分享的那副就不是）。
        //   **我们恒真**：三处调用点拿的都是 `CollectionData` 里**玩家自己**那副（我们没有库存/拥有度系统）。
        //   ⚠️ 别把它和 `state == 0` 混成一件事 —— 原版那两个是**并列**的与条件（表里写过一次，这里再钉一遍）。

        /// <summary>原版 `DeckInfoContext.DeckInfoStates`（签名桩 `DeckInfoContext.cs:5`）—— 这扇窗的四态。</summary>
        public enum DeckInfoState { Edit = 0, Import = 1, View = 2, Practice = 3 }

        /// <summary>这一扇是哪一态（原版 `context.state`）—— **决定 8 颗钮的显隐**（见上面那张表）。
        /// 我们的调用点对照：`CollectionWindow.OpenDeckInfo` → `Edit`（原版 `DeckCollectionTab.OnItemSelected`，
        /// state 0）· `LiveOpsEventWindow.OpenDeckInfo` → `Edit`（原版 `RankedEventWindow.ViewDeckButtonClick`，
        /// state 0）· `PracticeModePopup.ShowDeckContent` → **该给 `View`**（原版
        /// `DeckGeneralInfoDemo.CardInDeckInfoButtonOnClick` = `DeckInfoContext(deck, 2, …)`）。
        /// ⚠️ **原来这里写「原版一处也没用 `Practice = 3`（和 `PlayerItem.IsHidden()` 一样是死档）」——
        /// 🔴 **2026-10-17（T24）就地订正（铁律 5）：不成立**。`DeckSelectionPopup.UpdateInfo`（第 7 个构造点）
        /// 传的就是**那扇窗的 `deckInfoMode`**，而玩家点得到行的那一刻它 = **3**（`DeckSelectionTabController.Start`
        /// → `ShowPrebuiltDecks(true)` 传 3，三个切页入口也都传 3）⇒ 这条路上 `Practice = 3` 是**活的**。
        /// 那一态下按判据只剩 `Select Deck` + `Switch Deck Info` 两颗（另外 6 颗都藏）—— 正是挑卡组要的样子。</summary>
        public DeckInfoState State = DeckInfoState.Edit;

        /// <summary>原版 `context.SelectButton != null`：**给了才显示 `Select Deck`**。
        /// 🔴 **2026-10-04 查实：原版 6 个调用点【全都传 null】** —— 逐处实读
        /// `DeckInfoContext__ctor(this, deck, state, selectButton, checkOwnership, editButtonAction)` 的第 3 个实参：
        /// `DeckCollectionTab`(0) · `DeckDrawer`(0) · `DeckGeneralInfoDemo`(0) · `RankedEventWindow`(0) ·
        /// `RankedDeckSelector`(0) · `ChatMessageUI`(0)；而且 `DeckInfoContext__set_SelectButton` **全库无调用者**。
        /// <para>🔴 **2026-10-17（T24）就地订正（铁律 5）**：本段原来接着写「⇒ **本 build 里这颗钮从不出现**」——
        /// **那句是错的**（错因 = 那张 6 行的表**漏了第 7 个调用点**）。`DeckSelectionPopup.UpdateInfo` 是
        /// `DeckInfoContext` 的**第 7 个**构造点，而且它**传的是非空** `SelectButton`：
        /// `decomp_full/DeckSelectionPopup__UpdateInfo.c` 里那段内联构造把 `+0x20`（= `SelectButton`）写成
        /// 一个新的 `GameWindowButton`（文案 = 那扇窗的序列化字段 `selectString`，动作 = 闭包
        /// `DisplayClass13_0.<UpdateInfo>b__0` = 关选卡组窗 + 回调），并把 `+0x30`（`EditButtonAction`）写 0。
        /// ⇒ 「选卡组弹窗点一行」这条路上这颗钮**真的会露**（原版实况如此，我们照它接）。
        /// ⚠️ 原版 6 个**别的**调用点仍然全传 null ⇒ 那几扇窗里它照旧不出现。</para></summary>
        public bool SelectButtonProvided;

        /// <summary>原版 `Initialize(…, bool isPlayerDeck)` 的第 4 个实参（语义见上面那段）。
        /// 我们三处调用点都是「玩家自己的卡组」⇒ 恒 true（**如实标：我们没有库存系统**）。</summary>
        public bool IsPlayerDeck = true;

        /// <summary>🆕 **2026-10-12（A1531⑦）**：原版 `DeckInfoContext.CheckOwnership`
        /// （`DeckInfoContext.cs:22` 那个 `public bool CheckOwnership { get; private set; }`，
        /// **构造函数默认 `= true`**，见 `DeckInfoContext.cs:28`）——
        /// `DeckInfoPopup__Open.c:79-82` 把它当 `DeckListOptions.CheckOwnership`（`+0x12`）传给
        /// `DeckListDrawer__Initialize`（本窗这一个开关是**传的**，另两个 `StackCopies`/`ShowWarlord`
        /// 都取 prefab 字段值）。
        /// <para>它管什么 = **卡组列表里每一行要不要按「拥有数」压暗** —— 原版机制在
        /// `UICardInfoItem__SetCount.c:42-56`：`checkOwnership` 为真时问
        /// `InventoryManager.GetOwnedCount(卡)`，**`count <= owned` ⇒ `CanvasGroup.alpha = 1.0`**、
        /// **否则 ⇒ `0.5`**（两个常量从 `GameAssembly.dll` 读 4 字节：RVA `0x34B2BB8` = `0x3F800000`、
        /// RVA `0x34B2BB4` = `0x3F000000`；换算法见 `资料/战斗规则与数值_出处.md` §三）。
        /// ⚠️ **本地恒不触发**：我们的 `CardProgress.Owned` 是「给足」口径（≥ 卡组上限 + 9，
        /// 见它的 doc）⇒ `count > owned` 恒假 ⇒ **恒走 1.0 那一支**。
        /// 这道闸是**照原版补的**（铁律 11），⛔ 不是「我们这里有用」才写的。</para></summary>
        public bool CheckOwnership = true;

        // ============================================================ 🆕 2026-10-04（§三第29条 A65④）
        // **原版 `DeckInfoControls.Initialize` 末尾那三条「接线层」**（都不属于显隐）——
        // 逐条判据、偏移怎么对上节点名的，全在文件头那张表与这段注释里；实现只有 `ApplyControlStates()`。
        //
        // 🔴 **先说清一件事：这一段在本 build 里是【活的】，不是死档。**
        //    反编译里这三条长在 `if (*(longlong *)(param_1 + 0x28) != 0)` 这条守卫里
        //    （`DeckInfoControls__Initialize.c:190`，`:212` 又写了一遍）——`param_1 + 0x28` = **`selectButton`
        //    那个 `[SerializeField]` 组件引用**（字段序见文件头那张偏移表），它**挂在 prefab 上** ⇒ **恒非空**
        //    （`SetActive(false)` 不会把引用变 null）。别把这个守卫读成 `context.SelectButton != null`
        //    （那个布尔只决定这颗钮**显不显示**，见 `ApplyStateVisibility`）—— 两者同名不同物，
        //    这正是 `资料/全量反编译复核_靠推断的清单.md` 里那类「看着像死档」的坑。

        /// <summary>`Delete Button` 的 `interactable`（原版 `:229-232`：`1 &lt; 卡组数`）。
        /// ⇒ 只剩一套时不给你删。
        ///
        /// <para>🔴 **2026-10-13（A548）就地订正（铁律 5）**：本行后半句原来还写着
        /// 「（**`CollectionData.DeleteDeck` 本来也拒**，这条把它摆到按钮这一层）」—— **那句是错的**：
        /// `CollectionData.DeleteDeck` **从来没有**拒过「只剩一套」（它转调的 `DeckLibrary.Delete` 只判
        /// **下标越界**，删到 0 套也照删）⇒ 「只剩一套不许删」这条规矩**只在这一层**（按钮的
        /// `interactable`），⛔ **别当成数据层也拦着**（数据层现在报的两种失败是「没删（越界）」与
        /// 「删了但没写进存档」，见 `CollectionData.LastDeleteError`）。</para></summary>
        public bool DeleteInteractable { get; private set; }
        /// <summary>`Duplicate Button` 的 `interactable`（原版 `:239-243`：`卡组数 &lt; 上限`）。</summary>
        public bool DuplicateInteractable { get; private set; }
        /// <summary>`Practice Deck` 的 `interactable`（原版 `:201-207`：`DeckUtility.ValidateDeck(context.Deck)` ⇒
        /// 我们这一侧的同一份判据 = `RuleEngine.DeckRules.Validate`，与遭遇窗那条链**共用一处实现**）。</summary>
        public bool PracticeDeckInteractable { get; private set; }
        /// <summary>`Switch Deck Info` 那颗 **toggle 的 `isOn`**（原版 `:210-211` 的
        /// `Toggle.SetIsOnWithoutNotify(true)` ⇒ 出厂 **ON**，而且**不发通知**⇒ 不切抽屉）。
        /// 🔴 **我们只忠实记录这个状态本身**：原版出厂就是 `isOn = true`，而 `SetContent` 摆的是
        /// **`Deck List`** 那一面（`generalInfoContainer.SetActive(true)` + `cardsInDeckPanel.SetActive(false)`）
        /// ⇒ **`isOn` 与「哪一面在前」的对应关系，本地判据不足**（`ToggleDrawers(bool)` 只看得出来
        /// 「回调参数为真时 b0 亮」，而 `b0`/`a8` 与两个抽屉的对应没查）⇒ ⛔ **别编一个映射**，
        /// 断言只钉「出厂 ON」这一条原版实事。</summary>
        public bool DrawerToggleIsOn { get; private set; }
        /// <summary>卡组数上限 —— 原版那一条读的是 **`GameStaticData.totalCustomDecks`**：
        /// 反编译 `DeckInfoControls__Initialize.c:240-243` = `iVar1 &lt; *(int *)(GameStaticData_StaticFields + 0x250)`；
        /// `dump.cs:119558` 的字段偏移正是 **`0x250`**（`public static int totalCustomDecks; // 0x250`）；
        /// 值 = **114** —— `GameStaticData__.cctor.c:308` 的 `*(undefined4 *)(… + 0x250) = 0x72;`。
        /// 邻居逐条对得上（不是读串位）：`+0x248` = `maxItemsToShowInChat` = `0x96` = 150 ·
        /// `+0x254` = `maxTranslateTaps` = `5` · `+0x25c` = 0x63 = 99。
        /// ⚠️ 我们**没有**服务端覆盖它那条路 ⇒ 恒 114；`GameStaticData` 里**没有**别的调用点写过它。</summary>
        public const int MaxCustomDecks = 114;
        /// <summary>`Select Deck` 那颗钮的**文案**（原版 `:216-224`：从 `context.SelectButton.Text` 抄过来；
        /// `context+0x20` 为 0 时抄的是空串）。⚠️ 原版 6 个调用点全传 null ⇒ 那条链在那几扇窗里从不触发；
        /// 🔴 **2026-10-17（T24）**：第 7 个构造点 `DeckSelectionPopup.UpdateInfo` **给的是非空** ——
        /// 文案 = 那扇窗的序列化字段 `selectString`（`mTerm = "MenuDeck/Tip/SelectDeck"`，官方值
        /// EN `Select deck` / ZH `选择卡组`）⇒ 选卡组弹窗里这一格**有字**（`CreateForPicked` 传的就是它）。</summary>
        public string SelectButtonText;

        /// <summary>一颗钮「要一起显隐的那几个节点」。🔴 **底 / 字 / 点击区是【兄弟】、不是一个组的子件**
        /// （它们各自按绝对 px 摆，见 `Hit` 那段注释：父是 `Buttons`/`Deck Options` 容器）
        /// ⇒ 显隐只能逐颗点名，不能 `SetActive` 一个父节点。</summary>
        readonly Dictionary<string, List<GameObject>> _parts = new Dictionary<string, List<GameObject>>();

        /// <summary>🆕 **A65②**：建窗时按同一个档位名登记的 `WindowButton` —— 灰 / 可点这两个状态位要落到它身上
        /// （`ApplyControlStates` 用）。🔴 与 `_parts` **同生共死**：`Build()` 重建时一起 `Clear`（旧的会随子树被销毁，
        /// 留着就是一堆 fake-null）。</summary>
        readonly Dictionary<string, WindowButton> _wbs = new Dictionary<string, WindowButton>();

        /// <summary>🆕 **2026-10-18（拆档配套）**：每颗钮**「可见那一张」建窗时用的队列档**
        /// （大钮 = `QDIRow` · 五颗圆钮 = `QDIRowArt`）—— `ReassertButtonQueues()` 按它重钉。
        /// 🔴 **为什么要记**：变灰（`RefreshGray`）是**换材质**，新材质只剩 shader 自带的 `Transparent(3000)`
        /// ⇒ 重钉时必须**钉回这颗钮自己的那一档**；原来硬写 `QDIRow` 是「当时五颗钮与底同档」的巧合，
        /// 拆档后那样钉会把 `Face` 从 `QDIRowArt` 打回 `QDIRow`，**与 `Bg` 重新撞档**（圆钮又变空环）。
        /// 🔴 与 `_wbs` / `_parts` **同生共死**：`Build()` 重建时一起 `Clear`。</summary>
        readonly Dictionary<string, int> _wbTargetQ = new Dictionary<string, int>();

        /// <summary>🆕 **2026-10-18（第四轮 P1 · 底部三颗钮右对齐）**：`Buttons` 那一行**每颗钮的组成节点
        /// 建窗时的 `localPosition`**（底 / 字 / 命中区，顺序与 `_parts` 一致）。
        /// <para>🔴 **为什么要有它**：原版那三颗在一个 **`HorizontalLayoutGroup`（spacing 36 · `align MiddleRight`）**
        /// 里，而 uGUI 的布局组**只排 `active` 子件**（`HorizontalOrVerticalLayoutGroup.cs` 的
        /// `GetChildList` 只收 active 的）⇒ 藏掉一颗（`Select Deck` 在 `context.SelectButton == null` 时
        /// 恒藏，`DeckInfoControls__Initialize.c` 的 `SetActive`）之后，**剩下两颗整体右移**：
        /// 容器 `669.3..1770.7`（宽 1101.4）− 内容宽 `2×324.5 + 36 = 685` = 余 416.4，
        /// `GetStartOffset = padding.left + 余量 × align(1) = 416.4` ⇒ 内容落在 **1085.7..1770.7**。
        /// 我们原来是**按下标写死三格**（725.2 / 1085.7 / 1446.2）⇒ 藏掉第三颗后整行停在 **1410.2** 收尾，
        /// 比原版左 360.5px（真机实拍 = 右缘 0.73 屏宽，原版 0.92）。
        /// ⇒ 建窗时记下基线，`LayoutButtonRow()` 按**当前可见的那几颗**重新右对齐；这里存基线是为了
        /// **可重复调用**（每次都从基线算、不做增量，`ApplyStateVisibility` 翻转几次都不会漂）。</para>
        /// 🔴 与 `_parts` / `_wbs` **同生共死**：`Build()` 重建时一起 `Clear`。</summary>
        readonly Dictionary<string, Vector3[]> _btnBasePos = new Dictionary<string, Vector3[]>();

        /// <summary>登记一颗钮的组成节点（`Build()` 里建的时候调）。</summary>
        void Track(string key, params Component[] parts)
        {
            var list = new List<GameObject>();
            for (int i = 0; i < parts.Length; i++) if (parts[i] != null) list.Add(parts[i].gameObject);
            _parts[key] = list;
        }

        /// <summary>显隐一颗钮（**自检按名字查得到它开没开** —— `Transform.Find` 找得到关着的节点）。
        /// ⚠️ 档位名拼错 = **静默少一颗** ⇒ 没登记过的名字在这里出声。</summary>
        public void ShowItem(string key, bool on)
        {
            List<GameObject> l;
            if (!_parts.TryGetValue(key, out l))
            { Debug.LogWarning("[DeckInfo] 没有登记过这颗钮：「" + key + "」（不许静默）"); return; }
            for (int i = 0; i < l.Count; i++) if (l[i] != null) l[i].SetActive(on);
        }

        /// <summary>这颗钮现在露着没有（自检用；读**第一个**组成节点的 `activeSelf`）。</summary>
        public bool IsItemShown(string key)
        {
            List<GameObject> l;
            return _parts.TryGetValue(key, out l) && l.Count > 0 && l[0] != null && l[0].activeSelf;
        }

        /// <summary>🔴 **2026-10-21（真缺陷）**：`Edit Deck` 那颗**露不露** —— **唯一判据**
        /// （`ApplyStateVisibility` 与 `LayoutButtonRow` 都调它；⛔ 别在两处各写一份）。
        ///
        /// <para>**原版判据**（判据原文 = `DeckInfoControls__Initialize.c:77`
        /// `SetActive(editButton, *(uint *)(context + 0x18) < 2)`）：**只看 `state`**，
        /// 与 `isPlayerDeck` **无关** —— 那一半另有一条断言守着（`Editor/CollectionScene.cs` 的 ④：
        /// 「`isPlayerDeck = false` 但 `Edit Deck` 照旧露」），⛔ 别把 `IsPlayerDeck` 乘进来。
        /// 点击动作的原版语义（`DeckInfoPopup__EditDeck.c`）：先跑 `context.EditButtonAction`
        /// （本窗所有调用点都传 0 = null），再 `Close()` → `WindowsManager.OpenWindow(context.Deck)`
        /// —— 交给编辑器的是**卡组对象本身**，不是下标。</para>
        ///
        /// <para>🔴 **2026-10-31（B104_P26 · P2-1）就地订正（铁律 5）**：原来多一个合取项 `OverrideDeck == null`（外部送进来的没有库下标 ⇒ 藏钮）。
        /// **那会截断原版唯一的导入入口**：聊天 `DeckShare` 在 `Import(1)` 态开的就是这一档，原版那颗钮**露着**、点了进编辑器
        /// （`__EditDeck.c` 先过 `CanImportDeck`、再把 `context.Deck` 交给 `OpenWindow&lt;DeckEditingWindow&gt;`）。我们已有「按卡组对象开」的入口 =
        /// `CollectionData.PendingNewDeck` + `CollectionWindow.GoNewDeck()`（未入库 ⇒ `Done` 过后校验才 `Insert` = 原版 `UploadUnsyncedDeck`）
        /// ⇒ 合取项删掉、回到原版 `state < 2`（⛔ 别改成用 `IsPlayerDeck` 判 —— 那一半与它无关；判据见上）。
        /// </para></summary>
        bool EditDeckShown() { return (int)State < 2; }

        /// <summary>按 `State` / `SelectButtonProvided` / `IsPlayerDeck` 摆 8 颗钮的显隐。
        /// **只有这一份实现** —— `Build()` 末尾调一次；自检改完 `State` 再调它一次就能复验。</summary>
        public void ApplyStateVisibility()
        {
            bool mine = IsPlayerDeck;
            int st = (int)State;
            ShowItem("Btn:Edit Deck", EditDeckShown());                           // 原版 :77（只看 state）+ 2026-10-21 那半个合取项
            ShowItem("Btn:Select Deck", SelectButtonProvided);                    // 原版 :~100（`context.SelectButton != null`）
            ShowItem("Opt:Share", st == 0 && mine);                               // 原版 :60-72（四颗同一条）
            ShowItem("Opt:Share On Chat", st == 0 && mine);
            ShowItem("Opt:Delete", st == 0 && mine);
            ShowItem("Opt:Duplicate", st == 0 && mine);
            ShowItem("Btn:Practice Deck", PracticeDeckShown());                   // 原版 :105-112（唯一判据 = PracticeDeckShown）
            // 🔶 自己设计（非原版）：可见性跟 `practiceButton` 一致（离线版克隆体 `SetActive(pgo.activeSelf)`；房间语境见 `DefaultDeckShown`）。
            ShowItem("Btn:Default Deck", DefaultDeckShown());
            ShowItem("Opt:Switch Deck Info", true);                               // 原版没看到 SetActive ⇒ 常显
            // 🆕 **2026-10-18（第四轮 P1）**：藏/露变了 ⇒ 底部那一行要**重新右对齐**（布局组只排 active 子件）。
            LayoutButtonRow(); RefreshEditDeckLabel();

            // 出声（别静默）：这一窗现在是哪一态、藏了哪几颗、以及判据里**我们做不到**的那两处
            var hidden = new List<string>();
            string[] all = { "Btn:Edit Deck", "Btn:Select Deck", "Opt:Share", "Opt:Share On Chat",
                             "Opt:Delete", "Opt:Duplicate", "Btn:Practice Deck", "Btn:Default Deck", "Opt:Switch Deck Info" };
            foreach (var k in all) if (!IsItemShown(k)) hidden.Add(k.Substring(k.IndexOf(':') + 1));
            Debug.Log("[DeckInfo] state = " + State + "（" + st + "）· 藏起来的有："
                      + (hidden.Count == 0 ? "（一颗都不藏）" : string.Join(" / ", hidden.ToArray()))
                      + "；判据 = `DeckInfoControls__Initialize.c` 的 SetActive（表 → 本文件头）");
            NoteUnimplementedLayers();
        }

        /// <summary>🆕 **2026-10-18（第四轮 P1 · 真机第三轮）：`Buttons` 那一行按【当前可见的那几颗】右对齐到 1770.70。**
        ///
        /// <para>**判据 = 原版那个 `HorizontalLayoutGroup`**：`spacing 36` · `m_ChildAlignment = MiddleRight(5)` ·
        /// 容器 `669.3,885.8 → 1770.7,965.9`（宽 **1101.4**）· 三颗各 **324.5×80.1**。
        /// uGUI 的布局组**只把 `active` 子件收进 `m_RectChildren`**（`HorizontalOrVerticalLayoutGroup`
        /// → `LayoutGroup.CalculateLayoutInput…` / `GetChildList` 只收 active）⇒ **藏掉一颗不是留空位，
        /// 而是剩下的整体右移**：内容宽 `n×324.5 + (n−1)×36`，起点 = 容器左 + (容器宽 − 内容宽) × align(1)。
        /// · n=3 ⇒ 内容宽 1045.5、起点 = 669.3 + 55.9 = **725.2**（= 改前写死的那三格，逐位相同）
        /// · **n=2 ⇒ 内容宽 685、起点 = 669.3 + 416.4 = 1085.7 ⇒ 1085.7 … 1770.7**
        ///   （真机参照图：`练习` 从 0.57 屏宽起、`编辑卡组` 右缘 0.92 ⇒ 1094.4 / 1766.4，与本式同档）。
        /// · n=1 ⇒ 1446.2 … 1770.7。</para>
        ///
        /// <para>🔴 **改前的错**：三颗按**固定下标**摆在 725.2 / 1085.7 / 1446.2，**不管显隐**。
        /// 真机（`state = 0`、`context.SelectButton == null` ⇒ `Select Deck` 藏）两颗只到 **1410.2** 收尾，
        /// 比原版左 **360.5px**（截图 = 右缘 0.73 屏宽，原版 0.92）。</para>
        ///
        /// <para>⚠️ **量纲**：位移按**设计 px** 算，写进 `localPosition` 前必须过 `LayoutSpace.Px()`
        /// （1px = 1/108 世界单位；⛔ 直接加 px 会偏 108 倍 —— 见 `LayoutSpace.DesignHeight` 那条警告）。
        /// 每颗钮的「底 / 字 / 命中区」是**兄弟**、且都以这颗钮的中心为中心建 ⇒ 位移量相同，一起平移。</para>
        /// <para>✅ **可重复调用**：每次都从 `_btnBasePos` 那条基线重算（不做增量）⇒ 状态翻转几次都不会漂。</para></summary>
        public void LayoutButtonRow()
        {
            if (_btnBasePos.Count == 0) return;          // 还没建（或已重建）⇒ 无事可做
            // 🔶 自己设计（非原版）：「默认卡组」照离线版把克隆体插在 `Practice Deck` 的**后一位**（siblingIndex = practice+1）
            //    ⇒ 四格树序 = Practice → Default → Edit → Select。原版那个 HorizontalLayoutGroup 会把它当第四个 active 子件
            //    一起右对齐；这里同效：`right` 仍是原版容器右缘 1770.70，格子数按可见集合算。
            string[] order = { "Btn:Practice Deck", "Btn:Default Deck", "Btn:Edit Deck", "Btn:Select Deck" };
            // ⚠️ 可见判据**与 `ApplyStateVisibility` 同源**（Practice/Default 走同一个 `PracticeDeckShown()`）——
            //    🔴 **2026-10-21**：`Edit Deck` 那一档调 `EditDeckShown()`（两处各写一份 = 迟早不一致，CLAUDE.md §三）。
            var shown = new List<string>();
            for (int i = 0; i < order.Length; i++)
            {
                string k = order[i];
                bool on = k == "Btn:Practice Deck" ? PracticeDeckShown()
                        : k == "Btn:Default Deck" ? DefaultDeckShown()
                        : k == "Btn:Edit Deck" ? EditDeckShown()
                        : SelectButtonProvided;
                if (on && _parts.ContainsKey(k)) shown.Add(k);
            }

            const float contentW = 3f * BtnW + 2f * BtnGap;     // 1045.5（原版三颗满排 725.20…1770.70 的内容宽）
            float right = BtnL + contentW;                      // 1770.70（四颗时右缘不变：全露从 RowBaseX=364.70 起）
            float x1Min = float.MaxValue, x2Max = float.MinValue;
            for (int j = 0; j < shown.Count; j++)
            {
                string k = shown[j];
                int slot = System.Array.IndexOf(order, k);      // 四格里的下标（基线 = RowBaseX + slot×步进，基线就是它）
                float baseX1 = RowBaseX + slot * (BtnW + BtnGap);
                float newX1 = right - (shown.Count - j) * BtnW - (shown.Count - 1 - j) * BtnGap;
                MoveButton(k, newX1 - baseX1);
                if (newX1 < x1Min) x1Min = newX1;
                if (newX1 + BtnW > x2Max) x2Max = newX1 + BtnW;
            }
            // 藏起来的那几颗**复位到基线** —— 否则下次露出来会停在别人头上（原版布局组也是每次重排全部 active 件）
            for (int i = 0; i < order.Length; i++) if (!shown.Contains(order[i])) MoveButton(order[i], 0f);

            // 出声：把**实际右缘**打出来（设计 px）—— 真机验收就核这一条（原版 1770.70）
            if (shown.Count > 0)
                Debug.Log("[DeckInfo] `Buttons` 行：可见 " + shown.Count + " 颗（" + string.Join(" / ", shown.ToArray())
                          + "）⇒ 右对齐后 **" + x1Min.ToString("F2") + " … " + x2Max.ToString("F2")
                          + "**（设计 px · 原版容器右缘 1770.70；🔶 四格 Practice/Default/Edit/Select："
                          + "四颗全露 = 364.70…1770.70，三条（练习+默认+编辑）= 725.20…1770.70，两颗 = 1085.70…1770.70 —— "
                          + "判据 = 原版 HLG `spacing 36 / MiddleRight` + uGUI 只排 active 子件）");
        }

        /// <summary>把一颗钮的组成节点（底 / 字 / 命中区）整体平移 `dxPx` 设计像素（从基线算，非增量）。</summary>
        void MoveButton(string key, float dxPx)
        {
            List<GameObject> parts;
            Vector3[] baseP;
            if (!_parts.TryGetValue(key, out parts) || !_btnBasePos.TryGetValue(key, out baseP)) return;
            float dx = LayoutSpace.Px(dxPx);                 // px → 世界单位（1px = 1/108）
            int n = Mathf.Min(parts.Count, baseP.Length);
            for (int i = 0; i < n; i++)
                if (parts[i] != null) parts[i].transform.localPosition = baseP[i] + new Vector3(dx, 0f, 0f);
        }

        /// <summary>判据里有、我们**做不到 / 判不出**的那一处 —— 每次显隐都出声（铁律 11：先记录，别静默）。
        /// ⚠️ 原来这里有**两条**，第 ① 条（`SoftDisable` 的变灰观感）**2026-10-05（A65②）已做完**
        /// （见 `ApplyControlStates` 第 ④ 条 + `CanImportDeck`）⇒ 只剩这一条。</summary>
        void NoteUnimplementedLayers()
        {
            // `state == 1` 时 `Edit Deck` 的文案换成**另一条本地化键**（原版 `DeckInfoControls.cs:84-95`）。
            //   🔴 **2026-11-03（B121-C2）就地订正（铁律 5）**：这里原来写「那两条键还没解出来（反编译是
            //   `_DAT_…` 常量）+ 我们**没有 state==1 的生产调用点**」—— **两条都已过期**：
            //   ① 键解出来了 = `MenuDeck/MenuButtons/{EditDeck,ImportDeck}`（`ImportDeckPopup.prefab` 上那颗
            //      `importString` 的 `mTerm` 就是后者；`Resources/official_loc_13lang.json` 两档都在）；
            //   ② state==1 **有**生产调用点了：`ImportDeckPopup.TryImport` 解析成功就开这一态（原版同一条路）。
            //   ⇒ **已接**（`Build()` 里那三颗钮的 `labelText` + `RefreshEditDeckLabel()`），这里只留一条出声。
            if (State == DeckInfoState.Import)
                Debug.Log("[DeckInfo] state==1（Import）⇒ `Edit Deck` 那颗印 **`MenuDeck/MenuButtons/ImportDeck`**"
                          + "（原版 `DeckInfoControls.cs:84-95`；同族另一条 = `MenuDeck/MenuButtons/EditDeck`"
                          + "；`RefreshEditDeckLabel()` 会在每次显隐后重钉一次）");
        }

        /// <summary>🆕 2026-10-05（§三第29条 A65②）——
        /// **`DeckInfoPopup.CanImportDeck(CardDeck)`** —— 本窗唯一的一份判据，两个消费者：
        /// ① `Edit Deck` 那颗的 `SoftDisable`（`ApplyControlStates` 第 ④ 条）· ② state 1 点它时的错误提示。
        ///
        /// 🔴 **判据原文（逐句亲读 `DF:DeckInfoPopup__CanImportDeck.c`）**：
        /// <code>
        /// if (deck.CustomGameModeEvent == null) return false;                      // :33-35  ← 头一句就返回
        /// // 然后：拿 InventoryManager 的拥有度 → 该 event 的要求件数 + 1 &lt;= 我有的件数（:52）
        /// //       再对 event 的每一个奖励/要求做 All(...)（:48-72）⇒ 全过才 true
        /// </code>
        /// 🔴 **`CardDeck.CustomGameModeEvent` 是什么**（`DF:CardDeck__get_CustomGameModeEvent.c` 亲读）：
        /// `LiveOpsManager.GetHandler&lt;GameModes&gt;().GetActiveEvent(deck.gameMode)` ——
        /// `deck.gameMode` 是 `Nullable&lt;PlayModes&gt;` @0x70（value @0x74，`dump.cs` 字段序坐实），
        /// 而 `GameModes.GetActiveEvent` 是「在配置表里筛出**该模式当下正在跑的活动**，`FirstOrDefault`」
        /// ⇒ **没有正在跑的活动时它是 null**。
        /// ⛔ **不许**拿 `DeckRules.Validate` 之类顶替 —— `ValidateDeck` 是 `Practice Deck` 那颗的判据
        /// （`ApplyControlStates` 第 ① 条），**不是这条**。
        ///
        /// 🔴🔴 **2026-10-18（第四轮 · 真机第三轮）就地订正（铁律 5）—— 原来这里写「我们恒 false ⇒ 这颗钮一直是灰的、
        /// 原版也如此」，【错】**。改判据与错因：
        /// <para>**实况（判据优先于静态推导，铁律 4）**：用户 2026-10-18 的原版参照图
        /// `C:\Users\qjh36\Desktop\warpforge参考图\选择卡组出现的界面参考.png` 与第三轮对比图
        /// `_tmp_view/shots/2026-10-18_卡组选择弹窗_第三轮/98_按钮区对比.png` 里，
        /// 原版的 `编辑卡组` 与 `练习` **同为橙金**（正常态、没变灰）。所以原版实况 = `CanImportDeck == true`。</para>
        /// <para>**错因**：把「**我们这个工程没有 LiveOps 系统**」当成了「**原版当时没有活动**」——
        /// 这两件事不是一回事。`CustomGameModeEvent` 读的是**服务端下发的活动配置**；原版实况里它是非空的
        /// （那款游戏的活动常驻），而我们离线复刻**根本没有这一层**。把运行环境的差异当成卡组属性
        /// ⇒ 第一道闸在我们的等价物里恒假 ⇒ 整颗钮恒灰（截图里那一格 `softDisabled = True`）。</para>
        /// <para>**改后的等价物 = `true`**，两道闸逐条归位（不是「编一个原版没有的判据」）：
        /// ① 活动配置：本地**没有这套系统**（≠「没有活动」）⇒ 不拿它当否定证据；
        /// ② 拥有度（`:39-72` 那一段）：本工程按用户口径**卡池全解锁**（项目边界「卡池/锻造厂/卡牌/头像全解锁」）
        ///    ⇒ 「件数够 + 每条要求都有」必然通过。
        /// ⇒ 合起来 = **原版实况那一档**。`deck == null` 仍返回 `false`（原版 `context.Deck` 恒非空，我们可能查不到）。</para>
        /// <para>**连带（如实记）**：state 1（Import）下那条「无法导入卡组」提示在本地**不再可达**（拥有度恒过）。
        /// 我们本来也没有 state 1 的调用点；`DeckInfoPopup.EditDeck` 的那道闸**保留原样**（判据链不变）。
        /// ⚠️ **灰化机制本身没被推翻**：`SoftDisable` 仍按原版无条件调（`DeckInfoControls__Initialize.c:79-83`），
        /// 只是它的实参现在恒为「不灰」—— 将来若真接了 LiveOps/拥有度，只需改这一个方法。</para></summary>
        public static bool CanImportDeck(RuleEngine.PlayerDeck deck)
        {
            // 判据（改后）：原版头一句 `CustomGameModeEvent == null ⇒ 0` 那道闸在我们的离线等价物里**不成立**
            // （我们没有 LiveOps，不是「没有活动」）；拥有度那道闸在「全解锁」下必然通过 ⇒ true。
            // 判据与错因的全文见上面那段订正（2026-10-18）。
            if (deck == null) return false;      // 原版 `context.Deck` 恒非空；我们查不到时保守取 false
            Debug.Log("[DeckInfo] `CanImportDeck` = **true**（2026-10-18 改判：原版实况里 `编辑卡组` 是橙金 —— "
                      + "见本方法注释的订正段。两道闸：活动配置本地没有这套系统（≠没有活动）· 拥有度在「全解锁」下必过）");
            return true;
        }


        /// <summary>原版「导入失败」提示的**唯一**拼装处（`DeckInfoPopup.EditDeck` 那条闸）。
        /// <para>官方模板 = `MenuDeck/CantImportDeck`：EN `Can't import deck. You don't have enough {0} cards.` /
        /// ZH `无法导入卡组。你没有足够的{0}张牌。`；`{0}` = **这副卡组督军的阵营名**
        /// （判据 = `d:/2/tools/decomp_full/DeckInfoPopup__EditDeck.c`：
        /// `s = string.Format(GetTranslation("MenuDeck/CantImportDeck"), GameStaticData.CardArmyToString(deck.Warlord.Army))`）
        /// ⇒ **不是数量、不是卡名、不是理由**。</para>
        /// <para>⚠️ 原版 `Warlord` 恒非空；我们这一侧 `CurWarlord` 可能查不到（卡表里没有那张 id）
        /// ⇒ 传空串、由调用点 `Debug.LogWarning` 出声（不静默）。</para></summary>
        public static string CantImportDeckMessage(RuleEngine.CardDef warlord)
        {
            string army = warlord != null ? CardText.Faction(warlord.Faction) : "";
            return string.Format(Loc.T("MenuDeck/CantImportDeck"), army);
        }

        /// <summary>这扇窗看的是哪一副（`CollectionData` 的下标）。</summary>
        public int DeckIndex;

        // ============================================================ 🆕 2026-10-17（T24）：外部送进来的那一副
        // 原版 `DeckInfoPopup` 收的是 `DeckInfoContext.Deck`（一个 `CardDeck`）—— **预组卡组与自建卡组是同一个类型**，
        // 所以 `DeckSelectionPopup` 点行开出来的那扇窗，对两页两种卡组走的是**同一条**路
        // （判据 = `decomp_full/DeckSelectionPopup__UpdateInfo.c`：`DeckInfoContext(deck, deckInfoMode, selectButton, …)`
        // → `WindowsManager.OpenWindow(Deck info Popup, context)`）。
        // 🔴 我们这一侧「自建卡组」是 `CollectionData` 的**下标**、预组**不在库里** ⇒ 多出一对字段把那一副直接带进来。
        // ⛔ 别把它与 `DeckIndex` 混用：**两者只活一个**（`OverrideDeck != null` ⇒ 不读下标；那一支 `DeckIndex` 恒 −1）。

        /// <summary>非空 = 本窗展示的是**【外面送进来的那一副】**（选卡组弹窗点行开出来的；可能是预组卡组）。
        /// 空 = 老口径：`CollectionData` 的第 `DeckIndex` 套（收藏窗 / 练习窗 / 自检那条路）。</summary>
        public RuleEngine.PlayerDeck OverrideDeck;
        /// <summary>与 <see cref="OverrideDeck"/> 配套的显示信息（格子那一套：名 / 督军 / 阵营 / 张数 / 卡背 / 模式）。
        /// ⚠️ 只在 `OverrideDeck != null` 时被读。</summary>
        public CollectionData.DeckInfo OverrideInfo;
        /// <summary>🆕 **原版 `context.SelectButton` 的动作**（那颗钮的 onClick）。非空 ⇒ `Select Deck` 点了走它
        /// （选卡组弹窗传进来的 = 「关选卡组窗 + 回调」）；空 ⇒ 老口径 `CollectionData.Select(DeckIndex)`（收藏窗 / 自检）。
        /// 原版的形参是 `Action&lt;GameObject&gt;`（`DeckInfoControls__OnSelect` 把**钮自己的 GameObject** 传进去），
        /// 而我们这两个动作**都不看那个参数** ⇒ 收成无参 `Action`。</summary>
        public System.Action OnSelectDeck;

        /// <summary>本窗展示的卡组（`OverrideDeck` 优先，否则 `CollectionData` 第 `DeckIndex` 套）。</summary>
        public RuleEngine.PlayerDeck CurDeck
        {
            get { return OverrideDeck != null ? OverrideDeck : CollectionData.Raw(DeckIndex); }
        }
        /// <summary>本窗展示的显示信息（同 <see cref="CurDeck"/> 的取法）。</summary>
        public CollectionData.DeckInfo CurInfo
        {
            get { return OverrideDeck != null ? OverrideInfo : CollectionData.DeckAt(DeckIndex); }
        }
        /// <summary>本窗展示的督军卡（`WarlordId` → `CardDef`；查不到给 null）。🔴 异画督军（`#HB_SW1`）也要认 —— 本地 7 张异画**全是督军**（账 `HUD:92`/`HUD:93`）。</summary>
        public RuleEngine.CardDef CurWarlord
        {
            get
            {
                string id = CurInfo.WarlordId;
                return string.IsNullOrEmpty(id) ? null : CardDatabase.ResolveDeckEntry(id, CollectionData.Card);
            }
        }

        /// <summary>🆕 2026-10-04（§三第29条 A65④）：**原版 `Initialize` 末尾那三条「接线层」** —— 唯一实现。
        /// 逐条判据与偏移怎么对上节点名的，见文件头那张表 + 上面那四个字段的注释。**出厂在建窗末尾调一次。**
        ///
        /// 🔴 **它是「接线」不是「显隐」**：显隐（哪一颗露不露）在 `ApplyStateVisibility()` 那一份里；这里只管
        /// 「点了该不该生效」与两个**状态位**。三者互不覆盖 ⇒ ⛔ 别把其中一条挪进另一份实现里。
        ///
        /// 🔴 **`interactable = false` 我们怎么落地**：原版那颗钮是 UGUI `Selectable`，
        /// 置假之后 `OnPointerClick` **头一句就返回**（`Selectable.OnPointerClick`：
        /// `if (!IsActive() || !IsInteractable()) return;`）⇒ 语义 = **点了什么都不发生**（而且是灰的）。
        /// ✅ **2026-10-05（A65②）两条都落地了**：**变灰**走 `WindowButton.Interactable` / `SetSoftDisabled`
        /// （原版同一个机制：`EverguildButton.DoStateTransition(Disabled)` → 材质换 `Everguild/UI/Greyscale`，
        /// 判据见 `Shell/WindowButton.cs` 的 `WindowButton` 头部（⚠️ 2026-10-19 订正：原写 `Shell/PromptPopup.cs`））；**挡派发**由 `WindowButton.Click()` 做
        /// （仍然出声）。`Blocked()` 那一层**保留**（同一份布尔、同一处算出来的 —— 不是第二份判据）。</summary>
        public void ApplyControlStates()
        {
            var deck = CurDeck;      // 🆕 T24：预组那一支从 `OverrideDeck` 来（见 `CurDeck`）

            // ① `Practice Deck`：原版 `:201-207`
            //    `uVar4 = DeckUtility__ValidateDeck(context.Deck, local_res10 /*out err*/, **1** /*validateOwnership*/, 0);`
            //    `set_interactable(practiceButton, uVar4);`
            // 🔴 判据**只此一份**：`RuleEngine.DeckRules.Validate`（遭遇窗那条链也走它 —— 两处写同一条规则 = 迟早不一致）。
            //    ⚠️ 两处如实差别：原版那次还查 `ValidateDeckOwnership`（「这些卡我有没有」）——
            //    **我们没有拥有度系统**（同 `IsPlayerDeck` 那条老账）⇒ 这一半做不了，出声。
            int mode = deck != null ? deck.GameMode : 0;
            bool skirmish = mode == (int)GameMode.Skirmish;
            PracticeDeckInteractable = deck != null
                && DeckRules.Validate(deck, CollectionData.Card, skirmish) == DeckError.None;
            if (!PracticeDeckInteractable)
                Debug.Log("[DeckInfo] `Practice Deck` 置成 **不可点**（原版 `interactable = DeckUtility.ValidateDeck(deck, …)`）："
                          // 🔴 **2026-10-18（A985①）**：`DeckRules.Describe` 只出**词条键** ⇒ 这里必须过
                          //   `Loc.T` 才印得出人话（先例 = `DeckRuntime.DeckErrorText`）。⛔ 别学它印键名。
                          + (deck == null ? "这一格没有卡组"
                                          : Loc.T(DeckRules.Describe(DeckRules.Validate(deck, CollectionData.Card, skirmish))))
                          + " ⇒ 点了不生效 + **变灰**（两半都接了：`WindowButton.Interactable`，见下面第 ④ 段的说明）");

            // ② `Switch Deck Info`：原版 `:210-211` —— `Toggle.SetIsOnWithoutNotify(true)`。
            //    **不带通知** ⇒ 不切抽屉（`SetContent` 那两句摆的才是出厂那两个抽屉的状态，见本文件 `Build`）。
            //    ⚠️ 那条回调（`onValueChanged` → `DeckInfoPopup.ToggleDrawers(bool)`）走的是 `SwitchDrawer()`；
            //    `isOn` 与「哪一面在前」的对应关系本地判据不足 ⇒ 我们只记录这个状态位（见 `DrawerToggleIsOn`）。
            DrawerToggleIsOn = true;

            // ③ 两颗圆钮：原版 `:229-243` —— `AssetLocator.GetAssets<CardDeck>(...)` 的 **count** 是判据
            //    （我们这一侧的同一件事 = `CollectionData.DeckCount()`）
            int n = CollectionData.DeckCount();
            DeleteInteractable = n > 1;                     // 原版 `set_interactable(deleteButton,    **1 < iVar1**)`
            DuplicateInteractable = n < MaxCustomDecks;     // 原版 `set_interactable(duplicateButton, **iVar1 < 上限**)`

            // ④ 🆕 **A65②：`Edit Deck` 那颗的 `SoftDisable`** —— 原版 `:79-83`（**无 state 守卫**）：
            //    `cVar3 = CanImportDeck(popup, context.Deck);  EverguildButton__SoftDisable(editButton, cVar3 == '\0');`
            //    🔴 语义 = **只变灰、不改 `interactable`** ⇒ **灰着也照样点得动**（判据见 `CanImportDeck` 的注释）。
            //    ⚠️ **2026-10-18 改判后**：`CanImportDeck` 恒 `true`（原版实况里这颗是橙金）⇒ 这一句**仍照原版调**，
            //       只是实参恒为 `false`（不灰）。机制与调用点不变，⛔ 别把这一句删掉 —— 将来接了 LiveOps 还要靠它。
            //    ⚠️ 前提：那颗钮的 `colorTintGreyOnDisable`（`EverguildButton` 的 `0x17A`）= **1**（真包实读）
            //       —— 不为真时原版这一段**什么都不做**，那就成了「照抄一个不生效的调用」，所以这一条必须核。
            bool canImport = CanImportDeck(deck);
            SetSoftDisabled("Btn:Edit Deck", !canImport);

            // ⑤ 🆕 **A65② 顺手补齐**：①③ 那三颗的 `interactable` **落到按钮自己身上**（原来只在 `Blocked` 里挡动作）。
            //    判据：原版这三颗的 `colorTintGreyOnDisable` **也全是 1**（真包实读 MB：
            //    `practiceButton 6400377646024133032` / `deleteButton -4569730492560078424` /
            //    `duplicateButton 3454378354448042408`）⇒ 原版在它们不可交互时**同样会画成灰的**。
            SetInteractable("Btn:Practice Deck", PracticeDeckInteractable);
            SetInteractable("Opt:Delete", DeleteInteractable);
            SetInteractable("Opt:Duplicate", DuplicateInteractable);

            // ⑥ 🆕 **2026-10-05（A85）：变灰是「换材质」⇒ 换完把这 8 颗钮的显式队列补回去。**
            //    判据链（三段都可查）：
            //      ① `WindowButton.Interactable` 的 setter 与 `SetSoftDisabled` **都走 `RefreshGray()`**
            //         （`Shell/WindowButton.cs`；⚠️ 2026-10-19 订正：原写 `Shell/PromptPopup.cs`），而它换材质用的是 `ImageQuad.SetMaterial`；
            //      ② 它建的是 `new Material(sh)` ⇒ 队列退回 **shader 自带的那一个**，而
            //         `Everguild/UI/Greyscale` 的 SubShader 标签是 `QUEUE: Transparent` = **3000**
            //         （`工具/dump_shader.py "Everguild/UI/Greyscale"` 实读，2026-10-05）；
            //      ③ 本窗红底 `UI_Deck_Information_Back` 在 **`QDIBg = 3121`**、这几颗钮在 **`QDIRow = 3124`**
            //         （2026-10-18 拆档前的旧号是 `QDI 3120` / `QDIRow 3121`，相对次序不变）
            //         ⇒ 不补这一句，变灰那几颗会**掉到红底之下** = 画面上「按钮没了」，
            //         而 `WindowButton.AuditGrayLook` 只核 **shader 名** ⇒ **照样全绿**（弱断言分不出两种状态）。
            //    ⚠️ **与 `Shell/MissionsTab.cs` 那 6 颗（`q.SetRenderQueue(RewardsWindow.QContent)` 那一处）是同一做法**，但那一处的注释写着「通用修法 = 让
            //       `SetMaterial` 保留 `renderQueue`」—— A85 **已经落到通用那一层了**；这一句留作**第二道**：
            //       通用修法保的是**相对值**（调用前那一份），这一句钉的是**绝对值**（这些钮本来就该在的档）。
            //    🔴 **必须在状态翻转【之后】调** —— `RefreshGray` 是同步换材质的，写在建窗那一段等于写进旧材质
            //       （正是 `MissionsTab` 那处能生效、而「建完再统一扫一遍」不能生效的原因）。
            ReassertButtonQueues();

            Debug.Log("[DeckInfo] 接线层（原版 `DeckInfoControls.Initialize` 末尾那三条 + A65② 的 `SoftDisable`）："
                      + "`Practice Deck` 可点 = " + PracticeDeckInteractable
                      + " · `Delete` 可点 = " + DeleteInteractable + "（卡组数 " + n + " > 1）"
                      + " · `Duplicate` 可点 = " + DuplicateInteractable + "（卡组数 " + n + " < 上限 " + MaxCustomDecks + "）"
                      + " · `Switch Deck Info` 的 `isOn` = " + DrawerToggleIsOn + "（`SetIsOnWithoutNotify(true)`）"
                      + " · `Edit Deck` 的 `softDisabled` = " + (!canImport)
                      + "（`!CanImportDeck(deck)`，判据见 `CanImportDeck` —— "
                      + (canImport ? "**不灰**：2026-10-18 按原版实况改判（原版参照图里这颗是橙金）"
                                   : "**灰着也点得动**：`SoftDisable` 不改 `interactable`") + "）");

            // ⑦ 🆕 **2026-10-18（第六轮真机）**：把「三颗大钮的命中区矩形 + 队列」与「吸收层那一档」一起打出来。
            //    放在**这一步**（而不是 `Build()` 里）是因为它是**最后**一个动队列的地方（上面第 ⑥ 段的
            //    `ReassertButtonQueues()` 刚把绝对档钉回去）⇒ 打出来的就是**玩家真点那一刻**生效的值。
            LogHitGeometry();
        }

        /// <summary>🆕 **2026-10-18（第六轮真机）：`Buttons` 那三颗大钮的命中区 / 队列一览**（一行）。
        ///
        /// <para>🔴 **为什么要有这个口**：真机上点「编辑卡组」时，`_tmp_view/click_log.txt` 只报
        /// 「命中 `AbsorbHit` … 队列 3128」——**光看那一行分不出两种情况**：
        /// ① 按钮命中区**被吸收层压住**（真缺陷）② **那一点本来就不在按钮的矩形里**（点偏了）。
        /// 这两种在点击记录里长得一模一样（都是「命中 AbsorbHit」），而修法**完全相反**。</para>
        ///
        /// <para>⇒ 每次应用状态（建窗 + 之后任何一次改 `State` 再 apply）都打一行，把三件事摆在一起：
        /// **按钮命中区矩形 / 它的渲染队列 / 吸收层队列**，最后给一句「在之上 / 不在之上」的判词。</para>
        ///
        /// <para>📌 **量法与 `PointerLayer.HitBoxPx` 同源**：上面 `MenuDraw.QuadRectPx`（设计 px · 左上原点 ·
        /// y **向下**）—— 与点击记录里的「画布」是**同一帧同一向**，可以直接拿点击记录里的坐标来对。
        /// ⚠️ 它读的是 `q.WorldW/WorldH`（**不含父链缩放**）⇒ 小屏缩放开关打开时（`M ≠ 1`）这里打的是
        /// **设计帧**的矩形，而指针那一帧 = 设计 px × M（`PointerLayer.HitBoxPx` 的 A167 那一段）。
        /// 本行是**给人看的诊断**，出厂态（`M == 1`）两者逐位相同；⛔ 别拿它当缩放态的判据。</para>
        ///
        /// <para>⚠️ **命中区 == 视觉底**是这几颗钮的**原版语义**（`m_RaycastPadding = (0,0,0,0)`，
        /// 见 `MenuDraw.Hit` 的判据段）⇒ 两者一旦量出不一致，本行会**当场点名**（那才是「看着在钮上、点不动」）。</para></summary>
        void LogHitGeometry()
        {
            string[] keys = { "Btn:Practice Deck", "Btn:Default Deck", "Btn:Edit Deck", "Btn:Select Deck" };
            string[] names = { "练习", "默认卡组", "编辑", "选择" };
            var sb = new System.Text.StringBuilder("[DeckInfo] 按钮命中区：");
            int hitQ = int.MinValue;
            bool anyHit = false, mismatch = false;
            for (int i = 0; i < keys.Length; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(names[i]).Append('=');
                List<GameObject> parts;
                if (!_parts.TryGetValue(keys[i], out parts) || parts.Count == 0)
                { sb.Append("（**没建**）"); continue; }

                // 命中区 = 那颗 `Btn_*` 节点（`Track` 里排最后）—— 认它的判据是**挂了 `WindowButton`**
                Transform hitNode = null;
                for (int k = parts.Count - 1; k >= 0 && hitNode == null; k--)
                    if (parts[k] != null && parts[k].GetComponent<WindowButton>() != null)
                        hitNode = parts[k].transform;
                ImageQuad hq = null;
                if (hitNode != null)
                {
                    // ⚠️ 用 `true`：藏起来的那颗（`Select Deck`）也要能量到 —— 它正是「露出来才生效」的那种
                    var qs = hitNode.GetComponentsInChildren<ImageQuad>(true);
                    for (int k = 0; k < qs.Length; k++) if (qs[k] != null && qs[k].name == "Hit") { hq = qs[k]; break; }
                }
                if (hq == null)
                {
                    sb.Append("🔴 **没有命中 quad**（`PointerLayer` 只认 `ImageQuad` ⇒ 这颗真鼠标点不动）");
                    mismatch = true;
                    continue;
                }
                var r = MenuDraw.QuadRectPx(hq);
                sb.Append('(').Append(r.x1.ToString("F2")).Append("..").Append(r.x2.ToString("F2"))
                  .Append(", ").Append(r.y1.ToString("F2")).Append("..").Append(r.y2.ToString("F2")).Append(')')
                  .Append(" q=").Append(hq.RenderQueue);
                if (hitNode != null && !hitNode.gameObject.activeSelf) sb.Append("（藏着）");
                if (anyHit && hq.RenderQueue != hitQ) sb.Append("⚠三颗不同档");
                hitQ = hq.RenderQueue; anyHit = true;

                // 视觉底（`Bg *`）与命中区必须**同一块** —— 不一致就是 A1814/A167 那一族（看着在钮上、点不动）
                var bg = parts[0] != null ? parts[0].GetComponent<ImageQuad>() : null;
                if (bg != null)
                {
                    var b = MenuDraw.QuadRectPx(bg);
                    if (Mathf.Abs(b.x1 - r.x1) > 0.5f || Mathf.Abs(b.y1 - r.y1) > 0.5f
                        || Mathf.Abs(b.x2 - r.x2) > 0.5f || Mathf.Abs(b.y2 - r.y2) > 0.5f)
                    {
                        sb.Append(" 🔴 视觉底=(").Append(b.x1.ToString("F2")).Append("..").Append(b.x2.ToString("F2"))
                          .Append(", ").Append(b.y1.ToString("F2")).Append("..").Append(b.y2.ToString("F2"))
                          .Append(") **与命中区不一致**");
                        mismatch = true;
                    }
                }
            }

            // 吸收层：`MenuDraw.Absorb(root, "AbsorbHit", …)` 建在窗根下（见 `Build()` 第 2 段）
            var ab = transform.Find("AbsorbHit");
            ImageQuad aq = null;
            if (ab != null)
            {
                var aqs = ab.GetComponentsInChildren<ImageQuad>(true);
                if (aqs.Length > 0) aq = aqs[0];
            }
            int absorbQ = aq != null ? aq.RenderQueue : int.MinValue;
            if (aq != null)
            {
                var ar = MenuDraw.QuadRectPx(aq);
                sb.Append(" · 吸收层=(").Append(ar.x1.ToString("F2")).Append("..").Append(ar.x2.ToString("F2"))
                  .Append(", ").Append(ar.y1.ToString("F2")).Append("..").Append(ar.y2.ToString("F2"))
                  .Append(") q=").Append(absorbQ);
            }
            else sb.Append(" · 吸收层=**没有**（这一扇窗不吸收空白处 —— 与原版不符，出声）");

            if (anyHit)
                sb.Append(hitQ > absorbQ
                    ? " ⇒ **按钮区在吸收层之上（点得到）**"
                    : " ⇒ 🔴 **按钮区【不高于】吸收层 ⇒ 真鼠标点不到**（改 `QDIHit` 或吸收层档，见 `MenuDraw.Absorb`）");
            if (mismatch) sb.Append(" —— 本行有 🔴 ⇒ **别急着怪点击记录**，先修上面点名的那一处");
            Debug.Log(sb.ToString());
        }

        /// <summary>按建窗时登记的名字取那颗 `WindowButton`（🔴 没建出来/名字拼错 ⇒ **出声**，别静默）。</summary>
        WindowButton WbOf(string key)
        {
            WindowButton wb;
            if (_wbs.TryGetValue(key, out wb) && wb != null) return wb;
            Debug.LogWarning("[DeckInfo] 没登记过这颗钮：「" + key + "」⇒ 它的灰/可点状态**没落地**（不许静默）");
            return null;
        }

        void SetSoftDisabled(string key, bool on)
        { var wb = WbOf(key); if (wb != null) wb.SetSoftDisabled(on); }

        void SetInteractable(string key, bool on)
        { var wb = WbOf(key); if (wb != null) wb.Interactable = on; }

        /// <summary>🆕 **2026-10-05（A85）**：把登记过的 8 颗钮的**显式渲染队列**重新钉一遍 ——
        /// 变灰（`RefreshGray`）是**换材质**，换完新材质只剩 shader 自带的 `Transparent(3000)`
        /// ⇒ 本来在 `QDIRow`/`QDIHit` 的那几张会掉到红底（`QDI`）之下。调用点与判据链 → `ApplyControlStates` 第 ⑥ 段。
        /// <para>两层件各按它建窗时的档：**可见那一张**（`WindowButton.target` = `Bg …` / `Face …`）在 `QDIRow`、
        /// **命中区那一张**（按钮自己的子 quad `Hit`）在 `QDIHit` —— 与 `Build()` 里建它们时给的是**同一对常量**。
        /// ⚠️ 这个「`target` + 子树」的分组 = `WindowButton.GrayTargets()`（`Shell/WindowButton.cs`）的**前两组那一套**（⚠️ 2026-10-19 订正：原写 `PromptPopup.GrayTargets()` —— 该方法是 `WindowButton` 的、不在 `PromptPopup` 类里）
        /// （变灰会同时换这两张）
        /// ⇒ 两张都得钉，否则「可见的补回来了、命中区还掉着」（命中区全透明，肉眼与截图都看不出来）。
        /// ⚠️ **2026-10-13 更正（铁律 5）**：本行原来写「**与** `PromptPopup.GrayTargets()` **是同一套**」——
        /// **措辞不成立**：`GrayTargets()` 现读是**四组去重**（`_nine` + `target` + 本钮子树 + `TintOn` 那几颗；
        /// 出处 `Shell/WindowButton.cs`，第三组 `A1719` 加、第四组 `A1725` 加）。
        /// ✅ **但本窗这段不用跟着加组**：本窗这 8 颗钮的可见底走 `Img`（**单张 quad**、无 `_nine`）
        /// 且**没有一处调 `TintOn`** ⇒ 对本窗来说**这两组就是全部**，`ReassertButtonQueues()` 一个字没改。
        /// ⛔ 将来谁在本窗给某颗钮加了 `_nine` / `TintOn`，这里**要一起补**（否则那几组会掉到红底之下）。</para></summary>
        void ReassertButtonQueues()
        {
            foreach (var kv in _wbs)
            {
                var wb = kv.Value;
                if (wb == null) continue;
                // 🔴 **2026-10-18 拆档**：钉回**这颗钮自己的那一档**（建窗时记在 `_wbTargetQ` 里），
                //   不再硬写 `QDIRow` —— 五颗圆钮的 `Face` 现在在 `QDIRowArt`（见 `_wbTargetQ` 的 doc）。
                int tq;
                if (!_wbTargetQ.TryGetValue(kv.Key, out tq)) tq = QDIRow;
                if (wb.target != null) wb.target.SetRenderQueue(Q(tq));
                foreach (var q in wb.GetComponentsInChildren<ImageQuad>(true))
                    if (q != null && q != wb.target) q.SetRenderQueue(Q(QDIHit));
            }
        }

        /// <summary>`Selectable.interactable == false` 的等价物（**第二道**）：**动作照进来，但立刻返回**。
        /// 返回 true = 这一下**不该生效**（调用方 `return`）。
        /// 🔴 **2026-10-05（A65②）起，第一道闸在 `WindowButton.Click()`**（`Interactable == false` 时
        /// 连派发都没有，原版 `Selectable.OnPointerClick` 头一句就是那个语义）⇒ 这一段**正常不再被走到**；
        /// **留着**是因为它花的是**同一份布尔**（`PracticeDeckInteractable` 等，`ApplyControlStates` 里算一次），
        /// 不是第二份判据 —— 而 `WindowButton` 那一层万一被别处改成可交互，这里仍然挡得住 + 出声。</summary>
        bool Blocked(string key, bool interactable)
        {
            if (interactable) return false;
            Debug.LogWarning("[DeckInfo] `" + key + "` **点了不生效** —— 原版这颗钮是 `interactable = false`"
                             + "（判据 → `ApplyControlStates` 的注释）：那颗钮既不吃点击、又是灰的。"
                             + "两半都接了（`WindowButton.Interactable` 变灰 + 挡派发）；"
                             + "走到这一行说明第一道闸没拦住，**出声**（不许静默）。");
            return true;
        }

        /// <summary>画出来的卡行数（自检用）。</summary>
        public readonly List<Transform> Rows = new List<Transform>();
        /// <summary>三个大钮的点击区（自检按名字找）。</summary>
        public Transform Btn(string n) { return Find(transform, "Buttons/Btn_" + n); }
        /// <summary>五个圆钮的点击区。</summary>
        public Transform Opt(string n) { return Find(transform, "Deck Options/Opt_" + n); }

        static Transform Find(Transform root, string path)
        {
            if (root == null) return null;
            var parts = path.Split('/');
            var t = root;
            foreach (var p in parts)
            {
                t = t.Find(p);
                if (t == null) return null;
            }
            return t;
        }

        /// <summary>开一扇。`state` = 原版 `context.state`（决定 8 颗钮的显隐，见 `DeckInfoState`）；
        /// `selectButtonProvided` = 原版 `context.SelectButton != null`（**原版 6 个老调用点全传 null**；
        /// 🔴 T24 起多了第 7 个构造点 `DeckSelectionPopup.UpdateInfo`，它传非空 —— 走下面的 `CreateForPicked`）；
        /// 🆕 `selectButtonText` = 原版 `context.SelectButton.Text`（`Select Deck` 那颗钮的文案**从它抄过来**，
        /// `:216-224`；给了 `selectButtonProvided = false` 时它没有意义）。</summary>
        public static DeckInfoPopup Create(WindowsManager mgr, int deckIndex,
                                           DeckInfoState state = DeckInfoState.Edit,
                                           bool selectButtonProvided = false,
                                           string selectButtonText = null)
        {
            var go = new GameObject("Deck info Popup");
            var win = go.AddComponent<DeckInfoPopup>();
            win.type = WindowType.Popup;                 // 实证 type=1
            win.placement = WindowsPlacement.Popup;      // 实证 windowsPlacement=15
            win.closeOnEsc = true;                       // 实证 closeOnESC=1
            win.extraScaleSmallScreen = 1f;
            win.DeckIndex = deckIndex;
            win.State = state;
            win.SelectButtonProvided = selectButtonProvided;
            win.SelectButtonText = selectButtonText;
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        public override void Open() { Build(); }

        // ============================================================ 🆕 2026-10-17（T24）：选卡组弹窗点行开的那一扇
        /// <summary>开一扇**由调用方送数据**的（`DeckSelectionPopup.UpdateInfo` 用；判据 →
        /// `decomp_full/DeckSelectionPopup__UpdateInfo.c` 逐句）。
        ///
        /// <para>原版那一下建的是
        /// `DeckInfoContext(deck = 点中的那一副, state = deckInfoMode,
        /// selectButton = 非空（文案 = `selectString`, 动作 = 关选卡组窗 + 回调）,
        /// checkOwnership = state != 3, editButtonAction = null)`
        /// → `WindowsManager.OpenWindow(Deck info Popup, context)`。</para>
        ///
        /// <para>两种卡组走同一条：**自建卡组**传 `deck = null` + 库下标（老口径的 `DeckIndex` 那一路）；
        /// **预组卡组**传一份现造的 `PlayerDeck`（它不在 `CollectionData` 里），此时 `DeckIndex = −1`。
        /// 两个分支的 `State` / `SelectButton` / `CheckOwnership` 规则**逐位相同**。</para>
        ///
        /// <para>🔴 **队列基档 = `QDIOver`(3130)**：本窗会开在选卡组弹窗（3124–3129）之上，不抬档会被它整块盖死
        /// —— 判据与撞档说明 → `QDIOver` 那段注释。</para>
        ///
        /// <para>⚠️ `isPlayerDeck` = 原版 `InventoryManager.HasItem(context.Deck)`（`DeckInfoPopup__Open.c:43-48`）：
        /// 自建 = true；预组 = **false**（它不在玩家库存里）⇒ `Share`/`Delete`/`Duplicate`/`Practice` 全按判据藏。</para></summary>
        public static DeckInfoPopup CreateForPicked(WindowsManager mgr, int deckIndex,
                                                    RuleEngine.PlayerDeck deck, CollectionData.DeckInfo info,
                                                    DeckInfoState state, bool isPlayerDeck,
                                                    string selectButtonText, System.Action onSelect)
        {
            var go = new GameObject("Deck info Popup");
            var win = go.AddComponent<DeckInfoPopup>();
            win.type = WindowType.Popup;                 // 实证 type=1
            win.placement = WindowsPlacement.Popup;      // 实证 windowsPlacement=15
            win.closeOnEsc = true;                       // 实证 closeOnESC=1
            win.extraScaleSmallScreen = 1f;
            win.DeckIndex = deck != null ? -1 : deckIndex;
            if (deck != null) { win.OverrideDeck = deck; win.OverrideInfo = info; }
            win.State = state;
            win.IsPlayerDeck = isPlayerDeck;
            win.SelectButtonProvided = onSelect != null || !string.IsNullOrEmpty(selectButtonText);   // 原版 = `context.SelectButton != null`：选卡组窗（T24）传非空 ⇒ 露；聊天 `DeckShare` 传 null ⇒ 藏（P2-1）
            win.SelectButtonText = selectButtonText;
            win.OnSelectDeck = onSelect;
            // 原版 `UpdateInfo`：`CheckOwnership = (state != 3)`（= `DeckInfoContext` 构造函数那条 `param_3 != 3`）。
            win.CheckOwnership = (int)state != 3;
            win.QBase = QDIOver;
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        void Build()
        {
            var root = transform;
            for (int i = root.childCount - 1; i >= 0; i--) RewardsWindow.DestroySafe(root.GetChild(i).gameObject);
            Rows.Clear();
            _parts.Clear();          // 🆕 A31：重建 ⇒ 旧的「哪几颗钮」记录一并作废（别留着指已销毁的节点）
            _wbs.Clear();            // 🆕 A65②：同上（这两个表必须同生共死，见 `_wbs` 的注释）
            _wbTargetQ.Clear();      // 🆕 2026-10-18：拆档配套表（见 `_wbTargetQ` 的注释）
            _btnBasePos.Clear();     // 🆕 2026-10-18：底部三颗钮的基线（见 `_btnBasePos` 的注释）

            var info = CurInfo;      // 🆕 T24：预组那一支从 `OverrideInfo` 来（见 `CurInfo`）

            // 1) 压暗整屏（原版 rect **超画幅** 4574.60×2572.36 · 中心 (960,540) ⇒ 尺寸照抄；
            //    🔴 **2026-10-18（P1 §2·2）**：原来写死 1920×1080，超宽屏两侧露边 —— 判据 → `ShadeL` 的 doc）
            Solid(root, root, 960f, 540f, ShadeW, ShadeH, ShadeColor, QDI, "Menu Dark Background");
            // 🔴 **2026-10-05（A81）**：压暗层的**点击区**（「点窗外关窗」）—— **原来漏了**（本窗只建了压暗层）。
            //   判据：原版这一层不是独立节点，而是压在 `Menu Dark Background` **自身节点**上的
            //   `BackgroundCloseButton`；挂/摘在窗口类自己身上（`DeckInfoPopup__Open.c:135-146` 挂 ·
            //   `OnDisable.c:32-42` 摘 —— 预制体里 `window` 的 pid 恒 0、`onClick` 持久调用表全空）。
            //   档 = **压暗层自己那一档 `QDI`(3120)**，**严格低于**本窗内容命中区档 `QDIHit`(3129)
            //   （同档时谁吃到命中退化成枚举顺序 ⇒ 症状是「点不动的钮看着像正常工作」）。
            //   ⚠️ 它与 **`本文件`** 那颗 `CloseHit` **不是一件事**：那是**带按钮脸的关窗钮**，两颗都要有。
            //      （`:847` 是 **2026-10-07（波 4 件① A126）**实读订正的行号 —— 这里与上面 `ShadeHit`
            //       那处原来都引旧号 `701`，那颗节点已被推下去过两次。）
            //   出处 → `资料/待办判据_阶段二与联机.md` §A81 · 公共件规矩 → `MenuDraw.ShadeHit` 的注释。
            MenuDraw.ShadeHit(root, ShadeRect, Q(QDI), Q(QDIHit), () => Close(), "BackgroundHit");

            // 2) 红底（Sliced）
            // 🔴 **2026-10-18 拆档**：原来这一层与压暗层 / `Info Panel` **同为 `QDI`(3120)** ⇒ 排序不稳
            //   （判据 → 顶部那段「一档一层」）。现落到 `QDIBg`(3121) —— **它是不透明底**（`#0C..` 系，
            //   采样 α254），必须**严格高于压暗层、低于立绘**。
            Nine(root, root, "UI_Deck_Information_Back", RedBorder, RedTexW, RedTexH,
                 RedL, RedT, RedR, RedB, QDIBg, "Generic Window Red Background Big");
            // 🆕 **2026-10-06（A94）：红底那块面板吸收点击**。判据 = 原版 prefab
            //   `Deck info Popup > Generic Window Red Background Big` 那颗 `Image` 的
            //   **`m_RaycastTarget = 1`**（2026-10-06 `rayscan` 实读）—— 射线打到它自己、
            //   父链上没有点击处理器（关窗那颗 `BackgroundCloseButton` 挂在压暗层上）⇒ 原版**什么都不做**。
            //   ⚠️ 本窗是调度台点名的那一例（**改前**）：**压暗底 / 红底 / `Info Panel` 全在 `QDI`(3120)**，
            //   而「点窗外关窗」也传 `QDI` ⇒ 压低档时赢家退化成枚举顺序；吸收层因此**不能**沿用
            //   面板那一档，必须由公共件算（`qContentMin − 1`）。红底盖住了 `Info Panel` ⇒ 一块就够。
            MenuDraw.Absorb(root, "AbsorbHit", new PxRect(RedL, RedT, RedR, RedB), Q(QDI), Q(QDIHit));

            // 3) 督军立绘（原版 sprite=0 运行时喂）
            // 🔴 **2026-10-18（用户报「战将立绘残缺」· 就地改对）**：原版这一格喂的是
            //   **`UI_Deck_Warlord_<督军名>`**（2048² 方形立绘族，`bundle_uiwarlords_assets_all`）——
            //   正好对上这里 **1108×1108 方形**、`m_PreserveAspect=0` 的画框；而卡面插图是 671×1024 竖构图，
            //   拉进方形框会**变形、只露中间一块**。⇒ 取 `CardArt.DeckHero`（同一套取法/兜底，
            //   见 `CardArt.DeckHero` 的 doc；快照之后新增的 16 位督军没有这张图 ⇒ 退回卡面插图并按非方形图等比内接）。
            var wl = CurWarlord;     // 🆕 T24：预组那一支 = `OverrideInfo.WarlordId` 查出来的督军
            var wlTex = wl != null ? CardArt.DeckHero(wl.Id) : null;
            if (wlTex != null)
            {
                // 🔴 **2026-10-07（波 4 件① A142①）：`keepAspect` 改回原版语义 = 【拉伸】。**
                //   判据 = 原版 prefab 那颗 `Image` 的 **`m_PreserveAspect = 0`**（+ `m_Type = 0` Simple ·
                //   rect 1108²）—— 出处 `bundle_menus_assets_all/MonoBehaviour/`
                //   `MonoBehaviour_-7131536541767857752.json`（`m_GameObject` 指回
                //   `GameObject/Warlord Image_-6735770576364533336.json`）。
                //   原来是 `true` ⇒ `Img` 会**内接留边**（按贴图自己的宽高比缩），只在图是方的时等价。
                //   ✅ **督军的图不是方的（2026-10-07 实测）**：`Assets/CardPresentation/Resources/Art/cards/` 下
                //      全库 **1153** 张 `art_*.png` 逐张读 PNG 头量过 = **668 张 671×1024** ·
                //      **483 张 1024×1024** · 1 张 670×1024 · 1 张 512×512；
                //      而**督军那一族落在 671×1024 那一档（非方）** ——
                //      57 张 `subtype == "Warlord"` 的卡里 **56 张的 `art_<id>.png` 就是 671×1024**（逐张读 PNG 头量过），
                //      唯一的例外 `GOF_Da_Bigger_Dey_Iz_Mozrog_s_Talent` 是 1024²（**那张是天赋卡、不是督军**，
                //      方形 ⇒ 两种取值本来就等价）；103 副预组里 **96 副有 `heroId`，96/96 全是 671×1024**
                //      （另 7 副 `heroId` 为空 ⇒ 不画这一层）。
                //      ⇒ `true` 时贴进 1108² 会左右各留 ≈ (1108 − 1108×671/1024)/2 ≈ **191px** 空白，
                //      原版是**拉满 1108²**。⚠️ 观感差归 `资料/真Play待验清单.md`（批处理只能量几何、看不了像不像）。
                //   🔴 **这一行只改【渲染】**（`Img` 的 `keepAspect`）—— **命中区与它无关**（由下一段的
                //      `WarlordPad` 决定，⛔ 别把两者写进同一条断言；自检那边是两条分开的）。
                // 🔴 **2026-10-18（真机验收发现）**：原来这颗与 `Info Panel` **同为 `QDI`(3120)** ⇒
                //   同队列 + 同 z 时谁盖谁退化成渲染器排序；换贴图（方形立绘）后排到了红底**下面**，
                //   真机表现 =「立绘只剩左下角一条」（红底不透明、只有它左沿 134.50 之外那条露出来）。
                // 🔴🔴 **2026-10-18（P1 · 第二次订正：落回【原版层序】）** —— 两颗都拆档之后位置是：
                //   `QDIBg`(3121 红底) < **`QDIWarlord`(3122 立绘)** < `QDIPanel`(3123 面板)。
                //   判据：原版根子件序 = `Menu Dark → Red Bg → **Warlord Image** → Deck Details → Buttons
                //   → Deck Options → Info Panel → Close`（`R_DeckInfoPopup_对账.md`「兄弟序」行）
                //   ⇒ 立绘**在面板之下**。它之所以仍看得见，是因为 `Info Panel` 那张
                //   `UI_Deck_Information_submenu_Back` **自带 α≈0.52**（中心 `(27,3,5,133)`；2026-10-18
                //   直读 PNG 像素核过），而本仓**没有**任何 `ApplyTint`/`SetAlpha` 去把它改成不透明。
                //   ⚠️ 账 `N100`（`任务总表.md:283`）记的「抬到 `QDIRow` 修好」是**当时面板不透明的权宜**：
                //   那时立绘与红底/面板同档、被排到了**不透明的红底**之下 —— 现在拆档后红底(3121)严格在立绘之下，
                //   不需要再压过面板。⛔ 别再因为「看不见了」把立绘抬到 `QDIRow`（那会盖住半透明面板、偏离原版）。
                // ⚠️ **拉伸那一半本来就已经对了**：`keepAspect` 传的是 `!(方形)`，而 `CardArt.DeckHero` 这一族
                //   63 张**逐张量过全是 2048²** ⇒ 方形 ⇒ `keepAspect = false` ⇒ **按 1108² 框拉满**（= 原版
                // 🔶 自己设计（非原版）：取不到立绘时退回卡面插图（671×1024）并按非方形等比内接 · 原版没有这条路（原版立绘族 63 张全是 2048²） · TODO(谁定的)｜原注：`m_PreserveAspect = 0`）。只有「取不到立绘、退回卡面插图（671×1024）」那条**我们自己的兜底**
                //   仍按非方形等比内接 —— 原版没有这条路，兜底保形比保「拉伸」更重要。
                Img(root, root, wlTex, WarlordL, WarlordT, WarlordR, WarlordB, "Warlord Image", QDIWarlord,
                    !(Mathf.Abs(wlTex.width - wlTex.height) <= 1));   // 方形立绘=拉伸(恒等)；退回卡面插图=等比
            }
            else
                Debug.Log("[DeckInfo] 督军立绘取不到（" + (wl != null ? wl.Name : "没有督军") + "）—— 那一层不画，出声");
            // 🆕 A10：`Warlord Image` 那一层**本来就是 `EverguildButton`**（原版点了开卡详情窗）——
            //    原来记的「那扇窗还没建」是**过期**的（`CardDetailPopup` 2026-09-24 就建好了）⇒ 接上。
            //
            // 🔴 **2026-10-06（FIX-1）命中区要过原版的 `m_RaycastPadding`**（`WarlordPad`）——
            //    **矩形本身没写错**（原版那颗 `Image` 的 rect 逐字就是 `WarlordL/T/R/B`，1108²），
            //    错的是**我们把它整个当成了命中区**：
            //      · 原版这颗 `m_RaycastTarget = 1`、rect 盖住 **x∈[−108.98, 999.02] × y∈[−33.99, 1074]**
            //        —— **比屏还大**（含屏幕左上角、含大半块暗底），而它是窗根的第 3 个子件
            //        ⇒ 在 UGUI 里**排在暗底之后**（= 盖在暗底上）。
            //      · 不缩的后果**不是观感**：点「窗外的暗底」会被它吃掉 ⇒ 那个点**关不掉窗**，
            //        改成开督军的卡片详情窗（本工程 2026-10-06 的自检就是这么红的：
            //        `CollectionScene.Run` 在 (5,5) 拿到 `WarlordHit`、窗不关，后面三条被那扇
            //        一直开着的详情窗顶掉）。
            //      · 缩完 **(137.82, 98.39) → (660.42, 989.56)**（522.6 × 891.18）—— 四条边正好收在窗口里：
            //        左 137.82 > 红底左 134.50 · 右 660.42 ≈ `Info Panel` 左 659.0 · 上 98.39 > 红底上 82
            //        · 下 989.56 < 红底下 1032 ⇒ 语义 = 「**窗口内那块立绘**才可点」。
            //    ✅ **符号判据（本机能读到，不是推断）**：UGUI 里 `Graphic.m_RaycastPadding` 与
            //       `RectMask2D.m_Padding` **喂的是同一个 `offset` 形参**
            //       （`RectTransformUtility.RectangleContainsScreenPoint`），而唯一能读到符号的实现是
            //       `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Culling/Clipping.cs`
            //       的 `FindCullAndClipWorldRect`：`xMin = current.xMin + offset.x` · `xMax = current.xMax − offset.z`
            //       · `yMin + offset.y` · `yMax − offset.w` ⇒ **正分量把四边往里推**；紧接着那句
            //       `validRect = xMax > xMin && yMax > yMin`（正 padding 能把遮罩算成空）只有「缩」才可能触发。
            //    ⇒ 走公共件 `MenuDraw.PaddedHitRect`（**同一个符号约定，别在这里再抄一遍算式**），
            //      全 0 时它原样返回 ⇒ 对没 padding 的节点零影响。
            var warlordHit = Hit(root, root, "WarlordHit",
                MenuDraw.PaddedHitRect(new PxRect(WarlordL, WarlordT, WarlordR, WarlordB), WarlordPad),
                OpenWarlordDetail);
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C8）**：原版
            //   `Deck info Popup/Info Panel/Deck List/Content/Deck Selector Hero Card Info button`
            //   = 空 cue + **`useDefaultAudioClipIfNull = 0`** ⇒ **静音**（改前我们播默认 `ButtonClick` = 多响）。
            var warlordWb = warlordHit != null ? warlordHit.GetComponent<WindowButton>() : null;
            if (warlordWb != null) warlordWb.playClickSound = false;

            // 4) `Deck Details`（**跑后真值**，见常量那段的订正）
            //    HLG{align=MiddleLeft} ⇒ 视觉顺序 = 树序：`Game Mode Icon` → `Separator` → `Deck Details`(内层)
            //
            // 🔴🔴 **2026-10-18（P1 · 报告第 4 条）：`Game Mode Icon` 与 `Separator` 改成【有图才画】。**
            //   判据（全是 2026-10-18 现核）：
            //     · 原版这一颗 `sprite = 0`、运行期喂 `GameModesIconCollection.GetIcon(deck.GameMode)`，
            //       而 `GetIcon` **无匹配项返回 0、把整颗 `SetActive(false)`**（`R_DeckInfoPopup_对账.md`「Game Mode Icon」行）；
            //     · 用户给的那张实拍 `选择卡组出现的界面参考.png` **正是隐藏态** —— 只显一颗阵营徽记、
            //       标题整体左移；模板匹配：阵营图标 corr **0.88**、`gamemode_classic` corr **≈0.2**
            //       （= 图上根本没有那颗）。
            //   🔴 **判不准的那一半（如实记，⛔ 别当已复刻）**：`GameModesIconCollection` 这个 SO **本地没有**
            //      —— `assets_full` 全盘 grep `gameModesIcon` = **0 命中**，`bundle_armyicons_assets_all` 只有
            //      Sprite/Texture2D、无 MonoBehaviour ⇒ **「哪些 PlayMode 有图标」不可知**；只坐实了**机制**
            //      （无匹配 ⇒ 隐藏）与两个 sprite 名（`40k_gamemode_icon_{classic,skirmish}`）。
            //      ⇒ 今天按实拍取「**classic 无图标 / skirmish 有**」（自定映射，与 `13→skirmish` 同源）。
            //      等 SO 到手，把 `showGmIcon` 这一句换成真查表即可，别处不用动。
            bool showGmIcon = info.GameMode == (int)GameMode.Skirmish;
            if (showGmIcon)
            {
                Img(root, root, CardArt.MenuUi("40k_gamemode_icon_skirmish"), DdGmL, DdGmT, DdGmR, DdGmB,
                    "Game Mode Icon", QDIRow, true);
            }
            else if (!_gmIconHiddenLogged)
            {
                // 「不许静默」：这一态是**按实拍 + 机制推的**，不是从 SO 查出来的 —— 说一次就够（别每次 Build 刷屏）。
                _gmIconHiddenLogged = true;
                Debug.Log("[DeckInfo] Game Mode Icon 按「classic 无图标」隐藏（`GameModesIconCollection` 不在本地，"
                          + "判据只到机制「无匹配⇒隐藏」+ 用户实拍；见 `R_DeckInfoPopup_对账.md`）");
            }
            //   ⇒ 隐藏态下原版 HLG 会把**后面那几颗整体左移**：`Game Mode Icon`(100) + `Separator`(8.87) = **108.87**。
            //      · `Army Icon` **767.9 → 659**（整颗左移，宽 100 不变）
            //      · `Deck Name` / `Warlord Name` 的 **x 872.9 → 764**，宽度相应 **+108.87**、**右沿不动**
            //      ⚠️ 文本那两颗按施工单「右沿不动」；原版 HLG 真实行为是「左沿移到 764、宽度保持」，
            //         两者对**左对齐**的文字渲染**同效**（框只影响自适应排布），差别只在那 108.87px 的排布余量。
            float ddShift = showGmIcon ? 0f : -108.87f;
            // 🔴 **2026-10-18（P1 §2·2 · 报告第 6 条）**：原版这一颗带 **`↻ -10.60°`** 的 z 旋转
            //   （`menu_dump … "Deck info Popup" --depth 12` 的 `↻-10.60°`；AABB 748.9,107.6→777.8,217.4）。
            //   改前我们画的是**正**的竖条。`MenuDraw.Nine` 没有 rotation 形参 ⇒ 拿回节点自己设
            //   （先例 = `Shell/CampaignTab.cs` 的 `q.transform.localRotation = Quaternion.Euler(0,0,θ)`）。
            //   ⚠️ 旋转中心 = 枢轴（节点中心）；表里那个 759.0..767.9 是**未旋转帧**的布局框。
            //   🔴 显隐**随 Game Mode Icon**（原版 `act` 联动）⇒ 隐藏态整颗不建（别再画一根孤零零的斜线）。
            if (showGmIcon)
            {
                var gmSep = Nine(root, root, "40k_Generic_Smooth_line", new Vector4(55f, 15f, 55f, 15f), 113f, 32f,
                     SepL, SepT, SepR, SepB, QDIRow, "Game Mode Separator", new Color(0.42f, 0.157f, 0.137f, 1f));
                if (gmSep != null) gmSep.transform.localRotation = Quaternion.Euler(0f, 0f, GmSepRotDeg);
            }
            var facTex = string.IsNullOrEmpty(info.Faction) ? null : CardArt.MenuUi(DeckRuntime.FactionIcon(info.Faction));
            if (facTex != null)
                Img(root, root, facTex, DdIconL + ddShift, DdIconT, DdIconR + ddShift, DdIconB, "Army Icon", QDIRow, true);
            // 🆕 **A1205 接上**（四格出处 = `R5_包装层菜单族.md` §2·F #35：原版
            //    `Deck Details ▸ Deck Details ▸ Deck Name` = `auto[10~45] · base 42 · 折行 0`）
            // 🔴 **A1024③（2026-10-17）换面**：`Deck info Popup` 里**只有 `Deck Name` 是 Asar**
            //    （判据 = `menu_dump … bundle_menus_assets_all "Deck info Popup" --depth 25` 逐颗现读）；
            //    `Warlord Name` / `Cards in deck` / `Card Cost` / `Count` / `Cost` / `Card Name` /
            //    `Button Text` / `Deck Information Cost/balance text` **全是 Pragati** ⇒ `LatinCardBody`。
            // 🔴 **2026-10-18（P1 §2·2 · 报告第 5 条）**：补 **`vAlign = Bottom`** —— 原版那颗 `Deck Name`
            //   的 TMP 实读 `对齐=Left/Bottom`（`m_VerticalAlignment = 1024`；判据 =
            //   `menu_dump … "Deck info Popup" --depth 12` 那一行，MB pid 见报告 §2·2「Deck Name 对齐」）。
            //   改前不传 ⇒ `Label` 出厂档 `Middle` ⇒ 垂直方向差 ≈5px（框 54.5 / 字 44.5）。
            //   ⚠️ `Txt` 里 `SetVAlign` 排在 `AlignLeft` **之前**（`Label.SetVAlign` 末句
            //   `RefreshBounds()` 会按 anchor 重新居中 ⇒ 排后面会把横向对齐抹掉 —— 见 `Txt` 的 doc）。
            //   ⚠️ `face` 档走 `MenuDraw.SetVAlign` 的缺省 `Pragati`（与全仓其它 `SetVAlign` 调用点同一档），
            //   本处只补「哪一档」，不改度量面。
            Txt(root, root, info.Name, DdNameL + ddShift, DdNameT, DdNameR, DdNameB, 44.5f, Align.Left, "Deck Name", QDIText,
                autoMinPx: 10f, autoMaxPx: 45f, autoBasePx: 42f, vAlign: Label.VAlign.Bottom,
                face: TmpFont.Face.LatinUi);      // `wrapPx` 缺省 0 = 原版 `折行 = 0`
            // 空战将位那行字走词条（键 `MenuDeck/Error/NoWarlord`）。
            // ⚠️ 中文列是「还没有选战将」—— 与改前写死的「未选战将」**不同字**，这是**有意的**：
            //    施工单 §附_Shell #1 判「语义一致 ⇒ 复用，别新造」（铁律 6：同义两键迟早不一致）。
            // 🆕 **A1205 接上**（`R5` §2·F #36：`Deck Details ▸ Warlord Name` = `auto[10~40] · base 38 · 折行 0`）
            // 🔴 **2026-10-18（P1 · 报告第 5 条）：督军名走【本地化】** —— 原版这一栏运行期喂的是
            //   `RawCardScript.GetLocalizedCardName(督军卡)`（`R_DeckInfoPopup_对账.md`「Warlord Name」行），
            //   改前我们印的是 `wl.Name`（英文）⇒ 截图 `Anvir Keltoc` vs 参考图 `安维尔·凯尔托克`。
            //   取口 = `Core/CardText.cs` 的 `Name(CardDef)`（**现成的**、本仓唯一的卡名中英口径，
            //   与 `BuildDeckList` 的键2 / `DeckRuntime` 左栏同源，⛔ 别另造一套）。
            Txt(root, root, wl != null ? CardText.Name(wl) : Loc.T("MenuDeck/Error/NoWarlord"),
                DdWlL + ddShift, DdWlT, DdWlR, DdWlB, 40f, Align.Left,
                "Warlord Name", QDIText, autoMinPx: 10f, autoMaxPx: 40f, autoBasePx: 38f,
                face: TmpFont.Face.LatinCardBody);

            // 5) `Info Panel` + 两个抽屉（`Deck List` 出厂在前、`Deck Info` 出厂 **INACT** ⇒ 建了关着）
            // 🔴 **2026-10-18 拆档**：这一层原来也在 `QDI`(3120)（与红底/压暗同档 ⇒ 谁盖谁随机，
            //   用户看到「该红的地方发黑」就是它）。现落到 `QDIPanel`(3123)。
            //   ⚠️ 这张图**自带 α≈0.52**（中心 `(27,3,5,133)`，2026-10-18 直读 PNG 像素核过），
            //   而本文件/本仓**没有**任何 `ApplyTint`/`SetAlpha` 去改它（`MenuDraw.Nine` 的 `tint` 传 null
            //   ⇒ 一句都不设，材质色 = 出厂白）⇒ **半透明原样保留**。这条是下面「立绘压在面板之下」的前提。
            Nine(root, root, "UI_Deck_Information_submenu_Back", PanelBorder, PanelTexW, PanelTexH,
                 PanelL, PanelT, PanelR, PanelB, QDIPanel, "Info Panel");
            BuildDeckList(root);
            BuildDeckInfoDrawer(root);

            // 6) `Buttons`：右对齐到 1770.70、spacing 36 ⇒ 最左一格 = 1770.70 − (3×324.5 + 2×36)
            // 🔶 自己设计（非原版）：「默认卡组」（复刻离线版 `OnlineGameProbe.Post_DeckInfoControlsInitialize`：克隆 practiceButton
            //    成 `DefaultDeckButton`、插在它后一位）。D4 是自绘按钮 ⇒ 照同排 `Practice Deck` 的同一套底图/字号/框/命中新建一颗，
            //    树序 = Practice → Default → Edit → Select；四格基线自 RowBaseX(364.70) 起，`LayoutButtonRow` 按可见集合右对齐。
            {
                var holder = new GameObject("Buttons");
                holder.transform.SetParent(root, false);
                holder.transform.localPosition = Local3(root, RowBaseX, BtnT, RowBaseX + 4f * BtnW + 3f * BtnGap, BtnT + BtnH);
                string[] btns = { "Practice Deck", "Default Deck", "Edit Deck", "Select Deck" };
                // 🔴 **2026-10-18（P1 · 报告第 3 条）：三颗文案【走词条】，别写死英文。**
                //   判据 = 原版 prefab 那三颗 `Button Text` 的 `Localize.mTerm`（2026-10-18 现核）：
                //     `Practice Deck` → **`MenuDeck/HUD/Practice`**
                //     `Edit Deck`     → **`MenuDeck/MenuButtons/EditDeck`**
                //     `Select Deck`   → **`MenuDeck/MenuButtons/Select`**
                //   键在中英两档表里都有（`Resources/official_loc_13lang.json` 现查三条全在）⇒ 中文档出中文、英文档出英文。
                //   ⚠️ `btns[]` 那三个串**不是文案**、是**内部键**（`Track("Btn:"+key)` / `OnButton(key)` 认它）
                //   —— ⛔ 别把 `btns[]` 换成译文，那会把显隐表与动作分派一起打断。
                // 🔶 `Default Deck` 是自设计那颗：官方词条表里没有它，文案固定字面量 `DefaultDeckLabel`（「默认卡组」）；
                //    其余三颗照旧走词条（`btnTerms[1]` 那颗占位 null 永不参与 `Loc.T`）。
                string[] btnTerms = { "MenuDeck/HUD/Practice", null, TermEditDeckKey, "MenuDeck/MenuButtons/Select" };
                for (int i = 0; i < btns.Length; i++)
                {
                    // ⚠️ **坐标一律是「页面绝对 px」、basis 给【实际父节点】** ——
                    //    `Local3(basis, …)` 算的是 `RectCenter(绝对px) − basis.position`
                    //    （🆕 **2026-10-11（A306②）**：`basis.position` 那一项现在走
                    //     `MenuDraw.PosInDesignSpace(basis)` —— **与 `MenuDraw.Local` 逐字同源**；
                    //     `k == 1` 时与旧写法逐位相同，别据此以为两者还分家），
                    //    所以它必须与 parent 一致，否则整块会**再叠一层父节点的偏移**。
                    //    🔴 2026-09-23 两种错法都踩过：① 「容器内坐标 + basis」→ 飞走；
                    //      ② 「绝对坐标 + basis=root 而 parent 是容器」→ 叠一层容器偏移
                    //      （按钮量出来 1175.40，期望 887.45，差的就是容器中心 287.95）。
                    float x1 = RowBaseX + i * (BtnW + BtnGap);
                    var r = new PxRect(x1, BtnT, x1 + BtnW, BtnT + BtnH);
                    // ⚠️ `UI_Button_Mulligan` **不是九宫格图** —— 实读 `Sprite/UI_Button_Mulligan.json`：
                    //    **`m_Border = None`**，图 410×124。原版标 `type=Sliced` 但**没有 border 就等于拉伸**
                    //    ⇒ 正确做法是走普通 `Img`（拉伸）。原来走 `Nine` + `border=(333,96,333,96)`：
                    //    **左+右 = 666 > 图宽 410** ⇒ 每建一次吐一条「Nine: border 比图还大，退回单块」，
                    //    画面一样但日志被刷脏（§三 第 15 条 **第 57 行**）。
                    //    卡片详情窗 2026-09-24 已经这么改过（`CardDetailPopup.cs` 的 `Craft Bg` 那条）。
                    var bgq = Img(holder.transform, holder.transform, CardArt.MenuUi("UI_Button_Mulligan"),
                        r.x1, r.y1, r.x2, r.y2, "Bg " + btns[i], QDIRow, false);
                    // 🆕 A65④：`Select Deck` 那颗的**文案是从 `context.SelectButton.Text` 抄过来的**
                    //   （原版 `DeckInfoControls__Initialize.c:213-224`：`uVar11 = *(context + 0x20 + 0x10)`
                    //    ⇒ 抄进 `selectButton` 的 TMP；`context+0x20 == 0` 时抄的是空串）。
                    //   ⚠️ 原版 6 个老调用点全传 null ⇒ 那条链在它们那几扇窗里从不触发；我们照原样摆着。
                    //   🆕 T24：第 7 个构造点（`DeckSelectionPopup.UpdateInfo`）**传非空** ⇒ 那里有字。
                    // 🔴 **2026-10-18（P1 · 报告第 3 条）**：三颗**改走词条**；`Select Deck` 那一支
                    //   **保留 `SelectButtonText` 覆盖口**（原版就是用调用方那颗钮的文本盖掉预制体文本）——
                    //   只有「没给覆盖串」时才落到词条（改前是落到**空串**，那会印出一颗没有字的钮）。
                    string labelText;
                    // 🔶 自己设计（非原版）：「默认卡组」固定中文（原版离线版 `SetTextDeep(clone, "默认卡组")` + 关掉克隆体的 I2 Localize）。
                    //    D4 没有 I2 Localize；`Txt` 的 `Label` 见汉字会自动翻回 CJK 面（`ActualFace`）⇒ 底下仍传和其它三颗同档的实参。
                    if (btns[i] == "Default Deck")
                        labelText = DefaultDeckLabel;
                    else if (btns[i] == "Select Deck" && SelectButtonProvided && !string.IsNullOrEmpty(SelectButtonText))
                        labelText = SelectButtonText;
                    else
                        labelText = (btns[i] == "Edit Deck" && State == DeckInfoState.Import) ? Loc.T(TermImportDeckKey) : Loc.T(btnTerms[i]);
                    // 🆕 **A1205 接上**（`R5` §2·F #37：`Buttons ▸ {Practice,Edit,Select} Deck ▸ Button Text`
                    //    三颗逐值相同 = `auto[10~40] · base 12 · 折行 0`）
                    //   🔴 **2026-10-17（`A1207`）就地核到原版 MB**：`Deck info Popup/Buttons/
                    //    {Practice,Edit,Select} Deck/Button Text` 三份（`MonoBehaviour_-5754072430087861848 /
                    //    -3952983784560686680 / -2175297685083813464`）逐值相同：
                    //    **`m_fontSize = 40`** · `min 10 / max 40 / base 12` · 折行 0
                    //    ⇒ 标称那一格原来写 34 是**抄错**（`R5` §5·2 登记的那条偏离坐实）。
                    // 🆕 **2026-10-17（`N34①`/`N33`/`A1226` 表 B #37）：框 + 纵向档一并收口。**
                    //   · 框：原版 `…/{Practice,Edit,Select} Deck/Button Text` 的 **有效框 = 294.41 × 76.70**
                    //     （`RectTransform` 亲读：`m_AnchorMin.x 0.035511188 / m_AnchorMax.x 0.961261868`、
                    //      `m_SizeDelta.x −6.0000019` ⇒ 324.5 × 0.92575068 − 6 = **294.405**；
                    //      高 = `AspectRatioFitter` 宽控高 `3.83864` ⇒ 294.405 ÷ 3.83864 = **76.70**，
                    //      挂包根 dump 逐颗印 `294.41 76.70`）。
                    //      ⇒ 原来传的是**整颗钮 324.50 × 80.10**（宽 +30.09 / 高 +3.40，两边各多 15px 可排宽）。
                    //   · 纵向：三颗 `m_VerticalAlignment = 8192 (Capline)`（`HorizontalAlignment = 2 Center`）、
                    //     字体 `m_fontAsset` → `Pragati-Regular SDF`（pid `3485036404935369831`）。
                    //     ⇒ `MenuDraw.SetVAlign(..., OrigFace.Pragati)`（缺省那份就是 Pragati）。
                    var lab = Txt(holder.transform, holder.transform, labelText, r.x1, r.y1, r.x2, r.y2, 40f, Align.Center,
                        "Text " + btns[i], QDIText, autoMinPx: 10f, autoMaxPx: 40f, autoBasePx: 12f,
                        boxW: 294.41f, boxH: 76.70f, vAlign: Label.VAlign.Capline,
                        face: TmpFont.Face.LatinCardBody);
                    string key = btns[i];
                    // A17：原版 `Buttons>{Practice,Edit,Select} Deck` 是 SpriteSwap（普查 §块 3 第 6 行）
                    var hitq = Hit(holder.transform, holder.transform, "Btn_" + key, r, () => OnButton(key),
                        bgq, "UI_Button_Mulligan", clickCue: WindowSounds.PositiveCue);
                    // 🆕 A31：这三颗要**按 state 一起显隐**（底/字/点击区是兄弟 ⇒ 逐颗点名）
                    Track("Btn:" + key, bgq, lab, hitq);
                    // 🆕 A65②：登记这颗的 `WindowButton`（`Edit Deck` 的 `SoftDisabled` / `Practice Deck` 的
                    //   `interactable` 都要落到它身上）
                    _wbs["Btn:" + key] = hitq != null ? hitq.GetComponent<WindowButton>() : null;
                    // 🔴 **2026-10-18 拆档**：大钮的「可见那张」= `Bg …`，在 `QDIRow`（见 `_wbTargetQ` 的 doc）。
                    _wbTargetQ["Btn:" + key] = QDIRow;
                    // 🆕 **2026-10-18（第四轮 P1）**：记下这三颗的**基线局部坐标**（顺序与 `_parts[key]` 一致），
                    //   供 `LayoutButtonRow()` 按「当前可见的那几颗」重新右对齐 —— 见 `_btnBasePos` 的 doc。
                    {
                        var l = _parts["Btn:" + key];
                        var bp = new Vector3[l.Count];
                        for (int k = 0; k < l.Count; k++) bp[k] = l[k].transform.localPosition;
                        _btnBasePos["Btn:" + key] = bp;
                    }
                }
            }

            // 7) `Deck Options`：五个圆钮 · HLG spacing **−50** · align **MiddleRight(5)** · 🔴 **`m_ReverseArrangement = 1`**
            //    ⇒ **视觉左→右 = 树序【倒排】**（判据 = uGUI 源码逐行读过：
            //      `Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Layout/HorizontalOrVerticalLayoutGroup.cs`
            //      `:152-155` `startIndex = reverse ? Count−1 : 0` / `endIndex = reverse ? 0 : Count` / `increment = reverse ? −1 : 1`
            //      `:207` 起循环体里 `pos` 从**主轴起点**递增、`SetChildAlongAxis(child[startIndex], pos)`
            //      ⇒ 树序**最后一个**子件落在**最左**）：
            //      `Delete` → `Share On Chat` → `Share` → `Duplicate` → `Switch Deck Info`
            //    ⚠️ **2026-10-05 就地订正（铁律 5）**：**原文**（2026-10-03「A10」）写的是
            //      「原版左→右 = **树序**（`Switch Deck Info` → … → `Delete`）……那条『`reverse=1` ⇒ 与树序相反』
            //       **实测不成立**」—— **那次订正本身是错的**。**错因**：当时用的读数出自**还不建模
            //      `m_ReverseArrangement` 的 `工具/menu_dump.py`**（输出的是「正序 + 模板位」那一套 = **镜像读数**）
            //      ⇒ A10 把一处**本来正确**的实现（`Delete` 最左）改成了错的，并把这句话抄进了
            //      `Editor/CollectionScene.cs` 的两条 `CheckNear`（**同批已订正**）。
            //      **实况**：`menu_dump.py` 2026-10-05 起已建模该字段（`--verify-layout` 带倒排回归用例），
            //      输出与上面那份 uGUI 源码逐位一致 —— **别再按「树序 = 视觉序」改回去**。
            //    🔴 **2026-10-05 重取（A88）**：那排**绝对 x 也随之作废**（旧值 `1611.7 / 1636.1 / 1660.5 / 1684.8 / 1709.2`
            //      是「总 flexible = 0」那套旧模型的输出）。跑后真值（左→右）：
            //      `Delete` **1333.33** · `Share On Chat` **1427.31** · `Share` **1521.28** · `Duplicate` **1615.26**
            //      · `Switch Deck Info` **1709.23**；**步进 93.976**（= `childSize 143.976 + spacing(−50)`），**不是** 24.386。
            //      算式（判据 = 上面那份 uGUI 源码 `:186-216`）：
            //        组宽 519.88（组矩形 **1263.74,93.00 → 1783.62,243.00**）· 5 颗各 `sizeDelta.x = 74.386`
            //        · `总首选 = 5×74.386 + 5×(−50) − (−50) = 171.93`
            //        ⇒ `surplus = 347.95`、`总 flexible = 5` ⇒ `fmul = 69.59` ⇒ 每格 `childSize = 143.976`、
            //        `offsetInCell = (143.976 − 74.386) × 1 = 69.59`（`align=5` ⇒ `alignmentOnAxis = 1`）
            //        ⇒ 最左那颗左缘 = 组左沿 1263.74 + 69.59 = **1333.33**；最右那颗右缘 = **1783.62**（**正好贴组右沿**）。
            //    ⇒ 实现：`opts[]` **保持原版树序**（= 原版 `DeckInfoControls` 的名字顺序），**按下标倒排**摆位
            //      （`x1 = optX0 + (n−1−i)·OptStep`）—— 这样「倒排」这层语义在代码里看得见，不是靠把数组抄反。
            //      重取命令：`python d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 12 --md`
            {
                var holder = new GameObject("Deck Options");
                holder.transform.SetParent(root, false);
                float total = OptW + (5 - 1) * OptStep;                  // 450.29（= 最左左缘 → 最右右缘）
                holder.transform.localPosition = Local3(root, OptR - total, OptT, OptR, OptT + OptH);
                string[][] opts =
                {
                    new[] { "Switch Deck Info", "40k_general_bt_yellow_seedeck" },
                    new[] { "Duplicate",        "40k_general_bt_yellow_duplicate" },
                    new[] { "Share",            "40k_general_bt_yellow_share" },
                    // 🔴 **2026-10-18（P1 · 报告第 6 条）**：工程里那张图叫 **`…_share_in_chat.png`**（空格已换成下划线，
                    //   `CardArt.MenuUi` 的命名约定），原来写的是**带空格的原版名** ⇒ `Resources.Load` 必 null
                    //   ⇒ 这一颗只剩金环。判据 = `Resources/Art/ui_menu/40k_general_bt_yellow_share_in_chat.png` 现核存在。
                    new[] { "Share On Chat",    "40k_general_bt_yellow_share_in_chat" },
                    new[] { "Delete",           "40k_general_bt_yellow_delete" },
                };
                float optX0 = OptR - total;                              // 1333.33
                for (int i = 0; i < opts.Length; i++)
                {
                    // 🔴 倒排：树序第 `i` 个落在**第 (n−1−i) 格**（原版 `m_ReverseArrangement = 1`）。
                    float x1 = optX0 + (opts.Length - 1 - i) * OptStep;
                    var r = new PxRect(x1, OptT, x1 + OptW, OptT + OptH);
                    // 🔴 **2026-10-18 拆档（判据 → 文件顶「一档一层」那段）**：这三层原来**全在 `QDIRow`**
                    //   ⇒ 同队列同 z 时谁盖谁是随机的 —— 这就是真机上「五颗圆钮只剩金环、脸和字都没了」的根因
                    //   （`Bg` 74.386² 与 `Face` 56.86² 重叠、`Face` 又与 `Icon` 完全同框）。
                    //   ⇒ `Bg` → `QDIRow` · `Face` → `QDIRowArt` · `Icon` → `QDIRowEdge`（uGUI 序 Bg→Face→Icon 逐层往上）。
                    var obg = Img(holder.transform, holder.transform, CardArt.MenuUi("UI_Button_Round_background"),
                        r.x1, r.y1, r.x2, r.y2, "Bg " + opts[i][0], QDIRow, true);
                    // 🔴 **2026-10-11（A308）**：子件矩形的**四个内缩逐字段实读**、**不是**「居中」——
                    //    原来写的是 `(OptW − OptIconW)/2 = 8.763` / `(OptH − OptIconH)/2 = 8.7425`，
                    //    而原版解出来是 **左 8.151 / 右 9.371 / 上 7.978 / 下 9.498**（不居中！）
                    //    ⇒ `Face`/`Icon`/命中区整块偏 +0.612(x) / +0.764(y)。判据与算式 → `OptInL` 那段。
                    //    改坏法：把这两句退回 `(OptW − OptIconW) * 0.5f` / `(OptH − OptIconH) * 0.5f`
                    //      ⇒ `Editor/CollectionScene.cs` 的「子件矩形中心 − `Bg` 中心 = (−0.610, −0.760)」
                    //      两条（相对量、容差 0.3）与命中区四边那几条（容差 0.3）一起红。
                    float fx1 = r.x1 + OptInL;
                    float fy1 = OptT + OptInT;
                    var faceTex = CardArt.MenuUi("40k_general_bt_yellow");
                    if (faceTex == null)
                        Debug.LogWarning("[DeckInfo] 图取不到：Face `40k_general_bt_yellow`（" + opts[i][0] + "）");
                    var face = Img(holder.transform, holder.transform, faceTex,
                        fx1, fy1, fx1 + OptIconW, fy1 + OptIconH, "Face " + opts[i][0], QDIRowArt, true);
                    // 🔴 **2026-10-18（P1 · 报告第 6 条）**：把「取不到的图名」**打出来**（供真机定位）。
                    //   五颗的图名逐颗报，别只报一次 —— 缺的可能是其中任意一张。
                    var iconTex = CardArt.MenuUi(opts[i][1]);
                    if (iconTex == null)
                        Debug.LogWarning("[DeckInfo] 图取不到：Icon `" + opts[i][1] + "`（" + opts[i][0] + "）");
                    var oicon = Img(holder.transform, holder.transform, iconTex,
                        fx1, fy1, fx1 + OptIconW, fy1 + OptIconH, "Icon " + opts[i][0], QDIRowEdge, true);
                    string key = opts[i][0];
                    // A17：`Deck Options>…` 五颗都是 SpriteSwap（普查 §块 3 第 7 行）
                    // 🔴 **2026-10-11（A299）**：命中区按原版**外扩** —— 带 `m_RaycastPadding = (−20,…)` 的是
                    //    **两个子件**（`Background`/`Icon`），原版每颗按钮**自己的 `Image` 都不吃射线**
                    //    （`m_RaycastTarget = 0`）⇒ 射线那一面 = **子件矩形**外扩 20（判据与复算 → `OptPad` 那段）。
                    //    外扩后用 `Face`/`Icon` 那一份矩形（`fx1,fy1,fx1+OptIconW,fy1+OptIconH`）做底 ——
                    //    **不是** `r`（加到按钮矩形上会比原版**每边多 ≈8.76px**；去掉外扩则每边小 10.6~11.8px）。
                    var ohit = Hit(holder.transform, holder.transform, "Opt_" + key,
                        MenuDraw.PaddedHitRect(
                            new PxRect(fx1, fy1, fx1 + OptIconW, fy1 + OptIconH), OptPad),
                        () => OnOption(key), face, "40k_general_bt_yellow",
                        clickCue: WindowSounds.DefaultCloseCue,
                        // ✅ 已复刻（2026-11-04 · B141-W44 · 5-07）：`Deck info Popup ▸ Deck Options` 五颗里
                        //    **只有 `Switch Deck Info Button`** 的 `m_SpriteState.m_SelectedSprite` 非空
                        //    （= `40k_general_bt_yellow`，恰是它的常态图；其余四颗原版是 null）
                        //    —— 判据 → `报告/B141_W129_ButtonFx.md` §5-07 / W34 的全量 prefab 扫描。
                        selectedArt: key == "Switch Deck Info" ? "40k_general_bt_yellow" : null);
                    // 🔴 **2026-10-11（A299）**：外扩之后**相邻两颗的命中区重叠 ≈2.888px**（原版如此）——
                    //    谁赢**只能靠兄弟序**。原版判据（解包实读 + uGUI 源码）：
                    //      · `Deck Options` 的子件树序 = `Switch Deck Info Button → Duplicate Button →
                    //        Share Button → Share On Chat → Delete Button`（本文件 `opts[]` 就是照它抄的）；
                    //      · uGUI 挑赢家 = **深度大者先**（`EventSystem.cs:239-240`
                    //        `return rhs.depth.CompareTo(lhs.depth)`；`Graphic.depth` = `canvasRenderer.absoluteDepth`
                    //        = 层级遍历序）⇒ **树序靠后的那颗赢** = **视觉上靠左的那一颗**。
                    //    我们这侧「谁压谁」= **队列 → z**（`Shell/PointerLayer.cs` 的 `HitButton`：
                    //    同队列再比 z、**越小越靠前**），而五颗**全在 `QDIHit`、z 又全是 0** ⇒ 打平后落到
                    //    `FindObjectsByType` 的返回序上（**不保证**）⇒ 把「树序靠后 = 更靠前」显式写出来。
                    //    ⚠️ **一律往后挪（正 z）**：关窗钮那颗已经被 A180 前移到 `−HitZFront`
                    //      （原版它是窗根**最后一个**子件 ⇒ 比**整组** `Deck Options` 都深），
                    //      这五颗往前挪就会盖过关窗钮、把 A180 那条「关窗钮更深」弄红。
                    //    ⚠️ 相对量、**不改渲染**（这张 quad 全透明，`MakeHitQuad` 给的就是 `(0,0,0,0)`）。
                    //    改坏法：删掉下面这两句 ⇒ 那 2.888px 里谁赢变成**看运气**
                    //      （`Editor/CollectionScene.cs` 的「重叠带里靠左那颗赢」与「深度序 = 树序倒排」会红）。
                    if (ohit != null)
                        ohit.localPosition += new Vector3(0f, 0f, HitZFront * (opts.Length - 1 - i));
                    // 🆕 A31：五颗里除 `Switch Deck Info`（常显）外都按 state 显隐
                    Track("Opt:" + key, obg, face, oicon, ohit);
                    // 🆕 A65②：`Delete` / `Duplicate` 的 `interactable` 要落到按钮身上（见 `ApplyControlStates` 第 ⑤ 段）
                    _wbs["Opt:" + key] = ohit != null ? ohit.GetComponent<WindowButton>() : null;
                    // 🔴 **2026-10-18 拆档**：这颗钮的「可见那张」（`WindowButton.target` = `Face …`）
                    //   在 `QDIRowArt`（不是 `QDIRow`）—— `ReassertButtonQueues` 按这里记下的档重钉
                    //   （变灰换材质会把队列打回 shader 的 3000，见那段注释）。
                    _wbTargetQ["Opt:" + key] = QDIRowArt;
                }
            }

            // 8) 关闭圆钮
            {
                var r = new PxRect(CloseL, CloseT, CloseR, CloseB);
                Img(root, root, CardArt.MenuUi("UI_Button_Round_background"), r.x1, r.y1, r.x2, r.y2,
                    "Close Bg", QDIRow, true);
                float fx1 = r.x1 + OptInL, fy1 = OptIconT;
                // ✅ **2026-10-12（A329）就地改掉**：`fx1` 原来写的是**居中**（`(r.W − OptIconW) * 0.5f` = `+8.763`），
                //    而原版关窗钮的子件矩形**不居中** —— 左内缩 **8.151**、右 **9.371**（与那五颗 `Deck Options`
                //    **同一套 prefab 模型、逐值相同**，判据与算式 → `OptInL` 那段；pid 见
                //    `资料/普查产出_1011/W7_子5.md` §五·1：`Background -1132451123836099456` /
                //    `Icon -4258212455239654272`）。
                //    ⚠️ 改之前差 **0.612px**（我们 `CloseL + 8.763 = 1791.573` vs 原版 `1791.00`）——
                //    同时 `ClosePad` 是加在**这份子件矩形**上的 ⇒ 命中区四条边也一起偏 0.612。
                //    ⇒ 现在 = `1770.961 / 51.18 / 1867.821 / 149.30`，与原版（`1771.0 / 51.2 / 1867.8 / 149.3`）
                //    差 **≤0.039px**（左 0.039 / 上 0.020 / 右 0.021 / 下 0.000；改前 0.573/0.633）⇒ `Editor/CollectionScene.cs` 那**四条边**的容差
                //    同批从 **1.5 收到 0.3**（0.02 的残差 vs 0.61 的缺陷，0.3 正夹在中间）。
                //    ⚠️ **y 侧没有这个毛病**（`fy1 = OptIconT = 71.18` 是**实读绝对值** = `CloseT 63.20 + 7.978`
                //    = A308 解出的上内缩，两边自洽）⇒ ⛔ 别顺手「一起改成居中/一起改 `OptInT`」。
                //    **改坏法**：把这一句退回 `r.x1 + (r.W - OptIconW) * 0.5f` ⇒
                //      `Editor/CollectionScene.cs` 关窗钮命中区那四条边（容差 0.3）**四条一起红**。
                var closeFaceTex = CardArt.MenuUi("40k_general_bt_yellow");
                if (closeFaceTex == null)
                    Debug.LogWarning("[DeckInfo] 图取不到：Face `40k_general_bt_yellow`（Generic Close Button Orange）");
                var closeFace = Img(root, root, closeFaceTex,
                    fx1, fy1, fx1 + OptIconW, fy1 + OptIconH, "Close Face", QDIRowArt, true);   // 🔴 2026-10-18 拆档：Bg(QDIRow) → Face → Icon
                var closeIconTex = CardArt.MenuUi("40k_general_bt_yellow_close");
                if (closeIconTex == null)
                    Debug.LogWarning("[DeckInfo] 图取不到：Icon `40k_general_bt_yellow_close`（Generic Close Button Orange）");
                Img(root, root, closeIconTex,
                    fx1, fy1, fx1 + OptIconW, fy1 + OptIconH, "Close Icon", QDIRowEdge, true);
                // A17：`Generic Close Button Orange` 是 SpriteSwap（普查 §块 3 第 8 行）
                // 🔴 **2026-10-11（A180）**：命中区按原版**外扩** —— 带 `m_RaycastPadding = (−20,…)` 的是
                //    **两个子件**（`Background`/`Icon`），原版那颗按钮**自己的 `Image` 不吃射线**
                //    （`m_RaycastTarget = 0`）⇒ 射线那一面 = **子件矩形**外扩 20（判据与复算 → `ClosePad` 那段）。
                //    外扩后用 `Close Face`/`Close Icon` 那一份矩形（`fx1,fy1,fx1+OptIconW,fy1+OptIconH`）做底 ——
                //    **不是** `r`（加到按钮矩形上会比原版每边多 ≈9px）。
                var closeHitNode = Hit(root, root, "CloseHit",
                    MenuDraw.PaddedHitRect(new PxRect(fx1, fy1, fx1 + OptIconW, fy1 + OptIconH), ClosePad),
                    () => Close(), closeFace, "40k_general_bt_yellow",
                    clickCue: WindowSounds.DefaultCloseCue);
                // 🔴 **2026-10-11（A180）**：外扩之后这条窄带**与邻居重叠**（与 `Opt_Switch Deck Info`）。
                //    ⚠️ **2026-10-11（A299）就地订正**：这段原来写「我们这侧 ≈ 12×19 px、原版 ≈ 24×30 px」——
                //    那是**当时**读数（邻居那 5 颗还没做外扩）；A299 把那 5 颗也外扩之后，我们这侧
                //    与**原版同尺** —— 那条带 = `x ∈ [1771.57, 1794.86] × y ∈ [118.94, 149.30]` ≈ **23.3×30.4 px**
                //    （两侧的子件矩形都外扩 20，原版 ≈ 24×30）。
                //    ✅ **2026-10-12（A329）就地订正【x 那半】**：上面那个 x 区间是 **A308 之前**的两个端点 ——
                //    A308 把**邻居**那颗的内缩从「居中 8.763」改成 **8.151** ⇒ 邻居的右沿 `1794.86 → 1794.25`；
                //    A329 把**本颗**同样改了 ⇒ 本颗的左沿 `1771.57 → 1770.96`
                //    ⇒ 现在 = **`x ∈ [1770.96, 1794.25]`（宽 23.28 ≈ 同一条 23.3px 的带）**。
                //    ⚠️ **y 那半本件没复核**（照原文留着）—— 本件按 `OptIconT/OptIconH` 复算的两颗 padded
                //    矩形的 y 交叠是 `[51.18, 149.30]`（98.12px），与原文那个 `[118.94, 149.30]`（30.4px）
                //    **对不上** ⇒ 已记进 `H4_每日重置与小件.md` 的「没查清」，⛔ 别照抄也别顺手改。
                //    原版靠**深度**定胜负：
                //    解包实读窗根的 `m_Children` 顺序 —— 关窗钮是**最后一个**子件（`Deck Options` 之后）
                //    ⇒ 那条带里点下去**关窗**。我们这一侧的「谁压谁」是**队列 → z**（`PointerLayer.HitButton`：
                //    同队列比 z、**越小越靠前**），而本窗 9 颗命中区**全在 `QDIHit`、z 又全是 0** ⇒ 打平，
                //    胜负落在 `FindObjectsByType` 的返回序上（**不可靠**）。⇒ 把「最深」这件事显式写出来：
                //    本节点 z 往前挪一点点（相对量，不改渲染 —— 这张 quad 全透明、本就在本窗最上面）。
                //    🔴 **A299 起这条前移还担着第二件事**：那 5 颗 `Deck Options` 现在**一律往后**挪
                //    （`+HitZFront×(n−1−i)`，第 7) 节）⇒ 它们的 z ∈ [0, +0.04]，**都排在这颗（−0.01）之后**，
                //    与「关窗钮是窗根最后一个子件」逐位自洽（⛔ 别把任何一颗往后挪改成往前挪）。
                //    ⚠️ 改坏法：删掉这两句 ⇒ 那条带里谁赢变成**看运气**
                //      （`Editor/CollectionScene.cs` 的「关窗钮比邻居更深」那条会红）。
                if (closeHitNode != null)
                    closeHitNode.localPosition -= new Vector3(0f, 0f, HitZFront);
            }

            // 9) 🆕 A31：按 state 摆 8 颗钮的显隐（判据 → 本文件头那张表 / `DeckInfoControls__Initialize.c`）
            ApplyStateVisibility();
            // 10) 🆕 A65④：原版 `Initialize` 末尾那三条「接线层」（同一个方法里、**在显隐之后** ——
            //     原版那一段也在 SetActive 那一片之后，见 `DeckInfoControls__Initialize.c:190-243`）
            ApplyControlStates();
        }

        /// <summary>`Deck List`：卡组里的每一张（**同名合并成 `xN`**）摆成 360×58 的格。
        ///
        /// <para>🔴 **2026-10-12（A1531）照 `DeckListDrawer` 修一批** —— 本窗 `Deck List` 上挂的组件
        /// **就是卡组编辑窗左栏那一个类**（MB `-2787211753060071000` vs 左栏 `6974456956866981668`，
        /// 字段表逐字相同）⇒ 「一张卡一行 + 份数 / 排序 / 没有督军行 / 有防御卡 / 逐列填充 / 起点带内边距 /
        /// 份数只在 >1 时印 / `checkOwnership`」**与左栏同一条规则**。
        /// 逐条判据写在下面每一处（①–⑦）。</para></summary>
        void BuildDeckList(Transform root)
        {
            var deck = CurDeck;      // 🆕 T24：预组那一支从 `OverrideDeck` 来
            if (deck == null) return;

            // ① **一张卡一行 + 份数**。原版 `DeckListDrawer__Initialize.c:154-172`：遍历卡表时先问
            //    `Any(行 ⇒ 行.RawCard == 这张)`，命中就 `UICardInfoItem__SetCount(行, 行.Count + 1)`，
            //    没命中才 `SpawnCardInfo` 建新行。我们按 `CardDef.Id` 认同一张卡
            //    （与左栏 `DeckRuntime.DeckEntries` 同一把尺 —— 「哪些行」只许有一处定义）。
            var count = new Dictionary<string, int>();
            var cards = new List<CardDef>();
            if (deck.CardIds != null)
                foreach (var id in deck.CardIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    var c = CardDatabase.ResolveDeckEntry(id, CollectionData.Card);
                    if (c == null) continue;          // 卡表里查不到 ⇒ 不画（原版卡表里不会有这一档）
                    if (!count.ContainsKey(c.Id)) { count[c.Id] = 0; cards.Add(c); }
                    count[c.Id]++;
                }
            // 🔴 **督军不进来**（A1531 偏离②）：本窗 `showWarlord = 0` ⇒ 原版 `DeckListDrawer__Initialize.c:77-93`
            //    拿它套 `Where(卡种 != 10 /*督军*/)` ⇒ **列表里没有督军行**。
            //    判据链：`DeckInfoPopup__Open.c:79-82` 只把 `CheckOwnership` 塞进 options（本窗 `showWarlord`
            //    取 prefab 字段值 **0**）；`Initialize.c:36-50` 只在「options 那一格有值」时才覆盖它。
            //    ⚠️ 原来这里写 `if (!string.IsNullOrEmpty(deck.WarlordId)) { count[…] = 1; order.Insert(0, …); }`
            //      ⇒ 多出一行督军（而且它还占着第 0 格）。

            // ⑤（甲） **防御卡一定在列表里**：`CardDeck__GetLibraryInFull.c:29-42` 把**卡组那个槽**
            //    （`deck + 0x48`）的卡 `List.Insert(0, …)` 进卡表 ⇒ 它**不是**从 `CardIds` 来的，
            //    本窗这份卡表**不等于** `CardIds` ⇒ 这里先把它并进**待排**列表（原版排在哪儿它就排在哪儿）。
            //    🔴 钉第 0 格那件事是**另一截**（卡身上的两截判据），见 §⑤ 后半。
            var defensive = string.IsNullOrEmpty(deck.DefensiveId) ? null : CardDatabase.ResolveDeckEntry(deck.DefensiveId, CollectionData.Card);   // 防御卡也可能是异画条目（同 §① / `HUD:92/93`）
            if (defensive != null && !IsDefensiveRow(defensive)) cards.Add(defensive);

            // ② **排序 = 费用升序 → 本地化卡名**。原版 `DeckListDrawer__Reorder.c:33-40` =
            //    `OrderBy(键1).ThenBy(键2)`；`Initialize.c:112` 摆完所有行之后**无条件**调它、
            //    `AddCardToList.c:46` 也调（⇒ 什么时候都在排，没有「只在某态排」这一档）。
            //      · **键1 = 费用**：匿名函数 `b__22_0` 读 `*(int*)(card + 0x78)`，而
            //        `UICardInfoItem__SetCost.c` 拿**同一个** `card+0x78` 印费用文本并按其符号位开关费用圆
            //        ⇒ **字节码直读 = `CardDef.Cost`**。
            //      · **键2 = `RawCardScript.GetLocalizedCardName(card)` = 本地化卡名**
            //        ⇒ 我们喂 `CardText.Name(Name, NameZh)`，与左栏 `DeckRuntime.cs` **逐字同一句**。
            //    ⚠️ 末档 `Id` 只为**全序**：`List.Sort` **不稳定**，没有它、同费用同名的两张会随实现抖动
            //      （`CardDef` 按 `Id` 建 ⇒ 这一档恒定）。
            //    🔴 **原来这一路完全没有排序**（`order` = `deck.CardIds` 的出现序 —— 观感上「像按英文名排」，
            //      其实是数据本身就存成英文名序）。
            cards.Sort((a, b) =>
            {
                int c = a.Cost.CompareTo(b.Cost);
                if (c != 0) return c;
                c = string.CompareOrdinal(CardText.Name(a.Name, a.NameZh),
                                          CardText.Name(b.Name, b.NameZh));
                if (c != 0) return c;
                return string.CompareOrdinal(a.Id, b.Id);
            });
            // ⑤（乙） **防御卡被钉在第 0 格** —— 这一步判的是**卡身上的两截判据**（(甲) 在上面、已把它
            //    并进待排列表了）：
            //      · `DeckListDrawer__Reorder.c:82-89` 认出 `cardType == 0x14`（**`CardTypeOptions.Tactic`**）
            //        **且** `spellType == 0xd2`（**`SpellType.DefensiveCard = 210`**）的那一件；
            //      · 排完之后 `:135` 把它 `SetSiblingIndex(督军在否 ? 1 : 0)`，本窗 `showWarlord = 0`
            //        ⇒ **取 0**（= 钉到表首）。
            //    ⚠️ **不满足这两截的卡照样在列表里**，只是**不被钉**、按费用/卡名落在它自己该在的位置
            //      ⇒ 这就是上面 (甲) 那句「并进待排列表」与这里「钉」分开写的原因。
            //    ⚠️ 顺带更正一条我写过的错话：`0x14` 是 **`CardTypeOptions.Tactic`（计策）**、
            //      **不是**「防御卡」；「防御卡」是 **`SpellType.DefensiveCard = 210`** 那一截
            //      （两截的字段名读法 + 数据缺口 → `IsDefensiveRow` 的 doc）。
            //    🔴 **在我们这份数据上两条判据【恒同义】**（`IsDefensiveRow` = `Type == "defence"`，而
            //      `DeckEditorState.cs` 的 `DefensiveId` 只把 `Type == "defence"` 的卡写进 `DefensiveId` 槽
            //      ⇒ 「在槽里」蕴涵「是防御卡」），所以 (甲) 里那个 `!IsDefensiveRow` 分支**当前不可达** ——
            //      照原版的形状留着，⛔ 别删（数据换了就是它挡着）。
            // ⑤（丙） `DeckListDrawer__SpawnCardInfo.c:40-51`：本窗 `defensiveCardInfoItem = null`
            //    （亲读）**不影响**「画不画」—— 判空后**兜底**用通用 `cardInfoItem`(`param_1 + 0x20`)
            //    ⇒ **照样 `Instantiate` 建行**。（我们本来就只有一个行模板 = 兜底那一支。）
            var shown = new List<CardDef>();
            if (defensive != null && IsDefensiveRow(defensive)) shown.Add(defensive);
            shown.AddRange(cards);
            var holder = new GameObject("Deck List");
            holder.transform.SetParent(root, false);
            _listDrawer = holder.transform;

            // ⑥ **逐列填充**。原版 `Content` 的 `GridLayoutGroup`（解包实读，见 `ListRowCap` 的 doc）：
            //    `m_StartAxis = 1(Vertical)` + `m_Constraint = 0(Flexible)` ⇒ uGUI
            //    `GridLayoutGroup.cs:265-267` 取 `cellCountY`、`:350-351` 用
            //    **`positionX = i / cellCountY` · `positionY = i % cellCountY`**
            //    ⇒ **先往下填满一列（10 行）再换下一列**。
            //    🔴 **列数不是由宽度定死的 3**：`Flexible` 档的主力轴 = 行容量（`ListRowCap`），
            //      列数 = `ceil(张数 ÷ 行容量)` —— 30 张才恰好 3 列，≤10 张时是 1 列。
            //    🔴 原来写 `int c = i % cols, rr = i / cols` = `m_StartAxis = Horizontal` 那一档（**逐行**）。
            //    🔴 **2026-10-12（A1531⑥）起点也修了**：`RowT` 原来漏了 `Content` 的 `m_Padding.m_Top`
            //      （见 `RowPadL` 那条）⇒ 整块偏上 15px。
            int rowCap = ListRowCap;
            for (int i = 0; i < shown.Count; i++)
            {
                var card = shown[i];
                int n;
                if (!count.TryGetValue(card.Id, out n)) n = 1;   // 防御卡不在 `CardIds` 里 ⇒ 恒 1 张
                int c = i / rowCap, rr = i % rowCap;
                float x1 = RowL + c * (RowW + RowGapX);
                float y1 = RowT + rr * (RowH + RowGapY);
                var node = new GameObject("Row_" + i);
                node.transform.SetParent(holder.transform, false);
                node.transform.localPosition = Local3(root, x1, y1, x1 + RowW, y1 + RowH);

                // 🔴🔴 **2026-10-18（P1 · 报告第 1 条）：行底板换成原版那【三张图】。**
                //   判据 = `资料/普查产出_1018/R_DeckInfoPopup_对账.md` 的「行 Background / Rarity Gradient /
                //   Background Border」三行（全部 2026-10-18 现核）：
                //     · `Background`        = `40k_deck_cardlist_bg`                318×54 · 九宫 **(150,0,150,0)** · Sliced · 白 · **x+20.10 → x+360**, y 0→58
                //     · `Rarity Gradient`   = `40k_deck_cardlist_bg_rarityColorGradient` 114×54 · Simple · 白 · **x+225.54 → x+360**（压在 bg 之上）
                //     · `Background Border` = `40k_deck_cardlist_border`            11×11 · 九宫 **(5,5,5,5)**   · Sliced · 白 · **x+22.74 → x+360**
                //   改前 = `Solid(1,1,1,0.08)` 铺满 360 宽 ⇒ 线性空间下渲染成**中性灰 `#515050`**（实拍量过），
                //   而原版行底是**近黑 `#0C0C0A` α254 + 右侧稀有度渐变 + 一圈红边**（`R_底纹红黑_根因.md` §二）。
                //   🔴 三层各占一档（`QDIRow` → `QDIRowArt` → `QDIRowEdge`）：它们**互相重叠**，同档时谁盖谁随机。
                //
                // 🔴🔴 **2026-10-18（W2）稀有度 tint —— 判据 = 反编译 + prefab 字段，不是参考图采样。**
                //   ① **谁上色**：`decomp_full/UICardInfoItem__Initialize.c:139-156` 逐句 ——
                //      `CardRarityColorsSO.GetColor(colorsByRarity, PlayerItem.get_Rarity(card))` 拿到一个 Color，
                //      然后 `foreach (img in imagesToChangeColorByRarity) img.color = color`（vtable `+0x2a8` = `set_color`）。
                //   ② **哪两颗**：`_probe_deckinfo.py bundle_menus_assets_all "Deck Selector Card Info button"
                //      --class UICardInfoItem --pid 2994867481076140456`（= `Deck info Popup ▸ Info Panel ▸ Deck List ▸ Content`
                //      那一颗，⛔ 不是同名的另外 7 颗）现读 =
                //      **`imagesToChangeColorByRarity` = [`Rarity Gradient`, `Background Border`]**
                //      ⇒ **`Background`（行底）不在名单里** ⇒ 它保持 `m_Color = (1,1,1,1)` 白（原版就是这么写的）。
                //   ③ **哪张表**：同一颗 prefab 的 `colorsByRarity` = `m_FileID 0 / m_PathID -2272266055686004801`，
                //      在真包 `menus_assets_all.bundle` 里按 pid 解出来 **m_Name = `CardUIDisplayColorsSO`**
                //      （⚠️ **不是** `bundle_menus_assets_all/MonoBehaviour/CardRarityColorsSO.json` 那一份 ——
                //       那是**同一类的另一个实例**（pid 764426219195092032），数值完全不同，见 `Core/RarityColors.cs` 的文件头注）。
                //   ④ **色值**：`bundle_menus_assets_all/MonoBehaviour/CardUIDisplayColorsSO.json` 的 `colors[]` 六档逐条现读。
                //   ⚠️ 三张图**各自的白不是一回事**：`40k_deck_cardlist_bg` 贴图本身是**近黑**（中心 `#0C0C0A` α254，
                //      python 读 PNG 核过）⇒ 白 tint 出来就是原版的暗行底；而 `…_rarityColorGradient` 与
                //      `…_border` 两张贴图是**纯白 + alpha 渐变/描边**（渐变贴图 mean RGB 255/255/255、alpha 均值 60.8）
                //      ⇒ **白 tint 出来就是白条**（这就是本轮「行右段 #F9F9F8」的直接原因）。
                //
                //   🔴 **本轮真机采样目标色（供下一轮并排比）**：行左段 `#100C0B`、行右段 `#6B181D`（2026-10-18 第二轮）。
                //      按本表算出来：`Special` 档（α0.639）在渐变峰值（贴图 alpha ≈ 0.5）处 ≈ `(74,25,22)` = `#4A1916`，
                //      与采样值同量级；其余四档的色相各自不同（见 `Core/RarityColors.cs`）。
                var rarityTint = RarityTint(card.Rarity);
                Nine(node.transform, node.transform, "40k_deck_cardlist_bg", new Vector4(150f, 0f, 150f, 0f), 318f, 54f,
                     x1 + 20.10f, y1, x1 + RowW, y1 + RowH, QDIRow, "Row Bg");
                var gradQ = Img(node.transform, node.transform, CardArt.MenuUi("40k_deck_cardlist_bg_rarityColorGradient"),
                    x1 + 225.54f, y1, x1 + RowW, y1 + RowH, "Row Rarity Gradient", QDIRowArt, false);
                if (gradQ != null) gradQ.SetTint(rarityTint);
                Nine(node.transform, node.transform, "40k_deck_cardlist_border", new Vector4(5f, 5f, 5f, 5f), 11f, 11f,
                     x1 + 22.74f, y1, x1 + RowW, y1 + RowH, QDIRowEdge, "Row Border", rarityTint);
                // 🔴 **2026-10-18（P1 · 报告第 2 条）：费用圈 40×40 → 【64×64】**（原版 `Card Frame Cost Icon` 248×244
                //   挂 `AspectRatioFitter` **1:1 高控宽** ⇒ 行内实画 **64×64**、中心 **(x+30.12, y+29)**
                //   ⇒ 四边 = `x−1.88 → x+62.12` · `y−3 → y+61`（**左右上下都探出**行格 —— 原版就这样）。
                //   改前 40×40 @ `x+6..46` ⇒ 小了 24px（37.5%），参考图里费用圈明显比行文字大。
                Img(node.transform, node.transform, CardArt.MenuUi("Card_Frame_Cost_Icon"),
                    x1 - 1.88f, y1 - 3f, x1 + 62.12f, y1 + 61f, "Cost", QDIRowIcon, true);
                // 🆕 **A1205 接上**（`R5` §2·F #38–#40：原版 `Deck Selector Card Info button ▸ Content ▸
                //    Background ▸ Cost Image ▸ Cost` = `auto[18~50] · base 32 · 折行 1` ·
                //    `… ▸ banned Icon ▸ Card Name` = `auto[2~38] · base 27.69 · 折行 0` ·
                //    `… ▸ banned Icon ▸ Count` = `auto[2~32] · base 36 · 折行 0`）
                // 🔴 **2026-10-17（`A1207`）就地核到原版 MB**：`Deck info Popup/Info Panel/Deck List/Content/
                //    Deck Selector Card Info button/Content/Background/{Cost Image/Cost · Text fill/Card Name ·
                //    Text fill/Count}` 三份逐格现读 =
                //    `m_fontSize **50** · min 18 / max 50 / base 32 / 折行 1` ·
                //    `m_fontSize **38** · min 2 / max 38 / base 27.69 / 折行 0` ·
                //    `m_fontSize **32** · min 2 / max 32 / base 36 / 折行 0`
                //    （`MonoBehaviour_4164049220367124904 / -679054392775177816 / -4940484093667014232`）
                //    ⇒ 标称那一格原样照抄（三处原来统一传 26 是**抄错**；`R5` §5·2 登记的那条偏离坐实）。
                //    ⚠️ 「框也偏」那一半**不在本笔**（属 `A1226` 表 B）：我们 `Cost` 传的框 40 宽，
                //       原版那颗 `Cost Image/Cost` 的 `m_SizeDelta.x = 48.819`（同一条判据；按 `A1226` 一起收）。
                // ⚠️ `Cost Text` 是 `折行 = 1` 那一档 ⇒ `wrapPx` 必须给（只传 `autoMinPx` 是**死实参**）。
                //     🔴 **2026-10-17（铁律 5 就地订正）**：本行原文写「折行宽 / 自适应框宽 = **本格框宽** 40
                //     （`x1+6 … x1+46`）…… **这一格不是原版字段值**」—— **已过期**：下面那一段核到了原版
                //     MB 的 `m_SizeDelta.x = 48.819`（宽是字段值），高按 RM 表 B 的有效框 47.88。
                // 🆕 **2026-10-17（`N34②`/`N33`/`A1226` 表 B #38）：框 + 纵向档。**
                //   · 框：原版 `Deck Selector Card Info button/Content/Background/Cost Image/Cost` 的
                //     `RectTransform` 亲读 = 锚 `x 0.5→0.5`、`m_SizeDelta = 48.8191 × ≈0`（高由布局给的父格撑）
                //     ⇒ **宽 48.819**（我们原来传 40，−8.82）；高按 `RM_原版TMP框尺寸.md` 表 B 的 **47.88**
                //     （RM 自算 = 父格 55.7 × 锚跨度 0.776；按本 prefab 的 `GridLayoutGroup.cellSize.y = 58`
                //      自算是 49.66 —— 两者都 > `Pragati` 行盒 `0.9474 × 50 = 47.37` ⇒ 字号都停在 50，
                //      画面同值；取 RM 那一格并在报告里登记这条 1.8px 的差）。
                //   · 纵向：`m_VerticalAlignment = 8192 (Capline)` · `HorizontalAlignment = 2 (Center)` · 字体 Pragati。
                //   · 🔴 **2026-10-18（P1 · 报告第 2 条）：框与中心一起对齐费用圈** ——
                //     框 **48.82 × 49.66**、**中心 x+30.12**（= 上面那颗 64×64 费用圈的中心；y 中心 = 29）。
                //     改前框 40 宽、中心 x+26 ⇒ 整段字左偏 4.12。
                //     ⚠️ 高度取 **49.66**（= `GridLayoutGroup.cellSize.y 58 × 锚跨度`那一路，报告口径），
                //        改前写 47.88（RM 表 B）—— 两者都 > `Pragati` 行盒 `0.9474 × 50 = 47.37`
                //        ⇒ 字号都停在 50，**画面同值**，这里按报告口径统一。
                Txt(node.transform, node.transform, card.Cost.ToString(),
                    x1 + 30.12f - 24.41f, y1 + 29f - 24.83f, x1 + 30.12f + 24.41f, y1 + 29f + 24.83f, 50f, Align.Center,
                    "Cost Text", QDIText, wrapPx: 48.819f, autoMinPx: 18f, autoMaxPx: 50f, autoBasePx: 32f,
                    boxH: 49.66f, vAlign: Label.VAlign.Capline, face: TmpFont.Face.LatinCardBody);
                // ④ **卡名 = 本地化名**：原版那一栏喂的就是 `GetLocalizedCardName`（见 ② 的键2），
                //    而左栏 `DeckRuntime.cs` 用的是 `CardText.Name(def.Name, def.NameZh)`。
                //    🔴 原来写 `card.Name`（英文）⇒ **同一副牌弹窗英文、编辑窗中文**。
                // 🆕 **2026-10-17（`N33`）**：原版 `…/Text fill/Card Name` = `HorizontalAlignment 1 (Left)` ·
                //    `VerticalAlignment 8192 (Capline)` · 字体 Pragati（`MonoBehaviour_-679054392775177816` 亲读）。
                //    ⚠️ 纵向档必须在本函数内部先于 `AlignLeftOn` 落（见 `Txt` 的 `vAlign` doc）。
                // 🔴 **2026-10-18（P1 · 报告表「行 Card Name」行）：框与颜色**
                //    · 框 **x+64.29 → x+328.73**（改前 `x+52 → x+308` ⇒ 左沿 −12.29 / 右沿 −20.73，两边都窄）；
                //    · 颜色 **(.934,.934,.934)**（改前纯白；原版那颗 TMP 的 `m_fontColor` 实读值）。
                //    框宽变化会让 `SetWrapWidth`/自适应多出 264.44 的排布余量（原版就这么多）。
                var nameLb = Txt(node.transform, node.transform, CardText.Name(card.Name, card.NameZh),
                    x1 + 64.29f, y1, x1 + 328.73f, y1 + RowH, 38f, Align.Left,
                    "Name", QDIText, autoMinPx: 2f, autoMaxPx: 38f, autoBasePx: 27.69f,
                    vAlign: Label.VAlign.Capline, face: TmpFont.Face.LatinCardBody);
                if (nameLb != null) nameLb.SetColor(new Color(0.934f, 0.934f, 0.934f, 1f));
                // ⑥ **份数那颗只在 >1 张时才建**（A1531⑥ 同族第二条）：原版
                //    `UICardInfoItem__SetCount.c:34` = `SetActive(countLabel, 1 < count)`，
                //    而 `SpawnCardInfo.c:76` 建行时喂的 count 恒 **1** ⇒ **单张的行不印 `x1`**。
                //    左栏已按同一条规则做（`DeckRuntime.cs` 的 `bool showX = n > 1;`）——
                //    ⚠️ 那边是「建了再 `SetOn`」（它有一排复用的标签池）；本窗每次 `Build` 重画、
                //      没有池 ⇒ **不建** 与 `SetActive(false)` 等价。**规则同一条，机制不同**。
                if (n > 1)
                    // 🆕 **2026-10-17（`N33`）**：原版 `…/Text fill/Count` = `HorizontalAlignment 4 (Right)` ·
                    //    **`VerticalAlignment 4096 (Midline)`**（⛔ 不是 Capline —— 四颗里只有这一颗是 Midline）·
                    //    字体 Pragati（`MonoBehaviour_-4940484093667014232` 亲读）。
                    // 🔴 **2026-10-18（P1 · 报告表「行 Count」行）：框宽与颜色**
                    //    · 框宽 **22.87**、**右沿 x+351.60**（改前 `x+308 → x+352` = 44 宽）；
                    //    · 颜色 **(.933,.933,.933)**（改前纯白）。字号 fs32 本来就对，没动。
                    // 🔴 **2026-10-18（W2 · 第二轮实机验收第 2 条「`x2` 被裁掉」—— 复核实为**没被裁**，是**对比度**）**：
                    //    把 `shots/2026-10-18_卡组选择弹窗_第二轮/02_deckinfo.png` 按 3× 放大读像素：
                    //    `x` 与 `2` **两笔都在、笔画完整、没有任何一刀切边**；之所以「只看见 ×」是因为
                    //    他脚下那条 `Rarity Gradient` 当时被染成**近白 `#F9F9F8`**，白字压白底 ⇒ **`2` 溶进背景**。
                    //    实测量到的墨迹：右沿 ≈ **x+348.0**（右对齐到 351.60 之后扣掉字形右侧留白）、
                    //    行底右沿 x+360 ⇒ **离行右缘还有 ~12px，装得下**；纵向 = `Midline` 档、
                    //    墨迹中心与行心重合（行 400→468，字墨 425→443）。
                    //    ⇒ **本笔不改几何**（原版就是 22.87 宽 + 自适应 2~32/base36，我们的 `Txt` 已按它设；
                    //      `SetAutoFitBox` 把 `x2` 压到 ≈22.5px 宽确实收进了 22.87 的框里）。
                    //      修好第 1 条（稀有度 tint ⇒ 行底变暗）之后这颗 `x2` 自然就看得见了。
                    //    ⛔ **不许**为了「让它看见」去把框加宽 —— 22.87 是原版 `m_SizeDelta.x`。
                    //   🔴 **2026-10-18（`A2133` · 铁律 5 就地补上「高」那一半）**：本颗原版 RT
                    //     （`-327133057421637208`）的 anchors y = **0.07 → 0.93**（跨度 **0.86**）·
                    //     `m_SizeDelta.y = 0` ⇒ 框高 = 父行高 **58 × 0.86 = 49.88**（⛔ 不是整行 58）。
                    //     它是 `Text fill` 的布局子件（`childControlHeight = 1 · childForceExpandHeight = 1`）
                    //     ⇒ 高由父内高给。改前传整行 58（差 8.12px），自检那条「框高 = 58」是**假绿**。
                    //     ⚠️ 节点仍居行心（锚跨度中心 = (0.07+0.93)/2 = 0.5），所以只补 `boxH`、不动摆位。
                    //     判据 → `Editor/CollectionScene.cs` 的 `A2133` 那一段（含 RT 逐字段实读）。
                    {
                        var cntLb = Txt(node.transform, node.transform, "x" + n,
                            x1 + 351.60f - 22.87f, y1, x1 + 351.60f, y1 + RowH, 32f,
                            Align.Right, "Count", QDIText, autoMinPx: 2f, autoMaxPx: 32f, autoBasePx: 36f,
                            boxH: 49.88f, vAlign: Label.VAlign.Midline, face: TmpFont.Face.LatinCardBody);
                        if (cntLb != null) cntLb.SetColor(new Color(0.933f, 0.933f, 0.933f, 1f));
                    }
                // ⑦ **`checkOwnership` 那道闸**（见 `CheckOwnership` 的 doc；本地恒不触发）
                if (CheckOwnership && n > CardProgress.Owned(card.Id, card.Rarity))
                    DimRow(node.transform, OwnershipDimAlpha);
                Rows.Add(node.transform);
            }
        }

        /// <summary>「这张卡是不是**防御卡**」—— 原版是**两截**判据（两处逐字相同）：
        /// **① `card + 0x94 == 0x14`**（= `CardTypeOptions.**Tactic** = 20` —— ⛔ **不是**「防御卡」，
        /// 是**计策**这一大类的卡种）**且 ② `card + 0x90 == 0xd2`**（= `SpellType.**DefensiveCard** = 210`）。
        /// 出处 = `DeckListDrawer__SpawnCardInfo.c:40`（选哪套行模板）·
        /// `DeckListDrawer__Reorder.c:82-89`（谁被 `SetSiblingIndex` 钉到第 0 格）。
        ///
        /// <para>🔴 **两个偏移对应的字段名（2026-10-12 读出来的）**：`RawCardScript`
        /// （签名桩 `d:/2/Warpforge_code/Scripts/Assembly-CSharp/RawCardScript.cs`）按**声明序**布局 ——
        /// 从**已知锚点** `manaCost`(**+0x78**，`UICardInfoItem__SetCost.c` 亲读) 往下顺着数：
        /// `questTimes(4)` → `alternateArts(8，数组引用)` → `currentAlternateArt(8，引用)` →
        /// **`spellType(4) = +0x90`** → **`cardType(4) = +0x94`** —— 落点与**另一个已知锚点**
        /// `+0x94 == 10`（`CardTypeOptions.Hero`，`Initialize.c:77` 的 `Where` 亲读）**逐个自洽**
        /// （`0x94 − 0x78 = 28 = 4+4+8+8+4`）。
        /// 两个枚举逐值亲读：`CardTypeOptions.Tactic = 20`、`SpellType.DefensiveCard = 210`。</para>
        ///
        /// <para>⚠️ **数据缺口（如实标，⛔ 不许当「已复刻」）**：我们的 `cards_engine.json`
        /// （键 = attack/cost/desc/descZh/faction/health/id/keywords/name/nameZh/ranged/rarity/subtype/type）
        /// **没有 `spellType` 这一列** ⇒ **②那半截落不了地**，这里退回 `CardDef.Type == "defence"`。
        /// 它是**我们自己的合并标签**（`工具/gen_cards_engine.py` 原样搬源数据那个串），
        /// 但**与权威侧数目吻合**：39 张 = PnP 成品图 `d:/2/Warpforge部队卡片/*/5防御卡/` 13 阵营 × 3
        /// ⇒ 指同一个集合（⚠️ 这是**另一次分类**、⛔ **不是**字节读出来的原版字段）。
        /// ⚠️ **`Subtype == "Defence"` 不能用**：那一列是**卡面橙字**（展示串），只有 **36** 张 ——
        /// 少 `Divination Menhir`[Stratagem] / `Halls of Legend`[Spell] / `Watch Tower`[Structure] 三张。
        /// ⇒ **拿到远端 `allcards`（含 `spellType`）之后，这一支要换成 `spellType == 210`**；
        /// 在换之前，「钉第 0 格」这件事在我们的数据上**恒与 `Type == "defence"` 同义**，已足够。</para>
        /// <para>用途只有一处：`BuildDeckList` 用它决定那张防御卡**钉不钉第 0 格**
        /// （`Shell/PracticeModePopup.cs` 的卡列表也转调这一支 —— **判据不抄第二份**）。</para></summary>
        public static bool IsDefensiveRow(CardDef c) { return c != null && c.Type == "defence"; }

        // ============================================================ 🆕 2026-10-18（W2）：行上那两颗的**稀有度色**

        /// <summary>行上那两颗（`Rarity Gradient` + `Background Border`）该上的色
        /// = 原版 `CardUIDisplayColorsSO.GetColor(card.cardRarity)`。
        ///
        /// <para>🔴 **2026-10-18（`N102`）收口：表已搬进 `Core/RarityColors`（全工程唯一一份）** ——
        /// 本类与 `Deck/DeckRuntime.cs` 都只**转调**它，⛔ 别再往这里抄第二份。
        /// 判据全链（谁上色 / 哪两颗 / 哪张表 / 色值 / 全包 15 颗 `UICardInfoItem` 的 `colorsByRarity`
        /// 逐颗现核）+ 两个保留项（量纲 gamma/linear、fallback 常量没解出）→ `Core/RarityColors.cs` 的文件头注。</para></summary>
        public static Color RarityTint(string rarity) { return RarityColors.Tint(rarity); }

        /// <summary>原版 `UICardInfoItem__SetCount.c:42-56` 用来压暗整行的那个 alpha
        /// （`GameAssembly.dll` RVA `0x34B2BB4` 读 4 字节 = `0x3F000000`）；够数那一档是 RVA `0x34B2BB8`
        /// = `0x3F800000`（= 1.0，即不压）。</summary>
        public const float OwnershipDimAlpha = 0.5f;

        /// <summary>把一行整体乘上 alpha `a`。
        /// <para>⚠️ **机制与原版不同、数相同（如实记）**：原版落在 item 的 `CanvasGroup.alpha`
        /// （`UICardInfoItem__SetCount.c:43` 那个字段）；我们这侧 `Battle/ImageQuad.cs` / `Battle/Label.cs`
        /// 都是**世界空间 `MeshRenderer`**（ImageQuad 文件头：没有 uGUI）⇒ `CanvasGroup` 传不下去
        /// ⇒ 用本工程既有的着色口（`ImageQuad.SetTint` / `Label.SetColor`）把同一个数落下去。
        /// ⚠️ `Label` 的**点阵后端** `SetColor` 只重烘贴图（`Battle/Label.cs` 的 `SetColor`）——
        /// 那条路上 alpha 会不会真变**没验过**（本闸本地恒不触发 ⇒ 没有触发的画面可看）。如实记，不吹。</para></summary>
        static void DimRow(Transform t, float a)
        {
            foreach (var q in t.GetComponentsInChildren<ImageQuad>(true))
            {
                var c = q.Tint;
                q.SetTint(new Color(c.r, c.g, c.b, c.a * a));
            }
            foreach (var lb in t.GetComponentsInChildren<Label>(true))
            {
                var c = lb.color;
                lb.SetColor(new Color(c.r, c.g, c.b, c.a * a));
            }
        }

        // ============================================================ 🆕 2026-10-03（A10）：`Deck Info` 抽屉

        Transform _listDrawer, _infoDrawer;

        /// <summary>`Deck Info`（原版 `DeckInfoDrawer`，与 `Deck List` **同矩形**、出厂 `INACT`）。
        /// 逐值 = `python 工具/menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 8`（2026-10-03）。
        /// 🔴 **两处 `localScale`**：`Deck Information cost drawer` **1.8**、`Cardback` **1.85**
        /// —— 原版是把小图放大画的，所以真画出来的尺寸 = 序列化 rect × 那个倍数（**照乘**）。</summary>
        void BuildDeckInfoDrawer(Transform root)
        {
            var go = new GameObject("Deck Info");
            go.transform.SetParent(root, false);
            var b = go.transform;
            CostRowCounts.Clear();

            // ① 标题那条（原版工厂串是葡语占位 `Cartas / Coste`，但组件上挂的 `Localize.mTerm` 是
            //    `Demo/CardCostBalance`（en `Card / Energy cost` · zh `卡/能量成本`）⇒ **走词条**。
            //    🔴 **2026-10-17（`A1511(b)`）就地订正（铁律 5）**：原来写「我们写英文 `Cards / Cost`（这一处文案是我们挑的）」
            //    —— 那句**不成立**：原版有 `mTerm`，不是自由文案。
            // 🆕 **A1205 接上**（`R5` §2·F #41：`Info Panel ▸ Deck Info ▸ Deck Information Cost/balance text`
            //    = `auto[10~44] · base 22.3 · 折行 1`）。折行档 = 1 ⇒ `wrapPx` = 本格框宽（同上那条说明）。
            Txt(b, b, Loc.T("Demo/CardCostBalance"), DiHeadL, DiHeadT, DiHeadR, DiHeadB, 44f, Align.Center,
                "Deck Information Cost/balance text", QDIText,
                wrapPx: DiHeadR - DiHeadL, autoMinPx: 10f, autoMaxPx: 44f, autoBasePx: 22.3f,
                face: TmpFont.Face.LatinCardBody);

            // ② 费用曲线（9 行 = 费用 0..8）
            BuildCostDrawer(b);

            // ③ 卡背（`Cardback` 210×305 @ 中心 (1466,552.6) · **scl 1.85**）
            {
                var info = CurInfo;  // 🆕 T24：预组那一支从 `OverrideInfo` 来
                var tex = CardArt.DeckCardback(info.CardbackId, info.Faction);
                float w = DiCbW * DiCbScl, h = DiCbH * DiCbScl;
                if (tex != null)
                {
                    var cbq = Img(b, b, tex, DiCbCX - w * 0.5f, DiCbCY - h * 0.5f, DiCbCX + w * 0.5f, DiCbCY + h * 0.5f,
                                  "Cardback", QDIRow, false); BuildCardbackFront(b, tex);
                    // 🔴 **2026-10-18（P1 §2·2 · 报告第 6 条）**：原版 `Cardback` 带 **`↻ +1.60°`**
                    //   （`menu_dump … "Deck info Popup" --depth 12` 的 `↻1.60°`；改前我们画的是正的）。
                    //   旋转中心 = 枢轴（节点中心 = 视觉框中心）—— 矩形/缩放**不动**（表里给的也是未旋转帧）。
                    //   ⚠️ 原版它下面还有一层 `Cardback Front`（`↻ -3.43°`），我们这一层**本来就没建**（老账）。
                    if (cbq != null) cbq.transform.localRotation = Quaternion.Euler(0f, 0f, CardbackRotDeg);
                }
                else
                    Debug.Log("[DeckInfo] 卡背取不到（`" + (info.CardbackId ?? "") + "` / 阵营 "
                              + (info.Faction ?? "") + "）⇒ `Cardback` 那一层不画，出声");
            }

            // ④ `Lore Text`（出厂 **INACT**）⇒ 照纪律**不建**；而且我们**没有 lore 字段**（老账）
            Debug.Log("[DeckInfo] `Deck Info/Lore Text` **不建**：原版出厂 `act=N`，而且 lore 文本在服务端 —— "
                      + "我们引擎里**没有 lore 字段**（同 `CardDetailPopup` 那条老账）⇒ 如实说明，不编文案");

            go.SetActive(false);           // 出厂 INACT（只有 `Deck List` 那一面开着）
            _infoDrawer = b;
        }

        /// <summary>`Deck Energy Cost Drawer` 那 9 行。**画法只此一份** ⇒ 转调 `Core/CostCurveDrawer`
        /// （练习窗那扇走同一个函数，只是 `localScale` 是 1.2）。几何与判据全在那个文件里。</summary>
        void BuildCostDrawer(Transform b)
        {
            var counts = CostCurveDrawer.Counts(CurDeck, CollectionData.Card);   // 🆕 T24：预组那一支从 `OverrideDeck` 来
            CostCurveDrawer.Build(b, DiDrawerCX, DiDrawerCY, DiDrawerScl, counts, Q(QDIRow), Q(QDIText));
            CostRowCounts.AddRange(counts);
        }

        // ============================================================ 交互

        void OnButton(string key)
        {
            if (key == "Edit Deck")
            {
                // 🆕 **2026-10-17（T24）**：`OverrideDeck != null` = 这一副是**外面送进来的**（选卡组弹窗 / 聊天分享）。
                //   🔴 **2026-10-31（B104_P26 · P2-1）就地订正（铁律 5）**：这里原来一律 `LogWarning + return`
                //   （「我们没有它的库下标 ⇒ 不开编辑器」）—— 那正是**聊天卡组分享的死路**：原版
                //   `DeckInfoPopup__EditDeck.c` 对**同一个 `CardDeck` 类型**直接
                //   `WindowsManager.OpenWindow<DeckEditingWindow>(context.Deck)`。
                //   ⇒ 我们现在有等价交接口（`CollectionData.PendingNewDeck` + `CollectionWindow.GoNewDeck()`，
                //   见 `HandToEditor()`）⇒ 这一支改为**真的交给编辑器**；`Import` 态放到下面 `CanImportDeck` 闸之后
                //   （原版顺序：先校验、再交接），⛔ 别在这一支里提前 return 把闸绕过去。
                if (OverrideDeck != null && State != DeckInfoState.Import)
                {
                    HandToEditor();
                    return;
                }
                // 🆕 **A65②**：原版 `DeckInfoPopup.EditDeck` 的**头一道闸**（`DF:DeckInfoPopup__EditDeck.c:21-45`）：
                //   `if (context.State == 1 /*Import*/ && !CanImportDeck(popup, context.Deck)) { 弹错误提示; return; }`
                //   ⇒ **state 1 这一态下点它，原版是「弹提示、不进编辑器」**。
                //   ⚠️ 我们**没有 state 1 的调用点**（原版那条是 `ChatMessageUI.OnMessageClicked`）⇒ 这一段在本 build
                //      里是**死档**，但字段是 public（自检造得出来）⇒ 照判据摆着，**不许静默**。
                //   ✅ **2026-10-17（界面线 `A1852`）就地订正（铁律 5）**：以上两句都过期 ——
                //      ① 官方 13 语言表 **2026-10-14 起就在本地**（`Resources/official_loc_13lang.json`），
                //         这条键的值 = 官方原文、**带 `{0}`**，不再「读不到」；
                //      ② `{0}` 的语义**已查实** = **这副卡组督军的阵营名**
                //         （判据 = `d:/2/tools/decomp_full/DeckInfoPopup__EditDeck.c`：
                //         `string.Format(GetTranslation("MenuDeck/CantImportDeck"), CardArmyToString(deck.Warlord.Army))`）。
                //      ⇒ 拼装只走 `CantImportDeckMessage`（唯一一处）；⛔ 别再往后拼卡组名/督军名。
                if (State == DeckInfoState.Import && !CanImportDeck(CurDeck))
                {
                    var wl = CurWarlord;
                    string msg = CantImportDeckMessage(wl);
                    Debug.LogWarning("[DeckInfo] state = Import 且 `CanImportDeck == false` ⇒ **不进编辑器**"
                                     + "（原版 `DeckInfoPopup.EditDeck` 那条闸）；提示文案 = 官方原文 "
                                     + "`MenuDeck/CantImportDeck`（`{0}` = 督军阵营名 `"
                                     + (wl != null ? CardText.Faction(wl.Faction) : "") + "`）");
                    // 🔴 **2026-10-28（B89-E16c）订正（铁律 5）**：原版这一支是 `UIMessageController.ShowError`（**瞬时红横幅、没有按钮**；判据 = `DeckInfoPopup__EditDeck.c:21-45`）—— 原来那句「弹窗唯一那颗钮走词条 `MainMenu/General/OK`」**已作废**。
                    //   模态弹窗（`WindowsManager.ShowPopUp`，**要玩家点一下**）**不是**它的等价物 ⇒ 改走 `MessageToast.ShowError`；⛔ 别改回 `ShowPopUp`（B89-E16b 报告 §3·3）。
                    MessageToast.ShowError(msg, false);   // `msg` = `CantImportDeckMessage(...)`，已是明文（原版 `localize = 0`，尾参那个 `0` 是 IL2CPP `MethodInfo*`）
                    return;
                }
                // 「进编辑」**只有一份实现**（`CollectionWindow.GoEdit`）—— 收藏窗那条路也走它；
                // 外部送进来的（无库下标）走 `HandToEditor()`（P2-1：原版交的是**卡组对象**，不是下标）。
                if (OverrideDeck != null) { HandToEditor(); return; }
                CollectionWindow.GoEdit(DeckIndex);
                Close();
                return;
            }
            if (key == "Select Deck")
            {
                // 🆕 **2026-10-17（T24）**：原版这一下**由调用方给的动作说了算** ——
                //   `DeckInfoControls__OnSelect`（`decomp_full/DeckInfoControls__OnSelect.c`）的头两句是
                //   `popup.Close()` → 再看 `context.SelectButton`（`+0x20`）非空则 `Invoke` 它的动作。
                //   选卡组弹窗给的那个动作 = `DeckSelectionPopup.__c__DisplayClass13_0.<UpdateInfo>b__0`
                //   = 「关选卡组窗 + `context.Callback(这一副)`」。
                //   ⇒ 我们两个动作合收在 `OnSelectDeck`：**先关自己、再交给它**（顺序照原版）。
                //   ⚠️ `OnSelectDeck == null` = 老口径（收藏窗 / 自检那几处直接 `Create` 出来的），走下面原逻辑。
                if (OnSelectDeck != null)
                {
                    Debug.Log("[DeckInfo] `Select Deck` ⇒ 关本窗，把选择交给调用方的动作"
                              + "（原版 `DeckInfoControls.OnSelect`：`popup.Close()` → `context.SelectButton`）");
                    Close();
                    OnSelectDeck();
                    return;
                }
                // 🔴 **2026-10-13（A600）**：`CollectionData.Select` 现在**有出口**了（返回 `bool` + `LastSelectError`）——
                //   原来这里紧接着就**无条件**打「已选中」，而它内部那次落盘失败会被吞掉
                //   （`BattleDriver.PickSavedDeck` 是**从磁盘重读**的 ⇒ 切场景后这一下选择**静默失效**、
                //   战斗拿的是磁盘上那套旧的）。
                //   🔴 **2026-10-31（B104_P26 · P5-2）就地订正（铁律 5）**：原来失败也**无条件 `Close()`** ——
                //   玩家看到窗关了、以为选中了，而磁盘/战斗拿的是上一套（静默失败）。
                //   现在：成功才关窗；失败**留窗**并上屏（原版 `Select` 不会失败 —— 它上传云端；本地落盘才会）。
                //   🔶 自己设计（非原版）：失败出口用本窗既有红横幅 `MessageToast.ShowError`（同 `CanImportDeck` 那条闸）·
                //   原版没有对应文案（`MenuDeck/Error/*` 里没有「选中失败」）；`LastSelectError` 是诊断串 ⇒ 去掉 `**` 再上屏 ·
                //   调度台 2026-10-31 裁定（P5-2）。
                if (CollectionData.Select(DeckIndex))
                {
                    Debug.Log("[DeckInfo] 已选中「" + CurInfo.Name + "」");
                    Close();
                    return;
                }
                Debug.LogWarning("[DeckInfo] 选中卡组失败：" + CollectionData.LastSelectError);
                MessageToast.ShowError(("选中卡组失败：" + CollectionData.LastSelectError).Replace("**", ""), false);
                return;
            }
            if (key == "Practice Deck")
            {
                // 🆕 A65④①：原版这颗钮的 `interactable = DeckUtility.ValidateDeck(deck, …)` ⇒ 判假时**点了不生效**
                if (Blocked("Practice Deck", PracticeDeckInteractable)) return;
                // 🆕 2026-10-03：**照原版那条链**（这一副 = 我的；再挑对手那一副）——
                //   原来这里只开练习窗、并把缺口写进日志，现在接上（判据见 `SelectPracticeOpponentDeck`）。
                SelectPracticeOpponentDeck();
                return;
            }
            if (key == "Default Deck")
            {
                // 🔶 自己设计（非原版）：原版离线版 `OnDefaultDeckButton` → `SetOnlineDefaultDeck(_lastDeckInfoContext.Deck, "deckInfo")`
                //    ⇒ 这里 = 把本窗 `CurDeck`（= `context.Deck`）存为该模式的默认卡组（实现在类尾 `OnDefaultDeckButton`）。
                OnDefaultDeckButton();
                return;
            }
            NotBuilt("`" + key + "` —— 见 `Shell/DeckInfoPopup.cs` 文件头「没建的」");
        }

        // ============================================================ 🆕 2026-10-03：`Practice Deck` 那条链
        //   （原版 `DeckInfoPopup.SelectPracticeOpponentDeck` → `StartPracticeMatch`；判据 → 文件头那段订正）

        /// <summary>最近一次由 `Practice Deck` 开出来的选卡组窗（自检用）。</summary>
        public static DeckSelectionPopup LastOpponentSelection;

        /// <summary>
        /// 原版 `DeckInfoPopup.SelectPracticeOpponentDeck`：`WindowsManager.OpenWindow(deckSelectionPopup,
        /// context{ Deck = **这一副**, Callback = StartPracticeMatch, Filter = null, GameMode = Classic })`，
        /// **开完就把自己关掉**（`DeckInfoPopup__SelectPracticeOpponentDeck.c:41-45`；虚表 `+0x1b8` = `Close`）。
        ///
        /// 🔴 **开的那扇窗选的是【对手】卡组** —— 所以原版默认就落在「预组卡组」页（对手多半是预组）。
        /// 我们**直接用已有那扇** `DeckSelectionPopup`（不另建），并照原版把「**这一副**」当「当前卡组」传进去 ——
        /// 它唯一的用处是**模式筛选**（`DeckSelectionPopup.__TryOpen_b__10_0`：候选 `gameMode` 必须等于当前卡组的）
        /// ⇒ 对应我们的 `ModeFilter = 这一副的 gameMode`。
        /// </summary>
        public void SelectPracticeOpponentDeck()
        {
            LastOpponentSelection = null;
            if (Manager == null) { Debug.LogWarning("[DeckInfo] 没有 `WindowsManager` ⇒ 开不了「挑对手卡组」那扇窗"); return; }
            var info = CurInfo;     // 🆕 T24：预组那一支从 `OverrideInfo` 来（这一支在预组上不可达：Practice 钮按 isPlayerDeck 藏）
            int mine = DeckIndex;                       // 闭包别抓 `DeckIndex`（关窗后这个对象还可能被复用）
            var w = DeckSelectionPopup.Create(Manager, pick => StartPracticeMatch(mine, pick),
                                              modeFilter: info.GameMode);
            Manager.OpenWindow(w);
            LastOpponentSelection = w;
            Debug.Log("[DeckInfo] `Practice Deck` ⇒ 开选卡组窗挑**对手**（原版 `SelectPracticeOpponentDeck`："
                      + "context 里那副「" + info.Name + "」= **我**的卡组 = `playerDeck`，回调回来那副才是 `enemyDeck`）");
            Close();                                    // 原版开完那扇窗就关自己
        }

        /// <summary>
        /// 原版 `DeckInfoPopup.StartPracticeMatch(对手那副)`：`ShowPopUp(等待窗)` →
        /// `CreatePlayerBattleData(**自己**那副)` → `GameStaticData.CheckHiddenCardsInDeck(**自己**那副)` —
        /// **有隐藏卡 ⇒ 弹提示 + 不开打**；否则 `MatchMakerManager.StartMatch(OwnDeckTraining(0xc),
        /// …, playerDeck: 自己那副, enemyDeck: 对手那副)`。
        ///
        /// ⚠️ **两处如实差别**：① 原版 `StartMatch` 是**联机**匹配（匹配不到才落 bot），我们是**打 bot**；
        /// ② 原版那扇等待窗走 `ShowPopUp`，我们的等待窗 = 练习窗里那扇 12 秒 `Searching Oponent Popup`
        /// （我们这条开战链长在 `PracticeModePopup` 上，故借它当宿主）。
        /// </summary>
        public void StartPracticeMatch(int ownDeckIndex, DeckSelectionPopup.DeckPick opponent)
        {
            var mine = CollectionData.Raw(ownDeckIndex);
            // ① 原版那句 `GameStaticData.CheckHiddenCardsInDeck(context.Deck)` —— 查的是**自己**那副
            if (PracticeModePopup.HasHiddenCards(mine, out string hiddenWhy))
            {
                Debug.LogWarning("[DeckInfo] 我这副「" + (mine != null ? mine.Name : "?") + "」里有**隐藏卡** ⇒ "
                                 + "**不开打**（原版 `CheckHiddenCardsInDeck` 那一支）" + hiddenWhy);
                // 正文走词条（键 `MenuDeck/Error/HiddenCards`；ZH 列与改前逐字相同）。
                // ⚠️ 拼在后面的 `hiddenWhy` 是**自检注入向的诊断串**（P3 §③·D 判 ②、未进表）⇒ 英文档下这条会是
                //    「英文正文 + 中文诊断」的混合体。如实记着，**不是静默**。
                if (Manager != null)
                    Manager.ShowPopUp(Loc.T("MenuDeck/Error/HiddenCards") + hiddenWhy, Loc.T("MainMenu/General/OK"), null);
                return;
            }
            Debug.Log("[DeckInfo] 隐藏卡检查过了 ⇒ 开打（原版 `CheckHiddenCardsInDeck` 返回假那一支）"
                      + (string.IsNullOrEmpty(hiddenWhy) ? "（⚠️ 见 `PracticeModePopup.HasHiddenCards`："
                        + "这个检查在我们的数据上恒为假，已出声）" : hiddenWhy));
            // ② 开练习窗 + 立即开打（原版 `ShowPopUp(等待窗)` → `StartMatch`）
            // 🔴 **2026-10-15（A383）**：**本局的 `PlayModes` = `OwnDeckTraining 12`** —— 判据 = 原版这一支
            //   调的就是 `MatchMakerManager.StartMatch(OwnDeckTraining(0xc), …, playerDeck: 自己那副,
            //   enemyDeck: 对手那副)`（`DeckInfoPopup__StartPracticeMatch.c`，见本方法头注）。
            //   🔴 **它不是练习窗那一条** `OfflinePractice 6`（`PracticeEvent.get_EventPlayMode`，VA 0x1808B66B0）
            //   —— 两条链共用 `PracticeModePopup` 当开战宿主，**模式号必须由调用方声明**
            //   （`PracticeModePopup.StartPracticeMatch(…, playMode)` 没有默认值，就是为了逼这一句显式）。
            PracticeModePopup.StartPracticeMatch(Manager, ownDeckIndex, opponent, GameMode.OwnDeckTraining);
        }

        void OnOption(string key)
        {
            if (key == "Delete")
            {
                // 🆕 T24：预组那一支（`OverrideDeck != null`）没有库下标 ⇒ 不可删。
                //   原版这条钮按 `state == 0 && isPlayerDeck` 显隐，而选卡组弹窗那条路两半都不成立
                //   （state 3、预组 isPlayerDeck=false）⇒ **实际不可达**；留着出声。
                if (OverrideDeck != null) { Debug.LogWarning("[DeckInfo] `Delete`：这一副是外面送进来的（没有库下标）⇒ **不删**"); return; }
                // 🆕 A65④③：原版 `deleteButton.interactable = (卡组数 > 1)` ⇒ 只剩一套时点了不生效
                if (Blocked("Delete", DeleteInteractable)) return;
                // 🔴 **2026-10-25（K3）就地补齐（铁律 5 / 11）**：原版**先弹确认窗再删**，我们原来是**点了就删**。
                //   判据（第一权威 = 反编译方法体）`d:/2/tools/decomp_full/DeckInfoPopup__DeleteDeck.c`：
                //     `WindowsManager.ShowPopUp(this, <正文键>, localizeTexts:1, closeOnEsc:0,
                //                              primaryButton=<Delete 那颗>, secondButton=<Cancel 那颗>, 0)`
                //   三个 `DAT_` 逐个按「ImageBase 0x180000000」回 RVA、再查 `stringliteral.json`：
                //     · `DAT_1842cffe8` → `0x42CFFE8` = **`MenuDeck/HUD/DeleteDeckCheck`**
                //       （官方值 = `Do you want to delete this deck?` / `您想删除这个卡组吗？`）
                //     · `DAT_184276d78` → `0x4276D78` = **`Demo/FriendsMenu/DeleteFriendButton`**
                //       ← ⚠️ **原版自己复用了「删好友」那颗键**（官方值 `Delete` / `删除`），⛔ 别「纠正」成别的键
                //     · `DAT_1842be120` → **`MainMenu/General/Cancel`**（`Cancel` / `取消`）
                //   左钮 = **Delete**（action = `<DeleteDeck>g__Delete|27_0`：关本窗 + `InventoryManager.Remove` +
                //   `PlayerDataManager.DeleteDeck`）· 右钮 = **Cancel**（只关确认窗）。
                //   ⇒ 我们照同一次序：`ShowPopUp(正文, 左钮字, 删, 右钮字, 不删)`。
                if (Manager != null)
                {
                    // 左钮 = **Delete**（删 + 关本窗）· 右钮 = **Cancel**（只关确认窗）——
                    // 两条回调都**必须**关确认窗（我们的 `WindowButton.onClick` 不会自动关；
                    // 原版那颗钮的 `OnPress` 与关窗是两个监听，见 `CardDetailPopup.HideCraftConfirm` 的 doc）。
                    DeleteConfirmPopup = Manager.ShowMessagePopUp(KeyDeleteConfirmText,
                                                                  KeyDeleteConfirmOk, DeleteDeckNow,
                                                                  KeyDeleteConfirmCancel, HideDeleteConfirm);
                    Debug.Log("[DeckInfo] `Delete` ⇒ 照原版**先弹确认窗**（正文 `" + KeyDeleteConfirmText + "`；"
                              + "左钮 `" + KeyDeleteConfirmOk + "` / 右钮 `" + KeyDeleteConfirmCancel + "`）");
                    return;
                }
                // 没有 `WindowsManager`（纯逻辑自检那一档）⇒ 无法弹窗：**直接删 + 出声**（⛔ 不静默假装弹过）
                Debug.LogWarning("[DeckInfo] 没有 `WindowsManager` ⇒ **弹不出确认窗**，本条走「直接删」（自检档）");
                DeleteDeckNow();
                return;
            }
            if (key == "Duplicate")
            {
                // 🆕 T24：同 `Delete` —— 预组那一支没有库下标，不可复制（实际不可达，见上）。
                if (OverrideDeck != null) { Debug.LogWarning("[DeckInfo] `Duplicate`：这一副是外面送进来的（没有库下标）⇒ **不复制**"); return; }
                // 🆕 A65④③：原版 `duplicateButton.interactable = (卡组数 < GameStaticData.totalCustomDecks)`
                if (Blocked("Duplicate", DuplicateInteractable)) return;
                string nm = CollectionData.DuplicateDeck(DeckIndex);
                if (!string.IsNullOrEmpty(nm)) { Debug.Log("[DeckInfo] 已复制成「" + nm + "」"); Close(); }
                // 🔴 **2026-10-13（A548）**：原来是「复制失败（`DeckLibrary.Duplicate` 返回空）」——
                //   空串有**两种**成因（下标越界 / 写盘失败），那一句把原因**一律归给「返回空」**。
                //   A548 当时只能拿「调用前后 `DeckCount()` 变没变」那个**间接判据**分两半
                //   （⛔ 拿不到 `LastError`：`CollectionData.Lib` 是私有的）。
                // 🔴 **2026-10-13（A611）**：`CollectionData` 现在**有出口了**（`LastDuplicateError`，
                //   与 `LastDeleteError` 逐条同形）⇒ **直接打它的原话**；上面那个 `DeckCount()` 间接判据
                //   **已删**（同一条规则留两处 = 迟早不一致，CLAUDE.md §三 —— 而且它现在也判不出更多东西）。
                // 🔴 **2026-10-13（A610）**：通道一并统一成 `Debug.LogWarning`（失败本来就是警告级）。
                else Debug.LogWarning("[DeckInfo] 复制失败：" + CollectionData.LastDuplicateError);
                return;
            }
            // 🆕 A10：`Switch Deck Info` —— 原版是 `DeckInfoControls.toggleDrawerButton`，
            // 在 `Deck List` 与 `Deck Info` 两个抽屉之间切（两个是互斥的，同矩形叠着）
            if (key == "Switch Deck Info") { SwitchDrawer(); return; }
            if (key == "Share" || key == "Share On Chat") { ShareDeck(key); return; }
            NotBuilt("`" + key + "` —— 见 `Shell/DeckInfoPopup.cs` 文件头「没建的」");
        }

        // ============================================================ 删除确认窗（原版 `DeckInfoPopup.DeleteDeck`）
        //
        // 三个键全部是**反编译里的 `DAT_` 地址表实读**（办法：`stringliteral.json` 的 `address` 就是 RVA，
        // `DAT_0x184XXXXXX = 0x180000000 + address`）—— 出处 = `d:/2/tools/decomp_full/DeckInfoPopup__DeleteDeck.c`：
        //   · 正文  `DAT_1842cffe8` → `0x42CFFE8` = `MenuDeck/HUD/DeleteDeckCheck`
        //   · 左钮  `DAT_184276d78` → `0x4276D78` = `Demo/FriendsMenu/DeleteFriendButton`
        //     ← ⚠️ **原版复用了「删好友」那颗键**（官方值就是 `Delete` / `删除`），⛔ 别「纠正」成 `MenuDeck/...`
        //   · 右钮  `DAT_1842be120` → `0x42BE120` = `MainMenu/General/Cancel`
        // 官方 13 语言表三条都有（`Resources/official_loc_13lang.json`）⇒ `Loc.T` 取得到，⛔ 不必在
        // `Core/Loc.cs` 里再存一份（两份迟早不一致）。
        public const string KeyDeleteConfirmText = "MenuDeck/HUD/DeleteDeckCheck";
        public const string KeyDeleteConfirmOk = "Demo/FriendsMenu/DeleteFriendButton";
        public const string KeyDeleteConfirmCancel = "MainMenu/General/Cancel";

        /// <summary>最近一次那扇**删除确认窗**（自检读它；关掉之后是 `null`）。
        /// 类型 = <see cref="PopUpGameWindow"/>（原版 `popupWindowTwoButtons` 的宿主类）。</summary>
        public PopUpGameWindow DeleteConfirmPopup { get; private set; }

        /// <summary>关掉删除确认窗（= 原版那一拍 `PopUpGameWindow` 的「关窗」监听 → `WindowsManager.HidePopUp`）。
        /// <para>⛔ 别省这一步：我们的 `WindowButton.onClick` **不会**自动关窗（原版那颗钮的 `OnPress` 与关窗
        /// 是**两个监听**）⇒ 不关就永远挂在最上层。关不掉**出声**（红线：不许静默）。</para></summary>
        public void HideDeleteConfirm()
        {
            var win = DeleteConfirmPopup;
            DeleteConfirmPopup = null;
            if (win == null) return;                           // 幂等（没开过 / 已关）
            var mgr = win.Manager != null ? win.Manager : WindowsManager.Instance;
            if (mgr != null) mgr.HidePopUp();                  // 判据只留 `WindowsManager.HidePopUp` 一处
            else win.Close();                                  // 没有管理器（自检边角）⇒ 走最底那一层
            if (win.gameObject != null && win.gameObject.activeSelf)
                Debug.LogWarning("[DeckInfo] 删除确认窗**没关掉**（`WindowsManager.HidePopUp` 没命中 ——"
                               + "多半是它上面又开了一扇窗）⇒ 窗仍开着，⛔ 不是已关。");
        }

        /// <summary>= 原版 `<DeleteDeck>g__Delete|27_0`：**先关本窗**（`Close()`）→ 再真删。
        /// <para>失败两支的**文案与 `bool`** 仍由 `CollectionData.DeleteDeck` 定（A548/A610 口径，⛔ 别在这里再判一遍）；这里只读它的**结构化**出口
        /// `LastDeleteOutcome` 决定「要不要退回」—— `DeletedNotSaved` ⇒ `CollectionData.RestoreDeck`（= 原版 `__DeleteDeck_b__27_3.c` 第 ② 步 `InventoryManager__Add(item,1)`）。</para></summary>
        public void DeleteDeckNow()
        {
            HideDeleteConfirm();
            if (OverrideDeck != null) { Debug.LogWarning("[DeckInfo] `Delete`：这一副是外面送进来的（没有库下标）⇒ **不删**"); return; }
            if (Blocked("Delete", DeleteInteractable)) return; var doomedDeck = CollectionData.Raw(DeckIndex);   // 🆕 B90-N4：删之前先抓住那一副（= 原版被摘掉的那件库存道具），失败时要退回
            if (CollectionData.DeleteDeck(DeckIndex)) { Debug.Log("[DeckInfo] 已删除该卡组"); Close(); }
            else { if (CollectionData.LastDeleteOutcome == CollectionData.DeckDeleteOutcome.DeletedNotSaved && doomedDeck != null) CollectionData.RestoreDeck(doomedDeck); MessageToast.ShowError("MenuDeck/Error/FailedToDelete", true); Debug.LogWarning("[DeckInfo] 删卡组失败：" + CollectionData.LastDeleteError); }   // B90-N4：① 原版 `__DeleteDeck_b__27_3.c:18` 红横幅（键 `DAT_1842cf1f0` → `0x42CF1F0`）② `:23-27` 道具退回 = `RestoreDeck`（判据/分工见本节 doc）
        }

        /// <summary>🆕 A10：点督军立绘 ⇒ 开**卡片详情窗**（原版 `Warlord Image` 上那个 `EverguildButton`）。</summary>
        void OpenWarlordDetail()
        {
            var wl = CurWarlord;     // 🆕 T24：预组那一支从 `OverrideInfo.WarlordId` 查
            if (wl == null) { Debug.LogWarning("[DeckInfo] 这副没有督军 ⇒ 开不了详情窗"); return; }
            if (Manager == null) { Debug.LogWarning("[DeckInfo] 没有 `WindowsManager` ⇒ 开不了详情窗"); return; }
            var w = CardDetailPopup.Create(Manager);
            Manager.OpenWindow(w);
            w.ShowCard(wl);
            LastWarlordDetail = w;
            Debug.Log("[DeckInfo] 点督军立绘 ⇒ 开卡片详情窗（「" + wl.Name + "」）");
        }

        /// <summary>🆕 最近一次由「点督军立绘」开出来的卡片详情窗（自检用）。
        /// ⚠️ **不能借 `CardDetailPopup.LastOpened`** —— 那个字段只在 `RebuildKeepingState()` 里赋值，
        /// `Create()`/`Open()` 都不设它（2026-10-03 自检在这里 NRE 过，已记）。</summary>
        public static CardDetailPopup LastWarlordDetail;

        /// <summary>`Switch Deck Info`：两个抽屉互斥切换（原版两个抽屉**同矩形叠着**、出厂只有 `Deck List` 开）。
        /// 🆕 A65④②：这条点击就是原版 `toggleDrawerButton.onValueChanged → DeckInfoPopup.ToggleDrawers(bool)`
        /// 那一条（`DeckInfoControls__Initialize.c:178-189` 把回调挂在 toggle 的 `+0x118` 上，
        /// 目标是 `DeckInfoPopup.ToggleDrawers`）—— uGUI 的点击 = 先翻 `isOn`、再拿新值发通知
        /// ⇒ 这里把 `DrawerToggleIsOn` 一并翻过来（**出厂是 `SetIsOnWithoutNotify(true)`**，见 `ApplyControlStates`）。</summary>
        public void SwitchDrawer()
        {
            InfoDrawerShown = !InfoDrawerShown;
            DrawerToggleIsOn = !DrawerToggleIsOn;
            if (_listDrawer != null) _listDrawer.gameObject.SetActive(!InfoDrawerShown);
            if (_infoDrawer != null) _infoDrawer.gameObject.SetActive(InfoDrawerShown);
            Debug.Log("[DeckInfo] 切到 " + (InfoDrawerShown ? "`Deck Info`（费用曲线 / 卡背）" : "`Deck List`")
                      + " 那一面（原版 `Switch Deck Info Button` 的语义）；toggle `isOn` → " + DrawerToggleIsOn);
        }

        /// <summary>`Share` / `Share On Chat` —— 🔴 **两件不同的事，⛔ 别混成一个动作**（实证见下）。
        /// <para>· `Share` = **写系统剪贴板 + 弹一条提示**。原版逐句（`decomp_full/DeckInfoPopup__ShareDeck.c`）：
        /// ① `MakeDeckString()` 造串 ② `UnityEngine.GUIUtility.set_systemCopyBuffer(串)` **写系统剪贴板**
        /// ③ `UIMessageController.ShowMessage(…)` **弹一条消息** —— 没有确认弹窗、没有平台分享、没有「先问再写」。
        /// 写剪贴板那份实现**全库只有一处** = `DeckRuntime.CopyDeckToClipboard`（判据 `CLAUDE.md` §三
        /// 「两处写同一条规则 = 迟早不一致」）⇒ ⛔ 别在这里再抄一份 `ExportString` + 赋值。</para>
        /// <para>· `Share On Chat` = **另一件事**：原版开一扇 `GenericOptionsPanel`（群组 / 全局 两键，可用性由
        /// `AlliancesManager.IsInGroup` / `PlayerDataManager.IsBannedFromChat` 决定）→ 选中后发一条聊天消息
        /// （`ChatGlobalManager.ShareDeck`）⇒ **不写剪贴板**。见 <see cref="ShareOnChat"/>。</para>
        /// <para>🔴 **2026-10-08（`A1040`）就地订正（铁律 5）**：本处原文写「**原版走服务端 / 平台分享**」
        /// 与「（**批处理与桌面都没法替用户按剪贴板**）」—— **两句都不成立**：原版既不走上服务端、也没做
        /// 平台分享（`DeckInfoPopup__ShareDeck.c:16` 调的就是本地 API `GUIUtility.systemCopyBuffer`）；而
        /// 「没法按剪贴板」被**同一个动作本来的那份实现**直接反证（`Deck/DeckRuntime.cs` 的
        /// `CopyDeckToClipboard`，它早就写着 `GUIUtility.systemCopyBuffer = s`）⇒ 那句理由**本身就是错的**，已删。
        /// ⚠️ **2026-10-23（W65 · 1c）**：这段原文点名的 `ShareDeckString()` 已删（0 调用点死代码）；
        /// 上面这句改指**仍在的那份共用件** `CopyDeckToClipboard`（同一句 `GUIUtility.systemCopyBuffer = s`）。</para>
        /// <para>🆕 **2026-10-09（`A1050`）：第 ③ 句现在是【同一形】了 —— 改前不是。**
        /// 改前挂的是 `Manager.ShowPopUp(…)` = **要玩家点 `确定` 的模态弹窗**（旧注释里那句
        /// 「我们是模态弹窗」说的就是它）；现走 <see cref="MessageToast.Show"/>（= 原版
        /// `UIMessageController` 那条瞬时提示，**自己会消失、不用点**）。
        /// 判据 = `decomp_full/DeckInfoPopup__ShareDeck.c:21-23` 的 `UIMessageController.ShowMessage`
        /// （公开重载 `ShowMessage(string, bool)`，`localize = 1`；尾参那个 `0` 是 IL2CPP 的 `MethodInfo*`，
        /// **不是第 4 个实参** —— 逐条实证见 `Shell/MessageToast.cs` 文件头 ①）。
        /// 🔴 **2026-10-23（W65 · 1c）就地订正（铁律 5）**：这里原来写「另一处宿主（卡组编辑那颗 `Share`）
        /// 仍是旧形 —— `DeckRuntime.ShareDeckString()` 走 `Say()` ⇒ 那一边还没接上这条通道」——
        /// **那半个宿主已经不存在了**：`ShareDeckString()` 全仓 0 调用点（D35 之后就是死代码），本轮已整段删掉。
        /// ⇒ **分享这条路今天只有本窗这一条**，这句话不再需要「另一处」。</para></summary>
        void ShareDeck(string key)
        {
            if (key == "Share On Chat") { ShareOnChat(); return; }   // ⛔ 那条**不写剪贴板**（原版也不写）
            var deck = CurDeck;                                      // 🆕 T24：预组那一支从 `OverrideDeck` 来
            string s = DeckRuntime.CopyDeckToClipboard(deck);        // 全库唯一一份写剪贴板的实现
            if (string.IsNullOrEmpty(s))
            {
                Debug.LogWarning("[DeckInfo] `Share`：卡组串导不出来（`ExportString` 返回空）⇒ 剪贴板**没写**、"
                                 + "什么都没发生（出声，不静默）");
                return;
            }
            Debug.Log("[DeckInfo] `Share` ⇒ 卡组串（" + s.Length + " 字符）**已写进系统剪贴板**：" + s);
            // 🆕 **2026-10-09（`A1050`）**：原版第 ③ 句是 **toast（瞬时提示）**，⛔ **不是模态弹窗** ——
            //   换走 `MessageToast`（宿主 = 原版 `UIError Message Controller`；判据、复用的理由与一处
            //   已知偏离 → `Shell/MessageToast.cs` 文件头）。
            //   🔴 **改前 → 改后**：`Manager.ShowPopUp(ShareCopiedText(len) + "\n\n" + 串, 确定, null)`
            //     （**要玩家点 OK**） →  `MessageToast.Show(键, localize:true, 兜底句)`（自己会消失）。
            //   🔴 **文案照原版的形状**：键 = **`MenuDeck/Share/ExportSuccesful`** —— 出处是原版自己的
            //     **字符串常量表**（`d:/2/tools/il2cpp_out/stringliteral.json:98759`，
            //     同族另三条 `MenuDeck/Share/{Title,ShareOnAlliance,ShareOnGlobal}` 紧邻）。⚠️ 原版把
            //     `Successful` 拼成了 **`Succesful`（一个 s）** —— **一个字都别改**，改了就等于换了一条键。
            //   🔴 **2026-10-19（第九会话 · `A1163`）就地改口（铁律 5）**：上面原来写「**那条键本地词条表里
            //     没有 value** …… ⇒ 今天**恒走兜底句**」—— **说反了**。`Core/Loc.cs` 现读**已有该键**
            //     （`MenuDeck/Share/ExportSuccesful`）⇒ `ErrorMessageBanner.ShowMessage`
            //     走的是「**表里有键**」那一支，**兜底句不被使用**。
            //     🔴 **2026-10-17（界面线 `N37③`）再订正（铁律 5）**：本段此前还写着「ZH/EN 两列都是我们
            //     **自拟**的 —— 原版那套值在**远端 I2 语言表**、本地取不到」—— **两句都过期**：
            //     官方 13 语言表 **2026-10-14 起就在本地**（`Resources/official_loc_13lang.json`），
            //     这条键的官方值 = `Deck copied to clipboard` / `卡组已复制到剪贴板`
            //     ⇒ `Core/Loc.cs` 那两列**已是官方原文、不是自拟**（见该文件那条自己的注释）。
            //     ⛔ 别把键名印到屏幕上（两态行为 → `ErrorMessageBanner.ShowMessage`）。
            //   🔴 **2026-10-17（`N35`）用户拍板：按官方原文去掉「（N 字符）」那一截** ——
            //     官方表那条是 `Deck copied to clipboard` / `卡组已复制到剪贴板`，**没有 `{0}`**；
            //     `A1153` 那套「把长度拼进模板、保住字符数」是**我们自加的**，与「一切照原版」冲突 ⇒ 撤销。
            //     ⛔ **别再给表里那条加 `{0}`**，也别再 `string.Format(..., s.Length)`（多余实参会被忽略、
            //     字符数根本不会显示 —— 那就是 `N35` 当时的症状）。
            //   ⚠️ 与旧弹窗的**一处有意差别**：原版那条提示**只有一句话、不含卡组串**（串已经写进系统
            //     剪贴板了）⇒ 这里也**不再把串印出来**（原来印串是「让玩家自己抄」的权宜做法）。
            string shareMsg = Loc.HasAnyTerm(ShareSuccessTerm)
                ? Loc.T(ShareSuccessTerm)                              // 官方原文（无 `{0}`）
                : DeckRuntime.ShareCopiedText(s.Length);               // 表里**没有**这条键才落它（两宿主共用）
            MessageToast.Show(shareMsg, false);
        }

        /// <summary>分享成功那条 toast 的**词条键** —— **原版字符串常量表实读**（不是自拟）：
        /// `d:/2/tools/il2cpp_out/stringliteral.json:98759` 的 `"MenuDeck/Share/ExportSuccesful"`
        /// （拼写照原版，**少一个 s**）。
        /// <para>🔴 **2026-10-19（第九会话 · `A1163`）就地改口（铁律 5）**：本段原来写「它的 **value 在远端
        /// I2 语言表**里，本地**没有** ⇒ 调用点**必须**给兜底句（`DeckRuntime.ShareCopiedText`）」——
        /// 前半句**已过期**（官方 13 语言表 2026-10-14 起就在本地），后半句也过期：`Core/Loc.cs` 现读
        /// **已有这条键 + 官方值** ⇒ 调用点走的是「表里有键」那一支、**兜底句不被使用**。
        /// 🔴 **2026-10-17（界面线 `N37③`）再订正（铁律 5）**：本段此前还写着「那条值**带 `{0}`**，
        /// 字符数由 `string.Format` 拼进去」—— **不成立**：官方值 = `Deck copied to clipboard` /
        /// `卡组已复制到剪贴板`、**没有 `{0}`**（`Resources/official_loc_13lang.json` 现读；`N35` 已把
        /// 「（N 字符）」那一截撤销）⇒ 调用点**不传参**。
        /// ⛔ 别因为「看着像拼错」就改成 `Successful`：那样键就变了、永远查不到。</para></summary>
        public const string ShareSuccessTerm = "MenuDeck/Share/ExportSuccesful";

        // ============================================================ 🆕 2026-10-12（`A1045`）：`Share On Chat`
        //  原版 = `DeckInfoPopup.ShareDeckOnChat(Transform optionsMountPoint)`（签名桩
        //  `d:/2/Warpforge_code/Scripts/Assembly-CSharp/DeckInfoPopup.cs`）；四份证据逐句实读：
        //   · `DeckInfoPopup__ShareDeckOnChat.c`（**建面板**：三道门 + 两颗钮 + `Context` + `OpenWindow`）
        //   · `DeckInfoPopup___ShareDeckOnChat_b__30_1.c` = **第 0 颗（群组）**的回调
        //     ⇒ `HandleShare(this, AlliancesManager.CurrentGroupId, 1 /*Alliance*/)`
        //   · `DeckInfoPopup___ShareDeckOnChat_b__30_2.c` = **第 1 颗（全局）**的回调
        //     ⇒ `HandleShare(this, <常量频道串>, 0 /*Global*/)`
        //   · `DeckInfoPopup___ShareDeckOnChat_g__HandleShare_30_0.c` = 两颗**共用**的那四跳
        //     （⚠️ 文件名是**三下划线**）—— 见 `ShareDeckToChat`。

        /// <summary>原版 `ChatRoom`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/ChatRoom.cs`
        /// **逐值照抄**：`Global = 0` / `Alliance = 1`，**只有两个值**，⛔ 别加）。
        /// <para>它在原版里有两处用途，本趟一处不差地照着做：① `PlayerDataManager.IsBannedFromChat(ChatRoom)`
        /// （三道门里的两道）；② 两颗钮各自的「目标」（`HandleShare` 的 `room` 形参）。
        /// ⚠️ **本仓没有这个类型**（别处只在注释里提过它：`Shell/ChatPanel.cs` 的
        /// `Channels = { "Global", "Alliance" }` 就是按它 0/1 的顺序写的）⇒ 就近声明一份，
        /// **不另开文件**（它只有两个值、只有一个消费者）。</para></summary>
        public enum ChatRoom { Global = 0, Alliance = 1 }

        // ---- 三道门的**显式状态口**（原版从服务器 / 联盟管理器读；本仓两件都没有）----
        // 🔴 口径 = 本仓现成先例 `Shell/AllianceEventScorePanel.cs` 的 `SetInAlliance`
        //   与 `Shell/AlliancesTab.cs` 的「本地恒走未入盟支」：**不假装读到了服务器**，
        //   做成显式口 + 出厂值，并在这里写明「本仓无对等物」。⛔ 别把三个值写死进 `ShareOnChat()`。
        /// <summary>= 原版 `AlliancesManager.IsInGroup`（**群组**那颗钮的第一道门）。出厂 `false`
        /// （= 上面那两条先例的「本地恒走未入盟支」）。</summary>
        bool _inChatGroup;
        /// <summary>= 原版 `PlayerDataManager.IsBannedFromChat(ChatRoom.Global)`（**全局**那颗的门）。</summary>
        bool _bannedGlobal;
        /// <summary>= 原版 `PlayerDataManager.IsBannedFromChat(ChatRoom.Alliance)`（**群组**那颗的第二道门）。</summary>
        bool _bannedAlliance;

        /// <summary>三道门的**显式状态口**（拨一次、下一次开面板生效）。
        /// <para>🔴 **本仓没有对等物**：`AlliancesManager`（要联盟服务）与 `PlayerDataManager`
        /// （要玩家存档）**两个都没有**；出厂 = `inGroup = false` + 两个 `banned = false`。
        /// 这是**我们挑的口**，不是从服务器读到的 —— 如实标注（同上面两条先例）。</para></summary>
        public void SetChatState(bool inGroup, bool bannedFromGlobal, bool bannedFromAlliance)
        {
            _inChatGroup = inGroup;
            _bannedGlobal = bannedFromGlobal;
            _bannedAlliance = bannedFromAlliance;
            Debug.Log("[DeckInfo] `Share On Chat` 三道门 → `IsInGroup = " + inGroup
                    + "` · `IsBannedFromChat(Global) = " + bannedFromGlobal
                    + "` · `IsBannedFromChat(Alliance) = " + bannedFromAlliance
                    + "`（⚠️ 本仓没有 `AlliancesManager` / 服务器 ⇒ 这是显式状态口，不是读来的）。");
        }

        /// <summary>= 原版 `PlayerDataManager.IsBannedFromChat(room)`（本仓无对等物 ⇒ 读显式状态口）。</summary>
        public bool IsBannedFromChat(ChatRoom room)
        {
            return room == ChatRoom.Alliance ? _bannedAlliance : _bannedGlobal;
        }

        /// <summary>= 原版 `AlliancesManager.IsInGroup`（本仓无对等物 ⇒ 读显式状态口）。</summary>
        public bool IsInChatGroup { get { return _inChatGroup; } }

        /// <summary>原版两个 lambda 里那个**频道 id 字符串**（`ChatGlobalManager.ShareDeck(串, channelId)`
        /// 的第 2 个实参）。群组那颗传的是 `AlliancesManager.CurrentGroupId`（服务器给的组 id，
        /// **本地拿不到**）；全局那颗传的是代码里的**常量串**（`b__30_2.c` 的 `DAT_18423a130`，
        /// 我**没有**去解它的字面值 —— 那需要按 `CLAUDE.md` 那条「读 `_DAT_` 常量」的路走一遍 PE 节表）。
        /// ⇒ 这一格我们**只有两个频道名**可用，来源 = 本仓现成那一份（`Shell/ChatPanel.cs` 的
        /// `Channels`，按 `ChatRoom` 的 0/1 顺序写、`Shell/SocialData.cs` 的 `ChatMessage.Channel` 同值）
        /// —— 复用它是为了**只有一处**这两根串（两处写同一条规则 = 迟早不一致）。**如实标注：不是原版那份 id。**</summary>
        static string ChatChannelId(ChatRoom room) { return ChatPanel.Channels[(int)room]; }

        /// <summary>`Share On Chat`（原版 `DeckInfoPopup__ShareDeckOnChat.c`）—— ⛔ **不写剪贴板**（原版不写）。
        /// <para>逐句照原版（第一权威）：三道门 → 两颗 `Button`（**群组在前、全局在后**；两颗 `AutoClose = 1`）
        /// → `Context{buttons, Title, AnchorPosition, LocalizeText = 1}` → `WindowsManager.OpenWindow(面板, ctx)`。
        /// 选中之后那四跳见 <see cref="ShareDeckToChat"/>。</para>
        /// <para>🔴 **2026-10-12（`A1045`）就地订正（铁律 5）**：本段原来写「**那扇面板我们还没建**（账 `A1045`）
        /// ⇒ 本路如实出声（`NotBuilt` + 一句人话弹窗），并把卡组串印出来给玩家自己选中复制」——
        /// **两半都过期了**：① 面板**已经建完并在自检里**（`Shell/GenericOptionsPanel.cs`，8 节点对账表 +
        /// `Editor/ShopScene.cs` 那一节）⇒ 现在**真的把它开出来**；② 「把串印出来」是那一下的**权宜兜底**，
        /// 原版没有（原版那条消息进聊天频道）⇒ 改成「面板在、**发送口不在**」的如实出声
        /// （串仍进日志，方便核对；界面上只给一句人话）。</para>
        /// <para>⚠️ **仍然如实标注的一条偏离**：原版收的是 `Transform optionsMountPoint`，它把调用方给的
        /// 那个 `Transform` 原样塞进 `Context` 的 `AnchorPosition`（`Context___ctor` 第 3 个实参）——
        /// **而那个 `Transform` 是谁给的，本地查不到**（那颗 `Share On Chat` 按钮的 `UnityEvent` 挂点跨 CAB）
        /// ⇒ 我们走 `AnchorPosition == null` 那一支（保留 prefab 出厂 `(0, −96.7)`，判据 →
        /// `Shell/GenericOptionsPanel.cs` 的 `DefPivotY`）。**这一格判据是空的**，⛔ 不是我查漏。</para></summary>
        void ShareOnChat()
        {
            // 原版 `ShareDeckOnChat.c` 逐句（行号按现读那份）：
            //   ① `IsBannedFromChat(数据, 0 /*Global*/)`  → 管**全局**那颗钮
            //   ② `IsBannedFromChat(数据, 1 /*Alliance*/)` → 管**群组**那颗钮
            //   ③ `AlliancesManager.IsInGroup`             → 管**群组**那颗钮
            //   ④ 两颗 `Button___ctor(this, 键, onClick, 色覆盖 = null, interactable, AutoClose = 1, mi)`
            //      —— 两个 `interactable` 表达式分别是 `IsInGroup && !banned(1)` / `!banned(0)`
            //   ⑤ 兄弟序：先建 `ShareOnAlliance`（`plVar6[4]`）、后建 `ShareOnGlobal`（`plVar6[5]`）
            //   ⑥ `Context___ctor(this, buttons, Title, AnchorPosition, LocalizeText = 1, mi)` → `OpenWindow`
            var ctx = new GenericOptionsPanel.Context
            {
                // 键 = 原版**字符串常量表**实读（不是自拟）—— 见下面那三个常量的 doc。
                Title = Loc.T(ShareChatTitleTerm),
                LocalizeText = true,          // 原版字面量 `1`（⇒ `GenericOptionsPanel` 对 `LocalizeText=true` 仍只出声、不查词条表）
                Buttons = new[]
                {
                    // 第 0 颗 = **群组**（原版先建它 ⇒ 界面上在上/在前）。
                    new GenericOptionsPanel.OptButton
                    {
                        Text = Loc.T(ShareChatAllianceTerm),
                        Interactable = _inChatGroup && !_bannedAlliance,      // 门 ③ ∧ ¬门 ②
                        AutoClose = true,
                        OnClick = () => ShareDeckToChat(ChatRoom.Alliance),
                    },
                    // 第 1 颗 = **全局**。
                    new GenericOptionsPanel.OptButton
                    {
                        Text = Loc.T(ShareChatGlobalTerm),
                        Interactable = !_bannedGlobal,                        // ¬门 ①
                        AutoClose = true,
                        OnClick = () => ShareDeckToChat(ChatRoom.Global),
                    },
                },
                // 🔴 锚点 = null（原版 `Open()` 里 `AnchorPosition == null` ⇒ 不调 `SetPosition`、
                //    保留 prefab 序列化值那一支）。理由见方法 doc 最后那段「仍然如实标注的一条偏离」。
                AnchorPosition = null,
            };
            var gopWin = WindowsManager.OpenGenericOptionsPanel(ctx, null);
            if (gopWin == null)
                Debug.LogWarning("[DeckInfo] `Share On Chat`：两键面板**没开出来**（`WindowsManager` 没建起来？）"
                               + " —— 这一下**什么都没发生**（出声，不静默）。");
            else
                Debug.Log("[DeckInfo] `Share On Chat` ⇒ 开了一扇 `Generic Options Panel`"
                        + "（原版 `ShareDeckOnChat.c` 末跳 `WindowsManager.OpenWindow(panel, ctx)`）；"
                        + "两颗钮 = 群组 / 全局（可用性 = 三道门，见 `SetChatState`）。");
        }

        /// <summary>原版两颗钮**共用**的那个回调 = `DeckInfoPopup.<ShareDeckOnChat>g__HandleShare_30_0`
        /// （`d:/2/tools/decomp_full/DeckInfoPopup___ShareDeckOnChat_g__HandleShare_30_0.c`，
        /// ⚠️ **文件名是三下划线**）。五跳逐句：
        /// ① **再查一次** `IsBannedFromChat(目标)` —— 真则**直接 return**（原版那一句之外没有别的话）；
        /// ② `CardDeck.Serialize()` 造串；③ `ChatGlobalManager.ShareDeck(串, 频道 id)`；④ `Close()` 关面板；⑤ `WindowsManager.OpenWindow<ChatPanel>(new ChatPanelContext(channelType))` **开聊天窗**（`channelType` = 点的那颗钮的 `ChatRoom`；我们照做，见方法体内末句）。
        /// <para>两个 lambda 的差别**只在** ③ 的目标：群组传 `AlliancesManager.CurrentGroupId`、
        /// 全局传一个常量串（`b__30_1.c` / `b__30_2.c` 实读）。</para>
        /// <para>🔴 **③ 本仓做不到 ⇒ 如实出声**（日志 + 一条 toast）：没有 `ChatGlobalManager` 的对等物
        /// （没有聊天服务器，也没有 `CreateChatEvent(0x96)` / `SendChatMessage` 那条链）。
        /// ⛔ **不写剪贴板** —— 写剪贴板的是隔壁那颗 `Share`（`DeckRuntime.CopyDeckToClipboard`，
        /// 全库唯一一处；本条**故意**只调 `ExportString`）。</para>
        /// <para>④ 那一跳由 `OptButton.AutoClose = true` 在 `GenericOptionsPanel.OnButton` 里做
        /// （= 原版 `SetButtons` 给每颗多挂的那个 `AddListener(this.Close)`，与 `HandleShare` 里那句
        /// `Close()` 是**同一件事的两次**）⇒ 这里**不再**自己 `Close()`。</para><para>⑤ **开聊天窗**（`out_cpp2il_dev_ilspy/DeckInfoPopup.cs:1166-1180` · `decomp_full/DeckInfoPopup___ShareDeckOnChat_g__HandleShare_30_0.c`）：`WindowsManager.Instance.OpenWindow<ChatPanel>(new ChatPanelContext(channelType))`，落点 = 点的那颗钮的频道（群组 ⇒ `Alliance` / 全局 ⇒ `Global`）。我们同样做（方法体末句），工厂里给 `StartingChannel`。</para></summary>
        void ShareDeckToChat(ChatRoom room)
        {
            // 🆕 会话462（用户口径）：离线游客不可使用任何聊天入口 —— 「分享到聊天」的面板两颗钮直接拒绝、不打开 ChatPanel。
            //   ⚠️ 不动本文件里另一代理新增的「默认卡组」按钮/DeckDefaultStore；只在聊天分享回调最前加此闸。账号态仍走原逻辑。
            if (!AccountGuestPolicy.ChatAllowed)
            {
                Debug.Log("[DeckInfo][AccountGate] 离线游客：分享到聊天被拒（登录账号后可用；分享/导出卡组代码不受影响）");
                return;
            }
            // ① 原版第一跳（TOCTOU 守卫）：这一下**照旧直接 return**（原版就这一句、不打任何字），
            //    我们补一行日志 —— 本仓这一格走显式状态口、出厂 `false` ⇒ 正常**走不到**。
            if (IsBannedFromChat(room))
            {
                Debug.LogWarning("[DeckInfo] `Share On Chat`（目标 = `DeckInfoPopup.ChatRoom." + room + "`）："
                               + "原版这一跳是**再查一次** `IsBannedFromChat(目标)`、真则**什么都不做就返回**"
                               + "（`g__HandleShare_30_0.c` 前两句，TOCTOU 守卫）；本仓状态口出厂 `false`"
                               + "⇒ 走到这里说明有人把它拨成了 banned。**没发消息、也没关窗**（照原版）。");
                return;
            }
            // ② 原版第二跳（`CardDeck.Serialize()`）。⚠️ 【故意】调 `ExportString` 而不是
            //    `DeckRuntime.CopyDeckToClipboard` —— 本条**不能**写剪贴板。
            var deck = CurDeck;                                      // 🆕 T24：预组那一支从 `OverrideDeck` 来
            string s = deck != null ? RuleEngine.DeckLibrary.ExportString(deck) : null;
            // ③ 原版第三跳。**本仓没有对等物** ⇒ 出声（日志给全量、界面给人话）。
            Debug.LogWarning("[DeckInfo] `Share On Chat`：**面板在、发送口不在** —— 目标 = `ChatRoom." + room
                           + "`（频道 id `" + ChatChannelId(room) + "`），卡组串"
                           + (string.IsNullOrEmpty(s) ? "**这一副的导不出来**（`ExportString` 返回空）"
                                                      : "已按原版造好（" + s.Length + " 字符）：" + s)
                           + "。原版这一步是 `ChatGlobalManager.ShareDeck(串, 频道)`"
                           + "—— 本仓**没有** `ChatGlobalManager` 的对等物（没有聊天服务器，也没有"
                           + " `CreateChatEvent` / `SendChatMessage` 那条链）⇒ **这一条发不出去**。"
                           + "⛔ **不写剪贴板**（原版这条不写；要塞进剪贴板请用隔壁那颗 `Share`）。");
            MessageToast.Show("分享到聊天（"
                             + Loc.T(room == ChatRoom.Alliance ? ShareChatAllianceTerm : ShareChatGlobalTerm)
                             + "）：面板在、**发送口不在** —— 本仓没有聊天服务器，这条发不出去。"
                             + "（要整串卡组请用 `Share`。）", false);   WindowsManager.OpenByRef(WindowsManager.PrefabRefChat, m => { var c = ChatPanel.Create(m); c.StartingChannel = ChatPanel.Channels[(int)room]; return c; });   // ⑤ 原版第 5 跳 = `WindowsManager.OpenWindow<ChatPanel>(new ChatPanelContext(channelType))`（判据 → 本方法 doc 的 ⑤）。⚠️ `room` 取我们两颗钮**现成的实参**（`ShareDeckToChat(ChatRoom.Alliance)` / `(ChatRoom.Global)`），**不是从原版字面量读出来的**（两个 lambda 体被反编译成 `NoteDecompilerIssue`+throw，实参靠签名推；如实记 → `报告/B107_W21.md` §七·2）。⚠️ 设在工厂里：`OpenByRef` 命中**已开着**的那扇时工厂不跑 ⇒ 不切页（原版 `TryOpen` 同样早退，判据 → `报告/B107_W21.md` §2.3）
        }

        /// <summary>`Share On Chat` 面板的**标题**词条键 —— **原版字符串常量表实读**（不是自拟）：
        /// `d:/2/tools/il2cpp_out/stringliteral.json` 的 `"MenuDeck/Share/Title"`（`address` `0x42D0AE0`）。
        /// 挂点 = `DeckInfoPopup__ShareDeckOnChat.c` 里 `GenericOptionsPanel_Context___ctor` 的**第 3 个实参**
        /// （`DAT_1842d0ae0`）⇒ 逐位对上。</summary>
        public const string ShareChatTitleTerm = "MenuDeck/Share/Title";
        /// <summary>**群组**那颗钮的词条键 —— 同表 `"MenuDeck/Share/ShareOnAlliance"`（`0x42D08E0`），
        /// = `ShareDeckOnChat.c` 里**先建**那颗（第 0 颗、`plVar6[4]`）。⛔ 别与下一条对调。</summary>
        public const string ShareChatAllianceTerm = "MenuDeck/Share/ShareOnAlliance";
        /// <summary>**全局**那颗钮的词条键 —— 同表 `"MenuDeck/Share/ShareOnGlobal"`（`0x42D09E0`），
        /// = **后建**那颗（第 1 颗、`plVar6[5]`）。</summary>
        public const string ShareChatGlobalTerm = "MenuDeck/Share/ShareOnGlobal";

        /// <summary>红线：**不许静默失败** —— 没做的必须说出来。</summary>
        void NotBuilt(string what)
        {
            Debug.LogWarning("[DeckInfo] `" + what + "` 还没实现（**出声**，见 `Shell/DeckInfoPopup.cs` 文件头「没建的」）");
        }

        // ============================================================ 画图小工具（照 PromptPopup 那套）
        // ⚠️ 每个都**同时收「画在谁下面」和「坐标以谁为基准」两个参数** ——
        // 两个写成一个（用 parent 当基准却画在别处）会让子件**整块偏走**，而矩形断言量不到。

        enum Align { Center, Left, Right }

        /// <summary>🔴 **2026-10-11（A306②）**：`basis` 的**位置**先换算进**设计空间**再减
        /// （`MenuDraw.PosInDesignSpace`）—— 改前写的是 `− basis.position`，**少除了一次 `basis` 上面
        /// 那一级的 `lossyScale`**（与 A294 / A297 修掉的 `MenuDraw.Local` / `MainMenuSubmenuWindow.Local`
        /// 是**同一个病**，本处 = 那份算式的同形副本）。小屏缩放开关一开（窗根 ×M），
        /// `basis.position` 是**已放大**的世界坐标，而 `RectCenter` 给的是**设计坐标** ⇒ 两者不同量纲。
        ///
        /// <para>⚠️ **首参是 `basis`（坐标基准）不是树父 `parent`** ⇒ 这里**只改量纲、不动 `basis` 语义**：
        /// ⛔ 别换成 `MenuDraw.Local(parent, …)`（那只认一个基准，`basis != parent` 的那些点行为会变）；
        /// 收口成 `MenuDraw.Local(basis, …)` 只在「`basis == parent`」时**逐字等价**，而那正是本文件
        /// `Nine`（上面那条）与 `Txt`（下面那条）两处守卫在管的事 —— **两个不同就出声**。</para>
        ///
        /// <para>📌 `k == 1`（缩放开关出厂关着）时与改前**逐位相同**（`DivByScale(v, 1f)` 就是 `v`）。
        /// · `basis == null`：旧写法 NRE，新写法返回零分量（`PosInDesignSpace` 首句）——
        ///   **实读本文件没有这种调用点**（全是 `Transform` 实参），这一条只是行为边界、不是放宽。</para>
        ///
        /// <para>🔴 **改坏法**：换回裸 `basis.position` ⇒ **今天一条现有断言都不会红**
        /// （`k == 1` 时两式逐位相同 ⇒ 这是**潜伏缺陷**，不是「有断言挡着」）⇒ 要补的两态断言
        /// （宿主 + 断什么）写在 `资料/普查产出_1011/W4_子3.md` §四，由调度台安排。</para></summary>
        static Vector3 Local3(Transform basis, float x1, float y1, float x2, float y2)
        {
            return LayoutSpace.RectCenter(x1, y1, x2, y2) - MenuDraw.PosInDesignSpace(basis);
        }

        void Solid(Transform parent, Transform basis, float cx, float cy, float w, float h, Color color, int q, string name)
        {
            var quad = ImageQuad.Create(parent, CardArt.Solid(),
                                        Local3(basis, cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f),
                                        LayoutSpace.Px(h), new Vector2(0.5f, 0.5f), name);
            if (quad == null) return;
            quad.SetAspect(w / h);
            quad.SetTint(color);
            quad.SetRenderQueue(Q(q));          // 🆕 T24：按本扇的基档换算（默认基档 = QDI ⇒ 逐位不变）
        }

        ImageQuad Img(Transform parent, Transform basis, Texture2D tex, float x1, float y1, float x2, float y2,
                      string name, int q, bool keepAspect)
        {
            if (tex == null) { Debug.LogWarning("[DeckInfo] 图取不到，这一层不画：" + name); return null; }
            float w = x2 - x1, h = y2 - y1;
            if (keepAspect && tex.height > 0)
            {
                float sa = (float)tex.width / tex.height, ra = w / Mathf.Max(1e-6f, h);
                if (sa > ra) { float nh = w / sa, d = (h - nh) * 0.5f; y1 += d; y2 -= d; h = nh; }
                else { float nw = h * sa, d = (w - nw) * 0.5f; x1 += d; x2 -= d; w = nw; }
            }
            var quad = ImageQuad.Create(parent, tex, Local3(basis, x1, y1, x2, y2),
                                        LayoutSpace.Px(h), new Vector2(0.5f, 0.5f), name);
            if (quad == null) return null;
            quad.SetAspect(w / Mathf.Max(1e-6f, h));
            quad.SetRenderQueue(Q(q));          // 🆕 T24：按本扇的基档换算（默认基档 = QDI ⇒ 逐位不变）
            return quad;
        }

        GameObject Nine(Transform parent, Transform basis, string art, Vector4 border, float texW, float texH,
                        float x1, float y1, float x2, float y2, int q, string name, Color? tint = null)
        {
            var tex = CardArt.MenuUi(art);
            if (tex == null) { Debug.LogWarning("[DeckInfo] 九宫格图取不到：" + art); return null; }
            // 🔴 **2026-10-06（A50③）：改走公共件 `MenuDraw.Nine`**（旧写法直调 `ImageQuad.CreateNineSlice`
            //   ⇒ 绕开公共件、**拿不到 `clip` / `clipSoftness`**）。与旧代码**逐项等价**：
            //    ① **矩形** = `(x1,y1)-(x2,y2)`（旧代码喂的两个宽高 `LayoutSpace.Px(x2-x1)` / `(y2-y1)`
            //       就是公共件内部的 `LayoutSpace.Px(r.W)` / `Px(r.H)`）；
            //    ② **落位** = `Local3(basis, …)` 与 `MenuDraw.Local(parent, …)` **是同一份算式**
            //       （`LayoutSpace.RectCenter(…) − 基准的**设计空间**位置`，逐字相同 ——
            //        🆕 2026-10-11（A306②）起两边都走 `MenuDraw.PosInDesignSpace`，
            //        旧注释里那句「`− 基准.position`」是**改前**的写法）⇒ 收口只在 `basis == parent`
            //       时才等价 —— 公共件**只认 `parent` 一个基准**（树父与坐标基准是同一个参数）。
            //       本文件 3 个调用点**全都传同一个对象**（`本文件` / `本文件` / `本文件` 的 `Nine(root, root, …)`），
            //       而这不等于「以后也一定」⇒ 不等就**是位置画错**，⛔ 不许静默（下面出声）。
            //    ③ **队列 = `q`** + **tint 传 `tint`**（旧代码建完逐块设的就是这两样，公共件会替我们设；
            //       `tint` 没传时两边**都不设**，同一条退化）。九宫格切边不用我们管：块数与每块的
            //       `SetAspect` 都由 `CreateNineSlice` 按真九宫格算好（⛔ 别再给子块套整个面板的比例）。
            if (!ReferenceEquals(basis, parent))
                Debug.LogWarning("[DeckInfo] 九宫格 `Nine` 的 `basis` 必须等于 `parent`"
                                 + "（`MenuDraw.Nine` 只按 `parent` 定位，两个不同就会摆错位置）");
            // 🆕 T24：`q` 按本扇的基档换算（默认基档 = QDI ⇒ 与改前逐位相同）
            return MenuDraw.Nine(parent, tex, new PxRect(x1, y1, x2, y2), border, texW, texH, Q(q), tint, true, name);
        }

        /// <summary>按原版矩形摆一段字（本类唯一的文字口）。
        /// <para>🆕 **2026-10-19（A1205）：补上 `wrapPx` / `autoMinPx` / `autoMaxPx` / `autoBasePx` 四个形参**
        /// —— 本方法此前**一个 autosize 形参都没有** ⇒ 本文件里**7 处「该接」不是「忘了传」是「没地方传」**
        /// （出处 = `资料/普查产出_第十会话/R5_包装层菜单族.md` §2·F #35–#41）。
        /// 四个新形参**全默认 `0`** ⇒ **既有调用点一字不改、行为逐位不变**。</para>
        ///
        /// <para>🔴 **契约取哪一档 —— 照 `A1195`「从原版那颗 TMP 真有的组合倒推」**：本文件这 7 处里
        /// **5 处是 `m_TextWrappingMode = 0`（不折行）却开着自适应**（`Deck Name` / `Warlord Name` /
        /// 三颗按钮文案 / 卡名 / 数量 —— R5 §2·F 逐行给了 `折行`），只有 2 处是 `折行 = 1`。
        /// ⇒ **必须取 `Shell/SettingsWindow.cs` 的 `Text`（`A1181`）那一档：两个开关拆开**
        /// （`wrapPx` = **折行开关** · `autoMinPx` = **自适应开关**）——
        /// `Shell/MenuWindowBase.cs` 的 `Text`（`A1173`）那条闸把折行与自适应绑在同一个 `wrapPx` 上，
        /// **表达不了「折行 = 0 且开着自适应」**（那正是 `A1195` 记下的原版真有组合）。
        /// ⛔ 这不是「把两个漏斗改成一个样」（`A1195` 禁止的那件事）—— 本方法**自成一档**、与那两个并存；
        /// 契约原文（含「为什么不能统一」）→ `Shell/SettingsWindow.cs` 的方法头，⛔ 别抄第二份。</para>
        ///
        /// <para>🔴 **量纲**：四个新形参与本方法的 `fontPx` 同一档（= 原版 TMP 的**设计 px**）；
        /// `SetAutoFitBox` 的后三个实参按它的量纲注**不过** `LayoutSpace.Px()`（同 `MenuWindowBase.Text:337`）。
        /// ⚠️ **本方法没有 `MenuDraw.TextCore` 那条 `fontPx &gt; autoMinPx` 的闸**（走 `Label.SetAutoFitBox`
        /// 的这条路本来就没有）—— 本文件 7 处的 `autoMinPx` **全部 &lt; 各自的 `fontPx`**，所以今天加不加闸同效。</para>
        ///
        /// <para>🆕 **2026-10-17（`A1226`/`N34`）三格「框」**（⛔ 默认值 = 旧行为逐位不变）：
        /// `boxW`/`boxH` = **原版那一颗 TMP 自己的有效框**（画布 px），与「我们摆标签的那个矩形」是两回事：
        /// · `Txt` 的 `x1..x2 / y1..y2` 一直喂的是**整格钮 / 整行**（原版那颗 TMP 的 rect 比它小）；
        /// · 原版的框 = `父宽 × 锚跨度 + m_SizeDelta`（⛔ 不是裸 `m_SizeDelta`，见 `RM_原版TMP框尺寸.md` 结论）；
        /// · 缺省 `0` ⇒ 退回 `x2−x1` / `y2−y1`（= 旧行为）。
        /// 🔴 判别式：**框只影响 `SetWrapWidth`/`SetAutoFitBox` 的数值与排版，不挪标签节点**
        /// （节点仍摆在那颗钮/那一行的心 —— 原版 TMP 的 rect 也是居中的，锚跨度中心 0.4984 ≈ 0.5）。</para>
        ///
        /// <para>🆕 **2026-10-17（`N33`）纵向档**：`vAlign` = 原版那一颗的 `m_VerticalAlignment`
        /// （`Pragati` 度量，四颗逐颗现读见调用点）。⚠️ **必须排在 `Align*` 之前** ——
        /// `Label.SetVAlign` 末句是 `RefreshBounds()`（会按 `anchor` 把节点重新居中），
        /// 排在 `AlignLeft/Right` 之后会把那一下横向对齐**抹掉**。缺省 `null` = 一句都不执行。</para></summary>
        Label Txt(Transform parent, Transform basis, string text, float x1, float y1, float x2, float y2,
                  float fontPx, Align align, string name, int q,
                  float wrapPx = 0f, float autoMinPx = 0f, float autoMaxPx = 0f, float autoBasePx = 0f,
                  float boxW = 0f, float boxH = 0f, Label.VAlign? vAlign = null,
                  TmpFont.Face face = TmpFont.Face.LatinCardBody)   // ✅ 已复刻（2026-11-05 · B148-W6）：缺省面 Cjk→Pragati（判据 `B144` §1·1；中文仍由 `Label.ActualFace` 翻回 CJK）
        {
            // 🔴 **2026-10-09（A229）**：与同文件 `Nine`（上面那条）**同一条守卫、同一句话** ——
            //   本类「**位置按 `basis` 算、树父给 `parent`**」这一套里，`basis != parent` 就是**两套坐标系**
            //   （`Label.Create` 先 `SetParent(parent)` 再把 `localPosition` 设成 `Local3(basis, …)`
            //    ⇒ 世界位置 = `RectCenter + (parent.position − basis.position)` ≠ 目标矩形）。
            //   今天所有调用点都传同一个对象 ⇒ **零行为变化**；⛔ 不许静默（不同就出声）。
            //   改坏法：删掉这一句 ⇒ `Editor/CollectionScene.cs` 的「A229 `Txt` 守卫」那一组**红**。
            if (!ReferenceEquals(basis, parent))
                Debug.LogWarning("[DeckInfo] 文字 `Txt` 的 `basis` 必须等于 `parent`"
                                 + "（`Label` 按 `Local3(basis, …)` 落位，而树父是 `parent`；"
                                 + "两个不同就是两套坐标系、整段字会偏 `parent.position − basis.position`）");
            var lb = Label.Create(parent, text ?? "", Local3(basis, x1, y1, x2, y2), 5, Color.white,
                                  new Vector2(0.5f, 0.5f), name);
            if (lb == null) return null;
            lb.SetRenderQueue(Q(q));            // 🆕 T24：按本扇的基档换算（默认基档 = QDI ⇒ 逐位不变）
            // 🔴 **2026-10-17（A1024③）**：可选字体面 —— 默认 `Cjk` ⇒ 旧调用点零行为变化。
            //    ⚠️ **次序**：`SetFace` 必须在 `SetGlyphHeight` 之前（字号按 `ActualFace` 的 em 换算）。
            if (face != TmpFont.Face.Cjk) lb.SetFace(face);
            if (fontPx > 0f) lb.SetGlyphHeight(LayoutSpace.Px(fontPx));
            // 🆕 **A1205**：自适应 + 折行两个开关（逐字照 `Shell/SettingsWindow.cs:4741-4748` 那一档的算法，
            //    只是落在裸 `Label` 上）。🔴 **必须排在下面那两句对齐之前** —— `SetWrapWidth` / `SetAutoFitBox`
            //    会改写 `sizeDelta.x`，而对齐读的就是那一份（`Battle/Label.cs` 的 `SetWrappingMode` 头写着
            //    次序：`SetAutoFitBox` → 换行模式 → 对齐 → 量）。
            //    `fitW > 0` 才动：两个开关全缺省 ⇒ `fitW = 0` ⇒ **一个分支都不进 = 旧行为逐位不变**。
            // 🔴 **2026-10-17（`A1226`/`N34`）**：框宽/框高可以**显式给**（`boxW`/`boxH` = 原版那一颗 TMP 自己的
            //    有效框）；缺省 `0` ⇒ 退回 `x2−x1` / `y2−y1`（= 旧行为逐位不变）。
            //    判据 = `RM_原版TMP框尺寸.md` 表 B：「我们传的框」原来一律是**整格钮/整行**，而原版那颗
            //    TMP 的 rect 比它窄（钮 324.50 vs 294.41）—— 宽出来的那 30.09px 会让自适应**多排 15px 的余量**。
            float fitW = wrapPx > 0f ? wrapPx : (autoMinPx > 0f ? (boxW > 0f ? boxW : x2 - x1) : 0f);
            float fitH = boxH > 0f ? boxH : (y2 - y1);
            if (fitW > 0f)
            {
                lb.SetWrapWidth(LayoutSpace.Px(fitW));
                if (autoMinPx > 0f)
                    // 上限兜底 `autoMaxPx <= 0 ⇒ fontPx` 与 `MenuDraw.TextCore` 同义（A333）
                    lb.SetAutoFitBox(LayoutSpace.Px(fitW), LayoutSpace.Px(fitH), autoMinPx,
                                     autoMaxPx > 0f ? autoMaxPx : fontPx, autoBasePx);
            }
            // 🔴 原版 `折行 = 0` 那一档（本文件 7 处「该接」里占 5 处）要还原：上面 `SetWrapWidth`
            //    **无条件**把模式开成 `Normal`（`TmpFont.SetWrapWidthRect` 原文）。
            if (autoMinPx > 0f && wrapPx <= 0f) lb.SetWrapping(false);
            // 🆕 **2026-10-17（`N33`）纵向档** —— 🔴 **必须排在下面两句 `Align*` 之前**：
            //    `Label.SetVAlign` 末句是 `RefreshBounds()`（按 `anchor` 把整块重新居中到节点上），
            //    排在 `AlignLeftOn/AlignRightOn` 之后会把那一下横向对齐**静默抹掉**（`WorldW` 变了位置却没重算）。
            //    缺省 `null` = 一句都不执行；`Middle` 传进来也跳过（出厂档就是它）。
            if (vAlign.HasValue && vAlign.Value != Label.VAlign.Middle)
                MenuDraw.SetVAlign(lb, vAlign.Value, new PxRect(x1, y1, x2, y2));
            // 原版这几条 TMP 的对齐：`Deck Name`/`Warlord Name` 居中、行里的卡名左、数量右
            if (align == Align.Right) lb.AlignRightOn(LayoutSpace.FromPixel(x2, 0f).x);
            else if (align == Align.Left) lb.AlignLeftOn(LayoutSpace.FromPixel(x1, 0f).x);
            return lb;
        }

        /// <summary>🆕 **2026-10-09（A229）自检口**：拿**任意 `parent`/`basis` 组合**真调一次上面的 `Txt`
        /// —— 自检用它造出 `basis != parent` 那一态（`Txt` 是私有的实例方法，自检没有别的路能进去）。
        /// ⚠️ 只给自检用：建出来的标签挂在传进来的 `parent` 下，调用方自己销毁。
        /// 参数里那个矩形/字号/对齐**不是判据**，只是让这次调用能走完（守卫在那之前就已经跑过了）。</summary>
        public Label TxtBasisProbeForTest(Transform parent, Transform basis)
            => Txt(parent, basis, "A229", 0f, 0f, 120f, 30f, 30f, Align.Left, "TxtBasisProbe", QDIText);

        Transform Hit(Transform parent, Transform basis, string name, PxRect r, System.Action onClick,
                      ImageQuad target = null, string art = null, string hoverArt = null,
                      string clickCue = null, string selectedArt = null)
        {
            var hit = new GameObject(name);
            hit.transform.SetParent(parent, false);
            // 🔴 **节点本身也要摆**（2026-09-23 踩）：原来只摆了里面那个 quad ⇒ **节点全停在容器的 (0,0)**
            //    （= 容器中心）。自检按名字取节点量位置时，三个按钮**量出来是同一个 x**
            //    （1247.95 = 整行的中心），而 quad 画得是对的 ⇒ **量节点与量渲染是两回事**。
            //    凡「按名字取节点」的地方（自检 / 命中的 `GetComponentInChildren`）都要求节点摆对。
            hit.transform.localPosition = Local3(basis, r.x1, r.y1, r.x2, r.y2);
            var q = ImageQuad.Create(hit.transform, CardArt.Solid(), Vector3.zero,
                                     LayoutSpace.Px(r.H), new Vector2(0.5f, 0.5f), "Hit");
            if (q != null)
            {
                q.SetAspect(r.W / Mathf.Max(1e-6f, r.H));
                q.SetTint(new Color(0f, 0f, 0f, 0f));
                q.SetRenderQueue(Q(QDIHit));    // 🆕 T24：按本扇的基档换算（默认基档 = QDI ⇒ 逐位不变）
            }
            else
            {
                // 🆕 **2026-10-18（第六轮真机）**：`ImageQuad.Create` 拿不到 `CardArt.Solid()` 时返回 null，
                //   而 `PointerLayer` **只认 `ImageQuad`**（`CollectHits` → `HitQuad`）⇒ 这颗钮**真鼠标点不动**，
                //   而节点、`WindowButton`、`onClick` 全都在（自检直调 `wb.Click()` 照样过）。
                //   ⇒ 这条**必须出声**（红线：不许静默失败；同族先例 = `MenuDraw.MakeHitQuad` 的告警）。
                Debug.LogWarning("[DeckInfo] `" + name + "` 的**命中 quad 没建出来**（`CardArt.Solid()` 取不到？）"
                                 + " —— `PointerLayer` 只认 `ImageQuad` ⇒ 这一颗**真鼠标点不动**"
                                 + "（`Btn:*` 那一族「看着是钮、点哪都没反应」的典型症状）。");
            }
            var wb = hit.AddComponent<WindowButton>();
            wb.onClick = onClick;
            // 🆕 2026-10-17（音效线 S01）：逐颗 cue（原版 `m_onClickSound`）。
            wb.clickCue = clickCue;
            if (target != null) wb.Bind(target, art, hoverArt, null, selectedArt);
            return hit.transform;
        }

        // ============================================================ 自检口（B89-E16d 追加在类尾；⛔ 生产路径别调）
        /// <summary>造「删卡组失败」那一支：`DeleteInteractable` 只有 `ApplyControlStates` 会置真，而自检要验的是
        /// **失败支的红横幅**（原版 `DeckInfoPopup___DeleteDeck_b__27_3.c:18`）⇒ 这里放开那道闸、再走同一条生产路。
        /// <para>🔴 **调用方必须先把 `DeckIndex` 置成越界值**（例如 −1），否则会**真的删掉一套卡组**
        /// （`CollectionData.DeleteDeck` 越界才返回 false）。</para></summary>
        public void DeleteDeckNowForTest()
        {
            DeleteInteractable = true;
            DeleteDeckNow();
        }

        // ============================================================ 账 `战斗逻辑驱动:1280`：`RawCardScript.ReleaseFullHeroSprite` 的第 1 个宿主
        /// <summary>原版 `DeckInfoPopup__Close`（`decomp_full/DeckInfoPopup__Close.c:19-22`）：
        /// **首句**就把本窗那张督军整身立绘放掉（`RawCardScript__ReleaseFullHeroSprite`），
        /// 之后才摘事件、`GameModesIconCollection.Release`、`GameWindow.Close`（`:53`）。
        /// <para>🔴 实参必须与**取图那一处同源**：`Build()` 里 `CardArt.DeckHero(wl.Id)`（本文件 `:1329-1330`）
        /// 用的是 `CurWarlord.Id`（= 已解析的引擎卡 id，异画键 `#HB_xx` 在这里已被 `ResolveDeckEntry` 换成原卡 id），
        /// 而 `CardArt.ReleaseFullHeroSprite` 按 `_deckArtById`（键 = 引擎 id）找登记 ⇒ 传别的 id 会**放不掉**（静默）。</para>
        /// <para>⚠️ **异画那一支本地无对应物**：原版先看 `alternateArtCard(+0x110)` 的 `fullHeroSprite`；
        /// 我们这张 `_deckArtById` **不收异画立绘**（判据 → `Core/CardArt.cs:593`「那 8 张不进本表 —— 异画不是本局立绘」）
        /// ⇒ 第二实参不传（`null`）。这是**载体缺失**，不是漏接。</para>
        /// <para>⚠️ **顺序照原版**（先放图、再 `base.Close()`）：`GameWindow.Close` 头一句是 `!activeSelf ⇒ return`，
        /// 若把放图放在它后面，「物体已不活」那一档就永远放不掉（原版那一刻也是先放图，见 `.c:19-22`）。</para></summary>
        public override void Close()
        {
            var wl = CurWarlord;                       // ⚠️ `CurInfo` 是 **struct**（`CollectionData.DeckInfo`）⇒ 别写 `CurInfo != null`（CS0019）
            if (wl != null) CardArt.ReleaseFullHeroSprite(wl.Id);
            base.Close();
        }

        // ============================================================ 🆕 2026-10-31（B104_P26 · P2-1）
        //   ⚠️ 追加在**类尾**（本文件在账里被按 `文件:行号` 引用 20+ 处）⇒ 上面的行号零漂移。

        /// <summary>`Edit Deck` 在 **`OverrideDeck != null`** 时的那一跳 = 原版
        /// `DeckInfoPopup__EditDeck.c` 的 `WindowsManager.OpenWindow&lt;DeckEditingWindow&gt;(context.Deck)`
        /// （**交的是卡组对象本身**，不是库下标）。
        ///
        /// <para>我们的等价交接口 = `CollectionData.PendingNewDeck` + `CollectionWindow.GoNewDeck()`：
        /// `DeckRuntime.Build` 开局 `TakePendingNewDeck()` 把它装成**编辑副本**，`Done` 过 `ValidateDeck`
        /// 才 `Library.Insert`（= 原版 `UploadUnsyncedDeck`；新建卡组**不入库**那条口径同
        /// `SelectDecksTab__CreateDeck.c`）。⚠️ 顺序照原版：**先 `Close()` 自己、再开编辑器**。</para>
        /// <para>🔴 调用点必须**先过 `CanImportDeck` 闸**（`Import` 态；判据 = `__EditDeck.c:21-45`）——
        /// 本方法**不重复**那道判据（同一规则的第二份迟早不一致）。</para></summary>
        void HandToEditor()
        {
            if (OverrideDeck == null)
            {
                Debug.LogWarning("[DeckInfo] `HandToEditor()` 被空 `OverrideDeck` 调到 ⇒ **什么都不开**（不许静默）。");
                return;
            }
            CollectionData.PendingNewDeck = OverrideDeck;
            CollectionData.PendingEditDeck = -1;          // 两个交接口互斥（同 `CollectionData.CreateDeck` 的口径）
            Debug.Log("[DeckInfo] `Edit Deck`：把**外部送进来的**卡组「" + CurInfo.Name + "」交给卡组编辑器"
                    + "（**尚未入库** —— `Done` 过了校验才 `Insert` = 原版 `UploadUnsyncedDeck`）");
            Close();                                      // 原版顺序：`EditButtonAction?.Invoke()` → `Close()` → `OpenWindow`
            CollectionWindow.GoNewDeck();
        }

        // ============================================================ 🆕 2026-11-03（B121-C2）· 追加在类尾
        //   （本文件被账按 `文件:行号` 引用 252 处、最深 `:2611` ⇒ 类尾新增**零行号漂移**）

        /// <summary>`Edit Deck` 那颗钮在 **`state == 0`** 时的文案键（原版 `DeckInfoControls.cs:84-95` 同族另一条）。</summary>
        public const string TermEditDeckKey = "MenuDeck/MenuButtons/EditDeck";
        /// <summary>`Edit Deck` 那颗钮在 **`state == 1`（Import）** 时的文案键。
        /// <para>判据 = 原版 `DeckInfoControls.cs:84-95`（文案键由 `state == 1` 决定；同族另一条是
        /// `MenuDeck/MenuButtons/EditDeck`）。键名逐字见 `Import Deck Popup.prefab` 上那颗 `importString`
        /// 的 `Localize.mTerm`；`Resources/official_loc_13lang.json` 现读 EN = `Import Deck`。
        /// 🔴 **2026-11-03（B121-C2）**：改前这里（`NoteUnimplementedLayers`）写着「两条键还没解出来、
        /// 本地取不到」—— **已过期**（铁律 5：就地订正，并接上）。</para></summary>
        public const string TermImportDeckKey = "MenuDeck/MenuButtons/ImportDeck";

        /// <summary>把 `Edit Deck` 那颗钮的**字**按当前 `State` 重钉一次（`state==1` ⇒ `ImportDeck` 那条键）。
        /// <para>⚠️ 为什么需要「重钉」而不只在 `Build()` 里算一次：`State` 是 **public 字段**，自检/调用方
        /// 可以在建完之后改它再调 `ApplyStateVisibility()`（见那一处的 `LayoutButtonRow(); RefreshEditDeckLabel();`）
        /// —— 只在 `Build()` 里算一次的话，那颗钮会停在旧文案上（**静默**）。</para>
        /// <para>⚠️ 找不到那颗 `Label` 时**什么都不做**（`Build()` 之前、或 `UI_Button_Mulligan` 取不到图时
        /// 它不存在）；调用点不需要判空。</para></summary>
        void RefreshEditDeckLabel()
        {
            List<GameObject> parts;
            if (!_parts.TryGetValue("Btn:Edit Deck", out parts)) return;
            string txt = Loc.T(State == DeckInfoState.Import ? TermImportDeckKey : TermEditDeckKey);
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;
                var lb = parts[i].GetComponent<Label>();
                if (lb != null) { lb.SetText(txt); return; }
            }
        }

        // ---- `Cardback Front`（原版 `Deck Info ▸ Cardback ▸ Cardback Front`）的几何 ----
        /// <summary>子件 `Cardback Front` 的**绝对矩形**（屏幕 px · `menu_dump` 的**未旋转帧**读数）。</summary>
        const float DiCbFL = 1292.9f, DiCbFT = 263.9f, DiCbFR = 1680.6f, DiCbFB = 823.2f;
        /// <summary>子件自己的 `m_LocalRotation.z`（原版 **−3.43°**；父件是 <see cref="CardbackRotDeg"/> = +1.60°）。</summary>
        const float CardbackFrontRotDeg = -3.43f;

        /// <summary>原版 `Cardback` 的**子件** `Cardback Front`（我们改前只画了父层 —— 老账，2026-11-03（B121-C2）补）。
        /// <para>判据（逐字段实读）= `python 工具/menu_dump.py bundle_menus_assets_all "Deck info Popup" --depth 12`：
        /// <code>
        /// 3  Cardback        1361.0 400.1 → 1571.0 705.1  210.00×305.00  Image  ↻1.60°  视觉 ×1.85 → 388.50×564.25
        /// 4    Cardback Front 1292.9 263.9 → 1680.6 823.2  387.68×559.32  Image  ↻-3.43°
        /// </code>
        /// ⇒ ① 子件**布局 209.56×302.33**（父链已带 1.85 ⇒ 屏幕 **387.68×559.32**）；
        /// ② 中心相对父件偏 **(+11.2, −4.9)**（父局部 px ×1.85 = 屏幕 (+20.72, −9.07)）；
        /// ③ 世界角 = 父 `+1.60°` + 子 `−3.43°` = **−1.83°**；
        /// ④ **两个 `Image` 喂的是同一张贴图**（`DeckInfoDrawer.cs:14-36`：`cardbackFront.sprite = sprite;`
        /// `cardbackBackground.sprite = sprite;` —— 同一个 `deck.GetDeckCardback().CosmeticSprite`）。
        /// </para>
        /// <para>⚠️ 上面那两个绝对矩形是 **`menu_dump` 的「未旋转帧」读数**（该工具只标不转）；我们这里
        /// 直接用它们，⛔ 别自己按 −3.43° 再算一遍 AABB（那会得到 420.5×581.5 = **包住旋转后四边形**的外框）。</para>
        /// <para>🔴 队列：父层在 `QDIRow`(3124)，子件落到 `QDIRowArt`(3125) —— **必须比父层高一档**（两张同图叠在
        /// 一起，同档同 z 时谁盖谁退化成渲染器排序）。`QDIRowArt` 本来只给 `Deck List` 抽屉的行图用，而两个抽屉
        /// **互斥**（`ToggleDrawers`）⇒ 不会同时在场。</para></summary>
        void BuildCardbackFront(Transform b, Texture2D tex)
        {
            if (b == null || tex == null) return;
            var q = Img(b, b, tex, DiCbFL, DiCbFT, DiCbFR, DiCbFB, "Cardback Front", QDIRowArt, false);
            if (q == null)
            {
                Debug.LogWarning("[DeckInfo] `Cardback Front` 那一层没建出来（`Img` 返回空）—— 出声，不静默");
                return;
            }
            q.transform.localRotation = Quaternion.Euler(0f, 0f, CardbackRotDeg + CardbackFrontRotDeg);
            _cardbackFront = q.transform;
        }

        Transform _cardbackFront;
        /// <summary>`Cardback Front` 的节点（自检用；没建出来 / 卡背图取不到 ⇒ `null`）。</summary>
        public Transform CardbackFrontForTest { get { return _cardbackFront; } }

        /// <summary>`Edit Deck` 那颗钮**现在印的字**（自检用；`Build()` 之前 / `UI_Button_Mulligan` 取不到图 ⇒ 空串）。</summary>
        public string EditDeckLabelTextForTest
        {
            get
            {
                List<GameObject> parts;
                if (!_parts.TryGetValue("Btn:Edit Deck", out parts)) return "";
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i] == null) continue;
                    var lb = parts[i].GetComponent<Label>();
                    if (lb != null) return lb.Text ?? "";
                }
                return "";
            }
        }

        // ============================================================ 🔶 自己设计（非原版）· 追加在类尾（上面的行号不漂）
        //  「默认卡组」按钮 —— 复刻原版离线版的自设计（规格真源 = `E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/OnlineGameProbe.cs`）：
        //    · `Post_DeckInfoControlsInitialize`（约 :15259）：postfix `DeckInfoControls.Initialize`，克隆 `practiceButton` 成
        //      `DefaultDeckButton`，`SetSiblingIndex(practice + 1)`，文案「默认卡组」，关掉克隆体的 I2 Localize，可见性 = `practiceButton.activeSelf`。
        //    · `OnDefaultDeckButton`（约 :15350）：`context.Deck` ⇒ `SetOnlineDefaultDeck(deck, "deckInfo")`（约 :14595）
        //      ⇒ `_roomDeck = deck; SaveDefaultDeck(DefaultDeckModeFor(deck), id, name); ApplyDeckToRoomMatch(deck);
        //         UpdateRoomDeckLabel(); UpdateRoomHeroImages();` + 日志（ProbeLog.Msg 只进日志，**无成功弹窗、不自动关窗**）。
        //    · 存储层 `SaveDefaultDeck/LoadDefaultDeckTable/LoadDefaultDeckId/DefaultDeckModeFor`（约 :14792+）→ D4 版 =
        //      `Shell/DeckDefaultStore.cs`（走 `SaveCenter`/`SaveRoot`，按模式分表、owner 过滤、旧文本格式迁移）。
        //
        //  D4 落点（本窗是自绘的，没有原版 prefab 可克隆）：
        //    · `Build()` 第 6) 段 → `Buttons` 行树序 **Practice → Default → Edit → Select**（= 离线版插在 practice 后一位）；
        //      底 `UI_Button_Mulligan`、字 `Txt(字号 40 · auto 10/40/12 · 框 294.41×76.70 · Capline · LatinCardBody→汉字自动翻 CJK)`、
        //      命中 `WindowButton`（`clickCue = PositiveCue` · `Bg Default Deck` 目标）—— 与 `Practice Deck` 逐项同类。
        //      节点名沿用本窗约定：`Buttons/Btn_Default Deck`（命中，透明 quad `Hit`，QDIHit）、`Bg Default Deck`（QDIRow）、
        //      `Text Default Deck`（QDIText）。（离线版节点名 = `DefaultDeckButton`；D4 自检口 = `pop.Btn("Default Deck")`。）
        //    · 显隐：`ApplyStateVisibility` 里 `ShowItem("Btn:Default Deck", DefaultDeckShown())`，`DefaultDeckShown() == PracticeDeckShown()`
        //      = `IsPlayerDeck && (State == Edit(0) || State == View(2))` —— 即「跟着 practiceButton」在本窗的唯一判据。
        //      ⇒ 收藏/活动窗里自己的卡组（state 0）、练习窗里自己的卡组（state 2）露；预组（IsPlayerDeck=false）、
        //        选卡组弹窗（state 3）、聊天分享（state 1）、导入态（state 1）都藏（与 practiceButton 同进退）。
        //      ⚠️ 边界（如实记）：离线版 PC 在它自带的**房间选卡组**语境（`_roomDeckPickActive`，120 s 内）会额外把 practice 藏掉、
        //        但 Default 克隆体照样露（它的 `show` 在藏 practice 之前就已取好）；安卓另有「SelectButton 非空就不加」。
        //        D4 没有那层自带房间 UI，生产里 state 3 时 practice 本来就藏 ⇒ 本按钮也藏；没有对 SelectButton 特判（按 PC 规格真源）。
        //       将来若把本窗用于房间语境，请在那层把「藏 practice、留默认」显式接上（本类当前没有该上下文标志）。

        /// <summary>`Buttons` 行四格基线的第 0 格左缘（设计 px）：364.70 = 725.20 − (324.5 + 36)。
        /// <para>离线版把 `DefaultDeckButton` 插在 `Practice Deck` 后面 ⇒ 四格 = Practice 0 · Default 1 · Edit 2 · Select 3；
        /// 原版三格基线（Practice 725.20 / Edit 1085.70 / Select 1446.20）整体各占新表的 1/2/3 格 ⇒ 隐藏复位位不动。</para></summary>
        public const float RowBaseX = BtnL - (BtnW + BtnGap);

        /// <summary>🔶 自己设计（非原版）· 按钮文案（原版离线版 `SetTextDeep(clone, "默认卡组")` + 关 I2 Localize；固定中文，不走官方词条）。</summary>
        public const string DefaultDeckLabel = "默认卡组";

        /// <summary>`Practice Deck` 的可见判据（原版 `isPlayerDeck && state ∈ {0,2}`）—— **唯一一份**，
        /// `ApplyStateVisibility` 与 `LayoutButtonRow` 都调它（以前两处各写一遍同一表达式）。</summary>
        bool PracticeDeckShown() { return IsPlayerDeck && ((int)State == 0 || (int)State == 2); }

        /// <summary>🔶 自己设计（非原版）·「默认卡组」可见判据 = 跟 `practiceButton` 一致
        /// （离线版 `Post_DeckInfoControlsInitialize`：`show = pgo.activeSelf; clone.SetActive(show)`）。
        /// D4 没有离线版的自带房间语境（那种语境下 practice 被额外藏掉、默认仍露）⇒ 这里就是 `PracticeDeckShown()`。</summary>
        bool DefaultDeckShown() { return PracticeDeckShown(); }

        /// <summary>最近一次点「默认卡组」是否存成功（自检/诊断用）。</summary>
        public bool LastDefaultDeckSaveOk { get; private set; }
        /// <summary>最近一次点「默认卡组」失败的原因（成功时为空串）。</summary>
        public string LastDefaultDeckSaveError { get; private set; } = "";
        /// <summary>最近一次点「默认卡组」存给了哪个模式（PlayModes 整数；没点过/失败 = −1）。</summary>
        public int LastDefaultDeckSaveMode { get; private set; } = -1;
        /// <summary>最近一次点「默认卡组」存下的卡组 id（没点过/失败 = 空串）。</summary>
        public string LastDefaultDeckSaveId { get; private set; } = "";

        /// <summary>「默认卡组」那颗钮**现在印的字**（自检用；`Build()` 之前 / 图取不到 ⇒ 空串）。</summary>
        public string DefaultDeckLabelTextForTest
        {
            get
            {
                List<GameObject> parts;
                if (!_parts.TryGetValue("Btn:Default Deck", out parts)) return "";
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i] == null) continue;
                    var lb = parts[i].GetComponent<Label>();
                    if (lb != null) return lb.Text ?? "";
                }
                return "";
            }
        }

        /// <summary>
        /// 🔶 自己设计（非原版）· 点「默认卡组」：= 离线版 `OnDefaultDeckButton` → `SetOnlineDefaultDeck(context.Deck, "deckInfo")`。
        /// <para>做的事（PC 规格真源逐条对照）：① 取本窗卡组 `CurDeck`（= `context.Deck`）；② `DeckDefaultStore.SetDefault`
        /// 按 `DefaultDeckModeFor` 的规则（不在房间 ⇒ 卡组自己的 `GameMode`，负数/缺失 ⇒ 经典 0）写该模式的默认
        /// （id + name + mode + owner；旧表其它模式保留；owner 不符的旧表整张被替换）；③ 记日志。</para>
        /// <para>**不做**的：不弹成功提示、不关窗、不改 `CollectionData` 的“当前卡组”选中、不写原版事件 `defaultDeckId`
        /// （那些离线版 PC 的 `OnDefaultDeckButton/SetOnlineDefaultDeck` 也没做；它们只更新 mod 自带房间的 `_roomDeck`/标签/立绘
        /// 并给本局重发卡组——D4 没有那套房间 UI，故此处不涉及；以后房间层可订阅 `DeckDefaultStore.Changed` 或调 `TryResolve`）。</para>
        /// <para>写盘失败 / 取不到卡组：`LastDefaultDeckSaveError` 记原因 + `Debug.LogWarning` + 本窗既有红横幅 `MessageToast.ShowError`
        /// （🔶 D4 的出口：本仓红线「不许静默失败」；离线版 PC 只写日志）。</para>
        /// </summary>
        void OnDefaultDeckButton()
        {
            LastDefaultDeckSaveOk = false;
            LastDefaultDeckSaveError = "";
            LastDefaultDeckSaveMode = -1;
            LastDefaultDeckSaveId = "";
            var deck = CurDeck;
            if (deck == null)
            {
                LastDefaultDeckSaveError = "没有可保存的卡组（context.Deck = null）";
                Debug.LogWarning("[DeckInfo] 🔶「默认卡组」：" + LastDefaultDeckSaveError + " ⇒ 不写盘（离线版同款日志：没拿到卡组）");
                MessageToast.ShowError(("保存默认卡组失败：" + LastDefaultDeckSaveError).Replace("**", ""), false);
                return;
            }
            int mode = DeckDefaultStore.ModeForDeck(deck);
            string why;
            bool ok = DeckDefaultStore.SetDefault(deck, out why);
            if (!ok)
            {
                LastDefaultDeckSaveError = string.IsNullOrEmpty(why) ? "未知原因" : why;
                Debug.LogWarning("[DeckInfo] 🔶「默认卡组」没存上：" + LastDefaultDeckSaveError
                                 + "（卡组「" + (deck.Name ?? "") + "」· 模式 " + mode + "）");
                MessageToast.ShowError(("保存默认卡组失败：" + LastDefaultDeckSaveError).Replace("**", ""), false);
                return;
            }
            LastDefaultDeckSaveOk = true;
            LastDefaultDeckSaveMode = mode;
            LastDefaultDeckSaveId = deck.DeckId ?? "";
            Debug.Log("[DeckInfo] 🔶「默认卡组」：「" + (deck.Name ?? "") + "」已设为模式 " + mode + " 的默认卡组（id="
                      + LastDefaultDeckSaveId + " · owner=" + DeckDefaultStore.CurrentOwner + " · `" + DeckDefaultStore.StoragePath + "`）"
                      + "；本窗不关、不弹成功提示（照离线版 PC 的 OnDefaultDeckButton / SetOnlineDefaultDeck）");
        }
    }
}
