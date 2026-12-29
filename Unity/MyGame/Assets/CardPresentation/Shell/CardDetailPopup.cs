// CardDetailPopup.cs — 卡组线最后一件：**卡片详情窗**（原版菜单版 `CardDisplayWindow`）
//
// ============================ 出处（唯一正本） ============================
// 🔴 **`资料/阶段二_卡片详情窗_原版规格.md`**（2026-09-24 建，逐节点表 + 三块面板 + 计数条 + 入口链 + 查不到的）。
//
// 两条**与直觉相反**的实证（详见正本 §〇）：
//   ① 这扇窗**不是 `bundle_menus_assets_all` 里的 prefab，是 `mainmenuwarpforge` 场景里的场景对象**
//      （出厂 `m_IsActive=false`），所以「按 prefab 找」是找不到的；
//   ② 🔴 **2026-10-12 就地订正（铁律 5）**：本行原来写「**菜单版 ≠ 战斗版**：菜单卡 523.25×832.75 px
//      （`CardUI (4)` scale 250），战斗 `CardUI Reference` scale 223.14 ⇒ **467×743**，工程里已有的
//      `Battle/CardDisplayWindow.cs` **是战斗那扇**（743px），**不能直接复用**」—— **两处都错**：
//      `CardUI Reference`（scale 223.14）**不属于这扇窗**，它是**多卡展示窗**的模板
//      （`Safe area FrontCanvas/Generic Multi Card Display Combat/Viewport/Content/CardUI Reference`）；
//      而**战斗那扇窗的 5 个卡槽同样是 scale 250、引的还是同一条 clip**
//      ⇒ **两扇窗的卡体是同一个尺寸 523.175×832.825 px**（正本 §〇·2 与 §十·4 的 2026-09-28 订正）。
//      ⇒ 「不能直接复用」这句**不成立**（正因为同源，卡格那几组数已收口到共用件 `Core/CardFan.cs`）。
//
// ============================ 结构（照正本 §一/§二/§三 抄）============================
//   · `Menu Dark Background` rect 比屏幕大（盖住任何画幅）· 色 **(0,0,0,.773)** → **点它关窗**
//     🔴 原版**全树没有关闭钮**（`Close*` 只命中 `BackgroundCloseButton`）⇒ 关 = 点遮罩 / ESC
//   · `Card Display` **584,106 → 1336,974**（752×868）· 卡本体在 `Cards/CardUI (4)/2DCard` = **523.25×832.75**
//   · `LowerSection` **300,921.34 → 1620,1058.34**
//     ├ `FlavourTextBG` 300,900.84→1620,1078.84（原版 `spr=0`、运行时由 `FlavourTextSO` 喂 ⇒ **本地没有**）
//     ├ `LoreText` 335,943.11→1585,1036.58 **fs35 auto[10,35] hAlign=Center**
//       ⚠️ **2026-10-15 就地订正（`A2111` 表三·4）**：本行原来写 `hAlign=Right` —— 与本文件
//       `BuildLoreText` 里那条判据（`m_HorizontalAlignment = 2` = Center）**自相矛盾**。
//       `Right` 是错的，两处摆放**都是 Center**。另外这一格的 fs35 是**菜单版专有**：
//       战斗版那颗是 `fs32 auto[18,32]`（`CardWinBox.LorePxBattle`）—— 判据 → `Core/CardWinBox.cs`。
//     ├ `Voice Over Button` 1650,945.51→1738.66,1034.17（88.655²，`40k_UI_bt_voicelines`）
//     └ `Show Card Text` 181.34,945.51→270,1034.17（88.655²，`40k_UI_bt_eye`）
//   · `Panel`（VLG align4）**1294,146.37 → 1744,903.35**，三块 **x=[1294,1744] 宽 450**、y **146.71 / 411.12 / 673.42**
//     ├ `Crafting Panel`（创建副本）· `Upgrade Panel`（升级）· `Alternate Art Panel`（异画）
//   · `Card Counter` **825.07,829.81 → 1094.93,909.19**（三个 TMP：`x{n}` / `"/ "` / `{n}`）
//   · `Wildcard Segment`（0,71→1920,156）+ `WIldcard Counter`（1470,71→1870,156）
//
// ============================ 没建的 / 我们挑的（逐条出声）============================
//   · **`FlavourTextBG` 那张底图本地没有**（`sprite=0`，预设喂的是 `FlavourTextSO`）⇒ 我们只画字、不画底。
//   · **`Lore Text` 的内容**：原版是**背景故事**；我们引擎里**没有 lore 字段** ⇒ 这里画**卡面效果文字**
//     （= `项目任务.md` §三 第 13-E 条第 8 项那条老账的同一件事），**如实标**。
//   · **升级表数值是我们编的**（原版在服务端 `CardTierConfig`）—— 照实拍那个数据点
//     （等级 3 = 4 张 + 2000 + 500 锻造点）做梯度，见 `CardProgress`。**用户 2026-09-22 已裁决照办。**
//   · **不扣货币**：单机资源固定 2000（同上裁决；⚠️ 2026-10-24 用户把固定值由 9999 改为 2000）⇒ 升级面板里那一格金币**永不动**。
//     🔴 **2026-10-18 就地订正（铁律 5）**：这一段原来记着「两块面板恢复后，那两颗钮本版都不改任何数
//     （升级钮 `Interactable=false`、创建副本只出声）」——**那一整段已过期**，用户当天拍板
//     「照参考图那样布置…并且**通过升级按钮进行不同等级的卡框切换**」⇒ 两颗钮**都接了真机制**：
//       · **创建副本** = 扣 1 张同稀有度通配符（本地库存，初始 99/档、可扣减、落盘）+ `owned +1`；
//       · **升级** = 多余副本够就升一级，**等级 = 卡框档**（`CardView` 把 `CardProgress.Level` 喂给
//         `CardArt.Frame/Sdf` 的 `tier`）⇒ 重画后卡框换成新档；满级 ⇒ `Content` 关 + `No Upgrade Warning` 露。
//     ⇒ 判据与落地见 `CardProgress`（存档段 / `Level` / `Wildcards`）与 `BuildCrafting` / `BuildUpgrade`。
//     🆕 **2026-10-24（主对话裁定 · 铁律 5 订正）**：「创建副本」那条链**补齐了原版的后半段** ——
//       原版 `CraftingPanel.TryCraftingInternal` 是「**发出合成请求之后、同一次调用里**就 `DoVFX()`」
//       ⇒ 我们现在 = `CraftHit` → `OnCraftClicked` → `TryCraft`（真请求：`DoCraft`，扣通配符 + owned+1）
//       → `PlayCraftVfx`（原版 `craftVFXs[]` 的 **按钮 + 前台卡**两件，`WarpforgeUiEffect.PlayWildcardCraft`）。
//       🔴 **失败 ⇒ 不播**（原版失败走 `OnFail_22_1` 的 `ShowErrorMessage(10)`，不调 `DoVFX`）。
//       ⚠️ 2026-10-18 那版「点击但不起作用、保持可点外观」**已作废**；可交互度回到原版
//       `CraftingPanel__CheckButtons.c` 的判据（**有同稀有度通配符才可点**）。详见 `OnCraftClicked`。
//       🆕 **2026-10-24（A6）补上**：原版那**另一支** ——「**传奇 且 `owned == 1` ⇒ 先弹确认窗**、
//       确认前**一件特效都不播**」（`CraftingPanel__TryCrafting.c:26-49`）现在也照做了：
//       `OnCraftClicked` 前加闸（= `TryCrafting` 那一层）→ `ShowMessagePopUp` 那扇 2 按钮窗
//       （左 `Cancel` / 右 `OK`）→ `OK` 才走 `CraftNow()`（= `TryCraftingInternal`）。见 `OnCraftClicked`。
//     ⚠️ **仍然保留的两处「我们编的」**：升级消耗表（`NeedCopies/NeedGold/Points`，原版在服务端
//     `CardTierConfig`；照实拍那个数据点做的梯度，用户 2026-09-22 已裁决照办）· 通配符的**初始**库存
//     （原版是服务端发放，没有本地发放源）。
//   · `Debug Add cards`（开发用）· `Item Information Panel`(act=F) · `Game Mode Icon` 那类 **不建**。
//   · `Alternate Art Panel`：**本地只有 7 张督军异画**（2 种风格）⇒ 不是这张卡就**没有异画可切**
//     （如实说，不给别的督军换 —— 异画**绑死在那张卡上**，见 `CardArt.AltArt` 的注释）。
//     ✅ **2026-10-12（A1699）：左右两颗 `Select Art Button` 已建**（原来缺，见 `BuildAltArrow`）——
//     它们**照原版**在 `0..N` 档之间回绕（0 = 原画）、换的是**前台那张**的立绘
//     （`CardData.artOverride`，与收藏窗 Styles 页同一份表 `CollectionWindow.AltArtCards`）。
//     🔴 **2026-10-17（D17 = 账上 A856）**：原版 `AlternateArtPanel.Initialize` 在**没有异画风格**时
//     **整块 `GameObject.SetActive(false)`**（判据 = `decomp_full/AlternateArtPanel__Initialize.c:22-38`），
//     我们原来**不管有没有都画那一块** ⇒ 已改成「没有 ⇒ 整块关」（**节点留着、只关**，同原版；
//     判据与「为什么判据是数据不是贴图」→ `HasAltArtStyle` / `BuildAltArt` 的注释）。
//     ✅ **2026-10-17 订正（铁律 5）**：本行原来写「原版 `CardDisplayOptions` 在**同一个** `CardDisplayWindow`
//     prefab 上、战斗侧 `showOptions` 传 `DisplayCardEffects(...)` ⇒ **原版战斗侧可能出这块、我们是缺口**」
//     —— 🔴 **记反了**。逐字段现核：**13 个竞技场**的 `CardDisplayWindow.options` **全是 `{0,0}` = null**
//     （`informationPanel` / `tryShowResources` 同样 13/13 为 0），**只有菜单版有**
//     （`bundle_scenes_scenes_mainmenuwarpforge`）；而 `CardDisplayWindow__ShowCard.c:159` 那句守卫
//     （`if (options == null || …) goto …`）⇒ **战斗侧永远不出这一块**。`ShowBattleCard` 传的那个
//     `showOptions` 在战斗侧是**空转**（它真正切的是 `cardEffectsGroup`）。⇒ **我们那扇不建 = 与原版一致**
//     （**不是缺口**）；同族的眼睛钮恰好相反（原版战斗版也没有、**是我们多建了一颗** ⇒ 已删）。
//     判据全文 → `资料/普查产出_1017/W_B4_战斗详情窗.md`（+ 六条断言在 `Editor/BattleScene.cs` 的 §A860）。
using System.Collections.Generic;
using DG.Tweening;          // 换位那两条补间（`CardView.TweenPose` 返回 `Tween`，旧注释写的 `CardTween.ToPose` 已于 2026-10-24 `A11` 退役）
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>🆕 2026-10-18：`CardProgress` 存档的**一条**（`id` → 值）。`JsonUtility` 不支持字典 ⇒ 用数组。</summary>
    [System.Serializable]
    public class CardProgressEntry
    {
        public string id;
        public int v;
    }

    /// <summary>🆕 2026-10-18：`CardProgress` 的存档根（`SaveRoot.Path/WarpforgeCardLevels.json`，🆕 2026-11-03 B128：根 = `C:\warpforgesave`）。
    /// 形状与为什么这么存 → `CardProgress` 里「存档」那一段的注释。</summary>
    [System.Serializable]
    public class CardProgressSave
    {
        public int version = 1;
        /// <summary>🔶 会话462 卡牌库存基线版本（用户拍板「重置旧档库存」）：旧档缺键/0 = 旧自设给足；新码写 1。
        /// 只在整份 `WarpforgeCardLevels.json` / 中央 `_ours_CardProgress` 的 `_owned` 上触发一次重置；等级/通配符保留。</summary>
        public int stockBaseline = 0;
        public List<CardProgressEntry> levels = new List<CardProgressEntry>();
        public List<CardProgressEntry> owned = new List<CardProgressEntry>();
        public List<CardProgressEntry> wildcards = new List<CardProgressEntry>();
    }

    /// <summary>单机口径的卡牌进度（拥有数 / 等级）。**升级表数值是我们编的**，见文件头。</summary>
    public static partial class CardProgress
    {
        /// <summary>🔶 会话462按用户裁定「按原版真实库存 2/2」改回真实库存口径：每张卡初始实际持有 **2** 张。
        /// 判据 = 原版库存模型 `RemainingUses`（离线原版 `tools/add_inventory.py` 逐卡写 `remainingUses = copies`，缺省 2）；
        /// ⛔ 不再用旧的「给足」虚增 `DeckCap + 9`（x11/x10），也不按 `DeckCap` 截真实库存：
        /// 传奇/督军真实库存同为 2 张，只是**卡组上限**另由 `DeckCap(rarity, type)` 算 1（展示才取 min）。
        /// 开包/合成在真实库存上 +1，出售只动真实多余副本。</summary>
        public const int OriginalCopiesPerCard = 2;

        /// <summary>卡牌库存基线版本（写进 `CardProgressSave.stockBaseline` 与 `InventoryStore.StoreDto.stockBaseline`）。
        /// `0`/缺键 = 会话457 之前的旧「给足」库存；`1` = 已按真实库存基线重置（或新码新建）。
        /// 旧档在读取时先备份原文件再归类为一次性重置；带此标记的新档永不自动重置（合法 3/1 等增量保留）。</summary>
        public const int StockBaselineVersion = 1;

        /// <summary>升到第 i 级**累计**要几张副本（下标 = 等级）。`MaxLevel = 4`。🔶 此表仍是工程自拟，非原版真值。</summary>
        public static readonly int[] NeedCopies = { 0, 0, 2, 5, 9 };
        /// <summary>升到第 i 级要多少金币（**我们编的，不是原版**）。</summary>
        public static readonly int[] NeedGold = { 0, 0, 500, 1000, 2000 };
        /// <summary>升到第 i 级给多少锻造点（照实拍那个数据点做的梯度；**我们编的**）。</summary>
        public static readonly int[] Points = { 0, 0, 100, 250, 500 };
        public const int MaxLevel = 4;

        /// <summary>能放进卡组的张数上限（规则书：经典 **传说 ≤1**、普通/稀有/史诗 ≤2）。
        /// ⚠️ **不带卡型这一档 = 「非督军」档**（等价于 <c>DeckCap(rarity, null)</c>）。
        /// 一旦手上拿得到 <c>CardDef.Type</c>、而且那张卡可能是督军，就**必须**走下面那个重载 ——
        /// 🔴 判据 = 原版 `GetMaxCopiesInDeck` 那句 `if (cardType == 10) return 1;`（**在稀有度之前**）：
        /// `d:/2/tools/decomp_full/Everguild.LiveOps.GameplayVariablesData__GetMaxCopiesInDeck.c:7-9`。
        /// 我们池子里 **28 位督军不是传说**（epic 15 / rare 13）⇒ 只看稀有度会把它们算成 2（A894）。</summary>
        public static int DeckCap(string rarity) { return DeckCap(rarity, null); }

        /// <summary>能放进卡组的张数上限 —— **带卡型那一档**（判据同 <see cref="DeckRules.CopyLimit(string,string)"/>）。
        /// 🔴 规则**只有一处实现**：转发给 `DeckRules.CopyLimit`（`RuleEngine/Core/DeckRules.cs`）；
        /// ⛔ 别在这里再写一份 `rarity == "legendary" ? 1 : 2`（本工程「两处写同一条规则 = 迟早不一致」）。</summary>
        public static int DeckCap(string rarity, string type) { return DeckRules.CopyLimit(rarity, type); }

        static readonly Dictionary<string, int> _owned = new Dictionary<string, int>();
        static readonly Dictionary<string, int> _lvl = new Dictionary<string, int>();
        /// <summary>通配符库存（键 = **小写稀有度**：`common` / `rare` / `epic` / `legendary`）。
        /// 缺省 = <see cref="WildcardsPerRarity"/>。🆕 2026-10-18（见下面「存档」那一段）。</summary>
        static readonly Dictionary<string, int> _wild = new Dictionary<string, int>();

        // ============================================================ 🆕 2026-10-18：**存档**（等级 / 拥有数 / 通配符）
        //
        // 🔴 **起因**：用户当天拍板「照参考图那样布置『创建副本 / 升级』两块面板」+
        //   「**通过升级按钮进行不同等级的卡框切换**」⇒ 等级与通配符库存必须有落盘，
        //   否则「升了一级 / 扣了一张通配符」**关掉游戏就没了**（静默丢数据，红线）。
        //
        // 文件：`SaveRoot.Path/WarpforgeCardLevels.json`（**玩家存档位**，不进 git；🆕 2026-11-03 B128：根 = `C:\warpforgesave`）。
        // 形状（`version` 留给以后迁移；读档时只认三个数组）：
        //   { "version": 1,
        //     "levels":    [ { "id": "UM82", "v": 2 } ],
        //     "owned":     [ { "id": "UM82", "v": 12 } ],
        //     "wildcards": [ { "id": "epic", "v": 98 } ] }
        // ⚠️ **不用字典**：`JsonUtility` 不支持 `Dictionary` ⇒ 落成 `id/v` 数组（这是它的既有约束，不是我们挑的）。
        // ⚠️ **`owned` 也一起存** —— 不存的话「创建副本 +1」重开游戏就回滚，那条链等于没做。
        //   它只在**首次**由 `Owned()` 按「给足」口径算出初值，之后以存档为准。
        // ⚠️ 读写失败**不抛**：`LogWarning` 出声 + 用缺省值继续（同 `CardArt` 那套「没有美术也照跑」）。
        // 🔴 **自检里关掉落盘**：`ResetForTest()` 会把 `_persist` 置 false 并跳过读盘 —— 否则跑一次
        //   自检就会改写开发机上的玩家存档，而且下一次自检会被上一次的值污染（不可复现）。
        // ⚠️ 两个容器类放在**文件级**（不是嵌在 `CardProgress` 里）—— `JsonUtility` 对**嵌套类型**
        //   的支持在各 Unity 版本上不一致，放平最保险（它们不是 `MonoBehaviour`，不需要同名文件）。

        /// <summary>存档文件名（**只此一处**；路径 = `SaveRoot.Path`）。</summary>
        public const string SaveFileName = "WarpforgeCardLevels.json";

        static bool _loaded;        // 懒加载过没有（无论读盘成功与否）
        static bool _persist = true; // 自检里置 false（见上面那一段）
        static bool _stockResetBackupFailed;   // 旧库存档备份失败 ⇒ 本进程拒绝把未迁移值盖写/冒标新版本；下次启动重试

        static string SavePath
        {
            get
            {
                // 🆕 2026-10-31（`B104_P3`）自检用 `OverridePath` 改道；🆕 2026-11-04（`B140_V4b`）批处理 ⇒ 沙箱，非批处理 ⇒ `SaveRoot.Path`（逐字节不变）
                return !string.IsNullOrEmpty(OverridePath)
                     ? OverridePath
                     : SaveSandbox.Dir(SaveFileName);
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _stockResetBackupFailed = false;
            if (!_persist) return;
            try
            {
                var path = SavePath; string text = SaveCenter.ReadThroughLegacy(SaveKeys.OursCardProgress, path);   // 🆕 2026-11-02（B117_F4 · UI-15/B-322）：**先中央档、再旧档**；两处都没有 ⇒ null（⛔ 别恢复裸 `File.Exists` + `ReadAllText`）
                if (text == null) return;   // 第一次跑：没有存档 = 出厂态，不吵
                var d = JsonUtility.FromJson<CardProgressSave>(text);
                if (d == null) return;
                // ============ 会话462：旧库存档一次性重置（用户拍板「重置旧档库存」）============
                // 判据 = 文件里没有新基线版本标记（缺键/0）。旧档的 `_owned` 是旧自设给足 x11/x10（或曾合法 +1 后的更大值）；
                // 用户定一律视为不可区分、重置回真实库存基线2。先原样备份会被改写的文件，备份失败则不重置/拒写。
                bool legacyStock = d.stockBaseline < StockBaselineVersion;
                var backups = new List<string>();
                if (legacyStock)
                {
                    bool backed = true; string bak;
                    if (!Inventories.BackupFileForOwnedReset(path, out bak)) backed = false;
                    if (!string.IsNullOrEmpty(bak)) backups.Add(bak);
                    if (SaveCenter.StoreOn)
                    {
                        string centralPath = null;
                        try { centralPath = SaveCenter.PathOf(SaveKeys.OursCardProgress); }
                        catch (System.Exception ex) { Debug.LogError("[OwnedReset] 算不出中央卡牌进度档路径：" + ex.Message); backed = false; }
                        if (!string.IsNullOrEmpty(centralPath) && !string.Equals(centralPath, path, System.StringComparison.OrdinalIgnoreCase))
                        {
                            if (!Inventories.BackupFileForOwnedReset(centralPath, out bak)) backed = false;
                            if (!string.IsNullOrEmpty(bak)) backups.Add(bak);
                        }
                    }
                    if (!backed)
                    {
                        _stockResetBackupFailed = true;
                        Debug.LogError("[OwnedReset] 卡牌进度旧档备份失败 ⇒ 本次不重置 `_owned`、不写新版本标记（保留原值，下次启动重试）：" + path);
                    }
                    else
                    {
                        Debug.Log("[OwnedReset] 发现旧库存档 `" + path + "`（stockBaseline=" + d.stockBaseline + "，旧 `_owned` " + (d.owned != null ? d.owned.Count : 0)
                                + " 条）⇒ 旧给足值一律重置为真实库存基线 " + OriginalCopiesPerCard + " 张；等级/通配符保留；原文件备份："
                                + (backups.Count > 0 ? string.Join(" ; ", backups.ToArray()) : "<原文件不存在>"));
                    }
                }
                bool resetOwned = legacyStock && !_stockResetBackupFailed;
                if (d.levels != null) foreach (var e in d.levels) if (e != null && !string.IsNullOrEmpty(e.id)) _lvl[e.id] = e.v;
                if (d.owned != null) foreach (var e in d.owned) if (e != null && !string.IsNullOrEmpty(e.id)) _owned[e.id] = resetOwned ? OriginalCopiesPerCard : e.v;
                if (d.wildcards != null) foreach (var e in d.wildcards) if (e != null && !string.IsNullOrEmpty(e.id)) _wild[e.id] = e.v;
                Debug.Log("[CardProgress] 读档成功：" + path + "（等级 " + _lvl.Count + " 条 · 拥有数 " + _owned.Count
                        + " 条 · 通配符 " + _wild.Count + " 条 · stockBaseline=" + d.stockBaseline + "）");
                if (resetOwned)
                {
                    // 立即写回规范档（带 stockBaseline=1，保留 levels/wildcards，只把 owned 重置为2）⇒ 再次启动直接走新档分支，幂等。
                    if (!Save(mirrorLegacyOnce: true)) Debug.LogError("[OwnedReset] `_owned` 已在内存重置为 " + OriginalCopiesPerCard + "，但规范化存档写回失败 ⇒ 本次运行用重置值，下次启动会重新备份/重试（原备份仍在）");
                }
            }
            catch (System.Exception ex)
            {
                // 文件坏了 / 权限不够 ⇒ **不崩**，按缺省走，并且出声（不静默）
                Debug.LogWarning("[CardProgress] 等级存档读不出（" + SavePath + "）：" + ex.Message
                               + " ⇒ 按缺省（等级 1 / 真实库存基线 " + OriginalCopiesPerCard + " 张 / 通配符 " + WildcardsPerRarity + "）继续");
            }
        }

        /// <summary>落盘。🆕 **2026-10-31（`B104_P3`）**：改成**返回成败**（原来是 `void`，异常只 `LogWarning`
        /// ⇒ 所有调用方都以为写成功了）。
        /// <returns>`true` = 写下去了 **或** 本进程按设计不落盘（`_persist == false`，自检档）；
        /// `false` = **真的写失败**（已 `LogError` 出声，调用方据此撤销内存改动 / 不报成功）。</returns></summary>
        static bool Save(bool mirrorLegacyOnce = false)
        {
            if (!_persist) return true;       // 自检档 = 设计上的空操作，⛔ 不是失败
            if (_stockResetBackupFailed)
            {
                Debug.LogError("[OwnedReset] 旧卡牌进度档备份失败、旧 `_owned` 尚未重置 ⇒ 本进程拒绝写 CardProgress（避免把旧给足值冒标成新基线）：" + SavePath);
                return false;
            }
            try
            {
                // 会话462：新码任何一次写盘都带新基线版本标记；读到旧档时已先备份+重置，之后合法开包/合成/出售的 3/1 永不再被重置。
                var d = new CardProgressSave { stockBaseline = StockBaselineVersion };
                foreach (var kv in _lvl) d.levels.Add(new CardProgressEntry { id = kv.Key, v = kv.Value });
                foreach (var kv in _owned) d.owned.Add(new CardProgressEntry { id = kv.Key, v = kv.Value });
                foreach (var kv in _wild) d.wildcards.Add(new CardProgressEntry { id = kv.Key, v = kv.Value });
                string payload = JsonUtility.ToJson(d, true);
                string werr; if (!SaveCenter.SaveThroughLegacy(SaveKeys.OursCardProgress, SavePath, payload, out werr)) { Debug.LogError("[CardProgress] 等级存档**写不出**（" + SavePath + "）：" + werr + " ⇒ 本次改动只在内存里（关掉游戏会丢）"); return false; }   // 🆕 2026-11-02（B117_F4）：中央档 + 双写旧档（`SaveCenter.StoreOn` 关着 ⇒ 只写旧档，与切换前同形）
                // 会话462：SaveCenter.LegacyMirrorOn 默认 false 时正常写盘只写中央档。旧库存档一次性规范化必须**连 legacy 原文件也落成带 marker 的新形状**
                // （它已被备份；否则中央档丢失时会退回无标记旧值，旧客户端/外部检查也仍看到 x11/x10）。仅这次迁移强制 MirrorNow；之后普通保存照旧。
                if (mirrorLegacyOnce && SaveCenter.StoreOn)
                {
                    string mkey = SaveKeys.OursCardProgress;
                    if (!SaveCenter.MirrorNow(mkey, payload))
                    {
                        Debug.LogError("[OwnedReset] 规范化卡牌进度已写中央档，但强制双写旧档失败（" + SavePath + "）：" + (SaveCenter.LastMirrorError ?? "未知") + " ⇒ 下次加载优先读中央档，旧档旧值仅留作备份");
                        return false;
                    }
                }
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[CardProgress] 等级存档**写不出**（" + SavePath + "）：" + ex.Message
                             + " ⇒ 本次改动只在内存里（关掉游戏会丢）");
                return false;
            }
        }

        /// <summary>卡牌真实拥有数（会话462 起按原版真实库存口径）。正本 = 背包 `Inventories.Cards`；未播种条目回退
        /// <see cref="OriginalCopiesPerCard"/>（2 张），⛔ 不再按「卡组上限 + 升满所需」虚增（旧 x11/x10）。
        /// 本函数只读**原始库存**，不按构筑上限截断：传奇/督军也拥有 2 张、是否可带上场由 `DeckCap(rarity, type)` 另算。
        /// 旧 `_owned` 缓存只作未落背包的兼容读取；新档/未缓存条目一律回真实库存基线。</summary>
        /// <summary>卡牌背包的存档名（`WarpforgeInventory/cards.json`）。</summary>
        public const string InventoryName = "cards";

        public static int Owned(string id, string rarity)
        {
            EnsureLoaded();
            // 拥有数的正本 = 背包 `Inventories.Cards`（`CardProgress.AddOwned` 同步写它）。
            var info = Inventories.Cards.Get(id);
            if (info != null) return info.Amount;
            int v;
            if (id != null && _owned.TryGetValue(id, out v)) return v;
            v = OriginalCopiesPerCard;
            if (id != null) _owned[id] = v;
            return v;
        }
        /// <returns>🆕 **2026-10-31（`B104_P3`）**：拥有数是不是**真的写进了盘** —— `false` 只在
        /// 「落盘门开着却写失败」时出现（门关着 = 批处理 / 自检档的设计性空操作 ⇒ 算成功）。
        /// 调用方（`CardDetailPopup.DoCraft`）据此**不报「创建副本成功」**。</returns>
        public static bool AddOwned(string id, string rarity, int n)
        {
            // 🔴 **2026-10-25（迁移第二步）**：写口也走背包（正本）。
            //   🆕 会话462：播种口径改为原版真实库存 `OriginalCopiesPerCard`（每张 2 张，`CollectionWindow.CardsState`）。
            //   `AddOwned(+1)` = 开包/合成真实入库；`AddOwned(-n)` = 出售多余副本。数值仍按原始持有量比较：
            //   未播种条目 `Owned` 回 2，拥有/未拥有只看 >0，不再默认 11/10 张。
            var info = Inventories.Cards.Get(id);
            // 🆕 会话447（SHELL-SHOP-001 开包发卡）：卡在背包里时**同时**把新数量写进 `_owned` —— 否则 `Save()` 写出的 `WarpforgeCardLevels.json`
            //   里这一张还是旧数（重启后全靠 `cards.json` 的 Load 兜底）；两份落盘一致才扛得住「重开保持」。
            if (info != null) { int nowAmt = System.Math.Max(0, info.Amount + n); info.SetAmount(nowAmt); _owned[id] = nowAmt; }
            else _owned[id] = Owned(id, rarity) + n;          // 兜底：卡不在背包里
            // 背包也落一次（`InventoryStore` 自带「批处理不碰玩家存档」那道门 ⇒ 自检里是空操作）
            // 🆕 **2026-10-31（`B104_P3`）**：两个落盘口的返回值原来都丢掉 ⇒ 写失败也当成功。现在两个都判：
            //   · 落盘门关着（`InventoryStore.StoreOn == false` / `_persist == false`）= 设计上的空操作 ⇒ 算成功；
            //   · 门开着却写失败 ⇒ `false`（两个口各自已经出过声，这里只把「算不算成功」这件事交回调用方）。
            bool invOk = InventoryStore.Save(InventoryName, Inventories.Cards);
            bool progOk = Save();                                   // 🆕 2026-10-18：落盘（见「存档」那一段）
            return (invOk || !InventoryStore.StoreOn) && progOk;
        }
        /// <summary>这张卡的等级 —— **等价于原版 `RawCardScript.get_CardTier()` 的 1 基写法**（1..`MaxLevel`）。
        ///
        /// <para>🔴 **2026-10-18 改判：缺省 = 1（不再是 `MaxLevel`）。** 用户当天拍板
        /// 「照参考图布置『创建副本 / 升级』两块面板」+「**通过升级按钮进行不同等级的卡框切换**」——
        /// 缺省若仍是 4，**每张卡一上来就满级** ⇒ `CanUpgrade` 恒假 ⇒ 升级钮永远是灰的、
        /// 卡框也永远只有 tier4 一档，「升级换框」这条链**根本走不到**。
        /// ⇒ 按原版口径定案：**新卡一律 Tier1**（`CardTier{Tier1=0..Tier4=3}`，显示等级 = 内部值 + 1；
        /// 判据 `UpgradePanel__CheckUpgradeRequirements.c` 的 `CardTier + 2` = 「升到第 N 级」）。</para>
        /// <para>**历史（保留是为了别再翻回去）**：2026-10-12 用户曾裁定「默认最高级」⇒ 缺省 1 → `MaxLevel`，
        /// 理由是当时**不做升级机制**、不想让面板印出「升级到第 2 级」而后面的卡框却永远是最高档 ——
        /// 那是「两处数打架」的权宜之计。2026-10-18 升级真做了、卡框也真跟着等级走了 ⇒ **那个前提消失**，
        /// 两处现在是**同一个数**（`CardView` 直接把本函数喂给 `CardArt.Frame/Sdf` 的 `tier` 形参）。</para>
        ///
        /// <para>⚠️ **存档**：2026-10-18 起有落盘（`WarpforgeCardLevels.json`，见上面「存档」那一段）。
        /// 读档失败 / 没有存档 ⇒ 回这个缺省 1。写入点 = `SetLevel`（调用方 = `DoUpgrade` / `DoDowngrade`；🆕 2026-11-01 `B111_S2` 就地订正：原来写「唯一调用方 `DoUpgrade`」，`DoDowngrade` 也在调它。`SetLevel` 现在回 `bool` = 「这一级真的落盘了吗」，写盘失败时内存**已撤回**）。</para>
        ///
        /// <para>⚠️ **连带后果（都已核实过）**：缺省 1 之后 `CanUpgrade` 在「给足」口径下（`Spares` = 9）
        /// **恒真** ⇒ `BoosterPackOpenWindow.ReadyForLevelUp`（开包那枚「可升级」角标）**由恒假变回可按**。</para></summary>
        public static int Level(string id)
        {
            EnsureLoaded();
            int v;
            if (string.IsNullOrEmpty(id)) return 1;
            return _lvl.TryGetValue(id, out v) ? Mathf.Clamp(v, 1, MaxLevel) : 1;
        }
        public static bool SetLevel(string id, int l)
        {
            if (string.IsNullOrEmpty(id)) return false; EnsureLoaded();   // 🔴 2026-10-31（`B110_F1`）：**先读档再写** —— `Save()` 会把当时的 `_lvl`/`_owned`/`_wild` **整份写回**；若在任何人摸过 `Level()`/`Owned()` 之前调一次本方法，不先 `EnsureLoaded()` 就会把玩家的等级/拥有数/通配符**整份清空**（静默数据丢失）。🆕 2026-11-01（`B111_S2`）：返回值 = 「这一级**真的落盘**了吗」（`false` ⇒ 内存已撤回、盘上仍是旧值）。
            int prev; bool had = _lvl.TryGetValue(id, out prev);   // 🆕 2026-11-01（`B111_S2`）：落盘失败要**撤回内存** ⇒ 先记下写之前的原值（`had == false` ⇒ 原来没有这一格，撤回 = 删掉它）
            _lvl[id] = Mathf.Clamp(l, 1, MaxLevel); if (Save()) return true; if (had) _lvl[id] = prev; else _lvl.Remove(id); return false;   // 🆕 2026-10-18：落盘 · 🆕 2026-11-01（`B111_S2`）：**判 `Save()` 的返回值**（原来直接丢掉 ⇒ 写盘失败也算成功，关游戏就丢；同族 = `B104_P3` 的 `AddOwned` / `TrySpendWildcard`）
        }

        // ============================================================ 🆕 2026-10-18：**通配符库存**
        //
        // 原版：创建副本消耗**同阵营同稀有度 1 张通配符**（`CardServices__CheckForCardCrafting.c`：
        //   按 army+rarity 找通配符且数量 > 0；`CraftingPanel__CheckButtons.c`：有价但没通配符 ⇒ 钮 `interactable=false`）。
        // 我们：**没有发放源**（原版那套走服务端）⇒ 给每档一个**初始库存**、之后**可扣减**并落盘。
        //   ⛔ 这不是「伪造服务端」：初始值是我们挑的（= 本工程「资源给足」那条单机口径的同一档做法），
        //   扣减是真扣、扣到 0 钮就灰（与原版同一支）。

        /// <summary>每档稀有度的**初始**通配符库存（= 2026-09-28 用户拍板那个 `99` 的口径）。
        /// 只作「没有存档时的初值」，之后以 <see cref="Wildcards"/> 的实读为准。</summary>
        public const int WildcardsPerRarity = 99;

        /// <summary>这张卡那种稀有度的通配符还有几张 —— **「不分阵营」那一桶**（历史存档/自检/既有调用点的兼容口）。🆕 2026-10-26（F7）：详情窗改走两维重载 <see cref="Wildcards(string,string)"/>（`(army, rarity)` = 原版 `CheckForCardCrafting` 的谓词）；本重载等价 `Wildcards(null, rarity)`，但少一道「这一档有没有通配符定义」的闸（`special` 这边 99 / 两维那边 0）—— 保留旧行为是为了不动既有自检（`Editor/CollectionScene.cs` · `CardFaceAssertE5.cs` 用它摆库存）。⛔ 新代码别再用这一支。</summary>
        public static int Wildcards(string rarity)
        {
            EnsureLoaded();
            int v;
            var k = (rarity ?? "").ToLowerInvariant();
            return _wild.TryGetValue(k, out v) ? Mathf.Max(0, v) : WildcardsPerRarity;
        }

        /// <summary>🆕 **2026-10-31（`B104_P3`）就地删除**：这里原来是**单参**重载 `TrySpendWildcard(string rarity)`
        /// （「不分阵营」那一桶的旧口）。全仓 `grep "TrySpendWildcard"` 现读 = **零个调用点**
        /// （只有 `Shell/Deck/DeckRuntime.cs` 的一段注释提到这个名字），而它自己是 `Save(); return true;`
        /// —— **写盘失败照样报扣成功**（本波要修的就是这一族）。
        /// ⇒ **删掉**，而不是留一份「旧口径 + 不看返回值」的实现等人误用（同文件 `Wildcards(string)` 的 doc 也写着
        /// 「⛔ 新代码别再用这一支」）。要扣通配符一律走两维重载 <see cref="TrySpendWildcard(string,string)"/>。</summary>

        /// <summary>多余副本数 = 原始拥有 − min(原始拥有, 卡组上限)（**原版 `CardCounterDisplay.Initialize` 的判据**：
        /// `GetMaxCopiesInDeck(card.rarity, card.cardType)`，督军/传奇上限 1、其他 2）。
        /// 会话462：优先传 `type`（`CardDef.Type`）—— 真实库存 2 张时非传说督军 2−min(2,1)=1 张多余副本，不再按稀有度误当成 0。
        /// `type == null` 仅保留给拿不到卡型的旧调用；收藏/详情/升级/出售等有卡型的路径必须传。</summary>
        public static int Spares(string id, string rarity, string type = null)
        {
            int o = Owned(id, rarity), cap = DeckCap(rarity, type);
            return o - Mathf.Min(o, cap);
        }
        /// <summary>升到下一级够不够（**只吃按正确卡型算出的多余副本**；升级消耗表仍为工程自拟，见 `NeedCopies`）。</summary>
        public static bool CanUpgrade(string id, string rarity, string type = null)
        {
            int l = Level(id);
            return l < MaxLevel && Spares(id, rarity, type) >= NeedCopies[l + 1];
        }

        /// <summary>自检用：清空内存态，**并且从此不读盘、不落盘**（见上面「存档」那一段 ——
        /// 自检绝不能改写开发机上的玩家存档，也不能被上一次的值污染）。
        /// 🆕 2026-10-18：`_wild` 一起清；`_loaded = true` 表示「已按出厂态处理、不必再读盘」。</summary>
        public static void ResetForTest()
        {
            _owned.Clear(); _lvl.Clear(); _wild.Clear();
            _stockResetBackupFailed = false;
            _persist = false;      // 本进程后续所有 `Save()` 变成空操作
            _loaded = true;        // 跳过 `EnsureLoaded()` 的读盘
        }

        /// <summary>🆕 会话447 自检专用（只给 `Editor/**`）：清内存 + 复位懒加载闩，**不改 `_persist`** —— 配合 `OverridePath` 指到隔离档时
        /// = 「重开进程后从盘上重读 `WarpforgeCardLevels.json`」。⛔ 生产不调；调用方必须先设 `OverridePath`（否则会读开发机真档）。</summary>
        public static void ReloadFromDiskForTest()
        {
            _owned.Clear(); _lvl.Clear(); _wild.Clear();
            _stockResetBackupFailed = false;
            _loaded = false;
        }

        /// <summary>🆕 **2026-10-24**：自检用 —— 把某一档通配符库存**设成绝对值**
        /// （用来摆「0 张」那一档，验「没有万能卡 ⇒ **不许播特效**」，见 `Editor/CollectionScene.cs`）。
        /// <para>与 <see cref="ResetForTest"/> 同一族（那个管清零 / 关落盘，本方法管摆单档）；
        /// ⚠️ 只有 `Editor/**` 的自检该调它 —— ⛔ 别在运行时路径里拿它当「发卡 / 发通配符」的发放源
        /// （通配符的发放源在原版是服务端，我们这边如实标注为「初始 99/档」）。</para>
        /// <para>不落盘（`Save()` 不在这里调）：自检里 `_persist` 已是 false；就算不是，摆库存也不该改玩家存档。</para></summary>
        public static void SetWildcardsForTest(string rarity, int n)
        {
            _wild[(rarity ?? "").ToLowerInvariant()] = Mathf.Max(0, n);
        }

        // ============================================================ 🆕 2026-10-26（批次 4 · F7）
        // 一、**升级 XP 奖励**那一维（`CardTierConfig.XPReward` 的数据源）
        // 二、**通配符的第二个维度**（`army`）+ 原版 `CheckForCardCrafting` 的兜底与 `CanCraft()` 闸
        // 三、**合成异画**（原版 `CardServices.CraftAlternateArt`）
        //
        // ⚠️ 全部追加在类尾（`CLAUDE.md` §三「新成员追加到类尾」）—— 类中段的既有行号照旧只被
        //    上面那两条 `internal` 改动之外的东西影响；漂移数以 `check_ledger_points.py` 实测为准（报告 §末）。

        /// <summary>升到第 i 级给多少**玩家收藏 XP**（下标 = 等级，1 基；`MaxLevel = 4`）。
        /// = 原版 `CardTierConfig.CardTierInfo.xpReward` 那一维的数据源（`CardTierConfig.cs:31` /
        /// `判据/CardTierConfig_服务端数据_取证_第3轮.md` §一）。
        /// <para>🔶 自己设计（非原版）：升级 XP 奖励表 · 原版在远端 CardTierConfig，本机四条取证全负 ·
        /// 用户 2026-09-22（升级表）+ 2026-10-26（4 个标量）两次裁定自拟</para>
        /// <para>**为什么是这组数（梯度与另三条自洽，不是随手填的）**：</para>
        /// <list type="number">
        /// <item>**同序**：与 `NeedCopies` `{0,0,2,5,9}` / `NeedGold` `{0,0,500,1000,2000}` /
        ///   `Points` `{0,0,100,250,500}` 一样，**下标 1 全是 0**（Tier1 = 新卡出厂档，没有「升到 1 级」这回事）
        ///   ⇒ 新号总 XP 仍是 0、玩家等级仍是 1（与原版「新号 1 级」一致，不是缺陷）。</item>
        /// <item>**量级 = `Points` 的约 1/20**（5↔100 · 12↔250 · 30↔500）：锻造点是一次性货币，
        ///   收藏 XP 是累计进等级曲线的量（`Shell/CardTierConfig.cs` 的曲线每级 35–100 XP），
        ///   两者不该同量级 —— 取 1/20 之后「升满一张卡」= **47 XP**，约等于曲线上一级的 0.5–1.3 倍
        ///   （1→2 级 35 · 20 级 50），即**升满几张卡看得见升级、又不会一次跳很多级**。</item>
        /// <item>**上限保护留足余量**：1,127 张卡**全部**升满 = `1127 × 47 = 52,969` XP
        ///   ⇒ 按自拟曲线约 500 级，**远离** `GetLevelForXP` 那条 `num &gt; 9999` 的告警上界
        ///   （判据 → `Shell/CardTierConfig.cs` 的 `GetLevelForXP`）。</item>
        /// </list>
        /// <para>⚠️ 将来远端真配置出现（或用户另定），**只改这一个数组**，`CardTierConfig` 那边不用动。</para></summary>
        public static readonly int[] XpAward = { 0, 0, 5, 12, 30 };

        // ------------------------------------------------------------ 二、通配符：(army, rarity) 两个维度
        //
        // 🔴 判据（唯一正本）= `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/CardServices.cs:548-650`
        //   （`CheckForCardCrafting`，逐句）+ `d:/2/tools/decomp_full/CardServices__CheckForCardCrafting.c`
        //   （机器码复核，两支都在：精确命中 ⇒ 读数量 `return 0 < count`；没命中 ⇒ 走 `AssetLocator`）：
        //   ① **精确匹配** = `w.cardArmy == ogCard.cardArmy && w.cardRarity == ogCard.Rarity`，且数量 > 0 ⇒ 可合成；
        //   ② **同阵营兜底** = 精确没命中时 `AssetLocator.GetAssets<Wildcard>()` +
        //      `FirstOrDefault(w => w.cardArmy == ogCard.cardArmy)`（**只看阵营、不看稀有度**）——
        //      把那张「定义」当 out 交出去（决定**面板建不建**），但方法**`return false`**（兜底**不让合成通过**）；
        //   ③ 真扣减那一步（`CardServices.CraftCard`，`CardServices.cs:651+`）**只有①**：没有兜底、也不重判 `CanCraft()`。
        //   ⇒ 我们这一侧：库存键从「只看稀有度」升成 **`army|rarity`**；旧的纯稀有度键保留为
        //     **「不分阵营」那一桶**（历史存档 + 既有调用点 + 自检的兼容面，见 `WildKey`）。
        //   🔴 **等价替换，如实标**：原版兜底找的是 **SO 定义**不是库存，而我们四档定义全都有
        //     （`WildcardIcons` / `WildcardRarities`）⇒「定义存在」这一层恒真。所以本文件把兜底落成
        //     **「同阵营别的稀有度桶里还有库存」** —— 同样是「找得出一张、但目标那桶不可用」的语义。

        /// <summary>库存键。`army` 为空 ⇒ **「不分阵营」那一桶**（2026-10-18 起的旧口径；历史存档里的键就是
        /// 纯稀有度串）。两个维度都按**小写**比（原版那是 `cardArmy` / `CardRarity` 两个枚举，我们这边是字符串）。</summary>
        public static string WildKey(string army, string rarity)
        {
            string r = (rarity ?? "").ToLowerInvariant();
            string a = (army ?? "").ToLowerInvariant();
            return a.Length == 0 ? r : a + "|" + r;
        }

        /// <summary>`(army, rarity)` 那一桶还有几张（**精确匹配**；原版谓词里的两个字段都在）。
        /// <para>⚠️ **这一档没有通配符定义 ⇒ 0**（原版：`AssetLocator` 里没有那张 SO ⇒ 背包里不可能有）。
        /// 判据的「有没有定义」只走 `CardDetailPopup.WildcardRarities`（四档，⛔ 别在这里再写一份 switch）。</para></summary>
        /// <param name="army">阵营（`CardDef.Faction`）；`null` / 空 = 「不分阵营」的兼容桶。</param>
        public static int Wildcards(string army, string rarity)
        {
            if (System.Array.IndexOf(CardDetailPopup.WildcardRarities, (rarity ?? "").ToLowerInvariant()) < 0) return 0;
            EnsureLoaded();
            int v;
            return _wild.TryGetValue(WildKey(army, rarity), out v) ? Mathf.Max(0, v) : WildcardsPerRarity;
        }

        /// <summary>扣 1 张 `(army, rarity)` 的通配符；不够返回 `false`（**不改任何数**）。
        /// 调用方必须判返回值（原版 = 服务端受理才发奖励）。
        /// <para>🆕 **2026-10-31（`B104_P3`）**：`Save()` 的返回值原来被丢掉 ⇒ **扣减没落盘也回 `true`**
        /// （玩家白扣一张：进程里少了、重启又回来了）。现在：真写失败 ⇒ **把这张退回去** + `LogError` + `false`。</para></summary>
        public static bool TrySpendWildcard(string army, string rarity)
        {
            int have = Wildcards(army, rarity);
            if (have <= 0) return false;
            string key = WildKey(army, rarity);
            int prev; bool hadKey = _wild.TryGetValue(key, out prev);   // 回滚用（缺键 = 用出厂值，回滚要删键）
            _wild[key] = have - 1;
            if (!Save())
            {
                if (hadKey) _wild[key] = prev; else _wild.Remove(key);
                Debug.LogError("[CardProgress] 扣通配符**没能落盘**（「" + (army ?? "?") + "/" + rarity
                             + "」）⇒ 这一张**已退回**、这次扣减不算数（⛔ 不白扣玩家的卡）");
                return false;
            }
            return true;
        }

        /// <summary>原版 `CheckForCardCrafting` 的 **out 参数**（= 找出来的那张通配符）。
        /// ⚠️ 只留四件事（找得到 / 能不能合成 / 哪一桶 / 剩几张）—— 原版那个 `Wildcard` 是 SO 引用，
        /// 我们这边没有 SO 层（图标走 `CardDetailPopup.WildcardIconFor(rarity)`）。</summary>
        public struct WildcardMatch
        {
            /// <summary>找没找到一张（原版 `out wildcard != null` ⇒ 决定**整块面板建不建**）。</summary>
            public bool Found;
            /// <summary>**能不能合成**（= 原版这个方法的返回值）。⚠️ 兜底命中时 `Found=true` 而这里是 `false`。</summary>
            public bool Craftable;
            /// <summary>命中那一桶的阵营（兜底时仍是同一阵营）。</summary>
            public string Army;
            /// <summary>命中那一桶的稀有度（兜底时是**别的**档）。</summary>
            public string Rarity;
            /// <summary>命中那一桶剩几张。</summary>
            public int Count;
            /// <summary>这一条是不是**同阵营兜底**（精确那桶 0 张 ⇒ 原版 `AssetLocator` 那条支的等价物）。</summary>
            public bool Fallback;
        }

        /// <summary>原版 `CardServices.CheckForCardCrafting(card, out wildcard)` 的等价物（判据全文见上面那一大段注释）。
        /// <para>⚠️ **它不含 `CanCraft()` 闸** —— 原版那道闸在同一个方法的第一句（`RawCardScript.CanCraft()`），
        /// 我们拆成 <see cref="CanCraftCard"/> 由调用方先判（`BuildCrafting` 两件都调）。</para></summary>
        public static WildcardMatch MatchWildcard(string army, string rarity)
        {
            var m = new WildcardMatch { Army = army, Rarity = (rarity ?? "").ToLowerInvariant() };
            m.Count = Wildcards(army, rarity);
            if (m.Count > 0)
            {
                m.Found = true;
                m.Craftable = true;
                return m;
            }
            // ---- 同阵营兜底（原版 `AssetLocator.GetAssets<Wildcard>()` 那支）----
            m.Found = true;          // 我们四档定义全有 ⇒「至少找得出一张」恒真
            m.Fallback = true;
            m.Count = 0;
            var others = CardDetailPopup.WildcardRarities;
            for (int i = 0; i < others.Length; i++)
            {
                if (string.Equals(others[i], m.Rarity, System.StringComparison.OrdinalIgnoreCase)) continue;
                int n = Wildcards(army, others[i]);
                if (n > 0) { m.Rarity = others[i]; m.Count = n; break; }
            }
            return m;
        }

        /// <summary>原版 `RawCardScript.CanCraft()`（`RawCardScript.cs:2081-2099`）= **两个 LiveOps 配置谓词的与**：
        /// ① `FeatureConfig.CanCraftItem(this)` = `card.expansionPack ∉ expansionsNotCrafting`（`FeatureConfig.cs:492-520`）；
        /// ② `CardsSpecialConfig.CanCraftCard(this)` = `card.uniqueId ∉ blacklistedCardsToCraft`（`CardsSpecialConfig.cs:213-247`）。
        /// <para>🔴 **本地取证（本笔现做）**：`assets_full`（247,612 个对象）全量搜 `expansionsNotCrafting` /
        /// `blacklistedCardsToCraft` = **0 命中**（对照组：同一遍搜 `cardArmy` 有命中、搜 `CardsSpecialConfig`
        /// 只命中 2 个 `MonoScript` 类名壳 ⇒ 不是「grep 坏了」）。两份配置都是远端 `IConfigData`，
        /// 与 `CardTierConfig` 同一族（→ `判据/CardTierConfig_服务端数据_取证_第3轮.md` §三 的四条取证口径）。</para>
        /// <para>⇒ **我们的等价 = 稀有度四档白名单**（`CardDetailPopup.Craftable`；`special` 那批不可合成
        /// 是用户 2026-09-27 的裁定）。**如实标为等价替换**：原版按「扩展包 / 卡 id 黑名单」判，我们按稀有度判；
        /// 将来远端配置到手，**只换本方法的体**，调用方不动。</para></summary>
        public static bool CanCraftCard(CardDef card)
        {
            return card != null && CardDetailPopup.Craftable(card.Rarity);
        }

        // ------------------------------------------------------------ 三、合成异画

        /// <summary>这张异画**解锁了没有** = 原版 `InventoryManager.HasItem(alternateArt)`
        /// （判据 = `CraftingPanel.ArtStyleChanged` 里的 `HasItem(alternateArtCard)` 那一跳）。
        /// <para>我们的正本 = `Inventories.AltArts`（`Shell/Inventory.cs` 的 `AlternateArtInventory`）。
        /// ⚠️ 与「收藏窗那张静态表 `CollectionWindow.AltArtCards`」**不是一件事**：
        /// 表 = 「世上存在哪些异画」，背包 = 「玩家手里有哪几张」（本项目按全解锁口径播种，
        /// 见 `Inventories.SeedAltArtsAllUnlocked`）。</para></summary>
        public static bool IsAltArtUnlocked(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            return Inventories.AltArts.Get(cardId) != null;
        }

        /// <summary>合成异画 = 原版 `CardServices.CraftAlternateArt`（`out_cpp2il_dev_ilspy/CardServices.cs:816+`
        /// · 机器码 `decomp_full/CardServices__CraftAlternateArt.c` 逐句）。原版四步：
        /// ① 按 `(army, rarity)` **精确**找 1 张通配符（**没有兜底**；找不到直接 return、连回调都不调）；
        /// ② `HasItem(alternateArt)` ⇒ `onError(0x32)`（**失败码 50 = 已拥有**）；
        /// ③ 云端受理 ⇒ `RewardService.Collect(result.Rewards)`（发奖励）；
        /// ④ `InventoryManager.Remove(wildcardItem, 1)`（扣 1 张）。
        /// <para>我们的等价：②⇒ 已解锁就**出声 + false**；①④⇒ 扣 1 张（`TrySpendWildcard` 失败则**什么都不发**）；
        /// ③⇒ 把这条 `AltArtUnlock` 加进 `Inventories.AltArts`（**发奖励**那一半）。
        /// ⚠️ **两处如实标**：(a) 异画背包今天**不落盘**（由全解锁播种、原版是服务器背包）⇒
        /// 扣掉的通配符**会**落盘（`Save()`）、解锁这一半不会；(b) `ClonedCardId` 本地查不到真值（留 null，
        /// 见 `AltArtUnlock.ClonedCardId`）。</para></summary>
        public static bool CraftAlternateArt(string cardId, string style, string army, string rarity)
        {
            if (string.IsNullOrEmpty(cardId))
            {
                Debug.LogWarning("[CardProgress] 合成异画**请求不发**：卡 id 为空");
                return false;
            }
            if (IsAltArtUnlocked(cardId))
            {
                // 原版 `onError(0x32)`：已拥有。⚠️ 本项目「全解锁」播种 ⇒ **正常路径到这里就停**
                // （机制在、但本机没有可合成的异画 —— 如实出声，⛔ 不假装成功）。
                Debug.Log("[CardProgress] 合成异画**不做**：「" + cardId + "」的异画已经在背包里"
                        + "（原版同一支 = `CraftAlternateArt` 的 `onError(0x32)` / 失败码 50）");
                return false;
            }
            if (!TrySpendWildcard(army, rarity))
            {
                Debug.LogWarning("[CardProgress] 合成异画**失败**：`" + (army ?? "?") + "/" + rarity
                               + "` 的通配符 0 张（原版同一支：`TryGetItem` 找不到 ⇒ 直接 return，不发奖励）"
                               + "**或**这次扣减没能落盘（2026-10-31 `B104_P3`：那种情况 `TrySpendWildcard` 会把那张退回、并自己 `LogError`）");
                return false;
            }
            Inventories.AltArts.Add(new AltArtUnlock { CardId = cardId, Style = style }, 1); Inventories.Wildcards.UpdateItemCollection();   // 🔴 2026-10-27（`B9_W63WC` 改动请求 1）：扣成功才发刷新信号（原版 `WildcardInventory.UpdateItemCollection` 里 `Signal.Raise` 的等价物）；不发 ⇒ 扫光只在自检里亮
            Debug.Log("[CardProgress] 合成异画：「" + cardId + "」（风格 " + style + "）已解锁；"
                    + "扣 1 张「" + (army ?? "?") + "/" + rarity + "」通配符（剩 "
                    + Wildcards(army, rarity) + "）—— 原版 `CardServices.CraftAlternateArt`");
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        //  🆕 2026-10-31（`B104_P3`）：写盘成败的两个口 + 扣减的补偿（追加在类尾）
        // ════════════════════════════════════════════════════════════════════════════════════

        /// <summary>本进程按不按设计落盘（`_persist` 的只读口，**不是** `_persist` 本身）。
        /// <para>🔴 用途 = 区分 <see cref="Save"/> 那两种「不成功」：`PersistOn == false` ⇒ 设计上的空操作（自检档）；
        /// `PersistOn == true` 而 `Save()` 回 `false` ⇒ **真写盘失败**。调用方⛔ 别把前者当失败。</para></summary>
        public static bool PersistOn { get { return _persist; } }

        /// <summary>自检专用：把「本进程落不落盘」拨回来（`ResetForTest()` 会把它拨成 `false` 且**没有恢复口**）。
        /// <para>⛔ 只给自检用 —— 拨成 `true` 的同时**必须**把 <see cref="OverridePath"/> 指到临时/非法位置，
        /// 否则下一次 `Save()` 会写进开发机上的玩家存档。</para></summary>
        public static void SetPersistForTest(bool on) { _persist = on; }

        /// <summary>自检用的**存档路径改写口**（`null` / 空 ⇒ 用 `persistentDataPath` 下的默认位）。
        /// <para>存在理由：本类原来**没有**任何办法制造一次「写盘失败」，而本波要验的正是那条失败支。
        /// 自检把它指到一个**非法路径**（含 `\0` / 非法字符）⇒ `File.WriteAllText` 抛 ⇒ `Save()` 回 `false`。
        /// ⚠️ `_persist == false` 时 `Save()` 是空操作（恒 `true`），与路径无关。⛔ 生产路径不设它。</para></summary>
        public static string OverridePath;

        /// <summary>把 <see cref="TrySpendWildcard(string,string)"/> 扣掉的那一张**退回**。
        /// <para>唯一用户 = `CardDetailPopup.DoCraft` 的补偿支：扣减落了盘、但紧随其后的「拥有数 +1」没落盘
        /// ⇒ 不退回就是**白扣玩家一张**。⛔ 别在别处调用（正常路径没有「撤销领取」）。</para>
        /// <returns>退回之后有没有落盘（`false` = 连退回也写不下去，盘上仍是被扣过的值 —— 已出声）。</returns></summary>
        public static bool RefundWildcard(string army, string rarity)
        {
            int have = Wildcards(army, rarity);
            _wild[WildKey(army, rarity)] = have + 1;
            bool ok = Save();
            if (!ok) Debug.LogError("[CardProgress] 通配符**退回失败**（「" + (army ?? "?") + "/" + rarity
                                  + "」）⇒ 盘上仍是被扣过的值（内存已退）");
            return ok;
        }
    }

    /// <summary>`CardDetailPopup : GameWindow` —— 点一张卡开的那扇详情窗（原版菜单版 `CardDisplayWindow`）。</summary>
    public partial class CardDetailPopup : GameWindow
    {
        // 层：**高于收藏窗那一整片**（它最高到 `CollectionWindow.QFltHit = 3043`）；
        //    低于 `Deck info Popup`(3120+) / `Deck Selection Popup`(3125+) / `PromptPopup`(3140+)
        //    —— 提示窗要能压在**所有**窗之上。
        //
        // 🔴 **2026-09-28 重排（原来画错了）**：原来是 `QCd = 3110` 而卡格在 `3009–3017`
        //    ⇒ **遮罩画在卡格【之上】⇒ 整叠卡被压暗了一半**（拿实拍量出来的：前台卡名峰值
        //    只有 131/255，而原版同一处是 232/255 —— 131 正好 = 白 ×(1−0.773) 在**线性空间**下
        //    编码回 sRGB；判据全文 → 正本 §十·5）。
        //    原版那棵树的**兄弟序**是 `Menu Dark Background`(0) → … → `Card Display`
        //    ⇒ **遮罩在最底下**。现在三段分明：
        //    **遮罩 3105 < 计数条底板/文字图标 3106–3107 < 卡格 3108–3112 < 本窗的钮/字/面板 3115+**，整段仍在收藏窗与卡组编辑之上。
        //    （计数条两档与会话474 把卡格基数 3106→3108 的订正见下面 `QCounterBg/QCounterInk` 那一段。）
        // ✅ **2026-10-11（A252）可见性收窄**：这两行原是 2026-10-04（A47 接线批）**整行**放宽成 `public` 的；
        //   本件只留**本窗之外真被引用**的那一个 —— `QCdHit`（`Editor/CollectionScene.cs` 的卡片详情自检）。
        //   量法（可复跑）：脚本扫全工程 **301** 个 `.cs` 的限定名 `CardDetailPopup.<常量>`、**剔注释**、
        //   剔本文件；另核过两件会「看着对、其实编不过」的事：① 同文件里的另一个类 `CardProgress` **不**用它们；
        //   ② **没有任何类从本窗派生**（`class X : CardDetailPopup` 全 0）—— 所以「回 `const`」是安全的。
        const int QShade = 3105;            // 3105 整屏遮罩（`Menu Dark Background`）
        // 🆕 **2026-12-29（会话474 · 用户报「大图下面的卡牌数量挡住了稀有度宝石 / 后面的卡牌图标在底板下一层」）**：
        //   原版窗口根兄弟序 `Menu Dark Background(0) → Card Options Panel(1) → Card Display(2) → …`（正本 §三 第 77 行）
        //   ⇒ `Card Counter` 直挂 `Card Options Panel`、**整组画在 `Card Display` 之下**：宝石盖在红条上面完整可见，
        //   计数文字/卡牌小图标位于卡体下方的空白区照样露着。旧档把计数条放在 `QCdRow/QCdText`(3116/3117) = 卡格**之上**
        //   ⇒ 红底盖住宝石下半截；小图标又与底板同为 3116 ⇒ 同队列同平面谁盖谁不定，实拍里发暗像在底板后面。
        //   现改：**遮罩 3105 < 计数底板 3106 < 计数文字/图标 3107 < 卡格 3108..3112（5 格）< 面板/钮/字 3115+**。
        //   ⛔ 计数条的几何/字体/字符串/分支一律不动（那些已对齐原版 prefab），这里只改渲染队列。
        const int QCounterBg = 3106;        // 3106 计数条底板 `Card Counter/…/Background`
        const int QCounterInk = 3107;       // 3107 计数条数字 / 斜杠 / 副本数 / `Duplicate image` 小卡图标（必须严格高于底板）
        const int QCardStack = 3108;        // 3108 卡格那一叠（`Card Display`；5 格 = 3108..3112，仍 < `QCd` 3115）
        const int QCd = 3115;               // 3115 本窗的钮 / 字 / 面板
        const int QCdRow = 3116;
        const int QCdText = 3117;
        public const int QCdHit = 3118;     // ✅ 留 `public`：`Editor/CollectionScene.cs` 的自检引用（1 处）
        // 🆕 **2026-10-12（A1699）`QCdIcon = 3119`**：只给**异画那两颗圆钮的箭头**用。
        //   为什么要单开一档：那两颗钮是**三层同心**（圆底盘 74.39² / 黄底 56.86×58.13 / 箭头同框），
        //   而本工程**透明件同渲染队列时「谁盖谁」不可控**（按到相机的 3D 距离排，见 `CLAUDE.md` §三
        //   与 `资料/已知的坑.md`）⇒ 三层必须**各占一个递增的队列**。
        //   同族的现成先例 = 收藏窗那两颗圆钮（`CollectionWindow.BuildStyleArrow`：圆底 `QPagePanel`
        //   < 黄底 `QPageRow` < 箭头 `QPageOverlay`，注释里记着「同队列会把箭头盖掉、而矩形断言全绿」）。
        //   ⚠️ 它**高于命中区那一档**（3118）是**有意的**：命中区那颗 quad 是 `alpha = 0` 的透明件
        //   （见本文件的 `Hit(...)`），画面的次序与它无关；`PointerLayer` 只按「注册成命中区的那些 quad」
        //   挑，所以下面那颗 `ArrowHit` 照样被点得到。
        const int QCdIcon = 3119;

        // ---- 几何（**两处摆放共用一份** → `CardWinBox`；本文件只留别名，值不再各写一套）----
        public static readonly Color ShadeColor = CardWinBox.ShadeColor;
        public const float CardL = CardWinBox.CardL, CardT = CardWinBox.CardT;
        public const float CardR = CardWinBox.CardR, CardB = CardWinBox.CardB;   // `Card Display` 752×868
        public const float LowerT = CardWinBox.LowerT, LowerB = CardWinBox.LowerB;
        public const float LowerL = CardWinBox.LowerL, LowerR = CardWinBox.LowerR;
        public const float LoreBgT = CardWinBox.LoreBgT, LoreBgB = CardWinBox.LoreBgB;
        public const float LoreL = CardWinBox.LoreL, LoreT = CardWinBox.LoreT;
        public const float LoreR = CardWinBox.LoreR, LoreB = CardWinBox.LoreB, LorePx = CardWinBox.LorePx;
        /// <summary>两个圆钮各 **88.655²**（`pivot` 在 LowerSection 内水平两端 ±734.33）。</summary>
        public const float BtnS = CardWinBox.BtnS;
        public const float VoiceCx = CardWinBox.VoiceCx, EyeCx = CardWinBox.EyeCx, BtnCy = CardWinBox.BtnCy;
        /// <summary>`Panel`（VLG align4）与三块面板的 y（**布局组跑之前的模板位按 ±1px 抄**，正本 §二）。</summary>
        public const float PanL = 1294f, PanR = 1744f, PanT = 146.37f, PanB = 903.35f;
        public const float CraftT = 146.71f, CraftB = 410.44f;
        public const float UpgT = 411.12f, UpgB = 672.74f;
        public const float AltT = 673.42f, AltB = 903.01f;
        /// <summary>🆕 **2026-10-18（用户拍板）**：右栏三块面板之间的**统一间距**（设计 px）。
        ///
        /// <para>用户原话：「**创建副本和升级那两个方框，应该保持一定的距离。对于有异画的战将那里
        /// 有三个方框，它们的距离也要保持好。**」⇒ 三块**两两同距**，顺序/高度都不动。</para>
        ///
        /// <para>**判据来源（两路都量过，取哪一路写在下面）**：
        /// ① **参考图**（`C:/Users/qjh36/Desktop/warpforge参考图/点击卡片查看详情的参考.png`，1577×887，
        ///    设计 1920×1080 ⇒ 系数 1920/1577 = **1.2175**）—— 逐行扫「面板色」得到**可见边框**：
        ///    上面那块 `y 186..382` 图像 px、下面那块 `y 469..678` ⇒ 可见空隙 **87 图像 px ≈ 106 设计 px**
        ///    （≈ 面板高的 0.43 倍；两块可见高 196/210 图像 px = 239/256 设计 px）。
        /// ② **prefab 三组 rect**（`Crafting Panel 146.71..410.44` · `Upgrade 411.12..672.74` ·
        ///    `Alternate Art 673.42..903.01`）—— 两两只差 **0.68 px** ⇒ 那三组是**外框（含阴影/边饰）**，
        ///    可见框在外框之内、彼此**贴着**（就是用户看到的「两个方框黏在一起」）。
        /// 🔴 **为什么不直接取 106**：用户同一条要求里还有「**高度不变**」，三个高度和 = **754.94**，
        ///    再塞两条 106 ⇒ 第三块底部 = 146.71 + 754.94 + 212 = **1113.65 > 1080**（出血到屏幕外）。
        /// ⚠️ **本值 40 是折中（如实标注，⛔ 不冒充原版）**：第三块底部 = **983.01**，
        ///    离屏顶 146.71 · 离屏底 **97**（上下留白接近）；两两间距都是 **40.68**（= 40 + 原来那 0.68 外框差）。
        ///    真要做到参考图那一档，得先允许压面板高度（那是另一条用户口径，⛔ 本笔不擅自改）。</para></summary>
        public const float PanelGap = 40f;

        // ============================================================ 🆕 2026-12-29（会话473 · 用户报「大图里一系列东西的位置是否符合原版」）
        // 运行中的原版离线客户端实测（`_tmp_view/s473_main/shots/orig_03/orig_05/orig_07`，1600×900 → ×1.2 = 设计 px）：
        // 上面 `CraftT/CraftB/UpgT/UpgB` 是 prefab **模板位**（场景关着窗时的序列化矩形）；原版真正打开这扇窗时，
        // 运行期布局把右栏两块面板放得**更靠下、更高矮一些**（原版三张稳态截图里右栏像素完全一致，不是入场动画中途）。
        // 实测边框/图标/按钮/文字的可见像素 ↘ 设计 px：
        //   · Crafting Panel：金边上沿 y≈178px(213.6) · 下沿≈372px(446.4) → 以模板中心为轴下移 **57**、可见高约 256（模板 263.73）；
        //   · Upgrade Panel ：金边上沿 y≈494px(592.8) · 下沿≈686px(823.2) · 书本图标中心 515px · 按钮带 y≈582..630px
        //     → 相对模板总位移 **+172**（旧码 `PanelGap=40` 只是 40，偏上 132 设计 px ≈ 110 屏幕 px），可见高约 253（模板 261.62）。
        // 旧版 `PanelGap=40` 的注释自己写着「本值 40 是折中（如实标注，⛔ 不冒充原版）」—— 现按运行原版实测替换这两块的位置。
        // `PanelGap` 仍只给异画面板（原版截图里 Uriel 没有异画、第三块不出现，**无实测依据，保持原状不动**）。
        public const float CraftRuntimeDy = 57f, CraftRuntimeH = 256f;
        public const float UpgradeRuntimeDy = 172f, UpgradeRuntimeH = 253f;
        /// <summary>原版运行中「降级 / 升级」两颗钮的实测矩形（设计 px）：宽 181.8 · 间隙 9.4 · 关于面板中心 x=1519 对称；
        /// 垂直 696.96..758.51（= 旧模板带 524.96.. + 总位移 172）。屏幕上实测金/灰框 x1112..1261 与 1271..1419、y582..630。</summary>
        public const float UpgBtnW = 181.8f, UpgBtnGap = 9.4f, UpgBtnT = 524.96f, UpgBtnB = 586.51f;
        /// <summary>创建副本面板里 TMP 文字相对面板模板的额外下移（设计 px）：原版运行截图的字形与我们的 Label 逐字对齐后
        /// 标题/说明两颗都比面板几何多下移 4.5 屏幕 px（≈5.4 设计）—— 是 TMP 原生基线与本仓 Label 近似的差，不是本地化行数。</summary>
        public const float CraftTextInkDy = 5.4f;
        /// <summary>降级/升级两颗钮的中文标签：原版字墨中心比钮框中心低约 1.6 屏幕 px；D4 Label 在 36px 时反而高约 2.5px
        /// ⇒ 40px 后把文字框相对钮 rect 下移 4.8 设计 px（≈4 屏幕 px）对齐原版实拍 y595..621。</summary>
        public const float UpgLabelInkDy = 4.8f;
        /// <summary>🆕 **2026-10-12（A1699）异画面板那两颗换画圆钮**（`Select Art Button Left/Right`）。
        ///
        /// <para>🔴 **尺寸与位置取自【运行时实况 dump】**（`资料/原版实拍/menu_forge_1016/runtime_ui_dump_menu_forge.tsv:154,157`）——
        /// 场景 JSON 那条路**量不到**：`Alternate Art Panel` 整条父链的 `m_LocalScale = 0,0`
        /// （动画/隐藏态，`工具/menu_rect.py` 实测全零，正本 §六·3 也记了这一条）
        /// ⇒ 照铁律 4「**实况与解包字段冲突时以实况为准**」。
        /// 实读（`pos` 列 = `m_AnchoredPosition`，锚点/pivot 都是 `(0.5,0.5)` ⇒ 相对**面板中心**）：
        /// `Right` = `(171.9, 65.0)` · `Left` = **`(−177.1, 65.0)`** · 两者 `m_SizeDelta` 都是 `(74.4, 75.6)`。
        /// ⚠️ **那两个 x 不对称**（−177.1 / +171.9，差 4.2px）—— **原版就是这样，别「顺手对称化」**。
        /// 子件 `Background` / `Icon` 是 **stretch 锚点**（`(0.114,0.124)-(0.873,0.888)` + `sd (0.4,0.4)`、
        /// `pos (−0.1, 0.3)` ≈ 居中）⇒ 解出来 **56.86×58.13**，与收藏窗那两颗圆钮的
        /// `CollectionWindow.StyleArrowIconW/H = 56.86 / 58.13` **同值**（同一件预制体）。
        /// 贴图三层（实读同两行）：根节点自己 = `UI_Button_Round_background`
        /// （Simple + `preserveAspect`、sprite 237² ⇒ `PA=1` 内接画 74.39²）·
        /// 子件 `Background` = `40k_general_bt_yellow` · 子件 `Icon` = `40k_general_bt_arrow`。</para></summary>
        public const float AltBtnW = 74.39f, AltBtnH = 75.61f;
        public const float AltArrowW = 56.86f, AltArrowH = 58.13f;
        /// <summary>两颗钮的**中心**（屏 px；由本窗自己的 `Panel` 矩形 + 上面那两个原版 offset 解出）。
        /// 换算只有这一处 —— 下面的 `BuildAltArrow` 与将来任何断言都读它。</summary>
        public const float AltBtnCxL = (PanL + PanR) * 0.5f - 177.1f;   // 1341.9
        public const float AltBtnCxR = (PanL + PanR) * 0.5f + 171.9f;   // 1690.9
        public const float AltBtnCy = (AltT + AltB) * 0.5f - 65.0f;     // 723.215
        /// <summary>🆕 **2026-10-14（账 `A1837`）**：`Alternate Art Panel` 的 **`Current Style`** 那一格 ——
        /// 原版喂的是**图**（`AlternateArtPanel` 的 `+0x30 styleImageContainer`，一颗 `private Image`），
        /// 我们原来印的是**文字**「风格名 (N/M)」（**我们挑的** → `资料/普查产出_第二十三会话/YI_恢复两块面板与异画钮.md` §七·3）。
        ///
        /// <para>**矩形判据（三路互证，全部 2026-10-14 现读；全文 → `资料/普查产出_第二十九会话/A1837_风格格换图.md` §一）**：
        /// ① **场景资产** `bundle_scenes_scenes_mainmenuwarpforge/RectTransform/RectTransform_1309.json` ——
        ///    经「`AlternateArtPanel` 的 `styleImageContainer` PPtr `2237` → `GameObject/Current Style.json` 的
        ///    `m_Component=[1309,1039,2237]` → `RectTransform_1309.m_Father=1284`（= `Alternate Art Panel`）」
        ///    这一条链闭合对上：`anchor (0.5,0.5)` · **`aPos (0, −26.8)`** · **`sd (406.022, 101.505)`** ·
        ///    `pivot (0.5,0.5)` · `m_Children` 空；
        /// ② 🔴 **运行时实况 dump**（铁律 4 的第一手）`资料/原版实拍/menu_forge_1016/runtime_ui_dump_menu_forge.tsv:151`：
        ///    `…/Panel/Alternate Art Panel ▸ Current Style ▸ pos 0.0,−26.8 ▸ rect 406.0,101.5 ▸ IMG`；
        /// ③ **树 dump** `资料/说明书/04_界面UI/主菜单全树.md:157` 的 `Current Style [356,1304 406x102]`
        ///    （那份 dump 以**屏心为原点** ⇒ `x_abs = x + 960` · `y_顶向下 = y − 540`；本笔在 7 个节点上验过）。
        /// ⇒ 屏（1920×1080 · **左上原点 · y 向下**）：**x 1315.989 → 1722.011 · y 764.264 → 865.769**。</para>
        /// <para>**图档照原版**：`m_Type = 0 (Simple)` · **`m_PreserveAspect = 0`**（`MonoBehaviour_2237.json` 实读
        /// —— ⛔ **别按习惯开 PA**：这一格是**固定矩形画**；`A1808` §三·2 当时记的「PA 值没查」本笔销掉）。
        /// ⚠️ 框比 `4.00002` ≈ 图比 `4.0` ⇒ 开不开 PA 画出来**逐位相同**，但**原版值就是不收边**，别写成 `true`。</para>
        /// <para>📌 它与那颗价签（`Buy Original Card Button`）**中心逐位相同**（都是 `(1519, 815.017)`）——
        /// 不是巧合：原版这两件**互斥**（见 `BuildAltArt` 里 `canBuyOriginal` 那一段）。</para></summary>
        public const float AltStyleImgL = 1315.99f, AltStyleImgT = 764.26f,
                           AltStyleImgR = 1722.01f, AltStyleImgB = 865.77f;
        /// <summary>`Card Counter` 825.07,829.81→1094.93,909.19；`Duplicate Counter` 底 840,834.21→1080,904.79。</summary>
        public const float CcBgL = 840f, CcBgT = 834.21f, CcBgR = 1080f, CcBgB = 904.79f;
        public const float CcX1L = 869.41f, CcX1R = 942.69f, CcY1 = 846.61f, CcY2 = 917.19f, CcX1Px = 52.6f;
        public const float CcSlL = 942.69f, CcSlR = 970.71f, CcSlPx = 57f;
        public const float CcX2L = 970.71f, CcX2R = 1014.80f, CcX2T = 856.90f, CcX2B = 906.90f;
        public const float CcImL = 1014.80f, CcImR = 1056.74f, CcImT = 853f, CcImB = 903f;
        /// <summary>🔴 **2026-10-13（A404）**：三颗计数 TMP 的**自适应容器宽** = 原版那一颗的 `m_SizeDelta.x`
        /// （TMP 的折行/自适应容器就是这个 `sizeDelta`；判据 → `资料/阶段二_卡片详情窗_原版规格.md:90-92` 的 `sd`）。
        /// ⚠️ **「容器 = `m_SizeDelta.x`」只对【点锚点】的件成立** —— TMP 真读的是**解析后的 `rect.width`**
        /// （`ComputeMarginSize`），stretch 的件（anchors `(0,0)-(1,1)`、`sd = 0`）容器 = **父宽**。
        /// 本颗（`Duplicate Counter` 那三件）都是点锚点 ⇒ 这两个数同值；⚠️ `Single Counter` 那颗**不是**（见 `CcSgWrapX`）。
        /// ⚠️ 与上面那三个 rect **不是同一个数**：rect 由 `CcX1L/R` 等给出（原版坐标只抄到 0.01 ⇒ 宽 73.28），
        /// 而原版 `sd.x` 是 **73.283**（差 0.003px）—— 这里取**原版 `sd`**（喂 TMP 容器的是它，不是画 rect 那个）。</summary>
        public const float CcWrapX1 = 73.283f, CcWrapSl = 28.02f, CcWrapX2 = 44.09f;
        /// <summary>🔴 **2026-10-13（A574）**：三颗计数 TMP 的 **`m_fontSizeBase`**（= 自适应二分的起点；
        /// 与 `autoMinPx` / `wrapPx` **同量纲** = 画布 px）。逐颗现读原版 MB：
        /// `Counter` **36.0**（pid `1892`）· `Slash` **36.0**（pid `1848`）· `Duplicates text` **35.0**（pid `1823`）
        /// （`d:/2/新解包资源/assets_full/bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/`）。
        /// ⚠️ **三颗不是同一个数**（36 / 36 / 35）—— 铁律 5·c：别拿一个顶其余的。
        /// ⛔ 不传（= 原来那样）⇒ base 落到「调用方那一档」的标称字号（52.6 / 57 / 52.6）；
        /// 它**只影响二分起点**、渲染差 ≤ 0.05 fontSize 单位（`TextMeshPro.cs:2148-2149` 起手 `Clamp(base,min,max)`），
        /// **但确实不是 0**，且原版值现成 —— `Label.SetAutoFitBox` 的 `basePx` 参数就是为它加的（A305 ①）。</summary>
        public const float CcBaseX1 = 36f, CcBaseSl = 36f, CcBaseX2 = 35f;
        /// <summary>🔴 **2026-10-13（A691）**：`spares == 0` 那一支走的**另一棵树** ——
        /// `Card Counter/Single Counter`（**170×50**，`m_AnchoredPosition = (0,0)` ⇒ **居中**在 `Card Counter` 里）。
        /// 判据 = **本笔现读原版 prefab**（`bundle_scenes_scenes_mainmenuwarpforge`）：
        /// `RectTransform_1531`（GO `Single Counter`，`m_IsActive = **False**` = 出厂关着）·
        /// anchors `(0.5,0.5)-(0.5,0.5)` · pos `(0,0)` · **`m_SizeDelta = (170, 50)`** · pivot `(0.5,0.5)` · scale 1 · rot 0；
        /// 父链 = `RectTransform_1596`（`Card Counter`，`m_SizeDelta = (269.857, 79.37)`、pos `(0,−329.5)`）。
        /// ⇒ 绝对矩形 `875, 844.50 → 1045, 894.50`（`UguiRect.Child` 复算；与正本 §三 末行同值）。
        /// ⚠️ **它和 `CcBgL/T/R/B` 那一套（=`Duplicate Counter`，240×70.586）不是同一棵树** ——
        /// 本笔之前我们只把 `Duplicate Counter` **改了个名**，几何/字号/结构全部沿用 ⇒ 两棵树被当成一棵。</summary>
        public const float CcSgL = 875f, CcSgT = 844.5f, CcSgR = 1045f, CcSgB = 894.5f;
        /// <summary>🔴 **2026-10-13（A691）**：`Single Counter/Counter` 那颗 TMP 的**逐字段原版值**
        /// （本笔现读 MB `pid 1893` ← `CardCounterDisplay.singleCardCounter`，其 GO = `Counter_227` → `RectTransform_1151`）：
        /// `m_fontSize = **35.0**` · `m_fontSizeMin = **25.0**` · `m_fontSizeMax = **35.0**` · `m_fontSizeBase = **36.0**` ·
        /// `m_enableAutoSizing = 1` · `m_HorizontalAlignment = **2**(Center)` · `m_TextWrappingMode = **0**` · `m_text = "x2"`。
        /// ⚠️ `CcSgWrapX` = **容器宽**：那颗 TMP 的 RT（`1151`）是 **stretch**（anchors `(0,0)-(1,1)`、`sd (0,0)`）
        /// ⇒ 它的 TMP 容器 = **解析后的 170**、⛔ **不是 `m_SizeDelta.x = 0`**
        /// （同族提醒见 `CcWrapX1` 的注释：那一族的 `sd.x` 才是容器宽 —— **两支的读法不同，别互相套**）。
        /// ⚠️ **三颗 `Duplicate Counter` 的值一个都不能套过来**（35 ≠ 52.6 · 25 ≠ 18 · 容器 170 ≠ 73.283/44.09）。</summary>
        public const float CcSgPx = 35f, CcSgMin = 25f, CcSgMax = 35f, CcSgBase = 36f, CcSgWrapX = 170f;
        /// <summary>通配符条：`Segment` 0,71→1920,156 · 底 1550,91.5→1870,135.5 · 四组 30×44 图标 + 41×44 数字。</summary>
        public const float WcBgL = 1550f, WcBgT = 91.5f, WcBgR = 1870f, WcBgB = 135.5f;
        public const float WcStep = 75f, WcX0 = 1565f;
        /// <summary>数字格的标称字号 —— 原版 `m_fontSize = 32.6`。🔴 **2026-10-17（`A1229`）收口**：
        /// 值只在 `DeckRuntime.WcCountFontPx` 一处，本窗 / 收藏窗 / 卡组编辑窗三处都引用它。</summary>
        public const float WcPx = DeckRuntime.WcCountFontPx;

        static readonly Vector4 RedBorder = new Vector4(42f, 363f, 655f, 81f);
        const float RedTexW = 1100f, RedTexH = 701f;
        const float BtnTexW = 410f, BtnTexH = 124f;

        /// <summary>正在展示的卡（`CardData` 是 struct ⇒ 另用一个 bool 判「有没有」）。</summary>
        public CardDef Card;
        public bool HasCard;

        // ============================================================ 卡片那一叠（1 主卡 + 8 相关卡）
        //
        // 🔴 **扇形位姿 / 分层 / 着色那三组数，判据只此一份 = `Core/CardFan.cs`**（2026-09-28 收口）。
        //    为什么：**原版是同一个脚本 `CardDisplayWindow`、两处摆放**（菜单版 = 本窗，
        //    战斗版 = `Battle/CardDisplayWindow.cs`），两组数两边都要用 ⇒ 写两份迟早不一致。
        //    真值来源（原版那条 legacy clip `Card Display Open`）、槽 5–8 的外推规则、
        //    分层为什么要「每格一个队列」、相关卡为什么要压暗到 0.65 —— **全在那个文件的注释里**。
        //    ⚠️ 顺带订正一处：本文件 2026-09-27 记的槽 3 转角 **12.648°** 是错的，clip 原文复算是 **12.750°**。

        /// <summary>卡位个数：**1 主卡 + 4 相关卡 = 5**（原版 `cardUIs[0..4]` / `relatedCard1..4`）。🔴 2026-11-02（`B117-27`）：原跟 `CardFan.Slots` 建 9 格，现按原版改 5；外推那 4 组数仍留在 `CardFan` 表里供 `B107_R3c_Assert` 核，窗口不再用。</summary>
        public const int Slots = CardFan.OriginalSlots;
        /// <summary>换位动画时长 —— 原版 `CardDisplayWindow.relatedCardSwapTime`（字段 `+0xC0`）。</summary>
        public const float SwapTime = CardFan.SwapTime;
        /// <summary>槽名（照原版命名：**前台那张不带后缀**，其余 `CardUI (1..8)`）。</summary>
        public static string SlotName(int i) { return CardFan.SlotName(i); }
        /// <summary>命中区所在的 z 阶梯（**只给命中区用** —— 它是 alpha=0 的透明件，不影响画面；
        /// `PointerLayer` 同队列时**取 z 小的那个**，所以前台那张要最小）。</summary>
        const float HitZStep = 0.08f;

        // 🔴 **「把整格卡搬到同一个队列」那段（含「为什么必须走 `.material`」那个坑）已收口到
        //    `CardFan.SetCardQueue`** —— 两扇窗共用一份。卡格的队列基数见 `QCardStack`（本窗）。

        /// <summary>每个位姿槽上的卡（下标 = **位姿槽**，0 = 前台位）。</summary>
        public readonly CardView[] SlotViews = new CardView[Slots];
        readonly CardDef[] _slotDefs = new CardDef[Slots];
        bool _swapping;
        /// <summary>换位代次：每发起一次换位 +1。`FinishSwap` 只认自己那一次的代次（晚到的旧 `OnComplete` / 重复回调空转 —— 幂等，见 `SwapToFront`）。</summary>
        int _swapSeq;

        /// <summary>位姿槽上有几张卡（= 1 + 相关卡数，最多 `Slots`）。</summary>
        public int SlotCount { get; private set; }
        /// <summary>**前台那张**（永远是位姿槽 0）。🔴 2026-12-29（会话473）：槽位记账在换位**点击那一拍同步**对调（照原版 `ChangeCardPosition.c` 在同一次同步调用里换 sibling / 前台）⇒ `FrontDef` 从换位第一帧起就是被点的那张；lore / 按钮的刷新仍在补间完成时（原版 `CardSwapFinished`）。</summary>
        public CardDef FrontDef { get { return _slotDefs[0]; } }
        /// <summary>换位动画在播没有（= 原版那个 `swappingCards` 闸）。</summary>
        public bool IsSwapping { get { return _swapping; } }
        /// <summary>位姿槽 `i` 上的那张卡（越界返回 null）。</summary>
        public CardView SlotView(int i) { return (i >= 0 && i < Slots) ? SlotViews[i] : null; }
        /// <summary>位姿槽 `i` 上那张卡的卡表项（越界返回 null）。</summary>
        public CardDef SlotDef(int i) { return (i >= 0 && i < Slots) ? _slotDefs[i] : null; }
        public int SlotIndexOf(string cardId)
        {
            for (int i = 0; i < Slots; i++) if (_slotDefs[i] != null && _slotDefs[i].Id == cardId) return i;
            return -1;
        }

        /// <summary>效果文字条（`LowerSection/FlavourTextBG` + `LoreText`）现在露着没有（原版 `Show Card Text` 切它）。</summary>
        public bool LoreVisible = true;
        /// <summary>前台那张的官方风味文本（没有 = null ⇒ 整块不亮；🆕 2026-10-17 `A1802`）。自检/上层读它。</summary>
        public string ShownLore { get { return _loreText; } }
        /// <summary>下缘那两颗钮的**整组节点**（图 + 命中区一起开/关）—— 建不建由卡决定，
        /// 判据只此一份 → `CardButtons`（原版 `SetCardVoiceOver` / `showCardTextButton`）。</summary>
        Transform _voiceBox, _eyeBox;
        /// <summary>最近一次开的（自检用）。</summary>
        public static CardDetailPopup LastOpened;
        /// <summary>最近一次播的语音文件（自检用）。</summary>
        public string LastVoiceFile { get; private set; }

        public Transform ShadeHit { get { return Find(transform, "BackgroundHit"); } }
        public Transform VoiceHit { get { return Find(transform, "VoiceHit"); } }
        public Transform EyeHit { get { return Find(transform, "ShowTextHit"); } }
        public Transform CraftHit { get { return Find(transform, "CraftHit"); } }
        public Transform UpgradeHit { get { return Find(transform, "UpgradeHit"); } }
        /// <summary>🆕 **2026-10-18**：升级面板拆成两颗并列钮之后的**「降级」那颗**的命中区（自检用）。
        /// ⚠️ `UpgradeHit` 那个名字**没改**（`Editor/CollectionScene.cs` 既有断言按它取节点）——
        /// 它现在指的是**「升级」那颗**（= 原来那颗钮的语义位置）。</summary>
        public Transform DowngradeHit { get { return Find(transform, "DowngradeHit"); } }
        /// <summary>🆕 异画面板那两颗换画圆钮的命中区（自检用；`side` = `"Left"` / `"Right"`）。
        /// ⚠️ 名字**必须带左右** —— 两颗各有一个，同名的话 `Find` 只会拿到第一颗。</summary>
        public Transform AltArrowHit(string side) { return Find(transform, "ArrowHit " + side); }
        /// <summary>🆕 异画面板那颗价签的命中区（自检用）。</summary>
        public Transform BuyHit { get { return Find(transform, "BuyHit"); } }

        // ============================================================ 🆕 异画当前档（A1699）
        //
        // 原版字段 = `AlternateArtPanel.currentStateIndex`（`dump.cs` 的 `+0x50`）——
        // **0 = 原画，1..N = 这张卡的第 N 种异画**（不是 0..N-1！）。
        // 判据（`d:/2/tools/decomp_full/`，本笔逐字读过）：
        //   · `AlternateArtPanel__SwapStyle.c:25` `*piVar1 += (isLeft ^ 1) * 2 − 1`
        //     ⇒ **left(+1) → −1 · right(0) → +1**；
        //   · `:30` `index < 0 ⇒ index = list.Count`、`:36` `Count < index ⇒ index = 0` ⇒ **回绕**；
        //   · `:47` `if (index == 0)` 取 `+0x58`（= `nonAlternateArtCard` = **原画**）、
        //     `:60` 否则取 `list[index − 1]`（**1 基**，`lVar9 = iVar2 + (−1)`）——
        //     这就是「0 = 原画」的铁证；
        //   · `AlternateArtPanel__Initialize.c:82-95` 扫 `list` 找「当前这张卡的风格」并把它写成
        //     **`下标 + 1`** ⇒ 起来的时候落在**这张卡真正在用的那种异画**上。

        /// <summary>当前选的异画档：**0 = 原画 · 1..N = 这张卡的第 N 种异画**（原版 `currentStateIndex`）。
        /// 换卡（`ShowCard`）时归零（原版每开一次窗重新 `Initialize`）。</summary>
        public int AltStyleIndex { get; private set; }

        /// <summary>这张卡**有几种异画**（= `AltStylesOf(Card.Id).Count`；自检用）。
        /// ⚠️ 与「贴图加载出来没有」无关 —— 判据同 <see cref="HasAltArtStyle"/>。</summary>
        public int AltStyleCount { get { return AltStylesOf(Card != null ? Card.Id : null).Count; } }

        public Transform Counter { get { return Find(transform, "Card Counter"); } }
        /// <summary>升级面板的 `No Upgrade Warning`（满级时才露）。</summary>
        public Transform NoUpgradeWarn { get { return Find(transform, "No Upgrade Warning"); } }
        /// <summary>三块面板的 `Title` 文本（自检用）。</summary>
        public string TitleOf(string which) { var t = Find(transform, which + " Title"); return t != null ? TextOf(t) : "(无)"; }

        static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
        static string TextOf(Transform t)
        {
            var l = t != null ? t.GetComponent<Label>() : null;
            return l != null ? (l.Text ?? "") : "";
        }

        public static CardDetailPopup Create(WindowsManager mgr)
        {
            var go = new GameObject("Card Displayer Menu For Menu");
            var win = go.AddComponent<CardDetailPopup>();
            win.type = WindowType.Popup;                 // 实证 type=1
            // ⚠️ 原版 MB 里 `windowsPlacement = 0 (None)`，但它的**实际父节点是 `3 - PopUp Holder`**
            //    （= 我们的 `WindowsPlacement.Popup`）⇒ 我们按**实际父链**挂，**不按那个字段**
            //    （同 `资料/阶段二_战斗入口_原版规格.md` 开头那条「别按 placement 去猜它挂哪」）。
            win.placement = WindowsPlacement.Popup;
            win.closeOnEsc = true;                       // 实证 closeOnESC=1
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B1）**：原版根 MB（`CardDisplayWindow`，pid **2033**）
            // `closeSound = PPtr(fileID 6, pid 3524674544779823761)` = cue **`Close Card Display`**
            // （FX 组）。我们的 `GameWindow.closeSound` 是 `AudioClip`、而 cue 带 `timeToPlayAgain`
            // 参数 ⇒ 走 `WindowSounds` 那张 cue 表（同 FTUE 开窗音的先例），并**关掉基类默认关窗音**
            // （否则会多叠一声 `ButtonClick Back` —— 原版只响 `Close Card Display` 这一条）。
            win.useDefaultCloseSoundIfNull = false;      // 原版字段实读 = 1；1 只在 closeSound 为空时兜底
            win.extraScaleSmallScreen = 1f;
            win.Manager = mgr;
            WindowsManager.AttachToAnchor(win);
            return win;
        }

        /// <summary>开/换一张卡。**复用同一个窗**（原版 `ShowCard` 里 `WindowsManager.OpenWindow(this)` 就是这个意思）。
        ///
        /// <para>🔴 **2026-10-12（A217②）就地订正（铁律 5）**：本方法原来**靠「同窗再开 ⇒ 重建内容」换卡**
        /// （`Manager.OpenWindow(this)` → `GameWindow.TryOpen` → `Open()` → `Build()`），
        /// 并在 `WindowsManager` 里如实标注过这条偏离（"换了会静默坏"）。
        /// A217② 把 `TryOpen` 按原版改成**按 `CurrentState` 分三档**（`Open` 支**一个字段都不写就 return**）
        /// ⇒ **再开不重建**（照原版），所以「换卡」必须**自己显式来一次** —— 下面那句 `Build()` 就是它。
        /// 这与原版同构：原版靠的是**窗自己 override 的 `TryOpen`/`Open` 里那一段刷新**
        /// （`decomp_full/…/CardDisplayWindow__ShowCard.c` 那条链每一扇自己要刷的窗都要有这一层）。</para>
        ///
        /// <para>⚠️ **两处如实标注（铁律 3）**：
        /// ① **首开那一次会 `Build()` 两遍**（`OpenWindow` → `TryOpen` 的 `Closed` 支 → `Open()` → `Build()`，
        ///    回来再走下面这一句）—— **有意如此**：按 `CurrentState` 去猜「这一次会不会重建」
        ///    就等于把判据抄成第二份，而 `TryOpen` 里万一早退了，换卡会**静默失败**。
        ///    `Build()` 是**幂等**的（首句把窗根的子件全销毁重建），代价 = 一屏 9 张卡面建两遍（一帧内、无动画）。
        /// ② **`Build()` 必须排在 `OpenWindow` 【之后】**：`Build()` 里那些 `MenuDraw.Text` / TMP 用法
        ///    要窗**已激活**（批处理与运行时同理：未激活对象上量不出 TMP 尺寸 —— 见 `CLAUDE.md` §三那条）。
        ///    窗在 `ShowCard` 之前一定是关着的（新建的那一扇 `CurrentState = Closed`）⇒ 先开再建。</para></summary>
        /// <summary>🆕 会话452：风格枚举名 → `AltStyleIndex`（0 = 原画；1..Count = `AltStylesOf(card)` 的 1 基下标）。
        /// 找不到 / 空 ⇒ 0（并出声：传了非空风格却不在表里，只可能是调用方写错）。</summary>
        public static int ResolveInitialAltIndex(CardDef card, string style)
        {
            if (string.IsNullOrEmpty(style) || card == null) return 0;
            var styles = AltStylesOf(card.Id);
            for (int i = 0; i < styles.Count; i++)
                if (string.Equals(styles[i].Style, style, System.StringComparison.Ordinal)) return i + 1;
            Debug.LogWarning("[CardDetail] 初始异画风格「" + style + "」不在「" + card.Id + "」的异画表里（共 "
                             + styles.Count + " 档）⇒ 初始仍摆原画（AltStyleIndex = 0）");
            return 0;
        }

        /// <summary>🆕 2026-12-27（会话452）：`initialAltStyle` = 这次开窗**前台立绘先摆哪一档异画**（风格枚举名，如 `HammerAndBolter`）。
        /// <para>原版 `CardDisplayWindow.ShowCard(rawCardScript, …, showOptions:true, …)` 收到的是调用方给的
        /// **那一张** `RawCardScript`：卡牌页/背包传的是本体（`IsAlternateArt()==false` ⇒ `AlternateArtPanel.Initialize`
        /// 置 `currentStateIndex = 0`、`SetStyle(Default)`）；**风格页**（`AlternateArtCardCollectionTab.OnItemSelected`）
        /// 传的是**异画那一张**（`currentAlternateArt.style = 所见风格`）⇒ `Initialize` 扫 `alternateArts[]` 得到
        /// 该风格的 1 基下标并 `SetStyle(altStyle)` ⇒ **大图一开始画的就是异画**、面板当前档也是它
        /// （`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AlternateArtPanel.cs:294-412`）。</para>
        /// <para>复刻（A1699 起）只有「一律回原画」这一支；会话452 补上风格页入口的初始异画档：
        /// `CollectionWindow` 在风格页点格时把 `a.Style` 传进来，其它入口仍是一律原画（`null`）。
        /// 🔴 本函数**不改**通用 `ShowCard(card)` 的默认口径（`null` ⇒ `AltStyleIndex = 0`）：全解锁口径下
        /// 本地 7 张异画仍视为未装备的收藏品，只有「从风格页点开的那一张」初始就是异画。</para></summary>
        public void ShowCard(CardDef card, string initialAltStyle = null)
        {
            Card = card;
            HasCard = card != null;
            LoreVisible = true;                 // 原版每次 `ShowCard` 都把 `loreObjectBG` 复位
            // 🆕 A1699：异画也复位回**原画**（原版每开一次窗都重跑 `AlternateArtPanel.Initialize`，
            // 而 `Initialize` 把 `currentStateIndex` 从 0 起算、再扫出「这张卡在用的那种」）。
            // ⚠️ 通用入口**不照抄「落在该卡在用的那种」那一步**：本地 7 张异画**都是未装备的收藏品**
            //（原版那一步读的是服务端「当前装备的卡」）⇒ `initialAltStyle == null` 时一律是**原画**。
            // 🆕 会话452：风格页入口是**明确点了某一张异画**（原版传的就是那张 `AlternateArtCard`）⇒ 落在该风格档。
            AltStyleIndex = ResolveInitialAltIndex(card, initialAltStyle);
            if (Manager != null)
            {
                Manager.OpenWindow(this);       // 还开着就复用同一扇（原版 `WindowsManager.OpenWindow(this)`）
                Build();                        // ⟵ 🔴 换卡靠这一句，⛔ 不是靠「再开一次会重建」
                LastOpened = this;
                // 🆕 2026-10-25（菜单 C）：原版 `CardDisplayWindow.ShowCard` → `ResourcesBarController.ToggleOverlay(true)`
                //   （`CardDisplayWindow__ShowCard.c:109`）：卡片详情窗打开时把**资源条**抬到它上面。
                // 🔴 **2026-12-29（会话474 · 用户报「打开大图后上面被游戏顶端挡住」· 主对话原版↔Player 四行像素对照后的订正）**：
                //   原版实拍 `o00_orig.png`(正常) vs `o01_style_detail_open.png`/`orig_03.png`(详情)：左上头像 84.7→19.2 · 名字 52.8→11.9 ·
                //   信封 84.5→19.1 · 齿轮 45.7→10.4（×0.2275 左右 = 被压暗层压住），**只有上排五颗资源药丸区 x630..1500 基本不变、仍全亮**
                //   （53.3/45.0/50.6 → 48.9/45.3/48.3）。⇒ 原版抬的是 **Resources Bar 自己的 Canvas**（`order+1`），不含 Player Profile/名字/信封/齿轮。
                //   我们 2026-10-25 旧版 `TopBar.ToggleOverlay(true)` 把整条 `Upper bar`(Parts.Root) 抬到 `QBarOverlayBase=3120` ⇒ 头像/名字/信封/齿轮/资源全亮，截住卡顶（错）。
                //   会话474 首版改成「一处 true 都不调」⇒ 资源药丸也被 `QShade=3105` 压到 14.3（另一头错）。
                //   现 `TopBar.ToggleOverlay` 已修为**只抬 `Parts.Root ▸ Resources Bar` 子树**（药丸底/图标/数字 → 3120+），其它 chrome 留原档被 shade 压暗；
                //   卡顶/扇形(3108+) 照原版盖过暗的 chrome，资源条（≥3120）照原版压在其上。⇒ 这里恢复原版调用点 `ToggleOverlay(TopBar.LastBuilt, true)`。
                TopBar.ToggleOverlay(TopBar.LastBuilt, true);
                return;
            }
            // 没有 `WindowsManager`（自检里可能）⇒ 照旧自给自足（`Build()` 前先激活，理由同 ②）
            gameObject.SetActive(true);
            Build();
            LastOpened = this;
            TopBar.ToggleOverlay(TopBar.LastBuilt, true);   // 会话474：同上面那一支 —— 只抬资源条（Resources Bar），chrome 留在遮罩之下
        }

        public override void Open()
        {
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 A1）**：原版 `Card Displayer Menu For Menu` 根 MB
            // （`CardDisplayWindow : GameWindow`，pid **2033**）`openSound = PPtr(fileID 6,
            // pid 4006604330728631164)` = cue **`CardExpand`**（clip `CardExpand`，pitch 0.8–1.1）。
            // 消费点 = 继承来的 `GameWindow.TryOpen`（`SoundManager.Play2D(..., MixerType 0 = FX)`）。
            // ⚠️ 我们的 `openSound` 是 `AudioClip`、cue 带 pitch 区间与节流 ⇒ 走 `WindowSounds`。
            WindowSounds.PlayFx(WindowSounds.CardExpandCue, "[CardDetail] `Card Displayer Menu For Menu` 开窗音");
            Build();
            // 🆕 2026-10-25：重开路径（`Closed ⇒ TryOpen ⇒ Open`）**不经过 `ShowCard`** ⇒ 这里也要抬资源条
            //   （原版 `ShowCard` 与 `ToFocus` 各有一处 `ToggleOverlay(true)`；`Open` 这一跳是等价补齐）。
            //   会话474：`TopBar.ToggleOverlay` 现在**只抬 `Resources Bar` 子树**（头像/名字/信封/齿轮/条底留原档被遮罩压暗）。
            TopBar.ToggleOverlay(TopBar.LastBuilt, true);
        }

        // ============================================================ 关窗（🆕 2026-10-18 · 账 `N115` · 写手 W19）
        //
        // 🔴 **为什么要覆写 `Close()` / `Hide()`**（两条，都是本窗自己的事）：
        //
        // ① **出声** —— 本窗原来**不覆写**这两条，于是「关窗到底跑没跑」在日志里**一个字都没有**。
        //    真机那次能看到的只有紧随其后的 `WindowsManager.ShowPreviousWindow` 那一句
        //    `[Win] \`Collection Menu Variant\`：TryOpen 命中 Background 支`（`Shell/WindowsManager.cs` 的
        //    `ShowPreviousWindow` ⑥），而**那句话是「关窗【成功】之后的必然结果」**（= 底下的收藏窗从
        //    `Background` 回 `Open`）—— 同一句在关 `Deck info Popup` 时也会出现（实据：
        //    `_tmp_view/click_log.txt` 18:35:04 那一下命中 `CloseHit`/`Deck info Popup`，随后的日志**逐字相同**）。
        //    ⇒ `N115` 把它读成了「点击只把收藏窗提回前台」= **把成功读成了失败**。
        //    这一条只加日志（红线：不许静默失败），**不改任何行为**：关窗之后下一次真机日志里，
        //    `[CardDetail] Close/Hide …` 在不在，一眼就能分开「关窗跑了」与「关窗根本没跑」。
        //
        // ② **把「相关卡扇形」的临时状态收干净**（任务书第 4 条）。换位那一叠补间是
        //    `CardView.TweenPose` / `CardFan.TweenTint(v, …)`，两者的 `CardTween.Use(..., link)` 默认带
        //    `SetLink(link.gameObject)`（`Core/CardTween.cs` 的 `SetLink(link.gameObject)`）⇒ **正常情况下**物体 `SetActive(false)` 时
        //    DOTween 自己会杀。
        //    （`CardView.TweenPose` 那条**另外**还 `SetTarget(transform)` —— `DOTween.To` 建出来的补间默认没有 target，
        //      不设的话外面 `transform.DOKill()` 掐不到它；旧入口 `CardTween.ToPose` 已于 2026-10-24 `A11` 退役，
        //      判据见 `SwapToFront` 里那一段。）
        //    但 `LinkEnabled` **可以**被 `WF_NO_SETLINK=1` 关掉（那是 `CardTween` 的 A/B 开关，
        //    见 `CardTween.LinkEnabled` 的注释）—— 那一档下补间**活得比窗长**：0.25 s 后的 `OnComplete`
        //    会进 `SwapToFront` 的 `FinishSwap` 去 `BuildLoreText` / `Find(transform, …)` / `RefreshButtons()`；
        //    玩家若在那一刻已经重开（`Build()` 把整棵子树销毁重建），那些引用就是**已销毁对象**
        //    ⇒ `MissingReferenceException`。⇒ 关窗/藏窗那一拍**显式**杀掉 + 复位 `_swapping`；
        //    `FinishSwap` 另有幂等闸（`!_swapping || swapSeq != _swapSeq` ⇒ 直接 return）—— 晚到的旧回调不碰任何状态
        //    （层级 / 槽位 / 渲染队列自会话473起在点击那一拍已同步换完，本来就不在 `FinishSwap` 里）。
        //    （否则关了窗之后 `IsSwapping` 还报 `true`，自检与上层读到的都是一个假状态）。
        /// <summary>🆕 2026-10-25（菜单 C）：原版 `CardDisplayWindow.ToFocus` → `ToggleOverlay(true)`；
        /// `ToBackground` → `ToggleOverlay(false)`（判据 `CardDisplayWindow__ToFocus.c:23` / `__ToBackground.c:25`）。
        /// 我们的 `GameWindow.TryOpen` 的 `Background` 支现在会调 `ToFocus()`（原版虚表 `+0x1a8`）。
        /// <para>🆕 2026-12-29（会话474 订正）：`ToFocus` 的 `true` 与 `ToBackground` 的 `false` 都保留 —— 回前台时资源条仍需
        /// 抬回详情窗之上（原版实拍：详情打开全程只有 `Resources Bar` 这一小块保持亮，其余顶栏 chrome 在遮罩下）。
        /// `TopBar.ToggleOverlay` 已修为**只抬 `Resources Bar` 子树**；`false` 幂等还原。</para></summary>
        public override void ToFocus()
        {
            base.ToFocus();
            TopBar.ToggleOverlay(TopBar.LastBuilt, true);
        }

        public override void ToBackground()
        {
            TopBar.ToggleOverlay(TopBar.LastBuilt, false);
            base.ToBackground();
        }

        public override void Close()
        {
            ResetFanState("Close");
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 B1）**：原版关窗音 = cue **`Close Card Display`**
            //（根 MB pid 2033 的 `closeSound = PPtr(fileID 6, pid 3524674544779823761)`）。
            // ⚠️ 闸 = `gameObject.activeSelf`：原版 `GameWindow.Close` 首句是
            //   `!gameObject.activeSelf ⇒ return`（那一刻**不播音**）⇒ 关一扇本来就关着的窗别出声。
            // ⚠️ 基类那一侧 `useDefaultCloseSoundIfNull` 已在 `Create()` 里置 false（防叠默认音）。
            if (gameObject.activeSelf)
                WindowSounds.PlayFx(WindowSounds.CloseCardDisplayCue, "[CardDetail] `Card Displayer Menu For Menu` 关窗音");
            TopBar.ToggleOverlay(TopBar.LastBuilt, false);   // 原版 `CardDisplayWindow__Close.c:24`
            base.Close();
        }

        public override void Hide()
        {
            ResetFanState("Hide");
            TopBar.ToggleOverlay(TopBar.LastBuilt, false);
            base.Hide();
        }

        /// <summary>关窗 / 藏窗那一拍把「相关卡扇形」的临时状态收干净（判据见上面那两段）。
        /// ⚠️ **不销毁子件** —— 下一次 `Build()` 本来就会把整棵子树销毁重建（本窗的既定做法），
        /// 这里只收**补间 + 记账**，所以关窗那一帧的画面不受影响。</summary>
        void ResetFanState(string why)
        {
            bool wasUp = gameObject.activeSelf;          // = 这一次是「真的关掉一扇开着的窗」还是空转（见下面那句日志的闸）
            bool wasSwapping = _swapping;
            for (int i = 0; i < Slots; i++)
            {
                var v = SlotViews[i];
                if (v == null) continue;                    // 空槽 / 已销毁（Unity 假 null）
                v.transform.DOKill();                       // 位姿补间（`CardView.TweenPose` 那条的 target = Transform，见 `SetTarget`）
                DOTween.Kill(v);                            // 着色补间（`CardFan.TweenTint` 的 target = CardView）
            }
            _swapping = false; SettleLevelUpAnimation();     // 升级动画也是「关窗要收干净的临时状态」（见那边的 doc）
            // ⚠️ **窗口本来就不活 ⇒ 不出声**（照 `GameWindow.Close` / `Hide` 首句那道守卫的口径：
            //    `CloseAllWindows()` 逐扇 `Close()` 撞上已藏起来的窗是**正常路径**，原版那一刻也静默早退）。
            if (!wasUp) return;
            Debug.Log($"[CardDetail] {why}：关窗清理 —— "
                      + (wasSwapping ? "**杀掉了还在播的换位补间**" : "没有在播的换位补间")
                      + $" · `_swapping` 复位 · 扇形 {SlotCount} 格的临时状态收掉"
                      + "（子件不在这里销毁：下次 `Build()` 整棵重建，所以不留残影）");
        }

        // ============================================================ 建

        void Build()
        {
            var root = transform;
            for (int i = root.childCount - 1; i >= 0; i--) CollectionWindow.DestroySafe(root.GetChild(i).gameObject);
            _voiceBox = null; _eyeBox = null; _menuTutObjs = null; _menuFxRoot = null;      // 旧的那两颗随子件一起没了 ⇒ 引用也要清（🆕 B117-28 那两层同理）
            if (!HasCard) return;

            // 1) 压暗 + 点遮罩关窗（原版唯一的「关」）
            //    🔴 队列 `QShade`（**3105**）—— **必须低于计数条（3106/3107）与卡格**（`QCardStack = 3108`）：
            //    原版那棵树里 `Menu Dark Background` 是**第一个孩子**（画在最下），卡在它上面。
            //    🔴 **2026-10-18（P1 §三 · 报告第 1 条）**：视觉层与**点击区**从这一份矩形走 ——
            //    原版那颗「点它关」的图形就是这块 **超画幅** `-1327.3,-746.18 → 3247.3,1826.18` 的
            //    `Menu Dark Background` 自身；我们原来的点击区写死 `1920×1080`
            //    ⇒ **超宽屏两侧点不到（关不掉窗）**（21:9 可见宽 = 2520 设计 px，两侧各 300px）。
            //    判据 → `资料/普查产出_1018/P1_弹窗排版_卡组卡牌.md` §三 与 §七 S1。
            var shadeRect = new PxRect(CardWinBox.MaskL, CardWinBox.MaskT, CardWinBox.MaskR, CardWinBox.MaskB);
            MenuDraw.Rect(root, CardArt.Solid(), shadeRect, "Menu Dark Background", QShade, ShadeColor);
            // 🔴 **2026-10-04（A47 接线批）订正档号：`QCdHit − 1`(3117) → `QShade`(3105)** ——
            //   规矩 = 「压暗层的命中区落在**压暗层自己那一档**，且严格低于本窗任何内容命中区档」
            //   （判据 → `MenuDraw.ShadeHit` 的注释 · `资料/待办判据_阶段二与联机.md` §A25·补（一））。
            //   ⚠️ 3117 恰好是 `QCdText`（**文字那一档**）——「内容档 − 1」看着像派生，其实落在别的层上。
            MenuDraw.ShadeHit(root, shadeRect, QShade, QCdHit, () => Close(), "BackgroundHit");

            // 2) 卡片那一叠（1 主卡 + 8 相关卡 · 扇形）—— 判据与真值 → `CardFan`
            var cardNode = MenuDraw.Node(root, "Card Display", new PxRect(CardL, CardT, CardR, CardB));
            BuildCardStack(cardNode);

            // 3) `LowerSection`：效果文字条 + 语音钮 + 「显示卡面文字」钮
            var lower = MenuDraw.Node(root, "LowerSection", new PxRect(LowerL, LowerT, LowerR, LowerB));
            // ⚠️ `FlavourTextBG` 那张底图**本地有**（13 张按阵营的 `40K_display_Flavortext <阵营>.png`，
            //    工程里还没导 —— §三 第 22 条 第 2 项）⇒ **现在只画字**
            var bg = MenuDraw.Node(lower, "FlavourTextBG", new PxRect(LowerL, LoreBgT, LowerR, LoreBgB));
            BuildLoreText(bg);

            // 两颗钮：**整组一个节点**（图 + 命中区一起开/关）—— 建不建由卡决定，见 `RefreshButtons`
            float vx = VoiceCx - BtnS * 0.5f, ex = EyeCx - BtnS * 0.5f, vy = BtnCy - BtnS * 0.5f;
            _voiceBox = MenuDraw.Node(lower, "Voice Over Button", new PxRect(vx, vy, vx + BtnS, vy + BtnS));
            var voiceQ = MenuDraw.Rect(_voiceBox, CardArt.Ui("40k_UI_bt_voicelines"),
                          new PxRect(vx, vy, vx + BtnS, vy + BtnS), "Image", QCdRow, null, true);
            // 🆕 A17：原版 `Card Displayer Menu For Menu>…>Voice Over Button` 是 SpriteSwap
            //（高亮 `40k_UI_bt_voicelines_hover`，普查 §块 1 那两条 ❌ 之一）
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C4）**：原版 `Voice Over Button` = 空 cue +
            // **`useDefaultAudioClipIfNull = 0`** ⇒ **静音**（它只播语音本身）⇒ 关掉按钮音。
            var voiceHit = Hit(_voiceBox, "VoiceHit", new PxRect(vx, vy, vx + BtnS, vy + BtnS), () => PlayVoice(), QCdHit,
                voiceQ, "40k_UI_bt_voicelines");
            var voiceWb = voiceHit != null ? voiceHit.GetComponent<WindowButton>() : null;
            if (voiceWb != null) voiceWb.playClickSound = false;
            _eyeBox = MenuDraw.Node(lower, "Show Card Text", new PxRect(ex, vy, ex + BtnS, vy + BtnS));
            // 🔴 **2026-10-03 就地更正**：这里**不变**常态图 —— 直接读原版 prefab
            //（`bundle_scenes_scenes_mainmenuwarpforge` → `Card Displayer Menu For Menu`）：
            // **`Show Card Text` = `40k_UI_bt_eye`（256×256）· HL = `40k_UI_bt_eye_hover` · P = `40k_UI_bt_eye_pressed`**
            // ⇒ 我们画的这张**本来就是对的**（普查 §块 1 第 14 行同值），只是**一直没接换图**。
            // ⚠️ 别和 **`40k_bt_eye`（88×87，另一张）** 混 —— 那张是 `LiveOpsEventWindow` 卡组四圆钮用的。
            var eyeQ = MenuDraw.Rect(_eyeBox, CardArt.Ui("40k_UI_bt_eye"),
                          new PxRect(ex, vy, ex + BtnS, vy + BtnS), "Image", QCdRow, null, true);
            // 🆕 **2026-10-18（音效线缺口 `AUD` §三 C5）**：原版 `Show Card Text`（眼睛）= 空 cue +
            // **`useDefaultAudioClipIfNull = 0`** ⇒ **静音** ⇒ 关掉按钮音。
            var eyeHit = Hit(_eyeBox, "ShowTextHit", new PxRect(ex, vy, ex + BtnS, vy + BtnS), ToggleLore, QCdHit,
                eyeQ, "40k_UI_bt_eye");
            var eyeWb = eyeHit != null ? eyeHit.GetComponent<WindowButton>() : null;
            if (eyeWb != null) eyeWb.playClickSound = false;
            RefreshLore();
            RefreshButtons();
            if (CardArt.Ui("40k_UI_bt_voicelines") == null)
                Debug.Log("[CardDetail] `40k_UI_bt_voicelines` 不在 `Resources/Art/ui/` ⇒ **语音钮画不出来**（不摆白方块）");

            // 4) 三块面板
            var panel = MenuDraw.Node(root, "Card Options Panel", new PxRect(0f, 0f, 1920f, 1080f));
            var vlg = MenuDraw.Node(panel, "Panel", new PxRect(PanL, PanT, PanR, PanB));
            // ============================================================ 🔴 2026-10-12（A1699）：两块面板**恢复**
            //
            // **用户原话（本笔是照他下的命令做的）**：「「创建副本 / 升级」两块面板：维持你 9-27 的停用，
            //   还是恢复？**请你恢复**。我说的是不需要升级卡牌系统，**默认最高级就是不能点击升级卡牌按钮**。」
            // ⇒ ① **UI 都恢复**（照原版版式）；② **「升级」那颗钮做成【不可交互】**
            //    （**不是**把面板删掉 —— 见 `BuildUpgrade` 末尾那一句，以及它引的原版判据）；
            // ③ 「创建副本」那颗钮**点下去出声**（**本版不实现真机制**，见 `OnCraftClicked`）。
            //
            // 本行原来是一条 `Debug.Log`（"本作不做升级/合成 ⇒ 两块面板都不建"），2026-09-27 用户拍板的
            //   那条口径**已被 2026-10-12 这句取代**。旧口径的两条理由（`CardArt.TierOf` 一律最高档、
            //   本作全解锁）**仍然成立**，但它们现在只解释「钮为什么点不动」，不再解释「面板为什么不在」。
            //   📌 `Craftable()` / `WildcardIconFor()` 这两个判据（上一轮为「创建副本」做的）**现在有调用点了**。
            //   ⚠️ 顺序照原版 `Panel` 那个 VLG 的次序（创建副本 146.71 → 升级 411.12 → 异画 673.42）；
            //   我们按绝对矩形摆、不吃布局组，所以次序只影响 `Find` 的先后与生成的兄弟序。
            if (Craftable(Card.Rarity)) BuildCrafting(vlg);
            else Debug.Log("[CardDetail] 这张卡的稀有度是「" + Card.Rarity + "」⇒ **「创建副本」那块整块不建**"
                         + "（判据 = `Craftable`，等价于原版 `CraftingPanel.CheckButtons` 里"
                         + " `CheckForCardCrafting` 给出空价 ⇒ `gameObject.SetActive(0)`，见 `Craftable` 的注释）");
            BuildUpgrade(vlg);
            BuildAltArt(vlg);
            BuildCounter(panel);
            BuildWildcards(panel); BuildTutorialObjsMenu(cardNode); BuildEffectListMenu(cardNode);   // 🆕 B117-28：原版菜单窗比战斗窗多的两层（`Card Display` 的 3、4 号孩子）
        }

        // ============================================================ 卡片那一叠（扇形 + 相关卡）

        // 🔴 **命中区的判据只此一份 → `CardFan`**（原版 `CardUI/2DCard/UI Collider` 的
        //    `m_SizeDelta(-0.2,-0.44)` + `m_AnchoredPosition.y=-0.02` ⇒ **两轴比例不同 + 中心下移 5px**）。
        //    ⚠️ **不要再在本文件里放一个 `HitRatio` 常量** —— 2026-10-07 之前那只 `0.9043` 是 **x** 那个比，
        //    双轴同用 + 居中 ⇒ y 轴多吃两条窄带（A156）。用 `CardFan.HitW/HitH/HitCy`。

        /// <summary>把「1 主卡 + N 相关卡」按**原版那条 clip 的扇形**摆出来（判据与真值 → `CardFan`）。
        /// ⚠️ 位姿槽 0 = 前台（原版 `cardUIs[0]`：屏心 (960,480) · scale 250 · 转角 0）。</summary>
        void BuildCardStack(Transform cardNode)
        {
            var cards = new List<CardDef>();
            if (Card != null) cards.Add(Card);
            // 相关卡：判据只此一份（`RelatedCards.Find`）—— 与原版那 4 个 `relatedCard1..4` 字段的关系见那个文件头
            cards.AddRange(RelatedCards.Find(Card, Slots - 1));
            SlotCount = Mathf.Min(cards.Count, Slots);
            for (int i = 0; i < Slots; i++)
            {
                SlotViews[i] = null; _slotDefs[i] = null;
                if (i >= SlotCount) continue;
                var def = cards[i];
                float w = CardFan.Wpx(i), h = CardFan.Hpx(i);
                float cx = CardFan.Cx(i), cy = CardFan.Cy(i);           // 屏坐标（左上原点；原版 pos.y 向上 ⇒ 取负）
                var px = new PxRect(cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f);
                var node = MenuDraw.Node(cardNode, SlotName(i), px);

                // 🔴 **命中区【先建】、且【不看 `CardView.Create` 的返回值】**（A157，2026-10-07）：
                //   原来 `if (v == null) { …; continue; }` 排在下面 ⇒ `CardView.Create` 失败的那一格
                //   **连命中区一起没有**，点上去会穿透它落到压暗层 `BackgroundHit` 上**把窗关掉**。
                //   原版每一格都挂自己的 `UI Collider`（吃射线的是它，不是卡面那些图）——
                //   **「这一格点不点得到」与「这一格的卡面画不画得出来」是两件事**：
                //   卡面画不出来时，玩家的那一下仍然该被这一格吃掉（回调 `SwapToFront` 自己会闸掉），
                //   ⛔ 不能让一次渲染失败变成「点卡片 = 关窗」。⇒ 命中区与 `CardView` 解耦。
                // ⚠️ 卡面那张建不出来时**照旧出声**（`LogWarning`，不静默）—— 见下面那一支。
                BuildCardHit(node, i);

                var cd = BattleDriver.ToCardData(def, def.Faction);
                // 🆕 **2026-10-12（A1699）异画预览：前台那张吃 `CardData.artOverride`**。
                //   原版 = `AlternateArtPanel__SetStyle.c:47-52` 的 `BasicCardUI.SetCardImage(前台那张, 该风格图)`
                //   —— `currentCardUI`（`+0x60`）就是 `CardDisplayOptions.Initialize` 传进来的那张（= `cardUIs[0]`）。
                //   🔴 **口径 = 与另外 4 处【逐字相同】的那一个**：`CardData.artOverride` 非空 ⇒
                //   `CardView.ArtTexture` 用它、不再按 `artId` 取（`Core/CardView.cs` 的 `ArtTexture`），
                //   抠图清单也跟着换成异画那份（`CardPresentation/Core/CardView.cs`）；另两处消费点 = `Battle/BattleDriver.cs`
                //   （进攻卡整张卡面用它）与收藏窗 Styles 页 `Shell/CollectionWindow.cs`。
                //   ⚠️ **必须在 `CardView.Create` 【之前】设**（`Create` 那一趟就按它建了立绘层；
                //   口径同 Styles 页那条注释「`d.artOverride` 是在 `Create` 之前设好的」）。
                if (i == 0)
                {
                    var alt = AltArtTexture();
                    if (alt != null) cd.artOverride = alt;
                }
                var v = CardView.Create(node, cd, SlotName(i), use: PopupCardUse,
                                        artOverdraw: i == 0,
                                        useOverDraw: def != null ? def.UseOverDraw : true);
                if (v == null)
                {
                    Debug.LogWarning("[CardDetail] 第 " + i + " 格（" + def.Name + "）的 `CardView` 建不出来"
                                   + " —— 那一格**没画卡面，但命中区照样在**（点它不会关窗，出声）");
                    continue;
                }
                v.gameObject.SetActive(true);
                v.SetPose(MenuDraw.Local(node, px.x1, px.y1, px.x2, px.y2), CardFan.Rot(i),
                          h / (CardView.Height * 108f));
                v.SetData(cd);
                v.SetFace(CardFace.Full);
                v.SetHighlight(CardHighlightState.Normal);
                // **前台白 / 相关卡压暗到 0.65**（原版 `cardInBackGroundColorTint`）——
                // ⚠️ **必须排在 `SetHighlight` 之后**（那个自己也写 `SetTint`，谁后调谁生效）。
                CardFan.ApplySlotTint(v, i == 0);
                // 🔴 **2026-10-22（卡牌线 `T04`）：大图档「角色压框」的两轴门控。**
                //    ① <c>ArtOverdraw</c> = **这一格是不是前台**（槽 0；换位时由 `SwapToFront` 改）；
                //    ② <c>UseOverDraw</c> = **这张卡允不允许溢出**（逐卡 `CardDef.UseOverDraw`
                //       ← `cards_engine.json` 的 `useOverDraw` 列；建卡时定，换位不改）。
                //    合成判据**只在 `CardView.ArtFrontVisible` 一处**（⛔ 别在这儿再拼一遍）。
                //    原版判据 → `CardDisplayWindow__CardOverdrawHandle.c:14-33`：`idx != 0` 一律 `Small`；
                //    `idx == 0` 且 `useOverDraw != 0` 才 `Big`（本窗与原版同一个 `CardDisplayWindow` 族）。
                //    ⚠️ 缺卡表项时按 `true`（= 本笔之前的行为，不静默变严）。
                //    🔴 **2026-10-24（`E5`）**：两条轴现在**在 `CardView.Create` 那一次就传进去**了（见上面那行）——
                //    `Build` 一趟按正确的状态烘网格，不再「先按 Big 烘、赋值时重烘」。下面两句留着当**同值复核**
                //    （setter 的 `if (value == _field) return;` 会直接早退 ⇒ 零代价、也不会再触发一次补间）。
                //    ⛔ 别只改一处：两个数必须与 `Create` 那一行**同源**（这里是 `i == 0` 与 `def.UseOverDraw`）。
                v.ArtOverdraw = (i == 0);
                v.UseOverDraw = def != null ? def.UseOverDraw : true;
                SlotViews[i] = v; _slotDefs[i] = def;
            }
            // 🔴 **每格一个独立的渲染队列**（越靠前台越高）—— 判据与坑（为什么必须走 `.material`）→ `CardFan`。
            //    ⚠️ **这一段必须落在【遮罩之上】**（`QShade = 3105`）：原来卡格在 `3009–3017`、遮罩在 `3110`
            //    ⇒ **整叠卡被压暗了一半**（2026-09-28 实拍量出来的，见本文件头部那段订正）。
            CardFan.ApplyQueues(SlotViews, SlotCount, QCardStack); if (SlotViews[0] != null) CardDisplayEffects.BuildUnder2DCard(SlotViews[0].FaceRoot);   // 🔴 2026-11-01（`B-195`/`B-196`）：原版这一层挂在**主卡 `2DCard`** 下（`2DCard ▸ {Level Up Effect, 10 颗粒子}`），⛔ 不是战斗窗的层根；换算 `s = 1`（原版单位 == 我们的 `2DCard` 局部单位）
            _swapping = false;
            Debug.Log($"[CardDetail] 卡片那一叠：**{SlotCount} 格**（1 主卡 + {Mathf.Max(0, SlotCount - 1)} 相关卡）"
                    + " —— 扇形：槽 0–4 照原版 clip `Card Display Open`，槽 5–8 是**我们外推的**（正本 §8·7）");
        }

        /// <summary>第 `i` 格的点击区（原版 `CardUI/2DCard/UI Collider` —— **每格一个**），
        /// 矩形判据只此一份 → `CardFan.HitW/HitH/HitCy`。
        /// **前台那格也要**：它的回调在闸②直接 return，作用是「吃掉这一下」，
        /// 否则会落到 `BackgroundHit` 上**把窗关掉**；<b>与卡面有没有画出来无关</b>（A157）—— 见调用点的注释。
        /// 🔴 z 阶梯：`PointerLayer.HitButton` 同队列时**取 z 小的那个** ⇒ 越靠前台 z 越小。
        ///
        /// <para>🔴 **2026-10-17（`T09` 卡体批派生件 `EW12` 现核）：本窗这一格有一处【已知偏离】——
        /// 命中区**不跟卡的扇形角转**。本件**修不了**（修点不在白名单）；真修点见下面 ③。**</para>
        /// <para>**① 本窗这一叠卡是【转】的**（⚠️ 别以为壳侧不转）：`BuildCardStack` 把 `CardFan.Rot(i)`
        /// （`0° / 2.510° / 5.890° / 12.750° / … / 32.4°`）交给了 `CardView.SetPose`；
        /// 而原版那颗 `UI Collider` 是 `2DCard` 的**子件**、**随卡一起转**
        /// （判据 → `资料/普查产出_1016并行/S7_卡体终点形态_报告.md` §一·B）。
        /// ⇒ 槽 1–8 上这个轴对齐框与**画出来的卡**对不上：θ = 32.4°（槽 8）时两块命中区的
        /// **最大距离（Hausdorff）= 0.6273 卡单位**（槽 8 自己那档 **86.4 px**、按前台档 156.8 px）·
        /// **对称差 = 命中区面积的 38.2%**（两边各 19.1%）；槽 1（2.510°）= **0.0624 卡单位**
        /// ≈ **14.5 px** / 4.6%；槽 0（0°）**差 0**。
        /// 🔴 **复算订正（本件现算）**：`EW9` 报告 §③③ 那式 `(w/2)·sinθ + (h/2)(cosθ−1)` 用的是
        /// **卡身**尺寸、且**只是【纵向】**那一半；按**命中矩形** `1.8927×2.8913` 复算纵向 0.2820 ·
        /// 横向 0.6273（**更大**）⇒ 按大的记。</para>
        /// <para>**② 为什么本文件里改不出来**：判命中的**不在本文件** —— `Shell/PointerLayer.cs` 的
        /// `CollectHits`（那两句 `Mathf.Abs(px − c.x) > half.x`）与它唯一的实现 `HitBoxPx`
        /// （`center` = `ToDesignPixel(q.transform.position)` · `half` = `q.WorldW/WorldH × lossyScale`）
        /// **是一套【轴对齐】模型、不读任何旋转** —— 连它自己那套「命中区 ≠ 画出来那块」的登记表
        /// （`RegisterHitRect` / `ApplyHitRectOverride`）也只是按比例换 `center`/`half`，**仍然轴对齐**。
        /// ⇒ 把 `hit.localRotation` 拧成 `CardFan.Rot(i)` 对 `HitBoxPx` 那两个读数**逐位不变 = 零效果**
        /// （子 quad 建在 `Vector3.zero`、`WorldW/H` 与 `lossyScale` 都不含旋转）⇒ 那样写只是**假装修了**。</para>
        /// <para>**③ 真修点（已进接线清单）**：给 `PointerLayer` 加一条**有向矩形**路径 ——
        /// 原版 `Graphic.Raycast` 本来就是 `RectTransformUtility.RectangleContainsScreenPoint(...)`，
        /// 它把屏幕点**逆变换进该 `RectTransform` 的局部空间** ⇒ **天然含旋转**。
        /// 那一步做完，本窗只需把 `hit.localRotation` 设成 `CardFan.Rot(i)`（与卡的扇形角**同一个数**）；
        /// ⚠️ 届时还差原版 `ap(0,−0.02)` 那 5px 的**方向**：现在这句把下移加在**屏幕 y** 上
        /// （`CardFan.HitCy` = 卡心 + 5px），原版加在**卡的局部系**上
        /// ⇒ 旋转档下中心偏 `5·sinθ`（θ = 32.4° 时 **≤2.68 px**）。</para></summary>
        void BuildCardHit(Transform node, int i)
        {
            float hy = CardFan.HitCy(i);                       // 点击区中心**比卡心低**（原版 `ap.y = −0.02`）
            float hw = CardFan.HitW(i) * 0.5f, hh = CardFan.HitH(i) * 0.5f;
            float fx = CardFan.Cx(i);
            var hx = new PxRect(fx - hw, hy - hh, fx + hw, hy + hh);
            var hit = Hit(node, "CardHit " + i, hx, () => SwapToFront(i));
            if (hit != null)
                hit.localPosition = new Vector3(hit.localPosition.x, hit.localPosition.y, i * HitZStep);
        }

        // 🔴 **「相关卡是谁」那段（点名那一支 + 池子那一支）已收口到 `Core/RelatedCards.cs`**
        //    —— 两扇窗共用一份。那里也写着**原版其实走的是卡上自带的 `relatedCard1..4` 四个字段**
        //    （值在服务端，本地拿不到 ⇒ 我们这套是替身），判据全文 → 正本 §十·1。

        /// <summary>风味条那一行字（原版 `LoreText`）。**空 = 这张卡没有官方 Lore** —— 那时整块底板不亮
        /// （原版 `SetCardLore.c:24-27` 的 `SetActive(loreObjectBG, !IsNullOrEmpty(flavourText))`）。
        /// 🆕 2026-10-17（`A1802` / `A1500①`）：来源 = `Loc.Lore(卡 id)`（官方 `Warlord_Lore/*`），
        /// ⛔ **不再是卡面效果文字**。</summary>
        string _loreText;

        /// <summary>效果文字条那行字。原版这里是 **Lore 背景故事**。
        /// ⚠️ 换位收尾（原版 `CardSwapFinished` 的 `SetCardLore(新前台)`）会**重建**它 ⇒ 抽成独立方法。
        /// 🔴 **2026-09-28：原版是【居中】不是右对齐** —— `LoreText` 的 TMP
        /// `m_HorizontalAlignment = 2`（Center；位标志 Left=1/Center=2/Right=4），实拍也一致
        /// （正本 §十·5 第 4 条）。`MenuDraw.Text` 默认居中 ⇒ **不要**再 `AlignRight`。
        /// 🔴 **2026-10-17（`A1802` + `A1500①`，本件现改）**：那行字的来源换成**官方 Lore**
        /// （`Loc.Lore(卡 id)` → `Warlord_Lore/<卡 id>`，数据件 `Resources/lore_zh+en.json`）。
        /// **没有 lore ⇒ 底板 + 字一起不建**（原版 `SetCardLore.c:24-27`），⛔ 不像原来那样拿
        /// `BattleDriver.FaceTextFull(def).body`（卡面效果文字）顶上去 —— 那是**另一回事**，会静默误导。
        /// 覆盖缺口：我们卡池 1127 张里 128 张没有官方键（**2025-07-30 快照之后**的新卡）⇒ 它们照原版
        /// 「无风味文本」处理（底板关掉），并且 `Loc` 会逐键出声一次。</summary>
        void BuildLoreText(Transform bg)
        {
            var def = FrontDef ?? Card;
            // ① 那行字：**官方 Lore**（没有 ⇒ 整块不亮，见下面 ③）
            _loreText = def != null ? Loc.Lore(def.Id) : null;
            if (bg == null) return;
            for (int i = bg.childCount - 1; i >= 0; i--) CollectionWindow.DestroySafe(bg.GetChild(i).gameObject);
            if (string.IsNullOrEmpty(_loreText))
            {
                _loreText = null;
                bg.gameObject.SetActive(false);
                return;
            }
            // ② 底板：**按阵营**选图（原版 `FlavourTextSO.GetClanFlavorBackground`）—— 认的是**当前前台**那张；
            //    换位收尾会重建本方法 ⇒ 阵营跟着换。⚠️ 原版 `m_PreserveAspect = 0`（实读）⇒ **拉伸**，别开 keepAspect。
            var tex = CardArt.FlavorBg(def != null ? def.Faction : null);
            if (tex != null)
                MenuDraw.Rect(bg, tex, new PxRect(LowerL, LoreBgT, LowerR, LoreBgB), "Image", QCdRow, null, false);
            else
                Debug.LogWarning("[CardDetail] 阵营「" + (def != null ? def.Faction : "?")
                               + "」没有风味底图（`CardArt.FlavorBg` 取不到）⇒ **只画字**（不静默）");
            // ③ 那行字
            // 🆕 **2026-10-12（A333 + A336③）**：上限 = 原版 `m_fontSizeMax`（**35** = 标称 `LorePx`，本来就对）·
            //   base = 原版 `m_fontSizeBase` = **36.0**。判据 = 本窗那一颗 `LoreText` 的 MB 实读
            //   `bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/MonoBehaviour_1866.json`
            //   （`m_text` 是那张卡的风味文本、`fs 35.0 · auto[10.0~35.0] · base 36.0 · 折行 1`；
            //   正本 §一 记的 `LoreText … fs35 hAlign=Right` 与 `fs` 这一格吻合 ⇒ 同一颗）。
            // 🆕 2026-12-29（会话473）：原版实拍字形比本仓 Label 低 8 屏幕 px（= 9.6 设计 px，同一字形相关 0.974）
            // ⇒ 菜单版把字框整体下移 `CardWinBox.LoreMenuInkDy`；框高/字号/auto 区间/换行全部不动（x 墨迹已逐列吻合）。
            var r = new PxRect(LoreL, LoreT + CardWinBox.LoreMenuInkDy, LoreR, LoreB + CardWinBox.LoreMenuInkDy);
            MenuDraw.Text(bg, r, _loreText, Color.white, "LoreText", LorePx, QCdText, LoreR - LoreL, 10f, LorePx, 36f, face: TmpFont.Face.LatinUi);
        }

        /// <summary>点第 `idx` 格 ⇒ **和前台那张两两换位**（原版 `CardDisplayWindow.ChangeCardPosition`，
        /// 253 行逐行读过 —— 判据全文 → 正本 §9·6）。
        /// **三个闸**（任一中就整个 return，什么都不做）：① 上一次没播完（`swappingCards`）·
        /// ② 点的是前台自己 · ③ 有 `Animation` 在播。
        /// ⚠️ 闸③ **本工程不适用** —— 原版那条摆位用的 `Animation` 我们没有（我们按 `CardFan` 的常量直接摆），
        /// 这一点是**如实说明的偏离**。
        /// 🔴 **2026-12-29（会话473 · 用户报「相关卡切换动画和原版有差异」）**：层级对调照原版是 `SetSiblingIndex`
        /// **两两互换**（**不是「提到最前」**），并且照原版 `ChangeCardPosition.c` 的**同步顺序**在点击那一拍就换完：
        /// 六条位姿补间 Join 进 Sequence 之后、**同一个同步调用里**紧接着两两互换 sibling，然后立刻起两条着色补间。
        /// 我们这套两张卡是各自的 MeshRenderer、前后由显式 **renderQueue** 决定 ⇒ 同一拍还要对调槽位记账
        /// （`_slotDefs` / `SlotViews`，保持 `SlotViews[0]` = 当前前台）并按新槽位 `CardFan.ApplyQueues`
        /// ⇒ **被点卡从动画第 0 帧起就画在最上层**、立刻是前台外观；旧前台从第 0 帧起在它下面变暗并向被点卡的槽位滑。
        /// ⛔ 旧实现把这四件放在 `FinishSwap`（位姿补间的 `OnComplete`）里 ⇒ 0.25 s 内旧前台仍拿高队列盖住新卡、
        /// 还保持前台外观，补间结束才突然翻层（`d4_swap1` 录屏 f28/f30 vs 原版 `orig_swap3` f25/f26）。
        /// ⚠️ 着色跟着换（原版 `ChangeCardPosition.c:203-221`）：去前台那张 0.65→白，让位那张 白→0.65，同一时长同一拍起步。
        /// ⚠️ `FinishSwap`（补间完成）只剩收尾：清 `_swapping`、重设 lore / 按钮、日志（带幂等闸，见那边）。</summary>
        public void SwapToFront(int idx)
        {
            if (_swapping)
            {
                Debug.Log("[CardDetail] 换位被挡：上一次还没播完（原版闸① `swappingCards`）");
                return;
            }
            if (idx <= 0 || idx >= Slots) return;                  // 闸②：点的是前台自己（位姿槽 0）
            var a = SlotViews[0]; var b = SlotViews[idx];
            if (a == null || b == null) return;
            _swapping = true;
            int swapSeq = ++_swapSeq;                              // 本次换位的代次（`FinishSwap` 只认它 —— 晚到 / 重复的回调空转，见那边幂等闸）

            // 🆕 **2026-10-25（执行代理 D · `D8`）：换位音 `CardMove`** —— 判据 = 原版
            //   `CardDisplayWindow__ChangeCardPosition.c:68-73`：`SetupTutorialObj` / `+0x150 = 1`（换位状态置真）
            //   **之后**、两条换位补间（`DOTween.Sequence`）**之前**，一声
            //   `SoundManager.Play2D(<soundOnCardSwap>, MixerType 0 = FX)`。本窗的根 MB 与战斗那扇**同一个 pid（2033）**
            //   ⇒ cue 名同 `CardDisplayWindow.SwapSoundCue`（`Battle/CardDisplayWindow.cs:249`，数据侧
            //   `Resources/animfx_sounds.json` 的 `CardMove`：4 个 clip）。
            //   ⚠️ **位置是判据的一部分**：⛔ 别挪到 `OnComplete`（那是 `CardSwapFinished`），也别挪到补间之后。
            //   播放口 = `WindowSounds.PlayFx`（`WFSoundPlayer` 挂 FX 组；参数与战斗那扇逐字同形）。
            WindowSounds.PlayFx(CardDisplayWindow.SwapSoundCue,
                                "[CardDetail] 换位音（原版 `soundOnCardSwap` → `CardMove`）");

            // 🔴 **2026-10-22（卡牌线 `T04`）：换位【一开始】就换「谁能溢出」。**
            //    原版 `CardDisplayWindow__ChangeCardPosition.c:75-79`（亲读）——
            //    `BasicCardUI__SetImageOverDraw(cardInFront, 0)` ⇒ 让位那张收回；
            //    `BasicCardUI__SetImageOverDraw(被点那张, 它的 useOverDraw)` ⇒ 新前台按**它自己的**卡表值决定。
            //    本窗这里只改「前台」那一轴（`ArtOverdraw`）；逐卡那一轴（`UseOverDraw`）在 `BuildCardStack`
            //    建卡时就按卡表定死了 ⇒ 两轴相与的结果与原版那句**同义**（逐卡为 0 的卡换到前台照样不溢出）。
            //    ⚠️ 位置就是这里（原版那两句在两条补间**之前**），⛔ 别挪进 `OnComplete`
            //    （原版 `CardSwapFinished` 只管 lore / 语音 / 颜色）。
            b.ArtOverdraw = true;     // 被点那张 → 即将成为前台
            a.ArtOverdraw = false;    // 让位那张 → `CardImageController` 状态 0

            var pa = a.transform.position; var pb = b.transform.position;
            float ra = a.transform.localEulerAngles.z, rb = b.transform.localEulerAngles.z;
            // 缩放跟着【槽位】走：被点那张 → 前台档（= 前台那张现在的**基础**缩放）；前台那张 → 让位的槽位档。
            // 🔴 **取 `BaseScale`、⛔ 不是 `localScale.x`** —— `localScale` 含高亮系数（`_hlMul`），
            //    而 `TweenPose` 的 `scale` 形参正是写 `_baseScale` 的那一个（同 `SetPose`）。
            float sa = a.BaseScale, sb = b.BaseScale;

            // 六条 tween 全用同一个时长（原版 `relatedCardSwapTime` = 0.25s）：
            // 被点那张 → 前台位；前台那张 → 被点卡的槽位。
            //
            // 🔴 **2026-10-24（`A11` · 铁律 5 就地订正）：位姿补间从 `CardTween.ToPose` 换成 `CardView.TweenPose`。**
            //   判据 = `Core/CardView.TweenPose` 的 doc（`T04`）：`CardTween.ToPose` 是
            //   `DOMove/DOLocalRotate/DOScale`，**直写 `transform.localScale`**，而本类的缩放是
            //   「**基础缩放 × 高亮系数**」（`BaseScale` / `ApplyScale`）⇒ 补间期间 `_baseScale` 一直停在
            //   **原槽位**的值上：换位一结束，任何一次 `SetPose`（重排 / 切分辨率）或 `SetHighlightScale`
            //   都会把卡**弹回旧缩放**（静默；图上只表现为「换位后位置对、大小不对」）。
            //   战斗侧同名逻辑 `Battle/CardDisplayWindow.cs` 早已在 `T04` 改掉，**本窗一直挂着**（账在
            //   `资料/普查产出_1024/A3_手牌卡面五件.md` §六）⇒ 本笔收口。
            //
            //   🔴 **ease 的约定在两个入口上是【反】的（⛔ 别对调）**：
            //     · `CardTween.ToPose` = 一个 Sequence + 3 条 Join ⇒ 只能传 **`Linear`**
            //       （Sequence 的 ease 是整条时间轴的：传别的 = 在子补间的 OutQuad 之上再弯一次）；
            //     · `CardView.TweenPose` = **单条** `DOTween.To`（每帧经 `SetPose` 写）⇒ 传 **`OutQuad`**
            //       （= 原版那三条单补间各自吃的 `DOTween.defaultEaseType` = 6）。
            //   判据：原版 `CardDisplayWindow__ChangeCardPosition.c` 全文一个 `DOTween.Sequence()` + 六条
            //   `Join`、**没有** `SetEase`（`grep SetEase` 0 命中）⇒ 每条子补间各走默认 OutQuad
            //   （`DOTween.dll` 反编译：`Sequence.Setup` 把序列自己的 `easeType` 硬编码成 `Linear`、
            //   `DoApplyTween` 在 Linear 时整段跳过缓动；`Tweener.Setup` 才取 `DOTween.defaultEaseType`）。
            //   改坏法：这里退回 `Linear` ⇒ 半程位移 0.5（OutQuad = 0.75）；退回 `CardTween.ToPose(…, OutQuad)`
            //   ⇒ 0.9375（二次弯曲）。
            //
            //   ⚠️ **`pos` 是【局部】位**（`TweenPose` 同 `SetPose`）：两张卡各自挂在自己的位姿节点下
            //   （`MenuDraw.Node`）⇒ 目标**世界**位必须经**目标卡自己的父件**反算回局部。
            //   今天父件是纯平移（rotation / scale 恒等）⇒ 与直接传世界位等价，但⛔ 别因此省掉这一步
            //   （父链一有旋转/缩放就分家 —— 同 `CardView.TweenPose` doc 里那条 ⚠️）。
            Vector3 pbInB = b.transform.parent != null ? b.transform.parent.InverseTransformPoint(pa) : pa;
            Vector3 paInA = a.transform.parent != null ? a.transform.parent.InverseTransformPoint(pb) : pb;

            void FinishSwap()
            {
                // 🔴 2026-12-29（会话473）：`FinishSwap` 现在**只做补间收尾**（原版 `CardSwapFinished` 的 lore / 语音 / 眼睛钮刷新）。
                //    层级（sibling 两两互换）、槽位记账（`_slotDefs` / `SlotViews` 对调）、渲染队列重排（`CardFan.ApplyQueues`）
                //    已照原版 `ChangeCardPosition.c` 挪到 `SwapToFront` 的**同步段**（下面 ③，和两条着色补间同一拍起步）。
                //    ⛔ 别搬回这里：放进位姿补间的 `OnComplete` ⇒ 0.25 s 里旧前台仍拿高队列盖住被点卡、还保持前台外观，
                //       补间结束才突然翻层（用户报的差异；原版 `orig_swap3` f25 第一帧被点卡已在上层）。
                //    ⛔ 也别两处都写：同一对卡换两次 = 原样复原。
                //    幂等闸：`ResetFanState` / `Build` 已复位 `_swapping`、已收尾过一次、或这是上一代换位晚到的旧回调 ⇒ 直接 return。
                if (!_swapping || swapSeq != _swapSeq) return;
                _swapping = false;
                // 收尾（原版 `CardSwapFinished`）：开闸（上面那一句）· 更新前台指针（槽位记账上面 ③ 已同步换过）·
                // **重设 lore**（`SetCardLore`，认 `FrontDef` = 新前台）· **重设语音 / 眼睛钮**（`SetCardVoiceOver` 那两条）。
                BuildLoreText(Find(transform, "FlavourTextBG"));
                RefreshLore();
                RefreshButtons();
                Debug.Log("[CardDetail] 换位完成：前台现在是「" + (FrontDef != null ? FrontDef.Name : "?")
                        + "」（收尾重设了 lore / 语音 / 眼睛钮 —— 原版 `CardSwapFinished`）");
            }

            // ① 被点那张 → 前台位（六条位姿补间的前三条。`FinishSwap` 挂在它身上：原版换位收尾 `CardSwapFinished` 也等这段补齐跑完）
            var twB = b.TweenPose(pbInB, ra, sa, SwapTime, DG.Tweening.Ease.OutQuad);
            if (twB != null) twB.OnComplete(FinishSwap); else FinishSwap();   // 兜底：`TweenPose` 在 `duration<=0` 时返回 null（此时下面 ③ 的层级 / 槽位 / 队列仍照常同步换好）
            // ② 前台那张 → 被点卡的槽位（后三条。同上：单条补间 ⇒ `OutQuad`，⛔ 不是 Sequence 的 `Linear`）
            a.TweenPose(paInA, rb, sb, SwapTime, DG.Tweening.Ease.OutQuad);

            // ③ 🔴 **同步 · 第一帧就生效：把「谁在前台、谁画在最上层」当场换过来。**
            //    判据 = 原版 `CardDisplayWindow__ChangeCardPosition.c`：六条位姿补间 `Join` 进 `Sequence` 之后、**同一个同步调用里**
            //    （⛔ 不在 `OnComplete` 里！）紧接着 `GetSiblingIndex(旧前台a)` / `GetSiblingIndex(被点卡b)`、
            //    `a.SetSiblingIndex(旧b)`、`b.SetSiblingIndex(旧a)` 两两互换，然后立刻对 b、a 各起一条着色补间（vtable+600）。
            //    原版 UGUI 的绘制前后看 sibling 序 ⇒ 被点卡第 0 帧起就在最上层。我们这套两张卡是各自的 `MeshRenderer`、
            //    前后由**显式 renderQueue** 决定（见 `CardFan.ApplyQueues`）⇒ 同一拍还要对调槽位记账并按新槽位重排队列，
            //    否则被点卡仍带着原来那个较低的号、0.25 s 里从旧前台底下钻出来（`d4_swap1` f28/f30）。
            //    `ArtOverdraw` 已在上面按「b 接前台 / a 让位」开/关（原版 `SetImageOverDraw` 那两句）⇒ 新前台的压框层从这一拍起就在上层。
            int ia = a.transform.GetSiblingIndex(), ib = b.transform.GetSiblingIndex();
            a.transform.SetSiblingIndex(ib);
            b.transform.SetSiblingIndex(ia);
            // 记账：两个**位姿槽**上的卡对调（前台永远是位姿槽 0；被点卡自此刻起就是「前台那张」＝ `SlotViews[0]` / `FrontDef`）
            var td = _slotDefs[0]; _slotDefs[0] = _slotDefs[idx]; _slotDefs[idx] = td;
            var tv = SlotViews[0]; SlotViews[0] = SlotViews[idx]; SlotViews[idx] = tv;
            // 🔴 **队列必须按【新的槽位】重排**（sibling 序换了、我们这套的前后由渲染队列决定）
            //    —— 不重排的话「刚换到前台的那张」还带着原来那个较低的号、会被身后的卡盖住。
            //    ⚠️ 也必须排在下面两条 `TweenTint` **之前**：`TweenTint` 起步的 `SetTint(from)` 与逐帧着色写的是
            //    「当前 sharedMaterial」；`CardView.StampQueue` 换队列时会换上 `(源材质, 新队列)` 的另一份克隆
            //    ⇒ 先换队列再 `SetTint(from)`，起步色才落在新队列那份材质上（不会闪一帧旧克隆里的陈色）。
            CardFan.ApplyQueues(SlotViews, SlotCount, QCardStack);

            // ④ 着色跟着换（原版 `ChangeCardPosition.c:203-221` 那两条 tween：紧随 sibling 互换之后、同一时长同时长起步）：
            //    去前台那张：从它原来的相关卡色 `cardInBackGroundColorTint`(0.65) → 前台白 (1,1,1,1)；
            //    让出前台那张：从白 → `cardInBackGroundColorTint`(0.65)。两条都吃 OutQuad（`CardFan.TweenTint`）。
            CardFan.TweenTint(b, CardFan.BackTint, CardFan.FrontTint, SwapTime);
            CardFan.TweenTint(a, CardFan.FrontTint, CardFan.BackTint, SwapTime);
            Debug.Log($"[CardDetail] 换位：第 {idx} 格 ⇄ 前台（{SwapTime}s = 原版 `relatedCardSwapTime`；层级 / 槽位 / 队列已在点击这一拍同步互换）");
        }

        /// <summary>这张卡**能不能「创建副本」（合成）** —— 决定那块面板建不建。
        ///
        /// 🔴 **2026-09-27 用户指出：`special` 那批不能合成**。而那 50 张**不是「第五档稀有度」**，
        ///   是 **防御卡 39 + 药剂卡 6（`Combat Elixir`）+ 秘仪 5（`Secret`）** 在源数据里
        ///   **没有稀有度被塞的占位值**（`cards_engine.json` 实测：`special` 全是 `type=defence/tactic`）。
        ///   ⇒ **判据 = 稀有度是不是那四档之一**（与 `WildcardIconFor` 同一张表）。
        ///
        /// ⚠️ **原版运行时长什么样，关服查不到**（可能整块隐藏、也可能是个灰掉的按钮）
        ///   ⇒ 这里选**整块不建**，**不造一个假的禁用态**（同 `CLAUDE.md`「宁可没有，不可错着显示」）。
        ///   真要改成「建出来但点不动」是一行的事 —— 先把口径记在这儿。</summary>
        internal static bool Craftable(string rarity)   // ⚠️ `internal`：`CardProgress.CanCraftCard` 要转发它（同一条判据只留一处）
        {
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "common": case "rare": case "epic": case "legendary": return true;
                default: return false;
            }
        }

        // ---- ① 创建副本 ----
        /// <summary>万能卡图标 —— **四档稀有度各一张**（原版图集 `40k_general_wildcard_*_small`）。
        /// 🔴 **稀有度是四档**（`common/rare/epic/legendary`）—— 卡池里那个 `special`
        ///   （**防御卡 39 + 战术卡 11**，`cards_engine.json` 实测）**不是第五档**，
        ///   是「这张卡没有稀有度」被源数据塞了个占位值（2026-09-27 用户指出、逐条核过）。
        /// 🔴 **判据只此一处** —— 通配符计数条（`BuildWildcards`）与「创建副本」按钮的图标（`BuildCrafting`）共用它。</summary>
        static readonly string[] WildcardIcons =
        {
            "40k_general_wildcard_common_small", "40k_general_wildcard_rare_small",
            "40k_general_wildcard_epic_small",   "40k_general_wildcard_legendary_small",
        };

        /// <summary>🆕 **2026-10-18**：与 <see cref="WildcardIcons"/> **逐下标对应**的稀有度键
        /// （计数条那 4 格的数字现在读**真库存** `CardProgress.Wildcards(rarity)`，不再是写死的 `99`）。
        /// ⚠️ 两个数组的次序**必须同序** —— 改一个就要改另一个（下面 `BuildWildcards` 按下标同时用）。
        /// 🔴 **2026-10-24**：它同时是「稀有度 → 原版 `craftVFXs` 的 1 基 rarity」的**唯一判据**
        /// （<see cref="CraftRarityIndex"/>）—— ⛔ 别在调用点另写一份 switch。</summary>
        internal static readonly string[] WildcardRarities = { "common", "rare", "epic", "legendary" };   // ⚠️ `internal`：`CardProgress.Wildcards(army,rarity)` 用它判「这一档有没有通配符定义」

        /// <summary>稀有度键 → 原版 `CraftingPanel.craftVFXs[]` 的 **1 基 rarity 号**
        /// （1=Common · 2=Rare · 3=Epic · 4=Legendary）。认不出（`special` / 空）⇒ **0**。
        ///
        /// <para>判据（只此一处）：<see cref="WildcardRarities"/> 的下标 + 1。原版那张表的键就是
        /// `UpgradeFXByRarity.rarity`（场景 `MainMenu Warpforge.unity` 的 `craftVFXs[]`，逐行实读 →
        /// `WarpforgeUiEffect.WildcardCraftPrefab` 的文件头 ①）。`special` 那一档原版**不能合成**
        /// （<see cref="Craftable"/> 只放行四档，2026-09-27 用户指出）⇒ 走不到这里。</para></summary>
        static int CraftRarityIndex(string rarity)
        {
            return System.Array.IndexOf(WildcardRarities, (rarity ?? "").ToLowerInvariant()) + 1;
        }

        /// <summary>按稀有度取万能卡图标。**认不出时返回原版 prefab 的默认那张** ——
        /// 原版 `Craft/WC icon` 的 `m_Sprite` 存的就是 `40k_general_wildcard_epic_small`，
        /// 而 `CraftingPanel` 上有 `wildcardIcon` / `wildcardSprites` 两个字段
        /// ⇒ **运行时是脚本按卡换的**；**防御卡那 39 张运行时画哪张，关服查不到**
        /// ⇒ 不猜，用 prefab 的原值，并如实说出来。
        /// <para>🔴 **2026-10-18：本函数当前【没有生产调用点】**（出声、不静默）—— 用户当天拍板
        /// 「创建副本按钮去掉数字，只留『创建副本』四个字」⇒ `BuildCrafting` 里那颗 `Craft Icon` 不建了。
        /// **留着而不是删掉**：它是「按卡的稀有度选万能卡图标」这**一条判据的唯一一份**（连同
        /// <see cref="WildcardIcons"/> 的同序约定），原版那颗钮将来若要恢复（判据 rect 记在
        /// `资料/普查产出_1018/W5_升级与副本_落地.md` §4）就照它建回来；⛔ 别再另写一份 switch。</para></summary>
        static string WildcardIconFor(string rarity)
        {
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "common":    return WildcardIcons[0];
                case "rare":      return WildcardIcons[1];
                case "epic":      return WildcardIcons[2];
                case "legendary": return WildcardIcons[3];
                default:          return WildcardIcons[2];   // = prefab 原值（`_epic_small`）
            }
        }

        void BuildCrafting(Transform panel)
        {
            // 🆕 2026-12-29：面板底图按运行原版实测高度 256 画（模板 263.73 → 原版运行实拍更矮），位置见文末 ShiftPanelDown(+57)。
            var p = PanelBox(panel, "Crafting Panel", CraftT, CraftB, CraftRuntimeH);
            // 🔴 **2026-10-18 用户拍板：这一块的两句英文改中文** —— 走**官方本地化表**那两条（⛔ 不写死字面量）：
            //   `MenuDeck/Craft/CraftDescription` = **「创建这张牌的副本」** ·
            //   `MenuDeck/Craft/CraftCost` = **「这将消耗一个通配符」**（判据 = `Resources/official_loc_13lang.json`
            //   的 `zh` 列，2026-10-18 现读；`Loc.T` 那三档兜底的最后一段就是这张表）。
            //   ⚠️ 中文串传 `Face.Cjk`（同本文件「将此张牌降级或升级」那一处）—— 混排兜底虽然也画得出汉字，
            //   但字号是按 `ActualFace` 的 em 换算的 ⇒ 纯中文串走 CJK 面才与本仓其它中文同一档。
            // 🆕 **2026-10-26（批次 4 · F7 · 任务 ①）：这颗钮还有第二种用途** —— 原版
            //   `CraftingPanel.ArtStyleChanged`（`out_cpp2il_dev_ilspy/CraftingPanel.cs:558-620` 逐句）在
            //   「当前看的是**还没解锁的异画**」时把 title 换成 `MenuDeck/Craft/CraftAlternateArt`、
            //   置 `willCraftAlternateArt = true`，点下去走 `CardServices.CraftAlternateArt`（扣通配符 + 发奖励）；
            //   而 `TryCrafting`（`:641`）在 `willCraftAlternateArt == false` 时才做「传奇确认」那道闸。
            //   ⚠️ 描述行**不换**成 `MenuDeck/Craft/CraftAlternateCantCraft`：原版那一支只在「**没拥有原卡**」时换
            //      （`ArtStyleChanged` 里的 `HasItem(originalCard)` 为假），而本工程拥有数是「给足」口径
            //      （任何 id ≥ 1）⇒ 那一支在本项目走不到（如实标，⛔ 不假装它存在）。
            bool willCraftAltArt = AltStyleIndex > 0 && Card != null
                                   && HasAltArtStyle(Card.Id) && !CardProgress.IsAltArtUnlocked(Card.Id);
            Title(p, "Crafting Title", Loc.T(willCraftAltArt ? "MenuDeck/Craft/CraftAlternateArt"
                                                             : "MenuDeck/Craft/CraftDescription"),
                  1307.5f, 165.17f + CraftTextInkDy, 1726f, 244.29f + CraftTextInkDy, 42f, TmpFont.Face.Cjk);
            var b = new PxRect(1384f, 244.29f, 1654f, 304.95f);
            // ⚠️ `UI_Button_Mulligan` **不是九宫格图**（实读 `Sprite/UI_Button_Mulligan.json`：`m_Border = None`，
            //    图 410×124）—— 原版标 `type=Sliced` 但**没有 border 就等于拉伸** ⇒ 我们直接走 `Rect`。
            //    （走 `Nine` 会吐一串「border 比图还大，退回单块」的警告，而结果一样。）
            var craftBg = MenuDraw.Rect(p, CardArt.MenuUi("UI_Button_Mulligan"), b, "Craft Bg", QCdRow);
            // 🆕 **2026-12-29（会话473 · 用户报「自定义『创建副本』文字叠在原版按钮上、原版该处是 1 + 绿色通配符图标」）**：
            // 2026-10-18「去掉数字只留创建副本四个字」的自定义已按**运行中的原版截图** `orig_03/orig_07`（1600×900）撤回：
            //   · 原版那颗钮里显示的是白字「1」（x≈1243..1254, y≈267..286 屏幕）＋ 一张略歪的绿色通配符卡图
            //     （x≈1257..1304, y≈247..304，顶端/底端略探出金框）；没有「创建副本」四个字。
            //   · `Craft Text` 判据 = 原版 `MonoBehaviour_1782`（GO `Button Text`，父链 `Craft/Content/Crafting Panel/…`）：
            //     m_text="1" · fs **40** · auto[10,40] · base **12** · **Right/Capline**（h=4, v=8192）· NoWrap · 白。
            //     它的 RT = 相对 Craft 左上锚 (61.4425,−30.3284)、sd(122.885,50.657) ⇒ 模板绝对 rect **1383.96,249.22→1506.845,299.88**。
            //     ⚠️ 旧实现（2026-10-18 前）只按居中 40px 画、没有 Right/Capline，位置也不对 —— 这次照原版对齐三件一起接。
            var rPrice = new PxRect(1383.96f, 249.22f, 1506.845f, 299.88f);
            var priceLb = MenuDraw.Text(p, rPrice, "1", Color.white, "Craft Text", 40f, QCdText,
                                        rPrice.W, 10f, 40f, 12f, face: TmpFont.Face.LatinCardBody);
            if (priceLb != null)
            {
                priceLb.SetWrapping(false);                                  // m_TextWrappingMode = 0 (NoWrap)
                MenuDraw.AlignRight(priceLb, rPrice);                        // m_HorizontalAlignment = 4 (Right)
                MenuDraw.SetVAlign(priceLb, Label.VAlign.Capline, rPrice);   // m_VerticalAlignment = 8192 (Capline)
            }
            //   · `Craft Icon` 判据 = 原版 `WC icon` 的 RT（`RectTransform_1190`，父 `Craft`）：
            //     anchor 左上 · aPos(122.885,−30.328) · sd(147.115,50.657) · pivot(0,0.5) · **m_LocalScale=1.5** ·
            //     Image `Simple + preserveAspect`（`40k_general_wildcard_<稀有度>_small`，原生 41×51）。
            //     1.5 倍后 RT = x 1506.842→1727.514 · y 236.558→312.545（模板位）；按高度 75.985 等比 ⇒ **实绘 61.085×75.985**，
            //     贴 RT 左缘（pivot 缩放）⇒ 模板 rect **1506.842,236.558→1567.927,312.543**。
            //     + 面板位移 57 ⇒ 屏幕 x≈1255.7..1306.6、y≈244.6..308.0 —— 与原版实拍绿色卡图逐边吻合（旧实现漏了 ×1.5）。
            //     图标提到 `QCdText`（> 按钮底 `QCdRow`），不赌同队列顺序。稀有度 → 图标只走 `WildcardIconFor` 那一份表。
            const float craftIconX = 1506.842f, craftIconY = 236.558f, craftIconW = 61.085f, craftIconH = 75.985f;
            MenuDraw.Rect(p, CardArt.MenuUi(WildcardIconFor(Card.Rarity)),
                          new PxRect(craftIconX, craftIconY, craftIconX + craftIconW, craftIconY + craftIconH),
                          "Craft Icon", QCdText, null, true);
            // 🔴 **2026-10-18（A1126 · A1 档）**：这一处原来**没传 autosize 实参** ⇒ 固定 40px。
            //   判据 = 逐颗现读原版那一颗（`bundle_scenes_scenes_mainmenuwarpforge`，按 `m_text` 认人：
            //   `MonoBehaviour_1830.json` ← `RectTransform_1501` ← GO `Explanation`，本窗是**场景对象**、不是 prefab）：
            //   `'This will consume a wildcard'` · `m_fontSize` **40.0** · `m_fontSizeBase` **36.0** ·
            //   **`m_enableAutoSizing = 1`** · `m_fontSizeMin` **10.0** · `m_fontSizeMax` **40.0** ·
            //   对齐 `Center/Middle` · **`m_TextWrappingMode = 1`**（折行）⇒ 与本处传 `wrapPx` 同档。
            //   ⚠️ 原版那一颗的 `m_SizeDelta = (0,0)` + 祖先链上 `m_LocalScale = (0,0)`（动画/隐藏态）
            //   ⇒ **原版框宽量不到**，本处的 `1307.5 → 1726`（418.5）**是我们摆的**（铁律 3：查不到就说查不到）。
            //   ✅ **2026-10-12（A1699）就地订正（铁律 5）**：本处原来记着「这条调用**当前没有生产路径**
            //   …… `BuildCrafting` 全库**零调用点**」—— **已过期**：两块面板按用户 2026-10-12 的口径恢复，
            //   `Build()` 里现在会调 `BuildCrafting`（稀有度可合成的卡）⇒ **这一句是活的**，
            //   `Editor/ShellScene.cs` 那条「读源码文本」的静态断言之外，本处现在也走得通了。
            //   📌 也一并销掉那句「『要恢复：把下面那两行注释掉的条件去掉即可』与现状不符」——
            //   恢复**已经做完**，那句话（连同它指出的事实）都不必再留。
            // 🔴 **2026-10-18 就地订正（铁律 5 · 用户当天拍板「照参考图那样布置两块面板」）**：
            //   本行原来印的是 `This will consume a wildcard  Not implemented in this build*`
            //   （2026-10-12「只出声、不做机制」那版留下的标识）。**那个前提已经不成立**：
            //   创建副本现在是**真做**的（扣通配符 + 拥有数 +1 + 落盘，见 `DoCraft`）⇒ **原样印回原版文案**。
            //   判据：原版 TMP `MonoBehaviour_1830.json`（GO `Explanation`）= `'This will consume a wildcard'` ·
            //   `fs 40 · auto[10~40] · base 36 · 折行 1`；本地化键 `MenuDeck/Craft/CraftCost` 同文。
            //   ⛔ 别再把 `*` 缀回来 —— 那个记号是「本版未实现」，现在实现了还缀着就是**反向的谎**。
            //   ⚠️ 框宽 `1307.5 → 1726`（418.5）**是我们摆的**（原版那一颗 `m_SizeDelta=(0,0)` +
            //   祖先链 `m_LocalScale=(0,0)` ⇒ **原版框宽量不到**，铁律 3：查不到就说查不到）。
            // 🆕 **2026-10-18（用户拍板）：文案改中文** —— 走**官方本地化键** `MenuDeck/Craft/CraftCost`
            //   （zh 列 = **「这将消耗一个通配符」**；与上面那条 title 同一张表、同一套取法）。
            //   ⚠️ **四档 TMP 实参逐值不动**（`wrap 418.5 · min 10 · max 40 · base 36` —— 判据仍是原版那一颗
            //   `MonoBehaviour_1830.json`，见上）；只把 `face` 换成 `Cjk`（中文串，理由同 title 那一处）。
            MenuDraw.Text(p, new PxRect(1307.5f, 315.5f + CraftTextInkDy, 1726f, 378.79f + CraftTextInkDy),
                          Loc.T("MenuDeck/Craft/CraftCost"),
                          Color.white, "Craft Explanation", 40f, QCdText,
                          1726f - 1307.5f, 10f, 40f, 36f, face: TmpFont.Face.Cjk);
            MenuDraw.Rect(p, CardArt.MenuUi("40K_generic_bt_info"), new PxRect(1740.65f, 161.91f, 1782f, 203.26f),
                          "Craft Info Icon", QCdRow, null, true);
            // 🔴🔴 **2026-10-24 改判（主对话裁定 · 铁律 5 就地订正）**：本段原来的口径是
            //   2026-10-18 用户那句「**点击副本，但是不起作用**」⇒ 空实现 + `Interactable` 恒 `true`。
            //   现行口径 = **「请求 + 特效」一起做**（判据 → `资料/任务线/特效线/任务总表.md` 那条
            //   「锻造按钮的完整链路」）：**⛔ 不合成却播特效 = 假反馈** ⇒ 点一下要**真发合成请求**
            //   （`DoCraft`：扣 1 张同稀有度通配符 + `owned +1`，**不动货币** —— 单机资源固定 2000），
            //   **同一拍**再播原版 `craftVFXs` 那两件（见 `OnCraftClicked` / `PlayCraftVfx`）。
            //   ⇒ 可交互度**回到原版 `CraftingPanel__CheckButtons.c` 的判据**：
            //     `interactable = CheckForCardCrafting(...)`（**有同稀有度通配符才可点**）。
            //   ⚠️ **按钮音照旧保留**：用户 2026-10-18 追加「这个继续保留音效啊」；cue 归真 =
            //     原版 `…/Crafting Panel/Content/Craft` 的 `m_onClickSound = ButtonClick Positive`
            //     （音效线缺口 `AUD` §三 B2）。
            var craftHit = Hit(p, "CraftHit", b, () => { OnCraftClicked(); }, QCdHit, craftBg, "UI_Button_Mulligan",
                              clickCue: WindowSounds.PositiveCue);
            var craftWb = craftHit != null ? craftHit.GetComponent<WindowButton>() : null;
            if (craftWb != null)
            {
                // 原版 `CheckButtons`：没有通配符 ⇒ `Selectable.interactable = false`（灰掉、点不派发）。
                // 🆕 **2026-10-26（F7）**：从「只看稀有度」升成 **`(army, rarity)` 精确 → 同阵营兜底 → `CanCraft()` 闸**
                //   三件 —— 判据 = `CardServices__CheckForCardCrafting.c` 的两支（逐句见
                //   `CardProgress.MatchWildcard` / `CardProgress.CanCraftCard` 的注释）。
                //   ⚠️ 兜底命中（`Fallback = true`）时 `Craftable` 仍是 `false` = 原版那句 `return false`
                //      （面板照样建、钮灰着）；`Found = false` 才是原版的「整块 `SetActive(false)`」。
                var wm = CardProgress.MatchWildcard(Card.Faction, Card.Rarity);
                bool canCraft = CardProgress.CanCraftCard(Card) && wm.Craftable;
                craftWb.Interactable = canCraft;
                craftWb.playClickSound = true;    // 用户 2026-10-18 追加：**保留按钮音**（⛔ 别再关掉）
                if (!canCraft)
                    Debug.Log("[CardDetail] 「" + (willCraftAltArt ? "合成异画" : "创建副本") + "」那颗钮 = **不可交互**（"
                            + (CardProgress.CanCraftCard(Card) ? "" : "`CanCraft()` 闸不放行；")
                            + (wm.Craftable ? "" : "「" + Card.Faction + "/" + Card.Rarity + "」通配符 0 张"
                                              + (wm.Fallback ? "（同阵营兜底命中 `" + wm.Rarity + "` 那一桶 " + wm.Count
                                                               + " 张 —— 原版兜底同样**不让合成通过**）" : "")
                            )
                            + "）—— 判据 = 原版 `CraftingPanel__CheckButtons.c` 的 `set_interactable(CheckForCardCrafting())`");
            }
            else Debug.LogWarning("[CardDetail] 「创建副本」那颗钮的 `WindowButton` 拿不到 ⇒ "
                                + "**「请求 + 特效」没落地**（不静默）");
            // 🆕 2026-12-29：整块（底板/标题/钮/价格/图标/说明/书本图标/命中区）按运行原版实测下移 57 设计 px。
            // ⚠️ 必须排在所有子件建完之后（同旧 ShiftPanelDown 的口径）：挪父节点 = 子件相对位已定，一起走。
            // 🆕 会话474：有异画（第三块面板激活）⇒ 原版三块都停在模板位、不下移（`RuntimePanelDy` 返回 0）；无异画才下移 57。
            ShiftPanelDown(p, CraftT, CraftB, RuntimePanelDy(CraftRuntimeDy));
        }

        // ---- ② 升级 ----
        void BuildUpgrade(Transform panel)
        {
            // 🆕 2026-12-29：运行原版实测底图可见高约 253（模板 261.62）；位置见文末 ShiftPanelDown(+172)。
            var p = PanelBox(panel, "Upgrade Panel", UpgT, UpgB, UpgradeRuntimeH);
            // 🆕 **2026-10-18（用户拍板「照参考图那样布置两块面板」）**：内容照原版装进 `Content` 节点。
            //   原版字段表（`d:/2/tools/decomp_full/UpgradePanel__CheckUpgradeRequirements.c`）：
            //     `+0x30 Content` · `+0x38 No Upgrade Warning` · `+0x40` 那颗钮；`:113-119` 三行 =
            //     `SetActive(Content, next != null)` / `SetActive(No Upgrade Warning, next == null)` / 满级 return。
            //   🔴 **2026-10-18 当天第二轮改判（见本函数末尾那一大段）**：用户把一颗钮改成「降级 / 升级」两颗
            //   ⇒ **`Content` 改为常显**（满级时还得点得到「降级」），**`No Upgrade Warning` 仍只在满级露**
            //   但文字挪到空出来的 `Explanation` 那一行。⛔ 别再照原版那条「满级 ⇒ `Content` 整组关」改回去。
            var content = MenuDraw.Node(p, "Content", new PxRect(PanL, UpgT, PanR, UpgB));
            int lv = CardProgress.Level(Card.Id);
            bool maxed = lv >= CardProgress.MaxLevel;
            bool minned = lv <= 1;
            // 🆕 **2026-10-18（用户当天拍板，逐字）**：「**上面的文字『将此张牌升级至等级x』改为『将此张牌降级或升级』**」。
            //   ⚠️ 这句**是用户指定的文案、原版没有** ⇒ 用**字面量**（⛔ 不往 `official_loc` 里塞键，也别再去
            //   `MenuDeck/Craft/Upgrade` 那条链里取 —— 那条原版词条已被这句话**取代**，不是「暂时没本地化」）。
            //   `face: Face.Cjk` = 纯中文串走本仓默认那一面（见 `Title` 的 `face` 形参注释）。
            Title(content, "Upgrade Title", "将此张牌降级或升级",
                  1307.5f, 437.28f, 1726f, 515.77f, 41.4f, TmpFont.Face.Cjk);
            // 🆕 **2026-12-29（会话473 · 用户报「原版升级面板上方只有装饰/书本图标，没有『将此张牌降级或升级』这行字」）**：
            // 运行原版 `orig_03/orig_07` 右下那块面板：按钮带上方 **整片暗红留白 + 只有右上书本图标**，没有任何标题文字
            // （`Melee/Ranged...` 是另一个代理已处理的 TutorialObjs，不在这一行）。这句是 2026-10-18 的自定义文案、**原版没有**
            // ⇒ 正常显示一律隐藏。节点仍建着但 `activeSelf=false`：`TitleOf("Upgrade")` 读取口与旧账的节点存在性不受影响，
            // 画面一像素都不画。
            var upTitleNode = content.Find("Upgrade Title");
            if (upTitleNode != null) upTitleNode.gameObject.SetActive(false);
            // ============================================================ 🆕 2026-10-18：**一颗钮 → 两颗并列**
            //
            // 用户原话：「下面的按钮从**一个按钮改为两个『降级』『升级』并列**，可以点击这两个按钮实现卡框的
            //   降级和升级」。
            // 🆕 **2026-12-29（会话473 · 运行原版实测）**：旧几何「单颗 Upgrade 钮那条带 1384..1654.38 × 524.96..585.31
            //   对半分 + gap36」→ 每颗只 117.19×60.35，屏幕上 98×48 px，比原版窄一大截（自设档，原版没有这个折半）。
            //   原版 `orig_03/orig_07` 右下实测：两颗**等大宽钮**，金/灰框 x1112..1261 与 1271..1419（屏幕 px）、
            //   y582..630；中心 x1186.5 / 1345.0 关于面板中心 1265.8 对称。反推设计 rect = **宽181.8 · 间隙9.4**
            //   （UI_Button_Mulligan 可见框比 rect 左右各内收约0.7..2px，同 D4 当前金/灰框实测），
            //   垂直模板 y524.96..586.51（+ 总位移172 ⇒ 屏幕可见 582..630）。
            //   文字：原版按钮字墨 y595..621（高27屏幕 px，D4 旧36px字只有24px）⇒ **40px**、整体相对钮心偏下约1.6px；
            //   我们的 Label 在36px时比钮心偏上约2.5px ⇒ 文字框另加 `UpgLabelInkDy` 下移补偿（实测差，不是本地化行数）。
            float totalW = UpgBtnW * 2f + UpgBtnGap;                      // 373.0
            float x1 = (PanL + PanR) * 0.5f - totalW * 0.5f;              // 1332.5
            var bd = new PxRect(x1, UpgBtnT, x1 + UpgBtnW, UpgBtnB);      // 降级：1332.5 .. 1514.3
            var bu = new PxRect(bd.x2 + UpgBtnGap, UpgBtnT, x1 + totalW, UpgBtnB);   // 升级：1523.7 .. 1705.5
            var bdText = new PxRect(bd.x1, bd.y1 + UpgLabelInkDy, bd.x2, bd.y2 + UpgLabelInkDy);
            var buText = new PxRect(bu.x1, bu.y1 + UpgLabelInkDy, bu.x2, bu.y2 + UpgLabelInkDy);
            // ⚠️ **`Interactable` 必须排在 `Hit(...)` 之后**（`Hit` 内部才 `Bind` 那颗画出来的底图）：
            //   `GrayTargets()` = 四组去重（`_nine` + `target` + 本钮子树 + `TintOn`），而 `target` 是 `Bind` 才设的
            //   ⇒ 排在前面，头一次 `RefreshGray()` 只灰到那颗**透明的命中区 quad**、`GrayedForTest` 随即为真
            //   ⇒ 后面再设都早退 ⇒ **画面上一像素都不变**（静默）。同族先例 `Shell/CampaignRewardWindow.cs`。
            //
            // ① **降级**：`SetLevel(level−1)`（下限 1）⇒ 重画 ⇒ 卡框降一档；**等级 = 1 时置灰**（用户口径）。
            var downBg = MenuDraw.Rect(content, CardArt.MenuUi("UI_Button_Mulligan"), bd, "Downgrade Bg", QCdRow);
            var downHit = Hit(content, "DowngradeHit", bd, () => { DoDowngrade(); }, QCdHit, downBg,
                              "UI_Button_Mulligan", clickCue: WindowSounds.PositiveCue);
            MenuDraw.Text(downHit, bdText, "降级", Color.white, "Downgrade Text", 40f, QCdText);
            var downWb = downHit != null ? downHit.GetComponent<WindowButton>() : null;
            if (downWb != null)
            {
                downWb.Interactable = !minned;
                if (minned)
                    Debug.Log("[CardDetail] 「降级」那颗钮 = **不可交互**（已经是 1 级 = 最低档；"
                            + "用户 2026-10-18 口径：最低级**不提示**、只把钮灰掉）");
            }
            else Debug.LogWarning("[CardDetail] 「降级」那颗钮的 `WindowButton` 拿不到 ⇒ **『到底了就点不动』没落地**（不静默）");

            // ② **升级**：`SetLevel(level+1)`（上限 4）⇒ 重画 ⇒ 卡框升一档；**等级 = 4 时置灰**（用户口径）。
            var upBg = MenuDraw.Rect(content, CardArt.MenuUi("UI_Button_Mulligan"), bu, "Upgrade Bg", QCdRow);
            var upHit = Hit(content, "UpgradeHit", bu, () => { if (UpgradeAnimLocked) { Debug.Log("[CardDetail] 升级动画在播（`InputBlocked` + `AnimationWillRun`）⇒ 这一次点「升级」不处理（判据 → `UpgradeAnimLocked` 的 doc）"); return; } DoUpgrade(); }, QCdHit, upBg,
                            "UI_Button_Mulligan", clickCue: WindowSounds.PositiveCue);
            // 🆕 **2026-10-29（B94_B18）**：这颗「升级」钮的**原版唯一 id** = `UpgradeCardButton`
            //   （判据 → `判据/B94_B6_判据补全.md` §6：`mainmenuwarpforge` 场景 `MonoBehaviour_2248` 的 `id` 实读；
            //   唯一消费者 = `TutorialPointerData.Target`）。原版由组件 `Awake` 自注册，本仓在建节点这一处显式登记。
            //   ⚠️ 同一扇窗重建时会再建一颗（旧的那棵被销毁）⇒ `RegisterUnique` 负责摘掉旧登记。
            MenuTutorialFlow.RegisterUnique("UpgradeCardButton", upHit);
            MenuDraw.Text(upHit, buText, "升级", Color.white, "Upgrade Text", 40f, QCdText);
            var upWb = upHit != null ? upHit.GetComponent<WindowButton>() : null;
            if (upWb != null)
            {
                upWb.Interactable = !maxed;
                if (maxed)
                    Debug.Log("[CardDetail] 「升级」那颗钮 = **不可交互**（已经是 " + CardProgress.MaxLevel + " 级 = 最高档）");
            }
            else Debug.LogWarning("[CardDetail] 「升级」那颗钮的 `WindowButton` 拿不到 ⇒ **『满级就点不动』没落地**（不静默）");

            // 🔴 **2026-10-18 用户拍板（逐字）：「在下面的文字『你将获得……』这个去掉」** ——
            //   整条 `Explanation/Text Explanation`（`You will obtain: +N`）**不建**，`W5` 刚补的那颗
            //   `Icon Forge Points Drawer Variant`（锻造点图标）**一并去掉**（用户原话点名「含锻造点图标那一组」）。
            //   ⛔ 别再把这两件建回来；`CardProgress.Points` 那一列仍在（别处与以后可能还要用）。
            //
            // 🔴 **同批附带的一处让位（如实标注，见报告 §3）**：原单颗钮**按钮内部**那四件
            //   （`cards/quantity` + `cards/icon` + `cost/quantity` + `cost/icon`，rect 全落在
            //   `1405.70 .. 1643.25 × 527.54 .. 579.54`）**随那颗钮的内容一起不建** ——
            //   用户要求「一个按钮改为两个并列按钮」占的正是那一条带，四件的 rect 与新两颗钮
            //   **几何上不可共存**（会直接压在『降级』『升级』两个字上）。⛔ 不是「顺手删的」。
            MenuDraw.Rect(content, CardArt.MenuUi("40K_generic_bt_info"), new PxRect(1740.65f, 426.42f, 1782f, 467.77f),
                          "Upgrade Info Icon", QCdRow, null, true);

            // `No Upgrade Warning`：**满级才露**（原版那件与 `Content` 同级；⚠️ **rect 已挪**，见下）
            var w = MenuDraw.Node(p, "No Upgrade Warning", new PxRect(PanL, UpgT, PanR, UpgB));
            // 🆕 **2026-10-12（A333 + A336③）**：上限 = 原版 `m_fontSizeMax` = **40**（= 标称，本来就对）·
            //   base = **36.0**。判据 = `bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/MonoBehaviour_1867.json`
            //   （`m_text = 'Maximum card tier reached'` · `fs 40.0 · auto[25.0~40.0] · base 36.0 · 折行 1`
            //   —— 全库唯一一颗，与我们的文案逐字相同 ⇒ 就是它）。
            // 🆕 **2026-10-18**：rect 从原版的 `1314,430.62 → 1724,644.92` 挪到**原来 `Explanation` 那一行**
            //   （`1309 .. 1729 × 594.57 .. 659.37`）—— 理由见下面那一大段（两颗钮常显，原 rect 会压住它们）。
            //   TMP 那四档（`40 · auto[25~40] · base 36 · 折行 1`）**逐值不动**，只换框。
            // 🆕 **2026-10-19（`A1708` 复核欠账 · 静态复核）**：那四档 + 框都已是**原版值**，剩下的是
            //   「渲出来多大 / 块多高」。这里用**字体资产自己的度量**算了一遍（不是估）：
            //     · 面 = `Face.LatinCardBody` → `Pragati-Regular SDF.json`
            //       （`bundle_fonts_assets_all/MonoBehaviour/`；`m_FaceInfo` = pointSize **95** · lineHeight **90** ·
            //        ascent **70** · descent **−20** · scale 1.0）；
            //     · 文案 `Maximum card tier reached` 的 `m_HorizontalAdvance` 求和 = **867.3125** 字体单位；
            //       TMP 的换算（`TMP_Text.cs:7183`：`fontScale = fontSize / pointSize × scale × 0.1`(3D)）
            //       ⇒ **40 px 档：文本宽 ≈ 365.18 px**（< 换行宽 **410**）· **单行行高 ≈ 37.89 px**
            //       （≈ ascent − descent = 90 × 40/95）。
            //     · 自适应的框 = `SetAutoFitBox(wrap 410, 高 r.H = 64.8, min 25, max 40, base 36)`
            //       ⇒ 40 px 时**宽 365 < 410、块高 37.9 < 64.8** ⇒ **不会触发缩字号**：渲出来就是
            //       **fontSize 40 px、一行、块高 ≈37.9 px**（余量 ≈26.9 px）。
            //   ⚠️ **这不是「跑过渲染」**：真机/自检里仍可用 `Label.FontPxNow` + `DumpSizes()` 抽一次
            //      （判据口径同 `Editor/BattleScene.cs` §4.6c：`FontPxNow` 落在 [25,40] 且 ≈40）。
            //      静态这一遍的意义 = 把「估的字号」换成**可复算的推导**；字距是 0、字符串里无连字对。
            MenuDraw.Text(w, new PxRect(1309f, 594.57f, 1729f, 659.37f), "Maximum card tier reached",
                          Color.white, "No Upgrade Title", 40f, QCdText, 410f, 25f, 40f, 36f, face: TmpFont.Face.LatinCardBody);
            // 🔴 **2026-10-18 再改（铁律 5 · 用户当天拍板「一个按钮改为两个……可以点击这两个按钮实现卡框的
            //   降级和升级」）⇒ 这一对【不再互斥】**（上一个版本那两句 `content.SetActive(!maxed)` /
            //   `w.SetActive(maxed)` 已作废）：
            //
            //   ① `Content` **常显**（`active = true`）—— 满级（4 级）时「**降级**」还得点得到，
            //      把整组关掉就等于「满级之后再也回不去」= 用户要求的「降级」在最高档失效（功能缺口）。
            //   ② `No Upgrade Warning` 照旧**只在满级露**（用户口径：「按现在逻辑保留『满级提示』那一支」），
            //      但它的**文字位置挪到原来 `Explanation` 那一行**（`1309 .. 1729 × 594.57 .. 659.37`，
            //      判据 = `W5` 报告 §4.3 的 `Explanation` 行 rect）—— 那一行按用户要求**已经去掉了**
            //      （见上面「你将获得」那段），正好空出来；不挪的话它会**压在『降级』『升级』两颗钮上**
            //      （原 rect `1314,430.62 → 1724,644.92`，单行落在 y≈537，而两颗钮就在 `524.96 .. 585.31`）。
            //   ⚠️ 原版这两件互斥的口径**只在「只有一颗升级钮」时成立** —— 用户的改法（两颗钮）让
            //      「满级 ⇒ 只能看不能动」不再成立 ⇒ 这一处按**用户口径**覆盖原版，如实标注在报告里。
            content.gameObject.SetActive(true);
            w.gameObject.SetActive(maxed);
            // 🆕 **2026-10-18（用户拍板：三块面板之间要留一致的间距）**：整块下移一个 `PanelGap`。
            //   ⚠️ 必须排在**所有子件建完之后**（见 `ShiftPanelDown` 的注释）；⛔ 别改成「建的时候就把 rect 逐个 +gap」——
            //   那样要改十几处绝对 y，漏一处就是错位。
            // 🆕 2026-12-29：旧 `PanelGap`(40，自设折中) → 运行原版实测总位移 **172**（+132 设计 px ≈ +110 屏幕 px）。
            // 🆕 会话474：有异画（第三块面板激活）⇒ 原版停在模板位、不下移（`RuntimePanelDy` 返回 0；两钮回到 524.96..586.51）；无异画才下移 172。
            ShiftPanelDown(p, UpgT, UpgB, RuntimePanelDy(UpgradeRuntimeDy));
        }

        // ---- ③ 异画（Alternate Art）----

        /// <summary>这张卡**有没有异画风格** —— 等价于原版 `RawCardScript.HasAlternativeArtStyles(card)`，
        /// 也就是 `AlternateArtPanel.Initialize` 拿来决定**整块 `SetActive`** 的那个布尔。
        ///
        /// <para>🔴 **判据是【数据】，不是「图加载出来没有」**：原版那句查的是服务端配置
        /// （`RawCardScript__HasAlternativeArtStyles.c` → `CardsSpecialConfig.CanShowAACard`，
        /// LiveOps 配置，**本地取不到**）⇒ 用**同一批数据**的本地副本 =
        /// `CollectionWindow.AltArtCards`（本机 7 张督军异画，出处 = `工具/import_original_art.py` 的 `ALT_ART`）。
        /// ⛔ **别改成 `CardArt.AltArt(id) != null`** —— 那是「贴图加载成功没有」，
        /// 一旦 `Resources/Art/` 缺图就会把**所有**卡的这一块都关掉（把「没有原版美术」误当成「没有异画」）。</para></summary>
        public static bool HasAltArtStyle(string cardId)
        {
            return AltStylesOf(cardId).Count > 0;
        }

        /// <summary>🆕 **2026-10-12（A1699）**：这张卡的那几种异画风格（**按 `CollectionWindow.AltArtCards`
        /// 的次序**）。
        ///
        /// <para>🔴 **本表只有一份** —— `Shell/CollectionWindow.cs` 的 `AltArtCards`（7 张，
        /// 出处 = `工具/import_original_art.py` 的 `ALT_ART`）。**这里只是按卡 id 筛一遍，不是新写一张表**
        /// （本仓红线「两处写同一条规则 = 迟早不一致」；收藏窗第 4 页签 Styles 那套是**同一份数据**的另一个视图）。
        /// 🔴 **2026-10-14 就地订正（铁律 5 · 账 `A1808`/`A1830`）**：原文写「7 张 · **2 种风格**」—— **不成立**，
        /// 那 7 张**全是 `HammerAndBolter` 同一档**（判据 → `CollectionWindow.StyleLogoName` 头注）⇒ 本表
        /// 每张卡实际**最多 1 条**。</para>
        /// ⛔ **别在这里自己枚举 `Resources/Art/altarts/`，也别改成 `CardArt.AltArt(id) != null`** ——
        /// 后者是「贴图加载成功没有」，理由同 <see cref="HasAltArtStyle"/> 的注释。</para>
        /// <para>⚠️ 本地 7 张里**每张卡只有 1 种风格**（`AA_HB` ×6 / `v2` ×1）⇒ 实际总是 0 或 1 张；
        /// 但原版的 `currentStateIndex` 是**按张卡的风格表**走的（1 基）⇒ 这里照**列表**建模、不写死「1 种」，
        /// 🔴 **2026-10-14 就地订正（铁律 5 · 账 `A1808`/`A1830`）**：原来这里写「将来远端 CCD 那批 `alternateartstyles`
        /// 到手时不用改结构」—— **那批已经在手了**（两张风格 logo 已导进 `Resources/Art/ui_menu/`），
        /// 而且**本地 7 张卡的 `style` 全是 `HammerAndBolter` 同一档** ⇒ 张卡的风格表实际最多 1 条
        /// （判据 → `CollectionWindow.StyleLogoName` 头注）。列表建模**保留**（结构不用改，正是这句的用处）。</para></summary>
        public static List<CollectionWindow.AltArtCard> AltStylesOf(string cardId)
        {
            var list = new List<CollectionWindow.AltArtCard>();
            if (string.IsNullOrEmpty(cardId)) return list;
            foreach (var a in CollectionWindow.AltArtCards) if (a.CardId == cardId) list.Add(a);
            return list;
        }

        /// <summary>🆕 2026-12-29（会话474 · 用户报「风格界面的卡牌大图里各个东西的位置是否正确」）：右栏是不是**三块面板**那一态。
        /// 判据与 `BuildAltArt` 的 `has` / 末尾 `p.gameObject.SetActive(has)` **同一份**：`AltStylesOf(Card.Id).Count > 0`（本机 7 张督军异画）。</summary>
        bool HasAltArtPanel { get { return AltStylesOf(Card != null ? Card.Id : null).Count > 0; } }

        /// <summary>🆕 2026-12-29（会话474）：右栏面板在运行期的整块下移量（设计 px）。
        /// <para>运行原版实拍（会话474 主对话像素实测，1600×900 → ×1.2 设计 px）：</para>
        /// <para>· **有异画（第三块 Alternate Art Panel 激活）**：三块都停在各自 prefab 模板位、**不加任何运行时下移** ——
        ///   Crafting `[1294,150.575,1744,406.575]` · Upgrade `[1294,415.43,1744,668.43]` · AltArt `[1294,673.42,1744,903.01]`；
        ///   两颗「降级/升级」钮 = 模板带 `524.96..586.51`。</para>
        /// <para>· **无异画（只有 Craft + Upgrade 两块）**：原版会把两块整体下移，会话473 实测的 `CraftRuntimeDy = 57` /
        ///   `UpgradeRuntimeDy = 172` 仍成立（张牌页原版 `orig_03` ↔ D4 实拍吻合，`B473_DetailTutorial_Assert` B17–B22 钉着）。</para>
        /// <para>会话473 把「两块面板」的位移无条件套给了所有卡 ⇒ 有异画的卡（风格页大图）Craft 偏低、Upgrade/AltArt 挤在一起。
        /// 现按「第三块在不在」分流：<paramref name="noAltDy"/> = 无异画时的位移；有异画一律 0。
        /// ⚠️ 只决定 `ShiftPanelDown` 的 dy（父节点整体平移）；各子件仍按模板绝对坐标建，⛔ 不动 `PanelBox` 的绘制高/任何子件 rect。</para></summary>
        float RuntimePanelDy(float noAltDy) { return HasAltArtPanel ? 0f : noAltDy; }

        /// <summary>当前异画档要喂给卡面的那张图 —— **0 档（原画）返回 `null`**（= 不改 `artOverride`）。
        /// ⚠️ 取不到图时返回 `null` 并**出声**（红线：不许静默 —— 否则「切了没反应」没人知道为什么）。</summary>
        Texture2D AltArtTexture()
        {
            if (AltStyleIndex <= 0 || Card == null) return null;
            var tex = CardArt.AltArt(Card.Id);
            if (tex == null)
                Debug.LogWarning("[CardDetail] 异画立绘取不到：「" + Card.Id + "」的第 " + AltStyleIndex
                               + " 档（`CardArt.AltArt` 返回 null）⇒ **卡面退回普通立绘**（不静默）");
            return tex;
        }

        void BuildAltArt(Transform panel)
        {
            var p = PanelBox(panel, "Alternate Art Panel", AltT, AltB);
            // 这张卡的异画风格表（**只此一份**，见 `AltStylesOf`）；`has` = 原版那句
            // `RawCardScript.HasAlternativeArtStyles(card)` 的等价物（决定整块 `SetActive`）。
            var styles = AltStylesOf(Card != null ? Card.Id : null);
            var has = HasAltArtPanel;   // 与 `RuntimePanelDy` 同一判据（= styles.Count > 0）
            AltStyleIndex = has ? Mathf.Clamp(AltStyleIndex, 0, styles.Count) : 0;   // 0..Count（原版 1 基那一段）
            // 🆕 **2026-10-14（账 `A1837`）**：「可购买原画」（= 原版 `AlternateArtPanel.TogglePurchaseBasicCard`
            //   的那个人布尔）—— 它**与上面那颗风格 logo 互斥**（判据/推导全文 → 本方法末尾
            //   `buyRoot.gameObject.SetActive(canBuyOriginal)` 那一段）。
            //   原版表达式 = `(style == 0) && !拥有那张的原画版 && 拥有一张它的异画`；
            //   本工程里**第二项恒假** ⇒ 结论恒 `false`（理由：`CardProgress.Owned` 是「给足」口径。
            //   ⚠️ 短路的顺序有意义：`has` 为假时 `Card` 可能是 null，**不能让第三个条件被求值**。
            bool canBuyOriginal = has && AltStyleIndex == 0
                                  && CardProgress.Owned(Card.Id, Card.Rarity) <= 0;   // 原版 `!Inv.HasItem(+0x58)`

            // ---- ① 左右两颗换画圆钮（原版 `Alternate Art Panel` 的 `Select Art Button Left/Right`）----
            // 判据链（`d:/2/tools/decomp_full/`，本笔逐字读过）：
            //   `CardDisplayOptions__Initialize.c:31`（第三块 = `+0x40 alternateArtPanel`）
            //   → `AlternateArtPanel__Start.c`（给两颗钮各挂一个 `NavigationButtonClick(bool isLeft)`）
            //   → `AlternateArtPanel__NavigationButtonClick.c:9`（先两颗都 `interactable = 0`、换完再开回来）
            //   → `AlternateArtPanel__SwapStyle.c:25`（`index ±1`，`:30/:36` 回绕）
            //   → `AlternateArtPanel__SetStyle.c:47-52`（`BasicCardUI.SetCardImage(前台那张, 该风格图)`）。
            // ⚠️ 这两颗钮**只在有异画时才建得出画面**（整块 `SetActive(has)` 那一句在末尾）——
            //    但节点**照建**（原版也是建好、整块关），这样自检两向都断得到。
            BuildAltArrow(p, true);
            BuildAltArrow(p, false);

            // ⚠️ 原版这一格的 `Title` prefab 序列化文案是**升级文案**（复制粘贴 bug）⇒ **我们不抄那个 bug**，照这一格自己的意思写（**出声**）。
            // 🆕 2026-12-29（会话474 · 风格页大图实拍）：原版运行画面（本地化覆盖 prefab 旧文案）这一格显示的是官方词条
            //   `MenuDeck/AlternateArtTtile`（原版拼写 Ttile）= zh「替代艺术」/ en「Alternate Art」——
            //   例 `o01_style_detail_open.png`：左箭头 + 中文「替代艺术」+ 右箭头同一行、下方 CEL'SHADED logo。
            //   有异画（面板可见，本机 7 张督军异画）⇒ 走官方本地化表 `Loc.T` + `Face.Cjk`（同 `BuildCrafting`/`BuildUpgrade` 中文 Title 口径）。
            //   无异画 ⇒ 整块 `SetActive(false)` 隐藏；节点仍按旧字符串建（`TitleOf("AltArt")` 旧断言与节点存在性不动）。
            Title(p, "AltArt Title", has ? Loc.T("MenuDeck/AlternateArtTtile") : "Alternate art",
                  1307.5f, 690f, 1726f, 760f, 31.7f, has ? TmpFont.Face.Cjk : TmpFont.Face.LatinCardBody);
            // ---- ② `Current Style` 那一格 = **原版的图**（账 `A1837` · 2026-10-14 落地）----
            // 判据链（`d:/2/tools/decomp_full/`，逐行读过）：
            //   `AlternateArtPanel__SetStyle.c`：`uVar5 = AlternateArtStylesUtilities.GetStyleIcon(style)`
            //   → `UnityEngine_UI_Image__set_sprite(*(param_1 + 0x30), uVar5)`；而 `+0x30` 那颗 Image 的
            //   场景真身 = **`Current Style`**（`private Image styleImageContainer`，`m_Children` 空
            //   ⇒ 图长在它自己身上，**全树没有 TMP**）。
            //   ⇒ 喂哪张 = **那一档 `style` 的 logo**：**原画档（`style 0`）→ `WarpForgeLogo_Style` 徽标 ·
            //     异画档（`5`）→ `Cell_Shaded_Alternative_Art_Style`**（映射与判据 → `CollectionWindow.StyleLogoName` 头注）。
            //   `AlternateArtPanel__Initialize.c:82-95`：**看原画时传的就是 `0`**（`iVar7 = iVar6 = 0`）、
            //   看异画才传该异画自己的 style ⇒ 我们这一侧 `AltStyleIndex == 0` ⇔ 原画档 ⇒ `StyleDefault`。
            // ⚠️ **改前是文字**「风格名 (N/M)」，框 `1307.5,762→1726,800` 与文案**都是我们挑的**；
            //   **文字这一支现在只当兜底**（图载不到 ⇒ **出声** + 退回画它 —— 红线：不许静默失败）。
            string curStyle = AltStyleIndex == 0 ? CollectionWindow.StyleDefault
                                                 : styles[AltStyleIndex - 1].Style;
            var _styleTex = CollectionWindow.StyleLogo(curStyle);
            if (_styleTex != null)
            {
                // 🔴 **队列取 `QCdText`(3117)，⛔ 不是 `QCdRow`(3116)** —— 因为这一格**整块落在
                //   面板底板 `Background`（`PanelBox` 画的，**也是 `QCdRow`**）之内**：
                //   本仓**没有 uGUI** ⇒ 每个 quad 都躺在**同一个设计平面上（z=0）**，而透明队列是按
                //   「到相机的 3D 距离」排的 ⇒ **同队列 + 同平面 = 顺序不可靠**（这条踩过：铺满屏的图
                //   互相盖错、卡组编辑侧栏被底板盖死 ⇒ `CLAUDE.md` §三「分层要用渲染队列，不能用 z」）
                //   ⇒ 必须**严格大于**底板那一层。
                //   **同族先例（不是我自造的层级）**：收藏窗 Styles 页那颗同名的 `Art Style Logo`
                //   （`CollectionWindow.cs`）用的就是**它那边的文字层 `QPageText`**(3033)，
                //   而那页的行/底是 `QPageRow`(3032) —— 同一个梯子、同样的相对关系。
                //   ⚠️ 这一格与价签**互斥**（见下面 `canBuyOriginal` 那一段）⇒ 它还**不会**去压价签；
                //      几何上也没有别的件与它相交（`Title` 到 760 为止 · 两钮/锁到 761 为止）。
                MenuDraw.Rect(p, _styleTex,
                              new PxRect(AltStyleImgL, AltStyleImgT, AltStyleImgR, AltStyleImgB),
                              "Current Style", QCdText, null, keepAspect: false);   // 原版 = Simple · PA = 0
            }
            else
            {
                Debug.LogWarning("[CardDetail] 风格 logo 图载不到（style=" + curStyle
                                 + "）⇒ 退回画风格名 —— 查 `Resources/Art/ui_menu/` 与 `CollectionWindow.StyleLogoName`");
                string cur = !has ? "No alternate art"
                           : AltStyleIndex == 0 ? "Original art  (0/" + styles.Count + ")"
                           : CollectionWindow.StyleLabel(styles[AltStyleIndex - 1].Style)
                             + "  (" + AltStyleIndex + "/" + styles.Count + ")";
                MenuDraw.Text(p, new PxRect(1307.5f, 762f, 1726f, 800f), cur, Color.white, "Current Style", 28f, QCdText, face: TmpFont.Face.LatinCardBody);
            }
            // 🔴 **异画绑死在那张卡上**（`AlternateArtCard.GetIdForClonedCard` 对原卡 id 做一次 `String.Replace`）
            //    ⇒ 这张卡没有异画就是没有，不给别的督军换。本地只有 7 张督军异画。
            //
            // 🆕 **2026-10-14（账 `A1837`）**：这颗价签**整棵**收进一个同名根节点里 —— 原版
            //   `priceDisplayButton`（`AlternateArtPanel` 的 `+0x40`，PPtr **`2261`**）**就长在
            //   `Buy Original Card Button` 这个 GO 上**（那一包的 `GameObject/Buy Original Card Button.json`
            //   的 `m_Component = [1500(RT), 2261]`）⇒ 原版 `SetActive` 关的是**整棵**（含它的命中区）。
            float bw = 328.71f, bh = 73.38f;
            float bx = (PanL + PanR) * 0.5f - bw * 0.5f;             // 原版锚 (0,0) + `aPos.x = 225` ⇒ 屏 1519 为中心
            // 🔴 `by` **820 → 778.33**：`YI_恢复两块面板与异画钮.md` §七·4 记的那条偏离，**本笔销账**。
            //   判据 = 原版锚 `(0,0)`（面板左下）· `aPos (225, 88.0)` · `sd (328.7,73.4)` · `pivot (0.5,0.5)`
            //   ⇒ 顶边 = `AltB − 88.00 − bh/2` = `903.01 − 88 − 36.69` = **778.33**。四路同值：
            //   ① **运行时实况 dump** `资料/原版实拍/menu_forge_1016/runtime_ui_dump_menu_forge.tsv:160`
            //      （`Buy Original Card Button ▸ pos 225.0,88.0 ▸ rect 328.7,73.4`）；
            //   ② 树 dump `资料/说明书/04_界面UI/主菜单全树.md:163`（`[395,1318 329x73]` ⇒ 屏 **1355, 778.33**）；
            //   ③ 场景 JSON（`RectTransform_1500`）复算；④ §七·4 自己那次实读。
            //   ⚠️ `bx` 原式是 `PanL + (PanR−PanL−bw)*0.5`（与上式差 **1.3e-3 px**）—— 本笔一并写成**中心式**，
            //      与原版那条锚/algo 同形（`(PanL+PanR)/2 − bw/2`）。
            //   🔴 **为什么现在可以改了（旧理由为什么失效）**：那次不动它的理由是
            //      「动它会与上面那行 `Current Style` **文字**（762..800）撞上 ⇒ 把一个偏离换成一个更差的重叠」——
            //      而**那一行字本笔已经删掉**（换成原版**原位**的图 `764.26..865.77`），并且
            //      **原位本来就是「图与价签同中心、互斥两态」**（两者中心逐位都是 `(1519, 815.017)`，
            //      判据见下面 `canBuyOriginal` 那一段）⇒ 旧理由指的那一对东西已经不存在了。
            float by = AltB - 88.0f - bh * 0.5f;                     // = 778.33
            var buyRoot = MenuDraw.Node(p, "Buy Original Card Button", new PxRect(bx, by, bx + bw, by + bh));
            var buyBg = MenuDraw.Rect(buyRoot, CardArt.MenuUi("UI_Button_Mulligan"), new PxRect(bx, by, bx + bw, by + bh),
                          "Buy Bg", QCdRow);
            // 🔴 **2026-10-09（A1126 · A2 档）**：这一处原来**没传 autosize 实参** ⇒ 固定 32px。
            //   判据 = 原版 `Alternate Art Panel/Buy Original Card Button/Generic UI Button/Price Display/text`
            //   （= 画面上**可见**的那一颗；那颗钮底下另一颗 `Button Text` 是 `INACT` 空串）：
            //   **`m_enableAutoSizing = 1`** · `m_fontSizeMin = **12**` · `m_fontSizeMax = **54**` ·
            //   `m_fontSizeBase = **39**` · **折行 = 0**。
            //   ⚠️ 我们这一格的框 `328.71 × 73.38` 与原版那颗钮**逐位相同** ⇒ 就是它。
            //   ⚠️ 本窗刻度 = 原版刻度 ⇒ 四格照抄；⚠️ 折行 0 ⇒ 紧跟一句 `SetWrapping(false)`。
            var buyLb = MenuDraw.Text(buyRoot, new PxRect(bx, by, bx + bw, by + bh), has ? "Alternate art" : "No alternate art",
                          Color.white, "Buy Original Card", 32f, QCdText, bw, 12f, 54f, 39f, face: TmpFont.Face.LatinCardBody);
            if (buyLb != null) buyLb.SetWrapping(false);            // 原版折行=0
            // 🔴 **2026-10-17（账 `A1704`）显隐照原版**：`AlternateArtPanel__SetStyle.c` 的末段是
            //    `UnityEngine.GameObject.SetActive(*(param_1 + 0x38) /* lockIcon */, !HasItem(当前那张))`
            //    —— **全解锁 ⇒ 锁恒关**。本工程「拥有」只有 `CardProgress.Owned` 这一处（给足口径，
            //    任何 id 都 ≥ 1，推导全文见下面 `canBuyOriginal` 那一段）⇒ 这里恒判 false。
            //    **节点保留**（原版也是建好再 `SetActive`，自检两向都断得到），⛔ 别删节点。
            //    ⚠️ 真要露的那一支（未拥有）原版 rect = `Lock Background 65.8×124.9
            //      @1716.6,722.06→1782.4,846.98` + `Lock icon 28.1×42.2`；我们这颗仍是
            //      `50×50 @1310,690`（几何未核）—— 只影响「未拥有」那一支，本轮**不动几何**
            //      （判据 → `资料/普查产出_第二十三会话/YI_恢复两块面板与异画钮.md` §八·1）。
            var lockIcon = MenuDraw.Rect(p, CardArt.MenuUi("WF_Lock_Icon_Simple"),
                                         new PxRect(1310f, 690f, 1360f, 740f), "Lock Icon", QCdRow, null, true);
            bool lockOwnerHasItem = Card != null && CardProgress.Owned(Card.Id, Card.Rarity) > 0;
            if (lockIcon != null) lockIcon.gameObject.SetActive(!lockOwnerHasItem);   // 本作恒 false

            // 🆕 **2026-10-12（A1699）：这颗价签**原来**一个命中区都没有**（`Buy Bg` 只是画了一张图）
            //   ⇒ 画面上立着一颗「看起来能点、点下去什么都不发生」的钮（本仓红线：不许静默失败）。
            //   原版它**有** onClick（`AlternateArtPanel.Start.c:39-42` 把 `PriceDisplayButton.OnClick`
            //   接到 `BuyOriginalCard`），而那条链**本地走不通**：`BuyOriginalCard.c` 是
            //   `WindowsManager.ShowPopUp(<确认弹窗>)` + `PlayfabWrapper.GenericCloudScriptHandler(0x385, …)`
            //   —— **服务端 CloudScript**，而且**价格 / 余额 / 持有物全在远端**（正本 §六·7 那几条老账）。
            //   ⇒ 按本笔的口径：**接上命中区 + 出声**（⛔ 不留哑钮，也不假装买成功）。
            // ⚠️ **2026-10-14（`A1837`）**：那两句「不留哑钮」的前提是**它会被画出来** —— 而按下面那段
            //   互斥判据，本工程**恒走「价签关」那一支** ⇒ 这颗命中区与 `Buy Bg` / 那行字**一起关着**。
            //   本笔**没有删掉**这一段（判据/出声都留着，`p` 换成 `buyRoot`），理由同 `A856` 那条：
            //   原版也是**建好、`SetActive` 关**，节点留在树上（自检两向都断得到）。
            Hit(buyRoot, "BuyHit", new PxRect(bx, by, bx + bw, by + bh),
                () => { OnBuyOriginalCardClicked(); }, QCdHit, buyBg, "UI_Button_Mulligan");

            // 🔴 **2026-10-14（账 `A1837` · 简报 §四·1 的「互斥」）：「风格 logo」与「这颗价签」永远不同时出现。**
            //   判据 = `d:/2/tools/decomp_full/AlternateArtPanel__TogglePurchaseBasicCard.c`（逐行读过）：
            //     `UnityEngine_Behaviour__set_enabled(*(param_1 + 0x30) /* styleImageContainer */, param_2 ^ 1)`
            //     `... + 0x40 /* priceDisplayButton */ 那个 GO：SetActive(param_2)`
            //   —— `param_2` = 「可购买」⇒ **可购买 ⇒ logo `enabled=false`、价签开**；**不可购买 ⇒ 反过来**。
            //   ⚠️ 那一支里还有第二道闸：`price != 0` 才算真能买（`ItemsConfig.GetOriginalArtPrice(rarity)`，
            //      **远端 LiveOps 配置**）；`price == 0` ⇒ 价签关 + **logo 又开回来**。
            //   🔴 **「可购买」在本工程恒 `false`（按代码里的真实判据推，不是拍脑袋）** ——
            //      `AlternateArtPanel__SetStyle.c` 末尾那段（逐行读过）是：
            //        `(style == 0 /*原画档*/) && !Inv.HasItem(那张卡的**原画版** /*+0x58*/)
            //         && Inv.Any(该卡的异画表, x => Inv.HasItem(x))`
            //      · 第一项在 `AltStyleIndex == 0`（= 原画档）时**成立**；
            //      · 🔴 **第二项本工程恒假** —— 本窗「拥有」的判据**只有 `CardProgress.Owned` 这一处**
            //        （同族使用者可互证：`Shell/DeckInfoPopup.cs` 的 `CheckOwnership`、
            //        `Shell/CollectionWindow.cs`、`Shell/BoosterPackOpenWindow.cs`），而它是
            //        **「给足」口径**：`DeckCap(rarity) + (NeedCopies[MaxLevel] − NeedCopies[1])` **任何 id 都 ≥ 1**
            //        （用户 2026-09-22 裁决「全解锁 / 拥有数给足」）⇒ `!HasItem(那张)` **恒假**；
            //      · ⇒ 第三项**够不着**，本版也**没有异画拥有表**可读（如实记，⛔ 不编一个）。
            //   ⇒ 照原版这一支：**logo 开（上面已画）· 价签整棵 `SetActive(false)`**。
            //   ⚠️ **另一支（可购买 ⇒ 价签开、logo 关）本版永远走不到** ⇒ 那条链上的
            //      `GetOriginalArtPrice` / `PriceDisplayButton.Setup` **无从验**（⛔ 不假装买成功）。
            //   ⚠️ 顺带：`+0x38`（`lockIcon`）的判据是同一次调用里的 `SetActive(!HasItem(当前那张))` ——
            //      **同一条「恒拥有」⇒ 原版在我们这种全解锁态下锁恒关**。
            //      ✅ **2026-10-17（`A1704`）本笔已落地**：上面那颗 `Lock Icon` 节点照建、**恒 `SetActive(false)`**
            //      （判据与理由写在那一段注释里）。仍**未动**的只有它的**几何**（`50×50 @1310,690` ↔
            //      原版 `Lock Background` 1716.6,722.06→1782.4,846.98）—— 只影响「未拥有」那一支。
            buyRoot.gameObject.SetActive(canBuyOriginal);

            // 🔴 **2026-10-17（D17 = 账上 A856）：「没有异画 ⇒ 整块关」** —— 判据 = 第一权威（反编译方法体）
            //    `d:/2/tools/decomp_full/AlternateArtPanel__Initialize.c` **:22-38**（现读）：
            //      · 卡拿不到 / `RawCardScript.HasAlternativeArtStyles(card) == false`（`cVar4 == '\0'`）
            //        ⇒ 填两个 0（`+0x48` / `+0x58`）之后 **`UnityEngine.GameObject.SetActive(gameObject, 0)`** ——
            //        **整块关**（不是「画成 0 张」）；
            //      · 有异画风格那一支才 `SetActive(…, 1)`（`:35-38`），再按 `IsAlternateArt` 分「原画 / 异画」两支取值。
            //    ⚠️ **注意不是「不建那几件」**：原版是**建好、整块关**（`SetActive(false)` 的节点留在树上）——
            //      我们照这个来（`Build()` 里子件照建，最后关根节点），自检才能两向都断（见 `CollectionScene.Run`）。
            //    ⚠️ 改前我们**不管有没有异画都画那一块**（画的是 `Alternate art / 0 of 0 / No alternate art`）——
            //      那几句「没有异画」的文案**现在都是死支**（面板被关掉，谁也看不见），**留着**是因为
            //      `has` 只有两个取值、不值得为它拆一遍版面。
            p.gameObject.SetActive(has);
            // 🆕 **2026-10-18（用户拍板：有异画的战将那里三块方框的间距也要一致）**：
            //   第三块（异画）下移 **两个** `PanelGap` ⇒ 三块两两同距（与上面 `BuildUpgrade` 那一处成对）。
            //   ⚠️ 排在 `SetActive` 之后：显隐与几何两件事互不影响，但**几何必须与是否显示无关**
            //   （否则「只有两张卡有异画」时那一次的位姿会飘）。
            // 🆕 会话474：有异画（显示态）⇒ 0（停在模板位 673.42..903.01，与原版风格页实拍三块恢复一致）；
            //   无异画（隐藏态）⇒ 维持旧值 `PanelGap * 2`（看不见，只为不改隐藏态的旧读数）。
            ShiftPanelDown(p, AltT, AltB, RuntimePanelDy(PanelGap * 2f));
        }

        /// <summary>异画面板上一颗换画圆钮（`left` = 左钮）。三层**各占一个递增的渲染队列**（见 `QCdIcon`）。
        /// 左钮的箭头**镜像**（原版 `UIFlippable(m_Horizontal=1)`，同 `CollectionWindow.BuildStyleArrow`）。
        /// 🔴 **接线按位置**：左 = 上一个(−1)、右 = 下一个(+1) —— 与收藏窗 Styles 页那份**同一条口径**
        /// （`Shell/CollectionWindow.cs` 的 `leftStyleButton` 那条注释：脚本字段名 `leftStyleButton` 挂的其实是**右边**那颗
        /// ⇒ 那里也是按位置接的）。</summary>
        void BuildAltArrow(Transform p, bool left)
        {
            string side = left ? "Left" : "Right";
            float cx = left ? AltBtnCxL : AltBtnCxR;
            var r = new PxRect(cx - AltBtnW * 0.5f, AltBtnCy - AltBtnH * 0.5f,
                               cx + AltBtnW * 0.5f, AltBtnCy + AltBtnH * 0.5f);
            // 圆底盘画在**节点自己**身上（原版实读：`Select Art Button Left` 自己带
            //   `Image[UI_Button_Round_background]`、Simple + `preserveAspect`；同 `CollectionWindow.BuildStyleArrow`
            //   引 A1149 那条「它不是子件 `Background Round`」）。
            var round = MenuDraw.Rect(p, CardArt.MenuUi("UI_Button_Round_background"), r,
                                      "Select Art Button " + side, QCdRow, null, true);
            var node = round != null ? round.transform : MenuDraw.Node(p, "Select Art Button " + side, r);
            float ix = cx - AltArrowW * 0.5f, iy = AltBtnCy - AltArrowH * 0.5f;
            var ir = new PxRect(ix, iy, ix + AltArrowW, iy + AltArrowH);
            // 子件两层**必须逐级高一层队列** —— 三层同心（74.39² 圆底 / 56.86×58.13 黄底 / 同框箭头），
            //   同队列时「谁盖谁」由到相机的距离决定 ⇒ 黄底或箭头会凭空消失（同族实拍先例：
            //   `CollectionWindow.BuildStyleArrow` 那条「两颗钮里只看得见黄底、箭头没出现，而矩形断言全绿」）。
            var face = MenuDraw.Rect(node, CardArt.MenuUi("40k_general_bt_yellow"), ir, "Background", QCdText, null, true);
            var arrow = MenuDraw.Rect(node, CardArt.MenuUi("40k_general_bt_arrow"), ir, "Icon", QCdIcon, null, true);
            // 左钮**镜像**（原版 `UIFlippable(m_Horizontal=1)`）—— uv 的 u 从 1 到 0
            if (arrow != null && left) arrow.SetUvRect(new Rect(1f, 0f, -1f, 1f));
            // 命中区：① 名字**带左右**（两颗各一个，同名只会拿到第一颗）；② **先建、且不看上面建没建出来**
            //   —— 「这一格点不点得到」与「这一格的图画不画得出来」是两件事（同 `BuildCardHit` 那条 A157）。
            // 悬停/按下换图：原版那颗 `EverguildButton` 的 `m_Transition = 2 (SpriteSwap)`、
            //   `m_TargetGraphic` = 子件 `Background`（`40k_general_bt_yellow`）⇒ 把黄底那层当 `target`，
            //   图名走 `40k_general_bt_yellow`（高亮图 `_hover` / 按下图 `_pressed` 本地都在，
            //   出处 = 同 `CollectionWindow` 那两颗圆钮的接法）。取不到时 `WindowButton` 会记进
            //   `MissingSwapArt` / `MissingPressedArt`（自检会红），**不静默画成没反应**。
            Hit(node, "ArrowHit " + side, r,
                () => { ChangeAltStyle(left ? -1 : +1); }, QCdHit, face != null ? face : round,
                "40k_general_bt_yellow", clickCue: WindowSounds.DefaultCloseCue);
        }

        // ---- 计数条（`Card Counter`，原版 §三）----
        void BuildCounter(Transform panel)
        {
            var c = MenuDraw.Node(panel, "Card Counter", new PxRect(825.07f, 829.81f, 1094.93f, 909.19f));
            // 🔴 **2026-10-13（A691）**：`spares > 0` / `== 0` 在原版是**两棵不同的树**（不是同一棵改个名）——
            //   判据 = `decomp_full/CardCounterDisplay__Initialize.c`：`spares > 0` ⇒
            //   `singleCounterContent.SetActive(0)` + `duplicateCounterContent.SetActive(1)`（0x38 / 0x20）；
            //   `spares == 0` ⇒ **反过来**，并且**只填 `singleCardCounter`**（0x40，`SetSingleCounter` 同一个写法）。
            //   ⇒ 框、字号、auto 区间、结构**各是各的**（见 `CcSg*` 那一族常量）。
            bool dup = CardProgress.Spares(Card.Id, Card.Rarity, Card.Type) > 0;
            var rBox = dup ? new PxRect(CcBgL, CcBgT, CcBgR, CcBgB)      // `Duplicate Counter` 240×70.586
                           : new PxRect(CcSgL, CcSgT, CcSgR, CcSgB);     // `Single Counter`    170×50
            var box = MenuDraw.Node(c, dup ? "Duplicate Counter" : "Single Counter", rBox);
            // 🆕 2026-12-29（会话474）：底板降到 `QCounterBg`(3106)、文字/图标 `QCounterInk`(3107) —— 整组在卡格 3108+ 之下（原版兄弟序），
            //   宝石因此盖在红条上面；底板 < 文字/图标 ⇒ 小卡图标不会再掉到下一层。⛔ 只改队列，几何/字体/文案不动。
            MenuDraw.Rect(box, CardArt.MenuUi("40K_main_deck_card_counter"), rBox, "Background", QCounterBg, null, true);
            // 🔴 **2026-10-17（A894）**：喂**带卡型那一档** —— 督军（`Type == "hero"`）的原版上限是
            //   **恒定 1**（`GetMaxCopiesInDeck` 那句在稀有度判断之前的 `return 1`，判据见 `CardProgress.DeckCap`）。
            //   ⚠️ **残留（如实标注）**：本段下面那个 `owned` 走 `CardProgress.Owned`，而它的「给足」公式
            //   （= 卡组上限 + 9）吃的是**不带卡型**那一档（`_owned` 缓存按 id 存、`AddOwned` 那一路也没有卡型）
            //   ⇒ **对 28 张非传说督军，这颗印的「多余副本」会比「按督军档」多 1**（9 变 10）。
            //   本颗**印进画面**的那个数（`x{inDeck}` = `min(拥有, 上限)`）**是对的**。
            int cap = CardProgress.DeckCap(Card.Rarity, Card.Type);
            int owned = CardProgress.Owned(Card.Id, Card.Rarity);
            int inDeck = Mathf.Min(owned, cap);
            int spares = owned - inDeck;
            // 🔴 **2026-10-13（A404）**：原来这三处 `wrapPx` 传的是 `0f` —— 而 `MenuDraw.Text` 的自适应那一段
            //   **整段写在 `if (wrapPx > 0f)` 里面**（`Shell/MenuDraw.cs` 的 `Text(...)`）⇒ 只传 `autoMinPx`
            //   等于传了**死实参**：这三颗**从来没开过自适应**（字段有、画面没有 —— 静默失败）。
            //   补上 `wrapPx` = **原版那一颗的 `m_SizeDelta.x`**（`73.283` / `28.02` / `44.09`，
            //   判据 → `资料/阶段二_卡片详情窗_原版规格.md:90-92`；原版三颗都带 `auto`）。
            //   ⚠️ 传 `wrapPx` 会**顺带把折行模式开成 `Normal(1)`**（`SetWrapWidth` 无条件写，见
            //   `TmpFont.SetWrapWidthRect`），而**原版这三颗都是 `折行=0`（`NoWrap`）**
            //   （逐颗实读：MB pid `1892` / `1848` / `1823`，`bundle_scenes_scenes_mainmenuwarpforge`，
            //   `m_TextWrappingMode = 0`）⇒ 紧接着 `SetWrapping(false)` 还原自己那一档
            //   （成对写法同 A205 / A34-F4 那一族；`SetWrapping` 顺带把版面推下去）。
            // 🔴 **2026-10-13（A574）**：三颗都补上第 10 参 `autoBasePx` = 原版那一颗的 **`m_fontSizeBase`**
            //   （36 / 36 / 35，逐颗现读 MB pid `1892` / `1848` / `1823`，见 `CcBase*` 那几个常量）。
            // 🔴 **2026-10-13（A575）**：三颗的**水平对齐档**照原版逐颗接 —— 原版 `m_HorizontalAlignment`
            //   = **4 / 2 / 1**（TMP 枚举 `Left=1, Center=2, Right=4, Justified=8, Flush=0x10`、
            //   `Geometry=0x20`，判据 = `Runtime/TMP/TMP_Text.cs:74-77`）⇒ **第 1 颗 `Right` · 第 2 颗 `Center` ·
            //   第 3 颗 `Left`**。而我们三颗一律是 `TmpFont.NewText` 的**出厂档 `Center`**
            //   （`MenuDraw.Text` 全程不设 `alignment`）⇒ 第 1、3 颗**在格内的落位**与原版不同（半格量级）。
            //   做法照本仓惯例走 **`MenuDraw.AlignLeft/AlignRight`（挪整块）**，⛔ **不是**去改 TMP 的
            //   `alignment` —— `Label.AlignLeftOn` 的注释写着：改 `alignment` **管不了折行之后每一行在块内怎么排**。
            //   ⚠️ **顺序不能反**：`SetWrapping` 会把版面推下去（`Battle/Label.cs` 的 `SetWrapping` 头那条「要在对齐/量宽之前调」「要在对齐/量宽之前调」）
            //   ⇒ **先 `SetWrapping(false)`、后 `Align*`**。
            //   ⚠️ 第 2 颗（`Slash`，原版 `Center`）**不调** `Align*` —— 调了反而偏（铁律 5·c：别一个档顶三颗）。
            //   ✅ **2026-10-13（A691）已另建**：上面这两件（base / 对齐）取的是原版 **`Duplicate Counter`**
            //      那一棵树的三个节点（pid 1892/1848/1823）—— 而 `spares == 0` 时原版走的是**另一棵树**
            //      `Card Counter/Single Counter`（本笔现读原版 prefab：框 **875,844.50→1045,894.50** ·
            //      `Counter` **fs35** · auto[**25~35**] · base **36** · `H=2(Center)`）⇒ **本笔照原版另建**
            //      （见下面 `if (!dup)` 那一支 + `CcSg*` 常量族）。
            //      原来我们只把 `Duplicate Counter` **改了个名**、几何/字号/结构全部沿用（= 两棵树当成一棵），
            //      那是 WM2 §七·1 记下的偏离，**本笔销账**。
            var rC = new PxRect(CcX1L, CcY1, CcX1R, CcY2);
            if (!dup)
            {
                // `Single Counter/Counter`（原版 MB pid `1893` · GO `Counter_227` · RT `1151`）：
                //   fs **35** · auto[**25~35**] · base **36** · `m_HorizontalAlignment = 2 (Center)` = 出厂档
                //   ⇒ **不调 `Align*`**（⛔ 别把下面那颗 `Counter` 的 `AlignRight` 抄过来 —— 铁律 5·c）；
                //   容器宽 = **170**（那颗 RT 是 stretch ⇒ 容器 = 解析后的父宽，见 `CcSgWrapX`）。
                //   文案 = **`x{0}` 填 `min(拥有, 卡组上限)`**：`Initialize.c` 这一支走的是 `System_String__Format(DAT_18425ce10, iVar2)`
                //   —— **和 `spares > 0` 支填 `cardCounter`（0x28）用的是同一个格式串符号**；
                //   该字面量 = `stringliteral.json` 里 RVA `0x425CE10` 的 `'x{0}'`（`0x18425ce10 − ImageBase 0x180000000`）。
                //   ⚠️ 多余副本数那个 `{0}`（RVA `0x4265D10`）**只喂 `duplicateCardCounter`**，这一支不印它。
                // ⚠️ 这一支**没有** `Slash` / `Duplicates text` / `Duplicate image` —— 原版那三件只长在
                //   `Duplicate Counter` 那棵树上（`Initialize.c` 只 `SetActive` 两支的根，不会给这一支补件）。
                // ⚠️ **如实标注（`资料/普查产出_1013/WM3_SingleCounter.md` §七·1）**：原版这颗 MB `1893`
                //   还有 **`m_VerticalAlignment = 1024 (Bottom)`**（对照：`Duplicate Counter` 那三颗都是 `512 (Middle)`）。
                //   ✅ **2026-10-16（A712 阶段 2）销账**：那条「要真做需要在 `Battle/Label.cs` 加一个 `AlignBottomOn`、
                //   白名单里没有那个文件 ⇒ 只报不改」**已过期** —— A712 阶段 1 把**垂直档那个口**
                //   （`Label.SetVAlign(档, 框高)`，`AlignBottomOn` 只是当时设想的名字）落进了 `Battle/Label.cs`
                //   ⇒ 本处现在**真落**（见下面那句调用；框高 = `Single Counter` 170×50 的 50）。
                var lbSg = MenuDraw.Text(box, rBox, "x" + inDeck, Color.white, "Counter",
                              CcSgPx, QCounterInk, CcSgWrapX, CcSgMin, CcSgMax, CcSgBase, face: TmpFont.Face.LatinCardBody);
                // 成对写法同上（传 `wrapPx` 顺带把折行模式开成 `Normal(1)`，而原版这颗 `m_TextWrappingMode = 0`）。
                if (lbSg != null) lbSg.SetWrapping(false);
                // 🆕 **2026-10-16（A712 阶段 2）**：纵向档 = 原版这颗 `Single Counter/Counter` 的
                //   **`m_VerticalAlignment = 1024 (Bottom)`**（判据 = 上面那条如实标注里的 MB `1893` 直读；
                //   原版 prefab 框 **875,844.50→1045,894.50** ⇒ 170×50）。`Bottom` 吃框高 ⇒ 传 `rBox`。
                //   文案恒 `"x"+在卡组里的张数`（单行，且上面刚 `SetWrapping(false)`）⇒ 不踩多行那个坑。
                MenuDraw.SetVAlign(lbSg, Label.VAlign.Bottom, rBox);
                return;
            }
            var lbC = MenuDraw.Text(box, rC, "x" + inDeck, Color.white, "Counter",
                          CcX1Px, QCounterInk, CcWrapX1, 25f, 0f, CcBaseX1, face: TmpFont.Face.LatinCardBody);
            if (lbC != null)
            {
                lbC.SetWrapping(false);
                MenuDraw.AlignRight(lbC, rC);        // 原版 `…/Counters/Counter` 的 `align = 4 (Right)`
            }
            {   // ⟵ 走到这里就是 `dup == true`（`!dup` 那一支上面已 `return`）；这个花括号只是收 `Slash`/`Duplicates text`/
                //    `Duplicate image` 三个 `var` 的作用域，**不是** `if` 体（A691 把原来的 `if (dup)` 换成早返回，
                //    免得把那一大段整块缩进一级、把 A574/A575 的 diff 冲掉）。
                var rSl = new PxRect(CcSlL, CcY1, CcSlR, CcY2);
                var lbSl = MenuDraw.Text(box, rSl, "/ ", Color.white, "Slash", CcSlPx, QCounterInk,
                              CcWrapSl, 25f, 0f, CcBaseSl, face: TmpFont.Face.LatinCardBody);
                if (lbSl != null) lbSl.SetWrapping(false);   // 原版 `align = 2 (Center)` = 出厂档 ⇒ 不调 `Align*`
                var rX2 = new PxRect(CcX2L, CcX2T, CcX2R, CcX2B);
                var lbX2 = MenuDraw.Text(box, rX2, spares.ToString(), Color.white,
                              "Duplicates text", CcX1Px, QCounterInk, CcWrapX2, 18f, 0f, CcBaseX2, face: TmpFont.Face.LatinCardBody);
                if (lbX2 != null)
                {
                    lbX2.SetWrapping(false);
                    MenuDraw.AlignLeft(lbX2, rX2);   // 原版 `…/Slash/Duplicates text` 的 `align = 1 (Left)`
                }
                // 🆕 2026-12-29（会话474）：`Duplicate image` 与底板**不再同队列**（旧同为 `QCdRow` 3116 ⇒ 同平面谁盖谁不定、实拍发暗像在底板后）；
                //   与三颗文字同取 `QCounterInk`(3107) ⇒ 严格高于底板 3106。
                MenuDraw.Rect(box, CardArt.MenuUi("40k_general_icon_card_amount"),
                              new PxRect(CcImL, CcImT, CcImR, CcImB), "Duplicate image", QCounterInk, null, true);
            }
        }

        // ---- 通配符条（`Wildcard Segment` + `WIldcard Counter`）----
        void BuildWildcards(Transform panel)
        {
            // 🔴 **2026-10-18（用户报「万能卡图标消失 / 数字外方框形制不对」· 写手 W12 查实）**：
            //   原来这条底板走 `Rect`（`Image.Type = Simple` 拉伸、**无 tint = 白**）⇒ 画成一条**亮白弧**；
            //   原版是 **Sliced 九宫 `m_Border 15,15,15,15`** + **`m_Color (0.462,0.462,0.462,1)` 灰**
            //   （判据 = `WIldcard Display/Background` 的 prefab 值；同族已按这条改过的两处 =
            //    `Deck/DeckRuntime.cs`（`N57`）与 `Shell/CollectionWindow.cs`，⛔ 三处口径必须同一份）。
            //   贴图 44×39（= 九宫 UV 的源尺寸），框 320×44。
            //   🔴 **同时修的一处真缺陷**：底板与那 4 颗图标原来**同为 `QCdRow`(3116) + 同一平面**
            //   ⇒ 「谁盖谁」不可控（本仓既有坑）—— 实际表现就是**图标被底板盖掉**、而数字在
            //   `QCdText`(3117) 高于底板所以活着。⇒ 底板留在 `QCdRow`、**图标抬到 `QCdText`**（下一处）。
            MenuDraw.Nine(panel, CardArt.MenuUi("40k_topmarquee_currency_display_BW"),
                          new PxRect(WcBgL, WcBgT, WcBgR, WcBgB), new Vector4(15f, 15f, 15f, 15f),
                          44f, 39f, QCdRow, new Color(0.462f, 0.462f, 0.462f, 1f), true, "Wildcard Bg");
            for (int i = 0; i < WildcardIcons.Length; i++)
            {
                float x = WcX0 + WcStep * i;
                // 🔴 队列 `QCdRow` → **`QCdText`(3117)**：必须**严格高于**底板那条（3116），否则又会被它盖掉。
                //   ⚠️ 与数字同一档（3117）**不冲突**：几何上不重叠 —— 图标占 `x .. x+30`，
                //      数字框从 `x+30` 起（`WcCountWrapPx = 41` 宽，下一格在 `x+75`）⇒ 两者**边界相接、零重叠**。
                MenuDraw.Rect(panel, CardArt.MenuUi(WildcardIcons[i]), new PxRect(x, WcBgT, x + 30f, WcBgB),
                              "Wildcard Icon " + i, QCdText, null, true);
                // 🔴 **2026-09-27 补 `keepAspect`（PA 普查抓的）**：原版 `WIldcard Counter/Counters/*/Icon`
                //   4 件全是 PA=1 + Simple（RT1211/1354/1344/1583），贴图 **42×51 / 41×51** 塞进 30×44
                //   ⇒ 原版实绘 **30×36.4（37.3）**，我们拉伸成 30×**44** ⇒ **高 ×1.18~1.21**。
                //   ⚠️ 同一件在收藏窗（`Shell/CollectionWindow.cs` 里那处 `keepAspect` 补）与卡组编辑（`Deck/DeckRuntime.cs` 里那处 `keepAspect` 补）也是同一错，三处一起修。
                // 🔴 **2026-10-18 改判（铁律 5）**：这里原来写死 `DeckRuntime.WcCountText`（= `"99"` 常量）。
                //   **那条口径作废** —— 用户当天拍板「照参考图布置两块面板」⇒ 创建副本会**真扣**通配符
                //   （`DoCraft` → `TrySpendWildcard`），数字还钉在 99 就是**画的和用的对不上**。
                //   ⇒ 本窗 4 格改读**真库存**（落盘，见「存档」那一段）。🆕 2026-10-26（F7）：读 **`(army, rarity)`** 那桶，见下面那句。
                //   ⚠️ **本窗之外还欠两处**：`Shell/CollectionWindow.cs` 与 `Deck/DeckRuntime.cs` 里
                //   那两条计数仍读 `DeckRuntime.WcCountText`（同一个 `"99"` 常量；**不在本笔白名单**）
                //   ⇒ 扣过之后那两处会与本窗**不一致**，已报回调度台。
                //   原版语义：那 4 个数是 `WildcardDisplay` 的库存直出、跟着**指针悬停那张卡**的阵营走。
                //   🆕 **2026-10-26（F7 · 任务 ①）**：把那一层真的接上 —— 键从「只看稀有度」升成
                //   **`(army, rarity)`**（`CardProgress.Wildcards(army, rarity)`），army 取**本窗正在看的这张卡**的
                //   `Faction`（原版那颗指针悬停卡 = 本窗这张）。⚠️ 旧存档里的键是纯稀有度串 = 「不分阵营」那一桶，
                //   仍在（`WildKey`），所以升级后数字会**从旧桶切到新桶**（各自按 99 起算）—— 如实标。
                MenuDraw.Text(panel, new PxRect(x + 30f, WcBgT, x + 30f + DeckRuntime.WcCountWrapPx, WcBgB),
                              CardProgress.Wildcards(Card != null ? Card.Faction : null, WildcardRarities[i]).ToString(), Color.white,
                              "Wildcard Count " + i, WcPx, QCdText,
                              // 🔴 **2026-10-17（`A1229`）**：这一处原来**没传四格**（另两个宿主传了）——
                              //   现按同一份共用常量补上。判据 = 原版
                              //   `WIldcard Counter/Counters/{Common,Rare,Epic,Legendary}/Counter`
                              //   **四颗逐值相同**：`m_fontSize 32.6` · `auto[10~38]` · `base 45` · 折行 1 · 框 41×44
                              //   （出处 → `R5_包装层菜单族.md` §2 #1 · `R6` §2·F #38）。
                              DeckRuntime.WcCountWrapPx, DeckRuntime.WcCountAutoMinPx,
                              DeckRuntime.WcCountAutoMaxPx, DeckRuntime.WcCountAutoBasePx, face: TmpFont.Face.LatinCardBody);
            }
            var fac = DeckRuntime.FactionIcon(Card.Faction);
            if (!string.IsNullOrEmpty(fac))
                MenuDraw.Rect(panel, CardArt.MenuUi(fac), new PxRect(1470f, 71f, 1550f, 156f),
                              "Army Icon", QCdRow, null, true);
        }

        // ============================================================ 行为

        /// <summary>点遮罩以外的东西不该关窗 —— 这条给自检/上层用。</summary>
        public void ToggleLore()
        {
            LoreVisible = !LoreVisible;
            RefreshLore();
            Debug.Log("[CardDetail] `Show Card Text` ⇒ 风味文本条 " + (LoreVisible ? "显示" : "藏起")
                    + (string.IsNullOrEmpty(_loreText) ? "（⚠️ 这张卡**没有官方 Lore** ⇒ 底板本来就不亮）" : ""));
        }
        /// <summary>风味条（`LowerSection/FlavourTextBG` + `LoreText`）**现在**露着没有。
        /// 🔴 两个条件**缺一不可**：① 眼睛钮的开关（`LoreVisible`，原版 `Show Card Text`）·
        /// ② **这张卡真的有官方 Lore**（原版 `SetCardLore.c:24-27`：`SetActive(loreObjectBG, !IsNullOrEmpty(flavourText))`）。
        /// ② 由 <see cref="BuildLoreText"/> 写进 `_loreText`（没有就置 null 并把 bg 关掉）。</summary>
        void RefreshLore()
        {
            var bg = Find(transform, "FlavourTextBG");
            if (bg != null) bg.gameObject.SetActive(LoreVisible && !string.IsNullOrEmpty(_loreText));
        }

        /// <summary>下缘那两颗钮**按卡决定建不建**（原版 `ShowCard` 与 `CardSwapFinished` 里那两条
        /// `SetActive`）。判据只此一份 → `CardButtons`（那里写了原版出处与我们的等价物：
        /// **语音钮** = 这张卡有没有声音；**眼睛钮** = `type` 是 `unit`/`hero`）。
        /// ⚠️ 换位收尾要跟着换 —— 认的是**新前台**那张（原版 `CardSwapFinished` 同款）。</summary>
        void RefreshButtons()
        {
            if (_voiceBox != null) _voiceBox.gameObject.SetActive(HasCard && CardButtons.HasVoice(Card));
            if (_eyeBox != null) _eyeBox.gameObject.SetActive(HasCard && CardButtons.HasTextButton(Card));
        }

        /// <summary>🆕 **2026-10-12（A1699）切异画档** —— 原版 `AlternateArtPanel.NavigationButtonClick(bool isLeft)`
        /// → `SwapStyle(bool isLeft)`（判据全文 → `AltStyleIndex` 那一节的注释）。
        ///
        /// <para>口径逐条照原版：**① 只在「有异画风格」时动**（没有时那两颗钮的原版实现是整块关着的）；
        /// **② `index ± 1`**（`dir`）+ **③ 在 `0..Count` 上回绕**（0 = 原画，1..Count = 该卡的第 N 种异画）；
        /// **④ 换完重画** —— 原版是 `SetStyle` 里 `BasicCardUI.SetCardImage(前台那张, 该风格图)`，
        /// 我们这一侧等价物 = 重跑 `Build()`（`CardView` 的立绘层在 `Create` 那一刻按 `artOverride` 建，
        /// 见 `BuildCardStack` 里那句）。</para>
        /// <para>⚠️ **原版 `NavigationButtonClick` 那两下 `set_interactable(0)` / `(1)` 我们没有复刻**：
        /// 它挡的是「切图是异步加载、切到一半再点会串档」；我们这侧是**同步取 `Resources` 缓存**
        /// （`CardArt.AltArt` → `Get` 走 `_cache`），不存在那个窗口 —— **如实标注为偏离**，
        /// ⛔ 不要为了「像」而加一个没有对象的闸。</para></summary>
        public void ChangeAltStyle(int dir)
        {
            var styles = AltStylesOf(Card != null ? Card.Id : null);
            if (styles.Count == 0)
            {
                Debug.Log("[CardDetail] 切异画：这张卡**一种异画都没有** ⇒ 什么都不做"
                        + "（原版那一支里整块面板本来就是关着的；出声，不静默）");
                return;
            }
            int n = styles.Count + 1;                                  // 0 = 原画 + N 种异画
            AltStyleIndex = ((AltStyleIndex + dir) % n + n) % n;       // 回绕（原版 `SwapStyle.c:30/:36`）
            string which = AltStyleIndex == 0
                ? "原画"
                : CollectionWindow.StyleLabel(styles[AltStyleIndex - 1].Style);
            Debug.Log("[CardDetail] 切异画 → 第 " + AltStyleIndex + "/" + styles.Count + " 档「" + which
                    + "」（原版 `AlternateArtPanel.SwapStyle`：`index ±1` 后回绕 · 0 = 原画；"
                    + "换的是**前台那张**的图 —— 判据 `SetStyle.c:47-52` 的 `BasicCardUI.SetCardImage`）");
            RebuildKeepingState();
        }

        /// <summary>点「创建副本」那颗钮 —— 🔴 **2026-10-24 改判（主对话裁定）：真发请求 + 同一拍播特效**。
        ///
        /// <para>**为什么不单接特效**：用户 2026-10-18 曾拍板「点击副本，但是不起作用」；2026-10-24
        /// 主对话按「**⛔ 不合成却播特效 = 假反馈**」把它改成**两半一起做**（判据 →
        /// `资料/任务线/特效线/任务总表.md` 那条「锻造按钮的完整链路（请求 + 特效）」）。</para>
        ///
        /// <para>**链路的形状照原版**（`CraftingPanel__TryCraftingInternal.c`）：
        /// ① **先发请求**（`CardServices__CraftCard` 的本地等价物 = <see cref="DoCraft"/>：
        ///   扣 1 张同稀有度通配符 + `owned +1` + 落盘）；② **同一次调用里**再
        ///   `CraftingPanel__DoVFX()`（`CraftingPanel__TryCraftingInternal.c:51`）—— **不回调、不等服务端**。
        /// 失败那一支原版走 `OnFail_22_1`（`ErrorPopupWindowController.ShowErrorMessage(10)`）、**不播** ⇒
        /// 我们这里同样是「请求失败 ⇒ **一件特效都不播**」，只出声。</para>
        ///
        /// <para>⚠️ **货币不扣**：单机资源固定 2000（用户口径「不做真实经济」）；这里动的只有**通配符**，
        /// 那正是原版 `This will consume a wildcard` 说的那一样。通配符库存是本地存档
        /// （`CardProgress.Wildcards`，初始 99/档、没有服务端发放源 —— 如实标注的偏离）。</para>
        ///
        /// <para>🔴 **2026-10-24（A6）补齐原版的【闸】**（`CraftingPanel__TryCrafting.c:26-49` 逐句）：
        /// <code>
        /// if (card.Rarity != 4) goto normal;                       // 4 = Legendary
        /// if (InventoryManager.GetOwnedCount(card) != 1) goto normal;
        /// WindowsManager.ShowPopUp(MenuShop/ExtraLegendaryWarning, localizeTexts:1, closeOnEsc:0,
        ///                          [Cancel(OnPress=null), OK(OnPress = &lt;TryCrafting&gt;b__21_0)])
        /// return;                                                  // ← 这一次**不合成、不播**
        /// normal: TryCraftingInternal();
        /// </code>
        /// ⇒ 本方法现在只做**那一层闸**：传奇且拥有数 **== 1** ⇒ 弹确认窗后 `return`；其余一律
        /// <see cref="CraftNow"/>（= `TryCraftingInternal`）。⛔ 别把闸写进 <see cref="TryCraft"/> /
        /// <see cref="DoCraft"/> —— 原版那两半在 `TryCraftingInternal` 里，**确认窗的 OK 就是直调它**，
        /// 闸再写一份会让 OK 自己又弹一次窗（死循环）。
        ///
        /// <para>⚠️ **原版条件是 `== 1`**（`!= 1 ⇒ normal`）—— ⛔ 不是 `&lt;= 1` / `&lt; 2`。</para></summary>
        public void OnCraftClicked()
        {
            if (NeedsLegendaryCraftConfirm())
            {
                ShowLegendaryCraftConfirm();
                return;                                  // = 原版那一支的 `return`（不合成、不播）
            }
            CraftNow();
        }

        /// <summary>= 原版 `CraftingPanel.TryCraftingInternal`（**闸之后** —— 不需要确认、或确认窗点了 OK 时走）：
        /// ① 先发请求（<see cref="TryCraft"/> → <see cref="DoCraft"/>）；② **同一次调用里**播那两件特效。
        /// <para>⛔ 别在它里面再判一次「要不要确认」—— 原版 `TryCraftingInternal` 没有那道闸（OK 的回调
        /// `<TryCrafting>b__21_0` 调的就是它本身，判了会再弹一次窗）。</para></summary>
        void CraftNow()
        {
            // 🔴 **2026-10-25（执行代理 E6 · 账 `未分类_其他` #116）**：原版 `CraftingPanel.TryCraftingInternal`
            //   **首句**就是 `options.ResetDisplayOrder()`（`CraftingPanel.cs:655`）—— 先把**主卡**换回前台，
            //   再发请求、再播那两件合成特效。为什么必须在**这里**：`PlayCraftVfx` 的「卡那件」落点 = **前台那张**
            //   （`SlotViews[0]`，判据 `CraftingPanel__DoVFX.c`）⇒ 玩家先点过相关卡的话，不先复位就会把特效
            //   打在**那张相关卡**身上。⚠️ 原版这句在**闸与请求之前**（`TryCraft` 失败时它也已经执行过）。
            ResetDisplayOrder();
            int rarity;
            if (!TryCraft(out rarity)) return;
            PlayCraftVfx(rarity);
        }

        /// <summary>原版 `CraftingPanel.TryCrafting` 那道闸的**唯一判据**：
        /// `rarity == Legendary(4)` **且** `GetOwnedCount(card) == 1`。
        /// <para>稀有度换算只走 <see cref="CraftRarityIndex"/>（1..4，legendary = 4）、
        /// 拥有数取 <see cref="CardProgress.Owned"/> —— ⛔ 别在调用点另写一份 `rarity == "legendary"`。</para></summary>
        bool NeedsLegendaryCraftConfirm()
        {
            // 🆕 2026-10-26（F7）：原版 `TryCrafting` 的**第一句**是 `if (!willCraftAlternateArt) { …传奇确认… }`
            //   （`out_cpp2il_dev_ilspy/CraftingPanel.cs:641-660`）⇒ 合成异画那一支**跳过**这道闸。
            if (WillCraftAlternateArt) return false;
            return Card != null
                && CraftRarityIndex(Card.Rarity) == 4
                && CardProgress.Owned(Card.Id, Card.Rarity) == 1;
        }

        /// <summary>🆕 **2026-10-26（F7）**：原版 `CraftingPanel.willCraftAlternateArt` 的等价物 ——
        /// 「当前展示的是**还没解锁的异画**」⇒ 这颗钮合成的是**异画**（不是再买一张副本）。
        /// <para>判据 = `ArtStyleChanged`（`out_cpp2il_dev_ilspy/CraftingPanel.cs:558-620`）：
        /// `willCraftAlternateArt = (alternateArtCard != null) && !HasItem(alternateArtCard) && HasItem(original)`。
        /// ⚠️ 第三项（拥有原卡）在本工程**恒真**（拥有数 = 给足口径，任何 id ≥ 1）⇒ 只留前两项。</para></summary>
        bool WillCraftAlternateArt
        {
            get
            {
                return AltStyleIndex > 0 && Card != null
                    && HasAltArtStyle(Card.Id) && !CardProgress.IsAltArtUnlocked(Card.Id);
            }
        }

        /// <summary>弹那扇确认窗 = 原版 `WindowsManager.ShowPopUp(正文, localizeTexts:1, closeOnEsc:0,
        /// primaryButton, secondButton)`；宿主 = `PopUpGameWindow` 的 **2 按钮版**（`MessagePopupWindow2Buttons`）。
        /// <para>两颗钮**照原版顺序**：**左 = `Cancel`**（= `primaryButton`，原版 `OnPress = null`，
        /// 只会被 `PopUpWindowButtonPressed` 那个「每颗钮都挂」的监听关窗）· **右 = `OK`**
        /// （= `secondButton`，`OnPress` = `<TryCrafting>b__21_0` ⇒ `TryCraftingInternal`）。</para>
        /// <para>🔴 **2026-10-24（审查修复代理 `F3` · 铁律 5 就地订正 · 审 `P2-2`）**：本段原来写
        /// 「我们的 `WindowsManager.ShowMessagePopUp` **会复用还开着的那一扇**（原版 `LoadPopup` 是
        /// **先 `CloseWindow` + `Destroy` 旧的、再按按钮数 `Instantiate`**）⇒ 若场上还开着一扇 **1 按钮版**实例，
        /// 这颗 `OK` 就画不出来」—— **【已过期，那条机制差不存在了】**。</para>
        /// <para>**现状**（见紧接下面 `ShowLegendaryCraftConfirm` 开头那个 🆕 段）：`A11` 已在同一天把
        /// `ShowMessagePopUp` **照原版改成「每次销毁旧的 + 按按钮数重建」**（判据逐句 → 那边方法的 doc）
        /// ⇒ 正常路径上**不会**再出现「1 钮版实例 + 要两颗钮 ⇒ `OK` 画不出来」。
        /// 下面那段前置关闭**降级为第二道闸**（万一将来那一边又退化成「复用」才用得上）。</para>
        /// <para>**历史**（改前为什么这么写）：旧的复用语义下 `1 钮版` 实例会被留下来、`OK` 画不出来
        /// ——`A6` 当年就是这么发现的；当时用「先关掉逼它重开」绕过去，并**把那处机制差出声**（⛔ 不是静默绕开）。
        /// **错因**：这一段写于 `A11` 改口径之前，改完没有回来订正这几行（两句说法打架 → 铁律 5 / 6）。</para></summary>
        void ShowLegendaryCraftConfirm()
        {
            var mgr = WindowsManager.Get();
            // 🆕 **2026-10-24（`A11`）：这里降级成【第二道闸】** —— 原版
            //   `WindowsManager._LoadPopup_d__55__MoveNext.c:20-45` 每次都 `CloseWindow` + `Destroy` 旧的、
            //   再按按钮数挑 prefab `Instantiate`；`WindowsManager.ShowMessagePopUp` 已在同一天照它改完
            //   （判据与逐句对照 → 那边方法的 doc）⇒ **正常路径上这一段不会触发**。
            //   留着它只为一件事：万一将来有人把 `ShowMessagePopUp` 改回「复用同一扇」，这里还能兜住
            //   （1 钮版实例 + 要两颗钮 ⇒ OK 画不出来，A6 当年就是这么发现的）。
            var stale = mgr.popUpWindow as PopUpGameWindow;
            if (stale != null && stale.gameObject.activeSelf && !stale.TwoButtons)
            {
                Debug.Log("[CardDetail] 场上的消息弹窗是 **1 按钮版** ⇒ 先关掉，好按「两颗钮」重开一扇"
                        + "（⚠️ 这是**第二道闸**：`WindowsManager.ShowMessagePopUp` 现在照原版每次销毁重建，"
                        + "正常不会走到这里 —— 走到这里说明那一边又退化成「复用」了）");
                mgr.HidePopUp(true);
                // ⚠️ 关掉之后还要**销毁**：原版那一句 `Object.Destroy` 就是这个意思
                //   （我们的 `Close()` 只 `SetActive(false)`，不销毁 ⇒ 不销毁就会在锚点下留一具尸体）。
                CollectionWindow.DestroySafe(stale.gameObject);
            }
            CraftConfirmPopup = mgr.ShowMessagePopUp(
                KeyLegendaryCraftWarning,
                PopUpGameWindow.KeyCancel, HideCraftConfirm,                       // 左 = Cancel：只关窗
                KeyCraftConfirmOk, () => { CraftNow(); HideCraftConfirm(); });     // 右 = OK：先合成 → 再关窗
        }

        /// <summary>传奇合成确认窗的那三句文案的**术语键** —— 反编译 `CraftingPanel__TryCrafting.c` 里
        /// `ShowPopUp` 的四个实参逐个对上（**地址表实读**，办法见 `资料/全量反编译_入口与用法.md` ⑤：
        /// `stringliteral.json` 的 `address` 就是 RVA、`DAT_0x184XXXXXX = 0x180000000 + address`）：
        /// <list type="bullet">
        /// <item>`DAT_1842d24e0`（正文）= <c>MenuShop/ExtraLegendaryWarning</c></item>
        /// <item>`DAT_1842be120`（左钮 `primaryButton`）= <c>MainMenu/General/Cancel</c></item>
        /// <item>`DAT_1842be718`（右钮 `secondButton`）= <c>MainMenu/General/OK</c></item>
        /// </list>
        /// <para>⚠️ 正文那条键**在 `MenuShop/` 命名空间下**（原版就是这么复用的，⛔ 不是我们挑的）；
        /// 官方本地化表里中英文都齐（`Core/Loc.cs` 有这条：zh「请记住，您的卡组中只能使用每张传奇牌的
        /// 一份副本。……」/ en「You can only use one copy of each legendary card in your deck. ……」）。
        /// ⚠️ 原版 `localizeTexts = 1` ⇒ 这三条都过 `LocalizationManager.GetTranslation`
        /// （我们的 `PopUpGameWindow.Term`）。</para></summary>
        public const string KeyLegendaryCraftWarning = "MenuShop/ExtraLegendaryWarning";
        public const string KeyCraftConfirmOk = "MainMenu/General/OK";

        /// <summary>最近一次那扇**传奇合成确认窗**（自检读它；关掉之后是 `null`）。
        /// 类型 = <see cref="PopUpGameWindow"/>（原版 `popupWindowTwoButtons` 的宿主类）。</summary>
        public PopUpGameWindow CraftConfirmPopup { get; private set; }

        /// <summary>关掉确认窗 —— = 原版 `PopUpGameWindow.PopUpWindowButtonPressed`（`ConfigurePopUp` 给
        /// **每一颗**钮都挂的那个第二监听）→ `WindowsManager.HidePopUp`。
        /// <para>⚠️ 我们的 `WindowButton.onClick` 不会自动关窗（原版那颗钮的 `OnPress` 与「关窗」是
        /// **两个监听**，我们只能把两件事都写进回调里）⇒ Cancel 那颗也走这里。</para>
        /// <para>🔴 关不掉**出声**（红线）：`HidePopUp` 的判据是「顶窗就是它」，万一有人在我们头上又开了
        /// 一扇，它就不关 —— 那种情况不许说成「已经关掉了」。</para></summary>
        public void HideCraftConfirm()
        {
            var win = CraftConfirmPopup;
            CraftConfirmPopup = null;
            if (win == null) return;                           // 本来就没开（幂等）
            var mgr = win.Manager != null ? win.Manager : WindowsManager.Instance;
            if (mgr != null) mgr.HidePopUp();                  // 判据只留 `WindowsManager.HidePopUp` 一处
            else win.Close();                                  // 没有管理器（自检边角）⇒ 走最底那一层，别把模态卡死
            if (win != null && win.gameObject != null && win.gameObject.activeSelf)
                Debug.LogWarning("[CardDetail] 合成确认窗**没关掉**（`WindowsManager.HidePopUp` 没命中 ——"
                               + "多半是它上面又开了一扇窗）⇒ 窗仍开着，⛔ 不是已关。");
        }

        /// <summary>「创建副本」的**请求那一半**（= 原版 `CraftingPanel.TryCraftingInternal` 的前半段）。
        /// 成功返回 `true` 并给出 **1 基 rarity**（= `craftVFXs` 的下标 + 1，判据
        /// <see cref="CraftRarityIndex"/>）；失败**出声、返回 `false`**（调用方据此不播特效）。
        /// <para>唯一扣减口 = <see cref="DoCraft"/>（⛔ 别在这里另写一份扣减）。</para></summary>
        bool TryCraft(out int rarity)
        {
            rarity = 0;
            if (Card == null)
            {
                Debug.LogWarning("[CardDetail] 「创建副本」**请求不发**：窗上没有卡（`Card == null`）");
                return false;
            }
            rarity = CraftRarityIndex(Card.Rarity);
            if (rarity < 1)
            {
                rarity = 0;
                Debug.LogWarning("[CardDetail] 「创建副本」**请求不发**：稀有度「" + Card.Rarity
                               + "」不在原版 `craftVFXs` 的 1..4 里（`special` 那档原版整块不建）");
                return false;
            }
            // 🆕 **2026-10-26（F7 · 任务 ①·异画）**：合成异画那一支 —— 原版 `TryCraftingInternal`
            //   （`out_cpp2il_dev_ilspy/CraftingPanel.cs:660-700`）在 `willCraftAlternateArt` 时走
            //   `CardServices.CraftAlternateArt(alternateArtPanel.currentAlternateArtCard, …)`，
            //   **不是** `CraftCard`。特效那一步两支共用（原版 `DoVFX()` 在分支**之后**、无条件跑）。
            if (WillCraftAlternateArt)
            {
                var altStyles = AltStylesOf(Card.Id);
                int ai = Mathf.Clamp(AltStyleIndex - 1, 0, Mathf.Max(0, altStyles.Count - 1));
                string style = altStyles.Count > 0 ? altStyles[ai].Style : CollectionWindow.StyleDefault;
                if (!CardProgress.CraftAlternateArt(Card.Id, style, Card.Faction, Card.Rarity))
                {
                    Debug.Log("[CardDetail] 「合成异画」请求失败 ⇒ **不播特效**"
                            + "（判据 = 原版 `TryCraftingInternal` 只在请求发出后调 `DoVFX`；失败走 `OnFail`）");
                    return false;
                }
                RebuildKeepingState();     // 解锁后「已拥有」那一档要重画（标题/锁/描述都跟着变）
                return true;
            }
            if (!DoCraft())
            {
                // 失败原因与后续提示已在 DoCraft 里出声（原版这一支 = `OnFail_22_1` 的 ErrorPopup）。
                // 🔴 这里**必须**返回 false：原版失败**不调 `DoVFX`** ⇒ 我们也不许播（否则就是假反馈）。
                Debug.Log("[CardDetail] 「创建副本」请求失败 ⇒ **不播特效**"
                        + "（判据 = 原版 `TryCraftingInternal` 只在请求发出后调 `DoVFX`；失败走 `OnFail`）");
                return false;
            }
            return true;
        }

        /// <summary>「创建副本」的**特效那一半** = 原版 `CraftingPanel.DoVFX()`（逐句 →
        /// `普查产出_1023e/A31_特效接线.md` §2·1 与 `WarpforgeVFX/Runtime/WarpforgeUiEffect.cs` 文件头）：
        /// **两件**——按钮那道（`ParticleButton`）与前台卡那道（`ParticleCard`），各按 rarity 选 prefab。
        /// <para>落点照原版取**目标节点当时的世界位置**：按钮 = `Craft Bg` 节点；卡 = **前台那张**
        /// （`SlotViews[0]`，扇形槽 0）。⛔ 原版 `SetParent` 保**世界缩放**，所以这里传的父节点必须是
        /// **窗根**（`lossyScale = 1`）—— `WarpforgeUiEffect.PlayUi` 的护栏会替我们出声。</para></summary>
        void PlayCraftVfx(int rarity)
        {
            var btn = Find(transform, "Craft Bg");
            var front = SlotViews[0];
            var root = transform;                    // 窗根（`WindowsManager.AttachToAnchor` 把它归到 Holder，缩放 = 1）
            Vector3 btnWorld = btn != null ? btn.position : Vector3.zero;
            Vector3 cardWorld = front != null ? front.transform.position : btnWorld;
            if (btn == null || front == null)
                Debug.LogWarning("[CardDetail] 「创建副本」特效的落点少了一个："
                               + (btn == null ? "`Craft Bg` 不在" : "") + (btn == null && front == null ? " / " : "")
                               + (front == null ? "前台卡 `SlotViews[0]` 为空" : "")
                               + " ⇒ 缺的那件照旧不播（不静默）");
            // 两件都是 `WarpforgeUiEffect.PlayWildcardCraft`（= 原版 `craftVFXs[]` 表 + `.PlayUi` 组合口）：
            //   · onButton: true  = `Wildcard_Use_Button <rarity> <档名>`
            //   · onButton: false = `Wildcard_Use_Card   <rarity> <档名>`
            // ⚠️ 表里 **rarity 5** 是原版原值（Button 复用 4 / Card 回落 1）；我们四档才能合成 ⇒ 走不到。
            var pBtn = WarpforgeVFX.WarpforgeUiEffect.PlayWildcardCraft(rarity, true, root, btnWorld);
            var pCard = WarpforgeVFX.WarpforgeUiEffect.PlayWildcardCraft(rarity, false, root, cardWorld);
            if (pBtn == null || pCard == null)
                Debug.LogWarning("[CardDetail] 「创建副本」特效**没播全**（"
                               + (pBtn == null ? "按钮那件 = null" : "按钮那件 OK") + " / "
                               + (pCard == null ? "卡那件 = null" : "卡那件 OK")
                               + "）—— 最常见的原因是效果库缺条目 / prefab 引用为空（`Tools > Warpforge > 生成效果库`）");
            else
                Debug.Log("[CardDetail] 「创建副本」特效：rarity " + rarity + " ⇒ 「"
                        + WarpforgeVFX.WarpforgeUiEffect.WildcardCraftPrefab(rarity, true) + "」@ 钮 · 「"
                        + WarpforgeVFX.WarpforgeUiEffect.WildcardCraftPrefab(rarity, false) + "」@ 前台卡"
                        + "（判据 = 原版 `CraftingPanel__DoVFX.c`：Instantiate 在目标节点世界位置、保世界缩放）");
        }

        /// <summary>创建副本：**扣 1 张同稀有度通配符 + 拥有数 +1 + 落盘 + 重画**（= 原版 `CardServices.CraftCard` 的一半）。
        ///
        /// <para>🔴 **2026-10-24 就地订正（铁律 5）：本方法重新有了 UI 调用点** ——
        /// 链路 = `CraftHit` → `OnCraftClicked` → `TryCraft` → **本方法** → `PlayCraftVfx`
        /// （主对话裁定「请求 + 特效一起做」；2026-10-18 那版「不由 UI 调用」已作废，见 `OnCraftClicked`）。</para>
        ///
        /// <para>原版那一支（`CardServices__CheckForCardCrafting.c` / `CraftingPanel__TryCrafting.c`）：
        /// 按 **army + rarity** 找通配符且数量 &gt; 0 ⇒ 扣 1、`owned +1`（拥有数无上限）。
        /// ✅ **2026-10-26（F7 · 任务 ①）就地订正（铁律 5）**：本段原来写「**我们的等价物少一个维度**：
        /// 通配符库存只按稀有度记（4 档）、不区分阵营 ⇒ 如实标注为一处偏离」—— **那个偏离已销**：
        /// 库存键升成 `army|rarity`（`CardProgress.WildKey`），本方法读的是 `Card.Faction` + `Card.Rarity`
        /// 两个维度；旧的纯稀有度键只当「不分阵营」的历史桶（兼容存档与既有自检调用点）。
        /// 🔴 **2026-10-24（A6）就地订正（铁律 5）**：原来这里写「原版『传奇且 `owned==1` 先弹确认窗』
        /// 那一支**没做**」—— **现在做了**，但**不在本方法里**：闸在 `OnCraftClicked`（= 原版
        /// `TryCrafting` 那一层）。本方法对应的是 `TryCraftingInternal`（闸**之后**）⇒ 它**不该**再判一次
        /// （确认窗的 OK 直调这条链，再判会自己又弹一次窗）。</para>
        /// <para>返回 `false` = **请求没发出去**（空卡 / 通配符 0 / 扣减失败）。调用方（`TryCraft`）据此
        /// **不播特效** —— 原版失败走 `OnFail_22_1`、**不调 `DoVFX`**。</para></summary>
        public bool DoCraft()
        {
            if (Card == null) return false;
            // 🆕 **2026-10-26（F7 · 任务 ①）**：两个维度（`Card.Faction` + `Rarity`）+ `CanCraft()` 闸。
            //   判据 = 原版 `CardServices__CraftCard.c` 的谓词（`w.cardArmy == ogCard.cardArmy &&
            //   w.cardRarity == ogCard.Rarity`，**只有精确匹配、没有兜底** —— 见 `CardProgress.MatchWildcard`）。
            var wm = CardProgress.MatchWildcard(Card.Faction, Card.Rarity);
            if (!CardProgress.CanCraftCard(Card) || !wm.Craftable)
            {
                Debug.LogWarning("[CardDetail] 创建副本**失败**：「" + Card.Name + "」（" + Card.Faction + "/" + Card.Rarity
                        + "）：" + (CardProgress.CanCraftCard(Card) ? "" : "`CanCraft()` 闸不放行；")
                        + (wm.Craftable ? "" : "通配符 0 张"
                            + (wm.Fallback ? "（同阵营兜底命中 `" + wm.Rarity + "` 那桶 " + wm.Count
                                             + " 张 —— 原版兜底**不让合成通过**）" : ""))
                        + " —— 原版 `CraftingPanel__CheckButtons.c` 同支：没通配符 ⇒ 钮 `interactable=false`；"
                        + "走到这里说明有人绕过了灰钮（本方法照样拒绝、**不播特效**）");
                return false;
            }
            // 🔴 扣减的结果**必须判**：`TrySpendWildcard` 在竞争 / 存档异常时可能返回 false，
            //   不判就会「没扣成功却 +1 张卡」（静默送卡）。原版那一支是「服务端受理才 owned+1」。
            if (!CardProgress.TrySpendWildcard(Card.Faction, Card.Rarity))
            {
                Debug.LogWarning("[CardDetail] 创建副本**失败**：扣通配符那一步没成功（「" + Card.Faction + "/" + Card.Rarity
                               + "」现有 " + CardProgress.Wildcards(Card.Faction, Card.Rarity) + " 张）⇒ 不做后面的 +1、不播特效");
                return false;
            }
            // 🆕 **2026-10-31（`B104_P3`）**：`AddOwned` 的两个落盘口原来都不判 ⇒ 没写下去也当成功。
            //   现在：拥有数没落盘 ⇒ **把刚扣的那张通配符退回**（否则玩家白扣一张）+ 出声 + 回 `false`
            //   （⛔ 不播特效、⛔ 不报「创建副本」成功 —— 原版这一支是「服务端受理才 owned+1」）。
            if (!CardProgress.AddOwned(Card.Id, Card.Rarity, 1))
            {
                bool refunded = CardProgress.RefundWildcard(Card.Faction, Card.Rarity);
                Debug.LogError("[CardDetail] 创建副本**失败**：「" + Card.Name + "」的拥有数**没能落盘** ⇒ 扣掉的那张通配符"
                             + (refunded ? "**已退回**" : "**退回也没落盘**（见上一条 `CardProgress` 的 LogError；盘上仍是被扣过的值）")
                             + "；这次不算成功、不播特效");
                return false;
            }
            Inventories.Wildcards.UpdateItemCollection();   // 🔴 2026-10-27（`B9_W63WC` 改动请求 1）：扣成功才发刷新信号（原版 `UpdateItemCollection` 里 `Signal.Raise` 的等价物）
            Debug.Log("[CardDetail] 创建副本：「" + Card.Name + "」拥有数 → "
                      + CardProgress.Owned(Card.Id, Card.Rarity)
                      + "；扣 1 张「" + Card.Faction + "/" + Card.Rarity + "」通配符（剩 "
                      + CardProgress.Wildcards(Card.Faction, Card.Rarity) + "）"
                      + " —— 原版 `CardServices.CraftCard`：**同阵营同稀有度** 1 张通配符 ⇒ owned +1");
            RebuildKeepingState();
            return true;
        }

        /// <summary>🆕 **2026-10-12（A1699）**：点异画面板那颗价签（`Buy Original Card`）。
        /// 原版那条链**本地走不通** —— `AlternateArtPanel__BuyOriginalCard.c` 是 `WindowsManager.ShowPopUp(<确认弹窗>)`
        /// + `PlayfabWrapper.GenericCloudScriptHandler`（**服务端 CloudScript**），价格来自远端 `ItemsConfig.GetOriginalArtPrice`。
        /// ⇒ **B 档（依赖服务器）**：点了弹官方「连不上服务器」横幅（`CustomErrors/InternetUnreachable`）+ 日志出声，
        /// **⛔ 不扣资源、不改存档、不假装买成功**（`🔶 自己设计` 的标记写在本方法体内那一行注释里）。</summary>
        public void OnBuyOriginalCardClicked()
        {
            // 🆕 **原版第一句**（`AlternateArtPanel__BuyOriginalCard.c:26-28`；ILSpy `AlternateArtPanel.cs:639`）：
            //   `WindowsManager.ShowPopUp("MenuShop/WaitingPopup", localizeTexts:true, closeOnEsc:false, 无钮)`
            //   = **本地可做的那一段**（同 `Shell/ShopTabPage.cs:770-789` 的现成写法，⛔ 不加延迟）。
            //   ⚠️ `:1889-1892` 那段注释把这一句写成「确认弹窗」，与 `.c` 不符（已就地订正，见下）。
            var wm = Manager != null ? Manager : WindowsManager.Instance;
            if (wm != null) wm.ShowMessagePopUp(ShopTabPage.WaitingPopupTerm, null, null, null, null, closeOnEsc: false);
            // 请求发不出去（服务器已关服）⇒ 走原版**失败回调**第一句 `WindowsManager.HidePopUp(forceHide:true)`
            //   （`AlternateArtPanel.__c___BuyOriginalCard_b__24_1.c:15`）。
            if (wm != null) wm.HidePopUp(true);
            string say = Loc.HasAnyTerm("CustomErrors/InternetUnreachable") ? Loc.T("CustomErrors/InternetUnreachable") : "离线：购买原画需要连接服务器（服务器已关服 ⇒ 本地不扣资源、不改存档）。";   // 🔶 自己设计（非原版）：离线只出声、不假装买成功 · 原版这一跳是 PlayFab CloudScript 购买（价格 `ItemsConfig.GetOriginalArtPrice` 与扣费/入库都在服务端），服务器已关服、判据在远端 · 调度台 2026-10-30 裁定；词条 = 官方 `CustomErrors/InternetUnreachable`（与 `Shell/ErrorPopupWindowController` 的 `CustomError.InternetUnreachable` 同一条，官方 13 语言全表命中 ⇒ 不会印键名）
            Debug.LogWarning("[CardDetail] `Buy Original Card` **离线**：购买原画要连服务器（原版 PlayFab CloudScript）⇒ **不扣资源、不改存档**、只出声：" + say);
            if (!MessageToast.ShowError(say, false))
                Debug.LogError("[CardDetail] 「Buy Original Card」离线提示**没弹出来**（`MessageToast` 宿主不在）—— 文案见上一条日志（⛔ 不静默）");
        }

        /// <summary>**降级**：等级 −1（下限 1）⇒ 重画 ⇒ 卡框降一档。
        ///
        /// <para>🆕 **2026-10-18 用户拍板**（逐字：「下面的按钮从一个按钮改为两个『降级』『升级』并列，
        /// 可以点击这两个按钮实现卡框的**降级和升级**」）。判据与「升级」完全对称：
        /// 卡框档 = 等级（1 基），重算点只在 `CardView.Build()` 里那句 `CardProgress.Level(d.artId)`。</para>
        ///
        /// <para>⚠️ **不消耗任何东西**（副本 / 金币都不退也不扣）：升级那一路本来就只做「够不够」的检查、
        /// 不真扣（单机资源固定 2000 —— 2026-10-24 由 9999 改为 2000），降级自然也**只改等级**。⛔ 别为降级加一套退款逻辑（原版没有这一支）。</para></summary>
        public bool DoDowngrade()
        {
            if (Card == null) return false;
            int before = CardProgress.Level(Card.Id);
            if (before <= 1)
            {
                Debug.Log("[CardDetail] 已经是最低档（1 级）⇒ 降不了（用户口径：最低级**不提示**、只把钮灰掉）");
                return false;
            }
            if (!CardProgress.SetLevel(Card.Id, before - 1)) { Debug.LogError("[CardDetail] 降级**没落盘**：「" + Card.Name + "」的等级仍旧是 Lv" + CardProgress.Level(Card.Id) + " ⇒ 这一次不算数、不重画、不播任何提示"); return false; }   // 🆕 2026-11-01（`B111_S2`）：`SetLevel` 现在回 bool（写盘失败 ⇒ 内存已撤回）⇒ 别再把失败当成功
            int after = CardProgress.Level(Card.Id);
            Debug.Log("[CardDetail] " + Card.Name + " 等级 → Lv" + after + "（卡框档 = tier" + after + "）"
                    + " —— 「降级」那颗钮：Lv" + before + "→Lv" + after + "，不扣也不退任何资源");
            RebuildKeepingState();
            return true;
        }

        /// <summary>升级：够副本才升（**只吃多余副本**，同原版 `拥有数 >= 卡组上限 + 需要张数`）。
        ///
        /// <para>🆕 **2026-10-18**：那颗钮不再写死不可交互（改判见 `BuildUpgrade` 里那段）——
        /// 本方法的调用链现在是**活的**：`UpgradeHit` → `DoUpgrade` → `SetLevel +1`（落盘）
        /// → `RebuildKeepingState()` 重画 ⇒ **卡框换到新档**（`CardView` 按 `CardProgress.Level` 取 `CardArt.Frame/Sdf` 的 `tier`）。
        /// ⚠️ 卡框档 = 等级（1 基），重算点在 `CardView.Build()` 里那一句
        /// `int frameTier = … CardProgress.Level(d.artId)` —— **不在这里另算一份**。</para>
        ///
        /// <para>🆕 **2026-10-18（同一天第二轮）**：升级钮现在与「降级」**并列**，置灰判据按用户口径
        /// = **只看等级上限**（`lv == 4` ⇒ 灰）——「多余副本够不够」仍在本方法里把着（不够就出声、不升级），
        /// 只是**不再拿它决定钮灰不灰**（用户点名的是等级那一档）。</para></summary>
        public bool DoUpgrade()
        {
            int before = CardProgress.Level(Card.Id);
            if (before >= CardProgress.MaxLevel)
            {
                Debug.Log("[CardDetail] 已经满级（" + CardProgress.MaxLevel + " 级）⇒ 升不了");
                return false;
            }
            if (!CardProgress.CanUpgrade(Card.Id, Card.Rarity, Card.Type))
            {
                Debug.Log("[CardDetail] 副本不够 ⇒ 升不了（多余副本 "
                          + CardProgress.Spares(Card.Id, Card.Rarity, Card.Type) + " < 需要 "
                          + CardProgress.NeedCopies[before + 1] + "）");
                return false;
            }
            if (!CardProgress.SetLevel(Card.Id, before + 1)) { Debug.LogError("[CardDetail] 升级**没落盘**：「" + (Card != null ? Card.Name : "?") + "」的等级仍旧是 Lv" + CardProgress.Level(Card.Id) + " ⇒ 这一次不算数（⛔ 不记成就、不重画、不播动画）"); return false; }   // 🆕 2026-11-01（`B111_S2`）：`SetLevel` 现在回 bool（写盘失败 ⇒ 内存已撤回）⇒ 别再把失败当成功
            int after = CardProgress.Level(Card.Id);
            // 🆕 **2026-10-25（执行代理 `X2`）**：**升级卡成就计数**（27 条：`Ach_23` 任意档 +
            //   各阵营的 Tier2 / Tier3 那 26 条）。判据与施工单 =
            //   `资料/待办判据_成就计数器_1025b.md` §B-3 #4。
            //   · 挂点 = **成功点**（`SetLevel` 之后）—— 「副本不够 / 已满级」那两条早退**不记**；
            //   · 判定（`tier + 1 == levelAfter` / 阵营分流 / 按 `Ach_N` 写）**全在
            //     `ProfileData.ApplyAchievementUpgrade`** 一处，⛔ 别在这里另写一份；
            //   · 原版 `checkAlreadyUpgraded=1` 的真实口径是「同一张卡只算第一次」，
            //     我们的 `Level` 单调 ⇒ 每次成功 +1（**已知偏离，判据 §F7**，如实标着）。
            ProfileData.ApplyAchievementUpgrade(Card.Faction, after);
            // 🆕 2026-10-18（用户要求「升级要有可见反馈」）：这一行是落点 —— 重画之后卡框会换成新档。
            //   日志格式按用户 2026-10-18 指定：`[CardDetail] <卡名> 等级 → Lv{N}（卡框档 = tierK）`。
            Debug.Log("[CardDetail] " + (Card != null ? Card.Name : "?") + " 等级 → Lv" + after
                      + "（卡框档 = tier" + after + "）"
                      + " —— 「升级」那颗钮：Lv" + before + "→Lv" + after
                      + "（**不扣货币**：单机资源固定 2000（2026-10-24 由 9999 改为 2000）；升级表数值**是我们编的**）");
            // 原版 `UpgradePanel.TryUpgrade` 在这里那一声 `options.ResetDisplayOrder()` 的等价物 = 下面这次整窗重建
            //（`Build()` 的槽 0 恒是主卡 ⇒ 展示顺序必然复位）。⛔ 别在这儿补一句 `ResetDisplayOrder()` ——
            //  理由（会留下一条晚到的换位 `OnComplete` 去对调新一次的槽）见 `ResetDisplayOrder` 的 doc §②。
            RebuildKeepingState(); PlayUpgradeAnimation(after);
            return true;
        }

        /// <summary>播这张卡的单位语音（复用 `VoiceLines` —— **只此一处**，不另写后缀表）。
        /// ⚠️ 认的是**前台那张**（`FrontDef`）—— 原版换位收尾会 `SetCardVoiceOver(新前台)`
        /// （判据 → 正本 §9·6 ⑤），所以点了相关卡之后这颗钮该播**新前台**的语音。</summary>
        public bool PlayVoice()
        {
            LastVoiceFile = null;
            var c = FrontDef ?? Card;
            if (c == null) return false;
            string key = !string.IsNullOrEmpty(c.Id) ? c.Id : c.Name;
            if (!VoiceLines.Has(key))
            {
                Debug.Log("[CardDetail] 「" + c.Name + "」没有单位语音（`VoiceLines.Has` 为假）—— 这次没声音");
                return false;
            }
            string file, text;
            if (!CardDisplayWindow.TryPickRandomVoice(key, out file, out text)) return false;   // ✅ 已复刻（2026-11-05 · B144-B2 · 原版 `ListExtensions.RandomElement(GetAvailableSounds())` 均匀随机 —— 原来传 null = 恒取第一条，与战斗那扇 `CardDisplayWindow.SetCardVoiceOver` 是同一处缺陷 `B131` D6）。⚠️ **共用那一条**（判据只此一处），⛔ 别在壳侧再复制一份
            var clip = VoiceLines.Clip(file);
            if (clip == null) return false;
            WarpforgeVFX.WFSoundPlayer.Play(clip, true, 1f, 1f);
            LastVoiceFile = file;
            return true;
        }

        void RebuildKeepingState()
        {
            Build();
            LastOpened = this;
            LogRebuildPanels();          // 🆕 2026-10-18：防回归（用户真机报过「点升级后两颗按钮底图消失」）
        }

        /// <summary>🆕 **2026-10-18 防回归日志** —— 每次**整窗重建**之后打一行三块面板的在/缺。
        ///
        /// <para>用户当天真机报：「点『升级』之后，升级面板里**两颗按钮的底图不见了、只剩『降级』『升级』四个字**」。
        /// 根因 = 面板底板与面板内容**同渲染队列（3116）+ 同一平面** ⇒ 谁盖谁不可控（详见 `PanelBox` 那一处注释）；
        /// 已把底板降到 `QCd`(3115)。这一行日志的价值：**底图/命中区一旦又没建出来，日志里当场看得见**
        /// （`Downgrade/Upgrade = 无`），⛔ 不必再靠「用户看截图发现」。</para>
        ///
        /// <para>第二行顺带把**两颗底图**的**渲染队列与贴图**打出来 —— 队列掉到面板底板那一档（或贴图空）
        /// 就是同一族缺陷复发；⛔ 别把它当噪音删掉。</para></summary>
        void LogRebuildPanels()
        {
            string crafting = FindNewest("Crafting Panel") != null ? "有" : "无";
            string down = FindNewest("DowngradeHit") != null ? "有" : "无";
            string up = FindNewest("UpgradeHit") != null ? "有" : "无";
            Debug.Log("[CardDetail] 面板重建：Crafting=" + crafting + " · Downgrade=" + down + " · Upgrade=" + up);
            Debug.Log("[CardDetail] 面板重建·按钮底图：" + BgInfo("Downgrade Bg") + " · " + BgInfo("Upgrade Bg"));
        }

        /// <summary>在**最新那一棵**子树里按名找节点。
        /// 🔴 **为什么不能用 `Find`**：运行时 `Build()` 用的是 `Object.Destroy`（**帧末才真销毁**）⇒
        /// 重建后的**同一帧里新旧两棵树并存**，`GetComponentsInChildren` 会先撞上**旧的那颗**（同名）。
        /// `Build()` 是「先销毁旧子件、再按序新建」⇒ **新那棵一定排在后面** ⇒ 从最后一个子件往前找即可。</summary>
        Transform FindNewest(string name)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                foreach (var t in transform.GetChild(i).GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        /// <summary>`LogRebuildPanels` 用：一颗底图节点的「在不在 + 渲染队列 + 贴图名」。</summary>
        string BgInfo(string nodeName)
        {
            var t = FindNewest(nodeName);
            var q = t != null ? t.GetComponent<ImageQuad>() : null;
            if (q == null) return nodeName + "=**无**";
            return nodeName + "=有（q" + q.RenderQueue + " · tex="
                   + (q.Texture != null ? q.Texture.name : "**空**") + "）";
        }

        // ============================================================ 小工具

        /// <param name="drawnH">&gt;0 = 底图按这个**可见高**画（以 (y1+y2)/2 为轴上下收），父节点矩形仍保持模板尺寸
        /// （子件 local 坐标照旧按模板换算，文末 `ShiftPanelDown` 整块平移）。🆕 2026-12-29：运行原版实测面板底图比 prefab 模板矮；
        /// 默认 0 = 用 y2−y1（异画面板保持旧行为）。</param>
        Transform PanelBox(Transform panel, string name, float y1, float y2, float drawnH = 0f)
        {
            var p = MenuDraw.Node(panel, name, new PxRect(PanL, y1, PanR, y2));
            // 🔴 **原版这里确实是 `UI_Deck_Information_Back` + `type=Sliced`**（2026-09-24 实读
            //    `工具/menu_dump.py … "Crafting Panel"` 确认），但那块面板只有 **450 宽**，
            //    而这张图的 `m_Border=(42,363,655,81)` 左+右 = **697 > 450** ⇒ **九宫格根本放不下**
            //    （原版 Unity 会把它挤成「左右边框各占一半」，我们这套 `CreateNineSlice` 会**退回单块**）。
            //    ⇒ 我们**显式选「单块拉伸」**（不静默、也不吐一串警告），**如实记成一处偏差**，
            //    见 `项目资料` 那边的 §三 第 15 条。
            var tex = CardArt.MenuUi("UI_Deck_Information_Back");
            if (tex == null) Debug.LogWarning("[CardDetail] 面板底图取不到：UI_Deck_Information_Back");
            // 🔴 **2026-10-18 修（用户真机报「点『升级』后两颗按钮底图消失、只剩字」）**：
            //   这块**面板底板**原来画在 `QCdRow`(3116) —— **和面板里所有内容同一个队列**
            //   （按钮底图 / 图标 / 计数条底 … 全是 3116），而本工程**同队列 + 同一平面（z 全 0）时
            //   「谁盖谁」不可控**（`CLAUDE.md` §三「分层要用渲染队列，不能用 z」· `资料/已知的坑.md` 那条
            //   「同一条渲染队列里故意重叠的两件 = 谁盖谁不定」；本文件 `BuildWildcards` 的万能卡图标
            //   被同队列底板盖掉就是同一族的现行实例）。
            //   ⇒ 重建整窗之后渲染件重新注册，先后一翻 ⇒ **底板盖住了按钮底图**；文字在 `QCdText`(3117)
            //   高于底板，所以「只剩字浮着」—— 与用户描述的现场逐条吻合。
            //   办法 = **底板降到 `QCd`(3115)**：它本来就是「面板」那一档（见上面那几个常量的注释
            //   「3115 本窗的钮 / 字 / 面板」），面板里**任何**内容都在它之上 ⇒ 与重建次数/注册顺序无关。
            //   ⛔ 别改回 `QCdRow`；也⛔ 别去抬每一颗内容（要抬的地方太多，且以后新加一件又会踩）。
            else
            {
                float by1 = y1, by2 = y2;
                if (drawnH > 0f && Mathf.Abs(drawnH - (y2 - y1)) > 0.01f)
                {
                    float c = (y1 + y2) * 0.5f;
                    by1 = c - drawnH * 0.5f; by2 = c + drawnH * 0.5f;
                }
                MenuDraw.Rect(p, tex, new PxRect(PanL, by1, PanR, by2), "Background", QCd);
            }
            return p;
        }

        /// <summary>🆕 **2026-10-18**：把**一整块面板**（底板 + 全部子件）整体下移 `dy` 设计 px
        /// （用户口径：三块面板之间要留出**一致**的间距 —— 见 `PanelGap`）。
        ///
        /// <para>🔴 **为什么挪父节点就够**：本壳的件是**绝对设计坐标**建的（`MenuDraw.Local` 在**建的那一刻**
        /// 就把「绝对矩形 − 父节点位置」写进 `localPosition`）⇒ 子件的相对位置已经定死，
        /// **挪父节点 = 整块一起挪**，⛔ 不用去逐个改 rect（那才会漏、会与建站点的常量打架）。</para>
        ///
        /// <para>⚠️ 必须在**这一块的所有子件都建完之后**调 —— 建的过程中父节点还在原位，先挪会把后半截建歪。
        /// ⚠️ 尺寸不变（`y2 − y1` 一个字节没动），只改中心 ⇒ 面板自身的高宽仍是 prefab 值。</para></summary>
        static void ShiftPanelDown(Transform p, float y1, float y2, float dy)
        {
            if (p == null || Mathf.Approximately(dy, 0f)) return;
            MenuDraw.ApplyPxRect(p, p.parent, new PxRect(PanL, y1 + dy, PanR, y2 + dy));
        }

        void Title(Transform p, string nodeName, string text, float x1, float y1, float x2, float y2, float px,
                   TmpFont.Face face = TmpFont.Face.LatinCardBody)
        {
            // 限宽换行 + 自适应（原版这几处都是 `auto(min-max)` 的 TMP）
            // 🆕 **2026-10-12（A333 + A336③）**：三处面板标题的原版读数**逐值相同** ——
            //   `m_fontSizeMax = **42**`（三颗都 42，**其中两颗的标称字号不是 42**：41.4 / 31.7 ⇒
            //   旧写法把 `fontPx` 当上限，**天花板比原版矮**）· `m_fontSizeBase = **36.0**` · `m_fontSizeMin = 10`。
            //   判据 = `bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/` 逐颗按文案现读：
            //     `'Create a copy of this card'` → `MonoBehaviour_1772.json` = `fs 42.0 · auto[10~42] · base 36.0`
            //     `'Upgrade this card\nto level {'` → `MonoBehaviour_1883.json` = `fs 41.4 · auto[10~42] · base 36.0`
            //     （另一份 `MonoBehaviour_1776.json` 是 `fs 31.7 · auto[10~42] · base 36.0` = **异画面板那一颗**）
            // 🆕 **2026-10-18**：`face` 形参是为「升级面板那句**用户指定的中文标题**」加的（默认仍是
            //   `LatinCardBody` ⇒ 另外两处标题**逐位不变**）。中文那一处传 `Face.Cjk` —— 混排兜底虽然
            //   能画汉字，但字号换算是按 `ActualFace` 的 em 走的（`Label.TmpFontSize`），纯中文串走
            //   CJK 面才与本仓其它中文（默认面）同一档。⛔ 别改成「一律 Cjk」：那会动另外两处英文标题的行盒。
            MenuDraw.Text(p, new PxRect(x1, y1, x2, y2), text, Color.white, nodeName, px, QCdText, x2 - x1, 10f,
                          42f, 36f, face: face);
        }

        Transform Hit(Transform parent, string name, PxRect r, System.Action onClick, int q = QCdHit,
                      ImageQuad target = null, string art = null, string hoverArt = null,
                      string clickCue = null)
        {
            var hit = MenuDraw.Node(parent, name, r);
            var quad = ImageQuad.Create(hit, CardArt.Solid(), Vector3.zero, LayoutSpace.Px(r.H),
                                        new Vector2(0.5f, 0.5f), "Hit");
            if (quad != null)
            {
                quad.SetAspect(r.W / Mathf.Max(1e-6f, r.H));
                quad.SetTint(new Color(0f, 0f, 0f, 0f));
                quad.SetRenderQueue(q);
            }
            var wb = hit.gameObject.AddComponent<WindowButton>();
            wb.onClick = onClick;
            wb.clickCue = clickCue;
            if (target != null) wb.Bind(target, art, hoverArt);
            return hit;
        }
        Transform Hit(Transform parent, string name, PxRect r, System.Func<bool> onClick, int q)
        {
            return Hit(parent, name, r, () => { onClick(); }, q);
        }

        // ============================================================ 复位展示顺序（账 `未分类_其他` #116）
        //
        // 【判据 · 两侧到方法级】
        //   原版 `CardDisplayOptions.ResetDisplayOrder()` = 一句 `display.ResetOrder();`
        //     （`D:/2/tools/cpp2il/out_cpp2il_dev_ilspy/CardDisplayOptions.cs:41-44`）
        //   → `CardDisplayWindow.ResetOrder()` = `ChangeCardPosition(mainCardUI);`
        //     （同目录 `CardDisplayWindow.cs:568-571`；`mainCardUI` = `cardUIs[0]`，即**主卡**）
        //   → `ChangeCardPosition(cardToFront)` 的闸① `swappingCards`、闸② `cardToFront == cardInFront`
        //     （`CardDisplayWindow.cs:1158-1161`）—— 已在前台时**什么都不做**。
        //   ⇒ **复位展示顺序 = 把主卡换回前台**（不是「恢复出厂布局」，扇形位姿本来就不变）。
        //   🔴 我们的等价物就是本窗早已有的一条 `SwapToFront(idx)`（它逐句对着 `ChangeCardPosition` 建，
        //     含 0.25s 换位音 / 两两互换 sibling / 着色 / 重排渲染队列，判据见那边的 doc）——
        //     本方法只补「找主卡在哪一格 + 转发」，⛔ 不另写一份换位。
        //
        // 【原版的两个调用点，逐条对齐】
        //   ① `CraftingPanel.TryCraftingInternal` **首句**（`CraftingPanel.cs:655`）⇒ 已接在 `CraftNow()` 开头；
        //   ② `UpgradePanel.TryUpgrade`（`UpgradePanel.cs:222`：`DoingUpgrade` 之后、`levelUpAnimationController.DoAnim()`
        //      之前）⇒ **本窗的结构性等价**：`DoUpgrade()` 末尾那句 `RebuildKeepingState()` 会把整棵子树销毁重建
        //      （`Build()` → `BuildCardStack`，槽 0 恒 = `Card`）⇒ **展示顺序必然回到默认**。
        //      🔴 **⛔ 别为了「对齐那一声」在 `DoUpgrade` 开头补一句 `ResetDisplayOrder()`** ——
        //         那会起一条 0.25s 的换位补间，而它跑完前子树已被重建销毁；晚到的 `SwapToFront.FinishSwap`
        //         会被幂等闸挡掉（会话473 起：`Build` 复位 `_swapping` + 换位代次 `_swapSeq` 不符 ⇒ 直接 return，
        //         不再碰 `_slotDefs` / `SlotViews` / 队列 —— 那三样本就在点击那一拍同步换完、不在 `FinishSwap` 里），
        //         但仍会白白多起两条没人收尾的补间（`WF_NO_SETLINK=1` 时连 `SetLink` 都杀不掉）⇒ 依旧不做。
        //         （本仓 DOTween 的 `SetLink` 正常情况下会随物体销毁把它杀掉，但 `WF_NO_SETLINK=1` 那一档不杀
        //           —— 同 `Close()` 那段注释里记的那颗雷。）
        /// <summary>= 原版 `CardDisplayOptions.ResetDisplayOrder()`（转发 `CardDisplayWindow.ResetOrder()`
        /// → `ChangeCardPosition(mainCardUI)`）：**把主卡换回前台**，即恢复默认展示顺序。
        /// <para>已在前台 / 窗上没有卡 / 上一次换位还没播完 ⇒ 什么都不做（原版那两道闸 + `swappingCards`）。</para>
        /// <para>⚠️ 本窗的「主卡」= <see cref="Card"/>（`ShowCard` 传进来的那张，永远建在位姿槽 0）；
        /// 玩家点相关卡之后它会被换到槽 `k`，这里按卡 id 把它找回来。</para></summary>
        public void ResetDisplayOrder()
        {
            if (Card == null)
            {
                Debug.LogWarning("[CardDetail] `ResetDisplayOrder`：窗上没有卡（`Card == null`）⇒ 不动");
                return;
            }
            int idx = SlotIndexOf(Card.Id);
            if (idx <= 0)
            {
                // 原版闸②：`cardToFront == cardInFront` ⇒ `ChangeCardPosition` 直接 return（**不出声**）
                return;
            }
            if (!Application.isPlaying)
            {
                // ⚠️ **这是我们的偏离（原版没有这道闸）**：`SwapToFront` 的换位是一条 0.25s 补间
                //   （`CardView.TweenPose`），而**批处理/编辑模式没有帧循环** ⇒ 补间不会推进、
                //   `OnComplete`（`FinishSwap`）永远不跑 ⇒ `_swapping` 会**永久卡在 true**，
                //   之后任何一次换位都会被闸①挡掉。⇒ 这一档直接**不做**并出声（⛔ 不静默、也不留死补间）。
                Debug.Log("[CardDetail] 复位展示顺序：主卡在第 " + idx + " 格，但**当前不是真 Play**"
                        + "（批处理/编辑器没有帧循环 ⇒ 0.25s 换位补间不会完成）⇒ 这一档不换位，只出声");
                return;
            }
            Debug.Log("[CardDetail] 复位展示顺序：主卡「" + Card.Name + "」在第 " + idx + " 格 ⇒ 换回前台"
                    + "（= 原版 `CardDisplayOptions.ResetDisplayOrder` → `CardDisplayWindow.ResetOrder`）");
            SwapToFront(idx);        // 闸① `swappingCards` 与换位本身都在那一条里
        }

        // ============================================================ 升级庆祝动画（账 `特效动画` 177–185 的**挂点**）
        //
        // 【这一段是什么】原版 `UpgradePanel.TryUpgrade` 在升级成功之后拉起 `CardDisplayLevelUpAnimationController`
        //   （那一族的方法体 = `Effects/CardDisplayLevelUp.cs`，`B9_W17FX2` 2026-10-27 建好；⛔ 本段只**调用**、不改它的语义）。
        //   本段只回答四件事：谁实例化它 · 三格「可淡图」指向谁 · `ChangeFrame` 的换框回调落到哪 · 「在锁着」怎么算。
        //
        // 【判据（本笔现读）】
        //   · **驱动源 = 原版 clip 的动画事件**：`bundle_scenes_scenes_mainmenuwarpforge/AnimationClip/AnimationClip_10.json`
        //     = `Level Up Card`，`m_Events` = `ChangeFrame` @**1.45 s** · `AnimationFinished` @**3.4833 s**
        //     ⇒ 那两跳由 `Animation` 组件按事件回调同名方法（⛔ 不要另造 MonoBehaviour —— 施工单 184 明文）。
        //     ⚠️ **订正 2026-10-27（B9_W66MID）**：原来写「3 条 clip 还没导进工程 ⇒ `myAnimation == null`」——**「文件在不在」与「加载点取不取得到」是两件事**：
        //       ① 文件：三份 `.anim`（`Level Up Card` / `Rank Up` / `Division Up`）**都已在** `Resources/Animations/`（各带 `.meta`）。
        //       ② 加载点（全仓只有一处 `Resources.Load<AnimationClip>`）：`Level Up Card` → `EnsureUpgradeAnimation()`（本文件 `:3300`，常量名 `:3289`）→ `myAnimation`；
        //          `Rank Up` / `Division Up` **没有** `Resources.Load` 加载点 —— 段位窗 `Shell/RankedDivisionChangeWindow.cs` 走 `division_clips.json`（曲线数据），**不经这两份 `.anim`**。
        //       ③ ⇒ `myAnimation == null` **只在 `Resources.Load` 取不到时**成立（`:3301-3311` 会出声并把 `myAnimation` 置 null）；文件在 ≠ 加载点取得到，**本代理没跑 Unity、这一条未实测**。
        //   · 我们这棵树上**没有** `levelUpEffect1` / `levelUpEffect2` / `fadeBackground` 那三格
        //     （`Level Up Effect` / `… Down` 只存在于 `Shell/CardDisplayEffects.cs` 的主菜单展示窗那棵）
        //     ⇒ 按名去接，接不上就留 null（组件的 `FadeOutImage` **出声一次**）。
        //   · 原版 `UpgradePanel.TryUpgrade` 的**方法体没有产物**（`decomp_full` 0 命中；四份 cpp2il 里只有
        //     `out_cpp2il_dev_ilspy` 有真方法体这条口径，而它那一份是签名壳）⇒「动画期间关输入」这一层是
        //     **结构性等价**，⛔ 别写成「原版就是这样」。
        //
        // 【为什么组件挂在**窗根**、而不是 `Build()` 建出来的子件上】
        //   `RebuildKeepingState()` → `Build()` 首句把**窗根的所有子件**销毁重建（`CollectionWindow.DestroySafe`），
        //   而 `ChangeFrame`（1.45 s）**正好会再触发一次重建** ⇒ 挂子件的组件会在动画播到一半时被一起销毁
        //   （静默消失，日志里只少一条）。

        /// <summary>本窗的升级动画组件（**懒建**：`DoUpgrade` 第一次成功才 `AddComponent`）。
        /// 「为什么两件原版组件合成一件」→ `Effects/CardDisplayLevelUp.cs` 的文件头。null = 还没升过级。</summary>
        public CardDisplayLevelUp LevelUpEffect { get; private set; }

        /// <summary>「升级动画在播、**并且那次动画真的会跑**」= 「这一次点『升级』要不要被挡掉」。
        /// <para>🔶 自己设计（非原版）：**输入锁的消费点** · 为什么必须自己定：原版 `UpgradePanel.TryUpgrade`
        /// 没有方法体产物（读不到它到底是关 `EventSystem` 还是关钮），组件只把「上锁 / 解锁」放在
        /// `DoAnim` / `AnimationFinished`（判据 → `Effects/CardDisplayLevelUp.cs` 文件头 ④）· 谁定的 + 日期：
        /// 调度台 2026-10-27（本波任务书第 2 条）。</para>
        /// <para>🔴 **判据 = `CardDisplayLevelUp.AnimationWillRun`（「真在播」），⛔ 不是 `myAnimation != null`**：
        /// 空壳 `Animation`（没挂 clip）永远不会发动画事件 ⇒ 拿它当锁会让升级钮**永久点不动**；而挂了真 clip
        /// 但已经播完（`isPlaying == false`）时也必须放行。理由与证据 → `报告/B9_W37CLIP_升级clip时长与路径.md`。</para></summary>
        public bool UpgradeAnimLocked
        {
            get
            {
                var fx = LevelUpEffect;
                return fx != null && fx.InputBlocked && fx.AnimationWillRun;
            }
        }

        /// <summary>升级成功之后的挂点（= 原版 `UpgradePanel.TryUpgrade` 里 `levelUpAnimationController.DoAnim()` 那一跳）：
        /// 实例化/复用组件 → 接线 → `DoAnim()`。**唯一调用点 = `DoUpgrade()` 末尾**（与 `RebuildKeepingState()` 同一行）。
        /// <para>⚠️ 顺序是「**先重建、再这一句**」：升级要**立刻**看得见新卡框（2026-10-18 用户口径）+ 面板计数刷新；
        /// 🔴 组件挂在**主卡 `CardView` 根**（原版 `CardUI`）上，不是窗根 —— 动画事件是 `SendMessage` 到 `Animation` 所在 GO，两者必须同 GO；
        /// 卡被重建过就重挂（`Animation` 随之重挂）。1.45 s 那一次**只就地换框、不重建**（见 `OnLevelUpChangeFrame`）。</para></summary>
        void PlayUpgradeAnimation(int afterLevel)
        {
            if (Card == null) return;
            bool created = false;
            // 🔴 宿主 = **主卡（槽 0）的 `CardView` 根**（原版 `MainMenu Warpforge.unity` 的 `…/Cards/CardUI`，GO &88）⇒ clip 的 `2DCard/...` 相对这张卡解析
            var host = SlotView(0);
            if (host == null) { Debug.LogWarning("[CardDetail] 升级动画：主卡（槽 0）没建出来 ⇒ 没有宿主，本次不播（⛔ 不静默）"); return; }
            LevelUpEffect = host.GetComponent<CardDisplayLevelUp>();   // 卡被重建过 ⇒ 旧组件随旧卡销毁（Unity 假 null）⇒ 这里会重挂
            if (LevelUpEffect == null) { LevelUpEffect = host.gameObject.AddComponent<CardDisplayLevelUp>(); created = true; }
            // 抖**窗根**：菜单层没有相机（施工单 178 风险栏）⇒ 等价物 = 抖窗容器（先例 `BoosterPackOpenWindow.StepBursts`）。
            // 量纲安全：窗根挂在 `WindowHolder`（`ShellRuntime` 的 `Shell` 根下、`localScale = 1`）
            // ⇒ `LayoutSpace.Px` 的 108 px/世界单位成立；抖完组件会把 `localPosition` 还原（自检里有一条断言钉它）。
            LevelUpEffect.shakeTarget = transform;
            LevelUpEffect.upgradePanel = transform;                                // 只当标识（组件不碰它的内部状态）
            LevelUpEffect.cameraShake = CardDisplayLevelUp.ShakeParams.Original;   // 20 / 0.15 / 1（原版覆盖值）
            LevelUpEffect.onChangeFrame = OnLevelUpChangeFrame;
            EnsureUpgradeAnimation();   // `Level Up Card`（`Resources/Animations/`）挂到 `myAnimation`；缺 clip 时保持空并出声
            RewireLevelUpTargets();
            // 原版组件那条 `OnEnable`（三张图 α 归零）在这一档必须**显式补**：
            //   ① 组件的 GO 一直是活的（= 主卡根，`DoUpgrade` 刚重建完就重挂），`AddComponent` 那一下三格**还没接线** ⇒ `FadeOutImages` 什么都没淡；
            //   ② 编辑模式/批处理下 `AddComponent` **根本不触发** OnEnable（本工程踩过）。
            // 只在**建出来那一次**补（= 原版「每次启用一次」的口径）；顺手让 `FadeOutImage` 的「没接线」警告**响一次**。
            if (created) LevelUpEffect.FadeOutImages();
            if (LevelUpEffect.sound == null && !_warnedNoLevelUpSound)
            {
                _warnedNoLevelUpSound = true;
                // 原版 ⑥ = `SoundManager.Play2D(sound(+0x58), MixerType 3)`。那一格的 AudioCue **本代理没查到**：
                //   MB `bundle_scenes_scenes_mainmenuwarpforge/MonoBehaviour/MonoBehaviour_2522.json` 的
                //   `sound = {m_FileID 12, m_PathID -4696912684080399316}`，该外部资产在 `assets_full` 全树
                //   **按文件名 0 命中**（不在我们能按 pathID 反查的那批包里）⇒ 出声，别静默。
                Debug.Log("[CardDetail] 升级动画的 2D cue **没接**（原版 `sound` 那格是 AudioCue，cue 名没查到）"
                        + " ⇒ 这一声不会响");
            }
            Debug.Log("[CardDetail] 升级动画：拉起 `CardDisplayLevelUp`（Lv" + afterLevel + "）· "
                    + (LevelUpEffect.myAnimation == null
                        ? "**clip 没导**（`Level Up Card`，events @1.45 / 3.4833 s）⇒ 这两跳不会自己到，本次只有窗抖 + 换框"
                        : "clip 已挂 ⇒ 动画事件会回调 `ChangeFrame` / `AnimationFinished`"));
            LevelUpEffect.DoAnim();
        }

        /// <summary>`ChangeFrame` 的换框落点（原版 ② `upgradePanel.ChangeFrameOnLevelUp()` → `BasicCardUI.RefreshCardVisualEffects` → `CardTierUIController.SetTier`）。
        /// 🔴 **就地换框、⛔ 不重建**（原版只对两颗已存在的 `Image` 换 sprite）—— 重建会把这卡上的 `Animation` 一起销毁 ⇒ 3.48 s 的 `AnimationFinished` 永不到、输入锁死。</summary>
        void OnLevelUpChangeFrame()
        {
            var cv = SlotView(0); if (cv != null && cv.RefreshTier()) Debug.Log("[CardDetail] 升级换框（1.45 s）：主卡**就地**换到新档卡框（原版 `SetTier` 语义；⛔ 不重建 ⇒ 卡上的 `Animation`/`CardDisplayLevelUp` 存活）");
            // 🔴 换框不再销毁子件（见上），但三格「可淡图」仍要重指一次 —— 光效层随 `Build()` 重建时它们会换引用
            //    （`FadeImage.Valid` 为假 ⇒ `SetAlpha` 直接 return = 静默什么都不做）。
            RewireLevelUpTargets();
        }

        /// <summary>把三格「可淡图」指到**最新那棵**子树上的节点（每次重建之后都要重来一次）。</summary>
        void RewireLevelUpTargets()
        {
            if (LevelUpEffect == null) return;
            LevelUpEffect.levelUpEffect1 = FadeImageOf("Level Up Effect");
            LevelUpEffect.levelUpEffect2 = FadeImageOf("Level Up Effect Down");
            // `fadeBackground`：**我们这棵树上没有那一格**，也**没有等价物** —— `Menu Dark Background` 是
            // 「点它关窗」的常驻遮罩（alpha 0.773、且带命中区）。拿它当 `fadeBackground` 会在 `ChangeFrame` 收尾
            // 把它 `SetActive(false)` ⇒ **整个窗背后不再变暗**（画面错，且玩家看不到「点空白关窗」那块）。
            // ⇒ 保持空：组件 `FadeOutImage` 会出声一次（不静默），`DoAnim` ⑤ / `ChangeFrame` ③ 无效果。
            LevelUpEffect.fadeBackground = default(CardDisplayLevelUp.FadeImage); LevelUpEffect.pulseTarget = SlotView(0); BindLevelUpInheritTargets();   // 🔴 2026-10-29（`B98_P1` · 卡-18 收尾）：原版 `Level Up Card` 的 `m_ScaleCurves[0]`（`path: ''`）打的是卡视图根（`CardUI`）⇒ `pulseTarget` = **槽 0 的 `CardView`**（本窗 `Card` 永远建在槽 0）。放在 `RewireLevelUpTargets` 而不是 `EnsureUpgradeAnimation`：后者在 clip 已接好时**提前 return**（只有首次升级拿得到目标），而本方法在「`DoAnim` 之前」与「`ChangeFrame`(1.45 s) → `RebuildKeepingState()` **之后**」**两条路都走到** ⇒ 正好满足「重建后必须重指」。⚠️ **同一物理行追加**（铁律 18·b）：加行会把下游账落点（`:3494` 等）整体推走。
        }

        /// <summary>按名在**最新那棵**子树里取一格「可淡图」（`ImageQuad` 优先、任意 `Renderer` 兜底 ——
        /// 与 `CardDisplayLevelUp.FadeImage` 那两个字段的取用顺序一致）。找不到 ⇒ 返回 `Valid == false` 的空格。</summary>
        CardDisplayLevelUp.FadeImage FadeImageOf(string nodeName)
        {
            var fi = default(CardDisplayLevelUp.FadeImage);
            var t = FindNewest(nodeName);
            if (t == null) return fi;
            fi.quad = t.GetComponentInChildren<ImageQuad>(true);
            if (fi.quad == null) fi.renderer = t.GetComponentInChildren<Renderer>(true);
            return fi;
        }

        /// <summary>关窗 / 藏窗那一拍把升级动画**收干净**（与 `ResetFanState` 同一个理由，唯一调用点也在那里）。
        /// <para>🔴 **为什么必须收**：组件那条时钟只在它自己的 `Update` 里推进（`CardDisplayLevelUp.Tick`），
        /// **窗一关（`SetActive(false)`）`Update` 就停** ⇒ 抖动那 1 s 的 `localPosition` 位移会**永久留在窗根上**
        /// （再开窗也是偏的 —— 静默画面缺陷，量 ≤20 px）。这里把时钟一次性推到终点，`StepShake` 到点会把
        /// `localPosition` 还原成抖动前的基准。</para>
        /// <para>🔶 自己设计（非原版）：**「动画被关窗打断」这一档的收尾** · 为什么必须自己定：
        /// 判据侧只读到 `AnimationFinished` 的语义（重新开输入），**「窗被关掉时原版怎么收尾」没有方法体产物**
        /// （`UpgradePanel.TryUpgrade` 0 命中）· 谁定的 + 日期：调度台 2026-10-27（不这样收就必然留上面那个位移缺陷）。</para></summary>
        void SettleLevelUpAnimation()
        {
            var fx = LevelUpEffect;
            if (fx == null) return;
            bool wasLocked = fx.InputBlocked;
            fx.Tick(1000f);                        // 淡变 + 抖动一次性推到终点（都幂等）
            if (wasLocked) fx.AnimationFinished(); // 窗都没了 ⇒ 那一支动画不会再有事件 ⇒ 把输入锁放掉（否则 clip 导入后升级钮会永久灰）
            if (wasLocked) Debug.Log("[CardDetail] 关窗时升级动画还没播完 ⇒ 已把它推到终点并放掉输入锁（`InputBlocked`）");
        }

        // ------------------------------------------------------------ 自检（⛔ 本代理不跑 Unity；给**同步点**用）
        //
        // 三段都是「**返回失败清单**」（空 = 全绿），由宿主 `foreach (var f in …) Check(true, false, f);`
        // 逐条落成断言。⚠️ 全部**只在批处理/编辑模式**调（用 `DestroyImmediate`；
        // `CardProgress` 一侧要求宿主先 `CardProgress.ResetForTest()` —— 那是它既有的自检保护口）。
        //
        // 为什么落在**这个文件**：本波白名单只有 `Shell/CardDetailPopup.cs`（`Editor/ShellScene.cs` /
        // `Editor/BattleScene.cs` / `Battle/ScenarioMaterialFader.cs` 都是别人的文件）⇒ 调度台可把后两段
        // 挪到各自宿主的对应节里（③ 与卡片详情窗**无关**，只是没别处可写）。

        /// <summary>自检 ① · 组件本身（`Effects/CardDisplayLevelUp.cs` 六跳 + 三条**灭自证**）。
        /// <para>夹具自带 GameObject + 三个 `MeshRenderer` + `Sprites/Default` 材质，**不依赖本窗、不碰存档**
        /// ⇒ 放哪个宿主都能调（建议 `Editor/ShellScene.cs` 与 ② 一起）。</para>
        /// <para>🔴 **灭自证**（改坏法都会让它红）：</para>
        /// <list type="bullet">
        /// <item>`InputBlocked` 断的是「**锁过**」（`DoAnim` 之后必须是 `true`）—— ⛔ 不是断「现在 false」；
        ///   删掉上锁 ⇒ 红；删掉解锁 ⇒ `AnimationFinished` 那条红。</item>
        /// <item>`FadeOutImage` 断 **RGB 逐值不变、只有 α 归零** —— 写成 `color = new Color(0,0,0,0)` 的实现会红。</item>
        /// <item>第二次 `DoAnim` 必须**重新上锁** ⇒ 断「锁不是个常量」。</item>
        /// </list></summary>
        public static List<string> SelfCheckCardDisplayLevelUp()
        {
            var fails = new List<string>();
            var sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                fails.Add("前提：`Shader.Find(\"Sprites/Default\")` 取不到 ⇒ 夹具建不出来，本节其余断言**未执行**");
                return fails;
            }
            var go = new GameObject("B9_W25UPGR 自检 · CardDisplayLevelUp");
            var mats = new Material[3];
            var mrs = new MeshRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var child = new GameObject("fade" + i);
                child.transform.SetParent(go.transform, false);
                mrs[i] = child.AddComponent<MeshRenderer>();
                mats[i] = new Material(sh) { name = "B9_W25UPGR fade source " + i, color = new Color(0.25f, 0.5f, 0.75f, 0.9f) };
                mrs[i].sharedMaterial = mats[i];
            }
            var c = go.AddComponent<CardDisplayLevelUp>();
            if (c == null)
            {
                fails.Add("前提：`AddComponent<CardDisplayLevelUp>()` 失败 ⇒ 本节其余断言**未执行**");
                Object.DestroyImmediate(go);
                for (int i = 0; i < 3; i++) Object.DestroyImmediate(mats[i]);
                return fails;
            }
            Vector3 baseLocal = go.transform.localPosition;
            c.levelUpEffect1 = new CardDisplayLevelUp.FadeImage { renderer = mrs[0] };
            c.levelUpEffect2 = new CardDisplayLevelUp.FadeImage { renderer = mrs[1] };
            c.fadeBackground = new CardDisplayLevelUp.FadeImage { renderer = mrs[2] };
            c.shakeTarget = go.transform;
            c.cameraShake = CardDisplayLevelUp.ShakeParams.Original;

            // ---- 182/181/180：OnEnable = FadeOutImages（三格各一次）；只清 α、RGB 原样
            int fadeBefore = c.FadeOutCount;
            c.OnEnable();     // ⚠️ 编辑模式下 AddComponent **不触发** OnEnable（本工程踩过）⇒ 显式
            if (c.FadeOutCount != fadeBefore + 3)
                fails.Add("`OnEnable`/`FadeOutImages` 应把三格各淡一次（+3），实得 +" + (c.FadeOutCount - fadeBefore)
                        + " —— 改坏法：`OnEnable` 不再转 `FadeOutImages`，或 `FadeOutImages` 少淡一格");
            for (int i = 0; i < 3; i++)
            {
                var col = mats[i].color;
                if (Mathf.Abs(col.a) > 1e-5f)
                    fails.Add("`FadeOutImage` 没把第 " + i + " 格的 α 清零（实得 " + col.a.ToString("F4") + "）");
                if (Mathf.Abs(col.r - 0.25f) > 1e-4f || Mathf.Abs(col.g - 0.5f) > 1e-4f || Mathf.Abs(col.b - 0.75f) > 1e-4f)
                    fails.Add("`FadeOutImage` **把 RGB 也改了**（第 " + i + " 格实得 " + col.r.ToString("F3") + "/"
                            + col.g.ToString("F3") + "/" + col.b.ToString("F3")
                            + "）—— 原版 `local_18._0_12_ = 原 12 字节`（`.c:1-19`）⇒ **只清 α**");
            }

            // ---- 179：DoAnim 六跳 + 灭自证「锁过」
            c.DoAnim();
            if (c.DoAnimCount != 1) fails.Add("`DoAnim` 的计数应为 1（实得 " + c.DoAnimCount + "）");
            if (!c.InputBlocked)
                fails.Add("灭自证：`DoAnim` 之后 `InputBlocked` 必须是 **true**（原义 = 动画期间不许再点）"
                        + " —— ⛔ 别把这条断成「现在为 false」（那样删掉上锁照样绿）");
            if (c.ShakeCount != 1) fails.Add("`DoAnim` ③ 应抖一次（`cameraShakePreset.Play()`），实得 " + c.ShakeCount);
            if (Mathf.Abs(c.cameraShake.amplitude - 20f) > 1e-3f || Mathf.Abs(c.cameraShake.frequency - 0.15f) > 1e-3f
                || Mathf.Abs(c.cameraShake.decayTime - 1f) > 1e-3f)
                fails.Add("`cameraShake` 必须是原版覆盖值 20 / 0.15 / 1（实得 " + c.cameraShake.amplitude.ToString("F3")
                        + " / " + c.cameraShake.frequency.ToString("F3") + " / " + c.cameraShake.decayTime.ToString("F3") + "）");
            c.Tick(CardDisplayLevelUp.DoAnimFadeTime);        // 0.3 s
            if (Mathf.Abs(c.BackgroundAlpha - CardDisplayLevelUp.DoAnimFadeTo) > 1e-3f)
                fails.Add("`DoAnim` ⑤：背景应在 " + CardDisplayLevelUp.DoAnimFadeTime.ToString("F2")
                        + " s 内淡到 " + CardDisplayLevelUp.DoAnimFadeTo.ToString("F2")
                        + "（实得 " + c.BackgroundAlpha.ToString("F4") + "）");

            // ---- 178：ChangeFrame（换框回调 ② + 背景淡到 0 ③ + 收尾关背景 ④）
            int fired = 0;
            c.onChangeFrame = () => { fired++; };
            c.ChangeFrame();
            if (c.ChangeFrameCount != 1) fails.Add("`ChangeFrame` 的计数应为 1（实得 " + c.ChangeFrameCount + "）");
            if (fired != 1)
                fails.Add("`ChangeFrame` ②：`onChangeFrame`（= 原版 `upgradePanel.ChangeFrameOnLevelUp()` 的落点）"
                        + "**没有被回调**（实得 " + fired + " 次）");
            c.Tick(CardDisplayLevelUp.ChangeFrameFadeTime);   // 0.7 s
            if (Mathf.Abs(c.BackgroundAlpha) > 1e-3f)
                fails.Add("`ChangeFrame` ③：背景应淡到 0（实得 " + c.BackgroundAlpha.ToString("F4") + "）");
            if (mrs[2].gameObject.activeSelf)
                fails.Add("`ChangeFrame` ④：淡完之后 `fadeBackground` 的物体应 `SetActive(false)`（原版 `b__12_0` 闭包）");

            // ---- 177/184/185：AnimationFinished（控制器路）＋ 通知者路（同一份实现、分开计数）
            bool lockedBefore = c.InputBlocked;
            c.NotifierAnimationFinished();
            if (!lockedBefore)
                fails.Add("前提：`AnimationFinished` 之前本应处于上锁态 ⇒ 下面那条「解锁」是空转（**未证明**）");
            if (c.InputBlocked) fails.Add("`AnimationFinished` 必须**解锁**（原义 = 重新开输入）");
            if (c.FinishedCount != 1) fails.Add("`FinishedCount` 应为 1（实得 " + c.FinishedCount + "）");
            if (c.NotifierFinishedCount != 1) fails.Add("`NotifierFinishedCount` 应为 1（实得 " + c.NotifierFinishedCount + "）");

            // ---- 灭自证：第二轮必须**重新上锁**（锁不是恒 false 的常量）
            c.DoAnim();
            if (!c.InputBlocked)
                fails.Add("灭自证：第二次 `DoAnim` 之后 `InputBlocked` 必须**又是** true —— 否则「上锁」是个假状态");
            c.AnimationFinished();                            // 收尾（不留上锁态）

            // ---- 抖动收尾必须回原位（否则整窗永久偏 px = 静默画面缺陷）
            c.Tick(5f);
            if (Vector3.Distance(go.transform.localPosition, baseLocal) > 1e-4f)
                fails.Add("窗抖动收尾没回原位（实得 " + go.transform.localPosition + "，基准 " + baseLocal
                        + "）—— `StepShake` 的还原那一条断了");

            Object.DestroyImmediate(go);
            for (int i = 0; i < 3; i++) Object.DestroyImmediate(mats[i]);
            return fails;
        }

        /// <summary>自检 ② · **本窗的挂点**（`DoUpgrade` → 拉起动画 → 两条动画事件 → 解锁 → 抖完回原位）。
        /// <para>⚠️ 宿主必须先 `CardProgress.ResetForTest()`（否则本段会去动玩家的等级/成就进度）。</para>
        /// <para>⚠️ 前置：本窗已 `ShowCard(一张能升级的卡)`（`Spares` 给足 ⇒ `CanUpgrade` 恒真）。</para>
        /// <para>🔴 **灭自证**：① `InputBlocked` 断「**锁过**」；② 动画在播 + clip 已挂时再点「升级」**必须不生效**
        /// （临时挂一个空 `Animation` 打开那一档 —— 现在 `myAnimation` 恒 null，锁按设计不生效）；
        /// ③ `ChangeFrame` 必须真的触发**整窗重建**（`UpgradeHit` 换成新节点），不是把回调接上就算完。</para></summary>
        public List<string> SelfCheckUpgradeAnimationWiring()
        {
            var fails = new List<string>();
            if (!HasCard || Card == null)
            {
                fails.Add("前提：窗上没有卡（先 `ShowCard`）⇒ 本节断言**未执行**");
                return fails;
            }
            int lv0 = CardProgress.Level(Card.Id);
            Vector3 pos0 = transform.localPosition;
            // 🔴 计数一律读**增量**：本窗可能被同一宿主复用（`ShowCard` 换卡不销毁窗），
            //    而 `LevelUpEffect` 是懒建后一直留着的 ⇒ 绝对值会被上一次自检/上一次升级污染。
            int doAnim0 = LevelUpEffect != null ? LevelUpEffect.DoAnimCount : 0;
            int changeFrame0 = LevelUpEffect != null ? LevelUpEffect.ChangeFrameCount : 0;
            int finished0 = LevelUpEffect != null ? LevelUpEffect.FinishedCount : 0;
            int ntfFinished0 = LevelUpEffect != null ? LevelUpEffect.NotifierFinishedCount : 0;
            CardProgress.SetLevel(Card.Id, 1);              // 摆到可升级档（⚠️ 只在自检里）
            bool ok;
            try { ok = DoUpgrade(); }
            catch (System.Exception ex)
            {
                CardProgress.SetLevel(Card.Id, lv0);
                fails.Add("前提：`DoUpgrade` 抛异常（" + ex.Message + "）⇒ 本节其余断言**未执行**");
                return fails;
            }
            if (!ok)
            {
                CardProgress.SetLevel(Card.Id, lv0);
                fails.Add("前提：`DoUpgrade` 没成功（等级 1 时 `CanUpgrade` 应恒真）⇒ 本节其余断言**未执行**");
                return fails;
            }
            var fx = LevelUpEffect;
            if (fx == null)
            {
                CardProgress.SetLevel(Card.Id, lv0);
                RebuildKeepingState();
                fails.Add("**挂点**：`DoUpgrade` 之后 `LevelUpEffect` 仍是 null ⇒ 升级动画**根本没被实例化**"
                        + "（玩家看不到；改坏法 = 删掉 `DoUpgrade` 末尾那句 `PlayUpgradeAnimation(after)`）");
                return fails;
            }
            if (fx.gameObject != gameObject)
                fails.Add("**挂点**：动画组件必须挂在**窗根**上（`Build()` 只销毁子件 ⇒ 挂子件会在 1.45 s 那次"
                        + " `ChangeFrame` 重建时被一起销毁、动画中断）");
            if (fx.DoAnimCount != doAnim0 + 1)
                fails.Add("`DoUpgrade` 应恰好拉起**一次** `DoAnim`（增量 " + (fx.DoAnimCount - doAnim0) + "，期望 1）");
            if (!fx.InputBlocked)
                fails.Add("灭自证：`DoUpgrade` 之后必须处于**上锁**态（`InputBlocked == true`）"
                        + " —— 断「锁过」，⛔ 不是断「现在 false」");
            if (fx.onChangeFrame == null)
                fails.Add("`onChangeFrame` 没接（原版 = `upgradePanel.ChangeFrameOnLevelUp()`，落点应是 `RebuildKeepingState`）");
            if (fx.shakeTarget == null)
                fails.Add("`shakeTarget` 没接（菜单层没有相机 ⇒ 抖窗根）");

            // ---- 灭自证：动画在播 + clip 已挂 ⇒ 再点「升级」必须**不生效**
            //   判据 = `AnimationWillRun`（有 `Animation` **且挂着真 clip**），⛔ 不再是「有个 `Animation` 组件」。
            if (fx.myAnimation == null || fx.myAnimation.clip == null)
                fails.Add("**产品接线**：`DoUpgrade` 之后 `myAnimation` 应已挂上 `Level Up Card`（实得 "
                        + (fx.myAnimation == null ? "null" : "有组件但 clip 为空") + "）"
                        + " —— 改坏法 = 删掉 `PlayUpgradeAnimation` 里的 `EnsureUpgradeAnimation()`");
            else if (!UpgradeAnimLocked)
                fails.Add("灭自证：`InputBlocked` 为真且 clip 已挂（`AnimationWillRun`） ⇒ `UpgradeAnimLocked` 必须是 true");
            else
            {
                int lvLock = CardProgress.Level(Card.Id);
                var upHit0 = FindNewest("UpgradeHit");
                var wb = upHit0 != null ? upHit0.GetComponent<WindowButton>() : null;
                if (wb == null || wb.onClick == null)
                    fails.Add("前提：`UpgradeHit` 上没有 `WindowButton.onClick` ⇒ 下面那条「点升级被挡」**未执行**");
                else
                {
                    wb.onClick();
                    if (CardProgress.Level(Card.Id) != lvLock)
                        fails.Add("灭自证：动画在播时点「升级」**升级成功了**（Lv" + lvLock + " → Lv"
                                + CardProgress.Level(Card.Id) + "）⇒ 输入锁没生效");
                }
            }

            // ---- 反向灭自证：**空壳 `Animation`（没挂 clip）**⇒ 锁必须 false（否则 clip 一缺，升级钮就永久点不动）
            {
                var prevAnim = fx.myAnimation;
                var shell = new GameObject("B9_W37CLIP 空壳 Animation").AddComponent<Animation>();
                try
                {
                    fx.myAnimation = shell;
                    if (UpgradeAnimLocked)
                        fails.Add("灭自证：空壳 `Animation`（没挂 clip）时 `UpgradeAnimLocked` 必须是 **false**"
                                + " —— 否则 clip 一缺，升级钮就永久点不动（比「没锁」更糟）");
                }
                finally
                {
                    fx.myAnimation = prevAnim;
                    Object.DestroyImmediate(shell.gameObject);
                }
            }

            // ---- clip 的两条动画事件（手动打 = 等价于 clip @1.45 / @3.4833 s 到点）
            var hitBefore = FindNewest("UpgradeHit");
            fx.NotifierChangeFrame();
            var hitAfter = FindNewest("UpgradeHit");
            if (fx.ChangeFrameCount != changeFrame0 + 1)
                fails.Add("`ChangeFrame` 的增量应为 1（实得 " + (fx.ChangeFrameCount - changeFrame0) + "）");
            if (hitBefore == null)
                fails.Add("前提：事件之前找不到 `UpgradeHit` ⇒ 「换框触发重建」那条**未执行**");
            else if (object.ReferenceEquals(hitBefore, hitAfter) || hitAfter == null)
                fails.Add("`ChangeFrame` ②：换框回调**没有触发整窗重建**（`UpgradeHit` 还是同一颗节点）"
                        + " —— 原版这一跳 = `upgradePanel.ChangeFrameOnLevelUp()`，落点 = `RebuildKeepingState()`");
            fx.Tick(CardDisplayLevelUp.ChangeFrameFadeTime);

            fx.NotifierAnimationFinished();
            if (fx.InputBlocked) fails.Add("`AnimationFinished` 之后必须**解锁**（原义 = 重新开输入）");
            if (fx.NotifierFinishedCount != ntfFinished0 + 1)
                fails.Add("`NotifierFinishedCount` 的增量应为 1（实得 " + (fx.NotifierFinishedCount - ntfFinished0) + "）");
            if (fx.FinishedCount != finished0 + 1)
                fails.Add("`FinishedCount` 的增量应为 1（实得 " + (fx.FinishedCount - finished0) + "）");

            // ---- 抖完必须回原位
            fx.Tick(5f);
            if (Vector3.Distance(transform.localPosition, pos0) > 1e-3f)
                fails.Add("窗抖动收尾没回原位（实得 " + transform.localPosition + "，基准 " + pos0
                        + "）⇒ 整窗会永久偏 px（静默画面缺陷）");

            CardProgress.SetLevel(Card.Id, lv0);            // 还原摆过的等级
            RebuildKeepingState();                          // 画面回到自检前的档（卡框 = 等级）
            return fails;
        }

        /// <summary>自检 ③ · `Battle/ScenarioMaterialFader.cs` 的 `doFade` 开关（**灭自证**，与卡片详情窗**无关**）。
        /// <para>⚠️ 本段放在这里只因为本波白名单只有这个文件（`Battle/ScenarioMaterialFader.cs` 是 `B9_W17FX2` 的产物、
        /// `Editor/BattleScene.cs` 归 W24）⇒ **建议调度台把它挪到 `Editor/BattleScene.cs`** 的 `A1967 残尾` 那一节旁边。</para>
        /// <para>判据：`doFade` 是**取反开关**（两次 `DoScenarioBlend` 各翻一次，`DoScenarioBlend.c:78/:110`）+ `Update` 首句
        /// `if(!doFade) return`（`:15`）**且完成时归零**（`:75`）。`_doFade` 是私有字段、没有读数口 ⇒
        /// 这里用**黑盒**判：**第一次淡跑完之后再调一次，α 必须还会动**。改前（`Complete()` 里没有 `_doFade = false`）
        /// 第二次会被整条冻住 ⇒ 这条**必红**。</para></summary>
        public static List<string> SelfCheckScenarioFaderDoFade()
        {
            var fails = new List<string>();
            var sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                fails.Add("前提：`Shader.Find(\"Sprites/Default\")` 取不到 ⇒ 夹具建不出来，本节断言**未执行**");
                return fails;
            }
            var go = new GameObject("B9_W25UPGR 自检 · ScenarioMaterialFader doFade");
            var mr = go.AddComponent<MeshRenderer>();
            var src = new Material(sh) { name = "B9_W25UPGR fader source", color = new Color(1f, 1f, 1f, 1f) };
            mr.sharedMaterial = src;
            var f = go.AddComponent<ScenarioMaterialFader>();
            f.renderers = new Renderer[] { mr };

            f.DoScenarioBlend(new ScenarioBlendOptions
            {
                duration = 1f, direction = true, targetValue = 0.5f,
                filterOptions = new ScenarioBlendOptions.BlendFilterOptions(),
            });
            f.Advance(0.5f);
            float mid = mr.sharedMaterial != null ? mr.sharedMaterial.color.a : -1f;
            if (Mathf.Abs(mid - 0.75f) > 0.02f)
                fails.Add("前提：第一次淡没按恒定速率推进（半程应 ≈0.75，实得 " + mid.ToString("F4")
                        + "）⇒ 下面那条「第二次还会动」**未被证明**");
            f.Advance(0.6f);                                  // 越过终点 ⇒ Complete()
            float afterFirst = mr.sharedMaterial != null ? mr.sharedMaterial.color.a : -1f;

            f.DoScenarioBlend(new ScenarioBlendOptions
            {
                duration = 1f, direction = false, targetValue = 0f,
                filterOptions = new ScenarioBlendOptions.BlendFilterOptions(),
            });
            f.Advance(0.5f);
            float afterSecond = mr.sharedMaterial != null ? mr.sharedMaterial.color.a : -1f;
            if (Mathf.Abs(afterSecond - afterFirst) <= 1e-3f)
                fails.Add("灭自证：淡**跑完之后** `doFade` 没归零 ⇒ 第二次 `DoScenarioBlend` 被整条冻住"
                        + "（α 停在 " + afterFirst.ToString("F4") + "、一秒没动）"
                        + " —— 改坏法 = 删掉 `ScenarioMaterialFader.Complete()` 里的 `_doFade = false`"
                        + "（原版 `ScenarioMaterialFader__Update.c:75`）");

            var inst = mr.sharedMaterial;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(src);
            if (inst != null && inst != src) Object.DestroyImmediate(inst);
            return fails;
        }

        /// <summary>升级动画的 2D cue 只出声一次（见 `PlayUpgradeAnimation` 里那一段：cue 名本代理没查到）。</summary>
        bool _warnedNoLevelUpSound;

        // ============================================================ 升级 clip 的运行时路径（2026-10-27 `B9_W37CLIP`）
        // 判据：原版 `DoAnim` 第 ② 跳是 `myAnimation.Play()`（无参 ⇒ 播组件上的默认 clip），而 `myAnimation`
        //   是原版序列化字段（`CardDisplayLevelUpAnimationController.myAnimation`）⇒ 我们这侧等价物 =
        //   给**主卡（槽 0）的 `CardView` 根**挂 `Animation` 并把 `Level Up Card` 设成默认 clip（事件由 `SendMessage` 回调同名方法）。🔴 **2026-11-01（`B112W_B149`）就地订正**：原来挂「窗根」是错的 —— 原版 `Animation` 在 `…/Cards/CardUI`（展示卡本身），而 clip 10 条 path 全是 `2DCard/...` / `Lighting Rays`（相对那张卡）；挂窗根 ⇒ **一条都解析不到**。
        // 🔴 **`m_AnimationClipSettings.m_StopTime = 1` 不是 legacy clip 的 length**（本波已证：原版 66/66 条
        //   `m_Legacy: 1` 全都是 1；该字段只在 `UnityEditor.CoreModule.dll` 里存在、`UnityEngine.CoreModule.dll` 里 0 命中）。
        //   length = **曲线最晚键** ⇒ `Level Up Card` 的 3.4833 s，两条事件（1.45 / 3.4833）都在跨度之内。
        //   ⇒ ⛔ 别为了「够到事件」去改 `m_StopTime`（证据 → `报告/B9_W37CLIP_升级clip时长与路径.md`）。
        const string UpgradeAnimClipName = "Level Up Card";
        const string UpgradeAnimResourcePath = "Animations/Level Up Card";
        bool _warnedNoUpgradeClip;

        /// <summary>把 `Level Up Card` 从 `Resources` 取来挂到 `LevelUpEffect.myAnimation`（幂等；缺 clip 出声不静默）。</summary>
        void EnsureUpgradeAnimation()
        {
            var fx = LevelUpEffect;
            if (fx == null) return;
            if (fx.myAnimation != null && fx.myAnimation.clip != null) return;   // 已经接过
            var anim = fx.myAnimation != null ? fx.myAnimation : fx.gameObject.GetComponent<Animation>();   // 🔴 必须与 `CardDisplayLevelUp` **同 GO**（动画事件是 `SendMessage`）；宿主 = 主卡根
            if (anim == null) anim = fx.gameObject.AddComponent<Animation>();
            var clip = Resources.Load<AnimationClip>(UpgradeAnimResourcePath);
            if (clip == null)
            {
                fx.myAnimation = null;   // ⛔ 不挂「有组件没 clip」的空壳：那会让 `AnimationWillRun` 判错
                if (!_warnedNoUpgradeClip)
                {
                    _warnedNoUpgradeClip = true;
                    Debug.LogWarning("[CardDetail] 取不到 `Resources/" + UpgradeAnimResourcePath + "` ⇒ 升级动画的"
                                   + " `ChangeFrame`(1.45 s) / `AnimationFinished`(3.4833 s) 两条事件**不会到**"
                                   + "（重生成：`python -I -X utf8 工具/gen_anim_clips.py --write`）");
                }
                return;
            }
            anim.playAutomatically = false;      // 原版是 `DoAnim` 里显式 `Play()`（prefab 上 `m_PlayAutomatically` 也关着）
            anim.wrapMode = WrapMode.Once;       // clip 非循环（`m_LoopTime: 0`）⇒ 播完停，事件只发一次
            anim.enabled = true;
            if (anim.GetClip(UpgradeAnimClipName) == null) anim.AddClip(clip, UpgradeAnimClipName);
            anim.clip = anim.GetClip(UpgradeAnimClipName);   // `Play()` 无参时报的就是它
            fx.myAnimation = anim;
        }

        /// <summary>🔴 **本窗建卡用的卡面档位**（判据 → `资料/完全复刻/判据/B117-WPOPUP_菜单详情窗卡档.md`）。
        /// 原版 `Card Displayer Menu For Menu` 那 5 张 = 单位卡四行全 `16/16` + 阴影 `0.8`，
        /// 与战斗放大窗（`16/max 19`）**不是同一档** ⇒ 单独一档 `CardUse.MenuDetail`。
        /// ⚠️ 别改回 `Standard`（那是 19 / 23.55 / 18 / 15 + 0.604 ⇒ 卡名大 18.75%、效果大 ~47%）。
        /// 📌 追加在**类尾**（⛔ 别插进常量区）：本文件被账按行号引用 177 + 69 处。</summary>
        public const CardUse PopupCardUse = CardUse.MenuDetail;
    }

    // ============================================================ 卖多余副本（原版 `PlayerDataManager.SellSpareCards` 一族）
    //
    // 判据（🥇 反编译真体）：
    //   `SellSpareCards(Dictionary<string,int> cardsToSell, bool fromInit)`
    //     → cpp2il dev `PlayerDataManager.cs:13776-13799` · `decomp_full/PlayerDataManager__SellSpareCards.c`
    //   `SellSpareCardsRecursive()`（工厂）
    //     → cpp2il dev `PlayerDataManager.cs:13801-13805` · 真体 = `_SellSpareCardsRecursive_d__602__MoveNext.c`
    //   `ShouldSellCardsFromCrate()`
    //     → cpp2il dev `PlayerDataManager.cs:9982-10000` · `decomp_full/PlayerDataManager__ShouldSellCardsFromCrate.c`
    //   `<SellSpareCardsRecursive>b__602_0`（完成回调）
    //     → `decomp_full/PlayerDataManager___SellSpareCardsRecursive_b__602_0.c`
    //
    // 🔴 **三个原版事实（照抄，别按名字猜）**：
    //   ① `SellSpareCards` 的形参 `cardsToSell` **一次都没被读**（`.c` 里只出现 `this`；ILSpy 同一档）——
    //      它读的是字段 `pendingCardsToSell`。我们的等价物 = **把「待卖表」交进来**（见下面的差异 ②）。
    //   ② `ShouldSellCardsFromCrate` = `GetOwnedCount(GameCurrency.crystals) < 1601`
    //      （`.c`：`GetOwnedCount(_, 10)`，`10` = `GameCurrency.crystals`；`0x641` = **1601**）。
    //   ③ 递归体 = 「冷却节流 → 调云端卖卡 → 完成回调清 `isSellingCards` / 计数++ / 再递归」。
    //      `_003C…b__602_0` 那一条就是**完成回调**：`if (result != null) { isSellingCards=false; … OpsSession++ ; lastTime=Now; 再起递归 }`。
    //
    // 🔶 自己设计（非原版）：① 卖卡单价表 ② 「本地扣副本 + 记金币」替代云端 `sellSpareCards` 云函数
    //   ③ 批处理下没有帧循环 ⇒ 把「冷却 → 再递归」的异步节流压成一次同步 drain
    //   · 原版单价在服务端（PlayFab CloudScript），本机无判据 · 调度台 2026-10-27 裁定（B88_J2 批次）
    //   · 为什么必须自己定：判据为空（服务端），不是我们没找到；且工程边界②「不做真实经济」⇒ 金币只记账。
    //   · 差异 ②：原版「全库扫一遍多余副本」，我们**只卖调用方交进来的那张表** —— 因为我们的
    //     `CardProgress.Owned` 缺省是「给足」（= 卡组上限 + 9），全库扫会把**升级所需的冗余**一起卖掉
    //     （`CanUpgrade` 靠 `Spares`）。这是**行为等价下的安全收窄**，⛔ 不是「原版就这么做」。
    public static class CardSell
    {
        /// <summary>原版 `.c` 里的那个常量：`GetOwnedCount(crystals) &lt; 1601`。</summary>
        public const int CrystalThreshold = 1601;

        /// <summary>🔶 自己设计（非原版）：**卖一张**给多少金币（按稀有度；下标对齐 <see cref="CardProgress.NeedGold"/> 的量级）。
        /// 原版单价在服务端 CloudScript，本机四条取证全负 ⇒ 调度台 2026-10-27 裁定自拟。
        /// ⛔ 别拿它当原版数；将来远端真配置出现只改这一个方法。</summary>
        public static int GoldFor(string rarity)
        {
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "common": return 5;
                case "rare": return 10;
                case "epic": return 25;
                case "legendary": return 50;
                default: return 0;                 // `special` / 未知档：不出价（原版服务端同样按 rarity 定档）
            }
        }

        /// <summary>原版 `initialDuplicatesAlreadyProcessed`（`+0x41c`）。`fromInit` 那一支的**一次性闸**。</summary>
        public static bool InitialDuplicatesAlreadyProcessed;
        /// <summary>原版 `isSellingCards`（`+0x378`）—— 正本在 <see cref="PlayerInventoryOps"/>，
        /// 这里只是**同一格的转发**（⛔ 不写第二份状态）。</summary>
        public static bool IsSellingCards
        {
            get { return PlayerInventoryOps.IsSellingCards; }
            set { PlayerInventoryOps.IsSellingCards = value; }
        }
        /// <summary>原版 `waitingSellCardCooldown`（`+0x440`）—— 同上，转发到 <see cref="PlayerInventoryOps"/>。</summary>
        public static bool WaitingSellCardCooldown
        {
            get { return PlayerInventoryOps.WaitingSellCardCooldown; }
            set { PlayerInventoryOps.WaitingSellCardCooldown = value; }
        }
        /// <summary>本次 `SellSpareCardsRecursive` 卖掉的副本数 / 换到的金币（观测口，自检用）。</summary>
        public static int LastSoldCopies, LastSoldGold;

        /// <summary>≡ 原版 `ShouldSellCardsFromCrate()`：`GetOwnedCount(crystals) &lt; 1601`
        /// （判据见上面那一段；`crystals = 10` 是 `GameCurrency` 的枚举值）。</summary>
        public static bool ShouldSellCardsFromCrate()
        {
            return CurrencyExtensions.GetOwnedCount(GameCurrency.crystals) < CrystalThreshold;
        }

        /// <summary>≡ 原版 `SellSpareCards(Dictionary&lt;string,int&gt; cardsToSell, bool fromInit)`：
        /// 打一句 `Sell All Spare` →（`fromInit` 时走一次性闸）→ 在「没有待卖 ∧ 不在卖 ∧ 无冷却」时起一次 drain。
        /// <para>⚠️ 原版形参 `cardsToSell` 在体里没被读（读的是字段 `pendingCardsToSell`）；我们**把它当待卖表**用
        /// （见上面「差异 ②」）。</para></summary>
        public static void SellSpareCards(IDictionary<string, int> cardsToSell, bool fromInit = false)
        {
            Debug.Log("[CardSell] Sell All Spare");
            if (fromInit)
            {
                if (InitialDuplicatesAlreadyProcessed)
                {
                    Debug.LogWarning("[CardSell] initialDuplicatesAlreadyProcessed");
                    return;
                }
                InitialDuplicatesAlreadyProcessed = true;
            }
            int pending = PlayerInventoryOps.PendingCardsToSell;   // 原版读的是**字段** `pendingCardsToSell.Keys.Count`（形参 `cardsToSell` 一次都没被读）；🔴 B91 修：原来先把形参条数写进字段再判 `pending == 0` ⇒ 非空表**永远**进不了 drain（卖卡从不发生）
            if (pending == 0 && !IsSellingCards && !WaitingSellCardCooldown)
            {
                if (cardsToSell == null)
                {
                    Debug.LogWarning("[CardSell] 待卖表为空（原版那一支读 `pendingCardsToSell.Keys.Count == 0` ⇒ 仍会起 drain，"
                                     + "但全库扫会把升级冗余一起卖光 ⇒ 我们**不出声地空转**，⛔ 不是原版行为）");
                    return;
                }
                PlayerInventoryOps.PendingCardsToSell = cardsToSell.Count;   // 「字段 = 待卖表」的等价物（原版存字典本身，我们只留 `Keys.Count`）
                SellSpareCardsRecursive(cardsToSell);
            }
        }

        /// <summary>≡ 原版 `SellSpareCardsRecursive()`：**同步** drain 一遍待卖表（原版是协程，批处理下没有帧循环）。
        /// 每张卡：`spares = CardProgress.Spares(id, rarity)`；卖 `min(spares, 表中要卖数)` 张 →
        /// `CardProgress.AddOwned(…, -n)`（真扣）→ 金币按 <see cref="GoldFor"/> 记账 → 完成回调。</summary>
        public static void SellSpareCardsRecursive(IDictionary<string, int> cardsToSell)
        {
            LastSoldCopies = 0; LastSoldGold = 0;
            if (cardsToSell == null || cardsToSell.Count == 0) { OnSellSpareCardsRecursiveCompleted(); return; }
            if (IsSellingCards) return;                       // 原版同一档：已在卖就不再起一条
            IsSellingCards = true;
            var pool = CardDatabase.Load();
            foreach (var kv in cardsToSell)
            {
                string id = kv.Key;
                if (string.IsNullOrEmpty(id)) continue;
                string rarity = RarityOf(pool, id);
                var sellDef = CardDatabase.FindById(pool, id);
                int spares = CardProgress.Spares(id, rarity, sellDef != null ? sellDef.Type : null);   // 会话462：多余副本按真实库存 − 正确卡型上限
                int want = kv.Value <= 0 ? spares : System.Math.Min(kv.Value, spares);
                if (want <= 0) continue;
                CardProgress.AddOwned(id, rarity, -want);       // 真扣副本
                int gold = GoldFor(rarity) * want;
                if (gold > 0) Wallet.Grant(Wallet.KeyGold, gold);       // 🆕 会话447：入**顶栏金币权威桶** `Wallet.KeyGold`（原来是孤儿键 `"gold"`，顶栏读不到；`Wallet.CanonicalKey` 仍把旧 `"gold"` 当别名，旧档净额合并）
                LastSoldCopies += want; LastSoldGold += gold;
            }
            Debug.Log("[CardSell] 卖掉 " + LastSoldCopies + " 张多余副本，记 " + LastSoldGold + " 金币");
            OnSellSpareCardsRecursiveCompleted();
        }

        /// <summary>≡ 原版 `_003CSellSpareCardsRecursive_003Eb__602_0`（完成回调）：清 `isSellingCards`、
        /// 背包操作计数 +1、记时间戳，然后（原版）再起一次递归 —— 我们已一次性 drain 完 ⇒ **不再递归**
        /// （🔶 异步节流被压平，见上面「自己设计 ③」）。</summary>
        public static void OnSellSpareCardsRecursiveCompleted()
        {
            IsSellingCards = false;
            PlayerInventoryOps.PendingCardsToSell = 0;
            PlayerInventoryOps.LastInventoryOperationTime =
                (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds;
        }

        /// <summary>按 id 取稀有度（卡池里查不到 ⇒ `common` 档 0 金币，⛔ 不猜一个贵的）。</summary>
        static string RarityOf(IList<CardDef> pool, string id)
        {
            if (pool != null)
                for (int i = 0; i < pool.Count; i++)
                    if (pool[i] != null && pool[i].Id == id) return pool[i].Rarity;
            return "common";
        }

        /// <summary>自检用：清状态（⛔ 不碰玩家存档，`CardProgress.ResetForTest` 管那一半）。</summary>
        public static void ResetForTest()
        {
            InitialDuplicatesAlreadyProcessed = false;
            LastSoldCopies = 0; LastSoldGold = 0;
            PlayerInventoryOps.ResetForTest();
        }

        /// <summary>原版 `PlayerDataManager.GetFilteredSpareCardsToSell(int numberOfCardsToInclude,
        /// ref Dictionary&lt;string,int&gt; wholeList)`（账 392）：从 `wholeList` 里**按枚举序**取前
        /// `numberOfCardsToInclude` 条放进返回表，并把这 N 条**从 `wholeList` 移除**（ref 形参就地改）。
        /// <para>逐句判据 = `decomp_full/PlayerDataManager__GetFilteredSpareCardsToSell.c`：
        /// 第一段循环「`numberOfCardsToInclude &lt;= i` 就 break，否则 `result.Add(key, wholeList[key])`」；
        /// 第二段循环「遍历 `result.Keys` 逐个 `wholeList.Remove(key)`」。</para>
        /// <para>与原版一致的**有序性**：只依赖 `Dictionary` 的枚举序，原版也是（没有排序、没有取最近）。
        /// ⚠️ 与原版一并照抄「只取前 N 条、剩下的留在 `wholeList` 里等着下一批」（= 原版 `cardsPerCall` 分批卖）。</para></summary>
        public static Dictionary<string, int> GetFilteredSpareCardsToSell(
            int numberOfCardsToInclude, ref Dictionary<string, int> wholeList)
        {
            var result = new Dictionary<string, int>();
            if (wholeList == null) return result;                 // 原版对 null 会 NRE（我们出声不崩，见同族口径）
            int n = 0;
            foreach (var key in wholeList.Keys)                   // 原版：只往 result 里加，不动 wholeList
            {
                if (n >= numberOfCardsToInclude) break;
                result.Add(key, wholeList[key]);
                n++;
            }
            foreach (var key in result.Keys) wholeList.Remove(key); // 原版第二段：把这批从源表移除
            return result;
        }
    }
}
