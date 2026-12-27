// ShopProbeMap.cs — 会话446 · C 域（商店 / 经济 / 库存 / 开包）复刻语义键注册表（只读量具，默认休眠）
//
// 定位：给通用底座 ShellRuntimeProbe（wf-runtime-trace/1）补「复刻商店的语义键 → 真实组件」映射。
//   · 本文件不采样、不写盘、不改任何产品状态；只调用既有 CardPresentation.RuntimeProbeRegistry（不改 ShellRuntimeProbe.cs）。
//   · 键是逻辑名（shop.*）；resolver 是「延迟解析器」——snapshot/watch 真要读这个键时才去当前场景树里找真实节点；
//     窗口/页面/格子是动态的：离屏格子没建、关窗后销毁、资产缺图时不建节点 → resolver 返回 null → 底座按 unresolved 记账，不编造。
//   · 只在 WF_RUNTIME_DIR 非空（= 通用底座启用）时注册；未设置环境变量 → 本文件零注册、零分配。
//   · 幂等：AfterSceneLoad 注册一次；SubsystemRegistration 复位标记（Editor 关域重载）。
//   · 只读：只做 Transform.Find / GetComponentsInChildren / 公开静态 getter（LastOpened / PageOf / openWindows）；不调 Show/Open/Close/Buy/Setup。
//
// 节点名来源（复刻产品只读；均逐行核对过，不靠记忆）：
//   ShopWindow.BuildShell/BuildBar/BuildTabButton（"Content Area/Tab Buttons/Buttons/ShopTabButton_<i>"）
//   ShopTabPage.Setup/BuildGrid/BuildCell/BuildOfferCell/BuildGoldCell/BuildVipStatus/BuildVipBlock/BuildScrollbarHorizontal
//   BoosterOfferCell.Build / GoldOfferCell.Build / BoosterInfoPopup.Build/BuildTexts/BuildGuaranteeBar/BuildButtons
//   BoosterPackOpenWindow.Build/BuildSlot（注意 Popup 的描述节点名是产品里的拼写 "Descripton"，这里照实匹配）
//   TopBar.BuildResourcesBar（HUD 只读 Parts.Counters；与 MainMenuProbeMap 的 d1.topbar.* 互不改写，本表另开 shop.hud.*）
//
// 明确不注册（实际结构不存在 / 不可由通用快照读，见设计文档缺口表）：
//   · WindowButton.Interactable / SoftDisabled / GrayedForTest / Hovered / Pressed：MonoBehaviour 自定义字段，底座 CaptureNode 不读；
//     价钮命中节点只证明「节点存在」。按钮可点/灰/硬禁状态由 ShopEconomyStateProbe 的 ui 段只读给出。
//   · CardView 卡面子树（2DCard 下的卡面文本/贴图）：只注册 2DCard 容器节点（active/存在）；牌面内容由 state probe 的 cards[] 给。
//   · ItemDrawer 画出来的 Catalog 抽屉子节点：节点名随抽屉族变化、未逐一核对 → 只注册 Cell 根/固定伴生节点；
//     `.art`/`.artplaceholder` 两条是「有 Art 且不走抽屉」「无 Art 占位」两支的候选，走抽屉时两者都 unresolved（缺口，不编造）。
//   · BoosterPackOpenWindow 的 3D 包体/粒子/动画曲线：VisualItem/PlayedFx 等由 state probe ui.open_window 给标量；本表不注册 Renderer。
//   · 商店红点/Toast/CardDetailPopup：本域未接或属别的域，不在本表。
using System;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>C 域商店/经济/库存/开包：RuntimeProbeRegistry 语义键（只读、延迟解析、异常安全、env 门控）。</summary>
    public static class ShopProbeMap
    {
        public const string ProbeName = "ShopProbeMap/1";
        public const string KeyPrefix = "shop.";
        const string EnvDir = "WF_RUNTIME_DIR";

        // 生产清单容量（Player；来源：ShopStorefrontManifest.ProductionEntries + ShopWindow.ButtonsNow 的末位隐藏母版）。
        // 🆕 会话451续/452（新口径）：生产只有 1 颗真页签「增强包」+ 1 隐藏母版 = 2 键；1 页面；13 个离线自设店增强包（内嵌开包模拟器配置价 0=免费体验开包，非经济系统）。
        //   注册时优先只读运行时实值（ButtonsNow().Length / ShopData.Pages.Length / ShopData.Offers(0).Length），取不到才回落以下常量。
        //   旧 Gold/Items样例/VIP样例 只在显式夹具模式挂载，其默认常量保留给夹具诊断用，生产不登记为预期键。
        public const int TabSlots = 2;               // 1 颗真实生产键「增强包」+ 1 颗隐藏母版（TabButtons.tabButtonPrefab）
        public const int PageSlots = 1;              // 仅 Packs(增强包) 生产页；Gold/Items样例/VIP样例已退出生产
        public const int PacksCellSlotsDefault = 13; // ShopOfflineModShelf.ExpectedOffers（旧 BoosterOfferShelf.ExpectedContainers=11 只在夹具）
        public const int GoldCellSlotsDefault = 5;   // 仅 Gold 显式夹具用（GoldOfferShelf.ExpectedTiers）
        public const int ItemsSampleSlotsDefault = 3;
        public const int VipSampleSlotsDefault = 1;

        static bool _installed;
        static int _n;
        static int _registeredCount;

        public static bool Installed { get { return _installed; } }
        public static int RegisteredCount { get { return _registeredCount; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _installed = false; _n = 0; _registeredCount = 0; }

        /// <summary>运行期自动注册：仅当 WF_RUNTIME_DIR 非空才登记；幂等；绝不影响启动。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            try
            {
                if (_installed) return;
                string dir = null;
                try { dir = Environment.GetEnvironmentVariable(EnvDir); } catch { }
                if (string.IsNullOrEmpty(dir)) return;
                RegisterAll();
            }
            catch { /* 探针注册绝不影响游戏启动 */ }
        }

        // ============================================================ 注册小工具（解析器异常 → null → unresolved，不抛进底座也不影响游戏）
        static void T(string key, Func<Component> resolver)
        {
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component>)(() =>
            {
                try { return resolver != null ? resolver() : null; } catch { return null; }
            }));
            _n++;
        }

        static void TM(string key, Func<Component[]> resolver)
        {
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component[]>)(() =>
            {
                try
                {
                    var a = resolver != null ? resolver() : null;
                    return a != null && a.Length > 0 ? a : null;
                }
                catch { return null; }
            }));
            _n++;
        }

        // ============================================================ 只读定位（每次解析都取当前场景活对象；不缓存 Unity 引用）
        static ShopWindow FindShop()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as ShopWindow;
                        if (w != null && w.gameObject != null && w.gameObject.activeInHierarchy) return w;
                    }
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as ShopWindow;
                        if (w != null && w.gameObject != null) return w;
                    }
                }
            }
            catch { }
            try
            {
                var arr = UObject.FindObjectsByType<ShopWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (arr != null && arr.Length > 0)
                {
                    ShopWindow fallback = null;
                    for (int i = arr.Length - 1; i >= 0; i--)
                    {
                        var w = arr[i];
                        if (w == null || w.gameObject == null) continue;
                        if (w.gameObject.activeInHierarchy) return w;
                        if (fallback == null) fallback = w;
                    }
                    if (fallback != null) return fallback;
                }
            }
            catch { }
            return null;
        }

        static Transform ShopT() { var w = FindShop(); return w != null ? w.transform : null; }

        static Transform PageT(int page)
        {
            var w = FindShop();
            if (w == null) return null;
            try { var pg = w.PageOf(page); return pg != null ? pg.transform : null; }
            catch { return null; }
        }

        static Transform Child(Transform root, string path)
        {
            if (root == null || string.IsNullOrEmpty(path)) return null;
            try { return root.Find(path); } catch { return null; }
        }

        static Transform Sub(Transform root, string path) { return Child(root, path); }

        static ImageQuad[] Slices(Transform nineRoot)
        {
            if (nineRoot == null) return null;
            try
            {
                var a = nineRoot.GetComponentsInChildren<ImageQuad>(true);
                return a != null && a.Length > 0 ? a : null;
            }
            catch { return null; }
        }

        static Transform InfoT()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as BoosterInfoPopup;
                        if (w != null && w.gameObject != null && w.gameObject.activeInHierarchy) return w.transform;
                    }
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as BoosterInfoPopup;
                        if (w != null && w.gameObject != null) return w.transform;
                    }
                }
            }
            catch { }
            try { var last = BoosterInfoPopup.LastOpened; return last != null ? last.transform : null; } catch { return null; }
        }

        static Transform OpenT()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as BoosterPackOpenWindow;
                        if (w != null && w.gameObject != null && w.gameObject.activeInHierarchy) return w.transform;
                    }
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        var w = l[i] as BoosterPackOpenWindow;
                        if (w != null && w.gameObject != null) return w.transform;
                    }
                }
            }
            catch { }
            try { var last = BoosterPackOpenWindow.LastOpened; return last != null ? last.transform : null; } catch { return null; }
        }

        // ---- 顶栏资源条（只读 TopBar.LastBuilt；HUD 未建 / 该币种被 ShouldShow 藏掉 → 该键 unresolved，属预期）
        static TopBar.Parts HudParts()
        {
            try { var p = TopBar.LastBuilt; if (p == null || p.Root == null) return null; return p; } catch { return null; }
        }

        static Transform HudRootT()
        {
            var p = HudParts();
            if (p == null) return null;
            try { return p.Root.Find("Resources Bar"); } catch { return null; }
        }

        static Transform HudQtyT(int currency)
        {
            var p = HudParts();
            if (p == null || p.Counters == null) return null;
            try
            {
                for (int i = 0; i < p.Counters.Count; i++)
                {
                    var c = p.Counters[i];
                    if (c != null && c.Spec != null && c.Spec.Currency == currency && c.Label != null) return c.Label.transform;
                }
            }
            catch { }
            return null;
        }

        static Transform HudIconT(int currency)
        {
            var q = HudQtyT(currency);
            if (q == null) return null;
            try
            {
                Transform pill = q.parent;          // Resource Bar Background（九宫根）
                Transform item = pill != null ? pill.parent : null;   // Resource Counter Item
                return item != null ? item.Find("Icon/Image") : null;
            }
            catch { return null; }
        }

        // 注册时只读产品计数（拿不到回落常量；只在探针启用时执行一次）
        static int OfferCount(int page, int fallback)
        {
            try { var a = ShopData.Offers(page); if (a != null && a.Length > 0) return a.Length; } catch { }
            return fallback;
        }

        static bool GoldPageMounted()
        {
            try
            {
                var pgs = ShopData.Pages;
                return pgs != null && pgs.Length > 1 && pgs[1].Builder == ShopCellBuilder.GoldInAppOfferCell;
            }
            catch { return false; }   // 会话451续：Player 生产清单不再挂 Gold（只有增强包）；Gold 仅显式夹具
        }

        /// <summary>🆕 会话451续：运行时实页签键数（生产 2 = 增强包 + 母版；夹具 5）；取不到回落 <see cref="TabSlots"/>。</summary>
        static int TabCountNow()
        {
            try { var b = ShopWindow.ButtonsNow(); if (b != null && b.Length > 0) return b.Length; } catch { }
            return TabSlots;
        }

        /// <summary>🆕 会话451续：运行时实页数（生产 1；夹具 4）；取不到回落 <see cref="PageSlots"/>。</summary>
        static int PageCountNow()
        {
            try { var p = ShopData.Pages; if (p != null && p.Length > 0) return p.Length; } catch { }
            return PageSlots;
        }

        // ============================================================ 注册全部语义键（幂等）
        /// <summary>登记本域全部键。可重复调用（第二次起直接返回上次计数）。返回本次/上次登记键数。</summary>
        public static int RegisterAll()
        {
            if (_installed) return _registeredCount;
            _installed = true;
            _n = 0;
            try
            {
                RegisterWindowAndTabs();
                RegisterPagesAndShelves();
                RegisterPacksCells();
                RegisterGoldCells();
                RegisterSamplesAndVip();
                RegisterInfoPopup();
                RegisterOpenWindow();
                RegisterHud();
            }
            catch { /* 单个子块失败不应拖垮其它键；已登记部分仍有效 */ }
            _registeredCount = _n;
            return _registeredCount;
        }

        // ------------------------------------------------------------ A. 窗壳 + 左栏页签（4 生产页签 + 1 隐藏母版）
        static void RegisterWindowAndTabs()
        {
            T("shop.window.root", () => (Component)ShopT());
            T("shop.window.background", () => (Component)Child(ShopT(), "Content Area/Background"));
            T("shop.window.tabbar", () => (Component)Child(ShopT(), "Content Area/Tab Buttons"));
            T("shop.window.tabs", () => (Component)Child(ShopT(), "Content Area/Tab Buttons/Buttons"));

            for (int i = 0; i < TabCountNow(); i++)
            {
                int idx = i;
                string rootPath = "Content Area/Tab Buttons/Buttons/ShopTabButton_" + idx;
                string k = "shop.tab[" + idx + "].";
                T(k + "root", () => (Component)Child(ShopT(), rootPath));
                TM(k + "highlight", () => Slices(Child(ShopT(), rootPath + "/Highlight")));   // 九宫格 → key, key#1..（仅选中那一颗 active）
                T(k + "icon", () => (Component)Child(ShopT(), rootPath + "/Icon"));
                T(k + "nametag", () => (Component)Child(ShopT(), rootPath + "/Text Background"));
                T(k + "label", () => (Component)Child(ShopT(), rootPath + "/Text"));
            }
        }

        // ------------------------------------------------------------ B. 四个页面的结构根（当前页 activeInHierarchy=true；其余页是隐藏的页对象）
        static void RegisterPagesAndShelves()
        {
            int pageCount = PageCountNow();
            for (int p = 0; p < pageCount; p++)
            {
                int pg = p;
                string k = "shop.page[" + pg + "].";
                T(k + "root", () => (Component)PageT(pg));
                T(k + "scroll", () => (Component)Child(PageT(pg), "Packs Scroll View"));
                T(k + "viewport", () => (Component)Child(PageT(pg), "Packs Scroll View/Viewport"));
                T(k + "content", () => (Component)Child(PageT(pg), "Packs Scroll View/Viewport/Content"));

                // 非 Flexible 页（生产页 2 Items 样例 / 页 3 VIP 样例）才有 header/TimeCounter；Flexible（Packs/Gold）不建 → 不注册
                if (pg == 2 || pg == 3)
                {
                    T(k + "header", () => (Component)Child(PageT(pg), "daily shop header"));
                    T(k + "timecounter", () => (Component)Child(PageT(pg), "daily shop header/TimeCounter"));
                    if (pg == 2) T(k + "timecounter.clock", () => (Component)Child(PageT(pg), "daily shop header/TimeCounter/Clock Icon/Icon"));
                    if (pg == 3) T(k + "timecounter.refreshtext", () => (Component)Child(PageT(pg), "daily shop header/TimeCounter/RefreshText"));
                    T(k + "timecounter.time", () => (Component)Child(PageT(pg), "daily shop header/TimeCounter/Time"));
                }
            }
            // Packs 页的横向滚动条：🆕 会话451续 生产增强包页（13 件溢出，uGUI AutoHide 运行时显示）整颗 active；旧夹具页仍出厂隐藏。
            T("shop.packs.scrollbar", () => (Component)Child(PageT(0), "Packs Scroll View/Scrollbar Horizontal"));
            T("shop.packs.scrollbar.handle", () => (Component)Child(PageT(0), "Packs Scroll View/Scrollbar Horizontal/Sliding Area/Handle"));
            T("shop.packs.scrollbar.arrow.left", () => (Component)Child(PageT(0), "Packs Scroll View/Scrollbar Horizontal/Arrow Left 1"));
            T("shop.packs.scrollbar.arrow.right", () => (Component)Child(PageT(0), "Packs Scroll View/Scrollbar Horizontal/Arrow Right 1"));
        }

        // ------------------------------------------------------------ C. Packs 真实卡包货架（BoosterOfferCell，原版 Booster Offer Container 版式）
        static void RegisterPacksCells()
        {
            int n = OfferCount(0, PacksCellSlotsDefault);
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                string k = "shop.packs.cell[" + idx + "].";
                string b = "Packs Scroll View/Viewport/Content/BoosterOfferContainer_" + idx;
                T(k + "root", () => (Component)Child(PageT(0), b));
                T(k + "wholehit", () => (Component)Child(PageT(0), b + "/raycast target"));                 // WindowButton 整卡命中（透明 quad 在子件 Hit）
                T(k + "bg", () => (Component)Child(PageT(0), b + "/background"));                           // 彩底（缺图不建）
                T(k + "fg", () => (Component)Child(PageT(0), b + "/foreground"));                           // 立绘（缺图不建）
                T(k + "namebg", () => (Component)Child(PageT(0), b + "/name-bg"));
                T(k + "name", () => (Component)Child(PageT(0), b + "/name-bg/name"));
                T(k + "type", () => (Component)Child(PageT(0), b + "/name-bg/type"));
                T(k + "available", () => (Component)Child(PageT(0), b + "/name-bg/Available Counter"));     // 仅 o.AvailableMax>0 才建；生产真实条 max=0 → 预期 unresolved
                T(k + "price.root", () => (Component)Child(PageT(0), b + "/name-bg/Price Display Button"));
                T(k + "price.btn", () => (Component)Child(PageT(0), b + "/name-bg/Price Display Button/Generic UI Button"));     // ImageQuad 40K_button：tint + grey（软禁灰材质）
                T(k + "price.hit", () => (Component)Child(PageT(0), b + "/name-bg/Price Display Button/Hit"));                  // 价钮 WindowButton 命中节点
                T(k + "price.icon", () => (Component)Child(PageT(0), b + "/name-bg/Price Display Button/Generic UI Button/Price Display/icon")); // 仅币种价且有小图时建
                T(k + "price.text", () => (Component)Child(PageT(0), b + "/name-bg/Price Display Button/Generic UI Button/Price Display/text"));
            }
        }

        // ------------------------------------------------------------ D. Gold 真页货架（GoldOfferCell，原版 InApp Shop Container 版式）
        static void RegisterGoldCells()
        {
            if (!GoldPageMounted()) return;
            int n = OfferCount(1, GoldCellSlotsDefault);
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                string k = "shop.gold.cell[" + idx + "].";
                string b = "Packs Scroll View/Viewport/Content/InAppShopContainer_" + idx;
                T(k + "root", () => (Component)Child(PageT(1), b));
                T(k + "wholehit", () => (Component)Child(PageT(1), b + "/raycast target"));
                T(k + "bg", () => (Component)Child(PageT(1), b + "/background"));              // 金包底图本地无导出 → GoldOfferCell 不建 ⇒ 预期 unresolved（缺口，非「没采」）
                T(k + "fg", () => (Component)Child(PageT(1), b + "/foreground"));              // 同上：金包立绘缺失不建
                T(k + "namebg", () => (Component)Child(PageT(1), b + "/name-bg"));
                T(k + "title", () => (Component)Child(PageT(1), b + "/name-bg/name"));         // 产品节点名是 name（官方 GoldTierN 标题）
                T(k + "subtitle", () => (Component)Child(PageT(1), b + "/name-bg/subtitle"));  // 官方派生类型词（Gold/金币）
                T(k + "price.root", () => (Component)Child(PageT(1), b + "/name-bg/Price Display Button"));
                T(k + "price.btn", () => (Component)Child(PageT(1), b + "/name-bg/Price Display Button/Generic UI Button"));
                T(k + "price.hit", () => (Component)Child(PageT(1), b + "/name-bg/Price Display Button/Hit"));
                T(k + "price.text", () => (Component)Child(PageT(1), b + "/name-bg/Price Display Button/Generic UI Button/Price Display/text"));
                // 真钱走 PriceDisplay.Setup(string) 文本重载 ⇒ 产品按原版不建 icon 节点；不注册 price.icon。
            }
        }

        // ------------------------------------------------------------ E. 离线样例 Catalog（Items / VIP）+ VIP 壳
        static void RegisterSamplesAndVip()
        {
            int pageCount = PageCountNow();
            if (pageCount <= 2) return;   // 🆕 会话451续：生产只 1 页（Packs），Items/VIP 样例不在生产，不登记空键
            for (int pi = 2; pi <= 3 && pi < pageCount; pi++)
            {
                int pg = pi;
                string pk = "shop.sample.page[" + pg + "].";
                T(pk + "root", () => (Component)PageT(pg));          // 与 shop.page[pg].root 同一对象；语义上标明「🔶 离线样例页」
                T(pk + "content", () => (Component)Child(PageT(pg), "Packs Scroll View/Viewport/Content"));
                T(pk + "emptywarn", () => (Component)Child(PageT(pg), "Empty Collection Warning"));   // 恒 SetActive(false)

                int n = pg == 2 ? OfferCount(2, ItemsSampleSlotsDefault) : OfferCount(3, VipSampleSlotsDefault);
                for (int i = 0; i < n; i++)
                {
                    int idx = i;
                    string k = pk + "cell[" + idx + "].";
                    string b = "Packs Scroll View/Viewport/Content/CatalogItemShopContainer_" + idx;
                    T(k + "root", () => (Component)Child(PageT(pg), b));
                    T(k + "bg", () => (Component)Child(PageT(pg), b + "/background"));
                    T(k + "art", () => (Component)Child(PageT(pg), b + "/Art"));                               // 仅「HasArt=false 且有 Art」支；走抽屉时不存在
                    T(k + "artplaceholder", () => (Component)Child(PageT(pg), b + "/ArtPlaceholder"));         // 仅无 Art 占位支
                    T(k + "placeholder.name", () => (Component)Child(PageT(pg), b + "/PlaceholderName"));
                    T(k + "name", () => (Component)Child(PageT(pg), b + "/Name"));
                    T(k + "type", () => (Component)Child(PageT(pg), b + "/Type"));
                    T(k + "available", () => (Component)Child(PageT(pg), b + "/Available Counter"));           // 仅 o.AvailableMax>0
                    T(k + "count", () => (Component)Child(PageT(pg), b + "/Counter"));
                    T(k + "count.text", () => (Component)Child(PageT(pg), b + "/Text (TMP)"));                 // 产品节点名原样：Text (TMP)
                    T(k + "price.btn", () => (Component)Child(PageT(pg), b + "/Generic UI Button"));
                    T(k + "price.icon", () => (Component)Child(PageT(pg), b + "/Price Icon"));                 // 仅未拥有且币种有小图
                    T(k + "price.text", () => (Component)Child(PageT(pg), b + "/Button Text"));
                    T(k + "price.hit", () => (Component)Child(PageT(pg), b + "/Hit"));                         // WindowButton 在 Hit 自身；BuildCell 无整卡命中钮
                }
            }

            // VIP 壳（页 3，原版 Card Shop VIP Tab Variant 壳 + 🔶 离线样例货架）。IsVip=true 建 VIP Status、不建 No VIP；反之亦然。
            if (pageCount <= 3) return;   // 生产无 VIP 页
            string vh = "daily shop header/VIP Status";
            T("shop.vip.status", () => (Component)Child(PageT(3), vh));
            T("shop.vip.status.yes", () => (Component)Child(PageT(3), vh + "/Yes VIP"));
            T("shop.vip.status.icon", () => (Component)Child(PageT(3), vh + "/VIP Icon"));
            T("shop.vip.status.timer", () => (Component)Child(PageT(3), vh + "/VIP Timer"));
            T("shop.vip.status.timer.icon", () => (Component)Child(PageT(3), vh + "/VIP Timer/Icon/Icon"));
            T("shop.vip.status.timer.text", () => (Component)Child(PageT(3), vh + "/VIP Timer/Timer Text"));
            string vb = "Packs Scroll View/No VIP";
            T("shop.vip.block", () => (Component)Child(PageT(3), vb));
            T("shop.vip.block.input", () => (Component)Child(PageT(3), vb + "/Block Input"));
            T("shop.vip.block.inputhit", () => (Component)Child(PageT(3), vb + "/BlockInputHit"));
            T("shop.vip.block.shadow", () => (Component)Child(PageT(3), vb + "/Shadow drop"));          // 九宫根（GameObject；子块 ImageQuad 不逐块注册）
            T("shop.vip.block.text", () => (Component)Child(PageT(3), vb + "/No VIP"));               // 父节点名 No VIP 下的 Label 孩子也叫 No VIP
            T("shop.vip.block.tipicon", () => (Component)Child(PageT(3), vb + "/tooltip trigger"));
            T("shop.vip.block.tiphit", () => (Component)Child(PageT(3), vb + "/Hit"));
        }

        // ------------------------------------------------------------ F. BoosterInfoPopup（真实条卡包详情；也是旧 fixture 的详情窗）
        static void RegisterInfoPopup()
        {
            T("shop.info.root", () => (Component)InfoT());
            T("shop.info.shade", () => (Component)Child(InfoT(), "Menu Dark Background/Image"));
            T("shop.info.closehit", () => (Component)Child(InfoT(), "Menu Dark Background/CloseHit"));
            T("shop.info.window", () => (Component)Child(InfoT(), "window"));
            TM("shop.info.window.bg", () => Slices(Child(InfoT(), "window/Generic Window Red Background Big")));
            string w = "window/";
            T("shop.info.close", () => (Component)Child(InfoT(), w + "Generic Close Button Orange"));
            T("shop.info.close.face", () => (Component)Child(InfoT(), w + "Generic Close Button Orange/Background"));
            T("shop.info.close.icon", () => (Component)Child(InfoT(), w + "Generic Close Button Orange/Icon"));
            T("shop.info.close.hit", () => (Component)Child(InfoT(), w + "Generic Close Button Orange/Hit"));

            T("shop.info.art", () => (Component)Child(InfoT(), w + "Artwork"));
            T("shop.info.art.bg", () => (Component)Child(InfoT(), w + "Artwork/background/Image"));    // Blink 绑在这颗 quad 的 tint 上
            T("shop.info.art.fg", () => (Component)Child(InfoT(), w + "Artwork/foreground/Image"));    // 仅 realOffer 且 Art 取到图才建

            string tx = w + "Text/";
            T("shop.info.text.title", () => (Component)Child(InfoT(), tx + "Title"));
            T("shop.info.text.category", () => (Component)Child(InfoT(), tx + "Category"));
            T("shop.info.text.desc", () => (Component)Child(InfoT(), tx + "Descripton"));              // 产品拼写如此（少一个 i），照实匹配
            T("shop.info.text.cratecounter", () => (Component)Child(InfoT(), tx + "CrateCounter"));

            string g = tx + "Booster pack guarantee Slider/";
            T("shop.info.guarantee.root", () => (Component)Child(InfoT(), g.TrimEnd('/')));
            TM("shop.info.guarantee.bg", () => Slices(Child(InfoT(), g + "Background/Image")));
            T("shop.info.guarantee.fill.area", () => (Component)Child(InfoT(), g + "Fill Area"));
            T("shop.info.guarantee.fill", () => (Component)Child(InfoT(), g + "Fill Area/Fill"));      // Transform：宽度 = SliderFillW（0% 时宽的 rect 为 0）
            TM("shop.info.guarantee.fill.image", () => Slices(Child(InfoT(), g + "Fill Area/Fill/Image")));   // 仅填充宽 >0.01 才建 → 0/30 预期 unresolved
            T("shop.info.guarantee.end", () => (Component)Child(InfoT(), g + "Fill Area/Fill/end/Image"));
            T("shop.info.guarantee.counter", () => (Component)Child(InfoT(), g + "counter"));
            TM("shop.info.guarantee.outline", () => Slices(Child(InfoT(), g + "Outline/Image")));
            T("shop.info.guarantee.tooltip.root", () => (Component)Child(InfoT(), g + "Tooltip"));
            T("shop.info.guarantee.tooltip.icon", () => (Component)Child(InfoT(), g + "Tooltip/Image"));
            T("shop.info.guarantee.tooltip.hit", () => (Component)Child(InfoT(), g + "Tooltip/Hit"));

            string br = tx + "Purchase buttons/";
            T("shop.info.buyrow", () => (Component)Child(InfoT(), (tx + "Purchase buttons")));
            T("shop.info.price.root", () => (Component)Child(InfoT(), br + "Price Display"));
            T("shop.info.price.btn", () => (Component)Child(InfoT(), br + "Price Display/Generic UI Button/Image"));
            T("shop.info.price.text", () => (Component)Child(InfoT(), br + "Price Display/Generic UI Button/Button Text"));
            T("shop.info.price.hit", () => (Component)Child(InfoT(), br + "Price Display/Hit"));
            string ws = br + "WebShop Button/";
            T("shop.info.webshop.root", () => (Component)Child(InfoT(), br + "WebShop Button"));
            TM("shop.info.webshop.glow", () => Slices(Child(InfoT(), ws + "Highlight/Image")));
            T("shop.info.webshop.bg", () => (Component)Child(InfoT(), ws + "Button Image/Image"));
            T("shop.info.webshop.icon", () => (Component)Child(InfoT(), ws + "Icon/Image"));
            T("shop.info.webshop.text", () => (Component)Child(InfoT(), ws + "Button Text"));
            T("shop.info.webshop.hit", () => (Component)Child(InfoT(), ws + "Hit"));
        }

        // ------------------------------------------------------------ G. BoosterPackOpenWindow（开包五槽 / 翻牌容器 / 提示与关闭）
        static void RegisterOpenWindow()
        {
            T("shop.open.root", () => (Component)OpenT());
            T("shop.open.bg", () => (Component)Child(OpenT(), "Booster pack Background"));
            T("shop.open.anchor", () => (Component)Child(OpenT(), "Booster Animation Parent"));
            T("shop.open.cards", () => (Component)Child(OpenT(), "Booster Animation Parent/Cards"));
            T("shop.open.discover.root", () => (Component)Child(OpenT(), "Tap to discover"));
            T("shop.open.discover.text", () => (Component)Child(OpenT(), "Tap to discover/Text"));
            T("shop.open.close.root", () => (Component)Child(OpenT(), "Tap to close"));
            T("shop.open.close.text", () => (Component)Child(OpenT(), "Tap to close/Text"));            // Blink 绑在这颗 Label
            T("shop.open.close.collider", () => (Component)Child(OpenT(), "Tap to close/Collider"));

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                string k = "shop.open.slot[" + idx + "].";
                string s = "Booster Animation Parent/Cards/CardInBoosterPack UI " + (idx + 1);
                string c = s + "/Content";
                T(k + "root", () => (Component)Child(OpenT(), s));
                T(k + "content", () => (Component)Child(OpenT(), c));
                T(k + "back.container", () => (Component)Child(OpenT(), c + "/Cardback Container"));
                T(k + "back.sdf", () => (Component)Child(OpenT(), c + "/Cardback Container/Cardback Shadow SDF"));
                T(k + "back.cardback", () => (Component)Child(OpenT(), c + "/Cardback Container/Cardback"));
                T(k + "face", () => (Component)Child(OpenT(), c + "/2DCard"));                         // 仅容器节点（GameObject）；卡面子树见文档缺口
                T(k + "up", () => (Component)Child(OpenT(), c + "/Card Ready for level up"));         // 默认 SetActive(false)
                T(k + "new", () => (Component)Child(OpenT(), c + "/New Card Badge"));                 // 默认 SetActive(false)
                T(k + "ban", () => (Component)Child(OpenT(), c + "/Ban Icon"));                       // 默认 SetActive(false)
                T(k + "hit", () => (Component)Child(OpenT(), s + "/Hit"));                            // 槽位 WindowButton 命中（卡片已开后可点开卡详）
            }
        }

        // ------------------------------------------------------------ H. 顶栏资源计数（可选 shop.hud.*；只读 TopBar.LastBuilt）
        static void RegisterHud()
        {
            T("shop.hud.root", () => (Component)HudRootT());
            AddHud("gold", MainMenuRuntime.CurGold);
            AddHud("crystals", MainMenuRuntime.CurCrystals);
            AddHud("blackStones", MainMenuRuntime.CurBlackStones);
            AddHud("gachaTickets", MainMenuRuntime.CurGachaTickets);
            AddHud("raidMedals", MainMenuRuntime.CurRaidMedals);
            AddHud("campaignPoints", MainMenuRuntime.CurCampaignPoints);
            AddHud("energy", MainMenuRuntime.CurEnergy);
        }

        static void AddHud(string name, int currency)
        {
            string k = "shop.hud.currency." + name + ".";
            T(k + "qty", () => (Component)HudQtyT(currency));     // Label（原文含 /max 后缀，如 2000/2000）
            T(k + "icon", () => (Component)HudIconT(currency));   // ImageQuad（Icon/Image）；该币种被隐藏或无图标 → unresolved
        }
    }
}
