// CollectionProbeMap.cs — 会话446 · B 域（收藏 / 卡牌详情 / 卡组编辑 / 奖励养成）复刻语义键注册表（只读量具，默认休眠）
//
// 定位：给通用底座 ShellRuntimeProbe（wf-runtime-trace/1）补「复刻 B 域语义键 → 真实组件」映射。
//   · 本文件不采样、不写盘、不改任何产品状态；只往既有 CardPresentation.RuntimeProbeRegistry 登记 resolver（不改 ShellRuntimeProbe.cs）。
//   · resolver 是「延迟解析」：snapshot/watch 真要读这个键时才去当前场景树/当前窗口实例取真实组件；窗口没开/页未建/池槽为空 ⇒ 返回 null，
//     底座按 unresolved 记账（不猜、不造）。
//   · 门控：仅 WF_RUNTIME_DIR 非空（通用底座启用）时注册；未设环境变量 ⇒ 零注册、零分配。
//   · 幂等：AfterSceneLoad 注册一次；SubsystemRegistration 复位标记（Editor 关域重载）。
//   · 只读边界：只用 Transform.Find/枚举子件、公开 getter/字段、以及三个纯读私有容器（DeckRuntime._fltCellQuads/_fltCellLabels/_curveFill/_curveLabel）。
//     ⛔ 不调用会建页/建状态的方法：CollectionWindow.PageRoot(p) 会 SetupOnce() 懒建页 ⇒ 这里改走公开的 tabHolder 子件按名找；
//        不调用 UiScroll*/UiAdd*/Apply*/Claim*/Collect*/Save*/Open*/Show* 等任何驱动/写入方法。
//
// 节点名来源（逐条对过复刻产品源码；会话446）：
//   CollectionWindow.cs：BuildShell("Content Area/Tab Buttons/Buttons/CollectionTabButton_<0..3>")；tabHolder 下页节点
//     "Select Deck Tab"/"CardsTab"/"Cardback Tab"/"Alternate Art Tab"；Cards 页 "Header Filters"、"Scroll View/Viewport/Content i"（CardView 名 "CollectionCard_i"）、
//     "Counter i/Text (TMP)"、"Ban Icon i"、"Card Filters/{Shadow,Panel,Scroll View/Viewport,Name Filter/Input Text}"；
//     Cosmetics "Scroll View/Viewport/CollectionCosmetic_i"；Styles "Scroll View/Viewport"、"ArrowHit Left/Right"、"Art Style Logo"；
//     Decks "CollectionDeck_i"；万能卡 "WIldcard Display/Counters/{Common,Rare,Epic,Legendary}/{Icon,Counter}"。
//   CardDetailPopup.cs：根下 "Menu Dark Background"、"Card Display/CardUI[ (i)]/CardHit i"、"LowerSection/FlavourTextBG/LoreText"、
//     "Card Options Panel/Panel/{Crafting Panel,Upgrade Panel,Alternate Art Panel}"、"Card Counter"；Alt 箭头 "ArrowHit Left/Right"。
//   DeckRuntime.cs：Root 直接子/孙件按 key 命名："tab_0..2"、"tab_hi0..2"、"tab_tx0..2"、"tab_ic0..2"、"hdr_back(_t)"、
//     "hdr_fltbtn"/"hdr_fltlbl"、"hdr_clear(_t)"、"name_t/name_h/name_box"、"pool_<vi>"/"poolcnt_<vi>"、"flt_drawer/flt_bg/flt_input_t/flt_input_i"、
//     "curve_bg"、"_curveFill[c]"、"curve_l/c curve_n"、"typecnt_troops/strat"、"foot_done(_t)/foot_hl/foot_cnt"、
//     "row_<0..11>"/"row_n<i>"/"row_c<i>"/"row_cnt<i>"/"row_x<i>"。
//   RewardsWindow.cs + MissionsTab/ForgeTab/CampaignTab/DailyStreakTab：BuildShell("RewardsTabButton_<0..4>")；tabHolder 下
//     "Missions Tab"/"Forge Tab"/"Campaign Tab"/"Daily Streak Tab"；任务 "Daily Mission Container (i)"、"Daily Login Container"、
//     "Daily Skulls Mission Container"、"Weekly Mission Holder/Weekly Mission"、按钮 "Generic UI Button"(+"… Text")；锻造 "Rewards Content/ForgeCell_<i>"、
//     "ForgeArmyItem_<i>"、单元格内 "RewardTransform"/"Collect Highlight Effect"/"LevelBg"/"LevelLabel"/"Progress Bars/{ProgressionBG,ProgressionBar,BarEnd}"/"PointsLabel"/"Generic UI Button"/"ClaimHit"；
//     战役 "Campaign Track/…/Content/CampaignNode_<i>"、"CampaignArmyItem_<i>"、"Premium Panel"。
//
// 明确不注册（产品里不存在 / 不是本域节点 / 底座读不到，详见设计文档 §缺口）：
//   · 卡组编辑器的 Import/Export/默认卡组按钮、混战主副卡池 tabs/副栏卡格：D4 DeckRuntime 里没有这些节点（D35 已删 info_share/info_import；默认卡组在活动窗 PlayEvent.SetDefaultDeck）。
//   · CardView 内部卡面文本/贴图逐层、CostCurve 九宫每一片：只注册到格根/曲线行根；逐层观感由 D2 卡面线或后续增强读。
//   · WindowButton.Interactable 等自定义字段底座不读 → 由 CollectionRuntimeProbeState 的领域状态补齐（只读字段）。
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>B 域：RuntimeProbeRegistry 语义键（只读、延迟解析、异常安全、env 门控）。</summary>
    public static class CollectionProbeMap
    {
        public const string ProbeName = "CollectionProbeMap/1";
        public const int CollectionTabSlots = 4;      // Decks / Cards / Cosmetics / Styles（CollectionWindow.Buttons）
        public const int CollectionFirstPoolCells = 24; // 桌面首屏池闭式 PoolCellCount(...)=24（CollectionWindow.CardsCells 运行时取实际）
        public const int CosmoCellSlots = 12;         // 卡背页当前视口内最多采样槽（桌面实测 12 左右；运行时按 CosmosCells 实际）
        public const int StyleCellSlots = 6;          // 异画页当前视口内（本地 7 张，实测 6 格）
        public const int CollectionDeckCellSlots = 6;
        public const int CardDetailSlots = 5;         // 原版 1 主 + 4 相关（CardFan.OriginalSlots）
        public const int DeckPoolSlots = 24;          // DeckRuntime 池 24 槽
        public const int DeckRowSlots = 12;           // DeckRuntime.RowVisible
        public const int DeckCurveRows = 9;           // 费用 0..8+
        public const int RewardTabSlots = 5;          // 4 可见（含自建 DailyStreak）+ 1 隐藏母版
        public const int DailyTaskSlots = 3;
        public const int ForgeCellSlots = 50;         // ForgeData.MaxLevel
        public const int ForgeArmySlots = 13;
        public const int CampaignNodeSlots = 47;      // UM 真表 47 节点
        public const int CampaignArmySlots = 13;

        static bool _installed;
        static int _registeredCount;
        public static bool Installed { get { return _installed; } }
        public static int RegisteredCount { get { return _registeredCount; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _installed = false; _registeredCount = 0; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try { if (!string.IsNullOrEmpty(CollectionProbeIo.Env("WF_RUNTIME_DIR"))) EnsureRegistered(); } catch { }
        }

        /// <summary>幂等注册全部 B 域键（只在 WF_RUNTIME_DIR 非空时有效）。返回本次是否执行了注册。</summary>
        public static bool EnsureRegistered()
        {
            if (string.IsNullOrEmpty(CollectionProbeIo.Env("WF_RUNTIME_DIR"))) return false;
            if (_installed) return false;
            _installed = true;
            _registeredCount = 0;
            try
            {
                RegisterCollection();
                RegisterCardDetail();
                RegisterDeck();
                RegisterRewards();
            }
            catch { /* 注册失败绝不影响游戏；已注册的键仍然有效 */ }
            return true;
        }

        // ============================================================ 注册/解析小件
        static void Add(string key, Func<Component> resolver)
        {
            if (string.IsNullOrEmpty(key) || resolver == null) return;
            RuntimeProbeRegistry.RegisterTarget(key, (Func<Component>)(() =>
            {
                try { return resolver(); } catch { return null; }
            }));
            _registeredCount++;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            var q = new Queue<Transform>();
            q.Enqueue(root);
            int visited = 0;
            while (q.Count > 0 && visited < 30000)
            {
                Transform t = q.Dequeue();
                if (t == null) continue;
                visited++;
                if (t.gameObject.name == name) return t;
                int n = 0;
                try { n = t.childCount; } catch { n = 0; }
                for (int i = 0; i < n; i++)
                {
                    Transform c = null;
                    try { c = t.GetChild(i); } catch { }
                    if (c != null) q.Enqueue(c);
                }
            }
            return null;
        }

        static T Comp<T>(Transform t) where T : Component
        {
            if (t == null) return null;
            try { return t.GetComponent<T>(); } catch { return null; }
        }

        static T DeepComp<T>(Transform root, string name) where T : Component
        {
            return Comp<T>(FindDeep(root, name));
        }

        // ============================================================ 窗口实例（只读）
        static CollectionWindow ColWin()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm == null) return null;
                var w = wm.GetOpenWindow<CollectionWindow>();
                if (w == null || !w.gameObject.activeInHierarchy) return null;
                return w;
            }
            catch { return null; }
        }

        static CardDetailPopup DetailWin()
        {
            try
            {
                var wm = WindowsManager.Instance;
                CardDetailPopup d = wm != null ? wm.GetOpenWindow<CardDetailPopup>() : null;
                if (d != null && d.gameObject.activeInHierarchy) return d;
                var last = CardDetailPopup.LastOpened;
                if (last != null && last.gameObject.activeInHierarchy && last.IsOpen()) return last;
                return null;
            }
            catch { return null; }
        }

        static DeckRuntime DeckWin()
        {
            try
            {
                var d = DeckRuntime.Instance;
                if (d == null) return null;
                Transform r = d.Root;
                if (r == null || !r.gameObject.activeInHierarchy) return null;
                return d;
            }
            catch { return null; }
        }

        static RewardsWindow RewWin()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm == null) return null;
                var w = wm.GetOpenWindow<RewardsWindow>();
                if (w == null || !w.gameObject.activeInHierarchy) return null;
                return w;
            }
            catch { return null; }
        }

        static Transform ColPage(CollectionWindow w, string pageName)
        {
            if (w == null) return null;
            try
            {
                Transform holder = w.tabHolder;
                if (holder != null)
                {
                    Transform direct = holder.Find(pageName);
                    if (direct != null) return direct;
                }
                return FindDeep(w.transform, pageName);
            }
            catch { return null; }
        }

        // ============================================================ B-COL 收藏窗
        static void RegisterCollection()
        {
            // ---- 壳 / 页签（左栏四键；原版 CollectionTabButton_<i>）
            Add("b.col.root", () => { var w = ColWin(); return w != null ? w.transform : null; });
            Add("b.col.content", () => { var w = ColWin(); return w != null ? FindDeep(w.transform, "Content Area") : null; });
            string[] tabNames = { "decks", "cards", "cosmetics", "styles" };
            for (int i = 0; i < CollectionTabSlots; i++)
            {
                int idx = i; string nm = tabNames[i];
                Add("b.col.tab." + nm, () => { var w = ColWin(); return w != null ? FindDeep(w.transform, "CollectionTabButton_" + idx) : null; });
                Add("b.col.tab." + nm + ".highlight", () =>
                {
                    var w = ColWin(); if (w == null) return null;
                    Transform r = FindDeep(w.transform, "CollectionTabButton_" + idx);
                    return r != null ? r.GetComponentInChildren<ImageQuad>(true) : null; // "Highlight" 九宫根的首块
                });
                Add("b.col.tab." + nm + ".label", () => { var w = ColWin(); return w != null ? DeepComp<Label>(FindDeep(w.transform, "CollectionTabButton_" + idx), "Text") : null; });
                Add("b.col.tab." + nm + ".badge", () => { var w = ColWin(); return w != null ? DeepComp<ImageQuad>(FindDeep(w.transform, "CollectionTabButton_" + idx), "Badge Highlight") : null; });
                Add("b.col.tab." + nm + ".icon", () => { var w = ColWin(); return w != null ? DeepComp<ImageQuad>(FindDeep(w.transform, "CollectionTabButton_" + idx), "Icon") : null; });
            }

            // ---- 四页节点（tabHolder 子件；不调 PageRoot 以免触发懒建）
            Add("b.col.page.decks", () => ColPage(ColWin(), "Select Deck Tab"));
            Add("b.col.page.cards", () => ColPage(ColWin(), "CardsTab"));
            Add("b.col.page.cosmetics", () => ColPage(ColWin(), "Cardback Tab"));
            Add("b.col.page.styles", () => ColPage(ColWin(), "Alternate Art Tab"));

            // ---- 张牌页：滚动区/视口/参考卡/空提示
            Add("b.col.cards.scroll.holder", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? p.Find("Scroll View") : null; });
            Add("b.col.cards.viewport", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "Viewport") : null; });
            Add("b.col.cards.refpointer", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? p.Find("Reference Card Pointer") : null; });
            Add("b.col.cards.empty_warning", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "Empty Collection Warning") : null; });
            for (int i = 0; i < CollectionFirstPoolCells; i++)
            {
                int idx = i;
                Add("b.col.cards.cell[" + idx + "]", () =>
                {
                    var w = ColWin(); if (w == null || w.CardsCells == null || idx >= w.CardsCells.Count) return null;
                    return w.CardsCells[idx];
                });
            }

            // ---- 张牌页：页头筛选钮 / Clear filters / 抽屉 / 搜索框
            Add("b.col.cards.header.root", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "Header Filters") : null; });
            Add("b.col.cards.filter.toggle", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<ImageQuad>(p, "Filters Button") : null; });
            Add("b.col.cards.filter.toggle.label", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Label>(p, "Filters Label") : null; });
            Add("b.col.cards.filter.clear.label", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Label>(p, "Clear filters Text") : null; });
            Add("b.col.cards.filter.clear.hit", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "ClearFiltersHit") : null; });
            Add("b.col.cards.filter.drawer", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "Card Filters") : null; });
            Add("b.col.cards.filter.drawer.panel", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<ImageQuad>(FindDeep(p, "Card Filters"), "Panel") : null; });
            Add("b.col.cards.filter.viewport", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Transform>(FindDeep(p, "Card Filters"), "Viewport") : null; });
            Add("b.col.cards.filter.search.input", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Label>(FindDeep(p, "Card Filters"), "Input Text") : null; });
            Add("b.col.cards.filter.cell.owned", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Transform>(FindDeep(p, "Card Filters"), "Cell_owned") : null; });
            Add("b.col.cards.filter.cell.upgradable", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<Transform>(FindDeep(p, "Card Filters"), "Cell_upgradable") : null; });

            // ---- 张牌页：万能卡计数条（四档文本 + 阵营徽记）
            Add("b.col.cards.wildcard.root", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? FindDeep(p, "WIldcard Display") : null; });
            string[] rarities = { "common", "rare", "epic", "legendary" };
            string[] groups = { "Common", "Rare", "Epic", "Legendary" };
            for (int i = 0; i < 4; i++)
            {
                string r = rarities[i]; string g = groups[i];
                Add("b.col.cards.wildcard." + r, () =>
                {
                    var p = ColPage(ColWin(), "CardsTab"); if (p == null) return null;
                    Transform wc = FindDeep(p, "WIldcard Display"); if (wc == null) return null;
                    return DeepComp<Label>(FindDeep(wc, g), "Counter");
                });
            }
            Add("b.col.cards.wildcard.army_icon", () => { var p = ColPage(ColWin(), "CardsTab"); return p != null ? DeepComp<ImageQuad>(FindDeep(p, "WIldcard Display"), "Army Icon") : null; });

            // ---- 美容品页（卡背）：滚动/视口/抽屉/视口内格根（CollectionCosmetic_i）
            Add("b.col.cosmetics.scroll.holder", () => { var p = ColPage(ColWin(), "Cardback Tab"); return p != null ? p.Find("Scroll View") : null; });
            Add("b.col.cosmetics.viewport", () => { var p = ColPage(ColWin(), "Cardback Tab"); return p != null ? DeepComp<Transform>(p.Find("Scroll View"), "Viewport") : null; });
            Add("b.col.cosmetics.filter.drawer", () => { var p = ColPage(ColWin(), "Cardback Tab"); return p != null ? FindDeep(p, "Cosmetic FIlter") : null; });
            Add("b.col.cosmetics.filter.toggle", () => { var p = ColPage(ColWin(), "Cardback Tab"); return p != null ? DeepComp<ImageQuad>(p, "Filters Button") : null; });
            for (int i = 0; i < CosmoCellSlots; i++)
            {
                int idx = i;
                Add("b.col.cosmetics.cell[" + idx + "]", () =>
                {
                    var w = ColWin(); if (w == null || w.CosmoCells == null || idx >= w.CosmoCells.Count) return null;
                    return w.CosmoCells[idx];
                });
            }

            // ---- 风格页（异画）：箭头/Logo/滚动/抽屉/视口内格（CardView）
            Add("b.col.styles.arrow.left", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? FindDeep(p, "ArrowHit Left") : null; });
            Add("b.col.styles.arrow.right", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? FindDeep(p, "ArrowHit Right") : null; });
            Add("b.col.styles.logo", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? FindDeep(p, "Art Style Logo") : null; });
            Add("b.col.styles.scroll.holder", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? p.Find("Scroll View") : null; });
            Add("b.col.styles.viewport", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? DeepComp<Transform>(p.Find("Scroll View"), "Viewport") : null; });
            Add("b.col.styles.filter.toggle", () => { var p = ColPage(ColWin(), "Alternate Art Tab"); return p != null ? DeepComp<ImageQuad>(p, "Filters Button") : null; });
            for (int i = 0; i < StyleCellSlots; i++)
            {
                int idx = i;
                Add("b.col.styles.cell[" + idx + "]", () =>
                {
                    var w = ColWin(); if (w == null || w.StyleCells == null || idx >= w.StyleCells.Count) return null;
                    return w.StyleCells[idx];
                });
            }

            // ---- 卡组列表页：模式页根/卡组格（CollectionDeck_i）/纵向滚动 owner
            Add("b.col.decks.mode.page", () => { var w = ColWin(); return w != null ? w.DeckModePageRoot : null; });
            Add("b.col.decks.scroll.owner", () =>
            {
                var w = ColWin(); if (w == null || w.DeckScroll == null) return null;
                return w.DeckScroll.Owner != null ? w.DeckScroll.Owner.transform : null;
            });
            for (int i = 0; i < CollectionDeckCellSlots; i++)
            {
                int idx = i;
                Add("b.col.decks.cell[" + idx + "]", () =>
                {
                    var w = ColWin(); if (w == null || w.DeckCells == null || idx >= w.DeckCells.Count) return null;
                    return w.DeckCells[idx];
                });
            }
        }

        // ============================================================ B-CARD 卡片详情（菜单大图窗）
        static void RegisterCardDetail()
        {
            Add("b.card.detail.root", () => { var d = DetailWin(); return d != null ? d.transform : null; });
            Add("b.card.detail.shade", () => { var d = DetailWin(); return d != null ? DeepComp<ImageQuad>(d.transform, "Menu Dark Background") : null; });
            Add("b.card.detail.display", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "Card Display") : null; });
            Add("b.card.detail.options_panel", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "Card Options Panel") : null; });
            Add("b.card.detail.lore", () => { var d = DetailWin(); return d != null ? DeepComp<Label>(d.transform, "LoreText") : null; });
            Add("b.card.detail.voice_button", () => { var d = DetailWin(); return d != null ? FindDeep(d.transform, "Voice Over Button") : null; });
            Add("b.card.detail.text_button", () => { var d = DetailWin(); return d != null ? FindDeep(d.transform, "Show Card Text") : null; });
            Add("b.card.detail.counter", () => { var d = DetailWin(); return d != null ? d.Counter : null; });
            for (int i = 0; i < CardDetailSlots; i++)
            {
                int idx = i;
                Add("b.card.slot[" + idx + "]", () =>
                {
                    var d = DetailWin(); if (d == null) return null;
                    CardView v = d.SlotView(idx);
                    return v != null ? v.transform : null;
                });
                Add("b.card.slot[" + idx + "].hit", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "CardHit " + idx) : null; });
            }
            // 制作（创建副本）
            Add("b.card.craft.panel", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "Crafting Panel") : null; });
            Add("b.card.craft.button", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "CraftHit") : null; });
            Add("b.card.craft.label", () => { var d = DetailWin(); return d != null ? DeepComp<Label>(d.transform, "Craft Label") : null; });
            // 升级 / 降级
            Add("b.card.upgrade.panel", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "Upgrade Panel") : null; });
            Add("b.card.upgrade.button", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "UpgradeHit") : null; });
            Add("b.card.upgrade.label", () => { var d = DetailWin(); return d != null ? DeepComp<Label>(d.transform, "Upgrade Text") : null; });
            Add("b.card.downgrade.button", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "DowngradeHit") : null; });
            Add("b.card.upgrade.no_warning", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "No Upgrade Warning") : null; });
            // 异画面板 / 左右换画 / 当前风格标识（有 logo 贴图时是 ImageQuad，缺图回落 Label ⇒ 两档都尝试）
            Add("b.card.altart.panel", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "Alternate Art Panel") : null; });
            Add("b.card.altart.arrow.left", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "ArrowHit Left") : null; });
            Add("b.card.altart.arrow.right", () => { var d = DetailWin(); return d != null ? DeepComp<Transform>(d.transform, "ArrowHit Right") : null; });
            Add("b.card.altart.current_style", () =>
            {
                var d = DetailWin(); if (d == null) return null;
                Transform t = FindDeep(d.transform, "Current Style");
                if (t == null) return null;
                Component q = t.GetComponent<ImageQuad>();
                return q != null ? q : (Component)t.GetComponent<Label>();
            });
        }

        // ============================================================ B-DECK 卡组编辑（DeckRuntime）
        static Transform DN(DeckRuntime d, string name) { return d != null ? FindDeep(d.Root, name) : null; }

        static void RegisterDeck()
        {
            Add("b.deck.editor.root", () => { var d = DeckWin(); return d != null ? d.Root : null; });
            // ---- 三页签（Cards / Deck info / Cosmetics）
            string[] tabs = { "cards", "info", "cosmetics" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i; string nm = tabs[i];
                Add("b.deck.tab." + nm, () => Comp<ImageQuad>(DN(DeckWin(), "tab_" + idx)));
                Add("b.deck.tab." + nm + ".highlight", () => DN(DeckWin(), "tab_hi" + idx));
                Add("b.deck.tab." + nm + ".label", () => Comp<Label>(DN(DeckWin(), "tab_tx" + idx)));
                Add("b.deck.tab." + nm + ".icon", () => Comp<ImageQuad>(DN(DeckWin(), "tab_ic" + idx)));
            }
            // ---- 页头：Back / Filters / Clear filters
            Add("b.deck.header.back", () => Comp<ImageQuad>(DN(DeckWin(), "hdr_back")));
            Add("b.deck.header.back.label", () => Comp<Label>(DN(DeckWin(), "hdr_back_t")));
            Add("b.deck.header.filter_toggle", () => DN(DeckWin(), "hdr_fltbtn"));
            Add("b.deck.header.filter_toggle.label", () => Comp<Label>(DN(DeckWin(), "hdr_fltlbl")));
            Add("b.deck.header.clear_filters", () => Comp<ImageQuad>(DN(DeckWin(), "hdr_clear")));
            Add("b.deck.header.clear_filters.label", () => Comp<Label>(DN(DeckWin(), "hdr_clear_t")));
            // ---- 卡组名
            Add("b.deck.name.text", () => Comp<Label>(DN(DeckWin(), "name_t")));
            Add("b.deck.name.hint", () => Comp<Label>(DN(DeckWin(), "name_h")));
            Add("b.deck.name.box", () => DN(DeckWin(), "name_box"));
            // ---- 卡池格（pool_<vi> 是 CardView；poolcnt_<vi> 是「组内张数/拥有且上限」Label）
            for (int i = 0; i < DeckPoolSlots; i++)
            {
                int idx = i;
                Add("b.deck.pool.card[" + idx + "]", () => DN(DeckWin(), "pool_" + idx));
                Add("b.deck.pool.counter[" + idx + "]", () => Comp<Label>(DN(DeckWin(), "poolcnt_" + idx)));
            }
            // ---- 拖拽残影/预览（实际逐帧轨迹由 InteractionTraceProbe 读，这里给通用 watch 用）
            Add("b.deck.drag.ghost", () => { var d = DeckWin(); if (d == null) return null; GameObject g = d.UiCardGhostGo; return g != null ? g.transform : null; });
            Add("b.deck.drag.cosmetic_preview", () => { var d = DeckWin(); if (d == null) return null; GameObject g = d.UiCosmeticPreviewGo; return g != null ? g.transform : null; });
            // ---- 筛选抽屉 / 搜索框 / 固定筛选格（私有字典只读）
            Add("b.deck.filter.drawer", () => DN(DeckWin(), "flt_drawer"));
            Add("b.deck.filter.background", () => Comp<ImageQuad>(DN(DeckWin(), "flt_bg")));
            Add("b.deck.filter.search.icon", () => Comp<ImageQuad>(DN(DeckWin(), "flt_input_i")));
            Add("b.deck.filter.search.text", () => Comp<Label>(DN(DeckWin(), "flt_input_t")));
            Add("b.deck.filter.cell.owned", () => FilterQuad("$owned"));
            Add("b.deck.filter.cell.upgradable", () => FilterQuad("$upgradable"));
            Add("b.deck.filter.cell.owned.label", () => FilterLabel("$owned"));
            Add("b.deck.filter.cell.upgradable.label", () => FilterLabel("$upgradable"));
            // ---- 费用曲线（Deck info 页）：底 + 9 行 * (填充条, 费用文案, 张数)
            Add("b.deck.curve.bg", () => Comp<ImageQuad>(DN(DeckWin(), "curve_bg")));
            for (int c = 0; c < DeckCurveRows; c++)
            {
                int cc = c;
                Add("b.deck.curve.fill[" + cc + "]", () => CurveFill(cc));
                Add("b.deck.curve.cost_label[" + cc + "]", () => CurveLabel(cc * 2));
                Add("b.deck.curve.count_label[" + cc + "]", () => CurveLabel(cc * 2 + 1));
            }
            // ---- 类型计数 + 页脚 Done / 张数
            Add("b.deck.count.troops", () => Comp<Label>(DN(DeckWin(), "typecnt_troops")));
            Add("b.deck.count.stratagems", () => Comp<Label>(DN(DeckWin(), "typecnt_strat")));
            Add("b.deck.count.total", () => Comp<Label>(DN(DeckWin(), "foot_cnt")));
            Add("b.deck.done.button", () => Comp<ImageQuad>(DN(DeckWin(), "foot_done")));
            Add("b.deck.done.label", () => Comp<Label>(DN(DeckWin(), "foot_done_t")));
            Add("b.deck.done.highlight", () => DN(DeckWin(), "foot_hl"));
            // ---- 卡组栏 12 槽（主栏）：槽根/卡名/费用圆/费用数/份数
            for (int i = 0; i < DeckRowSlots; i++)
            {
                int idx = i;
                Add("b.deck.row[" + idx + "]", () => DN(DeckWin(), "row_" + idx));
                Add("b.deck.row[" + idx + "].name", () => Comp<Label>(DN(DeckWin(), "row_n" + idx)));
                Add("b.deck.row[" + idx + "].cost_icon", () => Comp<ImageQuad>(DN(DeckWin(), "row_c" + idx)));
                Add("b.deck.row[" + idx + "].cost_text", () => Comp<Label>(DN(DeckWin(), "row_cnt" + idx)));
                Add("b.deck.row[" + idx + "].copies", () => Comp<Label>(DN(DeckWin(), "row_x" + idx)));
            }
        }

        static Component FilterQuad(string key)
        {
            var d = DeckWin(); if (d == null) return null;
            try
            {
                var map = CollectionProbeReflect.GetField(d, "_fltCellQuads") as IDictionary;
                if (map == null || !map.Contains(key)) return null;
                return map[key] as ImageQuad;
            }
            catch { return null; }
        }

        static Component FilterLabel(string key)
        {
            var d = DeckWin(); if (d == null) return null;
            try
            {
                var map = CollectionProbeReflect.GetField(d, "_fltCellLabels") as IDictionary;
                if (map == null || !map.Contains(key)) return null;
                return map[key] as Label;
            }
            catch { return null; }
        }

        static Component CurveFill(int c)
        {
            var d = DeckWin(); if (d == null) return null;
            try
            {
                var l = CollectionProbeReflect.GetField(d, "_curveFill") as IList;
                if (l == null || c < 0 || c >= l.Count) return null;
                GameObject go = l[c] as GameObject;
                return go != null ? go.transform : null;
            }
            catch { return null; }
        }

        static Component CurveLabel(int slot)
        {
            var d = DeckWin(); if (d == null) return null;
            try
            {
                var l = CollectionProbeReflect.GetField(d, "_curveLabel") as IList;
                if (l == null || slot < 0 || slot >= l.Count) return null;
                return l[slot] as Label;
            }
            catch { return null; }
        }

        // ============================================================ B-REW 奖励 / 养成
        static Transform RewTabRoot(RewardsWindow w, int idx)
        {
            if (w == null) return null;
            return FindDeep(w.transform, "RewardsTabButton_" + idx);
        }

        static Transform RewTabPage(RewardsWindow w, string pageName)
        {
            if (w == null) return null;
            try
            {
                Transform holder = w.tabHolder;
                if (holder != null)
                {
                    Transform direct = holder.Find(pageName);
                    if (direct != null) return direct;
                }
                return FindDeep(w.transform, pageName);
            }
            catch { return null; }
        }

        static Transform ForgeTabRoot(RewardsWindow w) { return RewTabPage(w, "Forge Tab"); }
        static Transform CampaignTabRoot(RewardsWindow w) { return RewTabPage(w, "Campaign Tab"); }
        static Transform MissionsTabRoot(RewardsWindow w) { return RewTabPage(w, "Missions Tab"); }
        static Transform StreakTabRoot(RewardsWindow w) { return RewTabPage(w, "Daily Streak Tab"); }

        static Transform ForgeCellRoot(RewardsWindow w, int i)
        {
            Transform tab = ForgeTabRoot(w); if (tab == null) return null;
            Transform content = FindDeep(tab, "Rewards Content"); if (content == null) return null;
            if (i < 0 || i >= ForgeCellSlots) return null;
            return content.Find("ForgeCell_" + i);
        }

        /// <summary>当前「可领取」的锻造格下标（ForgeData.StateAt == ToCollect 的第一格）；没有 ⇒ -1。只读公开状态函数。</summary>
        static int ForgeClaimableIndex()
        {
            try
            {
                string a = ForgeData.Selected;
                for (int i = 0; i < ForgeCellSlots; i++) if (ForgeData.StateAt(a, i) == ForgeData.ToCollect) return i;
            }
            catch { }
            return -1;
        }

        static Transform ForgeClaimCell(RewardsWindow w)
        {
            int i = ForgeClaimableIndex();
            return i >= 0 ? ForgeCellRoot(w, i) : null;
        }

        static int ForgeCurrentIndex()
        {
            try { return Mathf.Clamp(ForgeData.LevelOf(ForgeData.Selected), 0, ForgeCellSlots - 1); } catch { return 0; }
        }

        static Transform ForgeArmyItem(RewardsWindow w, int i)
        {
            Transform tab = ForgeTabRoot(w); if (tab == null || i < 0) return null;
            return FindDeep(tab, "ForgeArmyItem_" + i);
        }

        static int ForgeSelectedArmyIndex()
        {
            try { return Array.IndexOf(ForgeData.Armies, ForgeData.Selected); } catch { return -1; }
        }

        static Transform CampaignNodeRoot(RewardsWindow w, int i)
        {
            Transform tab = CampaignTabRoot(w); if (tab == null || i < 0 || i >= CampaignNodeSlots) return null;
            // 按名字找（CampaignNode_<i> 在 Campaign Track 的 Content 下，页内唯一；离屏未建的节点 ⇒ null）
            return FindDeep(tab, "CampaignNode_" + i);
        }

        /// <summary>当前第一个可领取的战役节点下标（CampaignData.Claimable 第一格）；没有 ⇒ -1。</summary>
        static int CampaignClaimableIndex()
        {
            try
            {
                int n = CampaignData.NodeCount;
                for (int i = 0; i < n && i < CampaignNodeSlots; i++) if (CampaignData.Claimable(i)) return i;
            }
            catch { }
            return -1;
        }

        static Transform CampClaimNode(RewardsWindow w)
        {
            int i = CampaignClaimableIndex();
            return i >= 0 ? CampaignNodeRoot(w, i) : null;
        }

        static Transform CampaignArmyItem(RewardsWindow w, int i)
        {
            Transform tab = CampaignTabRoot(w); if (tab == null || i < 0) return null;
            return FindDeep(tab, "CampaignArmyItem_" + i);
        }

        static int CampaignSelectedArmyIndex()
        {
            try { return Array.IndexOf(CampaignData.Armies, CampaignData.Selected); } catch { return -1; }
        }

        static Transform MissionRowRoot(RewardsWindow w, int i)
        {
            Transform tab = MissionsTabRoot(w); if (tab == null || i < 0 || i >= DailyTaskSlots) return null;
            return FindDeep(tab, "Daily Mission Container (" + i + ")");
        }

        static void RegisterRewards()
        {
            // ---- 奖励窗壳 + 左栏页签（0 Missions / 1 Campaign / 2 Forge / 3 DailyStreak[自建] / 4 隐藏母版）
            Add("b.reward.root", () => { var w = RewWin(); return w != null ? w.transform : null; });
            string[] tabs = { "missions", "campaign", "forge", "dailystreak", "master_hidden" };
            for (int i = 0; i < RewardTabSlots; i++)
            {
                int idx = i; string nm = tabs[i];
                Add("b.reward.tab." + nm, () => RewTabRoot(RewWin(), idx));
                Add("b.reward.tab." + nm + ".highlight", () =>
                {
                    Transform r = RewTabRoot(RewWin(), idx);
                    return r != null ? r.GetComponentInChildren<ImageQuad>(true) : null;
                });
                Add("b.reward.tab." + nm + ".label", () => DeepComp<Label>(RewTabRoot(RewWin(), idx), "Text"));
                Add("b.reward.tab." + nm + ".badge", () => DeepComp<ImageQuad>(RewTabRoot(RewWin(), idx), "Badge Highlight"));
            }
            Add("b.reward.tab.missions.page", () => RewTabPage(RewWin(), "Missions Tab"));
            Add("b.reward.tab.forge.page", () => RewTabPage(RewWin(), "Forge Tab"));
            Add("b.reward.tab.campaign.page", () => RewTabPage(RewWin(), "Campaign Tab"));
            Add("b.reward.tab.dailystreak.page", () => RewTabPage(RewWin(), "Daily Streak Tab"));

            // ---- Missions 页（原版三原生页结构；数据源为复刻自建本地/内存 DailyData）
            Add("b.reward.missions.daily.root", () => { var t = MissionsTabRoot(RewWin()); return t != null ? FindDeep(t, "Daily Missions") : null; });
            Add("b.reward.missions.daily.holder", () => { var t = MissionsTabRoot(RewWin()); return t != null ? FindDeep(t, "Daily Missions Holder") : null; });
            for (int i = 0; i < DailyTaskSlots; i++)
            {
                int idx = i; string p = "b.reward.missions.daily.row[" + idx + "]";
                Add(p, () => MissionRowRoot(RewWin(), idx));
                Add(p + ".background", () => DeepComp<ImageQuad>(MissionRowRoot(RewWin(), idx), "Background"));
                Add(p + ".description", () => DeepComp<Label>(MissionRowRoot(RewWin(), idx), "description"));
                Add(p + ".timer", () => DeepComp<Label>(MissionRowRoot(RewWin(), idx), "timer"));
                Add(p + ".progress", () => DeepComp<Transform>(MissionRowRoot(RewWin(), idx), "Progress Bar"));
                Add(p + ".collect", () => DeepComp<ImageQuad>(MissionRowRoot(RewWin(), idx), "Generic UI Button"));
                Add(p + ".collect.label", () => DeepComp<Label>(MissionRowRoot(RewWin(), idx), "Generic UI Button Text"));
            }
            Add("b.reward.missions.login.root", () => { var t = MissionsTabRoot(RewWin()); return t != null ? FindDeep(t, "Daily Login Container") : null; });
            Add("b.reward.missions.login.timer", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Daily Login Container"), "Timer") : null; });
            Add("b.reward.missions.login.collect", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Daily Login Container"), "Generic UI Button") : null; });
            Add("b.reward.missions.login.collect.label", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Daily Login Container"), "Generic UI Button Text") : null; });
            Add("b.reward.missions.skulls.root", () => { var t = MissionsTabRoot(RewWin()); return t != null ? FindDeep(t, "Daily Skulls Mission Container") : null; });
            Add("b.reward.missions.skulls.timer", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Daily Skulls Mission Container"), "Timer") : null; });
            Add("b.reward.missions.skulls.collect", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Daily Skulls Mission Container"), "Generic UI Button") : null; });
            Add("b.reward.missions.skulls.collect.label", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Daily Skulls Mission Container"), "Generic UI Button Text") : null; });
            Add("b.reward.missions.weekly.holder", () => { var t = MissionsTabRoot(RewWin()); return t != null ? FindDeep(t, "Weekly Mission Holder") : null; });
            Add("b.reward.missions.weekly.card", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Transform>(FindDeep(t, "Weekly Mission Holder"), "Weekly Mission") : null; });
            Add("b.reward.missions.weekly.timer", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Weekly Mission Holder"), "Timer") : null; });
            Add("b.reward.missions.weekly.collect", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Weekly Mission Holder"), "Generic UI Button") : null; });
            Add("b.reward.missions.weekly.collect.label", () => { var t = MissionsTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Weekly Mission Holder"), "Generic UI Button Text") : null; });

            // ---- Forge 页（原版页结构/状态公式；ForgeData 为复刻自建、纯内存）
            Add("b.reward.forge.background", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Background") : null; });
            Add("b.reward.forge.ready_effect", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Ready for level up") : null; });
            Add("b.reward.forge.track.root", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Rewards Scroll View") : null; });
            Add("b.reward.forge.track.content", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Rewards Content") : null; });
            Add("b.reward.forge.army.selector", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Forge Army Selector") : null; });
            Add("b.reward.forge.army.content", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Army Content") : null; });
            Add("b.reward.forge.selected_info", () => { var t = ForgeTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Selected Army Info") : null; });
            for (int i = 0; i < ForgeArmySlots; i++)
            {
                int idx = i;
                Add("b.reward.forge.army[" + idx + "]", () => ForgeArmyItem(RewWin(), idx));
            }
            Add("b.reward.forge.army.selected", () => ForgeArmyItem(RewWin(), ForgeSelectedArmyIndex()));
            Add("b.reward.forge.army.selected.highlight_bg", () => { Transform it = ForgeArmyItem(RewWin(), ForgeSelectedArmyIndex()); return it != null ? it.Find("HighlightBG") : null; });
            for (int i = 0; i < ForgeCellSlots; i++)
            {
                int idx = i;
                Add("b.reward.forge.cell[" + idx + "]", () => ForgeCellRoot(RewWin(), idx));
            }
            // 当前等级所在格的进度/文案（动态语义键：跟随 ForgeData.Selected / LevelOf）
            Add("b.reward.forge.current.cell", () => ForgeCellRoot(RewWin(), ForgeCurrentIndex()));
            Add("b.reward.forge.current.level_bg", () => DeepComp<ImageQuad>(ForgeCellRoot(RewWin(), ForgeCurrentIndex()), "LevelBg"));
            Add("b.reward.forge.current.level_label", () => DeepComp<Label>(ForgeCellRoot(RewWin(), ForgeCurrentIndex()), "LevelLabel"));
            Add("b.reward.forge.current.progress_bg", () => DeepComp<ImageQuad>(ForgeCellRoot(RewWin(), ForgeCurrentIndex()), "ProgressionBG"));
            Add("b.reward.forge.current.progress_fill", () => DeepComp<ImageQuad>(ForgeCellRoot(RewWin(), ForgeCurrentIndex()), "ProgressionBar"));
            Add("b.reward.forge.current.points_label", () => DeepComp<Label>(ForgeCellRoot(RewWin(), ForgeCurrentIndex()), "PointsLabel"));
            // 当前唯一可领取格（StateAt == ToCollect 的第一格）：存在时才有 Claim 钮
            Add("b.reward.forge.claim.cell", () => ForgeClaimCell(RewWin()));
            Add("b.reward.forge.claim.button", () => DeepComp<ImageQuad>(ForgeClaimCell(RewWin()), "Generic UI Button"));
            Add("b.reward.forge.claim.label", () => DeepComp<Label>(ForgeClaimCell(RewWin()), "Button Text"));
            Add("b.reward.forge.claim.hit", () => DeepComp<Transform>(ForgeClaimCell(RewWin()), "ClaimHit"));
            Add("b.reward.forge.claim.reward_transform", () => DeepComp<Transform>(ForgeClaimCell(RewWin()), "RewardTransform"));
            Add("b.reward.forge.claim.glow", () => DeepComp<Transform>(ForgeClaimCell(RewWin()), "Collect Highlight Effect"));

            // ---- Campaign 页
            Add("b.reward.campaign.background", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Campaign Background") : null; });
            Add("b.reward.campaign.header", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Campaign Header") : null; });
            Add("b.reward.campaign.header.title", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Campaign Header"), "Title") : null; });
            Add("b.reward.campaign.header.points", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Campaign Header"), "Points") : null; });
            Add("b.reward.campaign.header.point_bg", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Campaign Header"), "Campaign Point Background") : null; });
            Add("b.reward.campaign.header.army_icon", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Campaign Header"), "Army Icon") : null; });
            Add("b.reward.campaign.header.info", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(FindDeep(t, "Campaign Header"), "Info Button") : null; });
            Add("b.reward.campaign.army.selector", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Campaign Army Selector") : null; });
            Add("b.reward.campaign.army.content", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(FindDeep(t, "Campaign Army Selector"), "Army Content") : null; });
            for (int i = 0; i < CampaignArmySlots; i++)
            {
                int idx = i;
                Add("b.reward.campaign.army[" + idx + "]", () => CampaignArmyItem(RewWin(), idx));
            }
            Add("b.reward.campaign.army.selected", () => CampaignArmyItem(RewWin(), CampaignSelectedArmyIndex()));
            Add("b.reward.campaign.track", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Campaign Track") : null; });
            Add("b.reward.campaign.track.content", () => { var t = CampaignTabRoot(RewWin()); if (t == null) return null; Transform tr = FindDeep(t, "Campaign Track"); return tr != null ? DeepComp<Transform>(tr, "Content") : null; });
            for (int i = 0; i < CampaignNodeSlots; i++)
            {
                int idx = i;
                Add("b.reward.campaign.node[" + idx + "]", () => CampaignNodeRoot(RewWin(), idx));
            }
            // 当前第一个可领取节点（CampaignData.Claimable 第一格）
            Add("b.reward.campaign.claim.node", () => CampClaimNode(RewWin()));
            Add("b.reward.campaign.claim.bg", () => DeepComp<ImageQuad>(CampClaimNode(RewWin()), "Generic Round Button Variant"));
            Add("b.reward.campaign.claim.highlight", () => DeepComp<ImageQuad>(CampClaimNode(RewWin()), "Collectable Highlight"));
            Add("b.reward.campaign.claim.item", () => DeepComp<Transform>(CampClaimNode(RewWin()), "Item Holder"));
            Add("b.reward.campaign.claim.hit", () => DeepComp<Transform>(CampClaimNode(RewWin()), "Hit"));
            Add("b.reward.campaign.claim.premium_mark", () => DeepComp<Transform>(CampClaimNode(RewWin()), "Premium Mark"));
            // 高级（Premium）面板：打开后才存在
            Add("b.reward.campaign.premium.panel", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Transform>(t, "Premium Panel") : null; });
            Add("b.reward.campaign.premium.points", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Premium Panel"), "Points") : null; });
            Add("b.reward.campaign.premium.button", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<ImageQuad>(FindDeep(t, "Premium Panel"), "Generic Simplified UI Button") : null; });
            Add("b.reward.campaign.premium.timer", () => { var t = CampaignTabRoot(RewWin()); return t != null ? DeepComp<Label>(FindDeep(t, "Premium Panel"), "Timer") : null; });

            // ---- Daily Streak 自建页（🔶 自己设计，非原版；仅复刻 L2，无原版对照）
            Add("b.reward.dailystreak.title", () => DeepComp<Label>(StreakTabRoot(RewWin()), "Daily Streak Title"));
            Add("b.reward.dailystreak.label", () => DeepComp<Label>(StreakTabRoot(RewWin()), "Daily Streak Label"));
            Add("b.reward.dailystreak.value", () => DeepComp<Label>(StreakTabRoot(RewWin()), "Daily Streak Value"));
            Add("b.reward.dailystreak.info", () => DeepComp<Label>(StreakTabRoot(RewWin()), "Daily Streak Info"));
        }
    }
}
