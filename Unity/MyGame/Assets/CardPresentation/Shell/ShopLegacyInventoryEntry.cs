// ShopLegacyInventoryEntry.cs — 会话453（N-05 · 🔶 自己设计，非原版）：**旧版已购卡包（旧官方 ShopContainer 库存）在新生产商店里的本地只读入口**。
//
// ============================ 🔴 2026-12-27 用户裁定：可见入口已从生产撤除（最高优先 · 覆盖下面会话453 的旧口径）============================
//  · 用户指出「原版没有这个东西」（主对话原版客户端实拍确认原版商店没有该区块）⇒ 「旧版已购卡包」折叠条/展开面板本身就是 🔶 自设计的可见 UI，必须撤掉。
//  · 现状：生产 `ShopTabPage.Setup()` **已不再调用** `Attach`；`Attach` 自身也由编译常量 `ProductionMountEnabled = false` 硬门 ⇒ **恒返回 null、一个节点/命中区/文本/红点都不建**（即使旧 7 变体库存 >0）。
//  · 旧库存**原样保留**在存档 `Inventories.Containers` 的旧 id 下 —— 不删、不清零、不改写、不迁移、不扣钱；正常商店只保留原版 13 件货架 0 价开包。
//  · 本文件只作**不挂载的存档兼容代码 / 历史参考**保留；开包链与数据层（`BoosterOpenLedger.TryOpenRealContainer`、`BoosterOpenOwned` 等）不动。
//  · 下面从「为什么要有它 / 它是什么 / 点打开 → …」起全部是**撤除前的实现记录**，不是现役生产行为；该入口旧库存开包的白屏观感 bug 也因此不可达、不再修。
//
// ============================ 为什么要有它 ============================
//  · 会话451 起生产的「增强包」页只挂 `ShopOfflineModShelf` 13 件（容器 id 带 `offline_mod::` 前缀）。
//  · `ShopLegacyBoosterMigration` 只把 4 个**同卡包等价**的普通旧容器迁到 overlay（UM / EC / SW / Goff Expansion）；
//    其余 7 个旧官方容器（1 个普通扩展 `Booster Pack Ultramarines Expansion` + 6 个 `Legendary *` 变体）内容不同，
//    ⛔ 不能当普通包/overlay 包开 ⇒ 原样留在 `Inventories.Containers` 的旧 id 下。
//    新货架没有这些 id ⇒ 老档里已买未开的这 7 种库存没有可达入口。本文件补这一个入口。
//
// ============================ 它是什么 / 不是什么 ============================
//  · 🔶 **自己设计（非原版）**：原版没有「旧版已购卡包」这种区块；它是本复刻的旧存档兼容区，只在**旧版 7 个变体至少 1 种库存 >0** 时出现。
//    零旧库存 ⇒ `Attach` 直接返回 null、**一个节点都不建** ⇒ 生产商店的版面/节点计数/既有断言原样不变。
//    它**不是**一面官方货架、不是官方 SKU、没有价格/购买/限购/倒计时/折扣，也不产生任何新可售条目；不联网、不扣钱。
//  · 入口 = Packs 页底部空带（两行货架 983.74 之下、横向滚动条 `Sliding Area` 1051.32 之上）左侧一颗紧凑的暗色圆角条「旧版已购卡包」。
//    点它展开/收起一块自设计的列表面板：每种**有库存**的旧变体一行 = 官方词条派生的名字 + 现有数量 + 「打开」。
//    名字/立绘/容器行一律取既有 `BoosterOfferShelf.Build()` 的只读结果（官方 `booster_tables.json` + 官方词条），不另编数据。
//    面板明标「旧存档中的已购物品 · 非在售商品」，暗色底 + 金色打开钮沿用工程现有 `GenericRoundedSquare` / `40K_button` 视觉件，
//    与官方 13 件透明立绘货架卡明显不同。
//  · 点「打开」→ `ShopTabPage.OpenLegacyOwnedContainer(id)` → `BoosterPackOpenWindow.ShowOwnedLegacyContainer(offer, seed)`：
//    仍是既有严格真实容器链 `BoosterOpenOwned.TryTakeOwnedCards` → `BoosterOpenLedger.TryOpenRealContainer`
//    （只读校验 → 扣 `Inventories.Containers` 该旧 id 1 个并落盘回读 → `BoosterTables.RollPackIds` 用官方原容器五槽摇卡 → 发卡入库 → 保底计数）。
//    **不改官方 booster_tables.json / shop_economy.json，不改 4 条迁移映射，不走购买账本、不扣金币。**
//    成功后 `ShopTabPage.Setup()` 整页重建：本区按最新数量重画；全部开完/库存归零 ⇒ `Attach` 不再建任何节点，入口消失。
//  · 开包失败（表缺/落盘失败等）⇒ 既有账本内部不扣或已回滚；页面关窗、不谎报、不回退自拟 RollPack；旧库存原样保留。失败出声并计数。
//
// ============================ 自定几何/队列（🔶 非原版值）============================
//  · 折叠条：底边落在两行货架下沿与滚动条之间，位置全由 `ShopTabPage.Flex*` 现算（⛔ 不写死旧 prefab 数）。
//    🆕 会话453 N-06 运行期校正后（生产）：桌面档 x=vp.x1+24.53=355.2 设计 px（1600×900 actual≈296）、两行下沿 768、带宽 283.32、仍取宽 560 高 46；
//    小屏档 `SmallScreenUI.Enabled` 只把格高 319.2→335.16（两行下沿 799.92），带宽仍有 251.4 ⇒ 保持常规档；`avail<58` 的紧凑分支保留给将来更小档。
//  · 展开面板：宽 780，左沿与折叠条对齐，下沿在折叠条上方 8px；行高 48、行距 6、头 74、底垫 14；最多 7 行（总高 ≤460）。
//  · 渲染/命中队列 3038–3050：高于 Packs 页官方内容最高档（QOfferPriceHit=3033），低于原版弹窗基档（BoosterInfoPopup.QBase 3070）。
//    压暗层 QBackdrop 3038 / 命中 QBackdropHit 3039 吃住面板外的点击（不会点到背后的官方货架）；行命中 3047、折叠条命中 3050 在最上。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）· ⛔ 已从生产撤除（2026-12-27 用户裁定：原版没有该区块）：旧版已购卡包入口只作不挂载的存档兼容代码保留。
    /// 生产门控 = <see cref="ProductionMountEnabled"/> 恒 false ⇒ <see cref="Attach"/> 恒 null、零节点；旧库存原样留在存档。判据/历史见文件头。</summary>
    public sealed class ShopLegacyInventoryEntry : MonoBehaviour
    {
        // ============================================================ 🔴 生产门控（2026-12-27 用户裁定）
        /// <summary>🔴 **恒 false（编译常量）**：原版商店没有「旧版已购卡包」区块 ⇒ 自设计可见入口不得出现在生产 UI。
        /// `Attach` 第一句就是它 ⇒ 恒返回 null、不建任何节点/命中区/文本；`ShopTabPage.Setup()` 也已撤除调用点。
        /// ⛔ 不要为任何「想看折叠条」的目的把它改回 true —— 用户明确否定该可见自设计入口。旧库存数据不受影响（不删/不清零/不改写/不迁移）。</summary>
        public const bool ProductionMountEnabled = false;

        // ============================================================ 旧变体清单（逐字来自 Assets/RuleEngine/Resources/booster_tables.json 的 official containers）
        //   11 个官方容器去掉 `ShopLegacyBoosterMigration.Mappings` 已迁走的 4 个，余下正好这 7 个（顺序 = 旧货架 家族→普通先于传奇→基础先于扩展）。
        public const int ExpectedLegacyVariants = 7;
        public static readonly string[] LegacyContainerIds =
        {
            "Booster Pack Ultramarines Expansion",                 // 普通扩展（与普通 UM 不同：5 槽含扩展专属）
            "Booster Pack Legendary Ultramarines",                // 传奇变体
            "Booster Pack Legendary Ultramarines Expansion",      // 传奇扩展
            "Booster Pack Legendary Goff",                        // 传奇变体
            "Booster Pack Legendary Goff Expansion",              // 传奇扩展
            "Booster Pack Legendary Emperors Children",           // 传奇变体
            "Booster Pack Legendary Space Wolves",                // 传奇变体
        };

        // ---- 自设计节点名（诊断/自检按名找）----
        public const string RootName = "Legacy Booster Inventory";
        public const string ToggleNodeName = "Legacy Booster Inventory Toggle";
        public const string OverlayNodeName = "Legacy Booster Inventory Overlay";
        public const string BackdropNodeName = "Backdrop";
        public const string BackdropHitNodeName = "Backdrop Hit";
        public const string PanelBgNodeName = "Panel Background";
        public const string PanelTitleNodeName = "Title";
        public const string PanelSubtitleNodeName = "Subtitle";
        public const string PanelSummaryNodeName = "Summary";
        public const string RowNodePrefix = "Legacy Booster Offer ";
        public const string RowBgNodeName = "Background";
        public const string RowNameNodeName = "Name";
        public const string RowCountNodeName = "Count";
        public const string RowOpenVisualNodeName = "Open Button Visual";
        public const string RowOpenLabelNodeName = "Open Label";
        public const string RowOpenHitNodeName = "Open Hit";
        public const string ToggleTitleNodeName = "Title";
        public const string ToggleHintNodeName = "Hint";

        // ---- 渲染/命中队列（自设计，见文件头；均在官方 Packs 内容之上、原版弹窗基档之下）----
        public const int QBackdrop = 3038, QBackdropHit = 3039, QPanelBg = 3040, QPanelTitle = 3041, QPanelSummary = 3042,
                         QRowBg = 3043, QRowName = 3044, QRowCount = 3044, QRowActionBg = 3045, QRowActionText = 3046,
                         QRowHit = 3047, QToggleBg = 3048, QToggleTitle = 3049, QToggleHint = 3049, QToggleHit = 3050;

        // ---- 自设计版式（px，设计空间 1920×1080）----
        public const float ToggleWidthDesktop = 560f, ToggleWidthCompact = 440f, ToggleHeightDesktop = 46f;
        public const float PanelWidth = 780f, PanelGapAboveToggle = 8f, PanelHeaderH = 74f, RowH = 48f, RowGapY = 6f, PanelPadBottom = 14f, PanelRowPadX = 18f;
        public const float RowActionW = 112f, RowCountW = 74f;

        // ---- 自设计配色（🔶 非原版取色；沿用原版九宫格/按钮贴图着色）----
        static readonly Color ToggleTint = new Color(0.27f, 0.155f, 0.12f, 0.97f);
        static readonly Color PanelTint = new Color(0.105f, 0.075f, 0.065f, 0.987f);
        static readonly Color RowTint = new Color(0.235f, 0.17f, 0.145f, 0.99f);
        static readonly Color BackdropTint = new Color(0f, 0f, 0f, 0.46f);
        static readonly Color TitleColor = new Color(0.992f, 0.868f, 0.733f, 1f);
        static readonly Color HintColor = new Color(0.992f, 0.78f, 0.48f, 1f);
        static readonly Color SubtitleColor = new Color(0.78f, 0.72f, 0.66f, 1f);
        static readonly Color RowNameColor = new Color(0.972f, 0.937f, 0.866f, 1f);
        static readonly Color RowCountColor = new Color(0.902f, 0.78f, 0.58f, 1f);
        static readonly Color OpenLabelColor = new Color(1f, 0.97f, 0.9f, 1f);

        // ---- 自设计文案（zh / en；其余语档回落 en —— 本区不是官方词条，⛔ 不塞进官方本地化表）----
        public const string TitleZh = "旧版已购卡包";
        public const string TitleEn = "Legacy owned packs";

        static bool Zh { get { return Loc.Current == AvailableLanguages.Chinese; } }
        static string Pick(string zh, string en) { return Zh ? zh : en; }

        public static string TitleText { get { return Pick(TitleZh, TitleEn); } }
        public static string SubtitleText
        {
            get
            {
                return Pick("旧存档中的已购物品 · 非在售商品 · 点击条目逐包打开",
                            "Owned in an older save · not for sale · select a pack to open it");
            }
        }
        public static string ActionText(bool expanded)
        {
            return expanded ? Pick("收起", "Hide") : Pick("查看", "View");
        }
        public static string OpenLabelText { get { return Pick("打开", "Open"); } }
        public static string SummaryText(int kinds, int total)
        {
            if (Zh) return kinds + " 种 · 共 " + total + " 包";
            return kinds + (kinds == 1 ? " kind · " : " kinds · ") + total + (total == 1 ? " pack" : " packs");
        }
        public static string ToggleHintText(int kinds, int total, bool expanded)
        {
            return SummaryText(kinds, total) + (Zh ? "   " : "   ") + ActionText(expanded);
        }

        /// <summary>旧版已购包开包种子（🔶 自设计）：不占货架的 Page*1000+Index 命名空间；同一条目固定 ↔ 与官方已拥有条同性质可复现。</summary>
        public const int SeedBase = 0x4C470000;
        public static int SeedForOrdinal(int ordinal) { return unchecked(SeedBase + ordinal); }

        // ============================================================ 数据（只读）

        /// <summary>旧版已购变体的一条只读视图（仅 Owned&gt;0 才出现）。</summary>
        public sealed class OwnedLegacyPack
        {
            public int Ordinal;
            public string ContainerId;
            public int Owned;
            /// <summary>`BoosterOfferShelf.Build()` 按当前语档由官方词条派生的完整名（官方容器 id 不变）。</summary>
            public string DisplayName;
            /// <summary>去掉通用类型词尾的紧凑显示名（仍由官方词条派生）；面板行用。</summary>
            public string ShortName;
            /// <summary>对应的既有官方容器条（`ShopOffer` 是值类型 ⇒ 用 `Nullable` 表达「表缺/没找到」）。</summary>
            public ShopOffer? Offer;
        }

        /// <summary>旧 id 在 7 条清单里的下标；非旧版保留变体 ⇒ -1。</summary>
        public static int OrdinalOf(string containerId)
        {
            if (string.IsNullOrEmpty(containerId)) return -1;
            for (int i = 0; i < LegacyContainerIds.Length; i++)
                if (string.Equals(LegacyContainerIds[i], containerId, StringComparison.Ordinal)) return i;
            return -1;
        }

        public static bool IsLegacyId(string containerId) { return OrdinalOf(containerId) >= 0; }

        /// <summary>7 个旧变体的当前拥有数之和（只读；负数/坏值按 0 计）。</summary>
        public static int TotalLegacyOwned()
        {
            int total = 0;
            for (int i = 0; i < LegacyContainerIds.Length; i++)
            {
                int n = BoosterOpenOwned.OwnedCount(LegacyContainerIds[i]);
                if (n > 0) total += n;
            }
            return total;
        }

        /// <summary>7 个旧变体里当前有库存的种类数（只读）。</summary>
        public static int OwnedLegacyKindCount()
        {
            int k = 0;
            for (int i = 0; i < LegacyContainerIds.Length; i++) if (BoosterOpenOwned.OwnedCount(LegacyContainerIds[i]) > 0) k++;
            return k;
        }

        static string ShortNameOf(string display)
        {
            if (string.IsNullOrEmpty(display)) return "";
            string s = display.Trim();
            string typeWord = Loc.HasAnyTerm("MenuShop/ShopItemType/BoosterPack") ? Loc.T("MenuShop/ShopItemType/BoosterPack") : null;
            if (!string.IsNullOrEmpty(typeWord))
            {
                typeWord = typeWord.Trim();
                string suffix = " " + typeWord;
                if (s.Length > suffix.Length && s.EndsWith(suffix, StringComparison.Ordinal))
                {
                    string cut = s.Substring(0, s.Length - suffix.Length).Trim();
                    if (cut.Length > 0) return cut;
                }
            }
            return s;
        }

        /// <summary>按当前语档读旧 7 个变体的官方容器条（只为有库存的构造视图；名字/立绘/容器全部来自既有 BoosterOfferShelf）。</summary>
        public static List<OwnedLegacyPack> ReadOwnedPacks()
        {
            var list = new List<OwnedLegacyPack>();
            // 先只读库存：全为 0 ⇒ 直接返回，连 BoosterOfferShelf.Build() 都不调（零旧库存路径保持最轻，绝不影响生产货架/断言）。
            var counts = new int[LegacyContainerIds.Length];
            bool any = false;
            for (int i = 0; i < LegacyContainerIds.Length; i++) { counts[i] = BoosterOpenOwned.OwnedCount(LegacyContainerIds[i]); if (counts[i] > 0) any = true; }
            if (!any) return list;
            ShopOffer[] shelf = null;
            try { shelf = BoosterOfferShelf.Build(); }
            catch (Exception e) { Debug.LogWarning("[Shop][LegacyInventory] 读取旧官方容器条异常（仍按原始 id 显示库存，不静默）：" + e.GetType().Name + "：" + e.Message); }
            for (int i = 0; i < LegacyContainerIds.Length; i++)
            {
                string id = LegacyContainerIds[i];
                int n = counts[i];
                if (n <= 0) continue;
                ShopOffer? offer = null;
                if (shelf != null)
                    for (int j = 0; j < shelf.Length; j++)
                        if (string.Equals(shelf[j].ContainerId, id, StringComparison.Ordinal)) { offer = shelf[j]; break; }
                string display = offer.HasValue && !string.IsNullOrEmpty(offer.Value.Name) ? offer.Value.Name : id;
                list.Add(new OwnedLegacyPack { Ordinal = i, ContainerId = id, Owned = n, DisplayName = display, ShortName = ShortNameOf(display), Offer = offer });
            }
            return list;
        }

        /// <summary>旧变体对应的既有官方容器条（`BoosterOfferShelf.Build()` 里的同 id 条，`IsRealContainerOffer=true`）。
        /// 返回 false ⇒ 非旧 7 变体 / 表缺 / 找不到（`offer` = default）。`ShopOffer` 是值类型 ⇒ 用 Try 形参表达「没有」。</summary>
        public static bool TryGetOffer(string containerId, out ShopOffer offer)
        {
            offer = default(ShopOffer);
            if (OrdinalOf(containerId) < 0) return false;
            var shelf = BoosterOfferShelf.Build();
            if (shelf == null) return false;
            for (int j = 0; j < shelf.Length; j++)
                if (string.Equals(shelf[j].ContainerId, containerId, StringComparison.Ordinal)) { offer = shelf[j]; return true; }
            return false;
        }

        /// <summary>🆕 会话469（N-05 残留修复）：把旧变体容器条整理成「喂给开包窗」的那一份 —— 只补展示身份，不动库存/账本/原始行。
        /// <para>根因证据：原版 4 个传奇变体的 ShopContainer `cardArmy` 字段是 0（`booster_tables.json` 实读）；`BoosterPackOpenWindow.ArmyOfOffer`
        /// 对真实条只看 `ContainerArmy &gt; 0`，否则回落主图名表 `ArmyOfArt(o.Art)`。`Booster Pack Legendary Ultramarines Expansion` 的立绘
        /// `40K_shop_offer_booster_UM_Expansion_1`、`Booster Pack Legendary Goff Expansion` 的 `40K_shop_offer_booster_Ork_Expansion` 都不在那张表里
        /// ⇒ `Army = null` ⇒ `CardArt.CardBack(null)` / `CardBackSdf(null)` 5 格全缺（白屏观感）、卡包 prefab 退回通用 Standard、armyText 回落「所有军队」、cue 退回 Standard。
        /// （454 首行的普通 Expansion `cardArmy=10` 已由会话455的 `ArmyOfOffer` 权威枚举修好；本条补的是剩下的两个传奇扩展。）</para>
        /// <para>修法：仅当原始 `ContainerArmy &lt;= 0` 时，用 `BoosterOfferShelf.DerivedCardArmy`（五槽官方 DropTableItem.army 的一致值）填**副本**的 ContainerArmy。
        /// 原始 `TryGetOffer` 返回值不改；行数据 / 存档 / 库存 / 发卡逻辑一律不碰。</para></summary>
        public static ShopOffer ResolveOpenOffer(ShopOffer offer)
        {
            if (offer.ContainerArmy > 0 || !offer.IsRealContainerOffer) return offer;
            int derived = BoosterOfferShelf.DerivedCardArmy(offer.ContainerId);
            if (derived <= 0) return offer;
            offer.ContainerArmy = derived;
            return offer;
        }

        // ============================================================ 生命周期 / 挂载

        MainMenuSubmenuWindow _win;
        Transform _pageRoot;
        Action<string> _onOpen;
        bool _expanded;
        Label _toggleTitle, _toggleHint;
        WindowButton _toggleButton;
        Transform _overlayRoot;
        int _shownKinds, _shownTotal;
        string _hintShown = "";
        readonly Dictionary<string, WindowButton> _openButtons = new Dictionary<string, WindowButton>(StringComparer.Ordinal);
        readonly Dictionary<string, Transform> _rowNodes = new Dictionary<string, Transform>(StringComparer.Ordinal);
        readonly List<string> _shownIds = new List<string>();

        /// <summary>只读：当前面板是否展开。</summary>
        public bool Expanded { get { return _expanded; } }
        /// <summary>只读：最近一次读数 = 有库存的旧变体种类数。</summary>
        public int ShownKinds { get { return _shownKinds; } }
        /// <summary>只读：最近一次读数 = 旧变体库存总包数。</summary>
        public int ShownTotal { get { return _shownTotal; } }
        /// <summary>自检读口：折叠条上的提示文字（最近一次设置值）。</summary>
        public string HintShown { get { return _hintShown; } }
        /// <summary>自检读口：折叠条命中件（`WindowButton`）。</summary>
        public WindowButton ToggleButtonForTest { get { return _toggleButton; } }
        public WindowButton OpenButtonForTest(string containerId)
        {
            WindowButton b;
            return !string.IsNullOrEmpty(containerId) && _openButtons.TryGetValue(containerId, out b) ? b : null;
        }
        public Transform RowNodeForTest(string containerId)
        {
            Transform t;
            return !string.IsNullOrEmpty(containerId) && _rowNodes.TryGetValue(containerId, out t) ? t : null;
        }
        public string[] ShownContainerIdsForTest { get { return _shownIds.ToArray(); } }
        /// <summary>只读：列表真实建出来的行数（= 有库存的旧变体种类数；折叠时 0）。</summary>
        public int OpenButtonsForTest { get { return _openButtons.Count; } }
        /// <summary>只读：展开层根节点（折叠时 null）。</summary>
        public Transform OverlayRootForTest { get { return _overlayRoot; } }

        /// <summary>从 Packs 页根找入口组件（没有 = 旧库存为零或非生产页）。</summary>
        public static ShopLegacyInventoryEntry Find(Transform pageRoot)
        {
            if (pageRoot == null) return null;
            var t = pageRoot.Find(RootName);
            return t != null ? t.GetComponent<ShopLegacyInventoryEntry>() : null;
        }

        /// <summary>🔶 自设计（⛔ 2026-12-27 起已从生产撤除）：原本在 Packs 页根挂入口。**现在生产门控恒关 ⇒ 无论旧库存多少都直接返回 null、零节点、零日志**。
        /// 保留方法体只作存档兼容代码/历史参考；⛔ 生产路径（`ShopTabPage.Setup`）已无调用点。</summary>
        public static ShopLegacyInventoryEntry Attach(MainMenuSubmenuWindow win, Transform pageRoot, Action<string> onOpen)
        {
            if (!ProductionMountEnabled) return null;   // 🔴 2026-12-27 用户裁定：自设计可见入口已撤除 ⇒ 生产恒不挂载（一个节点都不建；旧库存原样保留）
            if (win == null || pageRoot == null) return null;
            var old = pageRoot.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);   // 同一次 Setup 的重入保护（正常 Setup 已先清空子件）
            List<OwnedLegacyPack> owned = ReadOwnedPacks();
            if (owned == null || owned.Count == 0) return null;                     // ★ 零旧库存：零节点、零版面变化

            var go = new GameObject(RootName, typeof(RectTransform));
            go.transform.SetParent(pageRoot, false);
            var e = go.AddComponent<ShopLegacyInventoryEntry>();
            e._win = win; e._pageRoot = pageRoot; e._onOpen = onOpen; e._expanded = false;
            try
            {
                e.BuildToggle(owned);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < owned.Count; i++) { if (i > 0) sb.Append(" · "); sb.Append(owned[i].ContainerId).Append(" ×").Append(owned[i].Owned); }
                Debug.Log("[Shop][LegacyInventory] 🔶 旧版已购卡包入口显示（非在售 · 本地离线）：" + owned.Count + " 种 / 共 " + e._shownTotal + " 包 → " + sb);
            }
            catch (Exception ex)
            {
                Debug.LogError("[Shop][LegacyInventory] 旧版已购卡包入口构建异常（旧库存原样保留，不影响货架）：" + ex.GetType().Name + "：" + ex.Message);
                UnityEngine.Object.DestroyImmediate(go);
                return null;
            }
            return e;
        }

        // ============================================================ 自设计几何

        /// <summary>折叠条矩形：两行货架下沿与滚动条滑块上沿之间的空带里居中；桌面高 46，带宽不足 58 时才缩成紧凑档（N-06 运行期校正后小屏带宽 251.4，不再触发）。</summary>
        public static PxRect ToggleRectNow()
        {
            var vp = ShopTabPage.FlexScrollView;
            float ch = ShopTabPage.FlexItemH * (SmallScreenUI.Enabled ? ShopTabPage.SmallFlexScale : 1f);
            float rowBottom = vp.y1 + ShopTabPage.FlexPadT + ch + ShopTabPage.FlexGapY + ch;   // 两行（生产恒 2 行；13 件）
            float bandBottom = ShopTabPage.SlidingArea.y1;                                     // 1051.32（滑块/轨道上沿）
            float avail = bandBottom - rowBottom;
            bool compact = avail < 58f;
            float h = compact ? Mathf.Clamp(avail - 2f, 20f, 24f) : ToggleHeightDesktop;
            float top = rowBottom + (avail - h) * 0.5f;
            float w = compact ? ToggleWidthCompact : ToggleWidthDesktop;
            float x = vp.x1 + ShopTabPage.FlexPadL;                                            // 生产=运行期校正 355.2（首列左沿，actual≈296）；仅旧夹具是 prefab 380.67
            return new PxRect(x, top, x + w, top + h);
        }

        /// <summary>展开面板总高（k 行）。</summary>
        public static float PanelHeightFor(int rows) { return PanelHeaderH + Mathf.Max(0, rows) * (RowH + RowGapY) - (rows > 0 ? RowGapY : 0f) + PanelPadBottom; }

        // ============================================================ 折叠条

        void BuildToggle(List<OwnedLegacyPack> owned)
        {
            _shownKinds = owned.Count; int total = 0; for (int i = 0; i < owned.Count; i++) total += owned[i].Owned; _shownTotal = total;
            var r = ToggleRectNow();
            bool compact = r.H < 30f;
            float titleFs = compact ? 15f : 24f, hintFs = compact ? 13f : 21f;
            float titleW = compact ? 172f : 214f;

            var bg = _win.Nine(transform, ShopTabPage.HandleSprite, r, ShopTabPage.HandleBorder, QToggleBg, ToggleTint, true, "Background");
            if (bg == null)
                Debug.LogWarning("[Shop][LegacyInventory] 折叠条底图 `" + ShopTabPage.HandleSprite + "` 没取到 ⇒ 入口仍可点但无底图（旧库存不受影响）");

            string title = TitleText;
            var titleR = new PxRect(r.x1 + 22f, r.y1, r.x1 + 22f + titleW, r.y1 + r.H);
            _toggleTitle = _win.Text(transform, title, titleR.x1, titleR.x2, titleR.y1, titleR.y2, 5, TitleColor, ToggleTitleNodeName, titleFs,
                                     wrapPx: titleR.W, autoMinPx: compact ? 11f : 15f, autoMaxPx: titleFs, autoBasePx: titleFs + 2f, face: TmpFont.Face.LatinCardBody);
            if (_toggleTitle != null)
            {
                _toggleTitle.SetWrapping(false);
                _toggleTitle.SetRenderQueue(QToggleTitle);
                MenuDraw.AlignLeft(_toggleTitle, titleR);
            }
            else Debug.LogWarning("[Shop][LegacyInventory] 折叠条标题没建出来（不影响命中/库存）");

            string hint = ToggleHintText(_shownKinds, total, false);
            var hintR = new PxRect(titleR.x2 + 6f, r.y1, r.x2 - 20f, r.y1 + r.H);
            _toggleHint = _win.Text(transform, hint, hintR.x1, hintR.x2, hintR.y1, hintR.y2, 5, HintColor, ToggleHintNodeName, hintFs,
                                    wrapPx: hintR.W, autoMinPx: compact ? 9f : 13f, autoMaxPx: hintFs, autoBasePx: hintFs + 1f, face: TmpFont.Face.LatinCardBody);
            if (_toggleHint != null)
            {
                _toggleHint.SetWrapping(false);
                _toggleHint.SetRenderQueue(QToggleHint);
                MenuDraw.AlignRight(_toggleHint, hintR);
            }
            else Debug.LogWarning("[Shop][LegacyInventory] 折叠条摘要没建出来（不影响命中/库存）");
            _hintShown = hint;

            var hit = MenuDraw.Hit(transform, ToggleNodeName, r, QToggleHit, () => ToggleExpanded());
            _toggleButton = hit != null ? hit.GetComponent<WindowButton>() : null;
            if (_toggleButton == null)
                Debug.LogError("[Shop][LegacyInventory] 折叠条命中件没建出来 ⇒ 旧版已购卡包入口真鼠标点不动（旧库存仍在，不丢）");
            else _toggleButton.Interactable = true;
        }

        void RefreshToggleText(List<OwnedLegacyPack> owned, bool expanded)
        {
            if (owned != null)
            {
                _shownKinds = owned.Count; int total = 0; for (int i = 0; i < owned.Count; i++) total += owned[i].Owned; _shownTotal = total;
            }
            _hintShown = ToggleHintText(_shownKinds, _shownTotal, expanded);
            if (_toggleHint != null) _toggleHint.SetText(_hintShown);
        }

        // ============================================================ 展开 / 收起 / 自检入口

        /// <summary>折叠条点击：展开或收起（每次读最新库存；库存归零则整条隐藏）。</summary>
        public void ToggleExpanded()
        {
            if (_expanded) { Collapse(); return; }
            var owned = ReadOwnedPacks();
            if (owned.Count == 0)
            {
                ClearOverlay(); RefreshToggleText(owned, false);
                gameObject.SetActive(false);
                Debug.Log("[Shop][LegacyInventory] 旧 7 变体库存已全为 0 ⇒ 入口隐藏（节点不再显示）");
                return;
            }
            _expanded = true;
            RefreshToggleText(owned, true);   // 先把最新 种类/总数 写进 _shownKinds/_shownTotal 与折叠条提示，面板标题摘要才用同一份读数
            Debug.Log("[Shop][LegacyInventory] 🔶 折叠条 ⇒ 展开面板（" + owned.Count + " 种 / 共 " + _shownTotal + " 包）");   // 真机取证：真鼠标命中 ToggleExpanded 时落一行（每次切换一行，不刷屏）
            try { BuildOverlay(owned); }
            catch (Exception ex)
            {
                Debug.LogError("[Shop][LegacyInventory] 展开旧版已购卡包面板异常：" + ex.GetType().Name + "：" + ex.Message);
                ClearOverlay(); _expanded = false; RefreshToggleText(owned, false);
            }
        }

        /// <summary>收起列表（折叠条保留）。</summary>
        public void Collapse()
        {
            if (!_expanded) return;
            _expanded = false;
            ClearOverlay();
            RefreshToggleText(null, false);
            Debug.Log("[Shop][LegacyInventory] 🔶 折叠条/面板外 ⇒ 收起面板（旧库存原样保留）");   // 真机取证：收起路径同样落一行
        }

        /// <summary>自检/诊断辅助：直接展开（已展开则不动）。</summary>
        public void Expand() { if (!_expanded) ToggleExpanded(); }

        void ClearOverlay()
        {
            _openButtons.Clear(); _rowNodes.Clear(); _shownIds.Clear();
            if (_overlayRoot != null)
            {
                var go = _overlayRoot.gameObject;
                _overlayRoot = null;
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        void RequestOpen(string containerId, int ownedBefore)
        {
            Debug.Log("[Shop][LegacyInventory] 点击旧版已购卡包「" + containerId + "」（当前库存 " + ownedBefore + "）→ 既有严格已拥有容器开包链");
            if (_onOpen != null) _onOpen(containerId);
        }

        // ============================================================ 展开面板（自设计）

        void BuildOverlay(List<OwnedLegacyPack> owned)
        {
            if (_overlayRoot != null) { var old = _overlayRoot.gameObject; _overlayRoot = null; if (old != null) UnityEngine.Object.DestroyImmediate(old); }
            _openButtons.Clear(); _rowNodes.Clear(); _shownIds.Clear();
            if (_win == null || owned == null || owned.Count == 0) return;

            var toggle = ToggleRectNow();
            var vp = ShopTabPage.FlexScrollView;
            float x1 = toggle.x1, x2 = x1 + PanelWidth;
            float h = PanelHeightFor(owned.Count);
            float y2 = toggle.y1 - PanelGapAboveToggle;
            float y1 = y2 - h;
            if (y1 < vp.y1 + 4f) y1 = vp.y1 + 4f;   // 7 行实测 ~526 起，远高于此；仅防极端缩放下越顶
            var panel = new PxRect(x1, y1, x2, y2);

            var rootGo = new GameObject(OverlayNodeName, typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            _overlayRoot = rootGo.transform;

            // ① 压暗层 + 吃点击（点面板外 = 收起；挡住背后官方货架命中）
            _win.Rect(_overlayRoot, null, vp, BackdropNodeName, QBackdrop, BackdropTint);
            var bh = MenuDraw.Hit(_overlayRoot, BackdropHitNodeName, vp, QBackdropHit, () => Collapse());
            var bwb = bh != null ? bh.GetComponent<WindowButton>() : null;
            if (bwb != null) bwb.Interactable = true;

            // ② 面板底（暗暖色圆角九宫格，原版 GenericRoundedSquare 着色；非官方货架卡外观）
            var pbg = _win.Nine(_overlayRoot, ShopTabPage.HandleSprite, panel, ShopTabPage.HandleBorder, QPanelBg, PanelTint, true, PanelBgNodeName);
            if (pbg == null) Debug.LogWarning("[Shop][LegacyInventory] 面板底图 `" + ShopTabPage.HandleSprite + "` 没取到 ⇒ 面板无底图（仍可操作）");

            // ③ 头：标题 / 自设计声明 / 汇总
            float tx1 = panel.x1 + 24f, tx2 = panel.x2 - 24f;
            var titleR = new PxRect(tx1, panel.y1 + 8f, tx1 + 340f, panel.y1 + 46f);
            var tl = _win.Text(_overlayRoot, TitleText, titleR.x1, titleR.x2, titleR.y1, titleR.y2, 5, TitleColor, PanelTitleNodeName, 30f,
                               wrapPx: titleR.W, autoMinPx: 18f, autoMaxPx: 30f, autoBasePx: 32f, face: TmpFont.Face.LatinCardBody);
            if (tl != null) { tl.SetWrapping(false); tl.SetRenderQueue(QPanelTitle); MenuDraw.AlignLeft(tl, titleR); }
            var sumR = new PxRect(titleR.x2 + 8f, panel.y1 + 10f, tx2, panel.y1 + 44f);
            var sl = _win.Text(_overlayRoot, SummaryText(_shownKinds, _shownTotal), sumR.x1, sumR.x2, sumR.y1, sumR.y2, 5, HintColor, PanelSummaryNodeName, 22f,
                               wrapPx: sumR.W, autoMinPx: 13f, autoMaxPx: 22f, autoBasePx: 22f, face: TmpFont.Face.LatinCardBody);
            if (sl != null) { sl.SetWrapping(false); sl.SetRenderQueue(QPanelSummary); MenuDraw.AlignRight(sl, sumR); }
            var subR = new PxRect(tx1, panel.y1 + 45f, tx2, panel.y1 + 68f);
            var sub = _win.Text(_overlayRoot, SubtitleText, subR.x1, subR.x2, subR.y1, subR.y2, 5, SubtitleColor, PanelSubtitleNodeName, 16f,
                                wrapPx: subR.W, autoMinPx: 11f, autoMaxPx: 16f, autoBasePx: 16f, face: TmpFont.Face.LatinCardBody);
            if (sub != null) { sub.SetWrapping(false); sub.SetRenderQueue(QPanelSummary); MenuDraw.AlignLeft(sub, subR); }

            // ④ 每个有库存的旧变体一行（名字 + 数量 + 打开；整行可点，点击只走既有真实容器账本）
            float rowStart = panel.y1 + PanelHeaderH;
            for (int j = 0; j < owned.Count; j++)
            {
                var p = owned[j];
                float ry1 = rowStart + j * (RowH + RowGapY);
                var rr = new PxRect(panel.x1 + PanelRowPadX, ry1, panel.x2 - PanelRowPadX, ry1 + RowH);
                var rowGo = MainMenuSubmenuWindow.Node(_overlayRoot, RowNodePrefix + p.Ordinal, rr);
                _rowNodes[p.ContainerId] = rowGo;
                _shownIds.Add(p.ContainerId);

                var rbg = _win.Nine(rowGo, ShopTabPage.HandleSprite, rr, ShopTabPage.HandleBorder, QRowBg, RowTint, true, RowBgNodeName);
                if (rbg == null) Debug.LogWarning("[Shop][LegacyInventory] 旧版行 `" + p.ContainerId + "` 底图没取到（仍可点）");

                var nameR = new PxRect(rr.x1 + 18f, rr.y1, rr.x2 - 214f, rr.y2);
                var nl = _win.Text(rowGo, p.ShortName, nameR.x1, nameR.x2, nameR.y1, nameR.y2, 5, RowNameColor, RowNameNodeName, 26f,
                                   wrapPx: nameR.W, autoMinPx: 14f, autoMaxPx: 26f, autoBasePx: 28f, face: TmpFont.Face.LatinCardBody);
                if (nl != null) { nl.SetWrapping(false); nl.SetRenderQueue(QRowName); MenuDraw.AlignLeft(nl, nameR); }

                var countR = new PxRect(rr.x2 - RowActionW - 14f - 8f - RowCountW, rr.y1, rr.x2 - RowActionW - 14f - 8f, rr.y2);
                var cl = _win.Text(rowGo, "x" + p.Owned, countR.x1, countR.x2, countR.y1, countR.y2, 5, RowCountColor, RowCountNodeName, 24f,
                                   wrapPx: countR.W, autoMinPx: 14f, autoMaxPx: 24f, autoBasePx: 24f, face: TmpFont.Face.LatinCardBody);
                if (cl != null) { cl.SetWrapping(false); cl.SetRenderQueue(QRowCount); MenuDraw.AlignRight(cl, countR); }

                var actR = new PxRect(rr.x2 - 14f - RowActionW, rr.y1, rr.x2 - 14f, rr.y2);
                var abg = _win.Rect(rowGo, BoosterOfferCell.PriceButtonArt, actR, RowOpenVisualNodeName, QRowActionBg, ShopTabPage.PriceTint, true);
                if (abg == null) Debug.LogWarning("[Shop][LegacyInventory] 旧版行 `" + p.ContainerId + "` 打开钮底图 `" + BoosterOfferCell.PriceButtonArt + "` 没取到（仍可点）");
                var al = _win.Text(rowGo, OpenLabelText, actR.x1, actR.x2, actR.y1, actR.y2, 5, OpenLabelColor, RowOpenLabelNodeName, 24f,
                                   wrapPx: actR.W, autoMinPx: 14f, autoMaxPx: 24f, autoBasePx: 24f, face: TmpFont.Face.LatinCardBody);
                if (al != null) { al.SetWrapping(false); al.SetRenderQueue(QRowActionText); }

                string capturedId = p.ContainerId; int capturedOwned = p.Owned;
                var hit = MenuDraw.Hit(rowGo, RowOpenHitNodeName, rr, QRowHit, () => RequestOpen(capturedId, capturedOwned));
                var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
                if (wb != null) { wb.Interactable = true; _openButtons[p.ContainerId] = wb; }
                else Debug.LogError("[Shop][LegacyInventory] 旧版行 `" + p.ContainerId + "` 的打开命中件没建出来 ⇒ 这一行点不动（旧库存仍在，不丢）");
            }
        }
    }
}
