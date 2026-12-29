// CardbackTable.cs — 原版 cosmetic ScriptableObject 里**卡背那一批**的运行期替身。
//
// 为什么需要它：卡背页那个筛选抽屉（原版 `Cosmetic FIlter`）里的 **`Army Filter` 要按阵营筛卡背**，
// 而「哪张卡背属于哪个阵营」在原版是**跑在 SO 上的**（`CosmeticItemCardback.cardArmy`）。
// 我们的 `Assets/` 里没有那份 SO（只在 `d:/2` 的导出里）⇒ 压成 `Resources/Cardbacks.json` 按图名查。
// **同一模式**：`UnitTweens.json` / `OffensiveCards.json` / `EnvironmentConditions.json` / `VfxMap`。
//
// 数据：`工具/gen_cardbacks.py` 从 `bundle_cosmeticsso_assets_all/MonoBehaviour/*.json`（1261 份）生成；
//       对账实测（同一次生成）：**243 个卡背 SO → 233 个图名，0 个对不上、0 个本地图缺表项、
//       0 个阵营查不出**（10 个 SO 与别的共用同一张图，逐对核过**阵营一致**）。
//       🆕 2026-12-27（会话457 · A-01 美容品页）：`items` 改为 **243 条全保留**（同图 SO 各占一条）——
//       原版 `CardbackCollectionTab.GetCollection` 是 `Where(收藏可见) → OrderBy(cardArmy)`，**不按图名去重**；
//       原版动态首屏第 1 格/第 5 格同图 = `Cardback_All_Closed alpha` 与 `Cardback_All_Ranked` 两个 SO。
//       `items` 的盘上顺序 = 收藏页原版序 **(armyId 升序, SO 名升序)**；`Count` 仍是**去重图名数 233**
//       （卡组编辑窗按图名取图用），收藏页的条目数走 `CollectionCount` / `CollectionNames()` = **243**。
//
// ==================================================================
//  判据（不猜）
// ==================================================================
//  · `cardArmy` 是 **`CardArmy` 枚举**（`d:/2/tools/il2cpp_out/dump.cs:45637-45650`）：
//    `0 Neutral · 10 Ultramarines · 20 Goff · 30 SaimHann · 40 Sautekh · 50 BlackLegion ·
//     60 Leviathan · 70 TauEmpire · 80 Sororitas · 90 Genestealers · 100 AstraMilitarum ·
//     110 DarkAngels · 120 EmperorsChildren · 130 SpaceWolves`
//    —— 与我们的 `CardDef.Faction` **逐字同名**（`cards_engine.json` 里就是这 13 个加 `Neutral` 之外的 13 个），
//    所以表里直接存**枚举名**，这一层不用再转。
//  · 🔴 **对账键不是 SO 名**：SO 名与图名**有 23 个对不上**（`Cardback_AM_Forge` ↔
//    `Cardback_AM_Forge_Grit and Determination` 那种）。真正对得上的是
//    **`imageReference.m_SubObjectName` 去掉结尾 `_Main`**（= 图集里那张 sprite 的名字，
//    而我们的 PNG 就是按 sprite 名导的）—— 实测 243/243 全中。生成脚本里写着这一段。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>卡背 → 阵营那张表。**只读**，懒加载 `Resources/Cardbacks.json`。</summary>
    public static class CardbackTable
    {
        public const string ResourcePath = "Cardbacks";

        [Serializable]
        public class Item
        {
            public string name;      // **我们的图名**（= `CardArt.CosmeticNames()` 里那一串）
            public string so;        // 原版 SO 名（可复查的坐标）
            public int armyId;       // `CardArmy` 枚举值
            public string army;      // 枚举名（= `CardDef.Faction` 那套；`Neutral` = 不属于任何阵营）
            public int rarity;
            public string uniqueId;
            // 🆕 会话457：原版 `CosmeticItem.showInCollectionOptions`（`d:/2/tools/il2cpp_out/dump.cs:46336-46343`）：
            //   `Hide = 0` · `Show = 5`（不持有也列出）· `OnlyIfOwned = 10`（只在库存持有时列出）。
            //   判据 = 原版 `CardbackCollectionTab.<>c.<GetCollection>b__3_0`：`IsHidden()` 为真 ⇒ 剔除；
            //   否则 `Show` ⇒ 留 · `OnlyIfOwned` ⇒ `InventoryManager.HasItem` 才留 · 其余（Hide）⇒ 剔。
            //   盘上 243 条实数：Show **40** + OnlyIfOwned **203** + Hide **0**（没有原版直标隐藏的卡背）。
            public int show;
            // 🆕 2026-10-19（B2）：**原版那张 sprite 的 `m_Rect` 与 `padding`**（都按**贴图像素**）——
            //   卡背「两段式」画法要的就是这六个（算式/判据全文 → `Core/CardbackFace.cs`）。
            //   `m_Rect` 233/233 恒 `707×1020`（`rectW/rectH`）；`padX = m_Rect − textureRect`，**逐张不同**。
            //   ⚠️ 表是**旧版**（没有这六列）时它们全是 `0` ⇒ `TrySpriteRect` 会按「未登记」返回 false
            //   （调用方退回老写法），**不是**静默当成「707×1020、padding 0」。
            public float rectW, rectH, padL, padR, padB, padT;
        }

        [Serializable]
        public class DefaultItem
        {
            public string army;      // 阵营（= `CardDef.Faction`）
            public string name;      // **我们的图名**（`CardArt.Cosmetic(name)` 直接取得到）
            public string cardback;  // 原版 SO 名（可复查的坐标）
            public string uniqueId;
        }

        [Serializable]
        class File
        {
            public string note;
            public Item[] items;
            /// <summary>🆕 2026-10-03（A20）：**每阵营的默认卡背** —— 原版 `DefaultCarbackByArmySO` 那张表。</summary>
            public DefaultItem[] defaults;
        }

        static Item[] _all;
        static Dictionary<string, Item> _byName;

        /// <summary>**去重图名数**（本地卡背图/卡组编辑窗口径 = 233）。⚠️ 收藏页条目数是 <see cref="CollectionCount"/>（243，含同图重复 SO）。</summary>
        public static int Count { get { EnsureLoaded(); return _byName != null ? _byName.Count : 0; } }

        /// <summary>🆕 会话457：`Cardbacks.json.items` 的**条目数**（原版 243 个卡背 SO 各占一条，含同图重复）。</summary>
        public static int EntryCount { get { EnsureLoaded(); return _all != null ? _all.Length : 0; } }

        static void EnsureLoaded()
        {
            if (_byName != null) return;
            _byName = new Dictionary<string, Item>(StringComparer.Ordinal);
            var ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta == null)
            {
                // **不静默**：表不在就当「一个都查不到」，调用方按「查不到」处理（并在自检里红）
                Debug.LogWarning("[CardbackTable] 取不到 Resources/" + ResourcePath + ".json —— "
                               + "跑 `python d:/4/Unity/工具/gen_cardbacks.py --write` 生成");
                _all = new Item[0];
                return;
            }
            File f = null;
            try { f = JsonUtility.FromJson<File>(ta.text); }
            catch (Exception e) { Debug.LogError("[CardbackTable] 解析失败：" + e.Message); }
            _all = (f != null && f.items != null) ? f.items : new Item[0];
            // 🆕 会话457：`items` 现在含 10 条同图重复 SO ⇒ 图名索引**以首条为准**（不再让末条覆盖）。
            //   盘上序 = (armyId, so) 升序 ⇒ 首条恰是旧版去重留下的那一件（同图同阵营、同 sprite 六列）——
            //   `Find(图名)` / `ArmyOf(图名)` / `DefaultFor` 的返回值与旧表逐名一致；`FindByUniqueId` 认全部 243 个 id。
            foreach (var it in _all)
                if (it != null && !string.IsNullOrEmpty(it.name) && !_byName.ContainsKey(it.name)) _byName[it.name] = it;
            _defaultByArmy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (f != null && f.defaults != null)
                foreach (var d in f.defaults)
                    if (d != null && !string.IsNullOrEmpty(d.army) && !string.IsNullOrEmpty(d.name))
                        _defaultByArmy[d.army] = d.name;
        }

        static Dictionary<string, string> _defaultByArmy;

        /// <summary>🆕 2026-10-03（A20）：**该阵营的默认卡背**（图名）—— 原版 `ArmyUtilities.GetDefaultCardback`。
        /// 查不到（阵营名不对 / 表没生成）返回 **null**（调用方自己决定退路，别拿空串冒充）。
        /// 判据只有这一处：`Resources/Cardbacks.json` 的 `defaults`，由 `工具/gen_cardbacks.py`
        /// 调 `工具/read_default_cardbacks.py` 从**原版原始字节**读出来（那份 SO 不在任何 bundle/导出里）。</summary>
        public static string DefaultFor(string army)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(army) || _defaultByArmy == null) return null;
            string v;
            return _defaultByArmy.TryGetValue(army, out v) ? v : null;
        }

        /// <summary>表里登记了几个阵营的默认卡背（自检用：应等于 13）。</summary>
        public static int DefaultCount { get { EnsureLoaded(); return _defaultByArmy != null ? _defaultByArmy.Count : 0; } }

        /// <summary>图名 → 阵营（`CardArmy` 枚举名；`Neutral` = 不属于任何阵营）。
        /// 查不到返回 **null**（别拿空串冒充 —— 调用方要能区分「查不到」与「Neutral」）。</summary>
        public static string ArmyOf(string cardbackName)
        {
            EnsureLoaded();
            Item it;
            return (cardbackName != null && _byName.TryGetValue(cardbackName, out it)) ? it.army : null;
        }

        /// <summary>图名 → 整条（要稀有度/uniqueId 时用）。查不到返回 null。</summary>
        public static Item Find(string cardbackName)
        {
            EnsureLoaded();
            Item it;
            return (cardbackName != null && _byName.TryGetValue(cardbackName, out it)) ? it : null;
        }

        /// <summary>🆕 2026-10-19（B2）：图名 → 原版那张 sprite 的 **`m_Rect` 与 `padding`**（都按**贴图像素**）。
        /// 这就是 uGUI 画一张卡背 sprite 用的**全部数据**（算式与判据全文 → `Core/CardbackFace.cs`）。
        ///
        /// <para>返回 **false**（调用方退回「按贴图自身比例内接」）有三种情形，**别把它们混成一种**：
        /// ① **名不在表里**（不是卡背，或 `&lt;名>_sdf` ——那批**故意不登记**，见 `CardbackFace` 文件头）；
        /// ② 表是**旧版**（没有那六列 ⇒ 反序列化出来是 `0`）；
        /// ③ `Resources/Cardbacks.json` 整个取不到。
        /// ⛔ **不许把 `0` 当成「`m_Rect.x == 0` 的合法值」往下算** —— 那会除零/画出零面积。</para></summary>
        public static bool TrySpriteRect(string cardbackName, out float rectW, out float rectH,
                                         out float padL, out float padR, out float padB, out float padT)
        {
            rectW = rectH = padL = padR = padB = padT = 0f;
            var it = Find(cardbackName);
            if (it == null || it.rectW <= 0f || it.rectH <= 0f) return false;
            rectW = it.rectW; rectH = it.rectH;
            padL = it.padL; padR = it.padR; padB = it.padB; padT = it.padT;
            return true;
        }

        /// <summary>按阵营筛图名（`army` 传 null/空 = 不筛）。判据只有这一处 ——
        /// 卡背页那个 `Army Filter` 与自检都走它。**顺序照 `allNames`**（铺格的次序不能变）。</summary>
        public static string[] NamesFor(string army, string[] allNames)
        {
            if (allNames == null) return new string[0];
            if (string.IsNullOrEmpty(army)) return allNames;
            var res = new List<string>();
            for (int i = 0; i < allNames.Length; i++)
            {
                var a = ArmyOf(allNames[i]);
                if (a != null && string.Equals(a, army, StringComparison.OrdinalIgnoreCase)) res.Add(allNames[i]);
            }
            return res.ToArray();
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        //  收藏页（外壳 → 收藏 → 美容品）口径 🆕 2026-12-27 会话457 · A-01
        //
        //  原版判据（`d:/2/tools/decomp_full/CardbackCollectionTab__GetCollection.c` +
        //  `CardbackCollectionTab.__c___GetCollection_b__3_0.c` / `b__3_1.c`，配合 dump.cs:46336-46343）：
        //    · `OrderBy(c => c.cardArmy)` —— lambda b__3_1 读 `*(int*)(c + 0x2c)` = `ObtainableItem.cardArmy`；
        //      LINQ `OrderBy` **稳定** ⇒ 同阵营内保持源集合次序。本表盘上已按 (armyId, SO 名) 排好，
        //      动态对拍：首屏前 6 格全是 Neutral(0)，第 1/5 格同图 = All_Closed alpha / All_Ranked。
        //    · `Where`：`IsHidden()` 为真 ⇒ 剔；否则 `Show(5)` ⇒ 留；`OnlyIfOwned(10)` ⇒ 库存持有时才留；
        //      `Hide(0)`/其它 ⇒ 剔。`IsHidden()` = `FeatureConfig.IsItemHidden`（按运行期配置的
        //      expansionsHidden/armiesHidden 隐藏）；原版离线 titleData 的 FeatureConfig 只含 features，
        //      没有这两张隐藏表，且 243 个卡背 SO 的 showInCollectionOptions 实读 = Show 40 + OnlyIfOwned 203 + Hide 0
        //      ⇒ 实际隐藏 0 条。D4 没有 FeatureConfig 隐藏清单；将来若拿到清单，只在这一处加剔除。
        //    · 原版**不按图名去重**：同图的两个 SO 是两格。D4 没有逐件库存/收藏数（`Resources/Art/cardbacks`
        //      与卡背装备都是全解锁）⇒ `owned = true` 是全解锁口径的默认值；`owned = false` 仅给自检/将来接库存用。
        //  ⛔ 这段只服务收藏窗美容品页；卡组编辑窗的卡背抽屉仍走 `CardArt.CosmeticNames()` + `NamesFor`（233 个图名）。
        // ════════════════════════════════════════════════════════════════════════════════════

        public const int ShowHide = 0, ShowAlways = 5, ShowOnlyIfOwned = 10;

        /// <summary>原版 `Where` 的后半段（`IsHidden == false` 之后）：该 `showInCollectionOptions` 值是否列出。
        /// `owned` = 玩家库存是否持有该卡背（D4 全解锁口径恒 true）。Hide / 未知值一律不列（原版默认分支 false）。</summary>
        public static bool IsShownInCollection(int show, bool owned)
        {
            if (show == ShowAlways) return true;
            if (show == ShowOnlyIfOwned) return owned;
            return false;
        }

        /// <summary>整条判断（空条目/无名条目不列）。</summary>
        public static bool IsShownInCollection(Item it, bool owned)
        {
            return it != null && !string.IsNullOrEmpty(it.name) && IsShownInCollection(it.show, owned);
        }

        /// <summary>🆕 会话457：**收藏 → 美容品页该铺的全部卡背名，按原版显示序**（243 条，含同图重复项）。
        /// 顺序 = `Cardbacks.json.items` 的盘上序 (armyId 升序, SO 名升序)；重复项是**同一个名字字符串**出现多次，
        /// 调用方按**数组下标**建格，⛔ 不要用 `HashSet`/按名去重（会把同图 SO 的格子吞掉）。
        /// <paramref name="owned"/> 缺省 true = D4 全解锁口径（OnlyIfOwned 203 条也全部列出）。</summary>
        public static string[] CollectionNames(bool owned = true)
        {
            var items = CollectionItems(owned);
            var res = new List<string>(items.Count);
            for (int i = 0; i < items.Count; i++) res.Add(items[i].name);
            return res.ToArray();
        }

        /// <summary>🆕 会话469（SHELL-COLL-002·美容品重复格）：与 <see cref="CollectionNames"/> **同一过滤、同一显示序**的整条列表
        /// （243 条含同图重复 SO，每条保留自己的 `so` / `uniqueId` / `army` / `rarity`）。
        /// 原版 `CardbackCollectionTab.OnItemSelected(item)` 把被点那一格的 SO 原样交给 `ItemDisplayWindowContext(item,1)`；
        /// 旧实现只把**图名**字符串带到点击回调、`ItemDisplayWindow.ForCardback(name)` 只能按图名 `Find` 取首条 SO ⇒
        /// 10 个同图重复格（如 `Cardback_All_Closed alpha` 与 `Cardback_All_Ranked`）资料窗永远显示排在前面的那条。
        /// 收藏格一律用本列表按**下标/条目**走；⛔ 别再用按名 `Find` 替条目身份。
        /// <paramref name="owned"/> 缺省 true = D4 全解锁口径。</summary>
        public static List<Item> CollectionItems(bool owned = true)
        {
            EnsureLoaded();
            var res = new List<Item>(_all.Length);
            for (int i = 0; i < _all.Length; i++)
            {
                Item it = _all[i];
                if (IsShownInCollection(it, owned)) { res.Add(it); continue; }
                // ShowOnlyIfOwned + 未拥有：只有这一档会被 owned 过滤；其它隐藏档原版 Where 也不列。
                // （保留 IsShownInCollection 单判据；此分支只为说明 owned=false 时 40 条 Show 仍列出。）
            }
            return res;
        }

        /// <summary>收藏页全解锁口径下的条目总数（= `CollectionNames().Length`；现读 **243**）。</summary>
        public static int CollectionCount
        {
            get
            {
                EnsureLoaded();
                int n = 0;
                for (int i = 0; i < _all.Length; i++) if (IsShownInCollection(_all[i], true)) n++;
                return n;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        //  uniqueId 查询口（🆕 2026-11-04 · 执行写手 `B142-E73` · 任务 `B142-CARDBACK-ID`）
        //  ✅ 已复刻（2026-11-04 · B142-E73 · 判据 = `Resources/Cardbacks.json` 每条的 `uniqueId`；断言 = `Editor/B142_E73_Assert.cs` B 组）
        //  ⚠️ 本节成员**追加在类尾**（`CLAUDE.md`：新成员别插进既有成员之间）。
        //
        //  为什么要有它：战役奖励表（`Shell/CampaignData.cs:439`）里**两张卡背奖励**带的是
        //  **`uniqueId`（32 位 hex）**，而 `_byName` 只按**图名**索引 ⇒ `RewardService.RewardKindOf`
        //  认不出 ⇒ 落 `rs-item:unresolved`（`报告/B142_E54.md` §6·1 那 2 条）。
        //  判据 = `Resources/Cardbacks.json` 每条的 `uniqueId`（生成器 `工具/gen_cardbacks.py` 从原版
        //  cosmetic SO **实读**；现读 243/243 都有、0 个重复（会话457 起含 10 条同图 SO，各有各的 id），
        //  13 条 `defaults` 的 uniqueId 全落在 items 里）。
        //  ⛔ 不按「名字像卡背」猜 —— 只认这张表里登记过的 id。
        // ════════════════════════════════════════════════════════════════════════════════════

        static Dictionary<string, Item> _byUniqueId;

        /// <summary>`uniqueId` → 整条（原版 `ObtainableItem.uniqueId` 的查法）。查不到返回 **null**
        /// （⛔ 不拿空串冒充 —— 调用方要能区分「查不到」与「名字为空」）。
        /// <para>字典**懒建**：第一次调用时从已加载的 `_all` 建一次（不碰 <see cref="EnsureLoaded"/> 的既有流程）。</para></summary>
        public static Item FindByUniqueId(string uniqueId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(uniqueId)) return null;
            if (_byUniqueId == null)
            {
                _byUniqueId = new Dictionary<string, Item>(StringComparer.Ordinal);
                for (int i = 0; i < _all.Length; i++)
                {
                    Item it = _all[i];
                    if (it == null || string.IsNullOrEmpty(it.uniqueId)) continue;
                    if (!_byUniqueId.ContainsKey(it.uniqueId)) _byUniqueId[it.uniqueId] = it;
                }
            }
            Item hit;
            return _byUniqueId.TryGetValue(uniqueId, out hit) ? hit : null;
        }

        /// <summary>`uniqueId` → **图名**（= `FindByUniqueId(...).name`）。查不到返回 **null**。</summary>
        public static string NameOfUniqueId(string uniqueId)
        {
            Item it = FindByUniqueId(uniqueId);
            return it != null ? it.name : null;
        }
    }
}
