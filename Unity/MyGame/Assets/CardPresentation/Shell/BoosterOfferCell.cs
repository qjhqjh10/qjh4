// BoosterOfferCell.cs — 会话444（B2 Phase B 第一片）：真实卡包货架 **独立格子 builder** —— 原版 `Booster Offer Container`（`ShopOfferContainer`）。
//
// ============================ 原版真值（探针/证据 → 报告）============================
//  · `Unity/资料/完全复刻/取证/会话441/shop/menu_dump_Booster_Offer_Container.txt`
//    （`d:/2/新解包资源/assets_full/bundle_menus_assets_all` · 以 Flexible `itemSize 372.9×427.9` 归一 · 左上原点 y 向下）：
//      根 `Booster Offer Container` 0,0→372.9,427.9 (372.90×427.90 · ShopOfferContainer)
//        raycast target                       0,0→372.9,427.9        透明 EverguildButton（整格）
//        background                           0,0→372.9,427.9        运行期 `LoadAsset(offer, BackgroundImage)` 彩色底图（Simple）
//          foreground                       -11.3,-34→383.9,419.5   运行期 ForegroundImage 卡包立绘（Simple + preserveAspect）
//          name-bg                             2.5,270.2→370.1,428.9  无图黑底 alpha 0.431
//            name                             13.5,275.6→359.1,329.6 fs42/base46/auto[10~42] Left/Capline 白 字距-3 NoWrap
//            type                             13.5,325.6→359.1,360.6 fs34/base36/auto[10~34] Left/Midline 灰(0.717,0.717,0.717,1) 折行1
//            Price Display Button             11.3,364.6→261.2,421.3 249.88×56.66 PriceDisplayButton
//              Generic UI Button              11.3,364.6→261.2,421.3 `40K_button` preserveAspect 色(0.902,0.637,0.18,1)（SpriteSwap hover/pressed）
//                Price Display               20.8,369.9→249.8,416.8 229.00×46.88 HLG（icon 46.88²×1.2 视觉 56.26² + text）
//                  icon                      65.7,369.9→112.6,416.8 46.88² ×1.2
//                  text                     114.7,369.9→206.9,416.8 fs40/base39/auto[13.46~40] Center/Capline 白 NoWrap
//        Timer / TimedOffer / New / WebShop Button Square Variant —— 原版模板存在但只在有真实数据/开关时启用；本轮真实 11 件均无数据 ⇒ 不画。
//  · 🆕 会话453（N-06）**原版运行期 rect**（1600×900 actual，实拍+`wf_agent find`；记录 `d:/4/_tmp_view/s453_n06_original_runtime_rects.txt`）：
//      原版实跑的格根是 `Shop Item Container(Clone)`（`UiContainer`），不是静态 prefab 里那个 372.9×427.9 的归一盒：
//        根格/`foreground` [296,97,343,266] · `name-bg` [298,264,339,99] · `Price Display Button` [307,323,230,35]（col0,row0；余格见 ShopTabPage.Flex* 注）。
//      ① `foreground` 运行期**正好铺满根格**（343×266 actual），没有 prefab dump 的 −11.3,−34 越格；生产档改用 `RuntimeForegroundFillRect`（映射 = 整格）。
//      ② `name-bg`/价钮外框由 Map 的归一化缩放落进新格：设计 px 预测 actual `name-bg`≈[298.30,264.97,338.12,98.65]（原版取整 [298,264,339,99]）·
//         价钮≈[306.39,323.65,229.86,35.25]（原版取整 [307,323,230,35]）—— 均在 ±1 actual px 内。
//      ③ 价钮内件：运行期实拍「0」价钮可见金条图标约 x390..434 / y317..363（中心≈actual 413,340.8）、白字「0」墨迹质心≈actual(446.64,340.71)，
//         整组在 `Price Display` 内居中（图标+文字可见组中点≈420.5 ≈ Price Display 盒中心 420.45）；prefab 时代 D4 把图标钉在 pdr 左沿（旧实拍中心≈354）
//         会偏到框外。⇒ 生产档启用下方 `RuntimePrice*` 运行期锚点（由原版实拍反推，±1 actual px）；旧夹具仍走 prefab 锚点。
//  · 反编译 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ShopOfferContainer.cs`：`OnClick → OpenContainer()`（整卡开报价详情窗）；
//    `Refresh` 调 `priceDisplayButton.Setup(offer)`；`SetAvailableText(hasLimit, purchasedCount)`：`hasLimit=availability>0` 才显示
//    Available Counter，固定文案 `Loc(MenuShop/Available)+": "+max(0, availability−已购)+"/"+availability`。
//  · `PriceDisplayButton.cs:52-145`：已拥有>0 ⇒ `Open ({n})` 且 Interactable=true；否则真钱取 IAP 明细或 `--` 并禁。
//    本工程唯一价格格式/图标/可付规则 = `Shell/ShopPrice.cs` 的 `ShopPriceRules`（⛔ 本文件不另写一份）。
//
// ============================ 我们的接线（如实标）============================
//  · 与 Catalog 族彻底分家：`ShopTabPage.BuildGrid` 只在**真实 Packs 页**调本 builder（节名 `BoosterOfferContainer_<i>`）；
//    `BuildCell` 的 Catalog 几何/常量一个字不动（仍服务 Phase B 暂留的 fixture 页）。⛔ 不把 Catalog 模板拉宽冒充本族。
//  · 整卡 `raycast target` → `OpenBoosterInfo(idx)`（现有 `BoosterInfoPopup`；原版 `OpenContainer` 的复刻等价物）；
//    价钮 → `ShopTabPage.ClickOfferPrice(idx)`（已拥有 ⇒ 真实开包；未拥有且**有带证据报价+余额足** ⇒ Phase C 真实账本购买；无价/买不起 ⇒ 硬禁）。两区用**渲染队列**分层：
//    `QOfferHitWhole (3031)` < `QOfferPriceHit (3032)` ⇒ 价钮矩形内价钮赢、其余整格赢（`PointerLayer.ButtonAt` 自检钉住）。
//  · 价格文字/图标全部来自 `ShopPriceRules`：会话446 生产态真实货架无原版价源 ⇒ `Unavailable` ⇒ `--`、无图标、灰材质 + `Interactable=false`（A4 硬禁），
//    `ShopData.Buy → BuyTradeNotWired`（⛔ 不扣款、不入库、不扣假限购、不进自拟 RollPack）；
//    只有 `OfflineBoosterPriceBook` 带证据报价（生产表为空）才有数字/小图并走 `OfflineShopLedger` 真实交易。
//  · 缺图（底色/立绘）⇒ **出声 + 该件不画**，⛔ 不画灰占位冒充。真实 11 件的底图/立绘映射见 `BoosterOfferShelf`（每条带证据档位）。
//  · 🔶 自己设计（非原版）：`Available Counter` 的**矩形** `OfferAvailableRect`。原因：本地导出的 `Booster Offer Container.prefab`
//    里 `availableCount: {fileID: 0}`（PPtr 空、dump 里没有这颗子件/矩形）；契约要求它挂在 `name-bg` 下且仅在限购数据存在时显示。
//    真实 11 件 `AvailableMax=0` ⇒ 生产恒不建；只有自检夹具给报价填上限时才建，并按官方 `MenuShop/Available` 拼文案。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🆕 会话444：原版 `Booster Offer Container` 的独立 builder（真实 Packs 页专用）。判据/自设计 → 文件头。</summary>
    public static class BoosterOfferCell
    {
        // ---- 原版几何（372.9×427.9 归一；所有矩形 = 相对格左上角、y 向下，出 dump 逐字）----
        public const float RootW = 372.9f, RootH = 427.9f;
        public static readonly PxRect RaycastTargetRect = new PxRect(0f, 0f, 372.9f, 427.9f);
        public static readonly PxRect BackgroundRect = new PxRect(0f, 0f, 372.9f, 427.9f);
        public static readonly PxRect ForegroundRect = new PxRect(-11.3f, -34.0f, 383.9f, 419.5f);
        public static readonly PxRect NameBgRect = new PxRect(2.5f, 270.2f, 370.1f, 428.9f);
        public static readonly PxRect NameRect = new PxRect(13.5f, 275.6f, 359.1f, 329.6f);
        public static readonly PxRect TypeRect = new PxRect(13.5f, 325.6f, 359.1f, 360.6f);
        public static readonly PxRect PriceButtonRect = new PxRect(11.3f, 364.6f, 261.2f, 421.3f);
        public static readonly PxRect PriceDisplayRect = new PxRect(20.8f, 369.9f, 249.8f, 416.8f);
        public static readonly PxRect PriceIconLayoutRect = new PxRect(65.7f, 369.9f, 112.6f, 416.8f);
        public static readonly PxRect PriceTextRect = new PxRect(114.7f, 369.9f, 206.9f, 416.8f);
        /// <summary>🔶 自己设计（非原版）：`Available Counter` 矩形（理由见文件头；真实 11 件不会建）。</summary>
        public static readonly PxRect OfferAvailableRect = new PxRect(262f, 378f, 362f, 410f);

        // ---- 🆕 会话453（N-06）：原版运行期实测的内件锚点（只用于生产档 `ShopStorefrontManifest.ProductionPacksActive`）----
        /// <summary>原版运行期 `foreground` 的 rect = 整格（实测 [296,97,343,266] = 根格）；按 RootW×RootH 归一 => Map 后恰好等于 cellRect。</summary>
        public static readonly PxRect RuntimeForegroundFillRect = new PxRect(0f, 0f, RootW, RootH);
        /// <summary>🆕 N-06：生产档价钮图标视觉中心相对 `Price Display` 盒中心的偏移（**设计 px**；`Price Display` 新映射盒中心 design≈(504.54,409.83) actual≈(420.45,341.52)）。
        /// 目标中心 = 原版实拍金条可见中心≈actual(413.0~413.6,340.7~340.8) → 取 actual(413.33,340.77) = design(496.0,408.93) ⇒ dx=496.0−504.54≈−8.55 · dy=408.93−409.83≈−0.9。
        /// 图标视觉边长仍 = `PriceIconLayoutSide(46.88)×1.2` design = 56.26 design → 46.88 actual（与旧实拍外接方框 47×45 同档；仅中心跟随运行期价格组）。</summary>
        public const float RuntimePriceIconCenterDx = -8.55f, RuntimePriceIconCenterDy = -0.9f;
        /// <summary>🆕 N-06：生产档价签文字盒中心相对 `Price Display` 盒中心右移（设计 px）。原版实拍白字「0」质心≈actual(446.64,340.71)；D4 同字体旧实拍「字墨质心−文字盒中心」≈(−0.58,−0.68) actual
        /// ⇒ 运行期文字盒中心应≈actual(447.21,341.5)=design(536.65,409.8)；pdr 中心 design x=504.54 ⇒ dx≈+32.11；y 与 pdr 中心同档（Capline 大字盒心落框心，不随框高变）。</summary>
        public const float RuntimePriceTextCenterDx = 32.11f;

        // ---- 原版字号/颜色（dump 字面量）----
        public const float NameFs = 42f, NameBase = 46f, NameMin = 10f, NameMax = 42f, NameCharSpacing = -3f;
        public const float TypeFs = 34f, TypeBase = 36f, TypeMin = 10f, TypeMax = 34f;
        public const float PriceFs = 40f, PriceBase = 39f, PriceMin = 13.46f, PriceMax = 40f;
        public const float PriceIconLayoutSide = 46.88f, PriceIconVisualScale = 1.2f;
        public const float NameBgAlpha = 0.431f;
        public static readonly Color NameColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color TypeColor = new Color(0.717f, 0.717f, 0.717f, 1f);
        public static readonly Color PriceTextColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color PriceButtonTint = new Color(0.902f, 0.637f, 0.18f, 1f);   // = ShopTabPage.PriceTint（原版 m_Color）
        public static readonly Color AvailableColor = new Color(0.972f, 0.937f, 0.866f, 1f);
        public const string PriceButtonArt = "40K_button";
        public const string AvailableTerm = "MenuShop/Available";

        // ---- 🆕 会话469（SHELL-SHOP-001 残留 · 454 观察）：价钮诊断计数 ----
        //   454 N05 日志里 49 条「`40K_button` 取不到」/29 条「价钮命中区没建出来」全部发生在横滚重建时
        //   **只露出一部分的格**上：`win.Rect` / `MenuDraw.Hit` 对被 `ViewportClip` 裁掉的矩形返回 null，
        //   旧码把「被视口裁掉」误报成「贴图取不到 / 命中区建失败」。`40K_button` 实际一直在（同帧邻格照画）。
        //   现在只把真缺图 / 真坏节点计进 `*Warnings` 并出声；裁切跳过计进 `*ClippedOutSkips`，不刷日志。
        public static int PriceBgBuilt { get; private set; }
        public static int PriceHitBuilt { get; private set; }
        public static int PriceBgClippedOutSkips { get; private set; }
        public static int PriceHitClippedOutSkips { get; private set; }
        public static int PriceArtMissingWarnings { get; private set; }
        public static int PriceHitBrokenWarnings { get; private set; }
        public static void ResetDiagnosticsForTest()
        {
            PriceBgBuilt = 0; PriceHitBuilt = 0; PriceBgClippedOutSkips = 0; PriceHitClippedOutSkips = 0;
            PriceArtMissingWarnings = 0; PriceHitBrokenWarnings = 0;
        }

        // ---- 渲染队列（页内 3020–3033；Catalog 只在别的页用，不共页）----
        // 🆕 会话445（同 SHELL-SHOP-002）：价签内部严格分层 底图(3029) < 币种小图(3030) < 价格文字(3031) < 透明整卡命中(3032) < 价钮命中(3033)；
        //   旧码 icon 与 text 同在 3030（非遮挡，但把文字提一档后层次与 Catalog 一致、自检可统一断「图标高于底图且低于文字」）。
        public const int QOfferBg = 3023, QOfferForeground = 3024, QOfferNameBg = 3025, QOfferName = 3026, QOfferType = 3027,
                         QOfferAvailable = 3028, QOfferPriceBg = 3029, QOfferPriceIcon = 3030, QOfferPriceText = 3031,
                         QOfferHitWhole = 3032, QOfferPriceHit = 3033;

        static PxRect Map(PxRect cell, PxRect inner)
        {
            float sx = cell.W / RootW, sy = cell.H / RootH;
            if (Mathf.Abs(sx - 1f) < 1e-4f && Mathf.Abs(sy - 1f) < 1e-4f)
                return new PxRect(cell.x1 + inner.x1, cell.y1 + inner.y1, cell.x1 + inner.x2, cell.y1 + inner.y2);
            return new PxRect(cell.x1 + inner.x1 * sx, cell.y1 + inner.y1 * sy, cell.x1 + inner.x2 * sx, cell.y1 + inner.y2 * sy);
        }

        static string TermOr(string key, string en)
        {
            return Loc.HasAnyTerm(key) ? Loc.T(key) : en;
        }

        /// <summary>原版 `SetAvailableText` 的文案：`Loc("MenuShop/Available") + ": " + max(0, 剩余) + "/" + 上限`（上限 = availability）。</summary>
        public static string AvailableText(ShopOffer o)
        {
            string head = TermOr(AvailableTerm, "Available");
            int limit = Mathf.Max(0, o.AvailableMax);
            int left = Mathf.Max(0, o.Available);
            return head + ": " + left + "/" + limit;
        }

        /// <summary>建一格 `Booster Offer Container`。
        /// <param name="win">宿主子菜单窗（提供 Text 的裁切/自适应管线）。</param>
        /// <param name="cell">已由 `ShopTabPage.BuildGrid` 建好并定位的根节点（矩形 = <paramref name="cellRect"/>）。</param>
        /// <param name="priceText">价签文字（由 `ShopTabPage.PriceTextOf` 给：已拥有 ⇒ 官方 `Open ({n})`；否则 `ShopPriceRules.Text`）。</param>
        /// <param name="priceBlocked">价钮是否硬禁（由 `ShopTabPage.PriceButtonBlocked` 给；真实货架未接线 ⇒ true）。</param>
        /// <param name="owned">已拥有数 > 0（决定是否画货币图标：原版已拥有档走文本重载 icon=null）。</param>
        /// <param name="onWholeClick">整卡 `raycast target` → 详情窗。</param>
        /// <param name="onPriceClick">价钮 → `ShopTabPage.ClickOfferPrice`。</param>
        public static void Build(MainMenuSubmenuWindow win, Transform cell, PxRect cellRect, int idx, ShopOffer o,
                                 string priceText, bool priceBlocked, bool owned,
                                 System.Action onWholeClick, System.Action onPriceClick)
        {
            if (win == null || cell == null || o.IsRealContainerOffer == false && o.Name == null) return;
            // 🆕 会话453（N-06）：生产档 = 原版运行期实测几何（foreground 铺满整格 · 价钮内件按运行期锚点）；旧夹具档逐位走 prefab 时代代码。
            bool runtimeLayout = ShopStorefrontManifest.ProductionPacksActive;

            // ① `raycast target`：整格透明命中区（原版 EverguildButton）→ 报价详情窗。队列 QOfferHitWhole 低于价钮。
            {
                var rh = MenuDraw.Hit(cell, "raycast target", Map(cellRect, RaycastTargetRect), QOfferHitWhole,
                                      () => { if (onWholeClick != null) onWholeClick(); }, clickCue: WindowSounds.PurchaseCue);
                var rwb = rh != null ? rh.GetComponent<WindowButton>() : null;
                if (rwb != null) rwb.Interactable = true;
                if (rh == null) Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的整卡命中区没建出来（视口外/建失败）⇒ 整卡点不动");
            }

            // ② `background`：彩色报价底图（运行期取图；缺图 ⇒ 出声且不画，⛔ 不画灰占位）
            //   🆕 会话451：生产离线自设店（ShopOfflineModShelf）的 offer drawData **没有 BackgroundImage** ⇒ BackgroundArt=null：
            //   原版 `PurchaseableOfferContainer.OnInitialize` 此时 `background.enabled=false` ⇒ 本格**有意不画底图、不出声**（不是缺图）。
            //   旧夹具条仍有 BackgroundArt（或自编 Art）⇒ 行为不变。
            if (!string.IsNullOrEmpty(o.BackgroundArt) || !o.IsOfflineModStoreOffer)
            {
                var bgRect = Map(cellRect, BackgroundRect);
                var bgTex = BoosterOfferShelf.OfferArtTexture(o.BackgroundArt);
                if (bgTex == null)
                    Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的 `background` 取不到图（报价底图 `"
                                     + (o.BackgroundArt ?? "<空>") + "`，" + (o.BackgroundSource ?? "无来源") + "）⇒ 这一块**不画**（不拿别的图/灰板冒充）");
                else MenuDraw.Rect(cell, bgTex, bgRect, "background", QOfferBg, null, false);
            }

            // ③ `foreground`：卡包立绘（Simple + preserveAspect）。
            //   prefab 静态归一：矩形 -11.3,-34→383.9,419.5（可越出根格）—— 仅旧夹具；
            //   🆕 会话453 N-06 原版运行期实测：rect = 整格 [296,97,343,266] ⇒ 生产档按整格映射（`RuntimeForegroundFillRect`）。
            {
                var fgRect = Map(cellRect, runtimeLayout ? RuntimeForegroundFillRect : ForegroundRect);
                var fgTex = BoosterOfferShelf.OfferArtTexture(o.Art);
                if (fgTex == null)
                    Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的 `foreground` 取不到立绘（`"
                                     + (o.Art ?? "<空>") + "`，" + (o.ArtSource ?? "无来源") + "）⇒ 这一块**不画**（不拿别的图/灰板冒充）");
                else MenuDraw.Rect(cell, fgTex, fgRect, "foreground", QOfferForeground, null, true);
            }

            // ④ `name-bg`：无图黑底 alpha 0.431（它同时是 name/type/Available/Price Display Button 的父件）
            var nbRect = Map(cellRect, NameBgRect);
            var nbQ = win.Rect(cell, null, nbRect, "name-bg", QOfferNameBg, new Color(0f, 0f, 0f, NameBgAlpha));
            Transform nbParent = nbQ != null ? nbQ.transform : MainMenuSubmenuWindow.Node(cell, "name-bg", nbRect);

            // ⑤ `name`：白 · fs42/base46/auto[10~42] · Left/Capline · 字距 -3 · NoWrap
            {
                var nr = Map(cellRect, NameRect);
                var lb = win.Text(nbParent, o.Name ?? "", nr.x1, nr.x2, nr.y1, nr.y2, 5, NameColor, "name",
                                  NameFs, wrapPx: nr.W, autoMinPx: NameMin, autoMaxPx: NameMax, autoBasePx: NameBase,
                                  face: TmpFont.Face.LatinCardBody);
                if (lb != null)
                {
                    lb.SetWrapping(false);
                    lb.SetCharSpacing(NameCharSpacing);
                    lb.SetRenderQueue(QOfferName);
                    MenuDraw.AlignLeft(lb, nr);
                    MenuDraw.SetVAlign(lb, Label.VAlign.Capline, nr);
                }
            }

            // ⑥ `type`：灰 (0.717,0.717,0.717,1) · fs34/base36/auto[10~34] · Left/Midline · 折行 1
            {
                var tr = Map(cellRect, TypeRect);
                var lb = win.Text(nbParent, o.Type ?? "", tr.x1, tr.x2, tr.y1, tr.y2, 5, TypeColor, "type",
                                  TypeFs, wrapPx: tr.W, autoMinPx: TypeMin, autoMaxPx: TypeMax, autoBasePx: TypeBase,
                                  face: TmpFont.Face.LatinCardBody);
                if (lb != null)
                {
                    lb.SetRenderQueue(QOfferType);
                    MenuDraw.AlignLeft(lb, tr);
                    MenuDraw.SetVAlign(lb, Label.VAlign.Midline, tr);
                }
            }

            // ⑦ `Available Counter`：**仅当限购数据存在**（原版 `hasLimit = availability > 0`）才建；挂在 name-bg 下。
            if (o.AvailableMax > 0)
            {
                var ar = Map(cellRect, OfferAvailableRect);
                var lb = win.Text(nbParent, AvailableText(o), ar.x1, ar.x2, ar.y1, ar.y2, 5, AvailableColor, "Available Counter",
                                  24f, wrapPx: ar.W, autoMinPx: 10f, autoMaxPx: 24f, autoBasePx: 24f, face: TmpFont.Face.LatinCardBody);
                if (lb != null)
                {
                    lb.SetWrapping(false);
                    lb.SetRenderQueue(QOfferAvailable);
                    MenuDraw.AlignRight(lb, ar);
                    MenuDraw.SetVAlign(lb, Label.VAlign.Midline, ar);
                }
            }

            // ⑧ `Price Display Button` → `Generic UI Button`（40K_button · preserveAspect · 色 0.902,0.637,0.18）→ `Price Display`（icon + text）
            {
                var pr = Map(cellRect, PriceButtonRect);
                var pdr = Map(cellRect, PriceDisplayRect);
                var priceBtn = MainMenuSubmenuWindow.Node(nbParent, "Price Display Button", pr);
                // 🆕 会话469：`win.Rect` 返回 null 有两档 —— ① `Art(PriceButtonArt)` 真取不到；② 贴图在，但本格只露出一部分、
                //   价钮底图按 `keepAspect` 内接后的绘制框整块落在 `ViewportClip` 外 ⇒ `MenuDraw.Rect` 返回 null（原版 RectMask2D 同样不画）。
                //   旧码把 ② 也报成「`40K_button` 取不到 ⇒ 缺底图」⇒ 每次横滚重建刷一批假告警。现在先单独取图：真缺才出声，裁切只计数。
                var priceTex = win.Art(PriceButtonArt);
                ImageQuad genericQ = null;
                if (priceTex == null)
                {
                    PriceArtMissingWarnings++;
                    Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的价格钮底图 `" + PriceButtonArt + "` 取不到 ⇒ 缺底图（不拿别的图顶替）");
                }
                else
                {
                    genericQ = win.DrawRect(priceBtn, priceTex, pr, "Generic UI Button", QOfferPriceBg, PriceButtonTint, true);
                    if (genericQ != null) PriceBgBuilt++;
                    else PriceBgClippedOutSkips++;   // 贴图在、quad 没建 = 被视口裁掉（不是缺图）
                }
                Transform genericNode = genericQ != null ? genericQ.transform : MainMenuSubmenuWindow.Node(priceBtn, "Generic UI Button", pr);
                var pdNode = MainMenuSubmenuWindow.Node(genericNode, "Price Display", pdr);

                // 价格图标：唯一来源 ShopPriceRules（原版 Currency.GetIcon(IconSize.Small)）；已拥有 / free / 真钱 / `--` 不画。
                ImageQuad iconQ = null;
                string iconArt = owned ? null : ShopPriceRules.IconArtForDisplay(o.Price);
                bool hasIcon = !string.IsNullOrEmpty(iconArt);
                if (hasIcon)
                {
                    var iconTex = CardArt.MenuUi(iconArt);
                    if (iconTex != null)
                    {
                        // 原版 icon 布局框 46.88² × localScale 1.2 ⇒ 视觉 56.256²，绕布局中心放大；本工程 quad 无 localScale ⇒ 直接画视觉框。
                        float side = PriceIconLayoutSide * PriceIconVisualScale;
                        float cx, cy;
                        if (runtimeLayout)
                        {
                            // 🆕 会话453 N-06：原版运行期价钮里「图标+文字」整组在 Price Display 内居中（实拍金条中心≈actual413.3,340.8），
                            //   不再钉在 prefab 时代的 pdr 左沿（那会从收窄后的钮面左边溢出）。偏移见 RuntimePriceIconCenterDx/Dy 注。
                            cx = pdr.CX + RuntimePriceIconCenterDx;
                            cy = pdr.CY + RuntimePriceIconCenterDy;
                        }
                        else
                        {
                            cx = pdr.x1 + PriceIconLayoutSide * 0.5f;
                            cy = (pdr.y1 + pdr.y2) * 0.5f;
                        }
                        var vis = new PxRect(cx - side * 0.5f, cy - side * 0.5f, cx + side * 0.5f, cy + side * 0.5f);
                        iconQ = MenuDraw.Rect(pdNode, iconTex, vis, "icon", QOfferPriceIcon, null, true);
                    }
                    else
                    {
                        Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的价格图标 `" + iconArt + "` 取不到贴图 ⇒ 不画（显式兜底）");
                    }
                }

                // 价格文字：原版 `Price Display/text` fs40/base39/auto[13.46~40] · Center/Capline · 白 · NoWrap。
                // 有图标时：prefab 时代 D4 = 图标占左侧 46.88 + 间隔 2 ⇒ 文字在余下区域居中（仅旧夹具保留）。
                // 🆕 会话453 N-06 生产档：按原版运行期实拍把文字盒中心右移到 Price Display 中心 + RuntimePriceTextCenterDx（原版 HLG 组居中效果），
                //   盒宽仍取「去掉图标位后的余宽」；y 仍与 pdr 同高（Capline 的不动点=框心）。
                float textX1, textX2;
                if (runtimeLayout && hasIcon)
                {
                    float tw = Mathf.Max(1f, pdr.W - (PriceIconLayoutSide + 2f));
                    float tcx = pdr.CX + RuntimePriceTextCenterDx;
                    textX1 = tcx - tw * 0.5f; textX2 = tcx + tw * 0.5f;
                }
                else
                {
                    textX1 = pdr.x1 + (hasIcon ? PriceIconLayoutSide + 2f : 0f);
                    textX2 = pdr.x2;
                }
                var txtRect = new PxRect(textX1, pdr.y1, textX2, pdr.y2);
                var tl = win.Text(pdNode, priceText ?? ShopPriceRules.Dash, txtRect.x1, txtRect.x2, txtRect.y1, txtRect.y2, 5,
                                  PriceTextColor, "text", PriceFs, wrapPx: txtRect.W, autoMinPx: PriceMin, autoMaxPx: PriceMax,
                                  autoBasePx: PriceBase, face: TmpFont.Face.LatinCardBody);
                if (tl != null)
                {
                    tl.SetWrapping(false);
                    tl.SetRenderQueue(QOfferPriceText);
                    MenuDraw.SetVAlign(tl, Label.VAlign.Capline, txtRect);
                }

                // 价钮命中：单独一颗 WindowButton（队列 QOfferPriceHit > QOfferHitWhole），硬禁时灰材质 + Interactable=false。
                var hit = MenuDraw.Hit(priceBtn, "Hit", pr, QOfferPriceHit,
                                       () => { if (onPriceClick != null) onPriceClick(); },
                                       genericQ, PriceButtonArt, clickCue: WindowSounds.PurchaseCue);
                var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
                if (hit == null)
                {
                    // 🆕 会话469：`MenuDraw.Hit` 只在 `R ∩ (V − pad)` 为空时返回 null ⇒ 本格只露出价钮以外的那一段，
                    //   价钮布局框整块在射线裁切框外（原版 RectMask2D 的 `IsRaycastLocationValid` 同样点不到）⇒ 正常跳过，不报错。
                    PriceHitClippedOutSkips++;
                }
                else if (wb == null)
                {
                    PriceHitBrokenWarnings++;
                    Debug.LogWarning("[Shop][BoosterOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的价钮命中节点在、但缺 WindowButton ⇒ 价钮点不动");
                }
                else
                {
                    PriceHitBuilt++;
                    if (iconQ != null) wb.TintOn(iconQ);
                    if (priceBlocked) wb.SetSoftDisabled(true);   // 原版禁用灰材质（Greyscale）；下面 Interactable=false 是硬禁（A3/A4）
                    wb.Interactable = !priceBlocked;
                }
            }

            // ⓪ 原版模板里但没有真实数据的件：Timer / Badge / New / TimedOffer / WebShop Button Square Variant
            //   ⇒ 一律不建（真实 11 件 Timed=false / NewDiscount=null / 无限购 / 无 badge / 无 WebShop 开关；⛔ 不编倒计时/折扣/限时角标）。
            //   `Available Counter` 也因 AvailableMax=0 不建（除非以后有真实限购数据或自检夹具注入）。
        }
    }
}
